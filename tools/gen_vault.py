"""
Generates scenes/BreathlessVault.tscn - the first dungeon.

  python tools/gen_vault.py

Like the test room, the output is a normal Godot scene that can be edited in the editor
afterwards, and re-running this script overwrites those edits.

Layout (metres, north = -Z; W and E wings mirror each other around the well):

  entrance stairs (z 56..34, from y 4 down to 0)
  vestibule       (z 32..16)              fight: Clinkers; crawl hole to an urn nook
  the well        (28 x 28, 24 m high)    hub with the sealed iris, galleries at y 9 and y 12
  west  drift floor -> root shaft (climb) -> hall above the drift floor (y 9): fight, breath 1
  east  wind lattice -> long exhale (glide) -> hall above the lattice (y 9): fight, breath 2
  both halls open onto the west/east galleries (y 9) of the well. With both breaths the iris
  opens and its wind lifts the hero to the north gallery (y 12) or a hidden niche to the south
  north shrine -> Borrun's lair (34 x 34) -> treasure room and the way out

Walls and columns are in the "noclimb" group; only the rough rock in the root shaft and the
0.8 m rims of floors and ledges can be climbed.
"""
import posixpath
import re

from scenekit import ROOT, color, ext_res, node, nodes, sub, vec3, write

SHADER = ext_res('Shader', 'res://shaders/vault.gdshader')
PLAYER = ext_res('PackedScene', 'res://scenes/Player.tscn')
HUD = ext_res('Script', 'res://scripts/UI/Hud.cs')
ENEMY = {n: ext_res('PackedScene', f'res://scenes/{n}.tscn') for n in ('Gnarl', 'Clinker', 'Whistler')}
UPDRAFT = ext_res('Script', 'res://scripts/World/Updraft.cs')
SCRIPT = {n: ext_res('Script', f'res://scripts/Dungeon/{n}.cs') for n in (
    'VaultDirector', 'VaultProp', 'Gate', 'Checkpoint', 'Abyss', 'Urn', 'Pickup', 'GaleSeed', 'Tablet', 'PulseVent',
    'WellIris', 'DriftFloor', 'WindLattice', 'BattleRoom', 'BossRoom', 'Portal')}


def stone(rid, rgb, kind):
    return sub('ShaderMaterial', 'Mat_' + rid, shader=f'ExtResource("{SHADER}")',
               **{'shader_parameter/base_color': color(*rgb), 'shader_parameter/surface': kind})


TINTS = {'gate': (.60, .57, .48), 'well': (.50, .60, .60), 'west': (.56, .58, .45), 'east': (.54, .60, .64), 'lair': (.50, .50, .52)}
MATS = {(t, kind): stone(f'{t}{kind}', tuple(c * (1, .92, .8)[kind] for c in rgb), kind) for t, rgb in TINTS.items() for kind in (0, 1, 2)}
ROCK = stone('rock', (.60, .56, .47), 3)
OCULUS = sub('StandardMaterial3D', 'Mat_oculus', shading_mode=0, albedo_color=color(.75, .95, 1.0), emission_enabled='true',
             emission=color(.6, .9, 1.0), emission_energy_multiplier=1.6)
sub('Environment', 'Env', background_mode=1, background_color=color(.02, .05, .07), ambient_light_source=2,
    ambient_light_color=color(.58, .66, .76), ambient_light_energy=.60, tonemap_mode=4, tonemap_white=6.0,
    ssao_enabled='true', ssao_radius=1.2, ssao_intensity=2.4, glow_enabled='true', glow_intensity=.55, glow_bloom=.02,
    fog_enabled='true', fog_light_color=color(.10, .24, .28), fog_density=.006, fog_sky_affect=0.0,
    volumetric_fog_enabled='true', volumetric_fog_density=.006, volumetric_fog_albedo=color(.65, .9, .95),
    volumetric_fog_length=48.0, volumetric_fog_ambient_inject=.1,
    adjustment_enabled='true', adjustment_contrast=1.08, adjustment_saturation=1.06)

node('BreathlessVault', 'Node3D', parent=None, script=f'ExtResource("{SCRIPT["VaultDirector"]}")',
     Iris='NodePath("Well/Iris")', NorthGate='NodePath("Well/NorthGate")')
