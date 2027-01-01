// Ekranların ortak araçları: yazı, ses, titreşim ve uçan mallar.
export const $ = id => document.getElementById(id);
export const esc = text => String(text).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);
export const clamp = (value, low, high) => Math.max(low, Math.min(high, value));
export const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
export const amount = value => value.toLocaleString('tr-TR', { maximumFractionDigits: 0 });
export const money = value => `${amount(value)} Yawa`;
export const coins = value => `<span class="sum"><i class="coin"></i>${amount(value)}</span>`;
/** Fiyat kutusunun beklediği yazı: binlik ayırıcısız tam sayı. */
export const asInput = value => String(Math.round(value));
export const parsePrice = text => Number(String(text).trim().replaceAll('.', ''));

// ------------------------------------------------------------ ses

const SAMPLE_RATE = 44100, BUZZ = { light: 8, good: 16, heavy: 40, bad: [18, 40, 18] };
/** Aynı ses peş peşe çalınca makine gibi duyulmasın diye her çalışta perde azıcık oynar. */
const PITCH_PLAY = .06;
let audio = null, isMuted = false, isStill = false, load = null;
const buffers = {};
try { isMuted = localStorage.getItem('yawa-ses') === 'kapali'; } catch { /* Gizli pencerede ayar tutulmaz. */ }
try { isStill = localStorage.getItem('yawa-titresim') === 'kapali'; } catch { /* Gizli pencerede ayar tutulmaz. */ }
export const still = () => isStill;
export function setStill(value) { isStill = value; try { localStorage.setItem('yawa-titresim', value ? 'kapali' : 'acik'); } catch { /* önemsiz */ } }
export const muted = () => isMuted;
export function setMuted(value) { isMuted = value; try { localStorage.setItem('yawa-ses', value ? 'kapali' : 'acik'); } catch { /* önemsiz */ } }

const SAVE_KEY = 'yawa-akis-kayit';
export const readSave = () => { try { return localStorage.getItem(SAVE_KEY); } catch { return null; } };
/** Boş metin kaydı siler. */
export function writeSave(text) { try { if (text) localStorage.setItem(SAVE_KEY, text); else localStorage.removeItem(SAVE_KEY); } catch { /* Gizli pencerede ilerleme tutulmaz. */ } }
/** render(ad) oyunun ses kodundan örnekleri verir; ses ilk çalındığında üretilir. */
export function setSoundSource(render) { load = render; }
export function wakeSound() { try { audio ??= new AudioContext(); if (audio.state === 'suspended') audio.resume(); } catch { audio = null; } }
export function sound(name, pitch = 1, delay = 0) {
  if (isMuted || !audio || audio.state !== 'running') return;
  if (!buffers[name]) { const samples = load(name); buffers[name] = audio.createBuffer(1, samples.length, SAMPLE_RATE); buffers[name].copyToChannel(samples, 0); }
  const source = audio.createBufferSource(); source.buffer = buffers[name]; source.playbackRate.value = pitch * (1 + (Math.random() - .5) * PITCH_PLAY); source.connect(audio.destination); source.start(audio.currentTime + delay);
}
export const buzz = kind => { if (isStill) return; try { navigator.vibrate?.(BUZZ[kind]); } catch { /* Çerçeve izin vermeyebilir. */ } };

// ------------------------------------------------------------ uçuş

/** Küçük bir resmi (mal ya da para) bir noktadan diğerine kavisle uçurur. */
export function fly(html, from, to, { delay = 0, size = 44, onEnd } = {}) {
  if (calm) { onEnd?.(); return; }
  const node = document.createElement('div'); node.className = 'flyer'; node.innerHTML = html; node.style.width = node.style.height = `${size}px`; $('air').append(node);
  const midX = (from.x + to.x) / 2, midY = Math.min(from.y, to.y) - 60, at = (x, y, s) => `translate(${x - size / 2}px,${y - size / 2}px) scale(${s})`;
  const move = node.animate([{ transform: at(from.x, from.y, .3), offset: 0 }, { transform: at(from.x, from.y - 26, 1.15), offset: .2, easing: 'ease-in' }, { transform: at(midX, midY, 1), offset: .55 }, { transform: at(to.x, to.y, .45), offset: 1 }], { duration: 720, delay, fill: 'both', easing: 'ease-out' });
  // Sekme arkadayken canlandırma durabilir; uçan resim her durumda silinsin.
  let isDone = false; const finish = () => { if (isDone) return; isDone = true; node.remove(); onEnd?.(); };
  move.onfinish = finish; setTimeout(finish, delay + 900);
}
export function centerOf(node) { const a = node.getBoundingClientRect(), b = $('game').getBoundingClientRect(); return { x: a.left - b.left + a.width / 2, y: a.top - b.top + a.height / 2 }; }
export function bump(node) { node.classList.remove('bump'); void node.offsetWidth; node.classList.add('bump'); }
