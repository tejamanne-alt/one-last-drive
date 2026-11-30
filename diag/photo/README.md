# PHOTO taps in Level 8: where a tap is lost

Linux player at art 63bdc7e plus diagnostics, with the new Input System. The player is windowed, because OnGUI doesn't run under -batchmode; runInBackground and the Input System's IgnoreFocus are set because Xvfb never gives the window focus. Level 8 is played, not in attract mode. The HUD is drawn from OnGUI as GameFlow draws it, with touch UI on. The car is placed 150 m short of The Wrench Giant, facing it, and taps go to the PHOTO button through the Input System (Touchscreen and TouchState events).

| Trial | Touch | Result |
|---|---|---|
| A | PHOTO held 6 frames | Held=[Photo], latched, consumed in that frame's step, photo taken |
| B | GAS held, then PHOTO held 6 frames | the same: Held=[Gas,Photo], photo taken |
| C | PHOTO down and up within one input update | **lost**: press.isPressed is false when InputRouter.Update reads it, Held stays empty, nothing latched, no photo |
| D | as C, with RawInput.Touch also counting press.wasPressedThisFrame | Held=[Photo] for that frame, latched, consumed, photo taken |

Order within a frame: the Input System update (ProcessEventsInDynamicUpdate), then InputRouter.Update (DefaultExecutionOrder -100: ReadTouches, latch), then the session update (GameFlow.Update in the game; here, the capture's coroutine, which also runs after Update): Consume() and the sim step. Then OnGUI, where Hud.Draw refills Buttons for the next frame's ReadTouches.
