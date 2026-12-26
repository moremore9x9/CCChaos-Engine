# Relatório da Fase 30 — Pesca

**Data:** 25/12/2026 (relatório técnico original); aceite formal em 26/12/2026
**Branch / HEAD:** `main` / `ecbfc60` (Fase 29-B) na abertura; corte aprovado consolidado
em commit local e marcado com a tag anotada `phase-30` em 26/12/2026
**SDK:** .NET 10.0.403
**Status final honesto:** **ACCEPTED** — implementação, verificação técnica, arte
provisória original, capturas runtime e correções finais de comércio concluídas; o
proprietário declarou a **Fase 30 aceita** em 26/12/2026 e autorizou o commit local com a
tag `phase-30` (ver §19). As seções técnicas preservam a evidência histórica anterior ao
aceite (arte final `BLOCKED_OWNER_ASSET`; arte provisória `provisional`; aprovação
estética/manual do agente `NOT VERIFIED`; Gate E `PARTIAL`); **Fase 31 não iniciada**.

## 1. Resumo funcional

A Fase 30 adiciona pesca completa ao CCChaos.Game sobre infraestrutura genérica da
CCChaos.Engine: duas regiões de água em dados (`farm.lake` e `farm.eastPond`), minijogo
determinístico em timestep fixo com cinco perfis de movimento e dez níveis de
dificuldade, catálogo de 19 espécies (12 peixes, 2 especiais, 3 lixos e 2 algas), três
varas com progressão de alcance/isca/acessório, três iscas, dois acessórios
(`bobber`/`spinnerTackle`), tesouros no minijogo, covos com coleta passiva diária,
tamanho/qualidade/raridade/perfeito, coleção persistente, HUD e feedback textual,
integração com loja, venda direta, remessa D+1, carteira/ledger, save aditivo,
transição diária e validação de conteúdo. A interface usa retângulos e texto dos
componentes existentes; sob autorização explícita e a política D104/D105, os 30 itens
de pesca receberam ícones provisórios originais no atlas `FishingIcons.png` e foram
geradas 8 capturas runtime reais em `docs/phases/30/captures/`. A arte provisória não é
arte final e a aprovação estética do proprietário permanece `NOT VERIFIED`.

## 2. Estado inicial do repositório e Git

- HEAD inicial: `ecbfc60` (`feat: concluir Fase 29-B...`), branch `main`, árvore limpa.
- Baseline: 1.747 testes em Debug/Release, builds 0 warnings/0 erros, validação de
  conteúdo 0 erros/0 avisos.
- Nenhuma operação Git mutável foi executada (`add`, `commit`, `tag`, `push`, `reset`,
  `clean`). A tag `phase-29` e o histórico foram preservados.
- Saves pessoais e artes existentes não foram tocados. Na primeira rodada (implementação)
  nenhum PNG foi criado ou editado e a política D104 autorizou pixels provisórios
  originais sob autorização explícita; em seguida, na mesma data, o proprietário pediu
  explicitamente as pixel arts necessárias e a conclusão do gate N. Essa segunda etapa
  produziu apenas o atlas provisório original `FishingIcons.png` (D105), sua fonte,
  preview e 8 capturas runtime, sem alterar `Phase28Icons.png` nem qualquer arte
  autoral existente.

## 3. Auditoria KEEP / EXTEND / NEW

| Componente | Decisão | Destino | Justificativa |
|---|---|---|---|
| `DeterministicRandom` | **EXTEND** | Engine | Derivação/restauração de estado e inteiros/booleanos genéricos necessários a seeds independentes de encontro, covo e minijogo; mantém `NextUnitDouble`, `NextSingle`, `Shuffle` etc. |
| `ContainerTransaction` + `ItemContainer` | **KEEP** | Engine | Já garantia transações atômicas/revisão; pesca reutiliza por `FishingTransaction` sem duplicar. |
| `HoldInputTracker`, `FixedStepTimeline`, `SimulationPauseController`, `TileGridQuery` | **NEW** | Engine | Mecanismos genéricos reais: duração de hold, passos fixos, pausa por domínio e consultas de grade (componentes, profundidade, validação de colocação). Sem tipos do Game. |
| `SimulationClock`, `JsonSaveStore`, `ContentManager`, renderer/câmera/UI | **KEEP** | Engine | Base MonoGame e persistência existentes permanecem autoridades. |
| `ItemCatalog`/`Inventory` | **EXTEND** | Game | Categorias de pesca, `AllowsQuality` (Produce/Fish), `UsesSingleSlot` para varas, validação de vara única. |
| `EconomyPricing`/`CommerceService`/`EconomyTrading`/`ShippingBin`/`ShippingSession` | **EXTEND** | Game | Preços/categorias de pesca, compra/venda/remessa com peixe de qualidade; carteira/ledger não duplicados. |
| `ContentValidator`, `TitleText`/`title-text.json`, `DemoSaveData`, `DayTransitionRunner` | **EXTEND** | Game | Validação de `fishing.json`/regiões, localização pt-BR/en, save aditivo e processamento diário dos covos. |
| `Gameplay/Fishing/*`, `Content/Data/fishing.json` | **NEW** | Game | Regras, catálogo, minijogo, encontro, estado, persistência, transação, resolução de água e validação específicos da pesca. |
| `DemoScene`/`DemoGame`/menu/hotbar | **EXTEND** | Game | Fluxo de pesca ativa, covos, coleção, equipamento, HUD, pausa e feedback. |
| `ShippingCategoryCatalog` | **KEEP** | Game | Sem categoria de peixe; pesca permanece em `other` no resumo 29-B (`ShippingSummaryTests` preservado). |

