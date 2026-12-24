# /// script
# requires-python = ">=3.11"
# dependencies = ["numpy", "scipy", "soundfile>=0.13"]
# ///
"""Layers foley and synthesis into assets/audio/sfx. Run from anywhere:

    uv run art/audio/build_sfx.py                 all sounds
    uv run art/audio/build_sfx.py roar clang      only names containing one of the words

A sound with several takes is written as name_1.wav, name_2.wav and so on; the game picks one at
random without replacement. The build matches loudness within the peak limit. The in-game mix
lives in scripts/Audio/SoundBank.cs. Tuned sounds are in D, like the music.
"""
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor
from fractions import Fraction
from pathlib import Path

import numpy as np
import soundfile
from scipy.ndimage import maximum_filter1d, uniform_filter1d

sys.path.insert(0, str(Path(__file__).parent))
import instruments
from dsp import *

OUT = Path(__file__).resolve().parents[2] / 'assets/audio/sfx'
LOUDNESS, CEILING = -13., db(-1.)
SOUNDS = {}
D4, F4, G4, A4, C5, D5, E5, FS5, G5, A5, C6, D6, E6, FS6, A6, D7 = (
    440 * 2 ** (s / 12) for s in (-7, -4, -2, 0, 3, 5, 7, 9, 10, 12, 15, 17, 19, 21, 24, 29))


def sound(name, takes=1, loop=False):
    def register(build):
        SOUNDS[name] = (build, takes, loop)
        return build
    return register


# ---- shared materials --------------------------------------------------------------------------
def whoosh(rng, seconds, low, high, peak_at=.45, width=.75, sharp=2.2, tilt=-1.5):
    """Air rushing past a blade or a body."""
    centre = curve(seconds, (0, low), (seconds * peak_at, high), (seconds, low * .8), log=True)
    return sweep(noise(rng, seconds, tilt), centre, width) * hump(seconds, peak_at, sharp) * 3


def steel(rng, base, t60, seconds, scatter=.012):
    """A struck blade: the partials of a free bar, each one a slightly detuned pair."""
    partials = []
    for ratio, level, length in ((1, .5, 1.), (2.76, .8, .85), (5.4, .6, .6), (8.93, .38, .42), (13.3, .2, .28)):
        partials += [(base * ratio, t60 * length, level), (base * ratio * 1.007, t60 * length * .8, level * .6)]
    return modes(seconds, partials, rng, scatter) * .4


def wood(rng, base, t60=.09, seconds=.25):
    return modes(seconds, [(base, t60, 1), (base * 2.42, t60 * .6, .5), (base * 4.3, t60 * .4, .28), (base * 6.1, t60 * .25, .2)], rng, .03) * .6 \
        + click(rng, seconds, 900, 4000, .012) * .5


def stone(rng, size=1., seconds=.3):
    """Rock on rock. A larger size sounds lower."""
    return modes(seconds, [(330 / size, .07 * size, .8), (560 / size, .055 * size, .7), (910 / size, .04 * size, .6), (1730 / size, .028, .5),
                           (2900 / size, .02, .3)], rng, .05) * .5 + click(rng, seconds, 1400, 6500, .016) * .8


def rubble(rng, seconds, amount=90, low=250, high=3800, fall=2.5):
    return grains(rng, seconds, lambda x: amount * (1 - x) ** fall + 2, low, high, (.004, .02), lambda x: (1 - x) ** 1.4)


def glass(freq, seconds, t60):
    """Small bell with a soft strike, the voice of the wind crystals."""
    return modes(seconds, [(freq, t60, 1), (freq * 2.003, t60 * .7, .35), (freq * 3.01, t60 * .45, .22), (freq * 5.4, t60 * .2, .12), (freq * 8.9, t60 * .1, .06)]) * .5


def cloth(rng, seconds, low=350, high=2600):
    return bandpass(noise(rng, seconds, -3), low, high) * hump(seconds, .35, 1.4) * (1 + .5 * wander(rng, seconds, 30)) * 2


def breeze(rng, seconds, centre, width, gust=.5, rate=.5, tilt=-3.):
    """Steady wind whose pitch and strength wander together."""
    drift = wander(rng, seconds, rate)
    return highpass(sweep(noise(rng, seconds, tilt), centre * 2 ** (drift * .55), width), 110) * (1 + gust * drift) * 3


# ---- recorded materials -----------------------------------------------------------------------
FOLEY = Path(__file__).parent / 'foley'


def recording(name, speed=1., limit=None, *, window=None, ext='ogg'):
    """Mono foley. Align the first contact, keeping a little of its approach."""
    x, rate = soundfile.read(FOLEY / f'{name}.{ext}', always_2d=True)
    if window:
        start, end = window
        x = x[round(rate * start):round(rate * end)]
    x = x.mean(1)
    first = np.argmax(np.abs(x) > np.abs(x).max() * .045)
    x = x[max(0, first - round(rate * .003)):]
    ratio = Fraction(SR / (rate * speed)).limit_denominator(512)
    x = signal.resample_poly(x, ratio.numerator, ratio.denominator)
    if limit: x = x[:frames(limit)]
    return fade(x, .0003, min(.048, len(x) / SR * .25))


def chime(note, length):
    """Play the score's sampled glockenspiel with a short, soft release."""
    zones, _, _ = instruments.INSTRUMENTS['crystal']
    root = next(key for key, low, high in zones if low <= note <= high)
    x, rate = soundfile.read(instruments.sample_path('crystal', root), always_2d=True)
    ratio = Fraction(SR / rate * 2 ** ((root - note) / 12)).limit_denominator(512)
    bell = signal.resample_poly(x.mean(1), ratio.numerator, ratio.denominator)[:frames(length)]
    return lowpass(bell, 6200) * decay(length, length * 1.45, .003)


def impact(material, i, speed=1., limit=None):
    return recording(f'impact{material}_00{i % 4}', speed, limit)


def layers(*parts):
    """Balance disparate recordings and synthesis by the loudest 100 ms of each layer."""
    return mix(*[(at, db(-18 + gain - punch(x)), x) for at, gain, x in parts])


def fabric(i, speed=1.):
    return recording(f'cloth{1 + i % 4}', speed, .32)


def take(name, i, speed=1., limit=None):
    return recording(f'{name}{i + 1}', speed, limit, ext='flac')


# ---- the hero on foot --------------------------------------------------------------------------
# Cue points just before each strike, in seconds in the uncut walking recordings.
BOOTS = {
    'grass': (.06, .76, 1.45, 2.23, 3.01, 3.75),
    'gravel': (.05, .81, 1.52, 2.18),
    'plank': (.05, .49, .89, 1.35, 1.78, 2.21),
    'stone': (.05, .65, 1.21, 1.76, 2.35, 2.96),
}


def boot(surface, i, speed=1., limit=.27):
    cues = BOOTS[surface]
    start = cues[i % len(cues)]
    return recording('boots_' + surface, speed, limit, window=(start, start + .37))


def soften_peaks(x):
    """Tame brief peaks with a smoothed gain envelope before matching loudness."""
    peaks = maximum_filter1d(np.abs(x), frames(.008))
    gain = np.maximum(1., peaks / db(punch(x) + 11)) ** -.65
    return x * uniform_filter1d(gain, frames(.005))


def rustle(i, speed=1.):
    return take('cloth_move', i % 4, speed, .32)


def tread(i, texture, weight):
    """One ground contact. Keep the low part of a leather boot under softer surfaces."""
    sole = lowpass(take('sole', i % 4, .97, .18), 460)
    gear = lowpass(rustle(i, 1.35), 3700)
    return soften_peaks(layers((0, 0, texture), (0, weight, sole), (.012, -24, gear)))


@sound('step_grass', 6)
def _(rng, i):
    grass = highpass(boot('grass', i, .92), 105)
    brush = lowpass(take('leaves', i % 4, 1.31, .24), 4700)
    return tread(i, layers((0, 0, lowpass(grass, 7200)), (0, -11, fade(brush, .022, .08))), -8)


@sound('step_earth', 6)
def _(rng, i):
    # A packed trail has less loose grit than the beach.
    grit = lowpass(boot('gravel', i, 1.05, .22), 5300)
    scuff = recording('loose_gravel', 1.15 + i * .06, .235)
    return tread(i, layers((0, 0, lowpass(boot('stone', i, .88), 880)),
                           (.004, -3, grit), (0, -7, fade(scuff, .025, .074))), -8)


@sound('step_stone', 6)
def _(rng, i):
    return room(rng, tread(i, boot('stone', i, .98), -10), .2, .055)


@sound('step_wood', 6)
def _(rng, i):
    return tread(i, boot('plank', i, .94), -11)


@sound('step_sand', 6)
def _(rng, i):
    sand = lowpass(take('sand', i, 1.02, .32), 2900)
    # Smooth out the sharp pebbles in the upper mids.
    return tread(i, fade(soften_peaks(sand), .036, .075), -2)


@sound('step_snow', 6)
def _(rng, i):
    return tread(i, lowpass(take('snow', i, 1.12, .375), 5900), -7)


@sound('jump', 2)
def _(rng, i):
    # The takeoff and landing already have a surface sound. Only add the body and gear.
    return layers((0, 0, rustle(i, 1.08)), (.025, -8, take('leather', i, 1.38, .21)),
                  (.045, -12, recording(f'beltHandle{i+1}', 1.3, .23)))


@sound('land', 3)
def _(rng, i):
    return layers((0, 0, lowpass(take('sole', i, .75), 530)), (.024, -4, rustle(i)),
                  (.047, -13, take('leather', i, 1.15, .24)))


@sound('land_hard', 2)
def _(rng, i):
    return room(rng, layers((0, 0, take('sole', i, .59)), (.015, -3, impact('Soft_heavy', i, .76)),
                            (.038, -4, rustle(i, .73)), (.063, -9, take('leather', i, .93)),
                            (.084, -12, recording(f'beltHandle{i+1}'))), .32, .085)


@sound('roll', 3)
def _(rng, i):
    return layers((0, 0, rustle(i, .77)), (.038, -9, take('leather', i, 1.15)),
                  (.105, -2, lowpass(impact('Soft_heavy', i, .76), 1100)),
                  (.218, -3, rustle(i+1, 1.1)), (.315, -4, take('sole', i, .88)))


@sound('climb_grab', 4)
def _(rng, i):
    return layers((0, 0, impact('Soft_heavy', i, 1.2, .16)), (.012, -5, rustle(i, 1.26)),
                  (0, -7, highpass(boot('gravel', i, 1.19, .19), 620)))


@sound('climb_leap')
def _(rng, i):
    return layers((0, 0, rustle(0, .89)), (.034, -8, take('leather', 1, 1.2)),
                  (.018, -4, boot('gravel', 1, .92)))


@sound('mantle')
def _(rng, i):
    return layers((0, 0, boot('gravel', 0, .86)), (.025, -1, rustle(0, .8)), (.21, -3, rustle(1, .73)),
                  (.49, 0, take('sole', 1)), (.56, -5, rustle(2)), (.667, -4, take('sole', 3, 1.07)))


# ---- blades ------------------------------------------------------------------------------------
def swing(i, contact, speed, heavy=False):
    """The animation leads its hit frame by 'contact' seconds. Align both passes to that frame."""
    def timed(x):
        offset = frames(contact) - np.argmax(np.abs(x))
        return fade(np.pad(x, (offset, 0)) if offset > 0 else x[-offset:], .009, .036)
    cut = lowpass(take('axe' if heavy else 'sabre', i, speed), 1700)
    # Some of the field takes have a grip click after the blade passes.
    peak = np.argmax(np.abs(cut))
    cut = fade(cut[:peak + frames(.088 / speed)], .006, .052 / speed)
    air = take('swish', i, .59 * speed)
    return layers((0, 0, timed(air)), (0, -5, timed(cut)), (0, -11, rustle(i, speed * 1.32)))


@sound('swing_light', 4)
def _(rng, i):
    return swing(i, .06, 1.06)


@sound('swing_heavy', 4)
def _(rng, i):
    return layers((0, 0, swing(i, .137, .79, heavy=True)), (.051, -5, swing(i, .086, .76)))


@sound('swing_thrust', 3)
def _(rng, i):
    return swing(i, .03, 1.34)


@sound('swing_spin', 2)
def _(rng, i):
    return layers((0, -1, swing(i, .1, .85)), (.224, 0, swing(i + 1, .12, 1.08)),
                  (.055, -9, rustle(i, .66)))


@sound('plunge')
def _(rng, i):
    return layers((0, 0, swing(3, .1, .69, heavy=True)), (0, -3, swing(1, .093, .74)))


@sound('charge')
def _(rng, i):
    # Two reversed strikes converge at the end of the 600 ms windup.
    return layers((0, 0, chime(74, .6)[::-1]), (.17, -4, chime(81, .43)[::-1]),
                  (0, -3, whoosh(rng, .61, 125, 1550, .88, .86, 1.5)), (0, -5, fabric(2)))


@sound('charge_ready')
def _(rng, i):
    return layers((0, 0, chime(86, .83)), (.042, -5, chime(93, .82)),
                  (.008, -6, impact('Metal_light', 3, 1.27)), (0, -8, whoosh(rng, .3, 750, 3100, .2, .5)))


def strike(i, speed=1.):
    # The original impacts include the wind-up. Start just before the blow, since
    # the swing is already in flight and hits only play when damage is dealt.
    x = take('strike', i, speed)
    start = np.argmax(np.abs(x) >= .38 * np.abs(x).max())
    return fade(x[max(0, start - frames(.009)):], .003, .038)


@sound('hit_light', 4)
def _(rng, i):
    return layers((0, 0, strike(i, 1.14)), (.001, -5, recording('chop', 1.16 + i * .035)),
                  (.006, -10, impact('Plank_medium', i, 1.13, .22)))


@sound('hit_heavy', 4)
def _(rng, i):
    return room(rng, layers((0, 0, strike(i+2, .86)), (.002, -4, impact('Plank_medium', i, .76, .44)),
                            (.007, -6, lowpass(take('sole', i, .52), 400)), (.008, -9, recording('chop', .83))),
                .35, .085)


@sound('hit_critical')
def _(rng, i):
    return layers((0, 0, strike(3, .8)), (.004, -3, impact('Wood_heavy', 2, .71)),
                  (.015, -8, take('steel', 2, .77)), (.051, -11, chime(86, .86)))


@sound('clang', 3)
def _(rng, i):
    return layers((0, 0, lowpass(take('steel', i+1, .67 + .03*i, .81), 5100)),
                  (.003, -1, impact('Metal_light', i, .73)), (0, -5, boot('plank', i, .65)))


@sound('block', 3)
def _(rng, i):
    return layers((0, 0, lowpass(impact('Wood_heavy', i, .79), 3800)),
                  (.002, -4, lowpass(take('steel', (0, 1, 5)[i], .64, .41), 5600)), (.003, -5, strike(i+2, .85)))


@sound('slam', 2)
def _(rng, i):
    return room(rng, layers((0, 0, impact('Mining', i, .56)), (.009, -2, impact('Punch_heavy', i, .61)),
                            (.025, -3, thump(.9, 146, 42, .59, .06)), (.045, -6, impact('Plank_medium', i, .65)),
                            (.065, -10, rubble(rng, .85, 140, 260, 3200))), .68, .17)


# ---- handling weapons --------------------------------------------------------------------------
@sound('draw_blade', 2)
def _(rng, i):
    return layers((0, 0, take('unsheathe', i, .88)), (.012, -6, fabric(i)),
                  (.16, -10, take('steel', 4, .79, .36)))


@sound('sheathe_blade', 2)
def _(rng, i):
    return layers((0, 0, take('sheathe', i, .93)), (0, -7, fabric(i+1)),
                  (.21, -5, impact('Soft_heavy', i, .79)))


@sound('draw_haft', 2)
def _(rng, i):
    return layers((0, -2, recording(f'beltHandle{i+1}', 1.17)), (.014, -4, fabric(i)),
                  (.17, 0, impact('Wood_light', i+2, 1.15)))


@sound('sheathe_haft', 2)
def _(rng, i):
    return layers((0, -3, fabric(i+2)), (.15, 0, impact('Wood_light', i, .79)),
                  (.23, -7, recording('metalLatch', .98)))


@sound('throw_whirl', loop=True)
def _(rng, i):
    # Four passes of the blade in half a second.
    n, lap = .48, .12
    turn = .5 + .5 * np.cos(TAU * clock(n + lap) / lap)
    air = sweep(noise(rng, n + lap, -1.5), 420 * 2 ** (1.7 * turn), .5, size=512) * (.1 + turn ** 3) * 3
    return seamless(air, lap)


@sound('throw_stick', 2)
def _(rng, i):
    # The haft shivers after the blade bites.
    n = .8
    t = clock(n)
    shiver = np.sin(phase(np.full(len(t), 235.))) * (.55 + .45 * np.sin(TAU * 19 * t)) * decay(n, .55)
    return mix((0, 1.4, wood(rng, 330, .1, .4)), (0, .6, thump(.2, 200, 90, .1)), (0, 1.1, click(rng, .05, 1200, 6000, .014)), (.004, .3, shiver), (0, .3, steel(rng, 1250, .5, .7)),
               (.02, .6, rubble(rng, .3, 70, 800, 4500)))


@sound('throw_recall')
def _(rng, i):
    return mix((0, .9, whoosh(rng, .5, 300, 2100, .7, .6, 1.7)), (0, .3, tone(curve(.45, (0, A4), (.45, A5), log=True)) * hump(.45, .7) * .6), (.1, .3, glass(D6, .5, .4)))


@sound('catch')
def _(rng, i):
    return layers((0, 0, impact('Soft_heavy', 3, 1.14, .19)), (.004, -3, impact('Plate_heavy', 3, 1.25)),
                  (.013, -8, chime(81, .38)), (0, -7, fabric(3)))


# ---- bow ---------------------------------------------------------------------------------------
@sound('bow_draw', 2)
def _(rng, i):
    return layers((0, -4, fabric(i, .86)), (.01, -7, take('leather', i, .8)),
                  (.06, 0, take('draw', i, .94, .75)))


@sound('bow_shoot', 3)
def _(rng, i):
    return layers((0, 0, take('loose', i, .83)), (.018, -4, take('flight', i, 1.24, .27)),
                  (.01, -9, take('swish', i, 1.12)), (0, -11, fabric(i, 1.36)))


@sound('arrow_stone', 3)
def _(rng, i):
    return layers((0, 0, take('steel', (0, 5, 1)[i], 1.21, .36)), (.01, -3, impact('Wood_light', i, 1.25)),
                  (.065, -10, boot('gravel', i, 1.42, .2)))


@sound('arrow_flesh', 3)
def _(rng, i):
    return layers((0, 0, strike(i+2, 1.28)), (.004, -3, impact('Wood_light', i+1, .89)),
                  (.011, -9, take('loose', i, .92, .29)))


# ---- glider ------------------------------------------------------------------------------------
@sound('glide_open')
def _(rng, i):
    n = .75
    flaps = np.abs(np.sin(phase(curve(n, (0, 6), (n, 15))))) ** 2.5 * decay(n, .85, .03)
    return mix((0, 1, fabric(1, .67)), (.145, 1, impact('Wood_light', 2, .86)), (0, 1.3, lowpass(noise(rng, n, -2.5), 1500) * flaps * 2.5), (.02, .9, whoosh(rng, .4, 220, 900, .35, .8)), (.0, .7, wood(rng, 340, .06)), (.16, .8, wood(rng, 270, .08)),
               (.15, .8, thump(.18, 120, 70, .1)))


@sound('glide_close')
def _(rng, i):
    return mix((0, 1, fabric(2)), (.16, .72, recording('metalLatch', .84)), (0, 1, cloth(rng, .3, 250, 1900)), (.05, .6, whoosh(rng, .28, 800, 250, .3, .7)), (.15, .8, wood(rng, 300, .06)), (.2, .5, wood(rng, 390, .05)))


@sound('glide_wind', loop=True)
def _(rng, i):
    n = 7.
    flutter = 1 + .3 * np.sin(phase(8 + 2 * wander(rng, n, 1.2))) * (.6 + .4 * wander(rng, n, .8))
    x = mix((0, 1, breeze(rng, n, 420, .8, .35, .7)), (0, .35, breeze(rng, n, 1500, .5, .5, .9, -1)), (0, .7, bandpass(noise(rng, n, -2), 90, 420) * flutter * 2.2))
    return seamless(x, 1.5)


# ---- the hero's state ---------------------------------------------------------------------------
@sound('hurt', 3)
def _(rng, i):
    return layers((0, 0, impact('Punch_heavy', i, .92, .42)), (.006, -4, impact('Soft_heavy', i, .85)),
                  (.03, -7, fabric(i, .82)), (.044, -10, recording(f'beltHandle{1 + i % 2}')),
                  (0, -5, thump(.33, 188, 64, .24)))


