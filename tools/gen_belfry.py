"""
Generates scenes/HourlessBelfry.tscn - the second dungeon.

  python tools/gen_belfry.py

The output is a normal Godot scene that can be edited in the editor afterwards. Re-running this
script overwrites those edits.

Layout (metres, north = -Z). The tower stands at one hour; ringing an hour bell changes every
hour stone, vent and grille in the building at once.

  porch (z 57..35) -> narthex: fight (z 33..17) -> the shaft

  the shaft    30 x 30, 30 m high. A great lift stops at y 0 (dusk), 9 (dawn) and 18 (noon). Three
               doors at the bottom, two on the first gallery, one on the second, a dovecote to glide to
  west, y 0    ropewalk (axe, thrown axe; loft with a sun seal: noon + bow) -> casting floor
               (greatsword gong starts the platforms, pendulums) -> TOCSIN -> tongue of DAWN ->
               climb -> clerestory -> first gallery
  east, y 9    windlass loft (wind lattice) -> the throat (glide from vent to vent; dawn by bow,
               dusk by a spear through three bells; sun seal behind a noon grille, way out by
               recall) -> y 18: roost: VESPER -> tongue of NOON -> second gallery
  north, y 0   door with two sockets for the sun seals -> the descent (pendulums) -> silent choir
               (shield: three gargoyles, one to each hour; bow and greatsword for their bells) ->
               reliquary (drift stones between stumps of three hours) -> crawl ->
               cloister under the shaft: the VERGER -> tongue of MIDNIGHT -> wind back up
  the shaft    the long peal: noon, dawn, dusk, midnight -> wind to the roof
  the roof     y 32, open sky: CURFEW -> treasure, dawn, the way out
"""
import dungeonkit as kit
from dungeonkit import FLOORS, MASONRY, block, cells, check_paths, enemy, gate, key_light, ledge, place, prop, room, slab, SPAN, unique, urns
from scenekit import ROOT, color, ext_res, node, sub, vec3, write

SHADER = ext_res('Shader', 'res://shaders/belfry.gdshader')
PLAYER = ext_res('PackedScene', 'res://scenes/Player.tscn')
HUD = ext_res('Script', 'res://scripts/UI/Hud.cs')
MOVER = ext_res('Script', 'res://scripts/World/MovingPlatform.cs')
UPDRAFT = ext_res('Script', 'res://scripts/World/Updraft.cs')
kit.ENEMY = {n: ext_res('PackedScene', f'res://scenes/{n}.tscn') for n in ('Gnarl', 'Clinker', 'Whistler')}
SCRIPT = kit.SCRIPT = {n: ext_res('Script', f'res://scripts/Dungeon/{n}.cs') for n in (
    'VaultProp', 'Gate', 'Checkpoint', 'Abyss', 'Urn', 'Pickup', 'Tablet', 'PulseVent', 'DriftFloor', 'WindLattice', 'BattleRoom', 'BossRoom', 'Portal', 'Latch', 'Relay', 'Reveal')}
SCRIPT |= {n: ext_res('Script', f'res://scripts/Belfry/{n}.cs') for n in (
    'BelfryDirector', 'HourStone', 'HourBell', 'RopeTie', 'Drawbridge', 'GreatGong', 'CrackedWall', 'BellChord', 'Gargoyle', 'Pendulum', 'ArrowRack', 'HourTongue', 'SunSeal', 'SealSockets')}
DUSK, DAWN, NOON, MIDNIGHT = range(4)
SLAB, GRILLE, LID = range(3)


def stone(rid, rgb, kind):
    return sub('ShaderMaterial', 'Mat_' + rid, shader=f'ExtResource("{SHADER}")',
               **{'shader_parameter/base_color': color(*rgb), 'shader_parameter/surface': kind})


TINTS = {'gate': (.66, .60, .50), 'hub': (.62, .58, .52), 'west': (.66, .55, .44), 'east': (.55, .58, .62), 'under': (.46, .47, .54), 'lair': (.50, .47, .49), 'roof': (.52, .52, .60)}
MATS = kit.MATS = {(t, kind): stone(f'{t}{kind}', tuple(c * (1, .9, .78)[kind] for c in rgb), kind) for t, rgb in TINTS.items() for kind in (0, 1, 2)}
ROCK = stone('rock', (.56, .52, .47), 3)
sub('ProceduralSkyMaterial', 'SkyMat', sky_top_color=color(.11, .08, .27), sky_horizon_color=color(.72, .36, .42), sky_curve=.18,
    ground_bottom_color=color(.09, .07, .16), ground_horizon_color=color(.52, .28, .40), ground_curve=.1, sun_angle_max=20.0, sun_curve=.1)
sub('Sky', 'Sky', sky_material='SubResource("SkyMat")')
sub('Environment', 'Env', background_mode=2, sky='SubResource("Sky")', ambient_light_source=2,
    ambient_light_color=color(.66, .58, .74), ambient_light_energy=.62, tonemap_mode=4, tonemap_white=6.0,
    ssao_enabled='true', ssao_radius=1.2, ssao_intensity=2.4, glow_enabled='true', glow_intensity=.55, glow_bloom=.02,
    fog_enabled='true', fog_light_color=color(.16, .10, .22), fog_density=.005, fog_sky_affect=0.0,
    volumetric_fog_enabled='true', volumetric_fog_density=.006, volumetric_fog_albedo=color(.85, .78, .95),
    volumetric_fog_length=48.0, volumetric_fog_ambient_inject=.1, volumetric_fog_sky_affect=0.0,
    adjustment_enabled='true', adjustment_contrast=1.08, adjustment_saturation=1.08)
MOVER_PAINT = sub('StandardMaterial3D', 'Mat_mover', albedo_color=color(.72, .47, .22))
MOVER_MESH = sub('BoxMesh', 'Mesh_mover', material=f'SubResource("{MOVER_PAINT}")', size=vec3(3, .4, 3))
MOVER_SHAPE = sub('BoxShape3D', 'Shape_mover', size=vec3(3, .4, 3))

node('HourlessBelfry', 'Node3D', parent=None, script=f'ExtResource("{SCRIPT["BelfryDirector"]}")', SealGate='NodePath("Shaft/SealGate")')
node('WorldEnvironment', 'WorldEnvironment', environment='SubResource("Env")')
node('Moon', 'DirectionalLight3D', rotation_degrees=vec3(-42, 152, 0), light_color=color(.66, .68, 1.0), light_energy=.85, shadow_enabled='true',
     directional_shadow_max_distance=60.0, visible='false')
node(MASONRY, 'Node3D', groups=['noclimb'])
node(FLOORS, 'Node3D')
node('Player', instance=PLAYER, position=vec3(0, 4, 53))
node('UI', 'CanvasLayer')
node('Hud', 'Control', 'UI', layout_mode=3, anchors_preset=15, anchor_right=1.0, anchor_bottom=1.0,
     grow_horizontal=2, grow_vertical=2, mouse_filter=2, script=f'ExtResource("{HUD}")')
