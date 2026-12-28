"""EP klasöründe: python build_audio.py -> mix.wav, site/timeline.json, site/lip.json ([açıklık, genişlik] kare başına), words.json"""
import json, os, re, subprocess, sys, numpy as np, soundfile as sf
sys.path.insert(0, os.getcwd())
from synth import *
from script import BEATS
import script
FPS = 30; GAP = 0.30          # replik içi en uzun sessizlik (sn)
def load(bid):
    """loudnorm + baş/son sessizliği at, iç sessizlikleri GAP'e indir; kelime zamanlarını aynı haritayla taşı."""
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"raw/{bid}.wav", "-af", "highpass=f=70,loudnorm=I=-15:TP=-1.5:LRA=7", "-ar", str(SR), "-ac", "1", f"raw/{bid}_n.wav"], check=True)
    x = sf.read(f"raw/{bid}_n.wav")[0]; h = SR // 100; n = len(x) // h
    on = np.sqrt((x[:n * h].reshape(n, h) ** 2).mean(1)) > 0.006; idx = np.where(on)[0]; keep = np.zeros(n, bool)
    a, b = max(0, idx[0] - 3), min(n, idx[-1] + 8); keep[a:b] = True; i = a
    while i < b:
        if not on[i]:
            j = i
            while j < b and not on[j]: j += 1
            m = int(GAP * 100)
            if j - i > m and j < b: keep[i + m * 2 // 3: j - m // 3] = False
            i = j
        else: i += 1
    out = []; i = 0                    # kısa çapraz geçişle birleştir
    segs = []
    while i < n:
        if keep[i]:
            j = i
            while j < n and keep[j]: j += 1
            segs.append((i, j)); i = j
        else: i += 1
    for (i, j) in segs:
        s = x[i * h:j * h].copy(); f = min(240, len(s) // 2); s[:f] *= np.linspace(0, 1, f); s[-f:] *= np.linspace(1, 0, f); out.append(s)
    cum = np.concatenate([[0], np.cumsum(keep)]) / 100
    tm = lambda t: float(cum[min(n, max(0, int(round(t * 100))))])
    W = [[tm(s), tm(s + d), w] for s, d, w in json.load(open(f"raw/{bid}.json"))]
    return np.concatenate(out), W
V = {b[0]: load(b[0]) for b in BEATS}
t = 0.12; beats = []; laughs = []; words = {}
for i, (bid, who, text, lg) in enumerate(BEATS):
    x, w = V[bid]; d = len(x) / SR; beats.append({"id": bid, "who": who, "s": round(t, 3), "d": round(d, 3)}); words[bid] = [[round(t + a, 3), round(t + b, 3), z] for a, b, z in w]
    nxt = BEATS[i + 1] if i + 1 < len(BEATS) else None
    if lg > 0: laughs.append({"t": round(t + d + 0.04, 3), "len": lg}); t += d + 0.04 + lg * (0.85 if nxt else 1.0)
    elif nxt: t += d + (0.2 if who != nxt[1] else 0.26)
    else: t += d
LL = laughs[-1]; END = LL["t"] + LL["len"]; N = int((END + 1) * SR)
def place(buf, x, at, g=1.0):
    i = int(at * SR)
    if i < len(buf): buf[i:i + len(x)] += x[:len(buf) - i] * g
voice = np.zeros(N)
for b in beats: place(voice, V[b["id"]][0], b["s"])
crowd = lp(rs.standard_normal(N), 700) * 0.012 + bp(rs.standard_normal(N), 300, 1200) * 0.006   # salon uğultusu
for k, L in enumerate(laughs):
    n = L["len"]
    if n >= 2.0:
        place(crowd, crowd_laugh(n + 0.7, 44, 1.2), L["t"] - 0.1); place(crowd, applause(n - 0.3), L["t"] + 0.5, 0.8)
    else: place(crowd, crowd_laugh(n + 0.6, 18, 0.65), L["t"] - 0.05)
duck = 1 - 0.55 * np.clip(lp(np.abs(voice), 8) / 0.05, 0, 1)
mix = (voice * 1.5 + crowd * duck)[:int(END * SR)]; mix = np.tanh(mix * 1.1) / np.tanh(1.1); mix *= 0.87 / np.abs(mix).max()
f = int(0.4 * SR); mix[-f:] *= np.linspace(1, 0, f); sf.write("mix.wav", np.stack([mix, mix], 1), SR)
# --- dudak: harflerden vizem (açıklık, genişlik) x ses zarfı ---
OPEN = {**dict.fromkeys("aâ", .95), **dict.fromkeys("eoö", .68), **dict.fromkeys("ıiuü", .42), **dict.fromkeys("mbp", 0.0), **dict.fromkeys("fv", .12)}
WID = {**dict.fromkeys("oö", .72), **dict.fromkeys("uü", .58), **dict.fromkeys("ei", 1.18), **dict.fromkeys("ıa", 1.0), **dict.fromkeys("şçcj", .8)}
nf = int(END * FPS); op = np.zeros(nf * 4); wd = np.ones(nf * 4)
for ws in words.values():
    for a, b, z in ws:
        ls = [c for c in z.replace("I", "ı").replace("İ", "i").lower() if c.isalpha()]; wt = np.array([1.5 if c in "aâeıioöuü" else 0.8 for c in ls])
        if not ls: continue
        e = a + (b - a) * np.concatenate([[0], np.cumsum(wt / wt.sum())])
        for c, p, q in zip(ls, e, e[1:]): i, j = int(p * FPS * 4), max(int(p * FPS * 4) + 1, int(q * FPS * 4)); op[i:j] = OPEN.get(c, .25); wd[i:j] = WID.get(c, 1.0)
ker = np.hanning(9)[1:-1]; ker /= ker.sum(); op = np.convolve(op, ker, "same"); wd = np.convolve(np.pad(wd, 8, constant_values=1), np.hanning(17) / np.hanning(17).sum(), "same")[8:-8]
env = np.array([np.sqrt(np.mean(voice[max(0, int((i / FPS - .02) * SR)):int((i / FPS + .02) * SR) + 1] ** 2)) for i in range(nf)]); env = np.clip(env / np.percentile(env[env > .005], 80), 0, 1)
lip = [[round(float(op[i * 4] * min(1, env[i] * 2.2) * (0.6 + 0.4 * env[i])), 3), round(float(wd[i * 4]), 3)] for i in range(nf)]
json.dump({"fps": FPS, "dur": round(END, 3), "beats": beats, "laughs": laughs, "words": words, "dir": script.DIR, "look": script.LOOK}, open("site/timeline.json", "w"), ensure_ascii=False)
json.dump(lip, open("site/lip.json", "w")); print("süre", round(END, 2), "kare", nf); [print(b["id"], b["s"], b["d"]) for b in beats]