@sound('heartbeat')
def _(rng, i):
    return lowpass(mix((0, 1, thump(.2, 80, 46, .13)), (.24, .75, thump(.2, 70, 42, .12))), 240)


@sound('exhausted')
def _(rng, i):
    breath = sweep(noise(rng, .7, -1), curve(.7, (0, 1500), (.7, 600), log=True), .5) * hump(.7, .25, 1.3) * 2
    return mix((0, 1, breath), (0, .3, tone(curve(.6, (0, D4), (.6, A4 / 2), log=True)) * hump(.6, .2) * .8))


@sound('heart')
def _(rng, i):
    return room(rng, layers((0, 0, chime(69, .64)), (.085, -2, chime(74, .73)),
                            (.17, -4, chime(78, .86)), (.065, -10, glass(D5, .6, .7))), .58, .1)


@sound('arrows')
def _(rng, i):
    return mix((0, .7, wood(rng, 900, .035, .12)), (.045, .6, wood(rng, 1080, .03, .12)), (.1, .6, wood(rng, 820, .035, .12)), (.0, .5, cloth(rng, .2)), (.09, .5, glass(D6, .6, .45)))


@sound('lock_on')
def _(rng, i):
    return layers((0, 0, recording('metalClick', 1.34, .135)), (0, -6, glass(D5, .26, .21)),
                  (.038, -8, glass(A5, .34, .27)))


@sound('lock_off')
def _(rng, i):
    return layers((0, 0, recording('metalClick', .85, .14)), (0, -8, glass(A4, .22, .18)),
                  (.042, -10, glass(D4, .25, .22)))


@sound('portal')
def _(rng, i):
    n = 1.9
    air = sweep(noise(rng, n, -2), curve(n, (0, 180), (1.1, 900), (n, 240), log=True), .7) * hump(n, .5, 1.3) * 3
    return mix((0, 1, air), (0, .5, tone(np.full(frames(n), D4 / 4)) * hump(n, .5, 1.2)), (.2, .25, glass(D5, 1.6, 1.4)), (.45, .22, glass(A5, 1.4, 1.2)))


@sound('fall')
def _(rng, i):
    n = 1.1
    return mix((0, 1, sweep(noise(rng, n, -2), curve(n, (0, 1300), (n, 160), log=True), .6) * hump(n, .35, 1.2) * 3), (0, .4, tone(curve(n, (0, D4), (n, D4 / 4), log=True)) * hump(n, .3)))


# ---- creatures: Gnarl --------------------------------------------------------------------------
def bark_voice(rng, pitch, open_at, rough=.75):
    """Hollow, woody throat. open_at is 0 for a closed 'oo' to 1 for an open 'ah'."""
    seconds = len(pitch) / SR
    x = throat(rng, pitch * (1 + .065 * wander(rng, seconds, 8)), rough, .72)
    x += .55 * throat(rng, pitch * .71, rough, .52)
    dark = formants(x, (320, 90, 1), (640, 110, .9), (2100, 260, .3))
    wide = formants(x, (560, 120, 1), (980, 140, 1.1), (2300, 260, .6), (3300, 400, .35))
    rasp = bandpass(x, 700, 3700) * (.35 + .3 * wander(rng, seconds, 20))
    return lowpass(drive((dark * (1 - open_at) + wide * open_at + rasp) * 2.2, 1.5), 4900)


@sound('gnarl_roar', 2)
def _(rng, i):
    n = 1.05
    p = 2 ** rng.uniform(-.12, .12)
    voice = bark_voice(rng, curve(n, (0, 62 * p), (.22, 108 * p), (.6, 96 * p), (n, 55 * p), log=True), curve(n, (0, 0), (.25, 1), (.65, .9), (n, .1)))
    return room(rng, mix((0, 1, voice * curve(n, (0, 0), (.08, .7), (.25, 1), (.75, .8), (n, 0))), (.05, .3, whoosh(rng, .9, 250, 1300, .4, .8))), .6, .12)


@sound('gnarl_swing', 2)
def _(rng, i):
    # Grunt and club together. The rush of the club peaks after 0.34 s.
    n = .5
    voice = bark_voice(rng, curve(n, (0, 78), (.18, 118), (n, 66), log=True), curve(n, (0, .2), (.2, 1), (n, .3)))
    return mix((0, .8, voice * hump(n, .4, 1.4)), (.08, 1.2, whoosh(rng, .42, 130, 620, .62, .7, 2, -3)))


@sound('gnarl_club', 2)
def _(rng, i):
    return room(rng, layers((0, 0, impact('Wood_heavy', i+2, .61)), (.01, -2, impact('Plank_medium', i+2, .71)),
                            (.016, -4, thump(.65, 150, 48, .42)), (.04, -9, rubble(rng, .7, 130))), .48, .16)


@sound('gnarl_hurt', 3)
def _(rng, i):
    n, p = .38, 2 ** rng.uniform(-.1, .22)
    voice = bark_voice(rng, curve(n, (0, 120 * p), (.07, 168 * p), (n, 84 * p), log=True), curve(n, (0, .5), (.1, 1), (n, .2)))
    return mix((0, .9, voice * decay(n, .42, .015)), (0, .9, wood(rng, 190, .1, .3)), (.01, .4, grains(rng, .2, 160, 600, 3500, (.002, .008), lambda x: 1 - x)))


@sound('gnarl_death')
def _(rng, i):
    n = 1.5
    voice = bark_voice(rng, curve(n, (0, 135), (.12, 150), (.5, 92), (n, 38), log=True), curve(n, (0, .8), (.2, 1), (n, 0)), .95)
    fall = mix((0, 1.3, thump(.5, 95, 38, .3)), (0, .9, wood(rng, 130, .16, .5)), (.02, .8, rubble(rng, .5, 110)), (.12, .7, thump(.3, 85, 42, .18)))
    return mix((0, .9, voice * curve(n, (0, 0), (.03, 1), (.6, .7), (n, 0))), (1.0, .9, fall), (.2, .4, grains(rng, 1., 45, 300, 1500, (.005, .02))))


@sound('gnarl_step', 4)
def _(rng, i):
    return soften_peaks(layers((0, 0, boot('grass', i, .72)), (.006, -4, boot('plank', i, .61)),
                               (.008, -7, take('leaves', i, .92, .34))))


# ---- Clinker -----------------------------------------------------------------------------------
@sound('clinker_step', 5)
def _(rng, i):
    return layers((0, 0, highpass(boot('stone', i, 1.77, .11), 820)),
                  (.014, -7, boot('gravel', i, 1.9, .08)))


def chirr(rng, seconds, pitch, rate):
    """Stone plates rasping: a fast ratchet through a small hard shell."""
    out = np.zeros(frames(seconds + .06))
    t = 0.
    while t < seconds:
        tick = modes(.03, [(np.interp(t / seconds, *pitch), .012, 1), (np.interp(t / seconds, *pitch) * 1.73, .009, .7), (5200, .005, .4)], rng, .05)
        at = frames(t)
        out[at:at + len(tick)] += (tick * rng.uniform(.6, 1))[: len(out) - at]
        t += 1 / np.interp(t / seconds, *rate) * rng.uniform(.9, 1.1)
    return out * .6


@sound('clinker_coil', 2)
def _(rng, i):
    n = .58
    return mix((0, 1, chirr(rng, n, ((0, 1), (900, 2300)), ((0, 1), (22, 95))) * np.linspace(.4, 1, frames(n + .06))),
               (0, .5, sweep(noise(rng, n, 0), curve(n, (0, 900), (n, 3600), log=True), .3) * curve(n, (0, 0), (n, 1.2))))


@sound('clinker_leap', 2)
def _(rng, i):
    return mix((0, 1, chirr(rng, .2, ((0, 1), (2700, 1700)), ((0, 1), (120, 70)))), (0, .9, whoosh(rng, .34, 600, 1900, .3, .6)), (0, .7, stone(rng, .7, .2)))


@sound('clinker_flip')
def _(rng, i):
    parts = [(0, 1, stone(rng, .9)), (0, .7, steel(rng, 1200, .3, .5)), (.02, .7, chirr(rng, .3, ((0, 1), (2100, 1200)), ((0, 1), (80, 40))))]
    parts += [(.3 + .13 * k + .02 * rng.random(), .8 * .8 ** k, stone(rng, .6 + .1 * rng.random(), .15)) for k in range(4)]
    return mix(*parts)


@sound('clinker_hurt', 3)
def _(rng, i):
    return mix((0, 1, stone(rng, .75)), (0, .6, chirr(rng, .16, ((0, 1), (3000, 2000)), ((0, 1), (110, 70)))), (.01, .7, rubble(rng, .25, 130, 900, 6000)))


@sound('clinker_death', 2)
def _(rng, i):
    hiss = highpass(noise(rng, .9, 0), 3500) * decay(.9, .8, .02) * .5
    return room(rng, mix((0, 1.3, stone(rng, 1.1, .4)), (.03, 1, stone(rng, .6)), (.08, .8, stone(rng, .45)), (0, .8, thump(.25, 160, 60, .15)), (.01, 1.3, rubble(rng, .8, 260, 700, 6500)), (.04, .7, hiss)),
                .4, .14)


# ---- Whistler ----------------------------------------------------------------------------------
def ocarina(rng, pitch, breath=.35, vibrato=.012, rate=5.5):
    n = len(pitch) / SR
    f = pitch * (1 + vibrato * np.sin(TAU * rate * clock(n)[: len(pitch)]) + .004 * wander(rng, n, 9))
    p = phase(f)
    air = noise(rng, n, 0)[: len(f)]
    return .6 * np.sin(p) + .1 * np.sin(2 * p) + .12 * np.sin(3 * p) + breath * sweep(air, f, .12) * 6 + breath * .25 * highpass(air, 3000)


@sound('whistler_call', 4)
def _(rng, i):
    # Pairs of falling, slightly sour notes.
    a, b = [(C6, A5), (D6, 1.02 * A5), (A5, .98 * F4 * 2), (G5, 1.015 * E5)][i]
    n = .7
    f = curve(n, (0, a * .94), (.04, a), (.26, a), (.34, b), (n, b * .97), log=True)
    return room(rng, ocarina(rng, f) * curve(n, (0, 0), (.04, 1), (.28, .75), (.36, .9), (n, 0)), .7, .3)


@sound('whistler_inhale')
def _(rng, i):
    # One second, then it shoots.
    n = 1.
    air = sweep(noise(rng, n, 0), curve(n, (0, 500), (n, 3300), log=True), .3) * curve(n, (0, 0), (.1, .4), (.93, 1.7), (n, 0)) * 2
    return mix((0, 1, air), (0, .4, ocarina(rng, curve(n, (0, D5 * .5), (n, D6 * 1.03), log=True), .2, .02, 9) * curve(n, (0, 0), (.2, .25), (.93, 1), (n, 0))))


@sound('whistler_shoot', 2)
def _(rng, i):
    n = .42
    return mix((0, 1.1, whoosh(rng, .32, 380, 2400, .12, .6, 1.6)), (0, .8, ocarina(rng, curve(n, (0, D6 * 1.2), (n, D5 * .6), log=True), .3) * decay(n, .4, .006)), (0, .9, thump(.18, 240, 90, .1)))


@sound('whistler_hurt', 2)
def _(rng, i):
    n = .4
    p = 2 ** rng.uniform(-.1, .1)
    return mix((0, .9, ocarina(rng, curve(n, (0, 1500 * p), (.08, 1900 * p), (n, 1050 * p), log=True), .5, .05, 24) * decay(n, .45, .008)), (0, .9, wood(rng, 560, .07)))


@sound('whistler_death')
def _(rng, i):
    n = 1.5
    f = curve(n, (0, 2100), (.1, 1700), (n, 260), log=True)
    return mix((0, .9, ocarina(rng, f, .55, .06, 13) * curve(n, (0, 0), (.02, 1), (.8, .6), (n, 0))), (0, .8, whoosh(rng, 1.2, 400, 1800, .15, .8, 1.3)), (1.05, .9, wood(rng, 380, .09)),
               (1.17, .6, wood(rng, 450, .07)), (1.26, .4, wood(rng, 410, .06)))


@sound('orb_hum', loop=True)
def _(rng, i):
    n = 3.
    t = clock(n)
    hum = sum(a * np.sin(TAU * round(f * n) / n * t) for f, a in ((D4, .5), (D4 + .7, .4), (A4, .35), (D5 + .4, .2)))   # whole cycles, so it loops
    air = sweep(noise(rng, n + .5, -1), 1100 * 2 ** (.5 * np.sin(TAU * 4 * clock(n + .5))), .4) * 2.2
    return hum * (.8 + .2 * np.sin(TAU * 7 * t)) * .7 + seamless(air, .5) * .7


@sound('orb_return')
def _(rng, i):
    return mix((0, .9, glass(D6, .9, .6)), (.03, .8, glass(A6, .8, .5)), (0, .7, steel(rng, 1175, .35, .5)), (0, 1, whoosh(rng, .5, 500, 3200, .25, .6, 1.6)), (0, .8, thump(.15, 260, 110, .08)))


@sound('orb_burst', 2)
def _(rng, i):
    return mix((0, 1, whoosh(rng, .45, 300, 1600, .08, .9, 1.4)), (0, .9, thump(.25, 200, 65, .15)), (.01, .8, grains(rng, .4, 130, 2500, 8000, (.004, .02), lambda x: (1 - x) ** 2)), (0, .4, glass(A5, .5, .35)))


# ---- Borrun ------------------------------------------------------------------------------------
def huge_voice(rng, pitch, open_at, rough=.9):
    seconds = len(pitch) / SR
    x = throat(rng, pitch * (1 + .08 * wander(rng, seconds, 5)), rough, .76)
    x += .6 * throat(rng, pitch * 1.47, rough, .82)
    dark = formants(x, (210, 70, .8), (430, 100, 1), (1300, 240, .3))
    wide = formants(x, (380, 100, 1), (720, 130, 1.1), (1500, 260, .7), (2600, 400, .4))
    rumble = bandpass(x, 48, 220) * (.8 + .6 * wander(rng, seconds, 13))
    return lowpass(drive((dark * (1 - open_at) + wide * open_at) * 2 + rumble, 1.65), 4600)


@sound('borrun_roar')
def _(rng, i):
    # Follows the clip: he uncurls, breathes in, and bellows from 0.87 s on.
    n = 2.3
    grow = curve(n, (0, 30), (.7, 38), (.87, 58), (1.05, 74), (1.6, 66), (n, 32), log=True)
    level = curve(n, (0, .15), (.55, .35), (.8, .18), (.92, 1), (1.6, .9), (n, 0))
    voice = huge_voice(rng, grow, curve(n, (0, 0), (.85, .1), (1., 1), (1.7, .8), (n, 0))) * level
    inhale = sweep(noise(rng, .85, -2), curve(.85, (0, 160), (.85, 700), log=True), .6) * curve(.85, (0, 0), (.75, 1.5), (.85, 0)) * 2
    return room(rng, mix((0, 1.1, voice), (0, .6, inhale), (.87, .8, thump(.9, 70, 30, .6)), (.9, .5, rubble(rng, 1.2, 60, 200, 1800))), 1.3, .22, 2600)


@sound('borrun_step', 4)
def _(rng, i):
    return layers((0, 0, boot('stone', i, .49, .44)), (0, -3, impact('Mining', i, .51, .38)),
                  (.012, -3, thump(.5, 115, 43, .38)), (.025, -6, boot('gravel', i, .61, .37)))


@sound('borrun_stomp')
def _(rng, i):
    ring = sweep(noise(rng, 1.1, -2), curve(1.1, (0, 220), (1.1, 1300), log=True), .7) * decay(1.1, 1.1, .02) * 2
    return room(rng, drive(mix((0, 1.2, thump(1.4, 100, 36, .8, .09)), (0, 1.6, stone(rng, 2, .5)), (0, 1.2, bandpass(noise(rng, .6, -2), 130, 1500) * decay(.6, .4) * 3.2), (.03, .8, ring), (.04, 1, rubble(rng, 1.1, 150))), 1.9),
                .9, .2, 3000)


@sound('borrun_rake', 2)
def _(rng, i):
    parts = []
    for at in (.12, .62):
        rasp = chirr(rng, .3, ((0, 1), (700, 1500)), ((0, 1), (60, 130)))
        scrape = sweep(noise(rng, .34, -1), curve(.34, (0, 500), (.34, 2100), log=True), .4) * hump(.34, .6, 1.3) * 2
        parts += [(at, .9, rasp), (at, .9, scrape), (at + .25, .6, rubble(rng, .25, 110, 500, 3500))]
    n = 1.05
    growl = huge_voice(rng, curve(n, (0, 40), (n, 60), log=True), np.full(frames(n), .2)) * curve(n, (0, 0), (.3, .4), (n, .8))
    return mix(*parts, (0, .5, fade(growl, .01, .08)))


@sound('borrun_charge', loop=True)
def _(rng, i):
    # A gallop: groups of three beats, two groups to the loop.
    n, parts = .96, []
    for group in range(2):
        for at, level in ((0, 1), (.13, .7), (.25, .85)):
            parts.append((group * n / 2 + at, level, mix((0, .9, thump(.3, 100, 46, .15)), (0, 1.1, stone(rng, 1.6, .2)), (.01, 1, rubble(rng, .18, 100, 300, 2500)))))
    beat = mix(*parts, seconds=n + .4)
    loop = beat[: frames(n)].copy()
    loop[: len(beat) - len(loop)] += beat[len(loop):]
    rumble = seamless(bandpass(noise(rng, n + .3, -2), 80, 420), .3)[: len(loop)] * 1.1
    return drive(loop + rumble, 1.5)


@sound('borrun_crash')
def _(rng, i):
    return room(rng, drive(mix((0, 1.2, thump(1.3, 115, 38, .7, .07)), (0, 1.7, stone(rng, 1.9, .5)), (.04, 1, stone(rng, 1.2, .4)), (.11, .9, stone(rng, 1.5, .4)), (0, 1, lowpass(noise(rng, .6, -2.5), 1800) * decay(.6, .35) * 2.4),
                               (.05, 1.4, rubble(rng, 1.4, 240, 220, 4200)), (.0, .5, steel(rng, 410, 1., 1.2))), 2), .9, .2, 3500)


@sound('borrun_shell')
def _(rng, i):
    # The shell springs open and the light under it rings.
    return room(rng, mix((0, 1, stone(rng, 1.6, .4)), (.06, .8, chirr(rng, .3, ((0, 1), (500, 900)), ((0, 1), (40, 25)))), (.12, .5, glass(D5, 1.5, 1.3)), (.18, .45, glass(A5, 1.4, 1.2)), (.24, .4, glass(D6, 1.4, 1.1)),
                         (.05, .7, whoosh(rng, .7, 300, 1900, .2, .8, 1.5))), .7, .18)


@sound('borrun_inhale', loop=True)
def _(rng, i):
    n = 3.
    k = n + .8
    pull = sweep(noise(rng, k, -1.5), 620 * 2 ** (.5 * np.sin(TAU * 2 * clock(k) / 1.) + .3 * wander(rng, k, 3)), .5) * 2.5
    hollow = sweep(noise(rng, k, -1), 1900 * 2 ** (.3 * wander(rng, k, 2)), .25)
    growl = lowpass(huge_voice(rng, 34 * (1 + .05 * wander(rng, k, 3)), np.full(frames(k), .1)), 500) * .4
    return seamless(mix((0, 1, pull), (0, .7, hollow), (0, .8, growl)), .8)


@sound('borrun_spit', 2)
def _(rng, i):
    n = .5
    cough = huge_voice(rng, curve(n, (0, 95), (n, 48), log=True), curve(n, (0, 1), (n, .2))) * decay(n, .4, .01)
    return mix((0, .9, cough), (.12, 1, whoosh(rng, .4, 260, 1700, .15, .7, 1.5)), (.12, 1.1, thump(.3, 170, 55, .18)))


@sound('borrun_hurt', 3)
def _(rng, i):
    n, p = .75, 2 ** rng.uniform(-.1, .15)
    voice = huge_voice(rng, curve(n, (0, 72 * p), (.1, 104 * p), (n, 50 * p), log=True), curve(n, (0, .6), (.12, 1), (n, .2)))
    return room(rng, mix((0, 1, voice * curve(n, (0, 0), (.03, 1), (.35, .8), (n, 0))), (0, .5, glass(D5 * p, .6, .4))), .6, .15, 3000)


