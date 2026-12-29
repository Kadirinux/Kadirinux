// .bin karelerini PNG'ye çevirir: NODE_PATH=$(npm root -g) node render.cjs <klasör> [ölçek]
const { chromium } = require('playwright');
const { readFileSync, readdirSync } = require('node:fs');
const { join } = require('node:path');

(async () => {
  const [, , folder, scaleText] = process.argv, scale = Number(scaleText || 2);
  const renderer = readFileSync(join(__dirname, '../../../Companions/Preview~/Web/renderer.js'), 'utf8').replace('export function', 'window.createRenderer = function');
  const browser = await chromium.launch(), page = await browser.newPage();
  await page.setContent('<body style="margin:0;background:#fff"><canvas style="display:block"></canvas>');
  await page.addScriptTag({ content: renderer });
  for (const name of readdirSync(folder).filter((file) => file.endsWith('.bin'))) {
    const size = await page.evaluate(({ data, scale }) => {
      const bytes = Uint8Array.from(atob(data), (c) => c.charCodeAt(0)), view = new DataView(bytes.buffer);
      const width = view.getFloat32(0, true), height = view.getFloat32(4, true), old = document.querySelector('canvas'), canvas = document.createElement('canvas');
      old.replaceWith(canvas); canvas.style.display = 'block';
      canvas.width = width * scale; canvas.height = height * scale;
      const target = createRenderer(canvas); target.clear();
      let at = 12;
      for (let layer = 0; layer < view.getInt32(8, true); layer++) {
        const vertices = view.getInt32(at, true), indices = view.getInt32(at + 4, true); at += 8;
        const corners = bytes.slice(at, at + vertices * 24); at += vertices * 24;
        const order = bytes.slice(at, at + indices * 2); at += indices * 2;
        target.draw(corners, order, indices, 0, 0, scale);
      }
      return [canvas.width, canvas.height];
    }, { data: readFileSync(join(folder, name)).toString('base64'), scale });
    await page.setViewportSize({ width: Math.round(size[0]), height: Math.round(size[1]) });
    await page.locator('canvas').screenshot({ path: join(folder, name.replace('.bin', '.png')) });
  }
  await browser.close();
})();
