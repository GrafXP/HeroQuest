"""Building blocks of the dungeon scenes: shared by gen_vault.py and gen_belfry.py.

A generator fills MATS, SCRIPT and ENEMY and adds two nodes to its scene: Masonry, in the group
"noclimb", for walls and ceilings, and Floors for everything the hero may pull up onto.
"""
import posixpath
import re

from scenekit import ROOT, color, node, nodes, vec3

MATS, SCRIPT, ENEMY = {}, {}, {}     # (tint, kind) -> material id, class -> script id, name -> scene id
MASONRY, FLOORS = 'Masonry', 'Floors'
LIGHT_GROUPS = []                    # groups for every key light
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


def room(name, tint, x, y, z, openings=(), level=None, ground=1, roof=1):
    """Interior box with 1 m walls. openings: (side, centre along the wall, width, sill height, height).
    level: walking height, when it is not the bottom of the box (pits). ground, roof: how thick, .5 each where one room lies
    on another, 0 for a slab() with a hole."""
    (x0, x1), (y0, y1), (z0, z1) = x, y, z
    wall, paving, vault = (MATS[tint, k] for k in range(3))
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
    if ground: block(f'{name}Floor', FLOORS, (x0 - 1, x1 + 1), (y0 - ground, y0), (z0 - 1, z1 + 1), paving, level)
    if roof: block(f'{name}Ceiling', MASONRY, (x0 - 1, x1 + 1), (y1, y1 + roof), (z0 - 1, z1 + 1), vault, level)


def slab(name, parent, x, y, z, hole_x, hole_z, mat, level=0.0):
    """A floor with a rectangular hole."""
    (a, b), (c, d) = hole_x, hole_z
    for xs, zs in (((x[0], a), z), ((b, x[1]), z), ((a, b), (z[0], c)), ((a, b), (d, z[1]))):
        block(name, parent, xs, y, zs, mat, level)


def ledge(name, tint, x, z, top, bottom, cap=.8, level=None):
    """Solid platform: dressed stone that cannot be climbed, under a rim that can be grabbed."""
    level = top - 7 if level is None else level
    if top - cap > bottom:
        block(name + 'Body', MASONRY, x, (bottom, top - cap), z, MATS[tint, 0], level, 40)
    block(name, FLOORS, x, (top - cap, top), z, MATS[tint, 1], top)


def body_of(kind):
    """The node type a C# class of the dungeon extends."""
    source = next(ROOT.glob(f'scripts/*/{kind}.cs')).read_text(encoding='utf-8')
    base = re.search(rf'class {kind} : (\w+)', source)[1]
    return base if base in ('StaticBody3D', 'AnimatableBody3D', 'Area3D') else 'Node3D'


def place(kind, name, parent, pos, yaw=0, **props):
    return node(unique(name, parent), body_of(kind), parent, position=vec3(*pos), **({'rotation_degrees': vec3(0, yaw, 0)} if yaw else {}),
                script=f'ExtResource("{SCRIPT[kind]}")', **props)


def prop(parent, kind, pos, yaw=0, **props):
    return place('VaultProp', kind, parent, pos, yaw, Prop=f'"{kind}"', **props)


def doorway(parent, pos, yaw=0):
    prop(parent, 'Arch', pos, yaw, Solid='false')


def gate(parent, name, pos, yaw=0, is_open=False):
    place('Gate', name, parent, pos, yaw, StartOpen=str(is_open).lower())


def key_light(parent, pos, reach, energy=3.0, angle=58, tint=(.72, .88, 1.0), fog=1.0):
    node(unique('KeyLight', parent), 'SpotLight3D', parent, groups=LIGHT_GROUPS, position=vec3(*pos), rotation_degrees=vec3(-90, 0, 0), light_color=color(*tint),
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
