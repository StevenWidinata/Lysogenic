# Lysogenic: Ideas

Ideas for the game that aren't built yet. Each one says where it would fit in the [roadmap](ROADMAP.md) and whether it changes something in the [design doc](GDD.md). Nothing here is decided until it moves into those two documents.

Added 2026-12-06. The decisions below are now in the roadmap (Phases 14–18, 33–35); the design doc still needs updating to match.

---

## 1. Many playable viruses and bacteria

**The idea:** lots of different viruses and bacteria to play as. Each has its own power-ups and its own stats: some are faster, some are slower. An encyclopedia covers every one of them.

**Expanded:**
- **Species with a role each.** Examples:
  - A small, quick virus that's fragile and can carry only a few copies.
  - A big, slow virus that can force its way into tough cells.
  - A bacterium that doesn't get inside cells at all. It sticks to the walls and builds a colony (a biofilm) that grows and shields it.
  - A phage that infects other bacteria rather than the body's own cells.
- **Stats** for each species: swim speed, crawl speed, grip, stealth, toughness, swarm size, docking speed.
- **A signature power** for each, built on real biology:
  - Flu: swaps spikes faster.
  - Rabies: rides nerves.
  - Tetanus: freezes immune cells nearby.
  - Cholera: floods a chamber.
  - Herpes: hides for longer than anything else.
- **Unlocking:** you unlock new species by finishing organs, through the quiz mode (idea 5), or with a currency earned in play.
- **The encyclopedia** gets a "germ catalogue" page for each species. It covers what the germ is in real life, what illness it causes, and how it plays.

**Where it fits:** the virus is currently one character with swappable spikes. A second species could join the slice; the rest arrive with the organs (Phases 25–30). The encyclopedia page format comes in Phase 13.3.

**Changes the design?** Yes, partly: the design doc says "you play a virus" (one character). Bacteria also spread differently from viruses. See the questions at the end.

---

## 2. A different minigame for infecting each organ

**The idea:** many smaller minigames while you infect the organs. The heart might have a puzzle; the lungs might have a different game. Only add these; don't change the flow that's already built.

**Expanded:** each organ has its own way into its cells, on top of the normal docking:
- **Lungs:** time your docking to the breath. On the inhale the receptors open wider, so the lock is easier.
- **Heart:** a rhythm game. Dock on the beat to slip through the valves.
- **Stomach:** a timing race. Get into the lining cells before the acid rises.
- **Intestines:** a trading puzzle. Swap genes with friendly bacteria to unlock a cell.
- **Liver:** a sorting puzzle. Disguise yourself as a nutrient to get past the detox cells.
- **Kidneys:** a size puzzle. Shrink or swell to fit through the filters.
- **Brain:** a signal puzzle. Copy a neuron's firing pattern to ride its signal.
- **Rare "jackpot" cells** in each organ need the minigame to open, and pay a bonus (extra material, a cosmetic, a species unlock).

**Where it fits:** the flow stays the same: scan, dock, then hide or burst. The minigame is an extra layer on top. Each organ's minigame comes with its own phase (heart in 25, stomach in 26, and so on); the lungs one could be added to the slice.

**Changes the design?** No, it adds to it.

---

## 3. A big map of the whole human body

**The idea:** a big map that really looks like a human, with the eyes, mouth, brain, head, hands and feet. Later, not now.

**Expanded:**
- New zones:
  - **Eye** (tears wash you out; the light blinds).
  - **Mouth** (saliva and teeth; the way in for some species).
  - **Skin and hands** (scrapes are a way in; washing hands is a disaster event).
  - **Feet** (a sweaty, warm place where fungi live).
  - **Nose** (a sneeze is the exit).
- **The body map** shows the whole person, organ by organ, as an anatomy chart. Each part colours in as you take it.
- **Ways in:** different species start in different places. Flu starts in the nose, tetanus in a cut on the hand, food poisoning in the mouth.

**Where it fits:** the whole-body map screen is already Phase 13.4 (it can show the whole body from the start, with locked areas greyed out). The new zones come after the planned eight organs.

**Changes the design?** No, it extends it. The design doc already plans a whole-body map and several organs.

---

## 4. Fighting the immune system, exploring, food chests, checkpoints

**The idea:** fight the body's immune system. Different viruses or bacteria have different styles of weapon. The game is explorable like an adventure game, with food to find (like chests in an adventure game), other enemies to fight on the way, and checkpoints.

