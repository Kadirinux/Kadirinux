"""python gen_tts.py <bölüm klasörü> <çalışma klasörü> [id ...] -> raw/<id>.wav (48k) + raw/<id>.json (kelime zamanları)"""
import asyncio,json,os,ssl,subprocess,sys
import edge_tts,edge_tts.communicate as C
sys.path.insert(0,sys.argv[1]); from script import LINES
os.makedirs(sys.argv[2]+"/raw",exist_ok=True); os.chdir(sys.argv[2])
ca=os.environ.get("SSL_CERT_FILE")
if ca: C.SSL_CTX=ssl.create_default_context(cafile=ca)
A,E="tr-TR-AhmetNeural","tr-TR-EmelNeural"
# SABİT karakter sesleri (değiştirme): ses, hız, perde, formant oranı
VOICES={"nusret":(A,"+15%","+12Hz",.95),"cemil":(A,"-4%","-14Hz",.82),"mert":(A,"+13%","+16Hz",1.17),
"sabiha":(E,"-8%","-22Hz",.88),"feraye":(E,"+12%","+0Hz",1.0),"deniz":("en-US-AvaMultilingualNeural","+4%","+0Hz",1.0)}
async def main():
    sem=asyncio.Semaphore(2)
    async def one(l):
        v,r,p,f=VOICES[l[1]]
        async with sem:
            for k in range(5):
                try:
                    async def go():
                        w=[];a=b""
                        async for c in edge_tts.Communicate(l[2],v,rate=r,pitch=p,boundary="WordBoundary").stream():
                            if c["type"]=="audio": a+=c["data"]
                            elif c["type"]=="WordBoundary": w.append([c["offset"]/1e7,c["duration"]/1e7,c["text"]])
                        return w,a
                    w,a=await asyncio.wait_for(go(),12); break
                except Exception as e: await asyncio.sleep(1.5*(k+1))
            else: print("BAŞARISIZ",l[0]); return
        open(f"raw/{l[0]}.mp3","wb").write(a)
        af=f"aresample=48000,asetrate={int(48000*f)},aresample=48000,atempo={1/f:.5f}" if f!=1 else "aresample=48000"
        if l[1]=="sabiha": af+=",vibrato=f=5.2:d=0.10"   # yaşlı ses titremesi
        subprocess.run(["ffmpeg","-v","error","-y","-i",f"raw/{l[0]}.mp3","-af",af,"-ac","1","-ar","48000",f"raw/{l[0]}.wav"],check=True)
        json.dump(w,open(f"raw/{l[0]}.json","w"),ensure_ascii=False)
    await asyncio.gather(*(one(l) for l in LINES if l[1] and (len(sys.argv)<4 or l[0] in sys.argv[3:])))
asyncio.run(main())
