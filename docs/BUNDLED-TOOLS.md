# Ferramentas do YTMusicRush

Execute `src/distribution/scripts/restore-tools.ps1` para obter as versões Windows fixadas em `src/distribution/tools/manifest.json` e conferir seus checksums. Os executáveis não entram no Git. A publicação copia `yt-dlp.exe`, `ffmpeg.exe`, `ffprobe.exe` e `node.exe` para a subpasta `tools/` do aplicativo; as licenças ficam em `licenses/`.

As cópias iniciais vieram das ferramentas locais. O yt-dlp foi atualizado para a distribuição oficial 2026.10.21. Node é o runtime JavaScript usado pelo extrator. Para outras plataformas, são necessários os binários correspondentes, com permissão de execução.
