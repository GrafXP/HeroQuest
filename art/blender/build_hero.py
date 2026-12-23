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
  ... -- --draft --only Great1,Axe2   preview clips quickly without exporting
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

sys.path.insert(0, str(Path(__file__).resolve().parent))
import arsenal  # noqa: E402  weapon meshes, for the previews

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
DO_PREVIEWS = '--previews' in ARGS
ONLY = set(ARGS[ARGS.index('--only') + 1].split(',')) if '--only' in ARGS else None
DRAFT = '--draft' in ARGS   # bake and preview only the --only clips, export nothing

ROOT = Path(__file__).resolve().parents[2]
OUT_GLB = ROOT / 'assets' / 'characters' / 'hero' / 'hero.glb'
if '--out' in ARGS:
    OUT_GLB = Path(ARGS[ARGS.index('--out') + 1])      # to compare a build with the one in the game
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
for part in ('Eyes', 'Lashes'):
    bone(part, (0, -.13, 1.561), (0, -.13, 1.595), 'Head')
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
PALETTE = {  # sRGB. Separate edge and recess colours keep the motifs legible at play distance.
    'Skin': (1.0, .757, .555), 'Blush': (.82, .398, .291), 'Ink': (.107, .058, .108),
    'Iris': (.073, .628, .558), 'EyeWhite': (1, .98, .907),
    'Hair': (.47, .202, .125), 'Chestnut': (.299, .102, .09), 'Copper': (.657, .309, .147),
    'Tunic': (.057, .58, .592), 'Teal': (.049, .36, .453), 'Lining': (.58, .911, .825),
    'Pants': (.21, .233, .306), 'Linen': (1, .88, .65),
    'Leather': (.554, .258, .135), 'Boots': (.285, .128, .119), 'Hide': (.748, .388, .18),
    'Scarf': (.94, .175, .143), 'Garnet': (.64, .05, .106), 'Coral': (1, .392, .194),
    'Steel': (.563, .769, .873), 'Edge': (.929, 1, 1), 'Fuller': (.135, .385, .565),
    'Gold': (1, .695, .246), 'Brass': (.721, .357, .124), 'Enamel': (.071, .167, .262),
    'Crystal': (.132, .978, .925),
}
METAL = {'Steel': .52, 'Edge': .34, 'Fuller': .38, 'Gold': .52, 'Brass': .6}
ROUGH = {**dict.fromkeys(METAL, .32), 'Enamel': .42, 'Crystal': .22, 'Iris': .3}


def srgb_to_lin(c):
    return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


MATERIALS = {}
for _name, _rgb in PALETTE.items():
    m = bpy.data.materials.new(_name)
    lin = srgb_to_lin(_rgb)
    m.diffuse_color = (*lin, 1.0)
    if bpy.app.version < (5, 0, 0):
        m.use_nodes = True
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
# Torso and equipment
# ----------------------------------------------------------------------------
body = MeshBuilder('HeroBody')
HIP, HW = {'Hips': 1}, {'Head': 1}
TAU = 2 * math.pi


def spine_w(p):
    return chain_weights(p.z, SPINE_KNOTS)


def loft(mb, rows, mats, weights, segs=24, offset=(0, 0, 0), shape=None, caps=True):
    """Horizontal cross sections (height, half width, depth[, fore/aft offset]).
    Unlike a tube, changing the centre never tilts the section. Also used for
    turned parts with undercuts, such as the rim and boss of the shield.
    """
    rings = []
    for i, (z, rx, ry, *dy) in enumerate(rows):
        ring = []
        for j in range(segs):
            a = TAU * j / segs
            p = Vector((rx * math.sin(a), (dy[0] if dy else 0) - ry * math.cos(a), z))
            if shape:
                p = shape(p, a, i)
            p += Vector(offset)
            ring.append(mb.vert(p, W(weights, p)))
        rings.append(ring)
    if isinstance(mats, str):
        mats = [mats] * (len(rows) - 1)
    assert len(mats) == len(rows) - 1
    for r, s, mat in zip(rings, rings[1:], mats):
        for j in range(segs):
            mb.face([r[j-1], r[j], s[j], s[j-1]], mat)
    if caps:
        mb.face(rings[0][::-1], mats[0])
        mb.face(rings[-1], mats[-1])


def cabochon(mb, center, normal, radius, weights, gem='Crystal'):
    """Domed jewel, dark seat and raised bezel."""
    n, c = Vector(normal).normalized(), Vector(center)
    profile = [(-.26, .94), (0, 1), (.2, .93), (.24, .77), (.23, .66), (.52, .45)]
    tube(mb, [(c + n * (h * radius), r * radius, r * radius, weights) for h, r in profile],
         ['Brass', 'Gold', 'Gold', 'Enamel', gem], segs=10, ref=(0, 1, 0) if abs(n.z) > .8 else (0, 0, 1))


torso = [(.88, .154, .119), (.966, .157, .116), (1.017, .15, .112),
         (1.045, .164, .123), (1.066, .155, .114), (1.11, .153, .111, -.003),
         (1.18, .176, .124, -.007), (1.26, .194, .133, -.008),
         (1.317, .193, .116), (1.355, .16, .103), (1.385, .112, .085)]
loft(body, torso, 'Tunic', spine_w)


def skirt_w(p):
    follow = .91 * smoothstep(.97, .747, p.z)
    left = smoothstep(-.065, .065, p.x)
    return {'Hips': 1 - follow, 'LeftUpperLeg': follow * left, 'RightUpperLeg': follow * (1 - left)}


def hem(p, a, i):
    # Shorter over the knees, pointed in front and longer behind.
    k = max(0, 1 - max(0, i - 4) * .5)
    p.z += k * (.031 * abs(math.sin(2 * a)) - .059 * max(0, -math.cos(a)) ** 3
                - .045 * max(0, math.cos(a)) ** 8)
    p.y += .009 * math.sin(6 * a) * k
    return p


loft(body, [(.785, .217, .181), (.8, .216, .179), (.81, .214, .177), (.834, .21, .173),
            (.842, .21, .172), (.912, .193, .15), (.984, .164, .123)],
     ['Teal', 'Gold', 'Teal', 'Lining', 'Tunic', 'Tunic'], skirt_w, 32, shape=hem, caps=False)
# Deep inner facing visible during jumps.
loft(body, [(.938, .166, .121), (.85, .192, .157), (.786, .216, .18)],
     'Teal', skirt_w, 32, shape=lambda p, a, i: hem(p, a, 6 - i * 2), caps=False)

# Wide sash, flared leather belt and framed buckle.
loft(body, [(.939, .177, .14), (.963, .181, .143), (1.011, .161, .12),
            (1.029, .161, .121)], 'Garnet', HIP)
loft(body, [(.945, .183, .146), (.951, .187, .149), (.998, .178, .139), (1.006, .174, .133)],
     ['Boots', 'Leather', 'Hide'], HIP)
for depth, width, height, mat in [(.15, .099, .069, 'Brass'), (.155, .091, .063, 'Gold'),
                                  (.161, .069, .04, 'Boots')]:
    box(body, (0, -depth, .977), (width, .01, height), mat, HIP)
box(body, (.023, -.168, .977), (.049, .01, .01), 'Gold', HIP)
for sx in (-1, 1):
    box(body, (.09 * sx, -.124, .977), (.023, .02, .069), 'Boots', HIP,
        rot=Matrix.Rotation(.48 * sx, 3, 'Z'))
    # Rounded, gusseted pouches on the back of the belt.
    c = Vector((.119 * sx, .116, .948))
    r = Matrix.Rotation(-sx * .58, 3, 'Z')
    def pouch(p, angle, i):
        return r @ Vector((p.x, p.y, p.z - .12 * sx * p.x))
    loft(body, [(-.067, .049, .025), (-.054, .064, .04), (.035, .063, .04),
                (.05, .05, .032)], ['Boots', 'Leather', 'Boots'], HIP, 12, c, pouch)
    loft(body, [(-.009, .06, .045), (-.004, .067, .047), (.036, .067, .047),
                (.058, .056, .032)], ['Brass', 'Hide', 'Leather'], HIP, 12, c, pouch)
    box(body, c + r @ Vector((0, .044, -.009)), (.022, .014, .065), 'Boots', HIP, r)
    cabochon(body, c + r @ Vector((0, .053, -.015)), r @ Vector((0, 1, 0)), .011, HIP, 'Gold')

# A fitted baldric follows the same cross sections and spine weights as the cloth.
for sign in (-1, 1):
    path = []
    for z, rx, ry, *dy in torso[1:-1]:
        x = .68 * (z - 1.18)
        y = (dy[0] if dy else 0) + sign * (ry * math.sqrt(1 - (x/rx)**2) + .008)
        path.append(((x, y, z), .029, .011, spine_w))
    tube(body, path, 'Leather', 8, ref=(1, 0, -.68))
    for (x, y, z), *_ in path[4:6]:
        box(body, (x, y + .009 * sign, z), (.06, .016, .013), 'Gold', spine_w,
            Matrix.Rotation(.59, 3, 'Y'))

# Scarf folds cross at the front, with a rosette on the sword side.
loft(body, [(1.35, .062, .06), (1.43, .062, .061), (1.51, .064, .063)], 'Skin', spine_w, 16)
collar_w = {'UpperChest': .68, 'Neck': .32}
for layer in range(3):
    def fold(p, a, i):
        p.z -= (.067 - .021 * layer) * max(0, math.cos(a)) ** 3
        p.z += (.018 if layer % 2 == 0 else -.02) * math.sin(a)
        return p
    z, r = 1.362 + layer * .033, .154 - layer * .014
    loft(body, [(z - .032, r - .034, r - .028), (z - .009, r, r), (z + .014, r, r + .003),
                (z + .024, r - .016, r - .012), (z + .032, .065, .066)],
         ['Garnet', 'Scarf', 'Coral' if layer == 2 else 'Scarf', 'Garnet'], collar_w, shape=fold)
cabochon(body, (-.098, -.106, 1.352), (-.57, -.82, 0), .038, collar_w)
ellipsoid(body, (0, .113, 1.391), (.081, .046, .056), 'Garnet', collar_w)

# Two tapered, bias-cut tails with narrow woven stripes. Each transition spans
# several rings so the cloth stays curved as the spring chain bends.
for sx, length in ((1, .442), (-1, .304)):
    rows = []
    for t in (0, .19, .38, .57, .75, .81, .84, .88, .92, 1):
        z = 1.408 - length * t
        w = chain_weights(z, [('Scarf3', 1.11), ('Scarf2', 1.235), ('Scarf1', 1.346), ('UpperChest', 1.41)])
        x = sx * (.024 + .081 * t + .022 * math.sin(t * 4))
        half = (.052 if sx == 1 else .039) * (.8 + .25 * math.sin(t * 3))
        rows.append(((x, .135 + .072 * math.sin(t * 1.64) + sx * .014, z), half, .011, w))
    rings = tube(body, rows, ['Scarf', 'Scarf', 'Scarf', 'Scarf', 'Garnet', 'Gold', 'Garnet', 'Coral', 'Scarf'],
                 segs=8, ref=(1, 0, 0))
    # Twin gold lozenges woven into each spring-driven tail. Follow the same
    # weights and curve as the fabric so the embroidery stays on the cloth.
    for t, size in ((.54,.021),(.68,.011)):
        def stitch(dx,dt):
            u = t + dt / length
            z = 1.408 - length*u
            x = sx*(.024+.081*u+.022*math.sin(4*u))
            y = .149+.072*math.sin(u*1.64)+sx*.014
            w = chain_weights(z,[('Scarf3',1.11),('Scarf2',1.235),('Scarf1',1.346),('UpperChest',1.41)])
            return body.vert((x+dx,y,z),w)
        top, right, bottom, left, mid = [stitch(x*size,h*size) for x,h in
            ((0,-1.45),(1,0),(0,1.45),(-1,0),(0,0))]
        body.face([top,right,bottom,mid],'Gold')
        body.face([top,mid,bottom,left],'Linen')
    for ring in rings[-6:]:
        for v in ring:
            body.v[v].z -= sx * .62 * (body.v[v].x - rows[-1][0][0])

# Head
# ----------------------------------------------------------------------------
# Jaw, cheek, brow and temple profiles. Flatten the front slightly for the eyes.
def face_shape(p, a, i):
    if math.cos(a) > 0:
        p.y -= .016 * math.sin(a) ** 2 * math.cos(a)
    return p


loft(body, [(1.447, .023, .039, -.054), (1.46, .054, .073, -.037),
            (1.485, .086, .096, -.027), (1.524, .113, .118, -.016),
            (1.555, .125, .127, -.013), (1.591, .13, .13, -.011),
            (1.625, .129, .131, -.01), (1.666, .118, .116, -.006),
            (1.703, .093, .086), (1.724, .041, .047)], 'Skin', HW, 32, shape=face_shape)
for sx in (-1, 1):
    ellipsoid(body, (sx * .125, -.001, 1.552), (.024, .029, .04), 'Skin', HW)
    ellipsoid(body, (sx * .134, -.021, 1.552), (.013, .011, .023), 'Blush', HW, 10, 6)
    if sx == 1:
        loop_tube(body, [(.14 + .014 * math.cos(TAU * i / 12), -.013, 1.506 + .02 * math.sin(TAU * i / 12))
                         for i in range(12)], .004, .004, 'Gold', HW, 6, (0, 1, 0))

    eye = Vector((sx * .053, -.131, 1.564))
    rot = Matrix.Rotation(sx * .36, 3, 'Z')
    def feature(dx, depth, dz, radii, mat):
        ellipsoid(body, eye + rot @ Vector((dx * sx, -depth, dz)), radii, mat, {'Eyes': 1}, 16, 10, rot=rot)
    feature(0, 0, 0, (.035, .009, .024), 'EyeWhite')
    feature(-.003, .006, .001, (.018, .006, .024), 'Ink')
    feature(-.003, .009, -.003, (.015, .005, .019), 'Iris')
    feature(-.003, .012, .002, (.009, .004, .016), 'Ink')
    feature(-.003 - sx * .006, .016, .01, (.0056, .002, .006), 'EyeWhite')
    feature(.003, .014, -.013, (.0028, .0015, .0025), 'EyeWhite')
    for curve, mat in [
        ([(-.034, .007, .007, .001), (-.018, .011, .019, .004), (0, .013, .023, .005),
          (.019, .009, .022, .005), (.038, .004, .013, .001)], 'Ink'),
        ([(-.032, .006, .039, .004), (-.013, .005, .045, .007), (.014, .005, .05, .006),
          (.038, .002, .043, .001)], 'Chestnut')]:
        weights = {'Lashes': 1} if mat == 'Ink' else HW
        tube(body, [(eye + rot @ Vector((sx * x, -d, z)), r, r * .7, weights) for x, d, z, r in curve], mat, 7)
    for x, y, z in ((.063, -.12, 1.531), (.074, -.113, 1.535), (.081, -.107, 1.528)):
        ellipsoid(body, (sx * x, y, z), (.003, .0025, .0025), 'Blush', HW, 6, 4)

loft(body, [(1.523, .009, .008, -.133), (1.531, .013, .012, -.137),
            (1.54, .009, .009, -.138), (1.566, .006, .006, -.134)], 'Skin', HW, 10)
tube(body, [((x, y, z), r, r, HW) for x, y, z, r in
            [(-.026, -.124, 1.499, .001), (-.009, -.128, 1.495, .0024),
             (.009, -.128, 1.495, .0024), (.026, -.125, 1.501, .001)]], 'Ink', 7)

# Radial hairline and swept, overlapping locks. The roots merge into the cap,
# while the silhouette breaks up over the temples, crown and nape.
def hairline(p, a, i):
    p.z += (.096 * math.cos(a) + .018 * math.sin(3 * a)) * max(0, 1 - i / 3)
    return p


loft(body, [(1.553, .13, .137), (1.597, .149, .155), (1.652, .15, .163),
            (1.704, .126, .136), (1.74, .081, .094), (1.755, .031, .04)],
     ['Chestnut', 'Chestnut', 'Hair', 'Hair', 'Hair'], HW, 32, shape=hairline)


def lock(root, arch, end, width, thick, ref=(1, 0, 0), colour='Hair'):
    a, b, c = map(Vector, (root, arch, end))
    rings = []
    for t, k in ((0, .55), (.29, 1), (.56, .89), (.81, .45)):
        p = a * (1-t)**2 + b * (2*t*(1-t)) + c * t*t
        rings.append((p, width*k, thick*k, HW))
    tube(body, rings, colour, 7, ref=ref, tip=(c, HW))


for j in range(15):
    a = (j - 7) * TAU / 15 + .08
    def radial(r, z, bend=0):
        return (r * math.sin(a + bend), -r * math.cos(a + bend), z)
    z = 1.528 + .096 * math.cos(a) + .018 * math.sin(j * 9)
    lock(radial(.064, 1.731, -.36), radial(.179, 1.714), radial(.158 + .012 * (j%3), z, .23),
         .049, .029, (math.cos(a), math.sin(a), 0), 'Hair' if j%4 else 'Copper')
    if math.cos(a) < .25:
        lock(radial(.119, 1.644), radial(.157, 1.549), radial(.137 + .016 * (j%2), z - .027, .33),
             .044, .022, (math.cos(a), math.sin(a), 0), 'Chestnut' if j%3 else 'Hair')
for sx in (-1, 1):
    lock((sx*.08, -.066, 1.688), (sx*.142, -.11, 1.607), (sx*.103, -.093, 1.52),
         .035, .022, (0, 1, 0), 'Chestnut')
lock((-.072, -.067, 1.705), (-.049, -.191, 1.701), (.066, -.161, 1.596), .062, .031)
lock((-.088, -.063, 1.701), (-.13, -.151, 1.642), (-.075, -.138, 1.581), .039, .024)
lock((-.063, -.083, 1.703), (-.037, -.181, 1.675), (-.003, -.157, 1.587), .034, .023)
lock((-.06, .033, 1.72), (.001, -.009, 1.805), (.098, .005, 1.769), .042, .028, (0, 1, 0))
lock((-.047, .043, 1.718), (-.054, .061, 1.784), (-.116, .067, 1.763), .032, .023, (0, 1, 0))

# Sleeves, pauldron, vambraces and gloves
# ----------------------------------------------------------------------------
for side, sx in (('Left', 1), ('Right', -1)):
    ua, la, hand, shoulder = (side + part for part in ('UpperArm', 'LowerArm', 'Hand', 'Shoulder'))
    y, z = .005, 1.345

    def arm_w(p):
        x = abs(p.x)
        if x < .22:
            t = smoothstep(.115, .22, x)
            return {shoulder: .55 * (1-t), ua: .45 + .55 * t}
        t = smoothstep(.365, .463, x)
        return {ua: 1-t, la: t}

    def sleeve(rows, mats, weight=arm_w):
        tube(body, [((sx*x, y, z), r, r*.97, weight) for x, r in rows], mats, 16)

    sleeve([(.112, .052), (.156, .076), (.211, .08), (.26, .069), (.294, .072),
            (.302, .073), (.326, .069), (.332, .067)],
           ['Tunic', 'Tunic', 'Tunic', 'Tunic', 'Gold', 'Teal', 'Lining'])
    sleeve([(.31, .055), (.357, .057), (.397, .049), (.415, .05), (.434, .049), (.47, .056),
            (.537, .052), (.601, .045), (.655, .04)], 'Skin')
    # One articulated spaulder and an armband on the opposite sleeve.
    if sx == 1:
        sleeve([(.129, .065), (.154, .088), (.18, .095), (.227, .092), (.238, .093),
                (.246, .086), (.263, .083), (.269, .083), (.277, .077)],
               ['Boots', 'Brass', 'Enamel', 'Gold', 'Brass', 'Teal', 'Gold', 'Boots'])
        cabochon(body, (.195, -.086, z), (0, -1, 0), .023, arm_w)
        cabochon(body, (.195, .096, z), (0, 1, 0), .023, arm_w)
    else:
        sleeve([(.211, .081), (.22, .082), (.242, .079), (.249, .075)], ['Garnet', 'Scarf', 'Gold'])

    sleeve([(.455, .055), (.466, .064), (.48, .064), (.486, .062), (.562, .055),
            (.571, .057), (.59, .054), (.606, .052), (.625, .055), (.642, .053), (.655, .046)],
           ['Boots', 'Hide', 'Brass', 'Leather', 'Boots', 'Hide', 'Leather', 'Boots', 'Gold', 'Boots'], {la: 1})
    for x in (.506, .548):
        cabochon(body, (sx*x, y, z+.056), (0, 0, 1), .009, {la: 1}, 'Gold')

    # Four curled fingers, palm and opposing thumb wrap around the grip axis.
    glove = {hand: 1}
    ellipsoid(body, (sx*.677, y, z+.012), (.053, .05, .046), 'Boots', glove, 14, 8)
    for j in range(4):
        fy = y + (j - 1.5)*.022
        length = .738 - .004*abs(j-1)
        tube(body, [((sx*x, fy, z+h), r, .012, glove) for x, h, r in
                    [(.695, .023, .019), (length-.01, .013, .02), (length, -.014, .017),
                     (length-.014, -.033, .016), (.698, -.031, .012)]],
             ['Leather', 'Leather', 'Boots', 'Boots'], 8, ref=(0, 0, 1))
    tube(body, [((sx*x, y+d, z+h), r, r*.85, glove) for x, d, h, r in
                [(.655, -.022, 0, .024), (.679, -.041, -.017, .022), (.697, -.026, -.04, .019),
                 (.704, -.004, -.042, .014)]], 'Leather', 10)


