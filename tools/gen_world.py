# /// script
# requires-python = ">=3.11,<3.13"
# dependencies = ["numpy", "scipy", "skia-python"]
# ///
"""
Builds the ground of the island from the plan in docs/world_plan.py.

    uv run tools/gen_world.py

Writes assets/world/island.bin (heights, water, ground colours and plants, packed with gzip) and
assets/world/island.json (rivers, bridges, roofs and named places). scripts/World/Island/Land.cs
reads both. The game uses the numbers of the plan: x is x, the plan's y is z, the sea lies at 0.

The plan gives the large shapes. This script adds what one needs to walk on it: level places,
paths, river beds and gorges, a sea floor, the hollow under the barrow.
"""
import gzip
import json
import math
import sys
from pathlib import Path

import numpy as np
from scipy.ndimage import binary_dilation, distance_transform_edt, gaussian_filter, map_coordinates

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'docs'))
import world_plan as plan                                                         # noqa: E402
from world_plan import H, W, X, Y, curve, fbm, near, smooth                       # noqa: E402

OUT = ROOT / 'assets/world'
CELLS = (1216, 1024)            # 19 x 16 tiles of 64 m, a little more than the map
DROP = 1.4                      # metres of ground under the water where it is too deep to wade
rng = np.random.default_rng(23)


def mix(a, b, k): return a * (1 - k) + b * k


def at(field, x, y):
    """Value of a map at a point, between the grid points."""
    x, y = np.clip(x, 0, W - 1.001), np.clip(y, 0, H - 1.001)
    i, j = np.floor(y).astype(int), np.floor(x).astype(int)
    u, v = x - j, y - i
    return (field[i, j] * (1 - u) + field[i, j + 1] * u) * (1 - v) + (field[i + 1, j] * (1 - u) + field[i + 1, j + 1] * u) * v


def along(points, step=.5):
    """Points every step metres along the spline of the plan."""
    q = curve(points, step=1)
    s = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]
    t = np.arange(0, s[-1], step)
    return np.c_[np.interp(t, s, q[:, 0]), np.interp(t, s, q[:, 1])]


def nearest(points):
    """For every square metre: distance to the closest of the points, and its index."""
    mark = np.full((H, W), -1)
    i, j = np.clip(points[:, 1].round().astype(int), 0, H - 1), np.clip(points[:, 0].round().astype(int), 0, W - 1)
    mark[i, j] = np.arange(len(points))
    _, (a, b) = distance_transform_edt(mark < 0, return_indices=True)
    index = mark[a, b]
    return np.hypot(X - points[index, 0], Y - points[index, 1]), index


coast, lake, pit, plateau, peaks, wood, moor = plan.coast, plan.lake, plan.pit, plan.plateau, plan.peaks, plan.wood, plan.moor

# ---- large shapes -------------------------------------------------------------------------------
high = gaussian_filter(plan.high, 1.2)
open_land = np.clip(1 - peaks * 1.6, 0, 1) * np.clip(1 - plateau * 1.5, 0, 1) * smooth(8, 46, coast) * smooth(6, 46, -lake) * smooth(plan.SINK_R + 14, plan.SINK_R + 60, pit) \
    * (1 - near(plan.DUNGEONS[4][3], 34))
high += open_land * (3.4 * fbm(86, 3, 50) + .9 * fbm(27, 2, 51))
high += smooth(4, 20, coast) * .16 * fbm(8, 2, 52)
# The floor of the sea: shallow off the beaches, deep under the cliffs.
deep = np.clip(-coast * (.2 + .9 * plan.steep), 0, 13)
high = np.where(coast > 0, np.where(coast < 12, np.maximum(high, .02), high), -deep)
high = np.where(lake > 0, 12 - np.minimum(6.5, lake * .24), high)

# Rock: ridges on the mountains, buttresses and ledges on every cliff. The plan only knows smooth walls.
high += np.clip(peaks * 1.5, 0, 1) * smooth(34, 90, high) * (12 * (1 - 2.2 * np.abs(fbm(58, 4, 64))) + 4 * fbm(17, 3, 65))
gy, gx = np.gradient(high)
crag = smooth(.55, 1.25, gaussian_filter(np.hypot(gx, gy), 2.5)) * (1 - near(plan.TERRACE, 15)) * (1 - .6 * smooth(plan.SINK_R + 20, plan.SINK_R - 4, pit))
for spot in plan.DUNGEONS[:5]: crag *= 1 - near(spot[3], 13)
push = crag * (coast > 2)
high = map_coordinates(high, [Y + push * (7 * fbm(24, 3, 60) + 2 * fbm(8, 2, 61)), X + push * (7 * fbm(24, 3, 62) + 2 * fbm(8, 2, 63))], order=1, mode='nearest')
tier = 7.2
rung = (high + 2.6 * fbm(54, 3, 66)) / tier
high = high + .62 * push * tier * (smooth(.22, .78, rung % 1) - rung % 1)


