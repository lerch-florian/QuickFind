using System.Windows.Controls;

namespace Flow.Launcher.Plugin.WindowsSearch;

public partial class SettingsControl : UserControl
{
    private readonly PluginInitContext _context;
    private readonly Settings _settings;

    public SettingsControl(PluginInitContext context, Settings settings)
    {
        InitializeComponent();
        _context = context;
        _settings = settings;

        SearchEngineCombo.Items.Add(Settings.EverythingEngine);
        SearchEngineCombo.Items.Add(Settings.WindowsEngine);
        SearchEngineCombo.SelectedItem = _settings.optionSearchEngine;

        EverythingAppendBox.Text = _settings.everythingAppend;
    }

    private void Save_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        _settings.optionSearchEngine = SearchEngineCombo.SelectedItem as string ?? Settings.EverythingEngine;
        _settings.everythingAppend = EverythingAppendBox.Text;

        _context.API.SaveSettingJsonStorage<Settings>();
        _context.API.ShowMsg("Saved", "Settings saved.");
    }
}
