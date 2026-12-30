// Beş sekme: akış, keşfet, paylaş (düğme), mesajlar, profil. Yalnızca eldeki veriden HTML üretir.
import { amount, coins, esc, money } from './kit.js';

export const ICONS = {
  home: 'M3 10.5 12 3l9 7.5V21h-6v-6H9v6H3z', search: 'M10.5 3a7.5 7.5 0 1 1 0 15 7.5 7.5 0 0 1 0-15zM16 16l5 5', plus: 'M12 5v14M5 12h14', chat: 'M21 12a8.5 8.5 0 0 1-12.6 7.4L3 21l1.6-5.2A8.5 8.5 0 1 1 21 12z', heart: 'M12 20.5S3 15 3 8.9A4.9 4.9 0 0 1 12 6.300a4.900 4.900 0 0 1 9 2.600C21 15 12 20.500 12 20.500z', send: 'M21 3 3 10.500l7 3 3 7zM21 3l-11 10.500', back: 'M15 4l-8 8 8 8', gear: 'M4 7h16M4 12h16M4 17h16', up: 'M5 15l7-7 7 7', down: 'M5 9l7 7 7-7', close: 'M5 5l14 14M19 5 5 19', trophy: 'M7 4h10v6a5 5 0 0 1-10 0zM7 6H3c0 3 1.500 5 4 5M17 6h4c0 3-1.500 5-4 5M12 15v4M8 20h8', box: 'M3 8l9-5 9 5v9l-9 5-9-5zM3 8l9 5 9-5M12 13v9', grid: 'M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z', gem: 'M6 4h12l4 6-10 11L2 10zM2 10h20',
};
export const icon = (name, extra = '') => `<svg class="ico ${extra}" viewBox="0 0 24 24" aria-hidden="true"><path d="${ICONS[name]}"/></svg>`;
export const TABS = [['home', 'Akış', 'shop'], ['search', 'Keşfet', 'market'], ['plus', 'Paylaş', 'storage'], ['chat', 'Mesajlar', 'chat'], ['me', 'Profil', 'season']];
export const NEWS = 'Çarşı Haber', TICK = '<i class="tick" title="Marka sahibi"><svg viewBox="0 0 24 24"><path d="M6 12.500l4 4 8-9"/></svg></i>';
/** Sipariş veren müşteriler ve yüzleri (C# tarafındaki oyuncu yüzlerinin sırası). Adlar bilerek uzun: kısa adlar oyunculara kalır. */
export const CUSTOMERS = new Map([['Nermin Teyze', 4], ['Halil Usta', 5], ['Öğretmen Selin', 1], ['Muhtar Rıza', 3], ['Eczacı Ece', 1], ['Kaptan Cemal', 5]]);
const NEW_RATIO = .98, DEAR_RATIO = 1.08;
export const attr = (name, value) => ` data-${name}="${esc(value)}"`;
export const button = (label, action, tone = '', extra = '') => `<button class="btn ${tone}" data-do="${action}"${extra}>${label}</button>`;
export const ago = hours => hours < 1 ? 'şimdi' : hours < 24 ? `${hours} sa` : `${Math.floor(hours / 24)} g`;
export const trend = p => { const percent = Math.round(p.change * 100); return percent ? `<span class="chg ${percent > 0 ? 'good' : 'bad'}">${icon(percent > 0 ? 'up' : 'down')}%${Math.abs(percent)}</span>` : '<span class="chg">sakin</span>'; };
export const tag = p => `#${p.name.toLocaleLowerCase('tr-TR').replace(/\s+/g, '')}`;

