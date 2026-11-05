![YTMusicRush — Do YouTube para o seu PC](docs/readme-banner.svg)

<div align="center">
  <h1>YTMusicRush</h1>
  <p>Baixe áudio do YouTube no Windows, com fila e integração com o Chrome.</p>
  <p><strong>Windows x64 · C# / .NET 10 · Avalonia 12 · MIT</strong></p>
  <p><a href="https://github.com/HeliumMarcos/YTMusicRush/releases"><strong>Baixar instalador</strong></a> · <a href="#primeiros-passos">Primeiros passos</a> · <a href="#documentação">Documentação</a></p>
</div>

<details>
<summary>Ver a interface do aplicativo</summary>

![Janela do YTMusicRush com campo de link e fila de downloads](docs/screenshots/compacto-escuro.png)

</details>

## Primeiros passos

1. Abra as [Releases](https://github.com/HeliumMarcos/YTMusicRush/releases) com uma conta que tenha acesso ao repositório privado. Baixe e execute o arquivo `YTMusicRush-*-win-x64-Setup.exe` da versão desejada.
2. Abra o aplicativo e cole um link do YouTube. **Colou, baixou** vem ativado. Se o link apontar para um vídeo dentro de uma playlist, escolha **Só este vídeo** ou **Playlist**.
3. Acompanhe a fila e use **Abrir pasta** para encontrar os arquivos. Os novos downloads ficam em subpastas por data, com uma subpasta adicional para cada playlist.

O instalador inclui o runtime .NET, yt-dlp, FFmpeg, ffprobe e Node.js.

## Recursos

| Recurso | Como funciona |
| --- | --- |
| Áudio | Melhor fonte disponível convertida para MP3 VBR por padrão. Também oferece bitrates fixos, M4A/AAC e Opus sem recodificação. |
| Fila | De 1 a 8 downloads simultâneos, com pausa, retomada, pesquisa e seleção em lote. |
| Chrome | O botão **Baixar MP3** aparece acima do vídeo e abre o aplicativo quando ele está fechado. A extensão acompanha o instalador e é carregada pelo modo de desenvolvedor do Chrome. |
| Atualizações | Consulte novas versões do aplicativo e das ferramentas nas configurações. O acesso a releases privadas pode usar a sessão do GitHub CLI ou um token de leitura. |

## Documentação

- [Guia de uso](docs/USER-GUIDE.md) e [extensão do Chrome](docs/CHROME-EXTENSION.md)
- [Atualizações do app e das ferramentas](docs/UPDATES.md) e [atualizações da extensão](docs/EXTENSION-UPDATES.md)
- [Índice da documentação](docs/README.md), [arquitetura](docs/ARCHITECTURE.md) e [roadmap](docs/ROADMAP.md)
- [Contribuição](docs/CONTRIBUTING.md), [código de conduta](docs/CODE_OF_CONDUCT.md) e [segurança](docs/SECURITY.md)


## Compilar e testar

Requer Windows x64, PowerShell 7 e .NET SDK 10.0.403 (ou feature band compatível, conforme `global.json`).

```powershell
dotnet restore app/YTMusicRush.slnx --locked-mode --configfile app/NuGet.config
dotnet test app/YTMusicRush.slnx -c Release
./app/distribution/scripts/restore-tools.ps1
dotnet run --project app/YTMusicRush.App
```

Para gerar uma distribuição com runtime e ferramentas incluídas:

```powershell
./app/distribution/scripts/build.ps1 -Installer
```

Saídas: `artifacts/publish/win-x64/YTMusicRush.exe`, instalador em `artifacts/release/` e `SHA256SUMS.txt`. O compilador NSIS é extraído localmente em `work/tools/` quando necessário; não é instalado no sistema. O script valida checksums antes de usar ferramentas baixadas.

Uma verificação de download real pode ser executada sem alterar o histórico normal:

```powershell
./artifacts/publish/win-x64/YTMusicRush.exe --verify-download "https://www.youtube.com/watch?v=jNQXAC9IVRw" --output "C:\Temp\YTMusicRush-Test"
```

Os workflows do GitHub verificam a solução e permitem gerar o instalador como artifact. A release publicada contém o instalador e o checksum. Não há credenciais ou ferramentas binárias no repositório.

## Licença

O código do YTMusicRush usa a [licença MIT](app/LICENSE). As ferramentas e bibliotecas distribuídas mantêm suas [licenças próprias](app/distribution/licenses/THIRD-PARTY.md). Baixe conteúdos que você tenha autorização para salvar.
