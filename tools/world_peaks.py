"""
The Forge Peaks, squares D1 to H3. tools/gen_world.py calls smith() last of all, so this part can change without moving
a tree outside of it: the road with bends up to the walled-up forge and the shoulder of rock over its tunnel, the
miners' way up the south face in stages, the high pass, the frozen tarn, the way over the ridge to the summit, the
shelf of the three icicles, and in the west the road to the old gallery.
"""
import math

import numpy as np
from scipy.ndimage import gaussian_filter

import world_plan as plan
from world_plan import H, W, X, Y, fbm, smooth

FORGE = 76.                      # floor of the tunnel behind the brick wall
GALLERY = 64.
BRINK = 150.                     # where the ropeway and the miners' way end
TARN = 149.5


def mix(a, b, k): return a * (1 - k) + b * k


def line_of(points, step=.25):
    """Points every step metres along a line of places: x, y and height."""
    p = np.array(points, float)
    s = np.r_[0, np.cumsum(np.hypot(*np.diff(p[:, :2], axis=0).T))]
    t = np.arange(0, s[-1] + step, step).clip(max=s[-1])
    return np.c_[[np.interp(t, s, p[:, k]) for k in range(3)]].T


def nearest(points, reach=20):
    """For every square metre: distance to a line of places, the height of the closest point on it, and whether it lies beyond the ends."""
    far, lay, past = np.full((H, W), 99.), np.zeros((H, W)), np.zeros((H, W), bool)
    p = np.array(points, float)
    x0, y0 = np.maximum(p[:, :2].min(0) - reach, 0).astype(int)
    x1, y1 = p[:, :2].max(0).astype(int) + reach + 1
    box = np.s_[y0:y1, x0:x1]
    x, y, d, h, e = X[box], Y[box], far[box], lay[box], past[box]
    for k, (a, b) in enumerate(zip(p, p[1:])):
        r = b - a
        s = ((x - a[0]) * r[0] + (y - a[1]) * r[1]) / max(1e-9, r[0] ** 2 + r[1] ** 2)
        t = np.clip(s, 0, 1)
        off = np.hypot(x - a[0] - r[0] * t, y - a[1] - r[1] * t)
        near = off < d
        d[near], h[near] = off[near], (a[2] + r[2] * t)[near]
        slack = .35 / max(.01, np.hypot(r[0], r[1]))
        e[near] = (k == 0) & (s[near] < -slack) | (k == len(p) - 2) & (s[near] > 1 + slack)
    return far, lay, past


