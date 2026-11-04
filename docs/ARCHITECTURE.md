# Escolha técnica: C# + .NET 10 + Avalonia

Decisão de 28 de outubro de 2026 para o YTMusicRush.

| Opção | Adequação ao projeto | Decisão |
| --- | --- | --- |
| C++ com uma biblioteca de UI | Oferece amplo controle de baixo nível, mas exige um conjunto maior de ferramentas de compilação e manutenção de recursos, sem um gargalo próprio de processamento que justifique isso neste aplicativo. | Não adotado para o código do app. |
| C# sobre .NET | Integra processos externos, cancelamento, tarefas assíncronas, JSON e arquivos com uma base simples de manter e testar. | Adotado. |
| C# com uma camada própria C++ | Adicionaria interfaces, marshaling e compatibilidade binária a uma aplicação cujo processamento pesado já é externo. | Não é necessário nesta versão. |
| C# com WPF ou WinUI | Boa alternativa para um produto exclusivamente Windows. | A interface escolhida mantém uma base multiplataforma. |
| C#/.NET com Avalonia | UI em C#/XAML, renderização própria e janelas do sistema, sem Electron ou Chromium. Mantém uma base para Windows, macOS e Linux. | Adotado com Avalonia 12.1.4. |

C# é a linguagem e .NET é a plataforma. Não são duas implementações concorrentes. O runtime .NET 10 é LTS, com suporte até novembro de 2028, e é distribuído junto ao aplicativo no instalador. Referências: [suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), [plataformas e arquitetura Avalonia](https://docs.avaloniaui.net/docs/welcome) e [integração Win32](https://docs.avaloniaui.net/docs/platform-specific-guides/windows).

## Composição

- `YTMusicRush.Core`: modelos, normalização de URLs, configurações, importação do histórico e fila com duas vagas.
- `YTMusicRush.App`: interface Avalonia, view model, seleção de pasta, clipboard, drag and drop, temas, acessibilidade e notificações.
- `YTMusicRush.Tests`: testes de contratos, fila, persistência, migração e UI sem janela real.
- `src/distribution/tools/manifest.json`: versões e checksums das ferramentas distribuídas.
- `src/distribution/installer/YTMusicRush.nsi`: instalador e desinstalador Windows por usuário.

FFmpeg e suas bibliotecas nativas continuam responsáveis pela conversão. Skia faz a renderização da interface. Não há módulo C++ próprio, nem navegador embutido. yt-dlp e Node permanecem processos externos porque atendem à extração atual do YouTube; reescrevê-la em C# aumentaria a manutenção sem trazer uma vantagem ao fluxo.

## Fronteiras e segurança

Os processos recebem argumentos separados por `ProcessStartInfo.ArgumentList`, com `UseShellExecute=false`; URLs aceitas são convertidas para endereços canônicos do YouTube. Configurações e plugins externos do yt-dlp são desativados. Metadados e progresso vêm de templates JSON com prefixos conhecidos.

Downloads ocupam no máximo duas vagas. Pausar ou cancelar encerra a árvore do processo. Pausar preserva parciais; as próximas tarefas podem avançar. Retomar entra novamente na fila. Uma falha de URL de mídia com 403/410 permite uma nova extração, uma única vez, sem criar um ciclo de tentativas. Erros de autenticação, limitação de tentativas e indisponibilidade têm mensagens distintas.

Uma tarefa só é concluída se o processo terminar com sucesso, o caminho ficar dentro da pasta escolhida, existir um arquivo não vazio com extensão MP3 e o ffprobe identificar áudio MP3. Finalização fica em 99% até essa verificação. Acesso a cookies, contas do navegador ou dados de autenticação não é feito pelo app.

## Dados e migração

As preferências ficam em `%APPDATA%/YTMusicRush/library.json`. Na primeira execução, se esse arquivo não existir, o app lê o histórico da versão Electron em `%APPDATA%/ytmusic-downloader/library.json`, preserva títulos, destinos, configurações e arquivos existentes e grava uma cópia no novo formato. O arquivo antigo não é modificado. Transferências interrompidas voltam pausadas.

Os MP3s ficam na pasta escolhida; uma instalação nova usa `Músicas/YTMusicRush`. O instalador e o desinstalador não removem arquivos de música nem os dados de usuário. A versão Electron anterior foi preservada localmente em `work/legacy-electron-2026-10-28/` e não integra a nova distribuição ou o repositório.

## Distribuição

O instalador inclui .NET, yt-dlp, FFmpeg, ffprobe e Node. Instala em `%LOCALAPPDATA%/Programs/YTMusicRush`, cria atalhos e registro de desinstalação no usuário atual, sem exigir administrador. Atualizações usam a mesma pasta e identidade de instalação. O pacote Windows x64 é o alvo validado nesta entrega; macOS e Linux exigem suas ferramentas de áudio e validação próprias antes de distribuição.

Os executáveis de terceiros não ficam no Git; são obtidos por script com SHA-256 fixado e entram no pacote de release. Licenças e links de código-fonte são distribuídos junto ao app. A assinatura de código Authenticode depende de um certificado do proprietário e não está configurada nesta versão.
