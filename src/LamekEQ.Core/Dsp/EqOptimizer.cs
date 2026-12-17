namespace LamekEQ.Core.Dsp;

public sealed record EqFitOptions
{
    /// <summary>Peaking filters on top of one low and one high shelf (AutoEQ uses 10 filters in total).</summary>
    public int PeakCount { get; init; } = 8;
    /// <summary>Largest boost the correction may ask for: filling deep dips wastes headroom and rarely sounds right.</summary>
    public double MaxBoostDb { get; init; } = 8;
    public double MaxCutDb { get; init; } = 15;
    public double MinQ { get; init; } = 0.4;
    public double MaxQ { get; init; } = 6;
    public double SampleRate { get; init; } = 48000;
}

/// <summary>Result of a fit, with the curves for display.</summary>
public sealed record EqFitResult(
    IReadOnlyList<EqFilter> Filters,
    double[] Hz,
    double[] Measurement,
    double[] Target,
    double[] Corrected,
    double RmsBeforeDb,
    double RmsAfterDb);

/// <summary>
/// Fits a parametric EQ (low shelf, high shelf and peaking filters) that brings a measured frequency response
/// to a target curve — the same job AutoEQ does offline, here done on the fly for any squig.link measurement.
///
/// Method: both curves are sampled on a 1/24-octave grid, the measurement is smoothed (more in the treble,
/// where couplers are unreliable and individual ears differ most), levels are aligned in the midrange, and the
/// error is weighted (full below 6 kHz, tapering to nothing above 16 kHz) and capped at <see cref="EqFitOptions.MaxBoostDb"/>.
/// Filters are placed greedily at the largest remaining deviation, then all parameters are refined together by
/// coordinate descent on the weighted squared error.
/// </summary>
public static class EqOptimizer
{
    public static EqFitResult Fit(FrequencyResponse measurement, FrequencyResponse target, EqFitOptions? options = null)
    {
        var o = options ?? new EqFitOptions();
        var hz = ResponseCalculator.LogFrequencies(24);
        int n = hz.Length;

        var meas = SmoothVariable(hz, measurement.Sample(hz));
        var tgt = Smooth(hz, target.Sample(hz), 1.0 / 12);

        // Align levels on the 300 Hz – 3 kHz band.
        double offset = Enumerable.Range(0, n).Where(i => hz[i] is >= 300 and <= 3000).Average(i => meas[i] - tgt[i]);
        for (int i = 0; i < n; i++) meas[i] -= offset;

        var w = hz.Select(Weight).ToArray();
        var error = new double[n];
        for (int i = 0; i < n; i++) error[i] = Math.Clamp(tgt[i] - meas[i], -o.MaxCutDb, o.MaxBoostDb);

        var fit = new Fitter(hz, error, w, o);
        fit.Add(new EqFilter(FilterType.LowShelf, 105, Math.Clamp(BandMean(hz, error, 20, 60), -12, 12), 0.7));
        fit.Add(new EqFilter(FilterType.HighShelf, 10000, Math.Clamp(BandMean(hz, error, 10000, 14000) * 0.7, -8, 8), 0.7));
        fit.Refine(sweeps: 10);

        for (int k = 0; k < o.PeakCount; k++)
        {
            if (fit.WeightedRms() < 0.4) break;
            fit.Add(fit.NextPeak());
            fit.Refine(sweeps: 6, onlyLast: true);
            fit.Refine(sweeps: 3);
        }
        fit.Refine(sweeps: 40);

        var filters = fit.Filters
            .Where(f => Math.Abs(f.GainDb) >= 0.4)
            .Select(f => f with
            {
                FrequencyHz = Math.Round(f.FrequencyHz),
                GainDb = Math.Round(f.GainDb, 1),
                Q = Math.Round(f.Q, 2),
            })
            .OrderBy(f => f.Type == FilterType.Peak ? 1 : 0).ThenBy(f => f.FrequencyHz)
            .ToList();

        var eq = new double[n];
        foreach (var f in filters)
        {
            var r = f.MagnitudeDb(hz, o.SampleRate);
            for (int i = 0; i < n; i++) eq[i] += r[i];
        }
        var corrected = meas.Select((m, i) => m + eq[i]).ToArray();
        return new EqFitResult(filters, hz, meas, tgt, corrected,
            Rms(hz, meas, tgt), Rms(hz, corrected, tgt));
    }

