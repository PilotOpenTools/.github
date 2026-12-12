// Снимок HTML в PNG (Chromium из Playwright). Запуск: node shot.js <html> <png> <ширина>
const { chromium } = require('playwright');
(async () => {
  const [html, png, width] = process.argv.slice(2);
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: parseInt(width, 10), height: 400 }, deviceScaleFactor: 2 });
  await page.goto('file://' + html);
  await page.screenshot({ path: png, fullPage: true });
  await browser.close();
})();