/** Ekranların ortak bağlamı: veri, resimler ve arama. */
export function makeView({ now, studio, liked }) {
  const find = id => now.products.find(p => p.id === id), me = now.traders.find(t => t.me);
  // Atölyesi olan ürün oyuncunun kendi markasıdır.
  const hasBrand = person => person === now.player && now.products.some(p => p.kind === 'Brand' && p.sourceLeft >= 0);
  const face = (person, size = '') => `<img class="face ${size}" alt="" src="${studio.face(person === now.player ? 'me:' + now.face : person === NEWS ? 'cast:telas' : person === 'Tombik' ? 'cast:tombik' : CUSTOMERS.has(person) ? 'me:' + CUSTOMERS.get(person) : 'face:' + person)}">`;
  const named = person => `<b>${person === now.player ? esc(now.player) : esc(person)}</b>${person === NEWS || hasBrand(person) ? TICK : ''}`;
  const photo = l => studio.img(studio.keyOf(l.product, l.mine ? 'me' : l.seller, l.quantity, l.id), esc(find(l.product)?.name ?? ''));
  const thumb = id => `<img class="pic" alt="" src="${studio.thumb('good:' + id)}">`;
  const mood = l => { const p = find(l.product); if (!p) return ''; const gap = Math.round((l.price / p.price - 1) * 100); return l.price <= p.price * NEW_RATIO ? `<small class="good">Piyasadan %${-gap} ucuz</small>` : l.price >= p.price * DEAR_RATIO ? `<small class="bad">Piyasadan %${gap} pahalı</small>` : '<small>Piyasa fiyatında</small>'; };
  return { now, find, me, face, named, photo, thumb, mood, studio, liked };
}

// ------------------------------------------------------------ akış

/** Akışın sırası yenilenene kadar sabittir: parmağın altındaki gönderi kaymaz. */
export function arrangeFeed(now) {
  const followed = new Set(now.traders.filter(t => t.followed).map(t => t.name));
  // Takip edilenler ve parası yetenler biraz daha yeni sayılır; ilk bakışta alabileceği bir şey görür.
  const freshness = l => l.age - (followed.has(l.seller) ? 3 : 0) - (l.price <= now.balance ? 2 : 0);
  const posts = [...now.listings].sort((a, b) => freshness(a) - freshness(b) || b.id.localeCompare(a.id, 'tr', { numeric: true })).map(l => ({ key: 'l:' + l.id }));
  const extras = [], orders = now.orders.filter(o => !o.done); if (now.news[0]) extras.push([1, { key: 'n:' + now.news[0].text }]); orders.forEach((o, k) => extras.push([3 + k * 3, { key: 'o:' + o.id }])); if (now.traders.some(t => !t.me && !t.followed)) extras.push([5, { key: 's:' }]); if (now.news[1]) extras.push([9, { key: 'n:' + now.news[1].text }]);
  for (const [at, item] of extras.sort((a, b) => a[0] - b[0])) posts.splice(Math.min(at, posts.length), 0, item);
  return posts.map(item => item.key);
}

export function stories(v) {
  return v.now.products.filter(p => p.kind !== 'Collection').map(p => { const side = p.change > .004 ? 'up' : p.change < -.004 ? 'down' : ''; return `<button class="story ${side}" data-do="story"${attr('id', p.id)}><i>${v.thumb(p.id)}</i><span>${esc(p.name)}</span></button>`; }).join('');
}

