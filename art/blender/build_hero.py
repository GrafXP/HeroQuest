"""
HeroQuest - procedural hero generator for Blender 5.2.

Builds a stylized low-poly hero, a humanoid armature (bone names follow Godot's
SkeletonProfileHumanoid so retargeting works out of the box) and every gameplay
animation, then exports a GLB for Godot.

Outputs
  assets/characters/hero/hero.glb   (mesh + skin + all actions, Y-up)
  art/blender/hero.blend            (editable source scene)
  art/previews/*.png                (contact sheets, only with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_hero.py
  blender --background --factory-startup --python art/blender/build_hero.py -- --previews
  blender --background --factory-startup --python art/blender/build_hero.py -- --previews --only Attack1,Roll
  ... -- --write-blend      also overwrite art/blender/hero.blend (kept by default to protect hand edits)

Conventions (Blender space): Z up, character faces -Y, character's LEFT is +X.
Rest pose is a T-pose. Animations are in place (no root motion); the game
moves the capsule.

Pose authoring
  Every pose is a flat dict of semantic parameters ("armR.fwd": 40, ...).
  Missing parameters are 0 (except legX.lock = 1). Rotations are degrees and
  applied about armature-aligned axes at each bone, so the numbers read the same
  on every bone regardless of bone roll. See to_bones() for the meaning of each
  parameter. Right-side values are mirrored automatically, so e.g. armL.down and
  armR.down = 75 both hang the arms at the sides.
"""
import bpy
import math
import sys
import tempfile
from pathlib import Path

import numpy as np
from mathutils import Matrix, Quaternion, Vector

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
DO_PREVIEWS = '--previews' in ARGS
ONLY = set(ARGS[ARGS.index('--only') + 1].split(',')) if '--only' in ARGS else None

ROOT = Path(__file__).resolve().parents[2]
OUT_GLB = ROOT / 'assets' / 'characters' / 'hero' / 'hero.glb'
OUT_BLEND = ROOT / 'art' / 'blender' / 'hero.blend'
PREVIEW_DIR = ROOT / 'art' / 'previews'
FPS = 30

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = FPS
col = scene.collection

# ----------------------------------------------------------------------------
# Skeleton
# ----------------------------------------------------------------------------
SKELETON = []  # (name, head, tail, parent, deform)


def bone(name, head, tail, parent, deform=True):
    SKELETON.append((name, head, tail, parent, deform))


bone('Root', (0, 0, 0), (0, 0, 0.2), None, False)
bone('Hips', (0, 0, 0.93), (0, 0, 1.03), 'Root')
bone('Spine', (0, 0, 1.03), (0, 0, 1.14), 'Hips')
bone('Chest', (0, 0, 1.14), (0, 0, 1.26), 'Spine')
bone('UpperChest', (0, 0, 1.26), (0, 0, 1.37), 'Chest')
bone('Neck', (0, 0, 1.37), (0, -0.005, 1.45), 'UpperChest')
bone('Head', (0, -0.005, 1.45), (0, -0.005, 1.72), 'Neck')
for _side, _sx in (('Left', 1), ('Right', -1)):
    def _m(p, sx=_sx):
        return (p[0] * sx, p[1], p[2])
    bone(f'{_side}Shoulder', _m((0.025, 0, 1.335)), _m((0.145, 0.005, 1.345)), 'UpperChest')
    bone(f'{_side}UpperArm', _m((0.155, 0.005, 1.345)), _m((0.415, 0.005, 1.345)), f'{_side}Shoulder')
    bone(f'{_side}LowerArm', _m((0.415, 0.005, 1.345)), _m((0.645, 0.005, 1.345)), f'{_side}UpperArm')
    bone(f'{_side}Hand', _m((0.645, 0.005, 1.345)), _m((0.745, 0.005, 1.345)), f'{_side}LowerArm')
    bone(f'{_side}UpperLeg', _m((0.092, 0, 0.905)), _m((0.092, -0.01, 0.49)), 'Hips')
    bone(f'{_side}LowerLeg', _m((0.092, -0.01, 0.49)), _m((0.092, 0.01, 0.085)), f'{_side}UpperLeg')
    bone(f'{_side}Foot', _m((0.092, 0.01, 0.085)), _m((0.092, -0.11, 0.025)), f'{_side}LowerLeg')
    bone(f'{_side}Toes', _m((0.092, -0.11, 0.025)), _m((0.092, -0.18, 0.025)), f'{_side}Foot')
# Prop bones: weapons are skinned rigidly to these, so Godot can also hang a
# BoneAttachment3D on them to swap weapons later.
bone('WeaponR', (-0.695, 0.005, 1.345), (-0.695, -0.195, 1.345), 'RightHand')
bone('ShieldL', (0.53, 0.005, 1.40), (0.53, 0.005, 1.55), 'LeftLowerArm')
# Scarf chain, driven by a SpringBoneSimulator3D in Godot (not keyed here).
bone('Scarf1', (0, 0.095, 1.395), (0.01, 0.135, 1.29), 'UpperChest')
bone('Scarf2', (0.01, 0.135, 1.29), (0.02, 0.155, 1.18), 'Scarf1')
bone('Scarf3', (0.02, 0.155, 1.18), (0.03, 0.165, 1.07), 'Scarf2')

arm_data = bpy.data.armatures.new('HeroRig')
arm_obj = bpy.data.objects.new('Hero', arm_data)
col.objects.link(arm_obj)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.mode_set(mode='EDIT')
for name, head, tail, parent, deform in SKELETON:
    eb = arm_data.edit_bones.new(name)
    eb.head, eb.tail, eb.roll = head, tail, 0.0
    eb.use_deform = deform
    if parent:
        eb.parent = arm_data.edit_bones[parent]
        eb.use_connect = False
bpy.ops.object.mode_set(mode='OBJECT')
arm_data.display_type = 'STICK'
arm_obj.show_in_front = True

# ----------------------------------------------------------------------------
# Materials
# ----------------------------------------------------------------------------
PALETTE = {  # sRGB picks
    'Skin': (0.96, 0.76, 0.62), 'Tunic': (0.15, 0.43, 0.55), 'TunicTrim': (0.90, 0.78, 0.46),
    'Pants': (0.78, 0.68, 0.50), 'Leather': (0.45, 0.28, 0.16), 'Boots': (0.30, 0.19, 0.12),
    'Hair': (0.36, 0.22, 0.13), 'Scarf': (0.78, 0.22, 0.17), 'Eye': (0.07, 0.07, 0.10),
    'EyeWhite': (0.98, 0.98, 0.98), 'Steel': (0.82, 0.85, 0.90), 'Gold': (0.88, 0.67, 0.26),
    'Wood': (0.55, 0.35, 0.19), 'Emblem': (0.78, 0.22, 0.17),
}
ROUGH = {'Steel': 0.25, 'Gold': 0.35, 'Eye': 0.2, 'EyeWhite': 0.2}
METAL = {'Steel': 1.0, 'Gold': 1.0}


def srgb_to_lin(c):
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


MATERIALS = {}
for _name, _rgb in PALETTE.items():
    m = bpy.data.materials.new(_name)
    lin = srgb_to_lin(_rgb)
    m.diffuse_color = (*lin, 1.0)
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    bsdf = nt.nodes.get('Principled BSDF') if nt else None
    if nt and bsdf is None:
        bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
        out = nt.nodes.get('Material Output') or nt.nodes.new('ShaderNodeOutputMaterial')
        nt.links.new(bsdf.outputs[0], out.inputs[0])
    if bsdf:
        bsdf.inputs['Base Color'].default_value = (*lin, 1.0)
        bsdf.inputs['Roughness'].default_value = ROUGH.get(_name, 0.8)
        bsdf.inputs['Metallic'].default_value = METAL.get(_name, 0.0)
    MATERIALS[_name] = m

# ----------------------------------------------------------------------------
# Mesh building helpers
# ----------------------------------------------------------------------------


def newell(pts):
    n = Vector((0, 0, 0))
    for i, a in enumerate(pts):
        b = pts[(i + 1) % len(pts)]
        n.x += (a.y - b.y) * (a.z + b.z)
        n.y += (a.z - b.z) * (a.x + b.x)
        n.z += (a.x - b.x) * (a.y + b.y)
    return n


def W(w, co):
    return w(co) if callable(w) else w


class MeshBuilder:
    def __init__(self, name):
        self.name, self.v, self.w, self.f, self.fm, self.mats = name, [], [], [], [], []

    def vert(self, co, w):
        co = Vector(co)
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


def ring_frame(t, ref):
    t = t.normalized()
    u = ref - t * ref.dot(t)
    if u.length < 1e-6:
        u = Vector((1, 0, 0)) - t * t.x
    u.normalize()
    return u, t.cross(u)