node('WorldEnvironment', 'WorldEnvironment', environment='SubResource("Env")')
MASONRY = node('Masonry', 'Node3D', groups=['noclimb'])   # walls, ceilings, bodies of ledges
FLOORS = node('Floors', 'Node3D')                         # anything the hero may pull up onto
node('Player', instance=PLAYER, position=vec3(0, 4, 52))
node('UI', 'CanvasLayer')
node('Hud', 'Control', 'UI', layout_mode=3, anchors_preset=15, anchor_right=1.0, anchor_bottom=1.0,
     grow_horizontal=2, grow_vertical=2, mouse_filter=2, script=f'ExtResource("{HUD}")')


# ---------------------------------------------------------------------------- helpers
_names = {}


def unique(name, parent):
    # Count per parent, so each wing can have its own "HallOut" and node paths stay predictable.
    n = _names[parent, name] = _names.get((parent, name), 0) + 1
    return name if n == 1 else f'{name}{n}'


def check_paths():
    """Every NodePath in the scene must lead to a node: a broken one would leave a gate shut for good."""
    known, links = {'.'}, []
    for text in nodes:
        name, parent = re.search(r'name="([^"]+)"', text)[1], re.search(r'parent="([^"]+)"', text)
        path = posixpath.normpath(posixpath.join(parent[1], name)) if parent else '.'
        assert parent is None or path not in known, f'duplicate node {path}'
        known.add(path)
        links += [(path, target) for target in re.findall(r'NodePath\("([^"]+)"\)', text)]
    for path, target in links:
        assert posixpath.normpath(posixpath.join(path, target)) in known, f'{path}: nothing at {target}'
    print(f'{len(links)} node paths checked')


def SPAN(level, tall):
    # Must be written as floats: Godot reinterprets the bits of an integer here.
    return {'instance_shader_parameters/level': f'{float(level):.3f}', 'instance_shader_parameters/tall': f'{float(tall):.3f}'}


def block(name, parent, x, y, z, mat, level=0.0, tall=7.0, rot=None):
    """Box from (min, max) pairs. level and tall tell the shader where the room's floor and ceiling are."""
    props = dict(position=vec3(*((a + b) / 2 for a, b in (x, y, z))))
    if rot:
        props['rotation_degrees'] = vec3(0, rot, 0)
    return node(unique(name, parent), 'CSGBox3D', parent, **props, use_collision='true', size=vec3(*(b - a for a, b in (x, y, z))),
                material=f'SubResource("{mat}")',
                **SPAN(level, tall))


def room(name, tint, x, y, z, openings=(), level=None):
    """Interior box with 1 m walls. openings: (side, centre along the wall, width, sill height, height).
    level: walking height, when it is not the bottom of the box (pits)."""
    (x0, x1), (y0, y1), (z0, z1) = x, y, z
    wall, ground, roof = (MATS[tint, k] for k in range(3))
    level = y0 if level is None else level
    for side in 'NSWE':
        lo, hi = (x0 - 1, x1 + 1) if side in 'NS' else (z0, z1)
        holes = [(c - w / 2, c + w / 2, s, s + h) for sd, c, w, s, h in openings if sd == side]
        cuts = sorted({lo, hi, *(e for a, b, _, _ in holes for e in (a, b))})
        for a, b in zip(cuts, cuts[1:]):
            y_at = y0
            for _, _, s, t in sorted((o for o in holes if o[0] < (a + b) / 2 < o[1]), key=lambda o: o[2]) + [(0, 0, y1, y1)]:
                if s > y_at:
                    span = {'N': ((a, b), (z0 - 1, z0)), 'S': ((a, b), (z1, z1 + 1)), 'W': ((x0 - 1, x0), (a, b)), 'E': ((x1, x1 + 1), (a, b))}[side]
                    block(f'{name}Wall{side}', MASONRY, span[0], (y_at, s), span[1], wall, level, y1 - level)
                y_at = t
    block(f'{name}Floor', FLOORS, (x0 - 1, x1 + 1), (y0 - 1, y0), (z0 - 1, z1 + 1), ground, level)
    block(f'{name}Ceiling', MASONRY, (x0 - 1, x1 + 1), (y1, y1 + 1), (z0 - 1, z1 + 1), roof, level)


