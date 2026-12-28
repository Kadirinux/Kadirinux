"""EP klasöründe: python shot.py still t1 t2 ... | python shot.py frames K N (K. işçi / N işçi). stills/ ve frames/ içine yazar. Var olan kareleri atlar."""
import sys, base64, os, time, json
from playwright.sync_api import sync_playwright
PORT = os.environ.get("PORT", "8791")
A = ["--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--ignore-gpu-blocklist"]
sv = lambda d, p: (open(p + ".t", "wb").write(base64.b64decode(d.split(",")[1])), os.replace(p + ".t", p))
with sync_playwright() as p:
    exe = next((e for e in ("/opt/pw-browsers/chromium", "/usr/bin/google-chrome") if os.path.isfile(e)), None)
    b = p.chromium.launch(executable_path=exe, headless=True, args=A); pg = b.new_page(viewport={"width": 1080, "height": 1920}); logs = []
    pg.on("pageerror", lambda e: logs.append("ERR " + str(e))); pg.on("console", lambda m: logs.append(m.text) if m.type in ("error", "warning") else None)
    pg.goto(f"http://127.0.0.1:{PORT}/index.html")
    try: pg.wait_for_function("window.READY===true", timeout=60000)
    except Exception: print("\n".join(logs)[:3000]); raise
    t0 = time.time()
    if sys.argv[1] == "still":
        os.makedirs("stills", exist_ok=True)
        for t in sys.argv[2:]: sv(pg.evaluate(f"window.renderStill({t})"), f"stills/s_{float(t):05.2f}.jpg"); print(t, round(time.time() - t0, 1), flush=True)
    elif sys.argv[1] == "shots":
        for s in pg.evaluate("window.SHOTS"): print("%.2f-%.2f %.1fs %s" % (s["t0"], s["t1"], s["t1"] - s["t0"], s["k"]))
    else:
        k, n = int(sys.argv[2]), int(sys.argv[3]); os.makedirs("frames", exist_ok=True); nf = int(json.load(open("site/timeline.json"))["dur"] * 30)
        for i in range(k, nf, n):
            f = f"frames/f_{i:04d}.jpg"
            if not os.path.exists(f): sv(pg.evaluate(f"window.renderFrame({i})"), f)
            if i // n % 50 == 0: print(i, round(time.time() - t0), flush=True)
    print([l for l in logs if "404" not in l and "GPU stall" not in l][:4])
