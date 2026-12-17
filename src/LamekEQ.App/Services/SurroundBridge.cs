using System.Reflection;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using LamekEQ.Core.Dsp;

namespace LamekEQ.App.Services;

/// <summary>
/// "Real 7.1": captures what Windows plays into the virtual cable (VB-CABLE's CABLE Input, set up as 7.1 and made the
/// Windows output), places every channel in 3D (<see cref="SurroundBridgeProcessor"/>) and plays the result on the
/// headphones. Equalizer APO on the headphones still applies their EQ, bass, vibration… afterwards.
/// <para>
/// The two devices run on their own clocks, so the headphone side resamples with a ratio that follows how full the
/// buffer between them is (a few hundred ppm at most): no drift, no periodic clicks. VB-CABLE ignores the Windows
/// volume of its own endpoint, so that volume (and mute) is applied here: the volume keys keep working.
/// </para>
/// </summary>
public sealed class SurroundBridge : IDisposable
{
    public const int BlockSize = 256;

    private readonly object _lock = new();
    private LowLatencyLoopback? _capture;
    private WasapiOut? _out;
    private MMDevice? _cable, _target;
    private SurroundBridgeProcessor? _processor;
    private int _channels;
    private uint _mask;
    private int _inRate;

    // Input block being filled (interleaved, cable channels) and the processed stereo ring buffer.
    private float[] _block = [];
    private int _blockFill;
    private readonly float[] _stereoBlock = new float[BlockSize * 2];
    private float[] _ring = new float[2];
    private long _written;      // stereo frames ever written into the ring
    private double _readPos;    // fractional frame position read so far
    private bool _priming = true;

    // The cable's Windows volume is not applied to the audio: it is copied to the headphones (see StartVolumeMirror).

    public string? CableName { get; private set; }
    public int CableChannels => _channels;
    public bool IsRunning { get; private set; }
    /// <summary>The source sends real surround (its extra channels carry sound).</summary>
    public bool Multichannel => _processor?.MultichannelActive ?? false;
    /// <summary>Rough end-to-end delay: block, buffer and the headphone output's own buffer.</summary>
    public double LatencyMs { get; private set; }
    /// <summary>Times the headphone side ran out of audio (each is a short gap).</summary>
    public int Underruns { get; private set; }
    /// <summary>Frames that arrived from the cable, for diagnostics.</summary>
    public long FramesIn => _written;

    /// <summary>The bridge stopped by itself (a device went away, a format changed…), with Windows' message.</summary>
    public event Action<string>? Failed;

