# Plano de melhorias — YTMusicRush

## Revisão 2.0.1 em Rust — estável

A migração da 1.3.14 para a 2.0.0 e o retorno foram exercitados em VM Windows. O teste revelou a dependência de OpenGL 2.0 da primeira pré-release. A revisão 2.0.1 usa wgpu com suporte a DirectX 12. A [validação do pacote](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/51364194932) confirmou a instalação limpa com Chromium e a troca direta da 1.3.14 para a 2.0.1 sem driver adicional, incluindo o retorno à versão anterior. A fila mantém a hierarquia compacta da 1.3.14, recupera o arraste entre faixas, a remoção em andamento, o progresso em pausa e a duração. A repetição evita duplicatas ativas. Os perfis e o histórico continuam no formato v3.

O desktop também recupera a entrada de links por arraste, notificações agrupadas, preferências com cancelamento, diagnóstico copiável e acesso opcional ao GitHub. Os testes locais cobrem downloads reais nos três formatos, retomada de transferência interrompida, seleção com faixas indisponíveis e recuperação da troca de ferramentas. A [matriz de validação](RUST.md) descreve os cenários, as diferenças visuais e os testes manuais pendentes. A [2.0.1](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v2.0.1) foi publicada como versão estável. A API pública de releases, o acesso ao instalador e as somas SHA-256 foram conferidos sem login.

## Geração 2.0.0 em Rust — pré-release

O aplicativo e o conector Windows foram reescritos em Rust, com fila virtualizada, processos de mídia, perfis, playlists, biblioteca v3 e atualizações. O empacotamento usa Cargo e NSIS. A extensão Chrome e as ferramentas de mídia externas foram mantidas. A [validação da migração](RUST.md) registra limites e critérios para promover uma versão estável.

## Histórico da série 1.x

Planejamento consolidado até a versão 1.3.14. Entregas por etapa, com testes e instalador versionado. Etapas 1 a 6 entregues; revisão principal da etapa 3 publicada em 1.3.7. Entregas principais da etapa 7 concluídas em 1.3.6, com FFmpeg/ffprobe incluídos atualizados para 9.0.2 em 1.3.8. Assinatura depende de certificado e a loja de preparação/revisão próprias. A etapa 8 continua opcional. Os instaladores são entregues para instalação manual, sem executá-los neste computador.

| Etapa | Prioridade | Entrega | Critério para concluir | Estado |
|---|---|---|---|---|
| 1 — Base confiável + identidade azul | Crítica | Separar fila recuperável do histórico; preservar pendentes e falhas mesmo sem histórico e acima de 100 concluídos; salvar transições e progresso sem adiamento contínuo; recuperar pausados ao reabrir; corrigir thumbnails, durações longas, idade e limpeza de falhas; aplicar azul ao app, ícones e extensão. | Regressões automatizadas, leitura dos arquivos antigos, fila e ordem preservadas, temas claro/escuro revisados, teste da extensão e instalador. | Concluída em 1.2.0 |
| 2 — Recuperação e manutenção do motor | Alta | Diagnóstico por ferramenta; atualização assistida do yt-dlp com origem/hash verificados, troca apenas sem downloads e rollback; erros com ações específicas; abrir origem/copiar link/copiar diagnóstico; distinguir fila cheia de duplicata; diagnósticos de conexão da extensão. | Falhas simuladas de rede, disco, login, idade e atualização; uma atualização inválida não substitui o motor funcional. | Concluída em 1.3.1 |
| 3 — Acessibilidade + layout compacto | Alta | Layout adaptado a 640/880/1220 DIPs; preservar a densidade compacta e fontes da 1.3.1, conforme correção do proprietário; áreas da barra de 40 × 32 DIPs; ícones vetoriais consistentes; teclado, foco e nomes contextualizados; indicadores de estado acessíveis; tokens de tipografia/espaçamento/raio; Light/Dark/Seguir sistema. | Sem cortes a 100/150/200%; teclado completo, NVDA e contraste revisados nos dois temas; capturas dos estados vazio/carregando/erro. | Concluída em 1.3.7, no escopo da revisão documentada |
| 4 — Gestão e desempenho da fila | Média | Filtros de aguardando/baixando/pausados/falhas/concluídos; pesquisa e ordenação; seleção múltipla; pausar/retomar/repetir/remover em massa; desfazer limpeza; itens virtualizados e atualização por ID; resumo global de progresso e notificações de sucesso/falha agrupadas. | Centenas de itens sem bloquear a UI; seleção preservada em atualizações; ações em massa afetam apenas os itens escolhidos; benchmark de CPU/memória. | Concluída em 1.3.3 |
| 5 — Entrada rápida, playlists e biblioteca | Média | Perfis rápidos de qualidade/destino no cartão; prévia opcional de metadados com cancelamento; estado “Analisando link…”; lote de URLs; seleção de faixas de playlist com contagem, limite e itens indisponíveis; organização automática em subpastas por dia e por nome da playlist; deduplicação da biblioteca; abrir arquivo. | Modo rápido continua curto; resultados antigos não substituem o link atual; contagens exatas de adicionados/ignorados; datas e playlists separadas, com destino preservado na retomada; não sobrescrever arquivos sem escolha explícita. | Concluída em 1.3.4 |
| 6 — Áudio e metadados | Média | Preservar M4A/Opus original; MP3 continua padrão; capa, tags de título/artista/álbum, numeração de faixas e padrão de nomes; progresso de conversão/verificação separado e indeterminado quando não há total conhecido. | ffprobe valida cada formato; metadados verificados; qualidade informada sem prometer recuperar fidelidade inexistente na fonte. | Concluída em 1.3.5 |
| 7 — Integração e distribuição | Média/Baixa | Adicionar pelo Chrome em segundo plano com “Ver na fila”; onboarding e estado de conexão; verificar app fechado/aberto/atualizado; instalação/atualização de extensão; aviso de novas releases do app, download e atualização dentro do app com fechamento pelo instalador; consulta e atualização assistida de FFmpeg/ffprobe em conjunto; preservação dos atalhos/fixações; assinatura de código quando houver certificado; avaliar publicação na loja e compatibilidade de políticas antes de prometer distribuição. | Testes de handoff e atualização preservam fila/perfil, inclusive app aberto e fechamento forçado; documentação de ativação clara; builds reproduzíveis e hashes publicados. | Entregas principais em 1.3.6; extensão local em 1.3.12; certificado/loja condicionais |
| 8 — Expansões opcionais | Baixa | Canais/coleções após consolidar lotes; avaliar navegador integrado somente se a extensão não atender ao fluxo; outros sistemas após validar ferramentas e empacotamento. | Necessidade demonstrada e escopo próprio; não aumentar o custo do fluxo principal sem benefício medido. | Adiada pelo proprietário; opcional |

