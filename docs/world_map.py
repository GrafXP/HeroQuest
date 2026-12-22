# /// script
# requires-python = ">=3.11,<3.13"
# dependencies = ["numpy", "scipy", "skia-python"]
# ///
"""Draws docs/world-map.png, the plan of the land. Nothing in the game reads this file.

    uv run docs/world_map.py

All places are in metres, x to the east and y to the south, from the north-west corner of the map.
Move a number, run it again, and the map, the walking times and the checks at the end follow.
"""
import math
from pathlib import Path

import numpy as np
import skia
from scipy.ndimage import distance_transform_edt, gaussian_filter, map_coordinates, zoom

HERE = Path(__file__).parent
W, H = 1200, 1000                # metres
S = 3                            # pixels per metre
PAD, PANEL = 70, 860
RUN, GLIDE, FALL, GLIDE_COST, STAMINA, CLIMB, CLIMB_COST = 5.0, 6.5, 1.7, 5.0, 100.0, .8, 5.5   # PlayerController.cs

# ---- the plan ----------------------------------------------------------------------------------
COAST = [(238, 132), (300, 84), (372, 94), (440, 58), (520, 68), (590, 48), (668, 72), (742, 58), (806, 98), (872, 74), (948, 86), (1010, 64), (1064, 106), (1050, 154), (1108, 190), (1138, 256),
         (1102, 318), (1124, 372), (1074, 420), (1066, 464), (1118, 500), (1144, 560), (1094, 612), (1110, 668), (1060, 716), (1010, 744), (1018, 794), (1070, 840), (1042, 876), (976, 860), (930, 834),
         (896, 884), (830, 918), (764, 894), (716, 914), (668, 880), (642, 838), (600, 842), (580, 886), (528, 928), (452, 912), (400, 874), (344, 894), (286, 850), (236, 824), (204, 770), (158, 730),
         (144, 660), (170, 602), (166, 560), (177, 505), (172, 452), (208, 404), (182, 352), (216, 306), (198, 262), (166, 228), (190, 172)]
SPIRE, SPIRE_R, SPIRE_TOP, TOWER = (72, 505), 17, 22, 45      # rock and lighthouse, metres
LAKE, LAKE_R = (868, 596), (122, 88)
SINK, SINK_R = (572, 478), 62
START = (540, 790)
TERRACE = (186, 505)             # where the glide to the lighthouse begins
SWITCH = (806, 566)              # the gate switch in the lake
ITEMS = {'glider': '#1f9488', 'bow': '#5f8f2c', 'axe': '#c9761f', 'greatsword': '#b23a32', 'spear': '#6350b8'}
ITEM_NAMES = {'glider': 'Glider', 'bow': 'Bow', 'axe': 'Axe, throw and recall', 'greatsword': 'Greatsword', 'spear': 'Spear'}
# number, name, place, entrance, what blocks it, item needed, item gained, label offset
DUNGEONS = [
    (1, 'Cliff Monastery', (236, 622), (262, 636), 'The door is broken open', None, 'glider', (12, 104)),
    (2, 'Lighthouse', SPIRE, SPIRE, 'A gorge too wide to jump', 'glider', 'bow', (44, 118)),
    (3, 'Drowned Mill', (886, 592), (828, 600), 'A gate switch far out over the water', 'bow', 'axe', (30, 104)),
    (4, 'Overgrown Crypt', (988, 246), (988, 262), 'A door bound shut with roots', 'axe', 'greatsword', (0, 104)),
    (5, 'Forge in the Snow', (536, 178), (536, 200), 'A walled-up tunnel', 'greatsword', 'spear', (0, 106)),
    (6, 'Beneath the Land', SINK, (572, 428), 'Five seals in a row, one throw', 'spear', None, (0, 0)),
]
ROUTE = [   # the story route, leg by leg
    ('Start', '1', [START, (492, 766), (430, 742), (372, 706), (326, 668), (286, 646), (262, 636)]),
    ('1', '2', [(240, 600), (214, 556), TERRACE, (130, 505), (90, 505)]),
    ('2', '3', [(90, 494), (136, 480), (184, 466), (226, 436), (290, 412), (366, 428), (440, 470), (486, 524), (560, 566), (640, 580), (712, 590), (752, 580)]),
    ('3', '4', [(842, 504), (822, 446), (846, 386), (900, 338), (950, 300), (988, 262)]),
    ('4', '5', [(950, 218), (880, 204), (800, 216), (720, 238), (640, 244), (576, 226), (536, 200)]),
    ('5', '6', [(530, 226), (516, 286), (540, 344), (564, 396), (572, 428)]),
]
PATHS = [[(540, 790), (584, 740), (600, 670), (586, 600), (560, 566)], [(600, 700), (700, 730), (780, 750), (852, 760)], [(852, 760), (930, 742), (990, 700), (1040, 640), (1060, 560), (1030, 470), (1000, 380), (988, 300)],
         [(196, 424), (230, 350), (250, 270), (300, 220), (380, 214), (450, 226), (536, 226)], [(752, 580), (760, 660), (800, 716), (852, 760)], [(372, 706), (400, 620), (440, 540), (450, 480)]]