kit.LIGHT_GROUPS = ['hour_lights']


# ---------------------------------------------------------------------------- helpers
def path(target):
    return f'NodePath("{target}")'


def door(parent, pos, yaw=0):
    prop(parent, 'GothArch', pos, yaw, Solid='false')


def pier(parent, pos, height):
    prop(parent, 'Pier', pos, Height=float(height))


def bell(parent, name, hour, pos, yaw=0, **props):
    """Hangs from a chain if Chain is given (pos is its crown), otherwise it stands on a post."""
    place('HourBell', name, parent, pos, yaw, Hour=hour, **props)


def tablet(parent, pos, yaw, text):
    place('Tablet', 'Tablet', parent, pos, yaw, Text='"' + text.replace('"', '\\"').replace('\n', '\\n') + '"')


def checkpoint(parent, name, pos, yaw=0, size=(4, 4, 3)):
    place('Checkpoint', name, parent, pos, yaw, Size=vec3(*size))


def mover(parent, name, pos, offset, travel, pause, idle=None):
    body = node(name, 'AnimatableBody3D', parent, groups=[idle] if idle else None, position=vec3(*pos), script=f'ExtResource("{MOVER}")', Offset=vec3(*offset), TravelTime=travel, PauseTime=pause,
                **({'Idle': 'true'} if idle else {}))
    node('Mesh', 'MeshInstance3D', body, mesh=f'SubResource("{MOVER_MESH}")')
    node('Collision', 'CollisionShape3D', body, shape=f'SubResource("{MOVER_SHAPE}")')


def vent(parent, name, pos, height, radius=2.8, chimney=None, tint='east', **props):
    """chimney: y of the bottom of the shaft the vent stands on."""
    x, y, z = pos
    if chimney is not None:
        node(name + 'Chimney', 'CSGCylinder3D', MASONRY, position=vec3(x, (y + chimney) / 2, z), use_collision='true', radius=radius - .1, height=float(y - chimney), sides=12,
             material=f'SubResource("{MATS[tint, 0]}")', **SPAN(0, 40))
    place('PulseVent', name, parent, pos, Height=float(height), Radius=float(radius), **props)


def lantern(parent, x, y, z, drop=2.0, **props):
    for i in range(round(drop / .5)):
        prop(parent, 'Chain', (x, y - .5 * (i + 1), z), Solid='false')
    prop(parent, 'Lantern', (x, y - drop, z), Solid='false', **props)


# ---------------------------------------------------------------------------- porch and narthex
P = node('Porch', 'Node3D')
room('Porch', 'gate', (-6, 6), (0, 11), (35, 57), [('N', 0, 3, 0, 4)])
block('Landing', FLOORS, (-6, 6), (0, 4), (45, 57), MATS['gate', 1], 0, 11)
for i in range(19):
    top = .2 * (19 - i)
    block('Step', FLOORS, (-6, 6), (0, top), (44.6 - .4 * i, 45 - .4 * i), MATS['gate', 1], 0, 11)
for x in (-5, 5):
    for z in (55.6, 48):
        pier(P, (x, 4, z), 7)
    prop(P, 'Ringer', (x * .84, 0, 36.6), 30 if x < 0 else -30)
    prop(P, 'Candles', (x * .95, 4, 51.6), LightRange=7.0)
    prop(P, 'Banner', (x * 1.19, 9.6, 42), 90 if x < 0 else -90, Solid='false')
prop(P, 'ClockDial', (0, 8, 35.02), 0, Solid='false')
prop(P, 'ClockHand', (0, 8, 35.06), Solid='false')
lantern(P, 0, 11, 41, 3)
tablet(P, (2.6, 4, 49.4), 25, 'This tower told the highlands when to sleep.\nThen one evening its bells lost their tongues, and the evening stayed.')
checkpoint(P, 'Checkpoint', (0, 0, 36.6), size=(8, 4, 1.5))
key_light(P, (0, 10.6, 47), 16, 2.6)
door(P, (0, 0, 34))
gate(P, 'NarthexIn', (0, 0, 34), is_open=True)

V = node('Narthex', 'Node3D')
room('Narthex', 'gate', (-9, 9), (0, 8), (17, 33), [('N', 0, 3, 0, 4), ('S', 0, 3, 0, 4)])
gate(V, 'NarthexOut', (0, 0, 16))
door(V, (0, 0, 16))
F = place('BattleRoom', 'Watch', V, (0, 0, 24.5), Size=vec3(14, 5, 11), Entrance=path('../../Porch/NarthexIn'), Exit=path('../NarthexOut'))
enemy(F, 'Gnarl', (0, .1, -4), yaw=180)
enemy(F, 'Clinker', (-4.5, .1, -2), yaw=180)
enemy(F, 'Clinker', (4.5, .1, -2), yaw=180)
for x in (-7.9, 7.9):
    for z in (18.2, 25, 31.8):
        pier(V, (x, 0, z), 8)
    prop(V, 'Candles', (x, 0, 21.6), LightRange=8.0)
    prop(V, 'Banner', (x * 1.13, 7, 28.4), 90 if x < 0 else -90, Solid='false')
urns(V, ((8, 29), (7.6, 29.9), (-8, 22.9)), 0, heart=True)
lantern(V, 0, 8, 25, 2.5)
key_light(V, (0, 7.7, 25), 12, 2.4, 64)

# ---------------------------------------------------------------------------- the shaft (hub)
H = node('Shaft', 'Node3D')
room('Shaft', 'hub', (-15, 15), (0, 30), (-15, 15),
     [('S', 0, 3, 0, 4), ('W', 0, 3, 0, 4), ('N', 0, 3, 0, 4), ('N', -10, 3, 9, 4), ('E', 0, 3, 9, 4), ('N', 10, 3, 18, 4), ('W', 0, 3, 15, 4)], ground=False, roof=False)
