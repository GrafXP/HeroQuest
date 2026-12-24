# /// script
# requires-python = ">=3.11,<3.13"
# dependencies = ["numpy", "scipy", "skia-python"]
# ///
"""Lays the state of the work over the world map: docs/world-progress.png.

    uv run docs/world_progress.py

What is planned comes from world_plan.py, mechanics.md and the books in docs/overworld. What is built is read from the
code of the game: everything that can be finished leaves a mark there, mostly the name of its event in the journal. The
marks of things that do not exist yet are the names they are expected to get. Whoever builds one under another name
changes it here.
"""
import gzip
import contextlib
import io
import re
import runpy
import sys
from datetime import date

import skia
from scipy.ndimage import binary_erosion

from world_plan import *

HERE = Path(__file__).parent
ROOT = HERE.parent
CODE = '\n'.join(p.read_text(encoding='utf-8') for p in sorted((ROOT / 'scripts').rglob('*.cs')))
S, PAD, PANEL = 3, 70, 860                                    # as in world_map.py

REGION_MARKS = [('Home Meadows', 'HomeMeadows', 1), ('High Cliffs', 'HighCliffs', 2), ('The Sink', 'TheSink', 8), ('Mill Water', 'MillWater', 6),       # in the order they are built
                ('Rootwood', 'Rootwood', 5), ('Forge Peaks', 'ForgePeaks', 4), ('Grey Moor', 'GreyMoor', 3), ('Salt Coast', 'SaltCoast', 7)]
DOOR_MARKS = {1: 'Gatehouse()', 2: 'LampRoom()', 3: '"mill_door"', 4: '"crypt_door"', 5: '"forge_wall"', 6: '"five_seals"'}
SECRET_MARKS = {
    'Skerry below the high cliffs': 'skerry', 'Two lamps in the cliff wall': 'two_lamps', 'Chimes in the old oak': 'old_oak', 'Bell across the river': 'echo_vault', 'Raised rope bridge': 'raised_bridge',
    'Hanging basket at the cliff': 'hanging_basket', 'Barrow in the home meadow': 'home_barrow', 'Three knots in the wood': 'three_knots', 'Sea stack in the east': 'sea_stack', 'The great chimney': 'chimney_gift',
    'Root cellar on the moor': 'root_cellar', 'Cracked sea wall': 'sea_wall', 'Old gallery': 'gallery_gift', 'Row of moor stones': 'moor_row', 'Three icicles in a row': 'icicles',
}
TRAILS = {'A': 'Bread for the road', 'B': 'Letters on the wind', 'C': 'The missing hour', 'D': 'Last boat across', 'E': 'Where the deer went', 'F': 'Fire under the snow', 'G': 'A coast on two charts',
          'H': 'Both halves of a house', 'J': 'The long way home'}

# ---- what there is --------------------------------------------------------------------------------------------
regions = [(name, f'new {mark}()' in CODE, zone) for name, mark, zone in REGION_MARKS]
dungeons = [(n, name, at, off, DOOR_MARKS[n] in CODE, bool(re.search(rf'"dungeon_{n}_\w+", Scene', CODE))) for n, name, at, *_, off in DUNGEONS]
secrets = [(what, at, f'"{SECRET_MARKS[what]}"' in CODE) for _, at, what in SECRETS]
needs = {what: ITEM_NAMES[item].split(',')[0] for item, _, what in SECRETS}
puzzles = []
for book in sorted((HERE / 'overworld').glob('[a-j]-*.md')):
    for code, name, x, z in re.findall(r'^\| \[([A-J]\d)\]\([^)]*\) \| ([^|]+?) \| [^|]+ \| ([\d.]+), ([\d.]+) \|', book.read_text(encoding='utf-8'), re.M):
        puzzles.append((code, name, (float(x), float(z)), f'"trail_{code.lower()}"' in CODE))
rows = re.findall(r'^\| \d+ \| \*\*([^*]+)\*\*([^|]*)\|', (HERE / 'mechanics.md').read_text(encoding='utf-8'), re.M)
named = lambda names: sum(f'"{n}"' in CODE for n in names)
source = lambda name: next((ROOT / 'scripts').rglob(name)).read_text(encoding='utf-8')
totals = [
    ('Regions furnished', sum(b for _, b, _ in regions), len(regions)),
    ('Dungeon entrances', sum(d[4] for d in dungeons), len(dungeons)),
    ('Dungeons inside', sum(d[5] for d in dungeons), len(dungeons)),
    ('Secrets that need an item', sum(b for *_, b in secrets), len(secrets)),
    ('Puzzles on the open island', sum(p[3] for p in puzzles), len(puzzles)),
    ('Camps with a fire', named(n for n, *_ in CAMPS), len(CAMPS)),
    ('Landmarks', named(n for *_, n in LANDMARKS), len(LANDMARKS)),
    ('Camps of the enemies', len(set(re.findall(r'\bCamp\("(\w+)"', source('Strongholds.cs')))), len(STRONGHOLDS)),
    ('Giants', len(set(re.findall(r'\bGiant\("(\w+)"', source('Strongholds.cs')))), len(LAIRS)),
    ('Mechanics', sum('(built' in note for _, note in rows), len(rows)),
]

