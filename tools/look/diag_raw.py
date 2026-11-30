"""DIAG (diag-grass-capture only): raw look numbers per frame, with look_test.py's own fit() and measure().
Usage: python3 tools/look/diag_raw.py <frames dir or files...>  [--refs]
Prints L* p5/p50/p95, L* sd, mean chroma, mean a*, mean b*, and the sky/horizon/ground band means (L*, a*, b*)."""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "preview"))
import look_test as lt  # noqa: E402
from PIL import Image  # noqa: E402

HEAD = "| Frame | p5 | p50 | p95 | sd | chroma | a* | b* | sky (L*, a*, b*) | horizon (L*, a*, b*) | ground (L*, a*, b*) |"


def row(name, im):
    m = lt.measure(lt.fit(im))
    b = lambda k: "%.1f, %.1f, %.1f" % tuple(m["bands"][k])
    return "| %s | %.1f | %.1f | %.1f | %.1f | %.1f | %.1f | %.1f | %s | %s | %s |" % (
        name, m["p5"], m["p50"], m["p95"], m["contrast"], m["chroma"], m["red"], m["warmth"], b("sky"), b("horizon"), b("ground"))


def main():
    args = [a for a in sys.argv[1:] if a != "--refs"]
    print(HEAD)
    print("|" + " --- |" * 11)
    if "--refs" in sys.argv:
        for g, refs in lt.REFERENCES.items():
            for k, f in refs.items():
                print(row("ref %s: %s" % (g, k), f()))
    for a in args:
        files = sorted(os.path.join(a, f) for f in os.listdir(a) if f.endswith(".png")) if os.path.isdir(a) else [a]
        for f in files:
            print(row(os.path.basename(f), Image.open(f)))


if __name__ == "__main__":
    main()
