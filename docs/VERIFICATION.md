# Verificação — YTMusicRush

Windows x64, 30 de outubro de 2026.

## Atualização 1.3.12 — extensão local acompanha o instalador

Alarme consulta somente marcador/manifesto locais. Marcador é copiado por último; ID/chave pública e versão são validados. Pedido nativo pendente adia a recarga. Chromium verificou substituição real de arquivos em pasta isolada, alarme real, recarga do worker, reinjeção na mesma aba sem recarregar o YouTube, botão único e pedido entregue uma vez após atualizar. A primeira migração exige recarregar a extensão e as páginas do YouTube; futuras recargas funcionam com a extensão habilitada, Modo do desenvolvedor ligado e pasta fixa do aplicativo.

198 testes .NET locais, incluindo ferramentas de áudio reais, e 12 Node aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/41073764300): 197 .NET aprovados, um ensaio local explicitamente ignorado (aprovado localmente), 12 Node e os dois ensaios Chromium. Extensão empacotada aprovada nos dois ensaios; conector responde 1.3.12. Instalador conferido por integridade, extração e hashes dos 257 arquivos publicados; 11 arquivos do ZIP correspondentes e par 9.0.2 conferido por hash/execução. Nenhuma chave privada distribuída.

[Release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.12), com três assets remotos conferidos e código `c321d56f115bdbeff60269a592286c1fc1390516`. [Registro](validation/extension-updates-1.3.12.json). Nenhum instalador executado; cinco arquivos comparados da instalação existente permaneceram iguais. Instalação manual pelo proprietário.

## Atualização 1.3.11 — abertura visível pela extensão

O conector inicia o aplicativo sem `--background` quando o canal não está disponível. Testes de janela em Avalonia headless conferem início normal visível/com ícone na barra e preservação do início explicitamente em segundo plano. Ensaios com canal isolado conferem espera da inicialização, vídeo avulso, vídeo com playlist e ação de mostrar, com entrega única e sem nova abertura ao reutilizar o canal.

198 testes .NET locais, incluindo áudio com ferramentas reais, e oito Node aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40995154163): 197 testes .NET e um ensaio de ferramentas locais explicitamente ignorado, aprovado localmente, oito Node e Chromium. Extensão empacotada aprovada em Chromium; conector responde 1.3.11. Instalador validado por integridade, extração e hashes dos 255 arquivos publicados; nove arquivos do ZIP correspondentes e par 9.0.2 extraído conferido por hash/execução. [Release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.11), com três assets remotos conferidos e código `ed8205e73cf83cee63ff6198abac0b960569a722`. [Registro](validation/extension-startup-1.3.11.json). Nenhum instalador executado; os cinco arquivos comparados da instalação existente mantiveram os hashes anteriores. Instalação manual pelo proprietário.

## Atualização 1.3.10 — progresso no aviso da tela principal

Barra, porcentagem e cancelamento no aviso de atualização, sincronizados com as configurações. Teste HTTP controlado aguarda antes dos primeiros bytes, transfere 25%, mantém a operação ativa ao trocar de painel e simula cancelamento/falha de rede. Confere largura da barra equivalente a 25%, retorno das ações, remoção do parcial, nova tentativa zerada e nenhuma chamada ao instalador. Layout conferido nos temas claro/escuro em 640/1220 DIPs, mantendo a densidade dos componentes.

195 testes .NET locais, incluindo áudio com ferramentas reais, e oito Node aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40927618671): 194 testes .NET e um ensaio de ferramentas locais explicitamente ignorado, aprovado localmente, oito Node e Chromium. Extensão empacotada aprovada em Chromium; conector responde 1.3.10. Instalador validado por integridade, extração e hashes dos 255 arquivos publicados; nove arquivos do ZIP correspondentes e par 9.0.2 extraído conferido por hash/execução. [Release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.10), com três assets remotos conferidos e código `d95f13fa55a53a48dd39df58cacc776e35c49d0f`. [Registro](validation/update-banner-1.3.10.json). Nenhum instalador executado; os cinco arquivos comparados da instalação existente mantiveram os hashes anteriores. Instalação manual pelo proprietário.

## Atualização 1.3.9 — escolha de vídeo ou playlist

