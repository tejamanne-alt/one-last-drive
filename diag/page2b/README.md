# Page 2, second build (art fae210c, merged as 32e059d)

Linux GL player (llvmpipe), tier 1, 1434x660, batch mode. The panel screens fell back to *_panel<n>_frame.png at 640x480: in batch mode -screen-width and -screen-height do not apply, and OnGUI never ran. logs/panel.txt has the lines. sheets/F2_reference.jpg is the colour-script frame.