# Breeches, turned-down boots and articulated soles
# ----------------------------------------------------------------------------
for side, sx in (('Left', 1), ('Right', -1)):
    ul, ll, foot, toes = (side + part for part in ('UpperLeg', 'LowerLeg', 'Foot', 'Toes'))
    center = (.092 * sx, 0, 0)

    def leg_w(p):
        t = smoothstep(.427, .547, p.z)
        return {ul: t, ll: 1-t}

    def foot_w(p):
        t = smoothstep(-.085, -.13, p.y)
        return {foot: 1-t, toes: t}

    loft(body, [(.358, .067, .065), (.412, .066, .068), (.446, .074, .072, -.005),
                (.466, .068, .066, -.007), (.49, .065, .072, -.01), (.52, .069, .071, -.01),
                (.55, .074, .077, -.008), (.568, .071, .076, -.006), (.664, .081, .091),
                (.766, .088, .104), (.873, .089, .105), (.936, .079, .096)], 'Pants', leg_w, 16, center)
    loft(body, [(.087, .054, .065, .006), (.145, .059, .066, .007), (.18, .058, .062, .008),
                (.224, .055, .058, .011), (.31, .071, .073, .01), (.376, .076, .074),
                (.42, .074, .071)], 'Boots', {ll: 1}, 16, center)
    loft(body, [(.34, .077, .08, .007), (.351, .081, .083, .006), (.397, .083, .082),
                (.412, .086, .084), (.423, .08, .078)], ['Brass', 'Leather', 'Hide', 'Linen'],
         {ll: 1}, 16, center, shape=lambda p, a, i: p + Vector((0, 0, .025*math.cos(a))))
    for z, r in ((.152, .068), (.308, .078)):
        loft(body, [(z-.014, r, r, .009), (z+.008, r, r, .009), (z+.014, r-.002, r, .009)],
             ['Leather', 'Hide'], {ll: 1}, 16, center)
        box(body, (sx*(.092+r), .01, z), (.01, .035, .029), 'Gold', {ll: 1})
    loft(body, [(.004, .064, .124, -.05), (.014, .071, .128, -.05), (.034, .071, .128, -.05),
                (.04, .07, .127, -.05), (.067, .067, .123, -.05), (.087, .063, .11, -.043),
                (.096, .061, .084, -.023), (.124, .058, .063, .002), (.151, .056, .058, .007)],
         ['Ink', 'Boots', 'Hide', 'Leather', 'Leather', 'Boots', 'Boots', 'Boots'], foot_w, 20, center)
    loft(body, [(.041, .061, .052, -.13), (.068, .059, .052, -.13), (.085, .049, .04, -.126),
                (.092, .033, .024, -.121)], ['Boots', 'Leather', 'Hide'], foot_w, 16, center)

# ----------------------------------------------------------------------------
# Sword and shield
# ----------------------------------------------------------------------------
blade = MeshBuilder('HeroSword')
SW = {'WeaponR': 1}
G = Vector((-.695, .005, 1.345))


def hilt(profile, mats, sides=12):
    tube(blade, [(G + Vector((0, -d, 0)), r, r, SW) for d, r in profile], mats, sides)


hilt([(-.17, .012), (-.153, .033), (-.136, .039), (-.117, .024), (-.104, .022),
      (-.096, .018), (.068, .018), (.076, .024), (.085, .026)],
     ['Gold', 'Brass', 'Gold', 'Enamel', 'Gold', 'Boots', 'Brass', 'Gold'], 8)
for i in range(8):
    d = -.091 + i*.02
    hilt([(d, .018), (d+.005, .02), (d+.011, .019)], ['Leather', 'Hide'])

# A double bevel, recessed blue fuller and a raised central inlay. The blade
# broadens immediately beyond the guard, then narrows into the point.
sections = [(.099, .043, .014), (.174, .065, .015), (.213, .05, .014),
            (.62, .04, .011), (.739, .033, .008), (.832, .001, .001)]
for sx in (-1, 1):
    prev = None
    for d, width, depth in sections:
        ring = [blade.vert(G + Vector((sx*depth*x, -d, width*z)), SW) for z, x in
                [(-1, 0), (-.72, .64), (-.28, 1), (-.07, .87), (.07, .87), (.28, 1), (.72, .64), (1, 0)]]
        if prev:
            for j, mat in enumerate(['Edge', 'Steel', 'Fuller', 'Crystal', 'Fuller', 'Steel', 'Edge']):
                quad = [prev[j], prev[j+1], ring[j+1], ring[j]]
                blade.face(quad if sx > 0 else quad[::-1], mat)
        prev = ring
    cabochon(blade, G + Vector((sx*.033, .14, 0)), (sx, 0, 0), .016, SW)
    # Upswept quillons and a short gilded socket.
    tube(blade, [(G + Vector((0, -d, sx*z)), thick, width, SW) for z, d, thick, width in
                 [(.017, .095, .021, .031), (.069, .101, .019, .023),
                  (.102, .118, .017, .024), (.118, .134, .014, .018),
                  (.133, .156, .004, .003)]], ['Brass', 'Gold', 'Brass', 'Gold'], 6, ref=(1, 0, 0))
    for sign in (-1, 1):
        pyramid(blade, G + Vector((sx*.017, -.10, sign*.028)), (.009, 0, 0),
                (0, .019, .017 * sign), G + Vector((sx*.01, -.181, sign*.033)), 'Gold', SW)
    cabochon(blade, G + Vector((sx*.022, -.102, 0)), (sx, 0, 0), .044, SW)
    # Twin gilt fins framing the gemstone and etched chevrons on both faces.
    for sign in (-1, 1):
        tube(blade, [(G+Vector((sx*x,-d,sign*z)),w,w*.65,SW) for d,x,z,w in
              [(.105,.021,.026,.008),(.151,.019,.043,.006),(.192,.013,.028,.002)]],
             ['Gold','Brass'],6)
        for d in (.287,.328,.369):
            tube(blade, [(G+Vector((sx*.014,-d,sign*.021)),.002,.002,SW),
                         (G+Vector((sx*.014,-d-.024,0)),.003,.003,SW)], 'Gold',5)
    for d, size in ((.205, .013), (.244, .008), (.273, .004)):
        box(blade, G + Vector((sx*.012, -d, 0)), (.004, size*1.6, size*1.6), 'Gold', SW,
            Matrix.Rotation(math.pi/4, 3, 'X'))
hilt([(.072, .025), (.104, .047), (.131, .038), (.165, .016)], ['Gold', 'Enamel', 'Brass'], 8)

shield = MeshBuilder('HeroShield')
SHW = {'ShieldL': 1}
S = Vector((.53, .005, 1.40))


def shield_part(profile, mats, sides=40):
    loft(shield, [(h, r, r) for r, h in profile], mats, SHW, sides, S)


# Dished buckler with a rolled rim and leather straps across its back.
shield_part([(.204, .023), (.231, .015), (.25, .016), (.262, .026), (.262, .051),
             (.253, .063), (.239, .067), (.228, .059), (.214, .06), (.203, .065),
             (.156, .074), (.096, .081), (.052, .084)],
            ['Leather', 'Brass', 'Gold', 'Enamel', 'Gold', 'Gold', 'Brass', 'Teal', 'Gold',
             'Enamel', 'Enamel', 'Enamel'])
for dx in (-.066, .066):
    box(shield, S + Vector((dx, 0, .017)), (.039, .306, .022), 'Boots', SHW)
    for sign in (-1, 1):
        cabochon(shield, S + Vector((dx, sign*.129, .004)), (0, 0, -1), .013, SHW, 'Gold')

# Compass rose. The halves have different colours to suggest folded metal
# even when the shield falls entirely into shadow.
for j in range(16):
    a = j * TAU / 16
    rot = Matrix.Rotation(a, 3, 'Z')
    def compass(x, y, z):
        return S + rot @ Vector((x, y, z))
    cabochon(shield, compass(0, .223, .061), (0, 0, 1), .009, SHW, 'Gold')
    if j % 2:
        box(shield, compass(0, .166, .073), (.023, .023, .008), 'Gold', SHW,
            Matrix.Rotation(a+math.pi/4, 3, 'Z'))
        continue
    major = j % 4 == 0
    length, width = (.203, .041) if major else (.143, .027)
    center = shield.vert(compass(0, .055, .106), SHW)
    tip = shield.vert(compass(0, length, .069 if major else .08), SHW)
    for sign, mat in ((-1, 'Linen' if major else 'Gold'), (1, 'Gold' if major else 'Brass')):
        side = shield.vert(compass(sign*width, .058, .086), SHW)
        shield.face([center, tip, side] if sign == -1 else [center, side, tip], mat)
        bottom = shield.vert(compass(sign*width, .056, .078), SHW)
        shield.face([side, tip, bottom] if sign == -1 else [side, bottom, tip], 'Brass')
shield_part([(.079, .083), (.076, .1), (.066, .111), (.054, .111)], ['Brass', 'Gold', 'Enamel'], 16)
cabochon(shield, S + Vector((0, 0, .113)), (0, 0, 1), .05, SHW)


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
MESH_OBJECTS = [finalize(body), finalize(blade), finalize(shield)]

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
    FOOT_POINTS += [(f'{_s}Foot', Vector((_x, .074, .004)), 0.0), (f'{_s}Foot', Vector((_x, -.10, .004)), 0.0),
                    (f'{_s}Toes', Vector((_x, -.174, .004)), 0.0)]
BODY_POINTS = [('Head', Vector((0, -0.012, 1.60)), .17), ('UpperChest', Vector((0, 0, 1.31)), .14),
               ('Chest', Vector((0, 0, 1.2)), 0.13), ('Hips', Vector((0, 0, 0.93)), 0.14)]
BODY_POINTS.extend(('ShieldL', S + Vector((.25*math.cos(a), .25*math.sin(a), .04)), .022)
                   for a in (i * TAU/16 for i in range(16)))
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


def plant(p, s, x, forward, height=0, pitch=0, turn=0):
    """Ankle targets in metres. Positive pitch rolls up onto the ball of the boot."""
    p.update({f'foot{s}.x': x, f'foot{s}.forward': forward, f'foot{s}.height': height,
              f'foot{s}.pitch': pitch, f'foot{s}.turn': turn})
    return p


def solve_feet(p, q, loc, D, H):
    """Bake a two-link IK solve in armature space. Keep the sole pivots planted
    under pelvis sway and twist, and lower the hips if the stride needs it.
    """
    targets = []
    start_z = loc.z
    for s, side in (('L', 'Left'), ('R', 'Right')):
        key = f'foot{s}.'
        upper, lower, foot = [side + name for name in ('UpperLeg', 'LowerLeg', 'Foot')]
        thigh = REST_HEAD[lower] - REST_HEAD[upper]
        shin = REST_HEAD[foot] - REST_HEAD[lower]
        yaw = Quaternion(AXES['Z'], math.radians(p[key+'turn']))
        pitch = math.radians(p[key+'pitch'])
        tilt = Quaternion(AXES['X'], pitch)
        lift = max(0, p[key+'height'])
        wall = min(1,max(0,p.get(key+'wall',0)))
        pivot = Vector((0, -.12, -.06)) if pitch >= 0 else Vector((0, .064, -.081))
        goal = Vector((p[key+'x'], -p[key+'forward'], .081 + lift)) + (1-wall)*(yaw @ (pivot - tilt @ pivot))
        v = goal - H[upper]
        reach = thigh.length + shin.length - .001
        loc.z = min(loc.z, start_z + v.z + math.sqrt(max(0, reach**2 - v.x**2 - v.y**2)))
        targets.append((side, upper, lower, foot, thigh, shin, goal, yaw, tilt, pitch, lift, wall))
    _, hips = fk(q, loc)
    for side, upper, lower, foot, thigh, shin, goal, yaw, tilt, pitch, lift, wall in targets:
        delta = goal - hips[upper]
        axis = delta.normalized()
        pole = yaw @ Vector((0, -1, 0))
        # Match the real-time pole when inspecting the action off the wall.
        pole.x += (1 if side == 'Left' else -1) * wall*1.12
        hinge = axis.cross(pole).normalized()
        bend = hinge.cross(axis)
        along = (thigh.length_squared + delta.length_squared - shin.length_squared) / (2 * delta.length)
        knee = axis * along + bend * math.sqrt(max(0, thigh.length_squared - along**2))

        def align(rest, posed):
            src = frame_rot(rest.normalized(), Vector((-1, 0, 0)))
            return (frame_rot(posed.normalized(), hinge) @ src.transposed()).to_quaternion()

        thigh_q, shin_q = align(thigh, knee), align(shin, delta - knee)
        q[upper] = D['Hips'].inverted() @ thigh_q
        q[lower] = thigh_q.inverted() @ shin_q
        q[foot] = shin_q.inverted() @ yaw @ tilt
        q[side+'Toes'] = Quaternion(AXES['X'], -min(.53,max(0,pitch)) * (1-smoothstep(.01,.155,lift))
                                      * (1-smoothstep(.96,1.22,pitch)))


def solve_hands(p, q, loc):
    """Two-bone arm IK for poses with wrist targets (handL/handR .x .forward .height).
    .w blends from the FK arm (0) to the IK arm (1). .out/.back/.down steer the elbow."""
    D, H = fk(q, loc)
    for s, side, sx in (('L', 'Left', 1), ('R', 'Right', -1)):
        key = f'hand{s}.'
        weight = min(1.0, p.get(key + 'w', 1.0))
        if key + 'x' not in p or weight <= 1e-4:
            continue
        ua, la, hand = side + 'UpperArm', side + 'LowerArm', side + 'Hand'
        upper, lower = REST_HEAD[la] - REST_HEAD[ua], REST_HEAD[hand] - REST_HEAD[la]
        a, b = upper.length, lower.length
        shoulder = H[ua]
        target = Vector((p[key + 'x'], -p[key + 'forward'], p[key + 'height']))
        pole = Vector((sx * p.get(key + 'out', 1.0), p.get(key + 'back', .3), -p.get(key + 'down', .8)))
        delta = target - shoulder
        d = max(.05, min(delta.length, a + b - 1e-3))
        axis = delta.normalized()
        bend = pole - axis * pole.dot(axis)
        if bend.length < 1e-5:
            bend = axis.orthogonal()
        bend.normalize()
        along = (a * a + d * d - b * b) / (2 * d)
        elbow = shoulder + axis * along + bend * math.sqrt(max(0.0, a * a - along * along))
        u = (elbow - shoulder).normalized()
        w = (shoulder + axis * d - elbow).normalized()
        hinge = bend.cross(axis).normalized()
        rest_dir = upper.normalized()
        rest = frame_rot(rest_dir, rest_dir.cross(Vector((0, -1, 0))).normalized()).transposed()
        d_ua = (frame_rot(u, hinge) @ rest).to_quaternion()
        d_la = (frame_rot(w, hinge) @ rest).to_quaternion()
        ik_ua = D[side + 'Shoulder'].inverted() @ d_ua
        ik_la = d_ua.inverted() @ d_la
        for b_name, ik in ((ua, ik_ua), (la, ik_la)):
            if q[b_name].dot(ik) < 0:
                ik.negate()
            q[b_name] = q[b_name].slerp(ik, weight)


FIST = {'L': Vector((.05, 0, 0)), 'R': Vector((-.05, 0, 0))}   # wrist to the middle of the fist, rest pose
GRIP_ERROR = {}   # clip: worst distance between a fist and the haft it should hold
CLIP = ''


def haft_axes(yaw, pitch, edge):
    """Direction of a weapon and of its leading edge in world axes (see held())."""
    y, p, r = map(math.radians, (yaw, pitch, edge))
    b = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    up = Vector((-math.sin(y) * math.sin(p), math.cos(y) * math.sin(p), math.cos(p)))
    return b, up.cross(b) * math.cos(r) + up * math.sin(r)


def fist_rot(s, along, fingers):
    """Hand rotation with the haft running `along` through the fist and the fingers pointing `fingers`."""
    rest = frame_rot(Vector((0, -1, 0)), Vector((1 if s == 'L' else -1, 0, 0)))
    return frame_rot(along, fingers) @ rest.transposed()


def natural_fingers(along, forearm):
    """For round hafts: turn the fist so the wrist bends least."""
    ref = forearm + Vector((0, 0, -.45))
    f = ref - along * ref.dot(along)
    return f.normalized() if f.length > 1e-4 else along.orthogonal().normalized()


def reach_fist(p, q, D, H, s, fist, along, fingers, weight, share, over):
    """Bend one arm so its fist closes around a haft at `fist`."""
    side, sx = ('Left', 1) if s == 'L' else ('Right', -1)
    ua, la, hand = side + 'UpperArm', side + 'LowerArm', side + 'Hand'
    a, b = (REST_HEAD[la] - REST_HEAD[ua]).length, (REST_HEAD[hand] - REST_HEAD[la]).length
    shoulder, chest = H[ua], D['UpperChest']
    if fingers is None:
        fingers = natural_fingers(along, (fist - shoulder).normalized())
    R = fist_rot(s, along, fingers)
    delta = fist - R @ FIST[s] - shoulder
    d = max(.09, min(delta.length, a + b - 1e-3))
    axis = delta.normalized()
    key = f'arm{s}.'
    low = Vector((sx * p.get(key + 'out', 1.0), p.get(key + 'back', .3), -.8))
    high = Vector((sx * .8, -.75, .55))        # reaching over the shoulder
    pole = chest @ low.lerp(high, over)
    bend = pole - axis * pole.dot(axis)
    bend = (bend if bend.length > 1e-5 else axis.orthogonal()).normalized()
    along_ = (a * a + d * d - b * b) / (2 * d)
    elbow = axis * along_ + bend * math.sqrt(max(0.0, a * a - along_ * along_))
    hinge = bend.cross(axis).normalized()
    rest_dir = Vector((sx, 0, 0))
    rest = frame_rot(rest_dir, rest_dir.cross(Vector((0, -1, 0))).normalized()).transposed()
    d_ua = (frame_rot(elbow.normalized(), hinge) @ rest).to_quaternion()
    d_la = (frame_rot((axis * d - elbow).normalized(), hinge) @ rest).to_quaternion()
    wrist = d_la.inverted() @ R.to_quaternion()
    # Give the forearm part of the wrist's twist so the cuff does not wring.
    if wrist.w < 0:
        wrist.negate()
    twist = 2 * math.atan2(wrist.x, wrist.w)
    roll = Quaternion(AXES['X'], twist * share)
    ik = {ua: D[side + 'Shoulder'].inverted() @ d_ua, la: d_ua.inverted() @ d_la @ roll, hand: roll.inverted() @ wrist}
    for name, turn in ik.items():
        if q[name].dot(turn) < 0:
            turn.negate()
        q[name] = q[name].slerp(turn, weight)
    if weight > .99:
        error = (shoulder + axis * d + R @ FIST[s] - fist).length
        if error > GRIP_ERROR.get(CLIP, (0,))[0]:
            GRIP_ERROR[CLIP] = (error, s)


def solve_weapon(p, q, loc):
    """Both arms for the wpn.* and bow.* poses: fists placed from the upper chest, weapon aimed in the world."""
    D, H = fk(q, loc)
    chest, origin = D['UpperChest'], H['UpperChest']
    weight = min(1.0, max(0.0, g(p, 'wpn.w')))
    if weight > 1e-4:
        fist = origin + chest @ Vector((p['wpn.x'], -p['wpn.fwd'], p['wpn.up']))
        pitch = p['wpn.pitch']
        tip = min(1.0, max(0.0, g(p, 'wpn.tip')))
        if tip > 1e-4:   # drive the point (or the axe head) down to a height above the floor
            drop = max(-1.0, min(1.0, (g(p, 'wpn.tipz') - fist.z) / max(.2, g(p, 'wpn.len'))))
            pitch += (math.degrees(math.asin(drop)) - pitch) * tip
        along, edge = haft_axes(p['wpn.yaw'], pitch, p['wpn.edge'])
        round_ = g(p, 'wpn.auto') > .5
        reach_fist(p, q, D, H, 'R', fist, along, None if round_ else edge, weight, p.get('wpn.share', .6), g(p, 'wpn.elbow'))
        left = min(1.0, max(0.0, g(p, 'wpn.lw')))
        if left > 1e-4:
            reach_fist(p, q, D, H, 'L', fist + along * p['wpn.left'], along, None, left * weight, .6, 0)
    weight = min(1.0, max(0.0, g(p, 'bow.w')))
    if weight > 1e-4:
        fist = origin + chest @ Vector((p['bow.x'], -p['bow.fwd'], p['bow.up']))
        forward, side_ = haft_axes(p['bow.yaw'], p['bow.pitch'], 0)
        limb = side_.cross(forward) * -1
        limb = Quaternion(forward, math.radians(p['bow.cant'])) @ limb
        reach_fist(p, q, D, H, 'L', fist, limb, forward, weight, .6, g(p, 'bow.elbow'))
        right = min(1.0, max(0.0, g(p, 'bow.rw')))
        if right > 1e-4:
            nock = fist - forward * (.12 + .43 * g(p, 'bow.draw'))
            reach_fist(p, q, D, H, 'R', nock, limb, forward, right * weight, .6, 0)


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
    wpn.*, bow.*  weapons other than the sword, see held(), bow() and solve_weapon()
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
    if 'footL.x' in p:
        solve_feet(p, q, loc, D, H)
    if 'handL.x' in p or 'handR.x' in p:
        solve_hands(p, q, loc)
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
    if ground > 1e-4 and 'footL.x' not in p:
        low = lowest(D, H, FOOT_POINTS)
        body_w = max(0.0, min(1.0, g(p, 'hips.body')))
        if body_w > 1e-4:
            low += body_w * (min(low, lowest(D, H, BODY_POINTS)) - low)
        loc.z -= ground * low
    if g(p, 'armR.tip') > 1e-4:
        reach_ground(q, loc, g(p, 'armR.tip'), g(p, 'armR.tipz'))
    if g(p, 'wpn.w') > 1e-4 or g(p, 'bow.w') > 1e-4:
        solve_weapon(p, q, loc)
    return q, loc


BLADE_LENGTH = .832  # grip to point, matches the blade sections and PlayerAnimator.BladeTip


def reach_ground(q, loc, weight, height):
    """Tilt the sword wrist so the blade point reaches `height` above the floor,
    keeping the blade's heading. Runs after grounding, so planted feet stay put."""
    grip_rest = REST_HEAD['WeaponR']
    for _ in range(3):  # the grip sits ahead of the wrist pivot, so converge in a few passes
        D, H = fk(q, loc)
        hand = D['RightHand']
        grip = H['RightHand'] + hand @ (grip_rest - REST_HEAD['RightHand'])
        blade = hand @ Vector((0, -1, 0))
        heading = Vector((blade.x, blade.y, 0))
        if heading.length < 1e-4:
            heading = D['Chest'] @ Vector((0, -1, 0))
            heading.z = 0
        heading.normalize()
        drop = max(-1.0, min(1.0, (height - grip.z) / BLADE_LENGTH))
        want = (heading * math.sqrt(1 - drop * drop) + Vector((0, 0, drop))).normalized()
        want = blade.lerp(want, min(1.0, weight)).normalized()
        q['RightHand'] = D['RightLowerArm'].inverted() @ blade.rotation_difference(want) @ hand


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



ACTIONS = []


def action(name, frames, loop=False):
    def deco(fn):
        ACTIONS.append((name, frames, loop, fn))
        return fn
    return deco


