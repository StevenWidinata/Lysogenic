# Playtesting the sandbox

The sandbox is a grey-box test space. It's meant to show whether a mechanic feels good before any art goes in.

## Run it

- **In Unity:** open `Assets/_Project/Scenes/Boot.unity` and press Play. (Opening `Sandbox` and pressing Play works too.)
- **In the browser:** Lysogenic → Build WebGL, then `python -m http.server 8000 --directory Builds/WebGL` and open http://localhost:8000.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Swim | WASD (forward is where the camera looks) | Left stick |
| Up / down | Space / Left Ctrl | A / B |
| Look | Mouse (click the game first) | Right stick |
| Grab or let go of a red blood cell | E or left click | Right trigger |
| Free the mouse | Esc | Start |
| Hide the readout | F1 | |

## Phase 3: what to try (about five minutes)

1. Let go of everything and drift. The current should carry you along the vessel, faster in the middle than near the wall.
2. Swim against the current in the wide parts (you should win), then in the narrow squeeze (you should barely hold still: the water there is much faster).
3. Grab a red blood cell (they're the grey discs) and ride it. Let go while looking somewhere: you keep the cell's speed plus a small push.
4. Find the vent in the big chamber and swim over it. It throws you upward.
5. Hug a wall and swing the camera around. It should never show the outside of the vessel.

Then answer one question: **was it fun with nothing else in it?** If not, say what felt off (too floaty, too slow, too twitchy, the camera, the current).

## Tuning without code

All the numbers that decide how swimming feels are in `Assets/_Project/Data/SwimSettings.asset`. Change them in the Inspector during Play mode and the change applies at once:

- **Max Speed**: top speed relative to the water
- **Acceleration**: how snappy steering is
- **Coast Drag**: how fast you settle into the current when you let go
- **Stroke Frequency / Stroke Amount**: the rhythm and strength of each push
- **Ride Reach / Release Boost**: how close you need to be to grab a cell, and the push when you let go

The current itself is on the **Vessel** object (`Base Flow Speed`, `Max Flow Speed`, `Wall Slowdown`). The vessel's shape is in `SandboxBuilder.cs`. Run Lysogenic → Rebuild Sandbox after changing it.
