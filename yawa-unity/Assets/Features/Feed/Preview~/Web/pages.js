// Sekmelerin üstüne açılan sayfalar: ürün, hikâye, paylaş, sohbet, yorumlar, marka, ayarlar.
import { amount, asInput, coins, esc, money, muted, parsePrice } from './kit.js';
import { activities, attr, button, icon, post, profile, ranks, tag, thread, trend } from './views.js';

const CHART = { width: 320, height: 76, hours: 48 }, OFFER_FLOOR = .5, OFFER_START = .88, MAX_COMMENT = 140;
const ASK = 'Son fiyatın ne olur?', REPLY = ['Teklif ver, bakarız.', 'Bu fiyat son.'], OUTLOOK = ['Bu fiyata çabuk gider.', 'Satılması zaman alabilir.', 'Müşteriler bu fiyatı pahalı bulur.'];
export const nudge = (text, share) => { const value = parsePrice(text); return Number.isFinite(value) && value > 0 ? asInput(value * (1 + Number(share))) : text; };
const stepper = (value, max) => `<div class="stepper" data-max="${max}"><button data-step="-1" aria-label="Azalt">−</button><output>${value}</output><button data-step="1" aria-label="Artır">+</button><button class="most" data-step="max">Hepsi</button></div>`;

/** Fiyatın nereye gidebileceğini arz ve talepten söyler; kesin konuşmaz, çünkü haberler de etkiler. */
export function reason(p) {
  if (p.demand <= 0) return ''; if (!p.supply) return 'Satan hiç yok. Getiren iyi kazanır.';
  if (p.demand > p.supply * 1.15) return 'İsteyen çok, mal az. Fiyat yükselebilir.'; if (p.supply > p.demand * 1.15) return 'Mal çok, isteyen az. Fiyat düşebilir.'; return 'Arz ile talep dengede. Fiyat sakin.';
}
function chart(history) {
  const points = history.slice(-CHART.hours); if (points.length < 3) return ''; const low = Math.min(...points), high = Math.max(...points), span = high - low || 1, line = points.map((value, i) => `${(i / (points.length - 1) * CHART.width).toFixed(1)},${(CHART.height - 6 - (value - low) / span * (CHART.height - 12)).toFixed(1)}`).join(' ');
  return `<div class="chart"><svg viewBox="0 0 ${CHART.width} ${CHART.height}" preserveAspectRatio="none"><polyline points="${line}"/></svg><span>En düşük ${amount(low)}</span><span>En yüksek ${amount(high)}</span></div>`;
}