# ----------------------------------------------------------------------------
# Base poses
# ----------------------------------------------------------------------------
def sword(yaw, pitch, roll=0.0, aim=1.0):
    return {'armR.aim': aim, 'armR.byaw': yaw, 'armR.bpitch': pitch, 'armR.broll': roll}


# A light stagger, sword to the outside, weight mostly over the back leg.
STAND = P({
    'hips.ground': 1, 'hips.yaw': -9, 'spine.yaw': 5, 'chest.yaw': 11,
    'spine.pitch': 4, 'chest.pitch': -2, 'neck.pitch': -3, 'head.yaw': -7,
    'spine.side': 3, 'head.side': -3, 'shL.fwd': 4, 'shR.fwd': -5,
    'armL.twist': 23, 'armL.down': 69, 'armL.fwd': -4, 'armL.elbow': 38, 'armL.fa': 15,
    'armR.twist': -7, 'armR.down': 68, 'armR.fwd': 1, 'armR.elbow': 32,
    'legL.out': 6, 'legL.fwd': 15, 'legL.knee': 19, 'legL.turn': 6,
    'legR.out': 7, 'legR.fwd': -2, 'legR.knee': 13, 'legR.turn': 21,
}, sword(-50, -37, 34))

GUARD = P(STAND, {
    'hips.yaw': -16, 'spine.yaw': 6, 'chest.yaw': 6, 'head.yaw': 4,
    'spine.pitch': 8, 'chest.pitch': 1, 'head.pitch': -5, 'spine.side': -3,
    'armR.down': 65, 'armR.fwd': 19, 'armR.elbow': 58, 'armR.twist': 10, 'shR.fwd': 4,
    'armL.down': 64, 'armL.fwd': 18, 'armL.elbow': 63, 'armL.twist': 42, 'armL.fa': 9,
}, sword(-19, 18, 15))

BLOCK = P(GUARD, {
    'hips.yaw': -13, 'spine.yaw': 3, 'chest.yaw': 3, 'neck.yaw': 6, 'head.yaw': 2,
    'spine.pitch': 12, 'chest.pitch': 4, 'neck.pitch': -7, 'head.pitch': -6,
    'shL.fwd': 15, 'armL.twist': 85, 'armL.down': 73, 'armL.fwd': 61,
    'armL.sweep': -5, 'armL.elbow': 86, 'armL.fa': -37,
    'armR.down': 64, 'armR.fwd': 1, 'armR.elbow': 56, 'armR.sweep': 5,
}, sword(-28, 11, 20))


def stance(p, drop, shift, advance, left, right):
    p.update({'hips.z': -drop, 'hips.x': shift, 'hips.y': -advance})
    plant(p, 'L', *left)
    return plant(p, 'R', *right)


REST_L, REST_R = (.165, .135, 0, 0, 7), (-.176, -.165, 0, 0, -25)
BRACE_L, BRACE_R = (.174, .245, 0, 0, 7), (-.22, -.252, 0, 0, -29)


@action('Idle', 90, loop=True)
def idle(f):
    ph = TAU * f / 90
    breath = math.sin(ph) + .16 * math.sin(2*ph - .3)
    lag = math.sin(ph - .72)
    sway = math.cos(ph - .25)
    p = stance(P(STAND), .046 - .006 * breath, -.026 + .012*sway, -.018, REST_L, REST_R)
    return add(p, {
        'spine.side': -1.6*sway, 'chest.pitch': -1.8*breath, 'uchest.pitch': -.9*lag,
        'shR.up': 2.7*breath, 'shL.up': 2.1*lag, 'armL.elbow': 2.5*lag,
        'armR.elbow': 3*lag, 'armR.bpitch': 3.5*math.sin(ph - 1.2), 'armR.byaw': 2*sway,
        'head.yaw': 5*math.sin(ph+.8), 'head.pitch': 1.4*lag, 'chest.yaw': 2*lag,
    })


# Foot paths use the same reference speeds as PlayerController. During support
# the boot moves exactly opposite the capsule. Only the swing phase is splined.
# (cycle frames, m/s, landing distance, support frames, heel, push-off,
#  swing keys as fractions of recovery time, forward position, lift, pitch)
GAITS = {
    'Walk': (32, 1.35, .328, 18, -11, 36, [
        (.18, -.474, .083, 49), (.46, -.143, .129, 32), (.69, .208, .079, 5), (.89, .366, .029, -14)]),
    'Run': (20, 4.4, .326, 5.5, -6, 49, [
        (.15, -.709, .306, 64), (.36, -.588, .455, 69), (.58, -.053, .351, 46),
        (.77, .395, .187, 9), (.9, .452, .078, -8)]),
    'Sprint': (16, 6.8, .362, 3.85, 2, 54, [
        (.15, -.791, .376, 65), (.36, -.633, .544, 76), (.56, -.068, .432, 55),
        (.75, .441, .28, 18), (.89, .485, .12, -5)]),
    'BlockWalk': (32, 1.35, .335, 18, -5, 30, [
        (.2, -.48, .071, 38), (.47, -.133, .093, 26), (.76, .27, .062, 2), (.9, .356, .031, -6)]),
    # Against a block. Pulling plays its steps backwards, so the toes come down first.
    'Push': (36, 1.0, .10, 19, -1, 42, [
        (.18, -.55, .062, 44), (.46, -.32, .092, 30), (.72, -.03, .066, 9), (.9, .105, .026, 0)]),
    'Pull': (36, 1.0, .36, 19, -9, 20, [
        (.18, -.29, .055, 20), (.46, -.02, .085, 12), (.72, .29, .06, 0), (.9, .385, .026, -9)]),
}


def stride(p, gait, f):
    length, speed, contact, support, heel, push, recovery = GAITS[gait]
    def step(t, forward, lift, pitch):
        return (t, {'forward': forward, 'lift': lift, 'pitch': pitch})
    keys = [step(0, contact, 0, heel), step(.22*support, contact-.22*support*speed/FPS, 0, 0),
            step(.62*support, contact-.62*support*speed/FPS, 0, 0),
            step(support, contact-support*speed/FPS, 0, push)]
    keys.extend(step(support + (length-support)*t, *v) for t, *v in recovery)
    for s, sign in (('L', 1), ('R', -1)):
        t = (f + (0 if s == 'L' else length/2)) % length
        foot = sample(keys, t, loop=True, length=length)
        if t <= support:
            foot['forward'] = contact-t*speed/FPS
            foot['lift'] = 0
            foot['pitch'] = heel*(1-smoothstep(0, .22*support, t)) + push*smoothstep(.62*support, support, t)
        width, turn = GAIT_STANCE.get(gait, (.083, 4))
        plant(p, s, width*sign, foot['forward'], foot['lift'], foot['pitch'], turn*sign)
    return p


# Half the distance between the boots and the toe-out angle of each gait.
GAIT_STANCE = {'Push': (.14, 8), 'Pull': (.16, 9), 'Walk': (.103, 4), 'BlockWalk': (.162, 9), 'Strafe': (.15, 8), 'Sneak': (.155, 10)}


@action('Walk', 32, loop=True)
def walk(f):
    a = TAU*f/32
    c, lift = math.cos(a-.19), math.sin(a)
    p = P(STAND, {'hips.x': .036*lift, 'hips.z': -.059-.021*math.sin(2*a+.45),
                  'hips.yaw': -7*math.cos(a), 'spine.yaw': 7*c, 'chest.yaw': 8*c, 'head.yaw': -7*c,
                  'spine.pitch': 5, 'spine.side': -2.2*lift, 'head.side': 2*lift, 'head.pitch': -1.4,
                  'armR.fwd': 19*c, 'armR.elbow': 31+7*c, 'armL.fwd': -17*c,
                  'armL.elbow': 34-6*c, 'shR.fwd': 5*c, 'shL.fwd': -4*c},
          sword(-49-7*lift, -37+8*math.cos(a-.6), 32))
    return stride(p, 'Walk', f)


def running(f, fast):
    gait = 'Sprint' if fast else 'Run'
    a = TAU*f/GAITS[gait][0]
    c, s = math.cos(a-.24), math.sin(a)
    compress = math.cos(2*a-1.25)
    lean = 26 if fast else 15
    p = P(STAND, {
        'hips.x': .021*s, 'hips.z': -.067 - (.067 if fast else .053)*compress,
        'hips.yaw': -11*math.cos(a), 'spine.yaw': 12*c, 'chest.yaw': (13 if fast else 10)*c,
        'spine.pitch': lean*.7 + 2*compress, 'chest.pitch': lean*.3 + 2*math.sin(2*a-1.2),
        'neck.pitch': -.52*lean, 'head.pitch': -.43*lean-2*compress, 'head.yaw': -10*c,
        'spine.side': -3.5*s, 'head.side': 3*s,
        'armL.twist': 20, 'armL.down': 63, 'armL.fwd': -14-(43 if fast else 32)*c,
        'armL.elbow': 78-17*math.cos(a-.54), 'armL.fa': 2, 'shL.fwd': -8*c,
        # Share the reverse grip with the forearm. A wrist near 180 degrees
        # can otherwise flip during the engine's rest-relative gait blend.
        'armR.twist': -4, 'armR.fa': -92, 'armR.down': 65, 'armR.fwd': (-24 if fast else -10)+27*c,
        'armR.elbow': (37 if fast else 49)+14*math.cos(a-.56), 'shR.fwd': 7*c,
    }, sword(-138+8*s, (-39 if fast else -43) + 7*math.cos(a-.8), 77-8*c))
    return stride(p, gait, f)


@action('Run', 20, loop=True)
def run(f):
    return running(f, False)


@action('Sprint', 16, loop=True)
def sprint(f):
    return running(f, True)


# Roll, jump and landing
# ----------------------------------------------------------------------------
CROUCH = P(STAND, {
    'hips.yaw': -5, 'spine.pitch': 21, 'chest.pitch': 10, 'neck.pitch': -9, 'head.pitch': -8,
    'legL.fwd': 50, 'legL.knee': 78, 'legR.fwd': 30, 'legR.knee': 84, 'legR.ankle': 30, 'legR.toe': -27,
    'armL.down': 56, 'armL.fwd': 23, 'armL.elbow': 44, 'armR.fwd': 11, 'armR.elbow': 45,
}, sword(-62, -15, 41))


@action('Roll', 24)
def roll(f):
    # Lead with the shoulder, draw the knees in at different times, then open
    # the leading leg before the feet take over from the rounded back.
    tuck = P(CROUCH, {
        'hips.body': 1, 'hips.yaw': -7, 'hips.side': 9, 'spine.pitch': 38, 'chest.pitch': 27,
        'uchest.pitch': 11, 'spine.yaw': -6, 'chest.yaw': 8, 'neck.pitch': 26, 'head.pitch': 24,
        'legL.fwd': 104, 'legL.knee': 136, 'legL.lock': 0, 'legL.ankle': 14,
        'legR.fwd': 89, 'legR.knee': 131, 'legR.lock': 0, 'legR.ankle': 18, 'legR.toe': 0,
        'armL.twist': 21, 'armL.down': 69, 'armL.fwd': 42, 'armL.elbow': 95, 'armL.fa': -17,
        'armR.twist': -8, 'armR.down': 51, 'armR.fwd': 37, 'armR.elbow': 84,
    }, sword(-89, -3, 75))
    dive = P(tuck, {'hips.pitch': 52, 'hips.z': .045, 'spine.pitch': 23, 'chest.pitch': 14,
                    'legL.fwd': 46, 'legL.knee': 67, 'legR.fwd': 5, 'legR.knee': 44,
                    'armL.fwd': 72, 'armR.fwd': 64, 'armR.elbow': 38})
    catch = P(CROUCH, {'hips.pitch': 360, 'hips.body': 1, 'legL.fwd': 72, 'legL.knee': 103,
                       'legR.fwd': 49, 'legR.knee': 114, 'legR.ankle': 42, 'legR.toe': -38,
                       'spine.pitch': 31, 'head.pitch': -11, 'armR.down': 47, 'armL.fwd': 42,
                       'armR.fa': -46, 'hips.side': 5, 'hips.x': .042, 'shL.up': 6},
              sword(-82, -6, 60))
    push = P(CROUCH, hips__pitch=360, hips__x=.041, legL__fwd=53, legL__knee=78,
             legR__fwd=17, legR__knee=74, spine__pitch=23, neck__pitch=-16,
             armR__fa=-37, armR__fwd=-5, armR__byaw=-93, armL__fwd=33)
    return sample([(0, STAND, 'linear'), (2, CROUCH), (4, dive), (7, P(tuck, hips__pitch=122)),
                   (10, P(tuck, hips__pitch=209, hips__side=6)), (12, P(tuck, hips__pitch=277, legL__fwd=98, legR__fwd=82)),
                   (14, P(tuck, hips__pitch=312, legL__fwd=91, legR__fwd=75)),
                   (16, P(catch, hips__pitch=339)), (18, catch), (21, push),
                   (24, P(STAND, hips__pitch=360))], f)


AIR = P(STAND, {
    'hips.ground': 0, 'hips.yaw': -12, 'spine.pitch': 8, 'chest.pitch': -5, 'chest.yaw': 16,
    'head.pitch': -6, 'head.yaw': -9, 'legL.fwd': 63, 'legL.knee': 81, 'legL.lock': 0,
    'legL.ankle': 21, 'legR.fwd': -18, 'legR.knee': 58, 'legR.lock': 0, 'legR.ankle': 20,
    'armL.down': 54, 'armL.fwd': -23, 'armL.elbow': 54, 'armR.down': 48,
    'armR.fwd': 49, 'armR.elbow': 44, 'shR.fwd': 9, 'shR.up': 8,
}, sword(-32, 19, 23))
FALL = P(AIR, {
    'hips.yaw': -4, 'spine.pitch': 9, 'chest.pitch': 1, 'head.pitch': 8, 'head.yaw': -4,
    'legL.fwd': 24, 'legL.knee': 34, 'legR.fwd': -11, 'legR.knee': 43,
    'armL.down': 21, 'armL.fwd': -18, 'armL.elbow': 32, 'armL.twist': -6, 'armL.fa': -16,
    'armR.down': 24, 'armR.fwd': 24, 'armR.elbow': 26, 'shR.up': 1,
}, sword(-73, -6, 53))


@action('JumpStart', 8)
def jump_start(f):
    push = P(AIR, {'legL.fwd': 21, 'legL.knee': 29, 'legR.fwd': -24, 'legR.knee': 7,
                   'legR.ankle': 36, 'spine.pitch': -1, 'armR.fwd': 25, 'armR.elbow': 33,
                   'armL.fwd': -36}, sword(-50, -19, 41))
    return sample([(0, P(CROUCH, armL__fwd=-22, armR__fwd=-15, legL__knee=59, legR__knee=62), 'smooth'),
                   (3, push), (5, P(AIR, legL__fwd=72, armR__fwd=59, armR__bpitch=28)), (8, AIR)], f)


@action('JumpAir', 24, loop=True)
def jump_air(f):
    a = TAU*f/24
    s, c = math.sin(a), math.sin(a-.72)
    return add(P(AIR), {'legL.fwd': 8*s, 'legL.knee': 8*c, 'legR.knee': 9*s, 'legR.fwd': -7*c,
                        'armL.down': -6*s, 'armR.fwd': 6*c, 'armR.bpitch': 9*s, 'chest.pitch': 3*c})


@action('Fall', 20, loop=True)
def fall(f):
    a = TAU*f/20
    s, c = math.sin(a), math.cos(a)
    return add(P(FALL), {'legL.fwd': 8*s, 'legL.knee': 6*c, 'legR.fwd': -11*s, 'legR.knee': -8*c,
                         'armL.down': 7*c, 'armR.down': -8*s, 'armR.bpitch': 8*c,
                         'chest.yaw': 4*c, 'head.yaw': -3*c, 'spine.side': 4*s})


@action('Land', 14)
def land(f):
    # Catch on the forefoot, absorb through knees and spine, then lift the head first.
    contact = stance(P(FALL, armL__down=43, armR__down=44), .057, .01, .012, REST_L, (-.176,-.165,.03,27,-25))
    low = stance(P(CROUCH, spine__pitch=26, chest__pitch=16, armR__down=43, armL__down=42,
                   armR__byaw=-83, armR__bpitch=-10), .29, .018, -.048, REST_L, REST_R)
    settle = P(low, head__pitch=9, chest__pitch=20, hips__z=-.267, armL__fwd=8, armR__fwd=-15)
    return sample([(0, contact, 'linear'), (3, low), (5, settle), (9, stance(P(GUARD, head__pitch=-12),
                   .116, -.01, -.028, REST_L, REST_R)), (14, idle(0))], f)


# ----------------------------------------------------------------------------
# Combat
# ----------------------------------------------------------------------------
# The controller moves the capsule by the same smoothstep distances. Subtract
# that travel during support so the foot stays on the ground as the hips pass it.
LEFT_STEP = (.164, .33, 0, 0, 12)
RIGHT_TRAIL = (-.197, -.344, 0, 26, -13)
RIGHT_STEP = (-.17, .307, 0, 0, -10)
LEFT_TRAIL = (.164, -.25, 0, 24, 12)


def slash(hips, torso, lean, bank, sweep, down, elbow, blade_yaw, pitch, roll):
    """Separate the pelvis, shoulder line and edge. Keep the eyes on the opponent."""
    return P(GUARD, {
        'hips.yaw': hips, 'spine.yaw': (torso-hips)*.55, 'chest.yaw': (torso-hips)*.45,
        'neck.yaw': -torso*.39, 'head.yaw': -torso*.52, 'head.side': -bank*.68,
        'spine.pitch': lean*.65, 'chest.pitch': lean*.35, 'spine.side': bank,
        'neck.pitch': -lean*.38, 'head.pitch': 3-lean*.41,
        'armR.twist': 0, 'armR.down': down, 'armR.fwd': 0, 'armR.sweep': sweep,
        'armR.elbow': elbow, 'armR.fa': -62, 'shR.fwd': 11, 'shR.up': 4,
        'armL.fwd': -26, 'armL.sweep': 20, 'armL.down': 54, 'armL.elbow': 55,
        'armL.twist': 18, 'shL.fwd': -9,
    }, sword(blade_yaw, pitch, roll))


# These are also the exact first keys of the next swings. The rear heel
# stays raised so the next step starts with a push off the ball of the boot.
CROSS = stance(P(slash(24, 55, 23, 7, -111, 19, 24, 61, -23, 60),
                 armR__fa=-38, armL__fwd=-38, armL__elbow=71, shR__up=-4),
               .202, .075, .104, LEFT_STEP, RIGHT_TRAIL)
OPEN = stance(P(slash(-16, -42, 9, -8, -2, 5, 26, -74, 43, 80),
                shR__fwd=-7, shR__up=9, armL__fwd=31, armL__twist=49, armL__sweep=0, shL__fwd=9),
              .133, -.066, .074, LEFT_TRAIL, RIGHT_STEP)


def opener(f, entry):
    # The moving cut starts with the running reverse carry. The low cut
    # scoops up from below the guard. Both arrive at CROSS on frame 12.
    low, run_in = entry == 'low', entry == 'run'
    start = crouch_idle(0) if low else run(10) if run_in else idle(0)
    wind = P(slash(-24, -56, 8, -10, 7, 10, 57, -104, 46, 52),
             armL__fwd=42, armL__sweep=-7, armL__twist=54, shL__fwd=11,
             shR__fwd=-13, shR__up=9, armR__fa=-74)
    launch = P(slash(3, -24, 14, -8, -23, 6, 27, -74, 35, 58),
               armL__fwd=18, armL__twist=36, armL__sweep=2, shR__up=10)
    contact = slash(19, 17, 19, 1, -66, 8, 11, -12, 18, 61)
    follow = P(slash(27, 46, 25, 6, -97, 15, 11, 39, -7, 61), armL__fwd=-37, armR__fa=-46)
    if low:
        wind = P(wind, spine__pitch=21, chest__pitch=9, neck__pitch=-12, head__pitch=-11,
                 armR__down=39, armR__elbow=38, armR__bpitch=-23, armR__byaw=-110, shR__up=-8)
        launch = P(launch, spine__pitch=16, armR__down=32, armR__bpitch=-8, shR__up=-7)
        contact = P(contact, armR__down=17, armR__bpitch=27, armR__broll=107, shR__up=-2)
        follow = P(follow, armR__down=8, armR__bpitch=15, armR__broll=89)
    elif run_in:
        wind = P(wind, spine__pitch=15, head__pitch=-7, armR__down=31, armR__elbow=39,
                 armR__byaw=-119, armR__bpitch=-9, armR__fa=-93, shR__up=-2)
        launch = P(launch, spine__pitch=15, armR__down=15, armR__bpitch=7, armR__broll=87)
        contact = P(contact, spine__pitch=17, armR__down=10, armR__bpitch=22, armR__broll=83)
    p = sample([
        (0, start),
        (4, stance(wind, .407 if low else .144, -.077, .013 if run_in else -.056,
                   (.12, .072, .112, 21, 4), (-.18, -.257, 0, 2, -21))),
        (6, stance(launch, .315 if low else .118, -.021, .018,
                   (.154, .368, .063, -5, 8), (-.19, -.42, 0, 26, -17))),
        (8, stance(contact, .18 if low else .154, .036, .073,
                   LEFT_STEP, (-.207, -.485, .043, 42, -10))),
        (10, stance(follow, .214, .071, .122, LEFT_STEP, (-.21, -.396, .047, 38, -10))),
        (12, CROSS),
        (14, P(CROSS, armR__elbow=42, armR__bpitch=-35, armR__fa=-36, chest__pitch=10,
               hips__z=-.19, head__pitch=-15, armL__fwd=-29, shL__up=4)),
        (18, stance(P(GUARD, armR__sweep=-42, armR__byaw=19, armR__bpitch=-19,
                      armR__down=43, armR__elbow=42, armR__fa=-8, spine__pitch=11, shR__up=-4),
                    .112, .039, .058, LEFT_STEP, (-.206, -.274, .071, 20, -22))),
        (22, stance(P(GUARD), .1, .021, .02, LEFT_STEP, BRACE_R)),
    ], f)
    travel = .44*smoothstep(2, 9, f)
    if f <= 6 and not run_in:
        p['footR.forward'] = start['footR.forward']-travel
    if run_in and f <= 6:
        # Brake on the right leg before reaching with the left.
        plant(p, 'R', -.116-.012*f, .326 - .55*(1-(1-f/6)**2) - travel,
              0, -6*(1-smoothstep(0, 2, f))+33*smoothstep(3, 6, f), -4-2*f)
    if f >= 7:
        plant(p, 'L', .164, .33+.44-travel, 0, -6*(1-smoothstep(7, 8, f)), 12)
    return p


