# /// script
# requires-python = ">=3.11"
# dependencies = ["numpy", "scipy"]
# ///
"""Synthesises every sound effect into assets/audio/sfx. Run from anywhere:

    uv run art/audio/build_sfx.py                 all sounds
    uv run art/audio/build_sfx.py roar clang      only names containing one of the words

A sound with several takes is written as name_1.wav, name_2.wav and so on; the game picks one at
random. All files are brought to the same loudness. How loud a sound is in the game is decided in
scripts/Audio/SoundBank.cs. Tuned sounds are in D, like the music.
"""
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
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


# ---- the hero on foot --------------------------------------------------------------------------
@sound('step_grass', 5)
def _(rng, i):
    swish = highpass(noise(rng, .2, -1), 1800) * hump(.2, .35, 1.6) * .55
    blades = grains(rng, .19, 330, 2200, 8500, (.001, .004), lambda x: np.sin(np.pi * x)) * .5
    return mix((0, .5, thump(.12, 145, 80, .06)), (.004, 1, swish), (0, 1, blades), (.05, .35, thump(.09, 110, 65, .05)))


@sound('step_earth', 5)
def _(rng, i):
    grit = grains(rng, .15, 260, 900, 5200, (.002, .007), lambda x: (1 - x) ** 1.2) * .5
    return mix((0, .6, thump(.14, 150, 80, .07)), (0, .8, click(rng, .05, 350, 2200, .03)), (.006, 1.3, grit),
               (.055, .4, bandpass(noise(rng, .09, -2), 500, 2800) * hump(.09, .4)))


@sound('step_stone', 5)
def _(rng, i):
    heel = modes(.12, [(420, .03, .8), (980, .022, .9), (1850, .016, .7), (3300, .01, .4)], rng, .09) * .55
    toe = modes(.08, [(610, .02, .6), (1400, .014, .6), (2700, .01, .4)], rng, .1) * .35
    grit = grains(rng, .12, 190, 2500, 8000, (.001, .003), lambda x: (1 - x)) * .35
    return room(rng, mix((0, 1, heel), (0, .8, click(rng, .04, 1500, 6000, .01)), (0, .7, thump(.1, 170, 95, .05)), (.055, 1, toe), (.01, 1, grit)), .22, .1)


@sound('jump', 2)
def _(rng, i):
    return mix((0, .8, cloth(rng, .24)), (0, .7, whoosh(rng, .26, 300, 900, .3, .8)), (0, .7, thump(.12, 140, 80, .07)), (0, .3, click(rng, .05, 600, 3000, .025)))


@sound('land', 3)
def _(rng, i):
    return mix((0, .8, thump(.22, 140, 68, .11)), (0, .9, click(rng, .08, 400, 2600, .04)), (.012, .9, cloth(rng, .18)),
               (.03, .5, thump(.12, 105, 60, .07)), (.02, .3, steel(rng, 1500, .1, .2)))


@sound('land_hard', 2)
def _(rng, i):
    return room(rng, mix((0, 1, thump(.5, 125, 48, .25, .05)), (0, 1.3, click(rng, .15, 280, 2400, .08)), (.02, 1, rubble(rng, .45, 120)),
                         (.02, .8, cloth(rng, .25)), (.05, .35, steel(rng, 1300, .2, .3))), .35, .15)


@sound('roll', 3)
def _(rng, i):
    return mix((0, .9, cloth(rng, .34, 280, 2200)), (.02, .6, whoosh(rng, .42, 260, 800, .4, .8)), (.11, .9, thump(.18, 115, 60, .1)),
               (.13, .3, click(rng, .08, 300, 1900, .05)), (.3, .7, thump(.15, 130, 70, .08)), (.31, .6, cloth(rng, .18)),
               (.12, .16, steel(rng, 1900, .12, .2)), (.33, .12, steel(rng, 2300, .1, .2)))


@sound('climb_grab', 4)
def _(rng, i):
    return mix((0, .8, bandpass(noise(rng, .13, -2), 600, 3400) * decay(.13, .11, .008) * 2), (0, .7, thump(.09, 190, 105, .05)),
               (.03, .7, grains(rng, .2, 60, 1200, 5000, (.002, .008), lambda x: 1 - x)))


