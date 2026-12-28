"""EP klasöründe: python check_tts.py -> her replik için Whisper benzerlik skoru (hedef >= 0.9)"""
import difflib, os, re, subprocess, sys, numpy as np
sys.path.insert(0, os.getcwd())
from faster_whisper import WhisperModel
from script import BEATS
m = WhisperModel("small", device="cpu", compute_type="int8", cpu_threads=4)
norm = lambda s: re.sub(r"[^\w]", "", s.replace("I", "ı").replace("İ", "i").lower())
for bid, who, text, _ in BEATS:
    x = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", f"raw/{bid}.wav", "-ac", "1", "-ar", "16000", "-f", "f32le", "-"], capture_output=True).stdout, np.float32)
    h = " ".join(s.text for s in m.transcribe(x, language="tr")[0])
    print(bid, who, "%.1fs" % (len(x) / 16000), "%.2f" % difflib.SequenceMatcher(None, norm(text), norm(h)).ratio(), h, flush=True)