slab('ShaftFloor', FLOORS, (-16, 16), (-1, 0), (-16, 16), (6.5, 12.5), (-12.5, -6.5), MATS['hub', 1])
slab('RoofFloor', FLOORS, (-20, 20), (30, 32), (-20, 20), (-11, -5), (5, 11), MATS['roof', 1], 32)
place('HourStone', 'Lift', H, (0, 0, 0), Size=vec3(6, .6, 6), Levels=vec3(.3, 9, 18), Speed=6.0)
# First gallery: north and east, second gallery: north-east. The lift closes the gap in the middle.
ledge('GalleryNorth', 'hub', (-15, 2), (-15, -11), 9, 8, cap=1)
ledge('BridgeNorth', 'hub', (-1.5, 1.5), (-11, -3.2), 9, 8, cap=1)
ledge('GalleryEast', 'hub', (11, 15), (-4, 4), 9, 8, cap=1)
ledge('BridgeEast', 'hub', (3.2, 11), (-1.5, 1.5), 9, 8, cap=1)
ledge('GalleryHigh', 'hub', (-1.5, 15), (-15, -11), 18, 17, cap=1)
ledge('BridgeHigh', 'hub', (-1.5, 1.5), (-11, -3.2), 18, 17, cap=1)
bell(H, 'GreatDusk', DUSK, (-9, 7.5, -6), 30, Size=3.0, Chain=22.5)
bell(H, 'GreatDawn', DAWN, (9, 16.5, 8), -140, Size=3.0, Chain=13.5)
bell(H, 'GreatNoon', NOON, (-9, 26, -4), 60, Size=3.0, Chain=4.0)
bell(H, 'GreatMidnight', MIDNIGHT, (5.5, 28, -9), 0, Size=3.0, Chain=2.0)
bell(H, 'GalleryDawn', DAWN, (-13.6, 9, -13.8), 45)
bell(H, 'GalleryNoon', NOON, (13.6, 18, -13.8), -45)
bell(H, 'FloorDusk', DUSK, (12.6, 0, 12.6), -135)
# The door that wants two halves of a sun.
gate(H, 'SealGate', (0, 0, -16))
door(H, (0, 0, -16))
place('SealSockets', 'Sockets', H, (0, 0, -14.96))
tablet(H, (3.6, 0, -12.2), -18, 'Two halves of one sun, carried west and east on the last evening.\nNoon shines on both of their hiding places.')
tablet(H, (3.6, 0, 9.4), -18, 'Dusk sets the great stage on the ground, dawn lifts it to the first gallery, noon to the second.\nThe bells know their hours. Whoever rings one moves the whole house.')
# A lid over the cloister, and wind for the way back up.
place('Gate', 'CloisterLid', H, (9.5, 0, -9.5), Style=LID, groups=['verger_down'])
# The long peal wakes this one.
place('PulseVent', 'PealWind', H, (-8, 0, 8), Height=38.0, Radius=2.8, Speed=9.0, Gather=3.5, Asleep='true', groups=['peal'])
place('ArrowRack', 'Rack', H, (-12.4, 0, 3.4))
place('ArrowRack', 'RackHigh', H, (3.4, 18, -13.8))
checkpoint(H, 'Checkpoint', (0, 0, 11.6), size=(6, 4, 3))
checkpoint(H, 'PealPoint', (-8, 0, 12.6), size=(6, 4, 2.6))
checkpoint(H, 'GalleryPoint', (-10, 9, -13), 180, size=(5, 4, 3))
checkpoint(H, 'HighPoint', (10, 18, -13), 180, size=(5, 4, 3))
for x in (-13.9, 13.9):
    for z in (-13.9, 13.9):
        if (x, z) != (13.9, -13.9) and (x, z) != (-13.9, -13.9):
            pier(H, (x, 0, z), 30)
for x, z in ((-5.4, 13.9), (5.4, 13.9), (-13.9, -5.4), (13.9, -5.4), (13.9, 5.4), (-13.9, 11.4)):
    prop(H, 'Candles', (x, 0, z), LightRange=8.0)
for x in (-4.6, 4.6):
    prop(H, 'Ringer', (x, 0, -13.4))
for x, y, z, yaw in ((-14.9, 12, -8, 90), (14.9, 14.4, -9, -90), (14.9, 14.4, 9, -90), (-14.9, 8.6, 11, 90)):
    prop(H, 'Banner', (x, y, z), yaw, Solid='false')
prop(H, 'ClockDial', (0, 13, 14.98), 180, Solid='false', Size=2.2)
prop(H, 'ClockHand', (0, 13, 14.9), 180, Solid='false', Size=2.2)
for x, y, size, turn in ((-7.6, 21.5, 1.5, 9.0), (-3.5, 23.6, 1.1, -12.3), (6.8, 22.4, 1.8, -7.5), (2.2, 25.4, .9, 15.0)):
    prop(H, 'Cog', (x, y, 14.7), 180, Solid='false', Size=size, Turn=turn)
prop(H, 'Rubble2', (-11.4, 0, -11.2), 75)
urns(H, ((12.8, 7.9), (13.2, 8.9), (-13, -9), (-12.2, -9.8)), 0)
urns(H, ((-13.8, -11.8), ), 9, heart=True)
for pos, yaw in (((-16, 0, 0), 90), ((0, 0, 16), 0), ((-10, 9, -16), 0), ((16, 9, 0), 90), ((10, 18, -16), 0), ((-16, 15, 0), 90)):
    if pos != (0, 0, 16):
        door(H, pos, yaw)
key_light(H, (0, 29.6, 0), 34, 9.0, 36, (1, .93, .86), fog=3.0)
node('ShaftFill', 'OmniLight3D', H, groups=['hour_lights'], position=vec3(4, 12, 4), light_color=color(.8, .7, .9), light_energy=1.2, omni_range=22.0)
# The dovecote: only a glider finds the way in.
room('Dovecote', 'hub', (-23, -17), (15, 19), (-3, 3), [('E', 0, 3, 15, 4)])
place('Pickup', 'HeartVessel', H, (-20.4, 15, 0), Kind=1, Id='"belfry_dovecote"')
urns(H, ((-22, -2), (-22, 2)), 15, heart=True)

# ---------------------------------------------------------------------------- west wing: ropewalk
W = node('WestWing', 'Node3D')
room('Ropewalk', 'west', (-37, -17), (-12, 13.6), (-9, 9), [('E', 0, 3, 0, 4), ('W', 0, 3, 0, 4)], level=0)
ledge('RopeNear', 'west', (-25, -17), (-9, 9), 0, -12, level=0)
block('Bracket', MASONRY, (-37, -34.6), (-1, 0), (-8, -4.4), MATS['west', 1], 0)
place('Drawbridge', 'Drawbridge', W, (-37, 0, 0), -90, Length=12.2)
place('Latch', 'BridgeLatch', W, (-30, 0, 0), Needs=2, Target=path('../Drawbridge'))
place('RopeTie', 'TieNear', W, (-23.4, 0, 5.4), Reach=vec3(-13, 11.6, -4), Target=path('../BridgeLatch'))
place('RopeTie', 'TieFar', W, (-35.9, 0, -6.2), Reach=vec3(-.7, 11.6, 4.6), Target=path('../BridgeLatch'))
place('HourStone', 'LoftStone', W, (-22.4, .03, -6.4), Size=vec3(3, 7.4, 3), Levels=vec3(0, 0, 6.97), Speed=5.0)
ledge('Loft', 'west', (-20.8, -17), (-9, -3.8), 7, 6, cap=1)
place('SunSeal', 'SunSeal', W, (-18.6, 7, -6.6), Id='"belfry_seal_west"')
bell(W, 'RopeDusk', DUSK, (-18.2, 0, 7.8), 200)
bell(W, 'RopeNoon', NOON, (-35.6, 7, 5.4), 90, Size=1.3, Chain=7.0)
place('ArrowRack', 'Rack', W, (-18, 0, 3.9))
tablet(W, (-18.3, 0, -2.6), 150, 'Two ropes hold the bridge upright, and only a broad edge parts a rope.\nThe second one is tied where no foot reaches. The axe does not mind.')
checkpoint(W, 'Checkpoint', (-18.8, 0, 0), 90, size=(3, 4, 3))
enemy(W, 'Whistler', (-31, 0, 5), 'RopeWhistler', yaw=-90, Leash=1.6)
place('Abyss', 'Pit', W, (-31, -10.8, 0), Size=vec3(11.8, 2.2, 18))
pier(W, (-18.1, 0, -8.1), 6)
pier(W, (-22.5, 0, 8.1), 14)  # clear of the dusk bell in the corner and of the urns beside it
for x, y, z, yaw, size, turn in ((-28, 9.6, -8.7, 0, 1.4, 10.0), (-31.9, 10.6, -8.7, 0, .95, -14.8), (-29.6, 8.8, 8.7, 180, 1.6, -8.0)):
    prop(W, 'Cog', (x, y, z), yaw, Solid='false', Size=size, Turn=turn)
