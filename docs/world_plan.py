"""The plan of the land: every place on the island in numbers, and the shape of the ground.

docs/world_map.py draws the map from it, tools/gen_world.py builds the island of the game from it.
All places are in metres, x to the east and y to the south, from the north-west corner of the map.
In the game x is the same and y is called z.
"""
import math
import tempfile
from pathlib import Path

import numpy as np
import skia
from scipy.ndimage import distance_transform_edt, gaussian_filter, map_coordinates, zoom

W, H = 1200, 1000                # metres

# ---- the plan ----------------------------------------------------------------------------------
COAST = [(238, 132), (300, 84), (372, 94), (440, 58), (520, 68), (590, 48), (668, 72), (742, 58), (806, 98), (872, 74), (948, 86), (1010, 64), (1064, 106), (1050, 154), (1108, 190), (1138, 256),
         (1102, 318), (1124, 372), (1074, 420), (1066, 464), (1118, 500), (1144, 560), (1094, 612), (1110, 668), (1060, 716), (1010, 744), (1018, 794), (1070, 840), (1042, 876), (976, 860), (930, 834),
         (896, 884), (830, 918), (764, 894), (716, 914), (668, 880), (642, 838), (600, 842), (580, 886), (528, 928), (452, 912), (400, 874), (344, 894), (286, 850), (236, 824), (204, 770), (158, 730),
         (144, 660), (170, 602), (166, 560), (177, 505), (172, 452), (208, 404), (182, 352), (216, 306), (198, 262), (166, 228), (190, 172)]
SPIRE, SPIRE_R, SPIRE_TOP, TOWER = (72, 505), 17, 22, 45      # rock and lighthouse, metres
LAKE, LAKE_R = (868, 596), (122, 88)
SINK, SINK_R = (572, 478), 62
START = (540, 790)
TERRACE = (186, 505)             # where the glide to the lighthouse begins
SWITCH = (785, 566)              # the gate switch in the lake
# The lake is held up by a dam. When its gate opens the water sinks to the level of the old river, and what
# was a village comes out. tools/world_mill.py shapes all of it.
LAKE_FULL, LAKE_LOW = 12., 7.
MILL = (870, 596)                # the middle of the building; its door looks west
DAM = (880.5, 679.7)
CHANNEL = [(853, 506), (854, 522), (845, 548), (840, 572), (842, 596), (853, 611), (870, 612), (888, 616), (899, 632), (896, 654), (886, 668), (880.5, 679.7)]
CAUSEWAY = [(722, 580.5), (736, 581), (750, 583), (764, 586), (780, 588), (806, 590), (828, 594), (846, 596), (860, 596)]
FERRY = [(744.5, 594.6), (880, 567.6)]
HAMLET = [('house', (772, 573), 5.5), ('house', (815, 577), 5.5), ('house', (823, 609), 5.5), ('house', (774, 602), 5), ('chapel', (794, 609), 7), ('well', (804, 600), 3)]
# The crypt lies under a mound with the oldest tree of the wood on it. tools/world_wood.py shapes it.
CRYPT, CRYPT_FLOOR, CRYPT_DEEP = (988, 250), 35.2, 30.6              # middle of the round room, height of the door and of the lowest step
CANOPY = [(988, 250, 57.), (958, 263, 52.5), (931, 281, 47.5), (906, 300, 43.), (889, 314, 40.6)]      # platforms in the trees: x, z, height
KNOTS = [(1041, 297.6), (1048.4, 302.7), (1053.8, 306.4), (1059.1, 310.), (1064.8, 314)]         # where to stand, the three knots, the fist
LOG = ((1002, 297), (1022.5, 290))                                # a hollow giant that has fallen against the cliff: its lower and its upper end
# The Forge Peaks: tools/world_peaks.py cuts these ways into the rock. x, z and height. Between two bands one has to climb.
FORGE_ROAD = [(612, 244, 18.6), (580, 250, 22.5), (556, 254, 31), (546, 252, 35), (556, 246, 41), (568, 240, 47), (574, 233.6, 51), (568, 227, 55), (563.6, 221, 58.6), (559.6, 214, 63.2), (555, 208, 67.8), (549, 204.4, 71.8), (542.6, 202.4, 75.6), (536, 201, 76), (536, 198, 76)]
MINERS_WAY = [[(621, 232, 19.5), (622, 229.5, 20.5)], [(622, 224.6, 31), (606, 225.4, 40)], [(606, 221.6, 51), (621, 214.5, 63.6)], [(621.5, 204.4, 76.5), (613, 208, 82), (605.4, 212.4, 88.5)], [(603, 207, 106), (600.5, 203, 106)],
              [(604, 196.8, 118), (613, 195.8, 124)], [(613.4, 190.8, 135), (605, 191.4, 140.5)], [(603.6, 187.4, 150), (601, 183, 150)]]
