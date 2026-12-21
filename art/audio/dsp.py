"""Synthesis helpers shared by build_sfx.py and instruments.py.

Signals are float arrays, mono (n,) or stereo (n, 2). Times are seconds, levels are linear unless
a name ends in _db. Everything random comes from the generator passed in, so builds repeat exactly.
"""
import struct
from pathlib import Path

import numpy as np
from scipy import signal

SR = 44100
TAU = 2 * np.pi


def db(x):
    return 10 ** (x / 20)


def frames(seconds, sr=SR):
    return int(round(seconds * sr))


def clock(seconds, sr=SR):
    return np.arange(frames(seconds, sr)) / sr


# ---- envelopes ---------------------------------------------------------------------------------
def curve(seconds, *points, sr=SR, log=False):
    """Line through (time, value) points. log=True interpolates pitches and cutoffs evenly by ear."""
    t, v = zip(*points)
    if log:
        return np.exp(np.interp(clock(seconds, sr), t, np.log(np.maximum(v, 1e-9))))
    return np.interp(clock(seconds, sr), t, v)


def decay(seconds, t60, attack=.001, sr=SR):
    """Fast rise, exponential fall that is 60 dB down after t60."""
    t = clock(seconds, sr)
    return np.minimum(1, t / max(attack, 1e-5)) * 10 ** (-3 * np.maximum(0, t - attack) / t60)


def hump(seconds, peak=.5, sharp=2., sr=SR):
    """Smooth swell with its maximum at the fraction peak: whooshes and breaths."""
    x = np.linspace(0, 1, frames(seconds, sr))
    warped = np.where(x < peak, .5 * x / peak, .5 + .5 * (x - peak) / (1 - peak))
    return np.sin(np.pi * warped) ** sharp


def fade(x, start=.002, end=.01, sr=SR):
    x = np.array(x, float)
    a, b = min(frames(start, sr), len(x)), min(frames(end, sr), len(x))
    shape = (slice(None),) + (None,) * (x.ndim - 1)
    if a: x[:a] *= np.sin(np.linspace(0, np.pi / 2, a))[shape] ** 2
    if b: x[-b:] *= np.cos(np.linspace(0, np.pi / 2, b))[shape] ** 2
    return x


# ---- sources -----------------------------------------------------------------------------------
def noise(rng, seconds, tilt=0., sr=SR):
    """White noise with a spectral slope of tilt dB per octave (-3 pink, -6 brown), rms 0.25 or so."""
    n = frames(seconds, sr)
    x = rng.standard_normal(n)
    if tilt:
        spec = np.fft.rfft(x)
        f = np.maximum(np.fft.rfftfreq(n, 1 / sr), 20)
        x = np.fft.irfft(spec * (f / 1000) ** (tilt / 6.02), n)
    return .25 * x / max(1e-9, np.sqrt(np.mean(x ** 2)))


def phase(freq, sr=SR):
    return TAU * np.cumsum(freq) / sr


def tone(freq, sr=SR):
    return np.sin(phase(freq, sr))


def saw(freq, sr=SR, top=16000):
    """Band-limited sawtooth of a frequency curve."""
    freq = np.asarray(freq, float)
    p = phase(freq, sr)
    out = np.zeros(len(freq))
    for k in range(1, int(top / freq.min()) + 1):
        out += np.sin(k * p) / k * np.clip((top - k * freq) / 1500, 0, 1)
    return .6 * out


def wander(rng, seconds, rate, sr=SR):
    """Slow random motion around 0, roughly -1..1, changing about rate times a second."""
    knots = max(4, int(seconds * rate) + 4)
    smooth = signal.resample(rng.uniform(-1, 1, knots), knots * 32)
    return np.interp(np.linspace(0, 1, frames(seconds, sr)), np.linspace(0, 1, len(smooth)), smooth)


# ---- filters -----------------------------------------------------------------------------------
def _sos(kind, freq, order, sr):
    return signal.butter(order, np.clip(np.asarray(freq, float), 10, sr * .49), kind, fs=sr, output='sos')


