# Lysogenic

You are a germ. The body you've landed in is huge, alive and doesn't know you're there yet.

Lysogenic is a single-player 3D exploration adventure. You slip into cells, choose whether to hide inside them or burst them open, and spread from organ to organ. Immune cells are out in the world: you can sneak past them or fight them, before the body learns your shape and shuts you down. It's kid- and teen-friendly, curious and a bit mischievous, never gory.

It's built in **Unity 6.6**, browser first, with desktop and mobile versions later.

**New to the project? Read this page top to bottom, then [docs/SETUP.md](docs/SETUP.md).**

---

## How it plays

**The body moves.** The lungs breathe, the heart beats, the stomach floods with acid at mealtimes. Levels shift with that rhythm: gaps open on an inhale, valves swing open on a beat.

**Every infection is a choice.** Once you're inside a cell:
- **Hide** (the lysogenic cycle, where the game gets its name): your DNA sleeps in the cell, safe and silent, but you spread slowly.
- **Burst** (the lytic cycle): the cell explodes into a swarm of copies of you. Send them to infect other cells, or throw them at a macrophage as a decoy. It's fast, and it's loud.

**The body learns you.** Antibodies are made to fit the spike you're using. Keep the same one too long and the whole body hunts it. Mutate and they lose track of you for a while.

**You grow.** Genetic material buys mutations, and every mutation shows on your body. Fights, sneaking and food chests give exp, and levels make you a little stronger. You can play as three species (two viruses and a bacterium, all in grey box for now), each with its own skill and ultimate. A boss in every organ comes later.

The bloodstream is the hub that joins seven organs (lungs, heart, stomach, intestines, liver, kidneys, brain), eight zones in all, each with its own rules. The full design is in [docs/GDD.md](docs/GDD.md).

---

## Where the project is (2026-12-23)

The bloodstream and the lungs are playable in the browser and in the editor. The lungs and bloodstream now have the final look (toon shader, zone lighting, the lungs dressed with Blender-made pieces); every character (the three playable species, the macrophage, neutrophil, T cell and the dust keeper) is now a Blender model; the UI has its style sheet (19.5), so Phase 19, the art direction, is locked. Phase 20, art production, is under way: the bloodstream is dressed with its own Blender kit and the last grey-box world pieces are models (20.1); every mutation is now a Blender part on all three species and the cells' receptor locks are modelled in the spike colours (20.2); the player's body acts out everything it does, by code (20.3a), and pulls faces to match (20.3b); so do the immune cells (20.4); and bursts, alarms, scans, hits, exp and the cough have their effects (20.5); and the browser build holds 60 fps on a laptop's integrated graphics, the cough included (20.6). Phase 20 is done. Phase 21, sound and music, is under way: every sound is synthesised in code (`docs/audio`), and every one-shot and the UI have their sounds, with volume sliders in the pause menu (21.1); the body is heard (21.2); music plays on the host's heartbeat and rises with danger (21.3); every immune cell has its own voice, heard before it's seen (21.4); and the host is heard through their flesh, going about their day (21.5); and you can play by ear, hearing each immune cell before the fog shows it (21.6). Phase 21 is done. Phase 22, UI, onboarding and accessibility, is under way: a settings sheet with remappable keys and buttons, subtitles and captions (an immune cell you can hear but not see is captioned with its side), reduce motion, and a gentle, normal or fierce immune system (22.1); every menu works with a gamepad or the arrow keys, and every prompt names the key or button you'd press now, after any remap (22.2); the HUD keeps to the screen's edges, off the virus, and the title has the airway alive behind it (22.3); a new game opens with the host breathing you in, a goal line always says what to do next (with an arrow along the airways once you're lost), and the hints wait until you need them (22.4).

