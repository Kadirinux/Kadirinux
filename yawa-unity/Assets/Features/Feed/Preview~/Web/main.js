// Uygulamanın kabuğu: C# oturumunu akışa, sayfalara ve bildirimlere bağlar.
import { $, amount, bump, buzz, calm, centerOf, esc, fly, muted, readSave, setMuted, setSoundSource, setStill, sound, still, wakeSound, writeSave } from './kit.js';
import { openGame } from './runtime.js';
import { openStudio } from './photo.js';
import { TABS, arrangeFeed, countReady, seasonParty, button, chats, explore, goal, icon, giftText, makeView, nazar, post, priceRings, shop, town } from './views.js';
import { PAGES, nudge } from './pages.js';
import { openLink } from './link.js';

const TOAST_MS = 2400, TOAST_RETRY_MS = 600, SCROLL_REST_MS = 160, TOAST_STEP = 6, TOAST_BAR_TOP = 2, TOAST_MARGIN = 12, TOAST_HEAD_LEFT = 72, TOAST_TOP_GAP = 22, TOAST_BOTTOM_GAP = 24, TOAST_AVOIDS = '.price,.story,.btn,.stepper,.act,.needed,.goal,.wish,.hot button,.mail,.tiles button,.pin,.wallet,.stats,.parts,#fresh,.link', MAX_WAITING = 3, COUNT_MS = 450, SAVE_EVERY_MS = 5000, PAPER_BITS = 46, DOUBLE_TAP_MS = 320, PULL = 70, RACK_GAP = 100, TUCK_FROM = 140, TUCK_STEP = 6;
const NOTICE_SOUND = { SoldWithProfit: 'Coins', SoldWithLoss: 'SmallLoss', RoyaltyReceived: 'Coins', TaxPaid: 'Pencil', AidReceived: 'Goods', TruckReturned: 'Coins', NewsPublished: 'Paper', RumorHeard: 'Paper', ChapterOpened: 'DoorBell', ChapterCompleted: 'Fanfare', SeasonEnded: 'Fanfare', DreamCompleted: 'Fanfare', FollowerGained: 'Follow', OfferReceived: 'DoorBell', OfferAccepted: 'Seal', OfferRejected: 'Reject', OfferClosed: 'Paper', CommentReceived: 'Paper', BargainListed: 'DoorBell' };
const ACTION_SOUND = { buy: 'Goods', restock: 'Goods', gem: 'Fanfare', share: 'Stamp', cancel: 'Paper', order: 'Coins', follow: 'Follow', offer: 'Pencil', accept: 'Coins', reject: 'Paper', withdraw: 'Paper', say: 'Pencil', ask: 'Pencil', like: 'Follow', give: 'Goods', giveall: 'Goods', use: 'Goods', fetch: 'Goods' };
let game, studio, now, view, dayMinutes = 0, tab = 'home', feed = [], pages = [], party = null, isLinkOpen = false, isPlaying = false, shownMoney = 0, moneyFrom = 0, moneyStart = 0, lastTalk = null, lastFrame = 0, isHeld = false, isStale = false, canSave = true, savedAt = 0, toastEnd = 0, shownToast = null, scrollRest = 0, lastTap = { id: '', at: 0 };
const waiting = [], liked = new Set(), counts = new Map(), scrolls = {};
const find = id => now.products.find(p => p.id === id), pic = id => `<img class="pic" alt="" src="${studio.thumb('good:' + id)}">`, page = () => pages.at(-1);

// ------------------------------------------------------------ çizim

