"""
rigkit - shared building blocks for procedural creature generators (Blender 5.2).

A creature script builds meshes with MeshBuilder primitives, declares bones, writes
poses as flat dicts of semantic parameters, registers actions and calls build().
The pose vocabulary matches the hero generator (build_hero.py), so the same numbers
mean the same thing on every rig:

  hips.x/y/z (m), hips.ground (weight), hips.body (ground on the whole body)
  hips|spine|chest|neck|head .yaw .side .pitch   (+ = turn left, lean left, bend forward)
  shL/shR .up .fwd
  armL/armR .twist .down .fwd .sweep .elbow .fa .htwist .flex .dev
  legL/legR .turn .out .fwd .knee .ankle .lock (keep sole level, default 1) .roll
  armR.aim + .byaw .bpitch .broll   aim the weapon bone (rest: points -Y, edge +Z)
  armR.tip + .tipz                  tilt the wrist until the weapon point is at tipz

Conventions: Z up, the creature faces -Y, its left is +X, rest pose is a T-pose.
"""
import math
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

TAU = 2 * math.pi
FPS = 30
AXES = {'X': Vector((1, 0, 0)), 'Y': Vector((0, 1, 0)), 'Z': Vector((0, 0, 1))}


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = FPS
    return scene


# ----------------------------------------------------------------------------
# Materials
# ----------------------------------------------------------------------------
def srgb_to_lin(c):
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def make_materials(palette, rough=None, metal=None):
    rough, metal = rough or {}, metal or {}
    out = {}
    for name, rgb in palette.items():
        m = bpy.data.materials.new(name)
        lin = srgb_to_lin(rgb)
        m.diffuse_color = (*lin, 1.0)
        try:
            m.use_nodes = True
        except Exception:
            pass
        nt = m.node_tree
        bsdf = nt.nodes.get('Principled BSDF') if nt else None
        if nt and bsdf is None:
            bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
            output = nt.nodes.get('Material Output') or nt.nodes.new('ShaderNodeOutputMaterial')
            nt.links.new(bsdf.outputs[0], output.inputs[0])
        if bsdf:
            bsdf.inputs['Base Color'].default_value = (*lin, 1.0)
            bsdf.inputs['Roughness'].default_value = rough.get(name, 0.85)
            bsdf.inputs['Metallic'].default_value = metal.get(name, 0.0)
        out[name] = m
    return out


# ----------------------------------------------------------------------------
# Mesh primitives (explicit skin weights per vertex)
# ----------------------------------------------------------------------------
def newell(pts):
    n = Vector((0, 0, 0))
    for i, a in enumerate(pts):
        b = pts[(i + 1) % len(pts)]
        n.x += (a.y - b.y) * (a.z + b.z)
        n.y += (a.z - b.z) * (a.x + b.x)
        n.z += (a.x - b.x) * (a.y + b.y)
    return n


def _w(w, co):
    return w(co) if callable(w) else w