ROPEWAY = [(597, 268, 18.6), (597, 189, 150)]                      # the stops of the car: floor of the lower and the upper station
HIGH_PASS = [(554, 188, 78.5), (558.4, 185.2, 80.5), (560.6, 183.8, 90.5), (566, 182, 92), (568.6, 181.2, 102.5), (570.6, 180.6, 103.5), (572.4, 180.2, 114.5), (574.4, 180, 115.5), (576, 179.9, 126.5), (583, 180.4, 132), (585, 180.8, 142.5), (588, 181.2, 143.4)]
HIGH_WAYS = [[(588, 181.2, 143.4), (593, 181.6, 145.8), (601, 183, 150), (605.5, 173, 155), (607, 164, 158.5), (610, 154, 156), (612, 147, 149.8)], [(612, 135, 149.8), (612.4, 128, 154), (617, 121, 151), (628, 118, 146), (636, 117, 143)]]
SUMMIT_WAY = [[(624.6, 141.6, 161), (627.4, 131.4, 168)], [(630.6, 130.6, 179), (634.6, 139.4, 185.5)], [(639.6, 140, 206), (647, 137, 207.5), (653, 132, 210.5), (660, 129.4, 210), (667.4, 127, 205), (674.6, 127.4, 199.5), (681, 130.4, 195), (688, 132, 194)]]
ICE_WAY = [[(692, 133, 194), (699, 137, 193.8), (709, 137, 192.4), (718, 133.4, 186)], [(721.6, 129.4, 174.6), (727.4, 126.6, 171.6)]]
ICICLES = [(727.4, 121.4), (725.8, 113.6), (724.6, 107.8), (723.4, 102), (722.1, 95.6)]      # where to stand, the three, and the hollow in the ice behind them
CHIMNEY = (640, 116)                                                # the great cold chimney: only the wind leads to its mouth
GALLERY_ROAD = [(372, 254, 14.6), (385, 248, 20.5), (397, 243, 27.5), (386, 238.6, 33), (376, 234, 38.5), (387, 229, 44.5), (398, 225.6, 50), (390, 221, 55.4), (383, 218.8, 59.6), (386, 216.6, 61.8), (388.8, 215, 63.7), (392, 213.6, 64)]
GALLERY_MOUTH = (392, 210)
STACK, STACK_R, STACK_TOP = (871, 806), 4.4, 22.6                 # the rock in the gorge behind the raised rope bridge
ITEMS = {'glider': '#1f9488', 'bow': '#5f8f2c', 'axe': '#c9761f', 'greatsword': '#b23a32', 'spear': '#6350b8'}
ITEM_NAMES = {'glider': 'Glider', 'bow': 'Bow', 'axe': 'Axe, throw and recall', 'greatsword': 'Greatsword', 'spear': 'Spear'}
# number, name, place, entrance, what blocks it, item needed, item gained, label offset
DUNGEONS = [
    (1, 'Cliff Monastery', (236, 622), (249, 636), 'The door is broken open', None, 'glider', (12, 104)),
    (2, 'Lighthouse', SPIRE, SPIRE, 'A gorge too wide to jump', 'glider', 'bow', (44, 118)),
    (3, 'Drowned Mill', (886, 592), (862, 596), 'A gate switch far out over the water', 'bow', 'axe', (30, 104)),
    (4, 'Overgrown Crypt', (988, 246), (988, 262), 'A door bound shut with roots', 'axe', 'greatsword', (0, 104)),
    (5, 'Forge in the Snow', (536, 178), (536, 200), 'A walled-up tunnel', 'greatsword', 'spear', (0, 106)),
    (6, 'Beneath the Land', SINK, (572, 428), 'Five seals in a row, one throw', 'spear', None, (0, 0)),
]
ROUTE = [   # the story route, leg by leg
    ('Start', '1', [START, (492, 766), (430, 742), (372, 706), (358, 700), (344, 686), (326, 672), (300, 657), (281, 652), (262, 648), (249, 636)]),
    ('1', '2', [(226, 616), (214, 607), (209, 600), (203, 591), (210, 580), (215, 568), (209, 552), (204, 541), (193, 513), (180, 505), (130, 505), (90, 505)]),
    ('2', '3', [(90, 494), (136, 480), (184, 466), (226, 436), (290, 412), (366, 428), (440, 470), (486, 524), (560, 566), (640, 580), (712, 590), (752, 580)]),
    ('3', '4', [(842, 504), (822, 446), (846, 386), (900, 338), (950, 300), (988, 262)]),
    ('4', '5', [(950, 218), (880, 204), (800, 216), (720, 238), (640, 244), (612, 244), (580, 250), (556, 254), (546, 252), (556, 246), (568, 240), (574, 234), (568, 227), (563, 220), (559, 213), (555, 208), (549, 204), (542, 202), (536, 200)]),
    ('5', '6', [(530, 226), (516, 286), (540, 344), (564, 396), (572, 428)]),
]
# The first draft of the way to the forge, and of the gallery. tools/gen_world.py sows the plants of the whole island one after the
# other and leaves room along these, so they stay: with other numbers every tuft from here to the coast would stand elsewhere.
DRAFT_LEG = [(950, 218), (880, 204), (800, 216), (720, 238), (640, 244), (576, 226), (536, 200)]
DRAFT_GALLERY = (384, 168)
DRAFT_ROW = (252, 258)
DRAFT_WALL = (1060, 700)
PATHS = [[(540, 790), (584, 740), (600, 670), (586, 600), (560, 566)], [(600, 700), (700, 730), (780, 750), (852, 760)], [(852, 760), (930, 742), (990, 700), (1040, 640), (1060, 560), (1030, 470), (1000, 380), (988, 300)],
         [(226, 436), (238, 404), (247, 366), (256, 300), (300, 246), (372, 254), (446, 258), (515, 276)], [(752, 580), (760, 660), (800, 716), (852, 760)], [(372, 706), (400, 620), (440, 540), (450, 480)]]
