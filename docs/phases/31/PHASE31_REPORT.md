# Relatório da Fase 31 — Coleta Silvestre e Ecologia Sazonal

**Data:** 27/12/2026 (relatório técnico original); aceite formal em 27/12/2026
**Branch / HEAD:** `main` / `33dcbb5` (Fase 30, tag anotada `phase-30`) na abertura;
alterações da Fase 31 consolidadas em commit local e marcadas com a tag anotada
`phase-31` em 27/12/2026, sem push
**SDK:** .NET 10.0.403
**Status final honesto:** **ACCEPTED** — implementação, verificação técnica, arte
provisória original autorizada, mapa ecológico jogável, acesso sul por contato com fade
out/fade in, capturas reais, testes Debug/Release, `--validate-content`, smoke e
documentação concluídos; o proprietário declarou a **Fase 31 aceita** em 27/12/2026 e
autorizou o commit local com a tag `phase-31` (ver §13). O pedido adicional de
27/12/2026 — acesso ao Bosque Ecológico indo até a parte inferior do mapa da Fazenda,
com transição automática por contato e fade out/fade in como ao usar uma porta — foi
atendido e verificado tecnicamente. As seções técnicas preservam a evidência histórica
anterior ao aceite (revisão visual/estética/manual do agente e percurso físico manual
`OWNER_VISUAL_REVIEW = NOT VERIFIED`; Gate O `PARTIAL`; arte provisória `provisional`,
não final; arte final exclusiva do proprietário). Fases 32+ não iniciadas.

## 1. Estado inicial do repositório e dependências

- **Git:** branch `main`, HEAD `33dcbb5` (`phase-30`), árvore limpa, `main` 3 commits à
  frente de `origin/main`; arquivo `FASE 31 da CCChaosEngine.md` não rastreado,
  preservado intacto e fora do commit. Nenhuma operação Git mutável foi executada
  durante a implementação; em 27/12/2026, após o aceite formal do proprietário, foram
  executados apenas o commit local de consolidação e a criação da tag anotada
  `phase-31`, sem push (ver §13).
- **Dependências:** Fase 30 reconhecida como concluída/aceita em 26/12/2026 (tag
  `phase-30`); Fases 28, 29 e 29-B aceitas anteriormente e auditadas quanto à
  compatibilidade (itens, economia, remessa, agricultura, árvores frutíferas, estufa,
  save e transição diária). Nenhum bloqueio técnico real.
- **Baseline antes de editar:** build Debug/Release 0 warnings/0 erros; **1.825/1.825**
  testes em Debug e Release; `--validate-content` 0/0; SDK exato do `global.json`
  (10.0.403) em `~/.local/share/ccchaos/dotnet`; sem pacotes novos, sem troca de SDK,
  sem mudança de target/plataforma.
- **Escopo autorizado:** Fase 31 apenas; Fases 32–51 (minas, XP/profissões, culinária,
  crafting/máquinas, missões, amizade, construção, animais, museu, festivais, novas
  regiões de campanha etc.) fora do escopo, com apenas metadados/contratos onde o
  prompt exige (ex.: `futureTapperProducts`).

## 2. Arquivos alterados e justificativa

**Novos — Engine:** nenhum arquivo novo; `src/CCChaos.Engine/Maps/TileGridQuery.cs`
estendido (ver §3/§10).

**Novos — Game (domínio e dados):**
`src/CCChaos.Game/Content/Data/foraging.json` (catálogo versionado v1),
`src/CCChaos.Game/Gameplay/Foraging/ForagingCatalog.cs`,
`ForagingContentValidator.cs`, `ForagingSession.cs`, `ForagingSaveData.cs`,
`ForagingTransaction.cs`, `ForagingIconAtlas.cs`.

**Novos — Game (mapa, arte, captura):**
`src/CCChaos.Game/Content/Maps/EcologyGrove.tmj`,
`Content/Sprites/Foraging/ForagingIcons.png`, `ForagingSprites.png`,
`Content/Tilesheets/EcologyTerrain.png` e `EcologyTerrainSeason1..3.png`,
`Gameplay/DemoGame.Phase31Capture.cs`.

**Novos — conteúdo/evidências/documentação:**
`docs/phases/31/build_ecology_map.py`, `docs/phases/31/art/generate_foraging_art.py`,
`docs/phases/31/art/art_manifest_provisional.json` e previews 4×/6×;
`docs/phases/31/captures/README.md` + 12 PNGs;
`docs/phases/31/ECOLOGY_GROVE_MAP.md`;
`docs/phases/31/PHASE31_TEST_PLAN.md`; este relatório.

**Novos — testes:** `tests/CCChaos.Engine.Contracts.Tests/TileGridQueryReachabilityTests.cs`;
`tests/CCChaos.Engine.Tests/ForagingTestData.cs`, `ForagingContentTests.cs`,
`ForagingSpawnTests.cs`, `ForagingTreeTests.cs`, `ForagingEventTests.cs`,
`ForagingEconomyTests.cs`, `ForagingPersistenceTests.cs`, `ForagingInventoryTests.cs`,
`ForagingCycleTests.cs`, `ForagingMapTests.cs`, `ForagingBalanceTests.cs`.

**Modificados — Engine:** `Maps/TileGridQuery.cs` (`GridReachability`, `Reachable`,
`SelectCandidates`).

**Modificados — Game:** `Content/Content.mgcb`, `Content/Data/items.json` (90 itens:
19 `forage` + `sap` com ícones provisórios frames 0–19), `economy.json` (90 itens,
`categorySellPercents.forage: 100`), `commerce.json` (`farm.store`/`farm.buyer`
aceitam `"forage"`), `settings.json` (mapa/cena `ecologyGrove`),
`Content/Localization/title-text.json` (pt/en), `Content/Manifests/assets.json`
(6 assets `provisional`), `Content/Maps/Farm.tmj` (trilha sul em `x=60..61`,
`y=59..74`; transição de contato `toEcologyGrove` em (60,74) 2×1 com
`requiresInteraction: false`; retorno `fromEcologyGrove` em (60,72); placa
`sign.ecologyTrail` em (59,73) com obstáculo sólido; portal/placa antigos do leste
removidos), `ContentValidation/ContentValidator.cs` (valida
`foraging.json`, itens, tabelas e atlas), `DemoGame.cs` (carga/validação, sessão,
save, transição diária, captura, fade de área `_areaFade` reutilizando o
`ScreenFade` da Engine), `Gameplay/Calendar/DayTransitionRunner.cs`
(forragem no candidato atômico), `Gameplay/DemoScene.cs` (coleta, plantio, corte,
colisão de árvores, desenho, HUD/feedback, helpers de captura),
`Gameplay/Economy/EconomyPricing.cs`, `ShippingCategoryCatalog.cs` (`sap` →
Materiais; `Forage` → Outros no resumo 29-B), `Gameplay/Farming/FarmingAssets.cs`,
`ItemCatalog.cs` (`ItemCategory.Forage`, validação de ícone/atlas),
`Persistence/DemoSaveData.cs` (`ForagingSaveData` aditivo opcional),
`Presentation/UI/PlayerMenu/PlayerMenu.View.cs` (categoria Coleta, tooltip),
`PlayerMenuMap.cs`, `Presentation/UI/Title/DemoGame.Title.cs` (reset de
`_pendingAreaTransition`/`_areaFade` no descarte de sessão),
`Presentation/UI/Title/TitleText.cs`, `Program.cs` (`--phase31-capture`, help,
conflitos, storage temporário isolado), `Presentation/UI/DeveloperTools/DemoGame.DeveloperTools.cs`
(painel bloqueado durante fade de área), `World/MapAssets.cs` (metadados
`forageZone`/`forageBush`/`forageTree`).