def tube(mb, rings, mat, segs=10, ref=(0, 0, 1), cap0=True, cap1=True, tip=None, flip=False):
    """rings: list of (center, rx, ry, weights). mat: name or list per segment."""
    ref = Vector(ref)
    n = len(rings)
    idx = []
    for i, (c, rx, ry, w) in enumerate(rings):
        c = Vector(c)
        if i == 0:
            t = Vector(rings[1][0]) - c
        elif i == n - 1:
            t = c - Vector(rings[i - 1][0])
        else:
            t = Vector(rings[i + 1][0]) - Vector(rings[i - 1][0])
        u, v = ring_frame(t, ref)
        ring = []
        for a in range(segs):
            ang = 2 * math.pi * a / segs
            p = c + u * (rx * math.cos(ang)) + v * (ry * math.sin(ang))
            ring.append(mb.vert(p, W(w, p)))
        idx.append(ring)

    def sm(i):
        return mat[min(i, len(mat) - 1)] if isinstance(mat, (list, tuple)) else mat

    for i in range(n - 1):
        r0, r1 = idx[i], idx[i + 1]
        for a in range(segs):
            b = (a + 1) % segs
            q = [r0[a], r0[b], r1[b], r1[a]]
            mb.face(q[::-1] if flip else q, sm(i))
    if cap0:
        f = idx[0][::-1]
        mb.face(f[::-1] if flip else f, sm(0))
    if tip is not None:
        ti = mb.vert(tip[0], tip[1])
        last = idx[-1]
        for a in range(segs):
            mb.face([last[a], last[(a + 1) % segs], ti], sm(n - 2))
    elif cap1:
        f = idx[-1]
        mb.face(f[::-1] if flip else f, sm(n - 2))
    return idx


def loop_tube(mb, path, rx, ry, mat, w, segs=8, ref=(0, 0, 1)):
    """Closed tube along a closed path (list of points)."""
    ref = Vector(ref)
    n = len(path)
    idx = []
    for i in range(n):
        c = Vector(path[i])
        t = Vector(path[(i + 1) % n]) - Vector(path[i - 1])
        u, v = ring_frame(t, ref)
        ring = []
        for a in range(segs):
            ang = 2 * math.pi * a / segs
            p = c + u * (rx * math.cos(ang)) + v * (ry * math.sin(ang))
            ring.append(mb.vert(p, W(w, p)))
        idx.append(ring)
    for i in range(n):
        r0, r1 = idx[i], idx[(i + 1) % n]
        for a in range(segs):
            b = (a + 1) % segs
            mb.face([r0[a], r0[b], r1[b], r1[a]], mat)


def ellipsoid(mb, c, r, mat, w, segs=12, rings=8, keep=None, rot=None, post=None):
    """UV ellipsoid. keep(local_unit_dir)->bool filters faces, post(p)->p edits points."""
    c = Vector(c)
    rot = rot or Matrix.Identity(3)

    def unit(lat, lon):
        return Vector((math.cos(lat) * math.cos(lon), math.cos(lat) * math.sin(lon), math.sin(lat)))

    def place(d):
        p = c + rot @ Vector((d.x * r[0], d.y * r[1], d.z * r[2]))
        return post(p) if post else p

    cache = {}

    def V(i, j):
        key = (i, j % segs) if 0 < i < rings else (i, 0)
        if key not in cache:
            lat = -math.pi / 2 + math.pi * i / rings
            d = unit(lat, 2 * math.pi * key[1] / segs)
            p = place(d)
            cache[key] = (mb.vert(p, W(w, p)), d)
        return cache[key]

    for i in range(rings):
        for j in range(segs):
            if i == 0:
                quad = [V(0, 0), V(1, j + 1), V(1, j)]
            elif i == rings - 1:
                quad = [V(i, j), V(i, j + 1), V(rings, 0)]
            else:
                quad = [V(i, j), V(i, j + 1), V(i + 1, j + 1), V(i + 1, j)]
            if keep is not None:
                dc = sum((q[1] for q in quad), Vector()) / len(quad)
                if not keep(dc):
                    continue
            mb.face([q[0] for q in quad], mat)


def cuboid(mb, corners, mat, w):
    """corners: bottom 0..3 then top 4..7 (each ring -x-y, +x-y, +x+y, -x+y)."""
    idx = [mb.vert(p, W(w, Vector(p))) for p in corners]
    ctr = sum((Vector(p) for p in corners), Vector()) / 8
    for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (3, 0, 4, 7), (1, 2, 6, 5)):
        mb.face([idx[i] for i in f], mat, outward=ctr)


def box(mb, center, size, mat, w, rot=None):
    hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
    local = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
             (-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]
    rot = rot or Matrix.Identity(3)
    cuboid(mb, [Vector(center) + rot @ Vector(p) for p in local], mat, w)


def pyramid(mb, base_center, base_u, base_v, tip, mat, w):
    """Four-sided spike: base is the quad center +-u +-v."""
    bc, u, v, tip = Vector(base_center), Vector(base_u), Vector(base_v), Vector(tip)
    pts = [bc - u - v, bc + u - v, bc + u + v, bc - u + v]
    idx = [mb.vert(p, W(w, p)) for p in pts]
    ti = mb.vert(tip, W(w, tip))
    ctr = (bc * 4 + tip) / 5
    mb.face(idx, mat, outward=ctr)
    for i in range(4):
        mb.face([idx[i], idx[(i + 1) % 4], ti], mat, outward=ctr)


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


SPINE_KNOTS = [('Hips', 0.96), ('Spine', 1.085), ('Chest', 1.20), ('UpperChest', 1.315), ('Neck', 1.42), ('Head', 1.50)]

# ----------------------------------------------------------------------------
# Body mesh
# ----------------------------------------------------------------------------
body = MeshBuilder('HeroBody')


def spine_w(p):
    return chain_weights(p.z, SPINE_KNOTS)


# Torso (covered by the tunic)
torso = [(0.835, 0.135, 0.105, 0.005), (0.89, 0.155, 0.115, 0.0), (0.95, 0.16, 0.115, 0.0),
         (1.02, 0.145, 0.105, 0.0), (1.10, 0.15, 0.105, -0.003), (1.18, 0.165, 0.112, -0.008),
         (1.26, 0.175, 0.115, -0.006), (1.32, 0.17, 0.108, 0.0), (1.365, 0.13, 0.09, 0.005),
         (1.395, 0.07, 0.06, 0.005)]
tube(body, [((0, y, z), rx, ry, spine_w) for z, rx, ry, y in torso], 'Tunic', segs=16, ref=(1, 0, 0))

# Tunic skirt, partially following the thighs to limit clipping
SKIRT = [(1.00, 0.152, 0.112), (0.94, 0.168, 0.122), (0.86, 0.186, 0.142), (0.80, 0.198, 0.156), (0.765, 0.205, 0.163)]


def skirt_w(p):
    k = max(0.0, min(1.0, (1.0 - p.z) / 0.235)) * 0.55
    rx = 0.205
    s = max(-1.0, min(1.0, p.x / rx))
    wl, wr = k * ((1 + s) / 2) ** 2, k * ((1 - s) / 2) ** 2
    return {'Hips': max(1e-3, 1 - wl - wr), 'LeftUpperLeg': wl, 'RightUpperLeg': wr}


tube(body, [((0, 0.004, z), rx, ry, skirt_w) for z, rx, ry in SKIRT],
     ['Tunic', 'Tunic', 'Tunic', 'TunicTrim'], segs=16, ref=(1, 0, 0), cap0=False, cap1=False)
tube(body, [((0, 0.004, 0.765), 0.192, 0.15, skirt_w), ((0, 0.004, 0.80), 0.182, 0.142, skirt_w)],
     'TunicTrim', segs=16, ref=(1, 0, 0), cap0=False, cap1=False, flip=True)


# Belt (solid band), buckle, pouch
def band(mb, cz, h, rx, ry, thick, mat, w, segs=16, y=0.0):
    outer, inner = [], []
    for z in (cz - h / 2, cz + h / 2):
        o, i_ = [], []
        for a in range(segs):
            ang = 2 * math.pi * a / segs
            po = Vector((rx * math.cos(ang), y + ry * math.sin(ang), z))
            pi_ = Vector(((rx - thick) * math.cos(ang), y + (ry - thick) * math.sin(ang), z))
            o.append(mb.vert(po, W(w, po)))
            i_.append(mb.vert(pi_, W(w, pi_)))
        outer.append(o)
        inner.append(i_)
    for a in range(segs):
        b = (a + 1) % segs
        mb.face([outer[0][a], outer[0][b], outer[1][b], outer[1][a]], mat)
        mb.face([inner[0][a], inner[1][a], inner[1][b], inner[0][b]], mat)
        mb.face([outer[1][a], outer[1][b], inner[1][b], inner[1][a]], mat)
        mb.face([outer[0][a], inner[0][a], inner[0][b], outer[0][b]], mat)


band(body, 0.975, 0.045, 0.172, 0.128, 0.02, 'Leather', {'Hips': 1.0}, y=0.004)
box(body, (0, -0.128, 0.975), (0.062, 0.02, 0.052), 'Gold', {'Hips': 1.0})
box(body, (-0.158, -0.035, 0.935), (0.05, 0.075, 0.07), 'Leather', {'Hips': 1.0},
    rot=Matrix.Rotation(math.radians(-25), 3, 'Z'))
# Diagonal chest strap (left shoulder to right hip), follows the spine weights
strap_pts = []
for i in range(24):
    a = 2 * math.pi * i / 24
    # ellipse around the torso tilted from the left shoulder down to the right hip
    x = 0.168 * math.cos(a)
    y = 0.118 * math.sin(a)
    z = 1.17 + 0.17 * math.cos(a)
    strap_pts.append((x * (1.0 + 0.05 * math.cos(a)), y + (-0.004 if y < 0 else 0.004), z))
loop_tube(body, strap_pts, 0.022, 0.007, 'Leather', spine_w, segs=4, ref=(0, 0, 1))

# Neck, scarf
tube(body, [((0, 0.0, 1.36), 0.05, 0.048, {'UpperChest': 0.5, 'Neck': 0.5}),
            ((0, -0.002, 1.43), 0.048, 0.046, {'Neck': 1.0}),
            ((0, -0.004, 1.50), 0.046, 0.044, {'Neck': 0.3, 'Head': 0.7})], 'Skin', segs=10, ref=(1, 0, 0))