RIVERS = [([(700, 190), (742, 240), (770, 300), (812, 350), (800, 420), (842, 480), (858, 530)], 3.2, 9), ([(882, 676), (868, 720), (884, 772), (862, 826), (838, 894), (826, 936)], 9, 13),
          ([(430, 206), (446, 262), (430, 320), (468, 366), (490, 412), (524, 446)], 2.6, 5.5)]
CAMPS = [('Home fire', (506, 820), (0, 34)), ("Pilgrims' rest", (344, 692), (6, 36)), ('Moor fire', (246, 392), (0, 36)), ('Edge camp', (478, 556), (-14, 38)), ('Ferry house', (738, 622), (-12, 38)),
         ("Woodcutters' camp", (880, 326), (-10, -24)), ("Miners' hut", (614, 262), (18, 36)), ('Salt huts', (984, 726), (0, 36))]
VIEWS = [(204, 598), (690, 132), (1096, 262), (742, 872), (1040, 846)]
FOES = [('G', (446, 660)), ('G', (690, 690)), ('G', (330, 330)), ('G', (930, 424)), ('G', (1054, 214)), ('C', (404, 500)), ('C', (640, 420)), ('C', (450, 150)), ('C', (1022, 556)), ('W', (292, 470)), ('W', (820, 140)),
        ('W', (690, 520)), ('W', (1056, 366))]
