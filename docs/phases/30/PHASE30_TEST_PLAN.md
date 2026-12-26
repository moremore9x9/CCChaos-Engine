# Plano de testes da Fase 30 — Pesca

**Data:** 25/12/2026
**Branch / HEAD:** `main` / `ecbfc60` (Fase 29-B)
**Escopo:** verificação técnica, arte provisória original e 8 capturas runtime já
executadas, com roteiro manual pendente. O plano foi elaborado antes do aceite e não
constitui aceite por si só; os entregáveis do agente para o gate N estão concluídos, mas
a revisão visual/estética/manual e a arte final do proprietário permanecem `NOT
VERIFIED` / `BLOCKED_OWNER_ASSET` (política D104 e D105, 25/12/2026). Em 26/12/2026 o
proprietário declarou a Fase 30 aceita e autorizou commit local com a tag anotada
`phase-30`; a arte provisória `FishingIcons.png` não é arte final.

## 1. Camadas de verificação

| Camada | O que prova | O que não prova |
|---|---|---|
| Build Debug/Release | compilação sem warnings/erros | comportamento visual/inputs |
| Testes de domínio (`FishingTests`) | catálogo, regras, minijogo, estado, save, economia | integração gráfica/MonoGame |
| Testes de cobertura (`FishingCoverageTests`) | limites, transações, equipamento, covos, coleção | controles físicos/menu real |
| Ciclos (`FishingCycleSimulationTests`) | 28/112 dias, economia real, farming/remessa/save | input/UI/áudio |
| Balanceamento (`FishingBalanceTests`) | curvas do minijogo, distribuição, iscas, tesouro, covos | diversão/sensação humana |
| `EngineSimulationInfrastructureTests` (Engine-only) | `HoldInputTracker`, `FixedStepTimeline`, `SimulationPauseController`, `TileGridQuery`, `DeterministicRandom` | regras do Game |
| `--validate-content` | JSON, referências, regiões, atlas e ligações de conteúdo | renderização, glifos, `.xnb`, áudio |
| Smoke Release isolado | inicialização, 180 frames, descarte de recursos | input, áudio, visual, FPS estável |
| Captura Release `--phase30-capture` | 8 estados reais de HUD/minijogo/inventário/coleção em 100/150/75 e 480×270, com arte provisória | input físico, áudio, transições, aprovação estética |
| Revisão manual (§16) | usabilidade, feedback, UI, arte | — |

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

SMOKE_DIR="$(mktemp -d /tmp/opencode/phase30-smoke-XXXXXX)"
SDL_AUDIODRIVER=dummy timeout 240 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --frames 180 --save-directory "$SMOKE_DIR"

CAPTURE_DIR=/tmp/opencode/phase30-captures-20261225-2
SDL_AUDIODRIVER=dummy timeout 120 dotnet run --project src/CCChaos.Game \
  -c Release --no-build -- --phase30-capture "$CAPTURE_DIR"
```

- Builds Debug/Release: **0 warnings, 0 erros** (inclusive após arte provisória,
  modo de captura e ajuste de layout da coleção).
- Testes Debug: **1.796 total, 1.796 aprovados, 0 falhas, 0 skipped**.
- Testes Release: **1.796 total, 1.796 aprovados, 0 falhas, 0 skipped**.
- `--validate-content src/CCChaos.Game`: **0 erros, 0 avisos**.
- Smoke Release isolado: 1ª tentativa sofreu throttling de display e terminou em
  timeout (rc=124; log `/tmp/opencode/phase30-smoke.log`, preservado); 2ª tentativa
  isolada terminou com rc=0, `207 updates, 180 frames`, recursos de cena 0/0/0,
  iluminação 0, ~59,9 FPS (`/tmp/opencode/phase30-smoke2.log`).
- Captura Release isolada (`--phase30-capture`): rc=0, `86 updates, 8 frames`,
  descarte limpo, 8 PNGs em `docs/phases/30/captures/` (save temporário isolado;
  nenhum save pessoal). Log `/tmp/opencode/phase30-capture-run-2.log`; a 1ª execução
  (`-run-1`) motivou o ajuste de layout da coleção e foi substituída pela 2ª.
- Logs finais de build/testes/validação: `/tmp/opencode/phase30-capture-build-debug-4.log`,
  `/tmp/opencode/phase30-capture-build-release-2.log`,
  `/tmp/opencode/phase30-capture-test-debug-2.log`,
  `/tmp/opencode/phase30-capture-test-release-2.log`,
  `/tmp/opencode/phase30-capture-validate-content-2.log`; logs iniciais:
  `/tmp/opencode/phase30-test-debug.log`,
  `/tmp/opencode/phase30-test-release.log`,
  `/tmp/opencode/phase30-validate-content.log`,
  `/tmp/opencode/phase30-build-debug.log`,
  `/tmp/opencode/phase30-build-release.log`.

Para observar as métricas de balanceamento (via executável xUnit v3):

```bash
dotnet tests/CCChaos.Engine.Tests/bin/Debug/net10.0/CCChaos.Engine.Tests.dll \
  -class "CCChaos.Engine.Tests.FishingBalanceTests" -showLiveOutput -noColor
