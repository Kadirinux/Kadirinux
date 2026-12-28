// ================= ANİMASYON: BÖLÜM 6 (Temel ile Dursun fıkraları; zamanlama TL.beats / TL.laughs'tan türer) =================
const clamp = (x, a, b) => Math.min(b, Math.max(a, x));
const lerp = (a, b, u) => a + (b - a) * u;
const eio = (u) => (u < 0.5 ? 2 * u * u : 1 - Math.pow(-2 * u + 2, 2) / 2);
function kf(t, keys) {
  if (t <= keys[0][0]) return keys[0][1];
  for (let i = 0; i < keys.length - 1; i++) {
    const [t0, v0] = keys[i], [t1, v1] = keys[i + 1];
    if (t < t1) { const u = eio(clamp((t - t0) / Math.max(1e-4, t1 - t0), 0, 1)); return Array.isArray(v0) ? v0.map((c, j) => lerp(c, v1[j], u)) : lerp(v0, v1, u); }
  }
  return keys[keys.length - 1][1];
}
const BEATS = TL.beats, LAUGHS = TL.laughs, END = TL.dur, POT_ON = TL.potOn, POT_OFF = TL.potOff;
const bt_ = (id) => BEATS.find((b) => b.id === id);
const REST = [-0.42, 0.82, 0.12], MICUP = [0.2, 1.33, 0.42], MICMID = [0.3, 1.1, 0.35], MICDN = [0.34, 0.98, 0.28];
const VISOR = [-0.1, 1.72, 0.33], CHEST = [-0.12, 1.0, 0.35], POTHAND = [-0.32, 1.0, 0.6], PUNCH = [-0.7, 1.25, 0.5];
const GEST = { N: [[-0.7, 1.2, 0.35], [-0.55, 1.0, 0.35], [-0.45, 1.15, 0.3], [-0.6, 1.1, 0.5]], A: [[-0.5, 1.3, 0.45], [-0.62, 1.1, 0.55], [-0.45, 1.25, 0.4]], H: [[-0.5, 1.0, 0.4], [-0.44, 0.9, 0.45], [-0.55, 1.05, 0.42]] };
const SIDE = { N: [0, 0], A: [-0.38, 0.42], H: [0.38, -0.42] };               // [x, yaw]: Dursun solda, Temel sağda
const MOOD = { N: { by: 0, bt: 0, lid: 0, hp: 0, hr: 0, gz: 0 }, A: { by: 0.045, bt: 0, lid: 0, hp: -0.12, hr: 0.16, gz: 0.5 }, H: { by: -0.02, bt: 0.55, lid: 0.4, hp: -0.18, hr: -0.1, gz: -0.5 } };
const MOOD_OVR = {};
const SPECIAL = { b01: [-0.6, 1.2, 0.45], b03: [-0.6,1.2,0.45], b07: PUNCH, b11: PUNCH, b12: PUNCH };
// Anahtar kare olayları önce toplanır, sonra zamana göre sıralanıp yakın olanlar birleştirilir (sıra bağımsız).
const EV = {}; const ev = (n, t, v) => { (EV[n] = EV[n] || []).push([t, v]); };
const mk = (n, init) => { const a = (EV[n] || []).slice().sort((x, y) => x[0] - y[0]); const out = [[0, init]];
  for (const k of a) { const l = out[out.length - 1]; if (k[0] <= l[0] + 0.03) out[out.length - 1] = [l[0], k[1]]; else out.push(k); } return out; };
