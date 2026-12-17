/*
 * Lamek EQ DSP: a small stereo dynamics plugin loaded by Equalizer APO through its VSTPlugin command.
 *
 * In processing order:
 *   Gate      0..1  ->  noise gate (downward expander) for microphones; threshold -65..-35 dBFS
 *   Virtual   0..1  ->  psychoacoustic bass: harmonics of the deep bass, heard as bass the driver cannot reproduce
 *   VirtFreq  0..1  ->  its corner, 20..300 Hz
 *   Bass      0..1  ->  dynamic bass: a low shelf of 0..+15 dB that gives way when the track already has plenty of bass
 *   BassFreq  0..1  ->  its corner, 20..300 Hz
 *   Haptic    0..1  ->  vibration: the deep-bass band that haptic drivers (Skullcandy Crusher…) shake with, up to +14 dB
 *   HapFreq   0..1  ->  where it is strongest (the peak), 15..150 Hz (log)
 *   HapLow    0..1  ->  start of the range it acts on, 15..150 Hz (log); below the peak
 *   HapHigh   0..1  ->  end of that range; above the peak (low = high = peak: one bell, as in 1.2)
 *   HapSynth  0..1  ->  sub-octave generated from the octave above (shakes with music that has little deep bass)
 *   HapPunch  0..1  ->  only the onsets: kicks and explosions shake, a held bass note does not
 *   Exciter   0..1  ->  treble exciter: harmonics of the treble, for more air and detail
 *   ExcFreq   0..1  ->  its corner, 1..10 kHz
 *   Night     0..1  ->  night mode: a leveller that turns loud passages down and quiet ones (dialogue) up
 *   Boost     0..1  ->  0..+12 dB of gain ("volume above 100 %")
 *   Pre       0..1  ->  0..30 dB that an earlier preamp took away: the detectors add it back, so dynamic bass and
 *                      night mode judge the level of the track itself, whatever the headroom the EQ needed
 *
 * Everything feeds a look-ahead brickwall limiter (ceiling -1 dBFS), so the extra loudness never clips.
 * Mono inputs (microphones) work as well: checked with Equalizer APO on a one-channel capture stream.
 *
 * Only the binary interface of a VST 2.4 effect is implemented, declared below from scratch: no Steinberg SDK
 * code is used. Plain C, no allocations or locks while processing, everything per instance.
 *
 * MIT licence, Lamek EQ contributors.
 */
#include <math.h>
#include <xmmintrin.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>

/* ---- VST 2 binary interface ------------------------------------------------------------------------------ */

typedef struct AEffect AEffect;
typedef intptr_t (*HostCallback)(AEffect *, int32_t opcode, int32_t index, intptr_t value, void *ptr, float opt);
typedef intptr_t (*DispatcherProc)(AEffect *, int32_t opcode, int32_t index, intptr_t value, void *ptr, float opt);
typedef void (*ProcessProc)(AEffect *, float **inputs, float **outputs, int32_t frames);
typedef void (*ProcessDoubleProc)(AEffect *, double **inputs, double **outputs, int32_t frames);
typedef void (*SetParameterProc)(AEffect *, int32_t index, float value);
typedef float (*GetParameterProc)(AEffect *, int32_t index);

struct AEffect {
    int32_t magic;
    DispatcherProc dispatcher;
    ProcessProc process; /* legacy accumulating process */
    SetParameterProc setParameter;
    GetParameterProc getParameter;
    int32_t numPrograms;
    int32_t numParams;
    int32_t numInputs;
    int32_t numOutputs;
    int32_t flags;
    intptr_t reserved1;
    intptr_t reserved2;
    int32_t initialDelay;
    int32_t realQualities;
    int32_t offQualities;
    float ioRatio;
    void *object;
    void *user;
    int32_t uniqueID;
    int32_t version;
    ProcessProc processReplacing;
    ProcessDoubleProc processDoubleReplacing;
    char future[56];
};

#define FOURCC(a, b, c, d) (((int32_t)(a) << 24) | ((int32_t)(b) << 16) | ((int32_t)(c) << 8) | (int32_t)(d))
#define MAGIC FOURCC('V', 's', 't', 'P')

enum {
    FlagCanReplacing = 1 << 4,
    FlagProgramChunks = 1 << 5,
    FlagCanDoubleReplacing = 1 << 12,
};

enum {
    OpOpen = 0,
    OpClose = 1,
    OpGetParamLabel = 6,
    OpGetParamDisplay = 7,
    OpGetParamName = 8,
    OpSetSampleRate = 10,
    OpSetBlockSize = 11,
    OpMainsChanged = 12,
    OpGetChunk = 23,
    OpSetChunk = 24,
    OpCanBeAutomated = 26,
    OpGetPlugCategory = 35,
    OpGetEffectName = 45,
    OpGetVendorString = 47,
    OpGetProductString = 48,
    OpGetVendorVersion = 49,
    OpCanDo = 51,
    OpGetTailSize = 52,
    OpGetVstVersion = 58,
};

/* ---- plugin ---------------------------------------------------------------------------------------------- */

enum { ParamBoost, ParamNight, ParamBass, ParamBassFreq, ParamVirtual, ParamVirtualFreq, ParamPre, ParamExciter, ParamExciterFreq, ParamGate,
       ParamHaptic, ParamHapticFreq, ParamHapticSynth, ParamHapticPunch, ParamHapticLow, ParamHapticHigh, NumParams };
