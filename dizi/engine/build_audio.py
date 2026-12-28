"""python build_audio.py <bölüm> <çalışma> -> mix.wav, timeline.json (replik zamanları + 30fps dudak verisi)"""
import glob,json,os,subprocess,sys,numpy as np,soundfile as sf
from scipy.signal import butter,sosfilt,resample,fftconvolve
sys.path.insert(0,sys.argv[1]); from script import LINES,SFX
os.chdir(sys.argv[2]); SR=48000; FPS=30; rs=np.random.RandomState(7)
flt=lambda x,f,k,o=2: sosfilt(butter(o,f,k,fs=SR,output="sos"),x)
lp=lambda x,f:flt(x,f,"low"); hp=lambda x,f:flt(x,f,"high"); bp=lambda x,a,b:flt(x,[a,b],"band")
T=lambda d:np.arange(int(d*SR))/SR
nz=lambda d:rs.standard_normal(int(d*SR))
def room(x,t=.5,w=.3,f=3500):
    n=int(t*SR); ir=lp(rs.standard_normal(n)*np.exp(-np.arange(n)/(t*.22*SR)),f); ir/=np.sqrt((ir**2).sum())
    y=np.concatenate([x,np.zeros(n)]); return y+w*fftconvolve(y,ir)[:len(y)]
# ---- replikler ve zaman çizelgesi
t=.45; TL=[]; voice=[]
for l in LINES:
    if l[1] is None: TL.append(dict(id=l[0],who=None,s=t,e=t+l[3])); t+=l[3]; continue
    x,_=sf.read(f"raw/{l[0]}.wav"); W=json.load(open(f"raw/{l[0]}.json"))
    env=np.sqrt(np.convolve(x**2,np.ones(960)/960,"same")); on=np.where(env>.02*max(env.max(),.2))[0]; a=max(0,on[0]-960); b=min(len(x),on[-1]+2400)
    x=x[a:b]; x=x/np.sqrt(np.mean(x[np.abs(x)>.01]**2))*.13; k=min(len(x),1200); x[-k:]*=np.linspace(1,0,k)
    # cümle içi uzun sessizlikleri .20 sn'ye indir, kelime zamanlarını kaydır
    q=np.sqrt(np.convolve(x**2,np.ones(960)/960,"same"))<.006; cuts=[]; i=0
    while i<len(x):
        if q[i]:
            j=i
            while j<len(x) and q[j]: j+=1
            if j-i>int(.26*SR) and j<len(x): cuts.append((i+int(.10*SR),j-int(.10*SR)))
            i=j
        else: i+=1
    for u,v in cuts[::-1]:
        x=np.concatenate([x[:u],x[v:]]); W=[[w[0]-((v-u)/SR if w[0]-a/SR>u/SR+.02 else 0),w[1],w[2]] for w in W]
    d=len(x)/SR; words=[[t+w[0]-a/SR,w[1],w[2]] for w in W]
    TL.append(dict(id=l[0],who=l[1],s=t,e=t+d,text=l[2],words=words)); voice.append((t,l,x)); t+=d+l[3]
DUR=round(t*FPS)/FPS; N=int(DUR*SR)+SR; V=np.zeros(N); FX=np.zeros(N); MU=np.zeros(N); at={b["id"]:b for b in TL}
def put(B,x,s,g=1):
    i=int(s*SR)
    if i<0: x=x[-i:]; i=0
    m=min(len(x),len(B)-i)
    if m>0: B[i:i+m]+=x[:m]*g
for s,l,x in voice:
    y=x
    if l[0] in("a1","a3","d1"): y=lp(hp(x,280),2600)*1.25+.25*x; y=room(y,.35,.45)   # asansör içinden
    elif l[0]=="b11": y=room(lp(x,3200)*1.1,.5,.4)                                       # yan daireden
    elif l[0][0] in "abd": y=room(x,.8,.16)                                              # merdiven boşluğu
    else: y=room(x,.25,.10)
    put(V,y,s)
