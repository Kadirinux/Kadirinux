// Açılan pencereler: ürün, satış, teklif, yorum, marka, ayarlar.
import { amount, asInput, coins, esc, money, muted, parsePrice } from './kit.js';
import { button, face, row } from './screens.js';

const CHART = { width: 320, height: 64, hours: 48 }, OFFER_FLOOR = .5, OFFER_START = .85, SUGGESTED_MARKUP = 1.05, MIN_GAIN = 1.12, MAX_MARKUP = 1.18, MAX_COMMENT = 140;
const ASK = ['Son fiyatın ne olur?', 'Pahalı geldi, biraz iner misin?'], REPLY = ['Teklif ver, bakarız.', 'Bu fiyat son.'];
const OUTLOOK = ['Bu fiyata çabuk gider.', 'Satılması zaman alabilir.', 'Müşteriler bu fiyatı pahalı bulur.'];
const id = value => `data-id="${esc(value)}"`;
const stepper = (value, max) => `<div class="stepper" data-max="${max}"><button data-step="-1" aria-label="Azalt">−</button><output>${value}</output><button data-step="1" aria-label="Artır">+</button><button class="most" data-step="max">Hepsi</button></div>`;

/** Fiyatın nereye gidebileceğini arz ve talepten söyler; kesin konuşmaz, çünkü haberler de etkiler. */
export function reason(p) {
  if (p.demand <= 0) return '';
  if (!p.supply) return 'Tezgâhlarda hiç yok. Getiren iyi kazanır.';
  if (p.demand > p.supply * 1.15) return 'İsteyen çok, mal az. Fiyat yükselebilir.';
  if (p.supply > p.demand * 1.15) return 'Mal çok, isteyen az. Fiyat düşebilir.';
  return 'Arz ile talep dengede. Fiyat sakin.';
}
/** Piyasanın biraz üstü; alıştan zarar ettirecekse müşterinin hâlâ alacağı yere kadar yükselir. */
const suggest = (price, cost) => Math.min(price * MAX_MARKUP, Math.max(price * SUGGESTED_MARKUP, cost * MIN_GAIN));
function chart(history) {
  const points = history.slice(-CHART.hours); if (points.length < 3) return '';
  const low = Math.min(...points), high = Math.max(...points), span = high - low || 1, line = points.map((v, i) => `${(i / (points.length - 1) * CHART.width).toFixed(1)},${(CHART.height - 6 - (v - low) / span * (CHART.height - 12)).toFixed(1)}`).join(' ');
  return `<div class="chart"><svg viewBox="0 0 ${CHART.width} ${CHART.height}" preserveAspectRatio="none"><polygon points="0,${CHART.height} ${line} ${CHART.width},${CHART.height}"/><polyline points="${line}"/></svg><span>En yüksek ${amount(high)}</span><span>En düşük ${amount(low)}</span></div>`;
}
const change = p => { const percent = Math.round(p.change * 100); return `<span class="chg ${percent > 0 ? 'good' : percent < 0 ? 'bad' : ''}">${percent > 0 ? '▲' : percent < 0 ? '▼' : ''} %${Math.abs(percent)}</span>`; };