def lowpass(x, freq, order=2, sr=SR):
    return signal.sosfilt(_sos('low', freq, order, sr), x, axis=0)


def highpass(x, freq, order=2, sr=SR):
    return signal.sosfilt(_sos('high', freq, order, sr), x, axis=0)


def bandpass(x, low, high, order=2, sr=SR):
    return signal.sosfilt(_sos('band', (low, high), order, sr), x, axis=0)


def peak(x, freq, q, gain_db, sr=SR):
    """Bell equaliser."""
    a, w = 10 ** (gain_db / 40), TAU * freq / sr
    alpha = np.sin(w) / (2 * q)
    b = np.array([1 + alpha * a, -2 * np.cos(w), 1 - alpha * a])
    d = np.array([1 + alpha / a, -2 * np.cos(w), 1 - alpha / a])
    return signal.lfilter(b / d[0], d / d[0], x, axis=0)


def shape(x, gain, size=1024, sr=SR):
    """Filter that moves in time: gain(f, t) gives the response for grids of Hz and seconds."""
    hop = size // 4
    f, t, spec = signal.stft(np.pad(x, (0, size)), sr, nperseg=size, noverlap=size - hop)
    _, y = signal.istft(spec * gain(f[:, None], np.maximum(0, t)[None, :]), sr, nperseg=size, noverlap=size - hop)
    return y[: len(x)]


def sweep(x, centre, octaves, sr=SR, size=1024):
    """Band around a moving centre. centre is a curve over the length of x, octaves is the half width."""
    grid = np.arange(len(x)) / sr
    def gain(f, t):
        c = np.interp(t, grid, centre)
        return np.exp(-.5 * (np.log2(np.maximum(f, 10) / c) / octaves) ** 2)
    return shape(x, gain, size, sr)


def formants(x, *bands, sr=SR):
    """Vocal tract: (frequency, bandwidth, gain) resonances side by side."""
    out = np.zeros_like(x)
    for freq, width, gain in bands:
        r = np.exp(-np.pi * width / sr)
        a = [1, -2 * r * np.cos(TAU * freq / sr), r * r]
        out += gain * signal.lfilter([(1 - r * r) / 2, 0, -(1 - r * r) / 2], a, x)   # unity at the peak, nothing at 0 Hz
    return out


def drive(x, amount):
    """Soft saturation. The peak stays near 1."""
    return np.tanh(x * amount) / np.tanh(amount)


# ---- struck things -----------------------------------------------------------------------------
def modes(seconds, partials, rng=None, scatter=0., sr=SR):
    """Ringing body: (frequency, t60, level) partials. scatter detunes them for variants."""
    t = clock(seconds, sr)
    out = np.zeros(len(t))
    for freq, t60, level in partials:
        start = 0.
        if rng is not None:
            freq *= 1 + scatter * rng.uniform(-1, 1)
            level *= 1 + 4 * scatter * rng.uniform(-1, 1)
            start = rng.uniform(0, TAU)
        if freq < sr * .47:
            out += level * np.sin(TAU * freq * t + start) * 10 ** (-3 * t / t60)
    return out * np.minimum(1, t / .0006)


def thump(seconds, high, low, t60, bend=.035, sr=SR):
    """Low body of an impact: a sine whose pitch drops from high to low."""
    t = clock(seconds, sr)
    return np.sin(phase(low + (high - low) * np.exp(-t / bend), sr)) * decay(seconds, t60, .0015, sr)


def click(rng, seconds, low, high, t60, sr=SR):
    return bandpass(noise(rng, seconds, 0, sr), low, high, 2, sr) * decay(seconds, t60, .0004, sr) * 4


