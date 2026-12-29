// Yaşayan çarşı sahnesi. Modeller ve plan C#'tan gelir; burada yalnızca ışık, kamera ve hareket var.
import * as THREE from 'three';
import { calm, clamp } from './kit.js';

const TILT = 50 * Math.PI / 180, SIDE = Math.cos(TILT) * Math.SQRT1_2, DISTANCE = 70, FRAME_MS = 32, FLIGHT_SECONDS = .75;
const WALKERS = 34, MAX_QUEUE = 9, MAX_CRATES = 8, SHOPPERS = 4, CRATES_PER_DAY_OF_DEMAND = 4, FLOATS = 9;
const COATS = ['#c8452f', '#2f5f8a', '#e2a72e', '#4f7a43', '#8a3f5c', '#e9e2d0', '#33404a', '#d8763a'], HAIR = ['#2a1b12', '#5b3a1f', '#8a5a2b', '#17130f', '#b9a48a'], SKIN = ['#e8b58c', '#c98d62', '#f0c8a2'], PLAYER_COAT = '#e0662b';
// Kamera bakışları: yer, o yerin önüne göre kaydırma (sağ, yukarı) ve ekrana sığacak en ile boy.
const VIEWS = { market: { wide: 21.5, tall: 34 }, shop: { place: 'shop', side: .45, up: 1.2, wide: 9.6, tall: 6 }, storage: { place: 'storage', side: 0, up: .6, wide: 7.6, tall: 5.4 }, season: { place: 'season', side: 0, up: 1.2, wide: 8, tall: 5.8 } };
const CAST = [['tombik', 'shop', -3.35, .9], ['fiyaka', 'storage', 3.6, 1.2], ['hesna', 'season', -2.75, 1.7], ['telas', 'season', 2.75, 1.7]], TEA = ['shop', 3.75, .5];
const dice = seed => () => { seed = seed * 16807 % 2147483647; return seed / 2147483647; }, ease = t => t < .5 ? 4 * t ** 3 : 1 - (2 - 2 * t) ** 3 / 2;

