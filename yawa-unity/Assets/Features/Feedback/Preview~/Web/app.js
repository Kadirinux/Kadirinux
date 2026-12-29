import { createRenderer } from './renderer.js';

const $ = id => document.getElementById(id);
const esc = text => String(text).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
const TABS = [['shop', 'Dükkân'], ['market', 'Pazar'], ['storage', 'Depo'], ['season', 'Sezon']];
const DEMOS = [['Sold', 'Kârlı satış'], ['Follower', 'Takipçi geldi'], ['BrandCreated', 'Marka kur', 'rare'], ['SmallLoss', 'Küçük zarar', 'bad'], ['BigLoss', 'Büyük zarar', 'bad'],
  ['Tax', 'Vergi', 'bad'], ['Royalty', 'Telif'], ['Aid', 'Komşu yardımı'], ['SeasonEnded', 'Sezon sonu', 'rare']];
// Titreşim karşılıkları tarayıcı içindir; oyunda Android'in hazır efektleri kullanılır.
const BUZZ = { Tick: 8, Confirm: 16, Heavy: 45, Reject: [18, 40, 18] };

/** Çalışma ortamı tek dosyada sıkıştırılmış gelir: [4 bayt başlık boyu][başlık JSON][dosyalar]. */
async function loadRuntime(onProgress) {
  const response = await fetch('runtime.json');
  if (!response.ok) throw new Error('runtime ' + response.status);
  const rows = await response.json();
  onProgress(60);
  const packed = Uint8Array.from(atob(rows.map(row => row.part).join('')), c => c.charCodeAt(0));
  const bytes = new Uint8Array(await new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer());
  if (bytes.length !== rows[0].size) throw new Error('runtime eksik indi');
  const headerSize = new DataView(bytes.buffer).getUint32(0, true);
  const header = JSON.parse(new TextDecoder().decode(bytes.subarray(4, 4 + headerSize)));
  onProgress(80);
  return Object.fromEntries(header.map(([name, offset, length]) => [name, bytes.subarray(4 + headerSize + offset, 4 + headerSize + offset + length)]));
}