**Modificados — testes legados:** `ContentStructureTests.cs`,
`ContentValidatorTests.cs`, `DayTransitionTestWorld.cs`, `EconomyPricingTests.cs`,
`FarmMapTests.cs`, `FarmingContentTests.cs`, `TransitionInteractionTests.cs`
(contagens/fixtures e acesso sul ajustados sem enfraquecer contratos).

**Modificados — documentação:** `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
`docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/DECISIONS.md`,
`docs/ART_PRODUCTION.md`, `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`,
`README.md`, `.omo/state.md`.

## 3. Matriz KEEP / EXTEND / NEW

| Capacidade | Decisão | Destino | Justificativa e evidência |
|---|---|---|---|
| RNG determinístico e streams | **KEEP** | Engine | `DeterministicRandom` já oferecia `Derive`/`DeriveSeed`/`NextInt`/`NextDouble`/`NextBool` (Fase 30). A forragem deriva streams estáveis por sistema/mapa/dia/fonte (`ForagingSession.StableHash` + `DeriveSeed`), sem `System.Random` e sem estender API. |
| Transações de contêiner | **KEEP** | Engine | `ContainerTransaction` + `ItemContainer` já garantem atomicidade/revisão; `ForagingTransaction` apenas orquestra staging + `ItemCatalogContainerPolicy` + `Inventory.PublishMenuEdit`. |
| Consulta espacial / seleção de candidatos | **EXTEND** | Engine | `TileGridQuery` já tinha `Analyze`/`CanPlace`. Faltava responder “quais células são alcançáveis a partir de origens” e “selecionar candidatos determinísticos respeitando distância/exclusão/limite”. Adicionados `GridReachability`, `Reachable` e `SelectCandidates` (ver §10). |
| Metadados semânticos de tiles/mapas | **EXTEND** | Game | `MapAssets`/`TerrainSemantics` são a camada de conteúdo do Game; estendidos com leitura estrita de `forageZone`/`forageBush`/`forageTree` e validação de sobreposição/limites. Nenhum valor de tag foi para a Engine. |
| Ciclo temporal/transição diária | **EXTEND** | Game | `SimulationClock` e `DayTransitionRunner` já eram o ponto canônico; o runner agora clona a forragem e chama `AdvanceDay` no candidato antes de gravar/publicar (`Foraging` em `DayTransitionContext`/`Prepared`). Nenhum segundo relógio. |
| Persistência | **EXTEND** | Game | `DemoSaveData`/`JsonSaveStore` reutilizados; `ForagingSaveData` é campo aditivo opcional (null explícito rejeitado), com `ValidateStructure` e defaults seguros para saves 28–30. |
| Catálogo, pools, calendário e regras ecológicas | **NEW** | Game | `ForagingCatalog`/`ForagingSession`/`ForagingContentValidator` + `foraging.json`: política específica do jogo, nunca na Engine. |
| Arte/atlas e renderização | **KEEP** (mecanismo) + **NEW** (conteúdo) | Engine/Game | `SpriteBatch`/`Camera2D`/renderer e pipeline MGCB existentes; novos atlas e tilesets no Game com `ForagingIconAtlas`/`ForagingSpriteAtlas`, `FarmingAssets` e `MapAssets.SeasonalAsset`. |
| UI/input | **KEEP** | Game | `UseTool`/`CheckAction` existentes via `TargetResolver`/`ResolveToolImpact`/`TryCheckAction`; sem botão novo. Menu reutilizado com categoria `Forage`. |
| Fade de transição de área | **KEEP** | Engine/Game | `CCChaos.Engine.Rendering.ScreenFade` (420 ms saída / 320 ms entrada, `ReadyToTransition` único) já atendia; `DemoGame` adiciona `_areaFade` separado de `_dayFade` e publica a cena no preto, sem nova API de Engine. |
| Economia/remessa | **EXTEND** | Game | `ItemCategory.Forage` + preços no `economy.json`; carteira/ledger/venda/remessa reutilizam serviços existentes; `ShippingCategoryCatalog` mapeia `sap` → Materiais e `Forage` → Outros. |
| Árvores frutíferas (Fase 28) | **KEEP** | Game | Sistema `FruitTreeCollection` intacto; árvores silvestres são entidades separadas em `ForagingSession` e não tocam o pomar/estufa. |

## 4. Decisões Engine/Game

- **Engine:** nenhum conceito de coleta, espécie, estação, pool, musgo ou evento foi
  adicionado. A única extensão é genérica de grade e permanece compatível: `Analyze`,
  `CanPlace` e assinaturas existentes preservadas; os novos métodos são estáticos e
  puros, sem tipos do Game nem referência a `CCChaos.Game`.
- **Game:** toda a ecologia — catálogo, pools, orçamento, ciclo de vida, arbustos,
  árvores silvestres, musgo, evento `amberBloom`, economia, save e UI — vive em
  `Gameplay/Foraging` e dados. O namespace `CCChaos.Game.Foraging` está isolado de
  `ResourceSession`, `FruitTreeCollection` e pesca.
- **Runtime:** `DemoGame` carrega e valida o catálogo na inicialização (falha explícita
  com a primeira mensagem de erro), cria `ForagingSession` por seed do mundo e dia
  atual, injeta na cena, persiste no save e prepara o candidato na transição diária.
  `CollectForageAt` unifica coleta real (`TryCheckAction`) e a rota de captura.
- **Evento:** original (`amberBloom` — “Florescimento Âmbar”), distinto de Green Rain,
  com calendário/condições próprios e determinísticos; aplica bônus de musgo
  reversível no fim; nunca destrói árvores.
- **Acesso sul e fade de área (pedido adicional de 27/12/2026):** a `Farm.tmj` ganhou
  uma trilha de terra ao sul (`x=60..61`, `y=59..74`) que continua o caminho vertical
  existente até a borda inferior; o gatilho `toEcologyGrove` em (60,74) 2×1 tem
  `requiresInteraction: false` e é acionado por interseção do jogador no
  `DemoScene.Update` (como portais automáticos), enquanto a placa `sign.ecologyTrail`
  em (59,73) fica sólida ao lado e o antigo portal/placa do leste foi removido. O
  retorno do Bosque continua pelo portal interativo `toFarm` (3,36) e surge em
  `fromEcologyGrove` (60,72), acima do gatilho. `DemoGame` reutiliza o `ScreenFade`
  existente da Engine em `_areaFade` (sem nova API de Engine): `RequestAreaTransition`
  valida o destino/estufa antes de iniciar, o fade bloqueia gameplay/relógio/menu/
  painel de desenvolvimento, a cena só é publicada no instante preto (com supressão
  de input até todas as ações serem soltas) e o fade-in revela a nova cena; `_dayFade`
  permanece separado e transições não se sobrepõem.
- **Integrações futuras:** apenas metadados (`usageTags`/`futureTags` em itens,
  `futureTapperProducts` em árvores) sem item, máquina, receita, XP, missão, museu ou
  região de campanha.

## 5. Conteúdo implementado e tabelas de spawn

### Itens (19 `forage` + `sap` em `produce`)

Flores/plantas/cogumelos/frutas: `dawnClover` (18g), `meadowViolet` (22g),
`amberMorel` (55g), `sunPeach` (45g), `fireCaps` (65g), `duneLily` (30g),
`russetPear` (52g), `goldenFern` (40g), `tideGlass` (75g), `winterRoot` (35g),
`snowTrumpet` (95g), `galeBloom` (150g, raro de evento); frutas de arbusto
`springberry` (26g), `autumnberry` (28g), `winterberry` (32g); sementes silvestres
`sunwillowSeed` (12g), `ironoakSeed` (14g), `mistpineSeed` (16g); `treeMoss` (20g) e
`sap` (8g, categoria `produce` legada para seiva, quadro 19 do atlas). Todos
vendáveis/não compráveis, `maxStack` 99, categoria de econometria `forage` (100%);
`farm.store`/`farm.buyer` aceitam `forage`; nenhum item é comprado por padrão.

### Mapa `ecologyGrove` (`foraging.json` v1)

`dailyBudget: 6`, `weeklyBudget: 24`, `maxActive: 24`, `minimumSpacing: 2`,
`expiresAfterDays: 3`, `spawnMinimumDistanceFromPlayer: 3`,
`seedSalt: "ecology-grove-v1"`, `unlockFlag: null`.

Acesso pela `Farm`: trilha sul em `x=60..61`, `y=59..74` (mesmo padrão de tiles do
caminho vertical existente) até o gatilho de contato `toEcologyGrove` em (60,74)
2×1 (`requiresInteraction: false`); a cena só troca no preto do fade e o jogador
surge em `fromFarm` (7,37). O retorno é o portal interativo `toFarm` em (3,36) do
Bosque (`CheckAction`), que devolve o jogador a `fromEcologyGrove` (60,72) na
Fazenda, uma linha acima do gatilho.

| Pool | Zona | Fonte | Terrenos | Estações | Peso | Custo | Entradas (item, peso, qtd) |
|---|---|---|---|---|---:|---:|---|
| `clearing_spring` | clearing | ground | grass, meadow | 0 | 10 | 1 | dawnClover 50 1–2; meadowViolet 30 1; sunPeach 4 1 |
| `clearing_summer` | clearing | ground | grass, meadow | 1 | 10 | 1 | dawnClover 30 1; meadowViolet 25 1; sunPeach 22 1 |
| `clearing_autumn` | clearing | ground | grass, meadow | 2 | 10 | 1 | goldenFern 45 1; russetPear 18 1; meadowViolet 10 1 |
| `clearing_winter` | clearing | ground | grass, meadow | 3 | 10 | 1 | winterRoot 50 1; snowTrumpet 8 1; goldenFern 6 1 |
| `grove_floor` | grove | ground | forestFloor, grass | 0–3 | 10 | 1 | sunPeach 14 (verão/outono); russetPear 26 (outono); goldenFern 18 (outono/inverno); dawnClover 12 (primavera); winterRoot 12 (inverno) |
| `shaded_damp` | shaded | ground | wetGround, forestFloor | 0–3 | 9 | 1 | amberMorel 30 (prim/out/inv); fireCaps 24 (ver/out); snowTrumpet 7 (inv); winterRoot 18 (inv) |
| `coast_dry` | coast | coast | sand | 0–3 | 8 | 1 | tideGlass 9 (todo o ano); duneLily 40 (prim/ver); goldenFern 8 (outono) |
| `coast_rain` | coast | coast | sand | 0–3 | 6 | 1 | tideGlass 45 (somente Rain/Storm) |
| `event_bloom` | event | ground | eventMoss, grass | 0–3 | 12 | 2 | galeBloom 50 (EventOnly); amberMorel 12 (EventOnly) |

### Arbustos persistentes

| Espécie | Item / qtd | Janela sazonal |
|---|---|---|
| `springBush` “Arbusto de Frutas Primas” | `springberry` ×2 | primavera, dias 5–18 |
| `autumnBush` “Arbusto de Frutas Outonais” | `autumnberry` ×2 | outono, dias 1–14 |
| `winterBush` “Arbusto de Frutas Gélidas” | `winterberry` ×1 | inverno, dias 10–20 |

Colheita idempotente com cooldown diário (`LastHarvestDay`), preservada no save;
colher fora da janela ou já colhido retorna indisponível; inventário cheio preserva a
fonte.

### Árvores silvestres

| Espécie | Semente | Drops (madeira/seiva/seiva qtd) | Golpes | Dias por estágio (0→4) | Semente % | Terrenos / zonas | Musgo |
|---|---|---|---:|---|---:|---|---|
| `sunwillow` “Salgueiro-Solar” | `sunwillowSeed` | wood ×6, sap ×2 | 4 | [2,2,3,3] | 55 | grass, meadow, forestFloor, soil / grove, planting, clearing | estações 0,1,2; 20%/dia; +15% chuva; +10% evento; máx. 3 |
| `ironoak` “Carvalho-Ferro” | `ironoakSeed` | wood ×8, sap ×2 | 5 | [3,3,4,4] | 45 | grass, forestFloor, soil / grove, planting, clearing | estações 0,1,2,3; 15%/dia; +10% chuva; +10% evento; máx. 3 |
| `mistpine` “Pinho-Névoa” | `mistpineSeed` | wood ×5, sap ×1 | 3 | [2,2,2,3] | 35 | forestFloor, wetGround, soil / grove, shaded, planting | estações 2,3,0; 18%/dia; +12% chuva; +15% evento; máx. 3 |

Estágios 0–4 (4 = madura; bloqueio de crescimento no inverno; competição 3×3 e
obstáculos; sementes/madeira/seiva/musgo com transação atômica; árvores autoradas
persistidas por `EntityId` e não recriadas após corte; `futureTapperProducts` apenas
metadados: `sunwillowSyrup`, `ironoakResin`, `mistpineTurpentine`, sem item/máquina).

### Evento ecológico `amberBloom` — “Florescimento Âmbar”

Estações 0–2 (nunca inverno); janela de início dias 8–20 com chance 60% por dia
derivada por seed; duração 3 dias; bônus de musgo +25% (reversível ao acabar);
substitui disponibilidade com pool `event_bloom` (itens `EventOnly`, peso alto, custo
2); ao terminar remove apenas fontes `EventOnly`/do evento sem destruir árvores;
persistido com `StartDay`/`EndDay` e idempotente no reload.

## 6. Parâmetros de ecologia e justificativa

- **Orçamento:** 6/dia e 24/semana (semana = `day/7`) com máximo ativo 24 e
  expiração em 3 dias. Calibrado para o mapa 60×42 (7 zonas, ~170 tiles elegíveis
  aproximadamente): rende ~101–112 itens coletados/ano/estação na simulação, ~3,6–4,0
  itens/dia, sem empilhar recursos se o jogador ignorar a região (limite 24 e 96
  expirados em 28 dias ignorados).
- **Distribuição:** pools com peso 6–12 e entradas com pesos 4–50; raros ficam em
  janelas de estação/clima/evento (`sunPeach` 4–22, `snowTrumpet` 7–8, `tideGlass` 45
  na chuva, `galeBloom` 50 no evento) para que o jogador aprenda padrões por
  observação sem probabilidades impossíveis.
- **Proteção:** distância mínima 3 do jogador no spawn, espaçamento mínimo 2 entre
  itens ativos, elegibilidade por zona/terreno/alcançabilidade e callback de ocupação
  (colisão/objetos/construções/trees); coleta nunca devolve orçamento.
- **Economia relativa:** valor médio observado ~207 g/dia (agricultura ~175 g/dia,
  pesca ~260 g/dia no teste), dentro do limite `< 2× agricultura + 2× pesca`; a coleta
  complementa, não substitui, agricultura/pesca.
- **Perfis de mapa:** o mesmo modelo escala por orçamento/dimensões (teste
  pequeno=28 vs grande=114 itens/28 dias, >=2×).
- **Arbustos:** 3 espécies em janelas curtas (67 colheitas/ano na simulação) para
  recompensar presença sazonal sem renda diária garantida.
- **Musgo:** chance diária 15–20% + bônus de chuva/evento, máximo 3 níveis, colhido
  sem derrubar a árvore e sem drop duplicado de madeira; 143 unidades/ano na simulação.
- **Evento:** 6 dias de evento no ano (duas janelas de 3 dias em média), raro mas
  observável, com bônus de musgo reversível.
- Métricas completas em [`PHASE31_TEST_PLAN.md`](PHASE31_TEST_PLAN.md) §4; a
  calibração é técnica/determinística e não substitui a percepção de diversão do
  proprietário.

## 7. RNG e determinismo

- Somente `DeterministicRandom` (Engine), com streams derivados de seed do mundo,
  dia, mapa (`seedSalt`), sistema e identificador estável via hash estável
  `ForagingSession.StableHash` + `DeriveSeed` — nunca `System.Random`, `Guid` ou
  relógio de parede.
- Iteração sempre por chaves/ids ordenados (`OrderBy(StringComparer.Ordinal)`) e
  listas determinísticas; a ordem de visita dos mapas não altera o resultado
  (`AdvanceDayIsDeterministicAndIndependentOfVisitOrder`).
- `AdvanceDay(newDay, weather, seedOverride?, occupied)` é idempotente por
  `LastProcessedDay`: reprocessar o mesmo dia/save não gera segunda rodada
  (`ForagingSourcesRoundTripThroughStrictDemoSaveStore`,
  `DayTransitionRunnerAdvancesForagingOnlyInPreparedCandidateAndPersistsIt`,
  `ForagingCycleTests` com checkpoints 28/56/84/112).
- A transição diária executa no candidato clonado e grava/publica apenas após sucesso
  (`DayTransitionRunner`), preservando atomicidade com farming/economia/NPCs/clima.
- Mesma seed/estado → mesmo conjunto; seeds distintas → resultados distintos nos
  testes (31 vs 77, entre outras buscas de fixture).

## 8. Persistência e migração

- `ForagingSaveData` (v1) é campo aditivo opcional em `DemoSaveData`:
  `LastProcessedDay`, `Budgets` (mapId, semana, gasto), `Active` (id, mapa, tile,
  item, quantidade, origem, dia de spawn, dia de expiração, estado, eventOnly),
  `Bushes` (`EntityId`, mapa, `LastHarvestDay`), `Trees` (`EntityId`, mapa, espécie,
  tile, estágio, plano de crescimento, plantada/autorada, musgo, último dia),
  `ActiveEvent` (`EventId`, `StartDay`, `EndDay`).
- `DemoSaveData.Validate` chama `Foraging?.ValidateStructure()`; `null` explícito é
  rejeitado (`ForagingPersistenceTests.LegacySaveWithoutForagingAndExplicitNullHandling`);
  saves anteriores à Fase 31 (Fases 28–30) carregam com `Foraging = null` e defaults
  seguros, sem perda de árvores frutíferas, estufa, inventário, economia, cultivos ou
  pesca. `CurrentContentRevision` permanece `phase29-2`; o mapa declara
  `contentRevision: phase31-1`.
- `ForagingSession.Restore` recria arbustos autorados mesclando `LastHarvestDay`
  salvo; árvores autoradas **não** são recriadas se ausentes do save (árvores
  derrubadas permanecem removidas) e não duplicam as existentes.
- Estado do evento persiste e retoma a contagem até `EndDay`, sem reaparecer como
  outro evento no mesmo dia; fim remove apenas fontes do evento.
- Round-trip validado pelo `JsonSaveStore` real com fixtures estritas; nenhum save
  pessoal foi lido ou escrito; testes usam diretórios temporários isolados.

## 9. Resultados completos de testes Debug/Release

| Verificação | Resultado | Log |
|---|---|---|
| `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | exit 0, **0 warnings / 0 erros** | `/tmp/opencode/phase31-build-debug-south.log` (após acesso sul/fade; build Debug reexecutado antes da suíte Debug) |
| `dotnet test --solution CCChaos.sln -c Debug --no-build` | exit 0, **1.895 total / 1.895 aprovados / 0 falhas / 0 skipped** | `/tmp/opencode/phase31-test-debug-south.log` |
| `dotnet build CCChaos.sln -c Release --no-restore -m:1` | exit 0, **0 warnings / 0 erros** | `/tmp/opencode/phase31-build-release-south.log` |
| `dotnet test --solution CCChaos.sln -c Release --no-build` | exit 0, **1.895 total / 1.895 aprovados / 0 falhas / 0 skipped** | `/tmp/opencode/phase31-test-release-south.log` |
| `--validate-content src/CCChaos.Game` (Release) | exit 0, **0 erros, 0 avisos** | `/tmp/opencode/phase31-validate-content-south.log` |
| Smoke Release isolado `--frames 180` | exit 0, `214 updates, 180 frames` na revalidação após acesso sul/fade (contagem de updates varia entre execuções; execuções anteriores `250`/`189`), descarte 0/0/0, ~59,5 FPS | `/tmp/opencode/phase31-smoke-south.log` |
| Captura Release `--phase31-capture` | exit 0, `227 updates, 12 frames` na revalidação após acesso sul/fade (execuções anteriores `243`/`226`/`244`), 12 PNGs byte-idênticos aos de `docs/phases/31/captures/` (`cmp`) | `/tmp/opencode/phase31-capture-south.log` |
| `ForagingBalanceTests` (Release, live output) | 2/2 aprovados, métricas §6 (não alteradas pelo acesso sul/fade) | `/tmp/opencode/phase31-balance.log` (execução anterior; código de balanceamento inalterado) |

