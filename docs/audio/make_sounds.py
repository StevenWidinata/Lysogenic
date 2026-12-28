"""
Renders every one-shot sound in the game (Phase 21.1) into Assets/_Project/Resources/Audio/Sfx as WAV.

    python docs/audio/make_sounds.py            # all of them
    python docs/audio/make_sounds.py hit pop    # just these (by name prefix)

A sound with variants is written as name_1.wav, name_2.wav...; the game picks one at random each time, so a
fight doesn't machine-gun the same file. The names match the Sfx enum in Scripts/Runtime/Audio/Sound.cs
(snake_case here, PascalCase there).

The palette, in words: the virus is small, rubbery and pleased with itself, so its sounds are bouncy plucks in
C major pentatonic; the body is wet and soft (bubbles, squelches, round thumps); immune cells are lower, rougher and
minor; the UI is the virus's field kit of graph paper, so it ticks like a pencil and slides like paper.
"""
import os
import sys
import zlib

import numpy as np
from scipy import signal
from scipy.io import wavfile

sys.path.insert(0, os.path.dirname(__file__))
from synth import *  # noqa: E402,F403
import synth as _synth  # noqa: E402  (for its random source, which seed() replaces)

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
AUDIO = os.path.join(ROOT, "Assets", "_Project", "Resources", "Audio")

SOUNDS = {}
HALF_RATE = {"Body", "Immune", "Host"}
# Music instruments with nothing high in them (the kalimba and the shaker and hats keep the full rate).
HALF_RATE_INSTRUMENTS = {"bass", "brass", "pizz", "marimba"}


def sound(name, variants=1, folder="Sfx"):
    def wrap(fn):
        SOUNDS[name] = (fn, variants, folder)
        return fn
    return wrap


PENTA = ["C", "D", "E", "G", "A"]


def penta(i, octave=5):
    """The i-th step up the C major pentatonic from C<octave>."""
    return hz(f"{PENTA[i % 5]}{octave + i // 5}")


# ---------------- Infection ----------------

@sound("fit")
def fit(v):
    """The spike lines up with the receptor: a key clicking home and a little ding."""
    click = highpass(noise(0.03), 2000) * perc(0.03, 0.004)
    tock = marimba(hz("G5"), 0.18) * 0.6
    ding = bell(hz("C7"), 0.35) * 0.25
    return mix(click, tock, at(ding, 0.03))


@sound("enter")
def enter(v):
    """Slipping into a cell: a slurpy squelch, a bubble, and a pleased two-note pluck."""
    slurp = squelch(0.32, 900, 200) * 0.7
    pop = bubble(500, 0.1, 2.6) * 0.6
    notes = mix(pluck(hz("G5"), 0.4), at(pluck(hz("C6"), 0.5), 0.09))
    return mix(slurp, at(pop, 0.2), at(notes * 0.8, 0.22))


@sound("reject")
def reject(v):
    """The cell throws you off: a rubbery boing going down, a little sour."""
    s = 0.33
    f = glide(330, 110, s, 0.8) * wobble(s, 22, 0.06)
    body = tri(f, s) * env(s, 0.004, 0.12, 0.2, 0.08)
    buzz = lowpass(square(f * 1.5, s, 6), 900) * 0.25 * env(s, 0.004, 0.06, 0, 0.05)
    return mix(body, buzz)


@sound("alarm")
def alarm(v):
    """An infected cell warning its neighbours: two soft bell notes, coral and worried (a falling minor third)."""
    a = bell(hz("E6"), 0.4)
    b = bell(hz("C#6"), 0.45)
    s = mix(a, at(b, 0.14))
    s = s * (1 + 0.25 * np.sin(2 * np.pi * 9 * np.arange(len(s)) / RATE))
    return room(lowpass(s, 4000), 0.2, 3000, 0.2, 0.25)


@sound("scanned")
def scanned(v):
    """A scan lands: three quick plucks up the scale and a shimmer."""
    notes = mix(*[at(pluck(penta(i + 5, 5), 0.35, 0.8), i * 0.055) for i in range(3)])
    shimmer = highpass(noise(0.4), 6000) * swell(0.4, 0.2) * 0.08
    return mix(notes, at(shimmer, 0.08))


@sound("burst", variants=2)
def burst(v):
    """A cell bursts open with your copies inside: a wet pop, a gush and a cascade of bubbles."""
    seed(100 + v)
    s = 0.9
    low = thump(70, 0.35, 1.2, 0.3) * 0.9
    gush = sweep_lowpass(noise(s), 4000, 300) * perc(s, 0.18, 0.003) * 0.6
    fizz = bubbles(24, s, 400, 2200, 0.06) * 0.35 * np.linspace(1, 0.2, n_of(s))
    return soft_clip(mix(low, gush, at(fizz, 0.04)), 1.3)


@sound("send")
def send(v):
    """A copy sent off: a small bright pip."""
    return mix(bubble(900, 0.08, 1.8), at(pluck(hz("E6"), 0.18, 0.4) * 0.4, 0.01))


# ---------------- Changing size, and the kidneys' filters (29.6) ----------------

@sound("shrink")
def shrink(v):
    """You shrink: a quick squeak upwards, like letting go of a balloon, that ends as a tiny pip."""
    s = 0.24
    f = np.interp(time(s), [0, 0.15, s], [330, 1250, 1500])
    return mix(tri(f, s) * swell(s, 0.35, 1.0) * 0.5, at(blip(1500, 1900, 0.07, decay=0.02) * 0.35, 0.17))


@sound("swell")
def swell_up(v):
    """You swell: a round rubbery "bwomp" downwards, with some weight at the end of it."""
    s = 0.34
    f = np.interp(time(s), [0, 0.22, s], [420, 135, 120]) * (1 + 0.03 * np.sin(2 * np.pi * 17 * time(s)))
    return soft_clip(mix(tri(f, s) * swell(s, 0.4, 0.9) * 0.7, at(thump(75, 0.2, 0.5, 0.05) * 0.5, 0.14)), 1.2)


@sound("slip")
def slip(v):
    """Small, through the slits: a wet flick, and the slits twang behind you."""
    s = 0.4
    flick = bandpass(noise(0.12), 900, 3800) * swell(0.12, 0.3, 1.5) * 0.4
    twang = sum(pluck(f, 0.3, 0.35) * a for f, a in ((392, 0.3), (440, 0.24), (523, 0.2)))
    return mix(flick, at(twang, 0.06), np.zeros(n_of(s)))


@sound("flaps")
def flaps(v):
    """Big, through the flaps: thick petals folded back one after another, and a soft flop."""
    s = 0.6
    out = np.zeros(n_of(s))
    for k in range(4):
        x = squelch(0.2, 160 + 40 * k, 700) * (0.5 - 0.07 * k)
        i = n_of(0.05 * k)
        out[i:i + len(x)] += x[: max(0, len(out) - i)]
    return soft_clip(mix(out, at(thump(85, 0.22, 0.6, 0.1) * 0.6, 0.24)), 1.2)


# ---------------- The brain (30.6) ----------------

@sound("spike")
def spike(v):
    """A nerve cell fires, or you copy it: one dry electric tick with a clear note in it, so a rhythm can be copied by ear."""
    tick = highpass(noise(0.02), 2500) * perc(0.02, 0.003) * 0.6
    zap = blip(1900, 880, 0.05, tri, decay=0.012) * 0.7
    note = sine(np.full(n_of(0.16), hz("A5")), 0.16) * perc(0.16, 0.035) * 0.5
    return mix(tick, zap, note)


