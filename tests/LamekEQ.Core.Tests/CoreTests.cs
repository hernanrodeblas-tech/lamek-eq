using System.Globalization;
using LamekEQ.Core.Apo;
using LamekEQ.Core.AutoEq;
using LamekEQ.Core.Dsp;
using LamekEQ.Core.Profiles;
using LamekEQ.Core.Squig;

namespace LamekEQ.Core.Tests;

public class EqFilterTests
{
    [Fact]
    public void ParsesAndFormatsWithInvariantCulture()
    {
        var old = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("es-ES"); // decimal comma must not leak into APO files
        try
        {
            Assert.True(EqFilter.TryParse("Filter 1: ON LSC Fc 105 Hz Gain 6.5 dB Q 0.70", out var f));
            Assert.Equal(FilterType.LowShelf, f!.Type);
            Assert.Equal(105, f.FrequencyHz);
            Assert.Equal(6.5, f.GainDb);
            Assert.Equal("Filter: ON LSC Fc 105 Hz Gain 6.5 dB Q 0.7", f.ToApoLine());
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Theory]
    [InlineData("Filter: ON LP Fc 100 Hz")]
    [InlineData("Preamp: -3 dB")]
    [InlineData("Filter 2: ON PK Fc 0 Hz Gain 1 dB Q 1")]
    public void RejectsUnsupportedLines(string line) => Assert.False(EqFilter.TryParse(line, out _));

    [Fact]
    public void PeakHasItsGainAtCentreFrequency()
    {
        var f = new EqFilter(FilterType.Peak, 1000, -4.5, 2);
        Assert.Equal(-4.5, f.MagnitudeDb(1000), 2);
        Assert.InRange(f.MagnitudeDb(100), -0.2, 0.2);
    }

    [Fact]
    public void LowShelfBoostsLowsOnly()
    {
        var f = new EqFilter(FilterType.LowShelf, 100, 8, 0.707);
        Assert.Equal(8, f.MagnitudeDb(15), 1);
        Assert.InRange(f.MagnitudeDb(5000), -0.1, 0.1);
    }
}

public class AutoEqTests
{
    private const string Index = """
        # Index
        - [Sennheiser HD 600](./oratory1990/over-ear/Sennheiser%20HD%20600) by oratory1990
        - [Sennheiser HD 600](./crinacle/GRAS%2043AG-7%20over-ear/Sennheiser%20HD%20600) by crinacle on GRAS 43AG-7
        - [1MORE Aero (ANC Off)](./HypetheSonics/GRAS%20RA0045%20in-ear/1MORE%20Aero%20(ANC%20Off)) by HypetheSonics on GRAS RA0045
        - [Sennheiser HD 650](./Rtings/over-ear/Sennheiser%20HD%20650) by Rtings
        """;

    [Fact]
    public void ParsesIndexIncludingParenthesesInPaths()
    {
        var idx = AutoEqClient.ParseIndex(Index);
        Assert.Equal(4, idx.Count);
        var aero = idx[2];
        Assert.Equal("1MORE Aero (ANC Off)", aero.Name);
        Assert.Equal("HypetheSonics/GRAS RA0045 in-ear/1MORE Aero (ANC Off)", aero.Path);
        Assert.Equal("GRAS RA0045", aero.Rig);
        Assert.Null(idx[0].Rig);
    }

    [Fact]
    public void SearchMatchesAllWordsAndPrefersBestSource()
    {
        var idx = AutoEqClient.ParseIndex(Index);
        var r = AutoEqClient.Search(idx, "hd600 ");
        Assert.Equal(2, r.Count); // spacing-insensitive
        Assert.Empty(AutoEqClient.Search(idx, "hd 700"));
        r = AutoEqClient.Search(idx, "SENNHEISER hd 600");
        Assert.Equal(2, r.Count);
        Assert.Equal("oratory1990", r[0].Source);
        Assert.Single(AutoEqClient.Search(idx, "aero anc off"));
    }

    [Fact]
    public void BuildsEncodedParametricEqUrl()
    {
        var url = AutoEqClient.ParametricEqUrl(AutoEqClient.DefaultBaseUrl, "oratory1990/over-ear/Sennheiser HD 600");
        Assert.Equal(AutoEqClient.DefaultBaseUrl + "oratory1990/over-ear/Sennheiser%20HD%20600/Sennheiser%20HD%20600%20ParametricEQ.txt", url);
    }

    [Fact]
    public void ParsesParametricEqFile()
    {
        var eq = AutoEqClient.ParseParametricEq("Preamp: -6.3 dB\r\nFilter 1: ON LSC Fc 105 Hz Gain 6.5 dB Q 0.70\r\nFilter 2: ON PK Fc 125 Hz Gain -2.7 dB Q 0.55\r\n");
        Assert.Equal(-6.3, eq.PreampDb);
        Assert.Equal(2, eq.Filters.Count);
        Assert.Equal(FilterType.Peak, eq.Filters[1].Type);
    }
}

public class SpatialTests
{
    private static readonly SurroundSettings Default = new() { Enabled = true };

    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    [InlineData(96000)]
    public void MonoSignalKeepsItsLevel(int rate)
    {
        foreach (var preset in Enum.GetValues<RoomPreset>())
            MonoLevel(SpatialIrGenerator.Generate(Default with { RoomType = preset, Room = 0.8 }, rate));
        MonoLevel(SpatialIrGenerator.Generate(Default, rate));
    }

    private static void MonoLevel(SpatialIrSet set)
    {
        // Energy over 200 Hz – 4 kHz (single frequencies may sit in a narrow reflection notch).
        var band = ResponseCalculator.LogFrequencies(96).Where(f => f is >= 200 and <= 4000).ToArray();
        double db = 10 * Math.Log10(band.Average(f => Math.Pow(set.MonoGain(f), 2)));
        Assert.InRange(db, -1.5, 1.5);
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.4, true)]
    [InlineData(1.0, true)]
    [InlineData(0.4, true, true)]
    [InlineData(1.0, true, true)]
    [InlineData(0.6, true, false, RoomPreset.Studio)]
    [InlineData(1.0, true, false, RoomPreset.Studio)]
    [InlineData(0.6, true, false, RoomPreset.Cinema)]
    [InlineData(1.0, true, true, RoomPreset.Cinema)]
    public void TimbreStaysNeutral(double room, bool upmix, bool upmix71 = false, RoomPreset preset = RoomPreset.Living)
    {
        // Smoothed to 1/3 octave, a hard-panned source stays within ±4 dB from 60 Hz to 12 kHz. So does a
        // centred one with the virtual centre speaker; without it, two virtual speakers have the same
        // "phantom centre" dip around 1–2 kHz as real ones (about −6 dB), so allow ±7 dB there.
        // The anti-clipping preamp stays modest.
        double centreTol = upmix ? 4 : 7;
        var set = SpatialIrGenerator.Generate(Default with { Room = room, Upmix51 = upmix, Upmix71 = upmix71, RoomType = preset }, 48000);
        var fine = ResponseCalculator.LogFrequencies(96);
        double Smoothed(double f, Func<double, double> power) =>
            10 * Math.Log10(fine.Where(x => Math.Abs(Math.Log2(x / f)) <= 1.0 / 6).Average(power));
        foreach (var f in ResponseCalculator.LogFrequencies(24).Where(f => f is >= 60 and <= 12000))
        {
            Assert.InRange(Smoothed(f, x => Math.Pow(set.MonoGain(x), 2)), -centreTol, centreTol);
            // L only (unit level): ears get Mid ± Side → mean per-ear power |Mid|² + |Side|²; without the effect
            // the same input gives 1 and 0, i.e. 0.5 per ear, hence the factor 2.
            Assert.InRange(Smoothed(f, x =>
            {
                var m = SpatialIrSet.Dft(set.Mid, x, set.SampleRate).Magnitude;
                var s = SpatialIrSet.Dft(set.Side, x, set.SampleRate).Magnitude;
                return 2 * (m * m + s * s);
            }), -4, 4);
        }
        Assert.True(ResponseCalculator.AutoPreampDb(new Profile(), set) >= -8);
    }

    [Fact]
    public void BuiltInKu100HeadShipsAndIsUsed()
    {
        var path = SofaHrtf.ResolvePath(SofaHrtf.BuiltInKu100);
        Assert.True(File.Exists(path), $"missing {path}");
        Assert.True(SofaHrtf.LoadCached(path!).Measurements.Count >= 1000);
        var ku = SpatialIrGenerator.Generate(Default with { HrtfFile = SofaHrtf.BuiltInKu100 }, 48000);
        var model = SpatialIrGenerator.Generate(Default, 48000);
        Assert.NotEqual(model.Side, ku.Side);
        var band = ResponseCalculator.LogFrequencies(96).Where(f => f is >= 200 and <= 4000).ToArray();
        Assert.InRange(10 * Math.Log10(band.Average(f => Math.Pow(ku.MonoGain(f), 2))), -1.5, 1.5);
        Assert.Equal("C:\\x\\a.sofa", SofaHrtf.ResolvePath("C:\\x\\a.sofa"));
    }

