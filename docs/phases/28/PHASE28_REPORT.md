# Fase 28 — Agricultura avançada: relatório de implementação

Data: 17/12/2026. HEAD: `7136316`. Fase 28 **não aceita**; Fase 29 **não iniciada**.
Este relatório é factual e separa domínio testado de integração visual pendente.
Inclui o ajuste de teste pedido pelo proprietário (baú da Fase 28 em frente à casa,
itens de teste em jogo novo e portas da casa com interação obrigatória) e as correções
dos bugs reportados neste lote (plantio de árvores frutíferas, acumulação de clique
direito no baú/inventário e fechamento do jogo ao alterar/avançar o dia na devtools);
o plano detalhado de verificação está em
[`PHASE28_TEST_PLAN.md`](PHASE28_TEST_PLAN.md).

## 1. Resumo e status

| Sistema | Status | Evidência |
|---|---|---|
| A. Baseline e auditoria | PASS | build Debug/Release, 1.424 testes e conteúdo 0/0 |
| B. Ownership Engine/Game | PASS | Engine estendida apenas em `ContainerCursor` genérico; catálogo, agricultura, UI e save no Game; Engine sem referência ao Game |
| C. Qualidade de colheita | PASS (domínio/integração) | política, RNG, inventário, save, baús e hotbar; rótulo textual de qualidade |
| D. Nove fertilizantes | PARTIAL (implementação; aquisição/visual pendentes) | catálogo, aplicação, Speed-Gro, retenção, save e remoção sazonal; obtenção normal sem fonte (baú de teste em jogo novo contém os 9 fertilizantes); visual NOT VERIFIED |
| E. Três aspersores | PASS (implementação; visual NOT VERIFIED) | catálogo, itens, colocação/remoção, irrigação diária, save, ícone e sprite mundial provisórios; grant sandbox |
| F. Oito árvores frutíferas | PASS (implementação; visual NOT VERIFIED) | 16 itens, plantio/coleta/remoção integrados na cena, progresso, save global, atlas provisório e 18 posições periféricas da estufa; plantio em solo não arado corrigido no gate e na pegada 3x3; centro NOT VERIFIED |
| G. Estufa 12x10 | PARTIAL / BLOCKED_OWNER_ASSET | domínio 120 tiles, mapa real 20x16, borda, portal com gate Unrestored/Restored, desbloqueio sandbox e saves legados; restauração narrativa F42, recarga de água e arte final pendentes |
| H. Save e migração | PASS (schema/runtime) | árvores e estufa capturados/restaurados; saves legados sem o campo restauram a estufa; novos jogos começam Unrestored |
| I. Integração/regressão | PASS (automatizado) | 1.424 testes; validação visual parcial |
| J. Testes Debug/Release | PASS | 1.424/1.424 em cada configuração, 0 falhas/skips |
| K. Visual/manual/assets | PARTIAL / BLOCKED_OWNER_ASSET | captura real da estufa; dois atlas provisórios novos; qualidade/fertilizante/aspersor/árvore/morte sazonal/baú/portas sem inspeção manual |
| L. Documentação | PASS | PROGRESS, ARCHITECTURE, GUIDE, README, PHASE28_TEST_PLAN e este relatório atualizados |
| M. Git/Fase 29/arte | PASS | nenhuma operação Git mutável, nenhum PNG existente editado, Fase 29 não iniciada |
| N. Baú/portas e plano de testes | PASS (automatizado/smoke); manual NOT VERIFIED | baú em frente à casa em `(84,12)` com 28 itens de teste só em jogo novo; `requiresInteraction` e hitbox 32×16 nas portas da casa; plano em `PHASE28_TEST_PLAN.md` |
| O. Plantio de árvores (bug do proprietário) | PASS (automatizado); manual NOT VERIFIED | `StartToolAction` aceita `Sapling`/`Fertilizer`; `FruitTreePlanting` valida solo não arado, 3x3, estufa e consome 1 muda; jogador não bloqueia mais o plantio adjacente |
| P. Clique direito acumulativo (bug do proprietário) | PASS (automatizado); manual NOT VERIFIED | `ContainerCursor` com política acumula 1 por clique até `MaxStack` com identidade/qualidade e colocação atômica; baú e `InventoryEdit` acumulam no cursor; slot vazio/diferente/cheio é no-op |
| Q. Crash da devtools ao alterar/avançar dia (bug do proprietário) | PASS (automatizado/programático); clique X11 real pós-correção NOT VERIFIED | `TryCreateDateOverrideCandidate` sincroniza farming/árvores e clima determinístico, rejeita alvo atrasado/chuva com solo seco sem lançar; `ApplyDomainOverride` preserva estado em falha; transição entrega coleção candidata à cena; 4 regressões em `DeveloperDateOverrideTests` |