@sound('climb_leap')
def _(rng, i):
    return mix((0, 1, cloth(rng, .3)), (0, .8, whoosh(rng, .34, 350, 1100, .35)), (0, .6, thump(.12, 150, 85, .08)), (.05, .5, rubble(rng, .3, 60, 900, 5000)))


@sound('mantle')
def _(rng, i):
    return mix((0, .8, bandpass(noise(rng, .3, -2), 450, 2600) * hump(.3, .3) * 2), (.2, .8, cloth(rng, .35)), (.5, .8, thump(.15, 135, 70, .09)),
               (.52, .5, click(rng, .06, 700, 3500, .025)), (.66, .5, thump(.12, 150, 80, .07)), (.05, .4, rubble(rng, .4, 50, 900, 4500)))


# ---- blades ------------------------------------------------------------------------------------
@sound('swing_light', 4)
def _(rng, i):
    lift = 2 ** rng.uniform(-.15, .15)
    return mix((0, 1, whoosh(rng, .24, 480 * lift, 2300 * lift, .42, .55, 2.6)), (.02, .22, whoosh(rng, .2, 2500, 6500 * lift, .4, .35, 3, 0)))


@sound('swing_heavy', 4)
def _(rng, i):
    lift = 2 ** rng.uniform(-.15, .15)
    return mix((0, 1.1, whoosh(rng, .4, 190 * lift, 900 * lift, .48, .65, 2.4, -2.5)), (.06, .4, whoosh(rng, .3, 700, 2600 * lift, .45, .5, 3)))


@sound('swing_thrust', 3)
def _(rng, i):
    return mix((0, 1, whoosh(rng, .2, 700, 3100, .3, .5, 2.4)), (0, .5, whoosh(rng, .26, 260, 800, .3, .6)), (.02, .2, whoosh(rng, .16, 3500, 7500, .35, .3, 3, 0)))


@sound('swing_spin', 2)
def _(rng, i):
    return mix((0, .9, whoosh(rng, .34, 320, 1500, .5, .6)), (.24, 1.1, whoosh(rng, .38, 380, 2000, .45, .6)), (0, .5, whoosh(rng, .75, 150, 520, .5, .7, 1.5, -3)),
               (.1, .16, whoosh(rng, .5, 2500, 6000, .5, .4, 2, 0)))


@sound('plunge')
def _(rng, i):
    return mix((0, 1, whoosh(rng, .5, 350, 1700, .75, .6, 1.6)), (0, .5, whoosh(rng, .5, 120, 420, .7, .7, 1.4, -3)))


@sound('charge')
def _(rng, i):
    # Rises through the 0.6 s it takes to fill the charge, ending on the note of charge_ready.
    n = .62
    hum = saw(curve(n, (0, D4 / 2), (n, D4), log=True), top=5000) * curve(n, (0, .1), (n, .5))
    return mix((0, .5, lowpass(hum, 1600)), (0, .8, sweep(noise(rng, n, -1), curve(n, (0, 400), (n, 3800), log=True), .5) * curve(n, (0, .15), (n * .92, 1.6), (n, .3))),
               (0, .16, tone(curve(n, (0, D5 / 2), (n, D5), log=True)) * curve(n, (0, .0), (n, 1))))


@sound('charge_ready')
def _(rng, i):
    return mix((0, .9, glass(D6, 1., .8)), (.045, .8, glass(A6, .9, .7)), (0, .35, steel(rng, 1175, .7, .9)), (0, .4, whoosh(rng, .3, 1500, 5000, .2, .5)))


@sound('hit_light', 4)
def _(rng, i):
    meat = bandpass(noise(rng, .12, -1), 260, 2600) * decay(.12, .08, .001) * 2.6
    return drive(mix((0, .75, thump(.16, 230, 95, .085, .02)), (0, 1.1, click(rng, .05, 1100, 4800, .016)), (0, 1, meat), (0, .3, steel(rng, 1350, .2, .3))), 1.7)


