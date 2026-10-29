# YTMusicRush 1.3.2 — Barra alinhada e interface adaptável

- Botões de minimizar, maximizar/restaurar e fechar com ícones vetoriais centralizados de 16 px, áreas uniformes de 48 × 40 px e feedback de hover/foco. O fechamento usa destaque vermelho; maximizar muda para o ícone de restaurar.
- Janela a partir de **640 px**: margens e campo de download se adaptam; as ações das músicas ficam em linha própria. Textos operacionais maiores, botões com áreas de clique de 40 px e tokens compartilhados de cores, tipografia e espaçamento.
- **Escuro, Claro e Seguir sistema**, com prévia imediata. Fechar as configurações sem salvar descarta a prévia.
- **Ctrl+L** foca o link; **Ctrl+,** abre configurações; **Esc** fecha e restaura o foco anterior. Tab e Shift+Tab permanecem no painel enquanto ele estiver aberto.
- Nomes acessíveis contextualizados por música, rótulo do campo, estados em texto e progresso indeterminado durante preparação/conversão.
- Mantidos os padrões **Colou, baixou**, melhor áudio disponível convertido para MP3 VBR e 2 downloads simultâneos, configuráveis de 1 a 8.

## Atualizar

Instale **YTMusicRush-1.3.2-win-x64-Setup.exe**. Preferências, fila e atalhos existentes são preservados. Recarregue a extensão em `chrome://extensions` e o YouTube se necessário. O ZIP da extensão também acompanha esta release.

**SHA256SUMS.txt** contém os hashes dos arquivos. Distribuição Windows x64, repositório privado e instalador sem assinatura digital.

## Validação e pendências

104 testes .NET, seis testes Node e Chromium; layouts renderizados em 640/880/1220 DIPs e 100/150/200%, nos dois temas. Barra e árvore de UI Automation conferidas na janela real. A revisão manual com NVDA da etapa 3 permanece pendente; não declaramos uma auditoria completa com leitor de tela.

Etapas 4–8 continuam no plano: gestão avançada da fila, biblioteca, formatos/metadados e distribuição. A atualização do app pelas releases e a atualização conjunta de FFmpeg/ffprobe permanecem na etapa 7.