# ---- drawing ----------------------------------------------------------------------------------------------------
# The map without the names of what this one marks itself.
sys.argv = ['world_map.py', '--bare']
with contextlib.redirect_stdout(io.StringIO()): base = runpy.run_path(str(HERE / 'world_map.py'))['full'].makeImageSnapshot()
full = skia.Surface(base.width(), base.height())
c = full.getCanvas()
FONTS = Path('C:/Windows/Fonts')


def face(file, fallback):
    path = FONTS / file
    return skia.Typeface.MakeFromFile(str(path)) if path.exists() else skia.Typeface.MakeFromName(fallback, skia.FontStyle())


SERIF, BOLD, ITALIC = face('pala.ttf', 'serif'), face('palab.ttf', 'serif'), face('palai.ttf', 'serif')
PAPER, INK, DESK, DONE, TRACK, SOFT = '#f4ead2', '#2c241b', '#e4d5b2', '#1f7a3d', '#b9c39a', '#5f523f'


def col(hexa, alpha=1.): return skia.Color(*(int(hexa[i:i + 2], 16) for i in (1, 3, 5)), int(255 * alpha))


def fill(hexa, alpha=1.): return skia.Paint(Color=col(hexa, alpha), AntiAlias=True)


def line(hexa, width, alpha=1., dash=None):
    p = skia.Paint(Color=col(hexa, alpha), AntiAlias=True, Style=skia.Paint.kStroke_Style, StrokeWidth=width, StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join)
    if dash: p.setPathEffect(skia.DashPathEffect.Make(dash, 0))
    return p


def px(p): return p[0] * S + PAD, p[1] * S + PAD


def width(s, size, type_=SERIF): return skia.Font(type_, size).measureText(s)


def text(s, x, y, size, type_=SERIF, colour=INK, align='l', halo=None):
    font = skia.Font(type_, size)
    x -= {'l': 0, 'c': .5, 'r': 1}[align] * font.measureText(s)
    if halo: c.drawString(s, x, y, font, line(halo, 8, .9))
    c.drawString(s, x, y, font, fill(colour))
    return font.measureText(s)


def tick(x, y, r, colour=PAPER):
    path = skia.Path(); path.moveTo(x - .48 * r, y + .02 * r); path.lineTo(x - .12 * r, y + .38 * r); path.lineTo(x + .52 * r, y - .4 * r)
    c.drawPath(path, line(colour, max(3., .26 * r)))


def mark(x, y, r, built, form='round'):
    """Filled with a tick, or hollow. The form tells what it is, the filling whether it exists."""
    path = skia.Path()
    if form == 'round': path.addCircle(x, y, r)
    else: path.addPoly([skia.Point(x, y - r * 1.3), skia.Point(x + r * 1.3, y), skia.Point(x, y + r * 1.3), skia.Point(x - r * 1.3, y)], True)
    c.drawPath(path, line(PAPER, 9, .95))
    c.drawPath(path, fill(DONE if built else PAPER))
    c.drawPath(path, line(DONE if built else INK, 3.4))
    if built: tick(x, y, r)


def plate(x, y, w, h):
    c.drawRoundRect(skia.Rect.MakeXYWH(x, y, w, h), 14, 14, fill(PAPER, .95)); c.drawRoundRect(skia.Rect.MakeXYWH(x, y, w, h), 14, 14, line(INK, 2.6))


# The map steps back. What is still to be built lies under a veil with hatching, what stands keeps its colours.
c.drawImage(base, 0, 0)
raw = gzip.decompress((ROOT / 'assets/world/island.bin').read_bytes())
_, wide, deep, _ = np.frombuffer(raw, '<i4', 4)
zone = np.frombuffer(raw, np.uint8, wide * deep * 4, 24 + wide * deep * 12).reshape(deep, wide, 4)[:H, :W, 3]
zone = np.kron(zone, np.ones((S, S), np.uint8))
standing = np.isin(zone, [z for _, b, z in regions if b])
planned = np.isin(zone, [z for _, b, z in regions if not b])
big = np.kron(coast > 0, np.ones((S, S), bool))
veil = np.zeros((H * S, W * S, 4), np.uint8)


def paint(where, hexa, alpha): veil[where] = [*(int(hexa[i:i + 2], 16) * alpha for i in (1, 3, 5)), 255 * alpha]      # premultiplied