def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def chain_weights(z, knots):
    """Blend between bones placed at heights (sorted list of (bone, z))."""
    if z <= knots[0][1]:
        return {knots[0][0]: 1.0}
    for (b0, z0), (b1, z1) in zip(knots, knots[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            return {b0: 1 - t, b1: t}
    return {knots[-1][0]: 1.0}


def bumps(p, scale=1.0):
    """Cheap deterministic lumpiness for moss and bark."""
    return math.sin(17 * p.x + 3.1) * math.sin(19 * p.y + 1.3) * math.sin(13 * p.z + 0.7) * scale


class MeshBuilder:
    def __init__(self, name):
        self.name, self.v, self.w, self.f, self.fm, self.mats = name, [], [], [], [], []

    def vert(self, co, w=None):
        co = Vector(co)
        w = w or {'Root': 1.0}   # static meshes carry a dummy weight
        tot = sum(w.values())
        self.v.append(co)
        self.w.append({k: x / tot for k, x in w.items() if x / tot > 1e-4})
        return len(self.v) - 1

    def face(self, idx, mat, outward=None):
        if outward is not None:
            pts = [self.v[i] for i in idx]
            c = sum(pts, Vector()) / len(pts)
            if newell(pts).dot(c - Vector(outward)) < 0:
                idx = list(reversed(idx))
        if mat not in self.mats:
            self.mats.append(mat)
        self.f.append(list(idx))
        self.fm.append(self.mats.index(mat))

    # ---- primitives -------------------------------------------------------------------
    def tube(self, rings, mat, segs=10, ref=(0, 0, 1), cap0=True, cap1=True, tip=None, shape=None):
        """rings: (center, rx, ry, weights); mat: name or one per segment; shape(p, center, angle, i) -> p."""
        ref = Vector(ref)
        n, idx = len(rings), []
        for i, (c, rx, ry, w) in enumerate(rings):
            c = Vector(c)
            t = (Vector(rings[min(i + 1, n - 1)][0]) - Vector(rings[max(i - 1, 0)][0]))
            t.normalize()
            u = ref - t * ref.dot(t)
            if u.length < 1e-6:
                u = Vector((1, 0, 0)) - t * t.x
            u.normalize()
            v = t.cross(u)
            ring = []
            for a in range(segs):
                ang = TAU * a / segs
                p = c + u * (rx * math.cos(ang)) + v * (ry * math.sin(ang))
                if shape:
                    p = shape(p, c, ang, i)
                ring.append(self.vert(p, _w(w, p)))
            idx.append(ring)

        def sm(i):
            return mat[min(i, len(mat) - 1)] if isinstance(mat, (list, tuple)) else mat

        for i in range(n - 1):
            for a in range(segs):
                b = (a + 1) % segs
                self.face([idx[i][a], idx[i][b], idx[i + 1][b], idx[i + 1][a]], sm(i))
        if cap0:
            self.face(idx[0][::-1], sm(0))
        if tip is not None:
            ti = self.vert(tip[0], tip[1])
            for a in range(segs):
                self.face([idx[-1][a], idx[-1][(a + 1) % segs], ti], sm(n - 2))
        elif cap1:
            self.face(idx[-1], sm(n - 2))

    def ellipsoid(self, c, r, mat, w, segs=12, rings=8, keep=None, rot=None, post=None):
        c, rot = Vector(c), rot or Matrix.Identity(3)
        cache = {}

        def vtx(i, j):
            key = (i, j % segs) if 0 < i < rings else (i, 0)
            if key not in cache:
                lat = -math.pi / 2 + math.pi * i / rings
                lon = TAU * key[1] / segs
                d = Vector((math.cos(lat) * math.cos(lon), math.cos(lat) * math.sin(lon), math.sin(lat)))
                p = c + rot @ Vector((d.x * r[0], d.y * r[1], d.z * r[2]))
                if post:
                    p = post(p, d)
                cache[key] = (self.vert(p, _w(w, p)), d)
            return cache[key]

        for i in range(rings):
            for j in range(segs):
                if i == 0:
                    quad = [vtx(0, 0), vtx(1, j + 1), vtx(1, j)]
                elif i == rings - 1:
                    quad = [vtx(i, j), vtx(i, j + 1), vtx(rings, 0)]
                else:
                    quad = [vtx(i, j), vtx(i, j + 1), vtx(i + 1, j + 1), vtx(i + 1, j)]
                if keep is not None and not keep(sum((q[1] for q in quad), Vector()) / len(quad)):
                    continue
                self.face([q[0] for q in quad], mat)

    def box(self, center, size, mat, w, rot=None):
        hx, hy, hz = (s / 2 for s in size)
        rot = rot or Matrix.Identity(3)
        corners = [Vector(center) + rot @ Vector(p) for p in
                   [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
                    (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]]
        idx = [self.vert(p, _w(w, p)) for p in corners]
        ctr = sum(corners, Vector()) / 8
        for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (3, 0, 4, 7), (1, 2, 6, 5)):
            self.face([idx[i] for i in f], mat, outward=ctr)

    def spike(self, base_center, base_u, base_v, tip, mat, w):
        bc, u, v, tip = Vector(base_center), Vector(base_u), Vector(base_v), Vector(tip)
        pts = [bc - u - v, bc + u - v, bc + u + v, bc - u + v]
        idx = [self.vert(p, _w(w, p)) for p in pts]
        ti = self.vert(tip, _w(w, tip))
        ctr = (bc * 4 + tip) / 5
        self.face(idx, mat, outward=ctr)
        for i in range(4):
            self.face([idx[i], idx[(i + 1) % 4], ti], mat, outward=ctr)

    def finalize(self, materials, armature, collection, sharp_angle=50):
        used = sorted({i for f in self.f for i in f})
        remap = {old: new for new, old in enumerate(used)}
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(self.v[i]) for i in used], [], [[remap[i] for i in f] for f in self.f])
        me.update()
        assert len(me.polygons) == len(self.f), f'{self.name}: polygons dropped'
        for m in self.mats:
            me.materials.append(materials[m])
        me.polygons.foreach_set('material_index', self.fm)
        obj = bpy.data.objects.new(self.name, me)
        collection.objects.link(obj)
        if armature is None:   # static prop: no skin
            me.shade_smooth()
            try:
                me.set_sharp_from_angle(angle=math.radians(sharp_angle))
            except Exception:
                pass
            print(f'  {self.name}: {len(me.vertices)} verts, {len(me.polygons)} faces')
            return obj
        groups = {}
        for old in used:
            for b, x in self.w[old].items():
                grp = groups.get(b) or obj.vertex_groups.new(name=b)
                groups[b] = grp
                grp.add([remap[old]], x, 'REPLACE')
        me.shade_smooth()
        try:
            me.set_sharp_from_angle(angle=math.radians(sharp_angle))
        except Exception:
            pass
        obj.parent = armature
        obj.modifiers.new('Armature', 'ARMATURE').object = armature
        print(f'  {self.name}: {len(me.vertices)} verts, {len(me.polygons)} faces')
        return obj