**Status geral: PARTIAL.** Qualidade, fertilizantes, aspersores, árvores frutíferas e
estufa têm implementação integrada e testada; a estufa tem domínio, mapa real, portal
bidirecional com gate Unrestored/Restored, desbloqueio isolado no sandbox e migração de
saves legados. A Fase 28 permanece aberta porque a restauração narrativa completa da
Fase 42, a recarga de água da estufa, a aquisição normal de fertilizantes/mudas, a arte
autoral final, a inspeção visual manual, a divergência de árvores no centro, a validação
de Speed-Gro contra calendários nomeados e o benchmark em escala ainda não estão
fechados. Os dois bugs reportados pelo proprietário foram corrigidos e cobertos por
testes automatizados, mas a validação manual de input continua pendente. Não há aceite
da fase.

## 2. Estado inicial

- Branch `main`, HEAD `7136316`, sete commits à frente de `origin/main`.
- Baseline: Debug e Release 0 avisos/0 erros, **1.297/1.297** testes, `--validate-content` 0/0.
- Agricultura existente limitada a quatro culturas, umidade por tile, inventário de 12
  slots sem qualidade, sem fertilizante, aspersor, árvore frutífera ou estufa.
- Nenhuma falha preexistente observada.
- Trabalho anterior da Fase 27 preservado; nenhum save pessoal ou asset autoral existente
  tocado.

## 3. Auditoria KEEP / EXTEND / NEW

| Responsabilidade | Classificação | Dono |
|---|---|---|
| Relógio, calendário, transição de dia, terreno, colisão, save e renderização | KEEP | Engine/Game existentes |
| `FarmingSession`, `FarmingState`, inventário, UI, save e runner | EXTEND | Game |
| Qualidade, fertilizante, crescimento efetivo, aspersores, árvores, estufa e atlas de ícones/árvores | NEW | Game |
| `ContainerCursor` (acumulação por política e colocação atômica) | EXTEND (genérico) | Engine (`Containers/ContainerTransfer.cs`) |
| Contrato de fade, célula de tile em destino e testes Engine-only | KEEP (sem alteração na F28) | Engine |

A Engine não referencia o Game. Nenhum tipo agrícola foi criado na Engine. A única
alteração de fonte da Engine neste lote foi a extensão genérica de `ContainerCursor`
para acumular retiradas compatíveis via `IContainerPolicy` e recusar colocação parcial
atomicamente; `ItemCatalogContainerPolicy`, `ChestSession`, `InventoryEdit`,
`FruitTreePlanting` e todas as regras agrícolas/UI permanecem no Game. A infraestrutura
existente (`SimulationClock`, `WorldState`, `AreaWorldState`, `PlacedObjectState`,
`TileMap`, colisão, renderização, `JsonSaveStore` e o runner de transição) foi suficiente
para o restante.

## 4. Implementações

### Qualidade

- `CropQuality { Normal, Silver, Gold, Iridium }` e `CropQualityPolicy` com a fórmula e
  a ordem sequencial da referência (Ouro→Prata→Normal; Irídio→Ouro→Prata com Deluxe).
- `FarmingQualityRandom` determinístico por área/tile/dia/fase (SplitMix64/FNV).
- Qualidade decidida na colheita, incluída na identidade do slot; qualidades diferentes
  não fundem. Inventário, baús, save, hotbar e tooltip preservam/expõem a qualidade.
- `FarmingSkill.Level` é ponto de consulta com nível 0; sem XP/UI, para a Fase 33.
- O fertilizante de qualidade participa do roll via
  `FertilizerCatalog.QualityLevel(tile.FertilizerId)`.

### Fertilizantes

- Nove IDs camelCase e catálogo tipado: Quality Basic/Quality/Deluxe, Speed-Gro,
  Deluxe Speed-Gro, Hyper Speed-Gro, Retaining Basic/Quality/Deluxe.