@sound('hit_heavy', 4)
def _(rng, i):
    meat = bandpass(noise(rng, .22, -1.5), 200, 2100) * decay(.22, .15, .001) * 3
    crunch = grains(rng, .16, 260, 500, 3200, (.003, .01), lambda x: 1 - x) * .8
    return drive(mix((0, 1, thump(.36, 190, 58, .19, .03)), (0, 1.3, click(rng, .06, 700, 4200, .025)), (0, 1.1, meat), (.008, 1, crunch),
                     (0, .28, steel(rng, 1050, .35, .45))), 2.2)


@sound('hit_critical')
def _(rng, i):
    return mix((0, 1, drive(mix((0, 1, thump(.36, 200, 62, .18)), (0, 1.4, click(rng, .06, 900, 5200, .025)), (0, 1, rubble(rng, .2, 220))), 2)),
               (.01, .5, glass(D6, .9, .6)), (.05, .45, glass(FS6, .9, .6)), (.09, .45, glass(A6, .9, .7)))


@sound('clang', 3)
def _(rng, i):
    # The blade turned away by something harder.
    return mix((0, 1, steel(rng, 720 * 2 ** rng.uniform(-.1, .1), .95, 1.2, .02)), (0, .6, steel(rng, 1130, .6, 1., .03)), (0, 1, click(rng, .06, 1800, 9000, .012)),
               (0, .5, thump(.1, 240, 130, .05)), (0, .4, whoosh(rng, .2, 1500, 5000, .1, .5)))


@sound('block', 3)
def _(rng, i):
    # Timber behind a bronze rim.
    plate = modes(.7, [(233, .16, 1), (418, .2, .8), (655, .26, .6), (1090, .3, .5), (1720, .34, .4), (2610, .25, .3), (4100, .16, .2)], rng, .02) * .55
    return drive(mix((0, 1, plate), (0, 1.1, thump(.22, 190, 75, .12)), (0, 1, click(rng, .05, 900, 5000, .015)), (0, .35, steel(rng, 1500, .5, .6))), 1.6)


@sound('slam', 2)
def _(rng, i):
    boom = thump(1.1, 110, 40, .6, .08) * 1.1
    burst = bandpass(noise(rng, .5, -2), 150, 1900) * decay(.5, .34, .002) * 3
    return room(rng, drive(mix((0, 1, boom), (0, 1, burst), (0, 1, click(rng, .1, 500, 4000, .03)), (.03, 1, rubble(rng, .9, 170)), (0, .3, steel(rng, 620, .5, .6))), 1.8), .6, .2)


# ---- handling weapons --------------------------------------------------------------------------
@sound('draw_blade', 2)
def _(rng, i):
    n = .3
    scrape = sweep(noise(rng, n, 1), curve(n, (0, 2300), (n, 6200), log=True), .16) * curve(n, (0, 0), (.03, .6), (n * .85, 1), (n, 0)) * 2.4
    return mix((0, .4, cloth(rng, .15)), (.02, 1, scrape), (n - .02, .9, steel(rng, 1480, .75, .9, .008)))


@sound('sheathe_blade', 2)
def _(rng, i):
    n = .26
    scrape = sweep(noise(rng, n, 1), curve(n, (0, 5600), (n, 2100), log=True), .16) * curve(n, (0, 0), (.04, .8), (n, .7)) * 2
    return mix((0, 1, scrape), (n, .8, wood(rng, 330, .06)), (n, .5, thump(.1, 180, 95, .05)), (n, .22, steel(rng, 1700, .2, .3)))


@sound('draw_haft', 2)
def _(rng, i):
    return mix((0, .8, cloth(rng, .22)), (.06, .5, bandpass(noise(rng, .18, -1), 500, 1900) * hump(.18, .5) * 2), (.2, .9, wood(rng, 410, .07)), (.21, .4, thump(.09, 170, 100, .05)))


