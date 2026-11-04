import { createRequire } from 'node:module';
import { readFile, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
const root = fileURLToPath(new URL('../', import.meta.url));
const { chromium } = createRequire(new URL('../../extensions/package.json', import.meta.url))('playwright');
const svg = await readFile(path.join(root, 'assets/icon.svg'), 'utf8');
const browser = await chromium.launch({ channel: "chromium" });
try {
  const page = await browser.newPage({ viewport: { width: 512, height: 512 } });
  await page.setContent(`<body style="margin:0;background:transparent">${svg}</body>`);
  const render = async size => {
    await page.setViewportSize({ width: size, height: size });
    await page.locator('svg').evaluate((element, size) => { element.setAttribute('width', size); element.setAttribute('height', size); }, String(size));
    return page.screenshot({ omitBackground: true });
  };
  await writeFile(path.join(root, 'assets/icon.png'), await render(512));
  await writeFile(fileURLToPath(new URL('../../extensions/chrome/icon.png', import.meta.url)), await render(128));
  const entries = [];
  for (const size of [256, 128, 64, 48, 32, 16]) entries.push({ size, data: await render(size) });
  const header = Buffer.alloc(6 + entries.length * 16); header.writeUInt16LE(1, 2); header.writeUInt16LE(entries.length, 4);
  let offset = header.length;
  entries.forEach(({ size, data }, i) => { const at = 6 + i * 16; header[at] = header[at + 1] = size === 256 ? 0 : size; header.writeUInt16LE(1, at + 4); header.writeUInt16LE(32, at + 6); header.writeUInt32LE(data.length, at + 8); header.writeUInt32LE(offset, at + 12); offset += data.length; });
  await writeFile(path.join(root, 'assets/icon.ico'), Buffer.concat([header, ...entries.map(entry => entry.data)]));
  console.log('Ícones gerados a partir de assets/icon.svg.');
} finally { await browser.close(); }