scarf_ring = [(0.088 * math.cos(2 * math.pi * i / 16), 0.004 + 0.08 * math.sin(2 * math.pi * i / 16),
               1.405 - 0.012 * math.sin(2 * math.pi * i / 16)) for i in range(16)]
loop_tube(body, scarf_ring, 0.034, 0.03, 'Scarf', {'UpperChest': 0.55, 'Neck': 0.45}, segs=8)
tube(body, [((0.01, 0.10, 1.40), 0.05, 0.012, {'UpperChest': 0.5, 'Scarf1': 0.5}),
            ((0.012, 0.135, 1.29), 0.055, 0.012, {'Scarf1': 0.5, 'Scarf2': 0.5}),
            ((0.022, 0.155, 1.18), 0.055, 0.012, {'Scarf2': 0.5, 'Scarf3': 0.5}),
            ((0.032, 0.165, 1.07), 0.048, 0.012, {'Scarf3': 1.0})], 'Scarf', segs=6, ref=(1, 0, 0))
tube(body, [((-0.035, 0.098, 1.40), 0.045, 0.011, {'UpperChest': 0.5, 'Scarf1': 0.5}),
            ((-0.05, 0.13, 1.30), 0.05, 0.011, {'Scarf1': 0.6, 'Scarf2': 0.4}),
            ((-0.06, 0.145, 1.20), 0.042, 0.011, {'Scarf2': 1.0})], 'Scarf', segs=6, ref=(1, 0, 0))

# Head
HEAD_C = Vector((0, -0.012, 1.585))


def head_w(p):
    if p.z < 1.47:
        t = smoothstep(1.44, 1.47, p.z)
        return {'Neck': 1 - t, 'Head': t}
    return {'Head': 1.0}


def chin(p):
    # narrow the jaw a little and push the chin forward for a friendlier face
    rel = p - HEAD_C
    if rel.z < 0:
        k = min(1.0, -rel.z / 0.135)
        p = Vector((p.x * (1 - 0.22 * k), p.y - 0.012 * k * max(0.0, -rel.y) / 0.125, p.z))
    return p


ellipsoid(body, HEAD_C, (0.118, 0.125, 0.135), 'Skin', head_w, segs=18, rings=12, post=chin)
HW = {'Head': 1.0}
for sx in (1, -1):
    ellipsoid(body, (0.046 * sx, -0.121, 1.582), (0.021, 0.012, 0.03), 'Eye', HW, segs=10, rings=6)
    ellipsoid(body, (0.052 * sx, -0.131, 1.594), (0.0065, 0.004, 0.0075), 'EyeWhite', HW, segs=6, rings=4)
    box(body, (0.047 * sx, -0.122, 1.627), (0.04, 0.012, 0.009), 'Hair', HW,
        rot=Matrix.Rotation(math.radians(-8 * sx), 3, 'Y'))
    ellipsoid(body, (0.117 * sx, 0.0, 1.575), (0.016, 0.026, 0.036), 'Skin', HW, segs=8, rings=6)
ellipsoid(body, (0, -0.136, 1.556), (0.011, 0.012, 0.016), 'Skin', HW, segs=8, rings=5)
box(body, (0, -0.122, 1.518), (0.026, 0.008, 0.005), 'Eye', HW)

# Hair: shell over the scalp plus spiky bangs
HAIR_C = Vector((0, -0.004, 1.598))


def hair_keep(d):
    fwd = -d.y
    return d.z > -0.22 + 0.5 * max(0.0, fwd) - 0.55 * max(0.0, -fwd)


ellipsoid(body, HAIR_C, (0.13, 0.137, 0.142), 'Hair', HW, segs=18, rings=12, keep=hair_keep)
for (x, z, tx, tz, ty) in ((-0.07, 1.665, -0.085, 1.60, -0.13), (-0.03, 1.675, -0.035, 1.605, -0.14),
                           (0.012, 1.678, 0.01, 1.61, -0.142), (0.05, 1.672, 0.06, 1.608, -0.138),
                           (0.085, 1.66, 0.098, 1.598, -0.12)):
    pyramid(body, (x, -0.115, z), (0.022, 0, 0), (0, 0.025, 0.012), (tx, ty, tz), 'Hair', HW)
for (bx, by, bz, tx, ty, tz) in ((0.11, 0.02, 1.64, 0.15, 0.03, 1.57), (-0.11, 0.02, 1.64, -0.15, 0.03, 1.57),
                                 (0.06, 0.11, 1.66, 0.08, 0.17, 1.58), (-0.05, 0.115, 1.66, -0.07, 0.175, 1.58),
                                 (0.0, 0.12, 1.62, 0.0, 0.18, 1.52)):
    pyramid(body, (bx, by, bz), (0.0, 0.02, 0.0) if abs(bx) > 0.08 else (0.022, 0, 0),
            (0, 0, 0.022), (tx, ty, tz), 'Hair', HW)

# Arms
for side, sx in (('Left', 1), ('Right', -1)):
    UA, LA, HN, SH = f'{side}UpperArm', f'{side}LowerArm', f'{side}Hand', f'{side}Shoulder'
    y, z = 0.005, 1.345
    rings = [(0.115, 0.058, {SH: 0.35, UA: 0.65}), (0.20, 0.058, {UA: 1}), (0.29, 0.054, {UA: 1}),
             (0.295, 0.047, {UA: 1}), (0.385, 0.045, {UA: 0.85, LA: 0.15}), (0.415, 0.043, {UA: 0.5, LA: 0.5}),
             (0.445, 0.043, {UA: 0.15, LA: 0.85}), (0.51, 0.042, {LA: 1}), (0.515, 0.047, {LA: 1}),
             (0.61, 0.04, {LA: 1}), (0.645, 0.036, {LA: 0.7, HN: 0.3})]
    mats = ['Tunic', 'Tunic', 'TunicTrim', 'Skin', 'Skin', 'Skin', 'Skin', 'Leather', 'Leather', 'Leather']
    tube(body, [((sx * x, y, z), r, r * 0.95, w) for x, r, w in rings], mats, segs=10, ref=(0, 0, 1))
    ellipsoid(body, (sx * 0.165, y, z), (0.066, 0.064, 0.064), 'Tunic', {UA: 0.8, SH: 0.2}, segs=10, rings=6)
    # fist + thumb
    ellipsoid(body, (sx * 0.692, y - 0.002, z - 0.004), (0.054, 0.046, 0.047), 'Leather', {HN: 1}, segs=10, rings=6)
    ellipsoid(body, (sx * 0.668, y - 0.044, z + 0.012), (0.028, 0.018, 0.02), 'Leather', {HN: 1}, segs=6, rings=4)
# Leather pauldron on the shield shoulder
ellipsoid(body, (0.175, 0.005, 1.375), (0.09, 0.085, 0.06), 'Leather', {'LeftUpperArm': 0.75, 'LeftShoulder': 0.25},
          segs=12, rings=8, keep=lambda d: d.z > -0.15)

# Legs
for side, sx in (('Left', 1), ('Right', -1)):
    UL, LL, FT, TO = f'{side}UpperLeg', f'{side}LowerLeg', f'{side}Foot', f'{side}Toes'
    x = 0.092 * sx

    def leg_y(z):  # follow the slight forward knee offset of the bones
        return -0.01 * (1 - abs(z - 0.49) / 0.42) if z > 0.085 else 0.0

    rings = [(0.955, 0.078, {UL: 0.75, 'Hips': 0.25}), (0.86, 0.082, {UL: 1}), (0.70, 0.074, {UL: 1}),
             (0.565, 0.062, {UL: 0.9, LL: 0.1}), (0.49, 0.058, {UL: 0.5, LL: 0.5}), (0.435, 0.059, {UL: 0.12, LL: 0.88}),
             (0.37, 0.062, {LL: 1}), (0.365, 0.068, {LL: 1}), (0.30, 0.062, {LL: 1}), (0.18, 0.052, {LL: 1}),
             (0.085, 0.05, {LL: 0.5, FT: 0.5})]
    mats = ['Pants', 'Pants', 'Pants', 'Pants', 'Pants', 'Pants', 'Boots', 'Boots', 'Boots', 'Boots']
    tube(body, [((x, leg_y(z), z), r, r * 0.95, w) for z, r, w in rings], mats, segs=10, ref=(1, 0, 0))

    def foot_w(p, FT=FT, TO=TO):
        t = smoothstep(-0.085, -0.125, p.y)
        return {FT: 1 - t, TO: t}

    ellipsoid(body, (x, -0.045, 0.052), (0.052, 0.118, 0.056), 'Boots', foot_w, segs=12, rings=8,
              post=lambda p: Vector((p.x, p.y, max(p.z, 0.004))))
    # boot cuff
    tube(body, [((x, 0.0, 0.33), 0.07, 0.068, {LL: 1}), ((x, 0.0, 0.375), 0.071, 0.069, {LL: 1})],
         'Leather', segs=10, ref=(1, 0, 0))

# ----------------------------------------------------------------------------
# Sword (right hand) and shield (left forearm)
# ----------------------------------------------------------------------------
sword = MeshBuilder('HeroSword')
SW = {'WeaponR': 1.0}
G = Vector((-0.695, 0.005, 1.345))  # grip center; blade points -Y in rest pose
ellipsoid(sword, G + Vector((0, 0.085, 0)), (0.022, 0.022, 0.022), 'Gold', SW, segs=8, rings=6)
tube(sword, [(G + Vector((0, 0.07, 0)), 0.016, 0.016, SW), (G + Vector((0, -0.06, 0)), 0.017, 0.017, SW)],
     'Leather', segs=8, ref=(0, 0, 1))