@sound("spark")
def spark(v):
    """You burst out of a nerve and keep its spark: a crackle that opens into a bright rising fifth."""
    s = 0.55
    out = np.zeros(n_of(s))
    for k in range(7):
        x = highpass(noise(0.015), 3000) * perc(0.015, 0.003) * (0.45 - 0.05 * k)
        i = n_of(0.2 * _synth._rng.random())
        out[i:i + len(x)] += x
    return mix(out, at(bell(hz("A5"), 0.35) * 0.3, 0.05), at(bell(hz("E6"), 0.4) * 0.35, 0.14))


@sound("snip")
def snip(v):
    """Shears close on your spark: two blades scrape, then clack."""
    scrape = bandpass(noise(0.11), 3200, 8000) * swell(0.11, 0.8, 1.6) * 0.45
    clack = mix(highpass(noise(0.03), 1800) * perc(0.03, 0.005) * 0.9, sum(sine(np.full(n_of(0.14), f), 0.14) * a for f, a in ((1730, 0.25), (2610, 0.18), (3940, 0.1))) * perc(0.14, 0.03))
    return mix(scrape, at(clack, 0.1))


@sound("seam")
def seam(v):
    """A seam in the barrier goes: stitches popping one after another, faster and faster, and a deep rubbery snap."""
    s = 0.9
    out = np.zeros(n_of(s))
    t, gap = 0.0, 0.085
    for k in range(7):
        x = pluck(180 + 28 * k, 0.12, 0.6) * (0.3 + 0.04 * k)
        i = n_of(t)
        out[i:i + len(x)] += x[: max(0, len(out) - i)]
        t += gap
        gap *= 0.82
    boom = mix(thump(62, 0.4, 0.7, 0.4), bandpass(noise(0.12), 500, 2600) * perc(0.12, 0.03) * 0.5)
    return soft_clip(mix(out, at(boom, t)), 1.2)


# ---------------- Immune cells noticing you ----------------

@sound("notice")
def notice(v):
    """An immune cell's "hm?": a nasal hum that goes up at the end."""
    s = 0.34
    f = glide(170, 260, s, 3.0)
    buzz = saw(f, s, 20)
    hum = formants(buzz, 300, 900, 2300, 8.0) * env(s, 0.03, 0.3, 0.8, 0.08)
    return lowpass(hum, 2500)


@sound("spotted")
def spotted(v):
    """It's coming for you: a sharp stab of a clashing chord and a slap."""
    s = 0.45
    stab = mix(marimba(hz("A3"), s), marimba(hz("Bb3"), s), marimba(hz("E4"), s) * 0.6)
    brass = lowpass(saw(hz("A2"), s, 16) + saw(hz("Bb2"), s, 16), 1400) * env(s, 0.01, 0.12, 0.2, 0.1) * 0.5
    slap = snare(0.2) * 0.5
    return soft_clip(mix(stab, brass, slap), 1.4)


@sound("warn")
def warn(v):
    """An attack is coming (the yellow warning): a rising, wobbling whine."""
    s = 0.55
    f = glide(260, 620, s, 1.5) * wobble(s, 18, 0.04)
    tone = tri(f, s) * swell(s, 0.8, 1.5)
    rasp = bandpass(noise(s), 800, 3000) * swell(s, 0.85, 2.0) * 0.25
    return mix(tone, rasp)


@sound("swallowed")
def swallowed(v):
    """A macrophage gulps you down: a big low squelch and a gulp."""
    s = 0.7
    gulp = sine(glide(220, 60, 0.5, 0.6), 0.5) * env(0.5, 0.01, 0.2, 0.3, 0.15)
    sq = squelch(s, 700, 120) * 0.8
    return lowpass(mix(sq, at(gulp, 0.12)), 1800)


# ---------------- Fighting ----------------

@sound("ram", variants=2)
def ram(v):
    """Shooting off in a spike ram: a short rising whoosh with a springy twang."""
    seed(200 + v)
    s = 0.24
    whoosh = bandpass(noise(s), 500, 3500) * swell(s, 0.35, 1.2) * 0.7
    twang = tri(glide(220 + 30 * v, 520 + 40 * v, 0.16, 0.6), 0.16) * perc(0.16, 0.07) * 0.6
    return mix(whoosh, twang)


@sound("hit", variants=3)
def hit(v):
    """Your ram lands on an immune cell: a squishy thwack."""
    seed(300 + v)
    s = 0.3
    body = thump(95 + 15 * v, 0.25, 1.4, 0.0) * 0.9
    smack = bandpass(noise(s), 700, 5000) * perc(s, 0.035) * 0.9
    squish = squelch(0.18, 1200, 400) * 0.35
    return soft_clip(mix(body, smack, squish), 1.6)


@sound("weak_hit")
def weak_hit(v):
    """A hit on a weak spot: the thwack and a gold clang on top."""
    return mix(hit(1) * 0.8, at(bell(hz("G6"), 0.5) * 0.45, 0.01), at(bell(hz("D7"), 0.4) * 0.25, 0.02))


@sound("pop", variants=2)
def pop(v):
    """An immune cell pops like a balloon: a pop, a puff and bubbles flying."""
    seed(400 + v)
    s = 0.7
    crack = highpass(noise(0.05), 800) * perc(0.05, 0.008) * 1.2
    puff = sweep_lowpass(noise(s), 5000, 400) * perc(s, 0.09) * 0.5
    drop = sine(glide(900, 180, 0.25, 0.7), 0.25) * perc(0.25, 0.08) * 0.6
    fizz = bubbles(14, 0.6, 700, 2600, 0.05) * 0.3
    return mix(crack, puff, drop, at(fizz, 0.03))


@sound("dash")
def dash(v):
    """A dash: a quick airy swish."""
    s = 0.22
    return bandpass(noise(s), 900, 6000) * swell(s, 0.25, 1.0)


@sound("perfect")
def perfect(v):
    """A perfect dodge (time slows): a reversed shimmer into a bright chord."""
    s = 0.9
    rev = (highpass(noise(0.3), 3000) * np.linspace(0, 1, n_of(0.3)) ** 3) * 0.3
    chord = mix(*[bell(hz(n), 0.8) for n in ("C6", "E6", "G6", "C7")]) * 0.4
    return mix(rev, at(room(chord, 0.6, 6000, 0.35, 0.3), 0.3))


@sound("hurt", variants=2)
def hurt(v):
    """You're hit: a rubbery squeak going down and a dull thud."""
    seed(500 + v)
    s = 0.32
    squeak = formants(saw(glide(520 + 60 * v, 240, s, 0.7), s, 18), 700, 1400, 2600, 7.0) * env(s, 0.005, 0.12, 0.2, 0.06)
    thud = thump(80, 0.2, 0.8, 0.2) * 0.8
    return mix(lowpass(squeak, 3000) * 0.7, thud)


@sound("shield")
def shield(v):
    """The slime shield takes a hit: a wet splat."""
    s = 0.35
    splat = sweep_lowpass(noise(s), 2500, 300) * perc(s, 0.06) * 0.8
    bloop = bubble(260, 0.2, 1.6) * 0.7
    return mix(splat, bloop, at(bubbles(6, 0.25, 400, 1200, 0.05) * 0.3, 0.05))


@sound("break_free")
def break_free(v):
    """Bursting out of a macrophage: a squelch that stretches and a big pop."""
    s = 0.7
    stretch = squelch(0.35, 150, 900) * 0.7
    out = mix(pop(1) * 0.9, at(pluck(hz("C6"), 0.4) * 0.5, 0.05))
    return mix(stretch, at(out, 0.28))


@sound("struggle", variants=3)
def struggle(v):
    """A shove from inside a macrophage: a short muffled squish."""
    seed(600 + v)
    return lowpass(squelch(0.16, 300 + 80 * v, 700), 1500) * 0.9


# ---------------- Rewards ----------------

@sound("gem", variants=5)
def gem(v):
    """Picking up an exp gem: a tiny bright tink, one note of the pentatonic per variant, so a run of them plays a tune."""
    n = penta(v, 6)
    return mix(bell(n, 0.35) * 0.6, pluck(n, 0.2, 1.0) * 0.4)