# ----------------------------------------------------------------------------
# Rig and pose solving
# ----------------------------------------------------------------------------
class Rig:
    def __init__(self, name, bones, collection, chest='Chest', weapon='WeaponR', weapon_length=0.8,
                 foot_points=(), body_points=()):
        """bones: list of (name, head, tail, parent, deform)."""
        self.bones = bones
        self.chest, self.weapon, self.weapon_length = chest, weapon, weapon_length
        data = bpy.data.armatures.new(name + 'Rig')
        self.obj = bpy.data.objects.new(name, data)
        collection.objects.link(self.obj)
        bpy.context.view_layer.objects.active = self.obj
        bpy.ops.object.mode_set(mode='EDIT')
        for bname, head, tail, parent, deform in bones:
            eb = data.edit_bones.new(bname)
            eb.head, eb.tail, eb.roll = head, tail, 0.0
            eb.use_deform = deform
            if parent:
                eb.parent = data.edit_bones[parent]
        bpy.ops.object.mode_set(mode='OBJECT')
        data.display_type = 'STICK'
        self.obj.show_in_front = True
        self.rest = {b.name: (b.matrix_local.to_quaternion(), (b.tail_local - b.head_local).normalized())
                     for b in data.bones}
        self.head = {b.name: b.head_local.copy() for b in data.bones}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in data.bones}
        self.order = [b[0] for b in bones]
        self.foot_points = [(b, Vector(p), r) for b, p, r in foot_points]
        self.body_points = [(b, Vector(p), r) for b, p, r in body_points]

    def ops_to_q(self, bname, ops):
        d = self.rest[bname][1]
        q = Quaternion()
        for axis, deg in ops:
            if abs(deg) > 1e-9:
                q = Quaternion(d if axis == 'T' else AXES[axis], math.radians(deg)) @ q
        return q

    def local_q(self, bname, q):
        R = self.rest[bname][0]
        return R.inverted() @ q @ R

    def fk(self, qarm, hips_off):
        D, H = {}, {}
        for n in self.order:
            par = self.parent[n]
            q = qarm.get(n, Quaternion())
            if par is None:
                D[n], H[n] = q, self.head[n].copy()
            else:
                D[n] = D[par] @ q
                H[n] = H[par] + D[par] @ (self.head[n] - self.head[par])
            if n == 'Hips':
                H[n] = H[n] + hips_off
        return D, H

    def lowest(self, D, H, points):
        return min((H[b] + D[b] @ (pt - self.head[b])).z - r for b, pt, r in points)

    def to_bones(self, p):
        has = self.rest.__contains__
        out = {}
        hp = g(p, 'hips.pitch')
        out['Hips'] = [('Z', g(p, 'hips.yaw')), ('Y', g(p, 'hips.side')), ('X', hp)]
        for key, b in (('spine', 'Spine'), ('chest', 'Chest'), ('uchest', 'UpperChest'), ('neck', 'Neck'), ('head', 'Head')):
            if has(b):
                out[b] = [('Z', g(p, key + '.yaw')), ('Y', g(p, key + '.side')), ('X', g(p, key + '.pitch'))]
        for S, side, m in (('L', 'Left', 1), ('R', 'Right', -1)):
            a, l = f'arm{S}.', f'leg{S}.'
            if has(side + 'Shoulder'):
                out[side + 'Shoulder'] = [('Z', -m * g(p, f'sh{S}.fwd')), ('Y', -m * g(p, f'sh{S}.up'))]
            out[side + 'UpperArm'] = [('T', m * g(p, a + 'twist')), ('Y', m * g(p, a + 'down')),
                                      ('X', -g(p, a + 'fwd')), ('Z', m * g(p, a + 'sweep'))]
            out[side + 'LowerArm'] = [('T', m * g(p, a + 'fa')), ('Z', -m * g(p, a + 'elbow'))]
            out[side + 'Hand'] = [('T', m * g(p, a + 'htwist')), ('Y', m * g(p, a + 'flex')), ('Z', -m * g(p, a + 'dev'))]
            fwd, knee, out_deg, lock = g(p, l + 'fwd'), g(p, l + 'knee'), g(p, l + 'out'), g(p, l + 'lock')
            ankle = lock * (fwd - knee - wrap180(hp)) + g(p, l + 'ankle')
            out[side + 'UpperLeg'] = [('Z', m * g(p, l + 'turn')), ('Y', -m * out_deg), ('X', -fwd)]
            out[side + 'LowerLeg'] = [('X', knee)]
            out[side + 'Foot'] = [('Y', m * lock * out_deg - m * g(p, l + 'roll')), ('X', ankle)]
        q = {b: self.ops_to_q(b, ops) for b, ops in out.items() if has(b)}
        loc = Vector((g(p, 'hips.x'), g(p, 'hips.y'), g(p, 'hips.z')))
        D, H = self.fk(q, loc)
        if g(p, 'armR.aim') > 1e-4 and has(self.weapon):
            b, e = blade_axes(g(p, 'armR.byaw'), g(p, 'armR.bpitch'), g(p, 'armR.broll'))
            frame = D[self.chest].to_matrix()
            target = (frame_rot(frame @ b, frame @ e) @ _WEAPON_REST).to_quaternion()
            q_aim = D['RightLowerArm'].inverted() @ target
            if q['RightHand'].dot(q_aim) < 0:
                q_aim.negate()
            q['RightHand'] = q['RightHand'].slerp(q_aim, min(1.0, g(p, 'armR.aim')))
        if g(p, 'hips.ground') > 1e-4:
            D, H = self.fk(q, loc)
            low = self.lowest(D, H, self.foot_points)
            body = max(0.0, min(1.0, g(p, 'hips.body')))
            if body > 1e-4 and self.body_points:
                low += body * (min(low, self.lowest(D, H, self.body_points)) - low)
            loc.z -= g(p, 'hips.ground') * low
        if g(p, 'armR.tip') > 1e-4:
            self.reach_ground(q, loc, g(p, 'armR.tip'), g(p, 'armR.tipz'))
        return q, loc

    def reach_ground(self, q, loc, weight, height):
        grip_rest = self.head[self.weapon]
        for _ in range(3):
            D, H = self.fk(q, loc)
            hand = D['RightHand']
            grip = H['RightHand'] + hand @ (grip_rest - self.head['RightHand'])
            blade = hand @ Vector((0, -1, 0))
            heading = Vector((blade.x, blade.y, 0))
            if heading.length < 1e-4:
                heading = D[self.chest] @ Vector((0, -1, 0))
                heading.z = 0
            heading.normalize()
            drop = max(-1.0, min(1.0, (height - grip.z) / self.weapon_length))
            want = (heading * math.sqrt(1 - drop * drop) + Vector((0, 0, drop))).normalized()
            want = blade.lerp(want, min(1.0, weight)).normalized()
            q['RightHand'] = D['RightLowerArm'].inverted() @ blade.rotation_difference(want) @ hand


