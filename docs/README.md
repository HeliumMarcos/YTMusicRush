# Documentação do YTMusicRush

| Quero… | Guia |
| --- | --- |
| Baixar áudio, configurar a fila ou encontrar arquivos | [Guia de uso](USER-GUIDE.md) |
| Colocar o botão Baixar MP3 no YouTube | [Extensão do Chrome](CHROME-EXTENSION.md) |
| Atualizar a extensão instalada | [Atualizações da extensão](EXTENSION-UPDATES.md) |
| Atualizar o aplicativo ou as ferramentas de áudio | [Atualizações](UPDATES.md) |
| Conhecer a arquitetura e a escolha de C#/.NET | [Arquitetura](ARCHITECTURE.md) |
| Conferir testes e acessibilidade | [Verificação](VERIFICATION.md) e [acessibilidade](ACCESSIBILITY.md) |
| Acompanhar versões e melhorias | [Notas de versão](RELEASE-NOTES.md) e [roadmap](ROADMAP.md) |
| Consultar as licenças de terceiros | [Licenças e fontes](../src/distribution/licenses/THIRD-PARTY.md) |
| Compilar e contribuir | [Contribuição](CONTRIBUTING.md) e [compilação](../README.md#compilar-e-testar) |


- [Ferramentas incluídas no instalador](BUNDLED-TOOLS.md)

## Identidade visual

O ícone tem fonte vetorial em [`src/distribution/assets/icon.svg`](../src/distribution/assets/icon.svg). Para regenerar PNG e ICO após editar o SVG, execute `npm ci --prefix src/extensions`, instale o Chromium do Playwright e execute `node src/distribution/scripts/icons.mjs`. A moldura e o gradiente azul seguem a referência visual escolhida pelo proprietário; o símbolo interno identifica música e download.
