"""
HeroQuest - static prop generator for Blender 5.2 (uses rigkit.py).

Outputs
  assets/props/glider.glb   leaf-shaped "samara" glider. Origin = centre of the grip bar,
                            span along X, nose toward +Z in Godot (same frame as the hero).
  assets/props/hill.glb     climbing hill (Hill-col) and boulders (Boulders-col). The -col
                            suffix makes Godot add static trimesh collision on import.

Run from the project root:
  blender --background --factory-startup --python art/blender/build_props.py

Hill layout (Blender axes; Godot -Z = Blender +Y):
  west   sheer ribbed cliff with a ledge every 3 m (climb test, faces the spawn)
  south  long walkable ramp to the summit (under 45 degrees)
  north  steep slope with ridges, east  short steep face
  summit 12 m plateau to glide from; boulders 1-3.5 m around the base and on the slopes
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
import rigkit as rk  # noqa: E402
from rigkit import smoothstep  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'assets' / 'props'


def export(objects, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    path.parent.mkdir(parents=True, exist_ok=True)
    valid = {p.identifier for p in bpy.ops.export_scene.gltf.get_rna_type().properties}
    opts = dict(filepath=str(path), export_format='GLB', export_yup=True, use_selection=True,
                export_materials='EXPORT', export_animations=False, export_cameras=False, export_lights=False)
    bpy.ops.export_scene.gltf(**{k: v for k, v in opts.items() if k in valid})
    print('Exported', path)


# ----------------------------------------------------------------------------
# Glider
# ----------------------------------------------------------------------------
scene = rk.reset_scene()
col = scene.collection
MATS = rk.make_materials({'Canopy': (.06, .6, .6), 'CanopyUnder': (.04, .34, .42), 'Vein': (1, .7, .25),
                          'Trim': (.94, .18, .14), 'Frame': (.5, .3, .16), 'Grip': (.55, .26, .14)},
                         rough={'Vein': .35}, metal={'Vein': .5})
SPAN, CHORD, LIFT = 1.2, .95, .56   # half span, chord, canopy height above the bar


def outline(x):
    """Leaf outline: front and back edge (Blender y, front is -y) at span position x."""
    k = max(0.0, 1 - abs(x / SPAN) ** 1.8) ** .55
    return -.55 * CHORD * k, .45 * CHORD * k


def canopy_z(x, y):
    front, back = outline(x)
    mid, half = (front + back) / 2, max(1e-3, (back - front) / 2)
    camber = .07 * max(0.0, 1 - ((y - mid) / half) ** 2)
    return LIFT + .2 * (1 - (x / SPAN) ** 2) + camber


glider = rk.MeshBuilder('Glider')
NX, NY = 28, 8
top, bottom = {}, {}
for i in range(NX + 1):
    x = -SPAN + 2 * SPAN * i / NX
    front, back = outline(x)
    for j in range(NY + 1):
        y = front + (back - front) * j / NY
        z = canopy_z(x, y)
        top[i, j] = glider.vert((x, y, z + .012))
        bottom[i, j] = glider.vert((x, y, z - .012))
for i in range(NX):
    for j in range(NY):
        glider.face([top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1]], 'Canopy')
        glider.face([bottom[i, j + 1], bottom[i + 1, j + 1], bottom[i + 1, j], bottom[i, j]], 'CanopyUnder')
rim = [(i, 0) for i in range(NX + 1)] + [(NX, j) for j in range(1, NY + 1)] + \
      [(i, NY) for i in range(NX - 1, -1, -1)] + [(0, j) for j in range(NY - 1, 0, -1)]
for a, b in zip(rim, rim[1:] + rim[:1]):
    glider.face([top[a], bottom[a], bottom[b], top[b]], 'Trim', outward=(0, 0, LIFT + .1))
# Trim piping along the outline, gold veins on top
glider.tube([((-SPAN + 2 * SPAN * i / NX, outline(-SPAN + 2 * SPAN * i / NX)[0],
               canopy_z(-SPAN + 2 * SPAN * i / NX, outline(-SPAN + 2 * SPAN * i / NX)[0]) + .005), .016, .016, None)
             for i in range(NX + 1)], 'Trim', 6, cap0=False, cap1=False)
glider.tube([((0, y, canopy_z(0, y) + .02), .014, .014, None)
             for y in [outline(0)[0] + (outline(0)[1] - outline(0)[0]) * t / 8 for t in range(9)]], 'Vein', 6)
for sx in (1, -1):
    for x_end, y_end in ((.95, -.18), (.7, .22), (.45, -.38)):
        pts = []
        for t in range(6):
            u = t / 5
            x, y = sx * x_end * u, (y_end * u ** 1.4) - .05 * (1 - u)
            pts.append(((x, y, canopy_z(x, y) + .018), .011, .011, None))
        glider.tube(pts, 'Vein', 6)
# Frame: grip bar, struts up to the canopy
glider.tube([((-.4, 0, 0), .022, .022, None), ((.4, 0, 0), .022, .022, None)], 'Frame', 10, ref=(0, 0, 1))
for sx in (1, -1):
    glider.tube([((sx * .27 - .05, 0, 0), .027, .027, None), ((sx * .27 + .05, 0, 0), .027, .027, None)],
                'Grip', 10, ref=(0, 0, 1))
    glider.tube([((sx * .36, 0, 0), .016, .016, None), ((sx * .55, .02, canopy_z(sx * .55, .02) - .01), .014, .014, None)],
                'Frame', 8)
glider.tube([((0, 0, 0), .018, .018, None), ((0, .02, canopy_z(0, .02) - .01), .016, .016, None)], 'Frame', 8)
glider_obj = glider.finalize(MATS, None, col)
export([glider_obj], OUT / 'glider.glb')

# ----------------------------------------------------------------------------
# Climbing hill
# ----------------------------------------------------------------------------
scene = rk.reset_scene()
col = scene.collection
MATS = rk.make_materials({'Grass': (.43, .66, .31), 'GrassDark': (.33, .54, .27), 'Rock': (.6, .58, .55),
                          'RockDark': (.46, .45, .44), 'Moss': (.38, .58, .24)})
TOP_H, PLATEAU = 12.0, 4.0
# Direction (Blender angle) and slope width: the horizontal distance over which the hill drops.
FACES = [(math.pi, 4.2), (-math.pi / 2, 21.0), (math.pi / 2, 9.0), (0.0, 6.0)]


def slope_width(phi):
    num = den = 0.0
    for angle, width in FACES:
        k = max(0.0, math.cos(phi - angle)) ** 3 + 1e-4
        num += k * width
        den += k
    return num / den


def noise(x, y):
    return (.5 * math.sin(.43 * x + 1.3) * math.sin(.37 * y + .4) + .3 * math.sin(.9 * x - .6 * y + 2.1)
            + .15 * math.sin(1.9 * x + 1.3 * y))


def height(x, y):
    r, phi = math.hypot(x, y), math.atan2(y, x)
    w = slope_width(phi)
    t = max(0.0, (r - PLATEAU) / w)
    h = TOP_H * (1 - smoothstep(0, 1, t))
    steep = max(0.0, min(1.0, (11 - w) / 6))
    band = smoothstep(0, .12, t) * (1 - smoothstep(.88, 1, t))
    if steep > 0 and band > 0:
        # Ledges every 3 m to rest on, and vertical ribs to climb along.
        step = 3 * (math.floor(h / 3) + smoothstep(.3, .7, (h / 3) % 1))
        h += (step - h) * .8 * steep * band
        h += .55 * abs(math.sin(phi * 13 + .7 * math.sin(r * .6))) * steep * band * (1 + .4 * noise(x, y))
    h += .35 * noise(x, y) * smoothstep(0, 1.5, h) + .5 * smoothstep(-.4, .4, -t) * math.sin(x * .8) * math.sin(y * .7)
    return h if h > .03 else -.08   # dip under the floor outside the footprint


hill = rk.MeshBuilder('Hill-col')
X0, X1, Y0, Y1, STEP = -15.0, 15.0, -27.0, 13.0, .4
nx, ny = int((X1 - X0) / STEP), int((Y1 - Y0) / STEP)
grid = {}
for i in range(nx + 1):
    for j in range(ny + 1):
        x, y = X0 + i * STEP, Y0 + j * STEP
        grid[i, j] = hill.vert((x, y, height(x, y)))
for i in range(nx):
    for j in range(ny):
        quad = [grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]]
        pts = [hill.v[k] for k in quad]
        if max(p.z for p in pts) < 0:
            continue
        n = rk.newell(pts).normalized()
        c = sum(pts, Vector()) / 4
        if n.z < .72:
            strata = math.floor(c.z / 1.1 + .3 * math.sin(c.x * .5 + c.y * .4)) % 3 == 0
            mat = 'RockDark' if strata else 'Rock'   # layered rock bands across the cliffs
        elif c.z > TOP_H - .9:
            mat = 'Moss'
        else:
            mat = 'GrassDark' if noise(c.x * .45, c.y * .45) > .35 else 'Grass'
        hill.face(quad, mat)
hill_obj = hill.finalize(MATS, None, col, sharp_angle=55)

# Boulders: (x, y, size). Big ones at the cliff foot double as climbing practice.
BOULDERS = [(-11.5, -2.5, 3.3), (-12.5, 4.5, 2.2), (-10.5, -9.5, 2.8), (-13, -14, 1.6), (-6, -15, 2.0),
            (3.5, -19, 2.4), (-2.5, -23, 1.4), (9, -12, 1.8), (10.5, 3, 2.2), (6, 10, 1.6), (-4, 10.5, 2.4),
            (-8.5, 8, 1.3), (2, -8, 1.2), (-2, 4, 1.0)]
rocks = rk.MeshBuilder('Boulders-col')
for k, (x, y, s) in enumerate(BOULDERS):
    base = height(x, y)
    centre = Vector((x, y, base + .45 * s))
    rot = Matrix.Rotation(k * 1.7, 3, 'Z')

    def lumpy(p, d, k=k, base=base, s=s):
        p = p + d * (rk.bumps(p * (1.4 / s), .09 * s) + .05 * s * math.sin(5 * d.x + k) * math.sin(4 * d.y))
        return Vector((p.x, p.y, max(p.z, base - .3)))

    rocks.ellipsoid(centre, (s * 1.1, s * .85, s * .72), 'Rock' if k % 3 else 'RockDark', None, 16, 10,
                    rot=rot, post=lumpy)
    if k % 2 == 0:
        rocks.ellipsoid(centre + Vector((0, 0, .5 * s)), (s * .75, s * .6, s * .28), 'Moss', None, 12, 6,
                        rot=rot, keep=lambda d: d.z > .15, post=lumpy)
rocks_obj = rocks.finalize(MATS, None, col, sharp_angle=60)
export([hill_obj, rocks_obj], OUT / 'hill.glb')
print('Done')