Em 29/10/2026, endereços mistos passaram a exigir escolha antes da análise/download, incluindo início automático e extensão. Regressões cobrem seleção explícita, vídeo avulso sem lista, cancelamento/Esc, troca de link, falha da lista com recuperação pelo vídeo, contexto da playlist no host nativo e proteção da entrada em edição. 191 testes .NET locais e oito Node aprovados; Chromium confirma encaminhamento de Mix/lista e mudança de playlist no mesmo vídeo. Layout do cartão conferido em 640/1220 DIPs e nos dois temas, mantendo a densidade dos componentes. Consulta pública de três metadados reconheceu o Mix informado pelo proprietário, sem baixar mídia. [Registro](validation/entry-1.3.9.json).

[CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40910762347): 190 testes .NET e um ignorado por depender das ferramentas locais (aprovado localmente), oito Node e Chromium. Extensão empacotada também aprovada em Chromium e conector responde 1.3.9. Instalador validado por integridade e extração: 255 arquivos idênticos à publicação, com hashes/execução do par 9.0.2; nove arquivos do ZIP correspondentes. [Release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.9), com três assets remotos conferidos por tamanho/SHA-256, a partir de `f9367d399cce9ee0d34511ef6f5305e9d6b9065c`. Nenhum instalador executado; cinco arquivos da instalação existente mantiveram os hashes anteriores. Instalação manual pelo proprietário.

## Atualização 1.3.8 — FFmpeg e ffprobe 9.0.2

Em 29/10/2026, as duas ferramentas incluídas passaram de 8.1 para 9.0.2, a partir do mesmo ZIP estável Gyan, com SHA-256 do arquivo e de cada executável conferidos. Cache do script de preparação versionado pelo manifesto; nova execução preservou hashes e datas das ferramentas já validadas. Fonte, licença e README da distribuição incluídos nos avisos de terceiros.

181 testes .NET locais passaram com o novo par. O ensaio real em loopback conferiu MP3, M4A e Opus, tags, capas e preservação dos pacotes de áudio nos originais. [Registro de áudio](validation/audio-1.3.8.json) e [versões/hashes](validation/tools-1.3.8.json). Sete testes Node e fixture Chromium local aprovados. Uma corrida no teste de **Ver na fila** foi identificada no CI: a asserção agora aguarda a confirmação do conector antes de inspecionar o pedido. O comportamento da extensão não foi alterado.

[CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40903557648): 180 testes .NET e um ignorado por depender das ferramentas locais, além de Node/Chromium. Instalador conferido por integridade, extração e hashes dos 255 arquivos publicados; execução e hashes do par extraído 9.0.2 também verificados. Nove arquivos do ZIP e três assets remotos conferidos. [Release privada 1.3.8](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.8) publicada a partir de `dd821693c0ca2b48e086e3d880f6688e0a4d2b4d`. Nenhum instalador executado; cinco arquivos da instalação existente, incluindo FFmpeg/ffprobe, mantiveram seus hashes. A instalação desta entrega será manual pelo proprietário.

## Atualização 1.3.7 — conclusão da revisão principal com NVDA

Em 29/10/2026, revisão dos fluxos principais com NVDA 2026.3 portátil e Visualizador da Fala, usando os controles reais em janela e perfil isolados. Corrigidos envio com Enter, quebra de linha com Shift+Enter, colagem com Ctrl+V, Escape em seletores, foco do erro de entrada, posição de menus e contexto das ações de recuperação. 181 testes .NET e sete Node aprovados, além da fixture Chromium. [Roteiro e limites](ACCESSIBILITY.md), [registro](validation/accessibility-1.3.7.json). Nesta entrega, o instalador não é executado no computador do proprietário; a instalação será manual.

## Atualização 1.3.2 — barra de título, layout e acessibilidade