box(sword, G + Vector((0, -0.07, 0)), (0.034, 0.024, 0.17), 'Gold', SW)
tube(sword, [(G + Vector((0, -0.08, 0)), 0.03, 0.007, SW), (G + Vector((0, -0.56, 0)), 0.026, 0.006, SW),
             (G + Vector((0, -0.67, 0)), 0.02, 0.005, SW)], 'Steel', segs=4, ref=(0, 0, 1),
     tip=(G + Vector((0, -0.76, 0)), SW))

shield = MeshBuilder('HeroShield')
SHW = {'ShieldL': 1.0}
S = Vector((0.53, 0.005, 1.40))  # shield center; faces +Z in rest pose (back of the forearm)
tube(shield, [(S + Vector((0, 0, -0.012)), 0.2, 0.2, SHW), (S + Vector((0, 0, 0.012)), 0.2, 0.2, SHW)],
     'Wood', segs=20, ref=(1, 0, 0))
loop_tube(shield, [S + Vector((0.2 * math.cos(2 * math.pi * i / 20), 0.2 * math.sin(2 * math.pi * i / 20), 0))
                   for i in range(20)], 0.02, 0.018, 'Steel', SHW, segs=6, ref=(0, 0, 1))
ellipsoid(shield, S + Vector((0, 0, 0.012)), (0.055, 0.055, 0.035), 'Steel', SHW, segs=10, rings=6,
          keep=lambda d: d.z > -0.05)
for ang in (0, 90):  # four-point star emblem
    rot = Matrix.Rotation(math.radians(ang), 3, 'Z')
    pts = []
    for zz in (0.012, 0.018):
        for p in ((0, -0.165), (0.03, 0), (0, 0.165), (-0.03, 0)):
            pts.append(S + rot @ Vector((p[0], p[1], zz)))
    cuboid(shield, [pts[0], pts[1], pts[2], pts[3], pts[4], pts[5], pts[6], pts[7]], 'Emblem', SHW)


def finalize(mb):
    used = sorted({i for f in mb.f for i in f})
    remap = {old: new for new, old in enumerate(used)}
    me = bpy.data.meshes.new(mb.name)
    me.from_pydata([tuple(mb.v[i]) for i in used], [], [[remap[i] for i in f] for f in mb.f])
    me.update()
    assert len(me.polygons) == len(mb.f), f'{mb.name}: polygons dropped'
    for m in mb.mats:
        me.materials.append(MATERIALS[m])
    me.polygons.foreach_set('material_index', mb.fm)
    obj = bpy.data.objects.new(mb.name, me)
    col.objects.link(obj)
    groups = {}
    for old in used:
        for b, x in mb.w[old].items():
            g = groups.get(b) or obj.vertex_groups.new(name=b)
            groups[b] = g
            g.add([remap[old]], x, 'REPLACE')
    me.shade_smooth()
    try:
        me.set_sharp_from_angle(angle=math.radians(48))
    except Exception:
        pass
    obj.parent = arm_obj
    mod = obj.modifiers.new('Armature', 'ARMATURE')
    mod.object = arm_obj
    print(f'  {mb.name}: {len(me.vertices)} verts, {len(me.polygons)} faces')
    return obj


print('Building meshes')
MESH_OBJECTS = [finalize(body), finalize(sword), finalize(shield)]

# ----------------------------------------------------------------------------
# Pose system
# ----------------------------------------------------------------------------
REST = {b.name: (b.matrix_local.to_quaternion(), (b.tail_local - b.head_local).normalized()) for b in arm_data.bones}
REST_HEAD = {b.name: b.head_local.copy() for b in arm_data.bones}
PARENT = {b.name: (b.parent.name if b.parent else None) for b in arm_data.bones}
ORDER = [n for n, *_ in SKELETON]  # parents always come first
AXES = {'X': Vector((1, 0, 0)), 'Y': Vector((0, 1, 0)), 'Z': Vector((0, 0, 1))}
DEFAULTS = {'legL.lock': 1.0, 'legR.lock': 1.0}

# Contact points used for automatic grounding: (bone, rest point, radius)
FOOT_POINTS = []
for _s, _x in (('Left', 0.092), ('Right', -0.092)):
    FOOT_POINTS += [(f'{_s}Foot', Vector((_x, 0.065, 0.004)), 0.0), (f'{_s}Foot', Vector((_x, -0.10, 0.004)), 0.0),
                    (f'{_s}Toes', Vector((_x, -0.158, 0.006)), 0.0)]
BODY_POINTS = [('Head', Vector((0, -0.012, 1.585)), 0.14), ('UpperChest', Vector((0, 0, 1.31)), 0.13),
               ('Chest', Vector((0, 0, 1.2)), 0.13), ('Hips', Vector((0, 0, 0.93)), 0.14)]
for _s, _x in (('Left', 1), ('Right', -1)):
    BODY_POINTS += [(f'{_s}LowerLeg', Vector((0.092 * _x, -0.01, 0.49)), 0.065),
                    (f'{_s}UpperArm', Vector((0.155 * _x, 0.005, 1.345)), 0.07),
                    (f'{_s}LowerArm', Vector((0.415 * _x, 0.005, 1.345)), 0.05),
                    (f'{_s}Hand', Vector((0.69 * _x, 0.0, 1.345)), 0.055)]


def wrap180(a):
    return (a + 180.0) % 360.0 - 180.0


def ops_to_q(bname, ops):
    """Rotation ops about armature-aligned axes (T = the bone's own rest axis), applied in order."""
    if isinstance(ops, Quaternion):
        return ops
    d = REST[bname][1]
    q = Quaternion()
    for axis, deg in ops:
        if abs(deg) > 1e-9:
            q = Quaternion(d if axis == 'T' else AXES[axis], math.radians(deg)) @ q
    return q


def local_q(bname, q):
    """Armature-aligned delta rotation -> pose-bone local quaternion."""
    R = REST[bname][0]
    return R.inverted() @ q @ R


def fk(qarm, hips_off):
    """World delta rotations and head positions for every bone."""
    D, H = {}, {}
    for n in ORDER:
        par = PARENT[n]
        q = qarm.get(n, Quaternion())
        if par is None:
            D[n], H[n] = q, REST_HEAD[n].copy()
        else:
            D[n] = D[par] @ q
            H[n] = H[par] + D[par] @ (REST_HEAD[n] - REST_HEAD[par])
        if n == 'Hips':
            H[n] = H[n] + hips_off
    return D, H


def lowest(D, H, points):
    return min((H[b] + D[b] @ (pt - REST_HEAD[b])).z - r for b, pt, r in points)


def blade_axes(yaw, pitch, roll):
    """Blade direction and edge direction in the chest frame (yaw + = left, pitch + = up)."""
    y, p = math.radians(yaw), math.radians(pitch)
    b = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    up = Vector((-math.sin(y) * math.sin(p), math.cos(y) * math.sin(p), math.cos(p)))
    e = Quaternion(b, math.radians(roll)) @ up
    return b, e


def frame_rot(b, e):
    c = b.cross(e)
    return Matrix(((b.x, e.x, c.x), (b.y, e.y, c.y), (b.z, e.z, c.z)))


_SWORD_REST = frame_rot(*blade_axes(0, 0, 0)).transposed()  # rest blade -Y, edge +Z


def g(p, k):
    return p.get(k, DEFAULTS.get(k, 0.0))


