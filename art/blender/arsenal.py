"""
HeroQuest - the hero's weapons for Blender 5.2 (uses rigkit.py).

Imported by build_hero.py, which puts the weapons in the hero's hands for the contact sheets.
Run on its own it exports assets/props/weapons.glb, one mesh per part:

  blender --background --factory-startup --python art/blender/arsenal.py

Local frame (rest pose of the hand that holds the weapon): origin in the middle of the fist,
the weapon runs along -Y. The fingers of the fist point toward -X in the right hand, so blades
have their leading edge at -X. The bow is held in the left hand: upper limb along -Y, arrow
toward +X. scripts/Player/WeaponRig.cs mounts the parts by name.
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
import rigkit as rk  # noqa: E402
from rigkit import TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

# Same names and colours as the hero's palette, so ToonMaterials.ApplyHero paints them alike.
PALETTE = {
    'Skin': (1.0, .757, .555), 'Leather': (.554, .258, .135), 'Boots': (.285, .128, .119), 'Hide': (.748, .388, .18),
    'Scarf': (.94, .175, .143), 'Garnet': (.64, .05, .106), 'Linen': (1, .88, .65), 'Teal': (.049, .36, .453),
    'Tunic': (.057, .58, .592), 'Steel': (.563, .769, .873), 'Edge': (.929, 1, 1), 'Fuller': (.135, .385, .565),
    'Gold': (1, .695, .246), 'Brass': (.721, .357, .124), 'Enamel': (.071, .167, .262), 'Crystal': (.132, .978, .925)}
METAL = {'Steel': .52, 'Edge': .34, 'Fuller': .38, 'Gold': .52, 'Brass': .6}

# Metres from the fist. PlayerController's reach and the trail markers follow these.
GREAT_TIP, SPEAR_TIP, AXE_TIP = 1.36, 1.34, .66
GREAT_LEFT, SPEAR_LEFT = -.235, .4      # where the left fist closes on the haft


def at(x, d, z=0.0):
    """x across the blade, d along the weapon, z through the flat."""
    return Vector((x, -d, z))


def rod(m, rows, mat, segs=10, wide=1.0):
    """Lathe along the weapon: rows of (distance, radius)."""
    m.tube([(at(0, d), r * wide, r, None) for d, r in rows], mat, segs, ref=(1, 0, 0))


def blade(m, sections, mats):
    """Double-edged blade from (distance, half width, half thickness, centre offset). mats: edge, flat, fuller."""
    edge, flat, fuller = mats
    for sz in (1, -1):
        prev = None
        for d, w, t, *off in sections:
            o = off[0] if off else 0
            row = [m.vert(at(o + x * w, d, sz * z * t)) for x, z in ((-1, 0), (-.68, .8), (-.2, 1), (-.1, .55), (.1, .55), (.2, 1), (.68, .8), (1, 0))]
            if prev:
                for j, mat in enumerate((edge, flat, flat, fuller, flat, flat, edge)):
                    q = [prev[j], prev[j + 1], row[j + 1], row[j]]
                    m.face(q, mat, outward=at(o, d, -sz * 9))
            prev = row


def plate(m, outer, inner, t, face, bevel):
    """Forged plate: an outline at z = 0 bevelled up to a smaller face on both sides."""
    for sz in (1, -1):
        rim = [m.vert(at(x, d)) for x, d in outer]
        top = [m.vert(at(x, d, sz * t)) for x, d in inner]
        n = len(outer)
        for i in range(n):
            j = (i + 1) % n
            m.face([rim[i], rim[j], top[j], top[i]], bevel[i] if isinstance(bevel, (list, tuple)) else bevel,
                   outward=at(sum(p[0] for p in inner) / n, sum(p[1] for p in inner) / n, -sz * 9))
        m.face(top, face, outward=at(0, 0, -sz * 9))


def gem(m, x, d, z, r, mat='Crystal', long=1.0):
    m.ellipsoid(at(x, d, z), (r, r * long, r * .6), mat, None, 8, 6)


def wrap(m, d0, d1, r, n, mats=('Leather', 'Hide')):
    """Leather strap wound around a haft."""
    step = (d1 - d0) / n
    for i in range(n):
        d = d0 + i * step
        rod(m, [(d, r), (d + step * .35, r * 1.13), (d + step * .75, r * 1.08), (d + step, r)], list(mats), 8)


def greatsword(m):
    # Pommel, long grip, winged guard and a broad split blade with the wind running through it.
    rod(m, [(-.395, .012), (-.372, .04), (-.34, .046), (-.315, .03), (-.3, .02)], ['Gold', 'Brass', 'Gold', 'Enamel'], 8)
    gem(m, 0, -.355, .034, .017)
    gem(m, 0, -.355, -.034, .017)
    rod(m, [(-.31, .019), (.075, .021)], 'Boots', 8)
    wrap(m, -.295, -.03, .0205, 9)
    wrap(m, -.02, .065, .0215, 3, ('Scarf', 'Garnet'))
    rod(m, [(.06, .026), (.085, .042), (.125, .04), (.15, .024)], ['Gold', 'Enamel', 'Gold'], 8, 1.25)
    for sx in (1, -1):
        plate(m, [(.02 * sx, .06), (.11 * sx, .075), (.205 * sx, .04), (.29 * sx, .062), (.235 * sx, .105), (.12 * sx, .135), (.02 * sx, .15)],
              [(.03 * sx, .08), (.11 * sx, .09), (.19 * sx, .063), (.25 * sx, .069), (.21 * sx, .092), (.115 * sx, .118), (.03 * sx, .13)],
              .022, 'Gold', 'Brass')
        plate(m, [(.05 * sx, .12), (.1 * sx, .13), (.108 * sx, .26), (.075 * sx, .2)], [(.06 * sx, .135), (.09 * sx, .14), (.097 * sx, .225), (.078 * sx, .185)],
              .014, 'Enamel', 'Gold')
    for sz in (1, -1):
        gem(m, 0, .104, .032 * sz, .027)
    # Ricasso, then two prongs around an open slot that holds a line of crystal.
    blade(m, [(.13, .052, .016), (.22, .056, .017), (.3, .078, .017)], ('Steel', 'Steel', 'Enamel'))
    for sx in (1, -1):
        blade(m, [(.3, .031, .016, .047 * sx), (.42, .033, .015, .05 * sx), (.74, .03, .013, .047 * sx), (.86, .0385, .013, .0385 * sx)],
              ('Edge', 'Steel', 'Steel'))
    blade(m, [(.86, .077, .013), (1.1, .07, .012), (1.22, .05, .01), (GREAT_TIP, .001, .001)], ('Edge', 'Steel', 'Fuller'))
    for i in range(5):
        gem(m, 0, .36 + .11 * i, 0, .013, long=2.6)
    for sz in (1, -1):
        for d, s in ((.94, .02), (1.0, .014), (1.05, .009)):
            m.box(at(0, d, .012 * sz), (s * 1.3, s * 1.3, .006), 'Gold', None, Matrix.Rotation(math.pi / 4, 3, 'Z'))


def spear(m):
    # Lacquered haft, two leather grips, a red tassel and a leaf-shaped head.
    rod(m, [(-.88, .001), (-.8, .02), (-.77, .024), (-.74, .019)], ['Steel', 'Gold', 'Brass'], 8)
    rod(m, [(-.75, .0165), (.0, .0185), (1.0, .0165)], 'Garnet', 8)
    for d in (-.55, -.3, .2, .64):
        rod(m, [(d, .0175), (d + .008, .0225), (d + .03, .0225), (d + .038, .0175)], 'Gold', 8)
    wrap(m, -.1, .1, .0185, 6)
    wrap(m, .3, .5, .018, 6)
    rod(m, [(.93, .019), (.95, .03), (1.0, .032), (1.03, .02), (1.07, .017)], ['Gold', 'Enamel', 'Gold', 'Brass'], 8)
    for i in range(10):   # horsehair collar
        a = i * TAU / 10
        out = Vector((math.cos(a), 0, math.sin(a)))
        base = at(0, .955) + out * .024
        m.spike(base, out.cross(Vector((0, 1, 0))) * .012, out * .008, base + out * (.05 + .012 * (i % 3)) + Vector((0, .15 + .03 * (i % 2), 0)),
                'Scarf' if i % 2 else 'Garnet', None)
    blade(m, [(1.05, .014, .014), (1.1, .036, .015), (1.15, .046, .014), (1.24, .031, .011), (SPEAR_TIP, .001, .001)], ('Edge', 'Steel', 'Fuller'))
    for sx in (1, -1):
        plate(m, [(.012 * sx, 1.05), (.075 * sx, 1.085), (.058 * sx, 1.02)], [(.022 * sx, 1.05), (.055 * sx, 1.07), (.047 * sx, 1.035)], .007, 'Gold', 'Brass')
    for sz in (1, -1):
        gem(m, 0, 1.13, .013 * sz, .014, long=1.6)


def axe(m):
    # Bearded head with a crescent edge at -X, a hooked beak behind and a wind spiral on the cheek.
    rod(m, [(-.2, .012), (-.185, .03), (-.155, .032), (-.135, .02)], ['Gold', 'Brass', 'Gold'], 8)
    rod(m, [(-.15, .018), (.2, .0185), (.45, .021), (.64, .021)], 'Leather', 8, 1.2)
    wrap(m, -.11, .1, .0195, 7, ('Boots', 'Hide'))
    for d in (.16, .3):
        rod(m, [(d, .02), (d + .008, .0265), (d + .026, .0265), (d + .034, .02)], 'Gold', 8, 1.15)
    outer = [(-.02, .41), (-.09, .37), (-.17, .25), (-.235, .31), (-.27, .44), (-.262, .57), (-.215, .69), (-.12, .6), (-.02, .6)]
    inner = [(-.02, .435), (-.095, .405), (-.165, .325), (-.2, .36), (-.222, .445), (-.216, .54), (-.186, .61), (-.11, .57), (-.02, .575)]
    plate(m, outer, inner, .024, 'Steel', ['Steel', 'Steel', 'Edge', 'Edge', 'Edge', 'Edge', 'Steel', 'Steel', 'Steel'])
    plate(m, [(.02, .44), (.1, .47), (.185, .41), (.13, .55), (.02, .585)], [(.025, .465), (.095, .492), (.14, .462), (.11, .53), (.025, .56)], .021, 'Steel', 'Fuller')
    m.box(at(0, .51), (.062, .22, .066), 'Enamel', None)
    for d in (.405, .615):
        m.box(at(0, d), (.074, .026, .076), 'Gold', None)
    rod(m, [(.625, .026), (.645, .03), (AXE_TIP, .008)], 'Gold', 8)
    for sz in (1, -1):
        gem(m, 0, .51, .034 * sz, .023)
        for i in range(12):
            a, r = i * .62, .042 - .0028 * i
            m.box(at(-.135 + r * math.cos(a), .47 + r * math.sin(a), .0245 * sz), (.013, .013, .006), 'Gold', None, Matrix.Rotation(-a, 3, 'Z'))


# The bow comes in three parts: the limbs bend by turning about their roots.
LIMB_ROOT = .115


def bow_riser(m):
    rows = [(-.15, -.012, .017, .02), (-.1, .008, .019, .023), (-.05, .0, .018, .021), (.05, .0, .018, .021), (.1, .008, .019, .023), (.15, -.012, .017, .02)]
    m.tube([(at(x, d), rx, rz, None) for d, x, rx, rz in rows], ['Leather', 'Hide', 'Boots', 'Hide', 'Leather'], 10, ref=(1, 0, 0))
    wrap(m, -.045, .045, .0195, 4)
    for s in (1, -1):
        rod(m, [(.105 * s, .024), (.13 * s, .03), (.15 * s, .022)], 'Gold', 8)
        gem(m, .02, .13 * s, .0, .014)
    m.box(at(.021, .058, .017), (.012, .012, .03), 'Gold', None)   # arrow rest


def bow_limb(m, s):
    """Recurve limb, origin at the hinge. s = +1 upper, -1 lower."""
    path = [(0, -.012), (.09, .012), (.2, .02), (.31, -.004), (.41, -.055), (.475, -.082), (.525, -.07), (.555, -.035)]
    width = [.021, .024, .023, .021, .018, .015, .011, .005]
    m.tube([(at(x, s * d), .009, w, None) for (d, x), w in zip(path, width)],
           ['Teal', 'Tunic', 'Teal', 'Enamel', 'Enamel', 'Gold', 'Gold'], 8, ref=(1, 0, 0))
    for i, d in ((1, .1), (3, .3), (5, .47)):
        x = path[i][1]
        m.tube([(at(x, s * (d - .008)), .0125, width[i] + .004, None), (at(x - .001, s * (d + .008)), .0125, width[i] + .004, None)], 'Gold', 8, ref=(1, 0, 0))


STRING_AT = (.525 + LIMB_ROOT, -.078)   # nock of the string on the limb: distance, x


def arrow(m):
    """Origin at the nock, point along -Y, .76 m long."""
    m.tube([(at(0, 0), .0055, .0055, None), (at(0, .7), .0055, .0055, None)], 'Hide', 6, ref=(1, 0, 0))
    m.tube([(at(0, .67), .008, .008, None), (at(0, .7), .009, .009, None)], 'Gold', 6, ref=(1, 0, 0))
    blade(m, [(.69, .007, .005), (.705, .02, .006), (.76, .001, .001)], ('Edge', 'Steel', 'Steel'))
    for i in range(3):
        a = TAU * i / 3 + math.pi / 2
        u = Vector((math.cos(a), 0, math.sin(a)))
        pts = [at(0, .03) + u * .004, at(0, .012) + u * .027, at(0, .11) + u * .025, at(0, .16) + u * .005]
        for order in (pts, pts[::-1]):
            m.face([m.vert(p) for p in order], 'Scarf' if i else 'Linen')


def quiver(m):
    """Hangs along -Y with its mouth at the origin."""
    m.tube([(at(0, d), r, r * .8, None) for d, r in ((.5, .001), (.49, .04), (.44, .046), (.1, .058), (.03, .062), (0, .06))],
           ['Boots', 'Brass', 'Leather', 'Hide', 'Gold'], 12, ref=(1, 0, 0), cap1=False)
    m.tube([(at(0, .012), .054, .043, None), (at(0, .02), .05, .04, None)], 'Boots', 12, ref=(1, 0, 0))
    for d in (.16, .36):
        m.tube([(at(0, d), .06, .049, None), (at(0, d + .02), .06, .049, None)], 'Brass', 12, ref=(1, 0, 0))
    gem(m, 0, .27, .043, .02)
    for i, (x, z) in enumerate(((-.03, .012), (.0, -.018), (.028, .014), (.004, .018), (-.022, -.016), (.03, -.01))):
        top = -.12 - .018 * (i % 3)
        m.tube([(at(x, .05, z), .0055, .0055, None), (at(x, top, z), .0055, .0055, None)], 'Hide', 5, ref=(1, 0, 0))
        for k in range(3):
            a = TAU * k / 3 + i
            u = Vector((math.cos(a), 0, math.sin(a)))
            pts = [at(x, top + .1, z) + u * .003, at(x, top + .075, z) + u * .02, at(x, top + .015, z) + u * .022, at(x, top + .005, z) + u * .003]
            for order in (pts, pts[::-1]):
                m.face([m.vert(p) for p in order], ('Scarf', 'Linen', 'Teal')[i % 3])


# First-person arms: forearm along the local X axis, the wrist at x = -.05 s from the fist centre.
def view_arm(m, s):
    """Bracer, cuff and a closed hand around the origin. s = +1 left (fingers +X), -1 right (fingers -X)."""
    def p(x, y, z):
        return Vector((s * x, y, z))

    def sleeve(rows, mats, segs=14):
        m.tube([(p(x, 0, 0), r, r * .9, None) for x, r in rows], mats, segs, ref=(0, 1, 0))
    sleeve([(-.52, .062), (-.44, .06), (-.36, .055)], ['Tunic', 'Teal'])
    sleeve([(-.37, .061), (-.355, .063), (-.2, .053), (-.1, .044), (-.085, .046)], ['Gold', 'Leather', 'Leather', 'Brass'])
    for x in (-.29, -.2, -.13):
        r = .046 + (-.08 - x) * .07
        sleeve([(x - .008, r + .003), (x + .008, r + .003)], 'Hide')
    m.box(p(-.2, 0, .052), (.13, .05, .012), 'Enamel', None)
    m.ellipsoid(p(-.2, 0, .059), (.022, .018, .01), 'Crystal', None, 8, 5)
    # Palm, knuckles, fingers curling around the haft (which runs along Y) and the thumb over them.
    m.ellipsoid(p(-.043, 0, .012), (.05, .043, .03), 'Skin', None, 12, 8)
    for i in range(4):
        y = -.033 + .022 * i
        m.tube([(p(-.012, y, .036), .0125, .0125, None), (p(.022, y, .03), .013, .013, None), (p(.037, y, .004), .0125, .0125, None),
                (p(.024, y, -.022), .0115, .0115, None), (p(.0, y, -.028), .01, .01, None)], 'Skin', 7, ref=(0, 1, 0))
    m.tube([(p(-.055, -.03, -.004), .015, .015, None), (p(-.028, -.046, -.024), .0135, .0135, None), (p(.006, -.04, -.034), .0115, .0115, None)],
           'Skin', 7, ref=(0, 1, 0))


PARTS = {
    'Greatsword': greatsword, 'Spear': spear, 'Axe': axe, 'BowRiser': bow_riser, 'BowUpper': lambda m: bow_limb(m, 1),
    'BowLower': lambda m: bow_limb(m, -1), 'Arrow': arrow, 'Quiver': quiver, 'ViewArmL': lambda m: view_arm(m, 1), 'ViewArmR': lambda m: view_arm(m, -1)}


def build(part, name=None):
    m = rk.MeshBuilder(name or part)
    PARTS[part](m)
    return m


def hold(part, bone, grip, offset=(0, 0, 0)):
    """Build a part skinned rigidly to a bone of the hero, for previews."""
    m = build(part, 'Held' + part)
    m.v = [v + Vector(grip) + Vector(offset) for v in m.v]
    m.w = [{bone: 1.0} for _ in m.w]
    return m


if __name__ == '__main__':
    col = rk.reset_scene().collection
    mats = rk.make_materials(PALETTE, metal=METAL)
    bpy.ops.object.select_all(action='DESELECT')
    for part_name in PARTS:
        build(part_name).finalize(mats, None, col, sharp_angle=40).select_set(True)
    out = Path(__file__).resolve().parents[2] / 'assets' / 'props' / 'weapons.glb'
    valid = {p.identifier for p in bpy.ops.export_scene.gltf.get_rna_type().properties}
    opts = dict(filepath=str(out), export_format='GLB', export_yup=True, use_selection=True, export_materials='EXPORT',
                export_animations=False, export_cameras=False, export_lights=False)
    bpy.ops.export_scene.gltf(**{k: v for k, v in opts.items() if k in valid})
    print('Exported', out)
