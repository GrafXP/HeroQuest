"""
HeroQuest - prop kit of the Hourless Belfry for Blender 5.2 (uses rigkit.py).

Output: assets/props/belfry.glb, one static mesh per prop. scripts/Dungeon/VaultKit.cs looks
them up by name and maps the material names to shaders/vault_prop.gdshader. Parts painted
"Hour" are recoloured in the game with the hour they belong to.

Run from the project root (--previews also writes art/previews/belfry_props.png):
  blender --background --factory-startup --python art/blender/build_belfry_props.py -- --previews

Fronts face -Y (Godot +Z). Origins sit where the prop is placed: on the floor for standing
props, at the crown for bells, at the bottom link for chains, at the pivot end for bobs.
"""
import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
import rigkit as rk  # noqa: E402
from rigkit import TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets' / 'props' / 'belfry.glb'
col = rk.reset_scene().collection
MATS = rk.make_materials({
    'Lime': (.74, .68, .56), 'LimeDark': (.42, .38, .36), 'LimePale': (.90, .85, .70), 'Night': (.16, .15, .24),
    'Bronze': (.66, .43, .20), 'BronzeDark': (.36, .23, .15), 'Verdigris': (.27, .55, .48), 'Brass': (.95, .69, .27),
    'Iron': (.24, .25, .32), 'Oak': (.44, .28, .17), 'OakDark': (.27, .17, .12), 'Rope': (.80, .62, .37), 'Wax': (.95, .90, .76),
    'Cloth': (.52, .13, .22), 'ClothDark': (.31, .08, .17), 'Ink': (.07, .06, .1), 'Paint': (.83, .22, .16), 'Silk': (.96, .9, .7),
    'Hour': (1, .82, .5), 'Ember': (1, .5, .12)},
    metal={'Bronze': .42, 'BronzeDark': .3, 'Brass': .5, 'Iron': .3, 'Verdigris': .15})
rng = random.Random(11)
made = []


def prop(name, sharp=40):
    m = rk.MeshBuilder(name)
    made.append((m, sharp))
    return m


def rz(a):
    return Matrix.Rotation(a, 3, 'Z')


def ry(a):
    return Matrix.Rotation(a, 3, 'Y')


def turn(m, rows, mat, segs=8, center=(0, 0, 0), cap0=True, cap1=True, spin=None):
    """Lathe around Z: rows of (z, radius)."""
    c, a = Vector(center), math.pi / segs if spin is None else spin
    m.tube([(c + Vector((0, 0, z)), r, r, None) for z, r in rows], mat, segs, ref=(math.cos(a), math.sin(a), 0), cap0=cap0, cap1=cap1)


def disc(m, center, r, y0, y1, mat, segs=24, inner=None):
    """A flat round plate facing -Y, from depth y0 (back) to y1 (front). inner makes it a ring."""
    c = Vector(center)
    if inner is None:
        m.tube([(c + Vector((0, y0, 0)), r, r, None), (c + Vector((0, y1, 0)), r, r, None)], mat, segs, ref=(1, 0, 0))
        return
    rows = []
    for y, k in ((y0, inner), (y0, r), (y1, r), (y1, inner)):
        rows.append([m.vert(c + Vector((k * math.cos(i * TAU / segs), y, k * math.sin(i * TAU / segs)))) for i in range(segs)])
    for a, b in zip(rows, rows[1:] + rows[:1]):
        for i in range(segs):
            j = (i + 1) % segs
            quad = [a[i], a[j], b[j], b[i]]
            mid = sum((m.v[k] for k in quad), Vector()) / 4
            ringc = c + Vector((mid.x - c.x, 0, mid.z - c.z)).normalized() * (r + inner) / 2 + Vector((0, (y0 + y1) / 2, 0))
            m.face(quad, mat, outward=ringc)


def wedge(m, center, points, y0, y1, mat):
    """Extrude a convex outline given as (x, z) points."""
    c = Vector(center)
    back = [m.vert(c + Vector((x, y0, z))) for x, z in points]
    front = [m.vert(c + Vector((x, y1, z))) for x, z in points]
    mid = c + Vector((sum(p[0] for p in points) / len(points), (y0 + y1) / 2, sum(p[1] for p in points) / len(points)))
    m.face(front, mat, outward=mid)
    m.face(back, mat, outward=mid)
    for i in range(len(points)):
        j = (i + 1) % len(points)
        m.face([back[i], back[j], front[j], front[i]], mat, outward=mid)


# ---- architecture ------------------------------------------------------------------------
def pier(m, rows, mat, shafts=.0):
    """Gothic pier: a square core with a round shaft on every side."""
    turn(m, rows, mat, 8)


