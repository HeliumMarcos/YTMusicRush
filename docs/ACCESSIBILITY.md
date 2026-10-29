# Acessibilidade — revisão 1.3.7

Revisão em Windows x64, em 29/10/2026. O fluxo principal foi conferido com NVDA 2026.3 portátil, sem instalar o leitor ou o YTMusicRush. A janela de revisão usa os mesmos controles do aplicativo, com perfil e músicas fictícias separados do perfil pessoal.

## Ajustes entregues

- **Enter** envia o campo do link; **Shift+Enter** acrescenta uma linha para lotes. **Ctrl+V** respeita a preferência **Colou, baixou**. O tratamento ocorre antes do comportamento padrão da caixa de texto multilinha.
- Ao falhar a validação, a mensagem recebe foco. O NVDA apresenta o erro e a orientação **Pressione Ctrl+L para corrigir o link**. O atalho devolve o foco ao campo e seleciona o texto.
- **Esc** fecha primeiro um seletor aberto nas configurações. Um segundo Esc fecha o painel, descarta a prévia e devolve o foco anterior. A edição não é descartada apenas por fechar a lista.
- O menu **Mais ações** fica junto ao botão da música, inclusive quando aberto com Espaço pelo teclado, sem depender da posição do mouse.
- A ação de recuperação informa o nome da música e a mensagem da falha. Mudanças de título/categoria atualizam esse contexto. Retomar, tentar novamente, cancelar e reordenar continuam identificando a música.
- Fontes, cabeçalho, cartão principal, músicas e botões da barra mantêm as dimensões compactas.

## Verificação com NVDA

Os anúncios foram conferidos visualmente no **Visualizador da Fala** do NVDA, em português. Foi usado o sintetizador silencioso para revisar a saída textual sem emitir áudio no computador; esta revisão não avalia naturalidade/pronúncia da voz ou dispositivos Braille.

| Fluxo | Resultado observado |
|---|---|
| Campo do link / Ctrl+L | Nome do campo, função de edição e instrução de entrada anunciados; foco retorna ao campo. |
| Ctrl+, / Tab / Shift+Tab | Abre configurações no botão de fechar; controles percorrem o painel com nomes e estados. |
| Formato, bitrate e padrão de nomes | Valor selecionado e estado marcado/recolhido/expandido disponíveis ao leitor. |
| Colou, baixou e opções de tags | Estado pressionado/não pressionado ou marcado anunciado. |
| Esc em seletor | Lista fecha; configurações permanecem abertas e o foco fica no seletor. |
| Link inválido / Enter | Erro recebe foco, com orientação para correção. Nenhum acesso ao YouTube é iniciado. |
| Fila com música pausada e falha | Ações anunciam título; recuperação também apresenta a mensagem de erro. |
| Menu por teclado | Menu aparece junto ao botão; Esc retorna à ação da música. |
| Tema claro/escuro | Janela e foco conferidos; contraste, escalas e densidade têm regressões automatizadas complementares. |

A revisão cobre esses fluxos. Não representa uma certificação universal de acessibilidade, todos os leitores de tela ou todas as combinações de voz e hardware. O motor de download foi exercitado separadamente com áudio sintético; os testes com NVDA não baixaram músicas reais.

## Regressões automatizadas

`AccessibilityTests` confere foco, nomes/descrições, menus, Escape, dimensões, temas, contraste e nove combinações de largura/escala. `EntryUiTests` exercita entrada real de teclado no backend Headless, incluindo Enter, Shift+Enter e Ctrl+V; arquivos/processos de download são controlados nos testes. A suíte local completa passou com 181 testes .NET, além de sete testes Node e Chromium.

Pacote NVDA obtido do [projeto oficial](https://github.com/nvaccess/nvda/releases/tag/release-2026.3), com SHA-256 `a8a87cb823da0c62cfbae4a444ae5ae238d54dc82ad6d46d3fdb3fef082799b2` e assinatura Authenticode válida de NV Access Limited. A cópia portátil e o perfil de teste ficam em `work/`, fora da distribuição do aplicativo. Consulte o [guia oficial do NVDA](https://api.nvaccess.org/documentation/userGuide.html) para os comandos do leitor e o visualizador.