def to_bones(p):
    """Semantic pose -> {bone: armature-aligned quaternion}, hips offset.

    hips.x/y/z    offset in meters (z added on top of auto grounding)
    hips.ground   weight: move the hips up/down so the lowest foot point touches the floor
    hips.body     1 = grounding also considers head/torso/knees/hands (rolls, crouches)
    hips.yaw/side/pitch, <spine|chest|uchest|neck|head>.yaw/side/pitch
                  yaw + turns left, side + leans left, pitch + bends forward
    shL/shR.up, .fwd           clavicle shrug / forward
    armL/armR.twist  upper arm roll (+ = elbow flexes across the body)
             .down   lower the arm from the T-pose (75 = hanging at the side)
             .fwd    swing forward (90 = pointing forward when down=90)
             .sweep  horizontal swing applied last (+ = outward)
             .elbow  elbow flex, .fa forearm twist
             .htwist/.flex/.dev  wrist twist, flex (palm side), deviation (- = toward pinky)
    legL/legR.turn (toes out) .out .fwd .knee .ankle (+ toes down) .lock (keep sole level) .toe .roll
    armR.aim      weight: solve the right wrist so the sword blade points along
    armR.byaw/bpitch/broll   blade direction in the upper-chest frame (yaw + = left,
                  pitch + = up, roll 0 = edge vertical, 90 = blade flat)
    """
    out = {}
    hp = g(p, 'hips.pitch')
    out['Hips'] = [('Z', g(p, 'hips.yaw')), ('Y', g(p, 'hips.side')), ('X', hp)]
    for key, b in (('spine', 'Spine'), ('chest', 'Chest'), ('uchest', 'UpperChest'), ('neck', 'Neck'), ('head', 'Head')):
        out[b] = [('Z', g(p, key + '.yaw')), ('Y', g(p, key + '.side')), ('X', g(p, key + '.pitch'))]
    for S, side, m in (('L', 'Left', 1), ('R', 'Right', -1)):
        out[f'{side}Shoulder'] = [('Z', -m * g(p, f'sh{S}.fwd')), ('Y', -m * g(p, f'sh{S}.up'))]
        a = f'arm{S}.'
        out[f'{side}UpperArm'] = [('T', m * g(p, a + 'twist')), ('Y', m * g(p, a + 'down')),
                                  ('X', -g(p, a + 'fwd')), ('Z', m * g(p, a + 'sweep'))]
        out[f'{side}LowerArm'] = [('T', m * g(p, a + 'fa')), ('Z', -m * g(p, a + 'elbow'))]
        out[f'{side}Hand'] = [('T', m * g(p, a + 'htwist')), ('Y', m * g(p, a + 'flex')), ('Z', -m * g(p, a + 'dev'))]
        l = f'leg{S}.'
        fwd, knee = g(p, l + 'fwd'), g(p, l + 'knee')
        ankle = g(p, l + 'lock') * (fwd - knee - wrap180(hp)) + g(p, l + 'ankle')
        out[f'{side}UpperLeg'] = [('Z', m * g(p, l + 'turn')), ('Y', -m * g(p, l + 'out')), ('X', -fwd)]
        out[f'{side}LowerLeg'] = [('X', knee)]
        out[f'{side}Foot'] = [('Y', -m * g(p, l + 'roll')), ('X', ankle)]
        out[f'{side}Toes'] = [('X', g(p, l + 'toe'))]
    q = {b: ops_to_q(b, ops) for b, ops in out.items()}
    loc = Vector((g(p, 'hips.x'), g(p, 'hips.y'), g(p, 'hips.z')))
    D, H = fk(q, loc)
    aim = g(p, 'armR.aim')
    if aim > 1e-4:
        b, e = blade_axes(g(p, 'armR.byaw'), g(p, 'armR.bpitch'), g(p, 'armR.broll'))
        Duc = D['UpperChest'].to_matrix()
        target = (frame_rot(Duc @ b, Duc @ e) @ _SWORD_REST).to_quaternion()
        q_aim = D['RightLowerArm'].inverted() @ target
        q_free = q['RightHand']
        if q_free.dot(q_aim) < 0:
            q_aim.negate()
        q['RightHand'] = q_free.slerp(q_aim, min(1.0, aim))
    ground = g(p, 'hips.ground')
    if ground > 1e-4:
        low = lowest(D, H, FOOT_POINTS)
        body_w = max(0.0, min(1.0, g(p, 'hips.body')))
        if body_w > 1e-4:
            low += body_w * (min(low, lowest(D, H, BODY_POINTS)) - low)
        loc.z -= ground * low
    return q, loc


def P(base=None, *overrides, **kw):
    """Copy base and apply override dicts in order. kw keys use '__' for '.' (armR__fwd=30)."""
    p = dict(base) if base else {}
    for d in overrides:
        p.update(d)
    for k, v in kw.items():
        p[k.replace('__', '.')] = v
    return p


def add(p, d):
    """Add offsets in place."""
    for k, v in d.items():
        p[k] = g(p, k) + v
    return p


def mix(a, b, t):
    return {k: g(a, k) + (g(b, k) - g(a, k)) * t for k in set(a) | set(b)}


_NEG = ('hips.x', 'hips.yaw', 'hips.side')


def mirror(p, arms=False):
    """Swap left/right of a pose (legs, hips, spine). Arms stay unless arms=True."""
    out = {}
    for k, v in p.items():
        if k.startswith(('armL', 'armR', 'shL', 'shR')) and not arms:
            out[k] = v
            continue
        nk = k.replace('L.', '#').replace('R.', 'L.').replace('#', 'R.')
        neg = k in _NEG or k.endswith(('.yaw', '.side')) and not k.startswith(('arm', 'leg', 'sh'))
        out[nk] = -v if neg else v
    return out


EASE = {
    'linear': lambda t: t, 'smooth': lambda t: t * t * (3 - 2 * t),
    'in': lambda t: t * t, 'out': lambda t: 1 - (1 - t) ** 2,
    'in3': lambda t: t ** 3, 'out3': lambda t: 1 - (1 - t) ** 3, 'hold': lambda t: 0.0,
}


def sample(keys, f, loop=False, length=None):
    """Interpolate a key list [(frame, pose[, ease])]. ease names the segment that
    starts at that key; 'spline' (default) is a C1 Hermite spline through the keys."""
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
    out = {}
    if ea != 'spline':
        e = EASE[ea](t)
        for k in names:
            out[k] = g(pa, k) + (g(pb, k) - g(pa, k)) * e
        return out
    (f0, p0, _), (f3, p3, _) = ext[i - 1], ext[i + 2]
    edge0 = not loop and i == 1
    edge1 = not loop and i + 1 == len(ext) - 2
    h00, h10, h01, h11 = 2 * t ** 3 - 3 * t ** 2 + 1, t ** 3 - 2 * t ** 2 + t, -2 * t ** 3 + 3 * t ** 2, t ** 3 - t ** 2
    for k in names:
        a, b = g(pa, k), g(pb, k)
        m0 = 0.0 if edge0 else (b - g(p0, k)) / max(1e-6, fb - f0)
        m1 = 0.0 if edge1 else (g(p3, k) - a) / max(1e-6, f3 - fa)
        out[k] = h00 * a + h10 * span * m0 + h01 * b + h11 * span * m1
    return out


def cycle(half, length):
    """Keys for a symmetric cycle: the second half mirrors the first."""
    return list(half) + [(f + length / 2, mirror(p), *rest) for f, p, *rest in half]


ACTIONS = []


def action(name, frames, loop=False):
    def deco(fn):
        ACTIONS.append((name, frames, loop, fn))
        return fn
    return deco


TAU = 2 * math.pi

# ----------------------------------------------------------------------------
# Base poses
# ----------------------------------------------------------------------------
def sword(yaw, pitch, roll=0.0, aim=1.0):
    return {'armR.aim': aim, 'armR.byaw': yaw, 'armR.bpitch': pitch, 'armR.broll': roll}


# Relaxed but ready: sword low and forward, shield at the side.
STAND = P({
    'hips.ground': 1, 'hips.z': 0.0,
    'spine.pitch': 3, 'chest.pitch': 2, 'neck.pitch': -2, 'head.pitch': -3,
    'armL.twist': 15, 'armL.down': 77, 'armL.fwd': 4, 'armL.elbow': 22,
    'armR.twist': -5, 'armR.down': 74, 'armR.fwd': 14, 'armR.elbow': 30,
    'legL.out': 4, 'legL.fwd': 5, 'legL.knee': 7, 'legL.turn': 8,
    'legR.out': 4, 'legR.fwd': -5, 'legR.knee': 9, 'legR.turn': 12,
}, sword(-22, -42))
# Arms for locomotion
LOCO_ARMS = P({'armL.twist': 12, 'armL.down': 78, 'armL.fwd': 0, 'armL.elbow': 25,
               'armR.twist': -5, 'armR.down': 76, 'armR.fwd': 6, 'armR.elbow': 30}, sword(-18, -38))
# Sword fighting stance: side-on, knees bent, blade angled up at the enemy
GUARD = P(STAND, {
    'hips.yaw': -12, 'hips.z': 0.0, 'spine.yaw': 6, 'chest.yaw': 6, 'spine.pitch': 6,
    'legL.fwd': 20, 'legL.out': 8, 'legL.knee': 22, 'legL.turn': 8,
    'legR.fwd': -16, 'legR.out': 8, 'legR.knee': 18, 'legR.turn': 30,
    'armR.down': 72, 'armR.fwd': 38, 'armR.elbow': 52, 'armR.twist': -10,
    'armL.down': 72, 'armL.fwd': 20, 'armL.elbow': 50, 'armL.twist': 50,
}, sword(-4, 28))
# Shield raised in front of the chest, sword ready underneath
BLOCK = P(GUARD, {
    'hips.yaw': -6, 'spine.yaw': 2, 'chest.yaw': 2, 'spine.pitch': 9, 'chest.pitch': 4,
    'neck.pitch': -4, 'head.pitch': -6,
    'shL.fwd': 10, 'armL.twist': 88, 'armL.down': 70, 'armL.fwd': 60, 'armL.sweep': -24, 'armL.elbow': 100,
    'armR.down': 72, 'armR.fwd': 8, 'armR.elbow': 45, 'armR.sweep': 10,
}, sword(-12, -6))

# ----------------------------------------------------------------------------
# Locomotion
# ----------------------------------------------------------------------------


@action('Idle', 60, loop=True)
def idle(f):
    ph = TAU * f / 60
    b = math.sin(ph)
    p = P(STAND)
    return add(p, {
        'chest.pitch': -1.4 * b, 'uchest.pitch': -0.8 * b, 'shL.up': 1.6 * b, 'shR.up': 1.6 * b,
        'armL.down': -1.2 * b, 'armR.down': -1.2 * b, 'armR.elbow': 2 * b, 'armR.bpitch': 2 * b, 'hips.z': 0.003 * b,
        'hips.side': 0.8 * math.sin(ph + 1.0), 'spine.side': -0.6 * math.sin(ph + 1.0),
        'head.yaw': 3 * math.sin(ph + 0.5), 'head.pitch': 1.0 * math.sin(2 * ph),
    })


