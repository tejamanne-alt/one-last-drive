# The car in Level 3's corn and tall grass: the sightline dissolve (art b43ed4c)

Fixed Linux player, OpenGL Core, tier 1, 1434x660. Shot 3:620, so the car is at s=689 after settling. The sim is held (`Update(0)`); the car is placed stopped, turned out into the field, and the chase camera settles over 90 frames. Placements:

- **corn_in_first_patch:** the level's own corn nearest the road, 30–330 m ahead. That is s=791, 15.2 m from the centreline, inside the 18 m a car can reach.
- **corn_deep10m:** 10 m further in, 25 m from the centreline. A car can't actually get this far.
- **verge_grass:** a verge_grass clump at s=734, 8.5 m from the centreline.

The two builds:
- `before_ccfabae/`: the code at 4d3f0b6, without the dissolve. `_OLD_ViewFocus` is (0,0,0,0).
- `after_b43ed4c/`: art b43ed4c merged. `_OLD_ViewFocus` is the car's position + 0.8 m up, w=1.

`before_left_after_right.jpg` shows each placement before (left) and after (right).