def ledge(name, tint, x, z, top, bottom, cap=.8, level=None):
    """Solid platform: dressed stone that cannot be climbed, under a rim that can be grabbed."""
    level = top - 7 if level is None else level
    if top - cap > bottom:
        block(name + 'Body', MASONRY, x, (bottom, top - cap), z, MATS[tint, 0], level, 40)
    block(name, FLOORS, x, (top - cap, top), z, MATS[tint, 1], top)


def place(kind, name, parent, pos, yaw=0, **props):
    return node(unique(name, parent), 'Node3D', parent, position=vec3(*pos), **({'rotation_degrees': vec3(0, yaw, 0)} if yaw else {}),
                script=f'ExtResource("{SCRIPT[kind]}")', **props)


def prop(parent, kind, pos, yaw=0, **props):
    return place('VaultProp', kind, parent, pos, yaw, Prop=f'"{kind}"', **props)


def doorway(parent, pos, yaw=0):
    prop(parent, 'Arch', pos, yaw, Solid='false')


def gate(parent, name, pos, yaw=0, is_open=False):
    place('Gate', name, parent, pos, yaw, StartOpen=str(is_open).lower())


def key_light(parent, pos, reach, energy=3.0, angle=58, tint=(.72, .88, 1.0), fog=1.0):
    node(unique('KeyLight', parent), 'SpotLight3D', parent, position=vec3(*pos), rotation_degrees=vec3(-90, 0, 0), light_color=color(*tint),
         light_energy=energy, light_volumetric_fog_energy=fog, shadow_enabled='true', shadow_blur=1.5, spot_range=float(reach), spot_angle=float(angle),
         spot_attenuation=.7, distance_fade_enabled='true', distance_fade_begin=46.0, distance_fade_length=10.0)


def enemy(parent, kind, pos, name=None, yaw=0, **props):
    node(unique(name or kind, parent), parent=parent, instance=ENEMY[kind], position=vec3(*pos), **({'rotation_degrees': vec3(0, yaw, 0)} if yaw else {}), **props)


def urns(parent, spots, y, heart=False):
    for x, z in spots:
        node(unique('Urn', parent), 'StaticBody3D', parent, position=vec3(x, y, z), script=f'ExtResource("{SCRIPT["Urn"]}")',
             **({'Heart': 'true'} if heart else {}))


def cells(pairs):
    return 'PackedVector2Array(' + ', '.join(f'{a}, {b}' for a, b in pairs) + ')'


DOOR = (3, 4)   # every main doorway is 3 m wide and 4 m high

# ---------------------------------------------------------------------------- entrance stairs
G = node('Entrance', 'Node3D')
room('Entrance', 'gate', (-6, 6), (0, 11), (34, 56), [('N', 0, 3, 0, 4)])
block('Landing', FLOORS, (-6, 6), (0, 4), (44, 56), MATS['gate', 1], 0, 11)
for i in range(19):
    top = .2 * (19 - i)
    block('Step', FLOORS, (-6, 6), (0, top), (43.6 - .4 * i, 44 - .4 * i), MATS['gate', 1], 0, 11)
for x in (-5, 5):
    for z in (54.6, 47):
        prop(G, 'Column', (x, 4, z), Height=7.0)
    prop(G, 'Brazier', (x * .84, 4, 50.6))
    prop(G, 'Guardian', (x * .86, 0, 35.2), yaw=0)
place('Tablet', 'Tablet', G, (2.6, 4, 48.4), 25, Text='"Here the wind was born, and here it was swallowed.\\nTwo breaths are missing from the well. Bring them home."')
prop(G, 'Rubble', (-4.3, 4, 45.6), 40)
place('Checkpoint', 'Checkpoint', G, (0, 0, 35.6), Size=vec3(8, 4, 1.5))
key_light(G, (0, 10.6, 46), 16, 2.6)
doorway(G, (0, 0, 33))
gate(G, 'VestibuleIn', (0, 0, 33), is_open=True)