const prevV = { BX: 0, BYAW: 0, BROWY: 0, BROWT: 0, LID: 0, HPITCH: 0, HROLL: 0, GAZE: 0 };
const hold = (n, i, s, v) => { const pe = i > 0 ? BEATS[i - 1].s + BEATS[i - 1].d : 0; ev(n, Math.min(pe, s - 0.14), prevV[n]); ev(n, s - 0.06, v); prevV[n] = v; };
BEATS.forEach((b, i) => {
  const s = b.s, e = b.s + b.d, who = b.who, m = { ...MOOD[who], ...(MOOD_OVR[b.id] || {}) };
  hold('BX', i, s, SIDE[who][0]); hold('BYAW', i, s, SIDE[who][1]);
  hold('BROWY', i, s, m.by); hold('BROWT', i, s, m.bt); hold('LID', i, s, m.lid); hold('HPITCH', i, s, m.hp); hold('HROLL', i, s, m.hr); hold('GAZE', i, s, m.gz);
  ev('RIGHT', s - 0.5, MICMID); ev('RIGHT', s - 0.15, MICUP); ev('RIGHT', e + 0.05, MICUP);
  const potHold = b.s >= POT_ON - 0.01 && b.s + b.d <= POT_OFF + 0.05;
  if (potHold) { ev('LEFT', s - 0.3, POTHAND); ev('LEFT', e, POTHAND); }
  else if (SPECIAL[b.id]) { ev('LEFT', s - 0.3, REST); ev('LEFT', s + 0.5, SPECIAL[b.id]); ev('LEFT', e + 0.1, SPECIAL[b.id]); }
  else { const G = GEST[who]; ev('LEFT', s - 0.3, REST); let k = 0; for (let t = s + 0.35; t < e - 0.2; t += 0.85, k++) ev('LEFT', t, G[(i + k) % G.length]); ev('LEFT', e + 0.1, REST); }
});
LAUGHS.forEach((L, i) => {
  ev('RIGHT', L.t + 0.3, MICDN); ev('RIGHT', L.t + Math.max(0.8, L.len - 0.4), MICDN);
  if (L.len >= 2.0 && i < LAUGHS.length - 1) { ev('LEFT', L.t + 0.4, CHEST); ev('LEFT', L.t + L.len - 0.3, REST); ev('BPITCH', L.t + 0.3, 0.12); ev('BPITCH', L.t + L.len - 0.3, 0); }
});
const LL = LAUGHS[LAUGHS.length - 1];
ev('BPITCH', LL.t + 1.6, 0); ev('BPITCH', LL.t + 2.2, 0.42); ev('BPITCH', LL.t + 3.2, 0.42); ev('BPITCH', LL.t + 3.8, 0);
ev('LEFT', LL.t + 0.4, [-0.78, 1.38, 0.1]); ev('LEFT', END, [-0.78, 1.38, 0.1]); ev('RIGHT', LL.t + 2.0, MICDN); ev('RIGHT', LL.t + 3.2, [0.55, 1.65, 0.25]); ev('RIGHT', END, [0.55, 1.65, 0.25]);
ev('BX', LL.t + 0.5, 0); ev('BYAW', LL.t + 0.5, 0); ev('LID', LL.t + 0.4, 0.5); ev('LID', END, 0.5);
const LEFT = mk('LEFT', REST), RIGHT = mk('RIGHT', MICMID), BX = mk('BX', 0), BYAW = mk('BYAW', 0), HPITCH = mk('HPITCH', 0), HROLL = mk('HROLL', 0), BROWY = mk('BROWY', 0), BROWT = mk('BROWT', 0), LID = mk('LID', 0), GAZE = mk('GAZE', 0), BPITCH = mk('BPITCH', 0);
const inLaugh = (t, minLen = 0) => LAUGHS.some((L) => L.len >= minLen && t > L.t && t < L.t + L.len);

// kazan + küçük tencere
const potG = new THREE.Group(); scene.add(potG);
const copper = M(0xb5651d, 0.35, { metalness: 0.7, side: THREE.DoubleSide }), copper2 = M(0xcf8a4a, 0.3, { metalness: 0.7, side: THREE.DoubleSide });
const bowl = (r, mat, y) => { const g = new THREE.Group(); g.position.y = y; potG.add(g);
  add(new THREE.SphereGeometry(r, 32, 18, 0, Math.PI * 2, Math.PI / 2, Math.PI / 2), mat, { parent: g, cast: false });
  add(new THREE.TorusGeometry(r, r * 0.07, 10, 40), mat, { r: [Math.PI / 2, 0, 0], parent: g, cast: false });
  for (const sx of [-1, 1]) add(new THREE.TorusGeometry(r * 0.2, r * 0.05, 8, 16), mat, { p: [sx * r, -0.01, 0], r: [0, Math.PI / 2, 0], parent: g, cast: false }); };
bowl(0.2, copper, 0.19); bowl(0.085, copper2, 0.205);
potG.visible = false;

