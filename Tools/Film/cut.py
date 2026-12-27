#!/usr/bin/env python3
"""Cuts the trailer from the filmed clips, on the beats of a song.

    python3 Tools/Film/cut.py FILMS SONG OUT.mp4 [--draft] [--edit trailer.txt] [--titles FOLDER]

FILMS is a folder with what the workflow "Film" leaves: NAME.mp4, NAME.sounds.txt, the sounds as SOUND.f32 and splash.mp4.
Needs numpy, opencv-python-headless, ffmpeg, and node with playwright for the titles, which are kept in the folder --titles.
"""
import argparse
import hashlib
import json
import shlex
import subprocess
import tempfile
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import cv2
import numpy as np

HERE = Path(__file__).resolve().parent
WIDE, HIGH, RATE, HERTZ = 1920, 1080, 30, 48000
PICTURE = 816  # The height of the picture between the bars.
BAR = (HIGH - PICTURE) // 2


def read(path):
    items, song = [], None
    for number, line in enumerate(path.read_text().splitlines(), 1):
        words = shlex.split(line, comments=True)
        if not words:
            continue
        kind, rest = words[0], words[1:]
        if kind == "song":
            song = [float(w) for w in rest]
        elif kind in ("shot", "splash"):
            name = rest.pop(0) if kind == "shot" else "splash"
            item = dict(kind=kind, clip=name, beats=float(rest.pop(0)), start=0.0, texts=[], speed=1.0, into=0.0, out=0.0, flash=0.0, shake=0.0, whip=0.0, up=0.0, push=0.0, light=1.0)
            while rest:
                key = rest.pop(0)
                if key == "on":
                    item["on"] = (float(rest.pop(0)), float(rest.pop(0)))
                else:
                    key = dict({"from": "start", "in": "into"}).get(key, key)
                    if key not in item:
                        raise SystemExit(f"{path}, line {number}: {key}?")
                    item[key] = float(rest.pop(0))
            items.append(item)
        elif kind == "card":
            items.append(dict(kind=kind, title=rest[0], words=rest[1], beats=float(rest[2]), texts=[]))
        elif kind == "text":
            items[-1]["texts"].append(dict(title=rest[0], words=rest[1], after=float(rest[2]), beats=float(rest[3])))
        else:
            raise SystemExit(f"{path}, line {number}: {line}")
    beat, at = song[0], 0.0
    frame = lambda beats: round(beats * beat * RATE)  # Always counted from the start, so that no error adds up.
    for item in items:
        item["at"], item["beat"], item["frames"] = frame(at), at, frame(at + item["beats"]) - frame(at)
        for text in item["texts"]:
            text["at"] = frame(at + text["after"])
            text["frames"] = frame(at + text["after"] + text["beats"]) - text["at"]
        if "on" in item:
            item["start"] = max(0.0, item["on"][0] - item["on"][1] * beat * item["speed"])
        at += item["beats"]
    return items, dict(beat=beat, start=song[1], drop=song[2], silence=song[3], beats=at, frames=frame(at))


def draw_titles(items, song, folder):
    """Every title is drawn once and kept: a new cut only draws what has changed."""
    look = hashlib.sha1((HERE / "titles.html").read_bytes()).hexdigest()
    jobs = []
    for title in [i for i in items if i["kind"] == "card"] + [t for i in items for t in i["texts"]]:
        job = dict(kind=title["title"], words=title["words"], frames=round(title["beats"] * song["beat"] * RATE), rate=RATE, beat=song["beat"])
        job["name"] = title["title"] + "-" + hashlib.sha1((look + json.dumps(job, sort_keys=True)).encode()).hexdigest()[:10]
        title["folder"], title["pictures"] = folder / job["name"], job["frames"]
        if len(list(title["folder"].glob("*.*"))) < job["frames"]:
            jobs.append(job)
    if jobs:
        folder.mkdir(parents=True, exist_ok=True)
        (folder / "jobs.json").write_text(json.dumps(jobs))
        subprocess.run(["node", str(HERE / "titles.js"), str(folder / "jobs.json"), str(folder)], check=True)


def decode(path, start, frames, speed, size):
    """The pictures of a clip one after another. The last one is repeated if the clip is too short."""
    wide, high = size
    command = ["ffmpeg", "-v", "error", "-ss", f"{start:.4f}", "-i", str(path), "-vf", f"setpts=(PTS-STARTPTS)/{speed},fps={RATE}:round=near,scale={wide}:{high}", "-frames:v", str(frames),
               "-f", "rawvideo", "-pix_fmt", "bgr24", "-"]
    with subprocess.Popen(command, stdout=subprocess.PIPE) as process:
        last = None
        while True:
            raw = process.stdout.read(wide * high * 3)
            if len(raw) == wide * high * 3:
                last = np.frombuffer(raw, np.uint8).reshape(high, wide, 3)
            elif last is None:
                raise SystemExit(f"{path} has no picture at {start} s")
            else:
                process.stdout.close()
                while True:
                    yield last
            yield last


def pulse(seconds, length):
    return np.exp(-seconds / length) if seconds >= 0 else 0.0


