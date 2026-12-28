// ================= ANİMASYON (genel): her şey timeline.json içindeki beats/laughs/words + script.py DIR'den gelir =================
const clamp = (x, a, b) => Math.min(b, Math.max(a, x)), lerp = (a, b, u) => a + (b - a) * u, eio = (u) => (u < 0.5 ? 2 * u * u : 1 - Math.pow(-2 * u + 2, 2) / 2);
const BEATS = TL.beats, LAUGHS = TL.laughs, END = TL.dur, DIR = TL.dir, LL = LAUGHS[LAUGHS.length - 1];
const TR = {}, last = {};                         // izler: [t, değer] (sırayla eklenir)
const init = (n, v) => { TR[n] = [[0, v]]; last[n] = v; };
const cut = (n, t, v) => { TR[n].push([t - 0.001, last[n]], [t, v]); last[n] = v; };
const go = (n, t, v, d = 0.32) => { const k = TR[n], p = k[k.length - 1][0]; if (t < p) t = p + 0.001; k.push([t, last[n]], [t + d, v]); last[n] = v; };
function kf(t, n) {
  const k = TR[n]; let i = k.length - 1; while (i > 0 && k[i][0] > t) i--; const a = k[i], b = k[i + 1]; if (!b) return a[1];
  const u = eio(clamp((t - a[0]) / Math.max(1e-4, b[0] - a[0]), 0, 1)); return Array.isArray(a[1]) ? a[1].map((c, j) => lerp(c, b[1][j], u)) : lerp(a[1], b[1], u);
}
// boş el pozları [dışa, y, z]
const POSE = { rest: [0.43, 0.84, 0.14], open: [0.72, 1.2, 0.36], open2: [0.56, 1.02, 0.44], point: [0.42, 1.3, 0.62], up: [0.52, 1.62, 0.28], chest: [0.12, 1.05, 0.37], shrug: [0.70, 1.22, 0.22], offer: [0.34, 1.05, 0.52], offer2: [0.30, 1.12, 0.64], knock: [0.40, 1.42, 0.5], chin: [0.13, 1.36, 0.40], small: [0.36, 1.16, 0.56], far: [0.86, 1.4, 0.2], stool: [0.52, 0.885, -0.34] };
const MIC = [0.23, 1.17, 0.40], MICD = [0.34, 0.98, 0.3];
const side = (h) => (h === 'R' ? 1 : -1), P = (h, p) => [side(h) * p[0], p[1], p[2]];
const oth = (h) => (h === 'R' ? 'L' : 'R');
for (const [n, v] of Object.entries({ BX: 0, YAW: 0, BY: 0, BT: 0, LID: 0, HP: 0, HR: 0, GZ: 0, LEAN: 0, ROLL: 0, SHR: 0, L: P('L', POSE.rest), R: P('R', MIC) })) init(n, v);
const SEG = [], KNOCK = [], MICT = [[0, DIR[BEATS[0].id].mic]];
BEATS.forEach((b, i) => {
  const D = DIR[b.id], prev = i ? BEATS[i - 1] : null, pD = prev ? DIR[prev.id] : null, s = b.s, e = s + b.d, m = D.m || {};
  const hard = !prev || prev.who !== b.who, c0 = i ? s - 0.1 : 0, T = hard ? cut : (n, t, v) => go(n, t, v, 0.35);
  SEG.push({ t: c0, b, D });
  const Y = { YAW: m.yaw, BY: m.by, BT: m.bt, LID: m.lid, HP: m.hp, HR: m.hr, GZ: m.gz, LEAN: m.lean, ROLL: 0, SHR: 0 }; for (const n in Y) T(n, c0, Y[n] || 0);
  const x0 = D.x[0], x1 = D.x[D.x.length - 1]; if (hard) cut('BX', c0, x0); if (x1 !== last.BX) go('BX', s + 0.25, x1, Math.min(b.d - 0.4, Math.abs(x1 - last.BX) / 0.42));
  let mic = D.mic, fr = oth(mic), g0 = s + 0.05;
  if (D.swap) { const o = MICT[MICT.length - 1][1], q = s + 0.75; go('L', s + 0.35, [-0.03, 1.12, 0.46], 0.38); go('R', s + 0.35, [0.03, 1.12, 0.46], 0.38); MICT.push([q, mic]); go(mic, q + 0.02, P(mic, MIC), 0.35); g0 = q + 0.02; }
  else { if (mic !== MICT[MICT.length - 1][1]) MICT.push([c0, mic]); T(mic, c0, P(mic, MIC)); if (hard) cut(fr, c0, P(fr, POSE[D.g[0]].map((v, j) => lerp(POSE.rest[j], v, 0.5)))); }
  // jestler kelime başlangıçlarına oturur
  const ws = TL.words[b.id].map((w) => w[0]), n = D.g.length;
  D.g.forEach((gn, k) => { const want = g0 + (e - g0) * (k / n) * 0.96, tt = k === 0 ? g0 : ws.reduce((a, w) => (Math.abs(w - want) < Math.abs(a - want) ? w : a), ws[0]) - 0.12, tg = Math.max(tt, g0);
    go(fr, tg, P(fr, POSE[gn]), 0.3); if (gn === 'shrug') { go('SHR', tg, 1, 0.22); go('SHR', tg + 0.7, 0, 0.3); } if (gn === 'knock') { KNOCK.push([tg + 0.28, tg + 1.1]); }
    if (gn === 'stool') { go('ROLL', tg, -0.10, 0.4); } });
  const L = LAUGHS.find((q) => Math.abs(q.t - e) < 0.12);
  if (L) { if (L.len > 2 && L !== LL) { go('LEAN', e - 0.9, 0.2, 0.3); go('LEAN', L.t + 0.15, -0.16, 0.35); go(mic, L.t + 0.2, P(mic, MICD), 0.4); go('LID', L.t, 0.55, 0.2); }
    if (L === LL) { go(mic, L.t + 0.3, P(mic, MICD), 0.4); go(fr, L.t + 0.25, P(fr, POSE.up), 0.45); go('LEAN', L.t + 1.5, 0.38, 0.45); go('LEAN', L.t + 2.4, 0, 0.5); go('LID', L.t + 0.1, 0.35, 0.3); go(fr, L.t + 1.5, P(fr, POSE.chest), 0.4); go(fr, L.t + 2.4, P(fr, POSE.up), 0.5); } }
});
const segAt = (t) => { let r = SEG[0]; for (const s of SEG) if (t >= s.t) r = s; return r; };
const micAt = (t) => { let r = MICT[0][1]; for (const s of MICT) if (t >= s[0]) r = s[1]; return r; };
const lgAmp = (t, min = 0) => { let v = 0; for (const L of LAUGHS) if (L.len >= min) v = Math.max(v, clamp((t - L.t) / 0.2, 0, 1) * clamp((L.t + L.len + 0.2 - t) / 0.8, 0, 1) * (L.len < 2 ? 0.55 : 1)); return v; };
const isPunch = LAUGHS.filter((L) => L.len >= 2);

