// Stand-up sahnesi: sabit mekan + sabit karakter ("Kerem"). Tüm stand-up videolarında bu dosya yeniden kullanılacak.
import * as THREE from 'three';
const q = new URLSearchParams(location.search);
const TL = await (await fetch('timeline.json')).json();
const LIP = await (await fetch('lip.json')).json();
const FPS = TL.fps, ST = TL.start, DU = TL.lineDur, EVT = TL.events;
const W = +(q.get('w') || 1080), H = +(q.get('h') || 1920);

const V = (x, y, z) => new THREE.Vector3(x, y, z);
function rng(seed) { return () => { seed |= 0; seed = (seed + 0x6D2B79F5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }
function canvasTex(w, h, draw, repeat) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  if (repeat) { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(...repeat); } return t;
}
const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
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
const brick = canvasTex(1024, 512, (x, w, h) => {
  x.fillStyle = '#2a1512'; x.fillRect(0, 0, w, h); const r = rng(4);
  const bw = 64, bh = 28;
  for (let row = 0; row * bh < h; row++) for (let c = -1; c * bw < w; c++) {
    const ox = (row % 2) * bw / 2, shade = 90 + r() * 60;
    x.fillStyle = `rgb(${shade + 40},${shade * 0.42 | 0},${shade * 0.33 | 0})`;
    x.fillRect(c * bw + ox + 2, row * bh + 2, bw - 4, bh - 4);
  }
}, [3, 2]);
const wall = add(new THREE.PlaneGeometry(14, 6), M(0xffffff, 0.95, { map: brick }), { p: [0, 2.6, -2.4], cast: false });
const wood = canvasTex(512, 512, (x, w, h) => {
  const r = rng(9); for (let i = 0; i < 8; i++) { x.fillStyle = `rgb(${120 + r() * 25 | 0},${74 + r() * 18 | 0},${40 + r() * 12 | 0})`; x.fillRect(0, i * h / 8, w, h / 8 - 3); }
  x.fillStyle = 'rgba(40,20,10,0.5)'; for (let i = 0; i < 8; i++) x.fillRect(0, i * h / 8 - 1, w, 3);
}, [3, 2]);
add(new THREE.BoxGeometry(7, 0.3, 4.2), M(0xffffff, 0.55, { map: wood }), { p: [0, -0.15, -0.1] });
add(new THREE.BoxGeometry(14, 0.1, 10), M(0x1b1010, 0.9), { p: [0, -0.35, 3], cast: false });
// kadife perdeler
const velvet = canvasTex(256, 256, (x, w, h) => { for (let i = 0; i < 16; i++) { x.fillStyle = i % 2 ? '#6e0f1c' : '#4a0912'; x.fillRect(i * 16, 0, 16, h); } });
velvet.wrapS = THREE.RepeatWrapping;
for (const sx of [-1, 1]) {
  add(new THREE.BoxGeometry(1.1, 4.8, 0.5), M(0xffffff, 0.9, { map: velvet }), { p: [sx * 3.2, 2.3, -2.0] });
  add(new THREE.BoxGeometry(0.5, 4.8, 0.45), M(0xffffff, 0.9, { map: velvet }), { p: [sx * 2.55, 2.3, -1.9] });
}
add(new THREE.BoxGeometry(7.4, 0.5, 0.6), M(0xffffff, 0.9, { map: velvet }), { p: [0, 4.75, -1.95] });
// neon tabela (yazı: STAND-UP)
const neon = canvasTex(1024, 256, (x, w, h) => {
  x.clearRect(0, 0, w, h); x.font = '800 150px Poppins, Arial Black, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.shadowColor = '#ff3d8b'; x.shadowBlur = 50; x.strokeStyle = '#ff7ab3'; x.lineWidth = 12; x.strokeText('STAND-UP', w / 2, h / 2);
  x.shadowBlur = 20; x.strokeStyle = '#fff1f7'; x.lineWidth = 4; x.strokeText('STAND-UP', w / 2, h / 2);
});
add(new THREE.PlaneGeometry(3.6, 0.9), new THREE.MeshBasicMaterial({ map: neon, transparent: true, toneMapped: false }), { p: [0, 3.85, -2.35], cast: false });
const neon2 = canvasTex(512, 160, (x, w, h) => {
  x.clearRect(0, 0, w, h); x.font = '700 104px Poppins, Arial, sans-serif'; x.textAlign = 'center'; x.textBaseline = 'middle';
  x.shadowColor = '#3de0ff'; x.shadowBlur = 36; x.strokeStyle = '#7fe9ff'; x.lineWidth = 9; x.strokeText('fulia', w / 2, h / 2);
  x.shadowBlur = 14; x.strokeStyle = '#f2fdff'; x.lineWidth = 3; x.strokeText('fulia', w / 2, h / 2);
});
add(new THREE.PlaneGeometry(1.3, 0.41), new THREE.MeshBasicMaterial({ map: neon2, transparent: true, toneMapped: false }), { p: [0, 3.3, -2.35], cast: false });
const glowC = canvasTex(256, 256, (x) => { const g = x.createRadialGradient(128, 128, 0, 128, 128, 128); g.addColorStop(0, 'rgba(255,60,140,0.55)'); g.addColorStop(1, 'rgba(255,60,140,0)'); x.fillStyle = g; x.fillRect(0, 0, 256, 256); });
add(new THREE.PlaneGeometry(6, 2.6), new THREE.MeshBasicMaterial({ map: glowC, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending }), { p: [0, 3.85, -2.3], cast: false });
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
const sg = new THREE.Group(); sg.position.set(-1.7, 0, -0.5); scene.add(sg);
add(new THREE.CylinderGeometry(0.2, 0.22, 0.03, 24), M(0x111111, 0.4, { metalness: 0.6 }), { p: [0, 0.015, 0], parent: sg });
add(new THREE.CylinderGeometry(0.014, 0.014, 1.5, 10), M(0x9a9a9a, 0.25, { metalness: 0.9 }), { p: [0, 0.76, 0], parent: sg });
add(new THREE.CapsuleGeometry(0.03, 0.1, 6, 12), M(0x111111, 0.4), { p: [0, 1.56, 0], parent: sg });
// seyirci silüetleri
const rr = rng(21); const AUD = [];
for (let i = 0; i < 9; i++) {
  const x = -3.6 + i * 0.9 + rr() * 0.3, z = 3.3 + rr() * 0.4, y = 0.38 + rr() * 0.12;
  const c = new THREE.Color().setHSL(0.02 + rr() * 0.05, 0.3, 0.05 + rr() * 0.03);
  const ah = add(sph(0.2), M(c, 0.9), { p: [x, y + 0.1, z], cast: false });
  const ab = add(new THREE.CapsuleGeometry(0.28, 0.4, 6, 14), M(c, 0.9), { p: [x, y - 0.5, z], cast: false });
  AUD.push({ ah, ab, hy: y + 0.1, by: y - 0.5, ph: rr() * 6.28, fr: 4.5 + rr() * 3 });
}
for (const t of [-2.6, -0.5, 1.7]) add(new THREE.CylinderGeometry(0.34, 0.34, 0.04, 28), M(0x3a2316, 0.5), { p: [t, 0.52, 4.1], cast: false });

// ================= KARAKTER: KEREM =================
const SKIN = 0xe9b58c, HAIR = 0x2b1a12, JACKET = 0xe0a21f, TEE = 0x1f7f86, PANTS = 0x2b3550, SHOE = 0xf3efe6;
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
// saç: kıvırcık topaklar (üst + arka)
const hr = rng(77);
for (let i = 0; i < 34; i++) {
  const th = hr() * Math.PI * 2, ph = hr() * 1.15, R = 0.31 + hr() * 0.04, rad = 0.075 + hr() * 0.05;
  const p = V(Math.sin(ph) * Math.cos(th) * R, Math.cos(ph) * R * 1.04, Math.sin(ph) * Math.sin(th) * R - 0.03);
  if (p.z > 0.12 && p.y < 0.2) continue; // alını açık bırak
  add(sph(rad), hair, { p: [p.x, p.y + HY, p.z], parent: HG });
}
add(sph(0.12), hair, { p: [0.12, HY + 0.34, 0.14], parent: HG }); add(sph(0.1), hair, { p: [-0.05, HY + 0.37, 0.12], parent: HG }); // dikilmiş perçem
// yüz
const eyeM = M(0xffffff, 0.3), pupM = M(0x120a08, 0.2);
for (const sx of [-1, 1]) {
  { const lg = new THREE.Group(); lg.position.set(sx * 0.125, HY + 0.045, 0.285); HG.add(lg);
    const lm = new THREE.Mesh(new THREE.SphereGeometry(0.0795, 28, 14, 0, Math.PI * 2, 0, Math.PI / 2), skin); lm.scale.set(1, 1.1, 0.74); lm.castShadow = false; lg.add(lm); lids.push(lg); }
  eyeW.push(add(sph(0.075), eyeM, { p: [sx * 0.125, HY + 0.045, 0.285], s: [1, 1.1, 0.7], parent: HG }));
  pupL.push(add(sph(0.036), pupM, { p: [sx * 0.118, HY + 0.04, 0.325], s: [1, 1, 0.6], parent: HG }));
  hiL.push(add(sph(0.011), eyeM, { p: [sx * 0.108, HY + 0.055, 0.347], parent: HG }));
  // kaşlar: havada (şaşkın/komik)
  { const bg = new THREE.Group(); HG.add(bg); const bm = new THREE.Mesh(new THREE.CapsuleGeometry(0.017, 0.105, 6, 12), hair); bm.rotation.z = Math.PI / 2; bm.castShadow = true; bg.add(bm); brows.push(bg); }
  // gözlük
  add(new THREE.TorusGeometry(0.105, 0.0125, 12, 36), M(0x151515, 0.3), { p: [sx * 0.125, HY + 0.045, 0.352], parent: HG });
}
add(new THREE.BoxGeometry(0.06, 0.012, 0.012), M(0x151515, 0.3), { p: [0, HY + 0.06, 0.352], parent: HG }); // gözlük köprüsü
add(sph(0.058), M(0xdfa27a, 0.55), { p: [0, HY - 0.035, 0.335], s: [1, 1.15, 1], parent: HG }); // burun
// sakal + bıyık
const beard = M(0x24160f, 0.9);
// sakal: kafa küresini saran kabuk; sınır piksel düzeyinde (discard) kesildiği için kenar pürüzsüz
{
  const bm = M(0x24160f, 0.9);
  bm.onBeforeCompile = (sh) => {
    sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vLoc;').replace('#include <begin_vertex>', '#include <begin_vertex>\nvLoc = position;');
    sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vLoc;')
      .replace('void main() {', 'void main() {\n  float bnd = -0.1 + 0.16 * smoothstep(0.10, 0.30, abs(vLoc.x)) + 0.012 * sin(vLoc.x * 90.0) * smoothstep(0.1, 0.3, abs(vLoc.x));\n  if (vLoc.z < -0.05 || vLoc.y > bnd) discard;');
  };
  const bsh = add(new THREE.SphereGeometry(0.352, 96, 64), bm, { p: [0, HY - 0.005, 0.0], s: [1.0, 1.035, 1.0], parent: HG, cast: false });
  add(sph(0.075), beard, { p: [0, HY - 0.31, 0.2], s: [0.95, 1.0, 0.8], parent: HG }); // çene ucu
}
for (const sx of [-1, 1]) add(sph(0.075), beard, { p: [sx * 0.065, HY - 0.095, 0.325], s: [1.25, 0.5, 0.6], r: [0, 0, sx * -0.25], parent: HG });
// ağız: açık konuşma
const mouth = add(sph(0.075), M(0x3a0d12, 0.5), { p: [0, HY - 0.175, 0.315], s: [1.15, 0.8, 0.55], parent: HG });
const tongue = add(sph(0.05), M(0xd9566a, 0.5), { p: [0, HY - 0.205, 0.322], s: [1.1, 0.45, 0.4], parent: HG }); // dil
const teeth = add(new THREE.BoxGeometry(0.085, 0.017, 0.01), M(0xffffff, 0.3), { p: [0, HY - 0.137, 0.347], parent: HG }); // dişler
// boyun, gövde
add(new THREE.CylinderGeometry(0.1, 0.12, 0.16, 20), skin, { p: [0, 1.28, 0], parent: K });
add(new THREE.CapsuleGeometry(0.26, 0.36, 10, 22), jacket, { p: [0, 1.0, 0], s: [1.08, 1, 0.82], parent: K });
add(sph(0.19), tee, { p: [0, 1.05, 0.2], s: [0.82, 1.55, 0.28], parent: K }); // açık ceketin içindeki tişört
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
const armR = armParts(false), armL = armParts(true);
const micG = new THREE.Group(); armR.hand.add(micG);
const micBody = new THREE.Mesh(new THREE.CapsuleGeometry(0.022, 0.15, 6, 12), M(0x1a1a1a, 0.4)); micBody.position.y = 0.1; micBody.castShadow = true;
const micHead = new THREE.Mesh(sph(0.045), M(0xc9c9c9, 0.25, { metalness: 0.85 })); micHead.position.y = 0.2; micHead.castShadow = true;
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
  const thigh = new THREE.Mesh(new THREE.CapsuleGeometry(0.115, TH - 0.23, 8, 16), pantsM), shin = new THREE.Mesh(new THREE.CapsuleGeometry(0.1, SHN - 0.2, 8, 16), pantsM);
  const shoe = new THREE.Group(); const sm = new THREE.Mesh(sph(0.14), shoeM); sm.scale.set(0.85, 0.55, 1.5); sm.position.z = 0.08;
  const sole = new THREE.Mesh(new THREE.BoxGeometry(0.2, 0.025, 0.4), M(0x1b1b1b, 0.7)); sole.position.set(0, -0.055, 0.09);
  for (const m of [thigh, shin, sm, sole]) { m.castShadow = true; m.receiveShadow = true; }
  shoe.add(sm, sole); scene.add(thigh, shin, shoe); return { sx, thigh, shin, shoe };
});
const pelvis = new THREE.Mesh(sph(0.2), pantsM); pelvis.scale.set(1.25, 0.62, 0.95); pelvis.castShadow = true; scene.add(pelvis);
const STRIDE = 0.34;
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
const spot = new THREE.SpotLight(0xfff0d8, 95, 14, 0.42, 0.55, 1.4);
spot.position.set(0.4, 6, 3.2); spot.target.position.set(0, 1.1, 0); spot.castShadow = true;
spot.shadow.mapSize.set(2048, 2048); spot.shadow.bias = -0.0004; spot.shadow.normalBias = 0.02;
scene.add(spot, spot.target);
const rim1 = new THREE.SpotLight(0x6d8cff, 22, 12, 0.5, 0.7, 1.5); rim1.position.set(-3, 3.5, -2.2); rim1.target.position.set(0, 1.3, 0); scene.add(rim1, rim1.target);
const rim2 = new THREE.SpotLight(0xff4f9a, 14, 12, 0.5, 0.7, 1.5); rim2.position.set(3, 3.5, -2.2); rim2.target.position.set(0, 1.3, 0); scene.add(rim2, rim2.target);
// görünür ışık huzmesi
const cone = add(new THREE.ConeGeometry(1.7, 6.2, 40, 1, true), new THREE.MeshBasicMaterial({ color: 0xfff1d6, transparent: true, opacity: 0.06, side: THREE.DoubleSide, depthWrite: false, blending: THREE.AdditiveBlending }), { p: [0.2, 3.1, 1.7], r: [0.52, 0, 0.03], cast: false, recv: false });

