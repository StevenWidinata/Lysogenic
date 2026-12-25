# Handoff

For whoever picks this up next, person or Claude. Read this first, then the "Phase 22" and "Phase 23" sections of [ROADMAP.md](ROADMAP.md).
Last updated 2026-12-25, with Phase 24 prepared, the framerate partly measured and Phase 25 planned.

## Where it stands

- **Phase 22 is done and pushed.** 22.4 is `eb7f2ef` (the breath in, the goal line, the arrow), 22.5 is `350c93c`.
- **22.5 changed a rule:** spikes swap in resting cells as well as infected ones (the owner's choice). Switching species in a resting cell moved to the mutations control (G, d-pad down).
- **Phases 23.1 and 23.2 are done**: a 12.1 MB download (it was 19.7) and a loading page. Numbers and what was checked are in the ROADMAP.
- **Tests at 23.2:** 288 edit-mode tests pass. 158 of 159 play-mode tests pass; `GamepadMenuTests.APressesWhatTheRingIsOn` is always inconclusive headless because it needs on-screen drawing.
- **23.3, 23.4, 24.1 and 24.2 are written and mostly tested.** What each one is: the ROADMAP.
- **Checked on 2026-12-24:**
  - 293 edit-mode tests pass (before the settings focus fix below, a one-line change).
  - Play mode, with that fix in: of 159 tests, 154 passed the first time, `GamepadMenuTests.APressesWhatTheRingIsOn` was inconclusive as always, and four failed while other programs had the processor at 100%: three gave up waiting 15 s for a zone to load, and `AFirstTimerPlaysTheFirstTenMinutes` got stuck re-docking with a cell that had thrown it off. All four passed when rerun on their own. If the first-timer fails like that again on a quiet machine, look at docking after a reject; it may not only be the load.
  - In the browser (`build-24`, Chromium): "Give feedback" opens the form from a mouse click; a gamepad press is blocked by the browser and the button asks for a click, as meant (`docs/perf/feedback_check.py`). The note after the lungs shows, clear of the rest of the screen. The benchmark's full swarm and boss parts play.
- **Built and walked on 2026-12-25** (`build-24b`, Chromium): the gamepad walk passes start to finish with no console errors. Closing the settings puts the focus back on the first button, and the graphics steps show Fast, then Sharp.
- **Measured on 2026-12-25, not finished** (Chromium, Intel UHD, 1920x1080, sound on unless it says otherwise; a slash separates two runs):

| Average fps | title | lungs-tour | lungs-busy | cough-warning | cough-blasts | swarm-full | boss-stage-3 | bloodstream-tour |
|---|---|---|---|---|---|---|---|---|
| Fast | 75.4 | 68.8 | 73.7 | 77.0 | 81.1 | 68.4 | 76.5 | 75.1 |
| Balanced, sound off | 58.1 / 61.2 | 54.5 / 55.7 | 58.2 / 57.7 | 63.9 / 66.0 | 63.8 / 62.8 | 50.6 / 48.9 | 51.9 / 58.1 | 62.3 / 58.6 |
| Sharp | 44.3 / 42.8 | 41.6 / 40.7 | 44.2 / 43.6 | 49.7 / 47.9 | 48.9 / 48.1 | 39.0 / 38.1 | 46.8 / 45.4 | 47.4 / 45.2 |

  Thrown out: `fast-1` and `balanced-1` (the processor was at 89 to 100%) and `balanced-2` (from the lungs' busy part on, the page dropped to one frame a second; bench.py's notes blame a covered window or a sleeping display for that, not checked this time). So **Balanced with sound has no usable number yet**, and Fast has one run.
- **Left, in this order:**
  1. On a quiet machine (`tools/quiet.py <minutes>` waits for one), with `build-24b`: `bench.py` with `bench&quality=balanced` twice and `bench&quality=fast` once.
  2. Edge and Firefox with `BROWSER=msedge` and `BROWSER=firefox`: `bench.py` and `load.py` in each. Playwright's Firefox is installed.
  3. Write the numbers into the ROADMAP and README.
  4. Phase 25.1, the way through the heart. The owner chose the boss, docking, finale and route on 2026-12-25, and said to go on to it after the measurements; the parts are in the ROADMAP. No code is written yet. Stop after 25.1 so the owner can try it.
- **Waiting on the owner:** the Google Form's address and the itch.io page ([playtest/README.md](playtest/README.md)).
- `.mcp.json` has the owner's own uncommitted change (a Blender server). Leave it out of commits.

## Worth knowing

- **The 15 MB download budget is Claude's number;** the owner hasn't confirmed it.
- **Compression stays gzip.** Developers report Brotli builds failing on itch.io, in threads from around 2022; not tested here.
- High stripping can remove code that is only reached by name; `Assets/link.xml` is where to keep it. Walk the browser build with `docs/perf/pad_walk.py` after changing it.

## How to build and test

The owner usually has the Unity editor open on the project, so batch mode can't open it. Work in scratch copies instead and leave the editor alone.

They are in `%TEMP%\claude\s\330006757565\scratchpad`, on the owner's PC only, and Windows may clear them:

- `mirA`, `mirB`: two copies of the project. `build-before`, `build-size` and `build-232` are the browser builds from before 23.1, 23.1 and 23.2.
- `tools/sync.sh mirA`: copy the project's code, scenes and settings into a copy. Run it before every test or build.
- `tools/t.sh <copy> <name> EditMode|PlayMode [Class,Class]`: run tests and print the failures.
- `tools/b.sh <copy> <name> [DiskSizeLTO|RuntimeSpeedLTO]`: release browser build.

If they're gone, make new ones by copying `Assets`, `Packages`, `ProjectSettings` and `Library`. Split the play-mode suite in two and start the halves about 20 s apart. Don't run play-mode tests while a browser build is linking: that has caused false failures.

## The owner's working rules

- One phase at a time: build it, summarise it, then ask before the next.
- Ask when a requirement or a game rule is unclear. Decide visual taste yourself.
- Commit and push after each phase, with Conventional Commits messages and no Claude co-author line. The repo is public, so no secrets.
