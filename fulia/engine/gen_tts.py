"""EP klasöründe: python gen_tts.py [beat ...]  -> raw/<id>.wav + raw/<id>.json (kelime zamanları). Ayrıntı: tts_setup.md"""
import asyncio, json, os, ssl, subprocess, sys
sys.path.insert(0, os.getcwd())
import edge_tts, edge_tts.communicate as C
from script import BEATS
ca = os.environ.get("SSL_CERT_FILE")
if ca: C.SSL_CTX = ssl.create_default_context(cafile=ca)   # bulut ortamının kendi CA paketi
V = "tr-TR-AhmetNeural"
# r: gırtlak/formant oranı (asetrate). Süre atempo ile korunur. Üç karakter her gün AYNI ayarla.
VOICES = {"N": dict(rate="+7%", pitch="+0Hz", r=1.0), "A": dict(rate="+10%", pitch="+8Hz", r=1.13), "H": dict(rate="-1%", pitch="-8Hz", r=0.86)}
async def one(bid, who, text):
    v = VOICES[who]; words = []; audio = b""
    async for c in edge_tts.Communicate(text, V, rate=v["rate"], pitch=v["pitch"], boundary="WordBoundary").stream():
        if c["type"] == "audio": audio += c["data"]
        elif c["type"] == "WordBoundary": words.append([c["offset"] / 1e7, c["duration"] / 1e7, c["text"]])
    open(f"raw/{bid}.mp3", "wb").write(audio)
    af = "aresample=48000" + (f",asetrate={int(48000*v['r'])},aresample=48000,atempo={1/v['r']:.5f}" if v["r"] != 1 else "")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", f"raw/{bid}.mp3", "-af", af, "-ac", "1", "-ar", "48000", f"raw/{bid}.wav"], check=True)
    json.dump(words, open(f"raw/{bid}.json", "w"), ensure_ascii=False)
async def main():
    os.makedirs("raw", exist_ok=True)
    for b in BEATS:
        if len(sys.argv) < 2 or b[0] in sys.argv[1:]: await one(*b[:3])
asyncio.run(main())
