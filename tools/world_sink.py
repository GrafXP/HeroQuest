"""
The Sink, square E4 to G6. tools/gen_world.py calls dig() as its last step, when everything else on the
island stands. So this part can change without moving a single tree outside of it.

The plan only knows a smooth funnel. Here it becomes a hole that has fallen in: cliffs and terraces, a
ledge that winds down along the wall and passes behind the falling river, a cellar behind the water, the
floor with its pool, the shaft under the great seal, and the cracks that run out into the land.
Angles are degrees from east, clockwise on the map: 90 is south, 180 west, 270 north.
"""
import math

import numpy as np
from scipy.ndimage import distance_transform_edt, gaussian_filter, gaussian_filter1d, map_coordinates

import world_plan as plan
from world_plan import H, W, X, Y, fbm, smooth

CX, CY = plan.SINK
R = plan.SINK_R
FLOOR, SHAFT, SHAFT_R = -46., -64., 11.4
# How far down the wall is, 0 at the rim and 1 at the floor, by metres inwards from the rim: three cliffs, two terraces.
WALL = np.array([(0, 0), (1.6, .03), (4.6, .24), (8.8, .265), (12.5, .49), (17.8, .52), (22, .75), (27.8, .785), (33, .97), (38, 1)])
# The ledge: angle and height. It breaks off once, and goes on nine metres lower.
UPPER = [(139, None), (150, 32.4), (204, 11), (225, 10), (262, -3), (296, -13.6), (306, -14)]
LOWER = [(298, -23), (304, -23.4), (330, -28.5), (372, -37), (408, -44.5), (424, FLOOR)]
GAP = 171                       # here planks lie across the ledge
WARDENS = [270, 342, 54, 126, 198]
CRACKS = [(2, 38), (27, 30), (79, 52), (103, 33), (169, 40), (184, 26), (243, 34), (295, 44), (309, 27)]
FALL_SPEED = 5.                 # metres per second with which the river leaves the rock


def mix(a, b, k): return a * (1 - k) + b * k


def sample(field, x, y):
    return map_coordinates(field, [np.atleast_1d(y), np.atleast_1d(x)], order=1, mode='nearest')


def spot(angle, r):
    a = math.radians(angle)
    return CX + math.cos(a) * r, CY + math.sin(a) * r


def rim(pit, angle, value=0.):
    """Radius at which the pit begins in this direction."""
    r = np.arange(36, 100, .25)
    x, y = spot(angle, r)
    return float(r[np.argmax(sample(pit, x, y) >= R + value)])


def nearest(points):
    mark = np.full((H, W), -1)
    i, j = np.clip(points[:, 1].round().astype(int), 0, H - 1), np.clip(points[:, 0].round().astype(int), 0, W - 1)
    mark[i, j] = np.arange(len(points))
    _, (a, b) = distance_transform_edt(mark < 0, return_indices=True)
    index = mark[a, b]
    return np.hypot(X - points[index, 0], Y - points[index, 1]), index


def bell(angle, width):
    """1 in this direction from the middle, falling off over width degrees."""
    off = (np.degrees(np.arctan2(Y - CY, X - CX)) - angle + 180) % 360 - 180
    return np.exp(-(off / width) ** 2)


