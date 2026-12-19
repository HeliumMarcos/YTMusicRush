export function nativeFailure(error) {
  const message = String(error ?? "").toLowerCase();
  if (message.includes("not found")) return { code: "HOST_NOT_FOUND", message: "O conector não está registrado neste usuário do Windows. No YTMusicRush, abra Configurações → Extensão do Chrome → Reparar conexão." };
  if (message.includes("forbidden") || message.includes("not allowed")) return { code: "HOST_FORBIDDEN", message: "O Chrome recusou a conexão. Carregue a extensão fornecida pelo aplicativo e reinstale o YTMusicRush para restaurar o registro." };
  if (message.includes("failed to start")) return { code: "HOST_START_FAILED", message: "O Chrome não conseguiu iniciar o conector. Confirme que o YTMusicRush foi instalado neste usuário e repare a conexão nas configurações da extensão no app." };
  if (message.includes("exited")) return { code: "HOST_EXITED", message: "O conector saiu antes de responder. Atualize o YTMusicRush pelo instalador e teste novamente." };
  return { code: "HOST_CONNECTION", message: "A conexão com o aplicativo falhou. Abra o YTMusicRush, confira a fila e tente novamente. Clique em Como conectar? para verificar a instalação." };
}
