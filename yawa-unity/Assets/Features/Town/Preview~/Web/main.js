// Oyunun kabuğu: C# oturumu, çarşı sahnesi ve ekranları birbirine bağlar.
import { $, amount, bump, buzz, calm, centerOf, coins, esc, fly, money, muted, readSave, setMuted, setSoundSource, sound, wakeSound, writeSave } from './kit.js';
import { openGame } from './runtime.js';
import { TABS, seasonPanel, shopPanel, storagePanel } from './screens.js';
import { SHEETS, nudge } from './sheets.js';
import { openLink } from './link.js';

const PANELS = { shop: shopPanel, storage: storagePanel, season: seasonPanel }, TOAST_MS = 2600, MAX_WAITING = 3, COUNT_MS = 450, TOP_SPACE = 104, MARKET_TOP = 124, MARKET_TOP_SHORT = 156, SHORT_STAGE = 640, SAVE_EVERY_MS = 5000;
const NOTICE_SOUND = { SoldWithProfit: 'Coins', SoldWithLoss: 'SmallLoss', RoyaltyReceived: 'Coins', TaxPaid: 'Pencil', AidReceived: 'Goods', NewsPublished: 'Paper', SeasonEnded: 'Fanfare', FollowerGained: 'Follow', OfferReceived: 'DoorBell', OfferAccepted: 'Seal', OfferRejected: 'Reject', OfferClosed: 'Paper', CommentReceived: 'Paper', BargainListed: 'DoorBell' };
const ACTION_SOUND = { buy: 'Goods', restock: 'Goods', restock1: 'Fanfare', list: 'Stamp', cancel: 'Paper', order: 'Coins', follow: 'Follow', send: 'Pencil', accept: 'Coins', reject: 'Paper', withdraw: 'Paper' };
let game, town, now, tab = 'shop', sheet = null, isLinkOpen = false, shownMoney = 0, moneyFrom = 0, moneyStart = 0, lastTalk = null, lastFrame = 0, isHeld = false, isStale = false, canSave = true, savedAt = 0;
const waiting = []; let toastEnd = 0;

const find = id => now.products.find(p => p.id === id);
const pic = id => `<img class="pic" alt="" src="${town.thumb('good:' + id)}">`;

// ------------------------------------------------------------ çizim

function drawAll() {
  now = JSON.parse(game.Snapshot());
  if (moneyStart === 0) shownMoney = now.balance; if (now.balance !== shownMoney) { moneyFrom = shownMoney; moneyStart = performance.now(); }
  $('followers').textContent = now.followers; $('date').innerHTML = `<b>${now.day}. gün</b>`; $('money').textContent = amount(shownMoney);
  const news = now.news[0]; $('news').innerHTML = news ? `${news.trend ? `<i class="${news.trend > 0 ? 'good' : 'bad'}">${news.trend > 0 ? '▲' : '▼'}</i>` : ''}<span>${esc(news.text)}</span>` : '<span>Pazar bugün sakin</span>';
  const asked = now.offers.filter(o => !o.mine).length; for (const b of $('tabs').children) { b.toggleAttribute('aria-current', b.dataset.tab === tab); b.querySelector('u').textContent = b.dataset.tab === 'shop' && asked ? asked : ''; }
  town.setMarket(now.products); town.setGoods(now.listings.filter(l => l.mine), now.inventory); town.setPodium(now.traders); town.refresh();
  drawPanel(); drawShelf(); drawSigns(); drawSheet(false);
}
function drawPanel() { const panel = $('panel'), draw = PANELS[tab]; panel.hidden = !draw; if (!draw) return; const top = panel.scrollTop; panel.innerHTML = draw(now, find, pic); panel.scrollTop = top; }
/** Dükkânı olmayan markalı mallar pazarın altındaki rafta durur. */
function drawShelf() { const brands = tab === 'market' ? now.products.filter(p => p.kind === 'Brand') : []; $('shelf').hidden = !brands.length; $('shelf').innerHTML = brands.map(p => `<button data-do="product" data-id="${esc(p.id)}">${pic(p.id)}<span>${esc(p.name)}<b>${amount(p.price)}</b></span></button>`).join(''); }

