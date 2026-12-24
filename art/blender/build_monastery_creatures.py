"""
HeroQuest - the warden of the Cliff Monastery for Blender 5.2 (uses rigkit.py and beastkit.py).

  Bearer   the first warden, stooped under a yoke of 9 m. The game shows it a quarter larger and hangs the bowls, the
           three clasps and the roof onto it. The yoke is a mesh of its own, so that it can break.

Outputs
  assets/characters/bearer/bearer.glb   meshes + skin + clips (Y-up, faces +Z in Godot)
  art/previews/bearer/*.png             contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_monastery_creatures.py -- --previews

The clip lengths and contact frames are constants in scripts/Monastery/Bearer.cs.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402


def lathe(m, rows, mat, w, segs=24, center=(0, 0, 0), cap0=True, cap1=True):
    c = Vector(center)
    m.tube([(c + Vector((0, 0, z)), r, r, w) for z, r in rows], mat, segs, ref=(1, 0, 0), cap0=cap0, cap1=cap1)


HALF, YOKE = 4.55, Vector((0, .1, 2.98))       # half the length of the yoke and its middle


def build_bearer():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Robe': (.10, .42, .42), 'RobeDark': (.06, .24, .27), 'Under': (.78, .68, .50), 'Trim': (.93, .82, .58), 'Gold': (.98, .72, .28), 'Copper': (.76, .43, .23), 'Wood': (.50, .32, .19),
                              'WoodDark': (.32, .20, .13), 'Rope': (.80, .68, .46), 'Mask': (.95, .90, .76), 'Ink': (.05, .06, .09), 'Skin': (.55, .38, .28), 'Wrap': (.86, .78, .62), 'Glow': (.55, 1, .92)},
                             metal={'Gold': .5, 'Copper': .4})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, 0, 1.35), (0, 0, 1.7), 'Root', True),
             ('Chest', (0, .04, 1.75), (0, -.06, 2.55), 'Hips', True),
             ('Head', (0, -.34, 2.6), (0, -.5, 3.05), 'Chest', True),
             ('SkirtF', (0, -.34, 1.3), (0, -.72, .06), 'Hips', True),
             ('SkirtB', (0, .34, 1.3), (0, .86, .06), 'Hips', True),
             ('SkirtL', (.34, 0, 1.3), (.76, 0, .06), 'Hips', True),
             ('SkirtR', (-.34, 0, 1.3), (-.76, 0, .06), 'Hips', True),
             ('Cape', (0, .36, 2.5), (0, .82, .8), 'Chest', True),
             ('Yoke', tuple(YOKE), tuple(YOKE + Vector((0, 0, .35))), 'Chest', True),
             ('TipL', tuple(YOKE + Vector((HALF, 0, -.02))), tuple(YOKE + Vector((HALF, 0, -.25))), 'Yoke', True),
             ('TipR', tuple(YOKE + Vector((-HALF, 0, -.02))), tuple(YOKE + Vector((-HALF, 0, -.25))), 'Yoke', True)]
    for i, x in enumerate((0, 1.25, -1.25)):
        bones.append((f'Clasp{i}', tuple(YOKE + Vector((x, 0, .16))), tuple(YOKE + Vector((x, 0, .4))), 'Yoke', True))
    J = {}
    for s, sx in SIDES:
        a, b, c = Vector((.5 * sx, -.02, 2.42)), Vector((1.02 * sx, -.3, 2.24)), Vector((1.62 * sx, -.02, 2.82))
        J[s] = (a, b, c)
        bones += [(f'Arm{s}', tuple(a), tuple(b), 'Chest', True), (f'Fore{s}', tuple(b), tuple(c), f'Arm{s}', True), (f'Hand{s}', tuple(c), tuple(c + (c - b).normalized() * .22), f'Fore{s}', True)]
    rig = BeastRig('Bearer', bones, col, {})
    m = rk.MeshBuilder('BearerBody')
    H, C, HD = {'Hips': 1}, {'Chest': 1}, {'Head': 1}

    # ---- the robe: a heavy bell of cloth over an under-robe --------------------------------------------------
    def skirt(p):
        k = 1 - smoothstep(.75, 1.35, p.z)
        n = Vector((p.x, p.y, 0))
        n = n.normalized() if n.length > 1e-4 else Vector((0, -1, 0))
        w = {'Hips': 1 - k + .001}
        for b, d in (('SkirtF', (0, -1)), ('SkirtB', (0, 1)), ('SkirtL', (1, 0)), ('SkirtR', (-1, 0))):
            w[b] = k * max(0, n.x * d[0] + n.y * d[1]) ** 2 + 1e-4
        return w

    def folds(amount, n):
        return lambda p, c, ang, i: c + (p - c) * (1 + (amount * math.cos(n * ang) + amount * .4 * math.cos((2 * n - 1) * ang + 1)) * min(1, i / 2.5))
    rows = [(1.6, .42, .34), (1.35, .47, .4), (1.0, .56, .52), (.62, .7, .7), (.3, .83, .86), (.14, .9, .94)]
    m.tube([((0, .03 * i, z), rx, ry, skirt) for i, (z, rx, ry) in enumerate(rows)], ['Robe', 'Robe', 'Robe', 'Robe', 'RobeDark'], 40, ref=(1, 0, 0), cap0=False, shape=folds(.05, 9))
    under = [(.4, .72, .76), (.02, .86, .92)]
    m.tube([((0, .13, z), rx, ry, skirt) for z, rx, ry in under], 'Under', 40, ref=(1, 0, 0), cap0=False, shape=lambda p, c, a, i: c + (p - c) * (1 + .05 * math.cos(9 * a)))
    for z, k in ((.36, .8), (.26, .845)):
        m.tube([((0, .125, z), k, k * 1.03, skirt), ((0, .127, z - .045), k + .018, (k + .018) * 1.03, skirt)], 'Gold', 40, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: c + (p - c) * (1.02 + .05 * math.cos(9 * a) + .02 * math.cos(17 * a + 1)))
    # An apron with the sign of the scales.
    rows = []
    for j in range(8):
        z = 1.62 - j * .17
        y = -.4 - .055 * max(0, j - 1) ** 1.18
        w = H if z > 1.45 else skirt(Vector((0, -1, z)))
        wd = .24 + .02 * j
        rows.append([m.vert((-wd, y + .02, z), w), m.vert((0, y - .03, z - .02), w), m.vert((wd, y + .02, z), w)])
    for j in range(7):
        for i in range(2):
            m.face([rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]], 'Trim' if j in (0, 6) else 'Under', outward=(0, 4, 1))
    SF = {'SkirtF': 1}
    m.box((0, -.78, .86), (.035, .03, .34), 'Copper', SF, rot=Matrix.Rotation(-.3, 3, 'X'))
    m.box((0, -.735, 1.0), (.32, .03, .035), 'Copper', SF, rot=Matrix.Rotation(-.3, 3, 'X'))
    for sx in (-1, 1):
        m.ellipsoid((.15 * sx, -.785, .88), (.06, .03, .035), 'Gold', SF, 8, 5)
    # Rope belts.
    for z, r in ((1.52, .45), (1.44, .47), (1.36, .49)):
        m.tube([(Vector((r * math.cos(t), r * .84 * math.sin(t) + .01, z + .012 * math.sin(9 * t))), .042, .042, H) for t in [TAU * k / 26 for k in range(27)]], 'Rope', 6, ref=(0, 0, 1), cap0=False, cap1=False)
    for sx in (-1, 1):
        m.tube([((.2 * sx, -.42, 1.4), .035, .035, H), ((.26 * sx, -.56, 1.1), .035, .035, {'Hips': .4, 'SkirtF': .6}), ((.24 * sx, -.66, .84), .05, .05, SF)], 'Rope', 6, ref=(1, 0, 0))

    # ---- trunk, stooped, and a mantle over the shoulders ---------------------------------------------------------
    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 1.5), ('Chest', 1.85)])
    m.tube([((0, 0, 1.52), .43, .35, torso), ((0, .02, 1.85), .5, .4, torso), ((0, 0, 2.2), .56, .43, torso), ((0, -.04, 2.46), .5, .4, torso), ((0, -.14, 2.62), .28, .28, torso)], 'Robe', 22, ref=(1, 0, 0), shape=folds(.03, 7))
    for z, rx, ry in ((2.66, .3, .3), (2.5, .58, .5), (2.32, .74, .6), (2.2, .8, .64)):
        pass
    m.tube([((0, -.12, 2.7), .24, .26, C), ((0, -.07, 2.56), .56, .47, C), ((0, -.02, 2.38), .76, .6, C), ((0, .02, 2.16), .86, .66, C)], ['Robe', 'Robe', 'RobeDark'], 26, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.035, 11))
    m.tube([((0, .02, 2.17), .87, .67, C), ((0, .02, 2.11), .885, .685, C)], 'Gold', 26, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.035, 11))
    for k in range(13):       # little weights along the hem of the mantle
        a = TAU * k / 13
        q = Vector((.88 * math.cos(a), .02 + .68 * math.sin(a), 2.07))
        lathe(m, [(0, .02), (-.03, .045), (-.1, .055), (-.12, .03)], 'Copper', C, 8, q)
    # A pad of straw and cloth under the yoke.
    m.tube([((-.72, .1, 2.74), .12, .15, C), ((0, .12, 2.8), .15, .19, C), ((.72, .1, 2.74), .12, .15, C)], 'Rope', 10, ref=(0, 0, 1))

    # ---- arms, reaching up to the yoke -----------------------------------------------------------------------------
    for s, sx in SIDES:
        a, b, c = J[s]
        A, F, HN = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}
        m.tube([(a, .21, .21, {f'Arm{s}': .6, 'Chest': .4}), (a.lerp(b, .5), .2, .2, A), (b, .19, .19, {f'Arm{s}': .5, f'Fore{s}': .5})], 'Robe', 12, ref=(0, 1, 0))
        m.ellipsoid(b, (.2, .2, .2), 'Robe', {f'Arm{s}': .5, f'Fore{s}': .5}, 10, 7)
        d = (c - b).normalized()
        m.tube([(b.lerp(c, .02), .19, .19, F), (b.lerp(c, .4), .24, .28, F), (b.lerp(c, .56) + Vector((0, 0, -.05)), .28, .36, F)], ['Robe', 'RobeDark'], 14, ref=(0, 0, 1), cap1=False)
        m.tube([(b.lerp(c, .54) + Vector((0, 0, -.05)), .29, .37, F), (b.lerp(c, .6) + Vector((0, 0, -.055)), .29, .37, F)], 'Gold', 14, ref=(0, 0, 1), cap0=False, cap1=False)
        m.tube([(b.lerp(c, .4), .1, .1, F), (b.lerp(c, .98), .085, .085, F)], 'Wrap', 10, ref=(0, 0, 1))
        for k in range(5):
            q = b.lerp(c, .6 + .08 * k)
            m.tube([(q, .103, .103, F), (q + d * .025, .103, .103, F)], 'Rope', 10, ref=(0, 0, 1), cap0=False, cap1=False)
        m.ellipsoid(c + d * .08, (.13, .12, .1), 'Skin', HN, 10, 7)
        for k in range(4):     # fingers over the beam
            x = c.x + sx * (-.11 + .075 * k)
            m.tube([((x, -.16, 2.86), .042, .042, HN), ((x, -.13, 3.0), .042, .042, HN), ((x, .0, 3.1), .04, .04, HN)], 'Skin', 6, ref=(1, 0, 0), tip=((x, .1, 3.09), HN))

    # ---- hood, mask and ring ------------------------------------------------------------------------------------------
    m.ellipsoid((0, -.4, 2.86), (.33, .36, .4), 'Robe', HD, 18, 12, keep=lambda d: d.y > -.52 or d.z > .72 or d.z < -.72)
    m.ellipsoid((0, -.41, 2.86), (.3, .33, .36), 'Ink', HD, 16, 10)
    m.tube([((0, -.12, 2.68), .26, .27, {'Head': .5, 'Chest': .5}), ((0, -.24, 2.8), .3, .32, HD)], 'RobeDark', 16, ref=(1, 0, 0), cap0=False, cap1=False)
    m.spike((0, -.2, 3.14), (.14, 0, 0), (0, .15, 0), (0, .16, 3.4), 'Robe', HD)
    # The mask: a triangle that points down, two slits, a line of gold.
    cz, cy = 2.86, -.8
    tri = [Vector((-.25, cy + .1, cz + .22)), Vector((0, cy - .02, cz + .27)), Vector((.25, cy + .1, cz + .22)), Vector((0, cy + .02, cz - .34))]
    mid = Vector((0, cy - .07, cz + .06))
    front = [m.vert(p, HD) for p in tri]
    ctr = m.vert(mid, HD)
    for i in range(4):
        m.face([front[i], front[(i + 1) % 4], ctr], 'Mask', outward=(0, 0, cz))
    back = [m.vert(p + Vector((0, .05, 0)), HD) for p in tri]
    for i in range(4):
        m.face([front[i], front[(i + 1) % 4], back[(i + 1) % 4], back[i]], 'Gold', outward=(0, cy + .1, cz))
    for sx in (-1, 1):
        m.box((.1 * sx, cy - .012, cz + .1), (.095, .03, .03), 'Ink', HD, rot=Matrix.Rotation(.28 * sx, 3, 'Y'))
        m.ellipsoid((.1 * sx, cy - .025, cz + .1), (.035, .012, .011), 'Glow', HD, 6, 4)
    m.box((0, cy - .058, cz - .06), (.022, .03, .26), 'Gold', HD)
    m.tube([(Vector((.46 * math.cos(t), -.42, 2.92 + .46 * math.sin(t))), .036, .05, HD) for t in [TAU * k / 30 for k in range(31)]], 'Gold', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    for k in range(12):
        a = TAU * k / 12
        d = Vector((math.cos(a), 0, math.sin(a)))
        m.spike(Vector((0, -.42, 2.92)) + d * .49, d.cross(Vector((0, 1, 0))) * .035, Vector((0, .025, 0)), Vector((0, -.42, 2.92)) + d * (.62 if k % 3 == 0 else .56), 'Gold', HD)

    # ---- a torn cape --------------------------------------------------------------------------------------------------
    rows = []
    us = (-1, -.7, -.35, 0, .35, .7, 1)
    for j in range(8):
        z, wd = 2.5 - j * .25, .52 + .05 * j
        w = {'Chest': max(.001, 1 - j / 2.5), 'Cape': min(1, j / 2.5) + .001}
        rows.append([m.vert((wd * u, .5 + .07 * j + .05 * math.cos(u * 8 + j * .4) - .16 * u * u, z - (.22 * abs(math.sin(u * 5.3)) if j == 7 else 0)), w) for u in us])
    for j in range(7):
        for i in range(6):
            q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
            m.face(q, 'Gold' if j == 6 and i in (0, 5) else 'Robe', outward=(0, -9, 1.5))
            m.face([m.vert(m.v[k] + Vector((0, -.014, 0)), m.w[k]) for k in q], 'RobeDark', outward=(0, 9, 1.5))
    m.finalize(mats, rig.obj, col, sharp_angle=46)

    # ---- the yoke -------------------------------------------------------------------------------------------------------
    y = rk.MeshBuilder('BearerYoke')
    Y = {'Yoke': 1}

    def bend(x):      # it curves up a little in the middle, where it lies on the shoulders
        return YOKE + Vector((x, 0, .1 * math.cos(x / HALF * math.pi / 2)))
    xs = [HALF * (-1 + 2 * k / 18) for k in range(19)]
    y.tube([(bend(x), .15 - .045 * abs(x) / HALF, .17 - .05 * abs(x) / HALF, Y) for x in xs], ['Wood', 'WoodDark'] * 9, 10, ref=(0, 0, 1))
    for x in (-3.6, -2.6, -.55, .55, 2.6, 3.6):
        r = .175 - .045 * abs(x) / HALF
        y.tube([(bend(x - .09), r, r + .02, Y), (bend(x + .09), r, r + .02, Y)], 'Copper', 12, ref=(0, 0, 1))
        for k in range(6):
            a = TAU * k / 6
            y.ellipsoid(bend(x) + Vector((0, math.cos(a) * (r + .02), math.sin(a) * r)), (.03, .03, .03), 'Gold', Y, 6, 4)
    for sx in (-1, 1):
        q = bend(sx * HALF)
        lathe(y, [(-.12, .07), (-.02, .13), (.1, .13), (.2, .06)], 'Copper', Y, 12, q)
        y.tube([(q + Vector((0, 0, -.1)), .05, .05, Y), (q + Vector((0, 0, -.24)), .04, .04, Y)], 'Gold', 8, ref=(1, 0, 0))
        for k in range(3):    # ribbons
            x = sx * (1.95 + .5 * k)
            p = bend(x) + Vector((0, -.12, -.1))
            y.face([y.vert(p + Vector((-.07, 0, 0)), Y), y.vert(p + Vector((.07, 0, 0)), Y), y.vert(p + Vector((.1, -.05, -.5 - .1 * k)), Y), y.vert(p + Vector((-.02, -.05, -.62 - .1 * k)), Y)], 'Trim' if k % 2 else 'Robe', outward=(0, 9, 3))
    y.finalize(mats, rig.obj, col, sharp_angle=40)

    # ---- clips -----------------------------------------------------------------------------------------------------------
    acts = rk.Actions()

    def sway(p, a, k=1.0):
        return add(p, {'SkirtF.pitch': 3 * k * math.sin(a), 'SkirtB.pitch': 4 * k * math.sin(a - .5), 'SkirtL.side': 3 * k * math.sin(a - .3), 'SkirtR.side': 3 * k * math.sin(a - .8), 'Cape.pitch': 5 * k * math.sin(a - .9)})

    def arms(p, k):
        """The hands stay on the beam while it tilts: k is how far the right end is raised."""
        return add(p, {'Yoke.side': k})
    STOOP = {'Hips.pitch': 3, 'Chest.pitch': 9, 'Head.pitch': -6, 'hips.z': -.05, 'Yoke.pitch': -10}

    @acts.add('Idle', 72, loop=True)
    def idle(f):
        a = TAU * f / 72
        return sway(add(P(STOOP), {'hips.z': .02 * math.sin(a), 'Chest.pitch': 1.6 * math.sin(a), 'Chest.side': 1.3 * math.sin(a - .6), 'Yoke.side': .8 * math.sin(a - 1), 'Head.yaw': 3 * math.sin(a - 1.2)}), a, .7)

    @acts.add('Walk', 44, loop=True)
    def walk(f):       # heavy, from one foot to the other, authored at .95 m/s
        a = TAU * f / 44
        p = P(STOOP, {'hips.z': -.09 + .045 * math.cos(2 * a), 'hips.x': .09 * math.sin(a), 'Hips.side': 4 * math.sin(a), 'Hips.pitch': 6, 'Chest.pitch': 11, 'Chest.side': -2.4 * math.sin(a), 'Yoke.side': -2.6 * math.sin(a - .7),
                      'Hips.yaw': 5 * math.cos(a), 'Chest.yaw': -5 * math.cos(a), 'Head.yaw': 1.5 * math.cos(a)})
        p = sway(p, a, 1.4)
        return add(p, {'SkirtL.pitch': 11 * math.cos(a), 'SkirtR.pitch': -11 * math.cos(a), 'SkirtF.pitch': -6, 'SkirtB.pitch': 8, 'Cape.pitch': 7})

    W0 = P(STOOP, {'hips.z': -.4, 'Hips.pitch': 6, 'Chest.pitch': 15, 'Chest.yaw': -26, 'Hips.yaw': -14, 'Head.yaw': 30, 'Head.pitch': -14, 'Yoke.pitch': -18, 'SkirtF.pitch': -12, 'SkirtB.pitch': 14, 'SkirtL.side': -10, 'SkirtR.side': 10})

    @acts.add('Windup', 27)
    def windup(f):     # sinks into the knees and turns away
        return rk.sample([(0, idle(0), 'out'), (15, W0), (22, P(W0, Chest__yaw=-30, hips__z=-.44)), (27, W0)], f)

    SPIN = P(STOOP, {'hips.z': -.34, 'Hips.pitch': 2, 'Chest.pitch': 6, 'Head.pitch': -8, 'Yoke.pitch': -8, 'SkirtF.pitch': -20, 'SkirtB.pitch': 22, 'SkirtL.side': 20, 'SkirtR.side': -20, 'Cape.pitch': 32})

    @acts.add('Spin', 24, loop=True)
    def spin(f):       # the game turns the whole figure
        a = TAU * f / 24
        return add(P(SPIN), {'Hips.side': 4 * math.sin(a), 'hips.z': .03 * math.sin(2 * a), 'SkirtL.side': 5 * math.sin(3 * a), 'SkirtR.side': 5 * math.sin(3 * a + 1), 'Cape.side': 10 * math.sin(a)})

    @acts.add('Settle', 20)
    def settle(f):
        return rk.sample([(0, spin(0), 'out'), (7, P(STOOP, {'hips.z': -.22, 'Chest.yaw': 18, 'Hips.yaw': 8, 'Chest.pitch': 14, 'Cape.yaw': 16})), (20, idle(0))], f)

    IN = P(STOOP, {'hips.z': .06, 'Hips.pitch': -6, 'Chest.pitch': -14, 'Head.pitch': -26, 'Chest.side': 15, 'Hips.side': 6, 'Yoke.side': 9, 'Yoke.pitch': 8, 'Cape.pitch': -6, 'SkirtB.pitch': 10})

    @acts.add('Inhale', 42)
    def inhale(f):     # the breath: it grows, and its right shoulder lifts the bowl
        p = rk.sample([(0, idle(0)), (12, P(STOOP, {'hips.z': -.16, 'Chest.pitch': 16, 'Chest.side': -6})), (32, IN), (42, P(IN, Chest__pitch=-17, Head__pitch=-30))], f)
        return add(p, {'Chest.yaw': 1.2 * smoothstep(20, 40, f) * math.sin(f * 1.7)})

    DOWN = P(STOOP, {'hips.z': -.46, 'Hips.pitch': 12, 'Hips.side': -7, 'Chest.pitch': 24, 'Chest.side': -15, 'Head.pitch': -8, 'Head.side': 12, 'Yoke.side': -10, 'Yoke.pitch': -30, 'SkirtF.pitch': -22, 'SkirtB.pitch': 24, 'SkirtL.side': 4, 'SkirtR.side': 12, 'Cape.pitch': 16})

    @acts.add('Plant', 14)
    def plant(f):      # everything it has goes into the right shoulder
        return rk.sample([(0, inhale(42), 'in'), (7, P(DOWN, hips__z=-.56, Chest__pitch=32), 'out'), (14, DOWN)], f)

    @acts.add('Strain', 66, loop=True)
    def strain(f):     # bowed under the weight, and trembling
        a = TAU * f / 66
        return sway(add(P(DOWN), {'hips.z': .03 * math.sin(a), 'Chest.pitch': 2.4 * math.sin(a) + .5 * math.sin(11 * a), 'Chest.side': 1.2 * math.sin(7 * a), 'Head.pitch': 6 * math.sin(a - .8), 'Head.yaw': 5 * math.sin(a)}), a, .5)

    @acts.add('Heave', 26)
    def heave(f):
        up = P(STOOP, {'hips.z': .03, 'Chest.pitch': -4, 'Chest.side': 8, 'Yoke.side': 4, 'Head.pitch': -16})
        return rk.sample([(0, strain(0), 'out'), (7, P(DOWN, hips__z=-.58)), (16, up), (26, idle(0))], f)

    @acts.add('Flinch', 22)
    def flinch(f):     # a clasp breaks: the back arches, the arms jerk
        arch = P(STOOP, {'hips.z': .02, 'hips.y': .22, 'Hips.pitch': -10, 'Chest.pitch': -22, 'Head.pitch': -30, 'Yoke.pitch': 14, 'ArmL.side': 10, 'ArmR.side': -10, 'Cape.pitch': -12})
        return rk.sample([(0, strain(0), 'out'), (4, P(DOWN, hips__z=-.66, Chest__pitch=36), 'out'), (11, arch), (22, P(DOWN, hips__z=-.3, Chest__pitch=14))], f)

    @acts.add('Stomp', 38)
    def stomp(f):      # the foot strikes on frame 17
        up = P(STOOP, {'hips.z': .16, 'hips.x': .16, 'Hips.side': 10, 'Chest.side': -8, 'Yoke.side': -4, 'Chest.pitch': 2, 'SkirtR.side': -34, 'SkirtR.pitch': -20, 'SkirtF.pitch': -24, 'Head.pitch': -4})
        dn = P(STOOP, {'hips.z': -.34, 'hips.x': -.06, 'Hips.side': -4, 'Chest.pitch': 20, 'SkirtL.side': 14, 'SkirtR.side': -14, 'SkirtF.pitch': -14, 'SkirtB.pitch': 16, 'Cape.pitch': 14})
        return rk.sample([(0, idle(0), 'out'), (10, up), (14, P(up, hips__z=.2), 'in'), (17, dn, 'out'), (25, P(dn, hips__z=-.28)), (38, idle(0))], f)

    SLEEP = P(STOOP, {'hips.z': -.8, 'Hips.pitch': 8, 'Chest.pitch': 22, 'Head.pitch': 26, 'Yoke.pitch': -28, 'SkirtF.pitch': -40, 'SkirtB.pitch': 34, 'SkirtL.side': 26, 'SkirtR.side': -26, 'Cape.pitch': 20})

    @acts.add('Sleep', 90, loop=True)
    def sleep(f):      # on its knees, the load still on its shoulders
        a = TAU * f / 90
        return add(P(SLEEP), {'Chest.pitch': 2 * math.sin(a), 'Head.pitch': 2 * math.sin(a - .7), 'hips.z': .012 * math.sin(a)})

    @acts.add('Rise', 64)
    def rise(f):       # lifts the head, then the load
        look = P(SLEEP, {'Head.pitch': -14})
        return rk.sample([(0, sleep(0)), (16, look), (26, P(look, hips__z=-.86, Chest__pitch=28)), (44, P(STOOP, {'hips.z': .06, 'Chest.pitch': -2, 'Head.pitch': -14, 'Yoke.pitch': 0})), (64, idle(0))], f)

    # The yoke is gone: both arms go up, and the roof lands in the hands.
    UPR = {'hips.z': .02, 'Hips.pitch': 0, 'Chest.pitch': -4, 'Head.pitch': -20, 'ArmL.side': -44, 'ArmL.pitch': -8, 'ForeL.side': 2, 'ForeL.pitch': 4, 'ArmR.side': 44, 'ArmR.pitch': -8, 'ForeR.side': -2, 'ForeR.pitch': 4,
           'HandL.side': 40, 'HandR.side': -40, 'SkirtB.pitch': 4}

    @acts.add('Catch', 90)
    def catch(f):      # the stone arrives on frame 37
        free = P(STOOP, {'hips.z': -.1, 'Chest.pitch': 14, 'ArmL.side': 30, 'ArmR.side': -30, 'Head.pitch': 10})
        sunk = P(UPR, {'hips.z': -.34, 'Hips.pitch': 6, 'Chest.pitch': 6, 'Head.pitch': 4, 'SkirtF.pitch': -20, 'SkirtB.pitch': 18, 'SkirtL.side': 10, 'SkirtR.side': -10, 'Cape.pitch': 14})
        return rk.sample([(0, strain(0), 'out'), (8, free), (17, P(free, Head__pitch=-24)), (30, P(UPR, hips__z=.06)), (36, UPR, 'in'), (42, sunk, 'out'), (54, P(sunk, hips__z=-.36)), (78, hold(0)), (90, hold(0))], f)

    HOLD = P(UPR, {'hips.z': -.08, 'Hips.pitch': 2, 'Chest.pitch': 2, 'Head.pitch': 2, 'SkirtF.pitch': -8, 'SkirtB.pitch': 10})

    @acts.add('Hold', 120, loop=True)
    def hold(f):       # for good
        a = TAU * f / 120
        return sway(add(P(HOLD), {'hips.z': .014 * math.sin(a), 'Chest.pitch': 1.2 * math.sin(a), 'Head.pitch': 3 * math.sin(a - .8), 'Head.yaw': 6 * math.sin(a - .4)}), a, .4)

    finish('Bearer', rig, acts, ortho=8.4, center_z=1.9)


build_bearer()
print('Done')
