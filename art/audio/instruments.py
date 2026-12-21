"""Sampled instruments for the score. SoundCraft has a synthesiser and a sampler but no acoustic
instruments, so each one is synthesised here, one file per zone, and played by its Sampler.

An instrument is (zones, sampler settings). A zone is (root note, lowest note, highest note, stereo or
mono samples). build() writes them to art/audio/samples as 24-bit FLAC.
"""
import zlib
from pathlib import Path

import numpy as np
import soundfile

from dsp import *

RATE = 48000
FOLDER = Path(__file__).parent / 'samples'
INSTRUMENTS = {}


def hz(note):
    return 440 * 2 ** ((note - 69) / 12)


def instrument(name, zones, **sampler):
    """zones: (root, low, high) in MIDI notes, or None for a drum that is always played at note 60.
    sampler: settings of SoundCraft's Sampler. With loop_mode=1 a held note repeats the sample from
    loop_start (percent) to its end, and render() makes that part join up."""
    def register(build):
        INSTRUMENTS[name] = (zones or [(60, 60, 60)], sampler, build)
        return build
    return register


def body(x, *peaks):
    for freq, q, gain in peaks: x = peak(x, freq, q, gain, RATE)
    return x


def spread(rng, voices, seconds, pan=1.):
    """Mix (n,) voices across the stereo field with small delays, like players sitting apart."""
    out = np.zeros((frames(seconds, RATE), 2))
    for k, v in enumerate(voices):
        x = pan * (2 * (k + .5) / len(voices) - 1)
        a = (x + 1) * np.pi / 4
        late = frames(rng.uniform(0, .022), RATE)
        v = np.r_[np.zeros(late), v][: len(out)]
        out[: len(v), 0] += v * np.cos(a)
        out[: len(v), 1] += v * np.sin(a)
    return out / np.sqrt(len(voices))


# ---- plucked -----------------------------------------------------------------------------------
@instrument('harp', [(40, 24, 45), (50, 46, 54), (58, 55, 62), (66, 63, 70), (74, 71, 79), (84, 80, 98)], attack=1, release=900, velocity=80)
def _(rng, note):
    f = hz(note)
    n = 5.
    # Two strings a hair apart, a soft fingertip, a wooden box.
    x = pluck(rng, f, n, .32, 4.5 * (220 / f) ** .3, .31, RATE) + .6 * pluck(rng, f * 1.0009, n, .22, 3.6 * (220 / f) ** .3, .24, RATE)
    x = body(x, (190, 1.1, 3), (430, 1.4, 2.5), (3200, .9, -4))
    return x + .05 * modes(n, [(175, .16, 1), (310, .1, .6)], sr=RATE) * np.abs(x).max()


@instrument('dulcimer', [(43, 30, 48), (53, 49, 57), (62, 58, 66), (71, 67, 75), (80, 76, 92)], attack=.5, release=260, velocity=85)
def _(rng, note):
    f = hz(note)
    n = 2.6
    x = sum(pluck(rng, f * d, n, .82, 1.7 * (220 / f) ** .25, .11, RATE) for d in (1., 1.0014, .9988))
    x = body(x, (520, 1.2, 3), (2400, 1, 2))
    return x + .16 * click(rng, .04, 1500, 6000, .012, RATE).max() * np.pad(click(rng, .04, 1500, 6000, .012, RATE), (0, frames(n, RATE) - frames(.04, RATE)))


@instrument('kalimba', [(62, 48, 66), (71, 67, 75), (80, 76, 96)], attack=.5, release=700, velocity=75)
def _(rng, note):
    f = hz(note)
    x = modes(3., [(f, 1.9, 1), (f * 2.0, .5, .1), (f * 5.4, .22, .24), (f * 8.9, .09, .12)], sr=RATE)
    return x + .12 * modes(3., [(210, .09, 1), (480, .05, .8)], sr=RATE) + .1 * np.pad(click(rng, .03, 900, 3500, .01, RATE), (0, frames(3, RATE) - frames(.03, RATE)))


@instrument('crystal', [(74, 60, 79), (84, 80, 88), (93, 89, 104)], attack=1, release=2500, velocity=70)
def _(rng, note):
    f = hz(note)
    n = 6.
    x = modes(n, [(f, 5.5, 1), (f * 1.0017, 5., .7), (f * 2.76, 2.4, .3), (f * 5.4, 1.2, .16), (f * 8.93, .5, .07)], sr=RATE)
    side = modes(n, [(f * .9988, 5.2, 1), (f * 2.754, 2.3, .3), (f * 5.42, 1.1, .16)], sr=RATE)
    return np.stack([x + .35 * side, .55 * x + side], 1)


