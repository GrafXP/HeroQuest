# Part of build_foes.py: wings, blobs, plants, a light, a hound and a worm.


# ---- wings -------------------------------------------------------------------------------
def winged(name, K, colors, feathers=9, crest=5, neck=.34, clips=None, ragged=0.):
    """A big bird of prey. In flight the body hangs at hips; it stands on its feet on the ground."""
    col = rk.reset_scene().collection
    S = lambda *v: V(*v) * K
    high = .62
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', S(0, .08, high), S(0, .08, high + .1), 'Root', True), ('Neck', S(0, -.2, high + .1), S(0, -.2 - neck * .6, high + .1 + neck * .8), 'Hips', True)]
    n1 = S(0, -.2 - neck * .6, high + .1 + neck * .8)
    bones += [('Head', n1, n1 + S(0, -.2, -.02), 'Neck', True), ('Jaw', n1 + S(0, -.08, -.05), n1 + S(0, -.22, -.08), 'Head', True), ('Tail', S(0, .34, high), S(0, .8, high - .06), 'Hips', True)]
    ik = {}
    for s, sx in SIDES:
        a, b, c, d = S(.13 * sx, -.1, high + .1), S(.52 * sx, .0, high + .16), S(.98 * sx, -.08, high + .16), S(1.42 * sx, .06, high + .14)
        bones += [(f'Wing{s}', a, b, 'Hips', True), (f'Mid{s}', b, c, f'Wing{s}', True), (f'Tip{s}', c, d, f'Mid{s}', True)]
        h, k, n, f = S(.1 * sx, .08, high - .1), S(.12 * sx, -.02, high - .3), S(.12 * sx, .06, .06), S(.12 * sx, -.12, .01)
        bones += [(f'Leg{s}', h, k, 'Hips', True), (f'Shin{s}', k, n, f'Leg{s}', True), (f'Foot{s}', n, f, f'Shin{s}', True)]
        ik[f'F{s}'] = (f'Leg{s}', f'Shin{s}', f'Foot{s}', (.1 * sx, -1, 0))
    rig = FoeRig(name.capitalize(), bones, col, ik)
    m, B, N, H, T = Skin(name.capitalize() + 'Body'), {'Hips': 1}, {'Neck': 1}, {'Head': 1}, {'Tail': 1}
    m.banded([(S(0, -.24, high + .08), .07 * K, .08 * K, {'Hips': .6, 'Neck': .4}), (S(0, -.12, high + .06), .16 * K, .15 * K, B), (S(0, .08, high), .17 * K, .15 * K, B), (S(0, .26, high - .02), .11 * K, .11 * K, B), (S(0, .4, high - .02), .05 * K, .07 * K, {'Hips': .4, 'Tail': .6})],
             13, lambda i, a: 'Pale' if cos(a) < -.35 else 'Mark' if cos(a) > .9 else 'Coat')
    n0 = rig.head['Neck']
    m.tube([(n0 + S(0, .05, -.03), .1 * K, .1 * K, {'Hips': .5, 'Neck': .5}), (n0.lerp(n1, .5), .07 * K, .07 * K, N), (n1, .065 * K, .065 * K, {'Neck': .5, 'Head': .5})], 'Pale', 10, ref=(1, 0, 0))
    for k in range(9):
        a = TAU * k / 9
        d = V(cos(a), sin(a), 0)
        for row in range(2):
            frond(m, n0+S(0,0,.072-row*.056)+d*.067*K, n0+S(0,.02,-.1-row*.089)+d*(.17+.023*row)*K,
                  V(-d.y,d.x,0), .058*K, d*.043*K, 'Coat' if row else 'Pale', {'Neck':.5,'Hips':.5}, 'Mark' if k%2 else 'Pale')
    m.ellipsoid(n1 + S(0, -.06, .01), S(.078, .11, .08), 'Coat', H, 11, 8)
    m.tube([(n1 + S(0, -.14, .01), .05 * K, .055 * K, H), (n1 + S(0, -.24, -.0), .036 * K, .04 * K, H), (n1 + S(0, -.31, -.03), .02 * K, .022 * K, H)], 'Bill', 9, ref=(1, 0, 0), tip=(n1 + S(0, -.33, -.1), H))
    m.tube([(n1 + S(0, -.12, -.045), .035 * K, .02 * K, {'Jaw': 1}), (n1 + S(0, -.22, -.06), .022 * K, .014 * K, {'Jaw': 1})], 'Bill', 7, ref=(1, 0, 0), tip=(n1 + S(0, -.28, -.07), {'Jaw': 1}))
    for sx in (-1, 1):
        m.ellipsoid(n1 + S(.062 * sx, -.11, .03), S(.02, .026, .022), 'Glow', H, 8, 6)
        pupil(m, n1+S(.069*sx,-.131,.031), .01*K, H, aspect=1.36)
        for i in range(3):
            q = n1+S(.051*sx,-.126,.018-.022*i)
            frond(m, q, n1+S(.124*sx,.095,.056-.06*i), V(0,0,1), .033*K, S(.027*sx,0,-.008),
                  'Pale' if i==1 else 'Dark', H, 'Mark')
        m.ellipsoid(n1+S(.034*sx,-.217,.018), S(.006,.016,.006), 'Dark', H, 7, 4)
        blade(m, n1 + S(.05 * sx, -.17, .055), n1 + S(.09 * sx, .02, .11), .02 * K, .014 * K, 'Dark', H)
    for k in range(crest): blade(m, n1 + S(0, -.06 + .04 * k, .08), n1 + S(.03 * sin(k * 2), .1 + .09 * k, .3 - .05 * k), .024 * K, .014 * K, 'Mark' if k % 2 else 'Dark', H, across=V(0, .7, 1))
    for k in range(7):
        x = (k - 3) / 3
        q = S(.04 * x, .38, high - .02)
        frond(m, q, q+S(.29*x,.57-.12*abs(x)-ragged*.1*(k%2),-.05), V(1,0,0), .072*K,
              S(0,0,.037-.027*abs(x)), 'Dark' if k%2 else 'Coat', T, 'Mark')
    for s, sx in SIDES:
        a, b, c, d = rig.head[f'Wing{s}'], rig.head[f'Mid{s}'], rig.head[f'Tip{s}'], rig.tail[f'Tip{s}']
        A, M, E = {f'Wing{s}': 1}, {f'Mid{s}': 1}, {f'Tip{s}': 1}
        m.tube([(a + S(-.05 * sx, .02, -.02), .1 * K, .06 * K, {'Hips': .6, f'Wing{s}': .4}), (a.lerp(b, .5), .075 * K, .045 * K, A), (b, .06 * K, .04 * K, {f'Wing{s}': .5, f'Mid{s}': .5}), (b.lerp(c, .5), .05 * K, .035 * K, M), (c, .04 * K, .03 * K, {f'Mid{s}': .5, f'Tip{s}': .5}), (d, .02 * K, .016 * K, E)], ['Coat', 'Coat', 'Mark', 'Mark', 'Mark'], 9, ref=(0, 1, 0))
        # Coverts, then the long feathers, fingers at the end.
        for row, (long, mat, high_) in enumerate(((.26, 'Coat', .02), (.44, 'Pale', .005), (.62, 'Dark', -.01))):
            for k in range(feathers + 3 * row):
                t = (k + .5) / (feathers + 3 * row) * 3
                p, q, w = (a, b, A) if t < 1 else (b, c, M) if t < 2 else (c, d, E)
                u = t % 1
                root = p.lerp(q, u) + S(0, .02, high_)
                fan = max(0, t - 1.7) / 1.3
                L = long * (.8 + .45 * sin(pi * min(1, t / 2.6))) * (1 + ragged * .3 * sin(k * 5))
                way = V(sx * (.12 + 1.2 * fan ** 1.3), 1 - .75 * fan, -.04).normalized()
                # Outer vanes sweep out, inner coverts overlap the folded wing.
                across = V(-way.y, way.x, 0)
                tone = 'Mark' if k%5==0 and row==1 else mat
                tip = 'Mark' if row==2 and (k%3 or fan>.3) else 'Coat' if row else 'Dark'
                frond(m, root, root+way*L*K, across, (.088-.008*row)*K, S(.024*sx,.025,.037-.015*row),
                      tone, w, tip, 'Coat' if row==2 else None)
        h, kn, n, f = rig.head[f'Leg{s}'], rig.head[f'Shin{s}'], rig.head[f'Foot{s}'], rig.tail[f'Foot{s}']
        m.tube([(h + S(0, 0, .06), .08 * K, .09 * K, B), (h.lerp(kn, .6), .06 * K, .065 * K, {f'Leg{s}': 1}), (kn, .032 * K, .034 * K, {f'Leg{s}': .5, f'Shin{s}': .5})], 'Pale', 9)
        m.tube([(kn, .026 * K, .026 * K, {f'Shin{s}': 1}), (n, .022 * K, .022 * K, {f'Shin{s}': .5, f'Foot{s}': .5})], 'Bill', 7)
        for dx, dy in ((-.05, -.17), (0, -.2), (.05, -.17), (0, .1)):
            q = n + S(dx, dy * .6, -.035)
            m.tube([(n, .02 * K, .02 * K, {f'Foot{s}': 1}), (q, .017 * K, .017 * K, {f'Foot{s}': 1})], 'Bill', 6)
            m.spike(q, S(.014, 0, 0), S(0, 0, .014), n + S(dx * 1.4, dy * 1.05, -.055), 'Dark', {f'Foot{s}': 1})
    m.finalize(palette(**colors), rig.obj, col, sharp_angle=36)
    acts = rk.Actions()
    slow = math.sqrt(K)
    free = {'FL.free': 1, 'FR.free': 1, 'FL.y': .22 * K, 'FR.y': .22 * K, 'FL.z': .16 * K, 'FR.z': .16 * K, 'FL.toe': 60, 'FR.toe': 60}

    def fold(k=1.):         # the wrist comes forward, the feathers lie along the back
        p = {}
        for s, sx in SIDES: p |= {f'Wing{s}.sweep': 66 * sx * k, f'Wing{s}.side': 24 * sx * k, f'Mid{s}.sweep': -140 * sx * k, f'Tip{s}.sweep': 150 * sx * k}
        return p
    n = round(70 * slow)

    @acts.add('Idle', n, loop=True)         # sitting on the ground
    def idle(f):
        a = TAU * f / n
        return P(fold(), {'hips.z': .012 * K * sin(a), 'Neck.yaw': 12 * sin(a), 'Head.yaw': 16 * sin(a + .5), 'Head.side': 10 * sin(2 * a), 'Tail.pitch': 4 * sin(a)})
    fl = round(22 * slow)

    def beat(f, deep=1., lean=0.):
        a = TAU * f / fl
        stroke = a - .23*sin(2*a)   # float at the top, push quickly through the air
        recover = deep * (.5 + .5*cos(a))
        p = P(free, {'hips.z': -.078*K*deep*sin(a-.68), 'Hips.pitch': -6+lean+3*deep*cos(a),
                     'Neck.pitch': 34-5*deep*sin(a-.2), 'Head.pitch': -22+4*deep*sin(a-.62),
                     'Tail.pitch': 6+11*deep*sin(a-1.2), 'Tail.yaw': 4*deep*cos(a-.2)})
        for s, sx in SIDES:
            p |= {f'Wing{s}.side': -sx*deep*35*sin(stroke), f'Mid{s}.side': -sx*deep*26*sin(stroke-.62),
                  f'Tip{s}.side': -sx*deep*29*sin(stroke-1.33), f'Wing{s}.sweep': sx*(5+13*recover),
                  f'Mid{s}.sweep': -sx*27*recover, f'Tip{s}.sweep': sx*22*recover,
                  f'Mid{s}.twist': sx*10*deep*cos(a-.6), f'Tip{s}.twist': sx*18*deep*cos(a-1.1)}
        return p
    acts.add('Fly', fl, loop=True)(beat)
    acts.add('Hover', fl, loop=True)(lambda f: P(beat(f, 1.25), {'Hips.pitch': -46, 'Neck.pitch': 50, 'Head.pitch': 6, 'Tail.pitch': 30, 'FL.y': .0, 'FR.y': .0, 'FL.z': .05 * K, 'FR.z': .05 * K}))
    @acts.add('Glide', 60, loop=True)
    def glide(f):
        a = TAU*f/60
        return P(beat(0,0), {'WingL.side':-7+3*sin(a), 'WingR.side':7-3*sin(a),
            'TipL.side':-9+4*sin(2*a-.7), 'TipR.side':9-4*sin(2*a-.5), 'Hips.side':6*sin(a),
            'Head.side':-5*sin(a), 'Head.yaw':8*sin(a+.4), 'Tail.pitch':8+4*cos(a-.6)})
    stoop = P(free, fold(.42), {'Hips.pitch': 34, 'Neck.pitch': 26, 'Head.pitch': -34, 'Tail.pitch': -8, 'FL.y': -.3 * K, 'FR.y': -.3 * K, 'FL.z': .1 * K, 'FR.z': .1 * K, 'FL.toe': -30, 'FR.toe': -30, 'Jaw.pitch': 16})
    acts.add('Dive', 20, loop=True)(lambda f: P(stoop, {'Hips.side': 2 * sin(TAU * f / 10), 'TipL.side': 4 * sin(TAU * f / 5), 'TipR.side': -4 * sin(TAU * f / 5)}))
    cry = P(beat(0, 0), {'Hips.pitch': -40, 'Neck.pitch': 20, 'Head.pitch': -30, 'Jaw.pitch': 34, 'WingL.side': -44, 'WingR.side': 44, 'TipL.side': -20, 'TipR.side': 20})
    c = round(26 * slow)
    acts.add('Cry', c)(lambda f: rk.sample([(0, beat(0), 'out'), (c * .35, cry), (c * .75, P(cry, {'Head.pitch': -24, 'Head.side': 10})), (c, beat(0))], f))
    acts.add('Hit', 14)(lambda f: rk.sample([(0, idle(0), 'out'), (4, P(fold(.6), {'hips.y': .1 * K, 'hips.z': -.05 * K, 'Neck.pitch': -20, 'Head.pitch': 20})), (14, idle(0))], f))
    heap = P(fold(.45), {'hips.z': -.42 * K, 'Hips.pitch': 14, 'Neck.pitch': 70, 'Head.pitch': 12, 'Tail.pitch': -10, 'WingL.side': 10, 'WingR.side': -10, 'FL.x': .1 * K, 'FR.x': -.1 * K})
    acts.add('Down', 40, loop=True)(lambda f: add(P(heap), {'WingL.side': 14 * sin(TAU * f / 20), 'WingR.side': -14 * sin(TAU * f / 20), 'Neck.pitch': -20 + 10 * sin(TAU * f / 40), 'Head.yaw': 14 * sin(TAU * f / 20)}))
    d = round(34 * slow)
    acts.add('Death', d)(lambda f: rk.sample([(0, idle(0), 'out'), (d * .2, P(fold(.2), {'Neck.pitch': -30, 'Head.pitch': -30, 'Jaw.pitch': 30, 'WingL.side': -40, 'WingR.side': 40})), (d * .6, heap, 'in'), (d * .7, P(heap, {'hips.z': -.39 * K})), (d * .8, heap), (d, P(heap, {'Neck.yaw': 24}))], f))
    if clips: clips(acts, idle, beat, fold, K, slow)
    return rig, acts


