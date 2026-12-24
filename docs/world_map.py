# /// script
# requires-python = ">=3.11,<3.13"
# dependencies = ["numpy", "scipy", "skia-python"]
# ///
"""Draws docs/world-map.png, the plan of the land.

    uv run docs/world_map.py

The places and the shape of the ground are in world_plan.py. Move a number there, run this again,
and the map, the walking times and the checks at the end follow. tools/gen_world.py builds the
island of the game from the same numbers.
"""
import sys

from world_plan import *

BARE = '--bare' in sys.argv      # without the names of regions, dungeons and secrets: world_progress.py writes its own

HERE = Path(__file__).parent
S = 3                            # pixels per metre
PAD, PANEL = 70, 860
RUN, GLIDE, FALL, GLIDE_COST, STAMINA, CLIMB, CLIMB_COST = 5.0, 6.5, 1.7, 5.0, 100.0, .8, 5.5   # PlayerController.cs

# ---- colour ------------------------------------------------------------------------------------
def up(a, order=1):
    return zoom(a.astype(np.float32), S, order=order, mode='nearest', grid_mode=True)


def rgb(c):
    return np.array([int(c[i:i + 2], 16) for i in (1, 3, 5)], float)


hp = gaussian_filter(up(high, 3), 1.2)
cp, lp, pp = up(coast), up(lake), up(pit)
grain = up(fbm(26, 4, 20))
gy, gx = np.gradient(hp, 1 / S)
slope = np.hypot(gx, gy)


def lay(base, colour, weight):
    w = np.clip(weight, 0, 1)[..., None]
    return base * (1 - w) + rgb(colour) * w


ground = np.broadcast_to(rgb('#b4c274'), hp.shape + (3,)).copy()
ground = lay(ground, '#c6c983', smooth(.1, .8, grain) * .6)
ground = lay(ground, '#c0b985', up(plateau) * .8)
ground = lay(ground, '#a7a77c', up(moor) * .85)
ground = lay(ground, '#93906c', up(moor) * smooth(.15, .6, grain) * .7)
ground = lay(ground, '#7f9f5b', smooth(.15, .7, up(wood)))
ground = lay(ground, '#a7bd7f', smooth(-34, -4, lp) * .7)
ground = lay(ground, '#b3aba0', smooth(48, 80, hp + 9 * grain) * smooth(.2, .6, up(peaks)))
ground = lay(ground, '#a89a83', smooth(.75, 1.35, slope) * .85)
ground = lay(ground, '#eef2f5', smooth(96, 118, hp + 16 * grain) * smooth(.25, .6, up(peaks)) * (1 - .45 * smooth(2., 3.2, slope)))
ground = lay(ground, '#ead9a8', (1 - smooth(5, 13, cp + 4 * grain)) * (1 - smooth(.35, .8, slope)))
ground = lay(ground, '#a08a6c', (1 - smooth(SINK_R + 8, SINK_R + 74, pp + 9 * grain)) * .8)
ground = lay(ground, '#6d5747', (1 - smooth(SINK_R - 16, SINK_R + 2, pp)))
ground = lay(ground, '#2c2230', (1 - smooth(8, SINK_R - 14, pp)))
# Light from the north-west, in three soft steps like the game's cel shading.
light = (gx * .62 + gy * .62 + .9) / np.sqrt(gx ** 2 + gy ** 2 + 1)
light = .55 * light + .45 * (np.floor(light * 3.2 + .35 * grain) / 3.2 + .12)
tone = np.clip(.60 + .46 * light, .42, 1.13)
ground *= tone[..., None]
lines = np.abs((hp + 10) % 20 - 10) / np.maximum(slope, .02) * S
ground = lay(ground, '#6b5a3c', (1 - smooth(.6, 1.6, lines)) * .30 * (hp > 5) * (pp > SINK_R))
sea = np.broadcast_to(rgb('#5f9fae'), ground.shape).copy()
for reach, tint in ((70, '#6fadb8'), (42, '#82bcc0'), (20, '#9ccdc9'), (8, '#bfe0d4')): sea = lay(sea, tint, 1 - smooth(reach - 3, reach + 1, -cp + 5 * grain))
sea = lay(sea, '#4f8ea1', smooth(.35, .9, up(fbm(200, 3, 30))) * .35 * smooth(60, 120, -cp))
for reach, strength in ((7, .8), (15, .55), (25, .35), (37, .2)): sea = lay(sea, '#f3f6ea', (1 - smooth(.5, 1.5, np.abs(-cp - reach) * S)) * strength)
pond = lay(np.broadcast_to(rgb('#86bfc6'), ground.shape).copy(), '#5d9fb2', smooth(6, 34, lp + 4 * grain))
for reach in (6, 13): pond = lay(pond, '#eef6ee', (1 - smooth(.5, 1.5, np.abs(lp - reach) * S)) * .5)
ink = lambda d, w: 1 - smooth(w * .5, w * .5 + 1.2, np.abs(d) * S)
image = np.where((lp > 0)[..., None], pond, ground)
image = lay(image, '#3a4a4c', ink(lp, 2.2) * .8)
image = np.where((cp > 0)[..., None], image, sea)
image = lay(image, '#33302a', ink(cp, 3.4) * .92)
image *= (1 + .035 * up(fbm(5, 1, 40)))[..., None]
terrain = np.dstack([np.clip(image, 0, 255).astype(np.uint8), np.full(hp.shape, 255, np.uint8)])

# ---- drawing -----------------------------------------------------------------------------------
full = skia.Surface(PAD * 2 + W * S + PANEL, PAD * 2 + H * S)
c = full.getCanvas()
FONTS = Path('C:/Windows/Fonts')


def face(file, fallback):
    path = FONTS / file
    return skia.Typeface.MakeFromFile(str(path)) if path.exists() else skia.Typeface.MakeFromName(fallback, skia.FontStyle())


