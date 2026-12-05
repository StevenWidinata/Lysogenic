# Lysogenic: Game Design Document

Version 2, 2026-12-04. Status: pre-production, no code yet.
Build plan: [ROADMAP.md](ROADMAP.md)

## 1. The game in one line

**A stealth exploration game where you play a virus. You slip into cells, choose whether to hide inside them or burst them open, and spread through a living body before its immune system learns your shape.**

- **Engine:** Unity 6.6 (6000.6.12f1), Universal Render Pipeline
- **Platforms:** browser first, then Windows/Mac, then Android/iOS
- **Players:** single-player. Input and camera code don't assume one player, so co-op can be added later.
- **Audience:** general gamers. The biology is real, but it's there to make the game interesting, not to quiz anyone.
- **Inspirations:** Plague Inc. (spreading and evolving), Subnautica (getting lost in a strange place), Slime Rancher (warm and approachable), Ori (atmosphere). None of their content, characters or look is copied.

## 2. Why it's fun: three pillars

Every feature has to serve at least one of these. If it doesn't, it gets cut.

### Pillar 1: You are tiny, and the world is alive
The body is not a static level. It **breathes, beats and digests**, and the levels move with it.
- In the lungs, each breath swells the air sacs and pulls a current through them. Gaps open on the inhale and close on the exhale.
- In the heart, the valves open on the beat, so getting through is a rhythm puzzle.
- In the stomach, a meal arrives and acid floods the lower chambers.

The heartbeat is the game's clock and its music. Players should feel the body's rhythm before they understand it.

### Pillar 2: Quiet or loud
Every infected cell asks one question: **hide or burst?**
- **Hide (lysogenic):** your DNA sleeps inside the cell. It's safe and silent, but your spread is slow.
- **Burst (lytic):** the cell explodes into a swarm of copies of you. It's fast and powerful, but the immune system notices.

Stealth players and aggressive players both get a full game out of the same systems.

### Pillar 3: The body learns you
The immune system is not a set of fixed enemies. **It adapts to whatever you keep doing.** Antibodies are made to fit your current surface shape. Keep the same shape for too long and every antibody in the body is hunting it. Mutate your spikes and they lose track of you for a while.

This is real biology (antigenic drift), and it keeps you from settling on one build.

## 3. The player: the virus

- A round capsid body with **swappable surface spikes**. The spikes are your abilities, so you can see a player's build at a glance.
- **Tail fibers** fold in when swimming and spread out as legs when crawling on tissue. One character handles both movement modes.
- No dialogue. Its personality comes through animation: it squeezes through gaps, gets stuck in mucus, goes still when a macrophage drifts by.
- The virus itself is fictional. Its parts borrow from real viruses, and the encyclopedia explains which parts are real.

## 4. Story and tone

### The host has a life
You never see the person you're inside, but you hear them: muffled, through the tissue. They cough, talk on the phone, say they're feeling off, drink coffee (and their heartbeat speeds up), go to sleep (and the body slows down). Later, medicine arrives as a zone event. That outside world sets the mood, gives the body a schedule, and makes "invading a person" feel strange and a little funny instead of grim.

The tone is curious and mischievous, never gory. The host gets sick, never dies.

### Structure
- The game opens with the virus being breathed in. The airway is the tutorial.
- Each organ is a **chapter**, and the bloodstream connects them.
- The **body clock** counts in-game days and drives the immune system's escalation (section 6.6).
- **Losing:** the immune system clears you from the organ. You restart at the start of that organ, and the body clock rolls back to when you entered. You never lose the whole campaign.

### Endings (proposed)
Which ending you get depends on how you played:
- **The sneeze (mostly loud):** you take over every organ, reach the throat and ride a sneeze out into a new host. That unlocks New Game+, where the immune system starts out remembering your last shape.
- **Latent (mostly quiet):** you settle into the host's cells and become a permanent hidden passenger. It's a quiet ending, and fitting for a game named after the lysogenic cycle.

## 5. Loops