@foe(3.1, .75)
def shrike():
    return winged('shrike', 1.0, dict(Coat='6a5548', Pale='d3bd98', Dark='2c2730', Mark='c2452f', Bill='d9a444', Glow='ffd44a'), feathers=7, crest=4, ragged=.5)


def gale_clips(acts, idle, beat, fold, K, slow):
    def gust(f):                 # on the ground, three beats of the wings on 34, 64 and 94
        p = rk.sample([(0, idle(0), 'out'), (18, P(fold(0), {'Hips.pitch': -30, 'Neck.pitch': 24, 'Head.pitch': 10, 'Jaw.pitch': 20})), (108, P(fold(0), {'Hips.pitch': -30, 'Neck.pitch': 24, 'Head.pitch': 10, 'Jaw.pitch': 20})), (130, idle(0))], f)
        k = smoothstep(10, 18, f) * (1 - smoothstep(100, 108, f))
        u = ((f - 18) % 30) / 30
        up = sin(pi * smoothstep(0, .5, u)) if u < .5 else 0
        down = smoothstep(.36, .53, u) * (1 - smoothstep(.75, 1., u))
        for s, sx in SIDES: add(p, {f'Wing{s}.side': -sx * k * (58 * up - 40 * down), f'Mid{s}.side': -sx * k * (26 * up - 20 * down), f'Tip{s}.side': -sx * k * (20 * up - 30 * down), f'Wing{s}.sweep': -sx * k * 40 * down})
        return add(p, {'hips.z': .05 * K * k * (down - up), 'hips.y': .04 * K * k * down, 'Neck.pitch': 10 * k * down})
    acts.add('Gust', 130)(gust)

    @acts.add('Wake', 80)        # what looked like a heap of straw gets up
    def wake(f):
        nest = P(fold(), {'hips.z': -.44 * K, 'Neck.pitch': 96, 'Neck.yaw': 60, 'Head.pitch': 20})
        return rk.sample([(0, nest), (14, nest), (36, P(idle(0), {'Neck.pitch': -10})), (54, P(fold(0), {'Hips.pitch': -34, 'Neck.pitch': 6, 'Head.pitch': -20, 'Jaw.pitch': 36, 'WingL.side': -46, 'WingR.side': 46, 'TipL.side': -20, 'TipR.side': 20})), (68, P(fold(0), {'Hips.pitch': -32, 'Neck.pitch': 8, 'Head.pitch': -16, 'Jaw.pitch': 34, 'WingL.side': -42, 'WingR.side': 42})), (80, idle(0))], f)
    acts.add('Asleep', 100, loop=True)(lambda f: P(fold(), {'hips.z': (-.44 + .006 * sin(TAU * f / 100)) * K, 'Neck.pitch': 96, 'Neck.yaw': 60, 'Head.pitch': 20}))
    acts.add('Peck', 40)(lambda f: rk.sample([(0, idle(0), 'out'), (14, P(idle(0), {'Neck.pitch': -40, 'Head.pitch': 20, 'hips.y': .08 * K, 'Jaw.pitch': 30})), (20, P(idle(0), {'Neck.pitch': 84, 'Head.pitch': 24, 'hips.y': -.16 * K, 'hips.z': -.1 * K, 'Hips.pitch': 14}), 'out'), (26, P(idle(0), {'Neck.pitch': 80, 'Head.pitch': 24, 'hips.y': -.14 * K, 'hips.z': -.1 * K, 'Hips.pitch': 14})), (40, idle(0))], f))


@foe(13.5, 3.2)
def galewing():
    return winged('galewing', 4.4, dict(Coat='4f6a7c', Pale='dfe3da', Dark='25303f', Mark='d9a23c', Bill='e0b04a', Glow='c8fff2'), feathers=9, crest=8, neck=.42, clips=gale_clips)


