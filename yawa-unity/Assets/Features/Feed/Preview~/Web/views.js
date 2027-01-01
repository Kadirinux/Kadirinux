// Beş sekme: meydan, pazar, sat (düğme), sohbet, kasaba. Profil üstteki yüzden açılır. Yalnızca eldeki veriden HTML üretir.
import { amount, coins, esc, money } from './kit.js';

export const ICONS = {
  stall: 'M4 11v9h16v-9M3 8.500 5 4h14l2 4.500a3 3 0 0 1-6 0 3 3 0 0 1-6 0 3 3 0 0 1-6 0zM10 20v-5h4v5', tag: 'M3 12V4.500A1.500 1.500 0 0 1 4.500 3H12l9 9-9 9zM7.700 7.700h.010', bell: 'M6 10a6 6 0 0 1 12 0c0 5.500 2.500 7 2.500 7h-17S6 15.500 6 10zM9.800 20.500a2.400 2.400 0 0 0 4.400 0', check: 'M5 12.500l5 5 9-11', home: 'M3 10.5 12 3l9 7.5V21h-6v-6H9v6H3z', search: 'M10.5 3a7.5 7.5 0 1 1 0 15 7.5 7.5 0 0 1 0-15zM16 16l5 5', plus: 'M12 5v14M5 12h14', chat: 'M21 12a8.5 8.5 0 0 1-12.6 7.4L3 21l1.6-5.2A8.5 8.5 0 1 1 21 12z', heart: 'M12 20.5S3 15 3 8.9A4.9 4.9 0 0 1 12 6.300a4.900 4.900 0 0 1 9 2.600C21 15 12 20.500 12 20.500z', send: 'M21 3 3 10.500l7 3 3 7zM21 3l-11 10.500', back: 'M15 4l-8 8 8 8', gear: 'M4 7h16M4 12h16M4 17h16', up: 'M12 5l9 14H3z', down: 'M12 19 3 5h18z', next: 'M9 4l8 8-8 8', lock: 'M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 0 1 7 0v3', close: 'M5 5l14 14M19 5 5 19', trophy: 'M7 4h10v6a5 5 0 0 1-10 0zM7 6H3c0 3 1.500 5 4 5M17 6h4c0 3-1.500 5-4 5M12 15v4M8 20h8', box: 'M3 8l9-5 9 5v9l-9 5-9-5zM3 8l9 5 9-5M12 13v9', gift: 'M4 11h16v9H4zM3 7h18v4H3zM12 7v13M12 7S10 3 7.500 3.500 8 7 12 7zM12 7s2-4 4.500-3.500S16 7 12 7z', grid: 'M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z', gem: 'M6 4h12l4 6-10 11L2 10zM2 10h20',
};
export const icon = (name, extra = '') => `<svg class="ico ${extra}" viewBox="0 0 24 24" aria-hidden="true"><path d="${ICONS[name]}"/></svg>`;
/** Beğeninin yerini nazar boncuğu tutar: beğenen "maşallah" der. */
export const nazar = '<span class="nazar"><svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="11"/><circle cx="12" cy="12" r="6.900"/><circle cx="12" cy="12" r="4.400"/><circle cx="12" cy="12" r="2"/><path d="M7 1l1.300 3.700L12 6 8.300 7.300 7 11 5.700 7.300 2 6l3.700-1.300z"/></svg></span>';
export const TABS = [['home', 'Meydan', 'shop', 'stall'], ['search', 'Pazar', 'market', 'tag'], ['plus', 'Sat', 'storage', 'plus'], ['chat', 'Sohbet', 'chat', 'chat'], ['town', 'Kasaba', 'season', 'home']];
export const NEWS = 'Çarşı Haber', SEAL = '<i class="seal" title="Marka sahibi">★</i>';
const NEW_RATIO = .98, DEAR_RATIO = 1.08, SURE_ODDS = 75;
export const GOSSIP = 'Çarşı dedikodusu';
export const attr = (name, value) => ` data-${name}="${esc(value)}"`;
export const button = (label, action, tone = '', extra = '') => `<button class="btn ${tone}" data-do="${action}"${extra}>${label}</button>`;
/** Saatler oyun saatidir; "3 sa" gerçek süre sanılır, o yüzden kabaca söylenir. */
export const ago = hours => hours < 1 ? 'yeni' : hours < 24 ? 'bugün' : hours < 48 ? 'dün' : `${Math.floor(hours / 24)} gün önce`;
export const trend = p => { const percent = Math.round(p.change * 100); return percent ? `<span class="chg ${percent > 0 ? 'good' : 'bad'}">${icon(percent > 0 ? 'up' : 'down')}%${Math.abs(percent)}</span>` : '<span class="chg">sakin</span>'; };