export function post(v, key) {
  const kind = key[0], id = key.slice(2), { now } = v;
  if (kind === 'n') { const news = now.news.find(n => n.text === id); return !news ? '' : `<header>${v.face(NEWS)}<p>${v.named(NEWS)}<small>Son dakika</small></p></header><p class="headline">${news.trend ? `<i class="${news.trend > 0 ? 'good' : 'bad'}">${icon(news.trend > 0 ? 'up' : 'down')}</i>` : ''}${esc(news.text)}</p>${v.find(news.product) ? `<div class="acts">${button(`${tag(v.find(news.product))} fiyatına bak`, 'product', 'blue', attr('id', news.product))}</div>` : ''}`; }
  if (kind === 'o') { const o = now.orders.find(item => item.id === id), p = o && v.find(o.product); if (!p) return ''; const who = [...CUSTOMERS.keys()][[...o.product].reduce((sum, c) => sum + c.charCodeAt(0), o.quantity) % CUSTOMERS.size], has = p.owned >= o.quantity;
    return `<header>${v.face(who)}<p><b>${who}</b><small>Müşteri, bugün geçerli</small></p></header><div class="wanted">${v.thumb(p.id)}<p><b>${o.quantity} ${esc(p.name)} arıyorum</b><span>Hepsine ${money(o.reward)} veririm.</span><small>${o.done ? 'Teşekkürler, elime ulaştı!' : `Sende ${p.owned} tane var`}</small></p></div>${o.done ? '' : `<div class="acts">${has ? button(`Bende var, gönder ${coins(o.reward)}`, 'order', 'main wide', attr('id', o.id)) : button(`${tag(p)} bul`, 'product', 'blue', attr('id', p.id))}</div>`}`; }
  if (kind === 's') { const list = now.traders.filter(t => !t.me && !t.followed); return !list.length ? '' : `<h3>Tanıyor olabilirsin</h3><div class="strip">${list.map(t => `<div class="who"><button data-do="person"${attr('id', t.name)}>${v.face(t.name, 'big')}<b>${esc(t.name)}</b></button><small>${amount(t.assets)} varlık</small>${button('Takip et', 'follow', 'blue slim', attr('id', t.id))}</div>`).join('')}</div>`; }
  const l = now.listings.find(item => item.id === id); if (!l) return ''; const p = v.find(l.product), talk = now.comments.filter(c => c.listing === l.id), own = talk.find(c => c.author === l.seller && !c.reply) ?? (l.mine ? talk.find(c => c.mine && !c.reply) : null), others = talk.filter(c => c !== own), last = others.at(-1), trader = now.traders.find(t => t.name === l.seller), isLiked = v.liked.has(l.id), likes = l.likes + (isLiked ? 1 : 0), seller = l.mine ? now.player : l.seller;
  return `<header><button data-do="person"${attr('id', seller)}>${v.face(seller)}<p>${v.named(seller)}<small>${ago(l.age)}${trader?.followed ? ', takiptesin' : ''}</small></p></button>${!l.mine && trader && !trader.followed ? `<button class="link" data-do="follow"${attr('id', trader.id)}>Takip et</button>` : ''}</header>
    <div class="shot" data-like="${esc(l.id)}">${v.photo(l)}<span class="price">${coins(l.price)}<small>tanesi</small></span>${l.quantity > 1 ? `<span class="count">${l.quantity} tane</span>` : ''}</div>
    <div class="acts"><button class="act${isLiked ? ' on' : ''}" data-do="like"${attr('id', l.id)} aria-label="Beğen">${icon('heart')}<b>${likes || ''}</b></button><button class="act" data-do="talk"${attr('id', l.id)} aria-label="Yorumlar">${icon('chat')}<b>${others.length || ''}</b></button>${l.mine ? `<span class="grow"></span>${button('Kaldır', 'cancel', 'plain slim', attr('id', l.id))}` : `<button class="act" data-do="deal"${attr('id', l.id)} aria-label="Mesajla teklif ver">${icon('send')}</button><span class="grow"></span>${button(`Satın al`, 'buy', 'main', attr('id', l.id) + (l.price > now.balance ? ' disabled' : ''))}`}</div>
    <div class="words"><p><b>${esc(seller)}</b> ${esc(own ? own.text : l.words)} <button class="tagged" data-do="product"${attr('id', p.id)}>${tag(p)}</button></p>${v.mood(l)}${last ? `<p class="last"><b>${last.mine ? esc(now.player) : esc(last.author)}</b> ${esc(last.text)}</p>` : ''}${others.length > 1 ? `<button class="more" data-do="talk"${attr('id', l.id)}>${others.length} yorumun hepsini gör</button>` : ''}</div>`;
}

