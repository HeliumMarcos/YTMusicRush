# Verificação — YTMusicRush 1.0.0

Windows x64, 28 de outubro de 2026.

## Testes e build

- .NET SDK 10.0.403 e publicação self-contained para `win-x64`.
- 35 testes aprovados: links válidos e inválidos, playlists, limites de concorrência, avanço da fila, pausa/retomada, deduplicação, reordenação, recuperação limitada de falha de URL, validação do MP3, persistência, migração e interface.
- Testes de UI usam Avalonia Headless com Skia: a interface é efetivamente renderizada, incluindo janela, desenho vetorial, painel lateral e controles. Capturas em `docs/screenshots/` foram inspecionadas.
- O executável distribuído foi executado em `--verify-download` com um vídeo público curto. yt-dlp transferiu o áudio, FFmpeg converteu e ffprobe identificou MP3 antes da conclusão. O teste foi isolado da coleção do usuário.
- Os quatro executáveis de áudio são conferidos contra SHA-256 fixado antes de entrar no pacote.
- O repositório remoto foi criado com `isPrivate: true` e `visibility: PRIVATE`.
- O GitHub Actions executou restauração com lockfile, compilação e os testes com resultado aprovado: [execução de verificação](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40744981616).

## Instalação

O setup NSIS contém a publicação self-contained, ferramentas, licenças, atalhos e um desinstalador. A pasta de instalação é por usuário. O desinstalador tem uma verificação da pasta esperada e preserva tanto a pasta de músicas quanto o perfil em AppData. Atualizações detectam se o programa está aberto antes de copiar os arquivos.

O instalador final foi executado com `/S` em uma pasta de instalação ainda inexistente. Foram conferidos o executável, o desinstalador e os registros de versão/instalação no Windows. O executável instalado também concluiu um download real e validou o MP3. A instalação não exigiu um .NET externo.

## Limites

Os testes de interface são automatizados e renderizados em headless; não equivalem a uma avaliação manual completa com leitor de tela. A revisão automática do ambiente bloqueou a abertura da janela por um comando de inicialização em segundo plano; a verificação do executável e do download foi feita pelo modo de diagnóstico, sem essa ação de interface. macOS e Linux não foram validados. A versão inicial não tem assinatura Authenticode configurada.