# ---------------------------------------------------------------------------- vestibule
V = node('Vestibule', 'Node3D')
room('Vestibule', 'gate', (-8, 8), (0, 7), (16, 32), [('N', 0, 3, 0, 4), ('S', 0, 3, 0, 4), ('E', 24, 2, 0, 1.3)])
room('Nook', 'gate', (10, 14), (0, 3.4), (22, 26), [('W', 24, 2, 0, 1.3)])
gate(V, 'VestibuleOut', (0, 0, 15))
doorway(V, (0, 0, 15))
F = place('BattleRoom', 'Ambush', V, (0, 0, 24), Size=vec3(13, 5, 10), Entrance='NodePath("../../Entrance/VestibuleIn")', Exit='NodePath("../VestibuleOut")')
for x, z in ((-4, -3), (4, -3), (0, -5)):
    enemy(F, 'Clinker', (x, .1, z), yaw=180)
for x in (-6.9, 6.9):
    for z in (17.2, 30.8):
        prop(V, 'Column', (x, 0, z), Height=7.0)
    prop(V, 'Brazier', (x * .94, 0, 20.4))
prop(V, 'Rubble', (-6.4, 0, 27.4), 10)
urns(V, ((6.9, 26.4), (6.2, 27.3), (-7.1, 24.2)), 0)
urns(V, ((12.9, 23), (12.9, 25), (13.2, 24)), 0, heart=True)
node('NookLight', 'OmniLight3D', V, position=vec3(12, 2.4, 24), light_color=color(.36, 1, .9), light_energy=.9, omni_range=4.0)
key_light(V, (0, 6.7, 24), 11, 2.2, 64)

# ---------------------------------------------------------------------------- the well (hub)
H = node('Well', 'Node3D')
room('Well', 'well', (-14, 14), (0, 24), (-14, 14),
     [('S', 0, 3, 0, 4), ('S', 0, 3, 12, 4), ('N', 0, 3, 12, 4)] + [(s, 0, 3, y, 4) for s in 'WE' for y in (0, 9)])
place('WellIris', 'Iris', H, (0, 0, 0), Height=18.0)
ledge('NorthGallery', 'well', (-14, 14), (-14, -9), 12, 11, cap=1)
for sx in (-1, 1):
    ledge('SideGallery', 'well', tuple(sorted((14 * sx, 10.8 * sx))), (-3.4, 3.4), 9, 8, cap=1)
    for z in (-2.9, 2.9):
        prop(H, 'Column', (11.4 * sx, 0, z), Height=8.0)
    prop(H, 'Column', (6.6 * sx, 0, -9.9), Height=11.0)
    prop(H, 'Column', (13 * sx, 0, 13), Height=24.0)
    prop(H, 'Guardian', (4.4 * sx, 0, -12.6))
    prop(H, 'Brazier', (8.4 * sx, 0, 8.4), LightRange=11.0, LightEnergy=2.2)
    prop(H, 'Brazier', (8.8 * sx, 0, -7.4), LightRange=10.0)
    prop(H, 'Brazier', (4.2 * sx, 12, -10.2))
    prop(H, 'Chimes', (7.5 * sx, 23.9, 5.5), Solid='false')
    prop(H, 'Chimes', (9.5 * sx, 23.9, -3.5), 30, Solid='false')
    doorway(H, (15 * sx, 0, 0), 90)
    doorway(H, (15 * sx, 9, 0), 90)
