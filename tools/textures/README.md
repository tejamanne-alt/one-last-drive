# tools/textures

Texture tools that work from the owner's reference photographs.

- `ground_tiles.py`: the ground photos (`art/references/ground/`) as seamless game tiles with relief maps, in
  `Assets/OneLastDrive/Resources/Ground/`. Which tile lies where is `Core/GroundPlan.cs`; how the shaders lay them is
  in [docs/RENDERING.md](../../docs/RENDERING.md#the-ground-photos-29-nov-2026).

```sh
python3 -I tools/textures/ground_tiles.py                       # every layer
python3 -I tools/textures/ground_tiles.py ground_red_dirt       # one
```

Needs numpy and Pillow, and `tools/blender/derived_normal.py` (plain Python, no Blender) for the relief.