Assinatura/certificado, eventual publicação na loja e etapa 8 adiados pelo proprietário para outra oportunidade. Correções do uso atual continuam independentes dessas expansões.

## Abrir o aplicativo fechado pela extensão — versão 1.3.11

- O conector deixa de passar `--background` ao iniciar o aplicativo fechado. O clique na extensão abre a janela normal, com ícone na barra de tarefas, e aguarda o canal ficar pronto antes de entregar o link.
- Com o aplicativo já em execução, o canal existente é reutilizado. Repetir o mesmo pedido não inicia outra instância nem duplica o processamento. A escolha de vídeo/playlist permanece preservada.
- Regressões cobrem início normal visível, início explícito em segundo plano, espera do canal, envio de vídeo/vídeo com playlist/ação de mostrar e reuso da instância. 198 testes .NET locais, incluindo ferramentas de áudio reais em loopback, e oito Node aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40995154163): 197 testes .NET e um ensaio de ferramentas locais explicitamente ignorado (aprovado localmente), oito Node e Chromium. Extensão empacotada aprovada em Chromium; conector responde 1.3.11. [Registro e escopo](validation/extension-startup-1.3.11.json).
- Instalador validado por integridade, extração e hashes dos 255 arquivos publicados; nove arquivos do ZIP correspondentes e FFmpeg/ffprobe 9.0.2 extraídos conferidos por hash/execução. Nenhum instalador executado; os cinco arquivos comparados da instalação existente mantiveram os hashes anteriores.
- Instalador local: `artifacts/release/YTMusicRush-1.3.11-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.11), com ZIP e SHA-256. Três assets remotos conferidos. Código do pacote: `ed8205e73cf83cee63ff6198abac0b960569a722`; SHA-256 do instalador: `fa96c053ea62f4330457e8dca9f12fafd1bad8fe30b40d874189609410718c34`. Instalação manual pelo proprietário. Expansões adiadas permanecem adiadas.

## Progresso no aviso de atualização — versão 1.3.10

- O aviso da tela principal mostra barra, porcentagem e **Cancelar download**, compartilhando os dados com as configurações. Indicação indeterminada enquanto aguarda resposta; a porcentagem acompanha os bytes recebidos. Ações de iniciar/adiar ficam ocultas durante a operação e retornam após cancelamento/falha. O aviso acompanha apenas a operação do aplicativo.
- Reiniciar a tentativa zera o progresso e descarta callbacks de operações anteriores/canceladas. Layout compacto preservado nos temas claro/escuro e em 640/1220 DIPs. Ensaios usam fluxo HTTP controlado e instalador fictício; nenhuma instalação é executada neste computador.
- 195 testes .NET locais, incluindo ferramentas de áudio reais em loopback, e oito Node aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40927618671): 194 testes .NET e um ensaio de ferramentas locais explicitamente ignorado (aprovado localmente), oito Node e Chromium. A extensão empacotada passou no Chromium e o conector responde 1.3.10. [Registro](validation/update-banner-1.3.10.json).
- Instalador validado por integridade, extração e hashes dos 255 arquivos publicados; nove arquivos do ZIP correspondentes e FFmpeg/ffprobe 9.0.2 extraídos conferidos por hash/execução. Nenhum instalador executado; os cinco arquivos comparados da instalação existente mantiveram os hashes anteriores.
- Instalador local: `artifacts/release/YTMusicRush-1.3.10-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.10), com ZIP e SHA-256. Três assets remotos conferidos. Código do pacote: `d95f13fa55a53a48dd39df58cacc776e35c49d0f`; SHA-256 do instalador: `5f69eeded1d6d4cdea892c79731c40d65a84ac8f23c25f5942f5e8c07068f242`. Instalação manual pelo proprietário. Expansões adiadas permanecem adiadas.

## Correção de vídeo com playlist — versão 1.3.9