# ---- efektler
_L=[]
def laugh(d,people=22):
    if not _L:
        for p in sorted(glob.glob("laugh/*.mp3")):
            x=np.frombuffer(subprocess.run(["ffmpeg","-v","error","-i",p,"-af","silenceremove=1:0:-45dB,areverse,silenceremove=1:0:-45dB,areverse","-ac","1","-ar",str(SR),"-f","f32le","-"],capture_output=True).stdout,np.float32)
            if len(x)>SR*.4: _L.append(x/(np.sqrt(np.mean(x**2))+1e-9)*.1)
    n=int(d*SR); o=np.zeros(n+SR)
    for _ in range(people):
        x=_L[rs.randint(len(_L))]; x=resample(x,int(len(x)/rs.uniform(.85,1.22))); i=int(min(abs(rs.normal(0,.25)),d*.5)*SR); m=min(len(x),len(o)-i); o[i:i+m]+=x[:m]*rs.uniform(.25,1)
    o=room(o,.5,.8)[:n]*np.interp(np.arange(n)/SR,[0,.15,d*.45,d],[0,1,.8,0]); return o/(np.sqrt(np.mean(o**2))+1e-9)*.1
def tone(f,d,h=(1,),a=.005,r=.1):
    x=T(d); y=sum(g*np.sin(2*np.pi*f*(i+1)*x) for i,g in enumerate(h)); return y*np.minimum(1,x/a)*np.minimum(1,(d-x)/r)
def click(d,f1,f2,dec): return bp(nz(d),f1,f2)*np.exp(-T(d)/dec)
def fx(name):
    n,*a=name.split(":"); a=[float(v) for v in a]
    if n=="laugh": return laugh(a[0])
    if n=="thump":
        o=np.zeros(int(.9*SR))
        for k in range(3): put(o,np.sin(2*np.pi*(95-20*T(.25)/.25)*T(.25))*np.exp(-T(.25)/.05)*.5+click(.25,300,1500,.02)*.5+sum(np.sin(2*np.pi*f*T(.25)) for f in(410,733,1190))*np.exp(-T(.25)/.07)*.05,k*.21)
        return room(o,.7,.4)
    if n=="hum": x=T(2.4); return (np.sin(2*np.pi*50*x)+.5*np.sin(2*np.pi*100*x)+.35*np.sign(np.sin(2*np.pi*100*x))*(np.sin(2*np.pi*7*x)>.3)+.3*lp(nz(2.4),400)*4)*.12*np.interp(x,[0,.1,1.8,2.4],[0,1,.7,0])
    if n=="steps":
        o=np.zeros(int((a[0]*a[1]+.3)*SR))
        for k in range(int(a[0])): put(o,click(.12,180,1400,.018)*rs.uniform(.6,1)*1.3,k*a[1])
        return room(o,.7,.35)
    if n=="paws":
        o=np.zeros(int((a[0]*a[1]+.3)*SR))
        for k in range(int(a[0])): put(o,click(.06,900,3500,.007)*rs.uniform(.5,1),k*a[1])
        return room(o,.6,.3)
    if n=="paper": return hp(nz(.45),1800)*np.interp(T(.45),[0,.05,.12,.2,.3,.45],[0,.5,.1,.4,.15,0])*.35
    if n=="creak":
        x=T(.75); f=95+50*np.sin(2*np.pi*.9*x)+18*np.sin(2*np.pi*6*x); y=np.sign(np.sin(2*np.pi*np.cumsum(f)/SR))*(.6+.4*np.sin(2*np.pi*23*x)); return room((bp(y,500,900)+bp(y,1500,2400))*.35*np.interp(x,[0,.1,.6,.75],[0,1,.6,0]),.6,.3)
    if n=="cane":
        o=np.zeros(int(.8*SR))
        for k in range(int(a[0])): put(o,(np.sin(2*np.pi*320*T(.12))*np.exp(-T(.12)/.02)+click(.12,500,2500,.01))*.6,k*.22)
        return room(o,.5,.4)
    if n=="whoosh": x=T(.5); return bp(nz(.5),400,3000)*np.sin(np.pi*x/.5)**2*.4
    if n=="swat": o=np.zeros(int(.5*SR)); put(o,bp(nz(.14),600,4000)*np.sin(np.pi*T(.14)/.14)**2*.6,0); put(o,hp(nz(.3),2500)*np.interp(T(.3),[0,.04,.3],[0,1,0])*.22,.1); return o
    if n=="meow":
        d=.75; x=T(d); f=np.interp(x,[0,.12,.35,d],[430,640,600,380])*(1+.012*np.sin(2*np.pi*7*x)); ph=2*np.pi*np.cumsum(f)/SR; y=sum(np.sin(k*ph)/k**.7 for k in range(1,14)); m=np.interp(x,[0,.15,.4,d],[0,1,1,0])
        y=(bp(y,300,900)*(1-.5*m)+bp(y,1100,2300)*m+.5*bp(y,2600,3600)*m)*np.interp(x,[0,.05,.45,d],[0,1,.8,0]); return room(y/np.abs(y).max()*.4,.3,.15)
    if n=="purr": x=T(1.6); return lp(nz(1.6),500)*(np.sin(2*np.pi*25*x)>0)*.5*np.interp(x,[0,.3,1.2,1.6],[0,1,1,0])
    if n=="ding": return room(tone(1318,.9,(1,.3,.1),.002,.85)*np.exp(-T(.9)/.22)*.35,.5,.3)
    if n=="stamp": return np.concatenate([np.sin(2*np.pi*110*T(.2))*np.exp(-T(.2)/.04)*.8+click(.2,300,2500,.012)])
    if n=="sting":
        o=np.zeros(int(1.6*SR))
        for k,f in enumerate((196,185,174.6)): put(o,bp(np.sign(tone(f,.9 if k==2 else .18)),150,1600)*np.exp(-T(.9 if k==2 else .18)/.35)*.3,k*.17)
        return room(o,.7,.35)
    if n=="suspense":
        d=a[0]; x=T(d); y=sum(np.sin(2*np.pi*f*x+rs.rand()*6)+.4*np.sin(4*np.pi*f*x) for f in(146.8,174.6,220,233.1))*(.6+.4*np.sin(2*np.pi*9*x)); return y*.05*np.interp(x,[0,1.5,d-.8,d],[0,1,1,0])
    raise KeyError(n)