static const char *const ParamNames[NumParams] = {"Boost", "Night", "Bass", "BassFreq", "Virtual", "VirtFreq", "Pre", "Exciter", "ExcFreq", "Gate",
                                                    "Haptic", "HapFreq", "HapSynth", "HapPunch", "HapLow", "HapHigh"};

#define MAX_BOOST_DB 12.0
#define MAX_BASS_DB 15.0
#define BASS_CEILING_DB -12.0 /* dynamic bass: the boosted bass band (RMS, a sine reads its peak) is pulled back above this */
#define BASS_RATIO 4.0
#define MIN_HZ 20.0
#define MAX_HZ 300.0
#define MAX_PRE_DB 30.0
#define EXC_MIN_HZ 1000.0
#define EXC_MAX_HZ 10000.0
#define HAP_MIN_HZ 15.0
#define HAP_MAX_HZ 150.0      /* log scale between the two */
#define HAP_MAX_GAIN 4.0      /* haptic band added at up to 4x (about +14 dB) its own level */
#define HAP_CEILING 0.35      /* the added vibration signal never exceeds -9 dBFS on its own */
#define HAP_SECTIONS 9        /* band-pass bells that make up the vibration range */
#define HAP_EDGE 0.2          /* weight at the range's edges, relative to the peak */
#define CEILING_DB -1.0
#define LOOKAHEAD_S 0.0015
#define RING 4096 /* power of two, > look-ahead samples at 384 kHz */

/* Trapezoidal state-variable filter (A. Simper): stays well-behaved while its coefficients move. */
typedef struct { double ic1, ic2; } Svf;
typedef struct { double a1, a2, a3, k; } SvfCoef;

static const double Pi = 3.14159265358979323846;

/* g = tan(pi fc / fs) / sqrt(A): A = 1 gives the plain filter, A = 10^(dB/40) the low shelf of the same corner. */
static SvfCoef svfCoef(double fc, double q, double fs, double A)
{
    if (fc > 0.45 * fs) fc = 0.45 * fs;
    SvfCoef c;
    double g = tan(Pi * fc / fs) / sqrt(A);
    c.k = 1 / q;
    c.a1 = 1 / (1 + g * (g + c.k));
    c.a2 = g * c.a1;
    c.a3 = g * c.a2;
    return c;
}

/* One sample in; band-pass and low-pass out (high-pass = v0 - k bp - lp). */
static inline void svfTick(Svf *s, const SvfCoef *c, double v0, double *bp, double *lp)
{
    double v3 = v0 - s->ic2;
    double v1 = c->a1 * s->ic1 + c->a2 * v3;
    double v2 = s->ic2 + c->a2 * s->ic1 + c->a3 * v3;
    s->ic1 = 2 * v1 - s->ic1;
    s->ic2 = 2 * v2 - s->ic2;
    *bp = v1;
    *lp = v2;
}

static inline double svfLow(Svf *s, const SvfCoef *c, double x) { double b, l; svfTick(s, c, x, &b, &l); return l; }
static inline double svfHigh(Svf *s, const SvfCoef *c, double x) { double b, l; svfTick(s, c, x, &b, &l); return x - c->k * b - l; }

/* Butterworth Q of the two sections of a 4th-order filter, and of a 2nd-order one. */
#define Q4A 0.54119610014619698
#define Q4B 1.3065629648763766
#define Q2 0.70710678118654752

typedef struct {
    AEffect fx; /* must stay first: the host only sees this */
    HostCallback host;
    float params[NumParams];
    double fs;

    /* night mode */
    double meanSquare;
    double nightGainDb;

    /* dynamic bass */
    double bassHz;      /* corner the filters were designed for (0: not yet) */
    SvfCoef bassDetC;   /* detector low-pass */
    Svf bassDet;
    double bassMeanSquare;
    double bassGainDb;  /* current shelf gain */
    int bassPrimed;     /* the gain starts at its target, not at 0 dB (no fade-in after every settings change) */
    double bassShelfDb; /* gain the shelf coefficients were computed for */
    SvfCoef bassShelfC;
    double bassM1, bassM2; /* shelf mix: k (A - 1) and A^2 - 1 */
    Svf shelfL, shelfR;

    /* psychoacoustic bass */
    double virtualHz;
    SvfCoef vLowA, vLowB, vHighA, vHighB, vTop;
    Svf vl1, vl2, vh1, vh2, vt;

    /* treble exciter (per channel: 0 = left, 1 = right) */
    double exciterHz;
    SvfCoef exBandA, exBandB, exHarmA, exHarmB, exTop;
    Svf exB1[2], exB2[2], exH1[2], exH2[2], exT[2];

    /* noise gate */
    double gateEnv, gateGainDb;
    int gateHold;

    /* haptic (vibration) band */
    double hapticHz, hapticLowHz, hapticHighHz; /* peak and range the band was designed for (0: not yet) */
    int hapN;                                   /* bells in use */
    SvfCoef hapSecC[HAP_SECTIONS];
    Svf hapSec[HAP_SECTIONS];
    double hapSecGain[HAP_SECTIONS];            /* weight x normalisation x k (unity band-pass at each centre) */
    SvfCoef hapOctC, hapLowA, hapLowB;
    Svf hapOct, hapLow1, hapLow2;
    double hapOctEnv, hapPrevOct, hapFlip;
    double hapFast, hapSlow, hapLimEnv, hapPunchGain;
    int hapArmed;

    /* limiter */
    int lookahead; /* L: window of the minimum hold and of the averaging */
    float delayL[RING], delayR[RING];
    int64_t n; /* samples processed since reset */
    int64_t dqIndex[RING];
    float dqValue[RING];
    int dqHead, dqTail; /* monotonic deque (ring) of required gains: running minimum over L samples */
    float box[RING];
    double boxSum;
    float gain;

    char chunk[512];
} Plugin;