- **Acréscimo de testes:** 1.825 → 1.895 (+70): 66 casos Game da Fase 31
  (`Foraging*Tests`, incluindo o novo teste de acesso sul em `ForagingMapTests`) + 3
  casos Engine-only de `TileGridQuery` + 1 caso novo em `TransitionInteractionTests`
  (gatilho sul sem `CheckAction`). A suíte completa foi executada em Debug e Release
  após o acesso sul/fade; `ForagingMapTests`/`ForagingContentTests`/`FarmMapTests`/
  `ContentStructureTests`/`TransitionInteractionTests` também passaram em subconjunto
  dedicado (58/58) antes da suíte completa.
- Os logs antigos em `/tmp/opencode` podem ser limpos pelo sistema; a verificação
  final foi reexecutada em 27/12/2026 após o pedido adicional de acesso sul + fade e
  os comandos completos estão em [`PHASE31_TEST_PLAN.md`](PHASE31_TEST_PLAN.md) §2.
- Cobertura e nomes de todos os casos em [`PHASE31_TEST_PLAN.md`](PHASE31_TEST_PLAN.md)
  §3; mapa em [`ECOLOGY_GROVE_MAP.md`](ECOLOGY_GROVE_MAP.md).

## 10. Evidências de uso real da Engine pela Game