/** Açılacak yerler (dreams) ile açılmış yerlerin devam dilekleri (chapters) ekranda ayrı yaşar. */
function readNow() { now = JSON.parse(game.Snapshot()); now.chapters = now.dreams.filter(d => d.home); now.dreams = now.dreams.filter(d => !d.home); }
function drawAll() {
  readNow(); view = makeView({ now, studio, liked, counts, dayMinutes });
  if (moneyStart === 0) shownMoney = now.balance; if (now.balance !== shownMoney) { moneyFrom = shownMoney; moneyStart = performance.now(); }
  $('money').textContent = amount(shownMoney); $('bell').innerHTML = `${icon('bell')}${now.unreadActivities ? `<u>${Math.min(99, now.unreadActivities)}</u>` : ''}`; $('depot').innerHTML = icon('box') + (now.storeUsed >= now.storeRoom ? '<u>dolu</u>' : ''); const asks = now.unreadMessages, portrait = view.face(now.player); if ($('self').portrait !== portrait) { $('self').portrait = portrait; $('self').innerHTML = portrait; }
  for (const b of $('tabs').children) { b.toggleAttribute('aria-current', b.dataset.tab === tab); if (b.dataset.tab !== 'home') b.querySelector('u').textContent = b.dataset.tab === 'chat' && asks ? asks : b.dataset.tab === 'town' && countReady(now) ? countReady(now) : ''; }
  drawTab(); for (const state of pages) drawPage(state, false); lastTalk = null;
}
function drawTab() {
  const root = $('view'); if (tab === 'home') { drawFeed(); return; }
  root.className = tab; root.innerHTML = tab === 'search' ? explore(view) : tab === 'chat' ? chats(view) : tab === 'town' ? town(view) : shop(view); studio.fill(root);
}
/** Akış yerinde güncellenir: satılan gönderi damgalanır, yenisi düğmeyle gelir. */
function drawFeed(isNew) {
  const root = $('view'), tail = root.querySelector('.feed');
  if (isNew || !tail || root.className !== 'home') { feed = arrangeFeed(now); root.className = 'home'; root.innerHTML = `<nav class="line" data-t="tutorial-news">${priceRings(view)}</nav><div class="aim">${goal(view)}</div><div class="shelf"><button id="fresh" data-do="fresh" hidden></button></div><div class="feed">${feed.map(key => `<article class="post ${key[0]}" data-key="${esc(key)}">${post(view, key)}</article>`).join('')}</div><p class="end-note">Meydanı gezdin. Yeni ilanlar için aşağı çek.</p>`; for (const node of root.querySelectorAll('article')) node.html = post(view, node.dataset.key); studio.fill(root); }
  else {
    const row = root.querySelector('.line'), left = row.scrollLeft; row.innerHTML = priceRings(view); row.scrollLeft = left; root.querySelector('.aim').innerHTML = goal(view);
    for (const node of tail.children) { const html = post(view, node.dataset.key); if (html === node.html) continue; if (!html) { node.classList.add(node.dataset.key[0] === 'l' ? 'sold' : 'past'); continue; } node.html = html; const shot = node.querySelector('.shot img'); node.innerHTML = html; const next = node.querySelector('.shot img'); if (shot && next && shot.dataset.photo === next.dataset.photo) next.replaceWith(shot); studio.fill(node); }
  }
  const fresh = now.listings.filter(l => view.find(l.product)?.near && !feed.includes('l:' + l.id)).length; $('fresh').hidden = !fresh; $('fresh').innerHTML = `${icon('up')}${fresh} yeni ilan`; $('tabs').children[0].querySelector('u').textContent = fresh || '';
}
function refreshFeed() { drawFeed(true); $('view').scrollTo({ top: 0, behavior: calm ? 'auto' : 'smooth' }); }
function show(next) {
  while (pages.length) back(true); if (next === tab && next === 'home') refreshFeed(); else if (next === tab) $('view').scrollTop = 0; else { scrolls[tab] = $('view').scrollTop; tab = next; drawAll(); $('view').scrollTop = next === 'home' ? scrolls.home ?? 0 : 0; }
  scrollFrom = $('view').scrollTop; tuck(false); rehangToast(); if (next === 'search') game.NotifyTutorial('MarketOpened');
}

// ------------------------------------------------------------ sayfalar

function open(kind, id, extra) {
  const state = { kind, id, ...extra }, type = PAGES[kind], node = document.createElement('section'); node.className = `page ${kind}${type.isLow ? ' low' : ''}`; node.innerHTML = `${type.isLow ? '<button class="shade" data-do="back" aria-label="Kapat"></button>' : ''}<div class="sheet"><header><button data-do="back" aria-label="Geri">${icon(type.isLow ? 'close' : 'back')}</button><h2></h2></header><div class="body"></div><footer></footer></div>`;
  state.node = node; pages.push(state); $('pages').append(node); drawPage(state, true); if (kind === 'compose') game.NotifyTutorial('SellSheetOpened'); lastTalk = null; rehangToast(); return state;
}
function drawPage(state, isForced) {
  const type = PAGES[state.kind], { node } = state, body = node.querySelector('.body'), foot = node.querySelector('footer'), isWriting = foot.contains(document.activeElement) || body.contains(document.activeElement) && document.activeElement.tagName === 'INPUT';
  if (isForced || !type.isForm) { const top = body.scrollTop; node.querySelector('h2').innerHTML = type.title(state, view); body.innerHTML = type.body(state, view); foot.innerHTML = type.foot?.(state, view) ?? ''; body.scrollTop = top; }
  // Sohbet ve yorumlar canlıdır: yazı kutusuna dokunmadan yalnızca konuşma yenilenir.
  else if (state.kind === 'chat' || state.kind === 'talk') { const html = type.body(state, view); if (html !== state.html) { state.html = html; body.innerHTML = html; body.scrollTop = body.scrollHeight; } if (!isWriting && !(state.kind === 'chat' && state.isBidding)) { const next = type.foot(state, view); if (next !== state.foot) { state.foot = next; foot.innerHTML = next; } } }
  if (isForced && type.isBottom) body.scrollTop = body.scrollHeight; type.refresh?.(node, state, game); studio.fill(node); if (state.kind === 'chat' && state === page() && now.messages.some(m => m.person === state.id && m.unread)) { game.MarkRead(state.id); isStale = true; }
}
function back(isInstant) { const state = pages.pop(); if (!state) return; lastTalk = null; if (isInstant || calm) state.node.remove(); else { state.node.classList.add('leaving'); setTimeout(() => state.node.remove(), 190); } rehangToast(); }

