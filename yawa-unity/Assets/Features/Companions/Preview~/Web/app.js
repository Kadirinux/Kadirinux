import { createRenderer } from './renderer.js';

const $ = id => document.getElementById(id);
const EVENTS = [
  ['Purchased', 'Satın aldım', 'good'], ['Sold', 'Malım satıldı', 'good'], ['Listed', 'İlan açtım', ''], ['Overpriced', 'Çok pahalı yazdım', ''],
  ['GotFollower', 'Beni takip etti', 'good'], ['FollowedSomeone', 'Birini takip ettim', ''], ['SmallLoss', 'Az zarar ettim', 'bad'], ['BigLoss', 'Büyük zarar', 'bad'],
  ['Tax', 'Vergi günü', 'bad'], ['NotEnoughMoney', 'Param yetmedi', 'bad'], ['NewsUp', 'Fiyat haberi: çıkıyor', 'news'], ['NewsDown', 'Fiyat haberi: düşüyor', 'news'],
  ['OfferReceived', 'Teklif geldi', 'news'], ['OrderCompleted', 'Sipariş teslim ettim', 'good'], ['RoyaltyReceived', 'Telif geldi', 'good'], ['AidReceived', 'Komşu yardımı', ''],
  ['BrandCreated', 'Marka kurdum', 'good'], ['SeasonEnded', 'Sezon bitti', ''],
];
const CAST = ['Tombik', 'Telaş', 'Hesna Hanım', 'Fiyaka'];
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;

/** Çalışma ortamı tek dosyada sıkıştırılmış gelir: [4 bayt başlık boyu][başlık JSON][dosyalar]. */
async function loadRuntime(onProgress) {
  const response = await fetch('runtime.json');
  if (!response.ok) throw new Error('runtime ' + response.status);
  const { size, data } = await response.json().then(rows => ({ size: rows[0].size, data: rows.map(r => r.part).join('') }));
  onProgress(60);
  const packed = Uint8Array.from(atob(data), c => c.charCodeAt(0));
  const bytes = new Uint8Array(await new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer());
  if (bytes.length !== size) throw new Error('runtime eksik indi');
  const headerSize = new DataView(bytes.buffer).getUint32(0, true);
  const header = JSON.parse(new TextDecoder().decode(bytes.subarray(4, 4 + headerSize)));
  onProgress(80);
  return Object.fromEntries(header.map(([name, offset, length]) => [name, bytes.subarray(4 + headerSize + offset, 4 + headerSize + offset + length)]));
}