function animate(t) {
  const fr = clamp(Math.round(t * FPS), 0, LIP.length - 1), lip = LIP[fr] || 0;
  const bx = kf(t, BX); KP.position.set(bx, 0.55 + 0.006 * Math.sin(t * 2.2), 0); legsUpdate(bx);
  KP.rotation.order = 'YXZ'; KP.rotation.y = kf(t, BYAW) + 0.04 * Math.sin(t * 0.5); KP.rotation.x = kf(t, BPITCH) + 0.012 * Math.sin(t * 1.7); KP.rotation.z = 0.015 * Math.sin(t * 1.1);
  const bigLaugh = inLaugh(t, 2.0) && t > LL.t - 0.01 || (inLaugh(t, 2.0) && LAUGHS.length && false);
  const laugh = LAUGHS.some((L) => L.len >= 2.0 && t > L.t + 0.2 && t < L.t + L.len - 0.2) || t > LL.t + 0.2;
  if (laugh) KP.position.y += 0.012 * Math.abs(Math.sin(t * 17));
  HP.rotation.order = 'YXZ';
  HP.rotation.y = 0.12 * Math.sin(t * 0.55); HP.rotation.x = kf(t, HPITCH) + (lip > 0.1 ? 0.035 * Math.sin(t * 9) : 0); HP.rotation.z = kf(t, HROLL);
  const O = Math.min(1.0, lip + (laugh ? 0.5 * Math.abs(Math.sin(t * 17)) : 0)), sy = 0.26 + 1.0 * O;
  mouth.scale.set(1.15 - 0.15 * O, sy, 0.55); mouth.position.y = HY - 0.175 - 0.005 * O;
  teeth.visible = sy > 0.5; teeth.position.set(0, HY - 0.175 + 0.058 * sy, 0.344);
  tongue.visible = sy > 0.45; tongue.scale.set(1.0, 0.3 + 0.3 * O, 0.4); tongue.position.set(0, HY - 0.175 - 0.065 * sy + 0.03, 0.322);
  const blinkPh = (t % 3.3); const blink = blinkPh < 0.14 ? Math.sin(blinkPh / 0.14 * Math.PI) : 0;
  const lid = Math.min(0.97, kf(t, LID) + blink + (inLaugh(t) ? 0.2 : 0));
  const gz = kf(t, GAZE), by = kf(t, BROWY) + (inLaugh(t) ? 0.03 : 0), bt = kf(t, BROWT);
  for (let i = 0; i < 2; i++) {
    const sx = i === 0 ? -1 : 1;
    lids[i].rotation.x = -1.5 + lid * 3.05;
    pupL[i].position.x = sx * 0.118 + gz * 0.025; hiL[i].position.x = sx * 0.108 + gz * 0.025;
    const x = sx * 0.125, yrel = 0.155 + by + (lip > 0.4 ? 0.012 : 0);
    const zs = Math.sqrt(Math.max(0.1156 - x * x - Math.pow(yrel / 1.05, 2), 0.0004)) + 0.016;
    brows[i].position.set(x, HY + yrel, zs); brows[i].rotation.set(-Math.asin(Math.min(0.9, yrel / 0.357)) * 0.95, 0, sx * (-0.22 + bt * 0.8));
  }
  const bobT = 0.006 * Math.sin(t * 2.0), Lt = kf(t, LEFT), Rt = kf(t, RIGHT);
  const wave = t > LL.t + 2.4 ? 0.12 * Math.sin((t - LL.t) * 9) : 0;
  setArm(armL, SHO.L, V(Lt[0], Lt[1] + bobT, Lt[2]), V(-0.6, -0.8, -0.2));
  setArm(armR, SHO.R, V(Rt[0] + wave, Rt[1] + bobT, Rt[2]), V(0.6, -0.8, -0.2));
  const micUp = Rt[1] > 1.25 && Rt[1] < 1.4; micG.rotation.set(micUp ? -0.3 : -0.1, 0, micUp ? 0.5 : 0.15);
  sugar.visible = false;
  potG.visible = t >= POT_ON && t < POT_OFF;
  if (potG.visible) { KP.updateMatrixWorld(true); armL.hand.getWorldPosition(potG.position); potG.position.y += 0.02; potG.position.z += 0.05; potG.rotation.y = 0.5 + 0.1 * Math.sin(t * 1.5); }
}
function animateFull(t) {
  animate(t);
  const amp = (a, b, tt) => clamp((tt - a) / 0.25, 0, 1) * clamp((b - tt) / 1.0, 0, 1);
  let lv = 0; for (const L of LAUGHS) lv = Math.max(lv, amp(L.t, L.t + L.len, t) * (L.len < 1.6 ? 0.6 : 1.0));
  for (const a of AUD) { const w = Math.abs(Math.sin(t * a.fr + a.ph)); a.ah.position.y = a.hy + lv * 0.05 * w; a.ab.position.y = a.by + lv * 0.03 * w; a.ah.rotation.z = lv * 0.12 * Math.sin(t * a.fr * 0.5 + a.ph); }
  spot.target.position.x = KP.position.x * 0.8; cone.position.x = 0.2 + KP.position.x * 0.5;
  camShot(t);
}
// ---- Kamera: replik gruplarından otomatik plan listesi ----
const cam = new THREE.PerspectiveCamera(40, W / H, 0.1, 60);
const shot = (t0, t1, p0, l0, f0, p1, l1, f1) => ({ t0, t1, p0: V(...p0), l0: V(...l0), f0, p1: V(...p1), l1: V(...l1), f1 });
const NSHOTS = [
  (a, b) => shot(a, b, [0.1, 1.45, 5.6], [0, 1.4, 0], 31, [0.1, 1.5, 5.0], [0, 1.45, 0], 31),
  (a, b) => shot(a, b, [0.1, 1.35, 6.8], [0, 1.2, 0], 42, [0.1, 1.4, 6.4], [0, 1.25, 0], 42),
  (a, b) => shot(a, b, [0.8, 1.5, 4.5], [0, 1.5, 0], 21, [0.7, 1.5, 4.2], [0, 1.5, 0], 20),
  (a, b) => shot(a, b, [-0.9, 1.5, 4.4], [0, 1.5, 0], 22, [-0.8, 1.5, 4.0], [0, 1.5, 0], 20),
];
const SHOTS = []; let nCount = 0, gi = 0;
const groups = []; BEATS.forEach((b) => { const g = groups[groups.length - 1]; if (g && g.who === b.who && b.s - (g.e) < 0.9 && !LAUGHS.some((L) => L.t > g.e - 0.3 && L.t < b.s)) { g.e = b.s + b.d; } else groups.push({ who: b.who, s: b.s, e: b.s + b.d, id: b.id }); });
SHOTS.push(shot(0, groups[0].s - 0.2, [0, 2.5, 9.4], [0, 2.7, 0], 45, [0, 1.75, 6.6], [0, 1.9, 0], 42));
groups.forEach((g, i) => {
  const t0 = g.s - 0.2, nxt = groups[i + 1], t1 = nxt ? nxt.s - 0.2 : END;
  const lg = LAUGHS.find((L) => L.t >= g.e - 0.4 && L.t < g.e + 0.6 && L.len >= 2.0);
  const tm = lg ? Math.min(g.e + 0.1, t1 - 0.3) : t1;
  if (g.who === 'A') SHOTS.push(shot(t0, tm, [1.25, 1.5, 4.2], [-0.35, 1.5, 0], 19, [1.15, 1.5, 4.0], [-0.35, 1.5, 0], 18));
  else if (g.who === 'H') SHOTS.push(shot(t0, tm, [-1.25, 1.5, 4.1], [0.35, 1.5, 0], 19, [-1.15, 1.5, 3.9], [0.35, 1.5, 0], 18));
  else if (i === 0) SHOTS.push(shot(t0, tm, [0, 1.85, 7.6], [0, 1.8, 0], 42, [0, 1.7, 6.0], [0, 1.7, 0], 40));   // açılış: neon yazı + Kerem görünsün
  else SHOTS.push(NSHOTS[nCount++ % NSHOTS.length](t0, tm));
  if (lg && i < groups.length - 1) SHOTS.push(shot(tm, t1, [0, 1.5, 6.9], [0, 1.45, 0], 45, [0, 1.55, 7.4], [0, 1.45, 0], 45));
});
// son kahkaha: geri çekilen geniş plan
const lastShot = SHOTS[SHOTS.length - 1]; lastShot.t1 = Math.max(lastShot.t0 + 0.1, LL.t + 0.3);
SHOTS.push(shot(lastShot.t1, END, [0, 1.6, 6.4], [0, 1.6, 0], 44, [0, 2.0, 9.0], [0, 2.3, 0], 46));
function camShot(t) {
  let s = SHOTS[SHOTS.length - 1]; for (const x of SHOTS) if (t >= x.t0 && t < x.t1) { s = x; break; }
  const u = eio(clamp((t - s.t0) / (s.t1 - s.t0), 0, 1));
  cam.position.lerpVectors(s.p0, s.p1, u); cam.lookAt(V(0, 0, 0).lerpVectors(s.l0, s.l1, u)); cam.fov = lerp(s.f0, s.f1, u); cam.updateProjectionMatrix();
}
window.READY = true;
window.renderFrame = (i) => { animateFull(i / FPS); renderer.render(scene, cam); return renderer.domElement.toDataURL('image/jpeg', 0.93); };
window.renderStill = (t) => { animateFull(t); renderer.render(scene, cam); return renderer.domElement.toDataURL('image/jpeg', 0.9); };