dotnet tests/CCChaos.Engine.Tests/bin/Debug/net10.0/CCChaos.Engine.Tests.dll \
  -class "CCChaos.Engine.Tests.FishingCycleSimulationTests" -showLiveOutput -noColor
```

Logs: `/tmp/opencode/phase30-balance.log`, `/tmp/opencode/phase30-cycle-metrics.log`.

## 3. Cobertura automatizada por arquivo

### `tests/CCChaos.Engine.Tests/EngineSimulationInfrastructureTests.cs` (8 fatos, Engine-only)

- `DeterministicRandomDerivationsAreStableAndIndependent`
- `DeterministicRandomRestoresCapturedStateIncludingZero`
- `FixedStepTimelineAccumulatesRemainderAndRoundTripsState`
- `FixedStepTimelineSaturatesLargeElapsedSafely`
- `SimulationPauseControllerKeepsIndependentDomainReasons`
- `HoldInputTrackerTracksDurationsPressAndRelease`
- `TileGridQueryFindsDeterministicRegionsAndDepth`
- `TileGridQueryCanPlaceHonorsBoundsAllowedAndBlocked`

### `tests/CCChaos.Engine.Tests/FishingTests.cs` (24 fatos)

Catálogo/validação e regiões (`ProductionCatalogLoadsValidatesAndCoversFarmWaterRegions`,
`CatalogRejectsInvalidStructureAndInvalidContentValidatorReportsErrors`), resolução de
água (`WaterResolverResolvesRegionsShallowAndDeepCells`), seeds
(`EncounterSeedsAreDeterministicAndSensitiveToInputs`), filtros de espécies
(`SpeciesSelectionRespectsRegionDepthSeasonTimeAndWeather`,
`WeatherAndTimeFiltersActuallyChangeAvailableSpecies`), mordida/tamanho/qualidade
(`BiteSizeAndQualityRollsFollowRules`), tesouro/covo
(`TreasureAndCrabPotLootAreDeterministicAndFiltered`), minijogo
(`MinigameIsDeterministicAndRespondsToHoldInput`,
`MinigameCanBeCapturedPerfectlyAndTimesOutWithCustomRules`,
`MinigameCollectsTreasureByHoldingBarOverTreasure`), estado/coleção/covos
(`FishingStateAggregatesRecordsAndCounters`,
`FishingStateCrabPotsEnforceLimitAndAdvanceDayDeterministically`,
`FishingStateRoundTripsAndRestoreValidatesPersistedData`), transações
(`FishingTransactionsConsumeAndGrantAtomicallyWithQuality`), economia
(`FishingEconomicsPricesCatchQualityAndKeepsTrashPositive`), save/migração
(`FishingSaveDataIsAdditiveAndRejectsExplicitNull`), transição diária
(`DayTransitionAdvancesCrabPotsAndPublishesFishingState`), validação de conteúdo
(`ContentValidatorReportsFishingRegionErrorsAndAcceptsCurrentContent`), metadados/
texto (`HotbarAndTitleTextExposeProvisionalFishingArtAndTextualMetadata`), contrato do
atlas (`FishingIconAtlasLayoutMatchesTheContract`), mapeamento dos 30 itens
(`FishingItemsMapUniquelyToProvisionalAtlasFrames`), integridade do PNG provisório
(`FishingIconAtlasPngIsProvisionalBinaryAlphaAndReservesLastFrames` — lê RGBA 8-bit,
alfa binário, frames 0–29 opacos, 30–31 vazios e manifesto `provisional`) e
clone/captura (`FishingStateCloneAndCaptureAreIndependent`).

### `tests/CCChaos.Engine.Tests/ContentValidatorTests.cs` (2 novos fatos)

- `MissingFishingIconAtlasIsReported`: remove o PNG do fixture (que declara
  `bambooRod` com `iconTextureAsset` e preço em `economy.json`) e espera diagnóstico
  `iconTextureAsset`.
- `FishingIconAtlasDimensionsMustMatchTheContract`: substitui o PNG por imagem de
  dimensões erradas e verifica o diagnóstico `iconTextureAsset`. `FarmingContentTests`
  e `ChestTests` também cobrem metadados/icônica de pesca.

### `tests/CCChaos.Engine.Tests/FishingCoverageTests.cs` (10 fatos)

- `TimeWindowAndDepthBoundariesAreStrict`
- `WaterResolverValidatesShallowCrabPotCellsAndBlockers`
- `MinigameProfilesHoldReleaseAndTimestepStayDeterministic` (1×48 ms == 3×16 ms)
- `MinigameDiscardsTreasureWhenTimedOutOrEscaped`
- `EquipmentTiersAttachDetachPersistAndConsumeAtomically`
- `CatchRecordsTrackMetadataAndSurviveSaleOrDiscard`
- `PendingCatchesAreBoundedAndProtectFullInventoryTransactions`
- `CrabPotStatesRoundTripRemoveAndKeepPendingUntilGrantSucceeds`
- `FishQualityIsAcceptedByDirectSaleShippingAndIdempotentSettlement`
- `FullFishingSaveRoundTripsAndPreservesLegacyPhaseEconomyState`

### `tests/CCChaos.Engine.Tests/FishingCycleSimulationTests.cs` (2 fatos)

- `TwentyEightDayCycleCombinesFishingFarmingShippingAndSave`: 28 dias, farming real,
  loja, pesca com PD determinístico, venda/remessa/liquidação, save/load diário e
  covo em célula rasa; resultado medido: ouro 1907, 58 capturas/58 tentativas,
  8 perfeitas, 6 tesouros, pesca estimada 1777 vs agricultura 3660, ledger 64/128.
- `OneHundredTwelveDayCycleCrossesSeasonsKeepsFishingLedgerAndSaveConsistent`:
  112 dias cruzando quatro estações e todos os climas; ouro 8203, 226/226 capturas,
  58 perfeitas, 25 tesouros, pesca estimada 9161 vs agricultura 6460, covos 91
  coletas/42 peixes, ledger 64/256.

### `tests/CCChaos.Engine.Tests/FishingBalanceTests.cs` (3 fatos)

- `MinigameCurvesMeasureDifficultyProfilesAndReactionDelay`: 32 seeds × 5 perfis ×
  dificuldades 1/3/5/7/10, controlador direto vs atraso de 48 ms; direto 740/800,
  atrasado 717/800; tempo médio 2,40 s (dif. 1) → 5,03 s (dif. 10).
- `SpeciesSelectionReflectsRegionSeasonWeatherDepthAndBaitBias`: 9 cenários × 2.000
  amostras, validade de filtros, presença de raros/especiais sazonais, efeito de
  `lureBait`, lixo+algas 31,3%.
- `TreasureBaitTackleAndCrabPotEconomicsSupportBalanceTargets`: tesouro 28,2% →
  40,2%; preços de compra/venda; valor esperado por lançamento (19,47–41,54 g);
  covos positivos após isca (3,40–6,41 g/dia; retorno 37,5–70,7 dias; 80% de sucesso).

## 4. Roteiro manual pendente (§16 — 20 passos)

Executar em save isolado (`./play --release -- --save-directory "$(mktemp -d
/tmp/opencode/phase30-manual-XXXXXX)"`), sem save pessoal:

