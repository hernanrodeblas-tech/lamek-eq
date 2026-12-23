using CommunityToolkit.Mvvm.ComponentModel;
using LamekEQ.App.Localization;
using LamekEQ.Core.Profiles;

namespace LamekEQ.App.ViewModels;

/// <summary>One tile of the sound mode selector.</summary>
public sealed partial class ModeOption : ObservableObject
{
    public ModeOption(SoundMode mode)
    {
        Mode = mode;
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(Name));
    }

    public SoundMode Mode { get; }
    public string Name => Loc.T("Mode" + Mode);

    /// <summary>Segoe Fluent Icons / MDL2 Assets glyph.</summary>
    public string Glyph => Mode switch
    {
        SoundMode.Fidelity => "", // headphones
        SoundMode.Music => "",    // music note
        SoundMode.Movie => "",    // film
        SoundMode.Game => "",     // game controller
        SoundMode.Voice => "",    // microphone
        SoundMode.Taste => "\uEB52",    // heart
        _ => "",                  // equalizer
    };

    [ObservableProperty] private bool _isSelected;

    public override string ToString() => Name;
}