@sound("level_up")
def level_up(v):
    """A level: a quick run up the scale, then a warm chord."""
    run = mix(*[at(pluck(penta(i, 5), 0.3, 0.7), i * 0.06) for i in range(6)])
    chord = mix(*[bell(hz(n), 1.2) for n in ("C5", "G5", "C6", "E6")]) * 0.5
    low = bass(hz("C3"), 0.8, 0.2) * 0.4
    return room(mix(run, at(chord, 0.36), at(low, 0.36)), 0.5, 5000, 0.25, 0.5)


@sound("chest")
def chest(v):
    """A food chest's husk peels open: a creak, a pop and a sparkle."""
    s = 0.5
    creak = formants(saw(glide(90, 150, s, 1.0) * wobble(s, 30, 0.08), s, 20), 400, 1100, 2400, 10.0) * swell(s, 0.7) * 0.5
    sparkle = mix(*[at(bell(penta(i + 2, 6), 0.3) * 0.3, 0.45 + i * 0.05) for i in range(4)])
    return mix(lowpass(creak, 2500), at(bubble(400, 0.12) * 0.7, 0.42), sparkle)


@sound("absorb")
def absorb(v):
    """Eating from a chest: gulp, gulp."""
    g = sine(glide(300, 120, 0.15, 0.6), 0.15) * perc(0.15, 0.06)
    return mix(g, at(g * 0.8, 0.17), at(bubble(500, 0.08) * 0.4, 0.05))


@sound("checkpoint")
def checkpoint(v):
    """A resting cell takes you in (saved): a soft two-chord chime."""
    a = mix(*[bell(hz(n), 1.0) for n in ("F5", "A5", "C6")]) * 0.4
    b = mix(*[bell(hz(n), 1.3) for n in ("E5", "G5", "C6")]) * 0.45
    return room(mix(a, at(b, 0.22)), 0.5, 4000, 0.3, 0.6)


@sound("mutation")
def mutation(v):
    """A mutation grows: a springy sproing and sparkles."""
    s = 0.6
    spring = tri(glide(180, 900, 0.35, 0.5) * wobble(0.35, 26, 0.08), 0.35) * env(0.35, 0.005, 0.2, 0.3, 0.1) * 0.6
    sparkle = mix(*[at(bell(penta(i + 4, 6), 0.4) * 0.3, 0.2 + i * 0.06) for i in range(4)])
    return mix(spring, sparkle)


@sound("organ_taken")
def organ_taken(v):
    """An organ falls to you: a big bright fanfare of plucks over a bass."""
    melody = ["C5", "E5", "G5", "C6", "G5", "C6", "E6"]
    times = [0, 0.1, 0.2, 0.3, 0.5, 0.6, 0.75]
    notes = mix(*[at(pluck(hz(n), 0.6, 0.8), t) for n, t in zip(melody, times)])
    chord = mix(*[bell(hz(n), 2.0) for n in ("C5", "E5", "G5", "C6")]) * 0.45
    drum = mix(thump(60, 0.4), at(thump(60, 0.4), 0.3), at(snare(0.3) * 0.6, 0.75))
    return room(mix(notes, at(chord, 0.75), drum * 0.6, at(bass(hz("C2"), 1.6, 0.4) * 0.6, 0.75)), 0.7, 5000, 0.3, 0.8)


# ---------------- The dust keeper (the lungs' boss) ----------------

@sound("slam")
def slam(v):
    """The dust keeper comes down on the wall: a huge soft boom and a puff of dust."""
    s = 1.2
    boom = thump(42, 0.9, 0.8, 0.4) * 1.0
    rumble = lowpass(brown(s), 160) * perc(s, 0.35) * 0.6
    dust = bandpass(noise(s), 1500, 7000) * perc(s, 0.25, 0.01) * 0.25
    return soft_clip(mix(boom, rumble, dust), 1.3)


@sound("big_breath")
def big_breath(v):
    """The dust keeper's big breath in: a long hollow roar of air rising."""
    s = 1.6
    air = sweep_lowpass(pink(s), 250, 2200) * swell(s, 0.85, 1.6)
    moan = formants(saw(glide(70, 95, s), s, 20), 300, 700, 2000, 5.0) * swell(s, 0.8, 2.0) * 0.4
    return mix(air, lowpass(moan, 1200))


# ---------------- The cough ----------------

@sound("cough_blast", variants=3)
def cough_blast(v):
    """One of the host's coughs, from inside the airway: a barked roar of air."""
    seed(700 + v)
    s = 0.9
    bark = formants(saw(glide(150 + 15 * v, 95, 0.35), 0.35, 24), 600, 1200, 2600, 4.0) * env(0.35, 0.01, 0.12, 0.3, 0.1)
    air = sweep_lowpass(noise(s), 3500, 500) * perc(s, 0.25, 0.01)
    boom = thump(50, 0.5, 0.6, 0.0) * 0.8
    return soft_clip(mix(lowpass(bark, 1600) * 0.6, air * 0.8, boom), 1.5)


@sound("wheeze")
def wheeze(v):
    """The chest tightening before the cough: a thin whistle riding the breath."""
    s = 1.4
    whistle = sine(hz("F#5") * wobble(s, 5.5, 0.015), s) * swell(s, 0.55, 1.5) * 0.25
    air = bandpass(pink(s), 400, 2500) * swell(s, 0.5, 1.2) * 0.6
    return mix(whistle, air)


# ---------------- UI: the field kit (graph paper and a pencil) ----------------

@sound("ui_move")
def ui_move(v):
    """Moving between buttons: a pencil tick."""
    return mix(highpass(noise(0.03), 2500) * perc(0.03, 0.003), marimba(hz("A6"), 0.06) * 0.25)


@sound("ui_confirm")
def ui_confirm(v):
    """Pressing a button: a rubber stamp and a pluck."""
    stamp = thump(140, 0.1, 0.4, 0.5) * 0.7
    return mix(stamp, at(pluck(hz("C6"), 0.25, 0.6) * 0.6, 0.02))


@sound("ui_back")
def ui_back(v):
    """Going back: a pluck down and a softer stamp."""
    return mix(thump(120, 0.08, 0.3, 0.4) * 0.5, pluck(hz("G5"), 0.2, 0.3) * 0.4, at(pluck(hz("D5"), 0.25, 0.3) * 0.4, 0.06))


@sound("ui_open")
def ui_open(v):
    """A sheet of paper slides in (pause, notebook, mutations, the map)."""
    s = 0.3
    slide = bandpass(pink(s), 1200, 7000) * swell(s, 0.6, 1.3) * 0.6
    flap = bandpass(noise(0.05), 400, 2500) * perc(0.05, 0.012) * 0.5
    return mix(slide, at(flap, 0.24))


@sound("ui_close")
def ui_close(v):
    """The sheet slides away."""
    s = 0.25
    return bandpass(pink(s), 1000, 6000) * swell(s, 0.3, 1.3) * 0.6


@sound("ui_denied")
def ui_denied(v):
    """Can't do that (not enough genetic material, say): a dull double tock."""
    t = marimba(hz("D4"), 0.12) * 0.7
    return lowpass(mix(t, at(t, 0.1)), 2000)