# Camps and lairs of the enemies (docs/enemies.md): name, place, radius, and a height if it must not be the mean one.
STRONGHOLDS = [
    ('Smoke Hollow', (380, 822), 12, None), ('Drum Meadow', (1001, 614), 12, None), ("Chief's Hall", (1060, 380), 14, None), ('Open Graves', (314, 272), 12, None),
    ('Black Pools', (285, 435), 12, None), ('Hanging Wood', (905, 243), 12, None), ('Stranded Boats', (1045, 711), 12, None), ('Slag Yard', (668, 228), 13, 26),
    ('Shrike Rock', (331, 601), 10, None), ('Empty Watch', (458, 466), 11, None),
]
LAIRS = [
    ('barrowback', (894, 487), 24, None), ('weft', (1012, 113), 20, None), ('harbour', (975, 843), 20, 2.1), ('ninth', (230, 239), 22, None),
    ('skarn', (480, 209), 20, 46), ('galewing', (172, 682), 17, None),
]
SECRETS = [('glider', (112, 706), 'Skerry below the high cliffs'), ('glider', (1180, 520), 'Sea stack in the east'), ('glider', (640, 116), 'The great chimney'),
           ('bow', (283, 572), 'Two lamps in the cliff wall'), ('bow', (704, 752), 'Chimes in the old oak'), ('bow', (770, 338), 'Bell across the river'),
           ('axe', (860, 806), 'Raised rope bridge'), ('axe', (296, 292), 'Root cellar on the moor'), ('axe', (208, 704), 'Hanging basket at the cliff'),
           ('greatsword', (506, 716), 'Barrow in the home meadow'), ('greatsword', (1086, 726), 'Cracked sea wall'), ('greatsword', (392, 206), 'Old gallery'),
           ('spear', (1062, 312), 'Three knots in the wood'), ('spear', (244, 272), 'Row of moor stones'), ('spear', (728, 112), 'Three icicles in a row')]
REGIONS = [('HOME MEADOWS', (372, 846), 34, 5, '#3d4a1c'), ('HIGH CLIFFS', (302, 752), 30, 4, '#4a4326'), ('GREY MOOR', (300, 348), 32, 5, '#4b4730'), ('FORGE PEAKS', (372, 122), 36, 7, '#35404a'),
           ('ROOTWOOD', (972, 158), 36, 7, '#1f3a1c'), ('MILL WATER', (968, 492), 32, 5, '#20424a'), ('SALT COAST', (1012, 776), 26, 4, '#5d4a24'), ('THE SINK', (712, 470), 30, 6, '#4a2f28')]
SEAS = [('Lantern Sound', (84, 366), -66), ('Southern Sea', (560, 972), 0), ('Eastern Sea', (1166, 730), 78), ('Quiet Bay', (626, 908), 0)]
# Things to steer by, between the dungeons.
LANDMARKS = [('stones', (330, 382), 'Moor circle'), ('oak', (668, 768), 'Old oak'), ('barrow', (474, 706), 'Barrow'), ('wreck', (608, 862), 'Wreck'), ('ruin', (420, 604), 'Toll house'), ('ruin', (936, 392), 'Watchtower'),
             ('arch', (1092, 446), 'Sea arch'), ('stones', (1070, 176), 'Hunting stones'), ('ruin', (722, 372), 'Old farm'), ('mast', (786, 194), 'Beacon'), ('ruin', (926, 802), 'Salt works')]
CHANGES = ['The wind is back: updrafts rise along the cliffs.', 'The light turns again and shows ways over the sea.', 'The river runs: the mill and its bridges work.', 'The wood draws back and opens its old roads.', 'The forge burns: ice melts, the high pass is free.']


