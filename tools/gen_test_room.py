"""
Generates scenes/TestRoom.tscn - the character test room.

  python tools/gen_test_room.py

The output is a normal Godot scene built from CSG nodes, so it can be edited in the editor
afterwards. Re-running this script overwrites those edits.

Layout (Godot units = meters, spawn at the origin looking north = -Z):
  north       step/jump height blocks, then a jump-gap course
  north-west  camera test corridor + tunnel
  west        slope ramps 15/30/45/55 degrees
  east        two staircases (0.2 m and 0.275 m risers) up to a 2.2 m landing
  south       combat arena with training dummies, swinging log hazard
  south-west  moving platform between two ledges
  south-east  elevator to a 4.7 m tower (fall / hard landing test)
  near spawn  crouch tunnel (1.3 m clearance)
  far south   Gnarl camp: two enemies to fight and lock on to
  far east    climbing hill (art/blender/build_props.py): west cliff, south ramp, summit to glide from, updraft
"""
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'scenes' / 'TestRoom.tscn'

ext = []      # (type, path, id)
subs = []     # text blocks
nodes = []    # text blocks
_ids = {}


def ext_res(kind, path):
    rid = f'{len(ext) + 1}_{Path(path).stem.lower()}'
    ext.append((kind, path, rid))
    return rid


def sub(kind, rid, **props):
    lines = [f'[sub_resource type="{kind}" id="{rid}"]']
    lines += [f'{k} = {v}' for k, v in props.items()]
    subs.append('\n'.join(lines))
    return rid


def fmt(v):
    if isinstance(v, float):
        return f'{v:.4f}'.rstrip('0').rstrip('.') if abs(v) > 1e-9 else '0'
    return str(v)


def vec3(x, y, z):
    return f'Vector3({fmt(float(x))}, {fmt(float(y))}, {fmt(float(z))})'


def color(r, g, b, a=1.0):
    return f'Color({r}, {g}, {b}, {a})'


def node(name, kind=None, parent='.', instance=None, groups=None, **props):
    head = f'[node name="{name}"'
    if kind:
        head += f' type="{kind}"'
    if parent is not None:
        head += f' parent="{parent}"'
    if instance:
        head += f' instance=ExtResource("{instance}")'
    if groups:
        head += ' groups=[' + ', '.join(f'"{g}"' for g in groups) + ']'
    head += ']'
    lines = [head] + [f'{k} = {v}' for k, v in props.items()]
    nodes.append('\n'.join(lines))
    return name if parent in ('.', None) else f'{parent}/{name}'


def unique(base):
    n = _ids.get(base, 0) + 1
    _ids[base] = n
    return base if n == 1 else f'{base}{n}'


# ---------------------------------------------------------------------------- resources
SHADER = ext_res('Shader', 'res://shaders/proto_grid.gdshader')
PLAYER = ext_res('PackedScene', 'res://scenes/Player.tscn')
DUMMY = ext_res('PackedScene', 'res://scenes/TrainingDummy.tscn')
LOG = ext_res('PackedScene', 'res://scenes/SwingingLog.tscn')
GNARL = ext_res('PackedScene', 'res://scenes/Gnarl.tscn')
HILL = ext_res('PackedScene', 'res://assets/props/hill.glb')
TOON = ext_res('Script', 'res://scripts/World/ToonModel.cs')
UPDRAFT = ext_res('Script', 'res://scripts/World/Updraft.cs')
HUD = ext_res('Script', 'res://scripts/UI/Hud.cs')
MOVER = ext_res('Script', 'res://scripts/World/MovingPlatform.cs')


def grid_mat(rid, rgb, strength=0.18):
    return sub('ShaderMaterial', rid, shader=f'ExtResource("{SHADER}")',
               **{'shader_parameter/base_color': color(*rgb), 'shader_parameter/line_strength': strength})


def toon_mat(rid, rgb, rough=0.9):
    return sub('StandardMaterial3D', rid, resource_name=f'"{rid}"', albedo_color=color(*rgb), roughness=rough,
               diffuse_mode=3, specular_mode=1)