@action('Attack1', 22)
def attack1(f):
    return opener(f, 'stand')


@action('RunAttack', 22)
def run_attack(f):
    return opener(f, 'run')


@action('CrouchAttack', 22)
def crouch_attack(f):
    return opener(f, 'low')


@action('Attack2', 22)
def attack2(f):
    # Sink into the first cut, reverse the edge, and lift diagonally through
    # the target. The pelvis has already turned back when the blade comes out.
    wind = P(slash(15, 59, 26, 10, -114, 28, 49, 70, -43, 103), armL__fwd=-39, shR__up=-6)
    release = P(slash(-8, 26, 19, 7, -101, 32, 21, 49, -21, 121), shR__up=-6, armR__fa=-86)
    contact = P(slash(-19, 2, 12, 1, -64, 17, 11, 7, 16, 118), armL__fwd=2, armR__fa=-87)
    follow = P(slash(-22, -32, 6, -7, -22, 7, 12, -43, 39, 108),
               armL__fwd=22, armL__sweep=0, armL__twist=36, shR__up=8, shR__fwd=0, armR__fa=-82)
    p = sample([
        (0, CROSS),
        (4, stance(wind, .228, .092, .055, LEFT_STEP, (-.18, -.211, .148, 43, -6))),
        (7, stance(release, .163, .029, .018, LEFT_STEP, (-.158, .252, .102, 14, -7))),
        (9, stance(contact, .113, -.033, .049, LEFT_STEP, RIGHT_STEP)),
        (11, stance(follow, .143, -.068, .084, LEFT_TRAIL, RIGHT_STEP)),
        (14, OPEN),
        (16, P(OPEN, armR__elbow=43, shR__up=12, armR__bpitch=39, hips__z=-.147, chest__pitch=6)),
        (20, stance(P(GUARD, armR__byaw=-48, armR__bpitch=21, armR__fa=-19),
                    .099, -.039, .036, (.176, -.108, .091, 18, 11), RIGHT_STEP)),
        (22, stance(P(GUARD), .1, -.015, .021, (.179, -.16, 0, 0, 12), RIGHT_STEP)),
    ], f)
    travel = .58*smoothstep(2, 11, f)
    if f <= 14:
        plant(p, 'L', .164, .33-travel, 0, 24*smoothstep(7, 11, f), 12)
    if f >= 9:
        plant(p, 'R', -.17, .307+.58-travel, 0, -6*(1-smoothstep(9, 10, f)), -10)
    return p


def overhead(p):
    return P(p, {
        'hips.yaw': -13, 'spine.yaw': -10, 'chest.yaw': -9, 'head.yaw': 19, 'neck.yaw': 10,
        'spine.pitch': -8, 'chest.pitch': -9, 'head.pitch': 13, 'neck.pitch': 6, 'spine.side': -7,
        'armR.twist': -7, 'armR.down': 77, 'armR.fwd': 147, 'armR.sweep': -8, 'armR.elbow': 59,
        'armR.fa': 50, 'shR.up': 17, 'shR.fwd': 4, 'armL.down': 68, 'armL.fwd': 45,
        'armL.elbow': 60, 'armL.twist': 54, 'shL.fwd': 13,
    }, sword(9, 136, 9))


def chop(p, lean, reach, pitch):
    return P(p, {
        'hips.yaw': 8, 'spine.yaw': 4, 'chest.yaw': 5, 'head.yaw': -9, 'neck.yaw': -5,
        'head.pitch': -lean*.35, 'neck.pitch': -lean*.3, 'spine.pitch': lean*.65,
        'chest.pitch': lean*.35, 'armR.twist': -3, 'armR.down': 82, 'armR.fa': 55,
        'armR.fwd': reach, 'armR.elbow': 9, 'armR.sweep': -4, 'shR.fwd': 13, 'shR.up': 6,
        'armL.down': 53, 'armL.fwd': -26, 'armL.elbow': 33, 'armL.twist': 16,
        'shL.fwd': -7, 'armL.sweep': 9,
    }, sword(-14, pitch, 4))


@action('Attack3', 30)
def attack3(f):
    # Gather the blade over the shoulder, stamp before the cut, then let
    # the back leg and off arm catch the weight after the edge bottoms out.
    lift = P(overhead(GUARD), armR__fwd=62, armR__down=37, armR__bpitch=78,
             armR__byaw=-46, armR__fa=-14, armR__broll=54, spine__pitch=7, chest__pitch=2)
    peak = stance(overhead(GUARD), .052, -.058, .015, (.16, .143, .208, 37, 5), RIGHT_STEP)
    drive = P(chop(GUARD, 25, 99, 44), armL__fwd=4, shL__up=9, armR__elbow=17)
    impact = stance(P(chop(GUARD, 37, 67, 3), spine__side=4, shR__up=-4, armL__fwd=-41),
                    .256, .067, .13, LEFT_STEP, (-.17, -.413, 0, 38, -10))
    p = sample([
        (0, OPEN),
        (4, stance(lift, .161, -.087, .074, (.175,-.208,.093,42,14), RIGHT_STEP)),
        (8, peak),
        (10, P(peak, armR__bpitch=145, hips__yaw=5, spine__pitch=2, chest__yaw=-16, shR__up=20,
               footL__forward=.411, footL__height=.088, footL__pitch=-8, hips__z=-.092)),
        (11, P(peak, hips__yaw=11, spine__pitch=11, chest__pitch=-2, armR__bpitch=104,
               armR__fwd=133, armR__elbow=38, armL__fwd=25, hips__z=-.134, head__pitch=-6)),
        (12, stance(drive, .163, .015, .08, LEFT_STEP, RIGHT_TRAIL)),
        (14, impact),
        (16, P(impact, armR__elbow=16, armR__fwd=63, head__pitch=1, hips__z=-.284, chest__pitch=15,
               chest__yaw=10, armL__fwd=-32, armL__elbow=55, shL__up=8)),
        (20, P(impact, armR__elbow=24, armR__bpitch=-6, hips__z=-.229, head__pitch=-22, shL__up=-4)),
        (25, stance(P(GUARD, armR__bpitch=-21, armR__fa=24, spine__pitch=17, head__pitch=-13),
                    .127, .046, .06, LEFT_STEP, (-.185,-.302,.093,26,-16))),
        (30, stance(P(GUARD), .1, .021, .02, LEFT_STEP, BRACE_R)),
    ], f)
    travel = .72*smoothstep(4, 14, f)
    if f <= 20:
        plant(p, 'R', -.17, .307-travel, 0, 38*smoothstep(8, 14, f), -10)
    if f >= 11:
        plant(p, 'L', .164, .33+.72-travel, 0, -6*(1-smoothstep(11, 12, f)), 12)
    return p


CHARGE = stance(P(slash(-28, -64, 22, -9, 19, 31, 44, -108, -7, 77),
                  armL__fwd=43, armL__twist=65, armL__elbow=77, armL__sweep=-8, shL__fwd=14,
                  shR__fwd=-13, armR__fa=-81), .214, -.078, -.034, (.093, .149, 0, 0, 7), RIGHT_TRAIL)


@action('ChargeStart', 10)
def charge_start(f):
    # Trace a low arc back across the front instead of fading through the torso.
    return sample([
        (0, CROSS),
        (3, P(CROSS, armR__elbow=57, armR__sweep=-92, armR__byaw=22,
              armR__bpitch=-43, hips__yaw=6, spine__pitch=13, armL__fwd=-10)),
        (6, stance(P(GUARD, armR__byaw=-46, armR__bpitch=-21, armR__fa=-42,
                     armR__down=57, armR__elbow=39, chest__yaw=-12, head__yaw=16),
                   .152, -.024, .028, (.131, .25, .072, 9, 7), RIGHT_TRAIL)),
        (10, charge_loop(0)),
    ], f)


@action('ChargeLoop', 30, loop=True)
def charge_loop(f):
    a = TAU*f/30
    tension = math.sin(a*3)
    return add(P(CHARGE), {'spine.yaw': -5*math.sin(a), 'chest.pitch': 2*math.cos(a),
                           'shR.up': 1.8*tension, 'hips.z': .016*math.cos(a), 'armR.bpitch': 3*tension,
                           'hips.x': -.019*math.sin(a), 'armL.fwd': 4*math.sin(a-.8),
                           'armR.elbow': 4*math.sin(a-.6), 'head.yaw': 4*math.sin(a)})


@action('SpinAttack', 34)
def spin_attack(f):
    # Turn on the ball of the left foot. The right boot tucks in to accelerate
    # the rotation, then reaches out for the brake as the blade overtakes it.
    spin = P(slash(0, 18, 12, 5, -19, 9, 12, -85, 8, 85), armL__down=68, armL__sweep=-7,
             armL__fwd=27, armL__twist=48, armL__elbow=86, armR__fa=-83, shR__fwd=3)
    sweep = P(spin, hips__yaw=172, armR__bpitch=16, spine__side=-5, head__yaw=28)
    stop = P(spin, hips__yaw=351, armR__sweep=-64, armR__bpitch=1, armR__byaw=-23,
             armL__fwd=-14, armL__twist=19, armL__sweep=13, spine__pitch=16, head__yaw=-7)
    p = sample([
        (0, charge_loop(0)),
        (3, stance(P(spin, hips__yaw=-4, armR__sweep=9, armR__bpitch=-5, head__yaw=16),
                   .196, .003, .029, (.09,.115,0,16,0), (-.215,-.31,.073,36,-9))),
        (7, stance(P(spin, hips__yaw=66, head__yaw=23), .113, .016, .04,
                   (.09,.11,0,24,0), (-.155,-.26,.213,45,-9))),
        (11, stance(sweep, .085, .013, .03, (.09,.11,0,28,0), (-.13,-.227,.335,58,-9))),
        (15, stance(P(sweep, hips__yaw=284, armR__bpitch=1, head__yaw=3),
                    .118, .012, .011, (.09,.11,0,23,0), (-.194,-.239,.16,37,-11))),
        (19, stance(stop, .213, -.039, .012, (.09,.11,0,8,0), (-.247,-.211,0,0,-19))),
        (22, stance(P(stop, hips__yaw=381, armR__sweep=-103, armR__byaw=44, armR__bpitch=-12,
                      armL__fwd=-36, armR__fa=-51, spine__pitch=20, head__yaw=-32, neck__yaw=-16),
                    .247, .012, .067, (.12,.196,.078,14,11), (-.247,-.211,0,0,-19))),
        (25, P(CROSS, hips__yaw=384, armR__elbow=47, footR__forward=-.211, footR__pitch=0, footR__x=-.247)),
        (30, stance(P(GUARD, hips__yaw=358, armR__bpitch=-21, armR__byaw=5, armR__sweep=-21),
                    .129, .035, .058, LEFT_STEP, (-.221,-.246,.062,16,-23))),
        (34, stance(P(GUARD, hips__yaw=344), .1, .021, .02, LEFT_STEP, BRACE_R)),
    ], f)
    # The support toe is stationary while the heading and free leg revolve.
    if f <= 19:
        yaw = 360*smoothstep(2, 20, f)
        turn = math.radians(yaw)
        c, s = math.cos(turn), math.sin(turn)
        p['footL.turn'] += yaw
        p['footL.x'] -= .12*s
        p['footL.forward'] += .12*(1-c)
        p['hips.x'] += .09*(1-c)-.17*s
        p['hips.y'] -= .17*(1-c)+.09*s
        x, y = p['footR.x']-.09, p['footR.forward']-.17
        p['footR.x'] = .09+x*c+y*s
        p['footR.forward'] = .17+y*c-x*s
        p['footR.turn'] += yaw
    return p



def airborne(p, left, right, rise=0.0):
    """Air pose with ankle targets lifted off the capsule floor (x, forward, lift, pitch, turn)."""
    p = P(p, {'hips.z': rise})
    plant(p, 'L', *left)
    return plant(p, 'R', *right)


# Frames the controller relies on (PlayerController.JumpHoldFrame / JumpImpactFrame).
JUMP_HOLD, JUMP_IMPACT = 10, 13


@action('JumpAttack', 36)
def jump_attack(f):
    # Wind up overhead in the air, swing through, then hold the pre-impact pose
    # (the game pauses here while falling). On touchdown the boots plant and
    # the point is driven into the floor before the hero rises back to guard.
    raise_blade = airborne(P(overhead(AIR), armR__bpitch=128), (.17, .31, .52, 40, 6), (-.16, -.27, .29, 50, -8), .02)
    swing = airborne(P(chop(AIR, 18, 104, 51), armL__fwd=7, shL__up=10, armR__elbow=18),
                     (.15, .34, .34, 30, 6), (-.16, -.27, .23, 34, -8))
    brace = airborne(P(chop(AIR, 28, 82, 23), head__pitch=-7, armL__fwd=-37, armL__sweep=18),
                     (.15, .34, .068, 8, 6), (-.17, -.29, .158, 37, -8), -.056)
    strike = P(chop(GUARD, 40, 58, -8), {'armR.tip': 1, 'armR.tipz': .015, 'head.pitch': -16, 'spine.side': -3})
    impact = stance(strike, .34, .03, .085, (.15, .37, 0, 0, 8), (-.19, -.4, 0, 30, -10))
    settle = stance(P(strike, chest__pitch=19, head__pitch=-20), .38, .035, .095, (.15, .37, 0, 0, 8), (-.19, -.4, 0, 34, -10))
    hold = stance(P(strike, head__pitch=-8), .31, .02, .08, (.15, .37, 0, 0, 8), (-.19, -.4, 0, 26, -10))
    rise = stance(P(GUARD, armR__bpitch=-15, armR__fa=27, spine__pitch=18, head__pitch=-10),
                  .154, .056, .071, (.15, .37, 0, 0, 8), (-.185, -.262, .092, 22, -16))
    return sample([(0, airborne(P(AIR), (.15, .22, .32, 35, 6), (-.16, -.2, .24, 45, -8))),
                   (4, P(raise_blade, chest__yaw=-17, hips__side=-9)),
                   (6, P(raise_blade, armR__bpitch=143, spine__pitch=-10, shR__up=19, hips__yaw=3)),
                   (8, swing), (JUMP_HOLD, brace),
                   (12, P(impact, hips__z=-.233, armR__fwd=73, armR__bpitch=10, armR__tip=0,
                          spine__pitch=21, footR__height=.047, footR__pitch=37)),
                   (JUMP_IMPACT, impact, 'out'),
                   (16, P(settle, hips__side=7, chest__yaw=14, shL__up=-9, armL__elbow=55)),
                   (22, P(hold, head__pitch=-21, armR__elbow=23, shR__up=3)),
                   (28, rise), (36, stance(P(GUARD), .1, .021, .02, LEFT_STEP, BRACE_R))], f)


@action('BlockIdle', 40, loop=True)
def block_idle(f):
    a = TAU*f/40
    s, c = math.sin(a), math.cos(a)
    p = stance(P(BLOCK), .136-.011*s, .026+.018*c, .046+.015*s, BRACE_L, BRACE_R)
    return add(p, {'chest.pitch': -2*s, 'shL.up': 2.1*s, 'armL.fa': -2*c, 'armL.elbow': 3*c,
                   'hips.yaw': -3*c, 'chest.yaw': 2*c, 'spine.side': 2*s, 'head.side': -2*s,
                   'armR.elbow': 5*s, 'armR.bpitch': 5*math.sin(a-.7), 'head.yaw': -3*c})


@action('BlockWalk', 32, loop=True)
def block_walk(f):
    a = TAU*f/32
    p = P(BLOCK, {'hips.x': .046*math.sin(a+.2), 'hips.z': -.151-.018*math.sin(2*a),
                  'hips.yaw': -8-5*math.cos(a), 'spine.yaw': 5*math.cos(a),
                  'shL.up': 2*math.sin(2*a), 'armR.fwd': 9*math.cos(a), 'spine.side': -4*math.sin(a),
                  'armR.bpitch': 11+6*math.cos(a-.7), 'armL.elbow': 86-4*math.cos(a-.5)})
    return stride(p, 'BlockWalk', f)


@action('BlockBack', 32, loop=True)
def block_back(f):
    p = block_walk(f)
    for s in 'LR':
        p[f'foot{s}.forward'] *= -1
        p[f'foot{s}.pitch'] *= -.45
    return add(p, {'spine.pitch': -3, 'armR.elbow': 9, 'armR.bpitch': 12})


def sidestep(f, direction):
    # A shorter, staggered step keeps the boots apart when the back foot
    # comes in. The shield and gaze stay forward throughout the shuffle.
    a = TAU*f/24
    p = P(BLOCK, hips__x=.041*math.sin(a+.2)+.022*direction, hips__z=-.162-.018*math.sin(2*a),
          spine__side=direction*6, head__side=-direction*5, armR__bpitch=15+6*math.sin(a-.6),
          shL__up=2*math.sin(2*a), armR__sweep=direction*5+5*math.cos(a), armL__elbow=86+4*math.cos(a))
    for s, sign in (('L', 1), ('R', -1)):
        t = (f + (0 if s == 'L' else 12)) % 24
        u = max(0, t-13)/11
        offset = .03*(6.5-t) + .72*smoothstep(0, 1, u)
        plant(p, s, .246*sign + direction*offset, .139*sign, .087*math.sin(math.pi*u)**2, 0, 13*sign)
    return p


@action('BlockLeft', 24, loop=True)
def block_left(f):
    return sidestep(f, 1)


@action('BlockRight', 24, loop=True)
def block_right(f):
    return sidestep(f, -1)


@action('BlockImpact', 12)
def block_impact(f):
    absorb = P(BLOCK, {'spine.pitch': -3, 'chest.pitch': -6, 'head.pitch': 8, 'head.yaw': 9,
                       'armL.elbow': 100, 'armL.fwd': 57, 'armL.fa': -57, 'shL.fwd': 12, 'armR.fwd': -13},
               sword(-55, -9, 35))
    push = P(BLOCK, armL__fwd=69, armL__elbow=75, armR__elbow=49, head__pitch=-2, shL__fwd=21)
    return sample([(0, block_idle(0), 'out'),
                   (2, stance(P(absorb, shL__up=12, chest__yaw=11, head__side=-9),
                              .159, -.014, -.037, BRACE_L, BRACE_R)),
                   (5, stance(P(absorb, chest__pitch=7, spine__side=-9, armR__bpitch=-21, shL__up=6),
                              .22, -.063, -.094, BRACE_L, BRACE_R)),
                   (9, stance(push, .124, .041, .079, BRACE_L, BRACE_R)), (12, block_idle(0))], f)


@action('Hit', 18)
def hit(f):
    recoil = P(STAND, {'spine.pitch': -17, 'chest.pitch': -11, 'neck.pitch': 1, 'head.pitch': -8,
                      'head.yaw': 18, 'chest.yaw': -16, 'armL.down': 46, 'armL.fwd': 28,
                      'armR.down': 42, 'armR.fwd': 30, 'armR.elbow': 44}, sword(-73, -11, 40))
    stagger = P(STAND, {'spine.pitch': 19, 'chest.pitch': 8, 'head.pitch': 15, 'head.yaw': 12,
                        'chest.yaw': -9, 'armL.fwd': 19, 'armR.down': 49}, sword(-68, -31, 26))
    return sample([(0, lock_idle(0)),
                   (2, stance(P(recoil, shR__up=12, shL__up=8, head__pitch=4), .071, -.02, -.064,
                              BRACE_L, (-.2, -.24, .092, 19, -15))),
                   (5, stance(P(recoil, head__pitch=-16, hips__side=-7, armR__elbow=22, shL__up=7),
                              .129, -.083, -.137, (.15,.25,.088,18,8), (-.2,-.38,0,0,-18))),
                   (9, stance(P(stagger, spine__side=-10, armR__bpitch=-24, shL__up=-8),
                              .232, -.066, -.092, (.17,.07,.042,5,9), (-.2, -.38, 0, 0, -18))),
                   (13, stance(P(GUARD, head__pitch=3, armR__bpitch=-12, spine__pitch=16),
                               .16, .021, .018, BRACE_L, (-.2,-.38,0,0,-18))),
                   (16, P(lock_idle(0), footR__height=.058, footR__pitch=17)), (18, lock_idle(0))], f)


# ----------------------------------------------------------------------------
# Lock-on strafing, crouching and chained rolls
# ----------------------------------------------------------------------------
# Speeds must match PlayerController.StrafeAnimSpeed / StrafeSideAnimSpeed / CrouchAnimSpeed.
GAITS['Sneak'] = (30, 1.5, .36, 18, -4, 22, [
    (.2, -.56, .06, 30), (.47, -.2, .09, 20), (.76, .26, .06, 2), (.9, .34, .025, -4)])
STRAFE_SIDE_SPEED = 1.6


@action('LockIdle', 40, loop=True)
def lock_idle(f):
    # Guard stance facing the target: sword up and forward, weight on the balls of the feet.
    a = TAU*f/40
    s, c = math.sin(a), math.cos(a)
    p = stance(P(GUARD), .119-.013*s, .012+.032*c, .023+.02*math.sin(a+.6), BRACE_L, BRACE_R)
    return add(p, {'hips.yaw': -4*c, 'chest.yaw': 3*c, 'chest.pitch': -2*s, 'shR.up': 2*s,
                   'shL.up': 2*c, 'armR.elbow': 5*s, 'armR.byaw': 5*c, 'armL.fwd': 4*math.sin(a-.5),
                   'armR.bpitch': 6*math.sin(a-.7), 'armL.elbow': 3*c, 'head.yaw': -2*c})