# ---- the Grey Moor, tools/world_moor.py -------------------------------------------------------------------
BOG = 11.2                       # surface of the bog; the Moor fire is a little higher
BOG_SHORE = [(257, 374), (254, 362), (255.5, 350), (258, 338), (262, 326), (268, 317), (277, 311.5), (286, 313), (293, 319), (298, 329), (300, 341), (299, 354), (294, 366), (285, 374), (275, 379), (265, 379)]
# Dry places in it: x, y, radius, height above the surface. The second one is the island with the hut.
BOG_ISLES = [(266, 361.4, 2.7, .55), (280, 345, 6.6, .95), (285, 326.6, 2.7, .55)]
# Where white cotton grass grows the moss holds: x, y, radius. The ones after them only hold for a moment.
BOG_TUFTS = [(268.6, 374.2, 1.5), (261.8, 369.6, 1.35), (259.4, 354.8, 1.35), (266.4, 349.2, 1.35), (291.6, 327.6, 1.3), (274.4, 317.4, 1.35)]
BOG_WEAK = [(279, 322.6, 1.35), (271.8, 324.6, 1.3)]
# Black water: x, y, radius.
BOG_POOLS = [(271, 354.6, 3.9), (274.6, 369.4, 3.4), (284.2, 363.4, 4.4), (289.6, 352.6, 3.2), (276.6, 331.2, 3.6), (281.4, 317.4, 2.5), (290.4, 335, 2.3), (264, 334, 4.4), (293.6, 343.8, 2.6)]
# The road of logs that somebody has sunk: from bank to isle, to isle, to isle, to bank.
BOG_ROAD = [(262.6, 379.4), (266, 361.4), (280, 345), (285, 326.6), (283, 312)]
BOG_WAYS = [[(249, 390, 11.8), (256, 385, 11.8), (262.6, 380.2, 11.5)], [(283, 311, 11.6), (285.6, 304, 14.8), (289, 297.4, 18), (291.4, 292.4, 19.6)]]
CELLAR = (293, 292, 19.6)        # its threshold; the door looks west
# Up the step of rock, and the place at its end from where three holes stand in one line towards the evening.
MOOR_STAIR = [(268, 246.6, 17.6), (264.6, 252, 19.8), (262.6, 258.6, 22.2), (260.8, 264.6, 24.4), (257.4, 270.4, 26.2)]
MOOR_ROW = (252.4, 272.4, 26.3)  # where to stand
MOOR_HOUR = 19.75                # when the sun looks through them
MOOR_PINE = (200, 352, 32.8)


# ---- the Salt Coast, tools/world_salt.py -------------------------------------------------------------------
# A long spit of sand has cut a lagoon off from the sea. As long as its gate is walled up it stands a little higher than the
# sea; afterwards both rise and fall together.
LAGOON = [(1002, 744), (1014, 728), (1038, 717), (1060, 707), (1074, 710), (1085, 722), (1091, 742), (1093, 760), (1090, 778), (1082, 795), (1070, 807), (1056, 813), (1034, 806), (1019, 792), (1007, 770)]
LAGOON_FULL, EBB = .35, -2.6
SPIT = [(1062, 703, 2.2), (1074, 711, 2.6), (1086, 726, 2.6), (1092.6, 742, 2.6), (1094.6, 760, 3.4), (1091.4, 778, 2.8), (1083, 795, 3.2), (1071, 808, 3), (1058, 817, 3.6)]
SEA_GATE = (1086, 726, 57)       # the middle of the wall, and which way it runs, in degrees from east towards south
BONES = (1046, 763, 14)          # the middle of the skeleton, and which way it lies
# Five furrows in the bottom of the lagoon, from their tips to the bones. In them water stays behind.
FURROWS = [[(1021, 757), (1030, 757), (1038, 761)], [(1027, 739), (1035, 745), (1040.6, 755)], [(1046, 733), (1047.4, 743), (1047, 754)], [(1066, 740), (1060, 748), (1053.6, 757)], [(1052, 791), (1053.6, 780), (1050, 771.6)]]
TIDE_POST = (1003.6, 748.6)
BOW = (1094.6, 760.4, 3.4)       # what is left of a ship, on the spit
SALT_ROAD = [(962, 736), (951, 752), (942, 769), (933, 785), (929, 793)]
BEACH_WAY = [(987, 735), (996, 740), (1004, 744.6)]
LEAP = (1120.6, 524.6)           # from here the wind carries as far as the stack
LEAP_WAY = [(1058, 545), (1076, 541), (1098, 533), (1119, 525)]
EAST_STACK, PILOTS_ROCK = (1180, 520), (1160, 598)


# ---- terrain -----------------------------------------------------------------------------------
rng = np.random.default_rng(11)
Y, X = np.mgrid[0:H, 0:W].astype(float)