| Phase | What it is | State |
|---|---|---|
| 1–2 | Design doc, Unity project, browser build | Done |
| 3–9 | Prototype: swimming, crawling, the breathing and beating body, scanning and docking into cells, hide or burst and the swarm, immune cells and the alert meter, the body clock (fever, antibodies, T cells) and spike swapping | Built |
| 10 | Game framework: title screen, zones loaded one at a time, saving, pause menu | Built |
| 11 | The bloodstream hub, with gates to the organs | Built |
| 12 | The lungs: airway tutorial, bronchi with mucus and cilia, breathing air sacs, the cough finale | Built |
| 13 | Progression: genetic material and a 12-mutation tree, mutations shown on the virus and its copies, the notebook (19 pages; 23 now, with the species, the dust keeper and jackpot cells), the whole-body map | Built |
| **14** | **Fighting, health and checkpoints**: shell plates and resting-cell checkpoints, soft lock, spike ram and dash, the neutrophil fight, breaking out of a macrophage, the T cell fight | **Built, waiting on its playtest** |
| **15** | **Exp, levels and food chests**: exp and levels, exp bits from fights, a little exp for sneaking, six food chests, the heart gate's level | **Built, waiting on its playtest** |
| **16** | **Playable species** (built: 16.1 the species system, the skill and ultimate keys, the virus's Decoys and Lytic storm; 16.2 the shape-shifter; 16.3 the bacterium and its colonies; 16.4 colonies that grow, spread, take organs and get scraped, and Bloom; 16.5 each species' own mutation branch and notebook page) | **Built, waiting on its playtest** |
| **17** | **The lungs boss, the dust keeper**: its air sac, the dust keeper and its three stages, its slam and big breath, and a job for every kit (17.1 to 17.5) | **Built, waiting on its playtest** |
| **18** | **The lungs infection minigame**: receptor rings that open on the breath in, three golden jackpot cells, and the bacterium's faster planting and golden patches (18.1 to 18.4) | **Built, waiting on its playtest** |
| **19** | **Art direction lock**: direction and palettes locked (19.1); the toon shader, zone lighting and post-processing (19.2); style frames with the lungs dressed in Blender-made pieces (19.3); the three species and the immune characters modelled (19.4a, 19.4b); the UI style sheet (19.5) | **Done, waiting on the owner's look at the frames** |
| **20** | **Art production** (20.1 the bloodstream dressed and the last grey-box world pieces modelled; 20.2 mutation parts; 20.3 and 20.4 the player and immune cells moving, by code; 20.5 effects; 20.6 the 60 fps check) | **Done** |
| 21–22 | Sound and music; the final UI, onboarding and accessibility | **Done** |
| **23** | **Browser performance** (23.1 smaller, faster code; 23.2 data and loading screen; 23.3 framerate and quality presets; 23.4 the check in three browsers) | **23.1 and 23.2 done; 23.3 and 23.4 written, to be measured** |
| 24 | Slice release and playtest | Planned |
| 25–31 | The other six organs, the story, both endings and New Game+ | Built, waiting on a playtest |
| **32** | **Balance and polish** (32.1 the body answers what you take; 32.2 the three difficulties; 32.3 speed; 32.4 the loading crash) | **Built; the loading crash was never seen here, so its cause isn't known** |
| **33–43** | **The big revision: fighting first** (see below) | **Started: 33.1 to 33.3 and 33.4a built (combos, group fights, elites and ambushes), 42 (tutorial), statues (37), the 3D map (38), the first Esc menu (40)** |
| 44–48 | The whole human, more modes, desktop, mobile and launch | Planned |
| 49 | The learning layer: discovery cards, real-or-game tags, bonus questions and the host's healthy habits ([GDD 6.13](docs/GDD.md)) | Planned, last |

### The big revision (decided 2026-12-31)

The owner's new direction: **a free-roaming fighting game first, and an adventure second.** You chain combos against the immune system, collect 23 real germs and their gear, follow quests, and read facts only when you ask for them. Sneaking, hide or burst and the quiet ending stay as a choice.

- **33** Fighting: your combos, immune cells that fight back with combos, group fights, more enemies and arenas
- **34** Weapons and shields grown from real germ parts
- **35** The parts every germ is built from, and the first four new germs
- **36** Coins, the shop and chests; four more germs
- **37** Open body and teleport statues; four more germs
- **38** A 3D map you can spin, with you on it, and teleporting to statues you've woken
- **39** Story, side and daily quests, characters to talk to, achievements; four more germs
- **40** The Esc menu, character page and accessories
- **41** A short minigame for every cell; the last four germs
- **42** A quiet screen: facts only while you hold Tab, an ultimate bar, and a step-by-step tutorial
- **43** Balance, and a playtest with adventure players and biology students

They're built in this order: the first parts of 33, then 42, 40, 37, 38, 36 and 39, then the rest.

The plan for each is in [docs/ROADMAP.md](docs/ROADMAP.md) (Milestone 5). The decisions and the list of germs are in [docs/GDD.md](docs/GDD.md), section 3.4.

**Nothing from Phase 3 on has been properly playtested yet.** Before building much more, play it ([docs/PLAYTEST.md](docs/PLAYTEST.md) has what to try for each phase) and fix what isn't fun.

### What to do next

**1. Playtest Phases 14 to 18.** All five are built, their tests pass and the browser build runs (rechecked 2026-12-14: a bot run of the browser build gave no console errors). What's left is each phase's "done when" test, which needs people. Each has a script with a results table in [docs/PLAYTEST.md](docs/PLAYTEST.md): "Phase 14 check" (fighting), "Phase 15 check" (exp and levels), "Phase 16 check" (which species players prefer), "Phase 17 check" (beating the dust keeper as each species) and "Phase 18 check" (whether players go after the jackpot cells). Watch one thing in particular: reaching level 5 for the heart gate. On paper a full fighting run now holds about 213 exp against the 140 needed (the dust keeper pays 60, the three jackpots 30).

**2. Look at the UI frames, then Phase 20.** 19.5 gave the UI its style sheet ([docs/art/ui-style.html](docs/art/ui-style.html), code `UiStyle.cs`): menus, notebook and body map as ruled lab paper in plum ink, the HUD as plum plates; the frames are `docs/art/frames/ui-*.png`, and Phase 19's "done when" (one in-engine screenshot that looks like a real game and like nothing else) is the owner's call on [ui-done-when.png](docs/art/frames/ui-done-when.png). 19.4 put every character into the game as Blender models (`docs/art/characters.blend`, `Art/Characters`, `SandboxBuilder.Characters.cs` and `SandboxBuilder.ImmuneCharacters.cs`); see them in [docs/art/frames/characters-line-up.png](docs/art/frames/characters-line-up.png) and [docs/art/frames/immune-line-up.png](docs/art/frames/immune-line-up.png). The art direction was decided on 2026-12-14 (polished toon with real-feeling materials, the mint mascot as it is, art built in code and Blender, no bought packs): see GDD 8 "The locked direction", the palettes there and [docs/art/palette.html](docs/art/palette.html). 19.2 put the toon shader, the zone looks and post-processing into the game; its target picture is [docs/art/lookdev-reference-airway.png](docs/art/lookdev-reference-airway.png) and the look-dev room is `Scenes/LookDev.unity`. 19.3 dressed the lungs with a Blender kit and shot style frames to [docs/art/frames](docs/art/frames) (staged scenes `Scenes/StyleFrame_*.unity`, menu **Lysogenic → Shoot Style Frames**). The parts are in the ROADMAP's Phase 19 section.

