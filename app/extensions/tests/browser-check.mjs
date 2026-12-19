import { chromium } from "playwright";
import { fileURLToPath } from "node:url";
import path from "node:path";
import { mkdir, readFile, writeFile } from "node:fs/promises";
import assert from "node:assert/strict";
import { downloadUrl } from "../chrome/youtube.js";

const root = fileURLToPath(new URL("../../../", import.meta.url));
const extension = process.env.YTMUSICRUSH_EXTENSION_DIR ?? path.join(root, "app/extensions/chrome");
const output = process.env.YTMUSICRUSH_BROWSER_OUTPUT ?? path.join(root, "work/chrome-check");
await mkdir(output, { recursive: true });
const context = await chromium.launchPersistentContext("", {
  channel: "chromium", headless: true, viewport: { width: 1280, height: 900 },
  args: [`--disable-extensions-except=${extension}`, `--load-extension=${extension}`]
});
try {
  let [worker] = context.serviceWorkers(); worker ??= await context.waitForEvent("serviceworker");
  const id = worker.url().split("/")[2]; assert.equal(id, "fdjdjedbnfebocdbjfkpildhcmcobmjc");
  if (process.env.YTMUSICRUSH_CHECK_NATIVE === "1") {
    const options = await context.newPage();
    await options.goto(`chrome-extension://${id}/options.html`);
    await options.waitForFunction(() => !document.querySelector('#check').disabled && document.querySelector('#diagnostic').value.length > 0);
    const diagnostic = await options.locator('#diagnostic').inputValue();
    assert.match(diagnostic, /Conexão: CONNECTED/, diagnostic);
    const version = JSON.parse(await readFile(path.join(extension, 'manifest.json'), 'utf8')).version;
    assert.ok(diagnostic.includes(`Aplicativo: ${version}\n`), diagnostic);
    assert.equal(await options.locator('#folder').inputValue(), extension);
    await options.close();
    console.log(`Native Messaging verificado com o conector ${version}.`);
  }
  if (process.env.YTMUSICRUSH_CHECK_DOWNLOAD !== "1") await worker.evaluate(() => {
    globalThis.nativeRequests = [];
    chrome.runtime.sendNativeMessage = (_host, request, callback) => {
      globalThis.nativeRequests.push(request);
      const requiresChoice = request.action === "download" && request.url.includes("&list=");
      callback({ ok: true, message: request.action === "ping" ? "YTMusicRush conectado." : request.action === "show" ? "Fila aberta no YTMusicRush." : requiresChoice ? "Escolha no aplicativo: só este vídeo ou playlist." : "Música adicionada à fila do YTMusicRush.", version: "test", requiresChoice });
    };
  });
  const page = await context.newPage();
  // A fixture isolates SPA behavior from YouTube's experiments and network.
  await page.route("https://www.youtube.com/**", route => route.fulfill({ contentType: "text/html; charset=utf-8", body: `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Verificação YTMusicRush</title><style>ytd-watch-flexy{display:block}#full-bleed-container{display:none}ytd-watch-flexy[theater] #full-bleed-container{display:flex}ytd-watch-flexy[theater] #primary-inner>#player{display:none}#player-full-bleed-container{flex:1}#player,#player-full-bleed-container{height:420px;background:#181818;border-radius:14px}</style></head><body style="background:#0f0f0f;color:#eee;font:16px Arial;max-width:960px;margin:30px auto"><h2>YouTube · Verificação da extensão</h2><ytd-watch-flexy><div id="full-bleed-container"><div id="player-full-bleed-container"></div></div><div id="primary-inner"><div id="player"><div id="player-container-outer" style="height:100%;display:grid;place-items:center">Vídeo de teste</div></div><div id="below"><h1>Vídeo de teste · YTMusicRush</h1></div></div></ytd-watch-flexy><a id="recommendation" href="/watch?v=BaW_jenozKc">Próximo vídeo recomendado</a><script>document.querySelector('#recommendation').onclick=event=>{event.preventDefault();history.pushState(null,'',event.currentTarget.href);document.dispatchEvent(new Event('yt-navigate-finish'));}</script></body></html>` }));
  await page.goto("https://www.youtube.com/watch?v=jNQXAC9IVRw");
  await page.evaluate(() => document.documentElement.setAttribute("dark", ""));
  const button = page.getByRole("button", { name: "Baixar MP3 com YTMusicRush" });
  await button.waitFor(); assert.equal(await page.locator("#ytmusicrush-controls").count(), 1);
  async function assertPlacement(target, playerSelector, inset = 0) {
    const measurements = await target.evaluate(selector => {
      const host = document.querySelector("#ytmusicrush-controls"); const root = host.shadowRoot;
      const player = document.querySelector(selector).getBoundingClientRect();
      return { brand: root.querySelector(".brand").getBoundingClientRect().toJSON(), button: root.querySelector("#download").getBoundingClientRect().toJSON(), player: player.toJSON() };
    }, playerSelector);
    assert.ok(measurements.player.width > 100, "O player deve manter sua largura.");
    assert.ok(measurements.brand.right < measurements.button.left, "Marca à esquerda do botão.");
    assert.ok(measurements.button.height >= 28 && measurements.button.height <= 32, "Botão compacto.");
    assert.ok(Math.abs(measurements.player.top - measurements.button.bottom - 8) <= 1, "Margem de 8 px acima do vídeo.");
    assert.ok(Math.abs(measurements.player.right - measurements.button.right - inset) <= 1, "Controles alinhados à direita.");
  }
  await assertPlacement(page, "#player-container-outer");
  await page.evaluate(() => document.querySelector("#ytmusicrush-controls").shadowRoot.querySelector("button").click());
  assert.equal(await page.locator("#ytmusicrush-controls #status").textContent(), "");
  await page.screenshot({ path: path.join(output, "botao-no-youtube.png") });
  {
    await button.click();
    await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent.includes("fila"), null, { timeout: 40000 });
    const status = await page.locator("#ytmusicrush-controls #status").textContent();
    assert.match(status, /adicionada à fila|já está na fila/);
    await page.screenshot({ path: path.join(output, "pedido-enviado.png") });
  }
  await page.locator("#recommendation").click();
  await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent === "");
  assert.equal(await page.locator("#ytmusicrush-controls").count(), 1);
  if (process.env.YTMUSICRUSH_CHECK_DOWNLOAD !== "1") {
    await button.click();
    await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent.includes("adicionada à fila"));
    const requests = await worker.evaluate(() => globalThis.nativeRequests.filter(request => request.action === "download"));
    assert.deepEqual(requests.map(request => request.url), ["https://www.youtube.com/watch?v=jNQXAC9IVRw", "https://www.youtube.com/watch?v=BaW_jenozKc"]);
    await page.getByRole("button", { name: "Ver na fila", exact: true }).click();
    await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent === "Fila aberta no YTMusicRush.");
    assert.equal(await worker.evaluate(() => globalThis.nativeRequests.some(request => request.action === "show")), true);
    for (const list of ["RDGMEMFDHdtbQF5jLxlUZMleBN_w", "PL1234567890abc"]) {
      await page.evaluate(list => { history.pushState(null, "", `/watch?v=pFspg6nkuRk&list=${list}&index=2`); document.dispatchEvent(new Event("yt-navigate-finish")); }, list);
      await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent === "");
      await button.click();
      await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent.includes("Escolha no aplicativo"));
      assert.equal((await worker.evaluate(() => globalThis.nativeRequests.filter(request => request.action === "download").at(-1))).url, `https://www.youtube.com/watch?v=pFspg6nkuRk&list=${list}`);
      await page.getByRole("button", { name: "Escolher no aplicativo", exact: true }).waitFor();
    }
    await page.screenshot({ path: path.join(output, "video-ou-playlist.png") });
  }
  await page.evaluate(() => { history.pushState(null, "", "/watch?v=jNQXAC9IVRw"); document.dispatchEvent(new Event("yt-navigate-finish")); });
  await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent === "");
  await page.evaluate(() => document.querySelector("ytd-watch-flexy").setAttribute("theater", ""));
  await page.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.dataset.layout === "theater");
  await assertPlacement(page, "#player-full-bleed-container", 16);
  await page.screenshot({ path: path.join(output, "modo-cinema.png") });
  await page.evaluate(() => document.querySelector("ytd-watch-flexy").setAttribute("fullscreen", ""));
  await page.locator("#ytmusicrush-controls").waitFor({ state: "detached" });
  await page.evaluate(() => { const watch = document.querySelector("ytd-watch-flexy"); watch.removeAttribute("fullscreen"); watch.removeAttribute("theater"); });
  await button.waitFor(); await assertPlacement(page, "#player-container-outer");
  await page.evaluate(() => { const old = document.querySelector("#player"); const replacement = old.cloneNode(true); old.replaceWith(replacement); });
  await button.waitFor(); assert.equal(await page.locator("#ytmusicrush-controls").count(), 1);
  await assertPlacement(page, "#player-container-outer");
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
    if (await live.locator("ytd-watch-flexy").evaluate(element => element.hasAttribute("theater"))) {
      await live.locator(".ytp-size-button").click();
      await live.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.dataset.layout === "normal");
    }
    await assertPlacement(live, "ytd-watch-flexy #player-container-outer");
    await live.locator("#ytmusicrush-controls").screenshot({ path: path.join(output, "youtube-real.png") });
    await live.screenshot({ path: path.join(output, "youtube-posicao.png") });
    await live.locator(".ytp-size-button").click();
    await live.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.dataset.layout === "theater");
    await live.waitForFunction(() => {
      const player = document.querySelector("#movie_player")?.getBoundingClientRect();
      const container = document.querySelector("ytd-watch-flexy #player-full-bleed-container")?.getBoundingClientRect();
      return player && container && Math.abs(player.width - container.width) < 2;
    });
    await assertPlacement(live, "ytd-watch-flexy #player-full-bleed-container", 16);
    await live.screenshot({ path: path.join(output, "youtube-cinema.png"), animations: "disabled" });
    if (process.env.YTMUSICRUSH_CHECK_DOWNLOAD !== "1") {
      await live.locator(".ytp-size-button").click();
      await live.waitForFunction(() => document.querySelector("#ytmusicrush-controls")?.dataset.layout === "normal");
      await live.evaluate(() => { window.ytmusicrushDocumentMarker = "same-document"; });
      const next = live.locator('#secondary a[href^="/watch?"]:not([href*="v=jNQXAC9IVRw"]):visible').first();
      const nextHref = await next.getAttribute("href");
      const nextId = new URL(nextHref, live.url()).searchParams.get("v");
      await next.click();
      await live.waitForURL(url => url.searchParams.get("v") === nextId);
      assert.equal(await live.evaluate(() => window.ytmusicrushDocumentMarker), "same-document", "Navegação lateral sem recarregar o documento.");
      await live.getByRole("button", { name: "Baixar MP3 com YTMusicRush" }).click();
      await live.waitForFunction(() => /adicionada à fila|Escolha no aplicativo/.test(document.querySelector("#ytmusicrush-controls")?.shadowRoot.querySelector("#status").textContent));
      const sent = await worker.evaluate(() => globalThis.nativeRequests.filter(request => request.action === "download").at(-1));
      assert.equal(sent.url, downloadUrl(new URL(nextHref, live.url()).href));
    }
  }
  await writeFile(path.join(output, "result.json"), JSON.stringify({ extensionId: id, button: true, compactRightAlignedAboveVideo: true, gapPixels: 8, theaterMode: true, fullscreenHidden: true, untrustedClickIgnored: true, spaNavigation: true, spaDownloadForwarded: process.env.YTMUSICRUSH_CHECK_DOWNLOAD !== "1", mixedLinksForwarded: process.env.YTMUSICRUSH_CHECK_DOWNLOAD !== "1", sameVideoPlaylistChange: process.env.YTMUSICRUSH_CHECK_DOWNLOAD !== "1", reinsertion: true, nonVideoRemoved: true, nativeDownloadRequested: process.env.YTMUSICRUSH_CHECK_DOWNLOAD === "1", liveYouTube: process.env.YTMUSICRUSH_CHECK_LIVE === "1" }, null, 2));
  console.log(await readFile(path.join(output, "result.json"), "utf8"));
} finally { await context.close(); }
