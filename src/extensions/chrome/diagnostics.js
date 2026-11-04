export function nativeFailure(error) {
  const message = String(error ?? "").toLowerCase();
  if (message.includes("not found")) return { code: "HOST_NOT_FOUND", message: "O conector do YTMusicRush não foi encontrado. Reinstale o aplicativo para registrar a conexão com o Chrome." };
  if (message.includes("forbidden") || message.includes("not allowed")) return { code: "HOST_FORBIDDEN", message: "O Chrome recusou a conexão. Carregue a extensão fornecida pelo aplicativo e reinstale o YTMusicRush para restaurar o registro." };
  if (message.includes("exited") || message.includes("failed to start")) return { code: "HOST_EXITED", message: "O conector não conseguiu iniciar. Abra o YTMusicRush e consulte Configurações → Ferramentas; reinstale se o problema continuar." };
  return { code: "HOST_CONNECTION", message: "A conexão com o aplicativo falhou. Abra o YTMusicRush, confira a fila e tente novamente. Clique em Como conectar? para verificar a instalação." };
}
