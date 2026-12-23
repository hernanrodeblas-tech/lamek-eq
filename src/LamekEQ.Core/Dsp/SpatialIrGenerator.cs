using System.Numerics;

namespace LamekEQ.Core.Dsp;

/// <summary>User-facing 3D settings.</summary>
public sealed record SurroundSettings
{
    public bool Enabled { get; init; }
    /// <summary>0..1: virtual front speakers from ±20° to ±45°.</summary>
    public double Width { get; init; } = 0.5;
    /// <summary>0..1: amount of virtual room (early reflections + diffuse tail).</summary>
    public double Room { get; init; } = 0.4;
    /// <summary>Derive a centre and two surround speakers from the stereo signal (virtual 5.1).</summary>
    public bool Upmix51 { get; init; } = true;
    /// <summary>With <see cref="Upmix51"/>: split the surrounds into side (±90°) and rear (±145°) pairs (virtual 7.1).</summary>
    public bool Upmix71 { get; init; }
    /// <summary>0..1 level of the derived centre speaker.</summary>
    public double CenterLevel { get; init; } = 0.5;
    /// <summary>0..1 level of the derived surround speakers.</summary>
    public double SurroundLevel { get; init; } = 0.5;
    /// <summary>Measured HRTF (SOFA file, copied into the settings folder) instead of the spherical head model; null = model.</summary>
    public string? HrtfFile { get; init; }
    /// <summary>Display name of <see cref="HrtfFile"/>.</summary>
    public string? HrtfName { get; init; }
    /// <summary>Which virtual room the speakers stand in; <see cref="Room"/> sets how much of it is heard.</summary>
    public RoomPreset RoomType { get; init; } = RoomPreset.Living;
}

/// <summary>Virtual rooms for the 3D. Living room is the original one (unchanged for existing profiles).</summary>
public enum RoomPreset
{
    /// <summary>6.5 × 5.5 × 2.8 m, speakers at 1.8 m, reverb 0.2–0.5 s.</summary>
    Living,
    /// <summary>Small treated control room: 5 × 4.2 × 2.8 m, speakers at 1.4 m, short and dry (0.12–0.28 s).</summary>
    Studio,
    /// <summary>Cinema: 14 × 10 × 6 m, speakers at 4 m, long reverb (0.35–0.95 s).</summary>
    Cinema,
}

/// <summary>
/// The two impulse responses of the binaural virtualiser, applied in the mid/side domain:
/// with M = L + R and S = L − R (built by Equalizer APO's Copy command),
/// left ear = Mid*M + Side*S and right ear = Mid*M − Side*S.
/// Because the virtual speaker layout is left/right symmetric, this is exactly equivalent to
/// convolving every virtual speaker with its own pair of head-related impulse responses.
/// </summary>
public sealed record SpatialIrSet(float[] Mid, float[] Side, int SampleRate)
{
    /// <summary>Upper bound of the virtualiser's gain at frequency f (linear), for any stereo input.</summary>
    public double MagnitudeBound(double f) =>
        2 * Math.Max(Dft(Mid, f, SampleRate).Magnitude, Dft(Side, f, SampleRate).Magnitude);

    /// <summary>Gain a mono (L = R) signal receives at frequency f (linear).</summary>
    public double MonoGain(double f) => 2 * Dft(Mid, f, SampleRate).Magnitude;

    public static Complex Dft(float[] h, double f, int fs)
    {
        double w = -2 * Math.PI * f / fs;
        double re = 0, im = 0;
        for (int n = 0; n < h.Length; n++)
        {
            if (h[n] == 0) continue;
            re += h[n] * Math.Cos(w * n);
            im += h[n] * Math.Sin(w * n);
        }
        return new Complex(re, im);
    }
}