**Still open** (decide before building the part that needs it, then write the answer into the docs; see section 13 of [docs/GDD.md](docs/GDD.md)):
- The minimum level for each organ gate after the heart (the heart gate needs level 5)
- The germs' names, and the play order of the organs after the heart

Already decided and in the docs: the heart gate's level (5), the species unlock levels (shape-shifter 3, bacterium 5), the exp from fights, sneaking and chests (GDD 6.11), ultimates that charge by playing, the bacterium being based on *Pseudomonas aeruginosa*, how colonies grow, spread, count towards control and get scraped, what Bloom does, and each species' own mutation branch (GDD 3.3 and 6.7).

### Picking up later (with Claude or anyone else)

Everything needed to carry on is in this repo: this page for the state, [docs/ROADMAP.md](docs/ROADMAP.md) for every part's plan and what was built (the **Built** notes record the exact numbers), [docs/GDD.md](docs/GDD.md) for the design and every decision with its date, and [docs/PLAYTEST.md](docs/PLAYTEST.md) for controls and what to try. To continue with Claude Code, open it in the project folder and say **"continue"**.

---

## For the next Claude session (handover, 2026-12-21)

Read this section before writing any code. If you are a new person (or a new Claude) picking this up, start with [docs/SETUP.md](docs/SETUP.md), including section 6 for Blender.

### Where things stand

- **Phase 33 (fighting) has started, 2026-12-31.** This is the newest note; the ones under it are older.
  - **Built:** your combos with a hit counter and finishers (33.1), immune cells with chains you can break by dodging (33.2), and group fights where they take turns (33.3). To try it, press Shift+F8 for the heart, then Shift+F1 for a macrophage and two neutrophils. Shift+F8 changes your save, so use a private window to keep it.
  - **Built after that, because the owner asked for a clearer game first:** elites and ambushes (33.4a), an ultimate bar and facts only on Tab (42.1), a tutorial you do step by step (42.2), statues you can travel to (37), a 3D map of the organ on M (38) and an Esc menu with every combo and germ in it (40).
  - **Built since (2027-01-01 and 02):** coins, hidden sugar, traders and accessories (36.1), 16-bit menus with one colour for each section (36.2), a mutation tree of its own for each germ (36.3), and a quest page with somebody who needs a favour in every organ (39.1). To try a favour, add `?favour=1` to the address.
  - **Next:** the guards you duel (39.2), then daily quests and achievements (39.3) and the main story as quests (39.4). The order is in [docs/ROADMAP.md](docs/ROADMAP.md), Milestone 5.
- **Phase 31 (story and endings) is done, 2026-12-31.**
  - **Built:** the host's day (31.1), their lines (31.2), the sneeze ending (31.3; Shift+F10 goes straight to it), the hidden ending (31.4; Shift+F12) and New Game+ (31.5). The eight organs are built, the brain last. The download is 14.97 MB of 15 with gzip, so anything new has to make room first (32.3).
  - **Phase 32, balance and polish, is built.** 32.1 is built: fever, antibodies and T cells come after the 2nd, 4th and 6th organ, or by a latest day. 32.2 is built: Gentle, Normal and Fierce also change bosses, finales and the body clock, and you pick one at New game. 32.3 is built: every organ runs 3 to 5 fps faster, and the picture draws a little less while frames are slow. 32.4: the loading crash didn't happen in 30 loads, so its cause isn't known; the loading page now shows the reason if it does. After those comes the big revision, starting with fighting (Phase 33). The owner dropped the 15 MB download limit on 2026-12-31. The plan is in [docs/ROADMAP.md](docs/ROADMAP.md).
  - **Waiting on the owner:** upload `Builds/lysogenic-web-brotli-test.zip` to itch.io as a restricted page and see whether it starts. It's 12.3 MB, and at 20 Mbit/s it starts in 6.8 s against 7.9 s. If it starts there, switch the game to Brotli; until then it stays on gzip. Also listen to the gut, liver, kidney and brain sounds (`docs/audio/listen.html`).
  - **Measured again (32.3):** brain 67 fps, kidneys 64, liver 61, gut 66. The slow numbers from 30.6 (kidneys 44, liver 42) didn't come back; their cause isn't known.
