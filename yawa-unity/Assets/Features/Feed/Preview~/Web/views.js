// Beş sekme: meydan, pazar, sat (düğme), sohbet, kasaba. Profil üstteki yüzden açılır. Yalnızca eldeki veriden HTML üretir.
import { amount, coins, esc, money } from './kit.js';

export const ICONS = {
  stall: 'M4 11v9h16v-9M3 8.500 5 4h14l2 4.500a3 3 0 0 1-6 0 3 3 0 0 1-6 0 3 3 0 0 1-6 0zM10 20v-5h4v5', tag: 'M3 12V4.500A1.500 1.500 0 0 1 4.500 3H12l9 9-9 9zM7.700 7.700h.010', bell: 'M6 10a6 6 0 0 1 12 0c0 5.500 2.500 7 2.500 7h-17S6 15.500 6 10zM9.800 20.500a2.400 2.400 0 0 0 4.400 0', check: 'M5 12.500l5 5 9-11', home: 'M3 10.5 12 3l9 7.5V21h-6v-6H9v6H3z', search: 'M10.5 3a7.5 7.5 0 1 1 0 15 7.5 7.5 0 0 1 0-15zM16 16l5 5', plus: 'M12 5v14M5 12h14', chat: 'M21 12a8.5 8.5 0 0 1-12.6 7.4L3 21l1.6-5.2A8.5 8.5 0 1 1 21 12z', heart: 'M12 20.5S3 15 3 8.9A4.9 4.9 0 0 1 12 6.300a4.900 4.900 0 0 1 9 2.600C21 15 12 20.500 12 20.500z', send: 'M21 3 3 10.500l7 3 3 7zM21 3l-11 10.500', back: 'M15 4l-8 8 8 8', gear: 'M4 7h16M4 12h16M4 17h16', up: 'M12 5l9 14H3z', down: 'M12 19 3 5h18z', next: 'M9 4l8 8-8 8', lock: 'M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 0 1 7 0v3', close: 'M5 5l14 14M19 5 5 19', trophy: 'M7 4h10v6a5 5 0 0 1-10 0zM7 6H3c0 3 1.500 5 4 5M17 6h4c0 3-1.500 5-4 5M12 15v4M8 20h8', box: 'M3 8l9-5 9 5v9l-9 5-9-5zM3 8l9 5 9-5M12 13v9', grid: 'M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z', gem: 'M6 4h12l4 6-10 11L2 10zM2 10h20',
};
export const icon = (name, extra = '') => `<svg class="ico ${extra}" viewBox="0 0 24 24" aria-hidden="true"><path d="${ICONS[name]}"/></svg>`;
/** Sekme simgeleri dolu ve renklidir: ince çizgi simge ahşap üstünde kaybolur. Her satır: renk, yol. */
const TAB_ART = {
  stall: [['#fff3d6', 'M4 10h16v10H4z'], ['#b97a48', 'M4 15h16v5H4z'], ['#d8432b', 'M3 4h18l1.500 6a2.900 2.900 0 0 1-5.250 0h-.010a2.900 2.900 0 0 1-5.240 0 2.900 2.900 0 0 1-5.250 0 2.900 2.900 0 0 1-5.250 0z'], ['#fff3d6', 'M8.500 4H12v6a2.900 2.900 0 0 1-5.250 0zM15.500 4H21l1.500 6a2.900 2.900 0 0 1-5.250 0z']],
  tag: [['#fff3d6', 'M12.500 2.500H21a.7.7 0 0 1 .7.7v8.500L12 21.500 2.700 12.200z'], ['#d8432b', 'M17.500 5a1.500 1.500 0 1 1 0 3 1.500 1.500 0 0 1 0-3z'], ['#58cc02', 'M11.500 9.500l4 5.500h-8z']],
  plus: [['#3a2a00', 'M9.700 3.500h4.600v6.200h6.200v4.600h-6.200v6.200H9.700v-6.200H3.500V9.700h6.200z']],
  chat: [['#6d9df0', 'M9 7h12.500v10.500H20L21 21l-5-3.500H9z'], ['#fff3d6', 'M2.500 3h14v10.500H8L4 17l.500-3.500h-2z'], ['#5d3319', 'M6 8.200h.010M9.500 8.200h.010M13 8.200h.010']],
  home: [['#fff3d6', 'M5 10h14v10.500H5z'], ['#d8432b', 'M12 2.500 22 11l-1.800 1.800H3.800L2 11z'], ['#8a5230', 'M9.700 14.500h4.600v6H9.700z']],
};
const tabArt = name => `<svg viewBox="0 0 24 24" aria-hidden="true">${TAB_ART[name].map(([color, path], k) => `<path d="${path}" fill="${color}" stroke="#3a2010" stroke-width="${name === 'plus' ? 0 : name === 'chat' && k === 2 ? 2.600 : 1.300}" stroke-linejoin="round" stroke-linecap="round"/>`).join('')}</svg>`;
export { tabArt };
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
  const wantedBy = id => [...now.dreams, ...now.chapters].find(d => d.open && d.needs.some(n => n.product === id && n.given < n.needed));
  const mood = l => { const p = find(l.product); if (!p) return ''; const gap = Math.round((l.price / p.price - 1) * 100); if (p.sourceLeft >= 0 && l.price < p.sourcePrice) return `<small class="good">Toptancıdan bile ucuz</small>`; return l.price <= p.price * NEW_RATIO ? `<small class="good">Piyasadan %${-gap} ucuz</small>` : l.price >= p.price * DEAR_RATIO ? `<small class="bad">Piyasadan %${gap} pahalı</small>` : '<small>Piyasa fiyatında</small>'; };
  /** Bu maldan daha kaç adet depoya sığar. */
  const roomFor = id => { const space = find(id)?.space ?? 0; return space ? Math.floor(Math.max(0, now.storeRoom - now.storeUsed) / space) : Infinity; };
  const rumorOf = id => now.rumors.find(r => r.product === id);
  return { findDream, propsOf, roomFor, rumorOf, now, find, me, face, named, photo, thumb, slot, wantedBy, mood, studio, liked, counts, dayMinutes };
}

