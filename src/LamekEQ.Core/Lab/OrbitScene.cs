using System.Numerics;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Lab;

public enum OrbitSound { Rhythm, Melody, Steps }

/// <summary>
/// A sound to move around the listener's head: a short loop rendered at every 5° of a circle with the same head and
/// room as the 3D. Rendering ahead (circular convolution, so the loop has no seam) leaves playback with nothing but a
/// crossfade between two neighbouring angles. All the sounds are synthesised here; no recordings.
/// </summary>
public sealed class OrbitScene
{
    public const int StepDegrees = 5;
    private const int HalfSteps = 180 / StepDegrees;

    /// <summary>[angle 0..180° in steps][frame], for a source on the right; the left half is the mirror image.</summary>
    private readonly float[][] _near, _far;
    private readonly float[] _dry;
    public int Length { get; }
    public int SampleRate { get; }

    private OrbitScene(float[][] near, float[][] far, float[] dry, int length, int rate) => (_near, _far, _dry, Length, SampleRate) = (near, far, dry, length, rate);

    public static OrbitScene Render(SurroundSettings settings, OrbitSound sound, int sampleRate, CancellationToken ct = default)
    {
        int n = Fft.NextPow2((int)(sampleRate * 2.2));
        var source = new Complex[n];
        var dry = Synthesize(sound, sampleRate, n);
        for (int i = 0; i < n; i++) source[i] = dry[i];
        Fft.Transform(source);

        var near = new double[HalfSteps + 1][];
        var far = new double[HalfSteps + 1][];
        Parallel.For(0, HalfSteps + 1, new ParallelOptions { CancellationToken = ct }, k =>
        {
            var (left, right) = SpatialIrGenerator.RenderDirection(settings, k * StepDegrees, sampleRate);
            // Both ears in one transform: left in the real part, right in the imaginary one.
            var x = new Complex[n];
            for (int i = 0; i < Math.Min(n, left.Length); i++) x[i] = new Complex(left[i], right[i]);
            Fft.Transform(x);
            for (int i = 0; i < n; i++) x[i] *= source[i];
            Fft.Transform(x, inverse: true);
            far[k] = x.Select(c => c.Real).ToArray();
            near[k] = x.Select(c => c.Imaginary).ToArray();
        });

        // One gain for every angle (differences between them are part of the effect): front at −20 dBFS RMS, no peak above −3.
        double power = 0, peak = 1e-9;
        for (int i = 0; i < n; i++) power += (near[0][i] * near[0][i] + far[0][i] * far[0][i]) / 2;
        foreach (var ear in near.Concat(far)) foreach (var v in ear) peak = Math.Max(peak, Math.Abs(v));
        double gain = Math.Min(0.1 / Math.Sqrt(Math.Max(power / n, 1e-18)), 0.7 / peak);
        float[] Scale(double[] v) => Array.ConvertAll(v, x => (float)(x * gain));
        double dryRms = Math.Sqrt(dry.Average(v => v * v)), dryPeak = dry.Max(Math.Abs);
        double dryGain = Math.Min(0.1 / Math.Max(dryRms, 1e-9), 0.6 / Math.Max(dryPeak, 1e-9));
        return new OrbitScene([.. near.Select(Scale)], [.. far.Select(Scale)], Array.ConvertAll(dry, v => (float)(v * dryGain)), n, sampleRate);
    }

    /// <summary>One stereo frame of the loop with the source at an azimuth in degrees (0 front, 90 right, ±180 behind).</summary>
    public (float Left, float Right) Frame(int position, double azimuth)
    {
        double a = ((azimuth % 360) + 540) % 360 - 180;
        bool leftSide = a < 0;
        double at = Math.Abs(a) / StepDegrees;
        int k = Math.Min(HalfSteps - 1, (int)at);
        float t = (float)(at - k);
        float near = _near[k][position] * (1 - t) + _near[k + 1][position] * t;
        float far = _far[k][position] * (1 - t) + _far[k + 1][position] * t;
        return leftSide ? (near, far) : (far, near);
    }

    /// <summary>The same frame without 3D: plain left/right panning, for comparison.</summary>
    public (float Left, float Right) PlainFrame(int position, double azimuth)
    {
        double pan = (Math.Sin(azimuth * Math.PI / 180) + 1) * Math.PI / 4;
        return ((float)(_dry[position] * Math.Cos(pan) * Math.Sqrt(2)), (float)(_dry[position] * Math.Sin(pan) * Math.Sqrt(2)));
    }

    /// <summary>The dry loops: broadband and with sharp attacks, which is what the ear localises best.</summary>
    public static double[] Synthesize(OrbitSound sound, int fs, int length)
    {
        var x = new double[length];
        var rng = new Random(7);
        double loop = (double)length / fs;
        switch (sound)
        {
            case OrbitSound.Rhythm: // shaker in sixteenths over a soft low drum
                for (int i = 0; i < 16; i++)
                {
                    Noise(i * loop / 16, 0.05, i % 4 == 2 ? 1.0 : i % 2 == 0 ? 0.6 : 0.35, 0.35);
                    if (i is 0 or 6 or 8 or 14) Sine(i * loop / 16, 180, 110, 0.14, 0.9);
                }
                break;
            case OrbitSound.Melody: // plucked strings, a pentatonic pattern
                double[] notes = [220, 261.63, 329.63, 392, 440, 392, 329.63, 293.66];
                for (int i = 0; i < notes.Length; i++) Pluck(i * loop / notes.Length, notes[i], 0.9);
                break;
            default: // footsteps on gravel: heel, then the crunch
                for (int i = 0; i < 4; i++)
                {
                    double t = i * loop / 4 + (i % 2) * 0.012;
                    Sine(t, 130, 70, 0.07, 1.0);
                    for (int g = 0; g < 14; g++) Noise(t + 0.03 + rng.NextDouble() * 0.13, 0.006 + rng.NextDouble() * 0.012, 0.25 + 0.5 * rng.NextDouble(), 0.15);
                }
                break;
        }
        return x;

        void Add(double time, int count, Func<int, double> value)
        {
            int start = (int)(time * fs);
            for (int i = 0; i < count; i++) x[(start + i) % length] += value(i); // wraps: the loop has no seam
        }
        void Noise(double time, double decay, double gain, double smooth)
        {
            double y = 0;
            Add(time, (int)(decay * 6 * fs), i =>
            {
                y += (1 - smooth) * (rng.NextDouble() * 2 - 1 - y);
                return gain * y * Math.Exp(-i / (decay * fs)) * Math.Min(1, i / (0.001 * fs));
            });
        }
        void Sine(double time, double from, double to, double decay, double gain)
        {
            double phase = 0;
            Add(time, (int)(decay * 6 * fs), i =>
            {
                double e = Math.Exp(-i / (decay * fs));
                phase += 2 * Math.PI * (to + (from - to) * e) / fs;
                return gain * e * Math.Sin(phase) * Math.Min(1, i / (0.002 * fs));
            });
        }
        void Pluck(double time, double hz, double gain) // Karplus–Strong
        {
            var line = new double[Math.Max(2, (int)Math.Round(fs / hz))];
            for (int i = 0; i < line.Length; i++) line[i] = rng.NextDouble() * 2 - 1;
            int at = 0, count = (int)(0.9 * fs);
            Add(time, count, i =>
            {
                double v = line[at], next = line[(at + 1) % line.Length];
                line[at] = 0.996 * 0.5 * (v + next);
                at = (at + 1) % line.Length;
                return gain * v * Math.Min(1, (count - i) / (0.05 * fs));
            });
        }
    }
}
