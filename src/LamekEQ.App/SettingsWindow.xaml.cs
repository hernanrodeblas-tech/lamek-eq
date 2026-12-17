using System.Windows;
using LamekEQ.App.Localization;

namespace LamekEQ.App;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        UpdateAbout();
        Loc.Instance.LanguageChanged += UpdateAbout;
        Closed += (_, _) => Loc.Instance.LanguageChanged -= UpdateAbout;
    }

    private void UpdateAbout()
    {
        var v = typeof(SettingsWindow).Assembly.GetName().Version;
        AboutText.Text = Loc.F("About", v is null ? "" : $"{v.Major}.{v.Minor}.{v.Build}");
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