WALK_HALF = [
    (0, P(STAND, {'hips.z': 0.0, 'hips.yaw': -5, 'spine.yaw': 2, 'chest.yaw': 4, 'spine.pitch': 4,
                  'legL.fwd': 22, 'legL.knee': 2, 'legL.ankle': -12, 'legL.turn': 4, 'legL.out': 2,
                  'legR.fwd': -18, 'legR.knee': 8, 'legR.ankle': 14, 'legR.toe': -12, 'legR.turn': 4, 'legR.out': 2})),
    (4, P(STAND, {'hips.z': -0.012, 'hips.yaw': -4, 'spine.yaw': 2, 'chest.yaw': 3, 'spine.pitch': 4,
                  'legL.fwd': 17, 'legL.knee': 14, 'legL.ankle': -1, 'legL.turn': 4, 'legL.out': 2,
                  'legR.fwd': -22, 'legR.knee': 32, 'legR.ankle': 26, 'legR.toe': -15, 'legR.turn': 4, 'legR.out': 2})),
    (8, P(STAND, {'hips.z': 0.004, 'hips.yaw': 0, 'hips.side': 2, 'spine.side': -1.5, 'spine.pitch': 4,
                  'legL.fwd': 1, 'legL.knee': 5, 'legL.turn': 4, 'legL.out': 2,
                  'legR.fwd': 8, 'legR.knee': 46, 'legR.ankle': 10, 'legR.lock': 0.5, 'legR.turn': 4, 'legR.out': 2})),
    (12, P(STAND, {'hips.z': 0.0, 'hips.yaw': 3, 'spine.yaw': -2, 'chest.yaw': -3, 'spine.pitch': 4,
                   'legL.fwd': -11, 'legL.knee': 4, 'legL.ankle': 7, 'legL.turn': 4, 'legL.out': 2,
                   'legR.fwd': 22, 'legR.knee': 16, 'legR.ankle': -10, 'legR.turn': 4, 'legR.out': 2})),
]
WALK_KEYS = cycle(WALK_HALF, 32)


def walk_pose(f, length=32, keys=None, arms=True):
    p = sample(keys or WALK_KEYS, f, loop=True, length=length)
    if arms:
        c = math.cos(TAU * f / length)
        p.update(LOCO_ARMS)
        add(p, {'armR.fwd': 20 * c, 'armR.elbow': 8 * c, 'armL.fwd': -14 * c, 'armL.elbow': -4 * c,
                'armR.bpitch': 6 * c, 'chest.yaw': 0, 'head.yaw': 0})
    return p


@action('Walk', 32, loop=True)
def walk(f):
    return walk_pose(f)


RUN_BASE = P(STAND, {'spine.pitch': 10, 'chest.pitch': 4, 'neck.pitch': -6, 'head.pitch': -8,
                     'legL.turn': 3, 'legR.turn': 3, 'legL.out': 1, 'legR.out': 1})
RUN_HALF = [
    (0, P(RUN_BASE, {'hips.z': 0.0, 'hips.yaw': -8, 'chest.yaw': 9,
                     'legL.fwd': 32, 'legL.knee': 12, 'legL.ankle': -8,
                     'legR.fwd': -26, 'legR.knee': 32, 'legR.ankle': 22, 'legR.lock': 0.8})),
    (3, P(RUN_BASE, {'hips.z': -0.025, 'hips.yaw': -5, 'chest.yaw': 6,
                     'legL.fwd': 16, 'legL.knee': 36, 'legL.ankle': 0,
                     'legR.fwd': -12, 'legR.knee': 78, 'legR.ankle': 20, 'legR.lock': 0.4})),
    (5, P(RUN_BASE, {'hips.z': 0.01, 'hips.yaw': 0, 'chest.yaw': 0,
                     'legL.fwd': -10, 'legL.knee': 22, 'legL.ankle': 12,
                     'legR.fwd': 34, 'legR.knee': 105, 'legR.ankle': 5, 'legR.lock': 0.25})),
    (7, P(RUN_BASE, {'hips.z': 0.06, 'hips.yaw': 4, 'chest.yaw': -4,
                     'legL.fwd': -30, 'legL.knee': 38, 'legL.ankle': 30, 'legL.lock': 0.6,
                     'legR.fwd': 48, 'legR.knee': 62, 'legR.ankle': -6, 'legR.lock': 0.6})),
]
RUN_KEYS = cycle(RUN_HALF, 20)


@action('Run', 20, loop=True)
def run(f):
    p = sample(RUN_KEYS, f, loop=True, length=20)
    c = math.cos(TAU * f / 20)
    p.update({'armL.twist': 20, 'armL.down': 72, 'armL.fwd': 0, 'armL.elbow': 80,
              'armR.twist': 0, 'armR.down': 72, 'armR.fwd': 0, 'armR.elbow': 55})
    p.update(sword(-150, -38))
    return add(p, {'armR.fwd': 34 * c, 'armR.elbow': 12 * c, 'armL.fwd': -34 * c, 'armL.elbow': -8 * c,
                   'shR.fwd': 4 * c, 'shL.fwd': -4 * c, 'armR.bpitch': 6 * c})


SPRINT_BASE = P(RUN_BASE, {'spine.pitch': 16, 'chest.pitch': 7, 'neck.pitch': -10, 'head.pitch': -10})


def scale_legs(p, k):
    for s in 'LR':
        for q in ('fwd', 'knee'):
            key = f'leg{s}.{q}'
            if key in p:
                p[key] *= k
    return p


SPRINT_KEYS = cycle([(f * 16 / 20, scale_legs(P(SPRINT_BASE, {k: v for k, v in pose.items() if k.startswith(('leg', 'hips'))}), 1.15))
                     for f, pose in RUN_HALF], 16)


@action('Sprint', 16, loop=True)
def sprint(f):
    p = sample(SPRINT_KEYS, f, loop=True, length=16)
    c = math.cos(TAU * f / 16)
    p.update({'armL.twist': 20, 'armL.down': 70, 'armL.fwd': -10, 'armL.elbow': 85,
              'armR.twist': 0, 'armR.down': 70, 'armR.fwd': -15, 'armR.elbow': 35})
    p.update(sword(-160, -28))
    return add(p, {'armR.fwd': 28 * c, 'armL.fwd': -42 * c, 'armL.elbow': -10 * c})


CROUCH = P(STAND, {'hips.z': 0.0, 'spine.pitch': 14, 'chest.pitch': 6, 'neck.pitch': -8, 'head.pitch': -6,
                   'legL.fwd': 38, 'legL.knee': 70, 'legR.fwd': 10, 'legR.knee': 60,
                   'armL.fwd': 25, 'armR.fwd': 30, 'armR.elbow': 45, 'armL.elbow': 45})
TUCK = P({'hips.ground': 1, 'hips.body': 1, 'spine.pitch': 40, 'chest.pitch': 30, 'uchest.pitch': 15,
          'neck.pitch': 25, 'head.pitch': 20,
          'legL.fwd': 95, 'legL.knee': 135, 'legL.lock': 0, 'legL.ankle': 20,
          'legR.fwd': 85, 'legR.knee': 130, 'legR.lock': 0, 'legR.ankle': 20,
          'armL.twist': 60, 'armL.down': 80, 'armL.fwd': 60, 'armL.elbow': 110,
          'armR.twist': -10, 'armR.down': 60, 'armR.fwd': 40, 'armR.elbow': 60}, sword(-95, -25))


@action('Roll', 24)
def roll(f):
    keys = [
        (0, P(STAND, {'spine.pitch': 10}), 'out'),
        (3, P(CROUCH, {'hips.body': 1, 'hips.z': 0.08, 'hips.pitch': 25, 'spine.pitch': 28, 'chest.pitch': 18,
                       'legL.fwd': 10, 'legL.knee': 50, 'legR.fwd': -30, 'legR.knee': 30, 'legR.ankle': 25,
                       'armL.fwd': 60, 'armR.fwd': 60}), 'linear'),
        (6, P(STAND, TUCK, **{'hips.z': 0.03, 'hips.pitch': 95}), 'linear'),
        (10, P(STAND, TUCK, **{'hips.pitch': 190}), 'linear'),
        (14, P(STAND, TUCK, **{'hips.pitch': 285}), 'out'),
        (18, P(CROUCH, {'hips.body': 1, 'hips.pitch': 360, 'legL.fwd': 75, 'legL.knee': 115,
                        'legR.fwd': 40, 'legR.knee': 120, 'spine.pitch': 30}), 'smooth'),
        (24, P(STAND, {'hips.pitch': 360, 'spine.pitch': 5})),
    ]
    return sample(keys, f)


# ----------------------------------------------------------------------------
# Air
# ----------------------------------------------------------------------------
AIR = P(STAND, {'hips.ground': 0, 'hips.z': 0.0, 'spine.pitch': -2, 'chest.pitch': -2, 'head.pitch': -2,
                'legL.fwd': 40, 'legL.knee': 62, 'legL.lock': 0, 'legL.ankle': 18,
                'legR.fwd': -6, 'legR.knee': 38, 'legR.lock': 0, 'legR.ankle': 25,
                'armL.down': 55, 'armL.fwd': 20, 'armL.elbow': 40,
                'armR.down': 52, 'armR.fwd': 25, 'armR.elbow': 40}, sword(-35, -20))
FALL = P(AIR, {'spine.pitch': 6, 'head.pitch': 6, 'legL.fwd': 18, 'legL.knee': 30, 'legR.fwd': -8, 'legR.knee': 42,
               'armL.down': 30, 'armL.fwd': 10, 'armL.elbow': 30, 'armR.down': 28, 'armR.fwd': 15, 'armR.elbow': 35,
               'armL.twist': -10, 'armR.twist': -20}, sword(-70, 5))


