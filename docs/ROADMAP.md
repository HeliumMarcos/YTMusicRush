# Plano de melhorias — YTMusicRush

Planejamento de 28 de outubro de 2026. Entregas por etapa, com testes e instalador versionado. A primeira entrega cobre integridade da fila e identidade azul; as etapas seguintes permanecem planejadas.

| Etapa | Prioridade | Entrega | Critério para concluir | Estado |
|---|---|---|---|---|
| 1 — Base confiável + identidade azul | Crítica | Separar fila recuperável do histórico; preservar pendentes e falhas mesmo sem histórico e acima de 100 concluídos; salvar transições e progresso sem adiamento contínuo; recuperar pausados ao reabrir; corrigir thumbnails, durações longas, idade e limpeza de falhas; aplicar azul ao app, ícones e extensão. | Regressões automatizadas, leitura dos arquivos antigos, fila e ordem preservadas, temas claro/escuro revisados, teste da extensão e instalador. | Concluída em 1.2.0 |
| 2 — Recuperação e manutenção do motor | Alta | Diagnóstico por ferramenta; atualização assistida do yt-dlp com origem/hash verificados, troca apenas sem downloads e rollback; erros com ações específicas; abrir origem/copiar link/copiar diagnóstico; distinguir fila cheia de duplicata; diagnósticos de conexão da extensão. | Falhas simuladas de rede, disco, login, idade e atualização; uma atualização inválida não substitui o motor funcional. | Planejada |
| 3 — Acessibilidade + layout compacto | Alta | Layout adaptado a 640/880/1220 DIPs; textos operacionais maiores; áreas de interação de 36–44 DIPs; ícones vetoriais consistentes; teclado, foco e nomes contextualizados; indicadores de estado acessíveis; tokens de tipografia/espaçamento/raio; Light/Dark/Seguir sistema. | Sem cortes a 100/150/200%; teclado completo, NVDA e contraste revisados nos dois temas; capturas dos estados vazio/carregando/erro. | Planejada |
| 4 — Gestão e desempenho da fila | Média | Filtros de aguardando/baixando/pausados/falhas/concluídos; pesquisa e ordenação; seleção múltipla; pausar/retomar/repetir/remover em massa; desfazer limpeza; itens virtualizados e atualização por ID; resumo global de progresso e notificações de sucesso/falha agrupadas. | Centenas de itens sem bloquear a UI; seleção preservada em atualizações; ações em massa afetam apenas os itens escolhidos; benchmark de CPU/memória. | Planejada |
| 5 — Entrada rápida, playlists e biblioteca | Média | Perfis rápidos de qualidade/destino no cartão; prévia opcional de metadados com cancelamento; estado “Analisando link…”; lote de URLs; seleção de faixas de playlist com contagem, limite e itens indisponíveis; deduplicação da biblioteca; abrir arquivo. | Modo rápido continua curto; resultados antigos não substituem o link atual; contagens exatas de adicionados/ignorados; não sobrescrever arquivos sem escolha explícita. | Planejada |
| 6 — Áudio e metadados | Média | Preservar M4A/Opus original; MP3 continua padrão; capa, tags de título/artista/álbum, numeração de faixas e padrão de nomes; progresso de conversão/verificação separado e indeterminado quando não há total conhecido. | ffprobe valida cada formato; metadados verificados; qualidade informada sem prometer recuperar fidelidade inexistente na fonte. | Planejada |
| 7 — Integração e distribuição | Média/Baixa | Adicionar pelo Chrome em segundo plano com “Ver na fila”; onboarding e estado de conexão; verificar app fechado/aberto/atualizado; instalação/atualização de extensão; assinatura de código quando houver certificado; avaliar publicação na loja e compatibilidade de políticas antes de prometer distribuição. | Testes de handoff e atualização preservam fila/perfil; documentação de ativação clara; builds reproduzíveis e hashes publicados. | Planejada |
| 8 — Expansões opcionais | Baixa | Canais/coleções após consolidar lotes; avaliar navegador integrado somente se a extensão não atender ao fluxo; outros sistemas após validar ferramentas e empacotamento. | Necessidade demonstrada e escopo próprio; não aumentar o custo do fluxo principal sem benefício medido. | Planejada |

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

## Validação e entrega de cada etapa

1. Reproduzir o problema com dados isolados e testar o comportamento esperado.
2. Implementar somente o escopo da etapa; registrar decisões e pendências neste arquivo.
3. Executar testes pertinentes e revisar a UI renderizada, incluindo temas e extensão quando afetados.
4. Gerar instalador e ZIP, conferir hashes, publicar no repositório privado e preservar músicas/preferências na atualização.

Referências da análise: [4K Video Downloader](https://www.4kdownload.com/products/videodownloader-42), [Stacher](https://s7.stacher.io/), [Motrix — recuperação](https://motrix.app/manual/interface-overview/), [Avalonia — acessibilidade](https://docs.avaloniaui.net/docs/app-development/accessibility), [Avalonia — layouts](https://docs.avaloniaui.net/docs/layout/responsive-layouts). Este plano organiza as lacunas verificadas no código; não declara as etapas futuras implementadas.
