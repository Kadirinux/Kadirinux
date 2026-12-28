// Stand-up sahnesi: sabit mekan + sabit karakter ("Kerem"). Tüm stand-up videolarında bu dosya yeniden kullanılacak.
import * as THREE from 'three';
const q = new URLSearchParams(location.search);
const TL = await (await fetch('timeline.json')).json();
const LIP = await (await fetch('lip.json')).json();
const FPS = TL.fps, LOOK = TL.look || {};
await Promise.all(['800 150px Poppins', '700 104px Poppins'].map((f) => document.fonts.load(f, 'STAND-UPfulia')));
const W = +(q.get('w') || 1080), H = +(q.get('h') || 1920);

const V = (x, y, z) => new THREE.Vector3(x, y, z);
function rng(seed) { return () => { seed |= 0; seed = (seed + 0x6D2B79F5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }
function canvasTex(w, h, draw, repeat) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  if (repeat) { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(...repeat); } return t;
}
const renderer = new THREE.WebGLRenderer({ antialias: false, preserveDrawingBuffer: true });
renderer.setPixelRatio(1); renderer.setSize(W, H);
renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping; renderer.toneMappingExposure = 1.05;
document.body.appendChild(renderer.domElement);
const scene = new THREE.Scene(); scene.background = new THREE.Color(0x0c0709);
scene.fog = new THREE.Fog(0x0c0709, 7, 16);

const M = (color, rough = 0.6, extra = {}) => new THREE.MeshStandardMaterial({ color, roughness: rough, metalness: 0, ...extra });
function add(geo, mat, o = {}) {
  const m = new THREE.Mesh(geo, mat); if (o.p) m.position.set(...o.p); if (o.s) m.scale.set(...o.s); if (o.r) m.rotation.set(...o.r);
  m.castShadow = o.cast !== false; m.receiveShadow = o.recv !== false; (o.parent || scene).add(m); return m;
}
const sph = (r) => new THREE.SphereGeometry(r, 32, 20);
// İki nokta arasına kapsül (uzuv)
function limb(a, b, r, mat, parent) {
  const d = b.clone().sub(a), len = d.length();
  const m = new THREE.Mesh(new THREE.CapsuleGeometry(r, Math.max(0.001, len - 2 * r), 8, 16), mat);
  m.position.copy(a).add(b).multiplyScalar(0.5); m.quaternion.setFromUnitVectors(V(0, 1, 0), d.normalize());
  m.castShadow = true; m.receiveShadow = true; (parent || scene).add(m); return m;
}

// ================= MEKAN =================
function brickDraw(bump) { return (x, w, h) => {
  const r = rng(4), g = rng(8); x.fillStyle = bump ? '#303030' : '#3a2a26'; x.fillRect(0, 0, w, h);
  const bw = 128, bh = 56;
  for (let row = 0; row * bh < h; row++) for (let c = -1; c * bw < w; c++) {
    const ox = (row % 2) * bw / 2, k = 0.62 + r() * 0.5, hot = r(), X = c * bw + ox + 4, Y = row * bh + 4, bX = bw - 8 - r() * 3, bY = bh - 8 - r() * 2;
    const col = hot > 0.9 ? [96, 52, 44] : [168, 66, 48];
    x.fillStyle = bump ? `rgb(${150 + r() * 70 | 0},0,0)`.replace(/rgb\((\d+),0,0\)/, 'rgb($1,$1,$1)') : `rgb(${col.map((v) => Math.min(255, v * k) | 0)})`;
    x.beginPath(); x.roundRect(X, Y, bX, bY, 5); x.fill();
    for (let i = 0; i < 46; i++) { const d = g() > 0.5; x.fillStyle = d ? `rgba(0,0,0,${0.05 + g() * 0.16})` : `rgba(255,${bump ? 255 : 190},${bump ? 255 : 160},${0.03 + g() * 0.09})`; const s = 1 + g() * 7; x.fillRect(X + g() * (bX - s), Y + g() * (bY - 4), s, 1 + g() * 4); }
    if (!bump) { x.fillStyle = 'rgba(255,200,170,0.10)'; x.fillRect(X + 3, Y + 1, bX - 6, 3); x.fillStyle = 'rgba(0,0,0,0.28)'; x.fillRect(X + 3, Y + bY - 5, bX - 6, 4); }
  } }; }
const brick = canvasTex(2048, 1008, brickDraw(false), [3.2, 2.8]), brickB = canvasTex(2048, 1008, brickDraw(true), [3.2, 2.8]); brickB.colorSpace = THREE.NoColorSpace;
const wall = add(new THREE.PlaneGeometry(14, 6), M(0xffffff, 0.88, { map: brick, bumpMap: brickB, bumpScale: 3 }), { p: [0, 2.6, -2.4], cast: false });
// ahşap: tahta araları + damar çizgileri + budak
const wood = canvasTex(1024, 1024, (x, w, h) => {
  const r = rng(9), n = 8, ph = h / n;
  for (let i = 0; i < n; i++) {
    const b = 0.75 + r() * 0.45, off = r() * w; x.fillStyle = `rgb(${134 * b | 0},${82 * b | 0},${46 * b | 0})`; x.fillRect(0, i * ph, w, ph);
    for (let j = 0; j < 26; j++) { const y0 = i * ph + r() * ph, a = 1 + r() * 4, f = 0.004 + r() * 0.008, p = r() * 6; x.strokeStyle = `rgba(${r() > 0.3 ? '45,22,8' : '220,160,100'},${0.08 + r() * 0.22})`; x.lineWidth = 0.7 + r() * 1.8; x.beginPath(); for (let q = 0; q <= w; q += 16) x.lineTo(q, Math.min((i + 1) * ph - 3, Math.max(i * ph + 3, y0 + a * Math.sin(q * f + p)))); x.stroke(); }
    x.strokeStyle = 'rgba(40,18,6,0.55)'; for (let k = 1; k < 4; k++) { x.lineWidth = 1.5; x.beginPath(); x.ellipse(off, (i + 0.5) * ph, k * 9, k * 5, 0, 0, 7); x.stroke(); }
    x.fillStyle = 'rgba(12,5,2,0.9)'; x.fillRect(0, i * ph - 2, w, 4); x.fillRect((off + w / 2) % w, i * ph, 4, ph);
  }
}, [2.2, 1.3]);
add(new THREE.BoxGeometry(7, 0.3, 4.2), M(0xffffff, 0.42, { map: wood, bumpMap: wood, bumpScale: 1.2 }), { p: [0, -0.15, -0.1] });
add(new THREE.BoxGeometry(14, 0.1, 10), M(0x120a0a, 0.9), { p: [0, -0.35, 3], cast: false });
// kadife perdeler
const velvet = canvasTex(512, 512, (x, w, h) => { const r = rng(31); x.fillStyle = '#6a0f1e'; x.fillRect(0, 0, w, h); for (let i = 0; i < 9000; i++) { x.fillStyle = r() > 0.5 ? 'rgba(255,120,130,0.05)' : 'rgba(0,0,0,0.10)'; x.fillRect(r() * w, r() * h, 1, 4 + r() * 14); } }, [2, 4]);
const velvetM = new THREE.MeshPhysicalMaterial({ map: velvet, roughness: 0.95, sheen: 0.8, sheenRoughness: 0.45, sheenColor: new THREE.Color(0xa02838), side: THREE.DoubleSide });
function drape(w, h, folds, seed) {
  const g = new THREE.PlaneGeometry(w, h, 150, 24), p = g.attributes.position, r = rng(seed), ph = r() * 6;
  for (let i = 0; i < p.count; i++) { const u = p.getX(i) / w, v = p.getY(i) / h + 0.5; p.setZ(i, (0.10 + 0.05 * (1 - v)) * Math.sin(u * folds * 6.283 + ph + 0.5 * Math.sin(u * 9 + v * 1.5)) + 0.03 * Math.sin(u * folds * 14 + v * 2)); }
  g.computeVertexNormals(); return g;
}
for (const sx of [-1, 1]) add(drape(1.9, 5.2, 7, 5 + sx), velvetM, { p: [sx * 2.75, 2.45, -1.85] });
add(drape(8, 0.75, 22, 3), velvetM, { p: [0, 4.95, -1.7] });
// neon tabela (yazı: STAND-UP)
const neon = canvasTex(1024, 256, (x, w, h) => {
  x.clearRect(0, 0, w, h); x.font = '800 150px Poppins, Arial Black, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.shadowColor = '#ff3d8b'; x.shadowBlur = 50; x.strokeStyle = '#ff7ab3'; x.lineWidth = 12; x.strokeText('STAND-UP', w / 2, h / 2);
  x.shadowBlur = 20; x.strokeStyle = '#fff1f7'; x.lineWidth = 4; x.strokeText('STAND-UP', w / 2, h / 2);
});
add(new THREE.PlaneGeometry(3.6, 0.9), new THREE.MeshBasicMaterial({ map: neon, color: new THREE.Color(1.5, 1.5, 1.5), transparent: true, toneMapped: false }), { p: [0, 3.85, -2.35], cast: false });
const neon2 = canvasTex(512, 160, (x, w, h) => {
  x.clearRect(0, 0, w, h); x.font = '700 118px Poppins, Arial, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.shadowColor = '#00b8e6'; x.shadowBlur = 22; x.strokeStyle = '#19c8ee'; x.lineWidth = 8; x.strokeText('fulia', w / 2, h / 2);
  x.shadowBlur = 14; x.shadowBlur = 0; x.strokeStyle = '#c9f7ff'; x.lineWidth = 2.5; x.strokeText('fulia', w / 2, h / 2);
});
add(new THREE.PlaneGeometry(1.75, 0.55), new THREE.MeshBasicMaterial({ map: neon2, color: new THREE.Color(1.25, 1.25, 1.25), transparent: true, toneMapped: false }), { p: [0, 3.22, -2.33], cast: false });
const glowC = canvasTex(256, 256, (x) => { const g = x.createRadialGradient(128, 128, 0, 128, 128, 128); g.addColorStop(0, 'rgba(255,60,140,0.55)'); g.addColorStop(1, 'rgba(255,60,140,0)'); x.fillStyle = g; x.fillRect(0, 0, 256, 256); });
add(new THREE.PlaneGeometry(6, 2.6), new THREE.MeshBasicMaterial({ map: glowC, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }), { p: [0, 3.85, -2.3], cast: false });
const nPink = new THREE.PointLight(0xff3d8b, 9, 4.5, 1.6); nPink.position.set(0, 3.8, -1.9); scene.add(nPink);
const nCyan = new THREE.PointLight(0x3de0ff, 1.6, 2.2, 1.6); nCyan.position.set(0, 3.25, -2.0); scene.add(nCyan);
// duvar lambaları
for (const sx of [-1, 1]) for (const y of [1.9]) {
  add(sph(0.09), new THREE.MeshBasicMaterial({ color: 0xffd9a0, toneMapped: false }), { p: [sx * 1.9, y, -2.3], cast: false });
  const pl = new THREE.PointLight(0xffb36a, 2.2, 4.5); pl.position.set(sx * 1.9, y, -2.0); scene.add(pl);
}
// tabure + su bardağı + havlu
const stoolG = new THREE.Group(); stoolG.position.set(1.55, 0, -0.4); scene.add(stoolG);
add(new THREE.CylinderGeometry(0.22, 0.22, 0.07, 28), M(0x222222, 0.5), { p: [0, 0.78, 0], parent: stoolG });
for (const a of [0, 2.1, 4.2]) add(new THREE.CylinderGeometry(0.018, 0.018, 0.78, 8), M(0x888888, 0.3, { metalness: 0.8 }), { p: [Math.cos(a) * 0.14, 0.39, Math.sin(a) * 0.14], r: [Math.sin(a) * 0.06, 0, -Math.cos(a) * 0.06], parent: stoolG });
add(new THREE.CylinderGeometry(0.045, 0.036, 0.13, 20), new THREE.MeshStandardMaterial({ color: 0xcfe8ff, transparent: true, opacity: 0.5, roughness: 0.05 }), { p: [-0.07, 0.885, 0.02], parent: stoolG });
add(new THREE.BoxGeometry(0.2, 0.025, 0.12), M(0xf1f1ea, 0.9), { p: [0.08, 0.83, -0.04], r: [0, 0.4, 0], parent: stoolG });
// mikrofon sehpası (boşta)
const sg = new THREE.Group(); sg.position.set(-1.5, 0, -0.55); scene.add(sg);
add(new THREE.CylinderGeometry(0.2, 0.22, 0.03, 24), M(0x111111, 0.4, { metalness: 0.6 }), { p: [0, 0.015, 0], parent: sg });
add(new THREE.CylinderGeometry(0.014, 0.014, 1.5, 10), M(0x9a9a9a, 0.25, { metalness: 0.9 }), { p: [0, 0.76, 0], parent: sg });
add(new THREE.CapsuleGeometry(0.03, 0.1, 6, 12), M(0x111111, 0.4), { p: [0, 1.56, 0], parent: sg });
// seyirci silüetleri: iki sıra, siyah
const rr = rng(21); const AUD = []; const silM = new THREE.MeshBasicMaterial({ color: 0x050305 });
for (const [n, z0, y0, sp] of [[9, 2.75, 0.30, 0.62], [8, 3.5, 0.36, 0.60]]) for (let i = 0; i < n; i++) {
  const x = (i - (n - 1) / 2) * sp + (rr() - 0.5) * 0.18, z = z0 + rr() * 0.25, y = y0 + rr() * 0.13, hr = 0.125 + rr() * 0.02;
  const g = new THREE.Group(); g.position.set(x, y, z); scene.add(g);
  const o = { parent: g, cast: false, recv: false }; add(sph(hr), silM, { ...o, s: [0.92, 1.12, 1] });
  const k = i % 4; if (k === 0) add(sph(hr * 1.12), silM, { ...o, p: [0, 0.03, 0.03] }); if (k === 1) add(sph(0.06), silM, { ...o, p: [0, hr + 0.05, 0.05] }); if (k === 3) for (let j = 0; j < 9; j++) add(sph(0.05), silM, { ...o, p: [Math.cos(j * 0.4) * hr, Math.sin(j * 0.4) * hr, 0.02] });
  add(new THREE.CapsuleGeometry(0.17, 0.26, 6, 14), silM, { ...o, p: [0, -0.33, 0], r: [0, 0, Math.PI / 2] }); add(new THREE.CylinderGeometry(0.05, 0.07, 0.14, 12), silM, { ...o, p: [0, -0.16, 0] });
  AUD.push({ g, y, x, ph: rr() * 6.28, fr: 9 + rr() * 5 });
}

// ================= KARAKTER: KEREM =================
const SKIN = 0xe9b58c, HAIR = 0x34200f, JACKET = 0xe0a21f, TEE = 0x1f7f86, PANTS = 0x2b3550, SHOE = 0xd2cec6;
const KP = new THREE.Group(); KP.position.set(0, 0.55, 0); scene.add(KP);
const K = new THREE.Group(); K.position.set(0, -0.55, 0); KP.add(K);
const skin = M(SKIN, 0.55), hair = M(HAIR, 0.85), jacket = M(JACKET, 0.8), tee = M(TEE, 0.8);
const HP = new THREE.Group(); HP.position.set(0, 1.34, 0); K.add(HP);
const HG = new THREE.Group(); HG.position.set(0, -1.34, 0); HP.add(HG);
const eyeW = [], pupL = [], hiL = [], brows = [], lids = [];
// kafa
const HY = 1.62;
add(sph(0.34), skin, { p: [0, HY, 0], s: [1, 1.05, 1], parent: HG });
// kulaklar
for (const sx of [-1, 1]) add(sph(0.065), skin, { p: [sx * 0.335, HY - 0.02, -0.02], s: [0.6, 1, 0.9], parent: HG });
// saç: kıvırcık tutamlar; şapka takılınca üst tutamlar gizlenir
const hr = rng(77), curls = []; const hair2 = M(0x3d2517, 0.7);
const curl = (x, y, z, r, m) => { const c = add(sph(r), m || hair, { p: [x, y + HY, z], s: [1, 0.9 + hr() * 0.25, 1], r: [hr(), hr(), hr()], parent: HG }); curls.push({ c, y, r }); };
for (let i = 0; i < 170; i++) {
  const u = (i + 0.5) / 170, ph = Math.acos(1 - 1.25 * u), th = i * 2.39996, R = 0.335 + hr() * 0.045, rad = 0.052 + hr() * 0.034;
  const x = Math.sin(ph) * Math.cos(th) * R, y = Math.cos(ph) * R * 1.06, z = Math.sin(ph) * Math.sin(th) * R - 0.03;
  if (z > 0.08 && y < 0.31) continue; if (z > -0.02 && y < 0.05) continue;
  curl(x, y, z, rad, hr() > 0.72 ? hair2 : hair);
}
for (const [x, y, z, r] of [[0.12, 0.365, 0.14, 0.08], [0.03, 0.385, 0.16, 0.075], [-0.07, 0.37, 0.15, 0.08], [-0.16, 0.335, 0.13, 0.072], [0.2, 0.315, 0.11, 0.07], [0.27, 0.25, 0.07, 0.065], [-0.24, 0.28, 0.08, 0.065], [0.07, 0.42, 0.08, 0.08], [-0.05, 0.43, 0.05, 0.08]]) curl(x, y, z, r);
// aksesuarlar
const HATS = {}; const mkHat = (n) => { const g = new THREE.Group(); g.position.set(0, HY + 0.235, -0.04); g.rotation.x = -0.17; HG.add(g); g.visible = false; HATS[n] = g; return g; };
{ const g = mkHat('kavuk'), wrapM = M(0xcfc8b8, 0.95), red = M(0x9c2230, 0.75);
  add(new THREE.SphereGeometry(0.33, 36, 20, 0, 6.2832, 0, Math.PI / 2), red, { p: [0, 0.10, 0], s: [1, 1.25, 1], parent: g });
  for (let i = 0; i < 4; i++) add(new THREE.TorusGeometry(0.335 - i * 0.012, 0.075, 14, 48), wrapM, { p: [0, 0.02 + i * 0.062, 0], r: [Math.PI / 2 + (i % 2 ? 0.10 : -0.08), (i % 2 ? 0.09 : -0.07), 0], parent: g });
  add(sph(0.03), M(0xd8a531, 0.4), { p: [0, 0.52, 0], parent: g }); }
{ const g = mkHat('kasket'), m = M(0x5b5a55, 0.95), m2 = M(0x3f3e3b, 0.95);
  add(new THREE.SphereGeometry(0.40, 36, 20, 0, 6.2832, 0, Math.PI / 2), m, { p: [0, 0.0, -0.02], s: [1, 0.72, 1.05], parent: g }); add(new THREE.CylinderGeometry(0.385, 0.375, 0.07, 36), m2, { p: [0, 0.0, 0], parent: g });
  add(new THREE.CylinderGeometry(0.25, 0.25, 0.025, 32), m2, { p: [0, -0.035, 0.37], r: [0.30, 0, 0], s: [1.05, 1.3, 0.75], parent: g, cast: false }); add(sph(0.025), m2, { p: [0, 0.29, -0.02], parent: g }); }
{ const g = mkHat('bere'), m = M(0x2f7d4f, 1), m2 = M(0xc9bfa8, 1);
  add(new THREE.SphereGeometry(0.385, 36, 20, 0, 6.2832, 0, Math.PI / 2), m, { p: [0, 0.03, 0], s: [1, 0.98, 1], parent: g });
  add(new THREE.TorusGeometry(0.365, 0.052, 14, 48), m2, { p: [0, 0.02, 0], r: [Math.PI / 2, 0, 0], parent: g }); add(sph(0.075), m2, { p: [0, 0.45, 0], parent: g }); }
function setHat(n) { for (const k in HATS) HATS[k].visible = k === n; for (const { c, y } of curls) c.visible = !n || y < 0.13; }
// yüz
const eyeM = M(0xffffff, 0.3), pupM = M(0x120a08, 0.2);
for (const sx of [-1, 1]) {
  { const lg = new THREE.Group(); lg.position.set(sx * 0.125, HY + 0.045, 0.285); HG.add(lg);
    const lm = new THREE.Mesh(new THREE.SphereGeometry(0.0795, 28, 14, 0, Math.PI * 2, 0, Math.PI / 2), skin); lm.scale.set(1, 1.1, 0.74); lm.castShadow = false; lg.add(lm); lids.push(lg); }
  eyeW.push(add(sph(0.075), eyeM, { p: [sx * 0.125, HY + 0.045, 0.285], s: [1, 1.1, 0.7], parent: HG }));
  pupL.push(add(sph(0.036), pupM, { p: [sx * 0.118, HY + 0.04, 0.325], s: [1, 1, 0.6], parent: HG }));
  hiL.push(add(sph(0.011), eyeM, { p: [sx * 0.108, HY + 0.055, 0.347], parent: HG }));
  // kaşlar: havada (şaşkın/komik)
  { const bg = new THREE.Group(); HG.add(bg); const bm = new THREE.Mesh(new THREE.CapsuleGeometry(0.021, 0.11, 6, 12), M(0x2a180c, 0.85)); bm.rotation.z = Math.PI / 2; bm.castShadow = true; bg.add(bm); brows.push(bg); }
  // gözlük
  add(new THREE.TorusGeometry(0.105, 0.0125, 12, 36), M(0x151515, 0.3), { cast: false, p: [sx * 0.125, HY + 0.045, 0.352], parent: HG });
}
add(new THREE.BoxGeometry(0.06, 0.012, 0.012), M(0x151515, 0.3), { p: [0, HY + 0.06, 0.352], parent: HG }); // gözlük köprüsü
add(sph(0.058), M(0xdfa27a, 0.55), { p: [0, HY - 0.035, 0.335], s: [1, 1.15, 1], parent: HG }); // burun
// sakal + bıyık
const beard = M(0x3a2417, 0.9);
// sakal: kafa küresini saran kabuk; sınır piksel düzeyinde (discard) kesildiği için kenar pürüzsüz
{
  const bm = M(0x3a2417, 0.9);
  bm.onBeforeCompile = (sh) => {
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vLoc;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvLoc = position;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vLoc;')
      .replace('void main() {', 'void main() {\n  float bnd = -0.125 + 0.13 * smoothstep(0.15, 0.31, abs(vLoc.x)) + 0.012 * sin(vLoc.x * 90.0) * smoothstep(0.1, 0.3, abs(vLoc.x));\n  if (vLoc.z < -0.05 || vLoc.y > bnd) discard;');
  };
  const bsh = add(new THREE.SphereGeometry(0.352, 96, 64), bm, { p: [0, HY - 0.005, 0.0], s: [1.0, 1.035, 1.0], parent: HG, cast: false });
  add(sph(0.075), beard, { p: [0, HY - 0.31, 0.2], s: [0.95, 1.0, 0.8], parent: HG }); // çene ucu
}
for (const sx of [-1, 1]) add(sph(0.075), beard, { p: [sx * 0.065, HY - 0.095, 0.325], s: [1.25, 0.5, 0.6], r: [0, 0, sx * -0.25], parent: HG });
// ağız: açık konuşma
const mouth = add(sph(0.075), M(0x3a0d12, 0.5), { p: [0, HY - 0.175, 0.315], s: [1.15, 0.8, 0.55], parent: HG });
mouth.geometry = new THREE.SphereGeometry(0.075, 32, 16, 0, Math.PI * 2, Math.PI / 2, Math.PI / 2);
const mouthU = add(new THREE.SphereGeometry(0.075, 32, 16, 0, Math.PI * 2, 0, Math.PI / 2), M(0x3a0d12, 0.5), { p: [0, HY - 0.175, 0.315], parent: HG, cast: false });
const lipM = M(0xa85f4c, 0.6), lipLo = add(new THREE.TorusGeometry(0.078, 0.0125, 10, 36, Math.PI), lipM, { r: [0, 0, Math.PI], parent: HG, cast: false }), lipUp = add(new THREE.TorusGeometry(0.078, 0.011, 10, 36, Math.PI), lipM, { parent: HG, cast: false });
const tongue = add(sph(0.05), M(0xd9566a, 0.5), { p: [0, HY - 0.205, 0.322], s: [1.1, 0.45, 0.4], parent: HG }); // dil
const teeth = add(new THREE.CapsuleGeometry(0.0105, 0.078, 6, 12).rotateZ(Math.PI / 2), M(0xf4f0e6, 0.35), { cast: false, p: [0, HY - 0.137, 0.347], parent: HG }); // dişler
// boyun, gövde
add(new THREE.CylinderGeometry(0.1, 0.12, 0.16, 20), skin, { p: [0, 1.28, 0], parent: K });
add(new THREE.CapsuleGeometry(0.26, 0.36, 10, 22), jacket, { p: [0, 1.0, 0], s: [1.08, 1, 0.82], parent: K });
add(sph(0.19), tee, { p: [0, 1.05, 0.2], s: [0.82, 1.55, 0.28], parent: K }); // açık ceketin içindeki tişört
add(new THREE.TorusGeometry(0.19, 0.016, 10, 48), M(0xb87f12, 0.8), { p: [0, 1.05, 0.2], s: [0.84, 1.56, 1], parent: K }); // ceket kenarı
add(sph(0.045), M(0xf2f2f2, 0.5), { p: [0, 1.15, 0.255], s: [1, 1, 0.3], parent: K }); // tişört baskısı (gülen yüz noktası)
add(new THREE.BoxGeometry(0.46, 0.05, 0.1), M(0x151515, 0.5), { p: [0, 0.63, 0.04], parent: K }); // kemer
// kollar: iki kemikli IK (omuz-dirsek-el), her karede yeniden çözülür
const UA = 0.34, FA = 0.36, AR = 0.085;
const SHO = { R: V(0.33, 1.2, 0), L: V(-0.33, 1.2, 0) };
function armParts(fingers) {
  const up = new THREE.Mesh(new THREE.CapsuleGeometry(AR, UA - 2 * AR, 8, 16), jacket), fo = new THREE.Mesh(new THREE.CapsuleGeometry(AR * 0.92, FA - 2 * AR * 0.92, 8, 16), jacket);
  const hand = new THREE.Group(); const palm = new THREE.Mesh(sph(0.078), skin); hand.add(palm);
  if (fingers) for (const f of [[-0.04, 0.065, 0.02], [0, 0.072, 0.04], [0.04, 0.062, 0.04]]) { const m = new THREE.Mesh(sph(0.03), skin); m.position.set(...f); hand.add(m); }
  for (const m of [up, fo, palm]) { m.castShadow = true; m.receiveShadow = true; }
  K.add(up, fo, hand); return { up, fo, hand };
}
const armR = armParts(true), armL = armParts(true);
const micG = new THREE.Group(); armR.hand.add(micG);
const micBody = new THREE.Mesh(new THREE.CapsuleGeometry(0.022, 0.15, 6, 12), M(0x1a1a1a, 0.4)); micBody.position.y = 0.1; micBody.castShadow = true;
const micHead = new THREE.Mesh(sph(0.045), M(0x3a3a3e, 0.35, { metalness: 0.7 })); micHead.position.y = 0.2; micHead.castShadow = true;
micG.add(micBody, micHead); micG.rotation.set(-0.3, 0, 0.5);
const seg = (m, A, B) => { m.position.copy(A).add(B).multiplyScalar(0.5); m.quaternion.setFromUnitVectors(V(0, 1, 0), B.clone().sub(A).normalize()); };
function setArm(arm, S, T, pole) {
  const d = T.clone().sub(S); let L = d.length(); const mx = UA + FA - 0.006, mn = Math.abs(UA - FA) + 0.03;
  if (L > mx) { d.multiplyScalar(mx / L); L = mx; } if (L < mn) { d.setLength(mn); L = mn; }
  const dir = d.clone().normalize(), a = (UA * UA - FA * FA + L * L) / (2 * L), h = Math.sqrt(Math.max(0, UA * UA - a * a));
  const p = pole.clone().sub(dir.clone().multiplyScalar(pole.dot(dir))).normalize();
  const E = S.clone().add(dir.clone().multiplyScalar(a)).add(p.multiplyScalar(h)), H = S.clone().add(d);
  seg(arm.up, S, E); seg(arm.fo, E, H); arm.hand.position.copy(H);
}
const sugar = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.05, 0.05), M(0xffffff, 0.4)); sugar.castShadow = true; sugar.visible = false; scene.add(sugar);

