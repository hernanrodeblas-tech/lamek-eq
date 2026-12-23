using System.Globalization;
using System.Text;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;

namespace LamekEQ.Core.Apo;

/// <summary>
/// Turns <see cref="AppSettings"/> into Equalizer APO configuration:
/// <c>&lt;config&gt;\LamekEQ\lamekeq.txt</c> (included once from config.txt) plus, per device,
/// the virtualiser impulse responses for every supported sample rate.
/// Each device gets its own <c>Device:</c> section, so profiles keep working when this app is closed.
/// </summary>
public sealed class ApoConfigWriter(string configDirectory)
{
    public const string FolderName = "LamekEQ";
    public const string MainFileName = "lamekeq.txt";
    private const string IncludeComment = "# Lamek EQ: perfiles por dispositivo (lo gestiona la app Lamek EQ)";

    public string ConfigDirectory { get; } = configDirectory;
    public string OurDirectory => Path.Combine(ConfigDirectory, FolderName);
    public string MainFile => Path.Combine(OurDirectory, MainFileName);
    public string ConfigTxt => Path.Combine(ConfigDirectory, "config.txt");
    public string IncludeLine => $"Include: {MainFile}";

    /// <summary>The built Lamek EQ DSP plugin (shipped next to the app). Null or missing: boost and night mode are skipped.</summary>
    public string? PluginSource { get; init; }

    /// <summary>After <see cref="Write"/>: a profile wanted the DSP plugin but <see cref="PluginSource"/> was not found.</summary>
    public bool PluginMissing { get; private set; }

    public const string PluginPrefix = "LamekEQDsp-";

    /// <summary>True when config.txt already includes our file.</summary>
    public bool IsIncluded() =>
        File.Exists(ConfigTxt) &&
        File.ReadLines(ConfigTxt).Any(l => l.Trim().Equals(IncludeLine, StringComparison.OrdinalIgnoreCase));

    public string StockBackup => Path.Combine(ConfigDirectory, "config.txt.antes-de-lamekeq");

    /// <summary>
    /// Equalizer APO ships a demo config.txt (−6 dB preamp, a 20/45 Hz bass boost from example.txt and a flat
    /// GraphicEQ) that applies to every device. True when config.txt is still exactly that demo.
    /// </summary>
    public static bool IsStockDemo(string configText)
    {
        var lines = configText.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')).ToArray();
        return lines.Length == 3
            && lines[0].Equals("Preamp: -6 dB", StringComparison.OrdinalIgnoreCase)
            && lines[1].Equals("Include: example.txt", StringComparison.OrdinalIgnoreCase)
            && lines[2].StartsWith("GraphicEQ:", StringComparison.OrdinalIgnoreCase)
            && lines[2]["GraphicEQ:".Length..].Split(';').All(p => p.Trim().Split(' ') is [_, "0"]);
    }