- Um fertilizante por tile em `FarmTileState.FertilizerId`; aplicação contextual,
  rejeição sem consumo, janelas Basic/Quality antes da emergência e Deluxe em qualquer
  estágio.
- `FarmingGrowth.EffectivePhaseDays` aplica orçamento `ceil(total × modificador)`,
  redução em ordem, três passagens e mínimo de um dia por fase; regrowth não é reduzido.
- Retenção 33/66/100% determinística por área/tile/dia, apenas sobre água existente.
- Na virada para uma estação externa não permitida, uma planta viva seca
  (`CropState.IsDead = true`), o fertilizante do tile é removido e a planta morta
  permanece removível pela picareta; o fertilizante em solo externo vazio também
  expira. Cultura madura sobrevive enquanto a estação seguinte for permitida. A estufa
  protegida preserva planta e fertilizante.
- Persistência no save por tile e mensagens dedicadas no JSON/validador.
- Cada fertilizante tem `iconFrame` no atlas provisório de ícones; a obtenção normal em
  jogo continua **PARTIAL** (sem loja, crafting ou grant sandbox específico).

### Aspersores

- `SprinklerCatalog`: 4 ortogonais, 8 no anel 3x3 e 24 na área 5x5, sem o tile central.
- `SprinklerIrrigation.Apply` percorre objetos persistidos no `WorldState`, irriga apenas
  solo arado/seco e é idempotente.
- `DayTransitionRunner` aplica a irrigação depois de `PrepareFarming` e antes da chuva,
  em todas as áreas persistentes.
- `PlaceableCatalog`, três itens, ícone no atlas provisório e sprite mundial por
  `FarmingIconAtlas.SprinklerWorldFrame`; colocação/retirada via fluxo contextual. O
  sandbox `--dev-tools` concede um aspersor de cada tipo.

### Árvores frutíferas

- Oito espécies, catálogo, estágios de 28 dias em quatro fases, multiplicadores de muda
  1/2/3/5 e qualidade por idade pós-maturidade.
- Plantio 3x3, produção máxima de três frutos, coleta atômica e remoção por machado ou
  enxada. Machado em muda no primeiro estágio devolve apenas a muda original com sua
  qualidade, sem madeira; nos demais estágios devolve madeira e muda. `FruitTreeCollection`
  e DTO de save com limite 512.
- Integração completa na `DemoScene`: plantio por `UseTool`, colheita por `CheckAction`,
  remoção por machado/picareta, inventário global, hotbar/menu com ícones, save global em
  `DemoGame` e avanço diário idempotente por `LastAdvancedDay`.
- `FruitTrees.png` (128x384; 8 espécies x 4 estágios de 32x48 px) desenhado pela cena via
  `FruitTreeAtlas`. Arte provisória, sujeita a substituição autoral.
- Na estufa, o plantio é restrito por `GreenhouseRules.CanPlantFruitTree` às 18 posições
  periféricas e usa `allowEdgeOverhang` para permitir as bordas do mapa sem alterar a
  regra padrão de 3x3 no restante do mundo.

### Estufa

- Domínio 12x10 = 120 tiles, moldura de um tile, faixa externa de dois tiles e 18
  posições periféricas; estado Unrestored/Restored, regras sem estação/chuva e DTO v1.
- Mapa real `Content/Maps/Greenhouse.tmj` 20x16, clima `protected`, interior de grama
  farmable 12x10 em (4,3), piso/parede de madeira de um tile com vão de saída, exterior
  de terra e contorno de pedra. Usa apenas tilesets existentes; nenhum PNG existente foi
  editado.
- Portal `Farm.tmj → greenhouse/start` e volta `greenhouse/toFarm → farm/greenhouseDoor`
  ligados no grafo; `settings.json` inclui o mapa e `farmland.json` registra os 120 tiles.
- Novos jogos começam com `GreenhouseState.Default` (`Unrestored`); o portal bloqueia a
  entrada enquanto `!_greenhouse.IsRestored` com a mensagem de restauração pendente.
  Saves anteriores sem o campo usam `GreenhouseState.FromLegacySave()`, que restaura a
  estufa para não bloquear progresso legado. O sandbox `--dev-tools` oferece
  `Desbloquear estufa (sandbox)` e grava somente no save de teste selecionado.
