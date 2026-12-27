#!/usr/bin/env python3
"""Writes the music of Avaris: one seamless loop per level, from nothing but sine waves and noise.

    python3 Tools/generate_music.py            needs numpy, and ffmpeg with libvorbis

Everything is added into a circular buffer, so a note that rings past the end continues at the beginning and the
loop has no seam. The random numbers are seeded: the same script always writes the same music.
"""
import subprocess
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "Assets/Avaris/Art/Music"


class Piece:
    def __init__(self, name, tempo, beats, seed):
        self.name, self.beat = name, 60 / tempo
        self.size = round(beats * self.beat * RATE)
        self.beats = beats
        self.dry, self.wet = np.zeros((2, self.size)), np.zeros((2, self.size))
        self.random = np.random.default_rng(seed)

    def add(self, sound, beat, volume, pan=0.0, room=0.5):
        """Pan runs from -1 to 1. Room is the share that is heard only as echo."""
        at = (round(beat * self.beat * RATE) + np.arange(len(sound))) % self.size
        for side, share in enumerate((np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4))):
            np.add.at(self.dry[side], at, sound * volume * share * (1 - room))
            np.add.at(self.wet[side], at, sound * volume * share * room)

    # --- Instruments. Pitches are MIDI note numbers.

    def pluck(self, note, beat, volume, pan=0.0, ring=2.6, bright=1.0):
        """A string: every overtone fades faster than the one below it."""
        f, t = pitch(note), np.arange(int(ring * 1.6 * RATE)) / RATE
        sound = sum(np.sin(2 * np.pi * f * k * np.sqrt(1 + 0.0002 * k * k) * t) * bright ** k / k ** 1.25 * np.exp(-t * (1.3 + 0.55 * k) * 2.2 / ring)
                    for k in range(1, 11) if f * k < 9000)
        self.add(sound * edges(t, 0.004, 0.2), beat, volume, pan, 0.45)

    def bar(self, note, beat, volume, pan=0.0, ring=2.2):
        """A struck wooden or metal bar."""
        f, t = pitch(note), np.arange(int(ring * 1.7 * RATE)) / RATE
        sound = sum(np.sin(2 * np.pi * f * ratio * t) * level * np.exp(-t * fade / ring)
                    for ratio, level, fade in ((1, 1, 2.6), (2.76, 0.32, 8), (5.4, 0.12, 18)))
        self.add(sound * edges(t, 0.003, 0.2), beat, volume, pan, 0.5)

    def breath(self, note, beat, length, volume, pan=0.0):
        """A flute: a slow start, a little air, and vibrato that arrives late."""
        f, seconds = pitch(note), length * self.beat + 0.5
        t = np.arange(int(seconds * RATE)) / RATE
        wobble = 0.0035 * np.clip((t - 0.5) / 0.8, 0, 1) * np.sin(2 * np.pi * 4.7 * t)
        phase = 2 * np.pi * f * np.cumsum(1 + wobble - 0.012 * np.exp(-t * 16)) / RATE
        air = band(self.random.standard_normal(len(t)), f * 0.9, f * 3.2) * 0.10
        sound = np.sin(phase) + 0.22 * np.sin(2 * phase) + 0.07 * np.sin(3 * phase) + air
        self.add(sound * edges(t, 0.16, 0.5), beat, volume, pan, 0.6)

    def pad(self, notes, beat, length, volume, soft=2.4):
        """Held voices, each doubled slightly out of tune and spread across the room."""
        t = np.arange(int((length * self.beat + soft) * RATE)) / RATE
        for i, note in enumerate(notes):
            for side in (-1, 1):
                f = pitch(note + side * 0.05)
                start = self.random.uniform(0, 2 * np.pi, 5)
                sound = sum(np.sin(2 * np.pi * f * k * t + start[k - 1]) / k ** 2 * (1 + 0.25 * np.sin(2 * np.pi * (0.07 + 0.03 * k) * t + start[k - 1])) for k in range(1, 6))
                self.add(sound * edges(t, soft, soft), beat, volume, side * (0.35 + 0.15 * i % 0.6), 0.55)

    def drum(self, beat, volume, low=62.0, pan=0.0):
        t = np.arange(int(0.9 * RATE)) / RATE
        tone = np.sin(2 * np.pi * (low * t + 9 * (1 - np.exp(-t * 26)) / 26 * low / 10)) * np.exp(-t * 6.5)
        skin = band(self.random.standard_normal(len(t)), 180, 900) * np.exp(-t * 45) * 0.35
        self.add((tone + skin) * edges(t, 0.003, 0.2), beat, volume, pan, 0.35)

    def shaker(self, beat, volume, pan=0.0):
        t = np.arange(int(0.16 * RATE)) / RATE
        self.add(band(self.random.standard_normal(len(t)), 3200, 8000) * np.exp(-t * 30) * edges(t, 0.02, 0.03), beat, volume, pan, 0.4)

    # --- Finishing

    def write(self, room_seconds=3.4):
        """Adds the echo of a large stone room, sets the level and encodes."""
        t = np.arange(int(room_seconds * RATE)) / RATE
        mix = np.zeros_like(self.dry)
        for side in range(2):
            echo = band(self.random.standard_normal(len(t)), 160, 3800) * np.exp(-t * 6.9 / room_seconds) * edges(t, 0.02, 0.3)
            echo /= np.sqrt(np.sum(echo ** 2))
            padded = np.zeros(self.size)
            padded[:len(echo)] = echo
            mix[side] = self.dry[side] + np.fft.irfft(np.fft.rfft(self.wet[side]) * np.fft.rfft(padded), self.size) * 1.5
        mix -= mix.mean(axis=1, keepdims=True)
        mix *= 0.085 / np.sqrt(np.mean(mix ** 2))
        mix = np.tanh(mix * 1.1) / 1.1  # Rounds off rare peaks; quiet sound passes unchanged.
        OUT.mkdir(parents=True, exist_ok=True)
        samples = (np.clip(mix, -0.98, 0.98).T * 32767).astype("<i2").tobytes()
        # No metadata and fixed serial numbers, so that running this again does not change the files.
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(RATE), "-ac", "2", "-i", "-", "-c:a", "libvorbis", "-q:a", "4",
                        "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", str(OUT / f"{self.name}.ogg")], input=samples, check=True)
        print(f"{self.name}: {self.size / RATE:.1f} s, peak {np.abs(mix).max():.2f}, step over the seam {np.abs(mix[:, 0] - mix[:, -1]).max():.4f}")


