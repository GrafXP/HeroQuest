"""Sculpted details shared by the island enemies. Dimensions are in the rest pose."""
from math import sin

from mathutils import Vector

import rigkit as rk
from wildpaint import Skin as PaintedSkin


def V(*a):
    return Vector(a)


UP = V(0, 0, 1)
FRONT = V(0, -1, 0)


class Skin(PaintedSkin):
    """Spend triangles on silhouettes and keep the small rivets and chips cheap."""

    def ellipsoid(self, c, r, mat, w, segs=12, rings=8, **kwargs):
        if segs >= 10:
            segs, rings = round(segs * 1.65), round(rings * 1.5)
        elif segs >= 8:
            segs, rings = segs + 3, rings + 2
        super().ellipsoid(c, r, mat, w, segs, rings, **kwargs)

    def finalize(self, colors, armature, collection, sharp_angle=40):
        # The markings are baked in rest space so they move with the skin.
        def grain(p):
            return 1 + .09 * sin(38*p.x + 19*p.z) * sin(42*p.y - 35*p.z) + .045 * sin(108*p.z + 9*sin(41*p.x))
        finishes = dict(Iron=.16, Steel=.16, Gold=.16, Ice=.16, IceD=.13, Shell=.13,
                        Bone=.07, Rust=.07, Horn=.10, Crack=1.34, Flame=1.6)
        if self.name in ('JellyBody', 'BoglingBody', 'SpouterBody', 'MosshornBody'):
            finishes.update(Coat=.15, Pale=.13, Flesh=.13, Rim=.14)
        return super().finalize(colors, armature, collection, sharp_angle, finishes, grain)


def band(m, center, axis, r, width, mat, w, edge=None, segs=12, aspect=1.):
    """An open cuff with a turned lip at each edge."""
    axis = axis.normalized()
    m.tube([(center + axis * (t * width), k * r, k * r * aspect, w)
            for t, k in ((-.5, .89), (-.32, 1.), (.32, 1.), (.5, .89))],
           [edge or mat, mat, edge or mat], segs, ref=UP if abs(axis.x) > .9 else (1, 0, 0), cap0=False, cap1=False)


def cord(m, pts, r, mat, w, segs=6, ref=(0, 0, 1)):
    m.tube([(p, r, r, w) for p in pts], mat, segs, ref=ref)


def fang(m, a, b, tip, r, mat, w, point=None):
    """Curved taper with a narrow, contrasting tip."""
    m.tube([(a, r, r, w), (b, r * .74, r * .74, w),
            (b.lerp(tip, .56), r * .34, r * .34, w)], [mat, point or mat], 9,
           ref=(1, 0, 0), cap0=False, tip=(tip, rk._w(w, tip)))


def frond(m, start, end, across, width, bow, mat, w, tip=None, vein=None):
    """A bent, folded leaf, vane or rag. The two faces share a raised central rib."""
    d = end - start
    axis = d.normalized()
    side = (across - axis * axis.dot(across)).normalized()
    normal = axis.cross(side)
    rows = []
    for t, breadth in ((0, .36), (.29, .94), (.6, .98), (.85, .56)):
        c = start + d * t + bow * (4 * t * (1 - t))
        u, v = side * width * breadth, normal * width * breadth
        pts = (c - u, c + v * .28, c + u, c - v * .12)
        rows.append([m.vert(p, rk._w(w, p)) for p in pts])
    point = m.vert(end, rk._w(w, end))
    m.face(rows[0], mat, outward=start + d * .3)
    for j in range(4):
        k = (j + 1) % 4
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            m.face([a[j], b[j], b[k], a[k]], tip if tip and i == 2 else mat)
        m.face([rows[-1][j], point, rows[-1][k]], tip or mat)
    if vein:
        for i in range(3):
            a, b = rows[i], rows[i + 1]
            for j in (0, 2):
                line = []
                for row in (a, b):
                    p = m.v[row[1]].lerp(m.v[row[j]], .09) + normal * (.024 * width)
                    line.append(m.vert(p, rk._w(w, p)))
                face = [a[1], b[1], line[1], line[0]]
                m.face(face if j == 2 else face[::-1], vein)


def jewel(m, c, r, setting, stone, w, aspect=1., segs=12):
    """An inset facing the front, with a raised bezel."""
    m.tube([(c + FRONT * r * t, k * r, k * r * aspect, w)
            for t, k in ((-.25, .87), (0, 1), (.17, .93), (.17, .78), (.25, .68), (.38, .38))],
           [setting, setting, setting, stone, stone], segs, ref=(1, 0, 0))


def pupil(m, pos, r, w, mat='Pupil', aspect=1.):
    m.ellipsoid(pos, (r, .34*r, r*aspect), mat, w, 10, 6)
    m.spot(pos + V(-.28, -.35, .39) * r, V(.26*r, 0, 0), V(0, 0, .26*r), 'Gleam', w)


def diamond(m, c, width, height, mat, w, depth=.004):
    """Raised lozenge on a visor, strap or shield."""
    m.spike(c, (width * .5, 0, height * .5), (-width * .5, 0, height * .5), c + FRONT * depth, mat, w)