/** Her sayfa: başlık, gövde ve isteğe bağlı alt çubuk. isForm olanlar pazar değişince baştan çizilmez. */
export const PAGES = {
  product: {
    title: (state, v) => esc(tag(v.find(state.id) ?? { name: 'ürün' })),
    body(state, v) {
      const { now } = v, p = v.find(state.id); if (!p) return '<div class="empty"><p>Bu ürün artık satılmıyor.</p></div>';
      const list = now.listings.filter(l => l.product === p.id), total = p.supply + p.demand, left = p.sourceLeft, affordable = Math.max(1, Math.min(left, Math.floor(now.balance / (p.sourcePrice || 1)))); state.quantity = Math.max(1, Math.min(state.quantity ?? 1, affordable));
      return `<div class="about">${v.thumb(p.id)}<div><small>Piyasa fiyatı</small><b>${coins(p.price)}</b>${trend(p)}</div></div>
        ${total ? `<div class="scale"><p><b>${p.demand}</b> kişi arıyor<small>talep</small></p><span class="tug"><u style="width:${p.demand / total * 100}%"></u></span><p><b>${p.supply}</b> tane var<small>arz</small></p></div><p class="why">${reason(p)}</p>` : ''}${chart(p.history)}
        ${left >= 0 && p.kind !== 'Collection' ? `<div class="source"><p><b>${p.kind === 'Brand' ? 'Atölyen' : 'Toptancı'}</b><small>${left ? `Tanesi ${amount(p.sourcePrice)}, bugün ${left} tane kaldı` : 'Bugünkü hakkın bitti, yarın yine gel'}</small></p>${left ? `${stepper(state.quantity, affordable)}${button(`${state.quantity} tane al ${coins(p.sourcePrice * state.quantity)}`, 'restock', 'main wide', `${attr('id', p.id)} data-t="tutorial-buy"${p.sourcePrice > now.balance ? ' disabled' : ''}`)}` : ''}</div>` : ''}
        <h3>Satan hesaplar<small>Sende ${p.owned} var</small></h3>${list.length ? `<div class="tiles">${list.map(l => `<button data-do="post"${attr('id', l.id)}>${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}</div>` : '<p class="hint">Şu an satan yok.</p>'}`;
    },
  },
  post: { title: () => 'Gönderi', body: (state, v) => { const html = post(v, 'l:' + state.id); return html ? `<article class="post">${html}</article>` : '<div class="empty"><p>Bu gönderi kalktı. Mal satıldı ya da geri çekildi.</p></div>'; } },
  person: { title: state => esc(state.id), body: (state, v) => profile(v, state.id, 'posts') },
  ranks: { title: () => 'En zenginler', body: (state, v) => ranks(v) },
  activity: { title: () => 'Bildirimler', body: (state, v) => activities(v) },
  chat: {
    isForm: true, isBottom: true,
    title: (state, v) => `<button class="who-title" data-do="person"${attr('id', state.id)}>${v.face(state.id)}<span>${esc(state.id)}<small>çevrimiçi</small></span></button>`,
    body: (state, v) => thread(v, state.id),
    foot(state, v) {
      const list = v.now.listings.filter(l => l.seller === state.id && !l.mine), l = list.find(item => item.id === state.listing) ?? list[0]; if (!l) return `<p class="hint">${esc(state.id)} şu an bir şey satmıyor.</p>`; state.listing = l.id; const p = v.find(l.product), isAsked = v.now.offers.some(o => o.mine && o.listing === l.id);
      const picks = list.length > 1 ? `<div class="picks">${list.map(item => `<button data-do="pick"${attr('id', item.id)}${item.id === l.id ? ' aria-current="true"' : ''} aria-label="${esc(v.find(item.product)?.name)}">${v.photo(item)}</button>`).join('')}</div>` : '';
      if (!state.isBidding) return `${picks}<div class="about-line">${picks ? '' : v.photo(l)}<p><b>${l.quantity} ${esc(p.name)}</b><small>Etiketi ${money(l.price)}, piyasa ${amount(p.price)}</small></p></div><div class="pair">${button('Son fiyatını sor', 'ask', 'plain')}${isAsked ? '<span class="wait">Teklifin bekliyor</span>' : button('Teklif ver', 'bid', 'main')}</div>`;
      state.quantity = Math.max(1, Math.min(l.quantity, state.quantity ?? 1)); state.percent ??= Math.round(OFFER_START * 100); state.tag = l.price;
      return `<div class="about-line">${v.photo(l)}<p><b>${esc(p.name)}</b><small>Etiketi ${money(l.price)}, piyasa ${amount(p.price)}</small></p></div>${stepper(state.quantity, l.quantity)}<p class="bid"></p><input id="bid" type="range" aria-label="Teklif" min="${OFFER_FLOOR * 100}" max="99" value="${state.percent}"><div class="pair">${button('Vazgeç', 'unbid', 'plain')}${button('Gönder', 'offer', 'main', attr('id', l.id))}</div>`;
    },
    refresh(root, state) { const box = root.querySelector('.bid'); if (!box) return; const price = Math.ceil(state.tag * state.percent) / 100; state.price = asInput(price); box.innerHTML = `${coins(price * state.quantity)}<small>tanesi ${amount(price)}, %${100 - state.percent} indirimli</small>`; },
  },
  compose: {
    isForm: true, title: () => 'Yeni gönderi',
    body(state, v) {
      const { now, studio } = v; if (!now.inventory.length) return `<div class="empty"><p>Paylaşacak malın yok. Önce toptancıdan bir şey al.</p>${button('Keşfet\'e git', 'tab', 'main', ' data-tab="market"')}</div>`;
      const item = now.inventory.find(i => i.id === state.id) ?? now.inventory[0], p = v.find(item.id); state.id = item.id; state.quantity = Math.min(item.quantity, state.quantity ?? 3); state.price ??= asInput(item.suggested);
      return `<div class="shot">${studio.img(studio.keyOf(p.id, 'me', state.quantity, 'yeni'), esc(p.name))}</div>${now.inventory.length > 1 ? `<div class="picks">${now.inventory.map(i => `<button data-do="choose"${attr('id', i.id)}${i.id === item.id ? ' aria-current="true"' : ''}>${v.thumb(i.id)}<small>${i.quantity}</small></button>`).join('')}</div>` : ''}
        <div class="field"><label>Kaç ${esc(p.name.toLocaleLowerCase('tr-TR'))}?</label>${stepper(state.quantity, item.quantity)}</div>
        <div class="field"><label for="price">Tanesi kaça?<small>Piyasa ${amount(p.price)}, alışın ${amount(item.cost)}</small></label><div class="nudge"><button data-nudge="-.05" aria-label="Fiyatı düşür">−%5</button><input id="price" inputmode="decimal" maxlength="12" autocomplete="off" value="${esc(state.price)}"><button data-nudge=".05" aria-label="Fiyatı artır">+%5</button></div></div>
        <p class="quote" aria-live="polite"></p><div class="field"><input id="caption" maxlength="${MAX_COMMENT}" autocomplete="off" placeholder="Açıklama yaz (istersen)" aria-label="Açıklama" value="${esc(state.caption ?? '')}"></div>`;
    },
    foot: (state, v) => v.now.inventory.length ? button('Paylaş', 'share', 'main wide', ' data-t="tutorial-list"') : '',
    refresh(root, state, game) { const box = root.querySelector('.quote'); if (!box) return; const [tone, text, outlook, fee] = game.Quote(state.id, state.quantity, state.price).split('|'); box.innerHTML = `<b class="${tone === '-' ? 'bad' : tone === '+' ? 'good' : ''}">${esc(text)}</b><small>${tone === '?' ? '' : `${OUTLOOK[outlook]} Paylaşma ücreti ${fee}.`}</small>`; },
  },
  talk: {
    isForm: true, isLow: true, title: () => 'Yorumlar',
    body(state, v) { const { now } = v, l = now.listings.find(item => item.id === state.id); if (!l) return '<div class="empty"><p>Bu gönderi kalktı.</p></div>'; const list = now.comments.filter(c => c.listing === l.id); return list.length ? list.map(c => `<div class="comment${c.reply ? ' reply' : ''}">${v.face(c.mine ? now.player : c.author)}<p><b>${esc(c.mine ? now.player : c.author)}</b> ${esc(c.text)}</p></div>`).join('') : '<p class="hint">Henüz yorum yok. İlk sen yaz.</p>'; },
    foot(state, v) { const l = v.now.listings.find(item => item.id === state.id); return l ? `<div class="chips">${(l.mine ? REPLY : [ASK]).map(text => `<button data-do="say" data-text="${text}">${text}</button>`).join('')}</div><div class="write">${v.face(v.now.player)}<input id="words" maxlength="${MAX_COMMENT}" autocomplete="off" placeholder="Yorum yaz" aria-label="Yorum">${button(icon('send'), 'say', 'blue slim', ' aria-label="Gönder"')}</div>` : ''; },
  },
  brand: {
    isForm: true, title: () => 'Markanı kur',
    body: (state, v) => `<p class="hint">Mühür ${money(v.now.brandCost)}. Marka sezonlar boyu senindir, adının yanına mavi tik gelir.</p><div class="field"><label for="brand">Marka adı</label><input id="brand" maxlength="20" autocomplete="off"></div><div class="field"><label for="good">Ürün adı</label><input id="good" maxlength="20" autocomplete="off"></div><div class="field"><label for="base">Taban fiyat<small>${amount(v.now.brandMin)} ile ${amount(v.now.brandMax)} arası</small></label><input id="base" inputmode="decimal" maxlength="12" autocomplete="off"></div><p class="quote"></p>`,
    foot: () => button('Markayı kur', 'stamp', 'main wide'),
  },
  settings: { title: () => 'Ayarlar', body: state => `<div class="row"><p><b>Ses</b><small>Bildirim ve satış sesleri</small></p>${button(muted() ? 'Kapalı' : 'Açık', 'mute', 'plain')}</div><div class="row"><p><b>Hesabı sıfırla</b><small>${state.isSure ? 'Paran, malların ve gönderilerin gider. Geri alınamaz.' : 'Şimdiki ilerlemen silinir'}</small></p>${button(state.isSure ? 'Evet, sil' : 'Sıfırla', 'restart', 'plain')}</div>` },
};

export const STORY_TONES = { elma: '#a92a1c', ekmek: '#8a5a20', telefon: '#24508f', bilgisayar: '#41506b', altin: '#8a6508', araba: '#9c3a12' };
export function story(v, list, index) {
  const p = v.find(list[index]), most = Math.max(p.supply, p.demand, 1);
  return `<div class="ticks">${list.map((_, k) => `<i class="${k < index ? 'full' : k === index ? 'now' : ''}"><u></u></i>`).join('')}</div><header><i class="ring">${v.thumb(p.id)}</i><p><b>${tag(p)}</b><small>Fiyat hikâyesi, şimdi</small></p><button data-do="unstory" aria-label="Kapat">${icon('close')}</button></header>
    <div class="scene">${v.thumb(p.id)}<b>${amount(p.price)}<small> Yawa</small></b>${trend(p)}</div>
    <div class="sides"><p><span>${p.demand} kişi arıyor</span><i style="width:${p.demand / most * 100}%"></i></p><p><span>${p.supply} tane satılıyor</span><i style="width:${p.supply / most * 100}%"></i></p></div><p class="why">${reason(p)}</p><div class="acts">${button('Satanları gör', 'product', 'white wide', attr('id', p.id))}</div>`;
}