// ------------------------------------------------------------ kutlama

const paperBits = () => `<div class="bits">${Array.from({ length: calm ? 0 : PAPER_BITS }, (_, k) => `<i style="--x:${(k * 37) % 100}%;--d:${(k * 53) % 90 / 100}s;--t:${k * 71 % 360}deg" class="c${k % 5}"></i>`).join('')}</div>`;
/** Hayal gerçekleşince gri yer renklenir; oyunun asıl ödülü bu andır. */
function openParty(d) {
  party = d; waiting.length = 0; hideToast();
  $('party').innerHTML = `<i class="rays"></i><h1>${esc(d.place)} açıldı!</h1><div class="reveal"><img alt="" src="${studio.place(d.model, false)}"><img alt="${esc(d.place)}" src="${studio.place(d.model, true)}"></div><div class="speaker">${view.face(d.person, 'mid')}<div class="balloon"><b>${esc(d.person)}</b><p>${esc(d.thanks)}</p></div></div><p class="gift">${giftText(view, d)}</p>${button(d.work.ready ? 'Hadi kullan' : 'Kasabaya bak', 'party', 'main wide')}${paperBits()}`;
  $('party').hidden = false; buzz('heavy');
}
/** Devam dileği: bina zaten renklidir, bu kez önüne yeni bir şey konur. */
function openThanks(d) {
  party = d; $('party').innerHTML = `<h1>${esc(d.title)}</h1><div class="reveal still"><img alt="${esc(d.place)}" src="${studio.place(d.model, true, view.propsOf(d.home))}"></div><div class="speaker">${view.face(d.person, 'mid')}<div class="balloon"><b>${esc(d.person)}</b><p>${esc(d.thanks)}</p></div></div>${button('Ne güzel', 'party', 'main wide')}`; $('party').hidden = false; buzz('good');
}
function openSeason() {
  const raw = game.LastSeason(); if (!raw) return; const recap = JSON.parse(raw); party = { isSeason: true }; waiting.length = 0; // Eski sezonun haberleri yeni sezonda yanıltır.
  $('party').innerHTML = seasonParty(view, recap) + paperBits(); $('party').hidden = false; buzz('heavy');
}
function closeParty() { const next = party?.isSeason ? 'home' : 'town', isFirst = !now.named && !party?.isSeason, place = party?.home === '' ? party.id : ''; party = null; $('party').hidden = true; $('party').innerHTML = ''; show(next); $('view').scrollTop = 0; if (place) open('dream', place); if (isFirst) openName(); }
/** Ad, oyuncu ilk binasını açınca sorulur: o an yazacak bir yeri ve nedeni vardır. */
function openName() { open('name', '', { face: now.face, name: now.named ? now.player : '', faces: Array.from({ length: game.PlayerFaceCount() }, (_, k) => studio.face('me:' + k)) }); }
/** Oyuncu dönünce sorulur; kısa yoklukta C# boş döner ve hiçbir şey açılmaz. */
function comeBack(seconds = Date.now() / 1000) { const raw = game.ComeBack(seconds); if (!raw) return; readNow(); while (pages.length) back(true); open('return', '', { report: JSON.parse(raw) }); drawAll(); sound('DoorBell'); }

// ------------------------------------------------------------ bildirim ve etkiler

