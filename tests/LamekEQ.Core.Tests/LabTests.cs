using LamekEQ.Core.Apo;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Lab;
using LamekEQ.Core.Profiles;

namespace LamekEQ.Core.Tests;

public class HearingLabTests
{
    /// <summary>Answers like a person with known thresholds: a little uncertain near them, and now and then a slip.</summary>
    private static HearingTest Run(Func<bool, double, double> threshold, int seed, double guess = 0.02, double spread = 1.5)
    {
        var test = new HearingTest(seed);
        var rng = new Random(seed + 1000);
        for (int i = 0; i < 1000 && test.Current is { } t; i++)
        {
            double p = t.IsCatch ? guess : guess + (1 - guess) / (1 + Math.Exp(-(t.LevelDb - threshold(t.RightEar, t.Hz)) / spread));
            test.Answer(rng.NextDouble() < p);
        }
        return test;
    }

    private const double Volume = -88; // dBFS at which this set-up gives 0 dB SPL
    private static double Normal(double hz) => Volume + HearingFit.ReferenceDb(hz);

    [Fact]
    public void Finds_known_thresholds_within_the_step_size()
    {
        double sum = 0; int n = 0;
        for (int seed = 0; seed < 20; seed++)
        {
            double Of(bool right, double hz) => Normal(hz) + (right && hz >= 3000 ? 25 : 0);
            var test = Run(Of, seed);
            Assert.True(test.Finished);
            Assert.Equal(7, test.Left.Count);
            Assert.Equal(7, test.Right.Count);
            foreach (var p in test.Left) { sum += Math.Abs(p.Db - Of(false, p.Hz)); n++; }
            foreach (var p in test.Right) { sum += Math.Abs(p.Db - Of(true, p.Hz)); n++; }
        }
        Assert.InRange(sum / n, 0, 4);
    }