A Engine não referencia o Game; nenhuma regra de peixe, vara, isca, covo ou economia
foi movida para a Engine.

## 4. Propriedade Engine / Game por sistema

- **Engine:** RNG determinístico (`DeterministicRandom`), transações de contêiner
  (`ContainerTransaction`), input contínuo (`HoldInputTracker`), timestep fixo
  (`FixedStepTimeline`), pausa por domínios (`SimulationPauseController`), consulta de
  grade/regiões/profundidade/colocação (`TileGridQuery`), relógio, scheduler, save JSON,
  renderização e UI base.
- **Game:** catálogo e condições de pesca, perfis/dificuldade, minijogo, seleção de
  espécies/tesouro/loot, qualidade/tamanho, sessão e estado, covos, transações de
  inventário, equipamento, economia, coleção, localização, HUD, menus, save/migração e
  validação de conteúdo.

### 4a. Matriz de capacidades da Engine

| Capacidade | Estado | Arquivos Engine | Testes Engine-only | Call sites reais no Game |
|---|---|---|---|---|
| Aleatoriedade determinística + derivação/restauração | EXTENDED / PASS | `Randomness/DeterministicRandom.cs` | `EngineSimulationInfrastructureTests.DeterministicRandomDerivationsAreStableAndIndependent`, `...RestoresCapturedStateIncludingZero`; `DeterministicRandomContractTests` | `FishingEncounterRules.CreateSeed/CreatePotSeed`, `FishingMinigame`, `FishingState`, ciclos de 28/112 dias |
| Transações atômicas de contêiner | EXISTING / PASS | `Persistence/ContainerTransaction.cs`, `ItemContainer` | testes existentes de `ContainerTransaction` | `FishingTransaction.TryConsume/TryGrant/CanGrant` |
| Input contínuo (pressed/held/released, duração) | NEW / PASS | `Input/HoldInputTracker.cs` | `HoldInputTrackerTracksDurationsPressAndRelease` | `DemoScene._holdInput`, `FishingMinigame.Update(TimeSpan, HoldInputTracker<DemoAction>)` |
| Timestep fixo com acumulador/round-trip | NEW / PASS | `Simulation/FixedStepTimeline.cs` | `FixedStepTimelineAccumulatesRemainderAndRoundTripsState`, `...SaturatesLargeElapsedSafely` | `FishingMinigame` (16 ms; 1×48 ms == 3×16 ms) |
| Pausa por domínios independentes | NEW / PASS | `Simulation/SimulationPauseController.cs` | `SimulationPauseControllerKeepsIndependentDomainReasons` | `DemoGame._fishingPause` (`GamePauseDomain.Fishing`), `DemoScene.FishingPausesWorldClock` |
| Consulta espacial/metadados de grade | NEW / PASS | `Maps/TileGridQuery.cs` | `TileGridQueryFindsDeterministicRegionsAndDepth` | `FishingWaterResolver.Create`, `FishingContentValidator.ValidateRegions` |
| Distância/borda/profundidade (`Depth`) | NEW / PASS | `TileGridAnalysis.Depth` | `TileGridQueryFindsDeterministicRegionsAndDepth` | `FishingWaterResolver.Depth`, `TryResolve`, covos rasos, HUD de alcance/profundidade |
| Validação de colocação (`CanPlace`) | NEW / PASS | `TileGridQuery.CanPlace` | `TileGridQueryCanPlaceHonorsBoundsAllowedAndBlocked` | `FishingWaterResolver.CanPlaceCrabPot` (células rasas livres e bloqueadores) |
| Base MonoGame, relógio, save JSON, renderer/UI | EXISTING / NOT NEEDED alterar | — | suítes existentes | Reutilizados sem API nova |

## 5. Arquivos adicionados e alterados

**Novos (Engine):** `src/CCChaos.Engine/Input/HoldInputTracker.cs`,
`Maps/TileGridQuery.cs`, `Simulation/FixedStepTimeline.cs`,
`Simulation/SimulationPauseController.cs`.

**Novos (Game):** `Content/Data/fishing.json`; `Gameplay/Fishing/FishingCatalog.cs`,
`FishingContentValidator.cs`, `FishingEncounter.cs`, `FishingMinigame.cs`,
`FishingPersistence.cs`, `FishingState.cs`, `FishingTransaction.cs`,
`FishingWaterResolver.cs`; na etapa de arte/captura (D105):
`Content/Sprites/Fishing/FishingIcons.png`, `Gameplay/Fishing/FishingIconAtlas.cs` e
`Gameplay/DemoGame.Phase30Capture.cs`.

**Novos (testes):** `tests/CCChaos.Engine.Tests/EngineSimulationInfrastructureTests.cs`,
`FishingTests.cs`, `FishingCoverageTests.cs`, `FishingCycleSimulationTests.cs`,
`FishingBalanceTests.cs`.