prop(H, 'Rubble', (11.6, 0, 9.2), 75)
prop(H, 'Rubble', (-10.8, 0, -11.9), 20)
urns(H, ((-12.6, 7.6), (-12.9, 8.7), (12.8, -8), (-1.2, -13), (1.2, -13)), 0)
place('Tablet', 'Tablet', H, (3.4, 0, 9.6), -18, Text='"The well sleeps under eight petals of stone.\\nWest, the drifting stones. East, the bent wind. Each hall hides a breath."')
place('Checkpoint', 'Checkpoint', H, (0, 0, 11.6), Size=vec3(5, 4, 2))
doorway(H, (0, 12, -15))
gate(H, 'NorthGate', (0, 12, -15))
doorway(H, (0, 12, 15), 0)
node('Oculus', 'CSGCylinder3D', H, position=vec3(0, 23.98, 0), radius=3.4, height=.1, sides=32, material=f'SubResource("{OCULUS}")')
key_light(H, (0, 23.6, 0), 30, 9.0, 34, (.66, .93, 1.0), fog=3.4)
node('WellFill', 'OmniLight3D', H, position=vec3(0, 13, 0), light_color=color(.5, .75, .95), light_energy=1.1, omni_range=20.0)
# A niche above the entrance that only the wind reaches.
room('Niche', 'well', (-4, 4), (12, 17), (16, 23), [('N', 0, 3, 12, 4)])
place('Pickup', 'BreathVessel', H, (0, 12, 20), Kind=2, Id='"niche_vessel"')
urns(H, ((-3, 21.6), (3, 21.6)), 12, heart=True)

# ---------------------------------------------------------------------------- west wing
W = node('WestWing', 'Node3D')
room('Drift', 'west', (-34, -16), (0, 8), (-9, 9), [('E', 0, 3, 0, 4), ('W', 0, 3, 0, 4)])
place('DriftFloor', 'DriftFloor', W, (-25, 0, 0), Stumps=cells([(0, 1), (1, 1), (2, 4), (6, 6)]), Stones=cells([(1, 4), (4, 5)]),
      Plates=cells([(1, 2), (2, 5)]), ResetAt=vec3(8.1, 0, -4.2), Gate='NodePath("../DriftGate")')
gate(W, 'DriftGate', (-35, 0, 0), 90)
doorway(W, (-35, 0, 0), 90)
place('Tablet', 'Tablet', W, (-16.9, 0, 3.4), 180, Text='"The drift stones ride on air. Strike one and it flees your blade\\nuntil something stops it. Another stone will do.\\nStrike the red stone to begin again."')
place('Checkpoint', 'Checkpoint', W, (-17.2, 0, 0), 90, Size=vec3(3, 4, 1.6))
for x in (-33.1, -16.9):
    for z in (-8.1, 8.1):
        prop(W, 'Column', (x, 0, z), Height=8.0)
for x, z in ((-25, -8.3), (-25, 8.3)):
    prop(W, 'Brazier', (x, 0, z), LightEnergy=2.0, LightRange=11.0)
key_light(W, (-25, 7.7, 0), 13, 3.4, 66)

# Root shaft: two pitches of rough rock with a rest ledge between them.
room('Shaft', 'west', (-50, -36), (0, 17), (-8, 8), [('E', 0, 3, 0, 4), ('E', 0, 3, 9, 4)])
C = node('Rock', 'Node3D', W)
block('RockLower', C, (-43, -36), (0, 4.5), (2, 8), ROCK)
block('RockUpper', C, (-41, -36), (4.5, 9), (-8, -3), ROCK)
ledge('ShaftMid', 'west', (-43, -36), (-8, -2), 4.5, 0, cap=.5, level=0)
block('ShaftBridge', FLOORS, (-43, -36), (4, 4.5), (-2, 2), MATS['west', 1], 0)
ledge('ShaftTop', 'west', (-41, -36), (-3, 8), 9, 4.5, cap=.5, level=4.5)
for z in (3, 5, 7):
    for y in (1, 3):
        prop(W, 'Vines', (-43, y + .15, z), -90)
for z in (-7, -5):
    for y in (5.5, 7.5):
        prop(W, 'Vines', (-41, y + .15, z + .5), -90)
place('Tablet', 'Tablet', W, (-47.2, 0, 1.8), 90, Text='"Dressed stone refuses the hand. Rough stone remembers it."')
place('Checkpoint', 'ShaftFoot', W, (-44.6, 0, 0), 90, Size=vec3(5, 4, 2))
place('Checkpoint', 'ShaftHead', W, (-38.4, 9, 0), -90, Size=vec3(6, 4, 3.6))
enemy(W, 'Clinker', (-47, .1, -5), yaw=-90)
enemy(W, 'Clinker', (-47.5, .1, 5.5), yaw=-90)
for x, z in ((-49, -7), (-49, 7)):
    prop(W, 'Column', (x, 0, z), Height=17.0)