@sound('borrun_death')
def _(rng, i):
    # He falls; at 1.33 s the stolen wind escapes.
    n = 1.9
    voice = huge_voice(rng, curve(n, (0, 88), (.25, 98), (.9, 58), (n, 24), log=True), curve(n, (0, .9), (.4, 1), (n, 0))) * curve(n, (0, 0), (.04, 1), (.9, .75), (n, 0))
    gale = sweep(noise(rng, 3.4, -1), curve(3.4, (0, 300), (.5, 1700), (3.4, 520), log=True), .8) * curve(3.4, (0, 0), (.07, 1.4), (.8, 1), (3.4, 0)) * 2.4
    chime = [(1.36 + .09 * k, .5 * .93 ** k, glass(f, 2.4, 2.)) for k, f in enumerate((D5, A5, D6, E6, FS6, A6, D7))]
    return room(rng, mix((0, 1.1, voice), (1.05, 1.5, thump(1., 80, 28, .7)), (1.06, 1, rubble(rng, .9, 130, 250, 3000)), (1.33, 1.1, gale), *chime), 1.4, .22)


# ---- the belfry: bells and machines --------------------------------------------------------------
def bronze(rng, f, seconds, t60, strike=1., low=.6):
    """A cast church bell: hum, prime, minor third, fifth, nominal, each one a slowly beating pair. f is the prime.
    Low bells lean on their upper partials, as real ones do, so that small speakers play them too."""
    partials, lean = [], .75 * np.log2(max(1, 240 / f))
    for ratio, length, level in ((.5, 1.35, low), (1, 1., .8), (1.189, .8, .62), (1.5, .42, .26), (2, .65, .9), (2.52, .3, .32), (3.01, .3, .42), (4.17, .19, .3), (5.43, .11, .22), (6.8, .07, .14)):
        level *= max(1, ratio) ** lean
        partials += [(f * ratio, t60 * length, level), (f * ratio * 1.0023, t60 * length * .9, level * .5)]
    return modes(seconds, partials, rng, .0004) * .34 + .55 * strike * np.pad(click(rng, .06, 900, 6000, .016), (0, frames(seconds) - frames(.06)))


def iron_chain(rng, seconds, links, base=620, heavy=1.):
    parts = [(seconds * (k + rng.random()) / links, rng.uniform(.3, .8), modes(.22, [(base * rng.uniform(.8, 1.3), .09 * heavy, 1), (base * 2.31 * rng.uniform(.9, 1.1), .07, .7), (base * 4.7, .04, .4)], rng, .04) * .5) for k in range(links)]
    return mix(*parts)


# The long peal, noon dawn dusk midnight, is the call of the score with its last note: A D E D.
for hour, pitch in (('noon', A4 / 2), ('dawn', D4), ('dusk', E5 / 2), ('midnight', D4 / 2)):
    @sound(f'bell_{hour}')
    def _(rng, i, pitch=pitch):
        return room(rng, bronze(rng, pitch, 5.5, 6.5), 1.8, .16, 4200)


@sound('bell_dumb', 2)
def _(rng, i):
    # A bell without a tongue: a clank that dies in the metal.
    return mix((0, 1, modes(.5, [(187, .2, .8), (391, .16, 1), (742, .1, .8), (1330, .07, .5)], rng, .03) * .6), (0, .8, click(rng, .05, 500, 3500, .02)), (0, .5, thump(.2, 150, 80, .1)))


@sound('bell_small')
def _(rng, i):
    return room(rng, bronze(rng, D5, 2.4, 2.2, .7, .2), 1., .15)


@sound('hour_turn')
def _(rng, i):
    # The whole building shifts its weight: a deep turn of wheels under a rising shimmer.
    n = 2.6
    grind = heavy_grind_soft(rng, n) * hump(n, .35, 1.2)
    ticks = [(.12 + .15 * k + .01 * k * k, .4, wood(rng, 420 - 14 * k, .05)) for k in range(9)]
    air = sweep(noise(rng, n, -1), curve(n, (0, 300), (.9, 2600), (n, 700), log=True), .5) * hump(n, .35, 1.5) * 1.6
    ring = [(.1 + .07 * k, .34, glass(f, 2.2, 1.9)) for k, f in enumerate((D5, A5, E6, A6))]
    return room(rng, mix((0, .7, grind), *ticks, (0, .8, air), *ring, (0, .8, thump(.9, 80, 34, .6))), 1.4, .22)


def heavy_grind_soft(rng, seconds):
    return lowpass(sweep(noise(rng, seconds, -2), 300 * 2 ** (.4 * wander(rng, seconds, 9)), .8), 1500) * (1 + .4 * wander(rng, seconds, 17)) * 2.4


@sound('rope_cut')
def _(rng, i):
    n = .5
    fibre = grains(rng, .28, 420, 700, 5200, (.002, .008), lambda x: 1 - x)
    lash = whoosh(rng, n, 260, 2600, .3, .6, 1.8)
    return layers((0, 0, recording('chop', .82)), (.01, -3, fibre), (.06, -2, lash), (0, -5, wood(rng, 210, .12)), (.05, -7, tone(curve(.4, (0, 190), (.4, 60), log=True)) * decay(.4, .3)))


@sound('bridge_fall')
def _(rng, i):
    timber = [(.02 * k, .8, wood(rng, 90 + 45 * k, .16, .5)) for k in range(4)]
    return room(rng, drive(mix((0, 1.2, thump(1.2, 105, 38, .7, .06)), *timber, (0, 1.2, lowpass(noise(rng, .5, -2.5), 1600) * decay(.5, .3) * 2.2), (.02, .8, rubble(rng, 1., 120, 260, 3000)), (.31, .7, thump(.5, 95, 44, .3)),
                               (.31, .7, wood(rng, 130, .14, .4)), (.05, .5, iron_chain(rng, .7, 12))), 1.7), 1., .2, 3200)


@sound('gong_great')
def _(rng, i):
    # Flat partials bloom late; that is what makes it a gong and not a bell.
    n = 5.
    base = [(68, 6, .9), (101, 5.5, .8), (137, 5, 1), (171, 4.4, .8), (223, 4, .75), (289, 3.4, .6), (351, 3, .55), (447, 2.4, .45), (583, 2, .4), (747, 1.6, .32), (980, 1.2, .25)]
    body = modes(n, base, rng, .006) * .3
    bloom = modes(n, [(f * 2.03, t * .7, a) for f, t, a in base], rng, .02) * .24 * curve(n, (0, .15), (.35, 1), (n, 1))
    return room(rng, mix((0, 1, body), (0, 1, bloom), (0, .6, thump(.5, 120, 52, .3)), (0, .4, click(rng, .08, 200, 1500, .04))), 1.8, .16, 3500)


@sound('wall_break')
def _(rng, i):
    return room(rng, drive(mix((0, 1.1, thump(.8, 110, 42, .45)), (0, 1.5, stone(rng, 1.7, .5)), (.05, 1.1, stone(rng, 1.1, .3)), (.12, 1, stone(rng, 1.3, .3)), (.21, .7, stone(rng, .9, .3)), (.02, 1.4, rubble(rng, 1.3, 260, 260, 4200))), 1.6), .7, .16, 3400)


# ---- the belfry: Tocsin ---------------------------------------------------------------------------
def chitter(rng, seconds, pitch, rate, wet=.3):
    x = chirr(rng, seconds, pitch, rate)
    return x + wet * sweep(noise(rng, len(x) / SR, -1), np.full(len(x), 900.), .5)[:len(x)] * np.abs(x) * 6


@sound('tocsin_step', 4)
def _(rng, i):
    legs = [(.033*k, -4*k, boot('stone', i+k, 1.1 + .12*k, .14)) for k in range(3)]
    return layers(*legs, (0, -5, take('sole', i, .84)), (.01, -8, impact('Mining', i, .9, .2)))


@sound('tocsin_snap', 2)
def _(rng, i):
    clap = mix((0, 1.2, stone(rng, 1.1, .25)), (0, 1, wood(rng, 330, .06)), (.012, 1, wood(rng, 470, .05)), (0, .8, thump(.22, 190, 70, .13)), (0, .8, click(rng, .05, 1500, 8000, .012)))
    return room(rng, layers((0, 0, clap), (0, -6, impact('Punch_heavy', i, .8))), .35, .1)


@sound('tocsin_ring', 2)
def _(rng, i):
    # A blow on the bell he wears. It is cracked, so the partials rub.
    f = 196 * (1.0 if i == 0 else 1.06)
    x = bronze(rng, f, 2.8, 2.6, 1.2) + .45 * bronze(rng, f * 1.035, 2.8, 1.8, 0)
    return room(rng, mix((0, 1, x), (0, .5, steel(rng, 880, .4, .8))), .9, .14)


@sound('tocsin_toll')
def _(rng, i):
    return room(rng, drive(mix((0, .9, bronze(rng, 130, 3.6, 3.6, 1, 1.)), (0, 1.3, thump(1.2, 100, 36, .7, .08)), (0, 1.2, stone(rng, 1.9, .5)), (.03, .9, rubble(rng, 1., 140, 250, 3200))), 1.6), 1.1, .18, 3200)


@sound('tocsin_spin', loop=True)
def _(rng, i):
    n = 1.2
    k = n + .3
    t = clock(k)
    turn = .5 + .5 * np.sin(TAU * 5 / n * t)
    scrape = sweep(noise(rng, k, -1), 900 * 2 ** (.7 * turn), .45) * (.4 + turn) * 2
    hum = sum(a * np.sin(TAU * round(f * n) / n * t) for f, a in ((196, .5), (233, .35), (392, .3))) * (.5 + .5 * turn)
    return seamless(mix((0, 1, scrape), (0, .6, hum), (0, .7, grains(rng, k, 90, 600, 3500, (.002, .009)))), .3)


@sound('tocsin_hurt', 3)
def _(rng, i):
    n, p = .6, 2 ** rng.uniform(-.12, .16)
    squeal = throat(rng, curve(n, (0, 420 * p), (.07, 760 * p), (n, 330 * p), log=True) * (1 + .1 * wander(rng, n, 30)), .8, .5)
    voice = formants(squeal, (900, 160, 1), (1900, 260, .9), (3300, 400, .5)) * curve(n, (0, 0), (.02, 1), (.3, .7), (n, 0))
    return mix((0, .9, drive(voice * 2, 1.4)), (0, .8, chitter(rng, .3, ((0, 1), (2100, 1200)), ((0, 1), (90, 45)))))


@sound('tocsin_wake')
def _(rng, i):
    # The bell on the floor hums, something scrapes inside it, then it lifts (0.8 s) and he hisses.
    hum = bronze(rng, 98, 2.4, 3., 0) * curve(2.4, (0, 0), (.5, 1), (2.4, .2))
    hiss = highpass(sweep(noise(rng, 1.3, 0), curve(1.3, (0, 1500), (.4, 4200), (1.3, 2000), log=True), .7), 900) * hump(1.3, .35, 1.3) * 2.2
    return room(rng, mix((0, .8, hum), (.1, .8, chitter(rng, .6, ((0, 1), (500, 900)), ((0, 1), (18, 40)))), (.8, 1, stone(rng, 1.5, .4)), (.85, 1, chitter(rng, .8, ((0, .4, 1), (900, 2200, 1500)), ((0, 1), (40, 90)))), (.85, .9, hiss)), 1., .18)


@sound('tocsin_death')
def _(rng, i):
    n = 1.7
    voice = formants(throat(rng, curve(n, (0, 520), (.2, 700), (n, 90), log=True) * (1 + .12 * wander(rng, n, 24)), .9, .6), (800, 160, 1), (1700, 260, .9), (3000, 400, .4)) * curve(n, (0, 0), (.03, 1), (1., .6), (n, 0))
    roll = [(1.75 + .24 * k * (1 - .06 * k), .5 * .8 ** k, bronze(rng, 150 + 4 * k, .8, .8, .6)) for k in range(6)]
    return room(rng, mix((0, 1, drive(voice * 2, 1.4)), (.1, .8, chitter(rng, 1.2, ((0, 1), (2200, 500)), ((0, 1), (100, 14)))), *roll), 1.1, .18)


# ---- the belfry: Vesper ---------------------------------------------------------------------------
def shriek(rng, pitch, rough=.5):
    seconds = len(pitch) / SR
    x = throat(rng, pitch * (1 + .05 * wander(rng, seconds, 40)), rough, .35) + .5 * throat(rng, pitch * 1.503, rough, .3)
    return drive(formants(x, (1150, 200, .8), (2300, 300, 1), (3900, 450, .8), (5600, 700, .3)) * 2 + .3 * highpass(x, 2500), 1.5)


@sound('vesper_screech')
def _(rng, i):
    n = 1.5
    voice = shriek(rng, curve(n, (0, 520), (.12, 1150), (.7, 980), (n, 430), log=True) * (1 + .06 * np.sin(TAU * 17 * clock(n)))) * curve(n, (0, 0), (.05, 1), (.9, .8), (n, 0))
    gale = sweep(noise(rng, 1.8, -1), curve(1.8, (0, 400), (.2, 2200), (1.8, 600), log=True), .7) * curve(1.8, (0, 0), (.1, 1.2), (1.8, 0)) * 2
    return room(rng, mix((0, 1, voice), (0, .8, gale), (0, .3, bronze(rng, 440, 1.8, 1.6, 0, .3))), 1.4, .24)


@sound('vesper_flap', 3)
def _(rng, i):
    return layers((0, 0, whoosh(rng, .34, 110, 430, .4, .9, 1.9, -3)), (.03, -4, cloth(rng, .3, 200, 1500)), (.11, -7, thump(.2, 120, 62, .12)))


@sound('vesper_dive', 2)
def _(rng, i):
    n = 1.
    voice = shriek(rng, curve(n, (0, 900), (.3, 1300), (n, 640), log=True), .4) * curve(n, (0, 0), (.08, .7), (.4, .5), (n, 0))
    return room(rng, mix((0, .6, voice), (.05, 1.2, whoosh(rng, .95, 260, 1900, .55, .8, 1.7))), .7, .14)


@sound('vesper_spit', 2)
def _(rng, i):
    n = .4
    yelp = shriek(rng, curve(n, (0, 1500), (n, 560), log=True), .3) * decay(n, .35, .006)
    return mix((0, .8, yelp), (.02, 1, whoosh(rng, .34, 380, 2300, .14, .6, 1.6)), (0, .5, glass(A5, .5, .35)))


@sound('vesper_hurt', 3)
def _(rng, i):
    n, p = .5, 2 ** rng.uniform(-.15, .15)
    return mix((0, 1, shriek(rng, curve(n, (0, 980 * p), (.05, 1500 * p), (n, 600 * p), log=True), .7) * curve(n, (0, 0), (.015, 1), (.25, .6), (n, 0))), (0, .7, fabric(i, .9)))


@sound('vesper_death')
def _(rng, i):
    n = 2.
    voice = shriek(rng, curve(n, (0, 900), (.25, 1250), (1.1, 700), (n, 180), log=True), .7) * curve(n, (0, 0), (.05, 1), (1.1, .6), (n, 0))
    return room(rng, mix((0, 1, voice), (1.3, .9, thump(.5, 105, 48, .3)), (1.32, .8, cloth(rng, .5, 200, 1300)), (1.45, .5, bronze(rng, 440, 2.2, 1.9, .8, .3)), (1.75, .3, bronze(rng, 440, 1.8, 1.4, .8, .3))), 1.2, .2)


# ---- the belfry: the Verger ------------------------------------------------------------------------
def crypt_voice(rng, pitch, open_at):
    """A deep breath in an empty helm."""
    seconds = len(pitch) / SR
    x = throat(rng, pitch * (1 + .04 * wander(rng, seconds, 6)), .7, .8)
    x = formants(x, (260, 70, 1), (610, 110, .8), (1500, 260, .4)) * (1 - .4 * open_at) + formants(x, (480, 110, 1), (900, 150, .9), (2400, 320, .4)) * open_at
    return drive(x * 2.2 + .5 * modes_through(x, (331, 517, 893)), 1.4)


def modes_through(x, freqs):
    return sum(bandpass(x, f * .985, f * 1.015) for f in freqs) * 2


@sound('verger_step', 3)
def _(rng, i):
    return layers((0, 0, boot('stone', i, .66)), (0, -3, take('sole', i, .68)),
                  (.013, -8, iron_chain(rng, .22, 5, 1500, .5)), (.02, -9, rustle(i, .72)))


@sound('verger_swing', 3)
def _(rng, i):
    return layers((0, 0, whoosh(rng, .5, 95, 620, .5, .9, 2., -3)), (.05, -6, fabric(i, .8)), (.18, -9, bronze(rng, 587, .5, .5, .2, .2)))


@sound('verger_guard', 2)
def _(rng, i):
    return layers((0, 0, wood(rng, 150, .14, .4)), (0, -2, impact('Wood_heavy', i, .72)), (.002, -5, steel(rng, 520, .3, .5)), (0, -5, thump(.25, 130, 62, .14)))


@sound('verger_slam')
def _(rng, i):
    return room(rng, drive(mix((0, 1.1, thump(.9, 110, 42, .5)), (0, 1.4, stone(rng, 1.6, .4)), (0, .7, bronze(rng, D4, 2.6, 2.2, 1)), (.03, .9, rubble(rng, .8, 130, 300, 3400))), 1.5), .9, .18, 3400)


@sound('verger_hurt', 3)
def _(rng, i):
    n, p = .7, 2 ** rng.uniform(-.1, .12)
    voice = crypt_voice(rng, curve(n, (0, 95 * p), (.08, 128 * p), (n, 70 * p), log=True), curve(n, (0, .5), (.1, 1), (n, .1))) * curve(n, (0, 0), (.03, 1), (.3, .7), (n, 0))
    return room(rng, mix((0, 1, voice), (0, .5, steel(rng, 640, .3, .5))), .8, .2, 2800)


@sound('verger_wake')
def _(rng, i):
    # Armour straightens for 1.3 s; the staff strikes at 1.6 s with a bell of its own.
    n = 1.6
    breath = crypt_voice(rng, curve(n, (0, 48), (n, 74), log=True), np.full(frames(n), .15)) * hump(n, .6, 1.3)
    plates = [(.15 + .2 * k + .05 * rng.random(), .45, steel(rng, 480 + 60 * k, .14, .3, .05)) for k in range(6)]
    return room(rng, mix((0, .9, breath), *plates, (.1, .7, cloth(rng, 1.2, 180, 1400)), (1.6, .9, thump(.5, 105, 50, .3))), 1.2, .25)


@sound('verger_death')
def _(rng, i):
    n = 2.2
    voice = crypt_voice(rng, curve(n, (0, 110), (.4, 125), (1.3, 82), (n, 34), log=True), curve(n, (0, .8), (.5, 1), (n, 0))) * curve(n, (0, 0), (.06, 1), (1.2, .7), (n, 0))
    fall = [(1.95 + .13 * k, .7 * .85 ** k, steel(rng, 300 + 90 * k, .4, .6, .04)) for k in range(5)]
    return room(rng, mix((0, 1, voice), (1.33, .8, sweep(noise(rng, 1.4, -1), curve(1.4, (0, 2600), (1.4, 500), log=True), .5) * hump(1.4, .15, 1.2) * 1.8), (1.95, 1, thump(.7, 90, 40, .4)), *fall, (2.2, .5, bronze(rng, D4 / 2, 3., 3., .6))), 1.4, .22)


# ---- the belfry: Curfew ---------------------------------------------------------------------------
def tower_voice(rng, pitch, open_at):
    """A throat of bronze: the giant's voice ringing the partials of a great bell."""
    x = huge_voice(rng, pitch, open_at, .8)
    return drive(x * .8 + 1.1 * modes_through(x, (110, 220, 262, 330, 440, 660)), 1.5)


@sound('curfew_wake')
def _(rng, i):
    # Chains slip, one groan at 1.1 s, and the howl from 2.07 s on.
    n = 3.6
    groan = tower_voice(rng, curve(n, (0, 30), (1.1, 44), (1.9, 34), (2.1, 66), (2.6, 78), (n, 40), log=True), curve(n, (0, 0), (1.9, .1), (2.1, 1), (3., .8), (n, 0)))
    level = curve(n, (0, .1), (1.1, .4), (1.9, .12), (2.07, 1), (3., .85), (n, 0))
    return room(rng, mix((0, 1.1, groan * level), (.2, .7, iron_chain(rng, 1.7, 26, 480, 1.6)), (1.5, .8, thump(.8, 90, 40, .5)), (2.07, .9, bronze(rng, D4 / 2, 3.4, 4., .8, 1.))), 1.8, .24, 3000)


@sound('curfew_toll')
def _(rng, i):
    return room(rng, drive(mix((0, 1, bronze(rng, D4 / 4, 5., 6., 1.1, .7)), (0, .8, bronze(rng, D4 / 2, 5., 5., .8, .7)), (0, .9, thump(1.2, 90, 37, .8)), (0, .5, sweep(noise(rng, 1.6, -2), curve(1.6, (0, 200), (1.6, 1300), log=True), .7) * decay(1.6, 1.5, .02) * 1.6)), 1.5), 1.8, .18, 3600)


