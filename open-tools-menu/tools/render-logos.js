// Рисует logos/*.svg в PNG 192x192 с прозрачными углами (Chromium из Playwright). Запуск: node render-logos.js <каталог logos> <выходной каталог>
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');
(async () => {
  const [src, out] = process.argv.slice(2);
  fs.mkdirSync(out, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 192, height: 192 }, deviceScaleFactor: 1 });
  for (const file of fs.readdirSync(src).filter(f => f.endsWith('.svg'))) {
    const svg = fs.readFileSync(path.join(src, file), 'utf8');
    await page.setContent('<html><body style="margin:0;background:transparent"><img style="display:block" width="192" height="192" src="data:image/svg+xml;base64,' + Buffer.from(svg).toString('base64') + '"></body></html>');
    await page.waitForFunction(() => document.images[0].complete);
    await page.screenshot({ path: path.join(out, file.replace(/\.svg$/, '.png')), omitBackground: true, clip: { x: 0, y: 0, width: 192, height: 192 } });
  }
  await browser.close();
})();
