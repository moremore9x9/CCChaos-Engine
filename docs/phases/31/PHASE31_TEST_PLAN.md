# Plano de testes e evidências — Fase 31 (Coleta Silvestre e Ecologia Sazonal)

**Data:** 27/12/2026
**Branch / HEAD:** `main` / `33dcbb5` (Fase 30, tag `phase-30`) na abertura; Fase 31
consolidada em commit local e tag anotada `phase-31` em 27/12/2026, sem push
**Estado:** verificação técnica executada em Debug e Release, com 1.895/1.895 testes
aprovados, `--validate-content` 0/0, smoke Release isolado e 12 capturas runtime
reais. Em 27/12/2026 o proprietário declarou a Fase 31 **aceita formalmente** (commit
local e tag `phase-31`, sem push); o roteiro manual de inspeção com input físico
(inclusive a trilha sul e o fade de área) e a aprovação estética/manual do agente
permanecem `NOT VERIFIED` como registro técnico. A arte é provisória original
(`provisional`), não arte final.

## 1. Camadas de verificação

| Camada | O que prova | O que não prova |
|---|---|---|
| Build Debug/Release | compilação sem warnings/erros | comportamento visual/inputs |
| Testes Game (`Foraging*Tests`, 66 casos + `TransitionInteractionTests`) | catálogo, spawn determinístico, fontes especiais, árvores/musgo/evento, inventário, economia, persistência, ciclos 28/112 dias, mapa, acesso sul por contato, balanceamento | integração gráfica/MonoGame e costura `_areaFade` do `DemoGame` |
| Testes Engine-only (`TileGridQueryReachabilityTests`, 3 casos) | `GridReachability`, `Reachable`, `SelectCandidates` | regras/políticas do Game |
| `--validate-content` | JSON, referências, itens/categoria, pools, atlas, mapas e ligações de conteúdo | renderização, glifos, `.xnb`, áudio |
| Smoke Release isolado | inicialização, 180 frames, descarte de recursos | input, áudio, visual, FPS estável |
| Captura Release `--phase31-capture` | 12 estados reais do mapa Bosque Ecológico (4 estações, costa chuvosa, evento, plantio, inventário cheio, fonte indisponível, menu, 480×270) | input físico, áudio, transições quadro a quadro, aprovação estética |
| Revisão manual (§11 do prompt) | usabilidade, feedback, UI, arte, percurso físico das zonas | — |

## 2. Comandos executados e resultados reais

```bash
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"

dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build

dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build

dotnet run --project src/CCChaos.Game -c Release --no-build -- \
  --validate-content src/CCChaos.Game

SMOKE_DIR="$(mktemp -d /tmp/opencode/phase31-smoke-XXXXXX)"
SDL_AUDIODRIVER=dummy timeout 240 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --frames 180 --save-directory "$SMOKE_DIR"

SDL_AUDIODRIVER=dummy timeout 180 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase31-capture /tmp/opencode/phase31-captures-release

dotnet tests/CCChaos.Engine.Tests/bin/Release/net10.0/CCChaos.Engine.Tests.dll \
  -class "CCChaos.Engine.Tests.ForagingBalanceTests" -showLiveOutput -noColor
```

Resultados observados na revalidação de 27/12/2026 após o acesso sul e o fade de
área (logs em `/tmp/opencode/phase31-build-release-south.log`,
`/tmp/opencode/phase31-test-debug-south.log`,
`/tmp/opencode/phase31-test-release-south.log`,
`/tmp/opencode/phase31-validate-content-south.log`,
`/tmp/opencode/phase31-smoke-south.log` e
`/tmp/opencode/phase31-capture-south.log`; logs anteriores em `/tmp/opencode` podem
ser limpos pelo sistema):

- Build Debug: **0 warnings, 0 erros**.
- Build Release: **0 warnings, 0 erros**.
- Testes Debug: **1.895 total, 1.895 aprovados, 0 falhas, 0 skipped** (Engine.Tests
  31,0 s + Contracts 3,9 s).