- Endereços que contêm vídeo e playlist agora apresentam **Vídeo ou playlist?** imediatamente, inclusive com **Colou, baixou** ativado, prévia e envio pelo Chrome. A pergunta precede a análise da lista e qualquer transferência. **Só este vídeo** usa o endereço avulso; **Playlist** consulta até 100 faixas e mantém a confirmação da seleção.
- Preservado o vídeo de referência no endereço de playlists/Mixes. A consulta usa `--yes-playlist`; baixar o vídeo avulso remove a lista e continua com `--no-playlist`. Falha na consulta mantém a opção de escolher só o vídeo. Troca de link e cancelamento descartam a escolha anterior.
- Extensão transmite e valida vídeo e playlist da URL atual da aba, inclusive troca de lista sem mudar o vídeo. Pedido misto abre o app para a escolha e mostra **Escolher no aplicativo**; vídeos avulsos permanecem em segundo plano. Uma entrada diferente em edição não é sobrescrita.
- Cartão compacto, com foco na pergunta e cancelamento por Esc, conferido em 640/1220 DIPs, claro/escuro, sem ampliar os componentes existentes. Testes: 191 .NET locais e oito Node aprovados; Chromium confere o encaminhamento, navegação e posição. Consulta pública de metadados do link informado reconheceu **Mix - Music of Brazil**, com três faixas na amostra, sem baixar áudio. [Registro](validation/entry-1.3.9.json).
- [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40910762347): 190 testes .NET e um ensaio de ferramentas locais explicitamente ignorado (aprovado localmente), oito Node e Chromium. Extensão empacotada também conferida em Chromium; conector empacotado responde 1.3.9.
- Instalador conferido por integridade, extração e SHA-256: 255 arquivos idênticos à publicação e nove arquivos do ZIP da extensão correspondentes. FFmpeg/ffprobe 9.0.2 extraídos conferidos por hash e execução. Os cinco arquivos comparados da instalação existente permaneceram iguais; nenhum instalador executado.
- Instalador local: `artifacts/release/YTMusicRush-1.3.9-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.9), com ZIP e SHA-256. Três assets remotos conferidos por tamanho e digest. Código distribuído: `f9367d399cce9ee0d34511ef6f5305e9d6b9065c`; SHA-256 do instalador: `24bf3c8724b10dd094741928db2397ecc04cf9dff4bfd4a8f8a033f0dbce5e58`. Instalação manual pelo proprietário; depois, recarregar a extensão e o YouTube. As expansões adiadas permanecem adiadas.

## Manutenção das ferramentas da etapa 7 — versão 1.3.8

- FFmpeg e ffprobe incluídos no projeto atualizados de 8.1 para **9.0.2**, do mesmo pacote estável Gyan. Consulta da release e origem verificadas; SHA-256 do ZIP e de cada executável fixados em `app/distribution/tools/manifest.json`. Fonte correspondente e configuração da distribuição atualizadas nos avisos de terceiros.
- O cache do script de preparação acompanha a versão do manifesto; não usa mais nomes fixos da 8.1. Uma segunda restauração preservou hashes e datas dos dois executáveis já verificados.
- 181 testes .NET aprovados usando o par 9.0.2: conversão MP3, preservação dos pacotes AAC/Opus, tags, capas e validação por ffprobe exercitados com áudio sintético em loopback. [Áudio](validation/audio-1.3.8.json) e [versões/hashes](validation/tools-1.3.8.json). Sete testes Node e Chromium da extensão empacotada aprovados. Corrigida uma corrida do teste de **Ver na fila**, que agora aguarda a confirmação do conector antes de inspecionar o pedido; comportamento da extensão preservado. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40903557648), com o ensaio de áudio local explicitamente ignorado no CI e aprovado localmente.
- Instalador verificado por integridade e extração: 255 arquivos idênticos à publicação, incluindo manifesto, hashes e execução do par 9.0.2. Nove arquivos do ZIP da extensão e três assets remotos conferidos. Host empacotado responde 1.3.8. Nenhum instalador executado; os três binários principais e as duas ferramentas da instalação local mantiveram os hashes anteriores.
- Instalador local: `artifacts/release/YTMusicRush-1.3.8-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.8), ZIP e SHA-256. Código do pacote: `dd821693c0ca2b48e086e3d880f6688e0a4d2b4d`. SHA-256 do instalador: `cf8fc2f1e3ebbd04dc726bbf28199f1c3516a16ce3b33032838ad9f1ad4471d8`. A instalação é manual pelo proprietário.
- Escopo das etapas mantido: esta entrega atualiza as ferramentas incluídas. Assinatura depende de certificado, publicação na loja de preparação/revisão e etapa 8 continua opcional.

## Conclusão da revisão da etapa 3 — versão 1.3.7