function drawSigns() {
  const signs = [];
  if (tab === 'market') {
    for (const p of now.products.filter(item => item.kind === 'Standard')) { const percent = Math.round(p.change * 100), mood = percent > 0 ? 'up' : percent < 0 ? 'down' : ''; signs.push({ key: p.id, at: () => town.signOf(p.id), html: `<button class="sign ${mood}" data-do="product" data-id="${p.id}"${p.id === 'ekmek' ? ' data-t="tutorial-product"' : ''}>${p.name}<b>${amount(p.price)}${mood ? `<i>${percent > 0 ? '▲' : '▼'}</i>` : ''}</b><small>Arz ${p.supply} · Talep ${p.demand}</small></button>` }); }
    for (const [id, name] of [['season', 'Meydan'], ['shop', 'Dükkânın'], ['storage', 'Depon']]) signs.push({ key: id, at: () => town.signOf(id), html: `<button class="spot" data-do="tab" data-tab="${id}">${name}</button>` });
  }
  if (tab === 'shop') { now.listings.filter(l => l.mine).slice(0, 3).forEach((l, k) => signs.push({ key: 's' + k, at: () => town.stallTag(k), html: `<span class="tag">${amount(l.price)}</span>` })); signs.push({ key: 'link', at: town.linkTag, html: '<button class="spot" data-do="link">Çay molası</button>' }); }
  if (tab === 'storage') now.inventory.slice(0, 6).forEach((item, k) => signs.push({ key: 'd' + k, at: () => town.depotTag(k), html: `<span class="tag">${item.quantity}</span>` }));
  if (tab === 'season') now.traders.slice(0, 3).forEach((t, k) => signs.push({ key: 'p' + k, at: () => town.podiumTag(k), html: `<span class="tag${t.me ? ' me' : ''}">${t.me ? 'Sen' : esc(t.name)}</span>` }));
  $('signs').innerHTML = signs.map(s => `<div class="pin">${s.html}</div>`).join(''); [...$('signs').children].forEach((node, k) => { node.at = signs[k].at; }); placeSigns();
}
function placeSigns() { const width = $('stage').clientWidth; for (const node of $('signs').children) { const { x, y } = node.at(), half = node.offsetWidth / 2 + 5; node.style.transform = `translate(${Math.max(half, Math.min(width - half, x))}px,${y}px) translate(-50%,-100%)`; } }

function look() { const height = PANELS[tab] ? $('panel').offsetHeight - 16 : 0; town.look(tab, { top: tab !== 'market' ? TOP_SPACE : $('stage').clientHeight < SHORT_STAGE ? MARKET_TOP_SHORT : MARKET_TOP, bottom: height }); }
function show(next) {
  if (sheet) closeSheet(); if (next !== tab) { tab = next; $('panel').scrollTop = 0; drawAll(); look(); $('panel').classList.remove('rise'); void $('panel').offsetWidth; $('panel').classList.add('rise'); }
  if (next === 'market') game.NotifyTutorial('MarketOpened');
}

// ------------------------------------------------------------ pencere

function openSheet(kind, id) { sheet = { kind, id }; $('sheet').hidden = false; drawSheet(true); $('sheet').querySelector('.card').scrollTop = 0; if (kind === 'sell') game.NotifyTutorial('SellSheetOpened'); }
function closeSheet() { lastTalk = null; sheet = null; $('sheet').hidden = true; }
/** Form pencereleri pazar değişince baştan çizilmez; yazılan yazı kaybolmasın. */
function drawSheet(isForced) { lastTalk = null; if (!sheet) return; const type = SHEETS[sheet.kind], card = $('sheet').querySelector('.card'); if (isForced || !type.isForm) { const top = card.scrollTop; card.innerHTML = `<button class="x" data-do="close" aria-label="Kapat">×</button>${type.draw(sheet, now, find, pic)}`; card.scrollTop = top; } type.refresh?.(card, sheet, game, now); }

// ------------------------------------------------------------ bildirim ve etkiler

