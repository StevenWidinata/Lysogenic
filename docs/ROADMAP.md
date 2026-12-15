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

### Phase 13: Progression (built, waiting on a playtest)
- **Goal:** a reason to keep playing.
- **Delivers:** genetic material, the mutation tree for the slice (about 4 nodes per branch), visible mutation changes on the virus, the encyclopedia with real entries for every slice cell and structure, and the whole-body map.
- **Done when:** players make different mutation choices and can explain why.
- **Built in four parts:** 13.1 genetic material and the mutation tree (3 branches of 4, bought inside infected cells, no refunds; Block and Star spikes became mutations); 13.2 mutations you can see on the virus, on your swarm copies and on a turning model in the mutation screen; 13.3 the notebook screen with 19 pages (cells, immune cells, structures you scan, things that happen to you, your own page), where only cells and immune cells pay material; 13.4 the whole-body map (M): the whole person as an anatomy chart, each part filled by its state, details on click, and the body clock's timeline.

### Phase 14: Fighting, health and checkpoints (built, waiting on its playtest)
- **Goal:** being seen means a fight you can win, without losing the stealth way to play.
- **Delivers:**
  - Health (shell plates); real-time attacking, aiming and dodging; a quick-time struggle to break free when an immune cell grabs or swallows you
  - Immune cells that fight back, each with an attack pattern and a weak spot
  - Placed checkpoints in the lungs and the bloodstream; dying sends you back to the last one and you lose nothing