- Revisão dos fluxos principais com NVDA 2026.3 portátil, Visualizador da Fala em português, em uma janela nativa com os controles de produção e perfil fictício isolado. Temas claro/escuro, nomes e estados das preferências, campo de link, pesquisa, seletor, menu da música e ações da fila conferidos. Não é uma certificação de todas as combinações de leitor/voz/hardware; síntese audível e Braille não foram avaliados. [Escopo e roteiro](ACCESSIBILITY.md).
- Corrigidos Enter para envio, Shift+Enter para outra linha e Ctrl+V respeitando **Colou, baixou**, interceptando o teclado antes do editor multilinha. Entrada inválida recebe foco na mensagem de erro e orientação de Ctrl+L para corrigir o link; retorno conferido com NVDA.
- Esc fecha primeiro a lista aberta, preserva o painel e a edição e devolve o foco ao seletor; um segundo Esc fecha configurações. O menu da música fica ancorado ao próprio botão, inclusive por teclado, sem seguir o mouse. Ações de recuperação anunciam música e mensagem de erro, acompanhando alterações dos metadados.
- 181 testes .NET locais, incluindo motor real em loopback; sete testes Node e Chromium aprovados. Regressões incluem teclado efetivo, foco, erro, menus, densidade compacta, contraste, temas e escalas. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40901050822): 180 testes .NET aprovados e o ensaio de ferramentas locais explicitamente ignorado (aprovado localmente), além de Node/Chromium. [Registro de validação](validation/accessibility-1.3.7.json).
- Instalador NSIS passou no teste de integridade e na extração: 254 arquivos idênticos à publicação, todos conferidos por SHA-256. Os nove arquivos do ZIP da extensão também correspondem à cópia publicada. Host nativo empacotado respondeu 1.3.7 e a extensão empacotada passou em Chromium. Nenhum instalador foi executado; os hashes dos três arquivos principais da instalação 1.3.6 permaneceram iguais, conforme preferência registrada em `AGENTS.md`.
- Instalador local: `artifacts/release/YTMusicRush-1.3.7-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.7), com ZIP e SHA-256. Três assets remotos conferidos por tamanho e digest. Código do pacote: `74faca8fe64af92c9a6ad595465133e90df223f9`. SHA-256 do instalador: `15485c2fabd370a99c3d8e838ead4407378bcb2f16694dbeb905ed6337cb283b`. Instalação e atualização no computador ficam para execução manual pelo proprietário; o código do instalador permanece o validado em 1.3.6.
- Restam certificado/assinatura e eventual preparação/publicação na loja; etapa 8 permanece opcional, sem necessidade demonstrada para navegador integrado ou outros sistemas.

## Entrega da etapa 7 — versão 1.3.6

- Consulta de releases estáveis do repositório privado, aviso adiável, download interno e verificação de origem/tamanho/SHA-256 antes de iniciar o instalador. A fila continua trabalhando durante o download do pacote; é pausada e salva antes da instalação. O instalador identifica o processo da instalação, solicita encerramento e pode forçá-lo após o prazo, reabrindo ao concluir.
- Acesso via sessão local do GitHub CLI ou token de leitura protegido pelo Windows para o usuário atual. Credenciais não acompanham app/extensão nem são enviadas aos hosts de redirecionamento. Consulta ao abrir vem ativada; pode ser desligada.
- FFmpeg e ffprobe consultados/atualizados juntos a partir da distribuição estável Gyan, com hash e execução de ambos verificados. Troca exige fila parada; cópia anterior e registro de transação permitem restauração e recuperação de interrupções. Arquivos de backup inválidos/alterados são rejeitados antes de execução.
- Chrome adiciona em segundo plano e oferece **Ver na fila** após confirmar o pedido. Abrir o atalho também revela uma instância existente. Versão centralizada em `app/Directory.Build.props` para app, rodapé, host, setup e extensão distribuída.
- Validação: 174 testes .NET locais, incluindo áudio sintético com ferramentas reais, pacotes inválidos, autenticação, recuperação de transações, salvamento da fila antes de executar o instalador e layout compacto claro/escuro em 640/1220 DIPs. Sete testes Node e fixture Chromium aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40885544930); o teste de ferramentas locais é explicitamente ignorado no CI e aprovado localmente. Consulta/download reais da release privada 1.3.5 validados antes da nova publicação; FFmpeg/ffprobe 9.0.2 instalados e revertidos em pasta isolada, com hashes anteriores idênticos. [Registro da verificação](validation/updates-1.3.6.json).
- Instalador NSIS validado e conferido com o app aberto/responsivo (cerca de 8 s) e com uma instância isolada suspensa para simular falta de resposta (cerca de 24 s): fechamento normal/forçado, reabertura, tarefa pausada, preferências, três atalhos (conteúdo e datas) e identidade do menu Iniciar preservados. Reinstalação com app fechado conferiu 12 arquivos por hash e perfil byte a byte. As verificações de atalhos não equivalem à inspeção visual de todas as variantes de fixação do Windows.
- Corrigida a reabertura da janela em segundo plano para não ocultá-la/reinicializar a fila novamente. Janela real permaneceu oculta no início e foi revelada pela instância/atalho existente. Host nativo e extensão instalada conectaram como 1.3.6 em Chromium temporário, sem perfil pessoal do navegador.
- Instalador: `artifacts/release/YTMusicRush-1.3.6-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.6), ZIP e SHA-256. Três assets remotos conferidos por tamanho e digest. Código do pacote: `578f0aee03e5ed9a376d4e632c20b0d78e22dea8`. A reinstalação completa repõe as versões de ferramentas incluídas no pacote; consulte-as novamente após reinstalar.
- [Guia de atualizações e avaliação da loja](UPDATES.md). Certificado de assinatura não disponível; assinatura permanece condicionada ao certificado. Distribuição local da extensão mantida após avaliação das políticas; publicação na loja exigirá preparação e revisão próprias.
- Pendências após esta etapa: revisão manual com NVDA (etapa 3), certificado/publicação na loja quando viáveis e expansões opcionais (etapa 8).

## Entrega da etapa 6 — versão 1.3.5