lantern(W, -21, 14, 2, 4, LightRange=11.0)
lantern(W, -30, 14, -3, 6, LightRange=11.0)
prop(W, 'Candles', (-18, 7, -4.6), LightRange=6.0)
prop(W, 'Candles', (-24.2, 0, 8.2), LightRange=7.0)
urns(W, ((-19.8, 8.3), (-20.7, 8.4)), 0)
# Far enough from the corner for the hero to stand behind it.
urns(W, ((-18.2, -7.9), ), 7, heart=True)
key_light(W, (-26, 13.6, 0), 20, 4.0, 58, (1, .9, .78), fog=1.8)
door(W, (-38, 0, 0), 90)

# ---------------------------------------------------------------------------- west wing: casting floor
room('Casting', 'west', (-67, -39), (-12, 14), (-9, 9), [('E', 0, 3, 0, 4), ('N', -64.5, 3, 4, 4), ('N', -41, 2, 0, 1.3)], level=0)
ledge('CastNear', 'west', (-45, -39), (-9, 9), 0, -12, level=0)
ledge('CastMid', 'west', (-57, -53), (-3, 3), 0, -12, level=0)
ledge('CastFar', 'west', (-67, -62), (-9, 9), 4, -12, level=0)
place('GreatGong', 'Gong', W, (-42.2, 0, 6.6), 180, Wakes='"casting_machines"')
mover(W, 'Ferry', (-46.7, -.2, 0), (-4.7, 0, 0), 3.0, 1.6, 'casting_machines')
mover(W, 'Hoist', (-58.6, -.2, 0), (-1.8, 4, 0), 3.0, 1.8, 'casting_machines')
place('Pendulum', 'BobA', W, (-56, 7.6, 0), 90, Length=6.4, Swing=52.0, Period=3.0, Hang=6.4)
place('Pendulum', 'BobB', W, (-54, 7.6, 0), 90, Length=6.4, Swing=52.0, Period=3.0, Phase=.5, Hang=6.4)
place('CrackedWall', 'CrackedWall', W, (-41, 0, -8.7), Size='Vector2(2.4, 1.7)')
room('Cell', 'west', (-43, -39), (0, 3.4), (-15, -11), [('S', -41, 2, 0, 1.3)])
place('Pickup', 'BreathVessel', W, (-41, 0, -13.3), Kind=2, Id='"belfry_breath"')
node('CellLight', 'OmniLight3D', W, position=vec3(-41, 2.5, -13), light_color=color(.36, 1, .9), light_energy=.9, omni_range=4.0)
tablet(W, (-39.8, 0, -3.2), 200, 'Here the great bells were cast.\nThe gong calls the machines to work, if it is struck by someone who means it.')
checkpoint(W, 'CastPoint', (-40.4, 0, 0), 90, size=(3, 4, 2.4))
checkpoint(W, 'CastMidPoint', (-55, 0, 0), 90, size=(5.6, 4, 3.6))
checkpoint(W, 'CastFarPoint', (-64.4, 4, 0), 0, size=(16, 4, 4.4))
enemy(W, 'Whistler', (-64, 4, 5), 'CastWhistler', yaw=-90, Leash=1.4)
place('Abyss', 'CastPit', W, (-53.5, -10.8, 0), Size=vec3(16.8, 2.2, 18))
for x, y, z in ((-40, 0, 8.1), (-43.1, 0, -8.1), (-66.1, 4, 8.1)):  # the second one beside the cracked wall
    pier(W, (x, y, z), 14 - y)
for x, y, z, yaw, size, turn in ((-49, 8, -8.7, 0, 1.9, 7.0), (-54.6, 9.7, -8.7, 0, 1.3, -10.2), (-52, 7.4, 8.7, 180, 1.5, -9.0), (-56.9, 8.6, 8.7, 180, 1.2, 11.3)):
    prop(W, 'Cog', (x, y, z), yaw, Solid='false', Size=size, Turn=turn)
lantern(W, -42, 14, 0, 5, LightRange=11.0)
lantern(W, -64.5, 14, 0, 4, LightRange=11.0)
prop(W, 'Candles', (-66, 4, -5.5), LightRange=8.0)
urns(W, ((-66.2, 2.4), (-66, 3.4), (-63, 8.3)), 4, heart=True)
key_light(W, (-54, 13.6, 0), 24, 5.0, 60, (1, .82, .62), fog=2.2)

# ---------------------------------------------------------------------------- Tocsin
door(W, (-64.5, 4, -10))
gate(W, 'FoundryIn', (-64.5, 4, -10), is_open=True)
room('Foundry', 'lair', (-77.5, -51.5), (4, 20), (-37, -11), [('S', -64.5, 3, 4, 4), ('E', -24, 3, 4, 4)])
place('BossRoom', 'Foundry', W, (-64.5, 4, -24), Scene='"res://scenes/Tocsin.tscn"', Size=vec3(22, 6, 20), BossAt=vec3(0, .02, -5), Entrance=path('../FoundryIn'), Exit=path('../FoundryOut'),
      Reward=path('../DawnTongue'), Id='"belfry_tocsin"')
for x in (-10.6, 10.6):
    for z in (-10.6, 10.6):
        pier(W, (-64.5 + x, 4, -24 + z), 16)
    prop(W, 'Banner', (-64.5 + x * 1.22, 13, -30), 90 if x < 0 else -90, Solid='false')
    prop(W, 'Banner', (-64.5 + x * 1.22, 13, -18), 90 if x < 0 else -90, Solid='false')
prop(W, 'Bell', (-74.6, 5.1, -15), 20, Solid='false')
for x, z in ((-76.4, -24), (-52.6, -31), (-52.6, -17.4), (-64.5, -36)):
    prop(W, 'Candles', (x, 4, z), LightRange=10.0, LightEnergy=2.2)