**Novos (evidências da Fase 30):** `docs/phases/30/art/FishingIcons_preview_8x.png`,
`docs/phases/30/art/generate_fishing_icons.py`, `docs/phases/30/captures/README.md` e os
8 PNGs de `docs/phases/30/captures/` (HUD espera/mordida, minijogo 960×540 e 480×270,
inventário 100/150%, coleção 100/75%).

**Modificados:** `DeterministicRandom.cs`; `commerce.json`, `economy.json` (70 itens),
`items.json` (70 itens; 30 de pesca com `iconTextureAsset` e `iconFrame` 0–29),
`title-text.json` (315 chaves/idioma); `Content.mgcb` e `assets.json` (atlas provisório
`provisional`); `ContentValidator.cs`; `DemoGame.cs`, `DayTransitionRunner.cs`,
`DemoScene.cs`, `Program.cs`, `DemoGame.Phase28Capture.cs`; `CommerceService.cs`,
`EconomyPricing.cs`, `EconomyTrading.cs`, `ShippingBin.cs`, `ShippingSession.cs`;
`Inventory.cs`, `ItemCatalog.cs`, `FarmingAssets.cs`; `DemoSaveData.cs`;
`DemoGame.Commerce.cs`, `DemoGame.Shipping.cs`, `DemoHotbarContent.cs`,
`DemoHotbarView.cs`, `PlayerMenu.View.cs`, `DemoGame.PlayerMenu.cs`; `TitleText.cs`;
testes `ContentValidatorTests.cs`, `EconomyPricingTests.cs`, `FarmingContentTests.cs`,
`FishingTests.cs`, `ChestTests.cs`; fixture legada
`tests/CCChaos.Engine.Tests/Fixtures/Legacy/Data/economy.json` (mantém 40 itens; só
recebe as 8 categorias de `categoryPercents`). A Engine recebeu suas mudanças na
primeira rodada da Fase 30, mas **não foi alterada na etapa de arte/captura**.

## 6. Catálogo inicial e regiões

**Regiões (dados, `fishing.json`):**

| ID | Nome | Mapa | Âncora | Células mín–máx | Células reais |
|---|---|---|---|---|---|
| `farm.lake` | Grande Lago | `farm` | `(16,58)` | 100–9999 | 618 |
| `farm.eastPond` | Lago Leste | `farm` | `(83,49)` | 40–200 | 115 |

Água = tiles `17..24` do `Farm.tmj`, resolvida por `FishingWaterResolver` com
`TileGridQuery`. Profundidade é distância de borda (borda = 1).

**Espécies (19):**

| Item | Tipo | Regiões | Estação | Horário | Clima | Prof. | Peso | Raridade | Dif. | Perfil | Tamanho (cm) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `carp` | fish | lake, pond | todas | 06–26h | todos | ≥1 | 55 | common | 1 | smooth | 25–60 |
| `sunfish` | fish | pond | primavera, verão | 06–18h | sunny, wind | ≥1 | 30 | common | 2 | smooth | 15–40 |
| `bass` | fish | lake | primavera, outono | 06–19h | todos | ≥2 | 22 | common | 3 | mixed | 30–65 |
| `catfish` | fish | lake | primavera, outono | 06–22h | rain, storm | ≥2 | 10 | uncommon | 5 | mixed | 35–80 |
| `trout` | fish | lake | verão, outono | 06–19h | todos | ≥3 | 16 | uncommon | 4 | mixed | 25–70 |
| `pike` | fish | lake, pond | verão, inverno | 06–20h | todos | ≥3 | 9 | uncommon | 5 | dart | 40–90 |
| `salmon` | fish | lake | outono | 06–19h | todos | ≥3 | 7 | rare | 5 | mixed | 50–100 |
| `sturgeon` | fish | lake | verão, inverno | 06–19h | todos | ≥4 | 4 | rare | 6 | mixed | 80–150 |
| `flounder` | fish | pond | primavera, verão | 06–20h | todos | ≥2 | 14 | uncommon | 4 | smooth | 25–60 |
| `herring` | fish | pond | primavera, inverno | 06–20h | todos | ≥2 | 18 | common | 3 | dart | 20–55 |
| `perch` | fish | pond | inverno | 06–19h | todos | ≥1 | 20 | common | 3 | mixed | 20–50 |
| `eel` | fish | lake, pond | primavera, outono | 16–26h | rain, storm | ≥2 | 8 | rare | 6 | dart | 40–100 |
| `moonfish` | special | lake | outono, inverno | 18–26h | todos | ≥4 | 2 | special | 7 | mixed | 50–110 |
| `goldenKoi` | special | lake | verão | 06–19h | todos | ≥4 | 2 | special | 7 | dart | 45–100 |
| `oldBoot` | trash | lake, pond | todas | qualquer | todos | ≥1 | 8 | common | — | — | — |
| `discardedCan` | trash | lake, pond | todas | qualquer | todos | ≥1 | 6 | common | — | — | — |
| `driftwood` | trash | lake, pond | todas | qualquer | todos | ≥1 | 6 | common | — | — | — |
| `greenAlgae` | algae | lake, pond | todas | qualquer | todos | ≥1 | 9 | common | — | — | — |
| `seaweed` | algae | lake, pond | todas | qualquer | todos | ≥2 | 8 | common | — | — | — |

