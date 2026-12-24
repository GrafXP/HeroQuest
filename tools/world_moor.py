"""
The Grey Moor, squares C3 to D5. tools/gen_world.py calls soak() after everything else, so this part can change without
moving a tree outside of it: the bog between the step of rock and the hill, its dry isles, the peat cut on its eastern
bank, the mound over the root cellar, the stair up the step of rock, and the level places on top.
"""
import math

import numpy as np
from scipy.ndimage import gaussian_filter

import world_plan as plan
from world_peaks import line_of, mix, nearest
from world_plan import H, W, X, Y, curve, fbm, raster, sdf, smooth

DEEP = 2.3                       # metres of black water under the moss


def soak(high, water, plants, path, grass, shade, moor, kinds):
    """Returns the new maps and plants, the ground over the cellar, and the places the game has to know."""
    old, rng = high.copy(), np.random.default_rng(131)
    rough, lumps, level = fbm(7, 2, 121), fbm(17, 3, 133), plan.BOG
    trod, floors = np.full((H, W), 99.), []

    def way(points, half=1.5, cut=1.6, fill=1.3, reach=14, tread=True):
        nonlocal high, trod
        d, lay, past = nearest(points)
        off = np.maximum(0, d - half - .35 * np.abs(rough))
        high = np.where(d < reach, np.clip(high, lay - off * fill, lay + off * cut), high)
        if tread: trod = np.minimum(trod, d - half)
        floors.append((d, lay, half - .2, past))

    def rest(x, y, r, height, cut=1.6, fill=1.3, reach=13):
        nonlocal high
        d = np.hypot(X - x, Y - y)
        off = np.maximum(0, d - r - .5 * np.abs(rough))
        high = np.where(d < reach, np.clip(high, height - off * fill, height + off * cut), high)
        floors.append((d, height, r - .4, True))

    # ---- the bog: level, two metres deep under its moss, with banks one can walk down -------------------------------
    shore = sdf(raster(curve(plan.BOG_SHORE, True))) + .9 * lumps
    out = np.maximum(0, -shore)
    near_ = (X > 225) & (X < 345) & (Y > 285) & (Y < 410)
    # The first two metres are gentle: nobody who gets there slides back.
    bank = level + .15 + .36 * np.minimum(out, 2.6) + np.maximum(0, out - 2.6) * (.66 + .2 * smooth(270, 300, X) + .5 * np.clip(rough, 0, 1))
    # The step of rock in the west and the road at its foot stay as they are.
    bank += 1.6 * np.maximum(0, 256 - X) + 1.1 * np.maximum(0, 307 - Y)
    # In the east somebody has cut peat, one step after the other.
    cut_ = smooth(326, 331, Y) * (1 - smooth(357, 362, Y)) * smooth(293, 297, X)
    step = np.floor(np.clip(out - .6, 0, 99) / 3.3 + .16 * lumps)
    peat = level + .35 + 2.05 * np.clip(step, 0, 5) + np.maximum(0, out - 17.5) * 1.3
    bank = np.where(cut_ > .5, peat, bank)
    high = np.where(near_ & (shore <= 0), np.minimum(high, bank), high)
    high = np.where(near_ & (shore <= 0) & (out < 5), np.maximum(high, level + .15 + .08 * out), high)
    high = np.where(near_ & (shore > 0), level + .1 - np.clip(shore * .6, 0, DEEP + .1), high)
    for x, y, r, up in plan.BOG_ISLES:
        d = np.hypot(X - x, Y - y) + .5 * lumps
        high = np.where(d < r + 5, np.maximum(high, level + up - .18 * np.maximum(0, d - r * .55) - .8 * np.maximum(0, d - r)), high)
    wet = near_ & (shore > -.6) & (high < level - .01)
    water = np.where(wet, level, water)

    # ---- ways: to the bog and out of it, up the step of rock -----------------------------------------------------------
    for band in plan.BOG_WAYS: way(band, 1.5, 1.1, 1.1, 12)
    way(plan.MOOR_STAIR, 1.55, 6., 6., 7)
    rx, ry, top = plan.MOOR_ROW
    rest(rx, ry, 2.3, top, 3, 6, 8)
    sun = sun_at(plan.MOOR_HOUR)
    # Even ground below the row, or the stones would sink in the grass.
    lane = [(rx + sun[0] * t, ry + sun[1] * t, top + .1) for t in (-4.5, 21)]
    way(lane, 2.6, .5, .5, 9, tread=False)
    px, py, ph = plan.MOOR_PINE
    rest(px, py, 3.2, ph, .7, 1., 10)

    # ---- the cellar: a mound with a door in the west ----------------------------------------------------------------------
    cx, cy, sill = plan.CELLAR
    dome = sill + 5.1 - .085 * ((X - cx - 5.5) ** 2 * .8 + (Y - cy) ** 2)
    high = np.where((X >= cx) & (np.hypot((X - cx - 5.5) * .9, Y - cy) < 9), np.maximum(high, dome), high)
    court = np.hypot(np.maximum(0, np.abs(Y - cy) - 2.2), np.maximum(0, np.maximum(X - cx, cx - 4.4 - X)))
    high = np.where((X <= cx) & (court < 6), mix(high, sill, 1 - smooth(.4, 6, court)), high)

    changed = np.clip(gaussian_filter((np.abs(high - old) > .1).astype(float), 1.) * 1.6, 0, 1) * (X != cx) * (X != cx + 1) * (cut_ < .5)
    high = mix(high, gaussian_filter(high, .8), changed)
    for d, h, r, _ in floors: high = np.where(d < r, h, high)
    for d, h, r, past in floors: high = np.where((d < r) & ~np.asarray(past), h, high)

    covered, roofs = high.copy(), []
    inside = (X >= cx) & (X <= cx + 3) & (np.abs(Y - cy) <= 1) | (X >= cx + 3) & (X <= cx + 9) & (np.abs(Y - cy) <= 3)
    high = np.where(inside & (X > cx), sill - .16, high)                                  # its own floor lies on top
    high = np.where(inside & (X <= cx), sill, high)
    x0, x1, y0, y1 = cx, cx + 14, cy - 8, cy + 8
    roofs.append(dict(name='Cellar', x=x0, z=y0, w=x1 - x0 + 1, h=y1 - y0 + 1, floor=sill, heights=[round(float(v), 3) for v in covered[y0:y1 + 1, x0:x1 + 1].ravel()]))

    # ---- colours --------------------------------------------------------------------------------------------------------------
    gy, gx = np.gradient(high)
    slope = np.hypot(gx, gy)
    moor = np.maximum(moor, near_ * smooth(-14, -3, shore))
    worn = smooth(.9, -.7, trod + .5 * rough)
    path = np.maximum(path * ~(wet & near_), worn * .85)
    path = np.maximum(path, .75 * near_ * cut_ * smooth(-19, -15, shore) * (shore < -.4))               # bare peat
    grass = grass * smooth(-.4, 1.6, trod) * (1 - near_ * smooth(-1.4, -.2, shore)) * (1 - .85 * near_ * cut_ * (shore > -19))
    for x, y, r, _ in plan.BOG_ISLES: grass = np.maximum(grass, .8 * (np.hypot(X - x, Y - y) < r - .6))
    hut = plan.BOG_ISLES[1]
    grass = np.where(inside | (court < .8) | (np.hypot(X - hut[0] + 1.2, Y - hut[1] + 1.4) < 3.5), 0, grass)
    path = np.where(court < 1.4, np.maximum(path, .8), path)

    # ---- plants -----------------------------------------------------------------------------------------------------------------
    qx, qy = plants[:, 1], plants[:, 2]
    i, j = qy.astype(int).clip(0, H - 1), qx.astype(int).clip(0, W - 1)
    big = np.isin(plants[:, 0], [kinds.index(k) for k in ('leaf', 'fir', 'snag', 'rock', 'bush')])
    away = lambda x, y: np.hypot(qx - x, qy - y)
    gone = near_[i, j] & (shore[i, j] > -1.2) | big & (trod[i, j] < 2.2) | ~big & (trod[i, j] < .3) | big & near_[i, j] & (cut_[i, j] > .3) & (shore[i, j] > -20)
    gone |= big & (away(cx + 4, cy) < 10) | ~big & inside[i, j] | big & (away(px, py) < 6)
    along = (qx - rx) * sun[0] + (qy - ry) * sun[1]
    gone |= big & (along > -8) & (along < 24) & (np.abs((qx - rx) * sun[1] - (qy - ry) * sun[0]) < 3.6)
    plants = plants[~gone]
    kind, more = {k: kinds.index(k) for k in kinds}, []

    def plant(what, count, box, free, scale, where):
        found = 0
        for _ in range(6000):
            if found == count: break
            x, y = rng.uniform(*box[0]), rng.uniform(*box[1])
            a, b = int(y), int(x)
            if not where(a, b) or trod[a, b] < free or inside[a, b] or court[a, b] < 2 or any(math.hypot(x - p[1], y - p[2]) < free * 1.2 for p in more): continue
            more.append((kind[what], x, y, rng.uniform(0, math.tau), rng.uniform(*scale)))
            found += 1

    ring = ((250, 306), (305, 385))
    plant('rushes', 95, ring, .5, (.8, 1.6), lambda a, b: -1.6 < shore[a, b] < .5 and high[a, b] > level - .16 and cut_[a, b] < .3)
    plant('snag', 7, ring, 3.4, (.6, 1.), lambda a, b: -7 < shore[a, b] < -1.5 and slope[a, b] < .8 and cut_[a, b] < .3)
    plant('bush', 16, ring, 2.2, (.6, 1.1), lambda a, b: -9 < shore[a, b] < -1.6 and slope[a, b] < .8 and cut_[a, b] < .3)
    plant('rock', 9, ring, 2.2, (.4, .9), lambda a, b: -9 < shore[a, b] < -1.5 and slope[a, b] < .9 and cut_[a, b] < .3)
    plant('gravel', 30, ((250, 300), (240, 320)), .1, (.4, 1.1), lambda a, b: trod[a, b] < 1.6 and np.isnan(water[a, b]))
    plant('rock', 8, ((255, 272), (242, 276)), 2., (.4, 1.), lambda a, b: slope[a, b] < 1.2)
    # One dead tree on every isle but the one with the hut.
    # It stands beside the road, not on it.
    for (x, y, *_), (u, v) in ((plan.BOG_ISLES[0], (-.4, -2.1)), (plan.BOG_ISLES[2], (1.7, -1.5))): more.append((kind['snag'], x + u, y + v, rng.uniform(0, math.tau), .55))
    plants = np.vstack([plants, np.array(more, np.float32)])
    shade = np.where(near_ & (shore > -2), 0, shade)

    places = dict(level=level, shore=[[round(float(v), 2) for v in p] for p in curve(plan.BOG_SHORE, True, 3)], isles=[list(p) for p in plan.BOG_ISLES], tufts=[list(p) for p in plan.BOG_TUFTS], weak=[list(p) for p in plan.BOG_WEAK],
                  pools=[list(p) for p in plan.BOG_POOLS], road=[list(p) for p in plan.BOG_ROAD], ways=[[list(p) for p in band] for band in plan.BOG_WAYS], cellar=[cx, sill, cy], stair=[list(p) for p in plan.MOOR_STAIR],
                  row=[rx, top, ry], sun=[*sun], hour=plan.MOOR_HOUR, pine=[px, ph, py])
    print(f'Grey Moor: bog of {int(wet.sum())} square metres, mound up to {covered[y0:y1, x0:x1].max():.1f} m; {int(gone.sum())} plants gone, {len(more)} new; the sun stands {math.degrees(math.atan(sun[2])):.1f} degrees high in the row')
    for name, points in (('bank', plan.BOG_WAYS[0]), ('out', plan.BOG_WAYS[1]), ('stair', plan.MOOR_STAIR), ('row', lane)):
        q = line_of(points, 1.)
        h = high[q[:, 1].round().astype(int), q[:, 0].round().astype(int)]
        print(f'  {name}: {h[0]:.1f} to {h[-1]:.1f} m, steepest {np.abs(np.diff(h)).max():.2f}, off its height by {np.abs(h - q[:, 2]).max():.2f}')
    return high, water, plants, path, grass, shade, moor, roofs, places


def sun_at(hour, rise=5., set_=21.):
    """Where the sun stands, as DayNight.cs has it: a direction on the map, and how much it climbs per metre."""
    t = (hour - rise) / (set_ - rise)
    around, up = math.radians(-110 + 220 * t), math.radians(46.7 * math.sin(t * math.pi))
    return round(-math.sin(around), 5), round(math.cos(around), 5), round(math.tan(up), 5)
