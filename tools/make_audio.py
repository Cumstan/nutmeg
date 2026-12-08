"""Synthesises every sound of the game: music-box loops and wooden / crunchy effects.

    python tools/make_audio.py

Writes Krakatuk/Assets/Resources/Audio/<name>.wav (mono, 22 050 Hz, 16 bit).
All melodies are original; nothing is sampled, so there is nothing to license.
"""
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, lfilter

SR = 22050
OUT = Path(__file__).resolve().parent.parent / "Krakatuk/Assets/Resources/Audio"
rng = np.random.default_rng(7)


# ---------------------------------------------------------------- helpers

def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


def env(t, attack=0.003, decay=0.5):
    a = np.clip(t / attack, 0, 1)
    return a * np.exp(-t / decay)


def band(x, lo, hi):
    b, a = butter(2, [lo / (SR / 2), hi / (SR / 2)], btype="band")
    return lfilter(b, a, x)


def low(x, f):
    b, a = butter(2, f / (SR / 2))
    return lfilter(b, a, x)


def high(x, f):
    b, a = butter(2, f / (SR / 2), btype="high")
    return lfilter(b, a, x)


def mix_at(buf, x, start, gain=1.0):
    i = int(start * SR)
    if i >= len(buf):
        return
    n = min(len(x), len(buf) - i)
    buf[i:i + n] += x[:n] * gain