/** Ekranların ortak bağlamı: veri, resimler ve arama. */
export function makeView({ now, studio, liked, counts, dayMinutes }) {
  const find = id => now.products.find(p => p.id === id), me = now.traders.find(t => t.me), traders = new Set(now.traders.map(t => t.name)); // Tüccar olmayan herkes kasabalıdır.
 
  // Atölyesi olan ürün oyuncunun kendi markasıdır.
  const hasBrand = person => person === now.player && now.products.some(p => p.kind === 'Brand' && p.sourceLeft >= 0);
  const face = (person, size = '') => `<img class="face ${size}" alt="" src="${studio.face(person === now.player ? 'me:' + now.face : person === NEWS ? 'cast:telas' : person === GOSSIP ? 'cast:fiyaka' : person === 'Tombik' ? 'cast:tombik' : traders.has(person) ? 'face:' + person : 'folk:' + person)}">`;
  const named = person => `<b>${person === now.player ? esc(now.player) : esc(person)}</b>${person === NEWS || hasBrand(person) ? SEAL : ''}`;
  const photo = l => studio.img(studio.keyOf(l.product, l.mine ? 'me' : l.seller, l.quantity, l.id), esc(find(l.product)?.name ?? ''));
  const thumb = id => `<img class="pic" alt="" src="${studio.thumb('good:' + id)}">`;
  // Eşya her yerde aynı yuvada durur; çerçeve ve noktalar nadirliğini söyler.
  const slot = id => { const tier = find(id)?.tier ?? 0; return `<span class="slot t${tier}">${thumb(id)}<i>${'<u></u>'.repeat(tier + 1)}</i></span>`; };
  // Açık hayallerden bu malı bekleyen: gönderide ve pazarda işaretlenir.
  const findDream = id => [...now.dreams, ...now.chapters].find(d => d.id === id), propsOf = placeId => now.chapters.filter(d => d.done && d.home === placeId).map(d => d.prop);
  const wantedBy = id => [...now.dreams, ...now.chapters].find(d => d.open && (d.needs.some(n => n.product === id && n.given < n.needed) || d.deeds.some(n => n.product === id && n.done < n.target)));
  const mood = l => { const p = find(l.product); if (!p) return ''; const gap = Math.round((l.price / p.price - 1) * 100); if (p.sourceLeft >= 0 && l.price < p.sourcePrice) return `<small class="good">Toptancıdan bile ucuz</small>`; return l.price <= p.price * NEW_RATIO ? `<small class="good">Piyasadan %${-gap} ucuz</small>` : l.price >= p.price * DEAR_RATIO ? `<small class="bad">Piyasadan %${gap} pahalı</small>` : '<small>Piyasa fiyatında</small>'; };
  /** Bu maldan daha kaç adet depoya sığar. */
  const roomFor = id => { const space = find(id)?.space ?? 0; return space ? Math.floor(Math.max(0, now.storeRoom - now.storeUsed) / space) : Infinity; };
  /** İlandan en çok kaç tane alınabilir; alınamıyorsa nedeni. */
  const canBuy = l => { const room = roomFor(l.product), most = Math.min(l.quantity, Math.floor(now.balance / l.price), room); return { most, reason: !room ? 'Depon dolu' : !most ? 'Paran yetmiyor' : '' }; };
  const rumorOf = id => now.rumors.find(r => r.product === id);
  return { findDream, propsOf, roomFor, canBuy, rumorOf, now, find, me, face, named, photo, thumb, slot, wantedBy, mood, studio, liked, counts, dayMinutes };
}

// ------------------------------------------------------------ akış

/** Akışın sırası yenilenene kadar sabittir: parmağın altındaki gönderi kaymaz. */
export function arrangeFeed(now) {
  const followed = new Set(now.traders.filter(t => t.followed).map(t => t.name));
  // Takip edilenler ve parası yetenler biraz daha yeni sayılır; ilk bakışta alabileceği bir şey görür.
  const freshness = l => l.age - (followed.has(l.seller) ? 3 : 0) - (l.price <= now.balance ? 2 : 0);
  const near = new Set(now.products.filter(p => p.near).map(p => p.id)), isNear = id => !id || near.has(id);
  const posts = now.listings.filter(l => l.mine || near.has(l.product)).sort((a, b) => freshness(a) - freshness(b) || b.id.localeCompare(a.id, 'tr', { numeric: true })).map(l => ({ key: 'l:' + l.id }));
  const extras = [], orders = now.orders.filter(o => !o.done), thanked = now.dreams.filter(d => d.done).at(-1); if (thanked) extras.push([2, { key: 't:' + thanked.id }]); now.chapters.filter(d => d.open).forEach((d, k) => extras.push([k * 5, { key: 'c:' + d.id }])); // Söylenti, haber ve tanıdıklar ilk binadan sonra gelir; hepsi birden çıkınca hangisine bakacağı anlaşılmıyordu.
  if (now.settled) { now.rumors.filter(r => near.has(r.product)).slice(0, 2).forEach((r, k) => extras.push([1 + k * 6, { key: 'r:' + r.id }])); now.news.filter(n => isNear(n.product)).slice(0, 2).forEach((n, k) => extras.push([4 + k * 5, { key: 'n:' + n.text }])); if (now.traders.some(t => !t.me && !t.followed)) extras.push([5, { key: 's:' }]); }
  orders.forEach((o, k) => extras.push([3 + k * 3, { key: 'o:' + o.id }]));
  for (const [at, item] of extras.sort((a, b) => a[0] - b[0])) posts.splice(Math.min(at, posts.length), 0, item);
  return posts.map(item => item.key);
}

