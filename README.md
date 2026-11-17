# CCChaos Engine

Engine de jogos 2D customizada desenvolvida sobre MonoGame, inspirada pelos requisitos técnicos de mundos com sistemas interconectados como Stardew Valley. Fornece infraestrutura técnica modular, especializada e performática (ciclo de vida de cenas, renderização 2D ordenada, mapas baseados em tiles, colisão, entidades, navegação em grade, diálogo e persistência), mantendo separação estrita em relação às mecânicas de gameplay do jogo consumidor (`CCChaos.Game`).

**Estado:** Fases 0–17 concluídas e aceitas (`phase-0` a `phase-17`). A Fase 17 foi encerrada com a tag anotada `phase-17`: o Stage 17A concluiu a fundação de farming, o Stage 17B integrou inventário real, ações, renderização e save ao jogo, o Stage 17C fechou save/load, compatibilidade legada, limites e reconciliação de áreas inativas, e o Stage 17D executou a regressão completa, a carga de 24 células e a documentação. Em 17/11/2026, o proprietário aceitou formalmente os controles atuais (`G` ferramenta, `H` plantio, `N` colheita) e o avanço natural de dia como desvio documentado (D066). A execução Windows da Fase 9 permanece como limitação documentada, sem bloquear o aceite. O Plano 3.0 consolidado é a referência ativa. Consulte [o progresso](docs/PROGRESS.md), [a arquitetura](docs/ARCHITECTURE.md) e [as decisões](docs/DECISIONS.md).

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

Builds da solução Debug e Release verificados com zero warnings e erros; **631 testes xUnit passaram em cada configuração**, incluindo targeting, clock, scheduler, persistência temporal, navegação em grade, validação de conteúdo, UI de slots da Fase 16, ajustes ergonômicos de HUD da Fase 16.1, a integração de farming dos Stages 17B/17C e a carga de 24 células do Stage 17D. `TreatWarningsAsErrors` permanece habilitado. As Fases 12, 13, 14, 15, 16 e 17 estão aceitas e tagueadas como `phase-12` a `phase-17`; o Ajuste 16.1 posiciona a barra de dicas no topo, a hotbar na base, tooltips acima da barra e diagnósticos sob demanda via `F12` (iniciando ocultos por padrão). A Fase 17 está aceita e tagueada como `phase-17`. No 17D, o smoke de 180 frames, os 1.000 ciclos de cena, a carga de 24 células e o perfil padrão de 1800 frames passaram; duas tentativas iniciais do perfil falharam sob o throttling histórico próximo de 1 FPS, e a terceira, após a carga da máquina cair, encerrou a 59,8 FPS com 1.824 updates / 1.800 frames e 0 bytes de alocação no draw. A suíte mede 24 células em 5,46 ms para quatro limites de dia e 19,57 ms para captura/restauração em Debug, sem alegação de benchmark universal. F5/F9 interativo, inspeção visual e a checklist manual não foram executados pelo agente; consulte [PROGRESS.md](docs/PROGRESS.md).

O manifesto local fixa ferramentas MGCB em 3.8.6 e permite roll-forward delas para o runtime 10. Nenhum runtime 8 ou Wine foi necessário. O SDK e as referências dos projetos não usam versões flutuantes. Os templates foram instalados com `dotnet new install MonoGame.Templates.CSharp@3.8.6`; não são necessários para compilar um checkout existente.

## Configuração e controles

Edite [settings.json](src/CCChaos.Game/Data/settings.json) e execute novamente com build para copiar a alteração à saída. Largura, altura, título, fullscreen, VSync e resize ficam em `window`. Campos desconhecidos, dimensões não positivas e textos vazios são rejeitados antes de abrir a janela. Textos visíveis também ficam nesse JSON UTF-8.

