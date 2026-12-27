#!/usr/bin/env python3
"""Cuts the trailer from the filmed clips.

    python3 Tools/Film/cut.py FILMS OUT.mp4 [--music FILE] [--music-from SECONDS] [--no-sounds] [--edit trailer.txt]

FILMS is a folder with what the workflow "Film" leaves: NAME.mp4, NAME.sounds.txt and the sounds as SOUND.f32.
Needs numpy, Pillow and ffmpeg.
"""
import argparse
import shlex
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
FONTS = HERE.parent.parent / "Assets/Avaris/Art/Fonts"
WIDE, HIGH, RATE, HERTZ = 1920, 1080, 30, 48000
PICTURE = 816  # The height of the picture between the bars.
SAND, GOLD = (240, 226, 202), (226, 178, 98)


def run(*words):
    subprocess.run(["ffmpeg", "-v", "error", "-y", *map(str, words)], check=True)


def read(path):
    items = []
    for number, line in enumerate(path.read_text().splitlines(), 1):
        words = shlex.split(line, comments=True)
        if not words:
            continue
        kind, rest = words[0], words[1:]
        if kind == "black":
            items.append(dict(kind=kind, seconds=float(rest[0]), texts=[]))
        elif kind == "card":
            items.append(dict(kind=kind, name=rest[0], seconds=float(rest[1]), texts=[]))
        elif kind == "shot":
            item = dict(kind=kind, clip=rest[0], start=float(rest[1]), seconds=float(rest[2]), texts=[], speed=1.0, up=0.0)
            item.update(zip((w.replace("-", "_") for w in rest[3::2]), map(float, rest[4::2])))
            items.append(item)
        elif kind == "text":
            items[-1]["texts"].append((rest[0], float(rest[1]), float(rest[2])))
        else:
            raise SystemExit(f"{path}, line {number}: {line}")
    at = 0
    for item in items:  # Whole pictures only, so that sound and picture stay together.
        item["frames"], item["at"] = round(item["seconds"] * RATE), at
        at += item["frames"]
    return items, at


# --- Lettering

def spaced(draw, words, font, centre, y, gap, colour):
    """Draws words around a centre line, with room between the letters."""
    widths = [font.getlength(c) for c in words]
    x = centre - (sum(widths) + gap * (len(words) - 1)) / 2
    for letter, wide in zip(words, widths):
        draw.text((x, y), letter, font=font, fill=colour, anchor="ls")
        x += wide + gap


def display(size):
    return ImageFont.truetype(str(FONTS / "Marcellus-Regular.ttf"), size)


def body(size):
    return ImageFont.truetype(str(FONTS / "Jost-Variable.ttf"), size)


def lettering(path, draw_on, shade):
    """Words with a soft dark halo, so that they can be read over sand as well as over leaves."""
    words = Image.new("RGBA", (WIDE, HIGH))
    draw_on(ImageDraw.Draw(words))
    if shade:
        halo = Image.new("RGBA", words.size, (20, 12, 6, 0))
        halo.putalpha(words.getchannel("A").filter(ImageFilter.GaussianBlur(14)).point(lambda a: min(255, int(a * 2.2))))
        words = Image.alpha_composite(halo, words)
    words.save(path)


def line(words):
    return lambda draw: spaced(draw, words.upper(), display(50), WIDE / 2, 850, 11, SAND + (255,))


def card(name):
    def title(draw):
        middle = WIDE / 2
        draw.arc((middle - 62, 262, middle + 62, 386), -40, 220 + 40, fill=GOLD + (255,), width=9)
        draw.polygon([(middle, 296), (middle + 11, 324), (middle, 352), (middle - 11, 324)], fill=(255, 226, 160, 255))
        spaced(draw, "AVARIS", display(190), middle, 600, 44, SAND + (255,))
        spaced(draw, "THE FORGOTTEN CIVILIZATION", display(40), middle, 690, 15, GOLD + (255,))

    def unity(draw):
        spaced(draw, "Made with Unity", body(58), WIDE / 2, 556, 4, SAND + (255,))

    def maker(draw):
        spaced(draw, "MADE BY", display(34), WIDE / 2, 492, 14, GOLD + (255,))
        spaced(draw, "github.com/shankumar7", body(66), WIDE / 2, 584, 3, SAND + (255,))

    return dict(title=title, unity=unity, maker=maker)[name]


# --- Pictures

