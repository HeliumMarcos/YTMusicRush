# Plano de melhorias — YTMusicRush

Planejamento de 28 de outubro de 2026. Entregas por etapa, com testes e instalador versionado. A etapa 1 foi entregue com integridade da fila e identidade azul. A etapa 2 foi concluída em 1.3.1; a etapa 3 está implementada para 1.3.2 com revisão manual de NVDA pendente; etapas 4 a 8 permanecem planejadas.

| Etapa | Prioridade | Entrega | Critério para concluir | Estado |
|---|---|---|---|---|
| 1 — Base confiável + identidade azul | Crítica | Separar fila recuperável do histórico; preservar pendentes e falhas mesmo sem histórico e acima de 100 concluídos; salvar transições e progresso sem adiamento contínuo; recuperar pausados ao reabrir; corrigir thumbnails, durações longas, idade e limpeza de falhas; aplicar azul ao app, ícones e extensão. | Regressões automatizadas, leitura dos arquivos antigos, fila e ordem preservadas, temas claro/escuro revisados, teste da extensão e instalador. | Concluída em 1.2.0 |
| 2 — Recuperação e manutenção do motor | Alta | Diagnóstico por ferramenta; atualização assistida do yt-dlp com origem/hash verificados, troca apenas sem downloads e rollback; erros com ações específicas; abrir origem/copiar link/copiar diagnóstico; distinguir fila cheia de duplicata; diagnósticos de conexão da extensão. | Falhas simuladas de rede, disco, login, idade e atualização; uma atualização inválida não substitui o motor funcional. | Concluída em 1.3.1 |
| 3 — Acessibilidade + layout compacto | Alta | Layout adaptado a 640/880/1220 DIPs; preservar a densidade compacta e fontes da 1.3.1, conforme correção do proprietário; áreas da barra de 40 × 32 DIPs; ícones vetoriais consistentes; teclado, foco e nomes contextualizados; indicadores de estado acessíveis; tokens de tipografia/espaçamento/raio; Light/Dark/Seguir sistema. | Sem cortes a 100/150/200%; teclado completo, NVDA e contraste revisados nos dois temas; capturas dos estados vazio/carregando/erro. | Implementada em 1.3.2; revisão NVDA pendente |
| 4 — Gestão e desempenho da fila | Média | Filtros de aguardando/baixando/pausados/falhas/concluídos; pesquisa e ordenação; seleção múltipla; pausar/retomar/repetir/remover em massa; desfazer limpeza; itens virtualizados e atualização por ID; resumo global de progresso e notificações de sucesso/falha agrupadas. | Centenas de itens sem bloquear a UI; seleção preservada em atualizações; ações em massa afetam apenas os itens escolhidos; benchmark de CPU/memória. | Planejada |
| 5 — Entrada rápida, playlists e biblioteca | Média | Perfis rápidos de qualidade/destino no cartão; prévia opcional de metadados com cancelamento; estado “Analisando link…”; lote de URLs; seleção de faixas de playlist com contagem, limite e itens indisponíveis; deduplicação da biblioteca; abrir arquivo. | Modo rápido continua curto; resultados antigos não substituem o link atual; contagens exatas de adicionados/ignorados; não sobrescrever arquivos sem escolha explícita. | Planejada |
| 6 — Áudio e metadados | Média | Preservar M4A/Opus original; MP3 continua padrão; capa, tags de título/artista/álbum, numeração de faixas e padrão de nomes; progresso de conversão/verificação separado e indeterminado quando não há total conhecido. | ffprobe valida cada formato; metadados verificados; qualidade informada sem prometer recuperar fidelidade inexistente na fonte. | Planejada |
| 7 — Integração e distribuição | Média/Baixa | Adicionar pelo Chrome em segundo plano com “Ver na fila”; onboarding e estado de conexão; verificar app fechado/aberto/atualizado; instalação/atualização de extensão; aviso de novas releases do app, download e atualização dentro do app com fechamento pelo instalador; consulta e atualização assistida de FFmpeg/ffprobe em conjunto; preservação dos atalhos/fixações; assinatura de código quando houver certificado; avaliar publicação na loja e compatibilidade de políticas antes de prometer distribuição. | Testes de handoff e atualização preservam fila/perfil, inclusive app aberto e fechamento forçado; documentação de ativação clara; builds reproduzíveis e hashes publicados. | Planejada |
| 8 — Expansões opcionais | Baixa | Canais/coleções após consolidar lotes; avaliar navegador integrado somente se a extensão não atender ao fluxo; outros sistemas após validar ferramentas e empacotamento. | Necessidade demonstrada e escopo próprio; não aumentar o custo do fluxo principal sem benefício medido. | Planejada |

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