static Plugin *self(AEffect *fx) { return (Plugin *)fx; }

static void reset(Plugin *p)
{
    int L = (int)lround(p->fs * LOOKAHEAD_S);
    if (L < 1) L = 1;
    if (L > RING - 1) L = RING - 1;
    p->lookahead = L;
    memset(p->delayL, 0, sizeof p->delayL);
    memset(p->delayR, 0, sizeof p->delayR);
    p->n = 0;
    p->dqHead = p->dqTail = 0;
    for (int i = 0; i < L; i++) p->box[i] = 1.0f;
    p->boxSum = L;
    p->gain = 1.0f;
    p->meanSquare = 0;
    p->nightGainDb = 0;
    p->bassHz = 0;
    p->virtualHz = 0;
    p->bassMeanSquare = 0;
    p->bassGainDb = 0;
    p->bassPrimed = 0;
    p->bassShelfDb = -1;
    memset(&p->bassDet, 0, sizeof p->bassDet);
    memset(&p->shelfL, 0, sizeof p->shelfL);
    memset(&p->shelfR, 0, sizeof p->shelfR);
    memset(&p->vl1, 0, sizeof p->vl1);
    memset(&p->vl2, 0, sizeof p->vl2);
    memset(&p->vh1, 0, sizeof p->vh1);
    memset(&p->vh2, 0, sizeof p->vh2);
    memset(&p->vt, 0, sizeof p->vt);
    p->exciterHz = 0;
    memset(p->exB1, 0, sizeof p->exB1);
    memset(p->exB2, 0, sizeof p->exB2);
    memset(p->exH1, 0, sizeof p->exH1);
    memset(p->exH2, 0, sizeof p->exH2);
    memset(p->exT, 0, sizeof p->exT);
    p->gateEnv = 0;
    p->gateGainDb = 0;
    p->gateHold = 0;
    p->hapticHz = 0;
    memset(p->hapSec, 0, sizeof p->hapSec);
    p->hapticLowHz = p->hapticHighHz = 0;
    p->hapN = 0;
    memset(&p->hapOct, 0, sizeof p->hapOct);
    memset(&p->hapLow1, 0, sizeof p->hapLow1);
    memset(&p->hapLow2, 0, sizeof p->hapLow2);
    p->hapOctEnv = p->hapPrevOct = 0;
    p->hapFlip = 1;
    p->hapFast = p->hapSlow = p->hapLimEnv = 0;
    p->hapPunchGain = 1;
    p->hapArmed = 0;
    p->fx.initialDelay = L - 1;
}

static double coefficient(double seconds, double fs) { return 1.0 - exp(-1.0 / (seconds * fs)); }

/* Night mode gain in dB for a mean-square level: soft-knee compression above -24 dBFS (up to 5:1) and makeup gain
 * that lifts quiet passages, faded out near silence so the noise floor is not pumped up. */
static double nightTargetDb(double amount, double meanSquare)
{
    const double threshold = -24, knee = 12;
    double level = 10 * log10(meanSquare + 1e-12);
    double ratio = 1 + 4 * amount;
    double over = level - threshold, reduction;
    if (over <= -knee / 2) reduction = 0;
    else if (over >= knee / 2) reduction = over * (1 - 1 / ratio);
    else {
        double x = over + knee / 2;
        reduction = (1 - 1 / ratio) * x * x / (2 * knee);
    }
    double makeup = 10 * amount;
    double gate = (level + 60) / 10; /* 0 below -60 dBFS, 1 above -50 */
    if (gate < 0) gate = 0;
    if (gate > 1) gate = 1;
    return makeup * gate - reduction;
}

static inline float absf(float x) { return x < 0 ? -x : x; }

static double frequencyOf(float param) { return MIN_HZ + (MAX_HZ - MIN_HZ) * param; }
static double exciterFrequencyOf(float param) { return EXC_MIN_HZ + (EXC_MAX_HZ - EXC_MIN_HZ) * param; }
static double hapticFrequencyOf(float param) { return HAP_MIN_HZ * pow(HAP_MAX_HZ / HAP_MIN_HZ, param); }

/* Dynamic bass: how much of the maximum shelf gain to keep for a bass-band level (dB; a sine reads its peak).
 * The boosted bass is pulled back towards BASS_CEILING_DB with a soft knee; the shelf never cuts. */
static double bassTargetDb(double maxDb, double levelDb)
{
    const double knee = 6;
    double over = levelDb + maxDb - BASS_CEILING_DB, reduction;
    if (over <= -knee / 2) reduction = 0;
    else if (over >= knee / 2) reduction = over * (1 - 1 / BASS_RATIO);
    else {
        double x = over + knee / 2;
        reduction = (1 - 1 / BASS_RATIO) * x * x / (2 * knee);
    }
    double g = maxDb - reduction;
    return g < 0 ? 0 : g;
}