/// <summary>
/// Generates virtual-speaker impulse responses from a spherical-head model
/// (Brown &amp; Duda, "A structural model for binaural sound synthesis", IEEE TSAP 1998)
/// plus a shoebox room (image-source early reflections and a decorrelated diffuse tail).
/// Fully synthetic: no third-party measurement data is embedded.
/// </summary>
public static class SpatialIrGenerator
{
    private const double HeadRadius = 0.0875;   // m
    private const double SpeedOfSound = 343.0;  // m/s
    private const double BaseDelay = 0.002;     // s, headroom for negative ITD offsets and the sinc kernel
    private const double SurroundAzimuth = 110; // degrees
    private const double SurroundDelay = 0.012; // s, decorrelates derived surrounds from the fronts
    private const double SideAzimuth = 90, RearAzimuth = 145; // degrees, 7.1 (ITU-R BS.2051 / Dolby 7.1 ranges)
    private const double SideDelay = 0.010, RearDelay = 0.019; // s, different delays keep the two pairs apart
    private const double ReflectionHighPassHz = 150; // room reflections and tail carry no bass
    private const int SincHalfWidth = 16;
    private const int SegmentLength = 320;      // sinc kernel + head-shadow IIR tail

    public static readonly int[] SupportedSampleRates = [44100, 48000, 88200, 96000, 176400, 192000];

    /// <summary>
    /// A shoebox room: size, listener position (off-centre, so reflections do not coincide), speaker distance,
    /// reflection factors (walls reflect more than the carpeted, treated floor and ceiling: those arrive from the
    /// source's own azimuth and would comb-filter the direct sound), reverb time at Room 0 and its growth up to
    /// Room 1, when the diffuse tail starts, and how long the impulse responses are.
    /// </summary>
    private sealed record RoomShape(double Lx, double Ly, double Lz, double Hx, double Hy, double Hz, double SpeakerDistance,
                                    double BetaWalls, double BetaFloorCeiling, double Rt60Base, double Rt60Room,
                                    double TailOnset, double LengthSeconds)
    {
        public static RoomShape For(RoomPreset preset) => preset switch
        {
            RoomPreset.Studio => new(5.0, 4.2, 2.8, 2.4, 2.0, 1.2, 1.4, 0.55, 0.3, 0.12, 0.16, 0.012, 0.30),
            RoomPreset.Cinema => new(14, 10, 6, 6.8, 4.2, 1.2, 4.0, 0.75, 0.5, 0.35, 0.60, 0.035, 0.70),
            _ => new(5.5, 6.5, 2.8, 2.6, 3.1, 1.2, 1.8, 0.7, 0.4, 0.18, 0.32, 0.018, 0.30),
        };
    }