// bacaklar: gövdeden bağımsız, iki kemikli IK + adım atma (ayaklar yerde kaymaz)
const pantsM = M(PANTS, 0.8), shoeM = M(SHOE, 0.55);
const TH = 0.31, SHN = 0.32;
const LEGS = [-1, 1].map((sx) => {
  const thigh = new THREE.Mesh(new THREE.CapsuleGeometry(0.112, TH - 0.10, 8, 20), pantsM), shin = new THREE.Mesh(new THREE.CapsuleGeometry(0.1, SHN - 0.10, 8, 20), pantsM);
  const shoe = new THREE.Group(); const sm = new THREE.Mesh(sph(0.14), shoeM); sm.scale.set(0.85, 0.55, 1.5); sm.position.z = 0.08;
  const sole = new THREE.Mesh(new THREE.BoxGeometry(0.15, 0.02, 0.3), M(0x1b1b1b, 0.7)); sole.position.set(0, -0.062, 0.08);
  for (const m of [thigh, shin, sm, sole]) { m.castShadow = true; m.receiveShadow = true; }
  shoe.add(sm, sole); scene.add(thigh, shin, shoe); return { sx, thigh, shin, shoe };
});
const pelvis = new THREE.Mesh(sph(0.2), pantsM); pelvis.scale.set(1.25, 0.62, 0.95); pelvis.castShadow = true; scene.add(pelvis);
const STRIDE = 0.24;
function footStep(b, side) {                   // gövde b kadar kaydıkça ayak sırayla adım atar
  const ph = side > 0 ? 0 : 0.5, u = b / STRIDE + ph, fl = Math.floor(u), fr = u - fl, w = Math.min(1, Math.max(0, (fr - 0.5) / 0.5)), sm = w * w * (3 - 2 * w);
  return { x: (fl + sm) * STRIDE + side * 0.17, lift: 0.075 * Math.sin(Math.PI * w) };
}
function legsUpdate(b) {
  const hipY = 0.66 - (Math.abs(b - 0) > 1e-3 ? 0 : 0);
  pelvis.position.set(b, hipY, 0);
  for (const L of LEGS) {
    const hip = V(b + L.sx * 0.13, hipY, 0), f = footStep(b, L.sx), ank = V(f.x, 0.12 + f.lift, 0.03);
    const d = ank.clone().sub(hip); let len = d.length(); const mx = TH + SHN - 0.006; if (len > mx) { d.multiplyScalar(mx / len); len = mx; }
    const dir = d.clone().normalize(), a = (TH * TH - SHN * SHN + len * len) / (2 * len), h = Math.sqrt(Math.max(0, TH * TH - a * a));
    const pole = V(0, 0.15, 1); const p = pole.sub(dir.clone().multiplyScalar(pole.dot(dir))).normalize();
    const knee = hip.clone().add(dir.clone().multiplyScalar(a)).add(p.multiplyScalar(h)), foot = hip.clone().add(d);
    seg(L.thigh, hip, knee); seg(L.shin, knee, foot); L.shoe.position.set(foot.x, foot.y - 0.05 + 0.0, foot.z); L.shoe.rotation.x = -f.lift * 2.2;
  }
}