def grains(rng, seconds, density, low, high, size=(.002, .012), level=lambda x: 1., sr=SR):
    """Many tiny ticks: gravel, straw, crackle, debris. density(x) is grains per second over 0..1."""
    out = np.zeros(frames(seconds, sr) + frames(.1, sr))
    t = 0.
    while t < seconds:
        x = t / seconds
        rate = density(x) if callable(density) else density
        t += rng.exponential(1 / max(rate, .5))
        if t >= seconds: break
        length = rng.uniform(*size)
        freq = np.exp(rng.uniform(np.log(low), np.log(high)))
        n = frames(length * 4, sr)
        k = np.arange(n) / sr
        grain = np.sin(TAU * freq * k + rng.uniform(0, 6)) * 10 ** (-3 * k / (length * 3))
        at = frames(t, sr)
        out[at:at + n] += (grain * level(t / seconds) * rng.uniform(.2, 1) ** 2)[: len(out) - at]
    return out[: frames(seconds, sr)]


def pluck(rng, freq, seconds, bright=.5, t60=3., pick=.18, sr=SR):
    """Plucked string (extended Karplus-Strong) with exact tuning."""
    period = sr / freq
    n = frames(seconds, sr)
    burst = rng.uniform(-1, 1, int(period) + 2)
    burst = lowpass(np.r_[burst, burst], 600 + 9000 * bright, 1, sr)[len(burst):]
    burst -= np.roll(burst, int(period * pick))   # the pick position cancels some harmonics
    burst -= burst.mean()
    x = np.zeros(n)
    x[: len(burst)] = burst
    # The loop is a delay line, a two-point average that dulls the string, and a fractional delay for the tuning.
    damp = .5 * (1 - min(.98, .35 + .6 * bright))
    whole = int(period - damp)
    frac = period - damp - whole
    fir = np.convolve([1 - damp, damp], [1 - frac, frac]) * 10 ** (-3 / (freq * t60))
    a = np.zeros(whole + len(fir))
    a[0] = 1
    a[whole:whole + len(fir)] = -fir
    return signal.lfilter([1], a, x)


# ---- voices ------------------------------------------------------------------------------------
def throat(rng, pitch, rough=.3, breath=.3, sr=SR):
    """Animal voice source: an unsteady pulse train with a subharmonic, plus breath."""
    seconds = len(pitch) / sr
    jitter = 1 + rough * (.07 * wander(rng, seconds, 38, sr) + .035 * wander(rng, seconds, 90, sr))
    f = pitch * jitter
    voice = saw(f, sr, 7000) + rough * .8 * saw(f * .5, sr, 5000)
    flutter = 1 - rough * .5 * (.5 + .5 * np.sin(phase(np.full(len(f), 23.) * jitter, sr)))
    return voice * flutter + breath * 2 * noise(rng, seconds, -3, sr)[: len(f)]


# ---- mixing ------------------------------------------------------------------------------------
def mix(*parts, seconds=None, sr=SR):
    """Sum of (start, level, signal) parts."""
    n = frames(seconds, sr) if seconds else max(frames(at, sr) + len(x) for at, _, x in parts)
    stereo = any(x.ndim == 2 for _, _, x in parts)
    out = np.zeros((n, 2) if stereo else n)
    for at, level, x in parts:
        i = frames(at, sr)
        x = x[: max(0, n - i)]
        out[i:i + len(x)] += level * (x[:, None] if stereo and x.ndim == 1 else x)
    return out


def room(rng, x, t60=.5, level=.15, bright=5000, sr=SR):
    """A short decaying tail that glues layers together."""
    tail = noise(rng, t60, 0, sr) * decay(t60, t60, .004, sr)
    tail = lowpass(tail, bright, 1, sr)
    tail /= np.sqrt(np.sum(tail ** 2))
    dry = np.r_[x, np.zeros(len(tail) - 1)]
    return dry + level * signal.fftconvolve(x, tail)


def seamless(x, overlap, sr=SR):
    """Turn a texture into a loop: the end is crossfaded into the beginning with equal power."""
    k = frames(overlap, sr)
    ramp = np.linspace(0, np.pi / 2, k)
    if x.ndim == 2: ramp = ramp[:, None]
    body = x[: len(x) - k].copy()
    body[:k] = body[:k] * np.sin(ramp) + x[len(x) - k:] * np.cos(ramp)
    return body