place('ArrowRack', 'FoundryRack', W, (-77, 4, -20))
lantern(W, -64.5, 20, -24, 4, LightRange=16.0, LightEnergy=2.4)
urns(W, ((-77.1, -28), (-77.1, -29), (-54, -36.6), (-55, -36.6)), 4, heart=True)     # flush with the wall: nobody gets wedged behind them
key_light(W, (-64.5, 19.6, -24), 22, 7.0, 54, (1, .82, .66), fog=2.2)
door(W, (-50.5, 4, -24), 90)
gate(W, 'FoundryOut', (-50.5, 4, -24), 90)
room('DawnShrine', 'gate', (-49.5, -40), (4, 11), (-29, -19), [('W', -24, 3, 4, 4), ('E', -24, 3, 4, 4)])
place('HourTongue', 'DawnTongue', W, (-44.6, 4, -24), Hour=DAWN)
tablet(W, (-42, 4, -27.4), 150, 'When the tower was whole it rang the long peal, and the roof opened to the sky.\nDawn rang second.')
prop(W, 'Ringer', (-48.4, 4, -20.2), 135)
prop(W, 'Ringer', (-48.4, 4, -27.8), 45)
prop(W, 'Candles', (-41, 4, -19.9), LightRange=7.0)
key_light(W, (-44.6, 10.7, -24), 10, 2.6, 60, (1, .86, .6))
checkpoint(W, 'ShrinePoint', (-41.4, 4, -24), -90, size=(4, 4, 2.4))
door(W, (-39, 4, -24), 90)
# The climb back to the shaft, one floor higher.
room('Climb', 'west', (-38, -27), (4, 16), (-29, -19), [('W', -24, 3, 4, 4), ('E', -21.5, 3, 9, 4)])
C = node('Rock', 'Node3D', W)
block('RockFace', C, (-32, -27), (4, 9), (-29, -19), ROCK, 4)
prop(W, 'Vines', (-32, 5.5, -27), -90)
prop(W, 'Vines', (-32, 7.4, -21.4), -90)
prop(W, 'Rubble2', (-36.6, 4, -28), 40)
lantern(W, -34.6, 16, -24, 4, LightRange=10.0)
key_light(W, (-33, 15.7, -24), 14, 3.0, 56)
door(W, (-26, 9, -21.5), 90)
room('Clerestory', 'gate', (-25, -7), (9, 14), (-25, -17), [('W', -21.5, 3, 9, 4), ('S', -10, 3, 9, 4)])
enemy(W, 'Clinker', (-15, 9.1, -20), yaw=-90)
enemy(W, 'Clinker', (-12, 9.1, -23), yaw=-90)
for x in (-24, -16, -8.2):
    pier(W, (x, 9, -24), 5)
prop(W, 'Candles', (-19.8, 9, -24.2), LightRange=8.0)
prop(W, 'Candles', (-7.9, 9, -18), LightRange=7.0)
urns(W, ((-12, -24.3), (-13, -24.2)), 9)
key_light(W, (-16, 13.8, -21), 9, 2.4, 66)

# ---------------------------------------------------------------------------- east wing: windlass loft
E = node('EastWing', 'Node3D')
room('Windlass', 'east', (17, 35), (9, 16), (-9, 9), [('W', 0, 3, 9, 4), ('E', 0, 3, 9, 4)])
place('WindLattice', 'WindLattice', E, (26, 9, 0), 90, SourceRow=2, Vanes=cells([(4, 0), (0, 1), (4, 4), (4, 1), (0, 4), (4, 2)]), Start='PackedInt32Array(0, 0, 1, 1, 0, 1)',
      Wheels=cells([(1, 2), (1, 0), (2, 0)]), Blocks=cells([(2, 3)]), Gate=path('../LatticeGate'))
gate(E, 'LatticeGate', (36, 9, 0), 90)
door(E, (36, 9, 0), 90)
checkpoint(E, 'Checkpoint', (18, 9, 0), -90, size=(3, 4, 1.8))
tablet(E, (17.9, 9, -3.2), 200, 'The windlass that wound the bells was turned by the wind.\nOne breath, three wheels, six sails.')
for x in (17.9, 34.1):
    for z in (-8.1, 8.1):
        pier(E, (x, 9, z), 7)
for x, z in ((22, -8.5), (30, -8.5), (34, 4.4)):
    prop(E, 'Candles', (x, 9, z), LightRange=9.0)
for x, size, turn in ((21, 1.2, 12.0), (30.6, 1.5, -9.0)):
    prop(E, 'Cog', (x, 13.6, 8.7), 180, Solid='false', Size=size, Turn=turn)
urns(E, ((34.2, -4.4), (34, -5.4)), 9)
key_light(E, (26, 15.7, 0), 12, 3.4, 66)

# ---------------------------------------------------------------------------- east wing: the throat
room('Throat', 'east', (37, 63), (-14, 32), (-14, 14), [('W', 0, 3, 9, 4), ('N', 39.5, 3, 18, 4), ('E', 1, 3, 3, 4)], level=9)
ledge('ThroatStart', 'east', (37, 42), (-1.6, 14), 9, -14, level=9)
ledge('IslandLow', 'east', (51.5, 56.5), (6.5, 11.5), 12, -14, level=9)
ledge('IslandHigh', 'east', (51.5, 56.5), (-10.5, -5.5), 15, -14, level=9)
ledge('ThroatEnd', 'east', (37, 42), (-14, -7), 18, -14, level=9)
ledge('Balcony', 'east', (58, 63), (-3, 5), 3, -14, level=9)
# Three walls and the low island keep the first breath from the others: the dawn vent blows when the
# hero arrives, and nobody should sail past the island to it.
block('Screen', MASONRY, (37, 51), (-14, 32), (-2.6, -1.6), MATS['east', 0], 9, 23)
block('Baffle', MASONRY, (50.2, 51), (-14, 13), (-1.6, 7.2), MATS['east', 0], 9, 23)
block('Baffle', MASONRY, (51, 51.6), (-14, 12), (6.2, 7.2), MATS['east', 0], 9, 23)
block('Baffle', MASONRY, (53.6, 54.4), (-14, 32), (11.5, 14), MATS['east', 0], 9, 23)
vent(E, 'VentDusk', (47, 5, 9), 9.5, chimney=-14, BlowsAt=DUSK, Gather=1.5)
vent(E, 'VentDawn', (54, 2, .5), 15.5, chimney=-14, BlowsAt=DAWN, Gather=1.5)
vent(E, 'VentLast', (47, 11, -8), 12, chimney=-14, BlowsAt=DUSK, Gather=1.5)
bell(E, 'StartDusk', DUSK, (38.2, 9, 12.4), 140)
bell(E, 'FarDawn', DAWN, (46, 14.6, 3), 120, Size=1.3, Chain=17.4)      # the baffle hides it from the balcony
place('BellChord', 'Chord', E, (59.3, 16.4, -8), -90, Hour=DUSK, Spacing=1.2, Chain=15.5)
bell(E, 'FarNoon', NOON, (60.5, 11, -12.4), -30, Size=1.3, Chain=21.0)
bell(E, 'CagedDawn', DAWN, (60.6, 3, 3.6), -90, Needs=2)
place('Gate', 'NoonGrille', E, (64, 3, 1), 90, Style=GRILLE, OpenAt=NOON)
room('SealCell', 'east', (65, 71), (3, 8), (-2, 4), [('W', 1, 3, 3, 4)])
place('SunSeal', 'SunSeal', E, (68.6, 3, 1), Id='"belfry_seal_east"')
bell(E, 'CellNoon', NOON, (70.2, 3, 3), -120)
node('SealCellLight', 'OmniLight3D', E, groups=['hour_lights'], position=vec3(68, 6.4, 1), light_energy=1.2, omni_range=7.0)
tablet(E, (39.6, 9, 9.8), 180, 'The throat of the tower swallows whoever walks and carries whoever sails.\nEvery breath has its hour. Its bells hang where only a shot can wake them.')
tablet(E, (52.2, 15, -9.6), 60, 'Three bells that share one voice. They answer only when they are struck in one breath.\nSomething long and thin would go through all of them.')
tablet(E, (58.8, 3, -2.2), 60, 'The cage lets nothing in.\nBut what is called home does not ask the bars.')
place('ArrowRack', 'RackStart', E, (37.9, 9, 6.6))
place('ArrowRack', 'RackLow', E, (52.1, 12, 10.9))
place('ArrowRack', 'RackBalcony', E, (62.3, 3, -2.3))
place('Abyss', 'Pit', E, (50, -12.6, 0), Size=vec3(26, 2.6, 28))
checkpoint(E, 'StartPoint', (38.8, 9, 0), -90, size=(7, 4, 3.4))
checkpoint(E, 'LowPoint', (54, 12, 9), 0, size=(4.6, 3, 4.6))
checkpoint(E, 'HighPoint', (54, 15, -8), 90, size=(4.6, 3, 4.6))
checkpoint(E, 'BalconyPoint', (60, 3, -1), 90, size=(5, 3, 3.4))
checkpoint(E, 'EndPoint', (39.5, 18, -10.4), 0, size=(4.6, 4, 6))
enemy(E, 'Whistler', (55.4, 15, -9.4), 'ThroatWhistler', yaw=180, Leash=1.2)
for x, y, z in ((38, 9, -1), (52.1, 12, 7.2), (55.9, 15, -6.1), (38, 18, -8), (62.2, 3, 4.4)):
    prop(E, 'Candles', (x, y, z), LightRange=9.0, LightEnergy=2.0)