def wrap180(a):
    return (a + 180.0) % 360.0 - 180.0


def blade_axes(yaw, pitch, roll):
    y, p = math.radians(yaw), math.radians(pitch)
    b = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    up = Vector((-math.sin(y) * math.sin(p), math.cos(y) * math.sin(p), math.cos(p)))
    return b, Quaternion(b, math.radians(roll)) @ up


def frame_rot(b, e):
    c = b.cross(e)
    return Matrix(((b.x, e.x, c.x), (b.y, e.y, c.y), (b.z, e.z, c.z)))


_WEAPON_REST = frame_rot(*blade_axes(0, 0, 0)).transposed()

# ----------------------------------------------------------------------------
# Pose dictionaries and interpolation
# ----------------------------------------------------------------------------
DEFAULTS = {'legL.lock': 1.0, 'legR.lock': 1.0}


def g(p, k):
    return p.get(k, DEFAULTS.get(k, 0.0))


def P(base=None, *overrides, **kw):
    """Copy base and apply override dicts in order. kw keys use '__' for '.'."""
    p = dict(base) if base else {}
    for d in overrides:
        p.update(d)
    for k, v in kw.items():
        p[k.replace('__', '.')] = v
    return p


def add(p, d):
    for k, v in d.items():
        p[k] = g(p, k) + v
    return p


