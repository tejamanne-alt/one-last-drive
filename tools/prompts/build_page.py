"""Builds the web version of the 3D view prompt sheets: one self-contained HTML page.

    python tools/prompts/build_page.py [OUT.html] [--data DATA.json]

Inlines DATA.json (default tools/prompts/out/data.json, written by `view_prompts.py --site tools/prompts/out`) into
page.html and writes OUT.html (default tools/prompts/out/view-prompts.html). If the data file is missing, it runs
view_prompts.py first. The page is a build product, published as an Artifact and kept out of the repo (out/ is
git-ignored): it has the prompts for ChatGPT and Gemini with copy buttons, a checklist per asset, and a cutter that
slices a finished 2 by 2 sheet into <name>_front.png, _left.png, _right.png and _back.png.

The page is written as a fragment (title and styles first, no <html> wrapper), as the Artifact publisher expects;
when it is published, declare the downloads capability so the cutter can save files in claude.ai.
"""
import json
import pathlib
import subprocess
import sys

HERE = pathlib.Path(__file__).resolve().parent
ARGS = sys.argv[1:]
DATA = pathlib.Path(ARGS[ARGS.index("--data") + 1]) if "--data" in ARGS else HERE / "out" / "data.json"
rest = [a for i, a in enumerate(ARGS) if a != "--data" and (i == 0 or ARGS[i - 1] != "--data")]
OUT = pathlib.Path(rest[0]) if rest else HERE / "out" / "view-prompts.html"


def main():
    if not DATA.exists():
        subprocess.run([sys.executable, str(HERE / "view_prompts.py"), "--site", str(DATA.parent)], check=True)
    data = json.loads(DATA.read_text())
    # JSON inside a <script> tag: no "<" may close it early.
    payload = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    template = (HERE / "page.html").read_text()
    assert template.count("__DATA__") == 1
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(template.replace("__DATA__", payload))
    print(f"{len(data['assets'])} assets -> {OUT} ({OUT.stat().st_size // 1024} KB)")


if __name__ == "__main__":
    main()
