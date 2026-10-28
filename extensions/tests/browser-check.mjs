import { chromium } from "playwright";
import { fileURLToPath } from "node:url";
import path from "node:path";
import { mkdir, readFile, writeFile } from "node:fs/promises";
import assert from "node:assert/strict";

const root = fileURLToPath(new URL("../../", import.meta.url));
const extension = process.env.YTMUSICRUSH_EXTENSION_DIR ?? path.join(root, "extensions/chrome");
const output = process.env.YTMUSICRUSH_BROWSER_OUTPUT ?? path.join(root, "work/chrome-check");
await mkdir(output, { recursive: true });
const context = await chromium.launchPersistentContext(path.join(output, "profile"), {
  channel: "chromium", headless: true, viewport: { width: 1280, height: 900 },
  args: [`--disable-extensions-except=${extension}`, `--load-extension=${extension}`]
});
try {
  let [worker] = context.serviceWorkers(); worker ??= await context.waitForEvent("serviceworker");
  const id = worker.url().split("/")[2]; assert.equal(id, "fdjdjedbnfebocdbjfkpildhcmcobmjc");
  const page = await context.newPage();
  // A fixture isolates SPA behavior from YouTube's experiments and network.
  await page.route("https://www.youtube.com/**", route => route.fulfill({ contentType: "text/html; charset=utf-8", body: `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Verificação YTMusicRush</title></head><body style="background:#0f0f0f;color:#eee;font:16px Arial;max-width:960px;margin:30px auto"><h2>YouTube · Verificação da extensão</h2><ytd-watch-flexy><div style="height:420px;background:#181818;display:grid;place-items:center;border-radius:14px">Vídeo de teste</div><div id="below"><h1>Vídeo de teste · YTMusicRush</h1></div></ytd-watch-flexy></body></html>` }));
  await page.goto("https://www.youtube.com/watch?v=jNQXAC9IVRw");
  await page.evaluate(() => document.documentElement.setAttribute("dark", ""));
  const button = page.getByRole("button", { name: "Baixar MP3 com YTMusicRush" });
  await button.waitFor(); assert.equal(await page.locator("#ytmusicrush-controls").count(), 1);
  await page.evaluate(() => document.querySelector("#ytmusicrush-controls").shadowRoot.querySelector("button").click());
  assert.equal(await page.locator("#ytmusicrush-controls #status").textContent(), "");
  await page.screenshot({ path: path.join(output, "botao-no-youtube.png") });
  if (process.env.YTMUSICRUSH_CHECK_DOWNLOAD === "1") {
    await button.click();
    await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent.includes("fila"), null, { timeout: 40000 });
    const status = await page.locator("#ytmusicrush-controls #status").textContent();
    assert.match(status, /adicionada à fila|já está na fila/);
    await page.screenshot({ path: path.join(output, "pedido-enviado.png") });
  }
  await page.evaluate(() => { history.pushState(null, "", "/watch?v=BaW_jenozKc"); document.dispatchEvent(new Event("yt-navigate-finish")); });
  await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent === "");
  assert.equal(await page.locator("#ytmusicrush-controls").count(), 1);
  await page.evaluate(() => { document.querySelector("#below").remove(); const below = document.createElement("div"); below.id = "below"; document.querySelector("ytd-watch-flexy").append(below); });
  await button.waitFor(); assert.equal(await page.locator("#ytmusicrush-controls").count(), 1);
  await page.evaluate(() => { history.pushState(null, "", "/results?search_query=music"); document.dispatchEvent(new Event("yt-navigate-finish")); });
  await page.locator("#ytmusicrush-controls").waitFor({ state: "detached" });
  const help = await context.newPage(); await help.goto(`chrome-extension://${id}/options.html`);
  if (process.env.YTMUSICRUSH_CHECK_DOWNLOAD === "1") {
    await help.waitForFunction(() => document.querySelector("#status").textContent.includes("Aplicativo conectado"));
    assert.match(await help.locator("#folder").inputValue(), /ChromeExtension$/);
  }
  await help.screenshot({ path: path.join(output, "configurar-extensao.png"), fullPage: true });
  // Optional live check verifies placement against the current public YouTube DOM.
  if (process.env.YTMUSICRUSH_CHECK_LIVE === "1") {
    const live = await context.newPage();
    await live.route("**/*", route => /googlevideo\.com/.test(route.request().url()) ? route.abort() : route.continue());
    await live.goto("https://www.youtube.com/watch?v=jNQXAC9IVRw", { waitUntil: "domcontentloaded" });
    await live.getByRole("button", { name: "Baixar MP3 com YTMusicRush" }).waitFor({ timeout: 45000 });
    await live.locator("#ytmusicrush-controls").screenshot({ path: path.join(output, "youtube-real.png") });
  }
  await writeFile(path.join(output, "result.json"), JSON.stringify({ extensionId: id, button: true, untrustedClickIgnored: true, spaNavigation: true, reinsertion: true, nonVideoRemoved: true, nativeDownloadRequested: process.env.YTMUSICRUSH_CHECK_DOWNLOAD === "1", liveYouTube: process.env.YTMUSICRUSH_CHECK_LIVE === "1" }, null, 2));
  console.log(await readFile(path.join(output, "result.json"), "utf8"));
} finally { await context.close(); }
