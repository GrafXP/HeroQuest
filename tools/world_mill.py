"""
Mill Water, squares H5 to J7, and the gorge south of it. tools/gen_world.py calls flood() after everything
else on the island stands, so this part can change without moving a single tree outside of it.

A dam at the southern end holds the lake five metres above the river that was there before. Under the water
lie the old river bed, a road with a few houses, and the front door of the mill. When the gate in the dam
opens, the lake sinks from LAKE_FULL to LAKE_LOW and all of that stands dry. The gorge below the dam is as
deep as the old river needs it.
"""
import math

import numpy as np
from scipy.ndimage import distance_transform_edt, gaussian_filter

import world_plan as plan
from world_plan import H, W, X, Y, curve, fbm, smooth

FULL, LOW = plan.LAKE_FULL, plan.LAKE_LOW
FLOOR, ROAD = 7.72, 7.8          # the old floor of the valley, and the top of its road
BELOW = 6.6                      # the river at the foot of the dam
SMALL = ('fern', 'flowers', 'rushes', 'gravel', 'driftwood')


def mix(a, b, k): return a * (1 - k) + b * k


def along(points, step=.5):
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


def box(x0, x1, y0, y1):
    """Metres outside of a rectangle."""
    return np.hypot(np.maximum(0, np.maximum(x0 - X, X - x1)), np.maximum(0, np.maximum(y0 - Y, Y - y1)))