@sound('curfew_call')
def _(rng, i):
    n = 1.4
    voice = tower_voice(rng, curve(n, (0, 58), (.2, 84), (.9, 76), (n, 44), log=True), curve(n, (0, .3), (.2, 1), (.9, .8), (n, .1))) * curve(n, (0, 0), (.08, 1), (.9, .8), (n, 0))
    return room(rng, mix((0, 1, voice), (.1, .6, whoosh(rng, 1.1, 260, 1500, .3, .8, 1.4))), 1.4, .2, 3000)


@sound('curfew_chain', 2)
def _(rng, i):
    return room(rng, layers((0, 0, iron_chain(rng, .7, 15, 540, 1.5)), (0, -6, whoosh(rng, .7, 120, 520, .5)), (.05, -9, heavy_grind(rng, .5) * hump(.5))), .5, .12)


@sound('curfew_fist', 2)
def _(rng, i):
    return room(rng, drive(mix((0, 1.2, thump(1., 112, 38, .6, .07)), (0, 1.5, stone(rng, 1.9, .5)), (0, .5, bronze(rng, 174, 1.8, 1.4, 1)), (.03, 1, rubble(rng, 1., 170, 260, 3600))), 1.7), .9, .16, 3300)


@sound('curfew_crack')
def _(rng, i):
    shards = [(.04 + .05 * k + .03 * rng.random(), .55 * .88 ** k, steel(rng, 700 + 170 * k * rng.random(), .25, .4, .05)) for k in range(8)]
    return room(rng, mix((0, 1, click(rng, .1, 700, 7000, .03)), (0, 1.1, stone(rng, 1.2, .3)), (0, .8, bronze(rng, 233, 2., 1.2, 1.2)), (0, .8, thump(.4, 150, 58, .22)), *shards, (.02, .8, rubble(rng, .7, 150, 900, 6000))), .8, .16)


@sound('curfew_crash')
def _(rng, i):
    bounce = [(.52, .6, bronze(rng, D4 / 4, 2.4, 2.4, .8, .7)), (.52, .7, thump(.6, 95, 42, .4)), (.86, .35, thump(.5, 92, 44, .3))]
    return room(rng, drive(mix((0, 1, bronze(rng, D4 / 4, 5., 5.5, 1.2, .8)), (0, 1.5, thump(1.6, 105, 34, .95, .09)), (0, 1.6, stone(rng, 2.1, .6)), (.04, 1.2, rubble(rng, 1.7, 230, 220, 3800)), (0, .5, steel(rng, 300, 1.2, 1.6)), *bounce), 1.8), 1.6, .2, 3400)


@sound('curfew_spin', loop=True)
def _(rng, i):
    n = 1.8
    k = n + .4
    t = clock(k)
    turn = .5 + .5 * np.sin(TAU * 4 / n * t)
    scrape = sweep(noise(rng, k, -1.5), 480 * 2 ** (.8 * turn), .6) * (.35 + turn) * 2.4
    hum = sum(a * np.sin(TAU * round(f * n) / n * t) for f, a in ((D4 / 4, .5), (D4 / 2, .5), (D4 / 2 * 1.19, .3), (D4, .3))) * (.45 + .55 * turn)
    return seamless(mix((0, 1, scrape), (0, .9, hum), (0, 1, grains(rng, k, 120, 300, 2600, (.003, .012))), (0, .8, bandpass(noise(rng, k, -3), 45, 130) * (.4 + turn) * 2)), .4)


@sound('curfew_hurt', 3)
def _(rng, i):
    n, p = .9, 2 ** rng.uniform(-.08, .14)
    voice = tower_voice(rng, curve(n, (0, 82 * p), (.1, 118 * p), (n, 52 * p), log=True), curve(n, (0, .6), (.12, 1), (n, .2))) * curve(n, (0, 0), (.03, 1), (.4, .8), (n, 0))
    return room(rng, mix((0, 1, voice), (0, .35, bronze(rng, 311 * p, 1.4, 1., .7, .3))), .9, .16, 3300)


@sound('curfew_death')
def _(rng, i):
    # It rises and tolls to both sides at 0.8 and 1.33 s; the fall at 2.6 s is another sound.
    n = 2.7
    voice = tower_voice(rng, curve(n, (0, 90), (.5, 112), (1.6, 84), (n, 30), log=True), curve(n, (0, .8), (.6, 1), (n, 0))) * curve(n, (0, 0), (.06, 1), (1.7, .7), (n, 0))
    return room(rng, mix((0, 1, voice), (.8, .8, bronze(rng, D4 / 2, 4.2, 4.5, 1, .8)), (1.33, .8, bronze(rng, D4 / 4 * 1.5, 3.8, 4.5, 1, .8)), (.3, .5, iron_chain(rng, 1.8, 22, 500, 1.5))), 1.8, .22, 3400)


@sound('clockwork', loop=True)
def _(rng, i):
    # The works behind the wall: one slow tick and tock to the bar.
    n = 4.
    parts = []
    for k in range(4):
        parts += [(k * 1. + .02, .8 if k % 2 == 0 else .55, wood(rng, 300 if k % 2 == 0 else 235, .07)), (k * 1. + .05, .3, steel(rng, 900, .08, .12)), (k * 1. + .5, .22, wood(rng, 520, .03, .1))]
    works = mix(*parts, seconds=n + .4)
    loop = works[: frames(n)].copy()
    loop[: len(works) - len(loop)] += works[len(loop):]
    creak = seamless(bandpass(noise(rng, n + .6, -2), 120, 520) * (1 + .6 * wander(rng, n + .6, 3)), .6)[: len(loop)] * .22
    return loop + creak


# ---- the vault ---------------------------------------------------------------------------------
@sound('stone_slide', loop=True)
def _(rng, i):
    n = 1.6
    k = n + .4
    grind = sweep(noise(rng, k, -2), 420 * 2 ** (.4 * wander(rng, k, 14)), .7) * (1 + .5 * wander(rng, k, 26)) * 2.6
    return seamless(mix((0, 1, grind), (0, .6, bandpass(noise(rng, k, -3), 60, 180) * 2), (0, 1.2, grains(rng, k, 110, 700, 3600, (.003, .01)))), .4)


@sound('stone_stop', 2)
def _(rng, i):
    return room(rng, mix((0, .9, thump(.5, 110, 52, .24)), (0, 1.6, stone(rng, 1.6, .4)), (.02, 1, rubble(rng, .35, 100, 400, 3000))), .6, .2)


@sound('stone_knock', 2)
def _(rng, i):
    return mix((0, 1, stone(rng, 1.3, .3)), (0, .8, thump(.2, 150, 80, .1)), (.08, .4, stone(rng, 1.4, .2)))


@sound('stone_lock')
def _(rng, i):
    return room(rng, mix((0, 1.3, thump(.6, 90, 38, .4)), (0, 1.1, stone(rng, 2.1, .4)), (.05, .5, glass(D5, 1.6, 1.4)), (.05, .4, glass(A5, 1.6, 1.3))), .7, .2)


@sound('stone_return')
def _(rng, i):
    return mix((0, .9, whoosh(rng, .5, 300, 2000, .6, .7)), (.3, 1, stone(rng, 1.6)), (.3, 1, thump(.3, 120, 55, .18)), (.05, .5, glass(A5, .7, .5)), (.12, .5, glass(D6, .7, .5)))


@sound('vane_turn', 2)
def _(rng, i):
    n = .42
    creak = np.zeros(frames(n + .1))
    t = .01
    while t < n:
        tick = modes(.06, [(640, .03, 1), (1010, .024, .7), (1930, .015, .5)], rng, .04)
        at = frames(t)
        creak[at:at + len(tick)] += (tick * hump(1., .4)[min(SR - 1, int(SR * t / n))])[: len(creak) - at]
        t += rng.uniform(.009, .016)
    return mix((0, .5, creak), (0, .9, cloth(rng, .4, 200, 1500)), (.03, .8, whoosh(rng, .4, 240, 900, .5, .7)), (.38, .9, wood(rng, 240, .1)), (0, .7, wood(rng, 480, .06)))


@sound('wheel_spin', loop=True)
def _(rng, i):
    n = 1.2
    k = n + .3
    t = clock(k)
    blades = (.5 + .5 * np.sin(TAU * 10 / n * t)) ** 2
    whirr = sweep(noise(rng, k, -1.5), 700 * 2 ** (.8 * blades), .5) * (.3 + blades) * 2
    tick = mix(*[(j * n / 5, .5, wood(rng, 880, .025, .08)) for j in range(7)], seconds=k)
    return seamless(mix((0, 1, whirr), (0, .5, tick)), .3)


def heavy_grind(rng, seconds):
    x = sweep(noise(rng, seconds, -1.5), 380 * 2 ** (.5 * wander(rng, seconds, 11)), .8) * (1 + .45 * wander(rng, seconds, 21)) * 2.6
    return mix((0, 1, x), (0, .7, bandpass(noise(rng, seconds, -3), 50, 150) * 2), (0, 1.1, grains(rng, seconds, 70, 400, 2600, (.004, .014))))


@sound('gate_open')
def _(rng, i):
    n = 1.6
    lift = heavy_grind(rng, n) * curve(n, (0, .2), (.15, .8), (1.2, 1), (n, .3))
    chain = [(.08 + .12 * k + .02 * rng.random(), .3, steel(rng, 760, .12, .2, .06)) for k in range(12)]
    return room(rng, mix((0, 1, thump(.4, 95, 45, .25)), (0, .7, stone(rng, 1.8)), (0, 1, lift), *chain, (n - .04, 1.2, thump(.5, 88, 40, .3)), (n - .04, 1, stone(rng, 1.9, .4))), .8, .2, 3500)


@sound('gate_close')
def _(rng, i):
    # The slab drops for 0.45 s.
    drop = heavy_grind(rng, .45) * curve(.45, (0, .3), (.45, 1.1))
    return room(rng, drive(mix((0, .8, drop), (.44, 1.2, thump(1., 105, 42, .55, .07)), (.44, 1.8, stone(rng, 1.9, .5)), (.45, 1.1, bandpass(noise(rng, .4, -2), 150, 1700) * decay(.4, .28) * 3), (.47, .9, rubble(rng, .8, 120, 300, 3200))), 1.7),
                1., .22, 3200)


@sound('iris_open')
def _(rng, i):
    # Eight petals fold up over 2.4 s, then the well breathes.
    petals = [(.09 * k, .55, stone(rng, 1.5 + .1 * k, .4)) for k in range(8)] + [(1.75 + .09 * k, .7, stone(rng, 1.8, .4)) for k in range(8)]
    n = 2.5
    grind = heavy_grind(rng, n) * hump(n, .5, .8)
    gale = sweep(noise(rng, 2.6, -1.5), curve(2.6, (0, 160), (.7, 1300), (2.6, 600), log=True), .8) * curve(2.6, (0, 0), (.5, 1.4), (2.6, 0)) * 2.6
    return room(rng, mix((0, .9, grind), *petals, (0, 1, thump(1., 70, 30, .7)), (2.3, 1.2, gale), (2.4, 1.2, thump(1.2, 75, 28, .9))), 1.4, .22)


@sound('vent_wake', 2)
def _(rng, i):
    n = 1.
    return mix((0, 1, sweep(noise(rng, n, -2), curve(n, (0, 140), (.35, 800), (n, 420), log=True), .8) * hump(n, .35, 1.2) * 3), (0, .8, thump(.4, 85, 42, .25)), (.03, .4, rubble(rng, .3, 60, 600, 3500)))


@sound('updraft', loop=True)
def _(rng, i):
    # Wind over a stone throat: two soft resonances above a low rush.
    n = 7.
    k = n + 1.5
    x = mix((0, 1, breeze(rng, k, 330, .8, .3, .8, -3)), (0, .45, sweep(noise(rng, k, 0), D4 * 2 ** (.05 * wander(rng, k, 1)), .06) * 2.2), (0, .3, sweep(noise(rng, k, 0), A4 * 2 ** (.05 * wander(rng, k, 1)), .05) * 2),
            (0, .35, breeze(rng, k, 1700, .5, .4, 1.3, -1)))
    return seamless(x, 1.5)


@sound('urn_break', 3)
def _(rng, i):
    # Initial fracture, then smaller pieces skipping across the stone.
    shards = [(.06 + rng.random() ** 2 * .5, rng.uniform(-18, -10),
               impact('Glass_medium', i+k, rng.uniform(1.25, 1.7), .11)) for k in range(6)]
    return layers((0, 0, impact('Glass_medium', i, .68)), (.005, -4, impact('Wood_light', i, .84)),
                  (.008, -6, stone(rng, .88)), (.025, -9, rubble(rng, .45, 145, 1100, 5800)), *shards)


@sound('seed_hum', loop=True)
def _(rng, i):
    n = 4.
    t = clock(n)
    def whole(f): return round(f * n) / n
    x = sum(a * np.sin(TAU * whole(f) * t) * (.6 + .4 * np.sin(TAU * r * t / n + r)) for f, a, r in ((D5, .4, 2), (A5, .35, 3), (D6, .25, 5), (E6, .15, 4), (FS6, .12, 7)))
    air = seamless(sweep(noise(rng, n + .8, 0), 4200 * 2 ** (.3 * wander(rng, n + .8, 2)), .3), .8)[: len(t)]
    return x * .6 + air * .5


@sound('seed_reveal')
def _(rng, i):
    run = [(.1 * k, .6, glass(f, 1.6, 1.3)) for k, f in enumerate((D5, E5, A5, D6, E6, A6))]
    return room(rng, mix(*run, (0, .7, whoosh(rng, 1.1, 400, 3500, .6, .7, 1.4))), 1., .25)


@sound('switch_strike')
def _(rng, i):
    return mix((0, 1, stone(rng, .9)), (0, .7, glass(D5, .8, .6)), (0, .5, glass(D5 * 1.5, .7, .5)), (0, .7, thump(.15, 180, 90, .09)))


@sound('tablet')
def _(rng, i):
    return room(rng, mix((0, .5, glass(D5, 1.2, 1.)), (.1, .4, glass(A5, 1.1, .9)), (0, .6, whoosh(rng, .8, 500, 1600, .4, .6, 1.5))), .8, .25)


# ---- training ground ---------------------------------------------------------------------------
@sound('straw_hit', 3)
def _(rng, i):
    return layers((0, 0, strike(i, 1.17)), (.004, -3, boot('grass', i, 1.15)),
                  (.012, -5, take('sand', i, 1.26, .28)), (.01, -6, impact('Wood_heavy', i, .78)))


@sound('dummy_fall')
def _(rng, i):
    n = .55
    creak = sum(.5 * modes(n, [(f, .3, 1)], rng, .02) for f in (310, 475)) * (np.sin(phase(curve(n, (0, 34), (n, 18)))) > .5) * .3
    return mix((0, .6, creak), (.42, .7, thump(.35, 120, 58, .17)), (.42, 1.4, wood(rng, 260, .1)), (.44, .7, grains(rng, .3, 220, 1500, 7000, (.001, .005), lambda x: 1 - x)), (.66, .5, thump(.2, 100, 50, .12)))


@sound('bullseye')
def _(rng, i):
    return room(rng, layers(*[(k * .085, -k, chime(key, .72 + .09*k))
                              for k, key in enumerate((69, 74, 78, 81))]), .7, .15)


# ---- places ------------------------------------------------------------------------------------
@sound('wind_highland', loop=True)
def _(rng, i):
    # Stereo trees further back, wheat at the feet. The two gust patterns drift apart.
    def field(name):
        x, rate = soundfile.read(FOLEY / f'{name}.ogg')
        return signal.resample_poly(x, SR, rate)

    trees = lowpass(field('breeze'), 5200)
    wheat = bandpass(field('wheat'), 480, 9600)
    k = len(trees) / SR
    gust = (1 + .32 * wander(rng, k, .21))[:, None]
    return seamless(layers((0, 0, trees * gust), (0, -5, wheat)), 5.)


@sound('bird', 7)
def _(rng, i):
    # Leave the approach and the natural pause between calls intact.
    song, rate = soundfile.read(FOLEY / f'song{i}.flac')
    return signal.resample_poly(song, SR, rate)


@sound('fire', loop=True)
def _(rng, i):
    n = 8.
    k = n + 1
    flame = bandpass(noise(rng, k, -2), 110, 700) * (1 + .5 * wander(rng, k, 6)) * 1.1
    crackle = grains(rng, k, 16, 900, 5200, (.001, .006)) * 1.6
    pops = grains(rng, k, 1.6, 500, 1700, (.004, .012)) * 2
    return seamless(mix((0, 1, flame), (0, .25, bandpass(noise(rng, k, 0), 1800, 6000) * (1 + .6 * wander(rng, k, 9))), (0, 1, crackle), (0, 1, pops)), 1.)


@sound('vault_air', loop=True)
def _(rng, i):
    # Cold air standing in long halls, with a hint of the missing wind.
    n, sides = 24., []
    k = n + 5
    drift = wander(rng, k, .15)
    for _ in range(2):
        low = bandpass(noise(rng, k, -3), 60, 190) * 1.1
        hall = sum(a * sweep(noise(rng, k, 0), f * 2 ** (.02 * wander(rng, k, .4)), .035) * (1 + .7 * wander(rng, k, .25)) for f, a in ((D4 / 2, 5), (A4 / 2, 5), (D4, 5.5), (A4, 3), (C5, 2)))
        sides.append(low * (1 + .3 * drift) + hall + .5 * breeze(rng, k, 700, .6, .7, .3))
    return seamless(np.stack(sides, 1), 5.)


@sound('drip', 5)
def _(rng, i):
    n, f = .12, rng.uniform(900, 1900)
    drop = tone(f * (1 + .9 * clock(n) / n)) * decay(n, .09, .002)
    return room(rng, mix((0, 1, drop), (.02, .25, click(rng, .03, 2000, 7000, .01))), 1.8, .5, 3500)


# ---- water -------------------------------------------------------------------------------------
def bubbles(rng, seconds, density, low, high):
    """Small drops of air: each one a short tone that rises as it closes."""
    parts = []
    for _ in range(int(seconds * density)):
        n, f = rng.uniform(.03, .09), rng.uniform(low, high)
        parts.append((rng.uniform(0, seconds - n), rng.uniform(.15, 1) ** 2, tone(f * (1 + rng.uniform(.2, .8) * clock(n) / n)) * decay(n, n * .8, .003)))
    return mix(*parts, seconds=seconds)


@sound('surf', loop=True)
def _(rng, i):
    # Three waves of different length: each rises, breaks and runs back over the sand.
    n, x = 21., []
    k = n + 4
    for at, long, strength in ((.5, 6.5, 1.), (7.4, 5.6, .72), (13.2, 7.4, .9), (20.6, 4.2, .6)):
        long = min(long, k - at)
        body = sweep(noise(rng, long, -2), curve(long, (0, 170), (long * .38, 620), (long, 260), log=True), 1.3) * hump(long, .38, 1.5) * 2.4
        hiss = bandpass(noise(rng, long, -.6), 1500, 7600) * curve(long, (0, 0), (long * .34, .05), (long * .42, .6), (long * .6, .3), (long, 0))
        x.append((at, strength, body + hiss))
    return seamless(mix((0, .34, breeze(rng, k, 260, .8, .4, .3, -3)), *x, seconds=k), 4.)


@sound('brook', loop=True)
def _(rng, i):
    n = 9.
    k = n + 1.5
    rush = bandpass(noise(rng, k, -1.4), 260, 2600) * (1 + .22 * wander(rng, k, 3)) * .8
    return seamless(mix((0, 1, rush), (0, .3, bandpass(noise(rng, k, 0), 2600, 7000) * (1 + .4 * wander(rng, k, 7))), (0, .55, bubbles(rng, k, 26, 380, 1500))), 1.5)


@sound('step_water', 6)
def _(rng, i):
    # Roll off wind in the location recording, retaining the small scattering drops.
    splash = bandpass(take('wade', i, 1.12, .35), 215, 8200)
    return soften_peaks(layers((0, -2, splash), (0, -2, take('slosh', i, 1.13, .31)),
                               (0, -5, lowpass(take('sole', i % 4), 460))))


@sound('splash')
def _(rng, i):
    return layers((0, 0, take('slosh', 4, .72)), (0, -4, take('crash', 0, 1.42, .75)),
                  (.09, -6, take('splash', 0, .77)), (.33, -10, take('water', 3, .68)))


@sound('plunge_water', 2)
def _(rng, i):
    # A fall from high up: the slap, a deep hole in the water, then the spray rains down.
    return layers((0, 0, take('crash', 0, .84 + .095*i)), (0, -4, take('slosh', 4, .58)),
                  (.016, -7, take('splash', 1, .61 + .09*i)), (0, -6, take('water', 3-i, .47)),
                  (.036, -6, thump(.7, 103 - 8*i, 39, .52)), (.12, -8, take('splash', 3, .59 + .04*i)),
                  (.56, -7, take('splash', 0, .56)), (.96, -12, take('water', i, .64)))