- 105 testes .NET aprovados. A barra usa três botões de 40 × 32 DIPs com ícones vetoriais de 16 × 16 centralizados; regressões verificam geometria, ações de minimizar/maximizar/restaurar/fechar e nome acessível de restaurar.
- Nove combinações de largura (640/880/1220 DIPs) e escala real do backend Headless (100/150/200%), com renderização nos temas claro e escuro. Conferidos rolagem sem extensão horizontal, entrada empilhada e painel menor que a janela. A ampliação visual inicial foi rejeitada pelo proprietário antes de publicar: retomadas tipografia e densidade da 1.3.1. Regressão confere cabeçalho de 86 DIPs, cartão de até 192 e música de até 104, com ações na mesma linha. Capturas em `densidade-compacta.png`, `compacto-escuro.png`, `compacto-claro.png` e `fila-erro-compacta.png`.
- Contraste calculado para texto primário, secundário, sucesso, erro, destaque e foco sobre as três superfícies: mínimo de 4,5:1 em ambos os temas. O cálculo se refere aos tokens opacos; não é uma auditoria de cada pixel ou de estados desabilitados.
- Teclado simulado testa Ctrl+L, Ctrl+vírgula, Esc, 80 avanços com Tab e 40 com Shift+Tab; o foco fica no painel e volta ao controle anterior. Testados prévia de tema, descarte, persistência de Seguir sistema e nomes dos automation peers por música.
- Janela real aberta com perfil isolado por meio do fluxo `computer-use`. Inspecionados barra, UI Automation, foco inicial e abertura por Ctrl+vírgula; maximizar/restaurar confirmado. Foi detectado um botão com nome genérico `StackPanel` na árvore e adicionado nome explícito **Abrir pasta de downloads**.
- Indicador indeterminado durante preparação/conversão; percentual continua disponível durante transferência. Ícones de ação e nomes acessíveis são atualizados quando o status muda.
- Seis testes Node e Chromium aprovados após a atualização da versão da extensão; o comportamento de navegação/posicionamento foi preservado.
- Limite da entrega: não há NVDA instalado. A revisão manual de fala e navegação solicitada no critério da etapa 3 permanece pendente no roadmap; UI Automation e testes de automation peers não são apresentados como substitutos completos.
- O primeiro pacote em rascunho falhou na instalação com código `0xC0000005`; `7z t` confirmou erros de dados no bloco LZMA solid dos arquivos Node, yt-dlp e desinstalador. A release permaneceu em rascunho. A compactação foi alterada para zlib por arquivo para gerar um novo pacote, que exige nova verificação de arquivo e instalação antes de publicar.
- O novo pacote zlib passou em `7z t` (**Everything is Ok**). A primeira conferência de extração encontrou um único byte divergente no Node instalado; a extração independente do arquivo do pacote produziu o SHA-256 esperado. Duas reinstalações seguintes terminaram com código zero e todos os doze arquivos conferidos idênticos à publicação, incluindo as quatro ferramentas. O motivo da divergência isolada não foi determinado.
- Conferidos perfil inalterado, três atalhos com hashes/datas preservados, AppID do Iniciar igual, host nativo 1.3.2 e conexão da extensão instalada em Chromium temporário. A tentativa final de inspeção visual da instalação compacta foi interrompida pelo Esc físico do usuário; não houve novas ações de Computer Use após isso.
- O [GitHub Actions aprovou a revisão compacta distribuída](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40807574439), commit `182c9859db04aae21472796dcd539ec18850a0d2`. Instalador, ZIP e checksums publicados na [release privada v1.3.2](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.2), com tamanhos e digests comparados ao GitHub. SHA-256 do instalador final: `7e6a0646a10807507bcac32aa415df34f430aaca05756942b9f6236103ea266b`.

## Atualização 1.3.1 — etapa 2 e simultaneidade