/** Sırası gelince gösterilir. Oyuncunun kendi işinin sonucu (isOwn) öğreticiyi beklemez; hatası ise herkesin önüne geçer. */
function toast(text, { isBad = false, isOwn = isBad } = {}) { if (isBad) { waiting.length = 0; toastEnd = 0; } waiting.push({ text, isBad, isOwn }); while (waiting.length > MAX_WAITING) waiting.shift(); }
/** Açık sayfada zaten yazan haber ayrıca bildirim olmaz: sohbetteki yanıt, bildirimler listesi. */
const isOnScreen = text => (!page() && tab === 'home' && [...document.querySelectorAll('.headline,.said p')].some(node => text.endsWith(node.textContent) && node.getBoundingClientRect().bottom > 0 && node.getBoundingClientRect().top < innerHeight)) || page()?.kind === 'activity' || (page()?.kind === 'chat' && text.startsWith(page().id));
/** Bildirimin fiyat, sayı ve düğme örtmeden durabileceği yer. Sayfalarda başlık, sekmelerde boş bir aralık; yoksa null. */
function findToastSpot(height) {
  const frame = $('game').getBoundingClientRect(), head = page()?.node.querySelector('header'); if (head) { const box = head.getBoundingClientRect(); return { top: box.top - frame.top + 6, left: TOAST_HEAD_LEFT, right: TOAST_MARGIN }; }
  const area = $('view').getBoundingClientRect(), bottom = area.bottom - TOAST_BOTTOM_GAP, blocks = [...$('view').querySelectorAll(TOAST_AVOIDS)].map(node => node.getBoundingClientRect()).filter(box => box.width && box.bottom > area.top && box.top < area.bottom);
  for (let y = bottom - height; y >= $('top').getBoundingClientRect().bottom + TOAST_TOP_GAP; y -= TOAST_STEP) if (blocks.every(box => box.bottom <= y || box.top >= y + height)) return { top: y - frame.top, left: TOAST_MARGIN, right: TOAST_MARGIN };
  return null;
}
function hideToast() { $('toast').classList.remove('show'); }
function placeToast(isRequired) {
  const node = $('toast'); Object.assign(node.style, { left: `${TOAST_MARGIN}px`, right: `${TOAST_MARGIN}px` }); let spot = findToastSpot(node.offsetHeight);
  // Kendi işinin sonucu mutlaka görünmeli; boş yer yoksa üst çubuğun üstüne iner, fiyat ve düğme yine açık kalır.
  if (!spot && isRequired) { tuck(false); spot = { top: TOAST_BAR_TOP, left: TOAST_MARGIN, right: TOAST_MARGIN }; } if (!spot) return false; Object.assign(node.style, { top: `${spot.top}px`, left: `${spot.left}px`, right: `${spot.right}px` }); return true;
}
function stepToast(time) {
  if (time < toastEnd || isLinkOpen || party) return; const isTeaching = !$('talk').hidden, index = waiting.findIndex(item => item.isOwn || !isTeaching), next = waiting[index], node = $('toast'); if (!next) { hideToast(); return; }
  node.className = next.isBad ? 'wrong' : ''; node.textContent = next.text; if (!placeToast(next.isOwn)) { toastEnd = time + TOAST_RETRY_MS; return; }
  waiting.splice(index, 1); shownToast = next; void node.offsetWidth; node.classList.add('show'); toastEnd = time + TOAST_MS;
}
/** Ekran değişince eski yerindeki bildirim fiyat ve düğmelerin üstünde kalırdı; yeni ekranda boş yer arar. */
function rehangToast() { if (!shownToast || !$('toast').classList.contains('show')) return; hideToast(); requestAnimationFrame(() => { if (performance.now() < toastEnd && placeToast(false)) $('toast').classList.add('show'); }); }
function payIn(from) { tuck(false); for (let i = 0; i < 6; i++) fly('<i class="coin"></i>', from, centerOf($('purse')), { delay: i * 60, size: 26, onEnd: () => { sound('CoinTick', 1 + i * .06); bump($('purse')); } }); }
function onNotice(n) {
  sound(NOTICE_SOUND[n.kind] ?? 'Paper'); if (n.kind === 'DreamCompleted') { openParty(now.dreams.filter(d => d.done && d.person === n.person).at(-1)); return; } if (n.kind === 'ChapterCompleted') { openThanks(now.chapters.filter(d => d.done && d.person === n.person).at(-1)); return; } if (n.kind === 'SeasonEnded') { openSeason(); return; } if (!isOnScreen(n.text)) toast(n.text); if (n.kind === 'FollowerGained') bump($('bell'));
  if (n.kind === 'SoldWithProfit' || n.kind === 'TruckReturned') { buzz('good'); payIn({ x: $('game').clientWidth / 2, y: $('game').clientHeight * .6 }); } if (n.kind === 'OfferReceived') bump($('tabs').children[3]);
}
/** Aşağı inerken üst çubuk toplanıp gönderilere yer açar, yukarı dönünce iner. Öğretici keseyi gösterebildiği için o sırada kapanmaz. */
let scrollFrom = 0;
function tuck(isTucked) { $('game').classList.toggle('tucked', isTucked); }
function stepAwning() { const top = $('view').scrollTop, moved = top - scrollFrom; if (top < TUCK_FROM) tuck(false); else if (Math.abs(moved) > TUCK_STEP) tuck(moved > 0 && !$('game').classList.contains('teaching')); if (Math.abs(moved) > TUCK_STEP || top < TUCK_FROM) scrollFrom = top; }
function heart(at) { if (calm) return; const node = document.createElement('div'); node.className = 'heart'; node.style.left = `${at.x}px`; node.style.top = `${at.y}px`; node.innerHTML = nazar; $('air').append(node); setTimeout(() => node.remove(), 750); }

