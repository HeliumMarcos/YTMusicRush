# YTMusicRush 1.3.0 — Melhor áudio e download ao colar

- **Melhor disponível → MP3** passa a ser a opção pré-selecionada. O app escolhe a melhor fonte disponível no YouTube e converte para MP3 VBR de alta qualidade, com qualidade 0 do yt-dlp/FFmpeg. O bitrate do MP3 varia conforme o conteúdo; não existe equivalência fixa entre o bitrate de Opus/AAC e MP3, e converter não recupera qualidade perdida.
- **Colou, baixou** ativado por padrão. Colar um link válido no campo inicia o download; playlists continuam exigindo a escolha entre a música e a coleção. As duas opções podem ser alteradas nas configurações, e a escolha é lembrada.
- Bitrates fixos de 128, 192, 256 e 320 kbps continuam disponíveis. Tarefas antigas preservam sua configuração de conversão.
- Os itens mostram codec, bitrate aproximado e frequência da fonte após a identificação. Arquivos do modo automático recebem `[VBR]` no nome para evitar reutilizar um MP3 antigo de bitrate fixo.

- Nome **YTMusicRush** à esquerda e botão **Baixar MP3** à direita, acima do vídeo.
- Conjunto alinhado à direita do player, com botão de 30 px e margem de 8 px até o vídeo.
- Posicionamento adaptado ao modo cinema, sem alterar a largura do vídeo; controles ocultos em tela cheia.
- Corrigida a rejeição do link após trocar de vídeo pelas recomendações laterais do YouTube. A extensão consulta o endereço atual da própria aba em vez de usar o endereço inicial do documento.
- A validação continua limitada ao YouTube e ao quadro principal. A permissão de host cobre apenas os mesmos endereços do YouTube onde o botão já aparece.

## Atualizar

Instale **YTMusicRush-1.3.0-win-x64-Setup.exe** e recarregue a extensão em `chrome://extensions`. Depois recarregue a página do YouTube. Se o Chrome solicitar acesso ao YouTube após atualizar as permissões, permita esse acesso para que a extensão confira o vídeo atual.

A extensão também está em **YTMusicRush-1.3.0-Chrome.zip**. A pasta instalada é `%LOCALAPPDATA%\Programs\YTMusicRush\ChromeExtension`; o ZIP requer o aplicativo instalado para enviar o download.

Perfis antigos sem a opção de qualidade automática passam a usá-la nos novos downloads. Uma escolha já salva de desativar **Colou, baixou** continua sendo respeitada; ligue a opção nas configurações quando necessário. Perfis novos e a ação **Restaurar padrões** ativam as duas opções.

**SHA256SUMS.txt** contém os hashes dos dois arquivos. A instalação preserva músicas e preferências. Repositório e release privados, Windows x64, instalador sem assinatura digital.