- Setas ou `WASD`: mover o personagem; a direção diagonal é normalizada.
- `E` ou `Enter`: iniciar conversa com o NPC destacado, uma vez por pressionamento, com o menu fechado.
- `Q`/`R`: mover a seleção da hotbar com wrap; a hotbar usa o inventário real de 12 slots, sobrevive à troca de área e volta ao primeiro slot somente após um load bem-sucedido.
- `I`: abrir/fechar o menu modal de inventário; setas ou `WASD` navegam pela grade 4×3 com clamp, sem atravessar linhas no eixo horizontal. Hotbar, menu e tooltip exibem os itens e quantidades reais.
- `G`: usar a ferramenta selecionada no tile farmável à frente (enxada prepara o solo; regador rega). `H`: plantar a semente selecionada. `N`: colher o cultivo do tile à frente. A Fase 17 atual **não** possui salto manual de dia: o tempo avança pela taxa normal de `600/7` (cerca de 16,8 minutos reais por dia simulado). A especificação preferia `G` para o item selecionado, `H` para colheita e `N` para avançar o dia; a divergência está registrada na D066 e foi formalmente aceita pelo proprietário em 17/11/2026.
- Mouse sobre slots: a hotbar e o painel do menu consomem o clique; o tooltip é somente leitura e não consome cliques.
- `P`: colocar uma árvore em uma célula válida à frente; `X`: remover somente objetos colocados em runtime na direção atual. Props autorados no Tiled continuam não removíveis.
- Clique esquerdo: selecionar e inspecionar um NPC ou objeto colocado dentro do alcance. A barra de dicas identifica tile, entidade e objeto; cliques fora do mundo, no HUD, na hotbar, no painel do menu ou durante diálogo não selecionam.
- Durante a conversa, `E`, `Enter` ou `Espaço`: avançar/encerrar; `Esc`: fechar a caixa. Gameplay aguarda todas essas teclas e as ações de movimento/área serem liberadas antes de retomar. O menu e o diálogo são mutuamente exclusivos.
- Portais azuis: caminhar sobre eles troca entre Pátio e Sala de teste; o destino/spawn vem do mapa.
- `Tab`: preservar a troca direta entre essas cenas, uma vez por pressionamento, com o menu fechado.
- `F4`: alternar entre câmera seguindo o personagem e câmera livre; neste modo, as mesmas teclas movem somente a câmera.
- `F2`: alternar entre escala inteira e `fit`.
- `F12`: mostrar/ocultar o overlay de diagnósticos (inicia oculto por padrão no modo interativo).
- `F5`: salvar a área ativa; `F9`: carregar o slot. Bloqueados durante diálogo, menu ou barreira de liberação.
- `F6`/`F7`: aumentar música/efeitos em 10 pontos percentuais, voltando a zero após 100%; `F8`: alternar mute. Continuam disponíveis no diálogo.
- `--save-directory /caminho/absoluto`: trocar o diretório do slot para uma sessão/teste isolado; combinável com um dos limites abaixo.
- `Esc` com o menu aberto: fechar o menu. Fora do diálogo/menu e da barreira de liberação, ou fechar a janela: encerrar.
- `diagnosticsVisible`: configuração do overlay (inicia oculto no jogo interativo; `F12` alterna).
- `logDiagnostics`: emitir amostras no terminal, independentemente do overlay.
- `--frames N`: encerrar depois de N chamadas de `Draw`, com N inteiro positivo.
- `--scene-cycles N`: validar N transições depois de 64 de aquecimento e encerrar.
- `--profile N`: roteiro automatizado com 1800–36000 draws (3600 recomendado), ignorando teclado e save existente. Não combinar `--frames`, `--scene-cycles` e `--profile`.
- `--validate-content [<diretório>]`: validar dados e referências de conteúdo sem abrir janela; sem caminho, usa a pasta da aplicação. Códigos de saída: `0` válido, `1` erros de conteúdo e `2` uso inválido. Avisos não falham.

`bindings` mapeia ações do jogo para arrays de nomes de `Keys`, por exemplo `"moveLeft": ["a", "left"]`. Uma ação permanece mantida enquanto qualquer tecla associada estiver pressionada; pressed/released representam as bordas da ação agregada. Bindings são copiados ao iniciar e não há hot reload. Todos os comandos da demo têm binding obrigatório; valores desconhecidos/vazios são rejeitados. Ao mudar as teclas, ajuste também o texto de instruções no mesmo JSON.

`mouseBindings` associa ações a botões do mouse; por padrão, `selectTarget` usa `left`. Teclado e mouse são compostos antes do rastreamento de bordas de `ActionInput`, evitando repetição por botão mantido. A seleção converte coordenadas da janela para a resolução interna e depois para o mundo usando a mesma câmera arredondada do desenho; a regra de elegibilidade permanece no jogo.

## UI de apresentação, inventário e farming — Fases 16, 16.1 e Stages 17B–17D

A Fase 16 criou a UI de slots; o Stage 17B substituiu as entradas demonstrativas pelo inventário real de farming. A engine fornece duas primitivas puras em `CCChaos.Engine.UI`: `SlotGridLayout` (origem, tamanho, gap, colunas, contagem, `Bounds`, `GetBounds`/`TryGetBounds` e `HitTest`) e `SlotSelection` (índice, `Clamp`/`Wrap`). Elas não conhecem conteúdo, input ou gráficos.

Na demo, `DemoUiState` pertence a `DemoGame`, é transitório e não entra no save. A geometria consolidada por `DemoHudLayout` posiciona a barra de dicas no topo em `(4, 4, 472, 18)` e o cabeçalho imediatamente abaixo em `y = 26` (com altura compacta de 68 px ou 180 px com diagnósticos sob demanda via `F12`). A hotbar tem 12 slots de inventário real, 22×22, gap 2, grade em `(97, 240, 286, 22)`, barra em `(93, 236, 294, 30)` terminando em `y = 266` na base da tela e seleção com wrap; ela sobrevive à troca de área e reseta somente após load bem-sucedido. O menu é uma grade 4×3 de slots 32×32, gap 4 e padding 8, painel em `(162, 75, 156, 120)`; usa clamp, abre no primeiro slot e reinicia a seleção a cada abertura.

`DemoHotbarContent` converte cada `InventorySlot` em uma entrada de apresentação com nome, rótulo compacto, quantidade e frame do atlas. `DemoUiState.RefreshInventory` só reconstrói as 12 entradas quando a instância do inventário ou `Inventory.Revision` muda, mantendo a mesma lista durante o draw. Os quatro primeiros slots começam com enxada, regador, 6 sementes do Cultivo A e 4 sementes do Cultivo B; os demais começam vazios.

`DemoHotbarView`, `DemoMenuView`, `DemoTooltipView` e `DemoTooltipPlacement` desenham no passe de UI e calculam o tooltip. Tudo reutiliza o pixel branco, a `SpriteFont` e o atlas `Farming` já carregados; não cria textura, fonte ou render target por frame. Na hotbar, os tooltips abrem acima da barra (`CalculateAbove`), com a borda inferior 4 px acima do topo da barra e margens internas respeitadas inclusive no primeiro e no último slot; no menu, o tooltip preserva o offset do cursor `(8,8)` com inversão e clamp à tela interna.