function act(action, id, quantity, price, source) {
  const at = centerOf(source), owned = action === 'buy' ? now.listings.find(l => l.id === id)?.product : id, result = game.Act({ gem: 'restock', share: 'list' }[action] ?? action, id, quantity, price);
  if (result[0] === '-') { sound('Reject'); buzz('bad'); source.classList.remove('shake'); void source.offsetWidth; source.classList.add('shake'); toast(result.slice(1), { isBad: true }); return false; }
  sound(ACTION_SOUND[action]); buzz('good'); if (!['follow', 'accept', 'reject', 'withdraw', 'offer', 'give'].includes(action)) toast(result.slice(1), { isOwn: true });
  if (['buy', 'restock', 'gem'].includes(action)) for (let i = 0; i < Math.min(4, quantity); i++) fly(pic(owned), at, centerOf($('self')), { delay: i * 90, size: 52, onEnd: () => bump($('self')) });
  if (['accept', 'order'].includes(action)) payIn(at); return true;
}

// ------------------------------------------------------------ dokunuşlar

function share(node) {
  const state = page(), caption = (state.caption ?? '').trim(), before = new Set(now.listings.map(l => l.id)); if (!act('share', state.id, state.quantity, state.price, node)) return;
  // Açıklama, satıcının kendi gönderisine yazdığı ilk yorumdur; bütün tüccarlar görür.
  const mine = JSON.parse(game.Snapshot()).listings.find(l => l.mine && !before.has(l.id)); if (caption && mine) { const said = game.Comment(mine.id, caption, ''); if (said[0] === '-') toast(said.slice(1), { isBad: true }); }
  while (pages.length) back(true); tab = 'home'; $('view').className = ''; drawAll(); $('view').scrollTop = 0; const card = $('view').querySelector(`[data-key="l:${mine?.id}"]`); if (card) { card.classList.add('fresh'); $('view').scrollTop = Math.max(0, card.offsetTop - 170); }
}
/** Verilen mal kasabalının eline uçar. */
function give(node) {
  const { id, product, count } = node.dataset, from = centerOf(node), hand = page()?.node.querySelector('.speaker .face'), to = hand ? centerOf(hand) : from; if (!act('give', `${id}:${product}`, Number(count), '', node)) return;
  for (let i = 0; i < Math.min(5, Number(count)); i++) fly(pic(product), from, to, { delay: i * 80, size: 48, onEnd: () => sound('CoinTick', 1 + i * .08) });
}
/** Sıradaki iş düğmesi: bu hayale verilebilecek her şeyi tek dokunuşta verir. */
function giveAll(node) {
  const { id } = node.dataset, from = centerOf(node), to = centerOf(node.parentNode.querySelector('img'));
  for (const n of view.findDream(id).needs) { const count = Math.min(n.needed - n.given, view.find(n.product).owned); if (count <= 0) continue; if (!act('give', `${id}:${n.product}`, count, '', node)) return; for (let i = 0; i < Math.min(4, count); i++) fly(pic(n.product), from, to, { delay: i * 80, size: 40, onEnd: () => sound('CoinTick', 1 + i * .08) }); }
}
/** Açılmış yerin işini yaptırır; gelen mal depoya uçar. */
function useOf(node) {
  const { id, product } = node.dataset, { work } = view.findDream(id), at = centerOf(node); if (!act('use', `${id}:${product}`, 1, '', node)) return;
  const gift = { Bake: 'ekmek', Swap: 'elma' }[work.kind]; for (let i = 0; gift && i < 4; i++) fly(pic(gift), at, centerOf($('self')), { delay: i * 90, size: 48, onEnd: () => bump($('self')) });
}
function say(node) {
  const state = page(), input = $('words'), text = node.dataset.text ?? input.value, l = now.listings.find(item => item.id === state.id), others = now.comments.filter(c => c.listing === state.id && !c.mine), result = game.Comment(state.id, text, l?.mine ? others.at(-1)?.id ?? '' : '');
  if (result[0] === '-') { sound('Reject'); toast(result.slice(1), { isBad: true }); return; } sound('Pencil'); input.value = ''; input.blur(); drawAll();
}
function like(id, isOn, at) { if (isOn && liked.has(id)) { heart(at); return; } if (liked.has(id)) liked.delete(id); else { liked.add(id); sound('Follow'); buzz('light'); heart(at); } drawAll(); }

