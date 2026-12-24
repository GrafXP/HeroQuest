"""
HeroQuest - the warden of the Forge in the Snow for Blender 5.2 (uses rigkit.py and beastkit.py).

  Smith   the fifth warden: a short robe under a leather apron, bare arms, a visor pushed up, and a hammer as long as a
          man with a hole through its head. The three iron collars on the haft are meshes of their own, so that the game
          can let them drop.

Outputs
  assets/characters/smith/smith.glb   meshes + skin + clips (Y-up, faces +Z in Godot)
  art/previews/smith/*.png            contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_forge_creatures.py -- --previews

The clip lengths and contact frames are constants in scripts/Forge/Smith.cs.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

HAFT = 2.5     # metres of haft, from the hand's place near its end to the head


def build_smith():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Robe': (.42, .36, .74), 'RobeDark': (.25, .21, .47), 'Hem': (.86, .80, .66), 'Hide': (.45, .29, .19), 'HideDark': (.27, .17, .12), 'Gold': (.98, .74, .32), 'Brass': (.78, .50, .24), 'Iron': (.27, .26, .31),
                              'IronLight': (.48, .47, .53), 'Wood': (.50, .34, .20), 'Mask': (.95, .90, .76), 'Ink': (.06, .05, .08), 'Skin': (.42, .28, .22), 'SkinDark': (.31, .20, .16), 'Hair': (.80, .78, .76), 'Glow': (1., .62, .22), 'Soot': (.12, .10, .12)},
                             metal={'Gold': .5, 'Brass': .4, 'Iron': .35, 'IronLight': .4})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, 0, 1.35), (0, 0, 1.75), 'Root', True),
             ('Chest', (0, .02, 1.8), (0, -.02, 2.7), 'Hips', True),
             ('Head', (0, -.12, 2.8), (0, -.22, 3.3), 'Chest', True),
             ('Visor', (0, -.2, 3.3), (0, -.55, 3.42), 'Head', True),
             ('Apron', (0, -.42, 1.4), (0, -.62, .4), 'Hips', True),
             ('SkirtB', (0, .36, 1.35), (0, .7, .12), 'Hips', True)]
    J, K = {}, {}
    for s, sx in SIDES:
        a, b, c = Vector((.66 * sx, 0, 2.56)), Vector((1.0 * sx, .06, 1.98)), Vector((1.02 * sx, -.4, 1.56))
        h, k, f = Vector((.27 * sx, 0, 1.3)), Vector((.33 * sx, -.05, .72)), Vector((.34 * sx, .04, .12))
        J[s], K[s] = (a, b, c), (h, k, f)
        bones += [(f'Arm{s}', tuple(a), tuple(b), 'Chest', True), (f'Fore{s}', tuple(b), tuple(c), f'Arm{s}', True), (f'Hand{s}', tuple(c), tuple(c + (c - b).normalized() * .22), f'Fore{s}', True),
                  (f'Leg{s}', tuple(h), tuple(k), 'Hips', True), (f'Shin{s}', tuple(k), tuple(f), f'Leg{s}', True), (f'Foot{s}', tuple(f), tuple(f + Vector((0, -.34, -.06))), f'Shin{s}', True)]
    cR = J['R'][2]
    # The hammer stands upright in his right hand: its head up, its butt near the floor.
    bones += [('Hammer', tuple(cR + Vector((0, -.06, 0))), tuple(cR + Vector((0, -.06, .5))), 'HandR', True)]
    rig = BeastRig('Smith', bones, col, {})
    m = rk.MeshBuilder('SmithBody')
    H, C, HD, V_, AP = {'Hips': 1}, {'Chest': 1}, {'Head': 1}, {'Visor': 1}, {'Apron': 1}

    def folds(amount, n):
        return lambda p, c, ang, i: c + (p - c) * (1 + amount * math.cos(n * ang) + amount * .5 * math.cos((2 * n - 1) * ang + 1))

    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 1.55), ('Chest', 2.0)])
    # ---- a broad body in a short robe ----------------------------------------------------------------------------------
    m.tube([((0, .02, 1.5), .5, .4, torso), ((0, .03, 1.85), .55, .44, torso), ((0, .03, 2.25), .68, .5, torso), ((0, .02, 2.56), .7, .46, torso), ((0, -.02, 2.78), .4, .34, torso)], ['Robe'] * 4, 24, ref=(1, 0, 0), shape=folds(.02, 6))

    def skirt(p):
        k = 1 - smoothstep(.62, 1.3, p.z)
        back = max(0, p.y) * 2
        w = {'Hips': 1 - k * .75 + .001, 'SkirtB': k * min(1, back) * .75 + 1e-4}
        w['LegL' if p.x > 0 else 'LegR'] = k * .75 * (1 - min(1, back)) + 1e-4
        return w
    m.tube([((0, .02, 1.62), .52, .42, skirt), ((0, .03, 1.2), .64, .56, skirt), ((0, .05, .74), .76, .68, skirt)], ['Robe', 'RobeDark'], 36, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.05, 9))
    m.tube([((0, .05, .76), .775, .695, skirt), ((0, .05, .68), .785, .705, skirt)], 'Hem', 36, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.05, 9))
    # Trousers of hide, boots with iron caps.
    for s, sx in SIDES:
        h, k, f = K[s]
        L, S, F = {f'Leg{s}': 1}, {f'Shin{s}': 1}, {f'Foot{s}': 1}
        m.tube([(h, .25, .27, L), (h.lerp(k, .6), .21, .23, L), (k, .18, .19, {f'Leg{s}': .5, f'Shin{s}': .5})], 'HideDark', 14, ref=(1, 0, 0))
        m.tube([(k, .18, .19, {f'Leg{s}': .5, f'Shin{s}': .5}), (k.lerp(f, .4), .19, .21, S), (f + Vector((0, 0, .1)), .15, .17, S)], ['HideDark', 'Hide'], 14, ref=(1, 0, 0))
        m.tube([(k.lerp(f, .32), .215, .235, S), (k.lerp(f, .44), .215, .235, S)], 'Brass', 14, ref=(1, 0, 0), cap0=False, cap1=False)
        m.ellipsoid(f + Vector((0, -.1, -.02)), (.17, .3, .13), 'Hide', F, 14, 8)
        m.ellipsoid(f + Vector((0, -.27, -.03)), (.165, .17, .12), 'Iron', F, 12, 8)
        m.box(f + Vector((0, -.08, -.1)), (.3, .56, .06), 'Soot', F)
    # ---- the apron ---------------------------------------------------------------------------------------------------------
    rows = []
    for j in range(9):
        z = 2.5 - j * .235
        half = .36 if j < 4 else .36 + .3 * min(1, (j - 3) / 3)
        w = C if j < 3 else {'Chest': .4, 'Hips': .6} if j == 3 else {'Hips': 1} if j == 4 else {'Hips': max(.001, 1 - (j - 4) / 3), 'Apron': min(1, (j - 4) / 3)}
        row = []
        for i in range(7):
            u = i / 6 * 2 - 1
            y = -.53 + .2 * u * u - (.04 * j if j > 4 else 0) - .02 * math.cos(3 * u)
            row.append(m.vert(Vector((half * u, y - (.03 if j < 4 else .1), z)), w))
        rows.append(row)
    for j in range(8):
        for i in range(6):
            q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
            m.face(q, 'Hide' if j < 7 else 'HideDark', outward=(0, -9, 2))
            m.face([m.vert(m.v[k_] + Vector((0, .02, 0)), m.w[k_]) for k_ in q], 'HideDark', outward=(0, 9, 2))
    for sx in (-1, 1):
        m.tube([((.34 * sx, -.46, 2.48), .045, .02, C), ((.36 * sx, -.2, 2.76), .045, .02, C), ((.22 * sx, .3, 2.72), .045, .02, C), ((0, .5, 2.3), .045, .02, C), ((-.3 * sx, .42, 1.8), .045, .02, torso)], 'HideDark', 8, ref=(1, 0, 0))
        m.ellipsoid((.33 * sx, -.5, 2.46), (.05, .03, .05), 'Gold', C, 10, 6)
    # A belt with tongs, a small hammer and a pouch; on the breast a round plate with the sign.
    m.tube([((0, .02, 1.66), .56, .5, H), ((0, .02, 1.54), .57, .51, H)], 'HideDark', 26, ref=(1, 0, 0), cap0=False, cap1=False)
    m.box((0, -.55, 1.6), (.2, .06, .16), 'Brass', H)
    m.box((.5, -.2, 1.42), (.16, .2, .26), 'Hide', H)
    m.tube([((-.52, -.16, 1.62), .03, .03, H), ((-.6, -.2, 1.1), .03, .03, H)], 'IronLight', 6, ref=(1, 0, 0))
    m.tube([((-.52, -.24, 1.62), .03, .03, H), ((-.62, -.14, 1.1), .03, .03, H)], 'IronLight', 6, ref=(1, 0, 0))
    m.ellipsoid((0, -.6, 2.22), (.19, .03, .19), 'Gold', C, 20, 6)
    m.ellipsoid((0, -.62, 2.22), (.15, .025, .15), 'Ink', C, 18, 6)
    m.box((0, -.645, 2.24), (.025, .012, .2), 'Mask', C)
    m.spike((0, -.645, 2.15), Vector((.05, 0, 0)), Vector((0, .01, 0)), (0, -.645, 2.07), 'Mask', C)
    # ---- bare arms, gloves of hide -----------------------------------------------------------------------------------------
    for s, sx in SIDES:
        a, b, c = J[s]
        A, F, HN = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}
        E = {f'Arm{s}': .5, f'Fore{s}': .5}
        m.ellipsoid(a + Vector((-.02 * sx, 0, .02)), (.3, .29, .27), 'Robe', {f'Arm{s}': .6, 'Chest': .4}, 16, 10)
        m.tube([(a.lerp(b, .22), .25, .26, A), (a.lerp(b, .36), .27, .28, A)], 'Hem', 16, ref=(0, 1, 0), cap0=False)
        m.tube([(a.lerp(b, .15), .19, .2, A), (a.lerp(b, .5), .215, .235, A), (b, .16, .17, E)], 'Skin', 14, ref=(0, 1, 0))
        m.ellipsoid(b, (.165, .17, .165), 'Skin', E, 12, 8)
        m.tube([(b, .16, .17, F), (b.lerp(c, .35), .185, .19, F), (b.lerp(c, .8), .125, .13, F), (c, .115, .12, F)], ['Skin', 'Hide', 'Hide'], 14, ref=(0, 1, 0))
        m.tube([(b.lerp(c, .4), .205, .21, F), (b.lerp(c, .5), .2, .205, F)], 'Brass', 14, ref=(0, 1, 0), cap0=False, cap1=False)
        m.ellipsoid(c + (c - b).normalized() * .07, (.14, .15, .14), 'Hide', HN, 12, 8)
        for k in range(4):
            x = c.x + (-.09 + .06 * k)
            m.tube([((x, c.y - .12, c.z + .05), .036, .036, HN), ((x, c.y - .22, c.z), .036, .036, HN), ((x, c.y - .19, c.z - .1), .034, .034, HN)], 'HideDark', 6, ref=(1, 0, 0), tip=((x, c.y - .1, c.z - .12), HN))
    # ---- a face at last: hood thrown back, beard, the visor pushed up ----------------------------------------------------------
    m.tube([((0, -.02, 2.74), .2, .2, {'Chest': .6, 'Head': .4}), ((0, -.08, 2.95), .17, .18, HD)], 'SkinDark', 14, ref=(1, 0, 0), cap0=False, cap1=False)
    m.ellipsoid((0, -.17, 3.13), (.25, .27, .32), 'Skin', HD, 20, 14)
    m.ellipsoid((0, -.41, 3.1), (.045, .07, .08), 'Skin', HD, 10, 7)
    for sx in (-1, 1):
        m.ellipsoid((.1 * sx, -.4, 3.18), (.045, .03, .03), 'Mask', HD, 10, 6)
        m.ellipsoid((.1 * sx, -.425, 3.178), (.02, .014, .022), 'Ink', HD, 8, 6)
        m.box((.105 * sx, -.415, 3.245), (.12, .05, .03), 'Hair', HD, rot=Matrix.Rotation(.12 * sx, 3, 'Y'))
        m.ellipsoid((.25 * sx, -.15, 3.12), (.04, .06, .08), 'Skin', HD, 8, 6)
    # The beard, short and singed at its end.
    for k in range(9):
        u = k / 8 * 2 - 1
        top = Vector((.2 * u, -.36 + .14 * u * u, 2.99))
        m.tube([(top, .06, .06, HD), (top + Vector((0, -.05, -.12)), .055, .055, HD), (top + Vector((-.03 * u, -.05, -.24 + .06 * abs(u))), .03, .03, HD)], ['Hair', 'Hair'], 7, ref=(1, 0, 0))
    m.ellipsoid((0, -.02, 3.2), (.29, .29, .31), 'RobeDark', HD, 20, 12, keep=lambda d: d.y > -.15 or d.z > .62)
    m.tube([((0, .1, 2.86), .34, .3, C), ((0, .16, 2.72), .46, .36, C), ((0, .14, 2.6), .56, .42, C)], ['Robe', 'RobeDark'], 24, ref=(1, 0, 0), cap0=False, cap1=False, shape=folds(.05, 7))
    # The ring that all wardens wear stands behind his head.
    m.tube([(Vector((.42 * math.cos(t), .1, 3.2 + .42 * math.sin(t))), .03, .045, HD) for t in [TAU * k / 30 for k in range(31)]], 'Gold', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    for k in range(10):
        a = TAU * k / 10
        d = Vector((math.cos(a), 0, math.sin(a)))
        m.spike(Vector((0, .1, 3.2)) + d * .45, d.cross(Vector((0, 1, 0))) * .035, Vector((0, .025, 0)), Vector((0, .1, 3.2)) + d * (.58 if k % 2 == 0 else .52), 'Gold', HD)
    # The visor: the mask of the wardens, turned up over his forehead.
    tri = [Vector((-.24, -.36, 3.42)), Vector((.24, -.36, 3.42)), Vector((0, -.86, 3.6))]
    ctr = m.vert(Vector((0, -.5, 3.55)), V_)
    front = [m.vert(p, V_) for p in tri]
    for i in range(3):
        m.face([front[i], front[(i + 1) % 3], ctr], 'Mask', outward=(0, -.5, 9))
    back = [m.vert(p + Vector((0, .02, -.05)), V_) for p in tri]
    m.face(back, 'Soot', outward=(0, -.5, -9))
    for i in range(3):
        m.face([front[i], front[(i + 1) % 3], back[(i + 1) % 3], back[i]], 'Gold', outward=tuple((tri[i] + tri[(i + 1) % 3]) * .9 - Vector((0, 0, 1))))
    for sx in (-1, 1):
        m.tube([((.24 * sx, -.36, 3.4), .03, .03, V_), ((.29 * sx, -.16, 3.22), .035, .035, HD)], 'Brass', 7, ref=(1, 0, 0))
        m.ellipsoid((.29 * sx, -.15, 3.2), (.04, .06, .06), 'Gold', HD, 9, 6)

    # ---- the hammer ---------------------------------------------------------------------------------------------------------------
    HM = {'Hammer': 1}
    q = cR + Vector((0, -.06, 0))

    def at(z):
        return q + Vector((0, 0, z))
    m.tube([(at(-1.1), .055, .055, HM), (at(0), .06, .06, HM), (at(HAFT - .8), .055, .055, HM)], 'Wood', 10, ref=(1, 0, 0))
    m.tube([(at(-1.24), .05, .05, HM), (at(-1.06), .085, .085, HM)], 'IronLight', 10, ref=(1, 0, 0), tip=((at(-1.34)), HM))
    for z in (-.34, .3):
        m.tube([(at(z), .072, .072, HM), (at(z + .22), .072, .072, HM)], 'HideDark', 10, ref=(1, 0, 0))
    # Its head lies across, along Y: a square face in front, a wedge behind, and between them a hole one can look through.
    top = HAFT - .45
    ring_r = .3
    for k in range(20):
        a, b = TAU * k / 20, TAU * (k + 1) / 20
        pa, pb = Vector((0, ring_r * math.cos(a), ring_r * math.sin(a))), Vector((0, ring_r * math.cos(b), ring_r * math.sin(b)))
        m.tube([(at(top) + pa, .1, .19, HM), (at(top) + pb, .1, .19, HM)], 'Iron', 8, ref=(1, 0, 0), cap0=False, cap1=False)
    m.box(at(top) + Vector((0, -.64, 0)), (.52, .56, .58), 'Iron', HM)
    m.box(at(top) + Vector((0, -.94, 0)), (.58, .08, .64), 'IronLight', HM)
    m.tube([(at(top) + Vector((0, .34, 0)), .24, .28, HM), (at(top) + Vector((0, .62, 0)), .2, .24, HM), (at(top) + Vector((0, .98, 0)), .22, .06, HM)], ['Iron', 'IronLight'], 4, ref=(1, 0, 0))
    for sx in (-1, 1):
        m.ellipsoid(at(top) + Vector((.27 * sx, -.64, 0)), (.03, .13, .13), 'Gold', HM, 14, 6)
    m.tube([(at(top - .46), .11, .11, HM), (at(top - .3), .13, .13, HM)], 'Brass', 10, ref=(1, 0, 0))
    m.finalize(mats, rig.obj, col, sharp_angle=44)

    for i in range(3):
        k = rk.MeshBuilder(f'SmithCollar{i}')
        z = .74 + .24 * i
        k.tube([(at(z), .13, .13, HM), (at(z + .05), .17, .17, HM), (at(z + .13), .17, .17, HM), (at(z + .18), .13, .13, HM)], 'IronLight', 16, ref=(1, 0, 0))
        for j in range(6):
            a = TAU * j / 6
            k.ellipsoid(at(z + .09) + Vector((.17 * math.cos(a), .17 * math.sin(a), 0)), (.03, .03, .03), 'Gold', HM, 7, 5)
        k.finalize(mats, rig.obj, col, sharp_angle=40)

    # ---- clips -----------------------------------------------------------------------------------------------------------------------
    acts = rk.Actions()
    # The hammer over the right shoulder.
    STAND = {'Chest.pitch': 4, 'Head.pitch': 2, 'ArmL.side': 8, 'ArmR.side': -4, 'ArmR.pitch': -14, 'ForeR.pitch': -34, 'HandR.pitch': 20, 'Hammer.pitch': 48, 'ForeL.pitch': -16, 'LegL.side': 5, 'LegR.side': -5, 'FootL.side': -5, 'FootR.side': 5}

    @acts.add('Idle', 72, loop=True)
    def idle(f):
        a = TAU * f / 72
        return add(P(STAND), {'hips.z': .016 * math.sin(a), 'Chest.pitch': 1.6 * math.sin(a - .3), 'Head.yaw': 5 * math.sin(a - 1), 'ArmL.pitch': 3 * math.sin(a - .6), 'Hammer.pitch': 1.5 * math.sin(a - .6), 'Apron.pitch': 2 * math.sin(a - .5)})

    # Both hands on the haft, its butt on the floor before him: he leans on it.
    LEAN = P({'hips.z': -.1, 'Hips.pitch': 6, 'Chest.pitch': 22, 'Head.pitch': 10, 'ArmR.pitch': -30, 'ForeR.pitch': -20, 'HandR.pitch': 0, 'Hammer.pitch': 20, 'ArmL.pitch': -34, 'ArmL.side': -16, 'ForeL.pitch': -44, 'LegL.side': 7, 'LegR.side': -7, 'FootL.side': -7, 'FootR.side': 7, 'LegL.pitch': -8, 'ShinL.pitch': 14})

    @acts.add('Lean', 90, loop=True)
    def lean(f):
        a = TAU * f / 90
        return add(P(LEAN), {'Chest.pitch': 3 * math.sin(a), 'Head.pitch': 3 * math.sin(a - .6), 'hips.z': .02 * math.sin(a)})

    CALM = P({'Chest.pitch': 6, 'Head.pitch': 4, 'ArmR.pitch': -16, 'ForeR.pitch': -40, 'HandR.pitch': 6, 'Hammer.pitch': 44, 'ArmL.side': 6, 'ForeL.pitch': -20, 'LegL.side': 5, 'LegR.side': -5, 'FootL.side': -5, 'FootR.side': 5})

    @acts.add('Sleep', 90, loop=True)
    def sleep(f):      # he waits, with the butt of the hammer on the floor
        a = TAU * f / 90
        return add(P(CALM), {'Chest.pitch': 1.5 * math.sin(a), 'Head.yaw': 7 * math.sin(a - .4), 'hips.z': .01 * math.sin(a)})

    LIFT = P(STAND, {'hips.z': .05, 'Hips.pitch': -4, 'Chest.pitch': -14, 'Head.pitch': 4, 'ArmR.pitch': -120, 'ForeR.pitch': -30, 'HandR.pitch': 0, 'Hammer.pitch': 60, 'ArmL.pitch': -118, 'ArmL.side': -20, 'ForeL.pitch': -40})
    DOWN = P(STAND, {'hips.z': -.24, 'Hips.pitch': 10, 'Chest.pitch': 40, 'Head.pitch': -22, 'ArmR.pitch': -50, 'ForeR.pitch': -8, 'HandR.pitch': 0, 'Hammer.pitch': 128, 'ArmL.pitch': -58, 'ArmL.side': -18, 'ForeL.pitch': -12, 'LegL.pitch': -26, 'ShinL.pitch': 30, 'LegR.pitch': 14, 'ShinR.pitch': 20})

    @acts.add('Rise', 60)
    def rise(f):       # up with the hammer, a look at whoever has come, and onto the shoulder
        return rk.sample([(0, sleep(0)), (18, P(CALM, {'Chest.pitch': 0, 'Head.pitch': -6, 'hips.z': .03})), (36, P(STAND, {'Hammer.pitch': 20, 'ArmR.pitch': -60, 'ForeR.pitch': -60, 'Chest.yaw': 10})), (60, idle(0))], f)

    KNOCK = P(STAND, {'ArmR.pitch': -40, 'ForeR.pitch': -58, 'HandR.pitch': 0, 'Hammer.pitch': 96, 'Chest.pitch': 2, 'hips.z': .03})
    KNOCKED = P(STAND, {'ArmR.pitch': -18, 'ForeR.pitch': -40, 'HandR.pitch': 0, 'Hammer.pitch': 58, 'Chest.pitch': 10, 'hips.z': -.04, 'Head.pitch': 8})

    @acts.add('Flood', 66)
    def flood(f):      # two taps with the butt, a heel goes up, and down comes the hammer on frame 52
        heel = P(LIFT, {'LegL.pitch': -46, 'ShinL.pitch': 62, 'FootL.pitch': -20})
        return rk.sample([(0, idle(0), 'out'), (9, KNOCK), (14, KNOCKED, 'out'), (22, KNOCK), (28, KNOCKED, 'out'), (43, heel), (47, P(heel, Chest__pitch=-20), 'in'), (52, DOWN, 'out'), (58, P(DOWN, hips__z=-.2)), (66, lean(0))], f)

    LOW = P(STAND, {'hips.z': -.3, 'Hips.yaw': -24, 'Chest.yaw': -40, 'Chest.pitch': 22, 'Head.yaw': 58, 'Head.pitch': -14, 'ArmR.pitch': 34, 'ArmR.side': -18, 'ForeR.pitch': -20, 'HandR.pitch': 0, 'Hammer.pitch': 194, 'ArmL.pitch': -40, 'ArmL.side': -34, 'LegL.pitch': -34, 'ShinL.pitch': 38, 'LegR.pitch': 22, 'ShinR.pitch': 20})
    OUT = P(STAND, {'hips.z': -.34, 'hips.y': -.5, 'Hips.yaw': 18, 'Chest.yaw': 34, 'Chest.pitch': 34, 'Head.yaw': -46, 'Head.pitch': -26, 'ArmR.pitch': -84, 'ArmR.side': 8, 'ForeR.pitch': -4, 'HandR.pitch': 0, 'Hammer.pitch': 176, 'ArmL.pitch': 30, 'ArmL.side': 24, 'LegL.pitch': -44, 'ShinL.pitch': 34, 'LegR.pitch': 40, 'ShinR.pitch': 12})

    @acts.add('Thrust', 60)
    def thrust(f):     # a low backswing, held long enough to be read, and the thrust on frame 36
        return rk.sample([(0, idle(0), 'out'), (14, LOW), (31, P(LOW, hips__z=-.36, Chest__yaw=-48), 'in'), (36, OUT, 'out'), (44, OUT), (60, idle(0))], f)

    @acts.add('Shove', 40)
    def shove(f):      # the flat of the hammer, on frame 17, for whoever comes too close
        wind = P(STAND, {'Hips.yaw': -20, 'Chest.yaw': -46, 'Head.yaw': 50, 'ArmR.pitch': -50, 'ArmR.side': -50, 'ForeR.pitch': -20, 'Hammer.pitch': 90, 'ArmL.pitch': -40})
        hit = P(STAND, {'Hips.yaw': 24, 'Chest.yaw': 52, 'Head.yaw': -50, 'Chest.pitch': 16, 'ArmR.pitch': -74, 'ArmR.side': 26, 'ForeR.pitch': -6, 'Hammer.pitch': 90, 'ArmL.pitch': 24, 'hips.z': -.14})
        return rk.sample([(0, idle(0), 'out'), (11, wind, 'in'), (17, hit, 'out'), (25, P(hit, Chest__yaw=58)), (40, idle(0))], f)

    PLANT = P({'hips.z': -.62, 'Hips.pitch': 6, 'Chest.pitch': 14, 'Head.pitch': -8, 'ArmR.pitch': -50, 'ArmR.side': 14, 'ForeR.pitch': -34, 'HandR.pitch': 0, 'Hammer.pitch': 64, 'Hammer.twist': 90, 'ArmL.pitch': -60, 'ArmL.side': -22, 'ForeL.pitch': -40, 'LegL.pitch': -74, 'ShinL.pitch': 82, 'FootL.pitch': -8, 'LegR.pitch': 10, 'ShinR.pitch': 84, 'FootR.pitch': 30})

    @acts.add('Plant', 44)
    def plant(f):      # he kneels, sets the hammer upright before him, and looks through its eye
        return rk.sample([(0, idle(0), 'out'), (16, P(LIFT, ArmR__pitch=-96, ArmL__pitch=-94)), (28, P(PLANT, hips__z=-.62), 'out'), (44, planted(0))], f)

    @acts.add('Planted', 60, loop=True)
    def planted(f):
        a = TAU * f / 60
        return add(P(PLANT), {'Chest.pitch': 2 * math.sin(a), 'Head.pitch': 2 * math.sin(a - .7), 'Head.yaw': 4 * math.sin(a)})

    @acts.add('Beat', 48)
    def beat(f):       # two slow taps with a fist on the haft: on frames 12 and 30
        up = P(PLANT, {'ArmL.pitch': -110, 'ForeL.pitch': -70, 'Chest.pitch': 4})
        dn = P(PLANT, {'ArmL.pitch': -58, 'ForeL.pitch': -26, 'Chest.pitch': 18, 'hips.z': -.6})
        return rk.sample([(0, planted(0), 'out'), (8, up, 'in'), (12, dn, 'out'), (24, up, 'in'), (30, dn, 'out'), (48, planted(0))], f)

    @acts.add('Flinch', 36)
    def flinch(f):     # a collar jumps off the haft
        back = P(STAND, {'hips.z': -.06, 'Hips.pitch': -8, 'Chest.pitch': -22, 'Head.pitch': -14, 'Chest.yaw': -16, 'ArmR.pitch': -30, 'ForeR.pitch': -50, 'Hammer.pitch': 30, 'ArmL.side': 40, 'ArmL.pitch': 10, 'LegR.pitch': 20})
        return rk.sample([(0, lean(0), 'out'), (6, back, 'out'), (16, P(back, Chest__pitch=-14)), (36, idle(0))], f)

    HALT = P(STAND, {'Chest.pitch': 0, 'Head.pitch': 10, 'ArmL.pitch': -78, 'ArmL.side': 6, 'ForeL.pitch': -16, 'HandL.pitch': -50, 'ArmR.pitch': -10, 'ForeR.pitch': -24, 'HandR.pitch': 0, 'Hammer.pitch': 34})

    @acts.add('Halt', 90)
    def halt(f):       # enough: he lowers the hammer and holds up a hand
        return rk.sample([(0, idle(0), 'out'), (18, HALT, 'out'), (66, P(HALT, Head__pitch=14)), (90, idle(0))], f)

    OPEN = P(CALM, {'Hammer.pitch': 8, 'HandR.pitch': 0, 'ArmR.pitch': -4, 'ForeR.pitch': -14, 'ArmL.pitch': -46, 'ArmL.side': 12, 'ForeL.pitch': -40, 'HandL.roll': 60, 'Head.pitch': 8, 'Chest.pitch': 10})

    @acts.add('Release', 132)
    def release(f):    # he looks at the haft without its collars, gets up, and puts the point to the ground
        return rk.sample([(0, planted(0), 'out'), (10, P(PLANT, Chest__pitch=-10, Head__pitch=-20), 'out'), (40, P(PLANT, Head__pitch=24, Chest__pitch=26)), (74, P(CALM, hips__z=-.1, Chest__pitch=16)), (104, P(OPEN, Head__pitch=-8)), (132, tend(0))], f)

    @acts.add('Tend', 120, loop=True)
    def tend(f):
        a = TAU * f / 120
        return add(P(OPEN), {'hips.z': .012 * math.sin(a), 'Chest.pitch': 1.6 * math.sin(a), 'Head.yaw': 10 * math.sin(a - .4), 'ArmL.pitch': 3 * math.sin(a - .5)})

    @acts.add('Offer', 96, loop=True)
    def offer(f):      # one hand points at the anvil before him
        a = TAU * f / 96
        return add(P(CALM, {'ArmL.pitch': -52, 'ArmL.side': -8, 'ForeL.pitch': -18, 'Head.pitch': 14, 'Chest.pitch': 12}), {'hips.z': .012 * math.sin(a), 'Chest.pitch': 1.6 * math.sin(a), 'Head.yaw': 6 * math.sin(a - .6), 'ArmL.pitch': 4 * math.sin(2 * a)})

    @acts.add('Work', 48, loop=True)
    def work(f):       # the hammer goes up and comes down on frame 24
        w0 = P(LIFT, {'hips.z': 0, 'ArmR.pitch': -96, 'ArmL.pitch': -92, 'Hammer.pitch': 50})
        w1 = P(DOWN, {'hips.z': -.12, 'Chest.pitch': 26, 'ArmR.pitch': -58, 'ArmL.pitch': -62, 'Hammer.pitch': 104})
        return rk.sample([(0, P(w1, Chest__pitch=20), 'out'), (14, w0), (19, P(w0, Chest__pitch=-18), 'in'), (24, w1, 'out'), (30, w1), (48, P(w1, Chest__pitch=20))], f)

    SIT = P({'hips.z': -.72, 'Hips.pitch': -4, 'Chest.pitch': 14, 'Head.pitch': 6, 'LegL.pitch': -84, 'LegR.pitch': -80, 'LegL.side': 9, 'LegR.side': -9, 'ShinL.pitch': 84, 'ShinR.pitch': 78, 'ArmR.pitch': -8, 'ForeR.pitch': -20, 'Hammer.pitch': 122, 'Hammer.side': 20, 'ArmL.pitch': -40, 'ForeL.pitch': -62, 'Apron.pitch': -60, 'SkirtB.pitch': 20})

    @acts.add('Sit', 120, loop=True)
    def sit(f):        # with a cup, on a stool
        a = TAU * f / 120
        drink = smoothstep(40, 56, f) * (1 - smoothstep(76, 92, f))
        return add(P(SIT), {'Chest.pitch': 1.6 * math.sin(a), 'ArmL.pitch': -22 * drink, 'ForeL.pitch': -34 * drink, 'Head.pitch': -8 * drink, 'Head.yaw': 6 * math.sin(a - .4)})

    finish('Smith', rig, acts, ortho=8.0, center_z=2.0)


build_smith()
print('Done')