M_GRASS = grid_mat('Mat_grass', (0.47, 0.65, 0.36), 0.14)
M_ORANGE = grid_mat('Mat_orange', (0.95, 0.58, 0.28))
M_BLUE = grid_mat('Mat_blue', (0.38, 0.58, 0.88))
M_STONE = grid_mat('Mat_stone', (0.66, 0.66, 0.7))
M_PURPLE = grid_mat('Mat_purple', (0.62, 0.48, 0.82))
M_SAND = grid_mat('Mat_sand', (0.86, 0.77, 0.56), 0.1)
M_WHITE = grid_mat('Mat_white', (0.92, 0.92, 0.9), 0.1)
M_YELLOW = toon_mat('Mat_mover', (0.96, 0.8, 0.3))
M_TRUNK = toon_mat('Mat_trunk', (0.42, 0.28, 0.17))
M_LEAF = toon_mat('Mat_leaves', (0.3, 0.55, 0.28))
M_LEAF2 = toon_mat('Mat_leaves_light', (0.42, 0.66, 0.3))
M_ROCK = toon_mat('Mat_rock', (0.55, 0.55, 0.58))

sub('ProceduralSkyMaterial', 'SkyMat', sky_top_color=color(0.27, 0.47, 0.82), sky_horizon_color=color(0.7, 0.8, 0.92),
    ground_bottom_color=color(0.3, 0.36, 0.26), ground_horizon_color=color(0.7, 0.8, 0.92), sun_angle_max='25.0')
sub('Sky', 'Sky', sky_material='SubResource("SkyMat")')
sub('Environment', 'Env', background_mode=2, sky='SubResource("Sky")', ambient_light_source=3,
    ambient_light_energy=1.0, tonemap_mode=4, tonemap_white=6.0, ssao_enabled='true', ssao_radius=1.2, ssao_intensity=1.6,
    glow_enabled='true', glow_intensity=0.35, glow_bloom=0.04, fog_enabled='true',
    fog_light_color=color(0.72, 0.81, 0.93), fog_density=0.004, fog_aerial_perspective=0.5, fog_sky_affect=0.0)

MOVER_MESH = sub('BoxMesh', 'Mesh_mover', material=f'SubResource("{M_YELLOW}")', size=vec3(3, 0.4, 3))
MOVER_SHAPE = sub('BoxShape3D', 'Shape_mover', size=vec3(3, 0.4, 3))

# ---------------------------------------------------------------------------- helpers


def box(name, parent, center, size, mat, collide=True, rot=None):
    props = dict(position=vec3(*center))
    if rot:
        props['rotation_degrees'] = vec3(*rot)
    props.update(use_collision='true' if collide else 'false', size=vec3(*size), material=f'SubResource("{mat}")')
    return node(unique(name), 'CSGBox3D', parent, **props)


def cyl(name, parent, center, radius, height, mat, collide=True, cone=False, sides=12, scale=None):
    props = dict(position=vec3(*center))
    if scale:
        props['scale'] = vec3(*scale)
    props.update(use_collision='true' if collide else 'false', radius=radius, height=height, sides=sides,
                 material=f'SubResource("{mat}")')
    if cone:
        props['cone'] = 'true'
    return node(unique(name), 'CSGCylinder3D', parent, **props)


def label(parent, text, pos, size=64, col=(1, 1, 1)):
    return node(unique('Sign'), 'Label3D', parent, position=vec3(*pos), billboard=1, pixel_size=0.008,
                modulate=color(*col), outline_modulate=color(0.08, 0.1, 0.14), outline_size=14,
                font_size=size, text=f'"{text}"')


