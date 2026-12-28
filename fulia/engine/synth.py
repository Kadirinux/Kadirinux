"""Seyirci sesleri: crowd_laugh (laugh/*.mp3 gülüşlerini perde/zaman farkıyla katmanlar + salon yankısı) ve applause."""
import glob, subprocess, numpy as np
from scipy.signal import butter, sosfilt, resample, fftconvolve
SR = 48000; rs = np.random.RandomState(12)
def lp(x, f): return sosfilt(butter(2, f, "low", fs=SR, output="sos"), x)
def bp(x, a, b): return sosfilt(butter(2, [a, b], "band", fs=SR, output="sos"), x)
_L = []
def _load():
    for p in sorted(glob.glob("laugh/*.mp3")):
        x = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", p, "-af", "silenceremove=1:0:-45dB,areverse,silenceremove=1:0:-45dB,areverse", "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True).stdout, np.float32)
        if len(x) > SR * 0.4: _L.append(x / (np.sqrt(np.mean(x ** 2)) + 1e-9) * 0.1)
def _room(x):
    n = int(0.5 * SR); ir = rs.standard_normal(n) * np.exp(-np.arange(n) / (0.11 * SR)); ir = lp(ir, 3500); ir /= np.sqrt((ir ** 2).sum())
    return 0.45 * x + 0.75 * fftconvolve(x, ir)[:len(x)]
def crowd_laugh(dur, people=30, level=1.0):
    if not _L: _load()
    n = int(dur * SR); out = np.zeros(n + SR)
    for _ in range(people):
        x = _L[rs.randint(len(_L))]; x = resample(x, int(len(x) / rs.uniform(0.85, 1.22)))
        t0 = abs(rs.normal(0, 0.28)) if rs.rand() < 0.6 else rs.uniform(0, max(0.1, dur * 0.55)); i = int(t0 * SR); g = rs.uniform(0.25, 1.0)
        m = min(len(x), len(out) - i)
        if m > 0: out[i:i + m] += x[:m] * g
    out = _room(out)[:n]; e = np.interp(np.arange(n) / SR, [0, 0.18, dur * 0.45, dur], [0, 1, 0.85, 0])
    out *= e; return out / (np.sqrt(np.mean(out ** 2)) + 1e-9) * 0.13 * level
def applause(dur, people=26):
    n = int(dur * SR); out = np.zeros(n)
    for _ in range(people):
        t = rs.uniform(0, 0.5); per = rs.uniform(0.19, 0.27); f = rs.uniform(900, 1900); g = rs.uniform(0.3, 1)
        while t < dur - 0.05:
            m = int(0.03 * SR); c = rs.standard_normal(m) * np.exp(-np.arange(m) / (0.005 * SR)); i = int(t * SR); k = min(m, n - i); out[i:i + k] += bp(c, f * 0.6, f * 1.7)[:k] * g; t += per * rs.uniform(0.9, 1.1)
    out = _room(out) * np.interp(np.arange(n) / SR, [0, 0.4, dur * 0.6, dur], [0, 1, 0.8, 0]); return out / (np.sqrt(np.mean(out ** 2)) + 1e-9) * 0.07