prop(E, 'ClockDial', (46.6, 20, -1.58), 0, Solid='false', Size=1.5)
prop(E, 'ClockHand', (46.6, 20, -1.5), 0, Solid='false', Size=1.5)
urns(E, ((37.9, 3.4), (37.8, 4.4)), 9)
urns(E, ((55.9, 10.9), ), 12, heart=True)
urns(E, ((37.8, -12.8), (41.3, -8)), 18, heart=True)
for x, z in ((45, 13), (58, 12.4), (44, -13)):
    prop(E, 'Chimes', (x, 32, z), Solid='false')
key_light(E, (52, 31.6, 5), 44, 7.0, 44, (.8, .88, 1), fog=2.2)
node('ThroatFill', 'OmniLight3D', E, groups=['hour_lights'], position=vec3(50, 14, -9), light_energy=1.0, omni_range=18.0)

# ---------------------------------------------------------------------------- Vesper
N = node('Roost', 'Node3D')
door(N, (39.5, 18, -15))
gate(N, 'RoostIn', (39.5, 18, -15), is_open=True)
room('Roost', 'lair', (25, 54), (18, 40), (-45, -16), [('S', 39.5, 3, 18, 4), ('W', -30.5, 3, 18, 4)])
place('BossRoom', 'Lair', N, (39.5, 18, -30.5), Scene='"res://scenes/Vesper.tscn"', Size=vec3(25, 6, 22), BossAt=vec3(0, 17.6, 0), Entrance=path('../RoostIn'), Exit=path('../RoostOut'),
      Reward=path('../NoonTongue'), Id='"belfry_vesper"')
block('Perch', MASONRY, (25, 54), (36.7, 37.3), (-30.9, -30.1), MATS['west', 2], 18, 22)
for z in (-38, -23):
    block('Beam', MASONRY, (25, 54), (34.4, 35.2), (z - .5, z + .5), MATS['west', 2], 18, 22)
for x in (-7.5, 7.5):
    for z in (-7.5, 7.5):
        place('PulseVent', 'ArenaVent', N, (39.5 + x, 18, -30.5 + z), groups=['arena_vents'], Radius=2.6, Height=11.0, Speed=8.5, Gather=6.0, Asleep='true')
for x in (26.1, 52.9):
    for z in (-43.9, -17.1):
        pier(N, (x, 18, z), 22)
place('ArrowRack', 'RackA', N, (53.5, 18, -30.5))
place('ArrowRack', 'RackB', N, (33, 18, -44.5))
for x, z in ((46, -44.2), (26, -36), (26, -25), (53.2, -24), (53.2, -37)):
    prop(N, 'Candles', (x, 18, z), LightRange=10.0, LightEnergy=2.2)
urns(N, ((53.6, -40), (53.6, -41), (30, -16.4), (31, -16.4)), 18, heart=True)
key_light(N, (39.5, 39.6, -30.5), 26, 8.0, 52, (.84, .84, 1), fog=2.0)
node('RoostFill', 'OmniLight3D', N, groups=['hour_lights'], position=vec3(39.5, 27, -30.5), light_energy=1.4, omni_range=22.0)
door(N, (24, 18, -30.5), 90)
gate(N, 'RoostOut', (24, 18, -30.5), 90)
room('NoonShrine', 'gate', (8, 23), (18, 25), (-35, -26), [('E', -30.5, 3, 18, 4), ('S', 10, 3, 18, 4)])
place('HourTongue', 'NoonTongue', N, (17, 18, -30.5), Hour=NOON)
tablet(N, (12.6, 18, -33.6), 20, 'The long peal climbs down from the light into the dark.\nNoon rang first.')
prop(N, 'Ringer', (21.6, 18, -33.8), -45)
prop(N, 'Ringer', (21.6, 18, -27.2), -135)
prop(N, 'Candles', (9, 18, -34), LightRange=8.0)
checkpoint(N, 'ShrinePoint', (11.6, 18, -30.5), 180, size=(5, 4, 6))
key_light(N, (16, 24.7, -30.5), 10, 2.6, 62, (.86, .95, 1))
door(N, (10, 18, -25))
room('Cloudwalk', 'gate', (6, 14), (18, 23), (-24, -17), [('N', 10, 3, 18, 4), ('S', 10, 3, 18, 4)])
prop(N, 'Candles', (6.9, 18, -20.5), LightRange=7.0)
prop(N, 'Banner', (13.9, 22.4, -20.5), -90, Solid='false')
key_light(N, (10, 22.7, -20.5), 8, 2.2, 62)