- A restauração narrativa completa da Fase 42 (Centro Comunitário/Joja) não foi
  implementada; a recarga do regador no ponto de água da estufa ainda é apenas um
  marcador visual e não está integrada. O gate fica no portal; a troca diagnóstica de cena
  (F3) não consulta o estado e o plantio de cultura na cena não chama
  `GreenhouseRules.CanPlantCrop`.
- Runtime carregou a estufa com 300/900 frames e descarte limpo; a captura
  `greenhouse2-0010.png` mostra a borda de madeira, o piso externo e o interior.
- Divergência de árvores no centro da Wiki: **NOT VERIFIED**, não implementada.

### Ajuste de teste: baú em frente à casa e portas interativas

- O prop `chest` saiu de `Farmhouse.tmj` (a célula `(22,4)` voltou a ser livre) e foi
  para `Farm.tmj` no tile `(84,12)` (px `1344,192`), à direita da porta e encostado à
  fachada; a célula também é sólida em `Obstacles` (42 células sólidas autorais).
  Mantiveram-se `entityId=chest.farmhouse` e `containerId=farmhouse.chest` para
  compatibilidade de saves.
- `Phase28TestChest` (Game) concentra a lista determinística de 28 itens: 9
  fertilizantes ×15, 3 aspersores ×3, 8 mudas ×5 e 8 frutas ×5, todos em pilhas que
  cabem no `maxStack` e ocupando 28 dos 36 slots. `DemoGame.InitializeChests` chama
  `Phase28TestChest.Populate` somente no caminho de jogo novo; `RestoreLoadedData`
  substitui o `ChestStore` pelo conteúdo salvo, sem reaplicar a semente em saves
  legados/restaurados.
- `MapAssets.Transition` ganhou o booleano opcional `requiresInteraction` (default
  `false`; valor de tipo inválido é rejeitado). `toFarmhouse` (Farm) e `toFarm`
  (Farmhouse) declaram `true`; os portais da estufa permanecem automáticos.
- A região `toFarmhouse` encolheu de 32×32 para 32×16 na linha 12 (colunas 82–83),
  cobrindo só o vão visual da porta; `toFarm` mantém 32×16 no vão da casa (colunas
  15–16, linha 20).
- `DemoScene.Update` ignora transições `RequiresInteraction` no teste de contato
  automático. O `CheckAction` (X/clique direito) verifica `TransitionInteraction.Find`
  depois de NPC/coleta/colheita/baú/diálogo e antes de previsão/cama/NPC mais próximo,
  aceitando o jogador sobre o retângulo da porta ou mirando um tile que o sobreponha;
  portais automáticos não são retornados por esse helper. As dicas de
  `settings.json` mencionam a porta.
- `TransitionInteractionTests` cobre flag/hitbox, entrada/saída só por interação,
  rejeição de linhas vizinhas e portais da estufa; `ChestTests` cobre a semente de 28
  itens, os 8 slots livres, quantidades válidas e round-trip de save. `FarmMapTests` e
  `ContentStructureTests` foram atualizados para as novas contagens e posições.
- O `README.md` e o roteiro manual foram atualizados; o plano completo (automatizado,
  conteúdo, smoke, sandbox, checklist de baú/portas e critérios de evidência) está em
  [`PHASE28_TEST_PLAN.md`](PHASE28_TEST_PLAN.md). A execução manual e a aprovação
  visual continuam **NOT VERIFIED / BLOCKED_OWNER_ASSET**.

### Correções dos bugs reportados pelo proprietário (plantio e clique direito)

- **Plantio de árvores frutíferas:** `DemoScene.StartToolAction` só aceitava
  `Tool`/`Seed`/`Sprinkler`, rejeitando `Sapling` e `Fertilizer` com `NotFarmland` antes
  de `ResolveToolImpact`. O gate agora usa `FarmingActions.AcceptsToolAction`, que
  inclui `Sapling` e `Fertilizer`. `TryPlantFruitTree` foi separado no helper Game
  `FruitTreePlanting`: `IsSiteEligible` rejeita solo arado (`IsTilled`, regra da Wiki:
  árvore frutífera é plantada diretamente em solo não arado) e, na estufa, exige
  `GreenhouseRules.CanPlantFruitTree` (estado restaurado + slot periférico); `TryPlant`
  valida inventário, site, limites/3x3/ocupação via `FruitTreeCollection.Plant` e só
  então consome exatamente 1 muda. A pegada 3x3 não rejeita mais o jogador: em Stardew o
  jogador fica adjacente ao tile central e não é obstáculo para a muda. Na Fazenda o
  predicado de bloqueio continua `DynamicObstacleGrid.IsSolid`; na estufa usa
  `IsOccupied` (apenas bloqueadores dinâmicos, com limites do mapa) e
  `allowEdgeOverhang=true`, porque as posições periféricas ficam sobre a estrutura
  estática do mapa.
