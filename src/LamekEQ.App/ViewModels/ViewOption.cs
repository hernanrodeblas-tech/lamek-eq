using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>One way of arranging the panel, to be chosen in the assistant or in Settings.</summary>
public sealed partial class ViewOption : ObservableObject
{
    private readonly DashboardViewModel _dashboard;

    public ViewOption(DashboardViewModel dashboard, DashboardLayout layout, string glyph, bool shown)
    {
        (_dashboard, Layout, Glyph, _isShown) = (dashboard, layout, glyph, shown);
        Loc.Instance.LanguageChanged += () => { OnPropertyChanged(nameof(Title)); OnPropertyChanged(nameof(Description)); };
    }

    public DashboardLayout Layout { get; }
    public string Glyph { get; }
    public string Title => Loc.T("View" + Layout);
    public string Description => Loc.T("View" + Layout + "Desc");

    /// <summary>It is offered in the selector above the panel. The one the app opens with always is.</summary>
    [ObservableProperty] private bool _isShown;
    partial void OnIsShownChanged(bool value) => _dashboard.OnViewsChanged();

    // Only ever switched on: a radio button being unchecked must not choose anything.
    public bool IsDefault { get => _dashboard.DefaultLayout == Layout; set { if (value) _dashboard.DefaultLayout = Layout; } }
    public bool CanHide => !IsDefault;
    internal void OnDefault() { OnPropertyChanged(nameof(IsDefault)); OnPropertyChanged(nameof(CanHide)); }

    public override string ToString() => Title;
}