- Testes Release: **1.895 total, 1.895 aprovados, 0 falhas, 0 skipped** (Engine.Tests
  32,5 s + Contracts 4,6 s).
- `--validate-content src/CCChaos.Game`: **0 erros, 0 avisos**.
- Smoke Release isolado com 180 frames: exit 0, `214 updates, 180 frames` (a
  contagem de updates varia entre execuções; execuções anteriores marcaram `250` e
  `189`), recursos de cena 0/0/0, iluminação 0, ~59,5 FPS; diretório de save
  temporário vazio (nada persistido no perfil pessoal).
- Captura Release isolada: exit 0, `227 updates, 12 frames; recursos descartados`
  (execuções anteriores marcaram `243`, `226` e `244` updates), 12 PNGs; os arquivos
  continuam byte-idênticos aos de `docs/phases/31/captures/` (`cmp` conferido nos 12
  arquivos). O pacote em `docs/phases/31/captures/` permaneceu inalterado.
- `ForagingBalanceTests` (Release, saída ao vivo): métricas em §4.2 da seção de
  balanceamento abaixo (os testes de balanceamento não foram alterados pelo acesso
  sul/fade).

## 3. Cobertura automatizada

### Engine-only — `tests/CCChaos.Engine.Contracts.Tests/TileGridQueryReachabilityTests.cs` (3)

- `Reachable_RespeitaBarreirasEIgnoraOrigensInvalidas`
- `SelectCandidates_EhDeterministicoERespeitaDistanciaExclusaoELimite`
- `SelectCandidates_LimitaPorMaximoEMaximoZero`

### `tests/CCChaos.Engine.Tests/ForagingContentTests.cs` (21 casos: 9 factos + 1 teoria de 12)

- `ProductionCatalogAndValidatorAreValid`
- `CatalogTablesDeclareExpectedSourcesAndLimits`
- `TreeSpeciesDeclareGrowthMossAndFutureTapperMetadata`
- `CatalogRejectsInvalidDeclaration` — 12 mutações negativas: `dailyBudget`,
  `duplicatePool`, `entryWeight`, `entryQuantity`, `weather`, `bushOverlap`,
  `growthMismatch`, `mossLevel`, `eventDuration`, `eventChance`, `duplicateItem`,
  `emptyPools`
- `ValidatorRejectsItemCategoryAndFutureTagViolations`
- `ValidatorRejectsUnknownTerrainZoneKindAndMissingMap`
- `ValidatorRejectsSeasonMismatchEventOnlyOutsideEventAndUnsourcedItem`
- `ValidatorRejectsNonForageTreeSeedAndUnknownTreeMetadata`
- `ForageItemsUseEconomyShippingAndAtlasContracts`
- `ProvisionalArtManifestMatchesFilesAndDeclaresProvisionalState`

### `tests/CCChaos.Engine.Tests/ForagingSpawnTests.cs` (9)

- `AdvanceDayIsDeterministicAndIndependentOfVisitOrder`
- `SpawnRespectsDailyBudgetWeeklyBudgetLimitsSpacingAndSpawnProtection`
- `MutatedBudgetsCapWeeklySpawnsAndResetNextWeek`
- `CollectingDoesNotRefundOrCorruptBudget`
- `ExpiredItemsAreRemovedAtConfiguredLifecycle`
- `OccupiedCallbackBlocksSpawnAndCallbackIsNotPersistedAsBlocked`
- `SeasonalChangeRemovesOnlyItemsWithoutSeasonalRelief`
- `GroundCollectionMergesStacksAndFullInventoryPreservesSource`
- `BushHarvestHonorsWindowQuantityCooldownAndFullInventory`

### `tests/CCChaos.Engine.Tests/ForagingTreeTests.cs` (8)