# ---- blobs -------------------------------------------------------------------------------
def blob_rig(name, high):
    col = rk.reset_scene().collection
    bones = [('Root', (0,0,0), (0,0,.1), None, False), ('Hips', (0,0,.02), (0,0,high*.5), 'Root', True),
             ('Top', (0,0,high*.55), (0,0,high), 'Hips', True)]
    if name == 'bogling':
        bones.append(('Reeds', (0,0,.54), (0,0,.84), 'Top', True))
    else:
        for k in range(9):
            a = TAU*k/9+.3
            q = V(.2*cos(a),.2*sin(a),.42)
            bones.append((f'Tendril{k}', q, q+V(0,0,-.37), 'Hips', True))
    return col, FoeRig(name.capitalize(), bones, col, {})


@foe(1.7, .38)
def bogling():
    col, rig = blob_rig('bogling', .7)
    m = Skin('BoglingBody')
    w = lambda p: {'Hips': 1 - smoothstep(.15, .5, p.z) + 1e-3, 'Top': smoothstep(.15, .5, p.z) + 1e-3}
    m.ellipsoid((0, 0, .3), (.4, .4, .33), 'Coat', w, 20, 14, post=lambda p, d: V(p.x * (1 + .2 * (d.z < 0) * -d.z), p.y * (1 + .2 * (d.z < 0) * -d.z), max(p.z, .004)) + d * rk.bumps(p * 1.6, .026))
    m.tube([(V(0,-.315,.26),.246,.097,w), (V(0,-.419,.265),.213,.078,w), (V(0,-.425,.27),.183,.053,w)],
           ['Pale','Dark'], 24, ref=(1,0,0), shape=lambda p,c,a,i: p + V(0,.92*p.x**2,.55*p.x**2))
    for k in range(7):
        x = (k-3)*.052
        q = V(x,-.421+.89*x*x,.314+.4*x*x)
        fang(m,q,q+V(0,-.012,-.032),q+V(.016*sin(k),-.017,-.06-.023*(k%2)),.021,'Tooth',w)
    for sx, z, r in ((-1, .5, .075), (1, .47, .06)):
        m.ellipsoid((.14 * sx, -.26, z), (r, r, r), 'Coat', {'Top': 1}, 9, 7)
        m.ellipsoid((.145 * sx, -.31, z + .01), (r * .72, r * .6, r * .72), 'Glow', {'Top': 1}, 9, 6)
        pupil(m,V(.145*sx,-.31-r*.59,z+.01), r*.31, {'Top':1}, aspect=1.64)
        for k in range(5):
            a = .75+.32*k
            q = V(sx*.355*sin(a),-.36*cos(a),.396+.044*sin(k*2))
            m.ellipsoid(q,(.047,.048,.044),'Pale' if k%2 else 'Moss',w,8,5)
    for k in range(13):
        a, q = k * 2.4, .28 * math.sqrt((k + .5) / 13)
        p = V(q * cos(a), .05 + q * sin(a), .6 - q * .35)
        frond(m, p-V(0,0,.04), p+V(q*cos(a)*.64,.084,.11+.055*(k%3)), V(-sin(a),cos(a),0),
              .041, V(.036*cos(a),-.028,.024), 'Reed' if k%3 else 'Moss', {'Reeds':1}, 'Pale')
        if k%4 == 1:
            tip = p + V(.052*cos(a),.03,.258)
            cord(m,[p,tip],.01,'Moss',{'Reeds':1},ref=(1,0,0))
            m.ellipsoid(tip,(.026,.026,.066),'#96472c',{'Reeds':1},8,5)
    for k in range(5): m.ellipsoid((.3 * cos(k * 1.9), .05 + .28 * sin(k * 1.9), .38 + .05 * (k % 2)), (.07, .07, .04), 'Moss', w, 7, 5)
    m.finalize(palette(Coat='56603a', Dark='23281d', Pale='8a9160', Moss='7f9440', Reed='a9a24f', Glow='ffd95a', Tooth='e8dfc4'), rig.obj, col, sharp_angle=46)
    acts = rk.Actions()
    sq = lambda k: {'Hips.scale': k, 'Top.scale': -k * 1.3, 'hips.z': 0}

    @acts.add('Idle', 50, loop=True)
    def idle(f):
        a = TAU * f / 50
        return {'Hips.scale': .03 * sin(a), 'Top.scale': .06 * sin(a - 1), 'Top.side': 5 * sin(a), 'Top.yaw': 7 * sin(2 * a)}

    def hop(name, n, high):
        @acts.add(name, n, loop=True)
        def go(f):
            u = f / n
            t = min(1., max(0., (u-.24)/.61))
            air = 4*t*(1-t)
            low = 1-smoothstep(.06,.25,u) if u<.5 else smoothstep(.8,.98,u)
            return {'hips.z': high*air, 'Hips.scale': .14*low-.065*air, 'Top.scale': -.26*low+.14*air,
                    'Hips.pitch': -12*sin(TAU*t), 'Top.pitch': 10*air, 'Top.side': 6*sin(TAU*u)}
    hop('Walk', 22, .16)
    hop('Run', 15, .28)
    acts.add('Alert', 20)(lambda f: rk.sample([(0, idle(0)), (5, {'Hips.scale': .16, 'Top.scale': -.3}), (10, {'Hips.scale': -.1, 'Top.scale': .3, 'hips.z': .12, 'Top.pitch': -16}), (15, {'Hips.scale': .1, 'Top.scale': -.1}), (20, idle(0))], f))
    big = {'Hips.scale': .28, 'Top.scale': .5, 'Top.pitch': -20}
    # It swells until 18, leaps, and is flat on the ground from 32 to 62.
    acts.add('Leap', 76)(lambda f: rk.sample([(0, idle(0)), (12, big), (17, P(big, {'Hips.scale': .32})), (20, {'Hips.scale': .2, 'Top.scale': -.35}, 'in'), (24, {'Hips.scale': -.12, 'Top.scale': .2, 'Hips.pitch': -20}), (30, {'Hips.scale': -.05, 'Top.scale': .1, 'Hips.pitch': 22}, 'in'), (33, {'Hips.scale': .36, 'Top.scale': -.62, 'Top.pitch': 6}), (60, {'Hips.scale': .32, 'Top.scale': -.56, 'Top.pitch': 4}), (76, idle(0))], f))
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'Hips.scale': -.1, 'Top.scale': .24, 'Top.pitch': -30, 'hips.y': .08}), (12, idle(0))], f))
    acts.add('Death', 22)(lambda f: rk.sample([(0, idle(0), 'out'), (5, P(big, {'Hips.scale': .3})), (10, {'Hips.scale': .45, 'Top.scale': -.8}), (22, {'Hips.scale': .6, 'Top.scale': -.96, 'hips.z': -.06})], f))
    return rig, acts


ROSTER['bogling'] = (*ROSTER['bogling'][:3], ('Hips', 'Top'))