@action('JumpStart', 8)
def jump_start(f):
    keys = [
        (0, P(CROUCH, {'legL.fwd': 30, 'legL.knee': 55, 'legR.fwd': 20, 'legR.knee': 55, 'armL.fwd': -25, 'armR.fwd': -20}), 'out'),
        (3, P(STAND, {'hips.ground': 0, 'hips.z': 0.02, 'spine.pitch': -4, 'legL.fwd': 8, 'legL.knee': 4,
                      'legR.fwd': -12, 'legR.knee': 6, 'legL.lock': 0, 'legR.lock': 0, 'legL.ankle': 30, 'legR.ankle': 35,
                      'armL.down': 60, 'armL.fwd': 45, 'armR.down': 58, 'armR.fwd': 50, 'armR.elbow': 30}), 'smooth'),
        (8, AIR),
    ]
    return sample(keys, f)


@action('JumpAir', 24, loop=True)
def jump_air(f):
    s = math.sin(TAU * f / 24)
    return add(P(AIR), {'legL.fwd': 5 * s, 'legL.knee': 6 * s, 'legR.fwd': -4 * s, 'armL.down': 3 * s, 'armR.down': 3 * s,
                        'chest.pitch': 1.0 * s})


@action('Fall', 20, loop=True)
def fall(f):
    s, c = math.sin(TAU * f / 20), math.cos(TAU * f / 20)
    return add(P(FALL), {'legL.fwd': 10 * s, 'legL.knee': 8 * c, 'legR.fwd': -10 * s, 'legR.knee': -8 * c,
                         'armL.down': 6 * s, 'armR.down': -6 * s, 'armL.fwd': 5 * c, 'armR.fwd': -5 * c})


@action('Land', 14)
def land(f):
    keys = [
        (0, P(FALL, {'hips.ground': 1}), 'out'),
        (2, P(CROUCH, {'spine.pitch': 20, 'chest.pitch': 10, 'legL.fwd': 45, 'legL.knee': 80,
                       'legR.fwd': 25, 'legR.knee': 75, 'armL.down': 60, 'armR.down': 58}), 'smooth'),
        (5, P(CROUCH, {'spine.pitch': 16}), 'smooth'),
        (14, P(STAND)),
    ]
    return sample(keys, f)


# ----------------------------------------------------------------------------
# Combat
# ----------------------------------------------------------------------------
def lunge(p, lead=1.0):
    """Step the left foot forward into a lunge."""
    return P(p, {'legL.fwd': 30 * lead, 'legL.knee': 38 * lead + 10, 'legR.fwd': -24 * lead, 'legR.knee': 14,
                 'legR.ankle': 10 * lead, 'legR.toe': -10 * lead})


@action('Attack1', 22)
def attack1(f):
    """Forehand horizontal slash, right to left."""
    wind = P(GUARD, {'hips.yaw': -26, 'spine.yaw': -10, 'chest.yaw': -12, 'head.yaw': 18, 'spine.pitch': 4,
                     'armR.twist': 0, 'armR.down': 35, 'armR.fwd': 0, 'armR.sweep': 25, 'armR.elbow': 75,
                     'armL.fwd': 35, 'armL.sweep': -20}, sword(-150, 12, 90))
    strike = lunge(P(GUARD, {'hips.yaw': 8, 'spine.yaw': 12, 'chest.yaw': 14, 'head.yaw': -14, 'spine.pitch': 10,
                             'armR.twist': 0, 'armR.down': 12, 'armR.fwd': 0, 'armR.sweep': -120, 'armR.elbow': 8,
                             'armL.fwd': -10, 'armL.sweep': 15, 'armL.down': 60}, sword(70, -4, 90)))
    follow = P(strike, {'hips.yaw': 14, 'chest.yaw': 18, 'armR.sweep': -145, 'armR.elbow': 25, 'armR.down': 24},
               sword(118, -18, 90))
    keys = [(0, GUARD, 'smooth'), (5, wind, 'in'), (9, strike, 'out'), (13, follow, 'smooth'), (22, GUARD)]
    return sample(keys, f)


@action('Attack2', 22)
def attack2(f):
    """Backhand slash, left to right."""
    wind = lunge(P(GUARD, {'hips.yaw': 14, 'spine.yaw': 12, 'chest.yaw': 14, 'head.yaw': -16,
                           'armR.twist': 10, 'armR.down': 28, 'armR.fwd': 0, 'armR.sweep': -150, 'armR.elbow': 85,
                           'armL.fwd': -10, 'armL.down': 62}, sword(150, 14, -90)), 0.6)
    strike = lunge(P(GUARD, {'hips.yaw': -24, 'spine.yaw': -10, 'chest.yaw': -14, 'head.yaw': 16, 'spine.pitch': 8,
                             'armR.twist': 0, 'armR.down': 10, 'armR.fwd': 0, 'armR.sweep': 10, 'armR.elbow': 6,
                             'armL.fwd': 30, 'armL.sweep': -15}, sword(-75, -4, -90)))
    follow = P(strike, {'hips.yaw': -30, 'chest.yaw': -18, 'armR.sweep': 30, 'armR.elbow': 20, 'armR.down': 25},
               sword(-118, -18, -90))
    keys = [(0, GUARD, 'smooth'), (6, wind, 'in'), (10, strike, 'out'), (14, follow, 'smooth'), (22, GUARD)]
    return sample(keys, f)


@action('Attack3', 30)
def attack3(f):
    """Overhead finisher chop."""
    wind = P(GUARD, {'hips.yaw': -6, 'spine.yaw': 4, 'chest.yaw': 4, 'spine.pitch': -6, 'chest.pitch': -6,
                     'head.pitch': -6, 'armR.twist': -10, 'armR.down': 88, 'armR.fwd': 165, 'armR.sweep': 0,
                     'armR.elbow': 70, 'armL.down': 70, 'armL.fwd': 60, 'armL.elbow': 40,
                     'legL.fwd': 8, 'legL.knee': 10, 'legR.fwd': -10, 'legR.knee': 10}, sword(-4, 150))
    strike = lunge(P(GUARD, {'hips.yaw': -4, 'spine.yaw': 2, 'chest.yaw': 2, 'spine.pitch': 24, 'chest.pitch': 12,
                             'head.pitch': -14, 'armR.twist': -10, 'armR.down': 88, 'armR.fwd': 45, 'armR.sweep': -8,
                             'armR.elbow': 6, 'armL.down': 72, 'armL.fwd': -15, 'armL.elbow': 30}, sword(-4, -12)), 1.25)
    keys = [(0, GUARD, 'smooth'), (9, wind, 'in3'), (13, strike, 'out'), (20, strike, 'smooth'), (30, GUARD)]
    return sample(keys, f)


CHARGE = P(GUARD, {'hips.yaw': -40, 'spine.yaw': -8, 'chest.yaw': -10, 'head.yaw': 35,
                   'spine.pitch': 12, 'legL.fwd': 26, 'legL.knee': 40, 'legL.out': 14, 'legR.fwd': -22,
                   'legR.knee': 30, 'legR.out': 14, 'armR.twist': 0, 'armR.down': 50, 'armR.fwd': 0,
                   'armR.sweep': 45, 'armR.elbow': 25, 'armL.down': 65, 'armL.fwd': 50,
                   'armL.sweep': -25, 'armL.elbow': 55}, sword(-150, -12, 90))


@action('ChargeLoop', 30, loop=True)
def charge_loop(f):
    s = math.sin(TAU * f / 30)
    j = math.sin(TAU * f * 3 / 30)
    return add(P(CHARGE), {'chest.pitch': 1.5 * s, 'armR.sweep': 2 * j, 'armR.down': 1.5 * j, 'hips.z': 0.004 * s,
                           'head.yaw': 1.5 * j, 'armR.byaw': 2 * j})


@action('SpinAttack', 34)
def spin_attack(f):
    spin = P(GUARD, {'spine.pitch': 14, 'spine.yaw': 0, 'chest.yaw': 0, 'head.yaw': -10,
                     'legL.fwd': 18, 'legL.knee': 35, 'legL.out': 18, 'legR.fwd': -14, 'legR.knee': 35, 'legR.out': 18,
                     'armR.twist': 0, 'armR.down': 12, 'armR.fwd': 0, 'armR.sweep': -15, 'armR.elbow': 5,
                     'armL.down': 45, 'armL.fwd': 30, 'armL.sweep': 20, 'armL.elbow': 40}, sword(-95, -2, 90))
    keys = [
        (0, P(CHARGE), 'in'),
        (3, P(spin, {'hips.yaw': -20}), 'linear'),
        (9, P(spin, {'hips.yaw': 110}), 'linear'),
        (15, P(spin, {'hips.yaw': 240}), 'out'),
        (20, P(spin, {'hips.yaw': 340, 'armR.sweep': -40, 'armR.elbow': 20}, sword(-60, -15, 90)), 'smooth'),
        (34, P(GUARD, {'hips.yaw': 360 - 12})),
    ]
    return sample(keys, f)


@action('JumpAttack', 24)
def jump_attack(f):
    air = P(AIR, {'legL.fwd': 55, 'legL.knee': 85, 'legR.fwd': 15, 'legR.knee': 70})
    raise_ = P(air, {'spine.pitch': -10, 'chest.pitch': -8, 'head.pitch': -6,
                     'armR.twist': -10, 'armR.down': 88, 'armR.fwd': 170, 'armR.sweep': 0, 'armR.elbow': 75,
                     'armL.down': 60, 'armL.fwd': 70, 'armL.elbow': 40}, sword(-4, 150))
    chop = P(air, {'spine.pitch': 30, 'chest.pitch': 15, 'head.pitch': -12, 'legL.fwd': 35, 'legL.knee': 60,
                   'legR.fwd': -15, 'legR.knee': 50,
                   'armR.twist': -10, 'armR.down': 88, 'armR.fwd': 30, 'armR.sweep': -5, 'armR.elbow': 5,
                   'armL.down': 70, 'armL.fwd': -20, 'armL.elbow': 30}, sword(-4, -35))
    keys = [(0, AIR, 'out'), (6, raise_, 'in3'), (10, chop, 'out'), (24, P(chop, {'spine.pitch': 26}))]
    return sample(keys, f)