export function openTown(stage, { layout, model, onTap }) {
  const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: false }), ratio = Math.min(devicePixelRatio, 2);
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap; renderer.toneMapping = THREE.NeutralToneMapping;
  const scene = new THREE.Scene(), camera = new THREE.OrthographicCamera(-1, 1, 1, -1, 1, 170), sun = new THREE.DirectionalLight('#ffe9c4', 3.1), mid = layout.middle;
  scene.background = new THREE.Color('#8fb865'); sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.normalBias = .04; sun.shadow.bias = -.0004;
  scene.add(sun, sun.target, new THREE.HemisphereLight('#dcecff', '#a99c6a', 1.7));
  const paint = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: .88 }), cloth = new THREE.MeshStandardMaterial({ roughness: .9 }), places = new Map(layout.places.map(p => [p.id, p])), geometries = new Map();

  function geometry(name) {
    if (geometries.has(name)) return geometries.get(name);
    const bytes = model(name), data = new Float32Array(bytes.slice().buffer), count = data.length / FLOATS, position = new Float32Array(count * 3), normal = new Float32Array(count * 3), color = new Float32Array(count * 3), linear = v => v < .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4;
    for (let i = 0; i < count; i++) for (let k = 0; k < 3; k++) { position[i * 3 + k] = data[i * FLOATS + k]; normal[i * 3 + k] = data[i * FLOATS + 3 + k]; color[i * 3 + k] = linear(data[i * FLOATS + 6 + k]); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(position, 3)); g.setAttribute('normal', new THREE.BufferAttribute(normal, 3)); g.setAttribute('color', new THREE.BufferAttribute(color, 3)); geometries.set(name, g); return g;
  }
  const solid = (name, x = 0, y = 0, z = 0, turn = 0, scale = 1) => { const m = new THREE.Mesh(geometry(name), paint); m.castShadow = m.receiveShadow = true; m.position.set(x, y, z); m.rotation.y = turn; m.scale.setScalar(scale); return m; };
  /** Yapının kendi (sağ, yukarı, ön) noktasını mahalledeki yerine çevirir. */
  const spot = (id, a, y, f) => { const p = places.get(id), s = Math.sin(p.turn), c = Math.cos(p.turn); return [p.x + a * c + f * s, y, p.z - a * s + f * c]; };

  // ------------------------------------------------------------ küçük resimler

  const thumbs = {};
  function thumb(name) {
    if (thumbs[name]) return thumbs[name];
    const s = new THREE.Scene(), c = new THREE.OrthographicCamera(-1, 1, 1, -1, .1, 60), light = new THREE.DirectionalLight('#fff0d4', 3.2), m = new THREE.Mesh(geometry(name), paint), isCast = name.startsWith('cast:');
    light.position.set(-4, 8, 6); s.add(light, new THREE.HemisphereLight('#e8f2ff', '#b9ab7c', 2), m);
    const box = new THREE.Box3().setFromObject(m), size = box.getSize(new THREE.Vector3()).length(), center = box.getCenter(new THREE.Vector3());
    // Eşlikçilerin resmi portredir: yalnızca yüz görünür.
    const reach = isCast ? .62 : size * .47; if (isCast) center.set(0, 1.28, .1);
    Object.assign(c, { left: -reach, right: reach, top: reach, bottom: -reach }); c.position.copy(center).add(new THREE.Vector3(isCast ? 3 : 8, isCast ? 2.4 : 9, 12)); c.lookAt(center); c.updateProjectionMatrix();
    renderer.setPixelRatio(1); renderer.setSize(208, 208, false); renderer.setClearColor(0, 0); renderer.shadowMap.enabled = false; renderer.render(s, c); thumbs[name] = renderer.domElement.toDataURL(); renderer.shadowMap.enabled = true;
    W = 0; arrange(); return thumbs[name];
  }

  // ------------------------------------------------------------ mahalle

  const m4 = new THREE.Matrix4(), v3 = new THREE.Vector3(); let W = 0, H = 0, time = 0, last = 0, view = 'market', insets = { top: 100, bottom: 0 }, flight = 1, isAsleep = false;
  scene.add(solid('streets')); for (const p of layout.places) scene.add(solid('place:' + p.id, p.x, 0, p.z, p.turn));
  { const [x, , z] = spot(TEA[0], TEA[1], 0, TEA[2]); scene.add(solid('tea-table', x, 0, z, Math.PI / 4)); }
  const cast = Object.fromEntries(CAST.map(([id, place, a, f]) => { const [x, , z] = spot(place, a, 0, f), m = solid('cast:' + id, x, 0, z, places.get(place).turn, 1.12); scene.add(m); return [id, m]; }));
  const shops = layout.places.filter(p => !p.landmark), COUNT = WALKERS + MAX_QUEUE * shops.length + SHOPPERS + layout.podium.length, r = dice(97), tint = new THREE.Color();
  const people = ['person-body', 'person-head', 'person-hair'].map(name => { const g = geometry(name).clone(); g.deleteAttribute('color'); const m = new THREE.InstancedMesh(g, cloth, COUNT); m.castShadow = true; m.frustumCulled = false; scene.add(m); return m; });
  const dress = (i, coat) => { people[0].setColorAt(i, tint.set(coat ?? COATS[i * 5 % COATS.length])); people[1].setColorAt(i, tint.set(SKIN[i % 3])); people[2].setColorAt(i, tint.set(HAIR[i * 3 % HAIR.length])); }; for (let i = 0; i < COUNT; i++) dress(i);
  const crates = new THREE.InstancedMesh(geometry('crate'), paint, MAX_CRATES * shops.length); crates.castShadow = crates.receiveShadow = true; crates.frustumCulled = false; scene.add(crates);
  const walkers = Array.from({ length: WALKERS }, (_, i) => ({ isAlongX: i % 2 === 0, line: (Math.floor(r() * 5) - .5) * layout.block + (r() < .5 ? -1.4 : 1.4), at: r() * 50 - 7, speed: (.8 + r() * .7) * (r() < .5 ? 1 : -1), phase: r() * 6 }));
  const smoke = Array.from({ length: 5 }, (_, i) => { const m = new THREE.Mesh(new THREE.SphereGeometry(.34, 10, 8), new THREE.MeshStandardMaterial({ color: '#f4efe4', transparent: true, roughness: 1 })); m.userData.t = i / 5; scene.add(m); return m; });
  const queues = {}, goods = new THREE.Group(), shoppers = []; scene.add(goods); let podium = [], speaker = null, speakAt = 0;
  const hide = i => { m4.makeScale(0, 0, 0); for (const mesh of people) mesh.setMatrixAt(i, m4); }, put = (i, x, y, z, turn = 0, scale = 1) => { m4.makeRotationY(turn); m4.scale(v3.setScalar(scale)); m4.setPosition(x, y, z); for (const mesh of people) mesh.setMatrixAt(i, m4); };

  /** Kasa sayısı arzı, kuyruk talebi gösterir. */
  function setMarket(products) {
    shops.forEach((shop, k) => {
      const p = products.find(item => item.id === shop.id), days = p.supply / Math.max(1, p.demand), count = p.supply ? clamp(Math.round(days * CRATES_PER_DAY_OF_DEMAND), 1, MAX_CRATES) : 0;
      queues[shop.id] = clamp(Math.round(MAX_QUEUE / 2 / Math.max(.4, days)), 1, MAX_QUEUE);
      for (let i = 0; i < MAX_CRATES; i++) { const [x, , z] = spot(shop.id, -2.9 + i % 2 * .8, 0, .6 + Math.floor(i % 4 / 2) * .8); m4.makeRotationY((i * 7 % 5 - 2) * .06); m4.setPosition(x, Math.floor(i / 4) * .5, z); if (i >= count) m4.makeScale(0, 0, 0); crates.setMatrixAt(k * MAX_CRATES + i, m4); }
    }); crates.instanceMatrix.needsUpdate = true;
  }
  const PILE = [[-.3, 0, .22], [.3, 0, .22], [-.3, 0, -.28], [.3, 0, -.28], [0, .42, 0], [0, .84, 0]];
  /** Tezgâhtaki ilanlar ve depodaki mallar adetleri kadar görünür. */
  function setGoods(listings, inventory) {
    goods.clear();
    listings.slice(0, layout.stall.length).forEach((item, k) => { const s = layout.stall[k]; for (let i = 0; i < Math.min(3, item.quantity); i++) { const [x, y, z] = spot('shop', s.x + (i - (Math.min(3, item.quantity) - 1) / 2) * .46, s.y, s.z + (i % 2 ? -.12 : .1)); goods.add(solid('good:' + item.product, x, y, z, places.get('shop').turn, .56)); } });
    inventory.slice(0, layout.depot.length).forEach((item, k) => { const s = layout.depot[k]; for (let i = 0; i < Math.min(PILE.length, item.quantity); i++) { const [a, up, f] = item.quantity === 1 ? [0, 0, 0] : PILE[i], [x, y, z] = spot('storage', s.x + a, s.y + up, s.z + f); goods.add(solid('good:' + item.id, x, y, z, places.get('storage').turn + i * .3, item.quantity === 1 ? .95 : .6)); } });
  }
  function setPodium(traders) { podium = traders.slice(0, layout.podium.length); podium.forEach((t, k) => dress(COUNT - layout.podium.length + k, t.me ? PLAYER_COAT : COATS[(k * 3 + 1) % COATS.length])); for (const mesh of people) mesh.instanceColor.needsUpdate = true; }

  // ------------------------------------------------------------ kamera

  const eye = { x: mid, y: 0, z: mid, view: 21.5, lift: 0 }, from = { ...eye }, to = { ...eye };
  function arrange() {
    const w = stage.clientWidth, h = stage.clientHeight; if (!w || !h) return; const isResized = w !== W || h !== H; W = w; H = h;
    if (isResized) { renderer.setPixelRatio(ratio); renderer.setSize(W, H, false); }
    const v = VIEWS[view], free = Math.max(120, H - insets.top - insets.bottom), size = Math.max(v.wide, v.tall * W / free), [x, , z] = v.place ? spot(v.place, v.side, 0, 0) : [mid + 2.2, 0, mid + 2.2];
    // Odak, üst çubukla alt pencere arasında kalan boşluğun ortasına gelir.
    Object.assign(to, { x, y: v.up ?? 0, z, view: size, lift: (insets.top - insets.bottom) / 2 / W * size }); if (isResized) { Object.assign(eye, to); flight = 1; } aim();
  }
  function aim() {
    const tall = eye.view * H / W; Object.assign(camera, { left: -eye.view / 2, right: eye.view / 2, top: tall / 2 + eye.lift, bottom: -tall / 2 + eye.lift });
    camera.position.set(eye.x + SIDE * DISTANCE, eye.y + Math.sin(TILT) * DISTANCE, eye.z + SIDE * DISTANCE); camera.lookAt(eye.x, eye.y, eye.z); camera.updateProjectionMatrix(); camera.updateMatrixWorld();
    // Gölge haritası bakılan yere sığdırılır; yakın çekimde gölgeler keskin kalır.
    const reach = clamp(eye.view * 1.15, 11, 30); sun.position.set(eye.x - 26, 34, eye.z + 4); sun.target.position.set(eye.x, 0, eye.z); if (sun.shadow.camera.right !== reach) { Object.assign(sun.shadow.camera, { left: -reach, right: reach, top: reach, bottom: -reach, near: 1, far: 95 }); sun.shadow.camera.updateProjectionMatrix(); }
  }
  function look(next, nextInsets) { view = next; insets = nextInsets; Object.assign(from, eye); arrange(); if (calm) Object.assign(eye, to), aim(); else flight = 0; }
  /** Mahalledeki bir noktanın ekrandaki yeri (sahnenin sol üstüne göre). */
  function toScreen([x, y, z]) { v3.set(x, y, z).project(camera); return { x: (v3.x + 1) / 2 * W, y: (1 - v3.y) / 2 * H }; }

  // ------------------------------------------------------------ hareket

  function step(dt) {
    time += dt;
    walkers.forEach((w, i) => { w.at += w.speed * dt; if (w.at > 43) w.at = -7; if (w.at < -7) w.at = 43; const y = Math.abs(Math.sin(time * 7 * Math.abs(w.speed) + w.phase)) * .09, turn = w.speed > 0 ? 0 : Math.PI; w.isAlongX ? put(i, w.at, y, w.line, turn + Math.PI / 2) : put(i, w.line, y, w.at, turn); });
    shops.forEach((shop, k) => { for (let i = 0; i < MAX_QUEUE; i++) { const id = WALKERS + k * MAX_QUEUE + i; if (i >= queues[shop.id]) { hide(id); continue; } const [x, , z] = spot(shop.id, .5 + i % 2 * .16 + Math.max(0, i - 3) * .5, 0, 2.3 + Math.min(i, 3) * .52); put(id, x, Math.max(0, Math.sin(time * 2.4 + i * 1.9 + k)) * .05, z, shop.turn + Math.PI); } });
    // Satışta tezgâha gelen müşteri: yaklaşır, malı alır, gider.
    const base = COUNT - layout.podium.length - SHOPPERS; for (let i = 0; i < SHOPPERS; i++) { const s = shoppers[i]; if (!s || (s.t += dt / 3.4) >= 1) { shoppers[i] = null; hide(base + i); continue; } const t = s.t, a = t < .35 ? 1 - t / .35 : t < .6 ? 0 : -(t - .6) / .4, [x, , z] = spot('shop', s.slot + a * 4.4, 0, 2.55 + Math.abs(a) * 1.5), turn = places.get('shop').turn + (t < .35 ? -Math.PI / 2 : t < .6 ? Math.PI : -Math.PI / 2); put(base + i, x, Math.abs(Math.sin(time * 9)) * (a ? .1 : .03), z, turn, 1.25); }
    layout.podium.forEach((s, k) => { const id = COUNT - layout.podium.length + k; if (!podium[k]) return hide(id); const [x, y, z] = spot('season', s.x, s.y, s.z); put(id, x, y + (podium[k].me || k === 0 ? Math.abs(Math.sin(time * 3 + k)) * .12 : 0), z, places.get('season').turn, 1.45); });
    for (const mesh of people) mesh.instanceMatrix.needsUpdate = true;
    for (const [id, m] of Object.entries(cast)) { const isTalking = id === speaker, beat = Math.sin(time * (isTalking ? 9 : 2.2) + id.length); m.position.y = isTalking ? Math.abs(beat) * .1 : 0; m.scale.set(1.12 - beat * .012, 1.12 + beat * (isTalking ? .035 : .016), 1.12 - beat * .012); m.rotation.y = Math.PI / 4 + Math.sin(time * .7 + id.length) * .14; }
    const [sx, , sz] = spot('ekmek', 1.2, 0, -1); for (const s of smoke) { s.userData.t = (s.userData.t + dt * .16) % 1; const t = s.userData.t; s.position.set(sx + t * 1.1, 5.2 + t * 2.6, sz - t * .4); s.scale.setScalar(.35 + t); s.material.opacity = .75 * (1 - t); }
  }
  let onMove = null;
  // 30 kare yeter: telefon ısınmasın.
  function frame(now) {
    requestAnimationFrame(frame); if (isAsleep || now - last < FRAME_MS) return; const dt = Math.min(.1, (now - last) / 1000); last = now;
    if (flight < 1) { flight = Math.min(1, flight + dt / FLIGHT_SECONDS); const t = ease(flight); for (const k of Object.keys(eye)) eye[k] = from[k] + (to[k] - from[k]) * t; aim(); onMove?.(); }
    if (!calm) step(dt); renderer.render(scene, camera);
  }
  stage.append(renderer.domElement);
  const TARGETS = [...layout.places.map(p => [p.id, [p.x, 1.4, p.z]]), ['link', spot(TEA[0], TEA[1], .8, TEA[2])], ...CAST.map(([id, place, a, f]) => ['cast:' + id, spot(place, a, .9, f)])];
  renderer.domElement.addEventListener('click', event => { const b = renderer.domElement.getBoundingClientRect(), x = event.clientX - b.left, y = event.clientY - b.top; let best = null, near = view === 'market' ? 80 : 62; for (const [id, point] of TARGETS) { if (view === 'market' && !places.has(id)) continue; const s = toScreen(point), d = Math.hypot(s.x - x, s.y - y); if (d < near) { near = d; best = id; } } if (best) onTap(best); });
  new ResizeObserver(() => { arrange(); onMove?.(); }).observe(stage);
  for (const s of shops) queues[s.id] = 3; arrange(); step(.01); requestAnimationFrame(frame);

  return {
    thumb, setMarket, setGoods, setPodium, look, info: renderer.info, set onMove(f) { onMove = f; }, sleep(value) { isAsleep = value; }, refresh() { if (calm) step(.01); },
    speak(id) { speaker = id; }, sell(slot) { const i = shoppers.findIndex(s => !s), k = i < 0 ? shoppers.length : i; if (k < SHOPPERS) shoppers[k] = { t: 0, slot: layout.stall[Math.max(0, slot)]?.x ?? 0 }; },
    signOf: id => toScreen([places.get(id).x, places.get(id).sign, places.get(id).z]), stallTag: k => toScreen(spot('shop', layout.stall[k].x, layout.stall[k].y - .42, layout.stall[k].z + .62)), depotTag: k => toScreen(spot('storage', layout.depot[k].x, 0, layout.depot[k].z + .8)), podiumTag: k => toScreen(spot('season', layout.podium[k].x, layout.podium[k].y + (k ? 1.8 : 2.35), layout.podium[k].z)), linkTag: () => toScreen(spot(TEA[0], TEA[1], 1.5, TEA[2])), placeAt: id => toScreen([places.get(id).x, 1.4, places.get(id).z]),
  };
}
