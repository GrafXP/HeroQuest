# Part of build_foes.py: everything on many legs. K is the scale, all measures are for K = 1.


class Crawl:
    def __init__(self, name, K, high, pairs, fore=.0, hips=(.16, .0), knee=.55, bend=1., arms=None, neck=None, back=None):
        """pairs: [(x, y) of the feet]; hips: (x, spread in y) where the legs begin; knee: height above the body.
        arms: (root, elbow, claw, tip) of the left arm; neck: joints of a long neck."""
        self.name, self.K, self.high = name, K, high
        self.col = rk.reset_scene().collection
        S = lambda v: V(*v) * K
        o = V(0, 0, high) * K
        bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', o, o + V(0, 0, .1 * K), 'Root', True)]
        if back: bones.append(('Back', S(back[0]), S(back[1]), 'Hips', True))
        chain = neck or [(0, -.2, high), (0, -.35, high)]
        last = 'Hips'
        for i in range(len(chain) - 1):
            bone = 'Head' if i == len(chain) - 2 else f'Neck{i + 1}'
            bones.append((bone, S(chain[i]), S(chain[i + 1]), last, True))
            last = bone
        ik, self.legs = {}, []
        n = len(pairs)
        for s, sx in SIDES:
            for k, (x, y) in enumerate(pairs):
                a = V(sx * hips[0], hips[1] * (k - (n - 1) / 2), high) * K
                tip = V(sx * x, y, 0) * K
                mid = a.lerp(tip, .45) + V(sx * .05, 0, knee) * K
                bones += [(f'Up{s}{k}', a, mid, 'Hips', True), (f'Lo{s}{k}', mid, tip, f'Up{s}{k}', True)]
                ik[f'L{s}{k}'] = (f'Up{s}{k}', f'Lo{s}{k}', None, (.35 * sx * bend, 0, 1))
                self.legs.append((s, sx, k))
            if arms:
                a, b, c, d = (V(q[0] * sx, q[1], q[2]) * K for q in arms)
                bones += [(f'Arm{s}', a, b, 'Hips', True), (f'Claw{s}', b, c, f'Arm{s}', True), (f'Thumb{s}', c, d, f'Claw{s}', True)]
        if name in ('spiderling', 'weaver', 'weft'):
            for s, sx in SIDES:
                bones.append((f'Palp{s}', S((.05*sx,-.34,.48)), S((.075*sx,-.45,.42)), 'Head', True))
        if name == 'barrowback':
            bones.append(('Crown', S((-.24,.22,1.39)), S((-.21,.22,1.96)), 'Back', True))
        if name == 'harbour':
            bones.append(('Sail', S((.1,.52,1.92)), S((.1,.52,1.4)), 'Back', True))
        self.rig = FoeRig(name.capitalize(), bones, self.col, ik)
        self.m = Skin(name.capitalize() + 'Body')
        self.h, self.t = self.rig.head, self.rig.tail
        self.acts = rk.Actions()

    def leg(self, s, k, r, mat, tip='Dark', spines=None, body='Hips'):
        m, a, b, c = self.m, self.h[f'Up{s}{k}'], self.h[f'Lo{s}{k}'], self.t[f'Lo{s}{k}']
        U, L, r = {f'Up{s}{k}': 1}, {f'Lo{s}{k}': 1}, r * self.K
        joint = {f'Up{s}{k}': .5, f'Lo{s}{k}': .5}
        m.tube([(a.lerp(b,-.14), 1.26*r, 1.26*r, {body:1}), (a.lerp(b,.32), 1.24*r, 1.18*r, U),
                (a.lerp(b,.76), .86*r, .91*r, U), (b, .82*r, .82*r, joint)], mat, 10, ref=(0,1,0))
        m.ellipsoid(b, (1.13*r, 1.13*r, 1.13*r), tip, joint, 8, 5)
        m.tube([(b, .82*r, .82*r, joint), (b.lerp(c,.16), 1.1*r, 1.06*r, L),
                (b.lerp(c,.39), .87*r, .83*r, L), (b.lerp(c,.48), .8*r, .77*r, L),
                (b.lerp(c,.79), .42*r, .42*r, L)], [mat, mat, 'Pale', tip], 10, tip=(c, L), ref=(0,1,0))
        if self.name not in ('spiderling', 'spouter'):
            band(m, a.lerp(b,.66), b-a, 1.09*r, .8*r, 'Pale', U, tip, 10)
        if spines:
            for i in range(4):
                q = a.lerp(b, .25 + .22 * i) if i < 2 else b.lerp(c, .12 + .2 * (i - 2))
                m.spike(q, (r * .3, 0, 0), (0, r * .3, 0), q + V(0, 0, r * 2.6), spines, U if i < 2 else L)

    def done(self, colors, sharp=40):
        self.m.finalize(palette(**colors), self.rig.obj, self.col, sharp_angle=sharp)

    def gait(self, name, speed, n, support=.55, lift=.12, base=None, sway=2.):
        K = self.K

        @self.acts.add(name, n, loop=True)
        def go(f):
            a = TAU * f / n
            p = add(P(base or {}), {'hips.z': .02*K*sin(2*a), 'hips.x': .019*K*cos(a-.4),
                    'Hips.side': sway*sin(a), 'Hips.pitch': 1.8*sin(2*a-.4), 'Hips.yaw': sway*.7*cos(a),
                    'Back.side': -sway*sin(a-.4), 'Back.pitch': -2.5*sin(2*a-1.2), 'Back.yaw': -sway*cos(a-.6),
                    'Head.yaw': -sway*cos(a), 'Head.pitch': -1.8*sin(2*a-.2)})
            length = speed*n/30
            contact = min(support, .73*K/length)
            for s, sx, k in self.legs:
                leg = f'L{s}{k}'
                phase = f/n + (.5 if (k + (sx > 0)) % 2 else 0) + .07*k
                stride(p, leg, phase, contact, length, lift*K)
                p[leg+'.x'] = sx * .46 * p[leg+'.z']
                if k == 0 and f'Claw{s}' in self.h:
                    add(p, {f'Arm{s}.sweep': sx*6*sin(a+sx), f'Claw{s}.pitch': 6*sin(2*a+sx-.8),
                            f'Thumb{s}.yaw': -sx*(9 + 8*cos(a+sx))})
            return p
        return go

    def curl(self, tight=1.):
        """All legs folded in over the body."""
        p = {}
        for s, sx, k in self.legs:
            f = self.t[f'Lo{s}{k}']
            p |= {f'L{s}{k}.free': 1, f'L{s}{k}.x': -(f.x - .1 * sx * self.K) * .82 * tight, f'L{s}{k}.y': -f.y * .6 * tight, f'L{s}{k}.z': (self.high * .55) * self.K * tight}
        return p