function toast(text, isBad) { waiting.push([text, isBad]); while (waiting.length > MAX_WAITING) waiting.shift(); }
function stepToast(time) { if (time < toastEnd || isLinkOpen) return; const next = waiting.shift(), node = $('toast'); if (!next) { node.className = ''; return; } node.textContent = next[0]; node.className = ''; void node.offsetWidth; node.className = next[1] ? 'show wrong' : 'show'; toastEnd = time + TOAST_MS; }
function payIn(from) { for (let i = 0; i < 6; i++) fly('<i class="coin"></i>', from, centerOf($('purse')), { delay: i * 60, size: 26, onEnd: () => { sound('CoinTick', 1 + i * .06); bump($('purse')); } }); }
function payOut(to) { for (let i = 0; i < 4; i++) fly('<i class="coin"></i>', centerOf($('purse')), to, { delay: i * 45, size: 22 }); }
function onNotice(notice) {
  const isSale = notice.kind.startsWith('Sold') || notice.kind === 'RoyaltyReceived'; sound(NOTICE_SOUND[notice.kind] ?? 'Paper'); toast(notice.text, ['SoldWithLoss', 'TaxPaid', 'OfferRejected'].includes(notice.kind));
  if (isSale) { const slot = now.listings.filter(l => l.mine).findIndex(l => l.product === notice.product); town.sell(slot); payIn(tab === 'shop' || tab === 'market' ? town.placeAt('shop') : centerOf($('tabs').children[0])); buzz('good'); }
  if (notice.kind === 'FollowerGained') bump($('fans')); if (notice.kind === 'OfferReceived') { bump($('tabs').children[0]); buzz('good'); } if (notice.kind === 'OfferAccepted') fly(pic(notice.product), { x: innerWidth / 2, y: innerHeight / 2 }, centerOf($('tabs').children[2]));
}

function act(action, id, quantity, price, source) {
  const at = centerOf(source), owned = action === 'buy' ? now.listings.find(l => l.id === id)?.product : id, result = game.Act(action === 'restock1' ? 'restock' : action === 'send' ? 'offer' : action, id, quantity, price);
  if (result[0] === '-') { sound('Reject'); buzz('bad'); source.classList.remove('shake'); void source.offsetWidth; source.classList.add('shake'); toast(result.slice(1), true); return false; }
  sound(ACTION_SOUND[action]); buzz('good'); if (action !== 'follow') toast(result.slice(1));
  if (['buy', 'restock', 'restock1'].includes(action)) { payOut(at); for (let i = 0; i < Math.min(4, quantity); i++) fly(pic(owned), at, centerOf($('tabs').children[2]), { delay: 120 + i * 90, size: 52, onEnd: () => bump($('tabs').children[2]) }); }
  if (['accept', 'order'].includes(action)) payIn(at); if (action === 'list') fly(pic(id), at, centerOf($('tabs').children[0]), { size: 60 }); return true;
}

const DO = {
  tab: (id, node) => show(node.dataset.tab), close: closeSheet, product: id => openSheet('product', id), sell: id => openSheet('sell', id), offer: id => openSheet('offer', id), talk: id => openSheet('talk', id), brand: () => openSheet('brand'), settings: () => openSheet('settings'), link: startLink,
  news: () => { const news = now.news[0]; if (find(news?.product)) openSheet('product', news.product); },
  buy: (id, node) => act('buy', id, 1, '', node), restock: (id, node) => act('restock', id, sheet.quantity, '', node), restock1: (id, node) => act('restock1', id, 1, '', node),
  list: (id, node) => { if (act('list', id, sheet.quantity, sheet.price, node)) { closeSheet(); show('shop'); } }, send: (id, node) => { if (act('send', id, sheet.quantity, sheet.price, node)) closeSheet(); },
  cancel: (id, node) => act('cancel', id, 0, '', node), order: (id, node) => act('order', id, 0, '', node), follow: (id, node) => act('follow', id, 0, '', node), accept: (id, node) => act('accept', id, 0, '', node), reject: (id, node) => act('reject', id, 0, '', node), withdraw: (id, node) => act('withdraw', id, 0, '', node),
  say: (id, node) => { const input = $('words'), text = node.dataset.text ?? input.value, others = now.comments.filter(c => c.listing === sheet.id && !c.mine), result = game.Comment(sheet.id, text, find(now.listings.find(l => l.id === sheet.id)?.product) && now.listings.find(l => l.id === sheet.id).mine ? others.at(-1)?.id ?? '' : ''); if (result[0] === '-') { sound('Reject'); toast(result.slice(1), true); } else { sound('Pencil'); if (!node.dataset.text) input.value = ''; } },
  stamp: () => { const result = game.CreateBrand($('brand').value, $('good').value, $('base').value); if (result[0] === '-') { sound('Reject'); $('sheet').querySelector('.quote').innerHTML = `<b class="bad">${esc(result.slice(1))}</b>`; } else { sound('Fanfare'); toast(result.slice(1)); closeSheet(); } },
  mute: () => { setMuted(!muted()); drawSheet(true); }, restart: () => { canSave = false; writeSave(''); location.reload(); },
};