NOISE = Path(tempfile.gettempdir()) / 'heroquest-noise'          # safe to delete, it only saves time


def fbm(scale, octaves=4, seed=0):
    """Smooth noise, about -1..1. scale: metres of the largest lumps. Always the same for the same numbers, so it is kept."""
    file = NOISE / f'1-{W}x{H}-{scale}-{octaves}-{seed}.npy'
    if file.exists(): return np.load(file)
    noise = _fbm(scale, octaves, seed)
    NOISE.mkdir(exist_ok=True)
    np.save(file, noise)
    return noise


def _fbm(scale, octaves, seed):
    r, out, total = np.random.default_rng(seed), np.zeros((H, W), np.float32), 0.
    for k in range(octaves):
        cell = scale / 2 ** k
        grid = r.uniform(-1, 1, (int(H / cell) + 4, int(W / cell) + 4))
        step = 4 if cell > 24 else 2 if cell > 10 else 1      # large lumps need few samples
        part = map_coordinates(grid, [Y[::step, ::step] / cell + 1, X[::step, ::step] / cell + 1], order=3, mode='nearest', output=np.float32)
        out += (zoom(part, step, order=1, mode='nearest', grid_mode=True) if step > 1 else part) * .5 ** k
        total += .5 ** k
    return out / total * 1.5


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def near(p, r):
    return np.exp(-((X - p[0]) ** 2 + (Y - p[1]) ** 2) / (2 * r * r))


WX, WY = fbm(120, 3, 5) * 26, fbm(120, 3, 6) * 26


def blob(cx, cy, rx, ry, soft=.4, warp=1.):
    d = np.hypot((X + WX * warp - cx) / rx, (Y + WY * warp - cy) / ry)
    return 1 - smooth(1 - soft, 1 + soft * .4, d)


def curve(points, closed=False, step=4):
    """Catmull-Rom spline through points."""
    p = np.array(points, float)
    p = np.vstack([p[-1], p, p[:2]]) if closed else np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for t in np.linspace(0, 1, max(2, int(np.hypot(*(c - b)) / step)), endpoint=False):
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out if closed else out + [p[-2]])


def path_of(points, closed=False, k=1., off=(0, 0)):
    path = skia.Path()
    path.moveTo(points[0][0] * k + off[0], points[0][1] * k + off[1])
    for x, y in points[1:]: path.lineTo(x * k + off[0], y * k + off[1])
    if closed: path.close()
    return path


def raster(points):
    surface = skia.Surface(W, H)
    surface.getCanvas().clear(skia.ColorBLACK)
    surface.getCanvas().drawPath(path_of(points, True), skia.Paint(Color=skia.ColorWHITE, AntiAlias=False))
    return surface.toarray()[..., 0] > 128


def sdf(mask):
    return distance_transform_edt(mask) - distance_transform_edt(~mask)


calm = 1 - near((130, 505), 46) - .7 * near((112, 706), 40)          # the gorge keeps the width it was planned with
coast = sdf(raster(curve(COAST, True))) + (9 * fbm(70, 4, 1) + 3 * fbm(18, 2, 2)) * calm
isles = [(SPIRE, SPIRE_R, SPIRE_TOP), ((330, 942), 13, 9), ((1180, 520), 11, 9), ((352, 956), 6, 5), ((112, 706), 9, 14), ((128, 736), 5, 8), ((1160, 598), 7, 9), ((224, 76), 8, 12), ((706, 958), 6, 4)]
for (x, y), r, _ in isles:
    coast = np.maximum(coast, r - np.hypot(X - x, Y - y) + (1.6 * fbm(16, 2, 3) if r != SPIRE_R else 0))
land = coast > 0