@sound("stomach_growl", variants=2)
def stomach_growl(v):
    """The stomach growls: the acid is about to come up (26.6). A long, rolling rumble with bubbles in it.
    Most of it is over 120 Hz: it's a warning, and laptop speakers can't play much below that."""
    seed(2660 + v)
    s = 2.4
    f = np.interp(time(s), [0, s * 0.25, s * 0.5, s * 0.75, s], [125, 205, 150, 230, 110]) * (1 + 0.05 * v)
    f = f * (1 + 0.05 * np.sin(2 * np.pi * 11 * time(s)))
    roll = formants(saw(f, s, 28), 300, 720, 1500, 5.0) * swell(s, 0.45, 1.1)
    # It catches as it goes, like a real one.
    roll *= 0.7 + 0.3 * np.sin(2 * np.pi * (6 + 3 * time(s)) * time(s))
    out = mix(highpass(roll, 130), 0.18 * sine(f * 0.5, s) * swell(s, 0.45, 1.2))
    t = 0.3
    while t < s - 0.3:
        d = 0.08 + 0.07 * _synth._rng.random()
        p = 300 + 380 * _synth._rng.random()
        pop = sine(np.interp(time(d), [0, d], [p, p * 1.8]), d) * perc(d, d * 0.35) * 0.35
        i = n_of(t)
        out[i:i + len(pop)] += pop[: max(0, len(out) - i)]
        t += 0.1 + 0.25 * _synth._rng.random()
    return soft_clip(out, 1.6)


# ---------------- The body (Phase 21.2): Resources/Audio/Body ----------------
# Loops end in _loop and are seamless; the game sets their loudness every frame from what the body is doing.

@sound("heart_lub", variants=3, folder="Body")
def heart_lub(v):
    """The first, deeper half of a heartbeat, heard from inside: a soft boom with a wet valve slap in it.
    Saturated a little so it has overtones at 100 to 300 Hz, which laptop speakers can play; the boom alone can't be heard on them."""
    seed(800 + v)
    s = 0.45
    boom = thump(46 + 3 * v, s, 0.7, 0.0)
    body = sine(glide(150 + 8 * v, 110, s), s) * perc(s, 0.07, 0.004) * 0.9
    slap = lowpass(noise(s), 600) * perc(s, 0.03, 0.004) * 0.5
    return lowpass(soft_clip(mix(boom, body, slap), 2.5), 900, order=3)


@sound("heart_dub", variants=3, folder="Body")
def heart_dub(v):
    """The second half: shorter and a little higher."""
    seed(820 + v)
    s = 0.3
    boom = thump(62 + 3 * v, s, 0.5, 0.0) * 0.8
    body = sine(glide(190 + 8 * v, 140, s), s) * perc(s, 0.05, 0.003) * 0.8
    slap = lowpass(noise(s), 800) * perc(s, 0.02, 0.003) * 0.45
    return lowpass(soft_clip(mix(boom, body, slap), 2.5), 1000, order=3)


@sound("blood_surge", variants=2, folder="Body")
def blood_surge(v):
    """In the vessels, each beat shoves the blood along: a deep whoosh swelling after the thump."""
    seed(840 + v)
    s = 0.8
    rush = bandpass(pink(s), 60, 420) * swell(s, 0.3, 1.4)
    return rush


@sound("blood_bed_loop", folder="Body")
def blood_bed(v):
    """The bloodstream's room tone: a deep, slowly moving rumble."""
    s = 8.0
    r = lowpass(brown(s + 1), 180, order=3)
    slow = 0.75 + 0.25 * np.sin(2 * np.pi * time(s + 1) / 4.0)
    return loopable(r * slow, 1.0)


@sound("lungs_bed_loop", folder="Body")
def lungs_bed(v):
    """The lungs' room tone: a hollow, airy hush, like a big soft tube."""
    s = 8.0
    air = bandpass(pink(s + 1), 120, 1400)
    tube = peak(air, 210, 6, 0.8)
    tube = peak(tube, 470, 8, 0.5)
    return loopable(tube, 1.0)


@sound("stomach_bed_loop", folder="Body")
def stomach_bed(v):
    """The stomach's room tone (26.6): a close, wet hush with slow gurgles rolling through it."""
    s = 10.0
    out = 0.12 * lowpass(brown(s + 1), 260, order=3) + 0.6 * bandpass(pink(s + 1), 150, 700)
    t = 0.3
    while t < s:
        d = 0.5 + 0.7 * _synth._rng.random()
        lo = 140 + 80 * _synth._rng.random()
        f = lo * (1 + 0.35 * np.sin(np.pi * time(d) / d)) * (1 + 0.08 * np.sin(2 * np.pi * 13 * time(d)))
        g = formants(saw(f, d, 16), 340, 800, 1500, 6.0) * swell(d, 0.4, 1.4) * (0.15 + 0.2 * _synth._rng.random())
        i = n_of(t)
        out[i:i + len(g)] += g[: max(0, len(out) - i)]
        t += 0.8 + 1.4 * _synth._rng.random()
    return loopable(out, 1.0)


@sound("acid_fizz_loop", folder="Body")
def acid_fizz(v):
    """The acid close by (26.6): a fine fizz with bubbles breaking in it. Louder the nearer its surface is."""
    s = 5.0
    out = 0.12 * bandpass(noise(s + 0.5), 2500, 9000)
    for _ in range(420):
        d = 0.012 + 0.03 * _synth._rng.random()
        p = 700 + 2600 * _synth._rng.random()
        pop = sine(np.interp(time(d), [0, d], [p, p * 1.5]), d) * perc(d, d * 0.3) * (0.15 + 0.5 * _synth._rng.random() ** 2)
        i = n_of(_synth._rng.random() * (s + 0.4))
        out[i:i + len(pop)] += pop[: max(0, len(out) - i)]
    return loopable(out, 0.5)


@sound("gut_bed_loop", folder="Body")
def gut_bed(v):
    """The intestines' room tone (27.7): a soft, close hush with small bubbles moving along it, lighter than the stomach's."""
    s = 10.0
    slow = 0.75 + 0.25 * np.sin(2 * np.pi * time(s + 1) / 5.0)
    out = 0.1 * lowpass(brown(s + 1), 240, order=3) + 0.55 * bandpass(pink(s + 1), 180, 900) * slow
    t = 0.2
    while t < s:
        # A run of bubbles, each a little higher than the last.
        p = 260 + 220 * _synth._rng.random()
        for k in range(2 + int(4 * _synth._rng.random())):
            d = 0.06 + 0.05 * _synth._rng.random()
            pop = sine(np.interp(time(d), [0, d], [p, p * 1.6]), d) * perc(d, d * 0.35) * (0.12 + 0.12 * _synth._rng.random())
            i = n_of(t + k * 0.11)
            out[i:i + len(pop)] += pop[: max(0, len(out) - i)]
            p *= 1.12
        t += 0.9 + 1.5 * _synth._rng.random()
    return loopable(out, 1.0)


@sound("gut_squeeze_loop", folder="Body")
def gut_squeeze(v):
    """The gut's squeeze while it has hold of you (27.7): muscle creaking and wet walls sliding past."""
    s = 4.0
    n = s + 0.5
    creak = formants(saw(130 * (1 + 0.12 * np.sin(2 * np.pi * 0.5 * time(n))), n, 22), 280, 620, 1300, 5.0)
    creak *= 0.6 + 0.4 * np.sin(2 * np.pi * 7 * time(n))
    slide = bandpass(pink(n), 300, 1800) * (0.7 + 0.3 * np.sin(2 * np.pi * 1.5 * time(n)))
    return loopable(mix(highpass(creak, 120) * 0.6, slide * 0.7), 0.5)


@sound("liver_bed_loop", folder="Body")
def liver_bed(v):
    """The liver's room tone (28.6): a warm, low factory of a place. Slow blood, a soft hum, and work ticking over far off."""
    s = 10.0
    n = s + 1
    slow = 0.75 + 0.25 * np.sin(2 * np.pi * time(n) / 5.0)
    out = 0.14 * lowpass(brown(n), 200, order=3) + 0.4 * bandpass(pink(n), 140, 600) * slow
    for f, a in ((110.0, 0.07), (165.0, 0.045), (220.4, 0.03)):
        out += a * sine(np.full(n_of(n), f), n) * (0.8 + 0.2 * np.sin(2 * np.pi * time(n) / 2.5))
    t = 0.3
    while t < s:
        d = 0.09
        tock = sine(np.interp(time(d), [0, d], [420, 300]), d) * perc(d, 0.03) * (0.06 + 0.06 * _synth._rng.random())
        for k in range(2):
            i = n_of(t + k * 0.16)
            out[i:i + len(tock)] += tock[: max(0, len(out) - i)]
        t += 0.8 + 0.9 * _synth._rng.random()
    return loopable(out, 1.0)


