# Part of build_foes.py: the folk that is not made of bark.


def rocks(b, paint, seed, sizes=(1., 1., 1.), segs=(10, 7), cracks=None):
    """A body of loose boulders, one or two for every bone. paint: names to choose from."""
    m, T, B = b.m, b.T, b.bulk
    k = [0]

    def rock(c, r, w, turn=(0, 0, 0)):
        k[0] += 1
        m.ellipsoid(c, r, paint[(k[0] * 7 + seed) % len(paint)], w, *segs, rot=rot(*turn), post=lump(.18 * min(r), seed + k[0] * 1.7, 1 / T))
    tr, ar, lg = sizes
    x = .15 * T * B * tr
    rock(V(0, 0, b.hz), (x * .95, x * .72, .09 * T), {'Hips': 1})
    rock(b.chest.lerp(b.top, .1), (x * .9, x * .75, .1 * T), {'Hips': .4, 'Chest': .6}, (0, 0, 20))
    rock(b.chest.lerp(b.top, .75), (x * 1.32, x * .95, .125 * T), {'Chest': 1}, (12, 0, 0))
    for s, sx in SIDES:
        j, A, F, H = b.J[s], {f'Arm{s}': 1}, {f'Fore{s}': 1}, {f'Hand{s}': 1}
        r = .058 * T * B * ar
        rock(j['a'] + V(sx * r * .3, 0, r * .3), (r * 1.4, r * 1.35, r * 1.2), {'Chest': .35, f'Arm{s}': .65}, (0, sx * 20, 0))
        rock(j['a'].lerp(j['b'], .62), (r * .92, r * .92, .085 * T), A, (6, sx * -10, 0))
        rock(j['b'].lerp(j['c'], .45), (r * 1.3, r * 1.25, .1 * T), F, (-16, 0, sx * 14))
        rock(j['c'].lerp(j['d'], .5), (r * 1.25, r * 1.3, r * 1.15), H, (0, 0, sx * 30))
        for q in range(3): rock(j['d'] + V((q - 1) * r * .8, -r * .5, -r * .2), (r * .45, r * .55, r * .5), H)
        r = .062 * T * B * lg
        rock(j['h'].lerp(j['k'], .45), (r * 1.05, r * 1.1, (j['h'].z - j['k'].z) * .56), {f'Leg{s}': 1})
        rock(j['k'].lerp(j['n'], .45), (r * 1.15, r * 1.1, (j['k'].z - j['n'].z) * .6), {f'Shin{s}': 1})
        rock(V(j['n'].x, j['n'].y - .035 * T, .035 * T), (r * 1.35, .085 * T * B * .8, .042 * T), {f'Foot{s}': 1})
    if cracks:
        m.ellipsoid(b.chest.lerp(b.top, .4), (x * 1.0, x * .72, .15 * T), cracks, {'Chest': 1}, 12, 8)
        for s, sx in SIDES:
            j = b.J[s]
            for q, w in ((j['b'], {f'Arm{s}': .5, f'Fore{s}': .5}), (j['c'], {f'Fore{s}': .5, f'Hand{s}': .5}), (j['k'], {f'Leg{s}': .5, f'Shin{s}': .5})):
                m.ellipsoid(q, (.044 * T * B, .044 * T * B, .044 * T * B), cracks, w, 8, 6)
    return rock


