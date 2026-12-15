#!/usr/bin/env python3
"""Hears every voiced clip back and checks it says its line: Whisper (small.en, run here) writes down what it hears, and
the words are compared with the line's (word error rate). Writes tools/voices/check.tsv, worst first, and lists the
clips over the limit.

With --retake, a clip over the limit is made again at other speeds until a take is heard right, and its speed is kept
in takes.tsv so voices.py makes the same take. Kokoro sometimes puts a sound before a short line ("Neat flare" for
"Eat flare!") at one speed and not at another (15 Dec 2026). A line no take fixes needs its words changed in the game.

Run: ~/venv-voice/bin/python tools/voices/check.py [--retake] [--limit 0.25] [--only KEY ...]
"""
import argparse
import os
import re
import sys
import warnings

import numpy as np
from scipy.signal import resample_poly

warnings.filterwarnings("ignore", category=UserWarning)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import voices  # noqa: E402

WHISPER = os.path.join(voices.KOKORO, "whisper")
NAMES = "Cal, June, Kessler, Bishop, Park, Route 66, Stratos, Coronet, Kestrel, Vance, Catoosa."   # words Whisper can't know
SPEEDS = (1.2, 1.0, 0.85, 0.75, 1.35)   # the takes --retake tries, as voices.make's speed scale


def words(text):
    """Lower-case words, numbers spelt out the way voices.py says them, punctuation gone."""
    # Whisper writes a time as "1400", "O340" or "12.02": make it "H:MM" before the digits are spelt out.
    t = re.sub(r"\b(?:[Oo](\d)|(\d\d))[.]?(\d\d)\b", lambda m: f"{m.group(1) or m.group(2)}:{m.group(3)}"
               if int(m.group(1) or m.group(2)) < 24 and int(m.group(3)) < 60 else m.group(0), text)
    t, _ = voices.spoken(t)
    t = t.lower().replace("-", " ").replace("'", "")
    t = re.sub(r"[^a-z0-9 ]+", " ", t)
    t = re.sub(r"\d+", lambda m: voices.number(int(m.group(0))), t)
    return t.replace("-", " ").split()


# Words Whisper may hear one way and the script writes another, the same sound.
SAME = {"break": "brake", "okay": "ok", "kilometers": "kilometres", "colour": "color", "tires": "tyres", "grey": "gray",
        "alright": "all right", "o": "oh", "flair": "flare", "buy": "bye", "woah": "whoa",
        "skys": "sky is", "dryline": "dry line"}


def norm(ws):
    out = []
    for w in ws:
        out.extend(SAME.get(w, w).split())
    return out


def wer(ref, hyp):
    d = np.arange(len(hyp) + 1)
    for i, r in enumerate(ref, 1):
        prev, d[0] = d[0], i
        for j, h in enumerate(hyp, 1):
            cur = min(d[j] + 1, d[j - 1] + 1, prev + (r != h))
            prev, d[j] = d[j], cur
    return d[len(hyp)] / max(1, len(ref))


def hear(model, a, sr):
    """What Whisper writes down for the samples a (PyAV can't open files here, so it's handed the samples at 16 kHz)."""
    a = resample_poly(a, 16000, sr).astype(np.float32)
    segs, _ = model.transcribe(a, language="en", beam_size=5, vad_filter=False, initial_prompt=NAMES)
    return " ".join(s.text.strip() for s in segs)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--limit", type=float, default=0.25)
    ap.add_argument("--only", nargs="*", default=None)
    ap.add_argument("--retake", action="store_true", help="make the clips over the limit again at other speeds")
    args = ap.parse_args()

    os.environ.setdefault("HF_HUB_DISABLE_XET", "1")
    from faster_whisper import WhisperModel
    import soundfile as sf

    model = WhisperModel("small.en", device="cpu", compute_type="int8", download_root=WHISPER)
    rows = voices.read_lines(voices.LINES)
    takes, kokoro = voices.read_takes(), None
    results = []
    for row in rows:
        if args.only is not None and row["key"] not in args.only:
            continue
        path = os.path.join(voices.OUT, row["key"] + ".ogg")
        if not os.path.exists(path):
            results.append((1.0, row["key"], row["speaker"], row["text"], "(no clip)"))
            continue
        ref = norm(words(row["text"]))
        heard = hear(model, *sf.read(path, dtype="float32"))
        e = wer(ref, norm(words(heard)))
        if e > args.limit and args.retake:
            if kokoro is None:
                from kokoro_onnx import Kokoro
                kokoro = Kokoro(voices.MODEL, voices.VOICES)
            for speed in SPEEDS:
                x = voices.make(kokoro, row, speed)
                h = hear(model, x.astype(np.float32), voices.SR)
                if wer(ref, norm(words(h))) <= args.limit:
                    voices.write_ogg(x, path)
                    takes[row["key"]], heard, e = speed, h, wer(ref, norm(words(h)))
                    print(f"  retake {row['key']} at {speed}: {h!r}", flush=True)
                    break
        results.append((e, row["key"], row["speaker"], row["text"], heard))

    if kokoro is not None:
        keys = {r["key"] for r in rows}
        voices.write_takes(takes, keys)
        voices.write_lengths(keys)

    results.sort(key=lambda r: -r[0])
    with open(os.path.join(os.path.dirname(voices.LINES), "check.tsv"), "w", encoding="utf-8") as f:
        f.write("wer\tkey\tspeaker\ttext\theard\n")
        for r in results:
            f.write(f"{r[0]:.2f}\t{r[1]}\t{r[2]}\t{r[3]}\t{r[4]}\n")
    bad = [r for r in results if r[0] > args.limit]
    mean = sum(r[0] for r in results) / max(1, len(results))
    print(f"{len(results)} clips heard, mean word error {mean:.3f}, {len(bad)} over {args.limit}")
    for r in bad:
        print(f"  {r[0]:.2f} {r[1]} {r[2]}: {r[3]!r} heard {r[4]!r}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