/* Vibration range: a few band-pass bells spread from lo to hi (log-spaced, one exactly on the peak), weighted 1 at the
 * peak and HAP_EDGE at the edges, normalised so the peak gets exactly unity. Every 2nd-order band-pass has a phase
 * within ±90°, so their positive sum added to the signal can only boost: no frequency is ever cut (a cascade of
 * high- and low-pass would cancel up to 6 dB just outside the range). A range under 5 % wide is the single bell
 * (Q 2) of earlier versions. */
static void designHapticBand(Plugin *p, double lo, double pk, double hi)
{
    double centre[HAP_SECTIONS], weight[HAP_SECTIONS], q[HAP_SECTIONS];
    int n = 0;
    int left = (int)lround(2 * log2(pk / lo)), right = (int)lround(2 * log2(hi / pk)); /* about two per octave */
    if (pk / lo > 1.05 && left < 1) left = 1;
    if (hi / pk > 1.05 && right < 1) right = 1;
    if (pk / lo <= 1.05) left = 0;
    if (hi / pk <= 1.05) right = 0;
    if (left > 4) left = 4;
    if (right > 4) right = 4;
    for (int i = 0; i < left; i++) centre[n++] = lo * pow(pk / lo, (double)i / left);
    centre[n++] = pk;
    for (int j = 1; j <= right; j++) centre[n++] = pk * pow(hi / pk, (double)j / right);

    for (int k = 0; k < n; k++) {
        double u = log(centre[k] / pk), span = u < 0 ? log(pk / lo) : log(hi / pk);
        double d = span > 0 ? fabs(u) / span : 0; /* 0 at the peak, 1 at the edges */
        weight[k] = 1 - (1 - HAP_EDGE) * d;
        if (n == 1) { q[k] = 2.0; continue; }
        /* Each bell as wide as the gap to its nearest neighbour: a smooth sum, and steep enough outside the range. */
        double gap = 1e9;
        if (k > 0) gap = log2(centre[k] / centre[k - 1]);
        if (k < n - 1 && log2(centre[k + 1] / centre[k]) < gap) gap = log2(centre[k + 1] / centre[k]);
        double bw = gap; /* octaves */
        q[k] = 1 / (2 * sinh(log(2.0) / 2 * bw));
        if (q[k] < 1.4) q[k] = 1.4;
        if (q[k] > 4.0) q[k] = 4.0;
    }

    /* Response of the weighted sum at the peak (analogue prototype; exact enough at these low frequencies). */
    double re = 0, im = 0;
    for (int k = 0; k < n; k++) {
        double x = pk / centre[k], a = 1 - x * x, b = x / q[k]; /* H = j b / (a + j b) */
        double den = a * a + b * b;
        re += weight[k] * b * b / den;
        im += weight[k] * a * b / den;
    }
    double norm = 1 / sqrt(re * re + im * im);

    p->hapN = n;
    for (int k = 0; k < n; k++) {
        p->hapSecC[k] = svfCoef(centre[k], q[k], p->fs, 1);
        p->hapSecGain[k] = weight[k] * norm * p->hapSecC[k].k; /* k: unity band-pass at the bell's centre */
    }
}

/* (Re)designs the bass filters when a corner changed (reset() clears them when the sample rate does). */
static void updateFilters(Plugin *p)
{
    double bassHz = frequencyOf(p->params[ParamBassFreq]);
    if (bassHz != p->bassHz) {
        p->bassHz = bassHz;
        p->bassDetC = svfCoef(bassHz, Q2, p->fs, 1);
        p->bassShelfDb = -1; /* recompute the shelf */
    }
    double virtualHz = frequencyOf(p->params[ParamVirtualFreq]);
    if (virtualHz != p->virtualHz) {
        p->virtualHz = virtualHz;
        p->vLowA = svfCoef(virtualHz, Q4A, p->fs, 1);
        p->vLowB = svfCoef(virtualHz, Q4B, p->fs, 1);
        p->vHighA = p->vLowA;
        p->vHighB = p->vLowB;
        p->vTop = svfCoef(virtualHz * 4, Q2, p->fs, 1);
    }
    double exciterHz = exciterFrequencyOf(p->params[ParamExciterFreq]);
    if (exciterHz != p->exciterHz) {
        p->exciterHz = exciterHz;
        p->exBandA = svfCoef(exciterHz, Q4A, p->fs, 1);
        p->exBandB = svfCoef(exciterHz, Q4B, p->fs, 1);
        /* Above the band itself: keeps the rectifier's low difference tones out. */
        p->exHarmA = svfCoef(exciterHz * 1.4, Q4A, p->fs, 1);
        p->exHarmB = svfCoef(exciterHz * 1.4, Q4B, p->fs, 1);
        p->exTop = svfCoef(18000, Q2, p->fs, 1);
    }
    double hapticHz = hapticFrequencyOf(p->params[ParamHapticFreq]);
    /* The range around the peak; a range that does not contain the peak (or none sent) shrinks onto it. */
    double hapticLowHz = hapticFrequencyOf(p->params[ParamHapticLow]);
    double hapticHighHz = hapticFrequencyOf(p->params[ParamHapticHigh]);
    if (hapticLowHz > hapticHz) hapticLowHz = hapticHz;
    if (hapticHighHz < hapticHz) hapticHighHz = hapticHz;
    if (hapticHz != p->hapticHz || hapticLowHz != p->hapticLowHz || hapticHighHz != p->hapticHighHz) {
        p->hapticHz = hapticHz;
        p->hapticLowHz = hapticLowHz;
        p->hapticHighHz = hapticHighHz;
        designHapticBand(p, hapticLowHz, hapticHz, hapticHighHz);
        p->hapOctC = svfCoef(hapticHz * 2, 1.0, p->fs, 1);    /* one octave up: source of the generated sub */
        p->hapLowA = svfCoef(hapticHz * 1.3, Q4A, p->fs, 1);  /* turns the half-rate square into a smooth wave */
        p->hapLowB = svfCoef(hapticHz * 1.3, Q4B, p->fs, 1);
    }
}