// ------------------------------------------------------------ akış

/** Akışın sırası yenilenene kadar sabittir: parmağın altındaki gönderi kaymaz. */
export function arrangeFeed(now) {
  const followed = new Set(now.traders.filter(t => t.followed).map(t => t.name));
  // Takip edilenler ve parası yetenler biraz daha yeni sayılır; ilk bakışta alabileceği bir şey görür.
  const freshness = l => l.age - (followed.has(l.seller) ? 3 : 0) - (l.price <= now.balance ? 2 : 0);
  const posts = [...now.listings].sort((a, b) => freshness(a) - freshness(b) || b.id.localeCompare(a.id, 'tr', { numeric: true })).map(l => ({ key: 'l:' + l.id }));
  const extras = [], orders = now.orders.filter(o => !o.done), thanked = now.dreams.filter(d => d.done).at(-1); if (thanked) extras.push([2, { key: 't:' + thanked.id }]); now.chapters.filter(d => d.open).forEach((d, k) => extras.push([k * 5, { key: 'c:' + d.id }])); now.rumors.slice(0, 2).forEach((r, k) => extras.push([1 + k * 6, { key: 'r:' + r.id }])); if (now.news[0]) extras.push([4, { key: 'n:' + now.news[0].text }]); orders.forEach((o, k) => extras.push([3 + k * 3, { key: 'o:' + o.id }])); if (now.traders.some(t => !t.me && !t.followed)) extras.push([5, { key: 's:' }]); if (now.news[1]) extras.push([9, { key: 'n:' + now.news[1].text }]);
  for (const [at, item] of extras.sort((a, b) => a[0] - b[0])) posts.splice(Math.min(at, posts.length), 0, item);
  return posts.map(item => item.key);
}

