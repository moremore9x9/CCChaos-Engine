# CCChaos Engine

Engine de jogos 2D customizada desenvolvida sobre MonoGame, inspirada pelos requisitos técnicos de mundos com sistemas interconectados como Stardew Valley. Fornece infraestrutura técnica modular, especializada e performática (ciclo de vida de cenas, renderização 2D ordenada, mapas baseados em tiles, colisão, entidades, navegação em grade, diálogo e persistência), mantendo separação estrita em relação às mecânicas de gameplay do jogo consumidor (`CCChaos.Game`).

**Estado:** Fases 0–18 registradas no repositório (`phase-0` a `phase-18`, `HEAD` `699e36d`; aceite manual da Fase 18 ainda pendente) e **Fase 19A (Combat Foundation & Directional Sword)**, **19B (Active Enemy Encounter)** e **19C (Combat Lifecycle, Persistence & Final Integration)** implementadas no working tree sobre `phase-18`. A Fase 20 acrescenta clima, iluminação e apresentação ao mesmo working tree. O aceite manual permanece pendente. Os **lotes 1–4 e as etapas 5A–5C do Programa de Fidelidade 5.0** estão aplicados no código: controles contextuais de PC (`UseTool`/`CheckAction`) e organização do Game; calendário 6h–2h, sono/colapso e processamento noturno; semântica de terreno autorado, placa contextual e leitura compartilhada de metadados Tiled entre runtime e validação; agenda de NPCs com presença lógica entre áreas, travessia por portais existentes e compatibilidade de save; zoom independente do mundo; oclusão condicional por camada autorada; e escala independente da interface (75–150%) com controle no menu. O Lote 6A aplicou o kit visual de fazenda ao Pátio, o 6B preparou o mapa `Farm.tmj` e o lançador `./play`, e o 6C registrou a fazenda como **área inicial jogável**, com portais recíprocos para Pátio/Sala, regiões de farming, colisão de troncos, visita do NPC existente e persistência. O 18A–18D entregou recursos destrutíveis (13 árvores e 5 pedras), recompensa atômica de madeira/pedra e transação de sono/colapso (`phase-18`). O **19A** acrescentou primitivas de combate em `CCChaos.Engine.Combat` (`HealthState`, `DamageResult`, `CombatBox`, `CombatGeometry`, `AttackTimeline`, `HitQuery`), a espada inicial `starterSword` no slot 6 do kit inicial (frame 28 de `Farming.png`, mantendo 0–27 intactos) e o boneco de treino inerte `training.room` na Sala de teste via `Textures/Combat.png`. O **19B** acrescentou recepção genérica de impacto com invulnerabilidade pós-acerto e recuo físico varrido na Engine, o gel verde `arena.green_gel.01` com perseguição/preparação/investida/recuperação em `Arena.tmj`, vida de 100 do jogador, defesa, guarda frontal com `X`/clique direito, dano bidirecional, retorno seguro ao Pátio após derrota e HUD compacto de HP. A arte continua **provisória** e sem aceite estético. A execução Windows da Fase 9 permanece como limitação documentada. Consulte [o progresso](docs/PROGRESS.md), [a arquitetura](docs/ARCHITECTURE.md) e [as decisões](docs/DECISIONS.md).

## SDK e editor nesta máquina

O projeto usa **SDK .NET 10.0.403**, fixado em `global.json`, e **MonoGame 3.8.6 DesktopGL**. O SDK Manjaro 10.0.111 instalado pelo proprietário apresentou incompatibilidade com a glibc 2.43 do host: seu runtime exige GLIBC_2.44. Foi preservado e uma distribuição oficial funcional foi instalada em `~/.local/share/ccchaos/dotnet`.

Em cada terminal de desenvolvimento nesta máquina:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --version
```

O resultado esperado é `10.0.403`. Se aparecer apenas `10.0.111` ou a mensagem de SDK compatível não encontrado, o terminal está usando a instalação do sistema. Os exports acima valem para o terminal atual; execute-os antes de `dotnet run`, build ou testes em um terminal novo. O ambiente global do shell não foi alterado.

Para reproduzir a instalação do SDK sem alterar pacotes do sistema:

```sh
curl --fail --location --output /tmp/ccchaos-dotnet-install.sh https://dot.net/v1/dotnet-install.sh
bash /tmp/ccchaos-dotnet-install.sh --version 10.0.403 --install-dir "$HOME/.local/share/ccchaos/dotnet" --no-path
```

VS Code Microsoft nativo 1.144.0 instalado em `~/.local/opt/ccchaos-vscode`, com C# Dev Kit 3.40.215 e C# 2.160.4. A instalação Flatpak existente foi preservada. Após os exports acima, abra o editor nativo com o mesmo ambiente:

```sh
"$HOME/.local/opt/ccchaos-vscode/bin/code" .
```

`.vscode/tasks.json` oferece build, testes e execução; `launch.json` oferece debug normal e encerramento após 120 frames. O debug interativo ainda precisa de conferência local.

## Compilar, testar e executar

Na raiz do repositório, com o SDK fixado disponível:

```sh
dotnet tool restore
dotnet restore CCChaos.sln
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet run --project src/CCChaos.Game --no-build
dotnet run --project src/CCChaos.Game --no-build -- --frames 120
dotnet run --project src/CCChaos.Game --no-build -- --scene-cycles 1000
dotnet run --project src/CCChaos.Game --no-build -- --validate-content
dotnet run --project src/CCChaos.Game --no-build -- --validate-content src/CCChaos.Game
```

### Lançador local `./play`

O script `play` na raiz usa o SDK fixado e evita tocar no save pessoal por padrão:

```sh
./play                          # título em Debug, catálogo local isolado
./play --build                  # build Debug --no-restore + executar
./play --release --build        # build Release + executar
./play --frames 180             # argumentos do jogo sem `--`
./play -- --save-root /tmp/ccchaos-manual
./play -- --save-directory /tmp/ccchaos-slot
./play --personal               # catálogo pessoal (opt-in)
./play --help
```

A raiz isolada padrão do lançador é `${TMPDIR:-/tmp}/ccchaos-play-<UID>`. Use `--build` se o binário da configuração ainda não existir; sem ele, o script usa `dotnet run --no-build --no-restore`. O build usa `--no-restore`, então um restore prévio é necessário em um checkout novo. O caminho tradicional continua disponível: `dotnet run --project src/CCChaos.Game --no-build -- ...`.

Builds da solução Debug e Release verificados com zero warnings e erros; **1057 testes xUnit passaram em cada configuração** no 19B (0 falhas, 0 skips), cobrindo o histórico até a Fase 18, os contratos 19A e os novos contratos 19B (impacto/invulnerabilidade, recuo fracionado/bloqueado, catálogo e validação do gel, detecção/preparação/investida/recuperação, dano 3−1=2 em 12 golpes, alvos múltiplos por ID, guarda frontal/traseira/cooldown e geometria do HP). Smoke 180 frames na Fazenda em Debug e Release, 1.800 frames no Pátio, 1.000 ciclos de cena incluindo a Arena e `--validate-content` concluíram normalmente. F5/F9 por input físico, a inspeção visual/física do gel e da guarda, áudio e checklists manuais não foram executados pelo agente. Na 19C, a regressão chegou a **1076 testes** em cada configuração. A Arena foi testada no MonoGame com combate, saves antes e após a coleta, portais e reinício. Os números do perfil estão no [progresso da 19C](docs/PROGRESS.md).

O manifesto local fixa ferramentas MGCB em 3.8.6 e permite roll-forward delas para o runtime 10. Nenhum runtime 8 ou Wine foi necessário. O SDK e as referências dos projetos não usam versões flutuantes. Os templates foram instalados com `dotnet new install MonoGame.Templates.CSharp@3.8.6`; não são necessários para compilar um checkout existente.

## Fase 22 — Título e partidas locais

A entrada interativa mostra **Novo · Carregar · Sair**, com idioma e créditos no canto inferior direito. Uma partida começa após confirmar Novo ou escolher um save. Use as setas ou Tab/Shift+Tab para mover o foco, Enter/Espaço para confirmar e Esc para voltar. O mouse confirma ao soltar sobre o controle pressionado. Na criação, Tab muda de campo. Setas, Home, End, Shift, Ctrl+A, Backspace e Delete editam texto recebido pelo MonoGame. A cobertura de glifos vai de ASCII às letras latinas do atlas, incluindo os acentos usados em PT-BR. Os campos têm até 24 caracteres e limite visual. Colagem e navegação por gamepad ficam indisponíveis nesta fase.

- `--save-root DIR` usa um catálogo. As partidas novas gravam em `DIR/profiles/<id-opaco>/save.json`. `DIR/save.json` aparece como legado e continua gravando nesse caminho. A lista é ordenada por ID, com paginação e leitura limitada a 96 slots de perfil mais o legado. O ID independe de nome, fazenda e coisa favorita.
- `--save-directory DIR` preserva o slot único `DIR/save.json`. Novo está disponível enquanto o arquivo não existe. Arquivar fica desabilitado nessa modalidade. Os modos `--frames`, `--profile*`, `--scene-cycles` e `--validate-content` continuam diretos. Os perfis que gravam exigem um slot explícito vazio.
- `./play` usa catálogo temporário por UID. O executável interativo direto usa raiz temporária própria por usuário. `./play --personal` e a opção equivalente do executável abrem o catálogo em LocalApplicationData/CCChaos/Demo. Use uma raiz temporária exclusiva em qualquer inspeção que possa gravar.
- Novo carrega a Fazenda padrão com idade de mundo inicial. A escolha de aparência muda a tonalidade do personagem em todas as poses e no retrato. Coisa favorita é metadado. Animais, introdução, mapas alternativos e opções avançadas têm indicação de indisponibilidade. Português brasileiro e English abrangem título, formulários, créditos e as dez abas do menu do jogador. As falas e o HUD histórico permanecem em português.
- Em gameplay, abra o menu com E/Esc. Clique em **Sair para o título** ou alcance-o com Tab e Enter. Confirme ou cancele a saída. O retorno descarta alterações em memória, e a gravação continua por F5 e sono. F10 continua encerrando a aplicação em gameplay.
- Arquivar move apenas o `save.json` escolhido para `DIR/archive/`. Para restaurar, com o jogo fechado, confira o arquivo arquivado identificado pelo prefixo do ID e mova-o de volta a `DIR/profiles/<id>/save.json` (ou `DIR/save.json` para prefixo `legacy`). Se necessário, recrie a pasta do ID antes de mover o arquivo. Preserve o original arquivado se já houver arquivo no destino. O modelo pressupõe um processo sobre arquivos locais.
- A preferência em `DIR/title-options.json` é independente do save. Preferência ausente ou inválida usa PT-BR. Uma falha de gravação mantém a escolha anterior e é mostrada no seletor.

### Verificação da Fase 22

```bash
ROOT="$(mktemp -d /tmp/ccchaos-22-manual.XXXXXX)"
./play --build -- --save-root "$ROOT"
# Reabra com a mesma raiz para conferir os perfis e o idioma.
./play -- --save-root "$ROOT"

ARTIFACTS="$(mktemp -d /tmp/ccchaos-22-title.XXXXXX)"
./play --release -- --title-profile 1800 --save-root "$ARTIFACTS/profile" --title-capture "$ARTIFACTS/png"
./play --release -- --title-cycles 100 --save-root "$ARTIFACTS/cycles"
./play --release -- --title-reopen --save-root "$ARTIFACTS/cycles"