plateau = blob(232, 634, 104, 128, .22) * (1 - .8 * blob(395, 640, 60, 120, .5))
peaks = blob(520, 128, 330, 92, .6)
wood = blob(972, 262, 178, 168, .45)
moor = blob(270, 330, 130, 130, .5)
ridge = 1 - np.abs(fbm(150, 5, 8)) * 1.5
high = 9 + 7 * fbm(170, 4, 4) + 7 * smooth(0, 160, coast)
high += 60 * plateau + 42 * np.exp(-(np.hypot(X - 226, Y - 622) / 46) ** 4) + 5 * plateau * fbm(40, 3, 9)
high += peaks * (46 + 118 * np.clip(ridge, 0, 1) ** 1.4 + 22 * fbm(50, 3, 10)) + 90 * near((470, 116), 60) * peaks + 74 * near((690, 128), 46) * peaks
high += 20 * wood + 9 * wood * fbm(60, 3, 12) + 17 * moor + 5 * moor * fbm(45, 3, 13) + 22 * blob(1090, 330, 60, 220, .5)
high += 14 * near((560, 478), 120) + 27 * near((1110, 538), 36)
# The way up to the forge, and gentler ground where people live.
for spot, r, level in ((START, 60, 12), ((536, 214), 26, 74), ((742, 610), 26, 13), (TERRACE, 18, 66), ((988, 262), 22, 34)):
    k = near(spot, r)
    high = high * (1 - k) + level * k
steep = np.clip(blob(160, 560, 90, 190, .5) + blob(1130, 420, 90, 260, .5) + .6 * blob(190, 300, 60, 160, .5) + .7 * peaks, 0, 1)
high = np.minimum(high, np.where(coast > 0, coast * (.28 + 7 * steep), 0))
for (x, y), r, top in isles:
    d = r - np.hypot(X - x, Y - y)
    high = np.where(d > 0, np.minimum(top + 2 * fbm(12, 2, 14), d * 9), high)
water = np.hypot((X + .8 * WX - LAKE[0]) / LAKE_R[0], (Y + .8 * WY - LAKE[1]) / LAKE_R[1])
lake = (1 - water) * 95
lake = np.minimum(lake, np.hypot(X - 890, Y - 594) - 21)       # the mill stands on its own rock
high = np.where(lake > -26, 12 + np.clip(-lake, 0, 26) / 26 * (high - 12), high)
pit = np.hypot(X - SINK[0], (Y - SINK[1]) * 1.06) + 5 * fbm(40, 3, 15)
high += 5 * np.exp(-((pit - SINK_R - 12) / 14) ** 2)
high = np.where(pit < SINK_R, high - 78 * smooth(0, SINK_R * .62, SINK_R - pit), high)

