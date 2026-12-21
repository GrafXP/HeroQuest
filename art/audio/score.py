"""The music of HeroQuest, as data. build_music.py plays it through SoundCraft.

Everything is in D and grows from one call: A D E, then C A D. The highland sings it whole, battles
drive it in minor, Borrun turns it upside down. In the vault it breaks off before its last note,
until the well breathes again and the third layer answers with the missing D.

Lines are written as text. "A4:1 D5:2 | E5+C5:.5 r:1" is a note of one beat, one of two, a bar line, a
chord of half a beat and a rest. A length stays until it is changed, ! accents, ' softens. Bar
lines are checked, so a line with a missing beat stops the build. Beats are quarter notes.
"""
import re

import numpy as np

STEPS = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def midi(name):
    letter, sharp, octave = re.fullmatch(r'([A-G])([#b]?)(-?\d)', name).groups()
    return 12 * (int(octave) + 1) + STEPS[letter] + {'#': 1, 'b': -1, '': 0}[sharp]


class Part:
    """One instrument. loud is its loudness in LUFS while it plays; the build sets the fader to match."""

    def __init__(self, piece, name, instrument, loud, pan=0., hall=-12., stem=None, loose=1.):
        self.piece, self.name, self.instrument, self.loud, self.pan, self.hall, self.stem, self.loose = piece, name, instrument, loud, pan, hall, stem, loose
        self.notes = []   # (beat, beats, pitch, velocity)

    def note(self, beat, beats, pitch, velocity=90):
        self.notes.append((beat, beats, midi(pitch) if isinstance(pitch, str) else pitch, velocity))

    def line(self, bar, text, velocity=88, shift=0, tie=1.):
        """Play a text line from a bar (1 is the first). tie shortens (<1) or overlaps (>1) the notes."""
        beat = start = (bar - 1) * self.piece.bar
        length = 1.
        for token in text.split():
            if token == '|':
                assert abs((beat - start) / self.piece.bar % 1) < 1e-6, f'{self.piece.name}/{self.name}: bar line off by {(beat - start) % self.piece.bar} in "{text}"'
                continue
            names, _, rest = token.partition(':')
            accent = names.count('!') * 14 - names.count("'") * 16
            names = names.strip("!'")
            if rest: length = float(rest)
            if names != 'r':
                for name in names.split('+'):
                    self.note(beat, length * tie, midi(name) + shift, velocity + accent)
            beat += length
        assert abs((beat - start) / self.piece.bar % 1) < 1e-6, f'{self.piece.name}/{self.name}: "{text}" does not fill its bars'
        return self

    def hits(self, bars, pattern, step, velocity=95, pitch=60):
        """Drum pattern: one character per step, X loud, x normal, - soft, . rest."""
        for bar in bars:
            for i, c in enumerate(pattern.replace(' ', '')):
                if c != '.':
                    self.note((bar - 1) * self.piece.bar + i * step, step, pitch, velocity + {'X': 22, 'x': 0, '-': -30}[c])
        return self


class Piece:
    def __init__(self, name, bpm, bars, meter=(4, 4), loop=True, tail=6., loud=-18.):
        """loud: integrated loudness of the finished file. The tail of a loop is folded onto its beginning."""
        self.name, self.bpm, self.bars, self.meter, self.loop, self.tail, self.loud = name, bpm, bars, meter, loop, tail, loud
        self.bar = meter[0] * 4 / meter[1]
        self.parts, self.marks = [], []
        self.rng = np.random.default_rng(len(name) * 977 + bars)

    def part(self, *args, **options):
        self.parts.append(Part(self, *args, **options))
        return self.parts[-1]

    def mark(self, bar, text):
        self.marks.append((bar, text))

    @property
    def seconds(self): return self.bars * self.bar * 60 / self.bpm
    @property
    def stems(self): return list(dict.fromkeys(p.stem for p in self.parts))


def arpeggio(part, bar, chords, patterns, step, velocity=74, hold=2.5, breathe=.0):
    """Broken chords. chords: one space-separated voicing per bar, low to high. A pattern lists voices, None rests.
    Notes ring on for hold beats, but are damped at the bar line when they would rub against the next chord."""
    rng, bar_beats = part.piece.rng, part.piece.bar
    def rubs(pitch, i):
        return i + 1 < len(chords) and any((midi(pitch) - midi(v)) % 12 in (1, 11) for v in chords[i + 1].split())
    for i, chord in enumerate(chords):
        voices = chord.split()
        pattern = patterns[i % len(patterns)]
        for k, v in enumerate(pattern):
            if v is None or (k and rng.random() < breathe): continue
            pitch = voices[min(v, len(voices) - 1)]
            ring = hold if k else bar_beats
            if rubs(pitch, i): ring = min(ring, bar_beats - k * step)
            part.note((bar - 1 + i) * bar_beats + k * step, ring, pitch, velocity + (12 if k == 0 else 0) - 5 * (k % 2) + 2 * v)


def pads(part, bar, chords, bars_each=1, velocity=70, tie=1.02):
    for i, chord in enumerate(chords):
        if chord == '.': continue
        for voice in chord.split():
            part.note((bar - 1 + i * bars_each) * part.piece.bar, bars_each * part.piece.bar * tie, voice, velocity)