paint(~big, PAPER, .30)
paint(big & ~standing & ~planned, PAPER, .46)
paint(standing, PAPER, .16)
paint(planned, PAPER, .62)
yy, xx = np.mgrid[0:H * S, 0:W * S]
paint(planned & ((xx + yy) % 34 < 5), SOFT, .55)
for area, hexa in ((standing, DONE), (planned, INK)): paint(area & ~binary_erosion(area, iterations=5), hexa, .9)
c.drawImage(skia.Image.fromarray(veil.copy(), skia.kRGBA_8888_ColorType, skia.AlphaType.kPremul_AlphaType), PAD, PAD)
c.save(); c.clipRect(skia.Rect.MakeXYWH(PAD, PAD, W * S, H * S))

LABEL = {'Home Meadows': (400, 842), 'High Cliffs': (262, 748), 'The Sink': (574, 366), 'Mill Water': (870, 480), 'Rootwood': (972, 160), 'Forge Peaks': (430, 118), 'Grey Moor': (320, 221), 'Salt Coast': (985, 772)}
order = [name for name, b, _ in regions if not b]
plates = []                                                  # x, y, width and height of every label
for name, built, _ in regions:
    x, y = px(LABEL[name])
    note = 'built' if built else 'to build, next' if name == order[0] else 'to build'
    w = max(width(name, 44, BOLD), width(note, 30, ITALIC)) + 108
    plates.append((x - w / 2, y - 48, w, 96, name, note, built))
for n, name, at, off, door, inside in dungeons:
    x, y = px(at)
    x, y = (x, y + 92) if n == 6 else (x + off[0], y + off[1] + 6)
    w = max(width(name, 38, BOLD) + 90, 290)
    plates.append((x - w / 2, y - 46, w, 100, name, n, (door, inside)))

# Pins that would lie on each other or under a label move aside. The secrets stay where they are.
fixed = [px(at) for _, at, _ in secrets]
spots = np.array([px(p[2]) for p in puzzles])
home = spots.copy()
for _ in range(160):
    for i in range(len(spots)):
        for other, want in [(np.array(f), 50) for f in fixed] + [(spots[k], 45) for k in range(len(spots)) if k != i]:
            away = spots[i] - other
            d = max(.1, np.hypot(*away))
            if d < want: spots[i] += (away / d if d > .5 else np.array([1., .3])) * (want - d) * .5
        for x, y, w, h, *_ in plates:
            reach = np.array([w / 2, h / 2]) + 27
            off = spots[i] - (x + w / 2, y + h / 2)
            if (np.abs(off) < reach).all():
                k = int(np.argmin(reach - np.abs(off)))
                spots[i][k] += (reach[k] - abs(off[k])) * (1 if off[k] >= 0 else -1)
    spots += (home - spots) * .015
for (code, _, _, built), (x, y) in zip(puzzles, spots):
    c.drawCircle(x, y, 21, line(PAPER, 6, .9)); c.drawCircle(x, y, 21, fill(DONE if built else PAPER)); c.drawCircle(x, y, 21, line(DONE if built else INK, 2.8))
    text(code, x, y + 8, 22, BOLD, PAPER if built else INK, 'c')
for (what, at, built) in secrets: mark(*px(at), 17, built, 'diamond')
# Only those that are missing get their names.
SIDE = {'Sea stack in the east': (0, 62, 'r'), 'Cracked sea wall': (-34, -26, 'r'), 'Three icicles in a row': (34, -30, 'l'), 'The great chimney': (0, -42, 'c'), 'Old gallery': (0, 58, 'c'), 'Root cellar on the moor': (34, 44, 'l'),
        'Row of moor stones': (-34, 10, 'r')}
for what, at, built in secrets:
    if built: continue
    x, y = px(at); dx, dy, align = SIDE.get(what, (32, 10, 'l'))
    w = width(what, 29, ITALIC)
    x += dx - {'l': 0, 'c': .5, 'r': 1}[align] * w
    c.drawRoundRect(skia.Rect.MakeXYWH(x - 9, y + dy - 26, w + 18, 37), 9, 9, fill(PAPER, .92))
    text(what, x, y + dy, 29, ITALIC)

for x, y, w, h, name, note, state in plates:
    plate(x, y, w, h)
    if isinstance(note, str):
        mark(x + 46, y + 48, 24, state)
        text(name, x + 88, y + 44, 44, BOLD); text(note, x + 88, y + 81, 30, ITALIC, SOFT)
        continue
    c.drawCircle(x + 34, y + 31, 21, fill('#8e2f24')); text(str(note), x + 34, y + 42, 32, BOLD, PAPER, 'c')
    text(name, x + 66, y + 43, 38, BOLD)
    at_ = x + 34
    for s, b in zip(('door', 'inside'), state): mark(at_, y + 76, 12, b); at_ += 24 + text(s, at_ + 22, y + 85, 29) + 40
