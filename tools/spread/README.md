# The spread's pictures

`make_pencil.py` makes the two pictures the level select draws from (docs/PAGES.md, "The spread"):

- the colour script as it is (`Assets/OneLastDrive/Resources/Pages/colour_script.jpg`);
- the same drawn in pencil on warm paper (`colour_script_pencil.jpg`), shown for a page until it's driven to its end.

The pencil is a colour-dodge sketch: the grey over a blurred inverse, lines deepened, with a little of the tone kept so
the night frame isn't blank, then graphite on the paper's colour.

Run it again when the colour script's frames are repainted:

```
python3 -I tools/spread/make_pencil.py art/references/look/L2_colour_script.png \
  Assets/OneLastDrive/Resources/Pages/colour_script.jpg Assets/OneLastDrive/Resources/Pages/colour_script_pencil.jpg
```

It needs numpy and Pillow. The sheet must stay 1536x1024, three frames across and three down: the spread cuts the
frames out by those numbers (`GameFlow.DrawLevelSelect`).