for n,i,w,o,g in SFX: put(FX,fx(n),at[i][w]+o,g)
FX+=np.resize(lp(nz(4),260)*.03,N)          # ortam
# ---- müzik: kendi bestemiz (Re hicaz-minör, 112 bpm; klarnet, akordeon, pizzicato bas, darbuka)
BT=60/112; mel=[(0,69,.5),(.5,70,.5),(1,69,.5),(1.5,66,.5),(2,67,1),(3,62,.5),(3.5,66,.5),(4,67,.5),(4.5,69,.5),(5,67,.5),(5.5,66,.5),(6,62,1.5),(8,74,.5),(8.5,72,.5),(9,70,.5),(9.5,69,.5),(10,70,1),(11,67,.5),(11.5,69,.5),(12,66,.5),(12.5,67,.5),(13,66,.5),(13.5,63,.5),(14,62,1.5)]
ch=[(50,57,62,66),(50,57,62,66),(43,58,62,67),(50,57,62,66),(43,58,62,67),(48,58,60,67),(50,57,60,66),(50,57,62,66)]; mid=lambda m:440*2**((m-69)/12)
def clar(m,d): x=T(d); f=mid(m)*(1+.006*np.sin(2*np.pi*5.4*x)*np.minimum(1,x/.2)); p=2*np.pi*np.cumsum(f)/SR; return (np.sin(p)+.45*np.sin(3*p)+.2*np.sin(5*p)+.06*np.sin(2*p))*np.minimum(1,x/.025)*np.minimum(1,(d-x)/.05)*.17
def pz(m): x=T(.4); f=mid(m); return (np.sin(2*np.pi*f*x)+.5*np.sin(4*np.pi*f*x)*np.exp(-x/.05))*np.exp(-x/.12)*.42
def acc(m,d=.16): x=T(d); f=mid(m); return lp(np.sign(np.sin(2*np.pi*f*x))+np.sign(np.sin(2*np.pi*f*1.006*x)),2200)*np.sin(np.pi*x/d)**.6*.05
dum=np.sin(2*np.pi*(82+60*np.exp(-T(.25)/.02))*T(.25))*np.exp(-T(.25)/.07)*.4; tek=click(.09,1800,6500,.014)*.25
def loop(lead):
    L=np.zeros(int(16*BT*SR)+SR)
    if lead:
        for b,m,d in mel: put(L,clar(m,d*BT*.95),b*BT)
    for bar,c in enumerate(ch):
        for q in range(2):
            b=(bar*2+q)*BT; put(L,pz(c[0] if q==0 else c[0]+7),b)
            for m in c[1:]: put(L,acc(m),b+BT/2)
        for o,s in((0,dum),(.75,tek),(1,tek),(1.25,dum),(1.5,tek)): put(L,s,(bar*2+o)*BT)
    n=int(16*BT*SR); L[:SR]+=L[n:n+SR]; return L[:n]