/** Meydandaki ipe asılı fiyat etiketleri. */
export function priceTags(v) {
  return v.now.products.filter(p => p.kind !== 'Collection').map(p => `<button class="label t${p.tier}" data-do="product"${attr('id', p.id)} aria-label="${esc(p.name)}">${v.thumb(p.id)}<b>${amount(p.price)}</b>${trend(p)}</button>`).join('');
}
const missing = d => d.needs.filter(n => n.given < n.needed);
const leftText = (v, d) => missing(d).map(n => `${n.needed - n.given} ${esc(v.find(n.product)?.name.toLocaleLowerCase('tr-TR') ?? 'mal')}`).join(', ');
/** Amacı her zaman gözün önünde tutar: bitmeye en yakın hayal. */
export function goal(v) {
  const next = v.now.dreams.filter(d => d.open).sort((a, b) => b.progress - a.progress)[0] ?? v.now.chapters.find(d => d.open); if (!next) return `<button class="goal" data-do="tab" data-tab="town"><p><b>Kasaba yeniden canlı!</b><small>Hepsi senin emeğin.</small></p></button>`;
  return `<button class="goal" data-do="dream"${attr('id', next.id)} data-t="tutorial-dream"><img alt="" src="${v.studio.place(next.model, Boolean(next.home))}"><p><b>${next.title ? esc(next.title) : next.person === 'Tombik' ? 'Meydandaki şenlik' : `${esc(next.person)} ve ${esc(next.place.toLocaleLowerCase('tr-TR'))}`}</b><i class="bar"><u style="width:${next.progress * 100}%"></u></i><small>${leftText(v, next)} kaldı</small></p></button>`;
}

export function post(v, key) {
  const kind = key[0], id = key.slice(2), { now } = v;
  if (kind === 'n') { const news = now.news.find(n => n.text === id); return !news ? '' : `<header>${v.face(NEWS)}<p>${v.named(NEWS)}<small>Son dakika</small></p></header><p class="headline">${news.trend ? `<i class="${news.trend > 0 ? 'good' : 'bad'}">${icon(news.trend > 0 ? 'up' : 'down')}</i>` : ''}${esc(news.text)}</p>${v.find(news.product) ? `<div class="acts">${button(`${esc(v.find(news.product).name)} fiyatına bak`, 'product', 'blue', attr('id', news.product))}</div>` : ''}`; }
  if (kind === 'r') { const r = now.rumors.find(item => item.id === id), p = r && v.find(r.product); return !p ? '' : `<header><p class="tagline">Kulaktan kulağa<small>${r.hours > 24 ? 'Yarın' : r.hours > 6 ? 'Bir oyun günü içinde' : 'Az sonra'} belli olur</small></p></header><div class="speaker">${v.face(r.source || GOSSIP, 'mid')}<div class="balloon"><b>${esc(r.source || GOSSIP)}</b><p>${esc(r.text)}</p><small>${oddsText(r)}</small></div></div><div class="ifso">${v.slot(p.id)}<p>Söz çıkarsa ${esc(p.name.toLocaleLowerCase('tr-TR'))} <b class="${r.trend > 0 ? 'good' : 'bad'}">${icon(r.trend > 0 ? 'up' : 'down')}${r.trend > 0 ? 'pahalanır' : 'ucuzlar'}</b><small>${r.trend > 0 ? 'Şimdi alıp bekleyen kazanır.' : p.owned ? `Sende ${p.owned} var, elden çıkarmayı düşün.` : 'Bugün almak için acele etme.'}</small></p></div><div class="acts">${button(`${esc(p.name)} fiyatına bak`, 'product', 'blue wide', attr('id', p.id))}</div>`; }
  if (kind === 'o') { const o = now.orders.find(item => item.id === id), p = o && v.find(o.product); if (!p) return ''; const who = o.customer, has = p.owned >= o.quantity;
    return `<header>${v.face(who)}<p><b>${who}</b><small>Bugün için arıyor</small></p></header><div class="wanted">${v.slot(p.id)}<p><b>${o.quantity} ${esc(p.name)} arıyorum</b><span>Hepsine ${money(o.reward)} veririm.</span><small>${o.done ? 'Teşekkürler, elime ulaştı!' : `Sende ${p.owned} tane var`}</small></p></div>${o.done ? '' : `<div class="acts">${has ? button(`Bende var, gönder ${coins(o.reward)}`, 'order', 'main wide', attr('id', o.id)) : button(`${esc(p.name)} bul`, 'product', 'blue', attr('id', p.id))}</div>`}`; }
  if (kind === 't') { const d = now.dreams.find(item => item.id === id); return !d ? '' : `<div class="shot wide"><img class="photo in" alt="${esc(d.place)}" src="${v.studio.place(d.model, true, v.propsOf(d.id))}"></div><div class="speaker">${v.face(d.person, 'mid')}<div class="balloon"><b>${esc(d.person)}</b><p>${esc((now.chapters.filter(c => c.done && c.home === d.id).at(-1) ?? d).thanks)}</p></div></div>`; }
  if (kind === 'c') { const d = v.findDream(id); return !d ? '' : `<header><p class="tagline">Kapını çaldı<small>${esc(d.place)}</small></p></header><div class="speaker">${v.face(d.person, 'mid')}<div class="balloon"><b>${esc(d.person)}</b><p>${esc(d.done ? d.thanks : d.wish)}</p></div></div>${d.done ? '' : `<div class="acts">${button('Ne lazımmış, bak', 'dream', 'blue wide', attr('id', d.id))}</div>`}`; }
  if (kind === 's') { const list = now.traders.filter(t => !t.me && !t.followed); return !list.length ? '' : `<h3>Tanıyor olabilirsin</h3><div class="strip">${list.map(t => `<div class="who"><button data-do="person"${attr('id', t.name)}>${v.face(t.name, 'big')}<b>${esc(t.name)}</b></button><small>${amount(t.assets)} varlık</small>${button('Takip et', 'follow', 'plain slim', attr('id', t.id))}</div>`).join('')}</div>`; }
  const l = now.listings.find(item => item.id === id); if (!l) return ''; const p = v.find(l.product), talk = now.comments.filter(c => c.listing === l.id), own = talk.find(c => c.author === l.seller && !c.reply) ?? (l.mine ? talk.find(c => c.mine && !c.reply) : null), others = talk.filter(c => c !== own), last = others.at(-1), trader = now.traders.find(t => t.name === l.seller), isLiked = v.liked.has(l.id), likes = l.likes + (isLiked ? 1 : 0), seller = l.mine ? now.player : l.seller;
  const dream = l.mine ? null : v.wantedBy(l.product);
  return `<div class="shot" data-like="${esc(l.id)}">${v.photo(l)}<span class="price">${coins(l.price)}<small>tanesi</small></span>${l.quantity > 1 || dream ? `<span class="marks">${l.quantity > 1 ? `<span class="count">${l.quantity} tane</span>` : ''}${dream ? `<span class="count for">${icon('home')}${esc(dream.place)} için</span>` : ''}</span>` : ''}</div>
    <div class="speaker"><button data-do="person"${attr('id', seller)} aria-label="${esc(seller)}">${v.face(seller, 'mid')}</button><div class="balloon"><header><button data-do="person"${attr('id', seller)}>${v.named(seller)} <small>${ago(l.age)}</small></button>${!l.mine && trader && !trader.followed ? `<button class="link" data-do="follow"${attr('id', trader.id)}>Takip et</button>` : ''}</header><p>${esc(own ? own.text : l.words)}</p>${v.mood(l)}</div></div>
    ${last ? `<button class="last" data-do="talk"${attr('id', l.id)}><b>${last.mine ? esc(now.player) : esc(last.author)}</b> ${esc(last.text)}</button>` : ''}
    <div class="acts"><button class="act${isLiked ? ' on' : ''}" data-do="like"${attr('id', l.id)} aria-pressed="${isLiked}" aria-label="Maşallah de">${nazar}<b>${likes || ''}</b></button><button class="act" data-do="talk"${attr('id', l.id)} aria-label="Yorumlar">${icon('chat')}<b>${others.length || ''}</b></button><span class="grow"></span>${l.mine ? button('Kaldır', 'cancel', 'plain slim', attr('id', l.id)) : button('Pazarlık', 'deal', 'plain slim', attr('id', l.id))}</div>${l.mine ? '' : buyRow(v, l)}`;
}

