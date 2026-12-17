using System.Collections.Concurrent;
using PureHDF;

namespace LamekEQ.Core.Dsp;

/// <summary>
/// Measured head-related impulse responses from a SOFA file (AES69, "SimpleFreeFieldHRIR": e.g. SADIE II, HUTUBS,
/// ARI, CIPIC conversions), used by the 3D virtualiser instead of the spherical head model.
/// SOFA files are HDF5 (netCDF-4); they are read with PureHDF. That can take a minute for a large set (SADIE II:
/// 8802 directions, 36 MB), so an import keeps a compact copy (<see cref="CompactExtension"/>) with only the directions
/// near the horizontal plane, which is all the virtualiser uses; it loads instantly.
/// </summary>
public sealed class SofaHrtf
{
    /// <summary>Direction in Lamek EQ's convention: azimuth in degrees, 0 = front, negative = left; elevation up.</summary>
    public sealed record Measurement(double AzimuthDeg, double ElevationDeg, double[] Left, double[] Right);

    public const string CompactExtension = ".oahrtf";

    /// <summary>The measured head that ships with Lamek EQ: SADIE II subject D1, a Neumann KU 100 (Apache 2.0).</summary>
    public const string BuiltInKu100 = "builtin:sadie-ii-d1";
    private const string BuiltInPrefix = "builtin:";

