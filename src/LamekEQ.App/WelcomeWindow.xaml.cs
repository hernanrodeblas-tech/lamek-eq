using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App;

/// <summary>The first-start assistant. Pages change with a short fade (none if Windows has its animations turned off).</summary>
public partial class WelcomeWindow : Window
{
    public WelcomeWindow(WelcomeViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.PropertyChanged += OnChanged;
        Loaded += (_, _) => Fade(PageHost, fromY: 14, ms: 380);
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WelcomeViewModel.Page)) Fade(PageHost, fromY: 8, ms: 240);
    }

    /// <summary>Fades an element in and slides it up a few pixels.</summary>
    private void Fade(UIElement element, double fromY, int ms)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var duration = TimeSpan.FromMilliseconds(ms);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        PageShift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, new DoubleAnimation(fromY, 0, duration) { EasingFunction = ease });
    }

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