prop(W, 'Brazier', (-48.6, 0, 0), LightEnergy=2.2, LightRange=12.0)
prop(W, 'Brazier', (-37.2, 9, 6.6))
urns(W, ((-37, -6.9), (-38, -7.1)), 9)
urns(W, ((-42.2, 7.2), ), 4.5, heart=True)
key_light(W, (-46, 16.7, 0), 20, 4.0, 50, fog=1.8)

# Hall above the drift floor.
room('WestHall', 'west', (-34, -16), (9, 16), (-9, 9), [('E', 0, 3, 9, 4), ('W', 0, 3, 9, 4)])
gate(W, 'HallIn', (-35, 9, 0), 90, is_open=True)
doorway(W, (-35, 9, 0), 90)
gate(W, 'HallOut', (-15, 9, 0), 90)
place('GaleSeed', 'WestBreath', W, (-20, 9, 0), ExitGate='NodePath("../HallOut")')
F = place('BattleRoom', 'WestFight', W, (-25.5, 9, 0), Size=vec3(13, 5, 15), Entrance='NodePath("../HallIn")', Seed='NodePath("../WestBreath")')
enemy(F, 'Gnarl', (3, .1, 0), yaw=90)
enemy(F, 'Clinker', (1.5, .1, -5), yaw=90)
enemy(F, 'Clinker', (1.5, .1, 5), yaw=90)
for x in (-33.1, -25, -16.9):
    for z in (-8.1, 8.1):
        prop(W, 'Column', (x, 9, z), Height=7.0)
for x, z in ((-29, -7.9), (-29, 7.9), (-20.8, -7.9), (-20.8, 7.9)):
    prop(W, 'Brazier', (x, 9, z))
urns(W, ((-32.6, 5.6), (-32.8, 6.6), (-17.4, -6)), 9)
key_light(W, (-25, 15.7, 0), 12, 2.6, 66)

# ---------------------------------------------------------------------------- east wing
E = node('EastWing', 'Node3D')
room('Lattice', 'east', (16, 34), (0, 8), (-9, 9), [('W', 0, 3, 0, 4), ('E', 0, 3, 0, 4)])
place('WindLattice', 'WindLattice', E, (25, 0, 0), SourceRow=4, Vanes=cells([(4, 2), (4, 4), (4, 0), (2, 0), (2, 2)]),
      Start='PackedInt32Array(1, 0, 0, 1, 0)', Wheels=cells([(4, 1), (2, 4), (3, 0)]), Blocks=cells([(1, 1)]), Gate='NodePath("../LatticeGate")')
gate(E, 'LatticeGate', (35, 0, 0), 90)
doorway(E, (35, 0, 0), 90)
place('Tablet', 'Tablet', E, (17, 0, 3.0), 180, Text='"One breath, three wheels.\\nStrike a sail and it will throw the wind the other way."')
place('Checkpoint', 'Checkpoint', E, (17.2, 0, 0), -90, Size=vec3(3, 4, 1.6))
for x in (16.9, 33.1):
    for z in (-8.1, 8.1):
        prop(E, 'Column', (x, 0, z), Height=8.0)
for x in (21.6, 28.4):
    prop(E, 'Brazier', (x, 0, -8.3), LightEnergy=1.9)
prop(E, 'Brazier', (25, 0, 8.4), LightEnergy=1.9)
key_light(E, (25, 7.7, 0), 13, 3.4, 66)

# The long exhale: a rising spiral of ledges over a pit, joined by breathing vents.
room('Exhale', 'east', (36, 60), (-14, 19), (-12, 12), [('W', 0, 3, 0, 4), ('W', -6.5, 3, 9, 4)], level=0)
ledge('ExhaleStart', 'east', (36, 41), (-2.5, 12), 0, -14, level=0)
ledge('IslandLow', 'east', (50.5, 55.5), (4.5, 9.5), 2, -14, level=0)
ledge('IslandHigh', 'east', (50.5, 55.5), (-9.5, -4.5), 5, -14, level=0)
ledge('ExhaleEnd', 'east', (36, 41), (-12, -3.5), 9, -14, level=0)
for name, x, z, top, props in (('VentA', 47, 7, -4, dict(Height=10.5)), ('VentB', 53, 0, -2, dict(Height=11.5, OnTime=3.6, OffTime=2.4)),
                               ('VentC', 47, -7, 0, dict(Height=13.5, OnTime=3.6, OffTime=2.4, Phase=3.0))):
    node(name + 'Chimney', 'CSGCylinder3D', MASONRY, position=vec3(x, (top - 14) / 2, z), use_collision='true', radius=2.7, height=float(top + 14), sides=12,
         material=f'SubResource("{MATS["east", 0]}")', **SPAN(0, 40))
    place('PulseVent', name, E, (x, top, z), **props)
