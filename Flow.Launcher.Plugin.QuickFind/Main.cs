using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Controls;

namespace Flow.Launcher.Plugin.WindowsSearch;

public class Main : IPlugin, IContextMenu, ISettingProvider
{
    private PluginInitContext _context = null!;
    private Settings _settings = new();

    public void Init(PluginInitContext context)
    {
        _context = context;
        _settings = context.API.LoadSettingJsonStorage<Settings>() ?? new Settings();
    }

    public Control CreateSettingPanel() => new SettingsControl(_context, _settings);

    public List<Result> Query(Query query)
    {
        try
        {
            return QueryInternal(query);
        }
        catch (Exception ex)
        {
            return new List<Result>
            {
                new()
                {
                    Title = "WindowsSearch error",
                    SubTitle = ex.ToString(),
                    IcoPath = "Images/default.png"
                }
            };
        }
    }

    private List<Result> QueryInternal(Query query)
    {
        var text = GetSearchTextWithTrailingWhitespace(query);
        if (text.Length < 3)
            return new List<Result>();

        var exhaustiveSearch = false;
        if (text.StartsWith("!"))
        {
            exhaustiveSearch = true;
            text = text[1..];
        }

        var contentSearch = string.Empty;
        var gtIndex = text.IndexOf('>');
        if (gtIndex >= 0)
        {
            contentSearch = text[(gtIndex + 1)..];
            text = text[..gtIndex];
        }

        var isFilePath = text.Length > 0 && (text[^1] == '\\' || text[^1] == '/');

        List<string> queryRes;

        if (isFilePath)
        {
            if (!string.IsNullOrEmpty(contentSearch))
            {
                queryRes = WindowsIndexSearch.Search(
                    matchFileName: Enumerable.Empty<string>(),
                    matchPath: new[] { text },
                    matchContent: contentSearch.Split(' '));
            }
            else
            {
                queryRes = Directory.GetFileSystemEntries(text).ToList();
            }
        }
        else
        {
            var (matchPath, matchFilename, matchFilenameEnd) = ParseNameQuery(text);

            if (!string.IsNullOrEmpty(contentSearch))
            {
                queryRes = WindowsIndexSearch.Search(
                    matchFileName: matchFilename,
                    matchPath: matchPath,
                    matchContent: contentSearch.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                    matchFileNameEnd: matchFilenameEnd);
            }
            else if (_settings.optionSearchEngine == Settings.WindowsEngine)
            {
                queryRes = WindowsIndexSearch.Search(
                    matchFileName: matchFilename,
                    matchPath: matchPath,
                    matchFileNameEnd: matchFilenameEnd);
            }
            else
            {
                var appendix = exhaustiveSearch ? "" : _settings.everythingAppend;
                queryRes = EverythingSearch.Search(matchFilename, matchPath, appendix, matchFilenameEnd);
            }

            if (queryRes.Count == 0)
                return new List<Result>();
        }

        var woxQueryParts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var final = new List<Result>();

        if (isFilePath)
        {
            final.Add(new Result
            {
                Title = "Open Folder in Explorer",
                SubTitle = $"Open: {text}",
                IcoPath = "Images/" + IconHelper.GetIcon(text),
                Score = 100,
                Action = _ =>
                {
                    OpenItem(text);
                    return true;
                }
            });
        }

        foreach (var raw in queryRes)
        {
            var res = raw.Replace("\\\\", "\\").Replace("/", "\\");
            var fileName = res.Split('\\')[^1];
            var isFolder = Directory.Exists(res);

            final.Add(new Result
            {
                Title = fileName,
                SubTitle = res,
                IcoPath = "Images/" + IconHelper.GetIcon(res),
                ContextData = res,
                TitleHighlightData = MatchHelper.GetMatchingChars(woxQueryParts, fileName),
                Action = _ =>
                {
                    if (isFolder)
                    {
                        _context.API.ChangeQuery(res + "\\");
                        return false;
                    }

                    OpenItem(res);
                    return true;
                }
            });
        }

        return final;
    }