/** Akışın başındaki halkalar: halkanın rengi ve ok, malın bugün ne yöne gittiğini söyler. */
export function priceRings(v) {
  return v.now.products.filter(p => p.near).map(p => { const percent = Math.round(p.change * 100); return `<button class="story ${percent > 0 ? 'up' : percent < 0 ? 'down' : ''}" data-do="product"${attr('id', p.id)} aria-label="${esc(p.name)}"><i>${v.thumb(p.id)}</i><b>${amount(p.price)}</b>${trend(p)}</button>`; }).join('');
}
const lower = text => text.toLocaleLowerCase('tr-TR');
/** Yeri açan iş, emir kipinde tek cümle; count verilirse kalan kadarı söylenir. */
const deedText = (v, n, count = n.target) => { const good = esc(lower(v.find(n.product)?.name ?? '')); return { SellGoods: `${amount(count)} ${good} sat`, EarnProfit: good ? `${esc(v.find(n.product).name)} satışından ${amount(count)} Yawa kâr et` : `${amount(count)} Yawa kâr et`, DeliverOrders: `${count} sipariş teslim et`, StrikeDeals: `${count} kez pazarlıkta anlaş` }[n.kind]; };
const missing = d => d.needs.filter(n => n.given < n.needed);
const leftText = (v, d) => d.deeds.length ? d.deeds.filter(n => n.done < n.target).map((n, k) => { const text = deedText(v, n, n.target - n.done); return k ? lower(text) : text; }).join(', ') : `${missing(d).map(n => `${n.needed - n.given} ${esc(lower(v.find(n.product)?.name ?? 'mal'))}`).join(', ')} kaldı`;
/** Sıradaki iş tek dokunuşluk düğmedir; hangisi olduğuna C# karar verir. */
function stepButton(v) {
  const { step } = v.now, name = esc(lower(v.find(step.product)?.name ?? 'mal')), glow = ' data-t="tutorial-step"';
  switch (step.kind) {
    case 'Give': { const ready = v.findDream(step.dream).needs.filter(n => n.given < n.needed && v.find(n.product).owned); return button(ready.length > 1 ? 'Elindekini ver' : `${step.quantity} ${name} ver`, 'giveall', 'main', attr('id', step.dream)); }
    case 'Buy': return button(`${step.quantity} ${name} al ${coins(step.cost)}`, 'fetch', 'main', `${attr('id', step.product)}${attr('count', step.quantity)}`);
    case 'Sell': return button(v.find(step.product) ? `${esc(v.find(step.product).name)} sat` : 'Mal sat', 'compose', 'main', `${attr('id', step.product)}${glow}`);
    case 'Order': return button('Siparişi gönder', 'order', 'main', attr('id', step.target));
    case 'Bargain': return button('Pazarlık et', 'deal', 'main', attr('id', step.target));
    case 'Reprice': return button('Pahalı kaldı, geri al', 'cancel', 'plain', attr('id', step.target));
    case 'Visit': return button(`${esc(v.findDream(step.target).place)}: uğra`, 'dream', 'main', attr('id', step.target));
    case 'Wait': return '<small class="waits">Müşteri bekleniyor</small>';
    default: return button('Pazara bak', 'tab', 'plain', ' data-tab="market"');
  }
}
/** Amacı her zaman gözün önünde tutar: bitmeye en yakın hayal ve ona götüren iş. */
export function goal(v) {
  const next = v.findDream(v.now.step.dream); if (!next || next.done) return `<div class="goal"><button data-do="tab" data-tab="town"><p><b>Kasaba yeniden canlı!</b><small>${next ? workText(v, next)[0] : 'Bugünkü işler bitti, yarın yine çalışırlar.'}</small></p></button>${next ? stepButton(v) : ''}</div>`;
  return `<div class="goal"><button data-do="dream"${attr('id', next.id)} data-t="tutorial-dream"><img alt="" src="${v.studio.place(next.model, Boolean(next.home))}"><p><b>${next.title ? esc(next.title) : `${esc(next.place)}, ${esc(next.person)}`}</b><i class="bar"><u style="width:${next.progress * 100}%"></u></i><small>${leftText(v, next)}</small></p></button>${stepButton(v)}</div>`;
}

export function post(v, key) {
  const kind = key[0], id = key.slice(2), { now } = v;
  if (kind === 'n') { const news = now.news.find(n => n.text === id); return !news ? '' : `<header>${v.face(NEWS)}<p>${v.named(NEWS)}<small>Son dakika</small></p></header><p class="headline">${news.trend ? `<i class="${news.trend > 0 ? 'good' : 'bad'}">${icon(news.trend > 0 ? 'up' : 'down')}</i>` : ''}${esc(news.text)}</p>${v.find(news.product) ? `<div class="acts">${button(`${esc(v.find(news.product).name)} fiyatına bak`, 'product', 'plain', attr('id', news.product))}</div>` : ''}`; }
  if (kind === 'r') { const r = now.rumors.find(item => item.id === id), p = r && v.find(r.product); return !p ? '' : `<header>${v.face(r.source || GOSSIP)}<p><b>${esc(r.source || GOSSIP)}</b><small>Söylenti, ${r.hours > 24 ? 'yarın' : r.hours > 6 ? 'bir oyun günü içinde' : 'az sonra'} belli olur</small></p></header><div class="said"><p>${esc(r.text)}</p><small>${oddsText(r)}</small></div><div class="ifso">${v.slot(p.id)}<p>Söz çıkarsa ${esc(p.name.toLocaleLowerCase('tr-TR'))} <b class="${r.trend > 0 ? 'good' : 'bad'}">${icon(r.trend > 0 ? 'up' : 'down')}${r.trend > 0 ? 'pahalanır' : 'ucuzlar'}</b><small>${r.trend > 0 ? 'Şimdi alıp bekleyen kazanır.' : p.owned ? `Sende ${p.owned} var, elden çıkarmayı düşün.` : 'Bugün almak için acele etme.'}</small></p></div><div class="acts">${button(`${esc(p.name)} fiyatına bak`, 'product', 'plain', attr('id', p.id))}</div>`; }
  if (kind === 'o') { const o = now.orders.find(item => item.id === id), p = o && v.find(o.product); if (!p) return ''; const who = o.customer, has = p.owned >= o.quantity;
    return `<header>${v.face(who)}<p><b>${who}</b><small>Bugün için arıyor</small></p></header><div class="wanted">${v.slot(p.id)}<p><b>${o.quantity} ${esc(p.name)} arıyorum</b><span>Hepsine ${money(o.reward)} veririm.</span><small>${o.done ? 'Teşekkürler, elime ulaştı!' : `Sende ${p.owned} tane var`}</small></p></div>${o.done ? '' : `<div class="acts">${has ? button(`Bende var, gönder ${coins(o.reward)}`, 'order', 'main', attr('id', o.id)) : button(`${esc(p.name)} bul`, 'product', 'plain', attr('id', p.id))}</div>`}`; }
  if (kind === 't') { const d = now.dreams.find(item => item.id === id); return !d ? '' : `<header>${v.face(d.person)}<p><b>${esc(d.person)}</b><small>${esc(d.place)}</small></p></header><div class="shot"><img class="photo in" alt="${esc(d.place)}" src="${v.studio.place(d.model, true, v.propsOf(d.id))}"></div><div class="words"><p><b>${esc(d.person)}</b> ${esc((now.chapters.filter(c => c.done && c.home === d.id).at(-1) ?? d).thanks)}</p></div>`; }
  if (kind === 'c') { const d = v.findDream(id); return !d ? '' : `<header>${v.face(d.person)}<p><b>${esc(d.person)}</b><small>Kapını çaldı, ${esc(d.place)}</small></p></header><div class="said"><p>${esc(d.done ? d.thanks : d.wish)}</p></div>${d.done ? '' : `<div class="acts">${button('Ne lazımmış, bak', 'dream', 'plain', attr('id', d.id))}</div>`}`; }
  if (kind === 's') { const list = now.traders.filter(t => !t.me && !t.followed); return !list.length ? '' : `<h3>Tanıyor olabilirsin</h3><div class="strip">${list.map(t => `<div class="who"><button data-do="person"${attr('id', t.name)}>${v.face(t.name, 'big')}<b>${esc(t.name)}</b></button><small>${amount(t.assets)} varlık</small>${button('Takip et', 'follow', 'plain', attr('id', t.id))}</div>`).join('')}</div>`; }
  const l = now.listings.find(item => item.id === id); if (!l) return ''; const p = v.find(l.product), talk = now.comments.filter(c => c.listing === l.id), own = talk.find(c => c.author === l.seller && !c.reply) ?? (l.mine ? talk.find(c => c.mine && !c.reply) : null), others = talk.filter(c => c !== own), last = others.at(-1), trader = now.traders.find(t => t.name === l.seller), isLiked = v.liked.has(l.id), likes = l.likes + (isLiked ? 1 : 0), seller = l.mine ? now.player : l.seller;
  const dream = l.mine ? null : v.wantedBy(l.product), { most, reason } = v.canBuy(l), count = Math.max(1, Math.min(most, v.counts.get(l.id) ?? 1));
  // Adet, malların durduğu fotoğrafın üstünde seçilir; altta tek satır eylem kalır.
  const amountTag = l.quantity === 1 ? '' : l.mine || most <= 1 ? `<span class="count">${l.quantity} tane</span>` : `<div class="stepper" data-max="${most}"${attr('listing', l.id)}><button data-step="-1" aria-label="Azalt">−</button><output aria-label="${l.quantity} taneden ${count}">${count}<small>/${l.quantity}</small></output><button data-step="1" aria-label="Artır">+</button></div>`;
  const buy = reason ? button(reason, 'none', '', ' disabled') : button(`Al ${coins(l.price * count)}`, 'buy', 'main', `${attr('id', l.id)}${attr('count', count)}`);
  return `<header><button data-do="person"${attr('id', seller)}>${v.face(seller)}<p>${v.named(seller)}<small>${ago(l.age)}</small></p></button>${now.settled && !l.mine && trader && !trader.followed ? `<button class="link" data-do="follow"${attr('id', trader.id)}>Takip et</button>` : ''}</header>
    <div class="shot" data-like="${esc(l.id)}">${v.photo(l)}<span class="price">${amount(l.price)}<small>tanesi</small></span>${amountTag}</div>
    <div class="acts"><button class="act${isLiked ? ' on' : ''}" data-do="like"${attr('id', l.id)} aria-pressed="${isLiked}" aria-label="Maşallah de">${nazar}<b>${likes || ''}</b></button><button class="act" data-do="talk"${attr('id', l.id)} aria-label="Yorumlar">${icon('chat')}<b>${others.length || ''}</b></button><span class="grow"></span>${l.mine ? button('Kaldır', 'cancel', 'plain', attr('id', l.id)) : button('Pazarlık', 'deal', 'plain', attr('id', l.id)) + buy}</div>
    <div class="words"><p><b>${esc(seller)}</b> ${esc(own ? own.text : l.words)}</p>${v.mood(l)}${dream ? `<small class="for">${icon('home')}${esc(dream.place)} işine yarar</small>` : ''}${last ? `<button class="last" data-do="talk"${attr('id', l.id)}><b>${last.mine ? esc(now.player) : esc(last.author)}</b> ${esc(last.text)}</button>` : ''}</div>`;
}