static void processBlock(Plugin *p, const float *inL, const float *inR, float *outL, float *outR, int32_t frames)
{
    const double fs = p->fs;
    const float boost = (float)pow(10.0, MAX_BOOST_DB * p->params[ParamBoost] / 20.0);
    const double night = p->params[ParamNight];
    const float ceiling = (float)pow(10.0, CEILING_DB / 20.0);
    const double rmsCoef = coefficient(0.030, fs);
    const double attackCoef = coefficient(0.010, fs);
    const double releaseCoef = coefficient(0.250, fs);
    const float limiterRelease = (float)coefficient(0.080, fs);
    const int L = p->lookahead;
    const int D = L - 1; /* audio delay: the gain reaches its target exactly when a peak comes out */

    const double bassMaxDb = MAX_BASS_DB * p->params[ParamBass];
    const double preDb = MAX_PRE_DB * p->params[ParamPre];
    const double preGain2 = pow(10.0, preDb / 10); /* the same offset as a mean-square factor */
    const double bassRmsCoef = coefficient(0.050, fs);
    const double bassAttack = coefficient(0.030, fs);
    const double bassRelease = coefficient(0.400, fs);
    /* Harmonic gain: the full-wave rectifier puts about 0.42 of a low tone into its octave. */
    const double virtualGain = 2.0 * p->params[ParamVirtual];
    /* Treble harmonics: same rectifier, about 0.42 of a tone lands an octave up. */
    const double exciterGain = 1.5 * p->params[ParamExciter];
    /* Gate: threshold -65 dBFS (amount 0) to -35 dBFS (amount 1), 1:4 downward expansion, at most -40 dB. */
    const double gate = p->params[ParamGate];
    const double gateThreshold = -65 + 30 * gate;
    const double gateEnvAttack = coefficient(0.001, fs), gateEnvRelease = coefficient(0.050, fs);
    const double gateOpen = coefficient(0.002, fs), gateClose = coefficient(0.120, fs);
    const int gateHoldSamples = (int)(0.080 * fs);
    /* Haptic band: amount, generated sub-octave, "impacts only". */
    const double hapticGain = HAP_MAX_GAIN * p->params[ParamHaptic];
    const double hapticSynth = p->params[ParamHapticSynth];
    const double hapticPunch = p->params[ParamHapticPunch];
    const double hapEnvAttack = coefficient(0.005, fs), hapEnvRelease = coefficient(0.080, fs);
    const double hapFastCoef = coefficient(0.030, fs);
    const double hapSlowCoef = coefficient(0.400, fs), hapGainCoef = coefficient(0.015, fs);
    const double hapLimAttack = coefficient(0.001, fs), hapLimRelease = coefficient(0.150, fs);

    /* Flush denormals to zero while processing (decaying filter states would otherwise slow everything down). */
    const unsigned int csr = _mm_getcsr();
    _mm_setcsr(csr | 0x8040);
    updateFilters(p);

    for (int32_t i = 0; i < frames; i++) {
        float l = inL[i], r = inR[i];

        if (gate > 0) {
            double a = fabs((double)l) > fabs((double)r) ? fabs((double)l) : fabs((double)r);
            p->gateEnv += (a - p->gateEnv) * (a > p->gateEnv ? gateEnvAttack : gateEnvRelease) + 1e-20;
            double level = 20 * log10(p->gateEnv + 1e-9);
            double target;
            if (level >= gateThreshold) { target = 0; p->gateHold = gateHoldSamples; }
            else if (p->gateHold > 0) { target = 0; p->gateHold--; }
            else {
                target = (level - gateThreshold) * 3; /* 1:4 expansion below the threshold */
                if (target < -40) target = -40;
            }
            p->gateGainDb += (target - p->gateGainDb) * (target > p->gateGainDb ? gateOpen : gateClose);
            float g = (float)pow(10.0, p->gateGainDb / 20);
            l *= g;
            r *= g;
        }

        if (virtualGain > 0) {
            /* Deep bass of the mid signal -> full-wave rectifier (octave and other even harmonics, proportional to
             * the input) -> what lands above the corner, up to two octaves higher -> added to both channels. */
            double m = 0.5 * ((double)l + r);
            double low = svfLow(&p->vl2, &p->vLowB, svfLow(&p->vl1, &p->vLowA, m));
            double h = fabs(low);
            h = svfHigh(&p->vh2, &p->vHighB, svfHigh(&p->vh1, &p->vHighA, h));
            h = svfLow(&p->vt, &p->vTop, h) * virtualGain;
            l += (float)h;
            r += (float)h;
        }

        if (bassMaxDb > 0) {
            double m = 0.5 * ((double)l + r);
            double low = svfLow(&p->bassDet, &p->bassDetC, m);
            p->bassMeanSquare += (low * low - p->bassMeanSquare) * bassRmsCoef + 1e-20;
            double target = bassTargetDb(bassMaxDb, 10 * log10(2 * p->bassMeanSquare + 1e-12) + preDb);
            if (!p->bassPrimed) { p->bassGainDb = target; p->bassPrimed = 1; }
            double c = target < p->bassGainDb ? bassAttack : bassRelease;
            p->bassGainDb += (target - p->bassGainDb) * c;
            /* New shelf coefficients only when the gain moved noticeably (the SVF takes the change smoothly). */
            if (fabs(p->bassGainDb - p->bassShelfDb) > 0.05) {
                p->bassShelfDb = p->bassGainDb;
                double A = pow(10.0, p->bassShelfDb / 40);
                p->bassShelfC = svfCoef(p->bassHz, Q2, fs, A);
                p->bassM1 = p->bassShelfC.k * (A - 1);
                p->bassM2 = A * A - 1;
            }
            double bl, ll, br, lr;
            svfTick(&p->shelfL, &p->bassShelfC, l, &bl, &ll);
            svfTick(&p->shelfR, &p->bassShelfC, r, &br, &lr);
            l = (float)(l + p->bassM1 * bl + p->bassM2 * ll);
            r = (float)(r + p->bassM1 * br + p->bassM2 * lr);
        }

        if (hapticGain > 0) {
            /* Vibration for headphones with haptic drivers (they shake with the deep bass): the band they react to,
             * optionally a sub-octave generated from the octave above it (music with little deep bass still shakes)
             * and optionally only the onsets (kicks, explosions), then its own limiter, added to both channels. */
            double m = 0.5 * ((double)l + r), b, lo;
            /* The vibration range (designHapticBand): unity at the peak, softer towards the edges, never a cut. */
            double drive = 0;
            for (int k = 0; k < p->hapN; k++) {
                svfTick(&p->hapSec[k], &p->hapSecC[k], m, &b, &lo);
                drive += b * p->hapSecGain[k];
            }
            if (hapticSynth > 0) {
                double o, ol;
                svfTick(&p->hapOct, &p->hapOctC, m, &o, &ol);
                o *= p->hapOctC.k;
                double a = fabs(o);
                p->hapOctEnv += (a - p->hapOctEnv) * (a > p->hapOctEnv ? hapEnvAttack : hapEnvRelease) + 1e-20;
                /* Flip-flop with hysteresis: one state change per period of the octave = half its frequency. */
                double h = 0.1 * p->hapOctEnv;
                if (o < -h) p->hapArmed = 1;
                else if (o > h && p->hapArmed) { p->hapFlip = -p->hapFlip; p->hapArmed = 0; }
                double sub = svfLow(&p->hapLow2, &p->hapLowB, svfLow(&p->hapLow1, &p->hapLowA, p->hapFlip * p->hapOctEnv));
                drive += hapticSynth * 1.2 * sub;
            }
            if (hapticPunch > 0) {
                /* Short-term vs long-term power of the band: about 1 for a held note (the threshold swallows the
                 * ripple of a slow wave), far above at an onset. */
                double e = drive * drive;
                p->hapFast += (e - p->hapFast) * hapFastCoef + 1e-20; /* symmetric: tracking peaks read a held note as hits */
                p->hapSlow += (e - p->hapSlow) * hapSlowCoef + 1e-20;
                double t = (p->hapFast / (p->hapSlow + 1e-12) - 1.5) * 0.75;
                if (t < 0) t = 0;
                if (t > 2) t = 2;
                double target = (1 - hapticPunch) + hapticPunch * t;
                p->hapPunchGain += (target - p->hapPunchGain) * hapGainCoef;
                drive *= p->hapPunchGain;
            }
            double hap = drive * hapticGain, a = fabs(hap);
            p->hapLimEnv += (a - p->hapLimEnv) * (a > p->hapLimEnv ? hapLimAttack : hapLimRelease) + 1e-20;
            if (p->hapLimEnv > HAP_CEILING) hap *= HAP_CEILING / p->hapLimEnv;
            l += (float)hap;
            r += (float)hap;
        }

        if (exciterGain > 0) {
            /* Per channel (keeps the stereo image): treble above the corner -> full-wave rectifier (its octave)
             * -> above 1.4x the corner and below 18 kHz -> added back. */
            float *ch[2] = {&l, &r};
            for (int c = 0; c < 2; c++) {
                double x = *ch[c];
                double band = svfHigh(&p->exB2[c], &p->exBandB, svfHigh(&p->exB1[c], &p->exBandA, x));
                double h = fabs(band);
                h = svfHigh(&p->exH2[c], &p->exHarmB, svfHigh(&p->exH1[c], &p->exHarmA, h));
                h = svfLow(&p->exT[c], &p->exTop, h);
                *ch[c] = (float)(x + exciterGain * h);
            }
        }

        float pre = boost;
        if (night > 0) {
            /* One-pole mean square of the input (before any gain); the offset keeps it out of denormals. */
            p->meanSquare += (((double)l * l + (double)r * r) * 0.5 - p->meanSquare) * rmsCoef + 1e-20;
            double target = nightTargetDb(night, p->meanSquare * preGain2);
            double c = target < p->nightGainDb ? attackCoef : releaseCoef;
            p->nightGainDb += (target - p->nightGainDb) * c;
            pre *= (float)pow(10.0, p->nightGainDb / 20.0);
        }
        l *= pre;
        r *= pre;

        /* Required gain for this sample, then the minimum over the last L samples (monotonic deque). */
        float peak = absf(l) > absf(r) ? absf(l) : absf(r);
        float need = peak > ceiling ? ceiling / peak : 1.0f;
        int64_t n = p->n;
        while (p->dqTail != p->dqHead && p->dqValue[(p->dqTail - 1) & (RING - 1)] >= need)
            p->dqTail = (p->dqTail - 1) & (RING - 1);
        p->dqIndex[p->dqTail] = n;
        p->dqValue[p->dqTail] = need;
        p->dqTail = (p->dqTail + 1) & (RING - 1);
        while (p->dqIndex[p->dqHead] <= n - L) p->dqHead = (p->dqHead + 1) & (RING - 1);
        float held = p->dqValue[p->dqHead];

        /* Moving average over L of the held minimum: a smooth ramp that is never above what any sample needs. */
        int bi = (int)(n % L);
        p->boxSum += held - p->box[bi];
        p->box[bi] = held;
        if ((n & 0xFFFF) == 0xFFFF) { /* refresh the running sum now and then (rounding drift) */
            double s = 0;
            for (int k = 0; k < L; k++) s += p->box[k];
            p->boxSum = s;
        }
        float smooth = (float)(p->boxSum / L);
        if (smooth < p->gain) p->gain = smooth;
        else p->gain += (smooth - p->gain) * limiterRelease;
        if (p->gain > smooth) p->gain = smooth;

        /* Delay line. */
        int w = (int)(n & (RING - 1));
        p->delayL[w] = l;
        p->delayR[w] = r;
        int rd = (int)((n - D) & (RING - 1));
        float yl = p->delayL[rd] * p->gain, yr = p->delayR[rd] * p->gain;
        /* Last line of defence against rounding: never above the ceiling. */
        if (yl > ceiling) yl = ceiling; else if (yl < -ceiling) yl = -ceiling;
        if (yr > ceiling) yr = ceiling; else if (yr < -ceiling) yr = -ceiling;
        outL[i] = yl;
        outR[i] = yr;
        p->n = n + 1;
    }
    _mm_setcsr(csr);
}