- `PlantWildSeedValidatesSelectionBoundsOccupancyTerrainZoneAndCallback`
- `PlantedTreeGrowsThroughStagesAndStopsInWinter`
- `TreeGrowthStopsForNeighborCompetitionAndObstacleCallback`
- `AuthoredTreesPersistWithoutDuplicationAndChoppedTreesStayRemoved`
- `MossGrowsOnlyOnEligibleMatureTreesAndIsBounded`
- `MossHarvestKeepsTreeDoesNotDropWoodAndPreservesWhenInventoryFull`
- `ChopRequiresAxeDamagesAndGrantsByMaturity`
- `TreeShakeIsDeterministicOncePerDayAndPreservesStateWhenInventoryFull`

### `tests/CCChaos.Engine.Tests/ForagingEventTests.cs` (4)

- `EcologicalEventStartsDeterministicallyLastsConfiguredBudgetAndEndsCleanly`
- `EventNeverStartsInWinter`
- `EventSpawnsRareEventItemsAndEndRemovesOnlyEventSourcesWithoutDestroyingTrees`
- `EventMossBonusIsAppliedDeterministicallyAndReversible`

### `tests/CCChaos.Engine.Tests/ForagingEconomyTests.cs` (3)

- `CollectingForageNeverChangesWalletLedgerOrInventoryRevisionBeyondDelivery`
- `DirectSaleAcceptsAndPaysForageItemsThroughWalletLedger`
- `ShippingSettlesForageItemsWithCategoryOtherAndCreditsWalletOnce`

### `tests/CCChaos.Engine.Tests/ForagingInventoryTests.cs` (4)

- `FullInventoryPreservesGroundSourceAndRevisionUntilSpaceExists`
- `PartialStackThatCannotHoldWholeQuantityFailsAtomicallyWithoutConsumingSource`
- `BushMossAndTreeActionsRespectInventoryFullAndPreserveState`
- `CollectedRewardsSurviveSaveRoundTripWithoutDuplication`

### `tests/CCChaos.Engine.Tests/ForagingPersistenceTests.cs` (4)

- `ForagingSourcesRoundTripThroughStrictDemoSaveStore`
- `EventPersistsAcrossSaveLoadAndResumesEndingDeterministically`
- `LegacySaveWithoutForagingAndExplicitNullHandling`
- `DayTransitionRunnerAdvancesForagingOnlyInPreparedCandidateAndPersistsIt`

### `tests/CCChaos.Engine.Tests/ForagingCycleTests.cs` (4 casos: 2 factos + 1 teoria de 2 seeds)

- `FullYearIsDeterministicBoundedAndSurvivesSeasonalSaveLoad` (seeds 31 e 77; 112
  dias com checkpoints 28/56/84/112 e round-trip sazonal)
- `SeasonBoundaryRemovesOffSeasonSourceAndWeeklyBudgetResetsOnDaySeven`
- `IgnoringRegionRespectsMaxActiveExpiryAndCollectionDoesNotRefundBudget`

### `tests/CCChaos.Engine.Tests/ForagingMapTests.cs` (7 casos: 5 factos + 1 teoria de 2 seeds)

- `EcologyMapHasSevenZonesAuthoredSourcesPortalAndAllZonesHaveEligibleAndIneligibleTiles`
- `FarmSouthTrailLeadsToEcologyGroveByContactAndSignsTheExit`
- `SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied` (seeds 31 e 77)
- `NegativeCasesOccupiedLimitPlacedObjectWaterUnreachableAndMissingTerrainTagDoNotSpawn`
- `WeatherGatesCoastRainPoolAndCanonicalDayTransitionPassesWakeWeather`
- `IsolatedSaveProfileDoesNotTouchOtherProfileOrMainFarm`

### `tests/CCChaos.Engine.Tests/ForagingBalanceTests.cs` (2)

- `FullYearSimulationReportsSeasonVarietyRarityBushesRegenerationAndValue`
- `SmallAndLargeMapProfilesScaleBudgetWhileIgnoringAccumulatesBounded`

### Regressões/legado ajustados (sem enfraquecer contratos)

