using System.Numerics;

namespace LamekEQ.Core.Dsp;

/// <summary>
/// Real-time 3D for multichannel input (the "real 7.1" bridge): blocks of 2, 6 or 8 interleaved channels in,
/// stereo for headphones out.
/// <para>
/// Two branches run side by side on uniformly partitioned FFT convolution (overlap-save, block = half the FFT):
/// the ordinary stereo 3D on the front pair (with its derived centre and surrounds), and the discrete one where every
/// channel plays from its own virtual speaker. While the extra channels carry sound the discrete branch plays; after
/// two seconds of silence on them (stereo music through a 7.1 device) it fades back to the stereo one. Both are fed
/// all the time, so switching is a plain crossfade without clicks.
/// </para>
/// Channel order follows WAVEFORMATEXTENSIBLE: FL FR FC LFE BL BR (FLC FRC BC) SL SR …; the channel mask says which
/// are present. A 5.1 source's surrounds (back or side) play from ±110°.
/// </summary>
public sealed class SurroundBridgeProcessor
{
    // Speaker bits of a WAVEFORMATEXTENSIBLE channel mask.
    private const uint FL = 0x1, FR = 0x2, FC = 0x4, LFE = 0x8, BL = 0x10, BR = 0x20, SL = 0x200, SR = 0x400;

    public int BlockSize { get; }
    private readonly int _fft;
    private readonly int _bins;

    // Inputs (time domain, current block) and their spectra history (frequency-domain delay lines).
    private enum In { FrontM, FrontS, SideM, SideS, BackM, BackS, SurM, SurS, Centre, Count }
    private readonly float[][] _inPrev = new float[(int)In.Count][];
    private readonly float[][] _inCur = new float[(int)In.Count][];
    private readonly float[][][] _fdlRe = new float[(int)In.Count][][];
    private readonly float[][][] _fdlIm = new float[(int)In.Count][][];
    private int _fdlPos;
    private readonly int _partitionsMax;

    /// <summary>One convolution: an input, a response (partitioned spectra) and the output it adds into.</summary>
    private sealed record Path(In Input, float[][] Re, float[][] Im, int Output);
    private readonly List<Path> _paths = [];
    // Outputs: 0/1 = stereo branch mid/side, 2/3 = discrete branch mid/side (left = mid + side, right = mid − side).
    private readonly float[][] _accRe = new float[4][];
    private readonly float[][] _accIm = new float[4][];
    private readonly Complex[] _work;

    // LFE: 4th-order low-pass at 120 Hz, −6 dB, delayed to line up with the centre's response.
    private readonly Biquad _lfe1, _lfe2;
    private readonly float[] _lfeDelay;
    private readonly float[] _lfeOut;
    private readonly float[][] _outs = new float[4][];
    private int _lfeDelayPos;

    private double _mix;         // 0 = stereo branch, 1 = discrete branch
    private int _silentBlocks;   // consecutive blocks without sound on the extra channels
    private readonly int _holdBlocks, _fadeBlocks;

    /// <summary>True while the extra channels carry sound (the discrete 7.1 branch is playing).</summary>
    public bool MultichannelActive { get; private set; }

    public SurroundBridgeProcessor(DiscreteIrSet irs, int blockSize = 512)
    {
        BlockSize = blockSize;
        _fft = 2 * blockSize;
        _bins = blockSize + 1;
        _work = new Complex[_fft];

        int maxLen = new[] { irs.Stereo.Mid.Length, irs.FrontMid.Length, irs.SideMid.Length, irs.BackMid.Length, irs.Surround51Mid.Length, irs.Centre.Length }.Max();
        _partitionsMax = (maxLen + blockSize - 1) / blockSize;
        for (int i = 0; i < (int)In.Count; i++)
        {
            _inPrev[i] = new float[blockSize];
            _inCur[i] = new float[blockSize];
            _fdlRe[i] = new float[_partitionsMax][];
            _fdlIm[i] = new float[_partitionsMax][];
            for (int p = 0; p < _partitionsMax; p++) { _fdlRe[i][p] = new float[_bins]; _fdlIm[i][p] = new float[_bins]; }
        }
        for (int o = 0; o < 4; o++) { _accRe[o] = new float[_bins]; _accIm[o] = new float[_bins]; }

        Add(In.FrontM, irs.Stereo.Mid, 0);
        Add(In.FrontS, irs.Stereo.Side, 1);
        Add(In.FrontM, irs.FrontMid, 2);
        Add(In.FrontS, irs.FrontSide, 3);
        Add(In.SideM, irs.SideMid, 2);
        Add(In.SideS, irs.SideSide, 3);
        Add(In.BackM, irs.BackMid, 2);
        Add(In.BackS, irs.BackSide, 3);
        Add(In.SurM, irs.Surround51Mid, 2);
        Add(In.SurS, irs.Surround51Side, 3);
        Add(In.Centre, irs.Centre, 2); // same response at both ears: into the mid output

        _lfe1 = Biquad.LowPass(120, 0.54119610014619698, irs.SampleRate);
        _lfe2 = Biquad.LowPass(120, 1.3065629648763766, irs.SampleRate);
        _lfeDelay = new float[Math.Max(1, irs.LfeDelay + 1)];
        _lfeOut = new float[blockSize];
        for (int o = 0; o < 4; o++) _outs[o] = new float[blockSize];
        double blocksPerSecond = (double)irs.SampleRate / blockSize;
        _holdBlocks = (int)Math.Ceiling(2.0 * blocksPerSecond);
        _fadeBlocks = Math.Max(1, (int)Math.Ceiling(0.2 * blocksPerSecond));
    }

