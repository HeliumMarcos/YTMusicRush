![YTMusicRush — Do YouTube para o seu PC](docs/readme-banner.svg)

<div align="center">
  <h1>YTMusicRush</h1>
  <p>Baixe áudio do YouTube no Windows, com fila e integração com o Chrome.</p>
  <p><strong>Windows x64 · Rust · egui / eframe · MIT</strong></p>
  <p><a href="https://github.com/HeliumMarcos/YTMusicRush/releases"><strong>Baixar instalador</strong></a> · <a href="#primeiros-passos">Primeiros passos</a> · <a href="#documentação">Documentação</a></p>
</div>

> **[2.0.1 em pré-lançamento](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v2.0.1).** O desktop e o conector foram reescritos em Rust. A versão estável de referência continua sendo a [1.3.14](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.14). As imagens e guias da série 1.x documentam o comportamento de origem. Consulte as [diferenças e os testes da 2.0](docs/RUST.md) antes de instalar.

<details>
<summary>Ver a interface do aplicativo</summary>

![Janela do YTMusicRush com campo de link e fila de downloads](docs/screenshots/compacto-escuro.png)

</details>

## Primeiros passos

1. Abra as [Releases](https://github.com/HeliumMarcos/YTMusicRush/releases). Baixe e execute o arquivo `YTMusicRush-*-win-x64-Setup.exe` da versão desejada.
2. Abra o aplicativo e cole um link do YouTube. **Colou, baixou** vem ativado. Se o link apontar para um vídeo dentro de uma playlist, o aplicativo abre uma janela com **Só esta música** e **Playlist completa**.
3. Acompanhe a fila e use **Abrir pasta** para encontrar os arquivos. Os novos downloads ficam em subpastas por data, com uma subpasta adicional para cada playlist.

O instalador inclui o runtime .NET, yt-dlp, FFmpeg, ffprobe e Node.js.

## Recursos

| Recurso | Como funciona |
| --- | --- |
| Áudio | Melhor fonte disponível convertida para MP3 VBR por padrão. Também oferece bitrates fixos, M4A/AAC e Opus sem recodificação. |
| Fila | De 1 a 8 downloads simultâneos, com pausa, retomada, pesquisa, remoção individual e seleção em lote. |
| Chrome | O botão **Baixar MP3** aparece acima do vídeo e abre o aplicativo quando ele está fechado. A extensão acompanha o instalador e é carregada pelo modo de desenvolvedor do Chrome. |
| Atualizações | Consulte novas versões do aplicativo e das ferramentas nas configurações. O aplicativo consulta as releases públicas do GitHub sem exigir login. |

## Documentação

- [Guia de uso](docs/USER-GUIDE.md) e [extensão do Chrome](docs/CHROME-EXTENSION.md)
- [Atualizações do app e das ferramentas](docs/UPDATES.md) e [atualizações da extensão](docs/EXTENSION-UPDATES.md)
- [Índice da documentação](docs/README.md), [arquitetura](docs/ARCHITECTURE.md) e [roadmap](docs/ROADMAP.md)
- [Contribuição](docs/CONTRIBUTING.md), [código de conduta](docs/CODE_OF_CONDUCT.md) e [segurança](docs/SECURITY.md)


## Compilar e testar

Requer Windows x64, PowerShell 7, Rust estável MSVC, ferramentas de C++ do Visual Studio e Windows SDK. O script prepara as ferramentas portáteis, executa os testes, compila os dois executáveis e gera o instalador NSIS.

```powershell
./app/distribution/scripts/restore-tools.ps1
./app/distribution/scripts/build.ps1 -Installer
```

O instalador, a extensão e as somas SHA-256 ficam em `artifacts/release/`. Para experimentar o pacote em um perfil isolado após o build, abra `artifacts/publish/rust-2.0.0/YTMusicRush.exe --data-dir work/perfil-teste`. Este modo desativa o conector e a instalação de atualizações.
## Licença

O código do YTMusicRush usa a [licença MIT](app/LICENSE). As ferramentas e bibliotecas distribuídas mantêm suas [licenças próprias](app/distribution/licenses/THIRD-PARTY.md). Baixe conteúdos que você tenha autorização para salvar.