`trash`/`algae` são interação `Quick` (sem minijogo, `castSeconds=0.3`); peixes e
especiais usam `minigame`. Tesouros (`treasureLoot`): `sunkenChest` 60%, `ancientCoin`
40%.

## 7. Disponibilidade, raridade, tamanho e qualidade

- `SelectSpecies` é **estrito, sem fallback**: considera somente espécies que satisfazem
  região + profundidade (`minDepth`; `maxDepth` opcional, 0/ausente = sem limite) +
  estação + janela de horário (`[startMinute,endMinute)`, 0..1560) + clima; lança
  `InvalidOperationException` se não houver candidato. `lureBait` altera pesos apenas
  após os filtros.
- Raridade é metadado de catálogo e **não altera** qualidade nem preço.
- Tamanho sorteado por seed entre `minSizeCm` e `maxSizeCm`. Qualidade base:
  razão `<0.55` Normal, `>=0.55` Prata, `>=0.85` Ouro (não-peixes sempre Normal).
  `Perfect` promove um tier somente se a base for Prata/Ouro (Prata→Ouro,
  Ouro→Irídio; Normal perfeito permanece Normal). Qualidade multiplica venda em
  100/125/150/200%.
- Peixe é `AllowsQuality`; `Inventory`, `EconomyPricing`, comércio, remessa e UI
  aceitam peixe com qualidade. Lixo não é vendável (`sellable:false`) e é descartado
  pelo fluxo do inventário.

## 8. Minijogo, iscas e acessórios

- **Minijogo:** `FishingMinigame` com `FixedStepTimeline` de 16 ms, progresso inicial
  0.2, barra com lift/gravity/velocidade máxima, peixe com alvo/amplitude/bias/
  previsibilidade por perfil, sem teleporte; `HoldInputTracker<DemoAction>` alimenta
  o hold; `Perfect` se `MissedSteps == 0`; timeout de 45 s; tesouro por sobreposição
  (chance base 0.28, janela 6 s, hold 0.35 s); em fuga (`Progress <= 0`) ou timeout
  `DiscardTreasureOnEscape` zera coleta/hold/presença do tesouro.
- **Perfis:** `smooth` (vel. 0.8, intervalo 1.6 s, amplitude 0.65, bias 0,
  previsib. 0.35), `mixed`, `dart`, `sink` (bias +0.28), `rise` (bias −0.28); os
  parâmetros efetivos por dificuldade vêm de `FishingCatalog.GetBehavior` e das
  regras do minijogo.
- **Varas (compra 200%):** `bambooRod` (120g; alcance 3, barra +0, mordida ×1.0, sem
  isca/acessório); `fiberglassRod` (840g; alcance 4, barra +0.05, mordida ×0.85,
  aceita isca, 0 acessórios); `carbonRod` (1900g; alcance 5, barra +0.09, mordida
  ×0.75, aceita isca, 1 acessório; iscas `bait`/`lureBait`/`treasureBait`).
- **Iscas:** `bait` (12g; mordida ×0.75); `lureBait` (24g; mordida ×0.85; boost
  `carp`/`sunfish`/`bass`/`flounder` ×1.8); `treasureBait` (50g; mordida ×0.90;
  `TreasureChanceBonus 0.12`). Consumidas ao lançar; isca sem estoque é desacoplada.
- **Acessórios:** `bobber` (180g; barra +0.04, penalidade de fuga ×0.8, mordida
  ×1.0, tesouro 0); `spinnerTackle` (280g; barra 0, fuga ×1.0, mordida ×0.8,
  tesouro 0). Equipar/acoplar pelo menu (`Espaço`/`Enter` no slot; tooltip
  “Espaço: equipar ou acoplar”); clique esquerdo mantém o fluxo existente.

## 9. Ciclo de armadilhas (covos)

- `crabPot` custa 240g na loja; limite de 64 covos e 8 capturas pendentes.
- Colocação com `UseTool` em água rasa adjacente válida (`CanPlaceCrabPot`), sem covo
  no tile, com célula bloqueável respeitada; consumo transacional via
  `FishingTransaction`; rollback se falhar; remoção por `P`/`Delete` (RemoveObject)
  devolve covo, isca de covo em espera e pendência, com `CanGrant` pré-validado.
- Fases `Empty → Waiting` (`TryBaitCrabPot` com isca) `→ Ready/Empty` no
  `AdvanceDay`: só processa `Waiting` com `LastProcessedDay < day`, consome a isca e
  seleciona loot determinístico por seed/mapa/tile/dia/ciclo; `Ready` não reprocessa;
  idempotente por dia; `Wait`/`Restore` rejeitam estados incoerentes (Waiting com
  pendência; Empty/Ready com isca).
- Coleta por `CheckAction` (RMB/X) em covo pronto: `TryGrant` da pendência e
  `ClearPotPending`; se inventário cheio, a pendência permanece no covo. `RecordCatch`
  usa método `CrabPot` quando a coleta é registrada.
- **Balanço aplicado:** `chancePercent` 65 → **80%**, `oldBoot` 12 → 6,
  `discardedCan` 8 → 4, `sunkenChest` 3 → 4 e `bass` (primavera/outono) peso 12.
  Resultado: líquido positivo após isca de 12g em todas as estações (3,40–6,41 g/dia;
  retorno 37,5–70,7 dias), sem dominar a economia.

## 10. Inventário, economia, save e transição diária