- 90 testes .NET aprovados, sem falhas, incluindo atualização com hash incorreto, versão incorreta, falha após a troca, cancelamento, indisponibilidade de rede e rollback; uma cópia anterior alterada é rejeitada.
- Consulta real ao repositório oficial do yt-dlp, download verificado e execução em diretório isolado: `2026.10.21 → 2026.10.26 → 2026.10.21`. Resultado em `work/engine-real-1.3.1-2/verification.json`. SHA-256 da versão nova: `f5389d3698ecde4ef06f4e6b1ce0294fe9ac1396228c8990b8d3416d6d177a7d`.
- Corrigido o tipo de conteúdo aceito na consulta JSON da API durante a verificação real; a regressão confere os cabeçalhos das consultas e downloads separadamente.
- Manutenção bloqueia pedidos e retomadas e só obtém acesso exclusivo com fila em repouso, inclusive preparação de playlists. Diagnóstico distingue ffprobe de FFmpeg e respeita cancelamento.
- Simulações de rede, disco, autenticação e idade passam pela fila e preservam categoria e diagnóstico sem URLs assinadas após reabrir o perfil. Teste verifica também o código de disco cheio do Windows.
- Concorrência configurável, padrão e persistência verificados; aumentar inicia tarefas aguardando, reduzir não interrompe as atuais. Fila com 100 pendentes distingue uma nova URL de uma duplicata.
- Seis testes Node e teste Chromium aprovados. Mensagens de conexão distinguem host ausente, acesso recusado, falha de início e erro de comunicação; navegação lateral, posição, cinema e tela cheia continuam cobertos.
- UI renderizada com ferramentas locais reais e consulta da versão disponível. `docs/screenshots/ferramentas.png` mostra versões instalada/disponível; menu do item e ação de recuperação testados em Avalonia.
- O instalador passa a criar atalhos apenas quando ausentes. A verificação do Shell mostrou que o atalho atual já oferecia **Fixar em Iniciar**, portanto não havia uma fixação ativa para observar nesse momento. Não alteramos a configuração de fixações do Windows; a preservação do arquivo/metadados é conferida na atualização local.
- O [GitHub Actions aprovou o commit distribuído](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40789756323), `0976b415f1f7482495f9aaeac72d112dd7b81cfc`. A publicação self-contained concluiu um download real com o motor novo e o ffprobe identificou MP3 VBR a 48 kHz.
- Atualização local 1.3.0 → 1.3.1 concluída por `/S`. Versão, doze arquivos do app/ferramentas/extensão e perfil conferidos por hash. Os três atalhos existentes mantiveram SHA-256, criação e última modificação; o AppID retornado por `Get-StartApps` permaneceu igual. Resultado em `work/installed-1.3.1-verification.json`.
- Um Chromium com perfil temporário carregou a extensão instalada e confirmou o host 1.3.1 e o diagnóstico `CONNECTED`. O perfil pessoal do Chrome permaneceu fora do teste.
- Instalador, ZIP e checksums publicados na [release privada v1.3.1](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.1), com tamanho e SHA-256 comparados aos três digests do GitHub. Instalador: `77c257ed80f9219cd76cece5ae9f3c59e502a62c5c308c9cc4b43ed1855b766b`.

## Atualização 1.3.0 — qualidade automática e download ao colar

- 65 testes .NET aprovados, incluindo padrões de qualidade/colar, persistência de uma escolha explícita de desativar, restauração de padrões e preservação do modo das tarefas antigas.
- Conferidos argumentos: `bestaudio/best` tanto no modo automático quanto nos presets; MP3 automático usa `--audio-quality 0`, preset de 256 usa `256K`. Não é imposto resampling. Metadados da fonte sobrevivem ao salvamento da fila.
- Download real do vídeo `MgY01n03QLU` concluído em pasta de diagnóstico isolada: fonte Opus 136,351 kbps / 48 kHz / estéreo; resultado MP3 VBR com bitrate médio de áudio medido pelo ffprobe de 270,877 kbps / 48 kHz / estéreo. Esse valor é medido para esse arquivo, não uma equivalência fixa entre codecs.
- Configurações renderizadas em Skia: **Melhor disponível → MP3** selecionado e **Colou, baixou** ligado. Um valor explícito `false` para download ao colar continua sendo persistido; perfis novos e restauração dos padrões ativam a opção.
- Teste Chromium aprovado para posicionamento, modo cinema, tela cheia, navegação no mesmo documento e envio do vídeo atual ao transporte nativo simulado. Cinco testes Node aprovados.
- O [GitHub Actions aprovou os testes do commit distribuído](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40786880964). A publicação self-contained traz a versão `1.3.0+b2efccc0281ac1acecc2997de0457c725d1f2270` e também concluiu o download real com as mesmas características de fonte/MP3.
- A instalação local 1.2.0 → 1.3.0 foi concluída por `/S`, após fechamento normal do app em repouso. Antes dela, somente `autoPaste` foi ativado no perfil local a pedido do proprietário, com backup em `work/`; nenhuma outra preferência ou registro foi alterado. O instalador preservou integralmente esse perfil, conferido por SHA-256.
- Executáveis, ferramentas e arquivos da extensão instalados correspondem aos hashes da publicação. Um Chromium com perfil temporário carregou a extensão instalada e confirmou conexão com o host 1.3.0, sem modificar o perfil pessoal do Chrome.
- Instalador, ZIP e checksums publicados na [release privada v1.3.0](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.0). Os três assets tiveram tamanho e SHA-256 comparados aos digests do GitHub; instalador: `3d978757f22a247d7c2c595193bbe390537505c45a84b74fa7760aa671cb0043`.