class Look:
    """What a colourist would do: more contrast, warm lights over cooler shadows, a glow, darker corners, a little grain."""

    def __init__(self):
        x = np.linspace(0, 1, 256)
        curve = x + 0.30 * (x * x * (3 - 2 * x) - x)
        warm = [curve * (1.05 - 0.02 * x) + 0.012 * (1 - x), curve * (0.99 - 0.015 * x), curve * (0.985 + 0.045 * x)]
        self.table = np.stack([np.clip(c * 255, 0, 255) for c in warm], -1).astype(np.uint8).reshape(256, 1, 3)
        y, x = np.mgrid[-1:1:PICTURE * 1j, -1:1:WIDE * 1j].astype(np.float32)
        self.corners = np.clip(1.03 - 0.30 * np.clip(x * x * 0.75 + y * y * 0.5 - 0.15, 0, 1) ** 1.3, 0, 1)[..., None]
        random = np.random.default_rng(5)
        self.grain = [cv2.GaussianBlur(random.normal(0, 5.5, (PICTURE, WIDE)).astype(np.float32), (3, 3), 0.7)[..., None] for _ in range(6)]

    def __call__(self, picture, number, glow=1.0, light=1.0):
        if light != 1:
            picture = cv2.LUT(picture, (np.linspace(0, 1, 256) ** (1 / light) * 255).astype(np.uint8))
        picture = cv2.LUT(picture, self.table)
        small = cv2.resize(picture, (WIDE // 4, PICTURE // 4), interpolation=cv2.INTER_AREA).astype(np.float32)
        bright = small * np.clip((small.max(-1, keepdims=True) - 200) / 55, 0, 1)
        bright = cv2.GaussianBlur(bright, (0, 0), 5) * 0.26 + cv2.GaussianBlur(bright, (0, 0), 22) * 0.22
        bright = cv2.resize(bright, (WIDE, PICTURE)) * glow
        picture = picture.astype(np.float32)
        picture = 255 - (255 - picture) * (255 - np.clip(bright, 0, 255)) / 255
        return picture * self.corners + self.grain[number % len(self.grain)]


def zoom(picture, scale, dx=0.0, dy=0.0, up=0.0):
    """Cuts the picture between the bars out of the whole one, larger by scale."""
    move = np.float32([[scale, 0, WIDE / 2 - scale * WIDE / 2 + dx], [0, scale, PICTURE / 2 - scale * (HIGH / 2 - up) + dy]])
    return cv2.warpAffine(picture, move, (WIDE, PICTURE), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)


def make(job):
    item, song, films, texts, out, quality = job
    if out.exists():
        return out
    part, final = out.with_suffix(".part.mp4"), out
    out = part
    cv2.setNumThreads(1)
    writer = subprocess.Popen(["ffmpeg", "-v", "error", "-y", "-f", "rawvideo", "-pix_fmt", "bgr24", "-s", f"{WIDE}x{HIGH}", "-r", str(RATE), "-i", "-", "-vf", "scale=out_color_matrix=bt709:out_range=tv:flags=accurate_rnd+full_chroma_int+full_chroma_inp+bicubic",
                               "-c:v", "libx264", "-preset", "veryfast", "-crf", str(quality), "-pix_fmt", "yuv420p", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", str(out)], stdin=subprocess.PIPE)
    frames, seconds = item["frames"], item["frames"] / RATE
    if item["kind"] == "card":
        for number in range(frames):
            writer.stdin.write(cv2.imread(str(item["folder"] / f"{min(number, item['pictures'] - 1):05}.jpg")).tobytes())
    elif item["kind"] == "splash":  # Unity's own picture stays exactly as it is.
        pictures = decode(films / "splash.mp4", item["start"], frames, 1.0, (WIDE, HIGH))
        for number in range(frames):
            writer.stdin.write(next(pictures).tobytes())
    else:
        look, pictures = Look(), decode(films / f"{item['clip']}.mp4", item["start"], frames, item["speed"], (WIDE, HIGH))
        loud = song["drop"] <= item["beat"] < song["silence"]
        random = np.random.default_rng(item["at"])
        for number in range(frames):
            picture, time = next(pictures), number / RATE
            beats = (item["at"] + number + 0.5) / RATE / song["beat"]
            since = (beats - np.floor(beats)) * song["beat"]
            hit = pulse(time, 0.11) if loud else 0.0
            beat = pulse(since, 0.10) if loud else 0.0
            scale = 1.012 + item["push"] * number / frames + 0.045 * hit + 0.016 * beat + 0.06 * item["flash"] * hit
            strength = item["shake"] * pulse(time, 0.30) * 26 + (3.0 * beat if loud else 0)
            dx, dy = random.normal(0, 1, 2) * strength
            blur = 0
            if item["whip"] and number < 5:  # The picture is thrown in from the side.
                left = (1 - (number + 1) / 6) ** 2
                dx += item["whip"] * left * 900
                blur = int(left * 260) | 1
            split = 1 + (0.010 * hit + 0.0035 * beat) * (1 + item["flash"])
            base = zoom(picture, scale, dx, dy, item["up"])
            if split > 1.0005:  # On the beat the colours fall apart a little, as in an old lens.
                base = np.dstack([zoom(picture, scale * split, dx, dy, item["up"])[..., 0], base[..., 1], zoom(picture, scale / split, dx, dy, item["up"])[..., 2]])
            if blur > 1:
                base = cv2.blur(base, (blur, 1))
            result = look(base, item["at"] + number, 1 + 0.9 * beat + 1.5 * hit, item["light"])
            flash = item["flash"] * pulse(time, 0.13)
            if flash > 0.004:
                result = result + np.float32([190, 226, 255]) * flash * 1.05
            level = 1.0
            if item["into"]:
                level *= min(1, (number + 1) / RATE / item["into"]) ** 1.5
            if item["out"]:
                level *= np.clip((seconds - time - 1 / RATE) / item["out"], 0, 1)
            whole = np.zeros((HIGH, WIDE, 3), np.float32)
            whole[BAR:BAR + PICTURE] = result * level
            for text in texts:
                k = item["at"] + number - text["at"]
                if 0 <= k < text["frames"]:
                    words = cv2.imread(str(text["folder"] / f"{min(k, text['pictures'] - 1):05}.png"), cv2.IMREAD_UNCHANGED).astype(np.float32)
                    cover = words[..., 3:] / 255
                    whole = whole * (1 - cover) + words[..., :3] * cover
            writer.stdin.write(np.clip(whole, 0, 255).astype(np.uint8).tobytes())
    writer.stdin.close()
    if writer.wait():
        raise SystemExit(f"{item['kind']} at {item['at']} was not written")
    part.rename(final)
    return final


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


def mix(items, song, films, music_file):
    length = song["frames"] * HERTZ // RATE
    music = load(music_file)[:, int(song["start"] * HERTZ):][:, :length]
    music = np.pad(music, ((0, 0), (0, length - music.shape[1]))) / np.abs(music).max()
    time = np.arange(length) / HERTZ
    music *= np.clip(time / 0.8, 0, 1) * np.clip((time[-1] - time) / 2.6, 0, 1) ** 1.4
    total = music + sounds(items, song["frames"], films) * 0.34
    # A limiter: loud moments are turned down as a whole instead of being cut off.
    peak = np.abs(total).max(0)
    block = 240
    peaks = peak[:length // block * block].reshape(-1, block).max(1)
    gain = np.minimum(1, 0.84 / np.maximum(peaks, 1e-6))
    gain = np.array([gain[max(0, i - 3):i + 4].min() for i in range(len(gain))])
    gain = np.convolve(np.pad(gain, 3, "edge"), np.ones(7) / 7, "valid")
    return total * np.interp(np.arange(length), np.arange(len(gain)) * block + block / 2, gain)


def main():
    options = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    options.add_argument("films", type=Path)
    options.add_argument("song", type=Path)
    options.add_argument("out", type=Path)
    options.add_argument("--draft", action="store_true", help="faster and rougher")
    options.add_argument("--edit", type=Path, default=HERE / "trailer.txt")
    options.add_argument("--titles", type=Path, default=Path(tempfile.gettempdir()) / "avaris-titles")
    options.add_argument("--quality", type=int, default=16)
    chosen = options.parse_args()
    items, song = read(chosen.edit)
    draw_titles(items, song, chosen.titles.resolve())
    texts = [t for i in items for t in i["texts"]]
    kept = chosen.titles.resolve() / "shots"
    kept.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=chosen.out.resolve().parent) as folder:
        folder = Path(folder)
        jobs = []
        for item in items:  # A shot is only made again when something about it has changed.
            over = [t for t in texts if t["at"] < item["at"] + item["frames"] and t["at"] + t["frames"] > item["at"]]
            quality = 20 if chosen.draft else 6
            clip = chosen.films / f"{item.get('clip')}.mp4"
            stamp = [str(item), str(over), str(song), quality, clip.stat().st_mtime if clip.exists() else 0, Path(__file__).read_text().split("# --- Sound")[0].split("def decode")[1]]
            jobs.append((item, song, chosen.films, over, kept / (hashlib.sha1(json.dumps(stamp).encode()).hexdigest()[:16] + ".mp4"), quality))
        with ProcessPoolExecutor(4) as pool:
            parts = list(pool.map(make, jobs))
        (folder / "list").write_text("".join(f"file '{p}'\n" for p in parts))
        (folder / "mix").write_bytes(mix(items, song, chosen.films, chosen.song).T.astype(np.float32).tobytes())
        picture = ["-c:v", "copy"] if chosen.draft else ["-c:v", "libx264", "-preset", "medium", "-crf", str(chosen.quality), "-pix_fmt", "yuv420p", "-profile:v", "high"]
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-safe", "0", "-i", str(folder / "list"), "-f", "f32le", "-ar", str(HERTZ), "-ac", "2", "-i", str(folder / "mix"),
                        *picture, "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", "-shortest", str(chosen.out)], check=True)
    print(f"{chosen.out}: {song['beats']:g} beats, {song['frames'] / RATE:.2f} s, {sum(i['kind'] == 'shot' for i in items)} shots")


if __name__ == "__main__":
    main()
