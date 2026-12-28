"""python check_tts.py <bölüm> <çalışma> [konuşmacı.onnx] -> Whisper skoru, F0 ve karakterler arası ses benzerliği"""
import difflib,os,re,sys,numpy as np,soundfile as sf
from scipy.signal import resample_poly
from faster_whisper import WhisperModel
sys.path.insert(0,sys.argv[1]); from script import LINES
os.chdir(sys.argv[2]); m=WhisperModel("small",device="cpu",compute_type="int8",cpu_threads=4)
norm=lambda s:re.sub(r"[^\w]","",s.replace("I","ı").replace("İ","i").lower())
X={}
for l in LINES:
    if not l[1]: continue
    x,_=sf.read(f"raw/{l[0]}.wav"); x=resample_poly(x,1,3).astype("float32"); X.setdefault(l[1],[]).append(x)
    h=" ".join(s.text for s in m.transcribe(x,language="tr",beam_size=1)[0])
    print(l[0],l[1],"%.1fs"%(len(x)/16000),"%.2f"%difflib.SequenceMatcher(None,norm(l[2]),norm(h)).ratio(),h,flush=True)
if len(sys.argv)>3:
    import onnxruntime as ort,kaldi_native_fbank as knf
    s=ort.InferenceSession(sys.argv[3]); 
    def emb(x):
        o=knf.FbankOptions(); o.frame_opts.dither=0; o.mel_opts.num_bins=80; o.frame_opts.window_type="hamming"
        f=knf.OnlineFbank(o); f.accept_waveform(16000,(x*32768).tolist()); f.input_finished()
        F=np.stack([f.get_frame(i) for i in range(f.num_frames_ready)]); F-=F.mean(0)
        e=s.run(None,{s.get_inputs()[0].name:F[None].astype("float32")})[0][0]; return e/np.linalg.norm(e)
    E={k:emb(np.concatenate(v)) for k,v in X.items()}; H={k:float(emb(np.concatenate(v[::2]))@emb(np.concatenate(v[1::2]))) for k,v in X.items()}
    print("aynı karakter:",{k:round(v,2) for k,v in H.items()})
    K=list(E); print("farklı:",{f"{a}-{b}":round(float(E[a]@E[b]),2) for i,a in enumerate(K) for b in K[i+1:]})
