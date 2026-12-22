"""
HeroQuest - the monsters of the night for Blender 5.2 (uses rigkit.py and beastkit.py).

  Umber     a clod of earth that has climbed out of the ground, 1.5 m tall. It still carries the grass that grew
            on it. In its cracks and between the two halves of its head there is violet light. It walks on its
            fists, digs itself in and comes up again next to its prey.

Outputs
  assets/characters/umber/umber.glb     mesh + skin + clips (Y-up, faces +Z in Godot)
  art/previews/umber/*.png              contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_night_creatures.py -- --previews

The clip lengths and contact frames below are constants in Umber.cs.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import SIDES, BeastRig, finish, stride  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402


def build_umber():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Earth': (.31, .215, .175), 'Clay': (.56, .40, .29), 'Stone': (.42, .40, .46), 'Claw': (.74, .69, .62),
                              'Root': (.50, .38, .27), 'Grass': (.45, .62, .2), 'GrassDark': (.26, .43, .15), 'Glow': (.55, .40, 1)})
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False),
             ('Hips', (0, .2, .6), (0, .16, .8), 'Root', True),
             ('Chest', (0, .1, .8), (0, -.1, 1.14), 'Hips', True),
             ('Head', (0, -.26, 1.1), (0, -.48, 1.1), 'Chest', True),
             ('LidU', (0, -.3, 1.12), (0, -.56, 1.2), 'Head', True),
             ('LidD', (0, -.3, 1.08), (0, -.54, 1.0), 'Head', True)]
    legs = {}
    for s, sx in SIDES:
        bones += [(f'Arm{s}', (.34 * sx, -.06, 1.06), (.60 * sx, .10, .66), 'Chest', True),
                  (f'Fore{s}', (.60 * sx, .10, .66), (.54 * sx, -.24, .2), f'Arm{s}', True),
                  (f'Hand{s}', (.54 * sx, -.24, .2), (.54 * sx, -.44, .06), f'Fore{s}', True),
                  (f'Thigh{s}', (.17 * sx, .22, .58), (.25 * sx, .04, .33), 'Hips', True),
                  (f'Shin{s}', (.25 * sx, .04, .33), (.23 * sx, .3, .1), f'Thigh{s}', True),
                  (f'Foot{s}', (.23 * sx, .3, .1), (.23 * sx, .1, .03), f'Shin{s}', True)]
        legs[f'F{s}'] = (f'Arm{s}', f'Fore{s}', f'Hand{s}', (.55 * sx, 1, .15))
        legs[f'B{s}'] = (f'Thigh{s}', f'Shin{s}', f'Foot{s}', (.25 * sx, -1, .1))
    rig = BeastRig('Umber', bones, col, legs)
    m = rk.MeshBuilder('UmberBody')
    HIPS, CHEST, HEAD, UP, DOWN = {'Hips': 1}, {'Chest': 1}, {'Head': 1}, {'LidU': 1}, {'LidD': 1}

    def clod(amount, seed=0.):
        return lambda p, d: p + d * (rk.bumps(p * 2.1 + Vector((seed, 0, 0)), amount) + amount * .5 * math.sin(7 * d.x + seed) * math.sin(6 * d.z + 1))

    # A trunk of dark earth, open in front: there the light shows between the ribs of root.
    m.ellipsoid((0, .2, .62), (.24, .22, .2), 'Earth', HIPS, 12, 8, post=clod(.03))
    m.ellipsoid((0, -.01, .93), (.27, .23, .28), 'Glow', CHEST, 12, 8)
    m.ellipsoid((0, .07, .97), (.40, .29, .34), 'Earth', CHEST, 16, 11, keep=lambda d: d.y > -.52, post=clod(.035, 1))
    for i, z in enumerate((.78, .91, 1.05)):
        for s, sx in SIDES:
            r = .30 + .05 * i
            m.tube([((r * sx, .02, z + .05), .042, .04, CHEST), ((r * .82 * sx, -.17, z), .034, .03, CHEST), ((.10 * sx, -.265, z - .055), .024, .022, CHEST)],
                   'Root', 6, tip=((.015 * sx, -.262, z - .085), CHEST))
    # Broken plates of the ground on back and shoulders, and on top the sod with its grass.
    for c, r, w, tilt, roll in (((0, .3, .78), (.27, .13, .17), HIPS, .5, 0), ((.02, .28, 1.0), (.33, .15, .2), CHEST, .25, .1), ((-.3, .06, 1.17), (.19, .2, .12), CHEST, -.1, .45),
                                ((.31, .05, 1.16), (.18, .21, .11), CHEST, .05, -.5)):
        rot = Matrix.Rotation(tilt, 3, 'X') @ Matrix.Rotation(roll, 3, 'Y')
        m.ellipsoid(c, r, 'Clay', w, 9, 6, rot=rot, post=clod(.04, c[0] * 9 + c[2]))
    m.ellipsoid((0, .1, 1.22), (.34, .27, .13), 'GrassDark', CHEST, 13, 7, keep=lambda d: d.z > -.35, post=clod(.03, 4))
    for i in range(46):
        a, q = i * 2.399963, math.sqrt((i + .5) / 46)
        x, y = .31 * q * math.cos(a), .1 + .245 * q * math.sin(a)
        z = 1.22 + .115 * math.sqrt(max(0, 1 - q * q * .8))
        h = .10 + .07 * ((i * 37) % 11) / 11
        lean = Vector((.05 * math.cos(a * 1.7) + x * .16, .05 * math.sin(a * 2.3) + (y - .1) * .16, h))
        m.spike((x, y, z - .02), (.019, 0, 0), (0, .012, 0), Vector((x, y, z)) + lean, 'Grass' if i % 3 else 'GrassDark', CHEST)
    # The head: two halves of one stone. The light lives between them.
    m.tube([((0, -.1, 1.08), .15, .14, CHEST), ((0, -.28, 1.1), .12, .11, HEAD)], 'Earth', 9)
    m.ellipsoid((0, -.42, 1.105), (.155, .15, .055), 'Glow', HEAD, 12, 6)
    m.ellipsoid((0, -.41, 1.125), (.205, .215, .16), 'Stone', UP, 11, 8, keep=lambda d: d.z > -.02, post=clod(.022, 2))
    m.ellipsoid((0, -.40, 1.085), (.19, .195, .115), 'Clay', DOWN, 11, 7, keep=lambda d: d.z < .02, post=clod(.02, 3))
    for x, y, k in ((.1, -.33, 1), (-.13, -.35, .8), (.02, -.27, 1.2)):
        m.spike((x, y, 1.25), (.03, 0, 0), (0, .03, 0), (x * 1.5, y + .1, 1.25 + .13 * k), 'Stone', UP)
    for x, y in ((.09, -.47), (-.07, -.5), (.0, -.42), (-.13, -.4)):
        m.spike((x, y, .995), (.012, 0, 0), (0, .012, 0), (x * 1.3, y + .03, .85), 'Root', DOWN)
    for s, sx in SIDES:
        arm, fore, hand = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}
        a, b, c = (rig.head[n + s] for n in ('Arm', 'Fore', 'Hand'))
        m.tube([(a, .15, .14, {'Chest': .4, f'Arm{s}': .6}), (a.lerp(b, .5), .105, .1, arm), (b, .1, .1, {f'Arm{s}': .5, f'Fore{s}': .5})], 'Earth', 8)
        m.tube([(b, .1, .1, {f'Arm{s}': .4, f'Fore{s}': .6}), (b.lerp(c, .55), .135, .125, fore), (c, .11, .1, {f'Fore{s}': .6, f'Hand{s}': .4})], 'Earth', 9)
        m.ellipsoid(b + Vector((.05 * sx, .04, .02)), (.11, .12, .11), 'Stone', {f'Arm{s}': .5, f'Fore{s}': .5}, 8, 6, post=clod(.02, sx))
        m.ellipsoid(b.lerp(c, .5) + Vector((.075 * sx, -.02, .03)), (.09, .15, .17), 'Clay', fore, 8, 6, post=clod(.025, sx * 3))
        for k in range(3):
            q = b.lerp(c, .1 + .22 * k) + Vector((.02 * sx, .09, -.02))
            m.spike(q, (.014, 0, 0), (0, 0, .014), q + Vector((.03 * sx, .12, -.09)), 'Root', fore)
        m.ellipsoid(c + Vector((0, -.07, -.05)), (.135, .14, .095), 'Stone', hand, 9, 6, post=clod(.02, sx * 5))
        for k, dx in enumerate((-.1, -.035, .035, .1)):
            q = c + Vector((dx, -.17, -.07))
            m.spike(q, (.034, 0, 0), (0, .02, .03), q + Vector((dx * .35, -.19 + .03 * abs(k - 1.5), -.1)), 'Claw', hand)
        t, sh, f = (rig.head[n + s] for n in ('Thigh', 'Shin', 'Foot'))
        # The haunch tapers into a heavy hock with a split clay guard. The three toes
        # and the spur behind the heel all travel with the original foot bone.
        knee = {f'Thigh{s}': .5, f'Shin{s}': .5}
        shin, foot = {f'Shin{s}': 1}, {f'Foot{s}': 1}
        m.tube([(t, .145, .13, {'Hips': .5, f'Thigh{s}': .5}), (t.lerp(sh, .57), .143, .137, {f'Thigh{s}': 1}),
                (sh, .108, .115, knee), (sh.lerp(f, .46), .126, .112, shin), (f, .092, .085, {f'Shin{s}': .7, f'Foot{s}': .3})], 'Earth', 9)
        m.ellipsoid(sh + Vector((.023 * sx, -.046, .012)), (.11, .097, .107), 'Clay', knee, 8, 5, post=clod(.018, sx * 7))
        m.ellipsoid(sh.lerp(f, .46) + Vector((.085 * sx, .014, .025)), (.075, .15, .093), 'Clay', shin, 8, 5,
                    rot=Matrix.Rotation(-.72, 3, 'X'), post=clod(.018, sx * 4))
        m.ellipsoid(f + Vector((0, -.042, -.019)), (.122, .146, .084), 'Earth', foot, 9, 5, post=lambda p, d: Vector((p.x, p.y, max(p.z, .006))))
        m.spike(f + Vector((0, .06, .005)), (.05, 0, 0), (0, .01, .038), f + Vector((.019 * sx, .153, .008)), 'Stone', foot)
        for k in (-1, 0, 1):
            toe = f + Vector((.074 * k, -.154 + .024 * abs(k), -.045))
            m.ellipsoid(toe, (.054, .081, .052), 'Stone', foot, 7, 5, rot=Matrix.Rotation(k * .25, 3, 'Z'))
            m.spike(toe + Vector((0, -.04, 0)), (.039, 0, 0), (0, .005, .035), toe + Vector((k * .032, -.129, -.048)), 'Claw', foot)
    m.finalize(mats, rig.obj, col, sharp_angle=34)

    acts = rk.Actions()
    SHUT = {'LidU.pitch': 7, 'LidD.pitch': -7}       # hardly more than a line of light

    @acts.add('Idle', 66, loop=True)
    def idle(f):
        a = TAU * f / 66
        return P(SHUT, hips__z=.012 * math.sin(a), Chest__pitch=2.4 * math.sin(a - .5), Head__yaw=13 * math.sin(a + .4), Head__pitch=3 * math.sin(a - 1),
                 Head__side=4 * math.sin(2 * a), LidU__pitch=7 - 2.5 * math.sin(2 * a))

    @acts.add('Walk', 32, loop=True)
    def walk(f):   # on its fists, authored at 1.4 m/s
        a = TAU * f / 32
        p = P(SHUT, hips__z=-.02 + .02 * math.cos(2 * a), hips__x=.025 * math.sin(a), Hips__side=4 * math.sin(a), Hips__yaw=4 * math.cos(a), Chest__yaw=-7 * math.cos(a),
              Chest__pitch=5 + 2 * math.sin(2 * a), Head__yaw=4 * math.cos(a), Head__pitch=-5 - 3 * math.sin(2 * a), Head__side=-3 * math.sin(a))
        for leg, ph in (('FL', 0), ('BR', .06), ('FR', .5), ('BL', .56)):
            stride(p, leg, f / 32 + ph, .62, 1.4 * 32 / 30, .15, 16 if leg[0] == 'B' else -30)
        return p

    @acts.add('Run', 17, loop=True)
    def run(f):   # a gallop on fists, authored at 4.6 m/s
        a = TAU * f / 17
        p = {'hips.z': .03 + .07 * math.sin(a), 'Hips.pitch': 8 * math.cos(a), 'Chest.pitch': 13 - 9 * math.cos(a), 'Head.pitch': -16 + 6 * math.cos(a),
             'LidU.pitch': -9, 'LidD.pitch': 7}
        for leg, ph in (('FL', 0), ('FR', .12), ('BL', .52), ('BR', .62)):
            stride(p, leg, f / 17 + ph, .34, 4.6 * 17 / 30, .2, 22 if leg[0] == 'B' else -36)
        return p

    # Out of the ground: first the claws, then it hauls the rest up behind them.
    UNDER = {'hips.z': -1.62, 'Chest.pitch': -22, 'Head.pitch': -24, 'BL.free': 1, 'BR.free': 1}
    for s, sx in SIDES:
        UNDER |= {f'F{s}.free': 1, f'F{s}.z': .98, f'F{s}.y': -.02, f'F{s}.x': -.12 * sx, f'F{s}.toe': 62}

    @acts.add('Rise', 50)
    def rise(f):
        grip = P(UNDER, hips__z=-1.15)
        for s, sx in SIDES:
            grip |= {f'F{s}.free': 0, f'F{s}.z': .06, f'F{s}.y': -.12, f'F{s}.x': .02 * sx, f'F{s}.toe': -12}
        haul = P(grip, hips__z=-.42, Chest__pitch=16, Head__pitch=-26, BL__free=.6, BR__free=.6)
        out = P({'hips.z': .06, 'Chest.pitch': -8, 'Head.pitch': -14, 'LidU.pitch': -26, 'LidD.pitch': 20, 'BL.free': 0, 'BR.free': 0})
        p = rk.sample([(0, UNDER, 'out'), (9, P(UNDER, hips__z=-1.12)), (15, grip), (22, P(grip, hips__z=-1.2)), (33, haul), (41, out), (50, idle(0))], f)
        k = smoothstep(8, 14, f) * (1 - smoothstep(34, 42, f))
        return add(p, {'Chest.side': 7 * k * math.sin(f * .9), 'hips.x': .03 * k * math.sin(f * .9)})

    @acts.add('Dive', 22)
    def dive(f):   # rears up and goes into the ground head first; gone from frame 17
        rear = {'hips.z': .16, 'hips.y': .1, 'Chest.pitch': -26, 'Head.pitch': -10, 'LidU.pitch': -18, 'LidD.pitch': 14}
        for s, sx in SIDES:
            rear |= {f'F{s}.free': 1, f'F{s}.z': .85, f'F{s}.y': -.1, f'F{s}.toe': 50}
        down = {'hips.z': -1.9, 'hips.y': -.25, 'Hips.pitch': 40, 'Chest.pitch': 30, 'Head.pitch': 20, 'BL.free': 1, 'BR.free': 1}
        for s, sx in SIDES:
            down |= {f'F{s}.free': 1, f'F{s}.z': .3, f'F{s}.y': -.5, f'F{s}.toe': 0}
        return rk.sample([(0, idle(0), 'out'), (7, rear), (17, down, 'in'), (22, P(down, hips__z=-2.1))], f)

    OPEN = {'LidU.pitch': -34, 'LidD.pitch': 24}

    @acts.add('Swipe', 34)
    def swipe(f):   # winds up until frame 14, the claws pass in front of it on frames 16 to 20
        back = P(OPEN, hips__y=.1, hips__z=-.03, Hips__yaw=-14, Chest__yaw=-30, Chest__pitch=-10, Head__yaw=30, Head__pitch=-6)
        back |= {'FR.free': 1, 'FR.x': -.42, 'FR.y': .34, 'FR.z': 1.0, 'FR.toe': 64}
        cut = P(OPEN, hips__y=-.24, hips__z=-.07, Hips__yaw=12, Chest__yaw=34, Chest__pitch=18, Head__yaw=-24, Head__pitch=-10)
        cut |= {'FR.free': 1, 'FR.x': .72, 'FR.y': -.52, 'FR.z': .42, 'FR.toe': -8}
        through = P(cut, Chest__yaw=42, hips__y=-.18)
        through |= {'FR.x': .95, 'FR.y': -.2, 'FR.z': .24}
        return rk.sample([(0, idle(0), 'out'), (11, back), (14, P(back, Chest__yaw=-34)), (18, cut, 'out'), (22, through), (34, idle(0))], f)

    @acts.add('Slam', 44)
    def slam(f):   # both fists come down on frame 23
        up = P(OPEN, hips__z=.2, hips__y=.16, Hips__pitch=-10, Chest__pitch=-30, Head__pitch=8)
        hit = P(OPEN, hips__z=-.12, hips__y=-.12, Hips__pitch=8, Chest__pitch=30, Head__pitch=-28)
        for s, sx in SIDES:
            up |= {f'F{s}.free': 1, f'F{s}.x': -.1 * sx, f'F{s}.y': .1, f'F{s}.z': 1.3, f'F{s}.toe': 70}
            hit |= {f'F{s}.free': 0, f'F{s}.x': -.16 * sx, f'F{s}.y': -.42, f'F{s}.z': -.03, f'F{s}.toe': 4}
        crouch = {'hips.z': -.12, 'hips.y': .1, 'Chest.pitch': 8, 'LidU.pitch': -8}
        return rk.sample([(0, idle(0), 'out'), (6, crouch), (16, up), (20, P(up, hips__z=.24)), (23, hit, 'in'), (26, P(hit, hips__z=-.09)), (32, hit), (44, idle(0))], f)

    @acts.add('Cower', 44, loop=True)
    def cower(f):   # one arm between the light and its eye
        a = TAU * f / 44
        p = {'hips.y': .17 + .015 * math.sin(2 * a), 'hips.z': -.1, 'Hips.pitch': -7, 'Chest.pitch': -9 + 2 * math.sin(2 * a), 'Chest.yaw': 16, 'Head.yaw': 26 + 5 * math.sin(a),
             'Head.pitch': 14, 'LidU.pitch': 9, 'LidD.pitch': -9}
        return p | {'FL.free': 1, 'FL.x': -.4, 'FL.y': -.2, 'FL.z': .98 + .02 * math.sin(2 * a), 'FL.toe': 78, 'hips.x': .012 * math.sin(3 * a)}

    @acts.add('Hit', 14)
    def hit(f):
        jolt = {'hips.y': .2, 'hips.z': -.05, 'Hips.pitch': -10, 'Chest.pitch': -24, 'Chest.yaw': 18, 'Head.pitch': -20, 'Head.side': 16, 'LidU.pitch': -30, 'LidD.pitch': 20}
        return rk.sample([(0, idle(0), 'out'), (3, jolt), (8, P(jolt, hips__y=.08, Chest__pitch=4, Head__side=-6)), (14, idle(0))], f)

    @acts.add('Death', 34)
    def death(f):   # the light goes up once more, then the earth is only earth
        burst = P(OPEN, hips__z=.12, Chest__pitch=-34, Head__pitch=-34, LidU__pitch=-58, LidD__pitch=40)
        for s, sx in SIDES:
            burst |= {f'F{s}.free': .8, f'F{s}.x': .3 * sx, f'F{s}.z': .5}
        heap = {'hips.z': -.44, 'hips.y': .05, 'Hips.pitch': 10, 'Chest.pitch': 46, 'Head.pitch': 34, 'Head.side': 20, 'LidU.pitch': 8, 'LidD.pitch': -8, 'Chest.side': 9}
        for s, sx in SIDES:
            heap |= {f'F{s}.free': 0, f'F{s}.x': .22 * sx, f'F{s}.y': -.12, f'F{s}.z': -.08, f'F{s}.toe': -20, f'B{s}.x': .14 * sx}
        return rk.sample([(0, idle(0), 'out'), (6, burst), (11, P(burst, Chest__pitch=-30)), (20, heap, 'in'), (23, P(heap, hips__z=-.40)), (27, heap), (34, P(heap, hips__z=-.5))], f)

    finish('Umber', rig, acts, ortho=2.9, center_z=.6)


build_umber()
print('Done')