RIVERS = [([(700, 190), (742, 240), (770, 300), (812, 350), (800, 420), (842, 480), (858, 530)], 3.2, 9), ([(882, 676), (868, 720), (884, 772), (862, 826), (838, 894), (826, 936)], 9, 13),
          ([(430, 206), (446, 262), (430, 320), (468, 366), (490, 412), (524, 446)], 2.6, 5.5)]
CAMPS = [('Home fire', (506, 820), (0, 34)), ("Pilgrims' rest", (344, 692), (6, 36)), ('Moor fire', (246, 392), (0, 36)), ('Edge camp', (478, 556), (-14, 38)), ('Ferry house', (738, 622), (-12, 38)),
         ("Woodcutters' camp", (880, 326), (-10, -24)), ("Miners' hut", (614, 262), (18, 36)), ('Salt huts', (984, 726), (0, 36))]
VIEWS = [(204, 598), (690, 132), (1096, 262), (742, 872), (1040, 846)]
FOES = [('G', (446, 660)), ('G', (690, 690)), ('G', (330, 330)), ('G', (930, 424)), ('G', (1054, 214)), ('C', (404, 500)), ('C', (640, 420)), ('C', (450, 150)), ('C', (1022, 556)), ('W', (292, 470)), ('W', (820, 140)),
        ('W', (690, 520)), ('W', (1056, 366))]
SECRETS = [('glider', (112, 706), 'Skerry below the high cliffs'), ('glider', (1180, 520), 'Sea stack in the east'), ('glider', (640, 116), 'Ledge below the summit'),
           ('bow', (300, 572), 'Two lamps in the cliff wall'), ('bow', (704, 752), 'Chimes in the old oak'), ('bow', (770, 338), 'Bell across the river'),
           ('axe', (860, 806), 'Raised rope bridge'), ('axe', (296, 292), 'Root cellar on the moor'), ('axe', (208, 704), 'Hanging basket at the cliff'),
           ('greatsword', (506, 716), 'Barrow in the home meadow'), ('greatsword', (1060, 700), 'Cracked sea wall'), ('greatsword', (384, 168), 'Old gallery'),
           ('spear', (1062, 312), 'Three knots in the wood'), ('spear', (252, 258), 'Row of moor stones'), ('spear', (728, 112), 'Three icicles in a row')]
REGIONS = [('HOME MEADOWS', (372, 846), 34, 5, '#3d4a1c'), ('HIGH CLIFFS', (302, 752), 30, 4, '#4a4326'), ('GREY MOOR', (300, 348), 32, 5, '#4b4730'), ('FORGE PEAKS', (372, 122), 36, 7, '#35404a'),
           ('ROOTWOOD', (972, 158), 36, 7, '#1f3a1c'), ('MILL WATER', (968, 492), 32, 5, '#20424a'), ('SALT COAST', (1012, 776), 26, 4, '#5d4a24'), ('THE SINK', (712, 470), 30, 6, '#4a2f28')]
SEAS = [('Lantern Sound', (84, 366), -66), ('Southern Sea', (560, 972), 0), ('Eastern Sea', (1166, 730), 78), ('Quiet Bay', (626, 908), 0)]
# Things to steer by, between the dungeons.
LANDMARKS = [('stones', (330, 382), 'Moor circle'), ('oak', (668, 768), 'Old oak'), ('barrow', (474, 706), 'Barrow'), ('wreck', (608, 862), 'Wreck'), ('ruin', (420, 604), 'Toll house'), ('ruin', (936, 392), 'Watchtower'),
             ('arch', (1092, 446), 'Sea arch'), ('stones', (1070, 176), 'Hunting stones'), ('ruin', (722, 372), 'Old farm'), ('mast', (786, 194), 'Beacon'), ('ruin', (926, 802), 'Salt works')]
CHANGES = ['The wind is back: updrafts rise along the cliffs.', 'The light turns again and shows ways over the sea.', 'The river runs: the mill and its bridges work.', 'The wood draws back and opens its old roads.', 'The forge burns: ice melts, the high pass is free.']