Extensão `TileGridQuery` (Engine, `CCChaos.Engine.Maps`):

- **Problema concreto:** a forragem precisa (a) limitar spawn a células realmente
  alcançáveis pelo jogador (evitando ilhas/bolsões inacessíveis) e (b) selecionar
  candidatos deterministicamente respeitando exclusão, distância mínima e limite
  máximo, sem duplicar na Game um validador de grade.
- **API examinada:** `TileGridAnalysis` (`Analyze`, regiões/profundidade),
  `CanPlace`. Não atendiam a busca em largura a partir de origens nem ordenação por
  distância com exclusão/limite.
- **API adicionada:**
  - `GridReachability` + `TileGridQuery.Reachable(width, height, origins, isBlocked)`:
    BFS 4-vizinhos determinístico (ordem fixa cima/baixo/esquerda/direita), ignora
    origens fora dos limites/bloqueadas, retorna `IsReachable(x,y)` e `Cells`.
  - `TileGridQuery.SelectCandidates(candidates, width, height, origin, minimumDistance,
    excluded?, maxCount?)`: filtra limites/distância/exclusões, ordena por distância
    quadrada e depois coordenada (determinístico), aplica limite inclusivo; `maxCount=0`
    retorna vazio.
- **Contrato/invariantes:** funções puras, sem estado global, sem conceitos de
  coleta/espécie/estação/bioma; respeitam `width`/`height` com limites exclusivos;
  nenhuma mudança de comportamento em `Analyze`/`CanPlace`; sem dependência de
  `CCChaos.Game`.
