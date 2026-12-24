"""
HeroQuest - the warden of the Drowned Mill for Blender 5.2 (uses rigkit.py and beastkit.py).

  Ferryman   the third warden: a coat like a sail, a hood with a ring and a mask, an oar in each hand. The straps on his
             back and the three clasps on his chest are meshes of their own, so that the game can take them away.

Outputs
  assets/characters/ferryman/ferryman.glb   meshes + skin + clips (Y-up, faces +Z in Godot)
  art/previews/ferryman/*.png               contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_mill_creatures.py -- --previews

The clip lengths and contact frames are constants in scripts/Mill/Ferryman.cs.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

OAR = 4.9      # metres from the hand to the end of the blade


def build_ferryman():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Coat': (.80, .52, .17), 'CoatDark': (.52, .31, .10), 'CoatWet': (.34, .24, .11), 'Lining': (.17, .27, .27), 'Trim': (.90, .84, .66), 'Gold': (.98, .74, .32), 'Brass': (.78, .50, .24), 'Iron': (.24, .25, .26),
                              'Wood': (.48, .32, .19), 'WoodDark': (.30, .20, .13), 'Rope': (.72, .58, .36), 'Mask': (.95, .90, .76), 'Ink': (.05, .06, .08), 'Skin': (.50, .36, .27), 'Glow': (.55, 1, .92), 'Blade': (.20, .43, .48)},
                             metal={'Gold': .5, 'Brass': .4})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, 0, 1.5), (0, 0, 1.95), 'Root', True),
             ('Chest', (0, .04, 2.0), (0, -.02, 2.95), 'Hips', True),
             ('Head', (0, -.2, 3.05), (0, -.32, 3.6), 'Chest', True),
             ('SkirtF', (0, -.4, 1.5), (0, -.95, .06), 'Hips', True),
             ('SkirtB', (0, .4, 1.5), (0, 1.05, .06), 'Hips', True),
             ('SkirtL', (.42, 0, 1.5), (1.0, 0, .06), 'Hips', True),
             ('SkirtR', (-.42, 0, 1.5), (-1.0, 0, .06), 'Hips', True),
             ('Cape', (0, .42, 2.9), (0, .95, .9), 'Chest', True)]
    J = {}
    for s, sx in SIDES:
        a, b, c = Vector((.62 * sx, 0, 2.84)), Vector((1.2 * sx, -.02, 2.56)), Vector((1.74 * sx, -.3, 2.42))
        J[s] = (a, b, c)
        bones += [(f'Arm{s}', tuple(a), tuple(b), 'Chest', True), (f'Fore{s}', tuple(b), tuple(c), f'Arm{s}', True), (f'Hand{s}', tuple(c), tuple(c + (c - b).normalized() * .25), f'Fore{s}', True),
                  (f'Oar{s}', tuple(c), tuple(c + Vector((sx, 0, 0))), f'Hand{s}', True), (f'Web{s}', tuple(a.lerp(b, .6)), tuple(a.lerp(b, .6) + Vector((0, .1, -.9))), f'Arm{s}', True)]
    rig = BeastRig('Ferryman', bones, col, {})
    m = rk.MeshBuilder('FerryBody')
    H, C, HD = {'Hips': 1}, {'Chest': 1}, {'Head': 1}

    # ---- the coat: a bell of oilskin, wet at its hem ------------------------------------------------------------------
    def skirt(p):
        k = 1 - smoothstep(.8, 1.5, p.z)
        n = Vector((p.x, p.y, 0))
        n = n.normalized() if n.length > 1e-4 else Vector((0, -1, 0))
        w = {'Hips': 1 - k + .001}
        for b, d in (('SkirtF', (0, -1)), ('SkirtB', (0, 1)), ('SkirtL', (1, 0)), ('SkirtR', (-1, 0))):
            w[b] = k * max(0, n.x * d[0] + n.y * d[1]) ** 2 + 1e-4
        return w

    def folds(amount, n):
        return lambda p, c, ang, i: c + (p - c) * (1 + (amount * math.cos(n * ang) + amount * .5 * math.cos((2 * n - 1) * ang + 1)) * min(1, i / 2.5))
    rows = [(1.85, .5, .4), (1.55, .54, .46), (1.2, .66, .6), (.8, .82, .8), (.42, .98, .98), (.1, 1.1, 1.1)]
    m.tube([((0, .025 * i, z), rx, ry, skirt) for i, (z, rx, ry) in enumerate(rows)], ['Coat', 'Coat', 'Coat', 'CoatDark', 'CoatWet'], 44, ref=(1, 0, 0), cap0=False, shape=folds(.055, 8))
    for z, k in ((1.24, .665), (.46, .985)):
        m.tube([((0, .09, z), k, k * .98, skirt), ((0, .09, z - .07), k + .03, (k + .03) * .98, skirt)], 'Trim', 44, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: c + (p - c) * (1.01 + .05 * math.cos(8 * a) + .025 * math.cos(15 * a + 1)))
    # Drops at the hem: it has never dried.
    for k in range(17):
        a = TAU * k / 17
        q = Vector((1.1 * math.cos(a), .12 + 1.1 * math.sin(a), .1))
        m.ellipsoid(q + Vector((0, 0, -.02)), (.035, .035, .07), 'Blade', skirt, 6, 5)

    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 1.75), ('Chest', 2.15)])
    m.tube([((0, 0, 1.75), .49, .39, torso), ((0, .02, 2.1), .55, .43, torso), ((0, .02, 2.5), .66, .48, torso), ((0, 0, 2.8), .64, .44, torso), ((0, -.08, 3.04), .34, .32, torso)], 'Coat', 24, ref=(1, 0, 0), shape=folds(.025, 7))
    m.tube([((0, -.08, 3.12), .3, .3, C), ((0, -.03, 2.98), .62, .5, C), ((0, .0, 2.76), .84, .62, C), ((0, .02, 2.5), .92, .68, C)], ['CoatDark', 'Coat', 'Coat'], 30, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.035, 9))
    m.tube([((0, .02, 2.51), .93, .69, C), ((0, .02, 2.44), .945, .705, C)], 'Trim', 30, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.035, 9))
    # A belt of rope, and floats of cork on it.
    for z, r in ((1.86, .52), (1.77, .54), (1.68, .55)):
        m.tube([(Vector((r * math.cos(t), r * .84 * math.sin(t) + .01, z + .014 * math.sin(9 * t))), .045, .045, H) for t in [TAU * k / 28 for k in range(29)]], 'Rope', 6, ref=(0, 0, 1), cap0=False, cap1=False)
    for k in range(5):
        a = -.4 - .55 * k
        m.ellipsoid((.58 * math.cos(a), .5 * math.sin(a), 1.6), (.09, .09, .12), 'WoodDark', H, 10, 7)
    # The harness: broad straps over both shoulders and around the chest.
    for sx in (-1, 1):
        m.tube([((.2 * sx, -.44, 1.9), .05, .02, torso), ((.3 * sx, -.55, 2.4), .06, .022, C), ((.38 * sx, -.42, 2.9), .06, .022, C), ((.36 * sx, .1, 3.1), .06, .022, C), ((.3 * sx, .55, 2.8), .06, .022, C), ((.16 * sx, .58, 2.4), .06, .022, C)], 'WoodDark', 8, ref=(1, 0, 0))
        m.ellipsoid((.35 * sx, -.47, 2.78), (.07, .04, .07), 'Gold', C, 10, 6)

    # ---- arms, stretched out as in the painting --------------------------------------------------------------------------
    for s, sx in SIDES:
        a, b, c = J[s]
        A, F, HN, O, W = ({f'{n}{s}': 1} for n in ('Arm', 'Fore', 'Hand', 'Oar', 'Web'))
        E = {f'Arm{s}': .5, f'Fore{s}': .5}
        m.tube([(a, .25, .26, {f'Arm{s}': .6, 'Chest': .4}), (a.lerp(b, .5), .24, .25, A), (b, .22, .23, E)], 'Coat', 14, ref=(0, 0, 1))
        m.ellipsoid(b, (.225, .225, .225), 'Coat', E, 12, 8)
        m.tube([(b, .21, .22, F), (b.lerp(c, .4), .25, .29, F), (b.lerp(c, .72) + Vector((0, 0, -.04)), .29, .37, F)], ['Coat', 'CoatDark'], 16, ref=(0, 0, 1), cap1=False)
        m.tube([(b.lerp(c, .69) + Vector((0, 0, -.04)), .3, .38, F), (b.lerp(c, .77) + Vector((0, 0, -.045)), .3, .38, F)], 'Trim', 16, ref=(0, 0, 1), cap0=False, cap1=False)
        # Under each arm the coat hangs like a sail.
        rows = []
        for j in range(6):
            t = j / 5
            row = []
            for i in range(6):
                u = i / 5
                top = a.lerp(b, .15 + .85 * u) + Vector((0, .06, -.2))
                q = top + Vector((-.12 * sx * t * u, .12 * t + .05 * math.sin(6 * u + 2 * t), -(1.05 - .55 * u) * t))
                row.append(m.vert(q, {f'Arm{s}': 1 - t + .001, f'Web{s}': t + .001}))
            rows.append(row)
        for j in range(5):
            for i in range(5):
                q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
                m.face(q, 'CoatDark' if j < 4 else 'Trim', outward=(0, 9, 2))
                m.face([m.vert(m.v[k] + Vector((0, -.015, 0)), m.w[k]) for k in q], 'Lining', outward=(0, -9, 2))
        d = (c - b).normalized()
        m.tube([(b.lerp(c, .6), .1, .1, F), (c, .085, .085, F)], 'Skin', 10, ref=(0, 0, 1))
        m.ellipsoid(c + d * .05, (.12, .13, .13), 'Skin', HN, 10, 7)
        for k in range(4):
            x = c.x + sx * (-.12 + .08 * k)
            m.tube([((x, c.y - .02, c.z + .09), .036, .036, HN), ((x, c.y - .12, c.z + .03), .036, .036, HN), ((x, c.y - .1, c.z - .08), .034, .034, HN)], 'Skin', 6, ref=(1, 0, 0), tip=((x, c.y, c.z - .09), HN))
        # The oar, from a little behind the hand to a blade as large as a door leaf.
        def at(x):
            return Vector((c.x + sx * x, c.y, c.z))
        m.tube([(at(-.9), .06, .06, O), (at(0), .065, .065, O), (at(OAR - 1.6), .055, .055, O)], 'Wood', 10, ref=(0, 0, 1))
        for x in (-.92, -.3, .42, 1.6, OAR - 1.75):
            m.tube([(at(x), .08, .08, O), (at(x + .1), .08, .08, O)], 'Brass', 10, ref=(0, 0, 1))
        blade = [(OAR - 1.7, .07, .05), (OAR - 1.4, .22, .05), (OAR - .8, .33, .045), (OAR - .25, .34, .04), (OAR, .26, .03)]
        m.tube([(at(x), rz, ry, O) for x, rz, ry in blade], ['Wood', 'Blade', 'Blade', 'Wood'], 12, ref=(0, 0, 1))
        for k in range(3):
            x = OAR - 1.25 + .42 * k
            m.box(at(x) + Vector((0, 0, 0)), (.07, .12, .5 - .04 * k), 'Trim', O)

    # ---- hood, ring and mask ------------------------------------------------------------------------------------------------
    m.ellipsoid((0, -.24, 3.34), (.38, .4, .46), 'Coat', HD, 20, 12, keep=lambda d: d.y > -.5 or d.z > .74 or d.z < -.74)
    m.ellipsoid((0, -.25, 3.34), (.345, .365, .42), 'Ink', HD, 16, 10)
    m.tube([((0, -.04, 3.04), .3, .3, {'Head': .4, 'Chest': .6}), ((0, -.1, 3.2), .36, .36, HD)], 'CoatDark', 18, ref=(1, 0, 0), cap0=False, cap1=False)
    # A brim against the rain.
    m.tube([((0, -.27, 3.58), .47, .5, HD), ((0, -.27, 3.61), .43, .46, HD), ((0, -.24, 3.72), .24, .26, HD)], ['CoatDark', 'Coat'], 22, ref=(1, 0, 0), tip=((0, -.16, 3.88), HD))
    cz, cy = 3.33, -.7
    tri = [Vector((-.28, cy + .1, cz + .2)), Vector((0, cy - .02, cz + .25)), Vector((.28, cy + .1, cz + .2)), Vector((0, cy + .02, cz - .4))]
    ctr = m.vert(Vector((0, cy - .08, cz + .02)), HD)
    front = [m.vert(p, HD) for p in tri]
    for i in range(4):
        m.face([front[i], front[(i + 1) % 4], ctr], 'Mask', outward=(0, 0, cz))
    back = [m.vert(p + Vector((0, .05, 0)), HD) for p in tri]
    for i in range(4):
        m.face([front[i], front[(i + 1) % 4], back[(i + 1) % 4], back[i]], 'Gold', outward=(0, cy + .1, cz))
    for sx in (-1, 1):
        m.box((.11 * sx, cy - .015, cz + .08), (.1, .03, .032), 'Ink', HD, rot=Matrix.Rotation(-.24 * sx, 3, 'Y'))
        m.ellipsoid((.11 * sx, cy - .03, cz + .08), (.036, .012, .012), 'Glow', HD, 6, 4)
        # Two waves run down like tears.
        m.tube([((.11 * sx, cy - .035, cz), .012, .012, HD), ((.13 * sx, cy - .025, cz - .08), .012, .012, HD), ((.09 * sx, cy - .025, cz - .16), .012, .012, HD), ((.1 * sx, cy - .01, cz - .23), .01, .01, HD)], 'Blade', 5, ref=(0, 1, 0))
    m.tube([(Vector((.52 * math.cos(t), -.2, 3.4 + .52 * math.sin(t))), .038, .052, HD) for t in [TAU * k / 32 for k in range(33)]], 'Gold', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    for k in range(12):
        a = TAU * k / 12
        d = Vector((math.cos(a), 0, math.sin(a)))
        m.spike(Vector((0, -.2, 3.4)) + d * .55, d.cross(Vector((0, 1, 0))) * .04, Vector((0, .028, 0)), Vector((0, -.2, 3.4)) + d * (.7 if k % 3 == 0 else .62), 'Gold', HD)
    m.finalize(mats, rig.obj, col, sharp_angle=46)

    # ---- what the game takes away ---------------------------------------------------------------------------------------------
    for i in range(2):
        s = rk.MeshBuilder(f'FerryStrap{i}')
        z = 2.42 - .42 * i
        s.tube([((-.62, .4, z + .16), .07, .03, C), ((-.3, .66, z + .06), .075, .03, C), ((0, .72, z), .08, .035, C), ((.3, .66, z + .06), .075, .03, C), ((.62, .4, z + .16), .07, .03, C)], 'Rope', 8, ref=(0, 0, 1))
        s.ellipsoid((0, .79, z), (.16, .1, .14), 'Rope', C, 12, 8)
        for sx in (-1, 1):
            s.tube([((.05 * sx, .82, z - .06), .035, .035, C), ((.12 * sx, .86, z - .3), .032, .032, C), ((.09 * sx, .84, z - .52), .04, .04, C)], 'Rope', 6, ref=(1, 0, 0))
            s.ellipsoid((.3 * sx, .69, z + .06), (.05, .04, .1), 'Gold', C, 8, 6)
        s.finalize(mats, rig.obj, col, sharp_angle=40)
    for i in range(3):
        k = rk.MeshBuilder(f'FerryClasp{i}')
        z = 2.68 - .27 * i
        k.ellipsoid((0, -.56 + .03 * i, z), (.17, .07, .11), 'Gold', C, 16, 8)
        k.ellipsoid((0, -.62 + .03 * i, z), (.08, .04, .055), 'Blade', C, 10, 6)
        for sx in (-1, 1):
            k.box((.21 * sx, -.54 + .03 * i, z), (.14, .05, .1), 'Brass', C)
        k.finalize(mats, rig.obj, col, sharp_angle=40)

    # ---- clips ---------------------------------------------------------------------------------------------------------------------
    acts = rk.Actions()

    def sway(p, a, k=1.0):
        return add(p, {'SkirtF.pitch': 3 * k * math.sin(a), 'SkirtB.pitch': 4 * k * math.sin(a - .5), 'SkirtL.side': 3 * k * math.sin(a - .3), 'SkirtR.side': 3 * k * math.sin(a - .8), 'WebL.pitch': 7 * k * math.sin(a - .4), 'WebR.pitch': 7 * k * math.sin(a - .9)})
    # .side about Y: + lowers what points to his left (+X), - lowers what points to his right.
    STAND = {'Chest.pitch': 4, 'Head.pitch': 4, 'ArmL.side': 6, 'ArmR.side': -6, 'OarL.side': 16, 'OarR.side': -16, 'OarL.yaw': -14, 'OarR.yaw': 14}

    @acts.add('Idle', 72, loop=True)
    def idle(f):
        a = TAU * f / 72
        return sway(add(P(STAND), {'hips.z': .02 * math.sin(a), 'Chest.side': 2.2 * math.sin(a), 'Chest.pitch': 1.4 * math.sin(a - .4), 'Head.yaw': 5 * math.sin(a - 1), 'OarL.side': 2.5 * math.sin(a - .6), 'OarR.side': 2.5 * math.sin(a - .6)}), a, .8)

    def row(sx):
        """One oar goes up and back, and comes down across the front on frame 24. sx: +1 his left."""
        me, other = ('L', 'R') if sx > 0 else ('R', 'L')
        up = P(STAND, {'hips.z': -.06, 'Hips.yaw': 16 * sx, 'Chest.yaw': 34 * sx, 'Chest.side': -12 * sx, 'Chest.pitch': -8, 'Head.yaw': -38 * sx, f'Arm{me}.side': -52 * sx, f'Arm{me}.yaw': 24 * sx, f'Oar{me}.side': -26 * sx, f'Oar{me}.yaw': 20 * sx,
                       f'Arm{other}.side': -14 * sx, f'Oar{other}.side': -26 * sx, 'SkirtB.pitch': 8})
        dn = P(STAND, {'hips.z': -.3, 'Hips.yaw': -22 * sx, 'Chest.yaw': -46 * sx, 'Chest.side': 12 * sx, 'Chest.pitch': 24, 'Head.yaw': 40 * sx, 'Head.pitch': -14, f'Arm{me}.side': 14 * sx, f'Arm{me}.yaw': -34 * sx, f'Oar{me}.side': 20 * sx, f'Oar{me}.yaw': -14 * sx,
                       f'Arm{other}.side': -22 * sx, f'Oar{other}.side': -20 * sx, 'SkirtF.pitch': -18, 'SkirtB.pitch': 20, 'SkirtL.side': 6, 'SkirtR.side': -6})
        return lambda f: rk.sample([(0, idle(0), 'out'), (14, up), (19, P(up, Chest__pitch=-11), 'in'), (24, dn, 'out'), (30, P(dn, hips__z=-.24)), (40, idle(0))], f)
    acts.add('RowLeft', 40)(row(1))
    acts.add('RowRight', 40)(row(-1))

    RAISED = P(STAND, {'hips.z': .06, 'Hips.pitch': -4, 'Chest.pitch': -18, 'Head.pitch': -14, 'ArmL.side': -58, 'ArmR.side': 58, 'OarL.side': -22, 'OarR.side': 22, 'OarL.yaw': 8, 'OarR.yaw': -8, 'SkirtB.pitch': 10})

    @acts.add('Foam', 45)
    def foam(f):       # both oars go up, and the water with them
        p = rk.sample([(0, idle(0), 'out'), (26, RAISED), (45, P(RAISED, Chest__pitch=-22, hips__z=.09))], f)
        return add(p, {'Chest.yaw': 1.4 * smoothstep(20, 40, f) * math.sin(f * 1.8)})

    PUSH = P(STAND, {'hips.z': -.42, 'Hips.pitch': 12, 'Chest.pitch': 34, 'Head.pitch': -26, 'ArmL.side': 24, 'ArmR.side': -24, 'ArmL.yaw': -34, 'ArmR.yaw': 34, 'OarL.side': 10, 'OarR.side': -10, 'OarL.yaw': -34, 'OarR.yaw': 34, 'SkirtF.pitch': -26, 'SkirtB.pitch': 26, 'SkirtL.side': 8, 'SkirtR.side': -8})

    @acts.add('Flood', 40)
    def flood(f):      # and down
        return rk.sample([(0, foam(45), 'in'), (6, P(PUSH, hips__z=-.52), 'out'), (16, PUSH), (40, idle(0))], f)

    TAUT = P(STAND, {'hips.z': -.14, 'Hips.pitch': 4, 'Chest.pitch': -10, 'Head.pitch': -20, 'ArmL.side': -6, 'ArmR.side': 6, 'ArmL.yaw': 18, 'ArmR.yaw': -18, 'OarL.side': 4, 'OarR.side': -4, 'OarL.yaw': 26, 'OarR.yaw': -26, 'SkirtB.pitch': 14, 'SkirtF.pitch': -8})

    @acts.add('Strain', 54, loop=True)
    def strain(f):     # the harness pulls him back against the gates
        a = TAU * f / 54
        return sway(add(P(TAUT), {'Chest.pitch': 2.6 * math.sin(a) + .7 * math.sin(9 * a), 'Chest.yaw': 3 * math.sin(2 * a), 'Head.side': 6 * math.sin(a - .5), 'hips.z': .03 * math.sin(2 * a), 'ArmL.side': 2 * math.sin(7 * a), 'ArmR.side': 2 * math.sin(7 * a + 1)}), a, .8)

    AIR = P(STAND, {'hips.z': -.1, 'Hips.pitch': 16, 'Chest.pitch': 24, 'Head.pitch': -30, 'ArmL.side': -34, 'ArmR.side': 34, 'OarL.side': -8, 'OarR.side': 8, 'OarL.yaw': 40, 'OarR.yaw': -40, 'SkirtF.pitch': 20, 'SkirtB.pitch': 34, 'WebL.pitch': 40, 'WebR.pitch': 40})
    KNEEL = P(STAND, {'hips.z': -.98, 'Hips.pitch': 14, 'Chest.pitch': 40, 'Head.pitch': 22, 'ArmL.side': 40, 'ArmR.side': -40, 'ArmL.yaw': -24, 'ArmR.yaw': 24, 'OarL.side': -46, 'OarR.side': 46, 'OarL.yaw': 6, 'OarR.yaw': -6, 'SkirtF.pitch': -44, 'SkirtB.pitch': 40, 'SkirtL.side': 26, 'SkirtR.side': -26})

    @acts.add('Leap', 24)
    def leap(f):       # nothing holds him any more: he falls forward over the moat
        return rk.sample([(0, strain(0), 'out'), (10, AIR), (18, P(AIR, Chest__pitch=36)), (24, P(KNEEL, hips__z=-1.04))], f)

    @acts.add('Dumped', 60, loop=True)
    def dumped(f):     # on his knees, on both hands
        a = TAU * f / 60
        return add(P(KNEEL), {'Chest.pitch': 3 * math.sin(a), 'Head.pitch': 4 * math.sin(a - .7), 'hips.z': .02 * math.sin(a), 'Chest.side': 2 * math.sin(a - .3)})

    @acts.add('Flinch', 24)
    def flinch(f):     # a clasp breaks
        back = P(KNEEL, {'hips.z': -.8, 'Chest.pitch': -10, 'Head.pitch': -24, 'Chest.yaw': 14, 'ArmL.side': 6, 'ArmR.side': -6, 'OarL.side': 0, 'OarR.side': 0})
        return rk.sample([(0, dumped(0), 'out'), (6, back, 'out'), (14, P(back, Chest__pitch=-6)), (24, P(KNEEL, Chest__pitch=30))], f)

    @acts.add('Return', 30)
    def ret(f):        # up, and back over the water
        return rk.sample([(0, dumped(0), 'out'), (8, P(STAND, {'hips.z': -.4, 'Chest.pitch': 20})), (18, P(AIR, Chest__pitch=-6, Hips__pitch=-6)), (30, idle(0))], f)

    SLEEP = P(STAND, {'hips.z': -.55, 'Chest.pitch': 26, 'Head.pitch': 30, 'ArmL.side': 16, 'ArmR.side': -16, 'OarL.side': 10, 'OarR.side': -10, 'OarL.yaw': 8, 'OarR.yaw': -8, 'SkirtF.pitch': -26, 'SkirtB.pitch': 24, 'SkirtL.side': 16, 'SkirtR.side': -16})

    @acts.add('Sleep', 90, loop=True)
    def sleep(f):      # he hangs in his harness
        a = TAU * f / 90
        return add(P(SLEEP), {'Chest.pitch': 2 * math.sin(a), 'Head.pitch': 2.4 * math.sin(a - .7), 'hips.z': .014 * math.sin(a), 'Chest.side': 1.4 * math.sin(a - .3)})

    @acts.add('Rise', 60)
    def rise(f):
        look = P(SLEEP, {'Head.pitch': -12, 'Chest.pitch': 18})
        return rk.sample([(0, sleep(0)), (14, look), (24, P(look, hips__z=-.62)), (42, P(RAISED, Chest__pitch=-10)), (60, idle(0))], f)

    CALM = P(STAND, {'hips.z': -.04, 'Chest.pitch': 2, 'Head.pitch': 2, 'ArmL.side': 34, 'ArmR.side': -34, 'ArmL.yaw': -20, 'ArmR.yaw': 20, 'OarL.side': -120, 'OarR.side': 120, 'OarL.yaw': 0, 'OarR.yaw': 0})

    @acts.add('Release', 138)
    def release(f):    # he gets up without the harness, and lets both blades sink
        return rk.sample([(0, dumped(0), 'out'), (8, flinch(6), 'out'), (30, P(KNEEL, Chest__pitch=20, Head__pitch=0)), (62, P(CALM, hips__z=-.3, Chest__pitch=14)), (92, P(CALM, Head__pitch=-14)), (112, P(CALM, Head__yaw=26)), (138, tend(0))], f)

    @acts.add('Tend', 120, loop=True)
    def tend(f):       # for good
        a = TAU * f / 120
        return sway(add(P(CALM), {'hips.z': .014 * math.sin(a), 'Chest.pitch': 1.4 * math.sin(a), 'Head.yaw': 9 * math.sin(a - .4), 'Head.pitch': 2 * math.sin(2 * a)}), a, .4)

    finish('Ferryman', rig, acts, ortho=11.0, center_z=2.3)


build_ferryman()
print('Done')