dotnet test --solution CCChaos.sln -c Debug --no-build -- --filter-class '*TitleIntegrationTests'
```

Os dois diagnósticos que criam partidas exigem raiz vazia. `--title-reopen` usa a dupla de partidas sintéticas de uma execução anterior do roteiro. A captura lê o quadro interno 480×270 da demo. Execute um perfil gráfico por vez.

1. Confira título, nuvens, arte, foco, teclado, mouse, áudio e F2. Redimensione a janela e teste UI 75/100/150.
2. Crie dois perfis de aparência distinta, grave por F5 ou sono e volte ao título. Cancele uma confirmação antes de testar descarte de alterações. Reabra o processo e confira aparência, idioma e data.
3. Use cópias sintéticas para corrupção e arquivamento. Confira lista vazia, seleção e arquivo real. Passe pelo seletor de idiomas, créditos e confirmação de saída.
4. No mundo, confira hotbar, ferramentas, agricultura, NPC, portal, Arena, F5/F9 e sono. O mesmo clique que confirma o título deve ser consumido pela transição.

O gerador `scripts/art/generate_title_art.py` cria `TitleLandscape.png` (480×270) e `TitleAtlas.png` (384×208), incorporados via MGCB. Ilustração, ícones, relevo e logotipo são próprios. O título reutiliza a fonte DejaVu Sans licenciada e as faixas originais Music/Interact, descritas em [Assets e licenças](#assets-e-licenças).

## Configuração e controles

Edite [settings.json](src/CCChaos.Game/Data/settings.json) e execute novamente com build para copiar a alteração à saída. Largura, altura, título, fullscreen, VSync e resize ficam em `window`. Campos desconhecidos, dimensões não positivas e textos vazios são rejeitados antes de abrir a janela. Textos visíveis também ficam nesse JSON UTF-8.

`worldZoomPercent` (75–200, em passos de 5; padrão 100) muda somente a escala do mundo: a área visível é a viewport interna dividida pelo zoom, enquanto a UI usa a própria escala. O valor é lido na inicialização; não há atalho de teclado nem tela de opções para ele. Para testar 75%, 125% ou 200%, altere o campo, recompile e abra o jogo; `F2` continua alternando apenas a escala de apresentação inteira/`fit`.

`uiScalePercent` (75–150, em passos de 5; padrão 100) muda somente a escala da interface: em 100% a UI lógica coincide com os 480×270 internos; em 75% ela tem 640×360 lógicos e, em 150%, 320×180. HUD, hotbar, menu, tooltip, diálogo, calendário e prompt de sono são reconstruídos no espaço lógico, enquanto câmera, mundo e resolução interna permanecem intactos. O valor é lido na inicialização; com o menu aberto, o rodapé “Escala da interface” ajusta a sessão em 5 pontos por clique, sem gravar `settings.json` nem `save.json`. Reiniciar restaura o valor do arquivo.

- Setas ou `WASD`: mover o personagem; a direção diagonal é normalizada.
- `Left Shift`: correr (multiplicador `runSpeedMultiplier`, padrão 1,5), enquanto a ação estiver mantida.
- Clique esquerdo ou `C` (`useTool`): usar o item selecionado no alvo do cursor ou no tile à frente. Enxada prepara o solo, regador rega e semente planta; machado golpeia árvores e picareta golpeia pedras; a espada inicial (`starterSword`, slot 7 / tecla `7`) executa um golpe direcional (dano 3, alcance 24 px, 400 ms) sobre o boneco de treino na Sala de teste ou sobre o gel verde da Arena, sem gastar energia e sem atravessar paredes sólidas. O gel tem 24 HP e defesa 1: cada golpe causa 2 de dano e são necessários 12 acertos. Ferramenta errada não altera o recurso; outros itens não mutam o mundo.
- Clique direito ou `X` (`checkAction`): conversar com o NPC no alvo; sem NPC, colher um cultivo maduro; na placa do jardim, abrir o diálogo autorado. Pelo teclado, se o tile cardinal não tiver alvo, `X` ainda inicia conversa com o NPC mais próximo dentro do alcance. Na Arena, quando nenhuma interação contextual consome a ação e a espada está selecionada, `X`/clique direito ergue uma guarda frontal curta (250 ms, recarga de 1,5 s), que bloqueia um contato frontal sem dano; lateral e costas não são protegidos. Essa ação não remove objetos colocados.
- Cama na Sala de teste: aproxime-se do ponto de sono e use `X`/clique direito para abrir a confirmação. `X`, `E`, `Enter` ou `Espaço` confirmam; `Esc` cancela. O sono encerra o dia e acorda às 6h; às 2h o colapso usa a mesma transição. Não há tecla dedicada de dormir.
- `E` ou `Esc`: abrir/fechar o menu modal de inventário; setas ou `WASD` navegam pela grade 4×3 com clamp, sem atravessar linhas no eixo horizontal. Hotbar, menu e tooltip exibem os itens e quantidades reais.
- Com o menu aberto, clique em `−`/`+` no rodapé “Escala da interface” para ajustar a UI em 5 pontos, de 75% a 150%; os botões ficam desabilitados nos limites. O clique é consumido pelo menu e não alcança o mundo. Em escalas altas a grade 4×3 é compactada para continuar acima da hotbar.
- `1`–`0` ou teclado numérico: selecionar diretamente os dez primeiros slots da hotbar. `-`/`+` movem a seleção com wrap; a roda do mouse também percorre a hotbar. A hotbar usa o inventário real de 12 slots, sobrevive à troca de área e volta ao primeiro slot somente após um load bem-sucedido.
- Mouse sobre slots: a hotbar e o painel do menu consomem o clique; o tooltip é somente leitura e não consome cliques. Clique esquerdo em um slot seleciona; o clique não atravessa para o mundo.
- `P`: colocar uma árvore em uma célula válida à frente. `Delete`: remover somente objetos colocados em runtime na direção atual. Props autorados no Tiled continuam não removíveis.
- `F1` ou botão do meio: inspecionar um NPC ou objeto colocado dentro do alcance. A barra de dicas identifica tile, entidade e objeto; cliques fora do mundo, no HUD, na hotbar, no painel do menu ou durante diálogo não selecionam.
- Durante a conversa, `E`, `Enter`, `Espaço`, clique esquerdo ou clique direito: avançar/encerrar; `Esc`: fechar a caixa. Gameplay aguarda todas essas teclas e as ações de movimento/área serem liberadas antes de retomar. O menu e o diálogo são mutuamente exclusivos.
- Portais azuis: caminhar sobre eles troca entre Fazenda, Pátio, Sala de teste e Arena de treino. A passagem para a Arena fica ao sul do Pátio, sinalizada pela placa `sign.arena`; o retorno seguro após uma derrota usa o spawn `arenaReturn`, fora do portal. A Fazenda é a área inicial de um jogo novo; saves existentes continuam abrindo na área gravada. `F3` troca de área manualmente.
- Vida do jogador: 100 HP. A barra aparece na Arena e fora dela enquanto houver dano. A derrota leva ao Pátio com 10 HP no mesmo dia. Dormir recupera até 100 HP. O colapso das 2h conserva a vida anterior ou recupera até 50 HP, o que for maior.
- Arena: a placa no Pátio oferece a Espada Simples a quem ainda não a possui. Cada gel derrotado deixa uma Gosma que entra no inventário por proximidade e linha de visão. Sair encerra a visita e descarta material no chão. F5/F9 e reinício preservam o HP e, dentro da Arena, os géis vivos ou derrotados e os materiais pendentes.
- `Tab`, `F` e `M` permanecem **sem binding**: inventário multi-linha, diário e mapa ainda não existem. Não há atalho provisório para funções ausentes.
- `F4`: alternar entre câmera seguindo o personagem e câmera livre; neste modo, as mesmas teclas movem somente a câmera.
- `F2`: alternar entre escala inteira e `fit` da apresentação; não altera o zoom do mundo nem a escala da UI.
- `F12`: mostrar/ocultar o overlay de diagnósticos (inicia oculto por padrão no modo interativo).
- `F5`: salvar a área ativa; `F9`: carregar o slot. Bloqueados durante diálogo, menu ou barreira de liberação.
- `F6`/`F7`: aumentar música/efeitos em 10 pontos percentuais, voltando a zero após 100%; `F8`: alternar mute. Continuam disponíveis no diálogo.
- `F10`: encerrar o jogo quando o gameplay está liberado. Fechar a janela também encerra.
- `--save-directory /caminho/absoluto`: trocar o diretório do slot para uma sessão/teste isolado; combinável com um dos limites abaixo.
- `diagnosticsVisible`: configuração do overlay (inicia oculto no jogo interativo; `F12` alterna).
- `logDiagnostics`: emitir amostras no terminal, independentemente do overlay.
- `--frames N`: encerrar depois de N chamadas de `Draw`, com N inteiro positivo.
- `--scene-cycles N`: validar N transições depois de 64 de aquecimento e encerrar.
- `--profile-arena N`: roteiro de combate com 1800–36000 draws, entrada simulada, dois ciclos F5/F9 e portais. Exige `--save-directory` absoluto sem `save.json` e é exclusivo com outros modos gráficos.
- `--profile N`: roteiro automatizado no Pátio com 1800–36000 draws (3600 recomendado), ignorando teclado e save existente. Não combinar `--frames`, `--scene-cycles` e `--profile`.
- `--validate-content [<diretório>]`: validar dados e referências de conteúdo sem abrir janela; sem caminho, usa a pasta da aplicação. Códigos de saída: `0` válido, `1` erros de conteúdo e `2` uso inválido. Avisos não falham.

`bindings` mapeia ações do jogo para arrays de nomes de `Keys`, por exemplo `"moveLeft": ["a", "left"]`. Uma ação permanece mantida enquanto qualquer tecla associada estiver pressionada; pressed/released representam as bordas da ação agregada. Bindings são copiados ao iniciar e não há hot reload. Todos os comandos da demo têm binding obrigatório; valores desconhecidos/vazios são rejeitados. Ao mudar as teclas, ajuste também o texto de instruções no mesmo JSON.

`mouseBindings` associa ações a botões do mouse; por padrão, `useTool` usa `left`, `checkAction` usa `right` e `inspectTarget` usa `middle`. Teclado e mouse são compostos antes do rastreamento de bordas de `ActionInput`, evitando repetição por botão mantido. A roda é lida como delta e convertida em passos de 120 pela demo; a posição é convertida da janela para a resolução interna e depois para o mundo usando a mesma câmera arredondada do desenho. A regra de elegibilidade e a mutação permanecem no jogo.

## Ciclo diário, calendário e sono — Fidelidade 5.0 Lote 2

O dia comum começa às **6h** e a janela jogável termina às **2h (26:00)**. Dez minutos simulados equivalem a sete segundos reais; menus, diálogo e prompt de sono pausam o avanço, e o desenho não altera o relógio. O calendário tem quatro estações de 28 dias: Inverno 28 é seguido por Primavera 1 do ano seguinte. Uma partida nova começa em Primavera 1, Ano 1, 06:00. O cabeçalho mostra data e horário compactos, em blocos de dez minutos (`25:50` é exibido antes do desmaio em `26:00`).

A cama autorada na Sala de teste (tile `19,11`) é o ponto de sono. `CheckAction` a até 24 px abre o prompt modal; confirmar encerra o dia e acordar sempre ocorre às 6h. O desmaio às 2h usa exatamente a mesma transição. O fluxo bloqueia o gameplay, prepara a agricultura noturna a partir de uma cópia, valida o candidato inteiro, grava o `save.json` existente e só então publica o novo relógio, a agricultura e a cena de despertar. Se a gravação falhar, a sessão viva e o último save íntegro permanecem; o sono mantém o prompt aberto para retry e o colapso tenta novamente após um segundo, sem duplicar o crescimento.

Eventos do scheduler vencidos antes do novo dia são descartados sem executar callbacks; eventos exatamente às 6h do novo dia e os posteriores permanecem. Saves antigos sem `calendarVersion` são migrados uma única vez no load: o horário contínuo é limitado ao último instante jogável do mesmo dia, preservando o dia e o dia processado pelo farming. Não há arquivo de save paralelo nem autosave separado; F5/F9 continuam usando o mesmo slot.

## Terreno autorado e interação de mapa — Fidelidade 5.0 Lote 3

Fazenda, Pátio e Sala de teste declaram a camada `Ground` com `layerRole: "terrain"`; cada tile autorado traz `terrain`, `farmable` e `diggable`. `farmable` é capacidade do tipo de tile e só autoriza plantio dentro de uma região autorada: `courtyard.garden`, `farm.main` e `farm.secondary`; `diggable` é metadado de capacidade e **não** amplia a área da enxada. `farmable` e `diggable` são opcionais e assumem `false`; `layerRole` e `terrain` em célula não vazia são obrigatórios, então um mapa anterior ao lote precisa declarar esses campos para carregar. Runtime e `--validate-content` usam a mesma leitura (`TerrainSemantics` + `TileMap.GetTileProperties`), sem parser concorrente.

A placa do jardim em `(19,15)` declara `checkDialogueId: "courtyard.gardenSign"` e é acionada por `X`/clique direito pelo `CheckAction` existente, depois de NPC/cultivo e antes do ponto de sono. O footprint continua sólido, a placa não é removível e não altera estado. Portais continuam por contato. O lote 3 não mudou schema de save, `CalendarVersion`, calendário ou sono; o 6C acrescentou as regiões da Fazenda sem alterar o schema.

`--validate-content src/CCChaos.Game` confere camada de terreno, tipos das propriedades, região farmável e referência de diálogo. A inspeção visual da placa, o áudio, a confirmação física de sono, Windows e Android permanecem pendentes de verificação manual.

## Agenda de NPCs e presença entre áreas — Fidelidade 5.0 Lote 4

Fazenda, Pátio e Sala de teste compartilham um único roster lógico de NPCs, independente da cena ativa. Cada ator pode ter agenda autorada em `Data/schedules.json`; uma definição é opcional, e o NPC sem agenda conserva a patrulha autorada. Os horários são **partidas** em blocos de 10 minutos, entre 06:00 e 26:00, a primeira entrada é sempre 06:00 e cada compromisso declara `facing` (`up`, `down`, `left` ou `right`). `courtyard.greeter` percorre Pátio, Fazenda e Sala (06:00 no Pátio, 09:00 no jardim, 10:00 viaja para a Fazenda, 11:00 visita `(5,16)`, 12:00 viaja para a Sala, 18:00 permanece lá e 21:00 retorna ao Pátio); `room.greeter` tem presença própria na Sala. Uma variante real de **Primavera, dia 5** altera a agenda do viajante; nos demais dias o `default` é usado. Uma variante exata de estação/dia prevalece, e a ausência de variante não é erro; default ausente ou malformado é erro de conteúdo.

A agenda é aplicada pelo `SimulationClock` em todos os updates, mesmo quando o ator está fora da cena. Um salto grande de tempo entrega todas as partidas atravessadas em ordem; o último compromisso define a presença física final, sem perder eventos. O NPC ativo caminha até o alvo com a BFS existente; uma viagem usa o portal autorado entre as áreas, entra pelo spawn de destino e continua até o tile da agenda quando a cena de destino é projetada. A orientação autorada é aplicada na chegada final. Fora da cena ativa, a reconciliação é direta e segura, e a próxima projeção usa o mesmo ator lógico, sem duplicata ou “fantasma”. O caminho ativo não cria A*, navmesh, avoidance ou um segundo sistema de navegação.

O save continua no envelope **v1**, com `CalendarVersion = 1`. `Npcs` passa a representar o roster completo; `areaId` é opcional e só é escrito quando o NPC está fora da área ativa, preservando o formato anterior quando nulo. Saves legados com apenas os NPCs da área ativa continuam aceitos: atores ausentes voltam à posição autorada e o cursor da agenda é inicializado sem repetir partidas passadas. A posição e a área salvas são preservadas até a próxima partida; uma travessia interrompida é reconciliada pela área do compromisso corrente. NPCs sem agenda retomam a patrulha. O sono e o colapso preparam um roster candidato às 06:00 do novo dia, validam, gravam e só então publicam.

Runtime e `--validate-content` compartilham o parser e o `NpcScheduleValidator`: agenda sem `default`, `facing` ausente/inválido, horário fora da grade, alvo sólido/ocupado por prop, portal, spawn, ponto de sono ou farmland, rota BFS inexistente e viagem sem portal direto são **erros de conteúdo**, não fallbacks silenciosos. Um NPC autorado sem agenda não é erro. A inspeção visual da caminhada/travessia, o áudio, F5/F9 interativo, Windows e Android permanecem pendentes de verificação manual.

## UI de apresentação, inventário e farming — Fases 16, 16.1 e Stages 17B–17D

A Fase 16 criou a UI de slots; o Stage 17B substituiu as entradas demonstrativas pelo inventário real de farming. A engine fornece duas primitivas puras em `CCChaos.Engine.UI`: `SlotGridLayout` (origem, tamanho, gap, colunas, contagem, `Bounds`, `GetBounds`/`TryGetBounds` e `HitTest`) e `SlotSelection` (índice, `Clamp`/`Wrap`). Elas não conhecem conteúdo, input ou gráficos.

Na demo, `DemoUiState` pertence a `DemoGame`, é transitório e não entra no save. A geometria consolidada por `DemoHudLayout` posiciona a barra de dicas no topo em `(4, 4, 472, 18)` e o cabeçalho imediatamente abaixo em `y = 26` (com altura compacta de 68 px ou 180 px com diagnósticos sob demanda via `F12`). A hotbar tem 12 slots de inventário real, 22×22, gap 2, grade em `(97, 240, 286, 22)`, barra em `(93, 236, 294, 30)` terminando em `y = 266` na base da tela e seleção com wrap; ela sobrevive à troca de área e reseta somente após load bem-sucedido. A seleção aceita `1`–`0`/numpad, `-`/`+`, roda do mouse e clique em slot. O menu é uma grade 4×3 de slots 32×32, gap 4 e padding 8, com painel em `(162, 75, 156, 154)` em 100% (a altura inclui o rodapé de escala); usa clamp, abre no primeiro slot e reinicia a seleção a cada abertura. Em escalas altas, slot/gap/padding são compactados para a grade continuar acima da hotbar.

`DemoHotbarContent` converte cada `InventorySlot` em uma entrada de apresentação com nome, rótulo compacto, quantidade e frame do atlas. `DemoUiState.RefreshInventory` só reconstrói as 12 entradas quando a instância do inventário ou `Inventory.Revision` muda, mantendo a mesma lista durante o draw. Os seis primeiros slots começam com enxada, regador, machado, picareta, 6 sementes do Cultivo A e 4 sementes do Cultivo B; os demais começam vazios.

`DemoHotbarView`, `DemoMenuView`, `DemoTooltipView` e `DemoTooltipPlacement` desenham no passe de UI e calculam o tooltip. Tudo reutiliza o pixel branco, a `SpriteFont` e o atlas `Farming` já carregados; não cria textura, fonte ou render target por frame. Na hotbar, os tooltips abrem acima da barra (`CalculateAbove`), com a borda inferior 4 px acima do topo da barra e margens internas respeitadas inclusive no primeiro e no último slot; no menu, o tooltip preserva o offset do cursor `(8,8)` com inversão e clamp à viewport lógica.

O foco modal usa um único predicado `dialogue.IsOpen || menu.IsOpen`; menu e diálogo são mutuamente exclusivos. `E`/`Esc` alternam o menu, e `GameplayInputGate` impede que a mesma borda alcance o mundo ou encerre o jogo; `F10` só encerra com o gameplay liberado. O menu fecha em qualquer rebuild/load. Cliques na barra de dicas, no cabeçalho, na hotbar e no painel do menu não alcançam o mundo; com o menu aberto, a hotbar continua visível e consome cliques, mas não muda a seleção. Não há equipamento, widgets genéricos, escolhas de diálogo ou slots de save na UI.

## Farming interativo — Stages 17B, 17C e 17D

O farming é game-owned em `CCChaos.Game.Farming` e usa o atlas original `Content/Farming.png` (128×64, 8×4 células de 16×16; frames 0–25 existentes, com 23 e 26–31 reservados). As regiões autoradas são `courtyard.garden` no Pátio (`x=12..17, y=20..23`), `farm.main` (`x=9..30, y=20..36`) e `farm.secondary` (`x=36..44, y=24..32`). Cada célula pode ser preparada com a enxada, regada com o regador, plantada com a semente selecionada e colhida com `CheckAction`; `UseTool` decide entre ferramenta e semente pela categoria do item selecionado, mas recursos bloqueantes são resolvidos antes do farmland: machado/picareta aplicam dano e podem transformar a árvore em toco ou remover árvore/pedra. O alvo do mouse vem do cursor e o do teclado é o tile imediatamente à frente do jogador, resolvido por `TargetResolver`. A seleção de farming é apenas visual até uma ação ser pressionada, e alvos ocupados por entidade ou objeto colocado são rejeitados.

O Cultivo A usa fases `[1,1,2]` e colheita única. O Cultivo B usa `[1,2,1]`, leva 2 dias em regrowth e volta a amadurecer para novas colheitas. O dia de jogo é ancorado às 6h e tem `864000000000` ticks simulados (24 h), com 20 h jogáveis; a água é consumida no limite de fim de dia, e somente noites regadas avançam o crescimento uma vez. O dia do plantio não conta antecipadamente: um cultivo de quatro dias plantado e regado no dia 1 amadurece no dia 5. Solo seco não cresce nem mata o cultivo. Desde o lote 2, `DemoGame` prepara a agricultura candidata no fluxo único de sono/colapso e a reconcilia com `FarmingSession.AdvanceToDay` em uma única passagem por célula, inclusive para áreas inativas: uma rega registrada vale no máximo um passo de crescimento, sem laço proporcional aos dias secos. A notificação do novo dia aparece na barra de dicas.

Solo seco/regado é desenhado antes dos objetos de mundo; cultivos entram na mesma ordenação determinística por pés/ID/sequência de personagens e props, com IDs estáveis `farm:x,y`. O caminho estável de draw não aloca. Props dinâmicos não podem ocupar farmland, e o carregamento rejeita objetos salvos sobre células farmáveis.

O estado de farming é embutido em `DemoSaveData.Farming` no mesmo `save.json` v1. `null` representa save legado; um objeto presente porém malformado é rejeitado, não convertido em save legado. Ao carregar, `FarmingSession.RestoreForWorldDay` valida o DTO completo antes de qualquer substituição, cria a sessão inicial no dia corrente para save legado — concedendo o inventário inicial uma única vez —, aplica limites pendentes quando o estado está atrasado e rejeita estado à frente do mundo; uma falha preserva a sessão e o arquivo. O Stage 17C cobre 12 slots, 32 áreas, 4.096 células, IDs e dias válidos, sem duplicatas, e mantém o limite de 1 MiB do slot. Salvar também valida props sobre farmland antes de publicar. Não há autosave, arquivo separado, equipamento ou API de farming na engine.

O Stage 17D não alterou o schema nem as regras de gameplay. Ele acrescentou `FarmingWorkloadTests`, que ocupa as 24 células de `courtyard.garden`, percorre plantio, rega, quatro limites de dia, colheita, regrowth, atualização da hotbar e round-trip de save; em Debug, quatro limites custaram 5,46 ms e a captura/restauração, 19,57 ms. A carga de runtime com o mesmo save isolado cruzou o limite de dia, encerrou normalmente e manteve 0 bytes de alocação no draw. A regressão completa, incluindo as duas tentativas iniciais do perfil sob throttling e a terceira execução padrão válida, está em [PROGRESS.md](docs/PROGRESS.md).

O clock de simulação avança com updates de gameplay: dez minutos simulados por sete segundos decorridos. O dia ativo vai das 6h às 2h e o cabeçalho mostra data e horário compactos em blocos de dez minutos. Diálogo, menu e prompt de sono pausam o mundo. Após uma hora simulada, a demo mostra uma notificação diagnóstica; o marcador do Pátio é reconciliado quando a área ativa é atualizada. O save normal ocorre na transição de fim de dia (sono ou colapso) e reutiliza o mesmo `save.json`; F5/F9 continuam como atalhos de desenvolvimento. O Lote 2 adiciona calendário, sono, colapso e migração de `calendarVersion`, sem autosave separado.

`playerSpeed` define a velocidade em pixels/s (90 por padrão); `runSpeedMultiplier` define o multiplicador de corrida (1,5) e `cameraSpeed` continua definindo a velocidade da câmera livre (60). O personagem usa spritesheet original 16×16, com poses idle/walk nas quatro direções; a escolha das poses pertence ao jogo. A colisão usa a AABB do frame completo (16×16 por padrão), e a câmera o mantém abaixo do painel de diagnóstico. `F3`/portais começam na posição inicial e no modo de acompanhamento. A posição do jogador/NPCs fora do snapshot ativo continua transitória; objetos runtime e marcadores temporais por área são reconstruídos do mesmo save multiárea.

## Recursos conversíveis — Fases 18A/18B/18C/18D

A Fazenda declara 18 recursos conversíveis em `Data/resources.json` v2, emitido por `scripts/art/generate_farm_map.py` junto com `Farm.tmj`: 13 árvores e 5 pedras, com IDs estáveis, camada visual `Tree_*`/`Rock_*` e footprint próprio. As árvores usam machado, 10 acertos intactos + 5 no toco; as pedras usam picareta e removem em 1 acerto, sem toco. Ao concluir cada transição, a árvore rende **12 madeira** ao virar toco e **5 madeira** ao ser removida; a pedra rende **1 pedra**. Golpes intermediários e ferramenta errada não rendem material. O catálogo é Game-owned e validado no startup e por `--validate-content`; a arte continua sendo exclusivamente a camada de profundidade existente.

Os 23 footprints físicos saíram da camada estática `Obstacles` (143→120 células) e são reidratados em runtime por `ResourceSession` + `ResourceCollisionHydrator` sobre o `DynamicObstacleGrid` da cena. A sessão pertence a `DemoGame` e sobrevive às trocas de área; a colisão estática de cercas, água e demais obstáculos nunca é liberada. Em mudança de estágio, a cena reaplica a colisão, invalida a navegação de NPCs e reconstrói o desenho: intacto mostra a camada inteira, toco mostra apenas a linha inferior (`stumpRows`) e removido não desenha a camada.

Madeira e pedra são itens `produce` empilháveis (`maxStack=99`) nos frames 26/27 do atlas `Farming.png` 128×64; os frames 0–25 existentes e o restante do pipeline MGCB foram preservados. A recompensa é pré-validada inteira com `Inventory.CanAdd`: se não couber, o último golpe é recusado sem alterar HP, estágio, colisão ou itens e a barra mostra `"Inventário cheio."`. Doze slots ocupados com espaço em pilha compatível continuam aceitando o material.

O estado de recursos acompanha o save principal em `DemoSaveData.Resources` (campo opcional e aditivo): lista esparsa por `areaId` + `instanceId`, com estágio e acertos restantes; ausência significa o estado autoral inicial. F5 grava inventário e recursos juntos, F9 restaura o último save válido sem conceder loot e a troca de área mantém a sessão viva. O candidato de sono/colapso inclui ambos e só publica depois da gravação bem-sucedida. O envelope v1, `CalendarVersion=1`, a escrita atômica e o limite de 1 MiB não mudaram. Inventários legados sem machado/picareta recebem uma reconciliação única em slots vazios; se não houver espaço, a pendência persiste e é consumida por um evento real de capacidade, sem recriar o kit inicial.

O 18D consolidou o caminho de produção: `ResourceActionExecutor` é a única execução de golpe usada por `DemoScene`, e `DayTransitionRunner` concentra a transação compartilhada de sono voluntário e colapso chamada por `DemoGame` — plano, candidato, validação, cena de destino, gravação e publicação, sem mutar o estado vivo antes do sucesso. A verificação automática passou a **1020 testes** em Debug e Release, com 0 falhas/0 skips; `--validate-content` retornou 0 erros/0 avisos nas três formas; o smoke de 180 frames iniciou na Fazenda com 318 updates/180 frames, 0 bytes no draw estável e recursos `0/0/0`; o perfil Release de 1800 frames iniciou no Pátio, com 1845 updates/1800 frames, `inactiveUpdates=0` e 0 bytes estáveis; 1000 ciclos de cena mantiveram cenas/texturas/entidades em `1/1/2` e terminaram com recursos `0/0/0`. O perfil não mede destruição de recursos na Fazenda.

O 18D encerra a Fase 18 no código e na verificação automática, mas permanece **intencionalmente parcial**: não há drop físico, RNG, regeneração, profissão, energia/XP, crafting, ferramenta melhorada nem UI nova de inventário. Os testes não instanciam `DemoScene`/`DemoGame` porque exigem `GraphicsDevice`; exercitam as mesmas classes de produção. A inspeção manual dos golpes, dos ícones/tooltips de madeira e pedra, do inventário cheio, de F5/F9, do sono, da troca de área e do reinício continua pendente, assim como aparência, input físico, áudio, Windows e Android. O próximo passo depende de autorização explícita; a Fase 19 não foi iniciada.

## Resolução virtual, câmera e escala

`rendering.internalWidth` e `rendering.internalHeight` definem a resolução interna (480×270 por padrão); `tileSize` define o tamanho esperado dos tiles (16), e `cameraSpeed` a velocidade de teste (60 pixels/s). Esses valores estão somente no JSON. `rendering.scalingMode` aceita `integer` ou `fit`; F2 altera o modo durante a execução. As opções são validadas antes de inicializar gráficos. Na demo, o tile deve caber na área interna e a janela inicial deve comportá-la.

Na janela padrão 960×540, **os dois modos produzem a mesma imagem**, em escala 2. F2 alterna o modo; não alterna fatores de zoom nem a resolução interna. O indicador `Escala` confirma a mudança na próxima amostra dos diagnósticos, normalmente em até um segundo. Para ver diferença de tamanho, use uma janela como 803×487 e pressione F2 novamente.

A escala inteira usa o maior múltiplo que cabe no backbuffer, com `PointClamp` e barras pretas centralizadas. Em 960×540, a área interna ocupa toda a janela em escala 2; em 803×487, ocupa 480×270, com barras de 161/162 pixels nas laterais e 108/109 em cima/baixo. Bordas opostas podem diferir em um pixel quando sobra dimensão ímpar.

`fit` usa a maior área compatível com o aspecto, arredondando a dimensão dependente para baixo até o pixel físico. Em 803×487, resulta em 803×451, com 18 pixels acima/abaixo; a quantização pode alterar a razão por menos de um pixel nessa dimensão. A amostragem continua nearest-neighbor: não há filtro bilinear, mas os pixels podem ter larguras/alturas desiguais. Use `integer` para uniformidade estrita.

A janela desktop é limitada à resolução interna mínima; uma tentativa de resize menor é corrigida pelo host. Durante um display sem área, o renderer suspende a apresentação sem criar target zero. A resolução do target permanece fixa; um reset do device recria seus recursos antes do próximo frame. Alterar a resolução interna exige reiniciar a demo; não há API especulativa de configuração dinâmica.

A câmera mantém posição contínua e arredonda para pixels inteiros somente no draw. A mesma posição arredondada é usada pelas conversões. Mundo, área interna e backbuffer têm conversões distintas; as barras são excluídas de `TryScreenToInternal`. A UI usa coordenadas lógicas multiplicadas pela escala da interface e permanece fixa enquanto o mundo se move; o zoom do mundo não a afeta. As camadas `Background`, `World` e `Foreground` têm passes explícitos, com ordem de chamadas preservada dentro de cada passe.

O atlas dos mapas preserva linhas de um pixel no chão e três marcadores quadriculados de um pixel; a linha amarela sobre o primeiro sprite demonstra a camada frontal. O mundo vem de três mapas Tiled JSON; a Fase 6 compõe os personagens com entidades da engine. F12 libera espaço para avaliar o padrão; F4 preserva a inspeção com câmera livre da Fase 2. A classe `DemoScene` do jogo implementa a API pública `IScene`; a engine não conhece seu personagem, tema ou regras.

## Escala independente da interface — Fidelidade 5.0 Lote 5C

A resolução interna continua fixa em **480×270**. A UI é desenhada em uma viewport lógica própria, multiplicada pela escala no passe de UI: **640×360** em 75%, **480×270** em 100%, **384×216** em 125% e **320×180** em 150%. O mundo não participa dessa transformação; câmera, zoom do mundo, culling, alvos e composição final continuam nos 480×270 internos. A conversão do ponteiro é `janela → interno → lógico`, usando a mesma apresentação e a mesma escala do desenho; letterbox continua sendo rejeitado.

A geometria do HUD, da hotbar, do menu, do tooltip, do diálogo e do prompt de sono é reconstruída no espaço lógico. Em 150% a hotbar mantém 12 slots, o menu mantém 4×3, o tooltip abre acima da barra e a barra de dicas trunca com `...` quando necessário; o menu compacta slot/gap/padding e o cabeçalho pode omitir a linha de áudio para preservar a hotbar. Em 100% a geometria histórica é preservada.

Com o menu aberto, o rodapé “Escala da interface” oferece `−`, valor e `+`. Cada clique muda 5 pontos, sem wrap ou repetição por botão mantido; os botões ficam desabilitados em 75/150. O clique é consumido uma única vez e a nova geometria só vale no update seguinte, evitando reaproveitar a posição sob a geometria nova. O controle não atua durante diálogo ou prompt de sono e não existe atalho global. A mudança é **somente de sessão**: `settings.json` e `save.json` não são reescritos.

## Diagnósticos e limites

O overlay informa FPS, UPS, intervalo médio entre frames, médias de CPU em update/draw, bytes alocados nesses trechos no thread do jogo e contagens de coletas de GC por geração no intervalo. A amostra usa tempo real monotônico, normalmente de um segundo; a última pode ser parcial quando `--frames` encerra o jogo.

Formatação e log ocorrem fora dos trechos medidos e podem alocar; o intervalo real entre frames inclui esse custo. A apresentação do backbuffer e outros threads ficam fora da medição de CPU/alocação dos callbacks. GC é contado para todo o processo. Tempos de CPU não medem GPU. Amostras iniciais incluem aquecimento; não representam desempenho estável.

No smoke normal da Fase 7, amostras após aquecimento registraram zero bytes em update/draw, com FPS/UPS próximos do alvo e variação de cadência registrada no progresso. Ativação de cenas, criação de batches e resize/reset podem alocar. Esses resultados curtos não garantem o comportamento de cenas futuras; a Fase 9 fez a validação representativa, com a limitação Windows documentada. O diálogo modal da Fase 7 também teve amostras estáveis com zero bytes em update/draw; abrir/avançar/layout e reset podem alocar. O perfil da 16E não abre menu nem tooltip; o resultado de **0 bytes de draw** cobre somente os quatro cenários instrumentados.

## Validação de cenas

`--scene-cycles N` usa o mesmo caminho de criação, entrada, saída e descarte das trocas manuais de área (`F3`). Uma cena e uma textura própria devem permanecer vivas depois de cada update. No encerramento, os dois contadores devem ser zero. O overlay também informa entidades ativas: jogador mais os NPCs do mapa, duas na demo. Fonte, spritesheet do personagem, atlas de terreno, batch, target e pixel branco compartilhados não entram nos contadores de cena.

Depois de 64 transições de aquecimento, o modo coleta heap gerenciado com GC completo no início e aproximadamente a cada quarto do total solicitado; também informa RSS. As coletas são exclusivas desse modo de diagnóstico e alteram o timing; não são executadas no jogo normal. As medidas são impressas, sem um limite arbitrário de memória que esconda crescimento. Interromper antes de completar retorna código 1.

Na Fase 7, 1000 transições medidas mantiveram cenas/texturas/entidades em **1/1/2**, chegando a **0/0/0** no descarte. O heap observado variou de 2387928 a 2397080 bytes; RSS ficou entre 137519104 e 139288576 bytes. Esse modo força trocas/coletas e não representa a cadência normal: houve 1078 updates e 1036 draws nessa execução. Isso é evidência para esta demo; não representa medição direta de memória de GPU ou garantia para conteúdos futuros. Na regressão 16E, 1000 transições terminaram com **1.065 updates / 1.015 draws**, recursos 0/0/0 após o descarte e heap observado de 2.640.832 a 2.662.752 bytes.

## Validação de conteúdo — Fase 15

`--validate-content [<diretório>]` executa a validação headless do conteúdo autorado sem criar `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. Sem caminho, a raiz é a pasta da aplicação (`AppContext.BaseDirectory`), que contém `Data/` e `Content/` copiados pelo build; com caminho, a raiz informada é usada. O comando não abre janela e não combina com os modos interativos.