    public static SpatialIrSet Generate(SurroundSettings s, int sampleRate)
    {
        double width = Math.Clamp(s.Width, 0, 1);
        double room = Math.Clamp(s.Room, 0, 1);
        var shape = RoomShape.For(s.RoomType);
        int length = (int)(sampleRate * (room > 0 ? shape.LengthSeconds : 0.10)); // ≥ correction filter length
        double frontAz = 20 + 25 * width;
        var hrtf = MeasuredHrtf(s, sampleRate);
        // A HeSuVi file brings its own speakers, head and room: width, room and head do not apply to it.
        var hesuvi = HesuviFile(s);
        if (hesuvi is not null)
            length = Math.Max((int)(sampleRate * 0.10), (int)((double)hesuvi.Length * sampleRate / hesuvi.SampleRate) + (int)(RearDelay * sampleRate) + 64);

        // One speaker pair (or the centre) into near-ear / far-ear responses of its left speaker.
        void Render(double[] ipsi, double[] contra, double azimuthDeg, HesuviSpeaker speaker, int seed)
        {
            if (hesuvi is null) { RenderSource(ipsi, contra, azimuthDeg, sampleRate, room, seed, hrtf, shape); return; }
            var (hi, hc) = hesuvi.Pair(speaker, sampleRate);
            for (int n = 0; n < Math.Min(ipsi.Length, hi.Length); n++) { ipsi[n] += hi[n]; contra[n] += hc[n]; }
        }

        // Ipsilateral / contralateral responses of the left speaker of each symmetric pair.
        var frontIpsi = new double[length];
        var frontContra = new double[length];
        Render(frontIpsi, frontContra, -frontAz, HesuviSpeaker.Front, seed: 1);

        var mid = new double[length];
        var side = new double[length];
        for (int n = 0; n < length; n++)
        {
            mid[n] = frontIpsi[n] + frontContra[n];
            side[n] = frontIpsi[n] - frontContra[n];
        }

        if (s.Upmix51)
        {
            // Centre (0°) fed from the mid signal; both ears are identical by symmetry.
            double gc = 0.6 * Math.Clamp(s.CenterLevel, 0, 1);
            if (gc > 0)
            {
                var cL = new double[length];
                var cR = new double[length];
                Render(cL, cR, 0, HesuviSpeaker.Centre, seed: 2);
                for (int n = 0; n < length; n++) mid[n] += gc * 0.5 * (cL[n] + cR[n]);
            }

            // Surrounds (±110°) fed from the side (ambience) signal with opposite polarity and a short delay.
            // 7.1 splits them into a side pair and a rear pair with equal total power (each pair −3 dB).
            double gs = 0.8 * Math.Clamp(s.SurroundLevel, 0, 1);
            if (gs > 0 && s.Upmix71)
            {
                AddSurroundPair(side, SideDelay, gs / Math.Sqrt(2), sampleRate, (i, c) => Render(i, c, -SideAzimuth, HesuviSpeaker.Side, seed: 4));
                AddSurroundPair(side, RearDelay, gs / Math.Sqrt(2), sampleRate, (i, c) => Render(i, c, -RearAzimuth, HesuviSpeaker.Back, seed: 5));
            }
            else if (gs > 0)
            {
                // 5.1's surrounds sit at ±110°: HeSuVi's side pair (90–110°) is the nearest it has.
                AddSurroundPair(side, SurroundDelay, gs, sampleRate, (i, c) => Render(i, c, -SurroundAzimuth, HesuviSpeaker.Side, seed: 3));
            }
        }

        // Timbre compensation: flatten the broad (1/3-octave) colouration so the effect adds space without
        // changing the tonal balance. It targets the average of a centred source (power |Mid|²) and a hard-panned
        // one (per-ear power |Mid|² + |Side|²): correcting only the centre would boost the side path exactly
        // where the two ears' paths cancel. Narrow comb ripple is left alone on purpose.
        var correction = TimbreCorrection(mid, side, sampleRate);
        mid = Fft.Convolve(mid, correction, length);
        side = Fft.Convolve(side, correction, length);

        // Loudness-match by energy (a dB average would be dragged down by comb notches and make the effect
        // sound louder than bypass): centred and hard-panned sources, 200 Hz – 4 kHz, keep their level.
        var midF = ToFloat(mid, 1);
        var sideF = ToFloat(side, 1);
        double power = 0;
        int count = 0;
        for (double f = 200; f <= 4000; f *= 1.03, count++)
        {
            double m2 = Math.Pow(SpatialIrSet.Dft(midF, f, sampleRate).Magnitude, 2);
            double s2 = Math.Pow(SpatialIrSet.Dft(sideF, f, sampleRate).Magnitude, 2);
            power += 0.5 * m2 + 0.25 * (m2 + s2); // ½·centred (|Hm|²) + ½·panned (½(|Hm|² + |Hs|²))
        }
        // Equalizer APO's mid channel carries L + R (twice the mid signal), hence the extra 0.5.
        double scale = 0.5 / Math.Sqrt(power / count);
        return new SpatialIrSet(ToFloat(mid, scale), ToFloat(side, scale), sampleRate);
    }

    /// <summary>A symmetric pair of derived surround speakers at ±<paramref name="azimuthDeg"/>, fed from the side signal.</summary>
    private static void AddSurroundPair(double[] side, double delay, double gain, int fs, Action<double[], double[]> render)
    {
        var ipsi = new double[side.Length];
        var contra = new double[side.Length];
        render(ipsi, contra);
        int d = (int)Math.Round(delay * fs);
        for (int n = d; n < side.Length; n++) side[n] += gain * (ipsi[n - d] - contra[n - d]);
    }

