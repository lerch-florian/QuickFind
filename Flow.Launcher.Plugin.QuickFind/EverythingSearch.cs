using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Flow.Launcher.Plugin.WindowsSearch;

/// <summary>
/// Talks to Everything via a separate helper process (see EverythingHelper project), ported
/// from searchFunctions.py's getSearchResultsEverything.
///
/// Flow Launcher's built-in "Explorer" plugin already loads its own copy of the Everything SDK
/// in-process. A second SDK client instance loaded into the same process collides with it -
/// Everything_QueryW reports success but returns zero results. Running the SDK call in its own
/// process avoids the collision, matching how the original Python plugin worked (Flow Launcher
/// spawned it as its own pythonw.exe process).
/// </summary>
internal static class EverythingSearch
{
    private const string HelperExeName = "Flow.Launcher.Plugin.QuickFind.EverythingHelper.exe";

    public static List<string> Search(
        IEnumerable<string> matchFileName,
        IEnumerable<string>? matchPath = null,
        string appendix = "",
        string? matchFileNameEnd = null)
    {
        matchPath ??= Enumerable.Empty<string>();

        var everythingQuery = string.Join(" ", matchFileName) + " ";
        if (!string.IsNullOrEmpty(matchFileNameEnd))
            everythingQuery += $"*{matchFileNameEnd} ";
        everythingQuery += string.Join(" ", matchPath.Select(x => $"path:{x}"));
        everythingQuery += " " + appendix;

        var pluginDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
            ?? throw new InvalidOperationException("Could not determine the plugin's own directory.");
        var helperPath = Path.Combine(pluginDirectory, HelperExeName);
        if (!File.Exists(helperPath))
            throw new FileNotFoundException($"Everything helper executable not found at {helperPath}");

        var psi = new ProcessStartInfo
        {
            FileName = helperPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start Everything helper process.");

        process.StandardInput.Write(everythingQuery);
        process.StandardInput.Close();

        var results = new List<string>();
        string? line;
        while ((line = process.StandardOutput.ReadLine()) != null)
        {
            if (line.Length > 0)
                results.Add(line);
        }

        var stderr = process.StandardError.ReadToEnd();

        if (!process.WaitForExit(15000))
        {
            process.Kill();
            throw new TimeoutException("Everything helper process did not exit within 15 seconds.");
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Everything helper process exited with code {process.ExitCode}: {stderr}");

        return results;
    }
}