const DO = {
  tab: (id, node) => node.dataset.tab === 'plus' ? open('compose') : show({ market: 'search' }[node.dataset.tab] ?? node.dataset.tab), back: () => back(), none() {}, fresh: refreshFeed, wallet: () => show('me'), depot: () => { show('me'); const rack = $('view').querySelector('.rack'); $('view').scrollTop = rack.offsetTop - RACK_GAP; }, link: startLink, give: (id, node) => give(node), giveall: (id, node) => giveAll(node), fetch: (id, node) => act('restock', id, Number(node.dataset.count), '', node), party: closeParty, dream: id => open('dream', id), welcome: (id, node) => { const { total } = page().report; if (total) payIn(centerOf(node)); back(); show('me'); },
  product: id => open('product', id), post: id => open('post', id), person: id => id === now.player ? show('me') : open('person', id), ranks: () => open('ranks'), settings: () => open('settings'), brand: () => open('brand'), talk: id => open('talk', id), compose: id => open('compose', id), use: (id, node) => useOf(node),
  activity: () => { open('activity'); game.MarkActivitiesRead(); isStale = true; }, chat: id => open('chat', id), deal: id => open('chat', now.listings.find(l => l.id === id)?.seller, { listing: id, isBidding: !now.offers.some(o => o.mine && o.listing === id) }),
  pick: id => { page().listing = id; page().quantity = 1; drawPage(page(), true); }, bid: () => { page().isBidding = true; drawPage(page(), true); }, unbid: () => { page().isBidding = false; drawPage(page(), true); }, choose: id => { Object.assign(page(), { id, price: undefined, quantity: undefined }); drawPage(page(), true); },
  ask: () => { const state = page(), result = game.Ask(state.listing, 'Son fiyatın ne olur?'); if (result[0] === '-') { sound('Reject'); toast(result.slice(1), { isBad: true }); } else { sound('Pencil'); drawAll(); } },
  offer: (id, node) => { const state = page(); if (act('offer', id, state.quantity, state.price, node)) { state.isBidding = false; drawAll(); drawPage(state, true); } },
  buy: (id, node) => { if (act('buy', id, Number(node.dataset.count), '', node)) counts.delete(id); }, restock: (id, node) => act('restock', id, page().quantity, '', node), gem: (id, node) => act('gem', id, 1, '', node), share: (id, node) => share(node), say: (id, node) => say(node), like: (id, node) => like(id, false, centerOf(node)),
  cancel: (id, node) => act('cancel', id, 0, '', node), order: (id, node) => act('order', id, 0, '', node), follow: (id, node) => act('follow', id, 0, '', node), accept: (id, node) => act('accept', id, 0, '', node), reject: (id, node) => act('reject', id, 0, '', node), withdraw: (id, node) => act('withdraw', id, 0, '', node),
  stamp: () => { const result = game.CreateBrand($('brand').value, $('good').value, $('base').value); if (result[0] === '-') { sound('Reject'); page().node.querySelector('.quote').innerHTML = `<b class="bad">${esc(result.slice(1))}</b>`; } else { sound('Fanfare'); toast(result.slice(1), { isOwn: true }); back(); } },
  name: openName, face: id => { const state = page(); state.face = Number(id); drawPage(state, true); }, still: () => { setStill(!still()); buzz('good'); drawPage(page(), true); },
  rename: () => { const state = page(), problem = game.Rename(state.name ?? '', state.face); if (problem) { sound('Reject'); state.problem = problem; drawPage(state, true); return; } sound('Seal'); buzz('good'); back(); },
  mute: () => { setMuted(!muted()); drawPage(page(), true); }, restart: () => { const state = page(); if (!state.isSure) { state.isSure = true; drawPage(state, true); return; } canSave = false; writeSave(''); location.reload(); },
};
function startLink() { if (isLinkOpen) return; isLinkOpen = true; $('toast').className = ''; openLink({ game, pic, info: () => { readNow(); return { left: now.linkLeft }; }, onClose() { isLinkOpen = false; drawAll(); } }); }

