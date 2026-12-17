using System.Collections.Concurrent;
using System.Text;

namespace LamekEQ.Core.Dsp;

/// <summary>The virtual speakers a HeSuVi file describes, as symmetric pairs (and the centre).</summary>
public enum HesuviSpeaker { Front, Side, Back, Centre }

/// <summary>
/// A HeSuVi-style HRIR file: a WAV with the impulse response of every speaker of a 7.1 layout to each ear, so the 3D
/// is built from those responses (a captured virtualiser, a measured room, your own Impulcifer measurement…).
/// <para>
/// 14 channels, in HeSuVi's order (checked against PipeWire's sink-virtual-surround-7.1-hesuvi.conf):
/// FL-L, FL-R, SL-L, SL-R, BL-L, BL-R, FC-L, FR-R, FR-L, SR-R, SR-L, BR-R, BR-L, FC-R ("FL-R": front left speaker,
/// right ear). 7-channel files are for symmetric heads: FL-L, FL-R, SL-L, SL-R, BL-L, BL-R, FC-L, the right side
/// being their mirror. HeSuVi splits the centre between its two responses, hence a gain of 2 on it.
/// </para>
/// Only the format is read: Lamek EQ ships no such files (many are captures of commercial products).
/// </summary>
public sealed class HesuviHrir
{
    public const string Extension = ".wav";
    /// <summary>Longest response used (longer tails are cut, with a short fade).</summary>
    public const double MaxSeconds = 1.0;

    private static readonly ConcurrentDictionary<string, HesuviHrir> Cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(HesuviSpeaker, int), (double[] Ipsi, double[] Contra)> _resampled = new();

    /// <summary>The 14 channels in HeSuVi order (7-channel files already mirrored).</summary>
    private readonly double[][] _ch;

    public int SampleRate { get; }
    public int ChannelCount { get; }
    public int Length => _ch[0].Length;

    private HesuviHrir(double[][] channels, int sampleRate, int fileChannels)
    {
        _ch = channels;
        SampleRate = sampleRate;
        ChannelCount = fileChannels;
    }