// ================= IŞIKLAR =================
scene.add(new THREE.HemisphereLight(0x7a6a90, 0x3a1f1a, 1.1));
const spot = new THREE.SpotLight(LOOK.spot || 0xfff0d8, 80, 14, 0.42, 0.55, 1.4);
spot.position.set(0.4, 6, 3.2); spot.target.position.set(0, 1.1, 0); spot.castShadow = true;
spot.shadow.mapSize.set(2048, 2048); spot.shadow.bias = -0.0004; spot.shadow.normalBias = 0.02; spot.shadow.radius = 5;
scene.add(spot, spot.target);
const rim1 = new THREE.SpotLight(LOOK.rimL || 0x6d8cff, 22, 12, 0.5, 0.7, 1.5); rim1.position.set(-3, 3.5, -2.2); rim1.target.position.set(0, 1.3, 0); scene.add(rim1, rim1.target);
const rim2 = new THREE.SpotLight(LOOK.rimR || 0xff4f9a, 14, 12, 0.5, 0.7, 1.5); rim2.position.set(3, 3.5, -2.2); rim2.target.position.set(0, 1.3, 0); scene.add(rim2, rim2.target);
// görünür ışık huzmesi
const cone = add(new THREE.ConeGeometry(1.7, 6.2, 40, 1, true), new THREE.MeshBasicMaterial({ color: 0xfff1d6, transparent: true, opacity: 0.06, side: THREE.DoubleSide, depthWrite: false, blending: THREE.AdditiveBlending }), { p: [0.2, 3.1, 1.7], r: [0.52, 0, 0.03], cast: false, recv: false });