@sound('swim_stroke', 3)
def _(rng, i):
    # One calm pull with both arms: water folds over water.
    return layers((0, 0, lowpass(take('slosh', (1, 2, 3)[i], .82), 5500)),
                  (.05, -5, lowpass(take('water', i, .78), 4200)),
                  (.115, -6, fade(take('wade', i + 1, .74), .12, .135)))


@sound('swim_kick', 3)
def _(rng, i):
    return layers((0, 0, take('slosh', (0, 3, 5)[i], .97)), (.023, -4, take('wade', i + 3, .94)))


@sound('water_out', 2)
def _(rng, i):
    return layers((0, 0, take('splash', i, .92)), (.15, -6, take('wade', i, .8)),
                  (.44, -10, take('water', 2+i, .91)), (.89, -16, take('splash', 2, 1.24)))


@sound('drown')
def _(rng, i):
    # Hands beat the surface, then it closes, and only air comes up.
    n = 3.
    beat = mix(*[(at, k, bandpass(noise(rng, .4, -.8), 350, 4800) * decay(.4, .13, .006)) for at, k in ((.05, 1.), (.38, .85), (.66, .9), (.98, .6))])
    under = lowpass(noise(rng, n, -2.6), 420) * hump(n, .55, 1.4) * 1.5
    return mix((0, 1, beat), (0, .8, under), (.1, .6, bubbles(rng, 1., 30, 500, 1600)), (1., 1., bubbles(rng, 1.9, 24, 130, 620)))


# ---- the animals of the island -----------------------------------------------------------------
def call(rng, n, pitch, open_=(700, 1500, 2900), rough=.4, breath=.15, wob=(.02, 9)):
    """A throat of any size: pitch as (time, Hz) points, open_ the three resonances of the mouth."""
    f = curve(n, *pitch, log=True) * (1 + wob[0] * wander(rng, n, wob[1]))
    x = throat(rng, f, rough, .6)
    a, b, c = open_
    y = formants(x, (a, a * .22, 1), (b, b * .16, .9), (c, c * .14, .45))
    return drive(y * 2.2 + breath * bandpass(noise(rng, n, -1), a, c * 1.4), 1.3)


def whistle(rng, n, pitch, second=.18, air=.05):
    f = curve(n, *pitch, log=True)
    p = phase(f)
    return (np.sin(p) + second * np.sin(2 * p) + .05 * np.sin(3 * p) + air * 6 * sweep(noise(rng, n, 0)[:len(f)], f, .2)) * .5


@sound('deer_call', 2)
def _(rng, i):
    # A short, dry bark of alarm.
    n = .34
    return room(rng, call(rng, n, ((0, 330 + 40 * i), (.06, 470 + 40 * i), (n, 250)), (620, 1350, 2800), .75, .3) * decay(n, .4, .012), .5, .1)


@sound('stag_roar')
def _(rng, i):
    n = 2.1
    v = call(rng, n, ((0, 92), (.3, 138), (1.3, 128), (n, 74)), (430, 980, 2300), .85, .2, (.05, 7))
    return room(rng, v * curve(n, (0, 0), (.15, .8), (.9, 1), (n, 0)), 1.2, .22)


@sound('goat_bleat', 3)
def _(rng, i):
    n = (.7, .5, .95)[i]
    p = (1., 1.22, .86)[i]
    v = call(rng, n, ((0, 300 * p), (.08, 390 * p), (n * .7, 360 * p), (n, 250 * p)), (850, 1750, 3000), .55, .12)
    shake = 1 + .55 * np.sin(TAU * 11.5 * clock(n)) * np.minimum(1, clock(n) / .12)
    return v * shake * curve(n, (0, 0), (.04, 1), (n * .75, .85), (n, 0))


@sound('wolf_howl', 3)
def _(rng, i):
    n = (3.6, 3., 4.2)[i]
    p = (1., 1.19, .89)[i]
    f = ((0, 210 * p), (.35, 390 * p), (.8, 415 * p), (n * .72, 400 * p), (n, 240 * p))
    v = .8 * whistle(rng, n, f, .5, .02) + .35 * call(rng, n, f, (460, 900, 2100), .3, .05, (.012, 6))
    return room(rng, v * curve(n, (0, 0), (.3, .7), (1.1, 1), (n * .7, .8), (n, 0)), 2.6, .5)


@sound('wolf_growl', 3)
def _(rng, i):
    n = (1.1, .9, 1.3)[i]
    v = bark_voice(rng, curve(n, (0, 58), (n * .5, 76 + 7 * i), (n, 52), log=True), curve(n, (0, .1), (n * .5, .35), (n, .1)), .98)
    return v * hump(n, .45, .9) * (1 + .6 * np.sin(TAU * 27 * clock(n)))


@sound('wolf_bite', 3)
def _(rng, i):
    n = .4
    v = call(rng, n, ((0, 190), (.05, 330 + 30 * i), (n, 140)), (640, 1300, 2700), .95, .35) * decay(n, .3, .01)
    return mix((0, 1, v), (.09, .8, click(rng, .05, 1400, 6000, .02)), (.09, .6, wood(rng, 520, .04, .12)))


@sound('wolf_hurt', 2)
def _(rng, i):
    n = .5
    return call(rng, n, ((0, 620), (.05, 1050 + 90 * i), (.2, 800), (n, 420)), (900, 2000, 3400), .3, .1) * decay(n, .5, .01)


@sound('bear_roar', 2)
def _(rng, i):
    n = (2.2, 1.7)[i]
    v = huge_voice(rng, curve(n, (0, 60), (.3, 104 - 8 * i), (n * .6, 92), (n, 44), log=True), curve(n, (0, .1), (.35, 1), (n * .65, .9), (n, .1)), .98)
    return room(rng, v * curve(n, (0, 0), (.18, .9), (n * .6, 1), (n, 0)), 1.1, .22)


@sound('bear_growl', 3)
def _(rng, i):
    n = (1., 1.3, .8)[i]
    return huge_voice(rng, curve(n, (0, 48), (n * .4, 66 + 5 * i), (n, 42), log=True), curve(n, (0, 0), (n * .5, .3), (n, 0)), .95) * hump(n, .4, 1.1)


@sound('boar_grunt', 4)
def _(rng, i):
    n = .22 + .05 * (i % 2)
    one = lambda k: call(rng, n, ((0, 84 * k), (.05, 118 * k), (n, 70 * k)), (330, 860, 1900), .95, .5, (.1, 20)) * decay(n, .26, .012)
    return mix((0, 1, one(1.)), (.24, .7, one(.9))) if i % 2 else one(1.1)


@sound('boar_squeal', 2)
def _(rng, i):
    n = .85
    return shriek(rng, curve(n, (0, 420), (.12, 880 + 80 * i), (.5, 760), (n, 380), log=True), .7) * curve(n, (0, 0), (.04, 1), (.6, .8), (n, 0)) * .7


@sound('fox_bark', 2)
def _(rng, i):
    n = .3
    y = lambda k: call(rng, n, ((0, 520 * k), (.05, 900 * k), (n, 430 * k)), (980, 2100, 3600), .6, .3) * decay(n, .26, .008)
    return room(rng, mix((0, 1, y(1.)), (.34, .8, y(1.06)), (.7, .7, y(.97))) if i else y(1.1), .9, .18)


@sound('small_squeak', 3)
def _(rng, i):
    n = .16
    return whistle(rng, n, ((0, 2300 + 260 * i), (.05, 3300 + 260 * i), (n, 2100)), .3, .2) * hump(n, .3, 1.2)


@sound('snuffle', 3)
def _(rng, i):
    parts = []
    for k in range(5): parts.append((.13 * k + .02 * rng.random(), rng.uniform(.5, 1), bandpass(noise(rng, .1, -1), 700, 3200) * hump(.1, .4, 1.5)))
    return mix(*parts)


@sound('hoof', 5)
def _(rng, i):
    return soften_peaks(layers((0, 0, take('trot', i, 1.15)), (.002, -4, boot('grass', i, 1.38, .15)),
                           (0, -8, boot('plank', i, 1.5, .13))))


@sound('paw', 4)
def _(rng, i):
    return soften_peaks(layers((0, 0, lowpass(boot('grass', i, 1.45, .145), 3300)),
                           (.006, -7, take('sand', i, 1.61, .11))))


@sound('adder_hiss', 2)
def _(rng, i):
    n = (1.2, .8)[i]
    return bandpass(noise(rng, n, .3), 2600, 9500) * curve(n, (0, 0), (.08, 1), (n * .6, .75), (n, 0)) * (1 + .2 * wander(rng, n, 20)) * .8


@sound('crab_click', 4)
def _(rng, i):
    parts = [(k * .055 + .012 * rng.random(), rng.uniform(.6, 1), modes(.05, [(1900 + 220 * i, .016, 1), (3650, .011, .6), (5400, .007, .4)], rng, .08) * .6) for k in range(2 + i % 3)]
    return mix(*parts)


@sound('frog_croak', 4)
def _(rng, i):
    n, k = (.42, .3, .55, .36)[i], (1., 1.3, .8, 1.12)[i]
    pulse = np.clip(np.sin(TAU * (31 + 5 * i) * clock(n)), 0, 1) ** 2
    v = (np.sin(phase(np.full(frames(n), 610. * k))) + .6 * np.sin(phase(np.full(frames(n), 1240. * k)))) * pulse
    return v * hump(n, .4, .8) * .6


@sound('seal_bark', 3)
def _(rng, i):
    n = .5
    one = lambda k: call(rng, n, ((0, 170 * k), (.08, 250 * k), (n, 150 * k)), (520, 1150, 2300), .85, .3, (.06, 14)) * decay(n, .55, .02)
    return room(rng, mix((0, 1, one(1.)), (.52, .85, one(1.05))) if i % 2 else one(.9), .8, .14)


@sound('duck_quack', 4)
def _(rng, i):
    n = .19
    one = lambda k: call(rng, n, ((0, 230 * k), (.04, 285 * k), (n, 205 * k)), (1050, 2050, 3100), .7, .2) * decay(n, .24, .006)
    calls = 1 + i % 3
    return mix(*[(.23 * k, .95 ** k, one(1.06 - .05 * k)) for k in range(calls)])


@sound('gull_cry', 4)
def _(rng, i):
    n = (.75, .5, 1., .6)[i]
    v = call(rng, n, ((0, 760), (.09, 1450 + 90 * i), (n * .5, 1180), (n, 700)), (1500, 2700, 4300), .35, .12, (.03, 14)) * curve(n, (0, 0), (.04, 1), (n * .7, .7), (n, 0))
    return room(rng, mix((0, 1, v), (n * .85, .7, v[: frames(n * .7)])) if i % 2 == 0 else v, 1.2, .2)


@sound('raven_caw', 4)
def _(rng, i):
    n = (.42, .36, .55, .3)[i]
    one = call(rng, n, ((0, 300), (.07, 390 - 20 * i), (n, 270)), (980, 1650, 3300), 1., .55, (.08, 40)) * curve(n, (0, 0), (.02, 1), (n * .7, .8), (n, 0))
    return room(rng, mix((0, 1, one), (n + .12, .9, one)) if i in (0, 3) else one, 1., .18)


@sound('eagle_cry', 2)
def _(rng, i):
    n = 1.5
    v = whistle(rng, n, ((0, 2300), (.1, 3050 + 160 * i), (.8, 2500), (n, 1750)), .35, .16) * curve(n, (0, 0), (.05, 1), (.8, .7), (n, 0)) * (1 + .3 * np.sin(TAU * 21 * clock(n)))
    return room(rng, v, 2.6, .5)


@sound('heron_croak', 2)
def _(rng, i):
    n = .48
    return room(rng, call(rng, n, ((0, 260), (.06, 330 - 30 * i), (n, 190)), (760, 1500, 2900), 1., .5, (.12, 34)) * decay(n, .6, .015), .9, .16)


def wing(i, speed):
    return layers((0, 0, highpass(rustle(i, speed * 1.74), 450)),
                  (.008, -6, take('swish', i, speed * .83, .125)))


@sound('wing_flap', 4)
def _(rng, i):
    return wing(i, 1.)


@sound('flock_up', 2)
def _(rng, i):
    # Overlapping pairs of beats at different rates as the flock pulls away.
    birds = []
    for k in range(7):
        speed = rng.uniform(1.13, 1.7)
        start = rng.uniform(0, .26)
        beat = wing(k % 4, speed)
        for j in range(6):
            birds.append((start + j * .28 / speed, .65 ** j, beat))
    return mix(*birds)


@sound('fish_leap', 3)
def _(rng, i):
    return layers((0, 0, take('slosh', (0, 3, 5)[i], 1.21)), (.017, -5, take('water', i, 1.39)))


@sound('dolphin_talk', 3)
def _(rng, i):
    clicks = chirr(rng, .5, ((0, 1), (3600, 5200)), ((0, .6, 1), (18, 90, 40)))
    n = .55
    w = whistle(rng, n, ((0, 5200), (.2, 8200 - 700 * i), (n, 6000)), .1, .02) * hump(n, .5, 1.2)
    return mix((0, .7, clicks), (.3 + .1 * i, .5, w))


@sound('dolphin_blow', 2)
def _(rng, i):
    n = .6
    return bandpass(noise(rng, n, -.6), 500, 6500) * curve(n, (0, 0), (.03, 1), (.18, .5), (n, 0)) * (1 + .3 * wander(rng, n, 25))


@sound('roast', 1)
def _(rng, i):
    # Fat drips into the embers.
    n = 2.4
    hiss = bandpass(noise(rng, n, .1), 2600, 9500) * (.35 + .4 * np.abs(wander(rng, n, 5))) * curve(n, (0, 0), (.15, 1), (1.9, .7), (n, 0))
    return mix((0, 1, hiss), (.1, .8, grains(rng, 2.1, 42, 900, 5200, (.001, .006))), (.1, .5, grains(rng, 2.1, 7, 500, 1700, (.004, .012))))


@sound('skin', 1)
def _(rng, i):
    return mix((0, 1, cloth(rng, .4, 240, 1900)), (.16, .9, bandpass(noise(rng, .36, -1), 900, 5200) * hump(.36, .5, 1.6) * .6), (.45, .7, fabric(1, .8)))


# ---- the monsters of the night: earth that moves, with a hollow voice in it ---------------------
def soil(rng, seconds, amount=130, low=110, high=1500, fall=1.2):
    """Loose earth: many soft, dull grains over a low scrape."""
    return grains(rng, seconds, lambda x: amount * (1 - x) ** fall + 4, low, high, (.006, .03), lambda x: (1 - x) ** .8) * .9 \
        + bandpass(noise(rng, seconds, -3), 60, 420) * hump(seconds, .3, 1.2) * (1 + .5 * wander(rng, seconds, 14)) * 1.6


def hollow(rng, seconds, path, rough=.5, peak=.3):
    """A voice like wind in a burrow: a rough low tone, and the resonances of the hole it comes from."""
    glide = curve(seconds, *path, log=True) * 2 ** (.05 * wander(rng, seconds, 9))
    phase = 2 * np.pi * np.cumsum(glide) / SR
    buzz = sum(np.sin(k * phase + k * k) / k ** .8 for k in range(1, 12)) * (1 + rough * wander(rng, seconds, 34))
    body = bandpass(buzz, 90, 420) + .7 * bandpass(buzz, 620, 980) + .35 * bandpass(buzz, 1700, 2500)
    breath = sweep(noise(rng, seconds, -1.4), curve(seconds, *((t, f * 7) for t, f in path), log=True), .9) * 1.1
    return (body * .42 + breath * .8) * hump(seconds, peak, 1.3)


@sound('umber_rise')
def _(rng, i):
    n = 1.9
    crackle = mix(*[(rng.uniform(0, .8), rng.uniform(.3, .7), stone(rng, rng.uniform(1.6, 2.6))) for _ in range(5)])
    return mix((0, .9, soil(rng, 1.7, 170, 90, 1300, .7)), (0, .8, thump(.7, 62, 30, .4)), (.05, .6, crackle), (.55, .8, hollow(rng, 1.2, [(0, 48), (.5, 86), (1.2, 60)])), seconds=n)


@sound('umber_dive')
def _(rng, i):
    return mix((0, .7, hollow(rng, .7, [(0, 92), (.7, 50)])), (.22, 1, soil(rng, .9, 190, 100, 1500, 1.6)), (.42, 1, thump(.5, 80, 34, .3)), seconds=1.2)


@sound('umber_dig', 3)
def _(rng, i):
    return soil(rng, .5 + .06 * i, 120, 130, 1700, 1.4)


@sound('umber_growl', 3)
def _(rng, i):
    lift = (1., 1.12, .9)[i % 3]
    return room(rng, hollow(rng, 1.05, [(0, 58 * lift), (.35, 96 * lift), (1.05, 52 * lift)], .7, .35), .7, .14)


@sound('umber_fear', 2)
def _(rng, i):
    # A thin whine, drawn back through the hole.
    n = .8
    glide = curve(n, (0, 190), (.18, 330 + 30 * (i % 2)), (n, 150), log=True) * 2 ** (.06 * wander(rng, n, 18))
    phase = 2 * np.pi * np.cumsum(glide) / SR
    return room(rng, (np.sin(phase) + .5 * np.sin(2 * phase + 1) + .3 * np.sin(3.01 * phase)) * hump(n, .28, 1.4) * .4 + hollow(rng, n, [(0, 90), (n, 60)]) * .5, .7, .16)


@sound('umber_swipe', 2)
def _(rng, i):
    return mix((0, 1, whoosh(rng, .42, 240, 1500, .42)), (.12, .5, soil(rng, .4, 90, 200, 2200, 2.)))


@sound('umber_step', 4)
def _(rng, i):
    return layers((0, 0, boot('gravel', i, .74)), (.003, -3, lowpass(take('sole', i, .58), 650)),
                  (.025, -6, take('sand', i, .8, .32)))


@sound('umber_hurt', 3)
def _(rng, i):
    return mix((0, .8, hollow(rng, .5, [(0, 130 + 12 * i), (.12, 170), (.5, 80)], .8, .16)), (0, .7, soil(rng, .4, 130, 200, 2400, 2.2)), (0, .5, stone(rng, 1.5)))


@sound('umber_death')
def _(rng, i):
    n = 2.3
    fallen = mix(*[(.5 + rng.random() ** 1.5 * 1., rng.uniform(.3, .8), stone(rng, rng.uniform(1.3, 2.4))) for _ in range(9)])
    return room(rng, mix((0, 1, hollow(rng, 1.3, [(0, 88), (.25, 140), (1.3, 34)], .7, .18)), (.45, 1, soil(rng, 1.6, 180, 90, 1600, 1.3)), (.62, .9, thump(.6, 70, 32, .35)), (0, .6, fallen), seconds=n), .8, .14)


# ---- the satchel -------------------------------------------------------------------------------
@sound('satchel_open')
def _(rng, i):
    return layers((0, 0, rustle(1, .97)), (.009, -6, recording('metalClick', .84, .12)),
                  (.045, -5, take('leather', 2, 1.13)))


@sound('satchel_shut')
def _(rng, i):
    return layers((0, 0, rustle(3, 1.05)), (.014, -6, take('leather', 0, 1.25)),
                  (.124, -2, impact('Soft_heavy', 2, 1.17, .24)), (.129, -8, recording('metalLatch', .89, .16)))


@sound('page_turn', 3)
def _(rng, i):
    return soften_peaks(lowpass(take('page', i, 1.32, .34), 8400))


@sound('satchel_put')
def _(rng, i):
    return layers((0, 0, rustle(2, 1.34)), (.033, -4, recording('beltHandle1', 1.13, .23)),
                  (.056, -9, chime(74, .4)))


@sound('item_take', 2)
def _(rng, i):
    return layers((0, -1, rustle(i, 1.53)), (.033, -3, chime(74 + i*2, .49)),
                  (.105, -6, chime(81, .55)))


@sound('eat', 3)
def _(rng, i):
    # A bite, and two quick ones after it.
    bite = lambda k: mix((0, k, grains(rng, .12, 260, 900, 5200, (.002, .009), lambda x: (1 - x) ** 1.2)), (0, .4 * k, thump(.09, 190, 120, .04)))
    return mix((0, 1, bite(1.)), (.17 + .02 * i, .55, bite(.8)), (.31 + .02 * i, .4, bite(.7)))


@sound('coffer_open')
def _(rng, i):
    return room(rng, layers((0, -3, recording('metalLatch', .74)), (.08, -4, take('leather', 1, .65)),
                            (.142, -6, lowpass(take('leather', 0, .72), 2550)),
                            (.562, -2, impact('Wood_heavy', 2, .68)), (.58, -8, recording('beltHandle2', .9))),
                .45, .08)