- MP3/VBR permanece padrão. Opções M4A/AAC e Opus originais usam a melhor faixa daquele codec, com cópia do áudio pelo extrator; não há fallback para codec diferente ou bitrate/frequência impostos. Contêiner e metadados podem mudar, sem mudar os pacotes de áudio. Formato indisponível oferece mensagem para escolher outra opção e adicionar novamente.
- Capa opcional (ativada para novas tarefas), conversão da imagem para JPEG quando necessário, tags de título/artista da fonte (canal/uploader como alternativa), álbum da fonte ou nome da playlist e posição original da faixa na playlist. Padrões de nome predefinidos: título, artista - título ou número - título; ID e modo de áudio sempre preservados no nome. Faixas avulsas sem álbum conhecido não recebem um álbum inventado.
- Formato/capa/numeração/nomes nas preferências e nos perfis rápidos. Novas tarefas capturam as escolhas; tarefas antigas mantêm parâmetros, destino e nomes anteriores. Alterações não reescrevem arquivos existentes. A deduplicação distingue os formatos; continua impedindo repetição do mesmo formato/qualidade mesmo se apenas a opção de capa ou nome mudar.
- Estados de finalização e verificação separados, indeterminados. ffprobe valida cada codec e frequência dos originais antes da conclusão; tags e capa detectadas ficam no resumo acessível/dica dos detalhes da faixa. Se a capa não veio da fonte, o resumo indica indisponibilidade. Abrir arquivo aceita MP3/M4A/Opus e mantém a validação do destino.
- Validação local: 147 testes .NET, incluindo motor real com áudio sintético servido apenas em loopback. MP3, M4A e Opus com título, artista, álbum com caracteres especiais, faixa e capa conferidos por ffprobe. Hashes dos pacotes AAC/Opus idênticos antes/depois, registrados em [audio-1.3.5.json](validation/audio-1.3.5.json). Sem a variável `YTMUSICRUSH_AUDIO_TOOLS`, o teste de ferramentas reais é explicitamente ignorado; os demais testes continuam independentes das ferramentas. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40876443961): 146 testes .NET e um ignorado; seis testes Node e Chromium aprovados. UI renderizada nos dois temas e em 640/1220 DIPs, mais regressões de teclado/DPI/densidade.
- Instalador NSIS validado; atualização local para 1.3.5 com 12 hashes de arquivos conferidos, perfil inalterado, conteúdo/datas dos três atalhos e identidade do menu Iniciar preservados. Host nativo e extensão instalada conectaram como 1.3.5 em Chromium temporário. Instalador: `artifacts/release/YTMusicRush-1.3.5-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.5) com ZIP e SHA-256. Código do pacote: `0e248b0aa81f09564d7803c0b1fa843b31eafefb`.
- Próxima etapa: 7 (atualizações do app e FFmpeg/ffprobe, integração e distribuição). Revisão manual com NVDA da etapa 3 e expansões opcionais da etapa 8 continuam pendentes.

## Entrega da etapa 5 — versão 1.3.4

- Destino diário `AAAA-MM-DD`, definido pela data local ao adicionar a tarefa/lote. Playlist recebe `Nome [hash do ID]`, com sanitização e limite de nome; listas homônimas não se misturam. Data, raiz, playlist e modo de saída são persistidos; tarefas antigas mantêm destino e nomes anteriores. Novos MP3s fixos incluem o bitrate no nome para evitar reutilizar outra qualidade no mesmo dia.
- Seleção explícita das primeiras 100 faixas da playlist, com contagem de marcadas e indisponíveis identificadas; consulta limitada a 101 entradas para detectar listas maiores. Disponibilidade não informada pelo YouTube só poderá ser confirmada no download. Nada é enfileirado antes da confirmação; **Só esta música** permanece disponível quando o link contém um vídeo.
- Prévia opcional de título/artista/duração/thumbnail, sem transferência de áudio; estado de análise e cancelamento. Trocar o link cancela a consulta anterior, e respostas antigas não substituem a entrada atual. O modo padrão de colar e baixar vídeo avulso continua direto.
- Lotes de até 100 links, um por linha, com totais de adicionados, duplicados, existentes na biblioteca, inválidos, indisponíveis e fila cheia. Playlists no lote são ignoradas com aviso para seleção separada. Enter confirma, Shift+Enter adiciona uma linha.
- Preferências rápidas de qualidade e até seis perfis de qualidade/pasta no menu do cartão, com alteração direta de destino e persistência. As tarefas existentes mantêm seus parâmetros. Menu da música permite abrir o MP3 no aplicativo padrão.
- Índice persistente de arquivos conhecidos, independente do limite/opção do histórico. Só evita nova transferência quando o arquivo ainda existe e vídeo, qualidade, raiz e playlist correspondem; não varre coleções antigas sem registro. Playlists diferentes têm destinos e cópias independentes, inclusive se pendentes simultaneamente. Limpeza de registros não apaga os arquivos.
- Correção adicional solicitada: seletores de filtro/ordenação/qualidade/perfis com fundo, texto, borda, seta, cantos, menu, hover, seleção, foco e estado desativado coerentes com os temas. Mantidos 32 DIPs nos filtros e a densidade compacta da interface. Os testes de UI compartilham coleção serial para evitar conflito entre renderizadores headless.
- Validação: 138 testes .NET e seis Node aprovados; Chromium verifica a extensão. [CI do código distribuído](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40873226210) aprovado. Casos incluem meia-noite durante um lote, reinício, nomes inválidos/homônimos, deduplicação, seleção parcial, resultados fora de ordem/cancelados, perfis, temas e layout compacto. FFmpeg converteu áudio sintético local para MP3 em subpastas, validado por ffprobe; identificação de links e filas são exercitadas com dados controlados. Filtro fechado e aberto e campos de qualidade/perfis conferidos na janela real com perfil isolado; superfície do menu rápido também coberta por teste de tema.
- Instalador NSIS validado; atualização local para 1.3.4 com 12 hashes de arquivos conferidos, perfil inalterado, conteúdo/datas dos três atalhos e identidade do menu Iniciar preservados. Host nativo e extensão instalada conectaram como 1.3.4 em Chromium temporário. Instalador: `artifacts/release/YTMusicRush-1.3.4-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.4) com ZIP e SHA-256. Código do pacote: `02beeb8e52b8fd7ee6b0645458bcafc1b65836bc`.
- Próxima etapa: 6 (áudio e metadados); NVDA da etapa 3 e atualizações do app/FFmpeg/ffprobe da etapa 7 permanecem pendentes. A etapa 8 continua opcional.

