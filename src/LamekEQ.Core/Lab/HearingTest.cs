namespace LamekEQ.Core.Lab;

/// <summary>One presentation: a tone in one ear, or a silent one that checks the listener is not guessing.</summary>
public sealed record HearingTrial(bool RightEar, double Hz, double LevelDb, bool IsCatch);

/// <summary>
/// Finds the quietest tone each ear hears, with the modified Hughson–Westlake procedure used in audiometry: 10 dB down
/// after every tone heard, 5 dB up after every one missed; the threshold is the lowest level heard twice on the way up.
/// Some presentations are silent. Pure logic: the window plays each trial and passes the answer back.
/// </summary>
public sealed class HearingTest
{
    /// <summary>1 kHz first (the easiest to recognise), up to 8 kHz, then 500 Hz. Lower tones need a silent room.</summary>
    public static readonly double[] Frequencies = [1000, 2000, 3000, 4000, 6000, 8000, 500];
    /// <summary>Loudest and quietest tone ever played, dBFS. The ceiling keeps the tones moderate at any volume.</summary>
    public const double MaxDb = -20, MinDb = -110;
    private const double FirstLevelDb = -50;
    private const int MaxTrialsPerTone = 24;

    private readonly Random _random;
    private readonly List<HearingPoint>[] _points = [[], []];
    private int _track, _trials, _silentAsked, _silentHeard, _sinceSilent;
    private double _level = FirstLevelDb;
    private bool _ascending, _everHeard;
    private int _missedAtMax, _heardAtMin;
    private readonly Dictionary<double, int> _heardAscending = [];

    public HearingTest(int? seed = null)
    {
        _random = seed is { } s ? new Random(s) : new Random();
        Next();
    }

    public HearingTrial? Current { get; private set; }
    public bool Finished => Current is null;
    public int TonesDone => Math.Min(_track, TonesTotal);
    public static int TonesTotal => Frequencies.Length * 2;
    /// <summary>0..1, moving a little inside each tone too.</summary>
    public double Progress => Finished ? 1 : (TonesDone + Math.Min(0.9, _trials / 10.0)) / TonesTotal;
    public int SilentAsked => _silentAsked;
    public int SilentHeard => _silentHeard;
    /// <summary>Some tone reached the loudest or quietest level: the volume was not right for this test.</summary>
    public bool HitCeiling { get; private set; }
    public bool HitFloor { get; private set; }

    /// <summary>Too many answers to silence: the thresholds would be guesses.</summary>
    public bool Unreliable => _silentAsked >= 4 && _silentHeard > _silentAsked * 0.34;

    public IReadOnlyList<HearingPoint> Left => [.. _points[0].OrderBy(p => p.Hz)];
    public IReadOnlyList<HearingPoint> Right => [.. _points[1].OrderBy(p => p.Hz)];

    public void Answer(bool heard)
    {
        if (Current is not { } trial) return;
        if (trial.IsCatch)
        {
            _silentAsked++;
            if (heard) _silentHeard++;
            _sinceSilent = 0;
            Next();
            return;
        }
        _sinceSilent++;
        _trials++;
        if (heard)
        {
            _everHeard = true;
            _missedAtMax = 0;
            if (_ascending)
            {
                _heardAscending[_level] = _heardAscending.GetValueOrDefault(_level) + 1;
                if (_heardAscending[_level] >= 2) { Done(_level); return; }
            }
            if (_level <= MinDb && ++_heardAtMin >= 2) { HitFloor = true; Done(MinDb); return; }
            _level = Math.Max(MinDb, _level - 10);
            _ascending = false;
        }
        else
        {
            if (_level >= MaxDb && ++_missedAtMax >= 2) { HitCeiling = true; Done(MaxDb); return; }
            // Not heard at all yet: bigger steps up, to find the range quickly.
            _level = Math.Min(MaxDb, _level + (_everHeard ? 5 : 10));
            _ascending = true;
        }
        // An erratic listener: settle for the lowest level heard on the way up, or the present one.
        if (_trials >= MaxTrialsPerTone) { Done(_heardAscending.Count > 0 ? _heardAscending.Keys.Min() : _level); return; }
        Next();
    }

    private void Done(double threshold)
    {
        int ear = _track / Frequencies.Length;
        _points[ear].Add(new HearingPoint(Frequencies[_track % Frequencies.Length], threshold));
        _track++;
        _trials = 0;
        _ascending = _everHeard = false;
        _missedAtMax = _heardAtMin = 0;
        _heardAscending.Clear();
        // The next tone starts a little above this threshold: clearly audible, and few steps away.
        _level = Math.Clamp(Math.Round((threshold + 20) / 5) * 5, MinDb, -30);
        Next();
    }

    private void Next()
    {
        if (_track >= TonesTotal) { Current = null; return; }
        bool silent = _sinceSilent >= 3 && _random.NextDouble() < 0.22;
        Current = new HearingTrial(_track >= Frequencies.Length, Frequencies[_track % Frequencies.Length], _level, silent);
    }
}