    /// <summary>
    /// Fits each ear on its own. Each fit levels its channel in the midrange, so the filters carry only the tonal
    /// differences; the level difference between channels is returned separately (to be applied as channel gain).
    /// </summary>
    public static (EqFitResult Left, EqFitResult Right, double RightMinusLeftDb) FitPerEar(
        FrequencyResponse left, FrequencyResponse right, FrequencyResponse target, EqFitOptions? options = null)
    {
        var l = Fit(left, target, options);
        var r = Fit(right, target, options);
        var band = ResponseCalculator.LogFrequencies(24).Where(f => f is >= 300 and <= 3000).ToArray();
        double diff = band.Average(f => right.At(f) - left.At(f));
        return (l, r, Math.Round(diff, 1));
    }

    /// <summary>Error weight: what a fit should care about at each frequency.</summary>
    public static double Weight(double f) => f switch
    {
        < 20 => 0,
        < 30 => 0.5,
        <= 6000 => 1,
        <= 10000 => 1 - 0.4 * (f - 6000) / 4000,
        <= 16000 => 0.6 - 0.5 * (f - 10000) / 6000,
        _ => 0,
    };

    /// <summary>Weighted RMS difference in dB between two curves over the audible range.</summary>
    private static double Rms(double[] hz, double[] a, double[] b)
    {
        double s = 0, sw = 0;
        for (int i = 0; i < hz.Length; i++)
        {
            double w = Weight(hz[i]);
            s += w * (a[i] - b[i]) * (a[i] - b[i]);
            sw += w;
        }
        return Math.Sqrt(s / sw);
    }

    private static double BandMean(double[] hz, double[] x, double lo, double hi)
    {
        var idx = Enumerable.Range(0, hz.Length).Where(i => hz[i] >= lo && hz[i] <= hi).ToArray();
        return idx.Length == 0 ? 0 : idx.Average(i => x[i]);
    }

    /// <summary>Fractional-octave smoothing in dB with a constant width.</summary>
    private static double[] Smooth(double[] hz, double[] db, double octaves) => SmoothBy(hz, db, _ => octaves);

    /// <summary>1/6 octave in the bass, 1/12 octave from 200 Hz to 1 kHz, widening to 1/3 octave at 10 kHz and above.</summary>
    private static double[] SmoothVariable(double[] hz, double[] db) => SmoothBy(hz, db, f =>
        f <= 200 ? 1.0 / 6 : f <= 1000 ? 1.0 / 12 : f >= 10000 ? 1.0 / 3 : 1.0 / 12 * Math.Pow(4, Math.Log10(f / 1000)));

    private static double[] SmoothBy(double[] hz, double[] db, Func<double, double> octaves)
    {
        var r = new double[hz.Length];
        for (int i = 0; i < hz.Length; i++)
        {
            double half = octaves(hz[i]) / 2, sum = 0;
            int count = 0;
            for (int j = 0; j < hz.Length; j++)
                if (Math.Abs(Math.Log2(hz[j] / hz[i])) <= half) { sum += db[j]; count++; }
            r[i] = sum / count;
        }
        return r;
    }

    /// <summary>Holds the filters being fitted and each one's response on the grid.</summary>
    private sealed class Fitter(double[] hz, double[] error, double[] w, EqFitOptions o)
    {
        private readonly List<EqFilter> _filters = [];
        private readonly List<double[]> _responses = [];
        private readonly double _weightSum = w.Sum();

        public IReadOnlyList<EqFilter> Filters => _filters;

        public void Add(EqFilter f)
        {
            f = Clamp(f);
            _filters.Add(f);
            _responses.Add(f.MagnitudeDb(hz, o.SampleRate));
        }

        private double[] Total()
        {
            var t = new double[hz.Length];
            foreach (var r in _responses)
                for (int i = 0; i < t.Length; i++) t[i] += r[i];
            return t;
        }

        public double WeightedRms() => Math.Sqrt(Cost(Total()));

        private double Cost(double[] total)
        {
            double s = 0;
            for (int i = 0; i < total.Length; i++)
            {
                double d = error[i] - total[i];
                // Overshooting the boost limit with the sum of filters costs extra.
                double over = Math.Max(0, total[i] - o.MaxBoostDb);
                s += w[i] * (d * d + 4 * over * over);
            }
            // Regularisation: big gains must earn their place. Without it the fit "cheats" where the weights are
            // low (e.g. a deep treble shelf cancelled by a narrow boost), which sounds wrong on real ears.
            double reg = 0;
            foreach (var f in _filters) reg += 0.004 * f.GainDb * f.GainDb;
            return s / _weightSum + reg;
        }

