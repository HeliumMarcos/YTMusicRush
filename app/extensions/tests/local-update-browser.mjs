import { chromium } from 'playwright';
import { cp, mkdtemp, mkdir, readFile, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import assert from 'node:assert/strict';

const root = fileURLToPath(new URL('../../../', import.meta.url));
const output = process.env.YTMUSICRUSH_UPDATE_BROWSER_OUTPUT ?? path.join(root, 'work/chrome-local-update');
await mkdir(output, { recursive: true });
const run = await mkdtemp(path.join(output, 'case-'));
const extension = path.join(run, 'extension');
await cp(process.env.YTMUSICRUSH_EXTENSION_DIR ?? path.join(root, 'app/extensions/chrome'), extension, { recursive: true });
const manifest = JSON.parse(await readFile(path.join(extension, 'manifest.json'), 'utf8'));
const id = 'fdjdjedbnfebocdbjfkpildhcmcobmjc';
const writeManifest = async version => { manifest.version = version; await writeFile(path.join(extension, 'manifest.json'), JSON.stringify(manifest)); };
const commitVersion = version => writeFile(path.join(extension, 'update-state.json'), JSON.stringify({ schema: 1, extensionId: id, version }));
await writeManifest('90.0.1'); await commitVersion('90.0.1');
const context = await chromium.launchPersistentContext(path.join(run, 'profile'), { channel: 'chromium', headless: true, args: [`--disable-extensions-except=${extension}`, `--load-extension=${extension}`] });
try {
  const settings = await context.newPage(); await settings.goto('chrome://extensions/');
  const developer = settings.locator('#devMode'); if (await developer.getAttribute('aria-pressed') !== 'true' && !await developer.evaluate(element => element.checked)) await developer.click();
  await settings.close();
  let [worker] = context.serviceWorkers(); worker ??= await context.waitForEvent('serviceworker');
  await worker.evaluate(() => {
    globalThis.testAlarms = 0; globalThis.nativeRequests = [];
    chrome.alarms.onAlarm.addListener(() => globalThis.testAlarms++);
    chrome.runtime.sendNativeMessage = (_host, request, callback) => { nativeRequests.push(request); globalThis.finishNative = () => callback({ ok: true, message: 'Música adicionada à fila do YTMusicRush.' }); };
  });
  const page = await context.newPage();
  await page.route('https://www.youtube.com/**', route => route.fulfill({ contentType: 'text/html', body: '<!doctype html><html><body><ytd-watch-flexy><div id="primary-inner"><div id="player" style="height:400px"></div></div></ytd-watch-flexy></body></html>' }));
  await page.goto('https://www.youtube.com/watch?v=jNQXAC9IVRw');
  await page.evaluate(() => { window.documentIdentity = 'same-page'; });
  const button = page.getByRole('button', { name: 'Baixar MP3 com YTMusicRush' }); await button.waitFor();
  await button.click();
  await page.waitForFunction(() => document.querySelector('#ytmusicrush-controls')?.shadowRoot.querySelector('#download').disabled);
  async function fireAndObserve() {
    const count = await worker.evaluate(() => testAlarms);
    await worker.evaluate(async () => { await chrome.alarms.clear('ytmusicrush-local-update'); await chrome.alarms.create('ytmusicrush-local-update', { when: Date.now() + 200 }); });
    for (let i = 0; i < 100 && await worker.evaluate(() => testAlarms) === count; i++) await new Promise(resolve => setTimeout(resolve, 20));
    assert.ok(await worker.evaluate(() => testAlarms) > count, 'O alarme real deve disparar.');
    assert.equal(await worker.evaluate(() => chrome.runtime.getManifest().version), '90.0.1');
  }
  await writeManifest('90.0.2');
  await fireAndObserve(); // The old commit marker cannot activate half of an update.
  await commitVersion('90.0.2');
  await fireAndObserve(); // A complete update must still wait for the pending request.
  await worker.evaluate(() => finishNative());
  await page.waitForFunction(() => document.querySelector('#ytmusicrush-controls')?.shadowRoot.querySelector('#status').textContent.includes('adicionada à fila'));
  const nextWorker = context.waitForEvent('serviceworker', { predicate: candidate => candidate !== worker, timeout: 15000 });
  await worker.evaluate(async () => { await chrome.alarms.clear('ytmusicrush-local-update'); await chrome.alarms.create('ytmusicrush-local-update', { when: Date.now() + 200 }); });
  worker = await nextWorker;
  assert.equal(await worker.evaluate(() => chrome.runtime.getManifest().version), '90.0.2');
  await page.waitForFunction(() => document.querySelector('#ytmusicrush-controls')?.dataset.extensionVersion === '90.0.2');
  assert.equal(await page.evaluate(() => window.documentIdentity), 'same-page');
  assert.equal(await page.locator('#ytmusicrush-controls').count(), 1);
  await worker.evaluate(() => {
    globalThis.nativeRequests = [];
    chrome.runtime.sendNativeMessage = (_host, request, callback) => { nativeRequests.push(request); callback({ ok: true, message: 'Música adicionada à fila do YTMusicRush.' }); };
  });
  const tabId = await worker.evaluate(async () => (await chrome.tabs.query({ url: 'https://www.youtube.com/*' }))[0].id);
  for (let i = 0; i < 2; i++) await worker.evaluate(tabId => chrome.scripting.executeScript({ target: { tabId }, files: ['content.js'] }), tabId);
  await button.waitFor();
  assert.equal(await page.locator('#ytmusicrush-controls').count(), 1);
  await button.click();
  await page.waitForFunction(() => document.querySelector('#ytmusicrush-controls')?.shadowRoot.querySelector('#status').textContent.includes('adicionada à fila'));
  assert.deepEqual(await worker.evaluate(() => nativeRequests.map(request => request.url)), ['https://www.youtube.com/watch?v=jNQXAC9IVRw']);
  await page.screenshot({ path: path.join(output, 'updated-existing-tab.png') });
  const result = { extensionId: id, from: '90.0.1', to: '90.0.2', developerMode: true, realAlarm: true, uncommittedFilesDeferred: true, pendingRequestDeferred: true, runtimeReload: true, existingTabReinjected: true, pageNotReloaded: true, duplicateButtonPrevented: true, postUpdateRequestDeliveredOnce: true, personalProfileChanged: false, installerExecuted: false };
  await writeFile(path.join(output, 'result.json'), JSON.stringify(result, null, 2)); console.log(JSON.stringify(result));
} finally { await context.close(); }
