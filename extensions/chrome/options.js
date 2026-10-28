const status = document.getElementById("status");
const folder = document.getElementById("folder");
const check = document.getElementById("check");
async function connect() {
  check.disabled = true; status.textContent = "Conectando…";
  try {
    const reply = await chrome.runtime.sendMessage({ type: "PING" });
    status.textContent = reply?.ok ? `Aplicativo conectado. Versão ${reply.version}. Abra um vídeo no YouTube e clique em Baixar MP3.` : reply?.message ?? "Instale ou atualize o aplicativo.";
    if (reply?.ok && typeof reply.extensionDirectory === "string") folder.value = reply.extensionDirectory;
  } catch { status.textContent = "Recarregue a extensão em chrome://extensions e tente novamente."; }
  finally { check.disabled = false; }
}
check.addEventListener("click", connect);
document.getElementById("copy").addEventListener("click", async () => { try { await navigator.clipboard.writeText(folder.value); status.textContent = "Caminho copiado."; } catch { folder.select(); status.textContent = "Pressione Ctrl+C para copiar o caminho."; } });
document.getElementById("extensions").addEventListener("click", () => chrome.tabs.create({ url: "chrome://extensions/" }));
connect();
