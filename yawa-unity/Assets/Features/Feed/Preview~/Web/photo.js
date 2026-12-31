// Gönderi fotoğrafları ve profil yüzleri. Modeller C#'tan gelir; burada ışık, mekân ve kadraj var.
import * as THREE from 'three';

const PHOTO = 600, BLUR = 360, SOFT = 360, THUMB = 200, FACE = 180, FLOATS = 9, VARIANTS = 3, MAX_ITEMS = 5;
/** Her hesabın kendi mekânı var: akışta kimin gönderisi olduğu fotoğraftan anlaşılır. */
// Kubbe gibi tek renkli yuvarlaklar malın arkasında leke gibi durur; arka plana tenteli ya da vitrinli yer seçilir.
const PLACES = {
  Kaya: { shop: 'ekmek', table: '#6d4124', plank: '#59331b', sky: '#e7c793', sun: '#ffdca6', power: 2.9, prop: 'crate' },
  Yıldız: { shop: 'telefon', table: '#f6c6cf', plank: '#eeb0bd', sky: '#ffe3e1', sun: '#fff0ea', power: 3.1, prop: 'stage' },
  Demir: { shop: 'storage', table: '#9aa1a6', plank: '#868d93', sky: '#c4d3dc', sun: '#ffffff', power: 2.8, prop: 'crates' },
  Akarsu: { shop: 'elma', table: '#dfe9ee', plank: '#7fb9d6', sky: '#a9dcf2', sun: '#fff3cf', power: 3.4, prop: 'cloth' },
  Ateş: { shop: 'season', table: '#6a5590', plank: '#594780', sky: '#3b2a5c', sun: '#ffb36b', power: 3.2, prop: 'lamps' },
  me: { shop: 'shop', table: '#d9a566', plank: '#c79150', sky: '#cfeab0', sun: '#fff1cc', power: 3.2, prop: 'crate' },
  source: { shop: 'storage', table: '#b98549', plank: '#a57238', sky: '#f3dfb4', sun: '#fff0cf', power: 3, prop: 'crates' },
};
/** Uyuyan kasaba soğuk gridir; arayüzün sıcak kreminden ilk bakışta ayrılır. */
const TOWN = { width: 780, height: 1000, dull: ['#b7bfc0', '#a1aaae', '#d3dbe0'], bright: ['#98cc63', '#e9d7ab', '#bfe9ff'] };
/** Kasabada her yerin konumu; okul ile belediye yüksek olduğu için arkada durur. */
const PLOTS = { okul: [-6.8, -12, .12], belediye: [0, -12.6, 0], santral: [6.8, -12, -.12], firin: [-6.9, -1, .2], meydan: [0, -1.6, 0], manav: [6.9, -1, -.2], garaj: [0, 9, 0] };
/** Etiket çatının değil, binanın önündeki yolun üstünde durur. */
const PIN_FRONT = { okul: 3.4, belediye: 3.4, santral: 2.6, firin: 3, meydan: 3.6, manav: 3, garaj: 3.2 };
const FACE_TONES = ['#ffd45e', '#9bdcff', '#ffb3b3', '#b9ec8f', '#dcc3ff', '#ffc48c'];
// Mallar masada yan yana, arkadan öne dizilir; tek mal ortada ve büyüktür.
const SPOTS = { 1: [[0, 0, 0]], 2: [[-.52, 0, .05], [.5, 0, -.15]], 3: [[-.75, 0, 0], [.72, 0, -.1], [0, 0, .62]], 4: [[-.8, 0, -.25], [.78, 0, -.3], [-.35, 0, .6], [.55, 0, .55]], 5: [[-1, 0, -.1], [1, 0, -.15], [0, 0, -.55], [-.5, 0, .7], [.55, 0, .7]] };
export const hashOf = text => [...text].reduce((sum, c) => (sum * 31 + c.charCodeAt(0)) & 0x7fffffff, 17);