def ramp(name, parent, x, width, z_bottom, z_top, height, mat, thickness=0.6):
    """Slope rising toward -Z from the floor at z_bottom to `height` at z_top."""
    run = z_bottom - z_top
    ang = math.atan2(height, run)
    extra = 0.4  # extend only at the bottom (buried in the floor) so the top edge is flush
    length = math.hypot(run, height) + extra
    mid = (x, height / 2, (z_bottom + z_top) / 2)
    n = (0, math.cos(ang), math.sin(ang))           # top-face normal after rotating about X
    down = (0, -math.sin(ang), math.cos(ang))       # down-slope direction
    c = tuple(mid[i] - n[i] * thickness / 2 + down[i] * extra / 2 for i in range(3))
    return box(name, parent, c, (width, thickness, length), mat, rot=(math.degrees(ang), 0, 0))


# ---------------------------------------------------------------------------- scene
node('TestRoom', 'Node3D', parent=None)
node('WorldEnvironment', 'WorldEnvironment', environment='SubResource("Env")')
node('Sun', 'DirectionalLight3D', rotation_degrees=vec3(-52, -38, 0), light_color=color(1, 0.96, 0.88),
     light_energy=1.3, shadow_enabled='true', directional_shadow_max_distance=80.0)

node('Player', parent='.', instance=PLAYER, position=vec3(0, 0, 0))
node('UI', 'CanvasLayer')
node('Hud', 'Control', 'UI', layout_mode=3, anchors_preset=15, anchor_right=1.0, anchor_bottom=1.0,
     grow_horizontal=2, grow_vertical=2, mouse_filter=2, script=f'ExtResource("{HUD}")')

G = node('Ground', 'Node3D')
box('Floor', G, (0, -0.5, 0), (140, 1, 140), M_GRASS)
cyl('SpawnPad', G, (0, 0.012, 0), 1.4, 0.03, M_WHITE, collide=False, sides=24)
label(G, 'HeroQuest test room', (0, 3.4, -3), 80, (1, 0.9, 0.55))

# --- north: heights
H = node('Heights', 'Node3D')
label(H, 'STEP / JUMP HEIGHTS', (0, 3.4, -12))
for i, h in enumerate([0.2, 0.35, 0.5, 0.75, 1.0, 1.25, 1.5, 2.0]):
    x = -10.5 + i * 3
    box('Block', H, (x, h / 2, -12), (2.2, h, 2.4), M_ORANGE)
    label(H, f'{h:.2f} m', (x, h + 0.5, -10.6), 48)

# --- north: jump gaps (1 m high islands)
J = node('JumpGaps', 'Node3D')
label(J, 'JUMP GAPS (1 m high)', (0, 3.2, -18))
ramp('Ramp', J, 0, 3, -16.0, -18.6, 1.0, M_BLUE)
z = -20.0
box('Island', J, (0, 0.5, z), (3, 1, 3), M_ORANGE)
for gap in (1, 2, 3, 4, 5):
    nz = z - 3 - gap
    label(J, f'{gap} m', (0, 1.6, z - 1.5 - gap / 2), 48)
    box('Island', J, (0, 0.5, nz), (3, 1, 3), M_ORANGE)
    z = nz

# --- north-west: camera corridor and tunnel
C = node('CameraCorridor', 'Node3D')
label(C, 'CORRIDOR / TUNNEL (camera)', (-8.5, 4.2, -15))
box('Wall', C, (-10.25, 1.5, -21), (0.5, 3, 10), M_STONE)
box('Wall', C, (-6.75, 1.5, -21), (0.5, 3, 10), M_STONE)
box('Roof', C, (-8.5, 2.6, -23.5), (4, 0.4, 5), M_STONE)
for i in range(4):
    box('Pillar', C, (-14 - (i % 2) * 2.5, 1.5, -17 - i * 2.6), (0.8, 3, 0.8), M_STONE)

# --- west: slope ramps up to a 2 m platform
R = node('Slopes', 'Node3D')
label(R, 'SLOPES (walkable up to 46 deg)', (-20, 4.2, -6))
box('Platform', R, (-20, 1, -9), (16, 2, 6), M_BLUE)
for i, deg in enumerate((15, 30, 45, 55)):
    x = -14 - i * 4
    run = 2.0 / math.tan(math.radians(deg))
    ramp('Ramp', R, x, 3, -6 + run, -6, 2.0, M_BLUE)
    label(R, f'{deg} deg', (x, 1.0, -6 + run + 0.8), 48)