    /// <summary>VB-CABLE's playback side ("CABLE Input"), or null when VB-CABLE is not installed.</summary>
    public static MMDevice? FindCable()
    {
        using var e = new MMDeviceEnumerator();
        foreach (var d in e.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            var name = d.FriendlyName;
            if (name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase) && name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase))
                return d;
        }
        return null;
    }

    /// <summary>Channels Windows mixes for the cable (8 once its speaker setup is 7.1).</summary>
    public static int MixChannels(MMDevice device)
    {
        try { return device.AudioClient.MixFormat.Channels; }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException) { return 0; }
    }

    /// <summary>Starts capturing the cable and playing on <paramref name="targetId"/>. Throws when a device cannot be opened.</summary>
    public void Start(string targetId, SurroundSettings surround)
    {
        Stop();
        lock (_lock)
        {
            _cable = FindCable() ?? throw new InvalidOperationException("VB-CABLE not found");
            using (var e = new MMDeviceEnumerator()) _target = e.GetDevice(targetId);
            CableName = _cable.FriendlyName;

            _capture = new LowLatencyLoopback(_cable);
            var format = _capture.WaveFormat;
            _channels = format.Channels;
            _mask = ChannelMask(format);
            _inRate = format.SampleRate;
            _block = new float[BlockSize * _channels];
            _blockFill = 0;
            _processor = new SurroundBridgeProcessor(SpatialIrGenerator.GenerateDiscrete(surround, _inRate), BlockSize);

            _ring = new float[2 * _inRate]; // one second of stereo
            _written = 0;
            _readPos = 0;
            _priming = true;

            StartVolumeMirror();
            _cable.AudioEndpointVolume.OnVolumeNotification += OnCableVolume;

            var mix = _target.AudioClient.MixFormat;
            var provider = new RingReader(this, WaveFormat.CreateIeeeFloatWaveFormat(mix.SampleRate, mix.Channels));
            _out = new WasapiOut(_target, AudioClientShareMode.Shared, true, 30);
            _out.Init(provider);
            _out.PlaybackStopped += OnPlaybackStopped;
            _capture.DataAvailable += OnData;
            _capture.RecordingStopped += OnRecordingStopped;
            // 1 ms timer resolution while the bridge runs: the polled capture then wakes on time (see CaptureBufferMs).
            if (!_timerRaised) { TimeBeginPeriod(1); _timerRaised = true; }
            _capture.StartRecording();
            _out.Play();
            IsRunning = true;
            LatencyMs = 1000.0 * (BlockSize + TargetFill) / _inRate + 30 + CaptureBufferMs / 2.0;
        }
    }

    /// <summary>New 3D settings: the responses are rebuilt off the audio thread, then swapped in.</summary>
    public void UpdateSurround(SurroundSettings surround)
    {
        int rate;
        lock (_lock)
        {
            if (!IsRunning) return;
            rate = _inRate;
        }
        Task.Run(() =>
        {
            var processor = new SurroundBridgeProcessor(SpatialIrGenerator.GenerateDiscrete(surround, rate), BlockSize);
            lock (_lock) { if (IsRunning && _inRate == rate) _processor = processor; }
        });
    }

    public void Stop()
    {
        LowLatencyLoopback? capture;
        WasapiOut? output;
        lock (_lock)
        {
            IsRunning = false;
            capture = _capture;
            output = _out;
            _capture = null;
            _out = null;
            if (capture is not null) { capture.DataAvailable -= OnData; capture.RecordingStopped -= OnRecordingStopped; }
            if (output is not null) output.PlaybackStopped -= OnPlaybackStopped;
            if (_cable is not null)
            {
                try { _cable.AudioEndpointVolume.OnVolumeNotification -= OnCableVolume; } catch (Exception) { }
            }
            _processor = null;
        }
        if (_timerRaised) { TimeEndPeriod(1); _timerRaised = false; }
        // Outside the lock: stopping joins the audio threads, which take the lock.
        try { capture?.StopRecording(); capture?.Dispose(); } catch (Exception) { }
        try { output?.Stop(); output?.Dispose(); } catch (Exception) { }
    }

    public void Dispose() => Stop();

    private bool _timerRaised;
    [System.Runtime.InteropServices.DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")] private static extern uint TimeBeginPeriod(uint ms);
    [System.Runtime.InteropServices.DllImport("winmm.dll", EntryPoint = "timeEndPeriod")] private static extern uint TimeEndPeriod(uint ms);

    /// <summary>The WAVEFORMATEXTENSIBLE channel mask (NAudio keeps it private); 0 lets the processor assume the usual layout.</summary>
    private static uint ChannelMask(WaveFormat format)
    {
        if (format is not WaveFormatExtensible) return 0;
        var field = typeof(WaveFormatExtensible).GetField("dwChannelMask", BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(format) is int mask ? unchecked((uint)mask) : 0;
    }

    /// <summary>
    /// The Windows volume (keys, tray) acts on the cable, the default output. Applying it to the audio here sounded
    /// quieter than the headphones themselves: each output maps the slider to its own dB range (VB-CABLE −96…0 dB,
    /// a USB headset −63.5…0), and Equalizer APO's loudness correction follows the headphones' volume, which stayed
    /// put. So the cable starts at the headphones' volume and every change is copied to them: the same slider
    /// position sounds as it does without the bridge, and the headphones keep it afterwards.
    /// </summary>
    private void StartVolumeMirror()
    {
        try
        {
            var target = _target!.AudioEndpointVolume;
            var cable = _cable!.AudioEndpointVolume;
            cable.MasterVolumeLevelScalar = target.MasterVolumeLevelScalar;
            cable.Mute = target.Mute;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException) { }
    }

    private void OnCableVolume(AudioVolumeNotificationData data)
    {
        MMDevice? target;
        lock (_lock) target = IsRunning ? _target : null;
        if (target is null) return;
        // Outside the lock: the audio threads take it, and this is a COM call to another device.
        try
        {
            var v = target.AudioEndpointVolume;
            if (Math.Abs(v.MasterVolumeLevelScalar - data.MasterVolume) > 0.001f) v.MasterVolumeLevelScalar = data.MasterVolume;
            if (v.Mute != data.Muted) v.Mute = data.Muted;
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException) { }
    }

    /// <summary>Frames kept between the two sides: two blocks and 15 ms of slack.</summary>
    private int TargetFill => 2 * BlockSize + _inRate * SlackMs / 1000;

    /// <summary>
    /// Loopback buffer (ms): the capture thread polls at half of it. Measured through VB-CABLE (no output to speakers):
    /// 20 ms with the default 15.6 ms timer lost audio (8 gaps in 9 s); with the 1 ms timer set while running, 20–30 ms
    /// gave no gap. 30 ms with 20 ms of slack: about 80 ms end to end, with margin for a busy PC.
    /// </summary>
    public static int CaptureBufferMs { get; set; } = 30;
    /// <summary>Extra audio kept between capture and playback (ms), against the capture's uneven timing.</summary>
    public static int SlackMs { get; set; } = 20;

    private void OnData(object? sender, WaveInEventArgs e)
    {
        lock (_lock)
        {
            if (!IsRunning || !ReferenceEquals(sender, _capture) || _processor is null) return;
            var fmt = _capture!.WaveFormat;
            int bytes = fmt.BitsPerSample / 8;
            bool isFloat = fmt.Encoding == WaveFormatEncoding.IeeeFloat || (fmt.Encoding == WaveFormatEncoding.Extensible && fmt.BitsPerSample == 32);
            int samples = e.BytesRecorded / bytes;
            for (int i = 0; i < samples; i++)
            {
                int at = i * bytes;
                _block[_blockFill++] = isFloat ? BitConverter.ToSingle(e.Buffer, at)
                    : bytes == 2 ? BitConverter.ToInt16(e.Buffer, at) / 32768f
                    : BitConverter.ToInt32(e.Buffer, at) / 2147483648f;
                if (_blockFill == _block.Length)
                {
                    _blockFill = 0;
                    _processor.Process(_block, _channels, _mask, _stereoBlock);
                    for (int f = 0; f < BlockSize; f++)
                    {
                        long w = (_written + f) % (_ring.Length / 2);
                        _ring[2 * w] = _stereoBlock[2 * f];
                        _ring[2 * w + 1] = _stereoBlock[2 * f + 1];
                    }
                    _written += BlockSize;
                }
            }
        }
    }

    /// <summary>Headphone side: reads the ring at a ratio that keeps it near <see cref="TargetFill"/> (cubic interpolation).</summary>
    private int ReadInto(float[] buffer, int offset, int count, WaveFormat format)
    {
        int ch = format.Channels, frames = count / ch;
        lock (_lock)
        {
            double nominal = (double)_inRate / format.SampleRate;
            int cap = _ring.Length / 2;
            for (int f = 0; f < frames; f++)
            {
                double available = _written - _readPos;
                if (_priming)
                {
                    if (available >= TargetFill) _priming = false;
                    else { WriteFrame(buffer, offset + f * ch, ch, 0, 0); continue; }
                }
                if (available < 4) { _priming = true; Underruns++; WriteFrame(buffer, offset + f * ch, ch, 0, 0); continue; } // underrun: wait to refill
                if (available > cap / 4) _readPos = _written - TargetFill; // far behind (a stall): catch up at once

                // Proportional drift control: 10 ms too full → 0.1 % faster, at most ±0.3 %.
                double error = (available - TargetFill) / (0.010 * _inRate);
                double ratio = nominal * (1 + Math.Clamp(0.001 * error, -0.003, 0.003));

                long i0 = (long)Math.Floor(_readPos);
                double t = _readPos - i0;
                float l = Cubic(Sample(i0 - 1, 0, cap), Sample(i0, 0, cap), Sample(i0 + 1, 0, cap), Sample(i0 + 2, 0, cap), t);
                float r = Cubic(Sample(i0 - 1, 1, cap), Sample(i0, 1, cap), Sample(i0 + 1, 1, cap), Sample(i0 + 2, 1, cap), t);
                WriteFrame(buffer, offset + f * ch, ch, l, r);
                _readPos += ratio;
            }
        }
        return frames * ch;
    }

    private float Sample(long frame, int side, int cap) =>
        frame < 0 || frame >= _written ? 0 : _ring[2 * (frame % cap) + side];

    private static void WriteFrame(float[] buffer, int at, int channels, float l, float r)
    {
        if (channels == 1) { buffer[at] = 0.5f * (l + r); return; }
        buffer[at] = l;
        buffer[at + 1] = r;
        for (int c = 2; c < channels; c++) buffer[at + c] = 0;
    }

    /// <summary>Catmull-Rom between y1 and y2.</summary>
    private static float Cubic(float y0, float y1, float y2, float y3, double t) =>
        (float)(y1 + 0.5 * t * (y2 - y0 + t * (2 * y0 - 5 * y1 + 4 * y2 - y3 + t * (3 * (y1 - y2) + y3 - y0))));

    private void OnRecordingStopped(object? sender, StoppedEventArgs e) => Fail(e.Exception);
    private void OnPlaybackStopped(object? sender, StoppedEventArgs e) => Fail(e.Exception);

    private void Fail(Exception? ex)
    {
        bool wasRunning;
        lock (_lock) wasRunning = IsRunning;
        if (!wasRunning) return;
        ThreadPool.QueueUserWorkItem(_ => { Stop(); Failed?.Invoke(ex?.Message ?? "stopped"); });
    }

    /// <summary>
    /// Loopback capture with a 20 ms buffer: NAudio's own loopback uses 100 ms and hands the audio over in ~50 ms
    /// chunks, more than the bridge keeps in reserve (it caused dropouts). Polled, as Windows requires for loopback.
    /// </summary>
    private sealed class LowLatencyLoopback(MMDevice device) : WasapiCapture(device, false, CaptureBufferMs)
    {
        public override WaveFormat WaveFormat
        {
            get => base.WaveFormat;
            set => throw new InvalidOperationException("The loopback format is the device's mix format.");
        }

        protected override AudioClientStreamFlags GetAudioClientStreamFlags() => AudioClientStreamFlags.Loopback;
    }

    /// <summary>The headphone side's sample source.</summary>
    private sealed class RingReader(SurroundBridge owner, WaveFormat format) : ISampleProvider
    {
        public WaveFormat WaveFormat { get; } = format;
        public int Read(float[] buffer, int offset, int count) => owner.ReadInto(buffer, offset, count, WaveFormat);
    }
}
