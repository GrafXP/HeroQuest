"""
HeroQuest - the warden of the Lighthouse for Blender 5.2 (uses rigkit.py and beastkit.py).

  Lamplighter   the second warden: a barefoot keeper whose head has become a lamp. The hood of glass, the wick and the
                three shutters are meshes of their own, so that the game can make the glass clear and let shutters fall.

Outputs
  assets/characters/lamplighter/lamplighter.glb   meshes + skin + clips (Y-up, faces +Z in Godot)
  art/previews/lamplighter/*.png                  contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_lighthouse_creatures.py -- --previews

The clip lengths and contact frames are constants in scripts/Lighthouse/Lamplighter.cs.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish, stride  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

HEAD = Vector((0, -.05, 3.02))        # the middle of the hood
HAND = Vector((-.86, -.5, 1.72))      # the right hand, around the pole


def build_lamplighter():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Coat': (.10, .19, .29), 'CoatDark': (.06, .11, .18), 'Lining': (.78, .36, .28), 'Trim': (.88, .92, .86), 'Brass': (.80, .54, .26), 'Gold': (.98, .74, .32), 'Iron': (.20, .25, .29),
                              'Skin': (.62, .45, .35), 'SkinDark': (.48, .33, .26), 'Wood': (.45, .29, .18), 'Rope': (.78, .68, .48), 'Glass': (.78, .92, .87), 'Ink': (.05, .06, .09), 'Glow': (1, .84, .52), 'Hair': (.86, .86, .80)},
                             metal={'Gold': .5, 'Brass': .4})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, 0, 1.5), (0, 0, 1.82), 'Root', True),
             ('Chest', (0, .02, 1.86), (0, -.02, 2.5), 'Hips', True),
             ('Head', (0, -.03, 2.62), (0, -.05, 3.3), 'Chest', True),
             ('CoatF', (0, -.2, 1.55), (0, -.42, .62), 'Hips', True),
             ('CoatB', (0, .22, 1.55), (0, .5, .5), 'Hips', True),
             ('CoatL', (.24, 0, 1.55), (.5, .02, .56), 'Hips', True),
             ('CoatR', (-.24, 0, 1.55), (-.5, .02, .56), 'Hips', True),
             ('Wick', tuple(HEAD + Vector((0, 0, -.2))), tuple(HEAD + Vector((0, 0, .25))), 'Head', True)]
    J = {}
    for s, sx in SIDES:
        t, k, a, toe = Vector((.17 * sx, 0, 1.46)), Vector((.2 * sx, -.07, .8)), Vector((.2 * sx, .03, .1)), Vector((.21 * sx, -.26, .03))
        bones += [(f'Thigh{s}', tuple(t), tuple(k), 'Hips', True), (f'Shin{s}', tuple(k), tuple(a), f'Thigh{s}', True), (f'Foot{s}', tuple(a), tuple(toe), f'Shin{s}', True)]
        sh, el = Vector((.36 * sx, 0, 2.38)), Vector((.66 * sx, .06, 1.96))
        ha = HAND.copy() if s == 'R' else Vector((.74, -.3, 1.6))
        J[s] = (t, k, a, toe, sh, el, ha)
        bones += [(f'Arm{s}', tuple(sh), tuple(el), 'Chest', True), (f'Fore{s}', tuple(el), tuple(ha), f'Arm{s}', True), (f'Hand{s}', tuple(ha), tuple(ha + (ha - el).normalized() * .18), f'Fore{s}', True)]
    bones += [('Pole', tuple(HAND), tuple(HAND + Vector((0, 0, .4))), 'HandR', True), ('Tip', (HAND.x, HAND.y, 4.05), (HAND.x, HAND.y, 4.3), 'Pole', True)]
    for i in range(3):
        bones.append((f'Shutter{i}', tuple(HEAD + Vector((0, 0, -.3))), tuple(HEAD + Vector((0, 0, 0))), 'Head', True))
    rig = BeastRig('Lamplighter', bones, col, {f'leg{s}': (f'Thigh{s}', f'Shin{s}', f'Foot{s}', (0, -1, 0)) for s, _ in SIDES})
    m = rk.MeshBuilder('LampBody')
    H, C, HD = {'Hips': 1}, {'Chest': 1}, {'Head': 1}

    # ---- legs: wet trousers rolled up to the knee, bare feet ------------------------------------------------------
    for s, sx in SIDES:
        t, k, a, toe = J[s][:4]
        T, S, F = {f'Thigh{s}': 1}, {f'Shin{s}': 1}, {f'Foot{s}': 1}
        KN = {f'Thigh{s}': .5, f'Shin{s}': .5}
        m.tube([(t, .15, .16, {'Hips': .4, f'Thigh{s}': .6}), (t.lerp(k, .5), .13, .14, T), (k, .115, .12, KN), (k.lerp(a, .16), .12, .125, S)], ['CoatDark'], 12, ref=(1, 0, 0))
        m.tube([(k.lerp(a, .13), .132, .138, S), (k.lerp(a, .2), .13, .135, S)], 'Trim', 12, ref=(1, 0, 0))
        m.tube([(k.lerp(a, .15), .09, .095, S), (k.lerp(a, .42), .085, .1, S), (k.lerp(a, .8), .05, .056, S), (a, .052, .06, {f'Shin{s}': .5, f'Foot{s}': .5})], 'Skin', 10, ref=(1, 0, 0))
        m.ellipsoid(a + Vector((0, .02, -.03)), (.06, .08, .065), 'Skin', F, 10, 7)
        m.tube([(a + Vector((0, .05, -.055)), .05, .035, F), (a + Vector((0, -.09, -.045)), .062, .042, F), (toe + Vector((0, .06, .012)), .075, .028, F)], 'Skin', 10, ref=(1, 0, 0))
        for i in range(5):
            m.ellipsoid(toe + Vector((sx * (-.052 + .027 * i), .025 + .008 * abs(i - 1), .005)), (.017, .036, .017), 'SkinDark' if i else 'Skin', F, 6, 5)

    # ---- the coat: a long skirt in four panels, buttons, a rope around the waist ---------------------------------------
    def skirt(p):
        k = 1 - smoothstep(1.0, 1.6, p.z)
        n = Vector((p.x, p.y, 0))
        n = n.normalized() if n.length > 1e-4 else Vector((0, -1, 0))
        w = {'Hips': 1 - k + .001}
        for b, d in (('CoatF', (0, -1)), ('CoatB', (0, 1)), ('CoatL', (1, 0)), ('CoatR', (-1, 0))):
            w[b] = k * max(0, n.x * d[0] + n.y * d[1]) ** 2 + 1e-4
        return w

    def hem(p, c, ang, i):
        q = c + (p - c) * (1 + .05 * min(1, i / 2) * math.cos(9 * ang) + .025 * min(1, i / 2) * math.cos(17 * ang + 1))
        if i == 5:
            q.z += .07 * math.cos(5 * ang + .6) + .04 * math.cos(11 * ang)
        return q
    rows = [(1.86, .31, .23), (1.66, .3, .24), (1.45, .34, .29), (1.15, .42, .38), (.86, .49, .46), (.6, .54, .52)]
    m.tube([((0, .012 * i, z), rx, ry, skirt) for i, (z, rx, ry) in enumerate(rows)], ['Coat', 'Coat', 'Coat', 'Coat', 'CoatDark'], 40, ref=(1, 0, 0), cap0=False, cap1=False, shape=hem)
    m.tube([((0, .012 * i, z + .01), rx * .95, ry * .95, skirt) for i, (z, rx, ry) in reversed(list(enumerate(rows)))], 'Lining', 40, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: hem(p, c, a, 5 - i))
    # Its front edge, open a little.
    for sx in (-1, 1):
        prev = None
        for j in range(8):
            z = 1.84 - j * .175
            y = -(.235 + .3 * max(0, (1.66 - z)) ** 1.1 * .9)
            w = C if z > 1.7 else skirt(Vector((0, -1, z)))
            a, b = m.vert((sx * (.03 + .025 * j), y - .03, z), w), m.vert((sx * (.1 + .03 * j), y - .015, z), w)
            if prev:
                m.face([prev[0], prev[1], b, a], 'Trim', outward=(0, 4, 1))
            prev = (a, b)
    for z, r in ((1.76, .315), (1.71, .32)):
        m.tube([(Vector((r * math.cos(t), r * .78 * math.sin(t) + .005, z + .01 * math.sin(9 * t))), .026, .026, H) for t in [TAU * k / 26 for k in range(27)]], 'Rope', 6, ref=(0, 0, 1), cap0=False, cap1=False)
    m.tube([((.12, -.25, 1.72), .024, .024, H), ((.15, -.33, 1.5), .024, .024, {'Hips': .4, 'CoatF': .6}), ((.14, -.37, 1.34), .036, .036, {'CoatF': 1})], 'Rope', 6, ref=(1, 0, 0))
    # A bunch of keys and an oil can at the belt.
    m.ellipsoid((.33, -.06, 1.6), (.08, .1, .1), 'Brass', H, 12, 8)
    m.tube([((.33, -.12, 1.64), .016, .016, H), ((.4, -.3, 1.72), .008, .008, H)], 'Brass', 6, ref=(1, 0, 0))

    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 1.68), ('Chest', 1.95)])
    m.tube([((0, 0, 1.66), .29, .22, torso), ((0, 0, 1.9), .3, .22, torso), ((0, 0, 2.2), .35, .24, torso), ((0, .01, 2.42), .33, .22, torso), ((0, .0, 2.54), .17, .15, torso)], 'Coat', 20, ref=(1, 0, 0))
    for i in range(4):
        for sx in (-1, 1):
            m.ellipsoid((.085 * sx, -.232 - .012 * i, 1.94 + .14 * i), (.026, .018, .026), 'Gold', C if i > 1 else torso, 8, 5)
    # A short cape over the shoulders, and the collar on which the hood turns.
    m.tube([((0, 0, 2.6), .17, .16, C), ((0, .01, 2.5), .33, .26, C), ((0, .02, 2.3), .47, .34, C), ((0, .03, 2.1), .52, .38, C)], ['Coat', 'Coat', 'CoatDark'], 28, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: c + (p - c) * (1 + .04 * min(1, i / 2) * math.cos(8 * a)))
    m.tube([((0, .03, 2.11), .525, .385, C), ((0, .03, 2.07), .53, .39, C)], 'Trim', 28, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: c + (p - c) * (1 + .04 * math.cos(8 * a)))
    for z, r, mat in ((2.56, .2, 'Brass'), (2.62, .25, 'Gold'), (2.68, .29, 'Brass')):
        m.tube([((0, -.03, z), r, r, {'Head': .4, 'Chest': .6}), ((0, -.03, z + .05), r, r, {'Head': .6, 'Chest': .4})], mat, 24, ref=(1, 0, 0))

    # ---- arms --------------------------------------------------------------------------------------------------------
    for s, sx in SIDES:
        sh, el, ha = J[s][4:]
        A, F, HN = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}
        E = {f'Arm{s}': .5, f'Fore{s}': .5}
        m.tube([(sh, .13, .13, {f'Arm{s}': .6, 'Chest': .4}), (sh.lerp(el, .5), .12, .12, A), (el, .11, .11, E)], 'Coat', 12, ref=(0, 1, 0))
        m.ellipsoid(el, (.112, .112, .112), 'Coat', E, 10, 7)
        m.tube([(el, .108, .108, F), (el.lerp(ha, .5), .115, .12, F), (el.lerp(ha, .74), .13, .14, F)], ['Coat', 'Coat'], 14, ref=(0, 0, 1), cap1=False)
        m.tube([(el.lerp(ha, .7), .136, .146, F), (el.lerp(ha, .8), .138, .148, F)], 'Trim', 14, ref=(0, 0, 1), cap0=False, cap1=False)
        m.tube([(el.lerp(ha, .66), .05, .05, F), (el.lerp(ha, .98), .042, .042, F)], 'Skin', 10, ref=(0, 0, 1))
        d = (ha - el).normalized()
        m.ellipsoid(ha + d * .04, (.062, .075, .07), 'Skin', HN, 10, 7)
        for k in range(4):
            if s == 'R':      # closed around the pole
                z = ha.z - .055 + .037 * k
                m.tube([((ha.x + .055, ha.y + .0, z), .019, .019, HN), ((ha.x + .02, ha.y - .06, z), .019, .019, HN), ((ha.x - .045, ha.y - .035, z), .018, .018, HN)], 'Skin', 6, ref=(0, 0, 1), tip=((ha.x - .05, ha.y + .01, z), HN))
            else:
                q = ha + d * .09 + Vector((.0, 0, 0)) + Vector((-.045 + .03 * k, 0, 0))
                m.tube([(q, .018, .018, HN), (q + d * .07 + Vector((0, -.012, 0)), .017, .017, HN)], 'Skin', 6, ref=(1, 0, 0), tip=(q + d * .13 + Vector((0, -.035, 0)), HN))

    # ---- the pole of a lamplighter: a hook, and a small flame that he carries from lamp to lamp ----------------------------
    Q, TP = {'Pole': 1}, {'Tip': 1}
    px, py = HAND.x, HAND.y
    m.tube([((px, py, .12), .03, .03, Q), ((px, py, 2.2), .034, .034, Q), ((px, py, 3.72), .026, .026, Q)], 'Wood', 10, ref=(1, 0, 0))
    for z in (.1, 1.42, 2.02, 3.0, 3.62):
        m.tube([((px, py, z), .044, .044, Q), ((px, py, z + .09), .044, .044, Q)], 'Brass', 10, ref=(1, 0, 0))
    m.tube([((px, py, 3.7), .05, .05, TP), ((px, py, 3.84), .1, .1, TP), ((px, py, 3.9), .105, .105, TP)], 'Brass', 12, ref=(1, 0, 0))
    m.ellipsoid((px, py, 4.03), (.06, .06, .15), 'Glow', TP, 10, 8)
    m.tube([(Vector((px, py - .02 - .17 * math.sin(t), 3.7 - .02 + .17 * (1 - math.cos(t)))), .02, .02, TP) for t in [math.pi * k / 9 for k in range(9)]], 'Iron', 6, ref=(1, 0, 0))

    # ---- under the hood there is still a face -----------------------------------------------------------------------------
    fc = HEAD + Vector((0, .02, -.04))
    m.ellipsoid(fc, (.145, .165, .2), 'Skin', HD, 16, 12)
    m.ellipsoid(fc + Vector((0, .035, .05)), (.158, .165, .18), 'Hair', HD, 16, 10, keep=lambda d: d.y > .1 or d.z > .55)
    m.spike(fc + Vector((0, -.15, .0)), (.022, 0, 0), (0, 0, .045), fc + Vector((0, -.215, -.03)), 'SkinDark', HD)
    for sx in (-1, 1):
        m.box(fc + Vector((.058 * sx, -.152, .035)), (.05, .02, .012), 'Ink', HD, rot=Matrix.Rotation(-.16 * sx, 3, 'Y'))
        m.box(fc + Vector((.06 * sx, -.15, .075)), (.066, .026, .016), 'Hair', HD, rot=Matrix.Rotation(.2 * sx, 3, 'Y'))
    m.box(fc + Vector((0, -.15, -.085)), (.07, .02, .012), 'SkinDark', HD)
    m.tube([(fc + Vector((0, -.09, -.1)), .1, .07, HD), (fc + Vector((0, -.12, -.2)), .075, .05, HD)], 'Hair', 10, ref=(1, 0, 0), tip=(fc + Vector((0, -.13, -.33)), HD))
    m.finalize(mats, rig.obj, col, sharp_angle=46)

    # ---- the hood of glass, with its frame ---------------------------------------------------------------------------------
    h = rk.MeshBuilder('LampHood')
    c = HEAD
    prof = [(-.32, .25), (-.26, .34), (-.06, .385), (.14, .36), (.3, .28), (.36, .2)]
    h.tube([(c + Vector((0, 0, z)), r, r, HD) for z, r in prof], 'Glass', 24, ref=(1, 0, 0), cap0=False, cap1=False)
    for z, r, mat in ((-.33, .29, 'Brass'), (.34, .235, 'Gold')):
        h.tube([(c + Vector((0, 0, z)), r, r, HD), (c + Vector((0, 0, z + .05)), r, r, HD)], mat, 24, ref=(1, 0, 0))
    h.tube([(c + Vector((0, 0, .39)), .26, .26, HD), (c + Vector((0, 0, .47)), .2, .2, HD), (c + Vector((0, 0, .58)), .07, .07, HD)], ['Brass', 'Iron'], 20, ref=(1, 0, 0), tip=(c + Vector((0, 0, .78)), HD))
    for k in range(6):
        a = TAU * (k + .5) / 6
        d = Vector((math.cos(a), math.sin(a), 0))
        h.tube([(c + d * (r + .012) + Vector((0, 0, z)), .015, .015, HD) for z, r in prof], 'Brass', 5, ref=(0, 0, 1))
    h.finalize(mats, rig.obj, col, sharp_angle=40)

    # ---- the wick -----------------------------------------------------------------------------------------------------------
    w = rk.MeshBuilder('LampWick')
    W = {'Wick': 1}
    w.tube([(c + Vector((0, -.2, -.22)), .035, .035, W), (c + Vector((0, -.2, -.1)), .06, .06, W), (c + Vector((0, -.2, .02)), .05, .05, W)], 'Glow', 10, ref=(1, 0, 0), tip=(c + Vector((0, -.2, .2)), W))
    w.finalize(mats, rig.obj, col, sharp_angle=40)

    # ---- three shutters around the hood, like the blades of a camera ---------------------------------------------------------
    for i in range(3):
        b = rk.MeshBuilder(f'LampShutter{i}')
        SH = {f'Shutter{i}': 1}
        mid = -math.pi / 2 + TAU * i / 3
        n, rows = 9, []
        for z, r, half in ((-.3, .33, .9), (-.08, .43, 1.0), (.14, .41, .84), (.27, .34, .5)):
            rows.append([b.vert(c + Vector((math.cos(mid + half * (2 * k / n - 1)) * r, math.sin(mid + half * (2 * k / n - 1)) * r, z + .05 * math.cos(math.pi * (2 * k / n - 1)))), SH) for k in range(n + 1)])
        for j in range(3):
            for k in range(n):
                q = [rows[j][k], rows[j][k + 1], rows[j + 1][k + 1], rows[j + 1][k]]
                b.face(q, 'Brass' if (j + k) % 2 else 'Gold' if j == 2 else 'Brass', outward=c)
                b.face([b.vert(b.v[x] + (c - b.v[x]) * .035, SH) for x in q], 'Iron', outward=c * 1 + (Vector(b.v[q[0]]) - c) * 9)
        for sx in (-1, 1):
            a = mid + sx * .8
            b.ellipsoid(c + Vector((math.cos(a) * .37, math.sin(a) * .37, -.29)), (.04, .04, .04), 'Gold', SH, 8, 6)
        d = Vector((math.cos(mid), math.sin(mid), 0))
        b.tube([(c + d * .36 + Vector((0, 0, -.32)), .03, .03, SH), (c + d * .44 + Vector((0, 0, -.05)), .024, .024, SH), (c + d * .42 + Vector((0, 0, .16)), .02, .02, SH)], 'Gold', 6, ref=(0, 0, 1))
        b.finalize(mats, rig.obj, col, sharp_angle=40)

    # ---- clips -------------------------------------------------------------------------------------------------------------------
    acts = rk.Actions()

    def cloth(p, a, k=1.0):
        return add(p, {'CoatF.pitch': 2.4 * k * math.sin(a), 'CoatB.pitch': 3.4 * k * math.sin(a - .5), 'CoatL.side': 2.4 * k * math.sin(a - .3), 'CoatR.side': 2.4 * k * math.sin(a - .8), 'Wick.side': 7 * k * math.sin(2 * a), 'Wick.pitch': 5 * k * math.sin(3 * a)})
    # The pole stands upright beside him: what the arm does, the hand takes back.
    STAND = {'Chest.pitch': 5, 'Head.pitch': 5, 'hips.z': -.05, 'legL.y': -.09, 'legR.y': .09, 'legL.x': .04, 'legR.x': -.04, 'ArmL.side': -4, 'HandR.pitch': -5}

    @acts.add('Idle', 72, loop=True)
    def idle(f):
        a = TAU * f / 72
        return add(P(STAND), {'hips.z': .014 * math.sin(a), 'Chest.pitch': 1.2 * math.sin(a), 'Head.yaw': 7 * math.sin(a - .6), 'Head.side': 2.5 * math.sin(a), 'ArmL.pitch': 2 * math.sin(a - .4), 'HandR.pitch': -1.2 * math.sin(a), 'CoatF.pitch': 1.6 * math.sin(a), 'CoatB.pitch': 2.4 * math.sin(a - .5), 'Wick.side': 6 * math.sin(2 * a), 'Wick.pitch': 5 * math.sin(3 * a)})

    @acts.add('Walk', 36, loop=True)
    def walk(f):       # slow and even, as on a wet floor. Authored at 2.1 m/s
        u = f / 36
        a = TAU * u
        p = P({'Chest.pitch': 7, 'Head.pitch': 2, 'hips.z': -.08 + .025 * math.cos(2 * a), 'Hips.yaw': 6 * math.cos(a), 'Chest.yaw': -9 * math.cos(a), 'Head.yaw': 3 * math.cos(a), 'Hips.side': 2.5 * math.sin(a), 'ArmL.pitch': -24 * math.cos(a), 'ForeL.pitch': -10 - 8 * math.cos(a), 'ArmR.pitch': 7 * math.cos(a), 'HandR.pitch': -7 - 7 * math.cos(a)})
        stride(p, 'legL', u, .56, 2.1 * 1.2, .13, -20)
        stride(p, 'legR', u + .5, .56, 2.1 * 1.2, .13, -20)
        return add(cloth(p, a, 1.6), {'CoatL.pitch': 9 * math.cos(a), 'CoatR.pitch': -9 * math.cos(a), 'CoatB.pitch': 9, 'CoatF.pitch': -9})

    UP = P(STAND, {'Chest.pitch': -8, 'Chest.yaw': -14, 'Head.pitch': 2, 'Head.yaw': 12, 'hips.z': -.02, 'ArmR.pitch': -38, 'ArmR.side': 14, 'ForeR.pitch': -12, 'HandR.pitch': 62, 'ArmL.side': -26, 'ArmL.pitch': -20, 'ForeL.pitch': -24, 'legL.y': -.16, 'legR.y': .16, 'CoatB.pitch': 6})

    @acts.add('Glint', 24)
    def glint(f):      # the pole goes up, the flame gathers
        p = rk.sample([(0, idle(0), 'out'), (13, UP), (24, P(UP, Chest__pitch=-10, HandR__pitch=66))], f)
        return add(p, {'Tip.side': 5 * smoothstep(8, 20, f) * math.sin(f * 1.9)})

    def flick(k):
        return P(STAND, {'Chest.pitch': 13, 'Chest.yaw': 16 + k, 'Head.pitch': -5, 'Head.yaw': -12, 'hips.z': -.12, 'ArmR.pitch': -58, 'ForeR.pitch': -14, 'HandR.pitch': 122, 'ArmL.side': -34, 'ArmL.pitch': 14, 'legL.y': -.3, 'legR.y': .18, 'CoatB.pitch': 14, 'CoatF.pitch': -10})

    @acts.add('Dart', 34)
    def dart(f):       # two flicks of the pole, on frames 5 and 19
        return rk.sample([(0, glint(24), 'in'), (5, flick(0), 'out'), (12, P(UP, Chest__yaw=-6)), (15, P(UP, Chest__yaw=-8), 'in'), (19, flick(6), 'out'), (34, idle(0))], f)

    LOW = P(STAND, {'hips.z': -.46, 'Hips.pitch': 8, 'Chest.pitch': 22, 'Head.pitch': -22, 'legL.y': -.42, 'legR.y': .34, 'legL.x': .1, 'legR.x': -.12, 'ArmR.pitch': -34, 'ArmR.side': 8, 'ForeR.pitch': -30, 'HandR.pitch': 118, 'ArmL.pitch': -46, 'ArmL.side': 22, 'ForeL.pitch': -40, 'CoatF.pitch': -26, 'CoatB.pitch': 24, 'CoatL.side': -10, 'CoatR.side': 10})

    @acts.add('Band', 34)
    def band(f):       # down on one knee, the pole held out flat
        return rk.sample([(0, idle(0), 'out'), (16, LOW), (22, P(LOW, hips__z=-.5)), (34, LOW)], f)

    @acts.add('Sweep', 24, loop=True)
    def sweep(f):      # the game turns the whole figure
        a = TAU * f / 24
        return add(P(LOW), {'hips.z': .012 * math.sin(2 * a), 'CoatB.side': 12, 'CoatB.pitch': 6 * math.sin(3 * a), 'CoatL.side': 6 * math.sin(3 * a), 'Tip.side': 3 * math.sin(4 * a), 'Chest.yaw': 2 * math.sin(a)})

    BLIND = P(STAND, {'hips.z': -.16, 'Hips.pitch': -4, 'Chest.pitch': -14, 'Head.pitch': -12, 'legL.y': -.2, 'legR.y': .24, 'legL.x': .1, 'legR.x': -.1, 'ArmL.pitch': -118, 'ArmL.side': 24, 'ForeL.pitch': -44, 'ForeL.side': 26, 'ArmR.pitch': 16, 'ArmR.side': 16, 'HandR.pitch': -34, 'HandR.side': -12, 'CoatB.pitch': 14})

    @acts.add('Clear', 60, loop=True)
    def clear(f):      # the light goes straight through him. One arm comes up before the glass
        a = TAU * f / 60
        return cloth(add(P(BLIND), {'Chest.pitch': 2.4 * math.sin(a), 'Chest.side': 3 * math.sin(a - .5), 'Head.side': 6 * math.sin(a), 'Head.yaw': 8 * math.sin(a - 1), 'hips.z': .02 * math.sin(2 * a), 'ArmL.pitch': 3 * math.sin(2 * a)}), a, 1.2)

    @acts.add('Flinch', 26)
    def flinch(f):     # a shutter breaks off: the head is thrown back
        back = P(BLIND, {'hips.z': -.26, 'hips.y': .2, 'Chest.pitch': -24, 'Head.pitch': -30, 'Head.yaw': 20, 'Chest.yaw': 18})
        return rk.sample([(0, clear(0), 'out'), (5, back, 'out'), (13, P(STAND, {'hips.z': -.34, 'Chest.pitch': 26, 'Head.pitch': 20, 'legL.y': -.3, 'legR.y': .3})), (26, idle(0))], f)

    KNEEL = P(STAND, {'hips.z': -.72, 'Hips.pitch': 6, 'Chest.pitch': 24, 'Head.pitch': 30, 'legL.y': -.28, 'legR.y': .5, 'legR.toe': 46, 'legL.x': .06, 'ArmL.pitch': -34, 'ForeL.pitch': -30, 'ArmR.pitch': -26, 'HandR.pitch': -4, 'ForeR.pitch': 4, 'CoatF.pitch': -34, 'CoatB.pitch': 30, 'CoatL.side': -12, 'CoatR.side': 12})

    @acts.add('Sleep', 90, loop=True)
    def sleep(f):      # on one knee, leaning on the pole
        a = TAU * f / 90
        return add(P(KNEEL), {'Chest.pitch': 1.6 * math.sin(a), 'Head.pitch': 2 * math.sin(a - .6), 'hips.z': .01 * math.sin(a), 'Wick.side': 4 * math.sin(2 * a)})

    @acts.add('Rise', 60)
    def rise(f):
        look = P(KNEEL, {'Head.pitch': -10, 'Chest.pitch': 14})
        return rk.sample([(0, sleep(0)), (14, look), (24, P(look, hips__z=-.76)), (42, P(STAND, {'hips.z': .02, 'Chest.pitch': -4, 'Head.pitch': -8})), (60, idle(0))], f)

    # He takes the hood by its rim and lifts it off. It has gone by frame 45.
    OFF = P(STAND, {'hips.z': -.06, 'Chest.pitch': -2, 'Head.pitch': 14, 'ArmL.pitch': -122, 'ArmL.side': 16, 'ForeL.pitch': -56, 'ForeL.side': 34})
    LOOK = P(STAND, {'Chest.pitch': -2, 'Head.pitch': -12, 'ArmL.pitch': -8, 'hips.z': -.02})

    @acts.add('Release', 138)
    def release(f):
        return rk.sample([(0, clear(0), 'out'), (6, P(BLIND, hips__z=-.3, Chest__pitch=-22, Head__pitch=-26), 'out'), (26, OFF), (44, P(OFF, Head__pitch=6, ArmL__pitch=-132)), (66, P(LOOK, ArmL__pitch=-60, ForeL__pitch=-30)), (92, LOOK), (116, P(LOOK, Head__yaw=28)), (138, tend(0))], f)

    @acts.add('Tend', 120, loop=True)
    def tend(f):       # for good
        a = TAU * f / 120
        return add(P(LOOK), {'Head.pitch': 3 * math.sin(a), 'Head.yaw': 9 * math.sin(a), 'Chest.pitch': 1.2 * math.sin(a - .4), 'hips.z': .01 * math.sin(a), 'ArmL.pitch': 2 * math.sin(a - .5), 'CoatB.pitch': 2 * math.sin(a - .6)})

    finish('Lamplighter', rig, acts, ortho=5.2, center_z=2.0)


build_lamplighter()
print('Done')
