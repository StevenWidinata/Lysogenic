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

**You grow.** Genetic material buys mutations, and every mutation shows on your body. Coming next: fighting, exp and levels, food chests, three playable species (two viruses and a bacterium), and a boss in every organ.

The bloodstream is the hub that joins seven organs (lungs, heart, stomach, intestines, liver, kidneys, brain), eight zones in all, each with its own rules. The full design is in [docs/GDD.md](docs/GDD.md).

---

## Where the project is (2026-12-09)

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
| **16** | **Playable species** (built: 16.1 the species system, the skill and ultimate keys, the virus's Decoys and Lytic storm) | **In progress** |
| 17–18 | The lungs boss; the lungs infection minigame | Planned |
| 19–24 | Art, sound, final UI, performance, slice release | Planned |
| 25–38 | The other six organs, story and endings, the whole human, more modes, desktop and mobile | Planned |
| 39 | The learning layer: discovery cards, real-or-game tags, bonus questions and the host's healthy habits ([GDD 6.13](docs/GDD.md)) | Planned, last |

**Nothing from Phase 3 on has been properly playtested yet.** Before building much more, play it ([docs/PLAYTEST.md](docs/PLAYTEST.md) has what to try for each phase) and fix what isn't fun.

### What to do next

**Play the Phase 14 check.** All of Phase 14 (fighting, health and checkpoints) is built, the tests pass and the browser build runs. What's left is its "done when" test, which needs people: a fight with a neutrophil feels fair and readable, and a player can still finish the lungs without fighting. The script is the "Phase 14 check" section of [docs/PLAYTEST.md](docs/PLAYTEST.md), with a table to write the results in.

**Then play the Phase 15 check.** All of Phase 15 (exp, levels and food chests) is built, the tests pass and the browser build runs. Its "done when" test needs people: a player who fights and explores reaches the heart gate's level (5), and one who only sneaks can see what they're missing. On paper it's tight (142 exp for a full fighting run against 140 needed), so the script asks for levels at set moments. It's the "Phase 15 check" section of [docs/PLAYTEST.md](docs/PLAYTEST.md), with a results table. **Phase 16: playable species** is under way: 16.1 (the species system, switching at resting cells, the skill and ultimate keys, the virus's Decoys and Lytic storm) is built; next is 16.2, the shape-shifter. The parts are listed in [docs/ROADMAP.md](docs/ROADMAP.md).

These are still open and need deciding before or during Phases 15–16 (see section 13 of the design doc):
- The minimum level for each organ gate after the heart (the heart gate needs level 5), and the levels that unlock each species
- How much exp sneaking and sugar chests give, and how much material a fat chest gives (fights are decided: GDD 6.11)
- The second virus and the bacterium: which real germs they're based on and their look (their kits are decided, GDD 3.3)
- The play order of the organs after the heart

Ideas that aren't decided yet live in [docs/IDEAS.md](docs/IDEAS.md).

---

## Getting it running

1. Follow [docs/SETUP.md](docs/SETUP.md): Unity Hub, **Unity 6.6 (6000.6.12f1)** with Web Build Support, then `git lfs install` and clone.
2. Open the project, open `Assets/_Project/Scenes/Boot.unity` and press **Play**. New game starts in the lungs.
3. Controls and dev keys are in [docs/PLAYTEST.md](docs/PLAYTEST.md). Handy ones: **F1** dev readout, **F7** back to your last infected cell, **F8** immune cells on/off, **F9** skip a body stage, **F10** start the cough, **F11** +10 genetic material, **Shift+F11** +25 exp.
4. To play in a browser: **Lysogenic → Build WebGL**, then `python -m http.server 8000 --directory Builds/WebGL` and open http://localhost:8000.

To push changes you need write access to the GitHub repo: ask the owner to add you as a collaborator.

---

## How the project is put together

- **Code:** `Assets/_Project/Scripts/Runtime`, one folder per system:
  - `Movement`: swimming and crawling.
  - `Body`: breathing and the heartbeat.
  - `Infection`: cells, scanning, docking, the swarm and the notebook.
  - `Immune`: immune cells, the alert, the body clock and antibodies.
  - `Progression`: genetic material, mutations and the mutation look.
  - `World`: tubes, currents, mucus, cilia, gates and the cough blast.
  - `Game`: session, saving, menus, hints, the mutation screen, notebook and body map.
  - `Dev`: prototype HUDs and dev keys.
- **Scenes are generated by code.** `Assets/_Project/Scripts/Editor/SandboxBuilder*.cs` builds every scene (`Game`, `Zone_Lungs`, `Zone_Bloodstream`, `Sandbox`). To change a level, change the builder and run **Lysogenic → Rebuild Game Scenes**. Don't hand-edit those scenes: the next rebuild overwrites them.
- **Tuning data:** `Assets/_Project/Data` (swim and crawl feel, cell types). [docs/PLAYTEST.md](docs/PLAYTEST.md) lists what each number does.
- **Tests:** `Assets/_Project/Tests` (114 edit-mode, 76 play-mode, all passing). Run them in **Window → General → Test Runner**, or headless with Unity closed:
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
- **Commits** use only three prefixes, with a short lowercase summary: `feat: add ...` (new things, including design and docs), `fix: ...` and `refactor: ...`. Commit and push at the end of each phase. Never commit secrets.

## Docs

- [docs/GDD.md](docs/GDD.md): the design (version 3)
- [docs/ROADMAP.md](docs/ROADMAP.md): every phase, with goals and "done when" tests
- [docs/PLAYTEST.md](docs/PLAYTEST.md): controls, dev keys, what to try in each phase, tuning
- [docs/SETUP.md](docs/SETUP.md): installing Unity and getting the project
- [docs/IDEAS.md](docs/IDEAS.md): ideas that aren't decided yet
