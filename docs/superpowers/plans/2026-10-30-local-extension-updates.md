# Atualização local da extensão — Implementation Plan

> Execução pelo agente atual, preservando a arquitetura existente e usando testes antes da implementação.

**Goal:** recarregar a extensão local após a atualização do app, sem mudar ID, usar a chave privada ou reiniciar o YouTube.

**Architecture:** marcador local copiado por último pelo NSIS, checagem no service worker e recarga com reinjeção dos content scripts.

**Tech Stack:** JavaScript Manifest V3, PowerShell, NSIS; aplicação C#/.NET preservada.

**Spec:** [Design](../specs/2026-10-30-local-extension-updates-design.md).

## Restrições e foco de revisão

- Sem instalação neste computador; testes somente em pastas/perfis isolados.
- ID e hosts do YouTube preservados; nenhuma credencial no navegador.
- Não recarregar durante pedido pendente, nem para arquivo inválido/versão igual/antiga.
- Não publicar marcador antes dos scripts; não duplicar botão/observador ao reinjetar.
- Permissões novas requerem uma recarga inicial; primeiras ativações continuam manuais.

## Tarefas

- [x] Criar regressões Node para recarga, adiamento por pedido pendente e recusa de marcador inválido. Executar e registrar falha antes da implementação.
- [x] Implementar `local-updates.js` e conectar `background.js` com alarmes e `scripting.executeScript` apenas nas abas autorizadas. Cobrir reinjeção idempotente de `content.js`.
- [x] Gerar `update-state.json` no build e copiar por último no instalador. Impedir distribuição acidental de `.pem`.
- [x] Criar ensaio Chromium de substituição real dos arquivos, recarga e pedido após atualização em aba existente; executar regressões .NET/Node.
- [x] Atualizar documentação/etapa 7, gerar versão 1.3.12 e validar pacote/CI/release para instalação manual.

## Registro

- Pesquisa autorizada: ensaio isolado comprovou leitura e recarga. Falha inicial do ensaio explicada por Modo do desenvolvedor desligado (`DISABLE_UNSUPPORTED_DEVELOPER_EXTENSION`).
- Decisão: a preferência do proprietário por acompanhar instalação/atualização do app resolve a abordagem; não há implantação de servidor, CRX ou nova identidade.

- TDD: quatro regressões novas falharam antes do módulo e passaram após implementação. Suíte final: 12 Node; 198 .NET, incluindo áudio real. Chromium aprovou alarme real, pedido pendente, marcador incompleto, reinjeção e pedido único. Empacotamento aprovado: 257 arquivos e 11 no ZIP, sem chave privada; instalação existente inalterada. CI 41073764300 aprovado e release privada v1.3.12 publicada com três assets conferidos. Nenhum instalador executado.