static void processReplacing(AEffect *fx, float **in, float **out, int32_t frames)
{
    Plugin *p = self(fx);
    processBlock(p, in[0], in[1], out[0], out[1], frames);
}

static void processAccumulating(AEffect *fx, float **in, float **out, int32_t frames)
{
    /* Legacy hosts: add to the output. Process in chunks through a scratch buffer. */
    Plugin *p = self(fx);
    float tl[256], tr[256];
    for (int32_t done = 0; done < frames;) {
        int32_t m = frames - done < 256 ? frames - done : 256;
        processBlock(p, in[0] + done, in[1] + done, tl, tr, m);
        for (int32_t i = 0; i < m; i++) {
            out[0][done + i] += tl[i];
            out[1][done + i] += tr[i];
        }
        done += m;
    }
}

static void processDouble(AEffect *fx, double **in, double **out, int32_t frames)
{
    Plugin *p = self(fx);
    float il[256], ir[256], ol[256], orr[256];
    for (int32_t done = 0; done < frames;) {
        int32_t m = frames - done < 256 ? frames - done : 256;
        for (int32_t i = 0; i < m; i++) {
            il[i] = (float)in[0][done + i];
            ir[i] = (float)in[1][done + i];
        }
        processBlock(p, il, ir, ol, orr, m);
        for (int32_t i = 0; i < m; i++) {
            out[0][done + i] = ol[i];
            out[1][done + i] = orr[i];
        }
        done += m;
    }
}

