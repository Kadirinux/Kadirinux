// Dört sekmenin alt paneli. Yalnızca eldeki veriden HTML üretir; oyunu değiştirmez.
import { amount, coins, esc, money } from './kit.js';

export const TABS = [
  ['shop', 'Dükkân', 'M4 11h16v10H4zM3 3h18l1.5 6a3 3 0 0 1-5.5 1 3 3 0 0 1-5 0 3 3 0 0 1-5 0A3 3 0 0 1 1.5 9z'],
  ['market', 'Pazar', 'M12 2a7 7 0 0 1 7 7c0 5-7 13-7 13S5 14 5 9a7 7 0 0 1 7-7zm0 4a3 3 0 1 0 0 6 3 3 0 0 0 0-6z'],
  ['storage', 'Depo', 'M2 9 12 2l10 7v13h-3V11H5v11H2zM7 13h10v3H7zm0 5h10v4H7z'],
  ['season', 'Sezon', 'M7 2h10v3h4v3a5 5 0 0 1-5 5 5 5 0 0 1-3 2v3h4v4H7v-4h4v-3a5 5 0 0 1-3-2 5 5 0 0 1-5-5V5h4z'],
];
const MAX_TRADERS = 10;

export const face = name => { const hue = [...name].reduce((sum, c) => sum * 31 + c.charCodeAt(0) | 0, 7), tone = Math.abs(hue) % 6; return `<i class="face f${tone}">${esc(name[0])}</i>`; };
export const button = (label, action, tone = '', extra = '') => `<button class="btn ${tone}" data-do="${action}" ${extra}>${label}</button>`;
const id = value => `data-id="${esc(value)}"`;
const heading = (text, note = '') => `<h3>${text}${note ? `<small>${note}</small>` : ''}</h3>`;
export const row = (picture, title, note, actions, extra = '') => `<div class="row ${extra}">${picture}<p><b>${title}</b><small>${note}</small></p>${actions}</div>`;

export function shopPanel(now, find, pic) {
  const mine = now.listings.filter(l => l.mine), asked = now.offers.filter(o => !o.mine), given = now.offers.filter(o => o.mine), orders = now.orders;
  const step = asked.length ? null : now.inventory.length && mine.length < 3 ? ['Depondaki malı tezgâha koy', 'Depoya git', 'storage'] : !mine.length ? ['Depon boş. Pazardan ucuza mal al', 'Pazara git', 'market'] : null;
  return `<div class="lead"><span>Toplam varlığın</span><b>${coins(now.assets)}</b></div>
    ${step ? `<div class="step"><p>${step[0]}</p>${button(step[1], 'tab', 'main', `data-tab="${step[2]}"`)}</div>` : ''}
    ${asked.length ? heading('Gelen teklifler') + asked.map(o => { const list = now.listings.find(l => l.id === o.listing), gap = list ? Math.round((1 - o.price / list.price) * 100) : 0; return `<div class="deal">${row(face(o.buyer), `${esc(o.buyer)}, ${o.quantity} ${esc(find(o.product)?.name)}`, gap > 0 ? `Tanesi ${amount(o.price)}, etiketten %${gap} az` : `Tanesi ${amount(o.price)}`, `<strong>${coins(o.total)}</strong>`)}<div class="pair">${button('Geri çevir', 'reject', 'plain', id(o.id))}${button('Anlaştık', 'accept', 'main', id(o.id))}</div></div>`; }).join('') : ''}
    ${heading('Tezgâhın', mine.length ? '' : 'Şu an boş')}
    ${mine.map(l => { const talk = now.comments.filter(c => c.listing === l.id).length; return row(pic(l.product), `${l.quantity} ${esc(find(l.product)?.name)}`, `Tanesi ${money(l.price)}`, `${button(`${talk || ''} Yorum`, 'talk', 'plain slim', id(l.id))}${button('Geri çek', 'cancel', 'plain slim', id(l.id))}`); }).join('')}
    ${given.length ? heading('Verdiğin teklifler') + given.map(o => row(pic(o.product), `${o.quantity} ${esc(find(o.product)?.name)}`, `${esc(o.seller)} düşünüyor, ${money(o.total)}`, button('Vazgeç', 'withdraw', 'plain slim', id(o.id)))).join('') : ''}
    ${heading('Bugünün siparişleri', 'Pazardan iyi öder')}
    ${orders.map(o => { const have = find(o.product)?.owned ?? 0; return row(pic(o.product), `${o.quantity} ${esc(find(o.product)?.name)}`, o.done ? 'Teslim edildi' : `Deponda ${have} var`, o.done ? '<span class="done">Tamam</span>' : button(coins(o.reward), 'order', 'main slim', id(o.id) + (have < o.quantity ? ' disabled' : ''))); }).join('')}`;
}

