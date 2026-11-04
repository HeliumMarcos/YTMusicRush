# Atualizações — YTMusicRush 1.3.6

## Aplicativo

Abra **Configurações → Atualizações do YTMusicRush → Verificar versão**. A consulta automática ao abrir vem ligada e pode ser desativada. Releases estáveis mais recentes mostram um aviso com **Baixar e atualizar** e **Agora não**. É possível continuar ouvindo/baixando enquanto o instalador é transferido; ao iniciar a instalação, a fila é pausada e salva.

Desde 1.3.10, o aviso da tela principal também mostra barra e porcentagem do download, com **Cancelar download** no próprio cartão. A barra é indeterminada enquanto aguarda resposta; após receber os bytes, acompanha a porcentagem transferida. O mesmo estado aparece nas configurações. Durante a operação, as ações de iniciar/adiar cedem lugar ao cancelamento; ao cancelar ou falhar, a mensagem permanece e o botão de tentar novamente volta. A barra do aviso acompanha apenas a atualização do aplicativo, sem mostrar o progresso de FFmpeg/ffprobe.

O repositório é privado. Neste computador, o app pode usar a sessão já conectada do GitHub CLI oficial. Em outro computador, conecte sua própria conta no GitHub CLI ou informe no painel um token com permissão de leitura de conteúdo de `HeliumMarcos/YTMusicRush` e clique em **Salvar acesso**. O usuário precisa ter acesso ao repositório. Tokens ficam protegidos pelo Windows para o usuário atual; não acompanham a distribuição ou a extensão. **Remover acesso** apaga a credencial salva neste perfil; desmarque também o uso do GitHub CLI se desejar desabilitar essa outra fonte de acesso.

O app consulta somente releases estáveis, confere a origem do arquivo, o tamanho e o SHA-256 publicado pela API e pelo arquivo `SHA256SUMS.txt`. O instalador é conferido novamente antes de ser executado. Pacote inválido, autenticação recusada ou download interrompido não inicia a instalação.

O instalador solicita o fechamento normal do app. Se ele não responder, encerra somente o processo cujo executável corresponde à instalação de destino. A instalação é bloqueada se não puder identificar/fechar essa instalação; duas instâncias do instalador não devem rodar juntas. Depois, o aplicativo reabre. Downloads interrompidos ficam pausados para retomada explícita. Preferências, histórico e arquivos de música permanecem. Os atalhos existentes mantêm conteúdo, datas e identidade; o teste não substitui uma inspeção visual de todas as variantes de fixação do Windows.

Não existe certificado de assinatura do projeto configurado nesta entrega. A verificação usa HTTPS e SHA-256 de fontes esperadas. Assinatura Authenticode e validação de um editor específico dependem da disponibilização do certificado.

## Extensão local do Chrome

Desde 1.3.12, os arquivos da extensão acompanham o instalador e a extensão recarrega automaticamente após detectar o pacote completo. A primeira migração exige recarregar a extensão e o YouTube uma vez; primeiras ativações permanecem manuais. Mantenha o Modo do desenvolvedor ligado e use a pasta fixa do app. Consulte [Atualizações da extensão](EXTENSION-UPDATES.md).

## yt-dlp, FFmpeg e ffprobe

Em **Ferramentas e diagnóstico**, confira as versões instaladas e consulte as disponíveis. O yt-dlp mantém sua atualização independente. **FFmpeg e ffprobe** são atualizados juntos, a partir do ZIP estável de `GyanD/codexffmpeg`, distribuição Windows referenciada pelo projeto FFmpeg. Os dois executáveis precisam pertencer ao mesmo pacote e passar na verificação de versão/execução.

Pause os downloads antes de atualizar/restaurar ferramentas. O app verifica o SHA-256 antes de extrair apenas os dois executáveis necessários. Guarda o conjunto anterior, restaura ambos se a troca falhar e recupera transações interrompidas ao abrir novamente. **Restaurar conjunto** desfaz a última troca verificada. Uma cópia anterior alterada é rejeitada antes de ser executada.

O instalador inclui as versões fixadas em `src/distribution/tools/manifest.json`; uma reinstalação completa pode repor essas versões. Consulte novamente as ferramentas após reinstalar. Arquivos de áudio existentes não são recodificados.

A distribuição 1.3.8 inclui FFmpeg e ffprobe 9.0.2 do mesmo pacote Gyan. O cache de preparação do instalador segue a versão fixada no manifesto, com SHA-256 do ZIP e de cada executável verificados.

## Distribuição e versão

`src/Directory.Build.props` define a versão do aplicativo. O build aplica essa mesma versão ao rodapé, host nativo, instalador, ZIP e manifesto/página de ativação da extensão distribuída. O manifesto no código-fonte serve de base para desenvolvimento; a cópia empacotada recebe a versão da entrega.

As releases incluem instalador Windows x64, ZIP da extensão e `SHA256SUMS.txt`. Para ativar/atualizar a extensão, siga [o guia do Chrome](CHROME-EXTENSION.md). Não há instalação silenciosa da extensão no navegador.

## Avaliação de publicação na loja

Avaliação em 29/10/2026: manter a distribuição local nesta etapa. Uma publicação exige preparar cadastro, divulgação clara da dependência do aplicativo instalado, política de privacidade e revisão das permissões e do uso de conteúdo. As políticas da Chrome Web Store exigem transparência e proteção dos dados; as regras de propriedade intelectual também afetam a avaliação. Essa análise não garante aceitação da extensão. Fontes: [políticas gerais](https://developer.chrome.com/docs/webstore/program-policies), [privacidade](https://developer.chrome.com/docs/webstore/program-policies/privacy) e [propriedade intelectual](https://developer.chrome.com/docs/webstore/program-policies/impersonation-and-intellectual-property).