def reverb(x, wet=0.25):
    """Small Schroeder room: 4 combs + 2 all-passes."""
    out = np.zeros_like(x)
    for d, g in ((1116, 0.78), (1188, 0.76), (1277, 0.74), (1356, 0.72)):
        d = d // 2
        a = np.zeros(d + 1)
        a[0], a[d] = 1, -g
        out += lfilter([1], a, x)
    out /= 4
    for d, g in ((556 // 2, 0.5), (441 // 2, 0.5)):
        b = np.zeros(d + 1)
        b[0], b[d] = -g, 1
        a = np.zeros(d + 1)
        a[0], a[d] = 1, -g
        out = lfilter(b, a, out)
    return x * (1 - wet) + out * wet


def save(name, x, peak=0.85):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    OUT.mkdir(parents=True, exist_ok=True)
    wavfile.write(OUT / f"{name}.wav", SR, (x * 32767).astype(np.int16))
    print(f"{name}: {len(x) / SR:.2f}s")


# ---------------------------------------------------------------- instruments

def music_box(f, dur=1.2):
    t = t_axis(dur)
    x = np.zeros_like(t)
    for k, amp, dec in ((1, 1.0, 0.55), (2.0, 0.35, 0.25), (3.0, 0.18, 0.12), (4.2, 0.10, 0.06), (5.4, 0.06, 0.04)):
        x += amp * np.sin(2 * np.pi * f * k * t) * np.exp(-t / dec)
    return x * np.clip(t / 0.002, 0, 1)


def bell(f, dur=1.6):
    """Church-ish bell: inharmonic partials."""
    t = t_axis(dur)
    x = np.zeros_like(t)
    for k, amp, dec in ((1, 1, 0.9), (2.76, 0.5, 0.5), (5.4, 0.3, 0.25), (8.9, 0.15, 0.12), (0.5, 0.25, 1.2)):
        x += amp * np.sin(2 * np.pi * f * k * t) * np.exp(-t / dec)
    return x * np.clip(t / 0.001, 0, 1)


def pluck(f, dur=0.45, bright=0.5):
    """Karplus–Strong pizzicato."""
    n = int(dur * SR)
    p = max(2, int(SR / f))
    buf = rng.uniform(-1, 1, p)
    buf = low(buf, 800 + 3000 * bright) if p > 12 else buf
    out = np.zeros(n)
    for i in range(n):
        out[i] = buf[i % p]
        buf[i % p] = 0.5 * (buf[i % p] + buf[(i + 1) % p]) * 0.996
    return out * np.exp(-t_axis(dur) / (dur * 0.5))


def sleigh(dur=0.12, gain=1.0):
    t = t_axis(dur)
    n = rng.uniform(-1, 1, len(t))
    jingle = high(n, 5000) * (0.6 + 0.4 * np.sin(2 * np.pi * 37 * t))
    return jingle * np.exp(-t / 0.04) * gain


def timpani(f, dur=0.8):
    t = t_axis(dur)
    glide = f * (1 + 0.15 * np.exp(-t / 0.03))
    ph = 2 * np.pi * np.cumsum(glide) / SR
    body = np.sin(ph) * np.exp(-t / 0.35)
    hit = low(rng.uniform(-1, 1, len(t)), 900) * np.exp(-t / 0.02)
    return body + 0.4 * hit


def drone(f, dur):
    t = t_axis(dur)
    x = sum(((2 * ((f * d * t) % 1) - 1) for d in (1.0, 1.004, 0.497)))
    return low(x, 500) * 0.3


# ---------------------------------------------------------------- music

def render(notes, chords, beat, beats_per_bar, bass, extras=None, wet=0.3):
    """notes: list of (midi or None, beats). chords: one per bar: (bass_midi, [chord midis])."""
    total = len(chords) * beats_per_bar * beat
    buf = np.zeros(int(total * SR) + SR * 3)
    pos = 0.0
    for n, length in notes:
        if n is not None:
            mix_at(buf, music_box(midi(n), 1.4), pos * beat, 0.55)
        pos += length
    for bar, (root, chord) in enumerate(chords):
        t0 = bar * beats_per_bar * beat
        bass(buf, t0, root, chord)
    if extras:
        extras(buf, total)
    buf = reverb(buf, wet)
    # Seamless loop: fold the tail that rings past the end back onto the start.
    n = int(total * SR)
    loop = buf[:n].copy()
    tail = buf[n:]
    loop[:len(tail)] += tail[:n]
    return loop


def waltz_bass(beat):
    def f(buf, t0, root, chord):
        mix_at(buf, pluck(midi(root), 0.9, 0.3), t0, 0.7)
        for b in (1, 2):
            for c in chord:
                mix_at(buf, music_box(midi(c), 0.5), t0 + b * beat, 0.08)
    return f


def march_bass(beat):
    def f(buf, t0, root, chord):
        mix_at(buf, pluck(midi(root), 0.5, 0.4), t0, 0.8)
        mix_at(buf, pluck(midi(root + 7), 0.5, 0.4), t0 + beat, 0.6)
        for b in (0.5, 1.5):
            for c in chord:
                mix_at(buf, music_box(midi(c), 0.35), t0 + b * beat, 0.07)
    return f


EM, B7, AM, C, D, G = ((52, [64, 67, 71]), (47, [63, 66, 69]), (45, [60, 64, 69]),
                       (48, [60, 64, 67]), (50, [62, 66, 69]), (43, [59, 62, 67]))


def music_menu():
    beat = 60 / 100
    q = 1
    mel = [83, 88, 91, (90, 2), 88, 87, 88, 90, (83, 3),
           84, 88, 93, (91, 2), 90, 88, 87, 88, (83, 3),
           79, 83, 88, (91, 2), 88, 93, 91, 90, (86, 1.5), (88, 0.5), 90,
           91, 90, 88, (84, 2), 81, 83, 87, 90, (88, 3)]
    notes = [(m, q) if isinstance(m, int) else m for m in mel]
    chords = [EM, EM, B7, EM, AM, EM, B7, EM, EM, C, AM, D, G, AM, B7, EM]

    def snow(buf, total):     # a soft sleigh shimmer on each bar
        for bar in range(16):
            mix_at(buf, sleigh(0.3, 0.25), bar * 3 * beat)
    return render(notes, chords, beat, 3, waltz_bass(beat), snow, wet=0.4)


def music_game():
    beat = 60 / 132
    e = 0.5
    bars = [[74, 79, 79, 81], [83, 79, 83, 86], [84, 83, 81, 79], [(81, 1), (74, 1)],
            [76, 81, 81, 83], [84, 81, 84, 88], [86, 84, 83, 81], [(79, 1), (74, 1)],
            [83, 86, 86, 83], [84, 88, 88, 84], [83, 86, 84, 81], [(79, 1), (78, 1)],
            [76, 79, 84, 88], [86, 83, 79, 83], [81, 78, 74, 78], [(79, 2)]]
    notes = [(n, e) if isinstance(n, int) else n for bar in bars for n in bar]
    chords = [G, G, C, D, AM, AM, D, G, G, C, G, D, C, G, D, G]

    def bells(buf, total):
        for i in range(int(total / (beat / 2))):
            mix_at(buf, sleigh(0.1, 0.5 if i % 2 == 0 else 0.25), i * beat / 2)
    return render(notes, chords, beat, 2, march_bass(beat), bells, wet=0.25)


def music_boss():
    beat = 60 / 150
    e = 0.5
    bars = [[(86, 1), (81, 1)], [89, 88, 86, 85], [(86, 1), (81, 1)], [91, 89, (88, 1)],
            [(89, 1), (86, 1)], [88, 89, 91, 93], [94, 93, 91, 88], [(86, 2)]]
    bars = bars + bars
    notes = [(n, e) if isinstance(n, int) else n for bar in bars for n in bar]
    dm = (38, [62, 65, 69])
    chords = [dm] * 16
    ostinato = [50, 50, 53, 50, 45, 50, 49, 50]

    def bass(buf, t0, root, chord):
        for i, n in enumerate(ostinato[:4] if int(t0 / beat / 2) % 2 == 0 else ostinato[4:]):
            mix_at(buf, pluck(midi(n - 12), 0.3, 0.6), t0 + i * e * beat, 0.7)

    def drums(buf, total):
        for bar in range(16):
            mix_at(buf, timpani(midi(38 if bar % 2 == 0 else 33)), bar * 2 * beat, 0.9)
            if bar % 4 == 3:
                for k in range(4):
                    mix_at(buf, timpani(midi(38), 0.3), bar * 2 * beat + beat + k * beat / 4, 0.4)
        mix_at(buf, drone(midi(38), total), 0, 0.5)
    return render(notes, chords, beat, 2, bass, drums, wet=0.2)


def music_win():
    beat = 60 / 110
    seq = [72, 76, 79, 84, 77, 81, 84, 89, 79, 83, 86, 91, 84, 88, 91, 96]
    notes = [(n, 0.5) for n in seq[:12]] + [(n, 0.5) for n in seq[12:]] + [(None, 2)]
    chords = [C, (53, [65, 69, 72]), G, C, C]

    def sparkle(buf, total):
        for i in range(int(total / beat)):
            mix_at(buf, sleigh(0.2, 0.4), i * beat)
    return render(notes, chords, beat, 2, march_bass(beat), sparkle, wet=0.35)


# ---------------------------------------------------------------- effects

def noise(dur):
    return rng.uniform(-1, 1, int(dur * SR))


def sfx_click():
    t = t_axis(0.06)
    return band(noise(0.06), 2000, 6000) * np.exp(-t / 0.004) + 0.5 * np.sin(2 * np.pi * 1700 * t) * np.exp(-t / 0.012)


def snap(dur=0.09, lo=1200, hi=7000, decay=0.012):
    t = t_axis(dur)
    return band(noise(dur), lo, hi) * np.exp(-t / decay)


def sfx_crack():
    """Woody snap, a second splinter, then crumbs rattling."""
    x = np.zeros(int(0.5 * SR))
    mix_at(x, snap(0.1, 900, 6500, 0.014), 0, 1.0)
    mix_at(x, snap(0.08, 1500, 8000, 0.008), 0.028, 0.6)
    t = t_axis(0.12)
    mix_at(x, np.sin(2 * np.pi * 140 * t) * np.exp(-t / 0.03), 0, 0.7)
    for _ in range(9):
        mix_at(x, snap(0.03, 2500, 9000, 0.003), 0.06 + rng.uniform(0, 0.25), rng.uniform(0.1, 0.3))
    return reverb(x, 0.12)


def sfx_partial():
    t = t_axis(0.3)
    knock = np.sin(2 * np.pi * 210 * t) * np.exp(-t / 0.06) + 0.4 * np.sin(2 * np.pi * 530 * t) * np.exp(-t / 0.03)
    x = knock + 0.5 * snap(0.3, 800, 4000, 0.006)
    return reverb(x, 0.15)


def sfx_under():
    t = t_axis(0.35)
    f = 320 * np.exp(-t * 2.2)
    boing = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.12)
    return boing + 0.3 * low(noise(0.35), 400) * np.exp(-t / 0.03)


def sfx_crush():
    """Long gritty crunch: dense random grains plus a dull thump."""
    dur = 0.55
    x = np.zeros(int(dur * SR))
    for _ in range(70):
        mix_at(x, snap(0.02, 600, 5000, 0.004), rng.uniform(0, 0.35) ** 1.3, rng.uniform(0.2, 0.7))
    t = t_axis(0.25)
    mix_at(x, np.sin(2 * np.pi * 90 * t) * np.exp(-t / 0.08), 0, 0.8)
    return x * np.exp(-t_axis(dur) / 0.3)


def sfx_timeout():
    dur = 0.8
    x = np.zeros(int(dur * SR))
    pos, gap = 0.0, 0.05
    while pos < 0.55:              # rolling, slowing ticks
        mix_at(x, snap(0.03, 700, 3500, 0.006), pos, 0.6)
        pos += gap
        gap *= 1.18
    t = t_axis(0.6)
    f = 900 * np.exp(-t * 1.8)
    mix_at(x, 0.35 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.4), 0.15)
    return x