# ================================================================================================
# The highland: a walk in three, with room for the wind. Plays once, then the meadow has its silence.
# ================================================================================================
def highland():
    p = Piece('highland', 92, 50, (3, 4), loop=False, tail=7, loud=-20)
    D2, AM, C, G, EM, BM, AS = ('D3 A3 D4 E4 A4 D5', 'A2 E3 A3 C4 E4 G4', 'C3 G3 C4 E4 G4 D5', 'G2 D3 G3 B3 D4 G4', 'E3 B3 D4 G4 B4 E5',
                                'B2 F#3 B3 D4 F#4 A4', 'A2 E3 A3 D4 E4 A4')
    D = 'D3 A3 D4 F#4 A4 D5'
    open_, lilt, climb, rock = [0, 2, 3, 4, 3, 2], [0, None, 3, 4, 5, 4], [0, 1, 2, 3, 4, 5], [0, 3, 2, 4, 3, None]

    harp = p.part('Harp', 'harp', -27, pan=-.25, hall=-11)
    whistle = p.part('Whistle', 'whistle', -24.5, pan=.1, hall=-8)
    strings = p.part('Strings', 'strings', -29, hall=-10)
    bass = p.part('Low strings', 'strings', -31, pan=.15, hall=-14)
    horn = p.part('Horn', 'horn', -27, pan=-.12, hall=-8)
    thumb = p.part('Kalimba', 'kalimba', -30, pan=.4, hall=-9)
    glint = p.part('Crystal', 'crystal', -34, pan=.3, hall=-6)
    wind = p.part('Gusts', 'gust', -35, hall=-14)
    drone = p.part('Drone', 'drone', -35, hall=-20)
    drum = p.part('Frame drum', 'frame', -33, pan=-.05, hall=-12)

    p.mark(1, 'Morning')
    arpeggio(harp, 1, [D2, D2, C, C, G, G, D2, D2], [lilt, open_, rock, open_], .5, 66, breathe=.12)
    for bar in (1, 13, 27, 41): drone.note((bar - 1) * 3, 30, 'D2', 70)
    for bar in (1, 6, 25, 32, 46): wind.note((bar - 1) * 3, 4, 60, 84)
    glint.line(4, "r:1 A5:2 | r:3 | D6:3", 62)

    p.mark(9, 'The call')
    call = "A4:1 D5:2 | E5:2 D5:.5 E5 | C5:2 A4:1 | D5:3 | A4:1 D5:2 | E5:1.5 G5:.5 A5:1 | C6:1 B5 G5 | A5:3"
    turn = "B5:2 A5:1 | G5:1 E5:2 | F#5:1 G5:.5 F#5 D5:1 | E5:3"
    home = "A4:1 D5:2 | E5:2 D5:.5 E5 | C5:1 D5:.5 C5 A4:1 | D5:3"
    whistle.line(9, call, 84, tie=.97)
    whistle.line(17, turn, 90, tie=.97)
    whistle.line(21, home, 82, tie=.97)
    arpeggio(harp, 9, [D2, AM, C, D2, D2, C, G, AS], [open_, lilt, climb, open_, rock, climb, lilt, open_], .5, 72)
    arpeggio(harp, 17, [G, EM, BM, AS, D2, AM, C, D], [climb, rock, climb, open_, open_, lilt, climb, open_], .5, 76)
    pads(bass, 13, ['D3', 'C3', 'G2', 'A2', 'G2', 'E3', 'B2', 'A2', 'D3', 'A2', 'C3', 'D3'], velocity=72)
    pads(strings, 17, ['D4 B4', 'B3 G4', 'D4 F#4', 'D4 A4', 'D4 A4', 'C4 G4', 'E4 G4', 'D4 A4'], velocity=66)

    p.mark(25, 'Over the ridge')
    arpeggio(harp, 25, [BM, BM, G, G, EM, EM, AS, AS], [climb, open_, rock, climb], .5, 74)
    pads(strings, 25, ['D4 F#4 A4', 'B3 D4 G4', 'B3 E4 G4', 'D4 E4 A4'], 2, 74)
    pads(bass, 25, ['B2', 'G2', 'E3', 'A2'], 2, 76)
    thumb.line(25, "r:1 F#5:.5 A5 D6:1 | r:2 A5:1 | r:1 G5:.5 B5 D6:1 | r:2 B5:1 | r:1 E5:.5 G5 B5:1 | r:2 G5:1 | r:1 E5:.5 A5 D6:1 | E6:3", 80)
    drum.hits(range(29, 33), 'x..-.-', .5, 80)

    p.mark(33, 'The wide view')
    horn.line(33, "A3:1 D4:2 | E4:2 D4:.5 E4 | C4:2 A3:1 | D4:3 | A3:1 D4:2 | E4:1.5 G4:.5 A4:1 | C5:1 B4 G4 | A4:3", 86, tie=.98)
    whistle.line(33, "r:3 | r:1 A5:2 | G5:3 | F#5:1.5 G5:.5 A5:1 | D6:3 | C6:2 A5:1 | G5:2 B5:1 | C#6:3", 72, tie=.98)
    arpeggio(harp, 33, [D, AM, C, D, D, C, G, 'A2 E3 A3 C#4 E4 A4'], [climb], .5, 82)
    pads(strings, 33, ['F#4 A4 D5', 'E4 G4 C5', 'E4 G4 C5', 'F#4 A4 D5', 'F#4 A4 D5', 'E4 G4 C5', 'D4 G4 B4', 'C#4 E4 A4'], velocity=88)
    pads(bass, 33, ['D3', 'A2', 'C3', 'D3', 'D3', 'C3', 'G2', 'A2'], velocity=90)
    drum.hits(range(33, 41), 'x..-.-', .5, 88)
    drum.hits((33, 37), 'X.....', .5, 100)

    p.mark(41, 'Homeward')
    whistle.line(41, home, 78, tie=.98)
    arpeggio(harp, 41, [D2, AM, C, D], [open_, lilt, open_, lilt], .5, 66)
    pads(strings, 41, ['D4 A4', 'C4 G4', 'E4 G4', 'D4 A4'], velocity=60)
    pads(bass, 41, ['D3', 'A2', 'C3', 'D3'], velocity=62)
    arpeggio(harp, 45, [G, C, D2], [rock, open_, climb], .5, 58, breathe=.2)
    for k, name in enumerate('D3 A3 D4 E4 A4 D5 A5'.split()): harp.note(47 * 3 + .13 * k, 6, name, 62 - 2 * k)
    glint.line(46, "r:2 A5:1 | r:1 D6:2 | E6:3 | D6:3 | A6:3", 58)
    strings.note(47 * 3, 7, 'D4', 46)
    strings.note(47 * 3, 7, 'A4', 42)
    return p