# From the roof of the shaft the roost is a tower of its own.
block('RoostCrown', MASONRY, (23.4, 55.6), (41, 42.2), (-46.6, -14.4), MATS['roof', 0], 41, 6)
for i in range(8):
    at = -44.9 + 4.2 * i
    block('RoostMerlon', MASONRY, (23.4, 24.6), (42.2, 43.8), (at - 1, at + 1), MATS['roof', 0], 41, 6)
    block('RoostMerlon', MASONRY, (25.1 + 4.2 * i - 1, 25.1 + 4.2 * i + 1), (42.2, 43.8), (-15.6, -14.4), MATS['roof', 0], 41, 6)

# ---------------------------------------------------------------------------- the undercroft
U = node('Undercroft', 'Node3D')
room('Descent', 'under', (-5, 5), (-12, 5), (-49, -17), [('S', 0, 3, 0, 4), ('E', -46, 3, -12, 4)], level=-12)
block('DescentTop', FLOORS, (-5, 5), (-12, 0), (-19, -17), MATS['under', 1], 0, 5)
for i in range(59):
    block('Stair', FLOORS, (-5, 5), (-12, -.2 * (i + 1)), (-19.4 - .4 * i, -19 - .4 * i), MATS['under', 1], -12, 17)
for name, z, period, phase in (('BobA', -25, 3.0, 0), ('BobB', -31, 2.7, .25), ('BobC', -37, 2.4, .6)):
    place('Pendulum', name, U, (0, (z + 19) * .5 + 6.95, z), Length=6.0, Swing=50.0, Period=period, Phase=phase)
for z in (-22, -34, -47.8):
    for x in (-4.5, 4.5):
        y = max(-12, (z + 19) * .5)
        prop(U, 'Candles', (x, y, z), LightRange=8.0)
prop(U, 'Ringer', (-3.6, -12, -47.4), 60)
checkpoint(U, 'Checkpoint', (0, 0, -18), size=(5, 4, 1.8))
checkpoint(U, 'DescentFoot', (0, -12, -46), -90, size=(8, 4, 5))
key_light(U, (0, 4.6, -34), 24, 3.4, 60, (.78, .8, 1), fog=2.0)
door(U, (6, -12, -46), 90)
# Silent choir: every singer wakes in its own hour and only knows its own breath.
room('Choir', 'under', (7, 30), (-12, -3), (-50, -32), [('W', -46, 3, -12, 4), ('S', 26, 3, -12, 4)])
place('Latch', 'Choirmaster', U, (18, -12, -41), Needs=3, Target=path('../ChoirGate'))
for name, hour, pos, yaw in (('SingerDusk', DUSK, (18.5, -12, -49.3), 0), ('SingerDawn', DAWN, (29.3, -12, -41), -90), ('SingerNoon', NOON, (7.7, -12, -36.5), 90)):
    place('Gargoyle', name, U, pos, yaw, Hour=hour, Target=path('../Choirmaster'))
bell(U, 'ChoirDusk', DUSK, (9, -12, -48.6), 30)
bell(U, 'ChoirDawn', DAWN, (28, -5.2, -48), -45, Size=1.2, Chain=2.2)
bell(U, 'ChoirNoon', NOON, (17, -9.1, -34), 0, Size=2.2, Chain=6.1, Needs=1)
gate(U, 'ChoirGate', (26, -12, -31))
door(U, (26, -12, -31))
tablet(U, (10.6, -12, -43.2), 70, 'Three stone singers, three hours. Each sings only in its own.\nStone lungs hold nothing but the breath that left them. Hand it back.')
place('ArrowRack', 'ChoirRack', U, (28.8, -12, -45))
for x, z in ((13, -41), (23.4, -45.4), (22, -36.5)):
    pier(U, (x, -12, z), 9)
for x, z in ((14, -49.3), (24, -49.3), (29.2, -34), (12, -32.8)):
    prop(U, 'Candles', (x, -12, z), LightRange=8.0)
checkpoint(U, 'ChoirPoint', (9.4, -12, -45), -90, size=(5, 4, 3))
urns(U, ((8, -33.2), (9, -33)), -12, heart=True)
key_light(U, (18.5, -3.3, -41), 13, 3.6, 66, (.8, .82, 1), fog=1.6)
# Reliquary: drift stones, and stumps that come and go with the hours.
room('Reliquary', 'under', (17, 35), (-12, -4), (-30, -12), [('N', 26, 3, -12, 4), ('S', 20, 3, -12, 4)])
place('DriftFloor', 'DriftFloor', U, (26, -12, -21), Stumps=cells([(6, 4), (5, 1), (4, 0)]), DuskStumps=cells([(1, 1), (3, 2)]), DawnStumps=cells([(0, 6), (0, 2)]), NoonStumps=cells([(6, 3), (4, 3)]),
      Stones=cells([(1, 6), (2, 2)]), Plates=cells([(3, 3), (4, 2)]), ResetAt=vec3(-8.1, 0, 3), Gate=path('../ReliquaryGate'))
bell(U, 'RelicDusk', DUSK, (18, -12, -29), 45)
bell(U, 'RelicDawn', DAWN, (34, -12, -29), -45)
bell(U, 'RelicNoon', NOON, (34, -12, -13), -135)
tablet(U, (22.6, -12, -29.3), 0, 'The stones drift until something stops them, and what stops them comes and goes.\nThe signs in the floor tell when.')
gate(U, 'ReliquaryGate', (20, -12, -11))
door(U, (20, -12, -11))
checkpoint(U, 'RelicPoint', (26, -12, -29), 180, size=(3, 4, 1.8))
for x, z in ((17.8, -20), (34.4, -21), (29.5, -29.4)):
    prop(U, 'Candles', (x, -12, z), LightRange=9.0, LightEnergy=2.0)
lantern(U, 26, -4, -21, 1.5, LightRange=12.0)
key_light(U, (26, -4.3, -21), 13, 3.6, 66, (.8, .82, 1))
# The crawl, and a last quiet corner.
room('Vestry', 'under', (17, 24), (-12, -7), (-10, 8), [('N', 20, 3, -12, 4), ('W', 0, 3, -12, 4)])
block('VestryWall', MASONRY, (17, 19), (-12, -7), (-6, -4.4), MATS['under', 0], -12, 5)
block('VestryWall', MASONRY, (21, 24), (-12, -7), (-6, -4.4), MATS['under', 0], -12, 5)
block('VestryWall', MASONRY, (19, 21), (-10.7, -7), (-6, -4.4), MATS['under', 0], -12, 5)
tablet(U, (22.6, -12, -1.6), -110, 'He guards the wall in front of him and trusts the wall behind.\nThe hand that throws does not need to look at him. What comes home comes from there.')
place('ArrowRack', 'VestryRack', U, (23, -12, 6.6))
prop(U, 'Candles', (17.9, -12, 6.8), LightRange=8.0)
prop(U, 'Candles', (23.2, -12, -9.2), LightRange=6.0)
urns(U, ((22, 7.2), (21, 7.3), (23.2, 4.6)), -12, heart=True)
checkpoint(U, 'VestryPoint', (20.4, -12, 2), 90, size=(6, 4, 5))
key_light(U, (20.5, -7.3, 1), 7, 2.4, 66, (.8, .82, 1))