# ---- blown -------------------------------------------------------------------------------------
@instrument('whistle', [(65, 55, 68), (72, 69, 75), (79, 76, 82), (86, 83, 96)], attack=18, release=170, velocity=45, loop_mode=1, loop_start=36)
def _(rng, note):
    f = hz(note)
    n = 7.
    t = clock(n, RATE)
    depth = .0055 * np.clip((t - .35) / .5, 0, 1)
    swing = np.sin(phase(5.1 + .35 * wander(rng, n, 1.5, RATE), RATE))
    pitch = f * (1 - .018 * np.exp(-t / .03)) * (1 + depth * swing + .0016 * wander(rng, n, 5, RATE))
    p = phase(pitch, RATE)
    glow = .85 + .15 * swing * np.clip((t - .35) / .5, 0, 1)
    x = np.sin(p) + .3 * glow * np.sin(2 * p) + .13 * glow * np.sin(3 * p) + .05 * np.sin(4 * p) + .02 * np.sin(5 * p)
    air = noise(rng, n, -.5, RATE)
    breath = sweep(air, pitch, .16, RATE) * 1.1 + bandpass(air, 1800, 7000, 1, RATE) * .1
    chiff = np.exp(-t / .035)
    return (x * (.9 + .06 * wander(rng, n, 3, RATE)) * np.minimum(1, t / .05) + breath * (.8 + 3. * chiff)) * .5


def horns(rng, note, n, attack, bright, players=4):
    f = hz(note)
    t = clock(n, RATE)
    voices = []
    for _ in range(players):
        pitch = f * 2 ** (rng.uniform(-6, 6) / 1200) * (1 - .012 * np.exp(-t / .04)) * (1 + .0012 * wander(rng, n, 4, RATE))
        p = phase(pitch, RATE)
        swell = (1 - np.exp(-t / attack)) * (.92 + .08 * wander(rng, n, 2, RATE))
        x = np.zeros(len(t))
        for k in range(1, int(min(28, 9000 / f)) + 1):
            # Brass brightens as it gets louder: high partials arrive late.
            x += k ** -.75 * np.exp(-k * f / (bright * (.35 + .65 * swell))) * np.sin(k * p + rng.uniform(0, .6)) * swell ** (1 + .12 * k)
        voices.append(x)
    return body(spread(rng, voices, n, .55), (480, 1., 3), (1100, 1.3, 2), (260, 1, 1.5))


@instrument('horn', [(43, 28, 48), (53, 49, 57), (62, 58, 65), (69, 66, 82)], attack=8, release=320, velocity=65, loop_mode=1, loop_start=36)
def _(rng, note):
    return horns(rng, note, 6.5, .055, 1500)


@instrument('brass', [(36, 24, 41), (46, 42, 50), (55, 51, 60), (65, 61, 76)], attack=2, release=200, velocity=70, loop_mode=1, loop_start=36)
def _(rng, note):
    return np.tanh(horns(rng, note, 4.5, .022, 3200, 5) * .5) * 2


# ---- bowed and sung ----------------------------------------------------------------------------
def bowed(rng, note, n, players, bright, vibrato, attack):
    f = hz(note)
    t = clock(n, RATE)
    voices = []
    for _ in range(players):
        rate, depth = rng.uniform(4.8, 6.2), vibrato * rng.uniform(.6, 1.3)
        pitch = f * 2 ** ((rng.normal(0, 5) + 4 * wander(rng, n, .8, RATE)) / 1200) * (1 + depth * np.sin(TAU * rate * t + rng.uniform(0, 6)) * np.clip(t / .5, 0, 1))
        x = saw(pitch, RATE, 11000) * (1 - np.exp(-t / (attack * rng.uniform(.7, 1.4)))) * (.9 + .1 * wander(rng, n, 5, RATE))
        voices.append(x + .05 * bandpass(noise(rng, n, 0, RATE), 1500, 6000, 1, RATE))
    x = spread(rng, voices, n)
    x = lowpass(x, bright, 1, RATE)
    return body(x, (290, 1.4, 3), (480, 1.8, 2), (1050, 1.2, -3), (2600, 1.4, 2.5))


@instrument('strings', [(36, 24, 41), (46, 42, 50), (54, 51, 57), (61, 58, 64), (68, 65, 71), (76, 72, 80), (85, 81, 96)], attack=90, release=750, velocity=55, loop_mode=1, loop_start=32)
def _(rng, note):
    return bowed(rng, note, 9., 10, 3800, .0035, .16)