m = prop('PierBase')
turn(m, [(0, .82), (.26, .82), (.34, .74), (.6, .7), (.72, .6)], 'LimeDark')
turn(m, [(.70, .63), (.8, .63)], 'Brass')
turn(m, [(.8, .54), (1, .46)], 'Lime')
m = prop('PierShaft')   # one metre, stretched in the engine
turn(m, [(0, .38), (1, .38)], 'Lime', cap0=False, cap1=False)
for i in range(4):
    turn(m, [(0, .16), (1, .16)], 'LimePale', 8, center=rz(i * TAU / 4) @ Vector((0, -.36, 0)), cap0=False, cap1=False)
m = prop('PierCap')
turn(m, [(0, .44), (.2, .5), (.46, .66)], 'Lime')
turn(m, [(.42, .7), (.52, .7)], 'Brass')
turn(m, [(.52, .68), (.8, .94), (1, .94)], 'LimeDark')
for i in range(8):   # curled leaves
    a = i * TAU / 8
    m.spike(rz(a) @ Vector((0, -.5, .2)), rz(a) @ Vector((.13, 0, 0)), (0, 0, .1), rz(a) @ Vector((0, -.86, .5)), 'LimePale', None)

m = prop('GothArch')   # frames a 3 x 4 m opening through a 2 m wall
for sx in (1, -1):
    m.box((1.74 * sx, 0, .3), (.66, 2.5, .6), 'LimeDark', None)
    for f in (1, -1):
        for k, (dx, dy) in enumerate(((0, 0), (.2, .1), (-.16, .1))):
            turn(m, [(.6, .13), (4.0, .13)], 'LimePale' if k == 0 else 'Lime', 8, center=((1.7 + dx) * sx, (1.12 - dy) * f, 0))
    m.box((1.72 * sx, 0, 2.3), (.46, 2.0, 3.4), 'Lime', None)
    m.box((1.74 * sx, 0, 4.1), (.76, 2.5, .22), 'Brass', None)
    for i in range(7):   # pointed arch out of voussoirs, both halves lean on the keystone
        t0, t1 = i / 7, (i + 1) / 7
        a0, a1 = math.radians(4 + 52 * t0), math.radians(4 + 52 * t1)
        R, cx = 3.7, -1.86
        for r, w, mat in ((R, .42, 'Lime' if i % 2 else 'LimePale'), (R + .3, .16, 'Brass')):
            p0 = Vector(((cx + r * math.cos(a0)) * sx, 0, 4.0 + r * math.sin(a0) * .78))
            p1 = Vector(((cx + r * math.cos(a1)) * sx, 0, 4.0 + r * math.sin(a1) * .78))
            d = p1 - p0
            m.box((p0 + p1) / 2, (w, 2.3 if mat != 'Brass' else 2.4, d.length * 1.03), mat, None, rot=ry(math.atan2(d.x, d.z)))
m.box((0, 0, 4.16), (3.3, 2.1, .3), 'LimeDark', None)
for f in (1, -1):   # tympanum with a sleeping bell
    r = rz(0 if f > 0 else math.pi)
    turn(m, [(4.5, .56), (4.62, .5), (5.0, .34), (5.3, .26), (5.42, .1)], 'Bronze', 12, center=r @ Vector((0, -.95, 0)))
    turn(m, [(4.44, .6), (4.52, .6)], 'Verdigris', 12, center=r @ Vector((0, -.95, 0)))
m.box((0, 0, 7.0), (.6, 2.5, .8), 'LimeDark', None, rot=ry(math.pi / 4))

m = prop('Grille')   # 3 x 4 m of bars, sinks into the floor
for i in range(7):
    x = -1.32 + i * .44
    m.tube([((x, 0, 0), .055, .055, None), ((x, 0, 3.75), .055, .055, None)], 'Iron', 6, ref=(1, 0, 0), tip=((x, 0, 4.02), None))
for z in (.35, 1.75, 3.2):
    m.box((0, 0, z), (3, .13, .16), 'BronzeDark', None)
    for i in range(7):
        m.ellipsoid((-1.32 + i * .44, -.08, z), (.075, .05, .075), 'Brass', None, 6, 4)
        m.ellipsoid((-1.32 + i * .44, .08, z), (.075, .05, .075), 'Brass', None, 6, 4)
for f in (1, -1):
    disc(m, (0, 0, 2.48), .5, -.04 * f, -.12 * f, 'Hour', 20, inner=.36)
m = prop('Lid')   # 6.6 m trapdoor, top at z = 0
m.box((0, 0, -.27), (6.6, 6.6, .46), 'LimeDark', None)
for z in (-.02, -.52):
    for a in range(4):
        r = rz(a * TAU / 4)
        m.box(r @ Vector((0, -3.12, z)), (6.6, .34, .06), 'Brass', None, rot=r)