## Atualização do aplicativo por releases — etapa 7

Solicitação adicional do proprietário; permanece planejada para a etapa 7, sem antecipar a implementação na etapa 2.

- Consultar releases estáveis do repositório `HeliumMarcos/YTMusicRush`, comparar com a versão instalada e avisar dentro do app. Oferecer **Baixar e atualizar** e **Agora não**, com progresso de download e erros acionáveis.
- Manter instaladores de cada entrega com incremento de revisão, por exemplo **1.3.0 → 1.3.1 → 1.3.2**, conforme preferência do proprietário. Centralizar a versão para evitar divergências entre app, extensão e nome do setup.
- Resolver acesso às releases privadas com autenticação do próprio usuário; não incluir token pessoal ou segredo no aplicativo ou na extensão. Conferir origem, tamanho e SHA-256 antes de executar o instalador; validar assinatura quando o projeto tiver certificado.
- O instalador deverá fechar o app aberto para atualizar. Primeiro solicitar salvamento da fila e encerramento normal; se não responder dentro do prazo, encerrar o processo para liberar os arquivos e instalar. Preservar preferências, histórico, MP3s e arquivos parciais recuperáveis; reabrir na nova versão após concluir.
- Permitir adiar quando houver transferências, informar que uma atualização iniciada pausa as tarefas e impedir novos downloads durante o fechamento. Não perder tarefas nem iniciar dois instaladores simultâneos.
- Validar: app aberto/fechado/sem resposta, transferências em curso, rede interrompida, pacote inválido, autenticação expirada, atualização repetida e falha durante a instalação. O aviso só aparece para versão mais recente e uma falha não é apresentada como atualização concluída.
## Atualização de FFmpeg e ffprobe — etapa 7

- Exibir versões instaladas e disponíveis de FFmpeg e ffprobe, com consulta e botão de atualização apenas quando houver uma versão mais recente. O diagnóstico das versões instaladas já pertence à etapa 2.
- Atualizar os dois executáveis como um conjunto da mesma distribuição oficial/confiável, conferindo origem, SHA-256, versão e execução de ambos; trocar apenas com fila em repouso e permitir restaurar o conjunto anterior se qualquer validação falhar.
- Manter preferências, tarefas e arquivos; validar interrupção de rede, disco cheio, um dos executáveis inválido e rollback sem misturar versões. A implementação dessa atualização foi adiada por solicitação do proprietário.

## Validação e entrega de cada etapa

1. Reproduzir o problema com dados isolados e testar o comportamento esperado.
2. Implementar somente o escopo da etapa; registrar decisões e pendências neste arquivo.
3. Executar testes pertinentes e revisar a UI renderizada, incluindo temas e extensão quando afetados.
4. Gerar instalador e ZIP, conferir hashes, publicar no repositório privado e preservar músicas/preferências na atualização.

Ao concluir uma etapa, apresentar ao proprietário o que foi feito, como foi verificado, os caminhos do instalador/release e o que ainda falta, identificando a próxima etapa.

Referências da análise: [4K Video Downloader](https://www.4kdownload.com/products/videodownloader-42), [Stacher](https://s7.stacher.io/), [Motrix — recuperação](https://motrix.app/manual/interface-overview/), [Avalonia — acessibilidade](https://docs.avaloniaui.net/docs/app-development/accessibility), [Avalonia — layouts](https://docs.avaloniaui.net/docs/layout/responsive-layouts). Este plano organiza as lacunas verificadas no código; não declara as etapas futuras implementadas.