@instrument('spiccato', [(38, 26, 44), (50, 45, 56), (62, 57, 68), (74, 69, 88)], attack=.5, release=130, velocity=85)
def _(rng, note):
    x = bowed(rng, note, .9, 8, 5600, .0, .012)
    return x * decay(.9, .62, .006, RATE)[:, None]


@instrument('choir', [(48, 36, 52), (57, 53, 61), (66, 62, 70), (75, 71, 86)], attack=160, release=1100, velocity=50, loop_mode=1, loop_start=32)
def _(rng, note):
    f = hz(note)
    n = 9.
    t = clock(n, RATE)
    low = note < 60
    # An open "ah" leaning to "oh"; men below middle C, women above.
    vowel = ((560, 80, 1), (900, 90, .7), (2450, 130, .28), (2900, 150, .2)) if low else ((700, 90, 1), (1120, 100, .65), (2750, 150, .28), (3600, 180, .16))
    voices = []
    for _ in range(9):
        scale = rng.uniform(.95, 1.06)
        pitch = f * 2 ** ((rng.normal(0, 8) + 6 * wander(rng, n, .9, RATE)) / 1200) * (1 + .006 * rng.uniform(.5, 1.2) * np.sin(TAU * rng.uniform(4.9, 6.1) * t + rng.uniform(0, 6)))
        source = lowpass(saw(pitch, RATE, 8000), 900, 1, RATE) * (1 - np.exp(-t / rng.uniform(.12, .3))) + .05 * noise(rng, n, -1, RATE)
        voices.append(formants(source, *((a * scale, b, g) for a, b, g in vowel), sr=RATE) + .12 * source)
    return spread(rng, voices, n)


@instrument('drone', [(38, 24, 50)], attack=400, release=2500, velocity=40, loop_mode=1, loop_start=25)
def _(rng, note):
    # A bowed hollow log: slowly turning overtones.
    f = hz(note)
    n = 16.
    sides = []
    for _ in range(2):
        x = np.zeros(frames(n, RATE))
        for k in range(1, 13):
            x += k ** -1.05 * (.55 + .45 * wander(rng, n, .35, RATE)) * np.sin(phase(np.full(len(x), f * k * 2 ** (rng.uniform(-3, 3) / 1200)), RATE) + rng.uniform(0, 6))
        sides.append(x + .25 * sweep(noise(rng, n, -1, RATE), f * 4 * 2 ** (.4 * wander(rng, n, .4, RATE)), .4, RATE))
    return np.stack(sides, 1)


# ---- struck ------------------------------------------------------------------------------------
def skin(rng, high, low, t60, n, slap, slap_low, slap_high, bend=.03):
    t = clock(n, RATE)
    f = low + (high - low) * np.exp(-t / bend)
    x = np.sin(phase(f, RATE)) * decay(n, t60, .002, RATE)
    for ratio, level in ((1.59, .42), (2.14, .26), (2.65, .17), (3.5, .1)):
        x += level * np.sin(phase(f * ratio, RATE) + rng.uniform(0, 6)) * decay(n, t60 * .55 / ratio ** .5, .001, RATE)
    hit = np.pad(click(rng, .12, slap_low, slap_high, .035, RATE), (0, max(0, frames(n, RATE) - frames(.12, RATE))))[: frames(n, RATE)]
    return x + slap * hit


@instrument('taiko', None, play_mode=1, velocity=80)
def _(rng, note):
    x = drive(skin(rng, 118, 58, 1.5, 2.6, .7, 180, 1600, .045), 1.6)
    return np.stack([x, np.roll(x, 31)], 1)


@instrument('tomlow', None, play_mode=1, velocity=85)
def _(rng, note):
    return drive(skin(rng, 170, 98, .75, 1.4, .6, 300, 2600), 1.4)


@instrument('frame', None, play_mode=1, velocity=85)
def _(rng, note):
    return skin(rng, 150, 92, .5, 1., .35, 200, 1500, .02)


@instrument('tek', None, play_mode=1, velocity=90)
def _(rng, note):
    return skin(rng, 520, 390, .13, .4, 1.1, 1200, 6500, .008)


@instrument('shaker', None, play_mode=1, velocity=95)
def _(rng, note):
    return highpass(noise(rng, .16, 0, RATE), 4500, 2, RATE) * hump(.16, .3, 1.6, RATE) + .5 * grains(rng, .16, 420, 4500, 10000, (.001, .002), sr=RATE)


@instrument('rim', None, play_mode=1, velocity=90)
def _(rng, note):
    return modes(.25, [(780, .06, 1), (1620, .045, .7), (2850, .03, .4)], sr=RATE) + .7 * click(rng, .25, 1500, 7000, .012, RATE)