def battle_step(f, mx, forward, mode):
    """Travel is independent of the target. Rotate the pelvis into a cross-step,
    keep the gaze level, and let the blade lag a half beat behind the buckler."""
    run, low, block = mode == 'StrafeRun', mode == 'Crouch', mode == 'Block'
    frames, speed = {'StrafeRun': (20, 4.4), 'Crouch': (30, 1.5), 'Strafe': (24, 2.0),
                     'Block': (32, 1.35)}[mode]
    if forward == 0 and not run:
        frames, speed = (24, .9) if block else (20, 1.5) if low else (18, STRAFE_SIDE_SPEED)
    a = TAU * f / frames
    bounce, sway, twist = math.cos(2*a-1.35), math.sin(a+.18), math.cos(a-.2)
    turn = mx * (54 if run else 26) * (-1 if forward < 0 else 1)
    width = (.13 if run else .17) + abs(mx)*(.024 if run else .07)
    drop = .406 if low else .145 if block else .104
    p = P(SNEAK if low else BLOCK if block else GUARD)
    p.update({'hips.x': .034*sway + mx*.027, 'hips.z': -drop-(.041 if run else .016)*bounce,
              'hips.yaw': turn - 6 - 8*twist, 'hips.side': 2.8*sway, 'spine.yaw': 5*twist-turn*.46,
              'chest.yaw': 7*twist-turn*.34, 'neck.yaw': -turn*.12, 'head.yaw': -4*twist-turn*.08,
              'spine.side': mx*(9 if run else 5)-4*sway, 'head.side': sway-5*mx})
    add(p, {'spine.pitch': forward*(7 if run else 3)+1.5*bounce, 'head.pitch': -forward*4-1.5*bounce,
            'shR.fwd': 5*twist, 'shL.fwd': -3*twist, 'shL.up': 2*math.sin(2*a-.7),
            'armR.fwd': (15 if run else 8)*twist, 'armL.fwd': -(10 if run else 6)*twist,
            'armR.elbow': 6*math.cos(a-.7), 'armR.bpitch': 5*math.cos(a-1.1)})
    # Exact constant speed through stance, continuous velocity into toe-off and heel strike.
    support = .22 if run else .49 if mx else .55
    travel = speed*frames/FPS
    for s, sign in (('L', 1), ('R', -1)):
        phase = (f/frames + (0 if sign == 1 else .5)) % 1
        u = max(0, (phase-support)/(1-support))
        stride_pos = travel*(.5*support - phase + smoothstep(0, 1, u))
        lift = math.sin(math.pi*u)**2
        if run:
            # Keep the swing ankle inside the knee's reach at the apex.
            stride_pos *= 1-.225*math.sin(math.pi*u)**.85
        side = width*math.cos(math.radians(turn))*sign + mx*stride_pos
        reach = -width*math.sin(math.radians(turn))*sign + forward*stride_pos
        # A slightly wider recovery lets the passing boot clear the supporting knee.
        heel = smoothstep(.65*support, support, phase)*(1-smoothstep(.22,.88,u))
        pitch = (35 if run else 19)*heel - 5*(1-smoothstep(0,.06,phase)+smoothstep(.84,1,u))
        plant(p, s, side+.036*sign*lift, reach, (.295*math.sin(math.pi*u)**1.4 if run else .095*lift)*(1.15-.3*u),
              pitch if forward >= 0 else 13*lift - 4*math.sin(math.pi*u*2)*lift, turn+sign*7)
    return p


# Compass directions are expressed in character space (+X is anatomical left).
for mode in ('Strafe', 'StrafeRun', 'Crouch', 'Block'):
    for vertical, dy in (('Forward', 1), ('Back', -1), ('', 0)):
        for side, dx in (('Left', 1), ('Right', -1), ('', 0)):
            if not dx and (not dy or mode == 'Block' or (dy > 0 and mode == 'Crouch')):
                continue
            if mode == 'Block' and not dy:
                continue
            length = {'Strafe': 24, 'StrafeRun': 20, 'Crouch': 30, 'Block': 32}[mode]
            if not dy:
                length = {'Strafe': 18, 'StrafeRun': 20, 'Crouch': 20}[mode]
            norm = math.hypot(dx, dy)
            action(mode+vertical+side, length, loop=True)(
                lambda f, x=dx/norm, y=dy/norm, m=mode: battle_step(f, x, y, m))


# Low sneak: knees deep, chest over the thighs, sword tucked back so the head stays under 1.25 m.
SNEAK = P(STAND, {
    'hips.yaw': -6, 'spine.pitch': 27, 'chest.pitch': 11, 'neck.pitch': -15, 'head.pitch': -10,
    'spine.yaw': 3, 'chest.yaw': 4, 'spine.side': 1,
    'armL.twist': 40, 'armL.down': 62, 'armL.fwd': 28, 'armL.elbow': 64,
    'armR.twist': -4, 'armR.down': 64, 'armR.fwd': 18, 'armR.elbow': 50,
}, sword(-120, -26, 60))
CROUCH_L, CROUCH_R = (.17, .17, 0, 0, 10), (-.18, -.21, 0, 24, -24)


@action('CrouchIdle', 60, loop=True)
def crouch_idle(f):
    a = TAU*f/60
    s, c = math.sin(a), math.cos(a)
    p = stance(P(SNEAK), .4-.008*s, .012*c, .02, CROUCH_L, CROUCH_R)
    return add(p, {'chest.pitch': -1.6*s, 'shL.up': 1.4*s, 'shR.up': 1.4*s, 'head.yaw': 9*math.sin(a+.6),
                   'neck.yaw': 4*math.sin(a+.3), 'armR.bpitch': 2*c})


@action('CrouchWalk', 30, loop=True)
def crouch_walk(f):
    a = TAU*f/30
    c, lift = math.cos(a-.2), math.sin(a)
    p = P(SNEAK, {'hips.x': .052*math.sin(a+.19), 'hips.z': -.421-.021*math.sin(2*a+.4), 'hips.yaw': -6-6*math.cos(a),
                  'spine.yaw': 5*c, 'chest.yaw': 5*c, 'head.yaw': -4*c, 'spine.side': -2*lift,
                  'shR.fwd': 6*c, 'shL.fwd': -6*c, 'head.pitch': -11-2*math.sin(2*a),
                  'armR.fwd': 14+15*c, 'armL.fwd': 31-14*c, 'armR.bpitch': -22+7*math.cos(a-.6)})
    return stride(p, 'Sneak', f)


@action('RollChain', 22)
def roll_chain(f):
    # Plant low and dive over the other shoulder without standing between rolls.
    p = roll(f+2)
    weight = smoothstep(0,4,f)*(1-smoothstep(12,19,f))
    return add(p, {'hips.side': -18*weight, 'chest.yaw': -14*weight, 'hips.x': -.046*weight,
                   'legR.fwd': 13*weight, 'legL.fwd': -11*weight, 'armL.fwd': -8*weight,
                   'armR.bpitch': -13*weight})


# ----------------------------------------------------------------------------
# Climbing and gliding
# ----------------------------------------------------------------------------
# The wall is a vertical plane WALL metres in front of the root; the game keeps the
# capsule axis at PlayerController.ClimbDistance from the surface. Climb speeds must
# match ClimbAnimSpeed / ClimbSideAnimSpeed; the mantle path matches Mantle() in code.
WALL = .36
CLIMB_SPEED, CLIMB_SIDE_SPEED = .8, .7
MANTLE_HEIGHT, MANTLE_FORWARD = 1.72, .7
GLIDER_BAR = (.04, 1.8)  # forward, height of the glider grip (PlayerAnimator.GliderMount)

CLING = P(STAND, {
    'hips.yaw': 0, 'spine.yaw': 0, 'chest.yaw': 0, 'neck.yaw': 0, 'head.yaw': 0, 'spine.side': 0, 'head.side': 0,
    'spine.pitch': 9, 'chest.pitch': -3, 'neck.pitch': -10, 'head.pitch': -16,
    'shL.up': 9, 'shR.up': 9, 'shL.fwd': 7, 'shR.fwd': 7, 'armR.aim': 0,
    'armL.flex': -20, 'armR.flex': -20, 'armL.htwist': 30, 'armR.htwist': 30,
})


def hands(p, left, right, weight=1.0, down=.8):
    """Wrist targets (x, height, forward) for both hands."""
    for s, (x, h, fwd) in zip('LR', (left, right)):
        p.update({f'hand{s}.x': x, f'hand{s}.height': h, f'hand{s}.forward': fwd,
                  f'hand{s}.w': weight, f'hand{s}.down': down})
    return p


def cling(p, left_hand, right_hand, left_foot, right_foot, x=0.0, z=.02, y=-.03):
    """Pose against the wall. Hands: (x, height, pull-away); feet: (x, lift, pull-away)."""
    p = P(p, {'hips.ground': 0, 'hips.x': x, 'hips.z': z, 'hips.y': y})
    hands(p, *[(hx, hh, WALL - .09 - pull) for hx, hh, pull in (left_hand, right_hand)])
    p['handL.back'] = p['handR.back'] = .68
    for s, (fx, lift, pull), turn in (('L', left_foot, 8), ('R', right_foot, -8)):
        # Press the ball of the boot into the hold with a low heel. Let
        # the toe drop during recovery, before the knee drives into the next step.
        plant(p, s, fx, WALL - .165 - pull, lift, -9 + 24*smoothstep(.01,.14,pull), turn)
        p['foot'+s+'.wall'] = 1
    return p


HOLD_L, HOLD_R = (.24, 1.76, 0), (-.24, 1.64, 0)
STEP_L, STEP_R = (.215, .385, 0), (-.225, .23, 0)


@action('ClimbIdle', 60, loop=True)
def climb_idle(f):
    s = math.sin(TAU*f/60)
    p = cling(CLING, HOLD_L, HOLD_R, STEP_L, STEP_R, x=.034+.009*s, y=-.095, z=-.03 - .012*s)
    return add(p, {'chest.pitch': -1.5*s, 'shL.up': 1.5*s, 'shR.up': 1.5*s, 'head.yaw': 8*math.sin(TAU*f/60 + .8)})


def climb(f, mx, mz, length=36):
    """Load a planted foot, extend the opposite arm, then pull the hips up.
    The reach phases are shared with the runtime wall contact modifier."""
    def limb(base_x, base_h, phase, hand, sign):
        t = (f/length+phase) % 1
        support = .64 if hand else .67
        u = max(0, (t-support)/(1-support))
        arc = math.sin(math.pi*u)**2
        offset = (support*.5-t+smoothstep(0, 1, u))*length/FPS
        return (sign*(base_x+.066*arc)+mx*offset*CLIMB_SIDE_SPEED,
                base_h + mz*offset*CLIMB_SPEED + (.066 if hand else .119)*arc,
                (.104 if hand else .14)*arc)

    a = TAU*f/length
    load, push = math.sin(a+.8), math.cos(2*a-.65)
    p = cling(CLING, limb(.233,1.544,0,True,1), limb(.233,1.544,.5,True,-1),
              limb(.21,.355,.37,False,1), limb(.21,.355,.87,False,-1),
              x=.062*load + .026*mx, z=-.044-.028*push, y=-.09-.018*math.sin(2*a))
    return add(p, {'hips.yaw': -8*load, 'hips.side': -4*math.cos(a), 'spine.side': 6*math.cos(a),
                   'chest.yaw': 13*load, 'spine.pitch': 4*push, 'chest.pitch': -3*push,
                   'shL.up': 7*math.cos(a+.27), 'shR.up': -7*math.cos(a+.27),
                   'head.yaw': 17*mx + 7*math.cos(a+.72), 'head.pitch': -10*mz + 3*push})


for vert, dz in (('Up', 1), ('Down', -1), ('', 0)):
    for side, dx in (('Left', 1), ('Right', -1), ('', 0)):
        if dx or dz:
            norm = math.hypot(dx,dz)
            action('Climb'+vert+side, 36, loop=True)(lambda f, x=dx/norm, z=dz/norm: climb(f, x, z))


@action('ClimbJump', 16)
def climb_jump(f):
    # Launch is immediate in the controller. Pull the knees in on the way up and catch left first.
    push = cling(CLING, (.24,1.35,0), (-.25,1.52,0), (.19,.49,0), (-.21,.41,0), z=-.074)
    spring = cling(P(CLING, head__pitch=-28), (.16,1.91,.12), (-.29,1.54,.16),
                   (.15,.03,.16), (-.22,.22,.21), z=.062, y=-.11)
    apex = cling(P(CLING, head__pitch=-19, chest__yaw=9), (.22,1.84,.01), (-.28,1.72,.09),
                 (.23,.31,.19), (-.23,.55,.13), z=.022, y=-.093)
    catch = cling(CLING, (.22,1.72,0), (-.28,1.6,0), (.23,.27,.04), (-.23,.46,0),
                  x=.036, y=-.11, z=-.061)
    return sample([(0,push,'smooth'), (4,spring), (8,apex), (11,catch,'out'), (16,climb_idle(0))], f)


def mantle_path(t):
    return MANTLE_HEIGHT * smoothstep(0, .62, t), MANTLE_FORWARD * smoothstep(.4, 1, t)


@action('ClimbTop', 24)
def climb_top(f):
    # The game moves the capsule along mantle_path; hands and boots stay on the ledge in world space.
    def at(t, pose_fn):
        up, fwd = mantle_path(t)
        return pose_fn(MANTLE_HEIGHT - up, WALL - fwd)   # ledge top height and edge distance in root space

    def grab(top, edge):
        p = cling(P(CLING, head__pitch=-6), (.22, top + .04, -(.1)), (-.22, top + .04, -(.1)),
                  (.16, max(0, top - 1.3), 0), (-.16, max(0, top - 1.5), 0))
        return hands(p, (.22, top + .04, edge + .1), (-.22, top + .04, edge + .1), down=.2)

    def press(top, edge):
        p = P(CLING, {'hips.ground': 0, 'hips.z': .0, 'hips.y': -.06, 'spine.pitch': 34, 'chest.pitch': 10,
                      'neck.pitch': -12, 'head.pitch': -6})
        hands(p, (.24, top + .1, edge + .12), (-.24, top + .1, edge + .12), down=-.4)
        plant(p, 'L', .16, edge + .1, top + .02, 0, 8)            # knee up onto the ledge
        return plant(p, 'R', -.16, edge - .12, max(0, top - .6), 60, -8)

    def rise(top, edge):
        p = stance(P(CROUCH, {'spine.pitch': 24, 'head.pitch': -8}), .3, .0, -.02, (.15, .12, 0, 0, 8),
                   (-.17, -.12, .04, 18, -10))
        return hands(p, (.25, top + .3, edge + .15), (-.25, top + .3, edge + .15), weight=.3, down=-.2)

    end = hands(idle(0), (.25, 1.0, .2), (-.25, 1.0, .2), weight=0)
    return sample([(0, at(0, grab)), (6, at(.25, grab), 'smooth'), (11, at(.46, press), 'smooth'),
                   (17, at(.71, rise), 'smooth'), (24, end)], f)


GLIDE = P(AIR, {'hips.yaw': 0, 'spine.yaw': 0, 'chest.yaw': 0, 'head.yaw': 0, 'spine.pitch': 5, 'chest.pitch': -3,
                'neck.pitch': -6, 'head.pitch': -10, 'shL.up': 16, 'shR.up': 16, 'armR.aim': 0,
                'legL.fwd': 12, 'legL.knee': 22, 'legL.ankle': 28, 'legR.fwd': -8, 'legR.knee': 34, 'legR.ankle': 30,
                'armL.flex': -30, 'armR.flex': -30, 'armL.htwist': 80, 'armR.htwist': 80})


def grip_bar(p, weight=1.0):
    fwd, h = GLIDER_BAR
    return hands(p, (.27, h, fwd), (-.27, h, fwd), weight=weight, down=-.2)


@action('GlideOpen', 10)
def glide_open(f):
    cast = grip_bar(P(GLIDE, legL__fwd=47, legL__knee=62, legR__fwd=18, legR__knee=77,
                      hips__z=-.063, chest__yaw=7, head__pitch=-21),.83)
    taut = grip_bar(P(GLIDE, legL__fwd=23, legL__knee=36, legR__fwd=-22, legR__knee=44,
                      hips__z=-.042, hips__y=.08, spine__pitch=11))
    return sample([(0,grip_bar(P(FALL,armR__aim=0,armR__htwist=31),0),'smooth'), (4,cast), (7,taut,'out'), (10,glide(0))], f)


@action('Glide', 60, loop=True)
def glide(f):
    a = TAU*f/60
    s, c = math.sin(a), math.cos(a)
    p = grip_bar(P(GLIDE, hips__x=.049*s, hips__y=.079+.052*c, hips__z=.014*math.sin(2*a),
                   hips__yaw=8*math.sin(a-.35), hips__side=-5*s, head__pitch=-6+3*math.cos(2*a),
                   legL__fwd=3, legR__fwd=-17, legR__knee=44, legL__knee=32))
    return add(p, {'legL.fwd': 11*math.sin(a-.6), 'legR.fwd': -9*s, 'legL.knee': -8*c,
                   'legR.knee': 12*math.cos(a-.5), 'legL.out': 8+4*c, 'legR.out': 7-4*s,
                   'legL.ankle': 6*math.cos(a-.9), 'legR.ankle': -9*c, 'spine.side': 3*s,
                   'chest.yaw': -6*s, 'head.yaw': 10*math.sin(a+.6), 'chest.pitch': 3*c})


@action('Death', 44)
def death(f):
    # Reel back, buckle onto the knees, then fall forward and lie still (eyes close).
    reel = P(STAND, {'spine.pitch': -16, 'chest.pitch': -10, 'neck.pitch': -6, 'head.pitch': -18, 'head.yaw': 14,
                     'chest.yaw': -12, 'legL.fwd': 8, 'legL.knee': 22, 'legR.fwd': -16, 'legR.knee': 18,
                     'armL.down': 48, 'armL.fwd': 26, 'armR.down': 44, 'armR.fwd': 30, 'armR.elbow': 40},
             sword(-80, -20, 40, .5))
    kneel = P(STAND, {'hips.body': 1, 'hips.yaw': 0, 'spine.pitch': 24, 'chest.pitch': 12, 'neck.pitch': 10,
                      'head.pitch': 22, 'head.yaw': 6, 'legL.fwd': 75, 'legL.knee': 125, 'legL.lock': 0, 'legL.ankle': 30,
                      'legR.fwd': 40, 'legR.knee': 130, 'legR.lock': 0, 'legR.ankle': 40, 'legR.toe': -20,
                      'armL.down': 75, 'armL.fwd': 10, 'armL.elbow': 20, 'armR.down': 74, 'armR.fwd': 14,
                      'armR.elbow': 25}, sword(-60, -70, 20, .5))
    down = P(STAND, {'hips.body': 1, 'hips.pitch': 82, 'hips.yaw': 15, 'spine.pitch': 6, 'chest.pitch': 4,
                     'neck.pitch': -20, 'head.pitch': -10, 'head.yaw': 55, 'legL.fwd': 10, 'legL.knee': 35,
                     'legR.fwd': -6, 'legR.knee': 15, 'legL.lock': 0, 'legR.lock': 0, 'legL.ankle': 40,
                     'legR.ankle': 45, 'armL.down': 30, 'armL.fwd': 60, 'armL.elbow': 40, 'armR.down': 20,
                     'armR.fwd': 40, 'armR.elbow': 30, 'armR.sweep': 30}, sword(-100, 0, 80, .4))
    stagger = P(reel, hips__x=-.073, chest__yaw=-17, head__pitch=-5, legR__knee=46, legL__knee=28)
    sink = P(kneel, hips__side=9, spine__pitch=16, chest__yaw=13, head__pitch=11, armL__elbow=44)
    brace = P(kneel, hips__pitch=46, head__pitch=7, armL__fwd=76, armL__elbow=18, legL__fwd=35,
              armR__down=36, armR__fwd=26, armR__bpitch=-14, legR__fwd=24, legR__knee=70)
    return sample([(0, STAND, 'out'), (3, reel), (8, stagger, 'smooth'), (14, kneel, 'out'),
                   (16, sink), (21, P(sink, head__pitch=23), 'in'), (25, brace, 'smooth'),
                   (30, down, 'out'), (32, P(down, hips__pitch=76, head__pitch=-15,
                                             legR__knee=34, armR__elbow=38)), (39, down), (44, down)], f)


# ----------------------------------------------------------------------------
# Arsenal: greatsword, spear, axe and bow
# ----------------------------------------------------------------------------
# Weapon poses give the right fist a place in front of the chest and the weapon a direction in
# the world; solve_weapon() bends both arms to match. Attack timings are mirrored in Arsenal.cs.
def held(x, fwd, up, yaw, pitch, edge=0, left=None, **kw):
    """Fist at (x left, fwd, up) from the upper chest. yaw + = left, pitch + = up, past 90 = over
    the head. edge: where the leading edge faces, 0 = left, 90 = up, -90 = down, 180 = right."""
    p = {'wpn.x': x, 'wpn.fwd': fwd, 'wpn.up': up, 'wpn.yaw': yaw, 'wpn.pitch': pitch, 'wpn.edge': edge, 'wpn.w': 1, 'armR.aim': 0}
    if left is not None:
        p.update({'wpn.left': left, 'wpn.lw': 1})
    return P(p, **kw)


def torso(hips, turn, lean, bank=0, look=0):
    """Pelvis and shoulder line turn separately while the eyes stay on the target."""
    return {'hips.yaw': hips, 'spine.yaw': (turn-hips)*.55, 'chest.yaw': (turn-hips)*.45, 'neck.yaw': -turn*.39, 'head.yaw': -turn*.52+look,
            'spine.pitch': lean*.65, 'chest.pitch': lean*.35, 'neck.pitch': -lean*.38, 'head.pitch': 2-lean*.41,
            'spine.side': bank, 'head.side': -bank*.68, 'shR.fwd': 8, 'shL.fwd': 8}


GL, SL = arsenal.GREAT_LEFT, arsenal.SPEAR_LEFT
WIDE_L, WIDE_R = (.19, .26, 0, 0, 10), (-.235, -.27, 0, 4, -34)


def great(body, arms, drop, shift, advance, left, right, **kw):
    return stance(P(STAND, body, arms, **kw), drop, shift, advance, left, right)


# ---- greatsword --------------------------------------------------------------------------
GREAT_READY = great(torso(-20, -16, 11, -2), held(-.03, .345, -.12, 9, 33, 0, GL), .13, .0, .02, WIDE_L, WIDE_R)
# Ends of the two sweeps: also the first keys of the swings that follow them.
GREAT_OVER = great(torso(26, 56, 17, 6), held(.1, .3, -.02, 128, 14, 0, GL), .2, .07, .1, LEFT_STEP, RIGHT_TRAIL)
GREAT_BACK = great(torso(-24, -58, 8, -7), held(-.13, .28, .06, -126, 38, 0, GL), .13, -.06, .07, LEFT_TRAIL, RIGHT_STEP)


@action('GreatReady', 48, loop=True)
def great_ready(f):
    # Layered over LockIdle and the strafes (arms only), so the chest faces the way it does there.
    a = TAU*f/48
    s, c = math.sin(a), math.cos(a)
    return add(P(GREAT_READY, torso(-16, -4, 9, -3)), {'hips.z': .012*s, 'hips.x': .02*c, 'chest.pitch': -2*s, 'wpn.pitch': 3*math.sin(a-.8), 'wpn.up': .012*math.sin(a-.5),
                                'wpn.yaw': 3*c, 'head.yaw': 2*c, 'shL.up': 2*s, 'shR.up': 2*s})