# ---- level places -------------------------------------------------------------------------------
def level(p, r, height=None):
    global high
    d = np.hypot(X - p[0], Y - p[1])
    h = high[d < r].mean() if height is None else height
    high = mix(high, h, 1 - smooth(r, r * 2.8, d))
    return h


PLACE = {name: at_ for _, at_, name in plan.LANDMARKS}
FOES = [p for _, p in plan.FOES]
level(plan.START, 9)
for name, p, _ in plan.CAMPS:
    level(p, 6.5 if name == "Pilgrims' rest" else 9)
for p in plan.VIEWS[:2]: level(p, 3.5)                    # shelves for the cliff and summit lookouts
for kind, p, _ in plan.LANDMARKS:
    if kind in ('stones', 'ruin', 'mast'): level(p, 9)
for p in FOES[:3]: level(p, 8)
oak = PLACE['Old oak']
level(oak, 12)
high += 1.6 * np.exp(-(np.hypot(X - oak[0], Y - oak[1]) / 9) ** 4)
# A bank of sand carries the wreck and leads out to it.
wreck = PLACE['Wreck']
bank = near(wreck, 13) + near((596, 852), 9)
high = np.where(coast < 3, np.maximum(high, -.42 - 14 * (1 - smooth(.05, .75, bank))), high)

# ---- paths --------------------------------------------------------------------------------------
def grade(points, most, cut=1.35, fill=.8, reach=45, ends=None):
    """Cuts and fills the ground along a path until it is nowhere steeper than most, or evenly between two heights."""
    global high
    q = along(points)
    h = at(gaussian_filter(high, 3), q[:, 0], q[:, 1])
    s = np.arange(len(q)) * .5
    fall = most * np.abs(s[:, None] - s[None, :])
    h = gaussian_filter(((h[None, :] + fall).min(1) + (h[None, :] - fall).max(1)) / 2, 6, mode='nearest')
    if ends: h = np.linspace(*ends, len(q))
    d, k = nearest(q)
    off = np.maximum(0, d - 1.9 - .8 * fbm(9, 2, 56))
    level_ = gaussian_filter(h[k], 1.)
    high = np.where(d < reach, np.clip(high, level_ - off * fill, level_ + off * cut), high)


grade(plan.PATHS[3], .46)       # through the rock step of the moor


# The high cliffs: the way up in stages, the monastery's places, the terrace and the lighthouse.
def shelf(x, y, half_x, half_y, height, cut=6., fill=3., reach=26, corner=1.6):
    """A level place in a wall. What stands higher is cut away steeply, what lies lower is filled up."""
    global high
    a, b = np.abs(X - x) - half_x + corner, np.abs(Y - y) - half_y + corner
    d = np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0) - corner
    off = np.maximum(0, d + np.clip(d, 0, 3) * .28 * fbm(9, 2, 57))
    high = np.where(d < reach, np.clip(high, height - off * fill, height + off * cut), high)


LEDGES = [(358.5, 701, 2.2, 5, 30.5), (267, 654, 2.6, 6, 43.5)]                    # rests on the two climbs
shelf(224, 627, 12, 12, 113, 2.5, 3, 7, 7)                                         # crown, with the chapel
for ledge in LEDGES: shelf(*ledge)
shelf(258, 655, 4, 4.5, 55)                                                        # where the second climb ends
shelf(253, 636, 9, 16, 55)                                                         # forecourt
shelf(256, 612.5, 3.5, 2.5, 106, 4, 9, 9)                                          # upper landing of the lift
CROWN = [(256, 612.5), (248, 612.5), (240, 617), (234, 621)]
RIDGE = plan.ROUTE[1][2][:8]
grade(CROWN, .5, 3, 5, 7, (106, 113))
grade(RIDGE, .55, 2.6, 4, 11, (113, 70))
shelf(256, 612.5, 3.5, 2.5, 106, 4, 9, 9)
shelf(204, 540, 2.5, 2.5, 70, 2, 4, 8)
shelf(188, 505, 7, 8, 66, 2, 9, 12, 5)                                                  # terrace
sx, sy = plan.SPIRE
shelf(sx, sy, 15.5, 15.5, 22, 9, 9, 26, 15.5)
rock = np.hypot(X - sx, Y - sy)
high = np.where((rock > 18.6) & (rock < 46), np.minimum(high, -7), high)            # deep water right at its foot
shelf(112, 706, 6, 6, 14, 4, 5, 12, 6)                                             # skerry