export function openStudio(model) {
  const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true, preserveDrawingBuffer: true }), geometries = new Map(), cache = new Map(), canvas = document.createElement('canvas'), pen = canvas.getContext('2d'), soft = document.createElement('canvas');
  renderer.setPixelRatio(1); renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap; renderer.toneMapping = THREE.NeutralToneMapping;
  const paint = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: .72 }), dust = new THREE.MeshStandardMaterial({ color: '#c3cacf', roughness: 1 }), linear = v => v < .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4;

  function geometry(name) {
    if (geometries.has(name)) return geometries.get(name);
    const data = new Float32Array(model(name).slice().buffer), count = data.length / FLOATS, parts = [0, 3, 6].map(() => new Float32Array(count * 3));
    for (let i = 0; i < count; i++) for (let k = 0; k < FLOATS; k++) parts[Math.floor(k / 3)][i * 3 + k % 3] = k < 6 ? data[i * FLOATS + k] : linear(data[i * FLOATS + k]);
    const g = new THREE.BufferGeometry(); ['position', 'normal', 'color'].forEach((key, k) => g.setAttribute(key, new THREE.BufferAttribute(parts[k], 3))); geometries.set(name, g); return g;
  }
  const solid = (name, x = 0, y = 0, z = 0, turn = 0, scale = 1) => { const m = new THREE.Mesh(geometry(name), paint); m.position.set(x, y, z); m.rotation.y = turn; m.scale.setScalar(scale); m.castShadow = m.receiveShadow = true; return m; };
  const block = (color, w, h, d, x, y, z) => { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), new THREE.MeshStandardMaterial({ color, roughness: .8 })); m.position.set(x, y, z); m.castShadow = m.receiveShadow = true; return m; };
  function light(scene, color, power, sky, reach) {
    const sun = new THREE.DirectionalLight(color, power); sun.position.set(-4, 7, 5); sun.castShadow = true; sun.shadow.mapSize.set(1024, 1024); sun.shadow.radius = 5; sun.shadow.normalBias = .03; Object.assign(sun.shadow.camera, { left: -reach, right: reach, top: reach, bottom: -reach, near: 1, far: 30 });
    scene.add(sun, new THREE.HemisphereLight(sky, '#b59a7a', 1.7));
  }
  function shoot(scene, camera, size, height = size) { renderer.setSize(size, height, false); renderer.setClearColor(0, 0); renderer.render(scene, camera); return renderer.domElement; }
  function dispose(scene) { scene.traverse(node => { if (node.isMesh && node.material !== paint && node.material !== dust) { node.geometry.dispose(); node.material.dispose(); } if (node.isLight) node.dispose?.(); }); }

  function drawBackdrop(place, variant) {
    const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(38, 1, .1, 80); scene.background = new THREE.Color(place.sky); light(scene, place.sun, place.power, place.sky, 14);
    scene.add(solid('place:' + place.shop, 0, 0, 0, 0), block('#b7ab92', 40, .1, 40, 0, -.06, 0)); const side = [-3.2, 0, 3.4][variant]; camera.position.set(side, 2.5, 13); camera.lookAt(side * .4, 1.35, 0);
    // Hafif bulanıklık mala bakmayı kolaylaştırır; dükkânın ne olduğu yine de seçilir.
    const wash = soft.getContext('2d'); let from = shoot(scene, camera, BLUR); soft.width = soft.height = SOFT; wash.imageSmoothingQuality = pen.imageSmoothingQuality = 'high'; wash.drawImage(from, 0, 0, SOFT, SOFT);
    // Birkaç piksel kaydırılmış saydam kopyalar kare kare görünen kenarları yumuşatır.
    wash.globalAlpha = .22; for (const step of [1, 2, 3]) for (const [x, y] of [[step, 0], [-step, 0], [0, step], [0, -step]]) wash.drawImage(soft, x, y); pen.drawImage(soft, -24, -24, PHOTO + 48, PHOTO + 48); dispose(scene);
  }
  function addProps(scene, place, variant) {
    if (place.prop === 'crate') scene.add(solid('crate', variant === 1 ? -1.9 : 1.9, 0, -1.2, .3, 1.35));
    if (place.prop === 'crates') scene.add(solid('crate', -2, 0, -1.3, .2, 1.4), solid('crate', -2, .72, -1.3, -.15, 1.3), solid('crate', 2.1, 0, -1.4, -.2, 1.4));
    if (place.prop === 'cloth') for (let i = -6; i <= 6; i += 2) scene.add(block(place.plank, .42, .012, 8, i * .42, .002, 0));
    if (place.prop === 'lamps') for (let i = 0; i < 6; i++) { const bulb = new THREE.Mesh(new THREE.SphereGeometry(.11, 12, 10), new THREE.MeshBasicMaterial({ color: ['#ffd76b', '#ff8d5c', '#7fe0d0'][i % 3] })); bulb.position.set(-2.5 + i, 2.55 - Math.sin(i / 5 * Math.PI) * .45, -1.6); scene.add(bulb); }
  }
  function drawPhoto(product, seller, count, variant) {
    const place = PLACES[seller] ?? PLACES[Object.keys(PLACES)[hashOf(seller) % 5]], scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(count > 1 ? 25 : 22, 1, .1, 40), shown = Math.max(1, Math.min(MAX_ITEMS, count));
    canvas.width = canvas.height = PHOTO; drawBackdrop(place, variant); light(scene, place.sun, place.power, place.sky, 5);
    scene.add(block(place.table, 9, .3, 4.6, 0, -.15, -.1)); if (place.prop !== 'cloth') for (const z of [-1.2, 0, 1.2]) scene.add(block(place.plank, 9, .012, .05, 0, .001, z)); addProps(scene, place, variant);
    const lift = place.prop === 'stage' ? .34 : 0; if (lift) { const stage = new THREE.Mesh(new THREE.CylinderGeometry(1.65, 1.72, lift, 48), new THREE.MeshStandardMaterial({ color: '#fff4f2', roughness: .6 })); stage.position.set(0, lift / 2, 0); stage.receiveShadow = stage.castShadow = true; scene.add(stage); }
    SPOTS[shown].forEach(([x, , z], i) => { const m = solid('good:' + product, x, lift, z, [(variant - 1) * .5, .5, -.4, .9, -.8][i], 1); const box = new THREE.Box3().setFromObject(m), size = box.getSize(new THREE.Vector3()); m.scale.setScalar((shown === 1 ? 1.75 : 1.02) / Math.max(size.x, size.y, size.z * .8)); scene.add(m); });
    const angle = [-.38, .1, .42][variant], far = 7.6; camera.position.set(Math.sin(angle) * far, 2.9 + variant * .25, Math.cos(angle) * far); camera.lookAt(0, .78 + lift * .6, 0); camera.rotateZ([.035, -.02, -.045][variant]);
    pen.drawImage(shoot(scene, camera, PHOTO), 0, 0); dispose(scene);
    const shade = pen.createRadialGradient(PHOTO / 2, PHOTO / 2, PHOTO * .35, PHOTO / 2, PHOTO / 2, PHOTO * .75); shade.addColorStop(0, 'rgba(30,15,5,0)'); shade.addColorStop(1, 'rgba(30,15,5,.28)'); pen.fillStyle = shade; pen.fillRect(0, 0, PHOTO, PHOTO); return canvas.toDataURL('image/jpeg', .86);
  }
  function drawFace(name) {
    const scene = new THREE.Scene(), isCast = name.startsWith('cast:'), isFolk = name.startsWith('folk:'), // Şapkalar kadraja sığsın.
      camera = new THREE.PerspectiveCamera(isCast ? 19 : isFolk ? 19.5 : 17, 1, .1, 30); light(scene, '#fff3dd', 2.7, '#eef5ff', 3); scene.add(solid(name, 0, 0, 0, .22));
    camera.position.set(0, isCast ? 1.4 : 1.32, 4.6); camera.lookAt(0, isCast ? 1.22 : isFolk ? 1.27 : 1.2, 0); canvas.width = canvas.height = FACE; pen.fillStyle = FACE_TONES[hashOf(name) % FACE_TONES.length]; pen.fillRect(0, 0, FACE, FACE); pen.drawImage(shoot(scene, camera, FACE), 0, 0); dispose(scene); return canvas.toDataURL('image/jpeg', .9);
  }
  function drawThumb(name) {
    const scene = new THREE.Scene(), m = solid(name), camera = new THREE.OrthographicCamera(-1, 1, 1, -1, .1, 60); light(scene, '#fff0d4', 3, '#eef5ff', 3); scene.add(m);
    const box = new THREE.Box3().setFromObject(m), reach = box.getSize(new THREE.Vector3()).length() * .47, center = box.getCenter(new THREE.Vector3()); Object.assign(camera, { left: -reach, right: reach, top: reach, bottom: -reach }); camera.position.copy(center).add(new THREE.Vector3(6, 7, 12)); camera.lookAt(center); camera.updateProjectionMatrix();
    canvas.width = canvas.height = THUMB; pen.drawImage(shoot(scene, camera, THUMB), 0, 0); dispose(scene); return canvas.toDataURL();
  }
  /** Hayali gerçekleşmemiş yer renksiz durur; renk, oyuncunun kasabaya kattığıdır. */
  const building = (model, isAlive) => { const m = solid('place:' + model); if (!isAlive) { m.material = dust; if (model !== 'meydan' && model !== 'season') m.add(solid('boards:' + model)); } return m; };
  /** Devam dileklerinden kalan mallar binanın önüne dizilir. */
  const placeProps = props => props.map((id, k) => { const m = solid('good:' + id, 0, 0, 0, .35 - k * .3, 1), box = new THREE.Box3().setFromObject(m).getSize(new THREE.Vector3()); m.scale.setScalar((id === 'araba' ? 2.6 : .75) / Math.max(box.x, box.y, box.z)); m.position.set(id === 'araba' ? 3.4 : -2.6 + k * 1.2, id === 'araba' ? 0 : .02, 2.9); return m; });
  function drawPlace(model, isAlive, props = []) {
    const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(30, 4 / 3, .1, 80), m = building(model, isAlive), tones = isAlive ? TOWN.bright : TOWN.dull; scene.background = new THREE.Color(tones[2]); light(scene, isAlive ? '#fff0c8' : '#f2f0ea', isAlive ? 3.2 : 2.2, tones[2], 9);
    scene.add(m, block(tones[0], 60, .1, 60, 0, -.07, 0), ...placeProps(props)); const size = new THREE.Box3().setFromObject(m).getSize(new THREE.Vector3()), far = Math.max(size.y * 2.1, size.x * 2) + 4.5; camera.position.set(far * .34, size.y * .5 + far * .3, far * .9); camera.lookAt(0, size.y * .44, 0);
    canvas.width = 640; canvas.height = 480; pen.drawImage(shoot(scene, camera, 640, 480), 0, 0); dispose(scene); return canvas.toDataURL('image/jpeg', .88);
  }
  function addTree(scene, x, z, isAlive) { const crown = isAlive ? '#5f9f3c' : '#aab4b0', y = .9 + Math.abs(x * z) % .5; scene.add(block(isAlive ? '#7a5230' : '#8f979a', .28, 1.4, .28, x, .7, z)); for (const [r, up] of [[1.05, 1.5], [.75, 2.4]]) { const ball = new THREE.Mesh(new THREE.IcosahedronGeometry(r, 2), new THREE.MeshStandardMaterial({ color: crown, roughness: .9 })); ball.position.set(x, y + up - .5, z); ball.castShadow = true; scene.add(ball); } }
  /** Kasabanın tamamı ve resmin üstüne konacak etiketlerin yüzde olarak yerleri. */
  function drawTown(dreams) {
    const share = dreams.filter(d => d.done).length / dreams.length, mix = k => new THREE.Color(TOWN.dull[k]).lerp(new THREE.Color(TOWN.bright[k]), share), scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(30, TOWN.width / TOWN.height, 1, 120); scene.background = mix(2); scene.fog = new THREE.Fog(mix(2), 58, 100); light(scene, share > .4 ? '#fff0c8' : '#fbf6e8', 2.4 + share, mix(2), 17); scene.children[0].position.set(-10, 17, 12);
    scene.add(block(mix(0), 160, .1, 120, 0, -.1, 0)); for (const [w, d, x, z] of [[20, 1.700, 0, 3.600], [1.700, 22, 3.450, -3.5], [1.700, 22, -3.450, -3.5], [20, 1.700, 0, -7.200]]) scene.add(block(mix(1), w, .06, d, x, -.03, z));
    const pins = {}; camera.position.set(0, 33, 38); camera.lookAt(0, .4, -1.6); camera.updateMatrixWorld();
    for (const d of dreams) { const [x, z, turn] = PLOTS[d.id], m = building(d.model, d.done); m.position.set(x, 0, z); m.rotation.y = turn; m.scale.setScalar(1.1); scene.add(m); const at = new THREE.Vector3(x, 0, z + PIN_FRONT[d.id]).project(camera); pins[d.id] = [(at.x + 1) * 50, (1 - at.y) * 50]; }
    [[-10.500, -5], [10.500, -5], [-10.800, 5], [10.800, 5.500], [-5.500, 8.500], [5.800, 8.800], [-3.600, -13.500], [3.700, -13.500], [-9, 10], [9.200, 11], [-11, -11], [11.500, -12]].forEach(([x, z], k) => addTree(scene, x, z, k / 12 < share || share === 1));
    canvas.width = TOWN.width; canvas.height = TOWN.height; pen.drawImage(shoot(scene, camera, TOWN.width, TOWN.height), 0, 0); dispose(scene); return { src: canvas.toDataURL('image/jpeg', .9), pins };
  }
  const once = (key, draw) => { if (!cache.has(key)) cache.set(key, draw()); return cache.get(key); };
  const keyOf = (product, seller, count, id) => `${product}|${seller}|${Math.min(MAX_ITEMS, count)}|${hashOf(id) % VARIANTS}`;
  const develop = key => once(key, () => { const [product, seller, count, variant] = key.split('|'); return drawPhoto(product, seller, Number(count), Number(variant)); });

  // Fotoğraf ekrana yaklaşınca çekilir; akış açılırken telefon kırk fotoğrafı birden beklemez.
  const watcher = new IntersectionObserver(entries => { for (const { isIntersecting, target } of entries) if (isIntersecting) { watcher.unobserve(target); target.src = develop(target.dataset.photo); target.classList.add('in'); } }, { rootMargin: '500px' });
  return {
    face: name => once(name, () => drawFace(name)), thumb: name => once('t' + name, () => drawThumb(name)), develop, keyOf,
    place: (model, isAlive, props = []) => once(`p${model}${isAlive}${props}`, () => drawPlace(model, isAlive, props)), town: dreams => once('kasaba' + dreams.map(d => Number(d.done)).join(''), () => drawTown(dreams)),
    img: (key, alt = '') => `<img class="photo" alt="${alt}" data-photo="${key}"${cache.has(key) ? ` src="${cache.get(key)}"` : ''}>`,
    fill(root) { for (const node of root.querySelectorAll('img[data-photo]:not([src])')) watcher.observe(node); },
  };
}