# ---- spiders -----------------------------------------------------------------------------
def spider(name, K, colors, eyes, belly=1., spines=None, crown=0, clips=None):
    high = .52
    c = Crawl(name, K, high, [(.72, -.72), (.98, -.26), (.96, .28), (.7, .8)], hips=(.15, .1), knee=.52, back=((0, .16, high + .04), (0, .62, high + .16)), neck=[(0, -.2, high), (0, -.36, high - .02)])
    m = c.m
    S = lambda *v: V(*v) * K
    H, B, A = {'Head': 1}, {'Hips': 1}, {'Back': 1}
    m.ellipsoid(S(0, -.02, high), S(.2, .25, .13), 'Coat', B, 12, 8, post=lump(.012 * K, 1, 1 / K))
    m.ellipsoid(S(0, -.26, high + .01), S(.14, .13, .11), 'Coat', H, 11, 8)
    # The abdomen with its painted back.
    x = .3 * belly
    mark = m.banded([(S(0, .14, high + .03), .07 * K, .08 * K, {'Hips': .5, 'Back': .5}), (S(0, .26, high + .1), x * .72 * K, x * .78 * K, A), (S(0, .46, high + .18), x * K, x * 1.05 * K, A), (S(0, .7, high + .19), x * .9 * K, x * .92 * K, A),
              (S(0, .9, high + .13), x * .5 * K, x * .5 * K, A), (S(0, 1., high + .08), x * .14 * K, x * .14 * K, A)], 32, lambda i, a: 'Mark' if cos(a) > (.67 if i==2 else .87) and i in (1, 2, 3) else 'Dark' if cos(a) < -.5 else 'Pale' if .3 < cos(a) < .55 and i in (2, 3) else 'Coat')
    for sx in (-1,1):
        for i in range(5):
            t = 1.4 + .47*i
            mark(t, sx*(.93+.12*sin(i*2.6)), .042*K, .029*K, 'Mark')
            mark(t, sx*(.31-.025*i), .032*K, .053*K, 'Dark')
    m.spike(S(0, .97, high + .07), S(.04, 0, 0), S(0, 0, .04), S(0, 1.1, high - .02), 'Dark', A)
    for i, (ex, ey, ez, r) in enumerate(((.045, -.365, .05, .03), (.09, -.33, .07, .024), (.035, -.35, .1, .018), (.115, -.28, .09, .016))[:eyes]):
        for sx in (-1, 1):
            q = S(ex*sx, ey, high+ez)
            jewel(m, q, r*1.29*K, 'Dark', 'Glow', H)
            pupil(m, q + S(0,-r*.49,0), .35*r*K, H, aspect=1.35)
    for s, sx in SIDES:
        a, b, d = S(.05 * sx, -.34, high - .04), S(.075 * sx, -.45, high - .1), S(.03 * sx, -.44, high - .26)
        W = {f'Palp{s}':1}
        m.tube([(a, .038*K, .038*K, H), (a.lerp(b,.58),.047*K,.042*K,W), (b,.034*K,.034*K,W)], 'Dark', 12)
        fang(m, b, b+S(.008*sx,-.025,-.088), d, .029*K, 'Fang', W)
        fang(m, a+S(.04*sx,.02,.015), b+S(.065*sx,.018,.048), b+S(.044*sx,-.045,-.045), .028*K, 'Coat', W, 'Mark')
        for k in range(4): c.leg(s, k, .038, 'Coat', 'Dark', spines)
        for k in range(crown):
            q = S(sx * (.05 + .07 * k), -.1 + .06 * k, high + .11)
            blade(m, q, q + S(sx * (.1 + .08 * k), .08, .34 - .06 * k), .03 * K, .02 * K, 'Mark', B)
    if spines:
        for k in range(26):
            a, t = k * 2.4, (k + .5) / 26
            d = V(cos(a) * .8, 0, abs(sin(a)) + .2).normalized()
            q = S(0, .3 + .5 * t, high + .17) + d * x * .95 * K
            m.spike(q, S(.012, 0, 0), S(0, .012, 0), q + d * .1 * K + S(0, .05, 0), spines, A)
    c.done(colors)
    acts = c.acts
    slow = math.sqrt(K)
    n = round(60 * slow)

    @acts.add('Idle', n, loop=True)
    def idle(f):
        a = TAU * f / n
        p = {'hips.z': .015 * K * sin(a), 'Back.pitch': 3 * sin(a - .6), 'Head.yaw': 9 * sin(a), 'Hips.yaw': 2 * sin(a)}
        return add(p, {'LL0.z': .05 * K * max(0, sin(3 * a)) ** 3, 'LR0.z': .05 * K * max(0, sin(2 * a + 2)) ** 3})
    c.idle = idle
    c.gait('Walk', 1.3 * slow, round(24 * slow))
    c.gait('Run', 4.6 if name == 'spiderling' else 3.8 * slow, max(8, round(12 * slow)), .5, .16)
    rear = {'hips.z': .12 * K, 'hips.y': .12 * K, 'Hips.pitch': -34, 'Back.pitch': 22, 'Head.pitch': -8}
    for s, sx in SIDES:
        rear |= {f'L{s}0.free': 1, f'L{s}0.y': -.16 * K, f'L{s}0.z': .85 * K, f'L{s}0.x': .0, f'L{s}1.free': .8, f'L{s}1.z': .5 * K, f'L{s}1.y': -.25 * K}
    c.rear = rear
    e = round(28 * slow)
    acts.add('Alert', e)(lambda f: add(rk.sample([(0, idle(0), 'out'), (e * .35, rear), (e * .75, rear), (e, idle(0))], f), {'LL0.y': .06 * K * sin(f * 1.3) * smoothstep(e * .3, e * .4, f) * (1 - smoothstep(e * .7, e * .8, f)), 'LR0.y': -.06 * K * sin(f * 1.3) * smoothstep(e * .3, e * .4, f) * (1 - smoothstep(e * .7, e * .8, f))}))
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'hips.y': .14 * K, 'hips.z': -.12 * K, 'Hips.pitch': -12, 'Back.pitch': -14, 'Head.pitch': 14}), (12, idle(0))], f))
    d = round(34 * slow)
    dead = P(c.curl(), {'Hips.side': 180, 'hips.z': -(high - .27 * belly) * K, 'Back.pitch': -20})
    acts.add('Death', d)(lambda f: rk.sample([(0, idle(0), 'out'), (d * .15, rear), (d * .45, P(dead, {'hips.z': .1 * K, 'Hips.side': 120}), 'in'), (d * .65, dead), (d * .8, P(dead, c.curl(1.08))), (d, dead)], f))
    snap = {'hips.y': -.34 * K, 'hips.z': -.1 * K, 'Hips.pitch': 16, 'Head.pitch': 24, 'Back.pitch': -14}
    b_ = round(26 * slow)
    acts.add('Bite', b_)(lambda f: rk.sample([(0, idle(0), 'out'), (b_ * .42, P(rear, {'Hips.pitch': -18, 'hips.y': .1 * K})), (b_ * .54, snap, 'out'), (b_ * .7, snap), (b_, idle(0))], f))
    if clips: clips(c, idle, rear)
    return c.rig, acts


WEAVER = dict(Coat='5a4a58', Pale='8f7c86', Dark='2c2432', Mark='b9d64a', Glow='c8ff5a', Fang='e8dcc0', Silk='e6e6dc')


@foe(1.1, .22)
def spiderling():
    return spider('spiderling', .42, WEAVER | dict(Coat='6b5a52', Mark='d98f3a', Glow='ffcf5a'), 2, belly=1.15)


def weaver_clips(c, idle, rear):
    K, acts = c.K, c.acts
    crouch = {'hips.z': -.24 * K, 'hips.y': .12 * K, 'Hips.pitch': 6, 'Head.pitch': -14}
    air = P(c.curl(.35), {'hips.z': .35 * K, 'Hips.pitch': -20, 'Back.pitch': 10})
    land = {'hips.z': -.26 * K, 'Hips.pitch': 8, 'Head.pitch': -6}
    for s, sx, k in c.legs: land[f'L{s}{k}.x'] = .16 * sx * K
    slow = math.sqrt(K)
    L = lambda f: f * slow
    n = round(L(54))
    # Up on its hind legs until 15, off on 21, down on 36.
    acts.add('Leap', n)(lambda f: rk.sample([(0, idle(0), 'out'), (L(9), rear), (L(15), rear), (L(20), crouch, 'in'), (L(24), air), (L(32), air, 'in'), (L(36), land), (L(42), land), (n, idle(0))], f))
    e = round(L(46))
    lob = {'hips.z': .06 * K, 'Hips.pitch': 24, 'Back.pitch': -92, 'Head.pitch': 8}
    # The abdomen comes forward under the body, and the web flies on 22.
    acts.add('Spit', e)(lambda f: add(rk.sample([(0, idle(0), 'out'), (L(14), P(lob, {'Back.pitch': -70})), (L(20), P(lob, {'hips.z': .12 * K}), 'in'), (L(23), P(lob, {'Back.pitch': -112, 'hips.y': .1 * K})), (L(34), lob), (e, idle(0))], f), {'Back.side': 5 * sin(f * 1.5) * smoothstep(L(10), L(16), f) * (1 - smoothstep(L(20), L(24), f))}))


@foe(2.9, .55)
def weaver():
    return spider('weaver', 1.08, WEAVER, 4, spines='Dark', clips=weaver_clips)


