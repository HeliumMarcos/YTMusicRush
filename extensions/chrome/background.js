import { authorizedMessage, videoUrl } from "./youtube.js";

const host = "com.ytmusicrush.bridge";
const helpUrl = chrome.runtime.getURL("options.html");
chrome.action.onClicked.addListener(() => chrome.runtime.openOptionsPage());

chrome.runtime.onMessage.addListener((message, sender, respond) => {
  if (!authorizedMessage(message, sender, chrome.runtime.id, helpUrl)) {
    respond({ ok: false, message: "Abra um vídeo do YouTube para usar o YTMusicRush." });
    return false;
  }
  if (message.type === "OPEN_HELP") {
    chrome.runtime.openOptionsPage(); respond({ ok: true }); return false;
  }
  const request = message.type === "PING" ? { action: "ping" } : { action: "download", url: videoUrl(message.url), requestId: message.requestId };
  let answered = false;
  const answer = reply => { if (!answered) { answered = true; clearTimeout(timeout); respond(reply); } };
  const timeout = setTimeout(() => answer({ ok: false, message: "A confirmação demorou. Confira a fila do app antes de tentar novamente." }), 35000);
  chrome.runtime.sendNativeMessage(host, request, reply => {
    if (chrome.runtime.lastError) {
      answer({ ok: false, message: "Instale ou atualize o YTMusicRush neste computador. Clique no ícone da extensão para ver as instruções." });
    } else if (typeof reply?.ok === "boolean" && typeof reply.message === "string") {
      answer({ ok: reply.ok, message: reply.message, version: reply.version, extensionDirectory: reply.extensionDirectory });
    } else answer({ ok: false, message: "O aplicativo não confirmou o pedido. Confira a fila do YTMusicRush." });
  });
  return true;
});
