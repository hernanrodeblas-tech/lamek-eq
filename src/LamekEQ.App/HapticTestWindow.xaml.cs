using System.Windows;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App;

/// <summary>Vibration test (see <see cref="HapticTestViewModel"/>). Closing it stops any sound and ends the bypass.</summary>
public partial class HapticTestWindow : Window
{
    public HapticTestWindow(HapticTestViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Closed += (_, _) => vm.Dispose();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