def pitch(note):
    return 440 * 2 ** ((note - 69) / 12)


def edges(t, rise, fall):
    end = t[-1] if len(t) else 0
    return np.sin(np.clip(t / rise, 0, 1) * np.pi / 2) ** 2 * np.sin(np.clip((end - t) / fall, 0, 1) * np.pi / 2) ** 2


def band(noise, low, high):
    spectrum = np.fft.rfft(noise)
    f = np.fft.rfftfreq(len(noise), 1 / RATE)
    return np.fft.irfft(spectrum / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4), len(noise)) * 2


def gate():
    """Wide and still. A lute asks, a flute answers once, over two roots a tone apart."""
    p = Piece("gate", 60, 80, 11)
    for start, root, chord in ((0, 38, (50, 57, 62)), (16, 38, (50, 58, 62)), (32, 36, (48, 55, 64)), (48, 43, (50, 55, 62)), (64, 38, (50, 57, 65))):
        p.pad((root, *chord), start, 16, 0.10)
    phrase = ((0, 62), (1.5, 63), (2, 66), (3.5, 67), (5, 66), (6.5, 63), (7, 62))
    for start, shift, last in ((2, 0, 7), (18, 0, 5), (34, -2, 7), (50, 5, 5), (66, 0, 7)):
        for at, note in phrase[:last]:
            p.pluck(note + shift if shift != -2 else {62: 60, 63: 62, 66: 64, 67: 67}[note], start + at, 0.30, -0.25)
        p.pluck(50 + max(shift, 0), start + 8, 0.26, 0.2, 3.4)
    for at, note, length in ((27, 69, 2), (29, 70, 1), (30, 67, 3), (59, 74, 2), (61, 72, 1), (62, 70, 1), (63, 69, 4)):
        p.breath(note, at, length, 0.11, 0.35)
    for at in range(0, 80, 8):
        p.drum(at, 0.22, 55)
    p.write()