@foe(1.9, .55)
def jelly():
    col, rig = blob_rig('jelly', .95)
    m = Skin('JellyBody')
    w = lambda p: {'Hips': 1 - smoothstep(.3, .62, p.z) + 1e-3, 'Top': smoothstep(.3, .62, p.z) + 1e-3}
    prof = ((.34, .3), (.42, .4), (.56, .43), (.7, .38), (.82, .27), (.9, .12), (.92, .02))
    mark = m.banded([(V(0,0,z),r,r,w) for z,r in prof], 54,
        lambda i,a: 'Rim' if i==0 else 'Pale' if i>3 or i==3 and cos(9*a)>.2 else 'Coat',
        ref=(1,0,0), cap0=False, shape=lambda p,c,a,i: p+(p-c)*.053*cos(9*a)*(1-i/6)+V(0,0,.026*sin(9*a)*(i<2)))
    m.tube([(V(0, 0, .36), .29, .29, w), (V(0, 0, .5), .24, .24, w), (V(0, 0, .56), .08, .08, w)], 'Dark', 14, ref=(1, 0, 0), cap0=False)
    m.ellipsoid((0, 0, .62), (.17, .17, .14), 'Glow', {'Top': 1}, 11, 7)
    for k in range(9):
        a = TAU * k / 9
        p = V(.36 * cos(a), .36 * sin(a), .37)
        m.ellipsoid(p, (.035, .035, .035), 'Glow', {'Hips': 1}, 7, 5)
        q = V(.2 * cos(a + .3), .2 * sin(a + .3), .42)
        long = .38 + .06 * (k % 2)
        W = {f'Tendril{k}':1}
        end = q+V(.19*cos(a+.7),.19*sin(a+.7),-long)
        m.tube([(q,.045,.04,{'Hips':1}), (q+V(.046*cos(a),.046*sin(a),-long*.32),.039,.032,W),
                (q+V(.066*cos(a+.4),.066*sin(a+.4),-long*.67),.022,.018,W),
                (q+V(.13*cos(a+.5),.13*sin(a+.5),-long*.93),.015,.013,W), (end,.01,.01,W)],
               ['Rim','Coat','Pale','Rim'], 9, ref=(1,0,0))
        m.ellipsoid(end,(.019,.019,.024),'Glow',W,7,5)
        for i in range(4):
            mark(2.93+.49*i,a+.33,.024,.018,'Glow' if i%2 else 'Rim')
        mark(1.34,a,.021,.029,'Pale')
    for sx in (-1, 1):
        pupil(m,V(.13*sx,-.407,.6), .035, w, 'Dark', 1.52)
        m.ellipsoid((.201*sx,-.388,.54),(.034,.015,.015),'Rim',w,8,5)
    m.finalize(palette(Coat='7fb8c9', Pale='cfeaf0', Rim='c98fc4', Dark='2c3f5c', Glow='9ffcff'), rig.obj, col, sharp_angle=50)
    acts = rk.Actions()

    @acts.add('Idle', 56, loop=True)
    def idle(f):
        a = TAU * f / 56
        return {'hips.z': .05 + .03 * sin(a), 'Hips.scale': .05 * sin(a), 'Top.scale': -.05 * sin(a), 'Top.side': 4 * sin(a), 'Hips.yaw': 6 * sin(a)}
    acts.add('Walk', 40, loop=True)(lambda f: {'hips.z': .07 + .05 * sin(TAU * f / 40), 'Hips.scale': .12 * cos(TAU * f / 40), 'Top.scale': -.13 * cos(TAU * f / 40), 'Hips.pitch': 9})
    acts.add('Run', 26, loop=True)(lambda f: {'hips.z': .08 + .06 * sin(TAU * f / 26), 'Hips.scale': .15 * cos(TAU * f / 26), 'Top.scale': -.16 * cos(TAU * f / 26), 'Hips.pitch': 15})
    acts.add('Alert', 20)(lambda f: rk.sample([(0, idle(0)), (8, {'hips.z': .2, 'Hips.scale': -.12, 'Top.scale': .2}), (20, idle(0))], f))

    @acts.add('Spark', 70)       # it trembles until 30, the ring comes on 32, and it sinks until 60
    def spark(f):
        p = rk.sample([(0, idle(0), 'out'), (10, {'hips.z': .14, 'Hips.scale': -.16, 'Top.scale': .24}), (29, {'hips.z': .2, 'Hips.scale': -.22, 'Top.scale': .34}), (32, {'hips.z': .1, 'Hips.scale': .34, 'Top.scale': -.2}, 'out'), (44, {'hips.z': -.14, 'Hips.scale': .2, 'Top.scale': -.34}), (58, {'hips.z': -.14, 'Hips.scale': .18, 'Top.scale': -.32}), (70, idle(0))], f)
        k = smoothstep(6, 12, f) * (1 - smoothstep(29, 32, f))
        return add(p, {'hips.x': .018 * k * sin(f * 2.7), 'Hips.side': 5 * k * sin(f * 2.2), 'Top.side': 7 * k * sin(f * 3.1)})
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'hips.y': .1, 'Top.pitch': -26, 'Hips.scale': .12, 'Top.scale': -.2, 'hips.z': .04}), (12, idle(0))], f))
    acts.add('Death', 26)(lambda f: rk.sample([(0, idle(0), 'out'), (6, {'hips.z': .16, 'Hips.scale': -.2, 'Top.scale': .3}), (14, {'hips.z': -.24, 'Hips.scale': .4, 'Top.scale': -.4}, 'in'), (26, {'hips.z': -.33, 'Hips.scale': .55, 'Top.scale': -.6})], f))
    return rig, acts


ROSTER['jelly'] = (*ROSTER['jelly'][:3], ('Hips', 'Top'))


@foe(1.8, .8)
def lantern():
    col = rk.reset_scene().collection
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, 0, .8), (0, 0, .9), 'Root', True), ('Top', (0, 0, 1.0), (0, 0, 1.2), 'Hips', True), ('Low', (0, 0, .62), (0, 0, .3), 'Hips', True)]
    for s, sx in SIDES: bones.append((f'Arm{s}', (.12 * sx, 0, .84), (.34 * sx, -.06, .66), 'Hips', True))
    rig = FoeRig('Lantern', bones, col, {})
    m, B, T, L = Skin('LanternBody'), {'Hips': 1}, {'Top': 1}, {'Low': 1}
    m.ellipsoid((0, 0, .82), (.13, .13, .16), 'Glow', B, 12, 9)
    # An old lantern frame that the light has moved into, hung with weed.
    for k in range(6):
        a = TAU * k / 6
        d = V(cos(a), sin(a), 0)
        m.tube([(d * .15 + V(0, 0, .62), .012, .012, B), (d * .2 + V(0, 0, .82), .013, .013, B), (d * .13 + V(0, 0, 1.02), .012, .012, T)], 'Iron', 5)
    m.tube([(V(0, 0, .6), .17, .17, B), (V(0, 0, .645), .18, .18, B)], 'Iron', 10, ref=(1, 0, 0))
    m.tube([(V(0, 0, 1.0), .17, .17, T), (V(0, 0, 1.06), .13, .13, T), (V(0, 0, 1.16), .04, .04, T)], 'Iron', 10, ref=(1, 0, 0))
    cord(m, [V(.058*cos(i*TAU/18),0,1.218+.058*sin(i*TAU/18)) for i in range(19)], .011, '#c48c49', T, 8, (0,1,0))
    band(m, V(0,0,1.158), V(0,0,1), .054, .057, 'Iron', T, '#cf9a54', 18)
    for z, radius, weight in ((.617,.186,B),(1.01,.172,T)):
        band(m, V(0,0,z), V(0,0,1), radius,.052,'Iron',weight,'#d29e55',18)
        for j in range(12):
            d = V(cos(TAU*j/12),sin(TAU*j/12),0)
            m.ellipsoid(d*radius+V(0,0,z), (.012,)*3, '#e9b763',weight,6,4)
    for k in range(6):
        a = TAU*k/6
        d = V(cos(a),sin(a),0)
        fang(m, d*.138+V(0,0,1.02), d*.104+V(0,0,1.084), d*.045+V(0,0,1.154), .016, '#d29e55', T)
        diamond(m,d*.203+V(0,0,.82),.023,.046,'#d29e55',B,.01)
    for k in range(11):
        a = k * 2.4
        d = V(cos(a), sin(a), 0) * (.06 + .09 * ((k * 5) % 3) / 2)
        p = d + V(0, 0, .6)
        w = lambda q: {'Hips': smoothstep(.3, .6, q.z) + .02, 'Low': 1 - smoothstep(.3, .6, q.z) + .02}
        frond(m,p,p+d*.5+V(0,0,-.34-.1*(k%3)),V(-sin(a),cos(a),0),.041,
              V(.06*cos(a+.7),.06*sin(a+.7),0),'Weed' if k%3 else 'WeedL',w,'WeedL')
    for sx in (-1, 1): pupil(m,V(.05*sx,-.127,.85),.021,B,'Dark',1.7)
    for s, sx in SIDES:
        a, c = rig.head[f'Arm{s}'], rig.tail[f'Arm{s}']
        for k in range(3): blade(m, a, c + V(.05 * (k - 1), 0, -.05 * k), .026, .008, 'Weed', {f'Arm{s}': 1})
    m.finalize(palette(Coat='4a5a3a', Weed='54703a', WeedL='8a9a4a', Iron='4a4f58', Dark='1c2226', Glow='b8ffc4'), rig.obj, col, sharp_angle=40)
    acts = rk.Actions()

    @acts.add('Idle', 80, loop=True)
    def idle(f):
        a = TAU * f / 80
        return {'hips.z': .06 * sin(a), 'hips.x': .04 * sin(a + 1), 'Hips.side': 5 * sin(a), 'Low.pitch': 8 * sin(a - .8), 'Top.side': 4 * sin(a - .5), 'ArmL.side': -10 + 9 * sin(a), 'ArmR.side': 10 - 9 * sin(a + .6)}
    acts.add('Walk', 60, loop=True)(lambda f: P(idle(f * 80 / 60), {'Hips.pitch': 14, 'Low.pitch': 26 + 6 * sin(TAU * f / 60)}))
    acts.add('Alert', 24)(lambda f: rk.sample([(0, idle(0)), (8, {'hips.z': .2, 'ArmL.side': -60, 'ArmR.side': 60, 'Top.pitch': -10}), (24, idle(0))], f))

    @acts.add('Glow', 72)        # brighter on 12, 28 and 44, and the light leaves it on 52
    def glow(f):
        p = P(idle(0), {'Hips.pitch': -10, 'ArmL.side': -50, 'ArmR.side': 50, 'ArmL.pitch': -30, 'ArmR.pitch': -30})
        pulse = sum(math.exp(-((f - at) / 3.2) ** 2) for at in (12, 28, 44))
        q = rk.sample([(0, idle(0), 'out'), (8, p), (47, P(p, {'hips.y': .1})), (52, P(p, {'hips.y': -.16, 'Hips.pitch': 24, 'ArmL.pitch': -90, 'ArmR.pitch': -90, 'ArmL.side': -10, 'ArmR.side': 10}), 'out'), (60, P(p, {'hips.y': -.12, 'Hips.pitch': 18, 'ArmL.pitch': -80, 'ArmR.pitch': -80})), (72, idle(0))], f)
        return add(q, {'Hips.scale': .22 * pulse, 'hips.z': .06 * pulse})
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'hips.y': .16, 'Hips.pitch': -26, 'Low.pitch': -30}), (12, idle(0))], f))
    acts.add('Death', 24)(lambda f: rk.sample([(0, idle(0), 'out'), (6, {'hips.z': .16, 'Hips.scale': .3, 'Hips.pitch': -20}), (18, {'hips.z': -.64, 'Hips.side': 60, 'Low.pitch': 40, 'ArmL.side': 20, 'ArmR.side': -20}, 'in'), (21, {'hips.z': -.58, 'Hips.side': 80, 'Low.pitch': 50}), (24, {'hips.z': -.64, 'Hips.side': 86, 'Low.pitch': 60})], f))
    return rig, acts


