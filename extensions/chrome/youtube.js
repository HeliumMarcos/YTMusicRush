const hosts = new Set(["www.youtube.com", "youtube.com", "m.youtube.com"]);

export function isYouTubePage(input) {
  try { const url = new URL(input); return url.protocol === "https:" && !url.port && !url.username && !url.password && hosts.has(url.hostname); }
  catch { return false; }
}

export function videoUrl(input) {
  try {
    const url = new URL(input);
    if (url.protocol !== "https:" || url.port || url.username || url.password || !hosts.has(url.hostname)) return null;
    const parts = url.pathname.split("/").filter(Boolean);
    const id = url.pathname === "/watch" ? url.searchParams.get("v") : parts[0] === "shorts" && parts.length === 2 ? parts[1] : null;
    return /^[\w-]{11}$/.test(id ?? "") ? `https://www.youtube.com/watch?v=${id}` : null;
  } catch { return null; }
}

export function downloadUrl(input) {
  const video = videoUrl(input);
  if (!video) return null;
  const list = new URL(input).searchParams.get("list");
  return /^[\w-]{10,160}$/.test(list ?? "") ? `${video}&list=${list}` : video;
}

export function authorizedMessage(message, sender, extensionId, helpUrl, currentTabUrl) {
  if (!message || sender.id !== extensionId) return false;
  if (sender.url === helpUrl) return message.type === "PING";
  // sender.url can remain the document's original URL after YouTube SPA navigation.
  // Trust its origin, then compare the request to the current URL read via tabs.get.
  const current = downloadUrl(currentTabUrl);
  if (!current || !isYouTubePage(sender.url) || sender.frameId !== 0) return false;
  return message.type === "OPEN_HELP" || ((message.type === "SHOW_QUEUE" || message.type === "DOWNLOAD" && downloadUrl(message.url) === current) && /^[a-f0-9-]{36}$/i.test(message.requestId ?? ""));
}