- `ContentValidatorTests`: fixture legada sem `foraging.json` continua válida;
  validação do catálogo de forragem e atlas.
- `ContentStructureTests`, `FarmingContentTests`, `FarmMapTests`,
  `EconomyPricingTests`, `DayTransitionTestWorld`: contagens de itens/mapas, preço de
  `Forage` (100%), acesso sul do Bosque e arquivos de mapa. `FarmMapTests` cobre a
  trilha sul em `x=60..61`, `y=59..74`, o gatilho (60,74), o spawn (60,72), a placa
  em (59,73), a remoção do obstáculo antigo em (85,18) e a alcançabilidade a partir do
  spawn; `ContentStructureTests` confirma o vínculo de conteúdo e `requiresInteraction:
  false`.
- `TransitionInteractionTests.FarmSouthEcologyExitIsContactOnlyAndDoesNotRespondToCheckAction`:
  o gatilho sul não é retornado por `TransitionInteraction.Find` (portanto não é
  acionado por `CheckAction`), o retorno `toFarm` do Bosque segue interativo e o
  jogador chega em (60,72) sem sobrepor o gatilho.
- `ForagingEventTests` atualizado para a mensagem de coleta com nome do evento
  (`"Coletado: … (Florescimento Âmbar)"`).
- O fluxo de fade de área em `DemoGame` (fade out, publicação da cena no preto,
  fade in, bloqueio de relógio/gameplay/menu e supressão de input até soltar) é
  costurado sobre `ScreenFade` (coberto por `ScreenFadeTests`); `DemoGame` não é
  instanciado nos testes headless, então essa costura é verificada por build, smoke e
  inspeção de código, com o percurso físico manual pendente.

## 4. Evidências de balanceamento (§12 do prompt)

Simulação anual (seed 31, mapa `ecologyGrove`, coleta diária de tudo que é alcançável
e arbustos):

| Estação | Itens coletados/dia | Valor/dia | Espécies | Maior participação | Dias com spawn | Arbustos carregados | Musgo | Dias de evento | Total / valor da estação |
|---|---:|---:|---:|---|---:|---:|---:|---:|---:|
| Primavera (0) | 4,0 | 189,0 | 9 | `dawnClover` 50% | 17/28 | 28 | 45 | 0 | 112 / 5.292 |
| Verão (1) | 3,6 | 186,6 | 12 | `treeMoss` 34% | 17/28 | 2 | 34 | 3 | 101 / 5.226 |
| Outono (2) | 3,6 | 245,9 | 11 | `treeMoss` 44% | 17/28 | 26 | 44 | 3 | 101 / 6.885 |
| Inverno (3) | 3,7 | 206,2 | 9 | `winterRoot` 33% | 17/28 | 11 | 20 | 0 | 103 / 5.775 |
| **Ano** | **3,7** | **206,9** | **12 anuais** | — | — | **67** | **143** | **6** | **417 / 23.178** |

- Referências internas do teste: agricultura ~175 g/dia e pesca ~260 g/dia; a coleta
  anual ficou em ~207 g/dia, dentro do limite de `< 2× agricultura + 2× pesca` do
  teste e sem superar as atividades dedicadas.
- Perfis de mapa em 28 dias: grande = 114 itens, pequeno = 28 itens (>= 2×, faixas
  1–40 e 1–150).
- Região ignorada por 28 dias: máximo ativo 24, 96 expirados, 6 ativos finais no
  snapshot (expiração em 3 dias impede acúmulo infinito).
- Regeneração: 17/28 dias com spawn; coleta não devolve orçamento; arbustos
  carregados 28/2/26/11 por estação (total 67 no ano).
- Diversidade: >= 10 espécies anuais (12 observadas), >= 3 por estação, maior
  participação <= 70% por estação; raros (`tideGlass`, `sunPeach`, `snowTrumpet`,
  `amberMorel`, `galeBloom`) aparecem em simulação de um ano normal.