- **Picking this up mid-phase?** Start with [docs/HANDOFF.md](docs/HANDOFF.md): what is done, what is half done, and how to build and test.
- **In progress (2026-12-26): Phase 22.6, clearer first minutes,** from the owner's own playtest ("too ambiguous, I don't know how to play"). Built: 22.6a, a how-to-play sheet after New game and on the pause menu (`Game/HowToPlay.cs`); calmer lining cells (they swing 8 degrees, not 18, and fit within 15, not 11); 22.6b, a guided first minute of five steps (`Game/GuidedStart.cs`); 22.6c, the goal at the top centre with its arrow at each new goal. The antibody warning now says to grow a new spike first when you only have one. Checked on top of phases 25 to 31.3 (2026-12-31): all 478 edit-mode and every play-mode test pass, and the release build (15.0 MB) opens in Edge with no errors. Still to do: the owner trying it. Known problem: the release browser build has crashed twice on the owner's machine while loading (a stack overflow, no names in the release build); the development build (`ProjectSetup.BuildWebGLDev`, `Builds/WebGLDev`) loads fine there. Not yet found.
- **Last commit:** Phase 23.2, smaller sounds and models and a loading page in the game's style: a 12.1 MB download (2026-12-24). Everything committed is pushed.
- **Tests:** at 23.2, 288 edit-mode and 159 play-mode tests; all pass except one menu test that needs on-screen drawing and reports itself inconclusive in a headless run (the browser check covers it). The browser build at 23.2 (12.1 MB) builds with no errors and averages 60 fps or more on Intel UHD graphics in Chrome (measure it with `docs/perf/bench.py`, see the ROADMAP's 20.6 note).
- **Next:** measure 23.3 and 23.4 on a quiet machine (presets, busiest moments, Chrome, Edge and Firefox; the list is in [docs/HANDOFF.md](docs/HANDOFF.md)), then put the game on itch.io for the first playtest ([docs/playtest](docs/playtest/README.md)). The opening lives in `Game/BreathedIn.cs`, the goal line and its arrow in `Game/GoalLine.cs` and `World/RouteMap.cs`; `?lost=5` in the browser build's address makes the arrow show after 5 s. The title's backdrop is its own scene, `Scenes/Title.unity`, rebuilt from **Lysogenic → Rebuild Title Backdrop**. Phase 21 left one thing for Phase 23: with sound on, the browser build runs 5 to 8 fps under 20.6's numbers (see the ROADMAP's 21.6 note). Sounds are made by `docs/audio/make_sounds.py` (run it after changing a sound; `docs/audio/listen.html` plays them all) and played through `Runtime/Audio/Sound.cs`. Phase 20 is done: 20.6 measured the browser build at 60 fps on integrated graphics after three fixes (the browser paces the frames, shaders are compiled under the loading fade, the far focus is off in the browser). The player's and the immune cells' motion and faces are judged in the `motion-*.png` strips in [docs/art/frames](docs/art/frames). The mutation parts are judged in [docs/art/frames/mutations-line-up.png](docs/art/frames/mutations-line-up.png), [mutations-virus-back.png](docs/art/frames/mutations-virus-back.png) and [mutations-locks.png](docs/art/frames/mutations-locks.png). The 19.5 frames are [docs/art/frames/ui-done-when.png](docs/art/frames/ui-done-when.png) and the other `ui-*.png`. Phase 19 is done; every screen draws through `Runtime/Game/UiStyle.cs` (the style sheet is [docs/art/ui-style.html](docs/art/ui-style.html)). Phase 19 was split into 19.1 to 19.5 in [docs/ROADMAP.md](docs/ROADMAP.md); 19.1 (direction, palettes, tools), 19.2 (the `Lysogenic/Toon` shader, `ZoneLook`, per-zone post-processing, the look-dev room) and 19.3 (the lungs dressed with a Blender kit, style frames in `docs/art/frames`) are done. The look lives in `SandboxBuilder.Look.cs` (palettes and material styles by name) and `Art/Shaders/LysogenicToon.shader`. Models are made in Blender 5.3 through the Blender MCP (`mcp-for-blender` 2.5.2, telemetry off) and the Unity MCP; both live in the owner's local `.mcp.json`, which stays uncommitted. The Phase 14 to 18 playtests are still to run.

### First steps (Phase 20, art production)

