# YTMusicRush 2.0.1 para Windows x64

A 2.0.1 é a versão estável. O instalador usa a mesma pasta e o mesmo registro do Chrome da 1.3.14. A instalação manual substitui a versão em uso. Para avaliar sem instalar, use o pacote gerado pelo build com `--data-dir` apontando para uma pasta de teste. A distribuição inclui a extensão JavaScript, o conector Rust e as ferramentas externas. A interface usa egui e wgpu com suporte ao DirectX 12. Os projetos C# continuam no repositório como referência de compatibilidade, fora do build da versão 2.

## Dados e retorno à 1.3.14

O programa abre `%APPDATA%\YTMusicRush\library.json`, mantém o formato v3 e salva uma cópia inicial em `library.pre-rust.json` se ainda não existir. Os downloads interrompidos voltam pausados. Um erro de leitura bloqueia a abertura para preservar o arquivo. Remover uma linha da fila mantém o áudio no disco.

Para retornar, feche o app e guarde uma cópia da pasta de dados. Instale a 1.3.14 e recarregue a extensão no Chrome. Se precisar voltar ao estado anterior à migração, preserve a biblioteca mais recente com outro nome antes de restaurar a cópia inicial. O backup inicial não contém alterações posteriores.

## Componentes em app/rust

- `src/main.rs` coordena a interface, eventos e tarefas concorrentes. `src/ui.rs` usa as cores da 1.3.14 e desenha somente as linhas visíveis.
- `src/store.rs` lê a biblioteca, preserva campos adicionais, verifica duplicatas e salva por troca de arquivo.
- `src/engine.rs` usa processos separados e Job Objects do Windows para cancelar subprocessos. O áudio é validado com ffprobe.
- `src/bridge.rs`, `src/lib.rs` e `src/ipc.rs` validam a origem do Chrome, os links, o tamanho das mensagens e os pedidos repetidos.
- `src/updates.rs` consulta releases públicas estáveis e confere tamanho e SHA-256 antes de iniciar o instalador ou substituir ferramentas.

## Testes

Execute `cargo test --manifest-path app/rust/Cargo.toml --release --locked`. O build do instalador também exercita MP3, M4A e Opus com áudio sintético local e executa os testes da extensão. Para testar uma cópia da biblioteca, defina YTMR_LEGACY_FIXTURE com o caminho do JSON antes do comando de teste. O teste copia o arquivo para uma pasta temporária.

Para reproduzir as imagens de referência, compile com `--features visual-tests`, defina YTMR_RENDER_TEST como rows, settings ou choice e passe `--data-dir` com uma pasta vazia. TEST_NARROW e TEST_LIGHT ativam os cenários estreito e claro. As capturas de teste usam faixas simuladas. Esse código fica fora do instalador.

## Validação da migração

- [VM Windows com a 2.0.0 publicada](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/51362013884). A imagem padrão oferecia OpenGL 1.1 e a interface da 2.0.0 exigia 2.0. A janela de erro tinha o mesmo título da janela principal. O teste passou a conferir também a classe da janela e a resposta do aplicativo ao conector. Com Mesa somente na VM, a instalação sobre a 1.3.14 aberta e o retorno à 1.3.14 passaram.
- [Primeira validação da 2.0.1](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/51362774547) em uma VM nova, sem Mesa. O instalador substituiu a 1.3.14 em execução, a nova janela respondeu ao conector e a 1.3.14 voltou a abrir com a biblioteca preservada.
- [Pacote final da 2.0.1](https://github.com/HeliumMarcos/YTMusicRush/actions/runs/51364194932), compilado no commit `8e236b7`. As três tarefas passaram, incluindo instalação limpa com Chromium, 1.3.14 → 2.0.0 com Mesa e 1.3.14 → 2.0.1 sem Mesa, com retorno nos dois caminhos. Os testes adicionais de consulta pública e playlist real são exclusivos da suíte local. A suíte completa passou com 19 testes Rust.
- O teste de atualização usa os instaladores diretamente em VMs descartáveis. Confere registro, versão da extensão, troca de processo, backup, perfil, tema, destino, ordem, pausa, erro, histórico e integridade de um arquivo de controle. A consulta automática da versão estável ignora pré-lançamentos.
- Para reproduzir os testes de rede, defina `YTMR_TEST_URL` com o link de um vídeo autorizado com áudio de algumas centenas de KB e execute `cargo test --manifest-path app/rust/Cargo.toml --release --locked --bin desktop live_ -- --ignored --nocapture --test-threads=1`. A saída temporária é descartada. Com o vídeo jNQXAC9IVRw, o ffprobe confirmou MP3 e Opus a 48 kHz e AAC em M4A a 44,1 kHz. O teste de pausa limita o tráfego, interrompe o processo e usa a mesma pasta e o mesmo identificador para concluir o MP3.
- Na execução com a revisão da fila, o arquivo parcial tinha 113.647 bytes. O primeiro progresso após a retomada foi 45,47%. O MP3 sem capa terminou com 332.339 bytes. O teste de formatos com capa gerou 356.604 bytes em MP3, 335.667 em M4A e 281.285 em Opus. Os tamanhos dependem da mídia disponível.
- Para verificar o canal público sem instalar, use `cargo test --manifest-path app/rust/Cargo.toml --release --locked --bin desktop public_updates -- --ignored --nocapture`. O teste usa as ferramentas de `bin` e consulta as três APIs de releases sem credenciais. Um limite de requisições ou falha de rede pode impedir o teste.
- O teste `live_playlist` usa `YTMR_PLAYLIST_URL` e apenas lê os metadados. Com uma playlist pública, foram exibidas 13 faixas disponíveis. Um Mix chegou a 100, o limite de revisão. Em ambos os casos a fila permaneceu vazia até a escolha do usuário.
- Outro teste usa dados simulados para verificar números originais de faixa, itens privados, excluídos e ausentes. Os testes de biblioteca usam uma cópia e os de troca de ferramentas simulam uma interrupção em diretório temporário.

## Integração com o Windows

O app recebe links por arraste de texto Unicode, pelo botão de colagem e pelo teclado. A opção de início automático só atua sobre uma entrada explícita. A alça de uma faixa na fila ou em pausa permite reordenar itens do mesmo estado. Os avisos de segundo plano agrupam resultados por dez segundos. O Windows controla a exibição desses avisos.

As configurações têm Salvar e Cancelar. Salvar ou remover o token tem efeito imediato. Quando a consulta pública atinge o limite, o app pode usar o token protegido pelo Windows ou, se habilitado, a sessão do GitHub CLI. O modo isolado oculta esse painel.

## Validações e melhorias pendentes

- Conferir acessibilidade com NVDA, escalas de tela e compatibilidade com drivers gráficos antigos. A barra de título é nativa e o painel lateral de configurações foi reorganizado.
- Conferir manualmente arraste a partir de diferentes navegadores, notificações com o modo Não incomodar e playlists reais com restrições de acesso.
- Migrar os testes restantes da série 1.x. O pacote não tem assinatura Authenticode.