/** Kasabalı bildiği maldan konuşur; dedikodunun yarısı boş çıkar. Oranı ekonomi kodu verir. */
export const oddsText = r => r.odds >= SURE_ODDS ? `Bu maldan anlar, 100 sözünün ${r.odds}'i çıkar` : `Kimin dediği belli değil, 100 sözün ${r.odds}'si çıkar`;

/** İlandan kaç tane alınacağı ve toplamı. Tek mal varsa sayaç çizilmez. */
function buyRow(v, l) {
  const room = v.roomFor(l.product), most = Math.min(l.quantity, Math.floor(v.now.balance / l.price), room); if (!room) return `<div class="buy">${button('Deponda yer yok', 'none', 'wide', ' disabled')}</div>`; if (!most) return `<div class="buy">${button('Paran yetmiyor', 'none', 'wide', ' disabled')}</div>`;
  const count = Math.max(1, Math.min(most, v.counts.get(l.id) ?? 1)), total = l.price * count;
  return `<div class="buy"${attr('listing', l.id)}>${most > 1 ? `<div class="stepper" data-max="${most}"><button data-step="-1" aria-label="Azalt">−</button><output>${count}</output><button data-step="1" aria-label="Artır">+</button></div>` : ''}${button(`${count > 1 ? `${count} tane al` : 'Al'} ${coins(total)}`, 'buy', 'main', `${attr('id', l.id)}${attr('count', count)}`)}</div>`;
}