# ================================================================================================
# Battle: the call in minor, over groups of three, three and two.
# ================================================================================================
def battle():
    p = Piece('battle', 138, 40, tail=4, loud=-16)
    low = p.part('Low spiccato', 'spiccato', -25, pan=.2, hall=-20, loose=.4)
    high = p.part('High spiccato', 'spiccato', -28, pan=-.3, hall=-16, loose=.4)
    dulcimer = p.part('Dulcimer', 'dulcimer', -27, pan=-.4, hall=-17, loose=.5)
    horn = p.part('Horns', 'horn', -22.5, pan=-.1, hall=-11)
    brass = p.part('Low brass', 'brass', -25, pan=.15, hall=-13)
    strings = p.part('Strings', 'strings', -23.5, hall=-12)
    whistle = p.part('Whistle', 'whistle', -26, pan=.25, hall=-9)
    choir = p.part('Choir', 'choir', -26, hall=-9)
    taiko = p.part('Taiko', 'taiko', -22.5, hall=-15, loose=.4)
    toms = p.part('Low toms', 'tomlow', -26, pan=.3, hall=-16, loose=.4)
    frame = p.part('Frame drum', 'frame', -27, pan=-.25, hall=-20, loose=.4)
    tek = p.part('Tek', 'tek', -31, pan=.35, hall=-18, loose=.4)
    shaker = p.part('Shaker', 'shaker', -35, pan=-.45, hall=-24, loose=.4)
    anvil = p.part('Anvil', 'anvil', -33, pan=.4, hall=-12, loose=.3)
    crash = p.part('Crash', 'crash', -30, hall=-16)
    swell = p.part('Cymbal swell', 'swell', -31, hall=-16)

    roots = {'Dm': 'D', 'F': 'F', 'Bb': 'Bb', 'C': 'C', 'Gm': 'G', 'A': 'A', 'Eb': 'Eb'}
    thirds = {'Dm': 'D F A', 'F': 'F A C', 'Bb': 'Bb D F', 'C': 'C E G', 'Gm': 'G Bb D', 'A': 'A C# E', 'Eb': 'Eb G Bb'}

    def pitch(name, floor):
        """The lowest note of this name at or above a MIDI number."""
        n = midi(name + '0')
        while n < floor: n += 12
        return n

    def drive(bar, chords, velocity=86, busy=True):
        for i, chord in enumerate(chords):
            root = pitch(roots[chord], 36)
            fifth, top = root + 7, root + 12
            beat = (bar - 1 + i) * 4
            for k, n in enumerate((root, root, fifth, root, root, top, root, fifth)):
                low.note(beat + k * .5, .4, n, velocity + (22 if k in (0, 3, 6) else -8))
            if not busy: continue
            a, b, c = (pitch(n, 60) for n in thirds[chord].split())
            for k, n in enumerate((a, b, c, a + 12, c, b, a + 12, c, b, c, a + 12, b + 12, c, a + 12, c, b)):
                dulcimer.note(beat + k * .25, .3, n, velocity - 6 + (18 if k in (0, 6, 12) else 0) - 4 * (k % 2))

    def chop(bar, chords, velocity=84):
        for i, chord in enumerate(chords):
            for n in thirds[chord].split():
                for at in (0, 1.5, 3): high.note((bar - 1 + i) * 4 + at, .4, pitch(n, 67), velocity + (10 if at == 0 else 0))

    A = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'F', 'Gm', 'A']
    B = ['F', 'Dm', 'Bb', 'Gm', 'Bb', 'C', 'Dm', 'A']
    fight = "D4:1.5 E4 C4:1 | A3:3.5 r:.5 | D4:1.5 F4 G4:1 | E4:3 C4:1 | D4:1.5 E4 C4:1 | A3:2 D4:1 E4 | F4:1.5 E4 D4:1 | C#4:2 E4"

    p.mark(1, 'To arms')
    drive(1, ['Dm'] * 4, 84, busy=False)
    crash.note(0, 4, 60, 100)
    p.mark(5, 'The call, armed')
    drive(5, A, 84)
    horn.line(5, fight, 100, tie=.96)
    p.mark(13, 'Blades')
    crash.note(48, 4, 60, 96)
    drive(13, B, 88)
    chop(13, B)
    strings.line(13, "C5:3 A4:1 | D5:1.5 C5 A4:1 | Bb4:3 C5:1 | D5:4 | F5:3 G5:1 | G5:1.5 E5 C5:1 | F5:1.5 E5 D5:1 | E5:4", 98)
    strings.line(13, "A4:3 F4:1 | A4:1.5 A4 F4:1 | F4:3 G4:1 | Bb4:4 | D5:3 D5:1 | E5:1.5 C5 G4:1 | A4:1.5 A4 A4:1 | C#5:4", 84)
    for i, chord in enumerate(B): brass.note((12 + i) * 4, 1.2, pitch(roots[chord], 38), 98); brass.note((12 + i) * 4 + 3, .8, pitch(roots[chord], 38), 88)
    p.mark(21, 'Circling')
    crash.note(80, 4, 60, 88)
    C = ['Dm', 'Dm', 'Eb', 'Eb', 'Dm', 'Dm', 'Eb', 'A']
    drive(21, C, 66, busy=False)
    pads(choir, 21, ['D4 F4 A4', 'Eb4 G4 Bb4', 'D4 F4 A4'], 2, 84)
    pads(choir, 27, ['Eb4 G4 Bb4', 'E4 A4 C#5'], 1, 96)
    whistle.line(21, "r:4 | r:2 A5:.5 D6 E6:1 | Eb6:3 D6:1 | Bb5:4 | r:4 | r:2 A5:.5 D6 F6:1 | G6:2 F6:1 Eb6 | E6:4", 84)
    p.mark(29, 'The call, together')
    crash.note(112, 4, 60, 108)
    drive(29, A, 94)
    chop(29, A, 90)
    horn.line(29, fight, 108, tie=.96)
    strings.line(29, fight, 98, shift=12)
    for i, chord in enumerate(A):
        brass.note((28 + i) * 4, 1.3, pitch(roots[chord], 38), 106)
        brass.note((28 + i) * 4 + 1.5, 1., pitch(roots[chord], 38) + 7, 92)
        brass.note((28 + i) * 4 + 3, .9, pitch(roots[chord], 38), 98)
    pads(choir, 29, ['D4 A4', 'D4 A4', 'D4 F4', 'E4 G4', 'D4 A4', 'C4 F4', 'D4 G4', 'E4 A4'], velocity=88)
    p.mark(37, 'And again')
    drive(37, ['Bb', 'C', 'Dm', 'A'], 92)
    strings.line(37, "D5:2 F5 | E5:2 G5 | A5:4 | A5:2 G5:1 E5", 98)
    strings.line(37, "Bb4:2 D5 | C5:2 E5 | F5:4 | E5:2 C#5", 86)
    horn.line(37, "F4:4 | G4:4 | A4:2 D4 | E4:4", 100)
    for i, chord in enumerate(['Bb', 'C', 'Dm', 'A']): brass.note((36 + i) * 4, 3.4, pitch(roots[chord], 38), 98)

    taiko.hits(range(1, 21), 'X..x..x.', .5, 96)
    taiko.hits(range(21, 29), 'X.....-.', .5, 84)
    taiko.hits(range(29, 41), 'X..x..xx', .5, 100)
    toms.hits((4, 12, 20, 36), '....x-xxXxXx', 1 / 3, 92)
    toms.hits((28, 40), 'x-x-xxxxXxXxXXXX', .25, 94)
    toms.hits([b for b in range(5, 37) if b % 2 == 0 and b not in (12, 20, 28, 36)], '......x-xx......', .25, 78)
    frame.hits(range(1, 41), 'x-.x-.x-', .5, 88)
    tek.hits([b for b in range(1, 41) if not 21 <= b <= 26], '..-x..-x..x-..x-', .25, 88)
    shaker.hits(range(5, 41), 'x-x-x-x-x-x-x-x-', .25, 84)
    anvil.hits(range(29, 37), '....x.......x...', .25, 96)
    # The swell peaks 3 s after it starts.
    for bar in (5, 13, 29): swell.note((bar - 1) * 4 - 3 * 138 / 60, 6, 60, 92)
    return p


