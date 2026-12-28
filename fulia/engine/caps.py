"""Bölüm 3 altyazıları: replikleri cümle/satır gruplarına böl, süreyi karakter oranına göre dağıt, concat ile tek akışta bindir."""
import json, re, subprocess, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, "/tmp/work/ep11"); from script import BEATS
P = "/tmp/work/fonts/node_modules/@expo-google-fonts/poppins/600SemiBold/Poppins_600SemiBold.ttf"
T = json.load(open("site/timeline.json")); W, H = 1080, 1920; SIZE = 52; LH = 70; PADX, PADY, R = 44, 26, 38; MAXC = 33
font = ImageFont.truetype(P, SIZE); TXT = {b[0]: b[2] for b in BEATS}
def lines_of(sentence):
    out, cur = [], ""
    for w in sentence.split():
        if cur and len(cur) + 1 + len(w) > MAXC: out.append(cur); cur = w
        else: cur = (cur + " " + w).strip()
    if cur: out.append(cur)
    return out
def chunks(text):
    res = []
    for sen in re.findall(r"[^.!?]+[.!?:]*", text):
        sen = sen.strip()
        if not sen: continue
        ls = lines_of(sen)
        for i in range(0, len(ls), 2): res.append(ls[i:i + 2])
    # çok kısa art arda parçaları birleştir (tek kelimelik satır kalmasın)
    merged = []
    for c in res:
        if merged and sum(len(l) for l in c) < 14 and len(merged[-1]) + len(c) <= 2: merged[-1] += c
        else: merged.append(c)
    return merged
def render(ls, name, alpha=1.0):
    d = ImageDraw.Draw(Image.new("RGBA", (10, 10)))
    tw = max(d.textlength(l, font=font) for l in ls); bw = int(tw + 2 * PADX); bh = int(LH * len(ls) + 2 * PADY - (LH - SIZE) * 0.6); x0, y0 = (W - bw) // 2, 1500
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ImageDraw.Draw(sh).rounded_rectangle((x0, y0 + 6, x0 + bw, y0 + bh + 6), R, fill=(0, 0, 0, 90)); im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(14)))
    bg = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ImageDraw.Draw(bg).rounded_rectangle((x0, y0, x0 + bw, y0 + bh), R, fill=(14, 10, 16, 150)); im.alpha_composite(bg)
    tx = Image.new("RGBA", (W, H), (0, 0, 0, 0)); td = ImageDraw.Draw(tx)
    for i, l in enumerate(ls):
        w = td.textlength(l, font=font); yy = y0 + PADY + i * LH - 4
        td.text(((W - w) / 2 + 1.5, yy + 2.5), l, font=font, fill=(0, 0, 0, 120)); td.text(((W - w) / 2, yy), l, font=font, fill=(255, 255, 255, 255))
    im.alpha_composite(tx)
    if alpha < 1: a = im.split()[3].point(lambda v: int(v * alpha)); im.putalpha(a)
    im.save(name)
events = []   # (başlangıç, bitiş, satırlar)
for b in T["beats"]:
    cs = chunks(TXT[b["id"]]); tot = sum(sum(len(l) for l in c) for c in cs); t = b["s"] - 0.05
    span = b["d"] + 0.25
    for c in cs:
        dur = span * sum(len(l) for l in c) / tot; events.append((t, t + dur, c)); t += dur
Image.new("RGBA", (W, H), (0, 0, 0, 0)).save("cap_blank.png")
lst = []; cur = 0.0; k = 0
def add(name, dur):
    if dur > 0.0005: lst.append(f"file '{name}'\nduration {dur:.4f}")
for (a, b, c) in events:
    a = max(a, cur)
    add("cap_blank.png", a - cur); render(c, f"cap_{k}_a.png", 0.35); render(c, f"cap_{k}_b.png", 0.7); render(c, f"cap_{k}.png")
    add(f"cap_{k}_a.png", 0.04); add(f"cap_{k}_b.png", 0.04); add(f"cap_{k}.png", max(0.05, b - a - 0.08)); cur = b; k += 1
add("cap_blank.png", T["dur"] - cur + 0.5); lst.append("file 'cap_blank.png'")
open("caps.txt", "w").write("\n".join(lst)); print(len(events), "altyazı parçası")