| Loop | Length | What happens |
|---|---|---|
| Moment | about 30 seconds | Move through living terrain → scan → find a matching cell → slip in → hide or burst → deal with the alarm |
| Organ | 20–40 minutes | Spread to the control threshold → trigger the organ's set piece → open the way back to the bloodstream |
| Campaign | 6–10 hours (target) | Eight organs, a body clock that keeps escalating, the mutation tree, the encyclopedia, an ending |

## 6. Mechanics

### 6.1 Movement (two modes, built once, used everywhere)
- **Swim:** free 3D movement through fluid. Currents push you, and you can **ride** them or other cells (hitchhiking on a red blood cell is the fastest way around the bloodstream).
- **Crawl:** fibers grip tissue, so you can walk on walls and ceilings and spring off a surface into the fluid.
- The mode switches automatically when you touch a surface or let go. It's never a menu.

### 6.2 Scanning
Hold scan on a cell, structure or immune agent. You learn its receptor shape (needed for infection) and unlock its encyclopedia entry. Scanning is quiet, but staying in plain sight while you do it is not.

### 6.3 Infection: the receptor lock
Viruses get into cells by fitting their surface proteins to the cell's receptors, like a key in a lock.
- Every cell type has a receptor **shape**. The shapes stay readable for colourblind players, so they never depend on colour alone.
- Docking is a short skill moment: line up your spike with the receptor while the cell drifts, pulses or gets pushed by the current. Take too long and the cell gets suspicious.
- No matching spike means you need a mutation, or a different cell.

### 6.4 Hide or burst
After you get in, you choose:

| | Hide (lysogenic) | Burst (lytic) |
|---|---|---|
| Spread | Slow: the cell carries you through each division | Fast: the cell bursts into a swarm of copies |
| Noise | Barely raises the alert | Spikes the alert and calls patrols over |
| Later | Can be **woken up** at any time, so you can plant several cells and burst them all at once | Gone, but the swarm stays with you |

### 6.5 The swarm
Bursting a cell gives you **copies of yourself** that follow you around. They're the tactical resource:
- **Overwhelm:** some cells need several virions docking at once.
- **Decoy:** throw a group at a macrophage so it eats them instead of you.
- **Spread:** send copies to infect cells you can't reach yourself.

Copies are lost to the immune system, hazards and time. The swarm makes loud play feel powerful without turning it into combat.

### 6.6 The immune system
Mostly you avoid it, trick it and outlast it. You don't fight it.

| Agent | Arrives | Behaviour | How you deal with it |
|---|---|---|---|
| Macrophage | From the start | Slow drifter, swallows you on contact | Avoid it, or feed it decoys |
| Neutrophil | From the start | Fast, patrols set routes | Read its route and time your moves |
| Interferon alarm | From the start | Infected cells warn their neighbours, who raise shields | Hide quickly, or burst before the warning spreads |
| Fever | Mid-game event | The whole zone heats up and immune agents speed up | Stay low and use the cooler areas |
| Antibodies | After set days | Made to fit your current spike shape. They stick to you and slow you | Mutate your spikes so they stop matching |
| T cells | Late game | Destroy infected cells, including sleeping ones | Protect key cells and spread your bets |

**Two layers of pressure:**
- **Zone alert:** goes up with noise (bursting, being seen, alarms) and comes down while you're hidden. Higher alert means more patrols and faster responses.
- **Body clock:** days pass while you play in zones, and stop in menus. Set days bring in fever, then antibodies, then T cells.

Getting caught sends you back to your last infected cell, so taking risks never costs much.

### 6.7 Mutations
You collect **genetic material** by bursting cells and scanning, then spend it on mutations. Every mutation physically changes the virus.

| Branch | Examples |
|---|---|
| Entry | New spike shapes (to open new cell types), faster docking, docking with several virions at once |
| Stealth | Quieter bursts, slower interferon alarms, a surface coat that antibodies can't grip |
| Mobility | Faster swimming, stronger grip, longer jumps, steering while riding a current |

Spikes are swapped at infected cells (they work as safe rooms). A swap is your answer to antibodies that have learned your shape.

### 6.8 The encyclopedia
It's styled as a **microscopist's notebook**: ink diagrams, handwritten labels, slide photos. Every entry has three short parts: *what it is*, *what it does in the body*, and *what it means for you*. Reading it is optional, but every entry gives one gameplay hint.