// havada toz
const DN = 220, dr = rng(55), dustB = [], dustG = new THREE.BufferGeometry(); dustG.setAttribute('position', new THREE.BufferAttribute(new Float32Array(DN * 3), 3));
for (let i = 0; i < DN; i++) dustB.push([(dr() - 0.5) * 3.6, dr() * 4.2, -1.6 + dr() * 3.6, dr() * 6.28, 0.3 + dr() * 0.7]);
const dotT = canvasTex(64, 64, (x) => { const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64); });
const dust = new THREE.Points(dustG, new THREE.PointsMaterial({ map: dotT, color: 0xffe2b8, size: 0.022, transparent: true, opacity: 0.5, depthWrite: false, blending: THREE.AdditiveBlending })); dust.frustumCulled = false; scene.add(dust);
function dustUpdate(t) { const p = dustG.attributes.position; dustB.forEach((d, i) => p.setXYZ(i, d[0] + 0.12 * Math.sin(t * 0.3 * d[4] + d[3]), (d[1] + t * 0.05 * d[4]) % 4.2, d[2] + 0.1 * Math.cos(t * 0.25 + d[3]))); p.needsUpdate = true; }

// ================= SON İŞLEM: alan derinliği + bloom + vinyet + hafif gren =================
const RT = (w, h, o = {}) => new THREE.WebGLRenderTarget(w, h, { type: THREE.HalfFloatType, ...o });
const rtS = RT(W, H, { samples: 4, depthTexture: new THREE.DepthTexture(W, H, THREE.UnsignedIntType) });
const hw = W >> 1, hh = H >> 1, qw = W >> 2, qh = H >> 2, rA = RT(hw, hh), rB = RT(hw, hh), bA = RT(qw, qh), bB = RT(qw, qh);
const fsq = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)), fsS = new THREE.Scene(), fsC = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); fsq.frustumCulled = false; fsS.add(fsq);
const VS = 'varying vec2 u; void main(){ u = uv; gl_Position = vec4(position.xy, 0., 1.); }';
const blurM = new THREE.ShaderMaterial({ uniforms: { t: { value: null }, d: { value: new THREE.Vector2() }, th: { value: 0 } }, vertexShader: VS, toneMapped: false, depthTest: false,
  fragmentShader: 'varying vec2 u; uniform sampler2D t; uniform vec2 d; uniform float th; void main(){ vec3 c = vec3(0.); float s = 0.; for (int i = -5; i <= 5; i++) { float w = exp(-float(i*i) / 12.); vec3 x = min(texture2D(t, u + d * float(i)).rgb, vec3(6.)); if (th > 0.) { float l = max(x.r, max(x.g, x.b)); x *= smoothstep(th, th * 2., l); } c += x * w; s += w; } gl_FragColor = vec4(c / s, 1.); }' });