- O balanceamento foi calibrado por estes testes determinísticos; sensação de jogo,
  percepção de raridade e ritmo real de exploração dependem de revisão manual.

## 5. Roteiro manual pendente (§11 do prompt — 14 itens)

Executar em build Release com save isolado
(`--save-directory "$(mktemp -d /tmp/opencode/ccchaos-manual-XXXXXX)"`), partindo da
Fazenda pela trilha sul (`x=60..61`, `y=59..74`) até a borda inferior: ao entrar no
gatilho de contato `toEcologyGrove` em (60,74), deve ocorrer fade out → tela preta →
publicação em `ecologyGrove/fromFarm` → fade in, com relógio/gameplay congelados e
sem sequência duplicada. O mesmo fade deve ocorrer nas portas da casa/estufa e no
retorno `toFarm` (3,36) por `CheckAction`; verificar também que o menu/hotbar não
abrem durante o fade e que o input só volta após soltar as teclas/mouse. Usar o painel
de desenvolvimento (quando aberto com `--dev-tools`) apenas para observar tempo/clima
e nunca misturar `--personal`.

1. Clareira/pradaria em cada estação: conferir itens de chão nas regiões corretas,
   alinhados ao tile, distintos entre si e interagir (`CheckAction`) para coletar.
2. Arbustos: conferir `springBush`/`autumnBush`/`winterBush` nas janelas sazonais
   (carregado → colhido/dormente → regenera no dia seguinte se na janela; fora da
   janela feedback de indisponibilidade).
3. Bosque e área sombreada: sacudir/cortar árvores autoradas (`UseTool` com machado),
   coletar sementes/seiva/madeira, ver musgo e colher musgo sem derrubar a árvore.
4. Costa: confirmar fontes apenas em areia alcançável; em dia de chuva verificar o
   pool `coast_rain` (`tideGlass`); confirmar que água e ilha não recebem itens.
5. Plantio ecológico: plantar `sunwillowSeed`/`ironoakSeed`/`mistpineSeed` (`UseTool`
   com semente selecionada) em solo válido, ver estágios diários, bloqueio no inverno,
   competição 3×3 e tentativas inválidas (água, colisão, fora da zona, ocupado).
6. Evento: aguardar/presetar dia de `amberBloom` em primavera–outono; verificar chão
   `eventMoss`, itens `EventOnly`, colheita com nome do evento, bônus de musgo e
   reversão ao fim da duração; salvar/recarregar durante o evento.
7. Inventário cheio: encher os 12 slots e tentar coletar chão, arbusto, musgo e árvore;
   conferir feedback e que a fonte permanece intacta após liberar espaço.
8. Troca de estação: dormir/avançar para a estação seguinte; verificar remoção do que
   não tem alívio sazonal, novos pools, tiles sazonais e arbustos.
9. Sair e retornar ao mapa (portal `toFarm` em (3,36) por `CheckAction` → Fazenda em
   `fromEcologyGrove` (60,72) → trilha sul/contato (60,74) com fade de volta): estado
   dos itens/fontes preservado; sem regeneração indevida nem reentrada imediata no
   gatilho sul.
10. Salvar (F5), fechar, reabrir/carregar (ou F9): posições, quantidades, árvores
    plantadas/derrubadas, musgo, arbustos, orçamento e evento preservados; nenhuma
    duplicação.
11. Repetir transição diária/recarregar no mesmo dia: nenhuma segunda rodada de spawn.
12. Percorrer todas as sete zonas e confirmar que o mapa carrega, colide corretamente,
    permite interagir com fontes e exibe tiles/árvores/arbustos/água/landmarks
    coerentes com os metadados.
13. Conferir inventário/menu: categoria **Coleta**, tooltip, ícones provisórios,
    venda direta no Vizinho/Armazém, remessa na caixa e pagamento D+1/resumo.
14. Conferir nitidez pixel-art (vizinho mais próximo) em 480×270, zoom e escalas
    suportadas, sem blur/pixel bleeding/desalinhamento.

