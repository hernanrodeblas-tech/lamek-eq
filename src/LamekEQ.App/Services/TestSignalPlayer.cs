using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LamekEQ.App.Services;

/// <summary>
/// Plays on one particular output (not necessarily the default) a sine whose frequency and level can move while it
/// plays (vibration test). Shared mode, in the device's own mix format, so Windows never resamples or remixes it.
/// </summary>
public sealed class TestSignalPlayer : IDisposable
{
    private WasapiOut? _out;
    private ToneProvider? _tone;

    public bool IsPlaying => _out is not null;

    /// <summary>Starts (or retunes) the tone. Throws on a device that cannot be opened.</summary>
    public void PlayTone(string deviceId, double frequencyHz, double levelDb)
    {
        if (_tone is not null) { SetTone(frequencyHz, levelDb); return; }
        Stop();
        var device = OpenDevice(deviceId, out var mix);
        _tone = new ToneProvider(WaveFormat.CreateIeeeFloatWaveFormat(mix.SampleRate, mix.Channels));
        _tone.Set(frequencyHz, levelDb);
        Start(device, _tone);
    }

    public void SetTone(double frequencyHz, double levelDb) => _tone?.Set(frequencyHz, levelDb);

    public void Stop()
    {
        var o = _out;
        _out = null;
        _tone = null;
        if (o is not null)
        {
            try { o.Stop(); } catch (Exception) { }
            o.Dispose();
        }
    }

    public void Dispose() => Stop();

    private static MMDevice OpenDevice(string id, out WaveFormat mix)
    {
        var device = new MMDeviceEnumerator().GetDevice(id);
        mix = device.AudioClient.MixFormat;
        return device;
    }

    private void Start(MMDevice device, ISampleProvider samples)
    {
        var o = new WasapiOut(device, AudioClientShareMode.Shared, true, 80);
        o.Init(new SampleToWaveProvider(samples));
        o.Play();
        _out = o;
    }

    /// <summary>Sine with gliding frequency and level (no clicks while a slider moves), faded in at the start.</summary>
    private sealed class ToneProvider(WaveFormat format) : ISampleProvider
    {
        private double _phase, _freq, _gain, _targetFreq, _targetGain;
        private readonly object _lock = new();
        public WaveFormat WaveFormat { get; } = format;

        public void Set(double hz, double db)
        {
            lock (_lock)
            {
                _targetFreq = hz;
                _targetGain = Math.Pow(10, db / 20);
                if (_freq == 0) _freq = hz;
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int ch = WaveFormat.Channels, fs = WaveFormat.SampleRate;
            double tf, tg;
            lock (_lock) { tf = _targetFreq; tg = _targetGain; }
            double glide = 1 - Math.Exp(-1.0 / (0.02 * fs)), fade = 1 - Math.Exp(-1.0 / (0.12 * fs));
            for (int i = 0; i + ch <= count; i += ch)
            {
                _freq += (tf - _freq) * glide;
                _gain += (tg - _gain) * fade;
                _phase += 2 * Math.PI * _freq / fs;
                if (_phase > 2 * Math.PI) _phase -= 2 * Math.PI;
                float v = (float)(_gain * Math.Sin(_phase));
                for (int c = 0; c < ch; c++) buffer[offset + i + c] = v;
            }
            return count - count % ch;
        }
    }
}
