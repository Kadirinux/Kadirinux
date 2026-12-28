"""EP klasöründe: FULIA_FONTS=<poppins klasörü> python caps.py -> caps.txt (ffmpeg concat), cap/*.png, hook.png. Kelime zamanlarıyla senkron."""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.getcwd()); from script import BEATS, HOOK
FD = os.environ["FULIA_FONTS"]; font = ImageFont.truetype(f"{FD}/700Bold/Poppins_700Bold.ttf", 56); hf = ImageFont.truetype(f"{FD}/800ExtraBold/Poppins_800ExtraBold.ttf", 92)
T = json.load(open("site/timeline.json")); W, H = 1080, 1920; LH = 74; PADX, PADY, R = 40, 24, 34; MAXC = 27; Y0 = 1375
os.makedirs("cap", exist_ok=True)
def wrap(ws):
    out = [[]]
    for w in ws:
        if out[-1] and len(" ".join(out[-1] + [w])) > MAXC: out.append([])
        out[-1].append(w)
    if len(out) == 2:                       # iki satırı dengele
        c = [(max(len(" ".join(ws[:i])), len(" ".join(ws[i:]))), i) for i in range(1, len(ws))]; i = min(c)[1]; out = [ws[:i], ws[i:]]
    return [" ".join(l) for l in out]
def render(ls, name):
    d = ImageDraw.Draw(Image.new("RGBA", (9, 9))); bw = int(max(d.textlength(l, font=font) for l in ls) + 2 * PADX); bh = LH * len(ls) + 2 * PADY; x0 = (W - bw) // 2
    im = Image.new("RGBA", (W, H)); ImageDraw.Draw(im).rounded_rectangle((x0, Y0, x0 + bw, Y0 + bh), R, fill=(10, 8, 14, 175)); d = ImageDraw.Draw(im)
    for i, l in enumerate(ls): d.text((W / 2, Y0 + PADY + LH * (i + .5)), l, font=font, fill=(255, 255, 255, 255), anchor="mm")
    im.save(name)
ev = []
for bid, _, text, _ in BEATS:
    tok = text.split(); wt = T["words"][bid]; assert len(tok) == len(wt), (bid, tok, wt)
    cur = []
    for i, w in enumerate(tok):
        cur.append(i); end = w[-1] in ".!?" ; full = i + 1 < len(tok) and len(wrap([tok[k] for k in cur] + [tok[i + 1]])) > 2
        if i + 1 == len(tok) or full or (end and len(cur) > 1): ev.append([wt[cur[0]][0] - .04, wt[i][1] + .18, wrap([tok[k] for k in cur])]); cur = []
for a, b in zip(ev, ev[1:]):
    if b[0] - a[1] < 0.25: a[1] = b[0]
Image.new("RGBA", (W, H)).save("cap/blank.png"); L = []; cur = 0
for k, (a, b, ls) in enumerate(ev):
    a = max(a, cur); render(ls, f"cap/{k}.png")
    if a > cur: L.append(f"file 'cap/blank.png'\nduration {a-cur:.4f}")
    L.append(f"file 'cap/{k}.png'\nduration {b-a:.4f}"); cur = b
L += [f"file 'cap/blank.png'\nduration {T['dur']-cur+.5:.4f}", "file 'cap/blank.png'"]; open("caps.txt", "w").write("\n".join(L)); print(len(ev), "altyazı")
im = Image.new("RGBA", (W, H)); ws = HOOK.split(); best = min(range(1, len(ws)), key=lambda i: abs(len(" ".join(ws[:i])) - len(" ".join(ws[i:])))); ls = [" ".join(ws[:best]), " ".join(ws[best:])]
sh = Image.new("RGBA", (W, H)); sd = ImageDraw.Draw(sh); d = ImageDraw.Draw(im)
for i, l in enumerate(ls): sd.text((W / 2, 262 + i * 112), l, font=hf, fill=(0, 0, 0, 200), stroke_width=14, stroke_fill=(0, 0, 0, 200), anchor="mm")
im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))
for i, l in enumerate(ls): d.text((W / 2, 250 + i * 112), l, font=hf, fill=(255, 214, 40, 255) if i else (255, 255, 255, 255), stroke_width=9, stroke_fill=(15, 8, 12, 255), anchor="mm")
im.save("hook.png")