def weft_clips(c, idle, rear):
    weaver_clips(c, idle, rear)
    K, acts = c.K, c.acts

    @acts.add('Hammer', 120)     # the forelegs strike left, right, left, right on 24, 40, 56 and 72
    def hammer(f):
        p = rk.sample([(0, idle(0), 'out'), (14, P(rear, {'Hips.pitch': -20})), (84, P(rear, {'Hips.pitch': -16})), (98, {'hips.z': -.2 * K, 'Hips.pitch': 6}), (120, idle(0))], f)
        for i, at in enumerate((24, 40, 56, 72)):
            s, sx = SIDES[i % 2]
            down = smoothstep(at - 4, at, f) * (1 - smoothstep(at + 5, at + 10, f))
            if down > 0:
                for key, want in ((f'L{s}0.free', 0), (f'L{s}0.y', -.4 * K), (f'L{s}0.z', 0), (f'L{s}0.x', -.45 * sx * K)): p[key] = g(p, key) * (1 - down) + want * down
                add(p, {'Hips.pitch': 12 * down, 'Hips.yaw': 8 * sx * down})
        return p
    hang = P({'Hips.side': 180, 'hips.z': .2 * K, 'Back.pitch': 16})
    for s, sx, k in c.legs: hang |= {f'L{s}{k}.free': 1, f'L{s}{k}.z': 0, f'L{s}{k}.x': -.1 * sx * K}
    acts.add('Hang', 90, loop=True)(lambda f: add(P(hang), {'hips.z': .03 * K * sin(TAU * f / 90), 'Hips.yaw': 3 * sin(TAU * f / 90), 'Head.yaw': 8 * sin(TAU * f / 45)}))
    stuck = {'hips.z': -.24 * K, 'Hips.pitch': 13, 'Head.pitch': 12, 'LL0.x': -.1 * K, 'LR0.x': .1 * K, 'LL0.y': -.2 * K, 'LR0.y': -.2 * K, 'LL0.z': -.16 * K, 'LR0.z': -.16 * K}
    acts.add('Stuck', 40, loop=True)(lambda f: add(P(stuck), {'hips.y': .08 * K * max(0, sin(TAU * f / 20)), 'Hips.side': 5 * sin(TAU * f / 40), 'Back.pitch': 6 * sin(TAU * f / 20)}))
    acts.add('Climb', 24, loop=True)(lambda f: add(P(c.curl(.5), {'hips.z': .1 * K, 'Hips.pitch': -80, 'Back.pitch': 10}), {'LL0.z': .3 * K * sin(TAU * f / 24), 'LR0.z': -.3 * K * sin(TAU * f / 24), 'LL1.z': -.3 * K * sin(TAU * f / 24), 'LR1.z': .3 * K * sin(TAU * f / 24)}))


@foe(11., 2.)
def weft():
    return spider('weft', 4.3, WEAVER | dict(Coat='4a3b4e', Pale='a08a98', Mark='d7e85a', Dark='241c2b'), 4, belly=1.22, spines='Dark', crown=3, clips=weft_clips)


# ---- crabs and beetles -------------------------------------------------------------------
def claw(c, s, sx, r, mat, tip, teeth='Tooth', big=1.):
    m, K = c.m, c.K
    a, b, e, d = c.h[f'Arm{s}'], c.h[f'Claw{s}'], c.h[f'Thumb{s}'], c.t[f'Thumb{s}']
    A, C, T, r = {f'Arm{s}': 1}, {f'Claw{s}': 1}, {f'Thumb{s}': 1}, r * K
    m.tube([(a.lerp(b, -.1), r * .8, r * .8, {'Hips': 1}), (a.lerp(b, .5), r, r, A), (b, r * .8, r * .8, {f'Arm{s}': .5, f'Claw{s}': .5})], mat, 9)
    R = r * 1.7 * big
    way = (e - b).normalized()
    m.tube([(b.lerp(e, .02), r * .9, r * .9, C), (b.lerp(e, .45), R, R * .78, C), (e, R * 1.05, R * .8, C)], mat, 11)
    long = (d - e).length
    side = V(sx, 0, 0)
    # The fixed finger outside, the thumb inside.
    for sign, w, scale in ((1,C,1.),(-1,T,.86)):
        m.tube([(e + way*long*t*scale + side*R*sign*offset, R*radius*scale, R*radius*.9*scale, w)
                for t,offset,radius in ((-.1,.44,.61),(.23,.57,.58),(.52,.64,.42),(.74,.51,.29),(.97,.32,.17))],
               [mat,mat,mat,tip], 14, tip=(e+way*long*1.15*scale+side*R*.08*sign,w))
    band(m, b.lerp(e,.29), e-b, R*.95, .46*R, tip, C, mat, 14, .84)
    for k in range(4):
        q = e + side*R*(.38+.22*k) + V(0,0,R*(.78-.1*k))
        m.ellipsoid(q, (R*.1,)*3, teeth, C, 7, 5)
    for k in range(3):
        q = e + way * long * (.2 + .24 * k)
        m.spike(q + side * R * .3, V(0, 0, R * .1), way * R * .12, q + side * R * .05, teeth, C)
        m.spike(q - side * R * .42, V(0, 0, R * .1), way * R * .12, q - side * R * .18, teeth, T)


@foe(3., .55)
def rimeback():
    K = 1.
    c = Crawl('rimeback', K, .42, [(.78, -.34), (.9, .02), (.82, .38), (.66, .7)], hips=(.3, .16), knee=.34, arms=((.32, -.3, .42), (.62, -.55, .5), (.5, -.86, .4), (.42, -1.16, .36)), neck=[(0, -.38, .42), (0, -.5, .42)])
    m, B, H = c.m, {'Hips': 1}, {'Head': 1}
    m.ellipsoid((0, .04, .42), (.44, .46, .19), 'Coat', B, 14, 8, post=lump(.02, 2))
    m.ellipsoid((0, .06, .36), (.38, .4, .16), 'Pale', B, 12, 6)
    # A back of clear ice, in plates that overlap like roof tiles.
    for row in range(4):
        for k in range(5 - row % 2):
            x = (k - (4 - row % 2) / 2) * .2
            y = -.24 + .2 * row
            z = .55 + .1 * cos(x * 3) - .05 * abs(row - 1.5)
            blade(m, V(x, y, z - .05), V(x * 1.7, y + .2, z + .3 - .05 * abs(k - 2) + .05 * (row == 1)), .12, .06, ['Ice', 'IceD', 'Glow'][(row + k) % 3 if (row * 3 + k) % 5 == 0 else (row + k) % 2], B, 'IceD', across=V(1, 0, 0))
    m.ellipsoid((0, -.42, .42), (.18, .12, .1), 'Coat', H, 10, 6)
    for sx in (-1, 1):
        m.tube([((.07 * sx, -.46, .48), .02, .02, H), ((.1 * sx, -.52, .58), .018, .018, H)], 'Coat', 6)
        m.ellipsoid((.1 * sx, -.53, .6), (.035, .035, .035), 'Glow', H, 8, 6)
        pupil(m, V(.1*sx,-.562,.6), .014, H, aspect=1.38)
        fang(m, V(.08*sx,-.5,.43), V(.19*sx,-.63,.49), V(.34*sx,-.67,.56), .013, 'IceD', H, 'Ice')
        for i in range(5):
            a = .48 + .32*i
            q = V(.4*sx*sin(a), .04-.42*cos(a), .41)
            fang(m, q, q+V(.061*sx,0,.025), q+V(.116*sx,.048,.085), .047, 'IceD', B, 'Ice')
        for k in range(3): blade(m, V(.05 * sx * k + .02 * sx, -.52, .37), V(.06 * sx * k + .03 * sx, -.58, .25), .018, .012, 'Dark', H)
    for s, sx in SIDES:
        for k in range(4): c.leg(s, k, .05, 'Coat', 'IceD', None)
        claw(c, s, sx, .085, 'Coat', 'IceD', 'Ice')
        for k in range(3):
            q = c.h[f'Claw{s}'].lerp(c.h[f'Thumb{s}'], .2 + .3 * k)
            blade(m, q + V(0, 0, .08), q + V(.1 * sx, .08, .32 - .05 * k), .05, .03, 'Ice', {f'Claw{s}': 1})
    c.done(dict(Coat='5d7f9c', Pale='c9d8df', Dark='24344a', Ice='bfeaf5', IceD='6fb3d6', Glow='a8f6ff', Tooth='eef8fa'), 30)
    acts = c.acts

    @acts.add('Idle', 64, loop=True)
    def idle(f):
        a = TAU * f / 64
        return {'hips.z': .01 * sin(a), 'ArmL.sweep': 6 * sin(a), 'ArmR.sweep': -6 * sin(a + .8), 'ThumbL.yaw': -18 * max(0, sin(2 * a)) ** 2, 'ThumbR.yaw': 18 * max(0, sin(2 * a + 2)) ** 2}
    c.gait('Walk', 1.1, 24)
    c.gait('Run', 2.8, 14, .5)
    wide = {'hips.z': .06, 'Hips.pitch': -14, 'ArmL.sweep': 46, 'ArmR.sweep': -46, 'ArmL.pitch': -28, 'ArmR.pitch': -28, 'ThumbL.yaw': -34, 'ThumbR.yaw': 34}
    acts.add('Alert', 30)(lambda f: add(rk.sample([(0, idle(0), 'out'), (9, wide), (22, wide), (30, idle(0))], f), {'ThumbL.yaw': 20 * max(0, sin(f * 1.1)), 'ThumbR.yaw': -20 * max(0, sin(f * 1.1))}))
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'hips.y': .12, 'hips.z': -.08, 'Hips.pitch': -9, 'ArmL.sweep': 20, 'ArmR.sweep': -20}), (12, idle(0))], f))

    @acts.add('Sweep', 58)       # the right claw across on 18, the left one on 34
    def sweep(f):
        r1 = {'Hips.yaw': -16, 'ArmR.sweep': -62, 'ThumbR.yaw': 34, 'hips.y': .05}
        r2 = {'Hips.yaw': 22, 'ArmR.sweep': 62, 'ThumbR.yaw': 0, 'hips.y': -.24, 'ArmL.sweep': 30}
        l1 = {'Hips.yaw': 20, 'ArmL.sweep': 64, 'ThumbL.yaw': -34, 'hips.y': -.2, 'ArmR.sweep': 20}
        l2 = {'Hips.yaw': -22, 'ArmL.sweep': -62, 'ThumbL.yaw': 0, 'hips.y': -.42, 'ArmR.sweep': -30}
        return rk.sample([(0, idle(0), 'out'), (12, r1), (14, r1, 'in'), (18, r2, 'out'), (27, l1), (30, l1, 'in'), (34, l2, 'out'), (42, l2), (58, idle(0))], f)
    shut = P(c.curl(.8), {'hips.z': -.24, 'ArmL.sweep': -58, 'ArmR.sweep': 58, 'ArmL.pitch': 20, 'ArmR.pitch': 20, 'ClawL.yaw': -30, 'ClawR.yaw': 30, 'Head.pitch': 30})
    acts.add('Fold', 14)(lambda f: rk.sample([(0, idle(0)), (5, {'hips.z': .06, 'Hips.pitch': -8}), (12, shut, 'out'), (14, shut)], f))
    acts.add('Folded', 40, loop=True)(lambda f: add(P(shut), {'Hips.side': 1.2 * sin(TAU * f / 10), 'hips.z': .004 * sin(TAU * f / 20)}))
    bare = P(c.curl(.35), {'Hips.pitch': -150, 'hips.z': .06, 'hips.y': .1, 'ArmL.sweep': 40, 'ArmR.sweep': -40})
    acts.add('Bare', 40, loop=True)(lambda f: add(P(bare), {**{f'L{s}{k}.z': .1 * sin(TAU * f / 20 + k * 1.3 + sx) for s, sx, k in c.legs}, 'Hips.side': 6 * sin(TAU * f / 40), 'ArmL.sweep': 14 * sin(TAU * f / 20), 'ArmR.sweep': 14 * sin(TAU * f / 20)}))
    acts.add('Death', 34)(lambda f: rk.sample([(0, idle(0), 'out'), (6, wide), (16, P(bare, {'hips.z': .3, 'Hips.pitch': -90}), 'in'), (22, P(c.curl(.9), bare, c.curl(.9))), (34, P(bare, c.curl(1.)))], f))
    return c.rig, acts


