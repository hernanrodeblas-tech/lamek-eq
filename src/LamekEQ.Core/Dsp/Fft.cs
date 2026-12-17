using System.Numerics;

namespace LamekEQ.Core.Dsp;

/// <summary>Minimal in-place radix-2 FFT plus the helpers the virtualiser needs.</summary>
public static class Fft
{
    public static int NextPow2(int n)
    {
        int p = 1;
        while (p < n) p <<= 1;
        return p;
    }

    /// <summary>In-place FFT; <paramref name="inverse"/> also scales by 1/N.</summary>
    public static void Transform(Complex[] a, bool inverse = false)
    {
        int n = a.Length;
        if ((n & (n - 1)) != 0) throw new ArgumentException("Length must be a power of two.", nameof(a));
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) (a[i], a[j]) = (a[j], a[i]);
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = 2 * Math.PI / len * (inverse ? 1 : -1);
            var wl = new Complex(Math.Cos(ang), Math.Sin(ang));
            for (int i = 0; i < n; i += len)
            {
                var w = Complex.One;
                for (int k = 0; k < len / 2; k++)
                {
                    var u = a[i + k];
                    var v = a[i + k + len / 2] * w;
                    a[i + k] = u + v;
                    a[i + k + len / 2] = u - v;
                    w *= wl;
                }
            }
        }
        if (inverse)
            for (int i = 0; i < n; i++) a[i] /= n;
    }

    /// <summary>Linear convolution via FFT, truncated to <paramref name="length"/> samples.</summary>
    public static double[] Convolve(double[] x, double[] h, int length)
    {
        int n = NextPow2(x.Length + h.Length - 1);
        var a = new Complex[n];
        var b = new Complex[n];
        for (int i = 0; i < x.Length; i++) a[i] = x[i];
        for (int i = 0; i < h.Length; i++) b[i] = h[i];
        Transform(a);
        Transform(b);
        for (int i = 0; i < n; i++) a[i] *= b[i];
        Transform(a, inverse: true);
        var r = new double[length];
        for (int i = 0; i < length && i < n; i++) r[i] = a[i].Real;
        return r;
    }

    /// <summary>
    /// Minimum-phase impulse response (length n, power of two) whose magnitude follows
    /// <paramref name="magnitude"/>, given on the n/2 + 1 bins from 0 Hz to Nyquist (real cepstrum method).
    /// </summary>
    public static double[] MinimumPhase(double[] magnitude, int n)
    {
        var c = new Complex[n];
        for (int k = 0; k <= n / 2; k++)
        {
            double l = Math.Log(Math.Max(magnitude[k], 1e-9));
            c[k] = l;
            if (k > 0 && k < n / 2) c[n - k] = l;
        }
        Transform(c, inverse: true);                    // real cepstrum
        for (int i = 1; i < n / 2; i++) c[i] *= 2;      // fold the anti-causal part onto the causal part
        for (int i = n / 2 + 1; i < n; i++) c[i] = 0;
        Transform(c);
        for (int k = 0; k < n; k++) c[k] = Complex.Exp(c[k]);
        Transform(c, inverse: true);
        return c.Select(z => z.Real).ToArray();
    }

    /// <summary>Power-average of a magnitude spectrum (bins 0..n/2) over a ±<paramref name="halfOctaves"/> window.</summary>
    public static double[] SmoothFractionalOctave(double[] mag, double halfOctaves)
    {
        int bins = mag.Length;
        var prefix = new double[bins + 1];
        for (int k = 0; k < bins; k++) prefix[k + 1] = prefix[k] + mag[k] * mag[k];
        var r = new double[bins];
        double f = Math.Pow(2, halfOctaves);
        for (int k = 0; k < bins; k++)
        {
            int lo = Math.Max(0, (int)Math.Floor(k / f));
            int hi = Math.Min(bins - 1, (int)Math.Ceiling(k * f));
            r[k] = Math.Sqrt((prefix[hi + 1] - prefix[lo]) / (hi - lo + 1));
        }
        return r;
    }
}