LEGS = [plan.DRAFT_LEG if a == '4' else p for a, _, p in plan.ROUTE if a != '1'] + plan.PATHS
LEGS += [[(338, 686), (326, 672), (300, 657), (282, 652)]]                         # across the wooded step, between the climbs
LEGS[0] = LEGS[0][:4] + [(367, 703)]                                               # the road ends where the climbing begins
LEGS[1] = LEGS[1][2:]           # the route from the lighthouse starts where the glider lands
ways = np.vstack([along(p) for p in LEGS])
way, _ = nearest(ways)
even = gaussian_filter(high, 5)
gy, gx = np.gradient(even)
calm = 1 - smooth(.55, .95, np.hypot(gx, gy))
high = mix(high, even, (1 - smooth(1.3, 5.5, way)) * calm * (coast > 4) * (lake < -4))
way = np.minimum(way, nearest(np.vstack([along(CROWN), along(RIDGE)]))[0])
path = (1 - smooth(.75, 1.7, way + .8 * fbm(6, 2, 53))) * calm * (coast > 5) * (lake < -2)

# ---- rivers -------------------------------------------------------------------------------------
water = np.where(coast < 6, 0., np.nan)                                            # height of the surface
water[(pit < plan.SINK_R + 30)] = np.nan
water[lake > -3] = 12
rivers, wet, stream = [], np.zeros((H, W), bool), np.full((H, W), 1e9)
COURSE = [dict(depth=.62, bank=.72), dict(depth=DROP + .5, bank=1.15), dict(depth=.62, bank=.95, more=[(541, 459), (553, 470)])]
for (points, w0, w1), how in zip(plan.RIVERS, COURSE):
    q = along(list(points) + how.get('more', []))
    ground = gaussian_filter(high, 2.)
    y = np.minimum.accumulate(at(ground, q[:, 0], q[:, 1]) - .55)
    to_lake = np.flatnonzero((at(lake, q[:, 0], q[:, 1]) > 0)[len(q) // 2:])
    out_of_lake = at(lake, q[0, 0], q[0, 1]) > -30
    if out_of_lake: y = np.minimum(y, 12)
    elif len(to_lake): y = np.maximum(y, 12)
    y = np.maximum(np.minimum.accumulate(gaussian_filter(y, 6, mode='nearest')), 12 if len(to_lake) and not out_of_lake else -60)
    if out_of_lake: y = np.maximum(y, 0)
    half = np.linspace(w0, w1, len(q)) * .5
    d, k = nearest(q)
    d = d + (.9 * fbm(14, 2, 54) + .35 * fbm(5, 2, 55)) * smooth(.3, 2, d)
    ys, hs = gaussian_filter(y[k], 1.), half[k]
    dry = (lake < -1) & (coast > 0)
    bed = ys - how['depth'] * np.sqrt(np.clip(1 - (d / (hs + .6)) ** 2, 0, 1))
    reach = np.maximum(0, d - hs - 1.4)
    side = ys + .3 + reach * how['bank'] + (reach / 11) ** 3 * 6        # further out the valley walls stand up steeply
    carved = np.where(d < hs + .6, bed, np.minimum(high, side))
    carved = np.where((d >= hs + .6) & (d < hs + 3), np.maximum(carved, ys + .3 * smooth(hs + .6, hs + 1.6, d)), carved)
    high = np.where(dry & (d < hs + 60), np.minimum(np.maximum(carved, bed), np.where(d < hs + 3, 1e9, high)), high)
    zone = dry & (d < hs + 1.2)
    water = np.where(zone, ys, water)
    wet |= zone
    stream = np.minimum(stream, d - hs)
    stop = len(q)
    if len(to_lake) and not out_of_lake: stop = min(len(q), len(q) // 2 + to_lake[0] + 8)
    rivers.append([[round(float(v), 3) for v in (q[i, 0], y[i], q[i, 1], half[i] + 1.3)] for i in range(0, stop, 4)])

# ---- bridges, wherever a path meets a river ------------------------------------------------------
bridges = []
for points in LEGS:
    a = along(points)
    for line in rivers:
        b = np.array(line)
        d = np.hypot(a[:, None, 0] - b[None, :, 0], a[:, None, 1] - b[None, :, 2])
        i, j = np.unravel_index(np.argmin(d), d.shape)
        if d[i, j] > 3 or min(j, len(b) - j) < 3 or any(math.dist(a[i], (p['x'], p['z'])) < 14 for p in bridges): continue
        t = a[min(i + 6, len(a) - 1)] - a[max(i - 6, 0)]
        t = t / np.hypot(*t)
        ends = []
        for side in (-1, 1):
            # Out from the water until the ground is as high as it was before the river cut through.
            for s in np.arange(b[j, 3], 34, .5):
                p = a[i] + t * side * s
                if at(stream, *p) > 1.6 and at(high, *p) > b[j, 1] + .28 and (at(even, *p) - at(high, *p) < 1.1 or at(stream, *p) > 9): break
            ends.append([float(p[0]), float(at(high, *p)), float(p[1])])
        bridges.append(dict(x=float(a[i][0]), z=float(a[i][1]), a=ends[0], b=ends[1], water=float(b[j, 1])))

# From the ridge over the saddle to the terrace. There is no river below, only air.
bridges.append(dict(x=198.5, z=526.5, a=[204., 70., 539.], b=[193., 66., 513.4], water=float(high[517:536, 190:206].min())))

# ---- the barrow: a mound over a stone chamber, dug from the south --------------------------------
roofs = []
bx, by = PLACE['Barrow']
floor = float(level((bx, by), 17))
d = np.hypot(X - bx, Y - by)
mound = floor + 5.4 * np.clip(1 - (d / 15.5) ** 2, 0, 1) ** 1.3
full = np.where(d < 15.5, np.maximum(high, mound), high)
dug = ((np.abs(X - bx) <= 3) & (np.abs(Y - by) <= 3)) | ((np.abs(X - bx) <= 1) & (Y >= by) & (Y <= by + 16))
high = np.where(dug, floor, full)
# The shrine of the two lamps: a room 8 m into the wall, open to the east.
hx, hy = 271, 572
den = float(at(high, 279., 572.))
inside = (X >= hx - 6) & (X <= hx + 7) & (np.abs(Y - hy) <= 2)
before = high.copy()
high = np.where(inside, den, high)
dug |= inside
x0, x1, y0, y1 = hx - 9, hx + 9, hy - 5, hy + 5
roofs.append(dict(name='Lamps', x=x0, z=y0, w=x1 - x0 + 1, h=y1 - y0 + 1, floor=den, heights=[round(float(v), 3) for v in before[y0:y1 + 1, x0:x1 + 1].ravel()]))
x0, x1, y0, y1 = bx - 6, bx + 6, by - 6, by + 16
roofs.append(dict(name='Barrow', x=x0, z=y0, w=x1 - x0 + 1, h=y1 - y0 + 1, floor=floor, heights=[round(float(v), 3) for v in full[y0:y1 + 1, x0:x1 + 1].ravel()]))

# ---- colours ------------------------------------------------------------------------------------
gy, gx = np.gradient(high)
slope = np.hypot(gx, gy)
rough = fbm(26, 4, 20)
dead = np.clip((1 - smooth(plan.SINK_R + 6, plan.SINK_R + 78, pit + 10 * rough)), 0, 1)
sand = (1 - smooth(6, 15, coast + 4 * rough)) * (1 - smooth(3.5, 6, high)) * (1 - smooth(.4, .8, slope))
sand = np.maximum(sand, np.where(lake > -9, .75 * (1 - smooth(3, 8, -lake + 2 * rough)), 0))
snow = smooth(96, 118, high + 16 * rough) * smooth(.25, .6, peaks)
clear = [((253, 636), 17), ((224, 627), 11), ((188, 505), 9), (plan.SPIRE, 8), (plan.START, 5), (PLACE['Barrow'], 9)] + [(p, 5.5) for _, p, _ in plan.CAMPS] + [(p, 5) for p in FOES[:3]]
grass = (1 - smooth(.62, .95, slope)) * (1 - smooth(.12, .5, path)) * (1 - smooth(.2, .7, sand)) * (1 - snow) * (1 - smooth(.25, .7, dead)) * (1 - .55 * wood)
grass *= (1 - .45 * moor) * (coast > 4) * (lake < -3) * ~wet * (1 - smooth(70, 105, high))
for p, r in clear: grass *= smooth(r * .75, r * 1.35, np.hypot(X - p[0], Y - p[1]) + 1.6 * rough)
grass[binary_dilation(dug, iterations=2)] = 0
# Leave room for the windblown tips of tufts around the skerry's vent and seal, and the Whistler ring.
for x, y in [(109.4, 706), (114.4, 706), (292, 470)]:
    grass[np.hypot(X - x, Y - y) < 2.9] = 0
# The salt pans are turned thirteen degrees from the world grid.
sx, sy = PLACE['Salt works']
angle = math.radians(13)
u = (X - sx) * math.cos(angle) + (Y - sy) * math.sin(angle)
v = (Y - sy) * math.cos(angle) - (X - sx) * math.sin(angle)
pans = (np.abs(u) < 8) & (np.abs(v) < 6.8)
grass[pans] = 0

# ---- regions, for the name that appears when the hero arrives ------------------------------------
REGIONS = ['', 'Home Meadows', 'High Cliffs', 'Grey Moor', 'Forge Peaks', 'Rootwood', 'Mill Water', 'Salt Coast', 'The Sink']
region = np.zeros((H, W), np.uint8)
region[(Y > 690) & (X < 830)] = 1
region[(X > 880) & (Y > 640)] = 7
region[lake > -52] = 6
region[plateau > .35] = 2
region[(moor > .4) & (X < 430)] = 3
region[wood > .4] = 5
region[peaks > .45] = 4
region[pit < plan.SINK_R + 50] = 8
region[coast < 0] = 0

# ---- plants -------------------------------------------------------------------------------------
KINDS = ('leaf', 'fir', 'bush', 'rock', 'snag', 'fern', 'flowers', 'rushes', 'gravel', 'driftwood')
LEAF, FIR, BUSH, ROCK, SNAG, FERN, FLOWERS, RUSHES, GRAVEL, DRIFTWOOD = range(len(KINDS))
busy = [(d_[2], 40) for d_ in plan.DUNGEONS] + [(d_[3], 14) for d_ in plan.DUNGEONS] + [(p, 15) for _, p, _ in plan.CAMPS] + [(plan.DRAFT_GALLERY if n == 'Old gallery' else plan.DRAFT_ROW if n == 'Row of moor stones' else plan.DRAFT_WALL if n == 'Cracked sea wall' else p, 11) for _, p, n in plan.SECRETS] + [(p, 11) for p in FOES] \
    + [((x, y), max(a, b) + 3) for x, y, a, b, _ in LEDGES] + [((253, 648), 12), ((258, 655), 8), ((256, 612), 8), ((224, 627), 17), ((188, 505), 13), ((204, 540), 5), (plan.SPIRE, 22), ((112, 706), 10), ((278, 651), 6), ((364, 702), 5), ((284, 572), 9)] \
    + [(p, 10) for p in plan.VIEWS] + [(plan.START, 20)] + [(p, 19) for _, p, _ in plan.LANDMARKS] + [((b['x'], b['z']), 14) for b in bridges]
rich = np.clip(1.25 * smooth(.2, .7, wood) + .03 + .75 * smooth(.42, .8, fbm(110, 3, 21)) + .5 * peaks * (high < 92), 0, 1)
plants = []


def sow(cell, chance, kind, scale, room, way_room, steepest, keep_off=1.):
    """One try in every cell x cell metres. kind and chance are functions of the grid place."""
    for gy_ in range(0, H, cell):
        for gx_ in range(0, W, cell):
            x, y = gx_ + rng.uniform(0, cell), gy_ + rng.uniform(0, cell)
            i, j = min(H - 1, int(y)), min(W - 1, int(x))
            if rng.random() > chance[i, j] or coast[i, j] < room or lake[i, j] > -room or slope[i, j] > steepest or way[i, j] < way_room or stream[i, j] < 3.3: continue
            if any(math.dist((x, y), p) < r * keep_off for p, r in busy): continue
            plants.append((kind(i, j), x, y, rng.uniform(0, math.tau), rng.uniform(*scale)))


def tree(i, j):
    if peaks[i, j] > .3 or (moor[i, j] > .4 and rng.random() < .55): return FIR
    if moor[i, j] > .4: return SNAG
    return FIR if wood[i, j] > .5 and rng.random() < .16 else LEAF


alive = (pit > plan.SINK_R + 44) & (high < 112)
# Leave open fields between copses. Smaller groves frame bends in the roads and the foot of the hills.
grove = smooth(.05, .69, fbm(43, 3, 71)) * (1 - .8 * moor)
verge = smooth(2, 6, way) * (1 - smooth(8, 22, way))
canopy = np.clip(.83 * rich + .05 + grove * (.39 + .32 * verge) + .09 * verge, 0, .94)
sow(6, canopy * alive, tree, (.72, 1.43), 8, 4.6, .86)
sow(9, .33 * smooth(.45, .85, dead) * (pit > plan.SINK_R + 8), lambda i, j: SNAG, (.64, 1.25), 6, 4, .8)
sow(6, (.15 + .38 * canopy + .19 * verge + .16 * moor) * alive * (1 - snow) * (high < 95), lambda i, j: BUSH, (.58, 1.55), 5, 2.4, .8, .62)

# Outcrops gather on steep ground, around the rim of the Sink and on headlands.
crags = smooth(.12, .72, fbm(36, 3, 72))
outcrop = np.clip(.05 + .17 * crags + .22 * moor + .49 * smooth(.32, .85, slope) + .19 * peaks + .30 * dead + .16 * sand, 0, .87)
sow(7, outcrop, lambda i, j: ROCK, (.52, 2.16), 1, 3.9, 1.5, .76)
sow(12, crags * (.14 + .56 * smooth(.4, 1.1, slope) + .21 * peaks), lambda i, j: ROCK, (2.2, 4.8), 2, 7, 1.8)

# The jetty, fence and field walls are narrower than the clearings in the plan.
boundaries = [((634, 824), (622, 846), 2), ((523, 775), (435, 743), .45), ((498, 742), (556, 722), .45),
              ((556, 722), (566, 678), .45), ((498, 742), (488, 772), .45), ((620, 742), (646, 802), .45),
              ((400, 800), (452, 786), .45), ((400, 800), (392, 836), .45)]


def clear_of_walls(plant):
    kind, x, y, _, s = plant
    radius = (1.5 if kind == ROCK else .72) * s
    for (u, v), (a, b), half_width in boundaries:
        dx, dy = a - u, b - v
        t = min(1, max(0, ((x - u) * dx + (y - v) * dy) / (dx * dx + dy * dy)))
        if math.hypot(x - u - dx * t, y - v - dy * t) < radius + half_width: return False
    return True


plants = list(filter(clear_of_walls, plants))
shade = np.zeros((H, W), np.float32)
for kind, x, y, _, s in plants:
    if kind in (LEAF, FIR): shade[int(y), int(x)] += s
    elif kind == ROCK: shade[int(y), int(x)] += s * .53
shade = np.clip(gaussian_filter(shade, 2.6) * 34, 0, 1)

# Small plants and fragments have no collision. Use patches at two scales so these follow the
# habitat even at a distance. Keep floors, man-made clearings and the middle of the road bare.
patch = smooth(-.12, .52, fbm(12, 3, 73))
bank = np.minimum(-lake, stream)
edge = (way > 1.5) & (way < 3.5)
dry = (coast > .35) & (bank > .4) & (slope < .72) & ~dug
open_air = ~binary_dilation(dug, iterations=3) & ~pans


def scatter(kind, cell, chance, scale):
    y, x = np.mgrid[0:H:cell, 0:W:cell]
    x, y = x + rng.random(x.shape) * cell, y + rng.random(y.shape) * cell
    i, j = y.astype(int).clip(max=H - 1), x.astype(int).clip(max=W - 1)
    keep = open_air[i, j] & (rng.random(x.shape) < chance[i, j])
    for a, b in zip(x[keep], y[keep]):
        plants.append((kind, a, b, rng.uniform(0, math.tau), rng.uniform(*scale)))


scatter(FERN, 3, grass * patch * (.10 + .97 * shade + .77 * wood + .13 * verge), (.55, 1.55))
scatter(FLOWERS, 3, grass * (.024 + .26 * patch + .29 * edge + .18 * moor) * (1 - .8 * shade), (.62, 1.43))
scatter(RUSHES, 1, (bank > -.16) * (bank < 2.5) * (coast > 3) * (slope < .74) * (way > 3) * (1 - dead) * (.16 + .66 * patch), (.65, 1.42))
scatter(GRAVEL, 3, dry * (way > .9) * (.045 + .45 * edge + .34 * sand + .5 * outcrop + .4 * shade), (.35, 1.28))
scatter(DRIFTWOOD, 4, dry * (way > 3) * (slope < .31) * (.22 * sand + .067 * wood), (.48, 1.17))
plants = np.array(plants, np.float32)

# ---- the Sink, last of all: whatever happens there leaves the rest of the island as it is ----------
import world_sink                                                                 # noqa: E402
high, water, rivers[2], plants, path, grass, shade, roof, sink_places, _ = world_sink.dig(high, water, rivers[2], plants, path, grass, shade, KINDS)
roofs.append(roof)

# ---- the lake, its dam and what lies under the water ----------------------------------------------------
import world_mill                                                                 # noqa: E402
high, water, rivers, plants, path, grass, sand, shade, moor, dead, mill_places = world_mill.flood(high, water, rivers, plants, path, grass, sand, shade, moor, dead, KINDS)
import world_wood                                                                 # noqa: E402
high, plants, path, grass, shade, roof, wood_places = world_wood.root(high, water, plants, path, grass, shade, KINDS)
roofs.append(roof)
for b in bridges:
    if b['z'] > 700: b['water'] = round(float(np.nanmin(water[int(b['z']) - 3:int(b['z']) + 4, int(b['x']) - 3:int(b['x']) + 4])), 3)

# ---- camps and lairs of the enemies: also after everything else, so that no other tree moves -----------
for place, p, r, height in plan.STRONGHOLDS + plan.LAIRS:
    d = np.hypot(X - p[0], Y - p[1])
    h = high[d < r].mean() if height is None else height
    high = np.where(np.isnan(water), mix(high, h, 1 - smooth(r * .9, r * 1.55, d)), high)
    far = np.hypot(plants[:, 1] - p[0], plants[:, 2] - p[1])
    plants = plants[~(np.isin(plants[:, 0], (LEAF, FIR, SNAG, ROCK)) & (far < r + 1.5) | (plants[:, 0] == BUSH) & (far < r * .8))]
    shade = shade * smooth(r - 4, r + 4, d)
    if place == 'skarn':        # snow, and a round place in it that is warm
        snow = np.maximum(snow, 1 - smooth(r * 1.4, r * 1.9, d)) * smooth(9.5, 11.5, d)
        grass = grass * smooth(r * 1.4, r * 1.9, d)
        path = np.maximum(path, .8 * (1 - smooth(9, 12, d)))
        plants = plants[~(np.isin(plants[:, 0], (BUSH, FERN, FLOWERS, RUSHES, DRIFTWOOD)) & (np.hypot(plants[:, 1] - p[0], plants[:, 2] - p[1]) < r * 1.75))]
    elif place not in dict((n, 0) for n, *_ in plan.LAIRS):
        path = np.maximum(path, .85 * (1 - smooth(r * .3, r * .72, d)))
        grass = grass * smooth(r * .3, r * .75, d)

# ---- the Forge Peaks, around the camps and lairs that are there already -------------------------------------------
import world_peaks                                                                # noqa: E402
high, plants, path, grass, shade, snow, peak_roofs, peak_places = world_peaks.smith(high, water, plants, path, grass, shade, snow, KINDS)
roofs += peak_roofs

# ---- the bog in the Grey Moor, and what stands around it ----------------------------------------------------------------
import world_moor                                                                 # noqa: E402
high, water, plants, path, grass, shade, moor, moor_roofs, moor_places = world_moor.soak(high, water, plants, path, grass, shade, moor, KINDS)
roofs += moor_roofs

# ---- the Salt Coast: spit, lagoon, dunes ---------------------------------------------------------------------------------
import world_salt                                                                 # noqa: E402
high, water, plants, path, grass, sand, shade, snow, coast, region, salt_places = world_salt.brine(high, water, plants, path, grass, sand, shade, snow, coast, region, KINDS)

# ---- room for the small puzzles, last of all: everything else stays where it is ---------------------------------------
stay = np.ones(len(plants), bool)
tall, low_ = np.isin(plants[:, 0], (LEAF, FIR, SNAG, ROCK)), ~np.isin(plants[:, 0], (LEAF, FIR, SNAG, ROCK, GRAVEL))
for (x, z), wide_, small in plan.TRAIL_ROOM:
    far = np.hypot(plants[:, 1] - x, plants[:, 2] - z)
    stay &= ~(tall & (far < wide_ + plants[:, 4] * np.where(plants[:, 0] == ROCK, 1.2, .3)) | (plants[:, 0] == BUSH) & (far < wide_ - .4) | low_ & (far < small + .3))
    if small: grass = grass * smooth(small * .8, small * 1.25, np.hypot(X - x, Y - z))
(x, z), (u, v) = plan.TRAIL_WIRE
t_ = np.clip(((plants[:, 1] - x) * (u - x) + (plants[:, 2] - z) * (v - z)) / ((u - x) ** 2 + (v - z) ** 2), 0, 1)
stay &= ~(np.isin(plants[:, 0], (LEAF, FIR, SNAG)) & (np.hypot(plants[:, 1] - x - t_ * (u - x), plants[:, 2] - z - t_ * (v - z)) < 3.6 * plants[:, 4]))
# They keep their place in the list, without a size: the shape of every plant hangs on its number, and nothing else may change.
plants[~stay, 4] = 0

# ---- write --------------------------------------------------------------------------------------
wide, deep_ = CELLS[0] + 1, CELLS[1] + 1


def fit(a, fill): return np.pad(a, ((0, deep_ - H), (0, wide - W)), constant_values=fill)


def byte(*maps): return np.dstack([fit(np.clip(m, 0, 1) * 255, 0).round().astype(np.uint8) for m in maps]).tobytes()


low, step = -70., 360 / 65534
pack = lambda a: ((a - low) / step + 1).round().astype('<u2')
surface = fit(np.where(np.isnan(water), -999, water), 0.)
data = np.array([0x314C5148, wide, deep_, len(plants)], '<i4').tobytes() + np.array([low, step], '<f4').tobytes()
data += pack(fit(high, -13.)).tobytes() + np.where(surface < -900, 0, pack(np.maximum(surface, low))).astype('<u2').tobytes()
data += byte(moor, wood, peaks, dead) + byte(path, sand, snow, grass) + byte(np.clip(-coast / 51, 0, 1), shade, plateau, region / 255.)
data += plants.astype('<f4').tobytes()
OUT.mkdir(parents=True, exist_ok=True)
(OUT / 'island.bin').write_bytes(gzip.compress(data, 6, mtime=0))
places = dict(start=plan.START, smooth=[[*plan.SPIRE, 25], [*plan.STACK, plan.STACK_R + 3.2], [*plan.EAST_STACK, 15.5]], sink=[*plan.SINK, plan.SINK_R], hollow=sink_places, mill=mill_places, wood=wood_places, peaks=peak_places, moor=moor_places, salt=salt_places, regions=REGIONS, rivers=rivers, bridges=bridges, roofs=roofs,
              camps={n: p for n, p, _ in plan.CAMPS}, views=plan.VIEWS, landmarks=PLACE, foes=plan.FOES,
              dungeons={d_[1]: dict(at=d_[2], door=d_[3]) for d_ in plan.DUNGEONS}, secrets={n: dict(at=p, needs=i) for i, p, n in plan.SECRETS})
(OUT / 'island.json').write_text(json.dumps(places, separators=(',', ':')), encoding='utf-8')

counts = {n: int((plants[:, 0] == k).sum()) for k, n in enumerate(KINDS)}
print(f'island.bin {len(data) / 1e6:.1f} MB, packed {(OUT / "island.bin").stat().st_size / 1e6:.1f} MB; heights {high.min():.0f} to {high.max():.0f} m; plants {counts}')
for b in bridges: print(f"bridge at {b['x']:.0f},{b['z']:.0f}: {math.dist(b['a'], b['b']):.0f} m long, {min(b['a'][1], b['b'][1]) - b['water']:.1f} m over the water")
for (p, _, _), line in zip(plan.RIVERS, rivers): print(f'river from {line[0][1]:.1f} m to {line[-1][1]:.1f} m, {len(line) * 2} m')
if '--picture' in sys.argv:
    import skia
    light = np.clip(.62 + .75 * (gx * .6 + gy * .6) / np.sqrt(1 + slope ** 2), 0, 1.2)[..., None]
    c = np.array([110, 150, 60.]) * np.ones((H, W, 1))
    for m, rgb in ((moor, (120, 115, 80)), (wood, (60, 100, 45)), (shade, (45, 80, 35)), (dead, (95, 75, 70)), (smooth(.8, 1.2, slope), (130, 120, 105)), (snow, (235, 240, 245)), (sand, (215, 195, 140)), (path, (170, 130, 80))):
        c = c * (1 - m[..., None]) + np.array(rgb) * m[..., None]
    c = c * light
    under = np.nan_to_num(water, nan=-999) > high
    c[under] = c[under] * .35 + np.array([70, 140, 165]) * .65
    rgba = np.dstack([np.clip(c, 0, 255).astype(np.uint8), np.full((H, W), 255, np.uint8)]).copy()
    skia.Image.fromarray(rgba, skia.kRGBA_8888_ColorType).save(sys.argv[-1], skia.kPNG)
