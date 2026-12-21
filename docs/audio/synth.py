"""
Lysogenic's sound kit: the building blocks every game sound is made from (Phase 21).

Everything is synthesised here, so the game needs no recorded or licensed audio. The look of the game is soft,
squishy and toon, seen from inside a body; the sound follows it: rubbery plucks, wet pops, round thumps, and anything
from outside the body heard through flesh (low-passed, with a short boomy room).

All functions work on numpy float arrays at RATE samples a second, mono, roughly -1..1.
"""
import numpy as np
from scipy import signal
from scipy.io import wavfile

RATE = 44100
_rng = np.random.default_rng(20261221)


def seed(n):
    """Make the noise repeatable per sound, so re-running the script gives the same files."""
    global _rng
    _rng = np.random.default_rng(n)


def n_of(seconds):
    return max(1, int(round(seconds * RATE)))


def time(seconds):
    return np.arange(n_of(seconds)) / RATE


# ---- Oscillators ----

def phase_of(freq, seconds):
    """Integrated phase for a frequency that may change over time (a number or an array of n samples)."""
    n = n_of(seconds)
    f = np.broadcast_to(np.asarray(freq, dtype=float), (n,))
    return 2 * np.pi * np.cumsum(f) / RATE


def sine(freq, seconds, phase=0.0):
    return np.sin(phase_of(freq, seconds) + phase)


def tri(freq, seconds):
    p = phase_of(freq, seconds) / (2 * np.pi)
    return 4 * np.abs(p - np.floor(p + 0.5)) - 1


def saw(freq, seconds, harmonics=24):
    """Band-limited enough: a sum of harmonics, each fading out before it would alias."""
    ph = phase_of(freq, seconds)
    f = np.broadcast_to(np.asarray(freq, dtype=float), ph.shape)
    out = np.zeros_like(ph)
    for k in range(1, harmonics + 1):
        keep = np.clip((RATE * 0.45 - k * f) / (RATE * 0.05), 0, 1)
        out += keep * np.sin(k * ph) / k
    return out * 0.6


def square(freq, seconds, harmonics=15):
    ph = phase_of(freq, seconds)
    f = np.broadcast_to(np.asarray(freq, dtype=float), ph.shape)
    out = np.zeros_like(ph)
    for k in range(1, 2 * harmonics, 2):
        keep = np.clip((RATE * 0.45 - k * f) / (RATE * 0.05), 0, 1)
        out += keep * np.sin(k * ph) / k
    return out * 0.8


def noise(seconds):
    return _rng.uniform(-1, 1, n_of(seconds))


def pink(seconds):
    """Softer noise (-3 dB an octave): Paul Kellet's filter."""
    w = noise(seconds)
    b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
    a = [1, -2.494956002, 2.017265875, -0.522189400]
    return normalise(signal.lfilter(b, a, w))


def brown(seconds):
    """Deep rumbling noise."""
    w = noise(seconds)
    return normalise(signal.lfilter([1], [1, -0.995], w))


def glide(a, b, seconds, curve=1.0):
    """A frequency moving from a to b (curve > 1 lingers at a, < 1 rushes away from it). Exponential in pitch."""
    t = np.linspace(0, 1, n_of(seconds)) ** curve
    return a * (b / a) ** t


def wobble(seconds, rate, depth):
    """A multiplier for pitch: 1 +- depth, rate times a second."""
    return 1 + depth * np.sin(2 * np.pi * rate * time(seconds))


# ---- Envelopes ----

def env(seconds, attack=0.005, decay=0.1, sustain=0.0, release=0.05, hold=0.0):
    """Attack, hold, decay to sustain, then release in the last `release` seconds."""
    t = time(seconds)
    a = max(attack, 1e-4)
    after = np.clip(t - a - hold, 0, None)
    falling = sustain + (1 - sustain) * np.exp(-after / max(decay, 1e-4))
    e = np.where(t < a, t / a, falling)
    tail = np.clip((seconds - t) / max(release, 1e-4), 0, 1)
    return e * tail


def perc(seconds, decay, attack=0.002):
    """A struck thing: fast in, exponential out."""
    t = time(seconds)
    return np.clip(t / attack, 0, 1) * np.exp(-t / decay)


def swell(seconds, peak=0.5, power=2.0):
    """Rises to its loudest at `peak` (share of the length), then dies."""
    t = np.linspace(0, 1, n_of(seconds))
    up = (t / peak) ** power
    down = ((1 - t) / (1 - peak)) ** power
    return np.where(t < peak, up, down)


def fade(x, inn=0.003, out=0.01):
    x = x.copy()
    a, b = n_of(inn), n_of(out)
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


# ---- Filters ----

def lowpass(x, hz, order=2):
    sos = signal.butter(order, min(hz, RATE * 0.45), "low", fs=RATE, output="sos")
    return signal.sosfilt(sos, x)


def highpass(x, hz, order=2):
    sos = signal.butter(order, max(hz, 10), "high", fs=RATE, output="sos")
    return signal.sosfilt(sos, x)