function startLink() { if (isLinkOpen) return; closeSheet(); isLinkOpen = true; $('toast').className = ''; town.sleep(true); openLink({ game, pic, info: () => { now = JSON.parse(game.Snapshot()); return { left: now.linkLeft }; }, onClose() { isLinkOpen = false; town.sleep(false); drawAll(); } }); }

$('game').addEventListener('click', event => {
  const step = event.target.closest('[data-step]'), share = event.target.closest('[data-nudge]'), action = event.target.closest('[data-do]'), go = event.target.closest('[data-tab]');
  if (step && sheet) { const max = Number(step.parentNode.dataset.max), value = step.dataset.step === 'max' ? max : (sheet.quantity ?? 1) + Number(step.dataset.step); sheet.quantity = Math.max(1, Math.min(max, value)); sound('Tap', 1 + sheet.quantity * .01); if (SHEETS[sheet.kind].isForm) { step.parentNode.querySelector('output').textContent = sheet.quantity; drawSheet(false); } else drawSheet(true); return; }
  if (share && sheet) { sheet.price = nudge(sheet.price, share.dataset.nudge); $('price').value = sheet.price; sound('Tap'); drawSheet(false); return; }
  const node = action ?? go; if (!node || node.disabled) return; const name = action ? action.dataset.do : 'tab'; if (!ACTION_SOUND[name]) sound(name === 'tab' ? 'TabTap' : 'Tap'); DO[name](node.dataset.id, node); flushChanges();
});
$('sheet').addEventListener('input', event => { if (!sheet) return; if (event.target.id === 'price') sheet.price = event.target.value; if (event.target.id === 'bid') sheet.percent = Number(event.target.value); if (['price', 'bid'].includes(event.target.id)) drawSheet(false); });
$('sheet').addEventListener('keydown', event => { if (event.key === 'Enter' && event.target.id === 'words') $('sheet').querySelector('.write [data-do=say]').click(); });
addEventListener('keydown', event => { if (event.key === 'Escape' && sheet) closeSheet(); });
$('talk').addEventListener('click', event => { event.stopPropagation(); if (event.target.id === 'skip') game.SkipTutorial(); else game.TapTalk(); });
addEventListener('pointerdown', () => { isHeld = true; wakeSound(); });
for (const name of ['pointerup', 'pointercancel', 'blur']) addEventListener(name, () => { isHeld = false; });

// ------------------------------------------------------------ eşlikçi ve döngü