## Entrega da etapa 4 — versão 1.3.3

- Filtros por estado com contagem, pesquisa por título/artista sem diferenciar caixa ou acentos (Ctrl+F), ordenação por fila/data/título e estado vazio com ação para limpar filtros. A ordenação visual não altera a prioridade da fila; arrastar e Alt+↑/↓ exigem **Ordem da fila**.
- Modo de seleção com checkboxes no espaço das alças, marcar visíveis, desmarcar e concluir/Esc. Marcações são preservadas por ID no progresso, na reciclagem dos cartões e na mudança de filtro; o contador explicita os itens selecionados fora do filtro. Pausar/retomar/repetir/remover em lote afetam somente os IDs selecionados; estados incompatíveis, duplicatas e capacidade são respeitados.
- Remover atua nos registros e interrompe os processos correspondentes, sem apagar MP3s ou parciais. **Desfazer limpeza** restaura a última limpeza de concluídos durante a sessão e preserva tarefas adicionadas depois. Transições de ações em lote são persistidas imediatamente.
- Virtualização com viewport limitada, atualização por dicionário de IDs e eventos de UI agrupados. O progresso não refaz a coleção visual nem as notificações de metadados inalterados. Cabeçalho, fontes e altura das músicas permanecem compactos.
- Resumo por estado, velocidade agregada e progresso médio explicitamente identificado. Conclusões e novas falhas são agrupadas em janelas fixas de 2,5 segundos; falhas antigas não geram avisos ao reabrir. A preferência de notificações nativas é respeitada.
- Validação: 118 testes .NET e seis Node aprovados; Chromium aprova posição e navegação SPA da extensão. [CI do código distribuído](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/40851886423) aprovado. Ensaio headless em 640/1220 DIPs, claro/escuro, com 1.000 registros, rolagem até o fim e 20 ciclos de pesquisa: 5–7 cartões materializados, cerca de 0,3–0,6 s no conjunto, CPU de processo de cerca de 0,4–0,7 s e variação de memória privada de cerca de 11–38 MB. São medidas locais de renderização/teste, não um limite garantido de consumo em produção. Na janela nativa com perfil isolado: Ctrl+F, pesquisa, seleção e habilitação contextual das ações conferidos. O teste adicional de download real do YouTube foi bloqueado pela revisão automática do ambiente; os testes de fila usam processos e arquivos controlados.
- Instalador passou na verificação do arquivo NSIS; atualização local para 1.3.3 com 12 hashes de arquivos conferidos, perfil inalterado, conteúdo/datas dos três atalhos e identidade do menu Iniciar preservados. Extensão instalada conectou ao host nativo 1.3.3 em Chromium temporário, sem usar o perfil pessoal do navegador. Instalador: `artifacts/release/YTMusicRush-1.3.3-win-x64-Setup.exe`; [release privada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.3), ZIP e SHA-256. Código do pacote: `a9b0021cb754abc19ae5178857c4b11398b56484`.
- Próxima etapa: 5, incluindo a organização por dia e playlist descrita abaixo. A revisão manual com NVDA da etapa 3 continua pendente; FFmpeg/ffprobe e atualização interna do app permanecem na etapa 7.

## Entrega da etapa 3 — versão 1.3.2

- Barra de título com ícones vetoriais de 16 px, botões de 40 × 32 DIPs, hover de fechamento vermelho, foco visível e ícone/descrição alternando entre maximizar e restaurar. Região nativa para arrastar e gestão de janela.
- Layout de 640/880/1220 DIPs, margens adaptativas, entrada empilhada nas janelas compactas, status e ações das músicas na mesma linha em janelas largas, rolagem vertical e painel de configurações ajustado à janela.
- Mantidas tipografia, cabeçalho de 86 DIPs, cartão de download de até 192 DIPs e músicas de até 104 DIPs, próximos à versão 1.3.1. A preferência por densidade compacta substitui a ampliação visual inicialmente proposta; testes impedem nova expansão dos blocos.
- Temas Escuro/Claro/Seguir sistema, prévia imediata e descarte ao fechar sem salvar. Rótulos do campo, nomes das músicas nas ações/progresso e estados em texto.
- Ctrl+L foca o link; Ctrl+, abre configurações; Tab/Shift+Tab ficam no painel; Esc fecha e devolve o foco. Progresso de preparação/conversão é indeterminado.
- Validação automatizada em três larguras e escalas de 100/150/200%, contraste, teclado e automation peers; conferência da janela real via UI Automation. Revisão de fala e navegação com NVDA ainda pendente (não instalado no ambiente), portanto o critério manual da etapa não está concluído.

## Entrega da etapa 2 — versão 1.3.1

Concluída: 90 testes .NET, seis testes Node, Chromium, atualização/rollback reais do motor, download real e atualização local do instalador com atalhos/perfil preservados. Release privada publicada. Próxima entrega: etapa 3 (acessibilidade e layout compacto).

