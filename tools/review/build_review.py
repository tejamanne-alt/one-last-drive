"""Builds the asset review page: every model in the game, its render beside its reference sheet, where it came from,
its size and budget, and a verdict (looks right / needs work) with a note per asset, saved for Claude to read.

    python tools/review/build_review.py           (after render.py has written tools/review/out/img/)

Writes tools/review/out/review.html (the page, data inlined) and tools/review/out/ref/<name>.jpg (the reference
sheets, shrunk). The page is a build product, published as an Artifact with the images beside it and the `db`
capability (the verdicts live in its `reviews` collection, one document per model, id `<kit>__<name>`), and kept
out of the repo (out/ is git-ignored).
"""
import datetime
import json
import pathlib
import sys

from PIL import Image

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / "tools" / "prompts"))
import view_prompts as VP  # noqa: E402  (status(): where each asset stands, as the prompt sheets say)

MODELS = ROOT / "Assets" / "OneLastDrive" / "Resources" / "Models"
REFS = ROOT / "art" / "references"
OUT = HERE / "out"
KITS = [("characters", "Characters"), ("cars", "Vehicles"), ("route66", "Props and buildings"), ("upgrades", "Upgrades")]

# What to look at, per model, beyond what its manifest says.
NOTES = {
    "garage": "Meshy built it as one long brick workshop under a corrugated roof, not the sheet's stepped false "
              "front; the prompt now describes it that way.",
    "zombie_attendant": "His hit and fall clips are the shambler's (his file had walks, run, thrown and scream). "
                        "Shambler outfit 4 in a horde.",
    "wreck_van": "Meshy built it stubby: fitted to a 2 m height, so it comes out 4.1 m long.",
    "wreck_taxi": "Meshy built it stubby: fitted to a 2 m width, so it comes out 4.8 m long.",
    "wreck_compact": "Fitted to a 1.7 m width: 3.2 m long.",
    "windmill": "The wheel is its own part (Rotor) and spins in the game.",
    "gas_pump": "Built from parts; its faces are photographed off the Meshy gas station's own pumps.",
    "diner_sign": "Built from parts; painted with the Meshy station's red and cream and the motel's teal.",
    "motel_sign": "Built from parts; its face and back use the Meshy station's cream render and the motel's teal.",
    "oil_drum": "Built from parts; painted with the Meshy water tower's paint, in its own blue.",
    "farmhouse": "Built from parts; its chimney uses the Meshy garage's brick. About 1.4 m deeper than the sheet.",
    "barn": "Built from parts; no Meshy model yet.",
    "billboard": "Built from parts; no Meshy model yet.",
    "overlook_sign": "Built from parts; no Meshy model yet.",
    "roadside_giant": "The Wrench Giant of Level 8, 9 m tall on his plinth.",
}


def size_text(kit, man):
    w, h, l = man["size"]
    if kit == "characters":
        return "%.2f m tall" % (man.get("height") or h)
    return "%s x %s x %s m" % tuple(VP.num(v) for v in (w, l, h))


def ref_for(name):
    for p in (REFS / (name + "_views.png"), REFS / (name + "_front.png")):
        if p.exists():
            return p
    return None


def main():
    (OUT / "ref").mkdir(parents=True, exist_ok=True)
    assets = []
    for kit, title in KITS:
        names = [m["name"] for m in json.loads((MODELS / kit / (kit + "_kit.json")).read_text())["models"]]
        for n in names:
            man = json.loads((MODELS / kit / (n + ".json")).read_text())
            key, label, _ = VP.status(kit, n)
            ref = ref_for(n)
            if ref:
                im = Image.open(ref).convert("RGB")
                im.thumbnail((720, 720))
                im.save(OUT / "ref" / (n + ".jpg"), quality=80)
            img = OUT / "img" / ("%s__%s.jpg" % (kit, n))
            assert img.exists(), "render it first: " + str(img)
            note = NOTES.get(n, "")
            if not note and key == "scripted" and ref:
                note = "Your reference sheet is in; a Meshy model of it would replace this simple stand-in."
            clips = man.get("clips")
            assets.append({
                "id": "%s__%s" % (kit, n), "kit": kit, "name": n, "title": man.get("display_name") or n,
                "status": key, "statusLabel": label, "size": size_text(kit, man), "tris": man.get("triangles", 0),
                "textured": bool(man.get("texture")), "source": man.get("source", ""),
                "img": "img/%s__%s.jpg" % (kit, n), "ref": ("ref/%s.jpg" % n) if ref else "",
                "refName": ref.name if ref else "", "note": note,
                "clips": sorted(clips) if clips else [], "borrowed": (man.get("clip_borrowed") or {}).get("clips", []),
            })
    data = {"kits": [{"key": k, "title": t} for k, t in KITS], "assets": assets,
            "statuses": [{"key": k, "label": VP.STATUS[k]} for k in ("meshy", "parts", "scripted")],
            "generated": datetime.date.today().isoformat()}
    payload = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    template = (HERE / "page.html").read_text()
    assert template.count("__DATA__") == 1
    (OUT / "review.html").write_text(template.replace("__DATA__", payload))
    print(len(assets), "assets ->", OUT / "review.html")


if __name__ == "__main__":
    main()
