# Handoff

For whoever picks this up next, person or Claude. Read this first, then the "Phase 22" and "Phase 23" sections of [ROADMAP.md](ROADMAP.md).
Last updated 2026-12-24, in the middle of Phase 23.3.

## Where it stands

- **Phase 22 is done and pushed.** 22.4 is `eb7f2ef` (the breath in, the goal line, the arrow), 22.5 is `350c93c`.
- **22.5 changed a rule:** spikes swap in resting cells as well as infected ones (the owner's choice). Switching species in a resting cell moved to the mutations control (G, d-pad down).
- **Phases 23.1 and 23.2 are done**: a 12.1 MB download (it was 19.7) and a loading page. Numbers and what was checked are in the ROADMAP.
- **Tests at 23.2:** 288 edit-mode tests pass. 158 of 159 play-mode tests pass; `GamepadMenuTests.APressesWhatTheRingIsOn` is always inconclusive headless because it needs on-screen drawing.
- **Phase 23.3 is in progress.** The code is committed: a Graphics page in the settings with three presets (Fast, Balanced, Sharp: `Core/WebQuality.cs`, `GameSettings.Graphics`), and `&quality=` and `&sound=0` switches in the benchmark. All 290 edit-mode tests passed with the presets in.
- **Two later fixes in 23.3 compile but aren't tested yet:** LB and RB in the settings now put the focus on the page's first control, and `UiStyle.InkSoft` is a solid colour (notes were at 2.96:1 contrast, now 6.85:1 by calculation).
- **Left in 23.3:**
  1. Rebuild (`tools/b.sh mirB b233b`; the last try was stopped because the machine ran low on memory) and save it as `build-233`, which is still the build without the two fixes.
  2. Walk it with `pad_walk.py`; the new steps change the preset with left and right.
  3. Rerun the edit-mode tests, and the play-mode suite in halves.
  4. Time each preset twice and `&quality=balanced&sound=0` twice with `bench.py`, **on a quiet machine** (`tools/quiet.py <minutes>` waits for one). A first set on 2026-12-24 is no use: other programs had the processor at 100%, and the same run gave 20 fps, then 49. On 2026-12-23 the 23.1 build, sound on, averaged 60 to 71 fps, close to the silent numbers from 20.6, so sound may no longer cost much.
  5. Write it into the ROADMAP and README, then ask the owner before 23.4.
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