// --- aksesuar nesneler: tavşan ve buharı tüten tas ---
const rabbit = new THREE.Group(); scene.add(rabbit);
{ const f = M(0xb9977a, 0.95), w = M(0xf3e9dc, 0.95), k = M(0x140c08, 0.2), o = { parent: rabbit };
  add(sph(0.12), f, { ...o, p: [0, 0.10, 0], s: [0.95, 1.1, 0.9] }); add(sph(0.07), w, { ...o, p: [0, 0.09, 0.055], s: [0.9, 1.1, 0.8] }); add(sph(0.088), f, { ...o, p: [0, 0.27, 0.03] });
  for (const sx of [-1, 1]) { add(new THREE.CapsuleGeometry(0.024, 0.13, 6, 12), f, { ...o, p: [sx * 0.045, 0.42, 0], r: [0, 0, sx * -0.18] }); add(new THREE.CapsuleGeometry(0.012, 0.10, 6, 12), M(0xe59a9a, 0.8), { ...o, p: [sx * 0.045, 0.42, 0.016], r: [0, 0, sx * -0.18] }); add(sph(0.015), k, { ...o, p: [sx * 0.04, 0.285, 0.105] }); add(sph(0.03), w, { ...o, p: [sx * 0.022, 0.245, 0.10] }); add(sph(0.04), w, { ...o, p: [sx * 0.06, 0.0, 0.08], s: [0.8, 0.6, 1.4] }); }
  add(sph(0.012), M(0xd9566a, 0.5), { ...o, p: [0, 0.265, 0.125] }); }