SERIF, BOLD, ITALIC, BOLDITALIC = face('pala.ttf', 'serif'), face('palab.ttf', 'serif'), face('palai.ttf', 'serif'), face('palabi.ttf', 'serif')
PAPER, INK = '#f4ead2', '#2c241b'


def col(hexa, alpha=1.):
    r, g, b = (int(hexa[i:i + 2], 16) for i in (1, 3, 5))
    return skia.Color(r, g, b, int(255 * alpha))


def fill(hexa, alpha=1.): return skia.Paint(Color=col(hexa, alpha), AntiAlias=True)


def line(hexa, width, alpha=1., dash=None):
    p = skia.Paint(Color=col(hexa, alpha), AntiAlias=True, Style=skia.Paint.kStroke_Style, StrokeWidth=width, StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join)
    if dash: p.setPathEffect(skia.DashPathEffect.Make(dash, 0))
    return p


def px(p): return p[0] * S + PAD, p[1] * S + PAD


def text(s, x, y, size, type_=SERIF, colour=INK, align='c', halo=PAPER, spread=0., wide=7, angle=0., alpha=1.):
    font = skia.Font(type_, size)
    font.setEdging(skia.Font.Edging.kAntiAlias)
    glyphs = [(ch, font.measureText(ch) + spread) for ch in s] if spread else [(s, font.measureText(s))]
    total = sum(w for _, w in glyphs) - spread
    c.save()
    c.translate(x, y)
    c.rotate(angle)
    at = {'c': -total / 2, 'l': 0, 'r': -total}[align]
    for paint in ([line(halo, wide, .82 * alpha)] if halo else []) + [fill(colour, alpha)]:
        t = at
        for ch, w in glyphs:
            c.drawString(ch, t, 0, font, paint)
            t += w
    c.restore()
    return total


def poly(points, paint, at=(0, 0), k=1.): c.drawPath(path_of(points, True, k, at), paint)


def shape(points, colour, at, k=1., edge=3.2):
    poly(points, fill(colour), at, k)
    poly(points, line(INK, edge), at, k)


def box(x0, y0, x1, y1): return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def item_icon(item, x, y, r, ring=True, back=PAPER):
    """A small sign for an item: readable without its colour."""
    colour = ITEMS[item]
    if ring:
        c.drawCircle(x, y + r * .08, r * 1.04, fill('#000000', .22))
        c.drawCircle(x, y, r, fill(back))
        c.drawCircle(x, y, r, line(colour, r * .16))
    k, p = r / 10, line(colour, r * .17)
    c.save(); c.translate(x, y); c.scale(k, k)
    s = line(colour, 1.7)
    if item == 'glider':
        poly([(-7, 1), (0, -5), (7, 1), (3.5, .2), (0, 2.4), (-3.5, .2)], fill(colour)); c.drawLine(-2.4, 5.4, 0, 1, s); c.drawLine(2.4, 5.4, 0, 1, s); c.drawLine(-2.6, 5.4, 2.6, 5.4, s)
    elif item == 'bow':
        path = skia.Path(); path.moveTo(-3, -6.4); path.quadTo(6.4, 0, -3, 6.4); c.drawPath(path, s); c.drawLine(-3, -6.4, -3, 6.4, line(colour, .9)); c.drawLine(-6, 0, 5.4, 0, line(colour, 1.2)); poly([(7, 0), (3.6, -2), (3.6, 2)], fill(colour))
    elif item == 'axe':
        c.drawLine(-3.4, 6.4, 2.4, -6, s); path = skia.Path(); path.moveTo(.2, -5.6); path.quadTo(6.6, -6.4, 6, 1.4); path.quadTo(3.4, -1.2, -1.2, -1.6); path.close(); c.drawPath(path, fill(colour))
    elif item == 'greatsword':
        c.save(); c.rotate(38); poly([(-1.8, 2.6), (-1.8, -5.4), (0, -7.8), (1.8, -5.4), (1.8, 2.6)], fill(colour)); c.drawLine(-3.8, 3.2, 3.8, 3.2, s); c.drawLine(0, 3.2, 0, 7, s); c.restore()
    else:
        c.drawLine(-5, 5.6, 3.4, -3.8, line(colour, 1.4)); c.save(); c.translate(4.2, -4.7); c.rotate(42); poly([(0, -4.4), (2.2, 1), (0, 2.6), (-2.2, 1)], fill(colour)); c.restore()
    c.restore()


def number(n, x, y, r=27):
    c.drawCircle(x, y + 3, r + 2, fill('#000000', .28))
    c.drawCircle(x, y, r, fill('#8e2f24'))
    c.drawCircle(x, y, r - 1, line(PAPER, 4))
    text(str(n), x, y + r * .42, r * 1.25, BOLD, PAPER, halo=None)


# ---- buildings, drawn around the middle of their foot -------------------------------------------
STONE, SHADE, ROOF, WOODEN = '#d9cdb4', '#a99c84', '#9c4a35', '#8a633d'


def monastery(x, y):
    at = (x, y)
    shape([(-74, 8), (-60, -22), (-30, -34), (34, -30), (66, -10), (78, 12), (30, 26), (-40, 26)], '#b3a58a', at)
    for x0, x1, top, base, roof in ((-52, -18, -64, -20, 16), (24, 58, -58, -10, 14), (-22, 26, -92, -16, 24)):
        shape(box(x0, top, x1, base), STONE, at); poly(box(x1 - (x1 - x0) * .32, top, x1, base), fill(SHADE, .8), at)
        shape([(x0 - 7, top), ((x0 + x1) / 2, top - roof - 8), (x1 + 7, top)], ROOF, at)
    for wx, wy in ((-41, -48), (-30, -48), (38, -42), (-8, -74), (10, -74)): poly(box(wx - 3, wy - 8, wx + 3, wy + 4), fill('#3b2f2a'), at)
    shape([(-8, -16), (-8, -38), (1, -47), (10, -38), (10, -16)], '#2b2226', at)
    poly([(-8, -16), (-3, -30), (3, -20), (6, -32), (10, -16)], fill('#5f5042'), at)      # the broken door


