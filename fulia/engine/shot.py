"""python3 shot.py still t1 t2 ...  |  python3 shot.py frames START END OUTDIR"""
import sys, base64, os, time
from playwright.sync_api import sync_playwright
A=["--use-gl=angle","--use-angle=swiftshader","--enable-unsafe-swiftshader","--ignore-gpu-blocklist"]
def sv(d,p): open(p,"wb").write(base64.b64decode(d.split(",")[1]))
with sync_playwright() as p:
    b=p.chromium.launch(executable_path="/usr/bin/google-chrome",headless=True,args=A)
    pg=b.new_page(viewport={"width":1080,"height":1920}); logs=[]
    pg.on("pageerror",lambda e:logs.append("ERR "+str(e)))
    pg.on("console",lambda m:logs.append(m.text) if m.type=="error" else None)
    pg.goto("http://127.0.0.1:8781/index.html")
    try: pg.wait_for_function("window.READY===true",timeout=90000)
    except Exception: print(logs); raise
    if sys.argv[1]=="still":
        os.makedirs("stills",exist_ok=True)
        for t in sys.argv[2:]: sv(pg.evaluate(f"window.renderStill({t})"),f"stills/s_{float(t):05.2f}.jpg"); print(t,flush=True)
    else:
        s,e,out=int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]; os.makedirs(out,exist_ok=True); t0=time.time()
        for i in range(s,e):
            if os.path.exists(f"{out}/f_{i:04d}.jpg") and os.path.getsize(f"{out}/f_{i:04d}.jpg")>15000: continue
            sv(pg.evaluate(f"window.renderFrame({i})"),f"{out}/f_{i:04d}.jpg")
            if i%50==0: print(i,round(time.time()-t0),flush=True)
    print([l for l in logs if "404" not in l][:3])