# ---- terrain -----------------------------------------------------------------------------------
rng = np.random.default_rng(11)
Y, X = np.mgrid[0:H, 0:W].astype(float)


def fbm(scale, octaves=4, seed=0):
    """Smooth noise, about -1..1. scale: metres of the largest lumps."""
    r, out, total = np.random.default_rng(seed), np.zeros((H, W), np.float32), 0.
    for k in range(octaves):
        cell = scale / 2 ** k
        grid = r.uniform(-1, 1, (int(H / cell) + 4, int(W / cell) + 4))
        step = 4 if cell > 24 else 2 if cell > 10 else 1      # large lumps need few samples
        part = map_coordinates(grid, [Y[::step, ::step] / cell + 1, X[::step, ::step] / cell + 1], order=3, mode='nearest', output=np.float32)
        out += (zoom(part, step, order=1, mode='nearest', grid_mode=True) if step > 1 else part) * .5 ** k
        total += .5 ** k
    return out / total * 1.5


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def near(p, r):
    return np.exp(-((X - p[0]) ** 2 + (Y - p[1]) ** 2) / (2 * r * r))


WX, WY = fbm(120, 3, 5) * 26, fbm(120, 3, 6) * 26


def blob(cx, cy, rx, ry, soft=.4, warp=1.):
    d = np.hypot((X + WX * warp - cx) / rx, (Y + WY * warp - cy) / ry)
    return 1 - smooth(1 - soft, 1 + soft * .4, d)


def curve(points, closed=False, step=4):
    """Catmull-Rom spline through points."""
    p = np.array(points, float)
    p = np.vstack([p[-1], p, p[:2]]) if closed else np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for t in np.linspace(0, 1, max(2, int(np.hypot(*(c - b)) / step)), endpoint=False):
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out if closed else out + [p[-2]])


def path_of(points, closed=False, k=1., off=(0, 0)):
    path = skia.Path()
    path.moveTo(points[0][0] * k + off[0], points[0][1] * k + off[1])
    for x, y in points[1:]: path.lineTo(x * k + off[0], y * k + off[1])
    if closed: path.close()
    return path


def raster(points):
    surface = skia.Surface(W, H)
    surface.getCanvas().clear(skia.ColorBLACK)
    surface.getCanvas().drawPath(path_of(points, True), skia.Paint(Color=skia.ColorWHITE, AntiAlias=False))
    return surface.toarray()[..., 0] > 128


def sdf(mask):
    return distance_transform_edt(mask) - distance_transform_edt(~mask)


calm = 1 - near((130, 505), 46) - .7 * near((112, 706), 40)          # the gorge keeps the width it was planned with
coast = sdf(raster(curve(COAST, True))) + (9 * fbm(70, 4, 1) + 3 * fbm(18, 2, 2)) * calm
isles = [(SPIRE, SPIRE_R, SPIRE_TOP), ((330, 942), 13, 9), ((1180, 520), 11, 9), ((352, 956), 6, 5), ((112, 706), 9, 14), ((128, 736), 5, 8), ((1160, 598), 7, 9), ((224, 76), 8, 12), ((706, 958), 6, 4)]
for (x, y), r, _ in isles:
    coast = np.maximum(coast, r - np.hypot(X - x, Y - y) + (1.6 * fbm(16, 2, 3) if r != SPIRE_R else 0))
land = coast > 0

plateau = blob(232, 634, 104, 128, .22) * (1 - .8 * blob(395, 640, 60, 120, .5))
peaks = blob(520, 128, 330, 92, .6)
wood = blob(972, 262, 178, 168, .45)
moor = blob(270, 330, 130, 130, .5)
ridge = 1 - np.abs(fbm(150, 5, 8)) * 1.5
high = 9 + 7 * fbm(170, 4, 4) + 7 * smooth(0, 160, coast)
high += 60 * plateau + 42 * np.exp(-(np.hypot(X - 226, Y - 622) / 46) ** 4) + 5 * plateau * fbm(40, 3, 9)
high += peaks * (46 + 118 * np.clip(ridge, 0, 1) ** 1.4 + 22 * fbm(50, 3, 10)) + 90 * near((470, 116), 60) * peaks + 74 * near((690, 128), 46) * peaks
high += 20 * wood + 9 * wood * fbm(60, 3, 12) + 17 * moor + 5 * moor * fbm(45, 3, 13) + 22 * blob(1090, 330, 60, 220, .5)
high += 14 * near((560, 478), 120) + 27 * near((1110, 538), 36)
# The way up to the forge, and gentler ground where people live.
for spot, r, level in ((START, 60, 12), ((536, 214), 26, 74), ((742, 610), 26, 13), (TERRACE, 18, 66), ((988, 262), 22, 34)):
    k = near(spot, r)
    high = high * (1 - k) + level * k