- **Clique direito no baú e no inventário:** o comportamento de referência decompilado
  (`InventoryMenu.rightClick`) tira 1 item quando o cursor está vazio e, com cursor
  ocupado, apenas acumula +1 de uma pilha empilhável compatível enquanto houver
  capacidade; slot vazio, item diferente ou cursor cheio não fazem nada (o clique
  direito nunca deposita no slot). Na Engine, `ContainerCursor` ganhou construtor com
  `IContainerPolicy?`, `TryPickup` passa a acumular retiradas unitárias compatíveis
  (mesmo `ItemId` e atributos, o que inclui qualidade) até `MaxStack` sem mutar em
  recusa, e `TryPlace`/`TryReturn` pré-validam a capacidade inteira para não mover
  parcialmente antes de um falso. Também foi corrigido o caso de retirada de pilha
  inteira (`WithQuantity(0)` não é mais construído). `ChestSession` passou a usar
  `ContainerCursor`; `Take(single:true)` acumula com cursor ocupado, `Place`/`Resolve`
  preservam a atomicidade e `DemoGame.UpdateChest` removeu o guard `Held is null`.
  `InventoryEdit.Transfer(single:true)` com cursor ocupado retira 1 de um slot
  compatível e acumula no cursor; slot vazio, item/qualidade diferente ou cursor no
  máximo retornam falso sem mutar; o clique esquerdo mantém troca/merge/depósito.
- **Testes e evidência:** `FruitTreePlantingTests` cobre gate, solo não arado da
  Fazenda com `Farm.tmj` real, 3x3 bloqueada/sobreposta, consumo de 1 muda, estufa
  restaurada/periférica/centro e estado não restaurado; `ContractTests` cobre acumulação
  e recusa atômica de `ContainerCursor`; `ChestTests` cobre múltiplos cliques direitos
  no inventário/baú, identidade de qualidade e limite `MaxStack`; `PlayerMenuTests` cobre
  acúmulo de 1 em 1, no-op e cursor cheio. A validação manual do input físico e o
  aceite visual permanecem **NOT VERIFIED** (o agente não executou jogo interativo).

## 5. Migração e persistência

- `InventorySlot` ganhou `Quality` com default Normal e
  `InventorySlotSaveData.Quality` com default Normal; slots antigos carregam como Normal.
- `FarmTileSaveData.FertilizerId` é opcional/null; `FarmTileSaveData.Crop.IsDead` é
  opcional e saves antigos permanecem válidos. `CropState.IsDead` é validado sem
  `IsRegrowing`/regrow pendente.
- `DemoSaveData` ganhou `Greenhouse` e `FruitTrees` opcionais, ignorados quando nulos,
  com validação. `Capture` recebe esses estados; `DemoGame.CaptureGameState` e
  `RestoreLoadedData` capturam/restauram `_greenhouse` e `_fruitTrees`, e o
  `DayTransitionRunner` avança a coleção de árvores e publica o candidato.
- `GreenhouseSaveData` é validado por versão, área e estado; ausência do bloco em save
  legado resulta em `GreenhouseState.FromLegacySave()` (restaurado); jogo novo usa
  `GreenhouseState.Default` (não restaurado).
- `LastAdvancedDay` das árvores é persistido, validado e restaurado para impedir avanço
  duplicado do mesmo dia.
- Nenhum save pessoal foi lido ou gravado nos testes; todas as provas usaram diretórios
  temporários isolados em `/tmp/opencode`.

## 6. Testes e comandos

Comandos executados com o SDK em `~/.local/share/ccchaos/dotnet`:

```sh
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build
dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
dotnet run --project src/CCChaos.Game -c Release --no-build -- --frames 180 --save-directory DIR
```