@foe(3.6, .7)
def mosshorn():
    c = Crawl('mosshorn', 1., .62, [(.66, -.5), (.78, .1), (.66, .68)], hips=(.3, .34), knee=.3, neck=[(0, -.52, .66), (0, -.95, .62)], back=((0, -.1, .8), (0, .8, .8)))
    m, B, H, A = c.m, {'Hips': 1}, {'Head': 1}, {'Back': 1}
    m.ellipsoid((0, .12, .62), (.44, .74, .3), 'Dark', B, 14, 9)
    m.ellipsoid((0, -.42, .7), (.42, .26, .32), 'Coat', B, 12, 8, post=lump(.02, 4))
    for s, sx in SIDES:          # the wing cases, grown over
        m.ellipsoid((.2 * sx, .3, .76), (.3, .68, .32), 'Coat', A, 12, 9, keep=lambda d: d.x * sx > -.35 and d.z > -.45, rot=rot(0, 9 * sx, 3 * sx), post=lump(.02, sx))
        m.ellipsoid((.24 * sx, .22, .9), (.22, .42, .22), 'Moss', A, 10, 7, keep=lambda d: d.z > .1, post=lump(.05, sx * 2))
        for k in range(8):
            q = V(sx * (.12 + .2 * ((k * 7) % 5) / 5), -.1 + .12 * k, 1.07 - .02 * abs(k - 3))
            m.spike(q, (.012, 0, 0), (0, .012, 0), q + V(.04 * sin(k), .05, .14 + .03 * (k % 3)), 'Leaf', A)
        for k in range(3): c.leg(s, k, .06, 'Dark', 'Coat', None)
        m.ellipsoid((.17 * sx, -.84, .68), (.05, .05, .05), 'Glow', H, 8, 6)
        m.tube([((.1 * sx, -.92, .56), .03, .03, H), ((.2 * sx, -1.1, .52), .024, .024, H)], 'Dark', 6, tip=((.1 * sx, -1.22, .5), H))
        for i in range(5):
            q = V(sx*.33, -.11+.16*i, .89+.045*sin(i))
            frond(m, q, q+V(sx*.19,.15,-.18), V(0,1,0), .082, V(sx*.044,0,.058), 'Leaf', A, 'Moss', 'Pale')
        fang(m, V(.1*sx,-.87,.74), V(.28*sx,-.99,.86), V(.39*sx,-.93,1.09), .021, 'Dark', H, 'Pale')
    for k in range(5):
        q = V(-.23+.11*k, .34+.065*k, 1.08 + .053*(k%3))
        cord(m, [q - V(0,0,.21), q], .018, 'Horn', A, ref=(1,0,0))
        m.ellipsoid(q, (.074,.074,.056), 'Cap', A, 9, 6)
        for j in range(3):
            m.ellipsoid(q+V(.039*cos(j*2.1),.039*sin(j*2.1),.044), (.012,.012,.009), 'Pale', A, 6, 4)
    m.ellipsoid((0, -.76, .64), (.24, .24, .19), 'Dark', H, 11, 8)
    m.tube([(V(0, -.86, .72), .1, .11, H), (V(0, -1.12, .8), .08, .085, H), (V(0, -1.38, 1.0), .055, .06, H), (V(0, -1.5, 1.24), .035, .035, H)], ['Horn', 'Horn', 'Horn'], 9, ref=(1, 0, 0), tip=(V(0, -1.5, 1.42), H))
    for sx in (-1, 1): m.spike((0, -1.34, .97), (.03, 0, 0), (0, .03, .02), (.26 * sx, -1.5, 1.2), 'Horn', H)
    c.done(dict(Coat='3f5a3a', Dark='2a2b2a', Pale='8aa06a', Moss='7a9a3c', Leaf='5f7f30', Cap='c9633a', Horn='c9a878', Glow='ffb545'), 38)
    acts = c.acts

    @acts.add('Idle', 70, loop=True)
    def idle(f):
        a = TAU * f / 70
        return {'hips.z': .012 * sin(a), 'Head.yaw': 10 * sin(a), 'Head.pitch': 4 * sin(2 * a), 'Back.pitch': 1.5 * sin(a)}
    c.gait('Walk', 1.1, 28, lift=.1)
    c.gait('Run', 7.6, 13, .45, .14, {'Head.pitch': 24, 'Hips.pitch': 5, 'hips.z': -.04}, 1.4)
    low = {'Head.pitch': 26, 'Hips.pitch': 6, 'hips.z': -.06}
    acts.add('Alert', 34)(lambda f: rk.sample([(0, idle(0), 'out'), (10, {'Head.pitch': -30, 'Hips.pitch': -10, 'hips.z': .06, 'Back.pitch': -14}), (24, {'Head.pitch': -26, 'Hips.pitch': -8, 'hips.z': .06, 'Back.pitch': -10}), (34, idle(0))], f))

    @acts.add('Scrape', 60)      # the right foreleg over the ground on 8, 26 and 44
    def scrape(f):
        p = rk.sample([(0, idle(0), 'out'), (6, low), (60, low)], f)
        u = (f % 18) / 18
        k = smoothstep(4, 8, f) * (1 - smoothstep(54, 59, f))
        return add(p, {'LR0.y': k * (-.26 + .5 * smoothstep(.35, .7, u) - .24 * smoothstep(.8, 1., u)), 'LR0.z': k * .16 * max(0, sin(TAU * u - .4)) * (u < .5), 'hips.y': .03 * k * sin(TAU * u), 'Head.yaw': 4 * k * sin(TAU * u)})
    acts.add('Toss', 32)(lambda f: rk.sample([(0, idle(0), 'out'), (10, P(low, {'Head.pitch': 38, 'hips.y': .12})), (14, {'Head.pitch': -44, 'Hips.pitch': -14, 'hips.y': -.3, 'hips.z': .1}, 'out'), (20, {'Head.pitch': -40, 'Hips.pitch': -12, 'hips.y': -.24, 'hips.z': .08}), (32, idle(0))], f))
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'hips.y': .1, 'hips.z': -.06, 'Head.pitch': -14, 'Head.yaw': 16}), (12, idle(0))], f))
    flip = P(c.curl(.3), {'Hips.side': 180, 'hips.z': -.12})
    acts.add('Upside', 30, loop=True)(lambda f: add(P(flip), {**{f'L{s}{k}.z': .14 * sin(TAU * f / 15 + k * 2 + sx) for s, sx, k in c.legs}, **{f'L{s}{k}.x': .1 * cos(TAU * f / 15 + k * 2) for s, sx, k in c.legs}, 'Hips.pitch': 6 * sin(TAU * f / 30), 'Head.yaw': 14 * sin(TAU * f / 30)}))
    acts.add('Death', 36)(lambda f: rk.sample([(0, idle(0), 'out'), (6, {'Head.pitch': -34, 'Hips.pitch': -12, 'hips.z': .06}), (18, P(flip, {'Hips.side': 110, 'hips.z': .2}), 'in'), (24, flip), (36, P(flip, c.curl(.9)))], f))
    return c.rig, acts