def hall():
    """Things being weighed: two bars always answer each other, one low and one high, and slowly fall into step."""
    p = Piece("hall", 72, 96, 12)
    for start, notes in ((0, (40, 52, 59)), (24, (45, 52, 60)), (48, (41, 53, 60)), (72, (40, 52, 56))):
        p.pad(notes, start, 24, 0.10)
    west = (52, 59, 57, 53, 52, 57, 59, 60)
    east = (64, 71, 69, 65, 68, 72, 71, 69)
    for step in range(48):
        at = step * 2
        lag = 0.75 if at < 48 else 0.5 if at < 72 else 0
        lift = 5 if 24 <= at < 48 and step % 8 in (0, 5) else 0
        p.bar(west[step % 8] + lift, at, 0.30, -0.45, 2.4)
        if step % 4 != 3:
            p.bar(east[(step * 3) % 8], at + 1 + lag, 0.15, 0.45, 1.6)
    for at in range(0, 96, 6):
        p.drum(at, 0.26, 49, -0.1)
        if at % 12 == 6:
            p.drum(at + 1.5, 0.12, 74, 0.2)
    for at, note, length in ((36, 76, 3), (39, 74, 1), (40, 72, 4), (84, 77, 2), (86, 76, 4)):
        p.breath(note, at, length, 0.08, 0.1)
    p.write()