Resultados desta revisão:

- Debug: build 0 avisos/0 erros; **1.424/1.424** testes, 0 falhas/skips.
- Release: build 0 avisos/0 erros; **1.424/1.424** testes, 0 falhas/skips.
- `--validate-content`: **0 erros, 0 avisos**; o validador agora cobre
  `iconTextureAsset`/`Phase28Icons` (128x64), `FruitTrees` (128x384) e o manifesto de 45
  entradas.
- 127 testes novos em relação ao baseline de 1.297 (inclui as 4 regressões de
  `DeveloperDateOverrideTests`): qualidade,
  fertilizante, aspersores, árvores frutíferas, estufa/mapa, ícones/atlas,
  estações/morte sazonal, remoção por picareta, gate/migração, integração da colheita, o
  ajuste de baú/portas (`TransitionInteractionTests` e o teste de semente do baú em
  `ChestTests`) e as regressões de plantio/clique direito (`FruitTreePlantingTests`,
  `ContractTests`, `ChestTests`, `PlayerMenuTests`).
- Smoke isolado de 180 frames em Release após a correção da devtools: exit 0,
  `214 updates, 180 frames`, recursos de cena 0/0/0, descarte limpo e `drawAllocated=0`
  no trecho estável; save temporário em `/tmp/opencode/fix-smoke`.
- Caminho do handler da devtools exercitado programaticamente para override de data,
  avanço canônico e override+avanço, sem exceção e com save/transições válidos; o
  clique X11 real pós-correção ficou `NOT VERIFIED` no ambiente mutter/Wayland.
- Perfil isolado de 1.800 frames em Release (`--profile 1800 --save-directory
  /tmp/opencode/f28-profile-1797504751`): a tentativa excedeu 300 s em primeiro plano e
  concluiu em background com exit 0, **22.995 updates / 1.800 frames**, descarte limpo
  e `drawAllocated=0` nos quatro cenários. A apresentação sofreu throttling em três
  cenários (intervalos ~1.001 ms, FPS ~1; apenas `farmStable` atingiu 58,96 FPS / 60,15
  UPS, com `updates=101, draws=99` e 1.536 B de update); `inactiveUpdates=503`, GC
  4/2/1, `managedBytes=24.467.096`, `workingSetBytes=186.388.480`. Trata-se de evidência
  funcional/descarte sob throttling, não de 60 FPS estáveis em todos os cenários; o
  baseline anterior de 1.800 frames teve descarte limpo, 60 FPS/UPS e `drawAllocated=0`.
  Log inicial preservado em `/home/chayoss/.local/share/opencode/shell/8137fdf9a7c8de6a4d51e79c77e2ee516b2627ec/sh_283a1d614001ZPEjbRLQ1D7UQ0.out`.
- Nenhum teste falhou ou foi marcado skip na execução final. Falhas intermediárias de
  fixture legada e expectativas de Speed/estágio 1 foram corrigidas antes da contagem
  final.

## 7. Engine-only

A infraestrutura existente (`WorldState`, `SimulationClock`, `TileMap`, colisão,
renderização, `ItemContainer`/`ContainerTransfer`) foi suficiente para o domínio. A única
alteração de fonte em `src/CCChaos.Engine` neste lote foi a extensão genérica de
`ContainerCursor` em `Containers/ContainerTransfer.cs`: construtor opcional com
`IContainerPolicy`, acumulação de retiradas compatíveis em `TryPickup` até `MaxStack`,
pré-validação atômica em `TryPlace`/`TryReturn` e correção da retirada de pilha inteira.
Nenhum tipo de item, qualidade, agricultura ou UI entrou na Engine; `CCChaos.Engine`
continua sem referência a `CCChaos.Game`. `SprinklerIrrigation` usa
`WorldState`/`AreaWorldState` já existentes; `FarmingIconAtlas`, `FruitTreeAtlas`,
`ItemCatalogContainerPolicy`, `ChestSession`, `InventoryEdit` e `FruitTreePlanting` são
Game. Contratos Engine-only (incluindo a acumulação do cursor) permanecem cobertos por
`CCChaos.Engine.Contracts.Tests`.

## 8. Conteúdo e assets

