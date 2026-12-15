#!/usr/bin/env bash
# Sets up the voice tools on a fresh machine: a Python venv, Kokoro-82M's ONNX model and the stock voices the cast uses
# (onnx-community/Kokoro-82M-v1.0-ONNX, Apache-2.0), and Whisper small.en for check.py. About 800 MB in all.
# Usage: tools/voices/setup.sh   (VENV and KOKORO_DIR override ~/venv-voice and ~/kokoro)
set -euo pipefail
VENV="${VENV:-$HOME/venv-voice}"
KOKORO_DIR="${KOKORO_DIR:-$HOME/kokoro}"
export HF_HUB_DISABLE_XET=1   # the plain download path; Xet's servers may not be reachable from the cloud

python3 -m venv "$VENV"
"$VENV/bin/pip" install -q kokoro-onnx==0.6.1 soundfile pyworld "setuptools<81" faster-whisper scipy
"$VENV/bin/python" -I - "$KOKORO_DIR" <<'PY'
import os, shutil, sys
import numpy as np
from huggingface_hub import hf_hub_download

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
repo = "onnx-community/Kokoro-82M-v1.0-ONNX"
shutil.copy(hf_hub_download(repo, "onnx/model.onnx"), os.path.join(out, "model.onnx"))
# The cast's voices (voices.py, CAST): each a (510, 1, 256) style table, packed into the one file kokoro-onnx reads.
cast = ["am_michael", "af_bella", "af_heart", "af_sarah", "am_onyx", "bm_george", "am_fenrir", "am_puck"]
packed = {v: np.fromfile(hf_hub_download(repo, f"voices/{v}.bin"), dtype=np.float32).reshape(-1, 1, 256) for v in cast}
np.savez(os.path.join(out, "voices.npz"), **packed)

from faster_whisper import WhisperModel
WhisperModel("small.en", device="cpu", compute_type="int8", download_root=os.path.join(out, "whisper"))
print("ready in", out)
PY