O foco modal usa um único predicado `dialogue.IsOpen || menu.IsOpen`; menu e diálogo são mutuamente exclusivos. `Esc` fecha o menu antes de avaliar `Exit`, e a barreira de `GameplayInputGate` impede que a mesma borda encerre o jogo. O menu fecha em qualquer rebuild/load. Cliques na barra de dicas, no cabeçalho, na hotbar e no painel do menu não alcançam o mundo; com o menu aberto, a hotbar continua visível e consome cliques, mas não muda a seleção. Não há equipamento, widgets genéricos, escolhas de diálogo ou slots de save na UI.

## Farming interativo — Stages 17B, 17C e 17D

O farming é game-owned em `CCChaos.Game.Farming` e usa o atlas original `Content/Farming.png` (128×48, 8×3 células de 16×16). A região autorada é `courtyard.garden`, no Pátio, em `x=12..17, y=20..23`. Cada célula pode ser preparada com a enxada, regada com o regador, plantada com a semente selecionada e colhida com `N`; o alvo é o tile imediatamente à frente do jogador, resolvido por `TargetResolver`. A seleção de farming é apenas visual até uma ação ser pressionada, e alvos ocupados por entidade ou objeto colocado são rejeitados.

O Cultivo A usa fases `[1,1,2]` e colheita única. O Cultivo B usa `[1,2,1]`, leva 2 dias em regrowth e volta a amadurecer para novas colheitas. A água é consumida no limite do dia; somente dias regados avançam o crescimento. O dia tem `864000000000` ticks simulados (24 h). Desde o Stage 17C, `DemoGame` reconcilia o salto com `FarmingSession.AdvanceToDay` em uma única passagem por célula, inclusive para áreas inativas: uma rega registrada vale no máximo um passo de crescimento, sem laço proporcional aos dias secos. A notificação do novo dia aparece na barra de dicas.

Solo seco/regado é desenhado antes dos objetos de mundo; cultivos entram na mesma ordenação determinística por pés/ID/sequência de personagens e props, com IDs estáveis `farm:x,y`. O caminho estável de draw não aloca. Props dinâmicos não podem ocupar farmland, e o carregamento rejeita objetos salvos sobre células farmáveis.

O estado de farming é embutido em `DemoSaveData.Farming` no mesmo `save.json` v1. `null` representa save legado; um objeto presente porém malformado é rejeitado, não convertido em save legado. Ao carregar, `FarmingSession.RestoreForWorldDay` valida o DTO completo antes de qualquer substituição, cria a sessão inicial no dia corrente para save legado — concedendo o inventário inicial uma única vez —, aplica limites pendentes quando o estado está atrasado e rejeita estado à frente do mundo; uma falha preserva a sessão e o arquivo. O Stage 17C cobre 12 slots, 32 áreas, 4.096 células, IDs e dias válidos, sem duplicatas, e mantém o limite de 1 MiB do slot. Salvar também valida props sobre farmland antes de publicar. Não há autosave, arquivo separado, equipamento ou API de farming na engine.

O Stage 17D não alterou o schema nem as regras de gameplay. Ele acrescentou `FarmingWorkloadTests`, que ocupa as 24 células de `courtyard.garden`, percorre plantio, rega, quatro limites de dia, colheita, regrowth, atualização da hotbar e round-trip de save; em Debug, quatro limites custaram 5,46 ms e a captura/restauração, 19,57 ms. A carga de runtime com o mesmo save isolado cruzou o limite de dia, encerrou normalmente e manteve 0 bytes de alocação no draw. A regressão completa, incluindo as duas tentativas iniciais do perfil sob throttling e a terceira execução padrão válida, está em [PROGRESS.md](docs/PROGRESS.md).

O clock de simulação avança com updates de gameplay: dez minutos simulados por sete segundos decorridos. O diálogo pausa o mundo. Após uma hora simulada, a demo mostra uma notificação diagnóstica; após duas horas, o marcador do Pátio é atualizado quando a área ativa é reconciliada. F5/F9 preservam o clock e esse progresso no save v1; não há calendário ou autosave.

`playerSpeed` define a velocidade em pixels/s (90 por padrão); `cameraSpeed` continua definindo a velocidade da câmera livre (60). O personagem usa spritesheet original 16×16, com poses idle/walk nas quatro direções; a escolha das poses pertence ao jogo. A colisão usa a AABB do frame completo (16×16 por padrão), e a câmera o mantém abaixo do painel de diagnóstico. Tab/portais começam na posição inicial e no modo de acompanhamento. A posição do jogador/NPCs fora do snapshot ativo continua transitória; objetos runtime e marcadores temporais por área são reconstruídos do mesmo save multiárea.

## Resolução virtual, câmera e escala

`rendering.internalWidth` e `rendering.internalHeight` definem a resolução interna (480×270 por padrão); `tileSize` define o tamanho esperado dos tiles (16), e `cameraSpeed` a velocidade de teste (60 pixels/s). Esses valores estão somente no JSON. `rendering.scalingMode` aceita `integer` ou `fit`; F2 altera o modo durante a execução. As opções são validadas antes de inicializar gráficos. Na demo, o tile deve caber na área interna e a janela inicial deve comportá-la.

Na janela padrão 960×540, **os dois modos produzem a mesma imagem**, em escala 2. F2 alterna o modo; não alterna fatores de zoom nem a resolução interna. O indicador `Escala` confirma a mudança na próxima amostra dos diagnósticos, normalmente em até um segundo. Para ver diferença de tamanho, use uma janela como 803×487 e pressione F2 novamente.

A escala inteira usa o maior múltiplo que cabe no backbuffer, com `PointClamp` e barras pretas centralizadas. Em 960×540, a área interna ocupa toda a janela em escala 2; em 803×487, ocupa 480×270, com barras de 161/162 pixels nas laterais e 108/109 em cima/baixo. Bordas opostas podem diferir em um pixel quando sobra dimensão ímpar.