@foe(3.3, 1.1)
def deckhand():
    # The anchor has a bone of its own. The game moves it when it flies (Foe.Fling), and the chain follows.
    b = Folk('deckhand', 2.02, hunch=.62, bulk=1.18, arm=1.12, leg=.95, extra=lambda b: [('Anchor', b.fist() + V(0, -.42, 0), b.fist() + V(0, -.62, 0), 'HandR', True)])
    m, T = b.m, b.T
    colors = dict(Coat='5f8f86', Pale='a9c4ae', Dark='22383f', Shirt='c9bfa3', Stripe='36536b', Rope='a98f5c', Iron='4d5560', Rust='8d4c30', Coral='d9705f', Barnacle='cfd2c4', Weed='4b6b34', Glow='9ff4d8', Wood='5d4433')
    b.body(torso=['Stripe', 'Shirt', 'Stripe', 'Shirt', 'Coat'], arms='Coat', legs='Stripe', belly=1.18, ra=.036, rl=.044, feet='Dark', hands=1.3)
    C, H, n = {'Chest': 1}, {'Head': 1}, b.neck
    m.ellipsoid(n + V(0, -.03, .1), (.125, .15, .14), 'Coat', H, 12, 9, post=lump(.012, 3))
    m.ellipsoid(n + V(0, -.12, .03), (.1, .09, .06), 'Pale', H, 10, 6)                 # a jaw that hangs
    for k in range(6): blade(m, n + V((k - 2.5) * .032, -.17, .04), n + V((k - 2.5) * .045, -.2, -.13 - .05 * ((k * 5) % 3)), .016, .012, 'Weed' if k % 2 else 'Pale', H)
    m.ellipsoid(n + V(.05, -.155, .125), (.035, .025, .035), 'Glow', H, 9, 6)
    m.ellipsoid(n + V(-.055, -.16, .115), (.04, .02, .036), 'Barnacle', H, 8, 5)
    m.tube([(n + V(0, 0, .19), .16, .17, H), (n + V(0, 0, .205), .165, .175, H), (n + V(0, .01, .22), .1, .11, H), (n + V(0, .02, .3), .085, .09, H)], ['Dark', 'Dark', 'Rust'], 12, ref=(1, 0, 0))
    band(m, n + V(0,.012,.246), V(0,.1,1), .106, .04, 'Stripe', H, 'Rope', 18)
    jewel(m, n + V(0,-.096,.245), .027, 'Rope', 'Barnacle', H, segs=8)
    for sx in (-1,1):
        q = b.top + V(sx*.22, -.09, .02)
        frond(m, q, b.top + V(0, -.275, -.35), V(1,0,0), .089, V(0,-.055,0), 'Stripe', C, 'Rope')
        frond(m, q, b.top + V(sx*.12,.45,-.71), V(1,0,0), .105, V(0,.21,0), 'Stripe', {'Mantle':1}, 'Shirt')
        for k in range(3):
            q = n + V(sx*(.065+.024*k),-.174+.014*k,.034)
            fang(m, q, q+V(sx*.05,-.025,-.14), q+V(sx*.03,-.05,-.22-.055*k), .025, 'Weed', H, 'Pale')
    sash = {'Hips':.74,'Chest':.26}
    band(m, V(0,-.02,b.hz+.13), V(0,-.15,1), .367, .115, 'Dark', sash, 'Rope', 22, .86)
    jewel(m, V(0,-.335,b.hz+.09), .064, 'Rust', 'Iron', sash, segs=8)
    for s, sx in SIDES:
        j = b.J[s]
        band(m,j['a'].lerp(j['b'],.2), j['b']-j['a'], .126, .172, 'Shirt', {f'Arm{s}':1}, 'Stripe', 16)
        band(m,j['b'].lerp(j['c'],.61), j['c']-j['b'], .087, .112, 'Iron', {f'Fore{s}':1}, 'Rust')
        band(m,j['k'].lerp(j['n'],.71), j['n']-j['k'], .112, .18, 'Dark', {f'Shin{s}':1}, 'Rope')
    for k, (dx, dy, dz) in enumerate(((.2, .1, .1), (-.12, .19, .14), (-.24, .02, .06), (.06, .23, .0), (.27, -.03, -.04))):
        q = b.top + V(dx, dy * .8, dz - .03)
        for u in range(3): blade(m, q, q + V(dx * .5 + .05 * (u - 1), dy * .5, .17 - .02 * u), .02, .02, 'Coral', C)
        m.ellipsoid(q, (.04, .035, .04), 'Barnacle', C, 7, 5)
    for k in range(9):
        a = TAU * k / 9
        d = V(cos(a) * .2, sin(a) * .17, 0)
        blade(m, V(0, 0, b.hz + .08) + d, V(0, 0, b.hz - .3 - .06 * (k % 3)) + d * 1.3, .05, .008, 'Rope' if k % 3 else 'Weed', {'Hips': 1}, across=V(-d.y, d.x, 0))
    # The anchor hangs from the right hand, its chain is wound around the arm.
    f, W = b.fist(), {'Anchor': 1}
    for k in range(4): m.tube([(b.J['R']['b'].lerp(b.J['R']['c'], .25 * k + .1), .062, .062, {'ForeR': 1}), (b.J['R']['b'].lerp(b.J['R']['c'], .25 * k + .2), .062, .062, {'ForeR': 1})], 'Iron', 8)
    m.tube([(f + V(0, -.02, 0), .012, .012, {'HandR': 1}), (f + V(0, -.42, 0), .012, .012, W)], 'Iron', 6)
    for k in range(14):
        t = k / 13
        m.ellipsoid(f + V(0, -.05 - .028 * k, 0), (.026 if k % 2 else .013, .055, .013 if k % 2 else .026), 'Iron', {'HandR': 1 - t + 1e-4, 'Anchor': t + 1e-4}, 7, 5)
    q = f + V(0, -.42, 0)
    for t in (.08,.14,.52):
        band(m, q + V(0,-t,0), V(0,-1,0), .049, .04, 'Rope', W, 'Rust')
    m.tube([(q, .03, .03, W), (q + V(0, -.62, 0), .035, .035, W)], 'Iron', 8)
    m.tube([(q + V(-.2, -.06, 0), .022, .022, W), (q + V(.2, -.06, 0), .022, .022, W)], 'Wood', 7, ref=(0, 0, 1))
    for sx in (-1, 1):
        m.tube([(q + V(0, -.62, 0), .045, .04, W), (q + V(sx * .18, -.56, 0), .036, .032, W), (q + V(sx * .3, -.4, 0), .026, .024, W)], 'Rust', 8, ref=(0, 0, 1))
        blade(m, q + V(sx * .25, -.46, 0), q + V(sx * .37, -.24, 0), .06, .02, 'Iron', W, across=V(0, 0, 1))
    b.done(colors)
    acts = b.clips({'ArmR.pitch': -18, 'ArmR.side': 14, 'ForeR.pitch': -12, 'HandR.pitch': 58, 'ArmL.pitch': 4}, walk=1.1, run=2.7, heavy=.9, sway=2.)

    @acts.add('Whirl', 96)       # twice around the head until frame 48, off it goes on 52, and it hauls it in until 90
    def whirl(f):
        i0, a = b.idle(0), TAU * (f - 8) / 20
        up = P(b.base, b.step(-.03, .05), {'Chest.yaw': -10, 'ArmR.pitch': -164, 'ArmR.side': 6, 'ForeR.pitch': -10, 'HandR.pitch': 70, 'ArmL.pitch': -30, 'ArmL.side': -40})
        off = P(b.base, b.step(.3, .08), {'Chest.yaw': 32, 'Chest.pitch': 20, 'Head.yaw': -26, 'Head.pitch': -8, 'ArmR.pitch': -84, 'ArmR.side': 0, 'ForeR.pitch': 0, 'HandR.pitch': 84, 'ArmL.pitch': 30})
        haul = P(b.base, b.step(.1, .12), {'Hips.pitch': -8, 'Chest.pitch': 10, 'ArmR.pitch': -58, 'ForeR.pitch': -40, 'HandR.pitch': 50, 'ArmL.pitch': -70, 'ArmL.side': 14, 'ForeL.pitch': -10})
        p = rk.sample([(0, i0, 'out'), (9, up), (47, up, 'in'), (52, off, 'out'), (60, off, 'smooth'), (68, haul), (84, haul), (96, i0)], f)
        go, pull = smoothstep(6, 11, f) * (1 - smoothstep(45, 49, f)), smoothstep(64, 68, f) * (1 - smoothstep(84, 90, f))
        return add(p, {'ArmR.side': 16 * go * cos(a), 'ArmR.pitch': 14 * go * sin(a) - 16 * pull * sin(f * .75), 'ArmL.pitch': 16 * pull * sin(f * .75), 'HandR.side': 62 * go * cos(a), 'HandR.pitch': 62 * go * sin(a), 'Chest.side': -6 * go * cos(a), 'Chest.pitch': -5 * pull * sin(f * .75)})

    b.blow('Kick', 30, [(9, {'Hips.pitch': -10, 'Chest.pitch': 6, 'FL.free': 1, 'FL.y': .1, 'FL.z': .34, 'hips.x': -.06}), (13, {'Hips.pitch': -20, 'Chest.pitch': 10, 'FL.free': 1, 'FL.y': -.62, 'FL.z': .42, 'hips.x': -.06, 'hips.y': -.06}, 'out'), (17, {'Hips.pitch': -16, 'Chest.pitch': 10, 'FL.free': 1, 'FL.y': -.55, 'FL.z': .36, 'hips.x': -.06})])
    return b.rig, acts


