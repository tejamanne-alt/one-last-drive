#!/usr/bin/env python3
"""Voices every line in tools/voices/lines.tsv (owner, 15 Dec 2026: "Complete the whole game, with all sub scenes and
voices").

Each line is spoken by Kokoro-82M (Apache-2.0), run here on this machine from its stock voices: no online service, and
no real person's voice is copied. June is ten, and Kokoro has no child's voice, so hers is a young woman's voice raised
in pitch and in the size of the throat that makes it (WORLD vocoder). Kessler, Bishop and Dr. Park are heard through a
radio, the Saints through a CB, unless a comic page has them in the room.

Writes Assets/OneLastDrive/Resources/Voices/<key>.ogg (key: the speaker and a hash of the words, Core/Voicing.cs) and
lengths.txt ("key seconds"), and removes clips no line uses any more. A clip already made is kept unless --force.

Run: ~/venv-voice/bin/python tools/voices/voices.py [--force] [--only KEY ...]
Then: ~/venv-voice/bin/python tools/voices/check.py --retake   (every clip heard back and checked against its words)
"""
import argparse
import os
import re
import subprocess
import sys
import tempfile
import warnings

import numpy as np
from scipy import signal

warnings.filterwarnings("ignore", category=UserWarning)

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LINES = os.path.join(ROOT, "tools", "voices", "lines.tsv")
TAKES = os.path.join(ROOT, "tools", "voices", "takes.tsv")   # the speed of each clip check.py --retake had to make again
OUT = os.path.join(ROOT, "Assets", "OneLastDrive", "Resources", "Voices")
KOKORO = os.environ.get("KOKORO_DIR", os.path.expanduser("~/kokoro"))   # model.onnx and voices.npz (tools/voices/README.md)
MODEL = os.path.join(KOKORO, "model.onnx")
VOICES = os.path.join(KOKORO, "voices.npz")
SR = 24000

# The cast. voice: the Kokoro voice; speed: how fast they talk; lang: their accent; level: loudness (dB RMS).
CAST = {
    "Cal":      dict(voice="am_michael", speed=0.94, lang="en-us", level=-19.0),   # 41, tired, few words
    "June":     dict(voice="af_bella",   speed=1.0,  lang="en-us", level=-19.0, child=True),
    "Narrator": dict(voice="af_heart",   speed=0.95, lang="en-us", level=-21.0),   # the comic's captions
    "Kessler":  dict(voice="af_sarah",   speed=1.04, lang="en-us", level=-19.0),   # a doctor out of time
    "Bishop":   dict(voice="am_onyx",    speed=0.88, lang="en-us", level=-19.0),   # low, unhurried
    "Park":     dict(voice="bm_george",  speed=0.95, lang="en-gb", level=-19.0),   # the boat at the end
    "Saint":    dict(voice="am_fenrir",  speed=0.92, lang="en-us", level=-19.0),
    "Radio":    dict(voice="am_puck",    speed=1.0,  lang="en-us", level=-20.0),
}

# ------------------------------------------------------------------------------------------------ words to say

ONES = "zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen " \
       "seventeen eighteen nineteen".split()
TENS = "_ _ twenty thirty forty fifty sixty seventy eighty ninety".split()