@sound('sheathe_haft', 2)
def _(rng, i):
    return mix((0, .8, cloth(rng, .24)), (.17, .9, wood(rng, 290, .08)), (.25, .5, wood(rng, 360, .06)), (.18, .5, thump(.1, 150, 85, .06)))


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
    return mix((0, 1, click(rng, .05, 700, 3400, .022)), (0, .9, thump(.12, 200, 110, .06)), (.004, .55, steel(rng, 1480, .5, .7)), (.0, .5, cloth(rng, .16)), (.01, .25, glass(A6, .5, .35)))


# ---- bow ---------------------------------------------------------------------------------------
@sound('bow_draw', 2)
def _(rng, i):
    # Stick and slip of bending wood, slower and tenser toward full draw.
    n = .82
    out = np.zeros(frames(n + .1))
    t = .02
    while t < n:
        x = t / n
        tick = modes(.05, [(520 + 260 * x, .02, 1), (1180 + 300 * x, .014, .6), (2350, .009, .35)], rng, .07)
        at = frames(t)
        out[at:at + len(tick)] += (tick * (.25 + .75 * x) * rng.uniform(.5, 1))[: len(out) - at]
        t += (1 / 95) * (1 + 1.5 * x) * rng.uniform(.75, 1.3)
    strain = tone(curve(n, (0, 105), (n, 176), log=True)) * curve(n, (0, 0), (n, .22))
    return mix((0, .6, out), (0, .5, strain), (0, .35, bandpass(noise(rng, n, -2), 400, 1500) * curve(n, (0, .3), (n, .7))))


@sound('bow_shoot', 3)
def _(rng, i):
    string = pluck(rng, 98 * 2 ** rng.uniform(-.06, .06), .5, .7, .45) * .9
    return mix((0, 1, string), (0, 1, click(rng, .05, 500, 3600, .02)), (0, .9, thump(.12, 170, 85, .07)), (.004, .9, whoosh(rng, .22, 1600, 5200, .15, .45, 2, 0)), (0, .5, wood(rng, 260, .07)))


@sound('arrow_stone', 3)
def _(rng, i):
    return mix((0, 1, click(rng, .04, 2200, 9000, .01)), (0, .7, steel(rng, 2400, .14, .3, .05)), (.0, .5, stone(rng, .6)), (.03, .6, wood(rng, 820, .04, .12)), (.09, .3, wood(rng, 930, .03, .1)),
               (.01, .4, rubble(rng, .2, 80, 1500, 6000)))


@sound('arrow_flesh', 3)
def _(rng, i):
    return drive(mix((0, .55, thump(.13, 230, 105, .06)), (0, 1.3, wood(rng, 340, .06)), (0, 1.3, click(rng, .04, 1300, 5000, .014)),
                     (.005, .16, tone(np.full(frames(.3), 148.)) * decay(.3, .22) * (.6 + .4 * np.sin(TAU * 27 * clock(.3))))), 1.5)


# ---- glider ------------------------------------------------------------------------------------
@sound('glide_open')
def _(rng, i):
    n = .75
    flaps = np.abs(np.sin(phase(curve(n, (0, 6), (n, 15))))) ** 2.5 * decay(n, .85, .03)
    return mix((0, 1.3, lowpass(noise(rng, n, -2.5), 1500) * flaps * 2.5), (.02, .9, whoosh(rng, .4, 220, 900, .35, .8)), (.0, .7, wood(rng, 340, .06)), (.16, .8, wood(rng, 270, .08)),
               (.15, .8, thump(.18, 120, 70, .1)))


@sound('glide_close')
def _(rng, i):
    return mix((0, 1, cloth(rng, .3, 250, 1900)), (.05, .6, whoosh(rng, .28, 800, 250, .3, .7)), (.15, .8, wood(rng, 300, .06)), (.2, .5, wood(rng, 390, .05)))


@sound('glide_wind', loop=True)
def _(rng, i):
    n = 7.
    flutter = 1 + .3 * np.sin(phase(8 + 2 * wander(rng, n, 1.2))) * (.6 + .4 * wander(rng, n, .8))
    x = mix((0, 1, breeze(rng, n, 420, .8, .35, .7)), (0, .35, breeze(rng, n, 1500, .5, .5, .9, -1)), (0, .7, bandpass(noise(rng, n, -2), 90, 420) * flutter * 2.2))
    return seamless(x, 1.5)


