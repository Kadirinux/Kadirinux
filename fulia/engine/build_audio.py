"""Bölüm 4: replikleri sıraya diz, kahkaha/alkış sentezle, mix, lip.json ve timeline.json üret."""
import json, subprocess, sys, numpy as np, soundfile as sf
sys.path.insert(0, "/tmp/work/nine"); sys.path.insert(0, "/tmp/work/ep11")
from synth import *            # SR, rs, bp, lp, crowd_laugh, applause
from script import BEATS
FPS = 30
def load(bid):
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"raw/{bid}.wav", "-af", "highpass=f=80,loudnorm=I=-15:TP=-1.5:LRA=7", "-ar", str(SR), "-ac", "1", f"raw/{bid}_n.wav"], check=True)
    return sf.read(f"raw/{bid}_n.wav")[0]
V = {b[0]: load(b[0]) for b in BEATS}
t = 0.5; beats = []; laughs = []
for i, (bid, who, text, lg) in enumerate(BEATS):
    d = len(V[bid]) / SR; beats.append({"id": bid, "who": who, "s": round(t, 3), "d": round(d, 3)})
    nxt = BEATS[i + 1] if i + 1 < len(BEATS) else None
    if lg > 0:
        laughs.append({"t": round(t + d + 0.1, 3), "len": lg}); t = t + d + 0.1 + lg * (0.8 if nxt else 1.0)
    elif nxt: t += d + (0.16 if (who != nxt[1]) else 0.32)
    else: t += d
LL = laughs[-1]; END = LL["t"] + LL["len"] + 0.3
N = int((END + 1) * SR)
def place(buf, x, at, g=1.0):
    i = int(at * SR)
    if i < len(buf): buf[i:i + len(x)] += x[:len(buf) - i] * g
voice = np.zeros(N)
for b in beats: place(voice, V[b["id"]], b["s"])
crowd = lp(rs.standard_normal(N), 700) * 0.06 + bp(rs.standard_normal(N), 300, 1200) * 0.035
place(crowd, applause(3.4), 0.0, 0.55)
for k, L in enumerate(laughs):
    if L["len"] >= 4.0:
        place(crowd, crowd_laugh(min(5.0, L["len"] + 0.6), 46, 1.2), L["t"], 1.0)
        if L["len"] > 5.0: place(crowd, crowd_laugh(L["len"] - 1.0, 54, 1.3), L["t"] + 1.2, 1.0)
        place(crowd, applause(L["len"] - 0.4), L["t"] + (1.5 if k == len(laughs) - 1 else 0.6), 0.4 if k == len(laughs) - 1 else 0.5)
    elif L["len"] >= 2.0: place(crowd, crowd_laugh(L["len"] + 0.5, 36, 0.7), L["t"], 0.9)
    else: place(crowd, crowd_laugh(L["len"] + 0.4, 22, 0.4), L["t"], 0.7)
envv = lp(np.abs(voice), 8); duck = 1 - 0.45 * np.clip(envv / 0.05, 0, 1)
mix = voice * 1.7 + crowd * duck * 0.42
mix = np.tanh(mix * 1.1) / np.tanh(1.1); mix = mix[:int(END * SR)]; mix /= max(1e-6, np.abs(mix).max()) / 0.9
f = np.ones(len(mix)); f[-int(0.5 * SR):] = np.linspace(1, 0, int(0.5 * SR)); mix *= f
sf.write("mix.wav", np.stack([mix, mix], 1), SR)
nf = int(END * FPS); env = np.zeros(nf); w = SR // FPS
for i in range(nf):
    c = int(i / FPS * SR); a, b = c - w // 2, c + w // 2
    if a < 0 or b > len(voice): continue
    env[i] = np.sqrt(np.mean(voice[a:b] ** 2))
ref = np.percentile(env[env > 0], 92); lip = np.clip(env / ref, 0, 1); sm = lip.copy()
for i in range(1, nf - 1): sm[i] = 0.25 * lip[i - 1] + 0.5 * lip[i] + 0.25 * lip[i + 1]
TLJ = {"fps": FPS, "dur": round(END, 3), "start": {}, "lineDur": {}, "events": {}, "beats": beats, "laughs": laughs, "potOn": 9999, "potOff": 9999}
json.dump(TLJ, open("site/timeline.json", "w"), indent=1); json.dump([round(float(x), 3) for x in sm], open("site/lip.json", "w"))
print("dur", END, "frames", nf, "speech end", beats[-1]["s"] + beats[-1]["d"])