    /// <summary>
    /// True when config.txt holds settings of its own besides our Include (they apply on top of Lamek EQ,
    /// to every device).
    /// </summary>
    public bool HasForeignSettings()
    {
        if (!File.Exists(ConfigTxt)) return false;
        return File.ReadLines(ConfigTxt).Select(l => l.Trim())
            .Any(l => l.Length > 0 && !l.StartsWith('#') && !l.Equals(IncludeLine, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// HeSuVi (its own program) is switched on in config.txt: an Include of its hesuvi.txt. Its virtualisation would
    /// then run on every output on top of Lamek EQ's 3D, which uses HeSuVi files only as room profiles.
    /// </summary>
    public bool HasActiveHesuvi() => File.Exists(ConfigTxt) && IsActiveHesuviText(File.ReadAllText(ConfigTxt));

    public static bool IsActiveHesuviText(string configText) =>
        configText.Split('\n').Select(l => l.Trim()).Any(IsHesuviInclude);

    private static bool IsHesuviInclude(string line) =>
        line.StartsWith("Include:", StringComparison.OrdinalIgnoreCase) && line.Contains("hesuvi", StringComparison.OrdinalIgnoreCase);

    /// <summary>config.txt with HeSuVi's Include lines commented out (re-enabled by deleting the "# " in front).</summary>
    public static string WithoutHesuvi(string configText) => string.Join("\n",
        configText.Split('\n').Select(l => IsHesuviInclude(l.Trim()) ? "# Lamek EQ (HeSuVi desactivado): " + l.TrimStart() : l));

    /// <summary>Switches HeSuVi off in config.txt (needs write access, like the connection).</summary>
    public void DisableHesuvi()
    {
        if (HasActiveHesuvi()) AtomicFile.WriteAllText(ConfigTxt, WithoutHesuvi(File.ReadAllText(ConfigTxt)));
    }

    /// <summary>
    /// Hooks our file into config.txt (needs write access to it). Idempotent. If config.txt is still the stock
    /// demo, it is saved as <see cref="StockBackup"/> and replaced; otherwise our Include is appended and the
    /// user's own settings are left untouched.
    /// </summary>
    public void EnsureIncluded()
    {
        Directory.CreateDirectory(OurDirectory);
        if (!File.Exists(MainFile)) AtomicFile.WriteAllText(MainFile, "# Lamek EQ: todavía no hay perfiles\n");
        // After the rename from OpenAural the old Include goes first: with both, every device would be processed twice.
        if (HasLegacyInclude())
        {
            AtomicFile.WriteAllText(ConfigTxt, WithoutLegacyInclude(File.ReadAllText(ConfigTxt)));
            TryRemoveLegacyFolder();
        }
        if (IsIncluded()) return;
        var existing = File.Exists(ConfigTxt) ? File.ReadAllText(ConfigTxt) : "";
        var block = $"{IncludeComment}{Environment.NewLine}{IncludeLine}{Environment.NewLine}";
        if (IsStockDemo(existing))
        {
            File.Copy(ConfigTxt, StockBackup, overwrite: true);
            AtomicFile.WriteAllText(ConfigTxt,
                $"# La configuración de demostración de Equalizer APO está guardada en {Path.GetFileName(StockBackup)}{Environment.NewLine}{block}");
            return;
        }
        var sep = existing.Length == 0 || existing.EndsWith('\n') ? "" : Environment.NewLine;
        File.AppendAllText(ConfigTxt, sep + block);
    }

    /// <summary>
    /// Uninstalling: our Include line (and its comment) leave config.txt, the rest of the user's lines stay, and our
    /// folder goes. Returns false when something could not be removed (a plugin the audio engine still holds open).
    /// </summary>
    public bool Remove()
    {
        if (File.Exists(ConfigTxt))
        {
            var text = File.ReadAllText(ConfigTxt);
            var nl = text.Contains("\r\n") ? "\r\n" : "\n";
            var kept = text.Split('\n').Select(l => l.TrimEnd('\r'))
                .Where(l => !l.Trim().Equals(IncludeLine, StringComparison.OrdinalIgnoreCase) && l.Trim() != IncludeComment && !IsLegacyLine(l));
            var cleaned = string.Join(nl, kept).TrimEnd('\r', '\n') + nl;
            if (cleaned != text) AtomicFile.WriteAllText(ConfigTxt, cleaned);
        }
        bool ok = true;
        foreach (var dir in new[] { OurDirectory, Path.Combine(ConfigDirectory, LegacyFolderName) })
        {
            if (!Directory.Exists(dir)) continue;
            try { Directory.Delete(dir, recursive: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { ok = false; }
        }
        return ok;
    }

    // ───────────── The app's former name ─────────────

    /// <summary>Folder and file the app used while it was called OpenAural.</summary>
    public const string LegacyFolderName = "OpenAural";
    private const string LegacyMainFileName = "openaural.txt";

    private static bool IsLegacyLine(string line)
    {
        var t = line.Trim();
        return t.StartsWith("# OpenAural:", StringComparison.OrdinalIgnoreCase)
            || (t.StartsWith("Include:", StringComparison.OrdinalIgnoreCase)
                && t.Replace('/', '\\').EndsWith($"\\{LegacyFolderName}\\{LegacyMainFileName}", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>True while config.txt still includes the file of the app's former name.</summary>
    public bool HasLegacyInclude() =>
        File.Exists(ConfigTxt) && File.ReadLines(ConfigTxt).Any(l => IsLegacyLine(l) && l.TrimStart().StartsWith("Include:", StringComparison.OrdinalIgnoreCase));

    /// <summary>config.txt without the former name's Include and its comment line; everything else as it was.</summary>
    public static string WithoutLegacyInclude(string configText)
    {
        var nl = configText.Contains("\r\n") ? "\r\n" : "\n";
        var lines = configText.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        bool endsWithNewline = configText.EndsWith('\n');
        if (endsWithNewline) lines.RemoveAt(lines.Count - 1);
        var kept = lines.Where(l => !IsLegacyLine(l)).ToList();
        return string.Join(nl, kept) + (endsWithNewline && kept.Count > 0 ? nl : "");
    }

    /// <summary>
    /// The former name's folder: its profiles and plugin copies are no longer read. Removed if possible; a plugin
    /// Equalizer APO still holds open stays until the next restart, which does no harm.
    /// </summary>
    private void TryRemoveLegacyFolder()
    {
        var legacy = Path.Combine(ConfigDirectory, LegacyFolderName);
        if (!Directory.Exists(legacy)) return;
        try { Directory.Delete(legacy, recursive: true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Folder (relative to <see cref="OurDirectory"/>) holding a device's impulse responses.</summary>
    public static string DeviceFolder(string endpointGuid)
    {
        var clean = new string(endpointGuid.Where(char.IsAsciiHexDigit).ToArray()).ToLowerInvariant();
        return "dev-" + (clean.Length >= 12 ? clean[^12..] : clean);
    }

    /// <summary>Per device: the 3D settings whose impulse responses are on disk, and their 48 kHz set.</summary>
    private readonly Dictionary<string, (SurroundSettings Settings, SpatialIrSet At48k)> _written = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The last few 3D settings' impulse responses: going back to one (comparing two profiles) then only writes files,
    /// which takes a few ms, instead of rendering its room again at every sample rate.
    /// </summary>
    private readonly LinkedList<(SurroundSettings Settings, IReadOnlyDictionary<int, SpatialIrSet> Sets)> _recent = new();

    private IReadOnlyDictionary<int, SpatialIrSet> SetsFor(SurroundSettings s)
    {
        for (var node = _recent.First; node is not null; node = node.Next)
            if (node.Value.Settings == s)
            {
                _recent.Remove(node);
                _recent.AddFirst(node);
                return node.Value.Sets;
            }
        var sets = new System.Collections.Concurrent.ConcurrentDictionary<int, SpatialIrSet>();
        Parallel.ForEach(SpatialIrGenerator.SupportedSampleRates, rate => sets[rate] = SpatialIrGenerator.Generate(s, rate));
        _recent.AddFirst((s, sets));
        if (_recent.Count > 3) _recent.RemoveLast();
        return sets;
    }

    /// <summary>
    /// Writes impulse responses and the main config file. Returns the generated text.
    /// Impulse responses are only regenerated when that device's 3D settings change (EQ edits are instant).
    /// </summary>
    public string Write(AppSettings settings)
    {
        Directory.CreateDirectory(OurDirectory);
        var spatialFor = new Dictionary<string, SpatialIrSet>();
        var keepFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var device in settings.Devices.Where(d => d.ActiveProfile is { Enabled: true, Surround.Enabled: true }))
        {
            var folder = DeviceFolder(device.EndpointGuid);
            keepFolders.Add(folder);
            var dir = Path.Combine(OurDirectory, folder);
            var surround = device.ActiveProfile!.Surround;
            if (_written.TryGetValue(device.EndpointGuid, out var cached) && cached.Settings == surround &&
                SpatialIrGenerator.SupportedSampleRates.All(r => File.Exists(Path.Combine(dir, $"side_{r}.wav"))))
            {
                spatialFor[device.EndpointGuid] = cached.At48k;
                continue;
            }

            Directory.CreateDirectory(dir);
            var sets = SetsFor(surround);
            foreach (var rate in SpatialIrGenerator.SupportedSampleRates)
            {
                var set = sets[rate];
                WavWriter.Write(Path.Combine(dir, $"mid_{rate}.wav"), set.Mid, rate);
                WavWriter.Write(Path.Combine(dir, $"side_{rate}.wav"), set.Side, rate);
                if (rate == 48000)
                {
                    spatialFor[device.EndpointGuid] = set;
                    _written[device.EndpointGuid] = (surround, set);
                }
            }
        }

        string? plugin = null;
        PluginMissing = false;
        if (settings.Devices.Any(d => d.ActiveProfile is { Enabled: true, UsesDspPlugin: true }) || MicrophoneActive(settings.Microphone))
        {
            plugin = DeployPlugin();
            PluginMissing = plugin is null;
        }

        var text = BuildText(settings, d => spatialFor.GetValueOrDefault(d.EndpointGuid), plugin);
        AtomicFile.WriteAllText(MainFile, text);

        // Remove impulse responses of devices that no longer use the virtualiser.
        foreach (var dir in Directory.EnumerateDirectories(OurDirectory, "dev-*"))
            if (!keepFolders.Contains(Path.GetFileName(dir)))
                try { Directory.Delete(dir, recursive: true); } catch (IOException) { /* in use: next time */ }

        return text;
    }

    /// <summary>
    /// Copies the plugin into our config folder under a name that carries its content hash, so a newer build never has
    /// to overwrite a DLL that the audio engine still has loaded; older copies are removed once they are free.
    /// Returns the absolute path, or null when there is no plugin to deploy.
    /// </summary>
    private string? DeployPlugin()
    {
        if (PluginSource is null || !File.Exists(PluginSource)) return null;
        var bytes = File.ReadAllBytes(PluginSource);
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..12].ToLowerInvariant();
        var target = Path.Combine(OurDirectory, $"{PluginPrefix}{hash}.dll");
        if (!File.Exists(target))
        {
            var temp = target + ".tmp";
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, target, overwrite: true);
        }
        foreach (var old in Directory.EnumerateFiles(OurDirectory, PluginPrefix + "*.dll"))
            if (!old.Equals(target, StringComparison.OrdinalIgnoreCase))
                try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { /* still loaded */ }
        return target;
    }

    /// <summary>The plugin's frequency parameters are 0..1 over this range.</summary>
    private const double PluginMinHz = 20, PluginMaxHz = 300;

    /// <summary>Plain-text settings for the plugin, e.g. "Boost=0.500;Night=0.250;Bass=0.000;…" (all values 0..1).</summary>
    /// <param name="preampDb">Preamp applied before the plugin (≤ 0): its level detectors add it back.</param>
    public static string PluginChunkText(Profile p, double preampDb = 0)
    {
        static double Hz(double f) => Math.Clamp((f - PluginMinHz) / (PluginMaxHz - PluginMinHz), 0, 1);
        double boost = p.Boost.Enabled ? Math.Clamp(p.Boost.GainDb / 12, 0, 1) : 0;
        double night = p.Night.Enabled ? Math.Clamp(p.Night.Amount, 0, 1) : 0;
        double bass = p.DynamicBassActive ? Math.Clamp(p.Bass.GainDb / 15, 0, 1) : 0;
        double virtualBass = p.VirtualBassActive ? Math.Clamp(p.VirtualBass.Amount, 0, 1) : 0;
        double pre = preampDb < 0 ? Math.Min(-preampDb / 30, 1) : 0;
        double exciter = p.ExciterActive ? Math.Clamp(p.Exciter.Amount, 0, 1) : 0;
        double excFreq = Math.Clamp((p.Exciter.FrequencyHz - 1000) / 9000, 0, 1);
        double haptic = p.Haptic.EffectiveAmount(p.Mode);
        // Vibration range on the plugin's 15..150 Hz log scale.
        static double HapHz(double f) => Math.Clamp(Math.Log(Math.Clamp(f, HapticSettings.MinHz, HapticSettings.MaxHz) / HapticSettings.MinHz)
                                                    / Math.Log(HapticSettings.MaxHz / HapticSettings.MinHz), 0, 1);
        var (hapLow, hapPeak, hapHigh) = p.Haptic.Range();
        return string.Create(CultureInfo.InvariantCulture,
            $"Boost={boost:0.000};Night={night:0.000};Bass={bass:0.000};BassFreq={Hz(p.Bass.FrequencyHz):0.000};Virtual={virtualBass:0.000};VirtFreq={Hz(p.VirtualBass.FrequencyHz):0.000};Pre={pre:0.000};Exciter={exciter:0.000};ExcFreq={excFreq:0.000};Haptic={haptic:0.000};HapFreq={HapHz(hapPeak):0.000};HapSynth={Math.Clamp(p.Haptic.Synth, 0, 1):0.000};HapPunch={Math.Clamp(p.Haptic.Punch, 0, 1):0.000};HapLow={HapHz(hapLow):0.000};HapHigh={HapHz(hapHigh):0.000}");
    }

    /// <summary>Settings passed to the plugin through Equalizer APO's ChunkData: <see cref="PluginChunkText"/> in base64.</summary>
    public static string PluginChunk(Profile p, double preampDb = 0) =>
        Convert.ToBase64String(Encoding.ASCII.GetBytes(PluginChunkText(p, preampDb)));

    private static bool MicrophoneActive(MicrophoneSettings m) => m.Enabled && !string.IsNullOrWhiteSpace(m.EndpointGuid);

    /// <summary>Plugin settings for the microphone: gate and gain; the limiter is always on (no clipping from the voice EQ).</summary>
    public static string MicrophoneChunkText(MicrophoneSettings m) => string.Create(CultureInfo.InvariantCulture,
        $"Boost={Math.Clamp(m.GainDb / 12, 0, 1):0.000};Night=0.000;Bass=0.000;Virtual=0.000;Pre=0.000;Exciter=0.000;Gate={Math.Clamp(m.Gate, 0, 1):0.000}");

    /// <summary>The microphone's own Device: section (capture endpoint).</summary>
    private static void AppendMicrophone(StringBuilder sb, MicrophoneSettings m, string? pluginPath)
    {
        var guid = m.EndpointGuid!.Trim();
        sb.AppendLine($"# Micrófono: {m.DisplayName}");
        sb.AppendLine($"Device: {guid.ToLowerInvariant()}; {guid.ToUpperInvariant()}");
        if (m.LowCut) sb.AppendLine("Filter: ON HPQ Fc 80 Hz Q 0.707");
        if (m.Voice > 0)
        {
            sb.AppendLine(new EqFilter(FilterType.Peak, 250, m.MudDb, 1.0).ToApoLine());
            sb.AppendLine(new EqFilter(FilterType.Peak, 3500, m.PresenceDb, 1.0).ToApoLine());
        }
        if (pluginPath is not null)
            sb.AppendLine($"VSTPlugin: Library \"{pluginPath}\" ChunkData \"{Convert.ToBase64String(Encoding.ASCII.GetBytes(MicrophoneChunkText(m)))}\"");
        sb.AppendLine();
    }

    /// <summary>Dialogue clarity: M = L + R and S = L − R, voice band up on M and down on S, then back to L/R.</summary>
    private static void AppendDialogue(StringBuilder sb, DialogueSettings d)
    {
        sb.AppendLine("If: inputChannelCount == 2");
        sb.AppendLine("Copy: L=L+R");
        sb.AppendLine("Copy: R=L+-2*R");
        sb.AppendLine("Channel: L");
        sb.AppendLine(new EqFilter(FilterType.Peak, DialogueSettings.CenterHz, d.MidGainDb, DialogueSettings.Q).ToApoLine());
        sb.AppendLine("Channel: R");
        sb.AppendLine(new EqFilter(FilterType.Peak, DialogueSettings.CenterHz, d.SideGainDb, DialogueSettings.Q).ToApoLine());
        sb.AppendLine("Channel: all");
        sb.AppendLine("Copy: L=0.5*L+0.5*R");
        sb.AppendLine("Copy: R=L+-1.0*R");
        sb.AppendLine("EndIf:");
    }

    /// <summary>Mid/side crossfeed for one sample rate: M = L + R and S = L − R, S through the shelf, then back to L/R.</summary>
    private static void AppendCrossfeed(StringBuilder sb, double strength, int rate)
    {
        sb.AppendLine("Copy: L=L+R");
        sb.AppendLine("Copy: R=L+-2*R");
        sb.AppendLine("Channel: R");
        sb.AppendLine(Crossfeed.ApoLine(strength, rate));
        sb.AppendLine("Channel: all");
        sb.AppendLine("Copy: L=0.5*L+0.5*R");
        sb.AppendLine("Copy: R=L+-1.0*R");
    }

    /// <summary>Pure text generation (no file access), used by <see cref="Write"/> and the tests.</summary>
    /// <param name="pluginPath">Absolute path of the deployed DSP plugin, or null to leave boost and night mode out.</param>
    public static string BuildText(AppSettings settings, Func<DeviceProfile, SpatialIrSet?> spatialAt48k, string? pluginPath = null)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("# Generado por Lamek EQ. No lo edites a mano: se sobrescribe al guardar.");
        sb.AppendLine();

        foreach (var device in settings.Devices)
        {
            var p = device.ActiveProfile;
            if (p is not { Enabled: true }) continue;
            var guid = device.EndpointGuid.Trim();
            sb.AppendLine($"# {device.DisplayName} — {p.Name}");
            // Equalizer APO matches patterns against "name connection GUID"; give both letter cases.
            sb.AppendLine($"Device: {guid.ToLowerInvariant()}; {guid.ToUpperInvariant()}");

            bool surround = p.Surround.Enabled;
            var spatial = surround ? spatialAt48k(device) : null;
            bool plugin = p.UsesDspPlugin && pluginPath is not null;
            // Dynamic bass runs in the plugin; without the plugin the fixed shelf is used instead.
            bool shelfInPlugin = plugin && p.DynamicBassActive;
            double preamp = ResponseCalculator.AutoPreampDb(p, spatial);
            sb.AppendLine(string.Create(inv, $"Preamp: {preamp:0.0} dB"));

            if (p.AutoEq is { Enabled: true } ae) sb.AppendLine($"# AutoEQ: {ae.Name} ({ae.Source})");
            if (p.HasChannelDifferences)
            {
                // Per-ear correction and/or balance: each channel gets its own gain and correction, then the
                // shared filters apply to both. Preamps on one channel add up in Equalizer APO.
                var (gl, gr) = p.ChannelGainsDb();
                foreach (var (ear, channel, gain) in new[] { (Ear.Left, "L", gl), (Ear.Right, "R", gr) })
                {
                    sb.AppendLine($"Channel: {channel}");
                    if (gain < 0) sb.AppendLine(string.Create(inv, $"Preamp: {gain:0.0} dB"));
                    foreach (var f in p.CorrectionFilters(ear)) sb.AppendLine(f.ToApoLine());
                }
                sb.AppendLine("Channel: all");
                foreach (var f in p.SharedFilters(shelfInPlugin)) sb.AppendLine(f.ToApoLine());
            }
            else
            {
                foreach (var f in p.CorrectionFilters(Ear.Left).Concat(p.SharedFilters(shelfInPlugin))) sb.AppendLine(f.ToApoLine());
            }

            if (p.Loudness.Enabled && p.Loudness.Amount > 0)
            {
                sb.AppendLine("# Compensación de sonoridad: sigue el volumen de Windows");
                sb.AppendLine(string.Create(inv,
                    $"LoudnessCorrection: State 1 ReferenceLevel {Math.Min(0, p.Loudness.ReferenceDb)} ReferenceOffset 0 Attenuation {Math.Clamp(p.Loudness.Amount, 0, 1):0.00}"));
            }

            if (p.DialogueActive)
            {
                sb.AppendLine("# Claridad de diálogo: banda de la voz arriba en el centro y abajo en los lados");
                AppendDialogue(sb, p.Dialogue);
            }

            if (p.CrossfeedActive)
            {
                sb.AppendLine("# Crossfeed: low shelf de primer orden sobre la señal lateral (el centro no cambia)");
                bool first = true;
                foreach (var rate in Crossfeed.SampleRates)
                {
                    sb.AppendLine($"{(first ? "If" : "ElseIf")}: sampleRate == {rate} and inputChannelCount == 2");
                    first = false;
                    AppendCrossfeed(sb, p.Crossfeed.Strength, rate);
                }
                sb.AppendLine("ElseIf: inputChannelCount == 2");
                AppendCrossfeed(sb, p.Crossfeed.Strength, 48000);
                sb.AppendLine("EndIf:");
            }

            if (surround)
            {
                var folder = DeviceFolder(device.EndpointGuid);
                sb.AppendLine("# Envolvente 3D: virtualizador binaural en dominio mid/side (solo salidas estéreo)");
                bool first = true;
                foreach (var rate in SpatialIrGenerator.SupportedSampleRates)
                {
                    sb.AppendLine($"{(first ? "If" : "ElseIf")}: sampleRate == {rate} and inputChannelCount == 2");
                    first = false;
                    // M = L + R, S = L − R. One assignment per Copy line, so evaluation order never matters.
                    sb.AppendLine("Copy: L=L+R");
                    sb.AppendLine("Copy: R=L+-2*R");
                    sb.AppendLine("Channel: L");
                    sb.AppendLine($"Convolution: {folder}/mid_{rate}.wav");
                    sb.AppendLine("Channel: R");
                    sb.AppendLine($"Convolution: {folder}/side_{rate}.wav");
                    sb.AppendLine("Channel: all");
                    // Left ear = M' + S', right ear = M' − S'.
                    sb.AppendLine("Copy: L=L+R");
                    sb.AppendLine("Copy: R=L+-2*R");
                }
                sb.AppendLine("EndIf:");
            }

            if (plugin)
            {
                sb.AppendLine("# Plugin Lamek EQ DSP (graves dinámicos y psicoacústicos, modo noche, Volumen+) con limitador (techo −1 dBFS)");
                sb.AppendLine($"VSTPlugin: Library \"{pluginPath}\" ChunkData \"{PluginChunk(p, preamp)}\"");
            }
            sb.AppendLine();
        }

        if (MicrophoneActive(settings.Microphone)) AppendMicrophone(sb, settings.Microphone, pluginPath);

        sb.AppendLine("# Restaurar: lo que venga después en config.txt vuelve a aplicarse a todos los dispositivos");
        sb.AppendLine("Device: all");
        return sb.ToString();
    }
}