@sound("detox_loop", folder="Body")
def detox(v):
    """The liver breaking you down (28.6): fine fizzing close round you, with a sour little whine under it."""
    s = 4.0
    n = s + 0.5
    fizz = highpass(noise(n), 2600) * (0.55 + 0.45 * np.clip(bandpass(pink(n), 6, 30) * 6, -1, 1))
    whine = sine(620 * (1 + 0.03 * np.sin(2 * np.pi * 6 * time(n))), n) * 0.12
    return loopable(mix(lowpass(fizz, 8000) * 0.5, whine), 0.5)


@sound("medicine_loop", folder="Body")
def medicine(v):
    """Medicine pouring through the liver (28.6): hard, dry beads clacking together, the only sound in here that isn't wet."""
    s = 4.0
    out = np.zeros(n_of(s + 0.5))
    t = 0.0
    while t < s + 0.4:
        f = 1500 + 1600 * _synth._rng.random()
        d = 0.05
        clack = (sine(np.full(n_of(d), f), d) + 0.6 * sine(np.full(n_of(d), f * 2.76), d)) * perc(d, 0.009) * (0.15 + 0.4 * _synth._rng.random())
        i = n_of(t)
        out[i:i + len(clack)] += clack[: max(0, len(out) - i)]
        t += 0.02 + 0.09 * _synth._rng.random()
    return loopable(out, 0.5)


@sound("kidney_bed_loop", folder="Body")
def kidney_bed(v):
    """The kidneys' room tone (29.6): water trickling through thin pipes, drips that ring, and a low even hum of pressure."""
    s = 9.0
    n = s + 1
    trickle = bandpass(pink(n), 900, 2600) * (0.5 + 0.5 * np.clip(bandpass(pink(n), 10, 24) * 6, -1, 1))
    out = 0.13 * lowpass(brown(n), 180, order=3) + 0.16 * trickle + 0.05 * sine(np.full(n_of(n), 98.0), n) + 0.03 * sine(np.full(n_of(n), 147.0), n)
    t = 0.2
    while t < s:
        f = [523, 587, 659, 784, 880][int(5 * _synth._rng.random())]
        drip = blip(f * 0.8, f * 1.25, 0.16, decay=0.035) * (0.05 + 0.09 * _synth._rng.random())
        for k in range(2):
            i = n_of(t + k * 0.21)
            out[i:i + len(drip)] += (drip * 0.4 ** k)[: max(0, len(out) - i)]
        t += 0.35 + 0.8 * _synth._rng.random()
    return loopable(out, 1.0)


@sound("brain_bed_loop", folder="Body")
def brain_bed(v):
    """The brain's room tone (30.6): a soft slow hum that swells and sinks like brain waves, and nerve cells crackling far off."""
    s = 6.0
    n = s + 0.8
    t = time(n)
    waves = 0.6 + 0.4 * np.sin(2 * np.pi * t / 3.0)
    out = 0.12 * lowpass(brown(n), 160, order=3) + (0.07 * sine(np.full(n_of(n), 110.0), n) + 0.045 * sine(np.full(n_of(n), 164.8), n)) * waves
    at_ = 0.1
    while at_ < s:
        # A little burst from one cell somewhere, dull because it's far away.
        gap, loud, f = 0.03 + 0.05 * _synth._rng.random(), 0.03 + 0.07 * _synth._rng.random(), 700 + 900 * _synth._rng.random()
        for k in range(1 + int(5 * _synth._rng.random())):
            x = blip(f * 1.5, f, 0.05, tri, decay=0.008) * loud
            i = n_of(at_ + k * gap)
            out[i:i + len(x)] += x[: max(0, len(out) - i)]
        at_ += 0.25 + 0.5 * _synth._rng.random()
    return loopable(out, 0.8)


@sound("signal_loop", folder="Body")
def signal_rush(v):
    """A signal going by, or you inside it (30.6): an electric rush with a buzz in it, leaping from gap to gap."""
    s = 3.25
    n = s + 0.3
    leap = 0.55 + 0.45 * np.sin(2 * np.pi * 4.0 * time(n)) ** 2
    buzz = lowpass(saw(np.full(n_of(n), 110.0), n, 20), 1500) * 0.35 * leap
    rush = bandpass(pink(n), 700, 3600) * 0.9 * leap
    ring = sine(np.full(n_of(n), 660.0), n) * 0.12 * leap
    return loopable(mix(buzz, rush, ring), 0.3)


@sound("flood_loop", folder="Body")
def flood(v):
    """The flood behind you (29.6): a big body of water rolling through a pipe, low and churning, with froth on top."""
    s = 4.0
    n = s + 0.5
    roll = 0.7 + 0.3 * np.sin(2 * np.pi * 1.5 * time(n))
    low = lowpass(brown(n), 260, order=2) * 1.1 * roll
    churn = bandpass(pink(n), 250, 1400) * (0.6 + 0.4 * np.clip(bandpass(pink(n), 10, 26) * 6, -1, 1)) * 0.9
    froth = bandpass(noise(n), 2500, 6500) * 0.1 * roll
    return loopable(mix(low, churn, froth), 0.5)


@sound("air_in_loop", folder="Body")
def air_in(v):
    """Air pouring in on the breath in: bright, rushing."""
    s = 4.0
    return loopable(bandpass(pink(s + 0.5), 350, 3200), 0.5)


@sound("air_out_loop", folder="Body")
def air_out(v):
    """Air going back out: darker and softer."""
    s = 4.0
    return loopable(bandpass(pink(s + 0.5), 140, 1100), 0.5)


@sound("rush_loop", folder="Body")
def rush(v):
    """Going fast (riding a blood cell, the fast lane, the cough): wind past you."""
    s = 4.0
    w = bandpass(noise(s + 0.5), 500, 6000) * (0.8 + 0.2 * np.sin(2 * np.pi * 1.5 * time(s + 0.5)))
    return loopable(w, 0.5)


@sound("squish", variants=4, folder="Body")
def squish(v):
    """A foot (or a belly) on the wet wall while crawling."""
    seed(860 + v)
    return squelch(0.11, 350 + 90 * v, 900 + 120 * v) * 0.8


# ---------------- Music (Phase 21.3): Resources/Audio/Music ----------------
# Instruments as note samples. Melodic ones are rendered every 4 semitones (name_<midi>.wav) and the game shifts
# the pitch to the notes in between; drums are one file each. The game plays them on the host's heartbeat.

def midi_hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def instrument(name, lo, hi, step=4):
    """Register one sample of `name` per `step` semitones from MIDI lo to hi."""
    def wrap(fn):
        for m in range(lo, hi + 1, step):
            SOUNDS[f"{name}_{m}"] = ((lambda v, m=m: fn(midi_hz(m))), 1, "Music")
        return fn
    return wrap


@instrument("kalimba", 60, 96)
def kalimba(f):
    """The lungs' lead: a rubbery kalimba with a soft knock."""
    return pluck(f, 1.0, 0.6, 0.3)


@instrument("marimba", 48, 84)
def marimba_note(f):
    """The bloodstream's lead: round wooden bars."""
    return room(marimba(f, 0.7), 0.3, 5000, 0.15, 0.2)


@instrument("bass", 28, 60)
def bass_note(f):
    """A round, slightly growly bass."""
    return lowpass(bass(f, 0.7, 0.35), 1200)