@foe(3.8, 1.35)
def sentinel():
    b = Folk('sentinel', 2.55, hunch=.14, bulk=1.0, arm=1.08, legs=False, neck=.07)
    m, T = b.m, b.T
    colors = dict(Coat='2f2b45', Dark='17142a', Pale='7a74a8', Steel='8a8fb0', Edge='c9cdf0', Glow='a58bff', Gold='a88a4a')
    C, H, n = {'Chest': 1}, {'Head': 1}, b.neck
    w = lambda p: {'Hips': 1 - smoothstep(b.hz - .1, b.top.z, p.z) + 1e-4, 'Chest': smoothstep(b.hz - .1, b.top.z - .2, p.z) + 1e-4}
    # A cuirass with nobody in it, and a robe that ends in rags above the ground.
    m.tube([(V(0, 0, b.hz - .05), .17, .14, w), (b.chest, .17, .14, w), (b.top + V(0, 0, -.18), .27, .2, C), (b.top + V(0, 0, .02), .19, .15, C)], ['Dark', 'Steel', 'Steel'], 14, ref=(1, 0, 0), cap1=False)
    m.ellipsoid(b.top + V(0, 0, -.02), (.16, .12, .05), 'Glow', C, 10, 5)
    m.box(b.top + V(0, -.2, -.17), (.05, .03, .34), 'Gold', C, rot=rot(-12))
    m.tube([(V(0, 0, b.hz + .04), .19, .16, w), (V(0, .02, b.hz - .35), .26, .23, {'Hips': 1}), (V(0, .06, b.hz - .72), .33, .31, {'Hips': 1})], ['Coat', 'Dark'], 16, ref=(1, 0, 0), cap1=False, shape=lambda p, c, a, i: p + (p - c) * .12 * sin(a * 4))
    for k in range(16):
        a = TAU * k / 16
        d = V(cos(a) * .32, sin(a) * .3, 0)
        q = V(0, .06, b.hz - .68) + d
        blade(m, q, q + d * .25 + V(0, .06, -.26 - .13 * ((k * 5) % 4)), .062, .01, 'Dark' if k % 2 else 'Coat', {'Hips': 1}, across=V(-d.y, d.x, 0))
    for s, sx in SIDES:
        j = b.J[s]
        A = {f'Arm{s}': .7, 'Chest': .3}
        for k in range(3): blade(m, j['a'] + V(-sx * .05, 0, .08 - .05 * k), j['a'] + V(sx * (.34 - .05 * k), .02, .17 - .16 * k), .13 - .015 * k, .035, 'Steel', A, 'Edge', across=V(0, 1, 0))
        m.tube([(j['a'].lerp(j['b'], .35), .05, .05, {f'Arm{s}': 1}), (j['b'], .06, .06, {f'Arm{s}': .5, f'Fore{s}': .5}), (j['b'].lerp(j['c'], .5), .075, .075, {f'Fore{s}': 1}), (j['c'], .06, .06, {f'Fore{s}': 1})], ['Coat', 'Steel', 'Steel'], 9)
        m.ellipsoid(j['b'].lerp(j['a'], .5), (.035, .035, .09), 'Glow', {f'Arm{s}': 1}, 7, 5)
        m.ellipsoid(j['c'].lerp(j['d'], .5), (.055, .065, .085), 'Steel', {f'Hand{s}': 1}, 8, 6)
    m.tube([(n + V(0, .0, -.02), .1, .11, H), (n + V(0, -.02, .12), .135, .15, H), (n + V(0, 0, .3), .1, .12, H), (n + V(0, .05, .46), .03, .035, H)], 'Steel', 12, ref=(1, 0, 0))
    m.box(n + V(0, -.155, .14), (.035, .03, .3), 'Dark', H)
    m.box(n + V(0, -.15, .19), (.21, .025, .04), 'Dark', H)
    for sx in (-1, 1): m.ellipsoid(n + V(sx * .055, -.16, .19), (.034, .014, .014), 'Glow', H, 8, 5)
    for k in range(6): blade(m, n + V(0, .02 + .025 * k, .43 - .05 * k), n + V(0, .2 + .05 * k, .62 - .11 * k), .02, .035, 'Pale', H, across=V(0, .6, 1))
    f, W = b.fist(), {'HandR': 1}
    m.tube([(f + V(0, .95, 0), .02, .02, W), (f + V(0, -1.0, 0), .022, .022, W)], 'Dark', 8)
    blade(m, f + V(0, -.98, 0), f + V(0, -1.72, 0), .016, .06, 'Edge', W, 'Steel')
    blade(m, f + V(0, -1.08, .02), f + V(0, -1.3, .44), .018, .16, 'Steel', W, 'Edge', across=V(1, 0, 0))
    blade(m, f + V(0, -1.08, -.02), f + V(0, -1.2, -.22), .015, .05, 'Steel', W, across=V(1, 0, 0))
    m.ellipsoid(f + V(0, -1.0, 0), (.045, .06, .045), 'Glow', W, 8, 6)
    for sx in (-1,1):
        for k in range(3):
            q = b.top + V(.06*sx, -.21, -.12-.085*k)
            blade(m, q, q+V(sx*(.24-.04*k),.09,.15), .047, .014, 'Pale', C, 'Gold', V(0,0,1))
        q = b.top + V(.15*sx,.05,0)
        frond(m, q, q+V(.44*sx,.46,-1.66), V(1,0,0), .21, V(.13*sx,.23,0), 'Coat', {'Mantle':1}, 'Pale', 'Gold')
        fang(m, n+V(.08*sx,0,.16), n+V(.18*sx,.02,.29), n+V(.22*sx,.16,.56), .062, 'Pale', H, 'Edge')
        band(m, b.J['L' if sx>0 else 'R']['c'], V(0,.2,1), .086, .115, 'Pale', {'ForeL' if sx>0 else 'ForeR':1}, 'Gold')
    band(m, b.chest, V(0,0,1), .19, .11, 'Pale', w, 'Gold', 20, .84)
    jewel(m, b.top + V(0,-.222,-.17), .085, 'Gold', 'Glow', C, 1.7, 6)
    jewel(m, n + V(0,-.136,.29), .036, 'Gold', 'Glow', H, 1.7, 6)
    for t in (-1.,-.9,.51,.8):
        band(m, f+V(0,t,0), V(0,1,0), .036, .086, 'Gold', W, 'Edge')
    b.done(colors)
    acts = b.clips({'ArmR.pitch': -30, 'ArmR.side': 16, 'ForeR.pitch': -20, 'HandR.pitch': -34, 'ArmL.side': -22, 'ArmL.pitch': 8, 'hips.z': 0}, walk=1.6, run=3.8, runs=True)
    b.smash('Cut', 54, 25, 30, sink=.16)

    @acts.add('Kneel', 90)       # leaning on its weapon, the light in it is low
    def kneel(f):
        k = P(b.base, {'hips.z': -.62, 'Chest.pitch': 26, 'Head.pitch': 26, 'ArmR.pitch': -58, 'ArmR.side': 6, 'ForeR.pitch': -30, 'HandR.pitch': 4, 'ArmL.pitch': -30, 'ArmL.side': -8})
        return add(rk.sample([(0, b.idle(0), 'out'), (12, k), (74, k), (90, b.idle(0))], f), {'Chest.pitch': 2 * sin(f * .16), 'hips.z': .01 * sin(f * .16)})
    return b.rig, acts


