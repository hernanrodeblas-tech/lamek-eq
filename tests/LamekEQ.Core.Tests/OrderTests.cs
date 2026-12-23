using LamekEQ.Core.Apo;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Lab;
using LamekEQ.Core.Profiles;

namespace LamekEQ.Core.Tests;

/// <summary>One tone, one bass, one level at a time; taste tuner; imitation; undo and earlier versions.</summary>
public class LabTasteTests
{
    /// <summary>A listener who likes a given tone, answers by how much closer each version is, and slips now and then.</summary>
    private static TasteTest Listen(int seed, double bass, double treble, double voice, double noise)
    {
        var test = new TasteTest(seed);
        var random = new Random(seed * 7 + 1);
        double Off(TasteSettings t) => Math.Abs(t.BassDb - bass) + Math.Abs(t.TrebleDb - treble) + Math.Abs(t.VoiceDb - voice);
        while (!test.Finished)
        {
            double d = Off(test.Version(true)) - Off(test.Version(false)) + (random.NextDouble() - 0.5) * noise;
            test.Choose(Math.Abs(d) < 0.5 ? BlindChoice.NoDifference : d < 0 ? BlindChoice.First : BlindChoice.Second);
        }
        return test;
    }

    [Theory]
    [InlineData(6, 0, 0)]
    [InlineData(0, -4, 0)]
    [InlineData(4, 3, -3)]
    [InlineData(-3, 2, 2)]
    public void TasteTestFindsWhatTheListenerLikes(double bass, double treble, double voice)
    {
        double error = 0, before = Math.Abs(bass) + Math.Abs(treble) + Math.Abs(voice);
        const int listeners = 40;
        for (int seed = 0; seed < listeners; seed++)
        {
            var r = Listen(seed, bass, treble, voice, noise: 2).Result(DateTime.Now);
            error += Math.Abs(r.BassDb - bass) + Math.Abs(r.TrebleDb - treble) + Math.Abs(r.VoiceDb - voice);
        }
        error /= listeners;
        Assert.True(error < before * 0.65 && error / 3 < 1.6, $"mean error {error / 3:0.00} dB per control, {before / 3:0.00} before");
    }

    [Fact]
    public void TasteTestWithoutOpinionLeavesTheSoundAlone()
    {
        var test = new TasteTest(3);
        while (!test.Finished) test.Choose(BlindChoice.NoDifference);
        Assert.True(test.Result(DateTime.Now).IsFlat);
        Assert.True(test.MostlyNoDifference);
        Assert.Equal(12, test.Round);
        test.Choose(BlindChoice.First); // too late
        Assert.Equal(12, test.Round);
    }

    [Fact]
    public void RoundsDifferInOneThingAndStayInRange()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var test = new TasteTest(seed);
            while (!test.Finished)
            {
                var (a, b) = (test.Version(true), test.Version(false));
                foreach (var axis in Enum.GetValues<TasteAxis>())
                {
                    if (axis == test.Axis) Assert.True(Math.Abs(a.Of(axis) - b.Of(axis)) >= 2);
                    else Assert.Equal(a.Of(axis), b.Of(axis));
                    var (min, max) = TasteSettings.Range(axis);
                    Assert.InRange(a.Of(axis), min, max);
                }
                test.Choose(BlindChoice.First);
            }
        }
    }
}

public class OrderTests
{
    private static Profile Loud => new()
    {
        Bass = new BassSettings { Enabled = true, GainDb = 6 },
        Exciter = new ExciterSettings { Enabled = true },
    };