for z, y in ((0, 1), (-.54, -1)):   # crescent moon on both faces
    pts = [(math.cos(t) * 2.1, math.sin(t) * 2.1) for t in [math.radians(60 + 240 * i / 16) for i in range(17)]]
    inn = [(math.cos(t) * 1.7 + .72, math.sin(t) * 1.72) for t in [math.radians(66 + 228 * i / 16) for i in range(17)]]
    for i in range(16):
        q = [m.vert((p[0], p[1], z + .02 * y)) for p in (pts[i], pts[i + 1], inn[i + 1], inn[i])]
        m.face(q, 'Hour', outward=(0, 0, z - y))

m = prop('ClockDial')   # 5 m across, on a wall at y = 0
disc(m, (0, 0, 0), 2.5, 0, -.2, 'LimeDark', 40)
disc(m, (0, 0, 0), 2.5, -.18, -.34, 'Brass', 40, inner=2.28)
disc(m, (0, 0, 0), 2.28, -.18, -.23, 'Night', 40)
disc(m, (0, 0, 0), 1.35, -.2, -.28, 'Brass', 32, inner=1.27)
for i in range(12):
    a = i * TAU / 12
    m.box((1.8 * math.sin(a), -.25, 1.8 * math.cos(a)), (.13, .06, .62 if i % 3 == 0 else .36), 'Silk' if i % 3 else 'Brass', None, rot=ry(a))
m.ellipsoid((0, -.3, 0), (.24, .16, .24), 'Brass', None, 12, 6)
m = prop('ClockHand')   # points up, turns about Y
wedge(m, (0, 0, 0), [(-.09, -.5), (.09, -.5), (.16, .3), (.05, 1.7), (0, 2.0), (-.05, 1.7), (-.16, .3)], -.36, -.42, 'Hour')
m = prop('Cog')   # 1.6 m radius, axle along Y
disc(m, (0, 0, 0), 1.5, .14, -.14, 'BronzeDark', 32, inner=1.12)
disc(m, (0, 0, 0), .42, .2, -.2, 'Brass', 16)
for i in range(6):
    a = i * TAU / 6
    m.box((.78 * math.sin(a), 0, .78 * math.cos(a)), (.2, .16, .8), 'Bronze', None, rot=ry(a))
for i in range(18):
    a = i * TAU / 18
    m.box((1.58 * math.sin(a), 0, 1.58 * math.cos(a)), (.26, .24, .24), 'Bronze', None, rot=ry(a))

m = prop('CrackedWall')   # 2 x 2 m panel of loose blocks
for row in range(4):
    x = -1.0
    while x < .99:
        w = min(rng.uniform(.4, .75), 1.0 - x)
        if 1.0 - x - w < .25: w = 1.0 - x
        off = rng.uniform(-.07, .07)
        m.box((x + w / 2, off, .25 + row * .5), (w - .035, .42, .46), rng.choice(('Lime', 'LimeDark', 'Lime')), None, rot=ry(rng.uniform(-.05, .05)))
        x += w
m.box((0, 0, 1), (1.96, .3, 1.96), 'Ink', None)
prev = Vector((-.2, -.27, 1.95))
for x, z in ((.1, 1.5), (-.18, 1.12), (.16, .8), (-.05, .4), (.12, .08)):   # the crack
    p = Vector((x, -.27, z))
    d = p - prev
    m.box((p + prev) / 2, (.075, .05, d.length), 'Ink', None, rot=ry(math.atan2(d.x, d.z)))
    m.box((p + prev) / 2 + Vector((.18, 0, .05)), (.04, .05, d.length * .6), 'Ink', None, rot=ry(math.atan2(d.x, d.z) + .7))
    prev = p

# ---- bells -------------------------------------------------------------------------------
BELL = [(0, .06), (-.03, .17), (-.1, .25), (-.24, .29), (-.5, .325), (-.7, .37), (-.86, .43), (-.96, .5), (-1.0, .5)]
m = prop('Bell', 55)   # crown at the origin
turn(m, BELL, 'Bronze', 24, cap1=False)
turn(m, [(-1.0, .5), (-.97, .45), (-.8, .37), (-.3, .26)], 'BronzeDark', 24, cap0=False)
for z, r, mat in ((-.2, .3, 'Brass'), (-.27, .305, 'Verdigris'), (-.74, .395, 'Brass'), (-.9, .472, 'Hour'), (-.985, .508, 'Brass')):
    turn(m, [(z - .02, r + .006), (z + .02, r)], mat, 24, cap0=False, cap1=False)