1. Comprar/equipar a vara inicial (`bambooRod` no Armazém) e encontrar um ponto
   pescável no Grande Lago ou Lago Leste.
2. Carregar e lançar a linha (`UseTool`: LMB/C) observando o feedback textual de
   alcance/região/profundidade.
3. Aguardar a mordida e receber o feedback visual/sonoro disponível (não há áudio
   próprio de pesca; verificar o texto/estado de mordida).
4. Jogar o minijogo contra ao menos três comportamentos diferentes (smooth, mixed,
   dart e, se possível, sink/rise).
5. Capturar um peixe comum e outro difícil; conferir HUD/progresso/resultado.
6. Perder deliberadamente uma captura (fuga ou timeout); confirmar que o tesouro é
   descartado e os contadores/feedback correspondem.
7. Obter uma captura perfeita e conferir promoção de qualidade quando aplicável.
8. Conseguir oportunidade de tesouro e concluir/falhar corretamente (sobreposição e
   hold; descarte em fuga/timeout).
9. Capturar lixo e alga; confirmar coleta rápida e que lixo não é vendável.
10. Equipar/remover isca e boia no menu (`Espaço`/`Enter` ou clique), verificando
    ajuda do tooltip e consumo de isca ao lançar.
11. Visualizar tamanho, qualidade e recorde na captura/coleção.
12. Abrir a coleção (`E` → **Coleções** → **Peixes**) e confirmar descoberta,
    contagem, maior tamanho, melhor qualidade, região/método, resumo e ausência de
    sobreposição com o cabeçalho nas escalas de UI.