@action('GreatCarry', 48, loop=True)
def great_carry(f):
    # Over the right shoulder, one-handed. Only the right arm is used, on top of the gait.
    a = TAU*f/48
    return P(STAND, held(-.205, .225, -.035+.006*math.sin(a), 181, 39+2*math.sin(a-.6), 48), armR__out=.75, armR__back=.35, shR__up=5, shR__fwd=6)


@action('GreatGuard', 40, loop=True)
def great_guard(f):
    a = TAU*f/40
    p = great(torso(-14, -8, 14), held(-.2, .33, .1+.008*math.sin(a), 74, 14+2*math.sin(a), 90, GL), .17, .01, .02, BRACE_L, BRACE_R)
    return P(p, {'wpn.left': .47})   # the off hand braces the flat of the blade


@action('Great1', 36)
def great1(f):
    # Reaping sweep: coil over the back leg, step, and let the hips drag the blade around.
    wind = great(torso(-34, -68, 14, -9), held(-.14, .25, .03, -148, 24, 0, GL), .19, -.09, -.05, (.15, .15, .1, 20, 6), (-.19, -.25, 0, 0, -28))
    load = P(wind, hips__z=-.225, wpn__yaw=-156, wpn__pitch=17, spine__pitch=13, footL__height=.13, footL__forward=.2)
    launch = great(torso(-4, -40, 18, -4), held(-.09, .33, -.09, -98, 6, 0, GL), .19, -.02, .03, LEFT_STEP, (-.2, -.4, 0, 20, -18))
    contact = great(torso(16, 2, 21, 3), held(.0, .37, -.11, -18, -1, 0, GL), .21, .04, .09, LEFT_STEP, (-.205, -.45, .02, 36, -12))
    after = great(torso(24, 38, 22, 6), held(.07, .34, -.09, 66, 0, 0, GL), .23, .07, .12, LEFT_STEP, (-.2, -.4, .02, 34, -12))
    p = sample([(0, GREAT_READY), (7, wind), (11, load, 'in'), (14, launch, 'linear'), (16, contact, 'linear'), (18, after, 'out'), (22, GREAT_OVER),
                (25, P(GREAT_OVER, hips__z=-.215, wpn__yaw=133, wpn__up=.0)),
                (31, great(torso(4, 14, 14), held(.04, .33, -.08, 48, 26, 0, GL), .15, .03, .05, LEFT_STEP, (-.22, -.27, .07, 18, -26))),
                (36, P(GREAT_READY, footL__x=.164, footL__forward=.33, footR__x=-.22, footR__forward=-.252))], f)
    travel = .6*smoothstep(9, 18, f)
    if f <= 13:
        p['footR.forward'] = -.27 - travel
        p['footR.pitch'] = max(4, 34*smoothstep(10, 15, f))
    if f >= 14:
        plant(p, 'L', .164, .33+.6-travel, 0, -5*(1-smoothstep(14, 15, f)), 12)
    return p


@action('Great2', 36)
def great2(f):
    # The return sweep starts low on the left and climbs through the target.
    wind = great(torso(34, 70, 25, 9), held(.11, .27, -.12, 148, -12, 0, GL), .27, .1, .06, LEFT_STEP, (-.17, -.18, .12, 34, -8))
    launch = great(torso(6, 44, 22, 5), held(.1, .33, -.16, 98, -10, 0, GL), .2, .04, .03, LEFT_STEP, (-.16, .27, .06, 6, -8))
    contact = great(torso(-14, 6, 14, 0), held(.02, .37, -.09, 14, 7, 0, GL), .15, -.03, .07, LEFT_STEP, RIGHT_STEP)
    after = great(torso(-22, -32, 9, -5), held(-.07, .34, -.0, -66, 24, 0, GL), .13, -.06, .09, LEFT_TRAIL, RIGHT_STEP)
    p = sample([(0, GREAT_OVER), (6, wind), (9, P(wind, wpn__yaw=154, hips__z=-.285), 'in'), (12, launch, 'linear'), (14, contact, 'linear'), (16, after, 'out'),
                (20, GREAT_BACK), (24, P(GREAT_BACK, wpn__yaw=-131, hips__z=-.145)),
                (31, great(torso(-18, -26, 11), held(-.07, .33, -.05, -36, 36, 0, GL), .13, -.03, .04, (.18, -.1, .08, 18, 11), RIGHT_STEP)),
                (36, P(GREAT_READY, footL__x=.18, footL__forward=-.16, footL__turn=14, footR__x=-.17, footR__forward=.307, footR__turn=-10, footR__pitch=0))], f)
    travel = .6*smoothstep(5, 15, f)
    if f <= 18:
        plant(p, 'L', .164, .33-travel, 0, 24*smoothstep(9, 15, f), 12)
    if f >= 13:
        plant(p, 'R', -.17, .307+.6-travel, 0, -5*(1-smoothstep(13, 14, f)), -10)
    return p


@action('Great3', 50)
def great3(f):
    # Falling star. The angles continue past the vertical, so the first key repeats GREAT_BACK as seen from there.
    start = P(GREAT_BACK, wpn__yaw=54, wpn__pitch=142, wpn__edge=180)
    gather = great(torso(-14, -22, 4, -4), held(-.08, .23, .2, 26, 150, 236, GL), .22, -.05, .02, (.17, -.17, .08, 34, 12), RIGHT_STEP)
    peak = great(torso(-6, -6, -12), held(-.02, .15, .4, 4, 146, 270, GL), .015, .0, .02, (.165, .16, .27, 34, 8), (-.17, .2, .09, 30, -8), head__pitch=10)
    hang = P(peak, wpn__pitch=152, hips__z=.03, spine__pitch=-13, footR__height=.13)
    fall_ = great(torso(2, 0, 16), held(.0, .36, .28, 0, 84, 270, GL), .12, .01, .09, (.165, .35, .06, -6, 10), (-.19, -.2, .06, 30, -10))
    impact = great(torso(4, 4, 47), held(.01, .4, -.2, 0, -14, 270, GL), .37, .02, .13, LEFT_STEP, (-.2, -.42, 0, 36, -12), head__pitch=-14)
    impact.update({'wpn.tip': 1, 'wpn.tipz': .03, 'wpn.len': arsenal.GREAT_TIP})
    settle = P(impact, hips__z=-.4, spine__pitch=33, head__pitch=-20)
    heave = great(torso(-8, -10, 30, -3), held(-.05, .33, -.2, 4, 2, 270, GL), .25, -.02, .03, LEFT_STEP, (-.2, -.36, .02, 26, -16))
    p = sample([(0, start), (8, gather), (15, peak), (18, hang, 'in'), (21, fall_, 'linear'), (23, impact, 'out'), (27, settle), (33, impact),
                (40, heave), (50, P(GREAT_READY, wpn__edge=360, footL__x=.164, footL__forward=.33, footR__x=-.22, footR__forward=-.252))], f)
    travel = .8*smoothstep(10, 23, f)
    if f <= 11:
        plant(p, 'R', -.17, .307-travel, 0, 30*smoothstep(8, 13, f), -10)
    if f >= 23:
        plant(p, 'L', .164, .33, 0, -5*(1-smoothstep(23, 24, f)), 12)
    return p


# ---- spear -------------------------------------------------------------------------------
SPEAR_READY = great(torso(-34, -50, 10, -2), dict(held(-.2, .1, -.17, 2, 5, 0, SL), **{'wpn.auto': 1}), .15, -.01, .01, WIDE_L, (-.235, -.3, 0, 4, -48))
SPEAR_OUT = great(torso(-4, -14, 22), dict(held(-.05, .35, -.07, 0, 1, 0, .1), **{'wpn.auto': 1}), .23, .03, .13, LEFT_STEP, (-.2, -.45, .01, 36, -20))
SPEAR_LOW = great(torso(24, 50, 27, 6), dict(held(.06, .32, -.2, 98, -9, 0, -.2), **{'wpn.auto': 1}), .3, .06, .06, LEFT_STEP, (-.21, -.34, 0, 24, -20))


@action('SpearReady', 44, loop=True)
def spear_ready(f):
    a = TAU*f/44
    s, c = math.sin(a), math.cos(a)
    level = P(SPEAR_READY, torso(-16, -4, 9, -3), held(-.1, .11, -.2, 14, 6, 0, .24), {'wpn.auto': 1})   # arms only, see GreatReady
    return add(level, {'hips.z': .013*s, 'hips.x': .016*c, 'chest.pitch': -2*s, 'wpn.pitch': 2*math.sin(a-.8), 'wpn.fwd': .012*c, 'wpn.yaw': 1.5*s,
                                'head.yaw': 2*c, 'shL.up': 2*s})


@action('SpearCarry', 48, loop=True)
def spear_carry(f):   # upright at the side while standing and walking (right arm only)
    a = TAU*f/48
    return P(STAND, held(-.33, .19, -.2+.005*math.sin(a), -30, 84+1.5*math.sin(a-.5), 0), {'wpn.auto': 1}, armR__out=1, armR__back=.8, shR__fwd=2)


@action('SpearTrail', 40, loop=True)
def spear_trail(f):   # level at the hip while running (right arm only)
    a = TAU*f/40
    # Tilted up here because the running chest leans forward.
    return P(STAND, held(-.29, .06+.02*math.sin(a), -.36, 5, 15+2*math.sin(a), 0), {'wpn.auto': 1}, armR__out=.8, armR__back=1)


@action('SpearGuard', 40, loop=True)
def spear_guard(f):
    a = TAU*f/40
    return great(torso(-14, -6, 13), dict(held(-.24, .34, -.05+.008*math.sin(a), 66, 24+2*math.sin(a), 0, .5), **{'wpn.auto': 1}), .17, .01, .02, BRACE_L, BRACE_R)


@action('Spear1', 22)
def spear1(f):
    # A straight jab. The front hand is a sliding guide, the back leg does the work.
    coil = P(SPEAR_READY, torso(-40, -62, 7, -5), wpn__x=-.24, wpn__fwd=.0, wpn__up=-.13, wpn__pitch=3, hips__z=-.18, hips__y=.045, footL__height=.05, footL__forward=.3)
    p = sample([(0, SPEAR_READY), (4, coil, 'in'), (6, P(SPEAR_OUT, torso(-14, -30, 18), wpn__fwd=.26, wpn__left=.24, hips__z=-.2), 'linear'), (8, SPEAR_OUT, 'out'),
                (10, P(SPEAR_OUT, wpn__fwd=.345, hips__z=-.24)), (15, P(SPEAR_READY, torso(-26, -40, 14), wpn__fwd=.16, footL__forward=.33, footL__x=.164)),
                (22, P(SPEAR_READY, footL__x=.164, footL__forward=.33))], f)
    travel = .5*smoothstep(3, 8, f)
    lag = max(-.46, -.3-travel)      # the trailing boot is dragged along at full stretch
    plant(p, 'R', -.235+.035*smoothstep(4, 8, f), lag+(-.3-lag)*smoothstep(11, 20, f), .05*math.sin(math.pi*smoothstep(11, 20, f)),
          34*smoothstep(4, 8, f)*(1-smoothstep(12, 19, f))+4, -48+24*smoothstep(4, 8, f)-20*smoothstep(12, 20, f))
    if f >= 5:
        plant(p, 'L', .164, .33+.5-travel, 0, 0, 12)
    return p


@action('Spear2', 26)
def spear2(f):
    # Low reaping circle at the shins, hands close together at the butt end.
    wind = great(torso(-36, -70, 22, -7), dict(held(-.16, .27, -.13, -132, -4, 0, -.2), **{'wpn.auto': 1}), .27, -.08, -.02, LEFT_STEP, (-.21, -.3, 0, 10, -36))
    launch = great(torso(-6, -36, 28, -2), dict(held(-.09, .33, -.2, -78, -14, 0, -.2), **{'wpn.auto': 1}), .33, -.01, .03, LEFT_STEP, (-.21, -.34, 0, 18, -26))
    contact = great(torso(14, 6, 32, 3), dict(held(.0, .38, -.2, -4, -17, 0, -.2), **{'wpn.auto': 1}), .36, .03, .07, LEFT_STEP, (-.21, -.36, 0, 24, -20))
    p = sample([(0, SPEAR_OUT), (6, wind, 'in'), (9, launch, 'linear'), (11, contact, 'linear'), (13, P(contact, torso(22, 36, 30, 5), wpn__yaw=62, wpn__x=.05), 'out'),
                (17, SPEAR_LOW), (20, P(SPEAR_LOW, wpn__yaw=103)), (26, P(SPEAR_READY, footL__x=.164, footL__forward=.33, footR__x=-.21, footR__forward=-.34))], f)
    travel = .2*smoothstep(6, 13, f)
    # The left hand lets go to change ends, and again on the way back to guard.
    p['wpn.lw'] = 1 - math.sin(math.pi*smoothstep(0, 6, f)) - math.sin(math.pi*smoothstep(19, 26, f))
    if f <= 13:
        plant(p, 'L', .164, .33-travel+.2*smoothstep(4, 9, f), .06*math.sin(math.pi*smoothstep(4, 9, f)), 0, 12)
    return p


@action('Spear3', 42)
def spear3(f):
    # A one-handed whirl over the head, then the whole body behind one long thrust.
    whirl_ = great(torso(0, 6, 2, 3), dict(held(-.12, .1, .38, 190, 3, 0), **{'wpn.auto': 1, 'wpn.share': 0, 'wpn.left': .24, 'wpn.lw': 0}), .1, .02, .02,
                   (.17, .3, 0, 0, 10), (-.18, -.05, .2, 40, -16), armL__down=20, armL__fwd=30, armL__elbow=70, armL__twist=40)
    coil = great(torso(-44, -72, 2, -6), dict(held(-.22, .03, .02, 358, -2, 0, .33), **{'wpn.auto': 1}), .2, -.1, -.09, (.17, .3, .12, 10, 8), (-.22, -.3, 0, 0, -46))
    lunge = P(SPEAR_OUT, torso(2, -6, 33), wpn__yaw=360, wpn__pitch=-3, wpn__fwd=.37, wpn__up=-.03, hips__z=-.36, hips__y=-.2)
    p = sample([(0, SPEAR_LOW), (6, P(whirl_, wpn__yaw=150, wpn__up=.33, footR__height=.1), 'linear'), (10, P(whirl_, wpn__yaw=262)), (14, P(whirl_, wpn__yaw=340, wpn__fwd=.06)),
                (18, coil), (21, P(coil, wpn__fwd=.0, hips__z=-.23), 'in'), (24, P(lunge, torso(-12, -26, 26), wpn__fwd=.27, wpn__left=.24), 'linear'), (26, lunge, 'out'),
                (30, P(lunge, wpn__fwd=.365, hips__z=-.375)), (36, P(SPEAR_READY, torso(-24, -36, 18), wpn__yaw=361, footL__x=.164, footL__forward=.33, footR__forward=-.34)),
                (42, P(SPEAR_READY, wpn__yaw=362, footL__x=.164, footL__forward=.33))], f)
    travel = 1.15*smoothstep(19, 26, f)
    if 18 <= f <= 32:
        plant(p, 'R', -.22, max(-.52, -.3-travel), 0, 40*smoothstep(20, 25, f)*(1-smoothstep(30, 35, f)), -46+26*smoothstep(20, 26, f))
    if f >= 25:
        plant(p, 'L', .164, .33+1.15-travel, 0, -5*(1-smoothstep(25, 26, f)), 12)
    return p


# ---- axe and shield ----------------------------------------------------------------------
def hack(body, arms, off=0.0):
    """Shield arm: off 0 = tucked in front, 1 = flung back as ballast."""
    tuck = {'armL.fwd': 34, 'armL.sweep': -4, 'armL.down': 58, 'armL.elbow': 72, 'armL.twist': 52, 'shL.fwd': 11}
    back = {'armL.fwd': -40, 'armL.sweep': 18, 'armL.down': 52, 'armL.elbow': 50, 'armL.twist': 14, 'shL.fwd': -9}
    return P(body, arms, {k: tuck[k] + (back[k]-tuck[k])*off for k in tuck}, shR__fwd=9)


AXE_READY = great(hack(torso(-16, -10, 9, -3), held(-.21, .26, -.08, -8, 58, -90), .0), {}, .11, .01, .02, BRACE_L, BRACE_R)
AXE_DOWN = great(hack(torso(22, 48, 32, 5), held(.13, .28, -.25, 58, -42, -90), 1), {}, .27, .06, .11, LEFT_STEP, RIGHT_TRAIL)
AXE_WIDE = great(hack(torso(-22, -52, 9, -8), held(-.33, .2, .03, -100, 26, -180), .4), {}, .13, -.07, .07, LEFT_TRAIL, RIGHT_STEP)


@action('Axe1', 28)
def axe1(f):
    # Hew from the shoulder: the arm folds behind the ear, the head falls first and pulls the body after it.
    wind = great(hack(torso(-28, -58, -2, -9), held(-.27, .03, .24, -14, 148, -90), 0), {}, .1, -.08, -.04, (.15, .16, .12, 24, 6), (-.2, -.25, 0, 0, -28))
    drop = great(hack(torso(0, -20, 18, -2), held(-.18, .3, .24, -8, 88, -90), .5), {}, .14, .01, .05, LEFT_STEP, (-.2, -.38, .02, 28, -16))
    contact = great(hack(torso(14, 18, 29, 3), held(-.04, .43, .02, 6, 12, -90), .8), {}, .22, .05, .11, LEFT_STEP, (-.2, -.42, .02, 36, -12))
    p = sample([(0, AXE_READY), (6, wind), (8, P(wind, wpn__pitch=156, hips__z=-.12), 'in'), (10, drop, 'linear'), (12, contact, 'linear'), (14, P(AXE_DOWN, wpn__yaw=34, wpn__pitch=-28), 'out'),
                (17, AXE_DOWN), (20, P(AXE_DOWN, wpn__pitch=-46, hips__z=-.255)),
                (28, P(AXE_READY, footL__x=.164, footL__forward=.33, footR__x=-.22, footR__forward=-.252))], f)
    travel = .5*smoothstep(4, 12, f)
    if f <= 9:
        p['footR.forward'] = -.252-travel
    if f >= 10:
        plant(p, 'L', .164, .33+.5-travel, 0, -5*(1-smoothstep(10, 11, f)), 12)
    return p


@action('Axe2', 28)
def axe2(f):
    # Backhand. The wrist turns over so the edge leads on the way out.
    wind = great(hack(torso(28, 64, 24, 8), held(.15, .25, -.14, 118, -8, -180), 1), {}, .25, .09, .05, LEFT_STEP, (-.17, -.2, .12, 34, -8))
    launch = great(hack(torso(2, 34, 19, 4), held(.1, .36, -.1, 74, 2, -180), .8), {}, .17, .03, .04, LEFT_STEP, (-.16, .26, .06, 6, -8))
    contact = great(hack(torso(-14, -4, 13, 0), held(-.08, .45, -.03, 8, 8, -180), .6), {}, .14, -.03, .07, LEFT_STEP, RIGHT_STEP)
    after = P(AXE_WIDE, torso(-18, -32, 10, -5), wpn__x=-.24, wpn__fwd=.34, wpn__yaw=-52, wpn__pitch=16)
    p = sample([(0, AXE_DOWN), (6, wind), (8, P(wind, wpn__yaw=123), 'in'), (10, launch, 'linear'), (12, contact, 'linear'), (14, after, 'out'), (17, AXE_WIDE),
                (20, P(AXE_WIDE, wpn__yaw=-106)), (28, P(AXE_READY, wpn__edge=-90, footL__x=.18, footL__forward=-.16, footL__turn=14, footR__x=-.17, footR__forward=.307,
                                                          footR__turn=-10, footR__pitch=0))], f)
    travel = .5*smoothstep(4, 13, f)
    if f <= 14:
        plant(p, 'L', .164, .33-travel*.95, 0, 24*smoothstep(8, 13, f), 12)
    if f >= 11:
        plant(p, 'R', -.17, .307+.5-travel, 0, -5*(1-smoothstep(11, 12, f)), -10)
    return p


def whirl(p, deg):
    """Turn a whole pose, feet included, around the vertical."""
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    p['hips.yaw'] += deg
    p['wpn.yaw'] += deg
    x, y = p['hips.x'], p['hips.y']
    p['hips.x'], p['hips.y'] = x*c-y*s, x*s+y*c
    for side in 'LR':
        x, y = p[f'foot{side}.x'], -p[f'foot{side}.forward']
        p[f'foot{side}.x'], p[f'foot{side}.forward'] = x*c-y*s, -(x*s+y*c)
        p[f'foot{side}.turn'] += deg
    return p


@action('Axe3', 44)
def axe3(f):
    # Leaping whirl. The backhand's momentum carries on around, then everything comes down at once.
    start = P(AXE_WIDE, wpn__yaw=80, wpn__pitch=154, wpn__edge=0)     # AXE_WIDE, measured over the top
    crouch = great(hack(torso(-20, -40, 18, -5), held(-.26, .16, .1, 60, 158, -8), .2), {}, .27, -.04, .04, (.17, -.12, 0, 26, 12), (-.17, .23, 0, 0, -10))
    leap = great(hack(torso(-4, -12, 2, 0), held(-.2, .08, .32, 14, 146, -84), .1), {}, -.12, .0, .0, (.15, .1, .34, 34, 8), (-.15, -.06, .42, 52, -8))
    hang = great(hack(torso(-6, -10, -8), held(-.17, .1, .38, 2, 146, -90), .2), {}, -.1, .0, .02, (.16, .22, .26, 20, 8), (-.17, -.22, .3, 46, -8))
    fall_ = great(hack(torso(4, 0, 20), held(-.12, .36, .22, 0, 76, -90), .7), {}, .12, .02, .09, (.165, .35, .04, -4, 10), (-.19, -.28, .05, 30, -10))
    impact = great(hack(torso(8, 14, 44, 3), held(-.03, .4, -.22, 3, -40, -90), 1), {}, .37, .05, .14, LEFT_STEP, (-.2, -.42, 0, 38, -10), head__pitch=-13)
    impact.update({'wpn.tip': 1, 'wpn.tipz': .16, 'wpn.len': .55})
    p = sample([(0, start), (6, crouch), (12, leap), (17, hang, 'in'), (20, fall_, 'linear'), (22, impact, 'out'), (26, P(impact, hips__z=-.395, head__pitch=-19)),
                (32, impact), (44, P(AXE_READY, footL__x=.164, footL__forward=.33, footR__x=-.22, footR__forward=-.252))], f)
    return whirl(p, -360*smoothstep(5, 17, f)) if 5 < f < 17 else p


