"""
Rootwood, squares I1 to K4. tools/gen_world.py calls root() late, so this part can change without moving a tree
outside of it: the mound over the Overgrown Crypt with the round room below, its court, and clearings for the
great trees that carry the canopy way.
"""
import math

import numpy as np
from scipy.ndimage import gaussian_filter

import world_plan as plan
from world_plan import H, W, X, Y, fbm, smooth

FLOOR, DEEP = plan.CRYPT_FLOOR, plan.CRYPT_DEEP
ROOM, DOOR = 6.0, 12             # radius of the round room in the ground, and metres from its middle to the door in the south


def mix(a, b, k): return a * (1 - k) + b * k


def root(high, water, plants, path, grass, shade, kinds):
    """Returns the new maps and plants, the ground over the crypt, and the places the game has to know."""
    old, rng = high.copy(), np.random.default_rng(83)
    cx, cy = plan.CRYPT
    d = np.hypot(X - cx, Y - cy)

    # ---- the mound, cut off straight in front, and the court ---------------------------------------------
    front = cy + DOOR
    mound = FLOOR + 8.6 * np.clip(1 - (d / 18.5) ** 2, 0, 1) ** 1.1 + .5 * fbm(8, 2, 101) * smooth(18, 9, d)
    # Between the last row of the mound and the first of the court stands the wall, a metre thick.
    high = np.where((d < 18.5) & (Y < front), np.maximum(high, mound), high)
    court = np.hypot(np.maximum(0, np.abs(X - cx) - 8.5), np.maximum(0, np.maximum(front - Y, Y - (front + 11))))
    high = np.where((Y >= front) & (court < 7), mix(high, FLOOR, 1 - smooth(.5, 7, court)), high)
    covered = high.copy()
    room = d <= ROOM
    way = (np.abs(X - cx) <= 2) & (Y >= cy + 6) & (Y <= front)
    high = np.where(room, DEEP, np.where(way, FLOOR, high))
    x0, x1, y0, y1 = cx - 9, cx + 9, cy - 9, front
    roof = dict(name='Crypt', x=x0, z=y0, w=x1 - x0 + 1, h=y1 - y0 + 1, floor=FLOOR, heights=[round(float(v), 3) for v in covered[y0:y1 + 1, x0:x1 + 1].ravel()])

    # ---- where the great trees stand, and level ground for the thrower --------------------------------------
    feet = []
    for x, y, _ in plan.CANOPY[1:]:
        x, y = int(round(x)), int(round(y))
        feet.append(round(float(high[y - 1:y + 2, x - 1:x + 2].min()), 3))
    kx, ky = plan.KNOTS[0]
    r = np.hypot(X - kx, Y - ky)
    level = float(high[r < 2].mean())
    high = mix(high, level, 1 - smooth(1.6, 4, r))

    # ---- colours ----------------------------------------------------------------------------------------------
    near = smooth(15, 5, np.hypot(X - cx, Y - (front + 5)))
    path = np.where(room, .9, path)
    path = np.maximum(path, .62 * near * (Y > front) * smooth(-.4, .5, fbm(5, 2, 102) + near - .3))
    grass = np.where(room | way | ((court < .5) & (Y > front)), 0, grass)
    grass = np.where((d < 19) & (Y <= front + 1), grass * smooth(4.5, 8, d), grass)
    shade = np.maximum(shade, (.55 * smooth(22, 8, d)).astype(np.float32))

    # ---- plants --------------------------------------------------------------------------------------------------
    big = np.isin(plants[:, 0], [kinds.index(k) for k in ('leaf', 'fir', 'snag', 'rock', 'bush')])
    px, py = plants[:, 1], plants[:, 2]
    away = lambda p: np.hypot(px - p[0], py - p[1])

    def beside(a, b):
        """Metres from a line between two places."""
        dx, dy = b[0] - a[0], b[1] - a[1]
        t = np.clip(((px - a[0]) * dx + (py - a[1]) * dy) / (dx * dx + dy * dy), 0, 1)
        return np.hypot(px - a[0] - dx * t, py - a[1] - dy * t)

    gone = big & ((away((cx, cy)) < 20) | (away((cx, front + 6)) < 13))
    gone |= ~big & ((away((cx, cy)) < 6.5) | ((np.abs(px - cx) < 3.4) & (py > cy) & (py < front + 2)))
    for x, y, _ in plan.CANOPY[1:]: gone |= big & (away((x, y)) < 5.5)
    # The first bridge after the camp hangs low: no crown may reach into it.
    for a, b, wide in ((plan.CANOPY[3], plan.CANOPY[4], 5.), (plan.CANOPY[2], plan.CANOPY[3], 3.4)): gone |= np.isin(plants[:, 0], (0, 1)) & (beside(a, b) < wide)
    gone |= big & (beside(plan.KNOTS[0], plan.KNOTS[4]) < 3.6)
    gone |= big & (away(plan.KNOTS[0]) < 5)
    gone |= big & (beside(*plan.LOG) < 4.2)
    gone |= big & (away((900, 334)) < 4)
    camps = [(p, r_ * 1.8 + 2) for _, p, r_, _ in plan.STRONGHOLDS + plan.LAIRS]
    for (x, y), r_ in camps: gone &= np.hypot(px - x, py - y) > r_
    gy, gx = np.gradient(high)
    slope = np.hypot(gx, gy)
    region = (px > 840) & (px < 1090) & (py > 190) & (py < 400)
    keep_off = [(plan.CRYPT, 21), ((cx, front + 6), 14), *((p[:2], 6) for p in plan.CANOPY), *((p, 5) for p in plan.KNOTS), (plan.LOG[0], 6), (plan.LOG[1], 6), ((1020, 291), 9)]
    plants = plants.copy()
    for q in np.flatnonzero(gone):
        friends = np.flatnonzero(region & ~gone & (plants[:, 0] == plants[q, 0]))
        for _ in range(80):
            a = rng.uniform(0, math.tau)
            x, y = plants[rng.choice(friends), 1:3] + np.array((math.cos(a), math.sin(a))) * rng.uniform(2., 6)
            i, j = int(y), int(x)
            if slope[i, j] < .7 and path[i, j] < .05 and np.isnan(water[i, j]) and all(math.dist((x, y), p) > r_ for p, r_ in camps + keep_off): break
        plants[q, 1:3] = x, y
    places = dict(crypt=[cx, FLOOR, cy], deep=DEEP, door=front, canopy=[list(p) for p in plan.CANOPY], feet=feet, knots=[list(p) for p in plan.KNOTS], log=[list(p) for p in plan.LOG])
    print(f'Rootwood: mound up to {covered[cy - 4:cy + 5, cx - 4:cx + 5].max():.1f} m, {int(gone.sum())} plants moved, great trees stand at {feet}')
    return high, plants, path, grass, shade, roof, places