- **Testes Engine-only:** `tests/CCChaos.Engine.Contracts.Tests/TileGridQueryReachabilityTests.cs`
  (3 casos: barreiras/origens inválidas; determinismo/distância/exclusão/limite; limite
  máximo e `maxCount=0`) — 3/3 aprovados em Debug/Release junto à suíte completa.
- **Call site real no Game:** `ForagingSession` usa `TileGridQuery.Reachable`/
  `SelectCandidates` na seleção de células candidatas e alcançabilidade do spawn
  (além de `CanPlace`/`MapAssets` na validação de plantio); coberto por
  `ForagingSpawnTests`, `ForagingTreeTests`, `ForagingMapTests`,
  `ForagingBalanceTests`.

Outras capacidades da Engine examinadas e mantidas **KEEP** por já atenderem:
`DeterministicRandom` (derivação/restauração), `ContainerTransaction`/`ItemContainer`
(entrega atômica), `SimulationClock`/`Scheduler` (tempo canônico), `JsonSaveStore`/
`ContainerTransaction` de save, `TileMapRenderer`/`Camera2D`/`SpriteBatch` e input
existente. Nenhuma capacidade genérica necessária ficou ausente da Engine; a Game
não contém validador de spawn paralelo.

## 11. Validação visual e lacunas de assets