# ---- the hero's state ---------------------------------------------------------------------------
@sound('hurt', 3)
def _(rng, i):
    low = saw(curve(.35, (0, 147), (.35, 98), log=True), top=2500) * decay(.35, .3)
    return drive(mix((0, .9, thump(.3, 180, 68, .16)), (0, 1.2, bandpass(noise(rng, .2, -1), 250, 2000) * decay(.2, .14) * 2.6), (0, .5, lowpass(low, 900)), (.02, .7, cloth(rng, .22)),
                     (.03, .3, steel(rng, 1700, .16, .3))), 1.8)


@sound('heartbeat')
def _(rng, i):
    return lowpass(mix((0, 1, thump(.2, 80, 46, .13)), (.24, .75, thump(.2, 70, 42, .12))), 240)


@sound('exhausted')
def _(rng, i):
    breath = sweep(noise(rng, .7, -1), curve(.7, (0, 1500), (.7, 600), log=True), .5) * hump(.7, .25, 1.3) * 2
    return mix((0, 1, breath), (0, .3, tone(curve(.6, (0, D4), (.6, A4 / 2), log=True)) * hump(.6, .2) * .8))


@sound('heart')
def _(rng, i):
    return mix((0, .9, glass(A5, .9, .7)), (.08, .9, glass(D6, 1., .8)), (.16, .8, glass(FS6, 1.1, .9)), (0, .25, whoosh(rng, .4, 1500, 5000, .4, .5)))


@sound('arrows')
def _(rng, i):
    return mix((0, .7, wood(rng, 900, .035, .12)), (.045, .6, wood(rng, 1080, .03, .12)), (.1, .6, wood(rng, 820, .035, .12)), (.0, .5, cloth(rng, .2)), (.09, .5, glass(D6, .6, .45)))


@sound('lock_on')
def _(rng, i):
    return mix((0, .7, glass(D6, .3, .2)), (.055, .9, glass(A6, .4, .28)), (0, .5, click(rng, .03, 2500, 8000, .008)))


@sound('lock_off')
def _(rng, i):
    return mix((0, .7, glass(A5, .3, .2)), (.05, .7, glass(D5, .3, .22)))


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
    x = throat(rng, pitch, rough, .35)
    dark = formants(x, (320, 90, 1), (640, 110, .9), (2100, 260, .3))
    wide = formants(x, (560, 120, 1), (980, 140, 1.1), (2300, 260, .6), (3300, 400, .35))
    return drive((dark * (1 - open_at) + wide * open_at) * 6, 2.4)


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
    return room(rng, drive(mix((0, 1, thump(.8, 115, 42, .42, .06)), (0, 1.5, stone(rng, 1.5, .4)), (0, 1.1, bandpass(noise(rng, .35, -2), 160, 1700) * decay(.35, .24) * 3),
                               (.02, .9, rubble(rng, .7, 130))), 1.7), .45, .16)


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
    return mix((0, .8, thump(.26, 105, 52, .13)), (0, .9, wood(rng, 190, .07)), (.01, 1, grains(rng, .16, 190, 700, 4200, (.002, .007), lambda x: 1 - x)))


