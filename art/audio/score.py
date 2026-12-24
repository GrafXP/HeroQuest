"""The music of HeroQuest, as data. build_music.py plays it through SoundCraft.

The music turns on a call in D: A D E. The highland passes it between piano and flute, battles
drive it in minor, Borrun turns it upside down. In the vault it breaks off before its last note,
until the well breathes again and the third layer answers with the missing D. The bells of the belfry
are tuned to it as well: the long peal is the call with its last note, A D E D.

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
# The highland. The piano sets out the call before the flute finds it.
def highland():
    p = Piece('highland', 84, 56, (6, 8), loop=False, tail=6, loud=-19.5)
    piano = p.part('Upright', 'piano', -24, pan=.13, hall=-9, loose=1.4)
    harp = p.part('Harp', 'harp', -27, pan=-.32, hall=-10, loose=1.3)
    flute = p.part('Flute', 'whistle', -25, pan=-.08, hall=-9)
    strings = p.part('Strings', 'strings', -28, pan=-.05, hall=-11)
    bass = p.part('Cellos', 'strings', -29, pan=.22, hall=-13)
    horn = p.part('Horn', 'horn', -28, pan=.15, hall=-10)
    bell = p.part('Glockenspiel', 'crystal', -36, pan=.36, hall=-7)
    drum = p.part('Hand drum', 'frame', -34, pan=-.15, hall=-14)

    d = 'D3 A3 E4 F#4 A4 D5'
    g = 'G2 D3 B3 D4 A4 B4'
    b = 'B2 F#3 A3 D4 F#4 A4'
    a = 'A2 E3 B3 C#4 E4 A4'
    c = 'C3 G3 B3 D4 E4 G4'
    f = 'F#2 A3 D4 F#4 A4 D5'
    e = 'E3 B3 D4 G4 B4 E5'
    sus = 'A2 E3 A3 D4 E4 A4'
    verse = [d, f, c, g, b, e, sus, a]
    lift = [g, a, b, f, e, g, sus, a]
    skip = [0, 1, None, 3, 4, None]
    fall = [0, None, 4, 3, None, 2]
    reach = [0, 1, 2, 4, None, 5]
    run = [0, 1, 2, 3, 4, 5]

    p.mark(1, 'The first light')
    piano.line(1, "r:.5 A4:1 D5:1.5 | E5:1.5 D5:.5 A4 B4' | C5:1 G4:.5 A4:1 r:.5 | D4+B4:2 r:1", 80, tie=1.3)
    piano.line(5, "F#4+A4:1.5 D5:1 E5:.5 | G5:1 F#5:.5 E5:1 B4':.5 | A4+D5:2 r:.5 E4:.5 | A4+C#5:1.5 r:1.5", 74, tie=1.18)
    arpeggio(harp, 1, verse, [[0, 1, 2], [0, None, 2, 3], skip, fall], .5, 65, 2.1)
    pads(bass, 5, ['B2', 'E3', 'A2'], velocity=61)
    bell.note(21.45, 3, 'E6', 52)

    p.mark(9, 'Across the grass')
    call = ("A4:.5 D5:1 E5:1.5 | r:.5 F#5:.5 A5 F#5:1 E5':.5 | D5:1 C5:.5 A4:1 G4:.5 | B4:2 r:1 "
            "| A4:.5 D5:1 F#5:1.5 | G5:1 B5:.5 A5:1 G5:.5 | E5:1.5 D5:1 E5':.5 | C#5:2 r:1")
    answer = ("B4:.5 D5:1 G5:1.5 | E5:1.5 C#5:.5 E5 A5 | F#5:2 E5:.5 D5 | A4:1.5 r:1.5 "
              "| G4:.5 B4:1 E5:1.5 | D5:1 B4:.5 A4:1 B4:.5 | D5:2.5 C#5':.5 | E5:1.5 r:1.5")
    flute.line(9, call, 85, tie=.94)
    flute.line(17, answer, 80, tie=.96)
    arpeggio(harp, 9, verse + lift, [skip, fall, reach, [0, 1, 3, None, 2]], .5, 72, breathe=.09)
    for bar, chords in [(9, verse), (17, lift)]:
        pads(bass, bar, [chord.split()[0] for chord in chords], velocity=69)
    pads(strings, 13, ['D4 F#4', 'B3 G4', 'A3 D4', 'A3 C#4'], velocity=64)
    pads(strings, 17, ['D4 B4', 'E4 A4', 'D4 F#4', 'A3 D4', 'G3 B3', 'B3 D4', 'A3 D4', 'A3 C#4'], velocity=72)
    piano.line(12, "r:1.5 D4:.5 A4 B4 | D4+F#4:1.5 r:1.5", 67, tie=1.7)
    piano.line(16, "r:1.5 E4:.5 A4 C#5 | B4+D5:2 r:1", 65, tie=1.5)
    piano.line(20, "r:1.5 A4:.5 F#4 D4 | G4+B4:2 r:1", 69, tie=1.6)

    p.mark(25, 'Under the trees')
    arpeggio(harp, 25, [b, a, g, d, c, g, e, sus], [skip, [0, None, 1, 3]], .5, 64)
    piano.line(25, "B4+D5:1.5 A4:.5 F#4 A4 | C#5:1 E5:.5 B4:1 A4:.5 | G4:1.5 B4:.5 D5 E5 | F#5:2 r:1", 78, tie=1.45)
    piano.line(29, "E4+G4:1.5 C5:1 D5:.5 | B4:1 A4:.5 G4:1 D4:.5 | E4+G4+B4:2 r:.5 D5:.5 | A4+E5:2.5 r:.5", 74, tie=1.3)
    horn.line(25, "F#3:3 | E3 | D3 | A3 | G3 | B3 | G3:1 B3:2 | A3:3", 72, tie=.94)
    bell.line(28, "r:1 A5:2 | G5:3", 54)
    drum.hits((31, 32), 'x..-..', .5, 74)

    p.mark(33, 'The far horizon')
    flute.line(33, call, 92, tie=.97)
    horn.line(33, "F#3:1.5 A3 | D4:3 | E4:1.5 C4 | D4:2 r:1 | D4:3 | B3:1.5 E4 | D4:3 | C#4:2 r:1", 88, tie=.95)
    strings.line(41, answer, 94, tie=1.02)
    flute.line(41, "D5:1.5 B4 | C#5:2 r:1 | A4:.5 D5:1 F#5:1.5 | E5:1 D5:.5 A4:1 r:.5 | B4:1.5 G4 | B4:1.5 D5 | A4:2 r:1 | r:3", 76, tie=.95)
    arpeggio(harp, 33, verse + lift, [reach, run, skip, fall], .5, 79)
    pads(bass, 33, [chord.split()[0] for chord in verse + lift], velocity=84)
    pads(strings, 33, ['A3 D4 F#4', 'A3 D4 A4', 'G3 C4 E4', 'G3 B3 D4', 'F#3 D4 F#4', 'G3 B3 E4', 'A3 D4 A4', 'A3 C#4 E4'], velocity=82)
    drum.hits(range(33, 45), 'X..x.-', .5, 80)
    drum.hits((36, 40, 44), '..-..x', .5, 76)
    piano.line(45, "E4+G4:2.5 B4:.5 | B3+D4:1.5 G4:.5 A4 B4 | D4+A4:1.5 E4:1 A4:.5 | C#4+E4:2 r:1", 70, tie=1.35)

    p.mark(49, 'Homeward')
    arpeggio(harp, 49, [d, f, c, g, e, sus], [skip, [0, 1, 3]], .5, 61)
    piano.line(49, "r:.5 A4:1 D5:1.5 | E5:1.5 D5:.5 A4 B4' | C5:1 G4:.5 A4:1 r:.5 | D4+B4:2 r:1", 72, tie=1.3)
    flute.line(53, "r:.5 G4:.5 B4 E5:1.5 | D5:1.5 A4:1 r:.5 | D5:2.5 r:.5", 64, tie=.9)
    pads(strings, 53, ['G3 B3', 'A3 E4', 'F#3 A3 D4'], velocity=58)
    for k, name in enumerate('D3 A3 E4 F#4 A4 D5'.split()): piano.note(162 + .105 * k, 5, name, 67 - k * 3)
    bell.note(163.5, 3, 'A5', 45)
    return p


# ================================================================================================
# The highland by night. The call is still there, but it never finds its last note.
def night():
    p = Piece('night', 56, 28, (3, 4), loop=False, tail=8, loud=-22.)
    piano = p.part('Upright', 'piano', -25, pan=.1, hall=-7, loose=1.6)
    stars = p.part('Glockenspiel', 'crystal', -35, pan=.34, hall=-5)
    strings = p.part('Strings', 'strings', -31, pan=-.1, hall=-9)
    bass = p.part('Cellos', 'strings', -31, pan=.2, hall=-11)
    flute = p.part('Flute', 'whistle', -29, pan=-.2, hall=-6)

    b = 'B2 F#3 A3 D4 F#4 A4'
    g = 'G2 D3 A3 B3 D4 F#4'
    e = 'E3 B3 D4 F#4 G4 B4'
    a = 'A2 E3 A3 B3 D4 E4'
    f = 'F#2 C#3 A3 C#4 E4 A4'
    slow = [0, 2, None, 3, None, None]
    drip = [0, None, 1, 3, None, 4]

    p.mark(1, 'After the last light')
    arpeggio(piano, 1, [b, b, g, g, e, e, a, a], [slow, [None, None, 1, None, 3, None]], .5, 58, 3.4)
    pads(bass, 3, ['B2', 'G2', 'E3'], 2, velocity=54)
    stars.line(2, "r:2 F#6:1 | r:3 | r:1 D6:2 | r:3 | r:2.5 E6:.5 | r:3 | r:1.5 A5:1.5", 50)

    p.mark(9, 'Something listens')
    piano.line(9, "A4:1 D5:2 | E5:3 | r:3 | r:1 F#4:1 A4 | A4:1 D5:2 | F#5:2 E5':1 | r:3 | r:3", 66, tie=1.35)
    arpeggio(piano, 9, [b, g, g, a, b, f, e, a], [drip, slow], .5, 50, 3.2)
    pads(strings, 9, ['D4 F#4', 'B3 D4', 'D4 E4', 'A3 C#4', 'B3 D4', 'A3 E4'][:4], 2, velocity=56)
    pads(bass, 9, ['B2', 'G2', 'B2', 'E3'], 2, velocity=58)
    stars.line(15, "r:1 B5:2 | r:2 E6:1", 48)

    p.mark(17, 'Far away')
    flute.line(17, "A4:1 D5:2 | E5:2.5 r:.5 | r:3 | A4:1 D5:1 C#5' | B4:2.5 r:.5 | r:3 | G4:1 B4:2 | A4:2.5 r:.5", 62, tie=.95)
    arpeggio(piano, 17, [g, a, b, f, g, e, e, a], [slow, drip], .5, 52, 3.4)
    pads(strings, 17, ['B3 D4', 'D4 F#4', 'B3 D4', 'B3 E4'], 2, velocity=58)
    pads(bass, 17, ['G2', 'B2', 'G2', 'E3'], 2, velocity=60)

    p.mark(25, 'And falls silent')
    piano.line(25, "A4:1 D5:2 | E5:3 | r:3 | r:3", 56, tie=1.6)
    arpeggio(piano, 25, [b, g, b, b], [slow, [0, None, None, 2, None, None]], .5, 46, 4)
    pads(strings, 25, ['D4 F#4', 'B3 F#4'], 2, velocity=50)
    stars.line(27, "r:1 F#6:2 | r:3", 44)
    return p


# ================================================================================================
# Battle: the call in minor, over groups of three, three and two.
# ================================================================================================
def battle():
    p = Piece('battle', 138, 40, tail=5, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -25, pan=.2, hall=-20, loose=.4)
    high = p.part('High spiccato', 'spiccato', -28, pan=-.3, hall=-16, loose=.4)
    dulcimer = p.part('Dulcimer', 'dulcimer', -32, pan=-.4, hall=-17, loose=.5)
    horn = p.part('Horns', 'horn', -22.5, pan=-.1, hall=-11)
    brass = p.part('Low brass', 'brass', -25, pan=.15, hall=-13)
    strings = p.part('Strings', 'strings', -23.5, hall=-12)
    whistle = p.part('Flute', 'whistle', -26, pan=.25, hall=-9)
    choir = p.part('Choir', 'choir', -26, hall=-9)
    taiko = p.part('Taiko', 'taiko', -24, hall=-15, loose=.4)
    toms = p.part('Low toms', 'tomlow', -26, pan=.3, hall=-16, loose=.4)
    frame = p.part('Frame drum', 'frame', -27, pan=-.25, hall=-20, loose=.4)
    tek = p.part('Tek', 'tek', -31, pan=.35, hall=-18, loose=.4)
    shaker = p.part('Shaker', 'shaker', -38, pan=-.45, hall=-24, loose=.4)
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
            # Leave the end of alternate bars open for the hand drum.
            line = (root, None, fifth, root, None, top, fifth, None) if i % 2 else (root, root, fifth, top, None, fifth, root, fifth)
            for k, n in enumerate(line):
                if n is not None:
                    low.note(beat + k * .5, .4, n, velocity + (20 if k in (0, 3, 6) else -12))
            if not busy: continue
            a, b, c = (pitch(n, 60) for n in thirds[chord].split())
            for k, n in enumerate((a, b, c, a + 12, c, b, c, a + 12)):
                if k == 1 or (i % 2 and k > 5): continue
                dulcimer.note(beat + k * .5, .42, n, velocity - 6 + (16 if k in (0, 3, 6) else 0))

    def chop(bar, chords, velocity=84):
        for i, chord in enumerate(chords):
            for n in thirds[chord].split():
                for at in (0, 1.5, 3): high.note((bar - 1 + i) * 4 + at, .4, pitch(n, 67), velocity + (10 if at == 0 else 0))

    A = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'F', 'Gm', 'A']
    B = ['F', 'Dm', 'Bb', 'Gm', 'Bb', 'C', 'Dm', 'A']
    fight = "D4:1.5 E4 C4:1 | A3:3.5 r:.5 | D4:1.5 F4 G4:1 | E4:3 C4:1 | D4:1.5 E4 C4:1 | A3:2 D4:1 E4 | F4:1.5 E4 D4:1 | C#4:2 E4"

    p.mark(1, 'To arms')
    drive(1, ['Dm', 'Dm', 'Bb', 'A'], 91, busy=False)
    brass.line(1, "D2:1.5 r:.5 A2:1 D3 | D2:2 r:2 | Bb2:1.5 F3:1.5 D3:1 | A2:1.5 E3:1.5 r:1", 94, tie=.83)
    horn.line(1, "r:1.5 A3:.5 D4:1 E4 | F4:1.5 E4:.5 D4:1 r:1 | D4:1.5 F4:1 G4:.5 F4:1 | E4:2 C#4:1 r:1", 97, tie=.9)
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
    whistle.line(21, "r:4 | r:2 A5:.5 D6 E6:1 | Eb6:3 D6:1 | Bb5:4 | r:4 | r:2 A5:.5 D6 F6:1 | G6:2 F6:1 Eb6 | E6:4", 84, shift=-12, tie=.94)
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
    frame.hits(range(1, 41), 'x.-..x.-', .5, 88)
    tek.hits([b for b in range(1, 41) if not 21 <= b <= 26], '..-x..-x..x-..x-', .25, 88)
    shaker.hits(range(5, 41), '..x-..x-..x-..x-', .25, 84)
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
    drone = p.part('Drone', 'drone', -33, hall=-16, stem='deep')
    depth = p.part('Low strings', 'strings', -31, pan=-.1, hall=-9, stem='deep')
    boom = p.part('Boom', 'boom', -31, hall=-10, stem='deep')
    glint = p.part('Glockenspiel', 'crystal', -34, pan=.2, hall=-5, stem='deep')
    keys = p.part('The old well', 'piano', -26, pan=-.16, hall=-6, stem='deep')
    # Distant replies, with long intervals of just the stone and air.
    keys.line(1, "D2+A2:3 r:1 | r:2 A3:.5 D4 E4:1 | r:4 | r:2 C4:1 A3", 69, tie=2)
    keys.line(9, "D3+A3:4 | r:1.5 F4:.5 E4:2 | D4:1.5 A3:.5 F3:2", 72, tie=1.6)
    keys.line(17, "D2+D3:4 | r:3 F4:.5 A4 | C5:2 A4 | r:1 E4:1 C4:2", 65, tie=1.5)
    keys.line(25, "Bb2+F3:4 | r:2 G4:.5 F4 Eb4:1 | D4:3 A3:1 | r:4", 64, tie=1.5)
    keys.line(31, "r:1 A3:.5 D4 E4:2 | C4:1.5 A3:.5 r:2", 58, tie=1.45)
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
    glint.line(19, "A5:1 D6 E6:2 | C6:2 A5", 62)
    glint.line(27, "A5:1 D6 E6:2 | C6:2 A5 | r:2 A5'", 80)
    for bar, pitch in ((7, 'D5'), (8, 'E5'), (15, 'A5'), (16, 'G5'), (22, 'F5'), (23, 'D5'), (30, 'E5'), (31, 'D5')):
        drop.note((bar - 1) * 4 + 1.5, 2, pitch, 70)
        drop.note((bar - 1) * 4 + 2.25, 2, pitch, 44)
    for bar in (2, 9, 14, 21, 26, 32): wind.note((bar - 1) * 4 + 1, 4, 60, 78)

    # Second layer: voices and flute.
    choir = p.part('Choir', 'choir', -31, hall=-6, stem='breath')
    whistle = p.part('Flute', 'whistle', -27, pan=.15, hall=-5, stem='breath')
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
    arpeggio(harp, 1, [chord for chord in chords for _ in range(4)], [ring, [0, None, 4, 3], fall, [0, 1, 3, None, 4]], .5, 70, 3, breathe=.14)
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
    p = Piece('borrun', 150, 48, (7, 8), tail=5, loud=-17)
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
    # Widen the gaps between the heavy notes as the horns take over.
    stride = "D2:1.5 r:.5 A2:1 F2:.5 | D2:1.5 r:.5 C2:.5 A1:1"
    plan = [sink, stride, sink, push] * 2 + [None, None] + [sink, push, stride, push] * 3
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
    chant = p.part('Chant', 'choir', -29, hall=-10, stem='rage', loose=.5)
    saws = p.part('High spiccato', 'spiccato', -26, pan=-.3, hall=-14, stem='rage', loose=.3)
    anvil = p.part('Anvil', 'anvil', -34, pan=.35, hall=-12, stem='rage', loose=.2)
    drums = p.part('Rage toms', 'tomlow', -25, pan=-.25, hall=-16, stem='rage', loose=.3)
    hiss = p.part('Shaker', 'shaker', -37, pan=.4, hall=-24, stem='rage', loose=.3)
    harmony = (['D', 'D', 'D', 'D', 'D', 'D', 'Bb', 'A'] * 2 + ['D', 'Eb', 'D', 'A'] + ['D', 'D', 'Bb', 'A'] * 6 + ['D', 'Eb', 'Bb', 'A'])
    voices = {'D': (62, 65, 69), 'Eb': (63, 67, 70), 'Bb': (62, 65, 70), 'A': (61, 64, 69)}
    for b, chord in enumerate(harmony):
        for at in (0, 1, 2):
            for n in voices[chord][::2]: chant.note(b * 3.5 + at, .42, n, 104 if at == 0 else 90)
        a, m, t = (n + 12 for n in voices[chord])
        for k, n in enumerate((a, t, a, t, a, m, t)):
            saws.note(b * 3.5 + k * .5, .22, n, 92 + (18 if k in (0, 2, 4) else 0))
            if k in (1, 5) and b % 2: saws.note(b * 3.5 + k * .5 + .25, .2, n, 70)
    anvil.hits(range(2, 49, 2), '....x..', .5, 92)
    drums.hits(range(1, 49), 'x..xx..xx.x-x-', .25, 86)
    hiss.hits(range(1, 49), 'x..-x..-x...x-', .25, 86)
    return p


# ================================================================================================
# The Hourless Belfry: a music box that has stuck in the evening. The call runs backwards, and one bar
# in eight will not move on. The second layer comes with the tongues, the third with the long peal.
# ================================================================================================
def belfry():
    p = Piece('belfry', 94, 48, (3, 4), tail=8, loud=-22)
    drone = p.part('Drone', 'drone', -35, hall=-14, stem='dusk')
    tick = p.part('Kalimba', 'kalimba', -31, pan=-.35, hall=-9, stem='dusk', loose=.4)
    box = p.part('Music box', 'crystal', -31, pan=.22, hall=-7, stem='dusk', loose=.6)
    keys = p.part('Upright', 'piano', -26, pan=-.1, hall=-8, stem='dusk')
    toll = p.part('Far bell', 'churchbell', -31, pan=.05, hall=-3, stem='dusk')
    low = p.part('Low strings', 'strings', -31, pan=.15, hall=-9, stem='dusk')

    chords = [('D3', 'A3 D4 F4'), ('C3', 'A3 D4 F4'), ('Bb2', 'Bb3 D4 F4'), ('A2', 'A3 C4 F4'), ('G2', 'Bb3 D4 G4'), ('F2', 'A3 D4 F4'), ('E2', 'Bb3 D4 E4'), ('A2', 'A3 C#4 E4')]
    turn = [('Bb2', 'Bb3 D4 F4'), ('C3', 'C4 E4 G4'), ('D3', 'A3 D4 F4'), ('D3', 'A3 D4 F4'), ('G2', 'Bb3 D4 G4'), ('A2', 'A3 D4 E4'), ('Bb2', 'Bb3 D4 F4'), ('A2', 'A3 C#4 E4')]
    plan = chords + chords + turn + chords + turn + chords
    drone.note(0, 146, 'D2', 84)
    for bar, (root, upper) in enumerate(plan):
        beat = bar * 3
        stuck = bar % 8 == 6
        a, b, c = upper.split()
        # The clockwork: tick on one, tock on two and three. A stuck bar stammers.
        if stuck:
            for k in range(6): tick.note(beat + k * .5, .5, b, 82 - 7 * k)
        else:
            tick.note(beat, 1, a, 84)
            tick.note(beat + 1, 1, c, 62)
            tick.note(beat + 2, 1, b, 56)
        low.note(beat, 3.1, root, 66)
        if bar % 2 == 0 and not stuck: keys.note(beat, 5, root, 62)
    # Evening: the call falls, E D A.
    fall = "E5:2 D5:1 | A4:3 | F5:2 D5:1 | C5:3 | Bb4:1 D5 G5 | F5:2 D5:1 | E5:.5 D5 E5 D5 E5 D5 | C#5:3"
    keys.line(1, "r:3 | r | r | r | r | r | r | r", 60)
    keys.line(9, fall, 74, tie=1.4)
    box.line(3, "A5:1 D6 E6 | C6:3", 64, tie=2)
    box.line(17, "D6:1 F6 A6 | G6:2 E6:1 | F6:1 E6 D6 | A5:3 | D6:1 Bb5 G5 | A5:2 E5:1 | F5:.5 D5 F5 D5 F5 D5 | E5:3", 72, tie=1.8)
    keys.line(25, fall, 78, tie=1.4)
    box.line(33, "D6:1 F6 A6 | G6:2 E6:1 | F6:1 E6 D6 | A5:3 | G6:1 F6 D6 | E6:2 A5:1 | D6:.5 Bb5 D6 Bb5 D6 Bb5 | C#6:3", 74, tie=1.8)
    keys.line(41, "E5:2 D5:1 | A4:3 | r:3 | r | D5:1 Bb4 G4 | F4:2 D4:1 | E4:.5 D4 E4 D4 E4 D4 | r:3", 64, tie=1.5)
    for bar in (1, 17, 33): toll.note((bar - 1) * 3, 6, 'A3', 78)
    toll.note(24 * 3, 6, 'D3', 66)

    # Second layer: the tower remembers its waltz.
    strings = p.part('Strings', 'strings', -28, pan=-.12, hall=-8, stem='tongues')
    flute = p.part('Flute', 'whistle', -27, pan=.25, hall=-7, stem='tongues')
    voices = p.part('Choir', 'choir', -31, hall=-6, stem='tongues')
    lilt = p.part('Dulcimer', 'dulcimer', -33, pan=-.35, hall=-11, stem='tongues', loose=.6)
    for bar, (root, upper) in enumerate(plan):
        if bar % 8 == 6: continue
        for at in (1, 2):
            for n in upper.split()[1:]: lilt.note(bar * 3 + at, .8, n, 76 - 10 * at)
        pads(voices, bar + 1, [' '.join(upper.split()[:2])], velocity=58)
    strings.line(9, "A4:3 | D5:2 C5:1 | D5:3 | A4 | Bb4:2 D5:1 | A4:3 | Bb4 | A4", 72)
    strings.line(17, "F4:3 | G4 | A4:2 F4:1 | D4:3 | G4:2 Bb4:1 | A4:3 | F4:2 D4:1 | E4:3", 80)
    flute.line(1, "r:3 | r | D5:1 F5 A5 | G5:2 F5:1 | D5:3 | A5:2 F5:1 | r:3 | r", 72, tie=.95)
    flute.line(17, "r:3 | r | r | A5:1 D6 E6 | D6:2 Bb5:1 | A5:3 | r:3 | r", 78, tie=.95)
    flute.line(25, "r:3 | r | A5:2 G5:1 | F5:3 | r:1 D5 G5 | A5:2 F5:1 | r:3 | E5", 76, tie=.95)
    strings.line(33, "D5:3 | E5 | F5:2 E5:1 | D5:3 | D5:2 Bb4:1 | A4:3 | D5 | C#5", 84)
    strings.line(41, "F4:3 | F4 | F4 | F4 | G4 | F4 | E4 | E4", 70)

    # Third layer: change ringing. The bells play the whole call, again and again in another order.
    bells = p.part('Bells', 'churchbell', -27, pan=0., hall=-5, stem='peal', loose=.5)
    harp = p.part('Harp', 'harp', -27, pan=.3, hall=-9, stem='peal')
    horn = p.part('Horns', 'horn', -26, pan=-.15, hall=-8, stem='peal')
    pulse = p.part('Frame drum', 'frame', -32, hall=-12, stem='peal')
    changes = ['A4 D4 E4 D5', 'D4 A4 D5 E4', 'D4 D5 A4 E4', 'D5 D4 E4 A4', 'D5 E4 D4 A4', 'E4 D5 A4 D4']
    for round_ in range(12):
        for k, n in enumerate(changes[round_ % 6].split()): bells.note(round_ * 12 + k * 3, 6, n, 84 - 4 * (k % 2))
    arpeggio(harp, 1, [root + ' ' + upper + ' ' + ' '.join(v[:-1] + str(int(v[-1]) + 1) for v in upper.split()) for root, upper in plan], [[0, 1, 2, 3, 4, 5], [0, 2, 3, 5, 4, 3]], .5, 70, 2, breathe=.08)
    horn.line(9, "A3:1 D4:2 | E4:2 F4:1 | D4:3 | r:3 | Bb3:1 D4:2 | F4:2 D4:1 | E4:3 | C#4", 80, tie=.96)
    horn.line(33, "F4:2 D4:1 | G4:2 E4:1 | A4:3 | r:3 | G4:1 D4 Bb3 | A3:3 | D4 | E4", 84, tie=.96)
    pulse.hits(range(1, 49), 'x.--..', .5, 78)
    return p


# ================================================================================================
# The keepers of the belfry: a hunt in triple time that never lets the second beat land.
# ================================================================================================
def keeper():
    p = Piece('keeper', 172, 48, (6, 8), tail=5, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-18, stem='hunt', loose=.4)
    dulcimer = p.part('Dulcimer', 'dulcimer', -28, pan=-.35, hall=-15, stem='hunt', loose=.4)
    horn = p.part('Horns', 'horn', -22.5, pan=-.12, hall=-11, stem='hunt')
    strings = p.part('Strings', 'strings', -24, pan=.08, hall=-12, stem='hunt')
    brass = p.part('Low brass', 'brass', -24.5, pan=.12, hall=-14, stem='hunt')
    bell = p.part('Bell', 'churchbell', -26, hall=-9, stem='hunt')
    taiko = p.part('Taiko', 'taiko', -23, hall=-15, stem='hunt', loose=.3)
    frame = p.part('Frame drum', 'frame', -26, pan=-.25, hall=-18, stem='hunt', loose=.3)
    crash = p.part('Crash', 'crash', -30, hall=-15, stem='hunt')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-15, stem='hunt')

    roots = {'Dm': 38, 'Gm': 43, 'Bb': 46, 'A': 45, 'C': 48, 'F': 41, 'Eb': 39, 'E': 40}
    thirds = {'Dm': (62, 65, 69), 'Gm': (62, 67, 70), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'C': (60, 64, 67), 'F': (60, 65, 69), 'Eb': (63, 67, 70), 'E': (62, 64, 70)}
    A = ['Dm', 'Dm', 'Bb', 'C', 'Dm', 'Gm', 'E', 'A']
    B = ['F', 'C', 'Gm', 'Dm', 'Bb', 'F', 'Eb', 'A']
    C = ['Dm', 'Eb', 'Dm', 'Eb', 'Gm', 'Dm', 'E', 'A']
    plan = ['Dm', 'Dm', 'Eb', 'A'] * 2 + A + B + C + A + ['Bb', 'C', 'Dm', 'Dm', 'Gm', 'Bb', 'A', 'A']
    for bar, chord in enumerate(plan):
        beat, root = bar * 3, roots[chord]
        line = (root, root + 12, root + 7, root, root + 12, root + 7) if bar % 2 == 0 else (root, None, root + 7, root + 12, root + 7, root)
        for k, n in enumerate(line):
            if n is not None: low.note(beat + k * .5, .36, n, 88 + (18 if k in (0, 3) else -8))
        if bar >= 8:
            a, b, c = (n + 12 for n in thirds[chord])
            for k, n in enumerate((a, b, c, a + 12, c, b)):
                if bar % 4 != 3 or k < 4: dulcimer.note(beat + k * .5, .4, n, 78 + (14 if k in (0, 3) else 0))
        brass.note(beat, 1.2, root, 94)
        if bar % 2: brass.note(beat + 1.5, 1.2, root + 7, 84)
    hunt = "A3:.5 D4:1 E4:1 F4:.5 | E4:1 C4:.5 A3:1.5 | D4:1 F4:.5 Bb4:1.5 | G4:1 E4:.5 C4:1.5 | A3:.5 D4:1 E4:1 F4:.5 | G4:1 F4:.5 D4:1.5 | E4:1 D4:.5 Bb3:1.5 | C#4:1.5 E4"
    p.mark(1, 'Somebody stirs')
    horn.line(5, "D4:1.5 A3 | D4 E4 | Eb4:1 D4:.5 Bb3:1.5 | A3:3", 92, tie=.94)
    p.mark(9, 'The hunt')
    horn.line(9, hunt, 100, tie=.93)
    strings.line(9, "F4:3 | A4 | F4 | E4 | F4 | Bb4 | Bb4 | A4", 78)
    p.mark(17, 'Over the beams')
    strings.line(17, "C5:1.5 A4:1 C5:.5 | E5:1.5 C5 | D5:1 Bb4:.5 G4:1.5 | A4:3 | D5:1.5 F5 | C5:1 A4:.5 F4:1.5 | G4:1 Bb4:.5 Eb5:1.5 | E5:1.5 C#5", 98)
    strings.line(17, "A4:1.5 F4 | G4 G4 | Bb4 D4 | F4:3 | Bb4:1.5 D5 | A4 C4 | Eb4 G4 | A4 A4", 82)
    p.mark(25, 'Eye to eye')
    horn.line(25, "D4:1 D4:.5 D4:1.5 | Eb4:1 Bb3:.5 G3:1.5 | D4:1 D4:.5 F4:1.5 | G4:1 Eb4:.5 Bb3:1.5 | Bb3:1 D4:.5 G4:1.5 | F4:1 D4:.5 A3:1.5 | E4:3 | C#4", 98, tie=.92)
    strings.line(25, "A4:3 | Bb4 | A4 | Bb4 | D5 | D5 | Bb4 | A4", 86)
    p.mark(33, 'The hunt, together')
    horn.line(33, hunt, 106, tie=.93)
    strings.line(33, hunt, 98, shift=12)
    p.mark(41, 'And round again')
    strings.line(41, "F5:1.5 D5 | G5 E5 | A5:3 | F5:1.5 D5 | Bb5 G5 | F5 D5 | E5:3 | C#5:1.5 A4", 100)
    horn.line(41, "D4:3 | E4 | F4:1.5 A4 | D4:3 | G4 | F4:1.5 D4 | E4:3 | A3", 96)
    for bar, n in ((1, 'D3'), (3, 'D3'), (9, 'D3'), (17, 'A3'), (25, 'D3'), (27, 'D3'), (33, 'D3'), (41, 'A3')): bell.note((bar - 1) * 3, 6, n, 96)
    taiko.hits(range(1, 9), 'X..x..', .5, 88)
    taiko.hits(range(9, 25), 'X.xX.-', .5, 98)
    taiko.hits(range(25, 33), 'X..X..', .5, 92)
    taiko.hits(range(33, 48), 'X.xX.x', .5, 102)
    taiko.hits((8, 24, 48), 'xxxXXX', .5, 100)
    frame.hits(range(1, 49), 'x-xx-x', .5, 82)
    for bar in (9, 17, 33, 41): crash.note((bar - 1) * 3, 4, 60, 100)
    for bar in (9, 33): swell.note((bar - 1) * 3 - 3 * 172 / 60, 6, 60, 92)

    # Fury: choir on the beats that were left out, and iron.
    choir = p.part('Choir', 'choir', -26, hall=-9, stem='fury', loose=.5)
    high = p.part('High spiccato', 'spiccato', -26, pan=-.3, hall=-14, stem='fury', loose=.3)
    toms = p.part('Low toms', 'tomlow', -25, pan=.3, hall=-16, stem='fury', loose=.3)
    anvil = p.part('Anvil', 'anvil', -33, pan=.4, hall=-12, stem='fury', loose=.2)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for at in (1, 2.5): [choir.note(bar * 3 + at, .45, n, 100) for n in (a, c)]
        for k, n in enumerate((c, a + 12, b + 12, c, b + 12, a + 12)): high.note(bar * 3 + k * .5, .24, n + (0 if n > 72 else 12), 92 + (16 if k in (0, 3) else 0))
    toms.hits(range(1, 49), 'x.xx.xx-x-xx', .25, 86)
    anvil.hits(range(2, 49, 2), '...x..', .5, 92)
    return p


# ================================================================================================
# The Cliff Monastery: a house of scales. Whenever one hand goes up, the other goes down.
# ================================================================================================
def monastery():
    p = Piece('monastery', 74, 36, tail=8, loud=-22)
    drone = p.part('Drone', 'drone', -36, hall=-14, stem='house')
    upper = p.part('Right hand', 'piano', -25, pan=.14, hall=-8, stem='house')
    lower = p.part('Left hand', 'piano', -27, pan=-.14, hall=-8, stem='house')
    tick = p.part('Kalimba', 'kalimba', -33, pan=-.38, hall=-8, stem='house', loose=.5)
    low = p.part('Low strings', 'strings', -32, pan=.12, hall=-9, stem='house')
    bell = p.part('Far bell', 'churchbell', -34, pan=.08, hall=-3, stem='house')

    chords = {'D': 'D3 A3 D4 E4', 'Dm': 'D3 A3 D4 F4', 'C': 'C3 G3 C4 E4', 'F': 'F2 F3 A3 C4', 'G': 'G2 G3 B3 D4', 'Em': 'E3 G3 B3 E4', 'Am': 'A2 A3 C4 E4'}
    theme = ['D D', 'C D', 'F G', 'D D', 'G Em', 'Dm Am', 'Dm G', 'Am Dm']
    walk = ['D D', 'C C', 'G G', 'D D', 'F F', 'C C', 'Em Am', 'D D']
    lift = ['F F', 'C C', 'G G', 'Dm Dm', 'F F', 'Em Em', 'G G', 'Am Am']
    plan = [half for bar in theme + walk + theme + lift + ['D D'] * 4 for half in bar.split()]
    rise = "A4:2 D5 | E5:3 D5:1 | C5:2 B4 | A4:4 | D5:2 G5 | F5:2 E5 | D5:2 B4 | C5:1 B4 A4:2"
    sink = "D3:2 A2 | C3:3 D3:1 | F3:2 G3 | D3+A3:4 | G3:2 E3 | D3:2 A3 | F3:2 G3 | A3:2 D3"
    drone.note(0, 150, 'D2', 80)
    p.mark(1, 'The balance')
    upper.line(1, rise, 72, tie=1.3)
    lower.line(1, sink, 66, tie=1.3)
    p.mark(9, 'Empty galleries')
    upper.line(9, "r:4 | r:2 G4:1 E4 | r:4 | r:1 A4:.5 D5 E5:2 | r:4 | r:2 E5:1 C5 | B4:2 A4 | r:4", 60, tie=1.15)
    lower.line(9, "D3+A3:4 | C3+G3 | G2+D3 | D3+A3 | F2+C3 | C3+G3 | E3:2 A2 | D3+A3:4", 58, tie=1.2)
    p.mark(17, 'The balance, with the shutters open')
    upper.line(17, rise, 78, tie=1.3)
    upper.line(17, "D4:2 A4 | G4:3 A4:1 | A4:2 G4 | D4:4 | B4:2 B4 | A4:2 C5 | A4:2 G4 | E4:2 F4", 56, tie=1.2)
    lower.line(17, sink, 70, tie=1.3)
    p.mark(25, 'Up the hoist')
    upper.line(25, "A4:1 D5 E5:2 | G5:3 E5:1 | D5:2 B4 | D5:4 | C5:1 F5 A5:2 | G5:2 E5 | D5:1 E5 B4:2 | A4:4", 76, tie=1.3)
    lower.line(25, "F3:2 C3 | C3:3 G3:1 | G2:2 D3 | D3:4 | F3:2 A2 | E3:2 B2 | G2:2 G3 | A2+E3:4", 66, tie=1.3)
    upper.line(33, "r:4 | A4:1 D5 E5:2 | r:4 | r:4", 56, tie=2)
    lower.line(33, "D3+A3:4 | r:4 | D3+A3:4 | r:4", 54, tie=1.4)
    for bar in range(36):
        # A pan on one side, a pan on the other.
        a, b = chords[plan[bar * 2]].split(), chords[plan[bar * 2 + 1]].split()
        tick.note(bar * 4, 1, a[2], 78)
        tick.note(bar * 4 + 1.5, 1, a[3], 52)
        tick.note(bar * 4 + 2, 1, b[2], 66)
        if bar % 2: tick.note(bar * 4 + 3.5, 1, b[3], 48)
        for k, voicing in enumerate((a, b)): low.note(bar * 4 + k * 2, 2.05, voicing[1], 62)
    for bar in (1, 17, 33): bell.note((bar - 1) * 4, 8, 'D3', 76)
    bell.note(24 * 4, 8, 'A3', 66)

    # Second layer: the house at work. It grows with every brake that is off.
    dulcimer = p.part('Dulcimer', 'dulcimer', -30, pan=-.32, hall=-11, stem='work', loose=.6)
    pluck = p.part('Low spiccato', 'spiccato', -29, pan=.24, hall=-13, stem='work', loose=.5)
    frame = p.part('Frame drum', 'frame', -31, pan=-.12, hall=-12, stem='work', loose=.6)
    shaker = p.part('Shaker', 'shaker', -38, pan=.36, hall=-13, stem='work', loose=.6)
    for half, chord in enumerate(plan):
        v, at = chords[chord].split(), half * 2
        up = half % 2 == 0
        for k, n in enumerate((v[1], v[2], v[3], v[2]) if up else (v[3], v[2], v[1], v[2])): dulcimer.note(at + k * .5, .8, n, 82 - 9 * (k % 2) - 5 * (k > 1))
        pluck.note(at, .4, v[0], 88)
        if up: pluck.note(at + 1.5, .4, v[1], 66)
    frame.hits(range(1, 37), 'x..-..x...-.x...', .25, 78)
    shaker.hits(range(1, 37), '..-...-...-...--', .25, 80)

    # Third layer: the wing. It opens when the hero can fly.
    flute = p.part('Flute', 'whistle', -26, pan=.2, hall=-6, stem='wing')
    harp = p.part('Harp', 'harp', -28, pan=-.26, hall=-8, stem='wing')
    strings = p.part('Strings', 'strings', -28, pan=-.05, hall=-8, stem='wing')
    air = p.part('Choir', 'choir', -34, hall=-5, stem='wing')
    descant = "r:2 A5 | G5:3 F5:1 | A5:2 D6 | A5:4 | B5:2 G5 | A5:2 C6 | F5:2 D5 | E5:2 D5"
    flute.line(1, "r:4 | r | r | A4:1 D5 E5:2 | r:4 | r | r | D5:4", 70, tie=.96)
    flute.line(9, "A5:3 G5:1 | E5:4 | D5:1 G5 B5:2 | A5:4 | F5:1 A5 C6:2 | G5:3 E5:1 | G5:2 E5 | D5:4", 74, tie=.96)
    flute.line(17, descant, 78, tie=.96)
    flute.line(33, "A5:1 D6 E6:2 | D6:4 | r:4 | r", 66, tie=.96)
    strings.line(25, "C5:4 | E5:2 G5 | B4:4 | F5:2 A5 | F5:4 | B4:2 E5 | G5:4 | E5:2 C5", 82)
    strings.line(17, "D5:4 | E5:3 D5:1 | C5:2 B4 | D5:4 | B4 | A4:2 C5 | A4:2 B4 | E5:2 D5", 70)
    for half, chord in enumerate(plan):
        v = chords[chord].split()
        high = [n[:-1] + str(int(n[-1]) + 1) for n in v[1:]]
        for k, n in enumerate((v[1], v[2], high[0], high[1])):
            if half % 4 != 3 or k < 3: harp.note(half * 2 + k * .5, 2, n, 70 + (10 if k == 0 else 0))
    for half, chord in enumerate(plan):
        for n in chords[chord].split()[-2:] if chord != 'D' else ('A3', 'D4'): air.note(half * 2, 2.1, n, 56)
    return p


# ================================================================================================
# The Bearer: five beats to the bar, like the five studs on each bowl. One more layer for every clasp.
# ================================================================================================
def bearer():
    p = Piece('bearer', 132, 40, (5, 4), tail=6, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-17, stem='yoke', loose=.4)
    horn = p.part('Horns', 'horn', -22, pan=-.12, hall=-11, stem='yoke')
    brass = p.part('Low brass', 'brass', -23.5, pan=.12, hall=-14, stem='yoke')
    strings = p.part('Strings', 'strings', -25, pan=.06, hall=-12, stem='yoke')
    taiko = p.part('Taiko', 'taiko', -22.5, hall=-14, stem='yoke', loose=.3)
    bowl = p.part('Bowl', 'churchbell', -27, hall=-8, stem='yoke')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-15, stem='yoke')
    crash = p.part('Crash', 'crash', -31, hall=-15, stem='yoke')

    roots = {'Dm': 38, 'Gm': 43, 'Bb': 46, 'A': 45, 'C': 48, 'F': 41, 'Eb': 39, 'E': 40}
    thirds = {'Dm': (62, 65, 69), 'Gm': (62, 67, 70), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'C': (60, 64, 67), 'F': (60, 65, 69), 'Eb': (63, 67, 70), 'E': (62, 64, 70)}
    A = ['Dm', 'C', 'Bb', 'A', 'Dm', 'Gm', 'Eb', 'A']
    B = ['F', 'C', 'Gm', 'Dm', 'Bb', 'F', 'Gm', 'A']
    C = ['Dm', 'Eb', 'Dm', 'Eb', 'Gm', 'Dm', 'E', 'A']
    plan = ['Dm', 'Dm', 'Eb', 'A'] + A + B + C + A + ['Dm', 'Eb', 'Dm', 'A']
    for bar, chord in enumerate(plan):
        beat, r = bar * 5, roots[chord]
        # Three steps, and two to catch up with the load.
        for k, n in enumerate((r, None, r + 12, r + 7, r + 12, None, r, r + 7, r + 12, None)):
            if n is not None: low.note(beat + k * .5, .4, n, 88 + (18 if k in (0, 6) else -6))
        brass.note(beat, 2.4, r, 98)
        brass.note(beat + 3, 1.5, r + 7, 88)
    yoke = "A3:1 D4 E4 D4:2 | C4:1.5 E4:.5 G4:1 E4:2 | D4:1 F4 Bb3 D4:2 | C#4:3 A3:2 | A3:1 D4 E4 F4:2 | G4:1.5 F4:.5 D4:1 Bb3:2 | Eb4:1 G4 Eb4 Bb3:2 | A3:3 E4:2"
    p.mark(1, 'It gets up')
    horn.line(1, "D3+A3:5 | r:3 A3:2 | Bb3:3 G3:2 | A3:5", 92, tie=.95)
    p.mark(5, 'The yoke')
    horn.line(5, yoke, 102, tie=.94)
    strings.line(5, "F5:3 D5:2 | E5:3 C5:2 | D5:3 Bb4:2 | E5:3 C#5:2 | D5:3 A4:2 | D5:3 G4:2 | Bb4:3 G4:2 | A4:3 C#5:2", 80)
    p.mark(13, 'Against the weight')
    strings.line(13, "C5:1 A4 F4 C5:2 | E5:1.5 D5:.5 C5:1 G4:2 | D5:1 Bb4 G4 D5:2 | F5:1.5 E5:.5 D5:1 A4:2 | F5:1 D5 Bb4 F5:2 | A5:1.5 G5:.5 F5:1 C5:2 | Bb4:1 D5 G5 Bb5:2 | A5:3 C#5:2", 98)
    horn.line(13, "F3:3 A3:2 | G3:3 C4:2 | Bb3:3 G3:2 | A3:3 D4:2 | Bb3:3 D4:2 | C4:3 A3:2 | D4:3 Bb3:2 | E4:3 C#4:2", 88, tie=.95)
    p.mark(21, 'The breath')
    horn.line(21, "D4:3 r:2 | Eb4:3 r:2 | D4:3 F4:2 | G4:3 Eb4:2 | Bb3:1 D4 G4 D4:2 | A3:1 D4 F4 D4:2 | E4:5 | C#4", 98, tie=.94)
    strings.line(21, "r:3 A4:1 D5 | r:3 Bb4:1 Eb5 | r:3 A4:1 D5 | r:3 Bb4:1 G5 | D5:3 Bb4:2 | F5:3 D5:2 | E5:3 Bb4:2 | A4:5", 90)
    p.mark(29, 'The yoke, higher')
    horn.line(29, yoke, 106, tie=.94)
    strings.line(29, yoke, 98, shift=12)
    p.mark(37, 'And round again')
    horn.line(37, "D3+A3:5 | Bb3:3 G3:2 | D4:3 A3:2 | C#4:5", 96, tie=.95)
    strings.line(37, "D5:5 | Eb5 | F5:3 D5:2 | E5:5", 84)
    taiko.hits(range(1, 5), 'X.....X...', .5, 92)
    taiko.hits(range(5, 21), 'X..x..X.x.', .5, 98)
    taiko.hits(range(21, 29), 'X.....X.X.', .5, 96)
    taiko.hits(range(29, 40), 'X..x..X.xx', .5, 102)
    taiko.hits((4, 12, 20, 28, 40), 'X.x.x.XxXx', .5, 98)
    for bar, n in ((1, 'D3'), (5, 'D3'), (13, 'A3'), (21, 'D3'), (23, 'D3'), (29, 'D3'), (37, 'D3')): bowl.note((bar - 1) * 5, 6, n, 98)
    for bar in (5, 13, 29): crash.note((bar - 1) * 5, 4, 60, 100)
    for bar in (5, 29): swell.note((bar - 1) * 5 - 3 * 132 / 60, 6, 60, 92)

    # The first clasp has gone: voices on the two short beats, and rattling chains.
    choir = p.part('Choir', 'choir', -26, hall=-9, stem='strain', loose=.5)
    dulcimer = p.part('Dulcimer', 'dulcimer', -27, pan=-.34, hall=-14, stem='strain', loose=.4)
    toms = p.part('Low toms', 'tomlow', -25, pan=.3, hall=-15, stem='strain', loose=.3)
    frame = p.part('Frame drum', 'frame', -27, pan=-.24, hall=-16, stem='strain', loose=.3)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for at in (3, 4): [choir.note(bar * 5 + at, .8, n, 100) for n in (a, c)]
        for k, n in enumerate((a, b, c, a + 12, c, b, a + 12, c, b, a)): dulcimer.note(bar * 5 + k * .5, .4, n + 12 if n < 70 else n, 80 + (14 if k in (0, 6) else 0))
    toms.hits(range(1, 41), 'x..x..x.x.x.', 5 / 12, 86)
    frame.hits(range(1, 41), 'x-x-x-x-xx', .5, 84)

    # The second: the roof begins to move. Bells, and strings that climb while the horns go down.
    bells = p.part('Bells', 'churchbell', -27, pan=-.05, hall=-6, stem='roof', loose=.5)
    high = p.part('High spiccato', 'spiccato', -25.5, pan=-.28, hall=-14, stem='roof', loose=.3)
    trumpet = p.part('High brass', 'brass', -25, pan=.2, hall=-12, stem='roof')
    anvil = p.part('Anvil', 'anvil', -33, pan=.4, hall=-12, stem='roof', loose=.2)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        run = (a, b, c, a + 12, b + 12, c, a + 12, b + 12, c + 12, b + 12) if bar % 2 == 0 else (c + 12, b + 12, a + 12, c, b, a + 12, c, b, a, b)
        for k, n in enumerate(run): high.note(bar * 5 + k * .5, .24, n + (0 if n > 70 else 12), 92 + (16 if k in (0, 6) else 0))
        if bar % 2 == 0: bells.note(bar * 5, 5, thirds[chord][0], 90)
        elif bar % 4 == 1: bells.note(bar * 5 + 3, 4, thirds[chord][2] - 12, 78)
    trumpet.line(5, "D4:3 r:2 | r:5 | D4:3 r:2 | r:3 E4:2 | F4:3 r:2 | r:5 | Eb4:3 r:2 | C#4:5", 92, tie=.9)
    trumpet.line(21, "D4:1 D4 D4 F4:2 | Eb4:1 Eb4 Eb4 G4:2 | D4:1 D4 D4 F4:2 | Eb4:1 G4 Eb4 Bb3:2 | D4:3 r:2 | F4:3 r:2 | E4:5 | A3", 96, tie=.9)
    trumpet.line(29, "D4:3 r:2 | r:5 | D4:3 r:2 | r:3 E4:2 | F4:3 r:2 | r:5 | Eb4:3 r:2 | C#4:5", 98, tie=.9)
    anvil.hits(range(1, 41), '......x...', .5, 92)
    return p


# ================================================================================================
# The Lighthouse: a ray that comes back. After its middle every line runs backwards, note for note.
# ================================================================================================
def lighthouse():
    p = Piece('lighthouse', 66, 32, tail=9, loud=-22)
    drone = p.part('Drone', 'drone', -36, hall=-14, stem='deep')
    lead = p.part('Piano', 'piano', -25, pan=-.1, hall=-6, stem='deep')
    echo = p.part('Glass', 'crystal', -34, pan=.4, hall=-3, stem='deep')
    low = p.part('Low strings', 'strings', -31, pan=.1, hall=-8, stem='deep')
    bell = p.part('Buoy', 'churchbell', -35, pan=-.3, hall=-2, stem='deep')

    chords = {'D': 'D3 A3 D4 E4', 'Am': 'A2 E3 C4 E4', 'Em': 'E3 G3 B3 E4', 'Bb': 'Bb2 F3 Bb3 D4', 'G': 'G2 D3 B3 D4', 'F': 'F2 C3 A3 G4', 'C': 'C3 G3 C4 E4', 'Dm': 'D3 A3 D4 F4', 'Gm': 'G2 D3 Bb3 D4', 'A': 'A2 E3 A3 D4'}
    there = [('A4', 2), ('D5', 2), ('E5', 3), ('D5', 1), ('B4', 2), ('A4', 2), ('F4', 4), ('G4', 2), ('B4', 2), ('A4', 3), ('G4', 1), ('E4', 2), ('F4', 2), ('D4', 4)]
    deeper = [('D4', 1), ('F4', 1), ('A4', 2), ('C5', 3), ('Bb4', 1), ('G4', 2), ('Bb4', 2), ('A4', 4), ('F5', 2), ('E5', 2), ('D5', 3), ('Bb4', 1), ('G4', 2), ('E4', 2), ('A4', 4)]
    plan = ['D', 'Am', 'Em', 'Bb', 'G', 'F', 'C', 'D'] + ['Dm', 'F', 'Gm', 'Dm', 'Bb', 'Gm', 'Em', 'A']
    plan += plan[::-1]

    def run(part, beat, notes, velocity, shift=0, tie=1.25):
        for name, length in notes:
            part.note(beat, length * tie, midi(name) + shift, velocity)
            beat += length
    drone.note(0, 134, 'D2', 78)
    drone.note(48, 30, 'A2', 54)
    p.mark(1, 'Down')
    run(lead, 0, there, 72)
    p.mark(9, 'Below the sea')
    run(lead, 32, deeper, 76)
    p.mark(17, 'The mirror')
    run(lead, 64, deeper[::-1], 76)
    p.mark(25, 'And back')
    run(lead, 96, there[::-1], 72)
    # The glass answers two bars later and very high, as a reflection does: it turns the other way.
    for start, notes in ((8, there), (40, deeper), (72, deeper[::-1]), (104, there[::-1])):
        beat = start
        for name, length in notes:
            if length >= 2 and beat < 126: echo.note(beat, length * 1.5, 2 * midi('A5') - 12 - midi(name) - (1 if (2 * midi('A5') - 12 - midi(name)) % 12 in (1, 3, 6, 8) else 0), 54)
            beat += length
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        low.note(bar * 4, 4.1, v[0], 66)
        low.note(bar * 4 + 2, 2.1, v[1], 52)
    for bar in (0, 8, 16, 24): bell.note(bar * 4 + .02, 9, 'D3', 72)
    for bar in (4, 12, 19, 27): bell.note(bar * 4 + 2, 8, 'A3', 52)

    # Second layer: glass everywhere. It grows with the bow, and with the water that leaves the sleeve.
    harp = p.part('Harp', 'harp', -29, pan=-.3, hall=-8, stem='glass', loose=.6)
    kal = p.part('Kalimba', 'kalimba', -31, pan=.34, hall=-8, stem='glass', loose=.6)
    choir = p.part('Choir', 'choir', -34, hall=-4, stem='glass')
    pulse = p.part('Low spiccato', 'spiccato', -32, pan=.16, hall=-13, stem='glass', loose=.5)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        high = [n[:-1] + str(int(n[-1]) + 1) for n in v[1:]]
        wave = (v[1], v[2], v[3], high[0], high[1], high[0], v[3], v[2])
        if bar >= 16: wave = wave[::-1]
        for k, n in enumerate(wave): harp.note(bar * 4 + k * .5, 1.6, n, 66 + (12 if k == 0 else 0) - 4 * (k % 2))
        for k, at in enumerate((0, 1.5, 3) if bar < 16 else (1, 2.5, 4 - .001)):
            if bar % 2 == 0 or k: kal.note(bar * 4 + min(at, 3.5), 1, high[(k + bar) % 3], 62)
        for n in v[2:]: choir.note(bar * 4, 4.1, n, 54)
        pulse.note(bar * 4, .4, v[0], 74)
        pulse.note(bar * 4 + 2.5, .4, v[1], 58)

    # Third layer: the lens stands upright, and the ray goes up.
    flute = p.part('Flute', 'whistle', -26, pan=.22, hall=-5, stem='beam')
    strings = p.part('Strings', 'strings', -27, pan=-.08, hall=-7, stem='beam')
    horn = p.part('Horn', 'horn', -31, pan=-.2, hall=-7, stem='beam')
    run(flute, 0, [('A5', 3), ('B5', 1), ('C6', 4), ('B5', 2), ('G5', 2), ('F5', 2), ('A5', 2), ('B5', 3), ('D6', 1), ('C6', 4), ('G5', 2), ('A5', 2), ('A5', 4)], 72, tie=.97)
    run(flute, 96, [('A5', 3), ('B5', 1), ('C6', 4), ('B5', 2), ('G5', 2), ('F5', 2), ('A5', 2), ('B5', 3), ('D6', 1), ('C6', 4), ('G5', 2), ('A5', 2), ('A5', 4)][::-1], 72, tie=.97)
    for start, notes in ((32, deeper), (64, deeper[::-1])): run(strings, start, notes, 82, 12, .99)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        if bar < 8 or bar >= 24:
            for n in v[2:]: strings.note(bar * 4, 4.05, n, 62)
        horn.note(bar * 4, 3.9, v[1], 64)
    return p


# ================================================================================================
# The Lamplighter: seven quavers, two steps and a longer one, always on around the ring.
# ================================================================================================
def lamplighter():
    p = Piece('lamplighter', 150, 48, (7, 8), tail=6, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-16, stem='walk', loose=.4)
    dulcimer = p.part('Dulcimer', 'dulcimer', -26, pan=-.3, hall=-12, stem='walk', loose=.4)
    strings = p.part('Strings', 'strings', -23.5, pan=.04, hall=-11, stem='walk')
    horn = p.part('Horns', 'horn', -25, pan=-.14, hall=-11, stem='walk')
    taiko = p.part('Taiko', 'taiko', -23.5, hall=-14, stem='walk', loose=.3)
    shaker = p.part('Shaker', 'shaker', -35, pan=.34, hall=-13, stem='walk', loose=.5)
    crash = p.part('Crash', 'crash', -32, hall=-15, stem='walk')
    glass = p.part('Glass', 'crystal', -30, pan=.4, hall=-6, stem='walk')

    roots = {'Dm': 38, 'C': 48, 'Bb': 46, 'A': 45, 'Gm': 43, 'F': 41, 'Eb': 39, 'Em': 40}
    thirds = {'Dm': (62, 65, 69), 'C': (60, 64, 67), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'Gm': (62, 67, 70), 'F': (60, 65, 69), 'Eb': (63, 67, 70), 'Em': (64, 67, 71)}
    round_ = ['Dm', 'C', 'Bb', 'A']            # the ground goes down four steps, and begins again
    far = ['Gm', 'Dm', 'Eb', 'A']
    plan = round_ * 4 + far * 2 + round_ * 4 + far
    plan = (plan + round_)[:48]
    for bar, chord in enumerate(plan):
        beat, r = bar * 3.5, roots[chord]
        a, b, c = thirds[chord]
        for k, n in enumerate((r, r + 12, r + 7, r + 12, r, r + 7, r + 12)): low.note(beat + k * .5, .4, n, 90 + (16 if k in (0, 2, 4) else -8))
        for k, n in enumerate((a, c, b, c, a + 12, c, b)): dulcimer.note(beat + k * .5, .5, n + 12, 78 + (12 if k in (0, 2, 4) else 0))
        horn.note(beat, 1.9, a - 12, 74)
        horn.note(beat + 2, 1.4, c - 12, 70)
    walk = "D5:1 A4 E5:1.5 | G5:1 E5 C5:1.5 | F5:1 D5 Bb4:1.5 | A4:2 C#5:1.5 | D5:1 E5 F5:1.5 | E5:1 G5 E5:1.5 | D5:1 F5 Bb5:1.5 | A5:3.5"
    turn = "Bb5:1 G5 D5:1.5 | F5:1 D5 A4:1.5 | G5:1 Eb5 Bb4:1.5 | C#5:2 E5:1.5"
    p.mark(1, 'From post to post')
    strings.line(1, walk, 92, tie=.96)
    p.mark(9, 'The second round')
    strings.line(9, walk, 96, tie=.96)
    strings.line(9, "A4:3.5 | C5 | D5 | E5 | A4 | C5 | F5 | E5", 72)
    p.mark(17, 'A glint')
    strings.line(17, turn, 94, tie=.96)
    strings.line(21, turn, 98, tie=.96)
    p.mark(25, 'Around once more')
    strings.line(25, walk, 100, tie=.96)
    strings.line(33, walk, 102, tie=.96)
    strings.line(33, walk, 82, shift=-12, tie=.96)
    strings.line(41, turn, 96, tie=.96)
    strings.line(45, "D5:1 A4 E5:1.5 | E5:3.5 | D5:1 Bb4 F5:1.5 | E5:3.5", 90, tie=.96)
    for bar in range(0, 48, 2): glass.note(bar * 3.5 + 3, 1.5, 'A5' if bar % 4 else 'E6', 66)
    taiko.hits(range(1, 49), 'X.x.X..', .5, 94)
    taiko.hits((8, 16, 24, 32, 40, 48), 'X.xxXxX', .5, 100)
    shaker.hits(range(1, 49), 'x-x-x--', .5, 80)
    for bar in (1, 17, 25, 41): crash.note((bar - 1) * 3.5, 4, 60, 96)

    # The first shutter has gone: it turns back whenever it likes. Voices between the steps.
    choir = p.part('Choir', 'choir', -26, hall=-8, stem='hood', loose=.5)
    pizz = p.part('High spiccato', 'spiccato', -26, pan=-.24, hall=-13, stem='hood', loose=.3)
    frame = p.part('Frame drum', 'frame', -26, pan=.26, hall=-14, stem='hood', loose=.3)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        beat = bar * 3.5
        for n in (a, c): choir.note(beat + 1, .9, n, 96), choir.note(beat + 2.5, .9, n, 88)
        figure = (a + 12, b + 12, c + 12, b + 12, a + 24, c + 12, b + 12)
        for k, n in enumerate(figure if bar % 2 == 0 else figure[::-1]): pizz.note(beat + k * .5, .24, n, 86 + (14 if k in (0, 2, 4) else 0))
    frame.hits(range(1, 49), 'x-xx-x-', .5, 86)

    # The second: every pipe is open. Bells on the long step, and brass that carries the light on.
    bells = p.part('Bells', 'churchbell', -27, pan=-.05, hall=-6, stem='light', loose=.5)
    brass = p.part('High brass', 'brass', -24.5, pan=.18, hall=-12, stem='light')
    toms = p.part('Low toms', 'tomlow', -25, pan=-.3, hall=-15, stem='light', loose=.3)
    swell = p.part('Cymbal swell', 'swell', -32, hall=-14, stem='light')
    for bar, chord in enumerate(plan):
        if bar % 2 == 0: bells.note(bar * 3.5, 4, thirds[chord][0], 90)
        elif bar % 4 == 3: bells.note(bar * 3.5 + 2, 4, thirds[chord][2] - 12, 78)
    call = "D4:1 D4 A4:1.5 | G4:3.5 | F4:1 F4 D4:1.5 | E4:3.5"
    for bar in (1, 5, 9, 13, 25, 29, 33, 37): brass.line(bar, call, 94 if bar < 25 else 100, tie=.9)
    for bar in (17, 21, 41): brass.line(bar, "D4:1 G4 Bb4:1.5 | A4:3.5 | G4:1 Eb4 Bb3:1.5 | C#4:3.5", 96, tie=.9)
    brass.line(45, "D4:3.5 | E4 | F4 | E4", 92, tie=.95)
    toms.hits(range(1, 49), 'x.xx.xx', .5, 86)
    for bar in (9, 25, 33): swell.note((bar - 1) * 3.5 - 5, 5, 60, 88)
    return p


# ================================================================================================
# The Drowned Mill: a wheel. Eight steps against five and three, and every round begins where the last one was poured out.
# ================================================================================================
def mill():
    p = Piece('mill', 80, 40, tail=8, loud=-22)
    drone = p.part('Drone', 'drone', -36, hall=-14, stem='water')
    lead = p.part('Dulcimer', 'dulcimer', -26, pan=.12, hall=-8, stem='water', loose=.7)
    low = p.part('Low strings', 'strings', -31, pan=-.1, hall=-9, stem='water')
    drip = p.part('Drops', 'kalimba', -34, pan=-.4, hall=-5, stem='water', loose=.8)
    horn = p.part('Far horn', 'horn', -33, pan=.24, hall=-4, stem='water')

    chords = {'Dm': 'D3 A3 D4 F4', 'C': 'C3 G3 C4 E4', 'Bb': 'Bb2 F3 Bb3 D4', 'F': 'F2 C3 A3 C4', 'Gm': 'G2 D3 Bb3 D4', 'A': 'A2 E3 A3 C#4', 'Am': 'A2 E3 A3 C4', 'Eb': 'Eb3 G3 Bb3 Eb4'}
    A = ['Dm', 'C', 'Bb', 'Am', 'Dm', 'F', 'Gm', 'A']
    B = ['F', 'C', 'Gm', 'Dm', 'Bb', 'F', 'Eb', 'A']
    plan = A + B + A + B + ['Dm', 'C', 'Bb', 'Am', 'Gm', 'Gm', 'A', 'A']
    pour = "D4:1 A4:.5 F4 E4:1 D4 | E4:1 G4:.5 E4 D4:1 C4 | D4:1 F4:.5 D4 Bb3:1 F4 | E4:3 r:1 | F4:1 A4:.5 D5 C5:1 A4 | C5:1 A4:.5 F4 G4:1 A4 | Bb4:1 A4:.5 G4 F4:1 D4 | E4:3 r:1"
    under = "A4:1.5 C5:.5 A4:1 F4 | G4:1.5 E4:.5 G4:1 C5 | Bb4:1.5 G4:.5 D4:1 G4 | F4:3 r:1 | D5:1.5 Bb4:.5 F4:1 Bb4 | A4:1.5 C5:.5 F5:1 C5 | Bb4:1.5 G4:.5 Eb4:1 G4 | A4:3 r:1"
    drone.note(0, 162, 'D2', 78)
    p.mark(1, 'The race')
    lead.line(1, pour, 72, tie=1.4)
    p.mark(9, 'Below the lake')
    horn.line(9, "A3:4 | G3 | Bb3 | A3 | D4 | C4 | Bb3 | A3", 66, tie=.98)
    lead.line(9, "r:2 C5:.5 A4 F4:1 | r:4 | r:2 Bb4:.5 G4 D4:1 | r:4 | r:2 D5:.5 Bb4 F4:1 | r:4 | r:2 Bb4:.5 G4 Eb4:1 | r:4", 60, tie=1.6)
    p.mark(17, 'Another round')
    lead.line(17, pour, 78, tie=1.4)
    lead.line(17, "D3:2 A3 | C3:2 G3 | Bb2:2 F3 | A2:2 E3 | D3:2 A3 | F2:2 C3 | G2:2 D3 | A2:2 E3", 58, tie=1.3)
    p.mark(25, 'The boats')
    lead.line(25, under, 74, tie=1.4)
    p.mark(33, 'Poured out')
    lead.line(33, "D4:4 | r:2 G4:.5 E4 C4:1 | D4:4 | r:4 | Bb4:.5 A4 G4:1 D4:2 | r:4 | C#5:.5 A4 E4:1 A3:2 | r:4", 58, tie=1.8)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        low.note(bar * 4, 4.1, v[0], 66)
        low.note(bar * 4 + 2.5, 1.6, v[1], 50)
        # Drops fall in groups of three over the four.
        for k in range(bar % 2, 5, 2 + bar % 3): drip.note(bar * 4 + k * .75, 1, (v[2], v[3], v[1])[k % 3], 60)

    # Second layer: the wheels. It grows with the outlet and with the boats.
    pluck = p.part('Low spiccato', 'spiccato', -28, pan=.2, hall=-13, stem='wheel', loose=.5)
    harp = p.part('Harp', 'harp', -29, pan=-.28, hall=-9, stem='wheel', loose=.5)
    frame = p.part('Frame drum', 'frame', -30, pan=.1, hall=-12, stem='wheel', loose=.6)
    wood = p.part('Shaker', 'shaker', -38, pan=-.36, hall=-13, stem='wheel', loose=.6)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        # Eight quavers as five and three: that is how it limps, and never stops.
        for k, n in enumerate((v[0], None, v[1], v[2], None, v[0], v[2], v[1])):
            if n: pluck.note(bar * 4 + k * .5, .42, n, 84 + (14 if k in (0, 5) else -6))
        up = [v[1], v[2], v[3], v[1][:-1] + str(int(v[1][-1]) + 1), v[3]]
        for k, n in enumerate(up): harp.note(bar * 4 + k * .5, 1.4, n, 66 + (10 if k == 0 else 0))
        for k, n in enumerate((v[2], v[3], v[1][:-1] + str(int(v[1][-1]) + 1))): harp.note(bar * 4 + 2.5 + k * .5, 1.4, n, 62 + (8 if k == 0 else 0))
    frame.hits(range(1, 41), 'x..-.x-.', .5, 80)
    wood.hits(range(1, 41), '-.--.-.-', .5, 76)

    # Third layer: everything turns the right way round.
    flute = p.part('Flute', 'whistle', -26, pan=.24, hall=-6, stem='turn')
    strings = p.part('Strings', 'strings', -27, pan=-.06, hall=-8, stem='turn')
    choir = p.part('Choir', 'choir', -33, hall=-5, stem='turn')
    flute.line(1, "A5:3 G5:1 | G5:2 E5 | F5:3 D5:1 | E5:4 | D5:2 F5 | A5:3 C6:1 | Bb5:2 G5 | A5:4", 74, tie=.96)
    strings.line(9, under, 82, shift=0, tie=.98)
    flute.line(17, "D5:2 A5 | G5:3 E5:1 | F5:2 Bb5 | A5:4 | F5:1 A5 D6:2 | C6:3 A5:1 | Bb5:1 A5 G5:2 | E5:4", 78, tie=.96)
    strings.line(25, "C5:4 | E5 | D5 | F5 | F5 | A5 | G5 | E5", 84, tie=1.0)
    flute.line(33, "A5:4 | G5 | F5 | E5 | D5:2 Bb5 | A5:4 | C#6 | A5", 66, tie=.97)
    for bar, chord in enumerate(plan):
        for n in chords[chord].split()[-2:]: choir.note(bar * 4, 4.1, n, 56)
    return p


# ================================================================================================
# The Ferryman: two oars. Left and right in twelve quavers, and after them the wave.
# ================================================================================================
def ferryman():
    p = Piece('ferryman', 126, 40, (12, 8), tail=6, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-16, stem='oars', loose=.4)
    brass = p.part('Low brass', 'brass', -23.5, pan=.1, hall=-13, stem='oars')
    horn = p.part('Horns', 'horn', -22.5, pan=-.14, hall=-11, stem='oars')
    strings = p.part('Strings', 'strings', -25, pan=.05, hall=-11, stem='oars')
    taiko = p.part('Taiko', 'taiko', -22.5, hall=-14, stem='oars', loose=.3)
    bell = p.part('Ship bell', 'churchbell', -29, hall=-7, stem='oars')
    crash = p.part('Crash', 'crash', -31, hall=-14, stem='oars')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-14, stem='oars')

    roots = {'Dm': 38, 'C': 48, 'Bb': 46, 'A': 45, 'Gm': 43, 'F': 41, 'Eb': 39}
    thirds = {'Dm': (62, 65, 69), 'C': (60, 64, 67), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'Gm': (62, 67, 70), 'F': (60, 65, 69), 'Eb': (63, 67, 70)}
    A = ['Dm', 'Dm', 'C', 'Bb', 'Gm', 'Dm', 'Eb', 'A']
    B = ['F', 'C', 'Dm', 'Bb', 'Gm', 'F', 'Eb', 'A']
    plan = A + B + A + ['Gm', 'Dm', 'Eb', 'Dm', 'Gm', 'Bb', 'A', 'A'] + A
    for bar, chord in enumerate(plan):
        beat, r = bar * 6, roots[chord]
        # Pull, and let it glide.
        for k, n in enumerate((r, r, r + 12, r + 7, None, r + 12, r, r, r + 12, r + 7, r + 12, r + 7)):
            if n is not None: low.note(beat + k * .5, .4, n, 88 + (18 if k in (0, 6) else -8))
        brass.note(beat, 2.6, r, 100)
        brass.note(beat + 3, 2.6, r + 7, 90)
    row = "D4:1.5 A4:1 G4:.5 F4:1.5 E4:1 D4:.5 | D4:3 A3 | E4:1.5 G4:1 E4:.5 C4:3 | D4:1.5 F4:1 D4:.5 Bb3:3 | G4:1.5 Bb4:1 A4:.5 G4:1.5 D4 | F4:3 D4 | Eb4:1.5 G4:1 F4:.5 Eb4:1.5 Bb3 | A3:3 C#4"
    p.mark(1, 'Both oars')
    horn.line(1, row, 102, tie=.94)
    p.mark(9, 'Out on the lake')
    strings.line(9, "C5:1.5 F5:1 E5:.5 C5:3 | G5:1.5 E5:1 D5:.5 C5:3 | D5:1.5 F5:1 A5:.5 F5:3 | D5:1.5 Bb4:1 D5:.5 F5:3 | G5:1.5 Bb5:1 A5:.5 G5:3 | A5:1.5 F5:1 E5:.5 C5:3 | Bb4:1.5 Eb5:1 G5:.5 Eb5:3 | E5:3 C#5", 96)
    horn.line(9, "F3:3 A3 | G3:3 C4 | A3:3 D4 | Bb3:3 F3 | Bb3:3 D4 | A3:3 C4 | G3:3 Bb3 | A3:3 E4", 86, tie=.95)
    p.mark(17, 'Against the stream')
    horn.line(17, row, 106, tie=.94)
    strings.line(17, row, 92, shift=12)
    p.mark(25, 'The water gathers')
    strings.line(25, "Bb4:6 | A4 | Bb4 | A4 | D5 | F5 | E5 | C#5:3 E5", 96)
    horn.line(25, "D4:1.5 r:1.5 D4 r | F4:1.5 r D4 r | Eb4:1.5 r G4 r | F4:1.5 r D4 r | G4:3 Bb4 | F4:3 D4 | E4:6 | C#4", 96, tie=.94)
    p.mark(33, 'And runs')
    horn.line(33, row, 108, tie=.94)
    strings.line(33, "A5:3 F5 | D5:6 | G5:3 E5 | F5:6 | Bb5:3 G5 | A5:6 | G5:3 Bb5 | A5:6", 98)
    taiko.hits(range(1, 41), 'X..x..X..x.x', .5, 96)
    taiko.hits((8, 16, 24, 32, 40), 'X.xX.xX.xXxx', .5, 100)
    for bar in (1, 9, 17, 33): crash.note((bar - 1) * 6, 4, 60, 98), bell.note((bar - 1) * 6, 8, 'D3', 92)
    for bar in (5, 13, 21, 29, 37): bell.note((bar - 1) * 6, 6, 'A3', 76)
    for bar in (9, 33): swell.note((bar - 1) * 6 - 6, 6, 60, 92)

    # The first clasp: foam. Voices, and quick water between the strokes.
    choir = p.part('Choir', 'choir', -26, hall=-8, stem='foam', loose=.5)
    dulcimer = p.part('Dulcimer', 'dulcimer', -27, pan=-.32, hall=-13, stem='foam', loose=.4)
    toms = p.part('Low toms', 'tomlow', -25, pan=.28, hall=-14, stem='foam', loose=.3)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for at in (1.5, 4.5):
            for n in (a, c): choir.note(bar * 6 + at, 1.3, n, 98)
        for k, n in enumerate((a, b, c, a + 12, c, b, a, b, c, a + 12, b + 12, a + 12)): dulcimer.note(bar * 6 + k * .5, .4, n + 12 if n < 70 else n, 80 + (14 if k in (0, 6) else 0))
    toms.hits(range(1, 41), 'x.xx..x.xx.x', .5, 88)

    # The second: the flood. Everything runs in the same direction.
    high = p.part('High spiccato', 'spiccato', -25.5, pan=-.26, hall=-13, stem='flood', loose=.3)
    trumpet = p.part('High brass', 'brass', -24.5, pan=.2, hall=-12, stem='flood')
    bells = p.part('Bells', 'churchbell', -27, pan=-.05, hall=-6, stem='flood', loose=.5)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        run = (a, b, c, a + 12, b + 12, c + 12, b + 12, a + 12, c, a + 12, b + 12, c + 12)
        for k, n in enumerate(run): high.note(bar * 6 + k * .5, .24, n + (12 if n < 72 else 0), 90 + (16 if k in (0, 6) else 0))
        if bar % 2 == 0: bells.note(bar * 6, 5, a, 90)
        else: bells.note(bar * 6 + 3, 4, c - 12, 78)
    call = "D4:1.5 D4 F4:3 | D4:6 | C4:1.5 C4 E4:3 | D4:6 | D4:1.5 D4 G4:3 | F4:6 | Eb4:1.5 Eb4 G4:3 | E4:6"
    for bar in (1, 17, 33): trumpet.line(bar, call, 96 if bar < 33 else 104, tie=.9)
    trumpet.line(9, "r:6 | r | F4:3 A4 | F4:6 | r | r | G4:3 Eb4 | E4:6", 92, tie=.9)
    trumpet.line(25, "G4:6 | F4 | G4 | F4 | Bb4:3 G4 | F4:6 | E4 | A4", 96, tie=.95)
    return p


# ================================================================================================
# The Overgrown Crypt: five leaves, five beats. The tune is there twice: once as it is, and once upside down, where it is silent.
# ================================================================================================
def crypt():
    p = Piece('crypt', 84, 32, (5, 4), tail=8, loud=-22)
    drone = p.part('Drone', 'drone', -36, hall=-14, stem='stone')
    viol = p.part('Low strings', 'strings', -29, pan=-.12, hall=-8, stem='stone')
    lead = p.part('Harp', 'harp', -26, pan=.16, hall=-6, stem='stone', loose=.7)
    low = p.part('Horn', 'horn', -33, pan=.22, hall=-4, stem='stone')
    drip = p.part('Glass', 'crystal', -37, pan=-.42, hall=-4, stem='stone', loose=.8)

    chords = {'Dm': 'D3 A3 D4 F4', 'Eb': 'Eb3 Bb3 Eb4 G4', 'Gm': 'G2 D3 Bb3 D4', 'Am': 'A2 E3 A3 C4', 'Bb': 'Bb2 F3 Bb3 D4', 'F': 'F2 C3 A3 C4', 'C': 'C3 G3 C4 E4', 'A': 'A2 E3 A3 C#4'}
    A = ['Dm', 'Dm', 'Gm', 'Dm', 'Bb', 'C', 'Eb', 'Dm']
    B = ['F', 'C', 'Gm', 'Bb', 'F', 'C', 'Eb', 'A']
    plan = A + B + A + ['Gm', 'Dm', 'Eb', 'Bb', 'Gm', 'Am', 'Eb', 'A']
    # Three and two. Up like something that grows, and then it waits.
    tune = "D4:1 A4 G4 F4:2 | E4:1 F4 D4 A3:2 | Bb3:1 D4 G4 F4:2 | E4:3 r:2 | D4:1 F4 Bb4 A4:2 | G4:1 E4 G4 C5:2 | Bb4:1 G4 F4 Eb4:2 | D4:3 r:2"
    shade = "D4:1 G3 A3 Bb3:2 | C4:1 Bb3 D4 F4:2 | G4:1 D4 Bb3 C4:2 | D4:3 r:2 | D5:1 Bb4 F4 G4:2 | E4:1 G4 E4 C4:2 | Eb4:1 G4 Ab4 Bb4:2 | A4:3 r:2".replace('Ab4', 'G#4')
    drone.note(0, 162, 'D2', 78)
    p.mark(1, 'Below the tree')
    lead.line(1, tune, 74, tie=1.5)
    p.mark(9, 'White ceilings')
    lead.line(9, "A4:1 C5 F5 E5:2 | G4:1 C5 E5 D5:2 | D5:1 Bb4 G4 A4:2 | Bb4:3 r:2 | C5:1 A4 F4 G4:2 | E4:1 G4 C5 Bb4:2 | G4:1 Bb4 Eb5 D5:2 | C#5:3 r:2", 76, tie=1.5)
    low.line(9, "F3:5 | E3 | D3 | F3 | A3 | G3 | Bb3 | A3", 68, tie=.98)
    p.mark(17, 'Upside down')
    lead.line(17, shade, 70, tie=1.6)
    p.mark(25, 'Something knocks')
    lead.line(25, "r:3 D4:1 Bb3 | A3:5 | r:3 Eb4:1 Bb3 | D4:5 | r:3 G4:1 D4 | C4:5 | r:3 Bb4:1 G4 | E4:5", 64, tie=1.7)
    low.line(25, "D3:3 r:2 | r:5 | Eb3:3 r:2 | r:5 | D3:3 r:2 | r:5 | Eb3:3 r:2 | r:5", 72)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        viol.note(bar * 5, 3.1, v[0], 70), viol.note(bar * 5 + 3, 2.1, v[1], 58)
        viol.note(bar * 5, 5.1, v[2], 48)
        if bar % 4 == 3: drip.note(bar * 5 + 3, 2, 'A5', 64), drip.note(bar * 5 + 4, 2, 'D6', 56)

    # Second layer: what grows. It comes with the greatsword and gets denser below.
    pluck = p.part('Low spiccato', 'spiccato', -28.5, pan=.2, hall=-13, stem='root', loose=.5)
    dulcimer = p.part('Dulcimer', 'dulcimer', -30, pan=-.26, hall=-9, stem='root', loose=.5)
    frame = p.part('Frame drum', 'frame', -30, pan=.08, hall=-12, stem='root', loose=.6)
    shaker = p.part('Shaker', 'shaker', -39, pan=-.36, hall=-13, stem='root', loose=.6)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        top = v[1][:-1] + str(int(v[1][-1]) + 1)
        for k, n in enumerate((v[0], None, v[1], v[2], None, v[1], v[0], None, v[2], v[1])):
            if n: pluck.note(bar * 5 + k * .5, .42, n, 84 + (14 if k in (0, 6) else -6))
        # Every note is held a little longer than the one before.
        for at, n in ((0, v[1]), (.5, v[2]), (1.25, v[3]), (2.25, top), (3.5, v[3])): dulcimer.note(bar * 5 + at, 2, n, 68)
    frame.hits(range(1, 33), 'x..-x.x.-.', .5, 80)
    shaker.hits(range(1, 33), '-.--.--.-.', .5, 74)

    # Third layer: the leaves. The tune and its shadow at the same time.
    flute = p.part('Flute', 'whistle', -26.5, pan=.26, hall=-6, stem='leaf')
    strings = p.part('Strings', 'strings', -27, pan=-.08, hall=-8, stem='leaf')
    choir = p.part('Choir', 'choir', -33, hall=-5, stem='leaf')
    flute.line(1, tune, 78, shift=12, tie=.96)
    strings.line(1, shade, 78, tie=.98)
    flute.line(9, "C5:3 F5:2 | E5:3 G5:2 | D5:3 G5:2 | F5:5 | A5:3 F5:2 | G5:3 E5:2 | Eb5:3 G5:2 | E5:5", 76, tie=.97)
    strings.line(9, "A4:5 | G4 | Bb4 | D5 | C5 | E5 | G4 | A4", 82, tie=1.0)
    flute.line(17, shade, 76, shift=12, tie=.96)
    strings.line(17, tune, 82, shift=12, tie=.98)
    flute.line(25, "Bb5:5 | A5 | G5 | F5 | D5:3 G5:2 | E5:5 | Eb5:3 Bb5:2 | A5:5", 68, tie=.97)
    for bar, chord in enumerate(plan):
        for n in chords[chord].split()[-2:]: choir.note(bar * 5, 5.1, n, 56)
    return p


# ================================================================================================
# The Gardener: he does not let go. Seven quavers, so that the root always comes up a beat before one expects it.
# ================================================================================================
def gardener():
    p = Piece('gardener', 132, 40, (7, 8), tail=6, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-16, stem='earth', loose=.4)
    brass = p.part('Low brass', 'brass', -23.5, pan=.1, hall=-13, stem='earth')
    horn = p.part('Horns', 'horn', -22.5, pan=-.14, hall=-11, stem='earth')
    strings = p.part('Strings', 'strings', -25, pan=.05, hall=-11, stem='earth')
    taiko = p.part('Taiko', 'taiko', -22.5, hall=-14, stem='earth', loose=.3)
    crash = p.part('Crash', 'crash', -31, hall=-14, stem='earth')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-14, stem='earth')

    roots = {'Dm': 38, 'Eb': 39, 'C': 48, 'Bb': 46, 'A': 45, 'Gm': 43, 'F': 41}
    thirds = {'Dm': (62, 65, 69), 'Eb': (63, 67, 70), 'C': (60, 64, 67), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'Gm': (62, 67, 70), 'F': (60, 65, 69)}
    A = ['Dm', 'Dm', 'Eb', 'Dm', 'Gm', 'Bb', 'Eb', 'A']
    B = ['F', 'C', 'Gm', 'Dm', 'Bb', 'F', 'Eb', 'A']
    plan = A + B + A + ['Gm', 'Gm', 'Dm', 'Dm', 'Eb', 'Eb', 'A', 'A'] + A
    for bar, chord in enumerate(plan):
        beat, r = bar * 3.5, roots[chord]
        # Two, two and three.
        for k, n in enumerate((r, r + 12, r, r + 7, r, r + 12, r + 7)): low.note(beat + k * .5, .4, n, 88 + (18 if k in (0, 2, 4) else -8))
        brass.note(beat, 1.9, r, 100), brass.note(beat + 2, 1.4, r + 7, 88)
    grip = "D4:1 A4 G4:1.5 | F4:1 E4 D4:1.5 | Eb4:1 G4 Bb4:1.5 | A4:3.5 | G4:1 Bb4 D5:1.5 | C5:1 Bb4 F4:1.5 | G4:1 F4 Eb4:1.5 | E4:2 C#4:1.5"
    p.mark(1, 'Both arms in the earth')
    horn.line(1, grip, 102, tie=.94)
    p.mark(9, 'Thorns')
    strings.line(9, "C5:.5 F5 A5 F5 C5:1.5 | G5:.5 E5 C5 E5 G5:1.5 | D5:.5 G5 Bb5 G5 D5:1.5 | F5:3.5 | D5:.5 F5 Bb5 F5 D5:1.5 | C5:.5 F5 A5 F5 C5:1.5 | Bb4:.5 Eb5 G5 Eb5 Bb4:1.5 | A4:2 C#5:1.5", 96)
    horn.line(9, "F3:3.5 | G3 | Bb3 | A3 | D4 | C4 | Bb3 | A3", 88, tie=.95)
    p.mark(17, 'The seam')
    horn.line(17, grip, 106, tie=.94)
    strings.line(17, grip, 92, shift=12)
    p.mark(25, 'A hand gets tired')
    strings.line(25, "Bb4:3.5 | D5 | F5 | A4 | G5 | Eb5 | E5 | C#5", 94)
    horn.line(25, "D4:1 r:2.5 | G4:1 r:2.5 | F4:1 r:2.5 | D4:1 r:2.5 | Eb4:1 G4 Bb4:1.5 | Bb4:3.5 | A4:1 G4 E4:1.5 | C#4:3.5", 96, tie=.94)
    p.mark(33, 'The next one')
    horn.line(33, grip, 108, tie=.94)
    strings.line(33, "A5:3.5 | F5 | G5 | A5 | Bb5 | D5 | Eb5 | E5", 98)
    taiko.hits(range(1, 41), 'X.x.X.x', .5, 96)
    taiko.hits((8, 16, 24, 32, 40), 'X.xxXxx', .5, 100)
    for bar in (1, 9, 17, 33): crash.note((bar - 1) * 3.5, 4, 60, 98)
    for bar in (9, 33): swell.note((bar - 1) * 3.5 - 5, 5, 60, 92)

    # One hand has let go: the thorns fly closer.
    choir = p.part('Choir', 'choir', -26, hall=-8, stem='thorn', loose=.5)
    dulcimer = p.part('Dulcimer', 'dulcimer', -27, pan=-.32, hall=-13, stem='thorn', loose=.4)
    toms = p.part('Low toms', 'tomlow', -25, pan=.28, hall=-14, stem='thorn', loose=.3)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for n in (a, c): choir.note(bar * 3.5 + .5, 1.2, n, 98), choir.note(bar * 3.5 + 2.5, .9, n, 92)
        for k, n in enumerate((a, c, b, a + 12, c, b + 12, a + 12)): dulcimer.note(bar * 3.5 + k * .5, .4, n + 12 if n < 70 else n, 80 + (14 if k in (0, 2, 4) else 0))
    toms.hits(range(1, 41), 'x.xxx.x', .5, 88)

    # The last hand: iron. Whoever holds this chain has held it for a very long time.
    high = p.part('High spiccato', 'spiccato', -25.5, pan=-.26, hall=-13, stem='chain', loose=.3)
    trumpet = p.part('High brass', 'brass', -24.5, pan=.2, hall=-12, stem='chain')
    links = p.part('Anvil', 'anvil', -29, pan=-.05, hall=-9, stem='chain', loose=.4)
    bells = p.part('Bells', 'churchbell', -28, pan=.1, hall=-6, stem='chain', loose=.5)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for k, n in enumerate((a, b, c, a + 12, c, b, c)): high.note(bar * 3.5 + k * .5, .24, n + 12, 90 + (16 if k in (0, 2, 4) else 0))
        if bar % 4 == 0: bells.note(bar * 3.5, 7, a, 88)
    links.hits(range(1, 41), 'x...-.x', .5, 84)
    call = "D4:1 D4 A4:1.5 | A4:3.5 | Bb4:1 G4 Eb4:1.5 | D4:3.5 | D4:1 G4 Bb4:1.5 | D5:3.5 | Bb4:1 G4 Eb4:1.5 | E4:3.5"
    for bar in (1, 17, 33): trumpet.line(bar, call, 96 if bar < 33 else 104, tie=.9)
    trumpet.line(9, "r:3.5 | r | G4:2 Bb4:1.5 | A4:3.5 | r | r | G4:2 Eb4:1.5 | E4:3.5", 92, tie=.9)
    trumpet.line(25, "G4:3.5 | Bb4 | A4 | F4 | G4 | Bb4 | A4 | C#5", 96, tie=.95)
    return p


# ================================================================================================
# The Forge in the Snow: a tune that is hammered. Three notes and a rest, and in the rest somebody else strikes.
# ================================================================================================
def forge():
    p = Piece('forge', 88, 32, (4, 4), tail=8, loud=-22)
    drone = p.part('Drone', 'drone', -37, hall=-14, stem='frost')
    pad = p.part('Low strings', 'strings', -30, pan=-.1, hall=-7, stem='frost')
    lead = p.part('Harp', 'harp', -26.5, pan=.18, hall=-6, stem='frost', loose=.6)
    ice = p.part('Glass', 'crystal', -34, pan=-.4, hall=-4, stem='frost', loose=.8)
    horn = p.part('Horn', 'horn', -32, pan=.2, hall=-4, stem='frost')

    chords = {'Dm': 'D3 A3 D4 F4', 'Bb': 'Bb2 F3 Bb3 D4', 'F': 'F2 C3 A3 C4', 'C': 'C3 G3 C4 E4', 'Gm': 'G2 D3 Bb3 D4', 'Am': 'A2 E3 A3 C4', 'G': 'G2 D3 B3 D4', 'A': 'A2 E3 A3 C#4'}
    A = ['Dm', 'Dm', 'G', 'Dm', 'F', 'C', 'G', 'Dm']
    B = ['Bb', 'F', 'C', 'Dm', 'Bb', 'F', 'G', 'A']
    plan = A + B + A + ['Gm', 'Dm', 'Bb', 'F', 'Gm', 'Bb', 'G', 'A']
    # Three strokes, and a rest for the other hammer.
    tune = "D4:1 F4 A4 r | G4:1 F4 D4 r | B4:1 A4 G4 D4 | F4:3 r:1 | A4:1 C5 F5 r | E5:1 C5 G4 r | B4:1 D5 G5 F5 | D5:3 r:1"
    reply = "D5:1 F5 Bb4 r | C5:1 A4 F4 r | G4:1 C5 E5 r | F5:3 D5:1 | D5:1 Bb4 F4 r | A4:1 C5 A4 r | B4:1 G4 D5 B4 | C#5:3 r:1"
    drone.note(0, 130, 'D2', 76)
    p.mark(1, 'Cold side')
    lead.line(1, tune, 74, tie=1.5)
    p.mark(9, 'The hot side')
    lead.line(9, reply, 78, tie=1.4)
    p.mark(17, 'Somebody is at work')
    lead.line(17, tune, 70, tie=1.5)
    p.mark(25, 'What is left open')
    lead.line(25, "r:1 Bb4 D5 r | r:1 A4 D5 r | r:1 F5 D5 r | r:1 C5 A4 r | r:1 D5 G5 r | r:1 F5 D5 r | r:1 B4 D5 r | r:1 E5 C#5 r", 72, tie=1.6)
    for bar in (1, 5, 17, 21): ice.line(bar, "r:3 A5:1 | r:3 D6:1 | r:3 G5:1 | r:2 F5:1 D6", 62, tie=2.4)
    ice.line(25, "Bb5:1 r:3 | A5:1 r:3 | F5:1 r:3 | C6:1 r:3 | D6:1 r:3 | Bb5:1 r:3 | G5:1 r:3 | A5:1 r:3", 58, tie=3)
    horn.line(9, "F3:4 | A3 | G3 | F3 | D3 | C3 | B2 | C#3", 66, tie=.98)
    horn.line(25, "D3:4 | F3 | D3 | A3 | G3 | F3 | D3 | E3", 68, tie=.98)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        pad.note(bar * 4, 4.1, v[0], 68), pad.note(bar * 4, 4.1, v[1], 54), pad.note(bar * 4 + 2, 2.1, v[2], 50)

    # Second layer: the fires are lit.
    low = p.part('Low spiccato', 'spiccato', -28, pan=.22, hall=-13, stem='ember', loose=.5)
    dulcimer = p.part('Dulcimer', 'dulcimer', -30.5, pan=-.28, hall=-9, stem='ember', loose=.5)
    frame = p.part('Frame drum', 'frame', -29, pan=.06, hall=-12, stem='ember', loose=.6)
    shaker = p.part('Shaker', 'shaker', -39, pan=-.36, hall=-13, stem='ember', loose=.6)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        for k, n in enumerate((v[0], v[0], v[1], None, v[0], None, v[1], v[2])):
            if n: low.note(bar * 4 + k * .5, .42, n, 86 + (14 if k in (0, 4) else -6))
        for at, n in ((.5, v[2]), (1., v[3]), (1.5, v[2]), (2.5, v[3]), (3.5, v[2])): dulcimer.note(bar * 4 + at, .9, n, 70)
    frame.hits(range(1, 33), 'X..x..x.', .5, 80)
    shaker.hits(range(1, 33), 'x-x-x-xx', .5, 72)

    # Third layer: iron. It comes with the spear: the anvil falls into the rest that has been there from the beginning.
    anvil = p.part('Anvil', 'anvil', -33, pan=-.08, hall=-8, stem='iron', loose=.4)
    strings = p.part('Strings', 'strings', -26.5, pan=-.06, hall=-8, stem='iron')
    choir = p.part('Choir', 'choir', -32, hall=-5, stem='iron')
    brass = p.part('Low brass', 'brass', -31, pan=.12, hall=-10, stem='iron')
    anvil.hits(range(1, 25), '......X-', .5, 84)
    anvil.hits(range(25, 33), 'X.....x-', .5, 80)
    strings.line(1, tune, 84, tie=.98)
    strings.line(9, reply, 86, tie=.98)
    strings.line(17, tune, 88, shift=12, tie=.98)
    strings.line(25, "Bb4:3 D5:1 | A4:4 | F4:3 Bb4:1 | C5:4 | D5:3 G5:1 | F5:4 | D5:3 B4:1 | E5:2 C#5", 82, tie=1.)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        for n in v[-2:]: choir.note(bar * 4, 4.1, n, 58)
        brass.note(bar * 4, 1.4, v[0], 74)
    return p


# ================================================================================================
# The Smith: call and answer. He plays two bars, and leaves two for whoever stands across from him.
# ================================================================================================
def smith():
    p = Piece('smith', 126, 40, (4, 4), tail=6, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-16, stem='call', loose=.4)
    brass = p.part('Low brass', 'brass', -23.5, pan=.1, hall=-13, stem='call')
    horn = p.part('Horns', 'horn', -22.5, pan=-.14, hall=-11, stem='call')
    taiko = p.part('Taiko', 'taiko', -22.5, hall=-14, stem='call', loose=.3)
    anvil = p.part('Anvil', 'anvil', -29, pan=-.05, hall=-9, stem='call', loose=.3)
    crash = p.part('Crash', 'crash', -31, hall=-14, stem='call')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-14, stem='call')

    roots = {'Dm': 38, 'G': 43, 'C': 48, 'Bb': 46, 'A': 45, 'F': 41, 'Gm': 43}
    thirds = {'Dm': (62, 65, 69), 'G': (62, 67, 71), 'C': (60, 64, 67), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'F': (60, 65, 69), 'Gm': (62, 67, 70)}
    A = ['Dm', 'Dm', 'G', 'Dm', 'F', 'C', 'G', 'A']
    B = ['Bb', 'F', 'C', 'Dm', 'Bb', 'F', 'G', 'A']
    plan = A + B + A + ['Gm', 'Gm', 'Dm', 'Dm', 'Bb', 'C', 'A', 'A'] + A
    for bar, chord in enumerate(plan):
        beat, r = bar * 4, roots[chord]
        for k, n in enumerate((r, r, r + 12, r, r + 7, r, r + 12, r + 7)): low.note(beat + k * .5, .4, n, 88 + (18 if k in (0, 3, 6) else -8))
        brass.note(beat, 1.4, r, 100), brass.note(beat + 1.5, 1.4, r, 88), brass.note(beat + 3, .9, r + 7, 92)
    call = "D4:1 F4 A4 r | r:4 | B4:1 A4 G4 r | r:4 | A4:1 C5 F5 r | r:4 | G4:1 B4 D5 r | r:2 E4:1 C#4"
    p.mark(1, 'Watch')
    horn.line(1, call, 104, tie=.94)
    p.mark(9, 'And now you')
    horn.line(9, "D5:1 F5 Bb4 r | C5:1 A4 F4 r | G4:1 C5 E5 r | F5:3 D5:1 | D5:1 Bb4 F4 r | A4:1 C5 A4 r | B4:1 G4 D5 B4 | C#5:4", 100, tie=.94)
    p.mark(17, 'Once more')
    horn.line(17, call, 106, tie=.94)
    p.mark(25, 'He leans on his hammer')
    horn.line(25, "Bb3:3 D4:1 | G4:4 | F4:3 E4:1 | D4:4 | D4:3 F4:1 | G4:3 E4:1 | A4:4 | C#4:4", 94, tie=.96)
    p.mark(33, 'The white line')
    horn.line(33, call, 108, tie=.94)
    taiko.hits(range(1, 41), 'X..x..x.', .5, 98)
    taiko.hits((8, 16, 24, 32, 40), 'X.xxXxXx', .5, 100)
    anvil.hits(range(1, 41), '......X.', .5, 84)
    for bar in (1, 9, 17, 33): crash.note((bar - 1) * 4, 4, 60, 98)
    for bar in (9, 33): swell.note((bar - 1) * 4 - 5, 5, 60, 92)

    # One collar has dropped: now there is an answer.
    strings = p.part('Strings', 'strings', -24.5, pan=.05, hall=-11, stem='answer')
    dulcimer = p.part('Dulcimer', 'dulcimer', -27, pan=-.32, hall=-13, stem='answer', loose=.4)
    toms = p.part('Low toms', 'tomlow', -25, pan=.28, hall=-14, stem='answer', loose=.3)
    answer = "r:4 | F5:1 D5 A4 r | r:4 | D5:1 B4 G4 r | r:4 | G5:1 E5 C5 r | r:4 | A4:1 C#5 E5 r"
    for bar in (1, 17, 33): strings.line(bar, answer, 98 if bar < 33 else 104, tie=.95)
    strings.line(9, "F5:4 | A5 | G5 | D5 | Bb4 | C5 | D5 | E5", 92, tie=.98)
    strings.line(25, "D5:4 | Bb4 | A4 | F4 | F5 | G5 | A5 | E5", 92, tie=.98)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for k, n in enumerate((a, c, b, a + 12, c, b + 12, c, a + 12)): dulcimer.note(bar * 4 + k * .5, .4, n + 12 if n < 70 else n, 80 + (14 if k in (0, 3, 6) else 0))
    toms.hits(range(1, 41), 'x.xx.xx.', .5, 88)

    # The last one: both at the same time.
    trumpet = p.part('High brass', 'brass', -24.5, pan=.2, hall=-12, stem='line')
    choir = p.part('Choir', 'choir', -26, hall=-8, stem='line', loose=.5)
    high = p.part('High spiccato', 'spiccato', -25.5, pan=-.26, hall=-13, stem='line', loose=.3)
    whole = "D5:1 F5 A5 r | F5:1 D5 A4 r | B4:1 A4 G4 r | D5:1 B4 G4 r | A4:1 C5 F5 r | G5:1 E5 C5 r | G4:1 B4 D5 r | A4:1 C#5 E5 r"
    for bar in (1, 17, 33): trumpet.line(bar, whole, 98 if bar < 33 else 106, tie=.9)
    trumpet.line(9, "r:4 | r | r | F4:3 A4:1 | Bb4:4 | A4 | B4 | C#5", 92, tie=.94)
    trumpet.line(25, "G4:4 | Bb4 | A4 | F4 | Bb4 | C5 | C#5 | E5", 98, tie=.96)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for n in (a, c): choir.note(bar * 4, 3.9, n, 92)
        for k in range(8): high.note(bar * 4 + k * .5, .24, (a, b, c, a + 12)[k % 4] + 12, 90 + (16 if k in (0, 3, 6) else 0))
    return p


# ================================================================================================
# Curfew: a last dance. A waltz whose first beat is always the bell. One layer for each act.
# ================================================================================================
def curfew():
    p = Piece('curfew', 184, 64, (3, 4), tail=6, loud=-16.5)
    bell = p.part('Great bell', 'churchbell', -22, hall=-9, stem='toll', loose=.3)
    low = p.part('Low spiccato', 'spiccato', -25, pan=.22, hall=-16, stem='toll', loose=.4)
    brass = p.part('Low brass', 'brass', -23, pan=-.08, hall=-13, stem='toll')
    strings = p.part('Strings', 'strings', -23, pan=.05, hall=-10, stem='toll')
    horn = p.part('Horns', 'horn', -23, pan=-.18, hall=-10, stem='toll')
    choir = p.part('Choir', 'choir', -25.5, hall=-7, stem='toll')
    taiko = p.part('Taiko', 'taiko', -22, hall=-14, stem='toll', loose=.3)
    boom = p.part('Boom', 'boom', -27, hall=-12, stem='toll')
    crash = p.part('Crash', 'crash', -30, hall=-14, stem='toll')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-14, stem='toll')

    roots = {'Dm': 38, 'Gm': 43, 'Bb': 46, 'A': 45, 'C': 48, 'F': 41, 'Eb': 39, 'E': 40, 'D': 38, 'Ab': 44}
    thirds = {'Dm': (62, 65, 69), 'Gm': (62, 67, 70), 'Bb': (62, 65, 70), 'A': (61, 64, 69), 'C': (60, 64, 67), 'F': (60, 65, 69), 'Eb': (63, 67, 70), 'E': (62, 64, 70), 'D': (62, 66, 69), 'Ab': (60, 63, 68)}
    intro = ['Dm', 'Dm', 'Eb', 'Eb', 'Dm', 'Dm', 'E', 'A']
    dance = ['Dm', 'Dm', 'Gm', 'Gm', 'E', 'A', 'Dm', 'A', 'Dm', 'F', 'Bb', 'Gm', 'E', 'A', 'Dm', 'Dm']
    whirl = ['Bb', 'F', 'C', 'Gm', 'Eb', 'Bb', 'A', 'A', 'Bb', 'F', 'Ab', 'Eb', 'Gm', 'Dm', 'E', 'A']
    hush = ['Dm', 'Dm', 'Eb', 'Eb', 'Dm', 'Dm', 'Ab', 'A']
    plan = intro + dance + whirl + hush + dance
    for bar, chord in enumerate(plan):
        beat, root = bar * 3, roots[chord]
        quiet = 40 <= bar < 48
        low.note(beat, .5, root, 100)
        for at, n in ((1, root + 12), (2, root + 7)):
            low.note(beat + at, .4, n, 78)
            if not quiet: low.note(beat + at + .5, .3, n, 62)
        if not quiet:
            brass.note(beat, 1.6, root, 98)
            for at in (1, 2):
                for n in thirds[chord]: horn.note(beat + at, .5, n - (12 if n > 66 else 0), 70)
        if bar % 2 == 0: bell.note(beat, 6, {'Dm': 'D3', 'Eb': 'Eb3', 'Bb': 'D3', 'Gm': 'D3', 'E': 'E3', 'A': 'A3', 'C': 'E3', 'F': 'A3', 'Ab': 'Eb3', 'D': 'D3'}[chord], 104 if bar % 4 == 0 else 88)
    # The call as a dance: up A D E, and the fall that never came to rest.
    waltz = ("A4:1 D5 E5 | F5:2 D5:1 | G5:2 F5:1 | D5:3 | E5:1 F5 E5 | C#5:2 A4:1 | D5:3 | E5:2 C#5:1 "
             "| A4:1 D5 E5 | F5:2 A5:1 | Bb5:2 A5:1 | G5:2 D5:1 | E5:1 F5 G5 | A5:1 G5 E5 | D5:3 | r:3")
    p.mark(1, 'It wakes')
    pads(choir, 1, ['D3 A3 D4', 'Eb3 Bb3 Eb4', 'D3 A3 F4', 'E3 A3 C#4'], 2, 92)
    strings.line(5, "D4:1 E4 F4 | A4:2 F4:1 | G4:1 E4 D4 | C#4:3", 88)
    p.mark(9, 'The last dance')
    strings.line(9, waltz, 100)
    p.mark(25, 'Faster')
    strings.line(25, "D5:1 F5 Bb5 | A5:2 F5:1 | G5:1 E5 C5 | D5:3 | Eb5:1 G5 Bb5 | Bb5:2 F5:1 | E5:1 A5 G5 | E5:3 | D5:1 F5 Bb5 | C6:2 A5:1 | C6:1 Ab5 Eb5 | Bb5:3 | Bb5:1 A5 G5 | F5:2 D5:1 | E5:1 G5 Bb5 | A5:3", 104)
    strings.line(25, "Bb4:3 | C5 | E4 | Bb4 | G4 | D5 | C#5 | C#5 | Bb4 | F5 | Eb5 | G5 | D5 | A4 | D5 | C#5", 84)
    pads(choir, 25, ['D4 F4', 'C4 F4', 'C4 E4', 'D4 G4', 'Eb4 G4', 'D4 F4', 'C#4 E4', 'C#4 A4', 'D4 Bb4', 'F4 A4', 'Eb4 Ab4', 'Eb4 G4', 'D4 G4', 'D4 F4', 'D4 E4', 'C#4 E4'], 1, 88)
    p.mark(41, 'It listens')
    pads(choir, 41, ['D3 A3 F4', 'Eb3 Bb3 G4', 'D3 A3 F4', 'Ab3 Eb4 C5'], 2, 96)
    p.mark(49, 'The last dance, again')
    strings.line(49, waltz, 108)
    pads(choir, 49, ['D4 A4', 'D4 F4', 'D4 Bb4', 'D4 G4', 'D4 E4', 'C#4 E4', 'D4 F4', 'C#4 A4', 'D4 A4', 'F4 A4', 'D4 Bb4', 'D4 G4', 'E4 Bb4', 'E4 A4', 'D4 F4', 'D4 A4'], 1, 98)
    taiko.hits(range(1, 9), 'X.....', .5, 92)
    taiko.hits(range(9, 41), 'X.x.x.', .5, 98)
    taiko.hits(range(41, 49), 'X...-.', .5, 78)
    taiko.hits(range(49, 65), 'X.x.xx', .5, 104)
    for bar in (1, 9, 25, 49): boom.note((bar - 1) * 3, 4, 60, 104); crash.note((bar - 1) * 3, 4, 60, 102)
    for bar in (9, 25, 49): swell.note((bar - 1) * 3 - 3 * 184 / 60, 6, 60, 92)

    # Second act: it listens. Glass, sails and a flute that will not be found.
    glass = p.part('Glockenspiel', 'crystal', -29, pan=.3, hall=-8, stem='deaf', loose=.5)
    harp = p.part('Harp', 'harp', -26, pan=-.3, hall=-11, stem='deaf', loose=.6)
    flute = p.part('Flute', 'whistle', -24.5, pan=.18, hall=-8, stem='deaf')
    tek = p.part('Tek', 'tek', -31, pan=.35, hall=-16, stem='deaf', loose=.3)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for k, n in enumerate((a, b, c, a + 12, c, b)): harp.note(bar * 3 + k * .5, 1.2, n, 84 + (12 if k == 0 else 0))
        if bar % 2: glass.note(bar * 3 + 1, 2, a + 24, 80); glass.note(bar * 3 + 2, 2, c + 12, 66)
    flute.line(9, "D6:3 | A5:2 F5:1 | G5:3 | Bb5:2 G5:1 | Bb5:3 | A5 | F5:1 E5 D5 | C#5:3 | D6:3 | C6:2 A5:1 | F5:3 | G5:2 Bb5:1 | D6:3 | C#6 | A5 | r:3", 88, tie=.95)
    flute.line(25, "F5:3 | C6:2 A5:1 | G5:3 | D6:2 Bb5:1 | G5:3 | F5 | A5 | C#6 | F5:3 | C6:2 F5:1 | Eb5:3 | G5 | D6:2 Bb5:1 | A5:3 | Bb5 | C#6", 90, tie=.95)
    flute.line(41, "A5:3 | D6 | Eb6 | Bb5 | A5 | F5:2 A5:1 | Ab5:3 | A5", 84, tie=.95)
    flute.line(49, "D6:3 | A5:2 F5:1 | G5:3 | Bb5:2 G5:1 | Bb5:3 | A5 | F5:1 E5 D5 | C#5:3 | D6:3 | C6:2 A5:1 | F6:3 | G5:2 Bb5:1 | D6:3 | C#6 | A5 | r:3", 94, tie=.95)
    tek.hits(range(1, 65), '..x-x-', .5, 84)

    # Third act: rage. Everything that can be struck.
    chant = p.part('Chant', 'choir', -25, hall=-9, stem='rage', loose=.4)
    saw = p.part('High spiccato', 'spiccato', -24.5, pan=-.28, hall=-13, stem='rage', loose=.3)
    toms = p.part('Low toms', 'tomlow', -23.5, pan=.28, hall=-15, stem='rage', loose=.3)
    anvil = p.part('Anvil', 'anvil', -31, pan=.4, hall=-11, stem='rage', loose=.2)
    peal = p.part('Peal', 'churchbell', -27, pan=-.1, hall=-10, stem='rage', loose=.3)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for at in (0, 1, 2): [chant.note(bar * 3 + at, .45, n, 104 if at == 0 else 90) for n in (a, c)]
        for k in range(12):
            if k % 6 != 5: saw.note(bar * 3 + k * .25, .2, (a + 12, c + 12, b + 12)[k % 3], 82 + (22 if k % 4 == 0 else 0))
        peal.note(bar * 3 + bar % 3, 2, ('A4', 'D4', 'E4', 'D5')[bar % 4], 92)
    toms.hits(range(1, 65), 'X.xxx-x-xxx-', .25, 88)
    anvil.hits(range(1, 65), '..x.x.' , .5, 86)
    return p


# ================================================================================================
# Short pieces for moments
# ================================================================================================
def ensemble(p, **loud):
    return {name: p.part(name.capitalize(), name, level, hall=hall, pan=pan) for name, (level, pan, hall) in loud.items()}


def fight_won():
    # Small, quick cadence. Reserve the long brass salute for Borrun.
    p = Piece('fight_won', 132, 2, loop=False, tail=3, loud=-19)
    e = ensemble(p, harp=(-24, -.24, -11), horn=(-26, .1, -10), strings=(-28, 0, -9), frame=(-27, 0, -12), piano=(-24, .15, -9))
    e['piano'].line(1, "A4:.5 D5 E5:1 F#5+A5:2 | r:4", 88, tie=1.45)
    e['harp'].line(1, "D3:.25 A3 D4 F#4 A4:.5 D5 F#5:2 | r:4", 85, tie=3)
    e['horn'].line(1, "r:1 A3:1 D4:2 | r:4", 84, tie=.92)
    e['strings'].line(1, "r:2 D4+F#4+A4:2 | r:4", 76)
    e['frame'].note(2, 1, 60, 94)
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
    e = ensemble(p, crystal=(-30, .2, -5), choir=(-25, 0, -5), harp=(-27, -.3, -8), whistle=(-25, .1, -6), gust=(-28, 0, -8), strings=(-28, 0, -8))
    e['gust'].note(0, 4, 60, 100)
    e['harp'].line(1, "D4:.25 E4 A4 D5 E5 A5 D6 E6 A6:2 | r:4 | r:4 | r:4 | r:4", 84, tie=6)
    e['choir'].line(1, "r:1 A3+D4+E4:3 | A3+D4+F4:4 | Bb3+D4+G4:4 | A3+D4+F#4:4 | A3+D4+F#4:4", 84)
    e['strings'].line(1, "r:4 | D3+A4:4 | G3+Bb4:4 | D3+A4:4 | D3+A4:4", 72)
    e['whistle'].line(2, "A4:1 D5 E5:2 | C5:1.5 Bb4:.5 A4:2 | D5:4 | r:4", 88)
    e['crystal'].line(1, "r:4 | A5:1 D6 E6:2 | C6:2 A5 | D6:1 A6 D7:2 | r:4", 76)
    return p


def solved():
    p = Piece('solved', 120, 2, loop=False, tail=3.5, loud=-20)
    e = ensemble(p, crystal=(-31, .2, -7), harp=(-24, -.2, -9), piano=(-25, .3, -9), strings=(-29, 0, -9))
    run = "G4:.25 A4 B4 D5 E5 G5 A5 B5 D6:2 | r:4"
    e['harp'].line(1, run, 90, tie=5)
    e['piano'].line(1, "G3+D4:1 A3+E4 D4+A4+D5:2 | r:4", 86, tie=1.35)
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
    e = ensemble(p, piano=(-24, .1, -6), strings=(-25, 0, -8), brass=(-28, -.1, -10), boom=(-26, 0, -10), harp=(-29, -.3, -8))
    e['boom'].note(0, 4, 60, 104)
    e['brass'].line(1, "D3+A3:3 r:1 | r:4 | r:4 | r:4", 84)
    e['strings'].line(1, "D3+A3+F4:4 | Bb2+F3+D4 | G2+D3+Bb3 | D3+A3:4", 84)
    # The call falls back.
    e['piano'].line(1, "E5:.5 D5 A4:1 r:2 | C5:1.5 Bb4:.5 F4:2 | G4:2 E4 | D4:4", 84, tie=1.6)
    e['harp'].line(4, "D3:.25 A3 D4 F4 A4:3", 66, tie=8)
    return p


def vault_entered():
    p = Piece('vault_entered', 66, 3, loop=False, tail=6, loud=-20)
    e = ensemble(p, boom=(-24, 0, -8), choir=(-26, 0, -5), piano=(-25, .2, -6), gust=(-28, 0, -8), strings=(-28, 0, -8))
    e['boom'].note(0, 4, 60, 108)
    e['gust'].note(.5, 4, 60, 96)
    e['choir'].line(1, "D3+A3+E4:4 | D3+Bb3+F4 | D3+A3+E4", 84)
    e['strings'].line(1, "D3+A3:4 | D3+Bb3 | D3+A3", 70)
    e['piano'].line(1, "r:1 A4:1 D5 E5 | r:1 C5 A4:2 | r:4", 84, tie=1.6)
    return p


def belfry_entered():
    # Three bells: the call, and then nothing.
    p = Piece('belfry_entered', 60, 3, loop=False, tail=7, loud=-20)
    e = ensemble(p, churchbell=(-22, 0, -5), choir=(-29, 0, -5), strings=(-30, 0, -8), boom=(-27, 0, -8), crystal=(-33, .3, -5))
    e['churchbell'].line(1, "A3:1 D4 E4:2 | r:4 | r:4", 92, tie=3)
    e['boom'].note(0, 4, 60, 96)
    e['choir'].line(1, "D3+A3:4 | D3+Bb3+F4 | D3+A3+E4", 74)
    e['strings'].line(1, "D3:4 | D3+Bb3 | A2+A3", 66)
    e['crystal'].line(2, "r:2 E6:1 D6 | A5:4", 62)
    return p


def monastery_entered():
    # The call goes up, and its shadow goes down.
    p = Piece('monastery_entered', 66, 3, loop=False, tail=7, loud=-20)
    e = ensemble(p, piano=(-24, .12, -6), churchbell=(-27, 0, -4), choir=(-29, 0, -5), strings=(-29, 0, -8), kalimba=(-32, -.35, -6), boom=(-27, 0, -8))
    e['boom'].note(0, 4, 60, 96)
    e['churchbell'].line(1, "D3:4 | r:4 | A3:4", 84, tie=1.6)
    e['piano'].line(1, "A4:1 D5 E5:2 | G5:2 E5 | D5:4", 86, tie=1.6)
    e['piano'].line(1, "A3:1 G3 E3:2 | C3:2 C3 | D3+A3:4", 74, tie=1.4)
    e['choir'].line(1, "D3+A3:4 | C3+G3+E4 | D3+A3", 70)
    e['strings'].line(1, "D3+A3:4 | C3+G3 | D3+A3", 66)
    e['kalimba'].line(2, "E5:1 C5 G4:2 | A4:1 D5 r:2", 70, tie=2)
    return p


def lighthouse_entered():
    # The call, and its reflection.
    p = Piece('lighthouse_entered', 63, 3, loop=False, tail=8, loud=-20)
    e = ensemble(p, piano=(-24, -.1, -6), crystal=(-31, .35, -4), choir=(-28, 0, -5), strings=(-29, 0, -8), churchbell=(-30, -.2, -3), boom=(-26, 0, -8))
    e['boom'].note(0, 4, 60, 100)
    e['churchbell'].line(1, "D3:4 | r | D3", 76, tie=1.6)
    e['piano'].line(1, "A4:1 D5 E5:2 | E5:2 D5:1 A4 | D4:4", 84, tie=1.7)
    e['crystal'].line(1, "r:4 | r:1 E6:1 D6 A5 | D6:4", 64, tie=2)
    e['choir'].line(1, "D3+A3:4 | Bb2+F3+D4 | D3+A3+E4", 72)
    e['strings'].line(1, "D3+A3:4 | Bb2+F3 | D3+A3", 66)
    return p


def mill_entered():
    # The call sinks, and drips.
    p = Piece('mill_entered', 66, 3, loop=False, tail=8, loud=-20)
    e = ensemble(p, dulcimer=(-24, .1, -6), kalimba=(-31, -.36, -5), choir=(-29, 0, -5), strings=(-28, 0, -8), horn=(-29, .2, -5), boom=(-26, 0, -8))
    e['boom'].note(0, 4, 60, 100)
    e['dulcimer'].line(1, "A4:1 D5 E5:2 | D5:1 A4 G4:2 | F4:1 E4 D4:2", 84, tie=1.8)
    e['strings'].line(1, "D3+A3:4 | Bb2+F3 | A2+E3:2 D3+A3", 70)
    e['choir'].line(1, "D3+A3:4 | Bb2+D4 | A3+E4:2 A3+D4", 70)
    e['horn'].line(2, "r:2 G3 | F3:2 D3", 74)
    e['kalimba'].line(2, "r:1 D5:.75 Bb4 G4 r | r:1 A4:.75 E4 D4 r", 66, tie=2)
    return p


def crypt_entered():
    # The call goes down instead of up, and its shadow answers from below.
    p = Piece('crypt_entered', 66, 3, loop=False, tail=8, loud=-20)
    e = ensemble(p, harp=(-24, .14, -5), crystal=(-33, -.38, -4), choir=(-29, 0, -5), strings=(-27, 0, -8), horn=(-29, .2, -5), boom=(-26, 0, -8))
    e['boom'].note(0, 4, 60, 100)
    e['harp'].line(1, "D5:1 A4 G4:2 | F4:1 G4 Bb4:2 | A4:1 F4 D4:2", 84, tie=1.8)
    e['strings'].line(1, "D3+A3:4 | Bb2+F3 | Eb3+Bb3:2 D3+A3", 72)
    e['choir'].line(1, "D3+A3:4 | Bb2+D4 | Bb3+Eb4:2 A3+D4", 70)
    e['horn'].line(2, "r:2 F3 | G3:2 D3", 74)
    e['crystal'].line(2, "r:3 D6:1 | r:2 A5:2", 62, tie=2)
    return p


def forge_entered():
    # Three strokes, and somebody answers behind the wall.
    p = Piece('forge_entered', 66, 3, loop=False, tail=8, loud=-20)
    e = ensemble(p, harp=(-24, .14, -5), crystal=(-33, -.38, -4), choir=(-29, 0, -5), strings=(-27, 0, -8), horn=(-28, .2, -5), boom=(-26, 0, -8))
    e['boom'].note(0, 4, 60, 100)
    e['harp'].line(1, "D4:1 F4 A4:2 | B4:1 A4 G4:2 | A4:1 D5 F5:2", 84, tie=1.8)
    e['strings'].line(1, "D3+A3:4 | G3+B3 | D3+A3", 72)
    e['choir'].line(1, "D3+A3:4 | B3+D4 | A3+D4", 70)
    e['horn'].line(1, "r:3 D3:1 | r:3 G3:1 | D3:4", 78)
    e['crystal'].line(2, "r:3 D6:1 | r:2 A5:2", 62, tie=2)
    return p


# ================================================================================================
# Beneath the Land: the call, A D E, and a beat later the same call, an octave down, from somebody who was not asked.
# ================================================================================================
def late(part, bar, text, behind, velocity=88, shift=0, tie=1.):
    """The same line once more, some beats behind."""
    first = len(part.notes)
    part.line(bar, text, velocity, shift, tie)
    part.notes[first:] = [(beat + behind, beats, pitch, vel) for beat, beats, pitch, vel in part.notes[first:]]


def beneath():
    p = Piece('beneath', 69, 32, (4, 4), tail=9, loud=-22)
    drone = p.part('Drone', 'drone', -37, hall=-12, stem='step')
    pad = p.part('Low strings', 'strings', -30.5, pan=-.1, hall=-6, stem='step')
    mine = p.part('Upright', 'piano', -26, pan=.2, hall=-6, stem='step', loose=.6)
    other = p.part('Somebody else', 'harp', -31, pan=-.42, hall=-2, stem='step', loose=.6)
    ice = p.part('Glass', 'crystal', -36, pan=.4, hall=-3, stem='step', loose=.8)

    chords = {'Dm': 'D3 A3 D4 F4', 'Bb': 'Bb2 F3 Bb3 D4', 'F': 'F2 C3 A3 C4', 'C': 'C3 G3 C4 E4', 'Gm': 'G2 D3 Bb3 D4', 'Am': 'A2 E3 A3 C4', 'Eb': 'Eb3 Bb3 Eb4 G4', 'A': 'A2 E3 A3 C#4'}
    A = ['Dm', 'Dm', 'Bb', 'Dm', 'Gm', 'Eb', 'Bb', 'A']
    B = ['F', 'C', 'Gm', 'Dm', 'Bb', 'F', 'Eb', 'A']
    plan = A + B + A + ['Gm', 'Dm', 'Eb', 'Bb', 'Gm', 'Eb', 'A', 'A']
    first = "A4:1 D5 E5:2 | F5:1 E5 D5:2 | D5:1 F5 Bb4:2 | A4:3 r:1 | Bb4:1 D5 G5:2 | G5:1 F5 Eb5:2 | D5:1 F5 D5:2 | E5:2 C#5"
    second = "C5:1 F5 A5:2 | G5:1 E5 C5:2 | Bb4:1 D5 G5:2 | F5:3 r:1 | D5:1 F5 Bb5:2 | A5:1 F5 C5:2 | Bb4:1 G5 Eb5:2 | E5:3 r:1"
    third = "D5:2 Bb4 | A4:3 r:1 | G5:2 Eb5 | D5:3 r:1 | G4:1 Bb4 D5:2 | Eb5:1 G5 Bb5:2 | A5:1 E5 C#5:2 | A4:3 r:1"
    p.mark(1, 'A step, and another one')
    for bar, text in ((1, first), (9, second), (17, first), (25, third)):
        mine.line(bar, text, 74, tie=1.4)
        late(other, bar, text, 1.5, 62, -12, 1.3)
    drone.note(0, 130, 'D2', 76)
    ice.line(4, "r:2 D6:1 A5 | r:4", 54, tie=2.6)
    ice.line(12, "r:2 F5:1 A5 | r:4", 54, tie=2.6)
    ice.line(20, "r:2 D6:1 A5 | r:4", 54, tie=2.6)
    ice.line(28, "r:2 D6:1 F5 | r:4", 54, tie=2.6)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        pad.note(bar * 4, 4.1, v[0], 66), pad.note(bar * 4, 4.1, v[1], 52), pad.note(bar * 4 + 1.5, 2.6, v[2], 48)

    # Second layer: what five houses have left behind. Five notes against four, one instrument from each of them.
    kal = p.part('Kalimba', 'kalimba', -32, pan=-.3, hall=-8, stem='fives', loose=.5)
    dul = p.part('Dulcimer', 'dulcimer', -33, pan=.3, hall=-9, stem='fives', loose=.5)
    low = p.part('Low spiccato', 'spiccato', -29.5, pan=.1, hall=-12, stem='fives', loose=.4)
    frame = p.part('Frame drum', 'frame', -31, pan=-.06, hall=-11, stem='fives', loose=.5)
    anvil = p.part('Anvil', 'anvil', -39, pan=.36, hall=-6, stem='fives', loose=.4)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        for k in range(8): low.note(bar * 4 + k * .5, .4, v[0] if k % 5 != 3 else v[1], 84 + (16 if (bar * 8 + k) % 5 == 0 else -8))
        for k in range(4): (kal if (bar + k) % 2 else dul).note(bar * 4 + k + .5, .9, v[2 + (bar + k) % 2], 68)
    frame.hits(range(1, 33), 'x..x.x..', .5, 78)
    anvil.hits(range(2, 33, 2), '......x.', .5, 70)

    # Third layer, below the cage: the voices of those who have held on.
    choir = p.part('Choir', 'choir', -28, hall=-3, stem='hand')
    horn = p.part('Horn', 'horn', -29, pan=.2, hall=-6, stem='hand')
    strings = p.part('Strings', 'strings', -27.5, pan=-.08, hall=-7, stem='hand')
    boom = p.part('Low drum', 'boom', -31, hall=-8, stem='hand', loose=.5)
    for bar, text in ((1, first), (9, second), (17, first), (25, third)):
        strings.line(bar, text, 78, tie=1.)
        late(horn, bar, text, 1.5, 70, -12, .95)
    for bar, chord in enumerate(plan):
        v = chords[chord].split()
        for n in v[-2:]: choir.note(bar * 4, 4.1, n, 62)
    boom.hits(range(1, 33, 2), 'X.....x.', .5, 84)
    return p


# ================================================================================================
# The Borrower: five beats, one for each of those who have held it down. It answers with what it has just heard.
# ================================================================================================
def borrower():
    p = Piece('borrower', 138, 40, (5, 4), tail=6, loud=-17.5)
    low = p.part('Low spiccato', 'spiccato', -23.5, pan=.2, hall=-15, stem='weight', loose=.4)
    brass = p.part('Low brass', 'brass', -23.5, pan=.1, hall=-12, stem='weight')
    horn = p.part('Horns', 'horn', -22.5, pan=-.16, hall=-10, stem='weight')
    copy = p.part('What comes after', 'horn', -26.5, pan=.44, hall=-3, stem='weight')
    taiko = p.part('Taiko', 'taiko', -22, hall=-13, stem='weight', loose=.3)
    crash = p.part('Crash', 'crash', -31, hall=-13, stem='weight')
    swell = p.part('Cymbal swell', 'swell', -31, hall=-13, stem='weight')

    roots = {'Dm': 38, 'Bb': 46, 'Gm': 43, 'Eb': 39, 'A': 45, 'F': 41, 'C': 48}
    thirds = {'Dm': (62, 65, 69), 'Bb': (62, 65, 70), 'Gm': (62, 67, 70), 'Eb': (63, 67, 70), 'A': (61, 64, 69), 'F': (60, 65, 69), 'C': (60, 64, 67)}
    A = ['Dm', 'Dm', 'Bb', 'Dm', 'Gm', 'Eb', 'Bb', 'A']
    B = ['F', 'C', 'Gm', 'Dm', 'Bb', 'F', 'Eb', 'A']
    plan = A + B + A + ['Gm', 'Gm', 'Eb', 'Eb', 'Bb', 'Gm', 'A', 'A'] + A
    for bar, chord in enumerate(plan):
        beat, r = bar * 5, roots[chord]
        for k in range(10): low.note(beat + k * .5, .4, r + (0, 0, 12, 0, 0, 7, 0, 12, 0, 7)[k], 88 + (18 if k in (0, 3, 6, 8) else -8))
        brass.note(beat, 1.4, r, 100), brass.note(beat + 1.5, 1.4, r, 90), brass.note(beat + 3, .9, r + 7, 94), brass.note(beat + 4, .9, r, 90)
    call = "A3:1 D4 E4 r:2 | F4:1 E4 D4 r:2 | D4:1 F4 Bb3 r:2 | A3:3 r:2 | Bb3:1 D4 G4 r:2 | G4:1 F4 Eb4 r:2 | D4:1 F4 D4 r:2 | E4:2 C#4 r:1"
    second = "C4:1 F4 A4 r:2 | G4:1 E4 C4 r:2 | Bb3:1 D4 G4 r:2 | F4:3 r:2 | D4:1 F4 Bb4 r:2 | A4:1 F4 C4 r:2 | Bb3:1 G4 Eb4 r:2 | E4:3 r:2"
    p.mark(1, 'It has heard you')
    for bar, text in ((1, call), (9, second), (17, call), (33, call)):
        horn.line(bar, text, 104, tie=.94)
        late(copy, bar, text, 2.5, 94, 0, .9)
    p.mark(25, 'It pulls')
    horn.line(25, "D4:5 | G4 | Eb4 | G4 | F4 | D4 | E4 | C#4", 96, tie=.97)
    taiko.hits(range(1, 41), 'X..x..x.x.', .5, 98)
    taiko.hits((8, 16, 24, 32, 40), 'X.xxX.xXxX', .5, 100)
    for bar in (1, 9, 17, 33): crash.note((bar - 1) * 5, 5, 60, 98)
    for bar in (9, 33): swell.note((bar - 1) * 5 - 5, 5, 60, 92)

    # It has a weight now, and wants a body.
    strings = p.part('Strings', 'strings', -24.5, pan=.05, hall=-10, stem='body')
    dul = p.part('Dulcimer', 'dulcimer', -27, pan=-.32, hall=-12, stem='body', loose=.4)
    toms = p.part('Low toms', 'tomlow', -25, pan=.28, hall=-13, stem='body', loose=.3)
    for bar, text in ((1, call), (9, second), (17, call), (33, call)): late(strings, bar, text, 1., 96, 12, .96)
    strings.line(25, "Bb4:3 D5:2 | G5:5 | G5:3 Bb5:2 | Eb5:5 | F5:3 D5:2 | G5:5 | A5:3 E5:2 | C#5:5", 92, tie=.98)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for k in range(10): dul.note(bar * 5 + k * .5, .4, (a, c, b, a + 12, c, b + 12, c, a + 12, b, c)[k] + (12 if (a, c, b, a + 12, c, b + 12, c, a + 12, b, c)[k] < 70 else 0), 80 + (14 if k in (0, 3, 6, 8) else 0))
    toms.hits(range(1, 41), 'x.xx.xx.x.', .5, 88)

    # And something to hold: the call, whole, against everything it has ever copied.
    trumpet = p.part('High brass', 'brass', -24.5, pan=.2, hall=-11, stem='hold')
    choir = p.part('Choir', 'choir', -25.5, hall=-6, stem='hold', loose=.5)
    high = p.part('High spiccato', 'spiccato', -25.5, pan=-.26, hall=-12, stem='hold', loose=.3)
    anvil = p.part('Anvil', 'anvil', -31, pan=-.05, hall=-8, stem='hold', loose=.3)
    whole = "A4:1 D5 E5:3 | F5:1 E5 D5:3 | D5:1 F5 Bb4:3 | A4:5 | Bb4:1 D5 G5:3 | G5:1 F5 Eb5:3 | D5:1 F5 D5:3 | E5:3 C#5:2"
    for bar in (1, 17, 33): trumpet.line(bar, whole, 98 if bar < 33 else 106, tie=.94)
    trumpet.line(9, "C5:3 F5:2 | E5:5 | D5:3 G4:2 | A4:5 | Bb4:3 D5:2 | C5:5 | Bb4:3 Eb5:2 | E5:5", 96, tie=.95)
    trumpet.line(25, "G4:5 | Bb4 | G4 | Bb4 | D5 | Bb4 | C#5 | E5", 98, tie=.96)
    for bar, chord in enumerate(plan):
        a, b, c = thirds[chord]
        for n in (a, c): choir.note(bar * 5, 4.9, n, 92)
        for k in range(10): high.note(bar * 5 + k * .5, .24, (a, b, c, a + 12, c)[k % 5] + 12, 90 + (16 if k in (0, 3, 6, 8) else 0))
    anvil.hits(range(1, 41), '........X.', .5, 84)
    return p


def beneath_entered():
    # The call, and from below the same call, before the first one is over.
    p = Piece('beneath_entered', 60, 3, loop=False, tail=9, loud=-20)
    e = ensemble(p, piano=(-24, .16, -5), harp=(-29, -.42, -1), choir=(-29, 0, -4), strings=(-28, 0, -7), boom=(-26, 0, -7), crystal=(-35, .4, -3))
    e['boom'].note(0, 4, 60, 100)
    text = "A4:1 D5 E5:2 | F5:1 D5 Bb4:2 | A4:1 E4 D4:2"
    e['piano'].line(1, text, 84, tie=1.8)
    late(e['harp'], 1, text, 1.5, 70, -12, 1.6)
    e['strings'].line(1, "D3+A3:4 | Bb2+F3 | D3+A3", 72)
    e['choir'].line(1, "D3+A3:4 | Bb3+D4 | A3+D4", 70)
    e['crystal'].line(3, "r:2 A5:1 D6", 56, tie=2.6)
    return p


# ================================================================================================
# The end of the story: the tune of the island, once around it, with one instrument from every house. Nobody comes after.
# ================================================================================================
def homeward():
    p = Piece('homeward', 80, 34, (6, 8), loop=False, tail=9, loud=-18)
    e = ensemble(p, piano=(-24, .12, -7), harp=(-28, -.3, -8), whistle=(-25, -.1, -7), crystal=(-33, .36, -5), dulcimer=(-28, .3, -8), kalimba=(-28, -.34, -7), anvil=(-37, .3, -6), horn=(-26, .16, -7), strings=(-26, -.04, -8), choir=(-29, 0, -4), frame=(-31, -.1, -10))
    bass = p.part('Cellos', 'strings', -28, pan=.22, hall=-10)
    d, g, b, a, c, f, em, sus = 'D3 A3 E4 F#4 A4 D5', 'G2 D3 B3 D4 A4 B4', 'B2 F#3 A3 D4 F#4 A4', 'A2 E3 B3 C#4 E4 A4', 'C3 G3 B3 D4 E4 G4', 'F#2 A3 D4 F#4 A4 D5', 'E3 B3 D4 G4 B4 E5', 'A2 E3 A3 D4 E4 A4'
    skip, fall, run = [0, 1, None, 3, 4, None], [0, None, 4, 3, None, 2], [0, 1, 2, 3, 4, 5]
    p.mark(1, 'The first quiet breath')
    e['piano'].line(1, "r:.5 A4:1 D5:1.5 | E5:3 | r:.5 A4:1 D5:1.5 | F#5:2 E5:1", 78, tie=1.5)
    plan = [d, f, g, sus, d, c, g, d, b, em, g, a, g, a, b, f, c, g, em, a, b, g, d, a, d, f, g, a, b, g]
    arpeggio(e['harp'], 3, plan[2:], [skip, fall], .5, 66, 1.9)
    pads(bass, 3, [chord.split()[0] for chord in plan[2:]], velocity=68)
    p.mark(5, 'Wind on the cliffs')
    e['whistle'].line(5, "A4:.5 D5:1 E5:1.5 | r:.5 G5:.5 E5 D5:1 E5:.5 | D5:1 B4:.5 G4:1.5 | A4:3", 86, tie=.95)
    p.mark(9, 'A beam over the sea')
    e['crystal'].line(9, "F#5:1.5 D6 | B5:3 | G5:1.5 D6 | C#6:3", 66, tie=1.8)
    e['horn'].line(9, "F#4:1.5 D4 | E4:3 | D4:1.5 B3 | C#4:3", 74, tie=.96)
    p.mark(13, 'A millstone')
    e['dulcimer'].line(13, "B4:.5 D5 G5 D5 B4 D5 | C#5:.5 E5 A5 E5 C#5 E5 | D5:.5 F#5 B5 F#5 D5 F#5 | A4:.5 D5 F#5 D5 A4 D5", 78, tie=1.4)
    e['frame'].hits(range(13, 29), 'X..x.-', .5, 76)
    p.mark(17, 'It snows seeds')
    e['kalimba'].line(17, "G5:.5 E5 D5 B4 D5 E5 | D5:.5 B4 A4 G4 A4 B4 | B4:.5 E5 G5 B5 G5 E5 | C#5:.5 E5 A5 E5 C#5:1", 80, tie=1.6)
    p.mark(21, 'The second cup')
    e['anvil'].line(21, "r:2 C4:1 | r:3 | r:2 C4:1 | r:3", 64)
    e['horn'].line(21, "F#3:1.5 A3 | D4:3 | F#4:1.5 D4 | E4:3", 86, tie=.96)
    p.mark(25, 'All of them')
    e['strings'].line(21, "D4+F#4:3 | D4+B4 | F#4+A4 | E4+C#5", 78)
    e['strings'].line(25, "A4:.5 D5:1 E5:1.5 | F#5:1.5 E5:.5 D5 A4 | B4:.5 D5:1 G5:1.5 | E5:1.5 C#5 | D5:1.5 F#5 | G5:1.5 B4", 94, tie=1.02)
    e['whistle'].line(25, "A4:.5 D5:1 E5:1.5 | F#5:1.5 E5:.5 D5 A4 | B4:.5 D5:1 G5:1.5 | E5:1.5 A5 | F#5:3 | D5", 84, tie=.96)
    e['choir'].line(25, "D4+A4:3 | D4+F#4 | B3+D4 | C#4+E4 | D4+F#4 | B3+D4", 82)
    e['horn'].line(25, "D4:3 | A3 | G3 | A3 | B3 | G3", 88, tie=.97)
    p.mark(31, 'And one alone')
    e['piano'].line(31, "r:.5 A4:1 D5:1.5 | E5:3 | r:3 | D4+A4+D5:3", 70, tie=2.2)
    e['crystal'].line(33, "r:3 | r:1.5 A5", 44, tie=3)
    return p


PIECES = {build.__name__: build for build in (highland, night, battle, vault, borrun, belfry, keeper, curfew, fight_won, boss_won, breath_taken, solved, treasure, defeat, vault_entered, belfry_entered, monastery, bearer, monastery_entered, lighthouse, lamplighter, lighthouse_entered, mill, ferryman, mill_entered, crypt, gardener, crypt_entered, forge, smith, forge_entered, beneath, borrower, beneath_entered, homeward)}