# --- east: stairs to a landing
S = node('Stairs', 'Node3D')
label(S, 'STAIRS', (15.5, 4.6, -3))
box('Landing', S, (15.5, 1.1, -7.6), (9, 2.2, 6), M_STONE)
steps = 11
for i in range(steps):
    h = 0.2 * (i + 1)
    box('StepA', S, (17.5, h / 2, -(0.4 * i + 0.4)), (3, h, 0.4), M_STONE)
label(S, '0.2 m risers', (17.5, 0.9, 1.0), 40)
for i in range(8):
    h = 0.275 * (i + 1)
    box('StepB', S, (12.5, h / 2, -4.6 + 4.0 - (0.5 * i + 0.25)), (3, h, 0.5), M_STONE)
label(S, '0.275 m risers', (12.5, 0.9, 1.0), 40)

# --- south: combat arena
A = node('Arena', 'Node3D')
cyl('Sand', A, (0, 0.015, 15), 7.5, 0.03, M_SAND, collide=False, sides=40)
label(A, 'TRAINING DUMMIES', (0, 3.4, 19.5))
for i, (x, zz) in enumerate(((-3, 13), (0, 13), (3, 13), (-1.5, 16.5), (1.5, 16.5))):
    node(f'Dummy{i + 1}', parent=A, instance=DUMMY, position=vec3(x, 0, zz), rotation_degrees=vec3(0, 180, 0))
cyl('LogSand', A, (11, 0.015, 15), 4.2, 0.03, M_SAND, collide=False, sides=32)
node('SwingingLog', parent=A, instance=LOG, position=vec3(11, 0, 15))
label(A, 'SWINGING LOG: jump, roll or block', (11, 3.2, 15))

# --- south-west: moving platform between two ledges
P = node('MovingPlatforms', 'Node3D')
label(P, 'MOVING PLATFORM', (-14, 3.6, 14))
box('LedgeA', P, (-14, 0.5, 7), (3, 1, 3), M_PURPLE)
box('LedgeB', P, (-14, 0.5, 21), (3, 1, 3), M_PURPLE)
mover = node('Mover', 'AnimatableBody3D', P, position=vec3(-14, 0.8, 10), script=f'ExtResource("{MOVER}")',
             Offset=vec3(0, 0, 8), TravelTime=3.5, PauseTime=1.0)
node('Mesh', 'MeshInstance3D', mover, mesh=f'SubResource("{MOVER_MESH}")')
node('Collision', 'CollisionShape3D', mover, shape=f'SubResource("{MOVER_SHAPE}")')

# --- south-east: elevator and tower
T = node('Tower', 'Node3D')
label(T, 'ELEVATOR -> 4.7 m TOWER', (22, 6.4, 13))
box('Tower', T, (22, 2.35, 14.5), (4, 4.7, 6), M_PURPLE)
box('Ledge', T, (26.5, 1.25, 14.5), (3, 2.5, 6), M_PURPLE)
elev = node('Elevator', 'AnimatableBody3D', T, position=vec3(22, 0.15, 10), script=f'ExtResource("{MOVER}")',
            Offset=vec3(0, 4.55, 0), TravelTime=3.0, PauseTime=1.5)
node('Mesh', 'MeshInstance3D', elev, mesh=f'SubResource("{MOVER_MESH}")')
node('Collision', 'CollisionShape3D', elev, shape=f'SubResource("{MOVER_SHAPE}")')

# --- near spawn: crouch tunnel
K = node('CrouchTunnel', 'Node3D')
label(K, 'CROUCH TUNNEL (1.3 m)', (-5, 2.4, -2.2))
box('Wall', K, (-6.65, .65, -5), (.3, 1.3, 4), M_STONE)
box('Wall', K, (-3.35, .65, -5), (.3, 1.3, 4), M_STONE)
box('Roof', K, (-5, 1.45, -5), (3.6, .3, 4), M_STONE)