const outM = new THREE.ShaderMaterial({ uniforms: { t: { value: rtS.texture }, z: { value: rtS.depthTexture }, b: { value: rA.texture }, g: { value: bA.texture }, n: { value: 0.1 }, f: { value: 60 }, fo: { value: 4 }, time: { value: 0 }, bloom: { value: 0.42 } }, vertexShader: VS, depthTest: false,
  fragmentShader: `varying vec2 u; uniform sampler2D t, z, b, g; uniform float n, f, fo, time, bloom;
  void main(){ float dz = texture2D(z, u).x; float d = n * f / (f - dz * (f - n)); float k = smoothstep(0.9, 3.0, d - fo) * smoothstep(9.2, 5.5, fo + 0.6) * 0.9 + smoothstep(0.8, 2.2, fo - d) * 0.8;
    vec3 c = mix(texture2D(t, u).rgb, texture2D(b, u).rgb, clamp(k, 0., 1.)); c += texture2D(g, u).rgb * bloom;
    vec2 q = (u - .5) * vec2(.95, 1.); c *= 1. - .62 * smoothstep(.28, .78, length(q));
    c *= 1. + (fract(sin(dot(gl_FragCoord.xy + time * 61., vec2(12.9898, 78.233))) * 43758.5453) - .5) * .035;
    gl_FragColor = vec4(c, 1.);
    #include <tonemapping_fragment>
    #include <colorspace_fragment>
  }` });
const pass = (m, rt) => { fsq.material = m; renderer.setRenderTarget(rt); renderer.render(fsS, fsC); };
const blur = (src, dst, dx, dy, th = 0) => { blurM.uniforms.t.value = src.texture; blurM.uniforms.d.value.set(dx, dy); blurM.uniforms.th.value = th; pass(blurM, dst); };
function renderPost(cam, focus, t) {
  renderer.setRenderTarget(rtS); renderer.render(scene, cam);
  blur(rtS, rB, 1.5 / hw, 0); blur(rB, rA, 0, 1.5 / hh);
  blur(rtS, bB, 1.6 / qw, 0, 1.35); blur(bB, bA, 0, 1.6 / qh); blur(bA, bB, 3.6 / qw, 0); blur(bB, bA, 0, 3.6 / qh);
  outM.uniforms.fo.value = focus; outM.uniforms.time.value = t % 7; pass(outM, null);
}
