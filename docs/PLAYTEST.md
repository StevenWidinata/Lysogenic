# Playtesting the sandbox

The sandbox is a grey-box test space. It's meant to show whether a mechanic feels good before any art goes in.

## Run it

- **In Unity:** open `Assets/_Project/Scenes/Boot.unity` and press Play. It starts on the title screen; a new game starts in the lungs. The readout at the top left is hidden there (**F1** shows it). Open `Sandbox` and press Play for the old test rooms (F2 to F6 work there).
- **Save files:** in the browser the save lives in browser storage; in the editor and on desktop it's `save.json` in Unity's persistent data folder. Delete it to see the title screen with no save.
- **In the browser:** Lysogenic → Build WebGL, then `python -m http.server 8000 --directory Builds/WebGL` and open http://localhost:8000.

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Swim or crawl | WASD (forward is where the camera looks) | Left stick |
| Up / down (swimming) | Space / Left Ctrl | A / B |
| Grab a surface | Steer into it while swimming | Steer into it |
| Spring off / let go (crawling) | Space / Left Ctrl | A / B |
| Look | Mouse (click the game first) | Right stick |
| Grab or let go of a red blood cell | E | Right trigger |
| Pause menu (frees the mouse) | Esc | Start |
| Hide the readout | F1 | |
| Scan (hold, with the cell in the middle of the screen) | Right mouse | Left trigger |
| Dock with a cell / hide (leave quietly) / rest in a resting cell | E | Right trigger |
| Absorb a food chest | Hold E | Hold right trigger |
| The bacterium: plant a colony (crawling on a wall) / slip into or out of one | Hold E / E | Hold right trigger / right trigger |
| Skill (the virus: Decoys; the shape-shifter: Shift; the bacterium: Slime shield) | C | D-pad left |
| Ultimate, once charged (the virus: Lytic storm; the shape-shifter: New shape; the bacterium: Bloom) | V | D-pad right |
| Switch species, while resting in a resting cell | T | D-pad up |
| Spike ram, the shape-shifter's quick jab or the bacterium's tail lash (at the locked immune cell, or straight ahead) | Left click | X |
| Combos: click for a chain of four, hold for a heavy hit, and mix in clicks, holds, dashes and jumps ("Phase 33 check") | Left click | X |
| After three hits in a row, burst an infected cell close by as a finisher | F | Y |
| Dash (where you're steering, or straight ahead) | Left Shift | Left stick press |
| Break out of a macrophage that swallowed you (mash; or hold, with the pause-menu setting) | Left click | X |
| Switch the lock to the next immune cell to the right | X or middle mouse | Right stick press |
| Burst the cell you're in / wake a sleeping cell you aim at | F | Y |
| Wake every sleeping cell in the room | Hold F | Hold Y |
| Send one copy where you aim / send all | Q / hold Q | Right bumper / hold |
| Recall the swarm | R | Left bumper |
| Swap spike (inside an infected cell) | T | D-pad up |
| Mutations (inside an infected cell; time stops) | G | D-pad down |
| Turn your spike while docking | A / D | Left stick |
| Notebook | Tab | |
| Body map | M | |
| Back to your last infected cell (dev) | F7 | |
| Immune cells on/off (dev) | F8 | |
| Dev: count the lungs as taken, reach level 5 and go straight to the heart | Shift+F8 | |
| Skip to the next body stage (dev) | F9 | |
| Dev: grow every colony of yours here a size (a mat buds) | Shift+F9 | |
| Dev: in the lungs before the cough, start the cough now; anywhere else, count the lungs as taken or not | F10 | |
| Dev: +10 genetic material | F11 | |
| Dev: +25 exp | Shift+F11 | |
| Jump to the vessel / crawl course / breathing room / infection room | F2 / F3 / F4 / F6 | |
| Body rhythm panel (frees the mouse) | F5 | |

You start in the infection room. **F2** is the Phase 3 vessel, **F3** the Phase 4 crawl course, **F4** the Phase 5 breathing room, **F6** brings you back.

## Phase 32.2: what to try (about fifteen minutes)

1. Press New game: is it clear what you're choosing, and could you pick without thinking long?
2. Fight one boss on Gentle and on Fierce. Do they feel different, and is Fierce still fair?
3. Do an organ's finale on Fierce. Did you lose because of you, or because of the clock?

The question: **is there a level that's right for you, and one for a friend who never plays games?** The numbers are in `DifficultyMath`.

## Phase 32.1: what to try (while you play the campaign)

1. Did the body fight harder as you took organs? Did each stage feel earned?
2. Open the body map: is it clear what brings the next stage?
3. After an organ falls, is eight seconds before the body answers too soon, too late or right?
4. T cells only come after the 6th organ, so you only meet them in the brain. Is that too late?

The question: **does the game keep getting harder at the right speed?** The numbers are in `BodyCalendar`.

## Phase 31.5: what to try (about fifteen minutes)

Reach an ending (Shift+F10 or Shift+F12 gets you close), then pick New game+.

1. Did you notice the body knew your shape? Did you change it?
2. With your old mutations, is it too easy, too hard or about right?
3. Did you catch who the host is talking to on the phone?

The question: **do you want to go round again?** The numbers are in `RoundMath`.

## Phase 31.4: what to try (about ten minutes)

Press Shift+F12 to go straight to the last search.

1. Could you tell what the beams see, and what they don't?
2. Did you crawl, keep still or hide in a cell? Did it help?
3. How often were you found? Is going all the way back too much?
4. Is it as good an ending as the sneeze?

The question: **does it feel like getting away with it?** The numbers are in `HideMath`, the ending's words in `EndingScreen`.

## Phase 22.6b and 22.6c: what to try (about five minutes)

New game now walks you through your first minute, and the goal sits at the top.

1. Click **New game**, then **Start**. After the breath carries you in, a card at the top shows **step 1 of 5**. Do what it says. **Is every step clear? Did you ever wonder what to do?**
2. Step 3 circles a cell in **mint green**. Swim to it and scan it (hold right mouse). Was the circle easy to see? If it's behind you, an arrow at the edge shows where.
3. Get inside it and out again. The card says "You're ready", then goes.
4. Look at the **Goal** at the top centre. When it changes, an arrow shows the way for about 15 seconds. Did you notice it?
5. Start a new game with **Start without the tutorial**: no steps should appear. In a guided game, **Esc** has **Skip tutorial**.

## Phase 22.6a: what to try (about two minutes)

New game now shows a "How to play" page first.

1. Click **New game**. Read the page. **Do you now know what you are, what you're after and which keys to press?** Is anything missing or confusing?
2. Press **Esc**: it goes back to the title. Click New game again and press **Start**.
3. In the game, press **Esc**, then **How to play**. Is it the same page, with **Back**? Does Esc take you back to the pause menu?
4. With a gamepad plugged in, open it again: the keys should now be the pad's buttons.

## Phase 31.3: what to try (about ten minutes)

Press Shift+F10 to go straight to the sneeze, and M at any time for the bar from quiet to loud.

1. Did you know what to do at the ticklish spots?
2. Did the ride feel like a sneeze? Could you see the mucus in time to steer round it?
3. How many tries did it take?
4. Does the bar on the body map match how you think you've played?

The question: **is it a good way to go?** The numbers are in `SneezeMath`, the ending's words in `EndingScreen`.

## Phase 31.2: what to try (about fifteen minutes)

Play on in any organ and listen to the host. Take an organ and see whether they notice.

1. Did a line make you smile? Did one get on your nerves?
2. Did you work out who Robin is?
3. Is it too much talking, or too little?

The question: **do you like the person you're inside?** Every line is in `HostLines.cs`, one a line, so they're easy to change.

## Phase 31.1: what to try (about fifteen minutes)

Start a new game and play the lungs for a whole day, about ten minutes. The corner panel shows the day and the time of day.

1. Did you notice night fall before you read it?
2. Did you play differently while the host slept?
3. With the fever 20 minutes in, is the start too easy now?

The question: **does it feel like being inside somebody with a life?** The day's length is `secondsPerDay` on the `BodyClock` in the Game scene; the rest is in `HostDay`.

## Phase 30.6: what to try (about ten minutes)

Start a new game and press **Shift+F2** for the brain, with headphones if you can. Ride a signal, take a neuron or two, then fight the Pruner.

1. Can you copy a pattern with your eyes shut?
2. Is a signal going by exciting, or just noise?
3. Does the Pruner's muttering get on your nerves?

The question: **does the brain sound like a place where things are being thought?** Every sound is on one page, `docs/audio/listen.html`.

## Phase 30.5: what to try (about ten minutes)

Start a new game and press **Shift+F2** for the brain. Swim through every room, then go and see the Pruner over the cortex.

1. Can you still pick out the cells and their beads at once?
2. Does each room look like a place of its own?
3. Does the Pruner look like it prunes things?

The question: **does it feel like being inside a brain?** `DressBrain` in `SandboxBuilder.BrainDressing.cs` sets how much of everything there is.

## Phase 30.4: what to try (about fifteen minutes)

Start a new game and press **Shift+F2** for the brain. Take 12 cells, beat the Pruner, then go to the cortex.

1. Did you understand that you had to bring a spark round?
2. Was the third lap still fun, or one too many?
3. Could you see a gap between the microglia?

The question: **is going round for a spark exciting, or a chore?** `Seams`, `SparkSeconds` and `SnipSeconds` in `BrainRunMath` change it most.

## Phase 30.3: what to try (about ten minutes)

Start a new game and press **Shift+F2** for the brain, ride to the cortex, then take the narrow neck in its roof.

1. Did you understand that it wanted the pattern back?
2. Could you read the beads while keeping clear of it?
3. Were two goes enough, and were five taps too many?

The question: **is answering it fun, or too much like the neurons?** `Tries`, `WaitSeconds` and `Patterns` in `PrunerMath` change how hard it is.

## Phase 30.2: what to try (about ten minutes)

Start a new game and press **Shift+F2** for the brain.

1. Could you read the pattern off the beads before you docked?
2. When you got it wrong, did you know which gap it was?
3. Did you copy it by eye or by ear?

The question: **is copying a pattern fun, and different enough from the heart's presses on the beat?** `Split`, `Quick` and `Long` in `FiringLock` change how strict it is.

## Phase 30.1: what to try (about five minutes)

Start a new game and press **Shift+F2** for the brain.

1. Did you work out how to catch a signal before it told you?
2. Is two seconds long enough to grab one, or too long to wait?
3. Did you know where you were when it threw you out at the far end?

The question: **is riding a signal fun enough to wait for one, or would you rather just swim?** `Charge` and `Speed` in `NerveSignal` change it.

## Phase 29.6: what to try (about ten minutes)

Play the kidneys with headphones, and do the chase.

1. Could you hear which size you were without looking?
2. In the chase, could you tell how close the flood was by ear?
3. Does the Sifter's noise fit it? Did it get annoying?
4. Is any sound too loud, or missing?

The question: **do the kidneys sound like a place of their own?** To hear one sound at a time, open `docs/audio/listen.html`.

## Phase 29.5: what to try (about ten minutes)

Swim through the kidneys and visit the Sifter's room.

1. Could you still pick out the cells you can take from the ones on the wall?
2. From a distance, could you tell a slit filter from a flap filter?
3. What did you think the thing on the Sifter's head was?

The question: **does it look like one place, and is anything in the way of playing?**

## Phase 29.4: what to try (about fifteen minutes)

Beat the Sifter and take 11 cells, then go back to the first chamber.

1. Did you ever stop at a filter because you couldn't tell what it wanted?
2. If the flood caught you, did going back one chamber feel fair?
3. Afterwards, did you ever change size in another zone? What for?

The question: **too easy, too hard, or about right?** `Pace` and `StartBehind` in `KidneyRunMath` change it.

## Phase 29.3: what to try (about ten minutes)

Start a new game and press **Shift+F3** for the kidneys. The Sifter's room is under the first chamber.

1. Did you work out what the rings over its head meant before the first wave?
2. With three waves, could you remember the order, or did you react to each one?
3. How many tries did it take?

The question: **is following the order fun, or a memory test?** `WaveGap` and the orders in `SifterMath` change it.

## Phase 29.2: what to try (about ten minutes)

Start a new game and press **Shift+F3** for the kidneys.

1. Before you docked, did the ring of beads tell you what size to be?
2. When it changed its mind halfway, did you notice in time?
3. Is turning and changing size at once fun, or too much?

The question: **is 13 seconds of patience too kind, too mean, or about right?** The last number of each cell in `SandboxBuilder.KidneyCells.cs` changes it.

## Phase 29.1: what to try (about five minutes)

Start a new game and press **Shift+F3** for the kidneys.

1. At the first filter, did you work out what to do before it told you?
2. Can you tell slits from flaps from a distance?
3. Did you notice that currents treat you differently when you're small or big?

The question: **is changing size fun to do, or just a key to press at a door?**

## Phase 28.6: what to try (about five minutes)

Start a new game and press **Shift+F4** for the liver. Wear headphones.

1. Stop moving with your eyes shut. Can you hear the liver start on you?
2. Can you tell where the Inspector is by its sniffing?
3. During the finale, are the clacking beads a warning or just noise?

The question: **is anything here too loud?**

## Phase 28.5: what to try (about five minutes)

Start a new game and press **Shift+F4** for the liver.

1. Does it look different enough from the gut and the bloodstream?
2. Do the cells on the walls ever make a real cell hard to spot?
3. Does the Inspector look like it's checking on you?

The question: **would you know this was a liver?**

## Phase 28.4: what to try (about fifteen minutes)

Beat the Inspector and take 11 cells, then go back to the portal vein.

1. Did you know what to do when the medicine came?
2. Did a bead ever cost you your disguise? Did you see it coming?
3. How much time was left at the closest?

The question: **too easy, too hard, or about right?** `StartSeconds` and `SecondsPerStore` in `LiverRunMath` change it.

## Phase 28.3: what to try (about ten minutes)

Start a new game and press **Shift+F4** for the liver. The Inspector's room is off the lobule, on the right.

1. When it asked for something, did you know what to do?
2. Was there enough time to fetch it?
3. How many tries did it take?

The question: **does the inspection feel like a clever trick or an errand?**

## Phase 28.2: what to try (about ten minutes)

Start a new game and press **Shift+F4** for the liver.

1. Swim into some drifting food. Did you notice what it did for you?
2. Look at the signs over the cells. Did you work out that they match the food?
3. Did you ever pick up the wrong food by accident? Was that funny or annoying?

The question: **is dressing up more fun than swapping spikes?**

## Phase 28.1: what to try (about five minutes)

Start a new game and press **Shift+F4** for the liver.

1. Stop somewhere narrow. Did you understand what was happening before it cost you a plate?
2. Did you find the gallbladder, and work out that it's safe?
3. Does having to keep moving feel exciting or nagging?

The question: **is seven seconds too long, too short, or about right?** `First` in `DetoxMath` changes it.

## Phase 27.7: what to try (about five minutes)

Start a new game and press **Shift+F6** for the intestines. Wear headphones.

1. Can you hear a squeeze has got hold of you with your eyes shut?
2. Does the Gardener's hum make you uneasy, or make you laugh?
3. Leave the music on for a few minutes. Does it get annoying?

The question: **is anything here too loud?**

## Phase 27.6: what to try (about five minutes)

Start a new game and press **Shift+F6** for the intestines.

1. Could you tell the small intestine from the large one at a glance?
2. Do the villi ever hide something you needed to see?
3. Does the Gardener look like a boss?
4. Does the game slow down anywhere in the small intestine?

The question: **does it look like a gut, in a good way?**

## Phase 27.5: what to try (about fifteen minutes)

Beat the Gardener and take 14 cells, then go to the cecum.

1. Did you know what to do when it started?
2. How much time was left at the closest?
3. If the clock ran out, did losing one patch feel fair?

The question: **too easy, too hard, or about right?** `StartSeconds` and `SecondsPerPatch` in `GutRunMath` change it.

## Phase 27.4: what to try (about ten minutes)

Start a new game and press **Shift+F6** for the intestines. The Gardener's crypt is off the ileum, just before the valve into the large intestine.

1. When it winds up to spray, did you know where to go?
2. Did you notice the patch that sheltered you dies?
3. How many tries did it take?

The question: **is running out of shelter tense or unfair?**

## Phase 27.3: what to try (about fifteen minutes)

Start a new game and press **Shift+F6** for the intestines.

1. Take a cell that sits in the middle of a blue patch. Did you know you had to clear it first?
2. Hold dock beside a green patch to get its gene, then dock with any cell. Did you understand what the gene did?
3. Do you go looking for genes, or just change your shape as usual?

The question: **does the gene swap save you trouble, or add some?**

## Phase 27.2: what to try (about ten minutes)

Start a new game and press **Shift+F6** for the intestines.

1. Swim into a blue patch, then a green one. Could you tell which was your friend without being told?
2. Pick up a phage and take it to a blue patch. Was it clear what it would do?
3. Did you ever hide among the Squatters on purpose?

The question: **is clearing a patch satisfying, or a chore?**

## Phase 27.1: what to try (about ten minutes)

Start a new game and press **Shift+F6** for the intestines. Nothing hunts you there yet.

1. Did you work out that a ring pushes you if you swim ahead of it? Is catching one fun?
2. Try to go back the way you came. Annoying, or fair?
3. Did you know where you were in the gut, or was it one long tube?
4. Did you find the appendix?

The question: **is it too long with nothing in it yet, or about right?** `WaveSpeed` and `PushSpeed` in `PeristalsisMath` change how fast it carries you.

## Phase 26.6: what to try (five minutes, with sound on)

1. Look away from the acid. Can you tell from the fizz alone whether it's coming closer?
2. Does the growl sound like a stomach? Did it make you move?
3. Leave the music on for a few minutes. Does it get annoying?

## Phase 26.5: what to try (five minutes)

1. Does it look like a stomach, and different from the lungs and the heart?
2. Do the folds help you tell up from down, or do they get in the way of seeing cells?
3. What's your first impression of the Grumbler: funny, scary or neither?

## Phase 26.4: what to try (about ten minutes)

Take 15 of the stomach's cells, beat the Grumbler, then go down to the antrum.

1. Did you know what was about to happen when it all went quiet?
2. Was the flood close enough to scare you, without catching you when you swam well?
3. Did the food read as something to dodge? Was being shoved fair?

The question: **too easy, too hard or about right?** `Pace` in `StomachRunMath` is the one number to change.

## Phase 26.3: what to try (about ten minutes)

From the stomach's body, find the narrow way off to the side.

1. The first time it flares, did you know to climb?
2. Did you find that the mucus works in here too?
3. Is there enough time to hit its nucleus while the acid drains?

The question: **is stage 3 (acid and lunge together) exciting or a mess?**

## Phase 26.2: what to try (about ten minutes)

1. Dock with a low cell while the acid is far away, then again just before it arrives. Could you feel the difference? Did the "Acid in N s" line help?
2. Get caught by the acid on purpose. Is being pushed off clear, or does it feel like a bug?
3. Sit inside a cell through a flood. Relief, or waiting around?

The question: **do you wait for the acid on purpose, or just dock whenever?** If whenever, the bonus needs to be bigger.

## Phase 26.1: what to try (about ten minutes)

Start a new game and press **Shift+F7** for the stomach. It's grey-box: plain walls, no cells and nobody hunting you yet.

1. Go down to the antrum and wait for the growl. Did you know what it meant? Did you have time to get out?
2. Ride a crumb up on the acid. Fun, or fiddly to catch?
3. Sit out a flood in a coat of mucus. Did you work out that it protects you, without reading this?
4. Go all the way round to the top. Does the squeeze feel like the stomach moving, or just annoying?

The question: **is a minute between floods too long, too short or about right?**

## Phase 25.6: what to try (about five minutes)

Sound on, headphones if you have them.

1. In the heart, can you hear the lub and dub clearly through the music?
2. Go near the Pacekeeper's room. Can you tell it's in there before you see it?
3. In the fight, does its growl ever hide the beat?

## Phase 25.5: what to try (about five minutes)

The heart has its real look now. **Shift+F8** from a new game goes straight there.

1. Watch the gold wiring for a few beats. Did you notice the light reaches the valves just before they open?
2. Can you still pick out cells, receptors and immune cells against the striped walls, straight away?
3. Do the strings and pillars in the ventricles get in your way or hide anything? You can swim through them.
4. Does the Pacekeeper look like its own character, or like the dust keeper in a costume?

## Phase 25.4: what to try (about ten minutes)

The finale. You need 15 of the heart's 24 cells and the Pacekeeper beaten. Then leave by the aorta and come back in: it starts in the right atrium.

1. Watch the count at the top. Is it clear that it's counting to the valve opening?
2. Miss a valve on purpose. Does being carried back to the start of the chamber feel fair?
3. Are the counts too tight, too loose, or right? Which chamber is the odd one out?
4. Having to leave and come back to start it: does that make sense, or is it a detour?
5. Afterwards, go back to the lungs. Do alarms feel slower to build?

The question: **did you get through on the beat, or by waiting at the valve for the count to end?**

## Phase 25.3: what to try (about fifteen minutes)

The Pacekeeper's room is down a neck in the floor of the left ventricle. It looks and sounds like the dust keeper for now; its own look comes in 25.5.

1. Go in and listen. The heart speeds up. Can you tell when it's about to lunge from the beat alone?
2. From stage 2 it swells and sends a wave: grip a wall and it passes over you. Did you work that out before it hit you twice?
3. In stage 3 the heart skips a beat before a lunge. Did it catch you out? Did you feel tricked in a good way?
4. Take its room's cells while it isn't looking, and see how much that helps.
5. Try it with another species if you have one.

The question: **did you fight it to the beat, or did you ignore the beat and dodge what you saw?**

## Phase 25.2: what to try (about ten minutes)

Start a new game and press **Shift+F8** for the heart. It has cells now, and things that hunt you.

1. Dock with a cell in the right atrium. Did you understand what to do from the hint and the ring, without reading this?
2. Turn the sound off and try another. Then look away from the ring and go by ear. **Which one works better for you?**
3. Miss on purpose. Does it feel fair that you lose the beat and nothing else?
4. Try a muscle cell: every beat jolts it. Is lining up again between beats fun or a chore?
5. Try to beat it by hammering the key. Please tell me if that ever works.

The question: **is three beats the right length, or does it drag by the tenth cell?**

## Phase 25.1: what to try (about ten minutes)

The way through the heart, in grey-box: no cells, nobody hunting you, no boss yet, and its colours, music and room sound are stand-ins. Turn the sound on. Start a new game and press **Shift+F8** to go straight there, or swim through the heart gate in the bloodstream once you've earned it.

You go the way the blood does: right atrium, right ventricle, round a vessel through the lungs, left atrium, left ventricle, and out by the aorta. Between them are four valves. The two into the ventricles open on the **dub**, the softer second thump; the two out of them open on the **lub**, the big one. A ring of light grows while a valve is shut and reaches the rim as it opens.

1. Get through without reading any more than the goal line. How many times were you thrown back, and by which valve?
2. Close your eyes at a valve for a few beats. **Can you tell from the sound alone when it opens?**
3. The valves into the ventricles let you through if you just swim with the blood; the ones out of them need a dash. Is that a fair step up, or should all four need the dash?
4. Try gripping the wall beside a shut valve and crawling through when it opens. It works in both directions, on purpose: gripping beats any current everywhere else too. Does it feel like a clever trick or like cheating?
5. Ride a red blood cell round the lung vessel (**E**). It lets go of you just before the left atrium.
6. Look for places where you can slip out of the walls, or get stuck. Please tell me if you find one.
7. Save and quit inside, then continue. Open the body map (**M**): the heart is on it now.

The question: **did you start moving to the heartbeat, or were you just waiting for doors?**

## Phase 20.5: what to try (about ten minutes)

Things throw off bits now when something happens. `docs/art/frames/motion-effects.png` has them side by side.

1. Burst a cell, then watch its neighbours: gold beads fly to each one the alarm reaches. **Do you now understand the alarm better than before?**
2. Scan something new. Is it clear that the scan is running, and when it's done?
3. Ram with each spike, and hit a weak spot. Can you tell them apart by the star alone? Does the star ever hide something you needed to see?
4. Get hit. Do the flying chips tell you that you lost plates without looking at the corner?
5. Set off the cough (**F10** in the lungs). Does the air feel strong? Is it too much with the camera shaking?

## Phase 20.4: what to try (about ten minutes)

The immune cells move and pull faces now. Nothing about how they play has changed, so this is about reading them.

1. In the lungs, watch a neutrophil on its patrol, then let it spot you. Can you tell from its body when the lunge is coming, before you notice the line?
2. Ram one. Are the swirl eyes enough to say "dizzy, hit me again"?
3. Let a T cell check one of your cells. Do its receptors say what it's doing?
4. The dust keeper's air sac: can you tell the slam (rearing up, arms over its head) from the big breath (leaning back, mouth open) at a glance?
5. Get swallowed and mash. Do you see yourself bulging it out, and more so as you get close?

`docs/art/frames/motion-cells.png` has all of these side by side.

## Phase 20.3b: what to try (about five minutes)

Your germ has faces now. The game camera sits behind you, so turn it round (or look at `docs/art/frames/motion-faces.png` first).

1. Float still with the camera in front. It blinks, glances about, and watches any immune cell that comes near. Does it feel alive, or twitchy?
2. Ram, dash, get hit, freeze by a patrol, dock with a cell. Can you read each face at a glance? Do you ever see them in normal play, or is the camera always behind?
3. Switch species and do the same. Is each still the same cute family?

## Phase 20.3a: what to try (about ten minutes)

The body acts out what you do now. Two of the changes also change how the game plays: the **ram's wind-up** and **freezing**.

1. Swim and crawl as each species (level 5: **Shift+F11** six times, rest in a resting cell, **T**). The virus bobs and walks, the shape-shifter swims in waves, the bacterium turns like a corkscrew and crawls in little jerks. Does each one feel like a different creature? Does the bacterium's turning ever make you dizzy?
2. Ram something with each spike. You pull back for a tenth of a second first. **Does the ram feel weightier, or just late?** Try dashing out of a wind-up.
3. Find a macrophage or neutrophil on its patrol, stop near it and let go of everything. You tuck your legs in, go still and shiver. You're a quarter harder to spot while you do. **Did you notice it, and did you use it?**
4. Dock with a cell (lean, wiggle while it fits, tremble as it gets suspicious, hop in), eat from a food chest, and plant a colony as the bacterium.
5. Get hit, get swallowed and get stuck in mucus. Can you always tell what just happened to you?
6. Squeeze through a breath door in the right air sacs as it closes: the body goes long and thin, then pops back.

The wind-up's length is **Wind Up** on the player's **Spike Ram** (0 turns it off). The freeze numbers are under **Freezing** on the player's **Immune Target**.

## Phase 18 check: the "done when" test (about forty minutes)

Phase 18 is done when **players try the jackpot cells on purpose.** Play the lungs from a **new game** as the virus, without reading the 18.x sections below first. Don't mention the jackpots or the rings: see whether testers notice them and go after them by themselves. Then one short run as the bacterium (level 5: **Shift+F11** six times, rest in a resting cell, **T**).

**Run 1: the virus (about 25 minutes).** Take the lungs as usual.
- Did you notice the rings round the cells opening on each breath in? When?
- Did you start docking on the breath in on purpose?
- Did you see a golden jackpot cell? Did you try it? How many tries did it take?
- Did you go looking for the other two after the first? Did you find the hidden one in the left air sacs?

**Run 2: the bacterium (about 15 minutes).** Plant some colonies, then look for the golden patches beside the jackpot cells.
- Did you notice planting going faster on the breath in?
- Did you plant on a golden patch? Was holding on through three breaths fun?

**After both:**
1. **Did you try the jackpots on purpose, and why?** (The question this phase is done on.)
2. Was the bonus (5 genetic material, 10 exp, a full-grown colony for the bacterium) worth the effort?
3. Did timing your docks to the breath feel like part of the lungs, or like a chore?

Write down the results here (one row per tester):

| Tester | Date | Noticed the rings (when) | Docked on the breath in on purpose | Jackpots tried / taken (of 3) | Golden patches tried / taken (of 3) | Worth it? | Notes |
|---|---|---|---|---|---|---|---|
| | | | | | | | |

If testers walk past the jackpots, they need to stand out more (a sound, a shimmer, a hint sooner). If they try once and give up, three breaths in a row is too strict: lower it to two, or give the rings more time to light.

## Phase 18.3: what to try (about fifteen minutes)

As the **bacterium** (level 5: **Shift+F11** six times in a new game, then rest in a resting cell and press **T**).

- Plant a colony in the lungs (crawl onto a wall, hold E). If you hold through a **breath in**, it fills **1.5 times as fast** (the readout says "Breathing in: faster").
- Beside each golden jackpot cell there's a **golden patch** on the wall. Crawl onto it and hold E: it only takes **on breaths in**. Hold on through a breath in and a ring lights; **three breaths in a row** and the colony takes. Miss a breath and the rings go out.
- While you plant on a patch, **nothing notices you** (a hit still knocks you off).
- The colony starts **full-grown** and pays **5 genetic material and 10 exp**. The patch goes plain and doesn't pay again.

1. Did you notice planting going faster on the breath in?
2. Was holding on through three breaths fun, or just waiting?

## Phase 18.2: what to try (about fifteen minutes)

There are three **golden jackpot cells** in the lungs, each with **three rings** round its receptor. A hint shows the first time you swim near one.

- **Jackpot 1** is in the opening airway, just past the first two cells. **Jackpot 2** is in the left bronchus. **Jackpot 3** is hidden in the left air sacs: look on the far underside.
- Scan it and dock (E) as usual. Its lock **only fills on a breath in**: keep your spike lined up while the rings are open and one ring **lights gold** (it takes a little under a second). Do that on **three breaths in a row** and you're in.
- Miss a breath (not lined up, or not long enough) and **the rings go out**: start again on the next one.
- It **never gets suspicious**, so you can take your time.
- Getting in pays **5 genetic material and 10 exp** and fills the **"Jackpot cells"** notebook page. Jackpots don't count towards taking the lungs, and your copies can't take them.

1. Did you go after the jackpots on purpose once you'd seen one? (Phase 18 is done when players do.)
2. Was three breaths in a row too hard, too easy, or about right?
3. Did you find the hidden one in the left air sacs without being told where it is?

## Phase 18.1: what to try (about five minutes)

Every cell in the lungs now has a **ring round its receptor** that breathes with the lungs.

- Watch a cell for a few breaths: the ring **grows and turns bright cream on every breath in**, then shrinks back dim on the breath out.
- Dock with a cell (E) and watch the readout: while the ring is open it says **"Ring open: easier"**. Then your spike fits from further off, the lock fills **1.5 times as fast** and the cell gets suspicious **half as fast**. With the ring shut, docking works as before.
- Try timing a dock so you're lined up just as a breath in starts.
- The second time you dock in the lungs, a hint explains the ring.

1. Did you notice the rings before the hint told you?
2. Did you start waiting for the breath in on purpose? Was the bonus worth waiting for?

## Phase 17 check: the "done when" test (about sixty minutes)

Phase 17 is done when **the dust keeper can be beaten by each of the three species, in its own way.** Beat it three times, once as each species, each from a **new game**, without reading the 17.x sections below first (they're the reference if something is unclear). It lives in its own air sac: go through the right air sacs and look for the narrow neck on the far side.

To get the other species without playing for an hour first: in a new game, press **Shift+F11** (+25 exp) **twice** for level 3 (the shape-shifter) or **six times** for level 5 (the bacterium). Then rest in a resting cell (E) and press **T** until you're the one you want. Each species' ultimate (V) charges as you take cells, pop immune cells and slip past them.

**Run 1: the virus (about 20 minutes).** Try to take some of its six cells while it isn't after you, and use your copies on it (send them with Q, or the Lytic storm, V).
- How many of its cells did you take behind its back?
- Did your copies make it stall? Did you ram it while it did?

**Run 2: the shape-shifter (about 20 minutes).** Try New shape (V) inside its air sac.
- What did you do while it had lost track of you?
- Did you end up fighting it head-on anyway?

**Run 3: the bacterium (about 20 minutes).** Try planting colonies on its walls, and Bloom (V) near them.
- Did you rest in a colony in its air sac between rounds?
- Did the slam's ring cost you colonies? Was that fair?

**After all three:**
1. **Did each species feel like it beat the dust keeper its own way?** (The question this phase is done on.)
2. Which way was the most fun, and which felt like a chore?
3. How long did each fight take, and how many times were you popped?
4. Which of its moves (lunge, slam, big breath) caught you most?

Write down the results here (one row per tester):

| Tester | Date | Beat it as virus / shifter / bacterium (yes/no) | Own way each time? | Fight time (virus / shifter / bacterium) | Popped (times) | Most fun way | Notes |
|---|---|---|---|---|---|---|---|
| | | | | | | | |

If a species can only win by plain fighting (its trick never came up, or didn't help), that trick needs to be stronger or easier to find before Phase 18. If one species wins far faster every time, its trick comes down.

## Phase 17.4: what to try (about twenty minutes)

Each species now has its own way to make the dust keeper fight easier. A note under the boss bar says when one works.

- **Sneaking (every species):** while it isn't after you (it hasn't spotted you, or lost you), take one of the six arena cells, or as the bacterium plant a colony on its wall. It **loses a ninth** of its health each time, up to 6 times, which leaves only its last stage. Do it while it's chasing you and nothing happens.
- **The virus:** your copies can't hurt it, but **6 copies hitting it within 3 s** make it stop to eat them and **stall with its nucleus open**: ram it then. Easiest with **Lytic storm** (V) near it, or by sending all your copies at it (hold Q). Once per stage.
- **The shape-shifter:** use **New shape** (V) and it **loses track of you** for as long as it lasts: it stops chasing, calls off an attack it was warning of, and doesn't notice you. Use the time to sneak cells, or line up a ram during a stall. **Ram it and it finds you again.**
- **The bacterium:** **Bloom** (V) with one of your colonies in its air sac and within reach: spores burst at it and it **stalls with its nucleus open**. Once per stage. Colonies on its wall are also safe rooms to rest and regrow plates.

1. As each species, did its trick feel like your own way of beating it?
2. Was sneaking all 6 times worth the effort, or too easy?
3. Did once per stage feel right for the copies' and Bloom's free stalls?
4. Did New shape feel strong enough, or too strong?

## Phase 17.3: what to try (about fifteen minutes)

The dust keeper now gets **a new move in each stage**, and its air sac gets harder as you go. To get to stage 2 or 3 fast, take the fight as in 17.2: ram the glowing nucleus during each stall. **Shift+F11** gives exp for a harder ram if the fight is too long.

- **Stage 1** is the same as before: lunges only.
- **Stage 2 adds the slam.** Its moves go lunge, slam, lunge, slam. For the slam it **rears back** and shakes, the **wall glows yellow** where it'll hit, and a line under the bar says "get off the wall!". After 1.2 s it hits the wall and a **yellow ring runs across the whole air sac** in about 2 s.
  - Crawling when the ring passes you: **you lose 1 plate**. Swimming: it passes under you. Try both.
  - As the bacterium: every **colony** the ring passes **shrinks a size**, and a seedling is wiped out.
- **Stage 3 adds the big breath.** Its moves go lunge, slam, big breath. It **swells up** with its mouth open, waits for the lungs to breathe in, then **pulls everything in the air sac towards it for 3 s**.
  - Drift and you're pulled into its mouth and swallowed. **Swim straight away** (or dash) and you get away: the pull is a little slower than you swim.
  - **Crawling on a wall, it can't move you.** Your copies get pulled in and eaten.
- Every move still ends in a **stall with the nucleus glowing**.
- **The air sac gets harder:** in stage 2 it **breathes 1.3 times as fast** (the lobes close in quicker), in stage 3 **1.6 times**, only while you're inside. **Mucus blobs** appear on its wall: 2 in stage 2, 4 in stage 3. They grab you like the mucus in the bronchi (tap the move keys to wriggle free) and stay until it's beaten.

1. Did you see the slam coming in time to swim off the wall? Was 1.2 s enough?
2. Could you escape the big breath by swimming away? Did gripping a wall feel like a real choice?
3. Did the faster breathing and the mucus make the later stages feel harder, or just messier?
4. As the bacterium: did losing colony sizes to the slam feel fair?

## Phase 17.2: what to try (about ten minutes)

The macrophage in the far air sac is now **the dust keeper**, the lungs boss: the same look, four times the size (8 m across), too big to follow you into the neck.

- Swim into its air sac: a **bar** shows across the top of the screen, split into its **three stages**. It drifts about the middle until it notices you.
- It attacks like a giant neutrophil: it **warns** (a line shows where it'll go), **lunges** with its mouth open, then **stalls**. Caught by the lunge, you're **swallowed**: break free the same way as from a macrophage (mash or hold left click).
- During the stall its **nucleus glows** and the bar turns gold ("nucleus open!"). **One ram there hurts it** (double damage); after that hit the nucleus dims until the next stall. Rams anywhere else do nothing, and it barely moves when you hit it.
- It has **18 health, 6 a stage.** A short note says when it reaches stage 2 and its last stage.
- **Leave the sac** (or get popped) and it heals, but only to the top of the stage you reached: a stage you've beaten stays beaten.
- **The cough waits for it.** Take 14 of the 23 cells with it still there and a line says the cough is waiting; beat it and the cough starts.
- Beating it pays **60 exp, 8 genetic material and its notebook page** (Immune section). It stays beaten, even after a reload or a trip to the bloodstream.

The slam and the big breath (its stage 2 and 3 moves) came in 17.3 (see above).

1. Did you work out on your own that only the glowing nucleus hurts it?
2. Did the fight feel too long, too short or about right? (About 9 stalls with a plain ram, fewer at higher levels.)
3. Did healing to the top of your stage when you left feel fair?

## Phase 17.1: what to try (about five minutes)

The lungs have a new room: **the dust keeper's air sac**, where the lungs boss will live. Go through the right air sacs, past the membrane, and look for a narrow neck on the far side (not the way out, which is shut until the lungs are taken).

- It's bigger than the right air sacs. Watch the walls: lobes swell into the room on every **breath out** and shrink back on the breath in.
- **Six cells** line its walls, and they count towards taking the lungs: there are **23 cells** now, and the cough comes at 14. The bacterium can plant colonies here too.
- The **macrophage** lives here now. For now it's the normal macrophage; it becomes the boss in 17.2.

1. Did you find the neck without being told where it was?
2. When the lobes swell in, does the room feel noticeably tighter?
3. Did taking the arena's cells with the macrophage in the room feel too dangerous, or about right?

## Phase 16 check: the "done when" test (about seventy minutes)

Phase 16 is done when **players can say which species they prefer and why.** Play the lungs three times, once as each species, each from a **new game**, without reading the 16.x sections below first (they're the reference if something is unclear). Every run goes the same way: take the lungs over (60%), survive the cough and get out through the throat.

To get the other species without playing for an hour first: in a new game, press **Shift+F11** (+25 exp) **twice** for level 3 (the shape-shifter) or **six times** for level 5 (the bacterium). Then rest in a resting cell (E) and press **T** until you're the one you want. **F11** (+10 genetic material) once or twice lets you try a mutation or two from the species' own branch (**G** inside a cell or a colony).

**Run 1: the virus (about 20 minutes).** Spikes, docking with cells, copies. Skill: Decoys (C). Ultimate: Lytic storm (V).
- What did you lean on most: hiding in cells, your copies, or ramming?
- When did you use the Lytic storm? Did it turn a fight or a stuck moment around?

**Run 2: the shape-shifter (about 20 minutes).** Fast and fragile, with the quick jab. Skill: Shift (C) changes your spike anywhere. Ultimate: New shape (V).
- Did the speed make up for having only 4 plates?
- Did you use Shift to change spikes on the move, or only to get antibodies off you?

**Run 3: the bacterium (about 25 minutes).** Slow and tough. No getting inside cells: plant colonies on the walls (hold E), and they grow, spread and count towards taking the lungs. Skill: Slime shield (C). Ultimate: Bloom (V).
- Did you take the lungs mostly with cells or with colonies? Did you let colonies grow, or plant new ones by hand?
- Did you lose colonies to scraping neutrophils? Did you go back to save them?

**After all three:**
1. **Which species do you prefer, and why?** (The question this phase is done on.)
2. Which one would you never pick again, and why?
3. Did the three feel like three different ways to play, or one way with different numbers?
4. Was any of them clearly stronger or weaker than the others at taking the lungs?

Write down the results here (one row per tester):

| Tester | Date | Prefers | Why | Would never pick | Time to take the lungs (virus / shifter / bacterium) | Notes |
|---|---|---|---|---|---|---|
| | | | | | | |

If testers can't say why they prefer one (or every answer is "the virus, it's the one I know"), the species need to differ more before Phase 17: likely the bacterium's colonies or the shape-shifter's Shift. If one species takes the lungs much faster every time, its numbers come down.

## Phase 16.5: what to try (about ten minutes)

Each species now has a **branch of its own** on the mutation screen (**G** inside a cell or a colony), next to the shared Stealth and Mobility. Shift+F11 for exp and F11 for genetic material if you want to try them all.

- **The virus:** Entry, as before.
- **The shape-shifter:** Disguise: Block spike, Long shift (antibodies lose you for 7 s after a Shift), Star spike, Lasting shape (New shape lasts 30 s). The spikes are shared: grow the Block spike as either virus and both have it.
- **The bacterium:** Biofilm: Quick planting (1 s), Fast growth (a size every 40 s), Tough mats (scraping takes 8 s), Wide bloom (45 m, 3 spores).
- **The notebook (Tab):** reaching level 3 and 5 fills in the shape-shifter's and the bacterium's pages in the You section.

1. Did each species' own branch feel like it belonged to that species?
2. As the shape-shifter, did sharing the spikes with the virus make sense, or did it feel odd to see them in two places?
3. Which own-branch mutation did you buy first, and why?

## Phase 16.4: what to try (about fifteen minutes)

Play as the **bacterium** (level 5, switch with **T** at a resting cell) in the lungs. Your colonies now **live**:

- **They grow.** A new colony is a small **seedling**. Every minute you play in that zone it grows a size: a **mound**, then a wide **mat**. Slip into one (**E**) to see its size and how long until it grows. **Shift+F9** grows them all a size at once if you don't want to wait.
- **They spread.** A mat buds a new seedling on the wall nearby every 90 seconds (a blob flies out and sticks), up to 12 colonies in a zone. Buds pay nothing; only planting by hand pays exp and genetic material.
- **They take the lungs.** Each colony counts like a cell you've taken, and a mat counts as two. The lungs cough at 60% (11 of 17), cells and colonies added up. The colony readout shows the lungs' share; so does the body map.
- **They get scraped.** A neutrophil that sees one of your colonies on its patrol swims over and scrapes it for 4 seconds: it shrinks a size, and a seedling is scraped away. A macrophage eats any seedling it bumps into, and once the zone is on alert it goes looking for them. They notice colonies from further away as the alert rises. A banner tells you when a colony is being scraped and how far away it is: **lash** the scraper (left click) to knock it off and the colony keeps its size.
- **Bloom (V):** fills like the other ultimates (planting a colony gives a tenth). Every colony within 30 m of you grows a size at once and throws 2 spores that start new seedlings on the walls nearby. It's loud: the zone's alert jumps. With no colony within 30 m it does nothing and keeps the charge.

1. Did your colonies feel alive? Did you notice them growing and budding without the readout?
2. Was taking the lungs with colonies too fast, too slow or about right compared with infecting cells as the virus?
3. Did you go back to save a colony that was being scraped? Was the banner clear enough to find it?
4. Did macrophages eating seedlings feel fair, or annoying?
5. When did you use Bloom: to spread, to grow a colony out of a macrophage's reach, or just when it was ready?
6. Of the three species, which do you prefer, and why?

## Phase 16.3: what to try (about fifteen minutes)

The **bacterium** is playable from **level 5** (Shift+F11 a few times gets you there). Switch at a resting cell with **T**. It's a blue-green rod with one long tail, 6 plates and 15% slower. It **never gets inside cells**: it builds colonies on the walls instead.

- **Colonies:** crawl onto a wall and **hold E** for 2 seconds. You can't move while it grows, and a hit or a swallow stops it. Colonies need 6 m between them. Each one pays like a cell: 2 exp, 1 genetic material and a tenth of the ultimate.
- **Resting in a colony:** **E** beside it slips you in. Nothing can see you, your plates grow back slowly, and **G** opens the mutations. If you're popped, you come back at the last colony you rested in.
- **Tail lash (left click):** a sweep where you are, no dash. It hits every immune cell in a wide arc in front of you for a point and shoves them well back.
- **Slime shield (C, 10 s):** a slime disc in front of you for 2 seconds. Lunges, jabs and swallows from the front bounce off; from behind they still land.
- **The body:** antibodies learn your coat (bottom right, one bar) and stick to it, and you can't swap it off. T cells ignore you.
- **Bloom (V)** charges but does nothing yet: it needs growing colonies (16.4, now built: see above).

1. Did planting colonies feel like a good stand-in for getting inside cells? Was 2 seconds of holding too long with immune cells about?
2. Did you plant colonies where you needed them (by a fight, on the way to a chest), or wherever you happened to be?
3. Was the tail lash fun to use? Did the wide arc make crowds easier than the virus's ram?
4. Did the slime shield save you? Was it clear which side it covered?
5. Of the three, which species do you prefer, and why?

## Phase 16.2: what to try (about fifteen minutes)

The **shape-shifter** is playable from **level 3** (Shift+F11 gives 25 exp if you want to get there fast). Rest in a resting cell and press **T** to switch; T again switches back. It's a longer apricot bean covered in short nubs, with 4 plates (plus any from levels) and 25% more speed.

- **Quick jab (left click):** faster and shorter than the virus's ram, ready again sooner, a point of damage with any spike.
- **Shift (C, 8 s):** grows your next spike right where you are, no cell needed, and the antibodies fall off and lose you for 4 seconds. With only the Wedge grown it still shakes them off; buy the Block or the Star (G inside a cell) to change spikes too.
- **New shape (V, charged like the virus's ultimate):** for 20 seconds every spike counts as fresh. Antibodies don't stick, T cells leave you and your cells alone, and the body learns nothing about your spike. The nubs light up and turn while it's on, and the HUD counts it down. To try it against antibodies and T cells, press F9 until the body stage reaches T cells (bottom right).

1. Does the shape-shifter feel faster and more fragile than the virus? Did 4 plates feel too few?
2. Did the quick jab feel snappy, or just weak? Could you beat a neutrophil with it?
3. Did you use Shift to get antibodies off you? Did 4 seconds feel long enough to matter?
4. When New shape was on, could you tell? Did you use it to slip past a T cell or save a cell it was checking?
5. Which species do you prefer so far, and why?

## Phase 16.1: what to try (about ten minutes)

You have a **skill** and an **ultimate** now, shown under the exp bar.

- **Decoys (C):** three copies swim off and wait for about 15 seconds. Immune cells go after them instead of you. It needs 12 seconds to come back.
- **Lytic storm (V):** the bar next to it fills as you play: a tenth for each cell taken, a quarter for each immune cell popped, a bit for slipping past one. When it's full, V bursts every sleeping cell of yours nearby and sends all your copies at the nearest immune cells. It's loud: the zone's alert jumps.
- **Species:** rest in a resting cell to see the species. The note says when each unlocks (16.2 made the shape-shifter playable at level 3).

1. In the right air sacs, did Decoys get a neutrophil off you? Did you use it to sneak, or to set up a fight?
2. How long did the Lytic storm take to charge? Did it feel like a reward when it was ready?
3. Did the storm feel too strong, too weak or about right? (Four copies pop a neutrophil.)

## Phase 15 check: the "done when" test (about seventy minutes)

Phase 15 is done when **a player who fights and explores reaches the heart gate's level (5), and one who only sneaks can see what they're missing.** Play these two runs from a **new game** each, without reading the 15.x sections below first (they're the reference if something is unclear). Note your level and exp (under the plates) at the moments asked.

On paper it's tight: popping every immune cell once, opening the three sugar chests and taking the lungs over comes to 142 exp, and level 5 needs 140. Popping a cell again when it comes back pays half, and every extra cell you take pays 2, so a real run should have a little more. That's what this check finds out.

**Run 1: fight and explore (about 35 minutes).** Finish the lungs and swim to the heart gate in the bloodstream (off the heart junction, where you arrive). Fight every immune cell you meet, look for side passages, and open every chest you find.
- What level and exp did you have when the lungs coughed you out? And at the heart gate?
- Which chests did you find (six in all: four in the lungs, two in the bloodstream)? Which passages did you miss?
- If you were short of level 5 at the gate: did the note tell you what to do, and did you go back for it or give up?

**Run 2: sneak only (about 35 minutes).** The same route, **without ramming once**. Hide, crawl, slip past cells, and open chests when it's safe.
- What level and exp did you have at the heart gate? (On paper a sneaky run makes about 88: level 3.)
- Did you notice the "slipped past" notes? Did they make sneaking feel worth it?
- Looking at the gate's note, did you want to go back and fight for the rest, or did it feel like a wall?

Write down the results here (one row per run):

| Tester | Date | Run (fight / sneak) | Level and exp: lungs done | Level and exp: heart gate | Chests found (of 6) | Notes |
|---|---|---|---|---|---|---|
| | | | | | | |

If the fighting run regularly ends short of level 5 at the heart gate, the slice needs a little more exp (a fourth sugar chest, or a bit more per pop) before Phase 16. If the sneaky run feels like a dead end rather than "fighting would have been faster", the sneaking pay goes up.

## Phase 15.4: what to try (about five minutes)

The heart gate (in the bloodstream, off the heart junction) now needs **level 5** as well as the lungs taken over.

- **Swim up to it** early on: the note over the gate says what's still missing, e.g. "Take over the lungs and reach level 5 (you're level 1, 140 exp to go)". The body map (M) says the same when you pick the heart.
- **Shift+F11** gives 25 exp, to watch the note count down. At level 5 the level-up note says you're strong enough for the heart gate.

1. Before reading this, did you know what the heart gate wanted from you?
2. By the time the lungs were taken over, what level were you? Short of 5, or past it?

## Phase 15.3: what to try (about fifteen minutes)

There are **food chests** now: a pocket of one nutrient at the end of a narrow side passage. Six in all: four in the lungs, two in the bloodstream.

- **Find them:** each passage leaves a round chamber (the carina, the air sacs, the bloodstream's two junctions) and ends in a small room with the chest in its far wall. The nutrient glints a little.
- **Open one:** swim up until the prompt says **Hold E absorb**, then hold E for two seconds. You can't move while you absorb. Let go early, or get hit, and you start over.
- **What's inside:** **sugar** (white crystals) gives 15 exp, **iron** (rust-red lumps) mends every cracked shell plate, **fat** (yellow droplets) gives 4 genetic material. An emptied chest stays empty, even after you quit and continue.

1. How many of the six did you find without being told where they are? Which passage did you miss?
2. Did you save the iron chest for when you were hurt, or open it straight away?
3. Did absorbing next to the right air sacs ever get you hit? Did two seconds feel too long, too short or fair?

## Phase 15.2: what to try (about ten minutes)

Sneaking now pays a little exp too, less than fighting.

- **Infect a cell** (dock with it, or let your copies get in): 2 exp each, shown as "+2" next to the exp bar.
- **Slip past an immune cell unseen:** swim within about 4 m of one, get round it and away without it ever noticing you (no "?" over it, no chase), and you get 3 exp and a note: "Slipped past a neutrophil unseen." Backing off the way you came doesn't count. Each cell pays once until you leave the zone. A T cell that ignores you because your spike is fresh doesn't count.

1. Did you notice the "slipped past" note? Did it make you try to sneak past more cells on purpose?
2. Does sneaking feel worth doing next to fighting, or not worth the risk? (A pop pays 10 to 25, a slip past 3.)
3. Was there a time you got past a cell unseen and got nothing, or got exp when it clearly saw you?

## Phase 15.1: what to try (about ten minutes)

You have **exp and a level** now, shown under your plates (**Lv** and a gold bar).

- **Pop an immune cell** (ram it until it bursts): it leaves a little cloud of **gold bits** where it was. They wait there; swim within about 7 m and they drift to you. A neutrophil is worth 10 exp, a T cell 20, the macrophage 25.
- **The same post pays less:** a popped cell comes back after about a minute. Popping that one pays half, and after that nothing ("no exp left in this neutrophil until you come back to this zone"). Leave the lungs and come back and it's fresh.
- **Levels:** level 2 at 20 exp, then each level needs 10 more than the last (level 5, the heart gate's level later on, takes 140). Each level makes you a little faster, regrows plates a little quicker and makes rams shove and daze a little more; level 5 adds a point of ram damage. Levels 3, 6 and 10 each add a **shell plate**, which arrives whole.
- **Shift+F11** gives 25 exp, to try levels quickly.

1. Do you notice the bits and go and collect them? Is 7 m the right pull?
2. Does a level-up feel like anything, or only a number? (Try level 1 against level 5 with Shift+F11: does the speed show?)
3. After a full fight in the right air sacs, what level are you?

## Phase 33 check: is fighting fun by itself? (about fifteen minutes)

Phase 33 is done when **fighting a macrophage and two neutrophils is fun by itself, and you want to do it again.** The numbers are first guesses, so say what feels wrong even if you can't say why.

**1. Your combos.** Find a neutrophil and try each of these:

| Do this | You get |
|---|---|
| Click four times | A chain that ends in a flurry |
| Hold | A heavy hit |
| Click, then hold | An uppercut |
| Click twice, then hold | A skewer that goes through everything in line |
| Click three times, then hold | A slam that throws everyone near you |
| Dash, then click straight away | A dash strike, and the chain goes on |
| Jump (Space), then click straight away | A dive |

- Do the clicks flow, or do you wait for the game? Does holding ever happen when you meant to click?
- Can you read the hit number without looking away from the fight?

**2. Their chains.** Let each one attack without hitting back first, until you know its rhythm.
- **Neutrophil:** three slashes, then it's dizzy.
- **Macrophage:** a grab, then a slam (get out of the ring).
- **T cell:** a feint with a thin line, then the real stab with a thick one.
- Dash just as an attack lands. The chain stops and the cell stays open for longer. Is that worth the risk?

**3. The group.** Press **Shift+F8** to go to the heart, then **Shift+F1**: a macrophage and two neutrophils swim in ahead of you. Press it again for a fresh group. (Both are playtest keys. In the lungs only the two neutrophils come, because the macrophage there is the boss.)
- Did you always know who was about to attack, also from behind you?
- Was it hard but fair, too easy, or a mess? Which of the three did you go for first, and why?
- Hide in a cell near the fight first, then come back and press **F** (Burst) after three hits in a row. Did you see it coming?

**4. Elites and ambushes.** In the heart (**Shift+F8**), look for a neutrophil with a thick pale outline, then infect eight cells.
- Could you tell it was stronger before it hit you? Did you work out how to stop it?
- When the ambush came, was the warning enough? Did they come from somewhere fair?

| Tester | Date | Fun by itself? (1 to 5) | Fair? (1 to 5) | Again? (yes / no) | Notes |
|---|---|---|---|---|---|
| | | | | | |

## Phases 37, 38, 40 and 42: can a new player find their way? (about twenty minutes)

Best with somebody who has never played. Start a **new game** and say nothing.

**1. The tutorial (42.2).** Twelve steps, each waits until it's done.
- Which step took longest, and what did they try first? Did they ever do something the card didn't mean?
- After it, can they tell you what the bar at the bottom is for, and how to dodge?

**2. Tab and the ultimate bar (42.1).**
- Do they hold Tab without being told again? Is anything still on screen that they never look at?

**3. Statues (37).** Rest at the first one, swim on, then press **M** and go back to it.
- Did they see the statue before they were next to it? Did they know what it was for?

**4. The map (38).** Ask them to point at where they are, then to turn the map so it matches what they see.
- How long did it take? Could they find the way to the goal from the map alone?

**5. The Esc menu (40).** Ask: "What does your skill do?" and "How do you do an uppercut?"
- Did they find Germs and Combos by themselves?

| Tester | Date | Tutorial clear? (1 to 5) | Map clear? (1 to 5) | Got lost? | Notes |
|---|---|---|---|---|---|
| | | | | | |

## Phase 36: is it worth looking around? (about ten minutes)

Start in the lungs and let them play. The trader floats near the statue in the bronchi.

- Did they notice the trader without being told? Did they know they could talk to it?
- Did they go looking for sugar after they heard about it? How many crystals did they find in ten minutes?
- How many coins did they have after ten minutes, and what did they want to buy? (Flower 30, Santa hat 100, top hat 130.)
- Did the hat ever get in the way of seeing the fight?

| Tester | Date | Coins after 10 min | Sugar found | Bought what? | Notes |
|---|---|---|---|---|---|
| | | | | | |

## Phases 36.2 and 36.3: menus and trees (about fifteen minutes)

**1. The menus.** Press **Esc**. Ask, without letting them click: "Where would you change the sound? Where would you read about a cell? What does your ultimate do?"
- Did they point at the right button at once? Did they use the colour, the picture or the word?
- Can they tell which button leaves the game?

**2. The tree.** Take a few cells, then press **G** inside one.
- Can they say what the seven colours mean? Did they know what they could grow and what they couldn't yet?
- What did they pick first, and why? Did they notice it in the next fight?
- Change to the shape-shifter (level 3) or the bacterium (level 5) in a resting cell and open the tree again. Did it feel like another germ, or the same one in another colour?

**3. Which powers are too strong or never worth it?** Pack hunt, Counter, Stolen face and Toxin are the ones most likely to be too strong.

| Tester | Date | Menus clear? (1 to 5) | Tree clear? (1 to 5) | First three picks | Too strong / useless | Notes |
|---|---|---|---|---|---|---|
| | | | | | | |

## Phase 39.1: favours (about fifteen minutes)

Start in the lungs. Puff floats in the bronchi, the round room where the airway splits, near the trader, with a yellow mark over its head.

- Did they see the mark and go to it without being told? Did they read what Puff said, or click through?
- **Did they smile?** At which line? Was any line not clear?
- Did they always know what to do next? Did they use the arrow or look around by themselves?
- Were the two neutrophils fair, or did they come at a bad moment?
- After the gift, did they want to find the next neighbour?
- Ask them to follow the main goal again. Did they find the button in Esc, Quests?

| Tester | Date | Funny? (1 to 5) | Clear? (1 to 5) | Did all three steps? | Wanted another? | Notes |
|---|---|---|---|---|---|---|
| | | | | | | |

## Phase 14 check: the "done when" test (about forty minutes)

Phase 14 is done when **a fight with a neutrophil feels fair and readable, and a player can still finish the lungs without fighting.** Play these three runs from a **new game**, in order, without reading the 14.x sections below first (they're the reference if something is unclear). Every immune cell in the lungs is in the air sacs: a neutrophil patrols each side, and the macrophage drifts in the right air sacs. The trachea and bronchi have none.

**Run 1: the sneaky run (about 25 minutes).** Finish the lungs (60% infected, the cough, out through the throat) **without ramming once**. Hide in cells, crawl, read the patrols, use copies as decoys. Being spotted is fine; fighting isn't.
- Did any immune cell leave you no choice but to fight? Where?
- How many times were you hit, swallowed or popped? Did each one feel like your mistake?

**Run 2: the neutrophil fight (about 10 minutes).** In the right air sacs, let a neutrophil see you and fight it until it pops. Then do it again with **two** at once (raise the alert by bursting a cell, or wait for reinforcements).
- Could you always tell when the lunge was coming and where it would go?
- Did you land a ram on the stalled, glowing nucleus? Did you get a perfect dodge without trying?
- How many plates did one neutrophil cost you? Two?

**Run 3: everything else (about 5 minutes).** Get swallowed by the macrophage on purpose and break out (then once more, too slowly). Press **F9** until the T cells stage and meet the T cell with a learned spike, then a fresh one.
- Was anything confusing, unfair, or not worth the trouble?

Write down the results here (one row per tester):

| Tester | Date | Lungs without fighting? (yes / no, where it failed) | Neutrophil fair and readable? (1 to 5) | Plates lost: one neutrophil / two | Notes |
|---|---|---|---|---|---|
| | | | | | |

If the lungs can't be finished without fighting, or the neutrophil scores under 3, that's what to fix before Phase 15.

## Phase 14.5: what to try (about fifteen minutes)

The **killer T cell fights back** now. It's calm and precise, and it picks its fights:

- **It only fights a learned spike.** While the spike you're wearing is one the body has learned, it notices you, comes for you and attacks. Wearing a fresh spike, it ignores you completely (it doesn't even notice you, and bumping into it is harmless) unless you hit it first. Swap spikes mid-chase and it loses interest.
- **The precise strike:** within about 6 m it stops, turns to face you and a **thin yellow line** locks on. The line follows you for the first part of a second, then it thickens and is set. Then it **jabs**, fast and straight along it: in its way, you lose **2 plates**. Step sideways once the line is set, or dash right at the end of the aiming for a **perfect dodge**.
- **Its weak spot** (the glowing nucleus) opens for a second **after each jab**, and for as long as it's **checking one of your infected cells**. A ram there does double damage. It takes 4 damage to pop.
- **Save a cell:** ram it while it checks one of your cells. The check stops, the cell is saved (for now: if it loses you, it walks back and starts the check again from zero), and it turns on you, whatever spike you're wearing.

To meet one: in the lungs, press **F9** until the T cells stage; one arrives at the right air sacs. To get a spike learned, stay in the open wearing it for about a minute (antibodies starting to stick to you is the sign).

1. Can you read the thin line, and tell when it's set? Is there time to step aside?
2. With a fresh spike, does it feel right that it ignores you? Did you think to swap spikes to calm it down?
3. Try saving a cell: does hitting it mid-check feel like a good trick, or is it too easy?
4. Is the T cell the hardest regular enemy, as intended, without feeling unfair?

## Phase 14.4: what to try (about ten minutes)

Being **swallowed by a macrophage** is a fight now, not just a toll. Only the macrophage swallows you whole: a neutrophil or T cell you bump into knocks off **1 plate** and shoves you away instead.

- **Swallowed:** touch a macrophage and you're pulled inside. It stops, swells and shudders, and a meter appears: **mash left click** to fill it. Eight presses gets you out; you have **4 seconds** (the thin bar under the meter drains, red near the end). Nothing else can see or catch you while you're in there.
- **Break out in time:** you burst out the way the camera looks, lose nothing, and the macrophage is **dizzy for 2 seconds**: ram it, or get away. Nothing can catch you for a moment after.
- **Too slow:** it spits you out **3 plates lighter**. With 3 plates or fewer left, that pops you back to your resting cell (you lose nothing else, and the zone calms down).
- **Copies help:** up to three copies following you near the macrophage push from outside, so fewer presses are needed. They can't get you out on their own, and it doesn't eat them while it holds you.
- **Hold instead of mash:** in the pause menu (Esc), **Break free: mash the key** switches to **hold the key**: hold left click and the meter fills in 2.5 seconds.

The macrophage is in the right air sacs.

1. Get swallowed on purpose. Is it clear what to press, and how much time is left?
2. Is 8 presses in 4 seconds about right? Too easy means being swallowed doesn't matter; too hard means mashing hurts.
3. Burst a cell first and get swallowed with copies following. Can you feel them helping?
4. Try the hold setting. Is it still a little tense, or free?
5. After breaking out, do you go for the ram or swim away?

## Phase 14.3: what to try (about ten minutes)

The **neutrophil fights back** now, in three beats you can read:

- **The warning:** once it's sure of you and within about 7 m, it stops, **glows yellow and shakes**, and a **yellow line** shows where it will lunge. The line follows you for the first half of the warning, then it thickens and is set.
- **The lunge:** it shoots along the line, fast. In its way, you lose **1 plate** and get shoved aside (with a note saying how to avoid it). Off the line, it misses. Swimming into it also knocks a plate off (since 14.4; before, it swallowed you).
- **The stall:** after the lunge it stops, dizzy, and its **lobed nucleus swells and glows**: the weak spot. The brackets turn yellow with **"weak spot! x2"**, and a ram then does double damage ("critical!"). It takes 3 damage to pop, so one Wedge ram on the weak spot (2 x 2) pops it.
- **Perfect dodge:** press **Shift** in the last moment of the warning (or as the lunge is about to reach you): **time slows** for a second and you stay untouchable a little longer. Plenty of time to turn and ram it as it stalls.
- Ramming it **during the warning** dazes it and cancels the lunge.

1. Can you tell when the line is set, and is there time to get off it?
2. Does the perfect dodge window feel fair (not too strict, not free)?
3. Is the stall long enough to land a ram, and is the weak spot easy to see?
4. Does a fight with one neutrophil feel winnable without plates to spare? With two?

## Phase 14.2: what to try (about ten minutes)

You can fight back now. **Left click is the spike ram** (docking is **E** only).

- **Soft lock:** corner brackets sit on the immune cell your attacks will go at: the one nearest the middle of your view, then the closest (within 14 m, not behind a wall). **X** (or middle mouse) moves the lock to the next cell to the right; a cell you picked turns the brackets gold and stays locked while you can see it.
- **Spike ram (left click):** you pull back for a tenth of a second (since 20.3a), then make a short dash at the locked cell. The first cell it meets flashes, gets knocked back and is **dizzy** for a moment (it spins, can't see you and can't swallow you), and you bounce off. When it comes round it knows exactly who did that and comes for you. Each spike rams differently:
  - **Wedge** pierces: 2 damage.
  - **Block** shoves: 1 damage, a big knockback and a longer daze.
  - **Star** spreads: 1 damage, and it also hits every cell within a few metres of the one you rammed.
- **Health pips** under the brackets: a neutrophil takes 3 damage, a T cell 4, a macrophage 6. At none it **pops** and a new one swims in at its post about a minute later. Fights are noisy: rams and pops draw nearby cells and raise the alert a little.
- **Dash (Left Shift):** a quick burst where you're steering, untouchable for a split second (nothing can swallow or hit you), then a short cooldown. It also lets go of the surface you're crawling on. Dash at the end of an attack's warning for a perfect dodge (see 14.3).
- The two bars at the bottom left fill up when the ram and the dash are ready again.

1. Is it clear which cell you're locked on, and does switching go where you expect?
2. Do the three spikes feel different enough to be worth swapping in a fight?
3. Is the daze long enough to get away, or to hit again?
4. Does the dash get you out of a macrophage's reach in time?

## Phase 14.1: what to try (about ten minutes)

You now have **shell plates**: the five hexagons in the top left (they move down while the **F1** readout is showing).

- **Resting cells** are the big round cells with a hexagon door, dim pink until you use one. There are three in the lungs (near the top of the trachea, in the carina where the bronchi split, and near the end of the right bronchus) and two in the bloodstream (in the heart junction near the start, and in the lung junction by the lungs gate).
- Press **E** next to one to slip in. No receptor to fit. The first time it **lights up mint** and becomes your checkpoint. Every time, it **refills every plate** and hides you until you press **E** again.
- **Being swallowed** (until the break-free fight in 14.4) knocks off **2 plates** and spits you out a few metres away. A lost plate flashes and stays cracked.
- **Plates regrow** slowly (one every 6 seconds) while you're inside an infected cell. The plate growing back fills up from the bottom.
- Lose the last plate and you're **popped**: back at the last resting cell you lit, with every plate, nothing else lost. The zone calms right down: the alert empties and the immune cells go back to their patrols.

1. Get swallowed on purpose in the right air sacs. Is it clear how many plates it cost, and where you came out?
2. Get popped. Do you come back where you expected? Does the calm zone feel like a fair restart?
3. Are the resting cells easy to spot and to tell apart from host cells, lit and unlit?
4. Does resting in an infected cell to regrow plates feel worth it, or too slow?

## Phase 13.4: what to try (about five minutes)

Press **M** while playing for the **body map**, an anatomy chart of the whole person. Time stands still while it's open; **M** or **Esc** closes it.

- Each part is filled by its state: **mint** when taken, filling up from the bottom while you're infecting it, **white** when open, **grey** when locked, and **faint** for the parts that come after the eight organs (eyes, nose, mouth, skin and hands, feet). The bloodstream is the red dot at the top of the chest, with vessels running down the arms and legs.
- **Click a part** to see its state, its progress (for example *8 of 17 cells infected (47%)*), what opens it (*Finish the lungs to open its gate*), and one line about what it does in the body.
- A dot shows **where you are**.
- The strip along the bottom is the **body clock**: today's day, and when the fever, antibodies and T cells arrive.

1. Open the map early, then again after infecting a few cells. Can you see the lungs filling up?
2. Is it clear what you need to do to open the heart?
3. Does the timeline make the coming immune stages feel like a threat you can plan around?

## Phase 13.3: what to try (about ten minutes)

The notebook is now a real screen. Press **Tab** while playing; time stands still while it's open, and **Tab** or **Esc** closes it. Pages are listed on the left by section, and the ones you haven't found are blank **?** slots that tell you how to fill them. The count at the top says how many of the **19** pages you've found.

| Section | Pages | How you find them |
|---|---|---|
| Cells | Airway lining, ciliated, goblet, basal, club cell | Scan them |
| Immune system | Macrophage, neutrophil, killer T cell | Scan them |
| Immune system | Antibodies, interferon alarm, fever | They fill in the first time they happen to you |
| The body | Trachea, bronchi, air sacs, mucus, cilia, red blood cell | Scan them (aim at the airway walls, a blob of mucus, a cilia stripe, a red blood cell in the bloodstream) |
| The body | The cough | Fills in when the host coughs |
| You | Your virus | There from the start |

Only cells and immune cells pay genetic material when scanned, so the mutation budget is the same as before. A new page shows a card at the side, and the notebook opens on the newest page you haven't read.

1. Find as many pages as you can in the lungs. Did any feel impossible to find?
2. Read a few. Was each one short enough, and did its last part (what it means for you) help?
3. Scanning walls now shows a name in the middle of the screen. Is that useful or in the way?

## Phase 13.2: what to try (about five minutes)

Every mutation now shows on the virus, so you can read a build at a glance. The parts are grey-box shapes until the art phase.

| Mutation | What you see |
|---|---|
| Block spike / Star spike | A small bud on the shoulder with that shape on its tip |
| Quick lock | A collar half way up the spike |
| Crowd entry | Three nubs round the base of the spike |
| Quiet burst | A padded band round the middle |
| Slow alarm | Dark spots on the sides and back |
| Slick coat | A glossy, slightly blue shell |
| Faint | A paler shell that blends into the tissue |
| Strong tail | Thicker, longer fibers |
| Sure grip | A pad on the tip of each fiber |
| Long spring | Two swept-back fins on the sides |
| Against the current | A fin along the back |

The mutation screen has a turning model of **your virus** beside the tree. Buy something and it pops in on the model. Your swarm copies wear the same mutations at their size (a copy grows a little tail for Strong tail, since it has no fibers).

1. Get some material with **F11**, open the screen inside an infected cell (**G**), and buy a few. Did you see each one appear?
2. Come out and look at the virus and the swarm. Can you tell what you've grown without opening the screen?
3. Which part looks wrong, too small, or hard to see?

## Phase 13.1: what to try (about fifteen minutes)

The virus now grows. You earn **genetic material** as you go: **1** for each cell you infect (or your copies do), **2** more when a cell bursts, and **1** for each new thing you scan. A small note at the top of the screen tells you each time.

Spend it on **mutations**, but only in the safe room: **inside an infected cell, press G**. Time stands still while the screen is open. There are three branches of four, and each needs the one above it:

| Entry: getting in | Stealth: staying unseen | Mobility: getting around |
|---|---|---|
| Block spike (2) | Quiet burst (2) | Strong tail (2) |
| Quick lock (4) | Slow alarm (4) | Sure grip (4) |
| Star spike (5) | Slick coat (5) | Long spring (5) |
| Crowd entry (6) | Faint (6) | Against the current (6) |

The whole tree costs 51; a run through the lungs earns about half of that, and **there are no refunds**. You now **start with the Wedge spike only**: Block and Star are mutations. The lungs can still be taken with Wedge alone (13 of the 17 cells are wedge cells). **F11** gives 10 material for testing.

1. Play the lungs from a new game. What did you buy first, and why?
2. Was there a moment you wished you'd chosen differently?
3. Did you notice each mutation working (faster swimming, mucus letting go sooner, quieter bursts...)? Which ones felt like nothing?
4. Is the material coming in too fast or too slow?

## Phase 12.4: what to try (the whole lungs, 20 to 40 minutes)

The lungs now end properly. Once you've infected **11 of the 17 cells** (60%), the lungs' set piece begins:

- **The warning (about 8 seconds):** the host says their chest feels tight, the breathing goes fast and ragged, the view trembles more and more, and a hint tells you to grab a wall.
- **The cough:** three blasts over about 6 seconds, each one a sharp breath in and then a blast out. If you're swimming, it throws you back up towards the throat. You lose nothing, but you'll have to come back down. Copies of you that were following get scattered and wait where they land (**R** calls them back). If you're crawling on a wall, you hold your place. If one blast knocks you loose, grab a wall again before the next.
- **After:** the lungs count as taken, the red way out off the right air sacs opens, and the heart gate in the bloodstream unlocks.

For a full run, start a **new game** and play the lungs from the top without F10. Time yourself.

1. How long did the lungs take? (The target is 20 to 40 minutes.)
2. Did the warning give you enough time to grab a wall? Did you understand what was coming?
3. Ride out one cough swimming and one crawling. Does it feel like a big moment, or just a shove?
4. Afterwards, describe the cough in a sentence, as if telling a friend. (That's the "done" test for this phase.)

## Phase 12.3: what to try (about ten minutes)

The air sacs now breathe:

- **Right air sacs** (the way out): a membrane now splits the chamber between the bronchus and the way out. It has three ways through. Two have dark doors that slide open as the lungs fill and shut as they empty. The third is plugged by an alveolus that swells into it on the in-breath and shrinks back on the out-breath. There's always one way open, but which one depends on the breath.
- **Left air sacs**: an alveolus sits beside each cell and swells over it on every in-breath. Docking takes a moment, so open these cells on the out-breath.
- **Immune cells** are placed around this now. The trachea and bronchi have none. In the right air sacs, a neutrophil patrols your side of the membrane and the macrophage guards the far side, by the way out (reinforcements come in that way too). One neutrophil patrols the left air sacs.
- **The lungs' alert** rises a bit slower than in the old test room and settles a bit faster once you're out of sight, since the lungs take 20 to 40 minutes.

1. Cross the right membrane twice: once through a door, once past the alveolus. Do you start reading the breath to choose?
2. Open a left air sac cell while the alveolus beside it breathes. Too fiddly, or a nice bit of timing?
3. Get spotted in the right air sacs and watch the alert. Does it feel fair: enough time to react, and does it calm down?

The question: **do the air sacs feel alive, like the room itself is breathing?**

## Phase 12.2: what to try (about ten minutes)

The two bronchi (below the carina) now fight back, the way real airways clear themselves:

- **Cilia stripes** (pale bands along the walls, with stripes running up them) sweep anything near the wall back up towards the throat, in waves. Crawling over a stripe drags you back; swimming down the middle of the airway gets past.
- **Mucus** (yellow-green blobs on the walls) creeps slowly up the airway. Touch one and you're stuck: it carries you up with it, and immune cells spot you more easily. **Tap the move keys** (or swing from side to side) to wriggle free. Copies of you following nearby tug you out even if you do nothing. If it reaches the top of the bronchus with you still in it, it lets go. You can't be grabbed again for a moment after you get free.

1. Crawl down a bronchus along a cilia stripe, then try the middle. Does the difference read without being told?
2. Get stuck in mucus on purpose. How many taps did it take, and did it feel like wriggling or like a chore?
3. Burst a cell to get some copies, then get stuck again with them following. Do they visibly help?
4. Get stuck in the right bronchus near the air sacs and see whether the neutrophil notices you.

The question: **do the bronchi feel like a place that's trying to push you out, without being annoying?**

## Phase 12.1: what to try (about ten minutes)

A new game now starts the way the story does: you're breathed in at the top of the **trachea**. It's the tutorial, with no immune cells. A short hint at a time shows up at the bottom of the screen and goes away once you've done what it says. Anything you work out yourself is never shown. The trachea runs down to the **carina**, which splits into the **right and left bronchi**. Each ends in a round chamber of **air sacs** with cells to take and immune cells to dodge. The air pulls you in on each breath and pushes back a little on the out-breath.

The way out to the bloodstream (red, off the right air sacs) stays shut until the lungs are taken, which happens after the cough (12.4). **F10** starts the cough straight away.

Please start a **new game** for this one (old saves keep their old place).

1. Play the trachea without reading the hints first. Did any of them come too late, too early, or tell you something you already knew?
2. Get into the first lining cell low in the trachea (the goblet cell next to it doesn't fit your spike: that's on purpose).
3. Find both air sac chambers. Is it clear which way to go at the carina?
4. Press **F10** and sit out the cough (about 15 seconds), leave by the red gate, and come back in from the bloodstream. You arrive at the right air sacs.

The question: **without help, did you get from being breathed in to your first infected cell, and how long did it take?**

Mucus and cilia (12.2), breathing air sacs and immune tuning (12.3), and the cough (12.4) are still to come.

## Phase 11: what to try (about ten minutes)

The bloodstream is now a hub laid out like the real pulmonary circuit. You start in the **heart junction**, a round chamber. The **pulmonary artery** leaves it and climbs to the **lung junction**, where the lungs gate is. The **pulmonary vein** comes back another way: out into a wide, slow pool, then through a narrow stretch where the blood rushes, and back into the heart junction. The blood only flows one way round, so the way back is always forward. A stream of red blood cells rides the whole loop.

1. Press **F10**, leave the lungs by the red gate, then grab a red blood cell (**E**) and ride it all the way round once without swimming. Does riding feel faster and better than swimming?
2. Find the lungs gate (mint, off the lung junction), go through, then come back out. You arrive back at the lung junction.
3. Find the heart gate off the heart junction. With the lungs counted as taken (**F10**) it's mint and open, and since 25.1 it leads into the heart. Press **F10** again and it turns red and solid.
4. Try swimming against the flow in the narrow part of the vein. You shouldn't make it. That's on purpose: it pushes you round the loop.
5. Try crawling on a junction's wall, and look for places where you can slip out of the vessels (please tell me if you find one).

The question: **was getting from the start to the lungs gate and back something you'd do for fun, or just a corridor?**

## Phase 10: what to try (about ten minutes)

Boot now opens a **title screen** (Continue / New game). The game is split into two zones for now: the **bloodstream** and the **lungs** (the infection room, for now). See-through mint discs are **gates**: swim through one to fade into the other zone. Everything is grey-box; the real layouts come in Phases 11 and 12.

1. Start a new game, infect a couple of cells, then swim through the gate into the other zone and back. The cells you took should still be yours.
2. **Esc** opens the pause menu: Resume, Save, Restart this organ (only in the lungs) and Save and quit to title.
3. Quit to the title (or close the tab), come back and press **Continue**. You should be where you were, on the same day, with the same spike and the same infected cells.
4. In the lungs, infect a few cells, wait a day or two, then **Restart this organ**. The clock goes back to the day you came in and the cells go back to how they were.
5. It also saves by itself as you go through a gate and when you slip into a cell ("Saved" flashes at the top right).

The question: **did anything not come back the way you left it?**

## Phase 9: what to try (about fifteen minutes)

The body now keeps time: one day a minute. **Fever** comes on day 3, **antibodies** on day 5 and **T cells** on day 7. The panel at the bottom right shows the day and how well the body knows each of your three spikes (Wedge, Block, Star). A bar turns red past the tick: that spike is learned. The shape on your spike's tip shows which one you're wearing. Two new **club cells** have a Star receptor.

Try it without reading on first: play the room for ten minutes and see whether you notice the body catching on, and what you do about it. Then:

1. Watch the Wedge bar fill while you swim in the open (it doesn't while you're inside a cell, and it fills faster after day 5). Every cell you infect teaches it a bit more.
2. After day 5, once the Wedge is learned, antibodies (yellow Y shapes) drift over and stick to you. Each one slows you down and makes you easier to spot.
3. Get into a cell you've infected and press **T** to grow a Block or a Star. The antibodies fall off at once. The old spike's bar slowly drains while you don't use it.
4. With the Star, open a club cell. With the Block, open a goblet cell.
5. On day 7 a **T cell** (pale blue) comes in and works through your infected cells one by one: a bar fills over it while it checks a cell, then the cell is destroyed. It only goes after cells opened by a learned spike, so cells you took with a fresh spike are safe. If you're inside a cell when it's destroyed, you're pushed out.

**F9** skips to the next stage if you don't want to wait.

The question: **did you notice that the body had learned you, and did you swap spikes without being told to?**

## Phase 8: what to try (about fifteen minutes)

The infection room now has a **macrophage** (big, slow, amber when it notices you) and two **neutrophils** flying patrol loops, one high and one low. The faint cones show where each is looking. The alert meter is at the bottom right.

1. Watch a neutrophil's loop for a while, then cross the room behind it. When one looks at you, a **?** fills over it. Get out of its cone (or behind a cell) before it fills and it loses interest.
2. Let one fill. At **!** it dashes faster than you can swim, but only for about two seconds, then it stops to get its breath back. Use that pause to break line of sight.
3. Crawl along the floor or a wall: you're half as easy to spot.
4. Get swallowed on purpose. You come back at your last infected cell (or the room's entrance if you haven't infected one) with a couple of seconds of safety, and the alert drops by half.
5. Burst a cell and watch the alert jump and the immune cells come over to look. Keep making noise until the meter passes the second tick (**Alarmed**): a third neutrophil comes in through the south wall. Hide in a cell and let it calm down: the meter settles faster while you're hidden, and the extra neutrophil leaves once it's back to calm.
6. Send a few copies at the macrophage (aim at it, **Q**): it stops to eat them and sits still while it digests. Send copies to wait somewhere a neutrophil can see them: it goes after the decoy.
7. You can scan both kinds (hold right mouse) for their notebook entries.

If you want to practise infecting without them, **F8** turns the immune cells off.

The question: **was getting caught fair?** Could you always see it coming (the ?, the cone, the colour), and did you feel you could get away? Too easy, too hard, or about right?

## Phase 7: what to try (about fifteen minutes)

Same infection room, now with two **basal cells** (tough: they need three virions docking at once). Once you're inside a cell, the banner shows the choice and a countdown to the cell's alarm.

Play the room twice:

**Quiet run.** Hide in every cell (**E** while inside) before the countdown ends. No alarm goes out and no shields go up. When the easy cells are all asleep, hold **F** to wake every one at once: they all burst, the alarm goes off everywhere, and you get a big swarm. Send three copies at each basal cell (**Q** three times while aiming at it, or hold **Q**).

**Loud run.** Burst every cell (**F** while inside). Each gives you four copies but sets off a wider alarm a couple of seconds later. Race it: aim at the nearest healthy cell and send a copy before its shield goes up. Copies infect quietly. Dock with a basal cell yourself while at least two copies are following you.

Also try: aim at a sleeping cell and tap **F** to wake just that one; send copies at a wall and watch them wait there (they'll be decoys for the immune system in Phase 8); press **R** to call them back. Copies fall apart after two minutes.

The question: **did both runs work, and did they feel different?** Which did you prefer, and was there a moment where the choice felt real?

## Phase 6: what to try (about ten minutes)

The infection room has twelve cells: six lining cells, four ciliated cells and two goblet cells. Your spike is a **Wedge**; the readout counts the ten cells it can open.

1. Put a cell in the middle of the screen and hold **right mouse** to scan it. A notebook card appears. **Tab** opens the notebook.
2. Swim up to the receptor (the dark shape on the cell) until the prompt says **E dock**. Press E.
3. Turn your spike (the mint shape) with **A / D** until it sits inside the socket. Hold it there while the lock bar fills. The socket swings, and jolts on every heartbeat.
4. Too slow and the suspicion bar fills: the cell throws you off and raises its shield.
5. Once inside, **E** leaves (from Phase 7 on, that's "hide"). The cell stays yours. **F7** brings you back to it from anywhere.
6. A few seconds after each infection the alarm goes off: nearby cells put up a shield (a pale bubble) for about 18 seconds, then pass the warning one ring further. Plan the order you take cells in.
7. Try a goblet cell. Its receptor is a Block, which your Wedge can't open.
8. Infect all ten.

The question: **does the tenth cell still feel good?** Say which part got dull (the scan, the swim over, the turning, the waiting for shields) and whether the ciliated cells were hard in a fun way or an annoying way.

## Phase 5: what to try (about five minutes)

The breathing room has four markers. Turn the sound on: the heartbeat is a placeholder, but it's the clock.

1. Watch the dark gate in the first membrane. It slides open as the lungs fill and shuts as they empty. Time your swim through it.
2. Past the gate, the three pink air sacs swell on every inhale and squeeze the middle of the room. Find the gap and wait for it.
3. The vent on the west side blows you up to a ledge, but only while breathing in. On the breath out it pushes you down.
4. The flaps in the second membrane open for a moment after each beat, and a gust pushes you through. Get close and go on the beat.
5. Press **F5**. Try the presets: **Asleep** is slow and easy, **Panicking** is fast and hard. Drag the sliders.
6. Tick **Body still** and try the room again. This is the comparison for this phase.
7. Press **F2**: the vessel's current now surges on every beat.

The question: **is the room more interesting breathing than standing still?** Also say whether the timing windows felt fair, too tight or too loose.

## Phase 4: what to try (about five minutes)

The crawl course is a closed grey room. Seven dark discs sit on surfaces that need crawling (or a swim) to reach; they turn mint when you touch one, and the readout counts them.

1. Steer into the floor (hold Ctrl, or point the camera down and press W). You grab on and the legs switch from trailing to walking.
2. Walk up the ramp to the shelf, then straight into the wall above it. You should tip up onto the wall without stopping, and the camera should roll with you.
3. Keep going onto the ceiling. Walking upside down should still feel like W is "away from me" and D is "to my right".
4. Walk off the edge of the hanging beam and the top of the pillar. You should wrap around the edge, not fall off.
5. Spring off the ceiling (Space) and swim to the floating island. Grab its side and crawl round to its underside.
6. Crawl through the low tunnel and onto its roof from the inside.
7. Press F2 and grab the vessel wall. Crawling ignores the current, so you can walk upstream through the squeeze.

The question: **can you cross the room without the camera or controls getting confused?** If something went wrong, say where (which surface or edge) and what happened.

## Phase 3: what to try (about five minutes)

1. Let go of everything and drift. The current should carry you along the vessel, faster in the middle than near the wall.
2. Swim against the current in the wide parts (you should win), then in the narrow squeeze (you should barely hold still: the water there is much faster).
3. Grab a red blood cell (they're the grey discs) and ride it. Let go while looking somewhere: you keep the cell's speed plus a small push.
4. Find the vent in the big chamber and swim over it. It throws you upward.
5. Hug a wall and swing the camera around. It should never show the outside of the vessel.

Then answer one question: **was it fun with nothing else in it?** If not, say what felt off (too floaty, too slow, too twitchy, the camera, the current).

## Tuning without code

All the numbers that decide how swimming feels are in `Assets/_Project/Data/SwimSettings.asset`. Change them in the Inspector during Play mode and the change applies at once:

- **Max Speed**: top speed relative to the water
- **Acceleration**: how snappy steering is
- **Coast Drag**: how fast you settle into the current when you let go
- **Stroke Frequency / Stroke Amount**: the rhythm and strength of each push
- **Ride Reach / Release Boost**: how close you need to be to grab a cell, and the push when you let go

Crawling has its own asset, `Assets/_Project/Data/CrawlSettings.asset`:

- **Crawl Speed / Acceleration / Braking**: how fast and snappy walking on surfaces is
- **Grab Reach / Grab Min Dot**: how close and how directly you must steer into a surface to grab it (raise Grab Min Dot if you grab walls by accident while swimming)
- **Spring Speed / Let Go Speed**: the push off a surface with Space or Ctrl
- **Probe Reach / Lose Surface Grace**: how hard it is to fall off an edge
- **Camera Turn Sharpness / Camera Return Sharpness**: how fast the camera rolls onto a new surface, and back to level when you swim

The body rhythm is on the **Body Rhythm** object: base heart and breathing rates, how much of each breath is breathing in, how long the valves stay open, and how fast the rates change. Each moving piece (Breath Gate, Air Sac, Heart Valve, Breath Updraft, Valve Current, the Vessel) has a rhythm component where you pick its channel, a phase offset and invert.

Each cell type is an asset in `Assets/_Project/Data/Cells/` (Lining, Ciliated, Goblet, Basal): receptor shape, how far and fast the receptor swings, how hard it jolts on the beat, how close the fit must be, how long the lock takes, how long until the cell gets suspicious, how many virions must dock at once, and its notebook entry. The **Host Cell** component also has the burst settings (copies per burst, how long before the burst alarm, how much further it reaches). The swarm (speed, lifetime, how long copies take to dock) is on the player's **Swarm Controller**.

The immune cells are under **Infection Room > Immune Cells**. Each **Macrophage** or **Neutrophil** component has its sight range and angle, how long it takes to notice you, speeds, and (for neutrophils) its patrol route. How visible you are while crawling and the grace after being caught are on the player's **Immune Target**, with the break-free struggle under **Swallowed: breaking free** (presses needed, seconds you have, plates lost if you fail, how near copies must be to help, how long the macrophage stays dizzy, how far and fast you come out). How fast the hold setting fills the meter and how much each copy pushes are in `BreakFreeMeter.cs`. The plates themselves (how many, how fast they regrow inside an infected cell, the short moment after a hit when no other hit lands) are on the player's **Shell Plates**. Your moves are on the player too: **Soft Lock** (range, how wide the lock looks, how hard it holds on), **Spike Ram** (speed, length, cooldown, reach, bounce) and **Dash** (speed, length, how long you're untouchable, cooldown). What each spike's ram does (damage, knockback, daze, spread) is in `CombatMath.Ram`. The perfect dodge (how slow, for how long, the longer untouchable time) is under **Perfect dodge** on **Dash**. The neutrophil's attack (how close it starts, the warning time and how much of it follows you, lunge speed, distance, damage and shove, the stall time, the perfect-dodge window) is under **Lunge** on each Neutrophil component. The T cell's strike (how close it starts aiming, the aiming time and how much of it follows you, jab speed, distance, damage and shove, the recovery time, the perfect-dodge window) is under **Precise strike** on the **T Cell (template)**. How many hits each immune cell takes, how long until a new one swims in, and what bumping into a neutrophil or T cell costs you (plates and shove) are under **Fighting** on its Macrophage, Neutrophil or T cell component (0 hits means its kind's own number). How loud each kind of noise is lives in `NoiseEvents.cs`.

The body clock (seconds per day, which days bring fever, antibodies and T cells, how much faster the fever makes immune cells, how quickly spikes are learned) is on the **Body Clock** component of the **Body Rhythm** object. How hard antibodies slow you and how much they make you stand out are on the player's **Immune Target**; how many antibodies there are and how fast they home in are on the room's **Antibody Cloud**. The T cell's speeds and how long it spends checking a cell are on **T Cell (template)** under the room's immune cells. The alarm timings (delay, radius, shield time) are on each cell's **Host Cell** component; change them on one, or select all twelve and change them together. Rebuilding the sandbox resets the cell-type numbers to the ones in `SandboxBuilder.cs`.

The current itself is on the **Vessel** object (`Base Flow Speed`, `Max Flow Speed`, `Wall Slowdown`). The vessel's shape is in `SandboxBuilder.cs`. Run Lysogenic → Rebuild Sandbox after changing it.
