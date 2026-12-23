using LamekEQ.Core.Lab;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LamekEQ.App.Services;

/// <summary>A sound source of the lab on one output, in the device's own mix format (shared mode).</summary>
public abstract class LabPlayer : ISampleProvider, IDisposable
{
    private WasapiOut? _out;

    public WaveFormat WaveFormat { get; private set; } = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
    public bool IsPlaying => _out is not null;

    /// <summary>Opens the output. Throws when it cannot be opened, or has a single channel.</summary>
    public void Start(string deviceId)
    {
        if (_out is not null) return;
        var device = new MMDeviceEnumerator().GetDevice(deviceId);
        var mix = device.AudioClient.MixFormat;
        if (mix.Channels < 2) throw new InvalidOperationException("mono");
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(mix.SampleRate, mix.Channels);
        var o = new WasapiOut(device, AudioClientShareMode.Shared, true, 60);
        o.Init(new SampleToWaveProvider(this));
        o.Play();
        _out = o;
    }

    /// <summary>Sample rate an output runs at, to render for it beforehand.</summary>
    public static int RateOf(string deviceId) => new MMDeviceEnumerator().GetDevice(deviceId).AudioClient.MixFormat.SampleRate;

    public int Read(float[] buffer, int offset, int count)
    {
        int ch = WaveFormat.Channels, frames = count / ch;
        Array.Clear(buffer, offset, count);
        Render(buffer, offset, frames, ch, WaveFormat.SampleRate);
        return frames * ch;
    }

    /// <summary>Fills the first two channels (the buffer arrives silent).</summary>
    protected abstract void Render(float[] buffer, int offset, int frames, int channels, int rate);

    public void Dispose()
    {
        var o = _out;
        _out = null;
        if (o is null) return;
        try { o.Stop(); } catch (Exception) { }
        o.Dispose();
    }
}

/// <summary>
/// The hearing test's tones: three soft pulses in one ear (pulses are told apart from tinnitus and from the headphones'
/// own hiss). The stream never stops between tones, so wireless headphones do not fall asleep and cut the first one.
/// </summary>
public sealed class PulsePlayer : LabPlayer
{
    private sealed record Tone(bool? RightEar, double Hz, double Gain, bool Loop);
    private const double Pulse = 0.22, Gap = 0.14, Ramp = 0.03;

    private volatile Tone? _next;
    private volatile bool _stop;
    private Tone? _tone;
    private double _phase, _time, _fade = 1;

    /// <summary>Total length of the three pulses.</summary>
    public const double Seconds = 3 * Pulse + 2 * Gap;

    /// <param name="rightEar">null = both ears.</param>
    public void Play(bool? rightEar, double hz, double levelDb, bool loop = false)
    {
        _stop = false;
        _next = new Tone(rightEar, hz, Math.Pow(10, levelDb / 20), loop);
    }

    public void Silence() => _stop = true;

    protected override void Render(float[] buffer, int offset, int frames, int channels, int rate)
    {
        for (int i = 0; i < frames; i++)
        {
            if (_next is { } n) { _tone = n; _next = null; _phase = _time = 0; _fade = 1; }
            if (_tone is not { } t) return;
            if (_stop && (_fade -= 1 / (0.02 * rate)) <= 0) { _tone = null; return; }
            double at = _time % (Pulse + Gap);
            double env = at >= Pulse ? 0 : Math.Min(1, Math.Min(at, Pulse - at) / Ramp);
            env = 0.5 - 0.5 * Math.Cos(Math.PI * env); // raised cosine: no click to give the tone away
            float v = (float)(t.Gain * env * _fade * Math.Sin(_phase));
            if (t.RightEar != true) buffer[offset + i * channels] = v;
            if (t.RightEar != false) buffer[offset + i * channels + 1] = v;
            _phase = (_phase + 2 * Math.PI * t.Hz / rate) % (2 * Math.PI);
            _time += 1.0 / rate;
            if (!t.Loop && _time >= Seconds) { _tone = null; return; }
        }
    }
}

/// <summary>Plays an <see cref="OrbitScene"/>: the source glides to wherever it is sent, or circles on its own.</summary>
public sealed class OrbitPlayer : LabPlayer
{
    private volatile OrbitScene? _scene, _from;
    private double _azimuth, _target;
    private int _position, _swap;
    private const int SwapFrames = 2048;

    /// <summary>Degrees per second while circling; 0 = stay where it was put.</summary>
    public double Speed { get; set; }
    public bool Plain { get; set; }
    public bool Muted { get; set; }
    private double _gain, _plain;

    /// <summary>Where the source is now (0 front, 90 right).</summary>
    public double Azimuth => LocalizationGame.Normalize(_azimuth);

    public void MoveTo(double azimuth, bool jump = false)
    {
        _target = azimuth;
        if (jump) _azimuth = azimuth;
    }

    /// <summary>Changes sound or head without a click: the old scene fades into the new one, at the same point of the loop.</summary>
    public void Use(OrbitScene scene)
    {
        _from = _scene;
        _swap = 0;
        _scene = scene;
    }

    protected override void Render(float[] buffer, int offset, int frames, int channels, int rate)
    {
        if (_scene is not { } scene) return;
        var from = _from is { } f && f.Length == scene.Length ? f : null;
        double glide = 1 - Math.Exp(-1.0 / (0.04 * rate)), fade = 1 - Math.Exp(-1.0 / (0.015 * rate));
        for (int i = 0; i < frames; i++)
        {
            if (Speed != 0) _target = _azimuth = LocalizationGame.Normalize(_azimuth + Speed / rate);
            else _azimuth = LocalizationGame.Normalize(_azimuth + LocalizationGame.Normalize(_target - _azimuth) * glide);
            _gain += ((Muted ? 0 : 1) - _gain) * fade;
            _plain += ((Plain ? 1 : 0) - _plain) * fade;
            _position %= scene.Length;
            var (l, r) = scene.Frame(_position, _azimuth);
            if (_plain > 0.001)
            {
                var (pl, pr) = scene.PlainFrame(_position, _azimuth);
                l += (float)_plain * (pl - l);
                r += (float)_plain * (pr - r);
            }
            if (from is not null && _swap < SwapFrames)
            {
                float t = (float)_swap++ / SwapFrames;
                var (ol, or) = from.Frame(_position, _azimuth);
                l = ol + (l - ol) * t;
                r = or + (r - or) * t;
            }
            buffer[offset + i * channels] = (float)_gain * l;
            buffer[offset + i * channels + 1] = (float)_gain * r;
            _position++;
        }
    }
}