/** Kasabalı bildiği maldan konuşur; dedikodunun yarısı boş çıkar. Oranı ekonomi kodu verir. */
export const oddsText = r => r.odds >= SURE_ODDS ? `Bu maldan anlar, 100 sözünün ${r.odds}'i çıkar` : `Kimin dediği belli değil, 100 sözün ${r.odds}'si çıkar`;

// ------------------------------------------------------------ pazar

export function explore(v) {
  const { now } = v, near = now.products.filter(p => p.near), far = now.products.filter(p => !p.near && p.kind !== 'Collection'), hot = [...near].sort((a, b) => Math.abs(b.change) - Math.abs(a.change)), deals = now.listings.filter(l => !l.mine && v.find(l.product)?.near).sort((a, b) => a.price / v.find(a.product).price - b.price / v.find(b.product).price);
  const isCheap = l => l.price <= v.find(l.product).price * NEW_RATIO, cheap = deals.filter(isCheap), rest = deals.filter(l => !isCheap(l)), tiles = list => `<div class="tiles">${list.map(l => `<button data-do="post"${attr('id', l.id)}>${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}</div>`;
  const row = p => { const total = p.supply + p.demand; return `<button data-do="product"${attr('id', p.id)}${p.id === 'ekmek' ? ' data-t="tutorial-product"' : ''}>${v.slot(p.id)}<p><b>${esc(p.name)}</b>${v.wantedBy(p.id) ? `<span class="mark">${icon('home')}${esc(v.wantedBy(p.id).place)}</span>` : ''}${v.rumorOf(p.id) ? `<span class="mark talk">${icon('chat')}söylenti</span>` : ''}<span class="tug"><u style="width:${total ? p.demand / total * 100 : 50}%"></u></span><small>${p.demand} alıcı, ${p.supply} mal</small></p><span class="right"><b>${amount(p.price)}</b>${trend(p)}</span></button>`; };
  return `<h1>Bugünün fiyatları</h1><div class="hot">${hot.map(row).join('')}</div>
    <h1>Kelepirler</h1>${cheap.length ? tiles(cheap) : '<p class="empty">Şu an piyasadan ucuz ilan yok. Pahalı ilanda pazarlık dene.</p>'}${rest.length ? `<h1>Diğer tezgâhlar</h1>${tiles(rest)}` : ''}${far.length ? `<h1>Kasaba büyüdükçe</h1><p class="hint">Bu malları kasabalılar henüz aramıyor. Paran yeterse yine de alıp satabilirsin.</p><div class="hot far">${far.map(row).join('')}</div>` : ''}`;
}

// ------------------------------------------------------------ mesajlar

const LAST_WORDS = { Waiting: 'yanıt bekliyor', Accepted: 'anlaşma oldu', Rejected: 'olmadı', Closed: 'süresi geçti', Withdrawn: 'geri çekildi' };
export function chats(v) {
  const { now } = v, people = now.traders.filter(t => !t.me).map(t => { const list = now.messages.filter(m => m.person === t.name); return { t, last: list.at(-1), at: now.messages.lastIndexOf(list.at(-1)), unread: list.some(m => m.unread), waits: now.offers.some(o => !o.mine && o.buyer === t.name) }; }).sort((a, b) => b.waits - a.waits || b.at - a.at);
  return `<h1>Sohbet</h1>${people.map(({ t, last, unread, waits }) => `<button class="mail${unread ? ' unread' : ''}" data-do="chat"${attr('id', t.name)}>${v.face(t.name, 'mid')}<p>${v.named(t.name)}<small>${t.typing ? '<i class="typing">yazıyor</i>' : !last ? 'Pazarlık için ilk mesajı sen at' : last.product ? `${last.mine ? 'Sen: ' : ''}${last.quantity} ${esc(v.find(last.product)?.name ?? 'mal')} için ${amount(last.price * last.quantity)} Yawa, ${LAST_WORDS[last.state]}` : `${last.mine ? 'Sen: ' : ''}${esc(last.text)}`}</small></p>${waits ? '<span class="chip">Teklif</span>' : unread ? '<i class="dot"></i>' : ''}</button>`).join('')}
    <button class="mail game" data-do="link">${v.face('Tombik', 'mid')}<p><b>Tombik</b><small>${now.linkLeft > 0 ? `Mola verelim mi? Bağla Sat'tan ${amount(now.linkLeft)} Yawa'ya kadar harçlık çıkar.` : 'Bugünkü harçlık bitti ama yine de oynarız.'}</small></p><span class="chip plain">Oyna</span></button>`;
}

export function thread(v, person) {
  const { now } = v, t = now.traders.find(item => item.name === person), list = now.messages.filter(m => m.person === person);
  const bubble = m => { if (!m.product) return `<div class="say${m.mine ? ' mine' : ''}"><p>${esc(m.text)}</p></div>`; const p = v.find(m.product), isOpen = m.state === 'Waiting' && now.offers.some(o => o.id === m.offer);
    return `<div class="say deal${m.mine ? ' mine' : ''}"><div>${v.slot(m.product)}<p><b>${m.quantity} ${esc(p?.name ?? 'mal')}</b><span>${money(m.price * m.quantity)}</span>${p && !m.mine ? `<small>${m.price >= p.price ? 'Piyasanın üstünde' : `Piyasadan %${Math.max(1, Math.round((1 - m.price / p.price) * 100))} az`}</small>` : '<small>Teklifin</small>'}</p>${isOpen ? (m.mine ? button('Vazgeç', 'withdraw', 'plain wide', attr('id', m.offer)) : `<div class="pair">${button('Olmaz', 'reject', 'plain', attr('id', m.offer))}${button('Anlaştık', 'accept', 'main', attr('id', m.offer))}</div>`) : `<em class="${m.state}">${{ Accepted: 'Anlaştınız', Rejected: 'Olmadı', Closed: 'Süresi geçti', Withdrawn: 'Geri çektin' }[m.state] ?? ''}</em>`}</div></div>`; };
  return `${list.length ? '' : `<div class="hello">${v.face(person, 'huge')}<b>${esc(person)}</b><p>Bir malını seç, son fiyatını sor ya da teklif ver.</p></div>`}${list.map(bubble).join('')}${t?.typing ? '<div class="say"><p class="dots"><i></i><i></i><i></i></p></div>' : ''}`;
}

// ------------------------------------------------------------ kasaba

const readyWorks = now => now.dreams.filter(d => d.work.ready);
export const countReady = now => readyWorks(now).length;
/** Kasabanın resmi, açılan yerlerin bugünkü işleri ve sıradaki hayaller. */
export function town(v) {
  const { dreams, chapters } = v.now, { src, pins } = v.studio.town(dreams), opened = dreams.filter(d => d.done), ready = readyWorks(v.now), rested = opened.filter(d => !ready.includes(d)), shut = dreams.filter(d => !d.done && !d.open);
  const pin = d => { const [x, y] = pins[d.id], at = `style="left:${x}%;top:${y}%;--p:${d.progress * 100}%"`; return d.done ? `<button class="pin done${d.work.ready ? ' ready' : ''}" data-do="dream"${attr('id', d.id)} ${at}>${icon(d.work.ready ? 'bell' : 'check')}${esc(d.place)}</button>` : d.open ? `<button class="pin open" data-do="dream"${attr('id', d.id)} ${at}><i>${v.face(d.person, 'mid')}</i><b>${esc(d.place)}</b></button>` : `<span class="pin shut" ${at}>${icon('lock')}${esc(d.place)}</span>`; };
  const place = d => `<button class="wish" data-do="dream"${attr('id', d.id)}><img class="place-mini" alt="" src="${v.studio.place(d.model, true)}"><p><b>${esc(d.place)}</b><small>${workText(v, d)[0]}</small>${restText(d) ? `<small class="soft">${restText(d)}</small>` : ''}</p>${d.work.ready ? '<span class="chip ready">Hazır</span>' : ''}</button>`;
  const wish = d => `<button class="wish" data-do="dream"${attr('id', d.id)}>${v.face(d.person, 'mid')}<p><b>${esc(d.place)}${d.title ? `: ${esc(d.title)}` : ''}</b><small>${leftText(v, d)}</small><i class="bar"><u style="width:${d.progress * 100}%"></u></i>${d.home ? '' : `<small class="perk">${icon('gift')}${workText(v, d)[0]}</small>`}</p></button>`;
  const part = (title, list, draw) => list.length ? `<h2 class="part">${title}</h2>${list.map(draw).join('')}` : '';
  return `<div class="scene"><img alt="Yawa kasabası" src="${src}">${dreams.map(pin).join('')}</div>
    <div class="pulse"><p><b>${opened.length === dreams.length ? 'Kasaba yeniden canlı!' : opened.length ? `${opened.length} yer senin için çalışıyor` : 'Kasaba seni bekliyor'}</b><small>${opened.length === dreams.length ? 'Her yer günde iki kez çalışır.' : 'Ticaret yaptıkça yerler açılır. Açılan her yer her gün sana bir iş yapar.'}</small></p><i class="beads">${dreams.map(d => `<u class="${d.done ? 'on' : ''}"></u>`).join('')}</i></div>
    ${part('Bugün sana çalışacaklar', ready, place)}${part('Açılmak üzere', dreams.filter(d => d.open), wish)}${part('Komşuların dileği', chapters.filter(d => d.open), wish)}${part('Açık yerler', rested, place)}
    ${shut.length ? `<h2 class="part">Sonra açılacaklar</h2>${shut.map(d => `<div class="wish later">${icon('lock')}<p><b>${esc(d.place)}</b><small>${workText(v, d)[0]}</small></p></div>`).join('')}` : ''}`;
}

/** Açılan yerin işi: kısa adı, açıklaması ve düğmesi. */
export function workText(v, d) {
  const { kind, amount: value, cost } = d.work, percent = Math.round(value * 100);
  return { Bake: [`Her gün ${value} ekmek pişirir`, 'Bedava. Uğra, al, tezgâha koy.', `${value} ekmeği al`], Swap: ['Ekmeği elmaya çevirir', `${cost} ekmek verirsin, ${value} elma alırsın.`, `${cost} ekmek ver, ${value} elma al`], CallWholesaler: ['Toptancıyı arayıp fiyat kırar', `Seçtiğin malı o gün piyasadan %${percent} ucuza alırsın.`, 'Ara'], HandOutFlyers: ['Tezgâhını mahalleye duyurur', `Bir gün boyunca 100 müşteriden ${percent}'u önce sana bakar.`, 'El ilanı dağıt'], DeclareDay: ['Bir malın gününü ilan eder', `O malı bir gün boyunca daha çok kişi ister, fiyatı %${percent}'ye kadar çıkar.`, 'İlan et'], SendTruck: ['Malını komşu köye götürür', `Piyasadan %${percent} pahalıya satar, parayı dönüşte getirir.`, 'Yolla'], WorkTwice: ['Her yer günde iki kez çalışır', 'Bütün kasaba senin için koşar.', ''] }[kind] ?? ['', '', ''];
}
const HALF_DAY = 12;
/** İşi bitmiş ya da süren yerin durumu. */
const restText = d => d.work.hours && d.work.kind === 'SendTruck' ? 'Kamyon yolda, birazdan döner' : d.work.hours ? `El ilanları ${d.work.hours > HALF_DAY ? 'bugün boyunca' : 'bir süre daha'} müşteri getirecek` : d.work.kind === 'WorkTwice' || d.work.ready ? '' : d.work.left ? { Swap: 'Önce yeterli ekmek lazım', CallWholesaler: 'Bugün bütün fiyatlar zaten iyi', HandOutFlyers: 'Önce tezgâha mal koy', SendTruck: 'Önce depoya mal al' }[d.work.kind] ?? '' : 'Bugünkü işi bitti, yarın yine çalışır';
export const giftText = (v, d) => { const [title, more] = workText(v, d); return `${icon('gift')}<span><b>${title}</b>${more} Depon da ${v.now.storeGrowth} yer ${d.done ? 'büyüdü' : 'büyür'}.</span>`; };
/** Açılmış yerin tezgâhı: ya tek düğme ya da mal seçimi. */
function workPanel(v, d) {
  const { work } = d, [title, more, label] = workText(v, d), use = (product, text) => button(text, 'use', 'main', `${attr('id', d.id)}${attr('product', product)}`);
  const row = c => { const p = v.find(c.product); return `<div class="need">${v.slot(p.id)}<p><b>${work.kind === 'SendTruck' ? `${c.quantity} ` : ''}${esc(p.name)}</b><small>${amount(c.before)} ${icon('next', 'to')} <b class="good">${amount(c.after)}</b></small></p>${use(p.id, label)}</div>`; };
  const act = !work.ready ? '' : work.choices.length ? work.choices.map(row).join('') : button(label, 'use', 'main wide', `${attr('id', d.id)}${attr('product', '')}`);
  return `<div class="work"><b>${title}</b><p>${more}</p>${act}${restText(d) ? `<small>${restText(d)}.</small>` : work.left > 1 ? `<small>Bugün ${work.left} hakkın var.</small>` : ''}</div>`;
}
export function dreamPage(v, d) {
  const next = v.now.chapters.find(c => c.open && c.home === d.id), past = v.now.chapters.filter(c => c.done && c.home === d.id);
  const need = n => { const item = v.find(n.product), left = n.needed - n.given, ready = Math.min(left, item.owned); return `<div class="need${left ? '' : ' full'}">${v.slot(n.product)}<p><b>${esc(item.name)}</b><i class="bar"><u style="width:${n.given / n.needed * 100}%"></u></i><small>${n.given} / ${n.needed}${left && item.owned ? `, sende ${item.owned} var` : ''}</small></p>${!left ? `<span class="ok">${icon('check')}</span>` : ready ? button(`${ready} ver`, 'give', 'main', `${attr('id', d.id)}${attr('product', n.product)}${attr('count', ready)}`) : button('Bul', 'product', 'plain', attr('id', n.product))}</div>`; };
  const deed = n => { const isDone = n.done >= n.target; return `<div class="need${isDone ? ' full' : ''}">${n.product ? v.slot(n.product) : `<span class="slot t0">${icon({ DeliverOrders: 'box', StrikeDeals: 'chat' }[n.kind] ?? 'up')}</span>`}<p><b>${deedText(v, n)}</b><i class="bar"><u style="width:${n.done / n.target * 100}%"></u></i><small>${amount(n.done)} / ${amount(n.target)}</small></p>${isDone ? `<span class="ok">${icon('check')}</span>` : ''}</div>`; };
  const isNext = v.now.step.dream === d.id && v.now.step.kind !== 'Visit';
  const body = d.done ? `${d.home ? '' : workPanel(v, d)}${past.map(c => `<div class="memory">${v.slot(c.prop)}<p><b>${esc(c.title)}</b>${esc(c.thanks)}</p></div>`).join('')}${next ? button(`${esc(next.person)}: ${esc(next.title)}`, 'dream', 'blue wide', attr('id', next.id)) : ''}`
    : !d.open ? '<p class="hint">Sıra henüz burada değil. Önce açık olan hayalleri tamamla.</p>'
      : d.home ? `${d.needs.map(need).join('')}<h3>Karşılığı</h3><p class="gift">${icon('heart')}<span><b>+${amount(d.points)} sevgi puanı</b>Malı bugün verirsen. ${esc(d.place)} önünde de bir izin kalır.</span></p>`
        : `${d.deeds.map(deed).join('')}${isNext ? `<div class="do-it">${stepButton(v)}</div>` : ''}<h3>Açılınca senin için</h3><p class="gift">${giftText(v, d)}</p>`;
  return `<div class="place"><img alt="${esc(d.place)}" src="${v.studio.place(d.model, d.done || Boolean(d.home), v.propsOf(d.home || d.id))}"></div><div class="speaker">${v.face(d.person, 'mid')}<div class="balloon"><b>${esc(d.person)}</b><p>${esc(d.done ? d.thanks : d.wish)}</p></div></div>
    ${body}`;
}

// ------------------------------------------------------------ profil

/** Satıştaki mallar, sosyal medya profilindeki gibi fotoğraf ızgarasıdır. */
const grid = (v, posts, extra = '') => `<div class="tiles">${posts.map(l => `<button data-do="post"${attr('id', l.id)} aria-label="${l.quantity} ${esc(v.find(l.product)?.name ?? 'mal')}, tanesi ${amount(l.price)}">${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}${extra}</div>`;
export function person(v, name) {
  const { now } = v, t = now.traders.find(item => item.name === name) ?? v.me, posts = now.listings.filter(l => l.seller === t.name), place = now.traders.indexOf(t) + 1;
  return `<div class="bio">${v.face(t.name, 'huge')}<div class="stats"><button data-do="none"><b>${posts.length}</b><small>ilan</small></button><button data-do="none"><b>${posts.reduce((sum, l) => sum + l.likes, 0)}</b><small>maşallah</small></button><button data-do="ranks"><b>${place}.</b><small>sıra</small></button></div></div><p class="name">${v.named(t.name)}<small>${money(t.assets)} varlık${t.follower ? ', seni takip ediyor' : ''}</small></p><div class="pair">${button(t.followed ? 'Takiptesin' : 'Takip et', 'follow', t.followed ? 'plain' : 'blue', attr('id', t.id))}${button('Konuş', 'chat', 'plain', attr('id', t.name))}</div>
    <h2 class="part">Tezgâhı</h2>${posts.length ? grid(v, posts) : '<p class="empty">Şu an bir şey satmıyor.</p>'}`;
}
/** Oyuncunun dükkânı: tezgâhı, deposu ve koleksiyonu. */
export function shop(v) {
  const { now } = v, posts = now.listings.filter(l => l.mine), place = now.traders.indexOf(v.me) + 1, isReady = now.balance >= now.brandNeed, free = Math.max(0, now.storeRoom - now.storeUsed), gems = now.products.filter(p => p.kind === 'Collection');
  const goods = now.inventory.filter(item => v.find(item.id)?.kind !== 'Collection');
  const crate = item => { const p = v.find(item.id), gain = p.price - item.cost; return `<button class="ware" data-do="compose"${attr('id', p.id)} aria-label="${item.quantity} ${esc(p.name)}, satışa koy"><i>${v.thumb(p.id)}<em>${item.quantity}</em></i><span class="tagged"><b>${esc(p.name)}</b><small>Alışın ${amount(item.cost)}</small><small>Piyasa <u class="${gain >= 0 ? 'good' : 'bad'}">${amount(p.price)}</u></small></span></button>`; };
  const niche = p => `<div class="${p.owned ? 'owned' : ''}">${v.thumb(p.id)}<b>${esc(p.name)}</b>${p.owned ? '<small class="good">Senin</small>' : p.sourceLeft >= 0 ? button(coins(p.sourcePrice), 'gem', 'main', attr('id', p.id) + (p.sourcePrice > now.balance ? ' disabled' : '')) : `<small>${amount(p.price)}</small>`}</div>`;
  return `<div class="bio">${v.face(now.player, 'huge')}<div class="stats"><button data-do="tab" data-tab="town"><b>${now.dreams.filter(d => d.done).length}</b><small>açılan yer</small></button><button data-do="ranks"><b>${now.followers}</b><small>takipçi</small></button><button data-do="ranks"><b>${place}.</b><small>sıra</small></button></div></div><p class="name">${v.named(now.player)}<small>${now.season}. sezon, ${now.day}. oyun günü</small></p>
    <div class="wallet"><p><small>Kasan</small><b>${coins(now.balance)}</b></p><p><small>Toplam varlığın</small><b>${coins(now.assets)}</b></p></div>
    <h2 class="part">Tezgâhın<small>${posts.length ? 'müşteri bekliyor' : 'boş duruyor'}</small></h2>${grid(v, posts, `<button class="add" data-do="compose">${icon('plus')}Mal koy</button>`)}
    <h2 class="part rack">Depo rafın<small>${free ? `${free} yer boş` : 'yer kalmadı'}</small></h2><div class="store"><i class="bar"><u class="${free ? '' : 'full'}" style="width:${Math.min(100, now.storeUsed / now.storeRoom * 100)}%"></u></i><small>${now.storeUsed} / ${now.storeRoom} dolu, tezgâhtakiler de sayılır</small></div>${goods.length ? `<div class="wares">${goods.map(crate).join('')}</div><p class="hint">Satmak için mala dokun.</p>` : `<div class="empty"><p>Raf boş.</p>${button('Pazardan mal al', 'tab', 'main', ' data-tab="market"')}</div>`}
    ${now.showsCase ? `<h2 class="part">Vitrinin<small>${now.showcase ? 'yeni parçalar geldi' : 'sezonun son günlerinde dolar'}</small></h2><div class="case">${gems.map(niche).join('')}</div>` : ''}
    ${!now.showsBrand ? '' : isReady ? `<div class="brand"><p><b>Markanı kurabilirsin</b><small>Altın mühür ve kendi ürünün, ${money(now.brandCost)}</small></p>${button('Kur', 'brand', 'blue')}</div>` : `<div class="brand"><p><b>Altın mühür için biriktir</b><small>${amount(now.balance)} / ${money(now.brandNeed)}, kendi markanı kurarsın</small><i class="bar"><u style="width:${Math.min(100, now.balance / now.brandNeed * 100)}%"></u></i></p></div>`}
    <p class="hint">Sezonun bitmesine ${now.countdown} var, bir oyun günü ${v.dayMinutes} dakika sürer. Sezon bitince kasa sıfırlanır, açtığın yerler ve takipçilerin kalır.</p>${button('Ayarlar', 'settings', 'plain wide')}`;
}

export function ranks(v) {
  const { now } = v, place = now.traders.indexOf(v.me), above = now.traders[place - 1];
  return `<p class="hint">${!above ? 'Zirvedesin, herkes seni izliyor!' : `${esc(above.name)} senden ${amount(above.points - v.me.points)} puan önde.`} Sezonun bitmesine ${now.countdown} var.</p><i class="bar"><u style="width:${now.progress * 100}%"></u></i>
    <div class="points">${[['Ticaret', now.tradePoints], ['Bağış', now.giftPoints], ['Sipariş', now.orderPoints]].map(([label, value]) => `<p><small>${label}</small><b>${amount(value)}</b></p>`).join('')}</div><p class="hint">Komşulara hediye ettiğin mal, satacağın maldan üç kat fazla puan getirir.</p>
    ${now.traders.map((t, k) => `<div class="row${t.me ? ' me' : ''}"><em>${k + 1}</em><button data-do="person"${attr('id', t.name)}>${v.face(t.name, 'mid')}<p>${v.named(t.name)}<small>${amount(t.points)} puan${t.follower ? ', seni takip ediyor' : ''}</small></p></button>${t.me ? '' : button(t.followed ? 'Takiptesin' : 'Takip et', 'follow', 'plain', attr('id', t.id))}</div>`).join('')}`;
}

export function activities(v) {
  const { now } = v;
  return now.activities.length ? now.activities.map(a => { const isPerson = now.traders.some(t => t.name === a.person); return `<button class="mail${a.unread ? ' unread' : ''}" data-do="${isPerson ? 'person' : v.find(a.product) ? 'product' : 'none'}"${attr('id', isPerson ? a.person : a.product)}>${isPerson ? v.face(a.person, 'mid') : v.find(a.product) ? `<i class="ring">${v.slot(a.product)}</i>` : v.face(NEWS, 'mid')}<p><span>${esc(a.text)}</span></p>${a.unread ? '<i class="dot"></i>' : ''}</button>`; }).join('') : '<div class="empty"><p>Satış, takip ve yorum olunca burada görürsün.</p></div>';
}

// ------------------------------------------------------------ dönüş ve sezon sonu

const MINUTES_PER_HOUR = 60, HOURS_PER_DAY = 24, PODIUM = 3;
export const awayText = minutes => minutes < MINUTES_PER_HOUR ? `${minutes} dakika` : minutes < MINUTES_PER_HOUR * HOURS_PER_DAY ? `${Math.floor(minutes / MINUTES_PER_HOUR)} saat` : `${Math.floor(minutes / MINUTES_PER_HOUR / HOURS_PER_DAY)} gün`;
/** Sezonun özeti: ne yaptın, ne sıfırlandı, ne kaldı. */
export function seasonParty(v, r) {
  const best = v.find(r.bestProduct), places = r.dreams.split(' ').map(v.findDream).filter(d => d && !d.home), tag = (art, value, label) => `<div class="label">${art}<b>${value}</b><small>${label}</small></div>`;
  return `<i class="rays"></i><h1>${r.number}. sezon tamam!</h1>
    <div class="note"><i></i>${v.face(v.now.player, 'big')}<p><b>${r.rank === 1 ? 'Kasabanın en sevilen esnafı sensin!' : r.rank <= PODIUM ? `Kasabanın en sevilen ${r.rank}. esnafısın` : `Sezonu ${r.rank}. sırada bitirdin`}</b>${amount(r.points)} sevgi puanı, ${r.traders} esnaf arasında</p></div>
    <div class="reveal wide"><img alt="Kasaban" src="${v.studio.town(v.now.dreams).src}"></div>
    <div class="line">${best ? tag(v.thumb(best.id), `+${amount(r.bestProfit)}`, `${r.bestQuantity} ${esc(best.name.toLocaleLowerCase('tr-TR'))}, en iyi satışın`) : ''}${r.given ? tag(icon('home'), r.given, 'mal verdin kasabaya') : ''}${r.orders ? tag(icon('box'), r.orders, 'sipariş teslim ettin') : ''}</div>
    ${places.length ? `<p class="opened">Bu sezon açtıkların: <b>${places.map(d => esc(d.place)).join(', ')}</b></p>` : ''}
    <div class="ledger"><div><b>Sende kaldı</b><p>${r.places} açılan yer</p><p>${r.followers} takipçi</p><p>${r.treasures ? `${r.treasures} koleksiyon ve marka` : 'Kasabanın sevgisi'}</p></div><div><b>Sıfırlandı</b><p>${money(r.lostMoney)}</p><p>${r.lostGoods} mal</p><p>Sezon puanı</p></div></div>
    ${button(`${r.number + 1}. sezona başla`, 'party', 'main wide')}`;
}