Dois PNGs provisórios foram adicionados ao conteúdo pela continuidade da Fase 28, já
registrados em `Content.mgcb`, `assets.json` (`state: "provisional"`) e validados por
dimensão:

| Asset | Estado | Especificação atual | Consumidor |
|---|---|---|---|
| `Sprites/Farming/Phase28Icons.png` | provisório, 128x64 | 8 colunas x 4 linhas de 16 px; 28 ícones de item (frames 0–27), 3 aspersores colocados (28–30) e planta morta (31) | hotbar, menu, cena |
| `Sprites/Farming/FruitTrees.png` | provisório, 128x384 | 4 estágios x 8 espécies de 32x48 px | `DemoScene`/árvores |
| `Maps/Greenhouse.tmj` | provisório | mapa 20x16 com tilesets existentes e interior 12x10 | área/portal |

Arte autoral final ainda necessária para: 9 ícones de fertilizante, 3 ícones e 3 sprites
de aspersor colocado, 8 frutos, 8 mudas/estágios de árvore frutífera, estufa
externa/interna final e portais, e eventual indicador visual de qualidade (hoje a
qualidade é rótulo textual). Nenhum PNG/atlas existente foi gerado, recolorido ou
alterado por este lote; os dois novos PNGs provisórios foram preservados como estavam.

## 9. Validação manual

A estufa foi capturada em runtime (`greenhouse2-0010.png`) com borda de madeira, piso
externo, interior de grama e jogador. Não há captura manual de qualidade, fertilizante
aplicado, aspersor irrigando/colocado, árvore com fruto, planta morta ou virada sazonal.
A matriz visual desses sistemas permanece **NOT VERIFIED / BLOCKED_OWNER_ASSET**. Build e
testes não provam aparência, legibilidade, posicionamento, escala, colisão visual ou
sensação de jogo. Também não foram executados manualmente pelo agente o baú externo, a
semente de jogo novo, a hitbox reduzida nem a entrada/saída interativa das portas; o
smoke apenas carrega a Fazenda e não abre baú nem exercita input físico. O roteiro
detalhado está em [`PHASE28_TEST_PLAN.md`](PHASE28_TEST_PLAN.md). A validação manual e
o aceite estético são do proprietário.

## 10. Performance

- Irrigação de aspersores ocorre apenas na transição diária, não por frame.
- Árvores/estufa são domínio de processamento diário; nenhuma varredura global por frame
  foi adicionada.
- O smoke de 180 frames após a correção da devtools confirmou descarte limpo (`214
  updates / 180 frames`) e `drawAllocated=0` no trecho estável.
- O ajuste de baú/portas e as correções de plantio/clique direito não adicionaram
  varredura por frame: a semente do baú ocorre na criação de jogo novo,
  `TransitionInteraction.Find` é chamado somente no `CheckAction`, o plantio ocorre na
  ação contextual e `ContainerCursor` é usado apenas em eventos de clique; o perfil de
  1.800 frames não foi reexecutado após esses ajustes.
- O perfil de 1.800 frames do baseline da Fase 28 registrou descarte limpo, 60 FPS/UPS e
  `drawAllocated=0`. A execução pós-integração concluiu com exit 0 (22.995 updates /
  1.800 frames), descarte limpo e `drawAllocated=0` nos quatro cenários, mas sofreu
  throttling de apresentação próximo de 1 FPS em três cenários e `inactiveUpdates=503`;
  apenas `farmStable` manteve ~59 FPS / 60 UPS. O resultado é funcional, não benchmark de
  frame time; o log inicial foi preservado.
- Não há benchmark específico de aspersores/árvores com milhares de instâncias; o custo
  diário permanece **PARTIAL / NOT VERIFIED** em escala.

## 11. Pendências

1. ~~Conectar a captura/restauração global de `Greenhouse` e `FruitTrees` no `DemoGame`.~~
   Concluído: `CaptureGameState`/`RestoreLoadedData` e o runner cobrem ambos.
2. ~~Integrar aspersores ao caminho contextual e a uma fonte sandbox.~~
   Concluído: `PlaceableCatalog`, três itens, colocação/retirada, ícone/sprite provisórios
   e grant `--dev-tools`.
3. ~~Integrar árvores frutíferas a `DemoScene`, inventário e save global.~~
   Concluído: 16 itens, plantio/coleta/remoção, atlas provisório, persistência global e
   18 posições periféricas na estufa.