    public List<Result> LoadContextMenus(Result selectedResult)
    {
        if (selectedResult.ContextData is not string path)
            return new List<Result>();

        var containingPath = Path.GetDirectoryName(path) ?? path;
        var isDir = Directory.Exists(path);
        var terminalPath = isDir ? path : containingPath;
        var objectName = path.Split('\\')[^1];
        var pathSlash = path.Replace("\\", "/");

        return new List<Result>
        {
            new()
            {
                Title = "Open",
                SubTitle = $"Open: {path}",
                IcoPath = "Images/" + IconHelper.GetIcon(path),
                Action = _ =>
                {
                    OpenItem(path);
                    return true;
                }
            },
            new()
            {
                Title = "Open Containing Folder",
                SubTitle = $"Open Containing Folder: {containingPath}",
                IcoPath = "Images/dir.png",
                Action = _ =>
                {
                    OpenItem(containingPath);
                    return true;
                }
            },
            new()
            {
                Title = "Open Terminal in",
                SubTitle = $"Open Terminal in: {terminalPath}",
                IcoPath = "Images/terminal.png",
                Action = _ =>
                {
                    OpenTerminal(terminalPath);
                    return true;
                }
            },
            new()
            {
                Title = "Open Terminal As Admin in",
                SubTitle = $"Open Terminal in: {terminalPath}",
                IcoPath = "Images/terminal.png",
                Action = _ =>
                {
                    OpenTerminalAsAdmin(terminalPath);
                    return true;
                }
            },
            new()
            {
                Title = "Copy path",
                SubTitle = $"Copy path: {path}",
                IcoPath = "Images/clipboard.png",
                Action = _ =>
                {
                    _context.API.CopyToClipboard(path);
                    return true;
                }
            },
            new()
            {
                Title = "Copy path normal slash",
                SubTitle = $"Copy path: {pathSlash}",
                IcoPath = "Images/clipboard.png",
                Action = _ =>
                {
                    _context.API.CopyToClipboard(pathSlash);
                    return true;
                }
            },
            new()
            {
                Title = "Copy Filename",
                SubTitle = $"Copy Name: {objectName}",
                IcoPath = "Images/clipboard.png",
                Action = _ =>
                {
                    _context.API.CopyToClipboard(objectName);
                    return true;
                }
            },
            new()
            {
                Title = "Open With Visual Studio Code",
                SubTitle = $"Open: {path}",
                IcoPath = "Images/terminal.png",
                Action = _ =>
                {
                    OpenWithVsCode(path);
                    return true;
                }
            },
            new()
            {
                Title = "Open With ...",
                SubTitle = $"Open: {path}",
                IcoPath = "Images/terminal.png",
                Action = _ =>
                {
                    OpenWith(path);
                    return true;
                }
            }
        };
    }

    /// <summary>
    /// Flow Launcher trims trailing whitespace before exposing it as <see cref="Query.Search"/>,
    /// which would silently swallow the trailing-space "exact end" modifier. The "OriginalQuery"
    /// property preserves exactly what the user typed, so we strip the action keyword from it
    /// ourselves (mirroring Flow Launcher's own QueryBuilder) instead of trimming the end.
    ///
    /// OriginalQuery exists on the Query type Flow Launcher actually loads plugins with, but isn't
    /// declared on the older Flow.Launcher.Plugin NuGet package this project compiles against
    /// (bumping it pulls in a net9.0-only release). Read via reflection so this keeps compiling
    /// against the older package while still working against the newer runtime type; falls back
    /// to Search (losing the trailing-space modifier) if OriginalQuery isn't present at all.
    /// </summary>
    private static string GetSearchTextWithTrailingWhitespace(Query query)
    {
        var originalQuery = query.GetType().GetProperty("OriginalQuery")?.GetValue(query) as string;
        var trimmedStart = (originalQuery ?? query.Search ?? string.Empty).TrimStart();

        if (!string.IsNullOrEmpty(query.ActionKeyword) && trimmedStart.Length > query.ActionKeyword.Length)
            return trimmedStart[(query.ActionKeyword.Length + 1)..];

        return trimmedStart;
    }

    /// <summary>
    /// Splits the name-search portion of a query into path chunks, filename chunks, and an
    /// optional filename-end chunk.
    ///
    /// By default the last space-separated chunk matches the filename and every earlier chunk
    /// matches anywhere in the path. A double space switches every following chunk (until the
    /// end of <paramref name="text"/>) to filename-only matching instead of path matching. A
    /// single trailing space turns the last filename chunk into an exact-end match (the filename,
    /// including its extension, must end with that chunk) instead of a "contains" match.
    /// </summary>
    private static (string[] MatchPath, string[] MatchFileName, string? MatchFileNameEnd) ParseNameQuery(string text)
    {
        var matchExactEnd = text.Length > 0 && text[^1] == ' ' && !(text.Length > 1 && text[^2] == ' ');
        var parseText = matchExactEnd ? text[..^1] : text;

        string[] pathTokens;
        string[] fileTokens;

        var doubleSpaceIndex = parseText.IndexOf("  ", StringComparison.Ordinal);
        if (doubleSpaceIndex >= 0)
        {
            pathTokens = parseText[..doubleSpaceIndex].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            fileTokens = parseText[(doubleSpaceIndex + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            var queryParts = parseText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            pathTokens = queryParts.Length > 0 ? queryParts[..^1] : Array.Empty<string>();
            fileTokens = queryParts.Length > 0 ? new[] { queryParts[^1] } : Array.Empty<string>();
        }

        string? matchFileNameEnd = null;
        if (matchExactEnd && fileTokens.Length > 0)
        {
            matchFileNameEnd = fileTokens[^1];
            fileTokens = fileTokens[..^1];
        }

        return (pathTokens, fileTokens, matchFileNameEnd);
    }

    private static void OpenItem(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{path}\"",
            UseShellExecute = true
        });
    }

    private static void OpenTerminal(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/K \"cd /d {path}\"",
            UseShellExecute = true
        });
    }

    private static void OpenTerminalAsAdmin(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/k cd /d \"{path}\"",
            UseShellExecute = true,
            Verb = "runas"
        });
    }

    private static void OpenWithVsCode(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c code \"{path}\"",
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }

    private static void OpenWith(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "rundll32.exe",
            Arguments = $"shell32.dll,OpenAs_RunDLL \"{path}\"",
            UseShellExecute = true
        });
    }
}
