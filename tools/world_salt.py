"""
The Salt Coast, squares J7 to K9. tools/gen_world.py calls brine() last of all, so this part can change without moving a
tree outside of it: a spit of sand that cuts a lagoon off from the sea, the channel through it, the bottom of the lagoon
with its five furrows, dunes along the beaches, the crust of salt around the pans, and two rocks far out.
"""
import math

import numpy as np
from scipy.ndimage import distance_transform_edt, gaussian_filter

import world_plan as plan
from world_peaks import line_of, mix, nearest
from world_plan import H, W, X, Y, curve, fbm, raster, sdf, smooth

BOTTOM = -2.32


def brine(high, water, plants, path, grass, sand, shade, snow, coast, region, kinds):
    """Returns the new maps and plants, and the places the game has to know."""
    old, rng = high.copy(), np.random.default_rng(173)
    rough, lumps, drifts = fbm(7, 2, 121), fbm(17, 3, 141), fbm(13, 3, 151)

    # ---- the lagoon: a flat bottom, and the spit around it -----------------------------------------------------------------
    inner = sdf(raster(curve(plan.LAGOON, True)))
    high = np.where(inner > 0, np.maximum(high, BOTTOM + .10 * lumps + .05 * rough), high)
    d, lay, _ = nearest(plan.SPIT, 60)
    half = 4.4 + 1.3 * lumps
    off = np.maximum(0, d - half)
    body = lay + .55 * np.clip(drifts, -.4, 1) * (d < half + 3) - off * np.where(inner > 0, .5, .38)
    high = np.where(d < 45, np.maximum(high, body), high)
    bx, by, top = plan.BOW
    r = np.hypot(X - bx, Y - by)
    high = np.where(r < 9, mix(high, np.maximum(high, top), 1 - smooth(6, 9, r)), high)

    # The furrows: five of them, from all sides to the bones, as if something had closed around them.
    grip = np.zeros((H, W))
    for line in plan.FURROWS:
        q = curve(line, step=1)
        f, _, _ = nearest(np.c_[q, np.zeros(len(q))], 6)
        grip = np.maximum(grip, 1 - smooth(1.1, 2.7, f + .25 * rough))
    high = np.where(inner > 4, high - .66 * grip, high)

    # The channel through the spit. The wall over it is built in the game.
    gx, gy, turn = plan.SEA_GATE
    a = math.radians(turn)
    along, across = (X - gx) * math.cos(a) + (Y - gy) * math.sin(a), (X - gx) * math.sin(a) - (Y - gy) * math.cos(a)
    bed = BOTTOM - .1 + np.maximum(0, np.abs(along) - 1.9) * 1.6
    high = np.where((np.abs(across) < 21) & (np.abs(along) < 6), np.minimum(high, bed), high)
    # Its banks beside the wall are level, so that one can walk onto it.
    shoulder = (np.abs(across) < 2.2) & (np.abs(along) > 5.6) & (np.abs(along) < 9.5)
    high = np.where(shoulder, 2.55, high)

    # ---- dunes -----------------------------------------------------------------------------------------------------------------
    here = smooth(972, 992, X) * smooth(642, 656, Y) * (1 - smooth(872, 886, Y))
    dry = distance_transform_edt(high > plan.LAGOON_FULL)
    spots = [(plan.CAMPS[-1][1], 16, 27), ((1045, 711), 15, 26), ((975, 843), 27, 38), ((1040, 846), 7, 15), (plan.TIDE_POST, 6, 12), ((bx, by), 7, 11), ((gx, gy), 9, 14)]
    free = np.ones((H, W))
    for p, a0, a1 in spots: free = np.minimum(free, smooth(a0, a1, np.hypot(X - p[0], Y - p[1])))
    way, _, _ = nearest([(*p, 0) for p in plan.BEACH_WAY], 20)
    free = np.minimum(free, smooth(3, 9, way))
    belt = here * smooth(5, 12, dry) * (1 - smooth(24, 38, dry))
    high = high + 2.1 * np.clip(drifts + .25, 0, 1) * belt * free * (d > half + 2)

    changed = np.clip(gaussian_filter((np.abs(high - old) > .1).astype(float), 1.) * 1.6, 0, 1) * ~((np.abs(across) < 24) & (np.abs(along) < 9.5))
    high = mix(high, gaussian_filter(high, .8), changed)

    # ---- two rocks far out -------------------------------------------------------------------------------------------------------
    for (x, y), flat, level in ((plan.EAST_STACK, 5.6, 9.), (plan.PILOTS_ROCK, 4.2, 7.4)):
        r = np.hypot(X - x, Y - y)
        high = np.where(r < 8, mix(high, level, 1 - smooth(flat, flat + 2, r)), high)

    # ---- water: the lagoon stands on its own until its gate is broken -----------------------------------------------------------
    lagoon = (inner > -2) & (high < plan.LAGOON_FULL) & (along * 0 + across < 0) | (inner > -2) & (high < plan.LAGOON_FULL) & (np.hypot(X - gx, Y - gy) > 14)
    # Only what hangs together with its middle.
    from scipy.ndimage import label
    parts, _ = label(lagoon)
    lagoon = parts == parts[plan.BONES[1] - 6, plan.BONES[0]]
    water = np.where(lagoon, plan.LAGOON_FULL, water)
    fresh = (high > 0) & ~lagoon & (np.abs(water) < .005) & (d < 45)                                 # new land in the sea
    water = np.where(fresh, np.nan, water)

    # ---- maps ---------------------------------------------------------------------------------------------------------------------
    near = (X > 985) & (X < 1130) & (Y > 690) & (Y < 840)
    land = high > 0
    coast = np.where(near & ~land & ~lagoon, np.maximum(coast, -distance_transform_edt(~land)), coast)
    coast = np.where(near & land & (coast <= 0), 2., coast)
    region = np.where(near & (region == 0) & (d < 26), 7, region)
    region = np.where(lagoon, 7, region)
    gy_, gx_ = np.gradient(high)
    slope = np.hypot(gx_, gy_)
    dry = distance_transform_edt(high > .1)
    # White sand up to the dunes, and between them stiff grass. The crust of salt uses the map of the snow.
    beach = here * (1 - smooth(19, 36, dry + 5 * lumps)) * (high > -14)
    spit = (d < 26) & (high > -3)
    beach = np.maximum(beach, spit * 1.)
    sand = np.maximum(sand, beach * (1 - smooth(.55, .9, slope)) * mix(1., .47, smooth(6, 15, dry + 3 * rough)))
    wx, wy = next(p for _, p, n in plan.LANDMARKS if n == 'Salt works')
    pans = 1 - smooth(10, 19, np.hypot(X - wx, Y - wy) + 2.6 * rough)
    road, _, _ = nearest([(*p, 0) for p in plan.SALT_ROAD], 14)
    leap, _, _ = nearest([(*p, 0) for p in plan.LEAP_WAY], 14)
    crust = np.maximum(.72 * pans, .42 * (1 - smooth(1, 3.4, road + .7 * rough)))
    crust = np.maximum(crust, np.where(inner > 0, .5 * smooth(-.1, .5, drifts) + .2 * smooth(-2.2, -.6, high), 0) * (d > half))
    crust = np.maximum(crust, .5 * here * (1 - smooth(3, 7, dry)) * smooth(.05, .6, drifts))
    for p in (plan.EAST_STACK, plan.PILOTS_ROCK): crust = np.maximum(crust, .62 * (np.hypot(X - p[0], Y - p[1]) < 11) * smooth(4, 6, high))
    snow = np.maximum(snow, np.clip(crust, 0, .8))
    path = np.maximum(path, .8 * (1 - smooth(.6, 2.2, np.minimum(np.minimum(road, way), leap) + .5 * rough)))
    grass = grass * (1 - .55 * beach) * (1 - smooth(.62, .85, beach * (1 - smooth(7, 13, dry)))) * (1 - .9 * pans) * smooth(.8, 2.4, np.minimum(np.minimum(road, way), leap))
    grass = np.where(spit & (high > 1.4) & (d < half + 2), .34, grass)
    grass = np.where(lagoon | (high < .5) & near, 0, grass)
    for p in (plan.EAST_STACK, plan.PILOTS_ROCK): grass = np.where(np.hypot(X - p[0], Y - p[1]) < 12, 0, grass)
    shade = shade * (1 - beach)

    # ---- plants: white wood where the forest was ---------------------------------------------------------------------------------------
    px, py = plants[:, 1], plants[:, 2]
    i, j = py.astype(int).clip(0, H - 1), px.astype(int).clip(0, W - 1)
    kind = {k: n for n, k in enumerate(kinds)}
    big = np.isin(plants[:, 0], [kind[k] for k in ('leaf', 'fir', 'snag')])
    bush, low = plants[:, 0] == kind['bush'], np.isin(plants[:, 0], [kind[k] for k in ('fern', 'flowers', 'rushes')])
    dice = rng.random(len(plants))
    bare = beach[i, j]
    turned = big & (bare > .2) & (dice < .38) & (high[i, j] > 1)
    gone = big & (bare > .12) & ~turned & (dice < .5 + bare) | bush & (bare > .2) & (dice < .75) | low & (bare > .35) | (pans[i, j] > .2) & (big | bush | low)
    ways = np.minimum(np.minimum(road, way), leap)[i, j]
    gone |= (big | bush | (plants[:, 0] == kind['rock'])) & (ways < 2.4)
    gone |= lagoon[i, j] | (d[i, j] < 30) & (high[i, j] < 4) & (np.abs(high[i, j] - old[i, j]) > .8) | (np.hypot(px - bx, py - by) < 9) | (np.hypot(px - plan.LEAP[0], py - plan.LEAP[1]) < 15) & (big | bush)
    for p in (plan.EAST_STACK, plan.PILOTS_ROCK): gone |= (np.hypot(px - p[0], py - p[1]) < 14)
    for p in (plan.TIDE_POST, (gx, gy)): gone |= (big | bush | (plants[:, 0] == kind['rock'])) & (np.hypot(px - p[0], py - p[1]) < 9)
    plants = plants.copy()
    plants[turned, 0] = kind['snag']
    plants[turned, 4] = np.clip(plants[turned, 4], .55, .95)
    plants = plants[~gone]
    more = []

    def plant(what, count, box, free_, scale, where):
        found = 0
        for _ in range(9000):
            if found == count: break
            x, y = rng.uniform(*box[0]), rng.uniform(*box[1])
            a, b = int(y), int(x)
            if not where(a, b) or any(math.hypot(x - s[0][0], y - s[0][1]) < s[1] * .8 for s in spots) or any(math.hypot(x - p[1], y - p[2]) < free_ for p in more): continue
            more.append((kind[what], x, y, rng.uniform(0, math.tau), rng.uniform(*scale)))
            found += 1

    shoreline = ((985, 1110), (645, 880))
    plant('driftwood', 70, shoreline, 2.5, (.6, 1.5), lambda a, b: beach[a, b] > .5 and 2 < dry[a, b] < 16 and .3 < high[a, b] < 4 and slope[a, b] < .5)
    plant('rushes', 70, shoreline, 1.6, (.6, 1.1), lambda a, b: beach[a, b] > .15 and dry[a, b] > 7 and high[a, b] > 1.3 and slope[a, b] < .8)
    plant('gravel', 120, shoreline, .8, (.35, 1.1), lambda a, b: beach[a, b] > .5 and high[a, b] > .2)
    plant('rock', 16, shoreline, 4, (.35, 1.1), lambda a, b: beach[a, b] > .4 and dry[a, b] < 14 and high[a, b] > -.2 and d[a, b] > 4)
    plant('snag', 9, ((1060, 1104), (700, 820)), 8, (.5, .8), lambda a, b: d[a, b] < 4 and high[a, b] > 2)
    plants = np.vstack([plants, np.array(more, np.float32)])

    places = dict(full=plan.LAGOON_FULL, ebb=plan.EBB, gate=list(plan.SEA_GATE), bones=list(plan.BONES), furrows=[[list(p) for p in line] for line in plan.FURROWS], spit=[list(p) for p in plan.SPIT], post=list(plan.TIDE_POST), bow=list(plan.BOW),
                  road=[list(p) for p in plan.SALT_ROAD], beach=[list(p) for p in plan.BEACH_WAY], leap=list(plan.LEAP), stack=list(plan.EAST_STACK), pilot=list(plan.PILOTS_ROCK), leap_way=[list(p) for p in plan.LEAP_WAY])
    print(f'Salt Coast: lagoon of {int(lagoon.sum())} square metres, bottom {high[lagoon].min():.2f} m, {100 * (high[lagoon] < plan.EBB).mean():.0f}% stays wet; {int(gone.sum())} plants gone, {int(turned.sum())} trees bleached, {len(more)} new')
    q = line_of(plan.SPIT, 1.)
    h = high[q[:, 1].round().astype(int), q[:, 0].round().astype(int)]
    print(f'  spit: {h.min():.1f} to {h.max():.1f} m')
    return high, water, plants, path, grass, sand, shade, snow, coast, region, places
