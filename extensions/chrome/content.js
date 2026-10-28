(() => {
  if (window.top !== window || document.getElementById("ytmusicrush-controls")) return;
  let host, button, status, help, currentVideo, pendingVideo, scheduled = false;
  const currentUrl = () => {
    const url = new URL(location.href);
    const id = url.pathname === "/watch" ? url.searchParams.get("v") : /^\/shorts\/[\w-]{11}\/?$/.test(url.pathname) ? url.pathname.split("/")[2] : null;
    return /^[\w-]{11}$/.test(id ?? "") ? `https://www.youtube.com/watch?v=${id}` : null;
  };
  function create() {
    host = document.createElement("div"); host.id = "ytmusicrush-controls";
    const root = host.attachShadow({ mode: "open" });
    const style = document.createElement("style");
    style.textContent = `:host{display:block;margin:12px 0;font-family:Roboto,Arial,sans-serif;color:#202b38}:host-context(html[dark]){color:#f5f5f7}.row{display:flex;align-items:center;flex-wrap:wrap;gap:10px}button{font:600 14px Roboto,Arial,sans-serif;cursor:pointer}#download{display:flex;align-items:center;gap:9px;min-height:38px;padding:9px 17px;background:linear-gradient(125deg,#0078cf,#0068c5);border:1px solid #359ce4;border-radius:20px;color:#fff}#download:hover{background:#0068c5}#download:focus-visible,#help:focus-visible{outline:3px solid #72c6ff;outline-offset:3px}#download:disabled{cursor:wait;opacity:.7}.brand{font-size:12px;color:#52657a}:host-context(html[dark]) .brand{color:#b9c5d3}#status{font-size:13px;line-height:1.4;margin-top:7px;max-width:650px}#status:empty{display:none}#help{border:0;background:transparent;color:#0065b8;padding:6px;font-size:12px}:host-context(html[dark]) #help{color:#72c6ff}#help[hidden]{display:none}svg{width:17px;height:17px;fill:none;stroke:currentColor;stroke-width:2}`;
    const row = document.createElement("div"); row.className = "row";
    button = document.createElement("button"); button.id = "download"; button.type = "button";
    button.setAttribute("aria-label", "Baixar MP3 com YTMusicRush");
    const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg"); icon.setAttribute("viewBox", "0 0 24 24"); icon.setAttribute("aria-hidden", "true");
    const path = document.createElementNS("http://www.w3.org/2000/svg", "path"); path.setAttribute("d", "M12 2v14m-6-6 6 6 6-6M3 17v5h18v-5"); icon.append(path);
    const label = document.createElement("span"); label.textContent = "Baixar MP3"; button.append(icon, label);
    const brand = document.createElement("span"); brand.className = "brand"; brand.textContent = "YTMusicRush";
    help = document.createElement("button"); help.id = "help"; help.type = "button"; help.textContent = "Como conectar?"; help.hidden = true;
    status = document.createElement("div"); status.id = "status"; status.setAttribute("role", "status"); status.setAttribute("aria-live", "polite");
    row.append(button, brand, help); root.append(style, row, status);
    help.addEventListener("click", event => { if (event.isTrusted) chrome.runtime.sendMessage({ type: "OPEN_HELP" }).catch(() => {}); });
    button.addEventListener("click", async event => {
      if (!event.isTrusted || button.disabled) return;
      const url = currentUrl(); if (!url) return;
      pendingVideo = url; button.disabled = true; label.textContent = "Enviando…"; status.textContent = "Conectando ao aplicativo…"; help.hidden = true;
      try {
        const reply = await chrome.runtime.sendMessage({ type: "DOWNLOAD", url, requestId: crypto.randomUUID() });
        if (currentUrl() === url) { status.textContent = reply?.message ?? "Confira a fila do aplicativo."; help.hidden = !!reply?.ok; }
      } catch {
        if (currentUrl() === url) { status.textContent = "Recarregue esta página após ativar ou atualizar a extensão."; help.hidden = false; }
      } finally {
        pendingVideo = null; button.disabled = false; label.textContent = "Baixar MP3";
      }
    });
  }
  function mount() {
    scheduled = false;
    const video = currentUrl();
    if (!video) { host?.remove(); currentVideo = null; return; }
    const anchor = location.pathname.startsWith("/shorts/")
      ? document.querySelector("ytd-reel-video-renderer[is-active] #actions, ytd-reel-video-renderer[active] #actions")
      : document.querySelector("ytd-watch-flexy #below, ytm-watch #player-container-id + div, #watch-below-the-player");
    if (!anchor) { host?.remove(); return; }
    if (!host) create();
    if (currentVideo !== video) { currentVideo = video; status.textContent = ""; help.hidden = true; }
    if (host.parentNode !== anchor) anchor.prepend(host);
    button.disabled = pendingVideo !== undefined && pendingVideo !== null;
  }
  const schedule = () => { if (!scheduled) { scheduled = true; requestAnimationFrame(mount); } };
  new MutationObserver(schedule).observe(document.documentElement, { childList: true, subtree: true });
  document.addEventListener("yt-navigate-finish", schedule); window.addEventListener("popstate", schedule);
  schedule();
})();
