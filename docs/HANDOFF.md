# Handoff

For whoever picks this up next, person or Claude. Read this first, then the "Phase 22" and "Phase 23" sections of [ROADMAP.md](ROADMAP.md).
Last updated 2026-12-24, at the end of Phase 23.2.

## Where it stands

- **Phase 22 is done and pushed.** 22.4 is `eb7f2ef` (the breath in, the goal line, the arrow), 22.5 is `350c93c`.
- **22.5 changed a rule:** spikes swap in resting cells as well as infected ones (the owner's choice). Switching species in a resting cell moved to the mutations control (G, d-pad down).
- **Phases 23.1 and 23.2 are done**: a 12.1 MB download (it was 19.7) and a loading page. Numbers and what was checked are in the ROADMAP.
- **Tests at 23.2:** 288 edit-mode tests pass. 158 of 159 play-mode tests pass; `GamepadMenuTests.APressesWhatTheRingIsOn` is always inconclusive headless because it needs on-screen drawing.
- **Phase 23.3 is next** (being worked on): quality presets on a Graphics page in the settings (`Core/WebQuality.cs`, `GameSettings.Graphics`), and `&quality=` and `&sound=0` switches in the benchmark.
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