# --- far south: Gnarl camp
E = node('GnarlCamp', 'Node3D')
cyl('Dirt', E, (0, .015, 34), 7, .03, M_SAND, collide=False, sides=36)
label(E, 'GNARL CAMP', (0, 3.6, 29.5), 72, (1, .7, .5))
node('Gnarl1', parent=E, instance=GNARL, position=vec3(-2.5, 0, 33))
node('Gnarl2', parent=E, instance=GNARL, position=vec3(2.5, 0, 34.5))
for i in range(8):
    a = i * math.tau / 8
    node(unique('FireStone'), 'CSGSphere3D', E, position=vec3(.7 * math.cos(a), .1, 37 + .7 * math.sin(a)),
         scale=vec3(1, .6, 1), use_collision='false', radius=.16, radial_segments=8, rings=4,
         material=f'SubResource("{M_ROCK}")')
for yaw in (0, 60, 120):
    box('FireLog', E, (0, .12, 37), (.14, .14, 1.0), M_TRUNK, collide=False, rot=(0, yaw, 0))
for x, zz, yaw in ((-3, 38.5, 20), (3.2, 38, -25)):
    box('LogSeat', E, (x, .2, zz), (2.2, .4, .45), M_TRUNK, rot=(0, yaw, 0))

# --- far east: climbing hill and updraft
C2 = node('ClimbHill', 'Node3D')
hill_root = node('Terrain', 'Node3D', C2, position=vec3(48, 0, -8), script=f'ExtResource("{TOON}")')
node('Hill', parent=hill_root, instance=HILL)
label(C2, 'CLIMB & GLIDE HILL', (34, 6.5, -1), 80, (1, .9, .55))
label(C2, 'cliff: climb | south ramp: walk up | summit: jump + Space to glide', (34, 5.3, -1), 40)
node('Updraft', 'Area3D', C2, position=vec3(30, 0, -8), script=f'ExtResource("{UPDRAFT}")', Speed=7.0)
label(C2, 'UPDRAFT', (30, 3.2, -8), 56, (.8, .95, 1))

# --- scenery
N = node('Scenery', 'Node3D')
trees = [(-34, -30), (-38, -8), (-36, 18), (-28, 34), (-6, 38), (14, 36), (34, 30), (26, -36),
         (4, -58), (-18, -40), (30, 48), (-44, 40), (46, -40), (-48, -24), (8, 26), (-26, 26)]
for i, (x, zz) in enumerate(trees):
    s = 0.85 + 0.3 * ((i * 37) % 10) / 10
    cyl('Trunk', N, (x, 1.5 * s, zz), 0.32 * s, 3 * s, M_TRUNK, sides=8)
    cyl('Leaves', N, (x, 4.3 * s, zz), 2.1 * s, 3.6 * s, M_LEAF if i % 2 else M_LEAF2, collide=False, cone=True, sides=8)
    cyl('Leaves', N, (x, 5.9 * s, zz), 1.5 * s, 2.6 * s, M_LEAF2 if i % 2 else M_LEAF, collide=False, cone=True, sides=8)
rocks = [(-8, 6, 1.2), (7, 5, 0.8), (-22, 4, 1.6), (26, -6, 1.4), (-4, -30, 1.1), (18, 24, 1.3)]
for x, zz, r in rocks:
    node(unique('Rock'), 'CSGSphere3D', N, position=vec3(x, r * 0.35, zz), scale=vec3(1.3, 0.7, 1.0),
         use_collision='true', radius=r, radial_segments=10, rings=6, material=f'SubResource("{M_ROCK}")')

# ---------------------------------------------------------------------------- write
out = ['[gd_scene format=3]', '']
out += [f'[ext_resource type="{k}" path="{p}" id="{i}"]' for k, p, i in ext]
out.append('')
out += [s + '\n' for s in subs]
out += [n + '\n' for n in nodes]
OUT.write_text('\n'.join(out), encoding='utf-8')
print(f'wrote {OUT} ({len(nodes)} nodes)')