# ================================================================================================
# The Breathless Vault: three layers that run together. Each stolen breath brings the second closer,
# the waking well opens the third.
# ================================================================================================
def vault():
    p = Piece('vault', 66, 32, tail=8, loud=-22)
    # Over a D that never moves, four bars each.
    drone = p.part('Drone', 'drone', -29, hall=-16, stem='deep')
    depth = p.part('Low strings', 'strings', -31, pan=-.1, hall=-9, stem='deep')
    boom = p.part('Boom', 'boom', -31, hall=-10, stem='deep')
    glint = p.part('Crystal', 'crystal', -29, pan=.2, hall=-4, stem='deep')
    wind = p.part('Gusts', 'gust', -34, hall=-8, stem='deep')
    drop = p.part('Kalimba', 'kalimba', -34, pan=-.45, hall=-5, stem='deep')

    drone.note(0, 130, 'D2', 86)
    for bar in (1, 9, 17, 25): boom.note((bar - 1) * 4, 4, 60, 80)
    boom.note(12 * 4 + 2, 4, 60, 54)
    boom.note(28 * 4 + 2, 4, 60, 54)
    pads(depth, 5, ['D3 A3', 'D3 Bb3', 'D3 G3', 'D3 A3', 'D3 F3', 'G3 Bb3', 'D3 A3'], 4, 66, 1.05)
    # The call without its end.
    glint.line(3, "A5:1 D6 E6:2 | C6:2 A5", 84)
    glint.line(11, "r:4 | A5:1 D6 E6:2 | C6:1.5 Bb5:.5 A5:2", 76)
    glint.line(19, "A6:1 D7 E7:2 | C7:2 A6", 62)
    glint.line(27, "A5:1 D6 E6:2 | C6:2 A5 | r:2 A5'", 80)
    for bar, pitch in ((7, 'D5'), (8, 'E5'), (15, 'A5'), (16, 'G5'), (22, 'F5'), (23, 'D5'), (30, 'E5'), (31, 'D5')):
        drop.note((bar - 1) * 4 + 1.5, 2, pitch, 70)
        drop.note((bar - 1) * 4 + 2.25, 2, pitch, 44)
    for bar in (2, 9, 14, 21, 26, 32): wind.note((bar - 1) * 4 + 1, 4, 60, 78)

    # Second layer: what the breaths sound like. Voices and a low whistle.
    choir = p.part('Choir', 'choir', -27, hall=-6, stem='breath')
    whistle = p.part('Whistle', 'whistle', -27, pan=.15, hall=-5, stem='breath')
    pads(choir, 1, ['A3 D4 E4', 'A3 D4 A4', 'Bb3 D4 F4', 'Bb3 D4 G4', 'A3 D4 F4', 'A3 C4 F4', 'Bb3 Eb4 G4', 'A3 D4 E4'], 4, 76)
    pads(choir, 9, ['.', 'D5', '.', 'C5'], 4, 58)
    whistle.line(5, "r:2 A4:1 D5 | E5:3 D5:1 | C5:2.5 A4:1.5 | r:4", 76)
    whistle.line(13, "D5:1.5 E5:.5 G5:2 | F5:3 D5:1 | E5:4 | r:4", 74)
    whistle.line(21, "r:2 A4:1 C5 | F5:3 E5:1 | C5:4 | r:4", 78)
    whistle.line(25, "G5:3 F5:1 | Eb5:3 D5:1 | Bb4:4 | r:4 | r:2 A4:1 D5 | E5:4 | r:4 | r:4", 74)

    # Third layer: the well breathes. The call gets its last note.
    harp = p.part('Harp', 'harp', -27, pan=-.3, hall=-8, stem='awake')
    strings = p.part('Strings', 'strings', -27, hall=-7, stem='awake')
    horn = p.part('Horn', 'horn', -29, pan=.12, hall=-6, stem='awake')
    answer = p.part('Answer', 'crystal', -30, pan=-.1, hall=-4, stem='awake')
    pulse = p.part('Frame drum', 'frame', -33, hall=-9, stem='awake')
    ring = [0, 2, 3, 4, 5, 4, 3, 2]
    fall = [0, 3, 5, 4, 3, 4, 2, 3]
    chords = ['D3 A3 D4 E4 A4 D5', 'A2 A3 D4 E4 A4 E5', 'D3 Bb3 D4 F4 Bb4 D5', 'D3 G3 Bb3 D4 G4 D5', 'D3 A3 D4 F4 A4 E5', 'F3 C4 F4 G4 A4 C5', 'Bb2 G3 Bb3 Eb4 G4 Bb4', 'A2 E3 A3 D4 E4 A4']
    arpeggio(harp, 1, [chord for chord in chords for _ in range(4)], [ring, ring, fall, ring], .5, 70, 3)
    pads(strings, 1, ['D4 A4', 'D4 A4', 'F4 Bb4', 'G4 Bb4', 'F4 A4', 'F4 C5', 'G4 Bb4', 'E4 A4'], 4, 74)
    answer.line(5, "D6:4", 88)
    answer.line(14, "D6:4", 84)
    answer.line(21, "D7:4", 66)
    answer.line(29, "D6:4 | A6:4", 88)
    horn.line(5, "D4:3 r:1 | A3:1 D4 E4:2 | C4:2 A3 | D4:4", 78)
    horn.line(21, "A3:1 C4 D4:2 | F4:3 G4:1 | A4:2 F4 | C4:4", 80)
    horn.line(29, "D4:4 | E4:3 D4:1 | A3:4 | r:4", 74)
    pulse.hits(range(1, 33), 'x..-....x.-.....', .25, 74)
    return p


