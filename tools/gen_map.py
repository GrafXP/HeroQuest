# /// script
# requires-python = ">=3.11,<3.13"
# dependencies = ["numpy", "scipy", "skia-python"]
# ///
"""
Draws the map that the hero carries, from the ground of the game itself.

    uv run tools/gen_map.py

Reads assets/world/island.bin and island.json, as tools/gen_world.py has written them, and writes to assets/ui/map:
island.webp, the whole island with PAD metres of sea around it, and lake.webp, the Mill Water after the lake has fallen
(only that piece). Run it again whenever the ground has changed. Nothing on the picture gives a place away: what the hero
has found is drawn over it by scripts/UI/MapView.cs, which knows the same PAD.
"""
import gzip
import json
import math
from pathlib import Path

import numpy as np
import skia
from scipy.ndimage import distance_transform_edt, gaussian_filter, zoom

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'assets/ui/map'
W, H, PAD, S = 1200, 1000, 60, 2            # metres, metres of sea around, pixels per metre
KINDS = ('leaf', 'fir', 'bush', 'rock', 'snag', 'fern', 'flowers', 'rushes', 'gravel', 'driftwood')
places = json.loads((ROOT / 'assets/world/island.json').read_text(encoding='utf-8'))

# ---- the ground --------------------------------------------------------------------------------
data = gzip.decompress((ROOT / 'assets/world/island.bin').read_bytes())
wide, deep, count = np.frombuffer(data, '<i4', 3, 4)
low, step = np.frombuffer(data, '<f4', 2, 16)
size, at = wide * deep, 24


def take(kind, n, bytes_):
    global at
    a = np.frombuffer(data, kind, n, at)
    at += n * bytes_
    return a


def frame(a, fill):
    """The land in a frame of sea."""
    a = a[:H, :W]
    return np.pad(a, [(PAD, PAD), (PAD, PAD)] + [(0, 0)] * (a.ndim - 2), constant_values=fill)


high = frame(low + (take('<u2', size, 2).reshape(deep, wide).astype(np.float32) - 1) * step, -13.)
wet = take('<u2', size, 2).reshape(deep, wide)
water = frame(np.where(wet == 0, -999., low + (wet.astype(np.float32) - 1) * step), 0.)
A, B, C = (frame(take('u1', size * 4, 1).reshape(deep, wide, 4).astype(np.float32) / 255, 0.) for _ in range(3))
plants = take('<f4', count * 5, 4).reshape(count, 5)
moor, wood, peaks, dead = (A[..., i] for i in range(4))
path, sand, snow = (B[..., i] for i in range(3))
zone = np.round(C[..., 3] * 255).astype(int)

# Nobody sees from above what is hollow: the ground closes over it.
for r in places['roofs']:
    piece = np.array(r['heights'], np.float32).reshape(r['h'], r['w'])
    high[PAD + r['z']:PAD + r['z'] + r['h'], PAD + r['x']:PAD + r['x'] + r['w']] = piece
SX, SZ, SR = places['sink']

FULL, LOW, BOG = 12., places['mill']['low'], places['moor']['level']
is_lake, is_bog, is_sea = np.abs(water - FULL) < .01, (np.abs(water - BOG) < .02) & (zone == 3), (np.abs(water) < .02) | (np.abs(water - places['salt']['full']) < .02)


def noise(cell, octaves, seed):
    r, out, weight = np.random.default_rng(seed), 0., 1.
    for k in range(octaves):
        c = cell / 2 ** k
        n = r.random((int(high.shape[0] / c) + 4, int(high.shape[1] / c) + 4)).astype(np.float32)
        out = out + weight * zoom(n, c, order=1)[:high.shape[0], :high.shape[1]]
        weight /= 2
    return (out - out.mean()) / (out.std() * 2)


GRAIN, SPECKS, FIBRES = noise(26, 4, 20), noise(9, 2, 5), noise(5, 1, 40)
STROKES = np.random.default_rng(4).random((high.shape[0] * S, high.shape[1] * S), np.float32)


def up(a, order=1): return zoom(a.astype(np.float32), S, order=order, mode='nearest', grid_mode=True)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rgb(c): return np.array([int(c[i:i + 2], 16) for i in (1, 3, 5)], np.float32)


def lay(base, colour, weight):
    k = np.clip(weight, 0, 1)[..., None]
    return base * (1 - k) + rgb(colour) * k


def off(mask):
    """Metres to the edge of a mask, on the fine grid: positive inside."""
    m = gaussian_filter(up(mask), 1.) > .5
    return (distance_transform_edt(m) - distance_transform_edt(~m)) / S