    /// <summary>
    /// Renders a source at <paramref name="azimuthDeg"/> (0 = front, negative = left) as heard by the
    /// left ear into <paramref name="leftEar"/> and by the right ear into <paramref name="rightEar"/>,
    /// including room reflections when <paramref name="room"/> &gt; 0.
    /// </summary>
    private static void RenderSource(double[] leftEar, double[] rightEar, double azimuthDeg, int fs, double room, int seed, SofaHrtf? hrtf, RoomShape shape)
    {
        double az = azimuthDeg * Math.PI / 180;
        AddArrival(leftEar, rightEar, az, BaseDelay, 1.0, fs, hrtf);
        if (room <= 0) return;

        double lx = shape.Lx, ly = shape.Ly, lz = shape.Lz;
        double hx = shape.Hx, hy = shape.Hy, hz = shape.Hz;
        double speakerDistance = shape.SpeakerDistance;
        double sx = hx + speakerDistance * Math.Sin(az);
        double sy = hy + speakerDistance * Math.Cos(az);
        double sz = hz;
        double betaWalls = shape.BetaWalls, betaFloorCeiling = shape.BetaFloorCeiling;
        const int maxOrder = 3;
        double reflGain = 0.15 + 0.5 * room;
        // Reflections and tail go to their own buffers first: they lose their bass (below), the direct sound keeps it.
        var reflL = new double[leftEar.Length];
        var reflR = new double[rightEar.Length];

        for (int i = -maxOrder; i <= maxOrder; i++)
        for (int j = -maxOrder; j <= maxOrder; j++)
        for (int k = -maxOrder; k <= maxOrder; k++)
        {
            int order = Math.Abs(i) + Math.Abs(j) + Math.Abs(k);
            if (order == 0 || order > maxOrder) continue;
            double ix = ImageCoordinate(i, lx, sx) - hx;
            double iy = ImageCoordinate(j, ly, sy) - hy;
            double iz = ImageCoordinate(k, lz, sz) - hz;
            double dist = Math.Sqrt(ix * ix + iy * iy + iz * iz);
            double delay = BaseDelay + (dist - speakerDistance) / SpeedOfSound;
            double gain = reflGain * Math.Pow(betaWalls, Math.Abs(i) + Math.Abs(j)) * Math.Pow(betaFloorCeiling, Math.Abs(k))
                          * speakerDistance / dist;
            AddArrival(reflL, reflR, Math.Atan2(ix, iy), delay, gain, fs, hrtf);
        }

        AddDiffuseTail(reflL, fs, room, seed * 2, shape);
        AddDiffuseTail(reflR, fs, room, seed * 2 + 1, shape);

        // No bass in the room: bass carries little direction, and reflections in it dug a hole of 4–7 dB around
        // 100 Hz for a centred source (they add up with the direct sound out of phase there). 4th-order high-pass.
        HighPass4(reflL, ReflectionHighPassHz, fs);
        HighPass4(reflR, ReflectionHighPassHz, fs);
        for (int n = 0; n < leftEar.Length; n++)
        {
            leftEar[n] += reflL[n];
            rightEar[n] += reflR[n];
        }
    }

