namespace Flow.Launcher.Plugin.WindowsSearch;

public class Settings
{
    public const string EverythingEngine = "everything";
    public const string WindowsEngine = "windows";

    public const string DefaultEverythingAppend =
        "!\"Program Files (x86)\\\" !\"Program Files\\\" !\"AppData\\\" !\".git\\\" !\".svn\\\" !\"node_modules\\\" !\"C:\\Windows\\\"";

    public string optionSearchEngine { get; set; } = EverythingEngine;
    public string everythingAppend { get; set; } = DefaultEverythingAppend;
}
