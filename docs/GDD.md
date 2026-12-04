# Lysogenic: Game Design Document

Version 1, 2026-12-04. Status: pre-production, no code yet.

## 1. Summary

You play a virus that has entered a human body. Spread through the organs and take control before the immune system wipes you out. It's a single-player 3D exploration game with stylized microscopic worlds. Real biology drives the puzzles, and an encyclopedia fills up as you discover things.

- **Engine:** Unity (6 LTS, Universal Render Pipeline)
- **Platforms:** browser (WebGL) first, then desktop (Windows/Mac) and mobile (iOS/Android)
- **Players:** single-player. Input and camera code should not assume one player, so co-op stays possible later.
- **Audience:** general gamers. Fun comes first and biology is the flavour. The encyclopedia goes deeper for players who want it.
- **Inspirations:** Plague Inc. (spreading, evolving), Subnautica (exploring unknown spaces), Slime Rancher (colourful, approachable), Ori (atmosphere)

## 2. Story

The virus gets in through the airways. Its goal is to establish itself in every major organ. The body fights back in two waves, as real immunity does:

1. **Innate immunity (from the start):** macrophages and neutrophils patrol, and fever and mucus act as hazards. They react to what you do.
2. **Adaptive immunity (arrives over time):** antibodies and T cells that learn your shape. They get stronger as days pass in the body.

You win when every organ is infected past its control threshold. You lose if the adaptive immune response clears the whole body first.

## 3. World structure

The world is connected zones, not one seamless open world. Each zone loads on its own, which keeps the browser and mobile builds within memory.

- **Bloodstream: the hub.** A network of vessels that carries you between organs. Organ entrances unlock as you progress.
- **Organs: the zones.** Each has its own look, cell types, hazards, immune defences and encyclopedia entries.

| # | Zone | Signature challenge | Movement |
|---|------|---------------------|----------|
| 0 | Bloodstream (hub) | Strong current, red blood cell traffic | Swim |
| 1 | **Lungs (first organ)** | Mucus traps you, cilia sweep you back toward the throat | Crawl on airway walls, swim inside alveoli |
| 2 | Heart | Pumping rhythm opens and closes the valves | Swim, timed |
| 3 | Liver | Detox cells break down anything foreign | Crawl |
| 4 | Stomach | Acid pools, pH hazard | Crawl |
| 5 | Intestines | Gut bacteria compete with you for space | Crawl and swim |
| 6 | Kidneys | Filters remove whatever is too small | Swim, size puzzles |
| 7 | Brain | Blood-brain barrier, neuron signal paths | Swim along signals |

The play order beyond Bloodstream and Lungs is still to be decided.

## 4. Core loop

1. **Enter** an organ zone from the bloodstream.
2. **Explore** and **scan** cells and structures (the scans fill the encyclopedia).
3. **Infect** cells by solving receptor puzzles.
4. **Choose** how to replicate in each infected cell: hide (lysogenic) or burst (lytic).
5. **Evade** immune cells as the zone's alert rises.
6. **Mutate** with the genetic material you've gathered to unlock abilities.
7. **Reach the threshold** in the organ, then travel on through the bloodstream.

## 5. Mechanics

### 5.1 Movement (two modes, built once, reused everywhere)
- **Swim:** free 3D movement in fluid, affected by currents.
- **Crawl:** stick to tissue surfaces, walk on walls and ceilings, jump between surfaces.
- Each zone marks which areas use which mode. Switching between them is automatic at the boundaries.

### 5.2 Scanning
You look at a cell or structure and hold scan. A short entry unlocks in the encyclopedia. Some puzzles need a scan first (for example, finding out which receptor a cell has).

### 5.3 Infection: the receptor puzzle
Real viruses get into a cell by matching surface proteins to its receptors, like a key fitting a lock. In the game:
- Each cell type shows a receptor shape.
- The virus has a set of spike proteins. Mutations add new spikes or change existing ones.
- If the spike matches, you get in. If it doesn't, you need a mutation or a different cell.
- Later puzzles combine this with zone hazards: getting to a cell while cilia push you back, for example, or timing your entry to the heartbeat.

### 5.4 The signature choice: lysogenic or lytic
After you get into a cell, you pick how to replicate:

| | Lysogenic (hide) | Lytic (burst) |
|---|---|---|
| Spread | Slow: the cell carries your DNA and copies it as it divides | Fast: the cell bursts and releases many copies |
| Immune alert | Small rise | Big spike |
| Use it when | Immune cells are close, or you want a safe foothold | You need to hit the threshold quickly |