def weapon(yaw, pitch, roll=0.0, aim=1.0):
    return {'armR.aim': aim, 'armR.byaw': yaw, 'armR.bpitch': pitch, 'armR.broll': roll}


_NEG = ('hips.x', 'hips.yaw', 'hips.side')


def mirror(p, arms=False):
    """Swap left/right of a pose (legs, hips, spine); arms stay unless arms=True."""
    out = {}
    for k, v in p.items():
        if k.startswith(('armL', 'armR', 'shL', 'shR')) and not arms:
            out[k] = v
            continue
        nk = k.replace('L.', '#').replace('R.', 'L.').replace('#', 'R.')
        neg = k in _NEG or (k.endswith(('.yaw', '.side')) and not k.startswith(('arm', 'leg', 'sh')))
        out[nk] = -v if neg else v
    return out


def cycle(half, length):
    """Keys for a symmetric gait: the second half mirrors the first."""
    return list(half) + [(f + length / 2, mirror(p), *rest) for f, p, *rest in half]


EASE = {'linear': lambda t: t, 'smooth': lambda t: t * t * (3 - 2 * t), 'in': lambda t: t * t,
        'out': lambda t: 1 - (1 - t) ** 2, 'in3': lambda t: t ** 3, 'out3': lambda t: 1 - (1 - t) ** 3,
        'hold': lambda t: 0.0}