    [Fact]
    public void SevenOneAddsSideAndBackSpeakers()
    {
        // 7.1 keeps the level of 5.1 and of a mono source, changes only the surround (side) path, and that path
        // now has arrivals from both delayed pairs: energy right after 10 ms (sides) and after 19 ms (backs).
        var five = SpatialIrGenerator.Generate(Default with { Room = 0, SurroundLevel = 1 }, 48000);
        var seven = SpatialIrGenerator.Generate(Default with { Room = 0, SurroundLevel = 1, Upmix71 = true }, 48000);
        Assert.NotEqual(five.Side, seven.Side);
        var band = ResponseCalculator.LogFrequencies(96).Where(f => f is >= 200 and <= 4000).ToArray();
        double Db(SpatialIrSet s) => 10 * Math.Log10(band.Average(f => Math.Pow(s.MonoGain(f), 2)));
        Assert.InRange(Db(seven), -1.5, 1.5);
        Assert.InRange(Db(seven) - Db(five), -1, 1);
        double Energy(float[] x, double fromMs, double toMs) =>
            x.Skip((int)(fromMs * 48)).Take((int)((toMs - fromMs) * 48)).Sum(v => (double)v * v);
        // 2 ms base delay + pair delay; windows 3 ms wide catch each pair's direct arrival.
        Assert.True(Energy(seven.Side, 11.5, 14.5) > 0.01 * Energy(seven.Side, 0, 300), "side pair missing");
        Assert.True(Energy(seven.Side, 20.5, 23.5) > 0.01 * Energy(seven.Side, 0, 300), "back pair missing");
        Assert.True(Energy(five.Side, 20.5, 23.5) < 0.2 * Energy(seven.Side, 20.5, 23.5), "5.1 should have no back pair");
    }

    [Fact]
    public void ModesKeepTheChosenSpeakerLayout()
    {
        var p = new Profile { Surround = new SurroundSettings { Enabled = true, Upmix71 = true, RoomType = RoomPreset.Cinema } };
        var movie = p.WithMode(SoundMode.Movie).Surround;
        Assert.True(movie.Upmix51 && movie.Upmix71);
        Assert.Equal(RoomPreset.Cinema, movie.RoomType);
        Assert.True(new Profile().WithMode(SoundMode.Movie).Surround.Upmix71); // Movie and Game are 7.1 themselves
        Assert.False(new Profile().WithMode(SoundMode.Music).Surround.Upmix51);
    }

    [Fact]
    public void LeftOnlySignalIsLouderAndEarlierInLeftEar()
    {
        var set = SpatialIrGenerator.Generate(Default with { Room = 0, Upmix51 = false }, 48000);
        // L = impulse, R = 0 → M = S = impulse; left ear = Mid + Side, right ear = Mid − Side.
        var left = set.Mid.Zip(set.Side, (m, s) => m + s).ToArray();
        var right = set.Mid.Zip(set.Side, (m, s) => m - s).ToArray();
        int PeakIndex(float[] x) => Array.IndexOf(x, x.MaxBy(Math.Abs));
        Assert.True(PeakIndex(left) < PeakIndex(right), "interaural time difference missing");
        double Energy(float[] x) => x.Sum(v => (double)v * v);
        Assert.True(Energy(left) > 1.5 * Energy(right), "interaural level difference missing");
    }

    [Fact]
    public void IsDeterministic()
    {
        var a = SpatialIrGenerator.Generate(Default, 48000);
        var b = SpatialIrGenerator.Generate(Default, 48000);
        Assert.Equal(a.Mid, b.Mid);
        Assert.Equal(a.Side, b.Side);
    }

    [Fact]
    public void AutoPreampPreventsClipping()
    {
        var p = new Profile { Bass = new BassSettings { Enabled = true, GainDb = 9 }, Surround = Default };
        var set = SpatialIrGenerator.Generate(p.Surround, 48000);
        var pre = ResponseCalculator.AutoPreampDb(p, set);
        Assert.True(pre <= -9, $"preamp {pre} dB does not cover a 9 dB bass boost");
        Assert.Equal(-0.3, ResponseCalculator.AutoPreampDb(new Profile(), null));
    }
}

public class ApoConfigTests
{
    private static AppSettings Sample() => new()
    {
        Devices =
        [
            new DeviceProfile
            {
                EndpointGuid = "{ed4e4670-82a2-4d0f-8f35-52d6d1c7b925}",
                DisplayName = "Auriculares (AN01)",
                Profiles = [new Profile
                {
                    Name = "AN01",
                    CustomFilters = [new EqFilter(FilterType.Peak, 3000, -2.5, 1.5)],
                    Bass = new BassSettings { Enabled = true, GainDb = 4, FrequencyHz = 80 },
                    Surround = new SurroundSettings { Enabled = true },
                }],
            },
            new DeviceProfile { EndpointGuid = "{11111111-2222-3333-4444-555555555555}", Profiles = [new Profile { Enabled = false }] },
        ],
    };