static float clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

static void setParameter(AEffect *fx, int32_t index, float value)
{
    if (index >= 0 && index < NumParams) self(fx)->params[index] = clamp01(value);
}

static float getParameter(AEffect *fx, int32_t index)
{
    return index >= 0 && index < NumParams ? self(fx)->params[index] : 0;
}

static void copyString(void *dst, const char *src, size_t max)
{
    char *d = (char *)dst;
    size_t i = 0;
    for (; src[i] && i + 1 < max; i++) d[i] = src[i];
    d[i] = 0;
}

/* Locale-independent formatting of a value 0..100 with one decimal. */
static void formatNumber(char *dst, double v)
{
    if (v < 0) v = 0;
    int tenths = (int)lround(v * 10);
    int whole = tenths / 10, frac = tenths % 10;
    char buf[16];
    int k = 0;
    char rev[8];
    int m = 0;
    do { rev[m++] = (char)('0' + whole % 10); whole /= 10; } while (whole && m < 7);
    while (m) buf[k++] = rev[--m];
    buf[k++] = '.';
    buf[k++] = (char)('0' + frac);
    buf[k] = 0;
    copyString(dst, buf, 8);
}

/* Chunk: "Boost=0.5;Night=0.25;Bass=0.4;..." (values 0..1, '.' decimal, any order, missing ones stay as they are). */
static double parseNumber(const char **s)
{
    double v = 0, scale = 0;
    for (; **s; (*s)++) {
        char c = **s;
        if (c >= '0' && c <= '9') {
            if (scale == 0) v = v * 10 + (c - '0');
            else { v += (c - '0') * scale; scale /= 10; }
        } else if ((c == '.' || c == ',') && scale == 0) scale = 0.1;
        else break;
    }
    return v;
}