def sample(keys, f, loop=False, length=None):
    """Interpolate [(frame, pose[, ease])]; ease names the segment starting at that key,
    'spline' (default) is a C1 Hermite spline through the keys."""
    keys = [(k[0], k[1], k[2] if len(k) > 2 else 'spline') for k in keys]
    if loop:
        f = f % length
        ext = [(fr - length, p, e) for fr, p, e in keys[-2:]] + keys + [(fr + length, p, e) for fr, p, e in keys[:2]]
    else:
        f = max(keys[0][0], min(keys[-1][0], f))
        ext = [keys[0]] + keys + [keys[-1]]
    i = max(j for j in range(1, len(ext) - 2) if ext[j][0] <= f)
    (fa, pa, ea), (fb, pb, _) = ext[i], ext[i + 1]
    span = max(1e-6, fb - fa)
    t = (f - fa) / span
    names = set(pa) | set(pb) | set(ext[i - 1][1]) | set(ext[i + 2][1])
    if ea != 'spline':
        e = EASE[ea](t)
        return {k: g(pa, k) + (g(pb, k) - g(pa, k)) * e for k in names}
    (f0, p0, _), (f3, p3, _) = ext[i - 1], ext[i + 2]
    edge0, edge1 = not loop and i == 1, not loop and i + 1 == len(ext) - 2
    h00, h10, h01, h11 = 2*t**3 - 3*t**2 + 1, t**3 - 2*t**2 + t, -2*t**3 + 3*t**2, t**3 - t**2
    out = {}
    for k in names:
        a, b = g(pa, k), g(pb, k)
        m0 = 0.0 if edge0 else (b - g(p0, k)) / max(1e-6, fb - f0)
        m1 = 0.0 if edge1 else (g(p3, k) - a) / max(1e-6, f3 - fa)
        out[k] = h00 * a + h10 * span * m0 + h01 * b + h11 * span * m1
    return out


class Actions(list):
    """Registry of (name, frames, loop, fn) filled with the @actions.add decorator."""

    def add(self, name, frames, loop=False):
        def deco(fn):
            self.append((name, frames, loop, fn))
            return fn
        return deco


# ----------------------------------------------------------------------------
# Bake, export, previews
# ----------------------------------------------------------------------------
def bake(rig, actions, skip=()):
    obj = rig.obj
    obj.animation_data_create()
    for pb in obj.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    animated = [n for n in rig.order if n not in skip and n != 'Root' and n != rig.weapon]
    baked = {}
    for name, frames, loop, fn in actions:
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        obj.animation_data.action = act
        prev = {}
        for f in range(frames + 1):
            bones, loc = rig.to_bones(fn(f))
            if f == 0:
                start, origin = bones, loc
            elif f == frames and loop:
                assert (loc - origin).length < 1e-5, f'{name}: pelvis jumps at the loop seam'
                for b in animated:
                    assert abs(start[b].dot(bones[b])) > .99999, f'{name}: {b} loop seam'
            for b in animated:
                pb = obj.pose.bones[b]
                q = rig.local_q(b, bones.get(b, Quaternion()))
                if b in prev and prev[b].dot(q) < 0:
                    q.negate()
                prev[b] = q.copy()
                pb.rotation_quaternion = q
                pb.keyframe_insert('rotation_quaternion', frame=f, group=b)
            hips = obj.pose.bones['Hips']
            hips.location = rig.rest['Hips'][0].inverted() @ loc
            hips.keyframe_insert('location', frame=f, group='Hips')
        act.use_frame_range = True
        act.frame_range = (0, frames)
        baked[name] = act
        print(f'  {name}: {frames} frames{" (loop)" if loop else ""}')
    obj.animation_data.action = None
    for pb in obj.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    return baked