    [Fact]
    public void BuildsPerDeviceSectionWithMidSideVirtualiser()
    {
        var old = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        try
        {
            var text = ApoConfigWriter.BuildText(Sample(), d => SpatialIrGenerator.Generate(d.ActiveProfile!.Surround, 48000));
            Assert.Contains("Device: {ed4e4670-82a2-4d0f-8f35-52d6d1c7b925}; {ED4E4670-82A2-4D0F-8F35-52D6D1C7B925}", text);
            Assert.DoesNotContain("11111111", text); // disabled profile is skipped
            Assert.Contains("Filter: ON PK Fc 3000 Hz Gain -2.5 dB Q 1.5", text);
            Assert.Contains("Filter: ON LSC Fc 80 Hz Gain 4 dB Q 0.707", text);
            Assert.Contains("If: sampleRate == 44100 and inputChannelCount == 2", text);
            Assert.Contains("ElseIf: sampleRate == 48000 and inputChannelCount == 2", text);
            Assert.Contains("Convolution: dev-52d6d1c7b925/mid_48000.wav", text);
            Assert.DoesNotMatch(@"Preamp: -?\d+,\d", text);
            Assert.EndsWith("Device: all" + Environment.NewLine, text);
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    private const string StockConfig =
        "Preamp: -6 dB\r\nInclude: example.txt\r\nGraphicEQ: 25 0; 40 0; 63 0; 100 0; 160 0; 250 0; 400 0; 630 0; 1000 0; 1600 0; 2500 0; 4000 0; 6300 0; 10000 0; 16000 0\r\n";

    [Fact]
    public void ReplacesStockDemoConfigKeepingABackup()
    {
        Assert.True(ApoConfigWriter.IsStockDemo(StockConfig));
        Assert.False(ApoConfigWriter.IsStockDemo(StockConfig.Replace("100 0", "100 3")));
        Assert.False(ApoConfigWriter.IsStockDemo("Preamp: -6 dB\nInclude: example.txt\n"));

        var dir = Directory.CreateTempSubdirectory("lamekeq-stock-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "config.txt"), StockConfig);
            var w = new ApoConfigWriter(dir);
            w.EnsureIncluded();
            Assert.Equal(StockConfig, File.ReadAllText(w.StockBackup));
            Assert.Contains(w.IncludeLine, File.ReadAllText(w.ConfigTxt));
            Assert.DoesNotContain("Include: example.txt", File.ReadAllText(w.ConfigTxt));
            Assert.False(w.HasForeignSettings());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void WritesFilesAndIncludesOnce()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq-test-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "config.txt"), "Preamp: -1 dB");
            var w = new ApoConfigWriter(dir);
            w.EnsureIncluded();
            w.EnsureIncluded();
            var cfg = File.ReadAllText(w.ConfigTxt);
            Assert.Equal(1, cfg.Split(w.IncludeLine).Length - 1);
            Assert.StartsWith("Preamp: -1 dB" + Environment.NewLine, cfg);

            w.Write(Sample());
            var wav = Path.Combine(w.OurDirectory, "dev-52d6d1c7b925", "side_44100.wav");
            var bytes = File.ReadAllBytes(wav);
            Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal(3, BitConverter.ToInt16(bytes, 20));      // IEEE float
            Assert.Equal(44100, BitConverter.ToInt32(bytes, 24));
            Assert.Contains("Device:", File.ReadAllText(w.MainFile));

            // Turning the virtualiser off removes that device's impulse responses.
            var s = Sample();
            s.Devices[0] = s.Devices[0].WithProfile(s.Devices[0].ActiveProfile! with { Surround = new SurroundSettings() });
            w.Write(s);
            Assert.False(Directory.Exists(Path.Combine(w.OurDirectory, "dev-52d6d1c7b925")));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}

public class SettingsStoreTests
{
    [Fact]
    public void RoundTripsProfiles()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq-settings-").FullName;
        try
        {
            var store = new SettingsStore(Path.Combine(dir, "settings.json"));
            var settings = new AppSettings
            {
                Devices = [new DeviceProfile
                {
                    EndpointGuid = "{a}",
                    Profiles = [new Profile
                    {
                        AutoEq = new AutoEqSelection { Name = "X", Source = "oratory1990", Path = "o/x/X", Filters = [new EqFilter(FilterType.HighShelf, 10000, -3, 0.7)] },
                    }],
                }],
            };
            store.Save(settings);
            var back = store.Load();
            Assert.Equal(FilterType.HighShelf, back.Devices[0].ActiveProfile!.AutoEq!.Filters[0].Type);
            Assert.Contains("\"highShelf\"", File.ReadAllText(store.Path), StringComparison.OrdinalIgnoreCase);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}

public class MultiProfileTests
{
    [Fact]
    public void MigratesSingleProfileSettingsFromVersion01()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq-migrate-").FullName;
        try
        {
            var path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, """
                { "version": 1, "devices": [ { "endpointGuid": "{a}", "displayName": "AN01",
                  "profile": { "name": "Castor", "bass": { "enabled": true, "gainDb": 5, "frequencyHz": 90 } } } ] }
                """);
            var s = new SettingsStore(path).Load();
            Assert.Equal("en", s.Ui.Language);
            var d = Assert.Single(s.Devices);
            Assert.Null(d.LegacyProfile);
            Assert.Equal("Castor", Assert.Single(d.Profiles).Name);
            Assert.Equal(d.Profiles[0].Id, d.ActiveProfileId);
            Assert.True(d.ActiveProfile!.Bass.Enabled);

            new SettingsStore(path).Save(s);
            Assert.DoesNotContain("\"profile\"", File.ReadAllText(path));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void ConfigUsesOnlyTheActiveProfile()
    {
        var castor = new Profile { Name = "Castor 2 Pro", CustomFilters = [new EqFilter(FilterType.Peak, 2000, -3, 2)] };
        var vibe = new Profile { Name = "Vibe X", CustomFilters = [new EqFilter(FilterType.Peak, 6000, 2, 3)] };
        var device = new DeviceProfile { EndpointGuid = "{a}", Profiles = [castor, vibe], ActiveProfileId = vibe.Id };
        var text = ApoConfigWriter.BuildText(new AppSettings { Devices = [device] }, _ => null);
        Assert.Contains("Fc 6000 Hz", text);
        Assert.DoesNotContain("Fc 2000 Hz", text);

        var renamed = device.WithProfile(vibe with { Name = "KZ Vibe X" });
        Assert.Equal(2, renamed.Profiles.Count);
        Assert.Equal("KZ Vibe X", renamed.ActiveProfile!.Name);
    }
}

public class SquigTests
{
    [Fact]
    public void ParsesSitesHonouringOptOutAndUrlTypes()
    {
        const string json = """
            [ { "username": "superreview", "name": "Super* Review", "urlType": "root", "dbs": [ { "type": "IEMs", "folder": "/" }, { "type": "Headphones", "folder": "/headphones/" } ] },
              { "username": "aden", "name": "aden", "urlType": "subdomain", "dbs": [ { "type": "IEMs", "folder": "/" } ] },
              { "username": "x", "name": "Lab", "urlType": "labFolder", "dbs": [ { "type": "Speakers", "folder": "/" }, { "type": "5128", "folder": "5128" } ] },
              { "username": "crinacle", "name": "Hangout", "urlType": "altDomain", "altDomain": "https://graph.hangout.audio", "dbs": [ { "type": "IEMs", "folder": "/" } ] } ]
            """;
        var opted = SquigClient.ParseOptedOut("let optedOut = [\n  '64audio',\n  'crinacle'\n];");
        Assert.Contains("crinacle", opted);
        var dbs = SquigClient.ParseSites(json, opted);
        Assert.Equal(
            ["https://squig.link/", "https://squig.link/headphones/", "https://aden.squig.link/", "https://squig.link/lab/x/5128/"],
            dbs.Select(d => d.Url));
    }

    [Fact]
    public void ParsesPhoneBookVariants()
    {
        var db = new SquigDatabase("a", "A", "IEMs", "https://a.squig.link/");
        var entries = SquigClient.ParsePhoneBook("""
            [ { "name": "_EQ", "phones": [ { "name": "Sandbox", "file": "EQ" } ] },
              { "name": "KZ", "phones": [
                  { "name": "Vibe X", "file": "KZ Vibe X" },
                  { "name": "Castor Pro 2", "file": ["KZ Castor Pro 2 0000", "KZ Castor Pro 2 1111"], "suffix": ["(0000)", "(1111)"] },
                  { "name": "Castor", "file": ["KZ Castor", "KZ Castor bass"] } ] } ]
            """, db);
        Assert.Equal(["KZ Vibe X", "KZ Castor Pro 2 (0000)", "KZ Castor Pro 2 (1111)", "KZ Castor", "KZ Castor bass"], entries.Select(e => e.Name));
        Assert.Equal("https://a.squig.link/data/KZ%20Vibe%20X%20L.txt", SquigClient.MeasurementUrl(entries[0], "L"));
        Assert.Equal(2, SquigClient.Search(entries, "castor pro 2").Count);
    }

    [Fact]
    public void ParsesRewExports()
    {
        var fr = FrequencyResponse.Parse("* REW\n* Note\nFreq(Hz) SPL(dB) Phase\n" +
            string.Join("\n", Enumerable.Range(0, 20).Select(i => FormattableString.Invariant($"{20 * Math.Pow(2, i / 2.0):0.###}\t{i * 0.5:0.0}\t0"))));
        // Same data from a comma-decimal locale, tab-separated.
        var es = FrequencyResponse.Parse(string.Join("\n", Enumerable.Range(0, 20).Select(i => $"{20 * Math.Pow(2, i / 2.0):0.###}\t{i * 0.5:0.0}".Replace(".", ","))));
        Assert.Equal(fr.Hz, es.Hz);
        Assert.Equal(20, fr.Hz.Length);
        Assert.Equal(0.25, fr.At(20 * Math.Pow(2, 0.25)), 2);
    }
}

public class EqOptimizerTests
{
    private static FrequencyResponse Curve(Func<double, double> db)
    {
        var hz = ResponseCalculator.LogFrequencies(48);
        return new FrequencyResponse(hz, hz.Select(db).ToArray());
    }

    [Fact]
    public void RecoversAKnownCorrection()
    {
        // Target: a Harman-like tilt. Measurement = target minus a known EQ: the fit must undo it.
        var target = Curve(f => 6 * Math.Exp(-Math.Pow(Math.Log10(f / 20) / 0.6, 2)) + 8 * Math.Exp(-Math.Pow(Math.Log2(f / 3000), 2)));
        var known = new[]
        {
            new EqFilter(FilterType.Peak, 200, -4, 1.2),
            new EqFilter(FilterType.Peak, 2500, 5, 2),
            new EqFilter(FilterType.Peak, 6000, -6, 4),
            new EqFilter(FilterType.LowShelf, 100, 3, 0.7),
        };
        var meas = Curve(f => target.At(f) - known.Sum(k => k.MagnitudeDb(f)) + 3);
        var r = EqOptimizer.Fit(meas, target);
        Assert.True(r.RmsBeforeDb > 1.5, $"before {r.RmsBeforeDb:0.00}");
        Assert.True(r.RmsAfterDb < 0.6, $"after {r.RmsAfterDb:0.00}");
        Assert.InRange(r.Filters.Count, 3, 10);
    }

    [Fact]
    public void NeverBoostsMoreThanTheLimit()
    {
        // A deep, narrow notch must not be filled with a huge boost.
        var target = Curve(_ => 0);
        var meas = Curve(f => -25 * Math.Exp(-Math.Pow(Math.Log2(f / 4000) * 6, 2)));
        var r = EqOptimizer.Fit(meas, target, new EqFitOptions { MaxBoostDb = 6 });
        var eqMax = ResponseCalculator.LogFrequencies(48).Max(f => r.Filters.Sum(x => x.MagnitudeDb(f)));
        Assert.True(eqMax <= 7, $"max boost {eqMax:0.0} dB");
    }
}

public class MeasurementTests
{
    [Fact]
    public void FindsOtherMeasurementsOfTheSameModel()
    {
        SquigDatabase Db(string u, string type = "IEMs") => new(u, u, type, $"https://{u}.squig.link/");
        var vibe = new SquigEntry("KZ", "Vibe X", "", "KZ Vibe X", Db("a"));
        var index = new[]
        {
            vibe,
            new SquigEntry("KZ", "Vibe-X", "", "KZ Vibe-X", Db("b")),
            new SquigEntry("KZ", "Vibe X", "", "KZ Vibe X 2", Db("b")),      // same database: once
            new SquigEntry("KZ", "Vibe X", "", "KZ Vibe X", Db("c", "5128")), // other rig: no
            new SquigEntry("KZ", "Vibe X Pro", "", "KZ Vibe X Pro", Db("d")),  // other model: no
        };
        var same = SquigClient.FindSameModel(index, vibe);
        Assert.Equal(["b"], same.Select(e => e.Database.Username));
    }

    [Fact]
    public void AveragesAfterNormalizingLevels()
    {
        var hz = ResponseCalculator.LogFrequencies(24);
        var quiet = new FrequencyResponse(hz, hz.Select(f => f > 5000 ? 70.0 : 60.0).ToArray());
        var loud = new FrequencyResponse(hz, hz.Select(f => f > 5000 ? 96.0 : 90.0).ToArray());
        var avg = FrequencyResponse.AverageNormalized([quiet, loud]);
        Assert.Equal(0, avg.At(1000), 3);
        Assert.Equal(8, avg.At(10000), 3); // (10 + 6) / 2
    }

    [Fact]
    public void ReadsAutoEqCsvColumns()
    {
        var csv = "frequency,raw,smoothed,target\n" + string.Join("\n",
            Enumerable.Range(0, 12).Select(i => FormattableString.Invariant($"{20 * Math.Pow(2, i):0.##},{-i},0,{i * 0.5}")));
        Assert.Equal(-3, FrequencyResponse.FromCsvColumn(csv, "raw").At(160), 3);
        Assert.Equal(1.5, FrequencyResponse.FromCsvColumn(csv, "target").At(160), 3);
    }
}

public class SoundModeTests
{
    [Fact]
    public void FidelityAddsNothingButTheCorrection()
    {
        var p = new Profile
        {
            AutoEq = new AutoEqSelection { Name = "X", Source = "s", Path = "p", Filters = [new EqFilter(FilterType.Peak, 1000, -3, 1)] },
            Bass = new BassSettings { Enabled = true, GainDb = 9 },
            Surround = new SurroundSettings { Enabled = true, Room = 0.9 },
        }.WithMode(SoundMode.Fidelity);
        Assert.Equal(SoundMode.Fidelity, p.Mode);
        Assert.False(p.Bass.Enabled);
        Assert.False(p.Surround.Enabled);
        Assert.Equal(0.9, p.Surround.Room); // the user's 3D values survive for later
        Assert.Single(p.ActiveFilters());
    }

    [Theory]
    [InlineData(SoundMode.Music)]
    [InlineData(SoundMode.Movie)]
    [InlineData(SoundMode.Game)]
    [InlineData(SoundMode.Voice)]
    public void ModesAreGentleAndNeverClip(SoundMode mode)
    {
        var p = new Profile().WithMode(mode);
        Assert.Equal(mode, p.Mode);
        var preset = SoundModes.Preset(mode)!;
        Assert.All(preset.Voicing, f => Assert.InRange(f.GainDb, -6, 3));
        Assert.Equal(preset.Voicing.Count + (p.Bass.Enabled ? 1 : 0), p.ActiveFilters().Count());
        var spatial = p.Surround.Enabled ? SpatialIrGenerator.Generate(p.Surround, 48000) : null;
        var pre = ResponseCalculator.AutoPreampDb(p, spatial);
        Assert.InRange(pre, -12, 0);
    }

    [Fact]
    public void CustomRemovesTheVoicingAndKeepsUserValues()
    {
        var game = new Profile().WithMode(SoundMode.Game) with { Bass = new BassSettings { Enabled = true, GainDb = 4 } };
        var custom = game.WithMode(SoundMode.Custom);
        Assert.Equal(SoundMode.Custom, custom.Mode);
        Assert.Equal(4, custom.Bass.GainDb);
        Assert.True(custom.Surround.Enabled);
        Assert.Single(custom.ActiveFilters()); // only the user's bass shelf
    }
}

public class PhantomProfileTests
{
    [Fact]
    public void LoadingDropsUntouchedDuplicateProfiles()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq-phantom-").FullName;
        try
        {
            var phantom = new Profile { Name = "Profile 1" };
            var real = new Profile { Name = "Profile 1", Bass = new BassSettings { Enabled = true } };
            var vibe = new Profile { Name = "KZ Vibe X" };
            var store = new SettingsStore(Path.Combine(dir, "settings.json"));
            store.Save(new AppSettings
            {
                Devices =
                [
                    new DeviceProfile { EndpointGuid = "{a}", Profiles = [phantom, real], ActiveProfileId = real.Id },
                    new DeviceProfile { EndpointGuid = "{b}", Profiles = [new Profile { Name = "Perfil 1" }, vibe], ActiveProfileId = vibe.Id },
                    new DeviceProfile { EndpointGuid = "{c}", Profiles = [phantom] }, // the only (active) one stays
                ],
            });
            var s = store.Load();
            Assert.Equal([real.Id], s.Devices[0].Profiles.Select(p => p.Id));
            Assert.Equal(["KZ Vibe X"], s.Devices[1].Profiles.Select(p => p.Name));
            Assert.Single(s.Devices[2].Profiles);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}

public class FirstBlockTests
{
    [Fact]
    public void ForegroundAppWinsOverBackgroundAudio()
    {
        var s = new AutoSwitchSettings
        {
            Enabled = true,
            Rules = [new AppRule("Spotify", SoundMode.Music), new AppRule("cs2.exe", SoundMode.Game), new AppRule("vlc", SoundMode.Movie)],
        };
        Assert.Equal(SoundMode.Game, AutoSwitchResolver.Resolve(s, "CS2", ["spotify"])!.Mode);
        Assert.Equal(SoundMode.Music, AutoSwitchResolver.Resolve(s, "explorer", ["chrome", "Spotify.exe", "vlc"])!.Mode);
        Assert.Null(AutoSwitchResolver.Resolve(s, "explorer", ["chrome"]));
        Assert.Null(AutoSwitchResolver.Resolve(s with { Enabled = false }, "cs2", []));
    }

    [Theory]
    [InlineData("ctrl+alt+e", "Ctrl+Alt+E")]
    [InlineData("Alt + Shift + F12", "Alt+Shift+F12")]
    [InlineData("Win+Ctrl+M", "Ctrl+Win+M")]
    public void ParsesHotkeys(string text, string canonical)
    {
        Assert.True(HotkeyGesture.TryParse(text, out var g));
        Assert.Equal(canonical, g!.ToString());
    }

    [Theory]
    [InlineData("E")]          // no modifier: would steal the key everywhere
    [InlineData("Ctrl+A+B")]
    [InlineData("")]
    public void RejectsBadHotkeys(string text) => Assert.False(HotkeyGesture.TryParse(text, out _));

    [Fact]
    public void BalanceAndPerEarCorrectionWriteChannelSections()
    {
        var p = new Profile
        {
            BalanceDb = 2,
            AutoEq = new AutoEqSelection
            {
                Name = "IEM", Source = "s", Path = "p", Origin = AutoEqSelection.SquigOrigin,
                Filters = [new EqFilter(FilterType.Peak, 2000, -3, 2)],
                FiltersRight = [new EqFilter(FilterType.Peak, 6000, 2, 2)],
                RightMinusLeftDb = 1.5,
            },
            Bass = new BassSettings { Enabled = true, GainDb = 4, FrequencyHz = 80 },
        };
        Assert.Equal((-2, -1.5), p.ChannelGainsDb()); // balance turns L down; R is the louder side by 1.5 dB
        var text = ApoConfigWriter.BuildText(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [p] }] }, _ => null);
        var lines = text.Split(Environment.NewLine);
        int l = Array.IndexOf(lines, "Channel: L"), r = Array.IndexOf(lines, "Channel: R"), all = Array.IndexOf(lines, "Channel: all");
        Assert.True(l > 0 && r > l && all > r);
        Assert.Equal("Preamp: -2.0 dB", lines[l + 1]);
        Assert.Contains("Fc 2000 Hz", lines[l + 2]);
        Assert.Equal("Preamp: -1.5 dB", lines[r + 1]);
        Assert.Contains("Fc 6000 Hz", lines[r + 2]);
        Assert.Contains("LSC Fc 80 Hz", lines[all + 1]);

        // Without differences the output stays as before: no channel sections.
        var plain = ApoConfigWriter.BuildText(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [new Profile()] }] }, _ => null);
        Assert.DoesNotContain("Channel:", plain);
    }

    [Fact]
    public void PerEarFitReportsTheLevelDifference()
    {
        var hz = ResponseCalculator.LogFrequencies(48);
        var target = new FrequencyResponse(hz, hz.Select(_ => 0.0).ToArray());
        var left = new FrequencyResponse(hz, hz.Select(f => 70 + 4 * Math.Exp(-Math.Pow(Math.Log2(f / 3000), 2))).ToArray());
        var right = new FrequencyResponse(hz, hz.Select(f => 72 - 3 * Math.Exp(-Math.Pow(Math.Log2(f / 6000), 2))).ToArray());
        var (l, r, diff) = EqOptimizer.FitPerEar(left, right, target);
        Assert.InRange(diff, 0.5, 2.5);
        Assert.True(l.RmsAfterDb < 0.6 && r.RmsAfterDb < 0.6, $"{l.RmsAfterDb} {r.RmsAfterDb}");
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void CrossfeedNarrowsOnlyTheBassOfTheSide(double strength)
    {
        foreach (var rate in Crossfeed.SampleRates)
        {
            double g = Math.Pow(10, Crossfeed.FeedDb(strength) / 20);
            double dc = (1 - g) / (1 + g);
            Assert.InRange(Crossfeed.SideGain(strength, 10, rate), dc * 0.98, dc * 1.02); // side cut in the bass
            Assert.InRange(Crossfeed.SideGain(strength, 15000, rate), 0.97, 1.0001);       // untouched in the treble
            for (double f = 20; f < rate / 2.0; f *= 1.2)
                Assert.True(Crossfeed.SideGain(strength, f, rate) <= 1.0001, "side gain never above unity (no clipping)");
        }
        Assert.Equal(-12, Crossfeed.FeedDb(0));
        Assert.Equal(-4.5, Crossfeed.FeedDb(1));
    }

    [Fact]
    public void WritesLoudnessCrossfeedAndPlugin()
    {
        var p = new Profile
        {
            Loudness = new LoudnessSettings { Enabled = true, ReferenceDb = -12, Amount = 0.6 },
            Crossfeed = new CrossfeedSettings { Enabled = true, Strength = 0.5 },
            Boost = new VolumeBoostSettings { Enabled = true, GainDb = 6 },
            Night = new NightModeSettings { Enabled = true, Amount = 0.25 },
        };
        var settings = new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [p] }] };
        var text = ApoConfigWriter.BuildText(settings, _ => null, @"C:\x y\LamekEQDsp-abc.dll");
        Assert.Contains("LoudnessCorrection: State 1 ReferenceLevel -12 ReferenceOffset 0 Attenuation 0.60", text);
        Assert.Contains("If: sampleRate == 32000 and inputChannelCount == 2", text);
        Assert.Contains("ElseIf: inputChannelCount == 2", text);
        Assert.Contains("Filter: ON IIR Order 1 Coefficients ", text);
        Assert.Contains("Copy: R=L+-1.0*R", text);
        Assert.Equal("Boost=0.500;Night=0.250;Bass=0.000;BassFreq=0.250;Virtual=0.000;VirtFreq=0.286;Pre=0.000;Exciter=0.000;ExcFreq=0.333;Haptic=0.000;HapFreq=0.505;HapSynth=0.300;HapPunch=0.000;HapLow=0.000;HapHigh=0.727", ApoConfigWriter.PluginChunkText(p));
        Assert.Equal(ApoConfigWriter.PluginChunkText(p), System.Text.Encoding.ASCII.GetString(Convert.FromBase64String(ApoConfigWriter.PluginChunk(p))));
        Assert.Contains($"VSTPlugin: Library \"C:\\x y\\LamekEQDsp-abc.dll\" ChunkData \"{ApoConfigWriter.PluginChunk(p, -0.3)}\"", text); // no EQ: preamp −0.3 dB

        // 3D replaces crossfeed; without a deployed plugin, boost and night mode are left out.
        var with3d = p with { Surround = new SurroundSettings { Enabled = true } };
        Assert.False(with3d.CrossfeedActive);
        var text2 = ApoConfigWriter.BuildText(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [with3d] }] }, _ => null);
        Assert.DoesNotContain("IIR Order 1", text2);
        Assert.DoesNotContain("VSTPlugin", text2);

        // A mode with 3D turns crossfeed off.
        Assert.False(p.WithMode(SoundMode.Game).Crossfeed.Enabled);
        Assert.True(p.WithMode(SoundMode.Voice).Crossfeed.Enabled);
    }

    [Fact]
    public void DynamicBassMovesTheShelfIntoThePlugin()
    {
        var p = new Profile
        {
            Bass = new BassSettings { Enabled = true, GainDb = 9, FrequencyHz = 100, Dynamic = true },
            VirtualBass = new VirtualBassSettings { Enabled = true, Amount = 0.5, FrequencyHz = 80 },
        };
        Assert.True(p.UsesDspPlugin);
        var settings = new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [p] }] };

        // With the plugin: no fixed shelf in Equalizer APO, the plugin gets it (9/15 = 0.6) and the harmonics.
        var text = ApoConfigWriter.BuildText(settings, _ => null, @"C:\p\LamekEQDsp-abc.dll");
        Assert.DoesNotContain("LSC", text);
        Assert.Equal("Boost=0.000;Night=0.000;Bass=0.600;BassFreq=0.286;Virtual=0.500;VirtFreq=0.214;Pre=0.000;Exciter=0.000;ExcFreq=0.333;Haptic=0.000;HapFreq=0.505;HapSynth=0.300;HapPunch=0.000;HapLow=0.000;HapHigh=0.727", ApoConfigWriter.PluginChunkText(p));
        // The plugin is told the preamp, so its level detectors judge the track itself.
        double preamp = ResponseCalculator.AutoPreampDb(p, null);
        Assert.Contains($"ChunkData \"{ApoConfigWriter.PluginChunk(p, preamp)}\"", text);
        Assert.Contains(string.Create(System.Globalization.CultureInfo.InvariantCulture, $";Pre={-preamp / 30:0.000};"), ApoConfigWriter.PluginChunkText(p, preamp));

        // The preamp keeps the headroom of the full shelf plus the harmonics (never louder than the fixed shelf).
        var fixedShelf = p with { Bass = p.Bass with { Dynamic = false }, VirtualBass = new VirtualBassSettings() };
        Assert.Equal(ResponseCalculator.AutoPreampDb(fixedShelf, null) - 1.5, ResponseCalculator.AutoPreampDb(p, null), 1);

        // Without the plugin the fixed shelf is used instead.
        var noPlugin = ApoConfigWriter.BuildText(settings, _ => null);
        Assert.Contains("LSC", noPlugin);
        Assert.DoesNotContain("VSTPlugin:", noPlugin);

        // Choosing a mode keeps the user's dynamic choice.
        Assert.True(p.WithMode(SoundMode.Music).Bass.Dynamic);
    }

    [Fact]
    public void HapticRangePeaksWhereAskedAndNeverCuts()
    {
        // The card's curve (HapticBand) against what the plugin measured in Equalizer APO (30..80 Hz, peak 50, full
        // strength): +14 at the peak, +9.1 and +9.5 at the edges, +3.7 at 150 Hz, +0.1 at 1 kHz (within 1 dB).
        double G(double f) => HapticBand.GainDb(f, 30, 50, 80, 1);
        Assert.Equal(14.0, G(50), 0);
        Assert.InRange(G(30), 8.1, 10.1);
        Assert.InRange(G(80), 8.5, 10.5);
        Assert.InRange(G(150), 2.7, 4.7);
        Assert.InRange(G(1000), 0, 0.5);
        // Never a cut, anywhere, for any shape.
        foreach (var (lo, pk, hi) in new[] { (30.0, 50.0, 80.0), (15.0, 20.0, 150.0), (25.0, 35.0, 100.0), (60.0, 60.0, 60.0) })
            for (double f = 5; f < 5000; f *= 1.05)
                Assert.True(HapticBand.GainDb(f, lo, pk, hi, 1) > -0.01, $"cut at {f:0} Hz for {lo}/{pk}/{hi}");
        // The peak is the highest point.
        Assert.True(HapticBand.GainDb(35, 25, 35, 100, 1) >= HapticBand.GainDb(60, 25, 35, 100, 1));
    }

    [Fact]
    public void HapticFollowsTheModeAndGoesToThePlugin()
    {
        var p = new Profile { Haptic = new HapticSettings { Enabled = true, Amount = 0.8, FrequencyHz = 47.4, Synth = 0.5, Punch = 0.25 } };
        Assert.True(p.UsesDspPlugin);
        // 47.4 Hz on the 15..150 Hz log scale is half-way.
        Assert.Contains(";Haptic=0.800;HapFreq=0.500;HapSynth=0.500;HapPunch=0.250", ApoConfigWriter.PluginChunkText(p));
        // The range around the peak (15..80 Hz by default); one that leaves the peak out shrinks onto it.
        Assert.Contains(";HapLow=0.000;HapHigh=0.727", ApoConfigWriter.PluginChunkText(p));
        var odd = p with { Haptic = p.Haptic with { LowHz = 60, HighHz = 40 } };
        Assert.Contains(";HapLow=0.500;HapHigh=0.500", ApoConfigWriter.PluginChunkText(odd));
        Assert.Contains(";Haptic=0.560;", ApoConfigWriter.PluginChunkText(p.WithMode(SoundMode.Music)));
        var voice = p.WithMode(SoundMode.Voice);
        Assert.False(voice.HapticActive);
        Assert.Contains(";Haptic=0.000;", ApoConfigWriter.PluginChunkText(voice));
        Assert.Equal(p.Haptic, voice.Haptic); // modes scale it but never change the user's settings
        var fixedAmount = voice with { Haptic = voice.Haptic with { FollowMode = false } };
        Assert.Contains(";Haptic=0.800;", ApoConfigWriter.PluginChunkText(fixedAmount));
        var json = System.Text.Json.JsonSerializer.Serialize(p, SettingsStore.JsonOptions);
        Assert.DoesNotContain("HapticActive", json);
        Assert.Equal(p.Haptic, System.Text.Json.JsonSerializer.Deserialize<Profile>(json, SettingsStore.JsonOptions)!.Haptic);
    }

    [Fact]
    public void DialogueClarityWorksOnTheCentreAndExciterGoesToThePlugin()
    {
        var p = new Profile
        {
            Dialogue = new DialogueSettings { Enabled = true, Amount = 0.5 },
            Exciter = new ExciterSettings { Enabled = true, Amount = 0.4, FrequencyHz = 4000 },
        };
        Assert.True(p.UsesDspPlugin);
        var text = ApoConfigWriter.BuildText(new AppSettings { Devices = [new DeviceProfile { EndpointGuid = "{a}", Profiles = [p] }] }, _ => null, @"C:\p\dsp.dll");
        // Mid (L+R) gets the boost, side (L−R) the cut, only for stereo, and the channels are rebuilt afterwards.
        Assert.Contains("If: inputChannelCount == 2\r\nCopy: L=L+R\r\nCopy: R=L+-2*R\r\nChannel: L\r\nFilter: ON PK Fc 2500 Hz Gain 3 dB Q 0.6\r\nChannel: R\r\nFilter: ON PK Fc 2500 Hz Gain -1 dB Q 0.6\r\nChannel: all\r\nCopy: L=0.5*L+0.5*R\r\nCopy: R=L+-1.0*R\r\nEndIf:", text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
        Assert.Contains(";Exciter=0.400;ExcFreq=0.333", ApoConfigWriter.PluginChunkText(p));
        // Headroom: the centre boost (3 dB) and the treble harmonics (0.8 dB) come off the preamp.
        Assert.Equal(-(3 + 0.3 + 0.8), ResponseCalculator.AutoPreampDb(p, null), 1);
        // The settings round-trip without the computed gains.
        var json = System.Text.Json.JsonSerializer.Serialize(p, SettingsStore.JsonOptions);
        Assert.DoesNotContain("MidGainDb", json);
        Assert.Equal(p.Dialogue, System.Text.Json.JsonSerializer.Deserialize<Profile>(json, SettingsStore.JsonOptions)!.Dialogue);
    }

    [Fact]
    public void MicrophoneGetsItsOwnDeviceSection()
    {
        var mic = new MicrophoneSettings { Enabled = true, EndpointGuid = "{Mic-Guid}", DisplayName = "USB mic", Voice = 1, Gate = 0.5, GainDb = 6 };
        var text = ApoConfigWriter.BuildText(new AppSettings { Microphone = mic }, _ => null, @"C:\p\dsp.dll");
        Assert.Contains("Device: {mic-guid}; {MIC-GUID}\r\nFilter: ON HPQ Fc 80 Hz Q 0.707\r\nFilter: ON PK Fc 250 Hz Gain -3 dB Q 1\r\nFilter: ON PK Fc 3500 Hz Gain 5 dB Q 1\r\nVSTPlugin:", text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
        Assert.Contains("Gate=0.500", ApoConfigWriter.MicrophoneChunkText(mic));
        Assert.Contains("Boost=0.500", ApoConfigWriter.MicrophoneChunkText(mic));
        // Its section comes before the closing "Device: all"; switched off, it disappears.
        Assert.True(text.IndexOf("{mic-guid}", StringComparison.Ordinal) < text.LastIndexOf("Device: all", StringComparison.Ordinal));
        Assert.DoesNotContain("mic-guid", ApoConfigWriter.BuildText(new AppSettings { Microphone = mic with { Enabled = false } }, _ => null, @"C:\p\dsp.dll"));
    }

    /// <summary>A small SOFA-like HDF5 file: 36 directions on the horizontal plane, louder in the ear facing the source.</summary>
    private static string WriteTestSofa()
    {
        const int m = 36, n = 128;
        var ir = new double[m * 2 * n];
        var pos = new double[m * 3];
        for (int i = 0; i < m; i++)
        {
            double az = i * 10; // SOFA convention: 90 = left
            pos[i * 3] = az; pos[i * 3 + 1] = 0; pos[i * 3 + 2] = 1.2;
            double s = Math.Sin(az * Math.PI / 180);
            int itd = (int)Math.Round(14 * Math.Abs(s));
            ir[(i * 2) * n + 10 + (s < 0 ? itd : 0)] = 1 + 0.5 * s;     // left ear
            ir[(i * 2 + 1) * n + 10 + (s > 0 ? itd : 0)] = 1 - 0.5 * s; // right ear
        }
        var path = Path.Combine(Path.GetTempPath(), $"lamekeq-test-{Guid.NewGuid():N}.sofa");
        new PureHDF.H5File
        {
            ["Data.IR"] = new PureHDF.H5Dataset(ir, chunks: [8, 2, n], fileDims: [m, 2, n]),
            ["SourcePosition"] = new PureHDF.H5Dataset(pos, fileDims: [m, 3]) { Attributes = new() { ["Type"] = "spherical" } },
            ["Data.SamplingRate"] = new double[] { 44100 },
        }.Write(path);
        return path;
    }

    [Fact]
    public void ReadsSofaAndUsesItForThe3D()
    {
        var path = WriteTestSofa();
        try
        {
            var hrtf = SofaHrtf.Load(path);
            Assert.Equal(36, hrtf.Measurements.Count);
            Assert.Equal(44100, hrtf.SampleRate);
            // SOFA 90° (left) is −90° in Lamek EQ's convention, and the left ear is the louder one there.
            var left = hrtf.Nearest(-90);
            Assert.Equal(-90, left.AzimuthDeg, 6);
            Assert.True(left.Left.Max() > left.Right.Max());
            Assert.Equal(-90, hrtf.Nearest(-87).AzimuthDeg, 6);

            // Resampling keeps the level of a band-limited impulse response.
            var (l48, _) = hrtf.At(hrtf.Measurements[5], 48000);
            Assert.InRange(l48.Length, 138, 141);
            double e0 = hrtf.Measurements[5].Left.Sum(v => v * v), e1 = l48.Sum(v => v * v) * 44100 / 48000;
            Assert.InRange(e1 / e0, 0.9, 1.1);

            // Compact copy: same data (float precision), loads through the same entry point.
            var compactPath = Path.ChangeExtension(path, SofaHrtf.CompactExtension);
            hrtf.NearHorizontal().SaveCompact(compactPath);
            var compact = SofaHrtf.Load(compactPath);
            Assert.Equal(36, compact.Measurements.Count);
            Assert.Equal(hrtf.Measurements[9].Left, compact.Measurements[9].Left, (a, b) => Math.Abs(a - b) < 1e-6);
            Assert.Equal(hrtf.Measurements[9].AzimuthDeg, compact.Measurements[9].AzimuthDeg, 4);
            Assert.NotEqual(SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true }, 44100).Mid,
                SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true, HrtfFile = compactPath }, 44100).Mid);
            File.Delete(compactPath);

            // The virtualiser uses it: different responses from the spherical model, still loudness-matched.
            var model = SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true }, 48000);
            var measured = SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true, HrtfFile = path }, 48000);
            Assert.NotEqual(model.Mid, measured.Mid);
            Assert.InRange(measured.MonoGain(1000), 0.5, 2.0);

            // A missing or broken file falls back to the model instead of failing.
            var gone = SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true, HrtfFile = path + ".missing" }, 48000);
            Assert.Equal(model.Mid, gone.Mid);
            var junk = Path.ChangeExtension(path, ".junk.sofa");
            File.WriteAllText(junk, "not hdf5");
            Assert.Throws<InvalidDataException>(() => SofaHrtf.Load(junk));
            File.Delete(junk);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void HearingDoseFollowsTheWhoGuidance()
    {
        // 80 dB(A) for 40 h is the whole weekly dose; every +3 dB halves the time.
        Assert.Equal(1, HearingDose.Fraction(80, 40 * 3600), 3);
        Assert.Equal(1, HearingDose.Fraction(83, 20 * 3600), 2);
        Assert.Equal(4, HearingDose.AllowedPerWeek(90).TotalHours, 1);
        // Quiet passages and silence: at most a whole week, never an overflow (it crashed the card's text below ~12 dB(A)).
        Assert.Equal(HearingDose.HoursInWeek, HearingDose.AllowedPerWeek(40).TotalHours);
        Assert.Equal(HearingDose.HoursInWeek, HearingDose.AllowedPerWeek(0).TotalHours);
        Assert.Equal(HearingDose.HoursInWeek, HearingDose.AllowedPerWeek(double.NegativeInfinity).TotalHours);
        Assert.Equal(0, HearingDose.AllowedPerWeek(200).TotalHours, 3);
        // A-weighting: the standard's table values.
        Assert.Equal(0, HearingDose.AWeightingDb(1000), 1);
        Assert.Equal(-19.1, HearingDose.AWeightingDb(100), 1);
        Assert.Equal(-2.5, HearingDose.AWeightingDb(10000), 1);
        // A 1 kHz tone at −20 dBFS, 100 dB SPL headphones, Windows at −10 dB → 70 dB(A).
        var bands = new[] { (900.0, 1100.0), (5000.0, 6000.0) };
        Assert.Equal(-20, HearingDose.WeightedLevel(bands, [-20, -200]), 1);
        Assert.Equal(70, HearingDose.EstimateDbA(-20, -10, 100), 6);

        var today = new DateOnly(2026, 12, 14);
        var history = new HearingHistory
        {
            Days = { ["2026-12-14"] = new(0.25, 3600), ["2026-12-09"] = new(0.5, 7200), ["2026-12-01"] = new(0.9, 9000) },
        };
        Assert.Equal(0.75, history.WeekFraction(today), 6); // the 1st is more than a week ago
    }
}

