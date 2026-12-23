"""
HeroQuest - the enemies of the open land for Blender 5.2 (uses rigkit.py, beastkit.py and wildpaint.py).

  Folk       gnarling, slinger, drummer, bulwark, chief, knight, deckhand, sentinel, golem, cinderling, ninth
  Crawlers   spiderling, weaver, weft, rimeback, mosshorn, spouter, harbour, barrowback
  Wings      shrike, galewing
  Others     bogling, jelly, thornling, gulper, lantern, gloomhound, skarn

docs/enemies.md tells what each of them does. The frames of the blows named here are the numbers in scripts/Foes/Horde.cs.

Outputs
  assets/characters/foes/<name>.glb     mesh + skin + clips (Y-up, faces +Z in Godot)
  art/previews/foes/<name>.png          five frames of every clip (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_foes.py -- --previews --only gnarling,knight
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
import build_wildlife as bw  # noqa: E402
from beastkit import ARGS, ROOT, SIDES, BeastRig, stride  # noqa: E402
from rigkit import P, add, g, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Quaternion, Vector  # noqa: E402
from wildpaint import Skin, palette  # noqa: E402

bw.OUT = ROOT / 'assets' / 'characters' / 'foes'
bw.SHEETS = ROOT / 'art' / 'previews' / 'foes'
sin, cos, pi, rad = math.sin, math.cos, math.pi, math.radians
ROSTER = {}


def V(*a):
    return Vector(a)


def foe(size, middle, scaled=()):
    def deco(fn):
        ROSTER[fn.__name__] = (fn, size, middle, scaled)
        return fn
    return deco


class FoeRig(BeastRig):
    """Adds '<Bone>.sweep': a turn around the upright axis that comes last, so a raised arm can cut sideways."""

    def to_bones(self, p):
        q, loc = super().to_bones(p)
        for key, deg in p.items():
            if key.endswith('.sweep') and abs(deg) > 1e-9:
                bone = key[:-6]
                q[bone] = Quaternion((0, 0, 1), rad(deg)) @ q[bone]
        return q, loc


def lump(amount, seed=0., rate=1.):
    """Uneven stone, earth or bark."""
    return lambda p, d: p + d * (rk.bumps(p * 2.1 * rate + V(seed, 0, 0), amount) + amount * .5 * sin(7 * d.x + seed) * sin(6 * d.z + 1))


def rot(x=0., y=0., z=0.):
    return Matrix.Rotation(rad(z), 3, 'Z') @ Matrix.Rotation(rad(y), 3, 'Y') @ Matrix.Rotation(rad(x), 3, 'X')


def limb(m, a, b, ra, rb, mat, ba, bb=None, segs=9, swell=1.12, blend=.5):
    """A tapering piece from a to b on bone ba; its end shares its skin with bb."""
    end = {ba: 1} if bb is None else {ba: 1 - blend, bb: blend}
    m.tube([(a, ra, ra, {ba: 1}), (a.lerp(b, .4), (ra * .55 + rb * .45) * swell, (ra * .55 + rb * .45) * swell, {ba: 1}), (b, rb, rb, end)], mat, segs)


def blade(m, root, tip, width, thick, mat, w, edge=None, across=None):
    """A flat, pointed piece: a sword, a claw, a leaf, a splinter."""
    d = (tip - root)
    side = (across or V(1, 0, 0) if abs(d.normalized().x) < .9 else V(0, 1, 0))
    side = (side - d.normalized() * side.dot(d.normalized())).normalized()
    flat = d.normalized().cross(side)
    mid = root + d * .62
    ids = [m.vert(q, rk._w(w, q)) for q in (root - side * width, root + flat * thick, root + side * width, root - flat * thick,
                                  mid - side * width * .82, mid + flat * thick * .8, mid + side * width * .82, mid - flat * thick * .8, tip)]
    c = root + d * .45
    for i in range(4):
        k = (i + 1) % 4
        face = edge if edge and i % 2 else mat
        m.face([ids[i], ids[k], ids[k + 4], ids[i + 4]], face, outward=c)
        m.face([ids[i + 4], ids[k + 4], ids[8]], face, outward=c)
    m.face(ids[:4], mat, outward=c)


# ----------------------------------------------------------------------------
# Folk: everything on two legs
# ----------------------------------------------------------------------------
class Folk:
    """Bones and measures of an upright body. T is its height; all other numbers are shares of it."""

    def __init__(self, name, T, hunch=.5, bulk=1., arm=1., leg=1., legs=True, neck=.05, feet=1., extra=None):
        # extra: gives more bones, once the places of the others are known.
        self.name, self.T, self.hunch, self.bulk, self.legged = name, T, hunch, bulk, legs
        self.col = rk.reset_scene().collection
        hz = self.hz = T * .43 * leg
        fwd = hunch * T
        self.chest = V(0, -.05 * fwd, hz + .13 * T)
        self.top = V(0, -.15 * fwd, hz + .36 * T)
        self.neck = self.top + V(0, -.03 * fwd, neck * T)
        sw = self.sw = T * .155 * bulk
        bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, 0, hz), (0, 0, hz + .1 * T), 'Root', True), ('Chest', self.chest, self.top, 'Hips', True),
                 ('Head', self.neck, self.neck + V(0, -.02 * fwd, .16 * T), 'Chest', True)]
        self.J, ik = {}, {}
        for s, sx in SIDES:
            a = V(sx * sw, self.top.y + .015 * T, self.top.z - .035 * T)
            b = a + V(sx * .05 * T * bulk, .025 * T, -.185 * T * arm)
            c = b + V(-sx * .01 * T, -.055 * T, -.17 * T * arm)
            d = c + V(0, -.02 * T, -.07 * T)
            bones += [(f'Arm{s}', a, b, 'Chest', True), (f'Fore{s}', b, c, f'Arm{s}', True), (f'Hand{s}', c, d, f'Fore{s}', True)]
            self.J[s] = dict(a=a, b=b, c=c, d=d)
            if legs:
                h = V(sx * .075 * T * bulk, 0, hz)
                k = V(sx * .085 * T * bulk, -.025 * T, hz * .53)
                n = V(sx * .085 * T * bulk, .015 * T, .06 * T)
                f = n + V(0, -.12 * T * feet, -.05 * T)
                bones += [(f'Leg{s}', h, k, 'Hips', True), (f'Shin{s}', k, n, f'Leg{s}', True), (f'Foot{s}', n, f, f'Shin{s}', True)]
                ik[f'F{s}'] = (f'Leg{s}', f'Shin{s}', f'Foot{s}', (.12 * sx, -1, 0))
                self.J[s] |= dict(h=h, k=k, n=n, f=f)
        if extra: bones += extra(self)
        self.rig = FoeRig(name.capitalize(), bones, self.col, ik)
        self.m = Skin(name.capitalize() + 'Body')

    def done(self, colors, sharp=40):
        self.m.finalize(palette(**colors), self.rig.obj, self.col, sharp_angle=sharp)

    # ---- flesh ----
    def body(self, torso='Coat', arms='Coat', legs='Coat', wide=1., deep=.8, belly=1., ra=.042, rl=.052, hands=1., feet='Dark', shape=None):
        m, T, B = self.m, self.T, self.bulk
        w = lambda p: {'Hips': 1 - smoothstep(self.hz, self.top.z, p.z) + 1e-4, 'Chest': smoothstep(self.hz - .02 * T, self.top.z - .1 * T, p.z) + 1e-4}
        x = .125 * T * B * wide
        m.tube([(V(0, .01 * T, self.hz - .06 * T), x * .72, x * .72 * deep, {'Hips': 1}), (V(0, 0, self.hz + .03 * T), x * .92 * belly, x * .95 * deep * belly, w),
                (self.chest.lerp(self.top, .25), x * belly, x * deep * belly, w), (self.chest.lerp(self.top, .72), x * 1.18, x * 1.05 * deep, {'Chest': 1}),
                (self.top + V(0, 0, .015 * T), x * .8, x * .8 * deep, {'Chest': 1}), (self.neck, .045 * T * B, .045 * T * B, {'Chest': .5, 'Head': .5})], torso, 14, ref=(1, 0, 0), shape=shape)
        for s, sx in SIDES:
            j = self.J[s]
            limb(m, j['a'], j['b'], ra * 1.25 * T * B, ra * .9 * T * B, arms, f'Arm{s}', f'Fore{s}')
            limb(m, j['b'], j['c'], ra * .95 * T * B, ra * .72 * T * B, arms, f'Fore{s}', f'Hand{s}', swell=1.25)
            m.ellipsoid(j['c'].lerp(j['d'], .5), (ra * .95 * T * hands, ra * 1.15 * T * hands, ra * 1.2 * T * hands), arms, {f'Hand{s}': 1}, 8, 6)
            if self.legged:
                limb(m, j['h'], j['k'], rl * 1.3 * T * B, rl * .95 * T * B, legs, f'Leg{s}', f'Shin{s}')
                limb(m, j['k'], j['n'], rl * T * B, rl * .7 * T * B, legs, f'Shin{s}', f'Foot{s}', swell=1.18)
                sole = j['n'].lerp(j['f'], .45)
                m.ellipsoid(V(sole.x, sole.y, .034 * T), (rl * .95 * T * B, .085 * T, .036 * T), feet, {f'Foot{s}': 1}, 9, 6, post=lambda p, d: V(p.x, p.y, max(p.z, .001)))

    def fist(self, s='R'):
        j = self.J[s]
        return j['c'].lerp(j['d'], .55)

    # ---- poses ----
    def stand(self, wide=.02, low=.03):
        T = self.T
        p = {'hips.z': -low * T, 'ArmL.side': -9, 'ArmR.side': 9, 'ForeL.pitch': -22, 'ForeR.pitch': -22}
        if self.legged: p |= {'FL.x': wide * T, 'FR.x': -wide * T, 'FL.y': -.045 * T, 'FR.y': .05 * T}
        return p

    def clips(self, rest=None, walk=1.3, run=3.6, heavy=0., sway=1., nod=1., runs=True, long=0):
        """Idle, Walk, Run, Alert, Hit and Death. rest: what its arms do while nothing happens."""
        T, acts = self.T, rk.Actions()
        base = P(self.stand(), rest or {})
        self.base, self.acts = base, acts
        slow = math.sqrt(T / 1.5)
        n = round(66 * slow)

        @acts.add('Idle', n, loop=True)
        def idle(f):
            a = TAU * f / n
            return add(P(base), {'hips.z': .006 * T * sin(a), 'Chest.pitch': 2 * sin(a - .5), 'Chest.yaw': 3 * sway * sin(a * 1), 'Head.yaw': 10 * nod * sin(a + .4), 'Head.pitch': 3 * nod * sin(2 * a),
                                 'ArmL.pitch': 3 * sin(a - 1), 'ArmR.pitch': 3 * sin(a - 1.2)})
        self.idle = idle

        def pace(name, speed, frames, support, lift, lean):
            @acts.add(name, frames, loop=True)
            def go(f):
                a = TAU * f / frames
                fast = name == 'Run'
                p = P(base, {'FL.x': .008 * T, 'FR.x': -.008 * T, 'FL.y': 0, 'FR.y': 0} if self.legged else {})
                add(p, {'hips.z': (-.02 if fast else -.008) * T + (.022 if fast else .012) * T * cos(2 * a), 'hips.x': .012 * T * sin(a) * (1 + heavy), 'Hips.side': 3 * sin(a) * (1 + heavy), 'Hips.yaw': 6 * cos(a), 'Chest.yaw': -12 * cos(a),
                        'Chest.pitch': lean, 'Head.pitch': -lean * .7, 'Head.yaw': 6 * cos(a)})
                if not self.legged: return add(p, {'hips.z': .02 * T * sin(a)})
                swing = 1 if rest is None else .35
                add(p, {'ArmL.pitch': -26 * swing * cos(a) * (1.5 if fast else 1), 'ArmR.pitch': 26 * swing * cos(a) * (1.5 if fast else 1), 'ForeL.pitch': -18 * fast, 'ForeR.pitch': -18 * fast})
                for leg, ph in (('FL', 0), ('FR', .5)):
                    stride(p, leg, f / frames + ph, support, min(speed * frames / 30, .8 * T), lift * T, 26 if fast else 16)
                return p
        pace('Walk', walk, max(16, round(30 * slow * 1.05)), .6, .06, 5 + 4 * self.hunch)
        if runs: pace('Run', run, max(9, round(17 * slow)), .4, .13, 15)

        @acts.add('Alert', round(30 * slow))
        def alert(f):
            e = round(30 * slow)
            low = P(base, {'hips.z': -.09 * T, 'Chest.pitch': 16, 'Head.pitch': 10, 'ArmL.pitch': 14, 'ArmR.pitch': 14})
            up = P(base, {'hips.z': 0, 'Chest.pitch': -16, 'Head.pitch': -18, 'ArmL.side': -52, 'ArmR.side': 52, 'ArmL.pitch': 6, 'ArmR.pitch': 6, 'ForeL.pitch': -60, 'ForeR.pitch': -60})
            p = rk.sample([(0, idle(0), 'out'), (e * .27, low), (e * .5, up, 'smooth'), (e * .8, up, 'smooth'), (e, idle(0))], f)
            return add(p, {'Head.side': 5 * sin(f * 1.7) * smoothstep(e * .4, e * .5, f) * (1 - smoothstep(e * .75, e * .85, f))})

        @acts.add('Hit', 14)
        def hit(f):
            k = P(base, {'hips.y': .07 * T, 'hips.z': -.04 * T, 'Hips.pitch': -7, 'Chest.pitch': -20, 'Chest.yaw': 18, 'Head.pitch': -16, 'Head.side': 12, 'ArmL.side': -40, 'ArmR.side': 34})
            return rk.sample([(0, idle(0), 'out'), (3, k), (8, P(k, {'Chest.pitch': 6, 'hips.y': .02 * T})), (14, idle(0))], f)

        d = long or round(36 * slow)

        @acts.add('Death', d)
        def death(f):       # on its knees, then on its face
            knee = P(base, {'hips.z': -.24 * T, 'Chest.pitch': 18, 'Head.pitch': 26, 'ArmL.pitch': 8, 'ArmR.pitch': 8, 'ArmL.side': -24, 'ArmR.side': 24, 'FL.y': .06 * T, 'FR.y': .14 * T, 'FL.toe': 40, 'FR.toe': 50})
            flat = {'hips.z': -(self.hz - .085 * T * self.bulk), 'hips.y': -.12 * T, 'Hips.pitch': 84, 'Chest.pitch': 6, 'Head.pitch': -8, 'Head.yaw': 32, 'ArmL.pitch': -120, 'ArmR.pitch': -20, 'ArmL.side': -34, 'ArmR.side': 30, 'ForeL.pitch': -30, 'ForeR.pitch': -20}
            if self.legged: flat |= {'FL.free': 1, 'FR.free': 1, 'FL.x': .05 * T, 'FR.x': -.06 * T, 'FL.z': .0, 'FR.z': .03 * T, 'FL.toe': 60, 'FR.toe': 60}
            return rk.sample([(0, idle(0), 'out'), (d * .12, P(base, {'Chest.pitch': -22, 'Head.pitch': -20, 'hips.y': .05 * T})), (d * .42, knee, 'in'), (d * .68, flat), (d * .76, P(flat, {'hips.z': flat['hips.z'] + .02 * T})), (d * .85, flat), (d, flat)], f)
        return acts

    # ---- blows: every one of them winds up, holds for a moment, and goes through ----
    def blow(self, name, frames, keys):
        """keys: [(frame, pose[, ease])] between two times of standing."""
        idle, acts = self.idle, self.acts
        full = [(0, idle(0), 'out')] + [(f, P(self.base, p), *e) for f, p, *e in keys] + [(frames, idle(0))]
        acts.add(name, frames)(lambda f: rk.sample(full, f))

    def step(self, far, low=.05, lean=0.):
        """The left foot forward, the weight on it."""
        T = self.T
        p = {'hips.y': -far * .55 * T, 'hips.z': -low * T, 'Hips.pitch': lean}
        return p | ({'FL.y': -far * T, 'FR.y': .13 * T, 'FR.toe': 24} if self.legged else {})

    def swing(self, name, frames, wind, hit, side=1, far=.22, two=False, high=0.):
        """A flat cut. side 1: from its right to its left."""
        T, hand = self.T, 'R'
        back = P(self.step(-.04, .05), {'Hips.yaw': -20 * side, 'Chest.yaw': -48 * side, 'Head.yaw': 52 * side, 'ArmR.pitch': -78 + high, 'ArmR.side': 0, 'ArmR.sweep': -52 if side > 0 else 66, 'ForeR.pitch': -26, 'HandR.pitch': 60, 'Chest.pitch': 3})
        cut = P(self.step(far, .08), {'Hips.yaw': 18 * side, 'Chest.yaw': 42 * side, 'Head.yaw': -34 * side, 'ArmR.pitch': -74 + high, 'ArmR.side': 0, 'ArmR.sweep': 48 if side > 0 else -58, 'ForeR.pitch': -6, 'HandR.pitch': 72, 'Chest.pitch': 13})
        if two:
            for p in (back, cut): p |= {'ArmL.pitch': p['ArmR.pitch'], 'ArmL.side': 0, 'ArmL.sweep': p['ArmR.sweep'] - 34, 'ForeL.pitch': -40, 'HandL.pitch': 40}
        else:
            back |= {'ArmL.pitch': -40, 'ArmL.side': -20}
            cut |= {'ArmL.pitch': 34, 'ArmL.side': -34}
        self.blow(name, frames, [(wind * .7, back), (wind, P(back, {'Chest.yaw': -54 * side}), 'in'), (hit, cut, 'out'), (hit + 4, P(cut, {'Chest.yaw': 50 * side}), 'smooth'), (min(frames - 3, hit + 9), P(cut, {'Chest.yaw': 46 * side}))])

    def smash(self, name, frames, wind, hit, far=.2, two=True, sink=.12):
        up = P(self.step(-.05, -.01), {'Chest.pitch': -24, 'Head.pitch': 14, 'ArmR.pitch': -168, 'ArmR.side': 8, 'ForeR.pitch': -34, 'HandR.pitch': -10})
        down = P(self.step(far, sink), {'Hips.pitch': 10, 'Chest.pitch': 40, 'Head.pitch': -30, 'ArmR.pitch': -62, 'ArmR.side': 0, 'ForeR.pitch': -8, 'HandR.pitch': 66})
        if two:
            up |= {'ArmL.pitch': -166, 'ArmL.side': 8, 'ForeL.pitch': -40}
            down |= {'ArmL.pitch': -60, 'ArmL.side': 8, 'ForeL.pitch': -10, 'HandL.pitch': 50}
        self.blow(name, frames, [(wind * .72, up), (wind, P(up, {'Chest.pitch': -30, 'hips.z': .02 * self.T}), 'in3'), (hit, down, 'out'), (hit + 3, P(down, {'Chest.pitch': 36}), 'smooth'), (frames * .74, down)])

    def stab(self, name, frames, wind, hit, far=.34, low=.09, off=None):
        back = P(self.step(-.08, .07), {'Hips.yaw': -26, 'Chest.yaw': -30, 'Head.yaw': 46, 'Chest.pitch': 4, 'ArmR.pitch': 32, 'ArmR.side': 10, 'ForeR.pitch': -96, 'HandR.pitch': 62}, off or {'ArmL.pitch': -58, 'ForeL.pitch': -20})
        thrust = P(self.step(far, low), {'Hips.yaw': 14, 'Chest.yaw': 26, 'Head.yaw': -24, 'Chest.pitch': 20, 'Head.pitch': -14, 'ArmR.pitch': -80, 'ArmR.side': 0, 'ForeR.pitch': -4, 'HandR.pitch': 82}, off or {'ArmL.pitch': 40, 'ArmL.side': -26})
        self.blow(name, frames, [(wind * .7, back), (wind, P(back, {'hips.y': g(back, 'hips.y') + .03 * self.T}), 'in'), (hit, thrust, 'out'), (hit + 4, thrust, 'smooth'), (min(frames - 3, hit + 10), P(thrust, {'Chest.pitch': 14}))])


GNARL = dict(Coat='7a5238', Dark='4a3226', Pale='d9c79c', Moss='6f8f38', Leaf='4f7230', Glow='ffb03a', Horn='a68a63', Rope='b89a62', Stone='8b8a8d', Red='b5432f', Blue='356f86', Iron='59616e', Bone='e0d3b2')


def owl_mask(b, big=1., paint='Pale', brow='Dark', beak='Horn', horns=0, antlers=0., crest=None):
    """The carved face all Gnarl folk wear: two rings around amber eyes, a beak, and something on top."""
    m, T, H, n = b.m, b.T, {'Head': 1}, b.neck
    r = .092 * T * big
    c = n + V(0, -.035 * T, .075 * T * big)
    m.ellipsoid(c + V(0, .3 * r, 0), (r * .95, r * .95, r * 1.08), 'Dark', H, 12, 8, post=lump(.05 * r, 2, 1 / T))
    face = c + V(0, -.62 * r, 0)
    m.tube([(face + V(0, .35 * r, 0), r * 1.02, r * 1.2, H), (face, r * 1.12, r * 1.3, H), (face + V(0, -.22 * r, 0), r * .86, r * 1.02, H)], paint, 14, ref=(1, 0, 0))
    for s, sx in SIDES:
        e = face + V(sx * .44 * r, -.24 * r, .25 * r)
        m.tube([(e + V(0, .1 * r, 0), r * .47, r * .47, H), (e + V(0, -.12 * r, 0), r * .42, r * .42, H)], brow, 10, ref=(1, 0, 0))
        m.ellipsoid(e + V(0, -.12 * r, 0), (r * .25, r * .1, r * .25), 'Glow', H, 9, 6)
        blade(m, e + V(-sx * .2 * r, -.1 * r, .42 * r), e + V(sx * .8 * r, .05 * r, .95 * r), r * .16, r * .1, brow, H, across=V(0, 0, 1))
        if horns: blade(m, c + V(sx * .6 * r, .2 * r, .8 * r), c + V(sx * 1.35 * r, .3 * r, (1.5 + .5 * horns) * r), r * .17, r * .15, 'Horn', H)
        if antlers:
            root = c + V(sx * .55 * r, .25 * r, .85 * r)
            pts = [root, root + V(sx * .7, .15, .8) * r * antlers, root + V(sx * 1.35, -.05, 1.75) * r * antlers, root + V(sx * 1.5, -.4, 2.8) * r * antlers]
            m.tube([(q, r * w_, r * w_, H) for q, w_ in zip(pts, (.2, .16, .12, .06))], 'Horn', 7, tip=(pts[-1] + V(sx * .05, -.15, .4) * r * antlers, H))
            for k, (dx, dy, dz) in enumerate(((.55, -.5, .65), (.75, -.2, .35), (-.25, -.6, .6))):
                q = pts[1].lerp(pts[3], k * .38)
                m.spike(q, (r * .09, 0, 0), (0, r * .09, 0), q + V(sx * dx, dy, dz) * r * antlers, 'Horn', H)
    blade(m, face + V(0, -.2 * r, .1 * r), face + V(0, -.62 * r, -.75 * r), r * .22, r * .22, beak, H)
    if crest:
        for k in range(7):
            q = c + V((k - 3) * .2 * r, .25 * r, r * (1.02 - .04 * (k - 3) ** 2))
            blade(m, q, q + V((k - 3) * .22, .5, 1.5 - .1 * abs(k - 3)) * r, r * .14, r * .04, crest[k % len(crest)], H)


def ferns(b, n=11, mat=('Leaf', 'Moss'), long=.13, at=None, w=None, drop=.6):
    """A collar or skirt of leaves."""
    m, T = b.m, b.T
    at, w = at or b.top + V(0, 0, .02 * T), w or {'Chest': 1}
    r = .1 * T * b.bulk
    for k in range(n):
        a = TAU * k / n + .2
        d = V(cos(a), sin(a), 0)
        blade(m, at + d * r * .8, at + d * (r + long * T) + V(0, 0, -long * drop * T * (1 + .3 * (k % 2))), .034 * T, .008 * T, mat[k % len(mat)], w, across=V(-d.y, d.x, 0))


def wrap(b, s, bone, a, c, r, n, mat):
    for k in range(n):
        q = a.lerp(c, (k + .5) / n)
        b.m.tube([(q - (c - a).normalized() * .008 * b.T, r, r, {bone + s: 1}), (q + (c - a).normalized() * .008 * b.T, r, r, {bone + s: 1})], mat, 9)


@foe(1.7, .5)
def gnarling():
    b = Folk('gnarling', .98, hunch=1.05, bulk=.9, arm=1.1, leg=.86)
    b.body(wide=.95, belly=1.12, ra=.034, rl=.04, feet='Coat', hands=1.25)
    owl_mask(b, 1.55, horns=.4)
    ferns(b, 9, long=.1)
    ferns(b, 8, ('Leaf', 'Dark'), .11, V(0, 0, b.hz + .02), {'Hips': 1}, 1.5)
    f = b.fist()
    b.m.tube([(f + V(0, .3, .02), .014, .014, {'HandR': 1}), (f + V(0, -.42, 0), .012, .012, {'HandR': 1})], 'Horn', 6)
    blade(b.m, f + V(0, -.4, 0), f + V(0, -.62, 0), .035, .012, 'Stone', {'HandR': 1})
    wrap(b, 'R', 'Hand', f + V(0, -.36, 0), f + V(0, -.43, 0), .02, 2, 'Red')
    b.done(GNARL)
    acts = b.clips({'ArmR.pitch': -34, 'ForeR.pitch': -40, 'HandR.pitch': 50}, walk=1.5, run=4.2, nod=1.6)
    b.stab('Stab', 26, 11, 14)

    @acts.add('Hop', 16)         # twice of these, and then it stabs
    def hop(f):
        p = P(b.base, {'ArmL.side': -40, 'Head.pitch': -8})
        k = sin(pi * smoothstep(3, 14, f))
        return add(rk.sample([(0, b.idle(0)), (3, P(p, {'hips.z': -.12, 'Chest.pitch': 14})), (13, p), (16, b.idle(0))], f), {'hips.z': .2 * k, 'FL.z': .2 * k, 'FR.z': .2 * k, 'FL.toe': 24 * k, 'FR.toe': 24 * k})
    return b.rig, acts


@foe(2., .65)
def slinger():
    b = Folk('slinger', 1.28, hunch=.8, bulk=.92, arm=1.12)
    b.body(torso=['Coat', 'Coat', 'Blue', 'Blue', 'Coat'], ra=.034, rl=.042, feet='Coat')
    owl_mask(b, 1.15, paint='Bone', horns=0, crest=('Red', 'Pale'))
    ferns(b, 10, long=.09)
    m, T = b.m, b.T
    # The bag of stones at its hip, and the sling.
    q = V(.17, .02, b.hz + .03)
    m.ellipsoid(q, (.075, .09, .1), 'Rope', {'Hips': 1}, 9, 7)
    for k in range(4): m.ellipsoid(q + V(.03 * cos(k * 1.6), .04 * sin(k * 1.6), .085), (.034, .034, .03), 'Stone', {'Hips': 1}, 7, 5)
    m.tube([(b.top + V(-.13, -.02, 0), .014, .02, {'Chest': 1}), (V(.02, -.13, b.hz + .22), .014, .02, {'Chest': 1}), (q + V(0, 0, .08), .014, .02, {'Hips': 1})], 'Rope', 6)
    f = b.fist()
    for dx in (-.012, .012): m.tube([(f + V(dx, 0, 0), .006, .006, {'HandR': 1}), (f + V(dx, -.36, -.02), .006, .006, {'HandR': 1})], 'Rope', 5)
    m.ellipsoid(f + V(0, -.4, -.02), (.045, .055, .035), 'Stone', {'HandR': 1}, 8, 6)
    b.done(GNARL)
    acts = b.clips({'ArmR.pitch': -10, 'HandR.pitch': 64}, walk=1.4, run=4.)

    # Three turns over the head, 12 frames each, and off it goes on frame 42.
    def turning(f):
        a = TAU * max(0, f - 6) / 12
        i0, up = b.idle(0), P(b.step(-.02, .03), {'Chest.yaw': -22, 'Head.yaw': 20, 'ArmR.pitch': -160, 'ForeR.pitch': -14, 'HandR.pitch': 70, 'ArmL.pitch': -76, 'ArmL.side': 0})
        off = P(b.step(.26, .06), {'Chest.yaw': 30, 'Chest.pitch': 20, 'Head.yaw': -26, 'ArmR.pitch': -70, 'ForeR.pitch': -4, 'HandR.pitch': 40, 'ArmL.pitch': 30})
        p = rk.sample([(0, i0, 'out'), (7, P(b.base, up)), (41, P(b.base, up), 'in'), (45, P(b.base, off), 'out'), (50, P(b.base, off)), (58, i0)], f)
        go = smoothstep(4, 8, f) * (1 - smoothstep(40, 43, f))
        return add(p, {'ArmR.side': 17 * go * cos(a), 'ArmR.pitch': 15 * go * sin(a), 'HandR.side': 58 * go * cos(a), 'HandR.pitch': 58 * go * sin(a), 'Chest.side': -4 * go * cos(a)})
    acts.add('Sling', 58)(turning)

    @acts.add('Gather', 44, loop=True)        # bent down over the ground: hit it now
    def gather(f):
        a = TAU * f / 44
        return P(b.base, {'hips.z': -.3, 'hips.y': .05, 'Chest.pitch': 46 + 4 * sin(2 * a), 'Head.pitch': -10, 'Head.yaw': 10 * sin(a), 'ArmL.pitch': -58 + 20 * sin(2 * a), 'ForeL.pitch': -10 - 30 * max(0, sin(2 * a)), 'ArmR.pitch': -20, 'FL.y': -.1, 'FR.y': .1, 'FR.toe': 30})
    return b.rig, acts


@foe(2.1, .7)
def drummer():
    b = Folk('drummer', 1.42, hunch=.55, bulk=1.12, arm=1.05, leg=.84)
    b.body(belly=1.15, ra=.036, rl=.046, feet='Coat')
    owl_mask(b, 1.2, paint='Pale', brow='Red', crest=('Red', 'Horn', 'Blue'))
    ferns(b, 12, long=.09)
    m, C = b.m, {'Chest': 1}
    d = V(0, -.29, b.hz + .2)
    ax = V(0, -.35, .94).normalized()
    m.tube([(d - ax * .16, .15, .15, C), (d - ax * .1, .19, .19, C), (d + ax * .1, .19, .19, C), (d + ax * .14, .175, .175, C)], ['Red', 'Red', 'Rope'], 14)
    m.tube([(d + ax * .14, .17, .17, C), (d + ax * .15, .16, .16, C)], 'Bone', 14)
    for k in range(8):
        a = TAU * k / 8
        u, v = V(1, 0, 0), ax.cross(V(1, 0, 0))
        o = u * cos(a) + v * sin(a)
        o2 = u * cos(a + .39) + v * sin(a + .39)
        m.tube([(d + ax * .12 + o * .185, .008, .008, C), (d - ax * .12 + o2 * .175, .008, .008, C)], 'Rope', 5)
    for s, sx in SIDES:
        f = b.fist(s)
        m.tube([(f + V(0, .05, 0), .014, .014, {f'Hand{s}': 1}), (f + V(0, -.24, 0), .012, .012, {f'Hand{s}': 1})], 'Horn', 6)
        m.ellipsoid(f + V(0, -.26, 0), (.04, .05, .04), 'Bone', {f'Hand{s}': 1}, 8, 6)
        m.tube([(b.J[s]['a'] + V(-sx * .03, 0, .05), .014, .02, C), (d + V(sx * .17, .05, .1), .014, .02, C)], 'Rope', 6)
    b.done(GNARL)
    hold = {'ArmL.pitch': -22, 'ArmR.pitch': -22, 'ForeL.pitch': -62, 'ForeR.pitch': -62, 'HandL.pitch': 40, 'HandR.pitch': 40, 'ArmL.side': -4, 'ArmR.side': 4}
    acts = b.clips(hold, walk=1.2, run=3.4)

    @acts.add('Drum', 66)        # left on 12, right on 28, both on 46
    def drum(f):
        up = lambda s: {f'Arm{s}.pitch': -70, f'Fore{s}.pitch': -92, f'Hand{s}.pitch': -10}
        dn = lambda s: {f'Arm{s}.pitch': -34, f'Fore{s}.pitch': -40, f'Hand{s}.pitch': 58}
        i0 = b.idle(0)
        q = lambda *d: P(b.base, {'Chest.pitch': 4}, *d)
        return rk.sample([(0, i0, 'out'), (8, q(up('L'), {'Chest.yaw': 14})), (12, q(dn('L'), {'Chest.yaw': 4, 'hips.z': -.07}), 'out'), (22, q(up('R'), {'Chest.yaw': -14})), (28, q(dn('R'), {'Chest.yaw': -4, 'hips.z': -.07}), 'out'),
                          (38, q(up('L'), up('R'), {'Chest.pitch': -18, 'Head.pitch': -14})), (42, q(up('L'), up('R'), {'Chest.pitch': -22, 'Head.pitch': -18}), 'in'), (46, q(dn('L'), dn('R'), {'Chest.pitch': 18, 'hips.z': -.12}), 'out'), (54, q(dn('L'), dn('R'), {'Chest.pitch': 12})), (66, i0)], f)
    return b.rig, acts


@foe(2.7, .9)
def bulwark():
    b = Folk('bulwark', 1.78, hunch=.7, bulk=1.42, arm=1.08, leg=.84)
    b.body(belly=1.1, ra=.04, rl=.05, feet='Coat', shape=None)
    owl_mask(b, .98, paint='Iron', brow='Dark', beak='Iron', horns=1.)
    ferns(b, 12, long=.09)
    m = b.m
    for s, sx in SIDES:
        a = b.J[s]['a']
        m.ellipsoid(a + V(sx * .03, 0, .05), (.15, .16, .1), 'Moss', {'Chest': .5, f'Arm{s}': .5}, 10, 6, post=lump(.03, sx))
    # A door with its hinges still on it.
    c = b.J['L']['c'] + V(.03, -.17, -.08)
    W = {'HandL': 1}
    for k in range(4):
        x = (k - 1.5) * .17
        m.box(c + V(x, 0, .02 * (k % 2)), (.162, .055, 1.12 + .06 * ((k * 3) % 4)), ['Horn', 'Coat', 'Horn', 'Dark'][k], W)
    for z in (-.33, .33): m.box(c + V(0, -.04, z), (.74, .035, .085), 'Iron', W)
    m.ellipsoid(c + V(0, -.05, 0), (.13, .06, .13), 'Iron', W, 10, 6)
    m.ellipsoid(c + V(0, -.1, 0), (.05, .03, .05), 'Glow', W, 8, 5)
    for x in (-.3, .3):
        for z in (-.33, .33): m.ellipsoid(c + V(x, -.06, z), (.024, .02, .024), 'Pale', W, 6, 4)
    f = b.fist()
    m.tube([(f + V(0, .16, 0), .03, .03, {'HandR': 1}), (f + V(0, -.35, 0), .034, .034, {'HandR': 1}), (f + V(0, -.62, 0), .085, .085, {'HandR': 1}), (f + V(0, -.78, 0), .07, .07, {'HandR': 1})], ['Dark', 'Coat', 'Coat'], 9)
    for k in range(9): m.spike(f + V(.075 * cos(k * 2.4), -.5 - .03 * k, .075 * sin(k * 2.4)), (.016, 0, 0), (0, .016, 0), f + V(.16 * cos(k * 2.4), -.5 - .03 * k, .16 * sin(k * 2.4)), 'Stone', {'HandR': 1})
    b.done(GNARL)
    guard = {'ArmL.pitch': -40, 'ArmL.side': 14, 'ForeL.pitch': -48, 'HandL.pitch': 88, 'Chest.yaw': 14, 'ArmR.pitch': 12, 'HandR.pitch': 30, 'hips.z': -.09}
    acts = b.clips(guard, walk=1.1, run=2.6, heavy=.4)
    b.blow('Shove', 30, [(8, P(b.step(-.05, .09), {'Chest.yaw': -10, 'ArmL.pitch': -30, 'ForeL.pitch': -70})), (11, P(b.step(-.06, .1), {'Chest.yaw': -14, 'ArmL.pitch': -26, 'ForeL.pitch': -76}), 'in'),
                         (15, P(b.step(.32, .08), {'Chest.yaw': 26, 'Chest.pitch': 14, 'ArmL.pitch': -88, 'ForeL.pitch': -4, 'HandL.pitch': 90}), 'out'), (19, P(b.step(.32, .08), {'Chest.yaw': 24, 'Chest.pitch': 12, 'ArmL.pitch': -84, 'ForeL.pitch': -8, 'HandL.pitch': 90}))])
    # The shield goes far out while the club comes around: the opening.
    b.swing('Swing', 52, 18, 23, far=.26)
    return b.rig, acts


@foe(3.9, 1.35)
def chief():
    b = Folk('chief', 2.6, hunch=.75, bulk=1.45, arm=1.15, leg=.86)
    b.body(belly=1.08, ra=.04, rl=.05, feet='Dark')
    owl_mask(b, 1.05, paint='Bone', brow='Red', antlers=1.25)
    m, C = b.m, {'Chest': 1}
    ferns(b, 15, ('Red', 'Leaf', 'Moss'), .1)
    ferns(b, 13, ('Dark', 'Leaf'), .12, V(0, 0, b.hz + .06), {'Hips': 1}, 1.6)
    # A cloak of furs, and what is left of those who came before.
    for k in range(9):
        a = pi * (.08 + .84 * k / 8)
        d = V(cos(a), sin(a), 0)
        q = b.top + V(d.x * .4, d.y * .3 + .04, -.02)
        blade(m, q, q + V(d.x * .12, .22 + .1 * d.y, -1.1 - .16 * (k % 3)), .13, .03, ['Dark', 'Coat', 'Dark'][k % 3], lambda p: {'Chest': smoothstep(b.hz - .3, b.top.z, p.z) + .02, 'Hips': 1 - smoothstep(b.hz - .3, b.top.z, p.z) + .02}, across=V(-d.y, d.x, 0))
    for s, sx in SIDES:
        a = b.J[s]['a'] + V(sx * .05, -.03, .1)
        m.ellipsoid(a, (.2, .2, .15), 'Moss', {'Chest': .5, f'Arm{s}': .5}, 10, 7, post=lump(.04, sx * 2))
        for k in range(3): m.spike(a + V(sx * .08 * k, .05 * k - .05, .1), (.04, 0, 0), (0, .04, 0), a + V(sx * (.14 + .12 * k), .06, .34 - .05 * k), 'Horn', {'Chest': .5, f'Arm{s}': .5})
        wrap(b, s, 'Fore', b.J[s]['b'].lerp(b.J[s]['c'], .3), b.J[s]['c'], .115, 3, 'Rope')
    for k in range(3): m.ellipsoid(V((k - 1) * .17, -.31, b.hz + .02 - .03 * (k % 2)), (.06, .055, .075), 'Bone', {'Hips': 1}, 8, 6)
    f, W = b.fist(), {'HandR': 1}
    m.tube([(f + V(0, .5, 0), .038, .038, W), (f + V(0, -1.12, 0), .045, .045, W)], 'Dark', 8)
    m.tube([(f + V(-.34, -1.18, 0), .17, .17, W), (f + V(-.2, -1.18, 0), .21, .21, W), (f + V(.2, -1.18, 0), .21, .21, W), (f + V(.34, -1.18, 0), .17, .17, W)], ['Stone', 'Iron', 'Stone'], 8, ref=(0, 0, 1))
    for x in (-.36, .36): m.ellipsoid(f + V(x, -1.18, 0), (.05, .1, .1), 'Glow', W, 8, 5)
    wrap(b, 'R', 'Hand', f + V(0, -.86, 0), f + V(0, -1., 0), .065, 3, 'Red')
    b.done(GNARL)
    acts = b.clips({'ArmR.pitch': -30, 'ForeR.pitch': -44, 'HandR.pitch': -6, 'ArmR.side': 16, 'ArmL.pitch': -8}, walk=1.35, run=3.4, heavy=.5)
    b.swing('SwingR', 34, 14, 19, 1, .24, True)
    b.swing('SwingL', 34, 12, 17, -1, .24, True)
    b.smash('Smash', 60, 24, 29)

    @acts.add('Spin', 58)        # all around on frames 20 to 38
    def spin(f):
        a = smoothstep(16, 42, f) * 720
        low = P(b.step(0, .12), {'ArmR.pitch': -76, 'ArmL.pitch': -76, 'ArmL.sweep': -30, 'ForeL.pitch': -30, 'HandR.pitch': 74, 'ForeR.pitch': -6, 'Chest.pitch': 10})
        p = rk.sample([(0, b.idle(0), 'out'), (12, P(b.base, low, {'Chest.yaw': -50})), (16, P(b.base, low, {'Chest.yaw': -56}), 'in'), (22, P(b.base, low, {'Chest.yaw': 20})), (40, P(b.base, low, {'Chest.yaw': 20})), (47, P(b.base, low, {'hips.z': -.4, 'Chest.pitch': 30, 'ArmR.pitch': -40})), (58, b.idle(0))], f)
        p['Hips.yaw'] = g(p, 'Hips.yaw') + a % 360
        k = smoothstep(14, 18, f) * (1 - smoothstep(40, 45, f))
        for s, sx in SIDES: p[f'F{s}.free'] = k
        return p
    return b.rig, acts


@foe(2.9, 1.)
def knight():
    b = Folk('knight', 1.95, hunch=.18, bulk=1.02, arm=1.02, leg=1.04)
    m, T = b.m, b.T
    colors = dict(Coat='5f5a57', Dark='332e33', Pale='cbbd98', Bone='d8cba4', Rust='8a4a2c', Steel='7f8890', Moss='66803a', Glow='7dffd0', Cloth='4b3a55', Gold='b98c3e')
    b.body(torso=['Dark', 'Dark', 'Steel', 'Steel', 'Dark'], arms='Bone', legs='Bone', wide=.92, ra=.022, rl=.026, feet='Rust', hands=1.2)
    C, H, n = {'Chest': 1}, {'Head': 1}, b.neck
    for z, r in ((.0, 1.), (.09, 1.06), (.18, 1.02)):       # what is left of the harness
        m.tube([(b.chest + V(0, 0, z), .15 * r, .125 * r, C), (b.chest + V(0, 0, z + .085), .165 * r, .135 * r, C)], 'Rust' if z else 'Steel', 14, ref=(1, 0, 0), cap0=False, cap1=False)
    m.box(b.chest + V(0, -.155, .15), (.05, .02, .26), 'Gold', C)
    for s, sx in SIDES:
        j = b.J[s]
        for k in range(3): m.ellipsoid(j['a'] + V(sx * (.02 + .025 * k), 0, .05 - .055 * k), (.115 - .012 * k, .115 - .01 * k, .055), 'Steel' if k != 1 else 'Rust', {'Chest': .4, f'Arm{s}': .6}, 10, 5, keep=lambda d: d.z > -.3)
        m.tube([(j['b'].lerp(j['c'], .15), .055, .055, {f'Fore{s}': 1}), (j['b'].lerp(j['c'], .9), .043, .043, {f'Fore{s}': 1})], 'Rust', 9)
        m.tube([(j['k'].lerp(j['n'], .02), .07, .07, {f'Shin{s}': 1}), (j['k'].lerp(j['n'], .85), .05, .05, {f'Shin{s}': 1})], 'Steel', 9)
        m.ellipsoid(j['k'] + V(0, -.03, 0), (.062, .06, .07), 'Rust', {f'Shin{s}': .5, f'Leg{s}': .5}, 8, 6)
    # The helmet: a barrow door with two cold lights in it.
    m.tube([(n + V(0, 0, -.02), .098, .11, H), (n + V(0, -.005, .1), .118, .13, H), (n + V(0, 0, .21), .098, .112, H), (n + V(0, .01, .27), .04, .05, H)], ['Steel', 'Steel', 'Rust'], 12, ref=(1, 0, 0))
    m.box(n + V(0, -.125, .13), (.17, .02, .04), 'Dark', H)
    for sx in (-1, 1): m.ellipsoid(n + V(sx * .043, -.133, .13), (.02, .012, .013), 'Glow', H, 8, 5)
    m.box(n + V(0, -.14, .06), (.022, .03, .13), 'Gold', H)
    for k in range(5): blade(m, n + V(0, .04 * k - .08, .27 - .012 * k * k), n + V(0, .07 * k + .02, .42 - .04 * k), .03, .012, 'Cloth', H, across=V(0, 1, 0))
    for k in range(7):
        a = pi * (.12 + .76 * k / 6)
        q = b.top + V(cos(a) * .17, sin(a) * .1 + .03, 0)
        blade(m, q, q + V(cos(a) * .06, .16, -.78 - .12 * ((k * 5) % 3)), .062, .01, 'Cloth', lambda p: {'Chest': smoothstep(b.hz - .2, b.top.z, p.z) + .02, 'Hips': 1 - smoothstep(b.hz - .2, b.top.z, p.z) + .02})
    for k in range(6): m.ellipsoid(b.top + V(.12 * cos(k * 1.9), .06 * sin(k * 2.3), .03), (.05, .045, .02), 'Moss', C, 7, 4)
    f, W = b.fist(), {'HandR': 1}
    m.tube([(f + V(0, .12, 0), .016, .016, W), (f + V(0, -.07, 0), .016, .016, W)], 'Dark', 7)
    m.box(f + V(0, -.08, 0), (.2, .03, .035), 'Gold', W)
    blade(m, f + V(0, -.08, 0), f + V(0, -.98, 0), .012, .045, 'Steel', W, 'Rust')
    c, L = b.J['L']['c'] + V(.05, -.09, .02), {'HandL': 1}
    m.tube([(c + V(0, .02, 0), .33, .33, L), (c + V(0, -.025, 0), .31, .31, L), (c + V(0, -.06, 0), .2, .2, L), (c + V(0, -.085, 0), .06, .06, L)], ['Rust', 'Cloth', 'Steel'], 16, ref=(1, 0, 0))
    m.ellipsoid(c + V(0, -.085, 0), (.07, .05, .07), 'Gold', L, 10, 6)
    for k in range(8): m.ellipsoid(c + V(.265 * cos(k * TAU / 8), -.045, .265 * sin(k * TAU / 8)), (.018, .015, .018), 'Gold', L, 6, 4)
    b.done(colors)
    ward = {'ArmL.pitch': -26, 'ArmL.side': 14, 'ForeL.pitch': -62, 'HandL.pitch': 86, 'Chest.yaw': 16, 'ArmR.pitch': 16, 'ForeR.pitch': -58, 'HandR.pitch': 10, 'hips.z': -.07}
    acts = b.clips(ward, walk=1.4, run=3.6)
    off = {k: v for k, v in ward.items() if 'L.' in k}
    b.stab('Riposte', 28, 8, 12, .3, .08, off)
    b.swing('CutR', 26, 11, 15, 1, .2)
    b.swing('CutL', 26, 9, 13, -1, .2)
    b.stab('Lunge', 54, 22, 26, .62, .15)

    @acts.add('Reel', 50)        # its sword was turned: open
    def reel(f):
        k = P(b.base, b.step(-.12, .06), {'Chest.pitch': -24, 'Head.pitch': -18, 'ArmL.side': -62, 'ArmL.pitch': 10, 'ArmR.side': 66, 'ArmR.pitch': 12, 'HandL.pitch': 20})
        return add(rk.sample([(0, b.idle(0), 'out'), (6, k), (36, P(k, {'Chest.pitch': 8, 'hips.z': -.2})), (50, b.idle(0))], f), {'Chest.side': 7 * sin(f * .5) * (1 - smoothstep(34, 46, f))})
    return b.rig, acts


if __name__ == '__main__' and '--part' not in ARGS:
    here = Path(__file__).resolve().parent
    for part in ('foes_folk', 'foes_crawl', 'foes_other'):
        if (here / f'{part}.py').exists(): exec(compile((here / f'{part}.py').read_text('utf-8'), part, 'exec'), globals())
    only = ARGS[ARGS.index('--only') + 1].split(',') if '--only' in ARGS else list(ROSTER)
    for name in only:
        fn, size, middle, scaled = ROSTER[name]
        rig, acts = fn()
        bw.finish(name, rig, acts, scaled, size, middle)