@instrument("pizz", 40, 76)
def pizz(f):
    """Tension: short plucked strings, a bit nasal."""
    s = 0.4
    x = lowpass(saw(f, s, 20), f * 5) * perc(s, 0.09, 0.003)
    return formants(x, 600, 1500, 2600, 3.0) * 0.6 + x * 0.4


@instrument("brass", 36, 60)
def brass(f):
    """The dust keeper's music: a fat, slightly sour brass stab."""
    s = 0.7
    x = saw(f * wobble(s, 5, 0.004), s, 24) + saw(f * 1.006, s, 24)
    x = sweep_lowpass(x, 400, 2200, 32) * env(s, 0.03, 0.25, 0.5, 0.15)
    return soft_clip(x, 1.4)


@sound("drum_kick", folder="Music")
def drum_kick(v):
    """A soft, round kick (lands on the heartbeat)."""
    return thump(55, 0.35, 1.0, 0.25)


@sound("drum_snap", folder="Music")
def drum_snap(v):
    """The backbeat: a wet finger-snap clap."""
    s = 0.25
    clap = mix(*[at(bandpass(noise(0.05), 900, 6000) * perc(0.05, 0.008), d) for d in (0, 0.008, 0.017)])
    tail = bandpass(noise(s), 1200, 5000) * perc(s, 0.05) * 0.5
    return mix(clap, at(tail, 0.02), bubble(700, 0.08, 1.8) * 0.3)


@sound("drum_shaker", folder="Music")
def drum_shaker(v):
    return shaker(0.09, 7000)


@sound("drum_bubble", folder="Music")
def drum_bubble(v):
    """A pitched bubble pop for the lungs' groove."""
    return bubble(520, 0.12, 2.0)


@sound("drum_tom_low", folder="Music")
def drum_tom_low(v):
    return thump(90, 0.4, 0.6, 0.3)


@sound("drum_tom_high", folder="Music")
def drum_tom_high(v):
    return thump(140, 0.3, 0.6, 0.3)


@sound("drum_hat", folder="Music")
def drum_hat(v):
    return highpass(noise(0.05), 7000) * perc(0.05, 0.012)


# ---------------- Immune cells' own sounds (Phase 21.4): Resources/Audio/Immune ----------------
# Each kind has a loop that plays while it's near (louder as it comes, from its side) and its own "hm?" and "!".

@sound("macrophage_loop", folder="Immune")
def macrophage_loop(v):
    """The macrophage: a big, slow, gurgling belly, wobbling as it oozes."""
    s = 6.0
    gurgle = bubbles(40, s + 0.5, 120, 420, 0.16) * 0.8
    belly = lowpass(brown(s + 0.5), 220) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.7 * time(s + 0.5)))
    return loopable(mix(gurgle, belly * 0.6), 0.5)


@sound("neutrophil_loop", folder="Immune")
def neutrophil_loop(v):
    """The neutrophil: nervous ticking in little bursts, like something twitchy and insect-quick."""
    s = 4.0
    out = np.zeros(n_of(s + 0.5))
    t = 0.0
    while t < s:
        burst = 3 + int(_synth._rng.random() * 5)
        for k in range(burst):
            tick = bandpass(noise(0.012), 2500, 7000) * perc(0.012, 0.002) * (0.6 + 0.4 * _synth._rng.random())
            i = n_of(t + k * 0.045)
            out[i:i + len(tick)] += tick[: max(0, len(out) - i)]
        t += burst * 0.045 + 0.2 + _synth._rng.random() * 0.5
    return loopable(out + lowpass(noise(s + 0.5), 300) * 0.05, 0.5)


@sound("tcell_loop", folder="Immune")
def tcell_loop(v):
    """The T cell: a calm, watchful hum that beats slowly against itself."""
    s = 6.0
    hum = sine(220, s + 0.5) + sine(221.5, s + 0.5) + 0.3 * sine(440.7, s + 0.5) + 0.15 * sine(662, s + 0.5)
    air = bandpass(pink(s + 0.5), 1500, 5000) * 0.05
    return loopable(hum * 0.4 + air, 0.5)


@sound("dustkeeper_loop", folder="Immune")
def dustkeeper_loop(v):
    """The dust keeper: a deep rumble and slow, wheezing breaths."""
    s = 8.0
    rumble = lowpass(brown(s + 1), 120, order=3)
    breaths = bandpass(pink(s + 1), 200, 1400) * np.clip(np.sin(2 * np.pi * time(s + 1) / 4.0), 0, 1) ** 2 * 0.6
    return loopable(mix(rumble, breaths), 1.0)


@sound("pacekeeper_loop", folder="Immune")
def pacekeeper_loop(v):
    """The Pacekeeper: a low growl with the buzz of live wiring in it, crackling now and then. No pulse of its own:
    the heartbeat it sets is its rhythm, and a second one would only blur it."""
    s = 8.0
    # Kept above the heartbeat (which lives under 150 Hz): you have to hear the lub through it, and small speakers have
    # to be able to play it.
    wobble = 1 + 0.012 * np.sin(2 * np.pi * 0.37 * time(s + 1))
    growl = bandpass(saw(110 * wobble, s + 1, 18), 210, 900) * 0.6
    hum = (sine(330, s + 1) + 0.7 * sine(331.6, s + 1) + 0.35 * sine(662, s + 1)) * 0.16
    out = mix(growl * (0.75 + 0.25 * np.sin(2 * np.pi * 0.25 * time(s + 1))), hum)
    t = 0.3
    while t < s:
        spark = bandpass(noise(0.05), 1800, 6500) * perc(0.05, 0.012) * (0.5 + 0.7 * _synth._rng.random())
        i = n_of(t)
        out[i:i + len(spark)] += spark[: max(0, len(out) - i)]
        t += 0.12 if _synth._rng.random() < 0.4 else 0.5 + _synth._rng.random() * 0.9
    return loopable(out, 1.0)


@sound("gardener_loop", folder="Immune")
def gardener_loop(v):
    """The Gardener (27.7): a low, tidy hum to itself while it works, two notes and back, with its grains rattling."""
    s = 8.0
    out = np.zeros(n_of(s + 1))
    # D minor: the boss's key.
    for k, f in enumerate((146.8, 174.6, 146.8, 220.0, 146.8, 174.6, 130.8, 146.8, 146.8)):
        d = 0.92
        bend = f * (1 + 0.012 * np.sin(2 * np.pi * 5.5 * time(d)))
        hum = formants(saw(bend, d, 24), 330, 820, 1900, 5.0) * swell(d, 0.25, 1.1)
        i = n_of(k * 1.0)
        out[i:i + len(hum)] += (0.8 * hum)[: max(0, len(out) - i)]
    t = 0.1
    while t < s:
        tick = bandpass(noise(0.03), 1400, 5000) * perc(0.03, 0.008) * (0.25 + 0.35 * _synth._rng.random())
        for k in range(3):
            i = n_of(t + k * 0.045)
            out[i:i + len(tick)] += tick[: max(0, len(out) - i)]
        t += 0.35 + 0.5 * _synth._rng.random()
    return loopable(out, 1.0)


@sound("inspector_loop", folder="Immune")
def inspector_loop(v):
    """The Inspector (28.6): sniff, sniff, sniff, then a long doubtful "hmm" that goes down, or up when it isn't sure."""
    s = 8.0
    out = np.zeros(n_of(s + 1))

    def add(x, at):
        i = n_of(at)
        out[i:i + len(x)] += x[: max(0, len(out) - i)]

    for k in range(3):
        for j in range(3 if k != 1 else 2):
            d = 0.17
            add(bandpass(noise(d), 700, 2600) * swell(d, 0.5, 1.4) * (0.3 + 0.06 * j), k * 3.0 + j * 0.24)
        d = 1.25
        a, b = ((146.8, 110.0), (130.8, 174.6), (146.8, 116.5))[k]
        f = np.interp(time(d), [0, 0.3, d], [a, a * 1.02, b]) * (1 + 0.008 * np.sin(2 * np.pi * 5 * time(d)))
        add(lowpass(formants(saw(f, d, 24), 260, 700, 1700, 5.0), 1500) * swell(d, 0.25, 1.2) * 0.95, k * 3.0 + 0.95)
    return loopable(out, 1.0)


