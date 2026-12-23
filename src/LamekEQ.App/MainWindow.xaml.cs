using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LamekEQ.App.ViewModels;

namespace LamekEQ.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // In a narrow window the output's name needs the room: "Customize panel" keeps only its icon.
        // In a low one, what plays now leaves more of it to the settings.
        SizeChanged += (_, _) => { CustomizeToggle.Tag = EffectsSwitch.Tag = ActualWidth < 1140 ? "narrow" : null; LiveGraph.Height = Math.Clamp(84 + (ActualHeight - 780) * 0.3, 84, 260); };
        ProfileBar.SizeChanged += (_, _) => ProfileBar.Tag = ProfileBar.ActualWidth < 820 ? "narrow" : null;
        CockpitModes.SizeChanged += (_, _) => CockpitModes.Tag = CockpitModes.ActualWidth < 760 ? "narrow" : null;
        DashboardScroll.SizeChanged += (_, _) => FitCockpit();
        CockpitRoot.SizeChanged += (_, _) => FitCockpit();

        // The analyser only listens while the window is actually on screen.
        IsVisibleChanged += (_, _) => UpdateOnScreen();
        StateChanged += (_, _) => UpdateOnScreen();
        DataContextChanged += (_, _) => UpdateOnScreen();
        // Opening a group, or going back to the list of groups, starts at the top of the panel.
        DataContextChanged += (_, e) =>
        {
            if (e.NewValue is MainViewModel vm)
            {
                vm.Dashboard.PropertyChanged += (_, p) =>
                {
                    if (p.PropertyName is nameof(DashboardViewModel.OpenGroup) or nameof(DashboardViewModel.Layout))
                        DashboardScroll.ScrollToHome();
                };
                vm.Dashboard.Chain.PropertyChanged += (_, p) => { if (p.PropertyName is nameof(ChainViewModel.Current)) DashboardScroll.ScrollToHome(); };
                vm.Dashboard.Index.PropertyChanged += (_, p) => { if (p.PropertyName is nameof(IndexViewModel.Current)) DashboardScroll.ScrollToHome(); };
                vm.Dashboard.Panel.Chosen += () => Dispatcher.BeginInvoke(ShowDetail, System.Windows.Threading.DispatcherPriority.Loaded);
            }
        };
    }

    /// <summary>Cockpit: the tiles take the height left over, so that everything ends at the foot of the window (within reason).</summary>
    private void FitCockpit()
    {
        if (!CockpitRoot.IsVisible || CockpitHost.ActualHeight <= 0) return;
        const double detail = 100; // the slim bar with the main setting, and its margins: opening a whole card must not shrink the tiles
        double rest = CockpitRoot.ActualHeight - CockpitHost.ActualHeight - CockpitDetail.ActualHeight - CockpitDetail.Margin.Top - CockpitDetail.Margin.Bottom;
        double height = Math.Clamp(DashboardScroll.ActualHeight - rest - detail, 0, 500);
        if (Math.Abs(CockpitHost.MinHeight - height) > 1) CockpitHost.MinHeight = height;
    }

    /// <summary>Cockpit: the chosen function's settings, or at least their beginning, in view.</summary>
    private void ShowDetail()
    {
        if (CockpitDetail.IsVisible) CockpitDetail.BringIntoView(new Rect(0, 0, 1, Math.Min(CockpitDetail.ActualHeight, 220)));
    }

    private void UpdateOnScreen()
    {
        if (DataContext is not MainViewModel vm) return;
        bool onScreen = IsVisible && WindowState != WindowState.Minimized;
        vm.Analyzer.Active = onScreen;
        vm.Mixer.Active = onScreen;
    }

    // ───────────── Output list: drag to reorder, double-click to use in Windows ─────────────

    private Point _pressedAt;
    private DeviceItemViewModel? _pressed;

    /// <summary>The output under the mouse (walks up from whatever element was hit to its list item).</summary>
    private static DeviceItemViewModel? DeviceAt(object source)
    {
        for (var d = source as DependencyObject; d is not null;
             d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is ListBoxItem item) return item.DataContext as DeviceItemViewModel;
        return null;
    }

    private void OnDevicePress(object sender, MouseButtonEventArgs e)
    {
        _pressedAt = e.GetPosition(this);
        // A press on a row's own buttons (sort mode arrows, eye) is a click, not the start of a drag.
        _pressed = IsInButton(e.OriginalSource) ? null : DeviceAt(e.OriginalSource);
    }

    private static bool IsInButton(object source)
    {
        for (var d = source as DependencyObject; d is not null and not ListBoxItem;
             d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is System.Windows.Controls.Primitives.ButtonBase) return true;
        return false;
    }

    private InsertionAdorner? _insertion;

    private void OnDeviceDrag(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _pressed is null) return;
        var delta = e.GetPosition(this) - _pressedAt;
        if (Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance * 2) return;
        var dragged = _pressed;
        _pressed = null;
        // While dragging: the row fades, and a line shows where it will land.
        var row = DeviceList.ItemContainerGenerator.ContainerFromItem(dragged) as UIElement;
        if (row is not null) row.Opacity = 0.35;
        if (AdornerLayer.GetAdornerLayer(DeviceList) is { } layer) layer.Add(_insertion = new InsertionAdorner(DeviceList));
        try { DragDrop.DoDragDrop(DeviceList, dragged, DragDropEffects.Move); }
        finally
        {
            if (row is not null) row.Opacity = 1;
            if (_insertion is not null) { AdornerLayer.GetAdornerLayer(DeviceList)?.Remove(_insertion); _insertion = null; }
        }
    }

    /// <summary>Where a drop at this point would insert: before row i (0…Count), and the line's height in the list.</summary>
    private (int Index, double Y) InsertionPoint(DragEventArgs e)
    {
        int count = DeviceList.Items.Count;
        double lastBottom = 0;
        for (int i = 0; i < count; i++)
        {
            if (DeviceList.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement row || !row.IsVisible) continue;
            var top = row.TranslatePoint(new Point(0, 0), DeviceList).Y;
            lastBottom = top + row.ActualHeight;
            if (e.GetPosition(row).Y < row.ActualHeight / 2) return (i, top - 3);
        }
        return (count, lastBottom + 3);
    }

    private void OnDeviceDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(DeviceItemViewModel)) is null) { e.Effects = DragDropEffects.None; e.Handled = true; return; }
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
        var (_, y) = InsertionPoint(e);
        _insertion?.Show(y);
        // Near the top or bottom edge the list scrolls by itself, so any row can reach any place in one drag.
        if (FindScrollViewer(DeviceList) is { } scroll)
        {
            double at = e.GetPosition(DeviceList).Y, edge = 36;
            if (at < edge) scroll.ScrollToVerticalOffset(scroll.VerticalOffset - (edge - at) / 2);
            else if (at > DeviceList.ActualHeight - edge) scroll.ScrollToVerticalOffset(scroll.VerticalOffset + (at - DeviceList.ActualHeight + edge) / 2);
        }
    }

    private void OnDeviceDragLeave(object sender, DragEventArgs e) => _insertion?.Hide();

    private void OnDeviceDrop(object sender, DragEventArgs e)
    {
        _insertion?.Hide();
        if (DataContext is not MainViewModel vm || e.Data.GetData(typeof(DeviceItemViewModel)) is not DeviceItemViewModel dragged) return;
        int from = vm.Devices.IndexOf(dragged);
        var (index, _) = InsertionPoint(e);
        // Inserting below its own place: the row itself leaves a gap first.
        int to = index > from ? index - 1 : index;
        vm.MoveDevice(dragged, to);
        DeviceList.SelectedItem = dragged;
        DeviceList.ScrollIntoView(dragged);
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is ScrollViewer s) return s;
            if (FindScrollViewer(child) is { } found) return found;
        }
        return null;
    }

    /// <summary>The accent line drawn between two rows while dragging, where the dragged output would land.</summary>
    private sealed class InsertionAdorner(UIElement list) : Adorner(list)
    {
        private double? _y;

        public void Show(double y) { if (_y != y) { _y = y; InvalidateVisual(); } }
        public void Hide() { if (_y is not null) { _y = null; InvalidateVisual(); } }

        protected override void OnRender(DrawingContext dc)
        {
            if (_y is not { } y) return;
            var brush = (Brush?)TryFindResource("Accent") ?? Brushes.DodgerBlue;
            double w = ((FrameworkElement)AdornedElement).ActualWidth;
            y = Math.Clamp(y, 1.5, ((FrameworkElement)AdornedElement).ActualHeight - 1.5);
            dc.DrawRoundedRectangle(brush, null, new Rect(6, y - 1.5, Math.Max(0, w - 12), 3), 1.5, 1.5);
            dc.DrawEllipse(brush, null, new Point(6, y), 4, 4);
        }
    }

    private void OnDeviceDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm && !IsInButton(e.OriginalSource) && DeviceAt(e.OriginalSource) is { } device) vm.UseDeviceCommand.Execute(device);
    }
}