async function boot() {
  const files = await loadRuntime(value => { $('pct').textContent = value; });
  const { dotnet } = await import('./dotnet.js');
  const runtime = await dotnet.withResourceLoader((type, name, uri) => {
    if (type === 'dotnetjs') return new URL('./' + name, import.meta.url).href;
    const bytes = files[name];
    if (!bytes) return uri;
    const mime = name.endsWith('.wasm') ? 'application/wasm' : name.endsWith('.json') ? 'application/json' : 'application/octet-stream';
    return Promise.resolve(new Response(bytes, { headers: { 'Content-Type': mime } }));
  }).create();
  return (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Game;
}

function run(game) {
  const icons = {}, seen = {};
  let now, tab = 'shop', sheet = null, held = false, stale = false, playing = false, audio, sounds;
  const icon = (key, big) => `<svg class="icon${big ? ' big' : ''}" viewBox="0 0 100 100">${icons[key] ??= game.Icon(key)}</svg>`;
  const amount = value => value.toLocaleString('tr-TR', { maximumFractionDigits: 2 });
  const money = value => `${amount(value)} Yawa`;
  const product = id => now.products.find(item => item.id === id);
  const lip = (label, tone, data, small, off) => `<button class="lip ${tone}${small ? ' small' : ''}" ${data}${off ? ' disabled' : ''}><span>${label}</span></button>`;
  const change = item => `<small class="${['down', 'flat', 'up'][item.trend + 1]}">${item.change}</small>`;

  // ------------------------------------------------------------ sayaçlar

  const counters = {};
  /** Oyundaki CountingLabel ile aynı süre ve eğri. */
  function count(id, value, format, delay = 0) {
    const element = $(id), state = counters[id] ??= { shown: value, target: value };
    if (state.target !== value) Object.assign(state, { from: state.shown, target: value, start: performance.now() + delay });
    state.format = format;
    if (element) element.textContent = format(state.shown);
  }
  function stepCounters(time) {
    for (const [id, state] of Object.entries(counters)) {
      if (state.shown === state.target) continue;
      const t = calm ? 1 : Math.min(1, Math.max(0, (time - state.start) / 400)), whole = Number.isInteger(state.target);
      const value = state.from + (state.target - state.from) * (1 - (1 - t) ** 3);
      state.shown = t >= 1 ? state.target : whole ? Math.round(value) : Math.round(value * 100) / 100;
      if ($(id)) $(id).textContent = state.format(state.shown);
    }
  }

  // ------------------------------------------------------------ ekranlar

  const screens = {
    shop: () => {
      const news = product(now.newsProduct), effect = [`${news?.name} fiyatı düşebilir`, 'Fiyatları etkilemez', `${news?.name} fiyatı artabilir`][now.newsTrend + 1];
      return `<h2>Merhaba, Tüccar</h2><div class="card sign"><small>Toplam varlığın</small><b class="amount" id="assets"></b><small>Kesen, depon ve tezgâhındaki mallar</small></div>
      <h3>Şimdi ne yapmalı?</h3><div class="card">${now.inventory.length ? `<b>Depondaki bir ürünü tezgâha koy.</b>${lip('Depoya git', 'green', 'data-go="storage"')}` : `<b>Depon boş. Pazardan ucuz bir ürün kap.</b>${lip('Pazara git', 'green', 'data-go="market"')}`}</div>
      <h3>Bugünün siparişleri</h3>${now.orders.map(order => { const item = product(order.product); return `<div class="card row">${icon(item.icon)}<div class="col"><b>${order.quantity} ${esc(item.name)}</b><small>Ödül ${order.reward}. Deponda ${item.owned} var.</small></div>${order.done ? '<span class="badge">TESLİM</span>' : lip('Teslim et', 'green', `data-act="order" data-id="${esc(order.id)}"`, true, item.owned < order.quantity)}</div>`; }).join('')}
      <h3>Günün haberi</h3>${now.news ? `<div class="card row">${news ? icon(news.icon) : ''}<div class="col"><b>${esc(now.news)}</b><small>${esc(effect)}</small></div></div>` : '<p class="empty">Pazar bugün sakin.</p>'}`;
    },
    market: () => `<h2>Pazar</h2>${now.products.map(item => {
      const before = seen[item.id] ?? item.price, flash = before < item.price ? ' rise' : before > item.price ? ' fall' : '';
      seen[item.id] = item.price;
      return `<div class="card row" data-open="${item.id}">${icon(item.icon)}<div class="col"><b>${esc(item.name)}</b><small>${now.listings.filter(listing => listing.product === item.id).length} ilan</small></div><div class="right"><b class="price${flash}">${money(item.price)}</b>${change(item)}</div></div>`;
    }).join('')}`,
    storage: () => `<h2>Depo</h2><small>Ürünlerin değeri ${now.storageValue}</small><br>${now.inventory.length ? now.inventory.map(item => { const goods = product(item.id); return `<div class="card row">${icon(goods.icon)}<div class="col"><b>${esc(goods.name)}</b><small>${item.quantity} tane, alış ${item.cost}</small></div>${lip('Sat', 'gold', `data-sell="${item.id}"`, true)}</div>`; }).join('') : '<p class="empty">Depon boş. İlk ürününü pazardan al.</p>'}`,
    season: () => `<h2>Sezon</h2><div class="card"><small>Kalan süre:</small><b class="amount">${now.countdown}</b><div class="bar"><i style="width:${now.season * 100}%"></i></div></div>
      <h3>En zengin tüccarlar</h3>${now.traders.map((trader, index) => `<div class="card row${trader.me ? ' mine' : ''}"><div class="col"><b>${index + 1}. ${esc(trader.name)}</b><small>${trader.assets}${trader.follower ? ', seni takip ediyor' : ''}</small></div>${trader.me ? '<span class="badge">SEN</span>' : lip(trader.followed ? 'Takipte' : 'Takip et', trader.followed ? 'plain' : 'gold', `data-act="follow" data-id="${esc(trader.id)}"`, true)}</div>`).join('')}`,
  };

  const stepper = max => `<div class="step">${lip('−', 'plain', 'data-step="-1"', true)}<output>${sheet.quantity}</output>${lip('+', 'plain', 'data-step="1"', true)}${lip('Hepsi', 'plain', `data-step="${max}"`, true)}</div>`;
  function chart(history) {
    const prices = history.split(' ').map(Number), values = prices.length > 1 ? prices : [prices[0], prices[0]], low = Math.min(...values), high = Math.max(...values), span = high - low || 1;
    const points = values.map((value, index) => `${8 + index / Math.max(1, values.length - 1) * 304},${94 - (high === low ? 0.5 : (value - low) / span) * 78}`).join(' ');
    return `<svg class="chart" viewBox="0 0 320 110" preserveAspectRatio="none"><polyline points="${points}" fill="none" stroke="#2F6FDE" stroke-width="4" stroke-linejoin="round" stroke-linecap="round" vector-effect="non-scaling-stroke"/></svg>`;
  }
  function drawSheet() {
    const item = product(sheet.id);
    if (sheet.kind === 'sell') {
      if (!sheet.drawn) {
        const cost = now.inventory.find(entry => entry.id === item.id)?.cost;
        $('sheetBody').innerHTML = `<div class="row">${icon(item.icon)}<h2>${esc(item.name)} sat</h2></div><small>Piyasa ${money(item.price)}, alışın ${cost} Yawa</small><div id="pick">${stepper(item.owned)}</div>
          <label for="price">Tane fiyatı (Yawa)</label><input id="price" inputmode="decimal" maxlength="14" value="${item.suggested}"><b id="profit"></b><small id="outlook"></small>${lip('Tezgâha koy', 'green', `data-act="list" data-id="${item.id}"`)}`;
        sheet.drawn = true;
      }
      sheet.max = item.owned;
      $('pick').innerHTML = stepper(item.owned);
      const [profit, outlook] = game.Quote(item.id, sheet.quantity, $('price').value).split('|');
      $('profit').textContent = profit.slice(1); $('profit').className = profit[0] === '-' ? 'down' : ''; $('outlook').textContent = outlook;
      return;
    }
    const left = item.supplyLeft, listings = now.listings.filter(listing => listing.product === item.id);
    sheet.max = Math.max(1, left); sheet.quantity = Math.min(sheet.quantity, sheet.max);
    $('sheetBody').innerHTML = `<div class="row">${icon(item.icon, true)}<div class="col"><h2>${esc(item.name)}</h2><b>${money(item.price)}</b>${change(item)}</div></div>${chart(item.history)}<small>Deponda ${item.owned} tane var.</small>
      ${left < 0 ? '' : `<h3>Toptancıdan al</h3><small>${left ? `Tanesi ${money(item.supplyPrice)}. Bugün ${left} tane alabilirsin.` : 'Bugünkü hakkın bitti. Yarın yine gel.'}</small>${stepper(left)}${lip(`${sheet.quantity} tane al: ${money(sheet.quantity * item.supplyPrice)}`, 'green', `data-act="restock" data-id="${item.id}"`, false, !left)}`}
      <h3>Tezgâhtaki ilanlar</h3>${listings.map(listing => `<div class="card row${listing.mine ? ' mine' : ''}"><div class="col"><b>${listing.price}</b><small>${esc(listing.seller)}, ${listing.quantity} tane</small></div>${listing.mine ? lip('Geri çek', 'plain', `data-act="cancel" data-id="${esc(listing.id)}"`, true) : lip('1 tane al', 'green', `data-act="buy" data-id="${esc(listing.id)}"`, true)}</div>`).join('') || '<p class="empty">Şu an satan yok.</p>'}`;
  }

  function refresh() {
    stale = false;
    const before = now;
    now = JSON.parse(game.Snapshot());
    count('balance', now.balance, amount, before && now.balance > before.balance ? 420 : 0);
    count('followers', now.followers, value => `${value} takipçi`, 2450);
    $('day').textContent = `${now.day}. gün`;
    $('screen').innerHTML = screens[tab]();
    count('assets', now.assets, money);
    if (sheet) drawSheet();
  }
  function go(next) {
    closeSheet(); tab = next; refresh(); $('screen').scrollTop = 0;
    $('screen').classList.remove('enter'); void $('screen').offsetWidth; $('screen').classList.add('enter');
    $('tabs').innerHTML = TABS.map(([id, label]) => `<button data-tab="${id}"${id === tab ? ' aria-current="page"' : ''}>${label}</button>`).join('');
  }
  function openSheet(kind, id) { sheet = { kind, id, quantity: 1 }; drawSheet(); $('sheet').classList.add('open'); $('sheet').querySelector('.panel').scrollTop = 0; }
  function closeSheet() { sheet = null; $('sheet').classList.remove('open'); }

  // ------------------------------------------------------------ bildirim

  const waiting = [];
  let toastUntil = 0;
  function toast(message) {
    $('toast').textContent = message.slice(1);
    $('toast').className = message[0] === '-' ? 'show bad' : 'show';
    toastUntil = performance.now() + 2400;
  }

  // ------------------------------------------------------------ dokunma

  const center = element => { const box = element.getBoundingClientRect(), root = $('game').getBoundingClientRect(); return [box.left + box.width / 2 - root.left - $('game').clientLeft, box.top + box.height / 2 - root.top - $('game').clientTop]; };
  function measure() {
    const [shop, , storage] = $('tabs').children;
    if (shop) game.SetPlaces([$('game').clientWidth, $('game').clientHeight, ...center($('purse')), ...center($('followers')), ...center(shop), ...center(storage)]);
  }
  let origin = null;
  $('game').addEventListener('pointerdown', event => {
    held = true;
    if (!playing) return;
    const button = event.target.closest('button:not(:disabled)');
    if (!button) return game.SkipCeremony();
    measure();
    let picture = null;
    for (let box = button.parentElement; box && !picture && box !== $('game'); box = box.parentElement) picture = box.querySelector('.icon');
    if (origin) origin.style.cssText = '';
    origin = button;
    game.Press([...center(button), ...center(picture ?? button)], 'tab' in button.dataset);
  });
  for (const name of ['pointerup', 'pointercancel']) addEventListener(name, () => { setTimeout(() => { held = false; }, 40); });
  $('game').addEventListener('click', event => {
    if (!playing) return;
    const button = event.target.closest('button,[data-open],[data-close]');
    if (!button || button.disabled) return;
    const data = button.dataset;
    if (data.tab) go(data.tab);
    else if (data.go) go(data.go);
    else if ('close' in data) closeSheet();
    else if (data.open) openSheet('product', data.open);
    else if (data.sell) openSheet('sell', data.sell);
    else if (data.step) { sheet.quantity = Math.min(sheet.max, Math.max(1, sheet.quantity + Number(data.step))); drawSheet(); }
    else if (data.act) {
      const result = game.Act(data.act, data.id, sheet?.quantity ?? 1, $('price')?.value ?? '');
      if (result[0] === '+') { if (data.act === 'restock' || data.act === 'list') closeSheet(); refresh(); }
      toast(result);
    }
  });
  $('sheetBody').addEventListener('input', () => drawSheet());
  $('hero').addEventListener('click', () => game.CompanionTap());
  $('bubble').addEventListener('click', () => game.CompanionTap());
  $('demos').innerHTML = DEMOS.map(([id, label, tone = '']) => `<button class="${tone}" data-demo="${id}" disabled>${label}</button>`).join('');
  $('demos').addEventListener('click', event => {
    const demo = event.target.closest('button')?.dataset.demo;
    if (!demo) return;
    closeSheet(); measure(); game.SkipCeremony(); game.Demo(demo);
  });

  // ------------------------------------------------------------ ses

  function startAudio() {
    try {
      audio = new (window.AudioContext || window.webkitAudioContext)();
      sounds = Array.from({ length: game.SoundCount() }, (_, index) => {
        const bytes = game.Sound(index), samples = new Float32Array(bytes.slice().buffer), buffer = audio.createBuffer(1, samples.length, 44100);
        buffer.copyToChannel(samples, 0);
        return buffer;
      });
      audio.resume();
    } catch (error) { console.warn('Ses açılamadı', error); }
  }
  function playBeats() {
    const beats = game.TakeBeats();
    if (!beats) return;
    for (const beat of beats.split('|')) {
      const [kind, name, pitch] = beat.split(':');
      if (kind === 'h') { try { navigator.vibrate?.(BUZZ[name]); } catch { /* Çerçeve titreşime izin vermeyebilir. */ } continue; }
      if (!sounds) continue;
      const source = audio.createBufferSource();
      source.buffer = sounds[name]; source.playbackRate.value = Number(pitch);
      source.connect(audio.destination); source.start();
    }
  }

  // ------------------------------------------------------------ çizim

  const canvas = $('gl'), renderer = createRenderer(canvas);
  let ratio = 1;
  const resize = () => { ratio = Math.min(devicePixelRatio || 1, 2.5); canvas.width = Math.round($('game').clientWidth * ratio); canvas.height = Math.round($('game').clientHeight * ratio); };
  const resizer = new ResizeObserver(resize); resizer.observe($('game')); resize();
  const paint = (total, x, y, scale, floor) => total && renderer.draw(game.Vertices().slice(), game.Indices().slice(), total, x * ratio, y * ratio, scale * ratio, floor && Math.round(floor * ratio));

  let line = '', letters = -1;
  /** CompanionView.cs ile aynı ölçüler: konuşurken 0,44, dinlenirken 0,29 ölçek. */
  function drawCompanion() {
    const [visible, focus, has, open, scale, shown, half, tall, mouthX, mouthY, lift] = game.CompanionState();
    const show = visible && !sheet, floor = $('game').clientHeight - $('tabs').offsetHeight, smooth = focus * focus * (3 - 2 * focus), body = 0.29 + 0.15 * smooth;
    $('hero').hidden = !show; $('bubble').hidden = !show || !has;
    if (!show) return;
    paint(game.DrawCompanion(1 / (body * ratio)), 68, floor - 14, body, floor);
    if (!has) return;
    const text = game.CompanionText();
    if (text !== line) { line = text; letters = -1; $('who').textContent = game.CompanionName(); }
    if (shown !== letters) {
      letters = shown;
      const rest = document.createElement('i'); rest.textContent = text.slice(shown);
      $('line').replaceChildren(text.slice(0, shown), rest);
    }
    const width = $('line').offsetWidth, height = $('line').offsetHeight, top = floor - 14 - (tall + lift) * 0.44 - 19 - height;
    const tipX = 68 + (half * 0.98 + mouthX * 0.3) * 0.44 + 14 - 16, tipY = height + 19 + (tall + mouthY) * 0.22, x = 16 + tipX * (1 - scale), y = top + tipY * (1 - scale);
    paint(game.DrawBubble(width, height, tipX, tipY, $('who').offsetWidth, 1 / ratio), x, y, scale);
    $('bubble').style.transform = `translate(${x}px,${y}px) scale(${scale})`;
    $('bubble').style.opacity = Math.min(1, open * 2.5);
  }
  function drawEffects() {
    paint(game.DrawEffects(1 / ratio), 0, 0, 1);
    const texts = game.EffectTexts(), rows = texts ? texts.split('\n') : [], layer = $('fx');
    while (layer.children.length < rows.length) layer.append(document.createElement('span'));
    [...layer.children].forEach((span, index) => {
      span.hidden = index >= rows.length;
      if (span.hidden) return;
      const [x, y, size, tone, opacity, scale, degrees, text] = rows[index].split('\t');
      span.textContent = text; span.className = tone;
      span.style.cssText = `font-size:${size}px;opacity:${opacity};transform:translate(${x}px,${y}px) rotate(${degrees}deg) scale(${scale}) translate(-50%,-50%)`;
    });
    const poses = game.Poses(), targets = [origin, $('purse'), $('followers'), $('tabs').children[0], $('tabs').children[2], $('screen')];
    targets.forEach((element, index) => {
      if (!element) return;
      const [x, y, sx, sy] = poses.slice(index * 4, index * 4 + 4), rest = !x && !y && sx === 1 && sy === 1;
      element.style.transform = rest ? '' : `translate(${x}px,${y}px) scale(${sx},${sy})`;
    });
  }

  let last = performance.now();
  function frame(time) {
    const elapsed = Math.min((time - last) / 1000, 0.1); last = time;
    if (game.Update(elapsed, !!sheet)) stale = true;
    if (stale && !held && document.activeElement?.id !== 'price') refresh();
    for (let notice; (notice = game.TakeNotice());) if (waiting.length < 3) waiting.push(notice);
    if (time > toastUntil) { $('toast').classList.remove('show'); if (waiting.length) toast(waiting.shift()); }
    playBeats(); stepCounters(time);
    renderer.clear(); drawCompanion(); drawEffects();
    requestAnimationFrame(frame);
  }

  $('pair').innerHTML = icon('elma', true) + icon('altin_tac', true);
  $('start').disabled = false; $('start').firstChild.textContent = 'Dükkânı aç';
  $('start').addEventListener('click', () => {
    startAudio();
    game.Start(Date.now() % 1e9, calm);
    $('welcome').remove(); $('top').hidden = $('tabs').hidden = false; playing = true;
    go('shop'); measure();
    for (const button of $('demos').children) button.disabled = false;
    last = performance.now(); requestAnimationFrame(frame);
  });
}

boot().then(run).catch(error => {
  console.error(error);
  $('start').firstChild.textContent = 'Önizleme bu tarayıcıda açılamadı';
});