@sound("sifter_loop", folder="Immune")
def sifter_loop(v):
    """The Sifter (29.6): shakes its sieve, shff-shff-shff, beads rattling round in it, then a satisfied little "mm-hm"."""
    s = 6.0
    out = np.zeros(n_of(s + 0.8))

    def add(x, at):
        i = n_of(at)
        out[i:i + len(x)] += x[: max(0, len(out) - i)]

    for k in range(2):
        for j in range(5 if k == 0 else 4):
            t = k * 3.0 + j * 0.27
            add(bandpass(noise(0.2), 1500, 5200) * swell(0.2, 0.35, 1.6) * (0.3 if j % 2 == 0 else 0.22), t)
            for _ in range(5):
                d = 0.05
                f = 900 + 1300 * _synth._rng.random()
                add(sine(np.full(n_of(d), f), d) * perc(d, 0.01) * (0.06 + 0.1 * _synth._rng.random()), t + 0.2 * _synth._rng.random())
        for f0, f1, d, at_ in ((155.6, 146.8, 0.28, 1.65), (146.8, 196.0 if k == 0 else 123.5, 0.6, 1.98)):
            f = np.interp(time(d), [0, d], [f0, f1]) * (1 + 0.006 * np.sin(2 * np.pi * 5 * time(d)))
            add(lowpass(formants(saw(f, d, 24), 280, 850, 2100, 5.0), 1700) * swell(d, 0.3, 1.1) * 0.95, k * 3.0 + at_)
    return loopable(out, 0.8)


@sound("pruner_loop", folder="Immune")
def pruner_loop(v):
    """The Pruner (30.6): its shears go snip-snip, snip, while it mutters to itself in a fussy, pinched little voice."""
    s = 5.0
    out = np.zeros(n_of(s + 0.6))

    def add(x, at):
        i = n_of(at)
        out[i:i + len(x)] += x[: max(0, len(out) - i)]

    for t, loud in ((0.1, 1.0), (0.38, 0.8), (1.05, 0.9), (2.6, 1.0), (2.85, 0.8), (3.1, 0.8)):
        add(bandpass(noise(0.09), 2600, 7000) * swell(0.09, 0.8, 1.6) * 0.3 * loud, t)
        add((highpass(noise(0.03), 1600) * perc(0.03, 0.005) * 0.7 + 0.0) * loud, t + 0.08)
        add(sum(sine(np.full(n_of(0.1), f), 0.1) * a for f, a in ((1730, 0.2), (2610, 0.12))) * perc(0.1, 0.022) * loud, t + 0.08)
    for t, d, f0, f1, vowel in ((1.4, 0.16, 185, 208, (400, 1700)), (1.6, 0.14, 208, 185, (300, 2100)), (1.78, 0.34, 220, 165, (550, 1400)),
                                (3.5, 0.15, 196, 220, (400, 1700)), (3.7, 0.13, 220, 208, (300, 2100)), (3.88, 0.14, 185, 196, (500, 1500)), (4.08, 0.45, 233, 156, (600, 1200))):
        f = np.interp(time(d), [0, d], [f0, f1]) * (1 + 0.012 * np.sin(2 * np.pi * 7 * time(d)))
        add(lowpass(formants(saw(f, d, 24), vowel[0], vowel[1], 2700, 6.0), 3000) * swell(d, 0.3, 1.0) * 0.9, t)
    return loopable(out, 0.6)


@sound("grumbler_loop", folder="Immune")
def grumbler_loop(v):
    """The Grumbler: a huge empty belly. Slow rolling growls that rise and tail off, with bubbles coming up through them."""
    s = 9.0
    out = np.zeros(n_of(s + 1))
    t = 0.2
    while t < s:
        d = 1.3 + _synth._rng.random() * 1.1
        lo = 95 + _synth._rng.random() * 25
        f = np.interp(time(d), [0, d * 0.45, d], [lo, lo * 1.5, lo * 0.85])
        f = f * (1 + 0.06 * np.sin(2 * np.pi * 9 * time(d)))
        roll = formants(saw(f, d, 24), 320, 760, 1700, 5.0) * env(d, 0.35, 0.5, 0.75, 0.45)
        i = n_of(t)
        out[i:i + len(roll)] += (0.8 * roll)[: max(0, len(out) - i)]
        t += d * 0.8 + _synth._rng.random() * 0.7
    t = 0.1
    while t < s:
        d = 0.07 + _synth._rng.random() * 0.06
        p = 260 + _synth._rng.random() * 420
        pop = sine(np.interp(time(d), [0, d], [p, p * 1.9]), d) * perc(d, d * 0.35) * (0.12 + 0.2 * _synth._rng.random())
        i = n_of(t)
        out[i:i + len(pop)] += pop[: max(0, len(out) - i)]
        t += 0.1 + _synth._rng.random() * 0.45
    return loopable(out, 1.0)


@sound("macrophage_notice", folder="Sfx")
def macrophage_notice(v):
    """The macrophage's "hm?": a low, wet, rising grumble."""
    s = 0.5
    f = glide(90, 140, s, 3.0)
    voice = formants(saw(f, s, 24), 350, 800, 2200, 6.0) * env(s, 0.04, 0.4, 0.8, 0.1)
    return mix(lowpass(voice, 1800), bubble(260, 0.15, 1.5) * 0.4)


@sound("neutrophil_notice", folder="Sfx")
def neutrophil_notice(v):
    """The neutrophil's "hm?": a quick chitter going up."""
    s = 0.3
    out = np.zeros(n_of(s))
    for k in range(5):
        c = bandpass(noise(0.015), 2000 + 500 * k, 6000 + 500 * k) * perc(0.015, 0.003)
        i = n_of(k * 0.045)
        out[i:i + len(c)] += c[: len(out) - i]
    return out + sine(glide(900, 1500, s), s) * perc(s, 0.08) * 0.3


@sound("t_cell_notice", folder="Sfx")
def tcell_notice(v):
    """The T cell's "hm?": its hum bending up a fourth, like a raised eyebrow."""
    s = 0.6
    f = glide(220, 294, s, 2.0)
    return (sine(f, s) + 0.3 * sine(f * 2, s)) * env(s, 0.05, 0.3, 0.7, 0.15) * 0.8


# ---------------- The outside world (Phase 21.5): Resources/Audio/Host ----------------
# The host is heard through their own flesh: never words, only the shape of speech, muffled. The game strings these
# syllables together to the rhythm of each subtitle line and bends their pitch for questions and sighs.

VOWELS = [(730, 1090), (530, 1840), (270, 2290), (570, 840), (300, 870), (660, 1700), (440, 1020), (390, 2000)]


@sound("host_syl", variants=8, folder="Host")
def host_syl(v):
    """One muffled syllable of the host's voice (a different vowel per variant)."""
    seed(900 + v)
    f1, f2 = VOWELS[v - 1]
    s = 0.2
    pitch = 125 * (1 + 0.06 * np.sin(np.pi * np.linspace(0, 1, n_of(s))))
    buzz = saw(pitch, s, 30) + 0.05 * noise(s)
    vowel = formants(buzz, f1, f2, 2600, 5.0)
    shape = env(s, 0.025, 0.12, 0.6, 0.06)
    return through_flesh(vowel * shape, 650, 0.3)