def bandpass(x, lo, hi, order=2):
    sos = signal.butter(order, [max(lo, 10), min(hi, RATE * 0.45)], "band", fs=RATE, output="sos")
    return signal.sosfilt(sos, x)


def peak(x, hz, q=4.0, gain=1.0):
    """Add a resonance at hz (a body's formant)."""
    b, a = signal.iirpeak(hz, q, fs=RATE)
    return x + gain * signal.lfilter(b, a, x)


def sweep_lowpass(x, start_hz, end_hz, blocks=64):
    """A low-pass whose cutoff moves (in pitch) across the sound, in short blocks that carry their state."""
    out = np.zeros_like(x)
    edges = np.linspace(0, len(x), blocks + 1).astype(int)
    zi = None
    for i in range(blocks):
        f = start_hz * (end_hz / start_hz) ** (i / max(1, blocks - 1))
        sos = signal.butter(2, min(f, RATE * 0.45), "low", fs=RATE, output="sos")
        if zi is None:
            zi = signal.sosfilt_zi(sos) * 0
        seg, zi = signal.sosfilt(sos, x[edges[i]:edges[i + 1]], zi=zi)
        out[edges[i]:edges[i + 1]] = seg
    return out


def formants(x, f1, f2, f3=2500, q=6.0):
    """Shape a buzz into a vowel."""
    y = np.zeros_like(x)
    for f, g in ((f1, 1.0), (f2, 0.6), (f3, 0.25)):
        b, a = signal.iirpeak(f, q, fs=RATE)
        y += g * signal.lfilter(b, a, x)
    return y


# ---- Space and colour ----

def room(x, size=0.3, damp=3000, mix=0.25, seconds_tail=0.6):
    """A small wet room: a handful of comb filters into allpasses (Schroeder), low-passed."""
    x = np.concatenate([x, np.zeros(n_of(seconds_tail))])
    wet = np.zeros_like(x)
    for d in (0.0297, 0.0371, 0.0411, 0.0437):
        delay = int(d * RATE * (0.6 + size))
        g = 0.72 + 0.2 * size
        a = np.zeros(delay + 1)
        a[0], a[-1] = 1, -g
        wet += signal.lfilter([1], a, x)
    for d, g in ((0.005, 0.7), (0.0017, 0.7)):
        delay = int(d * RATE)
        b = np.zeros(delay + 1)
        a = np.zeros(delay + 1)
        b[0], b[-1] = -g, 1
        a[0], a[-1] = 1, -g
        wet = signal.lfilter(b, a, wet)
    wet = lowpass(wet, damp) * 0.25
    return x * (1 - mix) + wet * mix


def through_flesh(x, hz=700, boom=0.35):
    """How the outside sounds from in here: dull, with a low body resonance."""
    y = lowpass(x, hz, order=4)
    y = peak(y, 140, q=1.5, gain=boom)
    return room(y, size=0.5, damp=900, mix=0.35, seconds_tail=0.4)


def soft_clip(x, drive=1.5):
    return np.tanh(x * drive) / np.tanh(drive)


def normalise(x, to=0.9):
    m = np.max(np.abs(x)) if len(x) else 0
    return x * (to / m) if m > 1e-9 else x


def mix(*parts):
    """Add sounds that start together; the shorter ones are padded."""
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def at(x, seconds, total=None):
    """Delay x by `seconds` (for laying sounds out in time)."""
    pad = np.zeros(n_of(seconds)) if seconds > 0 else np.zeros(0)
    y = np.concatenate([pad, x])
    if total is not None:
        y = np.pad(y, (0, max(0, n_of(total) - len(y))))[:n_of(total)]
    return y


def loopable(x, cross=0.25):
    """Make a sound loop without a click: fold its last `cross` seconds over its start."""
    c = n_of(cross)
    head, body, tail = x[:c], x[c:-c] if c else x, x[-c:]
    w = np.linspace(0, 1, c)
    joined = tail * (1 - w) + head * w
    return np.concatenate([joined, body])


# ---- Instruments ----

def pluck(freq, seconds=0.6, bright=0.5, body=0.4):
    """A rubbery kalimba-ish pluck: a sine with a quick upper partial and a tiny knock."""
    t = time(seconds)
    f = freq * (1 + 0.012 * np.exp(-t / 0.01))
    tone = sine(f, seconds) + bright * 0.35 * sine(f * 3.01, seconds) * np.exp(-t / 0.05) \
        + body * 0.25 * sine(f * 0.5, seconds) * np.exp(-t / 0.15)
    knock = lowpass(noise(seconds), 2500) * np.exp(-t / 0.004) * 0.3
    return fade((tone * perc(seconds, seconds * 0.35) + knock) * 0.7, 0.0005, 0.015)


def marimba(freq, seconds=0.5):
    t = time(seconds)
    tone = sine(freq, seconds) + 0.3 * sine(freq * 4, seconds) * np.exp(-t / 0.03) + 0.12 * sine(freq * 10, seconds) * np.exp(-t / 0.008)
    return fade(tone * perc(seconds, 0.16), 0.0005, 0.015)


