using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LamekEQ.App.Localization;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App;

/// <summary>
/// The guided tour over the real window: each step dims everything but one part (with a ring around it) and explains it
/// in a bubble beside it. Next / Back / Skip, Esc to leave, arrow keys to move; it follows the window when resized.
/// </summary>
public partial class MainWindow
{
    private sealed record TourStepInfo(Func<FrameworkElement?> Target, string Key);

    private List<TourStepInfo>? _tour;
    private int _tourIndex;

    public void StartTour()
    {
        if (DataContext is MainViewModel vm)
        {
            // The parts the tour points at must be on screen: the full side list, and no customizing.
            vm.IsSidebarCollapsed = false;
            vm.Dashboard.IsCustomizing = false;
        }
        _tour =
        [
            new(() => SidebarHeader, "TourIntro"),
            new(() => DeviceList, "TourOutputs"),
            new(() => EngineStatus, "TourEngine"),
            new(() => ProfileBar, "TourProfiles"),
            new(() => EffectsSwitch, "TourEffects"),
            new(() => DashboardScroll, "TourCards"),
            new(() => CustomizeToggle, "TourCustomize"),
            new(() => null, "TourTray"),
        ];
        _tourIndex = 0;
        TourLayer.Visibility = Visibility.Visible;
        SizeChanged += OnTourResize;
        PreviewKeyDown += OnTourKey;
        Dispatcher.BeginInvoke(ShowTourStep, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void EndTour()
    {
        TourLayer.Visibility = Visibility.Collapsed;
        SizeChanged -= OnTourResize;
        PreviewKeyDown -= OnTourKey;
        _tour = null;
    }

    private void OnTourNext(object sender, RoutedEventArgs e)
    {
        if (_tour is null) return;
        if (_tourIndex >= _tour.Count - 1) { EndTour(); return; }
        _tourIndex++;
        ShowTourStep();
    }

    private void OnTourBack(object sender, RoutedEventArgs e)
    {
        if (_tour is null || _tourIndex == 0) return;
        _tourIndex--;
        ShowTourStep();
    }

    private void OnTourSkip(object sender, RoutedEventArgs e) => EndTour();

    private void OnTourResize(object sender, SizeChangedEventArgs e) => PlaceTour(animate: false);

    private void OnTourKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: EndTour(); e.Handled = true; break;
            case Key.Right or Key.Enter: OnTourNext(this, e); e.Handled = true; break;
            case Key.Left: OnTourBack(this, e); e.Handled = true; break;
        }
    }

    private void ShowTourStep()
    {
        if (_tour is null) return;
        var step = _tour[_tourIndex];
        TourStep.Text = Loc.F("TourStepOf", _tourIndex + 1, _tour.Count);
        TourTitle.Text = Loc.T(step.Key + "Title");
        TourBody.Text = Loc.T(step.Key);
        TourBack.Content = Loc.T("WelcomeBack");
        TourBack.Visibility = _tourIndex == 0 ? Visibility.Collapsed : Visibility.Visible;
        TourSkip.Content = Loc.T("TourSkip");
        TourSkip.Visibility = _tourIndex == _tour.Count - 1 ? Visibility.Collapsed : Visibility.Visible;
        TourNext.Content = Loc.T(_tourIndex == _tour.Count - 1 ? "TourDone" : "TourNext");
        PlaceTour(animate: true);
        TourNext.Focus();
    }

    /// <summary>Cuts the hole around the target, puts the ring on it and the bubble beside it (inside the window).</summary>
    private void PlaceTour(bool animate)
    {
        if (_tour is null) return;
        UpdateLayout();
        double w = TourLayer.ActualWidth, h = TourLayer.ActualHeight;
        var full = new RectangleGeometry(new Rect(0, 0, w, h));
        var target = _tour[_tourIndex].Target();
        Rect? hole = null;
        if (target is { IsVisible: true, ActualWidth: > 0 } && target.FindCommonVisualAncestor(TourLayer) is not null)
        {
            // The target and the layer are siblings in the window: TransformToVisual, not TransformToAncestor.
            var r = target.TransformToVisual(TourLayer).TransformBounds(new Rect(0, 0, target.ActualWidth, target.ActualHeight));
            r.Inflate(6, 6);
            r.Intersect(new Rect(4, 4, Math.Max(0, w - 8), Math.Max(0, h - 8)));
            if (!r.IsEmpty) hole = r;
        }

        TourBubble.Measure(new Size(TourBubble.Width, double.PositiveInfinity));
        double bw = TourBubble.Width, bh = TourBubble.DesiredSize.Height;
        double bx, by;
        if (hole is { } rect)
        {
            TourDim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, full, new RectangleGeometry(rect, 10, 10));
            TourRing.Visibility = Visibility.Visible;
            TourRing.Width = rect.Width;
            TourRing.Height = rect.Height;
            Canvas.SetLeft(TourRing, rect.Left);
            Canvas.SetTop(TourRing, rect.Top);
            // Beside the target where there is room (right, left), else below or above; always inside the window.
            if (rect.Right + 16 + bw <= w) { bx = rect.Right + 16; by = rect.Top; }
            else if (rect.Left - 16 - bw >= 0) { bx = rect.Left - 16 - bw; by = rect.Top; }
            else if (rect.Bottom + 16 + bh <= h) { bx = rect.Left; by = rect.Bottom + 16; }
            else { bx = rect.Left; by = rect.Top - 16 - bh; }
            if (rect.Height > h * 0.6) by = rect.Top + 24; // a tall target (the panel): the bubble near its top
        }
        else
        {
            TourDim.Data = full;
            TourRing.Visibility = Visibility.Collapsed;
            bx = (w - bw) / 2;
            by = (h - bh) / 2;
        }
        Canvas.SetLeft(TourBubble, Math.Clamp(bx, 12, Math.Max(12, w - bw - 12)));
        Canvas.SetTop(TourBubble, Math.Clamp(by, 12, Math.Max(12, h - bh - 12)));

        if (animate && SystemParameters.ClientAreaAnimation)
        {
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            TourBubble.BeginAnimation(OpacityProperty, fade);
            TourRing.BeginAnimation(OpacityProperty, fade);
        }
    }
}