def street():
    """An evening walk in seven, for one flute, with a lute keeping step. It leaves and does not come back."""
    p = Piece("street", 84, 112, 13)
    roots = (45, 45, 43, 41, 45, 48, 43, 45)
    colours = ((57, 60, 64), (57, 60, 65), (55, 59, 62), (53, 57, 60), (57, 60, 64), (55, 60, 64), (55, 58, 62), (57, 59, 64))
    for bar in range(16):
        root, colour = roots[bar // 2], colours[bar // 2]
        start = bar * 7
        if bar % 2 == 0:
            p.pad((root, *colour), start, 14, 0.075)
        for at, note in ((0, root), (2, colour[0]), (3, colour[1]), (4, root + 7), (5.5, colour[2]), (6, colour[1])):
            p.pluck(note, start + at, 0.20 if at else 0.28, 0.3, 1.7, 0.9)
        p.drum(start, 0.17, 58)
        p.drum(start + 4, 0.09, 80, 0.2)
        for at in (2, 3, 6):
            p.shaker(start + at, 0.05, -0.4)
    melody = ((0, 69, 2), (2, 71, 1), (3, 72, 3), (7, 76, 3), (10, 74, 1), (11, 72, 2.5), (14, 71, 2), (16, 69, 1), (17, 67, 4),
              (28, 69, 2), (30, 72, 1), (31, 76, 3), (35, 77, 2), (37, 76, 1), (38, 74, 1), (39, 72, 1), (40, 71, 1), (41, 69, 5),
              (56, 76, 3), (59, 79, 3), (63, 77, 2), (65, 76, 1), (66, 74, 3), (70, 72, 2), (72, 74, 1), (73, 76, 1), (74, 74, 5),
              (84, 70, 2), (86, 69, 1), (87, 67, 3), (91, 69, 6))
    for at, note, length in melody:
        p.breath(note, at, length, 0.13, -0.2)
    p.write()


def granary():
    """Sand running: small bars in fives over a slow bass, thinning out until only the bass is left."""
    p = Piece("granary", 96, 120, 14)
    chords = ((43, (62, 65, 67, 70, 74)), (39, (63, 67, 70, 74, 75)), (46, (62, 65, 70, 72, 77)), (41, (60, 65, 69, 72, 75)),
              (43, (62, 67, 70, 74, 79)), (39, (63, 67, 70, 72, 79)))
    for part, (root, notes) in enumerate(chords):
        start = part * 20
        p.pad((root, root + 12, notes[0] - 12, notes[1] - 12), start, 20, 0.085)
        for step in range(40):
            order = (0, 2, 4, 1, 3) if part % 2 == 0 else (4, 1, 3, 0, 2)
            # Fewer grains fall as the piece goes on; the pattern stays the same.
            if p.random.random() < 0.10 + part * 0.09 and step % 5:
                continue
            p.bar(notes[order[step % 5]] + (12 if step % 15 == 7 else 0), start + step / 2, 0.17 if step % 5 == 0 else 0.10, np.sin(step * 0.7) * 0.6, 1.3)
        for at in range(0, 20, 5):
            p.pluck(root, start + at, 0.34, -0.1, 3.2, 0.8)
            p.pluck(root + 7, start + at + 3, 0.16, 0.15, 2.2, 0.8)
            p.drum(start + at, 0.15, 52)
        for step in range(20):
            p.shaker(start + step + 0.5, 0.028, 0.5)
    for at, note, length in ((45, 74, 4), (50, 72, 4), (55, 69, 5), (85, 79, 3), (88, 77, 2), (90, 74, 4), (95, 75, 5)):
        p.breath(note, at, length, 0.085, 0.25)
    p.write()


def colossus():
    """Someone very large, breathing. Five notes close like fingers and open again in another order."""
    p = Piece("colossus", 54, 80, 15)
    for start, notes in ((0, (33, 45, 52)), (10, (33, 45, 53)), (20, (31, 43, 50)), (30, (33, 45, 52)), (40, (29, 41, 48)), (50, (31, 43, 55)), (60, (33, 45, 53)), (70, (33, 45, 52))):
        p.pad(notes, start, 7, 0.14, 3.2)  # The gap before the next chord is the breath.
        p.drum(start, 0.30, 44)
        p.drum(start + 0.8, 0.16, 41)
    fingers = (57, 60, 62, 64, 69)
    for part, order in enumerate(((0, 1, 2, 3, 4), (4, 2, 3, 1, 0), (0, 2, 1, 4, 3), (3, 4, 1, 2, 0))):
        for step, finger in enumerate(order):
            p.bar(fingers[finger] - (2 if part == 2 and finger in (0, 3) else 0), part * 20 + 3 + step * 1.5, 0.20, -0.5 + step * 0.25, 3.0)
            if part % 2:
                p.pluck(fingers[finger] - 12, part * 20 + 12 + step, 0.18, 0.5 - step * 0.25, 2.8, 0.8)
    for at, note, length in ((13, 69, 3), (16, 67, 1), (17, 64, 3), (33, 72, 2), (35, 71, 2), (37, 69, 4), (53, 74, 3), (56, 72, 1), (57, 67, 4), (72, 64, 6)):
        p.breath(note, at, length, 0.10, 0.2)
    p.write(4.4)


def meridian():
    """A clock: wheels of three, four and eight run over one another, and the song of the gate comes back, whole."""
    p = Piece("meridian", 88, 128, 16)
    chords = ((38, (50, 57, 62)), (36, (48, 55, 64)), (43, (50, 55, 62)), (38, (50, 57, 66)), (34, (50, 58, 65)), (36, (52, 55, 60)), (43, (50, 58, 62)), (38, (50, 57, 66)))
    for part, (root, notes) in enumerate(chords):
        start = part * 16
        p.pad((root, *notes), start, 16, 0.085)
        for step in range(32):
            if step % 8 == 0:
                p.bar(notes[2] + 12, start + step / 2, 0.15, 0.5, 1.8)
            elif part > 0:
                p.bar(notes[step % 3] + 12, start + step / 2, 0.055 + 0.03 * (step % 4 == 0), -0.5 + (step % 4) * 0.3, 0.9)
        for at in range(0, 16, 4):
            p.pluck(root + (7 if at % 8 else 0), start + at, 0.30, -0.15, 2.8, 0.8)
            p.drum(start + at, 0.20 if at % 8 == 0 else 0.11, 56)
        for step in range(16):
            p.shaker(start + step, 0.035 if step % 2 else 0.05, 0.45 if step % 2 else -0.45)
    phrase = ((0, 62, 1.5), (1.5, 63, 0.5), (2, 66, 1.5), (3.5, 67, 1.5), (5, 66, 1.5), (6.5, 63, 0.5), (7, 62, 4))
    for start in (48, 112):
        for at, note, length in phrase:
            p.breath(note + 12, start + at, length, 0.12, 0.15)
            p.pluck(note, start + at, 0.24, -0.35)
    for at, note, length in ((66, 74, 3), (69, 77, 3), (72, 74, 4), (81, 72, 3), (84, 76, 2), (86, 79, 5), (97, 78, 1), (98, 79, 3), (101, 77, 3), (104, 74, 5)):
        p.breath(note, at, length, 0.09, -0.2)
    p.write()


def root():
    """Shade after the sand: wood answering wood, one voice at a time, and drops that fall in their own time."""
    p = Piece("root", 72, 96, 21)
    chords = ((41, (53, 57, 60, 67)), (43, (55, 59, 62, 69)), (38, (53, 57, 62, 64)), (36, (52, 55, 60, 67)), (41, (53, 57, 64, 69)), (43, (55, 59, 62, 67)))
    for part, (low, notes) in enumerate(chords):
        start = part * 16
        p.pad((low, *notes[:3]), start, 16, 0.085, 3.0)
        for bar in range(4):
            at = start + bar * 4
            p.pluck(low if bar % 2 == 0 else low + 7, at, 0.28, -0.15, 3.0, 0.8)
            # A short call on one side, its answer upside down on the other.
            for step, voice in enumerate((0, 2, 3) if bar % 2 == 0 else (3, 1, 0)):
                p.bar(notes[voice] + 12, at + 1 + step * 0.5, 0.13, -0.55 if bar % 2 == 0 else 0.55, 1.4)
            if bar == 3:
                p.pluck(notes[2] + 12, at + 3, 0.14, 0.3, 2.2, 0.9)
        p.drum(start, 0.14, 50)
        p.drum(start + 8, 0.09, 57, 0.2)
        for _ in range(5):
            p.bar(notes[p.random.integers(4)] + 24, start + p.random.random() * 15, 0.035, p.random.uniform(-0.8, 0.8), 1.0)
    for at, note, length in ((18, 69, 3), (21, 71, 1), (22, 74, 4), (28, 72, 3), (34, 69, 2), (36, 67, 1), (37, 65, 4), (66, 76, 3), (69, 74, 1), (70, 72, 3), (74, 69, 4), (82, 71, 2), (84, 67, 5)):
        p.breath(note, at, length, 0.095, 0.15)
    p.write()


def bridge():
    """Rowing time. Two strings go round in opposite directions and meet on the same note once in every turn."""
    p = Piece("bridge", 92, 144, 22)
    chords = ((40, (52, 59, 64, 67)), (36, (55, 60, 64, 71)), (43, (55, 59, 62, 69)), (38, (54, 57, 62, 66)), (40, (55, 59, 64, 71)), (45, (52, 57, 60, 67)), (36, (52, 55, 60, 67)), (47, (54, 59, 62, 66)))
    for part, (low, notes) in enumerate(chords):
        start = part * 18
        p.pad((low, *notes[:3]), start, 18, 0.08)
        for bar in range(6):
            at = start + bar * 3
            p.pluck(low + (7 if bar % 2 else 0), at, 0.26, 0.0, 2.6, 0.8)
            if bar % 2 == 0:
                p.drum(at, 0.12, 54)
            p.shaker(at + 1, 0.028, 0.5)
            p.shaker(at + 2, 0.022, -0.5)
            for step in range(6):
                turn = (bar * 6 + step) % 4
                if step % 2 == 0 or part % 4 > 1:
                    p.pluck(notes[turn] + 12, at + step / 2, 0.085, -0.5, 1.5, 0.95)
                if step % 2 == 0:
                    p.bar(notes[-turn % 4] + 12, at + step / 2, 0.075, 0.5, 1.3)
    for at, note, length in ((36, 74, 3), (39, 71, 2), (41, 69, 1), (42, 67, 5), (54, 66, 2), (56, 69, 1), (57, 74, 6), (90, 76, 3), (93, 72, 2), (95, 71, 1), (96, 69, 5), (108, 67, 2), (110, 71, 1), (111, 76, 4), (126, 78, 2), (128, 74, 1), (129, 71, 7)):
        p.breath(note, at, length, 0.10, -0.1)
    p.write()


def water():
    """A melody and its reflection: what goes up on one side goes down on the other, and the second half is the first
    one played backwards. Only the note in the middle is the same in both."""
    p = Piece("water", 60, 96, 23)
    chords = ((38, (50, 57, 62)), (43, (50, 55, 62)), (41, (53, 57, 60)), (45, (52, 57, 64)))
    for part, (low, notes) in enumerate(chords + chords[::-1]):
        start = part * 12
        p.pad((low, *notes), start, 12, 0.10, 3.6)
        p.pluck(low, start, 0.24, 0.0, 3.6, 0.75)
        p.pluck(low + 7, start + 6, 0.13, 0.1, 3.2, 0.75)
    middle = 69
    phrase = ((2, 69, 3), (5, 72, 1), (6, 74, 4), (13, 72, 2), (15, 71, 1), (16, 67, 5), (26, 69, 2), (28, 76, 2), (30, 74, 5), (38, 72, 1), (39, 71, 1), (40, 69, 6))
    for at, note, length in phrase:
        for start in (at, 96 - at - length):
            p.breath(note, start, length, 0.10, -0.4)
            # The other side answers in steps of the same size, the other way, and a moment later.
            p.bar(2 * middle - note if (2 * middle - note) % 12 not in (1, 3, 6, 8) else 2 * middle - note - 1, start + 0.5, 0.15, 0.5, 3.4)
    for _ in range(18):
        p.bar((62, 69, 74, 81)[p.random.integers(4)] + 12, p.random.random() * 96, 0.03, p.random.uniform(-0.9, 0.9), 2.4)
    p.write()


def mill():
    """Work that goes by itself. Wheels of five, six and seven teeth turn on one crank and strike together once."""
    p = Piece("mill", 100, 105, 24)
    chords = ((43, (55, 59, 62, 67)), (40, (52, 59, 64, 67)), (36, (55, 60, 64, 67)), (38, (54, 57, 62, 69)), (43, (55, 59, 62, 71)), (36, (52, 60, 64, 67)), (38, (57, 62, 66, 69)))
    for part, (low, notes) in enumerate(chords):
        start = part * 15
        p.pad((low, *notes[:3]), start, 15, 0.075)
        for bar in range(5):
            at = start + bar * 3
            p.pluck(low + (0, 7, 12, 7, 0)[bar], at, 0.30, -0.1, 2.4, 0.85)
            p.drum(at, 0.17 if bar % 2 == 0 else 0.10, 54)
            for step in (1, 2):
                p.pluck(notes[(bar + step) % 4], at + step, 0.12, 0.25, 1.4, 0.9)
                p.shaker(at + step, 0.032, 0.4 if step == 1 else -0.4)
    # Half beats: 5, 6 and 7 meet after 210 of them, which is the whole piece.
    for step in range(210):
        notes = chords[step // 30][1]
        for teeth, voice, pan in ((5, 0, -0.6), (6, 1, 0.0), (7, 2, 0.6)):
            if step % teeth == 0:
                p.bar(notes[voice] + 12, step / 2, 0.10, pan, 1.2)
    for at, note, length in ((15, 71, 2), (17, 69, 1), (18, 67, 3), (21, 64, 3), (24, 67, 5), (45, 69, 2), (47, 66, 1), (48, 69, 3), (51, 74, 6), (60, 74, 2), (62, 71, 1), (63, 74, 3), (66, 79, 3), (69, 74, 5), (90, 74, 2), (92, 72, 1), (93, 69, 3), (96, 66, 3), (99, 69, 5)):
        p.breath(note, at, length, 0.095, 0.15)
    p.write()


def choir():
    """A round for five voices in sixteen beats. No two of them ever begin a note together, and no beat is empty."""
    p = Piece("choir", 92, 112, 25)
    songs = ((0, 3, 6, 9), (12, 15, 4), (8, 11, 14), (5, 13, 2), (10, 1, 7))
    chords = ((45, 52, 57, 64), (41, 48, 57, 64), (43, 50, 55, 62), (40, 52, 55, 62), (45, 52, 60, 64), (41, 53, 57, 64), (43, 50, 57, 62))
    scales = ((69, 72, 76, 74), (67, 72, 69), (64, 74, 67), (76, 79, 74), (81, 76, 84))
    for part, chord in enumerate(chords):
        start = part * 16
        p.pad(chord[:4], start, 16, 0.070)
        p.pluck(chord[0], start, 0.26, -0.1, 3.2, 0.85)
        p.pluck(chord[1], start + 8, 0.20, 0.1, 3.0, 0.85)
        # The voices come in one after another, sing together in the middle, and leave in the same order.
        for voice, (beats, notes) in enumerate(zip(songs, scales)):
            if not voice <= part + 1 or part >= 5 and voice < part - 4:
                continue
            for i, beat in enumerate(sorted(beats)):
                p.bar(notes[(i + part) % len(notes)], start + beat, 0.105 if voice else 0.12, (-0.7, 0.55, -0.3, 0.75, 0.1)[voice], 2.2)
    for at, note, length in ((36, 76, 4), (42, 74, 2), (44, 67, 4), (68, 76, 3), (71, 79, 5), (77, 76, 3), (84, 72, 6), (98, 74, 4), (103, 69, 7)):
        p.breath(note, at, length, 0.085, 0.1)
    p.write()


def sluice():
    """The end of the forest: slow steps downward, each voice leaving in the order that was written down."""
    p = Piece("sluice", 66, 80, 26)
    chords = ((38, 50, 57, 65), (36, 52, 55, 64), (34, 50, 53, 62), (33, 49, 57, 64), (38, 50, 57, 65), (31, 50, 58, 62), (33, 52, 55, 61), (38, 50, 57, 62))
    for part, chord in enumerate(chords):
        start = part * 10
        p.pad(chord, start, 10, 0.095)
        p.drum(start, 0.24, 46)
        p.drum(start + 5, 0.12, 46)
        p.pluck(chord[0] + 12, start, 0.26, -0.1, 4.0, 0.8)
        if part < 6:
            for step, voice in enumerate((1, 2, 3, 2)):
                p.pluck(chord[voice] + 12, start + 2 + step * 2, 0.12, 0.3 - 0.2 * step, 2.6, 0.9)
        if part < 4:
            for step in range(3):
                p.bar(chord[1 + step] + 24, start + 3 + step * 2.5, 0.055, 0.5 - 0.5 * step, 2.6)
        if part in (2, 3, 4):
            for beat in (1, 3, 6, 8):
                p.shaker(start + beat, 0.022, -0.3 if beat < 5 else 0.3)
    for at, note, length in ((12, 76, 3), (15, 74, 5), (22, 74, 2), (24, 77, 6), (32, 76, 3), (35, 73, 5), (42, 74, 3), (45, 81, 4), (49, 77, 5), (56, 74, 4), (62, 73, 3), (65, 69, 5), (72, 74, 7)):
        p.breath(note, at, length, 0.115, -0.1)
    p.write()


if __name__ == "__main__":
    for piece in (gate, hall, street, granary, colossus, meridian, root, bridge, water, mill, choir, sluice):
        piece()