    [Fact]
    public void TasteIsAModeWithItsOwnBassOnly()
    {
        var p = Loud with { Taste = new TasteSettings { BassDb = 5, TrebleDb = -2 } };
        Assert.DoesNotContain(p.ActiveFilters(), f => f.FrequencyHz == 110); // stored, but Custom does not use it
        var taste = p.WithMode(SoundMode.Taste);
        Assert.False(taste.Bass.Enabled);
        Assert.Equal(2, taste.ActiveFilters().Count());
        Assert.Contains(taste.ActiveFilters(), f => f is { Type: FilterType.LowShelf, GainDb: 5 });
        Assert.DoesNotContain(taste.WithMode(SoundMode.Game).ActiveFilters(), f => f.FrequencyHz is 110 or 7000);
        Assert.Equal(5, taste.WithMode(SoundMode.Game).Taste.BassDb); // kept for when it comes back
        Assert.Contains("110", ApoConfigWriter.BuildText(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [taste] }] }, _ => null));
    }

    [Fact]
    public void AModeDoesNotAddItsBassToThePsychoacousticOne()
    {
        var p = new Profile { VirtualBass = new VirtualBassSettings { Enabled = true } };
        Assert.False(p.WithMode(SoundMode.Movie).Bass.Enabled);
        Assert.True(p.WithMode(SoundMode.Movie).VirtualBass.Enabled);
        Assert.True(new Profile().WithMode(SoundMode.Movie).Bass.Enabled);
    }

    [Fact]
    public void VoiceModeLeavesDialogueClarityOut()
    {
        var p = new Profile { Dialogue = new DialogueSettings { Enabled = true, Amount = 0.5 } };
        Assert.True(p.DialogueActive);
        var voice = p.WithMode(SoundMode.Voice);
        Assert.False(voice.DialogueActive);
        Assert.Contains(Overlap.DialogueInVoiceMode, Overlaps.In(voice));
        Assert.True(voice.WithMode(SoundMode.Movie).DialogueActive);
    }

    [Fact]
    public void OverlapsAreFoundAndCleanProfilesHaveNone()
    {
        Assert.Empty(Overlaps.In(new Profile()));
        foreach (var mode in SoundModes.All) Assert.Empty(Overlaps.In(new Profile().WithMode(mode)));
        Assert.Equal([Overlap.BassTwice], Overlaps.In(Loud with { VirtualBass = new VirtualBassSettings { Enabled = true } }));
        Assert.Equal([Overlap.LevelTwice], Overlaps.In(new Profile { Boost = new VolumeBoostSettings { Enabled = true }, Night = new NightModeSettings { Enabled = true } }));
        Assert.Equal([Overlap.BassAndVibration], Overlaps.In(Loud with { Haptic = new HapticSettings { Enabled = true } }));
        var imitation = new AutoEqSelection { Name = "A", Source = "s", Path = "a", Like = new SoundsLike("B", new SquigMeasurementRef("s", "IEMs", "https://x/", "b")) };
        Assert.Contains(Overlap.ColouredImitation, Overlaps.In(Loud with { AutoEq = imitation }));
        Assert.Empty(Overlaps.In((Loud with { AutoEq = imitation, VirtualBass = new VirtualBassSettings { Enabled = true } }).OnlyCorrection()));
        Assert.Equal("B", imitation.AimName);
    }

    // ── Undo ──

    private static readonly DateTime T0 = new(2026, 1, 1, 10, 0, 0);
    private static DeviceProfile Device(params Profile[] p) => new() { EndpointGuid = "{d}", Profiles = [.. p], ActiveProfileId = p[0].Id };

    [Fact]
    public void ADragIsOneStepAndComesBackWhole()
    {
        var h = new UndoHistory();
        var start = Device(new Profile { Name = "A" });
        var d = start;
        for (int i = 1; i <= 50; i++)
        {
            var next = d.WithProfile(d.Profiles[0] with { Bass = new BassSettings { Enabled = true, GainDb = i / 5.0 } });
            h.Record(d, next, T0.AddMilliseconds(i * 40));
            d = next;
        }
        Assert.Equal(ProfileArea.Bass, h.NextUndo);
        var back = h.Undo(d)!;
        Assert.Equal(ProfileArea.None, ProfileDiff.Between(start, back));
        Assert.False(h.CanUndo);
        Assert.Equal(10, h.Redo(back)!.Profiles[0].Bass.GainDb);
    }

    [Fact]
    public void DifferentThingsOrAPauseAreDifferentSteps()
    {
        var h = new UndoHistory();
        var a = Device(new Profile());
        var b = a.WithProfile(a.Profiles[0] with { BalanceDb = 1 });
        var c = b.WithProfile(b.Profiles[0] with { Name = "X" });
        var d = c.WithProfile(c.Profiles[0] with { Name = "Y" });
        h.Record(a, b, T0); h.Record(b, c, T0.AddMilliseconds(100)); h.Record(c, d, T0.AddSeconds(5));
        Assert.False(h.Record(d, d, T0.AddSeconds(6)));
        Assert.Equal("X", (d = h.Undo(d)!).Profiles[0].Name);
        Assert.Equal("Profile", (d = h.Undo(d)!).Profiles[0].Name);
        Assert.Equal(1, d.Profiles[0].BalanceDb);
        h.Record(d, d.WithProfile(d.Profiles[0] with { BalanceDb = 3 }), T0.AddSeconds(7));
        Assert.False(h.CanRedo); // a new change drops what was undone
    }

    [Fact]
    public void UndoBringsADeletedProfileBackAndLeavesTheOthersAlone()
    {
        var h = new UndoHistory();
        var (a, b) = (new Profile { Name = "A" }, new Profile { Name = "B" });
        var both = Device(a, b);
        var onlyB = both with { Profiles = [b], ActiveProfileId = b.Id };
        h.Record(both, onlyB, T0);
        Assert.Equal(ProfileArea.Deleted, h.NextUndo);
        // Meanwhile B changed without going through the history (automatic mode).
        var now = onlyB.WithProfile(b with { Mode = SoundMode.Game });
        var back = h.Undo(now)!;
        Assert.Equal(["A", "B"], back.Profiles.Select(p => p.Name));
        Assert.Equal(SoundMode.Game, back.Profiles[1].Mode);
        Assert.Equal(a.Id, back.ActiveProfileId);
        Assert.Equal(["B"], h.Redo(back)!.Profiles.Select(p => p.Name));
    }

    // ── Earlier versions ──

    [Fact]
    public void VersionsAreKeptPerStretchThinnedAndSurviveARestart()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lamekeq-history-{Guid.NewGuid():N}.json");
        try
        {
            var v = new ProfileVersions(path);
            var d = Device(new Profile { Name = "A", CustomFilters = [new EqFilter(FilterType.Peak, 1000, 2, 1)] });
            DeviceProfile Change(double balance, DateTime at) { var n = d.WithProfile(d.Profiles[0] with { BalanceDb = balance }); v.Note(d, n, at); return n; }
            d = Change(1, T0); d = Change(2, T0.AddMinutes(1)); d = Change(3, T0.AddMinutes(9)); // one stretch
            Assert.Single(v.Of("{D}"));
            Assert.Equal(0, v.Of("{d}")[0].Profile.BalanceDb);
            d = Change(4, T0.AddMinutes(40));
            Assert.Equal(3, v.Of("{d}")[0].Profile.BalanceDb); // as it was before the second stretch
            for (int day = 1; day <= 60; day++) for (int k = 0; k < 3; k++) d = Change(day / 10.0 + k, T0.AddDays(day).AddHours(k));
            Assert.InRange(v.Of("{d}").Count, 25, ProfileVersions.MaxPerProfile);
            // Deleted: always kept, even in the middle of a stretch.
            var last = T0.AddDays(60).AddHours(2.01);
            v.Note(d, d with { Profiles = [] }, last);
            var again = new ProfileVersions(path);
            Assert.Equal(d.Profiles[0].BalanceDb, again.Of("{d}")[0].Profile.BalanceDb);
            Assert.Equal(2, again.Of("{d}")[0].Profile.CustomFilters[0].GainDb);
            again.Clear("{d}");
            Assert.Empty(new ProfileVersions(path).Of("{d}"));
            File.WriteAllText(path, "{ broken");
            Assert.Empty(new ProfileVersions(path).Of("{d}"));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void VersionsNeverHoldTheHearingFit()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lamekeq-history-{Guid.NewGuid():N}.json");
        try
        {
            var v = new ProfileVersions(path);
            var d = Device(new Profile { HearingFit = new HearingFit { Taken = T0, Left = [new HearingPoint(1000, -50)] } });
            Assert.False(v.Note(d, d.WithProfile(d.Profiles[0] with { HearingFit = null }), T0)); // nothing else changed
            Assert.True(v.Note(d, d with { Profiles = [] }, T0.AddHours(1)));
            Assert.Null(v.Of("{d}")[0].Profile.HearingFit);
            Assert.DoesNotContain("hearingFit", File.ReadAllText(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ImitationFitsTowardsTheOtherModel()
    {
        var hz = ResponseCalculator.LogFrequencies(24);
        FrequencyResponse Curve(params EqFilter[] f) => new(hz, hz.Select(x => f.Sum(y => y.MagnitudeDb(x))).ToArray());
        var mine = Curve(new EqFilter(FilterType.LowShelf, 100, -4, 0.7));
        var other = Curve(new EqFilter(FilterType.LowShelf, 100, 3, 0.7), new EqFilter(FilterType.Peak, 3000, -4, 1.5));
        var fit = EqOptimizer.Fit(mine, other);
        Assert.True(fit.RmsAfterDb < 0.6 && fit.RmsBeforeDb > 2, $"{fit.RmsBeforeDb:0.0} → {fit.RmsAfterDb:0.0}");
    }

    [Fact]
    public void OnlyANewInstallOpensWithTheCockpit()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lamekeq-new-{Guid.NewGuid():N}.json");
        try
        {
            var store = new SettingsStore(path);
            Assert.Equal(DashboardLayout.Cockpit, store.Load().Ui.Layout);
            store.Save(store.Load());
            Assert.Equal(DashboardLayout.Cockpit, store.Load().Ui.Layout);
            // An update: 1.0.7 wrote its view, the first versions none; both keep the panel they had.
            File.WriteAllText(path, "{ \"version\": 2, \"ui\": { \"layout\": \"Cards\" } }");
            Assert.Equal(DashboardLayout.Cards, store.Load().Ui.Layout);
            File.WriteAllText(path, "{ \"version\": 2, \"ui\": { \"layout\": \"Groups\" } }");
            Assert.Equal(DashboardLayout.Groups, store.Load().Ui.Layout);
            File.WriteAllText(path, "{ \"version\": 2, \"ui\": { } }");
            Assert.Equal(DashboardLayout.Cards, store.Load().Ui.Layout);
            File.WriteAllText(path, "{ \"version\": 2 }");
            Assert.Equal(DashboardLayout.Cards, store.Load().Ui.Layout);
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(DashboardLayout.Chain)]
    [InlineData(DashboardLayout.Index)]
    [InlineData(DashboardLayout.Cockpit)]
    [InlineData(DashboardLayout.Zones)]
    public void EarlierVersionsCanStillReadTheFile(DashboardLayout view)
    {
        var path = Path.Combine(Path.GetTempPath(), $"lamekeq-settings-{Guid.NewGuid():N}.json");
        try
        {
            var store = new SettingsStore(path);
            store.Save(new AppSettings
            {
                Ui = new UiSettings { Layout = view, HiddenViews = ["Chain", "FromTheFuture"] },
                Devices = [Device(new Profile { Mode = SoundMode.Taste, Taste = new TasteSettings { BassDb = 3 } })],
                AutoSwitch = new AutoSwitchSettings { Rules = [new AppRule("spotify", SoundMode.Taste), new AppRule("game", SoundMode.Game)] },
            });
            // Values that 1.0.7 does not know would make it start from scratch: none may be written.
            var text = File.ReadAllText(path);
            Assert.DoesNotContain("\"Taste\"", text);
            Assert.Contains("\"layout\": \"Cards\"", text);
            var back = store.Load();
            Assert.Equal(view, back.Ui.Layout);
            Assert.Equal(["Chain", "FromTheFuture"], back.Ui.HiddenViews);
            Assert.Equal(SoundMode.Taste, back.Devices[0].Profiles[0].Mode);
            Assert.Equal([SoundMode.Taste, SoundMode.Game], back.AutoSwitch.Rules.Select(r => r.Mode));
            // As a build before this rule wrote them, and an ordinary file.
            File.WriteAllText(path, text.Replace("\"mode\": \"Custom\"", "\"mode\": \"Taste\"").Replace("\"tasteMode\": true", "\"x\": 0"));
            Assert.Equal(SoundMode.Taste, store.Load().Devices[0].Profiles[0].Mode);
            store.Save(new AppSettings { Ui = new UiSettings { Layout = DashboardLayout.Groups }, Devices = [Device(new Profile { Mode = SoundMode.Movie })] });
            Assert.Equal(DashboardLayout.Groups, store.Load().Ui.Layout);
            Assert.Equal(SoundMode.Movie, store.Load().Devices[0].Profiles[0].Mode);
        }
        finally { File.Delete(path); }
    }
}
