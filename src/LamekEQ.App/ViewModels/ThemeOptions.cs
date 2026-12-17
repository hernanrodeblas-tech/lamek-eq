using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>A value with a translated, live-updating name (for combo boxes).</summary>
public class ChoiceOption<T> : ObservableObject
{
    private readonly string _key;

    public ChoiceOption(T value, string key)
    {
        Value = value;
        _key = key;
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(Name));
    }

    public T Value { get; }
    public string Name => Loc.T(_key);
    public override string ToString() => Name;
}

/// <summary>An accent colour choice with a swatch in the shade the current theme uses.</summary>
public sealed class AccentOption : ChoiceOption<AccentColor>
{
    public AccentOption(AccentColor value) : base(value, "Accent" + value) =>
        ThemeManager.Changed += () => OnPropertyChanged(nameof(Swatch));

    public Brush Swatch
    {
        get
        {
            var (dark, light) = ThemeManager.AccentShades(Value);
            var b = new SolidColorBrush(ThemeManager.Current.IsLight ? light : dark);
            b.Freeze();
            return b;
        }
    }
}