## Extensão incluída em 1.3.0 — posição e navegação lateral no YouTube

- 5 testes Node aprovados, incluindo o caso em que o documento original permanece no vídeo A e a aba já está no vídeo B. O pedido de B é aceito; um pedido que não corresponde ao vídeo atual continua sendo rejeitado.
- Teste Chromium percorre o botão, clique sintético rejeitado, clique em recomendação com navegação no mesmo documento e confirmação do URL encaminhado ao transporte nativo. O transporte é simulado nesse teste para evitar downloads de vídeos recomendados aleatórios.
- Geometria conferida: marca à esquerda, botão de 30 px alinhado à direita e espaço de 8 px entre os controles e o vídeo. Modo cinema mantém a largura do player; tela cheia remove os controles e ao sair eles reaparecem.
- Repetido na página real do YouTube, incluindo clique em uma recomendação visível na lateral e conferência de que o novo vídeo foi encaminhado. Capturas em `docs/screenshots/chrome-posicao.png` e `chrome-cinema.png`.

## Atualização 1.2.0 — primeira etapa do plano

- 61 testes .NET em Release e 4 testes de mensagens da extensão aprovados. Sem falhas; compilação final sem avisos.
- Novas regressões cobrem retenção com 150 concluídos e tarefas pendentes/falhas, histórico ligado/desligado, leitura de perfil v2, ordem preservada e recuperação pausada.
- Teste Avalonia com processo simulado emitindo progresso a cada 30 ms confirma que o progresso é salvo durante o download, antes do fechamento. O perfil foi isolado e a tarefa retornou pausada após encerrar.
- Corrigidos e testados o evento de atualização de thumbnail, durações de mais de uma hora/dia, prioridade da classificação de restrição de idade e preservação de falhas ao limpar concluídos.
- UI renderizada em Skia com tema escuro, tema claro e aviso de fila recuperada. Capturas em `docs/screenshots/` inspecionadas.
- Ícones PNG/ICO derivados do SVG do projeto; moldura escura e azul da referência, símbolo interno de música e download. App e extensão usam a mesma identidade.
- Teste de navegador repetido com a extensão azul, incluindo inserção do botão na página pública real do YouTube e navegação interna em ambiente isolado.
- Etapas futuras, critérios de aceite e limites da migração estão em `docs/ROADMAP.md`.
- O [GitHub Actions aprovou os testes do commit distribuído](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40781904759).
- Após uma interrupção de energia durante a compactação, o instalador incompleto foi substituído por uma nova compilação concluída. Somente o pacote final, com checksum gerado, foi enviado à release.
- Atualização local 1.1.0 → 1.2.0 executada com `/S`: versão e hashes dos executáveis/arquivos da extensão conferidos; o hash do perfil do usuário permaneceu igual ao anterior à instalação.
- A extensão carregada da pasta instalada confirmou conexão com o host 1.2.0 em perfil isolado do Chromium. O perfil pessoal do Chrome não foi modificado.
- Instalador, extensão e checksums publicados na [release privada v1.2.0](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.2.0), com os três hashes comparados aos digests do GitHub.

## Atualização 1.1.0 — extensão do Chrome