@action('AxeReady', 40, loop=True)
def axe_ready(f):
    a = TAU*f/40
    return add(P(AXE_READY), {'wpn.pitch': 5*math.sin(a-.7), 'wpn.up': .012*math.sin(a), 'wpn.yaw': 3*math.cos(a), 'hips.z': .012*math.sin(a), 'chest.pitch': -2*math.sin(a)})


# ---- plunging strikes --------------------------------------------------------------------
def plunge(f, raise_, swing_, brace_, strike_, ready):
    """The aerial attack with another weapon. Same frames as JumpAttack: hold on JUMP_HOLD, impact on JUMP_IMPACT."""
    def air(arms, pitch, drop, left, right, **kw):
        return airborne(P(AIR, torso(-4, -6, pitch), arms, legL__lock=1, legR__lock=1, **kw), left, right, drop)
    up = air(raise_, -10, .02, (.17, .31, .52, 40, 6), (-.16, -.27, .29, 50, -8), head__pitch=10)
    sw = air(swing_, 14, 0, (.15, .34, .34, 30, 6), (-.16, -.27, .23, 34, -8))
    br = air(brace_, 24, -.056, (.15, .34, .068, 8, 6), (-.17, -.29, .158, 37, -8), head__pitch=-9)
    hit_ = stance(P(STAND, torso(4, 4, 43), strike_, head__pitch=-16), .35, .03, .085, (.15, .37, 0, 0, 8), (-.19, -.4, 0, 30, -10))
    return sample([(0, air(raise_, 2, 0, (.15, .22, .32, 35, 6), (-.16, -.2, .24, 45, -8), wpn__up=raise_['wpn.up']-.12)), (5, up), (7, P(up, wpn__pitch=raise_['wpn.pitch']+5), 'in'),
                   (JUMP_HOLD, br if raise_ is strike_ else sample([(0, sw), (1, br)], .72)), (JUMP_IMPACT, hit_, 'out'), (17, P(hit_, hips__z=-.39, head__pitch=-20)), (23, hit_),
                   (30, stance(P(STAND, torso(-6, -6, 22), ready, wpn__up=ready['wpn.up']-.05), .16, .05, .07, (.15, .37, 0, 0, 8), (-.185, -.262, .092, 22, -16))),
                   (38, P(STAND, ready, footL__x=.164, footL__forward=.33, footR__x=-.22, footR__forward=-.252))], f)


def ground(arms, length, z=.02):
    return P(arms, {'wpn.tip': 1, 'wpn.tipz': z, 'wpn.len': length})


@action('GreatPlunge', 38)
def great_plunge(f):
    return plunge(f, held(-.02, .15, .4, 3, 146, 270, GL), held(.0, .36, .26, 0, 80, 270, GL), held(.0, .39, .06, 0, 24, 270, GL),
                  ground(held(.01, .4, -.2, 0, -14, 270, GL), arsenal.GREAT_TIP), P(GREAT_READY, wpn__edge=360))


@action('SpearPlunge', 38)
def spear_plunge(f):
    # Point first: both hands drive the shaft straight down.
    auto = {'wpn.auto': 1}
    return plunge(f, P(held(-.1, .2, .34, 8, -34, 0, -.2), auto), P(held(-.05, .3, .26, 0, -52, 0, -.2), auto), P(held(-.03, .34, .2, 0, -62, 0, -.2), auto),
                  P(ground(held(-.02, .34, .27, 0, -62, 0, -.2), arsenal.SPEAR_TIP, -.2), auto), P(SPEAR_READY))


@action('AxePlunge', 38)
def axe_plunge(f):
    left = {k: v for k, v in hack({}, {}, .4).items()}
    return plunge(f, P(held(-.17, .1, .38, 2, 146, -90), left), P(held(-.12, .36, .24, 0, 80, -90), left), P(held(-.08, .42, .05, 0, 26, -90), left),
                  P(ground(held(-.03, .4, -.22, 3, -40, -90), .55, .16), hack({}, {}, 1)), P(AXE_READY))


# ---- empty hands -------------------------------------------------------------------------
def empty_handed(pose, half):
    """The sword arm copies the shield arm half a cycle later. Only the arms of these clips are used."""
    p = P(pose, {'armR.aim': 0})
    for k in ('twist', 'down', 'fwd', 'sweep', 'elbow', 'fa', 'htwist', 'flex', 'dev'):
        p['armR.'+k] = g(half, 'armL.'+k)
        p['armL.'+k] = g(pose, 'armL.'+k)
    p['shR.fwd'], p['shR.up'] = g(half, 'shL.fwd'), g(half, 'shL.up')
    return p


RELAX = {'armL.twist': 26, 'armL.down': 74, 'armL.fwd': 2, 'armL.elbow': 24, 'armL.fa': 22, 'armL.sweep': 0}


@action('FreeIdle', 90, loop=True)
def free_idle(f):
    a = TAU*f/90
    p = P(idle(f), RELAX, armL__elbow=24+3*math.sin(a-.7), armL__fwd=2+2*math.sin(a-.4))
    return empty_handed(p, P(p, armL__fwd=-3+2*math.sin(a-.2), armL__elbow=29+3*math.sin(a-.9)))


@action('FreeWalk', 32, loop=True)
def free_walk(f):
    return empty_handed(walk(f), walk(f+16))


@action('FreeRun', 20, loop=True)
def free_run(f):
    return empty_handed(run(f), run(f+10))


# ---- sheathing and drawing (upper body only, on top of any gait) ---------------------------
# Hand-over frames and the resting places on the back are shared with Arsenal.cs and WeaponRig.cs.
CALM = P(STAND, {'hips.yaw': 0, 'spine.yaw': 0, 'chest.yaw': 0, 'head.yaw': 0, 'neck.yaw': 0, 'spine.side': 0, 'head.side': 0}, RELAX)


def over_shoulder(p, **kw):
    """Elbow high and forward so the hand can reach behind the neck."""
    return P(p, {'wpn.elbow': 1}, **kw)


def stow(f, start, lift, over, home, end_left=None):
    """0 weapon in hand, 16 it rests on the back and the fist opens, 26 empty hands."""
    rest = P(empty_handed(CALM, CALM), {k: 0 for k in ('wpn.w', 'wpn.lw')})
    home_, over_ = P(CALM, over_shoulder(home), torso(0, 16, -3, -4, 8)), P(CALM, over_shoulder(over), torso(0, 10, -5, -5, 4))
    lift_ = P(CALM, lift, torso(0, -10, -2, -2))
    keys = [(0, P(CALM, start)), (6, lift_), (11, over_), (16, home_, 'smooth'), (18, P(home_, wpn__up=home['wpn.up']+.03), 'smooth'),
            (22, P(home_, torso(0, 0, 0), {'wpn.w': .3, 'wpn.fwd': .16, 'wpn.up': .06, 'wpn.x': -.34})), (26, rest)]
    p = sample(keys, f)
    p['wpn.lw'] = g(start, 'wpn.lw') * (1-smoothstep(1, 5, f))
    return p


def drawn(f, frames, clip):
    """The same path backwards: a quick reach (hand-over on frame 6), then the weapon swings out."""
    return clip(sample([(0, {'t': 26}, 'out'), (6, {'t': 16}, 'smooth'), (frames, {'t': 0})], f)['t'])


SHOULDER = held(-.253, -.176, .215, -90, 231, 90)      # sword and axe: hilt up, point down to the left


def sheathe(f):
    return stow(f, held(-.24, .27, -.14, -12, 24, 0), held(-.3, .25, .2, -20, 92, 30), held(-.27, -.02, .4, -62, 168, 70), SHOULDER)


def sheathe_great(f):
    return stow(f, {k: v for k, v in GREAT_READY.items() if k.startswith(('wpn', 'armR.aim'))}, held(-.22, .26, .22, -14, 90, 30, GL),
                held(-.27, .02, .43, -58, 165, 70), held(-.26, -.185, .27, -90, 234, 90))


def sheathe_spear(f):
    auto = {'wpn.auto': 1}
    return stow(f, P(held(-.22, .16, -.17, 2, 12, 0, .2), auto), P(held(-.32, .22, .1, -40, 72, 0, .2), auto),
                P(held(-.33, .02, .3, -70, 92, 0), auto), P(held(-.2, -.185, .16, -90, 72, 0), auto))


for _name, _clip in (('Sheathe', sheathe), ('SheatheGreat', sheathe_great), ('SheatheSpear', sheathe_spear)):
    action(_name, 26)(_clip)
    action(_name.replace('Sheathe', 'Draw'), 18)(lambda f, c=_clip: drawn(f, 18, c))


# ---- throwing (upper body only). Wind-up held on the first number, release on the second ----
@action('ThrowSpin', 28)      # sword and axe: 9, 13
def throw_spin(f):
    left = {'armL.down': 62, 'armL.fwd': 58, 'armL.elbow': 34, 'armL.twist': 40}
    back = P(CALM, torso(0, -52, -8, -7), held(-.33, -.06, .27, -10, 152, -90), left)
    fling = P(CALM, torso(0, 18, 20, 4), held(-.13, .44, .19, 0, 72, -90), armL__fwd=-22, armL__elbow=54)
    after = P(CALM, torso(0, 40, 27, 6), held(.1, .34, -.22, 30, -40, -90), armL__fwd=-30, armL__elbow=58)
    return sample([(0, P(CALM, held(-.24, .27, -.14, -12, 24, -90))), (5, P(CALM, torso(0, -28, -2, -4), held(-.32, .16, .12, -16, 104, -90), left)), (9, back, 'in'),
                   (13, fling, 'out'), (18, after), (28, P(empty_handed(CALM, CALM), {'wpn.w': 0}))], f)


@action('ThrowSpear', 30)     # javelin: 10, 14
def throw_spear(f):
    auto = {'wpn.auto': 1}
    left = {'armL.down': 78, 'armL.fwd': 88, 'armL.elbow': 12, 'armL.twist': 30}
    back = P(CALM, torso(0, -64, -9, -8), held(-.36, -.14, .2, 2, 9, 0), auto, left)
    fling = P(CALM, torso(0, 16, 24, 4), held(-.1, .42, .22, 0, 4, 0), auto, armL__fwd=-20, armL__elbow=52)
    after = P(CALM, torso(0, 42, 34, 6), held(.12, .32, -.25, 24, -40, 0), auto, armL__fwd=-34, armL__elbow=50)
    return sample([(0, P(CALM, held(-.3, .12, -.1, 0, 30, 0), auto)), (5, P(CALM, torso(0, -30, -2, -4), held(-.36, .06, .16, 0, 24, 0), auto, left)), (10, back, 'in'),
                   (14, fling, 'out'), (19, after), (30, P(empty_handed(CALM, CALM), {'wpn.w': 0}))], f)


@action('ThrowGreat', 36)     # two-handed hammer throw: 12, 17
def throw_great(f):
    back = P(CALM, torso(0, -72, 14, -8), held(-.13, .27, -.06, -152, 12, 0, GL))
    fling = P(CALM, torso(0, 14, 16, 3), held(.0, .38, .0, 4, 12, 0, GL))
    after = P(CALM, torso(0, 52, 14, 6), held(.12, .3, .06, 96, 26, 0, GL))
    return sample([(0, P(CALM, held(-.03, .345, -.12, 9, 33, 0, GL))), (6, P(CALM, torso(0, -36, 10, -4), held(-.1, .31, -.08, -84, 24, 0, GL))), (12, back, 'in'),
                   (17, fling, 'out'), (22, after), (36, P(empty_handed(CALM, CALM), {'wpn.w': 0, 'wpn.lw': 0}))], f)


@action('Catch', 16)
def catch_(f):
    # The hand goes up open; the weapon slaps into it on frame 5 and drives the arm back.
    reach = P(CALM, torso(0, 10, -3, -2), held(-.2, .4, .24, -6, 74, -90))
    absorb = P(CALM, torso(0, -26, -4, -5), held(-.3, .14, .2, -20, 106, -90))
    return sample([(0, P(CALM, held(-.27, .2, -.05, -10, 40, -90), {'wpn.w': .4}), 'out'), (5, reach, 'out'), (8, absorb), (16, P(CALM, held(-.24, .27, -.14, -12, 24, -90)))], f)


# ---- bow ---------------------------------------------------------------------------------
def bow(x, fwd, up, yaw, pitch, cant=0, draw=None, **kw):
    """Left fist from the upper chest; yaw and pitch of the arrow; cant tips the upper limb to the right.
    draw 0..1 puts the right hand on the string."""
    p = {'bow.x': x, 'bow.fwd': fwd, 'bow.up': up, 'bow.yaw': yaw, 'bow.pitch': pitch, 'bow.cant': cant, 'bow.w': 1}
    if draw is not None:
        p.update({'bow.draw': draw, 'bow.rw': 1})
    return P(p, **kw)


@action('BowCarry', 48, loop=True)
def bow_carry(f):   # low at the left side, limbs level (left arm only)
    a = TAU*f/48
    return P(empty_handed(CALM, CALM), bow(.27, .12+.008*math.sin(a), -.35, -14, -62+2*math.sin(a-.4), 62))


SIDE_ON = P(CALM, torso(-22, -58, 1, 0), {'neck.yaw': 20, 'head.yaw': 33, 'neck.pitch': 0, 'head.pitch': 0, 'shL.fwd': 0, 'shR.fwd': -6})


def archer(arms, **kw):
    return stance(P(SIDE_ON, arms, **kw), .09, 0, .01, (.19, .2, 0, 0, -6), (-.2, -.2, 0, 0, -62))


@action('BowDraw', 26)
def bow_draw(f):
    # Up and nocked by frame 10; the string comes back to the cheek between 10 and 26.
    low = P(CALM, bow(.3, .22, -.2, -8, -34, 34), {'bow.draw': 0, 'bow.rw': 0})
    nocked = archer(bow(.5, .3, .07, 0, 0, 8, 0))
    full = archer(bow(.53, .3, .09, 0, 0, 6, 1), chest__pitch=-3)
    return sample([(0, low, 'smooth'), (10, nocked, 'smooth'), (26, full)], f)


@action('BowShoot', 16)
def bow_shoot(f):
    full = bow_draw(26)
    loose = P(full, {'bow.draw': 1.1, 'bow.pitch': 7, 'bow.cant': 16, 'bow.up': .1}, chest__yaw=full['chest.yaw']-7)
    return sample([(0, full, 'out'), (3, loose, 'smooth'), (16, bow_draw(8))], f)


def stow_bow(f):
    """Left hand over the left shoulder. 16 it hangs on the back, 26 empty hands."""
    high = P(CALM, bow(.42, .22, .2, 0, 6, 20), torso(0, 6, -2))
    over = P(CALM, bow(.4, -.04, .36, 0, 10, 24), torso(0, -8, -4), {'bow.elbow': 1})
    home = P(CALM, bow(.2, -.19, .13, 0, 0, 30), torso(0, -16, -3), {'bow.elbow': 1})
    return sample([(0, P(CALM, bow(.27, .12, -.35, -14, -62, 62))), (6, high), (11, over), (16, home, 'smooth'), (18, home, 'smooth'),
                   (22, P(home, torso(0, 0, 0), {'bow.w': .3, 'bow.x': .34, 'bow.fwd': .16, 'bow.up': .06})), (26, P(empty_handed(CALM, CALM), {'bow.w': 0}))], f)


action('SheatheBow', 26)(stow_bow)
action('DrawBow', 18)(lambda f: drawn(f, 18, stow_bow))


# ---- between the fights ------------------------------------------------------------------
def right_hand(p, x, height, forward, weight=1.0, down=.55):
    return P(p, {'handR.x': x, 'handR.height': height, 'handR.forward': forward, 'handR.w': weight, 'handR.down': down, 'armR.aim': 0})


@action('Eat', 40)            # upper body only. Bites on 13 and 24, swallowed on 33
def eat(f):
    rest = right_hand(P(empty_handed(CALM, CALM)), -.24, .92, .1, 0)
    reach = right_hand(P(CALM, torso(0, 6, 3)), -.2, 1.16, .26, .9, .8)
    mouth = right_hand(P(CALM, torso(0, 9, 6), {'head.pitch': 9, 'head.yaw': -4, 'armR.flex': 34, 'armR.htwist': -40}), -.035, 1.405, .175, 1, .7)
    away = right_hand(P(CALM, torso(0, 5, 1), {'head.pitch': -5, 'armR.flex': 20, 'armR.htwist': -30}), -.12, 1.27, .27, 1, .75)
    return sample([(0, rest), (6, reach), (12, mouth), (15, P(mouth, {'head.pitch': 4})), (19, away), (23, mouth), (26, P(mouth, {'head.pitch': 3})), (31, P(away, {'head.pitch': -9})), (40, rest)], f)


@action('Behold', 70)         # both hands lift it over the head by frame 18, and stay there
def behold(f):
    low = hands(stance(P(CALM, {'armR.aim': 0, 'spine.pitch': 12, 'head.pitch': 12}), .10, 0, 0, (.17, .05, 0, 0, 10), (-.17, -.03, 0, 0, -10)), (.13, 1.02, .3), (-.13, 1.02, .3), 1, .5)
    high = hands(stance(P(CALM, {'armR.aim': 0, 'spine.pitch': -5, 'chest.pitch': -7, 'neck.pitch': -10, 'head.pitch': -16, 'shL.up': 18, 'shR.up': 18,
                                 'armL.flex': -58, 'armR.flex': -58, 'armL.htwist': 20, 'armR.htwist': 20}), .015, 0, -.01, (.17, .05, 0, 0, 10), (-.17, -.03, 0, 0, -10)),
                 (.15, 1.83, .1), (-.15, 1.83, .1), 1, -.35)
    start = hands(stance(P(empty_handed(CALM, CALM)), .046, 0, 0, (.17, .05, 0, 0, 10), (-.17, -.03, 0, 0, -10)), (.13, 1.02, .3), (-.13, 1.02, .3), 0, .5)
    a = TAU*(f-18)/52
    p = sample([(0, start), (7, low), (18, high), (22, P(high, {'hips.z': -.03})), (70, high)], f)
    return add(p, {'chest.pitch': -1.4*math.sin(a), 'hips.z': .006*math.sin(a)}) if f > 22 else p


# ---- carrying and pushing ----------------------------------------------------------------
# A load rests on both palms, HAUL metres above the ground. PlayerController.Carry.cs has the frames in which the
# hands close around it and let go of it.
HAUL = 1.80
SQUARE_L, SQUARE_R = (.18, .06, 0, 0, 10), (-.18, -.02, 0, 0, -10)
UPRIGHT = stance(P(empty_handed(CALM, CALM)), .046, 0, 0, (.17, .05, 0, 0, 10), (-.17, -.03, 0, 0, -10))


def aloft(breath=0.0):
    p = stance(P(CALM, {'armR.aim': 0, 'spine.pitch': -3, 'chest.pitch': -5-breath, 'neck.pitch': 3, 'head.pitch': 1+.5*breath, 'shL.up': 17, 'shR.up': 17,
                        'armL.flex': -64, 'armR.flex': -64, 'armL.htwist': 18, 'armR.htwist': 18}), .035, 0, 0, SQUARE_L, SQUARE_R)
    return hands(p, (.19, HAUL+.005*breath, .03), (-.19, HAUL+.005*breath, .03), 1, -.25)


def gather():
    """Down in the knees with a straight back, both hands under the load."""
    p = stance(P(CALM, {'armR.aim': 0, 'spine.pitch': 30, 'chest.pitch': 13, 'neck.pitch': -13, 'head.pitch': -10, 'shL.fwd': 12, 'shR.fwd': 12,
                        'armL.flex': -22, 'armR.flex': -22}), .40, 0, -.07, (.2, .13, 0, 0, 14), (-.2, .03, 0, 12, -14))
    return hands(p, (.21, .24, .44), (-.21, .24, .44), 1, .1)


@action('Lift', 27)           # the hands close on 8
def lift(f):
    chest = hands(stance(P(CALM, {'armR.aim': 0, 'spine.pitch': -4, 'chest.pitch': -4, 'head.pitch': 6, 'shL.up': 6, 'shR.up': 6, 'armL.flex': -45, 'armR.flex': -45}), .15, 0, .02, SQUARE_L, SQUARE_R),
                  (.2, 1.16, .33), (-.2, 1.16, .33), 1, .7)
    return sample([(0, hands(P(UPRIGHT), (.21, .5, .36), (-.21, .5, .36), 0, .3)), (8, gather()), (10, gather()), (17, chest), (23, P(aloft(), {'hips.z': -.075})), (27, aloft())], f)


@action('Haul', 60, loop=True)     # arms only, over any walking cycle
def haul(f):
    return aloft(math.sin(TAU*f/60))


@action('SetDown', 26)        # the hands open on 13
def set_down(f):
    chest = hands(stance(P(CALM, {'armR.aim': 0, 'spine.pitch': 6, 'chest.pitch': 2, 'head.pitch': 7, 'shL.up': 6, 'shR.up': 6, 'armL.flex': -45, 'armR.flex': -45}), .17, 0, 0, SQUARE_L, SQUARE_R),
                  (.2, 1.14, .35), (-.2, 1.14, .35), 1, .7)
    return sample([(0, aloft()), (6, chest), (12, gather()), (14, gather()), (26, hands(P(UPRIGHT), (.21, .5, .36), (-.21, .5, .36), 0, .3))], f)


@action('Heave', 27)          # leaves the hands on 12
def heave(f):
    back = hands(stance(P(CALM, {'armR.aim': 0, 'spine.pitch': -13, 'chest.pitch': -11, 'neck.pitch': 6, 'head.pitch': 8, 'shL.up': 15, 'shR.up': 15, 'armL.flex': -70, 'armR.flex': -70}), .12, 0, -.09,
                        (.18, .10, 0, 0, 10), (-.2, -.24, 0, 14, -16)), (.18, 1.70, -.14), (-.18, 1.70, -.14), 1, -.5)
    away = hands(stance(P(CALM, {'armR.aim': 0, 'spine.pitch': 17, 'chest.pitch': 9, 'neck.pitch': -9, 'head.pitch': -8, 'shL.fwd': 16, 'shR.fwd': 16, 'armL.flex': -30, 'armR.flex': -30}), .10, 0, .15,
                        (.18, .36, 0, 0, 8), (-.2, -.26, 0, 30, -16)), (.17, 1.62, .50), (-.17, 1.62, .50), 1, .2)
    after = hands(P(away, {'spine.pitch': 25, 'chest.pitch': 13, 'hips.z': -.14, 'armL.flex': 10, 'armR.flex': 10}), (.22, 1.02, .50), (-.22, 1.02, .50), 1, .4)
    return sample([(0, aloft()), (7, back), (12, away, 'out'), (17, after), (27, hands(P(UPRIGHT), (.2, .9, .3), (-.2, .9, .3), 0, .4))], f)