const bowlG = new THREE.Group(); scene.add(bowlG);
const copper = new THREE.MeshStandardMaterial({ color: 0xc8733a, roughness: 0.32, metalness: 0.55, emissive: 0x2a1206, side: THREE.DoubleSide });
add(new THREE.SphereGeometry(0.15, 36, 18, 0, 6.2832, Math.PI / 2, Math.PI / 2), copper, { p: [0, 0.15, 0], s: [1, 0.8, 1], parent: bowlG }); add(new THREE.TorusGeometry(0.15, 0.012, 10, 40), copper, { p: [0, 0.15, 0], r: [Math.PI / 2, 0, 0], parent: bowlG });
add(new THREE.CircleGeometry(0.142, 36), new THREE.MeshStandardMaterial({ color: 0xa9d6ea, roughness: 0.08, metalness: 0.1 }), { p: [0, 0.135, 0], r: [-Math.PI / 2, 0, 0], parent: bowlG, cast: false });
const steam = []; for (let i = 0; i < 9; i++) { const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: dotT, color: 0xffffff, transparent: true, opacity: 0.2, depthWrite: false })); bowlG.add(s); steam.push(s); }

function animate(t) {
  const fr = clamp(Math.round(t * FPS), 0, LIP.length - 1), [lo, lw] = LIP[fr], S = segAt(t), punch = isPunch.some((L) => t > L.t + 0.1 && t < L.t + L.len - 0.15), lt = lgAmp(t);
  const bx = kf(t, 'BX'), sh = kf(t, 'SHR'), vx = (kf(t + 0.03, 'BX') - kf(t - 0.03, 'BX')) / 0.06, walk = clamp(Math.abs(vx) / 0.3, 0, 1);
  setHat(S.D.hat);
  KP.position.set(bx, 0.55 + 0.006 * Math.sin(t * 2.2) - walk * 0.012 * Math.abs(Math.sin(bx / STRIDE * Math.PI)) + (punch ? 0.012 * Math.abs(Math.sin(t * 16)) : 0), 0); legsUpdate(bx);
  KP.rotation.order = 'YXZ'; KP.rotation.y = kf(t, 'YAW') + clamp(vx, -0.6, 0.6) * 0.45 + 0.05 * Math.sin(t * 0.7); KP.rotation.x = kf(t, 'LEAN') + 0.014 * Math.sin(t * 1.7) + lo * 0.012; KP.rotation.z = kf(t, 'ROLL') + 0.018 * Math.sin(t * 1.1) + walk * 0.03 * Math.sin(bx / STRIDE * Math.PI);
  HP.rotation.order = 'YXZ'; HP.rotation.y = 0.10 * Math.sin(t * 0.83) + 0.05 * Math.sin(t * 2.1) - kf(t, 'YAW') * 0.35;
  HP.rotation.x = kf(t, 'HP') + 0.045 * Math.sin(t * 5.2) * Math.min(1, lo * 2) + (punch ? -0.10 + 0.04 * Math.sin(t * 16) : 0) - kf(t, 'LEAN') * 0.5; HP.rotation.z = kf(t, 'HR') + 0.03 * Math.sin(t * 1.4);
  const O = Math.max(lo, punch ? 0.45 + 0.3 * Math.abs(Math.sin(t * 14)) : 0), sy = 0.3 + 1.25 * O, wd = punch ? 1.25 : lw;
  const mx_ = 1.18 * lerp(1, wd, 0.95) * (1 - 0.06 * O), my = HY - 0.150, rnd = clamp((1.02 - wd) / 0.35, 0, 1), dn = 0.30 + 1.25 * O, up = 0.02 + rnd * (0.25 + 0.55 * O), mz = 0.55 + rnd * 0.14;
  mouth.scale.set(mx_, dn, mz); mouth.position.y = my; mouthU.scale.set(mx_, up, mz); mouthU.position.y = my;
  lipLo.scale.set(mx_, dn, 1); lipLo.position.set(0, my, 0.322 + rnd * 0.012); lipUp.scale.set(mx_, up, 1); lipUp.position.copy(lipLo.position);
  teeth.visible = O > 0.16 && rnd < 0.5; teeth.scale.set(1.12 * wd, 1, 0.6); teeth.position.set(0, my - 0.012, 0.3535);
  tongue.visible = O > 0.35; tongue.scale.set(1.0 * wd, 0.3 + 0.3 * O, 0.4); tongue.position.set(0, my - 0.075 * dn + 0.022, 0.330);
  const bp = (t + 0.9) % 2.9, blink = Math.max(bp < 0.15 ? Math.sin(bp / 0.15 * Math.PI) : 0, Math.abs(t - S.t - 1.7) < 0.075 ? 1 - Math.abs(t - S.t - 1.7) / 0.075 : 0);
  const lid = Math.min(0.97, kf(t, 'LID') + blink + lt * 0.15), gz = kf(t, 'GZ') + 0.25 * Math.sin(Math.floor(t * 0.9) * 2.4), by = kf(t, 'BY') + lt * 0.03 + sh * 0.03 + 0.012 * Math.sin(t * 1.9), btt = kf(t, 'BT');
  for (let i = 0; i < 2; i++) {
    const sx = i ? 1 : -1; lids[i].rotation.x = -1.5 + lid * 3.05; pupL[i].position.x = sx * 0.118 + gz * 0.025; hiL[i].position.x = sx * 0.108 + gz * 0.025;
    const x = sx * 0.125, yr = Math.min(0.225, 0.158 + by * 0.8 + lo * 0.014 + (i ? 0.012 * Math.sin(t * 0.8) : 0)), zs = Math.sqrt(Math.max(0.1156 - x * x - Math.pow(yr / 1.05, 2), 0.0004)) + 0.018;
    brows[i].position.set(x, HY + yr, zs); brows[i].rotation.set(-Math.asin(Math.min(0.9, yr / 0.357)) * 0.95, 0, sx * (-0.06 + btt * 0.8));
  }
  const mic = micAt(t), kn = KNOCK.some((k) => t > k[0] && t < k[1]) ? 0.07 * Math.sin(t * 24) : 0, arm = { L: armL, R: armR };
  for (const h of ['L', 'R']) {
    const p = kf(t, h), free = h !== mic, sg_ = side(h), S0 = SHO[h].clone(); S0.y += sh * 0.05 + (punch ? 0.015 * Math.sin(t * 16) : 0);
    const T = V(p[0] + (free ? 0.018 * Math.sin(t * 3.1) : 0), p[1] + (free ? 0.022 * Math.sin(t * 4.3) * Math.min(1, lo * 3 + 0.2) : 0.004 * Math.sin(t * 2)), p[2] + (free ? kn : 0));
    setArm(arm[h], S0, T, V(sg_ * 0.6, -0.8, -0.2));
  }
  if (micG.parent !== arm[mic].hand) arm[mic].hand.add(micG); micG.rotation.set(-0.35, 0, side(mic) * 0.5);
  // elde taşınan nesneler
  KP.updateMatrixWorld(true); const fh = arm[oth(mic)].hand, u = t - S.b.s, wsB = TL.words[S.b.id];
  const pop = (a, b) => { const x = clamp((t - a) / 0.22, 0, 1), y = clamp((b - t) / 0.18, 0, 1); return Math.max(0.001, Math.min(x, y) * (1 + 0.25 * Math.sin(Math.min(1, x) * Math.PI))); };
  let rs_ = 0, bs_ = 0; if (S.D.prop === 'rabbit') rs_ = pop(S.b.s + S.b.d * 0.24, S.b.s + S.b.d * 0.56); if (S.D.prop === 'bowl') bs_ = S.b.who === 'N' ? pop(S.b.s + S.b.d * 0.33, 1e9) : 1;
  rabbit.visible = rs_ > 0.01; bowlG.visible = bs_ > 0.01; const w = V(0, 0, 0); fh.getWorldPosition(w);
  rabbit.position.copy(w).add(V(0, 0.09, 0.02)); rabbit.scale.setScalar(rs_ * 1.15); rabbit.rotation.set(0, 0.25 * Math.sin(t * 2), 0.06 * Math.sin(t * 7));
  bowlG.position.copy(w).add(V(0, 0.05, 0.04)); bowlG.scale.setScalar(bs_);
  steam.forEach((s, i) => { const v = (t * 0.45 + i / 9) % 1; s.position.set(0.05 * Math.sin(t * 1.3 + i * 2.1) * (0.4 + v), 0.17 + v * 0.42, 0); s.scale.setScalar(0.07 + v * 0.16); s.material.opacity = 0.30 * Math.sin(v * Math.PI); });
}
// ---- Kamera: plan türleri, karaktere göre [yan, y, uzaklık, bakış y, fov, takip, dolly] ----
const SH = {
  wide: [0.0, 1.55, 6.9, 1.9, 43, 0.3, -0.45], wideL: [-0.8, 1.5, 6.9, 1.85, 43, 0.3, -0.4], wideR: [0.8, 1.5, 6.9, 1.85, 43, 0.3, -0.4], crowd: [0.3, 1.75, 7.6, 1.75, 43, 0.4, 0.4],
  medC: [0.1, 1.45, 5.0, 1.22, 31, 0.85, -0.35], medL: [-0.9, 1.45, 4.9, 1.24, 31, 0.9, -0.35], medR: [0.95, 1.5, 4.9, 1.22, 32, 0.8, -0.35],
  closeC: [0.05, 1.5, 3.7, 1.42, 27, 1, -0.3], closeL: [-0.95, 1.52, 3.7, 1.44, 27, 1, -0.25], closeR: [0.95, 1.52, 3.7, 1.44, 27, 1, -0.25], closeB: [0.7, 1.62, 3.8, 1.36, 27, 1, -0.3], closeP: [-0.5, 1.5, 3.55, 1.5, 26, 1, -0.3],
};
const SHOTS = [];
SEG.forEach((S, i) => {
  const L = LAUGHS.find((q) => Math.abs(q.t - S.b.s - S.b.d) < 0.12), t1 = i + 1 < SEG.length ? SEG[i + 1].t : END, sp = L && L.len >= 2 ? L.t + 0.75 : t1, n = S.D.shots.length;
  const ws = TL.words[S.b.id]; let a = S.t;
  for (let k = 0; k < n; k++) { let b = sp; if (k < n - 1) { const want = S.t + (sp - S.t) * (k + 1) / n; b = ws.reduce((p, w) => (Math.abs(w[0] - want) < Math.abs(p - want) ? w[0] : p), 1e9) - 0.04; } SHOTS.push({ t0: a, t1: b, k: S.D.shots[k], q: SHOTS.length }); a = b; }
  if (sp < t1) SHOTS.push({ t0: sp, t1, k: L === LL ? 'wide' : 'crowd', q: SHOTS.length });
});
const cam = new THREE.PerspectiveCamera(40, W / H, 0.1, 60); let focus = 4;
function camShot(t) {
  let s = SHOTS[SHOTS.length - 1]; for (const x of SHOTS) if (t >= x.t0 && t < x.t1) { s = x; break; }
  const c = SH[s.k], u = clamp((t - s.t0) / (s.t1 - s.t0), 0, 1), bx = kf(t, 'BX'), pan = (s.q % 2 ? 1 : -1) * 0.14 * (u - 0.5), n = (a, b) => 0.007 * Math.sin(t * a + s.q) + 0.004 * Math.sin(t * b);
  let z = c[2] + c[6] * u; for (const L of isPunch) if (s.k === 'closeP') z -= 0.22 * eio(clamp((t - L.t + 1.0) / 0.35, 0, 1));
  const lx = bx * c[5], hy = segAt(t).D.hat && c[4] < 30 ? 0.13 : 0; cam.position.set(lx + c[0] + pan + n(1.7, 4.1), c[1] + n(2.1, 3.7), z); cam.lookAt(lx + n(1.3, 3.1) * 0.8, c[3] + hy + n(1.9, 4.4) * 0.8, 0); cam.rotateZ(0.004 * Math.sin(t * 1.1)); cam.fov = c[4]; cam.updateProjectionMatrix();
  focus = Math.hypot(cam.position.x - bx, cam.position.z) - 0.2;
}
function full(t) {
  animate(t); dustUpdate(t); const lv = lgAmp(t);
  for (const a of AUD) { a.g.position.y = a.y + lv * 0.045 * Math.abs(Math.sin(t * a.fr + a.ph)) + 0.006 * Math.sin(t * 1.3 + a.ph); a.g.rotation.z = 0.02 * Math.sin(t * 0.8 + a.ph) + lv * 0.13 * Math.sin(t * a.fr * 0.5 + a.ph); a.g.rotation.x = -lv * 0.12 * Math.abs(Math.sin(t * a.fr * 0.35 + a.ph)); }
  let fl = 0; for (const L of LAUGHS) { const d = t - L.t; if (d > 0) fl = Math.max(fl, Math.exp(-d * 2.6) * (L.len >= 2 ? 0.32 : 0.14)); }
  spot.intensity = 80 * (1 + fl); nPink.intensity = 9 * (1 + fl * 1.5 + 0.04 * Math.sin(t * 13)); cone.material.opacity = 0.034 * (1 + fl * 1.6);
  spot.target.position.x = KP.position.x * 0.85; cone.position.x = 0.2 + KP.position.x * 0.6; camShot(t); renderPost(cam, focus, t);
}
window.SHOTS = SHOTS; window.READY = true;
const grab = (q) => renderer.domElement.toDataURL('image/jpeg', q);
window.renderFrame = (i) => { full(i / FPS); return grab(0.93); };
window.renderStill = (t) => { full(t); return grab(0.9); };