@sound('coffer_locked')
def _(rng, i):
    return layers((0, 0, recording('metalLatch', .82, .21)), (.014, -3, impact('Wood_light', 1, .68)),
                  (.163, -3, recording('metalClick', .67)), (.184, -5, impact('Wood_light', 2, .71)))


@sound('torch_light')
def _(rng, i):
    # Flint, then the cloth catches.
    n = 1.3
    strike = click(rng, .2, 2500, 9000, .02) * 1.2 + grains(rng, .2, 300, 3000, 9000, (.001, .004), lambda x: 1 - x) * .6
    catch = sweep(noise(rng, 1.1, -1.6), curve(1.1, (0, 260), (.22, 1500), (1.1, 420), log=True), 1.2) * hump(1.1, .2, 1.3) * 3
    crackle = grains(rng, 1., 46, 900, 5200, (.002, .012), lambda x: (1 - x) ** .6)
    return mix((0, .6, strike), (.1, 1, catch), (.12, .8, thump(.4, 120, 60, .25)), (.25, .6, crackle), seconds=n)


@sound('torch_out')
def _(rng, i):
    n = .8
    hiss = bandpass(noise(rng, n, 0), 1800, 9000) * decay(n, .5, .02)
    puff = sweep(noise(rng, .5, -2), curve(.5, (0, 700), (.5, 170), log=True), 1.) * hump(.5, .15, 1.4) * 2.4
    return mix((0, .5, hiss), (0, 1, puff))


@sound('camp_rest')
def _(rng, i):
    # Three soft notes of the call, as if somebody hummed them into the fire: A D E.
    n = 5.
    voice = lambda f, t: modes(n - t, [(f, 2.6, 1), (f * 2.002, 1.7, .3), (f * 3.01, .9, .12), (f * .5, 2.2, .35)], rng, .001) * .4
    return room(rng, mix((0, .8, voice(A4 / 2, 0)), (.55, .9, voice(D5 / 2, .55)), (1.15, 1., voice(E5 / 2, 1.15)), seconds=n), 2.2, .35)


@sound('crickets', loop=True)
def _(rng, i):
    # Four of them, each with its own pace and place, over the still air of the night.
    n = 16.
    k = n + 1
    parts = [(0, .16, bandpass(noise(rng, k, -2.5), 120, 900) * (1 + .4 * wander(rng, k, .7)))]
    for f, rate, gap, level in ((4300, 34, .92, 1.), (3850, 29, 1.23, .7), (4750, 40, .71, .55), (3300, 23, 1.7, .5)):
        t = rng.uniform(0, gap)
        while t < k - .5:
            m = rng.uniform(.28, .42)
            c = np.arange(int(m * SR)) / SR
            chirp = np.sin(2 * np.pi * f * (1 + .004 * rng.uniform(-1, 1)) * c) * np.clip(np.sin(2 * np.pi * rate * c), 0, 1) ** 1.5 * np.sin(np.pi * c / m) ** .5
            parts.append((t, level * rng.uniform(.7, 1.) * .32, chirp))
            t += gap * rng.uniform(.85, 1.3)
    return seamless(mix(*parts, seconds=k), 1.)


@sound('owl', 3)
def _(rng, i):
    # Hoo, hu-hu, hooo.
    def hoot(f, m):
        c = np.arange(int(m * SR)) / SR
        pitch = f * (1 + .05 * np.exp(-c * 14) - .03 * c / m)
        phase = 2 * np.pi * np.cumsum(pitch) / SR
        shape = np.minimum(1, c / .05) * np.minimum(1, (m - c) / .12)
        return (np.sin(phase) + .16 * np.sin(2 * phase) + .06 * np.sin(3 * phase)) * shape * .5
    f = (392, 370, 415)[i % 3]
    calls = ((0, .34), (.72, .13), (.92, .13), (1.2, .62)) if i % 3 != 1 else ((0, .5), (.95, .7))
    return room(rng, mix(*[(t, 1., hoot(f * (1 if m > .2 else 1.02), m)) for t, m in calls]), 1.8, .4)


@sound('waterfall', loop=True)
def _(rng, i):
    # A river that falls sixty metres: a deep steady rumble, a broad roar, and gusts of spray.
    n = 12.
    k = n + 2
    rumble = bandpass(noise(rng, k, -3.5), 38, 190) * (1 + .3 * wander(rng, k, 1.2)) * 1.5
    roar = bandpass(noise(rng, k, -1.8), 170, 1900) * (1 + .16 * wander(rng, k, 2.5))
    spray = bandpass(noise(rng, k, -.4), 2200, 8200) * (1 + .5 * wander(rng, k, 4)) * .22
    return seamless(mix((0, 1, rumble), (0, 1, roar), (0, 1, spray), (0, .22, bubbles(rng, k, 18, 180, 620))), 2.)


def lungs(rng, n, path, peak, voice):
    """Breath of something far too large: air through stone, with a low note that bends along."""
    air = sweep(noise(rng, n, -2.4), curve(n, *path, log=True), 1.1) * hump(n, peak, 1.25) * 3
    throat = sweep(noise(rng, n, -.5), curve(n, *((t, f * 2.7) for t, f in path), log=True), .16) * hump(n, peak, 1.6) * 1.5
    glide = curve(n, *voice, log=True) * 2 ** (.03 * wander(rng, n, 1.5))
    phase = 2 * np.pi * np.cumsum(glide) / SR
    note = (np.sin(phase) + .5 * np.sin(2 * phase + .7) + .22 * np.sin(3 * phase)) * hump(n, peak, 1.7) * (1 + .25 * wander(rng, n, 5)) * .34
    return room(rng, mix((0, 1, air), (0, .5, throat), (0, .8, note)), 2.6, .3)


@sound('sink_inhale')
def _(rng, i):
    return lungs(rng, 4.6, [(0, 130), (2.6, 330), (4.6, 520)], .68, [(0, 36.7), (4.6, 55)])


@sound('sink_exhale')
def _(rng, i):
    return lungs(rng, 9.5, [(0, 620), (1.6, 420), (9.5, 95)], .2, [(0, 73.4), (2., 55), (9.5, 34)])


# ---- build -------------------------------------------------------------------------------------
# ---- the lighthouse: glass, brass and light -----------------------------------------------------------------
@sound('mirror_turn', 2)
def _(rng, i):
    # A bearing that has not been oiled for years, a detent, and the disc that hums after it.
    n = .8
    squeak = sweep(noise(rng, n, -.5), curve(n, (0, 900 + 130 * i), (.3, 1700 + 200 * i), (.5, 1200), (n, 1000), log=True), .12) * hump(n, .36, 2.4) * 2.2
    return room(rng, mix((0, .5, squeak), (.46, .6, modes(.3, [(620, .05, 1), (1480, .04, .6), (2700, .02, .4)], rng, .05)), (.47, .34, glass((D5, E5)[i], 1.2, .8))), .7, .16)


@sound('shell_light')
def _(rng, i):
    # Light has no sound. If it had one, it would bloom like this.
    n = 1.6
    air = sweep(noise(rng, n, -1), curve(n, (0, 500), (.35, 3200), (n, 1800), log=True), .5) * hump(n, .2, 1.6)
    return room(rng, mix((0, .5, air), *[(.05 + .06 * k, .3 / (1 + .3 * k), glass(f, 1.6, 1.5)) for k, f in enumerate((D5, A5, E6))]), 1.3, .24)


@sound('shell_lock')
def _(rng, i):
    # Teeth of brass that close, and the pearl that answers.
    teeth = [(.02 * k, .5 + .06 * k, modes(.12, [(1500 + 170 * k, .022, 1), (3900, .012, .5)], rng, .06)) for k in range(6)]
    return room(rng, mix(*teeth, (.13, .9, modes(.5, [(310, .1, 1), (740, .09, .7), (1630, .06, .4)], rng, .03)), (.13, .5, thump(.4, 130, 58, .2)), (.16, .5, glass(A5, 1.8, 1.6)), (.24, .36, glass(D6, 1.8, 1.6))), 1.1, .2)


@sound('glass_unfold')
def _(rng, i):
    # One leaf after the other.
    leaves = [(.055 * k + .012 * rng.random(), .55, glass(f, .7, .5)) for k, f in enumerate((D5, E5, G5, A5, C6, D6, E6, FS6, A6, D7))]
    return room(rng, mix(*leaves, (0, .3, sweep(noise(rng, .9, -1), curve(.9, (0, 1200), (.9, 5200), log=True), .5) * hump(.9, .6, 1.6))), .9, .2)


@sound('glass_fold')
def _(rng, i):
    leaves = [(.042 * k + .012 * rng.random(), .5, glass(f, .5, .35)) for k, f in enumerate((A6, E6, D6, C6, A5, G5, E5, D5))]
    return room(rng, mix(*leaves, (.3, .5, modes(.3, [(420, .06, 1), (980, .05, .6)], rng, .05))), .7, .16)


@sound('glass_ring', 2)
def _(rng, i):
    # A blow on thick glass: a crack that never comes, and a long, blind note.
    k = (1., 1.13)[i]
    return room(rng, mix((0, .7, click(rng, .05, 1800, 9000, .02)), (0, .8, modes(1.4, [(742 * k, .7, 1), (1986 * k, .5, .7), (3720 * k, .3, .5), (5900 * k, .14, .3)], rng, .01))), .9, .16)


@sound('feather_ring', 2)
def _(rng, i):
    # A thin vane of brass tips over.
    k = (1., 1.12)[i]
    return room(rng, mix((0, .7, click(rng, .05, 1200, 6000, .02)), (0, .7, modes(.9, [(1175 * k, .4, 1), (2650 * k, .28, .7), (4300 * k, .2, .5), (6900 * k, .1, .3)], rng, .012)), (.09, .5, modes(.2, [(560, .04, 1), (1310, .03, .5)], rng, .05))), .7, .13)


@sound('foghorn')
def _(rng, i):
    # Two notes, a fifth apart, and the whole room with them.
    n = 4.2
    env = curve(n, (0, 0), (.16, .8), (.5, 1), (2.7, .95), (3.2, 0), (n, 0))
    def reed(f): return lowpass(saw(np.full(frames(n), f) * (1 + .003 * wander(rng, n, 5)) * curve(n, (0, .93), (.2, 1), (2.8, 1), (3.2, .95), (n, .95))), curve(n, (0, 260), (.4, 900), (2.6, 760), (n, 200)).max())
    body = drive(reed(73.42) + .7 * reed(110.) + .35 * reed(146.83), 1.6) * env
    return room(rng, mix((0, .9, body), (0, .34, bandpass(noise(rng, n, -1), 200, 1500) * env), (3.0, .3, bandpass(noise(rng, 1., -1), 300, 2400) * hump(1., .2, 1.4))), 2.6, .34, 2600)


# ---- the Lamplighter ---------------------------------------------------------------------------------------------
@sound('lamp_glint', 2)
def _(rng, i):
    # The warning: a spark on glass. It is heard twice before the darts.
    return room(rng, mix((0, .7, glass((A6, E6)[i], 1., .8)), (.03, .5, glass(D7, .9, .7)), (0, .3, click(rng, .04, 4000, 11000, .015))), .8, .2)


@sound('lamp_dart', 2)
def _(rng, i):
    n = .5
    hiss = sweep(noise(rng, n, 0), curve(n, (0, 6500 + 600 * i), (.12, 3200), (n, 1100), log=True), .4) * curve(n, (0, 0), (.01, 1), (.2, .5), (n, 0))
    return mix((0, .9, hiss), (0, .5, glass(E6, .5, .3)), (0, .4, thump(.18, 300, 120, .08)))


@sound('lamp_band')
def _(rng, i):
    # The second warning, much lower: something is gathering along the floor.
    n = 1.2
    hum = lowpass(saw(curve(n, (0, 98), (n, 147), log=True)), 900) * curve(n, (0, 0), (.9, 1), (1.12, 1), (n, 0))
    return room(rng, mix((0, .7, hum), (0, .5, sweep(noise(rng, n, -1), curve(n, (0, 400), (n, 2600), log=True), .4) * curve(n, (0, 0), (1.1, 1), (n, 0)))), .7, .14)


@sound('lamp_sweep')
def _(rng, i):
    n = 1.9
    move = curve(n, (0, 0), (.08, .7), (.85, 1), (1.7, .5), (n, 0))
    hum = lowpass(saw(curve(n, (0, 131), (.85, 165), (n, 117), log=True) * (1 + .004 * wander(rng, n, 9))), 1500) * move
    return room(rng, mix((0, .6, hum), (0, .7, sweep(noise(rng, n, -.5), curve(n, (0, 900), (.85, 3600), (n, 700), log=True), .5) * move)), .9, .16)


@sound('lamp_clear')
def _(rng, i):
    # The light goes through him: a chord that opens, and a breath.
    n = 2.2
    breath = formants(noise(rng, n, -1) * hump(n, .3, 1.4), (620, 90, 1.), (1180, 140, .7), (2500, 260, .3))
    return room(rng, mix(*[(.04 * k, .36, glass(f, 2., 1.8)) for k, f in enumerate((D5, FS5, A5, E6))], (.1, .5, breath)), 1.6, .24)


@sound('lamp_hurt', 2)
def _(rng, i):
    n = .8
    voice = throat(rng, curve(n, (0, (196, 175)[i]), (.12, (233, 208)[i]), (n, 131), log=True), .34, .5) * curve(n, (0, 0), (.03, 1), (.4, .6), (n, 0))
    inside = formants(voice, (540, 90, 1.), (980, 120, .8), (2300, 240, .35))
    return room(rng, mix((0, .9, inside), (0, .5, modes(1., [(742, .5, 1), (1986, .3, .6)], rng, .01))), .9, .18)


# ---- the overgrown crypt -----------------------------------------------------------------------------------------
@sound('root_shrink', 2)
def _(rng, i):
    # Something soft pulls itself out of a wall: small wet cracks that hurry, and a breath drawn in.
    n = 1.3
    pull = sweep(noise(rng, n, -1.2), curve(n, (0, 260 + 30 * i), (.4, 900), (n, 420), log=True), .8) * curve(n, (0, 0), (.3, 1), (1., .4), (n, 0)) * (1 + .5 * wander(rng, n, 26))
    snaps = [(.05 + 1.0 * (k / 16) ** 1.4, .32, wood(rng, 330 + 260 * rng.random(), .03, .12)) for k in range(16)]
    return room(rng, mix((0, .8, pull), (.1, .5, cloth(rng, .9, 240, 1500)), *snaps), .9, .16, 3600)


@sound('root_grow', 2)
def _(rng, i):
    # And comes back, slowly: fibres that stretch, each a little higher than the one before.
    n = 2.2
    creep = bandpass(noise(rng, n, -1.6), 160, 1100) * hump(n, .55, 1.3) * (1 + .6 * wander(rng, n, 12)) * 1.6
    fibres = [(.1 + 1.7 * k / 13 + .06 * rng.random(), .22, lowpass(saw(curve(.24, (0, 96 + 9 * k + 6 * i), (.24, 150 + 13 * k), log=True) * (1 + .06 * wander(rng, .24, 60))), 1300) * hump(.24, .5, 2)) for k in range(13)]
    return room(rng, mix((0, .8, creep), *fibres), 1., .18, 3000)


@sound('root_seam')
def _(rng, i):
    # Under the floor something runs from one side to the other.
    n = 1.3
    run = bandpass(noise(rng, n, -2.2), 60, 420) * curve(n, (0, 0), (.2, .7), (1.15, 1), (n, 0)) * 2.4 * (1 + .5 * wander(rng, n, 22))
    grit = rubble(rng, n, 130, 700, 5200, .2) * curve(n, (0, .2), (1.2, 1), (n, 0))
    return room(rng, mix((0, 1., run), (0, .5, grit)), .8, .12, 3400)


@sound('root_lash')
def _(rng, i):
    n = .9
    burst = [(k * .022, .6, stone(rng, .8 + .5 * rng.random(), .3)) for k in range(6)]
    return room(rng, mix((0, .9, thump(.5, 150, 46, .2)), (0, .9, whoosh(rng, .5, 300, 2600, .3, .9)), (.02, .6, rubble(rng, .8, 120)), *burst), 1., .18, 4200)


@sound('thorn_gather', 1)
def _(rng, i):
    # The crown shakes itself.
    n = .8
    leaves = sum(bandpass(noise(rng, n, -.4), lo, hi) * hump(n, at, 2.4) for lo, hi, at in ((1400, 5200, .35), (2400, 9000, .6)))
    return room(rng, mix((0, .9, leaves * (1 + .8 * wander(rng, n, 34))), (.1, .3, wood(rng, 540, .04)), (.34, .3, wood(rng, 610, .04))), .5, .1)


@sound('thorn_fan', 2)
def _(rng, i):
    shots = [(.012 * k, .5, whoosh(rng, .34, 900 + 90 * k, 5200 + 160 * k, .2, .5)) for k in range(6)]
    return room(rng, mix((0, .7, wood(rng, 260 + 30 * i, .05)), (0, .5, thump(.2, 220, 90, .08)), *shots), .6, .1)


@sound('grave_knock')
def _(rng, i):
    # Three knocks from below. The last one waits a little.
    def knock(level): return mix((0, level * .7, thump(.5, 150, 70, .2)), (0, level * .9, stone(rng, 1.5, .4)), (0, level * .5, wood(rng, 330, .08)))
    return lowpass(room(rng, mix((0, .9, knock(1.)), (.42, .8, knock(.9)), (1.12, .9, knock(1.))), 1.6, .34, 2400), 2600)


@sound('casket_fall')
def _(rng, i):
    n = 2.2
    teeth = [(.5 + .13 * k, .5 - .07 * k, stone(rng, 1.3, .3)) for k in range(5)]
    return room(rng, mix((0, 1., thump(1.1, 120, 30, .5)), (0, .9, stone(rng, 2.6, .7)), (.02, .6, rubble(rng, 1.6, 150)), *teeth), 1.8, .28, 3600)


@sound('drum_turn')
def _(rng, i):
    # A heavy door on a post: a turn, a tick for every slit, and it falls into its notch.
    n = 1.
    turn_ = lowpass(saw(curve(n, (0, 58), (.4, 82), (.8, 66), (n, 50), log=True) * (1 + .04 * wander(rng, n, 30))), 620) * curve(n, (0, 0), (.1, 1), (.75, .8), (n, 0))
    ticks = [(.1 + .12 * k, .4, wood(rng, 720 - 24 * k, .03, .1)) for k in range(5)]
    return room(rng, mix((0, .6, turn_), *ticks, (.8, .9, wood(rng, 210, .1, .4)), (.8, .4, stone(rng, 1.2, .3))), .9, .16, 3600)


@sound('lamp_hood', 1)
def _(rng, i):
    return room(rng, mix((0, .4, whoosh(rng, .28, 300, 1700, .6, .6)), (.2, .7, steel(rng, 520, .3, .7) * .8), (.2, .5, click(rng, .2, 900, 5000, .02))), .7, .14)


@sound('glove_break')
def _(rng, i):
    # Stone lets go, and iron rings behind it.
    n = 2.6
    links = [(.35 + .11 * k + .04 * rng.random(), .4 - .03 * k, steel(rng, 380 + 60 * (k % 3), .35, .6)) for k in range(9)]
    return room(rng, mix((0, 1., thump(.8, 160, 40, .3)), (0, 1., stone(rng, 1.8, .6)), (.0, .8, rubble(rng, 1.9, 190)), *links), 1.5, .24, 4400)


@sound('chain_run')
def _(rng, i):
    # A chain runs down a hole, faster and faster, until there is no more of it.
    n = 3.4
    at, links = 0., []
    gap = .15
    while at < 2.7:
        links.append((at, .28 + .1 * rng.random(), steel(rng, 300 + 140 * rng.random(), .22, .4)))
        at += gap
        gap = max(.026, gap * .93)
    return room(rng, mix((0, .7, lowpass(noise(rng, n, -2.4), 240) * curve(n, (0, 0), (2.4, 1), (2.8, .3), (n, 0)) * 2), *links, (2.8, .9, thump(.6, 110, 34, .3))), 2., .3, 3600)


@sound('sink_fall')
def _(rng, i):
    # Far away a piece of the land lets go: it cracks, it falls for a long time, and it arrives.
    n = 6.
    slide = bandpass(noise(rng, n, -2.2), 40, 900) * curve(n, (0, 0), (.3, .5), (2.4, .9), (3.4, 1), (n, 0)) * 2 * (1 + .5 * wander(rng, n, 5))
    blocks = [(2.6 + 1.6 * (k / 14) ** 1.5, .7 - .03 * k, mix((0, .8, thump(.7, 110 + 30 * rng.random(), 36, .3)), (0, .6, stone(rng, 1.6 + rng.random(), .5)))) for k in range(14)]
    return room(rng, mix((0, .8, stone(rng, 1.4, .4)), (.16, .6, stone(rng, 1.1, .3)), (0, .9, slide), (2.4, .6, rubble(rng, 2.6, 160, 180, 2600)), *blocks), 2.6, .34, 2600)


