// Bağla Sat: çay masasında oynanan yan oyun. Kurallar C# tarafında; burada yalnızca tahta ve parmak var.
import { $, amount, buzz, calm, centerOf, fly, sound } from './kit.js';

const SIZE = 6, MIN_CHAIN = 3, CHEST_CHAIN = 6, CHEST = 5, HINT_MS = 7000, POP_MS = 190, GOODS = ['elma', 'ekmek', 'telefon', 'altin', 'bilgisayar', 'sandik'], NAMES = ['elma', 'ekmek', 'telefon', 'altın', 'bilgisayar'];

export function openLink({ game, pic, info, onClose }) {
  const root = $('link'), col = cell => cell % SIZE, line = cell => Math.floor(cell / SIZE);
  let state = null, chain = [], isBusy = false, hintTimer = 0;
  const near = (a, b) => a !== b && Math.abs(col(a) - col(b)) <= 1 && Math.abs(line(a) - line(b)) <= 1;
  const read = () => { const raw = JSON.parse(game.LinkState()); return { ...raw, board: raw.board.split(' ').map(Number), orders: raw.orders.split(' ').map(text => { const [kind, needed, left] = text.split(':').map(Number); return { kind, needed, left }; }) }; };

  function start() {
    const raw = game.LinkState();
    // Yarım kalan el sürer; tohum el bitmeden değişmez.
    if (!raw || JSON.parse(raw).over) game.LinkStart();
    state = read(); chain = []; isBusy = false; const { left } = info();
    root.innerHTML = `<header><button class="back" data-link="close" aria-label="Çarşıya dön"><svg viewBox="0 0 24 24"><path d="M15 3 6 12l9 9 2-2-7-7 7-7z"/></svg></button><div><h2>Bağla Sat</h2><small>${left > 0 ? `Bugün en çok ${amount(left)} Yawa harçlık` : 'Bugünkü harçlık doldu, keyfine oyna'}</small></div><p class="moves"><b></b><small>hamle</small></p></header>
      <div class="slips"></div><div class="board"><svg viewBox="0 0 6 6"><polyline points=""/></svg><div class="cells"></div></div><p class="tip">Yan yana en az 3 aynı malı parmağınla bağla. 6 mal bağlarsan sandık çıkar.</p>`;
    draw(null); root.hidden = false; wait();
  }
  function wait() { clearTimeout(hintTimer); hintTimer = setTimeout(() => { if (!isBusy && !chain.length && state && !state.over) for (const cell of state.hint.split(' ').filter(Boolean)) tile(Number(cell))?.classList.add('hint'); }, HINT_MS); }
  const tile = cell => root.querySelector(`[data-cell="${cell}"]`);

  function draw(drops) {
    root.querySelector('.moves b').textContent = state.moves;
    root.querySelector('.slips').innerHTML = state.orders.map(o => `<div class="slip${o.left ? '' : ' full'}" data-kind="${o.kind}">${pic(GOODS[o.kind])}<p><b>${o.left ? o.left : '✓'}</b><small>${o.left ? NAMES[o.kind] : 'hazır'}</small></p></div>`).join('');
    root.querySelector('.cells').innerHTML = state.board.map((kind, cell) => `<div class="tile k${kind}" data-cell="${cell}">${pic(GOODS[kind])}</div>`).join('');
    if (drops && !calm) state.board.forEach((_, cell) => { if (drops[cell]) tile(cell).animate([{ transform: `translateY(${-drops[cell] * 100}%)` }, { transform: 'translateY(6%)', offset: .8 }, { transform: 'none' }], { duration: 170 + drops[cell] * 55, easing: 'ease-in' }); });
    root.querySelector('polyline').setAttribute('points', '');
  }
  /** Silinen karelerin üstündeki her mal kaç kare düştü? */
  function findDrops(gone) { const drops = Array(SIZE * SIZE).fill(0); for (let c = 0; c < SIZE; c++) { let target = SIZE - 1; for (let l = SIZE - 1; l >= 0; l--) if (!gone.has(l * SIZE + c)) { drops[target * SIZE + c] = target - l; target--; } for (let l = target; l >= 0; l--) drops[l * SIZE + c] = target + 1; } return drops; }

  function trace() {
    const isGood = chain.length >= MIN_CHAIN; root.querySelector('polyline').setAttribute('points', chain.map(cell => `${col(cell) + .5},${line(cell) + .5}`).join(' ')); root.querySelector('.board').classList.toggle('ready', isGood);
    for (const node of root.querySelectorAll('.tile')) { const at = chain.indexOf(Number(node.dataset.cell)); node.classList.toggle('on', at >= 0); node.classList.toggle('chest-next', at === chain.length - 1 && chain.length >= CHEST_CHAIN); node.classList.remove('hint'); }
  }
  function cellAt(event) { const box = root.querySelector('.cells').getBoundingClientRect(), x = (event.clientX - box.left) / box.width * SIZE, y = (event.clientY - box.top) / box.height * SIZE, c = Math.floor(x), l = Math.floor(y); if (c < 0 || l < 0 || c >= SIZE || l >= SIZE) return -1;
    // Köşeden çapraz geçerken yandaki kare yanlışlıkla seçilmesin.
    return Math.hypot(x - c - .5, y - l - .5) < .42 ? l * SIZE + c : -1; }
  function extend(cell) {
    if (cell < 0) return; if (chain.length > 1 && cell === chain.at(-2)) { chain.pop(); sound('CoinTick', .8); return trace(); }
    if (!game.LinkCanExtend(chain, cell)) return; chain.push(cell); sound('CoinTick', .9 + chain.length * .07); buzz('light'); trace();
  }
  async function release() {
    if (!chain.length || isBusy) return; const played = chain, before = state; chain = []; if (played.length < MIN_CHAIN || !game.LinkPlay(played)) { trace(); return; }
    isBusy = true; const gone = new Set(played), chests = played.filter(cell => before.board[cell] === CHEST); for (const chest of chests) before.board.forEach((_, cell) => { if (near(chest, cell)) gone.add(cell); });
    const mainKind = before.board[played.find(cell => before.board[cell] !== CHEST) ?? played[0]]; sound(chests.length ? 'Stamp' : 'Goods', 1.1); buzz(chests.length ? 'heavy' : 'good');
    [...gone].forEach((cell, k) => { const node = tile(cell), kind = before.board[cell] === CHEST ? mainKind : before.board[cell], slip = root.querySelector(`.slip[data-kind="${kind}"]:not(.full)`); if (slip) fly(pic(GOODS[kind]), centerOf(node), centerOf(slip), { delay: k * 28, size: 40 }); node.classList.add('gone'); });
    await new Promise(done => setTimeout(done, POP_MS)); if (played.length >= CHEST_CHAIN) gone.delete(played.at(-1));
    state = read(); draw(findDrops(gone)); for (const [k, o] of state.orders.entries()) if (!o.left && before.orders[k].left) { sound('Seal', 1.1); }
    isBusy = false; if (state.over) finish(); else wait();
  }
  function finish() {
    clearTimeout(hintTimer); const result = game.LinkFinish(), isWon = state.won; sound(isWon ? 'Fanfare' : 'Coins'); buzz('good');
    setTimeout(() => { if (root.hidden) return; const end = document.createElement('div'); end.className = 'end'; end.innerHTML = `<div>${pic(isWon ? 'sandik' : GOODS[state.orders[0].kind])}<h2>${isWon ? 'Bütün siparişler tamam!' : 'Hamlen bitti'}</h2><p></p><button class="btn main big" data-link="again">Bir el daha</button><button class="btn plain big" data-link="close">Çarşıya dön</button></div>`; end.querySelector('p').textContent = result.slice(1); root.append(end); }, 650);
  }

  const board = event => event.target.closest?.('.cells'); let isDown = false;
  root.onpointerdown = event => { if (!board(event) || isBusy || state.over) return; event.preventDefault(); isDown = true; clearTimeout(hintTimer); chain = []; const cell = cellAt(event); extend(cell); };
  root.onpointermove = event => { if (!isDown) return; for (const point of event.getCoalescedEvents?.() ?? [event]) extend(cellAt(point)); };
  root.onpointerup = root.onpointercancel = () => { if (!isDown) return; isDown = false; release(); wait(); };
  root.onclick = event => { const action = event.target.closest('[data-link]')?.dataset.link; if (action === 'again') start(); if (action === 'close') { clearTimeout(hintTimer); root.hidden = true; onClose(); } };
  start();
}