1. Read this README, sections 4 (story and tone) and 8 (look and sound, with "The locked direction" and the palettes) of [docs/GDD.md](docs/GDD.md), and the Phase 19 section of [docs/ROADMAP.md](docs/ROADMAP.md), especially the **19.2 Built** and **19.3 Built** notes. Look at the frames in [docs/art/frames](docs/art/frames) and the mascot sheet: that is the bar.
2. Phase 20 is art production, split into 20.1 to 20.6 in the ROADMAP (decided with the owner on 2026-12-15: characters move by code only, the target is 60 fps on an ordinary laptop); 20.1 to 20.5 are done, 20.6 is next. UI changes go through `UiStyle.cs` and follow [docs/art/ui-style.html](docs/art/ui-style.html). Ask the owner about anything the docs don't settle (AskUserQuestion, 2 to 4 options, the suggested one first).
3. How the art goes in, so far:
   - **Blender** (through the Blender MCP, setup in [docs/SETUP.md](docs/SETUP.md) section 6) makes the meshes; export FBX with the settings in SETUP.md into `Assets/_Project/Art/<Something>/`. Keep the `.blend` in `docs/art/`.
   - **The builder** places them: `SandboxBuilder*.cs` (see `SandboxBuilder.LungsDressing.cs` `KitPiece` and `SandboxBuilder.LookDev.cs` `Model`). Materials come from `GetMaterial(name, ...)`, styled by name in `SandboxBuilder.Look.cs` (`StyleToon`): soft characters wobble (`SoftMaterials`), tissue takes the zone's colours (`TissueMaterials`, or `_ZoneTissue` = 1).
   - **Characters are Blender models** (19.4): `SandboxBuilder.Characters.cs` builds the player's three species and `SandboxBuilder.ImmuneCharacters.cs` the immune cells; part materials are set by part name (`CharacterMaterial`). The player moves through `Runtime/Movement/PlayerVisual.cs`, with the shape of each move in `MotionMath.cs` (20.3a), and its face is `Runtime/Species/FaceLook.cs` (20.3b: mood mouths are parts named `<species>_Mouth...` in each model, shown one at a time); re-shoot its picture strips with `-testFilter Lysogenic.Tests.MotionStrips` (play mode, no `-nographics`). The other looks that move them are `Runtime/Species/SpeciesLook.cs`, the mutation look and `Runtime/Immune/AgentLook.cs` (20.4: its poses are in `AgentMotion.cs`, its face in `AgentFace.cs`, its arms are the toon shader's `_Reach`). Mutation parts (20.2) are objects inside each species' FBX named `MU_<species>_<mutation id>_<colour>_<n>` (origin where the part meets the body); `MutationLook` finds them by that name and the builder colours them from it. Colliders stay plain spheres and capsules, so the play-mode tests keep passing. In Blender, keep every part at most one level under its parent (the FBX export garbles deeper ones) and bodies smooth-shaded (hard facets split the outline).
   - **Check the look** with **Lysogenic → Rebuild Style Frames** then **Lysogenic → Shoot Style Frames** (writes `docs/art/frames/*.png`), or the look-dev room `Scenes/LookDev.unity` (press 1 or 2 in play mode for the lungs or bloodstream look). The staged scenes are where the new characters should be judged first.
4. Build one part at a time; after each, stop, summarise, and ask "continue?". Commit and push after every part (the rules are below).

### Phase 17's and 18's decisions

Every answer for 17.3 and 17.4 is in GDD 6.12, "Decided 2026-12-10 (17.3)" and "(17.4)"; every answer for Phase 18 is in GDD 6.12 under "The lungs minigame", "Decided 2026-12-10 (Phase 18)". What was built, with every number, is in the ROADMAP's 17.x and 18.x **Built** notes.

### Where the lungs minigame's code lives (Phase 18)