    /// <summary>Two Butterworth biquads (Q 0.54 and 1.31): a 4th-order high-pass, in place.</summary>
    private static void HighPass4(double[] x, double fc, int fs)
    {
        foreach (var q in new[] { 0.54119610014619698, 1.3065629648763766 })
        {
            double w = 2 * Math.PI * fc / fs, alpha = Math.Sin(w) / (2 * q), cos = Math.Cos(w), a0 = 1 + alpha;
            double b0 = (1 + cos) / 2 / a0, b1 = -(1 + cos) / a0, b2 = b0, a1 = -2 * cos / a0, a2 = (1 - alpha) / a0;
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int n = 0; n < x.Length; n++)
            {
                double y = b0 * x[n] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x[n]; y2 = y1; y1 = y;
                x[n] = y;
            }
        }
    }

    /// <summary>Minimum-phase filter whose magnitude is the inverse of the mid path's 1/3-octave-smoothed response.</summary>
    private static double[] TimbreCorrection(double[] mid, double[] side, int fs)
    {
        int n = Fft.NextPow2(mid.Length);
        var sm = new System.Numerics.Complex[n];
        var ss = new System.Numerics.Complex[n];
        for (int i = 0; i < mid.Length; i++) { sm[i] = mid[i]; ss[i] = side[i]; }
        Fft.Transform(sm);
        Fft.Transform(ss);
        var mag = new double[n / 2 + 1];
        for (int k = 0; k <= n / 2; k++)
        {
            double m2 = sm[k].Magnitude * sm[k].Magnitude, s2 = ss[k].Magnitude * ss[k].Magnitude;
            mag[k] = Math.Sqrt(0.5 * m2 + 0.5 * (m2 + s2));
        }
        var smooth = Fft.SmoothFractionalOctave(mag, 1.0 / 6);

        // Correction filter: ~1/12 s long, enough resolution for 1/3-octave detail down to ~40 Hz.
        int nc = Fft.NextPow2(fs / 12);
        var target = new double[nc / 2 + 1];
        double binHz = (double)fs / nc;
        for (int k = 0; k <= nc / 2; k++)
        {
            // Hold the correction constant outside 30 Hz – 16 kHz.
            double f = Math.Clamp(k * binHz, 30, 16000);
            int src = (int)Math.Round(f / fs * n);
            double gainDb = -20 * Math.Log10(Math.Max(smooth[src], 1e-9));
            target[k] = gainDb;
        }
        // Remove the overall level (handled later) and bound the correction to −12…+9 dB.
        double mean = target.Average();
        for (int k = 0; k <= nc / 2; k++) target[k] = Math.Pow(10, Math.Clamp(target[k] - mean, -12, 9) / 20);

        var h = Fft.MinimumPhase(target, nc);
        // Fade the last quarter to avoid wrap-around artefacts from the cepstral design.
        int fade = nc / 4;
        for (int i = 0; i < fade; i++) h[nc - fade + i] *= 0.5 * (1 + Math.Cos(Math.PI * i / fade));
        return h;
    }

    private static double ImageCoordinate(int index, double roomSize, double source) =>
        index * roomSize + (index % 2 == 0 ? source : roomSize - source);

    private static void AddArrival(double[] leftEar, double[] rightEar, double az, double delay, double gain, int fs, SofaHrtf? hrtf)
    {
        if (hrtf is not null)
        {
            var m = hrtf.Nearest(az * 180 / Math.PI);
            var (left, right) = hrtf.At(m, fs);
            AddMeasured(leftEar, left, delay, gain, fs);
            AddMeasured(rightEar, right, delay, gain, fs);
            return;
        }
        AddEar(leftEar, az, -1, delay, gain, fs);
        AddEar(rightEar, az, +1, delay, gain, fs);
    }

    /// <summary>The user's SOFA file at this rate, or null for the spherical model (also when the file is gone or unreadable).</summary>
    /// <summary>The HeSuVi file chosen as the head, or null (none, missing or unreadable: the spherical model then).</summary>
    private static HesuviHrir? HesuviFile(SurroundSettings s)
    {
        if (!HesuviHrir.IsHesuviPath(s.HrtfFile) || !File.Exists(s.HrtfFile)) return null;
        try { return HesuviHrir.LoadCached(s.HrtfFile!); }
        catch (Exception ex) when (ex is InvalidDataException or IOException or EndOfStreamException) { return null; }
    }

    private static SofaHrtf? MeasuredHrtf(SurroundSettings s, int fs)
    {
        if (HesuviHrir.IsHesuviPath(s.HrtfFile)) return null;
        if (SofaHrtf.ResolvePath(s.HrtfFile) is not { Length: > 0 } path || !File.Exists(path)) return null;
        try { return SofaHrtf.LoadCached(path); }
        catch (InvalidDataException) { return null; }
    }

    /// <summary>
    /// Adds one arrival through a measured HRIR: a fractional delay (windowed sinc) convolved with the response.
    /// The HRIR already carries the interaural time and level differences and its own onset delay.
    /// </summary>
    private static void AddMeasured(double[] dst, double[] hrir, double delay, double gain, int fs)
    {
        double t = delay * fs;
        int start = (int)Math.Floor(t) - SincHalfWidth;
        double frac = t - Math.Floor(t);
        if (start < 0 || start >= dst.Length) return;
        Span<double> kernel = stackalloc double[2 * SincHalfWidth];
        for (int n = 0; n < kernel.Length; n++)
        {
            double x = n - SincHalfWidth - frac;
            double sinc = Math.Abs(x) < 1e-12 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);
            kernel[n] = sinc * 0.5 * (1 + Math.Cos(Math.PI * x / (SincHalfWidth + 1))) * gain;
        }
        for (int n = 0; n < kernel.Length; n++)
        {
            double k = kernel[n];
            if (k == 0) continue;
            int at = start + n;
            int len = Math.Min(hrir.Length, dst.Length - at);
            for (int j = 0; j < len; j++) dst[at + j] += k * hrir[j];
        }
    }

    /// <summary>Adds one plane-wave arrival filtered by the spherical-head model for one ear.</summary>
    private static void AddEar(double[] dst, double az, int earSide, double delay, double gain, int fs)
    {
        // Angle between the source direction and the ear axis.
        double cosTheta = Math.Clamp(earSide * Math.Sin(az), -1, 1);
        double theta = Math.Acos(cosTheta);

        // Woodworth-style per-ear delay relative to the head centre (offset so it is never negative).
        double a_c = HeadRadius / SpeedOfSound;
        double earDelay = theta < Math.PI / 2 ? -a_c * Math.Cos(theta) : a_c * (theta - Math.PI / 2);
        double t = (delay + earDelay + a_c) * fs;

        int start = (int)Math.Floor(t) - SincHalfWidth;
        double frac = t - Math.Floor(t);
        if (start < 0 || start >= dst.Length) return;

        // Hann-windowed sinc fractional delay.
        Span<double> seg = stackalloc double[SegmentLength];
        for (int n = 0; n < 2 * SincHalfWidth; n++)
        {
            double x = n - SincHalfWidth - frac;
            double sinc = Math.Abs(x) < 1e-12 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);
            double win = 0.5 * (1 + Math.Cos(Math.PI * x / (SincHalfWidth + 1)));
            seg[n] = sinc * win * gain;
        }

        // Head-shadow one-pole/one-zero filter, bilinear-transformed:
        // H(s) = (2ω0 + α s) / (2ω0 + s), ω0 = c/a, α(θ) per Brown & Duda.
        const double alphaMin = 0.1, thetaMin = 150 * Math.PI / 180;
        double alpha = (1 + alphaMin / 2) + (1 - alphaMin / 2) * Math.Cos(theta / thetaMin * Math.PI);
        double w0 = SpeedOfSound / HeadRadius;
        double kk = 2.0 * fs;
        double norm = 2 * w0 + kk;
        double b0 = (2 * w0 + alpha * kk) / norm;
        double b1 = (2 * w0 - alpha * kk) / norm;
        double a1 = (2 * w0 - kk) / norm;
        double xPrev = 0, yPrev = 0;
        for (int n = 0; n < SegmentLength; n++)
        {
            double x = seg[n];
            double y = b0 * x + b1 * xPrev - a1 * yPrev;
            xPrev = x;
            yPrev = y;
            seg[n] = y;
        }

        int len = Math.Min(SegmentLength, dst.Length - start);
        for (int n = 0; n < len; n++) dst[start + n] += seg[n];
    }

    /// <summary>Exponentially decaying, low-passed noise: a diffuse late reverb, independent per ear.</summary>
    private static void AddDiffuseTail(double[] dst, int fs, double room, int seed, RoomShape shape)
    {
        var rng = new Random(seed);
        double rt60 = shape.Rt60Base + shape.Rt60Room * room;
        double onset = BaseDelay + shape.TailOnset;
        double fadeIn = 0.012;
        double level = 0.05 * room * Math.Sqrt(48000.0 / fs);
        double lp = Math.Exp(-2 * Math.PI * 6000 / fs);
        double y = 0;
        int start = (int)(onset * fs);
        for (int n = start; n < dst.Length; n++)
        {
            double t = (n - start) / (double)fs;
            double env = Math.Exp(-6.907755 * t / rt60) * Math.Min(1, t / fadeIn);
            double noise = rng.NextDouble() * 2 - 1;
            y = (1 - lp) * noise + lp * y;
            dst[n] += level * env * y * 3;
        }
    }

    private static float[] ToFloat(double[] src, double scale)
    {
        var r = new float[src.Length];
        for (int i = 0; i < src.Length; i++) r[i] = (float)(src[i] * scale);
        return r;
    }

    // ───────────── A single source in any direction (the 3D stage) ─────────────

    /// <summary>
    /// What each ear hears from a source at any azimuth (0 front, 90 right, 180 behind) with these settings' head and
    /// room. A HeSuVi file only has its own speakers: the source is panned between the two nearest ones.
    /// </summary>
    public static (double[] Left, double[] Right) RenderDirection(SurroundSettings s, double azimuthDeg, int sampleRate)
    {
        double room = Math.Clamp(s.Room, 0, 1);
        var shape = RoomShape.For(s.RoomType);
        if (HesuviFile(s) is { } hesuvi)
        {
            double a = ((azimuthDeg % 360) + 540) % 360 - 180;
            // Speakers around the circle; the last wraps from behind-right to behind-left.
            (double Az, HesuviSpeaker Speaker)[] ring = [(0, HesuviSpeaker.Centre), (30, HesuviSpeaker.Front), (90, HesuviSpeaker.Side), (145, HesuviSpeaker.Back), (215, HesuviSpeaker.Back)];
            double abs = Math.Abs(a);
            int i = 0;
            while (i < ring.Length - 2 && abs > ring[i + 1].Az) i++;
            double t = (abs - ring[i].Az) / (ring[i + 1].Az - ring[i].Az);
            double[] near = [], far = [];
            foreach (var (index, gain) in new[] { (i, Math.Cos(t * Math.PI / 2)), (i + 1, Math.Sin(t * Math.PI / 2)) })
            {
                var (ipsi, contra) = hesuvi.Pair(ring[index].Speaker, sampleRate);
                if (ring[index].Az > 180) (ipsi, contra) = (contra, ipsi);
                if (near.Length < ipsi.Length) { Array.Resize(ref near, ipsi.Length); Array.Resize(ref far, ipsi.Length); }
                for (int n = 0; n < ipsi.Length; n++) { near[n] += gain * ipsi[n]; far[n] += gain * contra[n]; }
            }
            return a < 0 ? (near, far) : (far, near);
        }
        int length = (int)(sampleRate * (room > 0 ? shape.LengthSeconds : 0.10));
        var left = new double[length];
        var right = new double[length];
        RenderSource(left, right, azimuthDeg, sampleRate, room, seed: 6, MeasuredHrtf(s, sampleRate), shape);
        return (left, right);
    }
    // ───────────── Real multichannel input (7.1 through a virtual cable) ─────────────

    /// <summary>Azimuth of a 5.1 source's surround pair (ITU-R BS.775: 100–120°).</summary>
    private const double Surround51Azimuth = 110;

    /// <summary>
    /// Impulse responses for real 5.1/7.1 input, one symmetric pair at a time, in the same mid/side form as
    /// <see cref="Generate"/> (fed with L + R and L − R of the pair): front (the user's width), side ±90°, back ±145°,
    /// a 5.1 source's surrounds ±110°, and the centre (one response for both ears). Head, room and HeSuVi file as in the
    /// 3D settings. All share the front pair's timbre correction and level, so a sound keeps its tone and loudness
    /// wherever it is placed, and the front pair alone sounds exactly like stereo 3D without derived speakers.
    /// <see cref="DiscreteIrSet.Stereo"/> is the ordinary 3D (with the derived centre and surrounds) for stereo content.
    /// </summary>
    public static DiscreteIrSet GenerateDiscrete(SurroundSettings s, int sampleRate)
    {
        var stereo = Generate(s, sampleRate);
        double width = Math.Clamp(s.Width, 0, 1);
        double room = Math.Clamp(s.Room, 0, 1);
        var shape = RoomShape.For(s.RoomType);
        int length = (int)(sampleRate * (room > 0 ? shape.LengthSeconds : 0.10));
        double frontAz = 20 + 25 * width;
        var hrtf = MeasuredHrtf(s, sampleRate);
        var hesuvi = HesuviFile(s);
        if (hesuvi is not null)
            length = Math.Max((int)(sampleRate * 0.10), (int)((double)hesuvi.Length * sampleRate / hesuvi.SampleRate) + 64);

        (double[] Ipsi, double[] Contra) Pair(double azimuthDeg, HesuviSpeaker speaker, int seed)
        {
            var ipsi = new double[length];
            var contra = new double[length];
            if (hesuvi is null) RenderSource(ipsi, contra, azimuthDeg, sampleRate, room, seed, hrtf, shape);
            else
            {
                var (hi, hc) = hesuvi.Pair(speaker, sampleRate);
                for (int n = 0; n < Math.Min(length, hi.Length); n++) { ipsi[n] = hi[n]; contra[n] = hc[n]; }
            }
            return (ipsi, contra);
        }

        var front = Pair(-frontAz, HesuviSpeaker.Front, 1);
        var side = Pair(-SideAzimuth, HesuviSpeaker.Side, 4);
        var back = Pair(-RearAzimuth, HesuviSpeaker.Back, 5);
        var surround = Pair(-Surround51Azimuth, HesuviSpeaker.Side, 3);
        var centre = Pair(0, HesuviSpeaker.Centre, 2);

        // Timbre correction and level from the front pair alone (as Generate without derived speakers).
        var fm = new double[length];
        var fs = new double[length];
        for (int n = 0; n < length; n++) { fm[n] = front.Ipsi[n] + front.Contra[n]; fs[n] = front.Ipsi[n] - front.Contra[n]; }
        var correction = TimbreCorrection(fm, fs, sampleRate);
        double scale = LoudnessScale(Fft.Convolve(fm, correction, length), Fft.Convolve(fs, correction, length), sampleRate);

        (float[] Mid, float[] Side) MidSide((double[] Ipsi, double[] Contra) p)
        {
            var m = new double[length];
            var d = new double[length];
            for (int n = 0; n < length; n++) { m[n] = p.Ipsi[n] + p.Contra[n]; d[n] = p.Ipsi[n] - p.Contra[n]; }
            return (ToFloat(Fft.Convolve(m, correction, length), scale), ToFloat(Fft.Convolve(d, correction, length), scale));
        }

        // The centre reaches both ears alike: per-ear response = 2·scale·(its average ear response), the same
        // per-speaker gain the pairs get (with M = L + R the left ear of a pair is 2·scale·(ipsi·L + contra·R)).
        var c = new double[length];
        for (int n = 0; n < length; n++) c[n] = 0.5 * (centre.Ipsi[n] + centre.Contra[n]);
        var centreIr = ToFloat(Fft.Convolve(c, correction, length), 2 * scale);
        int lfeDelay = Array.IndexOf(centreIr, centreIr.MaxBy(Math.Abs));

        var f2 = MidSide(front);
        var s2 = MidSide(side);
        var b2 = MidSide(back);
        var u2 = MidSide(surround);
        return new DiscreteIrSet(stereo, f2.Mid, f2.Side, s2.Mid, s2.Side, b2.Mid, b2.Side, u2.Mid, u2.Side, centreIr,
                                 Math.Max(0, lfeDelay), sampleRate);
    }

    /// <summary>The loudness match of <see cref="Generate"/>: centred and hard-panned sources keep their level (200 Hz–4 kHz).</summary>
    private static double LoudnessScale(double[] mid, double[] side, int sampleRate)
    {
        var midF = ToFloat(mid, 1);
        var sideF = ToFloat(side, 1);
        double power = 0;
        int count = 0;
        for (double f = 200; f <= 4000; f *= 1.03, count++)
        {
            double m2 = Math.Pow(SpatialIrSet.Dft(midF, f, sampleRate).Magnitude, 2);
            double s2 = Math.Pow(SpatialIrSet.Dft(sideF, f, sampleRate).Magnitude, 2);
            power += 0.5 * m2 + 0.25 * (m2 + s2);
        }
        return 0.5 / Math.Sqrt(power / count);
    }
}

/// <summary>
/// The 3D for real multichannel input (<see cref="SpatialIrGenerator.GenerateDiscrete"/>): mid/side responses per
/// symmetric speaker pair (fed with L + R and L − R of that pair), the centre's response (both ears), where the LFE is
/// lined up (samples), and the ordinary stereo 3D for when the extra channels are silent.
/// </summary>
public sealed record DiscreteIrSet(
    SpatialIrSet Stereo,
    float[] FrontMid, float[] FrontSide,
    float[] SideMid, float[] SideSide,
    float[] BackMid, float[] BackSide,
    float[] Surround51Mid, float[] Surround51Side,
    float[] Centre, int LfeDelay, int SampleRate);
