# YTMusicRush 2.0.0 para Windows x64

A 2.0.0 é uma pré-release. O instalador usa a mesma pasta e o mesmo registro do Chrome da 1.3.14. A instalação manual substitui a versão em uso. Para avaliar sem instalar, use o pacote gerado pelo build com `--data-dir` apontando para uma pasta de teste. A distribuição inclui a extensão JavaScript, o conector Rust e as ferramentas externas. A interface usa egui e OpenGL. Os projetos C# continuam no repositório como referência de compatibilidade, fora do build da versão 2.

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

## Antes de promover para estável

- Verificar atualização sobre instalação existente, retorno à 1.3.14 e recuperação após interrupção da troca das ferramentas em VM.
- Conferir acessibilidade com NVDA, escalas de tela e compatibilidade com drivers gráficos antigos. A barra de título é nativa e o painel lateral de configurações foi reorganizado.
- Validar downloads autorizados na rede real, playlists com faixas indisponíveis e pausas em downloads grandes. O teste de áudio local independe da rede do YouTube.
- Rever a experiência de arrastar links e de reordenar por arraste. Há entrada por colagem e ação para mover ao início. O aviso em segundo plano usa a barra de tarefas. A consulta pública de releases não usa as credenciais opcionais do GitHub da série 1.x.
- Migrar os testes restantes da série 1.x. O pacote não tem assinatura Authenticode.