@foe(1.9, .4)
def spouter():
    c = Crawl('spouter', 1., .3, [(.26, -.22), (.3, .04), (.24, .26)], hips=(.12, .12), knee=.1, neck=[(0, -.1, .28), (0, -.4, .3)], back=((0, .05, .3), (0, .2, .7)))
    m, B, H, A = c.m, {'Hips': 1}, {'Head': 1}, {'Back': 1}
    # A shell that winds up in ever smaller turns.
    ring = []
    for k in range(20):
        a, r = k * .55, .27 * .915 ** k
        ring.append((V(.012 * k, .12 + (.2 * .93 ** k) * sin(a) * .8, .42 + .025 * k + (.2 * .93 ** k) * (1 - cos(a)) * .7), r, r * .95, A))
    m.banded(ring, 24, lambda i,a: 'Lip' if i%4==1 else 'Pale' if cos(a*6+.7*i)>.54 else 'Coat', ref=(1,0,0))
    band(m, V(0,-.163,.33), V(0,1,0), .319, .094, 'Lip', A, 'Pale', 28, .93)
    for i in range(13):
        a = TAU*i/13
        q = V(.285*cos(a),-.202,.33+.262*sin(a))
        m.ellipsoid(q, (.018,.019,.018), 'Pale', A, 7, 4)
    m.tube([(V(0, -.02, .34), .29, .27, A), (V(0, -.16, .33), .31, .285, A), (V(0, -.2, .33), .26, .24, A)], ['Coat', 'Lip'], 14, ref=(1, 0, 0), cap1=False)
    m.ellipsoid((0, -.12, .32), (.23, .08, .21), 'Dark', A, 12, 6)
    m.tube([(V(0, -.05, .3), .15, .14, B), (V(0, -.2, .31), .16, .15, {'Head': .6, 'Hips': .4}), (V(0, -.33, .32), .11, .1, H), (V(0, -.42, .33), .075, .075, H), (V(0, -.46, .33), .09, .09, H)], 'Flesh', 11, ref=(1, 0, 0), cap1=False)
    m.ellipsoid((0, -.44, .33), (.055, .02, .055), 'Glow', H, 9, 5)
    for sx in (-1, 1):
        m.tube([((.08 * sx, -.28, .42), .018, .018, H), ((.13 * sx, -.34, .55), .016, .016, H)], 'Flesh', 6)
        m.ellipsoid((.13 * sx, -.345, .57), (.035, .035, .035), 'Eye', H, 8, 6)
        pupil(m, V(.135*sx,-.377,.573), .018, H)
        fang(m, V(.07*sx,-.31,.35), V(.18*sx,-.4,.33), V(.26*sx,-.435,.4), .014, 'Flesh', H, 'Lip')
    jewel(m, V(0,-.455,.33), .094, 'Flesh', 'Glow', H, segs=20)
    for s, sx in SIDES:
        for k in range(3): c.leg(s, k, .045, 'Flesh', 'Dark', None)
    c.done(dict(Coat='c98f6a', Pale='efe0c4', Lip='f2c9b0', Dark='2b2430', Flesh='d9705f', Eye='f4ecd8', Glow='7fe8ff'), 44)
    acts = c.acts
    shut = P(c.curl(.55), {'hips.z': -.14, 'Head.pitch': 0, 'Head.scale': -.75, 'Hips.pitch': 4})
    open_ = {'hips.z': 0, 'Hips.pitch': -8, 'Head.pitch': 4}

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        return add(P(open_), {'Head.yaw': 16 * sin(a), 'hips.z': .008 * sin(a), 'Back.side': 2 * sin(a)})
    c.gait('Walk', .5, 24, .6, .05, open_)
    c.gait('Run', .9, 16, .6, .06, open_)
    acts.add('Shut', 40, loop=True)(lambda f: P(shut, {'Back.side': .6 * sin(TAU * f / 20)}))
    acts.add('Close', 10)(lambda f: rk.sample([(0, idle(0)), (7, shut, 'out'), (10, shut)], f))
    acts.add('Alert', 20)(lambda f: rk.sample([(0, shut), (5, P(shut, {'Back.side': 5})), (9, P(shut, {'Back.side': -5})), (16, P(open_, {'Head.scale': .15})), (20, idle(0))], f))
    acts.add('Spit', 24)(lambda f: rk.sample([(0, idle(0), 'out'), (9, P(open_, {'Hips.pitch': -20, 'Head.scale': .4, 'hips.y': .06})), (12, P(open_, {'Hips.pitch': 6, 'Head.scale': -.2, 'hips.y': .12}), 'out'), (24, idle(0))], f))
    acts.add('Hit', 10)(lambda f: rk.sample([(0, idle(0), 'out'), (3, P(open_, {'hips.y': .08, 'Back.side': 12, 'Head.scale': -.3})), (10, idle(0))], f))
    acts.add('Death', 26)(lambda f: rk.sample([(0, idle(0), 'out'), (6, P(open_, {'Hips.pitch': -30, 'Head.scale': .3})), (15, P(shut, {'Hips.side': 80, 'hips.z': -.06}), 'in'), (19, P(shut, {'Hips.side': 88, 'hips.z': -.1})), (26, P(shut, {'Hips.side': 84, 'hips.z': -.1}))], f))
    return c.rig, acts


ROSTER['spouter'] = (*ROSTER['spouter'][:3], ('Head',))