export function storagePanel(now, find, pic) {
  const ready = now.balance >= now.brandNeed;
  return `<div class="lead"><span>Depondaki mallar</span><b>${coins(now.storageValue)}</b></div>
    ${now.inventory.length ? '' : `<div class="step"><p>Depon boş. İlk malını pazardan al.</p>${button('Pazara git', 'tab', 'main', 'data-tab="market"')}</div>`}
    ${now.inventory.map((item, k) => { const p = find(item.id), gain = p.price - item.cost, note = item.cost ? `Alışın ${amount(item.cost)}, piyasa <span class="${gain >= 0 ? 'good' : 'bad'}">${amount(p.price)}</span>` : `Piyasa ${amount(p.price)}`; return row(pic(p.id), `${item.quantity} ${esc(p.name)}`, note, button('Sat', 'sell', 'main', `${id(p.id)}${k ? '' : ' data-t="tutorial-sell"'}`)); }).join('')}
    ${heading('Marka atölyesi')}
    ${ready ? `<div class="step"><p>Kendi markanı kurabilirsin. Mühür ${money(now.brandCost)}.</p>${button('Marka kur', 'brand', 'main')}</div>` : `<div class="save"><p>Kendi markan için biriktir</p><i class="bar"><u style="width:${Math.min(100, now.balance / now.brandNeed * 100)}%"></u></i><small>${amount(now.balance)} / ${money(now.brandNeed)}</small></div>`}`;
}

export function seasonPanel(now, find, pic) {
  const place = now.traders.findIndex(t => t.me), above = now.traders[place - 1], me = now.traders[place], list = now.traders.slice(0, MAX_TRADERS);
  return `<div class="lead"><span>${now.season}. sezon, ${now.day}. gün</span><b>${place + 1}. sıradasın</b></div>
    <i class="bar"><u style="width:${now.progress * 100}%"></u></i>
    <p class="gap">${!above ? 'Çarşının en zengini sensin!' : above.assets === me.assets ? `${esc(above.name)} ile başa başsın.` : `${esc(above.name)} senden ${money(above.assets - me.assets)} önde.`} Sezonun bitmesine ${now.countdown} var.</p>
    ${heading('En zengin tüccarlar', `${now.followers} takipçin var`)}
    ${list.map((t, k) => row(`<em class="no">${k + 1}</em>${face(t.name)}`, t.me ? 'Sen' : esc(t.name), `${money(t.assets)}${t.follower ? ', seni takip ediyor' : ''}`, t.me ? '' : button(t.followed ? 'Takipte' : 'Takip et', 'follow', t.followed ? 'plain slim' : 'slim', id(t.id)), t.me ? 'me' : '')).join('')}
    ${heading('Koleksiyon vitrini', now.showcase ? 'Satışta' : 'Sezonun son günlerinde açılır')}
    <div class="case">${now.products.filter(p => p.kind === 'Collection').map(p => `<div>${pic(p.id)}<b>${esc(p.name)}</b>${p.owned ? '<span class="done">Senin</span>' : p.sourceLeft >= 0 ? button(coins(p.sourcePrice), 'restock1', 'main slim', id(p.id) + (p.sourcePrice > now.balance ? ' disabled' : '')) : `<small>${amount(p.price)}</small>`}</div>`).join('')}</div>`;
}