def paint(lake, left=0, top=0, right=W + 2 * PAD, bottom=H + 2 * PAD):
    """A piece of the picture, in metres from its corner. lake: where it stands."""
    cut = np.s_[top:bottom, left:right]
    ground, field = high[cut], {k: v[cut] for k, v in dict(moor=moor, wood=wood, peaks=peaks, dead=dead, sand=sand, snow=snow).items()}
    X0, Z0 = left - PAD, top - PAD
    hp = gaussian_filter(up(ground, 3), 1.1)
    gy, gx = np.gradient(hp, 1 / S)
    slope = np.hypot(gx, gy)
    grain = up(GRAIN[cut])
    x, y = np.meshgrid((np.arange(hp.shape[1]) + .5) / S + X0, (np.arange(hp.shape[0]) + .5) / S + Z0)
    sink = np.hypot(x - places['sink'][0], y - places['sink'][1]) - places['sink'][2]
    m = {k: gaussian_filter(up(v), 2.4) for k, v in field.items()}

    g = np.broadcast_to(rgb('#b9c57c'), hp.shape + (3,)).copy()
    g = lay(g, '#cbcd8a', smooth(.1, .8, grain) * .55)
    g = lay(g, '#a5a277', m['moor'] * .9)
    g = lay(g, '#8d8a66', m['moor'] * smooth(.1, .7, grain) * .6)
    g = lay(g, '#84a35e', m['wood'] * .85)
    g = lay(g, '#b3aba0', smooth(44, 84, hp + 9 * grain) * smooth(.2, .6, m['peaks']))
    g = lay(g, '#ab9c84', smooth(.75, 1.4, slope) * .85)
    g = lay(g, '#eef3f6', m['snow'] * (1 - .5 * smooth(1.6, 3., slope)))
    g = lay(g, '#ecdcac', m['sand'] * (1 - smooth(.5, 1., slope)))
    g = lay(g, '#96806a', m['dead'] * .75)
    g = lay(g, '#5d4a42', (1 - smooth(-3, 2, sink)))
    g = lay(g, '#2a2130', (1 - smooth(-46, -6, sink)))
    # Light from the north-west in soft steps, like the shading of the game.
    light = (gx * .62 + gy * .62 + .9) / np.sqrt(gx ** 2 + gy ** 2 + 1)
    light = .55 * light + .45 * (np.floor(light * 3.2 + .35 * grain) / 3.2 + .12)
    g *= np.clip(.60 + .46 * light, .42, 1.13)[..., None]
    lines = np.abs((hp + 10) % 20 - 10) / np.maximum(slope, .02) * S
    g = lay(g, '#6b5a3c', (1 - smooth(.5, 1.4, lines)) * .26 * (hp > 5) * (sink > 0))
    way = up(path[cut])
    g = lay(g, '#7a5a3a', smooth(.12, .34, way) * (1 - smooth(.42, .62, way)) * .55)
    g = lay(g, '#e8d3a0', smooth(.38, .62, way) * .92)

    # Bog, sea and lake.
    bog = off(is_bog[cut])
    g = lay(g, '#6f7a55', smooth(-1, 1.5, bog) * .85)
    g = lay(g, '#47524a', smooth(-1, 1.5, bog) * smooth(.15, .7, up(SPECKS[cut])) * .75)
    was = is_lake[cut]
    coast, pond = off(~is_sea[cut]), off(was if lake == FULL else was & (ground < lake - .02))
    sea = np.broadcast_to(rgb('#6aa3b0'), g.shape).copy()
    for reach, tint in ((58, '#78b0b9'), (36, '#8ac0c3'), (18, '#a3d0cb'), (7, '#c4e2d7')): sea = lay(sea, tint, 1 - smooth(reach - 3, reach + 1, -coast + 5 * grain))
    for reach, strength in ((6, .8), (13, .5), (22, .3), (33, .18)): sea = lay(sea, '#f3f6ea', (1 - smooth(.4, 1.2, np.abs(-coast - reach) * S)) * strength)
    lake_ = lay(np.broadcast_to(rgb('#8cc3c9'), g.shape).copy(), '#629fb0', smooth(4, 30, pond + 4 * grain))
    for reach in (5, 11): lake_ = lay(lake_, '#eef6ee', (1 - smooth(.4, 1.2, np.abs(pond - reach) * S)) * .45)
    if lake < FULL: g = lay(g, '#a39474', smooth(-.5, 1, off(was)) * .8)           # its bed
    ink = lambda d, w: 1 - smooth(w * .5, w * .5 + 1.1, np.abs(d) * S)
    out = np.where((pond > 0)[..., None], lake_, g)
    out = lay(out, '#33474b', ink(pond, 1.6) * .75)
    out = np.where((coast > 0)[..., None], out, sea)
    out = lay(out, '#33302a', ink(coast, 2.6) * .9)
    out = lay(out, '#2a2026', ink(sink, 2.6) * .8)
    out *= (1 + .03 * up(FIBRES[cut]))[..., None]
    out = np.dstack([np.clip(out, 0, 255).astype(np.uint8), np.full(hp.shape, 255, np.uint8)])

    # ---- lines and plants ----
    surface = skia.Surface(out.shape[1], out.shape[0])
    c = surface.getCanvas()
    c.drawImage(skia.Image.fromarray(np.ascontiguousarray(out), skia.kRGBA_8888_ColorType), 0, 0)
    c.scale(S, S)
    c.translate(-X0, -Z0)

    def pen(hexa, width=0., alpha=1.):
        p = skia.Paint(Color=skia.Color(*(int(v) for v in rgb(hexa)), int(255 * alpha)), AntiAlias=True)
        if width: p.setStyle(skia.Paint.kStroke_Style); p.setStrokeWidth(width); p.setStrokeCap(skia.Paint.kRound_Cap); p.setStrokeJoin(skia.Paint.kRound_Join)
        return p

    # Rivers: x, surface, z and half the width, every two metres. The lowered lake has one of its own.
    streams = list(places['rivers']) + ([places['mill']['inflow']] if lake < FULL else [])
    def inside(p):
        j, i = int((p[2] - Z0) * S), int((p[0] - X0) * S)
        return 0 <= j < coast.shape[0] and 0 <= i < coast.shape[1] and coast[j, i] > -3 and pond[j, i] < 1.5

    for colour, more, alpha in (('#33474b', .9, .7), ('#8cc3c9', 0., 1.)):
        for line in streams:
            for a, b in zip(line, line[1:]):
                if inside(a) and inside(b): c.drawLine(a[0], a[2], b[0], b[2], pen(colour, max(1.8, (a[3] + b[3]) * .9) + more, alpha))
    # Strokes that run down the cliffs.
    for j, k in np.argwhere((slope > 1.5) & (coast > 1) & (sink > 4) & (pond < 0) & (STROKES[top * S:bottom * S, left * S:right * S] < .017)):
        d = np.array([gx[j, k], gy[j, k]]) / slope[j, k] * (1.2 + min(2.4, .8 * slope[j, k]))
        px, py = (k + .5) / S + X0, (j + .5) / S + Z0
        c.drawLine(px - d[0], py - d[1], px + d[0], py + d[1], pen('#3f342a', .55, .36))
    for b in places['bridges']:
        (ax, _, az), (bx, _, bz) = b['a'], b['b']
        c.drawLine(ax, az, bx, bz, pen('#33271c', 3.4))
        c.drawLine(ax, az, bx, bz, pen('#c79a63', 2.2))
    # Every tree of the game stands where it stands. From north to south, so that the nearer ones cover the others.
    for kind, x_, z_, _, scale in sorted(plants.tolist(), key=lambda p: p[2]):
        kind = KINDS[int(kind)]
        if scale <= 0 or kind not in ('leaf', 'fir', 'snag', 'rock', 'bush') or math.hypot(x_ - SX, z_ - SZ) < SR: continue
        if kind == 'bush': c.drawCircle(x_, z_, .8 * scale, pen('#6d8a49', alpha=.75))
        elif kind == 'rock': c.drawCircle(x_, z_, 1.1 * scale, pen('#5b554c', alpha=.8)); c.drawCircle(x_ - .2, z_ - .3, .8 * scale, pen('#b9b2a4', alpha=.9))
        elif kind == 'snag': c.drawLine(x_, z_, x_ + .6, z_ - 3 * scale, pen('#54463a', .7, .9))
        elif kind == 'fir':
            p = skia.Path()
            p.moveTo(x_ - 1.7 * scale, z_ + 1.2 * scale); p.lineTo(x_, z_ - 3.6 * scale); p.lineTo(x_ + 1.7 * scale, z_ + 1.2 * scale); p.close()
            c.drawPath(p, pen('#4d7060')); c.drawPath(p, pen('#26382f', .4, .8))
        else:
            c.drawCircle(x_, z_ - .5, 2.1 * scale, pen('#5e8245')); c.drawCircle(x_, z_ - .5, 2.1 * scale, pen('#2f4226', .4, .75))
            c.drawCircle(x_ - .6 * scale, z_ - 1.1 * scale, .9 * scale, pen('#8fb062', alpha=.75))
    return surface.makeImageSnapshot()


OUT.mkdir(parents=True, exist_ok=True)
whole = paint(FULL)
whole.save(str(OUT / 'island.webp'), skia.kWEBP, 88)
j, i = np.nonzero(is_lake)
left, top, right, bottom = (int(v) for v in (i.min() - 12, j.min() - 12, i.max() + 13, j.max() + 13))
edge = 64                                    # so that everything near its rim looks as it does in the whole picture
box = max(0, left - edge), max(0, top - edge), min(W + 2 * PAD, right + edge), min(H + 2 * PAD, bottom + edge)
piece = paint(LOW, *box).makeSubset(skia.IRect.MakeLTRB((left - box[0]) * S, (top - box[1]) * S, (right - box[0]) * S, (bottom - box[1]) * S))
piece.save(str(OUT / 'lake.webp'), skia.kWEBP, 88)
for name in ('island', 'lake'): print(f'{name}.webp  {(OUT / (name + ".webp")).stat().st_size / 1e6:.2f} MB')
print(f'{whole.width()} x {whole.height()} pixels, {S} per metre, {PAD} m of sea around it; the lake at x {left - PAD}, z {top - PAD}, {right - left} x {bottom - top} m')
