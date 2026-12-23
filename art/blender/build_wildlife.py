"""
HeroQuest - the animals of the island for Blender 5.2 (uses rigkit.py and beastkit.py).

  On four legs   deer, hare, fox, goat, wolf, bear, boar, otter, hedgehog
  With wings     finch, duck, raven, gull, owl, heron, eagle
  In the water   trout, bream, pike, dolphin, seal
  And            adder, frog, crab

Every animal is a set of numbers (its proportions and colours) for one of a few builders, which also make its clips.
Species.cs in the game holds speeds, tempers and the moments of the bites; the frames named here belong to them.

Outputs
  assets/characters/wildlife/<name>.glb     mesh + skin + clips (Y-up, faces +Z in Godot)
  art/previews/wildlife/<name>.png          five frames of every clip (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_wildlife.py -- --previews --only deer,wolf
"""
import math
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
import rigkit as rk  # noqa: E402
from beastkit import ARGS, ROOT, SIDES, BeastRig, stride  # noqa: E402
from rigkit import P, add, g, smoothstep, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from wildpaint import Skin, palette  # noqa: E402

OUT = ROOT / 'assets' / 'characters' / 'wildlife'
SHEETS = ROOT / 'art' / 'previews' / 'wildlife'
sin, cos, pi = math.sin, math.cos, math.pi


def V(*a):
    return Vector(a)