// ------------------------------------------------------------ pazar

export function explore(v) {
  const { now } = v, hot = now.products.filter(p => p.kind !== 'Collection').sort((a, b) => Math.abs(b.change) - Math.abs(a.change)), deals = [...now.listings].filter(l => !l.mine && v.find(l.product)).sort((a, b) => a.price / v.find(a.product).price - b.price / v.find(b.product).price);
  const isCheap = l => l.price <= v.find(l.product).price * NEW_RATIO, cheap = deals.filter(isCheap), rest = deals.filter(l => !isCheap(l)), tiles = list => `<div class="tiles">${list.map(l => `<button data-do="post"${attr('id', l.id)}>${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}</div>`;
  return `<h1>Bugünün fiyatları</h1><div class="hot">${hot.map(p => { const total = p.supply + p.demand; return `<button data-do="product"${attr('id', p.id)}${p.id === 'ekmek' ? ' data-t="tutorial-product"' : ''}>${v.slot(p.id)}<p><b>${esc(p.name)}</b>${v.wantedBy(p.id) ? `<span class="mark">${icon('home')}${esc(v.wantedBy(p.id).place)}</span>` : ''}${v.rumorOf(p.id) ? `<span class="mark talk">${icon('chat')}söylenti</span>` : ''}<span class="tug"><u style="width:${total ? p.demand / total * 100 : 50}%"></u></span><small>${p.demand} alıcı, ${p.supply} mal</small></p><span class="right"><b>${amount(p.price)}</b>${trend(p)}</span></button>`; }).join('')}</div>
    <h1>Kelepirler</h1>${cheap.length ? tiles(cheap) : '<p class="empty">Şu an piyasadan ucuz ilan yok. Pahalı ilanda pazarlık dene.</p>'}${rest.length ? `<h1>Diğer tezgâhlar</h1>${tiles(rest)}` : ''}`;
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
    return `<div class="say deal${m.mine ? ' mine' : ''}"><div>${v.slot(m.product)}<p><b>${m.quantity} ${esc(p?.name ?? 'mal')}</b><span>${money(m.price * m.quantity)}</span>${p && !m.mine ? `<small>${m.price >= p.price ? 'Piyasanın üstünde' : `Piyasadan %${Math.max(1, Math.round((1 - m.price / p.price) * 100))} az`}</small>` : '<small>Teklifin</small>'}</p>${isOpen ? (m.mine ? button('Vazgeç', 'withdraw', 'plain slim wide', attr('id', m.offer)) : `<div class="pair">${button('Olmaz', 'reject', 'plain', attr('id', m.offer))}${button('Anlaştık', 'accept', 'main', attr('id', m.offer))}</div>`) : `<em class="${m.state}">${{ Accepted: 'Anlaştınız', Rejected: 'Olmadı', Closed: 'Süresi geçti', Withdrawn: 'Geri çektin' }[m.state] ?? ''}</em>`}</div></div>`; };
  return `${list.length ? '' : `<div class="hello">${v.face(person, 'huge')}<b>${esc(person)}</b><p>Bir malını seç, son fiyatını sor ya da teklif ver.</p></div>`}${list.map(bubble).join('')}${t?.typing ? '<div class="say"><p class="dots"><i></i><i></i><i></i></p></div>' : ''}`;
}

// ------------------------------------------------------------ kasaba

/** Kasabanın resmi ve üstünde kasabalılar. Sırası gelmeyenler görünür ama dokunulmaz. */
export function town(v) {
  const { dreams, chapters } = v.now, { src, pins } = v.studio.town(dreams), done = dreams.filter(d => d.done).length;
  const pin = d => { const [x, y] = pins[d.id], at = `style="left:${x}%;top:${y}%;--p:${d.progress * 100}%"`; return d.done ? `<button class="pin done" data-do="dream"${attr('id', d.id)} ${at}>${icon('check')}${esc(d.place)}</button>` : d.open ? `<button class="pin open" data-do="dream"${attr('id', d.id)} ${at}${d.id === 'firin' ? ' data-t="tutorial-dream"' : ''}><i>${v.face(d.person, 'mid')}</i><b>${esc(d.place)}</b></button>` : `<span class="pin shut" ${at}>${icon('lock')}${esc(d.place)}</span>`; };
  return `<div class="scene"><img alt="Yawa kasabası" src="${src}">${dreams.map(pin).join('')}</div>
    <div class="pulse"><p><b>${done === dreams.length ? 'Kasaba yeniden canlı!' : done ? `${done} yer yeniden açıldı` : 'Kasaba seni bekliyor'}</b><small>${done === dreams.length ? 'Bütün ışıklar senin sayende yanıyor.' : 'Kazandığın malı kasabalılara ver, gri yerler renklensin.'}</small></p><i class="beads">${dreams.map(d => `<u class="${d.done ? 'on' : ''}"></u>`).join('')}</i></div>
    ${[...chapters, ...dreams].filter(d => d.open).map(d => `<button class="wish" data-do="dream"${attr('id', d.id)}>${v.face(d.person, 'mid')}<p><b>${esc(d.person)}: ${esc(d.title || d.place)}</b><i class="bar"><u style="width:${d.progress * 100}%"></u></i><small>${leftText(v, d)} kaldı</small></p></button>`).join('')}`;
}

/** Ödül, eşyanın kendisiyle gösterilir. */
export const giftText = (v, d) => { const p = v.find(d.boost); return p ? `${v.slot(p.id)}<span><b>Günde +${d.bonus} ${esc(p.name.toLocaleLowerCase('tr-TR'))}</b>Toptancı sana daha çok ayırır, depon ${v.now.storeGrowth} yer ${d.done ? 'büyüdü' : 'büyür'}.</span>` : '<span><b>Büyük şenlik</b>Bütün kasaba meydanda toplanır.</span>'; };
export function dreamPage(v, d) {
  const gift = d.home ? `${icon('heart')}<span><b>+${amount(d.points)} sevgi puanı</b>Malı bugün verirsen. ${esc(d.place)} önünde de bir izin kalır.</span>` : giftText(v, d), next = v.now.chapters.find(c => c.open && c.home === d.id), past = v.now.chapters.filter(c => c.done && c.home === d.id);
  const rows = d.needs.map(n => { const item = v.find(n.product), left = n.needed - n.given, ready = Math.min(left, item.owned); return `<div class="need${left ? '' : ' full'}">${v.slot(n.product)}<p><b>${esc(item.name)}</b><i class="bar"><u style="width:${n.given / n.needed * 100}%"></u></i><small>${n.given} / ${n.needed}${left && item.owned ? `, sende ${item.owned} var` : ''}</small></p>${!left ? `<span class="ok">${icon('check')}</span>` : ready ? button(`${ready} ver`, 'give', 'main slim', `${attr('id', d.id)}${attr('product', n.product)}${attr('count', ready)} data-t="tutorial-give"`) : button('Bul', 'product', 'plain slim', attr('id', n.product))}</div>`; }).join('');
  return `<div class="place"><img alt="${esc(d.place)}" src="${v.studio.place(d.model, d.done || Boolean(d.home), v.propsOf(d.home || d.id))}"></div><div class="speaker">${v.face(d.person, 'mid')}<div class="balloon"><b>${esc(d.person)}</b><p>${esc(d.done ? d.thanks : d.wish)}</p></div></div>
    ${d.done ? `${d.home ? '' : `<p class="gift">${gift}</p>`}${past.map(c => `<div class="memory">${v.slot(c.prop)}<p><b>${esc(c.title)}</b>${esc(c.thanks)}</p></div>`).join('')}${next ? button(`${esc(next.person)}: ${esc(next.title)}`, 'dream', 'blue wide', attr('id', next.id)) : ''}` : d.open ? `${rows}<h3>${d.home ? 'Karşılığı' : 'Açılınca kazanacağın'}</h3><p class="gift">${gift}</p>` : '<p class="hint">Sıra henüz burada değil. Önce açık olan hayalleri tamamla.</p>'}`;
}

// ------------------------------------------------------------ profil

/** Tezgâhta duran mallar: fotoğraf değil eşyanın kendisi, önünde fiyat etiketiyle. */
const PER_PLANK = 3;
/** Son tahtayı boş gözlerle tamamlar: yarım kalan raf kırık görünür. */
const planks = wares => `<div class="plank-row">${wares.join('')}${'<span class="ware"><i></i></span>'.repeat((PER_PLANK - wares.length % PER_PLANK) % PER_PLANK)}</div>`;
const stand = (v, posts, ...extra) => planks([...posts.map(l => `<button class="ware" data-do="post"${attr('id', l.id)} aria-label="${l.quantity} ${esc(v.find(l.product)?.name ?? 'mal')}, tanesi ${amount(l.price)}"><i>${v.thumb(l.product)}<em>${l.quantity}</em></i><span class="string">${amount(l.price)}</span></button>`), ...extra]);
export function person(v, name) {
  const { now } = v, t = now.traders.find(item => item.name === name) ?? v.me, posts = now.listings.filter(l => l.seller === t.name), place = now.traders.indexOf(t) + 1;
  return `<div class="bio">${v.face(t.name, 'huge')}<div class="stats"><button data-do="none"><b>${posts.length}</b><small>ilan</small></button><button data-do="none"><b>${posts.reduce((sum, l) => sum + l.likes, 0)}</b><small>maşallah</small></button><button data-do="ranks"><b>${place}.</b><small>sıra</small></button></div></div><p class="name">${v.named(t.name)}<small>${money(t.assets)} varlık${t.follower ? ', seni takip ediyor' : ''}</small></p><div class="pair">${button(t.followed ? 'Takiptesin' : 'Takip et', 'follow', t.followed ? 'plain' : 'blue', attr('id', t.id))}${button('Konuş', 'chat', 'plain', attr('id', t.name))}</div>
    <h2 class="part">Tezgâhı</h2>${posts.length ? stand(v, posts) : '<p class="empty">Şu an bir şey satmıyor.</p>'}`;
}
/** Oyuncunun dükkânı: önde tezgâh, arkada depo rafı, köşede koleksiyon vitrini. */
export function shop(v) {
  const { now } = v, posts = now.listings.filter(l => l.mine), place = now.traders.indexOf(v.me) + 1, isReady = now.balance >= now.brandNeed, free = Math.max(0, now.storeRoom - now.storeUsed), gems = now.products.filter(p => p.kind === 'Collection');
  const goods = now.inventory.filter(item => v.find(item.id)?.kind !== 'Collection');
  const crate = item => { const p = v.find(item.id), gain = p.price - item.cost; return `<button class="ware" data-do="compose"${attr('id', p.id)} aria-label="${item.quantity} ${esc(p.name)}, satışa koy"><i>${v.thumb(p.id)}<em>${item.quantity}</em></i><span class="tagged"><b>${esc(p.name)}</b><small>Alışın ${amount(item.cost)}</small><small>Piyasa <u class="${gain >= 0 ? 'good' : 'bad'}">${amount(p.price)}</u></small></span></button>`; };
  const niche = p => `<div class="${p.owned ? 'owned' : ''}">${v.thumb(p.id)}<b>${esc(p.name)}</b>${p.owned ? '<small class="good">Senin</small>' : p.sourceLeft >= 0 ? button(coins(p.sourcePrice), 'gem', 'main slim', attr('id', p.id) + (p.sourcePrice > now.balance ? ' disabled' : '')) : `<small>${amount(p.price)}</small>`}</div>`;
  return `<h1>${v.named(now.player)}<small>${now.season}. sezon, ${now.day}. oyun günü</small></h1>
    <div class="bio">${v.face(now.player, 'huge')}<div class="stats"><button data-do="tab" data-tab="town"><b>${now.dreams.filter(d => d.done).length}</b><small>açılan yer</small></button><button data-do="ranks"><b>${now.followers}</b><small>takipçi</small></button><button data-do="ranks"><b>${place}.</b><small>sıra</small></button></div></div>
    <div class="wallet"><p><small>Kasan</small><b>${coins(now.balance)}</b></p><p><small>Toplam varlığın</small><b>${coins(now.assets)}</b></p></div>
    <h2 class="part">Tezgâhın<small>${posts.length ? 'müşteri bekliyor' : 'boş duruyor'}</small></h2>${stand(v, posts, `<button class="ware add" data-do="compose" aria-label="Satışa mal koy"><i>${icon('plus')}</i><span class="string">Mal koy</span></button>`)}
    <h2 class="part rack">Depo rafın<small>${free ? `${free} yer boş` : 'yer kalmadı'}</small></h2><div class="store"><i class="bar"><u class="${free ? '' : 'full'}" style="width:${Math.min(100, now.storeUsed / now.storeRoom * 100)}%"></u></i><small>${now.storeUsed} / ${now.storeRoom} dolu, tezgâhtakiler de sayılır</small></div>${goods.length ? `${planks(goods.map(crate))}<p class="hint">Satmak için mala dokun.</p>` : `<div class="empty"><p>Raf boş.</p>${button('Pazardan mal al', 'tab', 'main', ' data-tab="market"')}</div>`}
    <h2 class="part">Vitrinin<small>${now.showcase ? 'yeni parçalar geldi' : 'sezonun son günlerinde dolar'}</small></h2><div class="case">${gems.map(niche).join('')}</div>
    ${isReady ? `<div class="brand"><p><b>Markanı kurabilirsin</b><small>Altın mühür ve kendi ürünün, ${money(now.brandCost)}</small></p>${button('Kur', 'brand', 'blue')}</div>` : `<div class="brand"><p><b>Altın mühür için biriktir</b><small>${amount(now.balance)} / ${money(now.brandNeed)}, kendi markanı kurarsın</small><i class="bar"><u style="width:${Math.min(100, now.balance / now.brandNeed * 100)}%"></u></i></p></div>`}
    <p class="hint">Sezonun bitmesine ${now.countdown} var. Bir oyun günü ${v.dayMinutes} dakika sürer.</p>${button('Ayarlar', 'settings', 'plain wide')}`;
}

export function ranks(v) {
  const { now } = v, place = now.traders.indexOf(v.me), above = now.traders[place - 1];
  return `<p class="hint">${!above ? 'Zirvedesin, herkes seni izliyor!' : `${esc(above.name)} senden ${amount(above.points - v.me.points)} puan önde.`} Sezonun bitmesine ${now.countdown} var.</p><i class="bar"><u style="width:${now.progress * 100}%"></u></i>
    <div class="points">${[['Ticaret', now.tradePoints], ['Bağış', now.giftPoints], ['Sipariş', now.orderPoints]].map(([label, value]) => `<p><small>${label}</small><b>${amount(value)}</b></p>`).join('')}</div><p class="hint">Kasabaya verdiğin mal, satacağın maldan üç kat fazla puan getirir.</p>
    ${now.traders.map((t, k) => `<div class="row${t.me ? ' me' : ''}"><em>${k + 1}</em><button data-do="person"${attr('id', t.name)}>${v.face(t.name, 'mid')}<p>${v.named(t.name)}<small>${amount(t.points)} puan${t.follower ? ', seni takip ediyor' : ''}</small></p></button>${t.me ? '' : button(t.followed ? 'Takiptesin' : 'Takip et', 'follow', 'plain slim', attr('id', t.id))}</div>`).join('')}`;
}

export function activities(v) {
  const { now } = v;
  return now.activities.length ? now.activities.map(a => { const isPerson = now.traders.some(t => t.name === a.person); return `<button class="mail${a.unread ? ' unread' : ''}" data-do="${isPerson ? 'person' : v.find(a.product) ? 'product' : 'none'}"${attr('id', isPerson ? a.person : a.product)}>${isPerson ? v.face(a.person, 'mid') : v.find(a.product) ? `<i class="ring">${v.slot(a.product)}</i>` : v.face(NEWS, 'mid')}<p><span>${esc(a.text)}</span></p>${a.unread ? '<i class="dot"></i>' : ''}</button>`; }).join('') : '<div class="empty"><p>Satış, takip ve yorum olunca burada görürsün.</p></div>';
}

// ------------------------------------------------------------ dönüş ve sezon sonu

const MINUTES_PER_HOUR = 60, HOURS_PER_DAY = 24, PODIUM = 3;
export const awayText = minutes => minutes < MINUTES_PER_HOUR ? `${minutes} dakika` : minutes < MINUTES_PER_HOUR * HOURS_PER_DAY ? `${Math.floor(minutes / MINUTES_PER_HOUR)} saat` : `${Math.floor(minutes / MINUTES_PER_HOUR / HOURS_PER_DAY)} gün`;
/** Sezonun özeti çarşının ipine asılır: ne yaptın, ne sıfırlandı, ne kaldı. */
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
