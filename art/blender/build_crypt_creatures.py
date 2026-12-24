"""
HeroQuest - the warden of the Overgrown Crypt for Blender 5.2 (uses rigkit.py and beastkit.py).

  Gardener   the fourth warden: a red robe that turns into roots at its hem, a hood with a ring and a mask under a crown of
             branches, both arms deep in the earth, and a third, small hand that grows out of the clasp of the cloak.

Outputs
  assets/characters/gardener/gardener.glb   meshes + skin + clips (Y-up, faces +Z in Godot)
  art/previews/gardener/*.png               contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_crypt_creatures.py -- --previews

The clip lengths and contact frames are constants in scripts/Crypt/Gardener.cs.
"""
import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402


def build_gardener():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Robe': (.70, .17, .13), 'RobeDark': (.44, .10, .09), 'Bark': (.36, .25, .18), 'BarkDark': (.23, .16, .12), 'Moss': (.38, .52, .22), 'Leaf': (.45, .62, .25), 'LeafRed': (.80, .33, .16), 'Lining': (.15, .20, .16),
                              'Trim': (.90, .84, .66), 'Gold': (.98, .74, .32), 'Pale': (.88, .81, .66), 'Mask': (.95, .90, .76), 'Ink': (.05, .06, .08), 'Skin': (.50, .36, .27), 'Glow': (.70, 1, .55)}, metal={'Gold': .5})
    rng = random.Random(4)
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, 0, .7), (0, 0, 1.2), 'Root', True),
             ('Chest', (0, .02, 1.3), (0, -.06, 2.4), 'Hips', True),
             ('Head', (0, -.26, 2.5), (0, -.4, 3.1), 'Chest', True),
             ('Cape', (0, .46, 2.36), (0, 1.0, .7), 'Chest', True),
             ('Third', (0, -.58, 2.06), (0, -.98, 1.84), 'Chest', True),
             ('Palm', (0, -.98, 1.84), (0, -1.24, 1.8), 'Third', True)]
    J = {}
    for s, sx in SIDES:
        a, b, c = Vector((.66 * sx, -.06, 2.28)), Vector((1.24 * sx, -.42, 1.46)), Vector((1.42 * sx, -.86, -.35))
        J[s] = (a, b, c)
        bones += [(f'Arm{s}', tuple(a), tuple(b), 'Chest', True), (f'Fore{s}', tuple(b), tuple(c), f'Arm{s}', True)]
    rig = BeastRig('Gardener', bones, col, {})
    m = rk.MeshBuilder('GardenerBody')
    R, H, C, HD, TH, PM = ({n: 1} for n in ('Root', 'Hips', 'Chest', 'Head', 'Third', 'Palm'))

    def folds(amount, n):
        return lambda p, c, ang, i: c + (p - c) * (1 + (amount * math.cos(n * ang) + amount * .5 * math.cos((2 * n - 1) * ang + 1)) * min(1, i / 2))

    # ---- the robe: he kneels, and it lies around him ---------------------------------------------------------------------
    def low(p):
        return rk.chain_weights(p.z, [('Root', .25), ('Hips', .75), ('Chest', 1.75)])
    rows = [(1.7, .56, .46), (1.3, .68, .62), (.9, .92, .94), (.5, 1.2, 1.26), (.2, 1.46, 1.5), (.02, 1.66, 1.7)]
    m.tube([((0, .1, z), rx, ry, low) for z, rx, ry in rows], ['Robe', 'Robe', 'Robe', 'RobeDark', 'RobeDark'], 46, ref=(1, 0, 0), cap0=False, shape=folds(.05, 9))
    m.tube([((0, .1, .62), 1.13, 1.18, low), ((0, .1, .54), 1.2, 1.25, low)], 'Trim', 46, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: c + (p - c) * (1.03 + .05 * math.cos(9 * a) + .025 * math.cos(17 * a + 1)))

    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 1.2), ('Chest', 1.7)])
    m.tube([((0, .1, 1.5), .56, .5, torso), ((0, .06, 1.9), .64, .52, torso), ((0, .02, 2.2), .72, .52, torso), ((0, -.06, 2.46), .56, .42, torso), ((0, -.16, 2.62), .32, .3, torso)], 'Robe', 26, ref=(1, 0, 0), shape=folds(.025, 7))
    # From the hem roots run out over the ground.
    for k in range(17):
        a = TAU * k / 17 + rng.uniform(-.1, .1)
        d = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((-d.y, d.x, 0))
        far = rng.uniform(2.3, 3.3)
        w = rng.uniform(-.4, .4)
        pts = [d * 1.35 + Vector((0, .1, .3)), d * 1.75 + side * w * .3 + Vector((0, .1, .12)), d * (1.75 + far) / 2 + side * w + Vector((0, 0, .1)), d * far + side * w * .5 + Vector((0, 0, -.1))]
        m.tube([(pts[0], .17, .17, R), (pts[1], .15, .14, R), (pts[2], .1, .09, R), (pts[3], .03, .03, R)], 'Bark' if k % 3 else 'BarkDark', 8, ref=(0, 0, 1))
        if k % 2 == 0:
            m.ellipsoid(pts[1] + Vector((0, 0, .1)), (.13, .13, .05), 'Moss', R, 8, 5)
    # A belt of twisted roots.
    for z, r in ((1.62, .6), (1.53, .64)):
        m.tube([(Vector((r * math.cos(t), .1 + r * .88 * math.sin(t), z + .03 * math.sin(6 * t))), .05, .05, torso) for t in [TAU * k / 28 for k in range(29)]], 'Bark', 6, ref=(0, 0, 1), cap0=False, cap1=False)

    # ---- shoulders of bark, and the cloak --------------------------------------------------------------------------------
    m.tube([((0, -.1, 2.7), .32, .32, C), ((0, -.04, 2.56), .66, .54, C), ((0, .0, 2.34), .92, .66, C), ((0, .02, 2.08), 1.0, .72, C)], ['RobeDark', 'Robe', 'Robe'], 30, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.035, 9))
    m.tube([((0, .02, 2.09), 1.01, .73, C), ((0, .02, 2.02), 1.03, .745, C)], 'Trim', 30, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.035, 9))
    for i in range(26):
        # Leaves lie on it like scales.
        a = TAU * i / 26
        z = 2.4 if i % 2 else 2.22
        k = .8 if i % 2 else .93
        q = Vector((k * math.cos(a), k * .7 * math.sin(a), z))
        out = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((-out.y, out.x, 0)) * .11
        tip = q + out * .1 - Vector((0, 0, .27))
        m.face([m.vert(q - side, C), m.vert(tip, C), m.vert(q + side, C), m.vert(q + Vector((0, 0, .08)) + out * .02, C)], 'Leaf' if i % 3 else 'LeafRed', outward=tuple(q + out * 9))
    rows = []
    for j in range(7):
        t = j / 6
        row = []
        for i in range(9):
            u = i / 8 - .5
            q = Vector((u * (1.3 + 1.2 * t), .52 + .62 * t + .1 * math.sin(u * 9 + t * 3), 2.4 - 1.85 * t + .1 * math.cos(u * 7)))
            row.append(m.vert(q, {'Chest': 1 - t + .001, 'Cape': t + .001}))
        rows.append(row)
    for j in range(6):
        for i in range(8):
            q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
            m.face(q, 'RobeDark' if j < 5 else 'Moss', outward=(0, 9, 2))
            m.face([m.vert(m.v[k] + Vector((0, -.02, 0)), m.w[k]) for k in q], 'Lining', outward=(0, -9, 2))

    # ---- two arms that go into the ground --------------------------------------------------------------------------------
    for s, sx in SIDES:
        a, b, c = J[s]
        A, F = {f'Arm{s}': 1}, {f'Fore{s}': 1}
        E = {f'Arm{s}': .5, f'Fore{s}': .5}
        m.tube([(a, .27, .27, {f'Arm{s}': .6, 'Chest': .4}), (a.lerp(b, .5), .29, .28, A), (b + (a - b) * .06, .34, .33, A)], 'Robe', 16, ref=(0, 1, 0), cap1=False)
        m.tube([(a.lerp(b, .9), .35, .34, A), (a.lerp(b, .99), .36, .35, A)], 'Trim', 16, ref=(0, 1, 0), cap0=False, cap1=False)
        # Below the elbow the arm is wood.
        m.ellipsoid(b, (.22, .22, .22), 'Bark', E, 12, 8)
        m.tube([(b, .2, .2, F), (b.lerp(c, .3), .19, .19, F), (b.lerp(c, .62), .23, .23, F), (b.lerp(c, .82), .33, .33, F), (c, .4, .4, F)], ['Bark', 'Bark', 'BarkDark'], 14, ref=(0, 1, 0), shape=lambda p, q, t, i: q + (p - q) * (1 + .1 * math.cos(5 * t + i)))
        for k in range(4):
            t = TAU * k / 4 + .5
            d = Vector((math.cos(t), math.sin(t), 0))
            p = b.lerp(c, .72)
            m.tube([(p + d * .16, .07, .07, F), (p + d * .42 + Vector((0, 0, -.36)), .06, .06, F), (p + d * .72 + Vector((0, 0, -.62)), .02, .02, F)], 'Bark', 6, ref=(0, 0, 1))
        for k in range(3):
            q = b.lerp(c, .12 + .16 * k) + Vector((.2 * sx * (-1) ** k, -.14, 0))
            m.ellipsoid(q, (.09, .05, .12), 'Leaf' if k % 2 else 'Moss', F, 8, 5)
        # The mound it goes into.
        m.ellipsoid((c.x, c.y + .08, .02), (.62, .6, .2), 'BarkDark', R, 16, 6)
        m.ellipsoid((c.x + .2 * sx, c.y - .2, .12), (.26, .22, .1), 'Moss', R, 10, 5)

    # ---- the third hand, small and pale, out of the clasp ----------------------------------------------------------------
    m.ellipsoid((0, -.6, 2.08), (.22, .1, .22), 'Gold', C, 18, 9)
    m.ellipsoid((0, -.68, 2.08), (.13, .06, .13), 'Ink', C, 14, 7)
    m.tube([((0, -.62, 2.07), .075, .075, TH), ((0, -.84, 1.94), .06, .06, TH), ((0, -1.0, 1.85), .055, .055, TH)], 'Pale', 10, ref=(1, 0, 0))
    m.ellipsoid((0, -1.06, 1.84), (.085, .1, .045), 'Pale', PM, 10, 7)
    for k in range(5):
        x = -.075 + .037 * k
        far = .14 if k in (0, 4) else .2
        m.tube([((x, -1.12, 1.845), .018, .018, PM), ((x * 1.5, -1.12 - far * .6, 1.85), .016, .016, PM), ((x * 1.7, -1.12 - far, 1.81), .011, .011, PM)], 'Pale', 5, ref=(0, 0, 1))

    # ---- hood, ring, mask and crown --------------------------------------------------------------------------------------
    m.ellipsoid((0, -.36, 2.9), (.38, .4, .46), 'Robe', HD, 20, 12, keep=lambda d: d.y > -.5 or d.z > .74 or d.z < -.74)
    m.ellipsoid((0, -.37, 2.9), (.345, .365, .42), 'Ink', HD, 16, 10)
    m.tube([((0, -.16, 2.58), .3, .3, {'Head': .4, 'Chest': .6}), ((0, -.22, 2.76), .36, .36, HD)], 'RobeDark', 18, ref=(1, 0, 0), cap0=False, cap1=False)
    cz, cy = 2.9, -.82
    tri = [Vector((-.28, cy + .1, cz + .2)), Vector((0, cy - .02, cz + .25)), Vector((.28, cy + .1, cz + .2)), Vector((0, cy + .02, cz - .4))]
    ctr = m.vert(Vector((0, cy - .08, cz + .02)), HD)
    front = [m.vert(p, HD) for p in tri]
    for i in range(4):
        m.face([front[i], front[(i + 1) % 4], ctr], 'Mask', outward=(0, 0, cz))
    back = [m.vert(p + Vector((0, .05, 0)), HD) for p in tri]
    for i in range(4):
        m.face([front[i], front[(i + 1) % 4], back[(i + 1) % 4], back[i]], 'Gold', outward=(0, cy + .1, cz))
    for sx in (-1, 1):
        m.box((.11 * sx, cy - .015, cz + .08), (.1, .03, .032), 'Ink', HD, rot=Matrix.Rotation(.2 * sx, 3, 'Y'))
        m.ellipsoid((.11 * sx, cy - .03, cz + .08), (.036, .012, .012), 'Glow', HD, 6, 4)
        # A small leaf below each eye.
        m.ellipsoid((.13 * sx, cy - .02, cz - .1), (.026, .01, .075), 'Leaf', HD, 6, 6)
    m.tube([(Vector((.52 * math.cos(t), -.3, 2.96 + .52 * math.sin(t))), .038, .052, HD) for t in [TAU * k / 32 for k in range(33)]], 'Gold', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    # Branches grow out of the ring like the crown of a tree.
    for k in range(9):
        a = math.pi * (.06 + .88 * k / 8)
        d = Vector((math.cos(a), 0, math.sin(a)))
        base = Vector((0, -.3, 2.96)) + d * .52
        long = .95 - .3 * abs(k - 4) / 4 + rng.uniform(-.08, .08)
        bend = Vector((rng.uniform(-.15, .15), rng.uniform(-.1, .3), .12))
        p1, p2 = base + d * long * .5 + bend * .5, base + d * long + bend
        m.tube([(base, .06, .06, HD), (p1, .045, .045, HD), (p2, .015, .015, HD)], 'Bark', 7, ref=(0, 1, 0))
        for j in range(3):
            q = base.lerp(p2, .45 + .25 * j)
            n = Vector((-d.z, 0, d.x)) * (-1) ** j
            tip = q + n * .28 + d * .12
            m.tube([(q, .025, .025, HD), (tip, .008, .008, HD)], 'Bark', 5, ref=(0, 1, 0))
            for w in (tip, q.lerp(tip, .5) + d * .1):
                e = Vector((0, .05, 0))
                s2 = (d + n * .4).normalized()
                r = Vector((-s2.z, 0, s2.x)) * .075
                m.face([m.vert(w - s2 * .02, HD), m.vert(w + s2 * .12 + r - e, HD), m.vert(w + s2 * .27, HD), m.vert(w + s2 * .12 - r + e, HD)], rng.choice(['Leaf', 'Leaf', 'LeafRed', 'Moss']), outward=tuple(w + Vector((0, -9, 0))))
                m.face([m.vert(w - s2 * .02 + Vector((0, .01, 0)), HD), m.vert(w + s2 * .12 + r - e + Vector((0, .01, 0)), HD), m.vert(w + s2 * .27 + Vector((0, .01, 0)), HD), m.vert(w + s2 * .12 - r + e + Vector((0, .01, 0)), HD)], 'Moss', outward=tuple(w + Vector((0, 9, 0))))
    m.finalize(mats, rig.obj, col, sharp_angle=46)

    # ---- clips -----------------------------------------------------------------------------------------------------------
    acts = rk.Actions()
    STAND = {'Chest.pitch': 6, 'Head.pitch': 2, 'ArmL.pitch': -5, 'ArmR.pitch': -5}

    def alive(p, a, k=1.0):
        """The cloak and the third hand are never quite still."""
        return add(p, {'Cape.pitch': 4 * k * math.sin(a - .5), 'Third.yaw': 14 * k * math.sin(a - .8), 'Third.pitch': 7 * k * math.sin(2 * a), 'Palm.pitch': 16 * k * math.sin(2 * a - .9)})

    @acts.add('Idle', 72, loop=True)
    def idle(f):
        a = TAU * f / 72
        return alive(add(P(STAND), {'Chest.pitch': 2.4 * math.sin(a), 'Chest.side': 1.8 * math.sin(a - .4), 'Head.yaw': 5 * math.sin(a - 1), 'ArmL.pitch': -2 * math.sin(a), 'ArmR.pitch': -2 * math.sin(a)}), a)

    @acts.add('Fan', 44)
    def fan(f):        # he draws himself up, the crown rustles, and on frame 22 it throws its thorns
        back = P(STAND, {'Chest.pitch': -16, 'Head.pitch': -24, 'Hips.pitch': -4, 'ArmL.pitch': 12, 'ArmR.pitch': 12, 'Cape.pitch': 14, 'Third.pitch': -30})
        throw = P(STAND, {'Chest.pitch': 24, 'Head.pitch': 26, 'Hips.pitch': 5, 'ArmL.pitch': -20, 'ArmR.pitch': -20, 'Cape.pitch': -10, 'Third.pitch': 22})
        p = rk.sample([(0, idle(0), 'out'), (14, back), (18, P(back, Head__pitch=-28), 'in'), (22, throw, 'out'), (30, P(throw, Chest__pitch=18)), (44, idle(0))], f)
        return add(p, {'Head.side': 3.4 * math.sin(f * 2.4) * smoothstep(4, 12, f) * (1 - smoothstep(17, 20, f))})

    @acts.add('Seam', 56)
    def seam(f):       # both arms push deeper, and at frame 38 he tears them up
        deep = P(STAND, {'Chest.pitch': 30, 'Head.pitch': -6, 'Hips.pitch': 8, 'hips.z': -.16, 'ArmL.pitch': -26, 'ArmR.pitch': -26, 'Cape.pitch': -26, 'Third.pitch': 34})
        up = P(STAND, {'Chest.pitch': -14, 'Head.pitch': -14, 'hips.z': .1, 'ArmL.pitch': 10, 'ArmR.pitch': 10, 'ForeL.pitch': 6, 'ForeR.pitch': 6, 'Cape.pitch': 12})
        p = rk.sample([(0, idle(0), 'out'), (12, deep), (32, P(deep, Chest__pitch=33)), (38, up, 'out'), (44, P(up, Chest__pitch=-8)), (56, idle(0))], f)
        return add(p, {'Chest.yaw': 2.2 * smoothstep(10, 16, f) * (1 - smoothstep(32, 36, f)) * math.sin(f * 1.7)})

    WEARY = P(STAND, {'Chest.pitch': 26, 'Head.pitch': 26, 'hips.z': -.1, 'ArmL.pitch': -22, 'ArmR.pitch': -22, 'Cape.pitch': -22, 'Third.pitch': 38, 'Palm.pitch': 20})

    @acts.add('Tired', 80, loop=True)
    def tired(f):
        a = TAU * f / 80
        return add(P(WEARY), {'Chest.pitch': 4 * math.sin(a), 'Head.pitch': 4 * math.sin(a - .6), 'ArmL.pitch': -3 * math.sin(a), 'ArmR.pitch': -3 * math.sin(a), 'Cape.pitch': 4 * math.sin(a - .7), 'Third.yaw': 5 * math.sin(a)})

    @acts.add('Shake', 48)
    def shake(f):      # like a wet dog: whoever stands beside him goes over the edge on frame 32
        small = P(STAND, {'Chest.pitch': 34, 'Head.pitch': 20, 'hips.z': -.2, 'ArmL.pitch': -28, 'ArmR.pitch': -28})
        wide = P(STAND, {'Chest.pitch': -10, 'Head.pitch': -18, 'hips.z': .08, 'ArmL.pitch': 8, 'ArmR.pitch': 8, 'Cape.pitch': 34})
        p = rk.sample([(0, idle(0), 'out'), (16, small), (27, P(small, Chest__pitch=37), 'in'), (32, wide, 'out'), (48, idle(0))], f)
        return add(p, {'Chest.yaw': 11 * smoothstep(12, 18, f) * (1 - smoothstep(34, 44, f)) * math.sin(f * 1.4)})

    @acts.add('Flinch', 36)
    def flinch(f):     # one hand less
        hit = P(STAND, {'Chest.pitch': -20, 'Chest.yaw': 24, 'Head.pitch': -26, 'Head.yaw': 16, 'hips.z': .06, 'ArmL.pitch': 16, 'ArmR.pitch': 4, 'Cape.pitch': 20, 'Third.pitch': -40})
        return rk.sample([(0, tired(0), 'out'), (6, hit, 'out'), (14, P(hit, Chest__pitch=-14)), (24, P(STAND, Chest__pitch=20, Head__pitch=14)), (36, idle(0))], f)

    SLEEP = P(STAND, {'Chest.pitch': 38, 'Head.pitch': 34, 'hips.z': -.16, 'ArmL.pitch': -32, 'ArmR.pitch': -32, 'Third.pitch': 50, 'Palm.pitch': 30, 'Cape.pitch': -32})

    @acts.add('Sleep', 96, loop=True)
    def sleep(f):
        a = TAU * f / 96
        return add(P(SLEEP), {'Chest.pitch': 1.6 * math.sin(a), 'Head.pitch': 2 * math.sin(a - .7), 'ArmL.pitch': -1.2 * math.sin(a), 'ArmR.pitch': -1.2 * math.sin(a), 'Third.yaw': 3 * math.sin(a - .5)})

    @acts.add('Rise', 66)
    def rise(f):       # first the third hand wakes, then the mask comes up
        first = P(SLEEP, {'Third.pitch': -14, 'Palm.pitch': -26, 'Third.yaw': 20})
        tall = P(STAND, {'Chest.pitch': -14, 'Head.pitch': -18, 'hips.z': .08, 'ArmL.pitch': 10, 'ArmR.pitch': 10, 'Cape.pitch': 12})
        return rk.sample([(0, sleep(0)), (12, first), (20, P(first, Third__yaw=-20)), (30, P(SLEEP, Head__pitch=-20, Third__pitch=0)), (48, tall), (66, idle(0))], f)

    @acts.add('Release', 150)
    def release(f):    # the last hand is gone. He looks at it, reaches for the chain with the small one, and it runs
        look = P(STAND, {'Chest.pitch': 8, 'Chest.yaw': 20, 'Head.yaw': 34, 'Head.pitch': 18, 'ArmL.pitch': 14, 'ArmR.pitch': 6, 'ForeL.pitch': -20, 'ForeR.pitch': -14})
        reach = P(STAND, {'Chest.pitch': 44, 'Head.pitch': 4, 'hips.z': -.24, 'Hips.pitch': 12, 'ArmL.pitch': -30, 'ArmR.pitch': -30, 'Third.pitch': 58, 'Palm.pitch': 30, 'Cape.pitch': -36})
        pull = P(reach, {'Chest.pitch': 62, 'Head.pitch': -30, 'hips.z': -.5, 'Cape.pitch': -50, 'ArmL.pitch': -58, 'ArmR.pitch': -58})
        return rk.sample([(0, flinch(6), 'out'), (18, look), (40, P(look, Head__yaw=-10, Chest__yaw=0)), (62, reach), (84, P(reach, Chest__pitch=48), 'in'), (92, pull, 'out'), (150, P(pull, Chest__pitch=66))], f)

    finish('Gardener', rig, acts, ortho=8.4, center_z=1.9)


build_gardener()
print('Done')