- `Runtime/Infection/InfectionMath.cs`: `InhaleMath` (the 1.5 times bonuses, `Openness` from the breath's flow, `IsOpen`, `CurrentOpenness`) and the `DockingMeter.Step` rates. `Runtime/Infection/BreathRing.cs`: the ring round a lung cell's socket (it makes its own mesh). `HostCell.Breathes`, `Ring` and `IsOpenWide`. `DockingController.Dock` applies the bonus and exposes `OpenWide`; `Dev/InfectionHud.cs` shows it; `Game/TutorialHints.cs` has the "inhale" hint. `SandboxBuilder.HostCellObject` takes a ring material; the lungs builder gives every lung cell one.
- 18.2: `JackpotMath` and `JackpotLock` (in `InfectionMath.cs`); `HostCell.IsJackpot`, `MakeJackpot`, `RingsLit`, `RingProgress` (a jackpot refuses `InfectBySwarm`, and `Zone` and `HostCell.InfectedCount` skip jackpots); `DockingController` uses a `JackpotLock` for a jackpot (`IsJackpotDock`, `RingsLit`, `RingsWentOut`); `BreathRing.Configure(index, size)` for a jackpot's three rings; `GameSession.OnCellTaken` pays a jackpot and fills `NotebookCatalog.JackpotPage`; the "jackpot" hint. The lungs builder places the three (`HostCellObject` with a gold body material).
- 18.3: `Runtime/World/GoldenPatch.cs` (`At`, `Use`, `SetUsed`, the `Used` event); `IRingHolder` (a jackpot cell or a patch, read by `BreathRing`); `DockingController.Colonies.cs` plants 1.5 times as fast while `WallsOpen()` and uses a `JackpotLock` on a patch (`IsGoldenPlanting`, `PlantRingsLit`, `PlantOpenWide`); `Colony.Golden`; `ImmuneTarget.Unnoticed`; `GameSession` pays a golden colony like a jackpot and saves used patches (`GameState.goldenPatches`). The lungs builder places the patches (`GoldenPatchObject`).
- Tests: `Tests/EditMode/InhaleDockTests.cs`, `Tests/PlayMode/LungsBreathTests.cs`, `JackpotTests.cs`, `BacteriumLungsTests.cs`. Tests can open or shut the rings with `BodyRhythm.SetBreathOverride(fullness, flow)` (flow 1 in, -1 out).

### Where the lungs boss's code lives

- `Editor/SandboxBuilder.Arena.cs`: the dust keeper's air sac (17.1): its neck off the right air sacs, its seven breathing lobes and where its six cells sit. `SandboxBuilder.Lungs.cs` places the cells and moves the macrophage in. The scenes are rebuilt by code: **Lysogenic → Rebuild Game Scenes**, never by hand.
- `Runtime/Immune/DustKeeper.cs` (17.2): the boss, an `ImmuneAgent`. `Current`, `Stage`, `IsBeaten`, `InArena`, `PlayerInArena`, `Weaken(amount)` (for 17.4; never lands the last blow), `ConfigureLunge` (tests), and the `StageReached` and `Healed` events. Its attack is warn, lunge, stall (`Mode.Windup`, `Lunge`, `Stall`); `WeakSpotOpen` is the glowing nucleus, once a stall. `ImmuneAgent` gained `OnlyWeakSpotHurts`, `KnockShare`, `StunShare` and `SetHealth` for it. `DustKeeperMath.cs` holds its numbers (18 health, 3 stages, `HealTo`, `SneakDamage`, the reward).
- `SandboxBuilder.BuildImmuneCells` makes the dust keeper when the layout has `BossArena` set. `GameSession.OnAgentPopped` pays its material and page and saves `bossesBeaten`; `ApplyZone` hides a beaten boss. `LungsCough.WaitingForBoss` holds the cough. `Dev/BossHud.cs` is the prototype bar.
- 17.3: `DustKeeperMath` has the move order (`Move`, `MoveFor`), the slam (`SlamWarn`, `RingTime`, `RingBand`, `SlamPlates`, `RingFront`, `InRing`), the big breath (`BreathTime`, `BreathWarn`, `BreathWaitMax`, `BreathPull`) and the arena (`BreathSpeed`, `MucusFor`). `DustKeeper` picks its move in `StartWarning`; the slam and the breath run in `Mode.Lunge` (`IsSlamming`, `IsBreathing`, `CurrentMove`, `Pull`) and end in `Mode.Stall`. It is an `IFlowSource` (the breath's pull); its `LateUpdate` sets the faster breathing (`BodyRhythm.SetModifier`) and shows the mucus. `Runtime/World/ShockRing.cs` is the ring (it draws itself as a band mesh, hits crawlers through `ImmuneTarget.Strike` and shrinks colonies with `Colony.ScrapeDown`). `MucusPatch.ConfigureFixed` pins a blob to a wall. `SandboxBuilder.Arena.cs` builds the ring and four mucus blobs (inactive) and `WireDustKeeper` hands them to it. `ImmuneAgent.LookSwell` lets it swell; `AgentLook` only draws a lunge line when `AttackLength > 0`. Test hooks: `DustKeeper.SetNextAttack`, `CrawlController.Grip`, `BodyRhythm.BreathRateTarget`.
- 17.4: `DustKeeperMath` has `SneakCap`, `CanSneak`, `SwarmHits`, `SwarmWindow` and `InSwarmWindow`. `DustKeeper` listens to `HostCell.Taken` and `Colony.Planted` (`Sneak`, `Sneaks`, `HuntingYou`), takes copy hits itself (`ImmuneAgent.TakeCopyHit`, which `SwarmController` calls before ramming), stalls on a swarm or a bloom (`OpenStall`, `BloomNear`, which `SpeciesAbilities.Bloom` calls) and keeps New shape working (`KeepFooled`, `FooledByShape`, reading `Disguise.AllFresh`). Its events `Sneaked`, `Opened` and `LostYou` feed the notes on `BossHud`.
- Tests: `Tests/PlayMode/DustKeeperArenaTests.cs`, `DustKeeperFightTests.cs`, `DustKeeperKitTests.cs`, `DustKeeperBeatenTests.cs` (17.5: each species beats it in the real lungs), `Tests/EditMode/DustKeeperMathTests.cs`. Play-mode tests about the cough pop the dust keeper first (`CoughTests.NewGame`).

### Where the bacterium's code lives

- `Runtime/World/Colony.cs`: a colony on a wall. It holds `All`, `Last` (where the bacterium respawns) and the `Planted`, `Spread`, `Resized` and `Lost` events. It has `Create(point, normal, material, origin, saveKey, size, growth)`, `RoomFor` (6 m spacing), `Nearest`, `FindSpot` (free crawlable wall nearby), `PointsIn(zone)`, and the `Door`, `Inside` and `ExitPoint` points. It grows in `Advance` (its Update), buds with `Bud`, and is scraped with `Claim`, `Release`, `ScrapeDown` and `Remove`. It is grey box: 5 sphere lumps, scaled by size.
- `Runtime/World/ColonyMath.cs`: every colony number (growth, budding, the zone cap, control points, scrape times and sight, Bloom). `ColonySpore.cs`: the blob that flies to a new spot.
- `Runtime/Infection/Zone.cs`: `InfectedShare` adds colony points to cells taken. `ImmuneAgent` has the shared scraping (`SpotColony`, `BeginScrape`, `ScrapeStep`, `TryEatSeedling`, `Mode.Scrape`); `Neutrophil` scrapes on patrol and `Macrophage` eats seedlings.
- `Runtime/Infection/DockingController.Colonies.cs`: a partial of `DockingController`. It handles planting (hold E for 2 s while crawling) and slipping into and out of a colony (`EnterColony` and `LeaveColony`). It has the prompts, and test hooks (`StartPlanting` and `KeepPlanting`).
- `Runtime/Game/GameSession.cs` and `GameState.cs`: they save colonies per zone (`colonies` with each one's size and growth, `nextColony`, `lastColony`). `OnColonyPlanted` pays 2 exp and 1 genetic material; buds and spores (`OnColonySpread`) pay nothing; `OnColonyLost` forgets one. `ApplyZone` grows saved colonies back at their size. `ColonyPoints(zone)` feeds the body map.
- `Runtime/Progression/MutationTree.cs` (rewritten in 36.3): `MutationTree.For(germ)` is a `GermTree` of 16 `TreeNode`s, each with a place, and any one of `Needs` opens it. `Mutation.Own` is the only germ a power works for. `Genome.Check` only lets you buy from your germ's tree (`Verdict.OtherSpecies`), `Genome.Works` asks whether it's grown and works for you, and every effect is read from `Genome`. `Combat/MutationPowers.cs` does the ones that take time.
- `Runtime/Game/FavourBook.cs`: every favour and every line the neighbours say, in one place (39.1). To change a joke, a count or a reward, change it there. `Favours.cs` holds the rules and the save, `FavourRunner.cs` plays a step out in the organ you're in, `Neighbour.cs` is who you talk to (`Talker.cs` is what it shares with the trader), and `Species/NeighbourShapes.cs` builds their bodies and the lost things.
- `Runtime/Infection/NotebookCatalog.cs`: the species pages (`NotebookFind.Unlock`, `UnlockedBy(level)`); `GameSession` fills them on level-up and on load.
- `Runtime/Species/SpeciesAbilities.cs`:
  - Its `SlimeShield()` is the bacterium's skill.
  - `Bloom()` is the bacterium's ultimate (it fires `Bloomed`, or `Refused` with no colony in range).
  - A planted colony adds ultimate charge.
- `Runtime/Immune/ImmuneTarget.cs` covers:
  - the slime shield (`RaiseShield`, `ShieldUp`, `Blocked`);
  - `ShownShape`: the bacterium shows `ReceptorShape.Coat`, which antibodies learn;
  - respawning at `Colony.Last`.
- `Runtime/Combat/SpikeRam.cs` and `CombatMath.cs`: the tail lash (`Lash`, `InArc`, `ShieldBlocks`).
- `Runtime/Species/SpeciesLook.cs`: each species' grey-box look (the rod, the flagellum, the slime disc).
- `PlayerSpecies.BuildsColonies` is the switch for everything the bacterium does differently.
- Tests: `Tests/EditMode/BacteriumTests.cs`, `ColonyGrowthTests.cs`, `SpeciesBranchTests.cs`, and `Tests/PlayMode/BacteriumKitTests.cs`, `ColonyLifeTests.cs`.

### The owner's working rules

- **Ask instead of assuming** about anything unclear: features, scope, numbers, behaviour. Use the AskUserQuestion tool, give 2 to 4 options and mark the one you recommend. Grey-box look and HUD wording are yours to decide.
- **One part at a time.** Build it, check it, stop, summarise, ask "continue?".
- **Commit and push after every part,** with Conventional Commits and a short lowercase summary (`feat: add ...`). **No `Co-Authored-By: Claude` line and no "Generated with Claude Code" line,** in commits or PRs.
- The repo is public: never commit secrets. The owner's local `.mcp.json` change stays uncommitted.
- The owner is a beginner. Explain in plain words, and say how to try each new thing in the game.

### Checklist at the end of each part

1. Run the edit-mode tests headless (commands below). This also compiles everything.
2. Run `-executeMethod Lysogenic.EditorTools.SandboxBuilder.BuildAndExport`. It rebuilds the scenes and the browser build in about 4 to 7 minutes, and its log should say `[Lysogenic] WebGL build Succeeded`. Run it in the background.
3. Run the play-mode tests headless. To run one class, add `-testFilter "Lysogenic.Tests.ClassName"`.
4. Open the browser build, start a new game and check the console has no errors. A local Playwright script works for this.
5. Update ROADMAP (the part's **Built** note), PLAYTEST (a "what to try" section and controls), GDD (decisions with dates) and this README (states, the next part, test counts).
6. Revert `Greybox_Sac.mat` and `Greybox_GateLocked.mat` with `git checkout`, and delete any `Assets/InitTestScene*.unity`. Then commit and push.
7. The owner plays at http://localhost:8000 (`python -m http.server 8000 --directory Builds/WebGL`). After a rebuild they need Ctrl+F5.
8. For art parts: re-shoot the style frames (**Lysogenic → Shoot Style Frames**) and look at them before calling the part done.

### Gotchas

- **Unity must be closed** for the headless commands. The exe is `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe`.
- **A rebuild sometimes rewrites `Greybox_Sac.mat` or `Greybox_GateLocked.mat`** with tiny number changes. They mean nothing: put them back with `git checkout`.
- **Play-mode tests that build their own test room must not call `SceneReset.ToEmpty()` in their teardown.** If such a test runs first in a filtered run, it unloads the test runner's own scene and Unity hangs with no error. Only reset after tests that load the real `Game` scene (see `VirusKitTests`).
- **A Unity run that was killed can leave `Assets/InitTestScene*.unity` files behind.** Delete them, don't commit them.
- **The browser build strips engine classes nothing in the scenes uses.** `GameObject.CreatePrimitive` adds a collider. A primitive made in code (a cylinder, capsule or cube) needs its collider class kept in `Assets/link.xml`, or the browser console fills with "class doesn't exist" errors. Check the console after a new game, not only on the title screen.
- **Levels add to every basic attack.** At level 5 the lash does 2 damage, not 1 (`LevelMath.Ram`). Tests should compute the damage, not hard-code it.
- **Some files have CRLF line endings,** for example `MutationScreen.cs` and `AntibodyCloud.cs`. A script that searches for multi-line text with `\n` won't match them.
- **Scenes are generated by code** (`Scripts/Editor/SandboxBuilder*.cs`). To change a level or the player rig, change the builder. Never hand-edit the `.unity` files.
Ideas that aren't decided yet live in [docs/IDEAS.md](docs/IDEAS.md).

---

## Getting it running

1. Follow [docs/SETUP.md](docs/SETUP.md): Unity Hub, **Unity 6.6 (6000.6.12f1)** with Web Build Support, then `git lfs install` and clone.
2. Open the project, open `Assets/_Project/Scenes/Boot.unity` and press **Play**. New game starts in the lungs.
3. Controls and dev keys are in [docs/PLAYTEST.md](docs/PLAYTEST.md). The main ones: **WASD** swim, **E** dock / rest / hold to absorb a food chest, **F** burst, **left click** ram, **Left Shift** dash, **C** skill, **V** ultimate (the shape-shifter: left click is a quick jab, C is Shift, V is New shape; the bacterium: left click is a tail lash, C is Slime shield, V is Bloom, hold E on a wall plants a colony), **T** swap spike (inside a cell or resting), **G** mutations (inside a cell) or switch species (resting). Dev keys: **F1** dev readout, **F7** back to your last infected cell, **F8** immune cells on/off, **F9** skip a body stage (**Shift+F9** grows your colonies a size), **F10** start the cough, **F11** +10 genetic material, **Shift+F11** +25 exp.
4. To play in a browser: **Lysogenic → Build WebGL**, then `python -m http.server 8000 --directory Builds/WebGL` and open http://localhost:8000.

To push changes you need write access to the GitHub repo: ask the owner to add you as a collaborator.

---

## How the project is put together

- **Code:** `Assets/_Project/Scripts/Runtime`, one folder per system:
  - `Movement`: swimming and crawling.
  - `Body`: breathing and the heartbeat.
  - `Infection`: cells, scanning, docking (and absorbing food chests), the swarm and the notebook.
  - `Immune`: immune cells, the alert, the body clock and antibodies.
  - `Combat`: shell plates, the soft lock, the spike ram, the dash, slow motion and breaking free.
  - `Progression`: genetic material, mutations and the mutation look, exp and levels, sneaking exp, and the species catalogue.
  - `Species`: your species' skill and ultimate, and switching species.
  - `World`: tubes, currents, mucus, cilia, gates (and what they need), food chests and the cough blast.
  - `Game`: session, saving, menus, hints, the mutation screen, notebook and body map.
  - `Dev`: prototype HUDs and dev keys.
- **Scenes are generated by code.** `Assets/_Project/Scripts/Editor/SandboxBuilder*.cs` builds every scene (`Game`, `Zone_Lungs`, `Zone_Bloodstream`, `Sandbox`). To change a level, change the builder and run **Lysogenic → Rebuild Game Scenes**. Don't hand-edit those scenes: the next rebuild overwrites them.
- **Tuning data:** `Assets/_Project/Data` (swim and crawl feel, cell types). [docs/PLAYTEST.md](docs/PLAYTEST.md) lists what each number does.
- **Tests:** `Assets/_Project/Tests` (237 edit-mode, 144 play-mode, all passing). Run them in **Window → General → Test Runner**, or headless with Unity closed:
  ```
  "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults edit.xml
  "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults play.xml
  ```
- **UI is placeholder** (Unity IMGUI, paper-and-ink style). The real UI comes in Phase 22.

---

## How we work

- **One phase at a time.** Every phase has a goal and a "done when" test you can play. Big phases are split into parts (13.1, 13.2...). Finish one, check it, then start the next.
- **Grey box first.** Plain shapes until a mechanic is fun. Art comes in Phase 19.
- **Ask before deciding design.** If the roadmap or design doc doesn't say how something should work, agree on it first, then write the answer into the docs.
- **Keep the browser build working.** Build WebGL at the end of each phase and check it loads with no console errors.
- **Add tests** for each new system (pure maths as edit-mode tests, flows in the real lungs as play-mode tests), and keep all of them passing.
- **Update the docs with the code:** the phase's state in [docs/ROADMAP.md](docs/ROADMAP.md), a "what to try" section in [docs/PLAYTEST.md](docs/PLAYTEST.md), and [docs/GDD.md](docs/GDD.md) when the design changes.
- **Commits** use Conventional Commits with a short lowercase summary: `feat: add ...` for new things, `fix: ...` for bug fixes, `refactor: ...` for restructuring, and `docs:`, `test:` or `chore:` when they fit better. Commit and push to GitHub at the end of every part (16.1, 16.2...), not only every phase. Never commit secrets.

## Docs

- [docs/GDD.md](docs/GDD.md): the design (version 3)
- [docs/ROADMAP.md](docs/ROADMAP.md): every phase, with goals and "done when" tests
- [docs/PLAYTEST.md](docs/PLAYTEST.md): controls, dev keys, what to try in each phase, tuning
- [docs/SETUP.md](docs/SETUP.md): installing Unity and getting the project
- [docs/IDEAS.md](docs/IDEAS.md): ideas that aren't decided yet
