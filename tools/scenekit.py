"""Writes Godot text scenes: shared by gen_test_room.py and gen_vault.py."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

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


def write(path):
    out = ['[gd_scene format=3]', '']
    out += [f'[ext_resource type="{k}" path="{p}" id="{i}"]' for k, p, i in ext]
    out.append('')
    out += [s + '\n' for s in subs]
    out += [n + '\n' for n in nodes]
    path.write_text('\n'.join(out), encoding='utf-8')
    print(f'wrote {path} ({len(nodes)} nodes)')