// ------------------------------------------------------------ keşfet

export function explore(v) {
  const { now } = v, hot = now.products.filter(p => p.kind !== 'Collection').sort((a, b) => Math.abs(b.change) - Math.abs(a.change)), deals = [...now.listings].filter(l => !l.mine && v.find(l.product)).sort((a, b) => a.price / v.find(a.product).price - b.price / v.find(b.product).price);
  return `<h1>Gündem</h1><div class="hot">${hot.map((p, k) => { const total = p.supply + p.demand; return `<button data-do="product"${attr('id', p.id)}${p.id === 'ekmek' ? ' data-t="tutorial-product"' : ''}><em>${k + 1}</em>${v.thumb(p.id)}<p><b>${tag(p)}</b><span class="tug"><u style="width:${total ? p.demand / total * 100 : 50}%"></u></span><small>${p.demand} kişi arıyor, ${p.supply} tane var</small></p><span class="right"><b>${amount(p.price)}</b>${trend(p)}</span></button>`; }).join('')}</div>
    <h1>Kelepirler</h1>${deals.length ? `<div class="tiles">${deals.map(l => `<button data-do="post"${attr('id', l.id)}>${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}</div>` : '<p class="empty">Şu an satılık bir şey yok. Birazdan yeni gönderiler gelir.</p>'}`;
}

// ------------------------------------------------------------ mesajlar

const LAST_WORDS = { Waiting: 'yanıt bekliyor', Accepted: 'anlaşma oldu', Rejected: 'olmadı', Closed: 'süresi geçti', Withdrawn: 'geri çekildi' };
export function chats(v) {
  const { now } = v, people = now.traders.filter(t => !t.me).map(t => { const list = now.messages.filter(m => m.person === t.name); return { t, last: list.at(-1), at: now.messages.lastIndexOf(list.at(-1)), unread: list.some(m => m.unread), waits: now.offers.some(o => !o.mine && o.buyer === t.name) }; }).sort((a, b) => b.waits - a.waits || b.at - a.at);
  return `<h1>Mesajlar</h1>${people.map(({ t, last, unread, waits }) => `<button class="mail${unread ? ' unread' : ''}" data-do="chat"${attr('id', t.name)}>${v.face(t.name, 'mid')}<p>${v.named(t.name)}<small>${t.typing ? '<i class="typing">yazıyor</i>' : !last ? 'Pazarlık için ilk mesajı sen at' : last.product ? `${last.mine ? 'Sen: ' : ''}${last.quantity} ${esc(v.find(last.product)?.name ?? 'mal')} için ${amount(last.price * last.quantity)} Yawa, ${LAST_WORDS[last.state]}` : `${last.mine ? 'Sen: ' : ''}${esc(last.text)}`}</small></p>${waits ? '<span class="chip">Teklif</span>' : unread ? '<i class="dot"></i>' : ''}</button>`).join('')}
    <button class="mail game" data-do="link">${v.face('Tombik', 'mid')}<p><b>Tombik</b><small>${now.linkLeft > 0 ? `Mola verelim mi? Bağla Sat'tan ${amount(now.linkLeft)} Yawa'ya kadar harçlık çıkar.` : 'Bugünkü harçlık bitti ama yine de oynarız.'}</small></p><span class="chip plain">Oyna</span></button>`;
}

export function thread(v, person) {
  const { now } = v, t = now.traders.find(item => item.name === person), list = now.messages.filter(m => m.person === person);
  const bubble = m => { if (!m.product) return `<div class="say${m.mine ? ' mine' : ''}"><p>${esc(m.text)}</p></div>`; const p = v.find(m.product), isOpen = m.state === 'Waiting' && now.offers.some(o => o.id === m.offer);
    return `<div class="say deal${m.mine ? ' mine' : ''}"><div>${v.thumb(m.product)}<p><b>${m.quantity} ${esc(p?.name ?? 'mal')}</b><span>${money(m.price * m.quantity)}</span>${p && !m.mine ? `<small>${m.price >= p.price ? 'Piyasanın üstünde' : `Piyasadan %${Math.max(1, Math.round((1 - m.price / p.price) * 100))} az`}</small>` : '<small>Teklifin</small>'}</p>${isOpen ? (m.mine ? button('Vazgeç', 'withdraw', 'plain slim wide', attr('id', m.offer)) : `<div class="pair">${button('Olmaz', 'reject', 'plain', attr('id', m.offer))}${button('Anlaştık', 'accept', 'main', attr('id', m.offer))}</div>`) : `<em class="${m.state}">${{ Accepted: 'Anlaştınız', Rejected: 'Olmadı', Closed: 'Süresi geçti', Withdrawn: 'Geri çektin' }[m.state] ?? ''}</em>`}</div></div>`; };
  return `${list.length ? '' : `<div class="hello">${v.face(person, 'huge')}<b>${esc(person)}</b><p>Bir gönderisini seç, son fiyatını sor ya da teklif ver.</p></div>`}${list.map(bubble).join('')}${t?.typing ? '<div class="say"><p class="dots"><i></i><i></i><i></i></p></div>' : ''}`;
}

// ------------------------------------------------------------ profil

export function profile(v, person, part) {
  const { now } = v, t = now.traders.find(item => item.name === person) ?? v.me, isMe = t.me, posts = now.listings.filter(l => isMe ? l.mine : l.seller === t.name), place = now.traders.indexOf(t) + 1, followers = isMe ? now.followers : posts.reduce((sum, l) => sum + l.likes, 0);
  const grid = posts.length ? `<div class="tiles">${posts.map(l => `<button data-do="post"${attr('id', l.id)}>${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}</div>` : `<div class="empty">${isMe ? `<p>Henüz satışta gönderin yok.</p>${now.inventory.length ? button('Gönderi paylaş', 'compose', 'main') : button('Keşfet\'ten mal al', 'tab', 'main', ' data-tab="market"')}` : '<p>Şu an satışta gönderisi yok.</p>'}</div>`;
  const stats = `<div class="stats"><button data-do="none"><b>${posts.length}</b><small>gönderi</small></button><button data-do="ranks"><b>${followers}</b><small>${isMe ? 'takipçi' : 'beğeni'}</small></button><button data-do="ranks"><b>${place}.</b><small>sıra</small></button></div>`;
  if (!isMe) return `<div class="bio">${v.face(t.name, 'huge')}${stats}</div><p class="name">${v.named(t.name)}<small>${money(t.assets)} varlık${t.follower ? ', seni takip ediyor' : ''}</small></p><div class="pair">${button(t.followed ? 'Takiptesin' : 'Takip et', 'follow', t.followed ? 'plain' : 'blue', attr('id', t.id))}${button('Mesaj at', 'chat', 'plain', attr('id', t.name))}</div>${grid}`;
  const parts = [['posts', 'grid', 'Gönderi'], ['stock', 'box', 'Depo'], ['gems', 'gem', 'Koleksiyon']], isReady = now.balance >= now.brandNeed;
  const stock = now.inventory.length ? now.inventory.map(item => { const p = v.find(item.id), gain = p.price - item.cost; return `<div class="row">${v.thumb(p.id)}<p><b>${item.quantity} ${esc(p.name)}</b><small>${item.cost ? `Alışın ${amount(item.cost)}, piyasa <span class="${gain >= 0 ? 'good' : 'bad'}">${amount(p.price)}</span>` : `Piyasa ${amount(p.price)}`}</small></p>${button('Paylaş', 'compose', 'main slim', attr('id', p.id))}</div>`; }).join('') : `<div class="empty"><p>Depon boş.</p>${button('Keşfet\'ten mal al', 'tab', 'main', ' data-tab="market"')}</div>`;
  const gems = `<p class="hint">${now.showcase ? 'Vitrin açık. Aldığın parça sezonlar boyu profilinde kalır.' : 'Sezonun son günlerinde satışa çıkar. Aldığın parça sezonlar boyu kalır.'}</p><div class="gems">${now.products.filter(p => p.kind === 'Collection').map(p => `<div class="${p.owned ? 'owned' : ''}">${v.thumb(p.id)}<b>${esc(p.name)}</b>${p.owned ? '<small class="good">Senin</small>' : p.sourceLeft >= 0 ? button(coins(p.sourcePrice), 'gem', 'main slim', attr('id', p.id) + (p.sourcePrice > now.balance ? ' disabled' : '')) : `<small>${money(p.price)}</small>`}</div>`).join('')}</div>`;
  return `<div class="bio">${v.face(now.player, 'huge')}${stats}</div><p class="name">${v.named(now.player)}<small>${now.season}. sezon, ${now.day}. gün. Bitmesine ${now.countdown} var.</small></p>
    <div class="wallet"><p><small>Kasan</small><b>${coins(now.balance)}</b></p><p><small>Toplam varlığın</small><b>${coins(now.assets)}</b></p></div>
    ${isReady ? `<div class="brand"><p><b>Markanı kurabilirsin</b><small>Mavi tik ve kendi ürünün, ${money(now.brandCost)}</small></p>${button('Kur', 'brand', 'blue')}</div>` : `<div class="brand"><p><b>Mavi tik için biriktir</b><small>${amount(now.balance)} / ${money(now.brandNeed)}, kendi markanı kurarsın</small><i class="bar"><u style="width:${Math.min(100, now.balance / now.brandNeed * 100)}%"></u></i></p></div>`}
    <nav class="parts">${parts.map(([id, name, label]) => `<button data-do="part"${attr('id', id)}${part === id ? ' aria-current="true"' : ''}>${icon(name)}${label}</button>`).join('')}</nav>${part === 'stock' ? stock : part === 'gems' ? gems : grid}`;
}

export function ranks(v) {
  const { now } = v, place = now.traders.indexOf(v.me), above = now.traders[place - 1];
  return `<p class="hint">${!above ? 'Zirvedesin, herkes seni izliyor!' : `${esc(above.name)} senden ${money(above.assets - v.me.assets)} önde.`} Sezonun bitmesine ${now.countdown} var.</p><i class="bar"><u style="width:${now.progress * 100}%"></u></i>
    ${now.traders.map((t, k) => `<div class="row${t.me ? ' me' : ''}"><em>${k + 1}</em><button data-do="person"${attr('id', t.name)}>${v.face(t.name, 'mid')}<p>${v.named(t.name)}<small>${money(t.assets)}${t.follower ? ', seni takip ediyor' : ''}</small></p></button>${t.me ? '' : button(t.followed ? 'Takiptesin' : 'Takip et', 'follow', `${t.followed ? 'plain' : 'blue'} slim`, attr('id', t.id))}</div>`).join('')}`;
}

export function activities(v) {
  const { now } = v;
  return now.activities.length ? now.activities.map(a => { const isPerson = now.traders.some(t => t.name === a.person); return `<button class="mail${a.unread ? ' unread' : ''}" data-do="${isPerson ? 'person' : v.find(a.product) ? 'product' : 'none'}"${attr('id', isPerson ? a.person : a.product)}>${isPerson ? v.face(a.person, 'mid') : v.find(a.product) ? `<i class="ring">${v.thumb(a.product)}</i>` : v.face(NEWS, 'mid')}<p><span>${esc(a.text)}</span></p>${a.unread ? '<i class="dot"></i>' : ''}</button>`; }).join('') : '<div class="empty"><p>Satış, takip ve yorum olunca burada görürsün.</p></div>';
}
