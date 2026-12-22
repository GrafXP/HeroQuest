"""
Free-form creature rigs on top of rigkit.py: any number of legs with planted feet, bones named by
the creature. Shared by build_vault_creatures.py and build_belfry_creatures.py.
"""
import math
import sys
from pathlib import Path

import rigkit as rk
from rigkit import g, smoothstep, TAU
from mathutils import Matrix, Quaternion, Vector

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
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
