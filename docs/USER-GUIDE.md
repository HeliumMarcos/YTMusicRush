# Guia de uso do YTMusicRush

## Usar

Cole um link válido para iniciar o download: **Colou, baixou** vem ativado por padrão. Você pode desativá-lo nas configurações e usar **Baixar MP3** ou Enter. Também é possível arrastar o link para a janela. Quando o endereço contém vídeo e playlist, o app exibe a janela **O que você quer baixar?** antes de consultar a lista. **Só esta música** adiciona a faixa atual. **Playlist completa** abre uma revisão com até 100 faixas, com as disponíveis já selecionadas. Confirme em **Baixar seleção**. A pergunta também vale com início automático e pela extensão. Mixes preservam o vídeo de referência; se a lista falhar, o vídeo avulso continua disponível.

Novos downloads ficam em `Pasta escolhida/AAAA-MM-DD/`. Playlists recebem outra subpasta, `Nome da playlist [identificador]/`, para separar listas com nomes iguais. A data é fixada ao adicionar o lote; pausa, retomada e reinício preservam esse destino. Arquivos e tarefas antigos permanecem nas pastas anteriores.

- De 1 a 8 transferências simultâneas configuráveis (2 por padrão), com pausa, retomada, cancelamento e nova tentativa. Reduzir o limite preserva transferências já em andamento.
- Vídeos, Shorts, links curtos, mobile, YouTube Music e playlists de até 100 itens.
- Cole até 100 links de vídeos, um por linha, para adicionar um lote. Enter confirma; Shift+Enter acrescenta uma linha. O resultado informa adicionados, duplicatas, links inválidos e fila cheia. Playlists dentro de lotes são ignoradas com aviso; cole cada playlist separadamente para escolher as faixas.
- **Prévia** consulta título, artista, duração e miniatura sem iniciar o download. A análise pode ser cancelada, e trocar o link descarta o resultado anterior. O fluxo de colar e baixar um vídeo continua direto.
- Clique na qualidade no cartão para escolher o bitrate ou salvar um dos seis perfis rápidos de qualidade/pasta. O botão da pasta altera o destino dos próximos downloads diretamente; as tarefas já existentes mantêm suas escolhas.
- O índice da biblioteca evita repetir arquivos conhecidos que ainda existem, considerando vídeo, qualidade, pasta base e playlist. Permanece independente dos últimos 100 itens de histórico; não varre arquivos antigos sem registro. Playlists distintas podem receber cópias independentes da mesma música. Apagar ou mover o arquivo permite baixá-lo novamente.
- **Melhor disponível → MP3** pré-selecionado: seleciona a melhor fonte de áudio oferecida pelo YouTube e converte para MP3 VBR de alta qualidade (`--audio-quality 0`). Os bitrates fixos de 128, 192, 256 e 320 kbps continuam disponíveis. A conversão não aumenta a qualidade da fonte nem estabelece equivalência exata entre codecs.
- **M4A / AAC original** e **Opus original** em Configurações ou no menu rápido do cartão: selecionam a melhor faixa do codec escolhido e preservam o áudio sem recodificação. O contêiner pode mudar (ex.: WebM → Opus) para permitir um arquivo de áudio comum. Se o YouTube não oferecer aquele formato, o app informa a falha; não substitui silenciosamente por outro codec. “Original” se refere à faixa disponibilizada pelo YouTube.
- **Tags e nomes**: capa opcional quando disponível; título e artista fornecidos pelo YouTube, com canal/uploader como alternativa de artista; álbum original ou nome da playlist quando ausente; número da faixa na posição da playlist. Padrões de nome: título, artista - título ou número - título. O ID do vídeo e o modo de áudio permanecem no nome para evitar colisões. As preferências também fazem parte dos perfis rápidos.
- Finalização e verificação são estados separados, sem porcentagem inventada durante o pós-processamento. ffprobe confere codec e frequência nos originais antes da conclusão. O resumo das tags e da capa verificadas aparece na dica dos detalhes da música; capa ausente é informada. Opções de capa/nome valem para novas tarefas e não reescrevem arquivos já existentes; a biblioteca continua evitando downloads repetidos do mesmo formato/qualidade.
- Codec, bitrate aproximado e frequência da fonte aparecem no item após a identificação. Arquivos do modo VBR têm `[VBR]` no nome para não reutilizar um MP3 antigo de bitrate fixo.
- Fila reordenável por arraste ou Alt+↑/↓ na alça do item.
- Filtros de aguardando, em execução, pausados, falhas, concluídos e cancelados; pesquisa por título/artista (Ctrl+F), inclusive sem acentos, e ordenação por fila, data ou título. A ordenação da lista não altera a prioridade de execução; para reorganizar, escolha **Ordem da fila**.
- **Selecionar → Marcar visíveis** permite pausar, retomar, repetir ou remover registros em lote. A seleção acompanha o ID mesmo com progresso, rolagem e filtros; o contador informa os selecionados fora do filtro. Remover interrompe as tarefas escolhidas e preserva seus arquivos. **Concluir seleção** ou Esc desmarca os itens.
- **Desfazer limpeza** restaura a última limpeza de concluídos na sessão atual. A lista virtualizada mantém somente os cartões próximos à área visível; o resumo mostra tarefas por estado e o progresso médio dos pendentes (sem estimar tamanho de arquivos desconhecidos).
- Pasta escolhida pelo seletor do sistema, filtros e histórico persistente.
- Temas Escuro, Claro e Seguir sistema, prévia imediata nas configurações, feedback visual e notificações de conclusão/falha agrupadas em janelas de 2,5 segundos. A preferência de notificações controla os avisos nativos; o feedback no app permanece visível.
- Janela a partir de 640 px, mantendo a densidade compacta, com ícones vetoriais e barra de título alinhada. Ctrl+L foca o link; Ctrl+, abre configurações; Esc fecha o painel sem salvar; Tab/Shift+Tab percorrem os controles com foco visível.
- **Configurações → Ferramentas e diagnóstico** mostra versões e falhas individuais de yt-dlp, FFmpeg, ffprobe e Node. Consulte a versão estável do yt-dlp e instale quando for mais nova; a troca exige fila em repouso e verifica origem, SHA-256 e execução. **Restaurar motor anterior** desfaz a última atualização verificada.
- Menu **⋯** em cada música: abrir o MP3 no aplicativo padrão, abrir no YouTube, copiar link e copiar diagnóstico com dados de acesso omitidos. Falhas oferecem ações de recuperação; fila cheia é diferenciada de link duplicado.
- Importação automática das preferências e do histórico da versão Electron anterior, sem mover seus MP3s.

