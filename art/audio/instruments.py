"""The SoundCraft instrument rack, one FLAC per key range.

Recorded zones in samples/ are source assets (see CREDITS.md). Synthesised
textures use the same sampler settings but can be rebuilt from their recipes.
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


def recorded(name, roots=None, **sampler):
    """Split pitched instruments halfway between samples. Drums have one key."""
    zones = [(60, 60, 60)]
    if roots:
        bounds = [0] + [(a + b) // 2 + 1 for a, b in zip(roots, roots[1:])] + [128]
        zones = [(root, lo, hi - 1) for root, lo, hi in zip(roots, bounds, bounds[1:])]
    INSTRUMENTS[name] = (zones, sampler, None)


recorded('harp', [40, 45, 50, 54, 58, 62, 66, 69, 74, 79, 84], attack=1, release=850, velocity=90)
recorded('piano', [43, 48, 55, 60, 67, 72, 79, 84], attack=1, release=1050, velocity=92)
recorded('crystal', [74, 84, 93], attack=3, release=1450, velocity=80)
recorded('spiccato', [38, 43, 50, 57, 62, 67, 74, 79], attack=1, release=140, velocity=95)
# The sustained recordings have crossfades into their final 65 percent.
recorded('strings', [36, 43, 46, 50, 54, 61, 68, 72, 76, 85], attack=55, release=480, velocity=72, loop_mode=1, loop_start=35)
recorded('whistle', [65, 69, 72, 76, 79, 82, 86], attack=12, release=145, velocity=68, loop_mode=1, loop_start=35)
recorded('horn', [43, 50, 53, 57, 62, 69], attack=14, release=235, velocity=78, loop_mode=1, loop_start=35)
recorded('brass', [36, 46, 50, 55, 65], attack=4, release=160, velocity=78, loop_mode=1, loop_start=35)
for drum in ('taiko', 'tomlow', 'frame', 'tek', 'shaker', 'crash'):
    recorded(drum, play_mode=1, velocity=92)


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
@instrument('dulcimer', [(43, 30, 48), (53, 49, 57), (62, 58, 66), (71, 67, 75), (80, 76, 92)], attack=.5, release=260, velocity=85)
def _(rng, note):
    f = hz(note)
    n = 2.6
    x = sum(pluck(rng, f * d, n, .82, 1.7 * (220 / f) ** .25, .11, RATE) for d in (1., 1.0014, .9988))
    x = peak(peak(x, 520, 1.2, 3, RATE), 2400, 1, 2, RATE)
    return x + .16 * click(rng, .04, 1500, 6000, .012, RATE).max() * np.pad(click(rng, .04, 1500, 6000, .012, RATE), (0, frames(n, RATE) - frames(.04, RATE)))


@instrument('kalimba', [(62, 48, 66), (71, 67, 75), (80, 76, 96)], attack=.5, release=700, velocity=75)
def _(rng, note):
    f = hz(note)
    x = modes(3., [(f, 1.9, 1), (f * 2.0, .5, .1), (f * 5.4, .22, .24), (f * 8.9, .09, .12)], sr=RATE)
    return x + .12 * modes(3., [(210, .09, 1), (480, .05, .8)], sr=RATE) + .1 * np.pad(click(rng, .03, 900, 3500, .01, RATE), (0, frames(3, RATE) - frames(.03, RATE)))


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
@instrument('churchbell', [(45, 24, 50), (57, 51, 61), (66, 62, 71), (78, 72, 100)], attack=.5, release=2600, velocity=80)
def _(rng, note):
    # Hum, prime, minor third, fifth and nominal of cast bronze; every partial beats a little with itself.
    f, n = hz(note), 7.
    long = (220 / f) ** .3
    partials = []
    for ratio, t60, level in ((.5, 9, .55), (1, 6.5, .8), (1.189, 5, .6), (1.5, 2.8, .25), (2, 4.2, .9), (2.52, 1.8, .3), (3.01, 1.9, .4), (4.17, 1.2, .3), (5.43, .7, .2), (6.8, .45, .13)):
        partials += [(f * ratio, t60 * long, level), (f * ratio * 1.0022, t60 * long * .9, level * .5)]
    return modes(n, partials, sr=RATE) + .5 * np.pad(click(rng, .05, 1200, 6500, .014, RATE), (0, frames(n, RATE) - frames(.05, RATE)))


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
    jobs = [(n, zone[0]) for n, (zones, _, synth) in INSTRUMENTS.items() if synth and (names is None or n in names) for zone in zones]
    return pool.map(render, *zip(*jobs)) if jobs else ()