def trim(x, floor_db=-62, sr=SR):
    """Cut the inaudible tail."""
    level = np.abs(x) if x.ndim == 1 else np.abs(x).max(1)
    loud = np.nonzero(level > level.max() * db(floor_db))[0]
    return x[: min(len(x), loud[-1] + frames(.01, sr))]


# ---- measuring ---------------------------------------------------------------------------------
def k_weight(x, sr):
    """The BS.1770 filter that makes levels comparable by ear."""
    def biquad(b, a): return np.r_[b, a][None, :]
    f0, g, q = 1681.974450955533, 3.999843853973347, .7071752369554196
    k = np.tan(np.pi * f0 / sr); vh = 10 ** (g / 20); vb = vh ** .4996667741545416
    a0 = 1 + k / q + k * k
    shelf = biquad(np.array([vh + vb * k / q + k * k, 2 * (k * k - vh), vh - vb * k / q + k * k]) / a0,
                   np.array([1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]))
    f0, q = 38.13547087602444, .5003270373238773
    k = np.tan(np.pi * f0 / sr); a0 = 1 + k / q + k * k
    low = biquad(np.array([1., -2, 1]), np.array([1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]))
    return signal.sosfilt(np.vstack([shelf, low]), x, axis=0)


def blocks(x, sr, window):
    """Mean square of overlapping windows, summed over channels."""
    y = k_weight(x if x.ndim == 2 else x[:, None], sr) ** 2
    n, hop = frames(window, sr), max(1, frames(window, sr) // 4)
    if len(y) < n: y = np.pad(y, ((0, n - len(y)), (0, 0)))
    total = np.vstack([np.zeros((1, y.shape[1])), np.cumsum(y, 0)])
    starts = np.arange(0, len(y) - n + 1, hop)
    return ((total[starts + n] - total[starts]) / n).sum(1)


def loudness(x, sr=SR):
    """Integrated loudness in LUFS, gated as in BS.1770."""
    z = blocks(x, sr, .4)
    z = z[z > 10 ** ((-70 + .691) / 10)]
    if not len(z): return -99.
    z = z[z > .1 * z.mean()]
    return -.691 + 10 * np.log10(z.mean())


def presence(x, sr=SR):
    """Share of the energy above 300 Hz. Small speakers only play that part."""
    x = x if x.ndim == 1 else x.mean(1)
    power = np.abs(np.fft.rfft(x)) ** 2
    return power[np.fft.rfftfreq(len(x), 1 / sr) > 300].sum() / power.sum()


def punch(x, sr=SR):
    """Loudest tenth of a second in LUFS: how loud a short sound seems."""
    return -.691 + 10 * np.log10(max(1e-10, blocks(x, sr, .1).max()))


# ---- files -------------------------------------------------------------------------------------
def write_wav(path, x, sr=SR, loop=False):
    """16-bit WAV. Loops carry a 'smpl' chunk, which Godot's importer reads."""
    x = np.asarray(x)
    channels = 1 if x.ndim == 1 else x.shape[1]
    dither = np.random.default_rng(1).triangular(-1, 0, 1, x.shape) / 32768
    data = np.clip((x + dither) * 32767, -32768, 32767).astype('<i2').tobytes()
    fmt = struct.pack('<HHIIHH', 1, channels, sr, sr * channels * 2, channels * 2, 16)
    body = b'fmt ' + struct.pack('<I', len(fmt)) + fmt + b'data' + struct.pack('<I', len(data)) + data
    if loop:
        smpl = struct.pack('<9I', 0, 0, 10 ** 9 // sr, 60, 0, 0, 0, 1, 0) + struct.pack('<6I', 0, 0, 0, len(x) - 1, 0, 0)
        body += b'smpl' + struct.pack('<I', len(smpl)) + smpl
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_bytes(b'RIFF' + struct.pack('<I', len(body) + 4) + b'WAVE' + body)