def smith(high, water, plants, path, grass, shade, snow, kinds):
    """Returns the new maps and plants, the ground over the two tunnels, and the places the game has to know."""
    old, rng = high.copy(), np.random.default_rng(97)
    rough = fbm(7, 2, 121)
    trod, floors = np.full((H, W), 99.), []                         # metres to the nearest way; what one walks on

    def way(points, half=1.6, cut=5., fill=4., reach=14, rail=True):
        """Cuts a way into the ground. What stands higher is cut away, what lies lower is filled up."""
        nonlocal high, trod
        d, lay, past = nearest(points)
        off = np.maximum(0, d - half - .35 * np.abs(rough))
        high = np.where(d < reach, np.clip(high, lay - off * fill, lay + off * cut), high)
        if rail: trod = np.minimum(trod, d - half)
        floors.append((d, lay, half - .2, past))
        return points

    def rest(x, y, r, height, cut=5., fill=4., reach=13, square=False):
        """A level place."""
        nonlocal high, trod
        d = np.maximum(np.abs(X - x), np.abs(Y - y)) if square else np.hypot(X - x, Y - y)
        off = np.maximum(0, d - r - .5 * np.abs(rough))
        high = np.where(d < reach, np.clip(high, height - off * fill, height + off * cut), high)
        trod = np.minimum(trod, d - r + 1.2)
        floors.append((d, height, r - .4, True))

    # ---- the forge: a shoulder of rock over the tunnel, the forecourt, the road ---------------------------------
    fx, front = 536, 197
    back = np.maximum(0, front - Y)
    top = FORGE + 8 + 8.5 * (1 - np.exp(-back / 7)) + .4 * back + 1.6 * fbm(9, 2, 122) - 1.9 * np.maximum(0, np.abs(X - fx - 1) - 15 + 2 * rough)
    shoulder = (Y < front) & (Y > 148) & (np.abs(X - fx) < 34)
    high = np.where(shoulder, np.maximum(high, top), high)
    court = np.hypot(np.maximum(0, np.abs(X - fx) - 6), np.maximum(0, np.maximum(front - Y, Y - 206)))
    high = np.where((Y >= front) & (court < 7), mix(high, FORGE, 1 - smooth(.5, 7, court)), high)
    way(plan.FORGE_ROAD, 1.9, 2.2, 1.6, 16)
    # An apron slopes away to the south: the light in the joints can be seen from the land below.
    apron = FORGE - (Y - 205) * .54 + np.maximum(0, np.abs(X - fx) - 5.5 - .1 * (Y - 205)) * 1.3
    high = np.where((Y > 205) & (Y < 240) & (np.abs(X - fx) < 22), np.minimum(high, apron), high)

    # ---- the miners' way: seven bands across the south face, and between them something to climb ----------------
    for band in plan.MINERS_WAY: way(band, 1.5, 6., 6., 6)
    rest(622, 211.6, 4.3, 64., 6, 6, 9)                                             # the shelter
    rest(606, 209.2, .9, 97.5, 6, 6, 4)
    rest(600.5, 203, 4.2, 106., 6, 6, 9)                                              # the terrace under the chimney
    rest(601, 184.5, 4.6, BRINK, 5, 7, 10)
    # Room for the car of the ropeway.
    (rx, ry, low), (_, by, _) = plan.ROPEWAY
    rope = low + (ry - Y) / (ry - by) * (BRINK - low)
    lane = np.maximum(0, np.abs(X - rx) - 3.2)
    high = np.where((Y > by + 1) & (Y < ry - 20) & (lane < 8), np.minimum(high, rope - 6 + lane * 5), high)
    rest(rx, by - 1.6, 2.7, BRINK, 5, 7, 5, True)
    rest(rx, ry + 1.6, 3.2, low, 1.2, 1.2, 8, True)

    # ---- the high pass, over the brink to the tarn, and to the chimney in the north ------------------------------
    steps = plan.HIGH_PASS
    way(steps, 2.4, 5., 3., 9, rail=False)
    for band in plan.HIGH_WAYS: way(band, 1.7, 3.6, 3., 20)
    rest(612, 141, 8.2, TARN, 2.2, 2.2, 13)
    cx, cy = plan.CHIMNEY
    rest(cx, cy, 7.4, 143., 3, 3, 16)
    # The corner of the terrace that would hide the land below.
    high = np.where(np.hypot(X - 596.5, Y - 208.5) < 5.2, np.minimum(high, 105.4), high)
    # Up to the ridge, along it, and down on the other side.
    for band in plan.SUMMIT_WAY: way(band, 1.4, 5., 5., 8)
    rest(637.4, 140, 1.1, 196.5, 6, 6, 4)
    for band in plan.ICE_WAY: way(band, 1.5, 5., 5., 9)
    (sx, sy), (ex, ey) = plan.ICICLES[0], plan.ICICLES[-1]
    way([(sx, sy + 1.5, 157.4), (ex, ey, 155.4)], 3.1, 6., 5., 12)

    # ---- the old gallery ----------------------------------------------------------------------------------------------
    way(plan.GALLERY_ROAD, 1.6, 2.4, 1.8, 15)
    gx, gz = plan.GALLERY_MOUTH
    rest(gx, gz + 3.4, 3.6, GALLERY, 5, 2, 11)
    high = np.where((Y < gz + .5) & (Y > gz - 22) & (np.abs(X - gx) < 9), np.maximum(high, GALLERY + 4.6 + (gz - Y) * 1.1), high)

    # Cuts that run across the grid come out in steps. What one walks on gets its height back afterwards.
    cut_ = np.clip(gaussian_filter((np.abs(high - old) > .1).astype(float), 1.) * 1.6, 0, 1) * (Y != front) * (Y != front - 1) * (Y != gz) * (Y != gz - 1)
    high = mix(high, gaussian_filter(high, .85), cut_)
    # Beside the pass the old rock rises in teeth, and there it would be white.
    high = mix(high, gaussian_filter(high, 1.7), smooth(12, 6, np.hypot(X - 568, Y - 192)))
    # Where one way ends another may begin with a slope: the round ends and the level places come first, the ways last.
    for d, h, r, _ in floors: high = np.where(d < r, h, high)
    for d, h, r, past in floors: high = np.where((d < r) & ~np.asarray(past), h, high)

    # ---- what lies under a roof -----------------------------------------------------------------------------------------
    covered, roofs = high.copy(), []

    def dig(name, inside, floor, x0, x1, y0, y1):
        nonlocal high
        high = np.where(inside, floor, high)
        roofs.append(dict(name=name, x=x0, z=y0, w=x1 - x0 + 1, h=y1 - y0 + 1, floor=floor, heights=[round(float(v), 3) for v in covered[y0:y1 + 1, x0:x1 + 1].ravel()]))
        return inside

    hall = (np.abs(X - fx) <= 2) & (Y >= 184) & (Y <= front) | (X >= 525) & (X <= 538) & (Y >= 183) & (Y <= 189)
    dug = dig('Forge', hall, FORGE, 521, 542, 179, front)
    adit = (np.abs(X - gx) <= 2) & (Y >= gz - 17) & (Y <= gz) | (np.abs(X - gx) <= 4) & (Y >= gz - 19) & (Y <= gz - 12)
    dug |= dig('Gallery', adit, GALLERY, gx - 8, gx + 8, gz - 23, gz)

    # ---- colours ---------------------------------------------------------------------------------------------------------
    gy, gx_ = np.gradient(high)
    slope = np.hypot(gx_, gy)
    near = gaussian_filter((np.abs(high - old) > .08).astype(float), 1.5)             # where this step has touched the land
    # Around the forge the snow reaches further down than elsewhere. Somebody has swept the last steps.
    bowl = smooth(46, 26, np.hypot((X - fx) * .95, Y - 190))
    snow = np.maximum(snow, bowl * smooth(63, 78, high + 9 * fbm(26, 4, 20)))
    snow = np.maximum(snow, near * smooth(98, 118, high + 10 * rough))
    swept = smooth(3.4, 1.9, nearest([*plan.FORGE_ROAD[-3:], (fx, front - 1, FORGE)])[0] + .5 * rough)
    snow = snow * (1 - swept)
    snow = mix(snow, gaussian_filter(snow, 1.1), np.clip(gaussian_filter(near, 2) * 1.5, 0, 1) * (1 - swept))
    # The maps also paint the rock over a tunnel. Down there the floor has a colour of its own.
    worn = smooth(.9, -.7, trod + .5 * rough)
    path = np.maximum(path * (1 - near * (slope > .8)), worn * mix(.85, .42, snow))
    grass = grass * smooth(-.4, 1.6, trod) * (1 - np.clip(snow * 1.3, 0, 1)) * (1 - smooth(.62, .95, slope) * near)
    grass = np.where(dug | (court < 1) & (Y >= front), 0, grass)

    # ---- plants --------------------------------------------------------------------------------------------------------------
    px, py = plants[:, 1], plants[:, 2]
    i, j = py.astype(int).clip(0, H - 1), px.astype(int).clip(0, W - 1)
    big = np.isin(plants[:, 0], [kinds.index(k) for k in ('leaf', 'fir', 'snag', 'rock', 'bush')])
    away = lambda x, y: np.hypot(px - x, py - y)
    gone = big & (trod[i, j] < 2.4) | ~big & (trod[i, j] < .3) | dug[i, j] | big & (away(fx, 204) < 12) | big & (away(cx, cy) < 10) | big & (away(gx, gz) < 9) | big & (away(rx, ry) < 7)
    gone |= big & (slope[i, j] > 1.5) & (near[i, j] > .2)
    gone |= np.isin(plants[:, 0], [kinds.index(k) for k in ('flowers', 'fern', 'rushes')]) & (snow[i, j] > .4) & (near[i, j] > .1)
    gone |= big & (np.abs(px - fx) < 8 + .2 * (py - 205)) & (py > 200) & (py < 250)         # the light has to get out
    gone |= (np.abs(px - sx) < 6) & (py < sy + 3) & (py > ey - 3)
    # Nobody plants trees here: what stood in the way is gone.
    plants = plants[~gone]
    # Firs, bent by the wind, where the road and the way have a view worth framing.
    more = []
    kind = {k: kinds.index(k) for k in ('fir', 'rock', 'snag', 'gravel')}
    for what, x0, x1, y0, y1, count, scale in (('fir', 505, 575, 200, 262, 16, (.6, 1.05)), ('fir', 590, 660, 236, 256, 10, (.7, 1.1)), ('rock', 505, 566, 168, 214, 10, (.5, 1.3)), ('rock', 590, 640, 128, 200, 16, (.35, .9)),
                                               ('rock', 372, 408, 214, 252, 12, (.5, 1.2)), ('snag', 372, 410, 214, 254, 5, (.6, .9)), ('gravel', 505, 660, 120, 256, 90, (.4, 1.2)), ('gravel', 372, 410, 205, 254, 34, (.4, 1.2))):
        found = 0
        for _ in range(4000):
            if found == count: break
            x, y = rng.uniform(x0, x1), rng.uniform(y0, y1)
            a, b = int(y), int(x)
            free = 1. if what == 'gravel' else 3.4 if what == 'fir' else 2.2
            if slope[a, b] > .8 or trod[a, b] < free or dug[a, b] or np.isfinite(water[a, b]) or math.hypot(x - fx, y - 202) < 13 and what != 'gravel' or what == 'fir' and abs(x - fx) < 10 + .2 * (y - 205) or math.hypot(x - 614, y - 262) < 13 or math.hypot(x - rx, y - ry) < 7: continue
            if any(math.hypot(x - p[1], y - p[2]) < free * 1.6 for p in more): continue
            more.append((kind[what], x, y, rng.uniform(0, math.tau), rng.uniform(*scale)))
            found += 1
    plants = np.vstack([plants, np.array(more, np.float32)])
    shade = np.where(near > .3, np.minimum(shade, .4), shade)

    places = dict(forge=[fx, FORGE, front], gallery=[gx, GALLERY, gz], brink=BRINK, tarn=[612, TARN, 141], chimney=[cx, 143., cy], rope=[list(p) for p in plan.ROPEWAY], **{
        'road': [list(p) for p in plan.FORGE_ROAD], 'way': [[list(p) for p in band] for band in plan.MINERS_WAY], 'pass': [list(p) for p in plan.HIGH_PASS], 'high': [[list(p) for p in band] for band in plan.HIGH_WAYS],
        'summit': [[list(p) for p in band] for band in plan.SUMMIT_WAY], 'ice': [[list(p) for p in band] for band in plan.ICE_WAY], 'icicles': [list(p) for p in plan.ICICLES], 'gallery_road': [list(p) for p in plan.GALLERY_ROAD]})
    # What the ledges have become, and how high one has to climb between them.
    at = lambda p: float(high[int(round(p[1])), int(round(p[0]))])
    bands = plan.MINERS_WAY
    print('Forge Peaks: climbs of', ', '.join(f'{at(b[0]) - at(a[-1]):.0f}' for a, b in zip(bands, bands[1:])), f'm; shoulder up to {covered[185:197, 530:543].max():.1f} m; {int(gone.sum())} plants gone, {len(more)} new')
    for name, ways in (('road', [plan.FORGE_ROAD]), ('way', plan.MINERS_WAY), ('high', plan.HIGH_WAYS), ('summit', plan.SUMMIT_WAY), ('ice', plan.ICE_WAY), ('gallery', [plan.GALLERY_ROAD])):
        for k, points in enumerate(ways):
            q = line_of(points, 1.)
            h = high[q[:, 1].round().astype(int), q[:, 0].round().astype(int)]
            print(f'  {name} {k + 1}: {h[0]:.1f} to {h[-1]:.1f} m, steepest {np.abs(np.diff(h)).max():.2f}, off its height by {np.abs(h - q[:, 2]).max():.2f}')
    return high, plants, path, grass, shade, snow, roofs, places
