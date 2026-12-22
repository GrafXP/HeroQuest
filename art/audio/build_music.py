# /// script
# requires-python = ">=3.11"
# dependencies = ["numpy", "scipy", "soundfile>=0.13"]
# ///
"""Plays score.py through SoundCraft and writes assets/audio/music/*.ogg.

    uv run art/audio/build_music.py [pieces...]

Every piece also becomes a SoundCraft session in art/audio/sessions, to open, listen to and edit. There an
instrument is a fader ("Harp") that collects one Sampler track per zone ("Harp D4"). The sessions
use the files in art/audio/samples, including the acoustic recordings and generated textures.

The build balances the parts by ear-weighted loudness: it bounces each one alone, over its
busiest seconds, and sets its fader so that it meets the level in the score. A loop is played with the tail of its last notes, which is
folded onto its beginning. A piece with stems gives one file per stem, all of the same length.
"""
import json
import os
import sys
import tempfile
import time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
import soundfile
from scipy import signal

import instruments
import score
from dsp import SR, loudness
from soundcraft import Session

HERE = Path(__file__).parent
SESSIONS = HERE / 'sessions'
MUSIC = HERE.parent.parent / 'assets' / 'audio' / 'music'
RATE = instruments.RATE
TICKS = 960
NOTES = 'C C# D Eb E F F# G Ab A Bb B'.split()
COLORS = dict(churchbell=(214, 168, 90), piano=(181, 203, 210), harp=(222, 178, 92), dulcimer=(206, 150, 84), kalimba=(226, 200, 120), crystal=(150, 214, 226), whistle=(140, 200, 130), horn=(214, 120, 74), brass=(180, 90, 70),
              strings=(176, 104, 140), spiccato=(150, 90, 150), choir=(126, 130, 210), drone=(90, 100, 140))
CEILING = -1.
LISTEN = 24.


def note_name(n): return f'{NOTES[n % 12]}{n // 12 - 1}'


def write_notes(s, piece, part, rng, clip_end):
    """One Sampler track per zone that the part uses, all playing into the part's bus."""
    zones, sampler, _ = instruments.INSTRUMENTS[part.instrument]
    by_zone = {}
    for beat, beats, pitch, velocity in part.notes:
        zone = next((z for z in zones if z[1] <= pitch <= z[2]), None)
        if zone is None: raise ValueError(f'{piece.name}: {part.instrument} cannot play {note_name(pitch)}')
        # A few milliseconds and a little weight, so that nothing falls exactly on the grid.
        late = np.clip(rng.normal(0, .007), -.015, .015) * part.loose * piece.bpm / 60 if beat else 0
        start = max(0, round((beat + late) * TICKS))
        by_zone.setdefault(zone, []).append((start, max(30, round(beats * TICKS)), pitch, int(np.clip(velocity + rng.normal(0, 3), 1, 127))))
    for (root, low, high), notes in sorted(by_zone.items()):
        # A key has to come up before it is struck again.
        following, clear = {}, []
        for start, length, pitch, velocity in sorted(notes, reverse=True):
            if (gap := following.get(pitch, 1e9) - start) < 40: continue
            clear.append((start, int(min(length, gap - 10)), pitch, velocity))
            following[pitch] = start
        name = part.name if len(by_zone) == 1 else f'{part.name} {note_name(root)}'
        name += ' notes' if len(by_zone) == 1 else ''
        s.run('track.new', kind='instrument', format='stereo', name=name)
        s.run('mix.sampler_load', track=name, path=str(instruments.sample_path(part.instrument, root)), params=dict(sampler, root_note=root, key_low=low, key_high=high))
        s.run('track.output', tracks=[name], output=part.name)
        s.run('track.color', tracks=[name], color=COLORS.get(part.instrument, (130, 130, 130)))
        clip = s.run('midi.new_clip', track=name, start=0, end=clip_end)['clip']
        s.batch([('midi.note_add', dict(clip=clip, pitch=p, start_ticks=a, length_ticks=n, velocity=v)) for a, n, p, v in clear])


