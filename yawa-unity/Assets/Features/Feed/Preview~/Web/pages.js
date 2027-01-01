// Sekmelerin üstüne açılan sayfalar: ürün, hayal, satış, sohbet, yorumlar, marka, ayarlar.
import { amount, asInput, coins, esc, money, muted, parsePrice, still } from './kit.js';
import { GOSSIP, activities, attr, button, dreamPage, icon, oddsText, person, post, ranks, thread, trend, awayText } from './views.js';

const CHART = { width: 320, height: 76, hours: 48 }, OFFER_FLOOR = .5, OFFER_START = .88, MAX_COMMENT = 140, DEAR_SOURCE = .97;
/** Toptancının bugünkü fiyatı iyi mi? İlan ücreti de düşünülür: piyasaya eşit fiyat zarardır. */
const dayText = p => { const gap = Math.round((1 - p.sourcePrice / p.price) * 100); return p.sourcePrice > p.price ? `Piyasadan %${-gap || 1} pahalı, bugün alma` : p.sourcePrice >= p.price * DEAR_SOURCE ? 'Piyasayla aynı, kâr bırakmaz' : `Piyasadan %${gap} ucuz`; };
const ASK = 'Son fiyatın ne olur?', REPLY = ['Teklif ver, bakarız.', 'Bu fiyat son.'], OUTLOOK = ['Bu fiyata çabuk gider.', 'Satılması zaman alabilir.', 'Müşteriler bu fiyatı pahalı bulur.'];
export const nudge = (text, share) => { const value = parsePrice(text); return Number.isFinite(value) && value > 0 ? asInput(Math.max(1, value + Math.sign(share) * Math.max(1, Math.round(value * Math.abs(share))))) : text; };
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
    title: (state, v) => esc(v.find(state.id)?.name ?? 'Ürün'),
    body(state, v) {
      const { now } = v, p = v.find(state.id); if (!p) return '<div class="empty"><p>Bu ürün artık satılmıyor.</p></div>';
      const list = now.listings.filter(l => l.product === p.id), total = p.supply + p.demand, left = p.sourceLeft, room = v.roomFor(p.id), affordable = Math.max(1, Math.min(left, room, Math.floor(now.balance / (p.sourcePrice || 1)))), isDear = p.sourcePrice >= p.price * DEAR_SOURCE, rumor = v.rumorOf(p.id); state.quantity = Math.max(1, Math.min(state.quantity ?? 1, affordable));
      return `<div class="about">${v.slot(p.id)}<div><small>Piyasa fiyatı</small><b>${coins(p.price)}</b>${trend(p)}</div></div>
        ${total ? `<div class="scale"><p><b>${p.demand}</b> müşteri<small>günlük talep</small></p><span class="tug"><u style="width:${p.demand / total * 100}%"></u></span><p><b>${p.supply}</b> tane var<small>arz</small></p></div><p class="why">${reason(p)}</p>` : ''}${v.wantedBy(p.id) ? `<button class="needed" data-do="dream"${attr('id', v.wantedBy(p.id).id)}>${icon('home')}${esc(v.wantedBy(p.id).place)} işine yarar${icon('next', 'go')}</button>` : ''}${rumor ? `<div class="hearsay">${v.face(rumor.source || GOSSIP)}<p><b>${esc(rumor.source || GOSSIP)}</b>${esc(rumor.text)}<small>${oddsText(rumor)}. Çıkarsa fiyat ${rumor.trend > 0 ? 'yükselir' : 'düşer'}.</small></p></div>` : ''}${chart(p.history)}
        ${left >= 0 && p.kind !== 'Collection' ? `<div class="source"><p><b>${p.kind === 'Brand' ? 'Atölyen' : 'Toptancı'}</b><small>${left ? `${left} tane kaldı, fiyat yarın değişir` : 'Bugünkü hakkın bitti, yarın yine gel'}</small></p><p class="day"><b>${amount(p.sourcePrice)}</b><small class="${isDear ? 'bad' : 'good'}">${dayText(p)}</small></p>${left ? `${stepper(state.quantity, affordable)}<p class="room">${room ? `${state.quantity * p.space} yer kaplar, depoda ${now.storeRoom - now.storeUsed} yer boş` : 'Deponda bu mala yer yok. Önce bir şey sat.'}</p>${!room ? button('Deponda yer yok', 'none', 'wide', ' disabled') : p.sourcePrice > now.balance ? button(`${amount(p.sourcePrice - now.balance)} Yawa daha lazım`, 'none', 'wide', ' disabled') : button(`${state.quantity} tane al ${coins(p.sourcePrice * state.quantity)}`, 'restock', isDear ? 'plain wide' : 'main wide', `${attr('id', p.id)} data-t="tutorial-buy"`)}` : ''}</div>` : ''}
        <h3>Satanlar<small>Sende ${p.owned} var</small></h3>${list.length ? `<div class="tiles">${list.map(l => `<button data-do="post"${attr('id', l.id)}>${v.photo(l)}<span class="price">${amount(l.price)}</span></button>`).join('')}</div>` : '<p class="hint">Şu an satan yok.</p>'}`;
    },
  },
  dream: { title: (state, v) => { const d = v.findDream(state.id); return esc(d?.title || d?.place || 'Hayal'); }, body(state, v) { const d = v.findDream(state.id); return d ? dreamPage(v, d) : ''; } },
  return: {
    isLow: true, title: (state, v) => `Hoş geldin ${esc(v.now.player)}!`,
    body({ report }, v) { const { sales } = report, words = sales.map(s => `${s.quantity} ${esc(s.name.toLocaleLowerCase('tr-TR'))}`).join(', ');
      return `<div class="speaker">${v.face(report.person, 'mid')}<div class="balloon"><b>${esc(report.person)}</b><p>${esc(report.note)}</p></div></div>
        <h3>${sales.length ? `Sen yokken ${words} satıldı` : 'Tezgâhın seni bekledi'}</h3>${sales.length ? sales.map(s => `<div class="row">${v.slot(s.product)}<p><b>${s.quantity} ${esc(s.name)}</b><small>${s.profit >= 0 ? `${money(s.profit)} kâr` : `${money(-s.profit)} zarar`}</small></p><b class="gain">${coins(s.amount)}</b></div>`).join('') : `<p class="hint">Bu kez satış olmadı. Çıkmadan önce tezgâha uygun fiyatlı mal koyarsan sen yokken de satılır.</p>`}`; },
    foot: ({ report }) => `<p class="hint">${awayText(report.minutes)} yoktun. Pazar seni bekledi, hiçbir şey kaçırmadın.</p>${button('Tezgâhıma bak', 'welcome', 'main wide')}`,
  },
  post: { title: () => 'İlan', body: (state, v) => { const html = post(v, 'l:' + state.id); return html ? `<article class="post">${html}</article>` : '<div class="empty"><p>Bu ilan kalktı. Mal satıldı ya da geri çekildi.</p></div>'; } },
  person: { title: state => esc(state.id), body: (state, v) => person(v, state.id) },
  ranks: { title: () => 'En sevilen esnaf', body: (state, v) => ranks(v) },
  activity: { title: () => 'Bildirimler', body: (state, v) => activities(v) },
  chat: {
    isForm: true, isBottom: true,
    title: (state, v) => `<button class="who-title" data-do="person"${attr('id', state.id)}>${v.face(state.id)}<span>${esc(state.id)}<small>${v.now.listings.filter(l => l.seller === state.id).length} ilanı var</small></span></button>`,
    body: (state, v) => thread(v, state.id),
    foot(state, v) {
      const list = v.now.listings.filter(l => l.seller === state.id && !l.mine), l = list.find(item => item.id === state.listing) ?? list[0]; if (!l) return `<p class="hint">${esc(state.id)} şu an bir şey satmıyor.</p>`; state.listing = l.id; const p = v.find(l.product), isAsked = v.now.offers.some(o => o.mine && o.listing === l.id);
      const picks = list.length > 1 ? `<div class="picks">${list.map(item => `<button data-do="pick"${attr('id', item.id)}${item.id === l.id ? ' aria-current="true"' : ''} aria-label="${esc(v.find(item.product)?.name)}">${v.photo(item)}</button>`).join('')}</div>` : '';
      if (!state.isBidding) return `${picks}<div class="about-line">${picks ? '' : v.photo(l)}<p><b>${l.quantity} ${esc(p.name)}</b><small>Etiketi ${money(l.price)}, piyasa ${amount(p.price)}</small></p></div><div class="pair">${button('Son fiyatını sor', 'ask', 'plain')}${isAsked ? '<span class="wait">Teklifin bekliyor</span>' : button('Teklif ver', 'bid', 'main')}</div>`;
      state.quantity = Math.max(1, Math.min(l.quantity, state.quantity ?? 1)); state.percent ??= Math.round(OFFER_START * 100); state.tag = l.price;
      return `<div class="about-line">${v.photo(l)}<p><b>${esc(p.name)}</b><small>Etiketi ${money(l.price)}, piyasa ${amount(p.price)}</small></p></div>${stepper(state.quantity, l.quantity)}<p class="bid"></p><input id="bid" type="range" aria-label="Teklif" min="${OFFER_FLOOR * 100}" max="99" value="${state.percent}"><div class="pair">${button('Vazgeç', 'unbid', 'plain')}${button('Gönder', 'offer', 'main', attr('id', l.id))}</div>`;
    },
    refresh(root, state) { const box = root.querySelector('.bid'); if (!box) return; const price = Math.min(state.tag - 1, Math.max(Math.round(state.tag * OFFER_FLOOR), Math.round(state.tag * state.percent / 100))); state.price = asInput(price); box.innerHTML = `${coins(price * state.quantity)}<small>tanesi ${amount(price)}, %${Math.round((1 - price / state.tag) * 100)} indirimli</small>`; },
  },
  compose: {
    isForm: true, title: () => 'Satışa koy',
    body(state, v) {
      const { now, studio } = v; if (!now.inventory.length) return `<div class="empty"><p>Satacak malın yok. Önce toptancıdan bir şey al.</p>${button('Pazara git', 'tab', 'main', ' data-tab="market"')}</div>`;
      const item = now.inventory.find(i => i.id === state.id) ?? now.inventory[0], p = v.find(item.id); state.id = item.id; state.quantity = Math.min(item.quantity, state.quantity ?? 3); state.price ??= asInput(item.suggested);
      return `<div class="shot">${studio.img(studio.keyOf(p.id, 'me', state.quantity, 'yeni'), esc(p.name))}</div>${now.inventory.length > 1 ? `<div class="picks">${now.inventory.map(i => `<button data-do="choose"${attr('id', i.id)}${i.id === item.id ? ' aria-current="true"' : ''}>${v.slot(i.id)}<small>${i.quantity}</small></button>`).join('')}</div>` : ''}
        <div class="field"><label>Kaç ${esc(p.name.toLocaleLowerCase('tr-TR'))}?</label>${stepper(state.quantity, item.quantity)}</div>
        <div class="field"><label for="price">Tanesi kaça?<small>Piyasa ${amount(p.price)}, alışın ${amount(item.cost)}</small></label><div class="nudge"><button data-nudge="-.05" aria-label="Fiyatı düşür">−%5</button><input id="price" inputmode="numeric" maxlength="12" autocomplete="off" value="${esc(state.price)}"><button data-nudge=".05" aria-label="Fiyatı artır">+%5</button></div></div>
        <p class="quote" aria-live="polite"></p><div class="field"><input id="caption" maxlength="${MAX_COMMENT}" autocomplete="off" placeholder="Bir söz ekle (istersen)" aria-label="Açıklama" value="${esc(state.caption ?? '')}"></div>`;
    },
    foot: (state, v) => v.now.inventory.length ? button('Satışa koy', 'share', 'sell wide', ' data-t="tutorial-list"') : '',
    refresh(root, state, game) { const box = root.querySelector('.quote'); if (!box) return; const [tone, text, outlook, fee] = game.Quote(state.id, state.quantity, state.price).split('|'); box.innerHTML = `<b class="${tone === '-' ? 'bad' : tone === '+' ? 'good' : ''}">${esc(text)}</b><small>${tone === '?' ? '' : `${OUTLOOK[outlook]} İlan ücreti ${fee}.`}</small>`; },
  },
  talk: {
    isForm: true, isLow: true, title: () => 'Yorumlar',
    body(state, v) { const { now } = v, l = now.listings.find(item => item.id === state.id); if (!l) return '<div class="empty"><p>Bu ilan kalktı.</p></div>'; const list = now.comments.filter(c => c.listing === l.id); return list.length ? list.map(c => `<div class="comment${c.reply ? ' reply' : ''}">${v.face(c.mine ? now.player : c.author)}<p><b>${esc(c.mine ? now.player : c.author)}</b> ${esc(c.text)}</p></div>`).join('') : '<p class="hint">Henüz yorum yok. İlk sen yaz.</p>'; },
    foot(state, v) { const l = v.now.listings.find(item => item.id === state.id); return l ? `<div class="chips">${(l.mine ? REPLY : [ASK]).map(text => `<button data-do="say" data-text="${text}">${text}</button>`).join('')}</div><div class="write">${v.face(v.now.player)}<input id="words" maxlength="${MAX_COMMENT}" autocomplete="off" placeholder="Yorum yaz" aria-label="Yorum">${button(icon('send'), 'say', 'blue slim', ' aria-label="Gönder"')}</div>` : ''; },
  },
  brand: {
    isForm: true, title: () => 'Markanı kur',
    body: (state, v) => `<p class="hint">Mühür ${money(v.now.brandCost)}. Marka sezonlar boyu senindir, adının yanına altın mühür gelir.</p><div class="field"><label for="brand">Marka adı</label><input id="brand" maxlength="20" autocomplete="off"></div><div class="field"><label for="good">Ürün adı</label><input id="good" maxlength="20" autocomplete="off"></div><div class="field"><label for="base">Taban fiyat<small>${amount(v.now.brandMin)} ile ${amount(v.now.brandMax)} arası</small></label><input id="base" inputmode="numeric" maxlength="12" autocomplete="off"></div><p class="quote"></p>`,
    foot: () => button('Markayı kur', 'stamp', 'main wide'),
  },
  name: {
    isForm: true, isLow: true, title: () => 'Tabelana ne yazalım?',
    body: (state, v) => `<div class="speaker">${v.face('Nermin Teyze', 'mid')}<div class="balloon"><b>Nermin Teyze</b><p>Ekmek torbalarına dükkânının adını yazdıracağım. Sana ne diyelim?</p></div></div><div class="faces">${state.faces.map((src, k) => `<button data-do="face"${attr('id', k)} aria-label="${k + 1}. yüz"${k === state.face ? ' aria-current="true"' : ''}><img class="face mid" alt="" src="${src}"></button>`).join('')}</div><input id="nick" maxlength="20" autocomplete="off" placeholder="Adın" aria-label="Adın" value="${esc(state.name ?? '')}"><p class="quote" aria-live="polite">${state.problem ? `<b class="bad">${esc(state.problem)}</b>` : ''}</p>`,
    foot: () => `<div class="pair">${button('Sonra', 'back', 'plain')}${button('Yazdır', 'rename', 'main')}</div>`,
  },
  settings: { title: () => 'Ayarlar', body: (state, v) => `<div class="row"><p><b>Adın ve yüzün</b><small>${esc(v.now.player)}</small></p>${button('Değiştir', 'name', 'plain')}</div><div class="row"><p><b>Ses</b><small>Bildirim ve satış sesleri</small></p>${button(muted() ? 'Kapalı' : 'Açık', 'mute', 'plain')}</div><div class="row"><p><b>Titreşim</b><small>Satışta ve kutlamada kısa titreşim</small></p>${button(still() ? 'Kapalı' : 'Açık', 'still', 'plain')}</div><div class="row"><p><b>Hesabı sıfırla</b><small>${state.isSure ? 'Paran, malların ve kasaban gider. Geri alınamaz.' : 'Şimdiki ilerlemen silinir'}</small></p>${button(state.isSure ? 'Evet, sil' : 'Sıfırla', 'restart', 'plain')}</div>` },
};