# ---- the two giants ----------------------------------------------------------------------
@foe(15., 3.2)
def harbour():
    K = 4.6
    c = Crawl('harbour', K, .5, [(.92, -.36), (1.06, .02), (.96, .42), (.74, .8)], hips=(.32, .17), knee=.42, arms=((.36, -.34, .5), (.74, -.62, .66), (.62, -1.02, .48), (.52, -1.42, .42)),
              neck=[(0, -.4, .52), (0, -.6, .52)], back=((0, .2, .6), (0, .7, 1.2)))
    m, B, H, A = c.m, {'Hips': 1}, {'Head': 1}, {'Back': 1}
    S = lambda *v: V(*v) * K
    m.ellipsoid(S(0, .02, .5), S(.42, .48, .2), 'Coat', B, 14, 9, post=lump(.03 * K, 2, 1 / K))
    m.ellipsoid(S(0, -.44, .52), S(.2, .16, .13), 'Coat', H, 11, 7)
    for sx in (-1, 1):
        m.tube([(S(.08 * sx, -.5, .6), .03 * K, .03 * K, H), (S(.13 * sx, -.58, .78), .026 * K, .026 * K, H)], 'Pale', 7)
        m.ellipsoid(S(.13 * sx, -.59, .81), S(.045, .045, .045), 'Glow', H, 9, 7)
        pupil(m, S(.13*sx,-.632,.81), .017*K, H, aspect=1.5)
        for k in range(4): blade(m, S(.03 * sx + .035 * sx * k, -.56, .46), S(.05 * sx + .04 * sx * k, -.62, .28 - .03 * (k % 2)), .02 * K, .012 * K, 'Pale', H)
        m.tube([(S(.12 * sx, -.52, .58), .012 * K, .012 * K, H), (S(.4 * sx, -.9, .95), .006 * K, .006 * K, H)], 'Pale', 5, tip=(S(.75 * sx, -1.0, 1.02), H))
    for s, sx in SIDES:
        for k in range(4): c.leg(s, k, .075, 'Coat', 'Pale', 'Pale')
        claw(c, s, sx, .11, 'Coat', 'Pale', 'Shell', 1.25 if s == 'R' else 1.)
        for k in range(5): m.ellipsoid(c.h[f'Claw{s}'].lerp(c.h[f'Thumb{s}'], .15 + .17 * k) + S(.02 * sx, 0, .13), S(.035, .035, .03), 'Shell', {f'Claw{s}': 1}, 7, 5)
    # The wreck on its back: a stern half, ribs, planks and a mast with a rag.
    for i in range(7):           # ribs
        t = i / 6
        y = -.12 + 1.14 * t
        z0, w, h_ = .66 + .3 * t * t, .5 - .14 * t, .62 + .1 * t
        for sx in (-1, 1):
            pts = [S(0, y, z0), S(sx * w * .62, y, z0 + .1), S(sx * w, y + .02, z0 + .36), S(sx * w * .94, y + .05, z0 + h_)]
            m.tube([(q, .03 * K, .035 * K, A) for q in pts], 'Dark', 6, ref=(0, 1, 0))
    for sx in (-1, 1):           # planks, with holes where the sea took some
        for row in range(5):
            for i in range(6):
                if (i * 3 + row * 5 + (sx > 0)) % 7 == 0: continue
                q = []
                for t in (i / 6, (i + 1.06) / 6):
                    y, z0, w, h_ = -.12 + 1.14 * t, .66 + .3 * t * t, .5 - .14 * t, .62 + .1 * t
                    a = (row + .06) / 5 * 1.5
                    b_ = (row + .94) / 5 * 1.5
                    for ang in (a, b_): q.append(S(sx * w * 1.06 * sin(ang), y, z0 + h_ * (1 - cos(ang)) * .98))
                ids = [m.vert(v, A) for v in q] + [m.vert(v + S(-sx * .03, 0, .015), A) for v in q]
                mid = sum(q, Vector()) / 4 + S(-sx * .015, 0, .008)
                mat = ['Wood', 'WoodD', 'Wood', 'Weed'][(i + row * 2) % 4 if (i + row) % 5 == 0 else (i + row) % 3]
                for face in ((0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)): m.face([ids[j] for j in face], mat, outward=mid)
    for i in range(4): m.box(S(0, .25 + .22 * i, 1.22 + .07 * i), S(.8 - .07 * i, .16, .03), 'Wood' if i % 2 else 'WoodD', A)
    m.box(S(0, 1.04, 1.3), S(.7, .05, .62), 'WoodD', A)
    for sx in (-1, 0, 1): m.box(S(.2 * sx, 1.08, 1.38), S(.11, .03, .15), 'Glow', A)
    m.tube([(S(0, .42, 1.2), .045 * K, .045 * K, A), (S(.1, .5, 2.05), .035 * K, .035 * K, A), (S(.14, .54, 2.4), .02 * K, .02 * K, A)], 'Wood', 8)
    m.tube([(S(-.42, .52, 1.86), .02 * K, .02 * K, A), (S(.58, .5, 1.98), .02 * K, .02 * K, A)], 'WoodD', 6, ref=(0, 0, 1))
    for k in range(5):
        q = S(-.36 + .19 * k, .5, 1.88 + .022 * k)
        frond(m, q, q+S(.05*sin(k*2), .1, -.38-.12*((k*3)%4)), V(1,0,0), .136*K, S(0,-.105,0),
              'Sail' if k!=2 else '#a3553d', {'Sail':1}, '#927454')
    for sx in (-1,1):
        # Stays, ratlines and a rope guard along each gunwale.
        mast = S(.119,.517,2.22)
        for y in (.01,.88):
            cord(m, [mast, S(.43*sx,y,1.25+.39*y)], .009*K, 'Sail', A, ref=(0,1,0))
        for k in range(6):
            t = .31+.104*k
            cord(m, [mast.lerp(S(.43*sx,y,1.25+.39*y),t) for y in (.01,.88)], .006*K, 'Sail', A)
        cord(m, [S(sx*(.48-.14*t),-.07+1.14*t,1.28+.10*t+.3*t*t) for t in (0,.25,.5,.75,1)], .019*K, 'Sail', A)
    for k in range(3):
        q = S(.14,.54,2.37-.063*k)
        frond(m, q, q+S(.42+.05*k,.19,-.12), V(0,0,1), .054*K, S(0,-.12,.028), '#a44332', A, '#e2b357')
    for sx in (-1,0,1):
        q = S(.23*sx,-.26,.94)
        band(m, q, V(0,-1,0), .098*K, .055*K, '#ae8048', A, 'Iron', 16)
        jewel(m, q+S(0,.04,0), .076*K, 'Iron', 'Dark', A)
    for k in range(10):
        t = (k+.5)/10
        q = S((-1)**k*(.5-.14*t)*.93,-.12+1.14*t, .96+.3*t*t)
        m.ellipsoid(q,S(.05,.05,.04),'Shell',A,7,5)
    # Three gun ports in the bow: that is where the water comes from.
    for sx in (-1, 0, 1): m.tube([(S(.2 * sx, -.1, .92), .075 * K, .075 * K, A), (S(.23 * sx, -.26, .94), .085 * K, .085 * K, A)], 'Iron', 10, cap1=False)
    c.done(dict(Coat='a8493a', Pale='e6c3a0', Dark='3a2a26', Shell='d9d6c6', Glow='8ff0e0', Wood='7a5a3f', WoodD='54402f', Weed='55703a', Sail='bdb396', Iron='3d4550'), 34)
    acts = c.acts

    @acts.add('Idle', 110, loop=True)
    def idle(f):
        a = TAU * f / 110
        return {'hips.z': .02 * K * sin(a), 'Back.side': 1.5 * sin(a - .5), 'ArmL.sweep': 7 * sin(a), 'ArmR.sweep': -7 * sin(a + .8), 'ThumbL.yaw': -20 * max(0, sin(2 * a)) ** 2, 'ThumbR.yaw': 20 * max(0, sin(2 * a + 2)) ** 2, 'Head.yaw': 7 * sin(a)}
    c.gait('Walk', 2., 44, .6, .12)
    acts.add('Hit', 16)(lambda f: rk.sample([(0, idle(0), 'out'), (4, {'hips.z': -.05 * K, 'hips.y': .04 * K, 'Head.pitch': -14, 'Back.side': 4}), (16, idle(0))], f))

    def pound(name, sides, hit, n):
        """Up until hit - 8, into the sand on hit, and stuck there until n - 24."""
        up, dn = {'Hips.pitch': -12, 'hips.z': .07 * K}, {'Hips.pitch': 10, 'hips.z': -.08 * K, 'hips.y': -.12 * K}
        for s in sides:
            sx = 1 if s == 'L' else -1
            up |= {f'Arm{s}.pitch': -74, f'Arm{s}.sweep': 16 * sx, f'Claw{s}.pitch': -22, f'Thumb{s}.yaw': -30 * sx}
            dn |= {f'Arm{s}.pitch': 30, f'Arm{s}.sweep': -14 * sx, f'Claw{s}.pitch': 20, f'Thumb{s}.yaw': 0}
            if len(sides) == 1: up['Hips.yaw'], dn['Hips.yaw'] = 14 * sx, -16 * sx
        acts.add(name, n)(lambda f: rk.sample([(0, idle(0), 'out'), (hit * .62, up), (hit - 7, P(up, {'hips.z': .09 * K}), 'in3'), (hit, dn, 'out'), (hit + 8, P(dn, {'hips.z': -.06 * K})), (n - 24, dn), (n, idle(0))], f))
    pound('ClawL', 'L', 34, 66)
    pound('ClawR', 'R', 34, 66)
    pound('Both', 'LR', 46, 176)
    hide = P(c.curl(.5), {'hips.z': -.3 * K, 'ArmL.sweep': -64, 'ArmR.sweep': 64, 'ArmL.pitch': 12, 'ArmR.pitch': 12, 'ClawL.yaw': -34, 'ClawR.yaw': 34, 'Head.pitch': 20, 'Back.pitch': 6})
    acts.add('Hide', 30)(lambda f: rk.sample([(0, idle(0)), (8, {'hips.z': .05 * K}), (24, hide, 'out'), (30, hide)], f))
    acts.add('Hidden', 60, loop=True)(lambda f: add(P(hide), {'Back.side': 1.2 * sin(TAU * f / 15), 'Back.pitch': 1.5 * sin(TAU * f / 30)}))
    acts.add('Asleep', 80, loop=True)(lambda f: P(hide, {'hips.z': -.36 * K, 'Back.side': 9 + .4 * sin(TAU * f / 80), 'Back.pitch': 9}))
    rear = {'Hips.pitch': -20, 'hips.z': .12 * K, 'ArmL.pitch': -62, 'ArmR.pitch': -62, 'ArmL.sweep': 34, 'ArmR.sweep': -34, 'ThumbL.yaw': -34, 'ThumbR.yaw': 34}
    acts.add('Wake', 100)(lambda f: add(rk.sample([(0, P(hide, {'hips.z': -.36 * K, 'Back.side': 9, 'Back.pitch': 9})), (16, P(hide, {'hips.z': -.36 * K, 'Back.side': 9, 'Back.pitch': 9})), (48, {'hips.z': -.05 * K, 'Back.side': -4}), (66, rear), (84, rear), (100, idle(0))], f),
                                          {'Back.side': 3 * sin(f * 1.4) * smoothstep(2, 10, f) * (1 - smoothstep(36, 50, f)), 'ThumbL.yaw': 24 * max(0, sin(f * .7)) * smoothstep(62, 68, f) * (1 - smoothstep(80, 88, f))}))
    acts.add('Death', 110)(lambda f: rk.sample([(0, idle(0), 'out'), (14, rear), (30, P(rear, {'hips.x': .05 * K, 'Hips.side': 8}), 'in'), (48, {'hips.z': -.34 * K, 'Hips.side': 7, 'ArmL.pitch': 26, 'ArmR.pitch': 26, 'Head.pitch': 26, 'Back.side': 16}), (56, {'hips.z': -.31 * K, 'Hips.side': 7, 'ArmL.pitch': 26, 'ArmR.pitch': 26, 'Head.pitch': 26, 'Back.side': 14}), (70, {'hips.z': -.36 * K, 'Hips.side': 7, 'ArmL.pitch': 28, 'ArmR.pitch': 28, 'Head.pitch': 30, 'Back.side': 20}), (110, {'hips.z': -.36 * K, 'Hips.side': 7, 'ArmL.pitch': 28, 'ArmR.pitch': 28, 'Head.pitch': 30, 'Back.side': 20})], f))
    return c.rig, acts


