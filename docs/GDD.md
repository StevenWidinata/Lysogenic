# Lysogenic: Game Design Document

Version 3, 2026-12-06. Status: in production. The prototype systems and the slice layout are built (Phases 2–12), and progression has started (Phase 13.1).
Build plan: [ROADMAP.md](ROADMAP.md) · Ideas not yet decided: [IDEAS.md](IDEAS.md)

**What changed in version 3:** fighting, health and checkpoints; exp and levels beside genetic material; food chests; several playable species (viruses and bacteria), each with a basic attack, a skill and an ultimate; a boss and an infection minigame in every organ; the mutation tree as built in 13.1. The stealth flow that's already built stays exactly as it is. Everything new is added on top.

## 1. The game in one line

**An exploration adventure where you play a germ. You slip into cells, choose whether to hide inside them or burst them open, and spread through a living body, sneaking past the immune system or fighting it, before it learns your shape.**

- **Engine:** Unity 6.6 (6000.6.12f1), Universal Render Pipeline
- **Platforms:** browser first, then Windows/Mac, then Android/iOS
- **Players:** single-player. Input and camera code don't assume one player, so co-op can be added later.
- **Audience:** general gamers, kid- and teen-friendly. **Players learn how the immune system really works by playing it** (section 6.13): the biology is real, it's named as you experience it, and the game stays a game first. A separate quiz mode can test it later.
- **Inspirations:** Plague Inc. (spreading and evolving), Subnautica (getting lost in a strange place), Slime Rancher (warm and approachable), Ori (atmosphere), Genshin Impact (enemies out in the world that you can fight or walk past). None of their content, characters or look is copied.

## 2. Why it's fun: three pillars

Every feature has to serve at least one of these. If it doesn't, it gets cut.

### Pillar 1: You are tiny, and the world is alive
The body is not a static level. It **breathes, beats and digests**, and the levels move with it.
- In the lungs, each breath swells the air sacs and pulls a current through them. Gaps open on the inhale and close on the exhale.
- In the heart, the valves open on the beat, so getting through is a rhythm puzzle.
- In the stomach, a meal arrives and acid floods the lower chambers.

The heartbeat is the game's clock and its music. Players should feel the body's rhythm before they understand it.

### Pillar 2: Quiet or loud
Two questions come up all the time:
- **At every infected cell: hide or burst?**
  - **Hide (lysogenic):** your DNA sleeps inside the cell. It's safe and silent, but your spread is slow.
  - **Burst (lytic):** the cell explodes into a swarm of copies of you. It's fast and powerful, but the immune system notices.
- **At every immune cell: sneak past or fight?** Fighting earns exp and material but is loud. Sneaking is safe but leaves you weaker for the next organ.

Stealth players and aggressive players both get a full game out of the same systems. A player can finish an organ without fighting, though they'll reach the next gate at a lower level.

### Pillar 3: The body learns you
The immune system is not a set of fixed enemies. **It adapts to whatever you keep doing.** Antibodies are made to fit your current surface shape. Keep the same shape for too long and every antibody in the body is hunting it. Mutate your spikes and they lose track of you for a while.

This is real biology (antigenic drift), and it keeps you from settling on one build.

## 3. The player: playable species

You play one germ at a time, chosen from the species you've unlocked. New species **unlock as you reach levels** (section 6.11).

### 3.1 What every species has
- **Its own design and personality.** Chunky, readable mascots with big eyes. No dialogue: personality comes through animation (squeezing through gaps, getting stuck in mucus, going still when a macrophage drifts by).
- **Its own stats:** swim speed, crawl speed, grip, toughness (health), stealth, swarm size, docking speed.
- **A kit of three:** a **basic attack** (always available), a **skill** (stronger, with a cooldown) and an **ultimate** (strongest, with a long recharge).
- **A catalogue page** in the notebook: what the germ is in real life, what illness it causes, and how it plays.

Each species is fictional, but its parts and powers borrow from real germs, and the notebook explains which parts are real.

### 3.2 The slice species

| Species | Kind | How it spreads | Status |
|---|---|---|---|
| The current virus | Virus | Docks into cells, then hides or bursts (the flow already built) | Built: round capsid, swappable spikes, tail fibers that fold in to swim and spread out as legs to crawl |
| The shape-shifter (second virus) | Virus | Docks into cells, with a different kit and stats | Built (grey box): a longer bean with a coat of short nubs |
| A bacterium | Bacterium | Doesn't get inside cells. Sticks to walls and builds **colonies** (a biofilm) that grow, shield it and count towards the organ's control | Built (grey box): a blue-green rod with one flagellum; colonies that grow, bud, count towards control and get scraped, and Bloom |

The current virus keeps everything it has: spikes are its surface proteins and the visible part of its build.

### 3.3 The slice kits (decided 2026-12-07)
| Species | Basic attack | Skill | Ultimate | Feel |
|---|---|---|---|---|
| **The current virus** | Spike ram (Wedge pierces, Block shoves, Star spreads) | **Decoys:** shed three decoy copies that swim off; immune cells chase them | **Lytic storm:** every infected cell near you bursts at once and the whole swarm attacks (loud: raises the zone alert a lot) | The all-rounder |
| **The shape-shifter** (inspired by flu, which keeps changing its surface) | Its own quick jab (exact move set in playtests) | **Shift:** swap spikes anywhere in a flash, not only inside cells, and antibodies lose you for a few seconds | **New shape:** for a while every spike counts as fresh, so antibodies and T cells can't recognise you | Fast but fragile (4 plates) |
| **The bacterium** | **Tail lash:** whips its flagellum in a wide arc, knocking enemies back (short reach) | **Slime shield:** a biofilm shield in front of you blocks hits for a moment | **Bloom:** every colony grows a step and throws out spores that start new colonies | Tough and spreading |

- **The bacterium's colonies are its safe rooms.** It never gets inside cells; instead colonies work like the virus's infected cells: rest in one to regrow plates, spend genetic material there, and respawn at the last one. Colonies grow over time, slowly spread along the wall, count towards the organ's control, and can be scraped off by immune cells.
- **Switching species:** at any resting cell (the Phase 14 checkpoints).
- **What species share:** your level, exp and genetic material belong to you, the player, so trying a new species never sets you back. Each species has a **mutation tree of its own** (Phase 36.3, section 6.7), and what you find counts for all of them.
- Stats, cooldowns, recharge times and the unlock levels are set in playtests.
- **Decided 2026-12-09:** ultimates **charge by playing**: infecting cells, popping immune cells and slipping past them fill a meter, and a full meter fires it, so it can't be waited out somewhere safe. The bacterium is based on ***Pseudomonas aeruginosa***, a real lung germ that swims with a whip-like flagellum (the tail lash) and builds slimy biofilms (the slime shield and its colonies).
- **Decided 2026-12-10 (the shape-shifter):** its quick jab is the same with every spike (1 damage, a light shove), since its spikes are for hiding, not fighting. Shift still shakes off the antibodies when you've only grown the Wedge (the swap needs a second spike). New shape protects you and your cells: T cells skip the cells you opened while it's on, and the body learns nothing about your spike meanwhile. Starting numbers: Shift loses the antibodies for 4 s, New shape lasts 20 s.
- **Decided 2026-12-10 (the bacterium):** it plants a colony by holding E for about 2 s while crawling on any wall, free, at least 6 m from another; planting pays like taking a cell (2 exp, 1 genetic material, 10% ultimate charge). Its coat is one shape it can't change: the body learns it and antibodies stick to it, but T cells leave it alone, since they hunt infected cells and it has none. The tail lash does 1 damage and a big shove to every immune cell in its arc (about 140 degrees, 2.5 m). The slime shield stops everything from the front for about 2 s, swallows too; hits from behind land. Popped, it comes back at the last colony it rested in (else the last resting cell).
- **Decided 2026-12-10 (own branches, Phase 16.5):** the virus keeps **Entry**. The shape-shifter's **Disguise**: Block spike (2), Long shift (4: antibodies lose you 7 s after a Shift, not 4), Star spike (5), Lasting shape (6: New shape lasts 30 s, not 20); the spikes are **shared** with Entry, grown once and yours as either virus. The bacterium's **Biofilm**: Quick planting (2: a colony in 1 s), Fast growth (4: a size every 40 s, buds sooner too), Tough mats (5: scraping takes 8 s), Wide bloom (6: 45 m, 3 spores each). Each species has a notebook page on **how it plays** and which real germ it's based on; the real-life facts and illness come with the learning layer (Phase 49). **Changed 2027-01-01:** the branches became whole trees; those mutations still do the same.
- **Decided 2026-12-10 (colonies, Phase 16.4):** each colony **counts like a taken cell** towards the organ's control, a full-grown one like two, on the same bar as cells (so one meter for every species). Colonies **grow, then bud**: seedling, mound and mat, a size every minute you play in the zone; a mat buds a new seedling nearby every 90 s, up to 12 colonies a zone. **Neutrophils scrape** colonies they see on patrol (4 s, down a size; a seedling is gone) and **macrophages eat seedlings** they touch, more of both as the zone alert rises; knocking the scraper off saves the colony. **Bloom** grows every colony within 30 m a size and throws 2 spores from each that start new seedlings nearby; it's loud. Buds and spores pay nothing; only planting by hand pays.
- **Starting numbers (2026-12-10):** plates and speed: virus 5 and normal, shape-shifter 4 and 25% faster, bacterium 6 and 15% slower. Skill cooldowns: Decoys 12 s, Shift 8 s, Slime shield 10 s. The ultimate fills 10% per cell taken, 25% per immune cell popped, 15% per immune cell slipped past.

### 3.4 The big revision (decided 2026-12-31, by the owner)
Where this section and an older one disagree, this one wins. What's built still follows the older ones until its phase arrives (ROADMAP, Phases 33–43).

