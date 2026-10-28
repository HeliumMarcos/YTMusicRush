# YTMusicRush 1.1.0

Botão **Baixar MP3** no YouTube por uma extensão do Chrome, com envio direto para a fila do aplicativo.

- Extensão Manifest V3 incluída no instalador e em ZIP.
- Botão abaixo do vídeo, navegação interna do YouTube e feedback de envio.
- Comunicação local por Native Messaging: abre o app quando necessário e confirma a entrada do vídeo na fila.
- Qualidade e pasta seguem as preferências do YTMusicRush.
- Configurações do app incluem instruções e botão para abrir a pasta da extensão.
- Tela principal compacta conforme o esboço: frases abaixo do nome, sem título grande ou disco.
- 50 testes .NET e 4 testes de validação da extensão aprovados; verificação adicional em Chromium e download real pela extensão.

## Instalar e ativar

1. Instale **YTMusicRush-1.1.0-win-x64-Setup.exe**.
2. No app, abra **Configurações → Extensão do Chrome → Abrir pasta da extensão**.
3. No Chrome, abra `chrome://extensions`, ative **Modo do desenvolvedor**, clique em **Carregar sem compactação** e selecione a pasta da extensão instalada.
4. Recarregue o YouTube e clique em **Baixar MP3** abaixo do vídeo.

A extensão está incluída em `%LOCALAPPDATA%\Programs\YTMusicRush\ChromeExtension`. O ZIP **YTMusicRush-1.1.0-Chrome.zip** é uma cópia para carregar manualmente; a integração nativa requer o aplicativo instalado. Após atualizar, recarregue a extensão no Chrome.

**SHA256SUMS.txt** contém os checksums do instalador e do ZIP. O instalador inclui .NET, yt-dlp, Node e FFmpeg e preserva as preferências e músicas existentes.

Repositório e release privados. O instalador não está assinado digitalmente. Extensão distribuída localmente, fora da Chrome Web Store. Windows x64.
