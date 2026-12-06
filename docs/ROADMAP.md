# Lysogenic: Roadmap

The plan for building Lysogenic, one phase at a time. Each phase ends with a commit, a short summary, and a check-in before the next one starts.

**Rules for every phase**
- **Grey box first.** Mechanics are built with plain shapes and tested until they're fun. Art only comes once the fun is proven.
- **Every phase has a "done when" test you can play.** If the test fails, the phase isn't done.
- **The browser build has to keep working.** A WebGL build is checked at the end of every phase from Phase 2 on, so platform problems turn up early.
- **Cut, don't pile on.** If a mechanic isn't fun after one round of fixes, it gets simplified or removed, and the design doc is updated.

Design reference: [GDD.md](GDD.md)

---

## Milestone 0: Foundation

### Phase 1: Design doc (done)
- **Goal:** lock the concept.
- **Delivers:** `docs/GDD.md`, this roadmap and the README.
- **Done when:** the game can be explained in one sentence and every feature maps to a pillar.

### Phase 2: Unity setup (done)
- **Goal:** a clean project that builds for the browser.
- **Delivers:**
  - Unity 6.6 (6000.6.12f1) project with the URP template, Force Text serialization and Git LFS active
  - Folder layout under `Assets/_Project/` (Scripts, Prefabs, Scenes, Art, Audio, Data, Settings)
  - Input System package, with an action map for movement, camera, scan, dock, burst and swarm
  - Assembly definitions so code compiles fast as the project grows
  - An empty `Boot` scene that loads a `Sandbox` scene
  - WebGL build settings (compression, memory size, a loading template)
- **Done when:** the sandbox scene opens in a browser from a local WebGL build.

---

## Milestone 1: Prototype (find the fun)

Grey boxes only. Each phase adds one system to a shared `Sandbox` scene.

### Phase 3: Swimming (built, playtest deferred to Phase 4)
- **Goal:** moving through fluid feels good.
- **Delivers:** a physics-based 3D swim controller (acceleration, drag, a light wobble), a third-person camera that handles tight spaces without clipping, current volumes that push the player, and riding objects (something like a red blood cell to latch onto).
- **Done when:** swimming through a grey tube with a current is fun for five minutes with nothing else in it.

### Phase 4: Crawling and mode switching (built, playtest pending)
- **Goal:** sticking to tissue feels as good as swimming.
- **Delivers:** a crawl controller that sticks to any surface (walls, ceilings, curved tubes), a camera that rotates with the surface, springing off into the fluid, automatic swim/crawl switching, and placeholder tail-fiber legs so you can see the mode change.
- **Done when:** a grey test course that mixes walls, ceilings and open water can be crossed without the camera or controls getting confused.

### Phase 5: The living body (built, playtest pending)
- **Goal:** the world moves with a rhythm (pillar 1).
- **Delivers:** a global **body rhythm** system (heartbeat and breath cycles, with speed controlled by game state), level pieces that react to it (walls that swell, gaps that open, currents that pulse, valves that open on the beat), and a debug panel to change the heart rate and breathing rate.
- **Done when:** a test room where the breathing changes the route is more interesting than the same room standing still.

### Phase 6: Scanning and infection (built, playtest pending)
- **Goal:** getting into a cell is a satisfying skill moment.
- **Delivers:** scanning (hold to scan, plus a placeholder encyclopedia entry), cells with receptor shapes, the docking skill moment, a suspicion timer, successful entry, infected cells as respawn points, and the interferon alarm that spreads to neighbouring cells.
- **Done when:** infecting ten cells in a grey room still feels good on the tenth one.

### Phase 7: Hide, burst and the swarm (built, playtest pending)
- **Goal:** the quiet-or-loud choice matters (pillar 2).
- **Delivers:** the hide/burst choice, sleeping cells that can be woken (one at a time or all at once), the burst effect, a following swarm (follow, send to a target, decoy, overwhelm docking), and per-zone infection %.
- **Done when:** playtesters take different approaches (quiet vs loud) to the same room, and both work.

### Phase 8: Immune system v1 (built, playtest pending)
- **Goal:** pressure and tension.
- **Delivers:** perception (sight cones, sound from noise events), macrophage and neutrophil AI (patrol, investigate, chase, swallow), the zone alert meter and how it scales the immune response, and respawn at the last infected cell.
- **Done when:** slipping past a neutrophil's route makes you hold your breath at least once.

### Phase 9: The body learns you (built, waiting on a playtest)
- **Goal:** adaptation forces you to change your approach (pillar 3).
- **Delivers:** the body clock, scheduled escalation (fever, then antibodies, then T cells), antibodies that track your current spike shape, swapping spikes at infected cells, and three test spikes.
- **Done when:** a tester notices that the body has learned them and changes spikes without being told.

### Gate: prototype playtest
Two or three people play the sandbox without guidance. Anything that isn't fun gets fixed, simplified or cut, and the design doc is updated before the slice starts.

---

## Milestone 2: Vertical slice (Bloodstream + Lungs)

Built to final quality. This is the part shown to the world.

### Phase 10: Game framework (built, waiting on a playtest)
- **Goal:** the game holds together between scenes.
- **Delivers:** zone loading with transitions, the game state (body clock, infection data, mutations, encyclopedia), save/load (browser storage and local files), the pause menu, and organ restart with the clock rolled back.
- **Done when:** you can leave a zone, quit, reload and continue exactly where you were.