# ---- the Forge Peaks ----------------------------------------------------------------------------------------------------
@sound('ice_ring', 3)
def _(rng, i):
    # Thick ice, struck: a dry knock, and then it sings.
    tones = [(0, .30 / (k + 1) ** .6, glass(f * (1 + .012 * i), 1.6, .9 / (1 + .5 * k))) for k, f in enumerate((932, 1487, 2215, 3140))]
    return room(rng, mix((0, .5, stone(rng, .5, .12)), *tones, (.02, .12, rubble(rng, .4, 30, 2200, 7800))), 1.2, .2, 5200)


@sound('ice_break')
def _(rng, i):
    # It gives way at the top first, and arrives in a thousand pieces.
    n = 2.4
    split = [(.02 * k + .012 * rng.random(), .5 - .06 * k, stone(rng, .5 + .1 * k, .1)) for k in range(5)]
    shards = [(.12 + .9 * rng.random() ** 1.6, .10 + .10 * rng.random(), glass(1300 + 3600 * rng.random(), .5, .12 + .2 * rng.random())) for _ in range(46)]
    return room(rng, mix(*split, (.08, .55, rubble(rng, 1.3, 170, 900, 8200)), *shards, (.16, .6, thump(.4, 150, 50, .16)), (.7, .25, rubble(rng, 1., 60, 1800, 8600))), 1.7, .24, 5200)


@sound('rope_brake')
def _(rng, i):
    # A block of wood lets go of a steel cable, and the cable passes it on, all the way down.
    n = 3.2
    groan = lowpass(saw(curve(n, (0, 74), (.7, 96), (n, 60), log=True) * (1 + .06 * wander(rng, n, 18))), 700) * curve(n, (0, 0), (.1, 1), (.7, .7), (1., 0), (n, 0))
    hum = [(1. + .22 * k, .26 - .04 * k, steel(rng, 128 * (k + 1) ** 1.02, 1.5, 2.)) for k in range(5)]
    return room(rng, mix((0, .5, groan), (.94, .9, wood(rng, 170, .12, .4)), (.96, .5, stone(rng, 1.1, .3)), *hum, (2.3, .4, thump(.7, 90, 36, .3))), 1.8, .26, 3600)


@sound('gard_groan', 2)
def _(rng, i):
    # He has knelt there for a very long time.
    n = 1.9
    voice = throat(rng, curve(n, (0, 54 + 5 * i), (.6, 74 + 6 * i), (n, 48), log=True), .5, .55) * curve(n, (0, 0), (.25, 1), (1.3, .8), (n, 0))
    creak = [(.15 + .19 * k, .34, wood(rng, 190 + 34 * k, .06)) for k in range(8)]
    return room(rng, mix((0, .9, formants(voice, (300, 70, 1.), (590, 90, .8), (1400, 200, .25))), *creak), 1.3, .22, 2400)


@sound('gard_hurt', 2)
def _(rng, i):
    n = 1.2
    voice = throat(rng, curve(n, (0, 84 + 9 * i), (.14, 120 + 9 * i), (n, 54), log=True), .55, .45) * curve(n, (0, 0), (.03, 1), (.6, .6), (n, 0))
    return room(rng, mix((0, .9, formants(voice, (360, 80, 1.), (720, 100, .8), (1650, 220, .3))), (0, .5, wood(rng, 150, .16, .5)), (.05, .4, cloth(rng, .8))), 1.2, .2, 2700)


@sound('gard_tired')
def _(rng, i):
    # A long breath out, and leaves that fall after it.
    n = 2.2
    breath = bandpass(noise(rng, n, -1.4), 200, 1300) * curve(n, (0, 0), (.3, 1), (1.4, .4), (n, 0)) * 1.8
    voice = throat(rng, curve(n, (0, 62), (n, 40), log=True), .5, .8) * curve(n, (0, 0), (.2, .8), (1.2, .3), (n, 0))
    leaves = [(.6 + 1.3 * rng.random(), .16, bandpass(noise(rng, .1, 0), 2200, 7000) * hump(.1, .3, 2)) for _ in range(14)]
    return room(rng, mix((0, .7, breath), (0, .6, formants(voice, (280, 70, 1.), (560, 90, .6))), *leaves), 1.1, .18, 3000)


# ---- the forge in the snow ------------------------------------------------------------------------------------------------
@sound('blast_air', loop=True)
def _(rng, i):
    # Air that is pressed through a pipe as thick as a leg.
    n = 4.
    k = n + .8
    pipe = sweep(noise(rng, k, -1.6), 520 * 2 ** (.35 * wander(rng, k, 2.4)), .4) * 2.2
    hiss = bandpass(noise(rng, k, -.4), 1500, 6200) * (.7 + .3 * wander(rng, k, 5)) * .5
    return seamless(mix((0, 1, pipe), (0, .5, hiss), (0, .5, lowpass(noise(rng, k, -3), 130) * 2.4)), .8)


@sound('ice_melt', 2)
def _(rng, i):
    # It ticks, it runs, and it begins to drip.
    n = 1.6
    ticks = [(.05 + 1.2 * rng.random(), .16 + .1 * rng.random(), glass(1500 + 2200 * rng.random(), .3, .05)) for _ in range(12)]
    drops = [(.4 + 1.1 * rng.random(), .3, modes(.1, [(900 + 900 * rng.random(), .035, 1)], rng)) for _ in range(10)]
    run = bandpass(noise(rng, n, -.6), 900, 5200) * curve(n, (0, 0), (.4, .7), (1.2, .5), (n, 0)) * (1 + .5 * wander(rng, n, 14)) * .5
    return room(rng, mix((0, .7, run), *ticks, *drops), .9, .16)


@sound('ice_grow', 2)
def _(rng, i):
    # Cold closes over water: a creak that climbs, and needles.
    n = 1.
    creak = lowpass(saw(curve(n, (0, 150 + 20 * i), (n, 420), log=True) * (1 + .08 * wander(rng, n, 50))), 2600) * curve(n, (0, 0), (.3, .7), (.8, .9), (n, 0)) * .5
    needles = [(.1 + .8 * rng.random(), .2, glass(2400 + 2600 * rng.random(), .35, .09)) for _ in range(16)]
    return room(rng, mix((0, .6, creak), *needles, (.86, .5, stone(rng, .5, .1))), .9, .18)


@sound('snow_fall')
def _(rng, i):
    # A flap, and a cartload of snow comes down.
    n = 1.9
    fall = bandpass(noise(rng, n, -1.4), 160, 2600) * curve(n, (0, 0), (.12, .4), (.5, 1), (1.1, .5), (n, 0)) * 2 * (1 + .3 * wander(rng, n, 9))
    return room(rng, mix((0, .6, steel(rng, 240, .16, .3)), (0, .5, wood(rng, 210, .1, .3)), (.05, .9, fall), (.62, .6, thump(.5, 80, 34, .2))), .7, .12, 3000)


@sound('metal_pour')
def _(rng, i):
    # Heavy and bright at once: it glugs, it spits, it roars a little.
    n = 2.8
    body = lowpass(noise(rng, n, -2.6), 420) * curve(n, (0, 0), (.25, 1), (2., .7), (n, 0)) * 2.6 * (1 + .4 * wander(rng, n, 7))
    glug = [(.12 + .22 * k + .06 * rng.random(), .5 - .03 * k, modes(.3, [(130 + 60 * rng.random(), .1, 1), (260 + 80 * rng.random(), .06, .5)], rng)) for k in range(10)]
    spit = [(.2 + 2.3 * rng.random(), .16, bandpass(noise(rng, .05, 0), 2500, 8000) * decay(.05, .05, .002)) for _ in range(40)]
    hiss = bandpass(noise(rng, n, -.4), 1800, 7000) * curve(n, (0, 0), (.4, .5), (2., .4), (n, 0)) * .4
    return room(rng, mix((0, .9, body), *glug, *spit, (0, .6, hiss)), 1.4, .2, 3600)


@sound('metal_seethe', loop=True)
def _(rng, i):
    n = 4.
    k = n + .8
    low = lowpass(noise(rng, k, -2.8), 260) * (1 + .4 * wander(rng, k, 4)) * 2.2
    spit = [(k * rng.random() * .95, .12 + .1 * rng.random(), bandpass(noise(rng, .06, 0), 2200, 8200) * decay(.06, .06, .002)) for _ in range(26)]
    return seamless(mix((0, .9, low), *spit, (0, .3, bandpass(noise(rng, k, -.8), 700, 2600) * (1 + .5 * wander(rng, k, 9)) * .5), seconds=k), .8)


@sound('metal_ping', 3)
def _(rng, i):
    # Iron on its way through a field of sand: one small high note.
    return room(rng, mix((0, .6, steel(rng, 1180 + 170 * i, .5, .7)), (0, .3, stone(rng, .4, .1)), (.02, .2, rubble(rng, .3, 20, 1800, 6400))), .8, .18, 5200)


@sound('metal_quench')
def _(rng, i):
    # Cold on hot: a crack, and a cloud.
    n = 2.2
    steam = bandpass(noise(rng, n, -.2), 1100, 9000) * curve(n, (0, 0), (.04, 1), (.5, .6), (n, 0)) * (1 + .3 * wander(rng, n, 22))
    ticks = [(.1 + 1.4 * rng.random(), .2, steel(rng, 1500 + 1500 * rng.random(), .08, .12)) for _ in range(14)]
    return room(rng, mix((0, .9, steam), (0, .6, thump(.25, 200, 70, .1)), (0, .5, lowpass(noise(rng, n, -2.4), 400) * curve(n, (0, 0), (.06, 1), (1., .3), (n, 0)) * 1.8), *ticks), 1.1, .16, 6000)


@sound('metal_set')
def _(rng, i):
    # One low note: now it carries.
    return room(rng, mix((0, .8, steel(rng, 98, 2.2, 2.6, .004)), (0, .4, steel(rng, 147, 1.6, 2., .004)), (0, .6, thump(.6, 90, 42, .3)), (.0, .3, stone(rng, 1., .2))), 1.6, .24, 3200)


@sound('ring_pierce')
def _(rng, i):
    # Skin gives way, bronze answers.
    return room(rng, mix((0, .5, cloth(rng, .12, 700, 5200)), (0, .8, chime(74, 1.3)), (.004, .4, steel(rng, 1175, .3, .5))), 1., .2, 6000)


@sound('ring_row')
def _(rng, i):
    # All of them at once, one after the other.
    return room(rng, mix(*[(.07 * k, .55, chime(note, 1.8)) for k, note in enumerate((69, 74, 77, 81, 86))], (.34, .5, steel(rng, 294, 1.2, 1.6))), 1.8, .28)


@sound('anvil_ring')
def _(rng, i):
    # A hammer that knows its anvil.
    return room(rng, mix((0, .9, steel(rng, 640, .5, .9, .02)), (0, .5, steel(rng, 1710, .22, .4, .02)), (0, .7, thump(.16, 210, 90, .06)), (.09, .22, steel(rng, 655, .3, .5, .02))), 1.4, .24, 5200)


@sound('collar_drop')
def _(rng, i):
    # A ring of iron springs open, falls, and rolls until it lies.
    rolls, at, gap = [], .5, .2
    while gap > .02:
        rolls.append((at, .5, steel(rng, 720 + 60 * rng.random(), .12, .22, .03)))
        at += gap
        gap *= .82
    return room(rng, mix((0, 1., steel(rng, 420, .6, 1., .03)), (0, .6, stone(rng, .8, .2)), *rolls), 1.3, .22, 5200)


@sound('smith_hum', 2)
def _(rng, i):
    # He greets with his mouth closed.
    n = 1.5
    voice = throat(rng, curve(n, (0, 92 - 6 * i), (.3, 104 - 6 * i), (.8, 98), (n, 78), log=True), .16, .22) * curve(n, (0, 0), (.12, 1), (1., .8), (n, 0))
    return room(rng, mix((0, 1., formants(voice, (250, 60, 1.), (620, 90, .35), (2100, 220, .08)))), .9, .16, 2600)


@sound('smith_huff', 3)
def _(rng, i):
    # The breath of somebody who swings something heavy.
    n = .55
    air = bandpass(noise(rng, n, -.8), 380, 3200) * hump(n, .3, 2) * 1.4
    voice = throat(rng, curve(n, (0, 118 + 9 * i), (.12, 142 + 9 * i), (n, 84), log=True), .35, .5) * hump(n, .28, 2)
    return room(rng, mix((0, .7, air), (0, .8, formants(voice, (420, 80, 1.), (940, 110, .6), (2300, 240, .2)))), .7, .14, 3400)


@sound('smith_laugh')
def _(rng, i):
    # Short, low, and surprised at itself.
    parts = []
    for k, at in enumerate((0, .27, .52, .8)):
        n = .3 - .02 * k
        voice = throat(rng, curve(n, (0, 128 - 9 * k), (.08, 146 - 11 * k), (n, 96 - 6 * k), log=True), .22, .4) * hump(n, .3, 1.8)
        parts.append((at, .95 - .16 * k, formants(voice, (520, 90, 1.), (1080, 120, .6), (2400, 240, .2))))
    return room(rng, mix(*parts), 1., .18, 3000)


# ---- the drowned mill --------------------------------------------------------------------------------------------
@sound('water_rise')
def _(rng, i):
    # A sluice opens: a rush that fills a room, and gets higher while it does.
    n = 3.2
    rush = sweep(noise(rng, n, -.6), curve(n, (0, 260), (.5, 620), (n, 1300), log=True), 1.1) * curve(n, (0, 0), (.25, 1), (2.2, .8), (n, 0)) * (1 + .3 * wander(rng, n, 9))
    gulps = [(.2 + .22 * k + .1 * rng.random(), .3, bandpass(noise(rng, .2, -1), 180 + 40 * k, 700 + 90 * k) * hump(.2, .3, 2)) for k in range(12)]
    return room(rng, mix((0, .9, rush), *gulps, (0, .4, thump(.6, 90, 42, .3))), 1.2, .2, 3200)


@sound('water_fall')
def _(rng, i):
    # And the way back: a long swallow, and the last of it gurgles.
    n = 3.2
    rush = sweep(noise(rng, n, -.8), curve(n, (0, 1000), (1.6, 520), (n, 190), log=True), 1.) * curve(n, (0, 0), (.2, 1), (2., .7), (n, 0)) * (1 + .4 * wander(rng, n, 7))
    gulps = [(1.7 + .17 * k, .55 - .03 * k, np.sin(phase(curve(.16, (0, 210 - 9 * k), (.08, 380 - 14 * k), (.16, 240), log=True))) * hump(.16, .4, 2)) for k in range(8)]
    return room(rng, mix((0, .9, rush), *gulps), 1.2, .2, 3000)


@sound('ferry_oar', 2)
def _(rng, i):
    # Four metres of ash are lifted out of the water: drops, a creak, and air.
    n = 1.1
    creak = lowpass(saw(curve(n, (0, 74 + 8 * i), (.5, 96), (n, 60), log=True) * (1 + .05 * wander(rng, n, 40))), 700) * hump(n, .35, 1.6)
    drops = [(.1 + .5 * rng.random(), .25, modes(.08, [(1300 + 900 * rng.random(), .03, 1)], rng)) for _ in range(9)]
    return room(rng, mix((0, .7, creak), (.35, .8, sweep(noise(rng, .7, -1), curve(.7, (0, 300), (.45, 1100), (.7, 400), log=True), .6) * hump(.7, .6, 2)), *drops), .8, .15)


@sound('ferry_foam')
def _(rng, i):
    n = 1.7
    hiss = bandpass(noise(rng, n, 0), 1800, 8000) * curve(n, (0, 0), (1.4, .8), (n, 0)) * (1 + .4 * wander(rng, n, 18))
    deep = lowpass(noise(rng, n, -3), 170) * curve(n, (0, 0), (1.5, 1), (n, 0)) * 2.2
    return room(rng, mix((0, .6, hiss), (0, .8, deep)), .9, .14)


@sound('ferry_flood')
def _(rng, i):
    n = 2.4
    wave = sweep(noise(rng, n, -.7), curve(n, (0, 1500), (.5, 800), (n, 260), log=True), 1.3) * curve(n, (0, 0), (.05, 1), (.9, .8), (n, 0))
    return room(rng, mix((0, 1., wave), (0, .9, thump(.9, 110, 34, .5)), (1., .7, bandpass(noise(rng, 1.2, -.4), 700, 5200) * hump(1.2, .15, 1.5))), 1.4, .22, 3600)


@sound('ferry_strain', 2)
def _(rng, i):
    # Leather, rope and a very large pair of lungs.
    n = 1.5
    voice = throat(rng, curve(n, (0, 62 + 6 * i), (.4, 88 + 6 * i), (n, 56), log=True), .4, .5) * curve(n, (0, 0), (.15, 1), (1., .8), (n, 0))
    chest = formants(voice, (320, 70, 1.), (640, 90, .8), (1500, 200, .3))
    creak = [(.1 + .16 * k, .4, wood(rng, 260 + 40 * k, .05)) for k in range(7)]
    return room(rng, mix((0, .9, chest), *creak), 1.1, .18, 2600)


@sound('ferry_hurt', 2)
def _(rng, i):
    n = 1.
    voice = throat(rng, curve(n, (0, 92 + 10 * i), (.12, 128 + 10 * i), (n, 60), log=True), .5, .4) * curve(n, (0, 0), (.03, 1), (.5, .6), (n, 0))
    return room(rng, mix((0, .9, formants(voice, (380, 80, 1.), (760, 100, .8), (1700, 220, .35))), (0, .5, thump(.3, 140, 60, .15))), 1., .18, 2800)


# The Salt Coast: a sea that breathes again.
@sound('tide_out')
def _(rng, i):
    # A very long breath out: the roar comes from everywhere, and runs away over sand and stones.
    n = 9.
    deep = lowpass(noise(rng, n, -2.6), 210) * curve(n, (0, 0), (1.1, 1), (4., .8), (n, 0)) * 2.4 * (1 + .3 * wander(rng, n, 1.5))
    roar = sweep(noise(rng, n, -1.2), np.geomspace(420, 1900, int(n * SR)), 1.8)[:int(n * SR)] * curve(n, (0, 0), (1.6, .8), (3.5, 1), (6.5, .45), (n, 0)) * .9
    hiss = bandpass(noise(rng, n, -.2), 2600, 8000) * curve(n, (0, 0), (2.5, .2), (5.5, .7), (n, 0)) * .35 * (1 + .5 * wander(rng, n, 7))
    return room(rng, mix((0, .9, deep), (0, .8, roar), (0, .7, hiss), (.05, .7, thump(1.2, 58, 26, .5)), (3.5, .4, bubbles(rng, 4., 22, 160, 900))), 2.2, .2)


@sound('tide_run', loop=True)
def _(rng, i):
    # Water that shoots through a gate.
    n = 5.
    k = n + 1.2
    body = bandpass(noise(rng, k, -1.2), 130, 1700) * (.75 + .25 * wander(rng, k, 3)) * 1.2
    spray = bandpass(noise(rng, k, -.3), 2100, 7600) * (.55 + .45 * wander(rng, k, 6)) * .4
    return seamless(mix((0, .9, body), (0, .8, spray), (0, .5, bubbles(rng, k, 20, 180, 900)), seconds=k), 1.2)


@sound('tide_bell')
def _(rng, i):
    # A small bell by the sea: three strokes, each a little weaker.
    n = 5.
    def stroke(gain):
        return modes(3.4, [(523, 2.6, 1), (1046, 1.9, .55), (1255, 1.5, .4), (1571, 1.1, .3), (2093, .8, .2), (2790, .5, .12)], rng, .002) * gain
    return room(rng, mix((0, .8, stroke(1.)), (.95, .8, stroke(.72)), (1.95, .8, stroke(.45)), (0, .25, steel(rng, 900, .05, .1)), seconds=n), 2.4, .3)


@sound('pump_creak', loop=True)
def _(rng, i):
    # Four sails of cloth, an axle without grease, and a rod in its well.
    n = 7.4
    k = n + .9
    cloth = bandpass(noise(rng, k, -1.4), 200, 1500) * (.3 + .7 * np.clip(np.sin(2 * np.pi * np.arange(int(k * SR)) / SR / 1.85), 0, 1) ** 2) * .7
    groan = [(t0, .4, modes(.55, [(210 + 40 * (j % 3), .2, 1), (433 + 30 * (j % 2), .14, .6), (707, .1, .3)], rng, .01) * curve(.55, (0, 0), (.2, 1), (.55, 0)) * (1 + .8 * wander(rng, .55, 40))) for j, t0 in enumerate(np.arange(.5, k - .7, 1.85))]
    drops = [(t0 + .9, .4, bubbles(rng, .35, 16, 260, 900)) for t0 in np.arange(.5, k - 1.4, 1.85)]
    knocks = [(t0 + .86, .4, wood(rng, 170, .08, .2)) for t0 in np.arange(.5, k - 1.2, 1.85)]
    return seamless(mix((0, .7, cloth), *groan, *drops, *knocks, seconds=k), .9)