# ================================================================================================
# Borrun: seven quavers to the bar, a limp too heavy to stop. His rage is a second layer.
# ================================================================================================
def borrun():
    p = Piece('borrun', 150, 48, (7, 8), tail=5, loud=-15.5)
    riff = p.part('Low brass', 'brass', -23, pan=-.08, hall=-14, stem='giant', loose=.4)
    cello = p.part('Low spiccato', 'spiccato', -26, pan=.25, hall=-18, stem='giant', loose=.4)
    horn = p.part('Horns', 'horn', -22.5, pan=-.15, hall=-10, stem='giant')
    strings = p.part('Strings', 'strings', -25, hall=-10, stem='giant')
    choir = p.part('Choir', 'choir', -26, hall=-8, stem='giant')
    taiko = p.part('Taiko', 'taiko', -21.5, hall=-14, stem='giant', loose=.3)
    toms = p.part('Low toms', 'tomlow', -26, pan=.3, hall=-16, stem='giant', loose=.3)
    boom = p.part('Boom', 'boom', -27, hall=-14, stem='giant')
    crash = p.part('Crash', 'crash', -30, hall=-14, stem='giant')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-14, stem='giant')

    # Two bars: the floor sinks from D to A and drags itself up again.
    sink = "D2:1 D2:.5 r:.5 F2 Eb2:1 | D2:1 C2 Bb1:.5 A1:1"
    push = "Bb1:1 Bb1:.5 r:.5 D2 F2:1 | A1:1 A1:.5 r:.5 C#2 E2:1"
    plan = [sink, sink, sink, push] * 2 + [None, None] + [sink, push] * 6
    bar = 1
    for block in plan:
        if block:
            riff.line(bar, block, 100, tie=.92)
            cello.line(bar, block, 92, shift=12, tie=.7)
        bar += 2
    p.mark(1, 'He uncurls')
    p.mark(9, 'The call, inverted')
    under = "D4:2 A3:1.5 | G3:2 Bb3:1.5 | A3:3.5 | r:2 C4:1.5 | D4:2 A3:1.5 | G3:2 F3:1.5 | Bb3:2 D4:1.5 | C#4:3.5"
    horn.line(9, under, 104, tie=.97)
    strings.line(9, "F4:3.5 | Eb4 | E4 | Eb4 | F4 | D4 | F4 | E4", 76)
    p.mark(17, 'Breath held')
    # Only the choir and his heartbeat.
    pads(choir, 17, ['D3 A3 D4', 'Eb3 Bb3 Eb4', 'D3 A3 F4', 'C#3 A3 E4'], 1, 92)
    pads(choir, 1, ['D3 A3', 'Eb3 A3', 'D3 A3', 'E3 A3'], 2, 74)
    p.mark(21, 'He charges')
    horn.line(21, under, 108, tie=.97)
    strings.line(21, "A4:2 D5:1.5 | Eb5:2 D5:1.5 | C5:3.5 | A4:3.5 | A4:2 D5:1.5 | Eb5:2 F5:1.5 | F5:3.5 | E5:3.5", 92)
    p.mark(29, 'Over his back')
    strings.line(29, "D5:2 F5:1.5 | A5:2 G5:1.5 | Bb5:2 A5:1.5 | E5:3.5 | D5:2 F5:1.5 | A5:2 Bb5:1.5 | D6:2 Bb5:1.5 | A5:3.5", 100)
    strings.line(29, "A4:2 D5:1.5 | F5:2 Eb5:1.5 | F5:2 F5:1.5 | C#5:3.5 | A4:2 D5:1.5 | F5:2 F5:1.5 | F5:2 F5:1.5 | C#5:3.5", 88)
    pads(choir, 29, ['D4 A4', 'D4 A4', 'D4 F4', 'C#4 E4', 'D4 A4', 'D4 A4', 'D4 F4', 'C#4 A4'], 1, 96)
    p.mark(37, 'The floor gives')
    horn.line(37, "D4:1 D4 D4:1.5 | Eb4:2 D4:1.5 | F4:2 D4:1.5 | E4:3.5 | D4:1 D4 D4:1.5 | F4:2 G4:1.5 | F4:2 Bb4:1.5 | A4:3.5", 110, tie=.95)
    strings.line(37, "D5:3.5 | Bb4 | D5 | C#5 | D5 | Eb5 | F5 | E5", 92)
    pads(choir, 37, ['D4 F4 A4', 'Eb4 G4 Bb4', 'D4 F4 Bb4', 'C#4 E4 A4', 'D4 F4 A4', 'Eb4 G4 Bb4', 'D4 F4 Bb4', 'C#4 E4 A4'], 1, 100)
    riff.line(45, "D2:1 D2 D2:1.5 | Eb2:1 Eb2 Eb2:1.5 | Bb1:1 Bb1 Bb1:1.5 | A1:1 A1 A1:.5 A1 A1", 108, tie=.85)
    pads(choir, 45, ['D4 A4', 'Eb4 Bb4', 'D4 Bb4', 'C#4 A4'], 1, 100)
    horn.line(45, "A4:3.5 | G4 | F4 | E4", 104)

    beat, busy = 'X.x.X..', 'X.x.X.x'
    taiko.hits(range(1, 17), beat, .5, 100)
    taiko.hits((17, 18, 19), 'x...-..', .5, 80)
    taiko.hits((20,), 'x.x.xxx', .5, 96)
    taiko.hits(range(21, 45), busy, .5, 102)
    taiko.hits(range(45, 49), 'X.X.XXX', .5, 100)
    toms.hits([b for b in range(1, 45) if b % 4 == 0 and b not in (20,)], '....-xx xxxXXX'.replace(' ', ''), .25, 90)
    toms.hits((20, 48), 'x-x-x-xxxxXXXX', .25, 96)
    toms.hits([b for b in range(21, 45) if b % 4 in (2,)], '......x-x-....', .25, 80)
    for b in (1, 9, 21, 29, 37): boom.note((b - 1) * 3.5, 4, 60, 100); crash.note((b - 1) * 3.5, 4, 60, 100)
    boom.note(16 * 3.5, 4, 60, 88)
    for b in (9, 21, 29, 37): swell.note((b - 1) * 3.5 - 3 * 150 / 60, 6, 60, 90)

    # Rage: a chant on the limp, and iron.
    chant = p.part('Chant', 'choir', -24, hall=-10, stem='rage', loose=.5)
    saws = p.part('High spiccato', 'spiccato', -26, pan=-.3, hall=-14, stem='rage', loose=.3)
    anvil = p.part('Anvil', 'anvil', -30, pan=.35, hall=-12, stem='rage', loose=.2)
    drums = p.part('Rage toms', 'tomlow', -25, pan=-.25, hall=-16, stem='rage', loose=.3)
    hiss = p.part('Shaker', 'shaker', -34, pan=.4, hall=-24, stem='rage', loose=.3)
    harmony = (['D', 'D', 'D', 'D', 'D', 'D', 'Bb', 'A'] * 2 + ['D', 'Eb', 'D', 'A'] + ['D', 'D', 'Bb', 'A'] * 6 + ['D', 'Eb', 'Bb', 'A'])
    voices = {'D': (62, 65, 69), 'Eb': (63, 67, 70), 'Bb': (62, 65, 70), 'A': (61, 64, 69)}
    for b, chord in enumerate(harmony):
        for at in (0, 1, 2):
            for n in voices[chord][::2]: chant.note(b * 3.5 + at, .42, n, 104 if at == 0 else 90)
        a, m, t = (n + 12 for n in voices[chord])
        for k, n in enumerate((a, t, a, t, a, m, t)):
            saws.note(b * 3.5 + k * .5, .22, n, 92 + (18 if k in (0, 2, 4) else 0))
            saws.note(b * 3.5 + k * .5 + .25, .2, n, 74)
    anvil.hits(range(1, 49), '..x...x', .5, 92)
    drums.hits(range(1, 49), 'x..xx..xx.x-x-', .25, 86)
    hiss.hits(range(1, 49), 'x-x-x-x-x-x-x-', .25, 86)
    return p


