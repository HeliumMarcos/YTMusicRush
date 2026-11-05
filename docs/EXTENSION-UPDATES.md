# Atualizações da extensão local

Desde 1.3.12, a extensão acompanha a instalação/atualização do aplicativo. O Chrome carrega a pasta fixa `%LOCALAPPDATA%\Programs\YTMusicRush\ChromeExtension`. O ZIP continua disponível para distribuição, mas uma cópia extraída em outra pasta não acompanha o instalador.

## Preparação única

1. Instale manualmente a versão 1.3.12 ou mais recente.
2. Em `chrome://extensions`, mantenha **Modo do desenvolvedor** ligado e a extensão habilitada.
3. Se já usava a extensão, clique em **Recarregar** no cartão dela, para carregar as novas permissões e o atualizador. Recarregue também as páginas do YouTube já abertas nesta primeira migração.
4. Na primeira utilização, **Carregar sem compactação** e escolha a pasta `ChromeExtension` do aplicativo. A primeira ativação continua manual.

## Próximas atualizações

O instalador substitui os arquivos na mesma pasta e grava `update-state.json` por último, depois da cópia do pacote. A extensão consulta esse arquivo local por alarme de um minuto e ao iniciar. Só recarrega se versão, ID e chave pública corresponderem ao pacote completo e a versão for mais nova. Arquivo ausente, inválido ou parcialmente copiado não inicia a recarga.

Pedidos em andamento adiam a recarga até o retorno do conector nativo. Depois da recarga, o botão é reinjetado nas abas autorizadas do YouTube, sem recarregar a página ou duplicar o botão. O alarme pode atrasar quando o computador estiver suspenso ou o navegador ocupado.

A atualização do app pode ser baixada pela integração existente com as releases privadas do GitHub. A extensão recebe seus arquivos pelo instalador: não busca nem executa código remoto, não recebe token do GitHub e não abre o aplicativo para verificar sua própria versão. O ID `fdjdjedbnfebocdbjfkpildhcmcobmjc` é preservado; a chave privada `.pem` não é necessária nem distribuída.

## Limites do Chrome

No Chrome comum do Windows, a primeira ativação de uma extensão local exige ação do usuário. Esta solução não instala silenciosamente uma extensão no perfil. Mantenha o Modo do desenvolvedor ligado: o Chrome pode desabilitar extensões locais se ele estiver desligado. Uma extensão desabilitada não pode se reativar. Publicação na loja e gestão empresarial são caminhos distintos e não fazem parte desta entrega.

## Verificação

O ensaio `app/extensions/tests/local-update-browser.mjs` usa Chromium e perfil descartável. Substitui arquivos em uma pasta de teste, dispara um alarme real, verifica adiamento durante pedido pendente e recarga após confirmação do pacote. Confere a aba já aberta, a ausência de botões duplicados e a entrega única do pedido seguinte. Nenhum instalador é executado, nem o perfil pessoal é modificado.

Referências oficiais: [distribuição externa no Chrome](https://developer.chrome.com/docs/extensions/how-to/distribute/install-extensions), [runtime.reload e getURL](https://developer.chrome.com/docs/extensions/reference/api/runtime), [alarmes](https://developer.chrome.com/docs/extensions/reference/api/alarms), [content scripts](https://developer.chrome.com/docs/extensions/develop/concepts/content-scripts) e [motivo de bloqueio de extensão local sem Modo do desenvolvedor](https://chromium.googlesource.com/chromium/app/+/main/extensions/browser/disable_reason.h).