- 50 testes .NET aprovados em Release e 4 testes Node de mensagens, permissões e identidade da extensão.
- Extensão Manifest V3 carregada no Chromium com um perfil isolado, sem usar o perfil pessoal do Chrome.
- Conferidos botão abaixo do player, rejeição de clique sintético, troca de vídeo por navegação interna, reinserção após a troca do DOM e remoção em páginas sem vídeo.
- Botão conferido na página real de um vídeo público do YouTube. A captura `docs/screenshots/chrome-youtube.png` foi inspecionada; contraste ajustado para tema claro e escuro.
- Clique real na extensão → service worker → Native Messaging → executável publicado → pipe local → fila real → MP3 concluído em 192 kbps, validado por ffprobe. O teste usou `--verify-browser-bridge` e uma pasta isolada em `work/`, sem modificar o histórico normal.
- A conexão do host também foi testada por stdin/stdout binário com framing e resposta UTF-8. Os registros usados pelo navegador de teste foram restaurados após a verificação.
- Os testes de named pipe verificam a espera pela abertura do app, confirmação, repetição de pedidos e rejeição de identificador reaproveitado para outro vídeo.
- O [GitHub Actions aprovou a compilação, os testes .NET, os testes de mensagens e o teste de navegador](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40763160613) no commit da distribuição.
- O instalador 1.1.0 foi executado com `/S` sobre a instalação 1.0.0. Foram conferidos versão, hashes dos arquivos e o registro do host do Chrome. O hash do perfil do usuário permaneceu igual ao anterior à atualização.
- Um novo perfil isolado do Chromium carregou a extensão da pasta instalada e confirmou a conexão com o host instalado, na versão 1.1.0, usando apenas o registro criado pelo instalador. A extensão não foi ativada no perfil pessoal do Chrome.
- Instalador, ZIP e checksums foram publicados na [release privada v1.1.0](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.1.0), após conferir os hashes dos três assets no GitHub.

## Ajuste da tela principal (incluído em 1.1.0)

- 35 testes aprovados em Release, sem falhas ou testes ignorados.
- A tela principal e o painel de configurações foram renderizados com Skia e Avalonia Headless. A captura de `docs/screenshots/inicio.png` foi inspecionada após a alteração.
- Conferidos o cabeçalho com as duas frases abaixo do nome, a remoção do título grande e do disco e o reposicionamento do campo de download.
- A faixa de avisos permanece acima do cartão de download, com “Feito para ouvir de novo” à direita, conforme o esboço.

## Validação inicial 1.0.0

## Testes e build

- .NET SDK 10.0.403 e publicação self-contained para `win-x64`.
- 35 testes aprovados: links válidos e inválidos, playlists, limites de concorrência, avanço da fila, pausa/retomada, deduplicação, reordenação, recuperação limitada de falha de URL, validação do MP3, persistência, migração e interface.
- Testes de UI usam Avalonia Headless com Skia: a interface é efetivamente renderizada, incluindo janela, painel lateral e controles. Capturas em `docs/screenshots/` são atualizadas quando a interface muda.
- O executável distribuído foi executado em `--verify-download` com um vídeo público curto. yt-dlp transferiu o áudio, FFmpeg converteu e ffprobe identificou MP3 antes da conclusão. O teste foi isolado da coleção do usuário.
- Os quatro executáveis de áudio são conferidos contra SHA-256 fixado antes de entrar no pacote.
- O repositório remoto foi criado com `isPrivate: true` e `visibility: PRIVATE`.
- O GitHub Actions executou restauração com lockfile, compilação e os testes com resultado aprovado: [execução de verificação](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40744981616).

## Instalação

O setup NSIS contém a publicação self-contained, ferramentas, licenças, atalhos e um desinstalador. A pasta de instalação é por usuário. O desinstalador tem uma verificação da pasta esperada e preserva tanto a pasta de músicas quanto o perfil em AppData. Atualizações detectam se o programa está aberto antes de copiar os arquivos.

O instalador final foi executado com `/S` em uma pasta de instalação ainda inexistente. Foram conferidos o executável, o desinstalador e os registros de versão/instalação no Windows. O executável instalado também concluiu um download real e validou o MP3. A instalação não exigiu um .NET externo.

## Limites

Os testes de interface são automatizados e renderizados em headless; não equivalem a uma avaliação manual completa com leitor de tela. A revisão automática do ambiente bloqueou a abertura da janela por um comando de inicialização em segundo plano; a verificação do executável e do download foi feita pelo modo de diagnóstico, sem essa ação de interface. macOS e Linux não foram validados. A versão inicial não tem assinatura Authenticode configurada.