- Diagnóstico individual das quatro ferramentas; consulta da versão estável do yt-dlp, comparação com a instalada e atualização assistida com SHA-256 oficial, verificação de execução, exclusão mútua com a fila e rollback.
- Erros específicos com ações de recuperação, menu de origem/link/diagnóstico, dados de acesso omitidos e distinção entre duplicata e fila cheia.
- Diagnóstico de conexão da extensão e simultaneidade configurável de 1 a 8 (2 por padrão), antecipada por solicitação do proprietário. A redução preserva transferências em andamento.
- Instalador preserva atalhos existentes para evitar perder fixações do Windows; correção antecipada da etapa 7.
- Atualização do aplicativo e manutenção assistida de FFmpeg/ffprobe continuam planejadas para a etapa 7.

## Ajustes solicitados antes da etapa 2 — versão 1.3.0

- Botão da extensão compacto acima do vídeo e à direita; marca à esquerda. Navegação pelas recomendações passa a validar o endereço atual da aba.
- Melhor fonte do YouTube convertida para MP3 VBR de alta qualidade como opção padrão; presets fixos continuam disponíveis. Exibição das características da fonte, sem equivalência exata entre codecs.
- **Colou, baixou** ligado por padrão, com possibilidade de desativar e persistir a escolha. A seleção de playlist continua explícita.
- Esses ajustes antecipam parte do fluxo de áudio; as demais entregas das etapas 2 a 8 continuam planejadas.

## Escopo da entrega 1.2.0

- `library.json` v3: `pendingJobs` independente de `historyJobs`; leitura compatível com v1/v2. Pendentes incluem falhas que ainda podem ser repetidas. Apenas concluídos/cancelados ficam sujeitos à opção de histórico e aos últimos 100 registros. A ordem visual é preservada.
- Nenhum arquivo MP3 é movido ou apagado pela mudança de armazenamento. Registros já perdidos por versões antigas não podem ser reconstruídos automaticamente.
- Salvamento imediato em alterações de composição/ordem/status; progresso limitado a um salvamento por janela de 500 ms sem reiniciar o relógio a cada evento; gravação temporária e substituição continuam atômicas.
- Recuperação retorna tarefas interrompidas pausadas; banner oferece retomada explícita. Desligar histórico não apaga tarefas pendentes nem falhas.
- “Limpar concluídos” preserva falhas para diagnóstico e nova tentativa.
- Moldura escura e gradiente azul baseados na referência enviada: `#009FF7` a `#0068C5`; símbolo interno de música e download do YTMusicRush. Ações com texto branco usam azul mais escuro para manter contraste. Erro e sucesso mantêm cores semânticas próprias.

## Organização dos downloads por dia e playlist — etapa 5

Solicitação originalmente adicionada apenas ao planejamento; implementada na etapa 5, versão 1.3.4.

- Criar automaticamente, dentro da pasta de destino escolhida, uma subpasta com a data local do computador no formato `AAAA-MM-DD` para os downloads de cada dia.
- Músicas avulsas ficam em `Pasta de destino/AAAA-MM-DD/Música.mp3`.
- Downloads de playlists recebem outra subpasta com o nome da playlist e identificador para evitar colisões: `Pasta de destino/AAAA-MM-DD/Nome da playlist [identificador]/Música.mp3`.
- Definir o destino ao iniciar a tarefa ou o lote da playlist e preservá-lo em pausas, retomadas e reinícios, inclusive após a meia-noite, para não espalhar os arquivos de um download já iniciado.
- Adaptar nomes de playlists aos limites e caracteres permitidos pelo Windows; distinguir playlists diferentes com o mesmo nome, sem misturar suas músicas ou sobrescrever arquivos.
- Preservar os arquivos já baixados nas pastas atuais. A organização passa a valer para novos downloads, sem mover a coleção existente automaticamente.
- Validar dias diferentes, mudança de data durante um lote, nomes repetidos/inválidos e retomada de downloads. A ação **Abrir pasta** de cada música deve abrir o destino efetivo do arquivo.

## Atualização do aplicativo por releases — etapa 7

Solicitação adicional do proprietário; implementada na etapa 7 (1.3.6), sem antecipar a implementação na etapa 2. Critérios e decisões preservados abaixo.

- Consultar releases estáveis do repositório `HeliumMarcos/YTMusicRush`, comparar com a versão instalada e avisar dentro do app. Oferecer **Baixar e atualizar** e **Agora não**, com progresso de download e erros acionáveis.
- Manter instaladores de cada entrega com incremento de revisão, por exemplo **1.3.0 → 1.3.1 → 1.3.2**, conforme preferência do proprietário. Centralizar a versão para evitar divergências entre app, extensão e nome do setup.
- Resolver acesso às releases privadas com autenticação do próprio usuário; não incluir token pessoal ou segredo no aplicativo ou na extensão. Conferir origem, tamanho e SHA-256 antes de executar o instalador; validar assinatura quando o projeto tiver certificado.
- O instalador deverá fechar o app aberto para atualizar. Primeiro solicitar salvamento da fila e encerramento normal; se não responder dentro do prazo, encerrar o processo para liberar os arquivos e instalar. Preservar preferências, histórico, MP3s e arquivos parciais recuperáveis; reabrir na nova versão após concluir.
- Permitir adiar quando houver transferências, informar que uma atualização iniciada pausa as tarefas e impedir novos downloads durante o fechamento. Não perder tarefas nem iniciar dois instaladores simultâneos.
- Validar: app aberto/fechado/sem resposta, transferências em curso, rede interrompida, pacote inválido, autenticação expirada, atualização repetida e falha durante a instalação. O aviso só aparece para versão mais recente e uma falha não é apresentada como atualização concluída.
## Atualização de FFmpeg e ffprobe — etapa 7