def lighthouse(x, y):
    at = (x, y)
    for spread in (-1, 1):
        beam = [(6 * spread, -122), (215 * spread, -165), (215 * spread, -92), (6 * spread, -112)]
        poly(beam, fill('#fff3b8', .34), at)
    shape([(-46, 10), (-36, -12), (0, -20), (38, -10), (48, 12), (10, 26), (-24, 24)], '#a39885', at)
    shape([(-19, -8), (-12, -104), (12, -104), (19, -8)], '#ece3cf', at)
    poly([(6, -8), (4, -104), (12, -104), (19, -8)], fill(SHADE, .75), at)
    for y0, y1 in ((-34, -52), (-70, -86)):
        a, b = 19 + (y0 + 8) * .073, 19 + (y1 + 8) * .073
        poly([(-a, y0), (-b, y1), (b, y1), (a, y0)], fill('#a5473a'), at)
    poly([(-19, -8), (-12, -104), (12, -104), (19, -8)], line(INK, 3.2), at)
    shape(box(-17, -110, 17, -103), '#6c5a46', at); shape(box(-9, -128, 9, -110), '#ffe28a', at); shape([(-14, -128), (0, -146), (14, -128)], ROOF, at)


def mill(x, y):
    at = (x, y)
    shape(box(-36, -58, 26, 2), STONE, at); poly(box(6, -58, 26, 2), fill(SHADE, .8), at)
    shape([(-45, -56), (-5, -94), (35, -56)], ROOF, at)
    shape(box(-13, -26, 5, 2), '#2b2226', at); poly(box(-28, -46, -19, -34), fill('#3b2f2a'), at)
    c.drawCircle(x + 46, y - 18, 32, fill(WOODEN)); c.drawCircle(x + 46, y - 18, 32, line(INK, 4)); c.drawCircle(x + 46, y - 18, 21, fill('#7eb4bb')); c.drawCircle(x + 46, y - 18, 21, line(INK, 3))
    for i in range(8):
        a = i * math.pi / 4 + .2
        c.drawLine(x + 46, y - 18, x + 46 + 36 * math.cos(a), y - 18 + 36 * math.sin(a), line(INK, 4))
    c.drawCircle(x + 46, y - 18, 6, fill(INK))
    c.drawPath(path_of(curve([(x - 58, y + 10), (x - 20, y + 4), (x + 24, y + 11), (x + 88, y + 5)], step=6)), line('#eef6ee', 4))


def crypt(x, y):
    at = (x, y - 4)
    c.save(); c.translate(x, y); c.scale(1.3, 1.3); c.translate(-x, -y)
    shape([(-50, 8), (-50, -44), (50, -44), (50, 8)], '#c9c2aa', at); poly([(24, 8), (24, -44), (50, -44), (50, 8)], fill(SHADE, .75), at)
    shape([(-60, -44), (0, -84), (60, -44)], '#8d8a78', at); c.drawCircle(x, y - 64, 7, fill('#2b2226'))
    for k in (-38, 30): shape(box(k, -44, k + 9, 8), '#ddd5bd', at, edge=2.6)
    shape([(-19, 8), (-19, -22), (0, -38), (19, -22), (19, 8)], '#1f191f', at)
    for pts, w in (([(-58, 12), (-30, -4), (-10, -22), (12, -18), (26, -36), (34, -58)], 6), ([(54, 12), (26, -2), (6, -8), (-14, -4), (-24, 10)], 6), ([(-44, -52), (-20, -40), (-4, -20), (4, 10)], 5)):
        q = path_of(curve([(x + a, y + b) for a, b in pts], step=4)); c.drawPath(q, line(INK, w + 4)); c.drawPath(q, line('#6b4a2c', w))
    for a, b in ((-56, -40), (-34, -64), (36, -62), (58, -36), (-60, 6), (58, 6)): c.drawCircle(x + a, y + b, 11, fill('#4d7a35')); c.drawCircle(x + a, y + b, 11, line(INK, 2.4)); c.drawCircle(x + a - 3, y + b - 4, 4, fill('#a9c46c', .7))
    c.restore()


def forge(x, y):
    at = (x, y)
    for i, (dx, dy, r) in enumerate(((30, -112, 11), (40, -134, 15), (58, -158, 20))): c.drawCircle(x + dx, y + dy, r, fill('#e6e1dc', .8 - .16 * i))
    shape([(-70, 10), (-58, -30), (-24, -62), (22, -66), (60, -34), (72, 10)], '#8d8780', at); poly([(-58, -30), (-24, -62), (22, -66), (60, -34), (30, -48), (4, -44), (-20, -46)], fill('#f4f7f8'), at)
    shape(box(18, -104, 40, -52), '#7a5a4a', at)
    shape([(-24, 10), (-24, -20), (0, -38), (24, -20), (24, 10)], '#e8772e', at)
    for r in range(3):          # walled up, with fire behind it
        for k in range(3): shape(box(-23 + 16 * k + (4 if r % 2 else 0) - 1, -4 - 12 * r + 4, -9 + 16 * k + (4 if r % 2 else 0), 6 - 12 * r), '#6c645e', at, edge=2)


# ---- map ---------------------------------------------------------------------------------------
c.clear(col('#e4d5b2'))
c.drawImage(skia.Image.fromarray(terrain, skia.kRGBA_8888_ColorType), PAD, PAD)
c.save()
c.clipRect(skia.Rect.MakeXYWH(PAD, PAD, W * S, H * S))
# Cliffs: strokes that run downhill.
r = np.random.default_rng(4)
cliff = np.argwhere((slope > 1.5) & (cp > 1) & (pp > SINK_R - 22) & (lp < 0))
for i in r.choice(len(cliff), min(5200, len(cliff)), replace=False):
    y, x = cliff[i]
    g = np.array([-gx[y, x], -gy[y, x]]) / slope[y, x]
    n = 5 + min(10, 3.4 * slope[y, x])
    c.drawLine(PAD + x - g[0] * n / 2, PAD + y - g[1] * n / 2, PAD + x + g[0] * n / 2, PAD + y + g[1] * n / 2, line('#3f342a', 1.7, .42))
