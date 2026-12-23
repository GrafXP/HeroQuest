"""Paint the island animals at build time. Each skin exports as a single surface."""
import math

from mathutils import Vector
from mathutils.bvhtree import BVHTree

import rigkit as rk


def rgb(hexa):
    return tuple(int(hexa[i:i + 2], 16) / 255 for i in (0, 2, 4))


def palette(**colors):
    return {name: rgb(value) for name, value in colors.items()}


class Skin(rk.MeshBuilder):
    def banded(self, rings, segs, paint, **kwargs):
        """Run a colour boundary along the skin, sharing normals and weights across it."""
        first, start = len(self.v), len(self.f)
        self.tube(rings, 'Coat', segs, **kwargs)
        for i in range(len(rings) - 1):
            for j in range(segs):
                color = paint(i, rk.TAU * (j + .5) / segs)
                if color not in self.mats:
                    self.mats.append(color)
                self.fm[start + i * segs + j] = self.mats.index(color)

        def mark(t, angle, length, width, mat):
            # Interpolate along and around the tube, including the same skin weights.
            i = int(t)
            j, v = divmod(angle * segs / rk.TAU, 1.)
            a, b = int(j) % segs, (int(j) + 1) % segs
            ids = [first + row * segs + col for row in (i, i + 1) for col in (a, b)]
            p, q, r, s = (self.v[id_] for id_ in ids)
            u = t - i
            center = p.lerp(q, v).lerp(r.lerp(s, v), u)
            along = (r.lerp(s, v) - p.lerp(q, v)).normalized()
            across = (q.lerp(s, u) - p.lerp(r, u)).normalized()
            weights = {}
            for id_, share in zip(ids, ((1 - u) * (1 - v), (1 - u) * v, u * (1 - v), u * v)):
                for bone, amount in self.w[id_].items():
                    weights[bone] = weights.get(bone, 0) + amount * share
            self.spot(center + across.cross(along) * width * .18, across * width, along * length, mat, weights)
        return mark

    def spot(self, center, across, up, mat, weight, count=7):
        """A thin, gently crowned disc. The cross product of its axes points out."""
        c, u, v = map(Vector, (center, across, up))
        n = u.cross(v).normalized()
        rim = []
        for j in range(count):
            a = rk.TAU * j / count
            p = c + math.cos(a) * u + math.sin(a) * v
            rim.append(self.vert(p, weight(p) if callable(weight) else weight))
        p = c + n * min(u.length, v.length) * .16
        mid = self.vert(p, weight(p) if callable(weight) else weight)
        for j in range(count):
            self.face([rim[j - 1], rim[j], mid], mat)

    def eye(self, center, normal, radius, weight, iris='99502b', pupil=.68, aspect=1.):
        """Dark lid, iris, pupil and a pin of sky. Also works on stalks and forward-facing eyes."""
        c, n = Vector(center), Vector(normal).normalized()
        u = Vector((0, 0, 1)).cross(n).normalized() * radius
        v = n.cross(u) * aspect
        d = n * radius
        self.tube([(c - d * .45, radius * .88, radius * aspect * .86, weight),
                   (c + d * .08, radius, radius * aspect, weight),
                   (c + d * .28, radius * .79, radius * aspect * .8, weight),
                   (c + d * .41, radius * pupil, radius * aspect * pupil, weight)],
                  ['#211825', '#211825', 'Ember' if iris == 'Ember' else '#' + iris], 10, ref=u.normalized(), cap1=False, cap0=False)
        self.spot(c + d * .41, u * pupil, v * pupil, 'Pupil', weight, 10)
        self.spot(c + d * .53 - u * .23 + v * .32, u * .19, v * .19, 'Gleam', weight)

    def finalize(self, colors, armature, collection, sharp_angle=50, finishes=None, grain=None):
        colors = colors | palette(Pupil='141226', Gleam='fff8db', Nose='2a1c22', Ember='ffb535')
        # Give rigkit just one slot. Keep the face colours for the corner attributes below.
        paints = [self.mats[i] for i in self.fm]
        self.mats, self.fm = ['Wildlife'], [0] * len(paints)
        material = rk.make_materials({'Wildlife': (1, 1, 1)})['Wildlife']
        tree = material.node_tree
        node = tree.nodes.new('ShaderNodeVertexColor')
        node.layer_name = 'Pigment'
        tree.links.new(node.outputs['Color'], tree.nodes.get('Principled BSDF').inputs['Base Color'])
        obj = super().finalize({'Wildlife': material}, armature, collection, sharp_angle)
        mesh = obj.data
        pigment = mesh.color_attributes.new(name='Pigment', type='FLOAT_COLOR', domain='CORNER')
        mesh.color_attributes.active_color = pigment
        finish = mesh.uv_layers.new(name='Finish')
        # Bake short-range contact shadows into the rest pose, particularly under the chin,
        # behind the ears and where the legs meet the body. No runtime AO or extra textures.
        coords = [v.co.copy() for v in mesh.vertices]
        tree = BVHTree.FromPolygons(coords, [f.vertices[:] for f in mesh.polygons])
        span = max(max(p[i] for p in coords) - min(p[i] for p in coords) for i in range(3))
        reach = span * .065
        samples = []
        for j in range(16):
            z = math.sqrt((j + .5) / 16)
            r = math.sqrt(1 - z * z)
            samples.append(Vector((r * math.cos(j * 2.39996), r * math.sin(j * 2.39996), z)))
        shadows = []
        for v in mesh.vertices:
            n = v.normal
            origin = v.co + n * reach * .02
            rot = n.to_track_quat('Z', 'Y')
            cover = 0.
            for ray in samples:
                hit = tree.ray_cast(origin, rot @ ray, reach)[3]
                if hit is not None:
                    cover += 1. - hit / reach
            shadows.append(1. - min(.48, .78 * cover / len(samples)))

        # UV.x carries gloss (0..1) or the intensity of a luminous inlay (above 1).
        wet = self.name in ('PikeBody', 'BreamBody', 'TroutBody', 'DolphinBody', 'SealBody', 'OtterBody', 'FrogBody')
        sheen = {'Pupil': .65, 'Nose': .35, 'Horn': .08, 'Hoof': .12, 'Bill': .14,
                 'Tooth': .15, 'Ember': 2.4, 'Gleam': 1.7}
        if finishes:
            sheen.update(finishes)
        tones = [grain(p / span) for p in coords] if grain else None
        # UV.y masks the coat tint. The duck also needs cheek and cap masks so a
        # family can share a mesh and paint while wearing different plumage.
        masks = {'Coat': 1., 'Wing': 1., 'Cap': 1., 'Dark': .55, 'Pale': .32}
        if self.name == 'DuckBody':
            masks.update({'Cap': 2., 'Crown': 3., 'Speculum': 3.})
        for poly, paint in zip(mesh.polygons, paints):
            base = rk.srgb_to_lin(rgb(paint[1:]) if paint.startswith('#') else colors[paint])
            gloss = 2.4 if paint.startswith('Glow') else sheen.get(paint, .16 if wet else .03)
            for k in poly.loop_indices:
                vi = mesh.loops[k].vertex_index
                up = mesh.vertices[vi].normal.z
                # Warm tips and cool roots. Keep glints bright even in a deep eye socket.
                shade = shadows[vi] if gloss < .5 else 1.
                if tones and gloss < .5:
                    shade *= tones[vi]
                tint = (1. + .22 * up, 1. + .12 * up, 1. - .08 * up)
                pigment.data[k].color = (*[min(1., c * t * shade) for c, t in zip(base, tint)], 1.)
                # Blender's glTF exporter flips V.
                finish.data[k].uv = (gloss, 1. - masks.get(paint, 0.))
        return obj