@sound("phone_buzz", folder="Host")
def phone_buzz(v):
    """The host's phone buzzing on the desk, twice."""
    one = square(180, 0.4, 6) * (0.6 + 0.4 * square(30, 0.4, 3)) * env(0.4, 0.01, 1, 1, 0.02)
    rattle = bandpass(noise(0.4), 800, 3000) * 0.2 * env(0.4, 0.01, 1, 1, 0.02)
    b = mix(one, rattle)
    return through_flesh(mix(b, at(b, 0.6)), 900, 0.2)


@sound("coffee_machine", folder="Host")
def coffee_machine(v):
    """A coffee machine: a pump's hum, gurgles and a hiss of steam."""
    s = 3.2
    pump = (square(100, s, 8) * 0.25 + sine(50, s) * 0.3) * env(s, 0.1, 1, 1, 0.3)
    gurgle = bubbles(50, s, 200, 900, 0.1) * 0.5
    hiss = highpass(noise(s), 2500) * swell(s, 0.8, 2.0) * 0.4
    return through_flesh(mix(pump, gurgle, hiss), 1100, 0.25)


@sound("sip", folder="Host")
def sip(v):
    """A slurp of coffee, then a contented "ahh"."""
    slurp = squelch(0.35, 400, 1400) * 0.7
    ahh = formants(saw(glide(150, 110, 0.6), 0.6, 24), 730, 1090, 2500, 5.0) * env(0.6, 0.05, 0.4, 0.5, 0.2) * 0.6
    return through_flesh(mix(slurp, at(ahh, 0.45)), 800, 0.35)


@sound("footsteps", folder="Host")
def footsteps(v):
    """The host walking across the room: heavy and slow, as felt from inside."""
    out = np.zeros(n_of(3.0))
    for k in range(6):
        step = thump(70 + 8 * (k % 2), 0.3, 0.5, 0.3)
        i = n_of(0.15 + k * 0.48)
        out[i:i + len(step)] += step[: len(out) - i] * (0.6 + 0.4 * np.sin(np.pi * (k + 0.5) / 6))
    return through_flesh(out, 500, 0.5)


@sound("door", folder="Host")
def door(v):
    """A door shutting somewhere in the host's house."""
    knock = thump(85, 0.5, 0.4, 0.5)
    latch = bandpass(noise(0.05), 1500, 5000) * perc(0.05, 0.01) * 0.5
    return through_flesh(mix(knock, at(latch, 0.04)), 700, 0.5)


@sound("tv", folder="Host")
def tv(v):
    """The telly on in the next room: a jingle and voices, very muffled."""
    s = 5.0
    notes = ["E5", "G5", "C6", "G5", "A5", "G5", "E5", "D5"]
    jingle = mix(*[at(marimba(hz(n), 0.4) * 0.6, i * 0.25) for i, n in enumerate(notes)])
    voices = np.zeros(n_of(s))
    t = 2.2
    while t < s - 0.3:
        f1, f2 = VOWELS[int(_synth._rng.random() * len(VOWELS))]
        syl = formants(saw(180 + 40 * _synth._rng.random(), 0.15, 24), f1, f2, 2600, 5.0) * env(0.15, 0.02, 0.1, 0.5, 0.04)
        i = n_of(t)
        voices[i:i + len(syl)] += syl[: len(voices) - i] * 0.5
        t += 0.17 + (0.4 if _synth._rng.random() < 0.15 else 0)
    return through_flesh(mix(jingle, voices), 600, 0.2)


@sound("yawn", folder="Host")
def yawn(v):
    """A long, rising-then-falling yawn."""
    s = 1.6
    f = 110 * (1 + 0.5 * np.sin(np.pi * np.linspace(0, 1, n_of(s))) ** 2)
    x = formants(saw(f, s, 24) + 0.2 * noise(s), 700, 1100, 2500, 4.0) * swell(s, 0.4, 1.2)
    return through_flesh(x, 700, 0.35)


def main(only):
    made = 0
    for name, (fn, variants, folder) in SOUNDS.items():
        if only and not any(name.startswith(o) for o in only):
            continue
        out = os.path.join(AUDIO, folder)
        os.makedirs(out, exist_ok=True)
        for v in range(1, variants + 1):
            seed(zlib.crc32(name.encode()) % 100000 + v)
            x = fn(v)
            file = f"{name}_{v}.wav" if variants > 1 else f"{name}.wav"
            # The body, the immune cells and the host are muffled: nothing in them above 11 kHz, so they're stored at
            # half the rate, which halves their share of the download (Phase 21.6). A loop is wrapped round itself
            # while it's resampled, so its ends still meet.
            rate = RATE
            if folder in HALF_RATE or name.split("_")[0] in HALF_RATE_INSTRUMENTS:
                pad = 512
                if name.endswith("_loop"):
                    x = signal.resample_poly(np.concatenate([x[-pad:], x, x[:pad]]), 1, 2)[pad // 2:-(pad // 2)]
                else:
                    x = signal.resample_poly(x, 1, 2)
                rate = RATE // 2
            # Loops keep their exact length and ends (they're made seamless); one-shots get a clean fade.
            if name.endswith("_loop"):
                wavfile.write(os.path.join(out, file), rate, (np.clip(normalise(x, 0.9), -1, 1) * 32767).astype(np.int16))
            else:
                write(os.path.join(out, file), x, 0.9, rate)
            made += 1
    print(f"{made} sounds written to {AUDIO}")
    listening_page()


def listening_page():
    """docs/audio/listen.html: every sound with a play button and the line saying what it's for."""
    rows = []
    for name, (fn, variants, folder) in SOUNDS.items():
        files = [f"{name}_{v}.wav" for v in range(1, variants + 1)] if variants > 1 else [f"{name}.wav"]
        doc = (fn.__doc__ or "").strip().replace("&", "&amp;").replace("<", "&lt;")
        players = "".join(
            f'<button type="button" data-src="../../Assets/_Project/Resources/Audio/{folder}/{f}">{f[:-4]}</button>' for f in files)
        rows.append(f"<tr><td>{folder}</td><td>{players}</td><td>{doc}</td></tr>")
    html = """<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><title>Lysogenic sounds</title>
<style>
body{font:16px/1.5 system-ui,sans-serif;margin:2rem auto;max-width:72rem;padding:0 1rem;color:#24122e;background:#f7f8fb}
h1{font-size:1.6rem;margin:0 0 .25rem}p{margin:0 0 1.5rem;color:#5a4a63}
table{border-collapse:collapse;width:100%}td{padding:.45rem .6rem;border-bottom:1px solid #e3e6ee;vertical-align:top}
td:first-child{color:#8a7d92;width:4rem}
button{font:inherit;font-size:.85rem;margin:0 .3rem .3rem 0;padding:.2rem .6rem;border:2px solid #24122e;border-radius:.5rem;background:#fff;cursor:pointer}
button:hover{background:#e8eef7}button:focus-visible{outline:3px solid #3fe0b5;outline-offset:2px}button.on{background:#3fe0b5}
</style></head><body>
<h1>Lysogenic: every sound</h1>
<p>Made by <code>docs/audio/make_sounds.py</code>. Open this page from the repo folder and press a name to hear it. Loops end in <code>_loop</code>.</p>
<table>""" + "\n".join(rows) + """</table>
<script>
let a=null,btn=null;
document.addEventListener("click",e=>{const b=e.target.closest("button[data-src]");if(!b)return;
if(a){a.pause();btn&&btn.classList.remove("on")}
a=new Audio(b.dataset.src);btn=b;b.classList.add("on");a.loop=b.dataset.src.includes("_loop");
a.onended=()=>b.classList.remove("on");a.play()});
</script></body></html>
"""
    open(os.path.join(os.path.dirname(__file__), "listen.html"), "w", encoding="utf-8").write(html)


if __name__ == "__main__":
    main(sys.argv[1:])