A validação lê `Data/settings.json`, `Data/props.json`, `Data/player-animation.json`, `Data/dialogue.json`, os quatro JSONs de farming (`items.json`, `crops.json`, `farmland.json` e `farming-messages.json`), `Data/resources.json` e somente os mapas listados em `mapFiles`, incluindo a Fazenda e suas duas regiões. Ela confere o atlas `Farming` (128×64), itens, fases e frames únicos, referências cruzadas entre sementes/cultivos/produtos e as regiões de farmland contra limites do mapa, terreno sólido, portal, spawn do jogador, corredor/AABB de NPC e props autorados. Também valida tipos/instâncias de recursos, ferramenta existente e de categoria `tool`, coerência de `stumpRows`, camadas visuais, footprints, conflitos com farmland/props/spawns/portais/NPCs e ausência de colisão estática nas células convertidas. Reutiliza a mesma semântica do runtime: `MapAssets.Definition.Read`/`FindLinkErrors` para spawns, transições, NPCs e props, `TiledMapReader` para o subset Tiled e os mesmos leitores puros de configuração, props, animação e diálogo. Referências de textura declaradas em dados (`textureAsset` e `contentAsset`) precisam existir em `Content/` como fonte ou `.xnb`; caminhos absolutos ou com travessia são rejeitados. Para PNGs de origem, as dimensões são lidas do cabeçalho IHDR e confrontadas com quadros, recortes e dimensões declaradas do atlas. NPCs com `dialogueId` são conferidos contra o catálogo.

