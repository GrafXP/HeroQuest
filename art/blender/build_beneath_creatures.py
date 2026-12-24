"""
HeroQuest - the thing beneath the land for Blender 5.2 (uses rigkit.py and beastkit.py).

  Borrower   what five wardens have held down for so long that it has learnt five ways to hold on. A robe of dark water
             without feet, a head without a face: where the eyes would be it has two footprints. Its hands are as large
             as a man, and through the palm of the right one there is a hole. Parts that the game takes away are meshes
             of their own: two sleeves of stone, a fan of mirrors, a hood of copper, and the iron on its left hand.

Outputs
  assets/characters/borrower/borrower.glb   meshes + skin + clips (Y-up, faces +Z in Godot)
  art/previews/borrower/*.png               contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_beneath_creatures.py -- --previews

The clip lengths and contact frames are constants in scripts/Beneath/Borrower.cs.
"""
import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Vector  # noqa: E402

HOLE = 1.0      # metres from the wrist to the middle of the hole
random.seed(6)


def build_borrower():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Shade': (.115, .095, .20), 'ShadeLight': (.21, .175, .35), 'ShadeRim': (.40, .34, .66), 'Night': (.035, .03, .07), 'Teal': (.21, .71, .65), 'Leaf': (.56, .75, .27), 'Amber': (.91, .58, .23), 'Red': (.82, .28, .23),
                              'Robe': (.54, .45, .91), 'Stone': (.60, .57, .66), 'StoneDark': (.40, .37, .47), 'Iron': (.33, .33, .39), 'IronLight': (.52, .52, .6), 'Silver': (.80, .87, .92), 'Copper': (.74, .43, .24), 'Gold': (.98, .74, .32), 'Glow': (.72, .64, 1.)},
                             metal={'Iron': .35, 'IronLight': .4, 'Silver': .5, 'Copper': .4, 'Gold': .5})
    five = ['Teal', 'Leaf', 'Amber', 'Red', 'Robe']
    bones = [('Root', (0, 0, 0), (0, 0, .4), None, False),
             ('Hips', (0, 0, 1.7), (0, 0, 2.3), 'Root', True),
             ('Chest', (0, .04, 2.5), (0, -.02, 3.9), 'Hips', True),
             ('Head', (0, -.14, 4.15), (0, -.3, 5.0), 'Chest', True),
             ('Fan', (0, -.95, 3.0), (0, -1.0, 4.2), 'Chest', True),
             ('HemF', (0, -.4, 1.6), (0, -.75, .1), 'Hips', True), ('HemB', (0, .4, 1.6), (0, .9, .1), 'Hips', True)]
    J = {}
    for s, sx in SIDES:
        a, b, c = Vector((1.02 * sx, .04, 3.72)), Vector((1.95 * sx, .34, 2.5)), Vector((1.75 * sx, -.75, 1.5))
        J[s] = (a, b, c)
        bones += [(f'Arm{s}', tuple(a), tuple(b), 'Chest', True), (f'Fore{s}', tuple(b), tuple(c), f'Arm{s}', True), (f'Hand{s}', tuple(c), tuple(c + Vector((0, -.5, 0))), f'Fore{s}', True),
                  (f'Fing{s}', tuple(c + Vector((0, -1.62, 0))), tuple(c + Vector((0, -2.4, 0))), f'Hand{s}', True), (f'Thumb{s}', tuple(c + Vector((-.6 * sx, -.6, 0))), tuple(c + Vector((-1.2 * sx, -1.1, 0))), f'Hand{s}', True)]
    # The hands are placed like feet: they stay where they lie, whatever the body does.
    rig = BeastRig('Borrower', bones, col, {f'hand{s}': (f'Arm{s}', f'Fore{s}', f'Hand{s}', (sx * .9, .5, -.2)) for s, sx in SIDES})
    m = rk.MeshBuilder('BorrowerBody')
    H, C, HD = {'Hips': 1}, {'Chest': 1}, {'Head': 1}

    def folds(amount, n):
        return lambda p, c, ang, i: c + (p - c) * (1 + amount * math.cos(n * ang + i * .5) + amount * .5 * math.cos((2 * n - 1) * ang + 1 - i * .8))

    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 2.0), ('Chest', 2.8)])

    def skirt(p):
        k = 1 - smoothstep(.5, 1.7, p.z)
        w = {'Hips': 1 - k * .8 + .001}
        w['HemF' if p.y < 0 else 'HemB'] = k * .8 * min(1, abs(p.y) * 1.6) + 1e-4
        return w
    # ---- a robe that is water: shoulders like a yoke, no feet, and a hem that runs out over the floor --------------------------
    m.tube([((0, .0, 1.9), .6, .5, torso), ((0, .02, 2.5), .62, .5, torso), ((0, .04, 3.1), .82, .58, torso), ((0, .04, 3.6), 1.06, .6, torso), ((0, .0, 3.95), .82, .5, torso), ((0, -.05, 4.2), .34, .32, torso)],
           ['Shade', 'Shade', 'Shade', 'ShadeLight', 'ShadeLight'], 30, ref=(1, 0, 0), shape=folds(.035, 9))
    m.tube([((0, .0, 2.05), .61, .51, skirt), ((0, .02, 1.5), .78, .7, skirt), ((0, .05, .9), 1.02, .95, skirt), ((0, .08, .35), 1.32, 1.24, skirt), ((0, .1, .08), 1.62, 1.5, skirt)], ['Shade', 'Shade', 'Shade', 'ShadeLight'], 42, ref=(1, 0, 0), cap0=False, cap1=False,
           shape=folds(.06, 11))
    for k in range(26):
        a = TAU * k / 26 + random.uniform(-.08, .08)
        d = Vector((math.cos(a), math.sin(a), 0))
        far = random.uniform(1.7, 2.9)
        w = skirt(Vector((d.x, d.y, .1)))
        p0, p1, p2 = d * 1.35 + Vector((0, .1, .2)), d * (1.35 + far) * .55 + Vector((0, .1, .09)), d * far + Vector((0, .1, .03))
        m.tube([(p0, .17, .13, w), (p1, .11, .06, w), (p2, .05, .03, w)], 'Shade' if k % 3 else 'ShadeLight', 7, ref=(0, 0, 1), tip=(p2 + d * .3 + Vector((0, 0, -.02)), w))
    # What five wardens have wound around it: five bands, each in the colour of one of them, slack and torn.
    for k, name in enumerate(five):
        z0, turn = 2.15 + .3 * k, k * 1.3
        ring = []
        for i in range(27):
            a = TAU * i / 24 + turn
            z = z0 + .16 * math.sin(a + k)
            rx, ry = (.7 + .06 * k + (.12 if k > 2 else 0)), (.6 + .02 * k)
            p = Vector((math.cos(a) * rx, math.sin(a) * ry + .02, z))
            ring.append((p, .045, .085, torso(p)))
        m.tube(ring, name, 6, ref=(0, 0, 1))
        end = ring[-1][0]
        m.tube([(end, .045, .08, torso(end)), (end + Vector((.02, .05, -.4)), .04, .07, H), (end + Vector((-.06, .08, -.85)), .03, .05, H)], name, 6, ref=(1, 0, 0))
    # ---- the head: a hood without cloth, and in it no face but two soles --------------------------------------------------------
    m.tube([((0, -.06, 4.05), .36, .34, {'Chest': .6, 'Head': .4}), ((0, -.13, 4.35), .3, .3, HD)], 'Shade', 16, ref=(1, 0, 0), cap0=False, cap1=False)
    m.ellipsoid((0, -.17, 4.72), (.5, .54, .62), 'ShadeLight', HD, 26, 18, keep=lambda d: d.y > -.62 or d.z > .82 or d.z < -.86)
    m.ellipsoid((0, -.13, 4.7), (.45, .48, .56), 'Night', HD, 22, 14)
    rim = [(Vector((.41 * math.cos(t), -.17 - .42 + .06 * abs(math.cos(t)), 4.7 + .52 * math.sin(t))), .05, .06, HD) for t in [TAU * k / 28 for k in range(29)]]
    m.tube(rim, 'ShadeRim', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    for sx in (-1, 1):
        m.ellipsoid((.155 * sx, -.585, 4.82), (.085, .03, .135), 'Glow', HD, 14, 8)
        m.ellipsoid((.145 * sx, -.6, 4.56), (.062, .028, .07), 'Glow', HD, 12, 7)
        m.box((.15 * sx, -.6, 4.67), (.07, .03, .12), 'Glow', HD)
    for k in range(7):      # drops that run off the back of its head
        a = math.pi * (k + .5) / 7
        p = Vector((.44 * math.cos(a), .18 + .1 * math.sin(a), 4.72 + .3 * math.sin(a)))
        m.tube([(p, .1, .1, HD), (p + Vector((.05 * math.cos(a), .32, -.12)), .06, .06, HD)], 'ShadeLight', 7, ref=(1, 0, 0), tip=(p + Vector((.08 * math.cos(a), .62, -.42)), HD))
    # ---- arms like ropes, and the hands ---------------------------------------------------------------------------------------------
    for s, sx in SIDES:
        a, b, c = J[s]
        A, F, HN, FN, TH = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}, {f'Fing{s}': 1}, {f'Thumb{s}': 1}
        E = {f'Arm{s}': .5, f'Fore{s}': .5}
        m.ellipsoid(a + Vector((-.04 * sx, 0, .02)), (.42, .4, .38), 'ShadeLight', {f'Arm{s}': .6, 'Chest': .4}, 18, 12)
        m.tube([(a, .3, .3, A), (a.lerp(b, .45), .24, .25, A), (a.lerp(b, .85), .19, .2, A), (b, .19, .19, E)], ['ShadeLight', 'Shade', 'Shade'], 16, ref=(0, 1, 0))
        m.ellipsoid(b, (.2, .2, .2), 'Shade', E, 12, 8)
        m.tube([(b, .19, .19, E), (b.lerp(c, .4), .25, .25, F), (b.lerp(c, .85), .2, .2, F), (c, .24, .22, {f'Fore{s}': .5, f'Hand{s}': .5})], ['Shade', 'Shade', 'ShadeLight'], 16, ref=(0, 1, 0))
        for k in range(5):   # shreds of the sleeve
            t = .2 + .14 * k
            p = b.lerp(c, t)
            m.tube([(p + Vector((0, .05, -.2)), .07, .07, F), (p + Vector((.05 * math.sin(k), .1, -.5)), .045, .045, F)], 'Shade', 6, ref=(1, 0, 0), tip=(p + Vector((.08 * math.cos(k * 2), .16, -.72 - .1 * (k % 2))), F))

        def at(x, y, z=0.):
            return c + Vector((x * sx, y, z))
        if s == 'R':
            # The ring that is left of its palm, with a rim that glows faintly.
            for k in range(26):
                t0, t1 = TAU * k / 26, TAU * (k + 1) / 26
                p0, p1 = at(.86 * math.sin(t0), -HOLE - .84 * math.cos(t0)), at(.86 * math.sin(t1), -HOLE - .84 * math.cos(t1))
                m.tube([(p0, .17, .2, HN), (p1, .17, .2, HN)], 'ShadeLight', 9, ref=(0, 0, 1), cap0=False, cap1=False)
            for k in range(26):
                t0, t1 = TAU * k / 26, TAU * (k + 1) / 26
                m.tube([(at(.69 * math.sin(t0), -HOLE - .67 * math.cos(t0), -.05), .03, .03, HN), (at(.69 * math.sin(t1), -HOLE - .67 * math.cos(t1), -.05), .03, .03, HN)], 'Glow', 5, ref=(0, 0, 1), cap0=False, cap1=False)
            m.tube([(at(0, .02), .24, .22, HN), (at(0, -.2), .4, .22, HN)], 'ShadeLight', 14, ref=(1, 0, 0))
        else:
            m.ellipsoid(at(0, -HOLE + .02), (.84, .98, .24), 'ShadeLight', HN, 22, 12)
            m.tube([(at(0, .02), .24, .22, HN), (at(0, -.4), .5, .24, HN)], 'ShadeLight', 14, ref=(1, 0, 0))
        for k in range(4):
            x = -.6 + .4 * k
            y0, l = -1.72 + .1 * abs(k - 1.4), (.92, 1.14, 1.08, .8)[k]
            p0, p1, p2 = at(x * .95, y0), at(x * 1.08, y0 - l * .55, .07), at(x * 1.14, y0 - l, -.02)
            m.tube([(p0, .19, .17, {f'Hand{s}': .5, f'Fing{s}': .5}), (p1, .155, .145, FN), (p2, .11, .1, FN)], ['ShadeLight', 'Shade'], 10, ref=(1, 0, 0), tip=(p2 + Vector((0, -.2, -.07)), FN))
            ring = p0.lerp(p1, .5)
            m.tube([(ring + Vector((0, .05, 0)), .2, .185, FN), (ring - Vector((0, .05, 0)), .2, .185, FN)], five[k], 12, ref=(1, 0, 0), cap0=False, cap1=False)
        t0, t1, t2 = at(-.62, -.55), at(-1.08, -.95, .04), at(-1.24, -1.42, 0)
        m.tube([(t0, .2, .18, {f'Hand{s}': .5, f'Thumb{s}': .5}), (t1, .165, .15, TH), (t2, .11, .1, TH)], ['ShadeLight', 'Shade'], 10, ref=(0, 0, 1), tip=(t2 + Vector((-.04 * sx, -.18, -.04)), TH))
        q = t0.lerp(t1, .6)
        m.tube([(q + Vector((.05 * sx, .05, 0)), .2, .18, TH), (q - Vector((.05 * sx, .05, 0)), .2, .18, TH)], five[4], 12, ref=(0, 0, 1), cap0=False, cap1=False)
    m.finalize(mats, rig.obj, col, sharp_angle=50)

    # ---- what the game takes away ------------------------------------------------------------------------------------------------------
    for i, (s, sx) in enumerate(SIDES):      # a sleeve of stone, like the slabs that the Bearer carries
        k = rk.MeshBuilder(f'BorrowerSleeve{i}')
        a, b, c = J[s]
        F = {f'Fore{s}': 1}
        for j in range(4):
            t = .16 + .19 * j
            k.tube([(b.lerp(c, t), .36 + .02 * j, .36 + .02 * j, F), (b.lerp(c, t + .175), .39 + .02 * j, .39 + .02 * j, F)], 'Stone' if j % 2 == 0 else 'StoneDark', 8, ref=(0, 1, 0))
        k.tube([(b.lerp(c, .9), .47, .47, F), (b.lerp(c, .97), .47, .47, F)], 'Gold', 8, ref=(0, 1, 0))
        k.finalize(mats, rig.obj, col, sharp_angle=30)
    k = rk.MeshBuilder('BorrowerFan')
    FA = {'Fan': 1}
    foot = Vector((0, -1.02, 3.0))
    for j in range(9):      # nine blades of silver, spread like the lashes of an eye
        t0, t1 = math.pi * (j + .06) / 9, math.pi * (j + .94) / 9
        y = -.035 * (j % 2)
        p = [foot + Vector((math.cos(t0) * .22, y, math.sin(t0) * .22)), foot + Vector((math.cos(t0) * 1.5, y, math.sin(t0) * 1.5)), foot + Vector((math.cos(t1) * 1.5, y, math.sin(t1) * 1.5)), foot + Vector((math.cos(t1) * .22, y, math.sin(t1) * .22))]
        # A blade is a thin wedge, so that it can be seen from both sides.
        mid = sum(p, Vector()) / 4
        for back in (0, 1):
            tip = mid + Vector((0, .05 if back else -.05, 0))
            for a_, b_ in ((0, 1), (1, 2), (2, 3), (3, 0)):
                k.face([k.vert(p[a_], FA), k.vert(p[b_], FA), k.vert(tip, FA)], 'Silver', outward=tuple(mid + Vector((0, -5 if back else 5, 0))))
        k.tube([(p[0], .025, .025, FA), (p[1], .025, .025, FA)], 'Gold', 5, ref=(0, 1, 0))
        k.tube([(p[1], .03, .03, FA), (p[2], .03, .03, FA)], 'Gold', 5, ref=(0, 1, 0))
    k.ellipsoid(foot, (.2, .1, .2), 'Gold', FA, 14, 8)
    k.tube([(foot, .07, .07, FA), (foot + Vector((0, 0, -.6)), .06, .06, FA)], 'Copper', 8, ref=(1, 0, 0))
    k.finalize(mats, rig.obj, col, sharp_angle=30)
    k = rk.MeshBuilder('BorrowerHood')      # a lamp under a hood, on its breast, where a heart would be
    lamp = Vector((0, -.72, 3.42))
    k.ellipsoid(lamp, (.24, .16, .26), 'Glow', C, 16, 10)
    k.tube([(lamp + Vector((.34 * math.cos(t), -.02, .36 * math.sin(t))), .05, .07, C) for t in [TAU * j / 22 for j in range(23)]], 'Copper', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    k.ellipsoid(lamp + Vector((0, .02, .1)), (.37, .3, .36), 'Copper', C, 18, 10, keep=lambda d: d.z > .35)
    for j in range(3):
        a = -math.pi / 2 + (j - 1) * .8
        k.tube([(lamp + Vector((.34 * math.cos(a), -.05, .36 * math.sin(a))), .03, .03, C), (lamp + Vector((0, -.2, 0)), .02, .02, C)], 'Copper', 5, ref=(0, 1, 0))
    k.finalize(mats, rig.obj, col, sharp_angle=40)
    k = rk.MeshBuilder('BorrowerIron')      # a left hand of iron, cast around its own
    c = J['L'][2]
    HN, FN = {'HandL': 1}, {'FingL': 1}
    k.ellipsoid(c + Vector((0, -HOLE + .02, 0)), (.93, 1.06, .33), 'Iron', HN, 20, 12)
    k.tube([(c + Vector((0, .3, .04)), .42, .4, {'ForeL': 1}), (c + Vector((0, -.05, 0)), .36, .34, HN), (c + Vector((0, -.45, 0)), .58, .33, HN)], ['IronLight', 'Iron'], 14, ref=(1, 0, 0))
    for j in range(4):
        x = -.6 + .4 * j
        y0, l = -1.72 + .1 * abs(j - 1.4), (.92, 1.14, 1.08, .8)[j]
        p0, p1, p2 = c + Vector((x * .95, y0, 0)), c + Vector((x * 1.08, y0 - l * .55, .07)), c + Vector((x * 1.14, y0 - l - .1, -.02))
        k.tube([(p0, .25, .23, {'HandL': .5, 'FingL': .5}), (p1, .215, .2, FN), (p2, .17, .16, FN)], ['Iron', 'IronLight'], 10, ref=(1, 0, 0), tip=(p2 + Vector((0, -.14, -.05)), FN))
    k.finalize(mats, rig.obj, col, sharp_angle=36)

    # ---- clips -----------------------------------------------------------------------------------------------------------------------------
    acts = rk.Actions()

    def hands(l=(0, 0, 0), r=(0, 0, 0), toe=(0, 0), free=0., curl=(0, 0)):
        return {'handL.x': l[0], 'handL.y': l[1], 'handL.z': l[2], 'handR.x': r[0], 'handR.y': r[1], 'handR.z': r[2], 'handL.toe': toe[0], 'handR.toe': toe[1], 'handL.free': free, 'handR.free': free,
                'FingL.pitch': curl[0], 'FingR.pitch': curl[1]}
    # At rest the wrists hang at 1.5 m. Positive curl closes the fingers downwards.
    STAND = P({'Chest.pitch': 5, 'Head.pitch': 4}, hands((.1, .1, .5), (-.1, .1, .5), toe=(24, 24), free=1., curl=(26, 26)))

    @acts.add('Idle', 84, loop=True)
    def idle(f):
        a = TAU * f / 84
        return add(P(STAND), {'hips.z': .06 * math.sin(a), 'Chest.pitch': 2.4 * math.sin(a - .4), 'Chest.yaw': 3 * math.sin(a), 'Head.yaw': 7 * math.sin(a - .8), 'Head.side': 3 * math.sin(a), 'handL.z': .1 * math.sin(a - .9), 'handR.z': .1 * math.sin(a - 1.4),
                              'FingL.pitch': 8 * math.sin(a - 1.5), 'FingR.pitch': 8 * math.sin(a - 2), 'HemF.pitch': 4 * math.sin(a), 'HemB.pitch': 4 * math.sin(a - .7)})

    LOW = P({'hips.z': -5.4, 'Chest.pitch': 20, 'Head.pitch': 20}, hands((0, 0, -5.), (0, 0, -5.), (0, 0), 0.))

    @acts.add('Rise', 96)
    def rise(f):       # two hands come out of the floor first, take hold of it, and pull the rest up
        grab = P({'hips.z': -4.2, 'Chest.pitch': 24, 'Head.pitch': 10}, hands((.3, .1, -1.24), (-.3, .1, -1.24), (0, 0), 0., (24, 24)))
        half = P({'hips.z': -1.6, 'Chest.pitch': 34, 'Head.pitch': -16}, hands((.4, .1, -1.24), (-.4, .1, -1.24), (0, 0), 0., (24, 24)))
        tall = P(STAND, {'hips.z': .2, 'Chest.pitch': -12, 'Head.pitch': -14}, hands((1.0, .1, 1.3), (-1.0, .1, 1.3), (-20, -20), 0., (-14, -14)))
        return rk.sample([(0, LOW, 'out'), (22, grab, 'smooth'), (34, P(grab, hands((.3, .1, -1.2), (-.3, .1, -1.2), (0, 0), 0., (40, 40)))), (58, half), (76, tall, 'smooth'), (84, tall), (96, idle(0))], f)

    CROUCH = P({'hips.z': -.9, 'Chest.pitch': 34, 'Head.pitch': -22}, hands((.2, .3, -1.2), (-.2, .3, -1.2), (0, 0), 0., (10, 10)))

    @acts.add('Leap', 24)
    def leap(f):       # it ducks into the floor and is gone upwards; from frame 14 on it flies
        up = P({'hips.z': 1.2, 'Chest.pitch': -8, 'Head.pitch': 20}, hands((-.6, .6, -.4), (.6, .6, -.4), (70, 70), 1., (30, 30)))
        return rk.sample([(0, idle(0), 'out'), (11, CROUCH, 'in'), (17, up, 'out'), (24, P(up, hips__z=1.6))], f)

    @acts.add('Land', 36)
    def land(f):       # both hands first, on frame 4
        fall = P({'hips.z': 1.0, 'Chest.pitch': 28, 'Head.pitch': -10}, hands((-.2, -.3, 1.4), (.2, -.3, 1.4), (-10, -10), 0., (-10, -10)))
        flat = P({'hips.z': -1.1, 'Chest.pitch': 46, 'Head.pitch': -34}, hands((.3, -.2, -1.26), (-.3, -.2, -1.26), (0, 0), 0., (4, 4)))
        return rk.sample([(0, fall, 'in'), (4, flat, 'out'), (14, P(flat, hips__z=-.95)), (36, idle(0))], f)

    STUCK = P({'hips.z': -1.0, 'Chest.pitch': 40, 'Head.pitch': -34}, hands((.3, -.1, -1.26), (-.3, -.1, -1.26), (0, 0), 0., (16, 16)))

    @acts.add('Stuck', 40, loop=True)
    def stuck(f):      # its sleeves hold it to the plate, and it pulls
        a = TAU * f / 40
        return add(P(STUCK), {'hips.z': .14 * math.sin(a), 'Chest.pitch': 7 * math.sin(a), 'Chest.yaw': 8 * math.sin(a * 2), 'Head.yaw': 14 * math.sin(a), 'Head.pitch': 6 * math.sin(a * 2)})

    @acts.add('Swipe', 44)
    def swipe(f):      # one hand comes loose for a moment and sweeps over the floor, on frame 24
        back = P(STUCK, {'Chest.yaw': 34, 'handR.x': -1.4, 'handR.y': 1.1, 'handR.z': .1, 'handR.toe': 20})
        over = P(STUCK, {'Chest.yaw': -34, 'handR.x': 2.6, 'handR.y': -1.3, 'handR.z': -.75, 'handR.toe': 6, 'FingR.pitch': 30})
        return rk.sample([(0, stuck(0), 'out'), (15, back), (20, P(back, Chest__yaw=38), 'in'), (26, over, 'out'), (32, over), (44, stuck(0))], f)

    @acts.add('Flinch', 38)
    def flinch(f):     # a sleeve breaks
        back = P({'hips.z': .1, 'Chest.pitch': -26, 'Head.pitch': -26, 'Chest.yaw': 14}, hands((.9, .8, .8), (-.9, .8, .8), (60, 60), 0., (-20, -20)))
        return rk.sample([(0, stuck(0), 'out'), (6, back, 'out'), (18, P(back, Chest__pitch=-14)), (38, idle(0))], f)

    FAN = P({'hips.z': -.95, 'Chest.pitch': 10, 'Head.pitch': 0, 'Chest.yaw': 0}, hands((.25, -.5, -1.26), (1.65, .1, .5), (0, 40), 0., (8, 60)))

    @acts.add('Fan', 90, loop=True)
    def fan(f):        # it kneels, one hand on the floor, the fan before its breast
        a = TAU * f / 90
        return add(P(FAN), {'hips.z': .04 * math.sin(a), 'Chest.pitch': 2 * math.sin(a), 'Fan.side': 5 * math.sin(a * 2), 'Head.yaw': 5 * math.sin(a - .5), 'handR.z': .04 * math.sin(a * 2)})

    @acts.add('Dazzled', 34)
    def dazzled(f):    # the lamp on its breast goes out
        back = P(FAN, {'Chest.pitch': -20, 'Head.pitch': 30, 'hips.z': -.8, 'handR.z': 1.1, 'Fan.pitch': -24})
        return rk.sample([(0, fan(0), 'out'), (6, back, 'out'), (16, P(back, Chest__pitch=-10)), (34, fan(0))], f)

    @acts.add('Pinned', 44, loop=True)
    def pinned(f):     # its left hand lies under a spout, and does not come away
        a = TAU * f / 44
        return add(P(FAN, {'Chest.side': -8}), {'Chest.yaw': 8 * math.sin(a), 'Chest.pitch': 5 * math.sin(a * 2), 'hips.x': .08 * math.sin(a * 2), 'Head.yaw': -16 + 6 * math.sin(a), 'Fan.side': 8 * math.sin(a)})

    @acts.add('Tear', 70)
    def tear(f):       # it pulls and pulls, and on frame 44 it is free, with an iron hand
        pull = P(FAN, {'Chest.pitch': -12, 'Chest.yaw': -24, 'Chest.side': -16, 'hips.z': -.4, 'Head.pitch': -10})
        free = P({'hips.z': .15, 'Chest.pitch': -16, 'Chest.yaw': 20, 'Head.pitch': -20}, hands((.8, -.2, 2.2), (-.5, .4, .2), (-60, 40), 0., (30, 20)))
        return rk.sample([(0, pinned(0), 'out'), (12, pull), (20, P(pull, hips__z=-.55)), (32, pull), (40, P(pull, hips__z=-.3), 'in'), (47, free, 'out'), (56, free), (70, loom(0))], f)

    LOOM = P({'hips.z': .25, 'Chest.pitch': 12, 'Head.pitch': 14}, hands((.5, -.4, .5), (-.5, -.4, .5), (30, 30), 0., (30, 30)))

    @acts.add('Loom', 84, loop=True)
    def loom(f):       # as tall as it gets. It copies whoever stands before it, a beat late
        a = TAU * f / 84
        return add(P(LOOM), {'hips.z': .07 * math.sin(a), 'hips.x': .12 * math.sin(a), 'Chest.pitch': 2 * math.sin(a - .4), 'Chest.side': 3 * math.sin(a), 'Head.yaw': 6 * math.sin(a - .7), 'handL.z': .14 * math.sin(a - .8), 'handR.z': .14 * math.sin(a - 1.6)})

    @acts.add('Grab', 48)
    def grab(f):       # it raises its hand, and closes it on frame 30
        up = P(LOOM, {'handR.x': .1, 'handR.y': -.5, 'handR.z': 2.4, 'handR.toe': -30, 'FingR.pitch': -20, 'ThumbR.yaw': 14, 'Chest.pitch': -4, 'Chest.yaw': -8})
        shut = P(LOOM, {'handR.x': .3, 'handR.y': -.9, 'handR.z': .7, 'handR.toe': 26, 'FingR.pitch': 96, 'ThumbR.yaw': -20, 'Chest.pitch': 22, 'Chest.yaw': 6})
        return rk.sample([(0, loom(0), 'out'), (14, up), (25, P(up, handR__z=2.6), 'in'), (31, shut, 'out'), (38, shut), (48, loom(0))], f)

    # The right hand upright before it, the palm towards whoever looks for the way out.
    HOLD = P({'hips.z': -.55, 'hips.y': -.5, 'Chest.pitch': 30, 'Chest.yaw': 16, 'Head.pitch': -14}, hands((.5, .2, .2), (1.75, -1.75, -.55), (30, -90), 0., (30, 4)))

    @acts.add('Hold', 60, loop=True)
    def hold(f):       # the whole weight of it lies on that hand. The palm does not move
        a = TAU * f / 60
        return add(P(HOLD), {'hips.z': .05 * math.sin(a), 'Chest.pitch': 3 * math.sin(a), 'Head.side': 6 * math.sin(a - .5), 'handL.z': .1 * math.sin(a), 'FingR.pitch': 4 * math.sin(a * 2)})

    @acts.add('Slam', 30)
    def slam(f):       # it has seen a weight there, and puts its hand on it, on frame 12
        up = P(HOLD, {'handR.z': 1.8, 'handR.y': -1.0, 'Chest.pitch': 0, 'hips.z': 0, 'FingR.pitch': -20})
        return rk.sample([(0, loom(0), 'out'), (7, up, 'in'), (12, HOLD, 'out'), (30, hold(0))], f)

    @acts.add('Close', 170)
    def close(f):      # the hand closes around its own shadow; then it gets lighter, and goes down where it came from
        fist = P(HOLD, {'FingR.pitch': 104, 'ThumbR.yaw': -26, 'Chest.pitch': 20, 'Head.pitch': 10})
        look = P(fist, {'Chest.pitch': 40, 'Head.pitch': 30, 'handR.z': -.4, 'handR.toe': -60, 'hips.z': -.8})
        bow = P(look, {'Chest.pitch': 56, 'Head.pitch': 40, 'hips.z': -2.0, 'handR.z': -1.2, 'handR.toe': 0, 'handL.z': -1.2, 'handL.toe': 0, 'FingR.pitch': 60})
        gone = P(bow, {'hips.z': -5.6, 'handR.z': -4.6, 'handL.z': -4.6})
        return rk.sample([(0, hold(0), 'out'), (9, fist, 'out'), (34, P(fist, Head__pitch=16)), (72, look), (112, bow), (126, bow), (170, gone)], f)

    # Where the middle of the hole is while it holds: the game puts the last ring there.
    q, loc = rig.to_bones(P(HOLD))
    D, HP = rig.fk(q, loc)
    print('HOLE', tuple(round(v, 3) for v in HP['HandR'] + D['HandR'] @ Vector((0, -HOLE, 0))), 'WRIST', tuple(round(v, 3) for v in HP['HandR']))
    q, loc = rig.to_bones(P(FAN))
    D, HP = rig.fk(q, loc)
    print('LEFT HAND', tuple(round(v, 3) for v in HP['HandL'] + D['HandL'] @ Vector((0, -HOLE, 0))))
    finish('Borrower', rig, acts, ortho=9.5, center_z=2.6)


build_borrower()
print('Done')