ROSTER['lantern'] = (*ROSTER['lantern'][:3], ('Hips',))


# ---- plants ------------------------------------------------------------------------------
@foe(2.1, .55)
def thornling():
    col = rk.reset_scene().collection
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, 0, .1), (0, 0, .25), 'Root', True), ('Stem', (0, 0, .28), (0, 0, .6), 'Hips', True), ('Head', (0, 0, .66), (0, -.12, .84), 'Stem', True)]
    for k in range(6): bones.append((f'Leaf{k}', (.1 * cos(k * TAU / 6), .1 * sin(k * TAU / 6), .16), (.6 * cos(k * TAU / 6), .6 * sin(k * TAU / 6), .3), 'Hips', True))
    bones.append(('Petals',(0,.02,.78),(0,.02,1.05),'Head',True))
    rig = FoeRig('Thornling', bones, col, {})
    m, B, S, H = Skin('ThornlingBody'), {'Hips': 1}, {'Stem': 1}, {'Head': 1}
    m.ellipsoid((0, 0, .08), (.26, .26, .12), 'Dark', B, 11, 6, post=lump(.03))
    m.tube([(V(0, 0, .1), .11, .11, B), (V(.02, 0, .3), .08, .08, {'Hips': .5, 'Stem': .5}), (V(0, 0, .5), .07, .07, S), (V(0, 0, .66), .08, .08, {'Stem': .5, 'Head': .5})], 'Stem', 9)
    for k in range(7):
        q = V(.075 * cos(k * 2.4), .075 * sin(k * 2.4), .2 + .06 * k)
        m.spike(q, (.018, 0, 0), (0, 0, .02), q + V(.13 * cos(k * 2.4), .13 * sin(k * 2.4), .05), 'Thorn', S if k > 1 else B)
    m.ellipsoid((0, -.02, .76), (.15, .16, .15), 'Coat', H, 11, 8)
    m.tube([(V(0, -.12, .77), .085, .085, H), (V(0, -.24, .8), .06, .06, H), (V(0, -.28, .81), .075, .075, H)], ['Coat', 'Petal'], 10, ref=(1, 0, 0), cap1=False)
    m.ellipsoid((0, -.25, .803), (.05, .02, .05), 'Dark', H, 8, 5)
    for sx in (-1, 1):
        m.ellipsoid((.09 * sx, -.12, .85), (.034, .03, .034), 'Glow', H, 8, 6)
        pupil(m,V(.09*sx,-.149,.85),.013,H,aspect=1.45)
    jewel(m,V(0,-.265,.81),.078,'Petal','Dark',H,segs=20)
    for k in range(8):
        a = TAU * k / 8
        for row in range(2):
            t = a+row*pi/8
            d = V(cos(t),.12+.22*row,sin(t))
            frond(m,V(0,0,.78)+d*.09,V(0,0,.79)+d*(.31+row*.075),V(-sin(t),0,cos(t)),
                  .088,V(0,-.045,0),'Petal' if not row else 'PetalD',{'Petals':1},'#f08167' if not row else 'Petal')
        m.ellipsoid(V(.143*cos(a),-.056,.78+.143*sin(a)),(.022,)*3,'#f6bb4d',H,7,4)
    for k in range(6):
        a = k * TAU / 6
        W, d, t = {f'Leaf{k}': 1}, V(cos(a), sin(a), 0), V(-sin(a), cos(a), 0)
        for j, (off, long, up) in enumerate(((0, .62, .26), (.16, .5, .2), (-.16, .52, .3), (.07, .4, .42), (-.08, .36, .4))):
            q = d * .1 + V(0, 0, .15)
            e = q + (d + t * off * 2).normalized() * long + V(0, 0, up)
            frond(m,q,e,t,.095-.008*j,V(0,0,.075),['Leaf','Coat','LeafL','Leaf','LeafL'][j],W,'LeafL','Stem')
    m.finalize(palette(Coat='4f7a35', Leaf='3f6a30', LeafL='7a9a3a', Dark='3a2c26', Stem='5a7a3a', Thorn='e0d2a0', Petal='c23f6a', PetalD='8a2c55', Glow='ffe05a'), rig.obj, col, sharp_angle=40)
    acts = rk.Actions()

    def leaves(k, tw=0.):        # 1 = closed over the head like a bush
        p = {}
        for i in range(6):
            a = i * TAU / 6
            p |= {f'Leaf{i}.pitch': -62 * k * sin(a) + tw * sin(i * 2), f'Leaf{i}.side': -62 * k * cos(a) + tw * cos(i * 3)}
        return p
    hid = P(leaves(.62), {'Stem.scale': -.55, 'Head.scale': -.3, 'hips.z': -.03, 'Head.pitch': 20})
    acts.add('Hidden', 80, loop=True)(lambda f: P(hid, leaves(.62, 1.5 * sin(TAU * f / 80))))

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        return P(leaves(.05, 3 * sin(a)), {'Stem.side': 6 * sin(a), 'Stem.pitch': 4 * sin(2 * a), 'Head.yaw': 14 * sin(a + .6), 'Head.side': 6 * sin(a)})
    acts.add('Alert', 22)(lambda f: rk.sample([(0, hid), (6, P(leaves(.7, 8), hid)), (14, P(leaves(-.2), {'Stem.scale': .12, 'Head.pitch': -20})), (22, idle(0))], f))
    acts.add('Close', 16)(lambda f: rk.sample([(0, idle(0)), (5, P(leaves(-.1), {'Stem.scale': .05})), (16, hid)], f))

    @acts.add('Spit', 44)        # it rustles until 20, the thorns fly on 26
    def spit(f):
        k = smoothstep(1, 5, f) * (1 - smoothstep(18, 23, f))
        p = rk.sample([(0, idle(0), 'out'), (18, P(leaves(.3), {'Stem.pitch': -22, 'Head.pitch': -14, 'Head.scale': .3})), (22, P(leaves(.34), {'Stem.pitch': -26, 'Head.pitch': -14, 'Head.scale': .36}), 'in'), (26, P(leaves(-.15), {'Stem.pitch': 26, 'Head.pitch': 6, 'Head.scale': -.16}), 'out'), (32, P(leaves(-.1), {'Stem.pitch': 18, 'Head.scale': -.1})), (44, idle(0))], f)
        for i in range(6): add(p, {f'Leaf{i}.pitch': 9 * k * sin(f * 2.3 + i), f'Leaf{i}.side': 9 * k * sin(f * 2.9 + i * 2)})
        return p
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, P(leaves(-.2), {'Stem.pitch': -30, 'Head.pitch': -16})), (12, idle(0))], f))
    acts.add('Death', 30)(lambda f: rk.sample([(0, idle(0), 'out'), (6, P(leaves(-.3), {'Stem.pitch': -34, 'Head.pitch': -20})), (20, P(leaves(-.42), {'Stem.pitch': 84, 'Head.pitch': 40, 'hips.z': -.04}), 'in'), (30, P(leaves(-.45), {'Stem.pitch': 90, 'Head.pitch': 44, 'hips.z': -.06}))], f))
    return rig, acts


ROSTER['thornling'] = (*ROSTER['thornling'][:3], ('Stem', 'Head'))