place('Abyss', 'Pit', E, (48, -12.4, 0), Size=vec3(24, 2.4, 24))
place('Tablet', 'Tablet', E, (39.4, 0, 9.6), 180, Text='"Leap, then spread your sails where the air climbs.\\nSome vents breathe in turns: watch the rim.\\nWhat is breathed at you can be breathed back. A shield will do."')
place('Checkpoint', 'ExhaleStartPoint', E, (38.6, 0, 3), -90, Size=vec3(10, 4, 4.6))
place('Checkpoint', 'IslandLowPoint', E, (53, 2, 7), 0, Size=vec3(4.6, 3, 4.6))
place('Checkpoint', 'IslandHighPoint', E, (53, 5, -7), 90, Size=vec3(4.6, 3, 4.6))
place('Checkpoint', 'ExhaleEndPoint', E, (38.6, 9, -6.5), 90, Size=vec3(6, 4, 4.6))
enemy(E, 'Whistler', (54, 5, -8), 'PerchWhistler', yaw=180, Leash=1.4)
prop(E, 'Brazier', (37, 0, 11), LightEnergy=2.0, LightRange=11.0)
prop(E, 'Brazier', (54.8, 2, 8.8))
prop(E, 'Brazier', (54.8, 5, -8.9))
prop(E, 'Brazier', (37, 9, -11), LightEnergy=2.0, LightRange=11.0)
urns(E, ((37, 9.4), (37.1, 8.2)), 0)
urns(E, ((51.2, 8.9), ), 2, heart=True)
urns(E, ((37, -4.3), (39.8, -11.3)), 9, heart=True)
for x, z in ((46, 11.2), (58, -10.6), (58.6, 10.4)):
    prop(E, 'Chimes', (x, 18.9, z), Solid='false')
key_light(E, (49, 18.7, 0), 38, 6.0, 42, fog=2.2)

# Hall above the lattice.
room('EastHall', 'east', (16, 34), (9, 16), (-9, 9), [('W', 0, 3, 9, 4), ('E', -6.5, 3, 9, 4)])
gate(E, 'HallIn', (35, 9, -6.5), 90, is_open=True)
doorway(E, (35, 9, -6.5), 90)
gate(E, 'HallOut', (15, 9, 0), 90)
place('GaleSeed', 'EastBreath', E, (20, 9, 0), ExitGate='NodePath("../HallOut")')
F = place('BattleRoom', 'EastFight', E, (25, 9, 0), Size=vec3(14, 5, 16), Entrance='NodePath("../HallIn")', Seed='NodePath("../EastBreath")')
enemy(F, 'Whistler', (-3, 0, -4), yaw=-90)
enemy(F, 'Whistler', (-1, 0, 5), yaw=-90)
enemy(F, 'Clinker', (0, .1, 0), yaw=-90)
for x in (16.9, 33.1):
    for z in (-8.1, 8.1):
        if (x, z) != (33.1, -8.1):
            prop(E, 'Column', (x, 9, z), Height=7.0)
for x, z in ((25, -8.1), (29, 8.1), (20.8, 8.1)):
    prop(E, 'Brazier', (x, 9, z))
urns(E, ((32.8, 5.8), (32.7, 6.9), (17.4, 6)), 9)
key_light(E, (25, 15.7, 0), 12, 2.6, 66)