# Cracks that run out from the sink.
for i in range(13):
    a = i * math.tau / 13 + r.uniform(-.15, .15)
    p, pts = np.array(SINK) + np.array([math.cos(a), math.sin(a)]) * (SINK_R - 2), []
    for _ in range(int(r.integers(5, 11))):
        pts.append(tuple(p)); a += r.uniform(-.45, .45); p = p + np.array([math.cos(a), math.sin(a)]) * r.uniform(6, 13)
    for k in range(len(pts) - 1): c.drawLine(*px(pts[k]), *px(pts[k + 1]), line('#2c2230', 7 * (1 - k / len(pts)) + 1, .75))
# Rivers.
for points, w0, w1 in RIVERS:
    q = curve(points, step=2)
    q = q[[coast[min(H - 1, int(b)), min(W - 1, int(a))] > -4 and lake[min(H - 1, int(b)), min(W - 1, int(a))] < 1 for a, b in q]]
    for extra, colour in ((3.4, '#3a4a4c'), (0, '#7fbac2')):
        for k in range(len(q) - 1): c.drawLine(*px(q[k]), *px(q[k + 1]), line(colour, (w0 + (w1 - w0) * k / len(q)) * S * .8 + extra))
# The bog of the moor: moss, black pools, dry isles, and the road of logs.
bog = [px(p) for p in curve(BOG_SHORE, True)]
poly(bog, fill('#77803f', .92)); poly(bog, line('#4a4a2a', 3.2, .9))
for x, y, k in BOG_POOLS: c.drawOval(skia.Rect.MakeXYWH(px((x, y))[0] - k * S * .95, px((x, y))[1] - k * S * .72, k * S * 1.9, k * S * 1.44), fill('#2d3438'))
for x, y, k, _ in BOG_ISLES: c.drawCircle(*px((x, y)), k * S * .9, fill('#b3ab7c')); c.drawCircle(*px((x, y)), k * S * .9, line('#4a4a2a', 2.2))
c.drawPath(path_of(BOG_ROAD, k=S, off=(PAD, PAD)), line('#5a3a1e', 7, .95, [3.4, 4.2]))
# The lagoon behind its spit, the wall in it, and the bones with their five furrows.
poly([px(p) for p in curve(LAGOON, True)], fill('#a9d6cf', .95))
bar = path_of(curve([p[:2] for p in SPIT]), k=S, off=(PAD, PAD))
for w, colour in ((44, '#6b5a3a'), (39, '#ecdcae')): c.drawPath(bar, line(colour, w))
for f in FURROWS: c.drawPath(path_of(curve(f), k=S, off=(PAD, PAD)), line('#6fb0ab', 9, .9))
bx, by = px(BONES[:2])
c.save(); c.translate(bx, by); c.rotate(BONES[2])
c.drawLine(-26, 0, 26, 0, line('#fbf6e8', 5)); [c.drawLine(k, -11, k + 3, 11, line('#fbf6e8', 3.4)) for k in range(-20, 24, 7)]; poly([(-26, -7), (-46, 0), (-26, 7)], fill('#fbf6e8')); c.restore()
gx, gy = px(SEA_GATE[:2])
c.save(); c.translate(gx, gy); c.rotate(SEA_GATE[2]); poly(box(-24, -7, 24, 7), fill('#9b7a5c')); poly(box(-24, -7, 24, 7), line(INK, 2.6)); poly(box(-6, -8, 6, 8), fill('#8e2f24')); c.restore()
# Ways, with a bridge or a ford wherever one meets a river.
for p in PATHS: c.drawPath(path_of(curve(p), k=S, off=(PAD, PAD)), line('#6d5231', 5.5, .85, [2, 13]))
for *_, p in ROUTE:
    q = curve(p)
    dry = np.array([coast[int(b), int(a)] > 0 for a, b in q])
    for part in np.split(np.arange(len(q)), np.flatnonzero(np.diff(dry)) + 1):
        piece = path_of(q[max(0, part[0] - 1):part[-1] + 1], k=S, off=(PAD, PAD))
        c.drawPath(piece, line(PAPER, 13, .75))
        c.drawPath(piece, line('#8e2f24', 7.5, 1, [24, 15]) if dry[part[0]] else line(ITEMS['glider'], 8, 1, [3, 17]))      # over the sea: a glide
crossed = []
for w in [p for *_, p in ROUTE] + PATHS:
    for points, w0, w1 in RIVERS:
        a, b = curve(w, step=2), curve(points, step=2)
        d = np.hypot(a[:, None, 0] - b[None, :, 0], a[:, None, 1] - b[None, :, 1])
        i, j = np.unravel_index(np.argmin(d), d.shape)
        if d[i, j] > 3 or any(math.dist(a[i], p) < 14 for p in crossed) or min(j, len(b) - j) < 6: continue
        crossed.append(tuple(a[i])); t = a[min(i + 2, len(a) - 1)] - a[max(i - 2, 0)]
        X_, Y_ = px(a[i]); half = (w0 + (w1 - w0) * j / len(b)) * S * .5 + 11
        c.save(); c.translate(X_, Y_); c.rotate(math.degrees(math.atan2(t[1], t[0])))
        poly(box(-half, -10, half, 10), fill('#a9794a')); [c.drawLine(k, -10, k, 10, line('#5a3a1e', 2)) for k in np.arange(-half + 6, half, 9)]; poly(box(-half, -10, half, 10), line(INK, 3)); c.restore()