# ================================================================================================
# Short pieces for moments
# ================================================================================================
def ensemble(p, **loud):
    return {name: p.part(name.capitalize(), name, level, hall=hall, pan=pan) for name, (level, pan, hall) in loud.items()}


def fight_won():
    p = Piece('fight_won', 112, 3, loop=False, tail=3, loud=-18)
    e = ensemble(p, horn=(-22, -.1, -10), harp=(-25, -.3, -10), strings=(-26, 0, -10), taiko=(-26, 0, -14), crystal=(-30, .3, -6))
    e['horn'].line(1, "A3+F#4:1 D4+A4:.5 E4+B4:1 D4+A4:.5 E4+C5:1 | F#4+D5:4 | r:4", 98, tie=.96)
    e['strings'].line(1, "r:4 | D4+A4+D5:4 | r:4", 84)
    for k, name in enumerate('D3 A3 D4 F#4 A4 D5 F#5 A5'.split()): e['harp'].note(4 + .11 * k, 4, name, 84 + k)
    e['taiko'].note(4, 2, 60, 100)
    e['crystal'].line(1, "r:4 | r:1 A5:.5 D6 F#6:2 | r:4", 80)
    return p


def boss_won():
    p = Piece('boss_won', 96, 9, (3, 4), loop=False, tail=6, loud=-17)
    e = ensemble(p, horn=(-22, -.15, -9), strings=(-23, 0, -9), choir=(-25, 0, -7), whistle=(-25, .2, -8), harp=(-25, -.3, -10), taiko=(-25, 0, -13), crash=(-30, 0, -14), brass=(-27, .1, -12), crystal=(-31, .3, -6))
    # The whole call, in the light at last.
    e['horn'].line(1, "A3:1 D4:2 | E4:2 F#4:.5 G4 | A4:2 F#4:1 | G4:1 E4:2 | A3:1 D4:2 | E4:1.5 F#4:.5 G4:1 | A4:1 B4 C#5 | D5:3 | r:3", 100, tie=.97)
    e['strings'].line(1, "D4+F#4+A4:3 | E4+G4+C5 | F#4+A4+D5 | G4+B4+E5 | F#4+A4+D5 | G4+B4+E5 | E4+A4+C#5 | F#4+A4+D5 | F#4+A4+D5", 92)
    e['choir'].line(1, "r:3 | r | D4+A4 | D4+B4 | D4+A4 | E4+B4 | E4+C#5 | F#4+D5 | F#4+D5", 90)
    e['whistle'].line(1, "r:3 | r | r | r | A5:1 D6:2 | E6:1.5 D6:.5 B5:1 | C#6:2 E6:1 | D6:3 | D6", 84)
    e['brass'].line(1, "D3:3 | C3 | D3 | G2 | D3 | E3 | A2 | D3 | D2", 92)
    climb = [0, 1, 2, 3, 4, 5]
    arpeggio(e['harp'], 1, ['D3 A3 D4 F#4 A4 D5', 'C3 G3 C4 E4 G4 C5', 'D3 A3 D4 F#4 A4 D5', 'G2 D3 G3 B3 E4 G4', 'D3 A3 D4 F#4 A4 D5', 'E3 B3 E4 G4 B4 E5', 'A2 E3 A3 C#4 E4 A4', 'D3 A3 D4 F#4 A4 D5'], [climb], .5, 86)
    for bar in (1, 5, 8): e['taiko'].note((bar - 1) * 3, 2, 60, 104); e['crash'].note((bar - 1) * 3, 4, 60, 96)
    e['taiko'].hits((7,), 'x.x-xx', .5, 88)
    e['crystal'].line(8, "D6:1 A6 F#6 | D7:3", 78)
    return p