    /// <summary>Folder of the built-in heads, next to the program (assets/hrtf in the repository).</summary>
    public static string BuiltInDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "Hrtf");

    /// <summary>File behind a <see cref="SurroundSettings.HrtfFile"/> value: a path, or "builtin:name" for a shipped head.</summary>
    public static string? ResolvePath(string? file) =>
        file is null ? null
        : file.StartsWith(BuiltInPrefix, StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(BuiltInDirectory, file[BuiltInPrefix.Length..] + CompactExtension)
            : file;
    private static readonly byte[] CompactMagic = "OAHRTF1\0"u8.ToArray();

    public IReadOnlyList<Measurement> Measurements { get; }
    public int SampleRate { get; }

    private SofaHrtf(IReadOnlyList<Measurement> measurements, int sampleRate)
    {
        Measurements = measurements;
        SampleRate = sampleRate;
    }

    private static readonly ConcurrentDictionary<string, SofaHrtf> Cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<(Measurement, int), (double[] Left, double[] Right)> _resampled = new();

    /// <summary>Loads (once per path) a SOFA or compact file. Throws <see cref="InvalidDataException"/> when it is not usable.</summary>
    public static SofaHrtf LoadCached(string path) => Cache.GetOrAdd(Path.GetFullPath(path), Load);

    /// <summary>Drops a file from the cache (after it was rewritten).</summary>
    public static void Evict(string path) => Cache.TryRemove(Path.GetFullPath(path), out _);

    public static SofaHrtf Load(string path) =>
        Path.GetExtension(path).Equals(CompactExtension, StringComparison.OrdinalIgnoreCase) ? LoadCompact(path) : LoadSofa(path);

    /// <summary>Only the directions within <paramref name="maxElevationDeg"/> of the horizontal plane.</summary>
    public SofaHrtf NearHorizontal(double maxElevationDeg = 15) =>
        new(Measurements.Where(m => Math.Abs(m.ElevationDeg) <= maxElevationDeg).ToList(), SampleRate);

    /// <summary>Writes the compact form: magic, rate, taps, count, then per direction azimuth, elevation and both ears (float32).</summary>
    public void SaveCompact(string path)
    {
        int n = Measurements.Max(m => m.Left.Length);
        var temp = path + ".tmp";
        using (var w = new BinaryWriter(File.Create(temp)))
        {
            w.Write(CompactMagic);
            w.Write(SampleRate);
            w.Write(n);
            w.Write(Measurements.Count);
            foreach (var m in Measurements)
            {
                w.Write((float)m.AzimuthDeg);
                w.Write((float)m.ElevationDeg);
                for (int i = 0; i < n; i++) w.Write(i < m.Left.Length ? (float)m.Left[i] : 0f);
                for (int i = 0; i < n; i++) w.Write(i < m.Right.Length ? (float)m.Right[i] : 0f);
            }
        }
        File.Move(temp, path, overwrite: true);
    }

    private static SofaHrtf LoadCompact(string path)
    {
        try
        {
            using var r = new BinaryReader(File.OpenRead(path));
            if (!r.ReadBytes(CompactMagic.Length).SequenceEqual(CompactMagic)) throw new InvalidDataException("Not a Lamek EQ HRTF file.");
            int fs = r.ReadInt32(), n = r.ReadInt32(), count = r.ReadInt32();
            if (fs < 8000 || n < 16 || n > 1 << 16 || count < 1 || count > 1 << 20) throw new InvalidDataException("Corrupt Lamek EQ HRTF file.");
            var list = new List<Measurement>(count);
            for (int k = 0; k < count; k++)
            {
                double az = r.ReadSingle(), el = r.ReadSingle();
                var left = new double[n];
                var right = new double[n];
                for (int i = 0; i < n; i++) left[i] = r.ReadSingle();
                for (int i = 0; i < n; i++) right[i] = r.ReadSingle();
                list.Add(new Measurement(az, el, left, right));
            }
            return new SofaHrtf(list, fs);
        }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated Lamek EQ HRTF file.", e); }
    }

    private static SofaHrtf LoadSofa(string path)
    {
        try
        {
            // Our own stream: PureHDF keeps the file open when it fails to parse it.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var file = H5File.Open(stream, leaveOpen: true);
            var ir = file.Dataset("Data.IR");
            var dims = ir.Space.Dimensions;
            if (dims.Length != 3 || dims[1] != 2)
                throw new InvalidDataException("Data.IR must be measurements × 2 ears × samples.");
            int m = (int)dims[0], n = (int)dims[2];
            var irData = ReadDoubles(ir);

            var pos = file.Dataset("SourcePosition");
            var posData = ReadDoubles(pos);
            int posRows = (int)pos.Space.Dimensions[0];
            bool cartesian = pos.AttributeExists("Type") && pos.Attribute("Type").Read<string>().Trim().Equals("cartesian", StringComparison.OrdinalIgnoreCase);

            var rate = ReadDoubles(file.Dataset("Data.SamplingRate"));
            int fs = (int)Math.Round(rate[0]);
            if (fs < 8000 || n < 16) throw new InvalidDataException("Unusable sampling rate or impulse response length.");

            var list = new List<Measurement>(m);
            for (int i = 0; i < m; i++)
            {
                int row = posRows == 1 ? 0 : i;
                double a = posData[row * 3], b = posData[row * 3 + 1], c = posData[row * 3 + 2];
                double az, el;
                if (cartesian)
                {
                    az = Math.Atan2(b, a) * 180 / Math.PI;                 // x front, y left
                    el = Math.Atan2(c, Math.Sqrt(a * a + b * b)) * 180 / Math.PI;
                }
                else { az = a; el = b; }
                // SOFA: azimuth counter-clockwise (90 = left). Lamek EQ: negative = left.
                double ours = -az;
                ours = ((ours + 180) % 360 + 360) % 360 - 180;
                var left = new double[n];
                var right = new double[n];
                Array.Copy(irData, (i * 2) * n, left, 0, n);
                Array.Copy(irData, (i * 2 + 1) * n, right, 0, n);
                list.Add(new Measurement(ours, el, left, right));
            }
            if (!list.Any(x => Math.Abs(x.ElevationDeg) <= 30))
                throw new InvalidDataException("No measurements near the horizontal plane.");
            return new SofaHrtf(list, fs);
        }
        catch (Exception e) when (e is not InvalidDataException and not OutOfMemoryException)
        {
            throw new InvalidDataException($"Not a readable SOFA HRIR file: {e.Message}", e);
        }
    }

    private static double[] ReadDoubles(IH5Dataset ds) =>
        ds.Type.Size == 4 ? Array.ConvertAll(ds.Read<float[]>(), v => (double)v) : ds.Read<double[]>();

    /// <summary>The measurement closest (great-circle distance) to a direction.</summary>
    public Measurement Nearest(double azimuthDeg, double elevationDeg = 0)
    {
        double az = azimuthDeg * Math.PI / 180, el = elevationDeg * Math.PI / 180;
        Measurement best = Measurements[0];
        double bestCos = double.NegativeInfinity;
        foreach (var x in Measurements)
        {
            double a = x.AzimuthDeg * Math.PI / 180, e = x.ElevationDeg * Math.PI / 180;
            double cos = Math.Sin(el) * Math.Sin(e) + Math.Cos(el) * Math.Cos(e) * Math.Cos(az - a);
            if (cos > bestCos) { bestCos = cos; best = x; }
        }
        return best;
    }

    /// <summary>
    /// The two ears' responses of one measurement at <paramref name="sampleRate"/>. Resampled on demand and cached:
    /// the virtualiser only ever uses a few dozen directions out of thousands.
    /// </summary>
    public (double[] Left, double[] Right) At(Measurement m, int sampleRate) =>
        sampleRate == SampleRate ? (m.Left, m.Right)
        : _resampled.GetOrAdd((m, sampleRate), key => (Resample(m.Left, SampleRate, key.Item2), Resample(m.Right, SampleRate, key.Item2)));

    /// <summary>Band-limited resampling of a short signal (Hann-windowed sinc, 32 zero crossings each side).</summary>
    public static double[] Resample(double[] x, int from, int to)
    {
        double ratio = (double)to / from;
        int outLen = (int)Math.Ceiling(x.Length * ratio);
        double cutoff = Math.Min(1, ratio); // relative to the input Nyquist
        const int half = 32;
        var y = new double[outLen];
        for (int n = 0; n < outLen; n++)
        {
            double t = n / ratio; // position in input samples
            int k0 = (int)Math.Floor(t) - (int)Math.Ceiling(half / cutoff), k1 = (int)Math.Floor(t) + (int)Math.Ceiling(half / cutoff);
            double acc = 0;
            for (int k = Math.Max(0, k0); k <= Math.Min(x.Length - 1, k1); k++)
            {
                double d = (t - k) * cutoff;
                if (Math.Abs(d) >= half) continue;
                double sinc = Math.Abs(d) < 1e-12 ? 1 : Math.Sin(Math.PI * d) / (Math.PI * d);
                double w = 0.5 * (1 + Math.Cos(Math.PI * d / half));
                acc += x[k] * sinc * w * cutoff;
            }
            y[n] = acc;
        }
        return y;
    }
}
