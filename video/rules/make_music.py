"""Synthesise a calm ambient pad bed (original, no licensing). Output: assets/music.wav"""
import numpy as np, wave, sys

SR = 44100
DUR = 80.0
t = np.arange(int(SR * DUR)) / SR
rng = np.random.default_rng(7)

def hz(m):
    return 440.0 * 2 ** ((m - 69) / 12)

# Am9 - Fmaj7 - Cmaj9 - G6 : each chord 8 s, voices as MIDI notes
chords = [
    [45, 57, 64, 67, 71],
    [41, 57, 64, 65, 69],
    [48, 55, 64, 67, 71],
    [43, 55, 62, 67, 71],
]
CH = 8.0
out = np.zeros((2, len(t)))
for ci in range(int(np.ceil(DUR / CH))):
    notes = chords[ci % len(chords)]
    s0 = ci * CH
    seg = (t >= s0 - 3) & (t < s0 + CH + 3)
    tt = t[seg]
    env = np.clip((tt - (s0 - 3)) / 3.0, 0, 1) * np.clip(((s0 + CH + 3) - tt) / 3.0, 0, 1)
    env = env ** 1.5
    for k, n in enumerate(notes):
        f = hz(n)
        pan = 0.35 + 0.3 * ((k * 0.37) % 1.0)
        for det in (-0.12, 0.0, 0.12):
            ph = rng.uniform(0, 6.28)
            lfo = 1 + 0.003 * np.sin(2 * np.pi * (0.11 + 0.03 * k) * tt + ph)
            w = np.sin(2 * np.pi * f * (1 + det * 0.01) * lfo * tt + ph)
            w += 0.25 * np.sin(2 * np.pi * 2 * f * tt + ph)
            amp = 0.05 / (1 + 0.15 * k)
            out[0, seg] += w * env * amp * (1 - pan)
            out[1, seg] += w * env * amp * pan

# soft pulse: a quiet low note on each beat of 0.5 Hz
for b in np.arange(0, DUR, 2.0):
    seg = (t >= b) & (t < b + 1.6)
    tt = t[seg] - b
    f = hz(33 if int(b // 8) % 2 == 0 else 36)
    e = np.exp(-tt * 3.0) * np.clip(tt / 0.02, 0, 1)
    w = np.sin(2 * np.pi * f * tt) * e * 0.12
    out[0, seg] += w
    out[1, seg] += w

fade = np.clip(t / 2.0, 0, 1) * np.clip((DUR - t) / 3.0, 0, 1)
out *= fade
out /= max(1e-9, np.abs(out).max()) / 0.7
pcm = (out.T * 32767).astype("<i2")
with wave.open("assets/music.wav", "wb") as wf:
    wf.setnchannels(2)
    wf.setsampwidth(2)
    wf.setframerate(SR)
    wf.writeframes(pcm.tobytes())
print("ok", DUR)