def export_glb(path, rig, default_action=None):
    path.parent.mkdir(parents=True, exist_ok=True)
    rig.obj.animation_data.action = None
    valid = {p.identifier for p in bpy.ops.export_scene.gltf.get_rna_type().properties}
    opts = dict(filepath=str(path), export_format='GLB', export_yup=True, export_apply=False,
                export_animations=True, export_animation_mode='ACTIONS', export_force_sampling=True,
                export_frame_step=1, export_skins=True, export_def_bones=False, export_reset_pose_bones=True,
                export_anim_slide_to_zero=True, export_materials='EXPORT', export_optimize_animation_size=False,
                export_morph=False, export_cameras=False, export_lights=False, use_selection=False,
                export_extras=False)
    bpy.ops.export_scene.gltf(**{k: v for k, v in opts.items() if k in valid})
    if default_action:
        rig.obj.animation_data.action = default_action


def render_previews(rig, actions, baked, outdir, only=None, size=(360, 320), ortho=2.2, center_z=0.75):
    outdir.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    collection = scene.collection
    scene.render.engine = 'BLENDER_WORKBENCH'
    shading = scene.display.shading
    shading.light, shading.color_type = 'STUDIO', 'MATERIAL'
    shading.show_shadows, shading.show_object_outline = True, True
    world = bpy.data.worlds.new('Preview')
    world.color = (0.55, 0.62, 0.7)
    scene.world = world
    w, h = size
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = w, h, 100
    scene.render.image_settings.file_format = 'PNG'
    try:
        scene.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    me = bpy.data.meshes.new('PreviewFloor')
    me.from_pydata([(-4, -4, 0), (4, -4, 0), (4, 4, 0), (-4, 4, 0)], [], [(0, 1, 2, 3)])
    floor = bpy.data.objects.new('PreviewFloor', me)
    fm = bpy.data.materials.new('PreviewFloor')
    fm.diffuse_color = (0.35, 0.38, 0.33, 1)
    me.materials.append(fm)
    collection.objects.link(floor)
    rig.obj.hide_render = True

    def cam(name, loc):
        cd = bpy.data.cameras.new(name)
        cd.type, cd.ortho_scale = 'ORTHO', ortho
        co = bpy.data.objects.new(name, cd)
        collection.objects.link(co)
        co.location = loc
        co.rotation_euler = (Vector((0, 0, center_z)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        return co

    k = max(1, ortho / 5)   # stay outside large creatures
    cams = [cam('Cam34', (2.6 * k, -3.8 * k, center_z + .55 * k)), cam('CamSide', (-4.5 * k, 0, center_z + .2))]
    tmp = tempfile.TemporaryDirectory()

    def shot(camera, frame):
        scene.camera = camera
        scene.frame_set(frame)
        fp = Path(tmp.name) / 'shot.png'
        scene.render.filepath = str(fp)
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(str(fp))
        arr = np.empty(w * h * 4, dtype=np.float32)
        img.pixels.foreach_get(arr)
        bpy.data.images.remove(img)
        return arr.reshape(h, w, 4)

    def save(rows, path):
        # Blender images start at the bottom-left, so list rows bottom-up.
        sheet = np.concatenate([np.concatenate(r, axis=1) for r in rows], axis=0)
        im = bpy.data.images.new('sheet', sheet.shape[1], sheet.shape[0], alpha=True)
        im.pixels.foreach_set(sheet.ravel())
        im.filepath_raw, im.file_format = str(path), 'PNG'
        im.save()
        bpy.data.images.remove(im)

    for name, frames, loop, fn in actions:
        if only and name not in only:
            continue
        act = baked[name]
        rig.obj.animation_data.action = act
        if rig.obj.animation_data.action_slot is None and len(act.slots):
            rig.obj.animation_data.action_slot = act.slots[0]
        n = min(8, frames + 1)
        picks = sorted({round(i * frames / (n if loop else n - 1)) for i in range(n)})
        save([[shot(c, f) for f in picks] for c in cams], outdir / f'{name}.png')
        print(f'  preview {name}: frames {picks}')
    tmp.cleanup()
