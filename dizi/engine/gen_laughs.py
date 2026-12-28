"""python gen_laughs.py <çalışma> -> laugh/*.mp3 (sentetik kahkaha hammaddesi)"""
import asyncio,os,ssl,sys,edge_tts,edge_tts.communicate as C
ca=os.environ.get("SSL_CERT_FILE")
if ca: C.SSL_CTX=ssl.create_default_context(cafile=ca)
VS=["tr-TR-AhmetNeural","tr-TR-EmelNeural","en-US-AndrewMultilingualNeural","en-US-AvaMultilingualNeural","en-US-BrianMultilingualNeural"]
TX=["Hahahahaha!","Ha ha ha ha ha ha!","Hahaha! Hahahaha!"]
async def main():
    os.chdir(sys.argv[1]); os.makedirs("laugh",exist_ok=True); sem=asyncio.Semaphore(2)
    async def g(v,i,t):
        p=f"laugh/{v}_{i}.mp3"
        async with sem:
            for k in range(3):
                if os.path.exists(p) and os.path.getsize(p)>2000: return
                try: await asyncio.wait_for(edge_tts.Communicate(t,v,rate="+15%").save(p),10)
                except Exception: await asyncio.sleep(1+k)
    await asyncio.gather(*(g(v,i,t) for v in VS for i,t in enumerate(TX)))
    for f in os.listdir("laugh"):
        if os.path.getsize("laugh/"+f)<2000: os.remove("laugh/"+f)
    print(len(os.listdir("laugh")),"gülüş")
asyncio.run(main())