- **Arte original provisória** gerada por `docs/phases/31/art/generate_foraging_art.py`
  (Python/Pillow, matrizes ASCII autorais, paleta própria, RGBA com alfa binário
  `{0,255}`, sem AA/blur, sem copiar/traçar Stardew Valley; nenhuma arte autoral
  preexistente foi editada; geradores históricos bloqueados de `scripts/art/` não
  foram executados):
  - `Sprites/Foraging/ForagingIcons.png` — 128×64 (8×4×16), 20 frames (0–19),
    SHA-256 `2637c82e25e7ec8b75f6681a8c20d967a2cda6ce67192b0aa4b576a2a340b050`.
  - `Sprites/Foraging/ForagingSprites.png` — 256×128 (8×4×32), SHA-256
    `69311e8e08bb4b7c8a041d7a435964b73b8db51a782c8ddd0f75c560bd655eec`.
  - `Tilesheets/EcologyTerrain.png` — 128×128, SHA-256
    `b691571aefcb4e387b6c71c9608e051ef2b2e7b13c2694ef882812a4ee0ccb86`;
    `EcologyTerrainSeason1.png` `669a7a633fe178784ac1c3fcb827de393c8eae19886cf3d213db8ff522c227af`;
    `Season2.png` `67b407bafa0c6adec86bcd5c7a5d69c9c9afeb4eebb8519f7b1e12960a51fcc7`;
    `Season3.png` `f6ae6bba4a631b95a3f893b8e17763183695757d1cc0ddb2a8b1abdc3acb9b16`.
  - Fonte, manifesto `art_manifest_provisional.json` (`state: "provisional"`) e
    previews nearest-neighbor 4×/6× em `docs/phases/31/art/`; `Content.mgcb` e
    `assets.json` registram `provisional`; `ContentValidator` valida dimensões e
    referências.
- **Capturas reais (Release isolado, 12 PNGs, idênticos em Debug):**
  `01-primavera-clareira` (`5c4518…5471`), `02-primavera-bosque-musgo`
  (`c8e8fe…2c78`), `03-verao-clareira` (`c58da2…b947`),
  `04-outono-sombra-cogumelos` (`764d34…b3b`), `05-inverno-arbustos` (`a0f14e…0b3e`),
  `06-costa-chuva` (`c2fa6b…aaf5`), `07-evento-florescimento-ambar` (`f49b09…8c0`),
  `08-plantio-silvestre` (`340881…b62e`), `09-inventario-cheio-fonte-preservada`
  (`5116f2…5c48`), `10-fonte-indisponivel-arbusto` (`cab9e6…eaf3`),
  `11-inventario-coletaveis` (`d89d1e…e896`), `12-clareira-nativa-480x270`
  (`05f8d7…e187`). Pacote, fixtures, hashes completos e limitações em
  [`captures/README.md`](captures/README.md).
- **Mapa:** `EcologyGrove.tmj` carrega e renderiza na build real via `--phase31-capture`
  e no smoke; sete zonas, tiles sazonais distintos, água/ilha, obstáculos, placa,
  arbustos, 8 árvores autoradas e portal interativo de retorno (`toFarm`) com a
  Fazenda. O **acesso sul** foi acrescentado à `Farm.tmj` pelo gerador idempotente
  (`docs/phases/31/build_ecology_map.py`): trilha de terra em `x=60..61`, `y=59..74`,
  gatilho de contato `toEcologyGrove` em (60,74) 2×1 (`requiresInteraction: false`),
  spawn `fromEcologyGrove` em (60,72), placa em (59,73) e remoção do portal/placa
  antigos do leste; o fluxo de fade de área (`_areaFade`/`ScreenFade`) foi integrado
  ao `DemoGame` para todas as trocas de área (portas, portais e contato sul). A
  documentação/legenda está em [`ECOLOGY_GROVE_MAP.md`](ECOLOGY_GROVE_MAP.md).