m.tube([((-.12, 0, -.02), .05, .05, None), ((-.12, 0, .12), .045, .045, None), ((0, 0, .19), .045, .045, None), ((.12, 0, .12), .045, .045, None),
        ((.12, 0, -.02), .05, .05, None)], 'BronzeDark', 6, ref=(0, 1, 0))
m.tube([((0, 0, -.3), .03, .03, None), ((0, 0, -.9), .04, .04, None)], 'Iron', 6, ref=(1, 0, 0))
m.ellipsoid((0, 0, -.98), (.1, .1, .12), 'Iron', None, 8, 6)

m = prop('BellPost')   # crook behind the bell, whose crown hangs at (0, 0, 2.12)
turn(m, [(0, .42), (.16, .42), (.24, .3)], 'LimeDark', 8, center=(0, .62, 0))
turn(m, [(.2, .13), (1.9, .11)], 'Oak', 8, center=(0, .62, 0))
for z in (.5, 1.2, 1.8):
    turn(m, [(z, .15), (z + .09, .15)], 'Brass', 8, center=(0, .62, 0))
m.tube([((0, .62, 1.8), .11, .11, None), ((0, .6, 2.2), .1, .1, None), ((0, .4, 2.44), .09, .09, None), ((0, .1, 2.46), .08, .08, None), ((0, -.12, 2.36), .06, .06, None)],
       'Oak', 8, ref=(1, 0, 0), tip=((0, -.3, 2.5), None))
m.tube([((0, 0, 2.2), .03, .03, None), ((0, 0, 2.44), .03, .03, None)], 'Iron', 6, ref=(1, 0, 0))

m = prop('BellCage')   # 1.7 x 1.7 x 2.9 m
for z0, z1, s in ((0, .22, 1.7), (2.62, 2.9, 1.7)):
    m.box((0, 0, (z0 + z1) / 2), (s, s, z1 - z0), 'LimeDark', None)
for z in (.25, 2.58):
    m.box((0, 0, z), (1.62, 1.62, .07), 'Brass', None)
for i in range(4):
    r = rz(i * TAU / 4)
    m.box(r @ Vector((.76, -.76, 1.42)), (.18, .18, 2.4), 'Lime', None)
    for k in range(5):
        x = -.5 + k * .25
        m.tube([(r @ Vector((x, -.76, .25)), .035, .035, None), (r @ Vector((x, -.76, 2.6)), .035, .035, None)], 'Iron', 6, ref=r @ Vector((1, 0, 0)))
    m.box(r @ Vector((0, -.76, 1.42)), (1.5, .07, .09), 'BronzeDark', None, rot=r)

m = prop('Chain')   # half a metre, two links
for z, a in ((.125, 0), (.375, math.pi / 2)):
    u = rz(a) @ Vector((1, 0, 0))
    pts = [Vector((0, 0, z)) + u * (.065 * math.cos(t)) + Vector((0, 0, .15 * math.sin(t))) for t in [TAU * k / 10 for k in range(11)]]
    m.tube([(p, .022, .022, None) for p in pts], 'Iron', 5, ref=rz(a) @ Vector((0, 1, 0)), cap0=False, cap1=False)

# ---- signs of the hours: plaques of radius .3 with their back at y = 0 ----------------------
def plaque(name):
    m = prop(name)
    disc(m, (0, 0, 0), .3, 0, -.035, 'Night', 24)
    disc(m, (0, 0, 0), .32, 0, -.06, 'Brass', 24, inner=.285)
    return m


def half(up, r=.15, z=0.0):
    return [(r * math.cos(t), z + (1 if up else -1) * r * math.sin(t)) for t in [math.pi * i / 10 for i in range(11)]]


def rays(m, z, angles, r0, r1, w=.026):
    for a in angles:
        d = Vector((math.sin(a), 0, math.cos(a)))
        m.box(Vector((0, -.05, z)) + d * (r0 + r1) / 2, (w, .03, r1 - r0), 'Hour', None, rot=ry(a))