- **Inventário:** `ItemCatalog` com 70 itens e 8 categorias de pesca; os 30 itens de
  pesca usam `atlasFrame:-1`, `iconFrame` 0–29 e
  `iconTextureAsset:"Sprites/Fishing/FishingIcons"` (atlas provisório original);
  `iconTextureAsset` é opcional por item e o global legado continua
  `Sprites/Farming/Phase28Icons`; varas únicas; peixe com qualidade;
  `FishingTransaction` reutiliza `ContainerTransaction` para consumo e concessão
  atômicos (inclusive rollback).
- **Economia:** preços de compra/venda e categorias em `economy.json` (70 itens);
  `farm.store` vende varas, iscas, acessórios e covo; `farm.buyer` aceita
  `fish`/`algae`/`treasure`; `itinerantPool` mantido em 10 itens sem `bait`/`bobber`.
  Peixe com qualidade entra em venda direta, remessa e liquidação idempotente D+1 sem
  duplicar carteira/ledger; lixo e `driftwood` não são vendáveis.
- **Save:** `FishingSaveData` aditivo opcional em `DemoSaveData` (revisão
  `phase29-2` mantida, sem bump): registros de captura, contador de encontros, covos,
  pendências (máx. 8), vara/isca/acessório equipados, tentativas, fugas, próximo ID de
  covo; `null` explícito rejeitado; `ValidateStructure` e `FishingState.Restore`
  validam loadout/registros/covos/pendências; save legado continua válido.
- **Transição diária:** `DayTransitionRunner` recebe `Fishing`, `FishingCatalog` e
  `FishingWorldSeed`, chama `AdvanceDay` no candidato antes de publicar/gravar,
  preservando farming, economia e NPCs; covos prontos e pendências sobrevivem a
  save/load.
- **Coleção:** `FishingCatchRecord` guarda contagem, maior tamanho, melhor qualidade,
  primeira/última captura, primeira/última região e método (`Rod`/`CrabPot`); recorde
  atualiza região/método em melhor tamanho **ou** qualidade (`better = newSize ||
  newQuality`); menu `E` → **Coleções** → **Peixes**.
- **Captura pendente:** `FishingPendingCatch` (máx. 8) preserva peixe quando o
  inventário está cheio; entrega automática no próximo update livre; só registra
  `RecordCatch` após `TryGrant` ou `AddPendingCatch` aceitos.

## 11. Migrações

- Nenhum bump de `CurrentContentRevision` (`phase29-2`); `FishingSaveData` é opcional
  e ausente em saves anteriores é equivalente a estado vazio.
- Revisões aceitas seguem `null`, `phase25-1`, `phase29-1`, `phase29-2`; saves da
  Fase 28/29 preservam inventário, baú, economia, comércio, NPCs, remessa e resumo.
- `FishingState.Restore` valida estrutura e reconcilia sem descartar dados válidos;
  fixture legada de `economy.json` (40 itens) continua aceita pela validação de
  conteúdo.

## 12. Testes executados (contagens reais)