@foe(3.8, 1.25)
def golem():
    b = Folk('golem', 2.45, hunch=.95, bulk=1.75, arm=1.28, leg=.72, neck=-.02)
    m, T = b.m, b.T
    colors = dict(Coat='3b3a42', Dark='26242b', Pale='55525c', Ash='6d6768', Glow='ff7a2a', Hot='c9391b')
    rock = rocks(b, ['Coat', 'Dark', 'Pale', 'Coat', 'Ash'], 3, (1., 1.15, 1.1), cracks='Glow')
    H, C, n = {'Head': 1}, {'Chest': 1}, b.neck
    m.ellipsoid(n + V(0, -.06, .07), (.15, .15, .12), 'Glow', H, 10, 7)
    rock(n + V(0, -.02, .15), (.2, .2, .11), H, (10, 0, 0))
    rock(n + V(0, -.06, -.02), (.17, .18, .07), H)
    for sx in (-1, 1): m.spike(n + V(sx * .1, 0, .2), (.05, 0, 0), (0, .05, 0), n + V(sx * .2, .08, .44), 'Ash', H)
    # The core lies open between the shoulder blades.
    q = b.chest.lerp(b.top, .72) + V(0, .3, .04)
    m.ellipsoid(q, (.17, .12, .19), 'Glow', C, 12, 8)
    for k in range(7):
        a = TAU * k / 7
        d = V(cos(a), 0, sin(a))
        m.spike(q + d * .19 + V(0, -.02, 0), (.05 * d.z + .01, 0, -.05 * d.x), (0, .06, 0), q + d * .24 + V(0, .2, .05), 'Dark', C)
    for k in range(5): m.spike(b.top + V((k - 2) * .17, .06 + .05 * (k % 2), .06), (.06, 0, 0), (0, .06, 0), b.top + V((k - 2) * .24, .24, .36 - .05 * abs(k - 2)), 'Coat' if k % 2 else 'Ash', C)
    # Broken basalt rim, hot vents and a lower jaw visible over the chest.
    eye = n + V(0,-.38,.15)
    rock(eye + V(0,.04,.12), (.283,.23,.105), H, (5,0,0))
    rock(eye + V(0,0,-.11), (.22,.198,.093), H)
    for s, sx in SIDES:
        jewel(m, eye + V(.107*sx,-.166,.005), .096, 'Dark', 'Glow', H, .66, 8)
        blade(m, eye+V(.014*sx,-.194,.035),eye+V(.28*sx,-.13,.14),.04,.033,'Dark',H,across=V(0,0,1))
        j = b.J[s]
        for k in range(3):
            q = j['a'] + V(sx*(.15+.101*k),.035*k,.195-.075*k)
            fang(m, q, q+V(.12*sx,.08,.17), q+V(.26*sx,.18,.39-.042*k), .11, 'Pale', {f'Arm{s}':1}, 'Ash')
        for t in (.34, .68):
            band(m, j['b'].lerp(j['c'],t), j['c']-j['b'], .375, .076, 'Hot', {f'Fore{s}':1}, 'Dark', 10)
        for k in range(3):
            q = eye + V(sx*(.03+.048*k),-.179,-.122)
            fang(m, q, q+V(0,-.02,.021), q+V(0,-.02,.046), .021, 'Hot', H, 'Glow')
    b.done(colors, 34)
    acts = b.clips({'ArmL.side': -16, 'ArmR.side': 16, 'ArmL.pitch': -14, 'ArmR.pitch': -14}, walk=1.0, run=2.2, heavy=1.2, nod=.7)
    up = P(b.step(-.05, -.01), {'Chest.pitch': -24, 'Head.pitch': 12, 'ArmR.pitch': -168, 'ArmL.pitch': -168, 'ArmL.side': 6, 'ArmR.side': -6, 'ForeL.pitch': -20, 'ForeR.pitch': -20})
    down = P(b.step(.16, .17), {'Hips.pitch': 12, 'Chest.pitch': 44, 'Head.pitch': -34},
             b.arm('R',-93,1,13,-28,-4,0), b.arm('L',-93,-1,-13,-28,-4,0))
    # The fists are stuck from frame 36 to 78.
    b.blow('Smash', 96, [(20, up), (30, P(up, {'Chest.pitch': -30}), 'in3'), (36, down, 'out'), (46, down), (54, P(down, {'Chest.pitch': 32, 'hips.y': .02})), (60, down), (68, P(down, {'Chest.pitch': 30, 'hips.y': .04})), (74, down), (82, P(b.step(0, .04), {'Chest.pitch': -12, 'ArmR.pitch': -30, 'ArmL.pitch': -30}))])
    b.blow('Sweep', 50, [(16, P(b.step(-.04, .06), {'Chest.yaw': -52, 'Head.yaw': 48, 'ArmR.pitch': -70, 'ArmR.sweep': -50, 'ArmL.pitch': -20})), (20, P(b.step(-.04, .06), {'Chest.yaw': -56, 'Head.yaw': 50, 'ArmR.pitch': -70, 'ArmR.sweep': -54, 'ArmL.pitch': -20}), 'in'),
                        (26, P(b.step(.2, .1), {'Chest.yaw': 50, 'Head.yaw': -36, 'ArmR.pitch': -72, 'ArmR.sweep': 44, 'Chest.pitch': 14}), 'out'), (32, P(b.step(.2, .1), {'Chest.yaw': 56, 'Head.yaw': -40, 'ArmR.pitch': -68, 'ArmR.sweep': 48, 'Chest.pitch': 14}))])
    return b.rig, acts