    /// <summary>
    /// HRIR files of an installed HeSuVi (it unpacks into Equalizer APO's config folder, under HeSuVi\hrir). Its
    /// per-sample-rate copies (a "44" sub-folder holds the same files at 44.1 kHz) are skipped when the main one exists:
    /// Lamek EQ resamples by itself. Names are file names; sub-folder files keep their folder ("folder/name").
    /// </summary>
    public static IReadOnlyList<(string Name, string Path)> FindInstalled(string? apoConfigFolder)
    {
        if (apoConfigFolder is null) return [];
        var root = System.IO.Path.Combine(apoConfigFolder, "HeSuVi", "hrir");
        if (!Directory.Exists(root)) return [];
        try
        {
            var top = Directory.GetFiles(root, "*" + Extension).ToList();
            var names = new HashSet<string>(top.Select(System.IO.Path.GetFileName)!, StringComparer.OrdinalIgnoreCase);
            var list = top.Select(p => (System.IO.Path.GetFileNameWithoutExtension(p), p)).ToList();
            foreach (var sub in Directory.GetDirectories(root))
                foreach (var p in Directory.GetFiles(sub, "*" + Extension, SearchOption.AllDirectories))
                    if (!names.Contains(System.IO.Path.GetFileName(p)))
                        list.Add(($"{System.IO.Path.GetFileName(sub)}/{System.IO.Path.GetFileNameWithoutExtension(p)}", p));
            return list.OrderBy(f => f.Item1, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    public static bool IsHesuviPath(string? path) =>
        path is not null && path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    public static HesuviHrir LoadCached(string path) => Cache.GetOrAdd(Path.GetFullPath(path), Load);
    public static void Evict(string path) => Cache.TryRemove(Path.GetFullPath(path), out _);

    /// <summary>Reads a 7- or 14-channel WAV (16/24/32-bit integer or 32/64-bit float, plain or extensible).</summary>
    public static HesuviHrir Load(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "RIFF") throw new InvalidDataException("Not a WAV file (no RIFF header).");
        r.ReadInt32();
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "WAVE") throw new InvalidDataException("Not a WAV file (no WAVE tag).");
        int format = 0, channels = 0, rate = 0, bits = 0;
        byte[]? data = null;
        while (r.BaseStream.Position + 8 <= r.BaseStream.Length)
        {
            string id = Encoding.ASCII.GetString(r.ReadBytes(4));
            long size = r.ReadUInt32();
            long next = r.BaseStream.Position + size + (size & 1);
            if (id == "fmt ")
            {
                format = r.ReadUInt16();
                channels = r.ReadUInt16();
                rate = r.ReadInt32();
                r.ReadInt32();
                r.ReadUInt16();
                bits = r.ReadUInt16();
                if (format == 0xFFFE && size >= 40)
                {
                    r.ReadUInt16(); r.ReadUInt16(); r.ReadUInt32();
                    format = r.ReadUInt16(); // first two bytes of the sub-format GUID: 1 = PCM, 3 = float
                }
            }
            else if (id == "data")
            {
                data = r.ReadBytes((int)Math.Min(size, r.BaseStream.Length - r.BaseStream.Position));
            }
            r.BaseStream.Position = Math.Min(next, r.BaseStream.Length);
        }
        if (data is null || channels == 0) throw new InvalidDataException("The WAV file has no audio data.");
        if (channels is not (7 or 14))
            throw new InvalidDataException($"A HeSuVi file has 7 or 14 channels; this one has {channels}.");
        if (format is not (1 or 3) || (format == 1 && bits is not (16 or 24 or 32)) || (format == 3 && bits is not (32 or 64)))
            throw new InvalidDataException($"Unsupported WAV sample format ({(format == 3 ? "float" : "integer")} {bits}-bit).");
        if (rate < 8000) throw new InvalidDataException("Unsupported sample rate.");

        int bytes = bits / 8, frames = data.Length / (bytes * channels);
        frames = Math.Min(frames, (int)(MaxSeconds * rate));
        var raw = new double[channels][];
        for (int c = 0; c < channels; c++) raw[c] = new double[frames];
        for (int f = 0; f < frames; f++)
            for (int c = 0; c < channels; c++)
            {
                int at = (f * channels + c) * bytes;
                raw[c][f] = (format, bits) switch
                {
                    (3, 32) => BitConverter.ToSingle(data, at),
                    (3, 64) => BitConverter.ToDouble(data, at),
                    (1, 16) => BitConverter.ToInt16(data, at) / 32768.0,
                    (1, 24) => ((data[at] | data[at + 1] << 8 | (sbyte)data[at + 2] << 16)) / 8388608.0,
                    _ => BitConverter.ToInt32(data, at) / 2147483648.0,
                };
            }
        // A short fade where a long response was cut.
        if (data.Length / (bytes * channels) > frames)
        {
            int fade = Math.Min(frames, rate / 100);
            for (int c = 0; c < channels; c++)
                for (int i = 0; i < fade; i++) raw[c][frames - fade + i] *= 1 - (i + 1.0) / fade;
        }

        double[][] ch = channels == 14 ? raw
            : [raw[0], raw[1], raw[2], raw[3], raw[4], raw[5], raw[6], raw[0], raw[1], raw[2], raw[3], raw[4], raw[5], raw[6]];
        if (ch.All(c => c.All(v => v == 0))) throw new InvalidDataException("The file is silent.");
        return new HesuviHrir(ch, rate, channels);
    }

    /// <summary>
    /// One speaker pair at <paramref name="sampleRate"/>, made symmetric (average of the left speaker and the mirrored
    /// right one): the response at the near ear (ipsi) and at the far ear (contra). For the centre both are its
    /// response (×2, see above). Lamek EQ's 3D works on symmetric pairs (mid/side), so a lopsided file is evened out.
    /// </summary>
    public (double[] Ipsi, double[] Contra) Pair(HesuviSpeaker speaker, int sampleRate) =>
        _resampled.GetOrAdd((speaker, sampleRate), key =>
        {
            var (a, b, c, d) = key.Item1 switch
            {
                HesuviSpeaker.Front => (0, 7, 1, 8),
                HesuviSpeaker.Side => (2, 9, 3, 10),
                HesuviSpeaker.Back => (4, 11, 5, 12),
                _ => (6, 13, 6, 13),
            };
            double gain = key.Item1 == HesuviSpeaker.Centre ? 2 : 1;
            var ipsi = new double[Length];
            var contra = new double[Length];
            for (int i = 0; i < Length; i++)
            {
                ipsi[i] = gain * 0.5 * (_ch[a][i] + _ch[b][i]);
                contra[i] = gain * 0.5 * (_ch[c][i] + _ch[d][i]);
            }
            return key.Item2 == SampleRate ? (ipsi, contra)
                : (SofaHrtf.Resample(ipsi, SampleRate, key.Item2), SofaHrtf.Resample(contra, SampleRate, key.Item2));
        });
}