`fit` usa a maior área compatível com o aspecto, arredondando a dimensão dependente para baixo até o pixel físico. Em 803×487, resulta em 803×451, com 18 pixels acima/abaixo; a quantização pode alterar a razão por menos de um pixel nessa dimensão. A amostragem continua nearest-neighbor: não há filtro bilinear, mas os pixels podem ter larguras/alturas desiguais. Use `integer` para uniformidade estrita.

A janela desktop é limitada à resolução interna mínima; uma tentativa de resize menor é corrigida pelo host. Durante um display sem área, o renderer suspende a apresentação sem criar target zero. A resolução do target permanece fixa; um reset do device recria seus recursos antes do próximo frame. Alterar a resolução interna exige reiniciar a demo; não há API especulativa de configuração dinâmica.

A câmera mantém posição contínua e arredonda para pixels inteiros somente no draw. A mesma posição arredondada é usada pelas conversões. Mundo, área interna e backbuffer têm conversões distintas; as barras são excluídas de `TryScreenToInternal`. A UI usa coordenadas internas e permanece fixa enquanto o mundo se move. As camadas `Background`, `World` e `Foreground` têm passes explícitos, com ordem de chamadas preservada dentro de cada passe.

O atlas dos mapas preserva linhas de um pixel no chão e três marcadores quadriculados de um pixel; a linha amarela sobre o primeiro sprite demonstra a camada frontal. O mundo vem de dois mapas Tiled JSON; a Fase 6 compõe os personagens com entidades da engine. F12 libera espaço para avaliar o padrão; F4 preserva a inspeção com câmera livre da Fase 2. A classe `DemoScene` do jogo implementa a API pública `IScene`; a engine não conhece seu personagem, tema ou regras.

## Diagnósticos e limites

O overlay informa FPS, UPS, intervalo médio entre frames, médias de CPU em update/draw, bytes alocados nesses trechos no thread do jogo e contagens de coletas de GC por geração no intervalo. A amostra usa tempo real monotônico, normalmente de um segundo; a última pode ser parcial quando `--frames` encerra o jogo.

Formatação e log ocorrem fora dos trechos medidos e podem alocar; o intervalo real entre frames inclui esse custo. A apresentação do backbuffer e outros threads ficam fora da medição de CPU/alocação dos callbacks. GC é contado para todo o processo. Tempos de CPU não medem GPU. Amostras iniciais incluem aquecimento; não representam desempenho estável.

No smoke normal da Fase 7, amostras após aquecimento registraram zero bytes em update/draw, com FPS/UPS próximos do alvo e variação de cadência registrada no progresso. Ativação de cenas, criação de batches e resize/reset podem alocar. Esses resultados curtos não garantem o comportamento de cenas futuras; a Fase 9 fez a validação representativa, com a limitação Windows documentada. O diálogo modal da Fase 7 também teve amostras estáveis com zero bytes em update/draw; abrir/avançar/layout e reset podem alocar. O perfil da 16E não abre menu nem tooltip; o resultado de **0 bytes de draw** cobre somente os quatro cenários instrumentados.

## Validação de cenas

`--scene-cycles N` usa o mesmo caminho de criação, entrada, saída e descarte das trocas por Tab. Uma cena e uma textura própria devem permanecer vivas depois de cada update. No encerramento, os dois contadores devem ser zero. O overlay também informa entidades ativas: jogador mais os NPCs do mapa, duas na demo. Fonte, spritesheet do personagem, atlas de terreno, batch, target e pixel branco compartilhados não entram nos contadores de cena.

Depois de 64 transições de aquecimento, o modo coleta heap gerenciado com GC completo no início e aproximadamente a cada quarto do total solicitado; também informa RSS. As coletas são exclusivas desse modo de diagnóstico e alteram o timing; não são executadas no jogo normal. As medidas são impressas, sem um limite arbitrário de memória que esconda crescimento. Interromper antes de completar retorna código 1.

Na Fase 7, 1000 transições medidas mantiveram cenas/texturas/entidades em **1/1/2**, chegando a **0/0/0** no descarte. O heap observado variou de 2387928 a 2397080 bytes; RSS ficou entre 137519104 e 139288576 bytes. Esse modo força trocas/coletas e não representa a cadência normal: houve 1078 updates e 1036 draws nessa execução. Isso é evidência para esta demo; não representa medição direta de memória de GPU ou garantia para conteúdos futuros. Na regressão 16E, 1000 transições terminaram com **1.065 updates / 1.015 draws**, recursos 0/0/0 após o descarte e heap observado de 2.640.832 a 2.662.752 bytes.

## Validação de conteúdo — Fase 15