- After the lungs, any organ in any order. The story suggests a path and each organ shows a suggested level.
- Coins buy gear, accessories and some germs. Genetic material still buys mutations. Exp still levels you up.
- **Coins, sugar and traders (Phase 36.1, built 2027-01-01; prices by Claude, open to change).** A pop pays 0.4 coins for every exp it pays: a neutrophil 4, a macrophage 10, and nothing once its post is paid out. A food chest pays 10 and a beaten ambush 15. Sugar crystals are hidden, one in every chamber and long vessel, and each can be found once. They're a separate thing from the sugar in food chests, which gives exp. Every organ has a trader, a Squatter: a harmless bacterium that's on nobody's side. Flower 30 coins, party hat 45, bow tie 60, chef's hat 80, Santa hat 100, top hat 130; crown 8 sugar, halo 16. You wear one at a time.
- **Favours (Phase 39.1, built 2027-01-01; the owner asked for funny, short ones; people, words and numbers by Claude, open to change).** Every organ has one friendly neighbour with a small problem in three steps, most of it fighting. Nothing is lost by saying no, by leaving half way, or by never doing them. They pay 40 to 120 coins and 30 to 100 exp, more the deeper the organ, and a hat or the like that changes nothing. What they say about themselves is true of the real thing:

| Organ | Who | Really | The problem | The gift |
|---|---|---|---|---|
| Lungs | Puff | A type II lung cell: it makes the soap-like film that stops the air sacs sticking shut | Three bubbles got away | Bubble hat |
| Heart | Bump | A heart muscle cell: it beats by itself | Wants to drum, has no sticks | Headphones |
| Stomach | Yog | A Lactobacillus from yoghurt | Caught in the acid, umbrella in pieces | Umbrella hat |
| Intestines | Colin | A harmless E. coli: most are, and they make vitamin K | Nobody believes he's nice | Moustache |
| Liver | Olive | A liver cell with two nuclei, which is common there | Her two halves can't agree where the sugar is | Two-point hat |
| Kidneys | Pebble | A kidney crystal: they grow when there's too little water | Wants to be a big stone | Hard hat |
| Brain | Astrid | An astrocyte, a star-shaped cell that feeds and holds nerve cells | Keeps losing memories | Graduation cap |

  **A game twist:** cells and crystals don't talk, lose things or wear hats, and a lost memory isn't an object you can pick up.

  **Checked against** (2027-01-01): lung soap [1](https://pmc.ncbi.nlm.nih.gov/articles/PMC7152382), heart muscle beating by itself [2](https://courses.lumenlearning.com/suny-dutchess-ap1/chapter/cardiac-muscle-and-electrical-activity), harmless E. coli that make vitamins [3](https://www.cdc.gov/ecoli/general/) (K2: [4](https://pmc.ncbi.nlm.nih.gov/articles/PMC8917678)), liver cells with extra sets of genes, some in two nuclei [5](https://pmc.ncbi.nlm.nih.gov/articles/PMC8056861), stones and too little water [6](https://www.kidney.org/kidney-topics/kidney-stones), astrocytes [7](https://www.ncbi.nlm.nih.gov/books/NBK545142/). Yoghurt bacteria do badly in stomach acid, though some get through alive [8](https://pmc.ncbi.nlm.nih.gov/articles/PMC93140).
- **Fighting is the heart of the game**, with combos on both sides: yours and the immune cells'. Sneaking, hide or burst, and the quiet ending stay as a choice.
- Clicks hit immune cells and bosses only. Body cells are infected through a minigame.
- 23 germs in total, counting the three already built. Today's virus becomes Chickenpox.
- Germs use their real names. You get them with coins, by level, or from story quests.
- No download limit. The size is still reported after each phase, because a bigger game loads slower and uses more memory in the browser.
- Every body cell gets a short infection minigame (3 to 8 seconds), with three versions in each organ. Copies infect cells without one.
- Quests: a story line, side quests in each organ and three small daily ones, all paying coins and exp. No real money, no punishment for missing a day, and limited items come back later.
- Statues in every organ save, heal and teleport. M opens a 3D map you can spin: the organ you're in with you on it, and the whole body one step back. Click a statue you've woken to go there. Places you haven't been are only a faint outline. A statue is your own germ carved in stone at every resting cell; resting wakes it. No travelling while something hunts you or during an organ's finale. (Built 2026-12-31.)
- Germs and friendly cells you can talk to: some sell things, some guard a way, some ask for a favour (a side story).
- New players are taught the whole game step by step, by doing it, and can replay any lesson.
- The ultimate has its own bar with a number, so you can see how far off it is.
- Esc opens a menu with your germ on one side and a grid of buttons on the other. Accessories never change stats.
- Little text on screen: facts show only while Tab is held. The skill and the ultimate are bars at the bottom. A new game starts with twelve short lessons you do, not read; the Esc menu has them again, with every combo and every germ's attack, skill and ultimate. (Built 2026-12-31.)
- The game is for players who want an adventure and for biology students, and it's tested with both.

**The 23 germs.** Each gets its own click combo, finisher, power, skill and ultimate. This is the one trick each is built around.

**The three already built, given real names**
- **Chickenpox** (today's virus): hides in cells and wakes up later. The real one is breathed in and hides in nerves for life, just like the quiet ending.
- **Flu** (today's shape-shifter): changes its coat so antibodies lose it.
- **Pseudomonas** (today's bacterium): slime colonies and a tail whip.

**Group 1**
- **Pneumonia** (pneumococcus), coins: shoots a toxin that punches holes.
- **Tuberculosis**, story: splits off a twin, and survives inside macrophages.
- **Listeria**, coins: teleports from one infected cell to another.
- **Measles**, level: makes the body forget the shapes it has learned.

**Group 2**
- **Common cold**, level: tiny and the fastest of all.
- **Tetanus**, coins: its toxin freezes enemies stiff.
- **Stomach germ H. pylori**, story: drills like a corkscrew and shrugs off acid.
- **E. coli**, coins: grabs walls and enemies with sticky hooks and pulls.

**Group 3**
- **COVID-19**, level: a crown of spikes, and mutes the first alarm.
- **Rotavirus**, coins: wheel-shaped, so it rolls through enemies.
- **Cholera**, story: calls a flood that sweeps enemies away.
- **Staph**, coins: builds a wall of clots to block with.

**Group 4**
- **Rabies**, story: rides nerves at great speed.
- **RSV**, coins: glues neighbouring cells together into a trap.
- **Strep**, level: grows into a long chain and uses it as a whip.
- **Salmonella**, coins: injects with a tiny needle at close range.

**Group 5**
- **Hepatitis B**, story: floods the area with empty decoys.
- **Meningitis**, story: slips through barriers others can't.
- **Whooping cough**, coins: a cough shockwave that stops the sweeping hairs.
- **Norovirus**, level: needs very few copies, so its bursts spread furthest.

The tricks above are Claude's first picks, approved by the owner. The biology still has to be checked against trusted health sources before each germ is built. HIV and Ebola were left out on purpose: they're heavy topics for a cute game.

## 4. Story and tone

### The host has a life
You never see the person you're inside, but you hear them: muffled, through the tissue. They cough, talk on the phone, say they're feeling off, drink coffee (and their heartbeat speeds up), go to sleep (and the body slows down). Later, medicine arrives as a zone event. That outside world sets the mood, gives the body a schedule, and makes "invading a person" feel strange and a little funny instead of grim.

The tone is curious, mischievous and playful, never gory, and fine for kids and teens. Fights are bouncy and cartoonish: immune cells get stunned, popped and sent off, never hurt in a grim way. The host gets sick, never dies.

### Structure
- The game opens with the germ being breathed in. The airway is the tutorial.
  - **Decided 2026-12-22 (Phase 22.4):** the opening is a breath you can steer. A new game starts at the top of the trachea as the host takes a deep breath in, and the air carries you about 25 m down in 5 s while you can already look and steer; control is never taken away. A **goal line** in the top right always says what to do next. A hand-drawn **arrow** points the way only once you've gone 40 s without getting closer, and it follows the airways, not a straight line through the walls. Tutorial hints wait until you've gone a while without doing what they say, so a player who works it out never sees them.
- Each organ is a **chapter**, and the bloodstream connects them.
- The **body clock** counts in-game days and drives the immune system's escalation (section 6.6).
- **Dying** (health reaches zero) sends you back to the **last checkpoint** and you **lose nothing**: no material, no exp, no mutations (section 6.10).
- **Being cleared from an organ** by the immune system still restarts that organ, and the body clock rolls back to when you entered. You never lose the whole campaign.
- **Decided 2026-12-29 (Phase 31.1; by Claude, open to change): the host's day.** A day lasts ten minutes of play, not one, so the fever comes after 20 minutes, antibodies after 40 and T cells after an hour. Each day has a morning, an afternoon, an evening and a night. **Night is a trade-off:** the host sleeps, so the heart, the breath and everything that moves with them slow by about a fifth, but immune cells notice you about a fifth sooner. They're no faster. The host says good night, and an alarm wakes them.
- **Decided 2026-12-29 (Phase 31.2; by Claude, open to change): what the host says** suits the hour, how ill they are and the organs you've taken, and nothing repeats until everything that fits has been said. Asleep, they only mumble. The phone calls are one small story: a friend, **Robin**, wants to come over, and each organ you take gives the host a new reason to put it off, until the brain is yours and they say yes. That sets up the sneeze ending.
- **Decided 2026-12-29 (Phase 31.3; by the owner): loud or quiet, and the sneeze ending.** Loud is cells you burst and immune cells you pop; quiet is cells you leave asleep and immune cells you slip past. Bosses, jackpots, cells taken by copies and the bacterium's colonies don't count. How you play decides which ending opens, and the body map shows which way you lean; an even split is the sneeze. **The sneeze is a playable escape:** with every organ yours, touch three ticklish spots in the airways, one after another. The host breathes in, which pulls you to the carina, then sneezes, and you ride it up the trachea past gobs of mucus and out to Robin. Too slow, and they lose the sneeze: start over. You can keep playing in the same host afterwards.
- **Decided 2026-12-30 (Phase 31.4; by the owner): the hidden ending is a stealth run in the brain.** With every organ yours and played mostly quiet, the immune system makes one last search. Searchers go round the thalamus, the cortex and the hippocampus, each with a beam you can see. Get from the area postrema to the oldest nerve cell in the hippocampus unseen, and stay by it until you're asleep. Whatever hides you elsewhere hides you here. Found or popped, you're back at the start. Some real viruses do hide in nerve cells for life, which is why it's the brain.
- **Decided 2026-12-30 (Phase 31.5; by the owner): New Game+.** Either ending opens it. After the sneeze you start in Robin, and the friend on the phone is the host you left, Sam. After the hidden ending you wake years later in the same host. You keep your level, genetic material, mutations and notebook; organs, bosses and cells start fresh. The body already knows the last shape you wore, notices you sooner, its cells take an extra hit or two to pop, and the fever, antibodies and T cells come one organ sooner, two from the third extra game on, but never before your first organ. It grows with each finished game and stops after four. Bosses keep their numbers.

### Endings (proposed)
Which ending you get depends on how you played:
- **The sneeze (mostly loud):** you take over every organ, reach the throat and ride a sneeze out into a new host. That unlocks New Game+, where the immune system starts out remembering your last shape.
- **Latent (mostly quiet):** you settle into the host's cells and become a permanent hidden passenger. It's a quiet ending, and fitting for a game named after the lysogenic cycle.

## 5. Loops

| Loop | Length | What happens |
|---|---|---|
| Moment | about 30 seconds | Move through living terrain → scan → find a matching cell → slip in → hide or burst → deal with the alarm, by hiding or by fighting |
| Organ | 20–40 minutes | Explore (side passages, food chests, checkpoints) → spread towards the control threshold → beat the organ's boss → trigger the set piece → open the way back to the bloodstream |
| Campaign | 6–10 hours (target) | Eight organs, a body clock that keeps escalating, levels, the mutation tree, new species, the notebook, an ending |

## 6. Mechanics

### 6.1 Movement (two modes, built once, used everywhere)
- **Swim:** free 3D movement through fluid. Currents push you, and you can **ride** them or other cells (hitchhiking on a red blood cell is the fastest way around the bloodstream).
- **Crawl:** fibers grip tissue, so you can walk on walls and ceilings and spring off a surface into the fluid.
- The mode switches automatically when you touch a surface or let go. It's never a menu.

### 6.2 Scanning
Hold scan on a cell, structure or immune agent. You learn its receptor shape (needed for infection) and unlock its notebook entry. Scanning an immune cell also shows its **weak spot**. Scanning is quiet, but staying in plain sight while you do it is not.

### 6.3 Infection: the receptor lock
Viruses get into cells by fitting their surface proteins to the cell's receptors, like a key in a lock.
- Every cell type has a receptor **shape**. The shapes stay readable for colourblind players, so they never depend on colour alone.
- Docking is a short skill moment: line up your spike with the receptor while the cell drifts, pulses or gets pushed by the current. Take too long and the cell gets suspicious.
- No matching spike means you need a mutation, or a different cell.
- The bacterium skips this: it builds colonies on walls instead (section 3.2).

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
- **Help in a fight:** copies distract immune cells and help you break free when you're grabbed.

Copies are lost to the immune system, hazards and time.

### 6.6 The immune system
Immune cells are out in the world, Genshin-style: you can sneak past them, trick them, or **fight them**. Fighting pays exp (not genetic material, decided 2026-12-09), but it's loud and raises the zone alert.

| Agent | Arrives | Behaviour | Sneak | Fight |
|---|---|---|---|---|
| Macrophage | From the start | Slow drifter, swallows you on contact | Avoid it, or feed it decoys | Tough and slow. If it swallows you, break free (section 6.10) |
| Neutrophil | From the start | Fast, patrols set routes | Read its route and time your moves | Quick, readable lunges. Dodge, then hit its weak spot |
| Interferon alarm | From the start | Infected cells warn their neighbours, who raise shields | Hide quickly, or burst before the warning spreads | Not an enemy |
| Fever | Mid-game event | The whole zone heats up and immune agents speed up | Stay low and use the cooler areas | Not an enemy |
| Antibodies | After set days | Made to fit your current spike shape. They stick to you and slow you | Mutate your spikes so they stop matching | Shake them off or pop them |
| T cells | Late game | Destroy infected cells, including sleeping ones | Protect key cells and spread your bets | Calm and precise, the hardest regular enemy |

Each organ also has a **boss** (section 6.12) and, in later organs, rival germs to fight.

**Freezing (decided 2026-12-17):** when you stop moving within 10 m of an immune cell that isn't after you, you go still after about a third of a second: legs tucked, a small shiver now and then. While frozen you're a quarter harder to spot. Moving breaks it at once, and you can't freeze while any immune cell within 30 m is after you. It works swimming and crawling, on top of the bonus for crawling. Starting numbers, tuned in playtests.

**Two layers of pressure:**
- **Zone alert:** goes up with noise (bursting, fighting, being seen, alarms) and comes down while you're hidden. Higher alert means more patrols and faster responses.
- **Body clock:** days pass while you play in zones, and stop in menus. Taking organs brings in fever, then antibodies, then T cells, and each has a latest day so waiting never keeps you safe.
- **Decided 2026-12-31 (Phase 32.1; by the owner): the body answers what you take.** Fever comes after the 2nd organ, antibodies after the 4th, T cells after the 6th, or by day 10, 19 or 28 if you take your time (a day is ten minutes of play). It answers about eight seconds after an organ falls, so the finale has the screen first. The numbers are in `BodyCalendar`.
- **Decided 2026-12-31 (Phase 32.2; by the owner): Gentle, Normal and Fierce reach further.** You pick one at New game and can change it at any time. Besides how fast immune cells notice you, swim and hit, it now sets how long a boss's nucleus stays open, how fast it lunges and whether it heals when you leave (not on Gentle); the pace and the clocks of every organ's finale; and the body clock (fever, antibodies and T cells after 3, 5 and 6 organs on Gentle, 2, 4 and 6 on Normal, 1, 3 and 5 on Fierce). A boss warns for just as long at any difficulty, so what it teaches stays the same. The numbers are in `DifficultyMath`.

### 6.7 Mutations (genetic material)
You collect **genetic material** and spend it on mutations: new abilities, not raw stats. Every mutation physically changes the germ (shown on the model from Phase 13.2).

- **Earning it:** infecting a cell gives 1, bursting one gives 2, scanning something new gives 1. Fights and food chests add more (Phase 15).
- **Spending it:** only inside an infected cell, where time stops. No refunds, so choices matter.
- **Each germ has its own tree (Phase 36.3, asked for by the owner and built 2027-01-01; powers and numbers by Claude, open to change).** It fills the whole screen and has the germ's own shape. Sixteen mutations each, 65 material in all, so about half in one run, and you have to choose. Eight of each sixteen work only for that germ. The older ones work for every germ once they're grown.
- **Material counts for every germ.** Whatever you find, each germ can spend all of it on its own tree, so trying another germ never costs you anything.

| Germ | The tree's shape | Its own powers | Older mutations on it |
|---|---|---|---|
| Virus | A ball with eight spikes, two mutations on each | Big litter, Pack hunt, More decoys, Popping decoys, Storm hunger, Big storm, Sharp tip, Self-assembly | Block spike, Star spike, Quick lock, Crowd entry, Strong tail, Sure grip, Quiet burst, Slow alarm |
| Shape-shifter | Its twisted genome: a fighting strand and a hiding strand, with eight rungs to cross at (the flu's genome really is eight pieces) | Quick hands, Second dodge, Ambush, Counter, Quick shift, Old skin, Slip out, Stolen face | Block spike, Star spike, Long spring, Against the current, Slick coat, Long shift, Faint, Lasting shape |
| Bacterium | Its ring of DNA, grown both ways round from one spot like a real one, two small rings (plasmids) and a tail | Thick wall, Long slime, Sticky slime, Iron thief, Long lash, Toxin, Quorum, Drug pump | Quick planting, Fast growth, Tough mats, Wide bloom, Strong tail, Sure grip, Against the current, Slick coat |

Every mutation is one of seven kinds, each with its own colour and picture on the tree and on your body: red attack, blue skill, gold ultimate, pink cells or colonies, pale blue moving, purple hiding, green shell. The Block and Star spikes are on both viruses' trees and are grown once.

You start with the Wedge spike only. Block and Star spikes are bought. Spikes are swapped inside infected cells (they work as safe rooms) or in a resting cell, and a swap is your answer to antibodies that have learned your shape. Fighting mutations come with the species kits (Phase 16).

- **Decided 2026-12-23 (Phase 22.5):** spikes swap in resting cells too. A scripted first-timer grew a Block spike, burst its cell and was left among Wedge cells with no way to swap back, for nine minutes. Resting cells are always there and always open, so there is always a way out, and the goal line sends you to one when the spike you're wearing has nothing near. Swapping anywhere stays the shape-shifter's own. In a resting cell the swap key now means spikes, as it does everywhere; switching species moved to the mutations key.

### 6.8 The notebook
Styled as a notebook (the exact look is set in the art phase). Every entry has three short parts: *what it is*, *what it does in the body*, and *what it means for you*. Reading it is optional, but every entry gives one gameplay hint. It also holds a **catalogue page** for each species. Later (Phase 49), every page also gets **Real / Game twist tags**, a **Go deeper** part and a **bonus question** (section 6.13).
- **Pages are found three ways:** scanning (cells, immune cells and structures such as the airway walls, mucus and cilia), having something happen to you (antibodies, the interferon alarm, fever, the cough), or starting with it (your own page).
- **Unfound pages show as blank slots** with a hint on how to find them, and a count of pages found. The slice has 19.
- **Only cells and immune cells pay genetic material** when scanned, so a bigger notebook doesn't change the mutation budget.
- Time stands still while the notebook is open.

### 6.9 Progress
- **Per organ:** % infected, with a control threshold that opens the organ's finale. The lungs threshold is 60% (11 of 17 cells).
- **Whole body:** a map that looks like an anatomy chart, showing every organ's state, the body clock and the coming immune escalations. It can show the whole person from the start, with locked areas greyed out.
- **Your germ:** level, exp, genetic material and unlocked species.

### 6.10 Fighting, health and checkpoints
- **Real-time fighting** in the level: aim, attack with your species' kit (basic attack, skill, ultimate), dodge.
- **Every fight has three beats:** the enemy **warns** you (a yellow glow and a line showing where the attack will land), you **get out of the way**, then its **weak spot opens** for a moment and you hit back.
- **Aiming: soft lock.** Attacks snap to the closest enemy in front of you. A key (or click) switches to the next one. It works the same with a mouse, a gamepad and, later, a touch screen.
- **The current virus's basic attack: spike ram.** A short dash that hits with your spikes. **Each spike rams differently** (starting idea, tuned in playtests): the Wedge pierces for more damage, the Block shoves for a big knockback, and the Star spreads, also hitting enemies beside you. So swapping spikes matters in fights as well as against antibodies. The other species get their own basic attacks, and every species gets its skill and ultimate in Phase 16. **Decided 2026-12-17:** the ram has a real wind-up of 0.1 seconds: you pull back, then lunge at wherever the cell is by then. A dash, a hit or being grabbed calls it off with no cooldown. The shape-shifter's quick jab and the bacterium's tail lash still go off at once.
- **Health: shell plates.** Your capsid has 5 plates (levels can add more in Phase 15). Each hit cracks or knocks off a plate. Plates **slowly regrow while you rest inside an infected cell**, so infected cells are safe rooms in fights too. Food chests and some mutations heal you as well.
- **Dodge: a quick dash, with a perfect dodge.** A short burst in any direction, untouchable for a split second, then a short cooldown. Dodge right as an attack's warning flashes and time slows for a moment, so the weak spot is easy to hit.
- **Grabbed or swallowed:** when an immune cell grabs or swallows you, you **mash one key** to fill a meter and break free, or take heavy damage. Copies nearby fill it faster. The accessibility setting turns mashing into holding the key. **Decided 2026-12-09:** the key is the ram key; only the macrophage swallows you whole (bumping into any other immune cell knocks off 1 plate and shoves you away); failing costs 3 plates and spits you out; breaking out leaves the macrophage dizzy. Starting numbers: 8 presses in 4 seconds, 2.5 seconds of holding, copies can't free you on their own.
- **Every enemy is readable:** a clear attack pattern with a warning before it lands, and a weak spot you can scan.
  - **Neutrophil: lunge and stall.** It glows and shakes for a moment, lunges in a straight line, then stalls, dizzy, with its lobed nucleus (its weak spot) exposed. (It lunges three times in a row since Phase 33.2, below.)
  - **Macrophage:** still swallows you on contact and holds still while you struggle; you break free as above, and it's left dizzy (open to a ram) for a moment.
  - **T cell (decided 2026-12-07):** calm and precise. **Precise strike:** it turns to face you, a thin yellow aiming line locks on for about a second, then it fires one fast, straight jab along that line; step sideways in time. **Open while it checks a cell:** while it is busy checking one of your infected cells its weak spot is exposed, and hitting it then also stops the check and saves the cell. **Only hunts learned spikes:** like its rule for cells, it fights you only if your current spike is learned; wearing a fresh spike it ignores you unless you hit it first. **When beaten** it pops and a new one walks in after about a minute, like every enemy. **Decided 2026-12-09:** the jab knocks off 2 plates; its weak spot also opens for a moment after each jab (so its fight keeps the three beats); a saved cell is only saved for now: when the T cell comes back, the check starts again from zero.
- **Checkpoints are resting cells:** special glowing cells placed in each organ and the bloodstream. Dock into one once and it lights up mint: it becomes your respawn point and a safe spot. Dying sends you back to the last one you lit, and you lose nothing. Docking into a resting cell (the first time or later) **refills every shell plate**. **The zone calms down** when you come back: its alert drops and immune cells return to their patrols.
- Fights are bouncy and cartoonish: immune cells get stunned, popped and sent off, never hurt in a grim way. **A popped cell comes back after about a minute** (a new one swims in), so a zone never stays empty.
- Fighting is always a choice: no regular fight blocks the main route. Bosses are the exception (section 6.12).
- **Exact numbers** (damage, plates, timings, cooldowns) are set in playtests.
- **Your combos (Phase 33.1, built 2026-12-31; first numbers by Claude, tuned in Phase 43).** Four quick clicks are a chain that ends in a **flurry**. Holding instead of clicking ends it sooner, and what you get depends on where you are: a **heavy** hit first, then an **uppercut** after one click, a **skewer** through everything in line after two, and a **slam** that throws everyone near you after three. Dash and click is a **dash strike** that carries the chain on; jump and click is a **dive**. Hits in a row are counted beside the fight: every hit does 1 more damage from 5 hits, 2 more from 10 and 3 more from 20, and longer runs fill the ultimate faster. Stopping for 2.5 seconds or getting hit ends the run. Immune cells have twice the health they had, because the hits come about twice as fast.
- **The immune cells' chains (Phase 33.2, built 2026-12-31; numbers by Claude, open to change).** Each kind has one chain that never changes, so it can be learned.
  - **Neutrophil:** three slashes, the second and third with a shorter warning, then it stalls. One chain can cost you two plates at most. Lure it into a wall and the chain ends there.
  - **Macrophage:** it draws back and **grabs** at you (caught, you're swallowed). If it misses, it rears up and **slams**: a ring shows how far, and being inside it costs 2 plates. Then it's worn out with its nucleus showing, which it never did before.
  - **T cell:** the first strike is a **feint** that can't hurt you, meant to draw out your dash. Its aiming line stays thin. The real stab follows, and its line turns thick.
  - **Breaking a chain:** a perfect dodge or a block stops the rest of it, and the cell is open for 1.6 times as long.
- **Group fights (Phase 33.3, built 2026-12-31; numbers by Claude, open to change).** Immune cells near you take turns: one attacks at a time (two on Fierce), with a pause between attacks that's longest on Gentle, and whoever has waited longest goes next. The others spread out round your sides, and a macrophage waiting its turn braces itself in your way: hits hurt it but don't stagger it. A cell you've made dizzy gives its turn away. An attack from off-screen shows as a filling "!" at that edge. After 3 hits in a row, **Burst** sets off an infected cell within 8 m as a finisher: it hits every immune cell round it hard, and your copies pour out.
- **Elites and ambushes (Phase 33.4a, built 2026-12-31; numbers by Claude, open to change).** An elite is a stronger one of its kind: a primed neutrophil or an activated macrophage, which is what a real body calls one that's ready to fight. It's a fifth bigger with a thick pale outline, has half as much health again, pays three times the exp, and its chain goes further (four slashes; a wider slam). Ordinary hits hurt it but don't daze it or stop its attack: only a finisher, its open weak spot or a broken chain does. Once popped, the next one is ordinary. From the second organ one neutrophil in each organ is an elite, from the fifth a macrophage too. **Ambushes:** when you hold 30% of an organ (and again at 50% once you've taken three organs), the body sends a party: two neutrophils in the first organ, led by an elite from the second, by an elite macrophage from the fifth. You get a warning, then they swim in from somewhere you can't see. They never come while you're hidden, already fighting, learning the game, or near the organ's boss and finale. Beating all of them pays a bonus; any you leave stay and patrol.

### 6.11 Exp, levels and food chests
- **Exp** comes from beating enemies and opening food chests. **Sneaking pays a little too:** infecting a cell or slipping past an enemy unseen gives a small amount of exp, less than fighting, so both play styles move forward but fighting is faster.
- **Picking it up:** a beaten enemy bursts into little glowing exp bits that **drift to you** once you swim close.
- **A level raises a little of everything:** a little speed, ram damage and plate regrowth each level, plus one more shell plate every few levels (from 5 up to 8). Choices stay in the mutation tree; levels have no menu.
- **Exp and genetic material are separate:** exp makes you stronger, material buys new abilities.
- **Food chests** are pockets of nutrients hidden in side passages and secret areas, and **each nutrient has a job:** **sugar** gives exp, **iron** repairs shell plates, **fat** gives genetic material (later, cosmetics too). You learn to spot them and choose when to open which.
- **Opening a chest: hold to absorb.** Latch on and hold for about two seconds. You can't move while absorbing, so you pick a safe moment, like docking. The hold stays short so getting caught never feels unfair.
- **Organ gates need two things:** the previous organ finished, and a **minimum level** for that organ.
- **New species unlock** at set levels.
- Decided 2026-12-07. Amounts (exp per enemy, chest and sneak, exp per level, gate levels, the highest level) are set in playtests.
- **Decided 2026-12-09 (starting numbers):** the heart gate needs level 5. Level 2 takes 20 exp and each level 10 more than the last (140 to reach level 5). A first pop pays neutrophil 10, T cell 20, macrophage 25; the cell that comes back to the same post pays half, then nothing until you leave the zone, so fighting pays but standing by a post doesn't. Fights pay exp only, never genetic material. Each level: +2% speed, +5% plate regrowth, +4% ram shove and daze, +1 ram damage every 5 levels, and a shell plate at levels 3, 6 and 10. The slice has 6 food chests (lungs: 2 sugar, 1 iron, 1 fat; bloodstream: 1 sugar, 1 iron).
- **Decided 2026-12-09 (species unlocks):** the shape-shifter unlocks at level 3 and the bacterium at level 5, so both can be unlocked in the slice. A shut gate says exactly what's missing: the organ, the level, or both, with the exp still to go.
- **Decided 2026-12-09 (food chests):** sugar gives 15 exp (a bit more than a neutrophil), iron mends every cracked shell plate (healing away from a resting cell), fat gives 4 genetic material (about two bursts). Absorbing takes 2 seconds of holding; letting go or being hit starts it over. Each chest is at the end of a narrow side passage off a chamber, in a small room of its own.
- **Decided 2026-12-09 (sneaking):** infecting a cell pays 2 exp (yours or your copies'), and slipping past an immune cell unseen pays 3, about a fifth of a fight. Slipping past means coming within a few metres of a cell that's watching for you, getting round it and away without it ever noticing you; each cell pays once per visit. A T cell that ignores you because your spike is fresh doesn't count.

### 6.12 Bosses and organ minigames
- **A boss in every organ.** It guards the way to the organ's finale, and each species can beat it in its own way. The lungs boss guards the right air sacs and is beaten **before the cough**. The cough stays the finale.
- **The lungs boss: the dust keeper (decided 2026-12-07).** A giant alveolar macrophage (real lungs have big macrophages living in the air sacs, eating dust and germs) that has grown huge and calls the right air sacs home.
  - **Arena: a breathing air sac.** One big round air sac that grows on every inhale and shrinks on every exhale. On the exhale there's less room to dodge, so you time your moves to the breath.
  - **Three stages.** Each time you knock off a third of its health it gets a new move and the arena gets harder (more mucus, faster breathing).
  - **Hurting it:** after its big moves (a swallow lunge, a slam) it stalls and its nucleus glows: the same warn, dodge, weak-spot rule as every enemy, just bigger.
  - **Something for each kit:** cells to infect line the arena walls, and the walls take colonies. The current virus infects them and sets off its lytic storm; the shape-shifter uses its new shape so the boss loses track of it; the bacterium grows colonies to rest in and blooms them.
  - **A sneaky way also counts:** infecting the cells around the arena without being seen weakens the boss, so a sneaky player only fights a short last stage.
  - Its health, damage, fight length and reward are set in playtests.
  - **Decided 2026-12-10 (Phase 17):**
    - **Arena:** its own air sac, bigger than the right air sacs, through a narrow neck off their far side. The macrophage that sat there moves in and becomes the dust keeper. Its six cells count towards the lungs like any other (23 cells, the cough at 14).
    - **The cough waits for it:** cells can be taken anywhere as before, but at 60% the cough doesn't start until the dust keeper is beaten, and the HUD says so.
    - **Moves:** stage 1 the **swallow lunge** (warn, lunge mouth open, stall with the nucleus glowing; caught, you're swallowed and break free as from a macrophage). Stage 2 adds the **slam**: it hits the wall and a shock ring runs along the walls, hitting anything crawling, colonies included; swim off the wall in time. Stage 3 adds the **big breath**: on an inhale it sucks everything towards its mouth for 3 s; grip a wall or swim hard away. Each big move ends in a stall.
    - **Sneaking:** each arena cell taken (or colony planted) while it hasn't seen you knocks off a ninth of its health; all six leave only the last stage.
    - **Leaving and losing:** the neck stays open. If you leave or are popped it heals back to the top of the stage you reached, so a beaten stage stays beaten.
    - **Reward:** 60 exp, 8 genetic material and its notebook page. It stays beaten.
    - Starting numbers: 18 health (6 a stage); a hit on the glowing nucleus does double a ram (2 for a plain one), once a stall; anywhere else nothing. (Changed from 12 in 17.2 so that a ninth, 2, is a whole number: six arena cells taken unseen take off 12 and leave exactly the last stage.)
    - **Built 2026-12-10 (17.2):** it's 8 m across (too big for the 3.6 m neck) and never leaves its sac; a ram barely shoves it and never dazes it; caught by its lunge you're swallowed; a weakening never lands the last blow; once beaten it's saved and gone for good.
    - **Decided 2026-12-10 (17.3), the owner's answers:**
      - **Move order:** stage 1 lunges only; stage 2 alternates lunge and slam; stage 3 goes lunge, slam, big breath. Each stage starts its order from the top.
      - **The slam:** it rears back for 1.2 s with the wall glowing where it'll hit, then the shock ring runs across the arena in about 2 s. Crawling in the ring costs 1 plate (like a neutrophil's lunge); swimmers are safe. Each colony it passes shrinks a size; a seedling is wiped out.
      - **The big breath:** it waits for an inhale, then pulls everything in the arena towards its mouth for 3 s, a little slower than you swim (80% of your top speed), so swimming straight away or dashing escapes and drifting doesn't. Crawlers grip the wall. Reaching its mouth swallows you, as the lunge does.
      - **The arena getting harder:** it breathes normally in stage 1, 1.3 times as fast in stage 2 and 1.6 times in stage 3, only while you're in it. Mucus blobs on its wall: none, 2, then 4; they appear when the stage starts and stay until it's beaten.
    - **Decided 2026-12-10 (17.4), the owner's answers: a job for every kit.**
      - **Sneaking:** "hasn't seen you" means it isn't hunting you at that moment (not chasing you, attacking you or holding you). Each arena cell taken or colony planted then knocks off a ninth; cells and colonies share a cap of 6, which leaves exactly the last stage.
      - **The virus's copies:** they never hurt it. A swarm, 6 copy hits within 3 s (a lytic storm does this easily), makes it stop to eat them and stall with its nucleus open, once per stage.
      - **The shape-shifter's New shape:** it loses track of you while New shape lasts: it forgets you, stops what it was about to do, and can't spot you, until you ram it.
      - **The bacterium's Bloom:** blooming with one of your colonies in its air sac (in Bloom's reach) bursts spores at it: it stalls with its nucleus open, once per stage. Colonies there are also safe rooms, and planting them unseen counts as sneaking.
- **An infection minigame in every organ,** on top of normal docking (for example, in the lungs, docking timed to the breath: receptors open wider on the inhale). Normal docking and the hide-or-burst flow stay as they are.
- **Jackpot cells:** rare cells in each organ that need the minigame to open, and pay a bonus (extra material, exp, later a cosmetic).
- **The lungs minigame: dock on the inhale (decided 2026-12-07).**
  - On every breath in, each lung cell's receptor ring glows and opens wide; on the breath out it shrinks back. Docking while it's wide is easier, faster and quieter.
  - **An optional bonus on normal cells:** every lung cell still docks the normal way. Only jackpot cells need the trick.
  - **Jackpot cells: three rings, three breaths.** A golden jackpot cell has three rings around it; dock through one ring per inhale, three inhales in a row. Missing an inhale resets the rings.
  - **Three jackpots, one in each part of the lungs:** an easy one in the opening airway to learn on, one in the bronchi, and one hidden in the air sacs.
  - **Taught by showing it:** the rings glow and widen with the breath (size changes too, never colour alone), and the first jackpot has a one-line hint. No tutorial stop.
  - **The bacterium plants on the inhale:** it never docks, so it plants colonies faster on the inhale, when the wall stretches. Its jackpots are golden patches of wall that take three inhales to plant on.
  - How wide the rings open, how long an inhale lasts and the size of the bonus are set in playtests.
  - **Decided 2026-12-10 (Phase 18), the owner's answers:**
    - **The inhale bonus:** while a lung cell's ring is open wide, the spike fits from 1.5 times as far off, the lock fills 1.5 times as fast, and the cell gets suspicious half as fast.
    - **Jackpot docking:** you dock and turn your spike as usual, but a jackpot's lock only fills on breaths in. Keep the spike fitted through an inhale and a ring lights; three lit in a row and you're in. An inhale with no ring lit resets them. A jackpot never gets suspicious.
    - **Jackpot pay:** 5 genetic material and 10 exp (about five normal cells' worth), and its own notebook line. A cosmetic can come later.
    - **Jackpots are a bonus only:** they don't count towards taking the lungs (still 23 cells, the cough at 14).
    - **Built 2026-12-10 (18.2):** a ring lights after 0.9 s of a breath in with the spike lined up (the rings are open about 1.5 s of each breath in at rest). The three jackpots all take a Wedge spike, so they can be opened from the start: one in the opening airway just past the tutorial pair, one in the left bronchus, one on the far underside of the left air sacs. Copies can't take a jackpot. They have their own notebook page, "Jackpot cells".
    - **The bacterium's version (decided 2026-12-10, before 18.3):** planting fills 1.5 times as fast while the lungs' rings are open (the breath in). A golden patch sits on the wall beside each jackpot cell. Planting on one works like a jackpot cell's lock: it only takes on breaths in, a ring for each held breath in, three in a row, a missed breath puts them out, and nothing notices you while you plant there. The colony starts full-grown (a mat), counts towards the lungs like any colony, and pays the jackpot's 5 genetic material and 10 exp (instead of a colony's 1 and 2). A used patch goes plain for good.

### 6.13 Learning layer: learn the immune system by playing it
Decided 2026-12-06; built last (Phase 49). Every enemy is a real part of the immune system, so the game teaches as you play, without turning into homework.
- **Learn by playing.** Every mechanic is a real biology idea, and the game names it as it happens ("You just did the lytic cycle!"): a short card, then straight back to playing.
- **Discovery cards.** The first time you meet something (a cell, an immune cell, a structure, an event), a card slides in with one real fact. Time pauses, one key closes it, and it's saved to its notebook page. Cards stay very short.
- **Real / Game twist tags.** Every card and notebook page tags what's **Real** and what's a **Game twist** (for example: neutrophils are real first responders; lunging at you is a game twist). Science and fiction never blur.
- **Simple, with "Go deeper".** Each card opens in simple words for ages 8 and up. A **Go deeper** button adds the real science terms (for example *phagocytosis*) for teens and curious adults.
- **Bonus questions.** Each notebook page has one optional question. A right answer pays a little genetic material; a wrong one shows the answer, with no penalty. The amounts are balanced against the mutation budget (section 6.7).
- **The host's habits are events.** You're the germ, so healthy habits are your enemies. The host's real life changes the game: they sleep (immune cells get stronger), wash their hands (a flood in the skin zones, later), get a vaccine (antibodies already know a spike), eat well, move, or stay away from smoke. After each event a **tip card** explains the real habit in the germ's grumpy voice ("Soap is my nightmare"). This builds on the host's existing schedule (section 4).
- **Accuracy rules.** Every fact is checked against trusted health sources (such as the WHO, CDC and NHS) before it ships. Health tips stay general healthy habits (sleep, hand-washing, vaccines, varied food and water, daily activity, not smoking or vaping) and never replace a doctor: the game says "ask a doctor" for anything personal. Never scary or gross.
- **Built last:** the game's flow and design come first. The learning layer (all of the above, host habits included) is built after every other phase is done, as Phase 49.

## 7. Zones

The world is connected zones that load one at a time, so it fits the memory limits of browser and mobile builds.

| # | Zone | Movement | Signature mechanic | Infection minigame (idea) | Finale |
|---|---|---|---|---|---|
| 0 | Bloodstream (hub) | Swim | Fast currents, riding red blood cells, organ gates | None | The first trip into the heart's pull |
| 1 | **Lungs (first organ)** | Crawl in airways, swim in air sacs | Breathing changes the space, mucus traps you, cilia sweep you back | Dock in time with the breath | Boss in the right air sacs, then **the cough:** the whole zone blasts outward, and you grip on or ride it out |
| 2 | Heart | Swim, timed | Valves open on the beat | Dock on the beat | Get through all four chambers on one beat sequence |
| 3 | Stomach | Crawl | Acid level rises and falls with meals | Race the rising acid | **Meal time:** an acid flood you escape upward |
| 4 | Intestines | Crawl and swim | Gut bacteria factions, and phages you can recruit | Swap genes with friendly bacteria | Turn the microbiome against the gut lining |
| 5 | Liver | Crawl | Detox cells break down anything that stays put | Disguise yourself as a nutrient | Medicine arrives, and the liver turns hostile |
| 6 | Kidneys | Swim | Filters reject the wrong size, so you shrink or swell with mutations | Shrink or swell to fit the filters | The filtration chase |
| 7 | Brain | Swim along signals | Blood-brain barrier, ride neuron signals | Copy a neuron's firing pattern | Get through the barrier past microglia |

**The heart (decided 2026-12-25):** its boss is the Pacekeeper, a macrophage that lives on the heart's wiring and sets the beat, speeding it up and skipping beats. Getting into a heart cell takes three presses on the beat; a miss costs that beat, not the try. You go through in the blood's real order: right atrium, right ventricle, a short ride through a lung vessel, left atrium, left ventricle. In the finale you do all four on one beat sequence, and a missed valve throws you back to the start of the chamber you're in.

**The heart's valves (25.1; the timing is a real heart's, the feel is Claude's starting point for the owner to judge):** the two sounds of a heartbeat are its valves shutting. The valves into the ventricles open on the dub and shut on the lub; the valves out of them open on the lub and shut on the dub, so a ventricle's two are never open together at rest. Inside the heart the dub comes later in the beat than elsewhere, to leave room between the two. A shut valve is solid and pushes you off. The valves into the ventricles let you through if you swim with the blood; the ones out need a dash as they open, and throw you back if you rush at them too late. A ring of light reaches the rim as a valve opens, so it can be seen as well as heard. Gripping the wall beats the current, as everywhere, so a crawler can get through either way.

**The heart's cells (25.2; the numbers are starting points):** you line up your spike, then press dock on three lubs. A press counts from 0.15 s before the lub to 0.2 s after it, and a fast heart narrows that to a quarter of a beat each side. A miss uses up that beat and never takes back the ones you've hit. Pressing again less than half a beat after the last press never counts, so hammering the key gets you nowhere. Pull back to let go. There are four kinds: lining cells and muscle cells (Wedge), fibroblasts (Block) and Purkinje cells, the heart's wiring (Star). Every beat jolts the muscle cells, so they need lining up again in between.

**The Pacekeeper (25.3; the numbers are starting points):** it lives in a round room under the left ventricle and sets the beat while you're in there: about 83, 94 and 108 beats a minute in its three stages. It only strikes on a lub. In every stage it lunges, on the second lub after it starts to warn. From stage 2 it also swells for three beats and sends a wave through the blood: swimmers lose a plate, and anyone gripping a wall is safe, the opposite of the dust keeper's slam. In stage 3 the heart misses a beat just before a lunge, so a dash on the beat you expected is too early. Its health, its glowing nucleus and what each species can do to it are the same as the dust keeper's. Beating it gives 10 genetic material, once.

**The heart's finale (25.4; the numbers are starting points):** it's ready once 60% of the heart's cells are yours (15 of 24) and the Pacekeeper is beaten. Leave by the aorta, come back in, and it starts in the right atrium. Each chamber's valve stays shut for a count of beats, always in fours, then opens once. The count is set by how far you have to go and how fast you are, so a slow germ gets more beats, not a harder run. Miss the valve and the backwash carries you to the start of that chamber, never further. The vessel through the lungs is a rest. Get out through the aortic valve and the heart is yours. From then on everything raises the alarm 30% slower, in every zone, because the blood that carries it is on your side.

**The heart's look (25.5):** brick-red striped muscle against wine-dark shadow. The ventricles have muscle ridges and pillars with strings to the valves they hold, as in a real heart; the atria are smoother. Gold wiring runs along the walls from a node high in the right atrium, and the signal to beat runs down it in the real order: both atria, the valves, the ventricles, then the Pacekeeper's room. It leaves the node just before the lub, so the light tells you the beat is coming. On a skipped beat nothing lights. The Pacekeeper wears the same wiring.

**The heart's sound (25.6):** the heart has its own music, built round the valves: a low drum lands with each lub, and the tune plays only between beats, so it never covers the sound you're timing. The Pacekeeper has its own voice, a growl with live wiring crackling in it, kept above the pitch of the heartbeat for the same reason.

**The stomach (26.1; picked and tuned by Claude while the owner was away, so all of it is open to change):** it comes after the heart, and its gate asks for level 7. You come in at the side of the stomach's body and go round it: down to the antrum, along to the pylorus, up the lesser curve to the fundus at the top, and out. A shaft joins the fundus back to the body, so it's a loop. The acid is one surface through all of it, on a clock of about a minute: low, up with a meal, full, and down again. The stomach growls 5 s before it rises, which is enough for any species to get out from the very bottom. In the acid you lose a shell plate after 1.5 s and another every 1.75 s; a quick dip costs nothing. Three things keep it off you: getting above the high mark, holding on to the wall inside a coat of mucus (it's what stops a real stomach digesting itself), or riding a crumb that floats up on the acid. About three times a minute the stomach squeezes and pushes anything loose downwards, as a real one does; gripping the wall holds.

**The stomach's cells (26.2; Claude's pick, open to change):** acid close below a cell loosens it: at best the lock fills 2.5 times as fast with half the suspicion. Let the acid cover the cell and it clamps shut and pushes you off, without raising an alarm. Inside a cell the acid can't touch you. So the good moment is just before the acid gets there. Four kinds: mucous cells (Wedge), chief cells and G cells (Block), parietal cells (Star).

**The Grumbler (26.3; Claude's pick, open to change):** the stomach's boss, a mast cell stuffed with histamine, in a round room off the side of the stomach's body. While you're in there the acid answers to it instead of the clock. Stage 1: it lunges. Stage 2: it also flares, which brings the acid up past the middle of the room for a few seconds, so you climb or hide in the mucus. Stage 3: the acid comes up while it's still warning, and then it lunges; the puddle never drains as far. It's stalled, nucleus glowing, while the acid drains off it. Beating it pays 12 genetic material.

**The stomach's finale, meal time (26.4; Claude's pick, the numbers are starting points):** it's ready once 60% of the stomach's cells are yours (15 of 24) and the Grumbler is beaten. The acid drains and stays down until you go to the antrum. Then a huge meal lands, and after 3.5 seconds the acid comes up all the way to the top. It climbs at about two thirds of your own speed, and faster if you get far ahead, so a slow germ isn't punished. Lumps of food sink past and shove you aside. Reach the way out in the fundus and the stomach is yours: from then on sugar and fat chests pay double in every zone. Get popped, or sit it out in a cell, and it drains and waits for you.

**What the stomach looks like (26.5):** long, soft folds run down its walls from top to bottom, as in a real one, where they let it stretch: many in the body and the fundus, few by the way out. Between them are patches of gastric pits, the little rims the acid comes out of. The Grumbler has a body of its own: a pot belly, angry brows, and dark grains of histamine pushing out through its skin.

**What the stomach sounds like (26.6):** a close, wet room tone with slow gurgles rolling through it. It growls, a real belly growl and not a beep, five seconds before the acid comes up, and the acid fizzes louder the nearer you are to its surface, so you can hear it coming with your eyes elsewhere. Its music is a slow oom-pah in F with bubbles in it.

**The intestines (27.1; picked and tuned by Claude while the owner was away, so all of it is open to change):** they come after the stomach, and their gate asks for level 9. You go the way food goes, laid out as in a real belly: the duodenum, the coils of the small intestine, the ileum, a tight valve into the cecum, then up, across and down the wide large intestine and out by the sigmoid. The appendix hangs off the cecum, out of the current, with a resting cell in it: in a real gut it's thought to be a shelter for bacteria. Rings of muscle travel along every long stretch (the squeeze, peristalsis) and push whatever is ahead of them. Swim just ahead of one and it carries you; between two of them the way is still, so you can always go back; grip the wall and it goes past you.

**The gut's crowds (27.2; picked by Claude):** two kinds of bacteria live on the wall in patches. The Locals work for the body: swim into them and they shove you out and sting. The Squatters don't care for the body, and sitting among them makes you hard to see. Phages, tiny viruses that only hunt bacteria, wait here and there; touch one and it follows you, up to six, and lets go at the next patch of Locals. They eat it, one more comes out than went in, and Squatters move into the bare wall. A cleared patch stays cleared in your save.

**The gut's cells and the gene swap (27.3; picked by Claude):** four kinds of cell, some of them in the middle of a patch of Locals, so you have to clear the patch first. Squatters carry a spare gene. Hold dock beside them and they hand it over (bacteria really do pass genes to their neighbours), and the next cell opens for you whatever its receptor; if you're the bacterium, your next colony starts further along instead. One gene at a time, and it's lost if you leave the gut.

**The Gardener (27.4; picked by Claude):** the gut's boss, a Paneth cell, in a crypt off the ileum. In a real gut these sit at the bottom of the crypts and keep the bacteria in order with antimicrobial grains. It lunges, and it weeds: a spray over the whole room that only a patch of Squatters can shelter you from, once, because it kills that patch and Locals grow there instead. When it's hurt it does both, one after the other.

**The gut's finale (27.5; picked by Claude):** with 14 cells taken and the Gardener beaten, the Squatters are ready to turn on the gut. You run the length of the large intestine with the squeeze pushing harder than usual and three phages at your side, and turn five patches of Locals before the clock runs out. Each patch buys time. Running out costs you the last patch, not the run. Taking the gut makes you a little harder to see everywhere, because the immune system is used to things from the gut.

**What the gut looks like (27.6):** the two halves look different, as they do in a body. The small intestine is covered in villi, soft pink fingers that take in food. The large one has none; three long bands of muscle gather it into pouches. The Gardener is tall, green and wide at the foot, with its orange grains crowded at the top and its nucleus showing on its back.

**What the gut sounds like (27.7):** a close, wet hush with runs of small bubbles, the squeeze creaking past while it has hold of you, the Gardener humming to itself as it works with its grains rattling, and a busy little march for music.

**The liver (28.1; picked by Claude):** laid out like one of its own lobules. You come in by the portal vein, which brings the blood from the gut, squeeze between the liver's cells along one of two narrow sinusoids to the lobule, and leave by the central vein. The liver breaks down whatever stays put: stop between its cells and drops of enzyme gather round you, and after seven seconds it costs a plate. Keep moving, even slowly, and it leaves you alone. The gallbladder, off the lobule, is a safe place to stop.

**Dressing as food (28.2; picked by Claude):** sugar, fat and iron drift through the liver. Swim into some and it wraps round you for 35 seconds. The liver takes you for food, so it stops breaking you down, you're harder to see, and the cells that take that food open for you whatever their receptor. Each cell has its food hanging over it. A hit knocks the disguise off, and getting into a cell uses it up. Hepatitis B does something close to this: it gets in through a door meant for bile salts.

**The Inspector (28.3; picked by Claude):** the liver's boss, a Kupffer cell, in a room off the lobule. In a real liver these macrophages sit in the blood channels and check what comes in from the gut. It lunges, and it inspects: a food appears over its head, then it looks the whole room over. Dressed as that food you pass, and it keeps the food; anyone else loses a plate. When it's hurt it looks and then lunges anyway.

**The liver's finale (28.4; picked by Claude):** with 11 cells taken and the Inspector beaten, the host takes medicine. Beads of it stream through the liver, the liver breaks things down twice as fast, and looking like food no longer stops it. What saves you is what clears medicine in a real liver, its enzymes. Three stores of them each run on one food: bring each what it wants, dressed in it, before the medicine is at full strength. A bead that touches you knocks the disguise off. Which side you swim matters, because the loose fat drifts on the left and the sugar on the right. Taking the liver makes your skill ready 30% sooner everywhere, because the liver feeds the body between meals.

**What the liver looks like (28.5):** its cells stand side by side like fat paving stones along every channel, in maroon with an olive glow coming through, and green threads of bile run down the lobule's walls to the bile duct. The Inspector is golden, holds on with its arms, carries old red blood cells inside it, and looks at you through a monocle with one eyebrow up.

**What the liver sounds like (28.6):** slow blood, a low hum and work ticking over far off. It fizzes round you while it breaks you down. The Inspector sniffs, then says a long doubtful "hmm". Medicine clacks: it's the only sound in here that isn't wet. The music is on tiptoe.

**The kidneys (29.1; picked by Claude, so all of it is open to change):** they come after the liver, and their gate asks for level 13. You go through one nephron, the kidney's own filter, in its real order: the glomerulus, Bowman's capsule, down the loop of Henle and up again, the distal tubule, and back into the blood at the renal vein. The collecting duct leads off to the renal pelvis. In here the spike-swap control changes your size: small, then big, and so on. Small is harder to see, but currents carry you off more. Big stands up to a current, but everything sees it coming. Four filters go right across the tubes. Slits only let the small through; flaps only give to something big. The lights round a filter are green when you'd fit and orange when you wouldn't. Outside the kidneys you go back to your usual size. In a real kidney the slits, between the feet of the podocytes, do sort by size; the flaps and changing size are the game's.

**The kidneys' cells (29.2; picked by Claude, open to change):** they go by your size as well as your spike. A ring of beads round the receptor shows the size a cell wants: drawn in tight for small, spread wide for big, green when you're right and orange when you're not. Halfway through the lock it wants the other size, so you change in the middle of docking, on the spike-swap control. The wrong size counts as not fitting. There are three kinds: podocytes (Wedge, small first), proximal tubule cells (Block, big first) and principal cells (Star, small first). What the notebook says about each is real; wanting you a certain size is the game's.

**The Sifter (29.3; picked by Claude, open to change):** the kidneys' boss, a mesangial cell, in a round room under the glomerulus. In a real kidney these cells hold the filter's tiny blood vessels together, squeeze them, and eat what gets stuck. It lunges, and it sifts: rings over its head show an order of sizes, tight for small and wide for big, and then a wave goes through the whole room for each. Be the size a wave spares when it reaches you, or lose a plate. There's one wave in stage 1, two in stage 2 and three in stage 3, and no single size gets you through every time. Beating it pays 18 genetic material.

**The filtration chase (29.4; picked by Claude, open to change):** the kidneys' finale. With 11 cells taken and the Sifter beaten, the host drinks two litres of water, and a flood of it comes through the nephron behind you from the glomerulus. Two more filters shut for the chase, so the five you meet go small, big, small, big, small. The flood swims at 70% of your own top speed and catches up a little if you get far ahead. If it catches you, you lose a plate and it washes you back to the last chamber you got to, not to the start. Get back into the blood at the renal vein and the kidneys are yours. From then on you can change size in every zone, where a third press brings you back to your usual size.

**The kidneys' look (29.5; picked by Claude, open to change):** a nephron dressed as a real one is. Tiny blood vessels wind round the glomerulus, and podocytes sit on them with their feet laced over. The tubules have a soft brush, and beside the loop of Henle a red vessel runs down and a violet one up. The slit filters are laced feet, and the flap filters are six overlapping petals. The flood is amber water, churning with foam. The Sifter is a mesangial cell: stout arms holding two loops of blood vessel together, a scowl, and a sieve on its head with its last catch in it.

**The kidneys' sound (29.6; picked by Claude, open to change):** water trickling through thin pipes, with drips that ring and a low hum of pressure under it. Shrinking is a quick squeak upwards and swelling a rubbery bwomp downwards, so you can hear which size you are without looking. The slits twang as you slip through, and the flaps fold back with a flop. In the chase you hear the flood rolling behind you, louder the closer it is. The Sifter shakes its sieve, beads rattling, then gives a satisfied mm-hm. The music is plucked strings trickling in threes, a high kalimba tune, and a big low answer at the end of each bar.

**The brain (30.1; picked by Claude, so all of it is open to change):** it comes after the kidneys, and its gate asks for level 15. You get in at the area postrema, a spot where a real brain's wall against the blood is leaky, so it can taste poisons. From there you follow the nerves: along the sensory tract to the thalamus, up its radiation to the cortex, and out by a bridging vein to the great sinus. From the cortex the perforant path leads to the hippocampus, and the fornix from there back to the thalamus, so there's a loop. A signal runs down each nerve over and over. It builds up for two seconds where the nerve begins, and that's when you can grab it. Then it carries you to the far end at 18 m/s, more than three times your swimming speed, and hides you in its light. Signals only go one way, leaping between the gaps in the nerve's coat, as in a real nerve. One going by without you shoves you along, unless you're gripping the wall. The game's nerves are tunnels you swim in; in a real one the signal runs along its skin.

**The brain's cells (30.2; picked by Claude, open to change):** you get into a neuron by copying how it fires. A row of beads over its receptor flashes a short pattern: beads close together are a quick gap, far apart a long one. Line your spike up, wait for it to finish, then tap the same pattern back on Dock. Only quick or long counts, not the exact time, and close to the middle either will do. A wrong gap makes it fire again from the start. Time still makes the cell suspicious, which leaves room for a few tries. Pull back to let go, as with a heart cell. Neurons also fire to themselves, so you can learn a pattern before you dock. There are three kinds: relay neurons (Wedge; quick, quick, long), interneurons (Star; long, quick, quick, quick) and pyramidal neurons (Block; long, quick, long). Real neurons do fire in patterns that differ by kind; these exact ones are the game's.

**The Pruner (30.3; the idea by Claude, approved by the owner):** the brain's boss, a giant microglia in a room over the cortex. Real microglia prune connections between neurons that stay quiet, so this one attacks whatever doesn't fire. Beads over its head flash a pattern: tap it back on Dock, as with a neuron, and it stalls with its nucleus glowing. You get two goes. Miss both, or stay quiet, and it prunes the whole room for a plate. Patterns are 3 taps long in stage 1, then 4, then 5. In between it lunges along a line you can see. Every species can answer it. The size and the listening game are made up.

**The brain's finale (30.4; Claude's pick, the numbers are starting points):** breaking out through the blood-brain barrier. It's ready once 60% of the brain's cells are yours (12 of 20) and the Pruner is beaten. Go to the cortex and the barrier shuts the vein out of it, held by three seams (a real barrier's cells are held together by tight junctions). Ride a signal to the end of its nerve and you keep its spark for 12 seconds; touch the barrier with it and a seam breaks. The way to bring one is right round the brain's loop: cortex, hippocampus, thalamus, cortex, about half a minute. Two small microglia sweep across in front of the barrier, and one more for each seam broken; a touch trims 4 seconds off the spark. Go 75 seconds without breaking one and a seam mends. Pop, and you start over. With the last seam broken, swim out to the great sinus. The reward: alarms calm down 1.5 times as fast in every zone.

**The brain's look (30.5; picked by Claude, open to change):** a living web of nerve cells. Every neuron spreads forking branches over the wall, with star-shaped astrocytes between them. The cortex has folds that wind along side by side, the hippocampus two bands of little round granule cells, and the area postrema the blood vessels that make it leaky. Inside each nerve there's a bright ring at every gap in its insulation, where a real signal jumps from one to the next. The barrier is four flat cells laced together, and the small microglia in front are all branches. The Pruner is a microglia grown huge: a scowl, thin branches all over, and two arms that end in garden shears.

**The brain's sound (30.6; picked by Claude, open to change):** a soft hum that swells and sinks like brain waves, with nerve cells crackling far off. A signal is an electric rush that grows as it comes near and is all round you when you ride one. Every spike of a pattern is the same dry tick with a clear note in it, whether the cell fires it, the Pruner does or you copy it, so you can copy by ear. A spark kept chimes, the microglia's snip is a pair of shears, and a seam goes with a run of popping stitches and a snap. The Pruner's shears click while it mutters. The music is nerve cells calling to each other: a marimba fires quick, quick, long on one side, a plucked string answers on the other, and a kalimba thinks out loud.

Every organ from the lungs on has a boss before its finale. The play order of zones 2 to 7 is still to be decided; the table shows one possible order. More of the body (eyes, mouth, nose, head, skin and hands, feet) comes after the eight organs (Phase 33).

## 8. Look and sound

### Art rules
These are the version 2 rules. They get checked against the mascot direction (chunky, friendly, kid- and teen-friendly) when the art is locked in Phase 19.
1. **Everything is lit from behind.** There's no sun in a body. Light shines *through* tissue, the way a hand glows over a torch: warm reds, soft pinks, a deep translucent glow from within.
2. **Wet and soft.** Glossy highlights, subsurface scattering, slow wobble. Nothing hard or metallic except medicine, which should look clinical and foreign.
3. **Stylized, not realistic.** Simple shapes and big readable silhouettes. Detail comes from shaders and lighting, not dense models, which is buildable alone and runs on phones.
4. **Each organ has its own palette.** For example: bloodstream deep red and amber, lungs pale pink and cold blue air, stomach acid green on dark mauve, brain violet-grey with white signal light.
5. **Immune cells read as characters.** The macrophage is a slow, hungry blob. The neutrophil is a twitchy patroller. T cells are calm and precise. Behaviour tells you who's who before any UI does, and their weak spots are visible in their design.

### The locked direction (decided 2026-12-14, Phase 19)
- **Style: polished toon with real-feeling materials.** Cartoon shapes and thick plum outlines (the mascot sheet's ink, `#24122E`) on everything that moves, but with high-end surfaces: tissue that glows from behind, wet gloss, soft depth of field and soft particles. The target is a big-studio animated film, not a flat cartoon and not medical realism. Detail lives in shaders, light and silhouette.
- **The virus is the mint mascot from [the concept sheet](art/virus-concept.html), as it is:** chunky, big eyes, plum outline, spike tips told apart by colour and shape. The shape-shifter and the bacterium are designed as its siblings.
- **Characters (decided 2026-12-15):** every character shares the mascot's face (big white eyes with a plum pupil and a shine, a small smile, blush) and plum outline. The shape-shifter is a faceted apricot bean (`#FFB27A`, nubs `#E8663D`) in a coat of stubby nubs; the bacterium is a blue-green rod (`#3D999E`, trim `#256D73`) with hoops, a tuft of pili and a gold flagellum motor. Spike tips have a colour per shape: wedge coral `#FF6B5B`, block violet `#8B6CFF`, star gold `#FFD23F`. Immune cells keep their real shape and get the same kind of face, each with its own expression and colour: the macrophage a big cream blob with blunt reaching arms and a hungry open mouth; the neutrophil a grainy lilac ball with a determined brow; the T cell a smooth blue ball ringed with Y-shaped receptors, a serious brow and its big nucleus worn like a beret; the dust keeper a lumpy, dust-speckled six-armed heap with a scowl. Their nucleus shows on their back and glows when the weak spot opens. No skeletons: characters move with the wobble shader and squash and stretch from code; rigs can come in Phase 20 if animations need them.
- **Art is built in code and in Blender.** Models are made in Blender (driven through the Blender MCP), exported into `Assets/_Project/Art`, and placed by the scene builder, which stays the only thing that writes scenes. No bought asset packs. Shaders are written for URP.
- **Colour is the main tool, and the zones are one body.** Every zone mixes warm tissue light with cool fluid, and the balance moves as you travel: the lungs lean cool, the bloodstream leans warm, so the hub and the lungs feel like neighbours. The mint virus is the only mint in the world, so the player always pops.

### Palettes (Phase 19.1)
| Role | Lungs | Bloodstream |
|---|---|---|
| Tissue (lit) | `#F7C4C9` soft pink | `#C2283F` vessel red |
| Tissue (shadow) | `#B86A82` mauve | `#5A0F2A` deep wine |
| Backlight glow | `#FFE0CC` peach | `#FF9F45` amber |
| Fluid and fog | `#A8DBFF` cold air blue | `#7A1C3A` warm plasma |
| Deep fog | `#3E5FA8` night blue | `#2B0A1E` near black |
| Cool accent | `#6FE3FF` oxygen glint | `#6FE3FF` oxygen glint |
| Zone detail | `#E3E67A` mucus green-gold | `#E8473F` red blood cells |

**Light through tissue (Phase 19.2, 2026-12-14):** where light shines through, tissue turns towards a deeper glow-through colour instead of getting whiter: coral `#FF8A7A` in the lungs, amber `#EE5A2C` in the bloodstream (where it covers less of the wall, 0.7 of the lungs' amount, so the vessels stay red). The lungs' fog in-engine is `#5C87D6`, a stronger blue than the fluid colour, so distance reads as cold air. The target picture is [art/lookdev-reference-airway.png](art/lookdev-reference-airway.png).

**Style frames (Phase 19.3, 2026-12-14):** the lungs' shapes come from a small Blender kit placed by the builder: C-shaped cartilage rings down every airway, soft lumps between them, bubble clusters over the air sacs (the alveoli), and a larynx closing the throat with cold outside light glowing through its slit, so looking back up reads as the way out. Cilia are the airway's own tissue, paler and glossier, not a separate colour. The fog is light enough to see about 30 m. Frames are in [art/frames](art/frames).

Shared across the body: plum ink `#24122E` (outlines and UI text), the virus mint `#3FE0B5` (light `#9FF3D9`, dark `#1FAE8A`), jackpot gold `#FFD23F`, danger coral `#FF6B5B`. Immune cells get their own family in 19.4.

### Interface
- A small HUD at the edges: health, zone alert, the body clock, swarm count, and the skill and ultimate cooldowns.
- The menus, map and notebook use one consistent style, set in the art phase. No sci-fi holograms.
- **The menus' style (asked for by the owner 2027-01-01, Phase 36.2; code `UiPixel.cs`):** a 16-bit adventure game. Chunky pixel frames, pixel pictures, and pixel letters (Jersey) for titles, names and numbers. **One colour, one meaning:** each section has its own colour and picture, the same on its button and its page. Red is your attack, blue your skill, gold your ultimate. A green button goes on, amber takes care, red leaves. Colour never stands alone: there's always a picture or a word with it. Longer text stays in Atkinson Hyperlegible. The germ stays smooth 3D, like the game.
- **The style while you play (locked 2026-12-15, Phase 19.5; [art/ui-style.html](art/ui-style.html), code `UiStyle.cs`):** small rounded plum plates at the screen's edge. Mint is you and the main action, gold exp, jackpots and a ready ultimate, coral danger. Type: Grandstander, Atkinson Hyperlegible, and Gochi Hand for hand-lettered callouts. No glows, gradients or glass: the 3D world keeps all the glow. (Until 36.2 the menus were sheets of blue-ruled lab paper.)

### Sound
- The **heartbeat is the metronome**. Music layers come in and drop out with the zone alert, and a fight layer joins during fights.
- The outside world comes through muffled: the host's voice, their room, the coffee machine.
- Every immune agent has a sound you can recognize, so you can hear danger before you see it.

## 9. Controls
- **Desktop/web:** WASD and mouse, full gamepad support, remappable keys. Actions: move, camera, scan, dock, burst, swarm, basic attack, skill, ultimate, dodge, and the break-free key.
- **Mobile:** virtual stick, plus tap buttons for scan, dock, burst, swarm, attack, skill, ultimate and dodge.
- All input goes through Unity's Input System.

## 10. Accessibility
Receptor shapes don't depend on colour. The game has subtitles for the host's voice and important sounds, a reduce-motion setting (camera shake, the breathing sway), remappable controls, adjustable immune difficulty, and an option to make the break-free presses easier (hold instead of mash).

## 11. Saving
The game autosaves on zone exit, at infected cells and at checkpoints. The browser version saves in the browser, and desktop and mobile save to local files. No accounts.

## 12. Scope
- **Full game:** eight organs, both endings, New Game+.
- **First milestone (vertical slice):** the bloodstream plus the lungs, built to final quality and playable in the browser. Before the art phase, the slice also gets fighting, health and checkpoints, exp, levels and food chests, the three species, the lungs boss and the lungs minigame (Phases 14–18).
- **After the full game:** the whole human (eyes, mouth, nose, head, hands, feet), the wardrobe (cosmetics only, no stats), more species, and new modes (quiz, time attack, survival, daily challenge, arena, and maybe doctor mode and co-op). See Phases 44 and 45; the wardrobe and the species are in the big revision (Phases 33–43).

## 13. Open questions
- The second virus's look (it's based on flu; its kit and starting stats are in 3.3)
- The minimum level for each organ gate after the heart (the heart needs level 5; the species unlock levels are decided, 6.11)
- Play order of zones 2 to 7
- The germs' names
- How many in-game days a full campaign lasts
- Whether the host gets a name and a face in the endings
- Whether New Game+ moves to a different body (for example, a child or an athlete, with a different immune system)