# ---------------------------------------------------------------------------- north shrine and lair
N = node('North', 'Node3D')
room('Shrine', 'lair', (-6, 6), (12, 19), (-28, -16), [('S', 0, 3, 12, 4), ('N', 0, 3, 12, 4)])
place('Checkpoint', 'Checkpoint', N, (0, 12, -19.4), Size=vec3(11, 4, 5))
place('Tablet', 'Tablet', N, (2.7, 12, -24.2), -20, Text='"Borrun swallowed the wind and locked it under his shell.\\nHe is heavier than his own feet can stop. He spits what he cannot keep.\\nWhere he stamps, the floor lets go of its breath: rise, and fall on him."')
for sx in (-1, 1):
    prop(N, 'Guardian', (4.4 * sx, 12, -26.4))
    prop(N, 'Brazier', (4.9 * sx, 12, -21.6))
    prop(N, 'Column', (5.2 * sx, 12, -17), Height=7.0)
urns(N, ((-5, -23.4), (-5.1, -24.5), (5.2, -23.6), (-4.6, -19)), 12, heart=True)
key_light(N, (0, 18.7, -22), 11, 2.4, 62)
doorway(N, (0, 12, -29))
gate(N, 'LairIn', (0, 12, -29), is_open=True)

room('Lair', 'lair', (-17, 17), (12, 28), (-64, -30), [('S', 0, 3, 12, 4), ('N', 0, 3, 12, 4)])
for sx in (-1, 1):
    for sz in (-1, 1):
        cx, cz = 15.2 * sx, -47 + 15.2 * sz
        block('LairCorner', MASONRY, (cx - 6, cx + 6), (12, 28), (cz - 1.6, cz + 1.6), MATS['lair', 0], 12, 16, rot=45 * sx * sz)
        prop(N, 'Column', (9.6 * sx, 12, -47 + 9.6 * sz), Height=16.0)
        prop(N, 'Brazier', (11.7 * sx, 12, -47 + 11.7 * sz), LightEnergy=2.6, LightRange=14.0)
place('BossRoom', 'Lair', N, (0, 12, -47), Size=vec3(26, 6, 25), BossAt=vec3(0, .02, -7), Entrance='NodePath("../LairIn")', Exit='NodePath("../LairOut")')
for x, z in ((0, -36.6), (-9.6, -48.5), (9.6, -48.5)):
    node(unique('ArenaVent', N), 'Node3D', N, groups=['arena_vents'], position=vec3(x, 12, z), script=f'ExtResource("{SCRIPT["PulseVent"]}")',
         Radius=2.4, Height=10.0, Speed=8.0, Gather=4.0, Asleep='true')
key_light(N, (0, 27.6, -47), 24, 8.0, 52, (.6, .85, 1.0), fog=2.4)
node('LairFill', 'OmniLight3D', N, position=vec3(0, 20, -47), light_color=color(.45, .7, .95), light_energy=1.3, omni_range=22.0)
doorway(N, (0, 12, -65))
gate(N, 'LairOut', (0, 12, -65))

room('Treasure', 'well', (-7, 7), (12, 20), (-80, -66), [('S', 0, 3, 12, 4)])
place('Pickup', 'HeartVessel', N, (0, 12, -70.4), Kind=1, Id='"vault_heart"')
for sx in (-1, 1):
    prop(N, 'Column', (6.1 * sx, 12, -67), Height=8.0)
    prop(N, 'Guardian', (4.6 * sx, 12, -77.4), -20 * sx)
    prop(N, 'Brazier', (5.4 * sx, 12, -72))
node('WayOutWind', 'Area3D', N, position=vec3(0, 12, -76.4), script=f'ExtResource("{UPDRAFT}")', Speed=0.0, Radius=1.7, Height=8.0)
place('Portal', 'WayOut', N, (0, 12, -76.4), Scene='"res://scenes/TestRoom.tscn"', Arrival='"VaultGate"', Size=vec3(2.4, 4, 2.4))
place('Tablet', 'Tablet', N, (3, 12, -73.6), -30, Text='"The wind knows the way up. Step into it."')
key_light(N, (0, 19.7, -74), 12, 4.0, 56, (.7, 1.0, .95), fog=2.0)

check_paths()
write(ROOT / 'scenes' / 'BreathlessVault.tscn')