m = plaque('GlyphDusk')   # the sun goes under
m.box((0, -.05, .035), (.44, .03, .032), 'Hour', None)
wedge(m, (0, 0, 0), half(False, .15, .005), -.035, -.065, 'Hour')
rays(m, .035, [math.pi], .2, .25)
m = plaque('GlyphDawn')   # and comes up
m.box((0, -.05, -.07), (.44, .03, .032), 'Hour', None)
wedge(m, (0, 0, 0), half(True, .125, -.04), -.035, -.065, 'Hour')
rays(m, -.04, [math.radians(a) for a in (-62, -31, 0, 31, 62)], .165, .25)
m = plaque('GlyphNoon')   # full sun
disc(m, (0, 0, 0), .11, -.035, -.065, 'Hour', 16)
rays(m, 0, [i * TAU / 8 for i in range(8)], .145, .235)
m = plaque('GlyphMidnight')   # the moon
for i in range(12):
    a0, a1 = (math.radians(52 + 256 * k / 12) for k in (i, i + 1))
    b0, b1 = (math.radians(68 + 224 * k / 12) for k in (i, i + 1))
    wedge(m, (.03, 0, 0), [(.2 * math.cos(a0), .2 * math.sin(a0)), (.2 * math.cos(a1), .2 * math.sin(a1)),
                           (.155 * math.cos(b1) + .085, .165 * math.sin(b1)), (.155 * math.cos(b0) + .085, .165 * math.sin(b0))], -.035, -.065, 'Hour')

# ---- machines ----------------------------------------------------------------------------
m = prop('RopePost')
turn(m, [(0, .42), (.14, .42), (.2, .3), (.75, .26), (.8, .34), (1.02, .36), (1.12, .24)], 'LimeDark', 10)
for i in range(6):
    z = .28 + i * .085
    m.tube([(Vector((0, 0, z)) + Vector((.31 * math.cos(t), .31 * math.sin(t), .03 * math.sin(t))), .045, .045, None) for t in [TAU * k / 12 for k in range(13)]],
           'Rope', 6, ref=(0, 0, 1), cap0=False, cap1=False)
m.box((0, 0, .92), (1.0, .13, .13), 'Iron', None)
m = prop('Gong')   # frame, 3.4 m
for sx in (1, -1):
    m.box((1.5 * sx, 0, .14), (.6, .95, .28), 'LimeDark', None)
    m.box((1.5 * sx, 0, 1.75), (.24, .26, 3.0), 'Oak', None, rot=ry(.03 * sx))
    for z in (.5, 1.75, 2.95):
        m.box((1.5 * sx, 0, z), (.32, .34, .14), 'Brass', None)
    m.spike((1.44 * sx, 0, 3.3), (.14, 0, 0), (0, .14, 0), (1.95 * sx, 0, 3.75), 'Brass', None)
m.box((0, 0, 3.3), (3.5, .3, .3), 'OakDark', None)
m.box((0, 0, 3.5), (2.6, .22, .12), 'Brass', None)
m = prop('GongDisc', 30)   # hangs from the origin, 2.4 m across
for sx in (1, -1):
    m.tube([((.5 * sx, 0, .1), .03, .03, None), ((.5 * sx, 0, -.36), .03, .03, None)], 'Iron', 6, ref=(1, 0, 0))
C = (0, 0, -1.32)
disc(m, C, 1.2, .07, -.07, 'Bronze', 36)
for f in (1, -1):
    disc(m, C, 1.2, -.05 * f, -.13 * f, 'Brass', 36, inner=1.08)
    disc(m, C, .78, -.06 * f, -.1 * f, 'BronzeDark', 32, inner=.7)
    m.ellipsoid(Vector(C) + Vector((0, -.07 * f, 0)), (.36, .16, .36), 'Brass', None, 16, 8)
    for i in range(12):
        a = i * TAU / 12
        m.box(Vector(C) + Vector((.93 * math.sin(a), -.085 * f, .93 * math.cos(a))), (.07, .04, .16), 'Hour', None, rot=ry(a))

m = prop('Bob', 50)   # crescent blade, centre at the origin
pts = [(1.0 * math.cos(t), .55 + 1.25 * math.sin(t)) for t in [math.radians(200 + 140 * i / 14) for i in range(15)]]
inn = [(.86 * math.cos(t), .75 + .85 * math.sin(t)) for t in [math.radians(205 + 130 * i / 14) for i in range(15)]]
for i in range(14):
    mid = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) for a, b in ((pts[i], inn[i]), (pts[i + 1], inn[i + 1]))]
    for f in (1, -1):
        for quad, mat in (([(pts[i], 0), (pts[i + 1], 0), (mid[1], .13), (mid[0], .13)], 'Brass'), ([(mid[0], .13), (mid[1], .13), (inn[i + 1], .13), (inn[i], .13)], 'Bronze')):
            q = [m.vert((p[0], -d * f, p[1])) for p, d in quad]
            m.face(q, mat, outward=(0, .5 * f, .1))
    q = [m.vert((p[0], d, p[1])) for p, d in ((inn[i], -.13), (inn[i + 1], -.13), (inn[i + 1], .13), (inn[i], .13))]
    m.face(q, 'BronzeDark', outward=(0, 0, -5))