| Comando | Resultado |
|---|---|
| `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | 0 warnings, 0 erros |
| `dotnet test --solution CCChaos.sln -c Debug --no-build` | **1.796 total, 1.796 aprovados, 0 falhas, 0 skipped** |
| `dotnet build CCChaos.sln -c Release --no-restore -m:1` | 0 warnings, 0 erros |
| `dotnet test --solution CCChaos.sln -c Release --no-build` | **1.796 total, 1.796 aprovados, 0 falhas, 0 skipped** |

Baseline 1.747 → +49 novos fatos: 8 `EngineSimulationInfrastructureTests` (Engine-only,
projeto que referencia Engine; sem Game), 24 `FishingTests` (21 iniciais + 3 de atlas/
metadados/png provisório), 10 `FishingCoverageTests`, 2 `FishingCycleSimulationTests`,
3 `FishingBalanceTests` e 2 `ContentValidatorTests` (atlas de pesca ausente/dimensões).
Cobertura específica: catálogo/validação (15.1), lançamento/minijogo/perfis/hold/
timestep/tesouro (15.2), equipamento/iscas/acessórios (15.3), captura/qualidade/
coleção/pendências (15.4), tesouros (15.5), armadilhas/estados/round-trip/remoção
(15.6), economia/ciclos de 28 e 112 dias (15.7), migração/regressão Fase 28/29 (15.8),
Engine-only (15.9) e arte provisória/validação de conteúdo (15.10). Logs finais:
`/tmp/opencode/phase30-capture-test-debug-2.log`,
`/tmp/opencode/phase30-capture-test-release-2.log`; logs iniciais da implementação:
`/tmp/opencode/phase30-test-debug.log`, `/tmp/opencode/phase30-test-release.log`.

**Balanceamento (§17, `FishingBalanceTests`, log `/tmp/opencode/phase30-balance.log`):**

- Minijogo (controlador PD determinístico, 32 seeds × 5 perfis × 5 dificuldades):
  direto 740/800; atraso de 48 ms 717/800; por dificuldade direto
  `1:160/160, 3:159/160, 5:155/160, 7:147/160, 10:119/160`; atrasado
  `1:160/160, 3:160/160, 5:155/160, 7:142/160, 10:100/160`; tempo médio direto
  2,40 s (dif. 1) → 5,03 s (dif. 10). Perfis Dart são os mais difíceis.
- Seleção (2.000 amostras/cenário): elegibilidade estrita validada; lixo+algas global
  31,3%; `lureBait` no Lago Leste eleva o grupo-alvo (carp+sunfish+flounder
  1.244→1.496 de 2.000) sem mudar espécies elegíveis.
- Tesouro: 28,2% base → 40,2% com `treasureBait` (acessórios atuais não somam bônus de
  tesouro).
- Valor esperado por lançamento (qualidade Normal, sem minijogo): Grande Lago
  primavera 19,47g, verão 41,54g, inverno 28,48g; Lago Leste primavera 25,65g; isca
  12g → margem positiva.
- Covos: líquido diário 6,41/3,40/5,63/6,05g (prim/ver/out/inv), retorno 37,5/70,7/
  42,6/39,7 dias; taxa de sucesso observada 2.399/3.000 (80,0%); peixes sazonais
  presentes nas estações corretas e ausentes nas demais.
- Ciclos reais (log `/tmp/opencode/phase30-cycle-metrics.log`): 28 dias → ouro 1907,
  pesca estimada 1777 vs agricultura 3660, 58 capturas/58 tentativas, 8 perfeitas,
  6 tesouros, convos 25 coletas/9 peixes; 112 dias → ouro 8203, pesca 9161 vs
  agricultura 6460, 226 capturas/226 tentativas, 58 perfeitas, 25 tesouros, covos 91
  coletas/42 peixes, quatro estações e todos os climas presentes, ledger 64/256 e
  save/load diário íntegro.

## 13. Builds Debug/Release

Ambos `CCChaos.sln` com `--no-restore -m:1`: **0 warnings, 0 erros** (inclusive após
a arte provisória, o modo de captura e o ajuste de layout da coleção). Logs finais:
`/tmp/opencode/phase30-capture-build-debug-4.log`,
`/tmp/opencode/phase30-capture-build-release-2.log`; logs iniciais:
`/tmp/opencode/phase30-build-debug.log`, `/tmp/opencode/phase30-build-release.log`.

## 14. Validação de conteúdo

`dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
src/CCChaos.Game` → código 0, **“Validação de conteúdo: 0 erros, 0 avisos.”**
(`/tmp/opencode/phase30-capture-validate-content-2.log`; versão inicial em
`/tmp/opencode/phase30-validate-content.log`). A validação cobre o novo atlas
provisório, a referência condicional `iconTextureAsset` e o contrato 128×64.

## 15. Smoke tests e capturas

- **Smoke Release isolado, 180 frames:** 1ª tentativa
  (`/tmp/opencode/phase30-smoke-vuCgxD`, timeout 90 s) terminou com **rc=124
  (timeout)** sob throttling de display (~1 FPS; primeiro frame 8.611 ms / draw
  7.685 ms), log preservado em `/tmp/opencode/phase30-smoke.log`. 2ª tentativa
  isolada (`/tmp/opencode/phase30-smoke2-6QqFFh`, timeout 240 s,
  `SDL_AUDIODRIVER=dummy`) terminou com **rc=0**: “Encerramento normal: 207 updates,
  180 frames; recursos descartados.”, ~59,9 FPS, log
  `/tmp/opencode/phase30-smoke2.log`.
- O smoke é prova de inicialização/execução/descarte, **não** de input físico,
  interação, áudio ou aparência.
- **Capturas da Fase 30 (runtime real):** novo modo opt-in `--phase30-capture <dir
  absoluto novo/vazio>`, modelado em `--phase29b-capture`, com save temporário isolado
  (`/tmp/ccchaos-phase30-{pid}-{guid}`), conflitos com todos os outros modos e 8 PNGs
  gravados pelos passes normais do jogo em `docs/phases/30/captures/` (README com
  fixture/limitações). Execução Release isolada final: rc=0, `86 updates, 8 frames`,
  descarte limpo, log `/tmp/opencode/phase30-capture-run-2.log`. A primeira captura
  (`/tmp/opencode/phase30-captures-20261225-1`, log `-run-1`) revelou sobreposição do
  cabeçalho genérico com o resumo/linhas de peixes; o layout foi corrigido e a captura
  refeita em `/tmp/opencode/phase30-captures-20261225-2`. Conteúdo: HUD de espera no
  Grande Lago (`bass`), HUD de mordida no Lago Leste (`sunfish`), minijogo
  `bass`+tesouro 960×540, inventário 100% com 12 itens de pesca, Coleções→Peixes 100%,
  inventário UI 150%, Coleções→Peixes UI 75% e minijogo `goldenKoi`+tesouro em 480×270.
  A inspeção visual do agente verificou os ícones provisórios, HUDs e minijogos e o
  layout corrigido da coleção; **não substitui** a revisão estética do proprietário
  (`NOT VERIFIED`) nem prova input físico/áudio.

## 16. Cenários manuais não executados (§16)

Nenhum dos 20 passos do roteiro manual foi executado por humano/interação física:
1 equipar vara e achar ponto; 2 lançar com alcance; 3 aguardar mordida com feedback;
4 minijogo com três comportamentos; 5 capturar comum e difícil; 6 perder captura;
7 captura perfeita; 8 tesouro concluído/falhado; 9 lixo e alga; 10 equipar/remover
isca e boia; 11 ver tamanho/qualidade/recorde; 12 abrir coleção e conferir layout;
13 comprar equipamento na loja; 14 remessa D+1; 15 venda direta; 16 covo colocar/preparar/
processar/salvar/carregar/colher; 17 covo com inventário cheio; 18 troca de mapa/
cancelamento; 19 resize/escala/zoom; 20 conferir arte provisória exibida e a arte final
ainda pendente do proprietário. As 8 capturas runtime cobrem estados estáticos
(HUD, minijogo, inventário e coleção em escalas 100/150/75 e 480×270), mas não
exercitam os controles físicos nem o fluxo manual completo. O roteiro detalhado está
em `docs/phases/30/PHASE30_TEST_PLAN.md`.

## 17. Arte provisória original e pendência de arte final

- **Autorização e política:** sob D104/D105 e o pedido explícito do proprietário para
  criar as pixel arts necessárias e concluir o gate N, foi produzido o atlas
  **provisório original** `src/CCChaos.Game/Content/Sprites/Fishing/FishingIcons.png`:
  128×64 RGBA 8-bit, grade 8×4 de células 16×16 (32 frames), 30 ícones de pesca usados
  em 0–29 (varas, iscas, acessórios, covo, 12 peixes, 2 especiais, 3 lixos, 2 algas,
  2 tesouros), frames 30–31 reservados/transparentes, 224 cores opacas, alfa binário
  `{0,255}`, sem texto/blur/AA; SHA-256
  `8a7cd95426c1adb316906e479b104ef4a2b2c09152ea1f2432b9ffd3d0d9ef23`.
- **Proveniência e fonte:** `docs/phases/30/art/generate_fishing_icons.py`
  (Python/Pillow, matrizes ASCII 16×16 autorais e paleta própria), executado pelo
  agente no OpenCode sem modelo externo de imagem nem assets de terceiros; reexecução
  verificada byte-idêntica. Preview nearest-neighbor 8× em
  `docs/phases/30/art/FishingIcons_preview_8x.png` (SHA-256
  `83f4c0f9c83e664b227a90c9044176598b7b0b37ed32b8a3fa6cac57b9a4baa2`). Geradores
  históricos de `scripts/art/` não foram executados; `CCCHAOS_OWNER_ART_GENERATION`
  não foi usada; `Phase28Icons.png` e outras artes autorais existentes não foram
  alterados.
- **Integração e contrato:** `FishingIconAtlas` (Game) define célula 16×16, 8 colunas,
  4 linhas, 32 frames, 30 frames de item, 128×64 e `GetCell`/validações;
  `items.json`/`ItemCatalog` aceitam `iconTextureAsset` opcional por item (global
  legado `Sprites/Farming/Phase28Icons`), e os 30 itens de pesca usam
  `Sprites/Fishing/FishingIcons` + `iconFrame` 0–29 + `atlasFrame:-1`;
  `FarmingAssets` carrega/valida ambos e fornece `GetIconTexture`/`GetIconCell`;
  `ContentValidator` valida referência condicional e 128×64; `Content.mgcb` compila o
  PNG; `assets.json` registra `sprite.fishing.icons` com `state:"provisional"` e
  `consumer:"runtime"`; hotbar, inventário/coleção, remessa e HUD/minijogo consomem o
  atlas. A página de coleção foi ajustada para não sobrepor resumo/linhas ao cabeçalho.
- **Arte final (`BLOCKED_OWNER_ASSET`):** a arte provisória não substitui a arte final;
  sprites/ícones finais de peixes, lixo, algas, tesouros, varas, iscas, acessórios,
  covos, HUD/minijogo e UI continuam exclusivos do proprietário e pendentes.
- **Aceite formal (26/12/2026):** o proprietário declarou a Fase 30 aceita e autorizou
  a consolidação em commit local com a tag anotada `phase-30`. O atlas continua
  **provisório** (não final) e a arte final permanece exclusiva do proprietário; as 8
  capturas em `docs/phases/30/captures/` e a inspeção do agente seguem como evidência
  de runtime, não como validação estética do agente (`NOT VERIFIED`).

## 18. Limitações e itens NOT VERIFIED

- **Gate N (evidência técnica do agente) = NOT VERIFIED no fechamento original; fase
  aceita formalmente pelo proprietário em 26/12/2026 (tag `phase-30`):** atlas
  provisório original integrado e 8 capturas runtime reais em
  `docs/phases/30/captures/` inspecionadas pelo agente (ícones em hotbar/inventário/
  coleção, HUDs, minijogos com peixe/tesouro e layout de coleção corrigido). A arte
  provisória não é definitiva e a arte final continua exclusiva do proprietário
  (`BLOCKED_OWNER_ASSET`); o aceite formal do proprietário encerrou a fase.
- **Gate E = PARTIAL:** lógica, minijogo, captura e fuga estão cobertos por testes de
  domínio/ciclo, builds, validação, smoke e capturas estáticas de fixture; a interação
  física gráfica (lançamento pelo cursor, menu, foco, input físico, áudio, fluxo
  manual de 20 passos) não foi exercitada manualmente.
- `DemoScene`/`DemoGame` dependem de `GraphicsDevice`/MonoGame e não são instanciados
  nos testes unitários headless; o modo de captura exercita fixtures em Runtime, mas
  não substitui a validação manual de controles/transições.
- Gamepad ausente no repositório (N/A); execução nativa em Windows/Android não
  verificada.
- `ShippingCategoryCatalog` não tem categoria de peixe: pesca aparece em `other` no
  resumo noturno da Fase 29-B; `ShippingSummaryTests` mantém
  `IsKnown("fishing") == false`; a tela 29-B não foi reimplementada.
- Furada/escape/timeout do minijogo e tesouro descartado são determinísticos nos
  testes; não há validação humana de sensação/controle.
- `--frames` foi tentado duas vezes na máquina de referência; a primeira sofreu
  throttling e não foi usada como evidência de FPS.
- O modo `--phase30-capture` oculta diagnósticos/dicas e usa fixtures de relógio
  pausado; as capturas não provam input físico, áudio ou transições de gameplay.
- O lixo não é vendável (descartado), conforme `sellable:false` em `economy.json`.

## 19. Estado de Git

No fechamento técnico original nenhuma operação Git mutável havia sido executada. Em
26/12/2026, após o proprietário declarar a **Fase 30 aceita**, o conjunto foi
consolidado em **commit local** sobre `ecbfc60` e marcado com a **tag anotada
`phase-30`** (incluindo o atlas provisório, fonte/preview, capturas, correções de
comércio e documentação); sem push, reset ou clean. `git diff --check` ficou limpo; a
tag `phase-29` e o histórico anterior foram preservados. A arte de pesca continua
provisória e a arte final é exclusiva do proprietário.

## 20. Confirmação de limites

**A Fase 31 não foi iniciada.** Nenhum sistema de coleta silvestre, ecologia sazonal,
XP/níveis/profissões, culinária, fabricação, missões, amizade, tanques, museu,
festivais, regiões novas, peixes lendários ou desafios de endgame foi implementado.
Nenhuma arte final foi produzida (apenas o atlas provisório original autorizado); a
Engine não foi alterada na etapa de arte/captura; o fechamento de 26/12/2026 criou
apenas commit local e tag `phase-30`, sem push.

## Matriz de gates A–P

| Gate | Estado | Evidência |
|---|---|---|
| A — Auditoria | **PASS** | Estado inicial, docs, mapas, sistemas e baseline 1.747 registrados |
| B — Propriedade | **PASS** | Matriz KEEP/EXTEND/NEW Engine/Game; Engine sem referência ao Game |
| C — Locais e ambiente | **PASS** | Regiões por dados, água tiles 17..24, filtros e profundidade testados |
| D — Catálogo | **PASS** | 19 espécies, tesouros, loot de covo, validação de conteúdo 0/0 |
| E — Pesca ativa | **PARTIAL** | Lógica/minijogo/captura/fuga testados; interação gráfica física não exercitada manualmente |
| F — Diversidade | **PASS** | 5 perfis × 10 dificuldades, tamanho/qualidade/raridade separados, dados distintos por região/estação/horário/clima |
| G — Equipamento | **PASS** | 3 varas, 3 iscas, 2 acessórios, compra na loja, equipar/acoplar, testes de persistência/consumo |
| H — Armadilhas | **PASS** | Colocação validada, estados, processamento diário idempotente, coleta/remoção, round-trip |
| I — Coleção | **PASS** | Registros, contagem, recorde de tamanho/qualidade/local/método; persistência sem duplicação |
| J — Economia | **PASS** | Preços/categorias, compra/venda/remessa D+1, carteira/ledger reutilizados; ciclos 28/112 |
| K — Persistência | **PASS** | Save aditivo sem bump; round-trip e legado Fase 28/29 preservados |
| L — Engine | **PASS** | Infraestrutura genérica com testes Engine-only e call sites reais; Engine não referencia Game |
| M — Testes | **PASS** | 1.796/1.796 no fechamento da pesca; **1.825/1.825** no corte final com as correções de comércio (Debug e Release); builds 0/0; validate 0/0; captura Release rc=0 com 8 PNGs; RNG determinístico e ciclos longos |
| N — Visual | Evidência técnica do agente: **NOT VERIFIED**; aceite formal do proprietário em 26/12/2026 (tag `phase-30`); arte final **BLOCKED_OWNER_ASSET** | Atlas provisório original integrado, 8 capturas runtime reais inspecionadas pelo agente e layout da coleção corrigido; arte provisória aceita no corte da fase, arte final exclusiva do proprietário |
| O — Documentação | **PASS** | `PROGRESS.md`, `ARCHITECTURE.md`, `GAME_DEVELOPMENT_GUIDE.md`, `DECISIONS.md` (D103/D104/D105), `ART_PRODUCTION.md`, `ART_DIRECTION.md`, `README.md`, roadmap, relatório, plano de testes e capturas |
| P — Limites | **PASS** | Nenhum sistema 31+; nenhuma operação Git mutável; apenas arte provisória original autorizada; sem save pessoal; Fase 31 não iniciada |

**Resultado global:** **Fase 30 aceita formalmente pelo proprietário em 26/12/2026**
(commit local consolidado e tag anotada `phase-30`, sem push). As evidências técnicas do
agente permanecem registradas com Gate E `PARTIAL` e Gate N/visual `NOT VERIFIED`
quanto à validação manual/estética do agente; a arte provisória não é arte final. A
Fase 31 não foi iniciada.