# Trees, from north to south so that they overlap like in a drawing.
busy = [(d[2], 44) for d in DUNGEONS] + [(d[3], 16) for d in DUNGEONS] + [(p, 17) for _, p, _ in CAMPS] + [(p, 13) for _, p, _ in SECRETS] + [(p, 13) for _, p in FOES] + [(p, 12) for p in VIEWS] + [(START, 22), (SWITCH, 10), ((278, 338), 30), ((277, 362), 30), ((1046, 764), 46), ((1090, 760), 22)] + [(p, 20) for _, p, _ in LANDMARKS]
ways = np.vstack([curve(p, step=8) for *_, p in ROUTE] + [curve(p, step=8) for p in PATHS] + [curve(p, step=8) for p, _, _ in RIVERS])
woods = np.clip(1.25 * smooth(.2, .7, wood) + .035 + .75 * smooth(.42, .8, fbm(110, 3, 21)) + .5 * peaks * (high < 92), 0, 1)
trees = []
for gy_ in range(0, H, 9):
    for gx_ in range(0, W, 9):
        x, y = gx_ + r.uniform(0, 9), gy_ + r.uniform(0, 9)
        i, j = min(H - 1, int(y)), min(W - 1, int(x))
        if coast[i, j] < 9 or lake[i, j] > -7 or pit[i, j] < SINK_R + 44 or high[i, j] > 112 or r.random() > woods[i, j]: continue
        if slope[min(H * S - 1, i * S), min(W * S - 1, j * S)] > 1.1 or any(math.dist((x, y), p) < d for p, d in busy) or np.min(np.hypot(ways[:, 0] - x, ways[:, 1] - y)) < 9: continue
        trees.append((x, y, peaks[i, j] > .3 or (moor[i, j] > .4 and r.random() < .8), wood[i, j]))
for x, y, needle, deep in sorted(trees, key=lambda t: t[1]):
    X_, Y_ = px((x, y)); k = r.uniform(.85, 1.25)
    c.drawOval(skia.Rect.MakeXYWH(X_ - 9 * k, Y_ - 4, 24 * k, 9 * k), fill('#2b2a1c', .28))
    if needle:
        poly([(0, -31), (10, -10), (-10, -10)], fill('#4a6b4d'), (X_, Y_), k); poly([(0, -22), (12, 0), (-12, 0)], fill('#40614a'), (X_, Y_), k); poly([(0, -31), (12, 0), (3, 0)], fill('#2f4a3b', .8), (X_, Y_), k); poly([(0, -31), (12, 0), (-12, 0)], line('#26352a', 1.8), (X_, Y_), k)
    else:
        tone_ = '#4f7f3a' if deep > .5 else '#7d9a45'
        c.drawLine(X_, Y_, X_, Y_ - 8 * k, line('#5a4229', 4)); c.drawCircle(X_, Y_ - 17 * k, 12.5 * k, fill(tone_)); c.drawCircle(X_ + 3.4 * k, Y_ - 14 * k, 9 * k, fill('#2f5128', .5)); c.drawCircle(X_ - 4 * k, Y_ - 21 * k, 5 * k, fill('#c7d482', .55)); c.drawCircle(X_, Y_ - 17 * k, 12.5 * k, line('#2a3a1d', 1.8))

def landmark(kind, x, y):
    at = (x, y)
    if kind == 'stones':
        for k in range(7):
            a = k * math.tau / 7 - .4
            shape([(-5, 3), (-4, -15 - 4 * (k % 3)), (3, -18 - 4 * (k % 3)), (6, 3)], '#a9a596', (x + 34 * math.cos(a), y + 19 * math.sin(a)), 1.1, 2.6)
    elif kind == 'oak':
        shape([(-7, 6), (-4, -20), (4, -20), (8, 6)], '#6b4a2c', at, 1.2)
        for a, b, q in ((-20, -36, 19), (18, -38, 20), (0, -54, 23), (0, -32, 18)): c.drawCircle(x + a, y + b, q + 2.5, fill(INK)); c.drawCircle(x + a, y + b, q, fill('#6f9440'))
        c.drawCircle(x - 6, y - 60, 9, fill('#c7d482', .6))
    elif kind == 'barrow':
        shape([(-46, 8), (-36, -14), (-12, -28), (14, -28), (38, -14), (48, 8)], '#8fa350', at); shape([(-12, 8), (-12, -10), (12, -10), (12, 8)], '#2b2226', at, edge=2.6); shape(box(-17, -17, 17, -9), '#b7ab92', at, edge=2.6)
    elif kind == 'wreck':
        shape([(-44, -8), (-32, 12), (24, 14), (46, -14), (20, -2), (-16, 0)], '#7a5636', at); c.drawLine(x - 2, y, x + 10, y - 50, line(INK, 6)); c.drawLine(x - 12, y - 30, x + 24, y - 24, line(INK, 4)); poly([(0, -28), (22, -24), (12, -4)], fill('#d9cdb4', .9), at)
        c.drawPath(path_of(curve([(x - 58, y + 14), (x - 20, y + 8), (x + 20, y + 15), (x + 60, y + 8)], step=6)), line('#eef6ee', 4))
    elif kind == 'ruin':
        shape([(-30, 8), (-30, -34), (-20, -40), (-14, -26), (-4, -30), (-4, 8)], STONE, at, edge=2.8); shape([(6, 8), (6, -14), (16, -20), (30, -8), (30, 8)], SHADE, at, edge=2.8); poly(box(-22, -18, -13, -4), fill(INK), at)
    elif kind == 'arch':
        shape([(-44, 14), (-36, -30), (-10, -46), (26, -40), (42, -18), (46, 14), (24, 14), (16, -10), (0, -18), (-14, -8), (-18, 14)], '#a39885', at)
    else:
        for a, b in ((-20, 0), (20, 0), (0, 0)): c.drawLine(x + a, y + 8, x + a * .2, y - 44, line(INK, 5))
        shape([(-16, -44), (16, -44), (10, -34), (-10, -34)], '#6c5a46', at, edge=2.6); poly([(-9, -46), (0, -70), (9, -46)], fill('#e07a24'), at)


