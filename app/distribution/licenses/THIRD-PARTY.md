# Componentes e fontes

O instalador distribui programas separados, cada um com sua licença. O código do YTMusicRush está sob MIT.

| Componente | Fonte / licença |
| --- | --- |
| .NET runtime | [dotnet/runtime](https://github.com/dotnet/runtime), MIT e avisos de terceiros |
| Avalonia / Fluent / Inter | [AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia), MIT; Inter sob SIL Open Font License |
| SkiaSharp / Skia | [mono/SkiaSharp](https://github.com/mono/SkiaSharp), MIT; [Skia](https://skia.googlesource.com/skia/), BSD e avisos de terceiros |
| HarfBuzzSharp | [HarfBuzz](https://github.com/harfbuzz/harfbuzz), licença permissiva própria |
| yt-dlp 2026.12.12 | [release e fontes](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.12.12); licença do projeto e avisos de dependências incluídos |
| FFmpeg / ffprobe 9.1 full | [build Gyan](https://github.com/GyanD/codexffmpeg/releases/tag/9.1), GPL v3; [fonte FFmpeg correspondente](https://github.com/FFmpeg/FFmpeg/tree/74e4393595); [receitas de build](https://github.com/GyanD/codexffmpeg) |
| Node 26.15.1 | [código-fonte](https://github.com/nodejs/node/tree/v26.15.1), MIT e dependências descritas no arquivo de licença |
| NSIS 3.13 (instalador) | [NSIS](https://nsis.sourceforge.io/), licença zlib/libpng e componentes descritos em sua distribuição |

Checksums e URLs de obtenção estão em `app/distribution/tools/manifest.json`. As licenças textuais das ferramentas estão nesta pasta e acompanham o pacote. Binários de áudio são executados como processos externos; não são vinculados ao executável C#.

`FFMPEG-BUILD-README.txt` preserva a identificação, configuração e referências do pacote Gyan 9.1 incluído nesta distribuição.