def build(name, folder):
    started = time.time()
    folder = Path(folder)
    piece = score.PIECES[name]()
    rng = np.random.default_rng(sum(map(ord, name)))
    whole = round(piece.seconds * RATE)
    end = whole + round(piece.tail * RATE)
    report = []

    def bounce(source='main', first=0, last=end):
        path = folder / f'{name}.wav'
        s.run('file.bounce_mix', path=str(path), bit_depth='32f', start=first, end=last, source=source)
        x, _ = soundfile.read(path, always_2d=True)
        path.unlink()
        return x

    def busiest(part):
        """The stretch of LISTEN seconds in which a part plays most."""
        beat = 60 / piece.bpm
        starts = np.arange(0, max(1e-9, piece.seconds - LISTEN / 2), piece.bar * beat)
        most = max(starts, key=lambda a: sum(max(0, min(a + LISTEN, (b + n) * beat) - max(a, b * beat)) for b, n, _, _ in part.notes))
        return round(most * RATE), min(end, round((most + LISTEN) * RATE))

    with Session() as s:
        s.run('session.new', name=name, sample_rate=RATE)
        s.run('event.tempo', bpm=piece.bpm)
        s.run('event.meter', numerator=piece.meter[0], denominator=piece.meter[1])
        s.run('mix.new_bus', name='Hall')
        for part in piece.parts:
            s.run('mix.new_bus', name=part.name)
            s.run('track.new', kind='aux', format='stereo', name=part.name)
            s.run('track.input', tracks=[part.name], input=part.name)
            s.run('track.color', tracks=[part.name], color=COLORS.get(part.instrument, (130, 130, 130)))
            write_notes(s, piece, part, rng, end)
        s.run('track.new', kind='aux', format='stereo', name='Hall')
        s.run('track.input', tracks=['Hall'], input='Hall')
        s.run('mix.insert', track='Hall', slot=0, plugin='room_reverb', params=dict(mix=100, pre_delay=24, decay=2.9, size=78, damping=5200, diffusion=88, width=100, low_cut=190))
        master = s.run('track.new', kind='master', format='stereo')['tracks'][0]
        s.run('mix.insert', track=master, slot=0, plugin='eq_7band', params=dict(hpf_on=1, hpf_freq=30, low_mid_freq=280, low_mid_gain=-1.5, low_mid_q=.8, high_shelf_freq=7000, high_shelf_gain=1.5))
        s.run('mix.insert', track=master, slot=1, plugin='maximizer', params=dict(threshold=CEILING, ceiling=CEILING, release=120))
        for bar, text in piece.marks: s.run('markers.add', name=text, at=round((bar - 1) * piece.bar * 60 / piece.bpm * RATE))

        # Balance: every part alone, then all of them together.
        faders = {}
        for part in piece.parts:
            faders[part.name] = part.loud - loudness(bounce(part.name, *busiest(part)), RATE)
            keep = 1 - abs(part.pan)
            for side in (0, 1): s.run('mix.pan', tracks=[part.name], pan=part.pan + (keep if side else -keep), index=side)
            s.run('mix.send', track=part.name, slot=0, bus='Hall', level_db=part.hall)

        def set_faders(shift):
            for part, level in faders.items(): s.run('mix.volume', tracks=[part], db=min(12., level + shift))

        def stem(only):
            for part in piece.parts: s.run('mix.mute', tracks=[part.name], value=part.stem != only)
            return bounce()

        shift, stems = 0., {}
        set_faders(shift)
        if len(piece.stems) > 1:
            mixes = {f'{name}_{only}': stem(only) for only in piece.stems}
            shift = piece.loud - loudness(sum(mixes.values()), RATE)
            stems = {file: finish(x * 10 ** (shift / 20), piece, whole) for file, x in mixes.items()}
            for part in piece.parts: s.run('mix.mute', tracks=[part.name], value=False)
            set_faders(shift)
        else:
            for _ in range(3):
                x = bounce()
                off = piece.loud - loudness(x, RATE)
                if abs(off) < .25: break
                shift += off
                set_faders(shift)
            stems[name] = finish(x, piece, whole)
        report.append('faders ' + ', '.join(f'{part} {level + shift:.0f}' for part, level in faders.items()))

        s.run('session.save', path=str(folder / name / f'{name}.scraft'), replace=True)

    session = json.loads((folder / name / f'{name}.scraft').read_text(encoding='utf-8'))
    for source in session['sources']: source.update(path=f'../samples/{source["name"]}.flac', format='Flac')
    SESSIONS.mkdir(exist_ok=True)
    (SESSIONS / f'{name}.scraft').write_text(json.dumps(session, separators=(',', ':')), encoding='utf-8')

    MUSIC.mkdir(parents=True, exist_ok=True)
    for file, x in stems.items():
        with soundfile.SoundFile(MUSIC / f'{file}.ogg', 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=.5) as ogg:
            for i in range(0, len(x), SR): ogg.write(x[i:i + SR])
        report.append(f'{file}.ogg: {len(x) / SR:.2f} s, {loudness(x):.1f} LUFS, peak {20 * np.log10(np.abs(x).max()):.1f} dB, {(MUSIC / f"{file}.ogg").stat().st_size / 1e6:.2f} MB')
    if len(stems) > 1:
        x = sum(stems.values())
        report.append(f'all stems: {loudness(x):.1f} LUFS, peak {20 * np.log10(np.abs(x).max()):.1f} dB')
    return f'{name} ({time.time() - started:.0f} s)\n   ' + '\n   '.join(report)


def finish(x, piece, whole):
    """Fold the tail of a loop onto its start, or let a piece end, and bring it to the game's rate."""
    if piece.loop:
        x[: len(x) - whole] += x[whole:]
        return signal.resample(x[:whole], round(piece.seconds * SR))
    level = np.abs(x).max(1)
    x = x[: np.nonzero(level > 10 ** (-66 / 20))[0][-1] + 1]
    n = min(len(x), RATE)
    x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None] ** 2
    return signal.resample_poly(x, SR, RATE)


def main():
    # Longest first, so that the short ones fill the gaps.
    names = sorted(sys.argv[1:] or score.PIECES, key=lambda name: -score.PIECES[name]().seconds)
    with ProcessPoolExecutor(max(2, os.cpu_count() * 2 // 3)) as pool, tempfile.TemporaryDirectory() as folder:
        source = max((HERE / f).stat().st_mtime for f in ('instruments.py', 'dsp.py'))
        def stale(instrument):
            files = [instruments.sample_path(instrument, zone[0]) for zone in instruments.INSTRUMENTS[instrument][0]]
            if instruments.INSTRUMENTS[instrument][2] is None:
                for f in files:
                    if not f.is_file(): raise FileNotFoundError(f'Missing acoustic sample: {f}')
                return False
            return any(not f.exists() or f.stat().st_mtime < source for f in files)
        old = [i for i in instruments.INSTRUMENTS if stale(i)]
        if old: print('samples:', ', '.join(old)); list(instruments.build_all(pool, old))
        for text in pool.map(build, names, [folder] * len(names)): print(text, flush=True)


if __name__ == '__main__': main()
