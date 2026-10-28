# YTMusicRush 1.2.0 — Etapa 1: fila confiável e identidade azul

Primeira entrega do plano de melhorias, com prioridade para a preservação das tarefas.

- Fila recuperável separada do histórico no armazenamento v3, com leitura dos perfis antigos.
- Pendentes e falhas sobrevivem mesmo com histórico desativado ou mais de 100 concluídos.
- Salvamento de transições de status e de progresso durante transferências contínuas.
- Aviso de tarefas recuperadas com ação para retomar; a retomada continua explícita.
- “Limpar concluídos” preserva falhas e tarefas pendentes.
- Atualização de thumbnails corrigida; durações longas mostram horas; restrição de idade classificada corretamente.
- Status de cada item e indicador de saúde das ferramentas mais claros.
- Novo ícone com moldura escura, fundo azul e símbolo de música/download. Cores de destaque azuis no app e na extensão.

O plano completo está em `docs/ROADMAP.md`. A atualização assistida do motor, acessibilidade/layout compacto, gestão em massa e recursos de biblioteca seguem nas próximas etapas.

## Instalar

Use **YTMusicRush-1.2.0-win-x64-Setup.exe**, com .NET, yt-dlp, FFmpeg, ffprobe, Node e extensão incluídos. O arquivo **SHA256SUMS.txt** contém os hashes do instalador e de **YTMusicRush-1.2.0-Chrome.zip**.

Após atualizar, recarregue a extensão em `chrome://extensions` e recarregue o YouTube. Para a primeira ativação, use “Carregar sem compactação” na pasta `%LOCALAPPDATA%\Programs\YTMusicRush\ChromeExtension`.

A instalação preserva músicas e preferências. A mudança não reconstrói registros que já tenham sido descartados por versões anteriores. Repositório e release privados, Windows x64; instalador sem assinatura digital.
