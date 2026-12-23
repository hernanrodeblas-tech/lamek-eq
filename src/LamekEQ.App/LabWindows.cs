using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using LamekEQ.App.Controls;
using LamekEQ.App.Services;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App;

/// <summary>Hearing test and its result. Closing it stops the sound and gives the output its profile back.</summary>
public partial class EarFitWindow : Window
{
    private readonly EarFitViewModel _vm;

    public EarFitWindow(EarFitViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        vm.PropertyChanged += OnChanged;
        Closed += (_, _) => { vm.PropertyChanged -= OnChanged; vm.Dispose(); };
        DrawCurves();
        // Space answers wherever the focus is; held down it is one answer, not many.
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Space || !vm.IsRunning) return;
            e.Handled = true;
            if (!e.IsRepeat) vm.HeardCommand.Execute(null);
        };
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(EarFitViewModel.LeftCurve) or nameof(EarFitViewModel.RightCurve)) DrawCurves();
    }

    private void DrawCurves() => Graph.Series =
        [new GraphSeries(_vm.LeftCurve, ThemeManager.Current.Accent, 2.4), new GraphSeries(_vm.RightCurve, ThemeManager.Current.Warn, 2.4)];

    private void OnApply(object sender, RoutedEventArgs e) { if (_vm.Apply()) Close(); }
    private void OnClose(object sender, RoutedEventArgs e) => Close();
}

/// <summary>Blind comparison. Keys 1 and 2 switch, so the eyes can stay closed.</summary>
public partial class BlindTestWindow : Window
{
    private readonly BlindTestViewModel _vm;

    public BlindTestWindow(BlindTestViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        Closed += (_, _) => vm.Dispose();
        PreviewKeyDown += (_, e) =>
        {
            if (!vm.IsRunning || e.IsRepeat) return;
            var which = e.Key switch { Key.D1 or Key.NumPad1 or Key.Left => "1", Key.D2 or Key.NumPad2 or Key.Right => "2", _ => null };
            if (which is null) return;
            e.Handled = true;
            vm.ListenCommand.Execute(which);
        };
    }

    private void OnUse(object sender, RoutedEventArgs e) { if (_vm.UseWinner()) Close(); }
    private void OnClose(object sender, RoutedEventArgs e) => Close();
}

/// <summary>The tone tuner. Keys 1 and 2 switch here too.</summary>
public partial class TasteWindow : Window
{
    private readonly TasteViewModel _vm;

    public TasteWindow(TasteViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        Closed += (_, _) => vm.Dispose();
        PreviewKeyDown += (_, e) =>
        {
            if (vm.IsChoosing || e.IsRepeat) return;
            var which = e.Key switch { Key.D1 or Key.NumPad1 or Key.Left => "1", Key.D2 or Key.NumPad2 or Key.Right => "2", _ => null };
            if (which is null) return;
            e.Handled = true;
            vm.ListenCommand.Execute(which);
        };
    }

    private void OnApply(object sender, RoutedEventArgs e) { if (_vm.Apply()) Close(); }
    private void OnClose(object sender, RoutedEventArgs e) => Close();
}

/// <summary>Earlier versions of a profile.</summary>
public partial class HistoryWindow : Window
{
    private readonly HistoryViewModel _vm;

    public HistoryWindow(HistoryViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        Closed += (_, _) => vm.Dispose();
    }

    private void OnRestore(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not VersionItem item) return;
        _vm.Restore(item);
        Close();
    }

    private void OnClear(object sender, RoutedEventArgs e) => _vm.Clear();
    private void OnClose(object sender, RoutedEventArgs e) => Close();
}

/// <summary>The 3D stage and its challenge.</summary>
public partial class StageWindow : Window
{
    public StageWindow(StageViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        Stage.Pointed += vm.PointAt;
        Closed += (_, _) => vm.Dispose();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