m.ellipsoid((0, 0, -.12), (.3, .24, .3), 'BronzeDark', None, 12, 8)
m.ellipsoid((0, -.2, -.12), (.15, .08, .15), 'Ember', None, 10, 6)
m.ellipsoid((0, .2, -.12), (.15, .08, .15), 'Ember', None, 10, 6)
m.tube([((0, 0, 0), .1, .1, None), ((0, 0, .95), .08, .08, None)], 'Iron', 8, ref=(1, 0, 0))

m = prop('ArrowRack')
turn(m, [(0, .34), (.45, .42), (.9, .36)], 'Oak', 12, cap1=False)
turn(m, [(.9, .36), (.86, .3), (.5, .3)], 'OakDark', 12, cap0=False)
for z, r in ((.14, .375), (.72, .4)):
    turn(m, [(z, r + .02), (z + .08, r + .02)], 'Iron', 12)
for i in range(11):
    a, k = i * 2.4, .05 + .022 * i
    base, tip = Vector((k * math.cos(a), k * math.sin(a), .5)), Vector((1.5 * k * math.cos(a), 1.5 * k * math.sin(a), 1.42 + .07 * math.sin(i * 5)))
    m.tube([(base, .012, .012, None), (tip, .012, .012, None)], 'Rope', 5, ref=(1, 0, 0))
    for r in (0, TAU / 3, 2 * TAU / 3):
        u = Vector((math.cos(a + r), math.sin(a + r), 0))
        for order in (1, -1):
            q = [m.vert(p) for p in (tip, tip - Vector((0, 0, .2)), tip - Vector((0, 0, .24)) + u * .06, tip + Vector((0, 0, .02)) + u * .05)][::order]
            m.face(q, 'Paint' if i % 3 else 'Silk')

m = prop('Gargoyle')   # crouching stone singer, 2.5 m
m.box((0, .05, .16), (1.15, 1.05, .32), 'LimeDark', None)
m.box((0, .05, .36), (1.0, .92, .1), 'Brass', None)
m.ellipsoid((0, .16, .98), (.5, .42, .66), 'LimeDark', None, 14, 10)
m.ellipsoid((0, -.02, 1.02), (.34, .32, .5), 'Lime', None, 12, 8)
for sx in (1, -1):
    m.ellipsoid((.44 * sx, -.12, .68), (.18, .34, .24), 'LimeDark', None, 10, 7)       # haunch
    m.tube([((.42 * sx, -.02, 1.3), .15, .15, None), ((.52 * sx, -.3, .95), .11, .11, None), ((.34 * sx, -.44, .5), .1, .1, None)], 'Lime', 8, ref=(0, 1, 0))
    for k in range(3):
        m.spike((.26 * sx + .08 * k * sx, -.46, .46), (.035, 0, 0), (0, .02, .03), (.26 * sx + .09 * k * sx, -.62, .4), 'LimePale', None)
    wing = [(.3, 1.2), (.72, 2.36), (.98, 1.9), (1.02, 1.3), (.72, .8)]                      # folded wing
    for f in (1, -1):
        q = [m.vert((x * sx, .42 + .03 * f, z)) for x, z in wing]
        m.face(q, 'LimeDark', outward=(0, .42 - f, 1.4))
    m.tube([((.3 * sx, .4, 1.2), .07, .07, None), ((.72 * sx, .4, 2.36), .05, .05, None)], 'Lime', 7, ref=(0, 1, 0), tip=((.82 * sx, .38, 2.56), None))
m.ellipsoid((0, -.24, 1.74), (.4, .42, .36), 'Lime', None, 14, 9)                             # head
m.ellipsoid((0, -.36, 1.92), (.36, .3, .16), 'LimeDark', None, 12, 6)                          # brow
for sx in (1, -1):
    m.ellipsoid((.17 * sx, -.6, 1.84), (.07, .05, .055), 'Hour', None, 8, 5)
    m.spike((.25 * sx, -.16, 1.96), (.1, 0, 0), (0, .09, 0), (.52 * sx, .06, 2.42), 'LimePale', None)
    m.spike((.38 * sx, -.18, 1.74), (0, .1, 0), (0, 0, .13), (.74 * sx, -.02, 1.9), 'Lime', None)
disc(m, (0, -.52, 1.6), .24, 0, -.2, 'LimePale', 16, inner=.17)                                # singing mouth
disc(m, (0, -.52, 1.6), .18, 0, -.06, 'Hour', 14)
turn(m, [(1.18, .3), (1.3, .34), (1.36, .3)], 'Brass', 14, center=(0, -.08, 0), cap0=False, cap1=False)

