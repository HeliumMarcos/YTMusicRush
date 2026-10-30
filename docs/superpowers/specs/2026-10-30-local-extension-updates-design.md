# Atualização da extensão local pelo aplicativo

Solicitação do proprietário: preservar a extensão atual sem CRX/loja e verificar atualização automática pelo GitHub ou em cada instalação/atualização do app. A primeira ativação continua sujeita às regras do Chrome; nenhuma instalação será executada no computador durante esta entrega.

## Abordagem

O instalador já copia `ChromeExtension` para um caminho estável. Usar essa cópia como fonte, publicar um marcador de versão por último e permitir que a extensão leia o marcador local e use `runtime.reload()` quando a cópia estiver completa. Preservar a chave pública e o ID atual. A `.pem` fornecida não é necessária e não será usada, copiada nem distribuída.

Alternativas consideradas: baixar código diretamente das releases privadas exigiria credenciais/permissões de rede na extensão e não corresponde ao mecanismo de atualização de extensões descompactadas; CRX/loja foi descartado pelo proprietário. A decisão técnica é acompanhar a atualização do app existente.

## Comportamento

- Um alarme local a cada minuto e a inicialização do worker consultam apenas arquivos da própria extensão, sem chamar o host nativo e sem abrir o app.
- Marcador válido exige esquema conhecido, mesmo ID, versão mais recente e manifesto no disco com a mesma versão e chave pública. Falhas/arquivo ausente/intermediário não recarregam.
- O instalador copia o marcador após o restante da distribuição. Pedidos nativos pendentes adiam a recarga até outra checagem.
- Após recarregar, reinjetar o botão nas abas do YouTube já abertas, sem recarregar a página/vídeo. Permissões adicionais limitadas a `alarms` e `scripting`; host permissions permanecem restritas ao YouTube.
- Primeira ativação segue manual. Quem já usa uma versão sem este mecanismo precisa recarregar a extensão e as páginas do YouTube uma vez após instalar esta entrega. Futuras atualizações no mesmo caminho dispensam essa recarga manual. Modo do desenvolvedor deve permanecer ativado.

## Verificação

Ensaio isolado já comprovou leitura de arquivos substituídos e troca de 90.0.1 para 90.0.2 com `runtime.reload()`. O perfil de teste precisa habilitar Modo do desenvolvedor; o Chromium desativa uma extensão descompactada ao recarregar quando esse modo está desligado. Testar callbacks pendentes, marcador inválido/incompleto, recarga única, reinjeção e funcionamento do pedido após atualizar. Não alterar perfil pessoal, registro ou instalação do proprietário.

Fontes: [runtime](https://developer.chrome.com/docs/extensions/reference/api/runtime), [alarms](https://developer.chrome.com/docs/extensions/reference/api/alarms), [content scripts](https://developer.chrome.com/docs/extensions/develop/concepts/content-scripts), [limites de instalação no Windows](https://developer.chrome.com/docs/extensions/how-to/distribute/install-extensions). APIs conferidas também via Context7 `/websites/developer_chrome_extensions`.