- **Lacuna honesta:** a inspeção visual foi feita pelo agente sobre as 12 capturas
  reais (itens alinhados, árvores/musgo/arbustos/evento/chuva/neve distinguíveis,
  feedbacks reais de inventário cheio, arbusto indisponível e coleta de evento). As
  12 capturas foram regeradas após o acesso sul/fade e permaneceram byte-idênticas
  (o modo de captura não percorre a trilha sul nem o fade). **Não houve** execução
  manual com input físico percorrendo a trilha sul, observando o fade out/fade in ou
  percorrendo todas as zonas, nem aprovação estética do proprietário
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`); a arte é provisória (`provisional`), não
  final. Nenhum `BLOCKED_OWNER_ASSET` foi usado para os recursos novos autorizados;
  a arte final continua exclusiva do proprietário.
- **Limitações de build:** sem Windows/Android executados; sem gamepad no repositório;
  capturas não provam áudio, input físico nem transições contínuas (como o fade de
  área e a troca de cena por contato, cobertos por testes de mapa/`ScreenFade` e
  inspeção de código, mas não por teste headless do `DemoGame`).

## 12. Regressões encontradas e correções

- **Contagem/preços de itens legados:** testes de estrutura/economia esperavam 70
  itens e não conheciam `Forage`; atualizados para 90 itens, `Forage` 100% por
  default no documento opcional e preços corretos.
- **Fixtures de conteúdo legadas sem `foraging.json`:** `ContentValidator` trata o
  arquivo como aditivo (`ForagingCatalog?`); fixture de `ContentValidatorTests`
  remove o arquivo para provar compatibilidade com bases anteriores.
- **Mapas/testes de transição:** `DayTransitionTestWorld`, `FarmMapTests` e
  `FarmingContentTests` atualizados para o novo mapa/portal sem alterar contratos.
- **Acesso sul e fade de área (pedido adicional):** o portal antigo do leste
  (`toEcologyGrove` em (86,19), `fromEcologyGrove` em (87,21), placa em (85,18)) foi
  substituído pela trilha sul/contato em (60,74)/(60,72)/(59,73); `FarmMapTests`,
  `ContentStructureTests`, `ForagingMapTests` e `TransitionInteractionTests` foram
  atualizados/adicionados para provar a trilha caminhável, o gatilho não interativo,
  a placa sólida, a remoção do obstáculo antigo e a ausência de resposta a
  `CheckAction`. No `DemoGame`, a transição de área deixou de publicar a cena
  imediatamente e passou a usar `_areaFade` (`ScreenFade`): validação de destino/
  estufa antes do fade, bloqueio de menu/painel/relógio/gameplay e publicação apenas
  no preto com supressão de input até soltar; `RequestAreaTransition` rejeita
  sobreposição e `StartWorld`/`DisposeGameplay` resetam o fade.
- **Seleção de spawn/zonas:** corrigidos limites de zona (Right/Bottom exclusivos),
  bounds de `>` para zonas, `SpawnForDay` pegando `candidates[0]`, `SelectPool`
  filtrando por orçamento, teste de barreira de `TileGridQuery`, e removidos
  `_activeEntries`/`CanAddAll` (estado duplicado) durante a implementação.
- **Inventário cheio parcial:** `ForagingTransaction` garante entrega integral
  (pilha parcial que não cabe falha atomicamente sem consumir a fonte).
- **Árvores derrubadas:** `ForagingSession.Restore` não recria árvores autoradas
  ausentes no save; arbustos autorados mesclam `LastHarvestDay`.
- **Mensagem de coleta de evento:** passou a incluir o nome do evento
  (`"Coletado: … (Florescimento Âmbar)"`); teste de evento e captura 07 ajustados.
- **Arte provisória:** após revisão das capturas, o frame 15 (arbusto colhido/dormente)
  foi clareado para distinguir melhor folhas/galhos do frame carregado; atlas, fonte,
  manifesto, previews e capturas regenerados.
- **Captura:** corrigidos aquecimento visual de clima (`CaptureWarmVisuals`), câmera
  por `CaptureLookAt`, persistência de `ActionFeedback` no modo de captura, seleção de
  seed/dia por pontuação e fixture de evento com coleta real `EventOnly`.
- **Nenhuma falha de teste ou warning permaneceu** no corte final (Debug e Release).

## 13. Estado de Git

- No fechamento técnico original, HEAD permaneceu em `33dcbb5` (tag `phase-30`) e
  nenhuma operação Git mutável havia sido executada; `?? "FASE 31 da CCChaosEngine.md"`
  foi preservado e permanece não rastreado.
- Em 27/12/2026, após o proprietário declarar a **Fase 31 aceita**, o conjunto aprovado
  (código, dados, mapas, arte provisória, capturas, testes e documentação, incluindo o
  acesso sul/fade na `Farm.tmj` e no `DemoGame`) foi consolidado em **commit local**
  sobre `33dcbb5` e marcado com a **tag anotada `phase-31`**, sem push, reset ou clean.
  A tag `phase-30` e o histórico anterior foram preservados.
- `git diff --check` ficou limpo; nenhum arquivo de save pessoal ou arte autoral
  preexistente foi tocado.

## 14. Gates A–P

| Gate | Estado | Evidência / ressalva |
|---|---|---|
| A — Dependências | **PASS** | Fase 30 aceita (tag `phase-30`, 26/12/2026); 28/29/29-B/30 auditadas e compatíveis; baseline 1.825 → 1.895 testes sem regressão; sem dependência nova. |
| B — Catálogo | **PASS** | `foraging.json` v1 com 19 itens + `sap`; `ForagingCatalog`/`ForagingContentValidator` validam IDs únicos, categorias, origens, tags futuras e economia; `ForagingContentTests` (21 casos) + `--validate-content` 0/0. |
| C — Distribuição | **PASS** | 9 pools data-driven por mapa/zona/terreno/estação/clima/evento com pesos, quantidades e custo; `ForagingSpawnTests`, `ForagingMapTests` (chuva/4 estações) e balanceamento. |
| D — Spawn | **PASS** | `AdvanceDay` no ponto canônico da transição diária; orçamento diário/semanal, máximo ativo, espaçamento, distância do jogador, expiração e determinismo por seed/dia/mapa/sem ordem de visita; testes dedicados. |
| E — Ocupação | **PASS** | Callback de ocupação do runtime + colisão/objetos + `TileGridQuery.Reachable`/`SelectCandidates`; negativos de água, ilha inacessível, obstáculos, reserva, limite e sem tag passam em `ForagingMapTests`/`ForagingSpawnTests`. |
| F — Coleta | **PASS** | `CollectAt`/`CollectForageAt` reais via `TryCheckAction` e captura, entrega atômica via `ForagingTransaction`/`ContainerTransaction`; inventário cheio e pilha parcial preservam fonte; testes de inventário + capturas 07/09. (Input físico manual não exercitado — ver Gate O.) |
| G — Fontes especiais | **PASS** | Arbustos sazonais persistentes/idempotentes, costa por areia/água e clima, cogumelos por região/estação, sementes ligadas a espécies; testes de spawn/árvores/mapa e capturas 02–06/08/10. |
| H — Árvores | **PASS** | Três espécies silvestres, plantio validado, estágios diários, inverno bloqueando, competição 3×3, madeira/seiva/sementes, autoradas preservadas e corte persistido, frutíferas Fase 28 intactas, tapper só metadados; `ForagingTreeTests` (8). |
| I — Ecologia | **PASS** | Musgo elegível com crescimento/limite/coleta sem derrubar e evento original `amberBloom` determinístico, com bônus reversível, sem destruir árvores e persistido; `ForagingTreeTests`/`ForagingEventTests`. |
| J — Regeneração | **PASS** | Ciclos de 28 e 112 dias com duas seeds, troca de estação, orçamento sem reembolso, expiração, máximo ativo e região ignorada (24 ativos/96 expirados); `ForagingCycleTests`/`ForagingBalanceTests`. |
| K — Economia | **PASS** | Itens em `items.json`/`economy.json`; venda direta, remessa D+1 e resumo 29-B reutilizam `Wallet`/`EconomyService`/`Shipping`; coleta não altera carteira/ledger; `ForagingEconomyTests` (3). |
| L — Engine | **PASS** | `TileGridQuery` estendido com contrato genérico, 3 testes Engine-only em Contracts.Tests e call sites reais em `ForagingSession`; Engine sem referência ao Game; demais capacidades KEEP justificadas. |
| M — Persistência | **PASS** | `ForagingSaveData` aditivo opcional, saves 28–30 sem campo migram com defaults, `null` explícito rejeitado, round-trip strict, evento/árvores/arbustos preservados, transição diária idempotente; `ForagingPersistenceTests` (4). |
| N — Testes | **PASS** | Debug/Release 0/0, **1.895/1.895** em ambas as configurações, 66 Game da Fase 31 + 3 Engine-only + 1 `TransitionInteractionTests` novos, `--validate-content` 0/0, smoke Release 180 frames rc=0, captura Release rc=0 com 12 PNGs byte-idênticos, ciclos 28/112 dias determinísticos. |
| O — Visual | Evidência técnica do agente: **PARTIAL** (revisão estética/manual, percurso físico completo das zonas e observação manual do fade `NOT VERIFIED`); aceite formal do proprietário em 27/12/2026 (tag `phase-31`); arte final `BLOCKED_OWNER_ASSET` | Arte provisória original integrada e 12 capturas reais em Release/Debug idênticas; mapa carrega e cobre zonas/famílias; o acesso sul por contato + fade foi integrado e coberto por testes de mapa/`ScreenFade`/build; a arte provisória não é definitiva e a arte final continua exclusiva do proprietário |
| P — Documentação e limites | **PASS** | `PROGRESS`, `ARCHITECTURE`, `GAME_DEVELOPMENT_GUIDE`, `DECISIONS` (D106), `ART_PRODUCTION`, `README`, roadmap, `.omo/state.md`, mapa, plano de testes e relatório atualizados (incluindo o acesso sul/fade); Fases 32+ não implementadas; no fechamento técnico nenhuma operação Git mutável; no aceite de 27/12/2026 apenas commit local e tag anotada `phase-31`, sem push; `?? FASE 31 da CCChaosEngine.md` preservado |

**Resultado global:** **Fase 31 aceita formalmente pelo proprietário em 27/12/2026**
(commit local consolidado e tag anotada `phase-31`, sem push). As evidências técnicas do
agente permanecem registradas com Gate O `PARTIAL` e revisão visual/estética/manual
`NOT VERIFIED` quanto à validação manual/estética do agente; a arte provisória não é arte
final. A Fase 32 não foi iniciada.

## 15. Itens explicitamente deixados para fases futuras

- **Fase 32:** minas, andares, geodos, minérios, progressão subterrânea.
- **Fase 33:** habilidade de Coleta, XP, níveis, profissões, bônus/gatherer/botanist/
  forester/lumberjack/tracker.
- **Fase 34:** receitas culinárias, cozinha, alimentos, buffs, energia por comida.
- **Fase 35:** crafting, máquinas, tappers, mushroom logs, filas de processamento e
  produtos artesanais (apenas `futureTapperProducts` como metadado).
- **Fase 36:** missões, pedidos, quadro de tarefas, ordens especiais.
- **Fases 37–38:** amizade, presentes, diálogos, eventos sociais.
- **Fase 39:** construção/expansão da fazenda, novas instalações.
- **Fases 40–41:** animais e pecuária.
- **Fase 42:** restauração da cidade, rotas comerciais, projetos comunitários.
- **Fase 43:** museu, arqueologia, escavação, artefatos, doações, recompensas de
  coleção (apenas `futureTags` como metadado).
- **Fase 44:** festivais.
- **Fase 45:** novas regiões de campanha, transporte, viagem rápida (o Bosque
  Ecológico é ferramenta de validação da Fase 31, não região de progressão).
- **Fase 46+:** endgame, maestria, perfeição, minijogos, equipamentos, pets, sistemas
  globais de informação, balanceamento global.
- **Arte final:** exclusiva do proprietário; a arte entregue é provisória original
  (`provisional`, não final) e foi preservada no aceite formal da Fase 31 declarado pelo
  proprietário em 27/12/2026 (commit local e tag `phase-31`, sem push).

## 16. Adenda pós-aceite — divisão em sete mapas e árvores via `FarmProps.png` (31/12/2026)

Por solicitação do proprietário, a validação da Fase 31 foi reorganizada sem alterar o
aceite histórico de 27/12/2026 (tag `phase-31` preservada): o antigo mapa único
`EcologyGrove` (60×42, sete zonas) foi substituído por **sete mapas ecológicos focados**
ligados por um hub, e as árvores silvestres passaram a reutilizar o sprite de árvore já
existente em `Sprites/Objects/FarmProps.png`, aposentando em runtime os frames 0–11 de
`ForagingSprites.png` (PNG e manifesto provisório intactos).

- **Mapas (todos `phase31-2`, outdoor):** `ecologyMeadow` ("Prado Sazonal", 48×34, hub
  com trilha sul para a `Farm` via `toEcologyMeadow`/`fromEcologyMeadow` e seis saídas
  interativas), `ecologyGrove` ("Bosque das Árvores", 44×32, 12 árvores autoradas),
  `ecologyNursery` ("Viveiro Silvestre", 40×30, plantio + 4 árvores),
  `ecologyShaded` ("Bosque Sombrio", 42×32, 6 mistpines + água),
  `ecologyBramble` ("Sebe dos Arbustos", 44×30, 6 arbustos),
  `ecologyBeach` ("Praia das Marés", 48×34, areia/água/ilha) e `ecologyAmberGlade`
  ("Clareira Âmbar", 40×30, evento `amberBloom`). Gerador determinístico:
  `docs/phases/31/build_ecology_map.py`; documento: `docs/phases/31/ECOLOGY_GROVE_MAP.md`.
- **Configuração:** `foraging.json` passou a ter sete mapas com budgets, salts, pools
  (11 pools) e fontes próprios; `settings.json`, `title-text.json`, `TitleKey`,
  `PlayerMenuMap` e o manifesto registram os dez mapas do mundo (Fazenda, Casa, Estufa
  + sete ecológicos).
- **Engine/Game:** `CCChaos.Engine` **não foi alterada** (`ForagingCatalog`/`ForagingSession`
  já suportavam múltiplos mapas; `MapAssets`, calendário, clima, save e transições foram
  reutilizados). No Game: novo `WildTreeAtlas` (variantes `sunwillow`=0, `ironoak`=1,
  `mistpine`=2; frame 48×64; estágios 0–4 com escalas 0.375–1.0 e âncora inferior-central),
  `FarmingAssets` carrega/valida `FarmPropsTexture`, `DemoGame`/`DemoScene` desenham as
  árvores por esse atlas e mantêm musgo/arbusto/evento pelos frames 12–23.
- **Testes:** 2.032/2.032 em Debug e 2.032/2.032 em Release; `--validate-content` 0 erros
  e 0 avisos. Suítes de forragem migradas (Tree 8, Spawn 9, Cycle 4, Event 4, Inventory 4,
  Balance 2, Persistence 4, Map 6, Content com novo teste de `WildTreeAtlas`); testes de
  estrutura, mapa da fazenda, transições, transição diária e integração sazonal ajustados
  ao contrato multi-mapa.
- **Capturas:** modo `--phase31-capture` reescrito para 15 quadros nos sete mapas
  (Debug 451 updates/15 frames; Release 448 updates/15 frames; PNGs byte-idênticos entre
  configurações), pacote em `docs/phases/31/captures/` substituído e documentado no
  `README.md` local.
- **Limitações:** a revisão estética/manual continua exclusiva do proprietário
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`); capturas são fixtures estáticos e não provam
  input físico, áudio, transições contínuas nem Windows/Android. Nenhum commit, tag ou
  push foi criado nesta revisão.