# ---- treasures ---------------------------------------------------------------------------
m = prop('Tongue', 50)   # the clapper of a bell, .9 m
m.tube([((0, 0, .5), .05, .05, None), ((0, 0, .05), .06, .06, None), ((0, 0, -.2), .1, .1, None)], 'Brass', 10, ref=(1, 0, 0))
m.ellipsoid((0, 0, -.3), (.2, .2, .2), 'Hour', None, 16, 10)
m.tube([((0, 0, -.45), .09, .09, None), ((0, 0, -.58), .06, .06, None)], 'Brass', 10, ref=(1, 0, 0), tip=((0, 0, -.72), None))
m.tube([(Vector((.13 * math.cos(t), 0, .6 + .13 * math.sin(t))), .035, .035, None) for t in [TAU * k / 14 for k in range(15)]], 'Brass', 7, ref=(0, 1, 0), cap0=False, cap1=False)
for i in range(4):
    a = i * TAU / 4
    m.tube([(rz(a) @ Vector((.07, 0, -.08)), .022, .022, None), (rz(a) @ Vector((.22, 0, -.22)), .024, .024, None), (rz(a) @ Vector((.215, 0, -.4)), .022, .022, None),
            (rz(a) @ Vector((.05, 0, -.53)), .02, .02, None)], 'Brass', 6)
m = prop('SunSeal')   # half a sun, the straight edge on the right
wedge(m, (0, 0, 0), [(-.3 * math.sin(t), .3 * math.cos(t)) for t in [math.pi * i / 14 for i in range(15)]], .05, -.05, 'Brass')
wedge(m, (0, 0, 0), [(-.2 * math.sin(t) - .02, .2 * math.cos(t)) for t in [math.pi * i / 12 for i in range(13)]], .075, -.075, 'Hour')
for i in range(5):
    a = -math.radians(18 + 36 * i)
    d = Vector((math.sin(a), 0, math.cos(a)))
    m.spike(d * .29, d.cross(Vector((0, 1, 0))) * .07, (0, .045, 0), d * .5, 'Brass', None)
m = prop('SealSocket')   # on a wall at y = 0
disc(m, (0, 0, 0), .74, 0, -.1, 'LimeDark', 28)
disc(m, (0, 0, 0), .74, -.02, -.16, 'Brass', 28, inner=.64)
disc(m, (0, 0, 0), .4, -.08, -.12, 'Ink', 24)

# ---- furnishing --------------------------------------------------------------------------
m = prop('Candles')   # a cluster on the floor
for x, y, h, r in ((0, 0, .62, .1), (.24, .06, .4, .085), (-.2, .1, .48, .08), (.08, -.22, .28, .09), (-.16, -.16, .2, .075), (.3, -.18, .16, .07)):
    turn(m, [(0, r * 1.25), (.05, r * 1.1), (h - .04, r), (h, r * .82)], 'Wax', 8, center=(x, y, 0))
    m.ellipsoid((x, y, h + .08), (.028, .028, .075), 'Ember', None, 6, 5)
m = prop('Lantern')   # hangs .9 m from its hook
m.tube([((0, 0, 0), .02, .02, None), ((0, 0, -.34), .02, .02, None)], 'Iron', 5, ref=(1, 0, 0))
turn(m, [(-.3, .05), (-.42, .3), (-.46, .3)], 'BronzeDark', 6)
turn(m, [(-.94, .2), (-.9, .26), (-.86, .26)], 'BronzeDark', 6)
turn(m, [(-.84, .15), (-.62, .19), (-.48, .15)], 'Ember', 6)
for i in range(6):
    a = i * TAU / 6 + math.pi / 6
    m.tube([((.24 * math.cos(a), .24 * math.sin(a), -.9), .02, .02, None), ((.27 * math.cos(a), .27 * math.sin(a), -.44), .02, .02, None)], 'Iron', 5, ref=(1, 0, 0))
m = prop('Banner', 60)   # 1.5 x 5 m, hangs from its top edge against a wall
rows = []
for j in range(9):
    z, y = -j * .55, -.12 - .07 * math.sin(j * 1.1)
    rows.append([m.vert((x, y - .05 * math.cos(x * 5 + j), z - (.35 * (1 - abs(x) / .72) if j == 8 else 0))) for x in (-.72, -.56, 0, .56, .72)])