def cut(item, films, out):
    seconds = item["frames"] / RATE
    pictures, inputs = [], []
    if item["kind"] == "shot":
        inputs += ["-ss", item["start"], "-t", seconds * item["speed"] + 0.2, "-i", films / f"{item['clip']}.mp4"]
        pictures += [f"setpts=(PTS-STARTPTS)/{item['speed']}", f"fps={RATE}", f"crop={WIDE}:{PICTURE}:0:(ih-{PICTURE})/2-{item['up']}",
                     "eq=contrast=1.05:saturation=1.06", f"pad={WIDE}:{HIGH}:0:(oh-ih)/2:black"]
    else:
        inputs += ["-f", "lavfi", "-t", seconds + 0.2, "-i", f"color=black:s={WIDE}x{HIGH}:r={RATE}"]
    if "fade_in" in item:
        pictures.append(f"fade=in:st=0:d={item['fade_in']}")
    if "fade_out" in item:
        pictures.append(f"fade=out:st={seconds - item['fade_out']}:d={item['fade_out']}")
    graph, last = f"[0:v]{','.join(pictures) or 'null'}[p0]", "p0"
    texts = [(line(words), after, length, True, 0.7) for words, after, length in item["texts"]]
    if item["kind"] == "card":
        texts = [(card(item["name"]), 0.2, seconds - 0.4, False, 1.0 if item["name"] == "title" else 0.6)]
    for number, (draw_on, after, length, shade, fade) in enumerate(texts, 1):
        picture = out.with_suffix(f".{number}.png")
        lettering(picture, draw_on, shade)
        inputs += ["-loop", 1, "-framerate", RATE, "-t", seconds + 0.2, "-i", picture]
        graph += f";[{number}:v]format=rgba,fade=in:st={after}:d={fade}:alpha=1,fade=out:st={after + length - fade}:d={fade}:alpha=1[t{number}];[{last}][t{number}]overlay=format=auto[p{number}]"
        last = f"p{number}"
    run(*inputs, "-filter_complex", graph + f";[{last}]format=yuv420p[out]", "-map", "[out]", "-frames:v", item["frames"], "-r", RATE,
        "-c:v", "libx264", "-preset", "medium", "-crf", 12, out)


# --- Sound

def load(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "2", "-ar", str(HERTZ), "-"], check=True, capture_output=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).T.copy()


def sounds(items, frames, films):
    """What was heard while filming, put under the pictures it belongs to."""
    track = np.zeros((2, frames * HERTZ // RATE + 4 * HERTZ))
    known = {p.stem: np.fromfile(p, np.float32) for p in films.glob("*.f32")}
    for item in items:
        notes = films / f"{item.get('clip')}.sounds.txt"
        if item["kind"] != "shot" or not notes.exists():
            continue
        for note in notes.read_text().splitlines():
            name, time, volume, pitch, distance = note.split()
            time = (float(time) - item["start"]) / item["speed"]
            if name not in known or not -0.05 <= time < item["frames"] / RATE:
                continue
            wave = known[name]
            wave = np.interp(np.arange(0, len(wave), 44100 / HERTZ * float(pitch)), np.arange(len(wave)), wave)
            at = max(0, int((item["at"] / RATE + time) * HERTZ))
            # Closer than in the game: a film should let its machines be heard.
            wave = wave * float(volume) * min(1, 7 / max(float(distance), 1)) ** 0.7
            wave = wave[:track.shape[1] - at]
            track[:, at:at + len(wave)] += wave
    return track[:, :frames * HERTZ // RATE]


def fades(length, into, out):
    shape = np.ones(length)
    into, out = int(into * HERTZ), int(out * HERTZ)
    if into:
        shape[:into] = np.linspace(0, 1, into) ** 2
    if out:
        shape[-out:] *= np.linspace(1, 0, out) ** 2
    return shape


def main():
    options = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    options.add_argument("films", type=Path)
    options.add_argument("out", type=Path)
    options.add_argument("--music", type=Path)
    options.add_argument("--music-from", type=float, default=0)
    options.add_argument("--no-sounds", action="store_true")
    options.add_argument("--edit", type=Path, default=HERE / "trailer.txt")
    options.add_argument("--quality", type=int, default=17)
    chosen = options.parse_args()
    items, frames = read(chosen.edit)
    with tempfile.TemporaryDirectory() as folder:
        folder = Path(folder)
        parts = [folder / f"{n:03}.mp4" for n in range(len(items))]
        with ThreadPoolExecutor(3) as pool:
            list(pool.map(lambda pair: cut(pair[0], chosen.films, pair[1]), zip(items, parts)))
        (folder / "list").write_text("".join(f"file '{p}'\n" for p in parts))
        length = frames * HERTZ // RATE
        mix = np.zeros((2, length))
        if not chosen.no_sounds:
            mix += sounds(items, frames, chosen.films) * 0.5
        if chosen.music:
            music = load(chosen.music)[:, int(chosen.music_from * HERTZ):][:, :length]
            music = music * 0.75 / max(np.abs(music).max(), 1e-6)
            mix[:, :music.shape[1]] += music * fades(music.shape[1], 0.3, 3)
        mix = np.tanh(mix * 1.1) * 0.9
        (folder / "mix").write_bytes(mix.T.astype(np.float32).tobytes())
        run("-f", "concat", "-safe", 0, "-i", folder / "list", "-f", "f32le", "-ar", HERTZ, "-ac", 2, "-i", folder / "mix", "-c:v", "libx264", "-preset", "slow",
            "-crf", chosen.quality, "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", "-t", frames / RATE, chosen.out)
    print(f"{chosen.out}: {frames / RATE:.1f} s, {sum(i['kind'] == 'shot' for i in items)} shots")


if __name__ == "__main__":
    main()