@foe(3.4, .9)
def gulper():
    col = rk.reset_scene().collection
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, .1, .06), (0, .1, .3), 'Root', True), ('Stem1', (0, .1, .3), (0, .2, .85), 'Hips', True), ('Stem2', (0, .2, .85), (0, .02, 1.3), 'Stem1', True),
             ('Head', (0, .02, 1.3), (0, -.2, 1.34), 'Stem2', True), ('JawU', (0, -.02, 1.36), (0, -.62, 1.5), 'Head', True), ('JawD', (0, -.02, 1.26), (0, -.6, 1.16), 'Head', True)]
    bones.append(('Petals',(0,.04,1.3),(0,.04,1.75),'Head',True))
    rig = FoeRig('Gulper', bones, col, {})
    m, B = Skin('GulperBody'), {'Hips': 1}
    m.ellipsoid((0, .08, .06), (.42, .42, .13), 'Dark', B, 13, 6, post=lump(.04))
    pts = [V(0, .1, .04), V(0, .12, .3), V(0, .22, .6), V(0, .2, .88), V(0, .1, 1.12), V(0, .0, 1.3)]
    ws = [B, {'Hips': .5, 'Stem1': .5}, {'Stem1': 1}, {'Stem1': .5, 'Stem2': .5}, {'Stem2': 1}, {'Stem2': .5, 'Head': .5}]
    m.tube([(p, r, r, w) for p, r, w in zip(pts, (.17, .12, .1, .095, .1, .13), ws)], ['Stem', 'StemL', 'Stem', 'StemL', 'Stem'], 11, ref=(1, 0, 0))
    for k in range(9):
        t = .4 + .45 * k
        i, u = int(min(4, t)), t % 1
        q = pts[i].lerp(pts[i + 1], u) + V(.09 * cos(k * 2.4), .09 * sin(k * 2.4), 0)
        m.spike(q, (.02, 0, 0), (0, 0, .024), q + V(.12 * cos(k * 2.4), .12 * sin(k * 2.4), .03), 'Tooth', ws[i])
    for name, z, up in (('JawU', 1.38, 1), ('JawD', 1.25, -1)):
        W = {name: 1}
        m.ellipsoid((0, -.3, z), (.34, .42, .21), 'Coat' if up > 0 else 'Pale', W, 15, 9, keep=lambda d, up=up: d.z * up > -.08)
        m.ellipsoid((0, -.3, z), (.31, .39, .13), 'Maw', W, 13, 6, keep=lambda d, up=up: d.z * up > -.2)
        cord(m, [V(.324*cos(i*TAU/32),-.3+.404*sin(i*TAU/32),z) for i in range(33)],.034,'#cb6170',W,9)
        for k in range(13):
            a = pi * (1 + (k + .5) / 13)
            q = V(.32 * cos(a), -.3 + .4 * sin(a), z)
            fang(m,q,q+V(-.012*cos(a),-.012*sin(a),-up*.102),
                 q+V(-.05*cos(a),-.05*sin(a),-up*(.15+.05*(k%2))),.03,'Tooth',W)
        if up > 0:
            for k in range(7): m.ellipsoid((.2 * cos(k * 2.1), -.28 + .24 * sin(k * 2.1), z + .17 - .02 * (k % 3)), (.05, .05, .025), 'Spot', W, 7, 4)
    m.tube([(V(0, -.1, 1.31), .05, .04, {'Head': 1}), (V(0, -.4, 1.3), .045, .03, {'Head': 1}), (V(0, -.6, 1.34), .02, .015, {'Head': 1})], 'Spot', 7, ref=(1, 0, 0))
    for k in range(9):
        a = TAU * k / 9
        d = V(cos(a), sin(a), 0)
        frond(m,V(0,.04,1.3)+V(d.x*.1,.05,d.y*.1),V(0,.22,1.3)+V(d.x*.56,.06*(k%2),d.y*.54),
              V(-d.y,0,d.x),.143,V(0,-.14,0),'Petal' if k%2 else 'PetalD',{'Petals':1},'Spot')
        for row in range(2):
            frond(m,d*.2+V(0,.08,.08),d*(.95+.12*(k%2)-.3*row)+V(0,.08,.14+.1*(k%3)+.32*row),
                  V(-d.y,d.x,0),.176,V(0,0,.122),'Leaf' if k%2 else 'StemL',B,'LeafL','LeafL')
    m.finalize(palette(Coat='7a3f6a', Pale='c9a0b4', Dark='3a2c26', Stem='4a6f38', StemL='6a8a40', Leaf='3c6630', LeafL='6f9238', Maw='d9455a', Spot='ffd25a', Tooth='f0e6c8', Petal='e0803a', PetalD='b8502f'), rig.obj, col, sharp_angle=40)
    acts = rk.Actions()
    hid = {'Stem1.pitch': -34, 'Stem1.scale': -.62, 'Stem2.pitch': 30, 'Stem2.scale': -.4, 'Head.pitch': -76, 'JawU.pitch': -34, 'JawD.pitch': 34, 'hips.z': -.06}
    acts.add('Hidden', 90, loop=True)(lambda f: add(P(hid), {'JawU.pitch': 2 * sin(TAU * f / 90), 'JawD.pitch': -2 * sin(TAU * f / 90)}))

    @acts.add('Idle', 70, loop=True)
    def idle(f):
        a = TAU * f / 70
        return {'Stem1.side': 7 * sin(a), 'Stem1.pitch': -4 + 3 * sin(2 * a), 'Stem2.side': -8 * sin(a - .5), 'Head.yaw': 14 * sin(a + .5), 'JawU.pitch': -12 - 5 * sin(2 * a), 'JawD.pitch': 10 + 5 * sin(2 * a)}
    acts.add('Alert', 24)(lambda f: rk.sample([(0, hid), (12, {'Stem1.pitch': -22, 'Stem2.pitch': -20, 'Head.pitch': 10, 'JawU.pitch': -46, 'JawD.pitch': 40}), (24, idle(0))], f))
    acts.add('Close', 20)(lambda f: rk.sample([(0, idle(0)), (20, hid)], f))
    back = {'Stem1.pitch': -40, 'Stem2.pitch': -26, 'Head.pitch': 34, 'JawU.pitch': -50, 'JawD.pitch': 44}
    # Counter-rotate the head as the stem bends. The lower lip needs clearance
    # for the chewing cycle even at the lowest point of the lunge.
    snap = {'Stem1.pitch': 55, 'Stem2.pitch': 18, 'Head.pitch': -51, 'Stem1.scale': .15, 'JawU.pitch': 5, 'JawD.pitch': -3}
    chew = {'Stem1.pitch': 58, 'Stem2.pitch': 28, 'Head.pitch': -79, 'JawU.pitch': 4, 'JawD.pitch': -2}

    @acts.add('Snap', 120)       # it draws back until 20, the jaws meet on 26, and then it chews until 100
    def snap_(f):
        p = rk.sample([(0, idle(0), 'out'), (14, back), (20, P(back, {'Stem1.pitch': -44}), 'in'),
                       (26, snap, 'out'), (36, chew, 'smooth'), (100, chew), (120, idle(0))], f)
        k = smoothstep(34, 40, f) * (1 - smoothstep(94, 102, f))
        bite = k * (.5+.5*sin(f*.55))**2
        return add(p, {'JawU.pitch': -19*bite, 'JawD.pitch': 10*bite, 'Head.side': 6*k*sin(f*.28),
                       'Head.yaw': 9*k*sin(f*.16), 'Stem1.pitch': -4*bite})
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'Stem1.pitch': -24, 'Head.pitch': -20, 'JawU.pitch': -34, 'JawD.pitch': 24}), (12, idle(0))], f))
    wilt = P(chew, {'Head.side': 68, 'Stem1.pitch': 64, 'Stem2.pitch': 27, 'Head.pitch': -92, 'JawU.pitch': -26, 'JawD.pitch': 8})
    acts.add('Death', 40)(lambda f: rk.sample([(0, idle(0), 'out'), (8, P(back, {'Stem1.pitch': -50}), 'in'),
        (24, wilt, 'out'), (28, P(wilt, {'Stem1.pitch': 58, 'JawU.pitch': -20})), (40, wilt)], f))
    return rig, acts


ROSTER['gulper'] = (*ROSTER['gulper'][:3], ('Stem1', 'Stem2'))


