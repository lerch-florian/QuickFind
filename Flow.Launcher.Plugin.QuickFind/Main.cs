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
        var text = query.Search ?? string.Empty;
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
            var queryParts = text.Split(' ');
            var matchFilename = queryParts[^1];
            var matchPath = queryParts[..^1];

            if (!string.IsNullOrEmpty(contentSearch))
            {
                queryRes = WindowsIndexSearch.Search(
                    matchFileName: new[] { matchFilename },
                    matchPath: matchPath,
                    matchContent: contentSearch.Split(' '));
            }
            else if (_settings.optionSearchEngine == Settings.WindowsEngine)
            {
                queryRes = WindowsIndexSearch.Search(
                    matchFileName: new[] { matchFilename },
                    matchPath: matchPath);
            }
            else
            {
                var appendix = exhaustiveSearch ? "" : _settings.everythingAppend;
                queryRes = EverythingSearch.Search(new[] { matchFilename }, matchPath, appendix);
            }

            if (queryRes.Count == 0)
                return new List<Result>();
        }

        var woxQueryParts = text.Split(' ');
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
