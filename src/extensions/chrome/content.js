(() => {
  if (window.top !== window) return;
  document.dispatchEvent(new Event('ytmusicrush-dispose'));
  document.getElementById("ytmusicrush-controls")?.remove();
  const version = chrome.runtime.getManifest().version;
  let observer, frame, disposed = false;
  let host, button, status, help, viewQueue, currentVideo, pendingVideo, scheduled = false;
  const currentUrl = () => {
    const url = new URL(location.href);
    const id = url.pathname === "/watch" ? url.searchParams.get("v") : /^\/shorts\/[\w-]{11}\/?$/.test(url.pathname) ? url.pathname.split("/")[2] : null;
    if (!/^[\w-]{11}$/.test(id ?? "")) return null;
    const video = `https://www.youtube.com/watch?v=${id}`;
    const list = url.searchParams.get("list");
    return /^[\w-]{10,160}$/.test(list ?? "") ? `${video}&list=${list}` : video;
  };
  function create() {
    host = document.createElement("div"); host.id = "ytmusicrush-controls";
    host.dataset.extensionVersion = version;
    const root = host.attachShadow({ mode: "open" });
    const style = document.createElement("style");
    style.textContent = `:host{display:block;box-sizing:border-box;width:100%;min-width:0;margin:0 0 8px;font-family:Roboto,Arial,sans-serif;color:#202b38}:host([data-layout="theater"]){padding:8px 16px 0}:host-context(html[dark]){color:#f5f5f7}.row{display:flex;justify-content:flex-end;align-items:center;flex-wrap:wrap;gap:8px;min-height:30px}button{font:600 12px/1.2 Roboto,Arial,sans-serif;cursor:pointer}#download{display:flex;box-sizing:border-box;align-items:center;gap:6px;min-height:30px;padding:6px 11px;background:linear-gradient(125deg,#0078cf,#0068c5);border:1px solid #359ce4;border-radius:16px;color:#fff;white-space:nowrap}#download:hover{background:#0068c5}#download:focus-visible,#help:focus-visible,#view-queue:focus-visible{outline:3px solid #72c6ff;outline-offset:3px}#download:disabled{cursor:wait;opacity:.7}.brand{font-size:11px;line-height:1.2;white-space:nowrap;color:#52657a}:host-context(html[dark]) .brand{color:#b9c5d3}#status{font-size:12px;line-height:1.4;margin:4px 0 0 auto;max-width:650px;text-align:right}#status:empty{display:none}#help{border:0;background:transparent;color:#0065b8;padding:5px;font-size:11px}:host-context(html[dark]) #help{color:#72c6ff}#help[hidden],#view-queue[hidden]{display:none}#view-queue{background:transparent;border:0;color:#0065b8;font-size:11px;padding:5px}:host-context(html[dark]) #view-queue{color:#72c6ff}svg{width:14px;height:14px;fill:none;stroke:currentColor;stroke-width:2}`;
    const row = document.createElement("div"); row.className = "row";
    button = document.createElement("button"); button.id = "download"; button.type = "button";
    button.setAttribute("aria-label", "Baixar MP3 com YTMusicRush");
    const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg"); icon.setAttribute("viewBox", "0 0 24 24"); icon.setAttribute("aria-hidden", "true");
    const path = document.createElementNS("http://www.w3.org/2000/svg", "path"); path.setAttribute("d", "M12 2v14m-6-6 6 6 6-6M3 17v5h18v-5"); icon.append(path);
    const label = document.createElement("span"); label.textContent = "Baixar MP3"; button.append(icon, label);
    const brand = document.createElement("span"); brand.className = "brand"; brand.textContent = "YTMusicRush";
    help = document.createElement("button"); help.id = "help"; help.type = "button"; help.textContent = "Como conectar?"; help.hidden = true;
    status = document.createElement("div"); status.id = "status"; status.setAttribute("role", "status"); status.setAttribute("aria-live", "polite");
    viewQueue = document.createElement("button"); viewQueue.id = "view-queue"; viewQueue.textContent = "Ver na fila"; viewQueue.type = "button"; viewQueue.hidden = true;
    viewQueue.addEventListener("click", async event => { if (!event.isTrusted) return; try { const reply = await chrome.runtime.sendMessage({ type: "SHOW_QUEUE", requestId: crypto.randomUUID() }); status.textContent = reply?.message ?? "Confira o aplicativo."; } catch { status.textContent = "Recarregue a extensão e tente novamente."; } });
    row.append(help, viewQueue, brand, button); root.append(style, row, status);
    help.addEventListener("click", event => { if (event.isTrusted) chrome.runtime.sendMessage({ type: "OPEN_HELP" }).catch(() => {}); });
    button.addEventListener("click", async event => {
      if (!event.isTrusted || button.disabled) return;
      const url = currentUrl(); if (!url) return;
      pendingVideo = url; button.disabled = true; label.textContent = "Enviando…"; status.textContent = "Conectando ao aplicativo…"; help.hidden = true;
      try {
        const reply = await chrome.runtime.sendMessage({ type: "DOWNLOAD", url, requestId: crypto.randomUUID() });
        if (currentUrl() === url) { status.textContent = reply?.message ?? "Confira a fila do aplicativo."; help.hidden = !!reply?.ok || reply?.code === "APP_REQUEST_REJECTED"; viewQueue.textContent = reply?.requiresChoice ? "Escolher no aplicativo" : "Ver na fila"; viewQueue.hidden = !reply?.ok; }
      } catch {
        if (currentUrl() === url) { status.textContent = "Recarregue esta página após ativar ou atualizar a extensão."; help.hidden = false; }
      } finally {
        pendingVideo = null; button.disabled = false; label.textContent = "Baixar MP3";
      }
    });
  }
  function mount() {
    scheduled = false;
    if (disposed) return;
    if (host && document.getElementById('ytmusicrush-controls') && document.getElementById('ytmusicrush-controls') !== host) { dispose(); return; }
    const video = currentUrl();
    if (!video) { host?.remove(); currentVideo = null; return; }
    const shorts = location.pathname.startsWith("/shorts/");
    const watch = document.querySelector("ytd-watch-flexy");
    const theater = !shorts && watch?.hasAttribute("theater");
    if (!shorts && (document.fullscreenElement || watch?.hasAttribute("fullscreen"))) { host?.remove(); return; }
    const anchor = shorts
      ? document.querySelector("ytd-reel-video-renderer[is-active] #actions, ytd-reel-video-renderer[active] #actions")
      : theater ? watch.querySelector("#full-bleed-container")
      : watch?.querySelector("#primary-inner > #player, #player-container-outer") ?? document.querySelector("ytm-watch #player-container-id");
    if (!anchor) { host?.remove(); return; }
    if (!host) create();
    if (currentVideo !== video) { currentVideo = video; status.textContent = ""; help.hidden = true; viewQueue.hidden = true; }
    const layout = shorts ? "shorts" : theater ? "theater" : "normal";
    if (host.dataset.layout !== layout) {
      host.dataset.layout = layout;
      // Inline layout keeps YouTube's global div resets from removing the gap.
      host.style.cssText = `display:block;box-sizing:border-box;width:100%;min-width:0;margin:0 0 8px;flex:0 0 auto;align-self:flex-start;${theater ? "padding:8px 16px 0;" : "padding:0;"}`;
    }
    if (shorts) { if (host.parentNode !== anchor) anchor.prepend(host); }
    else if (host.parentNode !== anchor.parentNode || host.nextElementSibling !== anchor) anchor.before(host);
    button.disabled = pendingVideo !== undefined && pendingVideo !== null;
  }
  const schedule = () => { if (!disposed && !scheduled) { scheduled = true; frame = requestAnimationFrame(mount); } };
  function receive(message, sender, respond) { if (sender.id === chrome.runtime.id && message?.type === 'YTMUSICRUSH_CONTENT_PING') respond({ version }); }
  function dispose() { disposed = true; observer?.disconnect(); cancelAnimationFrame(frame); host?.remove(); document.removeEventListener('ytmusicrush-dispose', dispose); document.removeEventListener('yt-navigate-finish', schedule); window.removeEventListener('popstate', schedule); document.removeEventListener('fullscreenchange', schedule); try { chrome.runtime.onMessage.removeListener(receive); } catch {} }
  observer = new MutationObserver(schedule);
  observer.observe(document.documentElement, { childList: true, subtree: true, attributes: true, attributeFilter: ["theater", "fullscreen", "is-active", "active"] });
  document.addEventListener('ytmusicrush-dispose', dispose);
  chrome.runtime.onMessage.addListener(receive);
  document.addEventListener("yt-navigate-finish", schedule); window.addEventListener("popstate", schedule);
  document.addEventListener("fullscreenchange", schedule);
  schedule();
})();