@foe(1.3, .38)
def cinderling():
    b = Folk('cinderling', .72, hunch=.9, bulk=1.25, arm=1.25, leg=.75, neck=.0)
    m, T = b.m, b.T
    colors = dict(Coat='4a3533', Dark='2a2024', Pale='8a4a34', Glow='ffa227', Flame='ff5a1f')
    b.body(torso=['Dark', 'Coat', 'Pale', 'Coat', 'Dark'], belly=1.15, ra=.034, rl=.042, feet='Dark', hands=1.3)
    H, n = {'Head': 1}, b.neck
    m.ellipsoid(n + V(0, -.02, .06), (.1, .105, .1), 'Coat', H, 12, 8, post=lump(.01, 5))
    for sx in (-1, 1): m.ellipsoid(n + V(sx * .042, -.105, .08), (.026, .018, .03), 'Glow', H, 8, 5)
    m.box(n + V(0, -.115, .025), (.09, .02, .014), 'Glow', H)
    for k in range(9):
        a = k * 2.4
        q = n + V(.05 * cos(a), .02 + .05 * sin(a), .13)
        frond(m, q, q + V(.05*cos(a), .05*sin(a)+.04, .14+.055*(k%3)), V(-sin(a),cos(a),0),
              .043, V(.036*cos(a),.036*sin(a),0), 'Glow' if k%3 else 'Flame', {'Flame':1}, 'Flame')
    for s, sx in SIDES:
        j = b.J[s]
        band(m, j['b'].lerp(j['c'], .4), j['c']-j['b'], .038, .041, 'Dark', {f'Fore{s}':1}, 'Glow')
        blade(m, n+V(.01*sx,-.124,.101), n+V(.105*sx,-.067,.124), .014, .012, 'Dark', H, across=V(0,0,1))
        for k in range(3):
            q = j['a'] + V(.016*sx*k, 0, .018-.01*k)
            fang(m, q, q+V(.02*sx,0,.025), q+V(.038*sx,.02,.061-.012*k), .018, 'Dark', {f'Arm{s}':1}, 'Flame')
    q = b.chest.lerp(b.top, .5) + V(0, -.1, 0)
    for k in range(4): m.box(q + V(.02 * (k % 2) - .01, .002, .05 - .035 * k), (.07 - .012 * k, .014, .012), 'Glow', {'Chest': 1}, rot=rot(0, 20 * (-1) ** k, 0))
    b.done(colors)
    acts = b.clips(None, walk=1.6, run=4.8, nod=1.8)

    @acts.add('Burst', 40)       # it holds its breath and swells; the end comes on frame 36
    def burst(f):
        k = f / 36
        p = P(b.base, {'hips.z': -.05 + .03 * k, 'Chest.pitch': -18 * min(1, k * 1.6), 'Head.pitch': -22 * min(1, k * 1.6), 'ArmL.side': -30 - 50 * k, 'ArmR.side': 30 + 50 * k, 'ForeL.pitch': -30, 'ForeR.pitch': -30, 'Chest.scale': .55 * smoothstep(0, 1, k), 'Head.scale': .1 * k})
        return add(p, {'hips.x': .012 * k * sin(f * 2.6), 'Chest.side': 5 * k * sin(f * 2.2)})
    return b.rig, acts