def number(n):
    if n < 20:
        return ONES[n]
    if n < 100:
        return TENS[n // 10] + ("-" + ONES[n % 10] if n % 10 else "")
    if n < 1000:
        return ONES[n // 100] + " hundred" + (" and " + number(n % 100) if n % 100 else "")
    if 1100 <= n < 2100 and n % 100:          # a year: 1949
        return number(n // 100) + " " + (number(n % 100) if n % 100 >= 10 else "oh " + ONES[n % 100])
    return number(n // 1000) + " thousand" + (" " + number(n % 1000) if n % 1000 else "")


def clock(h, m):
    """24-hour time as it's said: 18:20 "eighteen twenty", 06:45 "oh six forty-five", 16:00 "sixteen hundred"."""
    hour = ("oh " if h < 10 else "") + number(h)
    if m == 0:
        return hour + " hundred"
    return hour + " " + ("oh " + ONES[m] if m < 10 else number(m))


ORDINAL = {9: "ninth"}
MONTHS = "January February March April May June July August September October November December".split()


def spoken(text):
    """The words as Kokoro should say them, and whether they're shouted (a word in capitals)."""
    t = text.strip()
    shout = any(len(w) > 1 and w.isupper() for w in re.findall(r"[A-Za-z]+", t))
    t = re.sub(r"\b([A-Z]{2,})\b", lambda m: m.group(1).capitalize(), t)
    t = t.replace("Dr.", "Doctor").replace("Mr.", "Mister").replace("St. Louis", "Saint Louis")
    t = re.sub(r"^\.\.\.\s*", "", t)
    t = t.replace("--", "")
    t = re.sub(r"\b(\d{1,2}):(\d\d)\b", lambda m: clock(int(m.group(1)), int(m.group(2))), t)
    t = re.sub(r"\b(\d{1,2}) (" + "|".join(MONTHS) + r")\b",
               lambda m: "the " + ORDINAL.get(int(m.group(1)), number(int(m.group(1))) + "th") + " of " + m.group(2), t)
    t = re.sub(r"\bI-(\d+)", lambda m: "I " + number(int(m.group(1))), t)
    t = re.sub(r"(\d+)\s*km\b", lambda m: number(int(m.group(1))) + " kilometres", t)
    t = re.sub(r"\b([A-Z])(\d)\b", lambda m: m.group(1) + " " + number(int(m.group(2))), t)   # Stratos R9
    t = re.sub(r"\d+", lambda m: number(int(m.group(0))), t)
    return t.strip(), shout


# ------------------------------------------------------------------------------------------------ sound

def band(x, lo, hi, order=4):
    sos = signal.butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def highpass(x, f):
    return signal.sosfilt(signal.butter(2, f, btype="highpass", fs=SR, output="sos"), x)


def child(x):
    """A ten-year-old's voice from a young woman's: pitch up by a third, and the formants up 15 percent (a smaller
    throat), resynthesised with WORLD."""
    import pyworld as pw
    x = x.astype(np.float64)
    f0, t = pw.harvest(x, SR, f0_floor=120.0, f0_ceil=500.0, frame_period=5.0)
    f0 = pw.stonemask(x, f0, t, SR)
    sp = pw.cheaptrick(x, f0, t, SR)
    ap = pw.d4c(x, f0, t, SR)
    k = 1.15
    bins = np.arange(sp.shape[1], dtype=np.float64)
    src = np.clip(bins / k, 0, sp.shape[1] - 1)
    sp2 = np.array([np.interp(src, bins, row) for row in sp])
    ap2 = np.array([np.interp(src, bins, row) for row in ap])
    y = pw.synthesize(f0 * 1.33, sp2, ap2, SR, 5.0)
    return y.astype(np.float32)


def radio(x, rng, cb=False):
    """Over a radio: the band of a speaker in a dashboard, driven a little hard, under a hiss, with a squelch either
    side. The CB is narrower and dirtier."""
    lo, hi, drive = (500.0, 2700.0, 4.0) if cb else (320.0, 3300.0, 2.5)
    y = band(x, lo, hi)
    y = np.tanh(drive * y / (np.max(np.abs(y)) + 1e-9)) / np.tanh(drive)
    hiss = band(rng.standard_normal(len(y)), 900.0, 6000.0, 2)
    y = y + 0.025 * hiss / (np.std(hiss) + 1e-9) * np.std(y)
    squelch = int(0.07 * SR)
    burst = band(rng.standard_normal(squelch), 1200.0, 5000.0, 2) * np.hanning(squelch)
    burst *= 0.6 * np.max(np.abs(y)) / (np.max(np.abs(burst)) + 1e-9)
    return np.concatenate([burst, np.zeros(int(0.03 * SR)), y, np.zeros(int(0.02 * SR)), burst * 0.7])


def trim(x, db=-45.0, pad=0.04):
    """Cuts the silence either end, keeping a breath of it."""
    win = int(0.01 * SR)
    env = np.sqrt(np.convolve(x * x, np.ones(win) / win, mode="same"))
    loud = np.where(env > np.max(env) * 10 ** (db / 20))[0]
    if len(loud) == 0:
        return x
    a = max(0, loud[0] - int(pad * SR))
    b = min(len(x), loud[-1] + int(pad * SR))
    return x[a:b]


def level(x, target_db):
    """Sets the loudness of the speech (RMS over its voiced part) and keeps the peaks under -1 dB."""
    win = int(0.02 * SR)
    env = np.sqrt(np.convolve(x * x, np.ones(win) / win, mode="same"))
    voiced = x[env > np.max(env) * 0.1]
    rms = np.sqrt(np.mean(voiced ** 2)) if len(voiced) else 1e-6
    y = x * (10 ** (target_db / 20) / (rms + 1e-9))
    peak = np.max(np.abs(y))
    limit = 10 ** (-1 / 20)
    if peak > limit:
        y = np.tanh(y / limit * 1.2) / np.tanh(1.2) * limit if peak < 2 * limit else y * (limit / peak)
    return y.astype(np.float32)


def fade(x, ms=8):
    n = min(len(x) // 2, int(ms / 1000 * SR))
    x = x.copy()
    x[:n] *= np.linspace(0, 1, n)
    x[-n:] *= np.linspace(1, 0, n)
    return x


# ------------------------------------------------------------------------------------------------ lines

def read_lines(path):
    rows = []
    with open(path, encoding="utf-8") as f:
        header = f.readline().rstrip("\n").split("\t")
        for raw in f:
            raw = raw.rstrip("\n")
            if raw:
                rows.append(dict(zip(header, raw.split("\t", len(header) - 1))))
    return rows


def make(kokoro, row, speed_scale=1.0):
    who, heard, text = row["speaker"], row["heard"], row["text"]
    cast = CAST[who]
    words, shout = spoken(text)
    # A line of a word or three is said with care, not thrown away: at full speed Whisper heard "Floor it." as
    # "Fluoret" and "13:19" as "30:19" (check.py, 15 Dec 2026).
    if len(words.split()) <= 3:
        speed_scale *= 0.85
    audio, sr = kokoro.create(words, voice=cast["voice"], speed=cast["speed"] * speed_scale, lang=cast["lang"])
    assert sr == SR, sr
    x = trim(highpass(np.asarray(audio, dtype=np.float64), 70.0))
    if cast.get("child"):
        x = trim(child(x).astype(np.float64))
    if text.rstrip().endswith("--"):
        x = x[: max(0, len(x) - int(0.12 * SR))]   # cut off mid-word, as the signal drops
    else:
        x = fade(x)
    rng = np.random.default_rng(int(row["key"].split("_")[-1], 16))
    if heard in ("radio", "cb"):
        x = radio(x, rng, cb=heard == "cb")
    return level(fade(np.asarray(x, dtype=np.float64), 4), cast["level"] + (2.0 if shout else 0.0))


def read_takes():
    """key -> speed scale, for the clips check.py --retake made again at another speed."""
    if not os.path.exists(TAKES):
        return {}
    with open(TAKES, encoding="utf-8") as f:
        return {k: float(v) for k, v in (ln.split("\t") for ln in f.read().splitlines()[1:] if ln)}


def write_takes(takes, keys):
    with open(TAKES, "w", encoding="utf-8") as f:
        f.write("key\tspeed\n")
        for k in sorted(takes):
            if k in keys:
                f.write(f"{k}\t{takes[k]}\n")


def write_lengths(keys):
    """lengths.txt, read back from the clips themselves: the game holds each line as long as its clip."""
    import soundfile as sf
    with open(os.path.join(OUT, "lengths.txt"), "w", encoding="utf-8") as f:
        for key in sorted(keys):
            path = os.path.join(OUT, key + ".ogg")
            if os.path.exists(path):
                f.write(f"{key} {sf.info(path).duration:.3f}\n")


def write_ogg(x, path):
    import soundfile as sf
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tmp:
        wav = tmp.name
    try:
        sf.write(wav, x, SR, subtype="PCM_16")
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", wav, "-ac", "1", "-c:a", "libvorbis", "-q:a", "4",
                        path], check=True)
    finally:
        os.remove(wav)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--force", action="store_true", help="make every clip again")
    ap.add_argument("--only", nargs="*", default=None, help="keys to make (again)")
    args = ap.parse_args()

    from kokoro_onnx import Kokoro

    rows = read_lines(LINES)
    os.makedirs(OUT, exist_ok=True)
    kokoro = Kokoro(MODEL, VOICES)
    keys = {r["key"] for r in rows}
    takes = read_takes()
    made = 0
    for i, row in enumerate(rows):
        path = os.path.join(OUT, row["key"] + ".ogg")
        if args.only is not None and row["key"] not in args.only:
            continue
        if args.only is None and not args.force and os.path.exists(path):
            continue
        write_ogg(make(kokoro, row, takes.get(row["key"], 1.0)), path)
        made += 1
        if made % 25 == 0:
            print(f"  {made} made ({i + 1}/{len(rows)})", flush=True)

    # Clips no line uses any more, and their import files.
    for name in os.listdir(OUT):
        base = name[:-len(".ogg.meta")] if name.endswith(".ogg.meta") else name[:-4] if name.endswith(".ogg") else None
        if base is not None and base not in keys:
            os.remove(os.path.join(OUT, name))

    write_takes(takes, keys)
    write_lengths(keys)
    print(f"{made} clips made, {len(keys)} lines, in {os.path.relpath(OUT, ROOT)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