@action('BlockIdle', 40, loop=True)
def block_idle(f):
    s = math.sin(TAU * f / 40)
    return add(P(BLOCK), {'chest.pitch': -1.0 * s, 'shL.up': 1.2 * s, 'shR.up': 1.2 * s, 'hips.z': 0.003 * s,
                          'armR.down': -1.5 * s})


BLOCK_WALK_KEYS = cycle([(f, P(p, {k: v for k, v in BLOCK.items() if not k.startswith(('leg', 'hips.z', 'hips.ground'))}))
                         for f, p in WALK_HALF], 32)


@action('BlockWalk', 32, loop=True)
def block_walk(f):
    p = walk_pose(f, keys=BLOCK_WALK_KEYS, arms=False)
    for s in 'LR':
        p[f'leg{s}.knee'] = g(p, f'leg{s}.knee') + 12
    return p


@action('BlockImpact', 12)
def block_impact(f):
    hit = P(BLOCK, {'hips.y': 0.05, 'spine.pitch': 0, 'chest.pitch': -4, 'head.pitch': 4, 'armL.fwd': 50,
                    'armL.elbow': 110, 'legL.knee': 30, 'legR.knee': 26, 'shL.fwd': -4})
    return sample([(0, BLOCK, 'out'), (2, hit, 'smooth'), (12, BLOCK)], f)


@action('Hit', 18)
def hit(f):
    recoil = P(STAND, {'hips.y': 0.06, 'spine.pitch': -14, 'chest.pitch': -10, 'neck.pitch': -6,
                       'head.pitch': -14, 'head.yaw': 10, 'legL.fwd': 10, 'legL.knee': 25, 'legR.fwd': -18, 'legR.knee': 22,
                       'armL.down': 50, 'armL.fwd': 20, 'armR.down': 45, 'armR.fwd': 25, 'armR.elbow': 45},
               sword(-50, -30))
    return sample([(0, STAND, 'out'), (3, recoil, 'smooth'), (7, P(recoil, {'spine.pitch': -8}), 'smooth'), (18, STAND)], f)


# ----------------------------------------------------------------------------
# Bake actions
# ----------------------------------------------------------------------------
ANIMATED = [n for n, *_ in SKELETON if n not in ('Root', 'WeaponR', 'ShieldL', 'Scarf1', 'Scarf2', 'Scarf3')]


def bake(name, frames, fn):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm_obj.animation_data.action = act
    prev = {}
    for f in range(frames + 1):
        p = fn(f)
        bones, loc = to_bones(p)
        for bname in ANIMATED:
            pb = arm_obj.pose.bones[bname]
            q = local_q(bname, bones[bname])
            if bname in prev and prev[bname].dot(q) < 0:
                q.negate()
            prev[bname] = q.copy()
            pb.rotation_quaternion = q
            pb.keyframe_insert('rotation_quaternion', frame=f, group=bname)
        hips = arm_obj.pose.bones['Hips']
        hips.location = REST['Hips'][0].inverted() @ loc
        hips.keyframe_insert('location', frame=f, group='Hips')
    act.use_frame_range = True
    act.frame_range = (0, frames)
    return act


print('Baking actions')
arm_obj.animation_data_create()
for pb in arm_obj.pose.bones:
    pb.rotation_mode = 'QUATERNION'
BAKED = {}
for name, frames, loop, fn in ACTIONS:
    BAKED[name] = bake(name, frames, fn)
    print(f'  {name}: {frames} frames{" (loop)" if loop else ""}')
arm_obj.animation_data.action = None
for pb in arm_obj.pose.bones:
    pb.rotation_quaternion = Quaternion()
    pb.location = Vector()
scene.frame_start, scene.frame_end = 0, 60

# Rest-pose idle as the default shown when opening the blend
arm_obj.animation_data.action = BAKED['Idle']

# ----------------------------------------------------------------------------
# Export
# ----------------------------------------------------------------------------


def export_glb(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    arm_obj.animation_data.action = None
    valid = {p.identifier for p in bpy.ops.export_scene.gltf.get_rna_type().properties}
    opts = dict(filepath=str(path), export_format='GLB', export_yup=True, export_apply=False,
                export_animations=True, export_animation_mode='ACTIONS', export_force_sampling=True,
                export_frame_step=1, export_skins=True, export_def_bones=False, export_reset_pose_bones=True,
                export_anim_slide_to_zero=True, export_materials='EXPORT', export_optimize_animation_size=False,
                export_optimize_animation_keep_anim_armature=True, export_morph=False, export_cameras=False,
                export_lights=False, use_selection=False, export_extras=False)
    dropped = [k for k in opts if k not in valid]
    if dropped:
        print('  (exporter ignores: ' + ', '.join(dropped) + ')')
    bpy.ops.export_scene.gltf(**{k: v for k, v in opts.items() if k in valid})
    arm_obj.animation_data.action = BAKED['Idle']


print('Exporting', OUT_GLB)
export_glb(OUT_GLB)
OUT_BLEND.parent.mkdir(parents=True, exist_ok=True)
if OUT_BLEND.exists() and '--write-blend' not in ARGS:
    # Never clobber hand edits in the .blend; the GLB above is always regenerated.
    print(f'Kept existing {OUT_BLEND.name} (pass --write-blend to overwrite it)')
else:
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND), compress=True)
    print('Saved', OUT_BLEND)

# ----------------------------------------------------------------------------
# Previews (contact sheets)
# ----------------------------------------------------------------------------


def render_previews():
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)
    scene.render.engine = 'BLENDER_WORKBENCH'
    sh = scene.display.shading
    sh.light = 'STUDIO'
    sh.color_type = 'MATERIAL'
    sh.show_shadows = True
    sh.show_cavity = False
    sh.show_object_outline = True
    world = bpy.data.worlds.new('Preview')
    world.color = (0.55, 0.62, 0.7)
    scene.world = world
    W_, H_ = 260, 340
    scene.render.resolution_x, scene.render.resolution_y = W_, H_
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    try:
        scene.view_settings.view_transform = 'Standard'
    except Exception:
        pass
    # floor
    me = bpy.data.meshes.new('PreviewFloor')
    me.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
    floor = bpy.data.objects.new('PreviewFloor', me)
    fm = bpy.data.materials.new('PreviewFloor')
    fm.diffuse_color = (0.35, 0.38, 0.33, 1)
    me.materials.append(fm)
    col.objects.link(floor)
    arm_obj.hide_render = True

    def cam(name, loc, target, ortho=None):
        cd = bpy.data.cameras.new(name)
        if ortho:
            cd.type = 'ORTHO'
            cd.ortho_scale = ortho
        else:
            cd.lens = 50
        co = bpy.data.objects.new(name, cd)
        col.objects.link(co)
        co.location = loc
        d = Vector(target) - Vector(loc)
        co.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        return co

    cams = [cam('Cam34', (-2.6, -3.6, 1.45), (0, 0, 0.82)), cam('CamSide', (-4, 0, 0.9), (0, 0, 0.9), ortho=2.4)]
    tmp = Path(tempfile.mkdtemp())

    def shot(camobj, frame):
        scene.camera = camobj
        scene.frame_set(frame)
        fp = tmp / 'shot.png'
        scene.render.filepath = str(fp)
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(str(fp))
        arr = np.empty(W_ * H_ * 4, dtype=np.float32)
        img.pixels.foreach_get(arr)
        bpy.data.images.remove(img)
        return arr.reshape(H_, W_, 4)

    def save_sheet(rows, path):
        sheet = np.concatenate([np.concatenate(r, axis=1) for r in rows], axis=0)
        h, w = sheet.shape[:2]
        im = bpy.data.images.new('sheet', w, h, alpha=True)
        im.pixels.foreach_set(sheet.ravel())
        im.filepath_raw = str(path)
        im.file_format = 'PNG'
        im.save()
        bpy.data.images.remove(im)

    # Rest pose turnaround
    arm_obj.animation_data.action = None
    for pb in arm_obj.pose.bones:
        pb.rotation_quaternion = Quaternion()
        pb.location = Vector()
    turn = []
    for ang in (0, 90, 180, 270):
        arm_obj.rotation_euler = (0, 0, math.radians(ang))
        turn.append(shot(cams[0], 0))
    arm_obj.rotation_euler = (0, 0, 0)
    save_sheet([turn], PREVIEW_DIR / '_TPose.png')

    for name, frames, loop, fn in ACTIONS:
        if ONLY and name not in ONLY:
            continue
        act = BAKED[name]
        arm_obj.animation_data.action = act
        if arm_obj.animation_data.action_slot is None and len(act.slots):
            arm_obj.animation_data.action_slot = act.slots[0]
        n = min(8, frames + 1)
        picks = sorted({round(i * frames / (n - 1 if not loop else n)) for i in range(n)})
        rows = [[shot(c, fr) for fr in picks] for c in cams]
        save_sheet(rows, PREVIEW_DIR / f'{name}.png')
        print(f'  preview {name}: frames {picks}')
    arm_obj.animation_data.action = BAKED['Idle']


if DO_PREVIEWS:
    print('Rendering previews')
    render_previews()

print('Done')