def breath_taken():
    p = Piece('breath_taken', 84, 5, loop=False, tail=5, loud=-19)
    e = ensemble(p, crystal=(-25, .2, -5), choir=(-25, 0, -5), harp=(-27, -.3, -8), whistle=(-25, .1, -6), gust=(-28, 0, -8), strings=(-28, 0, -8))
    e['gust'].note(0, 4, 60, 100)
    e['harp'].line(1, "D4:.25 E4 A4 D5 E5 A5 D6 E6 A6:2 | r:4 | r:4 | r:4 | r:4", 84, tie=6)
    e['choir'].line(1, "r:1 A3+D4+E4:3 | A3+D4+F4:4 | Bb3+D4+G4:4 | A3+D4+F#4:4 | A3+D4+F#4:4", 84)
    e['strings'].line(1, "r:4 | D3+A4:4 | G3+Bb4:4 | D3+A4:4 | D3+A4:4", 72)
    e['whistle'].line(2, "A4:1 D5 E5:2 | C5:1.5 Bb4:.5 A4:2 | D5:4 | r:4", 88)
    e['crystal'].line(1, "r:4 | A5:1 D6 E6:2 | C6:2 A5 | D6:1 A6 D7:2 | r:4", 76)
    return p


def solved():
    p = Piece('solved', 120, 2, loop=False, tail=3.5, loud=-19)
    e = ensemble(p, crystal=(-24, .2, -7), harp=(-24, -.2, -9), kalimba=(-26, .3, -9), strings=(-29, 0, -9))
    run = "G4:.25 A4 B4 D5 E5 G5 A5 B5 D6:2 | r:4"
    e['harp'].line(1, run, 90, tie=5)
    e['kalimba'].line(1, run, 84, tie=3)
    e['crystal'].line(1, "r:2 D6:2 | A6:4", 86)
    e['strings'].line(1, "r:2 G4+D5:2 | F#4+D5:3 r:1", 80)
    return p


