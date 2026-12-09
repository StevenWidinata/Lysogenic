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

**You grow.** Genetic material buys mutations, and every mutation shows on your body. Fights, sneaking and food chests give exp, and levels make you a little stronger. Three playable species are on the way (two viruses and a bacterium), each with its own skill and ultimate, and later a boss in every organ.

The bloodstream is the hub that joins seven organs (lungs, heart, stomach, intestines, liver, kidneys, brain), eight zones in all, each with its own rules. The full design is in [docs/GDD.md](docs/GDD.md).

---

## Where the project is (2026-12-10)

The bloodstream and the lungs are playable in grey box (plain shapes, no final art), in the browser and in the editor.

| Phase | What it is | State |
|---|---|---|
| 1–2 | Design doc, Unity project, browser build | Done |
| 3–9 | Prototype: swimming, crawling, the breathing and beating body, scanning and docking into cells, hide or burst and the swarm, immune cells and the alert meter, the body clock (fever, antibodies, T cells) and spike swapping | Built |
| 10 | Game framework: title screen, zones loaded one at a time, saving, pause menu | Built |
| 11 | The bloodstream hub, with gates to the organs | Built |
| 12 | The lungs: airway tutorial, bronchi with mucus and cilia, breathing air sacs, the cough finale | Built |
| 13 | Progression: genetic material and a 12-mutation tree, mutations shown on the virus and its copies, the notebook (19 pages), the whole-body map | Built |
| **14** | **Fighting, health and checkpoints**: shell plates and resting-cell checkpoints, soft lock, spike ram and dash, the neutrophil fight, breaking out of a macrophage, the T cell fight | **Built, waiting on its playtest** |
| **15** | **Exp, levels and food chests**: exp and levels, exp bits from fights, a little exp for sneaking, six food chests, the heart gate's level | **Built, waiting on its playtest** |
| **16** | **Playable species** (built: 16.1 the species system, the skill and ultimate keys, the virus's Decoys and Lytic storm; 16.2 the shape-shifter; 16.3 the bacterium and its colonies) | **In progress** |
| 17–18 | The lungs boss; the lungs infection minigame | Planned |
| 19–24 | Art, sound, final UI, performance, slice release | Planned |
| 25–38 | The other six organs, story and endings, the whole human, more modes, desktop and mobile | Planned |
| 39 | The learning layer: discovery cards, real-or-game tags, bonus questions and the host's healthy habits ([GDD 6.13](docs/GDD.md)) | Planned, last |

**Nothing from Phase 3 on has been properly playtested yet.** Before building much more, play it ([docs/PLAYTEST.md](docs/PLAYTEST.md) has what to try for each phase) and fix what isn't fun.

### What to do next

**1. Build the rest of Phase 16 (playable species), one part at a time.** It's split into six parts ([docs/ROADMAP.md](docs/ROADMAP.md)):

| Part | What it is | State |
|---|---|---|
| 16.1 | The species system: stats, switching at resting cells (T), the skill (C) and ultimate (V) keys with the charge meter, and the virus's Decoys and Lytic storm | **Built** |
| 16.2 | The shape-shifter (based on flu): its own look; a quick jab (a faster, shorter ram for 1 damage); **Shift** (skill: swap to your next grown spike anywhere, and antibodies lose you for 4 seconds); **New shape** (ultimate: every spike counts as fresh for 20 seconds, so antibodies and T cells don't recognise you or your cells); playable from level 3, 4 plates, 25% faster | **Built** |
| 16.3 | The bacterium (based on *Pseudomonas aeruginosa*): its look, the **tail lash**, the **slime shield**, and planting colonies on walls as its safe rooms (it never gets inside cells); playable from level 5, 6 plates, 15% slower | **Built** |
| 16.4 | Colonies that grow and spread, count towards taking an organ over and can be scraped off by immune cells; the **Bloom** ultimate | **Next** |
| 16.5 | Each species' own mutation branch (the virus keeps Entry), and a notebook page for each species | Planned |
| 16.6 | Check: tests, the playtest notes, the browser build, and the "done when" test (players can say which species they prefer and why) | Planned |

**2. Playtest Phases 14 and 15.** Both are built, the tests pass and the browser build runs; what's left is each phase's "done when" test, which needs people. The scripts are the "Phase 14 check" and "Phase 15 check" sections of [docs/PLAYTEST.md](docs/PLAYTEST.md), each with a results table. Watch for one thing in particular: reaching level 5 for the heart gate is tight on paper (142 exp for a full fighting run against 140 needed).

**Still open** (decide before building the part that needs it, then write the answer into the docs; see section 13 of [docs/GDD.md](docs/GDD.md)):
- How colonies count towards taking an organ over (needed for 16.4)
- The contents of each species' own mutation branch (needed for 16.5)
- The minimum level for each organ gate after the heart (the heart gate needs level 5)
- The germs' names, and the play order of the organs after the heart

Already decided and in the docs: the heart gate's level (5), the species unlock levels (shape-shifter 3, bacterium 5), the exp from fights, sneaking and chests (GDD 6.11), ultimates that charge by playing, and the bacterium being based on *Pseudomonas aeruginosa* (GDD 3.3).

### Picking up later (with Claude or anyone else)

Everything needed to carry on is in this repo: this page for the state, [docs/ROADMAP.md](docs/ROADMAP.md) for every part's plan and what was built (the **Built** notes record the exact numbers), [docs/GDD.md](docs/GDD.md) for the design and every decision with its date, and [docs/PLAYTEST.md](docs/PLAYTEST.md) for controls and what to try. To continue with Claude Code, open it in the project folder and say **"continue with Phase 16.4"**; it should read those docs first.

Things worth knowing before you build:
- **Unity can run headless** with the editor closed (commands below). A full rebuild of the scenes plus the browser build is `-executeMethod Lysogenic.EditorTools.SandboxBuilder.BuildAndExport` and takes 4 to 7 minutes.
- **A rebuild sometimes rewrites `Greybox_Sac.mat` or `Greybox_GateLocked.mat`** with tiny number changes. They mean nothing: put them back with `git checkout` before committing.
- **Play-mode tests that build their own test room must not call `SceneReset.ToEmpty()` in their teardown.** If such a test runs first in a filtered run, it unloads the test runner's own scene and Unity hangs with no error. Only reset after tests that load the real `Game` scene (see `VirusKitTests`).
- **A Unity run that was killed can leave `Assets/InitTestScene*.unity` files behind.** Delete them, don't commit them.
- **The browser build strips engine classes nothing in the scenes uses.** `GameObject.CreatePrimitive` adds a collider, so a new primitive made in code (a cylinder, capsule or cube) needs its collider class kept in `Assets/link.xml`, or the browser console fills with "class doesn't exist" errors. Check the console after a new game, not only on the title screen.

Ideas that aren't decided yet live in [docs/IDEAS.md](docs/IDEAS.md).

---

## Getting it running

1. Follow [docs/SETUP.md](docs/SETUP.md): Unity Hub, **Unity 6.6 (6000.6.12f1)** with Web Build Support, then `git lfs install` and clone.
2. Open the project, open `Assets/_Project/Scenes/Boot.unity` and press **Play**. New game starts in the lungs.
3. Controls and dev keys are in [docs/PLAYTEST.md](docs/PLAYTEST.md). The main ones: **WASD** swim, **E** dock / rest / hold to absorb a food chest, **F** burst, **left click** ram, **Left Shift** dash, **C** skill, **V** ultimate (the shape-shifter: left click is a quick jab, C is Shift, V is New shape; the bacterium: left click is a tail lash, C is Slime shield, hold E on a wall plants a colony), **T** swap spike (inside a cell) or switch species (resting). Dev keys: **F1** dev readout, **F7** back to your last infected cell, **F8** immune cells on/off, **F9** skip a body stage, **F10** start the cough, **F11** +10 genetic material, **Shift+F11** +25 exp.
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
- **Tests:** `Assets/_Project/Tests` (135 edit-mode, 94 play-mode, all passing). Run them in **Window → General → Test Runner**, or headless with Unity closed:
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
