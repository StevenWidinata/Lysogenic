# Lysogenic

You are a virus. The body you've landed in is huge, alive and doesn't know you're there yet.

Lysogenic is a single-player 3D stealth exploration game. You slip into cells, choose whether to hide inside them or burst them open, and spread from organ to organ before the immune system learns your shape and shuts you down.

It's being built in Unity, browser first, with desktop and mobile versions later.

## How it plays

**The body moves.** The lungs breathe, the heart beats, the stomach floods with acid at mealtimes. Levels shift with that rhythm: gaps open on an inhale, valves swing open on a beat. You learn to move with the body, not against it.

**Every infection is a choice.** Once you're inside a cell:
- **Hide** (the lysogenic cycle, where the game gets its name): your DNA sleeps in the cell, safe and silent, but you spread slowly.
- **Burst** (the lytic cycle): the cell explodes into a swarm of copies of you that follow you around. You can send them to infect other cells, or throw them at a macrophage as a decoy. It's fast, and it's loud.

**The body learns you.** The immune system adapts. Antibodies are made to fit the shape you're using, so if you keep the same spikes for too long, the whole body is hunting them. Mutate and they lose track of you, until they catch up again.

You mostly avoid the immune system rather than fight it. Getting caught sends you back to your last infected cell, so taking risks never costs much.

## The world

The bloodstream is the hub. It connects eight organs, and each one is a chapter with its own rules:

| Zone | What makes it different |
|---|---|
| Bloodstream | Fast currents, riding red blood cells between organs |
| Lungs | Breathing reshapes the space. Mucus traps you, and the cough blasts the whole zone |
| Heart | Valves open on the beat |
| Stomach | Acid rises and falls with meals |
| Intestines | Gut bacteria with their own agenda |
| Liver | Detox cells break down anything that sits still |
| Kidneys | Filters that only let the right size through |
| Brain | A barrier that's almost impossible to cross |

You hear the person you're inside, muffled through the tissue: coughing, on the phone, saying they feel off. They get sick. They don't die. How you played decides the ending: ride a sneeze out into a new host, or settle in as a permanent, hidden passenger.

## Look

Everything is lit from behind, the way a hand glows red over a torch, because there's no sun inside a body. The art is stylized, soft and wet-looking, with its own palette for each organ. Immune cells act like characters you learn to read. The encyclopedia is a microscopist's notebook full of ink diagrams, and every entry is real biology.

## Status

In development. The core mechanics (Phases 3 to 9) and the game framework (Phase 10: zones, title screen, saving, pause menu) and the bloodstream hub (Phase 11) are built in grey-box; the lungs layout is next. How to try it: [docs/PLAYTEST.md](docs/PLAYTEST.md)

- Design: [docs/GDD.md](docs/GDD.md)
- Roadmap (30 phases): [docs/ROADMAP.md](docs/ROADMAP.md)
- Setup: [docs/SETUP.md](docs/SETUP.md)

First goal: the bloodstream and the lungs, built to final quality and playable in the browser.