static void setChunk(Plugin *p, const char *data, size_t size)
{
    char text[512];
    size_t len = size < sizeof text - 1 ? size : sizeof text - 1;
    memcpy(text, data, len);
    text[len] = 0;
    for (const char *s = text; *s;) {
        for (int k = 0; k < NumParams; k++) {
            size_t nl = strlen(ParamNames[k]);
            if (strncmp(s, ParamNames[k], nl) == 0 && s[nl] == '=') {
                s += nl + 1;
                p->params[k] = clamp01((float)parseNumber(&s));
                break;
            }
        }
        while (*s && *s != ';') s++;
        if (*s == ';') s++;
    }
}

static int32_t getChunk(Plugin *p, void **data)
{
    char *c = p->chunk;
    size_t at = 0;
    for (int k = 0; k < NumParams; k++) {
        if (k) c[at++] = ';';
        for (const char *s = ParamNames[k]; *s;) c[at++] = *s++;
        c[at++] = '=';
        int thousandths = (int)lround(p->params[k] * 1000); /* 0..1000 -> "0.000".."1.000" */
        c[at++] = (char)('0' + thousandths / 1000);
        c[at++] = '.';
        c[at++] = (char)('0' + thousandths / 100 % 10);
        c[at++] = (char)('0' + thousandths / 10 % 10);
        c[at++] = (char)('0' + thousandths % 10);
    }
    c[at] = 0;
    *data = c;
    return (int32_t)at;
}

static intptr_t dispatcher(AEffect *fx, int32_t op, int32_t index, intptr_t value, void *ptr, float opt)
{
    Plugin *p = self(fx);
    switch (op) {
    case OpOpen: return 0;
    case OpClose: free(p); return 1;
    case OpSetSampleRate:
        if (opt > 1000) { p->fs = opt; reset(p); }
        return 0;
    case OpMainsChanged:
        if (value) reset(p);
        return 0;
    case OpGetParamName:
        if (index >= 0 && index < NumParams) copyString(ptr, ParamNames[index], 8);
        return 0;
    case OpGetParamLabel:
        if (index == ParamBoost || index == ParamBass || index == ParamPre) copyString(ptr, "dB", 8);
        else if (index == ParamBassFreq || index == ParamVirtualFreq || index == ParamExciterFreq || index == ParamHapticFreq
                 || index == ParamHapticLow || index == ParamHapticHigh) copyString(ptr, "Hz", 8);
        else if (index >= 0 && index < NumParams) copyString(ptr, "%", 8);
        return 0;
    case OpGetParamDisplay:
        if (index == ParamBoost) formatNumber(ptr, p->params[index] * MAX_BOOST_DB);
        else if (index == ParamBass) formatNumber(ptr, p->params[index] * MAX_BASS_DB);
        else if (index == ParamPre) formatNumber(ptr, p->params[index] * MAX_PRE_DB);
        else if (index == ParamBassFreq || index == ParamVirtualFreq) formatNumber(ptr, frequencyOf(p->params[index]));
        else if (index == ParamExciterFreq) formatNumber(ptr, exciterFrequencyOf(p->params[index]));
        else if (index == ParamHapticFreq || index == ParamHapticLow || index == ParamHapticHigh)
            formatNumber(ptr, hapticFrequencyOf(p->params[index]));
        else if (index >= 0 && index < NumParams) formatNumber(ptr, p->params[index] * 100);
        return 0;
    case OpCanBeAutomated: return 1;
    case OpGetChunk: return getChunk(p, (void **)ptr);
    case OpSetChunk:
        if (ptr && value > 0) setChunk(p, (const char *)ptr, (size_t)value);
        return 0;
    case OpGetPlugCategory: return 1; /* effect */
    case OpGetEffectName: copyString(ptr, "Lamek EQ DSP", 32); return 1;
    case OpGetProductString: copyString(ptr, "Lamek EQ DSP", 64); return 1;
    case OpGetVendorString: copyString(ptr, "Lamek EQ", 64); return 1;
    case OpGetVendorVersion: return 1300;
    case OpGetVstVersion: return 2400;
    case OpGetTailSize: return p->lookahead;
    case OpCanDo: return 0;
    default: return 0;
    }
}

__declspec(dllexport) AEffect *VSTPluginMain(HostCallback host)
{
    if (!host) return NULL;
    Plugin *p = (Plugin *)calloc(1, sizeof(Plugin));
    if (!p) return NULL;
    p->host = host;
    p->fs = 48000;
    AEffect *fx = &p->fx;
    fx->magic = MAGIC;
    fx->dispatcher = dispatcher;
    fx->process = processAccumulating;
    fx->setParameter = setParameter;
    fx->getParameter = getParameter;
    fx->numPrograms = 1;
    fx->numParams = NumParams;
    fx->numInputs = 2;
    fx->numOutputs = 2;
    fx->flags = FlagCanReplacing | FlagProgramChunks | FlagCanDoubleReplacing;
    fx->ioRatio = 1;
    fx->object = p;
    fx->uniqueID = FOURCC('L', 'E', 'Q', 'd');
    fx->version = 1300;
    fx->processReplacing = processReplacing;
    fx->processDoubleReplacing = processDouble;
    reset(p);
    return fx;
}
