# Generic subscribe-button animation (own drawing, no logo). 4.0 s @30fps, RGBA PNG frames 640x320.
import math, os
from PIL import Image, ImageDraw, ImageFont
W, H, S = 640, 320, 2
FONT = "/tmp/work/fonts/node_modules/@expo-google-fonts/poppins/700Bold/Poppins_700Bold.ttf"
if not os.path.exists(FONT): FONT = "/tmp/work/fonts/node_modules/@expo-google-fonts/poppins/600SemiBold/Poppins_600SemiBold.ttf"
F = ImageFont.truetype(FONT, 58 * S)
N = 120
def ease_out_back(t):
    c1, c3 = 1.70158, 2.70158
    return 1 + c3 * (t - 1) ** 3 + c1 * (t - 1) ** 2
def frame(i):
    t = i / 30
    img = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    # pop-in 0..0.5s, fade-out 3.5..4.0
    sc = max(0.03, ease_out_back(min(1, t / 0.5))) if t < 0.5 else 1.0
    alpha = 255 if t < 3.5 else int(255 * max(0, (4.0 - t) / 0.5))
    pressed = 2.0 <= t < 2.25
    subscribed = t >= 2.15
    bw, bh = 400 * S, 120 * S
    if pressed: sc *= 0.93
    cx, cy = W * S // 2 - 40 * S, H * S // 2
    w, h = bw * sc, bh * sc
    box = (cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2)
    col = (96, 96, 100, alpha) if subscribed else (230, 30, 30, alpha)
    # lower lip (solid darker edge, tactile)
    lip = (60, 60, 64, alpha) if subscribed else (160, 15, 15, alpha)
    d.rounded_rectangle((box[0], box[1] + 10 * S, box[2], box[3] + 10 * S), radius=h / 2, fill=lip)
    off = 8 * S if pressed else 0
    d.rounded_rectangle((box[0], box[1] + off, box[2], box[3] + off), radius=h / 2, fill=col)
    label = "ABONE"
    tw = d.textlength(label, font=F)
    d.text((cx - tw / 2, cy - 38 * S * sc + off), label, font=F, fill=(255, 255, 255, alpha))
    # bell on the right, swings after click
    bx, by = cx + w / 2 + 70 * S, cy
    ang = 0.0
    if t >= 2.25: ang = math.sin((t - 2.25) * 22) * 0.45 * math.exp(-(t - 2.25) * 1.6)
    bell = Image.new("RGBA", (160 * S, 160 * S), (0, 0, 0, 0)); bd = ImageDraw.Draw(bell)
    bc = (255, 200, 0, alpha) if subscribed else (255, 255, 255, alpha)
    bd.ellipse((35 * S, 25 * S, 125 * S, 115 * S), fill=bc); bd.rectangle((35 * S, 70 * S, 125 * S, 118 * S), fill=bc)
    bd.rounded_rectangle((22 * S, 108 * S, 138 * S, 124 * S), radius=8 * S, fill=bc)
    bd.ellipse((68 * S, 120 * S, 92 * S, 144 * S), fill=bc)
    bell = bell.rotate(math.degrees(ang), center=(80 * S, 20 * S), resample=Image.BICUBIC)
    bsc = sc
    bell = bell.resize((int(bell.width * bsc), int(bell.height * bsc)))
    img.alpha_composite(bell, (int(bx - bell.width / 2), int(by - bell.height / 2)))
    # cursor: slides in 1.0..2.0s from lower right, taps at 2.0s, leaves after 2.5
    if 0.9 <= t <= 3.0:
        p = min(1, (t - 0.9) / 1.1); p = 1 - (1 - p) ** 3
        if t > 2.5: p = 1 - (t - 2.5) * 1.0
        tx, ty = cx + 60 * S, cy + 30 * S
        sx, sy = tx + 260 * S, ty + 200 * S
        px, py = sx + (tx - sx) * p, sy + (ty - sy) * p
        if pressed: py += 6 * S
        poly = [(0, 0), (0, 54), (14, 42), (24, 66), (34, 61), (24, 38), (42, 38)]
        poly = [(px + x * S * 1.1, py + y * S * 1.1) for x, y in poly]
        d.polygon(poly, fill=(255, 255, 255, alpha), outline=(20, 20, 20, alpha))
        if pressed:
            r = (t - 2.0) / 0.25 * 40 * S
            d.ellipse((tx - r, ty - r, tx + r, ty + r), outline=(255, 255, 255, int(alpha * (1 - (t - 2.0) / 0.25))), width=4 * S)
    return img.resize((W, H), Image.LANCZOS)
os.makedirs("f", exist_ok=True)
for i in range(N): frame(i).save(f"f/s_{i:03d}.png", compress_level=1)
print("done")
