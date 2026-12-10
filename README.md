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

## Where the project is (2026-12-10)

The bloodstream and the lungs are playable in grey box (plain shapes, no final art), in the browser and in the editor.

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
| 18 | The lungs infection minigame (in progress: 18.1 the breathing receptors, 18.2 jackpot cells, 18.3 the bacterium's version) | **In progress** |
| 19–24 | Art, sound, final UI, performance, slice release | Planned |
| 25–38 | The other six organs, story and endings, the whole human, more modes, desktop and mobile | Planned |
| 39 | The learning layer: discovery cards, real-or-game tags, bonus questions and the host's healthy habits ([GDD 6.13](docs/GDD.md)) | Planned, last |

**Nothing from Phase 3 on has been properly playtested yet.** Before building much more, play it ([docs/PLAYTEST.md](docs/PLAYTEST.md) has what to try for each phase) and fix what isn't fun.

### What to do next

**1. Phase 16 (playable species) is built, in six parts.** Its "done when" test needs testers: the "Phase 16 check" section of [docs/PLAYTEST.md](docs/PLAYTEST.md). The parts ([docs/ROADMAP.md](docs/ROADMAP.md)):

| Part | What it is | State |
|---|---|---|
| 16.1 | The species system: stats, switching at resting cells (T), the skill (C) and ultimate (V) keys with the charge meter, and the virus's Decoys and Lytic storm | **Built** |
| 16.2 | The shape-shifter (based on flu): its own look; a quick jab (a faster, shorter ram for 1 damage); **Shift** (skill: swap to your next grown spike anywhere, and antibodies lose you for 4 seconds); **New shape** (ultimate: every spike counts as fresh for 20 seconds, so antibodies and T cells don't recognise you or your cells); playable from level 3, 4 plates, 25% faster | **Built** |
| 16.3 | The bacterium (based on *Pseudomonas aeruginosa*): its look, the **tail lash**, the **slime shield**, and planting colonies on walls as its safe rooms (it never gets inside cells); playable from level 5, 6 plates, 15% slower | **Built** |
| 16.4 | Colonies grow (seedling, mound, mat, a size a minute) and a mat buds new ones (up to 12 a zone); each counts like a taken cell towards taking an organ over (a mat like two); neutrophils scrape them and macrophages eat seedlings; **Bloom** grows every colony near you and throws spores that start new ones | **Built** |
| 16.5 | Each species' own mutation branch (the virus keeps Entry; the shape-shifter's Disguise shares the Block and Star spikes with it; the bacterium's Biofilm makes its colonies stronger), and a notebook page for each species | **Built** |
| 16.6 | Check: tests, the playtest notes, the browser build, and the "done when" test (players can say which species they prefer and why) | **Built, waiting on its playtest** |

**2. Playtest Phases 14, 15, 16 and 17, and build Phase 18 (the lungs infection minigame), one part at a time:** 18.1 the breathing receptors (**built**), 18.2 jackpot cells (**built**), 18.3 the bacterium's version (**built**), 18.4 the check (see the Phase 18 section of [docs/ROADMAP.md](docs/ROADMAP.md)). Phase 17 (the lungs boss) is built. Its parts (decided 2026-12-10, see the Phase 17 section of [docs/ROADMAP.md](docs/ROADMAP.md)): 17.1 the arena (**built**), 17.2 the dust keeper itself (**built**), 17.3 its slam and big breath and the arena getting harder (**built**), 17.4 a job for every kit (**built**), 17.5 the check (**done, except the playtest**: the "Phase 17 check" section of [docs/PLAYTEST.md](docs/PLAYTEST.md)). Phase 16's script is the "Phase 16 check" section of [docs/PLAYTEST.md](docs/PLAYTEST.md). Both are built, the tests pass and the browser build runs; what's left is each phase's "done when" test, which needs people. The scripts are the "Phase 14 check" and "Phase 15 check" sections of [docs/PLAYTEST.md](docs/PLAYTEST.md), each with a results table. Watch for one thing in particular: reaching level 5 for the heart gate is tight on paper (142 exp for a full fighting run against 140 needed before Phase 17; the dust keeper now pays 60, so about 183).

**Still open** (decide before building the part that needs it, then write the answer into the docs; see section 13 of [docs/GDD.md](docs/GDD.md)):
- The minimum level for each organ gate after the heart (the heart gate needs level 5)
- The germs' names, and the play order of the organs after the heart

Already decided and in the docs: the heart gate's level (5), the species unlock levels (shape-shifter 3, bacterium 5), the exp from fights, sneaking and chests (GDD 6.11), ultimates that charge by playing, the bacterium being based on *Pseudomonas aeruginosa*, how colonies grow, spread, count towards control and get scraped, what Bloom does, and each species' own mutation branch (GDD 3.3 and 6.7).

### Picking up later (with Claude or anyone else)

Everything needed to carry on is in this repo: this page for the state, [docs/ROADMAP.md](docs/ROADMAP.md) for every part's plan and what was built (the **Built** notes record the exact numbers), [docs/GDD.md](docs/GDD.md) for the design and every decision with its date, and [docs/PLAYTEST.md](docs/PLAYTEST.md) for controls and what to try. To continue with Claude Code, open it in the project folder and say **"continue with Phase 18.4"**.

---

## For the next Claude session (handover, 2026-12-10)

Read this section before writing any code.

### Where things stand

- **Last commit:** `feat: let the bacterium plant faster on the breath in and on golden patches` (Phase 18.3). Everything is pushed.
- **Tests:** 167 edit-mode and 132 play-mode tests, all passing. The browser build (14.1 MB) builds with no errors.
- **Next:** Phase 18.4, the check: run every test, rebuild the browser build and check its console after a new game, and write one playtest script for the whole phase ("Phase 18 check" in PLAYTEST.md) with a results table. Phase 18's "done when" (players try the jackpot cells on purpose) needs players. The Phase 14 to 17 playtests are still to run.

### First steps

1. Read this README, the Phase 16 and 17 sections of [docs/ROADMAP.md](docs/ROADMAP.md), sections 6.12 and 13 of [docs/GDD.md](docs/GDD.md), and the "Phase 16 check" section of [docs/PLAYTEST.md](docs/PLAYTEST.md).
2. Read the Phase 18 section of [docs/ROADMAP.md](docs/ROADMAP.md) and "The lungs minigame" in GDD 6.12 (with its "Decided 2026-12-10 (Phase 18)" answers). Anything they don't settle: ask the owner with the AskUserQuestion tool, 2 to 4 options each, the suggested one first. Write the answers into the GDD.
3. Build one part at a time; after each, stop, summarise, and ask "continue?".

### Phase 17's decisions

Every answer for 17.3 and 17.4 (all the suggested ones) is in GDD 6.12, "Decided 2026-12-10 (17.3)" and "(17.4)"; what was built, with every number, is in the ROADMAP's 17.x **Built** notes.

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
- `Runtime/Progression/MutationTree.cs`: `BranchesFor(species)`, `OwnBranch`, `At(branch, tier)` (Disguise's tiers 0 and 2 are the shared spikes), `BranchFor` and `CostFor`. `Genome.Check` only lets you buy from your species' branches (`Verdict.OtherSpecies`). The Disguise and Biofilm effects are read from `Genome` (`ShiftLostSeconds`, `NewShapeSeconds`, `PlantSeconds`, `GrowthTimeShare`, `ScrapeSeconds`, `BloomRange`, `BloomSpores`).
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
3. Controls and dev keys are in [docs/PLAYTEST.md](docs/PLAYTEST.md). The main ones: **WASD** swim, **E** dock / rest / hold to absorb a food chest, **F** burst, **left click** ram, **Left Shift** dash, **C** skill, **V** ultimate (the shape-shifter: left click is a quick jab, C is Shift, V is New shape; the bacterium: left click is a tail lash, C is Slime shield, V is Bloom, hold E on a wall plants a colony), **T** swap spike (inside a cell) or switch species (resting). Dev keys: **F1** dev readout, **F7** back to your last infected cell, **F8** immune cells on/off, **F9** skip a body stage (**Shift+F9** grows your colonies a size), **F10** start the cough, **F11** +10 genetic material, **Shift+F11** +25 exp.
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
- **Tests:** `Assets/_Project/Tests` (167 edit-mode, 132 play-mode, all passing). Run them in **Window → General → Test Runner**, or headless with Unity closed:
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
