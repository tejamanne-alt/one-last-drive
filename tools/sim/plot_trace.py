"""Top-down plot of a headless playthrough trace (see sim/OneLastDrive.Sim.Tests/PlaythroughTests.cs).

    OLD_TRACE_DIR=/tmp/traces dotnet test sim/OneLastDrive.Sim.Tests
    python tools/sim/plot_trace.py /tmp/traces/l3_main.csv out.png [--from 3400 --to 4800]

Draws the roads, solid props, the player's line coloured by speed, gang cars, the boss and zombies.
Needs Pillow.
"""
import csv, sys, math
from PIL import Image, ImageDraw

def main():
    args = sys.argv[1:]
    trace, out = args[0], args[1]
    t_from = float(args[args.index('--tfrom') + 1]) if '--tfrom' in args else -1e9
    t_to = float(args[args.index('--tto') + 1]) if '--tto' in args else 1e9
    world = trace.replace('.csv', '_world.csv')
    roads, obstacles = {}, []
    with open(world) as f:
        for r in csv.DictReader(f):
            if r['kind'].startswith('road_'):
                roads.setdefault(r['kind'], []).append((float(r['x']), float(r['z']), float(r['model'])))
            else:
                obstacles.append((float(r['x']), float(r['z']), r['model']))
    rows = []
    with open(trace) as f:
        for r in csv.DictReader(f):
            t = float(r['t'])
            if t_from <= t <= t_to:
                rows.append(r)
    pts = [(float(r['x']), float(r['z'])) for r in rows if r['kind'] == 'player']
    xs = [p[0] for p in pts] or [0]; zs = [p[1] for p in pts] or [0]
    pad = 60
    minx, maxx, minz, maxz = min(xs) - pad, max(xs) + pad, min(zs) - pad, max(zs) + pad
    W = 1400
    scale = W / max(1, (maxx - minx))
    H = int((maxz - minz) * scale)
    if H > 6000:
        scale = 6000 / (maxz - minz); H = 6000; W = int((maxx - minx) * scale)
    img = Image.new('RGB', (max(W, 200), max(H, 200)), (238, 228, 205))
    d = ImageDraw.Draw(img)
    P = lambda x, z: ((x - minx) * scale, (maxz - z) * scale)
    for name, pl in roads.items():
        col = (120, 120, 125) if name == 'road_route66' or 'ok' in name else (150, 140, 120)
        for i in range(len(pl) - 1):
            d.line([P(pl[i][0], pl[i][1]), P(pl[i + 1][0], pl[i + 1][1])], fill=col, width=max(1, int(pl[i][2] * 2 * scale)))
    for x, z, m in obstacles:
        if minx < x < maxx and minz < z < maxz:
            c = (60, 40, 30) if 'roadblock' in m else ((90, 90, 60) if 'wreck' in m else (110, 100, 90))
            r = 1.5 * scale
            d.rectangle([P(x, z)[0] - r, P(x, z)[1] - r, P(x, z)[0] + r, P(x, z)[1] + r], fill=c)
    for r in rows:
        x, z = float(r['x']), float(r['z'])
        if r['kind'] == 'zombie':
            c = [(80, 140, 60), (40, 180, 40), (170, 200, 40), (30, 90, 30)][int(r['extra'])]
            d.ellipse([P(x, z)[0] - 1.5, P(x, z)[1] - 1.5, P(x, z)[0] + 1.5, P(x, z)[1] + 1.5], fill=c)
        elif r['kind'] in ('bike', 'raider'):
            c = (200, 110, 30) if r['extra'] == '0' else (90, 60, 40)
            d.ellipse([P(x, z)[0] - 2, P(x, z)[1] - 2, P(x, z)[0] + 2, P(x, z)[1] + 2], fill=c)
        elif r['kind'] == 'boss':
            c = (170, 30, 30) if r['extra'] == '0' else (60, 20, 20)
            d.ellipse([P(x, z)[0] - 3, P(x, z)[1] - 3, P(x, z)[0] + 3, P(x, z)[1] + 3], fill=c)
    prev = None
    for r in rows:
        if r['kind'] != 'player':
            continue
        x, z, v = float(r['x']), float(r['z']), float(r['extra'])
        k = max(0.0, min(1.0, v / 200.0))
        c = (int(30 + 200 * k), int(60 + 40 * (1 - k)), int(200 * (1 - k)))
        if prev:
            d.line([P(*prev), P(x, z)], fill=c, width=2)
        prev = (x, z)
    img.save(out)
    print(out, img.size)

main()