A_,B_=loop(True),loop(False); tt=at["TITLE"]["s"]
bed=np.resize(np.concatenate([B_,A_*.55+B_*.45]),N); put(MU,bed*.33,0)
i0,i1=int((tt-.05)*SR),int((tt+2.25)*SR); MU[i0:i1]=0; seg=A_[:i1-i0]*1.5; seg[-6000:]*=np.linspace(1,.3,6000); MU[i0:i1]=seg
g=np.ones(N); x=np.arange(N)/SR
for a,b in((at["b6"]["e"],at["b8"]["s"]),(at["c9"]["s"]-.3,at["d1"]["s"]-.4),(at["c3"]["e"],at["c4"]["e"])): g*=1-np.interp(x,[a-.1,a,b,b+.3],[0,1,1,0])
g*=np.interp(x,[0,.3,DUR-.9,DUR],[.3,1,1,0]); env=np.sqrt(lp(V**2,4).clip(0)); duck=1/(1+9*env); MU*=g*duck
mix=np.tanh((V+FX*.8+room(MU,.4,.15)[:N]*.6)*1.1)[:int(DUR*SR)]; sf.write("premix.wav",mix,SR)
j=subprocess.run(["ffmpeg","-hide_banner","-i","premix.wav","-af","loudnorm=I=-14:TP=-1.2:LRA=8:print_format=json","-f","null","-"],capture_output=True,text=True).stderr; m=json.loads(j[j.rindex("{"):j.rindex("}")+1])
subprocess.run(["ffmpeg","-v","error","-y","-i","premix.wav","-af",f"loudnorm=I=-14:TP=-1.2:LRA=8:measured_I={m['input_i']}:measured_TP={m['input_tp']}:measured_LRA={m['input_lra']}:measured_thresh={m['input_thresh']}:offset={m['target_offset']}:linear=true","-ar","48000","mix.wav"],check=True)
# ---- dudak: harf -> ağız şekli [açıklık, genişlik(-1 büzük..1 yayvan), diş, dil] x ses şiddeti
S={**{c:(1,.1,0,0) for c in"a"},"e":(.65,.6,.3,0),"ı":(.4,.35,.4,0),"i":(.35,.85,.6,0),"o":(.75,-.7,0,0),"ö":(.6,-.8,0,0),"u":(.35,-1,0,0),"ü":(.32,-1,0,0),**{c:(0,0,0,0) for c in"mbp"},**{c:(.12,.1,1,0) for c in"fv"},**{c:(.2,.3,1,0) for c in"szcçjş"},**{c:(.3,.2,.4,1) for c in"ldtnr"}}
lip={}
F=int(DUR*FPS); 
for b,(s,l,x) in zip([b for b in TL if b["who"]],voice):
    n0=int(s*FPS); n1=min(F-1,int(b["e"]*FPS)+2); amp=np.array([np.sqrt(np.mean(x[max(0,int((f/FPS-s-.02)*SR)):max(1,int((f/FPS-s+.03)*SR))]**2)) if f/FPS<b["e"] else 0 for f in range(n0,n1)]); amp=np.nan_to_num(amp); amp/=np.percentile(amp,90)+1e-6
    ev=[]
    for w0,wd,tx in b["words"]:
        c=[q for q in tx.replace("I","ı").replace("İ","i").lower().replace("â","a") if q in S or q.isalpha()]; wt=[1.6 if q in"aeıioöuü" else .8 for q in c]; tot=sum(wt) or 1; p=w0
        for q,k in zip(c,wt): d=wd*k/tot; ev.append((p+d/2,S.get(q,(.25,0,.2,0)))); p+=d
    ev=[(s-.05,(0,0,0,0))]+ev+[(b["e"],(0,0,0,0))]; tx=[e[0] for e in ev]; M=np.array([e[1] for e in ev],float); fr=np.arange(n0,n1)/FPS+.02
    R=np.stack([np.interp(fr,tx,M[:,k]) for k in range(4)],1); R[:,0]*=np.clip(amp*1.25,.0,1.25)
    lip[b["id"]]=[n0,np.round(R,3).tolist()]
json.dump(dict(dur=DUR,fps=FPS,lines=TL,lip=lip),open("timeline.json","w"),ensure_ascii=False)
print("süre",DUR); [print(b["id"],b["who"],round(b["s"],2),round(b["e"],2)) for b in TL]