**Expanded:**
- **Weapons by species:**
  - A virus fires toxin darts.
  - A bacterium lashes with its tail (flagellum).
  - A phage injects.
  - A fungus releases a cloud of spores.
- **Enemies to fight:** macrophages, neutrophils, antibodies, T cells and rival germs. Each would need a weak spot and an attack pattern.
- **Food chests:** pockets of nutrients (sugar, iron, fat) hidden in side passages. They give health, material, ammo or cosmetics.
- **Checkpoints:** you already respawn at your last infected cell. There could also be visible checkpoint spots: a "safe cell" you light up.
- **Exploration:** hidden side routes, secret areas in each organ, collectibles.

**Where it fits:** a fighting system would be a new system. Building it before the art lock (Phase 19) means the enemies' designs can show their weak spots.

**Changes the design?** Yes, the most of any idea here. Right now the game is **stealth first**: you avoid the immune system, and getting caught sends you back. Fighting would make it partly an **action** game. See the questions at the end.

---

## 5. Experience, a wardrobe, more minigames and other game modes

**The idea:** cool, explorable and adventurous, with fighting antibodies and other things that drop experience (exp). A wardrobe so the virus or bacterium can wear different clothes. Lots of fun minigames inside different organs. Different modes later, not only the one where you infect all the organs, such as a quiz about viruses and bacteria. As creative as possible.

**Expanded:**
- **Experience and levels:** enemies and chests drop exp; levelling up raises your stats. (This could replace or sit beside the genetic material from Phase 13.1; see the questions.)
- **Wardrobe:** cosmetics only, so they never change stats. Hats, scarves, glasses and capsid paint patterns. Seasonal sets: a lab-coat virus, a pirate bacterium. You get them from chests, jackpot cells and the quiz mode. They're visible in every cutscene and on the body map.
- **Other game modes:**
  - **Quiz mode:** quick questions about real viruses and bacteria. Right answers unlock catalogue entries and cosmetics.
  - **Time attack:** take one organ as fast as you can, with a leaderboard.
  - **Survival or endless:** how long can you last as the body's immune response keeps rising?
  - **Daily challenge:** a fixed species, organ and handicap each day.
  - **Arena:** waves of immune cells (if fighting is added).
  - **Doctor mode (a twist):** play as the immune system, hunting a virus.
  - **Co-op later:** the input and camera code already allow for a second player.
- **Minigame collection:** the organ minigames from idea 2 can be replayed on their own from the main menu.

**Where it fits:** exp and the wardrobe could arrive with the rest of progression (Phase 13). Cosmetics need the art style first (Phase 19). The modes are a new milestone after the main campaign.

**Changes the design?** Partly: exp is a second kind of progress beside genetic material; the wardrobe changes the tone a little (more playful); the modes add scope after launch.

---

## Decided (2026-12-06)

These answers come from you, asked one at a time. They go into the design doc and roadmap once the new phase plan is approved.

**Fighting**
- Like Genshin: enemies are out in the world, and you can fight them or ignore them. Fighting is how you earn **exp** and material. Ignore too much and you'll be too weak for the next organ.
- **Real-time fighting** in the level: aim, attack, dodge. When an immune cell grabs or swallows you, you **break free with quick key presses**, or take heavy damage.
- You have a **health bar**. Hits take health; food and some mutations heal you.
- **Dying** sends you back to the last checkpoint and you **lose nothing**.
- **Checkpoints** are placed spots in each organ (placement left to Claude).
- **A boss in every organ.** The lungs boss guards the right air sacs **before the cough**. The cough stays the finale.

**Progress**
- **Two kinds of progress:** exp levels you up (your stats rise a little each level). Genetic material buys mutations (new abilities).
- **Organ gates need both:** the previous organ finished, and that organ's **minimum level**.

**Playable species**
- **Viruses and bacteria.**
- The slice gets **three species**: the current virus, a **second virus** and a **bacterium**. Each has its own design, its own stats, and a full kit: **a basic attack, a skill and an ultimate**.
- The bacterium spreads its own way (colonies on the walls rather than getting inside cells).
- New species **unlock as you reach levels**.

**When**
- **Core systems go in the slice, before the art phase:** fighting, health and checkpoints, exp and levels, the three species, the lungs boss, food chests, and the lungs minigame.
- **Later:** the wardrobe, more species, new game modes (the quiz and others), and the rest of the body (eyes, mouth, head, hands, feet).
- The flow that's already built stays the same; these ideas are added on top of it.