export const SHEETS = {
  product: {
    draw(state, now, find, pic) {
      const p = find(state.id); if (!p) return '<p>Bu ürün artık pazarda yok.</p>';
      const list = now.listings.filter(l => l.product === p.id), total = p.supply + p.demand, left = p.sourceLeft, affordable = Math.min(left, Math.floor(now.balance / (p.sourcePrice || 1)));
      state.quantity = Math.max(1, Math.min(state.quantity ?? 1, Math.max(1, affordable)));
      return `<div class="head">${pic(p.id)}<div><h2>${esc(p.name)}</h2><b class="now">${coins(p.price)}</b>${change(p)}</div></div>
        ${total ? `<div class="scale"><span>Arz <b>${p.supply}</b></span><i><u style="width:${p.supply / total * 100}%"></u></i><span>Talep <b>${p.demand}</b></span></div><p class="why">${reason(p)}</p>` : ''}${chart(p.history)}
        ${left >= 0 && p.kind !== 'Collection' ? `<div class="source"><p><b>${p.kind === 'Brand' ? 'Atölyen' : 'Toptancı'}</b><small>${left ? `Tanesi ${amount(p.sourcePrice)}, bugün ${left} tane kaldı` : 'Bugünkü hakkın bitti, yarın yine gel'}</small></p>${left ? `${stepper(state.quantity, Math.max(1, affordable))}${button(`<span class="buy">${state.quantity} tane al ${coins(p.sourcePrice * state.quantity)}</span>`, 'restock', 'main', `${id(p.id)} data-t="tutorial-buy"${affordable < 1 ? ' disabled' : ''}`)}` : ''}</div>` : ''}
        <h3>Tezgâhlar<small>Deponda ${p.owned} var</small></h3>
        ${list.length ? '' : '<p class="empty">Şu an satan yok.</p>'}
        ${list.map(l => { const talk = now.comments.filter(c => c.listing === l.id).length, isAsked = now.offers.some(o => o.mine && o.listing === l.id), chat = `<button class="chat" data-do="talk" ${id(l.id)} aria-label="Yorumlar"><svg viewBox="0 0 24 24"><path d="M3 3h18v13H11l-5 5v-5H3z"/></svg>${talk || ''}</button>`; return row(face(l.seller), l.mine ? 'Sen' : esc(l.seller), `${l.quantity} tane`, l.mine ? `${chat}<strong>${amount(l.price)}</strong>` : `${chat}${isAsked ? '<span class="done">Teklif verdin</span>' : button('Pazarlık', 'offer', 'plain slim', id(l.id))}${button(coins(l.price), 'buy', 'main slim', id(l.id) + (l.price > now.balance ? ' disabled' : ''))}`, l.mine ? 'me' : ''); }).join('')}`;
    },
  },
  sell: {
    isForm: true,
    draw(state, now, find, pic) {
      const p = find(state.id), item = now.inventory.find(i => i.id === state.id); state.quantity ??= Math.min(item.quantity, 3); state.price ??= asInput(suggest(p.price, item.cost));
      return `<div class="head">${pic(p.id)}<div><h2>${esc(p.name)} sat</h2><p>Piyasa ${money(p.price)}, alışın ${amount(item.cost)}</p></div></div>
        <label>Kaç tane?</label>${stepper(state.quantity, item.quantity)}
        <label for="price">Tane fiyatı</label><div class="price"><button data-nudge="-.05" aria-label="Fiyatı düşür">−%5</button><input id="price" inputmode="decimal" maxlength="12" autocomplete="off" value="${state.price}"><button data-nudge=".05" aria-label="Fiyatı artır">+%5</button></div>
        <p class="quote" aria-live="polite"></p>${button('Tezgâha koy', 'list', 'main big', `${id(p.id)} data-t="tutorial-list"`)}`;
    },
    refresh(card, state, game) {
      const [tone, text, outlook, fee] = game.Quote(state.id, state.quantity, state.price).split('|');
      card.querySelector('.quote').innerHTML = `<b class="${tone === '-' ? 'bad' : tone === '+' ? 'good' : ''}">${esc(text)}</b><small>${tone === '?' ? '' : `${OUTLOOK[outlook]} İlan ücreti ${fee}.`}</small>`;
    },
  },
  offer: {
    isForm: true,
    draw(state, now, find, pic) {
      const l = now.listings.find(item => item.id === state.id); if (!l) return '<p>Bu ilan kalkmış.</p>'; const p = find(l.product);
      state.quantity ??= 1; state.percent ??= Math.round(OFFER_START * 100); state.tag = l.price;
      return `<div class="head">${pic(p.id)}<div><h2>${esc(l.seller)} ile pazarlık</h2><p>Etiketi ${money(l.price)}, piyasa ${amount(p.price)}</p></div></div>
        <label>Kaç tane?</label>${stepper(state.quantity, l.quantity)}
        <label for="bid">Tanesine ne verirsin?</label><p class="bid"></p><input id="bid" type="range" min="${OFFER_FLOOR * 100}" max="99" value="${state.percent}"><div class="ends"><span>Yarısı</span><span>Etiket fiyatı</span></div>
        <p class="quote"></p>${button('Teklif ver', 'send', 'main big', id(l.id))}${button('Önce son fiyatını sor', 'talk', 'plain big', id(l.id))}`;
    },
    refresh(card, state) {
      const box = card.querySelector('.bid'); if (!box) return; const price = Math.ceil(state.tag * state.percent) / 100; state.price = asInput(price); box.innerHTML = `${coins(price)}<small>%${100 - state.percent} indirim</small>`;
      card.querySelector('.quote').innerHTML = `<b>Kabul ederse ${money(price * state.quantity)} ödersin.</b><small>Para, satıcı kabul edince çıkar. Çok düşük teklif geri çevrilir.</small>`;
    },
  },
  talk: {
    isForm: true, isLive: true,
    draw(state, now, find, pic) {
      const l = now.listings.find(item => item.id === state.id); if (!l) return '<h2>İlan kalktı</h2><p>Mal satıldı ya da geri çekildi.</p>'; const p = find(l.product);
      return `<div class="head small">${pic(p.id)}<div><h2>${l.mine ? 'Tezgâhın' : esc(l.seller)}</h2><p>${l.quantity} ${esc(p.name)}, tanesi ${money(l.price)}</p></div></div><div class="thread"></div>
        <div class="chips">${(l.mine ? REPLY : ASK).map(text => `<button data-do="say" data-text="${text}">${text}</button>`).join('')}</div>
        <div class="write"><input id="words" maxlength="${MAX_COMMENT}" autocomplete="off" placeholder="Bir şey yaz" aria-label="Yorum"><button class="btn main" data-do="say">Gönder</button></div>`;
    },
    refresh(card, state, game, now) {
      const box = card.querySelector('.thread'); if (!box) return; const list = now.comments.filter(c => c.listing === state.id), key = list.map(c => c.id).join(); if (box.dataset.key === key) return; box.dataset.key = key;
      box.innerHTML = list.length ? list.map(c => `<div class="say${c.mine ? ' mine' : ''}">${c.mine ? '' : face(c.author)}<p><small>${c.mine ? 'Sen' : esc(c.author)}</small>${esc(c.text)}</p></div>`).join('') : '<p class="empty">Henüz konuşan yok. İlk sen sor.</p>'; box.scrollTop = box.scrollHeight;
    },
  },
  brand: {
    isForm: true,
    draw: (state, now) => `<h2>Markanı kur</h2><p>Mühür ${money(now.brandCost)}. Marka sezonlar boyu senindir.</p>
      <label for="brand">Marka adı</label><input id="brand" maxlength="20" autocomplete="off"><label for="good">Ürün adı</label><input id="good" maxlength="20" autocomplete="off">
      <label for="base">Taban fiyat (${amount(now.brandMin)} ile ${amount(now.brandMax)} arası)</label><input id="base" inputmode="decimal" maxlength="12" autocomplete="off"><p class="quote"></p>${button('Mührü bas', 'stamp', 'main big')}`,
  },
  settings: { draw: () => `<h2>Ayarlar</h2><div class="row"><p><b>Ses</b><small>Çarşının sesleri</small></p>${button(muted() ? 'Kapalı' : 'Açık', 'mute', 'plain')}</div><div class="row"><p><b>Baştan başla</b><small>Bu deneme ilerlemeni saklamaz</small></p>${button('Yeni oyun', 'restart', 'plain')}</div>` },
};
export const nudge = (text, share) => { const value = parsePrice(text); return Number.isFinite(value) && value > 0 ? asInput(value * (1 + Number(share))) : text; };