13. Comprar varas/iscas/acessórios/covo pela loja normal (`farm.store`), conferindo
    preços, saldo e estoque.
14. Enviar pescado à caixa de remessas e conferir regra D+1, resumo noturno e crédito
    (observando que peixe aparece na categoria `other` do resumo 29-B).
15. Vender diretamente apenas quando o canal permitir (Armazém/Vizinho comprador,
    sem lixo), incluindo peixe com qualidade.
16. Colocar covo (com covo selecionado + `UseTool` em água rasa adjacente), preparar
    com isca (`CheckAction`), dormir para processar, salvar/carregar e colher
    (`CheckAction`/RMB/X); confirmar idempotência e persistência.
17. Testar coleta de covo com inventário cheio: a pendência deve permanecer no covo
    e ser entregue com espaço.
18. Testar troca de mapa/cancelamento durante pesca/covo: estados não devem vazar
    entre cenas nem travar a transição diária.
19. Redimensionar janela, mudar escala de UI/zoom e confirmar que HUD, retângulos e
    texto do minijogo/coleção/covos permanecem legíveis e alinhados.
20. Conferir a arte provisória original `FishingIcons.png` em hotbar, inventário,
    coleção, remessa e HUD/minijogo, verificando que está registrada como `provisional`
    e que a arte final continua pendente do proprietário (`BLOCKED_OWNER_ASSET`). A
    arte provisória não deve ser tratada como definitiva nem substituir arte autoral
    sem autorização.

## 5. Limitações e critérios de aceite

- O roteiro manual acima **não foi executado** por humano/input físico. Existem **8
  capturas runtime reais** em `docs/phases/30/captures/` (HUDs de espera/mordida,
  minijogo com tesouro em 960×540 e 480×270, inventário 100/150%, coleção 100/75%)
  inspecionadas pelo agente; elas provam apenas estados estáticos de fixture e não
  substituem o roteiro manual.
- Testes headless não instanciam `DemoScene`/`DemoGame` (exigem `GraphicsDevice`);
  input físico/mouse/menu/áudio/UI permanecem dependentes da validação manual. O modo
  `--phase30-capture` usa relógio pausado, save temporário isolado e oculta dicas.
- Gate E é **PARTIAL** (lógica, minijogo, build, validação, smoke e capturas estáticas
  verificados; interação física gráfica não exercitada).
- Gate N tem os entregáveis do agente concluídos (atlas provisório original integrado
  em 128×64 com 30 ícones, fonte/preview, validação/testes e capturas runtime), mas
  permanece **NOT VERIFIED** quanto à aprovação estética/manual do proprietário; a
  arte final é **BLOCKED_OWNER_ASSET**. A arte provisória não substitui a arte final
  nem o aceite do proprietário.
- A Fase 30 só pode ser declarada aceita após revisão manual/visual do proprietário e
  fornecimento/aprovação da arte final; nenhuma tag, commit ou push foi feito e a
  Fase 31 não foi iniciada.
