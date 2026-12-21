"""
HeroQuest - prop kit of the Breathless Vault for Blender 5.2 (uses rigkit.py).

Output: assets/props/vault.glb, one static mesh per prop. scripts/Dungeon/VaultKit.cs looks
them up by name and maps the material names to shaders/vault_prop.gdshader.

Run from the project root:
  blender --background --factory-startup --python art/blender/build_vault_props.py

Fronts face -Y (Godot +Z). Origins sit where the prop is placed: on the floor for standing
props, at the hinge for the iris petal, at the axle for rotors, at the hook for the chimes.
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

OUT = Path(__file__).resolve().parents[2] / 'assets' / 'props' / 'vault.glb'
col = rk.reset_scene().collection
MATS = rk.make_materials({
    'Stone': (.60, .62, .58), 'StoneDark': (.30, .36, .40), 'StonePale': (.82, .79, .66), 'Jade': (.25, .95, .82),
    'Gold': (.95, .66, .24), 'Teal': (.09, .47, .47), 'Indigo': (.1, .19, .34), 'Paint': (.83, .22, .16), 'Ink': (.07, .06, .1),
    'Silk': (.96, .9, .7), 'Wood': (.42, .26, .16), 'Iron': (.23, .24, .3), 'Clay': (.72, .42, .26), 'ClayDark': (.5, .27, .19),
    'Leaf': (.36, .58, .2), 'LeafDark': (.17, .36, .17), 'Core': (.3, 1, .95), 'Heart': (.94, .2, .25), 'Ember': (1, .5, .12)},
    metal={'Gold': .5, 'Iron': .3})
rng = random.Random(7)
made = []


def prop(name, sharp=40):
    m = rk.MeshBuilder(name)
    made.append((m, sharp))
    return m


def rz(a):
    return Matrix.Rotation(a, 3, 'Z')


def turn(m, rows, mat, segs=8, center=(0, 0, 0), cap0=True, cap1=True, spin=None):
    """Lathe around Z: rows of (z, radius). spin rotates the polygon so a flat side faces front."""
    c, a = Vector(center), math.pi / segs if spin is None else spin
    m.tube([(c + Vector((0, 0, z)), r, r, None) for z, r in rows], mat, segs, ref=(math.cos(a), math.sin(a), 0), cap0=cap0, cap1=cap1)


def swirl(m, center, u, v, radius, turns, width, mat, lift=.02, steps=26):
    """Flat carved wind spiral in the plane spanned by u and v."""
    c, u, v = Vector(center), Vector(u).normalized(), Vector(v).normalized()
    n = u.cross(v).normalized() * lift
    prev = None
    for i in range(steps + 1):
        t = i / steps
        a, r = TAU * turns * t, radius * (.12 + .88 * t)
        d = u * math.cos(a) + v * math.sin(a)
        w = width * (.45 + .55 * math.sin(math.pi * min(1, t * 1.15)))
        row = [m.vert(c + d * (r - w / 2) + n), m.vert(c + d * (r + w / 2) + n)]
        if prev:
            m.face([prev[0], prev[1], row[1], row[0]], mat, outward=c - n * 40)
        prev = row


# ---- architecture ------------------------------------------------------------------------
m = prop('ColumnBase')
turn(m, [(0, .82), (.2, .82), (.2, .74), (.55, .7), (.62, .62)], 'StoneDark')
turn(m, [(.6, .66), (.72, .66)], 'Gold')
turn(m, [(.72, .58), (1, .5)], 'Stone')
m = prop('ColumnShaft')   # one metre, stretched in the engine
turn(m, [(0, .5), (1, .5)], 'Stone', cap0=False, cap1=False)
m = prop('ColumnCap')
turn(m, [(0, .5), (.18, .5), (.4, .62)], 'Stone')
turn(m, [(.36, .66), (.46, .66)], 'Gold')
turn(m, [(.46, .64), (.8, .92), (1, .92)], 'StoneDark')
for i in range(4):
    a = i * TAU / 4
    m.ellipsoid(rz(a) @ Vector((0, -.8, .74)), (.11, .07, .11), 'Jade', None, 8, 5, rot=rz(a))

m = prop('Arch')   # frames a 3 x 4 m opening through a 2 m wall
for sx in (1, -1):
    m.box((1.72 * sx, 0, .35), (.62, 2.44, .7), 'StoneDark', None)
    m.box((1.7 * sx, 0, .76), (.56, 2.38, .12), 'Gold', None)
    for i in range(5):
        m.box((1.69 * sx, 0, 1.13 + i * .62), (.5 if i % 2 else .56, 2.3 + .06 * (i % 2), .6), 'Stone', None)
    m.box((1.72 * sx, 0, 4.06), (.7, 2.4, .3), 'StonePale', None)
    for f in (1, -1):
        for i in range(3):
            m.box((1.72 * sx, 1.18 * f, 1.5 + i * .82), (.13, .07, .46), 'Jade', None)
for i in range(7):   # shallow voussoirs over the lintel
    a = (i - 3) * .21
    c = Vector((math.sin(a) * 3.3, 0, 1.62 + math.cos(a) * 3.3))
    m.box(c, (.66, 2.3 + .07 * (i % 2), .74), 'Stone' if i % 2 else 'StonePale', None, rot=Matrix.Rotation(a, 3, 'Y'))
m.box((0, 0, 4.16), (3.3, 2.2, .3), 'StoneDark', None)
for f in (1, -1):   # keystone owl, the vault's watchman
    r = rz(0 if f > 0 else math.pi)

    def at(x, y, z, r=r):
        return r @ Vector((x, y, z))
    m.ellipsoid(at(0, -1.2, 4.95), (.46, .2, .5), 'StonePale', None, 14, 8, rot=r)
    for sx in (1, -1):
        m.ellipsoid(at(.19 * sx, -1.36, 5.02), (.16, .06, .16), 'StoneDark', None, 12, 6, rot=r)
        m.ellipsoid(at(.19 * sx, -1.4, 5.02), (.085, .05, .085), 'Jade', None, 10, 6, rot=r)
        m.spike(at(.24 * sx, -1.24, 5.25), r @ Vector((.13, 0, .05 * sx)), r @ Vector((0, .06, 0)), at(.52 * sx, -1.2, 5.68), 'StonePale', None)
    m.spike(at(0, -1.36, 5.0), r @ Vector((.07, 0, 0)), r @ Vector((0, .05, .05)), at(0, -1.52, 4.72), 'Gold', None)

m = prop('GateSlab')
m.box((0, 0, 2), (3, .34, 4), 'StoneDark', None)
for f in (1, -1):
    for sx in (1, -1):
        m.box((1.38 * sx, -.19 * f, 2), (.2, .06, 4), 'Gold', None)
        for i in range(4):
            m.box((1.08 * sx, -.2 * f, .5 + i), (.24, .07, .8), 'Stone', None)
    for z in (.1, 3.9):
        m.box((0, -.19 * f, z), (2.6, .06, .2), 'Gold', None)
    c = Vector((0, -.2 * f, 2))
    m.tube([(c - Vector((0, .04 * f, 0)), .92, .92, None), (c + Vector((0, .05 * f, 0)), .86, .86, None)], 'Stone', 24, ref=(1, 0, 0))
    swirl(m, c - Vector((0, .05 * f, 0)), (f, 0, 0), (0, 0, 1), .74, 2.1, .13, 'Jade')

m = prop('VentRing', 50)   # radius 1, scaled in the engine
ring = [(-.02, 1.16), (.1, 1.16), (.13, 1.06), (.1, .98), (-.02, .98)]
turn(m, ring[:3], 'StoneDark', 24, cap0=False, cap1=False)
turn(m, ring[2:], 'Gold', 24, cap0=False, cap1=False)
for i in range(6):
    a = i * TAU / 12
    m.box((0, 0, .035), (2, .055, .05), 'Iron', None, rot=rz(a))
turn(m, [(.03, .2), (.09, .18)], 'Gold', 12)
for i in range(12):
    a = i * TAU / 12
    m.box(rz(a) @ Vector((0, -1.09, .12)), (.12, .07, .035), 'Jade', None, rot=rz(a))

m = prop('IrisPetal')   # hinge at the origin on the rim, tip 3 m away at the centre (+Y)
half = 3.0 * math.tan(math.pi / 8)
pts = [(-half, 0), (half, 0), (0, 3.0)]
for z0, z1, inset, mat in ((0, .16, 0, 'StoneDark'), (.16, .2, .16, 'Gold'), (.2, .23, .26, 'Teal')):
    k = 1 - inset
    cy = 1.0
    ring3 = [(x * k, cy + (y - cy) * k) for x, y in pts]
    low, top = ([m.vert((x, y, z)) for x, y in ring3] for z in (z0, z1))
    m.face(top, mat, outward=(0, cy, -9))
    m.face(low, mat, outward=(0, cy, 9))
    for i in range(3):
        j = (i + 1) % 3
        m.face([low[i], low[j], top[j], top[i]], mat, outward=(0, cy, (z0 + z1) / 2))
swirl(m, (0, .85, .23), (1, 0, 0), (0, 1, 0), .5, 1.6, .1, 'Jade', lift=.012)
m.spike((0, 1.62, .23), (.07, 0, 0), (0, .5, 0), (0, 1.7, .3), 'Gold', None)

# ---- furniture ---------------------------------------------------------------------------
m = prop('Brazier')
for i in range(3):
    a = i * TAU / 3
    foot, knee, top = (rz(a) @ Vector(p) for p in ((0, -.42, 0), (0, -.2, .45), (0, -.36, .95)))
    m.tube([(foot, .05, .05, None), (knee, .035, .035, None), (top, .045, .045, None)], 'Iron', 6)
    m.ellipsoid(foot + Vector((0, 0, .03)), (.08, .08, .05), 'Gold', None, 8, 4)
turn(m, [(.72, .1), (.8, .3), (.98, .47), (1.06, .48)], 'Iron', 10, cap1=False)
turn(m, [(1.02, .51), (1.1, .5)], 'Gold', 10, cap0=False, cap1=False)
m.ellipsoid((0, 0, 1.0), (.42, .42, .1), 'Ember', None, 10, 5)
for i in range(6):
    a = i * 2.4
    m.spike((.22 * math.cos(a), .22 * math.sin(a), 1.04), (.06, 0, 0), (0, .06, 0), (.16 * math.cos(a), .16 * math.sin(a), 1.2), 'Ink', None)

m = prop('Urn')
turn(m, [(0, .17), (.05, .2), (.2, .3), (.38, .34), (.55, .27), (.62, .17)],
     ['Clay', 'Clay', 'ClayDark', 'Clay', 'Clay'], 12, cap1=False)
turn(m, [(.62, .17), (.7, .16), (.72, .23), (.76, .22)], ['ClayDark', 'Gold', 'Gold'], 12)
turn(m, [(.35, .352), (.41, .35)], 'Teal', 12, cap0=False, cap1=False)
for i in range(6):
    a = i * TAU / 6
    m.spike(rz(a) @ Vector((0, -.345, .38)), rz(a) @ Vector((.05, 0, 0)), (0, 0, .05), rz(a) @ Vector((0, -.38, .38)), 'Gold', None)

m = prop('Tablet')
m.box((0, .02, .12), (1.05, .62, .24), 'StoneDark', None)
tilt = Matrix.Rotation(-.16, 3, 'X')
m.box((0, .06, .78), (.86, .2, 1.18), 'Stone', None, rot=tilt)
m.box((0, -.06, .8), (.68, .06, .96), 'Ink', None, rot=tilt)
m.box((0, .05, 1.4), (.98, .28, .12), 'Gold', None, rot=tilt)
for i in range(5):
    m.box((rng.uniform(-.05, .05), -.12 + .026 * i, 1.12 - .16 * i), (.5 - .07 * (i % 3), .03, .045), 'Jade', None, rot=tilt)

m = prop('Guardian')   # hooded owl with folded wings, 3.4 m
m.box((0, 0, .22), (1.7, 1.4, .44), 'StoneDark', None)
m.box((0, 0, .5), (1.5, 1.2, .14), 'Gold', None)
turn(m, [(.55, .56), (1.2, .5), (2.0, .6), (2.35, .46)], 'Stone', 10)
m.ellipsoid((0, -.06, 2.72), (.5, .46, .46), 'StonePale', None, 14, 9)
for sx in (1, -1):
    for i in range(4):
        m.ellipsoid(((.5 + .035 * i) * sx, .04 + .1 * i, 1.72 - .17 * i), (.15, .3 - .02 * i, .82 - .05 * i), 'StoneDark' if i % 2 else 'Stone', None,
                    10, 7, rot=Matrix.Rotation(-.1 * sx, 3, 'Y'))
    m.ellipsoid((.19 * sx, -.43, 2.78), (.18, .08, .18), 'StoneDark', None, 12, 6)
    m.ellipsoid((.19 * sx, -.49, 2.78), (.09, .05, .09), 'Jade', None, 10, 6)
    m.spike((.27 * sx, -.12, 3.02), (.16, 0, .05 * sx), (0, .1, 0), (.62 * sx, -.02, 3.5), 'StonePale', None)
    for i in range(3):
        m.spike(((.18 + .09 * i) * sx, -.5, .62), (.04, 0, 0), (0, .05, .05), ((.19 + .1 * i) * sx, -.72, .57), 'Gold', None)
m.spike((0, -.45, 2.76), (.08, 0, 0), (0, .06, .06), (0, -.66, 2.45), 'Gold', None)
swirl(m, (0, -.57, 1.62), (1, 0, 0), (0, 0, 1), .32, 1.8, .07, 'Jade')

m = prop('Rubble')
for i in range(15):
    a, r = i * 2.4, .16 * i ** .72
    s = rng.uniform(.2, .55) * (1.15 - r * .35)
    rot = Matrix.Rotation(rng.uniform(-.6, .6), 3, 'X') @ rz(rng.uniform(0, 3))
    m.box((math.cos(a) * r, math.sin(a) * r, max(.1, .5 - r * .38) * s), (s * 1.25, s, s * .8), rng.choice(['Stone', 'StoneDark', 'StonePale']), None, rot=rot)

m = prop('Chimes')   # hangs 3 m from its hook
m.tube([((0, 0, 0), .025, .025, None), ((0, 0, -1.2), .025, .025, None)], 'Iron', 5, ref=(1, 0, 0))
turn(m, [(-1.32, .5), (-1.24, .52), (-1.2, .1)], ['Gold', 'Teal'], 12)
for i in range(6):
    a = i * TAU / 6
    d, n = Vector((.4 * math.cos(a), .4 * math.sin(a), 0)), .75 + .16 * ((i * 5) % 6)
    m.tube([(d + Vector((0, 0, -1.3)), .008, .008, None), (d + Vector((0, 0, -1.5)), .008, .008, None)], 'Iron', 4, ref=(1, 0, 0))
    m.tube([(d + Vector((0, 0, -1.5)), .055, .055, None), (d + Vector((0, 0, -1.5 - n)), .055, .055, None)], 'Gold', 8, ref=(1, 0, 0))
    m.tube([(d + Vector((0, 0, -1.62)), .064, .064, None), (d + Vector((0, 0, -1.7)), .064, .064, None)], 'Paint', 8, ref=(1, 0, 0))

m = prop('Vines', 60)   # 2 x 2 m climbing patch, back against the wall at y = 0
for k in range(6):
    x = -.85 + .34 * k
    pts = [Vector((x + .13 * math.sin(k * 2.2 + j * 1.1), -.035 - .012 * (j % 2), 1.02 - .34 * j)) for j in range(7)]
    m.tube([(p, .026, .022, None) for p in pts], 'Wood', 5, ref=(1, 0, 0))
    for j, p in enumerate(pts):
        for s in (1, -1):
            if rng.random() < .16:
                continue
            a = rng.uniform(-.7, .5)
            out = Vector((s * math.cos(a), -.34, math.sin(a))).normalized() * rng.uniform(.17, .27)
            side = out.cross(Vector((0, -1, 0))).normalized() * out.length * .42
            mid = p + out * .5 + Vector((0, -.03, 0))
            for quad in ([p, mid + side, p + out, mid - side],):
                mat = rng.choice(['Leaf', 'Leaf', 'LeafDark'])
                m.face([m.vert(q) for q in quad], mat, outward=p + Vector((0, 3, 0)))

# ---- puzzle pieces -----------------------------------------------------------------------
m = prop('VaneBase')
turn(m, [(0, .5), (.14, .5), (.14, .4), (.24, .36)], ['StoneDark', 'Gold', 'StoneDark'], 12)
turn(m, [(.24, .11), (.42, .09)], 'Iron', 8)
m = prop('VaneSail')   # turns about Z; the sail lies along X
turn(m, [(.36, .13), (.46, .13)], 'Gold', 8)
turn(m, [(.46, .06), (2.42, .045)], 'Wood', 8)
turn(m, [(2.42, .09), (2.62, .0001)], 'Gold', 6)
N = 12
for face in (1, -1):
    rows = []
    for i in range(N + 1):
        x = -1.02 + 2.04 * i / N
        bow = .05 + .0 * x
        rows.append([m.vert((x, -bow * face, z)) for z in (.56 + .1 * abs(x), .7 + .1 * abs(x), 2.02 - .14 * x * x, 2.2 - .14 * x * x)])
    for i in range(N):
        for j in range(3):
            q = [rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1]]
            m.face(q, ('Gold' if i in (0, N - 1) or j != 1 else 'Teal' if (i // 2) % 2 else 'Indigo'), outward=(0, face, 1.3))
    for sx in (1, -1):   # chevrons show which way the sail throws the wind
        for i in range(2):
            c = Vector(((.3 + .34 * i) * sx, -.07 * face, 1.32))
            for up in (1, -1):
                m.box(c + Vector((0, 0, .14 * up)), (.09, .035, .34), 'Jade', None, rot=Matrix.Rotation(.62 * up * sx, 3, 'Y'))
for sx in (1, -1):
    m.tube([((1.02 * sx, 0, .62), .06, .06, None), ((1.02 * sx, 0, 2.1), .045, .045, None)], 'Wood', 7, ref=(1, 0, 0))

m = prop('WheelPost')
turn(m, [(0, .42), (.16, .42), (.16, .3), (.3, .24)], ['StoneDark', 'Gold', 'StoneDark'], 10)
turn(m, [(.3, .1), (1.62, .07)], 'Wood', 8)
m.ellipsoid((0, 0, 1.62), (.12, .14, .12), 'Gold', None, 8, 6)
m = prop('WheelRotor')   # pinwheel, axle at the origin along Y
for i in range(8):
    a = i * TAU / 8
    R = Matrix.Rotation(a, 3, 'Y')
    pts = [Vector(p) for p in ((0, -.05, 0), (.17, -.02, .3), (.1, -.05, .78), (-.18, -.2, .62), (-.06, -.13, .28))]
    for order in (pts, pts[::-1]):
        m.face([m.vert(R @ p) for p in order], ('Paint', 'Silk', 'Teal', 'Gold')[i % 4])
m.ellipsoid((0, -.1, 0), (.11, .1, .11), 'Gold', None, 10, 6)
m.ellipsoid((0, -.19, 0), (.055, .05, .055), 'Core', None, 8, 5)

m = prop('DriftStone')   # 1.7 m wide, 1.35 m tall
m.box((0, 0, .1), (1.46, 1.46, .2), 'Core', None)
m.box((0, 0, .7), (1.7, 1.7, 1.06), 'Stone', None)
m.box((0, 0, 1.27), (1.56, 1.56, .12), 'StoneDark', None)
for i in range(4):
    R = rz(i * TAU / 4)
    for sx in (1, -1):
        m.box(R @ Vector((.77 * sx, -.86, .7)), (.14, .05, 1.06), 'Gold', None, rot=R)
    m.box(R @ Vector((0, -.86, 1.17)), (1.4, .05, .12), 'Gold', None, rot=R)
    swirl(m, R @ Vector((0, -.85, .62)), R @ Vector((1, 0, 0)), (0, 0, 1), .37, 1.8, .085, 'Jade')
swirl(m, (0, 0, 1.33), (1, 0, 0), (0, 1, 0), .6, 2.1, .12, 'Jade')

m = prop('DriftPlate')
m.box((0, 0, .02), (1.9, 1.9, .04), 'StoneDark', None)
m.box((0, 0, .045), (1.62, 1.62, .02), 'Gold', None)
m.box((0, 0, .055), (1.46, 1.46, .02), 'Ink', None)
swirl(m, (0, 0, .066), (1, 0, 0), (0, 1, 0), .58, 2.1, .13, 'Core', lift=.006)

m = prop('ResetStone')
turn(m, [(0, .36), (.1, .36), (.1, .26), (.7, .2)], ['Gold', 'StoneDark', 'StoneDark'], 8)
m.ellipsoid((0, 0, .98), (.27, .27, .29), 'Paint', None, 8, 6)
turn(m, [(.7, .24), (.78, .24)], 'Gold', 8)
swirl(m, (0, -.262, 1.0), (1, 0, 0), (0, 0, 1), .15, 1.5, .045, 'Silk')

# ---- treasures ---------------------------------------------------------------------------
m = prop('Seed')   # a winged seed of wind
m.ellipsoid((0, 0, -.2), (.15, .13, .2), 'Core', None, 8, 7)
turn(m, [(-.06, .155), (0, .15)], 'Gold', 8)
for sx in (1, -1):
    outline = [(0, .02), (.14, .1), (.36, .36), (.4, .62), (.24, .74), (.09, .5)]
    pts = [Vector((x * sx, .03 * math.sin(4 * z), z)) for x, z in outline]
    for order in (pts, pts[::-1]):
        m.face([m.vert(p) for p in order], 'Core')
    m.tube([(p, .016, .016, None) for p in pts[1:5]], 'Gold', 5)

def heart(m, scale, mat, y=.0, depth=.42):
    """Faceted heart in the XZ plane."""
    N = 22
    edge = []
    for i in range(N):
        a = i * TAU / N
        edge.append(Vector((16 * math.sin(a) ** 3, 0, 13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a) + 2)) / 17 * scale)
    for f in (1, -1):
        rim, mid = [m.vert(p + Vector((0, y, 0))) for p in edge], [m.vert(p * .62 + Vector((0, y - depth * scale * f, .02 * scale))) for p in edge]
        for i in range(N):
            j = (i + 1) % N
            m.face([rim[i], rim[j], mid[j], mid[i]], mat, outward=(0, y, 0))
        m.face(mid if f < 0 else mid[::-1], mat, outward=(0, y, 0))


m = prop('Heart')
heart(m, .2, 'Heart')
m = prop('HeartVessel')
heart(m, .42, 'Heart')
for sx in (1, -1):
    m.tube([((.0, 0, -.62), .05, .05, None), ((.3 * sx, 0, -.42), .05, .05, None), ((.52 * sx, 0, -.02), .045, .045, None),
            ((.56 * sx, 0, .34), .03, .03, None)], 'Gold', 7, tip=((.44 * sx, 0, .6), None))
turn(m, [(-.8, .22), (-.74, .24), (-.6, .06)], 'Gold', 10)
m = prop('BreathVessel')
m.ellipsoid((0, 0, 0), (.26, .2, .4), 'Core', None, 8, 8)
for i in range(4):
    a = i * TAU / 4 + TAU / 8
    pts = [Vector((.06, 0, -.5)), Vector((.3, 0, -.2)), Vector((.33, 0, .15)), Vector((.12, 0, .5))]
    m.tube([(rz(a) @ p, .03, .03, None) for p in pts], 'Gold', 6)
turn(m, [(-.72, .22), (-.66, .24), (-.48, .06)], 'Gold', 10)
m.spike((0, 0, .42), (.07, 0, 0), (0, .07, 0), (0, 0, .7), 'Gold', None)

bpy.ops.object.select_all(action='DESELECT')
for mesh, sharp in made:
    mesh.finalize(MATS, None, col, sharp_angle=sharp).select_set(True)
OUT.parent.mkdir(parents=True, exist_ok=True)
valid = {p.identifier for p in bpy.ops.export_scene.gltf.get_rna_type().properties}
opts = dict(filepath=str(OUT), export_format='GLB', export_yup=True, use_selection=True, export_materials='EXPORT',
            export_animations=False, export_cameras=False, export_lights=False)
bpy.ops.export_scene.gltf(**{k: v for k, v in opts.items() if k in valid})
print('Exported', OUT, len(made), 'props')