`--validate-content [<diretório>]` executa a validação headless do conteúdo autorado sem criar `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. Sem caminho, a raiz é a pasta da aplicação (`AppContext.BaseDirectory`), que contém `Data/` e `Content/` copiados pelo build; com caminho, a raiz informada é usada. O comando não abre janela e não combina com os modos interativos.

A validação lê `Data/settings.json`, `Data/props.json`, `Data/player-animation.json`, `Data/dialogue.json`, os quatro JSONs de farming (`items.json`, `crops.json`, `farmland.json` e `farming-messages.json`) e somente os mapas listados em `mapFiles`. Ela confere o atlas `Farming` (128×48), itens, fases e frames únicos, referências cruzadas entre sementes/cultivos/produtos e as regiões de farmland contra limites do mapa, terreno sólido, portal, spawn do jogador, corredor/AABB de NPC e props autorados. Reutiliza a mesma semântica do runtime: `MapAssets.Definition.Read`/`FindLinkErrors` para spawns, transições, NPCs e props, `TiledMapReader` para o subset Tiled e os mesmos leitores puros de configuração, props, animação e diálogo. Referências de textura declaradas em dados (`textureAsset` e `contentAsset`) precisam existir em `Content/` como fonte ou `.xnb`; caminhos absolutos ou com travessia são rejeitados. Para PNGs de origem, as dimensões são lidas do cabeçalho IHDR e confrontadas com quadros, recortes e dimensões declaradas do atlas. NPCs com `dialogueId` são conferidos contra o catálogo.

Os diagnósticos são ordenados por caminho, localização, nome, mensagem e requisito, com caminhos relativos e localização de JSON quando disponível. O conteúdo atual passa com **0 erros e 0 avisos**. Os códigos de saída são `0` para conteúdo válido (mesmo com avisos), `1` para erros de conteúdo e `2` para uso inválido; os modos existentes preservam seu comportamento. A regressão 16E repetiu a CLI na raiz de origem e nas saídas compiladas Debug e Release, todas com **0 erros e 0 avisos**.

Limites: a validação não cobre assets fixos no código (fonte e áudios), o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG ou o caminho `image` do tileset. Cobertura de glifos e paginação de diálogo continuam no runtime. Não há integração em build/CI nem saída legível por máquina. A Fase 15 está formalmente aceita e tagueada como `phase-15`; consulte [PROGRESS.md](docs/PROGRESS.md) e [ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Spritesheet e animação

[Player.png](src/CCChaos.Game/Content/Textures/Player.png) é um atlas original de 54×72, com frames 16×16, margem externa de 1 pixel e espaçamento de 2 pixels. Os índices percorrem linhas: down 0–2, up 3–5, left 6–8, right 9–11. Há um pixel de extrusão por borda de cada célula. MGCB mantém o tamanho original, formato Color, alpha premultiplicado e nenhum mipmap; os recortes excluem as margens. PointClamp e posições inteiras no draw completam a proteção contra bleeding.

[player-animation.json](src/CCChaos.Game/Data/player-animation.json) define `textureAsset`, geometria do atlas e `clips`. Cada clip possui `frames`, `frameDurationMilliseconds` positivo e `loop`. Idle usa um frame; walk alterna `[base, base+1, base, base+2]`, inicialmente 100 ms por frame. Editar esse JSON não recompila a textura; executar com build copia os dados atualizados para a saída. Não há hot reload. Frames fora do atlas, células incompletas, clips obrigatórios ausentes e JSON inválido geram diagnóstico com caminho e saída 1 durante LoadContent.

A engine fornece `SpriteSheet`, `AnimationClip` imutável e `AnimationPlayer` por instância. O player preserva o tempo ao receber novamente o mesmo clip; `Play(clip, restart: true)` reinicia. Clips sem loop mantêm o último frame e sinalizam término após sua duração completa. Avanço de tempo não percorre frames e aceita vários ciclos de uma vez. O JSON e a seleção de direção pertencem ao jogo; na diagonal, a pose vertical tem prioridade. Câmera livre deixa o personagem em idle na última direção.

`Game.Content` possui a fonte, o spritesheet do personagem e o atlas de terreno para toda a sessão; `PlayerAssets` apenas agrupa referências emprestadas e definições compartilhadas, sem cache ou segundo ContentManager. As cenas possuem estados de animação independentes e sua textura procedural de teste; nunca descartam o spritesheet. O encerramento descarta cenas/renderer antes de Game descartar Content.

## Mapas Tiled, colisão e portais

[Courtyard.tmj](src/CCChaos.Game/Data/Maps/Courtyard.tmj) e [Room.tmj](src/CCChaos.Game/Data/Maps/Room.tmj) são dados originais em `Data/Maps/`, fora do pipeline. `mapFiles` lista os arquivos relativos a Data, na mesma ordem de `text.sceneNames`; `initialSpawn` nomeia a entrada inicial e a usada por Tab. `tileSize` continua sendo a configuração esperada: os metadados obrigatórios `tilewidth`/`tileheight` de cada mapa devem corresponder a ela. O jogo valida essa consistência ao carregar.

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

O jogo interpreta `mapId` string na raiz, objetos de type `spawn` como pontos nomeados e objetos de type `transition` como retângulos com propriedades string `targetMap` e `targetSpawn`. Novas áreas registradas nos dados não exigem alteração da engine. Na demo, objetos invisíveis são ignorados. Destinos, spawns, consistência dos tiles e sobreposição de spawn com paredes/portais são validados antes de ativar a primeira cena. O gatilho dispara com interseção de área positiva e aplica a troca no próximo Update; mero contato de bordas não dispara. Tab e o diagnóstico de cenas têm prioridade sobre um portal pendente.

`TileCollision.IsBlocked` consulta a grade; `Move` exige uma área inicial livre e resolve X antes de Y, permitindo deslizar no eixo desobstruído. A varredura percorre as células atravessadas para impedir tunneling em cada eixo, sem biblioteca de física. Contato de bordas é permitido; cálculos intermediários em double e conversão conservadora para float evitam sobreposição por arredondamento. Não há colisão entre entidades, formas arbitrárias ou resolução automática de um spawn obstruído.

## Entidades e interação

`Entity` contém ID imutável, posição e tamanho; `EntityCollection` registra entidades ativas com ID único e ordem de inserção. Uma instância pertence a uma única coleção. Remover/Clear desativa e libera referências; a coleção não descarta assets do jogo. Candidatas de outra coleção, inativas e a própria entidade são ignoradas por `InteractionQuery`. A consulta mede distância entre bordas de AABBs, inclui o limite configurado e desempata por ID ordinal. Não impõe direção ou linha de visão.

A demo usa composição: `DemoCharacter` junta entidade e animação; `DemoNpc` adiciona a patrulha e a resposta. O jogador tem ID `player`. Cada ponto Tiled de type `npc` define `entityId`, `patrolDistance`, `patrolSpeed` e `responseText`; IDs de NPC são explícitos, globalmente únicos e não podem usar o ID reservado do jogador. Os exemplos são `courtyard.greeter` e `room.greeter`. Reordenar os objetos ou recriar a cena não altera esses IDs. Origem e `patrolDistance` precisam estar alinhadas à grade de tiles, e o corredor autorado precisa estar livre de tiles sólidos; distância zero permite um NPC parado. Desde a Fase 14, o NPC de 1×1 tile patrulha por BFS determinística em quatro direções sobre a grade dinâmica, valida o próximo waypoint antes de mover e replaneja sob demanda após P/X; pegadas maiores são rejeitadas explicitamente.

`interactionRange` define o alcance em pixels (24 inicialmente), entre as bordas; `interactionResponseSeconds` define a duração da resposta (3 segundos). Fora do alcance, o NPC patrulha; perto do jogador, para e se volta a ele pelo eixo predominante. O contorno azul passa a amarelo quando selecionado e dourado durante a resposta. A Fase 6 introduziu a resposta no rodapé e o contador por interação, sem repetir por tecla mantida. Na Fase 7, a interação também abre o diálogo descrito abaixo; o retorno breve aparece após o fechamento. A câmera livre desabilita essa ação. O mundo pausa durante o diálogo e a barreira de liberação; depois disso, o jogador pode mover-se durante a mensagem breve do rodapé. Seus três segundos contam tempo de gameplay, mantendo a política da Fase 6. NPCs não bloqueiam fisicamente outras entidades.

Updates seguem jogador e NPCs na ordem do mapa. Na Fase 10, a engine introduz `DepthSortKey` e `DepthSort` para ordenação determinística de profundidade por Y dos pés (`FeetY`), desempate estável por ID ordinal, parte e sequência. Personagens e objetos altos de cenário (`props`) são reunidos em um único buffer pré-alocado `_drawOrder` na cena, ordenados a cada frame com zero alocações no desenho/ordenação; a navegação BFS é um caminho separado e aloca arrays transitórios quando replaneja. Props são definidos em `Data/props.json` (como a árvore 16×48 com footprint 16×16 e `VisualOffset = (0, -32)`), posicionados via Tiled e com colisão restrita aos tiles da pegada. Personagens acima do pé do prop são desenhados atrás de sua copa; abaixo, na frente do tronco. A camada estática `Foreground` (Overhang) desenha por cima após o passe ordenado. Todos compartilham a textura de Content e os clips gerenciados de PlayerAssets, com reprodução por instância. A entrada registra as entidades e a saída as desativa; o descarte deve terminar com cenas/texturas/entidades em 0/0/0.

`EntityState` guarda somente `id`, `x` e `y`; tamanho pertence à definição. `CaptureState` aloca apenas quando solicitado, e `RestoreState` exige o mesmo ID. A demo também captura o contador de interações em `DemoNpc.State`; temporizadores, animação, seleção e recursos são transitórios. A prova verificou round-trip JSON e restauração. Na Fase 8 esses snapshots entram no slot descrito abaixo. Tab/portais continuam reiniciando posição/contagem da área de destino; não há um estado global de todas as áreas.

## UI e diálogo

[dialogue.json](src/CCChaos.Game/Data/dialogue.json) contém um array `dialogues`: cada entrada tem `id`, `speaker` e `lines`. O NPC referencia a conversa pela propriedade string `dialogueId` no mapa. A conversa do pátio gera quatro páginas, e a da sala, três. Editar os textos requer copiar os dados com build; não recompila assets nem oferece hot reload. Referências ausentes, IDs repetidos, textos vazios, campos desconhecidos e caracteres não cobertos pela fonte produzem erro de carregamento com origem.

A fonte continua sendo DejaVu Sans, com cobertura U+0020–U+00FF e avisos preservados. O conteúdo é normalizado para Unicode NFC, permitindo acentos brasileiros compostos/decompostos que resultem nos glyphs disponíveis. Caracteres fora da cobertura são rejeitados, em vez de aparecerem silenciosamente como `?`. A quebra usa `SpriteFont.MeasureString` para o candidato inteiro, respeitando métricas/kerning. Preserva parágrafos, normaliza espaços e divide palavras longas por elementos Unicode completos, sem separar pares surrogate ou marcas combinantes.

O catálogo prepara todas as linhas/páginas no carregamento, conferindo largura e altura reais. Falas longas viram várias páginas; não são truncadas. `DialogueSession` da engine controla apenas a sequência. `DemoDialogue` do jogo desenha fundo, borda, speaker, indicador de página e controles no passe UI existente, na resolução interna e independente da câmera. Não cria texturas, fonte, ContentManager ou um sistema de widgets. Resize/F2 preserva as medidas internas; mudar a resolução interna/fonte exige reconstruir o layout, atualmente pelo reinício.

O host captura input em todo update. Enquanto a caixa está aberta, apenas a conversa recebe avançar/cancelar; posição, animação, patrulha, câmera, Tab e portais ficam pausados. F2/F12, resize e fechar a janela continuam disponíveis. A confirmação que abre a conversa não avança a primeira página; manter pressionado não repete. `Esc` tem prioridade sobre avançar e fecha a caixa. A última confirmação encerra a sessão. `GameplayInputGate` bloqueia o frame de fechamento e aguarda liberação de movimento, E/Enter/Espaço, Esc, Tab e F4 antes de retomar o mundo, impedindo ações residuais. A barra de dicas mostra uma instrução para soltar as teclas enquanto aguarda.

A barra de dicas da Fase 6 volta ao fechar; temporizadores de gameplay pausam junto do mundo. Conversas e foco são transitórios e não entram em snapshots. Um portal já solicitado tem prioridade sobre abrir conversa; o diagnóstico `--scene-cycles` não abre diálogos. Limites atuais: conversas lineares por teclado, sem escolhas, mouse, efeitos de digitação, scroll, layout geral de widgets ou persistência da UI. A Fase 8 acrescenta áudio e save/load sem persistir a UI.

## Áudio e persistência — Fase 8

`audio.musicVolume` e `audio.effectsVolume` são valores finitos entre 0 e 1; `audio.muted` é booleano. Os valores iniciais são 10%/35%, sem mute. Há uma música original curta em loop e um efeito original ao abrir conversa com NPC. F6/F7/F8 mostram os níveis no painel; F7 pode ser ouvido na próxima interação. Perder foco pausa a música e interrompe o efeito; recuperar foco retoma a música. Ausência de dispositivo de áudio permite execução silenciosa com aviso; assets ausentes/corrompidos continuam erros de conteúdo. Nesta sessão, PipeWire estava **mudo e em 0%**; o agente preservou a configuração do sistema. Para conferir som, ajuste a saída pelo controle de áudio do desktop.

Um slot `save.json` contém `version: 1` e `data`: `areaId`, `player` (id/x/y), `npcs` (entity/interactionCount), `audio` (volumes/mute), o tempo do mundo e os estados multiárea. Desde o Stage 17B, o campo opcional `farming` embute o último dia processado, o inventário de 12 slots e as células de farming modificadas; o Stage 17C preservou esse contrato, rejeita o objeto malformado, limita áreas/células e mantém saves anteriores sem o campo como legado válido, iniciando a sessão no dia corrente do mundo com o inventário inicial uma única vez. Salvar é explícito, em F5; iniciar o jogo tenta carregar o slot, e F9 restaura novamente. **Fechar não salva automaticamente.** NPCs, farming e objetos são identificados por IDs estáveis; animação, câmera livre, patrulha, navegação, diálogo e timers são transitórios. O contador satura em Int32.MaxValue, sem impedir novas conversas. Ao carregar, a câmera volta a acompanhar o jogador. F9 válido tem prioridade sobre Tab/portal no mesmo update; F5 não captura jogador sobre portal nem durante conversa.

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

Cada ciclo possui 1200 updates, com aquecimento/eventos fora das janelas estáveis. O perfil mede CPU de update/draw, alocações do thread, intervalo real entre draws, média/p95 pelo método nearest-rank e máximo. FPS/UPS usam contagens separadas nas janelas; catch-up pode produzir quantidades distintas. Linhas `PROFILE` contêm JSON com chaves em English para comparação. GC cobre a execução desde antes de criar Game; memória é capturada após descarte, sem forçar coleta e inclui buffers do diagnóstico. Coletas/formatação do relatório não entram nas janelas estáveis.

Uma execução de 3600 draws na referência teve cerca de **59,6–59,8 FPS**, aproximadamente 60 UPS e **zero bytes em update/draw** nas quatro janelas. P95 de intervalo foi aproximadamente 17,0–17,2 ms; houve pico de 35,7 ms no diálogo. Isso não garante todos os frames abaixo de 16,67 ms nem mede GPU. Não surgiu gargalo demonstrado nos callbacks medidos; nenhuma otimização, interpolação, pooling ou troca de timestep foi introduzida. Resultados completos e limitações estão em PROGRESS.md.

Na regressão da Fase 14E, com a navegação de NPCs ativa, o draw continuou em **0 bytes**, mas as janelas de update registraram alocações transitórias do BFS quando uma perna de patrulha foi replanejada. A referência antiga de zero bytes em update/draw não deve ser interpretada como zero alocações universais.

## Publicar Linux e Windows

Os pacotes do checkpoint de revisão estão em `artifacts/release-review/`. A Fase 9 foi aceita com a limitação Windows documentada; a conferência manual naquele OS não foi executada.

O [script de publicação](scripts/publish.sh) requer Bash e utilitários GNU do host Linux. Com o SDK fixado disponível:

```sh
scripts/publish.sh
# Para repetir, escolha outra saída ainda inexistente:
scripts/publish.sh /tmp/ccchaos-release-repeat
```

Gera `artifacts/release/linux-x64/` e `win-x64/`, mais manifestos SHA-256 de caminhos relativos. A saída precisa ser nova: o script não apaga diretórios nem mistura arquivos obsoletos. Publish Release/self-contained usa runtime **10.0.14**, fixado no script e conferido no SDK 10.0.403; versões de pacotes/ferramentas permanecem fixadas. Sem trimming, single-file ou ReadyToRun; JIT/tiered compilation mantêm os defaults medidos. Cada pasta contém executável, runtime, bibliotecas nativas do RID, seis XNB, seis arquivos de dados e avisos de dependências/fonte.

A publicação inclui .NET, sem exigir SDK/runtime instalado no computador do jogador. Continuam necessários OS compatível, bibliotecas do sistema e driver OpenGL/áudio; não presumir que o suporte de Windows 8.1 do MonoGame equivale ao do .NET 10. Consulte a [matriz atual do runtime](https://learn.microsoft.com/en-us/dotnet/core/install/windows). O pacote Linux foi executado em Manjaro; outras distribuições não foram executadas. Windows foi compilado/publicado por cross-publish, não executado pelo agente. A escolha segue os modos documentados de [.NET publish](https://learn.microsoft.com/en-us/dotnet/core/deploying/) e [distribuição MonoGame](https://docs.monogame.net/articles/getting_started/packaging_games.html).

Copie a pasta inteira, preservando sua estrutura. O diretório de trabalho pode ser outro:

```sh
cd /tmp
/caminho/ProjectCCChaos/artifacts/release/linux-x64/CCChaos.Game --frames 180
```

Para conferir o manifesto no Linux, a partir da pasta publicada: `sha256sum -c ../linux-x64.sha256` (ou `win-x64.sha256`). Reprodutibilidade significa mesmos inputs, SDK/runtime, RID e commit: o SDK inclui o commit na versão informativa. Comparações entre commits/documentação diferentes não têm hashes iguais por definição. O script produz pastas verificáveis; para transportar, pode compactar a pasta inteira mantendo os avisos. Sem remote/provedor CI identificado; ao escolher hospedagem, recomenda-se build/test em Linux e Windows, sem presumir GPU no runner.

## Conferência Windows — limitação documentada da Fase 9

A Fase 9 foi aceita sem execução Windows. Esta conferência continua recomendada para validar o pacote naquele OS, mas não é pré-requisito do aceite já registrado nem da tag `phase-9`.

Copie `artifacts/release-review/win-x64` inteiro para uma máquina x64 com Windows compatível e driver OpenGL. No PowerShell, na pasta copiada:

```powershell
.\CCChaos.Game.exe --frames 180 --save-directory "$env:TEMP\CCChaos-Phase9-Save"
$LASTEXITCODE
.\CCChaos.Game.exe --save-directory "$env:TEMP\CCChaos-Phase9-Save"
```

1. O smoke abre a janela, mostra diagnósticos e retorna **0**, com recursos de cena 0/0/0 no log. Não precisa instalar SDK/runtime .NET. Registrar versão do Windows, CPU/GPU, driver e escala do desktop usados.
2. Na execução interativa: mover/colidir, portais/Tab, animação/NPC/diálogo e acentos; F2 em 803×487, F4/F12, resize/minimizar/restaurar e foco. Conferir nitidez/letterboxing e legibilidade com escala do desktop diferente de 100%, se disponível.
3. Conferir áudio/F6–F8 e pausa por foco; salvar F5, alterar estado, restaurar F9, fechar/reabrir e validar o mesmo slot. Diálogo deve bloquear F5/F9 até liberação. Fechar a janela sem exceção.
4. No Linux, conferir a pasta publicada em execução interativa com os mesmos controles. Confirmar se ocorre pausa perceptível depois do aquecimento; máximos isolados de frame não são automaticamente um gargalo da engine.

Enviar o resultado, se esta validação futura for executada. A Fase 9 foi aceita com esta limitação e recebeu a tag `phase-9`; a ausência de execução Windows continua registrada e não deve ser convertida em alegação de compatibilidade. O plano Android detalhado está em ARCHITECTURE.md; não foi criado projeto/workload Android.

## Assets e licenças

[DEPENDENCY-NOTICES.txt](DEPENDENCY-NOTICES.txt) preserva os textos originais de MonoGame, SDL, NVorbis e OpenAL Soft (LGPL v2 e avisos adicionais), com referências às fontes correspondentes. O script também copia os avisos originais do runtime pack .NET como DOTNET-LICENSE.txt/DOTNET-NOTICES.txt. As bibliotecas nativas permanecem arquivos separados, sem alteração. Estes textos legais preservam seus idiomas originais.

Os marcadores quadriculados e o pixel branco são gerados pelo código e originais do projeto. Os dois mapas e `Content/Textures/Terrain.png` também são originais, criados para esta demonstração; nenhum tileset externo foi incorporado. SHA-256 de Terrain.png: `0b3fdae712319858c24fe6aae65e8c94cf61072a1342a2bd919eb013b063fa45`. `Content/Textures/Player.png` também é original: arte de diagnóstico criada para este projeto na Fase 4, sem material externo. SHA-256: `63df2ef1247f58815a441edd0fcb51874afe9e49354c16fe9ea6da82f0926131`. `Content/Textures/Props.png` é arte de diagnóstico original criada na Fase 10 (árvore 16×48), sem material externo. SHA-256: `a3ce73185827db809e4b4eada04fea31cefce62e2450c958ee3d6ba9fce93d8d`. Os arquivos `Content/Audio/Music.wav` (8 s) e `Interact.wav` (0,18 s) são originais, sintetizados para a Fase 8 com ondas triangulares/envelopes, sem amostras ou melodias de terceiros; PCM mono 16 bits/22050 Hz. SHA-256: Music `ea6bdbd769229ff6d9207dda1052c7aa7ef0ba16beba6f6abe031dd172889f81`; Interact `e78253efe3ee87ef7cbb6131d2da5cebb164e39361b0f22cea214b87bbd07184`. A única arte externa incorporada é a fonte **DejaVu Sans**, do [projeto DejaVu Fonts](https://dejavu-fonts.github.io/), com [licenças e avisos originais](https://dejavu-fonts.github.io/License.html) preservados abaixo. O PNG usado no experimento da Fase 0 continua fora da demo; o personagem incorporado agora é outro asset original.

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
