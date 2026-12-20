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
MATS = rk.make_materials({'Jade': (.03,.63,.59), 'Peacock': (.045,.4,.49), 'Indigo': (.06,.15,.27),
                          'Gold': (1,.71,.25), 'Silk': (1,.9,.64), 'Lacquer': (.85,.125,.085),
                          'Walnut': (.29,.12,.085), 'Crystal': (.07,.95,1)},
                         rough={'Gold': .32}, metal={'Gold': .46})
SPAN, LIFT = 1.71, .65
frame = rk.MeshBuilder('Yoke')


def rod(mesh, a, b, radius, mat, end=None):
    mesh.tube([(a, radius, radius, None), (b, end or radius, end or radius, None)], mat, 8)


rod(frame, (-.425,0,0), (.425,0,0), .022, 'Walnut')
objects = []
for sx in (1,-1):
    for x in (.202,.334,.4):
        rod(frame, (sx*(x-.012),0,0), (sx*(x+.012),0,0), .029, 'Gold')
    rod(frame, (sx*.36,0,0), (sx*.17,0,LIFT-.06), .019, 'Walnut')
    rod(frame, (sx*.396,0,0), (sx*.36,0,.123), .025, 'Gold', .013)
    rod(frame, (sx*.36,0,.055), (0,0,LIFT-.11), .009, 'Gold')
    # Local origin on the hinge. The two sails fold independently in Godot.
    wing = rk.MeshBuilder('Port' if sx>0 else 'Starboard')

    def sail(u,v):
        chord = 1.17 - .54*u*u - .39*u**9
        scallop = .125 * math.sin(math.pi*6*u)**2
        y = -.64 + .66*u**1.65 + v*chord + (.09-scallop)*v**3
        z = .172*math.sin(math.pi*v) - .31*u**1.34 - .18*(v-.26)**2
        z += .038*math.sin(math.pi*6*u)**2 * v - .1*u**8
        return (sx*u*SPAN, y, z)

    # Woven feather pattern. Both sides of each sail are visible in flight.
    nx, ny = 72, 24
    for layer in (1,-1):
        grid = {}
        for i in range(nx+1):
            for j in range(ny+1):
                x,y,z = sail(i/nx,j/ny)
                grid[i,j] = wing.vert((x,y,z+.007*layer))
        for i in range(nx):
            for j in range(ny):
                stripe = i%12
                gem = abs(stripe-5.5)+abs(j-13.5)*.65
                mat = 'Peacock' if stripe<6 else 'Jade'
                if stripe in (0,11) or j<3 or j>=20:
                    mat = 'Indigo'
                if j in (2,20) or 3.5<gem<=4.65:
                    mat = 'Gold'
                if gem<=2.6 or j==19:
                    mat = 'Silk'
                if j==22 or i<2:
                    mat = 'Lacquer'
                quad = [grid[i,j],grid[i+1,j],grid[i+1,j+1],grid[i,j+1]]
                wing.face(quad if layer*sx>0 else quad[::-1],mat)
    for edge in (0,1):
        wing.tube([(sail(i/nx,edge),.021 if not edge else .012,.014,None)
                   for i in range(nx+1)], 'Gold' if not edge else 'Lacquer', 7)
    for i in range(7):
        wing.tube([(sail(i/6,j/ny),.012,.014,None) for j in range(ny+1)],'Gold',6,(1,0,0))
    # Braced spars and red wingtip tassels.
    rod(wing,(0,0,-.073),sail(.87,.03),.027,'Walnut',.012)
    rod(wing,(0,.23,-.061),sail(.66,.98),.022,'Gold',.009)
    x,y,z = sail(1,.81)
    wing.ellipsoid((x,y,z),(.05,.076,.063),'Gold',None)
    wing.tube([((x+sx*dx,y+dy,z+dz),w,.008,None) for dx,dy,dz,w in
              [(0,0,0,.025),(.034,.18,-.083,.045),(.07,.32,-.121,.036),(.014,.57,-.08,.009)]],
              ['Lacquer','Lacquer','Silk'],7,(1,0,0))
    o = wing.finalize(MATS,None,col,sharp_angle=38)
    o.location.z = LIFT
    objects.append(o)
rod(frame,(0,-.67,LIFT),(0,.625,LIFT-.027),.038,'Gold')
frame.ellipsoid((0,.56,LIFT-.076),(.116,.096,.128),'Gold',None,8,6)
frame.ellipsoid((0,.63,LIFT-.076),(.076,.051,.091),'Crystal',None,8,5)
objects.append(frame.finalize(MATS,None,col))
export(objects, OUT / 'glider.glb')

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
