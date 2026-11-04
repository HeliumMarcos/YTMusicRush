# Extensão do Chrome — YTMusicRush

A extensão coloca um botão **Baixar MP3** acima do vídeo, à direita no YouTube. Vídeos avulsos são enviados para a fila usando as preferências salvas. Desde 1.3.9, endereços com vídeo e playlist preservam ambos e abrem a pergunta **Vídeo ou playlist?** no aplicativo, inclusive Mixes. Nenhum áudio é adicionado antes da escolha. **Só este vídeo** usa apenas o vídeo atual; **Playlist** consulta as faixas para seleção e confirmação.

## Ativar

1. Instale o YTMusicRush 1.1.0 ou mais recente.
2. No aplicativo, abra **Configurações → Extensão do Chrome → Abrir pasta da extensão**.
3. No Chrome, digite `chrome://extensions`, ative **Modo do desenvolvedor** e clique em **Carregar sem compactação**.
4. Selecione a pasta `%LOCALAPPDATA%\Programs\YTMusicRush\ChromeExtension` e recarregue o YouTube.

O instalador registra a comunicação local com o Chrome. A extensão acompanha o app e também está disponível como ZIP na release. Para o uso diário, prefira a pasta do aplicativo, que é atualizada pelo instalador. Na primeira migração para 1.3.12, recarregue a extensão e as páginas do YouTube. Depois, mantendo o Modo do desenvolvedor ligado, o atualizador local detecta novas versões copiadas pelo instalador, espera pedidos pendentes e restaura o botão nas abas existentes. Consulte [Atualizações da extensão](EXTENSION-UPDATES.md).

A instalação local segue o [procedimento oficial do Chrome para extensões sem compactação](https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world#load-unpacked). Esta entrega não está publicada na Chrome Web Store e não ativa uma extensão silenciosamente no seu perfil.

## Como funciona

Manifest V3, botão isolado em Shadow DOM, observador de mudanças e navegação interna do YouTube. O service worker valida a origem, o quadro principal e se o link corresponde ao vídeo da aba antes de chamar Native Messaging.

O host nativo é o próprio `YTMusicRush.exe`, em um modo sem janela reconhecido pela origem da extensão. Ele valida a origem e o formato da mensagem, abre o app quando necessário e envia o pedido por um named pipe restrito ao usuário atual. O app confirma a entrada na fila ou informa que a escolha está pendente. Nesse segundo caso, a extensão mostra **Escolher no aplicativo**. Um link diferente em edição é preservado; o usuário recebe orientação para concluí-lo ou cancelá-lo. Pedidos repetidos com o mesmo identificador são reconhecidos. Não há servidor HTTP local, cookies, leitura de conta ou serviço remoto do YTMusicRush.

Desde 1.3.11, se o aplicativo estiver fechado, clicar em **Baixar MP3** inicia o YTMusicRush com a janela visível e o ícone na barra de tarefas, antes de confirmar o pedido. O conector aguarda o aplicativo estar pronto para receber o link. Se já estiver em execução, o pedido reutiliza a mesma instância; **Ver na fila** revela a janela quando você quiser. Desde 1.3.9, vídeo com playlist abre a janela para a escolha. O atalho do aplicativo também revela uma instância que já estava em segundo plano. Ao trocar de vídeo ou playlist, o estado e a ação de visualizar a fila são reiniciados. Encerrar a janela encerra o aplicativo; um próximo clique na extensão o inicia novamente com a janela visível.

Desde a versão 1.2.1, o service worker consulta a URL atual com `chrome.tabs.get` antes de validar o vídeo. Isso permite trocar de vídeo pelas recomendações sem recarregar a página; `sender.url` pode continuar apontando para o documento inicial. As permissões de host ficam restritas aos mesmos três endereços do YouTube declarados nos content scripts. Não há permissão para consultar endereços de outras páginas. Para migrar de versões anteriores a 1.3.12, recarregue a extensão e a página do YouTube uma vez.

- Host: `com.ytmusicrush.bridge`.
- ID fixo da extensão: `fdjdjedbnfebocdbjfkpildhcmcobmjc`.
- Registro: `HKCU\Software\Google\Chrome\NativeMessagingHosts\com.ytmusicrush.bridge`.
- O instalador e o desinstalador gerenciam somente esse registro do projeto.
- O ID é derivado da chave pública em `manifest.json`. Uma eventual publicação na loja exige alinhar essa chave/ID ao cadastro da Chrome Web Store e gerar nova distribuição do app.

Referências: [Native Messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging), [chave e ID da extensão](https://developer.chrome.com/docs/extensions/reference/manifest/key).

![Botão na página real do YouTube](screenshots/chrome-youtube.png)

## Testar

```powershell
node --test src/extensions/tests/messages.test.mjs src/extensions/tests/diagnostics.test.mjs src/extensions/tests/local-updates.test.mjs
npm ci --prefix src/extensions
./src/extensions/node_modules/.bin/playwright install chromium --no-shell
node src/extensions/tests/browser-check.mjs
node src/extensions/tests/local-update-browser.mjs
```

O teste de navegador usa um perfil isolado do Chromium e uma página de teste com a estrutura do YouTube. Confere o botão, bloqueio de clique sintético, navegação interna, reinserção do player e remoção em páginas sem vídeo. Não modifica o perfil pessoal do Chrome. `YTMUSICRUSH_CHECK_LIVE=1` também confere o botão em um vídeo público na página real do YouTube, sem iniciar playback de mídia.

Para conferir um download real pela extensão, inicie o executável publicado com `--verify-browser-bridge --output <pasta-absoluta>` em um ambiente de teste, registre o manifesto do host no navegador de teste e execute o teste com `YTMUSICRUSH_CHECK_DOWNLOAD=1`. Esse modo não usa o histórico normal do aplicativo e encerra após verificar o MP3 com ffprobe.

## Diagnóstico de conexão

A página da extensão distingue conector ausente, acesso recusado, falha ao iniciar e erro de comunicação. O botão **Copiar diagnóstico** inclui versões da extensão/app e o código da conexão. Falhas de fila do aplicativo são apresentadas como resposta do app, sem sugerir incorretamente um problema de instalação.
