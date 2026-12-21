"""
HeroQuest - creatures of the Breathless Vault for Blender 5.2 (uses rigkit.py).

  Clinker   stone tick, 0.5 m tall. Coils, then leaps. A shield knocks it onto its back.
  Whistler  floating carved mask that inhales and spits wind orbs. Origin = centre of the mask.
  Borrun    the Wind-Eater, a 2.4 m tall toad-tortoise with the stolen wind in its shell.

Outputs (per creature)
  assets/characters/<name>/<name>.glb   mesh + skin + clips (Y-up, faces +Z in Godot)
  art/previews/<name>/*.png             contact sheets (with --previews)

Run from the project root (one process per creature is fastest):
  blender --background --factory-startup --python art/blender/build_vault_creatures.py -- --only Clinker --previews

The clip lengths and contact frames below are constants in Clinker.cs, Whistler.cs and Borrun.cs.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
import rigkit as rk  # noqa: E402
from rigkit import P, add, g, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Quaternion, Vector  # noqa: E402

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
ONLY = ARGS[ARGS.index('--only') + 1].split(',') if '--only' in ARGS else ['Clinker', 'Whistler', 'Borrun']
ROOT = Path(__file__).resolve().parents[2]
SIDES = (('L', 1), ('R', -1))


class BeastRig(rk.Rig):
    """Free-form creature. Pose keys are '<Bone>.pitch/.side/.yaw/.twist' in degrees, hips.x/y/z in
    metres, and for every leg '<leg>.x/.y/.z' = foot offset from its rest position with '.toe'
    (foot pitch). Feet stay planted in the world unless '<leg>.free' ties them to the body."""

    def __init__(self, name, bones, collection, legs):
        super().__init__(name, bones, collection, chest='Hips', weapon='-')
        self.tail = {b.name: b.tail_local.copy() for b in self.obj.data.bones}
        self.legs = legs   # leg: (upper bone, lower bone, foot bone or None, knee direction)

    def to_bones(self, p):
        q = {b: self.ops_to_q(b, [('T', g(p, b + '.twist')), ('Z', g(p, b + '.yaw')),
                                  ('Y', g(p, b + '.side')), ('X', g(p, b + '.pitch'))]) for b in self.order}
        loc = Vector((g(p, 'hips.x'), g(p, 'hips.y'), g(p, 'hips.z')))
        D, H = self.fk(q, loc)
        for leg, (up, lo, foot, pole) in self.legs.items():
            u = self.head[lo] - self.head[up]
            rest = self.head[foot] if foot else self.tail[lo]
            v = rest - self.head[lo]
            want = rest + Vector((g(p, leg + '.x'), g(p, leg + '.y'), g(p, leg + '.z')))
            free = max(0.0, min(1.0, g(p, leg + '.free')))   # splines can overshoot
            goal = want.lerp(H['Hips'] + D['Hips'] @ (want - self.head['Hips']), free)
            d = goal - H[up]
            reach = max(abs(u.length - v.length) + .004, min(u.length + v.length - .004, d.length))
            axis = d.normalized()
            body = D[self.parent[up]]
            bend = body @ Vector(pole)
            bend = (bend - axis * bend.dot(axis)).normalized()
            along = (u.length_squared + reach ** 2 - v.length_squared) / (2 * reach)
            knee = axis * along + bend * math.sqrt(max(0, u.length_squared - along ** 2))
            hinge, rest_hinge = bend.cross(axis), u.cross(v).normalized()

            def align(src, dst):
                return (rk.frame_rot(dst.normalized(), hinge)
                        @ rk.frame_rot(src.normalized(), rest_hinge).transposed()).to_quaternion()

            thigh, shin = align(u, knee), align(v, axis * reach - knee)
            q[up], q[lo] = body.inverted() @ thigh, thigh.inverted() @ shin
            if foot:
                flat = Quaternion().slerp(D['Hips'], free) @ Quaternion((1, 0, 0), math.radians(g(p, leg + '.toe')))
                q[foot] = shin.inverted() @ flat
        return q, loc


def stride(p, leg, phase, support, length, lift, toe=0):
    """Foot path of one leg: planted for `support` of the cycle, then swung forward (-Y)."""
    phase %= 1
    u = max(0, (phase - support) / (1 - support))
    p[leg + '.y'] = -length * (.5 * support - phase + smoothstep(0, 1, u))
    p[leg + '.z'] = lift * math.sin(math.pi * u) ** 2
    p[leg + '.toe'] = toe * math.sin(TAU * u)


def finish(name, rig, actions, scaled=(), ortho=2.2, center_z=.75):
    baked = rk.bake(rig, actions, skip=('Root',))
    for bone in scaled:   # rigkit bakes rotations only: add '<bone>.scale' (1 + value)
        pb = rig.obj.pose.bones[bone]
        for clip, frames, _, fn in actions:
            rig.obj.animation_data.action = baked[clip]
            for f in range(frames + 1):
                pb.scale = Vector((1, 1, 1)) * (1 + g(fn(f), bone + '.scale'))
                pb.keyframe_insert('scale', frame=f, group=bone)
        pb.scale = (1, 1, 1)
    out = ROOT / 'assets' / 'characters' / name.lower() / f'{name.lower()}.glb'
    rk.export_glb(out, rig, baked['Idle'])
    print('Exported', out)
    if '--previews' in ARGS:
        rk.render_previews(rig, actions, baked, ROOT / 'art' / 'previews' / name.lower(), ortho=ortho, center_z=center_z)


# ----------------------------------------------------------------------------
# Clinker
# ----------------------------------------------------------------------------
def build_clinker():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Slate': (.24, .3, .41), 'SlateLight': (.42, .51, .6), 'Basalt': (.13, .14, .2),
                              'Bronze': (.74, .47, .2), 'Bone': (.9, .79, .58), 'Paint': (.83, .22, .16),
                              'Glow': (1, .56, .14)}, metal={'Bronze': .5})
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False),
             ('Hips', (0, .02, .3), (0, .02, .42), 'Root', True),
             ('Rear', (0, .13, .33), (0, .42, .3), 'Hips', True),
             ('Head', (0, -.2, .3), (0, -.4, .27), 'Hips', True)]
    legs = {}
    for s, sx in SIDES:
        bones.append((f'Jaw{s}', (.09 * sx, -.38, .22), (.1 * sx, -.6, .19), 'Head', True))
        for i, y in enumerate((-.15, .03, .21)):
            up, lo = f'Leg{s}{i}', f'Shin{s}{i}'
            bones += [(up, (.18 * sx, y, .27), (.42 * sx, y * 1.7 - .01, .43), 'Hips', True),
                      (lo, (.42 * sx, y * 1.7 - .01, .43), (.61 * sx, y * 2.5 - .02, 0), up, True)]
            legs[f'{s}{i}'] = (up, lo, None, (.45 * sx, 0, 1))
    rig = BeastRig('Clinker', bones, col, legs)

    m = rk.MeshBuilder('ClinkerBody')
    HIPS, REAR, HEAD = {'Hips': 1}, {'Rear': 1}, {'Head': 1}

    def rough(amount):
        return lambda p, d: p + d * (rk.bumps(p * 1.7, amount) + amount * .35 * math.sin(9 * d.x) * math.sin(8 * d.y))

    m.ellipsoid((0, .03, .28), (.22, .3, .13), 'Basalt', HIPS, 12, 7)
    # Overlapping shell plates, each with a pale worn rim, tail to head.
    for c, r, w, tilt in (((0, .34, .3), (.23, .2, .19), REAR, -.5), ((0, .18, .33), (.29, .21, .235), REAR, -.22),
                          ((0, -.01, .34), (.32, .2, .25), HIPS, 0), ((0, -.2, .33), (.27, .18, .2), HEAD, .3)):
        rot = Matrix.Rotation(tilt, 3, 'X')
        m.ellipsoid(c, r, 'Slate', w, 12, 8, keep=lambda d: d.z > -.18, rot=rot, post=rough(.02))
        c2 = Vector(c) + rot @ Vector((0, .035, -.018))
        m.ellipsoid(c2, (r[0] * 1.05, r[1] * 1.04, r[2] * .93), 'SlateLight', w, 12, 8,
                    keep=lambda d: -.3 < d.z < .42, rot=rot)
    # Ember crystals growing between the plates.
    for y, z, h, w in ((.4, .43, .12, REAR), (.26, .53, .17, REAR), (.08, .575, .2, HIPS), (-.11, .56, .15, HIPS)):
        for dx, lean, k in ((0, 0, 1), (.075, .06, .62), (-.07, -.055, .7)):
            m.spike((dx, y, z - .05), (.034 * k, 0, 0), (0, .038 * k, 0), (dx + lean, y + .06, z + h * k), 'Glow', w)
    # Head: bone face plate, four ember eyes, banded pincers.
    m.ellipsoid((0, -.33, .26), (.17, .13, .11), 'Basalt', HEAD, 12, 7)
    m.ellipsoid((0, -.36, .31), (.15, .09, .085), 'Bone', HEAD, 10, 6, keep=lambda d: d.z > -.35,
                rot=Matrix.Rotation(.5, 3, 'X'))
    m.spike((0, -.44, .33), (.03, 0, 0), (0, .02, .02), (0, -.5, .43), 'Paint', HEAD)
    for s, sx in SIDES:
        for x, y, z, r in ((.075, -.437, .285, .031), (.128, -.395, .295, .021)):
            m.ellipsoid((x * sx, y, z), (r, r * .8, r), 'Glow', HEAD, 8, 5)
        jaw = {f'Jaw{s}': 1}
        m.tube([((.095 * sx, -.37, .22), .045, .04, jaw), ((.165 * sx, -.47, .2), .042, .034, jaw),
                ((.15 * sx, -.57, .185), .03, .024, jaw)], 'Bronze', 7, tip=((.055 * sx, -.64, .18), jaw))
        m.spike((.14 * sx, -.51, .195), (0, .025, 0), (0, 0, .018), (.06 * sx, -.525, .19), 'Bone', jaw)
        for i, y in enumerate((-.15, .03, .21)):
            up, lo = f'Leg{s}{i}', f'Shin{s}{i}'
            a, b, c = rig.head[up], rig.head[lo], rig.tail[lo]
            m.tube([(a, .05, .045, {up: 1}), (a.lerp(b, .55), .042, .038, {up: 1}), (b, .036, .036, {up: .5, lo: .5})],
                   'Basalt', 7)
            m.ellipsoid(b, (.05, .046, .046), 'Bronze', {up: .5, lo: .5}, 8, 5)
            m.tube([(b, .04, .034, {up: .4, lo: .6}), (b.lerp(c, .45), .034, .03, {lo: 1})], 'Slate', 7,
                   tip=(c, {lo: 1}))
    m.finalize(mats, rig.obj, col, sharp_angle=42)

    acts = rk.Actions()
    NEAR = [(s + str(i), sx, i) for s, sx in SIDES for i in range(3)]

    @acts.add('Idle', 40, loop=True)
    def idle(f):
        a = TAU * f / 40
        return {'hips.z': .012 * math.sin(a), 'Head.yaw': 11 * math.sin(a + .5), 'Rear.pitch': 4 * math.sin(a - .6),
                'JawL.yaw': 9 + 9 * math.sin(2 * a), 'JawR.yaw': -9 - 9 * math.sin(2 * a), 'Hips.side': 2 * math.sin(a)}

    @acts.add('Skitter', 12, loop=True)
    def skitter(f):   # alternating tripods, authored at 2.6 m/s
        a = TAU * f / 12
        p = {'hips.z': .012 * math.cos(2 * a), 'Hips.side': 4 * math.sin(a), 'Hips.yaw': 3 * math.cos(a),
             'Head.yaw': -4 * math.cos(a), 'Rear.yaw': 7 * math.cos(a - .5), 'Rear.pitch': 3 * math.sin(2 * a),
             'JawL.yaw': 14, 'JawR.yaw': -14}
        for leg, sx, i in NEAR:
            stride(p, leg, f / 12 + (.5 if (i + (sx > 0)) % 2 else 0), .5, 2.6 * 12 / 30, .13)
        return p

    LOW = {'hips.z': -.12, 'hips.y': .13, 'Hips.pitch': -13, 'Head.pitch': 12, 'Rear.pitch': -24,
           'JawL.yaw': 38, 'JawR.yaw': -38}

    @acts.add('Coil', 18)
    def coil(f):   # telegraph: sinks back on its haunches and rattles
        p = rk.sample([(0, {}, 'out'), (7, LOW), (18, P(LOW, hips__y=.17))], f)
        k = smoothstep(5, 9, f)
        return add(p, {'Hips.side': 4 * k * math.sin(f * 2.6), 'Rear.yaw': 9 * k * math.sin(f * 2.6 + 1)})

    TUCK = {'JawL.yaw': 48, 'JawR.yaw': -48, 'Hips.pitch': -12, 'Rear.pitch': 16, 'Head.pitch': -14}
    for leg, sx, i in NEAR:
        TUCK |= {leg + '.free': 1, leg + '.x': -.13 * sx, leg + '.y': (.16, .1, .2)[i], leg + '.z': .1}

    @acts.add('Leap', 14)
    def leap(f):
        burst = P(TUCK, Hips__pitch=-24)
        for leg, _, i in NEAR:
            burst[leg + '.y'] = .3 - .06 * i
            burst[leg + '.z'] = -.02
        return rk.sample([(0, LOW, 'out'), (3, burst), (8, TUCK), (14, TUCK)], f)

    @acts.add('Land', 12)
    def land(f):
        return rk.sample([(0, TUCK, 'out'), (3, {'hips.z': -.15, 'Head.pitch': 10, 'JawL.yaw': -14, 'JawR.yaw': 14}),
                          (8, {'hips.z': .02}), (12, {})], f)

    BACK = {'Hips.side': 180, 'hips.z': -.02, 'Rear.pitch': 12, 'Head.pitch': -8}

    def flail(p, a, k=1.0):
        for n, (leg, sx, i) in enumerate(NEAR):
            p |= {leg + '.free': 1, leg + '.x': (-.12 + .07 * math.sin(a + n * 1.3)) * sx * k,
                  leg + '.z': (.14 + .13 * math.sin(a + n * 2.1)) * k, leg + '.y': .12 * math.cos(a + n * 1.7) * k}
        return p

    @acts.add('Flipped', 24, loop=True)
    def flipped(f):
        a = TAU * f / 24
        return flail(P(BACK, Hips__side=180 + 9 * math.sin(a), Head__yaw=14 * math.sin(a), JawL__yaw=20 * math.sin(2 * a),
                       JawR__yaw=-20 * math.sin(2 * a)), a)

    @acts.add('Righten', 16)
    def righten(f):
        k = smoothstep(2, 12, f)
        p = rk.sample([(0, BACK), (6, P(BACK, hips__z=.2)), (12, {'hips.z': -.08}), (16, {})], f)
        p['Hips.side'] = 180 * (1 - k)
        return flail(p, 0, 1 - k) if f < 12 else p

    @acts.add('Hit', 12)
    def hit(f):
        return rk.sample([(0, {}, 'out'), (3, {'hips.y': .09, 'hips.z': -.05, 'Hips.pitch': -16, 'Head.pitch': -20,
                                              'Rear.pitch': 14, 'JawL.yaw': 40, 'JawR.yaw': -40}),
                          (7, {'hips.y': .03, 'hips.z': -.04, 'Hips.pitch': 6}), (12, {})], f)

    @acts.add('Death', 30)
    def death(f):
        k = smoothstep(0, 9, f)
        p = rk.sample([(0, {}), (5, {'hips.z': .26, 'Head.pitch': -30}), (10, {'hips.z': -.04}), (13, {'hips.z': .03}),
                       (16, {'hips.z': -.05}), (30, {'hips.z': -.06, 'Head.pitch': 20, 'Rear.pitch': 34})], f)
        p['Hips.side'] = 180 * k
        curl = smoothstep(10, 24, f)
        for leg, sx, i in NEAR:
            p |= {leg + '.free': k, leg + '.x': -.36 * sx * curl, leg + '.z': .2 * curl, leg + '.y': (.2, 0, -.24)[i] * curl}
        return p

    finish('Clinker', rig, acts, ortho=1.7, center_z=.36)


# ----------------------------------------------------------------------------
# Whistler
# ----------------------------------------------------------------------------
def build_whistler():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Mask': (.93, .84, .64), 'Wood': (.5, .31, .17), 'Ink': (.08, .06, .1), 'Teal': (.09, .47, .47),
                              'Indigo': (.1, .19, .34), 'Gold': (.98, .72, .27), 'Paint': (.83, .22, .16),
                              'Silk': (.96, .9, .7), 'Glow': (.35, 1, .92)}, metal={'Gold': .5})
    bones = [('Root', (0, 0, -.6), (0, 0, -.5), None, False),
             ('Hips', (0, 0, 0), (0, 0, .2), 'Root', True),
             ('Jaw', (0, -.13, -.13), (0, -.2, -.34), 'Hips', True),
             ('Halo', (0, .13, .06), (0, .3, .06), 'Hips', True)]
    for s, sx in SIDES:
        bones += [(f'Wing{s}', (.26 * sx, .05, .02), (.6 * sx, .08, .08), 'Hips', True),
                  (f'Tip{s}', (.6 * sx, .08, .08), (.96 * sx, .1, .0), f'Wing{s}', True)]
    for n, x in (('A', 0), ('B', .15), ('C', -.15)):
        for i in range(3):
            z = -.27 - .2 * i
            bones.append((f'Tail{n}{i}', (x, .05, z), (x, .05, z - .2), 'Hips' if i == 0 else f'Tail{n}{i - 1}', True))
    rig = BeastRig('Whistler', bones, col, {})
    m = rk.MeshBuilder('WhistlerBody')
    H, JAW, HALO = {'Hips': 1}, {'Jaw': 1}, {'Halo': 1}

    # Tall carved mask over a dark hollow, with a round whistling mouth.
    m.ellipsoid((0, .06, .02), (.27, .2, .36), 'Indigo', H, 14, 10)
    m.ellipsoid((0, -.02, .06), (.3, .17, .37), 'Mask', H, 18, 12, keep=lambda d: d.y < .25 and d.z > -.62)
    for sx in (1, -1):
        rot = Matrix.Rotation(sx * .5, 3, 'Y')
        for y, rx, rz, mat in ((-.155, .1, .062, 'Teal'), (-.172, .08, .046, 'Ink'), (-.186, .056, .026, 'Glow')):
            m.ellipsoid((.125 * sx, y, .15), (rx, .024, rz), mat, H, 12, 7, rot=rot)
        m.spike((.13 * sx, -.15, .25), (.08, 0, .03 * sx), (0, .02, 0), (.3 * sx, -.07, .4), 'Gold', H)
        m.spike((.21 * sx, -.12, .02), (.024, 0, 0), (0, .015, .03), (.17 * sx, -.13, -.17), 'Paint', H)
        m.spike((.1 * sx, -.17, .3), (.024, 0, 0), (0, .015, 0), (.065 * sx, -.16, .43), 'Paint', H)
    m.spike((0, -.18, .22), (.03, 0, 0), (0, .03, 0), (0, -.27, .02), 'Gold', H)
    m.ellipsoid((0, -.17, .33), (.034, .024, .05), 'Glow', H, 8, 5)
    for y, r, mat, w in ((-.15, .115, 'Gold', H), (-.172, .092, 'Ink', H), (-.176, .05, 'Glow', H)):
        m.ellipsoid((0, y, -.12), (r, .03, r), mat, w, 14, 7)
    m.ellipsoid((0, -.08, -.26), (.13, .1, .09), 'Mask', JAW, 12, 7)
    for sx in (-1, 0, 1):
        m.spike((.05 * sx, -.16, -.29), (.02, 0, 0), (0, .015, 0), (.055 * sx, -.17, -.38), 'Paint', JAW)

    def feather(base, out, width, colors, w, flat=(0, 1, 0)):
        """Folded blade with a gilt quill and a pale tip, visible from both sides."""
        base, out, flat = Vector(base), Vector(out), Vector(flat)
        side = out.cross(flat).normalized() * width
        pts = [(0, .45), (.3, 1), (.72, .82), (1, .06)]
        for (t0, k0), (t1, k1), mat in zip(pts, pts[1:], colors):
            for sgn in (1, -1):
                quad = [base + out * t0 + flat * .012, base + out * t0 + side * sgn * k0,
                        base + out * t1 + side * sgn * k1, base + out * t1 + flat * .012]
                for order in (quad, quad[::-1]):
                    m.face([m.vert(q, w(q) if callable(w) else w) for q in order], mat)
        m.tube([(base, .013, .013, w(base) if callable(w) else w),
                (base + out * .8, .006, .006, w(base + out * .8) if callable(w) else w)], 'Gold', 5)

    # Halo of eight blades that spins like a pinwheel.
    m.tube([((0, .1, .06), .13, .13, HALO), ((0, .17, .06), .11, .11, HALO)], 'Gold', 16, ref=(1, 0, 0))
    m.ellipsoid((0, .19, .06), (.06, .04, .06), 'Glow', HALO, 10, 6)
    for i in range(8):
        a = i * TAU / 8 + TAU / 16
        d = Vector((math.cos(a), .12, math.sin(a)))
        feather(Vector((0, .15, .06)) + d * .12, d * (.47 if i % 2 else .38), .075,
                ('Teal', 'Indigo', 'Silk') if i % 2 else ('Paint', 'Gold', 'Silk'), HALO, (0, 1, 0))
    for s, sx in SIDES:
        def wing_w(p, s=s, sx=sx):
            t = smoothstep(.45, .7, p.x * sx)
            return {f'Wing{s}': 1 - t, f'Tip{s}': t}
        for i in range(5):
            feather((.24 * sx + .07 * i * sx, .06, .03), (sx * (.34 + .07 * i), .03, -.32 + .085 * i), .06,
                    ('Teal', 'Teal' if i % 2 else 'Indigo', 'Silk'), wing_w)
        m.tube([((.2 * sx, .05, .02), .045, .045, wing_w), ((.62 * sx, .075, .07), .028, .028, wing_w)], 'Wood', 8,
               tip=((.98 * sx, .1, .04), {f'Tip{s}': 1}))
    for n, x, mat in (('A', 0, 'Paint'), ('B', .15, 'Teal'), ('C', -.15, 'Teal')):
        rows = []
        for j in range(7):
            z = -.25 - .1 * j
            w = rk.chain_weights(-z, [(f'Tail{n}{i}', .3 + .2 * i) for i in range(3)])
            half = .055 * (1 - .1 * j) + (.02 if j == 6 else 0)
            rows.append([m.vert((x - half, .05, z), w), m.vert((x + half, .05, z - (.05 if j == 6 else 0)), w)])
        for j in range(6):
            q = [rows[j][0], rows[j][1], rows[j + 1][1], rows[j + 1][0]]
            c = 'Gold' if j in (0, 5) else mat
            m.face(q, c)
            m.face([m.vert(m.v[i], m.w[i]) for i in q[::-1]], c)
    m.finalize(mats, rig.obj, col, sharp_angle=45)

    acts = rk.Actions()

    def drift(p, a, k=1.0):
        for n, ph in (('A', 0), ('B', 1.1), ('C', 2.0)):
            for i in range(3):
                add(p, {f'Tail{n}{i}.pitch': k * (6 + 11 * math.sin(a - ph - .8 * i)),
                        f'Tail{n}{i}.side': k * 7 * math.sin(a - ph * 1.7 - .9 * i)})
        return p

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        flap = math.sin(2 * a)
        p = {'hips.z': .05 * math.sin(a), 'Hips.side': 4 * math.sin(a + 1), 'Hips.pitch': 4 + 3 * math.sin(a - .7),
             'Halo.side': 360 * f / 60, 'Jaw.pitch': 4 * math.sin(2 * a)}
        for s, sx in SIDES:
            p |= {f'Wing{s}.side': sx * (-8 - 15 * flap), f'Tip{s}.side': sx * (6 - 17 * math.sin(2 * a - .8))}
        return drift(p, 2 * a)

    INHALE = {'Hips.pitch': -20, 'hips.y': .12, 'Jaw.pitch': -34, 'hips.z': .05}
    for s, sx in SIDES:
        INHALE |= {f'Wing{s}.side': -44 * sx, f'Wing{s}.yaw': -26 * sx, f'Tip{s}.side': -24 * sx}

    @acts.add('Aim', 30)
    def aim(f):   # telegraph: leans back and draws breath while the halo winds up
        p = rk.sample([(0, idle(0), 'out'), (12, INHALE), (30, P(INHALE, Hips__pitch=-26, hips__y=.17))], f)
        k = smoothstep(8, 26, f)
        p['Halo.side'] = 720 * (f / 30) ** 2
        p['hips.x'] = .008 * k * math.sin(f * 2.9)
        return p

    @acts.add('Shoot', 18)
    def shoot(f):   # the orb leaves on frame 3
        snap = P({'Hips.pitch': 24, 'hips.y': -.16, 'Jaw.pitch': -40})
        for s, sx in SIDES:
            snap |= {f'Wing{s}.side': 26 * sx, f'Wing{s}.yaw': 30 * sx, f'Tip{s}.side': 20 * sx}
        p = rk.sample([(0, aim(30), 'in'), (3, snap, 'out'), (8, P(snap, Hips__pitch=13, hips__y=-.02)), (18, idle(0))], f)
        p['Halo.side'] = 360 * smoothstep(0, 18, f)
        return p

    @acts.add('Hit', 14)
    def hit(f):
        jolt = {'Hips.pitch': -34, 'Hips.side': 18, 'hips.y': .2, 'Jaw.pitch': -30, 'WingL.side': 30, 'WingR.side': -30}
        p = rk.sample([(0, idle(0), 'out'), (3, jolt), (8, P(jolt, Hips__pitch=12, Hips__side=-9, hips__y=.04)), (14, idle(0))], f)
        p['Halo.side'] = -360 * smoothstep(0, 14, f)
        return p

    DOWN = {'Hips.pitch': -62, 'Hips.side': 14, 'Jaw.pitch': -24, 'WingL.side': 26, 'WingR.side': -34, 'TipL.side': 20,
            'TipR.side': -20}

    @acts.add('Dazed', 40, loop=True)
    def dazed(f):   # grounded on its back, halo stuttering
        a = TAU * f / 40
        return P(DOWN, Hips__side=14 + 5 * math.sin(a), Halo__side=22 * math.sin(3 * a), Jaw__pitch=-24 + 9 * math.sin(2 * a),
                 WingL__side=26 + 9 * math.sin(2 * a), WingR__side=-34 - 9 * math.sin(2 * a + .6))

    @acts.add('Death', 30)
    def death(f):
        p = rk.sample([(0, idle(0), 'out'), (5, {'Hips.pitch': -40, 'hips.z': .12, 'WingL.side': -60, 'WingR.side': 60}),
                       (16, P(DOWN, Hips__pitch=-84)), (30, P(DOWN, Hips__pitch=-88, WingL__side=40, WingR__side=-44))], f)
        p['Halo.side'] = 540 * (1 - (1 - f / 30) ** 3)
        return p

    finish('Whistler', rig, acts, ortho=2.5, center_z=-.1)


# ----------------------------------------------------------------------------
# Borrun, the Wind-Eater
# ----------------------------------------------------------------------------
def build_borrun():
    col = rk.reset_scene().collection
    mats = rk.make_materials({'Hide': (.25, .4, .38), 'HideDark': (.15, .26, .28), 'Belly': (.8, .7, .47),
                              'BellyDark': (.6, .43, .27), 'Shell': (.24, .28, .38), 'ShellLight': (.42, .48, .56),
                              'Moss': (.4, .6, .22), 'MossDark': (.2, .39, .17), 'Mask': (.92, .82, .6),
                              'Paint': (.83, .22, .16), 'Gold': (.94, .66, .24), 'Ink': (.08, .05, .08),
                              'Maw': (.42, .1, .13), 'Glow': (1, .66, .16), 'Core': (.3, 1, .95)}, metal={'Gold': .5})
    bones = [('Root', (0, 0, 0), (0, 0, .3), None, False),
             ('Hips', (0, .4, 1.1), (0, .4, 1.5), 'Root', True),
             ('Neck', (0, -.72, 1.22), (0, -1.05, 1.27), 'Hips', True),
             ('Head', (0, -1.05, 1.27), (0, -1.7, 1.3), 'Neck', True),
             ('Jaw', (0, -1.02, 1.1), (0, -1.75, .98), 'Head', True),
             ('Throat', (0, -.95, .92), (0, -1.1, .6), 'Neck', True),
             ('Tail1', (0, 1.7, .95), (0, 2.15, .8), 'Hips', True),
             ('Tail2', (0, 2.15, .8), (0, 2.65, .72), 'Tail1', True)]
    legs = {}
    for s, sx in SIDES:
        bones.append((f'Shut{s}', (.6 * sx, .42, 2.05), (0, .42, 2.3), 'Hips', True))
        for n, hip, knee, ankle in (('F', (.82, -.32, 1.1), (1.26, -.52, .68), (1.12, -.55, .2)),
                                    ('B', (.82, 1.15, 1.08), (1.3, 1.02, .66), (1.14, 1.22, .2))):
            q = [Vector((v[0] * sx, v[1], v[2])) for v in (hip, knee, ankle)]
            up, lo, ft = f'Up{n}{s}', f'Lo{n}{s}', f'Ft{n}{s}'
            bones += [(up, q[0], q[1], 'Hips', True), (lo, q[1], q[2], up, True),
                      (ft, q[2], q[2] + Vector((0, -.35, -.13)), lo, True)]
            legs[n + s] = (up, lo, ft, (sx, -.35 if n == 'F' else -.2, .25))
    rig = BeastRig('Borrun', bones, col, legs)
    m = rk.MeshBuilder('BorrunBody')
    B, HD, JW = {'Hips': 1}, {'Head': 1}, {'Jaw': 1}

    def lump(amount):
        return lambda p, d: p + d * rk.bumps(p * .55, amount)

    # Torso under a dome of basalt scutes.
    m.ellipsoid((0, .42, 1.08), (1.08, 1.4, .68), 'Hide', B, 20, 12, post=lump(.05))
    m.ellipsoid((0, .3, .86), (.86, 1.18, .5), 'Belly', B, 18, 10, keep=lambda d: d.z < .3)
    SHELL_C, SHELL_R = Vector((0, .45, 1.28)), Vector((1.27, 1.42, .86))
    m.ellipsoid(SHELL_C, SHELL_R, 'HideDark', B, 24, 12, keep=lambda d: d.z > -.12)
    m.tube([(SHELL_C + Vector((0, 0, z)), rx, ry, B) for z, rx, ry in
            ((-.17, 1.42, 1.27), (-.05, 1.51, 1.36), (.07, 1.46, 1.31))],
           ['Gold', 'ShellLight'], 28, ref=(0, 1, 0), cap0=False, cap1=False)

    def scute(lat, lon, r, mat, k=0):
        d = Vector((math.cos(lat) * math.cos(lon), math.cos(lat) * math.sin(lon), math.sin(lat)))
        c = SHELL_C + Vector((d.x * SHELL_R.x, d.y * SHELL_R.y, d.z * SHELL_R.z)) * 1.01
        n = Vector((d.x / SHELL_R.x, d.y / SHELL_R.y, d.z / SHELL_R.z)).normalized()
        t = n.cross(Vector((0, 0, 1))).normalized()
        b = n.cross(t)
        rings = [(c - n * .06, r, r, B), (c + n * .07, r * .95, r * .95, B), (c + n * .15, r * .7, r * .7, B)]
        m.tube(rings, [mat, 'ShellLight'], 6, ref=b, cap0=False)
        if k == 1:   # worn stone spur
            m.spike(c + n * .12, t * r * .34, b * r * .34, c + n * (.12 + r * 1.05) + b * .1, 'Mask', B)
        if k == 2:   # carved ring with a jewel
            m.tube([(c + n * .15, r * .44, r * .44, B), (c + n * .19, r * .36, r * .36, B)], 'Gold', 10, ref=b)
            m.ellipsoid(c + n * .19, (r * .2,) * 3, 'Paint', B, 8, 5)

    for i in range(10):
        a = TAU * (i + .5) / 10
        scute(.2, a, .39, 'Shell', 1 if i % 2 else 0)
    for i in range(7):
        a = TAU * (i + .25) / 7
        scute(.72, a, .36, 'Shell', 2 if i % 2 == 0 else 1)
    for i in range(16):   # moss in the seams
        a, lat = i * 2.4, .1 + .75 * ((i * 7) % 16) / 16
        d = Vector((math.cos(lat) * math.cos(a), math.cos(lat) * math.sin(a), math.sin(lat)))
        c = SHELL_C + Vector((d.x * SHELL_R.x, d.y * SHELL_R.y, d.z * SHELL_R.z)) * 1.04
        m.ellipsoid(c, (.17 + .06 * math.sin(i), .19, .1), 'Moss' if i % 3 else 'MossDark', B, 8, 5, post=lump(.05))

    # The core: the stolen wind, under two hinged shutters.
    TOP = Vector((0, .42, 2.08))
    m.tube([(TOP + Vector((0, 0, z)), r, r, B) for z, r in ((-.12, .72), (.05, .69), (.07, .56), (-.02, .5))],
           ['Gold', 'Gold', 'Ink'], 20, ref=(0, 1, 0), cap0=False)
    m.ellipsoid(TOP + Vector((0, 0, .05)), (.36, .36, .28), 'Core', B, 10, 7)
    for i in range(6):
        a = TAU * i / 6
        m.spike(TOP + Vector((.24 * math.cos(a), .24 * math.sin(a), .1)), (.08, 0, 0), (0, .08, 0),
                TOP + Vector((.33 * math.cos(a), .33 * math.sin(a), .36 + .07 * (i % 2))), 'Core', B)
    for s, sx in SIDES:
        w = {f'Shut{s}': 1}
        for k, mat in ((1, 'Shell'), (.94, 'Ink')):
            m.ellipsoid(TOP + Vector((0, 0, .02)), (.7 * k, .74 * k, .44 * k), mat, w, 24, 10,
                        keep=lambda d, sx=sx: d.z > .02 and d.x * sx > 0,
                        post=(lambda p, d: p + d * .03 * math.cos(6 * math.atan2(d.y, d.x))) if k == 1 else None)
        m.tube([(TOP + Vector((sx * .035, -.72 * math.cos(t), .46 * math.sin(t) + .02)), .05, .04, w)
                for t in [math.pi * j / 10 for j in range(11)]], 'Gold', 6, ref=(1, 0, 0))
        m.spike(TOP + Vector((.36 * sx, 0, .36)), (.12, 0, 0), (0, .14, 0), TOP + Vector((.56 * sx, 0, .74)), 'Mask', w)

    # Neck and bellows throat.
    m.tube([((0, -.45, 1.15), .74, .6, B), ((0, -.75, 1.2), .66, .52, {'Hips': .5, 'Neck': .5}),
            ((0, -1.0, 1.24), .6, .46, {'Neck': .6, 'Head': .4}), ((0, -1.2, 1.28), .55, .42, HD)], 'Hide', 16, ref=(1, 0, 0))
    rings = []
    for i in range(9):
        t = i / 8
        r = (.3 + .26 * math.sin(math.pi * t)) * (1.13 if i % 2 else .9)
        rings.append(((0, -1.42 + .95 * t, .92 - .2 * math.sin(math.pi * t)), r * 1.25, r * .86,
                      {'Throat': math.sin(math.pi * min(1, max(0, t))) * .9 + .1, 'Neck': .12}))
    m.tube(rings, ['Belly', 'BellyDark'] * 4, 16, ref=(1, 0, 0))

    # Head: broad, flat and mostly mouth, behind a carved brow plate.
    m.ellipsoid((0, -1.42, 1.38), (.76, .66, .36), 'Hide', HD, 20, 10, keep=lambda d: d.z > -.35, post=lump(.03))
    m.ellipsoid((0, -1.4, 1.25), (.69, .6, .16), 'Maw', HD, 18, 6)
    m.ellipsoid((0, -1.6, 1.5), (.56, .44, .22), 'Mask', HD, 18, 8, keep=lambda d: d.z > -.05,
                rot=Matrix.Rotation(.28, 3, 'X'))
    m.spike((0, -1.92, 1.5), (.1, 0, 0), (0, .06, .05), (0, -2.12, 1.76), 'Mask', HD)
    m.ellipsoid((0, -1.72, 1.7), (.09, .12, .05), 'Paint', HD, 8, 5)
    for s, sx in SIDES:
        eye = Vector((.47 * sx, -1.56, 1.66))
        for off, r, mat in ((0, .2, 'HideDark'), (.045, .175, 'Mask'), (.085, .15, 'Ink'), (.11, .13, 'Glow')):
            m.ellipsoid(eye + Vector((.55 * sx, -.8, .22)).normalized() * off, (r,) * 3, mat, HD, 12, 8)
        m.ellipsoid(eye + Vector((.55 * sx, -.8, .22)).normalized() * .215, (.035, .035, .1), 'Ink', HD, 8, 5)
        m.spike((.32 * sx, -1.78, 1.64), (.07, 0, 0), (0, .05, .03), (.7 * sx, -1.6, 1.98), 'Mask', HD)   # angry brow
        m.spike((.2 * sx, -1.9, 1.46), (.035, 0, 0), (0, .03, 0), (.25 * sx, -2.0, 1.42), 'Paint', HD)
        horn = [((.5, -1.2, 1.62), .15), ((.82, -1.05, 1.84), .13), ((1.06, -1.16, 2.06), .095), ((1.1, -1.42, 2.2), .055)]
        m.tube([(Vector((p[0] * sx, p[1], p[2])), r, r, HD) for p, r in horn], ['Mask', 'BellyDark', 'Mask'], 9,
               ref=(0, 1, 0), tip=((1.0 * sx, -1.66, 2.24), HD))
        for p, r in (horn[1], horn[2]):
            c = Vector((p[0] * sx, p[1], p[2]))
            m.tube([(c - Vector((.03 * sx, 0, .03)), r * 1.16, r * 1.16, HD), (c + Vector((.03 * sx, 0, .03)), r * 1.12, r * 1.12, HD)],
                   'Gold', 9, ref=(0, 1, 0))
        for i in range(4):
            a = .25 + i * .3
            m.spike((.64 * math.sin(a) * sx, -1.42 - .55 * math.cos(a), 1.27), (.045, 0, 0), (0, .045, 0),
                    (.66 * math.sin(a) * sx, -1.43 - .57 * math.cos(a), 1.08), 'Mask', HD)
        for a, h in ((.42, .34), (.98, .22)):   # tusks
            c = Vector((.62 * math.sin(a) * sx, -1.42 - .56 * math.cos(a), 1.0))
            m.tube([(c, .075, .075, JW), (c + Vector((.06 * sx, -.06, h * .6)), .058, .058, JW)], 'Mask', 7, ref=(1, 0, 0),
                   tip=(c + Vector((.04 * sx, -.02, h * 1.25)), JW))
    m.ellipsoid((0, -1.4, 1.1), (.74, .67, .27), 'Hide', JW, 20, 10, keep=lambda d: d.z < .05, post=lump(.03))
    m.ellipsoid((0, -1.4, 1.1), (.68, .61, .08), 'Maw', JW, 18, 6)
    m.ellipsoid((0, -1.45, 1.14), (.3, .42, .07), 'Paint', JW, 12, 6)
    m.ellipsoid((0, -1.5, .93), (.52, .5, .14), 'Belly', JW, 14, 6, keep=lambda d: d.z < .2)
    m.ellipsoid((0, -.98, 1.17), (.27, .06, .13), 'Core', HD, 12, 6)   # wind glowing deep in the gullet

    # Legs, tail.
    for leg, (up, lo, ft, _) in legs.items():
        sx = 1 if leg.endswith('L') else -1
        a, b, c = rig.head[up], rig.head[lo], rig.head[ft]
        m.tube([(a + Vector((-.16 * sx, 0, .06)), .4, .42, {'Hips': .6, up: .4}), (a.lerp(b, .5), .36, .38, {up: 1}),
                (b, .3, .31, {up: .5, lo: .5}), (b.lerp(c, .5), .27, .28, {lo: 1}), (c, .25, .26, {lo: .6, ft: .4})],
               ['Hide', 'Hide', 'HideDark', 'HideDark'], 14, ref=(0, 1, 0))
        m.ellipsoid(b + Vector((.13 * sx, -.1, .05)), (.2, .2, .2), 'ShellLight', {up: .5, lo: .5}, 8, 6)
        m.tube([(b.lerp(c, t), r, r, {lo: 1}) for t, r in ((.58, .29), (.66, .32), (.8, .32), (.88, .29))],
               ['Gold', 'Paint', 'Gold'], 14, ref=(0, 1, 0))
        m.ellipsoid(c + Vector((0, -.08, -.08)), (.31, .37, .14), 'HideDark', {ft: 1}, 14, 7,
                    post=lambda p, d: Vector((p.x, p.y, max(p.z, .004))))
        for dx in (-.18, 0, .18):
            p = c + Vector((dx, -.38, -.13))
            m.spike(p, (.065, 0, 0), (0, .02, .06), p + Vector((dx * .3, -.22, -.04)), 'Mask', {ft: 1})
    m.tube([((0, 1.5, 1.0), .4, .36, B), ((0, 1.85, .9), .28, .26, {'Tail1': 1}), ((0, 2.15, .8), .2, .19, {'Tail1': .5, 'Tail2': .5}),
            ((0, 2.5, .74), .15, .15, {'Tail2': 1})], ['Hide', 'Hide', 'HideDark'], 12, ref=(1, 0, 0))
    m.ellipsoid((0, 2.68, .72), (.26, .3, .24), 'Shell', {'Tail2': 1}, 8, 6)
    for i in range(6):
        a = TAU * i / 6
        d = Vector((math.cos(a), .15, math.sin(a)))
        m.spike(Vector((0, 2.68, .72)) + d * .18, d.cross(Vector((0, 1, 0))).normalized() * .07, (0, .07, 0),
                Vector((0, 2.7, .72)) + d * .43, 'Mask', {'Tail2': 1})
    m.finalize(mats, rig.obj, col, sharp_angle=44)

    acts = rk.Actions()
    FEET = ('FL', 'FR', 'BL', 'BR')

    def heave(a, k=1.0):
        return {'hips.z': -.035 * k * math.sin(a), 'Neck.pitch': 3 * k * math.sin(a - .6), 'Throat.scale': .12 * k * math.sin(a),
                'Head.pitch': -3 * k * math.sin(a - .9), 'Jaw.pitch': -4 * k + -3 * k * math.sin(a - .3)}

    def tail(p, a, k=1.0):
        return add(p, {'Tail1.yaw': 13 * k * math.sin(a), 'Tail2.yaw': 17 * k * math.sin(a - .8)})

    @acts.add('Idle', 80, loop=True)
    def idle(f):
        a = TAU * f / 80
        return tail(add(heave(2 * a), {'Head.yaw': 6 * math.sin(a), 'Hips.side': 1.2 * math.sin(a)}), a)

    @acts.add('Walk', 40, loop=True)
    def walk(f):   # authored at 1.5 m/s
        a = TAU * f / 40
        p = {'hips.z': -.05 + .035 * math.cos(2 * a), 'hips.x': .05 * math.sin(a), 'Hips.side': 3.5 * math.sin(a),
             'Hips.yaw': 3 * math.cos(a), 'Neck.yaw': -5 * math.cos(a), 'Head.pitch': 3 * math.sin(2 * a), 'Jaw.pitch': -4}
        for leg, ph in (('FL', 0), ('BR', .08), ('FR', .5), ('BL', .58)):
            stride(p, leg, f / 40 + ph, .64, 1.5 * 40 / 30, .22, 14)
        return tail(p, a, 1.3)

    REAR = {'Hips.pitch': -27, 'hips.y': .3, 'hips.z': .42, 'Neck.pitch': -10, 'Head.pitch': 8, 'Jaw.pitch': -20,
            'Tail1.pitch': 20, 'Throat.scale': .25}
    for s, sx in SIDES:
        REAR |= {f'F{s}.free': .85, f'F{s}.y': -.32, f'F{s}.z': .42, f'F{s}.toe': 24}
    BRACE = {'hips.z': -.2, 'hips.y': .12, 'Hips.pitch': 3, 'Neck.pitch': 6, 'Head.pitch': -8, 'Jaw.pitch': -4}

    @acts.add('Stomp', 52)
    def stomp(f):   # both front feet strike the floor on frame 27
        slam = {'hips.z': -.27, 'hips.y': -.06, 'Hips.pitch': 8, 'Neck.pitch': 14, 'Head.pitch': -10, 'Jaw.pitch': -16,
                'Throat.scale': -.2, 'Tail1.pitch': -16}
        p = rk.sample([(0, idle(0), 'out'), (7, BRACE), (18, REAR), (23, P(REAR, Hips__pitch=-29, hips__z=.45), 'in'),
                       (27, slam, 'out'), (31, P(slam, hips__z=-.19, Hips__pitch=5)), (40, slam), (52, idle(0))], f)
        return p

    @acts.add('Rake', 34)
    def rake(f):   # charge telegraph: head down, pawing the flagstones
        p = rk.sample([(0, idle(0), 'out'), (8, {'hips.z': -.16, 'hips.y': .2, 'Hips.pitch': 7, 'Neck.pitch': 15, 'Head.pitch': 14,
                                                'Jaw.pitch': 0}), (34, {'hips.z': -.2, 'hips.y': .3, 'Hips.pitch': 8, 'Neck.pitch': 17,
                                                                        'Head.pitch': 16})], f)
        u = max(0, (f - 6) / 28 * 2) % 1 if 6 < f < 34 else 0
        p['FR.y'] = .42 * math.sin(math.pi * u) - .12 * math.sin(TAU * u)
        p['FR.z'] = .2 * max(0, math.sin(TAU * u))
        p['Head.side'] = 5 * math.sin(f * .7)
        return p

    @acts.add('Charge', 14, loop=True)
    def charge(f):   # bounding gallop, authored at 9 m/s
        a = TAU * f / 14
        p = {'hips.z': .02 + .1 * math.sin(a), 'Hips.pitch': 6 + 7 * math.cos(a), 'Neck.pitch': 15 - 5 * math.cos(a), 'Head.pitch': 14,
             'Tail1.pitch': 14 + 9 * math.sin(a), 'Tail2.pitch': 10 * math.sin(a - .7), 'Throat.scale': .08 * math.sin(a)}
        for leg, ph in (('FL', 0), ('FR', .1), ('BL', .5), ('BR', .6)):
            stride(p, leg, f / 14 + ph, .26, 9 * 14 / 30, .4, 30)
        return p

    SPRAWL = {'hips.z': -.5, 'hips.y': .16, 'Hips.pitch': 5, 'Hips.side': 3, 'Neck.pitch': 24, 'Head.pitch': 4, 'Head.side': 13,
              'Jaw.pitch': -20, 'ShutL.side': 104, 'ShutR.side': -104, 'Throat.scale': -.22, 'Tail1.pitch': -20}
    for s, sx in SIDES:
        SPRAWL |= {f'F{s}.x': .24 * sx, f'F{s}.y': -.26, f'B{s}.x': .2 * sx, f'B{s}.y': .12}

    @acts.add('Crash', 22)
    def crash(f):   # drops, and the jolt springs the shutters open
        jolt = {'hips.y': .34, 'hips.z': .12, 'Hips.pitch': -12, 'Neck.pitch': -20, 'Head.pitch': -24, 'Jaw.pitch': -30,
                'ShutL.side': 30, 'ShutR.side': -30}
        return rk.sample([(0, {'Hips.pitch': 6, 'Neck.pitch': 14, 'Head.pitch': 14}, 'out'), (4, jolt),
                          (11, P(SPRAWL, hips__z=-.56, ShutL__side=126, ShutR__side=-126)), (15, P(SPRAWL, hips__z=-.45)), (22, SPRAWL)], f)

    @acts.add('Stunned', 60, loop=True)
    def stunned(f):
        a = TAU * f / 60
        return tail(add(P(SPRAWL), {'hips.z': .025 * math.sin(2 * a), 'Head.side': 9 * math.sin(a), 'Head.yaw': 11 * math.cos(a),
                                    'Jaw.pitch': 5 * math.sin(2 * a), 'ShutL.side': 5 * math.sin(2 * a), 'ShutR.side': -5 * math.sin(2 * a),
                                    'Throat.scale': .08 * math.sin(2 * a)}), a, .5)

    @acts.add('Recover', 28)
    def recover(f):
        return rk.sample([(0, stunned(0), 'out'), (9, P(SPRAWL, hips__z=-.3, ShutL__side=20, ShutR__side=-20, Head__side=-14)),
                          (15, {'hips.z': .06, 'Hips.side': 9, 'Head.side': -12}), (20, {'Hips.side': -7, 'Head.side': 10}), (28, idle(0))], f)

    GULP = {'hips.z': -.14, 'hips.y': .22, 'Hips.pitch': -7, 'Neck.pitch': -8, 'Head.pitch': -20, 'Jaw.pitch': -38, 'Throat.scale': .3}

    @acts.add('Inhale', 24, loop=True)
    def inhale(f):   # sucks the room in through a gaping maw
        a = TAU * f / 24
        return tail(add(P(GULP), {'Throat.scale': .12 * math.sin(a), 'Head.side': 3 * math.sin(a), 'hips.y': .025 * math.sin(2 * a),
                                  'Jaw.pitch': 3 * math.sin(2 * a)}), a, .8)

    @acts.add('Spit', 22)
    def spit(f):   # the orb leaves on frame 6
        shove = {'hips.y': -.2, 'hips.z': -.12, 'Hips.pitch': 6, 'Neck.pitch': 13, 'Head.pitch': -14, 'Jaw.pitch': -30, 'Throat.scale': -.28}
        return rk.sample([(0, GULP, 'in'), (6, shove, 'out'), (12, P(shove, hips__y=0, Throat__scale=.05)), (22, GULP)], f)

    @acts.add('Hurt', 14)
    def hurt(f):   # flinch while the shell is open
        return rk.sample([(0, stunned(0), 'out'), (3, P(SPRAWL, hips__z=-.58, Neck__pitch=12, Head__side=-16, Jaw__pitch=-34,
                                                       ShutL__side=122, ShutR__side=-122)), (14, stunned(0))], f)

    @acts.add('Roar', 64)
    def roar(f):   # wakes, draws a breath and bellows from frame 26 to 52
        rest = {'hips.z': -.42, 'Neck.pitch': 26, 'Head.pitch': 10}
        bellow = {'hips.z': .08, 'hips.y': -.06, 'Hips.pitch': -9, 'Neck.pitch': -14, 'Head.pitch': -24, 'Jaw.pitch': -42, 'Throat.scale': -.1}
        p = rk.sample([(0, rest), (10, P(rest, hips__z=-.36)), (20, P(GULP, Throat__scale=.42), 'in'), (26, bellow), (52, P(bellow, Throat__scale=-.28)),
                       (64, idle(0))], f)
        k = smoothstep(24, 28, f) * (1 - smoothstep(48, 54, f))
        return add(p, {'Head.yaw': 8 * k * math.sin((f - 26) * .26), 'Head.side': 2.5 * k * math.sin(f * 2.4), 'Jaw.pitch': 3 * k * math.sin(f * 2.9),
                       'Tail1.yaw': 16 * k * math.sin(f * .5)})

    @acts.add('Death', 96)
    def death(f):   # the wind bursts out of the shell on frame 40, then he settles
        burst = P(REAR, Hips__pitch=-17, hips__z=.2, Head__pitch=-30, Jaw__pitch=-44, ShutL__side=132, ShutR__side=-132)
        flat = P(SPRAWL, hips__z=-.72, Hips__side=0, Neck__pitch=30, Head__pitch=-4, Head__side=6, Jaw__pitch=-8, ShutL__side=118,
                 ShutR__side=-118, Throat__scale=-.34)
        p = rk.sample([(0, stunned(0), 'out'), (12, P(SPRAWL, hips__z=-.2, Head__side=-18)), (24, P(SPRAWL, hips__z=-.05, Head__side=16, Neck__pitch=0)),
                       (38, burst), (54, P(burst, Hips__pitch=-14), 'in'), (66, P(flat, hips__z=-.66)), (72, P(flat, hips__z=-.6)), (80, flat), (96, flat)], f)
        k = smoothstep(26, 38, f) * (1 - smoothstep(52, 58, f))
        return add(p, {'Hips.side': 2.5 * k * math.sin(f * 2.3), 'Head.yaw': 7 * k * math.sin(f * 1.9)})

    finish('Borrun', rig, acts, scaled=('Throat',), ortho=6.2, center_z=1.2)


for creature in ONLY:
    print('Building', creature)
    {'Clinker': build_clinker, 'Whistler': build_whistler, 'Borrun': build_borrun}[creature]()
print('Done')