# ---- the hound ---------------------------------------------------------------------------
@foe(2.7, .55)
def gloomhound():
    col = rk.reset_scene().collection
    h = .92
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, .4, h * .86), (0, 0, h * .88), 'Root', True), ('Chest', (0, 0, h * .88), (0, -.4, h * .9), 'Hips', True), ('Neck', (0, -.46, h * .96), (0, -.68, h * 1.1), 'Chest', True),
             ('Head', (0, -.68, h * 1.1), (0, -.98, h * 1.0), 'Neck', True), ('Jaw', (0, -.72, h * 1.0), (0, -.96, h * .9), 'Head', True), ('Tail1', (0, .56, h * .9), (0, .85, h * .92), 'Hips', True), ('Tail2', (0, .85, h * .92), (0, 1.2, h * 1.05), 'Tail1', True)]
    ik = {}
    for s, sx in SIDES:
        for leg, y, up in (('F', -.36, 'Chest'), ('B', .44, 'Hips')):
            a, b, c, d = (V(.13 * sx, y, h * .8), V(.15 * sx, y + (.12 if leg == 'F' else -.14), h * .48), V(.14 * sx, y + (.02 if leg == 'F' else .12), h * .22), V(.14 * sx, y - .04, .0))
            bones += [(f'U{leg}{s}', a, b, up, True), (f'S{leg}{s}', b, c, f'U{leg}{s}', True), (f'P{leg}{s}', c, d, f'S{leg}{s}', True)]
            ik[f'{leg}{s}'] = (f'U{leg}{s}', f'S{leg}{s}', f'P{leg}{s}', (.05 * sx, 1 if leg == 'F' else -1, 0))
    bones.append(('Mane', (0,-.52,h), (0,-.18,h*1.28), 'Neck', True))
    rig = FoeRig('Gloomhound', bones, col, ik)
    m, B, C, N, H, J = Skin('GloomhoundBody'), {'Hips': 1}, {'Chest': 1}, {'Neck': 1}, {'Head': 1}, {'Jaw': 1}
    mid = {'Hips': .5, 'Chest': .5}
    m.tube([(V(0, .6, h * .88), .05, .06, B), (V(0, .44, h * .84), .15, .13, B), (V(0, .2, h * .82), .11, .1, B), (V(0, 0, h * .82), .13, .115, mid), (V(0, -.24, h * .8), .2, .165, C), (V(0, -.42, h * .86), .19, .155, C), (V(0, -.54, h * .96), .12, .11, {'Chest': .5, 'Neck': .5}), (V(0, -.68, h * 1.09), .09, .085, {'Neck': .5, 'Head': .5})], ['Coat', 'Coat', 'Dark', 'Coat', 'Coat', 'Dark', 'Coat'], 12, ref=(0, 0, 1))
    # Its ribs stand open, and there is light where the rest should be.
    m.ellipsoid((0, -.16, h * .8), (.1, .2, .1), 'Glow', C, 10, 7)
    for k in range(4):
        for sx in (-1, 1): m.tube([(V(.04 * sx, -.36 + .11 * k, h * .98), .016, .016, C), (V(.17 * sx, -.35 + .11 * k, h * .82), .016, .016, C), (V(.08 * sx, -.35 + .11 * k, h * .64), .012, .012, C)], 'Bone', 5)
    m.tube([(V(0, -.66, h * 1.1), .1, .1, H), (V(0, -.76, h * 1.09), .095, .09, H), (V(0, -.9, h * 1.04), .055, .055, H), (V(0, -1.02, h * 1.0), .04, .036, H)], ['Coat', 'Coat', 'Bone'], 10, ref=(1, 0, 0))
    m.tube([(V(0, -.7, h * 1.01), .06, .035, J), (V(0, -.86, h * .97), .045, .025, J), (V(0, -.98, h * .955), .028, .016, J)], 'Bone', 8, ref=(1, 0, 0))
    m.ellipsoid((0,-1.022,h), (.049,.044,.036), 'Nose', H, 10, 6)
    for sx in (-1, 1):
        m.ellipsoid((.06 * sx, -.82, h * 1.12), (.022, .03, .02), 'Glow', H, 8, 5)
        frond(m,V(.054*sx,-.684,h*1.123),V(.137*sx,-.496,h*1.425),V(1,0,0),.065,V(0,-.051,0),'Smoke',H,'Dark')
        frond(m,V(.032*sx,-.85,h*1.13),V(.145*sx,-.64,h*1.18),V(0,0,1),.028,V(.027*sx,0,.018),'Bone',H)
        for i in range(3):
            q = V(sx*.072,-.79+.044*i,1.009-.023*i)
            fang(m,q,q+V(.067*sx,.068,-.035),q+V(.103*sx,.17,-.12),.041,'Smoke',H,'Dark')
        fang(m,V(.05*sx,-.861,.945),V(.06*sx,-.89,.894),V(.041*sx,-.885,.831),.017,'Tooth',H)
        for i in range(5):
            q = V(.067*sx,-.605+.055*i,1.024-.023*i)
            frond(m,q,q+V(.129*sx,.21,.13-.039*i),V(0,0,1),.067,V(.055*sx,0,.052),
                  'Smoke' if i%2 else 'Dark',{'Mane':1},'#8161a6')
        for k in range(4): m.spike((.03 * sx, -.88 - .035 * k, h * 1.0), (.01, 0, 0), (0, .01, 0), (.032 * sx, -.89 - .035 * k, h * .94), 'Tooth', H)
    for k in range(13):          # a mane that blows like smoke
        t = k / 12
        y = -.62 + 1.1 * t
        z = h * (1.16 - .5 * min(t, .4))
        w = N if t < .15 else C if t < .55 else B
        frond(m,V(.02*(-1)**k,y,z-.085),V(.085*(-1)**k,y+.26,z+.26-.16*t),V(1,0,0),
              .061,V(0,-.054,.044),'Smoke' if k%2 else 'Dark',{'Mane':1} if k<4 else w,'#8161a6')
    m.tube([(V(0, .58, h * .9), .045, .045, B), (V(0, .85, h * .92), .04, .04, {'Tail1': 1})], 'Coat', 7)
    for k in range(5): blade(m, V(0, .82, h * .92), V(.09 * (k - 2), 1.28 - .05 * abs(k - 2), h * (1.0 + .06 * (k % 3))), .045, .015, 'Smoke' if k % 2 else 'Dark', {'Tail2': 1})
    for s, sx in SIDES:
        for leg, up in (('F', C), ('B', B)):
            a, b, c, d = rig.head[f'U{leg}{s}'], rig.head[f'S{leg}{s}'], rig.head[f'P{leg}{s}'], rig.tail[f'P{leg}{s}']
            U, S, P_ = {f'U{leg}{s}': 1}, {f'S{leg}{s}': 1}, {f'P{leg}{s}': 1}
            m.tube([(a + V(0, 0, .06), .1, .08, up), (a.lerp(b, .6), .062, .058, U), (b, .04, .04, {f'U{leg}{s}': .5, f'S{leg}{s}': .5}), (b.lerp(c, .5), .034, .034, S), (c, .03, .03, {f'S{leg}{s}': .5, f'P{leg}{s}': .5}), (d + V(0, 0, .03), .03, .034, P_)], ['Coat', 'Coat', 'Dark', 'Bone', 'Bone'], 8, ref=(1, 0, 0))
            m.ellipsoid(a.lerp(b,.19), (.089,.096,.151), 'Coat', U, 10, 7)
            m.ellipsoid(d+V(0,-.027,.039), (.055,.075,.043), 'Dark', P_, 9, 6)
            for q in (-1, 0, 1):
                m.ellipsoid(d+V(.034*q,-.066,.025),(.023,.046,.028),'Smoke',P_,7,5)
                fang(m,d+V(.034*q,-.085,.028),d+V(.036*q,-.118,.021),d+V(.04*q,-.144,.004),.014,'Bone',P_)
    m.finalize(palette(Coat='2e2838', Dark='1a1622', Smoke='4d4268', Bone='b9b0c4', Glow='b48aff', Tooth='f0ecf4'), rig.obj, col, sharp_angle=40)
    acts = rk.Actions()

    @acts.add('Idle', 60, loop=True)
    def idle(f):
        a = TAU * f / 60
        return {'hips.z': -.03 + .01 * sin(a), 'Neck.pitch': 14, 'Head.yaw': 10 * sin(a), 'Tail1.yaw': 12 * sin(a), 'Tail2.yaw': 16 * sin(a - .8), 'Chest.pitch': 1.5 * sin(a), 'Jaw.pitch': 6 + 4 * sin(2 * a)}

    @acts.add('Walk', 26, loop=True)
    def walk(f):
        a = TAU * f / 26
        p = {'hips.z': -.06 + .012 * cos(2 * a), 'Chest.yaw': -4 * cos(a), 'Hips.yaw': 4 * cos(a), 'Neck.pitch': 26, 'Head.pitch': -12, 'Tail1.yaw': 9 * sin(a), 'Tail2.yaw': 12 * sin(a - .7)}
        add(p, {'hips.x':.024*sin(a), 'Head.pitch':3*sin(2*a-.65), 'Jaw.pitch':7+3*sin(2*a)})
        for leg, ph in (('BL', 0), ('FL', .25), ('BR', .5), ('FR', .75)): stride(p, leg, f / 26 + ph, .55, 1.6 * 26 / 30, .13, -24 if leg[0] == 'F' else 20)
        return p

    @acts.add('Run', 16, loop=True)
    def run(f):
        a = TAU * f / 16
        p = {'hips.z': .05 * sin(a + .6), 'Hips.pitch': 11 * cos(a), 'Chest.pitch': -18 * cos(a - .5), 'Neck.pitch': 24 + 8 * cos(a - .7), 'Head.pitch': -14, 'Tail1.pitch': 14 * sin(a), 'Tail2.pitch': 12 * sin(a - .8), 'Jaw.pitch': 16}
        add(p, {'hips.z':-.056, 'Head.pitch':5*sin(a-.7), 'Tail2.pitch':7*sin(a-1.6)})
        for leg, ph in (('BL', 0), ('BR', .1), ('FL', .48), ('FR', .6)):
            stride(p, leg, f/16 + ph, .162, 7*16/30, .2, -38 if leg[0]=='F' else 32)
        return p

    @acts.add('Howl', 54)
    def howl(f):
        up = {'Neck.pitch': -34, 'Head.pitch': -34, 'Jaw.pitch': 26, 'Chest.pitch': -10, 'hips.z': -.02, 'Tail1.pitch': -16}
        return add(rk.sample([(0, idle(0), 'out'), (10, {'Neck.pitch': 36, 'Head.pitch': 10}), (20, up), (42, up), (54, idle(0))], f), {'Head.side': 3 * sin(f * .9) * smoothstep(18, 24, f) * (1 - smoothstep(38, 44, f))})
    acts.append(('Alert', *[a for a in acts if a[0] == 'Howl'][0][1:]))
    low = {'hips.z': -.24, 'hips.y': .12, 'Chest.pitch': 8, 'Neck.pitch': 26, 'Head.pitch': -24, 'Jaw.pitch': 18, 'Tail1.pitch': -14}
    air = {'hips.z': .14, 'hips.y': -.2, 'Hips.pitch': -16, 'Chest.pitch': -10, 'Neck.pitch': 10, 'Head.pitch': -10, 'Jaw.pitch': 40, 'FL.free': .9, 'FR.free': .9, 'FL.y': -.34, 'FR.y': -.34, 'FL.z': .3, 'FR.z': .3, 'FL.toe': -40, 'FR.toe': -40, 'BL.free': .6, 'BR.free': .6, 'BL.y': .24, 'BR.y': .24}
    # Low on the ground until 16, off on 18, the jaws meet on 26.
    acts.add('Leap', 46)(lambda f: rk.sample([(0, idle(0), 'out'), (9, low), (15, P(low, {'hips.z': -.28}), 'in'), (20, air), (26, P(air, {'Jaw.pitch': -2, 'Neck.pitch': 30, 'hips.z': .06})), (32, {'hips.z': -.16, 'Chest.pitch': 8, 'Neck.pitch': 24}), (46, idle(0))], f))
    acts.add('Hit', 12)(lambda f: rk.sample([(0, idle(0), 'out'), (3, {'hips.y': .12, 'hips.z': -.1, 'Chest.side': 10, 'Neck.yaw': -22, 'Head.pitch': 14, 'Jaw.pitch': 20}), (12, idle(0))], f))
    side = {'Hips.side': 86, 'hips.z': -h * .72, 'Neck.pitch': 20, 'Neck.yaw': 14, 'Head.pitch': 10, 'Tail1.pitch': -16}
    for leg, y, z in (('FL', -.1, .14), ('FR', .06, .05), ('BL', .12, .13), ('BR', -.02, .05)): side |= {leg + '.free': 1, leg + '.y': y, leg + '.z': z}
    acts.add('Death', 34)(lambda f: rk.sample([(0, idle(0), 'out'), (7, {'hips.z': -.2, 'Neck.pitch': 30}), (16, P(side, {'Hips.side': 60, 'hips.z': -.4}), 'in'), (21, side), (34, side)], f))
    return rig, acts