4. ~~Integrar o estado Unrestored/Restored à abertura do portal e ao sandbox isolado.~~
   Concluído para o portal e para `Desbloquear estufa (sandbox)`, com `FromLegacySave`
   para saves antigos. Permanecem pendentes: restauração narrativa completa da Fase 42,
   bloqueio do atalho diagnóstico F3, validação de `CanPlantCrop` na cena e recarga de
   água no ponto de água da estufa.
5. Decidir a divergência de árvores no centro da estufa com evidência da versão 1.6.15;
   hoje **NOT VERIFIED**, não implementada.
6. ~~Implementar morte/sobrevivência sazonal de culturas externas e remoção sazonal de
   fertilizante com testes.~~ Concluído com estações `spring/summer/fall`, morte externa
   em virada para estação não permitida, remoção de fertilizante, planta morta removível
   pela picareta e preservação na estufa protegida. A validação de Speed-Gro contra
   calendários nomeados de Stardew (Blue Jazz, Parsnip, Cauliflower, Blueberry, Starfruit,
   Ancient Fruit) permanece **NOT VERIFIED**, pois o catálogo atual tem apenas `cropA` e
   `cropB`.
7. Obter/validar a arte autoral final listada na seção 8, incluindo os dois atlas
   provisórios e o mapa/tiles da estufa; aprovação estética é do proprietário.
8. Prover aquisição normal (ou grant sandbox) para fertilizantes e mudas; hoje só
   aspersores e a estufa têm ação no sandbox, e não há loja/crafting. O baú em frente à
   casa semeia os 28 itens apenas em jogo novo como apoio de teste manual; isso não é
   uma fonte de aquisição de gameplay e não sobrescreve saves restaurados.
9. Executar inspeção visual dos sistemas restantes, o checklist manual do baú externo e
   das portas (`PHASE28_TEST_PLAN.md`) e fazer benchmark de escala para
   aspersores/árvores. O perfil pós-integração de 1.800 frames foi executado (exit 0,
   descarte limpo, `drawAllocated=0`), mas ficou sob throttling em três cenários e não
   foi repetido após o ajuste de baú/portas; não é evidência de 60 FPS estáveis.
10. Executar `--dev-tools`, smoke e inspeção manual de input/visual segundo
    `PHASE28_TEST_PLAN.md`; o agente executou apenas automatizado e smoke isolado.
11. Validar manualmente o plantio de muda em solo não arado da Fazenda (inclusive no
    tile adjacente ao jogador) e a acumulação de clique direito no baú e no menu; os
    testes automatizados cobrem domínio/regra/cenário headless, não o binding físico.
    Observação não corrigida: os 18 slots periféricos da estufa têm espaçamento 2 e
    vizinhos compartilham uma linha/coluna do 3x3 sob a regra atual de não sobreposição;
    decidir com o proprietário se o layout ou a regra da estufa deve mudar.

## 12. Git

- Branch `main`, HEAD `7136316`, sete commits à frente de `origin/main`.
- **Nenhuma operação Git mutável** foi executada: sem add, commit, tag, push, reset,
  clean, checkout, switch, rebase, merge ou cherry-pick.
- 71 arquivos rastreados modificados, 40 remoções rastreadas (migração de `Data/` e
  texturas para `Content/`) e 39 entradas não rastreadas de qualidade, fertilizante,
  aspersores, árvores, estufa, mapa, atlas provisórios, manifesto, documentos, testes,
  novos arquivos do ajuste (`TransitionInteraction.cs`, `Phase28TestChest.cs`,
  `TransitionInteractionTests.cs`, `PHASE28_TEST_PLAN.md`) e deste lote
  (`FruitTreePlanting.cs`, `FruitTreePlantingTests.cs`), totalizando 150 entradas;
  `git diff --check` limpo.
- Os dois PNGs de referência do proprietário continuam não rastreados e intactos.

## 13. Próxima fase

A Fase 29 (economia/lojas/preços) **não foi iniciada**. Qualquer início exige autorização
explícita do proprietário. A Fase 28 permanece aberta até arte final, validação manual
(incluindo o checklist de baú/portas de `PHASE28_TEST_PLAN.md`), aquisição e pendências
de estufa/Speed-Gro serem concluídas e aceitas.