def bell(freq, seconds=1.2):
    t = time(seconds)
    parts = [(1, 1, 0.9), (2.76, 0.4, 0.4), (5.4, 0.2, 0.2), (8.9, 0.08, 0.1)]
    # Each partial has died away (to about 3%) by the end, so a bell never stops mid-ring.
    return fade(sum(g * sine(freq * r, seconds) * np.exp(-t / (seconds * d * 0.3)) for r, g, d in parts) * np.clip(t / 0.002, 0, 1) * 0.6, 0.0005, 0.015)


def bass(freq, seconds=0.4, growl=0.3):
    t = time(seconds)
    s = sine(freq, seconds) + growl * lowpass(saw(freq, seconds, 8), freq * 4)
    return fade(s * env(seconds, 0.006, seconds * 0.5, 0.4, 0.05), 0.0005, 0.015)


def pad(freqs, seconds, bright=900, attack=0.6, release=0.8):
    """A soft chord of slightly detuned saws, low-passed."""
    s = sum(saw(f * d, seconds, 10) for f in freqs for d in (0.997, 1.003))
    s = lowpass(s, bright, order=2)
    return normalise(s, 0.5) * env(seconds, attack, 1.0, 1.0, release)


def thump(freq=55, seconds=0.25, drop=0.6, click=0.2):
    """A round low hit: pitch falls fast. Kick drums and heartbeats are made of this."""
    t = time(seconds)
    f = freq * (1 + drop * np.exp(-t / 0.02)) * 1.0
    s = sine(f, seconds) * perc(seconds, seconds * 0.3, 0.003)
    s += 0.35 * sine(f * 2, seconds) * perc(seconds, seconds * 0.12, 0.003)
    s += click * lowpass(noise(seconds), 3000) * np.exp(-t / 0.003)
    return fade(s, 0.0005, 0.015)


def shaker(seconds=0.12, tone=6000):
    return bandpass(noise(seconds), tone * 0.6, min(tone * 1.6, 18000)) * perc(seconds, seconds * 0.25, 0.004)


def snare(seconds=0.25):
    t = time(seconds)
    return mix(0.6 * sine(glide(240, 170, seconds), seconds) * perc(seconds, 0.04),
               bandpass(noise(seconds), 1200, 9000) * perc(seconds, 0.07))


def blip(f0, f1, seconds, shape=sine, decay=None):
    s = shape(glide(f0, f1, seconds), seconds)
    return fade(s * (perc(seconds, decay) if decay else env(seconds, 0.004, seconds * 0.6, 0, seconds * 0.3)), 0.0005, 0.015)


def bubble(freq=600, seconds=0.12, rise=2.2):
    """One bubble: a sine whose pitch flicks up as it closes (Minnaert's resonance, sped up)."""
    t = time(seconds)
    f = freq * (1 + (rise - 1) * (t / seconds) ** 1.5)
    return fade(sine(f, seconds) * perc(seconds, seconds * 0.35, 0.002), 0.0005, 0.015)


def bubbles(count, seconds, lo=300, hi=1400, size=0.08):
    out = np.zeros(n_of(seconds))
    for _ in range(count):
        f = lo * (hi / lo) ** _rng.random()
        b = bubble(f, size * (0.6 + 0.8 * _rng.random()))
        start = int(_rng.random() * max(1, len(out) - len(b)))
        out[start:start + len(b)] += b * (0.4 + 0.6 * _rng.random())
    return out


def squelch(seconds=0.3, lo=200, hi=900):
    """Something wet and soft being squeezed: filtered noise through a moving resonance."""
    t = time(seconds)
    x = noise(seconds)
    f = glide(lo, hi, seconds, 0.7)
    out = np.zeros_like(x)
    edges = np.linspace(0, len(x), 33).astype(int)
    for i in range(32):
        seg = x[edges[i]:edges[i + 1]]
        b, a = signal.iirpeak(f[edges[i]], 3.0, fs=RATE)
        out[edges[i]:edges[i + 1]] = signal.lfilter(b, a, seg)
    return out * swell(seconds, 0.3, 1.2)


# ---- Notes ----

def hz(note):
    """'A4' -> 440. Sharps as 'C#4'."""
    names = {"C": -9, "D": -7, "E": -5, "F": -4, "G": -2, "A": 0, "B": 2}
    base = names[note[0]]
    rest = note[1:]
    if rest.startswith("#"):
        base += 1
        rest = rest[1:]
    elif rest.startswith("b"):
        base -= 1
        rest = rest[1:]
    return 440.0 * 2 ** ((base + 12 * (int(rest) - 4)) / 12)


def write(path, x, gain=0.9, rate=RATE):
    """Write a 16-bit mono WAV, normalised to `gain`, with a click-free start and end."""
    x = fade(np.nan_to_num(x), 0.001 * rate / RATE, 0.03 * rate / RATE)
    x = normalise(x, gain)
    wavfile.write(path, rate, (np.clip(x, -1, 1) * 32767).astype(np.int16))