for kind, at, name in LANDMARKS:
    X_, Y_ = px(at); landmark(kind, X_, Y_); text(name, X_, Y_ + 42, 28, ITALIC)

# Grid of 100 m squares.
for i in range(1, 12): c.drawLine(PAD + i * 100 * S, PAD, PAD + i * 100 * S, PAD + H * S, line(INK, 1.4, .17))
for i in range(1, 10): c.drawLine(PAD, PAD + i * 100 * S, PAD + W * S, PAD + i * 100 * S, line(INK, 1.4, .17))

for name, at, angle in SEAS: text(name, *px(at), 50, ITALIC, '#24505f', halo=None, spread=9, angle=angle, alpha=.8)
for name, at, size, spread, colour in REGIONS * (not BARE): text(name, *px(at), size * 1.5, BOLD, colour, spread=spread * 2, wide=9, alpha=.92)

# The sink: five seals around the rim, the row of five at its northern edge.
for i in range(5):
    a = -math.pi / 2 + i * math.tau / 5
    X_, Y_ = px((SINK[0] + (SINK_R + 13) * math.cos(a), SINK[1] + (SINK_R + 11) * math.sin(a)))
    shape([(-9, 6), (-7, -27), (0, -34), (7, -27), (9, 6)], '#cfc5ae', (X_, Y_), 1.25)
    c.drawCircle(X_, Y_ - 20, 6, fill(list(ITEMS.values())[i]))
X_, Y_ = px((572, 436))
for i in range(5):
    c.drawCircle(X_, Y_ + i * 17, 8.5 - i * .7, fill(PAPER)); c.drawCircle(X_, Y_ + i * 17, 8.5 - i * .7, line(ITEMS['spear'], 3.5))

# The way of rope bridges to the great tree above the crypt.
for p, q in zip(CANOPY, CANOPY[1:]): c.drawLine(*px(p[:2]), *px(q[:2]), line(INK, 7)); c.drawLine(*px(p[:2]), *px(q[:2]), line('#c4ac7c', 4))
for p in CANOPY[1:]: c.drawCircle(*px(p[:2]), 9, fill('#996439')); c.drawCircle(*px(p[:2]), 9, line(INK, 2.6))
for f, d in ((forge, 5), (crypt, 4), (mill, 3), (monastery, 1), (lighthouse, 2)): f(*px(DUNGEONS[d - 1][2]))
# The dam with its gate, the road and the chapel under the lake, the ferry, and the switch.
for p, q in zip(curve(CAUSEWAY, step=9)[::2], curve(CAUSEWAY, step=9)[1::2]): c.drawLine(*px(p), *px(q), line('#c9bda3', 8))
for t in range(0, 24, 2):
    p, q = [tuple(a + (b - a) * k / 24 for a, b in zip(*FERRY)) for k in (t, t + 1)]
    c.drawLine(*px(p), *px(q), line('#eef6ee', 4))
X_, Y_ = px((794, 609)); shape(box(-10, -34, 10, 4), '#b7a98d', (X_, Y_)); shape([(-14, -33), (0, -56), (14, -33)], '#59616b', (X_, Y_))
X_, Y_ = px(DAM); c.save(); c.translate(X_, Y_); c.rotate(21); c.drawLine(-52, 0, 52, 0, line(INK, 21)); c.drawLine(-50, 0, 50, 0, line('#b7a98d', 15)); c.restore()
shape(box(-12, -34, 12, 8), '#4d4336', (X_, Y_)); [c.drawLine(X_ + k, Y_ - 30, X_ + k, Y_ + 4, line('#c9bda3', 2.4)) for k in (-6, 0, 6)]
X_, Y_ = px(SWITCH); shape(box(-7, -40, 7, 6), '#b7a98d', (X_, Y_)); c.drawCircle(X_, Y_ - 46, 13, fill('#e6b84c')); c.drawCircle(X_, Y_ - 46, 13, line(INK, 3)); c.drawCircle(X_, Y_ - 46, 5, fill('#8e2f24'))
# Start.
X_, Y_ = px(START); c.drawCircle(X_, Y_, 24, fill(PAPER)); c.drawCircle(X_, Y_, 24, line('#8e2f24', 6))
poly([(0, -17), (5, -5), (17, 0), (5, 5), (0, 17), (-5, 5), (-17, 0), (-5, -5)], fill('#8e2f24'), (X_, Y_)); text('Start', X_ + 34, Y_ + 14, 42, BOLDITALIC, align='l')

for name, at, off in CAMPS:
    X_, Y_ = px(at)
    c.drawCircle(X_, Y_, 19, fill('#f6d9a0', .9)); c.drawCircle(X_, Y_, 19, line('#7a4a1e', 3.4))
    poly([(0, -14), (7, -2), (5, 7), (-5, 7), (-7, -2)], fill('#e07a24'), (X_, Y_)); poly([(0, -4), (3.4, 3), (0, 7), (-3.4, 3)], fill('#ffe08a'), (X_, Y_)); c.drawLine(X_ - 9, Y_ + 10, X_ + 9, Y_ + 10, line('#5a3a1e', 4))
    text(name, X_ + off[0] * S * .5, Y_ + off[1] * 1.4, 31, ITALIC)
for at in VIEWS:
    X_, Y_ = px(at); poly([(0, -20), (19, 12), (-19, 12)], fill('#2f5a73'), (X_, Y_)); poly([(0, -20), (19, 12), (-19, 12)], line(PAPER, 3), (X_, Y_)); c.drawCircle(X_, Y_ + 2, 5, fill(PAPER))
def den(x, y_):
    c.drawCircle(x, y_, 17, fill('#4a2a2a')); c.drawCircle(x, y_, 17, line(PAPER, 2.6)); text('G', x, y_ + 9, 27, BOLD, PAPER, halo=None)