def shove(lean, back):
    """Both palms against a block: forearms almost level, the weight behind them."""
    p = P(CALM, {'armR.aim': 0, 'hips.yaw': 0, 'spine.yaw': 0, 'chest.yaw': 0, 'head.yaw': 0, 'spine.side': 0, 'head.side': 0, 'hips.pitch': lean*.35, 'spine.pitch': lean*.45, 'chest.pitch': lean*.25,
                 'neck.pitch': -lean*.4, 'head.pitch': -lean*.35, 'hips.y': back, 'shL.fwd': 14, 'shR.fwd': 14, 'shL.up': 4, 'shR.up': 4, 'armL.flex': -72, 'armR.flex': -72})
    return hands(p, (.21, 1.13, .47), (-.21, 1.13, .47), 1, .55)


@action('PushIdle', 60, loop=True)
def push_idle(f):
    s = math.sin(TAU*f/60)
    p = stance(shove(15, 0), .09-.006*s, 0, .03, (.15, .16, 0, 0, 8), (-.16, -.24, 0, 6, -12))
    return add(p, {'chest.pitch': -1.2*s})


@action('Push', 36, loop=True)
def push(f):
    a = TAU*f/36
    p = P(shove(33, -.02), {'hips.z': -.145-.018*math.sin(2*a+.4), 'hips.x': .035*math.sin(a), 'hips.yaw': -6*math.cos(a), 'spine.yaw': 6*math.cos(a), 'hips.side': 1.5*math.sin(a)})
    return stride(p, 'Push', f)


@action('Pull', 36, loop=True)
def pull(f):
    a = -TAU*f/36
    p = P(shove(-13, .13), {'hips.z': -.17-.018*math.sin(2*a+.4), 'hips.x': .035*math.sin(a), 'hips.yaw': -5*math.cos(a), 'spine.yaw': 5*math.cos(a), 'neck.pitch': 6, 'head.pitch': 4})
    return stride(p, 'Pull', -f)


def seated(breath=0.0, look=0.0):
    """On the ground, boots in front of the body, the forearms on the knees."""
    p = P(CALM, {'hips.ground': 0, 'armR.aim': 0, 'hips.pitch': -14, 'spine.pitch': 24 - breath, 'chest.pitch': 13 - breath, 'neck.pitch': -8, 'head.pitch': -9 + breath, 'head.yaw': look,
                 'neck.yaw': look*.4, 'shL.up': 3+2*breath, 'shR.up': 3+2*breath, 'armL.flex': 22, 'armR.flex': 22, 'armL.htwist': 30, 'armR.htwist': 30})
    p.update({'hips.z': -.775, 'hips.y': .21, 'hips.x': 0})
    plant(p, 'L', .185, .335, 0, 0, 12)
    plant(p, 'R', -.18, .395, 0, 0, -9)
    return hands(p, (.13, .50+.006*breath, .39), (-.10, .49+.006*breath, .42), 1, .35)


@action('SitDown', 30)
def sit_down(f):
    stand = hands(stance(P(empty_handed(CALM, CALM)), .046, 0, 0, (.17, .05, 0, 0, 10), (-.17, -.03, 0, 0, -10)), (.13, .5, .39), (-.10, .49, .42), 0, .35)
    squat = hands(P(stance(P(CALM, {'armR.aim': 0, 'hips.ground': 0, 'spine.pitch': 34, 'chest.pitch': 14, 'neck.pitch': -14, 'head.pitch': -14}), .5, 0, -.06, (.18, .19, 0, 0, 12), (-.18, .22, 0, 12, -9))),
                  (.2, .62, .42), (-.18, .6, .44), .8, .4)
    return sample([(0, stand), (12, squat), (22, P(seated(), {'hips.z': -.79, 'spine.pitch': 30})), (30, seated())], f)


@action('Sit', 100, loop=True)
def sit(f):
    a = TAU*f/100
    return seated(1.6*math.sin(2*a), 9*math.sin(a))


# ---- in the water ------------------------------------------------------------------------
# The surface is SURFACE metres above the root (PlayerController.FloatDepth). The game moves the root.
SURFACE = 1.25
FLOATING = P(CALM, {'hips.ground': 0, 'armR.aim': 0, 'hips.yaw': 0, 'spine.yaw': 0, 'chest.yaw': 0, 'head.yaw': 0, 'spine.side': 0, 'head.side': 0,
                    'legL.lock': 0, 'legR.lock': 0, 'legL.turn': 10, 'legR.turn': 10, 'armL.flex': 12, 'armR.flex': 12})


def tread(f):
    """Upright, the shoulders at the surface. The hands scull, the legs turn like an eggbeater."""
    a = TAU*f/60
    s, c = math.sin(a), math.cos(a)
    p = P(FLOATING, {'hips.z': -.045 + .018*math.sin(2*a), 'hips.pitch': 9, 'hips.y': .05, 'hips.side': 2.5*s, 'spine.pitch': 7, 'chest.pitch': 3 - 1.5*math.sin(2*a),
                     'neck.pitch': -8, 'head.pitch': -9, 'chest.yaw': 5*s, 'head.yaw': -4*s, 'shL.up': 7, 'shR.up': 7})
    for S, k in (('L', a), ('R', a + math.pi)):
        p.update({f'leg{S}.fwd': 47 + 21*math.sin(k), f'leg{S}.knee': 68 + 31*math.sin(k - 1.1), f'leg{S}.out': 17 + 10*math.cos(k), f'leg{S}.ankle': 22 + 14*math.cos(k)})
    sweep = math.sin(2*a)
    hands(p, (.44 + .11*sweep, 1.10 + .035*math.cos(2*a), .27 - .05*sweep), (-.44 - .11*sweep, 1.10 + .035*math.cos(2*a), .27 - .05*sweep), 1, .35)
    p.update({'armL.htwist': 24*math.cos(2*a), 'armR.htwist': 24*math.cos(2*a)})
    return p


action('SwimIdle', 60, loop=True)(tread)


def prone(pitch=74, z=.13, look=62, **kw):
    """Flat on the water, the face above it."""
    return P(FLOATING, {'hips.pitch': pitch, 'hips.z': z + .115, 'hips.y': .30, 'spine.pitch': 1, 'chest.pitch': -5, 'uchest.pitch': -3, 'neck.pitch': -look*.45, 'head.pitch': -look*.55,
                        'shL.up': 14, 'shR.up': 14, 'legL.ankle': 42, 'legR.ankle': 42, 'legL.turn': 4, 'legR.turn': 4}, **kw)


def both(p, x, h, fwd, down=.3, fwd_leg=0, knee=8, out=4, ankle=42):
    hands(p, (x, h + .09, fwd), (-x, h + .09, fwd), 1, down)
    for S in 'LR':
        p.update({f'leg{S}.fwd': fwd_leg, f'leg{S}.knee': knee, f'leg{S}.out': out, f'leg{S}.ankle': ankle})
    return p


@action('Swim', 38, loop=True)
def swim(f):
    # Breaststroke: glide, catch, pull, breathe, reach, and the kick that drives the next glide.
    glide_ = both(prone(80, .10, 58), .10, 1.13, .84, .2, -5, 5, 3)
    catch = both(prone(77, .10, 58), .34, 1.06, .74, -.1, -3, 9, 4)
    pull = both(prone(66, .135, 56, hips__y=.27), .46, .86, .36, -.35, 8, 34, 8, 34)
    breath = both(prone(57, .175, 50, hips__y=.25), .13, .98, .33, .9, 26, 82, 17, 20)
    reach = both(prone(66, .15, 56, hips__y=.28), .07, 1.10, .60, .7, 41, 108, 30, -6)
    kick = both(prone(76, .115, 58, hips__y=.31), .08, 1.13, .80, .3, 14, 44, 33, 4)
    return sample([(0, glide_), (6, P(glide_, {'hips.pitch': 80.5})), (11, catch), (17, pull), (22, breath), (27, reach), (32, kick)], f, True, 38)


@action('SwimFast', 26, loop=True)
def swim_fast(f):
    # Crawl: one arm pulls while the other comes over the water. The feet flutter three times for each arm.
    a = TAU*f/26
    p = prone(81, .115, 60)
    path = [(0, (.17, 1.17, .84, .2)), (3, (.18, 1.04, .76, -.2)), (8, (.17, .76, .34, -.5)), (12, (.24, .82, -.05, -.2)), (15, (.31, 1.13, -.20, -.7)), (20, (.43, 1.52, .20, -1.1)), (23.5, (.27, 1.39, .66, -.7))]
    for s, sx, shift in (('L', 1, 0), ('R', -1, 13)):
        keys = [(k, {'x': v[0], 'h': v[1], 'f': v[2], 'd': v[3]}) for k, v in path]
        q = sample(keys, f + shift, True, 26)
        p.update({f'hand{s}.x': sx*q['x'], f'hand{s}.height': q['h'] + .11, f'hand{s}.forward': q['f'], f'hand{s}.w': 1, f'hand{s}.down': q['d']})
        beat = 3*a + (0 if s == 'L' else math.pi)
        p.update({f'leg{s}.fwd': 3 + 15*math.sin(beat), f'leg{s}.knee': 14 + 13*math.sin(beat - 1.3), f'leg{s}.out': 3})
    turn = math.cos(a - .5)      # the left arm reaches: the left shoulder goes down and forward
    return add(p, {'chest.yaw': -13*turn, 'spine.yaw': -9*turn, 'hips.yaw': 0, 'neck.yaw': 10*turn, 'head.yaw': 9*turn, 'shL.fwd': 8*turn, 'shR.fwd': -8*turn, 'hips.z': .008*math.cos(2*a)})


@action('Drown', 54)
def drown(f):
    # The strength goes: arms above the head, one last look at the sky, then everything goes slack.
    a = TAU*f/18
    tired = tread(0)
    wild = hands(P(FLOATING, {'hips.z': -.05, 'hips.pitch': -7, 'spine.pitch': -6, 'chest.pitch': -8, 'neck.pitch': -12, 'head.pitch': -20, 'shL.up': 24, 'shR.up': 24,
                              'legL.fwd': 42, 'legL.knee': 66, 'legR.fwd': 9, 'legR.knee': 42, 'legL.out': 12, 'legR.out': 12, 'legL.ankle': 34, 'legR.ankle': 34}), (.31, 1.72, .22), (-.27, 1.83, .1), 1, -.4)
    other = P(wild, {'handL.height': 1.86, 'handL.forward': .06, 'handR.height': 1.66, 'handR.forward': .27, 'legL.fwd': 12, 'legL.knee': 40, 'legR.fwd': 44, 'legR.knee': 70, 'chest.yaw': 9, 'head.yaw': -8})
    slack = hands(P(FLOATING, {'hips.z': -.05, 'hips.pitch': -20, 'spine.pitch': 8, 'chest.pitch': 12, 'neck.pitch': 6, 'head.pitch': 17, 'head.yaw': 12, 'shL.up': 26, 'shR.up': 26,
                               'legL.fwd': 21, 'legL.knee': 26, 'legR.fwd': 6, 'legR.knee': 17, 'legL.ankle': 38, 'legR.ankle': 38}), (.36, 1.68, .26), (-.42, 1.57, .3), .9, -.3)
    return sample([(0, tired), (7, wild), (14, other), (21, P(wild, {'handL.height': 1.68, 'handR.height': 1.8})), (27, P(other, {'handL.height': 1.78})), (39, slack), (54, P(slack, {'head.pitch': 22, 'hips.pitch': -24}))], f)


@action('WashUp', 66)
def wash_up(f):
    # Face down in the sand. A cough, then up on the arms, a knee, and on the feet.
    flat_ = P(FLOATING, {'hips.ground': 1, 'hips.body': 1, 'hips.pitch': 83, 'spine.pitch': 5, 'chest.pitch': 2, 'neck.pitch': -10, 'head.pitch': -8, 'head.yaw': 52, 'hips.yaw': 7, 'hips.y': .1,
                         'legL.fwd': 12, 'legL.knee': 31, 'legR.fwd': -4, 'legR.knee': 12, 'legL.out': 12, 'legR.out': 7, 'legL.ankle': 44, 'legR.ankle': 46,
                         'armL.down': 24, 'armL.fwd': 64, 'armL.elbow': 62, 'armL.twist': 12, 'armR.down': 14, 'armR.fwd': 48, 'armR.elbow': 34, 'armR.sweep': 24})
    cough = P(flat_, {'spine.pitch': 0, 'chest.pitch': -7, 'neck.pitch': -20, 'head.pitch': -2, 'head.yaw': 27})
    press_ = hands(P(flat_, {'hips.body': 1, 'hips.pitch': 66, 'hips.yaw': 0, 'spine.pitch': -4, 'chest.pitch': -8, 'neck.pitch': -18, 'head.pitch': -4, 'head.yaw': 5,
                             'legL.fwd': 58, 'legL.knee': 96, 'legR.fwd': 34, 'legR.knee': 78, 'legL.ankle': 40, 'legR.ankle': 40}), (.23, .09, .50), (-.23, .09, .50), 1, -.2)
    knee = hands(P(FLOATING, {'hips.ground': 1, 'hips.body': 1, 'hips.pitch': 24, 'spine.pitch': 24, 'chest.pitch': 13, 'neck.pitch': -4, 'head.pitch': 4,
                              'legL.fwd': 100, 'legL.knee': 104, 'legL.ankle': 6, 'legR.fwd': 7, 'legR.knee': 93, 'legR.ankle': 34, 'legR.toe': -30}), (.19, .58, .40), (-.26, .30, .33), 1, .3)
    stand = stance(P(empty_handed(CALM, CALM)), .046, 0, 0, (.17, .05, 0, 0, 10), (-.17, -.03, 0, 0, -10))
    rising = P(FLOATING, {'hips.ground': 1, 'hips.pitch': 13, 'spine.pitch': 27, 'chest.pitch': 11, 'neck.pitch': -10, 'head.pitch': -6, 'legL.fwd': 62, 'legL.knee': 68, 'legR.fwd': 20, 'legR.knee': 60,
                          'legL.lock': 1, 'legR.lock': 1, 'legL.ankle': 0, 'legR.ankle': 0, 'armL.down': 66, 'armL.fwd': 30, 'armL.elbow': 40, 'armR.down': 68, 'armR.fwd': 20, 'armR.elbow': 36})
    free = {k: v for k, v in stand.items() if not k.startswith('foot')}
    end = P(free, {'hips.ground': 1})
    return sample([(0, flat_), (9, flat_), (12, cough, 'smooth'), (15, P(flat_, {'head.yaw': 40})), (18, cough, 'smooth'), (22, P(flat_, {'head.yaw': 34}), 'smooth'), (32, press_, 'smooth'), (44, knee, 'smooth'),
                   (55, rising, 'smooth'), (66, end)], f)


# ----------------------------------------------------------------------------
# Bake actions
# ----------------------------------------------------------------------------
ANIMATED = [n for n, *_ in SKELETON if n not in ('Root', 'WeaponR', 'ShieldL', 'Scarf1', 'Scarf2', 'Scarf3',
                                                'Eyes', 'Lashes')]

# Blink start, closure, release and end. The upper lash travels over the
# compressed eye, keeping a dark curved line at full closure.
BLINKS = {'Idle': (54, 56, 57, 60), 'BlockIdle': (22, 24, 25, 28), 'Hit': (0, 1, 6, 10),
          'RollChain': (1, 3, 10, 13), 'Roll': (3, 5, 12, 15), 'Land': (1, 3, 4, 6), 'BlockImpact': (0, 2, 3, 6),
          'LockIdle': (28, 30, 31, 34), 'CrouchIdle': (40, 42, 43, 46), 'JumpAttack': (12, 13, 15, 18),
          'ClimbIdle': (40, 42, 43, 46), 'Glide': (30, 32, 33, 36), 'Death': (20, 26, 200, 201), 'Behold': (3, 5, 7, 10), 'Sit': (60, 62, 64, 68), 'SwimIdle': (22, 24, 25, 28),
          'Drown': (30, 38, 200, 201), 'WashUp': (-2, -1, 24, 32)}


def bake(name, frames, fn):
    global CLIP
    CLIP = name
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm_obj.animation_data.action = act
    prev = {}
    for f in range(frames + 1):
        p = fn(f)
        bones, loc = to_bones(p)
        if f == 0:
            start, origin = bones, loc
        elif f == frames and name in LOOPING:
            assert (loc-origin).length < 1e-5, f'{name}: pelvis jumps at the seam'
            for bone_name in ANIMATED:
                assert abs(start[bone_name].dot(bones[bone_name])) > .99999, f'{name}: {bone_name} loop seam'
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
        closed = 0
        if name in BLINKS:
            a, b, c, d = BLINKS[name]
            closed = smoothstep(a, b, f) * (1 - smoothstep(c, d, f))
        eyes, lashes = arm_obj.pose.bones['Eyes'], arm_obj.pose.bones['Lashes']
        eyes.scale.y = 1 - .98 * closed
        lashes.scale.y = 1 - .57 * closed
        lashes.location = REST['Lashes'][0].inverted() @ Vector((0, -.011*closed, -.011*closed))
        eyes.keyframe_insert('scale', frame=f, group='Eyes')
        lashes.keyframe_insert('scale', frame=f, group='Lashes')
        lashes.keyframe_insert('location', frame=f, group='Lashes')
    act.use_frame_range = True
    act.frame_range = (0, frames)
    return act


print('Baking actions')
arm_obj.animation_data_create()
for pb in arm_obj.pose.bones:
    pb.rotation_mode = 'QUATERNION'
if DRAFT:
    ACTIONS = [a for a in ACTIONS if a[0] in ONLY]
BAKED = {}
LOOPING = {name for name, _, loop, _ in ACTIONS if loop}
for name, frames, loop, fn in ACTIONS:
    BAKED[name] = bake(name, frames, fn)
    print(f'  {name}: {frames} frames{" (loop)" if loop else ""}')
for name, (error, s) in GRIP_ERROR.items():
    if error > .02:
        print(f'  GRIP {name}: {"left" if s == "L" else "right"} fist misses the haft by {error * 100:.1f} cm')
arm_obj.animation_data.action = None
for pb in arm_obj.pose.bones:
    pb.rotation_quaternion = Quaternion()
    pb.location = Vector()
scene.frame_start, scene.frame_end = 0, 90

# Rest-pose idle as the default shown when opening the blend
arm_obj.animation_data.action = BAKED.get('Idle')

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
    arm_obj.animation_data.action = BAKED.get('Idle')


if not DRAFT:
    print('Exporting', OUT_GLB)
    export_glb(OUT_GLB)
OUT_BLEND.parent.mkdir(parents=True, exist_ok=True)
if DRAFT:
    print('Draft: nothing exported')
elif OUT_BLEND.exists() and '--write-blend' not in ARGS:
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
    W_, H_ = 360, 320
    scene.render.resolution_x, scene.render.resolution_y = W_, H_
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False
    scene.view_settings.exposure = .9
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

    cams = [cam('Cam34', (2.45, -3.6, 1.48), (0, 0, .9), ortho=2.42),
            cam('CamSide', (-4, 0, 1.11), (0, 0, .9), ortho=2.42)]
    cache = tempfile.TemporaryDirectory()
    tmp = Path(cache.name)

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

    # Weapons other than the sword, for the clips that use them.
    fist_r, fist_l = G, Vector((.695, .005, 1.345))
    root = Vector((0, -arsenal.LIMB_ROOT, 0))
    held_parts = {'Great': [('Greatsword', 'WeaponR', fist_r)], 'Spear': [('Spear', 'WeaponR', fist_r)], 'Axe': [('Axe', 'WeaponR', fist_r)],
                  'Bow': [('BowRiser', 'LeftHand', fist_l), ('BowUpper', 'LeftHand', fist_l + root), ('BowLower', 'LeftHand', fist_l - root)]}
    held = {kind: [arsenal.hold(part, bone_, grip).finalize(MATERIALS, arm_obj, col) for part, bone_, grip in parts] for kind, parts in held_parts.items()}

    for parts in held.values():
        for prop in parts:
            prop.hide_render = True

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
    if not DRAFT:
        save_sheet([turn], PREVIEW_DIR / '_TPose.png')

    for name, frames, loop, fn in ACTIONS:
        if ONLY and name not in ONLY:
            continue
        kind = next((k for k in held if k in name), 'Axe' if name in ('ThrowSpin', 'Catch') else None)
        for prop in MESH_OBJECTS[1:]:
            prop.hide_render = name.startswith(('Glide','Climb','Free','Lift','Haul','SetDown','Heave','Push','Pull')) or kind is not None and not (kind == 'Axe' and prop is MESH_OBJECTS[2])
        for k, parts in held.items():
            for prop in parts:
                prop.hide_render = k != kind
        high = name in ('JumpAttack', 'Attack3', 'Great3', 'Axe3') or 'Plunge' in name
        wide = 'Attack' in name or kind is not None or name in ('Fall', 'ChargeStart', 'ChargeLoop')
        for camera, z in zip(cams, (1.48, 1.11)):
            camera.data.ortho_scale = 4.3 if kind in ('Great', 'Spear') else 3.26 if wide else 2.75 if name in ('JumpStart', 'JumpAir', 'Roll') else 2.42
            camera.location.z = z + (.36 if high else 0)
        act = BAKED[name]
        arm_obj.animation_data.action = act
        if arm_obj.animation_data.action_slot is None and len(act.slots):
            arm_obj.animation_data.action_slot = act.slots[0]
        n = min(8, frames + 1)
        picks = sorted({round(i * frames / (n - 1 if not loop else n)) for i in range(n)})
        rows = [[shot(c, fr) for fr in picks] for c in cams]
        save_sheet(rows, PREVIEW_DIR / f'{name}.png')
        print(f'  preview {name}: frames {picks}')
    cache.cleanup()
    arm_obj.animation_data.action = BAKED.get('Idle')


if DO_PREVIEWS:
    print('Rendering previews')
    render_previews()

print('Done')