# ----------------------------------------------------------------------------
# On four legs
# ----------------------------------------------------------------------------
def quad(name, h, long, chest, belly, hips, neck, head, leg, foot='paw', coat='8a5a38', pale='d9c3a0', dark='3b2a22', tail=(.2, .05, 60), ears=(.12, .05), snout=1.,
         walk=1.2, run=6., gait='gallop', graze=70, dip=0., attack='bite', extra=None, legs=1., shag=0., sniff=False, clips=None, lift=1.):
    """h: height of the shoulders; long: chest to hips; chest, belly, hips: (half width, half height) of the trunk there;
    neck: (length, degrees above the horizon, thickness); head: (length, thickness); leg: thickness."""
    col = rk.reset_scene().collection
    mats = palette(Coat=coat, Pale=pale, Dark=dark, Horn='b8a483', Hoof='2d2521', Tooth='f1ead8', Skin='c98f7a')
    yc, yh = -long / 2, long / 2                     # shoulders and hips
    zc, zh = h - chest[1] * .72, h * .97 - hips[1] * .7
    up = math.radians(neck[1])
    n0 = V(0, yc - chest[1] * .32, zc + chest[1] * .38)
    n1 = n0 + V(0, -cos(up), sin(up)) * neck[0]
    h1 = n1 + V(0, -head[0], -head[0] * .28)
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, yh, zh), (0, 0, (zc + zh) / 2), 'Root', True), ('Chest', (0, 0, (zc + zh) / 2), (0, yc, zc), 'Hips', True),
             ('Neck', n0, n1, 'Chest', True), ('Head', n1, h1, 'Neck', True), ('Jaw', n1 + V(0, -head[0] * .22, -head[1] * .5), n1 + V(0, -head[0] * .95, -head[0] * .4), 'Head', True)]
    tl, tw, ta = tail
    t0 = V(0, yh + hips[1] * .55, zh + hips[1] * .45)
    td = V(0, cos(math.radians(ta)), -sin(math.radians(ta))) * tl
    bones += [('Tail1', t0, t0 + td * .45, 'Hips', True), ('Tail2', t0 + td * .45, t0 + td, 'Tail1', True)]
    for s, sx in SIDES:
        e = n1 + V(sx * head[1] * .55, -head[0] * .06, head[1] * .7)
        bones.append((f'Ear{s}', e, e + V(sx * ears[0] * .35, ears[0] * .25, ears[0]), 'Head', True))
    legs_ = {}
    low = h * .27 * legs                             # wrists and hocks
    for s, sx in SIDES:
        wx, hx = sx * chest[0] * .72, sx * hips[0] * .72
        a, b, c, d = V(wx, yc + chest[1] * .05, zc - chest[1] * .1), V(wx, yc + h * .13, zc - (zc - low) * .52), V(wx, yc + h * .03, low), V(wx, yc - h * .015, 0)
        bones += [(f'Fore{s}', a, b, 'Chest', True), (f'Shank{s}', b, c, f'Fore{s}', True), (f'Hand{s}', c, d, f'Shank{s}', True)]
        legs_[f'F{s}'] = (f'Fore{s}', f'Shank{s}', f'Hand{s}', (.06 * sx, 1, 0))
        a, b, c, d = V(hx, yh, zh - hips[1] * .05), V(hx, yh - h * .16, zh - (zh - low) * .5), V(hx, yh + h * .17, low * 1.12), V(hx, yh + h * .11, 0)
        bones += [(f'Thigh{s}', a, b, 'Hips', True), (f'Shin{s}', b, c, f'Thigh{s}', True), (f'Foot{s}', c, d, f'Shin{s}', True)]
        legs_[f'B{s}'] = (f'Thigh{s}', f'Shin{s}', f'Foot{s}', (.08 * sx, -1, 0))
    rig = BeastRig(name.capitalize(), bones, col, legs_)
    m = Skin(name.capitalize() + 'Body')

    def trunk(p):
        t = smoothstep(yc * .5, yh * .5, p.y)
        return {'Hips': t + 1e-4, 'Chest': 1 - t + 1e-4}

    def rough(p, c, a, i):
        return p + (p - c) * (shag * (.5 + .5 * sin(5 * a + i * 2.1)))
    # The trunk: rump, hips, belly, ribs, chest, base of the neck. Ring radii are (half height, half width).
    zb = lambda t: zh + (zc - zh) * t
    mantle = {'fox': 'b54421', 'deer': '854529', 'hare': '745038', 'bear': '59351f', 'boar': '47322b',
              'wolf': '414458', 'otter': '482e23', 'hedgehog': '533525', 'goat': '927459'}[name]
    def coat_band(i, angle):
        if cos(angle) < (-.45 if 2 <= i <= 5 else -.72):
            return 'Pale'
        if cos(angle) > (.53 if name in ('wolf', 'hedgehog') else .89):
            return '#' + mantle
        return 'Coat'

    flank = m.banded([
        (V(0, yh + hips[1] * .94, zh), hips[1] * .27, hips[0] * .36, {'Hips': 1}),
        (V(0, yh + hips[1] * .49, zh), hips[1] * .88, hips[0] * .94, {'Hips': 1}),
        (V(0, yh - hips[1] * .1, zh), hips[1], hips[0], {'Hips': 1}),
        (V(0, yh * .5, zb(.26) - dip), belly[1] * .98, belly[0], trunk),
        (V(0, 0, zb(.5) - dip), belly[1], belly[0], trunk),
        (V(0, yc * .45, zb(.72) - dip * .6), belly[1] * 1.08, belly[0] * 1.08, trunk),
        (V(0, yc * .85, zc), chest[1], chest[0], {'Chest': 1}),
        (V(0, yc - chest[1] * .42, zc + chest[1] * .1), chest[1] * .88, chest[0] * .89, {'Chest': 1}),
        (V(0, yc - chest[1] * .87, zc + chest[1] * .1), chest[1] * .54, chest[0] * .56, {'Chest': 1}),
        (V(0, yc - chest[1], zc + chest[1] * .08), chest[1] * .16, chest[0] * .18, {'Chest': 1})],
        16, coat_band, shape=rough if shag else None)
    if name == 'deer':
        for _, sx in SIDES:
            for j in range(17):
                t = 1.55 + .46 * (j // 2) + .19 * (j % 2)
                a = .64 + .47 * (j % 2) + .14 * sin(j * 8.)
                flank(t, a * sx, .024 + .005 * sin(j), .016, '#fff0c6')

    # A continuous bib under the jaw. The darker saddle narrows up the nape.
    th = neck[2]
    r, H, J = head[1], {'Head': 1}, {'Jaw': 1}
    m.banded([(n0.lerp(n1, -.44), th * 1.05, th * 1.18, {'Chest': .9, 'Neck': .1}),
              (n0.lerp(n1, .09), th * 1.15, th * 1.30, {'Neck': .72, 'Chest': .28}),
              (n0.lerp(n1, .56), th * .95, th * 1.11, {'Neck': 1}),
              (n0.lerp(n1, .83), th * .83, th * .93, {'Neck': 1}),
              (n1 + V(0, -.02 * h, r * .1), r * .74, r * .82, {'Neck': .3, 'Head': .7})],
             14, lambda i, a: 'Pale' if sin(a) < -.48 else '#' + mantle if sin(a) > .86 else 'Coat',
             ref=(1, 0, 0), shape=rough if shag else None)
    hd = V(0, -1, -.28).normalized()
    short = name in ('hare', 'otter', 'bear')
    length = head[0] * (.84 if short else 1.)
    def face_band(i, a):
        if i >= 4 and name == 'boar':
            return 'Dark'
        if cos(a) < (-.38 if i < 3 else .1) or i >= 4 and name in ('bear', 'goat', 'hare'):
            return 'Pale'
        if name in ('wolf', 'hedgehog', 'goat') and .05 < cos(a) < .73 and i in (1, 2):
            return 'Dark'
        return 'Coat'
    m.banded([(n1 - hd * r * .78, r * .58, r * .54, H),
              (n1 - hd * r * .23, r * .96, r * .92, H),
              (n1 + hd * length * .20, r, r * .95, H),
              (n1 + hd * length * .43, r * .84, r * .78, H),
              (n1 + hd * length * .62, r * .55 * snout, r * .54 * snout, H),
              (n1 + hd * length * .89, r * .41 * snout, r * .45 * snout, H),
              (n1 + hd * length, r * .31 * snout, r * .33 * snout, H)], 14, face_band)
    nose = n1 + hd * length + V(0, 0, r * .16 * snout)
    if name != 'boar':
        m.ellipsoid(nose, (r * .30 * snout, r * .20, r * .19), 'Nose', H, 10, 6,
                    post=lambda p, d: V(p.x * (1 + .28 * d.z), p.y, p.z))
    j0 = n1 + V(0, -length * .3, -r * .62)
    m.banded([(j0, r * .27, r * .52, J),
              (n1 + hd * length * .67 - V(0, 0, r * .50 * snout), r * .19, r * .45 * snout, J),
              (n1 + hd * length * .94 - V(0, 0, r * .41 * snout), r * .11, r * .29 * snout, J)],
             10, lambda i, a: 'Nose' if cos(a) > .35 else 'Pale')
    for s, sx in SIDES:
        q = n1 + hd * length * .34 + V(sx * r * .79, 0, r * .32)
        eye_r = r * (.235 if short or name == 'hedgehog' else .18)
        m.eye(q, (sx, -.50, .13), eye_r, H, 'Ember' if name == 'wolf' else 'ce8238',
              .48 if name == 'wolf' else .64, .8 if name == 'goat' else 1.)
        brow = q + V(-sx * r * .10, r * .05, eye_r * 1.28)
        m.spike(brow, (.12 * r, 0, 0), (0, 0, .072 * r), brow + V(sx * .055, -.36, -.08) * r,
                'Dark' if name in ('fox', 'boar') else 'Pale', H)
        if name in ('otter', 'hare', 'fox'):
            pad = nose + V(sx * .29, .17, -.27) * r
            m.ellipsoid(pad, (r * .29, r * .33, r * .26), 'Pale', H, 8, 5)
            for k in range(3):
                root = pad + V(sx * r * .22, 0, r * (.09 - .08 * k))
                m.spike(root, (0, .019 * r, 0), (0, 0, .019 * r),
                        root + V(sx * .83, .15 + k * .17, .15 - k * .17) * r, 'Pale', H)

        E, e, w = {f'Ear{s}': 1}, rig.head[f'Ear{s}'], ears[1]
        if name in ('bear', 'otter', 'hedgehog'):
            ear = e + V(sx * .33, .02, .25) * w
            m.ellipsoid(ear, (w, w * .48, w * 1.1), 'Coat', E, 10, 6)
            m.ellipsoid(ear - V(0, .37 * w, 0), (w * .67, w * .18, w * .75), 'Dark', E, 8, 5)
        else:
            top = e + V(sx * ears[0] * (.68 if foot == 'hoof' else .32), ears[0] * .25, ears[0])
            edge = 'Dark' if name in ('fox', 'hare', 'wolf') else 'Coat'
            m.tube([(e - V(0, 0, r * .18), w * .88, w * .52, {f'Ear{s}': .4, 'Head': .6}),
                    (e.lerp(top, .38), w, w * .46, E),
                    (e.lerp(top, .78), w * (.74 if name == 'hare' else .45), w * .24, E)],
                   ['Coat', edge], 8, ref=(1, 0, 0), tip=(top, E))
            m.tube([(e.lerp(top, .12) - V(0, w * .41, 0), w * .36, w * .11, E),
                    (e.lerp(top, .40) - V(0, w * .45, 0), w * .64, w * .10, E)],
                   'Skin', 6, ref=(1, 0, 0), tip=(e.lerp(top, .86) - V(0, w * .21, 0), E))
    if tl > .02:
        T1, T2 = {'Tail1': 1}, {'Tail2': 1}
        brush = name in ('fox', 'wolf')
        widths = (.62, .84, 1.18, 1.08, .72) if brush else (1.06, 1., .78, .53, .34) if name == 'otter' else (.70, 1., 1.08, .96, .65)
        knots = [(-.15, {'Hips': .6, 'Tail1': .4}), (.22, T1), (.47, {'Tail1': .5, 'Tail2': .5}), (.70, T2), (.89, T2)]
        rings = [(t0 + td * t, tw * f, tw * f * .95, weight) for f, (t, weight) in zip(widths, knots)]
        tip = 'Dark' if name == 'wolf' else 'Pale' if name in ('fox', 'deer', 'hare', 'goat') else 'Coat'
        m.tube(rings, ['Coat', 'Coat', 'Coat', tip], 10, tip=(t0 + td * 1.04, T2))
        if brush:
            for k in range(8):
                d = V(cos(k * pi / 4), -td.z / tl * sin(k * pi / 4), td.y / tl * sin(k * pi / 4))
                base = t0 + td * (.52 + .055 * (k % 2)) + d * tw * .94
                m.spike(base, (.22 * tw, 0, .11 * tw), (0, .28 * tw, .22 * tw),
                        base + td * .22 + d * tw * .04, 'Coat', T2)

    # One continuous skin from shoulder to wrist, including elbow and hock.
    for s, sx in SIDES:
        for front in (True, False):
            u, k, f_ = (f'Fore{s}', f'Shank{s}', f'Hand{s}') if front else (f'Thigh{s}', f'Shin{s}', f'Foot{s}')
            a, b, c, d = rig.head[u], rig.head[k], rig.head[f_], rig.tail[f_]
            body = 'Chest' if front else 'Hips'
            big = (chest if front else hips)[1]
            fat = leg * (2.25 if front else 2.95)
            F = {f_: 1}
            rings = [(a + V(-a.x * .12, 0, big * .54), fat * .52, fat * .65, {body: .87, u: .13}),
                     (a, fat * .78, fat * 1.15, {body: .48, u: .52}),
                     (a.lerp(b, .47), fat * .85, fat * 1.12, {u: 1}),
                     (a.lerp(b, .83), leg * 1.25, leg * 1.62, {u: .88, k: .12}),
                     (b, leg * 1.13, leg * 1.38, {u: .5, k: .5}),
                     (b.lerp(c, .3), leg, leg * 1.18, {k: 1}),
                     (b.lerp(c, .76), leg * .74, leg * .82, {k: 1}),
                     (c, leg * .93, leg, {k: .5, f_: .5}),
                     (c.lerp(d, .45), leg * .72, leg * .76, F)]
            sock = 'Dark' if name in ('fox', 'goat', 'boar', 'bear') else 'Pale' if name in ('wolf', 'deer') else 'Coat'
            if foot == 'hoof':
                rings.append((c.lerp(d, .74), leg * .89, leg * .95, F))
            else:
                rings.append((d + V(0, -leg * .16, leg * .82), leg * .81, leg * .79, F))
            m.tube(rings, ['Coat'] * 6 + [sock], 9, ref=(1, 0, 0))
            if name == 'bear':
                # When the bear stands up the ankle folds almost double. Keep its volume
                # with a pad weighted to the foot alone, inside the blended joint.
                m.ellipsoid(c, (leg * .9, leg, leg), sock, F, 8, 5)
            if foot == 'hoof':
                for toe in (-1, 1):
                    base = d + V(toe * leg * .49, -leg * .39, .002)
                    m.tube([(c.lerp(d, .72) + V(toe * leg * .36, 0, 0), leg * .5, leg * .76, F),
                            (base + V(0, .11 * leg, leg * .34), leg * .54, leg * 1.32, F),
                            (base, leg * .53, leg * 1.41, F)], 'Hoof', 7, ref=(1, 0, 0))
            else:
                sole = d + V(0, -leg * .7, leg * .62)
                pad = 'Dark' if foot == 'dark' else sock
                m.ellipsoid(sole, (leg * 1.18, leg * 1.50, leg * .79), pad, F, 9, 5, post=lambda p, _: V(p.x, p.y, max(p.z, .001)))
                for dx in (-.71, 0, .71):
                    toe = sole + V(dx, -1.46 + .28 * abs(dx), -.14) * leg
                    m.ellipsoid(toe, (leg * .47, leg * .76, leg * .47), pad, F, 6, 4)
                    if foot == 'claw':
                        m.spike(toe + V(0, -.58 * leg, 0), (leg * .16, 0, 0), (0, 0, leg * .16),
                                toe + V(0, -leg * 1.15, -leg * .35), 'Tooth', F)
    info = dict(h=h, long=long, chest=chest, belly=belly, hips=hips, n0=n0, n1=n1, hd=hd, r=r, head=head, neck=neck, leg=leg, low=low, yc=yc, yh=yh, zc=zc, zh=zh, t0=t0, td=td)
    parts = extra(m, rig, info) if extra else None
    m.finalize(mats, rig.obj, col, sharp_angle=38)
    for part in parts or []:
        part.finalize(mats, rig.obj, col, sharp_angle=38)

    # ---- clips ----
    acts = rk.Actions()
    ALL = ('FL', 'FR', 'BL', 'BR')

    def breathe(f, n):
        a = TAU * f / n
        return {'Chest.pitch': .9 * sin(a), 'hips.z': .003 * h * sin(a), 'Tail1.yaw': 9 * sin(2 * a + 1), 'Tail2.yaw': 12 * sin(2 * a), 'EarL.yaw': 7 * max(0, sin(3 * a)) ** 3, 'EarR.yaw': -9 * max(0, sin(2 * a + 2)) ** 4}

    @acts.add('Idle', 90, loop=True)
    def idle(f):
        a = TAU * f / 90
        return add(breathe(f, 90), {'Neck.yaw': 9 * sin(a), 'Head.yaw': 13 * sin(a + .5), 'Neck.pitch': 5 + 3 * sin(a + 1), 'Head.pitch': 2 * sin(2 * a)})

    @acts.add('Graze', 100, loop=True)
    def graze_(f):      # the mouth at the ground, now and then it walks on with its nose
        a = TAU * f / 100
        p = add(breathe(f, 100), {'Chest.pitch': 7, 'Neck.pitch': graze + 4 * sin(a), 'Neck.yaw': 9 * sin(a + .8), 'Head.pitch': -26 + 5 * sin(2 * a), 'Head.yaw': 6 * sin(2 * a), 'hips.z': -.02 * h, 'Jaw.pitch': 7 * max(0, sin(9 * a)) if not sniff else 0})
        p['FL.y'] = -.09 * h
        return p

    @acts.add('Look', 60, loop=True)
    def look(f):        # something moved: head up, everything else still
        a = TAU * f / 60
        return {'Neck.pitch': -13 + .6 * sin(a), 'Head.pitch': 6, 'Head.yaw': 3 * sin(a), 'EarL.yaw': 16 + 5 * sin(3 * a), 'EarR.yaw': -16 + 5 * sin(2 * a), 'EarL.pitch': 12, 'EarR.pitch': 12, 'Chest.pitch': -3, 'Tail1.pitch': 24, 'hips.z': .006 * h}

    wt = max(14, round(30 * h * .62 / walk * 1.75))

    @acts.add('Walk', wt, loop=True)
    def walk_(f):
        a = TAU * f / wt
        p = {'hips.z': .012 * h * cos(2 * a), 'Hips.side': 2.5 * sin(a), 'Hips.yaw': 2.5 * cos(a), 'Chest.yaw': -4 * cos(a), 'Neck.pitch': 6 + 4 * sin(2 * a), 'Head.pitch': -4 * sin(2 * a), 'Tail1.yaw': 8 * sin(a), 'Tail2.yaw': 10 * sin(a - .7)}
        for l, ph in (('BL', 0), ('FL', .25), ('BR', .5), ('FR', .75)):
            stride(p, l, f / wt + ph, .64, walk * wt / 30, .13 * h * lift, -34 if l[0] == 'F' else 26)
        return p

    rt = {'gallop': 14, 'bound': 11, 'heavy': 18, 'patter': 10}[gait]

    def gallop(f, low_head=0.):
        a = TAU * f / rt
        flex = {'gallop': 11, 'bound': 25, 'heavy': 9, 'patter': 5}[gait]
        p = {'hips.z': (.05 if gait != 'patter' else .015) * h * sin(a + .6), 'Hips.pitch': flex * .8 * cos(a), 'Chest.pitch': -flex * 1.5 * cos(a - .5), 'Neck.pitch': 15 + flex * .8 * cos(a - .7) + low_head, 'Head.pitch': -9 - low_head * .4,
             'EarL.pitch': -48, 'EarR.pitch': -48, 'Tail1.pitch': 22 + 12 * sin(a), 'Tail2.pitch': 12 * sin(a - .8)}
        phases = (('BL', 0), ('BR', .11), ('FL', .47), ('FR', .6)) if gait != 'patter' else (('BL', 0), ('FR', .08), ('BR', .5), ('FL', .58))
        if gait == 'bound': phases = (('BL', 0), ('BR', .04), ('FL', .5), ('FR', .59))
        for l, ph in phases:
            stride(p, l, f / rt + ph, .24 if gait != 'patter' else .5, min(run * rt / 30, h * 3.6), .27 * h, -62 if l[0] == 'F' else 44)
        return p

    acts.add('Run', rt, loop=True)(lambda f: gallop(f))
    WIDE = {'Jaw.pitch': 30}
    if attack == 'bite':          # crouch, then the leap; the jaws close on frame 14
        @acts.add('Attack', 30)
        def bite(f):
            back = P({'hips.z': -.12 * h, 'hips.y': .12 * h, 'Chest.pitch': 8, 'Neck.pitch': 10, 'Head.pitch': -12, 'EarL.pitch': -50, 'EarR.pitch': -50, 'Jaw.pitch': 12})
            leap = P(WIDE, {'hips.z': .1 * h, 'hips.y': -.32 * h, 'Hips.pitch': -14, 'Chest.pitch': -8, 'Neck.pitch': -4, 'Head.pitch': -10, 'EarL.pitch': -50, 'EarR.pitch': -50, 'Tail1.pitch': 30})
            for l in ('FL', 'FR'):
                leap |= {l + '.free': .8, l + '.y': -.28 * h, l + '.z': .22 * h, l + '.toe': -40}
            snap = P(leap, {'Jaw.pitch': -2, 'Neck.pitch': 20, 'Head.pitch': 4, 'hips.y': -.4 * h, 'hips.z': .02 * h, 'Hips.pitch': -2})
            return rk.sample([(0, idle(0), 'out'), (7, back), (12, leap, 'in'), (14, snap), (18, P(snap, {'hips.y': -.3 * h, 'FL.free': 0, 'FR.free': 0, 'FL.z': 0, 'FR.z': 0, 'FL.toe': 0, 'FR.toe': 0})), (30, idle(0))], f)
    elif attack in ('butt', 'toss'):   # head down, and up under the ribs on frame 13
        @acts.add('Attack', 28)
        def butt(f):
            down = {'Neck.pitch': 46 if attack == 'butt' else 26, 'Head.pitch': 26, 'Chest.pitch': 9, 'hips.y': .14 * h, 'hips.z': -.05 * h, 'EarL.pitch': -40, 'EarR.pitch': -40}
            ram = {'Neck.pitch': 24 if attack == 'butt' else 14, 'Head.pitch': 34 if attack == 'butt' else 6, 'Chest.pitch': 5, 'hips.y': -.3 * h, 'hips.z': .03 * h, 'EarL.pitch': -40, 'EarR.pitch': -40}
            up_ = P(ram, {'Neck.pitch': -24, 'Head.pitch': -22, 'Chest.pitch': -9, 'hips.y': -.24 * h})
            return rk.sample([(0, idle(0), 'out'), (8, down), (12, ram, 'in'), (15, up_, 'out'), (28, idle(0))], f)
    else:                          # the right paw comes across on frames 15 to 19
        @acts.add('Attack', 38)
        def swipe(f):
            back = P(WIDE, {'hips.z': .06 * h, 'Hips.pitch': -20, 'Chest.pitch': -14, 'Chest.yaw': -26, 'Neck.pitch': 12, 'Head.yaw': 22, 'Jaw.pitch': 24, 'FL.free': .3, 'FR.free': 1, 'FR.x': -.34 * h, 'FR.y': -.1 * h, 'FR.z': .72 * h, 'FR.toe': -30, 'EarL.pitch': -40, 'EarR.pitch': -40})
            cut = P(back, {'Hips.pitch': -4, 'Chest.pitch': 8, 'Chest.yaw': 30, 'Head.yaw': -18, 'hips.y': -.22 * h, 'FR.x': .42 * h, 'FR.y': -.52 * h, 'FR.z': .3 * h, 'FR.toe': 16, 'FL.free': 0})
            return rk.sample([(0, idle(0), 'out'), (11, back), (14, P(back, {'Chest.yaw': -30})), (18, cut, 'out'), (22, P(cut, {'FR.z': .1 * h, 'Chest.yaw': 34})), (38, idle(0))], f)

    @acts.add('Hit', 14)
    def hit(f):
        k = {'Chest.side': 9, 'Hips.side': -6, 'Neck.yaw': -20, 'Neck.pitch': -10, 'Head.pitch': 12, 'hips.y': .12 * h, 'hips.z': -.06 * h, 'EarL.pitch': -50, 'EarR.pitch': -50, 'Jaw.pitch': 14}
        return rk.sample([(0, idle(0), 'out'), (3, k), (14, idle(0))], f)

    wide = max(chest[0], belly[0], hips[0])

    @acts.add('Death', 40)
    def death(f):       # the knees give way, then it rolls onto its side; the body lies from frame 26
        kneel = {'hips.z': -.2 * h, 'Hips.pitch': 7, 'Neck.pitch': 24, 'Head.pitch': 14, 'EarL.pitch': -30, 'EarR.pitch': -30, 'hips.x': .02 * h}
        down = {'Hips.side': 84, 'Hips.pitch': 0, 'hips.z': -(zh - wide * .92), 'hips.x': .12 * h, 'Neck.pitch': 16, 'Neck.yaw': 12, 'Head.pitch': 10, 'Chest.yaw': 4, 'Tail1.pitch': -20, 'EarL.pitch': -30, 'EarR.pitch': -30, 'Jaw.pitch': 7}
        for l, y, z in (('FL', -.1, .16), ('FR', .05, .06), ('BL', .12, .15), ('BR', -.02, .05)):
            down |= {l + '.free': 1, l + '.y': y * h, l + '.z': z * h, l + '.toe': -30 if l[0] == 'F' else 24}
        over = P(down, {'Hips.side': 58, 'hips.z': -.42 * h})
        return rk.sample([(0, idle(0), 'out'), (9, kneel), (18, over, 'in'), (23, P(down, {'Hips.side': 90})), (27, P(down, {'Neck.pitch': 6})), (32, down), (40, down)], f)

    @acts.add('Rest', 110, loop=True)
    def rest(f):        # lying down with folded legs
        a = TAU * f / 110
        p = {'hips.z': -(zh - hips[1] * 1.02), 'Chest.pitch': .8 * sin(a), 'Neck.pitch': 12 + 5 * sin(a), 'Neck.yaw': 15 * sin(a + .6), 'Head.pitch': -4 + 3 * sin(2 * a), 'Tail1.yaw': 12 * sin(a), 'EarL.yaw': 9 * max(0, sin(4 * a)), 'EarR.yaw': -8 * max(0, sin(3 * a + 1))}
        for l in ALL:
            front = l[0] == 'F'
            p |= {l + '.z': -(low * (1 if front else 1.12) - leg), l + '.y': (-.1 if front else -.2) * h, l + '.x': (.05 if l[1] == 'L' else -.05) * h, l + '.toe': 86 if front else -84}
        return p

    if clips: clips(acts, idle, info)
    return rig, acts


# What each of them has of its own -------------------------------------------------------------------
def antlers(m, rig, i):
    """The crown of a stag, in a mesh of its own: does go without."""
    crown = Skin('Antlers')
    H, r = {'Head': 1}, i['r']
    for _, sx in SIDES:
        a = i['n1'] + V(sx * r * .4, .01, r * .82)
        pts = [a, a + V(sx * .07, .05, .13), a + V(sx * .17, .09, .27), a + V(sx * .2, .03, .43), a + V(sx * .15, -.05, .56)]
        crown.tube([(q, .021 - .003 * k, .021 - .003 * k, H) for k, q in enumerate(pts[:-1])], ['#775031', 'Horn', '#edcf94'], 7, ref=(1, 0, 0), tip=(pts[-1], H))
        for q, to in ((pts[1], V(sx * .02, -.14, .07)), (pts[2], V(sx * .05, -.13, .09)), (pts[3], V(sx * .12, .05, .1)), (pts[3], V(sx * -.05, .1, .08))):
            crown.tube([(q, .014, .014, H), (q + to * .6, .010, .010, H)], '#e0c088', 6, ref=(1, 0, 0), tip=(q + to, H))
    # Pale mirror below the tail.
    m.ellipsoid(i['t0'] + V(0, .035, -.06), (.085, .035, .11), 'Pale', {'Hips': 1}, 8, 6)
    return [crown]


def goat_horns(m, rig, i):
    H, r = {'Head': 1}, i['r']
    for _, sx in SIDES:
        a = i['n1'] + V(sx * r * .36, -.01, r * .8)
        pts = [a + V(sx * (.015 + .05 * (t / 7) ** 1.4), .20 * sin(t * .33) + .02 * t, .19 * sin(t * .4) * 1.35) for t in range(8)]
        m.tube([(q, .032 - .0032 * k, .042 - .004 * k, H) for k, q in enumerate(pts[:-1])], 'Horn', 7, ref=(1, 0, 0), tip=(pts[-1], H))
        for k in range(1, 7):     # ridges
            m.ellipsoid(pts[k] * .5 + pts[k - 1] * .5, (.034 - .0034 * k, .03, .034 - .003 * k), 'Dark', H, 6, 4)
    b = i['n1'] + i['hd'] * i['head'][0] * .55 + V(0, .01, -r * .62)
    m.tube([(b, .03, .045, {'Jaw': 1}), (b + V(0, .02, -.08), .022, .03, {'Jaw': 1})], 'Pale', 6, ref=(1, 0, 0), tip=(b + V(0, .035, -.17), {'Jaw': 1}))
    for k in range(13):           # shaggy hem
        y = i['yc'] + i['long'] * k / 12
        for _, sx in SIDES:
            q = V(sx * i['belly'][0] * .82, y, i['zc'] - i['belly'][1] * .55)
            m.spike(q, (.028, 0, 0), (0, .074, 0), q + V(sx * .005, .071 + .018 * sin(k * 7), -.055 - .016 * (k % 3)), 'Pale' if k % 4 == 1 else 'Coat', lambda p: {'Hips': smoothstep(-.2, .2, p.y) + .001, 'Chest': 1 - smoothstep(-.2, .2, p.y) + .001})


def goat_clips(acts, idle, i):
    h = i['h']

    @acts.add('Leap', 24)
    def leap(f):        # off the rock on frame 6, all four together again on frame 20
        crouch = {'hips.z': -.17 * h, 'Hips.pitch': 6, 'Neck.pitch': 12}
        fly = {'hips.z': .06 * h, 'Hips.pitch': -13, 'Chest.pitch': -5, 'Neck.pitch': 10, 'Head.pitch': 2, 'EarL.pitch': -40, 'EarR.pitch': -40}
        for l in ('FL', 'FR'): fly |= {l + '.free': 1, l + '.y': -.12 * h, l + '.z': .30 * h, l + '.toe': -70}
        for l in ('BL', 'BR'): fly |= {l + '.free': 1, l + '.y': .3 * h, l + '.z': .1 * h, l + '.toe': 40}
        land = {'hips.z': -.14 * h, 'Hips.pitch': 11, 'Neck.pitch': -4}
        return rk.sample([(0, idle(0), 'out'), (4, crouch), (8, fly), (15, P(fly, {'Hips.pitch': 3, 'FL.y': -.2 * h, 'FR.y': -.2 * h, 'FL.z': .12 * h, 'FR.z': .12 * h, 'FL.toe': -20, 'FR.toe': -20})), (19, land), (24, idle(0))], f)


def wolf_mane(m, rig, i):
    for k in range(26):
        a = -1.25 + 2.5 * (k % 7) / 6
        t = (k // 7) / 3.4
        c = i['n0'].lerp(i['n1'], .1 + .62 * t)
        w = {'Neck': .35 + .6 * t, 'Chest': .65 - .6 * t + .01}
        d = V(sin(a), .15, cos(a) * .92)
        q = c + d * i['neck'][2] * (1.12 - .2 * t)
        m.spike(q, (.03, 0, 0), (0, .03, .012), q + d * .065 + V(0, .10, -.01), 'Dark' if abs(a) < .7 else 'Coat', w)
    for s, sx in SIDES:
        t = i['n1'] + i['hd'] * i['head'][0] * .9 + V(sx * i['r'] * .22, 0, -i['r'] * .3)
        m.spike(t, (.007, 0, 0), (0, .008, 0), t + V(0, 0, -.034), 'Tooth', {'Head': 1})


def wolf_clips(acts, idle, i):
    h = i['h']

    @acts.add('Howl', 84)
    def howl(f):
        up = {'Neck.pitch': -46, 'Head.pitch': -34, 'Jaw.pitch': 17, 'EarL.pitch': -50, 'EarR.pitch': -50, 'Chest.pitch': -8, 'Hips.pitch': -3, 'Tail1.pitch': -14}
        return add(rk.sample([(0, idle(0), 'smooth'), (18, up), (40, P(up, {'Neck.pitch': -50})), (66, up, 'smooth'), (84, idle(0))], f), {'Head.yaw': 2.5 * sin(f * .5)})

    @acts.add('Stalk', 36, loop=True)
    def stalk(f):       # low, the head level, one paw after the other
        a = TAU * f / 36
        p = {'hips.z': -.14 * h + .01 * h * cos(2 * a), 'Chest.pitch': 7, 'Neck.pitch': 24, 'Head.pitch': -20, 'Hips.yaw': 3 * cos(a), 'EarL.pitch': -30, 'EarR.pitch': -30, 'Tail1.pitch': -12, 'Jaw.pitch': 6}
        for l, ph in (('BL', 0), ('FL', .25), ('BR', .5), ('FR', .75)):
            stride(p, l, f / 36 + ph, .66, 1.3 * 36 / 30, .12 * h, -34 if l[0] == 'F' else 26)
        return p


def bear_hump(m, rig, i):
    m.ellipsoid((0, i['yc'] * .72, i['zc'] + i['chest'][1] * .66), (i['chest'][0] * .72, i['chest'][1] * .72, i['chest'][1] * .5), 'Coat', {'Chest': 1}, 10, 6)
    for k in range(18):
        a = -1. + 2. * (k % 6) / 5
        q = V(sin(a) * i['chest'][0] * .8, i['yc'] * (1.0 - .32 * (k // 6)), i['zc'] + cos(a) * i['chest'][1] * 1.0)
        m.spike(q, (.045, 0, 0), (0, .04, .01), q + V(sin(a) * .06, .14, .035), 'Dark', {'Chest': 1})
    for s, sx in SIDES:
        t = i['n1'] + i['hd'] * i['head'][0] * .73 + V(sx * i['r'] * .24, 0, -i['r'] * .28)
        m.spike(t, (.012, 0, 0), (0, .012, 0), t + V(0, 0, -.05), 'Tooth', {'Head': 1})


def bear_clips(acts, idle, i):
    h = i['h']

    @acts.add('Rear', 76)
    def rear(f):        # stands up as high as it can and roars, frames 20 to 56
        up = {'Hips.pitch': -62, 'hips.z': .1 * h, 'hips.y': -.42 * h, 'Chest.pitch': -8, 'Neck.pitch': 38, 'Head.pitch': 20, 'Jaw.pitch': 32, 'EarL.pitch': -30, 'EarR.pitch': -30}
        for s, sx in SIDES:
            up |= {f'F{s}.free': 1, f'F{s}.x': .1 * sx * h, f'F{s}.y': -.1 * h, f'F{s}.z': .3 * h, f'F{s}.toe': 20}
        gather = {'hips.z': -.12 * h, 'Hips.pitch': -8, 'Neck.pitch': 12}
        p = rk.sample([(0, idle(0), 'out'), (7, gather), (18, up), (30, P(up, {'Head.pitch': 6, 'Neck.pitch': 26})), (54, P(up, {'Head.pitch': 10, 'Neck.pitch': 30}), 'smooth'), (68, P(gather, {'Hips.pitch': 2})), (76, idle(0))], f)
        k = smoothstep(18, 26, f) * (1 - smoothstep(50, 58, f))
        return add(p, {'Head.yaw': 11 * k * sin(f * .42), 'Chest.yaw': 5 * k * sin(f * .42)})


def boar_head(m, rig, i):
    H = {'Head': 1}
    for s, sx in SIDES:
        t = i['n1'] + i['hd'] * i['head'][0] * .8 + V(sx * i['r'] * .4, 0, -i['r'] * .3)
        m.tube([(t, .019, .019, H), (t + V(sx * .045, -.035, .02), .015, .015, H), (t + V(sx * .06, -.045, .075), .009, .009, H)], 'Tooth', 6, tip=(t + V(sx * .045, -.03, .125), H))
    d = i['n1'] + i['hd'] * i['head'][0] * 1.02
    m.tube([(d + V(0, .02, 0), i['r'] * .36, i['r'] * .36, H), (d + V(0, -.012, 0), i['r'] * .38, i['r'] * .38, H)], 'Skin', 9)
    for _, sx in SIDES:
        m.ellipsoid(d + V(sx * .019, -.012, .003), (.009, .004, .014), 'Nose', H, 7, 4)
    for k in range(20):          # bristles from the forehead to the hips
        t = k / 19
        y = i['n1'].y + (i['yh'] * .8 - i['n1'].y) * t
        z = i['n1'].z + i['r'] * .7 if t < .1 else i['zc'] + i['chest'][1] * (1.02 - .12 * t)
        w = {'Neck': 1} if t < .22 else {'Chest': 1} if t < .62 else {'Hips': 1}
        q = V(.012 * (-1) ** k, y, z - .02)
        m.spike(q, (.02, 0, 0), (0, .045, 0), q + V(0, .075, .115 * (1 - .5 * t)), 'Dark', w)


def hedgehog_spines(m, rig, i):
    for k in range(150):
        a, q = k * 2.399963, math.sqrt((k + .5) / 150)
        d = V(sin(q * 1.62) * cos(a), sin(q * 1.62) * sin(a), cos(q * 1.62))
        c = V(d.x * i['belly'][0] * 1.02, .006 + d.y * i['long'] * .66, i['zh'] - .012 + d.z * i['belly'][1] * 1.12)
        w = lambda p: {'Hips': smoothstep(-.05, .05, p.y) + .001, 'Chest': 1 - smoothstep(-.05, .05, p.y) + .001}
        m.spike(c, (.0045, 0, 0), (0, .0045, 0), c + V(d.x, d.y + .35, d.z).normalized() * .034, 'Pale' if k % 3 == 0 else 'Dark', w)


def hedgehog_clips(acts, idle, i):
    h = i['h']

    @acts.add('Curl', 16)
    def curl(f):        # a ball by frame 10, and it stays one
        ball = {'hips.z': -.25 * h, 'Hips.pitch': -24, 'Chest.pitch': 62, 'Neck.pitch': 52, 'Head.pitch': 40, 'Tail1.pitch': -60}
        for l in ('FL', 'FR', 'BL', 'BR'):
            ball |= {l + '.free': 1, l + '.z': .3 * h, l + '.y': (.22 if l[0] == 'F' else -.3) * h}
        return rk.sample([(0, idle(0), 'out'), (10, ball), (16, ball)], f)


def otter_clips(acts, idle, i):
    h = i['h']

    @acts.add('Swim', 24, loop=True)
    def swim(f):        # belly down, the surface 6 cm above the root
        a = TAU * f / 24
        p = {'hips.z': -.09, 'Hips.yaw': 9 * sin(a), 'Chest.yaw': -14 * sin(a + .6), 'Neck.pitch': -16, 'Head.pitch': 10, 'Neck.yaw': 7 * sin(a + 1), 'Tail1.yaw': 24 * sin(a - .7), 'Tail2.yaw': 30 * sin(a - 1.6), 'Tail1.pitch': 16}
        for l, ph in (('FL', 0), ('FR', pi), ('BL', pi), ('BR', 0)):
            p |= {l + '.free': 1, l + '.z': .30 * h, l + '.y': .25 * h * sin(a + ph) + (.1 if l[0] == 'B' else 0) * h, l + '.toe': 40}
        return p

    @acts.add('Float', 90, loop=True)
    def float_(f):      # on its back, the paws on the belly
        a = TAU * f / 90
        p = {'Hips.side': 180, 'hips.z': -.13 + .008 * sin(2 * a), 'Hips.yaw': 6 * sin(a), 'Neck.pitch': 24, 'Head.pitch': 22 + 4 * sin(a), 'Tail1.yaw': 14 * sin(a), 'Tail2.yaw': 14 * sin(a - 1)}
        for s, sx in SIDES:
            p |= {f'F{s}.free': 1, f'F{s}.z': .52 * h, f'F{s}.x': -.12 * sx * h, f'F{s}.y': .06 * h * sin(3 * a), f'B{s}.free': 1, f'B{s}.z': .2 * h, f'B{s}.y': .25 * h}
        return p


# ----------------------------------------------------------------------------
# Pictures
# ----------------------------------------------------------------------------
def sheet(name, rig, acts, baked, size, middle):
    """Five frames of every clip, one row each."""
    SHEETS.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    sh = scene.display.shading
    sh.light, sh.color_type, sh.show_shadows, sh.show_object_outline = 'STUDIO', 'VERTEX', True, True
    w, h = 300, 230
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = w, h, 100
    scene.render.image_settings.file_format = 'PNG'
    scene.view_settings.view_transform = 'Standard'
    me = bpy.data.meshes.new('Floor')
    k = size * 4
    me.from_pydata([(-k, -k, 0), (k, -k, 0), (k, k, 0), (-k, k, 0)], [], [(0, 1, 2, 3)])
    fm = bpy.data.materials.new('Floor')
    fm.diffuse_color = (.35, .42, .3, 1)
    me.materials.append(fm)
    floor = bpy.data.objects.new('Floor', me)
    floor.location.z = -.001
    floor.hide_render = name in ('trout', 'bream', 'pike', 'dolphin')
    scene.collection.objects.link(floor)
    rig.obj.hide_render = True
    cd = bpy.data.cameras.new('Cam')
    cd.type, cd.ortho_scale = 'ORTHO', size
    cam = bpy.data.objects.new('Cam', cd)
    scene.collection.objects.link(cam)
    cam.location = Vector((-.86, -.62, .34)) * size * 2 + V(0, 0, middle)
    cam.rotation_euler = (V(0, 0, middle) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    rows = []
    with tempfile.TemporaryDirectory() as tmp:
        fp = Path(tmp) / 's.png'
        for clip, frames, loop, _ in acts:
            act = baked[clip]
            rig.obj.animation_data.action = act
            if rig.obj.animation_data.action_slot is None and len(act.slots): rig.obj.animation_data.action_slot = act.slots[0]
            row = []
            for i in range(5):
                scene.frame_set(round(i * frames / (5 if loop else 4)))
                scene.render.filepath = str(fp)
                bpy.ops.render.render(write_still=True)
                img = bpy.data.images.load(str(fp))
                a = np.empty(w * h * 4, dtype=np.float32)
                img.pixels.foreach_get(a)
                bpy.data.images.remove(img)
                row.append(a.reshape(h, w, 4))
            rows.insert(0, np.concatenate(row, axis=1))
    s = np.concatenate(rows, axis=0)
    im = bpy.data.images.new('sheet', s.shape[1], s.shape[0], alpha=True)
    im.pixels.foreach_set(s.ravel())
    im.filepath_raw, im.file_format = str(SHEETS / f'{name}.png'), 'PNG'
    im.save()


def finish(name, rig, acts, scaled=(), size=2.4, middle=.5):
    baked = rk.bake(rig, acts, skip=('Root',))
    for bone in scaled:
        pb = rig.obj.pose.bones[bone]
        for clip, frames, _, fn in acts:
            rig.obj.animation_data.action = baked[clip]
            for f in range(frames + 1):
                pb.scale = Vector((1, 1, 1)) * (1 + g(fn(f), bone + '.scale'))
                pb.keyframe_insert('scale', frame=f, group=bone)
        pb.scale = (1, 1, 1)
    if '--draft' not in ARGS: rk.export_glb(OUT / f'{name}.glb', rig, baked['Idle'])
    if '--previews' in ARGS: sheet(name, rig, acts, baked, size, middle)
    print('Done', name)


# ----------------------------------------------------------------------------
# The roster
# ----------------------------------------------------------------------------
ROSTER = {}


def animal(size, middle, scaled=()):
    def deco(fn):
        ROSTER[fn.__name__] = (fn, size, middle, scaled)
        return fn
    return deco


@animal(3.1, .92)
def deer():
    return quad('deer', .98, .92, (.155, .235), (.15, .19), (.15, .20), (.50, 56, .085), (.31, .098), .033, 'hoof', 'a5693f', 'e6d3b0', '4a3226', (.15, .035, 50), (.15, .052), .95, walk=1.3, run=10., graze=98, attack='butt', extra=antlers)


@animal(.85, .22)
def hare():
    return quad('hare', .21, .20, (.055, .075), (.072, .085), (.078, .098), (.07, 40, .042), (.105, .044), .015, 'paw', 'a98a63', 'efe4cf', '4a3a2c', (.05, .026, -30), (.155, .026), .95, walk=.7, run=8.5, gait='bound', graze=46, attack='bite', legs=.8, lift=1.6)


@animal(1.5, .32)
def fox():
    return quad('fox', .40, .44, (.075, .105), (.075, .09), (.075, .098), (.15, 40, .056), (.215, .066), .02, 'dark', 'c8622c', 'f3e6d2', '2f221d', (.42, .066, 22), (.105, .045), .8, walk=1.1, run=7.5, graze=72, sniff=True)


@animal(2.3, .62)
def goat():
    return quad('goat', .84, .74, (.15, .21), (.17, .205), (.145, .19), (.27, 48, .088), (.25, .088), .036, 'hoof', 'b7ab98', 'efe9dc', '4b4038', (.1, .03, -35), (.12, .036), 1., walk=1.1, run=7., graze=98, attack='butt', extra=goat_horns, shag=.05, clips=goat_clips)


@animal(2.4, .55)
def wolf():
    return quad('wolf', .80, .82, (.135, .20), (.12, .155), (.12, .17), (.25, 30, .10), (.31, .095), .031, 'claw', '7d8088', 'cfd0cc', '3c3f4a', (.42, .058, 52), (.11, .048), .92, walk=1.4, run=8., graze=66, sniff=True, extra=wolf_mane, clips=wolf_clips)


@animal(3.8, .85)
def bear():
    return quad('bear', 1.12, 1.10, (.30, .36), (.33, .37), (.30, .35), (.24, 16, .20), (.44, .195), .078, 'claw', '7a5034', 'a67c55', '46301f', (.06, .05, 40), (.10, .062), .95, walk=1.3, run=6.4, gait='heavy', graze=58, sniff=True, attack='swipe', extra=bear_hump, clips=bear_clips, shag=.035, legs=.74)


@animal(2.3, .5)
def boar():
    return quad('boar', .78, .80, (.19, .27), (.19, .235), (.155, .205), (.14, 8, .165), (.37, .125), .034, 'hoof', '75604f', '9a8370', '3a2f29', (.22, .014, 70), (.11, .042), 1.05, walk=1.2, run=7.2, gait='gallop', graze=40, sniff=True, attack='toss', extra=boar_head, shag=.04, legs=.8)


@animal(1.5, .2)
def otter():
    return quad('otter', .21, .50, (.068, .078), (.074, .082), (.075, .082), (.10, 26, .058), (.12, .054), .02, 'paw', '6d4c37', 'cbb08c', '33241b', (.36, .034, 14), (.026, .02), 1.05, walk=.9, run=3.6, gait='bound', graze=36, sniff=True, clips=otter_clips, legs=.7)


@animal(.55, .09)
def hedgehog():
    return quad('hedgehog', .115, .115, (.05, .05), (.062, .058), (.056, .052), (.02, 10, .034), (.075, .03), .0095, 'dark', '8f7457', 'd8c4a0', '43352b', (.015, .008, 40), (.018, .016), .75, walk=.35, run=.9, gait='patter', graze=30, sniff=True, extra=hedgehog_spines, clips=hedgehog_clips, legs=.6)


# ----------------------------------------------------------------------------
# With wings
# ----------------------------------------------------------------------------
def feather(m, root, end, across, tone, tip, weight):
    """A slim quill with a broad vane and a rounded end, also used for fins."""
    width = across.length
    rings = [(root.lerp(end, t), width * f, width * thick, weight)
             for t, f, thick in ((0, .56, .11), (.56, 1., .15), (.88, .72, .07))]
    m.tube(rings, [tone, tip], 5, ref=across.normalized(), cap0=False,
           tip=(end, weight(end) if callable(weight) else weight))


def bird(name, body, leg, neck, head, beak, tail, wing, coat, wings, pale, dark, bill='e0a23a', feet='c98a3a', cap=None, flap=12, power=46, fingers=0, sweep=.1, hop=False, stand=8, extra=None, leg_r=None, clips=None):
    """body: (length, half width, half height); neck: (length, degrees up, thickness); head: radius; beak: (length, thickness, drop);
    tail: (length, half width); wing: (length of one, chord). The surface of the water lies at the root while floating."""
    col = rk.reset_scene().collection
    mats = palette(Coat=coat, Wing=wings, Pale=pale, Dark=dark, Bill=bill, Feet=feet, Cap=cap or coat)
    L, hw, hh = body
    zb = leg + hh * .86
    up = math.radians(neck[1])
    n0 = V(0, -L * .36, zb + hh * .42)
    n1 = n0 + V(0, -cos(up), sin(up)) * neck[0] * .5
    up2 = up if neck[0] < L * .7 else up + .5
    n2 = n1 + V(0, -cos(up2), sin(up2)) * neck[0] * .5
    sh = V(hw * .72, -L * .16, zb + hh * .5)
    ws, ch = wing
    bones = [('Root', (0, 0, 0), (0, 0, .05), None, False), ('Hips', (0, L * .2, zb), (0, -L * .3, zb), 'Root', True), ('Neck', n0, n1, 'Hips', True), ('Neck2', n1, n2, 'Neck', True), ('Head', n2, n2 + V(0, -head * 1.6, 0), 'Neck2', True),
             ('Tail', (0, L * .42, zb + hh * .1), (0, L * .42 + tail[0], zb + hh * .1), 'Hips', True), ('Fold', (0, 0, zb), (0, .02, zb), 'Hips', True)]
    legs_ = {}
    for s, sx in SIDES:
        a = V(sh.x * sx, sh.y, sh.z)
        bones += [(f'Wing{s}1', a, a + V(ws * .36 * sx, 0, 0), 'Hips', True), (f'Wing{s}2', a + V(ws * .36 * sx, 0, 0), a + V(ws * .7 * sx, 0, 0), f'Wing{s}1', True), (f'Wing{s}3', a + V(ws * .7 * sx, 0, 0), a + V(ws * sx, 0, 0), f'Wing{s}2', True)]
        k = V(hw * .5 * sx, L * .02, zb - hh * .55)
        an, ft = V(hw * .5 * sx, L * .02 + leg * .24, leg * .52), V(hw * .5 * sx, -L * .03, leg * .05)
        bones += [(f'Thigh{s}', k, an, 'Hips', True), (f'Shin{s}', an, ft, f'Thigh{s}', True), (f'Foot{s}', ft, ft + V(0, -leg * .25, -leg * .04), f'Shin{s}', True)]
        legs_[f'B{s}'] = (f'Thigh{s}', f'Shin{s}', f'Foot{s}', (0, 1, 0))
    rig = BeastRig(name.capitalize(), bones, col, legs_)
    m = Skin(name.capitalize() + 'Body')
    B, H = {'Hips': 1}, {'Head': 1}
    # An egg of a body, pointed towards the tail, light below.
    egg = lambda p, d: V(p.x * (1 - .5 * smoothstep(.1, 1, d.y)), p.y, p.z + hh * (.3 * smoothstep(.2, 1, d.y) - .12 * smoothstep(-.2, -1, d.y)) - (p.z - zb) * .45 * smoothstep(.1, 1, d.y))
    m.ellipsoid((0, 0, zb), (hw, L * .5, hh), 'Coat', B, 12, 9, keep=lambda d: d.z > -.3, post=egg)
    m.ellipsoid((0, 0, zb), (hw, L * .5, hh), 'Pale', B, 12, 9, keep=lambda d: d.z <= -.3, post=egg)
    t = neck[2]
    m.banded([(n0 + V(0, L * .1, -hh * .25), t * 1.55, t * 1.7, B),
              (n0, t * 1.25, t * 1.35, {'Hips': .5, 'Neck': .5}),
              (n1, t * .95, t, {'Neck': .5, 'Neck2': .5}),
              (n2, max(t * .85, head * .6), max(t * .9, head * .66), {'Neck2': .4, 'Head': .6})],
             12, lambda i, a: 'Cap' if name == 'duck' and i == 2 else 'Pale' if sin(a) < -.55 else 'Coat', ref=(1, 0, 0))
    skull = n2 + V(0, -head * .35, head * .15)
    rad = (head * .94, head * 1.12, head)
    if name == 'duck':
        mats.update(palette(Crown=cap, Speculum='3153ac'))
        # Crown and cheek use the same green on drakes, separate tones on the family.
        def crown(d):
            return d.z > .58 or abs(d.z - .24) < .18 and d.y > -.50
        m.ellipsoid(skull, rad, 'Cap', H, 16, 12, keep=lambda d: not crown(d))
        m.ellipsoid(skull, rad, 'Crown', H, 16, 12, keep=crown)
    else:
        m.ellipsoid(skull, rad, 'Cap', H, 16, 10)
    q = n2 + V(0, -head * 1.28, head * .02)
    length, thick, drop = beak
    m.banded([(q, thick, thick * .92, H),
              (q + V(0, -length * .54, -drop * .19), thick * .84, thick * .73, H),
              (q + V(0, -length * .85, -drop * .6), thick * .48, thick * .43, H)],
             10, lambda i, a: '#963f29' if name == 'gull' and i and cos(a) < -.3 else 'Bill',
             tip=(q + V(0, -length, -drop), H))
    # Wing bar, secondaries and primary tips.
    bar, second, primary = {
        'finch': ('#ffdb56', '#373829', '#fff5c8'), 'duck': ('Speculum', '#fff5d7', '#41362e'),
        'raven': ('#454664', '#373953', '#191827'), 'gull': ('#edf3f7', '#91a4b9', '#313039'),
        'owl': ('#c28b59', '#623f2f', '#e3bf84'), 'heron': ('#b5cad7', '#60718e', '#2c384c'),
        'eagle': ('#a66f42', '#684128', '#33202a')}[name]
    for s, sx in SIDES:
        if name != 'owl':
            e = n2 + V(sx * .843, -.77, .33) * head
            iris = 'ffba36' if name in ('heron', 'eagle', 'gull') else '895035'
            m.eye(e, (sx, -.41, .16), head * .218, H, iris, .55)
            if name in ('finch', 'heron', 'eagle'):
                m.spike(e + V(-sx * .07, .06, .20) * head, (.11 * head, 0, 0), (0, 0, .11 * head),
                        e + V(-sx * .15, 1.37, .39) * head, 'Dark', H)
        m.ellipsoid(q + V(sx * thick * .74, -length * .22, thick * .38),
                    (thick * .085, thick * .23, thick * .08), 'Dark', H, 6, 4)
        # The secondaries overlap like shingles on the folded wing.
        F = {'Fold': 1}
        center = V(sx * hw * .82, L * .1, zb + hh * .16)
        m.ellipsoid(center, (hw * .32, L * .46, hh * .66), 'Wing', F, 12, 8,
                    post=lambda p, d: V(p.x, p.y, p.z - hh * .12 * d.y))
        for j in range(6):
            z = .47 - .17 * j
            start = center + V(sx * hw * (.31 - .46 * z*z), -L * .07, hh * z)
            end = center + V(sx * hw * (.08 + .027 * j), L * (.55 - .044 * j), hh * (z - .18))
            feather(m, start, end, V(0, 0, hh * .135), bar if j in (2, 3) else 'Wing',
                    primary if j < 3 else second, F)
        for j in range(4):
            base = center + V(sx * hw * .16, -L * (.33 - j * .021), hh * (.39 - .186 * j))
            feather(m, base, base + V(sx * hw * .198, L * .36, -hh * .18),
                    V(0, 0, hh * .14), 'Wing', bar if j % 2 else second, F)
        # And spread: two layers of feathers, darker towards the trailing edge.
        a = rig.head[f'Wing{s}1']
        n = 8
        def w(x):
            u = (x - a.x) * sx / ws
            k1, k2 = smoothstep(.29, .43, u), smoothstep(.63, .77, u)
            return {f'Wing{s}1': 1 - k1 + 1e-4, f'Wing{s}2': k1 * (1 - k2) + 1e-4, f'Wing{s}3': k1 * k2 + 1e-4}
        def edge(u, back):
            bow = -ch * .16 * sin(pi * min(1, u * 1.25)) + sweep * ws * u * u
            wide = ch * (1 - .16 * u - (.52 if not fingers else .22) * smoothstep(.55, 1, u))
            return a.y - ch * .28 + bow + wide * back
        # Shared leading edge and tapered, scalloped trailing edge. Both surfaces
        # use the same weights at each station, including across the elbow.
        for face, tone in ((1, ('Wing', bar, second)), (-1, ('Pale', 'Pale', second))):
            grid = []
            for i in range(2 * n + 1):
                u = i / (2 * n)
                x = a.x + sx * ws * u
                row = []
                for b, arch in ((0., 0.), (.39, .056), (.65 + .035 * (i % 2), .037), (.91 + .135 * (i % 2), 0.)):
                    p = V(x, edge(u, b), a.z + ch * arch * face * (1 - .68 * u))
                    row.append(m.vert(p, w(x)))
                grid.append(row)
            for i in range(2 * n):
                for k in range(3):
                    ids = [grid[i][k], grid[i + 1][k], grid[i + 1][k + 1], grid[i][k + 1]]
                    color = primary if i >= n * 1.55 and k else tone[k]
                    if k == 2 and (i // 2) % 2: color = primary if name in ('gull', 'duck') else 'Dark'
                    m.face(ids if sx == face else ids[::-1], color)
        for k in range(fingers):
            c = V(a.x + sx * ws * .89, edge(.95, .15 + .70 * k / fingers), a.z)
            tip = c + V(sx * ws * (.34 - .031 * abs(k - 1.3)), ch * (-.12 + .24 * k), -.02 * ch * k)
            feather(m, c, tip, V(0, ch * .126, 0), 'Dark', primary, {f'Wing{s}3': 1})
        # Legs.
        r = leg_r or leg * .06
        th, an, ft = rig.head[f'Thigh{s}'], rig.head[f'Shin{s}'], rig.head[f'Foot{s}']
        m.tube([(th + V(0, 0, hh * .3), hw * .34, hw * .4, {'Hips': .6, f'Thigh{s}': .4}), (th.lerp(an, .7), r * 1.5, r * 1.6, {f'Thigh{s}': 1})], 'Coat', 7, ref=(1, 0, 0))
        m.tube([(th.lerp(an, .6), r, r, {f'Thigh{s}': 1}), (an, r * .95, r * .95, {f'Thigh{s}': .5, f'Shin{s}': .5}), (ft, r * .85, r * .85, {f'Shin{s}': .6, f'Foot{s}': .4})], 'Feet', 6, ref=(1, 0, 0))
        for k in (-1, 0, 1):
            toe = ft + V(k * leg * .17 + k * r, -leg * .3 - r * 2, -leg * .045)
            m.spike(ft + V(0, 0, -leg * .02), (r * .59, 0, 0), (0, 0, r * .55), toe, 'Feet', {f'Foot{s}': 1})
            if name in ('eagle', 'owl', 'raven'):
                m.spike(toe + V(0, r * .8, r * .38), (r * .39, 0, 0), (0, r * .4, r * .36),
                        toe + V(0, -r, -.12 * r), 'Dark', {f'Foot{s}': 1})
        if name in ('duck', 'gull'):
            m.tube([(ft, r * .8, r * .55, {f'Foot{s}': 1}),
                    (ft + V(0, -leg * .25 - r * 2, -leg * .035), leg * .19 + r, r * .21, {f'Foot{s}': 1})],
                   'Feet', 6, ref=(1, 0, 0))
        m.spike(ft, (r * .5, 0, 0), (0, 0, r * .5), ft + V(0, leg * .16 + r, -leg * .045), 'Feet', {f'Foot{s}': 1})
    # The fan of the tail.
    a = V(0, L * .4, zb + hh * .2)
    for k in range(-3, 4):
        ti = a + V(k * tail[1] * .34, tail[0] + L * .06 - abs(k) * tail[0] * .06, -hh * .06)
        feather(m, a + V(k * hw * .09, 0, -hh * .018 * abs(k)), ti, V(tail[1] * .21, 0, 0),
                'Dark' if k % 2 else 'Wing', primary, {'Tail': 1})
    info = dict(L=L, hw=hw, hh=hh, zb=zb, n0=n0, n1=n1, n2=n2, head=head, leg=leg)
    if extra: extra(m, rig, info)
    m.finalize(mats, rig.obj, col, sharp_angle=40)

    acts = rk.Actions()
    SHUT = {'WingL1.scale': -.985, 'WingR1.scale': -.985, 'Fold.scale': 0, 'Hips.pitch': -stand}
    OPEN = {'WingL1.scale': 0, 'WingR1.scale': 0, 'Fold.scale': -.985}

    def beat(p, a, b, c, fold=0.):
        """Angles of the three parts of both wings, upwards; fold draws the hand back."""
        for s, sx in SIDES:
            p |= {f'Wing{s}1.side': -a * sx, f'Wing{s}2.side': -b * sx, f'Wing{s}3.side': -c * sx, f'Wing{s}2.yaw': fold * .9 * sx, f'Wing{s}1.yaw': -fold * .5 * sx, f'Wing{s}3.yaw': fold * .5 * sx}
        return p

    TUCK = {'BL.free': 1, 'BR.free': 1, 'BL.y': L * .34, 'BR.y': L * .34, 'BL.z': leg * .55 + hh * .3, 'BR.z': leg * .55 + hh * .3, 'BL.toe': -50, 'BR.toe': -50}
    if leg > L * .6: TUCK |= {'BL.y': L * .3 + leg * .75, 'BR.y': L * .3 + leg * .75, 'BL.z': leg * .8, 'BR.z': leg * .8}

    @acts.add('Idle', 80, loop=True)
    def idle(f):        # small jerks of the head, the way birds look around
        a = TAU * f / 80
        turn = 34 * (smoothstep(8, 11, f) - smoothstep(30, 33, f)) - 28 * (smoothstep(46, 49, f) - smoothstep(66, 69, f))
        return P(SHUT, {'Head.yaw': turn, 'Head.pitch': stand * .7 + 5 * sin(2 * a), 'Neck.pitch': 2 * sin(a), 'Tail.pitch': 4 * sin(3 * a), 'hips.z': .006 * L * sin(a)})

    @acts.add('Peck', 60, loop=True)
    def peck(f):
        k = max(smoothstep(6, 11, f) * (1 - smoothstep(20, 25, f)), smoothstep(30, 34, f) * (1 - smoothstep(44, 50, f)))
        jab = k * max(0, sin(f * 1.25))
        deep = 1 if neck[0] < L * .7 else 1.5
        return P(SHUT, {'Hips.pitch': -stand + 34 * k / deep, 'Neck.pitch': 44 * k * deep + 8 * jab, 'Neck2.pitch': 16 * k * deep, 'Head.pitch': stand * .7 + 14 * k + 12 * jab, 'Tail.pitch': 12 * k, 'hips.z': -.03 * L * k})

    wt = 12 if hop else 20

    @acts.add('Walk', wt, loop=True)
    def walk_(f):
        a = TAU * f / wt
        if hop:
            u = max(0, sin(a / 2 * 1.0)) if f < wt else 0
            up_ = sin(pi * f / wt) ** 2
            return P(SHUT, {'hips.z': .16 * L * up_, 'Hips.pitch': -stand - 12 * cos(a), 'BL.z': .12 * L * up_, 'BR.z': .12 * L * up_, 'Head.pitch': 6 + 9 * cos(a)})
        p = P(SHUT, {'hips.z': .012 * L * cos(2 * a), 'Hips.side': 4 * sin(a), 'Neck.pitch': 9 * sin(2 * a), 'Head.pitch': stand * .7 - 9 * sin(2 * a), 'Hips.yaw': 4 * cos(a)})
        for l, ph in (('BL', 0), ('BR', .5)): stride(p, l, f / wt + ph, .6, leg * 1.7, leg * .28, 34)
        return p

    @acts.add('Float', 90, loop=True)
    def float_(f):
        a = TAU * f / 90
        return P(SHUT, {'hips.z': -(zb - hh * .32) + .012 * L * sin(2 * a), 'Hips.pitch': -stand * .6 + 1.5 * sin(a), 'BL.free': 1, 'BR.free': 1, 'BL.z': leg * .35, 'BR.z': leg * .35, 'BL.y': leg * .3 * sin(6 * a), 'BR.y': -leg * .3 * sin(6 * a),
                        'Head.yaw': 16 * sin(a), 'Tail.yaw': 14 * max(0, sin(4 * a)) * sin(12 * a), 'Head.pitch': 4})

    @acts.add('Fly', flap, loop=True)
    def fly(f):
        a = TAU * f / flap
        low = cos(a)
        p = P(OPEN, TUCK, {'hips.z': -.05 * L * cos(a - .5), 'Hips.pitch': -5 + 3 * sin(a), 'Neck.pitch': 16 if neck[0] < L * .7 else 4, 'Head.pitch': 2, 'Tail.pitch': 4 * sin(a)})
        return beat(p, 8 + power * cos(a), power * .62 * cos(a - .75) - 6, power * .7 * cos(a - 1.35) - 4, 24 * max(0, -sin(a)))

    @acts.add('Glide', 70, loop=True)
    def glide(f):
        a = TAU * f / 70
        p = P(OPEN, TUCK, {'Hips.pitch': -2 + sin(a), 'Neck.pitch': 14 if neck[0] < L * .7 else 4, 'Hips.side': 2.5 * sin(a), 'Tail.side': 5 * sin(a + 1), 'Head.yaw': 7 * sin(a)})
        return beat(p, 9 + 1.5 * sin(2 * a), -3 + 1.5 * sin(2 * a - .6), 5 if fingers else -7, 0)

    @acts.add('Land', 14, loop=True)
    def land(f):         # braking: upright, the feet ahead
        a = TAU * f / 14
        p = P(OPEN, {'Hips.pitch': -44, 'Neck.pitch': 34, 'Head.pitch': 10, 'Tail.pitch': 34, 'BL.free': 1, 'BR.free': 1, 'BL.y': -leg * .4, 'BR.y': -leg * .4, 'BL.z': leg * .1, 'BR.z': leg * .1, 'BL.toe': -20, 'BR.toe': -20})
        return beat(p, 24 + power * .7 * cos(a), power * .4 * cos(a - .8), power * .4 * cos(a - 1.4), 14 * max(0, -sin(a)))

    @acts.add('Fall', 12, loop=True)
    def fall(f):         # shot: no order in it any more
        a = TAU * f / 12
        p = P(OPEN, TUCK, {'Hips.pitch': 24, 'Neck.pitch': -20, 'Head.pitch': 20, 'Hips.side': 14 * sin(a)})
        beat(p, 42 + 12 * sin(a), 30 + 14 * sin(a + 1), 24, 20)
        p['WingR1.side'] *= .5
        return p

    @acts.add('Death', 10)
    def death(f):        # on its back, one wing half open
        p = P(OPEN, {'Hips.side': 172, 'hips.z': -(zb - hh * .98), 'Neck.pitch': -26, 'Neck.yaw': 24, 'Head.pitch': -16, 'BL.free': 1, 'BR.free': 1, 'BL.z': leg * .15, 'BR.z': leg * .3, 'BL.y': leg * .3, 'BR.y': leg * .2, 'BL.toe': -40, 'BR.toe': -40})
        beat(p, -16, -10, -6, 46)
        k = smoothstep(0, 8, f)
        return p | {'hips.z': p['hips.z'] + .1 * L * sin(pi * k)}

    if clips: clips(acts, idle, info, OPEN, TUCK, beat)
    return rig, acts


WINGS = ('WingL1', 'WingR1', 'Fold')


def duck_ring(m, rig, i):
    t = i['n1'].lerp(i['n2'], .25)
    m.ellipsoid(t, (.043, .043, .017), 'Pale', {'Neck2': 1}, 10, 4)
    q = i['n2'] + V(0, -i['head'] * 1.55, -.004)
    m.ellipsoid(q + V(0, -.018, 0), (.021, .036, .0085), 'Bill', {'Head': 1}, 8, 5)


def raven_beard(m, rig, i):
    for k in range(7):
        q = i['n1'].lerp(i['n2'], .1 + .1 * (k % 4)) + V((k - 3) * .009, -.036, -.01)
        m.spike(q, (.008, 0, 0), (0, .008, 0), q + V((k - 3) * .004, -.018, -.042), 'Dark', {'Neck2': 1})


def owl_face(m, rig, i):
    H, h, c = {'Head': 1}, i['head'], i['n2']
    for s, sx in SIDES:
        q = c + V(sx * h * .42, -h * 1.12, h * .22)
        m.ellipsoid(q, (h * .50, h * .22, h * .56), 'Pale', H, 11, 6)
        m.eye(q + V(0, -h * .20, h * .02), (sx * .17, -1, .05), h * .32, H, 'Ember', .5)
        m.spike(q + V(sx * .28, -.06, .35) * h, (h * .18, 0, 0), (0, h * .17, h * .07),
                q + V(-sx * .38, -.25, .20) * h, 'Dark', H)
        e = c + V(sx * h * .55, -h * .5, h * 1.02)
        m.spike(e, (h * .17, 0, 0), (0, h * .13, 0), e + V(sx * h * .22, h * .05, h * .5), 'Dark', H)
    # Chevron markings wrapping the pale breast.
    for j in range(3):
        for k in range(5 - j % 2):
            a = (k - 2 + .5 * (j % 2)) * .45
            v = -.32 - .23 * j
            r = math.sqrt(1 - v*v)
            y = -r * cos(a)
            z = i['zb'] + i['hh'] * (v - .12 * smoothstep(-.2, -1., y))
            q = V(sin(a) * r * i['hw'], y * i['L'] * .5, z)
            m.spot(q, V(.012 * cos(a), .016 * sin(a), 0), V(.0, v * .012, .008), '#865028', {'Hips': 1})


def heron_plume(m, rig, i):
    H, h = {'Head': 1}, i['head']
    for s, sx in SIDES:
        q = i['n2'] + V(sx * h * .5, h * .2, h * .5)
        m.tube([(q, h * .2, h * .16, H), (q + V(sx * .004, h * 1.8, -h * .1), h * .11, h * .1, H)], 'Dark', 5, tip=(q + V(sx * .01, h * 3.8, -h * .9), H))
    for k in range(5):
        q = i['n0'] + V((k - 2) * .014, -.03, -.02)
        m.spike(q, (.009, 0, 0), (0, .009, 0), q + V(.005 * (k - 2), -.015, -.145 + .02 * abs(k - 2)), 'Pale', {'Hips': .6, 'Neck': .4})


def eagle_hook(m, rig, i):
    H, h = {'Head': 1}, i['head']
    q = i['n2'] + V(0, -h * 1.95, -h * .08)
    m.spike(q, (h * .16, 0, 0), (0, h * .2, h * .06), q + V(0, -h * .18, -h * .52), 'Dark', H)
    for s, sx in SIDES:          # a brow, which makes it look the way eagles look
        b = i['n2'] + V(sx * h * .62, -h * .78, h * .56)
        m.spike(b, (h * .16, 0, 0), (0, h * .4, h * .04), b + V(sx * h * .08, -h * .62, -h * .12), 'Cap', H)
        f = rig.head[f'Thigh{s}']
        m.ellipsoid(f + V(0, .01, -i['leg'] * .1), (i['hw'] * .34, i['hw'] * .44, i['leg'] * .42), 'Coat', {f'Thigh{s}': .7, 'Hips': .3}, 8, 6)


def eagle_clips(acts, idle, i, OPEN, TUCK, beat):
    @acts.add('Dive', 20, loop=True)
    def dive(f):
        a = TAU * f / 20
        p = P(OPEN, TUCK, {'Hips.pitch': 34, 'Neck.pitch': -4, 'Head.pitch': -14, 'Tail.pitch': -4, 'Hips.side': 3 * sin(a), 'BL.y': -.05, 'BR.y': -.05, 'BL.z': .1, 'BR.z': .1})
        return beat(p, 34 + 2 * sin(a), -16, -20, 74)


@animal(.62, .1, WINGS)
def finch():
    return bird('finch', (.125, .036, .040), .05, (.022, 52, .02), .028, (.026, .010, .004), (.055, .022), (.115, .066), '7f9a4a', '56643b', 'f0d45c', '2f3427', 'd9cbb0', 'a07d62', cap='e8b83a', flap=5, power=58, hop=True, stand=22)


@animal(1.3, .2, WINGS)
def duck():
    return bird('duck', (.36, .088, .088), .075, (.12, 66, .036), .046, (.06, .015, .006), (.08, .05), (.36, .135), '8a7763', '9c9286', 'd8cdbb', '3d3733', 'd8a838', 'd8803a', cap='1f6b4a', flap=7, power=44, sweep=.24, stand=10, leg_r=.0075, extra=duck_ring)


@animal(1.6, .24, WINGS)
def raven():
    return bird('raven', (.36, .075, .080), .13, (.07, 46, .046), .048, (.09, .022, .016), (.15, .055), (.50, .185), '23242e', '2c2f3f', '2a2b36', '15151c', '2a2a30', '2a2a30', flap=11, power=42, fingers=4, stand=20, leg_r=.007, extra=raven_beard)


@animal(1.7, .22, WINGS)
def gull():
    return bird('gull', (.34, .070, .074), .11, (.07, 50, .038), .043, (.066, .014, .008), (.10, .046), (.60, .145), 'f2f2ee', 'a9b3bb', 'ffffff', '33363c', 'e8b23a', 'd9a05a', flap=14, power=36, sweep=.26, stand=12, leg_r=.0065)


@animal(1.6, .28, WINGS)
def owl():
    return bird('owl', (.27, .10, .115), .10, (.045, 82, .050), .092, (.03, .018, .026), (.10, .07), (.52, .21), '9a7650', '7a5c3f', 'e6d3ae', '40301f', '4a4038', 'c9a56a', flap=14, power=40, fingers=5, stand=48, leg_r=.014, extra=owl_face)


@animal(2.6, .55, WINGS)
def heron():
    return bird('heron', (.46, .085, .095), .46, (.46, 50, .028), .042, (.17, .015, .004), (.10, .05), (.86, .27), '8d9cab', '6f8194', 'eef1f2', '2d3440', 'dda84a', '7b7a52', cap='f2f4f4', flap=22, power=38, fingers=5, stand=16, leg_r=.010, extra=heron_plume)


@animal(2.7, .4, WINGS)
def eagle():
    return bird('eagle', (.52, .115, .125), .17, (.09, 40, .068), .066, (.075, .026, .018), (.24, .10), (.98, .33), '6b4a2e', '55391f', '8a6440', '2e1f14', 'e3b13c', 'e3b13c', cap='c99a55', flap=24, power=34, fingers=6, stand=26, leg_r=.017, extra=eagle_hook, clips=eagle_clips)


# ----------------------------------------------------------------------------
# In the water. The root lies in the middle of the body.
# ----------------------------------------------------------------------------
def fish(name, long, wide, high, coat, pale, dark, rate=18, extra=None):
    col = rk.reset_scene().collection
    mats = palette(Coat=coat, Pale=pale, Dark=dark, Tooth='f1ead8')
    ys = [-.18, .06, .27, .42]
    bones = [('Root', (0, 0, 0), (0, 0, .05), None, False), ('Hips', (0, ys[0] * long, 0), (0, ys[0] * long - long * .2, 0), 'Root', True), ('Mid', (0, ys[0] * long, 0), (0, ys[1] * long, 0), 'Hips', True),
             ('Tail1', (0, ys[1] * long, 0), (0, ys[2] * long, 0), 'Mid', True), ('Tail2', (0, ys[2] * long, 0), (0, ys[3] * long, 0), 'Tail1', True), ('Fin', (0, ys[3] * long, 0), (0, .56 * long, 0), 'Tail2', True)]
    for s, sx in SIDES: bones.append((f'Pec{s}', (sx * wide * .8, -.2 * long, -high * .35), (sx * (wide * .8 + long * .12), -.14 * long, -high * .5), 'Hips', True))
    rig = BeastRig(name.capitalize(), bones, col, {})
    m = Skin(name.capitalize() + 'Body')

    def w(p):
        t = p.y / long
        k = [smoothstep(a - .09, a + .09, t) for a in ys]
        return {'Hips': 1 - k[0] + 1e-4, 'Mid': k[0] * (1 - k[1]) + 1e-4, 'Tail1': k[1] * (1 - k[2]) + 1e-4, 'Tail2': k[2] + 1e-4}

    flat = name == 'dolphin'
    # Stations along the spine, from the lips to the tail wrist. The pike has a
    # flattened bill, the bream a steep forehead and the dolphin a rounded melon.
    fore = {
        'trout': ((.14, .13), (.48, .47), (.77, .72), (.95, .95)),
        'bream': ((.13, .10), (.38, .29), (.63, .61), (.86, .89)),
        'pike': ((.32, .18), (.46, .24), (.66, .58), (.92, .88)),
        'dolphin': ((.15, .18), (.61, .72), (.85, .92), (.97, 1.))}[name]
    profile = list(zip((-.47, -.417, -.338, -.235), fore))
    profile += [(-.13, (1., 1.)), (.0, (.98, .95)), (.11, (.88, .81)), (.22, (.67, .58)),
                (.29, (.49, .39)), (.36, (.27, .23)), (.41, (.16, .19)), (.438, (.09, .19))]
    if name == 'pike':
        profile[6:9] = [(.11, (.91, .88)), (.22, (.84, .79)), (.29, (.64, .61))]
    def marks(i, a):
        if cos(a) < (-.40 if i < 3 or flat else -.18):
            return 'Pale'
        if cos(a) > (.84 if not flat else .52):
            return 'Dark'
        if i >= 3 and -.17 < cos(a) < .17:
            return {'trout': '#e29179', 'bream': '#c7e6eb', 'pike': '#c2bc62', 'dolphin': '#87acbc'}[name]
        if name == 'bream' and i in (3, 5, 7): return '#7098b1'
        return 'Coat'
    rings = [(V(0, y * long, 0), h * high, b * wide, w) for y, (b, h) in profile]
    side = m.banded(rings, 18, marks)
    F, H = {'Fin': 1}, {'Hips': 1}
    span = V(1, 0, 0) if flat else V(0, 0, 1)
    fin_color = {'trout': '#ad6136', 'bream': '#467892', 'pike': '#96752e', 'dolphin': 'Dark'}[name]
    a = V(0, .405 * long, 0)
    m.tube([(a, high * .17, wide * .12, F), (a + V(0, long * .084, 0), long * .06, wide * .05, F)],
           fin_color, 8, ref=span)
    for k in (-1, 1):
        # Broad lobes and a central notch. The dolphin's flukes lie horizontally.
        if flat:
            m.tube([(a + V(0, .033 * long, 0), .052 * long, .013 * long, F),
                    (a + V(k * .08 * long, .064 * long, 0), .041 * long, .012 * long, F),
                    (a + V(k * .14 * long, .106 * long, 0), .022 * long, .006 * long, F)],
                   'Dark', 8, ref=(0, 1, 0), tip=(a + V(k * .18 * long, .146 * long, 0), F))
        else:
            for j in range(4):
                root = a + span * high * .055 * j * k
                end = a + V(0, long * (.10 + .022 * j), long * (.019 + .038 * j) * k)
                feather(m, root, end, span * long * .027, fin_color, 'Dark' if j == 3 else fin_color, F)
    for s, sx in SIDES:
        pec = {f'Pec{s}': 1}
        start = rig.head[f'Pec{s}']
        tip = rig.tail[f'Pec{s}'] + V(sx * long * .02, long * .095, -high * .39)
        feather(m, start, tip, V(0, long * .049, 0), fin_color, 'Dark', pec)
        if not flat:
            feather(m, V(sx * wide * .43, .041 * long, -.74 * high),
                    V(sx * wide * 1.06, .145 * long, -1.34 * high), V(0, long * .035, 0), fin_color, 'Dark', w)
            # Crescent of the gill cover.
            gill = [(V(sx * wide * x, long * y, high * z), .006 * long, .008 * long, H)
                    for x, y, z in ((.78, -.275, .31), (fore[3][0], -.235, 0), (fore[3][0] * .96, -.21, -.29), (.725, -.24, -.48))]
            m.tube(gill, 'Dark', 6, ref=(1, 0, 0))
        e = V(sx * wide * (fore[2][0] - .01), -long * .338, high * .16)
        m.eye(e, (sx, -.34, .10), long * (.015 if flat else .026), H, '65412d' if flat else 'e6b949', .62)
        jaw = V(sx * wide * fore[0][0], -.471 * long, -.045 * high)
        m.tube([(jaw, high * .023, high * .035, H),
                (V(sx * wide * fore[1][0], -.417 * long, -.10 * high), high * .033, high * .035, H),
                (V(sx * wide * fore[2][0], -.338 * long, -.095 * high), high * .015, high * .023, H)],
               'Nose', 6)
        if name in ('trout', 'pike'):
            for j in range(25):
                t = 3.22 + (j % 10) * .58 + .13 * (j // 10)
                angle = .52 + (j // 10) * .52 + .11 * sin(8. * j)
                size = long * (.008 + .003 * sin(j))
                color = '#f0d46b' if name == 'pike' else '#bb4825' if j % 4 == 0 else '#342d27'
                side(t, sx * angle, size * (1.68 if name == 'pike' else 1.), size, color)
    if flat:
        m.tube([(V(0, 0, high * .80), .10 * long, .18 * wide, w),
                (V(0, .015 * long, high * 1.15), .058 * long, .12 * wide, w),
                (V(0, .046 * long, high * 1.42), .033 * long, .08 * wide, w)],
               'Dark', 9, ref=(0, 1, 0), tip=(V(0, .12 * long, high * 1.76), w(V(0, .12 * long, high))))
    else:
        start, end, height = {'trout': (-.09, .10, 1.54), 'bream': (-.19, .10, 1.58), 'pike': (.15, .31, 1.29)}[name]
        for j in range(7):
            u = j / 6
            y = long * (start + (end - start) * u)
            base = V(0, y, high * (.45 if name == 'pike' else .77))
            feather(m, base, V(0, y + .07 * long, high * (height - .54 * u**1.45)),
                    V(0, long * .025, 0), fin_color, 'Dark' if j % 2 == 0 else fin_color, w)
        feather(m, V(0, .216 * long, -.43 * high), V(0, .342 * long, -.92 * high),
                V(0, .072 * long, 0), fin_color, 'Dark', w)
    if extra: extra(m, rig, dict(long=long, wide=wide, high=high))
    m.finalize(mats, rig.obj, col, sharp_angle=44)
    acts = rk.Actions()
    axis = 'pitch' if flat else 'yaw'

    def wave(f, n, amp):
        a = TAU * f / n
        p = {f'Hips.{axis}': -amp * .32 * sin(a + .8), f'Mid.{axis}': amp * .5 * sin(a), f'Tail1.{axis}': amp * .85 * sin(a - .8), f'Tail2.{axis}': amp * 1.05 * sin(a - 1.6), f'Fin.{axis}': amp * 1.2 * sin(a - 2.4)}
        for s, sx in SIDES: p[f'Pec{s}.side'] = 12 * sx * sin(a)
        return p
    acts.add('Idle', rate * 3, loop=True)(lambda f: wave(f, rate * 3, 7))
    acts.add('Swim', rate, loop=True)(lambda f: wave(f, rate, 17))
    acts.add('Dart', max(6, rate // 2), loop=True)(lambda f: wave(f, max(6, rate // 2), 23))

    @acts.add('Attack', 20)
    def snap(f):
        k = smoothstep(2, 8, f) * (1 - smoothstep(10, 18, f))
        return add(wave(f, 10, 20), {'Hips.pitch': -14 * k, 'hips.y': -.16 * long * k})

    @acts.add('Death', 30, loop=True)
    def death(f):        # belly up, rocked by the water
        a = TAU * f / 30
        return P(wave(f, 30, 2), {'Hips.side': 180 + 7 * sin(a), 'hips.z': .01 * long * sin(a)})
    return rig, acts


def pike_teeth(m, rig, i):
    for k in range(5):
        for s, sx in SIDES:
            q = V(sx * i['wide'] * (.38 + .065 * k), -i['long'] * (.445 - .021 * k), -i['high'] * .12)
            m.spike(q, (.004, 0, 0), (0, .004, 0), q + V(0, 0, .018), 'Tooth', {'Hips': 1})


def dolphin_beak(m, rig, i):
    H, l = {'Hips': 1}, i['long']
    m.ellipsoid(V(0, -l * .31, i['high'] * .932), (.028, .018, .006), 'Nose', H, 8, 4)
    m.tube([(V(0, -l * .42, -i['high'] * .10), i['high'] * .30, i['wide'] * .34, H), (V(0, -l * .50, -i['high'] * .16), i['high'] * .19, i['wide'] * .24, H)], 'Coat', 8, tip=(V(0, -l * .535, -i['high'] * .17), H))


@animal(.8, 0)
def trout():
    return fish('trout', .46, .044, .062, '7d8a52', 'e9dcb8', '56603c', 14)


@animal(.6, 0)
def bream():
    return fish('bream', .34, .030, .085, '8fb3c4', 'eef4f2', '4e7288', 12)


@animal(1.5, 0)
def pike():
    return fish('pike', 1.15, .085, .105, '4f6b3c', 'd8d6a0', '38492c', 20, extra=pike_teeth)


@animal(3.0, 0)
def dolphin():
    return fish('dolphin', 2.15, .235, .275, '5f7f97', 'e2ecee', '46647c', 26, extra=dolphin_beak)


# ----------------------------------------------------------------------------
# Bodies of their own
# ----------------------------------------------------------------------------
@animal(2.0, .25)
def seal():
    col = rk.reset_scene().collection
    mats = palette(Coat='6f7680', Pale='b9bcb8', Dark='3b4149', Whisker='e9e6dc')
    pts = [V(0, .42, .19), V(0, .10, .21), V(0, -.24, .25), V(0, -.42, .37), V(0, -.52, .52)]
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', pts[0], pts[1], 'Root', True), ('Chest', pts[1], pts[2], 'Hips', True), ('Neck', pts[2], pts[4], 'Chest', True), ('Head', pts[4], pts[4] + V(0, -.16, .0), 'Neck', True),
             ('Tail1', pts[0], (0, .72, .10), 'Hips', True), ('Tail2', (0, .72, .10), (0, .94, .07), 'Tail1', True)]
    for s, sx in SIDES: bones.append((f'Flip{s}', (.17 * sx, -.20, .12), (.40 * sx, -.10, .02), 'Chest', True))
    rig = BeastRig('Seal', bones, col, {})
    m = Skin('SealBody')
    def w(p):
        a, b = smoothstep(.0, .22, p.y), smoothstep(-.34, -.14, p.y)
        return {'Hips': a + 1e-4, 'Chest': (1 - a) * b + 1e-4, 'Neck': (1 - a) * (1 - b) + 1e-4}
    back = m.banded([(V(0, .80, .085), .035, .05, {'Tail1': .5, 'Tail2': .5}), (V(0, .62, .12), .085, .10, {'Tail1': 1}), (V(0, .40, .175), .15, .17, {'Hips': .6, 'Tail1': .4}), (V(0, .08, .21), .20, .235, w), (V(0, -.18, .235), .195, .215, w), (V(0, -.33, .31), .155, .16, {'Chest': .4, 'Neck': .6}),
            (V(0, -.44, .43), .115, .115, {'Neck': 1}), (V(0, -.50, .52), .10, .10, {'Neck': .3, 'Head': .7})], 18,
                    lambda i, a: 'Pale' if cos(a) < -.36 else '#535e70' if cos(a) > .86 else 'Coat')
    for j in range(48):
        angle = (-1)**j * (.18 + 1.24 * ((j * .618) % 1))
        size = .010 + .008 * (.5 + .5 * cos(j * 2.3))
        back(1.54 + 3.48 * j / 48, angle, size * 1.34, size, '#98a3ac' if j % 3 == 1 else 'Dark')
    H, c = {'Head': 1}, V(0, -.55, .55)
    m.ellipsoid(c, (.098, .115, .098), 'Coat', H, 16, 10)
    for s, sx in SIDES:
        m.ellipsoid(c + V(sx * .032, -.10, -.025), (.040, .042, .034), 'Pale', H, 8, 5)
        m.eye(c + V(sx * .066, -.078, .030), (sx * .75, -.8, .25), .022, H, '654332', .74)
        for j in range(4):
            m.ellipsoid(c + V(sx * (.027 + j * .006), -.14, -.026 - .006 * (j % 2)),
                        (.0025, .003, .0025), 'Dark', H, 5, 3)
        for k in range(3): m.spike(c + V(sx * .055, -.115, -.02 - .012 * k), (0, .002, 0), (0, 0, .002), c + V(sx * .13, -.13, -.035 - .02 * k), 'Whisker', H)
        a, b = rig.head[f'Flip{s}'], rig.tail[f'Flip{s}']
        flip = {f'Flip{s}': 1}
        m.tube([(a, .04, .075, {'Chest': .6, f'Flip{s}': .4}), (a.lerp(b, .7), .025, .085, flip),
                (b, .014, .076, flip)], 'Coat', 10)
        for j in range(5):
            q = b + V(0, .03 * (j - 2), .006)
            feather(m, q - V(.044 * sx, .012, 0), q + V(sx * (.095 - .007 * j), .028, -.014),
                    V(0, .024, 0), 'Coat', 'Dark', flip)
            q = V(sx * (.013 + .012 * j), .775, .078)
            feather(m, q, q + V(sx * (.012 + .026 * j), .212 - .006 * j, -.038),
                    V(.029, 0, 0), 'Coat', 'Dark', {'Tail2': 1})
    m.ellipsoid(c + V(0, -.135, -.006), (.023, .015, .018), 'Nose', H, 10, 6,
                post=lambda p, d: V(p.x * (1 + .3 * d.z), p.y, p.z))
    m.finalize(mats, rig.obj, col, sharp_angle=44)
    acts = rk.Actions()

    @acts.add('Idle', 100, loop=True)
    def idle(f):
        a = TAU * f / 100
        return {'Neck.pitch': 4 + 3 * sin(a), 'Head.yaw': 20 * sin(a + .4), 'Head.pitch': 5 * sin(2 * a), 'Tail2.pitch': -10 + 8 * max(0, sin(2 * a)), 'Chest.pitch': 1.2 * sin(2 * a), 'FlipL.yaw': 6 * sin(a), 'FlipR.yaw': -6 * sin(a)}

    @acts.add('Rest', 120, loop=True)
    def rest(f):         # asleep in the sun; sometimes it scratches itself
        a = TAU * f / 120
        k = smoothstep(60, 68, f) * (1 - smoothstep(92, 100, f))
        return {'Neck.pitch': 52 + 2 * sin(a), 'Head.pitch': -34, 'Head.yaw': 14, 'Hips.side': 10 * k, 'FlipL.side': -46 * k + 9 * k * sin(f * 1.3), 'Tail2.pitch': -5 + 4 * sin(a), 'Chest.pitch': 1.5 * sin(2 * a)}

    @acts.add('Look', 50, loop=True)
    def look(f): return {'Neck.pitch': -16 + sin(TAU * f / 50), 'Head.pitch': 8, 'Chest.pitch': -5}

    @acts.add('Walk', 22, loop=True)
    def gallump(f):      # like a very large caterpillar in a hurry
        a = TAU * f / 22
        p = {'hips.z': .055 + .055 * sin(a), 'Hips.pitch': 13 * cos(a), 'Chest.pitch': -21 * cos(a - .4), 'Neck.pitch': 10 * cos(a - .8), 'Head.pitch': -4 * cos(a - 1), 'Tail1.pitch': 13 * cos(a + .6), 'Tail2.pitch': 16 * cos(a + 1.2)}
        for s, sx in SIDES: p[f'Flip{s}.yaw'] = 30 * sx * sin(a); p[f'Flip{s}.side'] = -12 * sx * max(0, cos(a))
        return p
    acts.add('Run', 14, loop=True)(lambda f: gallump(f * 22 / 14))

    @acts.add('Swim', 30, loop=True)
    def swim(f):         # the root lies at the surface
        a = TAU * f / 30
        return {'hips.z': -.30, 'Hips.yaw': 6 * sin(a), 'Chest.yaw': -8 * sin(a + .5), 'Neck.pitch': 38, 'Head.pitch': -30, 'Tail1.yaw': 22 * sin(a - .8), 'Tail2.yaw': 30 * sin(a - 1.6), 'FlipL.yaw': 30, 'FlipR.yaw': -30, 'Hips.pitch': 3 * cos(a)}

    @acts.add('Bob', 90, loop=True)
    def bob(f):          # upright in the water, only the head looks out
        a = TAU * f / 90
        return {'hips.z': -.92 + .03 * sin(2 * a), 'hips.y': -.3, 'Hips.pitch': -66, 'Chest.pitch': -6, 'Neck.pitch': 58, 'Head.pitch': 8, 'Head.yaw': 32 * sin(a), 'Tail1.pitch': 10 * sin(3 * a)}

    @acts.add('Hit', 14)
    def hit(f): return rk.sample([(0, idle(0), 'out'), (3, {'Chest.side': 12, 'Neck.yaw': -24, 'Neck.pitch': -10}), (14, idle(0))], f)

    @acts.add('Death', 26)
    def death(f): return rk.sample([(0, idle(0), 'out'), (8, {'Neck.pitch': 20}), (18, {'Hips.side': 84, 'Neck.pitch': 48, 'Head.pitch': -20, 'hips.z': .02}), (26, {'Hips.side': 80, 'Neck.pitch': 46, 'Head.pitch': -20, 'hips.z': .02})], f)
    return rig, acts


@animal(1.5, .08)
def adder():
    col = rk.reset_scene().collection
    mats = palette(Coat='8c8a5a', Dark='2f2b22', Pale='d9d3a4', Tongue='b4303a')
    n, step, z = 9, .105, .026
    bones = [('Root', (0, 0, 0), (0, 0, .05), None, False), ('Hips', (0, 0, z), (0, -.06, z), 'Root', True), ('Neck', (0, 0, z), (0, -.09, z), 'Hips', True), ('Neck2', (0, -.09, z), (0, -.18, z), 'Neck', True), ('Head', (0, -.18, z), (0, -.27, z), 'Neck2', True)]
    last = 'Hips'
    for i in range(n):
        bones.append((f'S{i}', (0, step * i, z), (0, step * (i + 1), z), last, True))
        last = f'S{i}'
    rig = BeastRig('Adder', bones, col, {})
    m = Skin('AdderBody')
    rings = [(V(0, -.165, z), .017, .019, {'Neck2': .6, 'Head': .4}), (V(0, -.09, z), .021, .023, {'Neck': .5, 'Neck2': .5}), (V(0, 0, z), .024, .027, {'Hips': .5, 'Neck': .5})]
    for i in range(1, n * 2):
        y, k = step * i / 2, i // 2
        r = .027 * (1 - .8 * smoothstep(.5, 1, y / (n * step))) * (1 + .1 * sin(pi * min(1, y / .5)))
        rings.append((V(0, y, z - .006 * smoothstep(.6, 1, y / (n * step))), r * .92, r, {f'S{max(0, k - 1)}': .5, f'S{k}': .5} if i % 2 == 0 else {f'S{k}': 1}))
    # Steer the scales themselves from side to side for a continuous diamond stripe.
    def zigzag(p, c, angle, i):
        d = p - c
        return c + Matrix.Rotation(.44 * (-1)**i * max(0., cos(angle)), 3, 'Y') @ d
    scales = m.banded(rings, 16, lambda i, a: 'Dark' if cos(a) > .88 else 'Pale' if cos(a) < -.41 else 'Coat',
                      tip=(V(0, n * step + .03, .008), {f'S{n - 1}': 1}), shape=zigzag)
    for j in range(18):
        for _, sx in SIDES:
            r = .0055 * (1 - .7 * smoothstep(10., 18., j))
            scales(j + .5, sx * 1.44, 2 * r, r, 'Dark')
    H = {'Head': 1}
    m.ellipsoid((0, -.225, z + .003), (.031, .050, .021), 'Coat', H, 9, 6, post=lambda p, d: V(p.x * (1 - .35 * smoothstep(0, -1, d.y)), p.y, p.z))
    m.ellipsoid((0, -.215, z + .018), (.013, .032, .008), 'Dark', H, 6, 4)
    m.tube([(V(0, -.270, z - .004), .001, .0032, H), (V(0, -.302, z - .007), .0009, .0018, H)], 'Tongue', 6)
    for _, sx in SIDES:
        m.eye(V(sx * .022, -.243, z + .012), (sx, -.57, .45), .0075, H, 'ed5f22', .39)
        m.spike(V(.001 * sx, -.301, z - .007), (.0011, 0, 0), (0, 0, .0007),
                V(.008 * sx, -.325, z - .005), 'Tongue', H)
        m.spike(V(sx * .027, -.229, z + .008), (.002, 0, 0), (0, 0, .003),
                V(sx * .022, -.185, z + .005), 'Dark', H)
    m.finalize(mats, rig.obj, col, sharp_angle=50)
    acts = rk.Actions()

    def coil(p, k=1.):
        for i in range(n): p[f'S{i}.yaw'] = (30 + 5.5 * i) * k
        return p

    def crawl(f, t, amp=31):
        a = TAU * f / t
        p = {'Hips.yaw': amp * .55 * sin(a), 'Neck.yaw': -amp * .3 * sin(a + .5), 'Neck2.yaw': -amp * .3 * sin(a + .9), 'Head.pitch': -4}
        for i in range(n): p[f'S{i}.yaw'] = amp * cos(a - .75 * (i + 1))
        return p
    acts.add('Walk', 40, loop=True)(lambda f: crawl(f, 40))
    acts.add('Run', 18, loop=True)(lambda f: crawl(f, 18, 36))

    @acts.add('Idle', 90, loop=True)
    def idle(f):         # rolled up in the sun
        a = TAU * f / 90
        return coil({'Neck.yaw': -18, 'Neck.pitch': -8 + sin(a), 'Neck2.pitch': 5, 'Head.pitch': 3, 'Head.yaw': 6 * sin(a)})

    @acts.add('Look', 40, loop=True)
    def threat(f):       # head up and back, ready
        a = TAU * f / 40
        return coil({'Neck.pitch': -76 + 2 * sin(a), 'Neck2.pitch': -8, 'Head.pitch': 80, 'Neck.yaw': 5 * sin(a), 'Head.yaw': -5 * sin(a), 'hips.z': .012})

    @acts.add('Attack', 20)
    def strike(f):       # reaches out half a metre on frame 7
        out = coil({'hips.y': -.26, 'hips.z': .05, 'Neck.pitch': -12, 'Neck2.pitch': 6, 'Head.pitch': 2}, .55)
        return rk.sample([(0, threat(0), 'in'), (3, coil({'Neck.pitch': -84, 'Neck2.pitch': -20, 'Head.pitch': 88, 'hips.y': .03, 'hips.z': .012}), 'in'), (7, out, 'out'), (10, out, 'smooth'), (20, threat(0))], f)

    @acts.add('Hit', 10)
    def hit(f): return rk.sample([(0, threat(0), 'out'), (3, coil({'Neck.pitch': -20, 'Neck.yaw': 50, 'Head.yaw': 40})), (10, threat(0))], f)

    @acts.add('Death', 24)
    def death(f):
        p = {'Hips.side': 170, 'Neck.yaw': 30, 'Head.yaw': 24}
        for i in range(n): p[f'S{i}.yaw'] = 26 * sin(i * 1.3)
        return rk.sample([(0, threat(0), 'out'), (8, coil({'Neck.pitch': -30, 'Neck.yaw': 60}, .6)), (18, p), (24, p)], f)
    return rig, acts


@animal(.5, .05)
def frog():
    col = rk.reset_scene().collection
    mats = palette(Coat='5f9a3c', Pale='e6e2a8', Dark='3b5f2a')
    bones = [('Root', (0, 0, 0), (0, 0, .03), None, False), ('Hips', (0, .035, .034), (0, -.02, .048), 'Root', True), ('Head', (0, -.02, .05), (0, -.065, .055), 'Hips', True), ('Throat', (0, -.03, .036), (0, -.05, .03), 'Head', True)]
    legs_ = {}
    for s, sx in SIDES:
        bones += [(f'Arm{s}', (.026 * sx, -.018, .036), (.042 * sx, -.008, .018), 'Hips', True), (f'Fore{s}', (.042 * sx, -.008, .018), (.036 * sx, -.030, .003), f'Arm{s}', True),
                  (f'Thigh{s}', (.020 * sx, .040, .032), (.052 * sx, .000, .026), 'Hips', True), (f'Shin{s}', (.052 * sx, .000, .026), (.044 * sx, .050, .008), f'Thigh{s}', True), (f'Foot{s}', (.044 * sx, .050, .008), (.052 * sx, .012, .003), f'Shin{s}', True)]
        legs_[f'F{s}'] = (f'Arm{s}', f'Fore{s}', None, (.8 * sx, .6, .1))
        legs_[f'B{s}'] = (f'Thigh{s}', f'Shin{s}', f'Foot{s}', (.7 * sx, -1, .2))
    rig = BeastRig('Frog', bones, col, legs_)
    m = Skin('FrogBody')
    B, H = {'Hips': 1}, {'Head': 1}
    w = lambda p: {'Hips': smoothstep(-.03, .0, p.y) + 1e-4, 'Head': 1 - smoothstep(-.03, .0, p.y) + 1e-4}
    shape = lambda p, d: V(p.x, p.y, p.z + .012 * max(0, -d.y))
    m.ellipsoid((0, -.004, .040), (.036, .058, .027), 'Coat', w, 16, 10, keep=lambda d: d.z > -.2, post=shape)
    m.ellipsoid((0, -.004, .040), (.036, .058, .027), 'Pale', w, 16, 10, keep=lambda d: d.z <= -.2, post=shape)
    m.ellipsoid((0, -.040, .035), (.022, .018, .013), 'Pale', {'Throat': 1}, 8, 5)
    for s, sx in SIDES:
        m.ellipsoid((.020 * sx, -.036, .065), (.012, .014, .014), 'Coat', H, 10, 7)
        m.eye((.0265 * sx, -.043, .070), (sx * .78, -.65, .24), .010, H, 'ffbd2c', .50)
        m.ellipsoid((.008 * sx, -.059, .058), (.0014, .002, .001), 'Dark', H, 6, 4)
        # Paired golden ridges and spots along the back.
        m.tube([(V(.022 * sx, -.033, .065), .0025, .0025, H),
                (V(.021 * sx, -.006, .062), .002, .002, w),
                (V(.016 * sx, .029, .060), .0016, .0016, B)],
               '#c6d748', 6, tip=(V(.009 * sx, .047, .048), B))
        for j in range(4):
            y = .031 - .015 * j
            m.ellipsoid((.009 * sx, y, .065 - .0055 * (y / .031)**2),
                        (.004, .006, .002), 'Dark', w, 7, 4)
        A = rig.head
        m.tube([(A[f'Arm{s}'], .009, .009, B), (A[f'Fore{s}'], .006, .006, {f'Arm{s}': .5, f'Fore{s}': .5}), (rig.tail[f'Fore{s}'], .0045, .0045, {f'Fore{s}': 1})], 'Coat', 6)
        for bone in (f'Fore{s}', f'Foot{s}'):
            q = rig.tail[bone]
            for k in (-1, 0, 1):
                end = q + V(.009 * k + .004 * sx, -.017 + .003 * abs(k), -.001)
                m.tube([(q, .002, .002, {bone: 1}), (end, .0012, .0012, {bone: 1})], 'Coat', 5)
                m.ellipsoid(end, (.0031, .0031, .0015), '#d2d953', {bone: 1}, 6, 4)
        m.tube([(A[f'Thigh{s}'], .013, .013, B), (A[f'Thigh{s}'].lerp(A[f'Shin{s}'], .5), .014, .012, {f'Thigh{s}': 1}), (A[f'Shin{s}'], .008, .008, {f'Thigh{s}': .5, f'Shin{s}': .5}), (A[f'Foot{s}'], .0055, .0055, {f'Shin{s}': .5, f'Foot{s}': .5})], 'Coat', 6)
        m.tube([(A[f'Foot{s}'], .0055, .0045, {f'Foot{s}': 1}), (rig.tail[f'Foot{s}'], .003, .012, {f'Foot{s}': 1})], 'Dark', 6)
    m.finalize(mats, rig.obj, col, sharp_angle=50)
    acts = rk.Actions()

    @acts.add('Idle', 60, loop=True)
    def idle(f): return {'Throat.pitch': 26 * sin(TAU * 4 * f / 60), 'Hips.pitch': 1.5 * sin(TAU * f / 60)}
    acts.add('Look', 30, loop=True)(lambda f: {'Hips.pitch': -9, 'Head.pitch': 5, 'hips.z': .004})

    @acts.add('Walk', 18)
    def hop(f):          # off on frame 4, down again on frame 14
        fly = {'hips.z': .016, 'Hips.pitch': -16, 'Head.pitch': 12}
        for s, sx in SIDES: fly |= {f'F{s}.free': 1, f'F{s}.y': .03, f'F{s}.z': .006, f'B{s}.free': 1, f'B{s}.y': .055, f'B{s}.x': -.014 * sx, f'B{s}.z': .008, f'B{s}.toe': -120}
        return rk.sample([(0, idle(0), 'out'), (3, {'hips.z': -.008, 'Hips.pitch': -6}), (6, fly), (11, P(fly, {'Hips.pitch': 6, 'BL.y': .02, 'BR.y': .02, 'FL.y': -.012, 'FR.y': -.012, 'BL.toe': -40, 'BR.toe': -40})), (14, {'hips.z': -.008, 'Hips.pitch': 8}), (18, idle(0))], f)
    acts.add('Run', 14)(lambda f: hop(f * 18 / 14))

    @acts.add('Swim', 24, loop=True)
    def swim(f):
        k = smoothstep(2, 8, f) * (1 - smoothstep(12, 23, f))
        p = {'hips.z': -.052, 'Hips.pitch': -8}
        for s, sx in SIDES: p |= {f'F{s}.free': 1, f'F{s}.y': .03 * k, f'F{s}.z': .012, f'B{s}.free': 1, f'B{s}.y': .06 * k, f'B{s}.z': .012, f'B{s}.x': .012 * sx * sin(pi * k), f'B{s}.toe': -110 * k}
        return p

    @acts.add('Death', 14)
    def death(f):
        d = {'Hips.side': 176, 'hips.z': -.004}
        for s, sx in SIDES: d |= {f'F{s}.free': 1, f'B{s}.free': 1, f'B{s}.y': .04, f'B{s}.toe': -80, f'F{s}.x': .012 * sx}
        return rk.sample([(0, idle(0), 'out'), (6, P(d, {'hips.z': .05})), (11, d), (14, d)], f)
    return rig, acts


@animal(.9, .1)
def crab():
    col = rk.reset_scene().collection
    mats = palette(Coat='c2542f', Pale='edc79a', Dark='7e2f1f', Tooth='f3e6cf')
    bones = [('Root', (0, 0, 0), (0, 0, .05), None, False), ('Hips', (0, 0, .085), (0, -.05, .085), 'Root', True)]
    legs_ = {}
    for s, sx in SIDES:
        bones += [(f'Arm{s}', (.085 * sx, -.055, .085), (.155 * sx, -.105, .095), 'Hips', True), (f'Claw{s}', (.155 * sx, -.105, .095), (.115 * sx, -.205, .095), f'Arm{s}', True), (f'Thumb{s}', (.138 * sx, -.150, .092), (.090 * sx, -.200, .092), f'Claw{s}', True), (f'Stalk{s}', (.022 * sx, -.075, .105), (.026 * sx, -.085, .14), 'Hips', True)]
        for k, (y, r) in enumerate(((-.046, .185), (-.012, .213), (.026, .207), (.065, .174))):
            a, b, c = V(.090 * sx, y * .8, .08), V((.090 + r) / 2 * sx * 1.06, y * 1.5, .125), V(r * sx, y * 2.0 + .01, .003)
            bones += [(f'Up{s}{k}', a, b, 'Hips', True), (f'Lo{s}{k}', b, c, f'Up{s}{k}', True)]
            legs_[f'L{s}{k}'] = (f'Up{s}{k}', f'Lo{s}{k}', None, (0, 0, 1))
    rig = BeastRig('Crab', bones, col, legs_)
    m = Skin('CrabBody')
    B = {'Hips': 1}
    shell = lambda p, d: V(p.x * (1 - .18 * smoothstep(0, 1, d.y)), p.y, p.z)
    m.ellipsoid((0, 0, .085), (.122, .090, .048), 'Coat', B, 14, 8, keep=lambda d: d.z > -.15, post=shell)
    m.ellipsoid((0, 0, .085), (.122, .090, .040), 'Pale', B, 14, 8, keep=lambda d: d.z <= -.15, post=shell)
    for k in range(9):
        a = pi * (.08 + .84 * k / 8)
        m.spike(V(cos(a) * .115, -sin(a) * .084, .092), (.008, 0, 0), (0, .006, .006), V(cos(a) * .138, -sin(a) * .103, .096), 'Dark', B)
    for x, y in ((-.05, .01), (.05, .01), (0, -.03), (-.03, .045), (.03, .045)): m.ellipsoid((x, y, .085 + .047 * math.sqrt(max(0, 1 - (x / .122) ** 2 - (y / .09) ** 2))), (.012, .012, .005), 'Dark', B, 6, 4)
    A = rig.head
    for s, sx in SIDES:
        m.tube([(A[f'Arm{s}'] + V(-.01 * sx, .01, 0), .018, .018, B), (A[f'Claw{s}'], .020, .020, {f'Arm{s}': .7, f'Claw{s}': .3})], 'Coat', 7)
        c = {f'Claw{s}': 1}
        m.ellipsoid(A[f'Claw{s}'].lerp(rig.tail[f'Claw{s}'], .36) + V(.006 * sx, 0, 0), (.036, .050, .030), 'Coat', c, 9, 6, rot=Matrix.Rotation(-.36 * sx, 3, 'Z'))
        for bone, shift in ((f'Claw{s}', .018), (f'Thumb{s}', -.005)):
            q = A[bone].lerp(rig.tail[bone], .62 if bone == f'Claw{s}' else .14) + V(shift * sx, 0, 0)
            end = rig.tail[bone] + V(shift * sx * .36, -.017, 0)
            m.tube([(q, .017, .017, {bone: 1}),
                    (q.lerp(end, .43) + V(.006 * sx, 0, 0), .012, .013, {bone: 1}),
                    (q.lerp(end, .78) + V(.005 * sx, 0, 0), .008, .009, {bone: 1})],
                   ['#e16734', 'Tooth'], 8, ref=(1, 0, 0), tip=(end, {bone: 1}))
        m.tube([(A[f'Stalk{s}'], .006, .006, {f'Stalk{s}': 1}), (rig.tail[f'Stalk{s}'], .006, .006, {f'Stalk{s}': 1})], 'Pale', 5)
        eye = rig.tail[f'Stalk{s}'] + V(0, 0, .006)
        m.ellipsoid(eye, (.013, .013, .014), 'Dark', {f'Stalk{s}': 1}, 9, 6)
        m.eye(eye + V(sx * .006, -.01, .003), (sx * .52, -1, .23), .011, {f'Stalk{s}': 1}, 'ffd657', .56)
        for j in range(4):
            x, y = .073 - .011 * j, -.013 * j
            h = .085 + .047 * math.sqrt(1. - (x / .122)**2 - (y / .09)**2)
            m.ellipsoid((x * sx, y, h), (.006, .006, .003), '#ffd985', B, 6, 4)
        for k in range(4):
            u, l = f'Up{s}{k}', f'Lo{s}{k}'
            m.tube([(A[u] + V(-.012 * sx, 0, 0), .012, .012, B),
                    (A[u].lerp(A[l], .75), .011, .013, {u: 1}),
                    (A[l], .012, .012, {u: .5, l: .5}),
                    (A[l].lerp(rig.tail[l], .22), .010, .009, {l: 1}),
                    (A[l].lerp(rig.tail[l], .68), .007, .007, {l: 1}),
                    (A[l].lerp(rig.tail[l], .81), .006, .006, {l: 1})],
                   ['Coat', '#ff8c47', 'Dark', 'Coat', 'Dark'], 7, ref=(0, 1, 0), tip=(rig.tail[l], {l: 1}))
    m.finalize(mats, rig.obj, col, sharp_angle=46)
    acts = rk.Actions()

    @acts.add('Idle', 70, loop=True)
    def idle(f):
        a = TAU * f / 70
        return {'hips.z': .003 * sin(a), 'ClawL.yaw': 8 * sin(a), 'ClawR.yaw': -8 * sin(a + 1), 'ThumbL.yaw': -14 * max(0, sin(3 * a)), 'ThumbR.yaw': 14 * max(0, sin(2 * a + 1)), 'StalkL.side': 9 * sin(2 * a), 'StalkR.side': 9 * sin(2 * a + .6)}

    def scuttle(f, n, long):       # sideways, towards +X
        a = TAU * f / n
        p = {'hips.z': .008 + .006 * sin(2 * a), 'Hips.side': 3 * sin(a), 'ArmL.pitch': -10, 'ArmR.pitch': -10}
        for s, sx in SIDES:
            for k in range(4):
                ph = (f / n + (.5 if (k + (sx > 0)) % 2 else 0)) % 1
                u = max(0, (ph - .55) / .45)
                p[f'L{s}{k}.x'] = -long * (.5 * .55 - ph + smoothstep(0, 1, u)) * -1
                p[f'L{s}{k}.z'] = .035 * sin(pi * u) ** 2
        return p
    acts.add('Walk', 16, loop=True)(lambda f: scuttle(f, 16, .13))
    acts.add('Run', 9, loop=True)(lambda f: scuttle(f, 9, .17))

    @acts.add('Look', 34, loop=True)
    def threat(f):       # come here, then
        a = TAU * f / 34
        return {'hips.z': .014, 'Hips.pitch': -16, 'ArmL.pitch': -46 + 6 * sin(a), 'ArmR.pitch': -46 - 6 * sin(a), 'ClawL.pitch': -22, 'ClawR.pitch': -22, 'ArmL.yaw': 12, 'ArmR.yaw': -12, 'ThumbL.yaw': -30 * max(0, sin(2 * a)), 'ThumbR.yaw': 30 * max(0, sin(2 * a + 2))}

    @acts.add('Attack', 20)
    def snap(f):         # the claws meet on frame 8
        reach = {'hips.y': -.07, 'Hips.pitch': 4, 'ArmL.pitch': -8, 'ArmR.pitch': -8, 'ArmL.yaw': -22, 'ArmR.yaw': 22, 'ThumbL.yaw': -34, 'ThumbR.yaw': 34}
        shut = P(reach, {'ThumbL.yaw': 10, 'ThumbR.yaw': -10, 'hips.y': -.09})
        return rk.sample([(0, threat(0), 'in'), (6, reach), (8, shut), (12, shut, 'smooth'), (20, threat(0))], f)

    @acts.add('Hit', 10)
    def hit(f): return rk.sample([(0, threat(0), 'out'), (3, {'hips.y': .05, 'hips.z': -.02, 'Hips.pitch': -10, 'ArmL.pitch': 10, 'ArmR.pitch': 10}), (10, threat(0))], f)

    @acts.add('Death', 20)
    def death(f):
        d = {'Hips.side': 178, 'hips.z': -.035, 'ArmL.pitch': 30, 'ArmR.pitch': 30}
        for s, sx in SIDES:
            for k in range(4): d |= {f'L{s}{k}.free': 1, f'L{s}{k}.x': -.075 * sx, f'L{s}{k}.z': -.02}
        return rk.sample([(0, idle(0), 'out'), (8, P(d, {'hips.z': .14, 'Hips.side': 100})), (14, d), (17, P(d, {'hips.z': -.028})), (20, d)], f)
    return rig, acts


if __name__ == '__main__':
    only = ARGS[ARGS.index('--only') + 1].split(',') if '--only' in ARGS else list(ROSTER)
    for name in only:
        fn, size, middle, scaled = ROSTER[name]
        rig, acts = fn()
        finish(name, rig, acts, scaled, size, middle)