@foe(17., 3.4)
def barrowback():
    K = 4.4
    c = Crawl('barrowback', K, .56, [(.62, -.6), (.64, .62)], hips=(.42, 1.0), knee=-.02, bend=.2, neck=[(0, -.72, .62), (0, -1.02, .7), (0, -1.3, .78), (0, -1.62, .74)], back=((0, 0, .8), (0, .1, 1.3)))
    m, B, A = c.m, {'Hips': 1}, {'Back': 1}
    S = lambda *v: V(*v) * K
    # The hill: turf above, a rim of stones, and earth below.
    m.ellipsoid(S(0, .02, .62), S(.92, 1.06, .62), 'Turf', A, 22, 12, keep=lambda d: d.z > -.08, post=lambda p, d: p + d * rk.bumps(p * .42, .07 * K) * (1 if d.z < .8 else .5))
    m.ellipsoid(S(0, .02, .6), S(.8, .94, .28), 'Dark', B, 18, 8, keep=lambda d: d.z < .3)
    for k in range(17):
        a = TAU * k / 17
        q = S(.9 * cos(a), .02 + 1.03 * sin(a), .6 + .03 * sin(k * 2.1))
        m.ellipsoid(q, S(.15, .13, .13 + .03 * (k % 3)), ['Stone', 'StoneD', 'Stone', 'Moss'][k % 4], A, 8, 6, rot=rot(0, 0, math.degrees(a)), post=lump(.02 * K, k, 1 / K))
    for k in range(5):           # the kerb of an old barrow on top of it
        a = -.4 + k * .52
        q = S(.46 * cos(a), .1 + .5 * sin(a), 1.13 - .03 * abs(k - 2))
        m.tube([(q, .07 * K, .05 * K, A), (q + S(.02, 0, .26 - .05 * (k % 2)), .05 * K, .04 * K, A)], 'Stone', 6)
    # A tree that has been growing there for a while.
    t0 = S(-.24, .22, 1.16)
    m.tube([(t0 - S(0, 0, .1), .075 * K, .075 * K, A), (t0 + S(-.03, .02, .3), .05 * K, .05 * K, A), (t0 + S(.03, 0, .62), .036 * K, .036 * K, A)], 'Bark', 8)
    for k, (dx, dy, dz, r) in enumerate(((.0, .0, .86, .34), (.24, .06, .7, .24), (-.25, -.05, .72, .26), (.05, -.2, .72, .24), (-.05, .24, .68, .22))):
        crown = {'Crown':1}
        center = t0 + S(dx,dy,dz)
        cord(m, [t0+S(-.03,0,.29), t0+S(dx*.75,dy*.75,.47), center], .03*K, 'Bark', crown, ref=(1,0,0))
        m.ellipsoid(center, S(r,r,r*.78), 'Leaf' if k%2 else 'LeafL', crown, 11, 7, post=lump(.05*K,k,1/K))
        for j in range(9):
            d = V(cos(j*2.4), sin(j*2.4), .32*sin(j))
            m.ellipsoid(center+d*r*K*.85, S(.11,.1,.09), 'LeafL' if j%3 else 'Leaf', crown, 7,5, post=lump(.021*K,j,1/K))
    for j in range(8):
        d = V(cos(j*.79),sin(j*.79),0)
        fang(m, t0+S(0,0,.24), t0+d*.12*K+S(0,0,.04), t0+d*.45*K-S(0,0,.16), .046*K, 'Bark', A)
    for j in range(24):
        a = TAU*j/24
        q = S(.82*cos(a),.02+.91*sin(a),.82)
        d = V(cos(a),sin(a),0)
        frond(m, q, q+d*.15*K-S(0,0,.33+.06*(j%3)), V(-d.y,d.x,0), .135*K, .13*K*d, 'Moss', A, 'Grass')
    for k in range(46):
        a, q_ = k * 2.4, math.sqrt((k + .5) / 46)
        x, y = .78 * q_ * cos(a), .9 * q_ * sin(a)
        z = .62 + .62 * math.sqrt(max(0, 1 - (x / .92) ** 2 - (y / 1.06) ** 2))
        m.spike(S(x, y + .02, z - .02), S(.012, 0, 0), S(0, .012, 0), S(x * 1.03, y * 1.03 + .03, z + .09 + .03 * (k % 3)), 'Grass' if k % 3 else 'Turf', A)
    for s, sx in SIDES:          # legs like gateposts
        for k in range(2):
            a, b_, e = c.h[f'Up{s}{k}'], c.h[f'Lo{s}{k}'], c.t[f'Lo{s}{k}']
            U, L = {f'Up{s}{k}': 1}, {f'Lo{s}{k}': 1}
            m.tube([(a + S(-.1 * sx, 0, .06), .2 * K, .2 * K, {'Hips': 1}), (a.lerp(b_, .6), .19 * K, .2 * K, U), (b_, .165 * K, .17 * K, {f'Up{s}{k}': .5, f'Lo{s}{k}': .5}), (b_.lerp(e, .55), .165 * K, .17 * K, L), (e + S(0, 0, .1), .19 * K, .2 * K, L), (e, .2 * K, .21 * K, L)], ['Hide', 'Hide', 'HideD', 'Hide', 'Hide'], 11, ref=(1, 0, 0))
            for q in (-1, 0, 1): m.ellipsoid(e + S(.1 * q, -.19, .05), S(.05, .06, .055), 'Stone', L, 7, 5)
    joints = [c.h['Neck1'], c.h['Neck2'], c.h['Head'], c.t['Head']]
    m.tube([(joints[0] + S(0, .16, -.02), .2 * K, .2 * K, B), (joints[0], .19 * K, .19 * K, {'Hips': .4, 'Neck1': .6}), (joints[1], .165 * K, .165 * K, {'Neck1': .5, 'Neck2': .5}), (joints[2], .15 * K, .15 * K, {'Neck2': .5, 'Head': .5})], ['Hide', 'HideD', 'Hide'], 12, ref=(1, 0, 0))
    H = {'Head': 1}
    h0 = joints[2]
    m.ellipsoid(h0 + S(0, -.14, .03), S(.19, .24, .16), 'Hide', H, 12, 9, post=lump(.02 * K, 7, 1 / K))
    m.ellipsoid(h0 + S(0, -.06, .13), S(.17, .2, .08), 'Moss', H, 10, 6, post=lump(.03 * K, 8, 1 / K))
    m.tube([(h0 + S(0, -.28, .0), .13 * K, .12 * K, H), (h0 + S(0, -.4, -.02), .09 * K, .1 * K, H)], 'Horn', 10, ref=(1, 0, 0), tip=(h0 + S(0, -.5, -.13), H))
    for sx in (-1, 1):
        m.ellipsoid(h0 + S(.15 * sx, -.2, .07), S(.035, .05, .045), 'Glow', H, 9, 6)
        pupil(m, h0+S(.158*sx,-.243,.07), .016*K, H, aspect=1.3)
        for i in range(4):
            q = h0+S(sx*(.09+.024*i),-.24+.052*i,-.022)
            fang(m,q,q+S(.02*sx,-.035,-.1), q+S(-.02*sx,.04,-.27+.03*i),.037*K,'HideD',H,'Moss')
        fang(m, h0+S(.116*sx,.02,.12), h0+S(.227*sx,.05,.19), h0+S(.3*sx,.17,.27), .058*K, 'Stone', H, 'Horn')
        blade(m, h0 + S(.13 * sx, -.1, .14), h0 + S(.2 * sx, -.3, .15), .03 * K, .025 * K, 'Stone', H)
    c.done(dict(Turf='6f8a35', Grass='86a63e', Dark='4a3a2e', Stone='8d8b84', StoneD='6a6a68', Moss='5f7a30', Hide='6e6250', HideD='544a3e', Horn='c0a57a', Bark='6a4a34', Leaf='4f7a34', LeafL='6c9a3c', Glow='ffc65a'), 32)
    acts = c.acts

    @acts.add('Idle', 120, loop=True)
    def idle(f):
        a = TAU * f / 120
        return {'hips.z': .015 * K * sin(a), 'Neck1.pitch': -8 + 4 * sin(a), 'Neck2.pitch': 6, 'Head.pitch': 4 + 3 * sin(a - .5), 'Neck1.yaw': 9 * sin(a), 'Head.yaw': 6 * sin(a + .5)}

    @acts.add('Walk', 60, loop=True)
    def walk(f):
        a = TAU * f / 60
        p = add(idle(0), {'hips.z': .018*K*cos(2*a), 'hips.x': .038*K*sin(a), 'Hips.side': 3*sin(a),
                    'Back.side': -1.8*sin(a-.45), 'Neck1.yaw': -5*sin(a), 'Head.yaw': 5*sin(a),
                    'Neck1.pitch': 3*sin(2*a-.3), 'Neck2.pitch': -4*sin(2*a-.85), 'Head.pitch': 2*cos(2*a-1.1)})
        for leg, ph in (('LL0', 0), ('LR1', .25), ('LR0', .5), ('LL1', .75)): stride(p, leg, f / 60 + ph, .7, 1.5 * 2, .14 * K)
        return p
    tuck = P(c.curl(.0), {'hips.z': -.26 * K, 'Neck1.pitch': 0})
    for s, sx in SIDES:
        for k in range(2): tuck |= {f'L{s}{k}.free': 1, f'L{s}{k}.x': -.26 * sx * K, f'L{s}{k}.y': (.3 if k == 0 else -.3) * K, f'L{s}{k}.z': .42 * K}
    tuck |= {'Neck1.pitch': -70, 'Neck2.pitch': 128, 'Head.pitch': -50, 'Neck1.scale': -.45, 'Neck2.scale': -.2}
    acts.add('Asleep', 90, loop=True)(lambda f: P(tuck, {'hips.z': -.47 * K, 'Back.pitch': .25 * sin(TAU * f / 90)}))
    acts.add('Wake', 130)(lambda f: add(rk.sample([(0, P(tuck, {'hips.z': -.47 * K})), (24, P(tuck, {'hips.z': -.47 * K})), (62, P(idle(0), {'hips.z': .02 * K, 'Neck1.pitch': 14, 'Head.pitch': 20})), (84, P(idle(0), {'Hips.pitch': -7, 'Neck1.pitch': -40, 'Neck2.pitch': -14, 'Head.pitch': 18})), (108, P(idle(0), {'Hips.pitch': -6, 'Neck1.pitch': -36, 'Neck2.pitch': -12, 'Head.pitch': 6})), (130, idle(0))], f),
                                          {'Hips.side': 1.8 * sin(f * 1.7) * smoothstep(2, 12, f) * (1 - smoothstep(50, 66, f))}))
    acts.add('Hit', 18)(lambda f: rk.sample([(0, idle(0), 'out'), (5, P(idle(0), {'Neck1.pitch': -26, 'Head.pitch': 22, 'Neck1.yaw': 14, 'hips.z': -.02 * K})), (18, idle(0))], f))
    for name, s, sx in (('StompL', 'L', 1), ('StompR', 'R', -1)):
        up = P(idle(0), {'Hips.pitch': -13, 'Hips.side': -7 * sx, 'hips.z': .06 * K, f'L{s}0.z': .5 * K, f'L{s}0.y': -.16 * K, f'L{s}0.free': .4, 'Neck1.pitch': -20, 'Neck1.yaw': -16 * sx})
        dn = P(idle(0), {'Hips.pitch': 7, 'Hips.side': 4 * sx, 'hips.z': -.06 * K, f'L{s}0.y': -.12 * K, 'Neck1.pitch': 10})
        # Down on 40.
        acts.add(name, 64)(lambda f, up=up, dn=dn: rk.sample([(0, idle(0), 'out'), (24, up), (33, P(up, {'Hips.pitch': -15}), 'in3'), (40, dn, 'out'), (48, dn), (64, idle(0))], f))
    back = P(idle(0), {'hips.y': .07 * K, 'Neck1.pitch': -52, 'Neck2.pitch': 40, 'Head.pitch': 24, 'Neck1.scale': -.1})
    bite = P(idle(0), {'hips.y': -.08 * K, 'hips.z': -.12 * K, 'Hips.pitch': 7, 'Neck1.pitch': 30, 'Neck2.pitch': 12, 'Head.pitch': -22, 'Neck1.scale': .25})
    rest = P(bite, {'Neck1.pitch': 34, 'Neck2.pitch': 16, 'Head.pitch': -44, 'Head.yaw': 10})
    # It snaps on 34, and the neck lies on the ground until 138.
    acts.add('Snap', 164)(lambda f: rk.sample([(0, idle(0), 'out'), (18, back), (27, P(back, {'hips.y': .09 * K}), 'in3'), (34, bite, 'out'), (44, rest), (90, P(rest, {'Head.yaw': 4})), (138, rest), (164, idle(0))], f))
    acts.add('Tuck', 34)(lambda f: rk.sample([(0, idle(0)), (8, P(idle(0), {'hips.z': .05 * K})), (26, tuck, 'in'), (30, P(tuck, {'hips.z': -.22 * K})), (34, tuck)], f))
    acts.add('Roll', 30, loop=True)(lambda f: P(tuck, {'Hips.pitch': 360 * f / 30 if f < 30 else 0, 'hips.z': (.12 + .05 * abs(sin(TAU * f / 30))) * K}))
    over = P(tuck, {'Hips.side': 180, 'hips.z': .1 * K, 'Neck1.scale': 0, 'Neck2.scale': 0, 'Neck1.pitch': 20, 'Neck2.pitch': -30, 'Head.pitch': -20})
    acts.add('Over', 60, loop=True)(lambda f: add(P(over), {**{f'L{s}{k}.z': .16 * K * sin(TAU * f / 30 + k * 2 + sx) for s, sx in SIDES for k in range(2)}, 'Hips.pitch': 4 * sin(TAU * f / 60), 'Neck1.yaw': 20 * sin(TAU * f / 30)}))
    acts.add('Death', 120)(lambda f: rk.sample([(0, idle(0), 'out'), (18, P(idle(0), {'Neck1.pitch': -46, 'Head.pitch': 14, 'Hips.pitch': -8})), (40, P(idle(0), {'Neck1.pitch': -40, 'Neck1.yaw': 16}), 'in'), (62, P(idle(0), {'hips.z': -.44 * K, 'Neck1.pitch': 26, 'Neck2.pitch': 14, 'Head.pitch': -30, 'Neck1.yaw': 20})), (70, P(idle(0), {'hips.z': -.42 * K, 'Neck1.pitch': 24, 'Neck2.pitch': 14, 'Head.pitch': -30, 'Neck1.yaw': 20})), (80, P(idle(0), {'hips.z': -.47 * K, 'Neck1.pitch': 30, 'Neck2.pitch': 16, 'Head.pitch': -34, 'Neck1.yaw': 22})), (120, P(idle(0), {'hips.z': -.47 * K, 'Neck1.pitch': 30, 'Neck2.pitch': 16, 'Head.pitch': -34, 'Neck1.yaw': 22}))], f))
    return c.rig, acts


ROSTER['barrowback'] = (*ROSTER['barrowback'][:3], ('Neck1', 'Neck2'))