ROSTER['cinderling'] = (*ROSTER['cinderling'][:3], ('Chest', 'Head'))


@foe(13., 4.7)
def ninth():
    b = Folk('ninth', 9.2, hunch=.42, bulk=1.12, arm=1.22, leg=.95, neck=.0)
    m, T = b.m, b.T
    colors = dict(Coat='7d7f80', Dark='55585d', Pale='9a9c96', Moss='66803a', Turf='8a9a3e', Glow='8fe0ff')

    def menhir(a, c, wide, deep, w, seed, mat='Coat', top=.62, turn=0.):
        """A standing stone between two points: four-sided, narrower at one end, with moss on its shoulder."""
        d = (c - a)
        u = d.normalized()
        side = V(cos(rad(turn)), sin(rad(turn)), 0)
        side = (side - u * side.dot(u)).normalized()
        fwd = u.cross(side)
        rings = []
        for t, k in ((0, .8), (.12, 1.), (.55, .95), (.9, top), (1., top * .6)): rings.append((a + d * t, k))
        ids = []
        for i, (c_, k) in enumerate(rings):
            ring = []
            for x, y in ((-1, -.72), (.1, -1), (1, -.7), (.92, .75), (-.1, 1), (-1, .7)):
                q = c_ + side * x * wide * k + fwd * y * deep * k
                q += V(rk.bumps(q * .5 + V(seed, 0, 0), .09 * wide), rk.bumps(q * .5 + V(0, seed, 0), .09 * wide), rk.bumps(q * .4 + V(0, 0, seed), .08 * wide))
                ring.append(m.vert(q, w))
            ids.append(ring)
        mid = a.lerp(c, .5)
        for i in range(4):
            for j in range(6):
                k = (j + 1) % 6
                m.face([ids[i][j], ids[i][k], ids[i + 1][k], ids[i + 1][j]], ['Dark', mat, mat, 'Pale'][i] if j % 3 else mat, outward=mid)
        m.face(ids[0], 'Dark', outward=mid)
        m.face(ids[4], 'Moss' if u.z > .3 else mat, outward=mid)
    C, H = {'Chest': 1}, {'Head': 1}
    menhir(V(0, .1, b.hz - .7), V(0, 0, b.hz + .9), 1.15, .8, {'Hips': 1}, 1, 'Dark', .9)
    menhir(b.chest + V(0, .3, -.5), b.top + V(0, .25, .35), 1.75, .95, C, 2, 'Coat', .86)
    menhir(b.chest + V(-.6, -.5, -.2), b.top + V(-1.05, -.35, .25), .55, .4, C, 3, 'Pale')
    menhir(b.chest + V(.65, -.5, -.3), b.top + V(1.1, -.35, .15), .55, .4, C, 4, 'Coat')
    m.ellipsoid(b.chest.lerp(b.top, .5) + V(0, -.55, 0), (.42, .3, .62), 'Glow', C, 12, 8)
    # The head is the smallest stone, with a line of light where the lichen was.
    menhir(b.neck + V(0, 0, -.35), b.neck + V(0, -.15, 1.35), .58, .5, H, 5, 'Pale', .7)
    m.box(b.neck + V(0, -.56, .62), (.62, .1, .11), 'Glow', H)
    # Concentric lintels around the core, with moss growing through the joints.
    core = b.chest.lerp(b.top,.5) + V(0,-.78,0)
    jewel(m, core, .64, 'Dark', 'Glow', C, 1.31, 8)
    for i in range(12):
        a = TAU*i/12
        q = core + V(.79*cos(a), .045, .99*sin(a))
        m.box(q, (.25,.34,.38), 'Pale' if i%3 else 'Moss', C, rot=rot(0,-30*i,0))
    diamond(m, b.neck+V(0,-.43,1.), .16, .22, 'Moss', H, .095)
    for s, sx in SIDES:
        j = b.J[s]
        menhir(j['a'] + V(sx * -.15, 0, .55), j['b'] + V(0, 0, -.1), .62, .55, {f'Arm{s}': 1}, 6 + sx, 'Coat', .7, 20 * sx)
        menhir(j['c'] + V(0, 0, -.55), j['b'] + V(sx * .1, .1, .25), .72, .62, {f'Fore{s}': 1}, 9 + sx, 'Pale', .62)
        m.ellipsoid(j['d'] + V(0, 0, .1), (.78, .8, .72), 'Dark', {f'Hand{s}': 1}, 8, 6, post=lump(.12, sx, .3))
        for k in (-1,0,1):
            q = j['d'] + V(.42*k,-.48,.1)
            menhir(q+V(0,0,.32), q+V(0,-.13,-.58), .214, .32, {f'Hand{s}':1}, k+4, 'Coat', .87, k*6)
        for t in (.28,.74):
            band(m, j['b'].lerp(j['c'],t), j['c']-j['b'], .63 if t<.5 else .761, .21, 'Dark', {f'Fore{s}':1}, 'Moss', 9)
        for k in range(6):
            q = j['a'] + V(.35*sx*cos(k),-.34+.24*sin(k),.49)
            m.ellipsoid(q, (.29,.28,.17), 'Moss', {f'Arm{s}':1}, 9, 6, post=lump(.056,k))
        for q, w in ((j['b'], {f'Arm{s}': .5, f'Fore{s}': .5}), (j['k'], {f'Leg{s}': .5, f'Shin{s}': .5})): m.ellipsoid(q, (.34, .34, .34), 'Glow', w, 9, 6)
        menhir(j['h'] + V(0, 0, .3), j['k'] + V(0, 0, .05), .62, .55, {f'Leg{s}': 1}, 12 + sx, 'Coat', .72)
        menhir(V(j['n'].x, j['n'].y, .3), j['k'] + V(0, -.05, .25), .7, .62, {f'Shin{s}': 1}, 15 + sx, 'Coat', .66)
        m.ellipsoid(V(j['n'].x, j['n'].y - .35, .3), (.75, 1.05, .36), 'Dark', {f'Foot{s}': 1}, 9, 6, post=lump(.1, sx * 3, .3))
        for k in range(12):
            q = j['a'] + V(sx * .1 + .5 * cos(k * 2.4), .45 * sin(k * 2.4), .62)
            m.spike(q, (.05, 0, 0), (0, .05, 0), q + V(.12 * cos(k * 3.1), .1 * sin(k), .42 + .1 * (k % 3)), 'Turf', {f'Arm{s}': 1})
    b.done(colors, 30)
    acts = b.clips({'ArmL.side': -8, 'ArmR.side': 8}, walk=1.9, run=3., heavy=1.4, nod=.6, runs=False, long=90)
    for name, side in (('FistR', 1), ('FistL', -1)):
        A, B_ = ('R', 'L') if side > 0 else ('L', 'R')
        up = {'hips.z': -.1, 'Chest.yaw': -26 * side, 'Chest.pitch': -12, 'Head.yaw': 24 * side, f'Arm{A}.pitch': -158, f'Arm{A}.side': 10 * side, f'Fore{A}.pitch': -26, f'Arm{B_}.pitch': -10}
        hit = P(b.step(.14, .17), {'Hips.pitch': 12, 'Chest.yaw': 24 * side, 'Chest.pitch': 40, 'Head.pitch': -34, 'Head.yaw': -20 * side, f'Arm{A}.pitch': -80, f'Arm{A}.side': -5 * side, f'Arm{A}.sweep': 2*side, f'Fore{A}.pitch': -6, f'Arm{B_}.pitch': 20})
        # Down on frame 46; the arm stays in the ground until 106.
        b.blow(name, 130, [(26, up), (38, P(up, {'Chest.pitch': -18}), 'in'), (46, hit, 'out'), (54, P(hit, {'Chest.pitch': 38}), 'smooth'), (106, hit), (118, P(up, {'Chest.pitch': 4, f'Arm{A}.pitch': -50}))])
    low = P(b.step(0, .2), {'Hips.pitch': 16, 'Chest.pitch': 40, 'Head.pitch': -36, 'ArmL.pitch': 20})
    b.blow('Sweep', 100, [(26, P(low, {'Chest.yaw': -54, 'Head.yaw': 40, 'ArmR.pitch': -30, 'ArmR.side': 30, 'ArmR.sweep': -30})), (38, P(low, {'Chest.yaw': -60, 'Head.yaw': 44, 'ArmR.pitch': -34, 'ArmR.side': 26, 'ArmR.sweep': -40}), 'in'), (54, P(low, {'Chest.yaw': 56, 'Head.yaw': -34, 'ArmR.pitch': -44, 'ArmR.sweep': 40}), 'out'), (66, P(low, {'Chest.yaw': 60, 'Head.yaw': -36, 'ArmR.pitch': -40, 'ArmR.sweep': 44}))])
    grab = P(b.step(.05, .2), {'Hips.pitch': 14, 'Chest.pitch': 46, 'ArmL.pitch': -52, 'ArmR.pitch': -52, 'ArmL.side': 8, 'ArmR.side': -8, 'ForeL.pitch': -8, 'ForeR.pitch': -8})
    lift = {'Chest.pitch': -18, 'Head.pitch': 10, 'ArmL.pitch': -164, 'ArmR.pitch': -164, 'ArmL.side': 8, 'ArmR.side': -8, 'ForeL.pitch': -12, 'ForeR.pitch': -12}
    # A stone out of the ground on frame 26, overhead on 56, and gone on 78.
    b.blow('Hurl', 116, [(22, grab), (30, grab), (56, lift), (70, P(lift, {'Chest.pitch': -26}), 'in'), (78, P(b.step(.14, .06), {'Chest.pitch': 28, 'Head.pitch': -18, 'ArmL.pitch': -78, 'ArmR.pitch': -78, 'ForeL.pitch': 0, 'ForeR.pitch': 0}), 'out'), (90, P(b.step(.14, .06), {'Chest.pitch': 30, 'Head.pitch': -18, 'ArmL.pitch': -60, 'ArmR.pitch': -60}))])

    @acts.add('Asleep', 60, loop=True)       # one stone among others: everything folded in
    def asleep(f):
        T = b.T
        return P(b.base, {'hips.z': -.36 * T, 'Hips.pitch': -4, 'Chest.pitch': 34, 'Head.pitch': 40, 'ArmL.pitch': -36, 'ArmR.pitch': -36, 'ArmL.side': 12, 'ArmR.side': -12, 'ForeL.pitch': -70, 'ForeR.pitch': -70, 'FL.y': -.16 * T, 'FR.y': -.14 * T, 'hips.y': .04 * T})

    acts.add('Wake', 96)(lambda f: add(rk.sample([(0, asleep(0)), (14, asleep(0), 'smooth'), (46, P(b.base, {'hips.z': -.2 * T, 'Chest.pitch': 30, 'Head.pitch': 6, 'ArmL.side': -30, 'ArmR.side': 30})), (68, P(b.base, {'hips.z': 0, 'Chest.pitch': -16, 'Head.pitch': -16, 'ArmL.side': -46, 'ArmR.side': 46, 'ForeL.pitch': -40, 'ForeR.pitch': -40})), (82, P(b.base, {'Chest.pitch': -14, 'Head.pitch': -14, 'ArmL.side': -40, 'ArmR.side': 40})), (96, b.idle(0))], f),
                                           {'hips.x': .05 * sin(f * 1.9) * smoothstep(4, 14, f) * (1 - smoothstep(40, 60, f))}))
    return b.rig, acts