Os diagnósticos são ordenados por caminho, localização, nome, mensagem e requisito, com caminhos relativos e localização de JSON quando disponível. O conteúdo atual passa com **0 erros e 0 avisos**. Os códigos de saída são `0` para conteúdo válido (mesmo com avisos), `1` para erros de conteúdo e `2` para uso inválido; os modos existentes preservam seu comportamento. A regressão 16E repetiu a CLI na raiz de origem e nas saídas compiladas Debug e Release, todas com **0 erros e 0 avisos**.

Limites: a validação não cobre assets fixos no código (fonte e áudios), o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG ou o caminho `image` do tileset. Cobertura de glifos e paginação de diálogo continuam no runtime. Não há integração em build/CI nem saída legível por máquina. A Fase 15 está formalmente aceita e tagueada como `phase-15`; consulte [PROGRESS.md](docs/PROGRESS.md) e [ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Spritesheet e animação

[Player.png](src/CCChaos.Game/Content/Textures/Player.png) é um atlas original de 54×72, com frames 16×16, margem externa de 1 pixel e espaçamento de 2 pixels. Os índices percorrem linhas: down 0–2, up 3–5, left 6–8, right 9–11. Há um pixel de extrusão por borda de cada célula. MGCB mantém o tamanho original, formato Color, alpha premultiplicado e nenhum mipmap; os recortes excluem as margens. PointClamp e posições inteiras no draw completam a proteção contra bleeding.

[player-animation.json](src/CCChaos.Game/Data/player-animation.json) define `textureAsset`, geometria do atlas e `clips`. Cada clip possui `frames`, `frameDurationMilliseconds` positivo e `loop`. Idle usa um frame; walk alterna `[base, base+1, base, base+2]`, inicialmente 100 ms por frame. Editar esse JSON não recompila a textura; executar com build copia os dados atualizados para a saída. Não há hot reload. Frames fora do atlas, células incompletas, clips obrigatórios ausentes e JSON inválido geram diagnóstico com caminho e saída 1 durante LoadContent.

A engine fornece `SpriteSheet`, `AnimationClip` imutável e `AnimationPlayer` por instância. O player preserva o tempo ao receber novamente o mesmo clip; `Play(clip, restart: true)` reinicia. Clips sem loop mantêm o último frame e sinalizam término após sua duração completa. Avanço de tempo não percorre frames e aceita vários ciclos de uma vez. O JSON e a seleção de direção pertencem ao jogo; na diagonal, a pose vertical tem prioridade. Câmera livre deixa o personagem em idle na última direção.

`Game.Content` possui a fonte, o spritesheet do personagem e o atlas de terreno para toda a sessão; `PlayerAssets` apenas agrupa referências emprestadas e definições compartilhadas, sem cache ou segundo ContentManager. As cenas possuem estados de animação independentes e sua textura procedural de teste; nunca descartam o spritesheet. O encerramento descarta cenas/renderer antes de Game descartar Content.

## Mapas Tiled, colisão e portais

[Farm.tmj](src/CCChaos.Game/Data/Maps/Farm.tmj), [Courtyard.tmj](src/CCChaos.Game/Data/Maps/Courtyard.tmj), [Room.tmj](src/CCChaos.Game/Data/Maps/Room.tmj) e [Arena.tmj](src/CCChaos.Game/Data/Maps/Arena.tmj) são dados originais em `Data/Maps/`, fora do pipeline. `mapFiles` lista os arquivos relativos a Data, na mesma ordem de `text.sceneNames`; a primeira entrada é a cena de um jogo novo, enquanto o `areaId` salvo prevalece no load. `initialSpawn` nomeia a entrada inicial e a usada por `F3`. `tileSize` continua sendo a configuração esperada: os metadados obrigatórios `tilewidth`/`tileheight` de cada mapa devem corresponder a ela. O jogo valida essa consistência ao carregar.

Subset baseado no [formato JSON oficial](https://doc.mapeditor.org/en/stable/reference/json-map-format/) e nos [GIDs do Tiled](https://doc.mapeditor.org/en/stable/reference/global-tile-ids/):

| Item | Suporte atual |
|---|---|
| Mapa | Finito, orthogonal, right-down; dimensões positivas |
| Tilesets | Embutidos, atlas regular com margem/espaçamento; mesmo tamanho de tile do mapa; múltiplos firstgid sem sobreposição |
| Tile layers | Array numérico de GIDs com todas as células; zero vazio; visible e opacity entre 0 e 1 |
| Camadas lógicas | Propriedade string renderLayer: background (default), world ou foreground; ordem do arquivo preservada dentro de cada grupo |
| Colisão | Propriedade bool solid nos tiles; união de todas as camadas, inclusive ocultas; exterior sólido |
| Object layers | Pontos e retângulos sem rotação; id positivo único, name, type, posição e propriedades |
| Propriedades | string, bool, int e float em mapa, tileset, tile e objeto; valores preservados para o jogo |

Campos desconhecidos ou duplicados e recursos fora do subset falham com caminho/contexto. Não há suporte a mapas infinitos, base64/compressão, grupos/image layers, tilesets externos, imagens individuais, animação de tile, tileoffset não zero, parallax, tint/blend especiais, flags de transformação de GID, polígonos, objetos de tile ou templates. Metadados do editor explicitamente reconhecidos não têm efeito no runtime. Detalhes em [ARCHITECTURE.md](docs/ARCHITECTURE.md).

A propriedade string `contentAsset` do tileset aponta para o nome do XNB, por exemplo `Textures/Terrain`. `image` mantém o caminho relativo ao PNG para editar no Tiled; o runtime usa Content.Load. O atlas original tem borda extrudada, PointClamp e nenhum mipmap. `TileMapRenderer` empresta texturas e desenha apenas a faixa visível, incluindo tiles parciais. Mapas e textura são carregados no início e compartilhados entre cenas.

O jogo interpreta `mapId` string na raiz, objetos de type `spawn` como pontos nomeados e objetos de type `transition` como retângulos com propriedades string `targetMap` e `targetSpawn`. Novas áreas registradas nos dados não exigem alteração da engine. Na demo, objetos invisíveis são ignorados. Destinos, spawns, consistência dos tiles e sobreposição de spawn com paredes/portais são validados antes de ativar a primeira cena. O gatilho dispara com interseção de área positiva e aplica a troca no próximo Update; mero contato de bordas não dispara. `F3` e o diagnóstico de cenas têm prioridade sobre um portal pendente.

`TileCollision.IsBlocked` consulta a grade; `Move` exige uma área inicial livre e resolve X antes de Y, permitindo deslizar no eixo desobstruído. A varredura percorre as células atravessadas para impedir tunneling em cada eixo, sem biblioteca de física. Contato de bordas é permitido; cálculos intermediários em double e conversão conservadora para float evitam sobreposição por arredondamento. Não há colisão entre entidades, formas arbitrárias ou resolução automática de um spawn obstruído.

## Entidades e interação

`Entity` contém ID imutável, posição e tamanho; `EntityCollection` registra entidades ativas com ID único e ordem de inserção. Uma instância pertence a uma única coleção. Remover/Clear desativa e libera referências; a coleção não descarta assets do jogo. Candidatas de outra coleção, inativas e a própria entidade são ignoradas por `InteractionQuery`. A consulta mede distância entre bordas de AABBs, inclui o limite configurado e desempata por ID ordinal. Não impõe direção ou linha de visão.

A demo usa composição: `DemoCharacter` junta entidade e animação; `DemoNpc` adiciona a patrulha e a resposta. O jogador tem ID `player`. Cada ponto Tiled de type `npc` define `entityId`, `patrolDistance`, `patrolSpeed` e `responseText`; IDs de NPC são explícitos, globalmente únicos e não podem usar o ID reservado do jogador. Os exemplos são `courtyard.greeter` e `room.greeter`. Reordenar os objetos ou recriar a cena não altera esses IDs. Origem e `patrolDistance` precisam estar alinhadas à grade de tiles, e o corredor autorado precisa estar livre de tiles sólidos; distância zero permite um NPC parado. Desde a Fase 14, o NPC de 1×1 tile patrulha por BFS determinística em quatro direções sobre a grade dinâmica, valida o próximo waypoint antes de mover e replaneja sob demanda após `P`/`Delete`; pegadas maiores são rejeitadas explicitamente.

`interactionRange` define o alcance em pixels (24 inicialmente), entre as bordas; `interactionResponseSeconds` define a duração da resposta (3 segundos). Fora do alcance, o NPC patrulha; perto do jogador, para e se volta a ele pelo eixo predominante. O contorno azul passa a amarelo quando selecionado e dourado durante a resposta. A Fase 6 introduziu a resposta no rodapé e o contador por interação, sem repetir por tecla mantida. Na Fase 7, a interação também abre o diálogo descrito abaixo; o retorno breve aparece após o fechamento. A câmera livre desabilita essa ação. O mundo pausa durante o diálogo e a barreira de liberação; depois disso, o jogador pode mover-se durante a mensagem breve do rodapé. Seus três segundos contam tempo de gameplay, mantendo a política da Fase 6. NPCs não bloqueiam fisicamente outras entidades.

Updates seguem jogador e NPCs na ordem do mapa. Na Fase 10, a engine introduz `DepthSortKey` e `DepthSort` para ordenação determinística de profundidade por Y dos pés (`FeetY`), desempate estável por ID ordinal, parte e sequência. Personagens e objetos altos de cenário (`props`) são reunidos em um único buffer pré-alocado `_drawOrder` na cena, ordenados a cada frame com zero alocações no desenho/ordenação; a navegação BFS é um caminho separado e aloca arrays transitórios quando replaneja. Props são definidos em `Data/props.json` (como a árvore 16×48 com footprint 16×16 e `VisualOffset = (0, -32)`), posicionados via Tiled e com colisão restrita aos tiles da pegada. Personagens acima do pé do prop são desenhados atrás de sua copa; abaixo, na frente do tronco. A camada estática `Foreground` (Overhang) desenha por cima após o passe ordenado. Todos compartilham a textura de Content e os clips gerenciados de PlayerAssets, com reprodução por instância. A entrada registra as entidades e a saída as desativa; o descarte deve terminar com cenas/texturas/entidades em 0/0/0.

`EntityState` guarda somente `id`, `x` e `y`; tamanho pertence à definição. `CaptureState` aloca apenas quando solicitado, e `RestoreState` exige o mesmo ID. A demo também captura o contador de interações em `DemoNpc.State`; temporizadores, animação, seleção e recursos são transitórios. A prova verificou round-trip JSON e restauração. Na Fase 8 esses snapshots entram no slot descrito abaixo. `F3`/portais continuam reiniciando posição/contagem da área de destino; não há um estado global de todas as áreas.

## UI e diálogo

[dialogue.json](src/CCChaos.Game/Data/dialogue.json) contém um array `dialogues`: cada entrada tem `id`, `speaker` e `lines`. O NPC referencia a conversa pela propriedade string `dialogueId` no mapa. A conversa do pátio gera quatro páginas, e a da sala, três. Editar os textos requer copiar os dados com build; não recompila assets nem oferece hot reload. Referências ausentes, IDs repetidos, textos vazios, campos desconhecidos e caracteres não cobertos pela fonte produzem erro de carregamento com origem.

A fonte continua sendo DejaVu Sans, com cobertura U+0020–U+00FF e avisos preservados. O conteúdo é normalizado para Unicode NFC, permitindo acentos brasileiros compostos/decompostos que resultem nos glyphs disponíveis. Caracteres fora da cobertura são rejeitados, em vez de aparecerem silenciosamente como `?`. A quebra usa `SpriteFont.MeasureString` para o candidato inteiro, respeitando métricas/kerning. Preserva parágrafos, normaliza espaços e divide palavras longas por elementos Unicode completos, sem separar pares surrogate ou marcas combinantes.

O catálogo prepara todas as linhas/páginas no carregamento, conferindo largura e altura reais. Falas longas viram várias páginas; não são truncadas. `DialogueSession` da engine controla apenas a sequência. `DemoDialogue` do jogo desenha fundo, borda, speaker, indicador de página e controles no passe UI existente, na resolução interna e independente da câmera. Não cria texturas, fonte, ContentManager ou um sistema de widgets. Resize/F2 preserva as medidas internas; mudar a resolução interna/fonte exige reconstruir o layout, atualmente pelo reinício.

O host captura input em todo update. Enquanto a caixa está aberta, apenas a conversa recebe avançar/cancelar; posição, animação, patrulha, câmera, `F3` e portais ficam pausados. F2/F12, resize e fechar a janela continuam disponíveis. A confirmação que abre a conversa não avança a primeira página; manter pressionado não repete. `Esc` tem prioridade sobre avançar e fecha a caixa. A última confirmação encerra a sessão. `GameplayInputGate` bloqueia o frame de fechamento e aguarda liberação de movimento, E/Enter/Espaço, Esc, `F3` e F4 antes de retomar o mundo, impedindo ações residuais. A barra de dicas mostra uma instrução para soltar as teclas enquanto aguarda.

A barra de dicas da Fase 6 volta ao fechar; temporizadores de gameplay pausam junto do mundo. Conversas e foco são transitórios e não entram em snapshots. Um portal já solicitado tem prioridade sobre abrir conversa; o diagnóstico `--scene-cycles` não abre diálogos. Limites atuais: conversas lineares por teclado, sem escolhas, mouse, efeitos de digitação, scroll, layout geral de widgets ou persistência da UI. A Fase 8 acrescenta áudio e save/load sem persistir a UI.

## Áudio e persistência — Fase 8

`audio.musicVolume` e `audio.effectsVolume` são valores finitos entre 0 e 1; `audio.muted` é booleano. Os valores iniciais são 10%/35%, sem mute. Há uma música original curta em loop e um efeito original ao abrir conversa com NPC. F6/F7/F8 mostram os níveis no painel; F7 pode ser ouvido na próxima interação. Perder foco pausa a música e interrompe o efeito; recuperar foco retoma a música. Ausência de dispositivo de áudio permite execução silenciosa com aviso; assets ausentes/corrompidos continuam erros de conteúdo. Nesta sessão, PipeWire estava **mudo e em 0%**; o agente preservou a configuração do sistema. Para conferir som, ajuste a saída pelo controle de áudio do desktop.

Um slot `save.json` contém `version: 1` e `data`: `areaId`, `player` (id/x/y), `npcs` (entity/interactionCount), `audio` (volumes/mute), o tempo do mundo e os estados multiárea. Desde o Stage 17B, o campo opcional `farming` embute o último dia processado, o inventário de 12 slots e as células de farming modificadas; o Stage 17C preservou esse contrato, rejeita o objeto malformado, limita áreas/células e mantém saves anteriores sem o campo como legado válido, iniciando a sessão no dia corrente do mundo com o inventário inicial uma única vez. Salvar é explícito, em F5; iniciar o jogo tenta carregar o slot, e F9 restaura novamente. **Fechar não salva automaticamente.** NPCs, farming e objetos são identificados por IDs estáveis; animação, câmera livre, patrulha, navegação, diálogo e timers são transitórios. O contador satura em Int32.MaxValue, sem impedir novas conversas. Ao carregar, a câmera volta a acompanhar o jogador. F9 válido tem prioridade sobre `F3`/portal no mesmo update; F5 não captura jogador sobre portal nem durante conversa.

O diretório padrão vem de `Environment.SpecialFolder.LocalApplicationData` mais `CCChaos/Demo`: normalmente `~/.local/share/CCChaos/Demo` no Linux e `%LOCALAPPDATA%/CCChaos/Demo` no Windows. O caminho efetivo é escrito no log. Não é a pasta do checkout, de Content nem do executável. O override exige caminho absoluto, por exemplo:

```sh
dotnet run --project src/CCChaos.Game -- --save-directory /tmp/ccchaos-manual-save
dotnet run --project src/CCChaos.Game -- --frames 180 --save-directory /tmp/ccchaos-smoke-save
```

A gravação serializa UTF-8 em temporário único no mesmo diretório, faz flush/fecha e publica por substituição do arquivo. Falhas anteriores à publicação preservam o slot; só o temporário criado nessa operação pode ser removido. Não há garantia de durabilidade contra corte de energia, coordenação entre processos nem limpeza automática de temporários órfãos. Leitura/gravação limitam o slot a 1 MiB; operações pequenas são síncronas e podem alocar/pausar somente quando solicitadas.

Arquivo ausente inicia uma sessão padrão. JSON inválido, campos duplicados/desconhecidos, área/IDs/posições/conjunto de NPCs/volumes inválidos ou erro de I/O geram aviso, preservando arquivo e sessão corrente. No startup, usa a sessão padrão. Versões antigas/futuras são recusadas sem migração inventada. F5 explícito pode substituir o slot existente, inclusive um slot inválido/incompatível; não há sobrescrita automática nem backup. As mensagens resumidas estão nos dados; o diagnóstico técnico vai ao terminal. `--scene-cycles` ignora o slot e desabilita salvar/carregar para manter a prova independente de dados locais.

## Conferência manual aceita da Fase 8

As Fases 0–7 já foram aceitas. Com o SDK configurado, execute o jogo e confira:

1. Música em loop e efeito ao conversar; F6/F7 alteram os níveis, F8 silencia/retoma. Trocar o foco pausa/retoma a música. Verificar ausência de estalos perceptíveis na junção do loop e volume confortável.
2. Visitar a outra área, conversar, mover-se, escolher volumes/mute e pressionar F5. Mover-se/alterar volumes; F9 deve restaurar área, posição e ajustes. Fechar sem salvar e executar novamente deve restaurar o mesmo slot.
3. Durante conversa, F5/F9 não salvam nem trocam a cena; soltar as teclas ao fechar mantém a barreira. Conferir mensagens, acentos e painel; F2/F4/F12, resize, portais, colisão e animação continuam funcionando. Arquivos corrompidos/versões incompatíveis já foram exercitados automaticamente em diretórios isolados.

O proprietário confirmou som e comportamento e autorizou a Fase 9.

## Perfil reproduzível — Fase 9

Com Release já compilado, sem debugger e sem outra prova gráfica em paralelo:

```sh
dotnet run --project src/CCChaos.Game -c Release --no-build -- --profile 3600
```

O input controlado percorre cenas originais, conversa com NPC, caminha, mantém contato com parede, move câmera livre e volta ao ponto inicial. A prova valida movimento/contato, modal, câmera e contadores de recursos. O roteiro é específico aos mapas/defaults da demo; modificar spawn, obstáculos, velocidades ou bindings sem adaptar o diagnóstico pode invalidá-lo. Não representa jogos com centenas de NPCs ou conteúdo ainda inexistente.

O roteiro concentra os eventos nos primeiros ~1.100 updates, com aquecimento/eventos fora das janelas estáveis; o restante do limite de frames permanece ocioso. O perfil inicia explicitamente no Pátio e concentra as quatro janelas nesse trecho inicial; mede CPU de update/draw, alocações do thread, intervalo real entre draws, média/p95 pelo método nearest-rank e máximo. FPS/UPS usam contagens separadas nas janelas; catch-up pode produzir quantidades distintas. Linhas `PROFILE` contêm JSON com chaves em English para comparação. GC cobre a execução desde antes de criar Game; memória é capturada após descarte, sem forçar coleta e inclui buffers do diagnóstico. Coletas/formatação do relatório não entram nas janelas estáveis.

Uma execução de 3600 draws na referência teve cerca de **59,6–59,8 FPS**, aproximadamente 60 UPS e **zero bytes em update/draw** nas quatro janelas. P95 de intervalo foi aproximadamente 17,0–17,2 ms; houve pico de 35,7 ms no diálogo. Isso não garante todos os frames abaixo de 16,67 ms nem mede GPU. Não surgiu gargalo demonstrado nos callbacks medidos; nenhuma otimização, interpolação, pooling ou troca de timestep foi introduzida. Resultados completos e limitações estão em PROGRESS.md.

Na regressão da Fase 14E, com a navegação de NPCs ativa, o draw continuou em **0 bytes**, mas as janelas de update registraram alocações transitórias do BFS quando uma perna de patrulha foi replanejada. A referência antiga de zero bytes em update/draw não deve ser interpretada como zero alocações universais.

## Menu do jogador — Fase 24

Abra com **E ou Esc**. O menu começa no Inventário e pausa a simulação. **Tab / Shift+Tab** percorrem as dez abas dentro do menu. Clique nas abas ou use as setas para navegar pelo conteúdo. **Enter** seleciona o slot da hotbar ou confirma um controle focado. **Espaço** pega ou coloca a pilha focada no Inventário. **E / Esc** e o botão **X** cancelam a confirmação antes de fechar o menu. A hotbar volta ao sair e a barreira aguarda a soltura das ações.

- A mochila mostra 36 posições. A primeira linha é a hotbar real de 12 slots. Clique esquerdo pega ou coloca a pilha, e também aceita arrastar de um slot a outro. Clique direito pega ou transfere uma unidade. Quando o destino tem outro item, a troca deixa esse item no cursor. Devolva a sobra ou o item trocado a um slot para publicar o conjunto. Antes disso, trocar de aba, fechar, perder foco ou redimensionar restaura os slots originais. Soltar fora não descarta itens.
- O organizador soma pilhas compatíveis e preserva a posição das ferramentas e armas. A lixeira exige confirmação e só aceita uma pilha desprotegida. O descarte não gera receita ou item no chão.
- O Mapa usa as conexões reais entre Fazenda, Pátio, Sala e Arena. A Sala fica indicada pelo acesso no Pátio. A aba Social mostra os NPCs e sua área atual. Habilidades, Artesanato, Animais, Poderes e Coleções indicam os sistemas indisponíveis. A colocação diagnóstica por P não usa itens do catálogo. O menu não concede receitas.
- A roda percorre listas e Opções. Opções ajusta idioma, volume, mute, apresentação inteira/ajuste, zoom, escala da UI, dicas, clarões e neve. Preferências de uma sessão de catálogo ficam em `title-options.json`, ao lado dos perfis. O áudio dos saves antigos continua como fallback para catálogos sem preferência de som. Os controles de gameplay continuam definidos em `Data/settings.json`.
- Sair do jogo permite voltar ao título ou encerrar pelo MonoGame. Os dois caminhos pedem confirmação. O último F5 ou sono bem-sucedido continua sendo o ponto de restauração. F9 mantém a regra histórica de selecionar o primeiro slot depois de carregar.

Para testar com dados isolados, use os exemplos abaixo. O roteiro cria duas partidas sintéticas, injeta teclado no loop MonoGame e grava as capturas do render target. A pasta de catálogo do roteiro deve estar vazia.

```bash
WORK="$(mktemp -d /tmp/ccchaos-menu.XXXXXX)"
./play --release -- --player-menu-tour --save-root "$WORK/catalogo" --title-capture "$WORK/capturas"
./play --release -- --title-reopen --save-root "$WORK/catalogo"
./play -- --save-root "$WORK/manual"
```

No teste manual, alterne os dois idiomas, abra o menu com E/Esc no meio de uma ação, confira a pausa e retome. Teste troca, divisão, merge parcial, lixeira, abas, hotbar, F5/F9, posições do Mapa após portais, opções/resize e saída cancelada/confirmada. Use a mesma raiz manual no reinício para conferir perfil e preferências. [Capturas e resultados](docs/PROGRESS.md).

## Publicar Linux e Windows — Fase 23

Os pacotes entregam uma **versão de desenvolvimento** do mesmo Game DesktopGL e da mesma Engine. Para publicar localmente os dois alvos, use Bash, Python 3.11 ou superior e o SDK já indicado em `global.json`.

```bash
scripts/publish.sh --version 0.23.0-dev.2 --target both
# Próxima publicação, em outro diretório novo.
scripts/publish.sh --version 0.23.0-dev.3 --target both
# Também há --target linux, --target windows e --output NOVO_DIRETÓRIO.
```

A saída padrão é `artifacts/release/<versão>/`. O argumento posicional antigo continua aceitando outro diretório novo. Os subdiretórios passam a ter os mesmos nomes versionados dos archives. Caminho relativo explícito é resolvido a partir da pasta de chamada. O pipeline recusa destino existente, copia as entradas de build para um staging privado e publica todos os alvos solicitados por uma renomeação final. Nenhuma etapa envia arquivos pela rede. O restore pode consultar as fontes NuGet declaradas e usa cache HTTP temporário, sem desabilitar auditoria.

A pasta contém o apphost, runtime .NET 10.0.14, Engine, Game, bibliotecas nativas do RID, dados JSON/Tiled e XNB do MGCB, além dos avisos do runtime e das dependências. Não é preciso instalar SDK ou runtime .NET no computador do jogador. O script usa publish autocontido, sem trimming, AOT ou single-file. Mantém a configuração histórica de ReadyToRun desativado no publish e o JIT padrão. Usa `DOTNET_ROOT` ou o SDK local registrado em AGENTS. A versão do runtime fica explícita no script e pode ser escolhida deliberadamente com `CCCHAOS_RUNTIME_VERSION` dentro de .NET 10, desde que os runtime packs correspondentes estejam disponíveis e a publicação seja revalidada.

`release.json` separa versão do pacote e versão do assembly e registra SDK, runtime, TFM, MonoGame, RID, HEAD, estado dirty e SHA-256 das entradas copiadas. Esse digest cobre nomes e bytes do snapshot de build, incluindo documentação copiada. A exportação sem Git usa HEAD e dirty desconhecidos. O envelope de save continua v1, independente do número do pacote. `MANIFEST.json` verifica os arquivos e tamanhos extraídos, sem auto-hash. `SHA256SUMS` verifica os archives. As somas são verificações de integridade, sem assinatura. A receita é repetível com as entradas registradas. Metadados de archive e ambiente de build podem mudar os bytes entre execuções.

```bash
RELEASE="$(realpath artifacts/release/0.23.0-dev.2)"
(cd "$RELEASE" && sha256sum -c SHA256SUMS)
python3 scripts/release_package.py verify "$RELEASE/CCChaos-0.23.0-dev.2-linux-x64.tar.gz"
python3 scripts/release_package.py verify "$RELEASE/CCChaos-0.23.0-dev.2-win-x64.zip"
```

Linux requer x64 glibc, bibliotecas de sistema compatíveis com .NET 10 e sessão gráfica com OpenGL. Use OpenGL 3.0 ou superior. A referência DesktopGL também descreve OpenGL 2.0 com `ARB_framebuffer_object`. SDL2 e OpenAL acompanham o jogo. No Linux, também são necessárias as bibliotecas carregadas pelo backend escolhido no host, incluindo componentes gráficos e áudio quando usados. No Windows, use uma edição x64 suportada pelo .NET 10 e driver OpenGL compatível. Consulte a [matriz do .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md), [DesktopGL](https://docs.monogame.net/articles/getting_started/platforms.html) e o [guia de distribuição MonoGame](https://docs.monogame.net/articles/getting_started/packaging_games.html).

### Instalar, verificar e atualizar

Copie ou extraia a pasta completa para um diretório novo. O conteúdo é resolvido pela localização do executável. O jogo distribuído usa caminho de dados estável, fora da instalação.

- Linux usa `$XDG_DATA_HOME/CCChaos/Demo` se a variável for absoluta, com fallback `~/.local/share/CCChaos/Demo`.
- Windows usa `%LOCALAPPDATA%\CCChaos\Demo`, resolvido pela API .NET.
- `--save-root DIR` seleciona um catálogo e `--save-directory DIR` seleciona `DIR/save.json`. `--data-root` mostra o padrão da distribuição. `--personal` mantém a resolução histórica. `./play` continua isolado sem essa opção. O apphost de desenvolvimento sem marcador mantém seu comportamento anterior. Nenhum save é movido automaticamente.

No Linux, verifique o tar e a permissão do apphost. Este exemplo usa somente dados isolados.

```bash
WORK="$(mktemp -d /tmp/ccchaos-desktop.XXXXXX)"
tar -xzf "$RELEASE/CCChaos-0.23.0-dev.2-linux-x64.tar.gz" -C "$WORK"
GAME="$WORK/CCChaos-0.23.0-dev.2-linux-x64/CCChaos.Game"
(cd /tmp && "$GAME" --version && "$GAME" --validate-content)
"$GAME" --frames 180 --save-directory "$WORK/slot-smoke"
"$GAME" --save-root "$WORK/catalogo-manual"
```

No PowerShell em uma máquina Windows x64, copie o ZIP e o `SHA256SUMS`. Compare a linha do ZIP antes de extrair.

```powershell
$Archive = (Resolve-Path .\CCChaos-0.23.0-dev.2-win-x64.zip).Path
Get-FileHash -Algorithm SHA256 $Archive
Get-Content .\SHA256SUMS
$Work = Join-Path $env:TEMP ("CCChaos-Test-" + [guid]::NewGuid())
Expand-Archive -LiteralPath $Archive -DestinationPath $Work
$Game = Join-Path $Work "CCChaos-0.23.0-dev.2-win-x64\CCChaos.Game.exe"
& $Game --version
& $Game --data-root
& $Game --validate-content
& $Game --frames 180 --save-directory (Join-Path $Work "slot-smoke") 2>&1 | Tee-Object (Join-Path $Work "smoke.log")
$LASTEXITCODE
& $Game --save-root (Join-Path $Work "catalogo-manual")
```

Em ambos os hosts, confirme título, duas partidas independentes, Novo/Carregar, idioma, foco/DPI, zoom e áudio. Teste agricultura, Arena, F5/F9, sono e retorno ao título. Reabra com a mesma raiz e compare os saves. A execução Windows desta versão ainda depende dessa inspeção. O Linux foi testado pelo pacote extraído, em Manjaro. Não se infere suporte a todas as distribuições.

Para atualizar, feche o jogo e faça backup de **toda a raiz de dados**, incluindo preferências. Extraia a versão nova em outra pasta, confira somas e metadados e abra a mesma raiz. Em regressão após uma migração, experimente a instalação anterior com uma cópia do backup anterior. Guarde as duas instalações. APIs da Engine podem evoluir com o consumidor em desenvolvimento. Recompile e valide Game e Engine juntos, atualize dependências deliberadamente e substitua o pacote inteiro. O fluxo de desenvolvimento permanece `dotnet build/test` e `./play`.

Para reproduzir a prova A/B apenas em pasta sintética, use A com `--title-cycles 100 --save-root DIR`. B abre a dupla com `--title-reopen --save-root DIR`, e a opção adicional `--title-advance-fixture` grava pela rotina de sono apenas o perfil João do roteiro. Após fechar, reabra B sem essa opção e compare o save de Lúcia e `title-options.json` com o backup. Esse modo exige a dupla sintética do diagnóstico.

## Conferência Windows — limitação documentada da Fase 9

A Fase 9 foi aceita sem execução Windows. Esta conferência continua recomendada para validar o pacote naquele OS, mas não é pré-requisito do aceite já registrado nem da tag `phase-9`.

Copie `artifacts/release-review/win-x64` inteiro para uma máquina x64 com Windows compatível e driver OpenGL. No PowerShell, na pasta copiada:

```powershell
.\CCChaos.Game.exe --frames 180 --save-directory "$env:TEMP\CCChaos-Phase9-Save"
$LASTEXITCODE
.\CCChaos.Game.exe --save-directory "$env:TEMP\CCChaos-Phase9-Save"
```

1. O smoke abre a janela, mostra diagnósticos e retorna **0**, com recursos de cena 0/0/0 no log. Não precisa instalar SDK/runtime .NET. Registrar versão do Windows, CPU/GPU, driver e escala do desktop usados.
2. Na execução interativa: mover/colidir, portais/`F3`, animação/NPC/diálogo e acentos; F2 em 803×487, F4/F12, resize/minimizar/restaurar e foco. Conferir nitidez/letterboxing e legibilidade com escala do desktop diferente de 100%, se disponível.
3. Conferir áudio/F6–F8 e pausa por foco; salvar F5, alterar estado, restaurar F9, fechar/reabrir e validar o mesmo slot. Diálogo deve bloquear F5/F9 até liberação. Fechar a janela sem exceção.
4. No Linux, conferir a pasta publicada em execução interativa com os mesmos controles. Confirmar se ocorre pausa perceptível depois do aquecimento; máximos isolados de frame não são automaticamente um gargalo da engine.

Enviar o resultado, se esta validação futura for executada. A Fase 9 foi aceita com esta limitação e recebeu a tag `phase-9`; a ausência de execução Windows continua registrada e não deve ser convertida em alegação de compatibilidade. O plano Android detalhado está em ARCHITECTURE.md; não foi criado projeto/workload Android.

## Assets e licenças

[DEPENDENCY-NOTICES.txt](DEPENDENCY-NOTICES.txt) preserva os textos originais de MonoGame, SDL, NVorbis e OpenAL Soft (LGPL v2 e avisos adicionais), com referências às fontes correspondentes. O script também copia os avisos originais do runtime pack .NET como DOTNET-LICENSE.txt/DOTNET-NOTICES.txt. As bibliotecas nativas permanecem arquivos separados, sem alteração. Estes textos legais preservam seus idiomas originais.

Os marcadores quadriculados e o pixel branco são gerados pelo código e originais do projeto. Os três mapas, `Content/Textures/Terrain.png` e os atlas de fazenda do 6A também são originais, criados para esta demonstração; nenhum tileset externo foi incorporado. SHA-256 de Terrain.png: `0b3fdae712319858c24fe6aae65e8c94cf61072a1342a2bd919eb013b063fa45`. `Content/Textures/Player.png` também é original: arte de diagnóstico criada para este projeto na Fase 4, sem material externo. SHA-256: `63df2ef1247f58815a441edd0fcb51874afe9e49354c16fe9ea6da82f0926131`. `Content/Textures/Props.png` é arte de diagnóstico original criada na Fase 10 (árvore 16×48), sem material externo. SHA-256: `a3ce73185827db809e4b4eada04fea31cefce62e2450c958ee3d6ba9fce93d8d`. `Content/Textures/FarmTerrain.png` e `Content/Textures/FarmProps.png` são arte original do Lote 6A, desenhada por `scripts/art/generate_farm_art.py` sem material externo. SHA-256: FarmTerrain `54c96f138ed6bf58addc0e6d8dffe173830ea5ca4674482fda8f2bacb955be00`; FarmProps `4c086e68e46b50e19da81aace6874c2e721c74876db35e0ea36567e55a319fa9`. `Content/Farming.png` também é arte original do projeto, ampliada no 18B com os ícones de machado/picareta; SHA-256: `5987adb688458a5bf5b31af07520d7a65199dcb2ee85760a636bffe2b0e773b8`. Os arquivos `Content/Audio/Music.wav` (8 s) e `Interact.wav` (0,18 s) são originais, sintetizados para a Fase 8 com ondas triangulares/envelopes, sem amostras ou melodias de terceiros; PCM mono 16 bits/22050 Hz. SHA-256: Music `ea6bdbd769229ff6d9207dda1052c7aa7ef0ba16beba6f6abe031dd172889f81`; Interact `e78253efe3ee87ef7cbb6131d2da5cebb164e39361b0f22cea214b87bbd07184`. A única arte externa incorporada é a fonte **DejaVu Sans**, do [projeto DejaVu Fonts](https://dejavu-fonts.github.io/), com [licenças e avisos originais](https://dejavu-fonts.github.io/License.html) preservados abaixo. O PNG usado no experimento da Fase 0 continua fora da demo; o personagem incorporado agora é outro asset original.

### Avisos da fonte incorporada

Arquivo `src/CCChaos.Game/Content/Fonts/DejaVuSans.ttf`, copiado sem alteração do pacote `ttf-dejavu 2.37+18+g9b5d1b2f-8`. SHA-256: `6038a160b491e121c1f12c7bccb4a9c8730296e3adc1086a059404ed84b7451c`. Abaixo, os avisos aplicáveis a DejaVu Sans, preservados no idioma original. A seção TeX Gyre DJV Math do pacote não se aplica a este arquivo.

```text
Fonts are (c) Bitstream (see below). DejaVu changes are in public domain.
Glyphs imported from Arev fonts are (c) Tavmjong Bah (see below)


Bitstream Vera Fonts Copyright
------------------------------

Copyright (c) 2003 by Bitstream, Inc. All Rights Reserved. Bitstream Vera is
a trademark of Bitstream, Inc.

Permission is hereby granted, free of charge, to any person obtaining a copy
of the fonts accompanying this license ("Fonts") and associated
documentation files (the "Font Software"), to reproduce and distribute the
Font Software, including without limitation the rights to use, copy, merge,
publish, distribute, and/or sell copies of the Font Software, and to permit
persons to whom the Font Software is furnished to do so, subject to the
following conditions:

The above copyright and trademark notices and this permission notice shall
be included in all copies of one or more of the Font Software typefaces.

The Font Software may be modified, altered, or added to, and in particular
the designs of glyphs or characters in the Fonts may be modified and
additional glyphs or characters may be added to the Fonts, only if the fonts
are renamed to names not containing either the words "Bitstream" or the word
"Vera".

This License becomes null and void to the extent applicable to Fonts or Font
Software that has been modified and is distributed under the "Bitstream
Vera" names.

The Font Software may be sold as part of a larger software package but no
copy of one or more of the Font Software typefaces may be sold by itself.

THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS
OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF COPYRIGHT, PATENT,
TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL BITSTREAM OR THE GNOME
FOUNDATION BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, INCLUDING
ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL DAMAGES,
WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF
THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM OTHER DEALINGS IN THE
FONT SOFTWARE.

Except as contained in this notice, the names of Gnome, the Gnome
Foundation, and Bitstream Inc., shall not be used in advertising or
otherwise to promote the sale, use or other dealings in this Font Software
without prior written authorization from the Gnome Foundation or Bitstream
Inc., respectively. For further information, contact: fonts at gnome dot
org.

Arev Fonts Copyright
------------------------------

Copyright (c) 2006 by Tavmjong Bah. All Rights Reserved.

Permission is hereby granted, free of charge, to any person obtaining
a copy of the fonts accompanying this license ("Fonts") and
associated documentation files (the "Font Software"), to reproduce
and distribute the modifications to the Bitstream Vera Font Software,
including without limitation the rights to use, copy, merge, publish,
distribute, and/or sell copies of the Font Software, and to permit
persons to whom the Font Software is furnished to do so, subject to
the following conditions:

The above copyright and trademark notices and this permission notice
shall be included in all copies of one or more of the Font Software
typefaces.

The Font Software may be modified, altered, or added to, and in
particular the designs of glyphs or characters in the Fonts may be
modified and additional glyphs or characters may be added to the
Fonts, only if the fonts are renamed to names not containing either
the words "Tavmjong Bah" or the word "Arev".

This License becomes null and void to the extent applicable to Fonts
or Font Software that has been modified and is distributed under the
"Tavmjong Bah Arev" names.

The Font Software may be sold as part of a larger software package but
no copy of one or more of the Font Software typefaces may be sold by
itself.

THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL
TAVMJONG BAH BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.

Except as contained in this notice, the name of Tavmjong Bah shall not
be used in advertising or otherwise to promote the sale, use or other
dealings in this Font Software without prior written authorization
from Tavmjong Bah. For further information, contact: tavmjong @ free
. fr.
```

### Verificação manual 19C

```bash
SAVE_DIR="$(mktemp -d /tmp/ccchaos-19c-manual.XXXXXX)"
./play --build -- --save-directory "$SAVE_DIR"
# Após F5, feche e reabra na mesma sessão do terminal.
./play -- --save-directory "$SAVE_DIR"
```

1. Na Fazenda, confira a espada no slot 7. Vá ao Pátio, leia a placa e entre na Arena pelo sul.
2. Na Arena, teste contato, desvio, guarda, espada e pausa. Confira o HUD com diagnósticos desligados, F2, resize e escala nos extremos.
3. Derrote o gel em 12 acertos. Salve antes de coletar e depois da coleta em tentativas distintas. Confira o encontro, o HP e o inventário após F9 e após reiniciar.
4. Saia ferido e volte. Confira HP preservado e gel renovado. Deixe o jogador desmaiar e confira o retorno com 10 HP no mesmo dia. Teste sono e colapso em tentativas separadas.
5. Em cópia de um save legado isolado, confira a oferta de espada na placa, a recusa com inventário cheio e a concessão após liberar espaço. Confira hotbar, NPCs, cultivos, cercas e pedras.

```bash
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-19c-arena.XXXXXX)" --profile-arena 1800
```

O relatório `PROFILE` informa perseguições, investidas, acertos, bloqueios, contatos, coletas, loads e transições observados. O roteiro restaura intencionalmente o snapshot anterior à coleta e confirma uma unidade no inventário final. Consulte os resultados no [progresso da 19C](docs/PROGRESS.md).

## Fase 20: atmosfera e efeitos

A regressão automatizada no Linux passou com **1.108 testes** em Debug e Release. O andamento das provas de execução está no [relatório da fase](docs/PROGRESS.md).

A Fazenda e o Pátio compartilham clima diário e previsão. Chuva e tempestade molham os solos arados externos. A Sala tem um quadro com a previsão, acessado por `X` ou clique direito. A Arena é protegida e tem iluminação própria. O menu permite alternar **Efeitos de clarão**, desligados inicialmente, e ajustar a opacidade da neve, inicialmente 65%. As duas preferências duram a sessão.

A noite segue o horário de cada estação, com luzes locais e UI independente. Ferramentas e espada têm poses cardinais originais. As ações confirmadas geram partículas. A árvore em queda é temporária e o toco já responde pela colisão e pela recompensa normal.

### Provas no Linux

```bash
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-20-weather.XXXXXX)" --profile-atmosphere 1800
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-20-arena.XXXXXX)" --profile-arena 1800
```

Para o perfil atmosférico, `--preview-season 0–3` seleciona uma fixture de primavera chuvosa, verão com tempestade, outono com vento ou inverno com neve. Use um diretório vazio por execução. A fixture começa às 22h e o roteiro derruba uma árvore, ara solo, salva, troca de cena e restaura. Reabrir a fixture no `./play` comum permite inspeção física da estação e do clima selecionados. O perfil padrão `--profile 1800` continua no Pátio.

### Checklist do proprietário

```bash
SAVE_DIR="$(mktemp -d /tmp/ccchaos-20-manual.XXXXXX)"
./play --build -- --save-directory "$SAVE_DIR"
# Feche e reabra com o mesmo diretório.
./play -- --save-directory "$SAVE_DIR"
```

1. Caminhe e corra em terra e contra uma parede. Use os quatro lados das ferramentas, confira o pivô dos pés, derrube árvore e pedra e confira loot, toco e colisão.
2. Vá à Arena e confira espada, guarda, número de dano aceito, morte, Gosma e HUD com diagnósticos desligados.
3. Confira a previsão na Sala, durma até primavera 3 e compare a terra seca do dia anterior com a umidade ao amanhecer. Are solo externo na chuva, plante e confira a umidade após F5/F9 e reinício.
4. Confira luzes, portais, interface 75–150%, zoom 75–200%, resize, F2 e opções de neve/clarão. Use as fixtures de estação em diretórios isolados para testar vento, neve e tempestade.
5. Confira o volume e o mute da ambiência e atravesse para uma área coberta. Consulte [as evidências automatizadas](docs/PROGRESS.md).

## Verificação integrada da Fase 21

Com o SDK local `10.0.403` e build Debug disponível, use os comandos abaixo.

```bash
dotnet test --solution CCChaos.sln -c Debug --no-build -- --filter-class '*SeasonalIntegrationTests' '*SaveCompatibilityIntegrationTests'
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-21-weather.XXXXXX)" --profile-atmosphere 1800
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-21-autumn.XXXXXX)" --profile-atmosphere 1800 --preview-season 2
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-21-arena.XXXXXX)" --profile-arena 1800
./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-21-cycles.XXXXXX)" --scene-cycles 1000
```

Mantenha a janela ativa durante o perfil. Compare a contagem de updates, draws e inatividade antes de comparar latências. `PROFILE_STAGE` separa etapas de save, load e troca. O ciclo usa chuva à noite em exteriores, luz nas quatro áreas e mudanças de geometria de janela e de apresentação.

### Inspeção manual

```bash
SAVE_DIR="$(mktemp -d /tmp/ccchaos-21-manual.XXXXXX)"
echo "$SAVE_DIR"
./play --build -- --save-directory "$SAVE_DIR"
# Após fechar, reabra o mesmo slot de teste.
./play -- --save-directory "$SAVE_DIR"
```

- Na Fazenda, are, plante, regue, colha, derrube árvore/toco e quebre pedra. Confira quantidades, descarte de prop colocado e colisão de cercas e água.
- Passe pelo Pátio e Sala, verifique agenda, previsões e portais. Confirme a chuva da primeira Primavera dia 3, regrowth e sono às 06:00. Para outros climas, abra no launcher comum o diretório criado por um dos perfis sazonais.
- Na Arena, experimente ataque, guarda, recuo, derrota e coleta de Gosma. Use F5/F9 e reabra o slot para conferir restauração. Saia e volte para reiniciar a visita.
- Confira foco, input mantido, zoom, UI, F2, redimensionamento, diagnósticos, opções de neve e clarão, ambiência e mute, incluindo a entrada em área coberta.

Se um slot inválido impedir a inicialização, preserve o arquivo original. Se tiver uma cópia válida, copie-a como `save.json` para outro diretório isolado e abra com `--save-directory` antes de adotar a cópia. O jogo informa o caminho e a causa da rejeição. O slot principal continua único e o jogo não cria backup automático.