def treasure():
    p = Piece('treasure', 108, 4, (3, 4), loop=False, tail=4, loud=-18)
    e = ensemble(p, harp=(-24, -.3, -9), horn=(-24, -.1, -9), strings=(-25, 0, -9), crystal=(-27, .3, -6), whistle=(-25, .2, -8), taiko=(-28, 0, -13))
    arpeggio(e['harp'], 1, ['G3 B3 D4 G4 B4 D5', 'A3 C#4 E4 A4 C#5 E5', 'D3 A3 D4 F#4 A4 D5'], [[0, 1, 2, 3, 4, 5]], .5, 88)
    e['horn'].line(1, "B3+D4:3 | C#4+E4 | D4+A4 | D4+A4", 92)
    e['strings'].line(1, "D4+G4+B4:3 | E4+A4+C#5 | F#4+A4+D5 | F#4+A4+D5", 88)
    e['whistle'].line(1, "D5:1 G5 B5 | A5:1 C#6 E6 | D6:3 | D6:2 r:1", 90)
    e['crystal'].line(1, "r:3 | r:3 | A6:1 F#6 D7 | r:3", 80)
    e['taiko'].note(6, 2, 60, 96)
    return p


def defeat():
    p = Piece('defeat', 66, 4, loop=False, tail=5, loud=-19)
    e = ensemble(p, whistle=(-24, .1, -6), strings=(-25, 0, -8), brass=(-28, -.1, -10), boom=(-26, 0, -10), harp=(-29, -.3, -8))
    e['boom'].note(0, 4, 60, 104)
    e['brass'].line(1, "D3+A3:3 r:1 | r:4 | r:4 | r:4", 84)
    e['strings'].line(1, "D3+A3+F4:4 | Bb2+F3+D4 | G2+D3+Bb3 | D3+A3:4", 84)
    # The call falls back.
    e['whistle'].line(1, "r:1 E5:1 D5 A4 | C5:1.5 Bb4:.5 F4:2 | G4:2 E4 | D4:4", 84)
    e['harp'].line(4, "D3:.25 A3 D4 F4 A4:3", 66, tie=8)
    return p


def vault_entered():
    p = Piece('vault_entered', 66, 3, loop=False, tail=6, loud=-20)
    e = ensemble(p, boom=(-24, 0, -8), choir=(-26, 0, -5), crystal=(-26, .2, -4), gust=(-28, 0, -8), strings=(-28, 0, -8))
    e['boom'].note(0, 4, 60, 108)
    e['gust'].note(.5, 4, 60, 96)
    e['choir'].line(1, "D3+A3+E4:4 | D3+Bb3+F4 | D3+A3+E4", 84)
    e['strings'].line(1, "D3+A3:4 | D3+Bb3 | D3+A3", 70)
    e['crystal'].line(1, "r:1 A5:1 D6 E6 | r:1 C6 A5:2 | r:4", 84)
    return p


PIECES = {build.__name__: build for build in (highland, battle, vault, borrun, fight_won, boss_won, breath_taken, solved, treasure, defeat, vault_entered)}