c.restore()
c.drawRect(skia.Rect.MakeXYWH(PAD, PAD, W * S, H * S), line(INK, 7))

# ---- side panel ---------------------------------------------------------------------------------------------------
L, RIGHT = PAD * 2 + W * S + 20, PAD + W * S + PAD + PANEL - 50
c.drawRect(skia.Rect.MakeXYWH(L - 26, 0, PANEL, base.height()), fill(DESK))
y = PAD + 66
text('Progress', L, y, 96, BOLD); y += 54
text(f'{date.today():%d %B %Y}. Read from the code of the game.'.lstrip('0'), L, y, 32, ITALIC); y += 18


def heading(s):
    global y
    y += 58; text(s, L, y, 42, BOLD, '#8e2f24'); y += 13; c.drawLine(L, y, RIGHT, y, line('#8e2f24', 3)); y += 4


heading('All together')
for name, have, all_ in totals:
    y += 45; text(name, L, y, 32); bar = L + 400; long = RIGHT - bar - 150
    c.drawRoundRect(skia.Rect.MakeXYWH(bar, y - 20, long, 18), 9, 9, fill(TRACK))
    if have: c.drawRoundRect(skia.Rect.MakeXYWH(bar, y - 20, max(18, long * have / all_), 18), 9, 9, fill(DONE))
    text(f'{have} of {all_}', RIGHT, y, 32, BOLD, align='r')
heading('Regions, in the order of building')
for i, (name, built, _) in enumerate(regions):
    if i % 2 == 0: y += 47
    x = L + 20 + (i % 2) * 400; mark(x, y - 11, 14, built); text(f'{i + 1}. {name}', x + 32, y, 32)
heading('Dungeons')
y += 36; text('door', RIGHT - 190, y, 28, ITALIC, SOFT, 'c'); text('inside', RIGHT - 60, y, 28, ITALIC, SOFT, 'c'); y -= 4
for n, name, _, _, door, inside in dungeons:
    y += 44; text(f'{n}. {name}', L, y, 32); mark(RIGHT - 190, y - 11, 14, door); mark(RIGHT - 60, y - 11, 14, inside)
heading('Secrets that need an item')
for what, _, built in sorted(secrets, key=lambda s: not s[2]):
    y += 42; mark(L + 18, y - 10, 11, built, 'diamond'); text(what, L + 48, y, 31); text(needs[what], RIGHT, y, 29, ITALIC, SOFT, 'r')
heading('Trails of puzzles')
for letter, name in TRAILS.items():
    mine = [p for p in puzzles if p[0][0] == letter]
    y += 42; text(letter, L + 18, y, 31, BOLD, align='c'); text(name, L + 48, y, 31); text(f'{sum(p[3] for p in mine)} of {len(mine)}', RIGHT, y, 30, BOLD, align='r')
heading('Signs')


def sign(draw, label):
    global y
    y += 50; draw(L + 30, y - 11); text(label, L + 78, y, 31)


def swatch(built):
    def draw(x, y_):
        r = skia.Rect.MakeXYWH(x - 28, y_ - 17, 56, 34)
        c.save(); c.clipRect(r); c.drawRect(r, fill('#a9b878' if built else PAPER))
        if not built:
            for k in range(-4, 9): c.drawLine(x - 28 + k * 11, y_ + 17, x + 6 + k * 11, y_ - 17, line(SOFT, 2.4, .8))
        c.restore(); c.drawRect(r, line(DONE if built else INK, 4))
    return draw


sign(swatch(True), 'A region that is furnished')
sign(swatch(False), 'A region with ground and camps only, still to build')
sign(lambda x, y_: (mark(x - 15, y_, 13, True), mark(x + 19, y_, 13, False)), 'Built, planned')
sign(lambda x, y_: (mark(x - 15, y_, 11, True, 'diamond'), mark(x + 19, y_, 11, False, 'diamond')), 'A secret that needs an item: built, planned')
sign(lambda x, y_: (c.drawCircle(x, y_, 19, fill(PAPER)), c.drawCircle(x, y_, 19, line(INK, 2.8)), text('A1', x, y_ + 7, 20, BOLD, align='c')), 'A puzzle of a trail, planned')

full.makeImageSnapshot().save(str(HERE / 'world-progress.png'), skia.kPNG)
print(f'panel ends at {y:.0f} of {base.height()}')
for name, have, all_ in totals: print(f'{name}: {have} of {all_}')
print('still to build:', ', '.join(order), '| secrets:', ', '.join(w for w, _, b in secrets if not b))
