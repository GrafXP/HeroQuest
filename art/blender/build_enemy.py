"""
HeroQuest - "Gnarl" enemy generator for Blender 5.2 (uses rigkit.py).

A squat forest creature made of bark and moss: carved pale-wood mask, amber eyes,
twig horns and a stone-headed club. About 1.5 m tall and much wider than the hero.

Outputs
  assets/characters/gnarl/gnarl.glb   mesh + skin + clips (Y-up, faces +Z in Godot)
  art/blender/gnarl.blend             editable scene (kept if it exists, unless --write-blend)
  art/previews/gnarl/*.png            contact sheets (with --previews)

Run from the project root:
  blender --background --factory-startup --python art/blender/build_enemy.py -- --previews

Clips (30 fps, in place) and the timings Gnarl.cs relies on:
  Idle 60 loop | Walk 24 loop (1.2 m/s) | Run 16 loop (3.4 m/s)
  Alert 30     | Guard 40 loop | Attack 42: hold 10-16, smash 17-22, ground contact 22
  Hit 16       | Death 48
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import rigkit as rk  # noqa: E402
from rigkit import P, add, g, smoothstep, weapon, TAU  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
ONLY = set(ARGS[ARGS.index('--only') + 1].split(',')) if '--only' in ARGS else None
ROOT = Path(__file__).resolve().parents[2]
OUT_GLB = ROOT / 'assets' / 'characters' / 'gnarl' / 'gnarl.glb'
OUT_BLEND = ROOT / 'art' / 'blender' / 'gnarl.blend'
PREVIEWS = ROOT / 'art' / 'previews' / 'gnarl'

scene = rk.reset_scene()
col = scene.collection

# ----------------------------------------------------------------------------
# Skeleton (Godot humanoid names where they apply)
# ----------------------------------------------------------------------------
BONES = [('Root', (0, 0, 0), (0, 0, .2), None, False),
         ('Hips', (0, 0, .62), (0, 0, .76), 'Root', True),
         ('Spine', (0, 0, .76), (0, 0, .94), 'Hips', True),
         ('Chest', (0, 0, .94), (0, 0, 1.12), 'Spine', True),
         ('Neck', (0, -.03, 1.12), (0, -.06, 1.22), 'Chest', True),
         ('Head', (0, -.06, 1.22), (0, -.06, 1.5), 'Neck', True)]
for side, sx in (('Left', 1), ('Right', -1)):
    def m(p, sx=sx):
        return (p[0] * sx, p[1], p[2])
    BONES += [(f'{side}Shoulder', m((.05, 0, 1.05)), m((.25, 0, 1.07)), 'Chest', True),
              (f'{side}UpperArm', m((.27, 0, 1.07)), m((.57, 0, 1.07)), f'{side}Shoulder', True),
              (f'{side}LowerArm', m((.57, 0, 1.07)), m((.85, 0, 1.07)), f'{side}UpperArm', True),
              (f'{side}Hand', m((.85, 0, 1.07)), m((.97, 0, 1.07)), f'{side}LowerArm', True),
              (f'{side}UpperLeg', m((.15, 0, .6)), m((.155, -.015, .33)), 'Hips', True),
              (f'{side}LowerLeg', m((.155, -.015, .33)), m((.155, .01, .075)), f'{side}UpperLeg', True),
              (f'{side}Foot', m((.155, .01, .075)), m((.155, -.12, .02)), f'{side}LowerLeg', True)]
GRIP = Vector((-.91, 0, 1.07))
CLUB = .72  # grip to the centre of the stone head
BONES.append(('WeaponR', tuple(GRIP), tuple(GRIP + Vector((0, -.2, 0))), 'RightHand', True))

FEET = []
for _s, _x in (('Left', .155), ('Right', -.155)):
    FEET += [(f'{_s}Foot', (_x, .09, .004), 0), (f'{_s}Foot', (_x, -.2, .004), 0)]
BODY = [('Head', (0, -.1, 1.33), .21), ('Chest', (0, 0, 1.0), .27), ('Hips', (0, 0, .62), .22)]
for _s, _x in (('Left', 1), ('Right', -1)):
    BODY += [(f'{_s}LowerLeg', (.155 * _x, -.015, .33), .1), (f'{_s}Hand', (.91 * _x, 0, 1.07), .085),
             (f'{_s}LowerArm', (.57 * _x, 0, 1.07), .08)]

class GnarlRig(rk.Rig):
    def to_bones(self, p):
        if 'stepL' not in p:
            return super().to_bones(p)
        q, loc = super().to_bones(P(p, armR__tip=0))
        # Two-link solve in world axes. Transfer weight without rotating the planted toes.
        D, H = self.fk(q,loc)
        pairs = []
        for side,sign in (('Left',1),('Right',-1)):
            upper, lower, foot = [side+b for b in ('UpperLeg','LowerLeg','Foot')]
            u = self.head[lower]-self.head[upper]
            v = self.head[foot]-self.head[lower]
            goal = Vector(p['step'+side[0]])
            d = goal-H[upper]
            reach = u.length+v.length-.001
            pairs.append((upper,lower,foot,u,v,goal,sign,d.z+math.sqrt(max(0,reach**2-d.x**2-d.y**2))))
        loc.z += min(0, *(pair[-1] for pair in pairs))
        _, H = self.fk(q,loc)
        for upper, lower, foot, u, v, goal, sign, _ in pairs:
            d = goal-H[upper]
            axis = d.normalized()
            yaw = Matrix.Rotation(sign*.23,3,'Z').to_quaternion()
            hinge = axis.cross(yaw@Vector((0,-1,0))).normalized()
            along = (u.length_squared+d.length_squared-v.length_squared)/(2*d.length)
            knee = axis*along + hinge.cross(axis)*math.sqrt(max(0,u.length_squared-along**2))

            def align(src,dst):
                rest = rk.frame_rot(src.normalized(),src.cross(Vector((0,-1,0))).normalized())
                return (rk.frame_rot(dst.normalized(),hinge)@rest.transposed()).to_quaternion()

            thigh, shin = align(u,knee), align(v,d-knee)
            q[upper] = D['Hips'].inverted()@thigh
            q[lower] = thigh.inverted()@shin
            q[foot] = shin.inverted()@yaw
        if g(p, 'armR.tip') > 1e-4:
            self.reach_ground(q, loc, g(p, 'armR.tip'), g(p, 'armR.tipz'))
        return q, loc


rig = GnarlRig('Gnarl', BONES, col, chest='Chest', weapon='WeaponR', weapon_length=CLUB,
             foot_points=FEET, body_points=BODY)

# ----------------------------------------------------------------------------
# Materials
# ----------------------------------------------------------------------------
PALETTE = {'Bark': (.38, .23, .15), 'BarkDark': (.2, .12, .09), 'BarkLight': (.6, .43, .28),
           'Moss': (.42, .64, .22), 'MossDark': (.2, .4, .15), 'Mask': (.9, .79, .58),
           'Paint': (.83, .22, .16), 'Ink': (.08, .05, .06), 'Glow': (1, .66, .16),
           'Sprout': (.77,.83,.18), 'Fern': (.09,.32,.196), 'Slate': (.15,.184,.26),
           'Stone': (.3, .38, .48), 'Wood': (.5, .31, .17), 'Rope': (.84, .7, .42)}
MATS = rk.make_materials(PALETTE, rough={'Glow': .3, 'Stone': .7})

# ----------------------------------------------------------------------------
# Body mesh
# ----------------------------------------------------------------------------
body = rk.MeshBuilder('GnarlBody')
TRUNK_KNOTS = [('Hips', .66), ('Spine', .85), ('Chest', 1.03), ('Neck', 1.17)]


def trunk_w(p):
    return rk.chain_weights(p.z, TRUNK_KNOTS)


def bark(p, c, ang, i):
    # Bark ridges running along the limb or trunk.
    k = 1 + .045 * math.cos(9 * ang) + .02 * math.cos(23 * ang + i)
    return c + (p - c) * k


body.tube([((0, y, z), rx, ry, trunk_w) for z, rx, ry, y in
           [(.5, .17, .15, 0), (.58, .24, .2, 0), (.7, .27, .22, 0), (.84, .29, .23, .005),
            (.98, .31, .23, .01), (1.08, .3, .21, .02), (1.15, .24, .17, .02), (1.2, .12, .1, 0)]],
          'Bark', segs=20, ref=(1, 0, 0), shape=bark)
body.ellipsoid((0, -.17, .84), (.2, .08, .2), 'BarkLight', trunk_w, 14, 8)          # belly plate
body.tube([((0, .005, z), .285, .245, trunk_w) for z in (.6, .67)], 'Rope', 20, (1, 0, 0), False, False)
body.box((0, -.235, .5), (.24, .035, .22), 'MossDark', {'Hips': 1})                   # leaf flap
body.box((0, .22, .52), (.3, .035, .2), 'MossDark', {'Hips': 1})


def mantle_w(p):
    w = {'Chest': 1.0}
    for side, sx in (('LeftShoulder', 1), ('RightShoulder', -1)):
        w[side] = smoothstep(.16, .34, p.x * sx) * .6
    return w


body.ellipsoid((0, .03, 1.12), (.4, .29, .16), 'Moss', mantle_w, 20, 10, keep=lambda d: d.z > -.2,
               post=lambda p, d: p + d * rk.bumps(p, .018))
for sx in (1, -1):
    body.ellipsoid((.3 * sx, .02, 1.16), (.14, .14, .09), 'MossDark', mantle_w, 10, 6, keep=lambda d: d.z > -.1,
                   post=lambda p, d: p + d * rk.bumps(p, .012))

# Head: bark skull, carved mask, glowing eyes, scowl, horns, moss tuft
HW = {'Head': 1}


def head_w(p):
    t = smoothstep(1.17, 1.24, p.z)
    return {'Neck': 1 - t, 'Head': t}


body.ellipsoid((0, -.1, 1.33), (.21, .19, .19), 'Bark', head_w, 16, 10)
def leaf(p, direction, width, color, weight):
    # Ridged, double-sided leaf with a folded midrib.
    a, axis = Vector(p), Vector(direction)
    edge = axis.cross(Vector((0,0,1))).normalized()*width
    q = a+axis*.44
    ridge = q + edge.cross(axis).normalized()*width*.39
    for sign in (-1,1):
        points = [a, q+sign*edge, a+axis, ridge]
        for order in (points,points[::-1]):
            body.face([body.vert(v,weight) for v in order],color)


# Layered cowl, a fringe of fern fronds and a rope belt with a polished seed.
for i in range(26):
    a = i*2.4
    c, s = math.cos(a), math.sin(a)
    z = 1.15 + .023*math.sin(i*8)
    leaf((.225*c,.165*s,z),(.244*c,.213*s,-.205+.063*math.cos(i*4)),.087,
         ['Fern','Moss','MossDark'][i%3],mantle_w(Vector((.31*c,0,z))))
    leaf((.185*c,.148*s,z+.05),(.204*c,.18*s,-.149),.07,
         'Sprout' if i%3==0 else 'Moss',{'Chest':1})
    if i%2==0:
        leaf((.217*c,.18*s,.639),(.096*c,.107*s,-.24),.077,'Fern',{'Hips':1})
for z in (.60,.66):
    body.tube([((0,.005,h),.29,.25,trunk_w) for h in (z,z+.016)],'Wood',24,cap0=False,cap1=False)
body.ellipsoid((0,-.245,.64),(.074,.028,.087),'Rope',trunk_w,8,5)
body.ellipsoid((0,-.266,.64),(.05,.02,.063),'Paint',trunk_w,8,5)

# A carved heartwood face with concentric eye sockets and forked antlers.
body.ellipsoid((0,-.236,1.322),(.203,.1,.188),'BarkDark',HW,14,9)
for sx in (1,-1):
    rot = Matrix.Rotation(-sx*.39,3,'Y')
    for y,rx,rz,mat in ((-.293,.114,.123,'Mask'),(-.323,.087,.075,'Wood'),
                        (-.336,.077,.062,'Ink'),(-.351,.046,.032,'Glow')):
        body.ellipsoid((.088*sx,y,1.352),(rx,.026,rz),mat,HW,12,7,rot=rot)
    body.ellipsoid((.081*sx,-.377,1.35),(.009,.006,.024),'Ink',HW,8,5)
    body.spike((.052*sx,-.361,1.385),(.033,0,.022*sx),(0,.015,0),
               (.243*sx,-.306,1.508),'Mask',HW)
    body.spike((.107*sx,-.32,1.303),(.047,0,0),(0,.018,0),
               (.067*sx,-.313,1.173),'Mask',HW)
    body.spike((.137*sx,-.345,1.314),(.021,0,0),(0,.008,0),
               (.086*sx,-.34,1.233),'Paint',HW)
    def horn(points):
        body.tube([((sx*x,y,z),r,r,HW) for x,y,z,r in points],['Bark','Wood','Rope','Mask'],8,(0,1,0))
    horn([(.127,-.084,1.443,.062),(.211,-.039,1.548,.053),(.315,-.056,1.627,.037),
          (.33,-.103,1.703,.024),(.315,-.134,1.756,.002)])
    horn([(.236,-.043,1.567,.026),(.218,-.045,1.657,.019),(.24,-.093,1.723,.003)])
    leaf((.162*sx,-.086,1.437),(.206*sx,-.04,.021),.07,'Sprout',HW)
    leaf((.163*sx,-.091,1.42),(.153*sx,-.081,-.109),.056,'Fern',HW)
body.spike((0,-.343,1.4),(.044,0,0),(0,.037,0),(0,-.395,1.23),'Rope',HW)
body.ellipsoid((0,-.33,1.458),(.032,.019,.061),'Paint',HW,6,4)
for i in range(11):
    a=i*2.4
    leaf((.061*math.cos(a),-.074,1.46),(.159*math.cos(a),.157*math.sin(a),.125+.061*math.cos(i)),
         .058,'Moss' if i%2 else 'Sprout',HW)
for x,y,z,r in ((.286,.049,1.351,.084),(.37,-.006,1.314,.061),(-.142,.122,1.514,.05)):
    w = {'LeftShoulder':1} if x>0 else HW
    body.tube([((x,y,z-.17),.029,.029,w),((x,y,z),.018,.018,w)],'Mask',8)
    body.ellipsoid((x,y,z),(r,r,.71*r),'Paint',w,12,6,keep=lambda d:d.z>-.41)
    for i in range(4):
        body.ellipsoid((x+r*.64*math.cos(i*1.7),y+r*.64*math.sin(i*1.7),z+.49*r),
                       (.017,.017,.012),'Mask',w,6,4)

# Arms, hands, legs, root feet
for side, sx in (('Left', 1), ('Right', -1)):
    SH, UA, LA, HN = (side + b for b in ('Shoulder', 'UpperArm', 'LowerArm', 'Hand'))
    rings = [(.2, .1, {SH: .5, UA: .5}), (.3, .098, {UA: 1}), (.45, .088, {UA: 1}), (.54, .08, {UA: .8, LA: .2}),
             (.57, .078, {UA: .5, LA: .5}), (.6, .082, {UA: .2, LA: .8}), (.72, .085, {LA: 1}),
             (.82, .072, {LA: 1}), (.86, .066, {LA: .7, HN: .3})]
    body.tube([((sx * x, 0, 1.07), r, r * .95, w) for x, r, w in rings],
              ['Bark', 'Bark', 'Bark', 'Bark', 'Bark', 'MossDark', 'MossDark', 'Bark'], 12, (0, 0, 1), shape=bark)
    body.ellipsoid((sx * .27, 0, 1.07), (.11, .11, .11), 'Bark', {UA: .8, SH: .2}, 12, 8)
    body.ellipsoid((sx * .915, -.01, 1.06), (.085, .08, .075), 'BarkLight', {HN: 1}, 12, 8)
    for dy in (-.045, 0, .045):
        body.ellipsoid((sx * .985, dy - .01, 1.03), (.035, .028, .03), 'BarkLight', {HN: 1}, 8, 5)
    body.ellipsoid((sx * .9, -.075, 1.09), (.035, .03, .028), 'BarkLight', {HN: 1}, 8, 5)

    for d in (.58,.762,.81):
        body.tube([((sx*(d+u),0,1.07),r,r,{LA:1}) for u,r in ((0,.091),(.015,.104),(.034,.092))],
                  'Rope' if d!=.762 else 'Paint',10)
    for i in range(7):
        a=i*TAU/7
        radial=Vector((0,math.cos(a),math.sin(a)))
        p=Vector((sx*.704,0,1.07))+radial*.081
        body.spike(p,(sx*.071,0,0),(0,-.041*radial.z,.041*radial.y),
                   p+radial*.058+Vector((-.081*sx,0,0)),'BarkLight' if i%2 else 'Wood',{LA:1})

    UL, LL, FT = (side + b for b in ('UpperLeg', 'LowerLeg', 'Foot'))
    x = .155 * sx
    rings = [(.66, .12, {UL: .7, 'Hips': .3}), (.55, .125, {UL: 1}), (.42, .11, {UL: .9, LL: .1}),
             (.33, .1, {UL: .5, LL: .5}), (.26, .105, {UL: .1, LL: .9}), (.15, .088, {LL: 1}),
             (.075, .078, {LL: .6, FT: .4})]
    body.tube([((x, -.01 if z < .4 else 0, z), r, r * .95, w) for z, r, w in rings], 'Bark', 12, (1, 0, 0),
              shape=bark)
    body.ellipsoid((x, -.05, .055), (.115, .165, .058), 'BarkDark', {FT: 1}, 12, 8,
                   post=lambda p, d: Vector((p.x, p.y, max(p.z, .004))))
    for z in (.132,.214):
        body.tube([((x,-.009,h),.11,.105,{LL:1}) for h in (z,z+.028)],'Wood',12)
    body.ellipsoid((x,-.105,.276),(.078,.046,.098),'BarkLight',{LL:1},8,5)
    for dx in (-.06, 0, .06):
        base = Vector((x + dx, -.19, .03))
        body.spike(base, (.025, 0, 0), (0, 0, .02), base + Vector((dx * .4, -.09, -.02)), 'Rope', {FT: 1})

# Club: wooden haft, rope grip, mossy stone head with spikes
club = rk.MeshBuilder('GnarlClub')
CW = {'WeaponR': 1}
club.tube([(GRIP + Vector((0, .13, 0)), .03, .03, CW), (GRIP + Vector((0, -.58, 0)), .042, .042, CW)], 'Wood', 10)
for d in (-.06, .0, .06):
    club.tube([(GRIP + Vector((0, d - .015, 0)), .037, .037, CW), (GRIP + Vector((0, d + .015, 0)), .037, .037, CW)],
              'Rope', 10, cap0=False, cap1=False)
HEAD = GRIP + Vector((0, -CLUB, 0))
# Octagonal basalt maul. Bands wrap a glowing core and carved amber facets.
profile = [(.244,.063),(.207,.127),(.176,.143),(.153,.161),(.133,.166),
           (.038,.168),(.027,.153),(-.027,.153),(-.038,.168),(-.131,.168),
           (-.146,.18),(-.172,.175),(-.202,.12),(-.216,.107)]
club.tube([(HEAD+Vector((0,y,0)),r,r,CW) for y,r in profile],
          ['BarkDark','Wood','Rope','Paint','Stone','Slate','Glow','Slate','Stone','Paint','Rope','Slate','Stone'],8)
for i in range(8):
    a = i*math.pi/4
    d = Vector((math.cos(a),0,math.sin(a)))
    side = Vector((-d.z,0,d.x))
    for sign in (1,-1):
        p = HEAD+d*.154+Vector((0,.082*sign,0))
        club.spike(p,side*.043,(0,.034,0),p+d*.052,'Slate',CW)
for j in range(5):
    y = -.31-j*.031
    club.tube([(GRIP+Vector((0,y+dy,0)),.043,.043,CW) for dy in (0,.021)],'Rope',10)
club.ellipsoid(GRIP+Vector((0,.126,0)),(.052,.063,.052),'Paint',CW,8,5)

body.finalize(MATS, rig.obj, col)
club.finalize(MATS, rig.obj, col)

# ----------------------------------------------------------------------------
# Animation
# ----------------------------------------------------------------------------
actions = rk.Actions()

# Hunched, wide-legged, club hanging forward and down.
STAND = P({
    'hips.ground': 1, 'spine.pitch': 12, 'chest.pitch': 9, 'neck.pitch': -14, 'head.pitch': -9,
    'shL.up': -3, 'shR.up': -3,
    'armL.twist': 12, 'armL.down': 72, 'armL.fwd': 14, 'armL.elbow': 28,
    'armR.twist': -6, 'armR.down': 70, 'armR.fwd': 16, 'armR.elbow': 26,
    'legL.out': 12, 'legL.fwd': 8, 'legL.knee': 22, 'legL.turn': 14,
    'legR.out': 12, 'legR.fwd': 2, 'legR.knee': 18, 'legR.turn': 16,
}, weapon(-24, -30, 10))
# Combat crouch: club up across the chest, ready to swing.
READY = P(STAND, {
    'spine.pitch': 16, 'chest.pitch': 8, 'head.pitch': -14, 'hips.yaw': -8, 'chest.yaw': 6,
    'legL.fwd': 18, 'legL.knee': 36, 'legR.fwd': -8, 'legR.knee': 30, 'legL.out': 15, 'legR.out': 15,
    'armR.down': 62, 'armR.fwd': 34, 'armR.elbow': 70, 'armR.twist': -10,
    'armL.down': 60, 'armL.fwd': 30, 'armL.elbow': 40,
}, weapon(-35, 35, 20))


@actions.add('Idle', 60, loop=True)
def idle(f):
    a = TAU * f / 60
    s = math.sin(a)
    return add(P(STAND), {'hips.x': .023*math.sin(a-.2), 'chest.yaw': -5*math.sin(a-.36),
                          'armR.fwd': 7*math.sin(a-.57), 'armR.byaw': 5*math.sin(a-.9),
                          'chest.pitch': -4 * s, 'shL.up': 3 * s, 'shR.up': 3 * s, 'spine.pitch': 1.5 * s,
                          'head.yaw': 12 * math.sin(a + .8), 'head.side': 4 * math.sin(a),
                          'armR.bpitch': 3 * math.sin(a - .5), 'armL.elbow': 3 * s})


def gait(f, run):
    frames, speed, support = (16,3.4,.301) if run else (24,1.2,.54)
    a = TAU*f/frames
    sway, drive = math.sin(a+.35), math.cos(a-.23)
    load = math.cos(2*a-1.47)
    p = P(STAND, {'hips.ground': 0, 'hips.x': .042*sway,
                  'hips.z': -.081-(.046 if run else .022)*load,
                  'hips.yaw': -9*math.cos(a), 'chest.yaw': 10*drive, 'spine.yaw': 6*drive,
                  'spine.side': -6*sway, 'head.side': 5*sway, 'head.yaw': -6*drive,
                  'chest.pitch': 10+2*load, 'spine.pitch': (20 if run else 9)+4*load,
                  'neck.pitch': -17 if run else -11, 'head.pitch': -10-5*load,
                  'armL.fwd': 11-(35 if run else 20)*drive, 'armL.elbow': 49-15*drive,
                  'shL.fwd': -7*drive, 'shR.fwd': 8*drive, 'shR.up': 6+4*math.sin(a-.55),
                  'armR.fwd': 20+14*drive, 'armR.down': 49, 'armR.elbow': 69+7*drive,
                  'armR.twist': -13},
          weapon(-59+12*math.sin(a-.73), (53 if run else 12)+10*math.cos(a-.86), 25))
    for s,sign in (('L',1),('R',-1)):
        phase = (f/frames + (0 if sign==1 else .5))%1
        u = max(0,(phase-support)/(1-support))
        offset = speed*frames/30*(.5*support-phase+smoothstep(0,1,u))
        lift = math.sin(math.pi*u)**2
        p['step'+s] = (sign*(.193+.035*lift),-offset,.075+(.205 if run else .094)*lift)
    return p


@actions.add('Walk', 24, loop=True)
def walk(f):
    return gait(f,False)


@actions.add('Run', 16, loop=True)
def run(f):
    return gait(f,True)


@actions.add('Alert', 30)
def alert(f):
    roar = P(READY, {'spine.pitch': -6, 'chest.pitch': -12, 'neck.pitch': -10, 'head.pitch': -26,
                     'armL.down': 25, 'armL.fwd': 25, 'armL.elbow': 30, 'armL.sweep': 25,
                     'armR.down': 30, 'armR.fwd': 40, 'armR.elbow': 60, 'legL.knee': 26, 'legR.knee': 22},
                weapon(-10, 75, 0))
    return rk.sample([(0, idle(0), 'out'), (5, P(STAND, {'spine.pitch': 33, 'head.pitch': 4, 'hips.x': -.05,
                          'legL.knee': 51, 'legR.knee': 48,'chest.yaw': -17, 'shR.up': -12}), 'in'),
                      (10, roar, 'out'), (14, P(roar, head__yaw=-14, chest__yaw=16)),
                      (18, P(roar, head__yaw=10, shL__up=13, armR__bpitch=92)),
                      (22, P(roar, head__yaw=0)), (30, READY)], f)


def brace(p, drop, left=.13, right=-.135, lift=0):
    """Wide stagger. Solve the club contact after grounding the pelvis."""
    return P(p, hips__ground=0, hips__z=-drop, stepL=(.221, -left, .075+lift),
             stepR=(-.235, -right, .075))


@actions.add('Guard', 40, loop=True)
def guard(f):
    a = TAU*f/40
    s, c = math.sin(a), math.cos(a)
    p = add(P(READY), {'hips.x': -.024+.034*s, 'spine.side': -4*s, 'chest.yaw': 4*c,
                        'head.yaw': -3*c, 'shR.up': 4*c, 'shL.up': -3*c, 'armL.elbow': 7*s,
                        'armR.bpitch': 6*math.cos(a-.7), 'armR.elbow': 4*math.sin(a-.4)})
    return brace(p, .085-.012*c)


@actions.add('Attack', 42)
def attack(f):
    # Big readable telegraph: club high behind the head, a held beat, then a smash
    # that plants the stone head in the ground in front of the Gnarl on frame 22.
    wind = P(READY, {'spine.pitch': -10, 'chest.pitch': -10, 'head.pitch': -6, 'hips.yaw': -14, 'chest.yaw': -4,
                     'armR.twist': -8, 'armR.down': 85, 'armR.fwd': 165, 'armR.elbow': 70, 'shR.up': 18,
                     'armL.down': 55, 'armL.fwd': 60, 'armL.elbow': 30,
                     'legL.fwd': 26, 'legL.knee': 24, 'legR.fwd': -14, 'legR.knee': 18}, weapon(-6, 150, 0))
    swing = P(READY, {'spine.pitch': 22, 'chest.pitch': 12, 'head.pitch': -12, 'hips.yaw': 4,
                      'armR.twist': -6, 'armR.down': 85, 'armR.fwd': 100, 'armR.elbow': 25, 'shR.up': 8,
                      'armL.down': 62, 'armL.fwd': 10, 'armL.elbow': 40,
                      'legL.fwd': 32, 'legL.knee': 44, 'legR.fwd': -22, 'legR.knee': 26}, weapon(-6, 30, 0))
    smash = P(swing, {'spine.pitch': 34, 'chest.pitch': 13, 'head.pitch': -6, 'armR.fwd': 72,
                      'armR.elbow': 12, 'shR.fwd': 14}, weapon(-9, 34, 0))
    coil = P(READY, hips__x=-.056, chest__yaw=-24, legR__knee=54, legL__knee=43,
             spine__pitch=22, armR__down=34, armR__bpitch=8, armL__fwd=49)
    crest = P(wind, armR__fwd=158, spine__pitch=-10, chest__yaw=-11, hips__x=-.064,
              armR__bpitch=163, head__pitch=19, head__yaw=18)
    release = P(crest, hips__yaw=6, spine__pitch=4, hips__x=.018, armR__fwd=151,
                armR__bpitch=137, armL__fwd=25, shL__fwd=-3)
    heave = P(READY, armR__fwd=33, armR__elbow=24, armR__bpitch=-16, chest__yaw=-15,
              head__pitch=-24, legL__knee=49, spine__pitch=26)
    # Haul the maul up with the legs, load the rear boot, then stamp the
    # front foot as the shoulders catch up. The off arm swings back as ballast.
    p = rk.sample([(0, P(READY, hips__z=-.073)),
                   (5, P(coil, hips__z=-.131, spine__side=-8, shL__up=8)),
                   (10, P(wind, hips__z=-.048, armL__fwd=71, hips__x=-.056)),
                   (14, P(crest, hips__z=-.038, armR__bpitch=148, shR__up=22)),
                   (16, P(crest, hips__z=-.062, hips__yaw=-6, chest__yaw=-17, armR__bpitch=155)),
                   (18, P(release, hips__z=-.083)),
                   (20, P(swing, hips__z=-.115, hips__x=.038, hips__y=-.058,
                          armR__bpitch=57, shR__fwd=12, armL__fwd=-9)),
                   (21, P(swing, hips__z=-.15, hips__x=.042, hips__y=-.078, armR__fwd=79,
                          armR__bpitch=42, armL__fwd=-31, shR__fwd=15, spine__pitch=31)),
                   (22, P(smash, hips__z=-.176, hips__x=.052, hips__y=-.082,
                          armL__fwd=-41, shL__up=7, armR__bpitch=49), 'out'),
                   (24, P(smash, spine__pitch=39, head__pitch=8, shL__up=14, armL__fwd=-53,
                          hips__z=-.196, hips__x=.071, hips__y=-.088, chest__yaw=8, armR__elbow=21)),
                   (29, P(smash, spine__pitch=34, head__pitch=-23, hips__z=-.163, armL__fwd=-17,
                          hips__x=.026, hips__y=-.072)),
                   (35, P(heave, hips__z=-.125, hips__x=-.052, armR__bpitch=1)),
                   (39, P(READY, spine__pitch=10, armR__bpitch=44, hips__z=-.069)),
                   (42, P(READY, hips__z=-.073))], f)
    travel = .39*smoothstep(14, 22, f)
    step = smoothstep(10, 20, f)
    reset = smoothstep(30, 40, f)
    left = .13+.51*step-travel-.12*reset
    right = -.135-travel+.29*smoothstep(16, 22, f)+.10*smoothstep(34, 41, f)
    lift = .205*math.sin(math.pi*step)+.074*math.sin(math.pi*reset)
    p = brace(p, -p['hips.z'], left, right, lift)
    heel = .082*math.sin(math.pi*smoothstep(16, 22, f))+.063*math.sin(math.pi*smoothstep(34, 41, f))
    p['stepR'] = (-.235, -right, .075+heel)
    p['armR.tip'] = smoothstep(21, 22, f)*(1-smoothstep(34, 37, f))
    p['armR.tipz'] = .175+.15*smoothstep(29,36,f)
    return p


@actions.add('Hit', 16)
def hit(f):
    recoil = P(READY, {'spine.pitch': -10, 'chest.pitch': -12, 'head.pitch': -24, 'head.yaw': 16, 'hips.y': .05,
                       'armL.down': 40, 'armL.fwd': 10, 'armR.down': 45, 'armR.fwd': 10, 'legL.knee': 40},
                  weapon(-60, 20, 0))
    p = rk.sample([(0, P(READY, hips__z=-.073), 'out'),
                   (2, P(recoil, chest__yaw=11, shL__up=12, hips__z=-.046, head__pitch=-7)),
                   (5, P(recoil, chest__yaw=21, head__pitch=-24, armR__bpitch=-3, hips__x=-.068, hips__z=-.091)),
                   (9, P(READY, spine__pitch=33, spine__side=-9, armR__bpitch=31, armR__fwd=44, armL__elbow=65,
                         hips__z=-.154, hips__x=-.046, head__pitch=6)),
                   (13, P(READY, hips__z=-.097, head__pitch=-23, armR__bpitch=18)),
                   (16, P(READY, hips__z=-.073))], f)
    step = smoothstep(1, 6, f)-smoothstep(10, 16, f)
    p = brace(p, -p['hips.z'])
    p['stepR'] = (-.235, .135+.124*step, .075+.105*math.sin(math.pi*step))
    return p


@actions.add('Death', 48)
def death(f):
    reel = P(READY, {'spine.pitch': -16, 'chest.pitch': -14, 'head.pitch': -30, 'head.yaw': 20, 'hips.y': .08,
                     'armL.down': 30, 'armL.fwd': 20, 'armR.down': 35, 'armR.fwd': 0, 'legL.knee': 30},
                weapon(-80, 0, 0))
    buckle = P(reel, {'hips.body': 1, 'hips.pitch': -20, 'spine.pitch': 10, 'head.pitch': 10,
                      'legL.fwd': 40, 'legL.knee': 90, 'legR.fwd': 30, 'legR.knee': 95, 'legL.lock': .5, 'legR.lock': .5})
    lying = P(STAND, {'hips.body': 1, 'hips.pitch': -86, 'spine.pitch': 4, 'chest.pitch': 2, 'head.pitch': -15,
                      'head.yaw': 30, 'legL.fwd': 20, 'legL.knee': 40, 'legR.fwd': 6, 'legR.knee': 20,
                      'legL.lock': 0, 'legR.lock': 0, 'legL.ankle': 30, 'legR.ankle': 25,
                      'armL.down': 10, 'armL.fwd': 0, 'armL.elbow': 20, 'armR.down': 15, 'armR.fwd': -5,
                      'armR.elbow': 15}, weapon(-95, -10, 0, aim=.6))
    return rk.sample([(0, READY, 'out'), (4, reel), (10, P(reel, hips__side=-12, chest__yaw=24)),
                      (16, buckle, 'in'), (22, lying, 'out'),
                      (26, P(lying, hips__pitch=-78, head__pitch=-25, legL__knee=68, armL__elbow=49)),
                      (30, P(lying, head__yaw=19)), (37, lying), (48, lying)], f)


print('Baking Gnarl')
baked = rk.bake(rig, actions)
print('Exporting', OUT_GLB)
rk.export_glb(OUT_GLB, rig, baked['Idle'])
if OUT_BLEND.exists() and '--write-blend' not in ARGS:
    print(f'Kept existing {OUT_BLEND.name} (pass --write-blend to overwrite it)')
else:
    import bpy
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND), compress=True)
    print('Saved', OUT_BLEND)
if '--previews' in ARGS:
    print('Rendering previews')
    # Leave room for the outstretched maul and the full overhead arc.
    rk.render_previews(rig, actions, baked, PREVIEWS, only=ONLY, ortho=3.6, center_z=1.08)
print('Done')