function setGlow(target) { for (const old of document.querySelectorAll('.glow')) if (old !== target) old.classList.remove('glow'); target?.classList.add('glow'); }
function drawTalk() {
  const raw = isLinkOpen ? '' : game.Talk(); if (raw === lastTalk) return; lastTalk = raw; const line = raw ? JSON.parse(raw) : null, node = $('talk'), isHidden = !line || (sheet && !line.lesson);
  if (isHidden || !line.lesson) setGlow(null); node.hidden = isHidden; $('skip').hidden = !line?.lesson; town.speak(line?.who ?? null); if (isHidden) return;
  node.classList.toggle('high', !!sheet); node.style.bottom = sheet ? '' : `${$('tabs').offsetHeight + (PANELS[tab] ? $('panel').offsetHeight : $('shelf').offsetHeight) + 10}px`;
  const image = node.querySelector('img'), src = town.thumb('cast:' + line.who); if (image.src !== src) image.src = src; node.querySelector('b').textContent = line.name; node.querySelector('em').innerHTML = `${esc(line.shown)}<s>${esc(line.text.slice(line.shown.length))}</s>`; node.classList.toggle('next', line.next);
  // Öğretici en içteki görünen hedefi gösterir; oyuncu pencereyi kapatırsa bir dıştakine döner.
  setGlow(line.targets.split(' ').map(name => name && [...document.querySelectorAll(`[data-t="${name}"]`)].find(item => item.offsetParent)).find(Boolean));
}
function flushChanges() { if (game.Update(0, true, true)) { drawAll(); lastTalk = null; } let raw; while ((raw = game.TakeNotice())) onNotice(JSON.parse(raw)); }
// Öğretici bitmeden kaydedilmez; yarıda bırakan oyuncu dersi baştan görür.
function save() { if (canSave && now && !game.IsTutorialRunning()) writeSave(game.Save()); }
addEventListener('pagehide', save); document.addEventListener('visibilitychange', () => { if (document.hidden) save(); });
function frame(time) {
  requestAnimationFrame(frame); const dt = Math.min(.1, (time - lastFrame) / 1000); lastFrame = time; if (document.hidden) return;
  const isForm = sheet && SHEETS[sheet.kind].isForm && !SHEETS[sheet.kind].isLive, isLesson = game.IsTutorialRunning();
  // Parmak basılıyken ekran yeniden kurulursa dokunuş kaybolur; çizim parmak kalkınca yapılır.
  if (game.Update(dt, isLinkOpen || !!isForm, isLinkOpen || (!!sheet && !isLesson))) isStale = true; if (isStale && !isHeld) { drawAll(); isStale = false; lastTalk = null; } let raw; while ((raw = game.TakeNotice())) onNotice(JSON.parse(raw));
  if (moneyStart && shownMoney !== now.balance) { const t = calm ? 1 : Math.min(1, (time - moneyStart) / COUNT_MS); shownMoney = t >= 1 ? now.balance : moneyFrom + (now.balance - moneyFrom) * (1 - (1 - t) ** 3); $('money').textContent = amount(t >= 1 ? shownMoney : Math.round(shownMoney)); }
  if (time - savedAt > SAVE_EVERY_MS) { savedAt = time; save(); }
  drawTalk(); stepToast(time);
}

/** Bozuk kayıt oyunu kilitlemesin: silinir ve sayfa temiz açılır. */
function resume(saved) { try { return game.Resume(saved, calm); } catch (error) { console.warn('Kayıt açılamadı', error); canSave = false; writeSave(''); location.reload(); throw error; } }

async function boot() {
  const bar = value => { $('bar').style.width = `${value * 100}%`; }, params = new URLSearchParams(location.search);
  $('tabs').innerHTML = TABS.map(([id, name, path]) => `<button data-tab="${id}" data-t="tutorial-tab-${id}"><svg viewBox="0 0 24 24"><path d="${path}"/></svg>${name}<u></u></button>`).join('');
  const [loaded, townModule] = await Promise.all([openGame(bar), import('./town.js')]); game = loaded; await document.fonts.ready;
  const names = game.SoundNames().split(' '); setSoundSource(name => { const bytes = game.Sound(names.indexOf(name)); return new Float32Array(bytes.slice().buffer); });
  // Adreste tohum varsa sınama yapılıyordur; oyuncunun kaydı açılmaz.
  canSave = !params.has('seed'); const saved = canSave ? readSave() : null; if (!saved || !resume(saved)) game.Start(Number(params.get('seed')) || Math.floor(Math.random() * 1e9) + 1, calm, params.has('atla')); bar(.9);
  town = townModule.openTown($('stage'), { layout: JSON.parse(game.Layout()), model: name => game.Model(name), onTap: id => { sound('Tap'); if (id === 'link') startLink(); else if (id.startsWith('cast:')) game.Poke(); else if (PANELS[id]) show(id); else if (tab === 'market') openSheet('product', id); } });
  town.onMove = placeSigns; for (const name of ['tombik', 'fiyaka', 'telas', 'hesna']) town.thumb('cast:' + name); drawAll(); moneyStart = 1; look(); $('boot').remove(); lastFrame = performance.now(); requestAnimationFrame(frame); if (window.yawaShot) window.yawa = { skip(hours) { for (let i = 0; i < hours; i++) game.Update(10, false, true); drawAll(); }, game, town, show, openSheet, closeSheet, startLink, get now() { return now; } };
}
boot().catch(error => { console.error(error); $('boot').innerHTML = '<p>Oyun açılamadı. İnternetini kontrol edip sayfayı yenile.</p>'; });
