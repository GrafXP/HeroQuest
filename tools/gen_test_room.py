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
  far south   behind the camp, its walls towards it: the weighing yard: things to lift and throw, plates, scales, a counterweight lift, a block (scripts/World/WeighYard.cs)
  far south-west  the pond: beach, pier, current, island and a rock to jump from (scripts/World/Pond.cs)
  near spawn  crouch tunnel (1.3 m clearance)
  far south   Gnarl camp: two enemies to fight and lock on to
  north-west  gate of the Breathless Vault, the first dungeon (tools/gen_vault.py)
  west        gate of the Hourless Belfry, the second dungeon (tools/gen_belfry.py)
  north-east  archery range: targets at 10, 18, 28 and 40 m, one of them moving
  far east    climbing hill (art/blender/build_props.py): west cliff, south ramp, summit to glide from, updraft
"""
import math

from scenekit import ROOT, color, ext_res, node, sub, unique, vec3, write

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


SKY = ext_res('Shader', 'res://shaders/highland_sky.gdshader')
VALLEY = ext_res('Script', 'res://scripts/World/Valley.cs')
CLOCK = ext_res('Script', 'res://scripts/World/DayNight.cs')
TRIALS = ext_res('Script', 'res://scripts/World/TrialGround.cs')
WILD = {n: ext_res('Script', f'res://scripts/Wild/{n}.cs') for n in ('Menagerie', 'Flutter')}
PONDS = ext_res('Script', 'res://scripts/World/Pond.cs')
PROVING = ext_res('Script', 'res://scripts/Foes/Proving.cs')
WEIGHTS = ext_res('Script', 'res://scripts/World/WeighYard.cs')
VAULT = {n: ext_res('Script', f'res://scripts/Dungeon/{n}.cs') for n in ('VaultProp', 'Portal', 'ArrivalPoint')}
TARGET = ext_res('Script', 'res://scripts/World/ArcheryTarget.cs')


POND = (-30, 0, 31)


def surface(rid, rgb, kind=1):
    return sub('ShaderMaterial', 'Mat_' + rid, shader=f'ExtResource("{SHADER}")',
               **{'shader_parameter/base_color': color(*rgb), 'shader_parameter/surface': kind})


M_GRASS = surface('grass', (.56, .72, .32), 0)
M_ORANGE = surface('sandstone', (.82, .66, .47))
M_BLUE = surface('slate', (.53, .64, .65))
M_STONE = surface('limestone', (.78, .76, .64))
M_PURPLE = surface('tower', (.48, .51, .57))
M_SAND = surface('earth', (.84, .72, .51), 2)
M_WHITE = surface('altar', (.37, .48, .46), 2)
M_YELLOW = surface('mover', (.9, .72, .39), 5)
M_TRUNK = surface('oak', (.36, .19, .13), 2)
M_ROCK = surface('rock', (.58, .63, .65), 3)

sub('ShaderMaterial', 'SkyMat', shader=f'ExtResource("{SKY}")')
sub('Sky', 'Sky', sky_material='SubResource("SkyMat")')
sub('Environment', 'Env', background_mode=2, sky='SubResource("Sky")', ambient_light_source=2,
    ambient_light_color=color(.70, .80, .99), ambient_light_energy=.67,
    tonemap_mode=4, tonemap_white=6.0, ssao_enabled='true', ssao_radius=1.05, ssao_intensity=2.6,
    glow_enabled='true', glow_intensity=0.4, glow_bloom=0.009, fog_enabled='true',
    fog_light_color=color(.53, .76, 1.), fog_density=0.0063, fog_aerial_perspective=0.16, fog_sky_affect=0.0)

sub('StandardMaterial3D', 'Mat_dark', shading_mode=0, albedo_color=color(.012, .04, .05), disable_fog='true')
DARK = sub('QuadMesh', 'Mesh_dark', material='SubResource("Mat_dark")', size='Vector2(3, 4)')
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
    return node(unique('Sign'), 'Label3D', parent, groups=['course_sign'], visible='false',
                position=vec3(*pos), billboard=1, pixel_size=0.005, visibility_range_end=30,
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
node('Sun', 'DirectionalLight3D', rotation_degrees=vec3(-38, -44, 0), light_color=color(1, 0.919, 0.786),
     light_energy=1.52, shadow_enabled='true', directional_shadow_max_distance=85.0)

# The clock stands still until somebody turns the sundial in the yard.
node('DayNight', 'Node3D', script=f'ExtResource("{CLOCK}")', Running='false', StartHour=15.76)
node('Player', parent='.', instance=PLAYER, position=vec3(0, 0, 0))
node('UI', 'CanvasLayer')
node('Hud', 'Control', 'UI', layout_mode=3, anchors_preset=15, anchor_right=1.0, anchor_bottom=1.0,
     grow_horizontal=2, grow_vertical=2, mouse_filter=2, script=f'ExtResource("{HUD}")')

G = node('Ground', 'Node3D')
floor = box('Floor', G, (0, -0.5, 0), (140, 1, 140), M_GRASS)
# The pond lies in a hole of the slab: scripts/World/Pond.cs builds its bed.
node('PondHole', 'CSGCylinder3D', floor, operation=2, position=vec3(*POND), radius=13.0, height=3.0, sides=48, material=f'SubResource("{M_SAND}")')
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

# --- north-east: archery range (shoot from the mat north of the stair landing)
Q = node('ArcheryRange', 'Node3D', position=vec3(19.5, 0, -13.5))
label(Q, 'ARCHERY RANGE', (0, 3.4, -2), 72, (1, .9, .55))
box('Mat', Q, (0, .02, 0), (4, .04, 1.6), M_SAND, collide=False)
for i, (x, zz, slide) in enumerate(((-2.4, -10, 0), (2.2, -18, 0), (-1, -28, 3.2), (2, -40, 0))):
    node(f'Target{i + 1}', 'AnimatableBody3D', Q, position=vec3(x, 0, zz), script=f'ExtResource("{TARGET}")', **({'Slide': slide} if slide else {}))
    label(Q, f'{-zz} m', (x, 3.1, zz), 48)

# --- north-west: gate of the Breathless Vault
D = node('VaultEntrance', 'Node3D', position=vec3(-22, 0, -34), rotation_degrees=vec3(0, 33, 0))
label(D, 'THE BREATHLESS VAULT', (0, 8, 0), 80, (.6, 1, .92))
for side in (-1, 1):
    box('Flank', D, (3.25 * side, 2.9, -2.5), (3.5, 5.8, 5), M_STONE)
    box('Buttress', D, (5.6 * side, 1.5, -2.2), (1.6, 3, 3.4), M_PURPLE)
box('Lintel', D, (0, 4.9, -2.5), (3, 1.8, 5), M_STONE)
box('Back', D, (0, 2, -4.75), (3, 4, .5), M_PURPLE)
# A lightless passage: the way in triggers just before the hero reaches it.
node('Dark', 'MeshInstance3D', D, position=vec3(0, 2, -3.1), mesh=f'SubResource("{DARK}")')
box('Crown', D, (0, 6.1, -2.4), (10.8, .6, 5.8), M_BLUE)
box('Attic', D, (0, 6.9, -2.6), (6.4, 1, 4), M_STONE)
for kind, x, zz in (('Arch', 0, -1), ('Guardian', 4.3, 1.5), ('Guardian', -4.3, 1.5), ('Brazier', 2.6, 2.4), ('Brazier', -2.6, 2.4), ('Rubble', 7.4, .6)):
    node(unique('Vault' + kind), 'Node3D', D, position=vec3(x, 0, zz), script=f'ExtResource("{VAULT["VaultProp"]}")', Prop=f'"{kind}"',
         **({'Solid': 'false'} if kind == 'Arch' else {}))
node('GateGlow', 'OmniLight3D', D, position=vec3(0, 1.4, -2.2), light_color=color(.36, 1, .9), light_energy=1.3, omni_range=4.5)
node('WayIn', 'Node3D', D, position=vec3(0, 0, -3), script=f'ExtResource("{VAULT["Portal"]}")', Scene='"res://scenes/BreathlessVault.tscn"', Size=vec3(3, 4, 1.4))
node('VaultGate', 'Marker3D', D, position=vec3(0, 0, 3.4), rotation_degrees=vec3(0, 180, 0), script=f'ExtResource("{VAULT["ArrivalPoint"]}")')

# --- west: the Hourless Belfry
B = node('BelfryEntrance', 'Node3D', position=vec3(-44, 0, 5), rotation_degrees=vec3(0, 90, 0))
label(B, 'THE HOURLESS BELFRY', (0, 8.6, 2), 80, (.85, .7, 1))
for side in (-1, 1):
    box('BelfryFlank', B, (3.25 * side, 2.9, -5), (3.5, 5.8, 10), M_STONE)
    for zz in (-.2, -9.8):
        box('BelfryButtress', B, (5.2 * side, 5.5, zz), (1.5, 11, 1.5), M_PURPLE)
    for zz in (-9.1, -.9):
        box('BelfryPost', B, (4.1 * side, 26, zz), (1.6, 5.2, 1.6), M_STONE)
box('BelfryLintel', B, (0, 4.9, -5), (3, 1.8, 10), M_STONE)
box('BelfryBack', B, (0, 2, -9.75), (3, 4, .5), M_PURPLE)
box('BelfryShaft', B, (0, 14.4, -5), (9.4, 17.2, 9.4), M_STONE)
for y, wide, high in ((5.9, 10.6, .5), (14.2, 9.9, .4), (23.2, 10.8, .6), (29, 10.6, .8)):
    box('BelfryCourse', B, (0, y, -5), (wide, high, wide), M_BLUE)
node('BelfryRoof', 'CSGCylinder3D', B, position=vec3(0, 33.4, -5), rotation_degrees=vec3(0, 45, 0), use_collision='true', radius=7.4, height=8.0, sides=4, cone='true', material=f'SubResource("{M_PURPLE}")')
node('BelfryDark', 'MeshInstance3D', B, position=vec3(0, 2, -3.1), mesh=f'SubResource("{DARK}")')
for kind, x, y, zz, extra in (('GothArch', 0, 0, -1, {'Solid': 'false'}), ('Ringer', 4.4, 0, 2, {}), ('Ringer', -4.4, 0, 2, {}), ('Candles', 2.5, 0, 1.6, {}), ('Candles', -2.6, 0, 1.8, {}), ('Rubble2', 7.6, 0, -1, {}),
                              ('ClockDial', 0, 18.4, -.3, {'Solid': 'false', 'Size': 1.4}), ('ClockHand', 0, 18.4, -.2, {'Solid': 'false', 'Size': 1.4}), ('Bell', 0, 28.2, -5, {'Solid': 'false', 'Size': 3.6})):
    node(unique('Belfry' + kind), 'Node3D', B, position=vec3(x, y, zz), script=f'ExtResource("{VAULT["VaultProp"]}")', Prop=f'"{kind}"', **extra)
node('BelfryGlow', 'OmniLight3D', B, position=vec3(0, 1.6, -2.2), light_color=color(.77, .48, 1), light_energy=1.4, omni_range=4.5)
node('WayIn', 'Node3D', B, position=vec3(0, 0, -3), script=f'ExtResource("{VAULT["Portal"]}")', Scene='"res://scenes/HourlessBelfry.tscn"', Size=vec3(3, 4, 1.4))
node('BelfryGate', 'Marker3D', B, position=vec3(0, 0, 3.4), rotation_degrees=vec3(0, 180, 0), script=f'ExtResource("{VAULT["ArrivalPoint"]}")')

# --- scenery
N = node('Scenery', 'Node3D')
trees = [(-34, -30), (-38, -8), (-36, 18), (-46, 27), (-6, 38), (14, 36), (34, 30), (26, -36),
         (4, -58), (-18, -40), (30, 48), (-44, 40), (46, -40), (-48, -24), (8, 26), (-13, 37)]
for i, (x, zz) in enumerate(trees):
    s = 0.85 + 0.3 * ((i * 37) % 10) / 10
    cyl('Trunk', N, (x, 1.5 * s, zz), 0.32 * s, 3 * s, M_TRUNK, sides=8)
rocks = [(-8, 6, 1.2), (7, 5, 0.8), (-22, 4, 1.6), (26, -6, 1.4), (-4, -30, 1.1), (18, 24, 1.3)]
for x, zz, r in rocks:
    node(unique('Rock'), 'CSGSphere3D', N, position=vec3(x, r * 0.35, zz), scale=vec3(1.3, 0.7, 1.0),
         use_collision='true', radius=r, radial_segments=10, rings=6, material=f'SubResource("{M_ROCK}")')

node('Valley', 'Node3D', script=f'ExtResource("{VALLEY}")')
node('Pond', 'Node3D', script=f'ExtResource("{PONDS}")', position=vec3(*POND))
node('Menagerie', 'Node3D', script=f'ExtResource("{WILD["Menagerie"]}")', position=vec3(-19, 0, 15.5))
node('Flutter', 'Node3D', script=f'ExtResource("{WILD["Flutter"]}")')
node('Proving', 'Node3D', script=f'ExtResource("{PROVING}")', position=vec3(27, 0, -13))
node('TrialGround', 'Node3D', script=f'ExtResource("{TRIALS}")', position=vec3(40, 0, 23), rotation_degrees=vec3(0, -90, 0))

node('WeighYard', 'Node3D', script=f'ExtResource("{WEIGHTS}")', position=vec3(0, 0, 52), rotation_degrees=vec3(0, 180, 0))

write(ROOT / 'scenes' / 'TestRoom.tscn')
