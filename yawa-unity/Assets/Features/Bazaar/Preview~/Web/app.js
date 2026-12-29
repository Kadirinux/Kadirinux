import { createRenderer } from './renderer.js';

const UNITS = 360, MIN_HEIGHT = 600, MAX_RATIO = 2.5, SAVE_KEY = 'yawa-bazaar';
// Titreşim karşılıkları tarayıcı içindir; Android'de telefonun hazır efektleri kullanılır.
const BUZZ = { Tick: 8, Confirm: 16, Heavy: 45, Reject: [18, 40, 18] };
const $ = id => document.getElementById(id);
const canvas = $('view');

function showProgress(value) { $('pct').textContent = Math.round(value); $('bar').style.width = value + '%'; }

/** Çalışma ortamı tek dosyada sıkıştırılmış gelir: [4 bayt başlık boyu][başlık JSON][dosyalar]. */
async function loadRuntime() {
  const response = await fetch('runtime.json');
  if (!response.ok) throw new Error('runtime ' + response.status);
  const rows = await response.json();
  showProgress(40);
  const packed = Uint8Array.from(atob(rows.map(row => row.part).join('')), c => c.charCodeAt(0));
  const bytes = new Uint8Array(await new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer());
  if (bytes.length !== rows[0].size) throw new Error('runtime eksik indi');
  const headerSize = new DataView(bytes.buffer).getUint32(0, true);
  const header = JSON.parse(new TextDecoder().decode(bytes.subarray(4, 4 + headerSize)));
  const files = Object.fromEntries(header.map(([name, offset, length]) => [name, bytes.subarray(4 + headerSize + offset, 4 + headerSize + offset + length)]));
  showProgress(50);
  const { dotnet } = await import('./dotnet.js');
  const runtime = await dotnet.withResourceLoader((type, name, uri) => {
    if (type === 'dotnetjs') return new URL('./' + name, import.meta.url).href;
    const file = files[name];
    if (!file) return uri;
    const mime = name.endsWith('.wasm') ? 'application/wasm' : name.endsWith('.json') ? 'application/json' : 'application/octet-stream';
    return Promise.resolve(new Response(file, { headers: { 'Content-Type': mime } }));
  }).create();
  return (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Host;
}

const readSave = () => { try { return localStorage.getItem(SAVE_KEY) ?? ''; } catch { return ''; } };
const writeSave = text => { try { localStorage.setItem(SAVE_KEY, text); } catch { /* Gizli pencerede kayıt tutulmayabilir. */ } };

/** Sesler yüklenirken hazırlanır; ilk dokunuşta üretilse oyun o an takılırdı. */
async function renderSounds(game) {
  const samples = [], count = game.SoundCount();
  for (let index = 0; index < count; index++) {
    samples.push(new Float32Array(game.Sound(index).slice().buffer));
    showProgress(60 + 40 * (index + 1) / count);
    await new Promise(done => setTimeout(done));
  }
  return samples;
}

function createSpeaker(samples) {
  let audio = null, buffers = null;
  return {
    wake() {
      if (audio) { if (audio.state === 'suspended') audio.resume(); return; }
      try {
        audio = new (window.AudioContext || window.webkitAudioContext)();
        buffers = samples.map(sample => { const buffer = audio.createBuffer(1, sample.length, 44100); buffer.copyToChannel(sample, 0); return buffer; });
        audio.resume();
      } catch (error) { audio = null; console.warn('Ses açılamadı', error); }
    },
    sleep() { audio?.suspend(); },
    play(index, pitch, volume) {
      if (!audio || audio.state !== 'running') return;
      const source = audio.createBufferSource(), gain = audio.createGain();
      source.buffer = buffers[index]; source.playbackRate.value = pitch; gain.gain.value = volume;
      source.connect(gain).connect(audio.destination); source.start();
    },
  };
}

function run(game, samples) {
  const renderer = createRenderer(canvas), speaker = createSpeaker(samples);
  const now = new Date(), today = Math.floor(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()) / 864e5);
  game.Start(readSave(), matchMedia('(prefers-reduced-motion: reduce)').matches, today);
  let scale = 1, ratio = 1, last = performance.now(), isStale = true;

  const resize = () => {
    const width = canvas.clientWidth, height = canvas.clientHeight;
    if (!width || !height) return;
    ratio = Math.min(devicePixelRatio || 1, MAX_RATIO);
    canvas.width = Math.round(width * ratio); canvas.height = Math.round(height * ratio);
    scale = Math.min(width / UNITS, height / MIN_HEIGHT);
    game.Resize(height / scale, 0, 0, 1 / (scale * ratio));
    isStale = true;
  };
  const resizer = new ResizeObserver(resize); resizer.observe(canvas); resize();

  const toGame = event => { const box = canvas.getBoundingClientRect(); return [(event.clientX - box.left - (box.width - UNITS * scale) / 2) / scale, (event.clientY - box.top) / scale]; };
  let finger = null;
  canvas.addEventListener('pointerdown', event => {
    if (finger !== null) return;
    finger = event.pointerId; speaker.wake();
    try { canvas.setPointerCapture(finger); } catch { /* Bazı yerleşik tarayıcılarda yakalama yoktur. */ }
    game.Down(...toGame(event)); event.preventDefault();
  });
  canvas.addEventListener('pointerup', event => { if (event.pointerId === finger) { finger = null; speaker.wake(); game.Up(...toGame(event)); } });
  canvas.addEventListener('pointercancel', event => { if (event.pointerId === finger) { finger = null; game.Cancel(); } });
  canvas.addEventListener('contextmenu', event => event.preventDefault());
  addEventListener('keydown', event => { if (event.key === 'Escape') game.Back(); });
  document.addEventListener('visibilitychange', () => { if (document.hidden) { game.Cancel(); finger = null; speaker.sleep(); } else { last = performance.now(); if (finger === null) speaker.wake(); } });

  const upload = index => {
    game.PickLayer(index);
    renderer.upload(index, game.Points().slice(), game.Inks().slice(), game.Indices().slice());
  };
  const playBeats = () => {
    const beats = game.TakeBeats();
    if (!beats) return;
    for (const beat of beats.split('|')) {
      const [kind, name, pitch, volume] = beat.split(':');
      if (kind === 's') speaker.play(Number(name), Number(pitch), Number(volume));
      else try { navigator.vibrate?.(BUZZ[name]); } catch { /* Çerçeve titreşime izin vermeyebilir. */ }
    }
  };
  const frame = time => {
    requestAnimationFrame(frame);
    if (document.hidden) return;
    const seconds = Math.min(0.05, (time - last) / 1000); last = time;
    if (game.Frame(Math.max(0, seconds)) || isStale) { upload(0); isStale = false; }
    upload(1); upload(2); upload(3);
    renderer.clear();
    const x = (canvas.width - UNITS * scale * ratio) / 2;
    for (let index = 0; index < 4; index++) renderer.drawLayer(index, x, 0, scale * ratio);
    playBeats();
    const save = game.TakeSave();
    if (save) writeSave(save);
  };
  $('loading').hidden = true;
  requestAnimationFrame(frame);
}

try {
  const game = await loadRuntime();
  run(game, await renderSounds(game));
} catch (error) {
  console.error(error);
  $('status').textContent = 'Oyun açılamadı. Sayfayı yenileyip bir daha dene.';
}