    /// <summary>Splits a response into block-sized partitions and keeps their spectra.</summary>
    private void Add(In input, float[] ir, int output)
    {
        int parts = (ir.Length + BlockSize - 1) / BlockSize;
        var re = new float[parts][];
        var im = new float[parts][];
        for (int p = 0; p < parts; p++)
        {
            Array.Clear(_work);
            for (int i = 0; i < BlockSize && p * BlockSize + i < ir.Length; i++) _work[i] = ir[p * BlockSize + i];
            Fft.Transform(_work);
            re[p] = new float[_bins];
            im[p] = new float[_bins];
            for (int k = 0; k < _bins; k++) { re[p][k] = (float)_work[k].Real; im[p][k] = (float)_work[k].Imaginary; }
        }
        _paths.Add(new Path(input, re, im, output));
    }

    /// <summary>
    /// One block: <paramref name="input"/> holds <see cref="BlockSize"/> frames of <paramref name="channels"/>
    /// interleaved channels laid out as <paramref name="channelMask"/> says; <paramref name="output"/> gets
    /// <see cref="BlockSize"/> stereo frames. Latency: one block (the buffering itself).
    /// </summary>
    public void Process(ReadOnlySpan<float> input, int channels, uint channelMask, Span<float> output)
    {
        int B = BlockSize;
        if (channelMask == 0) channelMask = channels switch { 1 => FC, 2 => FL | FR, 6 => 0x3F, 8 => 0x63F, _ => (1u << channels) - 1 };
        // Position of each speaker in the frame (−1: absent), in mask order.
        int Index(uint bit)
        {
            if ((channelMask & bit) == 0) return -1;
            uint below = channelMask & (bit - 1);
            int n = BitOperations.PopCount(below);
            return n < channels ? n : -1;
        }
        int iFL = Index(FL), iFR = Index(FR), iFC = Index(FC), iLFE = Index(LFE), iBL = Index(BL), iBR = Index(BR), iSL = Index(SL), iSR = Index(SR);
        if (channels == 1) { iFL = iFR = 0; iFC = -1; }
        // 5.1 (a single surround pair, back or side): it plays from ±110°.
        bool fivePointOne = (iBL >= 0) != (iSL >= 0);
        int surL = fivePointOne ? (iBL >= 0 ? iBL : iSL) : -1, surR = fivePointOne ? (iBR >= 0 ? iBR : iSR) : -1;
        if (fivePointOne) { iBL = iBR = iSL = iSR = -1; }

        double extraPower = 0;
        for (int f = 0; f < B; f++)
        {
            float l = Get(input, channels, f, iFL), r = Get(input, channels, f, iFR);
            _inCur[(int)In.FrontM][f] = l + r;
            _inCur[(int)In.FrontS][f] = l - r;
            float sl = Get(input, channels, f, iSL), sr = Get(input, channels, f, iSR), bl = Get(input, channels, f, iBL), br = Get(input, channels, f, iBR), ul = Get(input, channels, f, surL), ur = Get(input, channels, f, surR);
            float c = Get(input, channels, f, iFC), lfe = Get(input, channels, f, iLFE);
            _inCur[(int)In.SideM][f] = sl + sr;
            _inCur[(int)In.SideS][f] = sl - sr;
            _inCur[(int)In.BackM][f] = bl + br;
            _inCur[(int)In.BackS][f] = bl - br;
            _inCur[(int)In.SurM][f] = ul + ur;
            _inCur[(int)In.SurS][f] = ul - ur;
            _inCur[(int)In.Centre][f] = c;
            extraPower += sl * sl + sr * sr + bl * bl + br * br + ul * ul + ur * ur + c * c + lfe * lfe;
            // LFE (delayed, low-passed) goes straight to both ears: parked in the output later.
            _lfeDelay[_lfeDelayPos] = (float)(0.5 * _lfe2.Run(_lfe1.Run(lfe)));
            _lfeDelayPos = (_lfeDelayPos + 1) % _lfeDelay.Length;
            _lfeOut[f] = _lfeDelay[_lfeDelayPos];
        }

        // Which branch: sound on the extra channels switches to discrete at once; two seconds of silence back to stereo.
        bool extra = extraPower / B > 1e-10; // about −100 dBFS
        _silentBlocks = extra ? 0 : _silentBlocks + 1;
        double target = extra || _silentBlocks < _holdBlocks ? (_mix > 0 || extra ? 1 : 0) : 0;
        double mixStart = _mix;
        double step = 1.0 / _fadeBlocks;
        _mix = target > _mix ? Math.Min(target, _mix + step) : Math.Max(target, _mix - step);
        MultichannelActive = target > 0.5; // the branch chosen (the crossfade to it takes 0.2 s)

        // Spectra of [previous block, this block] for every input, into its delay line.
        _fdlPos = (_fdlPos + _partitionsMax - 1) % _partitionsMax;
        for (int i = 0; i < (int)In.Count; i++)
        {
            for (int n = 0; n < B; n++) { _work[n] = _inPrev[i][n]; _work[B + n] = _inCur[i][n]; }
            Fft.Transform(_work);
            var re = _fdlRe[i][_fdlPos];
            var im = _fdlIm[i][_fdlPos];
            for (int k = 0; k < _bins; k++) { re[k] = (float)_work[k].Real; im[k] = (float)_work[k].Imaginary; }
            (_inPrev[i], _inCur[i]) = (_inCur[i], _inPrev[i]);
        }

        for (int o = 0; o < 4; o++) { Array.Clear(_accRe[o]); Array.Clear(_accIm[o]); }
        foreach (var path in _paths)
        {
            var accRe = _accRe[path.Output];
            var accIm = _accIm[path.Output];
            for (int p = 0; p < path.Re.Length; p++)
            {
                int slot = (_fdlPos + p) % _partitionsMax;
                MultiplyAdd(_fdlRe[(int)path.Input][slot], _fdlIm[(int)path.Input][slot], path.Re[p], path.Im[p], accRe, accIm);
            }
        }

        var mids = _outs;
        for (int o = 0; o < 4; o++) Inverse(_accRe[o], _accIm[o], mids[o]);

        for (int f = 0; f < B; f++)
        {
            // Mix ramps across the block from where it was to where it is going.
            double w = mixStart + (_mix - mixStart) * (f + 1) / B;
            double mid = (1 - w) * mids[0][f] + w * (mids[2][f] + _lfeOut[f]);
            double side = (1 - w) * mids[1][f] + w * mids[3][f];
            output[2 * f] = (float)(mid + side);
            output[2 * f + 1] = (float)(mid - side);
        }
    }