Itens 1–13 têm cobertura automatizada e/ou estática nas 12 capturas, mas a execução
física deste roteiro no jogo real **não foi realizada** nesta sessão; o registro
técnico do agente permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED`. Em 27/12/2026 o
proprietário declarou a Fase 31 **aceita formalmente** (commit local e tag `phase-31`,
sem push).

## 6. Limitações e critérios de aceite

- Nenhum save pessoal foi acessado; todos os testes de persistência usam diretórios
  temporários sob `/tmp/opencode` (ou diretório equivalente do runner xUnit).
- `DemoScene`/`DemoGame` dependem de `GraphicsDevice` e não são instanciados nos testes
  headless; a integração visual é evidenciada pelo smoke e pelas 12 capturas reais. O
  fluxo de fade de área em `DemoGame` reutiliza `ScreenFade` (testado na Engine), mas a
  costura completa com `DemoGame`/`DemoScene` e o percurso físico pela trilha sul não
  têm teste automatizado nem execução manual nesta sessão (`NOT VERIFIED`), embora a
  Fase 31 tenha sido aceita formalmente pelo proprietário em 27/12/2026 (tag
  `phase-31`).
- As capturas são estados estáticos de fixture pelos passes normais do jogo; não
  provam input físico, áudio, transições contínuas (como o fade de área) nem
  Windows/Android.
- A arte entregue é provisória original (`provisional`), gerada por script próprio,
  sem copiar/traçar Stardew Valley; a revisão estética final é exclusiva do
  proprietário.
- Sem gamepad no repositório (N/A).
- Critério de aceite técnico: builds 0/0, 1.895/1.895 testes nas duas configurações,
  `--validate-content` 0/0, smoke e captura Release rc=0, 12 capturas reais e mapa
  ecológico documentado. O aceite da fase permanece do proprietário.

## 7. Adenda pós-aceite — sete mapas e `WildTreeAtlas` (31/12/2026)

Revisão solicitada pelo proprietário, preservando o aceite histórico de 27/12/2026:
o mapa único foi dividido em sete mapas ecológicos focados (`ecologyMeadow`,
`ecologyGrove`, `ecologyNursery`, `ecologyShaded`, `ecologyBramble`, `ecologyBeach`,
`ecologyAmberGlade`) e as árvores silvestres passaram a usar `Sprites/Objects/FarmProps`
via `WildTreeAtlas` (frames 0–11 de `ForagingSprites.png` aposentados em runtime, sem
alterar PNG/manifesto).

- **Verificação executada:** build Debug/Release 0 avisos/0 erros; **2.032/2.032 testes**
  em Debug e **2.032/2.032** em Release; `--validate-content` Release 0/0; captura
  `--phase31-capture` Release rc=0 (448 updates/15 frames, 15 PNGs) e Debug rc=0
  (451 updates/15 frames, 15 PNGs byte-idênticos aos de Release).
- **Testes novos/ajustados:** `ForagingContentTests` valida o atlas `FarmProps`
  (256×128, frame 48×64, três variantes, estágios 0–4 monotônicos, âncora e clamp);
  `ForagingMapTests` cobre os sete mapas e cenários negativos; suítes de forragem
  migradas para o contrato multi-mapa; `ContentStructureTests`, `FarmMapTests`,
  `TransitionInteractionTests`, `DayTransitionTestWorld` e `SeasonalIntegrationTests`
  atualizados.
- **Capturas:** 15 quadros em `docs/phases/31/captures/` cobrindo prado nas quatro
  estações (incluindo hub), bosque com musgo, viveiro com plantio, bosque sombrio,
  sebe no inverno e arbusto indisponível, praia seca e chuvosa, evento âmbar, inventário
  cheio/coletáveis e visão nativa 480×270.
- **Pendências:** revisão visual/manual do proprietário e arte final continuam pendentes;
  o roteiro físico de 14 itens desta seção não foi reexecutado manualmente nesta revisão.
