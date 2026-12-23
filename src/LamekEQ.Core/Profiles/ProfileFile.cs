using System.Text.Json;
using System.Text.Json.Nodes;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Profiles;

/// <summary>
/// A profile saved on its own (*.lamekeq; files from before the rename, *.oaprofile, are read too): to keep a copy, move it to another PC or share it. Plain JSON, the same
/// shape the settings file uses, inside a small envelope that says what it is.
/// </summary>
public static class ProfileFile
{
    public const string Extension = ".lamekeq";
    /// <summary>Extension and format of profiles saved while the app was called OpenAural; still read.</summary>
    public const string LegacyExtension = ".oaprofile";
    private const string Format = "lamekeq-profile";
    private const string LegacyFormat = "openaural-profile";

    /// <summary>Open-file dialog pattern: current and former extension.</summary>
    public static string OpenPattern => $"*{Extension};*{LegacyExtension}";

    /// <summary>Writes the profile without the listener's hearing fit: it is about a person, not about the sound.</summary>
    public static void Save(Profile profile, string path)
    {
        var envelope = new JsonObject
        {
            ["format"] = Format,
            ["version"] = 1,
            ["profile"] = JsonSerializer.SerializeToNode(profile with { HearingFit = null }, SettingsStore.JsonOptions),
        };
        File.WriteAllText(path, envelope.ToJsonString(SettingsStore.JsonOptions));
    }

    /// <summary>
    /// Reads a saved profile as a new one (fresh id). A head file (SOFA or HeSuVi) that does not exist on this PC is
    /// dropped, so the 3D falls back to the built-in model instead of failing. Throws <see cref="InvalidDataException"/>
    /// for anything that is not a profile file.
    /// </summary>
    public static Profile Load(string path)
    {
        JsonNode? root;
        try { root = JsonNode.Parse(File.ReadAllText(path)); }
        catch (JsonException ex) { throw new InvalidDataException(ex.Message, ex); }
        if (root?["format"]?.GetValue<string>() is not (Format or LegacyFormat) || root["profile"] is not JsonObject body)
            throw new InvalidDataException("not a Lamek EQ profile");
        Profile profile;
        try { profile = body.Deserialize<Profile>(SettingsStore.JsonOptions) ?? throw new InvalidDataException("empty profile"); }
        catch (JsonException ex) { throw new InvalidDataException(ex.Message, ex); }

        var surround = profile.Surround;
        if (surround.HrtfFile is { } head && !File.Exists(SofaHrtf.ResolvePath(head)))
            surround = surround with { HrtfFile = null, HrtfName = null };
        return profile with { HearingFit = null, Id = Guid.NewGuid().ToString("N"), Surround = surround };
    }
}