@sound('bone_hum', loop=True)
def _(rng, i):
    # Wind between ribs: a few notes that come and go, like breath over a bottle.
    n = 11.
    k = n + 1.6
    t = np.arange(int(k * SR)) / SR
    voices = 0
    for f, rate in ((98., .23), (146.8, .31), (196., .27), (220., .37)):
        swell = np.clip(wander(rng, k, rate), 0, 1) ** 1.5
        breath = bandpass(noise(rng, k, -.6), f * .94, f * 1.06) * 3.
        voices = voices + swell * (np.sin(2 * np.pi * f * t + .6 * wander(rng, k, 3)) * .16 + breath * .6)
    air = bandpass(noise(rng, k, -1.5), 160, 1100) * (.4 + .6 * np.clip(wander(rng, k, .5), 0, 1)) * .5
    return seamless(mix((0, .9, voices), (0, .5, air), seconds=k), 1.6)


# The Grey Moor: moss that gives way, a road that comes up again, and stones that hum.
@sound('step_moss', 5)
def _(rng, i):
    # A wet sole, and the moss that lets it go again.
    press = bandpass(take('wade', i, .82, .3), 120, 1500)
    suck = sweep(noise(rng, .16, -1), np.linspace(260, 900, int(.16 * SR)), .9)[:int(.16 * SR)] * curve(.16, (0, 0), (.09, 1), (.16, 0)) * .6
    return soften_peaks(mix((0, .8, press), (0, .5, lowpass(noise(rng, .2, -2), 420) * decay(.2, .11, .01)), (.13, .55, suck), (.17, .3, bubbles(rng, .14, 30, 260, 900))))


@sound('bog_bubble', 4)
def _(rng, i):
    # One fat bubble from far below, sometimes with a small one behind it.
    low = 95 + 45 * rng.random()
    n = .34
    f = np.linspace(low, low * 2.3, int(n * SR))
    pop = np.sin(2 * np.pi * np.cumsum(f) / SR) * curve(n, (0, 0), (.05, .6), (.24, 1), (.29, 0), (n, 0))
    return room(rng, mix((0, .9, pop), (.25, .5, bandpass(noise(rng, .05, 0), 500, 2600) * decay(.05, .03, .001)), (.36 + .1 * rng.random(), .35, bubbles(rng, .25, 14, 280, 800))), .5, .1, 1800)


@sound('bog_swallow')
def _(rng, i):
    # It closes over somebody: a long pull down, a gulp, and then nothing but bubbles.
    n = 2.6
    pull = lowpass(noise(rng, n, -2), 520) * curve(n, (0, 0), (.35, .8), (.9, 1), (1.3, .2), (n, 0)) * 1.7 * (1 + .4 * wander(rng, n, 9))
    f = np.concatenate([np.linspace(210, 62, int(.42 * SR))])
    gulp = np.sin(2 * np.pi * np.cumsum(f) / SR) * curve(.42, (0, 0), (.06, 1), (.3, .7), (.42, 0))
    return room(rng, mix((0, .8, pull), (.95, 1., gulp), (1.0, .7, thump(.5, 90, 38, .22)), (1.35, .6, bubbles(rng, 1.2, 12, 120, 520))), 1., .15, 1500)


@sound('bog_hum', loop=True)
def _(rng, i):
    # Wind over still water, midges, and now and then something that lets out its breath.
    n = 9.
    k = n + 1.5
    air = bandpass(noise(rng, k, -1.6), 140, 900) * (.55 + .45 * wander(rng, k, .7)) * .8
    t = np.arange(int(k * SR)) / SR
    midges = np.sin(2 * np.pi * (612 + 26 * wander(rng, k, 5)) * t) * np.clip(wander(rng, k, .9), 0, 1) ** 2 * .05
    midges += np.sin(2 * np.pi * (747 + 31 * wander(rng, k, 6)) * t) * np.clip(wander(rng, k, 1.1), 0, 1) ** 2 * .035
    breath = [(k * (.1 + .8 * rng.random()), .28, bubbles(rng, .5, 9, 110, 420)) for _ in range(7)]
    return seamless(mix((0, .8, air), (0, 1, midges), *breath, seconds=k), 1.5)


@sound('road_rise')
def _(rng, i):
    # Ropes that tighten, logs that groan, and a lot of water that runs off them.
    n = 5.2
    run = bandpass(noise(rng, n, -.9), 260, 4200) * curve(n, (0, 0), (.9, .15), (1.8, .9), (3.2, .7), (n, 0)) * .9 * (1 + .4 * wander(rng, n, 11))
    groan = lowpass(noise(rng, n, -2.4), 240) * curve(n, (0, 0), (.6, .9), (3., 1), (4.1, .3), (n, 0)) * 2.4 * (1 + .6 * wander(rng, n, 5))
    knocks = [(.7 + 3.1 * rng.random(), .3 + .3 * rng.random(), wood(rng, 90 + 120 * rng.random(), .12, .35)) for _ in range(15)]
    return room(rng, mix((0, .8, groan), (0, .7, run), *knocks, (1.2, .5, bubbles(rng, 2.6, 26, 120, 700)), (3.9, .9, thump(.6, 74, 32, .3)), (3.95, .5, wood(rng, 120, .2, .5))), 1.4, .16, 2600)


@sound('stone_hum')
def _(rng, i):
    # A blow through a hole in an old stone: it goes on humming.
    n = 3.2
    ring = modes(n, [(146.8, 2.6, 1), (220.2, 2.1, .55), (293.9, 1.7, .34), (441.5, 1.1, .16), (587, .8, .09)], rng, .002)
    puff = bandpass(noise(rng, .3, -1), 180, 1400) * decay(.3, .16, .01)
    return room(rng, mix((0, .9, ring * curve(n, (0, .2), (.12, 1), (n, 0))), (0, .5, puff), (0, .5, stone(rng, .7, .3))), 1.8, .28)


@sound('stone_answer')
def _(rng, i):
    # All three at once, and something in the ground that joins in.
    n = 5.4
    chord = sum(modes(n, [(f, 4.2, 1), (f * 1.5, 3., .4), (f * 2.01, 2.2, .22)], rng, .002) * curve(n, (0, 0), (.5 + .35 * k, 1), (n, 0)) for k, f in enumerate((73.4, 110., 146.8)))
    return room(rng, mix((0, .7, chord), (.4, .5, lowpass(noise(rng, 3.4, -2.6), 150) * curve(3.4, (0, 0), (1.2, 1), (3.4, 0)) * 2), (2.5, .5, rubble(rng, 1.2, 40, 200, 2000))), 2.4, .3)


# Beneath the Land: a step that somebody else takes, and what takes it.
@sound('wet_step', 2)
def _(rng, i):
    # Two soles on wet stone.
    flap = bandpass(noise(rng, .16, -.5), 420, 3800) * decay(.16, .05, .002)
    suck = sweep(noise(rng, .14, -1), np.linspace(380, 1300, frames(.14)), 1.2)[:frames(.14)] * curve(.14, (0, 0), (.09, 1), (.14, 0)) * .5
    return room(rng, mix((0, .9, flap), (.1, .6, flap * .7), (.04, .22, thump(.22, 130, 62, .07)), (.2, .6, suck), (.24, .45, bubbles(rng, .2, 18, 500, 1600))), 1.3, .2, 2600)


@sound('wet_settle')
def _(rng, i):
    # The same two soles, slower, and with nobody above them: water that pulls itself together.
    n = 1.7
    pull = sweep(noise(rng, .9, -1.4), np.geomspace(1700, 240, frames(.9)), 1.5)[:frames(.9)] * curve(.9, (0, 0), (.5, .7), (.8, 1), (.9, 0)) * .9
    sole = bandpass(noise(rng, .2, -1.2), 150, 1300) * decay(.2, .07, .004)
    tone = modes(1.3, [(110, 1., 1), (164.8, .8, .5), (233.1, .6, .3)], rng, .01) * curve(1.3, (0, 0), (.1, 1), (1.3, 0)) * .5
    return room(rng, mix((0, .6, pull), (.78, 1.2, sole), (1., 1., sole), (.8, .36, thump(.4, 96, 44, .16)), (.8, .5, tone), seconds=n + .4), 1.9, .3, 2200)


@sound('wet_dry')
def _(rng, i):
    # A breath of warm air over a wet stone, and three drops that are taken away.
    n = 1.1
    hiss = bandpass(noise(rng, n, -.3), 1500, 6500) * curve(n, (0, 0), (.08, 1), (.4, .5), (n, 0)) * .5
    drops = [(.12 + .17 * k, .5, modes(.3, [(880 * 1.26 ** k, .12, 1), (1760 * 1.26 ** k, .06, .3)], rng, .002)) for k in range(3)]
    return room(rng, mix((0, .7, hiss), *drops), 1.2, .22, 3600)


@sound('splash_small')
def _(rng, i):
    n = .8
    run = bandpass(noise(rng, n, -.7), 500, 5200) * curve(n, (0, 0), (.05, 1), (.3, .45), (n, 0)) * .8
    return room(rng, mix((0, .8, run), (.03, .7, bubbles(rng, .5, 26, 500, 1900))), .7, .15, 3400)


@sound('flood_organ')
def _(rng, i):
    # Nine pipes that fill one after the other, until the whole wall sounds.
    n = 7.5
    t = clock(n)
    notes = [73.4, 110, 146.8, 185, 220, 293.7, 370, 440, 587.3]
    voices = 0
    for k, f in enumerate(notes):
        swell = curve(n, (0, 0), (.25 + .34 * k, 0), (.9 + .34 * k, 1), (5.4, 1), (n, 0)) / (1 + .22 * k)
        air = bandpass(noise(rng, n, -.4), f * .96, f * 1.05) * 2.2
        voices = voices + swell * (np.sin(2 * np.pi * f * t + .5 * wander(rng, n, 4)) * .5 + np.sin(4 * np.pi * f * t) * .16 + np.sin(6 * np.pi * f * t) * .07 + air * .35)
    water = bandpass(noise(rng, n, -1.1), 160, 2600) * curve(n, (0, .2), (1., .8), (5., .7), (n, 0)) * .5 * (1 + .4 * wander(rng, n, 7))
    return room(rng, mix((0, .5, voices), (0, .6, water), (0, .5, bubbles(rng, 6., 22, 160, 900))), 3., .32)


@sound('pipe_note')
def _(rng, i):
    n = 1.9
    t = clock(n)
    f = 392.
    body = (np.sin(2 * np.pi * f * t) + .3 * np.sin(4 * np.pi * f * t) + .12 * np.sin(6 * np.pi * f * t)) * curve(n, (0, 0), (.09, 1), (1.2, .8), (n, 0)) * .5
    chiff = bandpass(noise(rng, .2, 0), 900, 4200) * decay(.2, .06, .004)
    return room(rng, mix((0, .8, body), (0, .4, chiff), (0, .3, bandpass(noise(rng, n, -.5), 300, 1500) * curve(n, (0, 0), (.1, 1), (n, 0)))), 1.8, .28)


@sound('great_glass', 2)
def _(rng, i):
    # Glass as large as a house, struck with something hard.
    n = 4.6
    f = 311 * (1.0 if i == 0 else 1.06)
    ring = modes(n, [(f, 3.6, 1), (f * 2.32, 2.4, .6), (f * 4.25, 1.6, .4), (f * 6.63, .9, .28), (f * 9.4, .5, .2), (f * 1.008, 3.4, .7)], rng, .001)
    return room(rng, mix((0, .8, ring), (0, .4, bandpass(noise(rng, .05, 0), 2500, 9000) * decay(.05, .015, .0005))), 2.6, .3)


@sound('glass_break')
def _(rng, i):
    n = 3.2
    burst = bandpass(noise(rng, .5, .1), 1300, 9500) * decay(.5, .13, .001) * 1.1
    shards = [(.02 + 1.5 * rng.random() ** 1.7, .16 + .3 * rng.random(), modes(.7, [(f, .25 * rng.random() + .08, 1), (f * 2.4, .09, .4), (f * 4.1, .05, .25)], rng, .0005)) for f in rng.uniform(1100, 5200, 46)]
    return room(rng, mix((0, 1., burst), (0, .8, thump(.4, 120, 50, .12)), *shards, seconds=n), 1.6, .22)


@sound('seat_light')
def _(rng, i):
    # A light that goes up through a long shaft: a warm fifth that opens.
    n = 3.6
    t = clock(n)
    chord = sum(g * np.sin(2 * np.pi * f * t + .3 * wander(rng, n, 2)) for f, g in ((293.7, .5), (440, .42), (587.3, .3), (880, .16), (1174.7, .08))) * curve(n, (0, 0), (.5, 1), (1.6, .7), (n, 0)) * .5
    air = sweep(noise(rng, n, -.5), np.geomspace(500, 4200, frames(n)), 2.2)[:frames(n)] * curve(n, (0, 0), (.8, .6), (n, 0)) * .4
    return room(rng, mix((0, .8, chord), (0, .6, air), (0, .5, modes(2.6, [(1174.7, 2., 1), (2349, 1., .3)], rng, .002) * .4)), 2.6, .34)


@sound('borrower_breath', loop=True)
def _(rng, i):
    # It breathes in when you breathe out: air through something that has no throat.
    n = 8.
    k = n + 1.2
    t = clock(k)
    swell = .5 + .5 * np.sin(2 * np.pi * t / 4. - 1.2)
    air = sweep(noise(rng, k, -1.2), 260 + 340 * swell, 1.7)[:len(t)] * (.25 + .75 * swell ** 1.6) * 1.1
    low = lowpass(noise(rng, k, -2.6), 95) * (.5 + .5 * swell) * 1.8
    drops = [(k * rng.random(), .16, modes(.25, [(f, .1, 1)], rng, .002)) for f in rng.uniform(600, 1500, 10)]
    return seamless(mix((0, .8, air), (0, .8, low), *drops, seconds=k), 1.2)


@sound('borrower_huff', 3)
def _(rng, i):
    n = .9
    voice = throat(rng, curve(n, (0, 70 + 9 * i), (.2, 92 + 8 * i), (n, 48), log=True), .8, .7) * curve(n, (0, 0), (.08, 1), (.4, .5), (n, 0))
    wet = bandpass(noise(rng, n, -1), 200, 1500) * curve(n, (0, 0), (.1, 1), (n, 0)) * .7
    return room(rng, mix((0, .8, formants(voice, (330, 90, 1.), (640, 120, .8), (1300, 220, .3))), (0, .6, wet), (.1, .4, bubbles(rng, .5, 14, 140, 700))), 1.7, .3, 2300)


@sound('borrower_hurt', 2)
def _(rng, i):
    # Five voices at once, none of them its own.
    n = 1.7
    out = 0
    for k, f in enumerate((62, 93, 124, 156, 233)):
        out = out + throat(rng, curve(n, (0, f * 1.2), (.15, f * 1.5), (.6, f), (n, f * .7), log=True), .5, .5) * curve(n, (0, 0), (.04 + .02 * k, 1), (.5, .6), (n, 0)) / (1 + .5 * k)
    return room(rng, mix((0, .8, formants(out, (420, 100, 1.), (900, 140, .8), (1900, 260, .4))), (0, .7, thump(.6, 90, 34, .2)), (.05, .4, bubbles(rng, .9, 20, 160, 900))), 2., .3, 3000)


@sound('borrower_rise')
def _(rng, i):
    # Out of the floor: water that runs upwards, a breath drawn through the whole room, and hands on stone.
    n = 4.4
    draw = sweep(noise(rng, n, -1.3), np.geomspace(140, 1500, frames(n)), 1.6)[:frames(n)] * curve(n, (0, 0), (2.4, .8), (3., 1), (3.25, .1), (n, 0)) * 1.3
    low = lowpass(noise(rng, n, -2.7), 120) * curve(n, (0, .1), (2., .8), (3.1, 1), (n, 0)) * 2.4
    hands = [(t0, .9, thump(.5, 84, 36, .16)) for t0 in (.72, .95)]
    return room(rng, mix((0, .8, draw), (0, .9, low), *hands, (.7, .6, stone(rng, .8, .5)), (.5, .5, bubbles(rng, 3., 24, 120, 800))), 2.4, .28)


@sound('borrower_pass', 2)
def _(rng, i):
    # A blade that goes through it.
    n = .7
    cut = sweep(noise(rng, n, -.6), np.geomspace(2800, 420, frames(n)), 1.1)[:frames(n)] * curve(n, (0, 0), (.04, 1), (n, 0)) * .9
    return room(rng, mix((0, .9, cut), (.05, .5, bubbles(rng, .4, 24, 240, 1200)), (0, .4, thump(.2, 150, 80, .06))), 1.2, .22, 3000)


@sound('borrower_grab')
def _(rng, i):
    # Five fingers come out of the floor and close.
    n = 1.5
    up = bandpass(noise(rng, .5, -1.1), 120, 1900) * curve(.5, (0, 0), (.06, 1), (.3, .5), (.5, 0)) * 1.2
    knuckles = [(.24 + .035 * k, .5, wood(rng, 130 + 34 * k, .06, .35)) for k in range(5)]
    return room(rng, mix((0, .9, up), (0, 1., thump(.5, 104, 40, .18)), *knuckles, (.42, .8, thump(.4, 70, 34, .14)), (.1, .4, bubbles(rng, .8, 20, 140, 800)), seconds=n), 1.6, .24, 2800)


@sound('borrower_fall')
def _(rng, i):
    # The hand closes. Then a very long breath out, and the voices leave it one after the other.
    n = 7.5
    shut = mix((0, 1., thump(.8, 96, 30, .3)), (0, .7, stone(rng, 1., .6)), seconds=1.4)
    out = 0
    for k, f in enumerate((62, 93, 124, 156, 233)):
        end = 2.6 + .8 * k
        out = out + throat(rng, curve(n, (0, f * 1.4), (.5, f * 1.5), (end, f * .8), (n, f * .6), log=True), .5, .5) * curve(n, (0, 0), (.3, 1), (end * .7, .6), (end, 0), (n, 0)) / (1 + .5 * k)
    air = lowpass(noise(rng, n, -1.6), 700) * curve(n, (0, 0), (1.2, .8), (4., .5), (n, 0)) * 1.1
    drops = [(5.6 + .5 * k, .4, modes(.4, [(740 * .84 ** k, .2, 1)], rng, .002)) for k in range(3)]
    return room(rng, mix((0, 1., shut), (.1, .6, formants(out, (420, 100, 1.), (900, 140, .8), (1900, 260, .4))), (.2, .7, air), *drops, seconds=n), 2.8, .34)


def level(x):
    """Same loudness for every file, unless its peaks are in the way."""
    gain = db(LOUDNESS - punch(x))
    top = np.abs(x).max() * gain
    if top > CEILING:
        # Let the sharpest peaks bend a little before giving up loudness.
        gain *= min(1, 1.5 * CEILING / top)
        x = x * gain
        knee = .7 * CEILING
        over = np.abs(x) > knee
        x[over] = np.sign(x[over]) * (knee + (CEILING - knee) * np.tanh((np.abs(x[over]) - knee) / (CEILING - knee)))
        return x
    return x * gain


def render(name, take):
    build, takes, loop = SOUNDS[name]
    x = build(np.random.default_rng(zlib.crc32(f'{name}{take}'.encode())), take)
    # Nothing useful lives below 30 Hz. A loop is filtered on its second round, when the filter has settled.
    x = level(highpass(np.concatenate([x, x]), 30)[len(x):]) if loop else fade(level(trim(highpass(x, 30))), .0005, .012)
    file = OUT / (f'{name}_{take + 1}.wav' if takes > 1 else f'{name}.wav')
    write_wav(file, x, SR, loop)
    return f'{file.stem:22} {len(x) / SR:6.2f} s  {punch(x):6.1f} LUFS  peak {20 * np.log10(np.abs(x).max()):5.1f} dB  above 300 Hz {100 * presence(x):3.0f}%{"  loop" if loop else ""}'


def main():
    words = sys.argv[1:]
    jobs = [(name, take) for name, (_, takes, _) in SOUNDS.items() for take in range(takes) if not words or any(w in name for w in words)]
    with ProcessPoolExecutor() as pool:
        for line in pool.map(render, *zip(*jobs), chunksize=2): print(line)


if __name__ == '__main__':
    main()