    private static float Get(ReadOnlySpan<float> input, int channels, int frame, int idx) =>
        idx >= 0 ? input[frame * channels + idx] : 0f;

    /// <summary>acc += x · h, complex, on split real/imaginary arrays (vectorised).</summary>
    private static void MultiplyAdd(float[] xr, float[] xi, float[] hr, float[] hi, float[] ar, float[] ai)
    {
        int n = xr.Length, k = 0;
        if (Vector.IsHardwareAccelerated)
        {
            int w = Vector<float>.Count;
            for (; k <= n - w; k += w)
            {
                var a = new Vector<float>(xr, k);
                var b = new Vector<float>(xi, k);
                var c = new Vector<float>(hr, k);
                var d = new Vector<float>(hi, k);
                (new Vector<float>(ar, k) + a * c - b * d).CopyTo(ar, k);
                (new Vector<float>(ai, k) + a * d + b * c).CopyTo(ai, k);
            }
        }
        for (; k < n; k++)
        {
            float re = xr[k] * hr[k] - xi[k] * hi[k], im = xr[k] * hi[k] + xi[k] * hr[k];
            ar[k] += re;
            ai[k] += im;
        }
    }

    /// <summary>Inverse FFT of a half spectrum into <paramref name="y"/>: the last block, the valid part of overlap-save.</summary>
    private void Inverse(float[] re, float[] im, float[] y)
    {
        for (int k = 0; k < _bins; k++) _work[k] = new Complex(re[k], im[k]);
        for (int k = 1; k < BlockSize; k++) _work[_fft - k] = Complex.Conjugate(_work[k]);
        Fft.Transform(_work, inverse: true);
        for (int n = 0; n < BlockSize; n++) y[n] = (float)_work[BlockSize + n].Real;
    }

    /// <summary>Direct-form biquad (RBJ low-pass).</summary>
    private sealed class Biquad(double b0, double b1, double b2, double a1, double a2)
    {
        private double _x1, _x2, _y1, _y2;

        public static Biquad LowPass(double fc, double q, int fs)
        {
            double w = 2 * Math.PI * fc / fs, alpha = Math.Sin(w) / (2 * q), cos = Math.Cos(w), a0 = 1 + alpha;
            return new Biquad((1 - cos) / 2 / a0, (1 - cos) / a0, (1 - cos) / 2 / a0, -2 * cos / a0, (1 - alpha) / a0);
        }

        public double Run(double x)
        {
            double y = b0 * x + b1 * _x1 + b2 * _x2 - a1 * _y1 - a2 * _y2 + 1e-25;
            _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y;
            return y;
        }
    }
}