# ---- the small puzzles of the trails (docs/overworld) ----------------------------------------------------------------
# Where they stand no tree, bush or rock may stand, and in a smaller circle no grass: middle, trees and rocks, grass.
TRAIL_ROOM = [
    ((849.6, 332.4), 1.5, 0),                                                     # no puzzle, but the lower end of the log slide
    ((500.6, 820.6), 4.5, 2.2), ((547, 775), 6, 1.6), ((544, 775.4), 3, 2), ((549.4, 776.6), 2.6, 1.8), ((661.2, 771.6), 4.5, 1.6), ((464.6, 722.8), 5, 2.2), ((467.6, 722.8), 2, 1.4),
    ((340.6, 701), 6.5, 2), ((335, 701), 5, 2), ((332.6, 702), 4.5, 2.8), ((332.4, 697.6), 2.6, 1.2), ((346.4, 701), 2.6, 1.4),
    ((428.4, 602), 5, 2.4), ((426.3, 605.4), 4.5, 2.4), ((424, 609), 4.5, 2.4), ((422, 612.6), 4.5, 2.4), ((420.6, 615), 3, 1.6),
    ((201.6, 599.3), 3.5, 2), ((112, 706), 0, 1.4), ((286.4, 565.6), 5.5, 2.6), ((286.4, 562.8), 2, 1.4), ((286.4, 568.4), 2, 1.4), ((282, 566.6), 3, 0),
    ((208.4, 690.4), 3, 1.4), ((212.4, 690.8), 3.6, 1.4), ((215.7, 691.2), 3.6, 1.8), ((220.2, 691.6), 2.6, 1.2), ((214.2, 684.6), 2.6, 1.1), ((217.4, 697), 4, 2.4), ((217.4, 716), 4.4, 2.6), ((269.4, 657.4), 2.6, 0),
    ((247, 400.6), 3.4, 2), ((366, 409.6), 4.2, 2.2), ((300, 300.5), 4.2, 2.2), ((280, 260), 3, 1.6), ((280, 251), 3, 1.5), ((280, 246), 4, 1.6), ((280, 241), 3, 1.5), ((283.4, 253), 2, 1.2), ((284.6, 246.6), 3, 1.8), ((275, 243), 2.5, 0), ((282.3, 248.6), 2, 1.5),
    ((353.4, 338.6), 6, 3.6), ((356, 342.4), 2.6, 1.6), ((895.4, 323.4), 4.6, 2), ((892, 323), 4.4, 3), ((896.4, 327), 3, 1.4),
    ((924, 392), 5, 0), ((917, 392), 6, 0), ((911, 399.5), 5.5, 0), ((911, 385), 5.5, 0), ((918, 385), 5, 0), ((918, 399.5), 5, 1.2),
    ((768.5, 328.6), 3.6, 1.8), ((1064, 180.7), 3, 1.4), ((1070, 180.7), 3, 1.6), ((1076, 180.7), 3, 1.4), ((1070, 184.6), 3.2, 1.6),
    ((1037, 319), 3.4, 1.4), ((1041, 319), 3.4, 1.2), ((1045, 319), 3.6, 1.3), ((1049, 319), 3.6, 1.3), ((1053, 319), 3.6, 1.3), ((1057, 319), 3.4, 1), ((1046.8, 324.6), 3.6, 1.8),
    ((833, 352.6), 4, 1.6), ((836.4, 352.6), 4, 1.6), ((839.6, 352.6), 4, 1.6), ((842.6, 352.6), 4, 1.6), ((845.4, 352.6), 3.4, 1.4), ((838.6, 356), 3.4, 1.8), ((725.5, 382.8), 8, 5.6), ((725, 390), 4, 1.8),
    ((740.6, 630.2), 4.4, 2.4), ((737.4, 630.2), 2.4, 1.4), ((853.6, 798.6), 3, 1.4), ((857.6, 798.6), 3.4, 1.4), ((861, 798.6), 3, 0),
    ((906.6, 788), 4, 2), ((906.6, 784), 4, 1.8), ((906.8, 780), 4.4, 1.6), ((907.4, 776), 5, 2), ((906.8, 772), 4.4, 1.4), ((907.4, 767), 5, 2.4), ((903.6, 765), 3, 1), ((912, 788), 2.6, 1.6),
    ((594.6, 841.8), 4, 2.2), ((738.6, 876.2), 4, 2), ((1070.6, 689), 5, 3), ((1070.6, 692.6), 2.6, 1.6), ((1054.4, 450.4), 4.4, 1.2), ((1054.4, 447), 4, 1), ((1058, 450), 4.5, 0), ((1061, 448), 3, 0), ((1052, 450), 2.6, 1.4), ((1034.2, 844.4), 4, 2.2),
    ((607.4, 254.6), 5, 2.6), ((603.4, 256), 1.6, 1), ((401.2, 229.3), 5, 3.6), ((397.4, 228.8), 3, 1.6), ((684, 132), 4, 2.4), ((633.4, 112.4), 4, 2.4),
    ((716.8, 126.4), 5, 2.8), ((716.8, 119), 3.5, 1.2), ((716.8, 115), 3, 1), ((716.8, 111), 3, 1), ((550, 284.6), 5, 2.8), ((465.2, 551.8), 6.4, 4.6), ((469.6, 550.2), 1.6, 1),
    ((477, 425.4), 5.4, 3.8), ((456.6, 369.4), 6, 4), ((574.6, 815), 8, 5), ((570.6, 817.4), 1.6, 1),
    ((371, 661.6), 3.6, 1.6), ((371, 654), 4, 1.4), ((371, 646), 3.6, 1.6), ((367, 659), 4.4, 1.2), ((363.7, 662.6), 4.5, 2.2), ((363.6, 656), 4.6, 0), ((363.6, 649.4), 5.5, 1.8), ((363.6, 642), 4.6, 0), ((358.8, 651), 3.2, 2),
]
# The wire from the toll house to the foot of the cliffs: no crown may reach it.
TRAIL_WIRE = [(415.7, 611.2), (371, 661.6)]