def flood(high, water, rivers, plants, path, grass, sand, shade, moor, dead, kinds):
    """Returns the new maps and plants, the rivers, and the places the game has to know."""
    old, lake, rng = high.copy(), plan.lake, np.random.default_rng(71)
    north, south = np.array(rivers[0]), np.array(rivers[1])
    inside = (lake > 0) & (Y > 500)

    # ---- the river below the dam ----------------------------------------------------------------------
    dx, dy = plan.DAM
    flow = south[4, [0, 2]] - south[1, [0, 2]]
    flow = flow / np.hypot(*flow)
    down = (X - dx) * flow[0] + (Y - dy) * flow[1]                          # metres downstream of the dam
    s = np.r_[0, np.cumsum(np.hypot(np.diff(south[:, 0]), np.diff(south[:, 2])))]
    level = np.minimum(south[:, 1], np.maximum(BELOW - .0078 * s, 0))
    fine = np.c_[np.interp(np.arange(0, s[-1], .5), s, south[:, 0]), np.interp(np.arange(0, s[-1], .5), s, south[:, 2])]
    off, k = nearest(fine)
    at = lambda v: np.interp(np.arange(0, s[-1], .5), s, v)[k]
    half, drop = at(south[:, 3] - 1.3), gaussian_filter(at(south[:, 1] - level), 1.)
    # The walls keep their upper edge and become steeper below it.
    sunk = np.clip(1 - (off - half - 1.5) / 7.2, 0, 1)
    gorge = (down > -3) & (plan.coast > -30) & (off < 40)
    high = np.where(gorge, high - drop * sunk * smooth(-3, 1, down), high)
    running = gorge & ~np.isnan(water) & (water > .02) & (off < half + 3) & (down > 0)
    water = np.where(running, gaussian_filter(at(level), 1.), water)

    # ---- the bed of the lake ----------------------------------------------------------------------------
    rock = np.hypot(X - 890, Y - 594) - 21                                  # the mill stands on its own rock
    shore = np.where(lake < rock, lake, 1e3)                                # metres from the outer shore
    west = np.clip(.5 - .75 * ((X - 890) * .8 + (Y - 594) * .25) / np.maximum(6., np.hypot(X - 890, Y - 594)), 0, 1)
    bed = np.maximum(FULL - .24 * np.clip(lake, 0, 60), FULL - np.clip(rock, 0, 60) * mix(.27, .95, west) - .2)
    floor = FLOOR + .5 * fbm(24, 3, 90) + .13 * fbm(7, 2, 91)
    mere = np.hypot((X - 946) / 27, (Y - 602) / 40) + .22 * fbm(30, 2, 92)
    floor = mix(floor, 4.7, 1 - smooth(.55, 1.05, mere))                     # here water remains
    e = 1.1                                                                 # a round foot instead of a kink
    raised = np.maximum(0, high - (FULL - np.minimum(6.5, .24 * lake)) - .12)           # the level ground of the ferry house
    high = np.where(inside, .5 * (bed + floor + np.sqrt((bed - floor) ** 2 + e * e)) - .12 + raised, high)
    # The old bed of the river, from its mouth to the dam. It widens in front of the gate.
    channel = along(plan.CHANNEL)
    c = np.arange(len(channel)) * .5
    depth = np.interp(c, [0, 8, 24, 40, c[-1]], [11.55, 9.6, 6.3, 5.1, 5.])
    wide = np.interp(c, [0, 12, 40, c[-1] - 26, c[-1] - 8, c[-1]], [2.6, 2.2, 3.2, 3.4, 6.4, 6.4])
    away, q = nearest(channel)
    away = np.maximum(0, away - wide[q] + .8 * fbm(9, 2, 93))
    cut = gaussian_filter(depth[q], 1.) + away * np.interp(c, [0, 30, 50, c[-1]], [1., .8, .6, .75])[q]
    wet = (inside | ((lake > -14) & (Y > 640) & (np.abs((X - dx) * flow[1] - (Y - dy) * flow[0]) < 14))) & (down < 1.5)
    high = np.where(wet & (away < 16), np.minimum(high, cut), high)

    # ---- the road, the houses, the mill ------------------------------------------------------------------
    for _, (x, y), r in plan.HAMLET:
        d = np.hypot(X - x, Y - y)
        high = mix(high, ROAD, 1 - smooth(r, r * 1.7, d))
    road = along(plan.CAUSEWAY)
    top = np.where(road[:, 0] > 762, ROAD, np.maximum(ROAD, gaussian_filter(high, 2.)[road[:, 1].astype(int), road[:, 0].astype(int)]))
    off_r, k_r = nearest(road)
    crown = gaussian_filter(top[k_r], .8)
    bank = np.maximum(0, off_r - 2.3)
    keep = smooth(1.2, 4.2, away)                                           # a bridge leads over the old river
    lifted = np.clip(high, crown - bank * .8, crown + bank * .9)
    high = np.where((off_r < 12) & (Y > 560), mix(high, lifted, keep), high)
    mx, my = plan.MILL
    d = box(mx - 14.5, mx + 7, my - 6.5, my + 6.1)
    high = np.where(d < 9, np.clip(high, ROAD - np.where(Y > my + 6, 7., 1.1) * d, ROAD + np.maximum(0, d - .2) * 6.5), high)
    # Behind the upper floor the garden of the mill begins.
    yard = box(mx + 9.2, mx + 19, my - 6, my + 6)
    high = np.where((yard < 5) & (X > mx + 7.5), mix(high, 13.2, 1 - smooth(.3, 5, yard)), high)
    wheel = box(mx - 14, mx + 8, my + 7, my + 13.5)
    high = np.where(wheel < 4, np.minimum(high, 5.1 + wheel * 2.4), high)

    # ---- the two secrets --------------------------------------------------------------------------------
    sx, sy = plan.STACK
    r = np.hypot(X - sx, Y - sy)
    edge = plan.STACK_R + .5 * fbm(7, 2, 94)
    high = np.where(r < 9, np.maximum(high, plan.STACK_TOP - np.maximum(0, r - edge) * 11), high)
    d = box(853.5, 858.5, sy - 2.5, sy + 2.5)                               # where its bridge begins
    h = float(old[sy - 2:sy + 3, 853:858].mean())
    high = np.where(d < 5, mix(high, h, 1 - smooth(.5, 5, d)), high)
    vault = (762, 344)
    d = np.hypot(X - vault[0], Y - vault[1])
    level_v = float(high[d < 5].mean())
    high = mix(high, level_v, 1 - smooth(6.5, 13, d))

    # ---- water -----------------------------------------------------------------------------------------
    beyond = (down >= 1.) & (np.abs((X - dx) * flow[1] - (Y - dy) * flow[0]) < 26)          # behind the dam
    flooded = ((lake > -3) | wet | (box(mx - 14.5, mx + 7, my - 6.5, my + 6.5) < .5)) & (Y > 500) & ~beyond
    water = np.where(flooded, FULL, water)
    water = np.where((down >= 1.) & (down < 6) & (off < half + 6), BELOW, water)
    # The river above the lake keeps a level of its own, a finger higher: it stays when the lake sinks.
    water = np.where(~flooded & (np.abs(water - FULL) < .01), FULL + .03, water)

    # ---- colours ----------------------------------------------------------------------------------------
    mud = np.where(wet | inside, 1 - smooth(10.4, 11.8, high), 0.)
    moor = np.maximum(moor, .92 * mud)                                       # dark and brown, with patches that crack
    dead = np.maximum(dead, mud * (.40 + .34 * fbm(17, 3, 95)))
    sand = np.where(mud > 0, sand * (1 - .8 * mud), sand)
    shade = np.maximum(shade, (.5 * mud).astype(np.float32))
    touched = np.abs(high - old) > .12
    lane = (1 - smooth(1.7, 2.7, off_r + .7 * fbm(6, 2, 53))) * keep * (Y > 560)
    court = 1 - smooth(.5, 3, box(mx - 14, mx - 7, my - 5, my + 5))
    path = np.maximum(path, np.maximum(.75 * lane, .7 * court))
    grass = np.where((mud > .05) | (lane > .2) | (court > .1) | running, 0, grass)
    gy, gx = np.gradient(high)
    slope = np.hypot(gx, gy)
    grass = np.where(touched, grass * (1 - smooth(.62, .95, slope)), grass)
    grass = np.where(box(mx - 8, mx + 8.6, my - 7, my + 7) < 1.2, 0, grass)
    for x, y, r_ in ((*vault, 4.6), (sx, sy, 2.4), (856, sy, 3.2)): grass = np.where(np.hypot(X - x, Y - y) < r_, 0, grass)

    # ---- plants: whoever stood on ground that has moved goes somewhere else ----------------------------------
    j, i = np.clip(plants[:, 2].astype(int), 0, H - 1), np.clip(plants[:, 1].astype(int), 0, W - 1)
    tiny = np.isin(plants[:, 0], [kinds.index(k_) for k_ in SMALL])
    below = np.nan_to_num(water, nan=-99) > high + .15
    gone = touched[j, i] & np.where(tiny, (slope[j, i] > .85) | below[j, i], True)
    for (x, y), r_ in (((mx, my), 14), ((mx + 14, my), 9), (vault, 8.5), ((855, sy - 1), 11.5), ((880, 575), 7), ((dx, dy), 15), ((784, 326), 5), ((799, 314), 7), (plan.SWITCH, 6)):
        gone |= (np.hypot(plants[:, 1] - x, plants[:, 2] - y) < r_) & (~tiny | (r_ > 12))
    # The game gives the plants of a kind their shapes in turn, so nobody may leave the list. See world_sink.py. The
    # camps are weeded later: whoever moved in or out there would change that count.
    camps = [(p, r_ * 1.8 + 2) for _, p, r_, _ in plan.STRONGHOLDS + plan.LAIRS]
    for (x, y), r_ in camps: gone &= np.hypot(plants[:, 1] - x, plants[:, 2] - y) > r_
    region = (plants[:, 1] > 740) & (plants[:, 1] < 1010) & (plants[:, 2] > 470) & (plants[:, 2] < 880)
    plants, moved = plants.copy(), 0
    clear = lambda x, y: not touched[int(y), int(x)] and slope[int(y), int(x)] < .6 and path[int(y), int(x)] < .05 and np.isnan(water[int(y), int(x)]) and all(math.dist((x, y), p) > r_ for p, r_ in camps)
    for q_ in np.flatnonzero(gone):
        friends = np.flatnonzero(region & ~gone & (plants[:, 0] == plants[q_, 0]))
        for _ in range(60):
            a = rng.uniform(0, math.tau)
            x, y = plants[rng.choice(friends), 1:3] + np.array((math.cos(a), math.sin(a))) * rng.uniform(1.6, 6)
            if clear(x, y): break
        plants[q_, 1:3] = x, y
        moved += 1
    # New ones: weed and gravel on the bed of the lake, rushes along the river in the gorge.
    more = []

    def sow(count, kind, where, scale, steepest):
        spots = np.argwhere(where & (slope < steepest))
        for q_ in rng.choice(len(spots), min(count, len(spots)), replace=False):
            y, x = spots[q_] + rng.uniform(0, 1, 2)
            more.append((kinds.index(kind), x, y, rng.uniform(0, math.tau), rng.uniform(*scale)))

    open_bed = inside & (mud > .8) & (off_r > 3.4) & (box(mx - 15, mx + 9, my - 8, my + 14) > 1)
    sow(620, 'gravel', open_bed, (.4, 1.3), .9)
    sow(420, 'rushes', open_bed & (high > LOW - .3) & (high < LOW + .5), (.6, 1.25), .8)
    sow(130, 'driftwood', open_bed & (high > LOW), (.6, 1.3), .5)
    sow(70, 'rock', open_bed & (off_r > 6) & np.logical_and.reduce([np.hypot(X - x, Y - y) > r_ * 1.5 for _, (x, y), r_ in plan.HAMLET]), (.4, 1.5), .9)
    sow(150, 'rushes', gorge & (np.abs(off - half - 1.2) < 1.) & (np.abs(high - at(level)) < .6), (.7, 1.4), 1.1)
    plants = np.vstack([plants, np.array(more, np.float32)])

    # ---- rivers ------------------------------------------------------------------------------------------
    mouth = int(np.argmax(plan.lake[north[:, 2].astype(int), north[:, 0].astype(int)] > -.5)) or len(north)
    north[:, 1] = np.where(np.abs(north[:, 1] - FULL) < .01, FULL + .03, north[:, 1])
    first = int(np.argmax((south[:, 0] - dx) * flow[0] + (south[:, 2] - dy) * flow[1] > 1.8))
    lines = [north[:mouth + 1].tolist(), [[round(float(v), 3) for v in (p[0], y, p[2], p[3])] for p, y in zip(south[first:], level[first:])], rivers[2]]
    # Once the lake has sunk, the northern river runs down over its bed.
    inflow, y = [], FULL + .03
    for q_ in range(0, len(channel), 3):
        x, z = channel[q_]
        y = min(y, float(high[int(round(z)), int(round(x))]) + .3)
        inflow.append([round(float(v), 3) for v in (x, max(y, LOW), z, wide[q_] + 1.)])
        if y <= LOW: break
    places = dict(low=LOW, dam=[dx, dy, round(math.degrees(math.atan2(flow[0], flow[1])), 3), BELOW], inflow=inflow, ferry=[list(p) for p in plan.FERRY], mill=[mx, ROAD, my], switch=list(plan.SWITCH),
                  road=[[round(float(v), 2) for v in (p[0], t, p[1])] for p, t in zip(road[::3], top[::3])], hamlet=[[n, *p] for n, p, _ in plan.HAMLET], stack=[sx, plan.STACK_TOP, sy], vault=[vault[0], round(level_v, 3), vault[1]])
    dry = inside & (high > LOW)
    print(f'Mill Water: {int(touched.sum())} square metres shaped, {moved} plants moved; {dry.sum() / inside.sum():.0%} of the lake falls dry, up to {FULL - high[inside].min():.1f} m deep; river below the dam {BELOW} m')
    return high, water, lines, plants, path, grass, sand, shade, moor, dead, places
