using System.IO;
using System.Linq;

namespace Flow.Launcher.Plugin.WindowsSearch;

internal static class IconHelper
{
    private static readonly string[] SupportedEndings =
    {
        "ai", "avi", "css", "csv",
        "doc", "docx", "exe", "html",
        "iso", "jpeg", "jpg", "json",
        "pdf", "png", "ppt", "pptx",
        "psd", "svg", "txt", "xls",
        "xlsx", "xml",
        "zip"
    };

    private static readonly string[] CodeEndings =
    {
        "c", "h", "ps1", "bash", "bs",
        "r", "html", "css", "py",
        "php", "cs", "js", "pl",
        "java", "cgi", "vb", "sh",
        "class"
    };

    private static readonly string[] CompressedEndings = { "gz", "tar", "zip", "rar", "7z", "z", "pkg", "deb", "arj" };
    private static readonly string[] ImageEndings = { "jpg", "jpeg", "bmp", "svg", "png", "ps" };

    private static readonly string[] SoundEndings =
    {
        "aif", "cda", "mid", "midi",
        "mp3", "mpa", "ogg", "wav",
        "wma", "wpl"
    };

    private static readonly string[] PresentationEndings = { "key", "odp", "pps", "ppt", "pptx" };

    private static readonly string[] SystemEndings =
    {
        "bak", "cab", "cfg",
        "cpl", "cur", "dll", "dmp",
        "drv", "icns", "ico", "ini",
        "ink", "msi", "sys", "tmp"
    };

    private static readonly string[] VideoEndings =
    {
        "3g2", "3gp", "avi", "flv",
        "h264", "m4v", "mkv", "mov",
        "mp4", "mpg", "mpeg", "rm",
        "swf", "vob",
        "wmv"
    };

    private static readonly string[] DocEndings = { "doc", "docx", "odt", "rtf", "tex", "wpd" };

    public static string GetIcon(string path)
    {
        path = path.Replace("\\\\", "\\");

        if (Directory.Exists(path))
            return "dir.png";

        var splitPath = path.Split('.');
        if (splitPath.Length < 2)
            return "app.png";

        var ending = splitPath[^1].ToLowerInvariant();

        if (SupportedEndings.Contains(ending))
            return ending + ".png";
        if (CodeEndings.Contains(ending))
            return "code.png";
        if (CompressedEndings.Contains(ending))
            return "compressed.png";
        if (ImageEndings.Contains(ending))
            return "image.png";
        if (SoundEndings.Contains(ending))
            return "sound.png";
        if (PresentationEndings.Contains(ending))
            return "presentation.png";
        if (SystemEndings.Contains(ending))
            return "system.png";
        if (VideoEndings.Contains(ending))
            return "video.png";
        if (DocEndings.Contains(ending))
            return "document.png";

        return "default.png";
    }
}