- **Done when:** a fight with a neutrophil feels fair and readable, and a player can still finish the lungs without fighting.
- **Design decided (2026-12-06, see GDD 6.10):** soft lock aiming; spike ram as the current virus's basic attack; 5 shell plates that regrow inside infected cells; a quick dash with a perfect dodge (slow motion); mash one key to break free (or hold, as an accessibility setting); the neutrophil lunges and stalls; checkpoints are resting cells you dock into once.
- **Also decided:** each spike rams differently (Wedge pierces, Block shoves, Star spreads); popped immune cells come back after about a minute; dying calms the zone (alert drops, patrols resume); T cells get their own fight in this phase (precise strike, open while checking a cell, only hunts learned spikes; decided 2026-12-07).
- **Built in six parts:**
  - 14.1 Shell plates and resting cells: health, plates regrowing inside infected cells, dying (the zone calms down), resting-cell checkpoints placed in the lungs and the bloodstream, saving the last lit one, and the plates on the HUD. Decided 2026-12-07: three resting cells in the lungs (the opening airway, the bronchi, just before the right air sacs) and two in the bloodstream (near the start and near the lungs gate); docking into a resting cell refills every plate; until 14.4, being swallowed knocks off 2 plates and spits you out nearby. **Built 2026-12-08:** the bronchi's resting cell sits in the carina, where the two bronchi split, so it serves both sides. Being popped brings you back to the last resting cell you rested in within the zone you're in (else the zone's start).
  - 14.2 Your moves: the soft lock (with target switching), the spike ram with its three spike variants, and the dash, plus the new input actions. **Built 2026-12-08:** left click rams (docking moved to E only), Left Shift dashes, X or middle mouse switches the lock (gamepad: X, left stick press, right stick press). A ram knocks the cell back and leaves it dizzy (it can't see or swallow you); the Wedge does 2 damage, the Block 1 with a big shove and a longer daze, the Star 1 and also hits cells within 3.5 m. Every immune cell already pops at no health (neutrophil 3, T cell 4, macrophage 6) and a new one swims in at its post after a minute, so 14.3 to 14.5 add each cell's own attack and weak spot on top.
  - 14.3 The neutrophil fight: the warning, the lunge, the stall with its nucleus exposed, the perfect dodge's slow motion, popping it, sending it off and its return after about a minute. **Built 2026-12-08:** within 7 m it warns for 0.8 s (yellow glow, shake, a line that follows you for the first half, then is set), lunges 9 m along it at 15 m/s (1 plate if it hits; swimming into it still swallows you), then stalls for 1.8 s with its nucleus swollen: the weak spot doubles ram damage. A dash in the last 0.35 s of the warning, or with the lunge about to reach you, is a perfect dodge: time runs at 0.3 for a second and you stay untouchable for 0.6 s. Ramming it during the warning cancels the lunge.
  - 14.4 Swallowed: the macrophage swallow becomes the break-free struggle (mash or hold), with nearby copies helping, and heavy damage if you fail. **Decided and built 2026-12-09:** you mash the ram key (left click, gamepad X); only the macrophage swallows you whole, and bumping into a neutrophil or T cell now knocks off 1 plate and shoves you away. Inside, 8 presses in 4 seconds gets you out; up to three copies following you near it push from outside (they speed you up but can't free you alone, and it doesn't eat them while it holds you). Break out and you burst out the way the camera looks, unhurt, with the macrophage dizzy for 2 seconds; too slow and it spits you out 3 plates lighter (which pops you if that was all you had). The hold setting (pause menu, kept between games) fills the meter in 2.5 seconds of holding. Nothing else can see or catch you while you're inside.
  - 14.5 The T cell fight: the precise strike (aiming line, then a straight jab), its weak spot open while it checks one of your cells (hitting it stops the check and saves the cell), hunting you only when your spike is learned, and popping with a return after about a minute. **Decided and built 2026-12-09:** within 6 m it aims for 1 s (a thin yellow line that follows you for the first 60%, then is set), then jabs 7 m along it at 22 m/s for 2 plates; after the jab it recovers for 1 s with its weak spot open, as well as while it checks a cell, and the weak spot doubles ram damage. A dash in the last 0.3 s of the aiming, or with the jab about to reach you, is a perfect dodge. Wearing a fresh spike it doesn't notice you and bumping into it is harmless; hit it and it fights you until it loses you; swap to a fresh spike mid-chase and it gives up. A ram during a check stops it and saves the cell for now: the check starts again from zero when it comes back.
  - 14.6 Check: tests, the playtest notes, the browser build, and the "done when" test in the lungs. **Done 2026-12-09, except the playtest:** all 106 edit-mode and 72 play-mode tests pass; the WebGL build (13.9 MB) loads in headless Chromium with no console errors and a new game starts in the trachea with the fight HUD; the playtest notes have one script for the whole phase ("Phase 14 check" in PLAYTEST.md) with a results table. The "done when" test itself needs testers: that script.

### Phase 15: Exp, levels and food chests (built, waiting on its playtest)
- **Goal:** fighting and exploring pay off.
- **Delivers:** exp dropped by enemies and food chests; levels that raise your stats a little; food chests (sugar, iron, fat) hidden in side passages; a minimum level on every organ gate (you need it and the previous organ finished); new species unlocked by level. Genetic material stays separate and still buys mutations.
- **Design decided (2026-12-07, see GDD 6.11):** a level raises a little of everything (speed, ram damage, plate regrowth) plus a shell plate every few levels (5 up to 8); exp bits drift to you from beaten enemies; each nutrient has a job (sugar = exp, iron = repairs plates, fat = genetic material); chests open by holding to absorb (about two seconds, can't move); sneaking pays a little exp (infecting a cell, slipping past an enemy unseen).
- **Done when:** a player who fights and explores reaches the heart gate's level, and one who only sneaks can see what they're missing.
- **Also decided (2026-12-09):** the heart gate needs **level 5**; a cell popped again at the same post pays half, then nothing until you leave the zone; fights pay exp only (genetic material still comes from scanning, infecting, bursting and fat chests); **6 food chests** in the slice (lungs: 2 sugar, 1 iron, 1 fat; bloodstream: 1 sugar, 1 iron), each in its own side pocket.
- **Built in five parts:**
  - 15.1 Exp and levels: the exp total and the level curve (saved), what a level does, exp bits from popped immune cells, the HUD and a dev key. **Built 2026-12-09:** level 2 takes 20 exp and each level 10 more than the last (level 5 = 140 in all; the top level is 30 for now); a first pop pays neutrophil 10, T cell 20, macrophage 25; bits burst out where the cell popped, wait there, and drift to you within 7 m; each level gives +2% swim and crawl speed, +5% plate regrowth and +4% ram shove and daze, +1 ram damage every 5 levels, and a shell plate at levels 3, 6 and 10 (it arrives whole). The level and an exp bar sit under the plates. Shift+F11 gives 25 exp.
  - 15.2 Sneaking pays a little: exp for infecting a cell and for slipping past an immune cell unseen. **Built 2026-12-09:** a cell taken (by you or your copies) pays 2 exp; slipping past an immune cell pays 3, once per cell per visit. A pass starts within 4 m of the cell's surface and ends 9 m out; it counts if the cell never noticed you on the way (no "?", no chase or attack, never rammed or popped) and you came out at least 60 degrees round it from where you came in, not just backed off. A T cell that ignores you (your spike is fresh) doesn't count, and a teleport or being popped cancels a pass. A short note says which cell you slipped past.
  - 15.3 Food chests: sugar, iron and fat, hold to absorb, the side pockets in the lungs and the bloodstream, opened chests saved. **Built 2026-12-09:** sugar gives 15 exp, iron mends every cracked shell plate, fat gives 4 genetic material. Hold E by a chest for 2 seconds; you're held still meanwhile, and letting go, being hit or being swallowed loses the progress. Each chest sits at the end of its own side pocket (a narrow passage 10 m long into a small round room) off a chamber: in the lungs, sugar off the carina, iron on the near side of the right air sacs, sugar on the far side by the macrophage and fat in the left air sacs; in the bloodstream, iron off the heart junction and sugar off the lung junction. An absorbed chest stays an empty husk, saved the moment it's emptied.
  - 15.4 Gates and unlocks: the heart gate's level on top of the lungs being finished, shown at the gate; species unlock levels stored for Phase 16. **Built 2026-12-09:** a gate can need a level as well as an organ, and the heart gate needs the lungs taken over and level 5. Near a shut gate the prompt says exactly what's missing ("Closed. Take over the lungs and reach level 5 (you're level 1, 140 exp to go) to open the way to the heart."), and the body map says the same about the heart. Reaching level 5 says you're strong enough for the heart gate. Species unlock levels are stored for Phase 16 (decided 2026-12-09): the virus from the start, the shape-shifter at level 3, the bacterium at level 5; nothing shows them yet.
  - 15.5 Check: tests, the playtest notes, the browser build, and the "done when" test. **Done 2026-12-09, except the playtest:** all 127 edit-mode and 85 play-mode tests pass; the WebGL build (14.0 MB) loads with no console errors; the playtest notes have one script for the whole phase ("Phase 15 check" in PLAYTEST.md) with a results table. A new test counts the exp the real slice holds on the way to the heart gate: popping every immune cell once (75, the reinforcement and the T cell included), the three sugar chests (45) and the 11 cells that take the lungs over (22) make **142**, just past the 140 that level 5 needs; only sneaking (every sugar chest, all 17 cells, slipping past the 3 cells on patrol) makes **88**, level 3. Second pops, extra cells and extra sneaking add more in a real run, but a fighter who skips a sugar chest needs some of it. The "done when" test itself needs testers: that script.

### Phase 16: Playable species (built; the "done when" playtest is still to run)
- **Goal:** three germs that play differently.
- **Delivers:** a species system (design, stats, basic attack, skill, ultimate) and three species for the slice: the current virus, a second virus, and a bacterium that spreads by building colonies on the walls instead of getting inside cells. A species choice, and a catalogue page for each in the notebook.
- **Design decided (2026-12-07, see GDD 3.3):** the second virus is the shape-shifter (inspired by flu: swaps spikes anywhere; skill Shift, ultimate New shape; fast, 4 plates); the bacterium's basic attack is a tail lash, its colonies are its safe rooms, its skill is a slime shield and its ultimate is bloom; the current virus's skill is decoys and its ultimate the lytic storm; species are switched at resting cells; level, exp and material are shared, Stealth and Mobility branches are shared, and each species has one mutation branch of its own.
- **Done when:** players can say which species they prefer and why.
- **Also decided (2026-12-09):** ultimates charge by playing (infecting cells, popping immune cells, slipping past them), and can't be waited out; the bacterium is based on *Pseudomonas aeruginosa* (lungs, a whip-like flagellum, slimy biofilms).
- **Built in six parts:**
  - 16.1 The species system and the virus's kit: each species' stats (plates, speed), skill and ultimate; which species you are and your ultimate's charge, saved; switching at resting cells; the skill and ultimate keys with their readouts; Decoys and the Lytic storm. **Built 2026-12-10:** C is the skill and V the ultimate (gamepad: d-pad left and right). The virus has 5 plates; the shape-shifter will have 4 and swim 25% faster, the bacterium 6 and 15% slower. The ultimate fills by 10% per cell taken, 25% per immune cell popped and 15% per one slipped past. **Decoys** (12 s cooldown) sheds three copies that swim off about 7 m and wait for 15 s; immune cells go after them, and they never follow you or get into cells. **Lytic storm** bursts every sleeping cell of yours within 30 m and sends every copy at the nearest immune cell within 25 m (a point of damage each, spent as it hits; they can't be eaten on the way), and raises the zone's alert a lot. While resting, T switches species; until 16.2 and 16.3 only the virus is playable, and the resting note says when the others unlock.
  - 16.2 The shape-shifter: its look, its quick jab, Shift (swap spikes anywhere, antibodies lose you) and New shape (every spike counts as fresh for a while). **Built 2026-12-10:** playable from level 3, 4 plates and 25% faster. Its grey-box look is a longer apricot bean (0.78 by 1.1 against the virus's round 0.9) with a coat of short nubs, like flu's dense surface spikes; the eyes sit a little further forward. The **quick jab** replaces the ram: 20 m/s for 0.14 s (about 2.8 m, against the ram's 3.5 m), ready again after 0.25 s (the ram 0.45 s), for 1 damage, a light shove and a 0.5 s daze with every spike (decided 2026-12-10: its spikes are for hiding, not fighting); levels still add damage. **Shift** (8 s) grows your next grown spike anywhere, and the antibodies fall off and lose you for 4 seconds; with only the Wedge it still shakes them off (decided 2026-12-10). **New shape** (20 s) makes every spike count as fresh: antibodies don't grip you, T cells don't know you and skip the cells you opened, and the body learns nothing about your spike meanwhile, from being seen, chased or infecting (decided 2026-12-10: you and your cells). The nubs light up and turn while it's on, the HUD counts it down, and the spike bars turn gold. The disguises aren't saved. The browser check found that the build had stripped out the capsule collider, so every grey-box cylinder made in code (the coat's nubs, but also your copies' spikes and the antibodies, since Phase 7 and 9) threw an error in the browser console; `Assets/link.xml` now keeps the capsule and box colliders.
  - 16.3 The bacterium: its look, the tail lash, the slime shield, and planting colonies as its safe rooms (no getting inside cells). **Built 2026-12-10:** playable from level 5, 6 plates and 15% slower. Its grey-box look is a blue-green rod (0.7 by 1.3; *Pseudomonas aeruginosa* is a blue-green rod) with one long flagellum that waves as it swims, and no spike or legs. It never docks with cells: near one, the prompt says to plant a colony instead. **Colonies** (decided 2026-12-10): crawling on any wall, hold E for 2 s to plant one (held still; a hit, a swallow or letting go loses it), at least 6 m from another. Planting pays like taking a cell: 2 exp, 1 genetic material and 10% ultimate charge, and the body learns the coat a little. E beside a colony slips you in: hidden, plates regrowing as in an infected cell, the mutation screen open (G). The last colony you rested in is where the bacterium comes back when popped (else the last resting cell). Colonies are saved per zone with the one you rested in last; resting cells are still where you switch species. The **tail lash** (left click, 0.6 s) is a sweep where you are, no dash: every immune cell within 2.5 m past touching and 70 degrees either side of where you aim (140 in all) takes 1 damage, a big shove (8 m/s) and a 0.8 s daze; levels add to it as to the ram. The **slime shield** (C, 10 s) is up for 2 s as a disc of biofilm in front of the face: it stops lunges, jabs and swallows from the front half, not from behind. The body learns the bacterium's **coat** like a spike (a shape it can't change), so antibodies stick to it; T cells leave it alone (decided 2026-12-10: they hunt infected cells, and it has none). **Bloom** (V) still charges but comes with growing colonies in 16.4; the HUD says so.
  - 16.4 Colonies that grow and spread, count towards taking an organ over and can be scraped off, and the Bloom ultimate. **Built 2026-12-10** (all four choices decided that day, see GDD 3.3): a colony starts as a **seedling** and grows a size every 60 s you play in its zone (a **mound**, then a **mat**; grey box: the same slime mound at 0.55, 0.85 and 1.25 times the size). A mat **buds** every 90 s: a blob flies 6.5 to 9 m along the wall and grows into a seedling, up to **12 colonies a zone** (planting by hand isn't capped). Buds and spores pay nothing (only planting by hand pays). **Control:** each colony counts like a taken cell and a mat like two, added to the cells taken on the same bar (`Zone.InfectedShare`, at most 100%), so the lungs' cough at 60% can come from cells, colonies or both; the body map says "8 of 17 cells infected, colonies worth 3 more (65%)". **Scraping:** a neutrophil on patrol that sees a colony (6 m calm, up to 12 m at full alert, in its sight cone) swims over and scrapes it for 4 s, taking it down a size (a seedling is gone), then leaves colonies alone for 8 s; spotting you comes first, and a ram or lash knocks it off with the colony keeping its size. A macrophage eats a seedling it touches, and from 50% zone alert drifts over to seedlings it sees. A colony being scraped doesn't grow and wobbles, and a banner says what's scraping which colony, how far away, with its progress. Colonies are saved with their size and growth; one that's gone is forgotten (and stops being where you come back). **Bloom** (V): every colony within 30 m of you grows a size and throws 2 spores that land 6 to 10 m away and grow into seedlings (as long as the zone has room); it raises the zone alert by 0.6, like the lytic storm. With no colony in range it does nothing and keeps the charge. Dev key: **Shift+F9** grows every colony here a size.
  - 16.5 Each species' own mutation branch, and a notebook page for each species. **Built 2026-12-10** (decided that day, see GDD 3.3 and 6.7): the mutation screen shows the branches of the species you're playing: its own first, then Stealth and Mobility. The shape-shifter's **Disguise** is Block spike, Long shift, Star spike, Lasting shape; the spikes are the same mutations as in Entry (tiers 1 and 3 of both), so a spike grown as either virus is owned once, while the rest of each own branch can only be bought as its species (the screen says "Another species' branch"). The bacterium's **Biofilm** is Quick planting, Fast growth, Tough mats, Wide bloom. Every species' tree costs 51. What you've grown stays yours and works wherever it applies (Fast growth keeps your colonies growing faster when you switch to a virus). The notebook's You section has a page for the shape-shifter and the bacterium (how it plays, and the real germ it's based on in one line); each fills in, with its card, at the level that unlocks it (3 and 5). The six new mutations don't show on the body yet: the bacterium and the shape-shifter have their own grey-box looks, and their mutation parts come with the art (Phase 19).
  - 16.6 Check: tests, the playtest notes, the browser build, and the "done when" test. **Done 2026-12-10, except the playtest:** all 150 edit-mode and 109 play-mode tests pass; the WebGL build (14.0 MB) builds with no errors. The playtest notes have one script for the whole phase ("Phase 16 check" in PLAYTEST.md): the lungs three times, once as each species, then which one you prefer and why, with a results table. A new test checks the bacterium can take the real lungs with colonies alone: five mats count for 10 of the 17 cells, short of the 60%, and a sixth colony sets off the cough. The "done when" test itself needs testers: that script.

### Phase 17: The lungs boss (built, waiting on its playtest)
- **Goal:** the lungs end with a fight worth remembering.
- **Delivers:** a boss guarding the right air sacs, beaten before the cough; the cough stays the finale.
- **Design decided (2026-12-07, see GDD 6.12):** the dust keeper, a giant alveolar macrophage; the arena is a breathing air sac (less room on the exhale); three stages with a new move and a harder arena each; its weak spot opens after its big moves; the arena has infectable cells and colony walls so each species' kit has a job; infecting the arena's cells unseen weakens it, so sneaky players fight only a short last stage.
- **Done when:** the boss can be beaten by each of the three species, in its own way.
- **Decided 2026-12-10 (see GDD 6.12):** its own air sac through a neck off the far side of the right air sacs; the cough waits until it's beaten; moves: swallow lunge, then the slam (stage 2), then the big breath (stage 3); each arena cell taken unseen knocks off a ninth; leaving or being popped heals it only to the top of the stage you reached; it pays 60 exp, 8 genetic material and its notebook page.
- **Built in five parts:**
  - 17.1 The arena: the dust keeper's air sac and its neck, its walls closing in on every exhale, six cells on them, the macrophage moved in. **Built 2026-12-10:** an 18 m round air sac (the right air sacs are 15 m) at the end of an 8 m neck, 3.6 m across, off the far side of the right air sacs' membrane, away from the way out and the side pockets. Seven lobes of wall between its cells swell from 4 m to 11 m across on every breath out, each a little after the one before, so the room is smallest between breaths in. Six cells line its walls (two lining cells and one each of club, ciliated, goblet and basal, so every spike has a use), and they count towards the lungs: **23 cells now, the cough at 14**. The walls take colonies. The macrophage that guarded the far side of the right air sacs has moved in (it becomes the dust keeper in 17.2). The arena scans as the air sacs. With the six cells a fighting run holds 148 exp on the way to the heart gate (level 5 needs 140) and a sneaking run 100.
  - 17.2 The dust keeper: its look, health in three stages with a bar, the swallow lunge and the glowing nucleus, healing to the top of the stage you reached, the cough waiting for it, and its reward. **Built 2026-12-10:** the macrophage in the arena is now the dust keeper: the same look, 8 m across (too big for the neck), a little dustier; it drifts about the middle of its sac and never leaves it. 18 health in three stages of 6 (12 was the starting number; 18 makes a ninth a whole 2). It warns, lunges mouth open along the line (caught, you're swallowed and break free as from a macrophage), then stalls 2.4 s with its nucleus glowing: one ram there does double, then the nucleus dims until the next stall; rams anywhere else do nothing, shove it a tenth as far and never daze it. Leave the sac or be popped and it heals to the top of the stage you reached. A prototype bar across the top of the screen shows its stage and health while you're in its sac, notes when it reaches a new stage, heals or is beaten, and says when the cough is waiting for it. At 60% the cough waits until it's beaten. Beaten, it pays 60 exp (instead of the macrophage's 25), 8 genetic material and its notebook page (22 pages now); the save remembers it (`bossesBeaten`) and it's gone for good. A fighting run now holds 183 exp on the way to the heart gate. The cough can now start right after the dust keeper's page fills in, so an urgent hint (mucus, cilia, the cough) now takes over from a less urgent one like "new notebook page".
  - 17.3 The slam and the big breath, and the arena getting harder each stage (faster breathing, more mucus). **Built 2026-12-10** (the owner's answers that day, see GDD 6.12): its moves go in a set order per stage: stage 1 lunges only, stage 2 alternates lunge and slam, stage 3 goes lunge, slam, big breath, and each stage starts its order from the top. **The slam:** it rears back and shakes for 1.2 s while the wall nearest it glows where it'll hit, lurches 3 m into the wall, and a yellow shock ring (a band 12 degrees of wall wide) runs from there to the far side of the arena in 2 s. Anyone crawling when the band passes loses 1 plate and is knocked off the wall; swimmers are safe; every colony it passes shrinks a size (a seedling is gone). Each is hit once a slam. The lurch itself doesn't swallow you. **The big breath:** it swells with its mouth open for 1.2 s, waits for an inhale (at most 6 s more), then for 3 s everything in the arena drifts towards it at 80% of your top swim speed (mutations, level and species included), so swimming straight away or dashing escapes and drifting doesn't; crawlers grip the wall; copies get pulled in and eaten; reaching it swallows you. No lunge line for either move. Both end in the usual stall with the nucleus glowing (after a slam it turns back to where it last saw you while it stalls). A line under the boss bar says what to do while a slam or breath is coming. **The arena getting harder:** while you're in it, it breathes 1.3 times as fast in stage 2 and 1.6 times in stage 3 (the lobes close in faster too); out of it, normal. Mucus blobs that hold you like the bronchi's (tap to wriggle free) grow on its wall: 2 in stage 2 (top and far side), 4 in stage 3, until it's beaten. They're the bronchi's mucus pinned to one spot (`MucusPatch.ConfigureFixed`).
  - 17.4 Every kit has a job: the arena's cells and colonies taken unseen weaken it, the virus's copies and Lytic storm, the shape-shifter's New shape, the bacterium's colonies and Bloom; each species can beat it. **Built 2026-12-10** (the owner's answers that day, see GDD 6.12): **sneaking:** an arena cell taken (by you or your copies) or a colony planted in its sac while it isn't hunting you (chasing, attacking or holding you) knocks off a ninth (2), 6 times in all between cells and colonies, which leaves exactly the last stage; a note on the boss bar counts them. **Copies** never hurt it: their hits distract it instead, and 6 within 3 s make it stop to eat them and stall with its nucleus open (once per stage; a lytic storm near it does it easily). **New shape:** while it lasts the dust keeper forgets you, calls off a warning, and can't notice you, until you ram it (then it comes straight for you). **Bloom** with one of your colonies in its sac within Bloom's reach makes it stall with its nucleus open, once per stage (a colony already there isn't a sneak). A stall it's made to take ends the same way as one after a big move, and it turns back to where it last saw you. Notes on the boss bar say when each happens.
  - 17.5 Check: tests, the playtest notes, the browser build, and the "done when" test. **Done 2026-12-10, except the playtest:** all 160 edit-mode and 125 play-mode tests pass; the WebGL build (14.0 MB) builds with no errors and a new game starts with no console errors. New play-mode tests beat the dust keeper in the real lungs as each species, each its own way, with the weakest ram on its nucleus: the virus sneaks its six cells and storms it with copies, the shape-shifter takes the six cells right in front of it behind New shape, the bacterium plants six colonies behind its back and blooms them (`DustKeeperBeatenTests`). The exp budget for the heart gate is unchanged by 17.3 and 17.4 (sneaking pays the usual 2 exp a cell or colony, nothing more): a fighting run still holds about 183 exp against the 140 that level 5 needs. The playtest notes have one script for the whole phase ("Phase 17 check" in PLAYTEST.md): beat it once as each species, with a results table. The "done when" test itself needs testers: that script.

### Phase 18: The lungs infection minigame (built, waiting on its playtest)
- **Goal:** infecting each organ has its own twist.
- **Delivers:** the lungs minigame on top of normal docking (for example, docking timed to the breath), and rare "jackpot" cells that need it and pay a bonus. Normal docking and the flow stay as they are.
- **Design decided (2026-12-07, see GDD 6.12):** dock on the inhale (receptor rings glow and open wide on each breath in); an optional bonus on normal cells (faster, quieter), needed only for jackpots; jackpots have three rings, one per inhale, three in a row; three jackpots, one each in the airway (easy), bronchi and air sacs (hidden); taught by the rings themselves plus a one-line hint; the bacterium plants colonies faster on the inhale and has golden wall patches as its jackpots.
- **Done when:** players try the jackpot cells on purpose.
- **Decided 2026-12-10 (see GDD 6.12):** the inhale bonus is 1.5 times each (fit window, lock speed) and half the suspicion; a jackpot's lock fills only on breaths in, a ring a held-fit inhale, three in a row, never suspicious; it pays 5 genetic material and 10 exp; jackpots don't count towards taking the lungs.
- **Built in four parts:**
  - 18.1 The breathing receptors: every lung cell's receptor ring opens wide on the breath in; docking while it's open is easier, faster and quieter; a one-line hint. **Built 2026-12-10:** all 23 lung cells have a ring round the socket (`BreathRing`): a flat band that grows from just outside the socket to about 1.5 times as wide and turns from dim plum to bright cream as the air comes in, and shrinks back on the breath out (it follows the breath's flow, so it opens and shuts smoothly; size and colour both change). It counts as open for about 1.5 s of each 1.7 s breath in at rest (faster when the body breathes faster). While it's open, the spike fits from 1.5 times as far off, the lock fills 1.5 times as fast and suspicion rises half as fast (`InhaleMath`, `DockingMeter.Step` rates). The docking readout says "Ring open: easier" or "ring shut: wait for a breath in". A tutorial hint shows on your second lung dock (after the turn-your-spike one). Cells outside the lungs (the old test rooms) have no ring and dock as before. During the cough they follow its gasps in and blasts out.
  - 18.2 Jackpot cells: golden, three rings, one per held-fit inhale, three in a row; three of them (opening airway, bronchi, hidden in the air sacs); the bonus. **Built 2026-12-10:** three golden host cells (`HostCell.IsJackpot`), each with three breathing rings of growing size round its receptor. **Jackpot Cell 1** is in the opening airway just past the tutorial pair (a lining cell's Wedge receptor, so you can open it from the start); **Jackpot Cell 2** in the left bronchus, clear of its cilia and mucus (a ciliated cell's Wedge); **Jackpot Cell 3** hidden on the far underside of the left air sacs, away from the way in (a basal cell's Wedge). You scan and dock one like any cell, but its lock (`JackpotLock`) fills only while the rings are open: hold the spike lined up for 0.9 s of a breath in (it's open about 1.5 s at rest) and a ring lights gold and stays lit; the next ring fills with gold as you hold. Three lit in a row and you're in; a breath in that ends with no new ring puts them all out. It never gets suspicious (the readout says so). It pays 5 genetic material and 10 exp instead of a cell's 1 and 2, and fills a new notebook page, "Jackpot cells" (Body section, 23 pages now). Jackpots don't count towards taking the lungs (still 23 cells, the cough at 14) or the body map's count, and copies can't take them (they only open to the breathing trick). Once in, hide or burst as usual. A hint shows the first time you swim near one.
  - 18.3 The bacterium's version: planting faster on the inhale, and golden wall patches as its jackpots. **Built 2026-12-10** (the owner's answers that day, see GDD 6.12): in the lungs, planting fills 1.5 times as fast while the walls' rings are open, so a colony planted all on a breath in takes about 1.3 s instead of 2 (the readout says "Breathing in: faster"; `Zone.Breathes` says which zones count). Three **golden patches** (`GoldenPatch`), gold discs 1.8 m across with three breathing rings floating just off the wall, sit on the wall about 3 m from each jackpot cell. Crawling onto one, the prompt says to hold E there; planting on it uses a jackpot lock (`JackpotLock`): it fills only on breaths in, a ring after 0.9 s of a held breath in, three in a row, and a breath in without a new ring puts them out. While you plant on a patch, immune cells can't see you (`ImmuneTarget.Unnoticed`); a hit still knocks you off. The colony starts full-grown (a mat, so it counts as two cells towards the lungs and buds straight away), pays 5 genetic material and 10 exp instead of a colony's 1 and 2, and fills the "Jackpot cells" notebook page. The patch goes plain, and the save remembers it (`goldenPatches`), so it pays once.
  - 18.4 Check: tests, the playtest notes, the browser build, and the "done when" test. **Done 2026-12-11, except the playtest:** all 167 edit-mode and 132 play-mode tests pass; the WebGL build (14.1 MB) builds with no errors and a new game starts with no console errors. Rendered pictures of a lung cell, a jackpot cell and a golden patch, rings open and shut, showed two things to fix, both fixed: a jackpot's rings ran together when open (now thinner and spaced apart), and a golden patch's flat disc sank into the curved airway wall (now smaller and lifted off it, its rings floating 0.55 m out). The playtest notes have one script for the whole phase ("Phase 18 check" in PLAYTEST.md) with a results table. The exp budget for the heart gate only grows: the three jackpots add up to 30 exp. The "done when" test (players try the jackpot cells on purpose) needs testers: that script.

### Phase 19: Art direction lock
- **Goal:** prove the look before making everything.
- **Delivers:**
  - Style frames for the virus, one airway shot and one air sac shot
  - Shaders: tissue translucency (backlit), wet highlights, wobble
  - The lighting setup, palettes for the bloodstream and lungs, and the immune cell designs
  - A UI style sheet (notebook and anatomy-chart look, typefaces)
- **Done when:** one in-engine screenshot looks like a real game and like nothing else.
- **Parts** (direction decided 2026-12-14, see GDD 8 "The locked direction"):
  - **19.1 Direction and tools:** the owner's answers, the zone palettes and a palette sheet ([art/palette.html](art/palette.html)), Blender 5.3 and the Blender MCP installed, the Unity MCP back on.
  - **19.2 Shaders and lighting:** a URP toon shader with a backlit glow (light through tissue), a wet highlight and plum outlines; a wobble shader for soft things; lighting, fog and post-processing per zone. Checked on grey-box shapes in the browser build.
  - **19.3 Style frames:** one airway shot and one air sac shot rebuilt in-engine with the new shaders and palettes.
  - **19.4 Characters:** the virus modelled in Blender from the mascot sheet, then the shape-shifter and the bacterium as its siblings; the macrophage, neutrophil, T cell and dust keeper designed and modelled.
  - **19.5 UI style sheet and the lock:** typefaces and the look of the notebook, body map and HUD; then the "done when" screenshot.
- **19.5 Built (2026-12-15), and Phase 19 locked:**
  - **The style sheet** ([art/ui-style.html](art/ui-style.html)) and its code twin `Runtime/Game/UiStyle.cs`, which every screen and HUD piece now draws through: menus, the notebook, the mutation tree and the body map are **sheets** of blue-ruled lab graph paper (`#F7F8FB`, rules every 20 px, every fifth stronger) outlined in the characters' plum ink; anything that runs while you play is a rounded plum **plate** with paper-white text, and toasts carry a coloured tab (mint you, gold a reward, coral a warning). Buttons are paper with an ink outline, mint for the one main action, lighter under the pointer, dipping when pressed. The signature is the **callout**: a hand-lettered label on a leader line ending in a dot, like an anatomy chart's ("You are here" on the body map; the notebook's section labels are lettered the same way).
  - **Type** (SIL Open Font License, in `Resources/Fonts` with their licences): Grandstander ExtraBold for titles, numbers and buttons; Atkinson Hyperlegible for reading; Gochi Hand for callouts only. Scale 11, 13, 15, 18, 24, 30, 64 px.
  - **Moved over:** the title and pause menus, the gate prompt, the mutation screen, the notebook, the body map, the tutorial hints and the fight, body, boss, immune, infection, mucus, plates and host-voice HUDs. The dev overlay (F1) and rhythm panel keep their plain look.
  - **Found in the browser build:** the project renders in linear colour space, where IMGUI uses `DrawTexture` tints as they are, so every fill came out far lighter than the sheet (mint went pale, plum ink mauve, the dim veil lightened the screen). `UiStyle.Gpu` makes a colour linear before it's drawn; every fill, outline and tinted texture goes through it, the HUDs' own `Fill` helpers included. Text colours didn't need it.
  - **Check:** all 185 edit-mode and 132 play-mode tests pass; the WebGL build (14.9 MB) builds with no errors and a new game runs with no console errors. The "done when" screenshot, from the browser build: [art/frames/ui-done-when.png](art/frames/ui-done-when.png) (the airway with the HUD), with [ui-notebook](art/frames/ui-notebook.png), [ui-body-map](art/frames/ui-body-map.png), [ui-pause](art/frames/ui-pause.png) and [ui-title](art/frames/ui-title.png). Whether it "looks like a real game and like nothing else" is the owner's call.
  - **Left for later (Phase 22, final UI):** the title screen has no world behind it yet (a flat plum backdrop); the first tutorial hint and the scan prompt sit over the middle of the screen, on the virus; the HUD's layout and sizes are unchanged, only restyled.
- **19.4b Built (2026-12-15):**
  - **Blender** (`docs/art/characters.blend`, collections Macrophage, Neutrophil, TCell, DustKeeper; exported to `Assets/_Project/Art/Characters`): every immune character keeps its real shape and wears the mascot's face (the face parts are the virus's, pressed onto each body by ray cast). The macrophage (`CH_Macrophage`, parts `MA_`) is a big cream blob with four blunt reaching arms and a hungry open mouth with a tongue; the neutrophil (`CH_Neutrophil`, `NE_`) a grainy lilac ball with a determined brow; the T cell (`CH_TCell`, `TC_`) a smooth blue ball with a ring of short Y-shaped receptors and a serious flat brow; the dust keeper (`CH_DustKeeper`, `DK_`), an alveolar macrophage, a lumpy six-armed heap speckled with dust, with a scowl and a round shouting mouth for its big breath. Each has its nucleus on its back (one bean, three linked lobes, the T cell's big cap worn like a beret), where a chasing player sees it.
  - **In the game** (`SandboxBuilder.ImmuneCharacters.cs`): `ImmuneCellObject` builds each cell from its model, scaled so the body is about the collider's size. The model's body becomes "Body" (the renderer `AgentLook` tints and swells) with every other part under it, so the face swells with it; the nucleus becomes "Nucleus", the part `AgentLook` lights up when the weak spot opens. Colliders are unchanged. Each body has its own material in its calm colour (`Character_Macrophage`, `_Neutrophil`, `_TCell`, `_DustKeeper`), wobbling and shading in its own colour; brows are ink, tongues blush, the receptors dark blue (`Character_Receptor`), the dust flat brown (`Character_Dust`).
  - **Style frames:** a new staged scene, `Scenes/StyleFrame_Immune.unity`, has the three cells in a row, the dust keeper behind and the virus in front for scale (frames `immune-line-up`, `immune-macrophage`, `immune-neutrophil`, `immune-t-cell`, `immune-dust-keeper`); the air sacs frame's macrophage and the look-dev room's grey-box immune sphere are the models now.
  - **Left for later:** blinks, mood faces (a wider mouth while swallowing, dizzy eyes in the stall) and arms that stretch toward prey are Phase 20.
- **19.4a Built (2026-12-15)** (the owner chose that day: immune cells keep their real shape and get a face like the mascot's; no rigs, the wobble shader plus squash and stretch from code; 19.4 split in two, the three species first, then the four immune characters as 19.4b):
  - **Blender** (`docs/art/characters.blend`, exported to `Assets/_Project/Art/Characters`): the virus as on the mascot sheet, a bevelled icosahedron head (0.61 m wide, centred 0.12 m above the body's centre) with big eyes (white, plum pupil, shine), a smile and blush, a mint collar with two dark stripes, a gold band, a spike stalk on a gold socket, and four chunky dark-mint legs with gold feet (`CH_Virus`, `CH_VirusLeg`); three spike tips, a coral wedge, a violet block and a gold star (`CH_SpikeTips`); the shape-shifter as a faceted apricot bean with the same face and a coat of stubby mushroom nubs, after flu's spikes (`CH_ShapeShifter`, `CH_ShifterNub`); the bacterium as a blue-green rod with the same face, two darker hoops, a tuft of pili and a gold flagellum motor at the back (`CH_Bacterium`). The bodies use smooth normals (hard facet normals split the plum outline into lines across the body).
  - **In the game** (`SandboxBuilder.Characters.cs`): the player's visual is the three models, one shown at a time (`SpeciesLook.UseModels`); the spike (stalk, socket, tip) and the legs are worn by both viruses; each spike shape has its own colour (`SpikeLook.Colour`); mutation parts are laid out on the new head (`MutationLook.PlaceOn`) and Slick coat and Faint tint whichever body you're playing (`MutationLook.SetBody`); swarm copies are mini mint viruses (`SwarmController.ConfigureModel`). Materials are set by part name (`Character_*`, styled in `StyleToon`): eyes stay bright in shadow, pupils, mouth and blush have no outline, the shape-shifter shades to rose and the bacterium stays blue-green in shadow. Colliders are unchanged.
  - **Style frames:** the airway, air sacs and look-dev room show the new virus; a new staged scene, `Scenes/StyleFrame_Characters.unity`, has the three species side by side in an air sac pocket (frames `characters-line-up`, `characters-virus`, `characters-shape-shifter`, `characters-bacterium`).
  - **Left for later:** the mutation parts are still grey-box shapes (their art is Phase 20); the cells' locks don't yet use the spike colours; eye blinks and moods are Phase 20.
- **19.2 Built (2026-12-14)** (the owner chose that day: Blender makes a reference render and test models; the new look goes into a look-dev room and into the real zones):
  - **Blender:** a reference shot of the target look, the mascot stand-in swimming down a lumpy airway lit from behind, rendered in EEVEE ([art/lookdev-reference-airway.png](art/lookdev-reference-airway.png), scene in [art/lookdev-reference.blend](art/lookdev-reference.blend)), and four test models exported to `Assets/_Project/Art/LookDev` (the airway tube, a wall chunk, a cell blob, the mascot stand-in; not the final mascot, which is 19.4).
  - **The shader, `Lysogenic/Toon`** (`Art/Shaders`): a soft light-and-shadow band (the shadow is a tinted colour, never black), a crisp wet highlight from the key light plus one that follows the camera, a cool fluid rim, a plum outline pass (4 px at 1080p, thinner far away; off for walls, flat things and see-through things), and an optional wobble for soft things (immune cells, host cells, colonies, mucus, the three species). Tissue (`_ZoneTissue`) takes its colours from the zone and glows through in slow patches: where light shines through, the wall turns towards the zone's glow-through colour rather than getting whiter. The glow breathes with the lungs and beats with the heart. It keeps URP Lit's property names, so the game's scripts work unchanged, and has depth and depth-normals passes for depth of field.
  - **Zone looks:** `World/ZoneLook` sets the tissue colours, glow, fluid rim, fog, trilight ambient, key light and background when a zone loads; each zone also has its own post-processing (`Settings/Rendering/Look_Lungs` and `Look_Bloodstream`: bloom, grading, a plum vignette, soft far depth of field, no tonemapper). Lungs: pale pink, coral light through, cold blue fog (density 0.065 at first, 0.042 since 19.3) into the same blue. Bloodstream: vessel red, amber light through at 0.7 of the lungs' amount, wine-red fog into near black. Numbers in `SandboxBuilder.Look.cs`.
  - **In the game:** every lit grey-box material now uses the toon shader, styled by what it is; the grid texture is gone (the glow patches show speed and direction); the virus is the mascot's mint; host cells are the zone's tissue, a little deeper, outlined. Post-processing is on for the game camera.
  - **Look-dev room:** `Scenes/LookDev.unity` (Lysogenic > Rebuild Look-dev Room) rebuilds the reference shot with the Blender models and grey-box shapes; 1 and 2 switch between the lungs' and the bloodstream's look. Not in the game build.
  - **Checked:** all 169 edit-mode tests (2 new for `ZoneLook`) and 132 play-mode tests pass; the WebGL build (14.0 MB) builds with no errors and a new game starts in the browser with no console errors, the new look showing. Seen in the browser and left for 19.3: the trachea's open top end shows as a flat blue opening (the view runs out into the fog), and the lining cells in shadow come out a deep mauve.
- **19.3 Built (2026-12-14):** both kinds of frame, as chosen: the real lungs dressed, and two staged scenes made only to be looked at.
  - **Blender kit** (`Assets/_Project/Art/Lungs`, scene in [art/lookdev-reference.blend](art/lookdev-reference.blend), collection `LungsKit`): a C-shaped cartilage ring, a soft lump, a cluster of seven alveolus bubbles, and a larynx dome with a slit.
  - **The real lungs** (`SandboxBuilder.LungsDressing.cs`): rings every 2.4 to 2.6 m down the trachea and both bronchi with lumps between them, bubble clusters over both air sacs, lumps on the carina and on both faces of the right air sacs' membrane, and the larynx closing the throat with cold light glowing through its slit (the old flat cap is now an invisible collider). Every piece is visual only: no colliders, no shadows, and kept clear of cells, resting cells, chests, golden patches, gates and entrances (tested). The membrane's breath doors are now an outlined tissue (`Tissue_BreathDoor`) rather than dark grey, and the cilia are the airway's own tissue with their stripes, not grey panels.
  - **Staged scenes** (`SandboxBuilder.StyleFrames.cs`, menu **Lysogenic → Rebuild Style Frames**): `Scenes/StyleFrame_Airway.unity` (a bending stretch of trachea with the virus stand-in, two host cells and an infected cell on the floor, cilia and creeping mucus) and `Scenes/StyleFrame_AirSacs.unity` (the virus coming in from a bronchus, cells on the floor, and a grey-box macrophage reaching for a bacterium). Not in the game build.
  - **Shooting:** **Lysogenic → Shoot Style Frames** renders every `Shot:` marker in the staged scenes and the real lungs to [art/frames](art/frames) at 1920x1080 with the zone's look and post-processing (a zone shot alone gets the Game scene's key light, as in play). Frames: `airway-airway`, `airway-airway-low`, `airsacs-air-sacs`, `game-lungs-trachea`, `game-lungs-throat`, `game-lungs-air-sacs`.
  - **Changed from 19.2 after seeing the frames:** the lungs' fog thinned from 0.065 to 0.042 (at the lungs' real size it hid 60% of anything 15 m away); host cells sit more in the light (no more dark mauve blots); the flat throat opening is gone.
  - **Checked:** all 172 edit-mode tests (3 new in `LungsDressingTests`: the lungs are dressed, the dressing has no colliders or shadows, nothing sits on a cell) and all 132 play-mode tests pass.
  - **Left for later:** the macrophage and the other characters are grey-box until 19.4; the resting cells and the membrane's square doors keep their grey-box shapes.
- **19.1 Built (2026-12-14):** decisions and palettes in GDD 8; [art/palette.html](art/palette.html) shows both zones' palettes with the mint virus on top. Blender 5.3.1 installed with winget; the Blender MCP is `mcp-for-blender` 2.5.2, pinned in the local `.mcp.json` with its telemetry switched off (`BLENDER_MCP_DISABLE_TELEMETRY`), and its add-on is enabled in Blender. The Unity MCP entry is back in `.mcp.json` (Unity must be open with Window > MCP for Unity > Start Server).

### Phase 20: Art production (slice)
- **Goal:** the slice looks finished.
- **Delivers:** final models and materials for both zones, virus animations (swim, crawl, dock, squeeze, freeze), immune cell animations, effects (burst, alarm, scan, cough), and the virus visibly changing with mutations.
- **Done when:** the art fits the locked style and the slice runs at target framerate in the browser.
- **Parts** (the owner's answers, 2026-12-15: this order; characters move by code only, fights included, no rigs; the target is 60 fps on an ordinary laptop with integrated graphics in Chrome, never under 30 in busy moments like the cough; the bloodstream gets a full Blender kit):
  - **20.1 The bloodstream dressed:** a Blender kit for the vessels like the lungs' (ridged walls, valve flaps at the junctions, red blood cells as dimpled discs), and the last grey-box world pieces (resting cells, the membrane's doors, food chests, gates).
  - **20.2 Mutations made real:** every mutation's part modelled to match the mascot, and the cells' receptor locks in the spike colours.
  - **20.3 The player moving:** swim, crawl, dock, squeeze and freeze for all three species; the ram's wind-up and lunge, the dash, getting hit and knocked back; blinks and mood faces.
  - **20.4 The immune cells moving:** the macrophage reaching for prey and bulging round you when it swallows, the neutrophil's twitch and charge, the T cell's receptors, dizzy eyes in the stall, the dust keeper rearing up for its slam and its big breath.
  - **20.5 Effects:** cell burst, alarm, scan, the cough, ram hits, exp bits.
  - **20.6 Check:** framerate in the browser against the target, tests, the build, new frames.

### Phase 21: Sound and music
- **Goal:** the body sounds alive.
- **Delivers:** heartbeat and breath ambience in time with the rhythm system, adaptive music that reacts to the alert, the muffled outside world (host voice lines, room sounds), signature sounds for each immune agent, and UI sounds.
- **Done when:** you can play by ear: you hear danger before you see it.

### Phase 22: UI, onboarding and accessibility
- **Goal:** anyone can pick it up.
- **Delivers:**
  - The final HUD, main menu, settings, map and encyclopedia screens
  - A first-10-minutes tutorial that teaches through play
  - The accessibility options from the design doc
  - Key remapping and gamepad prompts
- **Done when:** a first-time player gets through the opening without asking a question.

### Phase 23: Browser performance
- **Goal:** loads fast and runs smooth in the browser.
- **Delivers:** a download-size budget, texture and mesh compression, asset streaming per zone, a loading screen, framerate targets on a mid-range laptop, and tested quality presets.
- **Done when:** the slice loads and plays smoothly on a mid-range laptop in Chrome, Edge and Firefox.

### Phase 24: Slice release and playtest
- **Goal:** real players, real feedback.
- **Delivers:** a public browser build (itch.io), a short feedback form, a bug-fix pass and a written summary of what to change.
- **Done when:** feedback is gathered and the changes are decided and written into the design doc.

---

## Milestone 3: Production (the remaining organs)

Each organ is its own phase, built the same way: **layout and signature mechanic → infection minigame → boss → set piece → checkpoints and food chests → art → sound → encyclopedia → playtest**. Each organ also has a minimum level to enter. The order follows the final zone order in the design doc.

| Phase | Zone | Signature mechanic to build |
|---|---|---|
| 25 | Heart | Valves timed to the beat, the four-chamber run |
| 26 | Stomach | Acid level system, the meal-time flood |
| 27 | Intestines | Bacteria factions, recruitable phages |
| 28 | Liver | Detox cells breaking down idle intruders, the medicine event |
| 29 | Kidneys | Size-based filters, shrink/swell mutations |
| 30 | Brain | Blood-brain barrier, riding neuron signals |

---

## Milestone 4: Full game

### Phase 31: Story and endings
- **Delivers:** the host's day-and-night schedule across the campaign, the full set of host voice lines, the sneeze and latent endings, and New Game+.

### Phase 32: Balance and polish
- **Delivers:** a full campaign playtest, tuning for the body clock and the immune system, difficulty options, a bug fix pass and a final performance check.

---

## Milestone 5: More body and more modes

### Phase 33: The whole human
- **Delivers:** new zones beyond the eight organs: eyes, mouth, nose, head, skin and hands, feet. Different species start in different places (flu in the nose, tetanus in a cut on the hand).

### Phase 34: Wardrobe and more species
- **Delivers:** cosmetic clothes and capsid patterns (no stats) from chests, jackpot cells and the quiz; more playable viruses, bacteria and maybe fungi.

### Phase 35: Game modes
- **Delivers:** quiz mode about real viruses and bacteria, time attack, survival, daily challenge, arena, the organ minigames playable on their own, and maybe a doctor mode (play the immune system) and co-op.

---

## Milestone 6: Platforms and launch

### Phase 36: Desktop
- **Delivers:** Windows and Mac builds, full gamepad support, graphics settings, and optionally a Steam page.

### Phase 37: Mobile
- **Delivers:** touch controls, a UI layout for phones, mobile performance tuning, then Android and iOS builds and store listings.

### Phase 38: Launch
- **Delivers:** the trailer, store pages, the press kit, release builds on every platform, and a plan for the first patch.

## Milestone 7: Learning layer

Decided 2026-12-06 and moved to the end on 2026-12-07: the game's flow and design come first, and the learning content is added after every other phase is done. The design is in GDD section 6.13.

### Phase 39: Learn the immune system by playing it
- **Goal:** players learn how the immune system really works, without the game turning into homework.
- **Delivers:** discovery cards the first time you meet something (time pauses, one key closes), Real / Game twist tags, simple text with a Go deeper button, an optional bonus question on every notebook page, and cards for every cell, immune cell, structure and event in the game. Every fact is checked against trusted health sources (WHO, CDC, NHS).
- **Also delivers:** the host's habits as game events (sleeping, a vaccine, eating well and drinking water, being active, and hand-washing in the skin zones), each followed by a tip card in the germ's grumpy voice. Tips stay general healthy habits, never medical advice. The exact effects are chosen on a design page at the start of this phase.
- **Done when:** after playing, a player can explain a real fact about an immune cell they met, and name a healthy habit and why it made the game harder for their germ.