        /// <summary>A peaking filter at the largest weighted deviation still left, sized from its bandwidth.</summary>
        public EqFilter NextPeak()
        {
            var total = Total();
            var r = error.Select((e, i) => e - total[i]).ToArray();
            int best = -1;
            double bestScore = 0;
            for (int i = 0; i < r.Length; i++)
            {
                if (hz[i] < 30 || hz[i] > 12000) continue;
                // Leave room for the existing peaks to widen or deepen rather than stacking a new one on top.
                if (_filters.Any(f => f.Type == FilterType.Peak && Math.Abs(Math.Log2(f.FrequencyHz / hz[i])) < 1.0 / 6)) continue;
                double score = Math.Abs(r[i]) * w[i];
                if (score > bestScore) { bestScore = score; best = i; }
            }
            if (best < 0) return new EqFilter(FilterType.Peak, 1000, 0, 1);

            double peak = r[best];
            int lo = best, hi = best;
            while (lo > 0 && Math.Sign(r[lo - 1]) == Math.Sign(peak) && Math.Abs(r[lo - 1]) > Math.Abs(peak) / 2) lo--;
            while (hi < r.Length - 1 && Math.Sign(r[hi + 1]) == Math.Sign(peak) && Math.Abs(r[hi + 1]) > Math.Abs(peak) / 2) hi++;
            double bwOct = Math.Max(Math.Log2(hz[hi] / hz[lo]), 1.0 / 12);
            double q = Math.Sqrt(Math.Pow(2, bwOct)) / (Math.Pow(2, bwOct) - 1);
            return new EqFilter(FilterType.Peak, hz[best], peak, q);
        }

        /// <summary>Coordinate descent over frequency (×), gain (+) and Q (×) of every filter (or just the last one).</summary>
        public void Refine(int sweeps, bool onlyLast = false)
        {
            int first = onlyLast ? _filters.Count - 1 : 0;
            var steps = Enumerable.Range(0, _filters.Count).Select(_ => new[] { 1.12, 1.0, 1.25 }).ToArray();
            var total = Total();
            double cost = Cost(total);

            for (int s = 0; s < sweeps; s++)
            {
                bool improved = false;
                for (int k = first; k < _filters.Count; k++)
                {
                    for (int p = 0; p < 3; p++)
                    {
                        foreach (var dir in new[] { 1, -1 })
                        {
                            var f = _filters[k];
                            var candidate = Clamp(p switch
                            {
                                0 => f with { FrequencyHz = f.FrequencyHz * Math.Pow(steps[k][0], dir) },
                                1 => f with { GainDb = f.GainDb + dir * steps[k][1] },
                                _ => f with { Q = f.Q * Math.Pow(steps[k][2], dir) },
                            });
                            if (candidate == f) continue;
                            var resp = candidate.MagnitudeDb(hz, o.SampleRate);
                            var trial = (double[])total.Clone();
                            for (int i = 0; i < trial.Length; i++) trial[i] += resp[i] - _responses[k][i];
                            double c = Cost(trial);
                            if (c < cost - 1e-9)
                            {
                                _filters[k] = candidate;
                                _responses[k] = resp;
                                total = trial;
                                cost = c;
                                improved = true;
                                break;
                            }
                        }
                    }
                }
                if (!improved)
                {
                    // Nothing helped at this step size: refine the steps and try again.
                    bool tiny = true;
                    for (int k = first; k < _filters.Count; k++)
                    {
                        steps[k][0] = 1 + (steps[k][0] - 1) / 2;
                        steps[k][1] /= 2;
                        steps[k][2] = 1 + (steps[k][2] - 1) / 2;
                        tiny &= steps[k][1] < 0.02;
                    }
                    if (tiny) break;
                }
            }
        }

        private EqFilter Clamp(EqFilter f) => f.Type switch
        {
            FilterType.LowShelf => f with
            {
                FrequencyHz = Math.Clamp(f.FrequencyHz, 40, 250),
                GainDb = Math.Clamp(f.GainDb, -o.MaxCutDb, o.MaxBoostDb),
                Q = Math.Clamp(f.Q, 0.5, 1.0),
            },
            FilterType.HighShelf => f with
            {
                FrequencyHz = Math.Clamp(f.FrequencyHz, 4000, 14000),
                GainDb = Math.Clamp(f.GainDb, -10, Math.Min(6, o.MaxBoostDb)),
                Q = Math.Clamp(f.Q, 0.5, 1.0),
            },
            _ => f with
            {
                FrequencyHz = Math.Clamp(f.FrequencyHz, 20, 16000),
                GainDb = Math.Clamp(f.GainDb, -o.MaxCutDb, o.MaxBoostDb),
                // No narrow filters where measurements are least trustworthy: deep bass (seal, leaks) and treble
                // (ear canals differ most there).
                Q = Math.Clamp(f.Q, o.MinQ, f.FrequencyHz is < 150 or > 6000 ? Math.Min(3, o.MaxQ) : o.MaxQ),
            },
        };
    }
}