for j in range(8):
    for i in range(4):
        q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
        m.face(q, 'Brass' if i in (0, 3) else ('Cloth' if (j // 2) % 2 == 0 else 'ClothDark'), outward=(0, 5, -j * .55))
m.tube([((-.9, -.12, .04), .05, .05, None), ((.9, -.12, .04), .05, .05, None)], 'Brass', 8, ref=(0, 0, 1))
turn(m, [(-2.5, .3), (-2.42, .26), (-2.1, .16), (-1.92, .13), (-1.86, .05)], 'Silk', 10, center=(0, -.2, 0))

m = prop('Ringer')   # hooded statue leaning on a bell rope, 3.3 m
m.box((0, 0, .2), (1.3, 1.3, .4), 'LimeDark', None)
m.box((0, 0, .44), (1.16, 1.16, .1), 'Brass', None)
turn(m, [(.48, .56), (.9, .5), (1.6, .38), (2.2, .4), (2.5, .27)], 'Lime', 12)
for i in range(9):   # folds of the robe
    a = i * TAU / 9 + .2
    m.tube([(Vector((.55 * math.cos(a), .55 * math.sin(a), .5)), .06, .06, None), (Vector((.38 * math.cos(a), .38 * math.sin(a), 1.7)), .04, .04, None)], 'LimeDark', 6, ref=(0, 0, 1))
m.ellipsoid((0, -.04, 2.72), (.3, .32, .38), 'Lime', None, 14, 9)
m.spike((0, .08, 2.9), (.24, 0, 0), (0, .22, 0), (0, .34, 3.36), 'Lime', None)
m.ellipsoid((0, -.23, 2.68), (.19, .15, .25), 'Ink', None, 12, 8)
for sx in (1, -1):
    m.tube([((.36 * sx, 0, 2.26), .15, .15, None), ((.44 * sx, -.3, 1.95), .15, .15, None), ((.1 * sx, -.5, 2.05 + .2 * sx), .12, .12, None)], 'Lime', 8, ref=(0, 1, 0))
    m.ellipsoid((.05 * sx, -.54, 2.08 + .2 * sx), (.1, .1, .1), 'LimePale', None, 8, 6)
m.tube([((0, -.54, .5), .05, .05, None), ((0, -.54, 3.3), .05, .05, None)], 'Rope', 7, ref=(1, 0, 0))
m = prop('Rubble2')
for i in range(11):
    a, r = i * 2.4, .16 + .075 * i
    s = rng.uniform(.16, .36)
    m.box((r * math.cos(a), r * math.sin(a), s * .4 + .05 * (11 - i) * .5), (s * 1.3, s, s * .8), rng.choice(('Lime', 'LimeDark', 'LimePale')), None,
          rot=Matrix.Rotation(rng.uniform(0, 3), 3, 'Z') @ Matrix.Rotation(rng.uniform(-.5, .5), 3, 'X'))
turn(m, [(.05, .3), (.2, .28), (.5, .16)], 'Bronze', 12, center=(.5, -.3, 0))

bpy.ops.object.select_all(action='DESELECT')
objects = []
for mesh, sharp in made:
    objects.append(mesh.finalize(MATS, None, col, sharp_angle=sharp))
    objects[-1].select_set(True)
OUT.parent.mkdir(parents=True, exist_ok=True)
valid = {p.identifier for p in bpy.ops.export_scene.gltf.get_rna_type().properties}
opts = dict(filepath=str(OUT), export_format='GLB', export_yup=True, use_selection=True, export_materials='EXPORT',
            export_animations=False, export_cameras=False, export_lights=False)
bpy.ops.export_scene.gltf(**{k: v for k, v in opts.items() if k in valid})
print('Exported', OUT, len(made), 'props')

if '--previews' in sys.argv:
    # One sheet: every prop scaled to the same cell.
    per = 8
    for i, o in enumerate(objects):
        lo = Vector((min(c[k] for c in o.bound_box) for k in range(3)))
        hi = Vector((max(c[k] for c in o.bound_box) for k in range(3)))
        k = 1.7 / max(hi - lo)
        o.scale = (k, k, k)
        o.rotation_euler = (0, 0, math.radians(24))
        mid = Matrix.Rotation(math.radians(24), 3, 'Z') @ ((lo + hi) / 2 * k)
        o.location = Vector(((i % per) * 2.1, 0, -(i // per) * 2.1)) - mid
    scene = bpy.context.scene
    rowsn = (len(objects) + per - 1) // per
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
    col.objects.link(cam)
    cam.data.type, cam.data.ortho_scale = 'ORTHO', per * 2.1
    cam.location, cam.rotation_euler = ((per - 1) * 1.05, -20, -(rowsn - 1) * 1.05 + 3), (math.radians(90 - 8.5), 0, 0)
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light, scene.display.shading.color_type = 'STUDIO', 'MATERIAL'
    scene.display.shading.show_cavity = True
    for name, mat in MATS.items():
        mat.diffuse_color = mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value
    scene.render.resolution_x, scene.render.resolution_y = 1760, int(1760 * rowsn / per)
    scene.render.filepath = str(ROOT / 'art' / 'previews' / 'belfry_props.png')
    bpy.ops.render.render(write_still=True)
