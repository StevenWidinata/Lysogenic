# Handoff

For whoever picks this up next, person or Claude. Read this first, then the "Phase 22" and "Phase 23" sections of [ROADMAP.md](ROADMAP.md).
Last updated 2026-12-23, in the middle of Phase 23.1.

## Where it stands

- **Phase 22 is done and pushed.** 22.4 is `eb7f2ef` (the breath in, the goal line, the arrow), 22.5 is `350c93c`.
- **22.5 changed a rule:** spikes swap in resting cells as well as infected ones (the owner's choice). Switching species in a resting cell moved to the mutations control (G, d-pad down).
- **Tests at 22.5:** 285 edit-mode tests pass. 158 of 159 play-mode tests pass; `GamepadMenuTests.APressesWhatTheRingIsOn` is always inconclusive headless because it needs on-screen drawing.
- **Phase 23.1 is in progress.** Its code is committed (`Assets/_Project/Scripts/Editor/ProjectSetup.cs`), but the framerate hasn't been compared and the test suites haven't been run on it.
- `.mcp.json` has the owner's own uncommitted change (a Blender server). Leave it out of commits.

## Phase 23 plan (not in the ROADMAP yet)

1. **23.1 Smaller, faster code:** release settings, code stripping, a download budget.
2. **23.2 Data and loading screen:** compress meshes, textures and sounds; a loading page in the game's style (`Assets/WebGLTemplates/Lysogenic/index.html` is still plain); stream per zone only if the budget needs it.
3. **23.3 Framerate:** win back the 5 to 8 fps that sound costs, and add tested quality presets to the settings.
4. **23.4 Check:** Chrome, Edge and Firefox, the busiest moments, load time.

## 23.1: what is known

- **Before:** a 19.7 MB download, 11.4 MB of it code and 9.2 MB data.
- **Found:** `ProjectSettings.asset` had `webGLExceptionSupport: 3` (full stack traces), left behind by a dev build, so release builds shipped with it.
- **Done, committed:** `ProjectSetup.ApplyWebReleaseSettings()` runs in every release build. It sets thrown exceptions only, WebAssembly 2023, High managed stripping, no debug symbols and size-optimised code. `ReportDownload()` logs each file's size against a 15 MB budget (Claude's number; the owner hasn't confirmed it). The dev build now restores its setting even if it fails.
- **`DiskSizeLTO` build: 14.4 MB** (code 6.9, data 7.4), 709 s to build. A gamepad walk of it (title, settings, new game, pause, map, notebook, quit) works, with the same two 404s in the console as before. A copy is in the scratchpad as `build-size`.
- **`RuntimeSpeedLTO` build:** still linking in `mirA` when this was written (log: `b231speed.log`).
- **Compression stays gzip.** Developers report Brotli builds failing on itch.io, in threads from around 2022; not tested here.

## 23.1: what is left

1. Read the speed build's size from its log.
2. Compare them with the old build using `docs/perf/bench.py`, one run at a time with the machine otherwise idle.
3. Keep the better one as the default.
4. Run `docs/perf/pad_walk.py` with `pad_walk.json` on it and check the browser console. High stripping can remove code that is only reached by name; `Assets/link.xml` is where to keep it.
5. Run the edit-mode and play-mode tests.
6. Get the new settings into `ProjectSettings/ProjectSettings.asset`. The builds only changed the scratch copies.
7. Write 23.1 and the plan above into the ROADMAP and README, commit, push, then ask the owner before starting 23.2.

## How to build and test

The owner usually has the Unity editor open on the project, so batch mode can't open it. Work in scratch copies instead and leave the editor alone.

They are in `%TEMP%\claude\s\330006757565\scratchpad`, on the owner's PC only, and Windows may clear them:

- `mirA`, `mirB`: two copies of the project. `build-before` is the browser build from before 23.1.
- `tools/sync.sh mirA`: copy the project's code, scenes and settings into a copy. Run it before every test or build.
- `tools/t.sh <copy> <name> EditMode|PlayMode [Class,Class]`: run tests and print the failures.
- `tools/b.sh <copy> <name> [DiskSizeLTO|RuntimeSpeedLTO]`: release browser build.

If they're gone, make new ones by copying `Assets`, `Packages`, `ProjectSettings` and `Library`. Split the play-mode suite in two and start the halves about 20 s apart. Don't run play-mode tests while a browser build is linking: that has caused false failures.

## The owner's working rules

- One phase at a time: build it, summarise it, then ask before the next.
- Ask when a requirement or a game rule is unclear. Decide visual taste yourself.
- Commit and push after each phase, with Conventional Commits messages and no Claude co-author line. The repo is public, so no secrets.