def camp(x, y_):
    poly([(0, -23), (25, 16), (-25, 16)], fill('#4a2a2a'), (x, y_)); poly([(0, -23), (25, 16), (-25, 16)], line(PAPER, 3), (x, y_)); poly([(0, -4), (8, 15), (-8, 15)], fill('#d8662c'), (x, y_))


def lair(x, y_):
    star = [((25 if k % 2 == 0 else 12) * math.sin(k * math.pi / 8), -(25 if k % 2 == 0 else 12) * math.cos(k * math.pi / 8)) for k in range(16)]
    poly(star, fill('#7a1f2b'), (x, y_)); poly(star, line(PAPER, 2.6), (x, y_)); c.drawCircle(x, y_, 5, fill(PAPER))


for _, at in FOES[:2]: den(*px(at))         # the others were the first idea; docs/enemies.md has taken their place
for name, at, *_ in STRONGHOLDS:
    X_, Y_ = px(at); camp(X_, Y_); text(name, X_, Y_ + 50, 28, ITALIC, '#4a2a2a')
for _, at, *_ in LAIRS: lair(*px(at))
for item, at, _ in SECRETS * (not BARE): item_icon(item, *px(at), 21)

for n, name, at, door, block, needs, gains, off in DUNGEONS:
    X_, Y_ = px(at)
    if BARE: break
    if n == 6:
        X_, Y_ = X_, Y_ + 44; text(name, X_, Y_ + 62, 46, BOLD, '#f4ead2', halo='#2c2230', wide=9); number(n, X_, Y_ - 8, 30); item_icon(needs, X_ + 62, Y_ - 8, 25)
        continue
    X_, Y_ = X_ + off[0], Y_ + off[1]
    w = text(name, X_, Y_, 48, BOLD, wide=10)
    number(n, X_ - w / 2 - 42, Y_ - 15, 30)
    if needs: item_icon(needs, X_ + w / 2 + 40, Y_ - 15, 26)
c.restore()

# ---- frame, letters, compass --------------------------------------------------------------------
c.drawRect(skia.Rect.MakeXYWH(PAD, PAD, W * S, H * S), line(INK, 7)); c.drawRect(skia.Rect.MakeXYWH(PAD - 11, PAD - 11, W * S + 22, H * S + 22), line(INK, 2.5))
for i in range(12):
    for y in (PAD - 22, PAD + H * S + 50): text('ABCDEFGHIJKL'[i], PAD + (i * 100 + 50) * S, y, 38, BOLD, halo=None)
for i in range(10):
    for x in (PAD - 40, PAD + W * S + 40): text(str(i + 1), x, PAD + (i * 100 + 50) * S + 12, 38, BOLD, halo=None)
X_, Y_ = px((1112, 78))
for i in range(8):
    a, long = i * math.pi / 4, 86 if i % 2 == 0 else 50
    d, s = (math.sin(a), -math.cos(a)), (math.cos(a) * 14, math.sin(a) * 14)
    poly([(d[0] * long, d[1] * long), (s[0] + d[0] * 14, s[1] + d[1] * 14), (0, 0)], fill(INK), (X_, Y_)); poly([(d[0] * long, d[1] * long), (-s[0] + d[0] * 14, -s[1] + d[1] * 14), (0, 0)], fill(PAPER), (X_, Y_)); poly([(d[0] * long, d[1] * long), (s[0] + d[0] * 14, s[1] + d[1] * 14), (0, 0), (-s[0] + d[0] * 14, -s[1] + d[1] * 14)], line(INK, 2), (X_, Y_))
text('N', X_, Y_ - 100, 46, BOLD, halo=None)

# ---- side panel --------------------------------------------------------------------------------
L, RIGHT = PAD * 2 + W * S + 20, PAD + W * S + PAD + PANEL - 50
y = PAD + 78
text('World Map', L, y, 104, BOLD, halo=None, align='l'); y += 58
text('Draft 1 of the plan. All names are working titles.', L, y, 34, ITALIC, halo=None, align='l'); y += 44


def heading(s):
    global y
    y += 46; text(s, L, y, 48, BOLD, '#8e2f24', align='l', halo=None); y += 14; c.drawLine(L, y, RIGHT, y, line('#8e2f24', 3)); y += 12


heading('The chain')
for n, name, _, _, block, needs, gains, _ in DUNGEONS:
    y += 48; number(n, L + 30, y + 14, 28); text(name, L + 76, y + 2, 42, BOLD, halo=None, align='l'); y += 42
    text(block + '.', L + 76, y, 32, ITALIC, halo=None, align='l'); y += 48
    x = L + 100
    if needs: item_icon(needs, x, y - 9, 23); x += 36 + text('opens it', x + 34, y, 32, halo=None, align='l') + 46
    else: x -= 24
    if gains:
        text('gives', x, y, 32, halo=None, align='l'); item_icon(gains, x + 112, y - 9, 23); text(ITEM_NAMES[gains].split(',')[0], x + 148, y, 32, BOLD, ITEMS[gains], halo=None, align='l')
    else: text('the ending', x, y, 32, BOLD, halo=None, align='l')
    y += 14
y += 26
heading('Signs')


def sign(draw, label, gap=54):
    global y
    y += gap; draw(L + 36, y - 11); text(label, L + 92, y, 34, halo=None, align='l')


sign(lambda x, y_: (c.drawLine(x - 34, y_, x + 34, y_, line('#8e2f24', 7.5, 1, [24, 15]))), 'Story route, dungeon by dungeon')
sign(lambda x, y_: c.drawLine(x - 32, y_, x + 34, y_, line(ITEMS['glider'], 8, 1, [3, 17])), 'Story route by glider')
sign(lambda x, y_: c.drawLine(x - 32, y_, x + 34, y_, line('#6d5231', 5.5, .9, [2, 13])), 'Other paths')


def fire(x, y_):
    c.drawCircle(x, y_, 19, fill('#f6d9a0')); c.drawCircle(x, y_, 19, line('#7a4a1e', 3.4)); poly([(0, -14), (7, -2), (5, 7), (-5, 7), (-7, -2)], fill('#e07a24'), (x, y_)); c.drawLine(x - 9, y_ + 10, x + 9, y_ + 10, line('#5a3a1e', 4))


