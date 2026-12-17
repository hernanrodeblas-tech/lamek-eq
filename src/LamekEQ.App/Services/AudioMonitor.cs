using System.Numerics;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using LamekEQ.Core.Dsp;

namespace LamekEQ.App.Services;

/// <summary>
/// Listens to what the default output is playing (WASAPI loopback: a copy of the mix, nothing is added to the sound)
/// for the spectrum analyser and the hearing-protection meter. Capture only runs while someone needs it
/// (<see cref="Acquire"/> / <see cref="Release"/>) and follows changes of the default output.
/// </summary>
public sealed class AudioMonitor : IDisposable
{
    private const int FftSize = 4096;

    private readonly object _lock = new();
    private readonly float[] _ring = new float[FftSize];
    private int _ringPos;
    private WasapiLoopbackCapture? _capture;
    private string? _deviceId;
    private int _users;
    private double _sumSquares;
    private long _sumCount;
    private int _sampleRate = 48000;
    private DateTime _lastAudio = DateTime.MinValue;
    private DateTime _lastPacket = DateTime.MinValue;
    private readonly Timer _watchdog;

    public AudioMonitor()
    {
        _watchdog = new Timer(_ => Watch(), null, 2000, 2000);
    }

    /// <summary>
    /// Windows ends a loopback capture on its own when the output is reconfigured (format change, a virtual device
    /// restarting its stream, exclusive mode…). Without this the analyser froze until the next device change, so it
    /// seemed to come and go. Every 2 s: start again if the capture died, the default output changed, or no packet
    /// arrived for 10 s (during real silence Windows sends none, so that last restart is cheap and rare).
    /// </summary>
    private void Watch()
    {
        lock (_lock)
        {
            if (_users == 0) return;
        }
        // Ask Windows outside the lock: the UI thread (Spectrum) and the capture thread (OnData) must never wait on it.
        string? defaultId = Source;
        if (defaultId is null)
            try
            {
                using var enumerator = new MMDeviceEnumerator();
                if (enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
                    defaultId = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or NullReferenceException) { }
        lock (_lock)
        {
            if (_users == 0) return;
            bool stale = _capture is null || (DateTime.UtcNow - _lastPacket).TotalSeconds > 10
                         || (defaultId is not null && defaultId != _deviceId);
            if (!stale) return;
            Stop();
            Start();
        }
    }

    private string? _source;

    /// <summary>
    /// Output to listen to instead of the default one, or null. Real 7.1 sets it to the headphones: the default output
    /// is then VB-CABLE, whose 8 channels are not what reaches the ears (the bridge renders them in 3D on the headphones).
    /// </summary>
    public string? Source
    {
        get { lock (_lock) return _source; }
        set
        {
            lock (_lock)
            {
                if (_source == value) return;
                _source = value;
                if (_users == 0) return;
                Stop();
                Start();
            }
        }
    }

    /// <summary>Starts capturing (reference counted).</summary>
    public void Acquire()
    {
        lock (_lock)
        {
            if (_users++ == 0) Start();
        }
    }

    public void Release()
    {
        lock (_lock)
        {
            if (_users > 0 && --_users == 0) Stop();
        }
    }

    /// <summary>The default output changed: capture from the new one.</summary>
    public void Restart()
    {
        lock (_lock)
        {
            if (_users == 0) return;
            Stop();
            Start();
        }
    }

    public int SampleRate { get { lock (_lock) return _sampleRate; } }

    /// <summary>True while sound came in during the last second (loopback sends nothing during silence).</summary>
    public bool IsPlaying { get { lock (_lock) return (DateTime.UtcNow - _lastAudio).TotalSeconds < 1; } }

    /// <summary>Mean square of the samples since the last call (full-scale sine = 0.5), or null if none arrived.</summary>
    public double? TakeMeanSquare()
    {
        lock (_lock)
        {
            if (_sumCount == 0) return null;
            double ms = _sumSquares / _sumCount;
            _sumSquares = 0;
            _sumCount = 0;
            return ms;
        }
    }

    /// <summary>Level in dBFS (a full-scale sine reads 0) of each band, or null when nothing is playing.</summary>
    public double[]? Spectrum(IReadOnlyList<(double Lo, double Hi)> bands)
    {
        var x = new Complex[FftSize];
        int fs;
        lock (_lock)
        {
            if ((DateTime.UtcNow - _lastAudio).TotalSeconds > 0.5) return null;
            fs = _sampleRate;
            for (int i = 0; i < FftSize; i++)
            {
                double w = 0.5 * (1 - Math.Cos(2 * Math.PI * i / (FftSize - 1))); // Hann
                x[i] = _ring[(_ringPos + i) % FftSize] * w;
            }
        }
        Fft.Transform(x);
        // Hann coherent gain 0.5: a full-scale sine gives |X| = N/4 at its bin.
        double norm = 4.0 / FftSize;
        var result = new double[bands.Count];
        double binHz = (double)fs / FftSize;
        for (int b = 0; b < bands.Count; b++)
        {
            int k0 = Math.Max(1, (int)Math.Floor(bands[b].Lo / binHz)), k1 = Math.Min(FftSize / 2, (int)Math.Ceiling(bands[b].Hi / binHz));
            double power = 0;
            for (int k = k0; k <= Math.Max(k0, k1); k++) power += x[k].Magnitude * x[k].Magnitude;
            // Peak bin dominates for tones; summed power keeps wide bands of noise honest.
            result[b] = 10 * Math.Log10(Math.Max(power * norm * norm, 1e-12));
        }
        return result;
    }

    private void Start()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            MMDevice device;
            if (_source is { } source) device = enumerator.GetDevice(source);
            else if (!enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)) return;
            else device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            _deviceId = device.ID;
            var capture = new WasapiLoopbackCapture(device);
            _sampleRate = capture.WaveFormat.SampleRate;
            capture.DataAvailable += OnData;
            capture.RecordingStopped += OnStopped;
            capture.StartRecording();
            _capture = capture;
            _lastPacket = DateTime.UtcNow; // grace period before the watchdog calls it stale
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException or NullReferenceException)
        {
            _capture = null;
        }
    }

    private void Stop()
    {
        var c = _capture;
        _capture = null;
        _deviceId = null;
        if (c is null) return;
        c.DataAvailable -= OnData;
        c.RecordingStopped -= OnStopped;
        // Never under _lock: Dispose joins the capture thread, which may be waiting for _lock inside OnData.
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try { c.StopRecording(); c.Dispose(); } catch (Exception) { }
        });
    }

    /// <summary>Windows ended the capture (not us: <see cref="Stop"/> unsubscribes first). The watchdog restarts it.</summary>
    private void OnStopped(object? sender, StoppedEventArgs e)
    {
        lock (_lock)
        {
            if (ReferenceEquals(sender, _capture)) Stop();
        }
    }

    public string? DeviceId { get { lock (_lock) return _deviceId; } }

    private void OnData(object? sender, WaveInEventArgs e)
    {
        if (sender is not WasapiLoopbackCapture c || e.BytesRecorded == 0) return;
        var fmt = c.WaveFormat;
        int channels = fmt.Channels;
        bool isFloat = fmt.Encoding == WaveFormatEncoding.IeeeFloat
                       || (fmt.Encoding == WaveFormatEncoding.Extensible && fmt.BitsPerSample == 32); // shared-mode mix format: float
        int bytes = fmt.BitsPerSample / 8;
        if (bytes == 0 || channels == 0) return;
        int frames = e.BytesRecorded / (bytes * channels);
        lock (_lock)
        {
            if (!ReferenceEquals(c, _capture)) return; // late packet from a capture being replaced
            _lastPacket = DateTime.UtcNow;
            bool any = false;
            for (int f = 0; f < frames; f++)
            {
                // Two channels, as heard: more than two (5.1, 7.1) are folded into left and right like a downmix
                // (centre and surrounds at -3 dB, LFE left out), so stereo on a 7.1 output is not read 12 dB low.
                double left = 0, right = 0;
                for (int ch = 0; ch < channels; ch++)
                {
                    int at = (f * channels + ch) * bytes;
                    double v = isFloat && bytes == 4 ? BitConverter.ToSingle(e.Buffer, at)
                        : bytes == 2 ? BitConverter.ToInt16(e.Buffer, at) / 32768.0
                        : bytes == 4 ? BitConverter.ToInt32(e.Buffer, at) / 2147483648.0
                        : 0;
                    if (channels == 1) { left = right = v; break; }
                    switch (ch)
                    {
                        case 0: left += v; break;
                        case 1: right += v; break;
                        case 2: left += v * 0.7071; right += v * 0.7071; break;
                        case 3: break; // LFE
                        default: if (ch % 2 == 0) left += v * 0.7071; else right += v * 0.7071; break;
                    }
                }
                double mono = (left + right) / 2;
                _ring[_ringPos] = (float)mono;
                _ringPos = (_ringPos + 1) % FftSize;
                _sumSquares += (left * left + right * right) / 2;
                _sumCount++;
                if (!any && mono != 0) any = true;
            }
            if (any) _lastAudio = DateTime.UtcNow;
        }
    }

    public void Dispose()
    {
        _watchdog.Dispose();
        lock (_lock)
        {
            _users = 0;
            Stop();
        }
    }
}
