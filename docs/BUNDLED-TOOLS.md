# Ferramentas do YTMusicRush

Execute `app/distribution/scripts/restore-tools.ps1` para obter as versões Windows fixadas em `app/distribution/tools/manifest.json` e conferir seus checksums. Os executáveis não entram no Git. A publicação copia `yt-dlp.exe`, `ffmpeg.exe`, `ffprobe.exe` e `node.exe` para a subpasta `tools/` do aplicativo; as licenças ficam em `licenses/`.

A versão 1.3.13 empacota yt-dlp 2026.12.12, Node.js 26.15.1 LTS, FFmpeg e ffprobe 9.1 e .NET 10.0.16. A compilação do instalador usa o SDK .NET 10.0.405 e NSIS 3.13 portátil. Para outras plataformas, são necessários os binários correspondentes, com permissão de execução.