# ---- Clinker -----------------------------------------------------------------------------------
@sound('clinker_step', 5)
def _(rng, i):
    return mix((0, .9, modes(.08, [(1450, .022, 1), (2480, .016, .7), (4100, .011, .5)], rng, .12) * .5), (0, .6, click(rng, .03, 2500, 9000, .007)),
               (.018 + .012 * rng.random(), .55, modes(.06, [(1850, .018, 1), (3150, .012, .6)], rng, .12) * .5))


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
    x = throat(rng, pitch, rough, .5)
    dark = formants(x, (210, 70, .8), (430, 100, 1), (1300, 240, .3))
    wide = formants(x, (380, 100, 1), (720, 130, 1.1), (1500, 260, .7), (2600, 400, .4))
    return drive((dark * (1 - open_at) + wide * open_at) * 6, 3.2) + .16 * bandpass(saw(pitch, top=400), 45, 120)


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
    return drive(mix((0, .9, thump(.4, 88, 42, .22)), (0, 1.3, stone(rng, 1.7, .3)), (.02, 1, rubble(rng, .3, 80, 300, 2600))), 1.4)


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
    shards = [(.02 + .5 * rng.random() ** 2, .5 * rng.uniform(.3, 1), modes(.12, [(rng.uniform(1300, 3600), .05, 1), (rng.uniform(3600, 7000), .03, .6)]) * .5) for _ in range(16)]
    return mix((0, 1, click(rng, .1, 900, 7000, .04)), (0, 1, modes(.2, [(430, .07, 1), (890, .055, .8), (1640, .04, .7), (3050, .03, .5)], rng, .08) * .6), (0, .6, thump(.12, 210, 100, .07)),
               (.01, .9, rubble(rng, .5, 170, 1200, 6500)), *shards)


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
    return mix((0, 1, thump(.16, 170, 85, .09)), (0, 1, bandpass(noise(rng, .16, -1), 900, 5200) * decay(.16, .1, .002) * 1.6), (.01, .9, grains(rng, .22, 260, 1800, 7500, (.001, .005), lambda x: 1 - x)), (0, .4, wood(rng, 240, .06)))


@sound('dummy_fall')
def _(rng, i):
    n = .55
    creak = sum(.5 * modes(n, [(f, .3, 1)], rng, .02) for f in (310, 475)) * (np.sin(phase(curve(n, (0, 34), (n, 18)))) > .5) * .3
    return mix((0, .6, creak), (.42, .7, thump(.35, 120, 58, .17)), (.42, 1.4, wood(rng, 260, .1)), (.44, .7, grains(rng, .3, 220, 1500, 7000, (.001, .005), lambda x: 1 - x)), (.66, .5, thump(.2, 100, 50, .12)))


@sound('bullseye')
def _(rng, i):
    return mix((0, .8, glass(A5, .8, .6)), (.09, .8, glass(D6, .8, .6)), (.18, .9, glass(FS6, .9, .7)), (.27, .9, glass(A6, 1.2, 1.)))


# ---- places ------------------------------------------------------------------------------------
@sound('wind_highland', loop=True)
def _(rng, i):
    n, sides = 20., []
    k = n + 4
    gust = wander(rng, k, .22)
    for _ in range(2):
        low = highpass(sweep(noise(rng, k, -3), 340 * 2 ** (.5 * gust + .2 * wander(rng, k, .5)), .8), 120) * (1 + .5 * gust) * 3
        leaves = sweep(noise(rng, k, 0), 3400 * 2 ** (.25 * wander(rng, k, .7)), .7) * np.clip(.35 + .65 * gust + .3 * wander(rng, k, 1.5), .05, 2) * .9
        sides.append(low + leaves)
    return seamless(np.stack(sides, 1), 4.)


@sound('bird', 7)
def _(rng, i):
    """Short phrases of FM chirps, a different bird for every take."""
    base = [2600, 3300, 4100, 2100, 3700, 2900, 4600][i]
    parts, t = [], 0.
    for _ in range([5, 3, 7, 2, 4, 6, 9][i]):
        n = [.09, .16, .055, .28, .12, .075, .04][i] * rng.uniform(.8, 1.2)
        bend = rng.uniform(-.45, .45)
        f = base * 2 ** (curve(n, (0, bend), (n * .5, .12), (n, -bend * .7)) + .03 * np.sin(TAU * rng.uniform(25, 60) * clock(n)))
        parts.append((t, rng.uniform(.5, 1), tone(f) * hump(n, .4, 1.2) + .12 * tone(2 * f) * hump(n, .4)))
        t += n + [.05, .12, .03, .2, .07, .05, .025][i] * rng.uniform(.8, 1.4)
    return room(rng, mix(*parts), .9, .35, 6000)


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


# ---- build -------------------------------------------------------------------------------------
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