steep = np.clip(blob(160, 560, 90, 190, .5) + blob(1130, 420, 90, 260, .5) + .6 * blob(190, 300, 60, 160, .5) + .7 * peaks, 0, 1)
high = np.minimum(high, np.where(coast > 0, coast * (.28 + 7 * steep), 0))
for (x, y), r, top in isles:
    d = r - np.hypot(X - x, Y - y)
    high = np.where(d > 0, np.minimum(top + 2 * fbm(12, 2, 14), d * 9), high)
water = np.hypot((X + .8 * WX - LAKE[0]) / LAKE_R[0], (Y + .8 * WY - LAKE[1]) / LAKE_R[1])
lake = (1 - water) * 95
lake = np.minimum(lake, np.hypot(X - 890, Y - 594) - 21)       # the mill stands on its own rock
high = np.where(lake > -26, 12 + np.clip(-lake, 0, 26) / 26 * (high - 12), high)
pit = np.hypot(X - SINK[0], (Y - SINK[1]) * 1.06) + 5 * fbm(40, 3, 15)
high += 5 * np.exp(-((pit - SINK_R - 12) / 14) ** 2)
high = np.where(pit < SINK_R, high - 78 * smooth(0, SINK_R * .62, SINK_R - pit), high)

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
busy = [(d[2], 44) for d in DUNGEONS] + [(d[3], 16) for d in DUNGEONS] + [(p, 17) for _, p, _ in CAMPS] + [(p, 13) for _, p, _ in SECRETS] + [(p, 13) for _, p in FOES] + [(p, 12) for p in VIEWS] + [(START, 22), (SWITCH, 10)] + [(p, 20) for _, p, _ in LANDMARKS]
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
for name, at, size, spread, colour in REGIONS: text(name, *px(at), size * 1.5, BOLD, colour, spread=spread * 2, wide=9, alpha=.92)

# The sink: five seals around the rim, the row of five at its northern edge.
for i in range(5):
    a = -math.pi / 2 + i * math.tau / 5
    X_, Y_ = px((SINK[0] + (SINK_R + 13) * math.cos(a), SINK[1] + (SINK_R + 11) * math.sin(a)))
    shape([(-9, 6), (-7, -27), (0, -34), (7, -27), (9, 6)], '#cfc5ae', (X_, Y_), 1.25)
    c.drawCircle(X_, Y_ - 20, 6, fill(list(ITEMS.values())[i]))
X_, Y_ = px((572, 436))
for i in range(5):
    c.drawCircle(X_, Y_ + i * 17, 8.5 - i * .7, fill(PAPER)); c.drawCircle(X_, Y_ + i * 17, 8.5 - i * .7, line(ITEMS['spear'], 3.5))

for f, d in ((forge, 5), (crypt, 4), (mill, 3), (monastery, 1), (lighthouse, 2)): f(*px(DUNGEONS[d - 1][2]))
# The switch in the lake and the shut gate of the mill's causeway.
X_, Y_ = px((797, 600)); c.drawLine(*px((752, 586)), *px((872, 602)), line(INK, 15)); c.drawLine(*px((752, 586)), *px((872, 602)), line('#b7a98d', 10))
shape(box(-12, -40, 12, 8), '#4d4336', (X_, Y_)); [c.drawLine(X_ + k, Y_ - 36, X_ + k, Y_ + 4, line('#c9bda3', 2.4)) for k in (-6, 0, 6)]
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
for kind, at in FOES:
    X_, Y_ = px(at); c.drawCircle(X_, Y_, 17, fill('#4a2a2a')); c.drawCircle(X_, Y_, 17, line(PAPER, 2.6)); text(kind, X_, Y_ + 9, 27, BOLD, PAPER, halo=None)
for item, at, _ in SECRETS: item_icon(item, *px(at), 21)

for n, name, at, door, block, needs, gains, off in DUNGEONS:
    X_, Y_ = px(at)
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
sign(lambda x, y_: (c.drawCircle(x, y_, 17, fill('#4a2a2a')), text('G', x, y_ + 9, 27, BOLD, PAPER, halo=None)), 'Enemies: Gnarl, Clinker, Whistler')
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

full.makeImageSnapshot().save(str(HERE / 'world-map.png'), skia.kPNG)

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
print(f'longest glide {STAMINA / GLIDE_COST * GLIDE:.0f} m, longest climb {STAMINA / CLIMB_COST * CLIMB:.0f} m, switch {math.dist(SWITCH, (752, 580)):.0f} m from the shore')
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