public class HesuviTests
{
    /// <summary>
    /// A synthetic HeSuVi file: every speaker an impulse at the near ear and a later, weaker one at the far ear
    /// (front 10/24 samples, 1.0/0.3; sides and backs weaker), centre 0.5 at both ears, in HeSuVi's channel order.
    /// </summary>
    private static string Write(int channels, int bits, bool asFloat, int rate = 48000)
    {
        int n = 256;
        var ch = new double[14][];
        for (int c = 0; c < 14; c++) ch[c] = new double[n];
        void Pair(int near, int far, double g) { ch[near][10] = g; ch[far][24] = 0.3 * g; }
        Pair(0, 1, 1.0);   // FL-L, FL-R
        Pair(7, 8, 1.0);   // FR-R, FR-L
        Pair(2, 3, 0.6);   // SL
        Pair(9, 10, 0.6);  // SR
        Pair(4, 5, 0.4);   // BL
        Pair(11, 12, 0.4); // BR
        ch[6][12] = 0.5; ch[13][12] = 0.5; // FC-L, FC-R
        var path = Path.Combine(Path.GetTempPath(), $"oa-hesuvi-{channels}-{bits}-{asFloat}-{Guid.NewGuid():N}.wav");
        using var w = new BinaryWriter(File.Create(path));
        int bytes = bits / 8, dataBytes = n * channels * bytes;
        w.Write("RIFF"u8); w.Write(36 + dataBytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)(asFloat ? 3 : 1)); w.Write((short)channels);
        w.Write(rate); w.Write(rate * channels * bytes); w.Write((short)(channels * bytes)); w.Write((short)bits);
        w.Write("data"u8); w.Write(dataBytes);
        for (int i = 0; i < n; i++)
            for (int c = 0; c < channels; c++)
            {
                double v = ch[c][i];
                if (asFloat) w.Write((float)v);
                else if (bits == 16) w.Write((short)Math.Round(v * 32767));
                else if (bits == 24) { int s = (int)Math.Round(v * 8388607); w.Write((byte)s); w.Write((byte)(s >> 8)); w.Write((byte)(s >> 16)); }
                else w.Write((int)Math.Round(v * 2147483647.0));
            }
        return path;
    }

    [Theory]
    [InlineData(14, 32, true)]
    [InlineData(14, 24, false)]
    [InlineData(14, 16, false)]
    [InlineData(7, 32, true)]
    public void ReadsTheFormatAndMirrorsSevenChannelFiles(int channels, int bits, bool asFloat)
    {
        var path = Write(channels, bits, asFloat);
        try
        {
            var h = HesuviHrir.Load(path);
            Assert.Equal(channels, h.ChannelCount);
            var (ipsi, contra) = h.Pair(HesuviSpeaker.Front, 48000);
            Assert.Equal(1.0, ipsi[10], 3);
            Assert.Equal(0.3, contra[24], 3);
            var (c1, c2) = h.Pair(HesuviSpeaker.Centre, 48000);
            Assert.Equal(1.0, c1[12], 3); // ×2: HeSuVi splits the centre in two
            Assert.Equal(c1, c2);
            Assert.Equal(0.4, h.Pair(HesuviSpeaker.Back, 48000).Ipsi[10], 3);
            // Another sample rate: same response, resampled (peak keeps its level, later in samples).
            var (r, _) = h.Pair(HesuviSpeaker.Front, 96000);
            Assert.InRange(Array.IndexOf(r, r.Max()), 19, 21);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void UsesTheFileForThe3D()
    {
        var path = Write(14, 32, true);
        try
        {
            var s = new SurroundSettings { Enabled = true, HrtfFile = path, Room = 0.7, Width = 0.2, Upmix51 = false };
            var set = SpatialIrGenerator.Generate(s, 48000);
            // Left only → left ear = Mid + Side, right ear = Mid − Side: louder and earlier on the left.
            var left = set.Mid.Zip(set.Side, (m, x) => m + x).ToArray();
            var right = set.Mid.Zip(set.Side, (m, x) => m - x).ToArray();
            double E(float[] x) => x.Sum(v => (double)v * v);
            Assert.True(E(left) > 3 * E(right));
            // Width and room do not apply to a HeSuVi file (it brings its own).
            var other = SpatialIrGenerator.Generate(s with { Room = 0, Width = 1 }, 48000);
            Assert.Equal(set.Mid, other.Mid);
            // Still loudness-matched, also with the derived centre and 7.1 surrounds.
            var full = SpatialIrGenerator.Generate(s with { Upmix51 = true, Upmix71 = true }, 44100);
            var band = ResponseCalculator.LogFrequencies(96).Where(f => f is >= 200 and <= 4000).ToArray();
            Assert.InRange(10 * Math.Log10(band.Average(f => Math.Pow(full.MonoGain(f), 2))), -1.5, 1.5);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FindsAnInstalledHesuvi()
    {
        var config = Path.Combine(Path.GetTempPath(), $"oa-apo-{Guid.NewGuid():N}");
        try
        {
            Assert.Empty(HesuviHrir.FindInstalled(config)); // no HeSuVi
            var hrir = Path.Combine(config, "HeSuVi", "hrir");
            Directory.CreateDirectory(Path.Combine(hrir, "44"));
            Directory.CreateDirectory(Path.Combine(hrir, "extra"));
            foreach (var p in new[] { "dh.wav", "cmss_ent.wav", Path.Combine("44", "dh.wav"), Path.Combine("extra", "room.wav") })
                File.WriteAllText(Path.Combine(hrir, p), "");
            var found = HesuviHrir.FindInstalled(config).Select(f => f.Name).ToList();
            // The 44.1 kHz copy of dh.wav is skipped; a file only in a sub-folder keeps its folder.
            Assert.Equal(["cmss_ent", "dh", "extra/room"], found);
        }
        finally { Directory.Delete(config, true); }
    }

    [Fact]
    public void RejectsOtherFiles()
    {
        var stereo = Path.Combine(Path.GetTempPath(), $"oa-stereo-{Guid.NewGuid():N}.wav");
        try
        {
            WavWriter.Write(stereo, [0.5f, 0.25f], 48000);
            Assert.Throws<InvalidDataException>(() => HesuviHrir.Load(stereo));
            File.WriteAllText(stereo, "not a wav");
            Assert.Throws<InvalidDataException>(() => HesuviHrir.Load(stereo));
            // A missing or broken file falls back to the model instead of failing the 3D.
            var model = SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true }, 48000);
            var broken = SpatialIrGenerator.Generate(new SurroundSettings { Enabled = true, HrtfFile = stereo }, 48000);
            Assert.Equal(model.Mid, broken.Mid);
        }
        finally { File.Delete(stereo); }
    }
}

public class SurroundBridgeTests
{
    private static readonly SurroundSettings Settings = new() { Enabled = true, Room = 0.4, Upmix51 = true, Upmix71 = true };

    /// <summary>Runs whole blocks of interleaved input through the processor and returns the stereo output.</summary>
    private static float[] Run(SurroundBridgeProcessor p, float[] interleaved, int channels, uint mask = 0)
    {
        int frames = interleaved.Length / channels, B = p.BlockSize;
        var output = new float[frames / B * B * 2];
        for (int b = 0; b + B <= frames; b += B)
            p.Process(interleaved.AsSpan(b * channels, B * channels), channels, mask, output.AsSpan(b * 2, B * 2));
        return output;
    }

    private static double[] Convolve(float[] x, float[] h, int n) =>
        Fft.Convolve(x.Select(v => (double)v).ToArray(), h.Select(v => (double)v).ToArray(), n);

    [Fact]
    public void StereoSoundsExactlyLikeTheUsual3D()
    {
        var irs = SpatialIrGenerator.GenerateDiscrete(Settings, 48000);
        var p = new SurroundBridgeProcessor(irs, 256);
        var rng = new Random(3);
        int n = 256 * 40;
        var l = Enumerable.Range(0, n).Select(_ => (float)(rng.NextDouble() - 0.5)).ToArray();
        var r = Enumerable.Range(0, n).Select(_ => (float)(rng.NextDouble() - 0.5)).ToArray();
        var output = Run(p, l.Zip(r, (a, b) => new[] { a, b }).SelectMany(x => x).ToArray(), 2);
        // Expected: Equalizer APO's way, ears = Mid⊛(L+R) ± Side⊛(L−R).
        var m = Convolve(l.Zip(r, (a, b) => a + b).ToArray(), irs.Stereo.Mid, n);
        var s = Convolve(l.Zip(r, (a, b) => a - b).ToArray(), irs.Stereo.Side, n);
        double err = 0, sig = 0;
        for (int i = 0; i < n; i++)
        {
            err += Math.Pow(output[2 * i] - (m[i] + s[i]), 2) + Math.Pow(output[2 * i + 1] - (m[i] - s[i]), 2);
            sig += Math.Pow(m[i] + s[i], 2);
        }
        Assert.True(err / sig < 1e-8, $"relative error {err / sig:E2}");
        Assert.False(p.MultichannelActive);
    }

    [Fact]
    public void EveryChannelPlaysFromItsSide()
    {
        var irs = SpatialIrGenerator.GenerateDiscrete(Settings with { Room = 0 }, 48000);
        int B = 256, frames = B * 64;
        // A burst of noise on one channel of a 7.1 stream (FL FR FC LFE BL BR SL SR), ears' energy after it.
        (double Left, double Right) Ears(int channel)
        {
            var p = new SurroundBridgeProcessor(irs, B);
            var rng = new Random(channel);
            var x = new float[frames * 8];
            for (int f = B * 8; f < B * 40; f++) x[f * 8 + channel] = (float)(rng.NextDouble() - 0.5);
            var y = Run(p, x, 8);
            double le = 0, re = 0;
            for (int f = B * 10; f < B * 40; f++) { le += y[2 * f] * y[2 * f]; re += y[2 * f + 1] * y[2 * f + 1]; }
            return (le, re);
        }
        foreach (var (left, right) in new[] { (0, 1), (6, 7), (4, 5) }) // front, side, back pairs
        {
            var l = Ears(left);
            var r = Ears(right);
            Assert.True(l.Left > 2 * l.Right, $"channel {left} should be on the left");
            Assert.True(r.Right > 2 * r.Left, $"channel {right} should be on the right");
            Assert.Equal(l.Left, r.Right, l.Left * 0.05); // mirror images
        }
        var c = Ears(2);
        Assert.Equal(c.Left, c.Right, c.Left * 0.01); // the centre is in the middle
    }

    [Fact]
    public void SwitchesToTheRealChannelsAndBack()
    {
        var p = new SurroundBridgeProcessor(SpatialIrGenerator.GenerateDiscrete(Settings with { Room = 0 }, 48000), 512);
        var silent8 = new float[512 * 8];
        var withRear = new float[512 * 8];
        for (int f = 0; f < 512; f++) withRear[f * 8 + 4] = (float)Math.Sin(f * 0.1);
        var output = new float[1024];
        p.Process(silent8, 8, 0, output);
        Assert.False(p.MultichannelActive);
        p.Process(withRear, 8, 0, output);
        Assert.True(p.MultichannelActive); // at once
        int blocks = 0;
        while (p.MultichannelActive && blocks < 1000) { p.Process(silent8, 8, 0, output); blocks++; }
        double seconds = blocks * 512 / 48000.0;
        Assert.InRange(seconds, 1.9, 2.5); // about two seconds of silence on the extra channels, then back to stereo
    }

    [Fact]
    public void TheFrontPairIsTheStereo3DWithoutDerivedSpeakersAndLfeIsBassOnly()
    {
        var irs = SpatialIrGenerator.GenerateDiscrete(Settings, 48000);
        var plain = SpatialIrGenerator.Generate(Settings with { Upmix51 = false }, 48000);
        Assert.Equal(plain.Mid, irs.FrontMid);
        Assert.Equal(plain.Side, irs.FrontSide);

        // LFE: 50 Hz passes (−6 dB), 1 kHz is gone.
        double Lfe(double hz)
        {
            var p = new SurroundBridgeProcessor(irs, 512);
            int frames = 512 * 60;
            var x = new float[frames * 8];
            for (int f = 0; f < frames; f++) x[f * 8 + 3] = (float)(0.5 * Math.Sin(2 * Math.PI * hz * f / 48000));
            x[2] = 1e-3f; // something on the extra channels from the start: discrete branch
            var y = Run(p, x, 8);
            double sum = 0;
            for (int f = frames / 2; f < frames; f++) sum += y[2 * f] * y[2 * f];
            return 20 * Math.Log10(Math.Sqrt(2 * sum / (frames / 2)) / 0.5);
        }
        Assert.InRange(Lfe(50), -7.5, -4.5);
        Assert.True(Lfe(1000) < -50);
    }
}

public class DeviceOrderingTests
{
    [Fact]
    public void HiddenAndUnpluggedOutputsKeepTheirPlace()
    {
        // Saved: A B(hidden) C D(unplugged) E. On screen A C E; the user drags E to the top.
        var merged = DeviceOrdering.Merge(["A", "B", "C", "D", "E"], ["E", "A", "C"]);
        Assert.Equal(["E", "B", "A", "D", "C"], merged);
    }

    [Fact]
    public void NewOutputsAreAddedAndCaseDoesNotMatter()
    {
        var merged = DeviceOrdering.Merge(["a", "B"], ["N", "A", "b"]);
        Assert.Equal(["N", "A", "b"], merged);
        Assert.Equal(["X", "Y"], DeviceOrdering.Merge([], ["X", "Y"]));
    }
}

public class ProfileFileTests
{
    [Fact]
    public void RoundTripsAsANewProfileAndDropsAMissingHead()
    {
        var path = Path.Combine(Path.GetTempPath(), $"oa-{Guid.NewGuid():N}{ProfileFile.Extension}");
        try
        {
            var original = new Profile
            {
                Name = "Test",
                CustomFilters = [new EqFilter(FilterType.Peak, 1700, 7.2, 1.6), new EqFilter(FilterType.LowShelf, 111, 2, 1)],
                Surround = new SurroundSettings { Enabled = true, Width = 1, Room = 0.3, RoomType = RoomPreset.Studio, HrtfFile = @"C:\nowhere\head.sofa", HrtfName = "Gone" },
                Mode = SoundMode.Custom,
            };
            ProfileFile.Save(original, path);
            var back = ProfileFile.Load(path);
            Assert.NotEqual(original.Id, back.Id);
            Assert.Equal("Test", back.Name);
            Assert.Equal(original.CustomFilters, back.CustomFilters);
            Assert.Equal(original.Surround with { HrtfFile = null, HrtfName = null }, back.Surround);

            File.WriteAllText(path, "{\"something\": 1}");
            Assert.Throws<InvalidDataException>(() => ProfileFile.Load(path));
        }
        finally { File.Delete(path); }
    }
}

public class RenameMigrationTests
{
    [Fact]
    public void TheOldDataFolderMovesAndItsPathsFollow()
    {
        var root = Directory.CreateTempSubdirectory("lamekeq-rename-").FullName;
        try
        {
            var legacy = Path.Combine(root, "OpenAural");
            var current = Path.Combine(root, "LamekEQ");
            Directory.CreateDirectory(Path.Combine(legacy, "hrir"));
            File.WriteAllText(Path.Combine(legacy, "hrir", "atmos.wav"), "x");
            var head = Path.Combine(legacy.ToUpperInvariant(), "hrir", "atmos.wav"); // case may differ in the file
            File.WriteAllText(Path.Combine(legacy, "settings.json"),
                "{ \"hrtfFile\": " + System.Text.Json.JsonSerializer.Serialize(head) + " }");

            Assert.True(SettingsStore.MigrateLegacyDirectory(legacy, current));
            Assert.False(Directory.Exists(legacy));
            Assert.True(File.Exists(Path.Combine(current, "hrir", "atmos.wav")));
            var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(current, "settings.json")));
            Assert.Equal(Path.Combine(current, "hrir", "atmos.wav"), json.RootElement.GetProperty("hrtfFile").GetString());

            // Second start: nothing to do, and existing new data is never overwritten.
            Directory.CreateDirectory(legacy);
            File.WriteAllText(Path.Combine(legacy, "settings.json"), "{}");
            Assert.False(SettingsStore.MigrateLegacyDirectory(legacy, current));
            Assert.Contains("hrtfFile", File.ReadAllText(Path.Combine(current, "settings.json")));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public void ConnectingReplacesTheOldIncludeAndKeepsTheUsersLines()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq-apo-").FullName;
        try
        {
            var legacyFolder = Path.Combine(dir, "OpenAural");
            Directory.CreateDirectory(legacyFolder);
            File.WriteAllText(Path.Combine(legacyFolder, "openaural.txt"), "# old");
            File.WriteAllText(Path.Combine(dir, "config.txt"),
                "Preamp: -2 dB\r\n# OpenAural: perfiles por dispositivo (lo gestiona la app OpenAural)\r\n" +
                $"Include: {legacyFolder}\\openaural.txt\r\nFilter: ON PK Fc 1000 Hz Gain 1 dB Q 1\r\n");
            var writer = new ApoConfigWriter(dir);
            Assert.True(writer.HasLegacyInclude());
            Assert.False(writer.IsIncluded());

            writer.EnsureIncluded();
            var text = File.ReadAllText(Path.Combine(dir, "config.txt"));
            Assert.False(writer.HasLegacyInclude());
            Assert.True(writer.IsIncluded());
            Assert.DoesNotContain("OpenAural", text);
            Assert.Contains("Preamp: -2 dB\r\nFilter: ON PK Fc 1000 Hz Gain 1 dB Q 1\r\n", text);
            Assert.False(Directory.Exists(legacyFolder));
            writer.EnsureIncluded();
            Assert.Equal(text, File.ReadAllText(Path.Combine(dir, "config.txt"))); // idempotent
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void ProfilesSavedUnderTheOldNameStillImport()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lamekeq-{Guid.NewGuid():N}{ProfileFile.LegacyExtension}");
        try
        {
            File.WriteAllText(path, "{\"format\":\"openaural-profile\",\"version\":1,\"profile\":{\"name\":\"Old profile\"}}");
            Assert.Equal("Old profile", ProfileFile.Load(path).Name);
        }
        finally { File.Delete(path); }
    }
}

public class UninstallTests
{
    [Fact]
    public void RemovingLeavesOnlyTheUsersOwnLines()
    {
        var dir = Directory.CreateTempSubdirectory("lamekeq-uninstall-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "config.txt"), "Preamp: -2 dB\r\n");
            var writer = new ApoConfigWriter(dir);
            writer.EnsureIncluded();
            Assert.True(writer.IsIncluded());
            File.AppendAllText(Path.Combine(dir, "config.txt"), "Filter: ON PK Fc 1000 Hz Gain 1 dB Q 1\r\n");

            Assert.True(writer.Remove());
            Assert.False(writer.IsIncluded());
            Assert.False(Directory.Exists(writer.OurDirectory));
            Assert.Equal("Preamp: -2 dB\r\nFilter: ON PK Fc 1000 Hz Gain 1 dB Q 1\r\n", File.ReadAllText(Path.Combine(dir, "config.txt")));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