## Botão Baixar MP3 no Chrome

O instalador inclui a extensão. Abra **Configurações → Extensão do Chrome → Abrir pasta da extensão** no app. No Chrome, digite `chrome://extensions`, ative o **Modo do desenvolvedor**, clique em **Carregar sem compactação** e selecione a pasta aberta pelo aplicativo. Recarregue o YouTube: o botão **Baixar MP3** aparece acima do vídeo, à direita e envia a música para a fila.

A extensão é distribuída localmente, fora da Chrome Web Store. O clique usa as preferências salvas no aplicativo. Veja [instruções e funcionamento](CHROME-EXTENSION.md).

Se o aplicativo estiver fechado, clicar em **Baixar MP3** na extensão abre sua janela e envia o link. Se já estiver em execução, o pedido reutiliza a instância existente; **Ver na fila** revela a janela quando você desejar. Endereços com vídeo e playlist abrem o aplicativo para sua escolha, sem enfileirar nada antes dela. Na primeira migração para 1.3.12, recarregue a extensão em `chrome://extensions` e as páginas do YouTube. Depois, mantendo o Modo do desenvolvedor ligado e a extensão carregada da pasta do app, as próximas atualizações do instalador são detectadas automaticamente. Consulte [Atualizações da extensão](EXTENSION-UPDATES.md).

## Atualizar

Em **Configurações → Atualizações do YTMusicRush**, consulte e baixe novas versões sem sair do app. A consulta ao abrir vem ativada. Releases privadas usam sua sessão local do GitHub CLI ou um token de leitura protegido pelo Windows. O pacote é validado antes da execução; a fila é pausada e salva, o instalador fecha o app e o reabre após concluir.

O aviso de atualização da tela principal também mostra barra e porcentagem do download, além de **Cancelar download**. Progresso e cancelamento são compartilhados com as configurações; enquanto aguarda a resposta do servidor, a barra é indeterminada. Cancelamento ou falha permite tentar novamente pelo mesmo cartão.

**Ferramentas e diagnóstico** também consulta e atualiza FFmpeg/ffprobe como um conjunto, com SHA-256, teste de execução e restauração do conjunto anterior. A manutenção exige fila pausada. Veja [acesso, recuperação e detalhes das atualizações](UPDATES.md).

## Dados e arquivos

Ao atualizar, o instalador preserva atalhos existentes do menu Iniciar e da área de trabalho, mantendo caminho e metadados usados pelas fixações do Windows. Atalhos que já foram desafixados em versões anteriores precisam ser fixados novamente pelo usuário.

Tarefas pendentes e falhas são preservadas independentemente do histórico de concluídos. O limite de 100 registros vale somente para o histórico; ao reabrir, downloads interrompidos voltam pausados e podem ser retomados pelo aviso na tela. **Remover** retira um registro concluído, com falha ou cancelado. **Desfazer limpeza** restaura a última remoção individual ou limpeza de concluídos. Os arquivos de áudio permanecem no disco. O formato v3 de `library.json` lê os perfis anteriores automaticamente.

Preferências e histórico ficam em `%APPDATA%/YTMusicRush/`. MP3s ficam no destino escolhido. Desinstalar o programa preserva ambos. O app não lê cookies nem acessa contas de navegador. Salve conteúdos que você tenha autorização para baixar.

O código do projeto usa licença MIT. Ferramentas e bibliotecas mantêm suas próprias licenças, incluídas em `licenses/` na distribuição. Veja [licenças e fontes](../app/distribution/licenses/THIRD-PARTY.md). Windows x64 é a distribuição validada; os demais sistemas dependem de builds e ferramentas específicos.
