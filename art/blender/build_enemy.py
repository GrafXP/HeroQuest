"""
HeroQuest - "Gnarl" enemy generator for Blender 5.2 (uses rigkit.py).

A squat forest creature made of bark and moss: carved pale-wood mask, amber eyes,
twig horns and a stone-headed club. About 1.5 m tall and much wider than the hero.

Outputs
  assets/characters/gnarl/gnarl.glb   mesh + skin + clips (Y-up, faces +Z in Godot)
  art/blender/gnarl.blend             editable scene (kept if it exists, unless --write-blend)
  art/previews/gnarl/*.png            contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_enemy.py -- --previews

Clips (30 fps, in place) and the timings Gnarl.cs relies on:
  Idle 60 loop | Walk 24 loop (1.2 m/s) | Run 16 loop (3.4 m/s)
  Alert 30     | Attack 42: hold 10-16, smash 17-22, club hits the ground on frame 22
  Hit 16       | Death 48
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from rigkit import P, add, g, smoothstep, weapon, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
ONLY = set(ARGS[ARGS.index('--only') + 1].split(',')) if '--only' in ARGS else None
ROOT = Path(__file__).resolve().parents[2]
OUT_GLB = ROOT / 'assets' / 'characters' / 'gnarl' / 'gnarl.glb'
OUT_BLEND = ROOT / 'art' / 'blender' / 'gnarl.blend'
PREVIEWS = ROOT / 'art' / 'previews' / 'gnarl'

scene = rk.reset_scene()
col = scene.collection

# ----------------------------------------------------------------------------
# Skeleton (Godot humanoid names where they apply)
# ----------------------------------------------------------------------------
BONES = [('Root', (0, 0, 0), (0, 0, .2), None, False),
         ('Hips', (0, 0, .62), (0, 0, .76), 'Root', True),
         ('Spine', (0, 0, .76), (0, 0, .94), 'Hips', True),
         ('Chest', (0, 0, .94), (0, 0, 1.12), 'Spine', True),
         ('Neck', (0, -.03, 1.12), (0, -.06, 1.22), 'Chest', True),
         ('Head', (0, -.06, 1.22), (0, -.06, 1.5), 'Neck', True)]
for side, sx in (('Left', 1), ('Right', -1)):
    def m(p, sx=sx):
        return (p[0] * sx, p[1], p[2])
    BONES += [(f'{side}Shoulder', m((.05, 0, 1.05)), m((.25, 0, 1.07)), 'Chest', True),
              (f'{side}UpperArm', m((.27, 0, 1.07)), m((.57, 0, 1.07)), f'{side}Shoulder', True),
              (f'{side}LowerArm', m((.57, 0, 1.07)), m((.85, 0, 1.07)), f'{side}UpperArm', True),
              (f'{side}Hand', m((.85, 0, 1.07)), m((.97, 0, 1.07)), f'{side}LowerArm', True),
              (f'{side}UpperLeg', m((.15, 0, .6)), m((.155, -.015, .33)), 'Hips', True),
              (f'{side}LowerLeg', m((.155, -.015, .33)), m((.155, .01, .075)), f'{side}UpperLeg', True),
              (f'{side}Foot', m((.155, .01, .075)), m((.155, -.12, .02)), f'{side}LowerLeg', True)]
GRIP = Vector((-.91, 0, 1.07))
CLUB = .72  # grip to the centre of the stone head
BONES.append(('WeaponR', tuple(GRIP), tuple(GRIP + Vector((0, -.2, 0))), 'RightHand', True))

FEET = []
for _s, _x in (('Left', .155), ('Right', -.155)):
    FEET += [(f'{_s}Foot', (_x, .09, .004), 0), (f'{_s}Foot', (_x, -.2, .004), 0)]
BODY = [('Head', (0, -.1, 1.33), .21), ('Chest', (0, 0, 1.0), .27), ('Hips', (0, 0, .62), .22)]
for _s, _x in (('Left', 1), ('Right', -1)):
    BODY += [(f'{_s}LowerLeg', (.155 * _x, -.015, .33), .1), (f'{_s}Hand', (.91 * _x, 0, 1.07), .085),
             (f'{_s}LowerArm', (.57 * _x, 0, 1.07), .08)]
rig = rk.Rig('Gnarl', BONES, col, chest='Chest', weapon='WeaponR', weapon_length=CLUB,
             foot_points=FEET, body_points=BODY)

# ----------------------------------------------------------------------------
# Materials
# ----------------------------------------------------------------------------
PALETTE = {'Bark': (.38, .23, .15), 'BarkDark': (.2, .12, .09), 'BarkLight': (.6, .43, .28),
           'Moss': (.42, .64, .22), 'MossDark': (.2, .4, .15), 'Mask': (.9, .79, .58),
           'Paint': (.83, .22, .16), 'Ink': (.08, .05, .06), 'Glow': (1, .66, .16),
           'Stone': (.56, .57, .62), 'Wood': (.5, .31, .17), 'Rope': (.84, .7, .42)}
MATS = rk.make_materials(PALETTE, rough={'Glow': .3, 'Stone': .7})

# ----------------------------------------------------------------------------
# Body mesh
# ----------------------------------------------------------------------------
body = rk.MeshBuilder('GnarlBody')
TRUNK_KNOTS = [('Hips', .66), ('Spine', .85), ('Chest', 1.03), ('Neck', 1.17)]


def trunk_w(p):
    return rk.chain_weights(p.z, TRUNK_KNOTS)


def bark(p, c, ang, i):
    # Bark ridges running along the limb or trunk.
    k = 1 + .045 * math.cos(9 * ang) + .02 * math.cos(23 * ang + i)
    return c + (p - c) * k


body.tube([((0, y, z), rx, ry, trunk_w) for z, rx, ry, y in
           [(.5, .17, .15, 0), (.58, .24, .2, 0), (.7, .27, .22, 0), (.84, .29, .23, .005),
            (.98, .31, .23, .01), (1.08, .3, .21, .02), (1.15, .24, .17, .02), (1.2, .12, .1, 0)]],
          'Bark', segs=20, ref=(1, 0, 0), shape=bark)
body.ellipsoid((0, -.17, .84), (.2, .08, .2), 'BarkLight', trunk_w, 14, 8)          # belly plate
body.tube([((0, .005, z), .285, .245, trunk_w) for z in (.6, .67)], 'Rope', 20, (1, 0, 0), False, False)
body.box((0, -.235, .5), (.24, .035, .22), 'MossDark', {'Hips': 1})                   # leaf flap
body.box((0, .22, .52), (.3, .035, .2), 'MossDark', {'Hips': 1})


def mantle_w(p):
    w = {'Chest': 1.0}
    for side, sx in (('LeftShoulder', 1), ('RightShoulder', -1)):
        w[side] = smoothstep(.16, .34, p.x * sx) * .6
    return w


body.ellipsoid((0, .03, 1.12), (.4, .29, .16), 'Moss', mantle_w, 20, 10, keep=lambda d: d.z > -.2,
               post=lambda p, d: p + d * rk.bumps(p, .018))
for sx in (1, -1):
    body.ellipsoid((.3 * sx, .02, 1.16), (.14, .14, .09), 'MossDark', mantle_w, 10, 6, keep=lambda d: d.z > -.1,
                   post=lambda p, d: p + d * rk.bumps(p, .012))

# Head: bark skull, carved mask, glowing eyes, scowl, horns, moss tuft
HW = {'Head': 1}


def head_w(p):
    t = smoothstep(1.17, 1.24, p.z)
    return {'Neck': 1 - t, 'Head': t}


body.ellipsoid((0, -.1, 1.33), (.21, .19, .19), 'Bark', head_w, 16, 10)
body.ellipsoid((0, -.24, 1.32), (.18, .075, .165), 'Mask', head_w, 16, 10)
for sx in (1, -1):
    body.ellipsoid((.075 * sx, -.305, 1.365), (.042, .018, .03), 'Glow', HW, 10, 6)
    body.box((.075 * sx, -.305, 1.41), (.1, .035, .028), 'BarkDark', HW,
             rot=Matrix.Rotation(math.radians(-22 * sx), 3, 'Y'))
    body.box((.115 * sx, -.3, 1.3), (.016, .02, .09), 'Paint', HW, rot=Matrix.Rotation(math.radians(14 * sx), 3, 'Y'))
    body.tube([((.12 * sx, -.06, 1.47), .045, .045, HW), ((.18 * sx, 0, 1.58), .032, .032, HW),
               ((.2 * sx, .1, 1.64), .02, .02, HW)], 'BarkDark', 8, (0, 1, 0), tip=((.2 * sx, .19, 1.66), HW))
body.box((0, -.31, 1.25), (.15, .022, .04), 'Ink', HW)
for x, up in ((-.05, 1), (.0, -1), (.05, 1)):
    base = Vector((x, -.318, 1.25 - .018 * up))
    body.spike(base, (.012, 0, 0), (0, .006, 0), base + Vector((0, -.004, .03 * up)), 'Mask', HW)
body.ellipsoid((0, .0, 1.5), (.14, .14, .06), 'Moss', HW, 12, 6, keep=lambda d: d.z > -.3,
               post=lambda p, d: p + d * rk.bumps(p, .015))

# Arms, hands, legs, root feet
for side, sx in (('Left', 1), ('Right', -1)):
    SH, UA, LA, HN = (side + b for b in ('Shoulder', 'UpperArm', 'LowerArm', 'Hand'))
    rings = [(.2, .1, {SH: .5, UA: .5}), (.3, .098, {UA: 1}), (.45, .088, {UA: 1}), (.54, .08, {UA: .8, LA: .2}),
             (.57, .078, {UA: .5, LA: .5}), (.6, .082, {UA: .2, LA: .8}), (.72, .085, {LA: 1}),
             (.82, .072, {LA: 1}), (.86, .066, {LA: .7, HN: .3})]
    body.tube([((sx * x, 0, 1.07), r, r * .95, w) for x, r, w in rings],
              ['Bark', 'Bark', 'Bark', 'Bark', 'Bark', 'MossDark', 'MossDark', 'Bark'], 12, (0, 0, 1), shape=bark)
    body.ellipsoid((sx * .27, 0, 1.07), (.11, .11, .11), 'Bark', {UA: .8, SH: .2}, 12, 8)
    body.ellipsoid((sx * .915, -.01, 1.06), (.085, .08, .075), 'BarkLight', {HN: 1}, 12, 8)
    for dy in (-.045, 0, .045):
        body.ellipsoid((sx * .985, dy - .01, 1.03), (.035, .028, .03), 'BarkLight', {HN: 1}, 8, 5)
    body.ellipsoid((sx * .9, -.075, 1.09), (.035, .03, .028), 'BarkLight', {HN: 1}, 8, 5)

    UL, LL, FT = (side + b for b in ('UpperLeg', 'LowerLeg', 'Foot'))
    x = .155 * sx
    rings = [(.66, .12, {UL: .7, 'Hips': .3}), (.55, .125, {UL: 1}), (.42, .11, {UL: .9, LL: .1}),
             (.33, .1, {UL: .5, LL: .5}), (.26, .105, {UL: .1, LL: .9}), (.15, .088, {LL: 1}),
             (.075, .078, {LL: .6, FT: .4})]
    body.tube([((x, -.01 if z < .4 else 0, z), r, r * .95, w) for z, r, w in rings], 'Bark', 12, (1, 0, 0),
              shape=bark)
    body.ellipsoid((x, -.05, .055), (.115, .165, .058), 'BarkDark', {FT: 1}, 12, 8,
                   post=lambda p, d: Vector((p.x, p.y, max(p.z, .004))))
    for dx in (-.06, 0, .06):
        base = Vector((x + dx, -.19, .03))
        body.spike(base, (.025, 0, 0), (0, 0, .02), base + Vector((dx * .4, -.09, -.02)), 'BarkDark', {FT: 1})

# Club: wooden haft, rope grip, mossy stone head with spikes
club = rk.MeshBuilder('GnarlClub')
CW = {'WeaponR': 1}
club.tube([(GRIP + Vector((0, .13, 0)), .03, .03, CW), (GRIP + Vector((0, -.58, 0)), .042, .042, CW)], 'Wood', 10)
for d in (-.06, .0, .06):
    club.tube([(GRIP + Vector((0, d - .015, 0)), .037, .037, CW), (GRIP + Vector((0, d + .015, 0)), .037, .037, CW)],
              'Rope', 10, cap0=False, cap1=False)
HEAD = GRIP + Vector((0, -CLUB, 0))
club.ellipsoid(HEAD, (.12, .17, .12), 'Stone', CW, 14, 9, post=lambda p, d: p + d * rk.bumps(p * 2, .012))
club.ellipsoid(HEAD + Vector((0, .02, .07)), (.1, .12, .07), 'Moss', CW, 12, 6, keep=lambda d: d.z > 0)
for direction in ((1, 0, 0), (-1, 0, 0), (0, -1, 0), (0, 0, -1)):
    dvec = Vector(direction)
    base = HEAD + Vector((dvec.x * .11, dvec.y * .15, dvec.z * .11))
    u = dvec.orthogonal().normalized() * .025
    club.spike(base, u, dvec.cross(u), base + dvec * .07, 'Stone', CW)

body.finalize(MATS, rig.obj, col)
club.finalize(MATS, rig.obj, col)

# ----------------------------------------------------------------------------
# Animation
# ----------------------------------------------------------------------------
actions = rk.Actions()

# Hunched, wide-legged, club hanging forward and down.
STAND = P({
    'hips.ground': 1, 'spine.pitch': 12, 'chest.pitch': 9, 'neck.pitch': -14, 'head.pitch': -9,
    'shL.up': -3, 'shR.up': -3,
    'armL.twist': 12, 'armL.down': 72, 'armL.fwd': 14, 'armL.elbow': 28,
    'armR.twist': -6, 'armR.down': 70, 'armR.fwd': 16, 'armR.elbow': 26,
    'legL.out': 12, 'legL.fwd': 8, 'legL.knee': 22, 'legL.turn': 14,
    'legR.out': 12, 'legR.fwd': 2, 'legR.knee': 18, 'legR.turn': 16,
}, weapon(-24, -30, 10))
# Combat crouch: club up across the chest, ready to swing.
READY = P(STAND, {
    'spine.pitch': 16, 'chest.pitch': 8, 'head.pitch': -14, 'hips.yaw': -8, 'chest.yaw': 6,
    'legL.fwd': 18, 'legL.knee': 36, 'legR.fwd': -8, 'legR.knee': 30, 'legL.out': 15, 'legR.out': 15,
    'armR.down': 62, 'armR.fwd': 34, 'armR.elbow': 70, 'armR.twist': -10,
    'armL.down': 60, 'armL.fwd': 30, 'armL.elbow': 40,
}, weapon(-35, 35, 20))


@actions.add('Idle', 60, loop=True)
def idle(f):
    a = TAU * f / 60
    s = math.sin(a)
    return add(P(STAND), {'chest.pitch': -3 * s, 'shL.up': 3 * s, 'shR.up': 3 * s, 'spine.pitch': 1.5 * s,
                          'head.yaw': 12 * math.sin(a + .8), 'head.side': 4 * math.sin(a),
                          'armR.bpitch': 3 * math.sin(a - .5), 'armL.elbow': 3 * s})


WALK = rk.cycle([
    (0, P(STAND, {'hips.yaw': -9, 'hips.side': -3, 'chest.yaw': 7, 'legL.fwd': 27, 'legL.knee': 10, 'legL.ankle': -10,
                  'legR.fwd': -24, 'legR.knee': 16, 'legR.ankle': 16})),
    (3, P(STAND, {'hips.yaw': -7, 'hips.side': 1, 'chest.yaw': 6, 'hips.z': -.02, 'legL.fwd': 20, 'legL.knee': 24,
                  'legR.fwd': -27, 'legR.knee': 34, 'legR.ankle': 26})),
    (6, P(STAND, {'hips.yaw': 0, 'hips.side': 7, 'spine.side': -4, 'legL.fwd': 2, 'legL.knee': 12,
                  'legR.fwd': 12, 'legR.knee': 58, 'legR.ankle': 8, 'legR.lock': .5})),
    (9, P(STAND, {'hips.yaw': 6, 'hips.side': 4, 'chest.yaw': -5, 'legL.fwd': -15, 'legL.knee': 10, 'legL.ankle': 10,
                  'legR.fwd': 25, 'legR.knee': 26, 'legR.ankle': -8})),
], 24)


@actions.add('Walk', 24, loop=True)
def walk(f):
    c = math.cos(TAU * f / 24)
    p = rk.sample(WALK, f, loop=True, length=24)
    return add(p, {'armL.fwd': -16 * c, 'armR.fwd': 12 * c, 'armR.bpitch': 6 * c, 'head.side': 3 * math.sin(TAU * f / 24)})


RUN_BASE = P(STAND, {'spine.pitch': 24, 'chest.pitch': 10, 'neck.pitch': -22, 'head.pitch': -14,
                     'armR.down': 40, 'armR.fwd': 10, 'armR.elbow': 95, 'armR.twist': -30, 'shR.up': 10},
             weapon(-150, 45, 30))
RUN = rk.cycle([
    (0, P(RUN_BASE, {'hips.yaw': -10, 'hips.side': -3, 'legL.fwd': 38, 'legL.knee': 18, 'legL.ankle': -8,
                     'legR.fwd': -30, 'legR.knee': 40, 'legR.ankle': 24, 'legR.lock': .7})),
    (2, P(RUN_BASE, {'hips.yaw': -6, 'hips.z': -.03, 'legL.fwd': 22, 'legL.knee': 42,
                     'legR.fwd': -16, 'legR.knee': 80, 'legR.ankle': 20, 'legR.lock': .4})),
    (4, P(RUN_BASE, {'hips.yaw': 0, 'hips.side': 5, 'hips.z': .02, 'legL.fwd': -10, 'legL.knee': 26, 'legL.ankle': 14,
                     'legR.fwd': 40, 'legR.knee': 100, 'legR.lock': .3})),
    (6, P(RUN_BASE, {'hips.yaw': 6, 'hips.z': .06, 'legL.fwd': -32, 'legL.knee': 44, 'legL.ankle': 30, 'legL.lock': .6,
                     'legR.fwd': 46, 'legR.knee': 60, 'legR.lock': .6})),
], 16)


@actions.add('Run', 16, loop=True)
def run(f):
    c = math.cos(TAU * f / 16)
    p = rk.sample(RUN, f, loop=True, length=16)
    return add(p, {'armL.fwd': -40 * c, 'armL.elbow': 30 - 10 * c, 'armR.fwd': 10 * c, 'chest.yaw': -6 * c})


@actions.add('Alert', 30)
def alert(f):
    roar = P(READY, {'spine.pitch': -6, 'chest.pitch': -12, 'neck.pitch': -10, 'head.pitch': -26,
                     'armL.down': 25, 'armL.fwd': 25, 'armL.elbow': 30, 'armL.sweep': 25,
                     'armR.down': 30, 'armR.fwd': 40, 'armR.elbow': 60, 'legL.knee': 26, 'legR.knee': 22},
                weapon(-10, 75, 0))
    return rk.sample([(0, idle(0), 'out'), (4, P(STAND, {'spine.pitch': 24, 'head.pitch': 4, 'hips.z': -.02})),
                      (9, roar, 'smooth'), (14, P(roar, head__yaw=-12)), (18, P(roar, head__yaw=10)),
                      (22, P(roar, head__yaw=0)), (30, READY)], f)


@actions.add('Attack', 42)
def attack(f):
    # Big readable telegraph: club high behind the head, a held beat, then a smash
    # that plants the stone head in the ground in front of the Gnarl on frame 22.
    wind = P(READY, {'spine.pitch': -10, 'chest.pitch': -10, 'head.pitch': -6, 'hips.yaw': -14, 'chest.yaw': -4,
                     'armR.twist': -8, 'armR.down': 85, 'armR.fwd': 165, 'armR.elbow': 70, 'shR.up': 18,
                     'armL.down': 55, 'armL.fwd': 60, 'armL.elbow': 30,
                     'legL.fwd': 26, 'legL.knee': 24, 'legR.fwd': -14, 'legR.knee': 18}, weapon(-6, 150, 0))
    swing = P(READY, {'spine.pitch': 22, 'chest.pitch': 12, 'head.pitch': -12, 'hips.yaw': 4,
                      'armR.twist': -6, 'armR.down': 85, 'armR.fwd': 100, 'armR.elbow': 25, 'shR.up': 8,
                      'armL.down': 62, 'armL.fwd': 10, 'armL.elbow': 40,
                      'legL.fwd': 32, 'legL.knee': 44, 'legR.fwd': -22, 'legR.knee': 26}, weapon(-6, 30, 0))
    smash = P(swing, {'spine.pitch': 36, 'chest.pitch': 16, 'head.pitch': -6, 'armR.fwd': 52, 'armR.elbow': 6,
                      'legL.knee': 58, 'legR.knee': 40, 'armR.tip': 1, 'armR.tipz': .13}, weapon(-6, 12, 0))
    return rk.sample([(0, READY, 'out'), (8, wind, 'smooth'), (10, P(wind, armR__fwd=170, spine__pitch=-13)),
                      (16, P(wind, armR__fwd=172, spine__pitch=-14, head__pitch=-9), 'in3'),
                      (19, swing, 'out'), (22, smash, 'out'), (25, P(smash, spine__pitch=39, hips__z=-.02)),
                      (31, P(smash, spine__pitch=33), 'smooth'), (42, READY)], f)


@actions.add('Hit', 16)
def hit(f):
    recoil = P(READY, {'spine.pitch': -10, 'chest.pitch': -12, 'head.pitch': -24, 'head.yaw': 16, 'hips.y': .05,
                       'armL.down': 40, 'armL.fwd': 10, 'armR.down': 45, 'armR.fwd': 10, 'legL.knee': 40},
                  weapon(-60, 20, 0))
    return rk.sample([(0, READY, 'out'), (3, recoil, 'smooth'), (7, P(recoil, head__pitch=-12)), (16, READY)], f)


@actions.add('Death', 48)
def death(f):
    reel = P(READY, {'spine.pitch': -16, 'chest.pitch': -14, 'head.pitch': -30, 'head.yaw': 20, 'hips.y': .08,
                     'armL.down': 30, 'armL.fwd': 20, 'armR.down': 35, 'armR.fwd': 0, 'legL.knee': 30},
                weapon(-80, 0, 0))
    buckle = P(reel, {'hips.body': 1, 'hips.pitch': -20, 'spine.pitch': 10, 'head.pitch': 10,
                      'legL.fwd': 40, 'legL.knee': 90, 'legR.fwd': 30, 'legR.knee': 95, 'legL.lock': .5, 'legR.lock': .5})
    lying = P(STAND, {'hips.body': 1, 'hips.pitch': -86, 'spine.pitch': 4, 'chest.pitch': 2, 'head.pitch': -15,
                      'head.yaw': 30, 'legL.fwd': 20, 'legL.knee': 40, 'legR.fwd': 6, 'legR.knee': 20,
                      'legL.lock': 0, 'legR.lock': 0, 'legL.ankle': 30, 'legR.ankle': 25,
                      'armL.down': 10, 'armL.fwd': 0, 'armL.elbow': 20, 'armR.down': 15, 'armR.fwd': -5,
                      'armR.elbow': 15}, weapon(-95, -10, 0, aim=.6))
    return rk.sample([(0, READY, 'out'), (5, reel, 'smooth'), (14, buckle, 'in'), (24, lying, 'out'),
                      (28, P(lying, hips__pitch=-80, head__pitch=-25), 'smooth'), (34, lying), (48, lying)], f)


print('Baking Gnarl')
baked = rk.bake(rig, actions)
print('Exporting', OUT_GLB)
rk.export_glb(OUT_GLB, rig, baked['Idle'])
if OUT_BLEND.exists() and '--write-blend' not in ARGS:
    print(f'Kept existing {OUT_BLEND.name} (pass --write-blend to overwrite it)')
else:
    import bpy
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND), compress=True)
    print('Saved', OUT_BLEND)
if '--previews' in ARGS:
    print('Rendering previews')
    rk.render_previews(rig, actions, baked, PREVIEWS, only=ONLY, ortho=2.4, center_z=.8)
print('Done')
