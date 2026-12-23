"""Bake follow-through into the island enemies' clips, without changing the attack clock."""
from math import cos, pi, sin, tau, tanh

from rigkit import add, g, smoothstep, wrap180


def stride(p, leg, phase, support, distance, lift, toe=0):
    """Roll off a planted foot at ground speed, then recover it under the body."""
    phase %= 1
    if phase <= support:
        y, height, pitch = distance*(phase-.5*support), 0., 0.
    else:
        u = (phase-support)/(1-support)
        # Preserve the ground velocity at both ends. Limit the overshoot for
        # bodies that cover several leg lengths in one cycle (hound, Cinderling).
        overshoot = u*(1-u)*(1-2*u) / (1 + 4*(1-support)/support*u*(1-u))
        y = distance*(support*(.5-smoothstep(0,1,u)) + (1-support)*overshoot)
        height = lift*sin(pi*u)**2 * (1+.24*sin(tau*u))
        pitch = toe*sin(tau*u)*sin(pi*u)
    p.update({leg+'.y': y, leg+'.z': height, leg+'.toe': pitch})


def finish_motion(rig, actions):
    # Read a few frames of history on either side of a loop seam. A strike can
    # rotate the parent very rapidly, so limit the deflection of the loose parts.
    def layer(clip, n, loop, fn):
        poses = [fn(f).copy() for f in range(n + 1)]

        def sample(f):
            p = poses[f].copy()
            a = tau*f/n
            live = 1. if loop else smoothstep(0, 5, f) * (1 - smoothstep(n-6, n, f))
            if clip in ('Hidden', 'Shut', 'Gone', 'Asleep'):
                live = 0.
            rate = max(1, round(n/32))

            def drag(key, limit, lag=3):
                prev = poses[(f-lag) % n if loop else max(0, f-lag)]
                return live * limit * tanh(wrap180(g(prev, key) - g(p, key)) / (2*limit))

            if 'Mantle' in rig.head:
                trail = 13 if clip == 'Run' else 6 if clip == 'Walk' else 0
                add(p, {'Mantle.pitch': trail + drag('Chest.pitch', 16) + live*4*sin(2*a-.9),
                        'Mantle.yaw': drag('Chest.yaw', 23, 4) + drag('Hips.yaw', 12),
                        'Mantle.side': drag('Chest.side', 10) + live*4*sin(a-.8)})
            if 'Flame' in rig.head:
                add(p, {'Flame.pitch': drag('Head.pitch', 20) + live*(9*cos(3*rate*a) - (24 if clip == 'Run' else 6)),
                        'Flame.side': 12*live*sin(4*rate*a+.5), 'Flame.yaw': 16*live*cos(2*rate*a)})
            if 'Tendril0' in rig.head:
                for i in range(9):
                    angle = tau*i/9
                    spread = live*(7 + 14*sin(rate*a-.8) + 6*cos(2*rate*a+angle)) + 64*g(p, 'Hips.scale')
                    add(p, {f'Tendril{i}.pitch': sin(angle)*spread + drag('Hips.pitch', 15),
                            f'Tendril{i}.side': -cos(angle)*spread + drag('Hips.side', 12),
                            f'Tendril{i}.yaw': live*14*sin(rate*a+angle)})
            if 'Reeds' in rig.head:
                add(p, {'Reeds.pitch': drag('Top.pitch', 24) + drag('Hips.pitch', 15) + live*7*sin(2*a),
                        'Reeds.side': live*8*cos(3*a) + drag('Top.side', 16)})
            if 'Low' in rig.head:  # trailing ribbons on the lantern
                add(p, {'Low.side': drag('Hips.side', 20) + live*8*sin(rate*a-.7),
                        'Low.yaw': live*13*cos(rate*a-.4), 'Low.pitch': drag('Hips.pitch', 24)})
            if 'Petals' in rig.head:
                add(p, {'Petals.pitch': drag('Head.pitch', 19) + live*6*sin(rate*a-.5),
                        'Petals.yaw': drag('Head.yaw', 12), 'Petals.side': live*7*sin(rate*a)})
            if 'Sail' in rig.head:
                add(p, {'Sail.pitch': drag('Back.pitch', 17) + live*(9+7*sin(rate*a)),
                        'Sail.side': live*8*sin(rate*a+.7), 'Sail.yaw': drag('Hips.yaw', 20)})
            if 'Crown' in rig.head:
                add(p, {'Crown.side': drag('Hips.side', 9, 5) + live*2*sin(rate*a),
                        'Crown.pitch': drag('Hips.pitch', 9, 5) + live*2*cos(rate*a)})
            if 'Mane' in rig.head:
                add(p, {'Mane.pitch': drag('Neck.pitch', 18) + live*7*sin(2*a),
                        'Mane.side': live*7*sin(a-.4), 'Tail2.yaw': drag('Hips.yaw', 15)})
            if 'PalpL' in rig.head:
                active = clip in ('Bite', 'Leap', 'Hammer', 'Alert')
                for s, sx in (('L', 1), ('R', -1)):
                    add(p, {'Palp'+s+'.pitch': drag('Head.pitch', 18) + live*9*sin(2*rate*a+sx*.5),
                            'Palp'+s+'.yaw': sx * live * (6*sin(3*rate*a) + (14 if active else 3))})
            if 'Jaw0' in rig.head:
                for i in range(4):
                    angle = tau*(i+.5)/4
                    twitch = live * (3*sin(2*rate*a + i*1.6) + drag('Head.pitch', 7))
                    add(p, {f'Jaw{i}.pitch': -twitch*sin(angle), f'Jaw{i}.side': twitch*cos(angle)})
            return p
        return sample

    return [(name, frames, loop, layer(name, frames, loop, fn)) for name, frames, loop, fn in actions]