async function boot() {
  const files = await loadRuntime(p => { $('pct').textContent = p; });
  const { dotnet } = await import('./dotnet.js');
  const runtime = await dotnet.withResourceLoader((type, name, uri) => {
    if (type === 'dotnetjs') return new URL('./' + name, import.meta.url).href;
    const bytes = files[name];
    if (!bytes) return uri;
    const mime = name.endsWith('.wasm') ? 'application/wasm' : name.endsWith('.json') ? 'application/json' : 'application/octet-stream';
    return Promise.resolve(new Response(bytes, { headers: { 'Content-Type': mime } }));
  }).create();
  return (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Stage;
}

/** Tente, duvar ve tezgâh. Düz renkler; bulanıklık ya da parlama yok. */
function drawScene(width, height, floor) {
  const stripe = 54, n = Math.ceil(width / stripe);
  let s = `<rect width="${width}" height="${height}" fill="#FFD98A"/>`;
  for (let i = 0; i < Math.ceil(width / 120) + 1; i++) for (let k = 0; k < 6; k++)
    s += `<rect x="${i * 120 - (k % 2 ? 60 : 0)}" y="${70 + k * 74}" width="52" height="18" rx="4" fill="#F7C86C"/>`;
  s += `<rect y="${floor - 6}" width="${width}" height="${height - floor + 6}" fill="#A8683A" stroke="#3A2430" stroke-width="3"/>`;
  for (let i = 1; i < 4; i++) s += `<path d="M0 ${floor + i * 22}H${width}" stroke="#8A5129" stroke-width="3"/>`;
  for (let i = 0; i < n; i++) s += `<path d="M${i * stripe} -4h${stripe}v40a${stripe / 2} 20 0 0 1 -${stripe} 0z" fill="${i % 2 ? '#FFF3DC' : '#D9363B'}" stroke="#3A2430" stroke-width="3"/>`;
  $('scene').setAttribute('viewBox', `0 0 ${width} ${height}`);
  $('scene').innerHTML = s;
}

export function createShow(stage) {
  const canvas = $('gl'), renderer = createRenderer(canvas);
  let width = 0, height = 0, ratio = 1, layout = {};
  let line = '', letters = -1;
  function resize() {
    const box = $('stage').getBoundingClientRect();
    ratio = Math.min(devicePixelRatio || 1, 2.5);
    width = box.width; height = box.height;
    canvas.width = Math.round(width * ratio); canvas.height = Math.round(height * ratio);
    // Oyundaki yerleşimin büyütülmüş hâli: karakter 0,44 ölçekte, balon üstünde.
    const zoom = Math.min((height - 72) / 312, (width - 20) / 300);
    layout = { zoom, floor: height - 44, feet: Math.max(width / 2 - 62 * zoom, 74 * zoom) };
    drawScene(width, height, layout.floor);
  }
  new ResizeObserver(resize).observe($('stage'));
  resize();
  function draw() {
    const state = stage.SceneState(), [, has, open, scale, , visible, half, tall, mouthX, mouthY, , , , lift] = state;
    const z = layout.zoom, body = 0.44 * z;
    renderer.clear();
    const paint = (count, x, y, s, floor) => count && renderer.draw(stage.Vertices().slice(), stage.Indices().slice(), count, x * ratio, y * ratio, s * ratio, floor && floor * ratio);
    paint(stage.SceneDraw(1 / (body * ratio)), layout.feet, layout.floor, body, layout.floor + 12 * z);
    const bubble = $('bubble');
    bubble.style.visibility = has ? 'visible' : 'hidden';
    if (has) {
      const text = stage.SceneText();
      if (text !== line) { line = text; letters = -1; $('name').textContent = stage.SceneSpeaker(); }
      if (visible !== letters) {
        letters = visible;
        const rest = document.createElement('i');
        rest.textContent = text.slice(visible);
        $('text').replaceChildren(text.slice(0, visible), rest);
      }
      const w = $('text').offsetWidth, h = $('text').offsetHeight, nameWidth = $('name').offsetWidth;
      const left = Math.min(Math.max(layout.feet - 52 * z, 10), width - w * z - 10), bottom = layout.floor - ((tall + lift) * 0.44 + 14 + 5) * z, top = bottom - h * z;
      const tipX = (layout.feet - left) / z + (half * 0.98 + mouthX * 0.3) * 0.44 + 14, tipY = h + 19 + (tall + mouthY) * 0.44 * 0.5;
      // Balon kuyruk ucundan büyür: ucu yerinde kalacak biçimde kaydırılır.
      const x = left + tipX * z * (1 - scale), y = top + tipY * z * (1 - scale);
      paint(stage.BubbleDraw(w, h, tipX, tipY, nameWidth, 1 / (z * ratio)), x, y, z * scale);
      bubble.style.transform = `translate(${x}px,${y}px) scale(${z * scale})`;
      bubble.style.opacity = Math.min(1, open * 2.5);
    }
    return state;
  }
  return { draw, layout: () => layout };
}

if (!window.previewTest) {
  boot().then(stage => {
    $('wait').hidden = true;
    const show = createShow(stage), counts = {};
    stage.SceneReset(reduced);
    const button = (host, label, kind, run) => {
      const b = document.createElement('button');
      b.textContent = label; if (kind) b.className = kind;
      b.addEventListener('click', run); host.append(b); return b;
    };
    const toStage = () => { if ($('stage').getBoundingClientRect().top < -80) $('stage').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth' }); };
    button($('events'), 'Öğreticiyi oynat', '', () => { stage.TutorialStart(); toStage(); }).style.cssText = '--f:#FFC800;--l:#E5A400';
    for (const [name, label, kind] of EVENTS) button($('events'), label, kind, () => {
      stage.TutorialSkip(); stage.SceneForce(name, counts[name] = (counts[name] ?? -1) + 1); toStage();
    });
    const who = CAST.map((label, id) => button($('who'), label, '', () => { stage.SceneShow(id); toStage(); }));
    $('tutDo').addEventListener('click', e => { e.stopPropagation(); stage.TutorialDo(); });
    $('tutSkip').addEventListener('click', e => { e.stopPropagation(); stage.TutorialSkip(); });
    $('stage').addEventListener('click', () => { if (!stage.SceneTap()) stage.ScenePoke(); });
    $('stage').addEventListener('pointermove', e => {
      const box = $('stage').getBoundingClientRect(), l = show.layout();
      stage.SceneLook((e.clientX - box.left - l.feet) / (box.width / 2), (e.clientY - box.top - box.height * 0.6) / (box.height / 2));
    });
    stage.SceneForce('Welcome', 0);
    let last = performance.now();
    const frame = now => {
      stage.SceneUpdate(Math.min((now - last) / 1000, 0.1)); last = now;
      const s = show.draw();
      who.forEach((b, i) => b.setAttribute('aria-pressed', i === s[0]));
      $('tut').hidden = !s[10]; $('tutDo').hidden = !s[12];
      requestAnimationFrame(frame);
    };
    requestAnimationFrame(frame);
  }).catch(error => {
    console.error(error);
    // Tarayıcı WebAssembly ya da WebGL'i engellerse hareketler yine de kayıttan görülebilsin.
    const film = Object.assign(document.createElement('video'), { id: 'film', src: 'tanitim.mp4', controls: true, loop: true, muted: true, autoplay: true, playsInline: true });
    $('stage').append(film);
    $('wait').hidden = true;
    for (const id of ['events', 'who']) $(id).parentElement.hidden = true;
  });
}
export { boot };