def dig(high, water, river, plants, path, grass, shade, kinds):
    """Returns the new maps and plants, the new end of the river, and the places the game has to know."""
    pit, rng = plan.pit, np.random.default_rng(61)
    old = high.copy()
    away = np.hypot(X - CX, Y - CY)
    flat = lambda at, r, height, soft=2.2: np.where(np.hypot(X - at[0], Y - at[1]) < r * soft,
                                                    height + (high - height) * smooth(r, r * soft, np.hypot(X - at[0], Y - at[1])), high)

    # ---- level ground for the wardens and for whoever throws ----------------------------------------
    wardens = []
    for k, angle in enumerate(WARDENS):
        x, y = spot(angle, rim(pit, angle) + (13 if k == 0 else 8.6))
        level = float(high[np.hypot(X - x, Y - y) < 3].mean())
        high = flat((x, y), 4.9, level, 1.9)
        wardens.append([round(x, 2), round(y, 2), round(level, 3)])
    head = (CX, wardens[0][1] + 8)                                        # in front of the first warden
    high = flat(head, 4.2, wardens[0][2])

    # ---- the ground as if nothing had fallen in: every point takes the height of the rim next to it ----
    outside = pit >= R + 1.5
    _, (a, b) = distance_transform_edt(~outside, return_indices=True)
    top = np.where(outside, high, gaussian_filter(high[a, b], 1.4))
    river = np.array(river)
    entry = int(np.argmax(sample(pit, river[:, 0], river[:, 2]) < R + 1.5))
    way = river[entry, [0, 2]] - river[entry - 3, [0, 2]]
    way = way / np.hypot(*way)
    inward = np.array([CX, CY]) - river[entry, [0, 2]]
    way = way + inward / np.hypot(*inward)
    way = way / np.hypot(*way)
    lip = river[entry, [0, 2]] + way * 8.2
    level = float(river[entry, 1]) - .12
    fall_angle = math.degrees(math.atan2(lip[1] - CY, lip[0] - CX)) % 360

    # ---- the wall ---------------------------------------------------------------------------------
    d = R - pit + 3.4 * fbm(21, 3, 80) * smooth(1, 9, R - pit) + 1.3 * fbm(8, 2, 81) * smooth(1, 5, R - pit)
    d = d + 17 * bell(fall_angle, 15) * smooth(11, 27, d)                   # the river has washed out a bay
    # The river's bed sticks out a little: hard rock.
    past = (X - river[entry, 0]) * way[0] + (Y - river[entry, 2]) * way[1]
    beside = np.abs((X - river[entry, 0]) * way[1] - (Y - river[entry, 2]) * way[0])
    tongue = (1 - smooth(3.4, 5.4, beside)) * (past > -4) * (past < 24)
    d = d - 7.6 * tongue * (1 - smooth(9, 12, d))
    deep = np.interp(d, WALL[:, 0], WALL[:, 1])
    wall = top * (1 - deep) + FLOOR * deep + (.8 * fbm(9, 3, 82) + .35 * fbm(4, 2, 83)) * smooth(.02, .1, deep) * (1 - smooth(.94, 1, deep))
    wall = np.where(deep >= 1, FLOOR + .16 * fbm(7, 3, 84) * smooth(SHAFT_R + 3.5, SHAFT_R + 6, away), wall)
    high = np.where(d > 0, wall, high)
    # The river flows on to the edge of the tongue.
    bed = (beside < 2.9) & (past > -4) & (past < 8.6)
    high = np.where(bed, np.minimum(high, level - .5 * np.sqrt(np.clip(1 - (beside / 3.1) ** 2, 0, 1))), high)

    # ---- the ledge --------------------------------------------------------------------------------
    ledges, worn, crossing = [], np.full((H, W), 99.), None
    for stops in (UPPER, LOWER):
        angles = np.array([s[0] for s in stops], float)
        start = float(sample(high, *spot(stops[0][0], rim(pit, stops[0][0]) + 1.5))[0])
        heights = np.array([start if s[1] is None else s[1] for s in stops])
        t = np.arange(angles[0], angles[-1], .4)
        h = gaussian_filter1d(np.interp(t, angles, heights), 9, mode='nearest')
        base, r = gaussian_filter(high, 1.6), []
        for angle, want in zip(t, h):
            q = np.arange(74, 15, -.25)
            r.append(q[np.argmax(sample(base, *spot(angle, q)) < want)])
        r = np.array(r)
        if stops is UPPER:
            r[t < 143] = rim(pit, 141) - .5 + (143 - t[t < 143]) * .9
            behind = np.abs(t - fall_angle)
            r = r + (np.hypot(lip[0] - CX, lip[1] - CY) - 3.9 - r) * (1 - smooth(6, 17, behind))      # behind the water: room for the leap
        r = gaussian_filter1d(r, 11, mode='nearest') - .4
        x, y = spot_all(t, r)
        s = np.r_[0, np.cumsum(np.hypot(np.diff(x), np.diff(y)))]
        fine = np.arange(0, s[-1], .5)
        q = np.c_[np.interp(fine, s, x), np.interp(fine, s, y)]
        hq = np.interp(fine, s, h)
        off, k = nearest(q)
        wide = 2.2 + .5 * fbm(8, 2, 85) + 1.1 * (1 - smooth(10, 20, np.abs(np.interp(fine, s, t) - fall_angle)))[k] * (stops is UPPER)
        over = np.maximum(0, off - wide)
        level_ = gaussian_filter(hq[k], .8)
        steep = 7. + 3. * fbm(6, 2, 86)
        # Never lower than the ledge on the side of the wall.
        inner = away > np.hypot(q[k, 0] - CX, q[k, 1] - CY)
        high = np.where(off < 13, np.clip(high, np.where(inner, level_ + over * .12, level_ - over * 5.5), level_ + over * steep), high)
        if stops is UPPER:
            # A piece of it has broken away.
            g = int(np.argmin(np.abs(np.interp(fine, s, t) - GAP)))
            gap = (np.abs(k - g) * .5 < 1.5 + .4 * fbm(5, 2, 87)) & (off < 6)
            high = np.where(gap, np.minimum(high, hq[g] - 8), high)
            crossing = [q[g - 5].tolist(), q[g + 5].tolist(), float(hq[g - 5]), float(hq[g + 5])]
        worn = np.minimum(worn, off)
        ledges.append([[round(float(v), 2) for v in (q[i, 0], hq[i], q[i, 1])] for i in list(range(0, len(q), 4)) + [len(q) - 1]])

    # Steep edges come out of the grid like the teeth of a saw. Rounding them hides it. Only the upper edges:
    # a rounded foot would be too steep to walk on and too flat to climb.
    soft = np.minimum(high, gaussian_filter(high, .85))
    high = np.where((pit < R + 5) & (d < 36), mix(high, soft, .75 * smooth(R + 5, R + 2, pit)), high)

    # ---- the cellar behind the water ----------------------------------------------------------------
    out = -np.array([math.cos(math.radians(fall_angle)), math.sin(math.radians(fall_angle))])       # towards the middle
    upper = np.array(ledges[0])
    at = upper[np.argmin(np.hypot(upper[:, 0] - lip[0] - out[0] * 3.9, upper[:, 2] - lip[1] - out[1] * 3.9))]
    den = float(at[1])
    u = (X - at[0]) * out[0] + (Y - at[2]) * out[1]                          # metres from the ledge towards the middle
    v = -(X - at[0]) * out[1] + (Y - at[2]) * out[0]
    room = (u < -1.2) & (u > -12.5) & (np.abs(v) <= 3.95)
    before = high.copy()
    high = np.where(room, den, high)
    j, i = np.nonzero(room)
    x0, x1, y0, y1 = i.min() - 3, i.max() + 3, j.min() - 3, j.max() + 3
    roof = dict(name='Veil', x=int(x0), z=int(y0), w=int(x1 - x0 + 1), h=int(y1 - y0 + 1), floor=den,
                heights=[round(float(q), 3) for q in before[y0:y1 + 1, x0:x1 + 1].ravel()])

    # ---- the floor ----------------------------------------------------------------------------------
    # North of the shaft a slot for the room behind the door. The pavement around the great seal lies over it.
    slot = (np.abs(X - CX) <= 3.2) & (Y < CY) & (Y > CY - 14.6)
    high = np.where(away < SHAFT_R + 3.2, np.where((away < SHAFT_R) | slot, SHAFT, FLOOR), high)
    seconds = math.sqrt(2 * (level - FLOOR) / 9.8)
    pool = lip + out * (FALL_SPEED * seconds)
    ring = np.hypot(X - pool[0], Y - pool[1]) + .9 * fbm(8, 2, 88)
    high = np.where((ring < 9.5) & (high < FLOOR + 6), np.minimum(high, FLOOR - .95 * (1 - smooth(4.2, 8.2, ring))), high)
    # A split in the floor drinks the water.
    side = np.array([-out[1], out[0]])
    drain = np.array([pool + side * q + out * (.09 * q * q) for q in np.arange(5.2, 17.5, .5)])
    off, k = nearest(drain)
    drop = np.minimum(8.5, .4 + np.arange(len(drain)) * .9)[k]
    high = np.where(off < 2.6, np.minimum(high, FLOOR - drop * (1 - smooth(1.1, 2.5, off)) - .001), high)

    # ---- cracks in the land around it -----------------------------------------------------------------
    cracks = []
    for angle, length in CRACKS:
        p = np.array(spot(angle, rim(pit, angle) - 4))
        a, line = math.radians(angle), [p]
        while len(line) * 4. < length + 6:
            a += rng.uniform(-.42, .42)
            a += .35 * (math.radians(angle) - a)
            p = p + np.array([math.cos(a), math.sin(a)]) * 4.
            line.append(p)
        line = np.array(line)
        s = np.arange(len(line)) * 4.
        fine = np.arange(0, s[-1], .5)
        q = np.c_[np.interp(fine, s, line[:, 0]), np.interp(fine, s, line[:, 1])]
        off, k = nearest(q)
        t = fine / fine[-1]
        half, down = (1.9 * (1 - .72 * t))[k] + .5 * fbm(5, 2, 89), (9.5 * (1 - t) ** .75 + .5)[k]
        cut = top - down * (1 - smooth(half * .55, half + .75, off))
        high = np.where((off < 4) & (worn > 4), np.minimum(high, cut), high)
        cracks.append([[round(float(v), 2) for v in p] for p in q[::4]])

    # ---- colours --------------------------------------------------------------------------------------
    touched = np.abs(high - old) > .02
    ledge_dirt = (1 - smooth(.8, 2.1, worn + .7 * fbm(6, 2, 53)))
    path = np.where(pit < R + 3, 0, path)
    path = np.maximum(path, .8 * ledge_dirt * (away > SHAFT_R + 8))
    grass = np.where((old - high > .3) | (pit < R + 6), 0, grass)
    hollow = smooth(1.5, 8, old - high) * (pit > R) + smooth(.3, .95, deep) * (d > 0)
    shade = np.maximum(shade, (np.clip(hollow, 0, 1) * .85).astype(np.float32))
    water = np.where(pit < R + 1.5, np.nan, water)
    water = np.where(bed & ~room, level, water)                              # who stands in the cellar is not in the river
    water = np.where((ring < 8.4) & (high < FLOOR - .1) & (np.abs(X - pool[0]) < 11), FLOOR - .1, water)

    # ---- plants: what stood on ground that has moved is gone ---------------------------------------------
    j, i = plants[:, 2].astype(int), plants[:, 1].astype(int)
    near_ = np.hypot(plants[:, 1] - CX, plants[:, 2] - CY) < R + 90
    kept = [~near_ | ((pit[j, i] > R + 2.5) & (np.abs(high - old)[j, i] < .12))]
    road = [((420, 604), (722, 372), 3.4)]                               # the old road, which ran right across
    for (ax, ay), (bx, by), half in road:
        along = ((plants[:, 1] - ax) * (bx - ax) + (plants[:, 2] - ay) * (by - ay)) / math.dist((ax, ay), (bx, by))
        across = np.abs((plants[:, 1] - ax) * (by - ay) - (plants[:, 2] - ay) * (bx - ax)) / math.dist((ax, ay), (bx, by))
        kept.append(~near_ | (across > half) | (along < 0) | (pit[j, i] > R + 52))
    busy = [((x, y), 8.5) for x, y, _ in wardens] + [(head, 9), (spot(139, rim(pit, 139) + 4), 8), (spot(323, rim(pit, 323) + 9), 13)]
    for (x, y), r in busy: kept.append(np.hypot(plants[:, 1] - x, plants[:, 2] - y) > r)
    kept = np.logical_and.reduce(kept)
    more = []
    gy, gx = np.gradient(high)
    slope = np.hypot(gx, gy)

    def sow(count, kind, inside, scale, steepest, gap):
        """Tries count times to put a plant where inside is true."""
        spots = np.argwhere(inside & (slope < steepest) & (worn > 3.2))
        for q in rng.choice(len(spots), min(count, len(spots)), replace=False):
            y, x = spots[q] + rng.uniform(0, 1, 2)
            if any(math.dist((x, y), m[1:3]) < gap for m in more) or any(math.dist((x, y), p) < r for p, r in busy): continue
            more.append((kind, x, y, rng.uniform(0, math.tau), rng.uniform(*scale)))

    ground = (away > SHAFT_R + 6) & (high < FLOOR + 1.2) & (high > FLOOR - .3) & (ring > 9.5)
    sow(60, 'rock', ground, (.5, 1.7), .8, 4.6)
    sow(260, 'gravel', ground, (.5, 1.4), .8, 1.7)
    sow(90, 'rock', (d > 6) & (deep < .95) & (pit < R), (.5, 1.5), 1.1, 4)
    sow(150, 'gravel', (worn < 9) & (d > 4) & (deep < .98), (.4, 1.), 1., 2)
    sow(46, 'rock', (pit > R + 1) & (pit < R + 7), (.9, 2.4), .9, 6)
    # The game gives the plants of a kind their shapes in turn. So nobody may leave the list: a place that has
    # become free goes to a new plant of the same kind, or its old one moves next to another one nearby.
    plants, fields = plants.copy(), (near_ & kept & (away[j, i] > R + 25))
    for q in np.flatnonzero(~kept):
        kind = plants[q, 0]
        new = next((m for m in more if kinds.index(m[0]) == kind), None)
        if new is not None:
            more.remove(new)
            plants[q, 1:] = new[1:]
            continue
        friends = np.flatnonzero(fields & (plants[:, 0] == kind))
        for _ in range(40):
            x, y = plants[rng.choice(friends), 1:3] + np.array(spot(rng.uniform(0, 360), rng.uniform(1.6, 5))) - (CX, CY)
            if not touched[int(y), int(x)] and slope[int(y), int(x)] < .6 and path[int(y), int(x)] < .05 and np.isnan(water[int(y), int(x)]): break
        plants[q, 1:3] = x, y
    plants = np.vstack([plants, np.array([(kinds.index(m[0]), *m[1:]) for m in more], np.float32)])

    end = [[round(float(v), 3) for v in (*(river[entry, [0, 2]] + way * q), level, 2.9)] for q in np.arange(0, 8.7, 1.45)]
    line = river[:entry].tolist() + [[x, y, z, half] for x, z, y, half in end]
    drink = [[round(float(v), 3) for v in (p[0], FLOOR - .1 - max(0, q - 4) ** 1.35 * .5, p[1], 1.5)] for q, p in enumerate(drain[:14])]
    places = dict(floor=FLOOR, shaft=SHAFT, wardens=wardens, ledges=ledges, planks=crossing, cracks=cracks, cellar=[*[round(float(q), 3) for q in at], round(fall_angle, 2)],
                  fall=[round(float(q), 3) for q in (lip[0], level, lip[1], out[0], out[1], FALL_SPEED)], pool=[round(float(pool[0]), 2), FLOOR - .1, round(float(pool[1]), 2), 9.5], drain=drink,
                  rim=[round(rim(pit, angle), 2) for angle in range(0, 360, 5)])
    changed = np.abs(high - old) > .001
    print(f'the Sink: {int(changed.sum())} square metres shaped, farthest {away[changed].max():.0f} m from the middle; rim {top[(pit > R) & (pit < R + 1)].min():.0f} to {top[(pit > R) & (pit < R + 1)].max():.0f} m, '
          f'river falls {level - FLOOR:.0f} m at {fall_angle:.0f} degrees, ledges {len(ledges[0]) * 2} and {len(ledges[1]) * 2} m')
    return high, water, line, plants, path, grass, shade, roof, places, touched


def spot_all(t, r):
    a = np.radians(t)
    return CX + np.cos(a) * r, CY + np.sin(a) * r