@instrument('anvil', None, play_mode=1, velocity=80)
def _(rng, note):
    x = modes(1.6, [(610, .9, .6), (1240, 1.1, .8), (1985, .9, .8), (3110, .7, .6), (4620, .5, .4), (6350, .35, .25)], rng, .01, RATE)
    return x + .6 * np.pad(click(rng, .05, 2000, 9000, .01, RATE), (0, frames(1.6, RATE) - frames(.05, RATE)))


@instrument('boom', None, play_mode=1, velocity=70)
def _(rng, note):
    x = thump(3.2, 92, 37, 2.4, .09, RATE) + .35 * thump(3.2, 184, 74, 1., .06, RATE) + .4 * np.pad(click(rng, .3, 120, 900, .16, RATE), (0, frames(3.2, RATE) - frames(.3, RATE)))
    return drive(x, 1.5)


def metal_wash(rng, n):
    """Cymbal: a dense cloud of high partials under filtered noise."""
    t = clock(n, RATE)
    x = sum(rng.uniform(.3, 1) * np.sin(TAU * f * t + rng.uniform(0, 6)) for f in np.exp(rng.uniform(np.log(420), np.log(9500), 90))) * .035
    return highpass(x + noise(rng, n, -.6, RATE) * .7, 900, 2, RATE)


@instrument('crash', None, play_mode=1, velocity=80)
def _(rng, note):
    return np.stack([metal_wash(rng, 3.4) * decay(3.4, 3., .002, RATE) for _ in range(2)], 1)


@instrument('swell', None, play_mode=1, velocity=60)
def _(rng, note):
    # Mallets on a cymbal: grows for three seconds, then breaks off. Start it three seconds before the downbeat.
    rise = curve(4., (0, 0), (1.2, .05), (2.4, .35), (3., 1), (3.25, .35), (4., 0), sr=RATE)
    return np.stack([metal_wash(rng, 4.) * rise for _ in range(2)], 1)


@instrument('gust', None, play_mode=1, velocity=60)
def _(rng, note):
    # The wind itself, tuned to D and A. Peaks after 1.6 s.
    n = 4.2
    env = curve(n, (0, 0), (1.6, 1), (n, 0), sr=RATE) ** 1.6
    sides = []
    for _ in range(2):
        air = noise(rng, n, -.5, RATE)
        f = curve(n, (0, .5), (1.6, 1), (n, .6), sr=RATE, log=True)
        sides.append((sweep(air, 1500 * f, .55, RATE) * .8 + sweep(air, np.full(len(air), hz(74)), .035, RATE) * 1.6 + sweep(air, np.full(len(air), hz(81)), .035, RATE) * 1.3) * env)
    return np.stack(sides, 1)


# ---- files -------------------------------------------------------------------------------------
def sample_path(name, root):
    return FOLDER / f'{name}_{root}.flac'


def render(name, root):
    _, sampler, build = INSTRUMENTS[name]
    x = build(np.random.default_rng(zlib.crc32(f'{name}{root}'.encode())), root)
    x = highpass(x, 24, 2, RATE)
    one_shot = sampler.get('play_mode') == 1
    # Zones of one instrument must match: held notes by loudness, struck ones by their loudest moment.
    x = x * db(-18. - punch(x, RATE))
    top = np.abs(x).max()
    if top > .97: x *= .97 / top
    if sampler.get('loop_mode'):
        # Blend what comes before the loop into its end, so that the jump back continues that sound.
        first = round(len(x) * sampler['loop_start'] / 100)
        n = min(first - frames(.4, RATE), frames(1.5, RATE))
        blend = np.linspace(0, np.pi / 2, n).reshape((-1,) + (1,) * (x.ndim - 1))
        x[-n:] = x[-n:] * np.cos(blend) + x[first - n:first] * np.sin(blend)
        x = fade(x, .0003, 0, RATE)
    else:
        x = fade(x, .0003, .05 if one_shot else .2, RATE)
    soundfile.write(sample_path(name, root), x, RATE, subtype='PCM_24')
    return f'{name}_{root}: {len(x) / RATE:.1f} s, {punch(x, RATE):.1f} LUFS, peak {20 * np.log10(np.abs(x).max()):.1f} dB'


def build_all(pool, names=None):
    FOLDER.mkdir(exist_ok=True)
    jobs = [(n, zone[0]) for n, (zones, _, _) in INSTRUMENTS.items() if names is None or n in names for zone in zones]
    return pool.map(render, *zip(*jobs))
