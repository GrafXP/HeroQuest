"""
HeroQuest - the keepers of the Hourless Belfry for Blender 5.2 (uses rigkit.py and beastkit.py).

  Tocsin      the Bell Crab, a hermit crab under a bronze bell, 3 m tall
  Vesper      the Belfry Bat, 6.5 m span. Origin = middle of the body
  Verger      the last warden, a 3 m robed figure with a tower shield and a bell staff
  Curfew      the Last Bell, a living bell 5 m tall. Origin = middle of its mouth
  CurfewHand  one of its gauntlets, 2 m long (left hand; mirrored in the game). Origin = the wrist ring

Outputs (per creature)
  assets/characters/<name>/<name>.glb   mesh + skin + clips (Y-up, faces +Z in Godot)
  art/previews/<name>/*.png             contact sheets (with --previews)

Run from the project root (one process per creature is fastest):
  blender --background --factory-startup --python art/blender/build_belfry_creatures.py -- --only Tocsin --previews

The clip lengths and contact frames below are constants in the C# file of each creature.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from beastkit import ARGS, SIDES, BeastRig, finish, stride  # noqa: E402
from rigkit import P, add, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ONLY = ARGS[ARGS.index('--only') + 1].split(',') if '--only' in ARGS else ['Tocsin', 'Vesper', 'Verger', 'Curfew', 'CurfewHand']


def lathe(m, rows, mat, w, segs=24, center=(0, 0, 0), cap0=True, cap1=True):
    """Turned shape around Z: rows of (z, radius)."""
    c = Vector(center)
    m.tube([(c + Vector((0, 0, z)), r, r, w) for z, r in rows], mat, segs, ref=(1, 0, 0), cap0=cap0, cap1=cap1)


def lump(amount, f=1.0):
    return lambda p, d: p + d * rk.bumps(p * f, amount)


# ----------------------------------------------------------------------------
# Tocsin, the Bell Crab
# ----------------------------------------------------------------------------
def build_tocsin():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Shell': (.55, .20, .16), 'ShellDark': (.30, .11, .13), 'Belly': (.93, .76, .55), 'BellyDark': (.72, .45, .33),
                              'Bronze': (.66, .43, .20), 'BronzeDark': (.34, .22, .15), 'Verdigris': (.25, .56, .48), 'Brass': (.95, .69, .27),
                              'Barnacle': (.82, .80, .70), 'Weed': (.24, .42, .24), 'Ink': (.07, .05, .08), 'Glow': (1, .62, .2), 'Core': (1, .75, .3)},
                             metal={'Bronze': .45, 'BronzeDark': .3, 'Brass': .5, 'Verdigris': .2})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, .1, .8), (0, .1, 1.2), 'Root', True),
             ('Hinge', (0, 2.0, .62), (0, 2.0, 1.1), 'Hips', False),        # rear rim: the bell opens over it like a lid
             ('Bell', (0, .55, .85), (0, .55, 1.6), 'Hinge', True),
             ('Mouth', (0, -.85, .72), (0, -1.05, .6), 'Hips', True)]
    legs = {}
    for s, sx in SIDES:
        bones += [(f'Stalk{s}', (.2 * sx, -.85, .98), (.3 * sx, -1.05, 1.45), 'Hips', True),
                  (f'Arm{s}', (.62 * sx, -.62, .8), (1.3 * sx, -1.05, .95), 'Hips', True),
                  (f'Fore{s}', (1.3 * sx, -1.05, .95), (1.05 * sx, -1.75, .85), f'Arm{s}', True),
                  (f'Jaw{s}', (.98 * sx, -1.85, .98), (.72 * sx, -2.6, .95), f'Fore{s}', True)]
        for i, (y, out) in enumerate(((-.25, 1.62), (.3, 1.8), (.85, 1.6))):
            up, lo = f'Leg{s}{i}', f'Shin{s}{i}'
            knee = Vector((1.18 * sx, y * 1.15, 1.28))
            bones += [(up, (.6 * sx, y, .78), knee, 'Hips', True),
                      (lo, knee, (out * sx, y * 1.5, 0), up, True)]
            legs[f'{s}{i}'] = (up, lo, None, (.4 * sx, 0, 1))
    rig = BeastRig('Tocsin', bones, col, legs)
    m = rk.MeshBuilder('TocsinBody')
    B, BL = {'Hips': 1}, {'Bell': 1}

    # Soft body, only seen when the bell is off its guard.
    m.ellipsoid((0, .05, .76), (.98, 1.05, .36), 'Shell', B, 22, 10, post=lump(.04))
    m.ellipsoid((0, .02, .62), (.86, .92, .28), 'Belly', B, 18, 8, keep=lambda d: d.z < .3)
    m.ellipsoid((0, .55, 1.1), (.66, .7, .52), 'Belly', B, 18, 10, post=lump(.05))
    for i in range(4):
        m.tube([(Vector((0, .55 + .08 * i, .95 + .19 * i)), .69 - .1 * i, .72 - .1 * i, B), (Vector((0, .56 + .08 * i, 1.0 + .19 * i)), .69 - .1 * i, .72 - .1 * i, B)],
               'BellyDark', 18, ref=(1, 0, 0), cap0=False, cap1=False)
    m.ellipsoid((0, .74, 1.62), (.2, .2, .2), 'Core', B, 10, 7)                                       # the heart it hides
    for i in range(9):   # spined front edge
        a = -math.pi / 2 + (i - 4) * .27
        c = Vector((.97 * math.cos(a), .05 + 1.03 * math.sin(a), .8))
        d = Vector((math.cos(a), math.sin(a), .25)).normalized()
        m.spike(c - d * .06, d.cross(Vector((0, 0, 1))).normalized() * .1, (0, 0, .09), c + d * .24, 'ShellDark', B)
    # Face: brow, mouth feelers and eyes on stalks.
    m.ellipsoid((0, -.84, .86), (.42, .24, .2), 'ShellDark', B, 14, 7)
    for sx in (-1, 1):
        for k in range(3):
            m.tube([((.08 * sx + .09 * k * sx, -1.0, .74), .045, .04, {'Mouth': 1}), ((.1 * sx + .1 * k * sx, -1.12, .55), .035, .03, {'Mouth': 1})], 'Belly', 6,
                   ref=(1, 0, 0), tip=((.06 * sx + .08 * k * sx, -1.1, .36), {'Mouth': 1}))
        m.tube([((.12 * sx, -1.0, .84), .02, .02, B), ((.5 * sx, -1.5, 1.35), .014, .014, B), ((.95 * sx, -1.6, 1.62), .008, .008, B)], 'BellyDark', 5, ref=(0, 0, 1))
    for s, sx in SIDES:
        w = {f'Stalk{s}': 1}
        m.tube([((.2 * sx, -.86, .96), .085, .085, B), ((.26 * sx, -.96, 1.22), .07, .07, w), ((.3 * sx, -1.03, 1.4), .075, .075, w)], ['ShellDark', 'Shell'], 9, ref=(1, 0, 0))
        m.ellipsoid((.31 * sx, -1.06, 1.5), (.15, .15, .15), 'Ink', w, 12, 8)
        m.ellipsoid((.315 * sx, -1.11, 1.51), (.125, .12, .125), 'Glow', w, 12, 8)
        m.ellipsoid((.32 * sx, -1.225, 1.51), (.028, .02, .085), 'Ink', w, 6, 5)
        m.ellipsoid((.31 * sx, -1.03, 1.58), (.17, .16, .1), 'Shell', w, 12, 6, keep=lambda d: d.z > -.1)   # angry lid
        # Great claws.
        a, b, c = rig.head[f'Arm{s}'], rig.head[f'Fore{s}'], rig.head[f'Jaw{s}']
        A, F, J = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Jaw{s}': 1}
        m.tube([(a, .22, .2, B), (a.lerp(b, .5), .24, .22, A), (b, .19, .18, {f'Arm{s}': .5, f'Fore{s}': .5})], 'Shell', 12, ref=(0, 0, 1))
        m.ellipsoid(b, (.25, .23, .22), 'ShellDark', {f'Arm{s}': .5, f'Fore{s}': .5}, 10, 7)
        m.tube([(b, .2, .19, F), (b.lerp(c, .55), .36, .3, F), (c, .42, .33, F)], ['Shell', 'Shell'], 14, ref=(0, 0, 1))
        k = 1.12 if s == 'R' else .94     # one claw is the hammer
        tip = Vector((.62 * sx, -2.75 * (.98 if s == 'L' else 1.02), .62))
        low = [(c + Vector((0, .1, -.06)), .4 * k, .27, F), (Vector((.98 * sx, -2.25, .7)), .3 * k, .22, F), (Vector((.82 * sx, -2.55, .64)), .18, .14, F)]
        m.tube(low, ['Shell', 'Belly'], 12, ref=(0, 0, 1), tip=(tip, F))
        top = [(c + Vector((0, .02, .12)), .33 * k, .2, J), (Vector((1.02 * sx, -2.25, 1.2)), .27 * k, .17, J), (Vector((.86 * sx, -2.6, 1.12)), .15, .11, J)]
        m.tube(top, ['ShellDark', 'Shell'], 12, ref=(0, 0, 1), tip=(tip + Vector((.02 * sx, .02, .28)), J))
        for i in range(4):
            p = Vector(((1.0 - .07 * i) * sx, -2.12 - .15 * i, .9 - .02 * i))
            m.spike(p + Vector((0, 0, -.06)), (.07, 0, 0), (0, .06, 0), p + Vector((0, 0, .09)), 'Barnacle', F)
        for i in range(3):
            p = c.lerp(b, .15 + .3 * i) + Vector((.3 * sx, 0, .2))
            m.spike(p, (.06, .06, 0), (0, 0, .07), p + Vector((.2 * sx, -.02, .16)), 'ShellDark', F)
        for i in range(3):
            up, lo = f'Leg{s}{i}', f'Shin{s}{i}'
            h, kn, ft = rig.head[up], rig.head[lo], rig.tail[lo]
            m.tube([(h, .2, .17, {up: .6, 'Hips': .4}), (h.lerp(kn, .5), .19, .16, {up: 1}), (kn, .13, .12, {up: .5, lo: .5})], 'Shell', 10, ref=(0, 1, 0))
            m.ellipsoid(kn, (.17, .15, .15), 'ShellDark', {up: .5, lo: .5}, 9, 6)
            m.spike(kn + Vector((0, 0, .08)), (.07, 0, 0), (0, .07, 0), kn + Vector((.1 * sx, 0, .34)), 'Barnacle', {up: .5, lo: .5})
            m.tube([(kn, .14, .12, {up: .3, lo: .7}), (kn.lerp(ft, .45), .12, .1, {lo: 1}), (kn.lerp(ft, .7), .08, .07, {lo: 1})], ['Shell', 'ShellDark'], 9, ref=(0, 1, 0), tip=(ft, {lo: 1}))

    # The bell it wears: mouth down over the body, leaning back a little.
    lean = Matrix.Rotation(-.17, 3, 'X')
    C = Vector((0, .5, 3.1))

    def at(x, y, z):
        return C + lean @ Vector((x, y, z))
    prof = [(0, .2), (-.06, .5), (-.22, .74), (-.55, .86), (-1.15, .97), (-1.6, 1.12), (-1.98, 1.32), (-2.22, 1.56), (-2.3, 1.56)]

    def bell_ring(z0, r0, z1, r1, mat, caps=(False, False), rows=None):
        rows = rows or [(z0, r0), (z1, r1)]
        m.tube([(at(0, 0, z), r, r, BL) for z, r in rows], mat, 28, ref=(1, 0, 0), cap0=caps[0], cap1=caps[1])
    bell_ring(0, 0, 0, 0, 'Bronze', (True, False), prof)
    bell_ring(0, 0, 0, 0, 'BronzeDark', (False, True), [(-2.3, 1.56), (-2.2, 1.44), (-1.9, 1.2), (-1.2, .9), (-.5, .78)])
    for z, r, mat, h in ((-.5, .9, 'Brass', .06), (-.62, .905, 'Verdigris', .05), (-1.72, 1.2, 'Brass', .07), (-1.86, 1.27, 'Verdigris', .05), (-2.2, 1.6, 'Brass', .1)):
        bell_ring(z + h / 2, r, z - h / 2, r + .02, mat)
    for i in range(12):   # cast relief: a ring of little ringers
        a = TAU * i / 12
        d = Vector((math.cos(a), math.sin(a), 0))
        p = at(*(d * 1.0 + Vector((0, 0, -1.2))))
        m.ellipsoid(p, (.09, .09, .22), 'Brass' if i % 2 else 'Verdigris', BL, 8, 6)
        if i % 2:
            m.ellipsoid(p + Vector((0, 0, .25)), (.07, .07, .07), 'Brass', BL, 7, 5)
    for sx in (1, -1):   # broken yoke like a crown
        m.tube([(at(.12 * sx, 0, -.03), .1, .1, BL), (at(.3 * sx, 0, .2), .1, .1, BL), (at(.14 * sx, 0, .42), .09, .09, BL)], 'BronzeDark', 8, ref=(0, 1, 0))
    m.tube([(at(-.75, 0, .5), .14, .14, BL), (at(.6, 0, .42), .14, .14, BL)], 'BellyDark', 8, ref=(0, 0, 1), tip=(at(.95, .04, .3), BL))
    crack = [(.52, -.9, -.6), (.66, -.86, -.95), (.5, -1.02, -1.2), (.72, -.98, -1.5), (.6, -1.22, -1.85)]
    for p, q in zip(crack, crack[1:]):
        m.tube([(at(*p), .035, .02, BL), (at(*q), .03, .02, BL)], 'Ink', 5, ref=(1, 0, 0))
    for i in range(17):   # barnacles and weed from years under the leaking roof
        a, z = i * 2.4 + .4, -.45 - 1.6 * ((i * 7) % 17) / 17
        r = .92 + .42 * max(0, (-z - 1.1)) ** 1.2
        p = at(r * math.cos(a), r * math.sin(a), z)
        if i % 3 == 0:
            m.tube([(p, .07, .07, BL), (p + Vector((.02, .02, -.35)), .05, .02, BL)], 'Weed', 5, ref=(1, 0, 0), tip=(p + Vector((0, .02, -.75)), BL))
        else:
            d = Vector((math.cos(a), math.sin(a), .1))
            m.tube([(p - d * .05, .1, .1, BL), (p + d * .09, .055, .055, BL)], 'Barnacle', 6, ref=(0, 0, 1))
    m.finalize(mats, rig.obj, col, sharp_angle=44)

    acts = rk.Actions()
    FEET = [(s + str(i), sx, i) for s, sx in SIDES for i in range(3)]

    def arms(yaw=0, pitch=0, fore=0, jaw=0):
        p = {}
        for s, sx in SIDES:
            p |= {f'Arm{s}.yaw': yaw * sx, f'Arm{s}.pitch': pitch, f'Fore{s}.yaw': fore * sx, f'Jaw{s}.pitch': -jaw}
        return p

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        return add(arms(0, 2 * math.sin(a), 0, 9 + 8 * math.sin(a)), {
            'hips.z': .04 * math.sin(a), 'Bell.pitch': 1.6 * math.sin(a - .5), 'Bell.side': 1.4 * math.sin(a), 'Mouth.pitch': 12 * math.sin(3 * a),
            'StalkL.side': 6 * math.sin(a + 1), 'StalkR.side': 6 * math.sin(a), 'StalkL.pitch': 7 * math.sin(2 * a), 'StalkR.pitch': -7 * math.sin(2 * a)})

    @acts.add('Scuttle', 16, loop=True)
    def scuttle(f):   # sideways to its left (+X), authored at 3.4 m/s
        a = TAU * f / 16
        p = add(arms(-6, -8, 0, 14 + 8 * math.sin(2 * a)), {'hips.z': .05 * math.cos(2 * a), 'Hips.side': 4 * math.sin(a), 'Bell.side': -7 * math.sin(a - .6), 'Bell.pitch': 3 * math.sin(2 * a)})
        for leg, sx, i in FEET:
            q = {}
            stride(q, leg, f / 16 + (.5 if (i + (sx > 0)) % 2 else 0), .5, 3.4 * 16 / 30, .3)
            p[leg + '.x'], p[leg + '.z'] = -q[leg + '.y'], q[leg + '.z']
        return p

    @acts.add('Walk', 20, loop=True)
    def walk(f):   # straight on, authored at 2 m/s
        a = TAU * f / 20
        p = add(arms(4, -10, 0, 12 + 10 * math.sin(2 * a)), {'hips.z': .05 * math.cos(2 * a), 'Hips.yaw': 3 * math.cos(a), 'Bell.side': 5 * math.sin(a), 'Bell.pitch': 4 * math.sin(2 * a)})
        for leg, sx, i in FEET:
            stride(p, leg, f / 20 + (.5 if (i + (sx > 0)) % 2 else 0), .55, 2 * 20 / 30, .26)
        return p

    OPEN = P(arms(34, -26, 26, 46), {'hips.y': .22, 'hips.z': .12, 'Hips.pitch': -9, 'Bell.pitch': 5})
    CLAP = P(arms(-24, 4, -22, -4), {'hips.y': -.36, 'hips.z': -.06, 'Hips.pitch': 7, 'Bell.pitch': -7})

    @acts.add('Snap', 34)
    def snap(f):   # both claws clap shut from frame 15 to 18
        return rk.sample([(0, idle(0), 'out'), (8, OPEN), (13, P(OPEN, hips__y=.28), 'in'), (16, CLAP, 'out'), (21, P(CLAP, hips__y=-.3)), (34, idle(0))], f)

    TALL = P(arms(16, -34, 0, 30), {'hips.z': .5, 'Hips.pitch': -7, 'Bell.pitch': 6})
    # The bell stands on the floor, everything soft is under it. Hips drop by .72, the bell loses its lean.
    SHUT = P(arms(-52, 26, -54, 0), {'hips.z': -.62, 'Hips.pitch': 0, 'Bell.pitch': 10, 'StalkL.pitch': 62, 'StalkR.pitch': 62})
    for leg, sx, i in FEET:
        SHUT |= {leg + '.x': (-.72, -.9, -.72)[i] * sx, leg + '.y': (.12, 0, -.14)[i], leg + '.z': .04}

    @acts.add('Toll', 46)
    def toll(f):   # rears up on its toes; the rim strikes the floor on frame 26
        return rk.sample([(0, idle(0), 'out'), (12, TALL), (21, P(TALL, hips__z=.56), 'in'), (26, P(SHUT, hips__z=-.68), 'out'), (30, P(SHUT, hips__z=-.58)), (36, SHUT), (46, SHUT)], f)

    @acts.add('Shut', 24, loop=True)
    def shut(f):   # hums on the floor
        a = TAU * f / 24
        return add(P(SHUT), {'Bell.side': 1.1 * math.sin(3 * a), 'Bell.pitch': .9 * math.sin(4 * a)})

    @acts.add('Spin', 12, loop=True)
    def spin(f):
        a = TAU * f / 12
        return P(SHUT, hips__z=-.52 + .03 * math.sin(a), Bell__side=4 * math.sin(a), Bell__pitch=10 + 4 * math.cos(a), Hips__yaw=360 * f / 12)

    @acts.add('Unshut', 22)
    def unshut(f):
        return rk.sample([(0, SHUT, 'out'), (10, P(TALL, hips__z=.2)), (22, idle(0))], f)

    # Rung: the blow throws the bell off its balance and lays the soft body open.
    OVER = P(arms(26, 22, 12, 34), {'hips.z': -.46, 'Hips.pitch': -9, 'Hips.side': 3, 'Hinge.pitch': -76, 'Bell.side': 6, 'StalkL.side': 26, 'StalkR.side': -26, 'StalkL.pitch': 24,
                                    'StalkR.pitch': 24, 'Mouth.pitch': -24})
    for leg, sx, i in FEET:
        OVER |= {leg + '.x': .34 * sx, leg + '.y': (-.2, 0, .2)[i]}

    @acts.add('Topple', 26)
    def topple(f):
        jolt = P(OPEN, {'hips.z': .16, 'Hinge.pitch': -22, 'Bell.pitch': 0, 'Bell.side': 12, 'hips.y': .2})
        return rk.sample([(0, P(SHUT, hips__z=-.3), 'out'), (5, jolt, 'in'), (13, P(OVER, Hinge__pitch=-90, hips__z=-.54), 'out'), (18, P(OVER, Hinge__pitch=-70)), (26, OVER)], f)

    @acts.add('Dizzy', 48, loop=True)
    def dizzy(f):
        a = TAU * f / 48
        return add(P(OVER), {'hips.z': .03 * math.sin(2 * a), 'StalkL.side': 16 * math.sin(a), 'StalkR.side': 16 * math.sin(a + .8), 'StalkL.pitch': 14 * math.cos(a), 'StalkR.pitch': 14 * math.cos(a + .8),
                             'Bell.side': 2.4 * math.sin(2 * a), 'ArmL.pitch': 5 * math.sin(a), 'ArmR.pitch': -5 * math.sin(a), 'Mouth.pitch': 12 * math.sin(3 * a)})

    @acts.add('Hurt', 12)
    def hurt(f):
        return rk.sample([(0, dizzy(0), 'out'), (3, P(OVER, hips__z=-.58, Hips__pitch=8, Hinge__pitch=-92, StalkL__pitch=-20, StalkR__pitch=-26)), (12, dizzy(0))], f)

    @acts.add('Recover', 28)
    def recover(f):   # heaves the bell back over itself on frame 16
        return rk.sample([(0, dizzy(0), 'out'), (9, P(OVER, hips__z=-.2, Hinge__pitch=-90)), (16, {'hips.z': -.2, 'Bell.pitch': 16, 'Hips.pitch': 5}), (21, {'hips.z': .04, 'Bell.pitch': -5}), (28, idle(0))], f)

    @acts.add('Roar', 66)
    def roar(f):   # a bell on the floor stirs, lifts, and claps its claws overhead (frames 40 and 48)
        threat = P(arms(8, -78, 22, 50), {'hips.z': .46, 'Hips.pitch': -12, 'Bell.pitch': 4, 'Mouth.pitch': -30})
        closed = P(threat, ArmL__yaw=-20, ArmR__yaw=20, JawL__pitch=0, JawR__pitch=0)
        p = rk.sample([(0, SHUT), (10, P(SHUT, hips__z=-.56, Bell__side=5)), (15, P(SHUT, Bell__side=-6)), (20, SHUT, 'in'), (32, threat), (37, P(threat, hips__z=.52), 'in'), (40, closed, 'out'),
                       (44, threat, 'in'), (48, closed, 'out'), (54, threat), (66, idle(0))], f)
        return p

    @acts.add('Death', 84)
    def death(f):   # the bell slides off and rolls away from the curled body; it lands on frame 50
        curl = P(arms(-40, 30, -60, 0), {'hips.z': -.5, 'Hips.side': 0, 'Hinge.pitch': -96, 'Bell.side': 12, 'hips.y': -.2, 'StalkL.pitch': 70, 'StalkR.pitch': 70, 'Mouth.pitch': 20})
        for leg, sx, i in FEET:
            curl |= {leg + '.free': 1, leg + '.x': -1.0 * sx, leg + '.z': .72, leg + '.y': (.25, 0, -.3)[i]}
        reel = P(OPEN, {'hips.z': .3, 'Hips.pitch': -16, 'Hinge.pitch': -34, 'Bell.pitch': 0, 'StalkL.pitch': -30, 'StalkR.pitch': -30})
        p = rk.sample([(0, dizzy(0), 'out'), (12, reel), (26, P(reel, hips__z=.36, Hips__side=8), 'in'), (40, P(curl, hips__z=-.3, Hinge__pitch=-60, Hips__side=-6)), (50, P(curl, Hinge__pitch=-104)),
                       (56, P(curl, Hinge__pitch=-90)), (64, curl), (84, curl)], f)
        k = smoothstep(14, 20, f) * (1 - smoothstep(26, 34, f))
        return add(p, {'Hips.yaw': 5 * k * math.sin(f * 1.7), 'Bell.side': 6 * k * math.sin(f * 1.3)})

    finish('Tocsin', rig, acts, ortho=6.6, center_z=1.5)


# ----------------------------------------------------------------------------
# Vesper, the Belfry Bat
# ----------------------------------------------------------------------------
def build_vesper():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Fur': (.23, .17, .33), 'FurLight': (.42, .32, .52), 'FurPale': (.84, .74, .80), 'Skin': (.46, .16, .28), 'SkinDark': (.26, .09, .22),
                              'Bone': (.92, .84, .66), 'Gold': (.96, .70, .28), 'Bronze': (.66, .43, .20), 'Ink': (.06, .04, .08), 'Maw': (.62, .13, .2),
                              'Glow': (1, .78, .3), 'Core': (.80, .52, 1)}, metal={'Gold': .5, 'Bronze': .45})
    bones = [('Root', (0, 0, -1), (0, 0, -.8), None, False),
             ('Hips', (0, 0, 0), (0, 0, .35), 'Root', True),
             ('Chest', (0, -.08, .3), (0, -.12, .75), 'Hips', True),
             ('Head', (0, -.3, .78), (0, -.75, .95), 'Chest', True),
             ('Jaw', (0, -.5, .72), (0, -.95, .6), 'Head', True),
             ('Tail', (0, .22, -.3), (0, .55, -.75), 'Hips', True)]
    W = {'Sho': (.38, 0, .55), 'Elb': (1.15, .16, .85), 'Wri': (1.95, -.18, 1.12), 'F1': (3.35, .05, .72), 'F2': (2.95, .32, -.35), 'F3': (2.05, .42, -.95), 'Foot': (.34, .28, -.95)}
    pt = {}
    for s, sx in SIDES:
        q = pt[s] = {k: Vector((v[0] * sx, v[1], v[2])) for k, v in W.items()}
        bones += [(f'Ear{s}', (.2 * sx, -.3, 1.08), (.42 * sx, -.16, 1.75), 'Head', True),
                  (f'Arm{s}', q['Sho'], q['Elb'], 'Chest', True), (f'Fore{s}', q['Elb'], q['Wri'], f'Arm{s}', True),
                  (f'FinA{s}', q['Wri'], q['F1'], f'Fore{s}', True), (f'FinB{s}', q['Wri'], q['F2'], f'Fore{s}', True), (f'FinC{s}', q['Wri'], q['F3'], f'Fore{s}', True),
                  (f'Leg{s}', (.2 * sx, .1, -.35), q['Foot'], 'Hips', True)]
    rig = BeastRig('Vesper', bones, col, {})
    m = rk.MeshBuilder('VesperBody')
    H, C, HD, JW = {'Hips': 1}, {'Chest': 1}, {'Head': 1}, {'Jaw': 1}

    def trunk(p):
        return rk.chain_weights(p.z, [('Hips', 0), ('Chest', .5)])
    m.tube([((0, .12, -.55), .2, .2, trunk), ((0, .08, -.3), .4, .36, trunk), ((0, 0, .1), .5, .44, trunk), ((0, -.08, .5), .52, .46, trunk), ((0, -.18, .8), .36, .34, trunk)], 'Fur', 18, ref=(1, 0, 0))
    for i in range(52):   # shaggy ruff
        a, z = i * 2.4, -.4 + 1.2 * ((i * 11) % 52) / 52
        r = .46 if z > -.1 else .36
        front = math.sin(a) < -.35
        c = Vector((r * math.cos(a), -.02 + .92 * r * math.sin(a) - .12 * z, z))
        d = Vector((math.cos(a) * .5, math.sin(a) * .5, -.75)).normalized()
        m.spike(c, d.cross(Vector((0, 0, 1))).normalized() * .12, Vector((math.cos(a), math.sin(a), 0)) * .07, c + d * .34, 'FurPale' if front and z > .1 else 'FurLight' if i % 3 else 'Fur', trunk)
    # Head: blunt snout with a leaf nose, needle teeth, lantern eyes.
    m.ellipsoid((0, -.42, .94), (.36, .4, .33), 'Fur', HD, 18, 11, post=lump(.03, 2))
    m.ellipsoid((0, -.72, .86), (.2, .2, .16), 'FurLight', HD, 12, 7)
    m.ellipsoid((0, -.66, .74), (.17, .2, .07), 'Maw', HD, 12, 5)
    m.spike((0, -.88, .9), (.11, 0, 0), (0, .05, 0), (0, -.86, 1.2), 'Skin', HD)
    for sx in (1, -1):
        m.ellipsoid((.05 * sx, -.92, .89), (.026, .02, .03), 'Ink', HD, 6, 4)
        m.ellipsoid((.18 * sx, -.72, 1.05), (.105, .07, .1), 'Ink', HD, 10, 6)
        m.ellipsoid((.185 * sx, -.76, 1.055), (.082, .055, .078), 'Glow', HD, 10, 6)
        m.ellipsoid((.19 * sx, -.815, 1.055), (.02, .015, .058), 'Ink', HD, 6, 4)
        m.spike((.12 * sx, -.7, 1.17), (.1, 0, 0), (0, .05, .04), (.36 * sx, -.62, 1.28), 'FurPale', HD)
        m.spike((.075 * sx, -.86, .78), (.026, 0, 0), (0, .024, 0), (.065 * sx, -.87, .6), 'Bone', HD)
        m.spike((.13 * sx, -.76, .77), (.02, 0, 0), (0, .02, 0), (.13 * sx, -.77, .67), 'Bone', HD)
    m.ellipsoid((0, -.66, .7), (.17, .23, .09), 'Fur', JW, 12, 6, keep=lambda d: d.z < .25)
    m.ellipsoid((0, -.66, .715), (.14, .19, .03), 'Maw', JW, 10, 4)
    for sx in (1, -1):
        m.spike((.08 * sx, -.83, .7), (.018, 0, 0), (0, .018, 0), (.075 * sx, -.84, .82), 'Bone', JW)
    for s, sx in SIDES:   # vast ears with ribs
        e, base, tip = {f'Ear{s}': 1}, Vector((.2 * sx, -.3, 1.1)), Vector((.52 * sx, -.1, 2.0))
        out = [base + Vector((-.14 * sx, -.02, .02)), base + Vector((-.06 * sx, -.06, .5)), tip, base + Vector((.46 * sx, .04, .42)), base + Vector((.24 * sx, .02, .02))]
        mid = base + Vector((.1 * sx, .16, .4))
        for a, b in zip(out, out[1:]):
            m.face([m.vert(q, e) for q in (a, b, mid)], 'Skin', outward=mid + Vector((0, 5, 0)))
            m.face([m.vert(q + Vector((0, .03, 0)), e) for q in (a, b, mid)], 'Fur', outward=mid - Vector((0, 5, 0)))
        m.tube([(out[0], .03, .03, e), (out[1], .03, .03, e)], 'FurLight', 5, ref=(0, 1, 0), tip=(tip, e))
        for q in (out[1].lerp(tip, .5), out[3]):
            m.tube([(base + Vector((.05 * sx, .1, .12)), .015, .015, e), (q, .01, .01, e)], 'SkinDark', 4, ref=(0, 1, 0))
        m.tube([(Vector((.36 * sx, -.2, 1.42)) + Vector((.07 * math.cos(t) * sx, 0, .07 * math.sin(t))), .016, .016, e) for t in [TAU * k / 10 for k in range(11)]], 'Gold', 5, ref=(0, 1, 0), cap0=False, cap1=False)

    # The stolen vesper bell at her throat.
    B0 = Vector((0, -.52, .46))
    m.tube([(Vector((.42 * math.cos(t), -.12 + .4 * math.sin(t), .66 + .1 * math.sin(t))), .045, .045, C) for t in [TAU * k / 18 for k in range(19)]], 'Gold', 6, ref=(0, 0, 1), cap0=False, cap1=False)
    lathe(m, [(0, .03), (-.03, .1), (-.14, .14), (-.28, .18), (-.38, .25), (-.4, .25)], 'Bronze', C, 16, B0, cap1=False)
    lathe(m, [(-.4, .25), (-.3, .19)], 'Ink', C, 16, B0, cap0=False)
    lathe(m, [(-.32, .215), (-.36, .24)], 'Gold', C, 16, B0, cap0=False, cap1=False)
    m.ellipsoid(B0 + Vector((0, 0, -.42)), (.11, .11, .11), 'Core', C, 10, 7)

    for s, sx in SIDES:
        q = pt[s]
        AR, FO = {f'Arm{s}': 1}, {f'Fore{s}': 1}
        FN = {k: {f'Fin{k}{s}': 1} for k in 'ABC'}
        m.tube([(q['Sho'], .16, .16, {'Chest': .5, f'Arm{s}': .5}), (q['Sho'].lerp(q['Elb'], .5), .12, .12, AR), (q['Elb'], .085, .085, {f'Arm{s}': .5, f'Fore{s}': .5})], 'Fur', 9, ref=(0, 1, 0))
        m.tube([(q['Elb'], .085, .085, {f'Arm{s}': .5, f'Fore{s}': .5}), (q['Wri'], .065, .065, FO)], 'FurLight', 8, ref=(0, 1, 0))
        m.tube([(q['Wri'], .05, .05, FO), (q['Wri'] + Vector((.02 * sx, -.12, .16)), .04, .04, FO)], 'Bone', 6, ref=(1, 0, 0), tip=(q['Wri'] + Vector((-.04 * sx, -.34, .2)), FO))
        for k, end in (('A', 'F1'), ('B', 'F2'), ('C', 'F3')):
            mid = q['Wri'].lerp(q[end], .5) + Vector((.06 * sx, 0, .05))
            m.tube([(q['Wri'], .05, .05, FN[k]), (mid, .036, .036, FN[k])], 'Skin', 6, ref=(0, 1, 0), tip=(q[end], FN[k]))
            m.ellipsoid(mid, (.055, .055, .055), 'Gold', FN[k], 7, 5)

        # Membranes: strips between two edges, sagging in the middle and scalloped at the rim.
        def sheet(edge0, edge1, n=5, sag=.1, scallop=.16):
            """edge: function t -> (point, weights) from the root (0) to the rim (1)."""
            grid = []
            for i in range(n + 1):
                row = []
                for j in range(5):
                    u, t = j / 4, i / n
                    t = t * (1 - scallop * math.sin(math.pi * u))
                    (p0, w0), (p1, w1) = edge0(t), edge1(t)
                    w = {}
                    for ww, kk in ((w0, 1 - u), (w1, u)):
                        for b, v in ww.items():
                            w[b] = w.get(b, 0) + v * kk
                    row.append((p0.lerp(p1, u) + Vector((0, sag * math.sin(math.pi * u) * math.sin(math.pi * min(1, i / n + .2)), 0)), w))
                grid.append(row)
            for i in range(n):
                for j in range(4):
                    cell = [grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]]
                    c = sum((x[0] for x in cell), Vector()) / 4
                    mat = 'Skin' if i < n - 1 else 'SkinDark'
                    m.face([m.vert(x[0] + Vector((0, -.008, 0)), x[1]) for x in cell], mat, outward=c + Vector((0, 9, 0)))
                    m.face([m.vert(x[0] + Vector((0, .008, 0)), x[1]) for x in cell], mat, outward=c - Vector((0, 9, 0)))

        def line(a, b, w0, w1=None):
            return lambda t: (a.lerp(b, t), w0 if w1 is None else {k: v for d, kk in ((w0, 1 - t), (w1, t)) for k, v in ((x, y * kk) for x, y in d.items())})
        sheet(line(q['Wri'], q['F1'], FN['A']), line(q['Wri'], q['F2'], FN['B']))
        sheet(line(q['Wri'], q['F2'], FN['B']), line(q['Wri'], q['F3'], FN['C']))
        flank, hip = Vector((.42 * sx, .08, .3)), Vector((.3 * sx, .22, -.75))

        def body_edge(t):
            return flank.lerp(hip, t), trunk(flank.lerp(hip, t))

        def arm_edge(t):   # along the arm at the top, the third finger at the rim
            top, rim = q['Elb'], q['F3'].lerp(q['Elb'], .22)
            return top.lerp(rim, t), {f'Fore{s}': .55 + .2 * (1 - t), f'FinC{s}': .45 * t + .001, f'Arm{s}': .4 * (1 - t) + .001}
        sheet(body_edge, arm_edge, scallop=.2)
        sheet(arm_edge, lambda t: (q['Wri'].lerp(q['F3'], t), FN['C']), scallop=.1, sag=.05)
        tri = [(q['Sho'], C), (q['Elb'], AR), (flank, C)]
        for off, o in ((-.01, 9), (.01, -9)):
            m.face([m.vert(p + Vector((0, off, 0)), w) for p, w in tri], 'Skin', outward=tri[0][0] + Vector((0, o, 0)))
        L = {f'Leg{s}': 1}
        m.tube([((.2 * sx, .1, -.35), .13, .13, H), ((.28 * sx, .22, -.68), .08, .08, L), (q['Foot'], .05, .05, L)], 'Fur', 8, ref=(0, 1, 0))
        for k in (-1, 0, 1):
            b = q['Foot'] + Vector((.05 * k, -.02, 0))
            m.tube([(b, .03, .03, L), (b + Vector((.02 * k, -.12, -.1)), .024, .024, L)], 'Bone', 5, ref=(1, 0, 0), tip=(b + Vector((.02 * k, -.12, -.26)), L))
    for a, b in ((-1, 1),):   # tail skin
        tw = {'Tail': 1}
        pts = [(Vector((.3, .22, -.7)), H), (Vector((-.3, .22, -.7)), H), (Vector((-.12, .5, -1.15)), tw), (Vector((.12, .5, -1.15)), tw)]
        for off, o in ((-.01, 9), (.01, -9)):
            m.face([m.vert(p + Vector((0, off, 0)), w) for p, w in pts], 'SkinDark', outward=Vector((0, o, -.9)))
    m.tube([((0, .24, -.4), .09, .09, H), ((0, .45, -.85), .05, .05, tw)], 'Fur', 7, ref=(1, 0, 0), tip=((0, .56, -1.3), tw))
    m.finalize(mats, rig.obj, col, sharp_angle=50)

    acts = rk.Actions()

    def wings(arm=0, fore=0, fin=0, arm_yaw=0, fore_yaw=0, fin_yaw=0, spread=0):
        """Degrees upwards (side) and forwards (yaw), the same on both sides. spread closes (-) or opens the fingers."""
        p = {}
        for s, sx in SIDES:
            p |= {f'Arm{s}.side': -arm * sx, f'Fore{s}.side': -fore * sx, f'Arm{s}.yaw': -arm_yaw * sx, f'Fore{s}.yaw': -fore_yaw * sx}
            for k, n in (('A', 1), ('B', 0), ('C', -1)):
                p |= {f'Fin{k}{s}.side': -(fin + spread * n) * sx, f'Fin{k}{s}.yaw': -fin_yaw * sx}
        return p

    def flap(a, k=1.0):
        down = math.cos(a)
        return add(wings(26 * k * down + 6, 14 * k * math.cos(a - .7) - 4, 16 * k * math.cos(a - 1.3), 6 * k * math.sin(a), 0, 10 * k * math.sin(a - .8)),
                   {'hips.z': -.16 * k * math.cos(a + .35), 'Hips.pitch': 12 + 3 * math.sin(a), 'Chest.pitch': 4 * math.cos(a), 'Head.pitch': -14 - 3 * math.sin(a),
                    'LegL.pitch': 24 + 6 * math.sin(a), 'LegR.pitch': 24 + 6 * math.sin(a), 'Tail.pitch': 10 * math.sin(a - .8), 'EarL.pitch': 4 * math.sin(a), 'EarR.pitch': 4 * math.sin(a)})

    @acts.add('Idle', 24, loop=True)
    def idle(f):   # hovering flap
        return flap(TAU * f / 24)

    @acts.add('Glide', 30, loop=True)
    def soar(f):   # leaning into a dive
        a = TAU * f / 30
        return add(wings(4 + 3 * math.sin(a), -8, -10 + 3 * math.sin(a), -16, -10, -14, 4), {'Hips.pitch': 58, 'Head.pitch': -44, 'LegL.pitch': 34, 'LegR.pitch': 34, 'Tail.pitch': 20, 'EarL.pitch': 24,
                                                                                              'EarR.pitch': 24, 'Jaw.pitch': 16})

    COIL = P(wings(38, 26, 20, -20, -10, 0, -4), {'Hips.pitch': -14, 'hips.y': .3, 'hips.z': .2, 'Head.pitch': -6, 'EarL.pitch': 16, 'EarR.pitch': 16})
    CRY = P(wings(-6, 12, -4, 34, 22, 18, 6), {'Hips.pitch': 16, 'hips.y': -.25, 'Head.pitch': -26, 'Jaw.pitch': 38, 'EarL.pitch': -14, 'EarR.pitch': -14, 'LegL.pitch': 10, 'LegR.pitch': 10})

    @acts.add('Screech', 48)
    def screech(f):   # draws in, then howls from frame 16 to 38
        p = rk.sample([(0, flap(0), 'out'), (12, COIL, 'in'), (16, CRY, 'out'), (38, P(CRY, hips__y=-.16)), (48, flap(0))], f)
        k = smoothstep(14, 18, f) * (1 - smoothstep(36, 40, f))
        return add(p, {'Head.side': 3 * k * math.sin(f * 2.6), 'Jaw.pitch': 5 * k * math.sin(f * 3.1), 'ArmL.side': 5 * k * math.sin(f * 1.6), 'ArmR.side': -5 * k * math.sin(f * 1.6)})

    @acts.add('Spit', 20)
    def spit(f):   # a ring of sound leaves on frame 7
        return rk.sample([(0, flap(0), 'out'), (4, P(COIL, Hips__pitch=-4), 'in'), (7, CRY, 'out'), (12, P(CRY, Jaw__pitch=20)), (20, flap(0))], f)

    # Hidden behind her own wings.
    FOLD = P(wings(14, -52, -50, 62, 74, 38, -13), {'Hips.pitch': 2, 'Head.pitch': 14, 'LegL.pitch': 12, 'LegR.pitch': 12, 'EarL.pitch': 26, 'EarR.pitch': 26})

    @acts.add('Wrap', 40, loop=True)
    def wrap(f):
        a = TAU * f / 40
        return add(P(FOLD), {'hips.z': .06 * math.sin(a), 'ArmL.side': -2 * math.sin(a), 'ArmR.side': 2 * math.sin(a), 'Hips.side': 2 * math.sin(a)})

    @acts.add('Perch', 80, loop=True)
    def perch(f):   # asleep, upside down
        a = TAU * f / 80
        return add(P(FOLD, Hips__pitch=180, Head__pitch=20), {'ArmL.side': -1.6 * math.sin(a), 'ArmR.side': 1.6 * math.sin(a), 'EarL.yaw': 6 * max(0, math.sin(3 * a)), 'Head.yaw': 3 * math.sin(a)})

    @acts.add('Wake', 54)
    def wake(f):   # lets go of the beam on frame 14, opens her wings and howls from 34
        drop = P(FOLD, Hips__pitch=90, hips__z=-.2)
        p = rk.sample([(0, perch(0)), (9, P(perch(0), {'EarL.pitch': -10, 'EarR.pitch': -10, 'Head.pitch': -20})), (14, P(perch(0), hips__z=-.1), 'in'), (22, drop, 'in'), (28, COIL, 'in'), (34, CRY, 'out'),
                       (46, P(CRY, hips__y=-.1)), (54, flap(0))], f)
        return p

    SPLAY = P(wings(-34, 22, -8, -8, -20, -22, 8), {'hips.z': -.06, 'Hips.pitch': 62, 'Head.pitch': -30, 'Jaw.pitch': 14, 'LegL.pitch': 40, 'LegR.pitch': 40, 'EarL.side': 26, 'EarR.side': -26})

    @acts.add('Fall', 20, loop=True)
    def fall(f):
        a = TAU * f / 20
        p = add(wings(30, 24, 20, -20, -20, -10), {'Hips.pitch': 30 + 14 * math.sin(a), 'Hips.side': 20 * math.sin(a), 'Head.pitch': 24, 'Jaw.pitch': 24})
        return add(p, {'ArmL.side': 14 * math.sin(2 * a), 'ArmR.side': 14 * math.sin(2 * a + 1)})

    @acts.add('Dazed', 48, loop=True)
    def dazed(f):   # sprawled on the floor
        a = TAU * f / 48
        return add(P(SPLAY), {'Head.yaw': 13 * math.sin(a), 'Head.side': 8 * math.cos(a), 'Chest.pitch': 3 * math.sin(2 * a), 'ForeL.side': 6 * math.sin(2 * a), 'ForeR.side': -6 * math.sin(2 * a + 1),
                              'Jaw.pitch': 6 * math.sin(2 * a)})

    @acts.add('Hurt', 12)
    def hurt(f):
        return rk.sample([(0, dazed(0), 'out'), (3, P(SPLAY, Head__pitch=-56, Jaw__pitch=36, hips__z=.08, ArmL__side=14, ArmR__side=-14)), (12, dazed(0))], f)

    @acts.add('Rise', 28)
    def rise(f):   # one great wingbeat on frame 14 throws her back into the air
        up = P(wings(56, 20, 24, 0, 0, -8), {'Hips.pitch': 26, 'hips.z': -.1, 'Head.pitch': -20})
        beat = P(wings(-34, -16, -24, 10, 0, 10), {'Hips.pitch': 4, 'hips.z': .35, 'Head.pitch': -26, 'Jaw.pitch': 20})
        return rk.sample([(0, dazed(0), 'out'), (9, up, 'in'), (14, beat, 'out'), (28, flap(0))], f)

    @acts.add('Death', 70)
    def death(f):   # rears up, folds, and lies still from frame 44
        still = P(wings(-4, 4, 2, -6, -10, -14, 2), {'hips.z': -.1, 'Hips.pitch': 84, 'Head.pitch': -10, 'Head.side': 16, 'Jaw.pitch': 8, 'LegL.pitch': 46, 'LegR.pitch': 46, 'EarL.side': 40, 'EarR.side': -40})
        cry = P(CRY, {'hips.z': .5, 'Hips.pitch': -16})
        p = rk.sample([(0, dazed(0), 'out'), (12, cry), (26, P(cry, hips__z=.55), 'in'), (38, P(still, hips__z=-.04, Hips__pitch=70)), (44, still), (50, P(still, hips__z=-.1)), (56, still), (70, still)], f)
        k = smoothstep(10, 14, f) * (1 - smoothstep(24, 28, f))
        return add(p, {'Head.side': 6 * k * math.sin(f * 2.2)})

    finish('Vesper', rig, acts, ortho=7.4, center_z=.3)


# ----------------------------------------------------------------------------
# The Verger
# ----------------------------------------------------------------------------
def build_verger():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Robe': (.15, .17, .30), 'RobeDark': (.09, .10, .19), 'RobeTrim': (.80, .74, .60), 'Mail': (.35, .37, .46), 'Steel': (.58, .60, .66), 'SteelDark': (.29, .31, .39),
                              'Gold': (.95, .69, .27), 'Bronze': (.66, .43, .20), 'Wood': (.36, .22, .14), 'Leather': (.30, .17, .12), 'Ink': (.04, .03, .06), 'Bone': (.90, .84, .68),
                              'Paint': (.72, .16, .18), 'Glow': (.62, .85, 1), 'Core': (.55, .78, 1)}, metal={'Gold': .5, 'Bronze': .45, 'Steel': .4, 'SteelDark': .3, 'Mail': .25})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, 0, 1.25), (0, 0, 1.55), 'Root', True),
             ('Chest', (0, 0, 1.6), (0, 0, 2.25), 'Hips', True),
             ('Head', (0, -.06, 2.35), (0, -.08, 2.8), 'Chest', True),
             ('SkirtF', (0, -.3, 1.2), (0, -.62, .06), 'Hips', True),
             ('SkirtB', (0, .3, 1.2), (0, .8, .06), 'Hips', True),
             ('SkirtL', (.3, 0, 1.2), (.66, 0, .06), 'Hips', True),
             ('SkirtR', (-.3, 0, 1.2), (-.66, 0, .06), 'Hips', True),
             ('Cape', (0, .28, 2.2), (0, .62, .9), 'Chest', True)]
    J = {'L': [(.42, 0, 2.18), (.66, -.12, 1.72), (.52, -.55, 1.5)], 'R': [(-.42, 0, 2.18), (-.74, .06, 1.72), (-.7, -.4, 1.45)]}
    for s in 'LR':
        a, b, c = J[s]
        bones += [(f'Arm{s}', a, b, 'Chest', True), (f'Fore{s}', b, c, f'Arm{s}', True), (f'Hand{s}', c, tuple(Vector(c) + (Vector(c) - Vector(b)).normalized() * .2), f'Fore{s}', True)]
    GRIP = Vector((-.72, -.5, 1.42))
    bones += [('Staff', tuple(GRIP), tuple(GRIP + Vector((0, 0, .5))), 'HandR', True), ('Bob', tuple(GRIP + Vector((0, -.02, 1.62))), tuple(GRIP + Vector((0, -.02, 1.3))), 'Staff', True),
              ('Shield', (.5, -.62, 1.5), (.5, -.62, 2.0), 'HandL', True)]
    rig = BeastRig('Verger', bones, col, {})
    m = rk.MeshBuilder('VergerBody')
    H, C, HD = {'Hips': 1}, {'Chest': 1}, {'Head': 1}

    # Bell-shaped robe.
    def skirt(p):
        k = 1 - smoothstep(.7, 1.25, p.z)
        n = Vector((p.x, p.y, 0))
        n = n.normalized() if n.length > 1e-4 else Vector((0, -1, 0))
        w = {'Hips': 1 - k + .001}
        for b, d in (('SkirtF', (0, -1)), ('SkirtB', (0, 1)), ('SkirtL', (1, 0)), ('SkirtR', (-1, 0))):
            w[b] = k * max(0, n.x * d[0] + n.y * d[1]) ** 2 + 1e-4
        return w

    def folds(p, c, ang, i):
        return c + (p - c) * (1 + (.05 * math.cos(9 * ang) + .02 * math.cos(17 * ang)) * min(1, i / 2.5))
    rows = [(1.42, .33, .27), (1.2, .38, .32), (.9, .46, .42), (.55, .57, .56), (.25, .69, .7), (.05, .78, .8)]
    m.tube([((0, .03 * i, z), rx, ry, skirt) for i, (z, rx, ry) in enumerate(rows)], ['Robe'] * 4 + ['RobeDark'], 36, ref=(1, 0, 0), cap0=False, shape=folds)
    m.tube([((0, .125, .3), .7, .71, skirt), ((0, .13, .22), .72, .735, skirt)], 'Gold', 36, ref=(1, 0, 0), cap0=False, cap1=False, shape=lambda p, c, a, i: c + (p - c) * (1 + .05 * math.cos(9 * a) + .02 * math.cos(17 * a)))
    for sx in (-1, 1):   # stole with bells at the hem
        rows = []
        for j in range(7):
            z = 1.95 - j * .24
            y = -.36 - .06 * max(0, j - 2) ** 1.25
            w = C if z > 1.5 else skirt(Vector((0, -1, z)))
            rows.append([m.vert((.2 * sx - .085, y, z), w), m.vert((.2 * sx + .085, y, z), w)])
        for j in range(6):
            m.face([rows[j][0], rows[j][1], rows[j + 1][1], rows[j + 1][0]], 'Paint' if j % 2 == 0 else 'RobeTrim', outward=(0, 3, 1))
        lathe(m, [(0, .02), (-.03, .05), (-.13, .08), (-.14, .08)], 'Gold', {'SkirtF': 1}, 10, (.2 * sx, -.72, .5))
    m.tube([((0, 0, 1.42), .35, .29, H), ((0, 0, 1.52), .35, .29, H)], 'Leather', 20, ref=(1, 0, 0))
    m.box((0, -.3, 1.47), (.18, .06, .16), 'Gold', H)

    # Breastplate, gorget, pauldrons shaped like split bells.
    def torso(p):
        return rk.chain_weights(p.z, [('Hips', 1.45), ('Chest', 1.75)])
    m.tube([((0, 0, 1.5), .33, .27, torso), ((0, -.01, 1.8), .41, .33, torso), ((0, -.02, 2.08), .45, .35, torso), ((0, 0, 2.28), .3, .27, torso), ((0, -.02, 2.4), .19, .19, torso)],
           ['Mail', 'Steel', 'Steel', 'SteelDark'], 20, ref=(1, 0, 0))
    m.ellipsoid((0, -.3, 1.98), (.11, .07, .11), 'Core', C, 10, 7)
    m.tube([(Vector((.15 * math.cos(t), -.335, 1.98 + .15 * math.sin(t))), .022, .022, C) for t in [TAU * k / 14 for k in range(15)]], 'Gold', 5, ref=(0, 1, 0), cap0=False, cap1=False)
    for i in range(3):
        m.tube([((0, -.005, 1.62 + .1 * i), .375 + .02 * i, .31 + .012 * i, torso), ((0, -.005, 1.645 + .1 * i), .377 + .02 * i, .312 + .012 * i, torso)], 'Gold', 20, ref=(1, 0, 0), cap0=False, cap1=False)
    for s, sx in SIDES:
        a, b, c = (rig.head[f'{n}{s}'] for n in ('Arm', 'Fore', 'Hand'))
        A, F, HN = {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}
        tilt = Matrix.Rotation(-.5 * sx, 3, 'Y')
        for k, (z, r) in enumerate(((.16, .1), (.1, .2), (-.02, .27), (-.14, .33), (-.18, .33))):
            pass
        m.tube([(a + tilt @ Vector((0, 0, z)), r, r * .95, {f'Arm{s}': .7, 'Chest': .3}) for z, r in ((.22, .05), (.17, .17), (.04, .25), (-.12, .3), (-.2, .36))], ['Bronze', 'Bronze', 'Bronze', 'Gold'], 16, ref=(0, 1, 0))
        m.spike(a + tilt @ Vector((0, 0, .18)), (.05, 0, 0), (0, .05, 0), a + tilt @ Vector((.04 * sx, 0, .48)), 'Gold', {f'Arm{s}': .7, 'Chest': .3})
        m.tube([(a, .15, .15, A), (a.lerp(b, .6), .13, .13, A), (b, .11, .11, {f'Arm{s}': .5, f'Fore{s}': .5})], 'Mail', 10, ref=(0, 1, 0))
        m.ellipsoid(b, (.135, .135, .135), 'Steel', {f'Arm{s}': .5, f'Fore{s}': .5}, 10, 7)
        d = (c - b).normalized()
        m.tube([(b.lerp(c, .12), .11, .11, F), (b.lerp(c, .5), .14, .14, F), (b.lerp(c, .92), .16, .16, F)], ['Steel', 'Steel'], 12, ref=(0, 0, 1))
        m.tube([(b.lerp(c, .86), .172, .172, F), (b.lerp(c, .95), .172, .172, F)], 'Gold', 12, ref=(0, 0, 1))
        m.tube([(b.lerp(c, .55), .19, .19, F), (b.lerp(c, .8) + Vector((0, .05, -.16)), .22, .3, F)], 'Robe', 12, ref=(0, 0, 1))     # hanging sleeve
        m.ellipsoid(c + d * .1, (.105, .13, .11), 'SteelDark', HN, 10, 7)
        for k in range(4):
            q = c + d * (.14 + .02 * (k % 2)) + Vector((.05 * sx * (1 if s == 'L' else 1), -.05, .09 - .06 * k))
            m.ellipsoid(q, (.055, .055, .036), 'Steel', HN, 7, 5)

    # A helm shaped like a church bell, a slit of cold light, and a crown of candles.
    lathe(m, [(-.02, .23), (.1, .245), (.3, .24), (.46, .2), (.56, .12), (.6, .03)], 'Steel', HD, 20, (0, -.07, 2.36))
    lathe(m, [(-.06, .27), (.0, .275), (.04, .25)], 'Gold', HD, 20, (0, -.07, 2.36), cap0=False, cap1=False)
    m.box((0, -.3, 2.64), (.34, .06, .07), 'Ink', HD)
    for sx in (-1, 1):
        m.ellipsoid((.085 * sx, -.325, 2.64), (.055, .02, .022), 'Glow', HD, 8, 5)
        for k in range(3):
            m.box((.05 * sx + .05 * k * sx, -.305, 2.5), (.018, .03, .13), 'Ink', HD)
    m.box((0, -.32, 2.62), (.05, .05, .42), 'Gold', HD)
    for i in range(7):
        a = math.pi * (.1 + .8 * i / 6)
        c = Vector((.23 * math.cos(a), -.07 + .2 * math.sin(a), 2.84))
        m.tube([(c, .032, .032, HD), (c + Vector((0, 0, .17 + .05 * (i % 2))), .028, .028, HD)], 'Bone', 7, ref=(1, 0, 0))
        m.ellipsoid(c + Vector((0, 0, .235 + .05 * (i % 2))), (.02, .02, .05), 'Glow', HD, 6, 5)
    m.tube([(Vector((.24 * math.cos(t), -.07 + .22 * math.sin(t), 2.85)), .03, .03, HD) for t in [TAU * k / 18 for k in range(19)]], 'Gold', 6, ref=(0, 0, 1), cap0=False, cap1=False)
    # Cape.
    rows = []
    for j in range(7):
        z, wd = 2.26 - j * .24, .4 + .055 * j
        w = {'Chest': max(.001, 1 - j / 2.5), 'Cape': min(1, j / 2.5) + .001}
        rows.append([m.vert((wd * u, .3 + .085 * j + .05 * math.cos(u * 7) - .14 * u * u, z - (.12 * (1 - abs(u)) if j == 6 else 0)), w) for u in (-1, -.6, -.2, .2, .6, 1)])
    for j in range(6):
        for i in range(5):
            q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
            mat = 'Gold' if j == 5 else 'Paint'
            m.face(q, mat, outward=(0, -9, 1.5))
            m.face([m.vert(m.v[k] + Vector((0, -.012, 0)), m.w[k]) for k in q], 'RobeDark', outward=(0, 9, 1.5))

    # Tower shield: a slab of a church door.
    S, SC = {'Shield': 1}, Vector((.44, -.74, 1.32))
    turned = Matrix.Rotation(.16, 3, 'Z')

    def on(x, y, z):
        return SC + turned @ Vector((x, y, z))
    out = [(-.52, -1.02), (.52, -1.02), (.52, .72), (.36, 1.0), (0, 1.16), (-.36, 1.0), (-.52, .72)]
    front, back = [m.vert(on(x, -.07 - .05 * (1 - abs(x) / .52), z), S) for x, z in out], [m.vert(on(x, .05 - .05 * (1 - abs(x) / .52), z), S) for x, z in out]
    m.face(front, 'Wood', outward=on(0, 5, 0))
    m.face(back, 'Leather', outward=on(0, -5, 0))
    for i in range(len(out)):
        j = (i + 1) % len(out)
        m.face([front[i], front[j], back[j], back[i]], 'SteelDark', outward=on(0, 0, 0))
        p, q = Vector((out[i][0], -.09, out[i][1])), Vector((out[j][0], -.09, out[j][1]))
        m.tube([(on(*p), .05, .05, S), (on(*q), .05, .05, S)], 'Gold', 6, ref=turned @ Vector((0, 1, 0)))
    for z in (-.62, .02, .62):
        m.box(on(0, -.13, z), (.96, .05, .1), 'SteelDark', S, rot=turned)
        for x in (-.36, -.12, .12, .36):
            m.ellipsoid(on(x, -.16, z), (.035, .03, .035), 'Gold', S, 6, 4)
    for k in range(12):   # a sun behind bars
        a = TAU * k / 12
        d = Vector((math.cos(a), 0, math.sin(a)))
        m.spike(on(*(d * .15 + Vector((0, -.15, .32)))), turned @ (d.cross(Vector((0, 1, 0))) * .045), turned @ Vector((0, .03, 0)), on(*(d * .29 + Vector((0, -.15, .32)))), 'Gold', S)
    m.ellipsoid(on(0, -.14, .32), (.15, .06, .15), 'Paint', S, 12, 7)

    # Bell staff: a crook with a swinging bell and a spike at the foot.
    ST, BB = {'Staff': 1}, {'Bob': 1}
    m.tube([(GRIP + Vector((0, 0, -1.2)), .038, .038, ST), (GRIP + Vector((0, 0, 1.4)), .042, .042, ST)], 'Wood', 9, ref=(1, 0, 0))
    m.tube([(GRIP + Vector((0, 0, -1.12)), .06, .06, ST), (GRIP + Vector((0, 0, -1.25)), .05, .05, ST)], 'Gold', 8, ref=(1, 0, 0), tip=(GRIP + Vector((0, 0, -1.4)), ST))
    for z in (-.4, -.1, .5, 1.1):
        m.tube([(GRIP + Vector((0, 0, z)), .058, .058, ST), (GRIP + Vector((0, 0, z + .06)), .058, .058, ST)], 'Gold', 9, ref=(1, 0, 0))
    arc = [GRIP + Vector((0, .2 - .24 * math.cos(t) - .2, 1.42 + .42 * math.sin(t * .5) + .16 * math.sin(t))) for t in [math.pi * k / 8 for k in range(9)]]
    m.tube([(p, .042, .042, ST) for p in arc], 'Gold', 8, ref=(1, 0, 0))
    m.spike(GRIP + Vector((0, .05, 1.5)), (.05, 0, 0), (0, 0, .09), GRIP + Vector((0, .62, 1.72)), 'Steel', ST)     # hooked blade at the back
    m.spike(GRIP + Vector((0, .02, 1.72)), (.045, 0, 0), (0, .07, 0), GRIP + Vector((0, .04, 2.3)), 'Steel', ST)
    B0 = GRIP + Vector((0, .2, 1.62))
    B0 = GRIP + Vector((0, -.02, 1.62))
    lathe(m, [(0, .03), (-.03, .1), (-.16, .145), (-.34, .19), (-.44, .27), (-.47, .27)], 'Bronze', BB, 16, B0, cap1=False)
    lathe(m, [(-.47, .27), (-.34, .19)], 'Ink', BB, 16, B0, cap0=False)
    for z, r in ((-.1, .135), (-.36, .215), (-.45, .275)):
        lathe(m, [(z, r), (z - .035, r + .004)], 'Gold', BB, 16, B0, cap0=False, cap1=False)
    m.ellipsoid(B0 + Vector((0, 0, -.5)), (.09, .09, .09), 'Core', BB, 10, 6)
    m.finalize(mats, rig.obj, col, sharp_angle=46)

    acts = rk.Actions()

    def sway(p, a, k=1.0):
        return add(p, {'SkirtF.pitch': 3 * k * math.sin(a), 'SkirtB.pitch': 4 * k * math.sin(a - .5), 'SkirtL.side': 3 * k * math.sin(a - .3), 'SkirtR.side': 3 * k * math.sin(a - .8), 'Cape.pitch': 5 * k * math.sin(a - .9),
                       'Bob.pitch': 10 * k * math.sin(a - .4), 'Bob.side': 5 * k * math.sin(a)})
    GUARD = {'Hips.yaw': -6, 'Chest.yaw': -4, 'Head.yaw': 8, 'Chest.pitch': 4}
    LOW = P(GUARD, {'hips.z': -.06})

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        return sway(add(P(GUARD), {'hips.z': -.02 + .018 * math.sin(a), 'Chest.pitch': 1.5 * math.sin(a), 'ArmL.pitch': 2 * math.sin(a), 'ArmR.pitch': -2 * math.sin(a), 'Head.pitch': 2 * math.sin(a - .6)}), a, .7)

    @acts.add('Walk', 36, loop=True)
    def walk(f):   # a slow procession, authored at 1.7 m/s
        a = TAU * f / 36
        p = P(GUARD, {'hips.z': -.03 + .035 * math.cos(2 * a), 'hips.x': .05 * math.sin(a), 'Hips.side': 2.5 * math.sin(a), 'Hips.pitch': 4, 'Hips.yaw': -6 + 5 * math.cos(a), 'Chest.yaw': -4 - 4 * math.cos(a),
                      'ArmR.pitch': 6 * math.cos(a), 'ArmL.pitch': -3 * math.cos(a)})
        p = sway(p, a, 1.6)
        return add(p, {'SkirtL.pitch': 11 * math.cos(a), 'SkirtR.pitch': -11 * math.cos(a), 'SkirtF.pitch': -7, 'SkirtB.pitch': 9, 'Cape.pitch': 9})

    def strike(lean, yaw, armr, forer, staff, **kw):
        """armr/forer/staff: (pitch, side, yaw)."""
        p = {'Hips.pitch': lean * .4, 'Chest.pitch': lean * .6, 'Hips.yaw': yaw * .4, 'Chest.yaw': yaw * .6, 'Head.yaw': -yaw * .7, 'Head.pitch': -lean * .6}
        for b, v in (('ArmR', armr), ('ForeR', forer), ('Staff', staff)):
            for k, x in zip(('pitch', 'side', 'yaw'), v):
                p[f'{b}.{k}'] = x
        return P(p, **kw)

    # Thrust: the staff levelled at the hero, the shield still up.
    T0 = strike(-4, -38, (46, 0, 0), (-34, 0, 0), (76, 0, 0), hips__y=.18, hips__z=-.12)
    T1 = strike(16, 26, (-62, 8, 0), (26, 0, 0), (112, 0, 0), hips__y=-.55, hips__z=-.18, SkirtF__pitch=-16, SkirtB__pitch=22, Cape__pitch=24)

    @acts.add('Thrust', 40)
    def thrust(f):   # contact frames 17 to 20
        return rk.sample([(0, idle(0), 'out'), (9, T0), (14, P(T0, hips__y=.24), 'in'), (18, T1, 'out'), (23, P(T1, hips__y=-.5)), (40, idle(0))], f)

    # Sweep: a flat half circle from his right to his left.
    S0 = strike(4, -64, (4, 48, -12), (-10, 0, 0), (84, 0, -44), hips__z=-.16, ArmL__yaw=28, ArmL__side=-16)
    S1 = strike(10, 6, (-34, 40, 10), (-8, 0, 0), (92, 0, 10), hips__z=-.2, ArmL__yaw=40, ArmL__side=-24)
    S2 = strike(4, 62, (-30, 18, 52), (-10, 0, 10), (94, 0, 46), hips__z=-.16, ArmL__yaw=46, ArmL__side=-30, Cape__yaw=-26)

    @acts.add('Sweep', 46)
    def sweep(f):   # the bell crosses the front from frame 19 to 25
        return rk.sample([(0, idle(0), 'out'), (11, S0), (17, P(S0, hips__z=-.18), 'in'), (22, S1, 'linear'), (26, S2, 'out'), (32, P(S2, Chest__yaw=42)), (46, idle(0))], f)

    # Slam: both hands high, then the bell comes down and sticks.
    H0 = strike(-18, -14, (-148, 6, 0), (-28, 0, 0), (142, 0, 0), hips__z=.08, hips__y=.12, ArmL__pitch=6, ArmL__yaw=24, ArmL__side=-16)
    H1 = strike(40, 6, (-52, 4, 0), (12, 0, 0), (122, 0, 0), hips__z=-.36, hips__y=-.34, ArmL__pitch=8, ArmL__yaw=52, ArmL__side=-34, SkirtF__pitch=-22, SkirtB__pitch=26, Cape__pitch=30)

    @acts.add('Slam', 66)
    def slam(f):   # the bell strikes the floor on frame 26 and stays stuck until 50
        p = rk.sample([(0, idle(0), 'out'), (13, H0), (21, P(H0, hips__z=.13, Chest__pitch=-15), 'in'), (26, H1, 'out'), (30, P(H1, hips__z=-.31)), (36, H1), (50, P(H1, hips__z=-.33)), (66, idle(0))], f)
        k = smoothstep(32, 36, f) * (1 - smoothstep(48, 52, f))   # tugs at it
        return add(p, {'ArmR.pitch': -4 * k * abs(math.sin(f * .45)), 'Chest.pitch': -5 * k * abs(math.sin(f * .45))})

    @acts.add('Bash', 30)
    def bash(f):   # shield first, contact frames 10 to 13
        b0 = P(GUARD, {'Hips.yaw': 24, 'Chest.yaw': 22, 'Head.yaw': -36, 'ArmL.pitch': 26, 'ArmL.yaw': 14, 'hips.y': .2, 'hips.z': -.1})
        b1 = P(GUARD, {'Hips.yaw': -22, 'Chest.yaw': -28, 'Head.yaw': 38, 'ArmL.pitch': -30, 'ForeL.pitch': -14, 'ArmL.yaw': -10, 'hips.y': -.5, 'hips.z': -.12, 'Hips.pitch': 10, 'SkirtB.pitch': 20, 'Cape.pitch': 22})
        return rk.sample([(0, idle(0), 'out'), (7, b0, 'in'), (11, b1, 'out'), (16, P(b1, hips__y=-.44)), (30, idle(0))], f)

    @acts.add('Toll', 54)
    def toll(f):   # lifts the staff and drives its foot into the floor on frame 24
        up = strike(-10, 8, (-84, 10, 0), (-20, 0, 0), (100, 0, 0), hips__z=.12)
        dn = strike(8, 4, (-22, 8, 0), (-22, 0, 0), (42, 0, 0), hips__z=-.14, Head__pitch=-20)
        p = rk.sample([(0, idle(0), 'out'), (13, up), (20, P(up, hips__z=.17), 'in'), (24, dn, 'out'), (40, P(dn, hips__z=-.1)), (54, idle(0))], f)
        return add(p, {'Bob.side': 40 * smoothstep(22, 25, f) * (1 - smoothstep(30, 54, f)) * math.sin(f * .8)})

    # Off his guard: down on one knee, shield arm hanging.
    KNEEL = {'hips.z': -.52, 'hips.y': .12, 'Hips.pitch': 14, 'Chest.pitch': 22, 'Head.pitch': 18, 'Chest.yaw': 14, 'ArmL.pitch': 32, 'ArmL.side': -26, 'ArmL.yaw': 40, 'ForeL.pitch': 30, 'ArmR.pitch': -36, 'ForeR.pitch': -14,
             'Staff.pitch': 36, 'SkirtF.pitch': -34, 'SkirtB.pitch': 26, 'SkirtL.side': -16, 'SkirtR.side': 16, 'Cape.pitch': 10}

    @acts.add('Stagger', 20)
    def stagger(f):
        arch = {'Hips.pitch': -14, 'Chest.pitch': -26, 'Head.pitch': -24, 'hips.y': -.2, 'hips.z': .04, 'ArmL.side': -44, 'ArmL.yaw': 40, 'ArmR.side': 34, 'ArmR.pitch': -20, 'Cape.pitch': -10}
        return rk.sample([(0, idle(0), 'out'), (4, arch, 'in'), (13, P(KNEEL, hips__z=-.6), 'out'), (20, KNEEL)], f)

    @acts.add('Reeling', 48, loop=True)
    def reeling(f):
        a = TAU * f / 48
        return add(P(KNEEL), {'Chest.pitch': 4 * math.sin(a), 'Head.yaw': 10 * math.sin(a), 'Head.side': 7 * math.cos(a), 'hips.x': .03 * math.sin(a), 'ArmL.side': 4 * math.sin(a), 'Bob.side': 12 * math.sin(a)})

    @acts.add('Hurt', 12)
    def hurt(f):
        return rk.sample([(0, reeling(0), 'out'), (3, P(KNEEL, Chest__pitch=-4, Head__pitch=-22, Head__side=16, hips__y=.24)), (12, reeling(0))], f)

    @acts.add('Recover', 26)
    def recover(f):
        return rk.sample([(0, reeling(0), 'out'), (10, P(KNEEL, hips__z=-.4, Chest__pitch=34)), (18, P(GUARD, hips__z=.05, ArmL__pitch=-18)), (26, idle(0))], f)

    PRAY = P(KNEEL, {'Chest.pitch': 26, 'Chest.yaw': 0, 'Head.pitch': 30, 'ArmL.pitch': 6, 'ArmL.side': 0, 'ArmL.yaw': -6, 'ForeL.pitch': 0, 'ArmR.pitch': -30, 'ForeR.pitch': -30, 'Staff.pitch': 20})

    @acts.add('Pray', 80, loop=True)
    def pray(f):   # asleep on his knees before the altar
        a = TAU * f / 80
        return add(P(PRAY), {'Chest.pitch': 2 * math.sin(a), 'Bob.pitch': 5 * math.sin(a)})

    @acts.add('Rise', 70)
    def rise(f):   # stands up, turns the light in the helm on and tolls the staff on frame 48
        up = strike(-12, 0, (-70, 8, 0), (-20, 0, 0), (84, 0, 0), hips__z=.12, Head__pitch=-12)
        dn = strike(6, 0, (-18, 8, 0), (-22, 0, 0), (38, 0, 0), hips__z=-.12, ArmL__pitch=-12)
        return rk.sample([(0, pray(0)), (12, P(PRAY, Head__pitch=4)), (28, P(GUARD, hips__z=.04)), (40, up), (44, P(up, hips__z=.16), 'in'), (48, dn, 'out'), (58, P(dn, hips__z=-.08)), (70, idle(0))], f)

    @acts.add('Death', 96)
    def death(f):   # the light leaves him on frame 40; the robe folds to the floor
        end = P(KNEEL, {'hips.z': -.86, 'hips.y': 0, 'Hips.pitch': 26, 'Chest.pitch': 46, 'Head.pitch': 40, 'ArmL.pitch': 26, 'ArmL.side': -48, 'ArmR.pitch': -14, 'ArmR.side': 34, 'Staff.pitch': 24, 'SkirtF.pitch': -56,
                        'SkirtB.pitch': 52, 'SkirtL.side': -48, 'SkirtR.side': 48, 'Cape.pitch': 24})
        arch = {'Hips.pitch': -10, 'Chest.pitch': -30, 'Head.pitch': -34, 'hips.z': .06, 'ArmL.side': -54, 'ArmL.yaw': 30, 'ArmR.side': 50, 'ArmR.pitch': -20, 'Staff.pitch': 30}
        p = rk.sample([(0, reeling(0), 'out'), (16, P(KNEEL, hips__z=-.2, Chest__pitch=0)), (28, arch), (42, P(arch, hips__z=.1), 'in'), (58, P(end, hips__z=-.8)), (64, P(end, hips__z=-.84)), (96, end)], f)
        k = smoothstep(20, 28, f) * (1 - smoothstep(40, 46, f))
        return add(p, {'Head.side': 5 * k * math.sin(f * 1.9), 'Chest.yaw': 4 * k * math.sin(f * 1.4)})

    finish('Verger', rig, acts, ortho=5.6, center_z=1.6)


# ----------------------------------------------------------------------------
# Curfew, the Last Bell
# ----------------------------------------------------------------------------
def build_curfew():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Bronze': (.50, .33, .19), 'BronzeDark': (.25, .16, .13), 'BronzeLight': (.72, .50, .25), 'Verdigris': (.22, .50, .46), 'Gold': (.97, .72, .30), 'Iron': (.17, .17, .24), 'Ink': (.03, .02, .05),
                              'Bone': (.88, .82, .66), 'Cloth': (.38, .09, .19), 'Glow': (.80, .88, 1), 'Core': (.72, .82, 1)}, metal={'Bronze': .45, 'BronzeDark': .3, 'BronzeLight': .5, 'Gold': .5, 'Iron': .3, 'Verdigris': .2})
    bones = [('Root', (0, 0, 0), (0, 0, .5), None, False),
             ('Hips', (0, 0, 2.4), (0, 0, 3.4), 'Root', True),
             ('Jaw', (0, -1.35, 1.75), (0, -2.3, 1.2), 'Hips', True),
             ('Crown', (0, 0, 4.6), (0, 0, 5.4), 'Hips', True)]
    for s, sx in SIDES:
        bones += [(f'Brow{s}', (.62 * sx, -1.42, 3.25), (1.2 * sx, -1.3, 3.4), 'Hips', True), (f'Rag{s}', (1.75 * sx, .3, 1.2), (2.2 * sx, .5, -.6), 'Hips', True)]
    rig = BeastRig('Curfew', bones, col, {})
    m = rk.MeshBuilder('CurfewBody')
    B, JW, CR = {'Hips': 1}, {'Jaw': 1}, {'Crown': 1}
    prof = [(4.75, .5), (4.62, .95), (4.3, 1.3), (3.7, 1.48), (2.9, 1.6), (2.1, 1.75), (1.3, 2.0), (.7, 2.3), (.25, 2.62), (0, 2.68)]

    def radius(z):
        for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
            if z0 >= z >= z1:
                return r0 + (r1 - r0) * (z0 - z) / (z0 - z1)
        return prof[-1][1]
    lathe(m, prof, 'Bronze', B, 40, cap1=False)
    lathe(m, [(0, 2.68), (.12, 2.46), (.7, 2.05), (1.6, 1.62), (3.2, 1.34), (4.2, 1.0)], 'Ink', B, 32, cap0=False)
    for z, h, mat in ((4.2, .08, 'Gold'), (4.02, .05, 'Verdigris'), (1.35, .09, 'Gold'), (1.18, .05, 'Verdigris'), (.62, .06, 'Gold'), (.12, .16, 'BronzeLight')):
        lathe(m, [(z + h, radius(z + h) + .035), (z, radius(z) + .05)], mat, B, 40, cap0=False, cap1=False)
    for i in range(22):   # names of the hours cast around the rim
        a = TAU * (i + .5) / 22
        r = radius(.9) + .03
        c = Vector((r * math.cos(a), r * math.sin(a), .9))
        m.box(c, (.09, .12, .3 if i % 3 else .42), 'Gold' if i % 3 == 0 else 'BronzeLight', B, rot=Matrix.Rotation(a, 3, 'Z') @ Matrix.Rotation(math.pi / 2, 3, 'Z'))
    for i in range(8):   # ribs
        a = TAU * i / 8 + TAU / 16
        if abs(math.sin(a) + 1) < .35:
            continue
        d = Vector((math.cos(a), math.sin(a), 0))
        m.tube([(d * (radius(z) + .02) + Vector((0, 0, z)), .09, .07, B) for z in (4.3, 3.7, 2.9, 2.1, 1.5)], 'BronzeDark', 7, ref=(0, 0, 1))
    # Face: a carved mask of an old king grown out of the metal.
    m.ellipsoid((0, -1.2, 2.95), (1.0, .62, 1.15), 'BronzeLight', B, 22, 14, keep=lambda d: d.y < .3)
    m.spike((0, -1.72, 3.05), (.17, 0, 0), (0, .1, .1), (0, -2.12, 2.45), 'BronzeLight', B)
    for s, sx in SIDES:
        rot = Matrix.Rotation(.32 * sx, 3, 'Y')
        for y, rx, rz, mat in ((-1.68, .34, .22, 'BronzeDark'), (-1.74, .28, .165, 'Ink'), (-1.79, .19, .085, 'Glow')):
            m.ellipsoid((.44 * sx, y, 3.12), (rx, .07, rz), mat, B, 14, 8, rot=rot)
        w = {f'Brow{s}': 1}
        m.tube([((.14 * sx, -1.86, 3.2), .1, .13, w), ((.5 * sx, -1.8, 3.42), .12, .15, w), ((.86 * sx, -1.55, 3.62), .08, .11, w)], 'Gold', 8, ref=(0, 0, 1), tip=((1.24 * sx, -1.32, 3.95), w))
        m.ellipsoid((.62 * sx, -1.55, 2.62), (.28, .2, .24), 'BronzeLight', B, 12, 7)
        m.tube([((.2 * sx, -1.86, 2.42), .09, .09, B), ((.62 * sx, -1.78, 2.28), .1, .1, B), ((.98 * sx, -1.62, 1.85), .07, .07, B)], 'Verdigris', 7, ref=(0, 0, 1), tip=((1.02 * sx, -1.74, 1.3), B))   # moustache
    # Hinged jaw with a beard of clappers.
    m.ellipsoid((0, -1.5, 2.12), (.52, .32, .2), 'Ink', B, 14, 7)
    m.ellipsoid((0, -1.52, 1.86), (.62, .42, .26), 'BronzeLight', JW, 16, 8, keep=lambda d: d.z < .45)
    m.ellipsoid((0, -1.5, 2.0), (.44, .28, .06), 'Core', JW, 12, 5)
    for i in range(5):
        x = (i - 2) * .26
        ln = .85 - .13 * abs(i - 2)
        m.tube([((x, -1.86 + .1 * abs(i - 2), 1.74), .085, .07, JW), ((x * 1.1, -1.96 + .1 * abs(i - 2), 1.74 - ln * .6), .075, .06, JW)], 'Verdigris', 6, ref=(1, 0, 0), tip=((x * 1.15, -1.9 + .1 * abs(i - 2), 1.74 - ln), JW))
        m.ellipsoid((x * 1.15, -1.92 + .1 * abs(i - 2), 1.72 - ln), (.075, .075, .09), 'Gold', JW, 8, 5)
    for i in range(6):
        x = (i - 2.5) * .15
        m.spike((x, -1.86 + .4 * abs(x), 2.02), (.055, 0, 0), (0, .04, 0), (x, -1.87 + .4 * abs(x), 2.2), 'Bone', JW)
    # Crown: iron yoke, horned like a gothic spire.
    lathe(m, [(4.6, .8), (4.95, .62), (5.05, .72), (5.15, .5)], 'Iron', CR, 12)
    for i in range(6):
        a = TAU * i / 6 + TAU / 12
        d = Vector((math.cos(a), math.sin(a), 0))
        m.tube([(d * .62 + Vector((0, 0, 4.9)), .13, .13, CR), (d * 1.0 + Vector((0, 0, 5.2)), .11, .11, CR), (d * 1.08 + Vector((0, 0, 5.6)), .08, .08, CR)], ['Iron', 'Gold'], 7, ref=(0, 0, 1),
               tip=(d * .9 + Vector((0, 0, 6.25)), CR))
    m.tube([(Vector((.34 * math.cos(t), 0, 5.5 + .4 * math.sin(t))), .11, .11, CR) for t in [TAU * k / 16 for k in range(17)]], 'Iron', 8, ref=(0, 1, 0), cap0=False, cap1=False)
    for s, sx in SIDES:   # shoulder rings the arm chains hang from, and torn banners
        c = Vector((1.62 * sx, 0, 3.35))
        m.ellipsoid(c, (.3, .42, .42), 'Iron', B, 12, 8)
        m.tube([(c + Vector((.34 * sx, .3 * math.cos(t), .3 * math.sin(t))), .085, .085, B) for t in [TAU * k / 14 for k in range(15)]], 'Gold', 7, ref=(1, 0, 0), cap0=False, cap1=False)
        rows = []
        for j in range(6):
            z = 1.35 - j * .42
            w = {'Hips': max(.001, 1 - j / 1.5), f'Rag{s}': min(1, j / 1.5) + .001}
            r = radius(max(0, z)) + .08 + .03 * j
            rows.append([m.vert((r * math.cos(a) * sx, r * math.sin(a), z - (.3 * ((k * 3) % 2) if j == 5 else 0)), w) for k, a in enumerate((-.18, .08, .34, .6))])
        for j in range(5):
            for i in range(3):
                q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
                m.face(q, 'Cloth', outward=(0, 0, 1))
                m.face([m.vert(m.v[k], m.w[k]) for k in q[::-1]], 'Cloth')
    crack = [(-.9, 4.1), (-1.0, 3.7), (-.82, 3.3), (-1.06, 2.9), (-.98, 2.3), (-1.2, 1.8)]
    for (a0, z0), (a1, z1) in zip(crack, crack[1:]):   # an old crack that lets the light out
        p, q = (Vector((math.cos(a + 3.9) * (radius(z) + .02), math.sin(a + 3.9) * (radius(z) + .02), z)) for a, z in ((a0, z0), (a1, z1)))
        m.tube([(p, .05, .03, B), (q, .05, .03, B)], 'Core', 5, ref=(0, 0, 1))
    m.finalize(mats, rig.obj, col, sharp_angle=44)

    acts = rk.Actions()

    def rags(p, a, k=1.0):
        return add(p, {'RagL.side': 6 * k * math.sin(a), 'RagR.side': 6 * k * math.sin(a + 1), 'RagL.pitch': 9 * k * math.sin(a - .8), 'RagR.pitch': 9 * k * math.sin(a)})

    @acts.add('Idle', 90, loop=True)
    def idle(f):
        a = TAU * f / 90
        return rags({'hips.z': .12 * math.sin(a), 'Hips.side': 2.5 * math.sin(a), 'Hips.pitch': 3 + 2 * math.sin(a - .8), 'Jaw.pitch': 5 + 4 * math.sin(2 * a), 'BrowL.side': 3 * math.sin(a), 'BrowR.side': -3 * math.sin(a)}, 2 * a)

    @acts.add('Toll', 60)
    def toll(f):   # swings back and sounds at both ends of the swing, frames 22 and 42
        p = rk.sample([(0, idle(0), 'out'), (12, {'Hips.side': 20, 'Jaw.pitch': 4}), (22, {'Hips.side': -28, 'Jaw.pitch': 40, 'hips.z': .3}), (32, {'Hips.side': 0, 'Jaw.pitch': 14}), (42, {'Hips.side': 26, 'Jaw.pitch': 40, 'hips.z': .3}),
                       (60, idle(0))], f)
        return rags(p, TAU * f / 30, 2)

    @acts.add('Call', 46)
    def call(f):   # opens its mouth wide from frame 12 to 34: orbs, or a gale
        wide = {'Hips.pitch': -12, 'Jaw.pitch': 48, 'BrowL.side': -14, 'BrowR.side': 14, 'hips.y': .3}
        p = rk.sample([(0, idle(0), 'out'), (12, wide), (34, P(wide, hips__y=.1)), (46, idle(0))], f)
        k = smoothstep(10, 14, f) * (1 - smoothstep(32, 36, f))
        return rags(add(p, {'Hips.side': 1.6 * k * math.sin(f * 2.3), 'Jaw.pitch': 4 * k * math.sin(f * 2.9)}), TAU * f / 23, 1.5)

    # On its side, the mouth towards the hero.
    DOWN = {'hips.z': .15, 'hips.y': 1.2, 'Hips.pitch': -82, 'Jaw.pitch': 24, 'BrowL.side': 12, 'BrowR.side': -12}

    @acts.add('Crash', 40)
    def crash(f):   # lands on frame 16
        p = rk.sample([(0, idle(0), 'in'), (16, P(DOWN, hips__z=0, Hips__pitch=-60), 'out'), (22, P(DOWN, hips__z=.5, Hips__pitch=-88)), (28, P(DOWN, hips__z=.1)), (33, P(DOWN, hips__z=.24)), (40, DOWN)], f)
        return rags(p, f * .4, 1.5)

    @acts.add('Fallen', 60, loop=True)
    def fallen(f):
        a = TAU * f / 60
        return rags(add(P(DOWN), {'Hips.side': 2 * math.sin(a), 'Jaw.pitch': 7 * math.sin(2 * a), 'hips.x': .06 * math.sin(a)}), a, .6)

    @acts.add('Hurt', 14)
    def hurt(f):
        return rk.sample([(0, fallen(0), 'out'), (3, P(DOWN, hips__y=1.5, Hips__pitch=-90, Jaw__pitch=46)), (14, fallen(0))], f)

    @acts.add('Rise', 44)
    def rise(f):
        return rags(rk.sample([(0, fallen(0), 'out'), (10, P(DOWN, hips__y=1.4, Hips__pitch=-92), 'in'), (28, {'hips.z': .9, 'Hips.pitch': 14, 'Jaw.pitch': 30}), (44, idle(0))], f), f * .3, 2)

    @acts.add('Spin', 20, loop=True)
    def spin(f):   # rides on its rim like a top
        a = TAU * f / 20
        return rags({'Hips.side': 9 * math.sin(a), 'Hips.pitch': 9 * math.cos(a), 'Hips.twist': 360 * f / 20, 'hips.z': .12, 'Jaw.pitch': 18}, a * 2, 2)

    @acts.add('Wake', 110)
    def wake(f):   # hangs dead, opens its eyes, and howls from frame 62 to 92
        dead = {'Hips.pitch': 9, 'Jaw.pitch': 0, 'BrowL.side': 16, 'BrowR.side': -16}
        howl = {'Hips.pitch': -14, 'Jaw.pitch': 52, 'BrowL.side': -16, 'BrowR.side': 16, 'hips.y': .3, 'hips.z': .35}
        p = rk.sample([(0, dead), (22, dead), (34, P(dead, Hips__side=12)), (46, {'Hips.side': -14, 'Hips.pitch': 6}), (56, {'Hips.pitch': 12, 'hips.z': -.3}, 'in'), (62, howl), (92, P(howl, hips__z=.25)), (110, idle(0))], f)
        k = smoothstep(60, 64, f) * (1 - smoothstep(88, 94, f))
        return rags(add(p, {'Hips.side': 1.8 * k * math.sin(f * 2.4), 'Jaw.pitch': 5 * k * math.sin(f * 3)}), f * .3, 1 + k)

    @acts.add('Death', 130)
    def death(f):   # rises once more, tolls, and falls on frame 78
        up = {'hips.z': 1.5, 'Hips.pitch': -8, 'Jaw.pitch': 50, 'BrowL.side': -16, 'BrowR.side': 16}
        end = {'hips.z': -.1, 'Hips.pitch': 16, 'Hips.side': 10, 'Jaw.pitch': 3, 'BrowL.side': 18, 'BrowR.side': -18}
        p = rk.sample([(0, fallen(0), 'out'), (24, P(up, Hips__side=14)), (40, P(up, Hips__side=-18)), (56, P(up, Hips__side=10, hips__z=1.7), 'in'), (78, P(end, hips__z=-.2, Hips__side=4), 'out'), (86, P(end, hips__z=.25)),
                       (94, end), (130, end)], f)
        k = smoothstep(24, 34, f) * (1 - smoothstep(56, 66, f))
        return rags(add(p, {'Hips.yaw': 4 * k * math.sin(f * 1.7)}), f * .25, 1.5)

    finish('Curfew', rig, acts, ortho=10, center_z=2.8)


def build_curfew_hand():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Bronze': (.50, .33, .19), 'BronzeDark': (.25, .16, .13), 'BronzeLight': (.72, .50, .25), 'Gold': (.97, .72, .30), 'Iron': (.17, .17, .24), 'Ink': (.03, .02, .05), 'Core': (.72, .82, 1)},
                             metal={'Bronze': .45, 'BronzeDark': .3, 'BronzeLight': .5, 'Gold': .5, 'Iron': .3})
    # The back of the hand points up, the fingers forward (-Y).
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False), ('Hips', (0, 0, 0), (0, -.5, 0), 'Root', True)]
    fingers = {'A': (.46, -1.12, .02, .56), 'B': (.17, -1.24, .05, .66), 'C': (-.13, -1.22, .05, .63), 'D': (-.4, -1.06, .01, .5)}
    for k, (x, y, z, ln) in fingers.items():
        bones += [(f'Fin{k}1', (x, y, z), (x * 1.1, y - ln * .5, z), 'Hips', True), (f'Fin{k}2', (x * 1.1, y - ln * .5, z), (x * 1.16, y - ln, z - .04), f'Fin{k}1', True)]
    bones += [('Thumb1', (.56, -.45, -.08), (.98, -.78, -.1), 'Hips', True), ('Thumb2', (.98, -.78, -.1), (1.1, -1.2, -.12), 'Thumb1', True)]
    rig = BeastRig('CurfewHand', bones, col, {})
    m = rk.MeshBuilder('CurfewHandBody')
    H = {'Hips': 1}
    m.tube([((0, .3, 0), .36, .36, H), ((0, 0, 0), .42, .38, H), ((0, -.3, 0), .56, .34, H), ((0, -.75, 0), .64, .31, H), ((0, -1.12, 0), .58, .25, H)], ['Iron', 'BronzeDark', 'Bronze', 'Bronze'], 14, ref=(1, 0, 0))
    for y, r in ((.32, .44), (.12, .47)):
        m.tube([((0, y, 0), r, r, H), ((0, y - .1, 0), r + .02, r + .02, H)], 'Gold', 16, ref=(1, 0, 0))
    m.tube([(Vector((0, .48 + .02 * math.sin(t), 0)) + Vector((.26 * math.cos(t), .26 * math.sin(t), 0)), .075, .075, H) for t in [TAU * k / 12 for k in range(13)]], 'Iron', 7, ref=(0, 0, 1), cap0=False, cap1=False)   # chain ring
    m.ellipsoid((0, -.62, .2), (.52, .5, .22), 'BronzeLight', H, 14, 7, keep=lambda d: d.z > -.1)     # plate on the back
    m.ellipsoid((0, -.6, .38), (.2, .2, .1), 'Core', H, 10, 6)
    m.tube([(Vector((.24 * math.cos(t), -.6 + .24 * math.sin(t), .38)), .04, .04, H) for t in [TAU * k / 14 for k in range(15)]], 'Gold', 6, ref=(0, 0, 1), cap0=False, cap1=False)
    m.ellipsoid((0, -.7, -.22), (.46, .44, .12), 'BronzeDark', H, 12, 6)
    for k, (x, y, z, ln) in fingers.items():
        a, b, c = Vector((x, y, z)), Vector((x * 1.1, y - ln * .5, z)), Vector((x * 1.16, y - ln, z - .04))
        w1, w2 = {f'Fin{k}1': 1}, {f'Fin{k}2': 1}
        m.ellipsoid(a, (.17, .17, .17), 'Gold', {f'Fin{k}1': .5, 'Hips': .5}, 9, 6)
        m.tube([(a, .14, .14, w1), (b, .13, .13, w1)], 'Bronze', 9, ref=(1, 0, 0))
        m.ellipsoid(b, (.145, .145, .145), 'BronzeDark', {f'Fin{k}1': .5, f'Fin{k}2': .5}, 9, 6)
        m.tube([(b, .125, .125, w2), (b.lerp(c, .6), .11, .11, w2)], 'BronzeLight', 9, ref=(1, 0, 0), tip=(c + Vector((0, -.14, -.05)), w2))
        m.spike(a.lerp(b, .5) + Vector((0, 0, .1)), (.06, 0, 0), (0, .08, 0), a.lerp(b, .5) + Vector((0, .05, .3)), 'Iron', w1)
    a, b, c = (rig.head['Thumb1'], rig.head['Thumb2'], rig.tail['Thumb2'])
    w1, w2 = {'Thumb1': 1}, {'Thumb2': 1}
    m.tube([(a, .19, .18, H), (b, .15, .15, w1)], 'Bronze', 9, ref=(0, 0, 1))
    m.ellipsoid(b, (.16, .16, .16), 'BronzeDark', {'Thumb1': .5, 'Thumb2': .5}, 9, 6)
    m.tube([(b, .14, .14, w2), (b.lerp(c, .6), .12, .12, w2)], 'BronzeLight', 9, ref=(0, 0, 1), tip=(c + Vector((0, -.12, 0)), w2))
    m.finalize(mats, rig.obj, col, sharp_angle=44)

    acts = rk.Actions()

    def curl(k1, k2, thumb=0, fan=0):
        p = {'Thumb1.yaw': -thumb, 'Thumb2.yaw': -thumb * 1.2}
        for i, k in enumerate('ABCD'):
            p |= {f'Fin{k}1.pitch': k1, f'Fin{k}2.pitch': k2, f'Fin{k}1.yaw': fan * (1.5 - i)}
        return p
    REST, FIST, FLAT = curl(16, 24, 8, 3), curl(82, 96, 48), curl(-4, 2, -8, 5)

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        p = P(REST)
        for i, k in enumerate('ABCD'):
            add(p, {f'Fin{k}1.pitch': 9 * math.sin(a - .5 * i), f'Fin{k}2.pitch': 10 * math.sin(a - .5 * i - .5)})
        return p

    @acts.add('Fist', 12)
    def fist(f):
        return rk.sample([(0, REST, 'out'), (8, FIST), (12, FIST)], f)

    @acts.add('Flat', 12)
    def flat(f):
        return rk.sample([(0, REST, 'out'), (8, FLAT), (12, FLAT)], f)

    @acts.add('Limp', 40, loop=True)
    def limp(f):   # cracked: it twitches on the floor
        a = TAU * f / 40
        p = curl(34, 40, 20, 5)
        for i, k in enumerate('ABCD'):
            add(p, {f'Fin{k}2.pitch': 12 * max(0, math.sin(3 * a + i))})
        return p

    finish('CurfewHand', rig, acts, ortho=3.4, center_z=0)


BUILD = {'Tocsin': build_tocsin, 'Vesper': build_vesper, 'Verger': build_verger, 'Curfew': build_curfew, 'CurfewHand': build_curfew_hand}
for creature in ONLY:
    print('Building', creature)
    BUILD[creature]()
print('Done')