- Exibir versões instaladas e disponíveis de FFmpeg e ffprobe, com consulta e botão de atualização apenas quando houver uma versão mais recente. O diagnóstico das versões instaladas já pertence à etapa 2.
- Atualizar os dois executáveis como um conjunto da mesma distribuição oficial/confiável, conferindo origem, SHA-256, versão e execução de ambos; trocar apenas com fila em repouso e permitir restaurar o conjunto anterior se qualquer validação falhar.
- Manter preferências, tarefas e arquivos; validar interrupção de rede, disco cheio, um dos executáveis inválido e rollback sem misturar versões. Implementada na etapa 7 (1.3.6), após o adiamento solicitado pelo proprietário.

## Validação e entrega de cada etapa

1. Reproduzir o problema com dados isolados e testar o comportamento esperado.
2. Implementar somente o escopo da etapa; registrar decisões e pendências neste arquivo.
3. Executar testes pertinentes e revisar a UI renderizada, incluindo temas e extensão quando afetados.
4. Gerar instalador e ZIP, conferir arquivo/extração/hashes e publicar na release pública do repositório. Entregar o caminho para instalação manual pelo proprietário; não executar o instalador ou alterar a instalação deste computador, inclusive para testes, sem novo pedido explícito.

Ao concluir uma etapa, apresentar ao proprietário o que foi feito, como foi verificado, os caminhos do instalador/release e o que ainda falta, identificando a próxima etapa.

Referências da análise: [4K Video Downloader](https://www.4kdownload.com/products/videodownloader-42), [Stacher](https://s7.stacher.io/), [Motrix — recuperação](https://motrix.app/manual/interface-overview/), [Avalonia — acessibilidade](https://docs.avaloniaui.net/docs/app-development/accessibility), [Avalonia — layouts](https://docs.avaloniaui.net/docs/layout/responsive-layouts). Este plano organiza as lacunas verificadas no código; não declara as etapas futuras implementadas.

## Atualização local da extensão — versão 1.3.12

- Etapa 7: detectar o pacote local após instalar/atualizar o app, aguardar pedidos pendentes e restaurar o botão em abas existentes. ID preservado, sem CRX, chave privada ou código remoto. [Preparação única e limites](EXTENSION-UPDATES.md).
- 198 testes .NET locais (incluindo áudio real), 12 Node e ensaios Chromium aprovados. [CI aprovado](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/41073764300): 197 .NET aprovados e um ensaio com ferramentas locais explicitamente ignorado, aprovado localmente; 12 Node e dois ensaios Chromium. [Registro](validation/extension-updates-1.3.12.json).
- Instalador validado por integridade, extração e hashes dos 257 arquivos publicados; 11 arquivos do ZIP correspondentes, sem chave privada. Par FFmpeg/ffprobe 9.0.2 conferido por hash/execução. Nenhum instalador executado; os cinco arquivos comparados da instalação existente permaneceram iguais.
- Instalador local: `artifacts/release/YTMusicRush-1.3.12-win-x64-Setup.exe`; [release privada publicada](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.12), com ZIP e SHA-256. Três assets remotos conferidos. Código do pacote: `c321d56f115bdbeff60269a592286c1fc1390516`; SHA-256 do instalador: `0dceff55687c00d4b8a6bc58d8377189cca73f31e5bc1708cc2fee686a59ee8a`.
- Primeira ativação e primeira migração continuam manuais; manter Modo do desenvolvedor ligado e a pasta fixa do app. Certificado/loja e etapa 8 permanecem adiados. Instalação manual pelo proprietário.

## Organização do repositório — novembro de 2026

- Raiz reduzida a 10 entradas. Código, testes e extensão ficam em app/; recursos de empacotamento, ferramentas e licenças de terceiros ficam em app/distribution/.
- Documentos de contribuição, conduta e segurança ficam em docs/. README mantém o banner e a captura recolhível.
- Caminhos de solução, projetos, scripts e workflows atualizados. Validação no GitHub com Node.js 24, build, testes .NET, testes da extensão e geração do instalador.
- Esta entrega organiza os arquivos do repositório. O plano de limpeza de código e medições permanece pausado.

A organização da raiz foi ajustada para sete entradas, com solução, SDK e licença em app/.

## Conector, atualizações públicas e fila — versão 1.3.13

- Etapa 4: remoção individual de registros concluídos, com falha ou cancelados, com opção de desfazer e preservação dos arquivos.
- Etapa 5: links com faixa e playlist ou Mix abrem um modal com foco de teclado. Ao escolher a playlist, a revisão abre com todas as faixas disponíveis selecionadas, até o limite de 100 faixas por análise.
- Etapa 7: conector de console dedicado e reparo do registro por usuário. O app consulta releases públicas anonimamente, baixa pelo endereço público e mantém a verificação de integridade.
- Ferramentas atualizadas para yt-dlp 2026.12.12, FFmpeg/ffprobe 9.1, Node.js 26.15.1 LTS, .NET 10.0.16 e NSIS 3.13. [Instalador e extensão da release](https://github.com/HeliumMarcos/YTMusicRush/releases/tag/v1.3.13).
- A primeira ativação do Chrome em um computador continua manual. Assinatura, publicação na loja e etapa 8 seguem adiadas.

## Contraste e prioridade visual da fila — versão 1.3.14

- Etapas 3 e 4: ações com rótulos, ícones e bordas nos temas claro e escuro. Os botões no item e o menu de três pontos ficam na mesma linha.
- Os itens em andamento ficam no topo. Em seguida vêm os trabalhos na fila, os demais estados e os concluídos. A opção de ordenação vale dentro de cada grupo.
- O controle Acesso opcional ao GitHub acompanha o tema do aplicativo nas configurações de atualização.