$('game').addEventListener('click', event => {
  if (!isPlaying) return; const step = event.target.closest('[data-step]'), push = event.target.closest('[data-nudge]'), state = page(), box = step?.closest('[data-listing]');
  if (box) { const id = box.dataset.listing, value = parseInt(step.parentNode.querySelector('output').textContent, 10) + Number(step.dataset.step); counts.set(id, Math.max(1, Math.min(Number(step.parentNode.dataset.max), value))); sound('Tap', 1 + value * .01); drawAll(); return; }
  if (step && state) { const max = Number(step.parentNode.dataset.max), value = step.dataset.step === 'max' ? max : (state.quantity ?? 1) + Number(step.dataset.step); state.quantity = Math.max(1, Math.min(max, value)); sound('Tap', 1 + state.quantity * .01); if (state.kind === 'chat') { step.parentNode.querySelector('output').textContent = state.quantity; drawPage(state, false); } else drawPage(state, true); return; }
  if (push && state) { state.price = nudge(state.price, push.dataset.nudge); $('price').value = state.price; sound('Tap'); drawPage(state, false); return; }
  const node = event.target.closest('[data-do],[data-tab]');
  const shot = !node && event.target.closest('[data-like]'); if (shot) { const time = performance.now(), id = shot.dataset.like; if (lastTap.id === id && time - lastTap.at < DOUBLE_TAP_MS) { const b = $('game').getBoundingClientRect(); like(id, true, { x: event.clientX - b.left, y: event.clientY - b.top }); lastTap.id = ''; } else lastTap = { id, at: time }; return; }
  if (!node || node.disabled) return; const name = node.dataset.do ?? 'tab'; if (!ACTION_SOUND[name]) sound(name === 'tab' ? 'TabTap' : 'Tap'); DO[name](node.dataset.id, node); flushChanges();
});
$('pages').addEventListener('input', event => { const state = page(); if (!state) return; const { id, value } = event.target; if (id === 'price') state.price = value; if (id === 'bid') state.percent = Number(value); if (id === 'caption') state.caption = value; if (id === 'nick') state.name = value; if (id === 'price' || id === 'bid') drawPage(state, false); });
$('pages').addEventListener('keydown', event => { if (event.key === 'Enter' && event.target.id === 'words') page().node.querySelector('.write [data-do=say]').click(); });
addEventListener('keydown', event => { if (event.key === 'Escape') { if (party) closeParty(); else back(); } });
$('talk').addEventListener('click', event => { event.stopPropagation(); if (event.target.id === 'skip') game.SkipTutorial(); else game.TapTalk(); });
addEventListener('pointerdown', () => { isHeld = true; wakeSound(); }); // Kaydırınca altındaki içerik değişir: bildirim çekilir, durunca yeni boş yerinde sürer.
$('view').addEventListener('scroll', stepAwning, { passive: true });
$('view').addEventListener('scroll', () => { if (!shownToast || !$('toast').classList.contains('show') || page()) return; hideToast(); clearTimeout(scrollRest); scrollRest = setTimeout(() => { if (performance.now() < toastEnd && placeToast(false)) $('toast').classList.add('show'); }, SCROLL_REST_MS); }, { passive: true });
for (const name of ['pointerup', 'pointercancel', 'blur']) addEventListener(name, () => { isHeld = false; });
// En üstteyken aşağı çekmek akışı yeniler.
let pullFrom = null; $('view').addEventListener('touchstart', event => { pullFrom = tab === 'home' && $('view').scrollTop <= 0 ? event.touches[0].clientY : null; }, { passive: true }); $('view').addEventListener('touchend', event => { if (pullFrom !== null && event.changedTouches[0].clientY - pullFrom > PULL) { sound('Paper'); refreshFeed(); } pullFrom = null; }, { passive: true });

// ------------------------------------------------------------ öğretici ve döngü