### 6.9 Progress
- **Per organ:** % infected, with a control threshold that opens the organ's set piece.
- **Whole body:** a map that looks like an anatomy chart, showing every organ's state, the body clock and the coming immune escalations.

## 7. Zones

The world is connected zones that load one at a time, so it fits the memory limits of browser and mobile builds.

| # | Zone | Movement | Signature mechanic | Set piece |
|---|---|---|---|---|
| 0 | Bloodstream (hub) | Swim | Fast currents, riding red blood cells, organ gates | The first trip into the heart's pull |
| 1 | **Lungs (first organ)** | Crawl in airways, swim in air sacs | Breathing changes the space, mucus traps you, cilia sweep you back | **The cough:** the whole zone blasts outward, and you grip on or ride it out |
| 2 | Heart | Swim, timed | Valves open on the beat | Get through all four chambers on one beat sequence |
| 3 | Stomach | Crawl | Acid level rises and falls with meals | **Meal time:** an acid flood you escape upward |
| 4 | Intestines | Crawl and swim | Gut bacteria factions, and phages you can recruit | Turn the microbiome against the gut lining |
| 5 | Liver | Crawl | Detox cells break down anything that stays put | Medicine arrives, and the liver turns hostile |
| 6 | Kidneys | Swim | Filters reject the wrong size, so you shrink or swell with mutations | The filtration chase |
| 7 | Brain | Swim along signals | Blood-brain barrier, ride neuron signals | Get through the barrier past microglia |

The play order of zones 2 to 7 is still to be decided. The table shows one possible order.

## 8. Look and sound

### Art rules
1. **Everything is lit from behind.** There's no sun in a body. Light shines *through* tissue, the way a hand glows over a torch: warm reds, soft pinks, a deep translucent glow from within. This one rule sets Lysogenic apart from generic "neon microscope" art.
2. **Wet and soft.** Glossy highlights, subsurface scattering, slow wobble. Nothing hard or metallic except medicine, which should look clinical and foreign.
3. **Stylized, not realistic.** Simple shapes and big readable silhouettes. Detail comes from shaders and lighting, not dense models, which is buildable alone and runs on phones.
4. **Each organ has its own palette.** For example: bloodstream deep red and amber, lungs pale pink and cold blue air, stomach acid green on dark mauve, brain violet-grey with white signal light.
5. **Immune cells read as characters.** The macrophage is a slow, hungry blob. The neutrophil is a twitchy patroller. T cells are calm and precise. Behaviour tells you who's who before any UI does.

### Interface
- A small HUD: zone alert, the body clock and swarm count, placed at the edges.
- The menus, map and encyclopedia use the notebook and anatomy-chart style. No sci-fi holograms.

### Sound
- The **heartbeat is the metronome**. Music layers come in and drop out with the zone alert.
- The outside world comes through muffled: the host's voice, their room, the coffee machine.
- Every immune agent has a sound you can recognize, so you can hear danger before you see it.

## 9. Controls
- **Desktop/web:** WASD and mouse, full gamepad support, remappable keys
- **Mobile:** virtual stick, plus tap buttons for scan, dock, burst and swarm commands
- All input goes through Unity's Input System.

## 10. Accessibility
Receptor shapes don't depend on colour. The game has subtitles for the host's voice and important sounds, a reduce-motion setting (camera shake, the breathing sway), remappable controls, and adjustable immune difficulty.

## 11. Saving
The game autosaves on zone exit and at infected cells. The browser version saves in the browser, and desktop and mobile save to local files. No accounts.

## 12. Scope
- **Full game:** eight zones, both endings, New Game+.
- **First milestone (vertical slice):** the bloodstream plus the lungs, built to final quality and playable in the browser. Nothing else gets built until people who play the slice want more.

## 13. Open questions
- Play order of zones 2 to 7
- The virus's name
- How many in-game days a full campaign lasts
- Whether the host gets a name and a face in the endings
- Whether New Game+ moves to a different body (for example, a child or an athlete, with a different immune system)