# ---- the worm ----------------------------------------------------------------------------
@foe(17., 5.)
def skarn():
    col = rk.reset_scene().collection
    n, seg = 7, 1.55
    bones = [('Root', (0, 0, 0), (0, 0, .1), None, False), ('Hips', (0, 0, -1.6), (0, 0, 0), 'Root', True)]
    for k in range(n): bones.append((f'S{k}', (0, 0, seg * k), (0, 0, seg * (k + 1)), f'S{k - 1}' if k else 'Hips', True))
    top = seg * n
    bones.append(('Head', (0, 0, top), (0, 0, top + 1.2), f'S{n - 1}', True))
    for k in range(4):
        a = pi / 4 + k * pi / 2
        bones.append((f'Jaw{k}', (.75 * cos(a), .75 * sin(a), top + 1.0), (1.0 * cos(a), 1.0 * sin(a), top + 2.7), 'Head', True))
    rig = FoeRig('Skarn', bones, col, {})
    m = Skin('SkarnBody')

    def w(p):
        k = p.z / seg - .5
        i = math.floor(k)
        name = lambda q: 'Hips' if q < 0 else f'S{q}' if q < n else 'Head'
        return {name(i): 1 - (k - i) + 1e-3, name(i + 1): k - i + 1e-3}
    rings, mats = [], []
    for i in range(33):
        z = -1.5 + (top + 2.4) * i / 32
        r = (1.05 + .1 * sin(z * .5)) * (1 if i % 2 else .86) * (1.12 - .18 * smoothstep(2, top, z))
        rings.append((V(0, 0, z), r, r, w))
        mats.append('Glow' if i % 2 else 'Coat')
    m.banded(rings, 30, lambda i,a: 'Coat' if i%2==0 else 'Crack' if sin(6*a+i) < .63 else 'Glow', ref=(1,0,0))
    k = 0
    for row in range(14):        # plates of slag, like roof tiles that point down its back
        z = .1 + (top + .5) * row / 14
        for i in range(6):
            k += 1
            a = TAU * (i + .5 * (row % 2)) / 6
            d = V(cos(a), sin(a), 0)
            r = 1.08 - .12 * smoothstep(2, top, z)
            q = d * r * .92 + V(0, 0, z + .5)
            end = d*r*(1.42+.1*(k%3))+V(0,0,z-.55)
            frond(m,q,end,V(-d.y,d.x,0),.607,d*.19,['Coat','Dark','Ash'][k%3],w,'Dark')
            if i%2 == row%2:
                fang(m, q, q + d*.49, end + d*.37 + V(0,0,.49), .204,'Ash',w,'Coat')
    H = {'Head': 1}
    m.tube([(V(0, 0, top + .3), 1.02, 1.02, w), (V(0, 0, top + .8), 1.1, 1.1, H), (V(0, 0, top + 1.2), .95, .95, H)], ['Dark', 'Coat'], 14, ref=(1, 0, 0))
    m.ellipsoid((0, 0, top + 1.15), (.82, .82, .3), 'Glow', H, 14, 7)
    for k in range(4):
        a = pi / 4 + k * pi / 2
        W, d, t = {f'Jaw{k}': 1}, V(cos(a), sin(a), 0), V(-sin(a), cos(a), 0)
        b0, b1 = rig.head[f'Jaw{k}'], rig.tail[f'Jaw{k}']
        m.tube([(b0 - V(0, 0, .25), .62, .3, {'Head': .5, f'Jaw{k}': .5}), (b0.lerp(b1, .4), .6, .3, W), (b0.lerp(b1, .8), .36, .22, W)], ['Coat', 'Dark'], 9, ref=t, tip=(b1 + V(0, 0, .5) - d * .5, W))
        m.tube([(b0 - d * .24, .4, .1, W), (b0.lerp(b1, .7) - d * .24, .26, .08, W)], 'Glow', 7, ref=t)
        for q in range(3):
            p = b0.lerp(b1, .25 + .24 * q)
            for sx in (-1, 1):
                root = p+t*sx*(.5-.12*q)-d*.1
                fang(m,root,root-d*.26+V(0,0,.061),p+t*sx*(.42-.1*q)-d*.62-V(0,0,.11),.128,'Tooth',W)
            fang(m,p+d*.22,p+d*.52+V(0,0,.18),p+d*.56+V(0,0,.64),.155,'Ash',W,'Crack')
    m.finalize(palette(Coat='3a3236', Dark='221c22', Ash='6a5c58', Crack='d9501f', Glow='ff9a3a', Tooth='f0dcb4'), rig.obj, col, sharp_angle=36)
    acts = rk.Actions()

    def bend(total, first=0, last=n):
        """An even curve forward (positive) over some of the joints."""
        return {f'S{k}.pitch': total / (last - first) for k in range(first, last)}
    jaws = lambda open_: {key: val for k in range(4) for key, val in ((f'Jaw{k}.pitch', -open_ * sin(pi / 4 + k * pi / 2)), (f'Jaw{k}.side', open_ * cos(pi / 4 + k * pi / 2)))}
    stand = P(bend(-64, 0, 3), {f'S{k}.pitch': 34 for k in range(3, n)}, {'Head.pitch': 34}, jaws(4))

    @acts.add('Idle', 90, loop=True)
    def idle(f):
        a = TAU * f / 90
        p = P(stand)
        for k in range(n): add(p, {f'S{k}.side': 4 * sin(a - k * .5), f'S{k}.yaw': 2 * sin(a - k * .3)})
        return P(p, jaws(6 + 5 * sin(2 * a)))
    gone = P(bend(0), {'hips.z': -(top + 3.4)}, jaws(2))
    # Out of the ground with the mouth first: through the surface on 10, at full height on 20.
    acts.add('Rise', 44)(lambda f: rk.sample([(0, gone), (8, P(gone, {'hips.z': -(top * .72)}, jaws(34)), 'out'), (20, P(bend(-20), {'hips.z': .6}, jaws(38))), (26, P(bend(-10), jaws(-4), {'hips.z': .2})), (44, idle(0))], f))
    acts.add('Sink', 34)(lambda f: rk.sample([(0, idle(0)), (12, P(bend(-10), jaws(0), {'hips.z': .5}), 'in'), (30, P(gone, {'hips.z': -(top + 2)})), (34, gone)], f))
    acts.add('Gone', 30, loop=True)(lambda f: P(gone))
    back = P(bend(-60), jaws(30), {'Head.pitch': 26})
    down = P({f'S{k}.pitch': 13 for k in range(3)}, {f'S{k}.pitch': 21 for k in range(3, n)}, {'Head.pitch': 14, 'hips.z': -.3}, jaws(-2))
    for name, yaw in (('BiteL', 34), ('BiteR', -34), ('BiteM', 0)):
        turn = {'S0.yaw': yaw * .6, 'S1.yaw': yaw * .4}
        # The jaws reach the ground on 34. After the one in the middle the head stays there until 150.
        long = 170 if name == 'BiteM' else 62
        # The base initiates the strike before the head whips over.
        drive = P(bend(28,0,3),bend(-17,3,n),turn,jaws(36),{'Head.pitch':17})
        keys = [(0, idle(0), 'out'), (20, P(back, turn)), (28, P(back, turn, jaws(40)), 'in'), (31,drive,'smooth'), (34, P(down, turn), 'out')]
        keys += [(48, P(down, turn)), (150, P(down, turn, jaws(6))), (170, idle(0))] if name == 'BiteM' else [(44, P(down, turn)), (62, idle(0))]
        acts.add(name, long)(lambda f, keys=keys, name=name: add(rk.sample(keys, f), {f'S{k}.side': 2.5 * sin(f * .3 - k * .5) * (name == 'BiteM') * smoothstep(48, 60, f) * (1 - smoothstep(140, 150, f)) for k in range(n)}))

    @acts.add('Breath', 110)     # embers from its left to its right between 34 and 84
    def breath(f):
        low = P(bend(-40, 0, 3), {f'S{k}.pitch': 36 for k in range(3, n)}, {'Head.pitch': 26}, jaws(36))
        p = rk.sample([(0, idle(0), 'out'), (22, P(low, jaws(8), {'Head.pitch': 10})), (30, P(low, jaws(10))), (36, low), (86, low), (110, idle(0))], f)
        yaw = 52 * smoothstep(0, 26, f) - 104 * smoothstep(34, 84, f) + 52 * smoothstep(88, 110, f)
        return add(p, {'S0.yaw': yaw * .4, 'S1.yaw': yaw * .35, 'S2.yaw': yaw * .25})
    acts.add('Hit', 16)(lambda f: rk.sample([(0, idle(0), 'out'), (5, P(idle(0), {f'S{k}.pitch': g(stand, f'S{k}.pitch') - 7 for k in range(n)}, jaws(24))), (16, idle(0))], f))
    dead = P({f'S{k}.pitch': 14 for k in range(4)}, {f'S{k}.pitch': 10 for k in range(4, n)}, {f'S{k}.side': 5 for k in range(n)}, {'Head.pitch': 4, 'hips.z': -.4}, jaws(24))
    acts.add('Death', 130)(lambda f: add(rk.sample([(0, idle(0), 'out'), (18, P(bend(-30), jaws(46), {'hips.z': .4})), (60, P(bend(-20), jaws(40), {'hips.z': .4}), 'in'), (84, dead), (91, P(dead, {f'S{k}.pitch': 12 for k in range(4)})), (98, dead), (130, dead)], f), {f'S{k}.side': 7 * sin(f * .55 - k * .6) * smoothstep(8, 18, f) * (1 - smoothstep(54, 74, f)) for k in range(n)}))
    return rig, acts
