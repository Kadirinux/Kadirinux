"""EP klasöründe: python gen_laughs.py -> laugh/*.mp3 (seyirci kahkahası için farklı seslerden gülüşler; synth.py katmanlar)."""
import asyncio, os, ssl, edge_tts, edge_tts.communicate as C
ca = os.environ.get("SSL_CERT_FILE")
if ca: C.SSL_CTX = ssl.create_default_context(cafile=ca)
VS = ["tr-TR-AhmetNeural", "tr-TR-EmelNeural", "en-US-AndrewMultilingualNeural", "en-US-AvaMultilingualNeural", "en-US-BrianMultilingualNeural", "en-US-EmmaMultilingualNeural", "en-AU-WilliamMultilingualNeural"]
TX = ["Hahahahaha!", "Ha ha ha ha ha ha!", "Hahaha! Hahahaha!"]
async def main():
    os.makedirs("laugh", exist_ok=True); sem = asyncio.Semaphore(2)
    async def g(v, i, t):
        p = f"laugh/{v}_{i}.mp3"
        async with sem:
            for k in range(3):
                if os.path.exists(p) and os.path.getsize(p) > 2000: return
                try: await edge_tts.Communicate(t, v, rate="+15%").save(p)
                except Exception: await asyncio.sleep(1 + k)
        if os.path.getsize(p) < 2000: os.remove(p)
    await asyncio.gather(*(g(v, i, t) for v in VS for i, t in enumerate(TX)))
    print(len(os.listdir("laugh")), "gülüş")
asyncio.run(main())
