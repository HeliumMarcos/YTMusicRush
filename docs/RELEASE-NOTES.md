# YTMusicRush 1.3.1 — Ferramentas, recuperação e downloads simultâneos

- Quantidade de downloads simultâneos configurável de **1 a 8**, com **2 por padrão**. Aumentar libera tarefas aguardando; reduzir preserva transferências em andamento.
- **Configurações → Ferramentas e diagnóstico** mostra yt-dlp, FFmpeg, ffprobe e Node separadamente, incluindo versões instaladas e problemas de execução.
- Consulta da versão estável disponível do yt-dlp. O botão de instalação só fica disponível para uma versão mais nova, com a fila em repouso. Verificação da origem oficial, tamanho, SHA-256 e execução; rollback automático se a validação final falhar e opção para restaurar a versão anterior.
- yt-dlp incluído atualizado para **2026.10.26**, com checksum fixado no projeto.
- Erros de rede, disco cheio, permissão, autenticação e idade têm mensagens e ações de recuperação específicas. Fila cheia e links duplicados recebem mensagens distintas.
- Menu **⋯** nas músicas para abrir no YouTube, copiar link e copiar diagnóstico com informações de acesso omitidas.
- Extensão diferencia falhas de registro, permissão, início do conector e comunicação; permite copiar o diagnóstico de conexão.
- O instalador preserva atalhos existentes do menu Iniciar e da área de trabalho, mantendo os metadados usados pelas fixações. Se uma versão anterior já removeu uma fixação, fixe o app novamente uma vez.
- **Colou, baixou** e **Melhor disponível → MP3 VBR** continuam ativados por padrão; preferências e tarefas existentes são preservadas.

## Atualizar

Instale **YTMusicRush-1.3.1-win-x64-Setup.exe**. Recarregue a extensão em `chrome://extensions` e depois o YouTube. A extensão também está em **YTMusicRush-1.3.1-Chrome.zip**; o aplicativo precisa estar instalado.

**SHA256SUMS.txt** contém os hashes do instalador e do ZIP. Release privada, Windows x64, instalador sem assinatura digital.

## Próximas etapas

A etapa 3 cobre acessibilidade e layout compacto. Gestão avançada da fila, biblioteca e metadados continuam no plano. A atualização do app por novas releases e a consulta/atualização conjunta de FFmpeg e ffprobe foram reservadas à etapa 7 e ainda não estão implementadas.