### Phase 11: Bloodstream hub layout (built, waiting on a playtest)
- **Goal:** travel itself is fun.
- **Delivers:** a grey-box vessel network, fast lanes for riding red blood cells, organ gates (locked and unlocked), and a route back from every organ.
- **Done when:** getting from one gate to another is something players enjoy, not a loading corridor.

### Phase 12: Lungs layout (built, waiting for a playtest)
- **Goal:** one complete organ chapter.
- **Delivers:**
  - The opening airway (tutorial: movement, scanning, the first infection)
  - Bronchi: crawling, mucus traps, cilia currents
  - Air sacs: swimming, routes that change with the breathing
  - Immune placement and alert tuning
  - **The cough** set piece
  - The control threshold and the exit
- **Done when:** a new player finishes the lungs in 20–40 minutes and can describe the cough afterwards.
- **Built in four parts:** 12.1 the opening airway and the whole route (trachea, carina, bronchi, air sacs, the way out); 12.2 bronchi with mucus and cilia; 12.3 breathing air sacs, immune placement and alert tuning; 12.4 the control threshold, the cough and the exit.

### Phase 13: Progression (in progress: 13.1 built)
- **Goal:** a reason to keep playing.
- **Delivers:** genetic material, the mutation tree for the slice (about 4 nodes per branch), visible mutation changes on the virus, the encyclopedia with real entries for every slice cell and structure, and the whole-body map.
- **Done when:** players make different mutation choices and can explain why.
- **Built in four parts:** 13.1 genetic material and the mutation tree (3 branches of 4, bought inside infected cells, no refunds; Block and Star spikes became mutations); 13.2 mutations you can see on the virus; 13.3 the notebook with real entries for every slice cell and structure; 13.4 the whole-body map.

### Phase 14: Art direction lock
- **Goal:** prove the look before making everything.
- **Delivers:**
  - Style frames for the virus, one airway shot and one air sac shot
  - Shaders: tissue translucency (backlit), wet highlights, wobble
  - The lighting setup, palettes for the bloodstream and lungs, and the immune cell designs
  - A UI style sheet (notebook and anatomy-chart look, typefaces)
- **Done when:** one in-engine screenshot looks like a real game and like nothing else.

### Phase 15: Art production (slice)
- **Goal:** the slice looks finished.
- **Delivers:** final models and materials for both zones, virus animations (swim, crawl, dock, squeeze, freeze), immune cell animations, effects (burst, alarm, scan, cough), and the virus visibly changing with mutations.
- **Done when:** the art fits the locked style and the slice runs at target framerate in the browser.

### Phase 16: Sound and music
- **Goal:** the body sounds alive.
- **Delivers:** heartbeat and breath ambience in time with the rhythm system, adaptive music that reacts to the alert, the muffled outside world (host voice lines, room sounds), signature sounds for each immune agent, and UI sounds.
- **Done when:** you can play by ear: you hear danger before you see it.

### Phase 17: UI, onboarding and accessibility
- **Goal:** anyone can pick it up.
- **Delivers:**
  - The final HUD, main menu, settings, map and encyclopedia screens
  - A first-10-minutes tutorial that teaches through play
  - The accessibility options from the design doc
  - Key remapping and gamepad prompts
- **Done when:** a first-time player gets through the opening without asking a question.

### Phase 18: Browser performance
- **Goal:** loads fast and runs smooth in the browser.
- **Delivers:** a download-size budget, texture and mesh compression, asset streaming per zone, a loading screen, framerate targets on a mid-range laptop, and tested quality presets.
- **Done when:** the slice loads and plays smoothly on a mid-range laptop in Chrome, Edge and Firefox.

### Phase 19: Slice release and playtest
- **Goal:** real players, real feedback.
- **Delivers:** a public browser build (itch.io), a short feedback form, a bug-fix pass and a written summary of what to change.
- **Done when:** feedback is gathered and the changes are decided and written into the design doc.

---

## Milestone 3: Production (the remaining organs)

Each organ is its own phase, built the same way: **layout and signature mechanic → set piece → art → sound → encyclopedia → playtest**. The order follows the final zone order in the design doc.

| Phase | Zone | Signature mechanic to build |
|---|---|---|
| 20 | Heart | Valves timed to the beat, the four-chamber run |
| 21 | Stomach | Acid level system, the meal-time flood |
| 22 | Intestines | Bacteria factions, recruitable phages |
| 23 | Liver | Detox cells breaking down idle intruders, the medicine event |
| 24 | Kidneys | Size-based filters, shrink/swell mutations |
| 25 | Brain | Blood-brain barrier, riding neuron signals |

---

## Milestone 4: Full game

### Phase 26: Story and endings
- **Delivers:** the host's day-and-night schedule across the campaign, the full set of host voice lines, the sneeze and latent endings, and New Game+.

### Phase 27: Balance and polish
- **Delivers:** a full campaign playtest, tuning for the body clock and the immune system, difficulty options, a bug fix pass and a final performance check.

---

## Milestone 5: Platforms and launch

### Phase 28: Desktop
- **Delivers:** Windows and Mac builds, full gamepad support, graphics settings, and optionally a Steam page.

### Phase 29: Mobile
- **Delivers:** touch controls, a UI layout for phones, mobile performance tuning, then Android and iOS builds and store listings.

### Phase 30: Launch
- **Delivers:** the trailer, store pages, the press kit, release builds on every platform, and a plan for the first patch.