Dormant (lysogenic) cells can be **activated** later, which turns them lytic. That lets you plant cells quietly and trigger them all at once.

*Accuracy note for the encyclopedia:* "lysogenic" is strictly a term for viruses that infect bacteria. In human viruses, the matching idea is called latency (herpes and HIV work this way).

### 5.5 Time pressure (two layers)
- **Body clock:** in-game days pass while you play inside zones. The clock stops in menus and the encyclopedia. At set days the adaptive immune response gets stronger: antibodies appear, then T cells. This is the long-term deadline.
- **Zone alert meter:** each zone has its own alert level, raised by bursting cells, getting spotted and staying near immune cells. Higher alert brings more patrols and faster immune cells. It drops slowly while you stay hidden.

### 5.6 Immune system as obstacles
Combat is not the focus. You mostly avoid, distract and outlast.
- **Macrophage:** slow, swallows you on contact. Avoid it.
- **Neutrophil:** fast, patrols set routes. Time your movement around it.
- **Antibodies (adaptive):** stick to the virus and slow it down. Shake them off, or mutate your surface so they no longer match.
- **T cells (adaptive):** destroy infected cells, so your progress can be lost. Protect key cells by keeping them dormant.

Getting caught sends you back to your last infected cell. You keep the zone progress you've made.

### 5.7 Mutations (progression)
Bursting cells and scanning give you genetic material, which you spend in a mutation tree. There are three branches:
- **Entry:** new spike proteins (receptor puzzles), better penetration
- **Stealth:** lower alert gain, antibody resistance
- **Mobility:** faster swim, stronger grip, current riding

The virus's look changes with its mutations. That replaces free-form customization, which would cost too much to build.

### 5.8 Encyclopedia
Short, friendly entries for every cell, structure and immune component you scan. Each entry has three parts: what it is, what it does in the body, and how it affects the virus. Collecting entries is optional, and some unlock hints.

### 5.9 Infection progress
- Per organ: % infected, with a threshold for "controlled".
- Whole body: a map screen showing every organ's state and the body clock.

## 6. Look and feel
- Colourful, stylized, low-poly-to-soft 3D. Anatomy inspires the shapes, but the scenes are not realistic.
- Each zone gets its own colour identity (for example: bloodstream deep red and warm, lungs pale pink and airy blue).
- Cells and immune components read as characters with simple faces or behaviours, not real organisms.
- The look is chosen to be buildable by one person. It relies on shaders, lighting and colour more than detailed models.

## 7. Controls (planned)
- **Desktop/web:** WASD and mouse, gamepad supported
- **Mobile:** virtual joystick plus tap buttons (scan, infect, mutate)
- All controls go through Unity's Input System, so a second player or a new device can be added without rewrites.

## 8. Saving
The game autosaves on zone exit and at checkpoints (infected cells). The browser version saves locally in the browser, and desktop/mobile save to local files. No online accounts at first.

## 9. Scope
The full game is the 8 zones above. The **first milestone (vertical slice)** is the Bloodstream hub plus the Lungs, fully playable with every core mechanic, running in the browser. Nothing else gets built until that slice is fun.

## 10. Phase plan

Each phase ends with a commit, a summary and a check-in before the next one starts.

| Phase | Goal | Delivers |
|---|---|---|
| **1. Design doc** | Lock the concept | This document |
| 2. Unity setup | A working project in git | Unity 6 LTS + URP project, Unity .gitignore, Git LFS for assets, folder structure, empty scene that builds to WebGL |
| 3. Movement prototype | Moving feels good | Swim and crawl modes, camera, Input System controls, grey-box test room |
| 4. Infection prototype | The core idea works | Scanning, receptor puzzle, lysogenic/lytic choice, infection % |
| 5. Immune prototype | Pressure and tension | Macrophage and neutrophil behaviour, zone alert meter, body clock, respawn |
| 6. Slice layout | One real journey | Grey-box Bloodstream hub and Lungs zone, zone transitions, save/load |
| 7. Progression | A reason to keep going | Mutation tree, genetic material, encyclopedia UI, whole-body map |
| 8. Art pass | It looks like Lysogenic | Stylized models, shaders and lighting for both zones, UI style |
| 9. Web release | Playable by others | Optimized WebGL build, published online, playtest feedback |
| 10+. | Grow the game | One new organ per phase, then desktop and mobile builds |

## 11. Open questions
- Play order of organs 2 to 7
- The virus's name and personality (silent or narrated?)
- Story framing: is there a narrator, or text logs only?
- How many in-game days a full run lasts
- Music and sound direction
