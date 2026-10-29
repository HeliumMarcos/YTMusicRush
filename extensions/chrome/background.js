import { authorizedMessage, isYouTubePage, downloadUrl } from "./youtube.js";
import { nativeFailure } from "./diagnostics.js";

const host = "com.ytmusicrush.bridge";
const helpUrl = chrome.runtime.getURL("options.html");
chrome.action.onClicked.addListener(() => chrome.runtime.openOptionsPage());

chrome.runtime.onMessage.addListener((message, sender, respond) => {
  void handleMessage(message, sender, respond).catch(() => respond({ ok: false, message: "Não foi possível confirmar o vídeo atual. Aguarde a página carregar e tente novamente." }));
  return true;
});

async function handleMessage(message, sender, respond) {
  const fromHelp = sender.id === chrome.runtime.id && sender.url === helpUrl;
  const fromYouTube = sender.id === chrome.runtime.id && sender.frameId === 0 && isYouTubePage(sender.url) && Number.isInteger(sender.tab?.id);
  const currentTabUrl = fromYouTube ? (await chrome.tabs.get(sender.tab.id)).url : undefined;
  if ((!fromHelp && !fromYouTube) || !authorizedMessage(message, sender, chrome.runtime.id, helpUrl, currentTabUrl)) {
    respond({ ok: false, message: "O vídeo mudou ou ainda está carregando. Aguarde e clique em Baixar MP3 novamente." });
    return;
  }
  if (message.type === "OPEN_HELP") {
    await chrome.runtime.openOptionsPage(); respond({ ok: true }); return;
  }
  const request = message.type === "PING" ? { action: "ping" } : message.type === "SHOW_QUEUE" ? { action: "show", requestId: message.requestId } : { action: "download", url: downloadUrl(message.url), requestId: message.requestId };
  let answered = false;
  const answer = reply => { if (!answered) { answered = true; clearTimeout(timeout); respond(reply); } };
  const timeout = setTimeout(() => answer({ ok: false, message: "A confirmação demorou. Confira a fila do app antes de tentar novamente." }), 35000);
  chrome.runtime.sendNativeMessage(host, request, reply => {
    if (chrome.runtime.lastError) {
      answer({ ok: false, ...nativeFailure(chrome.runtime.lastError.message) });
    } else if (typeof reply?.ok === "boolean" && typeof reply.message === "string") {
      answer({ ok: reply.ok, message: reply.message, version: reply.version, extensionDirectory: reply.extensionDirectory, requiresChoice: reply.requiresChoice === true, code: reply.ok ? "CONNECTED" : "APP_REQUEST_REJECTED" });
    } else answer({ ok: false, message: "O aplicativo não confirmou o pedido. Confira a fila do YTMusicRush." });
  });
}
