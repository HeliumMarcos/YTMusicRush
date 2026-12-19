const status = document.getElementById("status");
const folder = document.getElementById("folder");
const check = document.getElementById("check");
async function connect() {
  check.disabled = true; status.textContent = "Conectando…";
  try {
    const reply = await chrome.runtime.sendMessage({ type: "PING" });
    status.textContent = reply?.ok ? `Aplicativo conectado. Versão ${reply.version}. Abra um vídeo no YouTube e clique em Baixar MP3.` : reply?.message ?? "Instale ou atualize o aplicativo.";
    document.getElementById("diagnostic").value = `YTMusicRush · extensão ${chrome.runtime.getManifest().version}\nConexão: ${reply?.code ?? "SEM_RESPOSTA"}\nAplicativo: ${reply?.version ?? "não confirmado"}\n${reply?.message ?? "Sem resposta do aplicativo."}${reply?.detail ? "\nChrome: " + reply.detail : ""}`;
    if (reply?.ok && typeof reply.extensionDirectory === "string") folder.value = reply.extensionDirectory;
  } catch { status.textContent = "Recarregue a extensão em chrome://extensions e tente novamente."; document.getElementById("diagnostic").value = "EXTENSION_RELOAD_REQUIRED\n" + status.textContent; }
  finally { check.disabled = false; }
}
check.addEventListener("click", connect);
document.getElementById("copy-diagnostic").addEventListener("click", async () => { const field = document.getElementById("diagnostic"); try { await navigator.clipboard.writeText(field.value); status.textContent = "Diagnóstico copiado."; } catch { field.select(); status.textContent = "Pressione Ctrl+C para copiar o diagnóstico."; } });
document.getElementById("copy").addEventListener("click", async () => { try { await navigator.clipboard.writeText(folder.value); status.textContent = "Caminho copiado."; } catch { folder.select(); status.textContent = "Pressione Ctrl+C para copiar o caminho."; } });
document.getElementById("extensions").addEventListener("click", () => chrome.tabs.create({ url: "chrome://extensions/" }));
connect();