def sfx_wave():
    x = np.zeros(int(1.4 * SR))
    for i, n in enumerate((88, 91, 95)):
        mix_at(x, bell(midi(n), 1.2), i * 0.09, 0.6)
    for i in range(6):
        mix_at(x, sleigh(0.12, 0.5), i * 0.05)
    return reverb(x, 0.3)


def sfx_win():
    x = np.zeros(int(2.2 * SR))
    for i, n in enumerate((72, 76, 79, 84, 88, 91)):
        mix_at(x, music_box(midi(n), 1.5), i * 0.08, 0.7)
    mix_at(x, bell(midi(96), 1.6), 0.5, 0.5)
    for i in range(12):
        mix_at(x, sleigh(0.12, 0.4), 0.4 + i * 0.06)
    return reverb(x, 0.35)


def sfx_lose():
    x = np.zeros(int(2.0 * SR))
    for i, n in enumerate((76, 75, 74, 71)):
        mix_at(x, music_box(midi(n), 1.4), i * 0.28, 0.7 if i < 3 else 0.9)
    mix_at(x, pluck(midi(40), 1.2, 0.2), 0.84, 0.8)
    return reverb(x, 0.35)


def main():
    for name, fn in (("music_menu", music_menu), ("music_game", music_game),
                     ("music_boss", music_boss), ("music_win", music_win)):
        save(name, fn(), 0.7)
    for name, fn in (("sfx_click", sfx_click), ("sfx_crack", sfx_crack), ("sfx_partial", sfx_partial),
                     ("sfx_under", sfx_under), ("sfx_crush", sfx_crush), ("sfx_timeout", sfx_timeout),
                     ("sfx_wave", sfx_wave), ("sfx_win", sfx_win), ("sfx_lose", sfx_lose)):
        save(name, fn())


if __name__ == "__main__":
    main()