    [Fact]
    public void Normal_hearing_gets_almost_no_eq()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var test = Run((_, hz) => Normal(hz), seed);
            var fit = HearingFit.From(test.Left, test.Right, DateTime.UnixEpoch);
            foreach (var f in HearingTest.Frequencies)
            {
                Assert.InRange(fit.FiltersLeft.Sum(x => x.MagnitudeDb(f)), -1, 3);
                Assert.InRange(fit.FiltersRight.Sum(x => x.MagnitudeDb(f)), -1, 3);
            }
        }
    }

    [Fact]
    public void Gives_back_part_of_a_loss_only_where_it_is_and_in_that_ear()
    {
        var left = HearingTest.Frequencies.Order().Select(f => new HearingPoint(f, Normal(f))).ToList();
        var right = left.Select(p => p with { Db = p.Db + (p.Hz >= 4000 ? 21 : 0) }).ToList();
        var fit = HearingFit.From(left, right, DateTime.UnixEpoch, strength: 1);
        Assert.Empty(fit.FiltersLeft);
        double At(double hz) => fit.FiltersRight.Sum(x => x.MagnitudeDb(hz));
        Assert.Equal(8, At(4000), 0.3); // half of 21 − 5
        Assert.Equal(8, At(8000), 0.3);
        Assert.InRange(At(500), -0.3, 0.3);
        Assert.Equal(4, fit.WithStrength(0.5).FiltersRight.Sum(x => x.MagnitudeDb(6000)), 0.3);
    }

    [Fact]
    public void Never_boosts_beyond_the_limit()
    {
        var left = HearingTest.Frequencies.Order().Select(f => new HearingPoint(f, Normal(f))).ToList();
        var right = left.Select(p => p with { Db = HearingTest.MaxDb }).ToList();
        var fit = HearingFit.From(left, right, DateTime.UnixEpoch, strength: 1);
        foreach (var f in ResponseCalculator.LogFrequencies(12))
            Assert.True(fit.FiltersRight.Sum(x => x.MagnitudeDb(f)) < HearingFit.MaxGainDb + 1.5);
    }

    [Fact]
    public void Volume_does_not_change_the_result()
    {
        var a = HearingTest.Frequencies.Order().Select(f => new HearingPoint(f, Normal(f) + (f > 5000 ? 20 : 0))).ToList();
        var b = a.Select(p => p with { Db = p.Db + 15 }).ToList();
        Assert.Equal(HearingFit.From(a, a, DateTime.UnixEpoch).FiltersLeft, HearingFit.From(b, b, DateTime.UnixEpoch).FiltersLeft);
    }

    [Fact]
    public void Someone_who_always_says_yes_is_found_out()
    {
        var test = new HearingTest(3);
        while (test.Current is not null) test.Answer(true);
        Assert.True(test.HitFloor);
        Assert.True(test.Unreliable);
        var honest = Run((_, hz) => Normal(hz), 4);
        Assert.False(honest.Unreliable);
    }

    [Fact]
    public void Someone_who_never_answers_finishes_at_the_ceiling()
    {
        var test = new HearingTest(3);
        int n = 0;
        while (test.Current is { } t) { Assert.True(t.LevelDb <= HearingTest.MaxDb); test.Answer(false); Assert.True(++n < 500); }
        Assert.True(test.HitCeiling);
    }

    private static readonly HearingFit Sample = new()
    {
        FiltersLeft = [new EqFilter(FilterType.Peak, 4000, 2, 1.4)], FiltersRight = [new EqFilter(FilterType.Peak, 4000, 6, 1.4)],
        Left = [new HearingPoint(4000, -70)], Right = [new HearingPoint(4000, -55)],
    };

    [Fact]
    public void The_fit_reaches_each_ear_in_the_config_and_the_preamp()
    {
        var p = new Profile { HearingFit = Sample };
        Assert.True(p.HasChannelDifferences);
        Assert.Equal(-6.3, ResponseCalculator.AutoPreampDb(p, null), 0.11);
        var text = ApoConfigWriter.BuildText(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{x}", Profiles = [p] }] }, _ => null);
        int l = text.IndexOf("Channel: L"), r = text.IndexOf("Channel: R");
        Assert.Contains("Gain 2 dB", text[l..r]);
        Assert.Contains("Gain 6 dB", text[r..]);
        Assert.False((p with { HearingFit = Sample with { Enabled = false } }).HasChannelDifferences);
    }

    [Fact]
    public void The_fit_is_saved_with_the_settings_but_never_exported()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq").FullName;
        try
        {
            var store = new SettingsStore(Path.Combine(dir, "settings.json"));
            store.Save(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{x}", Profiles = [new Profile { Name = "Mine", HearingFit = Sample }] }] });
            var back = store.Load().Devices[0].Profiles[0].HearingFit!;
            Assert.Equal(Sample.FiltersRight, back.FiltersRight);
            Assert.Equal(Sample.Right, back.Right);
            var file = Path.Combine(dir, "x.lamekeq");
            ProfileFile.Save(new Profile { HearingFit = Sample }, file);
            Assert.DoesNotContain("hearingFit\": {", File.ReadAllText(file));
            Assert.Null(ProfileFile.Load(file).HearingFit);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}

public class BlindTestTests
{
    [Fact]
    public void Matches_loudness_by_turning_the_louder_one_down()
    {
        var flat = new Profile();
        var loud = new Profile { Mode = SoundMode.Music, CustomFilters = [new EqFilter(FilterType.Peak, 1000, -6, 0.5)] };
        var (a, b, _) = LoudnessMatch.Match(flat, null, loud, null);
        Assert.Equal(LoudnessMatch.EstimateDb(a, null), LoudnessMatch.EstimateDb(b, null), 0.15);
        Assert.True(a.ExtraPreampDb <= 0 && b.ExtraPreampDb <= 0);
        Assert.True(a.ExtraPreampDb == 0 || b.ExtraPreampDb == 0);
    }

    [Fact]
    public void A_flat_gain_is_estimated_exactly()
    {
        var p = new Profile { ExtraPreampDb = -4 };
        Assert.Equal(-4, LoudnessMatch.EstimateDb(p, null) - LoudnessMatch.EstimateDb(new Profile(), null), 0.05);
    }

    [Theory]
    [InlineData(5, 10, 1.0)]
    [InlineData(9, 10, 0.0215)]
    [InlineData(10, 10, 0.00195)]
    [InlineData(8, 10, 0.1094)]
    [InlineData(0, 0, 1.0)]
    public void Binomial_chance(int most, int n, double p) => Assert.Equal(p, BlindTest.TwoSidedBinomial(most, n), 0.0005);

    [Fact]
    public void Someone_who_prefers_A_is_found_whatever_the_order()
    {
        var t = new BlindTest(10, 5);
        var orders = new HashSet<bool>();
        while (!t.Finished) { orders.Add(t.IsA(true)); t.Choose(t.IsA(true) ? BlindChoice.First : BlindChoice.Second); }
        Assert.Equal((10, 0), (t.PreferredA, t.PreferredB));
        Assert.True(t.IsClear);
        Assert.Equal(2, orders.Count);
        var button = new BlindTest(400, 6); // always presses "1": must come out near half and half
        while (!button.Finished) button.Choose(BlindChoice.First);
        Assert.InRange(button.PreferredA, 160, 240);
    }

    [Fact]
    public void Switching_between_two_3D_profiles_does_not_render_again()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq").FullName;
        try
        {
            var w = new ApoConfigWriter(dir);
            AppSettings With(double room) => new() { Devices = [new DeviceProfile { EndpointGuid = "{0123456789ab}", Profiles = [new Profile { Surround = new SurroundSettings { Enabled = true, Room = room } }] }] };
            w.Write(With(0.2)); w.Write(With(0.9));
            var wav = Directory.GetFiles(dir, "side_48000.wav", SearchOption.AllDirectories).Single();
            var second = File.ReadAllBytes(wav);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            w.Write(With(0.2));
            clock.Stop();
            Assert.NotEqual(second, File.ReadAllBytes(wav));
            w.Write(With(0.9));
            Assert.Equal(second, File.ReadAllBytes(wav));
            Assert.True(clock.ElapsedMilliseconds < 1000, $"{clock.ElapsedMilliseconds} ms");
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}

public class OrbitSceneTests
{
    private static readonly SurroundSettings Dry = new() { Room = 0 };

    private static (double L, double R) Power(OrbitScene s, double az)
    {
        double l = 0, r = 0;
        for (int i = 0; i < s.Length; i++) { var (a, b) = s.Frame(i, az); l += a * a; r += b * b; }
        return (l, r);
    }

    [Theory]
    [InlineData(OrbitSound.Rhythm)]
    [InlineData(OrbitSound.Melody)]
    [InlineData(OrbitSound.Steps)]
    public void A_source_on_one_side_is_louder_in_that_ear(OrbitSound sound)
    {
        var s = OrbitScene.Render(Dry, sound, 48000);
        var (l, r) = Power(s, 90);
        Assert.True(r > 1.5 * l, $"{l} {r}");
        var (l2, r2) = Power(s, -90);
        Assert.Equal(r, l2, 3);
        Assert.Equal(l, r2, 3);
        var (fl, fr) = Power(s, 0);
        Assert.InRange(fl / fr, 0.95, 1.05);
    }

    [Fact]
    public void The_loop_has_no_seam_and_never_clips()
    {
        var s = OrbitScene.Render(new SurroundSettings { Room = 1, RoomType = RoomPreset.Cinema }, OrbitSound.Melody, 48000);
        double peak = 0, step = 0;
        float last = s.Frame(s.Length - 1, 37).Left;
        for (int i = 0; i < s.Length; i++)
        {
            var (a, b) = s.Frame(i, 37);
            peak = Math.Max(peak, Math.Max(Math.Abs(a), Math.Abs(b)));
            if (i > 0) step = Math.Max(step, Math.Abs(a - last));
            last = a;
        }
        Assert.InRange(peak, 0.01, 0.71);
        Assert.True(Math.Abs(s.Frame(0, 37).Left - last) <= step);
    }

    [Fact]
    public void Angles_wrap_around()
    {
        var s = OrbitScene.Render(Dry, OrbitSound.Rhythm, 44100);
        Assert.Equal(s.Frame(500, 190), s.Frame(500, -170));
        Assert.Equal(s.Frame(500, 360), s.Frame(500, 0));
        s.Frame(500, 180); s.Frame(500, -180);
    }
}

public class LabLocalizationTests
{
    [Theory]
    [InlineData(10, 170, true)]
    [InlineData(-30, -150, true)]
    [InlineData(85, 100, false)] // across the ear line but close: just an error
    [InlineData(10, 40, false)]
    [InlineData(20, -160, true)] // swapped, and a little to the wrong side
    [InlineData(60, -120, false)] // just wrong: mirrored it would still be far off
    public void Front_back_swaps(double truth, double guess, bool swap) => Assert.Equal(swap, LocalizationGame.IsSwap(truth, guess));

    [Fact]
    public void Scores_and_covers_the_whole_circle()
    {
        var g = new LocalizationGame(8, 1);
        var seen = new List<double>();
        while (!g.Finished) { seen.Add(g.CurrentDirection); g.Guess(g.CurrentDirection + 10); }
        Assert.Equal(10, g.Score.MeanErrorDeg, 3);
        Assert.Equal(0, g.Score.FrontBackSwaps);
        foreach (int quarter in new[] { 0, 90, 180, -90 }) Assert.Contains(seen, d => LocalizationGame.ErrorDeg(d, quarter) < 50);
        Assert.Equal(170, LocalizationGame.ErrorDeg(-175, 15), 3);
    }
}
