# Plano de melhorias — YTMusicRush

Planejamento atualizado em 29 de outubro de 2026. Entregas por etapa, com testes e instalador versionado. Etapas 1, 2, 4, 5 e 6 entregues; etapa 3 implementada com revisão manual de NVDA pendente. Entregas principais da etapa 7 concluídas em 1.3.6; assinatura depende de certificado e a loja de preparação/revisão próprias. A etapa 8 continua opcional.

| Etapa | Prioridade | Entrega | Critério para concluir | Estado |
|---|---|---|---|---|
| 1 — Base confiável + identidade azul | Crítica | Separar fila recuperável do histórico; preservar pendentes e falhas mesmo sem histórico e acima de 100 concluídos; salvar transições e progresso sem adiamento contínuo; recuperar pausados ao reabrir; corrigir thumbnails, durações longas, idade e limpeza de falhas; aplicar azul ao app, ícones e extensão. | Regressões automatizadas, leitura dos arquivos antigos, fila e ordem preservadas, temas claro/escuro revisados, teste da extensão e instalador. | Concluída em 1.2.0 |
| 2 — Recuperação e manutenção do motor | Alta | Diagnóstico por ferramenta; atualização assistida do yt-dlp com origem/hash verificados, troca apenas sem downloads e rollback; erros com ações específicas; abrir origem/copiar link/copiar diagnóstico; distinguir fila cheia de duplicata; diagnósticos de conexão da extensão. | Falhas simuladas de rede, disco, login, idade e atualização; uma atualização inválida não substitui o motor funcional. | Concluída em 1.3.1 |
| 3 — Acessibilidade + layout compacto | Alta | Layout adaptado a 640/880/1220 DIPs; preservar a densidade compacta e fontes da 1.3.1, conforme correção do proprietário; áreas da barra de 40 × 32 DIPs; ícones vetoriais consistentes; teclado, foco e nomes contextualizados; indicadores de estado acessíveis; tokens de tipografia/espaçamento/raio; Light/Dark/Seguir sistema. | Sem cortes a 100/150/200%; teclado completo, NVDA e contraste revisados nos dois temas; capturas dos estados vazio/carregando/erro. | Implementada em 1.3.2; revisão NVDA pendente |
| 4 — Gestão e desempenho da fila | Média | Filtros de aguardando/baixando/pausados/falhas/concluídos; pesquisa e ordenação; seleção múltipla; pausar/retomar/repetir/remover em massa; desfazer limpeza; itens virtualizados e atualização por ID; resumo global de progresso e notificações de sucesso/falha agrupadas. | Centenas de itens sem bloquear a UI; seleção preservada em atualizações; ações em massa afetam apenas os itens escolhidos; benchmark de CPU/memória. | Concluída em 1.3.3 |
| 5 — Entrada rápida, playlists e biblioteca | Média | Perfis rápidos de qualidade/destino no cartão; prévia opcional de metadados com cancelamento; estado “Analisando link…”; lote de URLs; seleção de faixas de playlist com contagem, limite e itens indisponíveis; organização automática em subpastas por dia e por nome da playlist; deduplicação da biblioteca; abrir arquivo. | Modo rápido continua curto; resultados antigos não substituem o link atual; contagens exatas de adicionados/ignorados; datas e playlists separadas, com destino preservado na retomada; não sobrescrever arquivos sem escolha explícita. | Concluída em 1.3.4 |
| 6 — Áudio e metadados | Média | Preservar M4A/Opus original; MP3 continua padrão; capa, tags de título/artista/álbum, numeração de faixas e padrão de nomes; progresso de conversão/verificação separado e indeterminado quando não há total conhecido. | ffprobe valida cada formato; metadados verificados; qualidade informada sem prometer recuperar fidelidade inexistente na fonte. | Concluída em 1.3.5 |
| 7 — Integração e distribuição | Média/Baixa | Adicionar pelo Chrome em segundo plano com “Ver na fila”; onboarding e estado de conexão; verificar app fechado/aberto/atualizado; instalação/atualização de extensão; aviso de novas releases do app, download e atualização dentro do app com fechamento pelo instalador; consulta e atualização assistida de FFmpeg/ffprobe em conjunto; preservação dos atalhos/fixações; assinatura de código quando houver certificado; avaliar publicação na loja e compatibilidade de políticas antes de prometer distribuição. | Testes de handoff e atualização preservam fila/perfil, inclusive app aberto e fechamento forçado; documentação de ativação clara; builds reproduzíveis e hashes publicados. | Entregas principais concluídas em 1.3.6; certificado/loja condicionais |
| 8 — Expansões opcionais | Baixa | Canais/coleções após consolidar lotes; avaliar navegador integrado somente se a extensão não atender ao fluxo; outros sistemas após validar ferramentas e empacotamento. | Necessidade demonstrada e escopo próprio; não aumentar o custo do fluxo principal sem benefício medido. | Planejada |

## Entrega da etapa 7 — versão 1.3.6

- Consulta de releases estáveis do repositório privado, aviso adiável, download interno e verificação de origem/tamanho/SHA-256 antes de iniciar o instalador. A fila continua trabalhando durante o download do pacote; é pausada e salva antes da instalação. O instalador identifica o processo da instalação, solicita encerramento e pode forçá-lo após o prazo, reabrindo ao concluir.
- Acesso via sessão local do GitHub CLI ou token de leitura protegido pelo Windows para o usuário atual. Credenciais não acompanham app/extensão nem são enviadas aos hosts de redirecionamento. Consulta ao abrir vem ativada; pode ser desligada.
- FFmpeg e ffprobe consultados/atualizados juntos a partir da distribuição estável Gyan, com hash e execução de ambos verificados. Troca exige fila parada; cópia anterior e registro de transação permitem restauração e recuperação de interrupções. Arquivos de backup inválidos/alterados são rejeitados antes de execução.
- Chrome adiciona em segundo plano e oferece **Ver na fila** após confirmar o pedido. Abrir o atalho também revela uma instância existente. Versão centralizada em `Directory.Build.props` para app, rodapé, host, setup e extensão distribuída.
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
4. Gerar instalador e ZIP, conferir hashes, publicar no repositório privado e preservar músicas/preferências na atualização.

Ao concluir uma etapa, apresentar ao proprietário o que foi feito, como foi verificado, os caminhos do instalador/release e o que ainda falta, identificando a próxima etapa.

Referências da análise: [4K Video Downloader](https://www.4kdownload.com/products/videodownloader-42), [Stacher](https://s7.stacher.io/), [Motrix — recuperação](https://motrix.app/manual/interface-overview/), [Avalonia — acessibilidade](https://docs.avaloniaui.net/docs/app-development/accessibility), [Avalonia — layouts](https://docs.avaloniaui.net/docs/layout/responsive-layouts). Este plano organiza as lacunas verificadas no código; não declara as etapas futuras implementadas.