function setGlow(target) {
  // Dokunulacak yer listenin altında kalmışsa ortaya gelir; oyuncu aramak zorunda kalmaz.
  const scroller = target?.closest('.body, #view'); if (scroller && !target.classList.contains('glow')) { const box = target.getBoundingClientRect(), area = scroller.getBoundingClientRect(); if (box.top < area.top || box.bottom > area.bottom) target.scrollIntoView({ block: 'center' }); }
  for (const old of document.querySelectorAll('.glow')) if (old !== target) old.classList.remove('glow'); target?.classList.add('glow');
}
/** Öğretici, telefon bildirimi gibi üstten gelir. Eşlikçilerin öğretici dışındaki sözleri gösterilmez. */
function drawTalk() {
  const raw = isLinkOpen || party || page()?.kind === 'name' ? '' : game.Talk(); if (raw === lastTalk) return; lastTalk = raw; const line = raw ? JSON.parse(raw) : null, node = $('talk'); node.hidden = !line?.lesson; $('game').classList.toggle('teaching', !node.hidden); if (node.hidden) { setGlow(null); return; }
  const image = node.querySelector('img'), src = studio.face('cast:' + line.who); if (image.src !== src) image.src = src; node.querySelector('b').textContent = line.name; node.querySelector('em').innerHTML = `${esc(line.shown)}<s>${esc(line.text.slice(line.shown.length))}</s>`; node.classList.toggle('next', line.next);
  // En içteki görünen hedef ışıklanır; oyuncu sayfayı kapatırsa bir dıştakine döner.
  const top = page()?.node; setGlow(line.targets.split(' ').map(name => name && [...document.querySelectorAll(`[data-t="${name}"]`)].find(item => item.offsetParent && (!top || top.contains(item)))).find(Boolean) ?? (line.targets ? top?.querySelector('header [data-do=back]') : null));
}
function flushChanges() { if (game.Update(0, true, true)) drawAll(); let raw; while ((raw = game.TakeNotice())) onNotice(JSON.parse(raw)); }
// İlk bina açılmadan çıkan dersi baştan görür; açan oyuncu emeğini kaybetmez.
function save() { if (canSave && isPlaying && (now.settled || !game.IsTutorialRunning())) writeSave(game.Save(Date.now() / 1000)); }
addEventListener('pagehide', save); document.addEventListener('visibilitychange', () => { if (document.hidden) save(); else if (isPlaying) comeBack(); });
function frame(time) {
  requestAnimationFrame(frame); const dt = Math.min(.1, (time - lastFrame) / 1000); lastFrame = time; if (document.hidden || !isPlaying) return;
  // Fiyat yazarken pazar durur; sohbette ve yorumda sürer, çünkü yanıt beklenir.
  const state = page(), isPaused = isLinkOpen || party || state?.kind === 'compose' || state?.kind === 'brand' || state?.kind === 'name' || (state?.kind === 'chat' && state.isBidding);
  if (game.Update(dt, Boolean(isPaused), isLinkOpen)) isStale = true; if (isStale && !isHeld) { isStale = false; drawAll(); } let raw; while ((raw = game.TakeNotice())) onNotice(JSON.parse(raw));
  if (moneyStart && shownMoney !== now.balance) { const t = calm ? 1 : Math.min(1, (time - moneyStart) / COUNT_MS); shownMoney = t >= 1 ? now.balance : moneyFrom + (now.balance - moneyFrom) * (1 - (1 - t) ** 3); $('money').textContent = amount(t >= 1 ? shownMoney : Math.round(shownMoney)); }
  if (time - savedAt > SAVE_EVERY_MS) { savedAt = time; save(); } drawTalk(); stepToast(time);
}

// ------------------------------------------------------------ açılış

/** Bozuk kayıt oyunu kilitlemesin: silinir ve sayfa temiz açılır. */
function resume(saved) { try { return game.Resume(saved, calm); } catch (error) { console.warn('Kayıt açılamadı', error); canSave = false; writeSave(''); location.reload(); throw error; } }
function begin() { isPlaying = true; drawAll(); moneyStart = 1; lastFrame = performance.now(); }
const seedOf = params => Number(params.get('seed')) || Math.floor(Math.random() * 1e9) + 1;
async function boot() {
  const bar = value => { $('bar').style.width = `${value * 100}%`; }, params = new URLSearchParams(location.search);
  $('tabs').innerHTML = TABS.map(([id, name, lesson, sign]) => `<button data-tab="${id}" data-t="tutorial-tab-${lesson}" aria-label="${name}">${icon(sign)}<span>${name}</span><u></u></button>`).join('');
  game = await openGame(bar); dayMinutes = game.MinutesPerDay(); await document.fonts.ready; studio = openStudio(name => game.Model(name)); const names = game.SoundNames().split(' '); setSoundSource(name => new Float32Array(game.Sound(names.indexOf(name)).slice().buffer)); bar(1);
  // Adreste tohum varsa sınama yapılıyordur; oyuncunun kaydı açılmaz.
  canSave = !params.has('seed'); const saved = canSave ? readSave() : null; if (saved && resume(saved)) { begin(); comeBack(); } else { game.Start(seedOf(params), calm, params.has('atla')); begin(); }
  $('boot').remove(); requestAnimationFrame(frame); if (window.yawaShot) window.yawa = { drawTown(data) { now = data; now.chapters = now.dreams.filter(d => d.home); now.dreams = now.dreams.filter(d => !d.home); view = makeView({ now, studio, liked, counts, dayMinutes }); tab = 'town'; drawTab(); $('view').scrollTop = 0; }, studio, toast, quiet() { waiting.length = 0; toastEnd = 0; hideToast(); }, skip(hours) { for (let i = 0; i < hours; i++) game.Update(10, false, true); drawAll(); }, game, show, open, back, openParty, openSeason, openThanks, closeParty, comeBack, startLink, refreshFeed, get now() { return now; }, get page() { return page(); } };
}
boot().catch(error => { console.error(error); $('boot').innerHTML = '<p>Oyun açılamadı. İnternetini kontrol edip sayfayı yenile.</p>'; });