sign(fire, 'Camp: rest and return point')
sign(lambda x, y_: (poly([(0, -20), (19, 12), (-19, 12)], fill('#2f5a73'), (x, y_)), c.drawCircle(x, y_ + 2, 5, fill(PAPER))), 'Viewpoint over the land')
sign(den, 'Gnarl den')
sign(camp, 'Camp of the enemies')
sign(lair, 'Lair of a giant, hidden')
y += 62; text('Secrets, by the item they need', L, y, 36, BOLD, halo=None, align='l'); y += 6
for k, item in enumerate(ITEMS):
    X_, Y_ = L + 36 + (k % 2) * 380, y + 48 + (k // 2) * 58
    item_icon(item, X_, Y_ - 11, 23); text(ITEM_NAMES[item].split(',')[0], X_ + 42, Y_, 34, halo=None, align='l')
y += 48 + 2 * 58 + 30
heading('What each dungeon gives back')
for n, change in enumerate(CHANGES):
    y += 60; number(n + 1, L + 26, y - 11, 22); text(change, L + 64, y, 31, halo=None, align='l')
y += 58; text('And every time the Sink grows a little deeper.', L, y, 33, ITALIC, halo=None, align='l'); y += 30
heading('Scale')
y += 40
for k in range(4): c.drawRect(skia.Rect.MakeXYWH(L + k * 50 * S, y, 50 * S, 18), fill(INK if k % 2 == 0 else PAPER)); c.drawRect(skia.Rect.MakeXYWH(L + k * 50 * S, y, 50 * S, 18), line(INK, 2.5))
for m in (0, 100, 200): text(f'{m} m', L + m * S, y + 56, 32, halo=None, align='l' if m == 0 else 'c')
text('40 s of running', L + 208 * S + 34, y + 18, 32, ITALIC, halo=None, align='l') if L + 208 * S + 260 < RIGHT else None
y += 100
text(f'One square is 100 m, {100 / RUN:.0f} s of running.', L, y, 34, halo=None, align='l')
legs = sum(np.hypot(*np.diff(curve(p), axis=0).T).sum() for *_, p in ROUTE)
for fact in (f'Across the map: {W} m, {W / RUN / 60:.0f} min of running.', f'All story legs: {legs / 1000:.1f} km, {legs / RUN / 60:.0f} min of running.', f'Longest glide on one breath: {STAMINA / GLIDE_COST * GLIDE:.0f} m.', f'Longest climb on one breath: {STAMINA / CLIMB_COST * CLIMB:.0f} m.'):
    y += 50; text(fact, L, y, 34, halo=None, align='l')

if not BARE: full.makeImageSnapshot().save(str(HERE / 'world-map.png'), skia.kPNG)

# ---- numbers for the plan -----------------------------------------------------------------------
print(f'panel ends at {y:.0f} of {PAD * 2 + H * S}')
print(f'trees {len(trees)}, highest point {high.max():.0f} m')
def verdict(name, d, top, foot):
    """Can the hero glide d metres from one height to another on one breath?"""
    loses, breath = d * FALL / GLIDE, d / GLIDE * GLIDE_COST
    ok = top - loses > foot + 3 and breath < STAMINA * .9
    print(f'{name}: {d:.0f} m, from {top:.0f} m to {foot:.0f} m, loses {loses:.0f} m and {breath:.0f} of {STAMINA:.0f} stamina, {top - loses - foot:.0f} m to spare' + ('' if ok else '  NOT POSSIBLE'))


gap = np.flatnonzero(coast[SPIRE[1]] <= 0); gap = gap[(gap > SPIRE[0]) & (gap < 260)]
verdict('to the lighthouse', len(gap), high[SPIRE[1], gap[-1] + 8], SPIRE_TOP)
back = [(x, y) for x, y in curve(ROUTE[2][2], step=1) if coast[int(y), int(x)] > 4 and x > 120][0]
verdict('back from the lamp room', math.dist(back, SPIRE), SPIRE_TOP + TOWER, high[int(back[1]), int(back[0])])
print(f'longest glide {STAMINA / GLIDE_COST * GLIDE:.0f} m, longest climb {STAMINA / CLIMB_COST * CLIMB:.0f} m, switch {math.dist(SWITCH, (729, 581)):.0f} m from the shore')
for item, p, what in SECRETS:
    if item != 'glider' or not any(math.dist(p, i[0]) < 5 for i in isles): continue
    d = np.hypot(X - p[0], Y - p[1]); own = d < 24
    spare = np.where((coast > 2) & ~own & (d < STAMINA / GLIDE_COST * GLIDE), high - d * FALL / GLIDE - high[int(p[1]), int(p[0])], -99)
    j, i = np.unravel_index(np.argmax(spare), spare.shape)
    print(f'{what}: best start {d[j, i]:.0f} m away at {high[j, i]:.0f} m, {spare[j, i]:.0f} m to spare' + ('' if spare[j, i] > 0 else '  NOT REACHABLE'))
total = 0
for a, b, p in ROUTE:
    q = curve(p); d = np.hypot(*np.diff(q, axis=0).T).sum(); total += d
    print(f'{a} to {b}: {d:.0f} m, {d / RUN / 60:.1f} min')
print(f'whole route {total:.0f} m, {total / RUN / 60:.0f} min; across {W} m: {W / RUN / 60:.0f} min')
for item, (x, y_), what in SECRETS: print(f'{"ABCDEFGHIJKL"[int(x // 100)]}{int(y_ // 100) + 1} {item}: {what}')
for (n, name, (x, y_), *_) in DUNGEONS: print(n, name, f'{"ABCDEFGHIJKL"[int(x // 100)]}{int(y_ // 100) + 1}, {high[int(y_), int(x)]:.0f} m')
