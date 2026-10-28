const hosts = new Set(["www.youtube.com", "youtube.com", "m.youtube.com"]);

export function videoUrl(input) {
  try {
    const url = new URL(input);
    if (url.protocol !== "https:" || url.port || url.username || url.password || !hosts.has(url.hostname)) return null;
    const parts = url.pathname.split("/").filter(Boolean);
    const id = url.pathname === "/watch" ? url.searchParams.get("v") : parts[0] === "shorts" && parts.length === 2 ? parts[1] : null;
    return /^[\w-]{11}$/.test(id ?? "") ? `https://www.youtube.com/watch?v=${id}` : null;
  } catch { return null; }
}

export function authorizedMessage(message, sender, extensionId, helpUrl) {
  if (!message || sender.id !== extensionId) return false;
  if (sender.url === helpUrl) return message.type === "PING";
  const current = videoUrl(sender.url);
  if (!current || sender.frameId !== 0) return false;
  return message.type === "OPEN_HELP" || (message.type === "DOWNLOAD" && videoUrl(message.url) === current && /^[a-f0-9-]{36}$/i.test(message.requestId ?? ""));
}
