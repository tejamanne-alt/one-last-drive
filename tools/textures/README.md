# tools/textures

Texture tools that work from the owner's reference photographs.

- `ground_tiles.py`: the ground photos (`art/references/ground/`) as seamless game tiles with relief maps, in
  `Assets/OneLastDrive/Resources/Ground/`. Which tile lies where is `Core/GroundPlan.cs`; how the shaders lay them is
  in [docs/RENDERING.md](../../docs/RENDERING.md#the-ground-photos-29-nov-2026).
- `photo_lib.py`: what both use. Tiles: `seamless`, `even_light`, `bark_strip` (a bark photo wrapped round a limb at
  its own proportions). Cut-outs from the magenta sheets: `cutout` (a pull: each part-magenta pixel's plant colour from
  the plant round it, its cover from where it lies between that and the magenta, pinks taken back to straw and
  copper), `quarters` and `columns` (a sheet's four pieces and their feet), `stand`, `cluster` and `row` (a piece in
  a card's cell; sprays fanned from a twig at their real size; a run of a corn row), `tone` (a cut-out's light and
  colour strength scaled in linear light, and its channels by a tint to turn its hue, for leaves lit brighter and
  yellower than a leaf is). A model's colour map:
  `finish_atlas` (the clear pixels' colour filled from the leaves round them, the bark strip made clear so it can't
  bleed into the far picture beside it). `tools/blender/r66_trees.py` builds the trees', shrub's, corn's and grasses'
  cards with it.

```sh
python3 -I tools/textures/ground_tiles.py                       # every layer
python3 -I tools/textures/ground_tiles.py ground_red_dirt       # one
```

Needs numpy and Pillow, and `tools/blender/derived_normal.py` (plain Python, no Blender) for the relief.