# ---------------------------------------------------------------------------- the Verger
door(U, (16, -12, 0), 90)
gate(U, 'CloisterIn', (16, -12, 0), 90, is_open=True)
room('Cloister', 'lair', (-15, 15), (-12, -2), (-15, 15), [('E', 0, 3, -12, 4), ('S', 0, 3, -12, 4)], roof=False)
slab('CloisterVault', MASONRY, (-16, 16), (-2, -1), (-16, 16), (6.5, 12.5), (-12.5, -6.5), MATS['lair', 2], -12)
place('BossRoom', 'Cloister', U, (0, -12, 0), Scene='"res://scenes/Verger.tscn"', Size=vec3(25, 6, 26), BossAt=vec3(-8, .02, 0), BossYaw=-90.0, Entrance=path('../CloisterIn'), Exit=path('../CloisterOut'),
      Reward=path('../Relief'), Id='"belfry_verger"')
place('Relay', 'Relief', U, (0, -12, 0), Group='"verger_down"')
place('PulseVent', 'CloisterWind', U, (9.5, -12, -9.5), groups=['verger_down'], Radius=2.5, Height=15.5, Speed=8.5, Gather=4.0, Asleep='true')
for name, levels, spots in (('StoneDusk', (2.4, 0, 0), ((-5.5, 7), (6, -5))), ('StoneDawn', (0, 2.4, 0), ((6, 7), (-5.5, -7)))):
    for x, z in spots:
        place('HourStone', name, U, (x, -11.97, z), Size=vec3(3.6, 2.6, 3.6), Levels=vec3(*levels), Speed=4.0)
for x in (-11.5, 11.5):
    for z in (-13.6, 13.6):
        pier(U, (x, -12, z), 10)
for x, z in ((-13.8, -5), (-13.8, 5), (0, -13.9), (13.9, 6), (-6, 13.9), (13.9, -4)):
    prop(U, 'Candles', (x, -12, z), LightRange=10.0, LightEnergy=2.2)
for z in (-9, 9):
    prop(U, 'Banner', (-14.9, -4, z), 90, Solid='false')
prop(U, 'ClockDial', (-14.98, -6, 0), 90, Solid='false', Size=1.2)
prop(U, 'ClockHand', (-14.92, -6, 0), 90, Solid='false', Size=1.2)
urns(U, ((-14.6, 12), (-14.6, 11), (14.6, 11)), -12, heart=True)
key_light(U, (0, -2.3, 0), 16, 5.0, 68, (.8, .84, 1), fog=2.0)
door(U, (0, -12, 16))
gate(U, 'CloisterOut', (0, -12, 16))
room('MidnightShrine', 'gate', (-6, 6), (-12, -5), (17, 27), [('N', 0, 3, -12, 4)])
place('HourTongue', 'MidnightTongue', U, (0, -12, 22.4), Hour=MIDNIGHT, groups=['verger_down'])
tablet(U, (3.6, -12, 19.6), 200, 'Then came the tongue that says nothing and is heard by everyone.\nMidnight was last.')
for x in (-4.9, 4.9):
    prop(U, 'Ringer', (x, -12, 25.8), 180)
    prop(U, 'Candles', (x, -12, 18.2), LightRange=7.0)
checkpoint(U, 'ShrinePoint', (0, -12, 18.4), size=(5, 4, 2))
key_light(U, (0, -5.3, 22), 10, 2.6, 60, (.86, .9, 1))

# ---------------------------------------------------------------------------- the roof
R = node('Roof', 'Node3D')
place('Gate', 'RoofLid', R, (-8, 32, 8), Style=LID, groups=['peal'])
for side, (x, z) in enumerate((((-20, 20), (-20, -19)), ((-20, 20), (19, 20)), ((-20, -19), (-19, 19)), ((19, 20), (-19, 19)))):
    block('Parapet', MASONRY, x, (32, 33.3), z, MATS['roof', 0], 32, 6)
    along = 0 if x[1] - x[0] > 2 else 1
    for i in range(10):
        at = -18.4 + 4.09 * i
        spot = ((at - .9, at + .9), z) if along == 0 else (x, (at - .9, at + .9))
        block('Merlon', MASONRY, spot[0], (33.3, 34.8), spot[1], MATS['roof', 0], 32, 6)
# Nobody falls off: the air above the parapet holds the hero, not his arrows.
for name, size, at in (('North', (40, 26, 1), (0, 45, -19.5)), ('South', (40, 26, 1), (0, 45, 19.5)), ('West', (1, 26, 40), (-19.5, 45, 0)), ('East', (1, 26, 40), (19.5, 45, 0))):
    shape = sub('BoxShape3D', 'Shape_air' + name, size=vec3(*size))
    body = node('Air' + name, 'StaticBody3D', R, groups=['noclimb'], position=vec3(*at), collision_layer=32, collision_mask=0)
    node('Collision', 'CollisionShape3D', body, shape=f'SubResource("{shape}")')
for x in (-18.3, 18.3):     # flush with the corner: no pocket behind them to be caught in
    for z in (-18.3, 18.3):
        pier(R, (x, 32, z), 7)
        prop(R, 'Candles', (x * .93, 32, z * .93), LightRange=12.0, LightEnergy=2.4)
for i, (x, z) in enumerate(((10, 9), (-11, -7), (9, -11))):
    place('PulseVent', 'RoofVent', R, (x, 32, z), groups=['arena_vents'], Radius=2.4, Height=12.0, Speed=9.0, Gather=4.0, Asleep='true')
place('ArrowRack', 'RackEast', R, (18.5, 32, 0))
place('ArrowRack', 'RackWest', R, (-18.5, 32, 1))
place('BossRoom', 'Summit', R, (0, 32, 0), Scene='"res://scenes/Curfew.tscn"', Size=vec3(37, 14, 37), BossAt=vec3(0, 3.6, -8.5), Entrance=path('../RoofLid'), Reward=path('../Relief'), Id='"belfry_curfew"')
place('Relay', 'Relief', R, (0, 32, 0), Group='"curfew_down"')
T = place('Reveal', 'Treasure', R, (0, 32, 12), groups=['curfew_down'])
place('Pickup', 'HeartVessel', T, (0, 0, 0), Kind=1, Id='"belfry_heart"')
T = place('Reveal', 'WayOut', R, (12, 32, 12.5), groups=['curfew_down'])
node('Wind', 'Area3D', T, script=f'ExtResource("{UPDRAFT}")', Speed=0.0, Radius=1.7, Height=8.0)
place('Portal', 'Portal', T, (0, 0, 0), Scene='"res://scenes/TestRoom.tscn"', Arrival='"BelfryGate"', Size=vec3(2.4, 4, 2.4))
node('RoofGlow', 'OmniLight3D', R, position=vec3(0, 38, 0), light_color=color(.7, .74, 1), light_energy=1.0, omni_range=24.0)

check_paths()
write(ROOT / 'scenes' / 'HourlessBelfry.tscn')
