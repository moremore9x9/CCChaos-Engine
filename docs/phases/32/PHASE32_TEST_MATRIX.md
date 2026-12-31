# Fase 32 — Matriz de teste e cobertura (28/12/2026)

## Execução real observada

Vide `/tmp/opencode/phase32-audit/baseline-core.log`:

| Configuração | Total | Passaram | Falharam | Pulados | Duração |
|---|---:|---:|---:|---:|---|
| Debug | 1.895 | 1.895 | 0 | 0 | 34 s 503 ms |
| Release | 1.895 | 1.895 | 0 | 0 | 30 s 235 ms |

Projetos de teste:

- `tests/CCChaos.Engine.Contracts.Tests` — referencia **somente** `CCChaos.Engine`;
  executou antes de `CCChaos.Engine.Tests` nas duas configurações (passou em ~2,4 s
  Debug e ~2,3 s Release).
- `tests/CCChaos.Engine.Tests` — referencia `CCChaos.Engine` e `CCChaos.Game`; concentra
  os casos de Game/integração.

## Inventário estático

- `tests/CCChaos.Engine.Tests`: 129 arquivos `.cs`, 1.236 atributos `[Fact]`/`[Theory]`.
- `tests/CCChaos.Engine.Contracts.Tests`: 7 arquivos `.cs`, 56 atributos
  `[Fact]`/`[Theory]`.
- Total de atributos 1.292 (cada `[Theory]` expande em múltiplos casos; total executado
  real 1.895).
- Sem `TODO`/`FIXME`/`HACK`/`XXX` em `tests/`.

## Cobertura por domínio (busca por referências de classe em `tests/`)

Contagem = número de arquivos distintos de teste que mencionam o símbolo; é um mapa de
proximidade, não prova de cobertura por ramo.

| Domínio / componente | Arquivos de teste que citam | Observação |
|---|---:|---|
| `Inventory` | 46 | Cobertura ampla de inventário/slots/transações |
| `DemoSaveData` | 31 | Save/validação/migração em múltiplas integrações |
| `JsonSaveStore` | 23 | Store versionado/atômico |
| `GameCalendar` | 17 | Calendário/transições |
| `Wallet` | 16 | Economia/carteira |
| `ValleyWeather` | 14 | Clima via calendário/atmosfera/fases |
| `SimulationClock` | 12 | Relógio/ticks |
| `ForagingSession` | 10 | Sessão de forragem |
| `DayTransitionRunner` | 10 | Transição diária |
| `CommerceService` | 7 | Comércio |
| `ForagingCatalog` / `ForagingSaveData` | 7 / 7 | Catálogo/persistência de forragem |
| `PresentationLayout` | 7 | Layout/apresentação |
| `DeterministicRandom` | 6 | RNG determinístico |
| `DemoGame` | 6 | Integrações pontuais |
| `ShippingSession` | 4 | Remessa |
| `DemoScene` | 4 | Cenas/integrações |
| `TileGridQuery` | 3 | Inclui 3 testes Engine-only de alcançabilidade |
| `Camera2D` / `ActionInput` / `SceneManager` | 8 / 3 / 3 | Câmera/entrada/cenas |
| `DayTransitionPlanner` / `InventoryEdit` / `EconomyTrading` / `NpcRoster` | 2 cada | Regras pontuais |
| `SimulationScheduler` | 2 | Agendamento |
| `SimulationPauseController` / `ContainerTransaction` / `GameplayInputGate` / `SaveMigrationGuard` / `ForagingContentValidator` / `ScreenFade` / `ParticlePool` / `SceneEffects` | 1 cada | Contratos/efeitos |
| `ForagingTransaction` | 0 | Possivelmente exercitado via `ForagingSession`/testes de forragem; não referenciado diretamente |
| `SpriteRenderer` | 0 | Depende de `GraphicsDevice`; coberto por layout/snap headless + smoke/captura |

## Lacunas e próximos testes candidatos (não executados)

- Ausência de teste dedicado de `ForagingTransaction` (se confirmado que os testes de
  `ForagingSession` não cobrem cursor/inventário cheio diretamente).
- `SpriteRenderer` sem teste de contrato GPU; manter orçamento de validação via
  `PresentationLayout`/`UiRasterSnap`/smoke e captura, sem tentar GraphicsDevice headless.
- Medição de alocação em `Draw`/`Update` por cenário (hoje só há smoke com saída
  agregada; ver F32-002/F32-003/F32-006).
- Testes de limite de tamanho do `JsonSaveStore` (payload no limite/acima do limite,
  arquivo existente preservado) para F32-004.

## Validações além dos testes executadas

- `dotnet build CCChaos.sln` Debug/Release: 0 warnings/0 erros.
- `--validate-content src/CCChaos.Game` Release: 0 erros/0 avisos.
- Dois smokes Release isolados com descarte 0/0/0 e rc=0.
- `grep` de fronteira Engine→Game sem ocorrências; `git diff --check` antes de fechar a
  entrega documental.

## Atualização após Auto Run (28/12/2026)

- **Execução real** (logs `/tmp/opencode/autorun-test-debug.log` e
  `autorun-test-release.log`): **1.900/1.900** testes em Debug (32 s 262 ms) e Release
  (31 s 722 ms), 0 falhas/0 skips.
- **Novos casos (+5 em relação à linha de base):**
  - `PlayerAutoRunTests` (`Theory`, 4 casos): `DemoScene.CalculateMoveSpeed` nas quatro
    combinações de `AutoRun`/`Sprint`, preservando a escala de energia.
  - `PlayerMenuTests.LegacyPreferencesDefaultToAutoRunAndExplicitValueRoundTrips`
    (`Fact`): `title-options.json` legado sem `autoRun` carrega ligado; valor `false`
    faz round-trip e `IsValid`.
  - `TitleIntegrationTests.TitleTranslationHasNoDuplicateOrPartialDictionaries`: duas
    asserções novas para `MenuAutoRun` pt-BR (`Corrida automática`) e en (`Auto Run`),
    sem novo atributo de teste.
- **Inventário estático atualizado:** `tests/CCChaos.Engine.Tests` tem 1.238 atributos
  `[Fact]`/`[Theory]` (1.236 + 2) e `tests/CCChaos.Engine.Contracts.Tests` tem 56; total
  1.294 atributos. A seção histórica acima permanece como snapshot da auditoria inicial.
  `DemoScene`/`PlayerMenuPreferences` passam a ser exercitados diretamente pelos novos
  casos; F32-007 (cobertura esparsa) não é fechado por esta entrega.

## Atualização após HUD vertical de estamina/vida (28/12/2026)

- **Execução real:** **1.901/1.901** testes em Debug e Release, 0 falhas/0 skips
  (Debug 35 s 244 ms; Release 24 s 868 ms; log Release
  `/tmp/opencode/stamina-test-release.log`).
- **Casos (+1 em relação ao Auto Run):**
  - `DemoHudLayoutTests.VerticalMetersMoveAboveHotbarWhenBottomRightWouldOverlapAtHighScale`
    (`Fact`): em 320×180 valida os retângulos `(290,88,12,54)` e `(304,70,12,72)` e
    ausência de sobreposição com a hotbar.
  - `DemoHudLayoutTests` e `CombatEncounterTests` tiveram expectativas horizontais
    substituídas pela geometria vertical (largura 12, alturas 54/72, base alinhada,
    gap 2, margem direita 4, contenção e não sobreposição em 320×180/480×270/720×405).
- **Limite:** o desenho GPU não tem teste de contrato próprio; a validação visual foi
  auxiliada por captura isolada, sem substituir revisão do proprietário.

## Atualização após leitura ao pairar sobre estamina/vida (28/12/2026)

- **Execução real:** **1.907/1.907** testes em Debug e Release, 0 falhas/0 skips
  (Debug 34 s 795 ms; Release 25 s 831 ms; logs
  `/tmp/opencode/hover-test-release.log` e `hover-build-release.log`).
- **Casos (+6 em relação ao HUD vertical):**
  - `DemoHudLayoutTests.PlayerMeterHitTestDetectsOnlyVisibleBarBounds` (`Fact`):
    barras visíveis, vida oculta, bordas, vão de 2 px e fora dos limites.
  - `DemoHudLayoutTests.PlayerMeterReadoutSitsLeftOfVisibleBarsNearTheirTop` (`Fact`):
    posição à esquerda da barra/coluna visível, offset vertical e argumentos inválidos.
  - `DemoHudLayoutTests.PlayerMeterReadoutTracksBarsAboveHotbarAtHighScale` (`Fact`):
    leitura em 320×180 acompanha as barras acima da hotbar sem sobreposição.
  - `DemoPlayerMeterTooltipTests` (`3 Facts`): energia `atual/máximo` truncada e
    máximo arredondado; energia negativa vira `0/270`; vida limitada a `0..máximo`.
  - `DemoHudLayoutTests` existente ganhou asserções de contenção/não sobreposição das
    leituras de energia e vida em 480×270.
- **Limite:** o desenho do texto em si não tem teste GPU; a confirmação visual do
  hover permanece do proprietário.

## Atualização após colapso de energia e snapshot opcional (28/12/2026)

- **Execução real:** **1.911/1.911** testes em Debug (48 s 249 ms) e Release
  (26 s 990 ms), 0 falhas/0 skips; logs `/tmp/opencode/collapse-test-debug.log` e
  `/tmp/opencode/collapse-test-release.log`.
- **Casos (+4 em relação ao hover):**
  - `DeveloperPanelStateTests.MissingOptionalTransitionSnapshotDoesNotBlockMandatoryCollapse`
    (`Fact`): snapshot desabilitado não tenta captura; falha de captura devolve a
    mensagem, não bloqueia colapso obrigatório (`voluntarySleep: false`) e bloqueia sono
    voluntário (`voluntarySleep: true`).
  - `DeveloperPanelStateTests.ValidTransitionSnapshotIsPreservedAndUnexpectedFailuresPropagate`
    (`Fact`): snapshot válido é preservado sem falha; exceção inesperada não é engolida.
  - `DayTransitionTransactionTests.EnergyCollapseAtOrBelowThresholdPublishesWakeAndPendingShippingSummary`
    (`Theory`, `-15f` e `-16.5f`): colapso antes de 26:00 publica candidato no dia
    seguinte, energia de despertar > 0 calculada, exaustão limpa, remessa vendida e
    `ShippingSummary` pendente validado contra preços/catálogo.
- **Limite:** a chamada real `DemoGame.TryStartDayTransition` sob `--dev-tools` não tem
  harness gráfico interativo neste teste; a política de snapshot e a transação do
  runner são verificadas diretamente, e a confirmação do fade/dia/resumo em
  `./play` permanece do proprietário.

## Atualização após repetição contínua ao segurar UseTool (28/12/2026)

- **Execução real:** **1.916/1.916** testes em Debug (30 s 046 ms) e Release
  (30 s 331 ms), 0 falhas/0 skips; logs `/tmp/opencode/hold-test-debug.log` e
  `/tmp/opencode/hold-test-release.log`.
- **Casos (+5 em relação ao colapso):**
  - `ToolUseHoldTests.ArmedHoldNeedsRepeatableImpactAndAvailableMouseTarget`
    (`Fact`): sem impacto repetível ou alvo de mouse disponível não repete; impacto
    repetível + alvo disponível com mouse liberado retorna `true`.
  - `ToolUseHoldTests.KeyboardHoldUsesDirectionalTargetAndIgnoresPointerBlock`
    (`Fact`): hold de teclado depende do alvo direcional e ignora bloqueio do ponteiro.
  - `ToolUseHoldTests.ReleaseSelectionChangeAndResetDisarmTheHold` (`Fact`): soltar,
    trocar item ou `Reset` desarmam.
  - `ToolUseHoldTests.NewSwingClearsRepeatableUntilItsOwnImpact` (`Fact`): novo
    `Arm` limpa `CanRepeat` até o impacto do próprio golpe.
  - `ToolUseHoldTests.HeldInputStartsNextSwingAfterCompletionOnlyWhenImpactWasRepeatable`
    (`Fact`): integra `ToolActionState` (475 ms) e verifica que um hold pressionado só
    inicia o próximo golpe após a conclusão de um impacto repetível e para quando o
    impacto seguinte não é repetível.
- **Limite:** `DemoScene`/`DemoGame` não são instanciados nos testes headless; a
  integração de tela e a confirmação manual do clique/tecla segurados em `./play`
  permanecem `NOT VERIFIED` e do proprietário. F32-007 (cobertura esparsa) permanece
  aberto.

## Atualização após janela de dicas apenas sob preferência (28/12/2026)

- **Execução real:** **1.917/1.917** testes em Debug (34 s 936 ms) e Release
  (28 s 250 ms), 0 falhas/0 skips; logs `/tmp/opencode/hint-test-debug.log` e
  `/tmp/opencode/hint-test-release.log`.
- **Caso (+1 em relação ao hold):**
  - `DemoUiStateTests.HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`
    (`Fact`): `ShouldShowHintStrip` é falso com a preferência desligada; verdadeiro
    somente com `ShowDiagnosticsAndHints` ativo e sem menu/prompt de sono/painel de
    desenvolvedor; volta a falso ao abrir menu ou prompt, ao sinalizar painel aberto e
    ao desligar a preferência.
- **Limite:** `DemoGame.Draw` não é executado nos testes headless; o desenho real da
  faixa e a confirmação visual em `./play` permanecem `NOT VERIFIED`. A condição de
  desenho foi centralizada em `DemoUiState.ShouldShowHintStrip` e usada diretamente
  por `DemoGame.Draw`. F32-007 permanece aberto.

## Atualização após hotbar dinâmica, Travar barra de ferramentas e HUD superior (28/12/2026)

- **Execução real:** **1.930/1.930** testes em Debug (39,01 s) e Release (28,83 s),
  0 falhas/0 skips. Builds Debug/Release 0 warnings/0 erros.
- **Casos (+13 em relação à janela de dicas):**
  - `DemoHotbarPlacementTests` (novo; 5 fatos + `Theory` de 4 casos de escala/estado):
    `ShouldRaise`/histerese, lock nunca sobe, `RaisedBounds` no topo (`y = 4` sem HUD;
    `y = 76`/`105` sob cabeçalho/diagnósticos), `TopHudOffsetY` (15 na barra elevada
    sem cabeçalho, 0 nos demais casos, ouro deslocado `(424,58,48,16)`), encaixe sem
    sobreposição em 75/100/125/150% e estados de dicas/diagnósticos, e `Opacity` da
    barra travada (fora 1, cobrindo 0,35, parcial e ao lado).
  - `DemoUiStateTests`: hotbar elevada em `(93,4,294,30)` com origem `(97,8)` e clique
    selecionando o slot 5, retorno à base; toolbar travada permanece na base com fade.
  - `DemoUiPointerTests`: hotbar elevada consome `(100,10)`, `(93,4)` e `(386,33)` e
    libera a região antiga da base `(100,240)` e o topo acima `(100,3)`.
  - `PlayerMenuTests`: preferência legada sem `lockToolbar` carrega `false` e
    round-trip de `true` persiste; `IsValid` preservado.
  - `TitleIntegrationTests`: `MenuLockToolbar` em pt-BR/en
    (`Travar barra de ferramentas` / `Lock Toolbar`).
- **Limite:** `DemoGame`/`DemoScene` não são instanciados nos testes headless; a
  subida visual em `./play`, o fade e o deslocamento real de relógio/ouro permanecem
  `NOT VERIFIED` e do proprietário. F32-007 permanece aberto.

## Atualização após saída automática de construções por contato (28/12/2026)

- **Execução real:** **1.930/1.930** testes em Debug (33,191 s) e Release (28,187 s),
  0 falhas/0 skips; builds Debug/Release 0 warnings/0 erros (27,64 s / 20,47 s). A
  contagem não mudou: os 4 Fatos de `TransitionInteractionTests` foram reescritos.
- **Casos alterados:**
  - `TransitionInteractionTests.EntranceDoorsRequireInteractionAndInteriorExitsAreContactOnly`:
    entradas `toFarmhouse`/`toGreenhouse` seguem `RequiresInteraction = true`;
    saídas `toFarm` da casa `(15*16,20*16)` e da estufa `(9*16,14*16)` passam a
    `false`; retorno do bosque segue `true`.
  - `HouseEntranceUsesCheckActionWhileInteriorExitTriggersOnContact`: entrada por
    `Find`/CheckAction; `TriggersOnContact` na saída (linhas 20/16), `Find` nulo na
    saída inclusive mirando os tiles; linha 20 livre, paredes laterais sólidas, spawn
    `start` fora da saída e `houseDoor` fora da entrada.
  - `GreenhouseEntranceUsesCheckActionWhileInteriorExitTriggersOnContact`: entrada por
    `Find`/CheckAction; `TriggersOnContact` em `(9,14)`/`(10,14)`, `Find` nulo na saída
    e mirando os tiles; tiles livres, spawn `start` fora da saída e `greenhouseDoor`
    fora da entrada.
  - `FarmSouthEcologyExitIsContactOnlyAndDoesNotRespondToCheckAction`: saída sul por
    contato, `Find` nulo; retorno do bosque interativo e fora da chegada.
  - `ContentStructureTests` e `GreenhouseMapTests`: asserções das saídas `toFarm` da
    casa/estufa passam a `false`; entradas da Farm seguem `true`.
- **Limite:** `DemoScene`/`DemoGame` não são instanciados nos testes headless; o contato
  durante o movimento real, o fade out/in visual e a chegada ao spawn externo em
  `./play` permanecem `NOT VERIFIED` e do proprietário. O helper puro
  `TriggersOnContact` e as regiões autoradas estão cobertos. F32-007 permanece aberto.

## Casa compacta, arte provisória e revisão `phase32-1` (28/12/2026)

- `ContentStructureTests.MapDefinitionReadsCurrentMapsWithoutGraphics`: casa com
  `contentRevision=phase32-1`, 12×11, `start` `(48,96)`, `SleepPoint`/`wake`
  `(144,128)`, `ForecastPoint` `(40,56)`, TV sólida em `(2,3)` com vizinhos livres,
  linha de visão com `allowSolidTarget` e obstáculo extra em `(3,3)`, cama 16×32 em
  `(160,112)` sólida em `(10,7)`/`(10,8)`, mesa/cadeira/planta e Overhang.
- `TransitionInteractionTests`: saída da casa em `(3*16,9*16)`/`(4*16,9*16)` por contato,
  parede sólida em `(2,9)`/`(5,9)`, `Find` nulo na saída e `start` fora da região.
- `BedInteractionTests`: cama vertical encontrada pelo ID estável; interação pelos lados
  livres `(144,128)`, `(168,96)` e `(144,112)` com colisão/linha de visão reais; alvo de
  mira fora do footprint; sono/alcance/fallback legado preservados.
- `NpcScheduleTests`: portal/chegada da casa em `(3,6)` e tiles `(3,9)`, `(3,10)`,
  `(4,9)`, `(4,10)`; agenda ativa/inativa e restauração em tiles livres `(6,5)`/`(4,5)`.
- `DemoSaveValidationTests`: aceita save no spawn novo; revisões antigas reconciliam
  atores/objetos da casa (inválidos → `start`, objeto antigo realocado, objeto válido
  preservado, ticks preservados); sem espaço gera `InvalidDataException`; `phase29-2`
  não sintetiza NPCs; revisão atual com coordenadas antigas continua rejeitada;
  `phase29-1`/`phase25-1` mantêm a síntese de NPCs.
- `SaveMigrationTests`: `TravelerOnlyContentRevision` aceita com/sem baús; `phase29-1`
  adiciona apenas itinerant; legado já em `farmhouse` reconcilia posição/objeto ao
  `start`; validação de conteúdo e `Validate` continuam rejeitando saves atuais
  inválidos.
- **Resultado:** **1.935/1.935** testes em Debug e Release, 0 falhas/0 skips; build
  Debug/Release 0 warnings/0 erros; `--validate-content` 0/0; smoke Release isolado
  rc=0 (`426 updates, 180 frames`, descarte 0/0/0, iluminação 0). Limite: confirmação
  visual/manual em `./play` `NOT VERIFIED`; F32-007 permanece aberto.

## Cartão superior do HUD (28/12/2026)

- `HudCardAtlasTests` (3 fatos, novos): contrato 128×32/16 células/16 frames;
  `Cell` no grid 16 com rejeição de -1/16 e célula 15 em `(112,16)`; mapeamento de
  `WeatherKind` (5 climas) e `SeasonIndex` (4 estações) com rejeição de inválidos.
- `DemoHudLayoutTests`: cartão padrão 100% em `(328,21,148,48)`, dentro da tela e sem
  sobrepor hotbar/saúde/energia; expansão dinâmica para data longa/ouro alto; em 150%
  sem offset `(168,21,148,48)` e com offset 17 `(140,38,148,48)` recuando para
  `health.Left - 2`; rejeição de larguras negativas/cartão sem espaço; theory de
  escalas 75–150% mantém o cartão dentro da tela e separado dos controles.
- `DemoHotbarPlacementTests`: `TopHudOffsetY` = 17 em 480×270 com hotbar elevada e 0
  nos demais casos; cartão deslocado em `(328,38,148,48)` não sobrepõe hotbar nem
  barras; theory de escalas preserva encaixe.
- `DemoUiStateTests`: `TopHudOffsetY == 17`; ponteiro inalterado
  (`DemoUiPointerTests` sem mudanças, o cartão não consome cliques).
- `ContentValidatorTests.HudCardAtlasDimensionsMustMatchTheContract`: copiar PNG
  128×64 sobre `HudCard.png` no fixture gera um único diagnóstico em
  `Content/Content.mgcb`, nome `hudCard`, mensagem com `128x64` e requisito `128×32`.
- **Resultado:** **1.940/1.940** testes em Debug e Release, 0 falhas/0 skips; builds
  Debug/Release 0 warnings/0 erros; `--validate-content` 0/0; captura Release isolada
  rc=0 (12 PNGs); smoke Release isolado rc=0 (`189 updates, 180 frames`, descarte
  0/0/0, iluminação 0). Limites: confirmação visual/manual em `./play`
  `OWNER_VISUAL_REVIEW = NOT VERIFIED`; F32-007 permanece aberto.

## Itens do inventário jogados no chão (29/12/2026)

- `DroppedItemTests` (novo, 13 casos): `AddAdvanceAndRemoveKeepAreasIndependentAndIdsUnique`
  (áreas/IDs únicos, avanço de idade e remoção); `CaptureAndRestoreRoundTripIdentityPositionStackAndQuality`
  (round-trip por Farm e Farmhouse, ID e sequência preservados); `RestoreRejectsUnknownProtectedOverstackedOrInvalidQualityItems`
  (teoria com 6 rejeições: item desconhecido, mochila, hoe, bambooRod, estoque acima do
  máximo e qualidade inválida); `ValidateSaveStructureRejectsMalformedDroppedItemData`
  (dados malformados); `DropTileSelectionPrefersFacingWithDeterministicFallbacks`;
  `CollectNearRespectsDelayRadiusQualityAndPartialCapacity`; `CollectNearLeavesRemainderWhenInventoryIsPartiallyOrFullyFull`;
  `ItemDroppedUnderPlayerWaitsUntilPlayerLeavesPickupRadius` (pilha sob o jogador só
  recolhe depois de sair do raio uma vez).
- `PlayerMenuTests` (+6 casos): `DropTakesHeldStackCommitsTheSlotAndPreservesQuality`;
  `DropProtectsSingleSlotItemsAndKeepsThemHeld` (teoria hoe/starterSword/bambooRod);
  `DropCannotCommitAStaleRevisionAndLeavesInventoryUntouched`;
  `LayoutClassifiesOutsidePointsAndKeepsMenuChromeInteractive`.
- `DemoSaveValidationTests` (+1 caso): `AcceptsValidDroppedItemsAndRejectsInvalidAreaOrBounds`
  (área desconhecida e coordenadas fora dos limites do mapa).
- **Resultado:** builds Debug/Release 0 warnings/0 erros; suíte **1.985/1.985** em
  Debug e Release, 0 falhas/0 skips; `--validate-content` 0/0; smoke Release isolado
  rc=0 (`189 updates, 180 frames`, descarte 0/0/0, iluminação 0).
- **Limites:** os testes cobrem domínio, save, edição de inventário e geometria do
  menu sem `GraphicsDevice`/`DemoScene`; o gesto físico de arrastar/soltar, o desenho
  8×8 com sombra/salto e a coleta visual em `./play` permanecem `NOT VERIFIED` e do
  proprietário. F32-007 permanece aberto.

## Notificações de item recebido no HUD (29/12/2026)

- `PickupNoticeTests` (novo, 5 casos): inclusão de item com nome, quantidade,
  `QuantityText`, permanência de 3,5 s, opacidade e escala inicial do ícone;
  mesclagem do mesmo `ItemId` somando quantidade, reiniciando tempo/opacidade e
  preservando a posição; permanência completa, fade de 0,02 por atualização e remoção
  em transparência negativa; rejeição de tempo negativo e `TimeSpan.Zero` como no-op;
  limpeza e rejeição de item/nome nulos ou vazios e quantidade zero/negativa.
- `DemoHudLayoutTests` (+1 fato e teoria de 16 escalas): base em `y=208`/limite 232,
  4 linhas visíveis em 480×270, largura máxima 442, texto máximo 406, retângulos por
  linha dentro da tela e sem sobrepor hotbar, dica, cabeçalho com ou sem diagnósticos,
  vida e energia; rejeição de linha/ largura fora dos limites; teoria 75–150% (passo
  de 5) garante ao menos uma linha, largura mínima, texto positivo e ausência de
  sobreposição entre linhas e regiões do HUD.
- `AtmosphereTests` atualizado: os 10 construtores de `SceneEffects` deixam de passar
  textos de coleta e `Pickup(origin)` usa a nova assinatura sem quantidade; o contrato
  de partículas e determinismo permanece coberto.
- **Resultado:** builds Debug/Release 0 warnings/0 erros; suíte **2.007/2.007** em
  Debug e Release, 0 falhas/0 skips; `--validate-content src/CCChaos.Game` Release 0
  erros/0 avisos; smoke Release isolado rc=0 (`240 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `git diff --check` limpo.
- **Limites:** os testes cobrem o feed, a geometria e o contrato de efeitos sem
  `GraphicsDevice`/`DemoScene`; a aparência final das caixas, o encaixe visual em
  `./play`, o fade e a escala do ícone em execução permanecem `NOT VERIFIED` e do
  proprietário. F32-007 permanece aberto.

## Itens no chão sem sobreposição e texto das notificações nítido (29/12/2026)

- `DroppedItemTests.DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems`:
  confirma que `OccupiesTile` consulta somente a área informada, rejeita tile ocupado
  pelo primeiro drop, escolhe um segundo tile livre e distinto para a queda seguinte e
  lança `ArgumentOutOfRangeException` para `tileSize` não positivo.
- **Resultado:** builds Debug (8,41 s) e Release (10,43 s) 0 warnings/0 erros; suíte
  **2.008/2.008** em Debug e Release, 0 falhas/0 skips; `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado rc=0 (`217 updates,
  180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
- **Limites:** o teste cobre a escolha de tiles e a ocupação sem `GraphicsDevice`; a
  confirmação visual de dois sprites 8×8 separados no chão e do nome nítido nas
  notificações em `./play` permanece `NOT VERIFIED` e é do proprietário. F32-007
  permanece aberto.

## Janela de compra no estilo do Stardew Valley, aba única e inventário no rodapé (29/12/2026)

- `CommerceMenuLayoutTests` (atualizado): cobre 480×270, 320×200, 320×180 e 800×600
  com `InventoryCount` 12 (e 24/36 no teste de inventário sempre visível); valida painel
  de ofertas acima do inventário, `Close`/`BuyTab` única/`Title`/`Status`/`Detail`/
  `Feedback`, `InventoryPanel` colado ao rodapé e `GoldBox` à esquerda, sem sobreposição
  ou saída da tela; `OfferRowMetrics` (480/800 = pitch 34/ícone 32/escala 1,5; 320×200 =
  26/25/1,25; 320×180 = 21/20/1,25); `InventorySizes` (pitch 20 em 320×180/320×200 e 28
  em 480×270/800×600); `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows` (barra só com
  overflow); `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` (12/24/36 slots em 12
  colunas, pitch, célula, `InventorySlotAt` sempre ativo e rejeições de índice/posição);
  ausência de `Selling`, `SellTab`, `FooterClose`, `TabAt`, `InventoryLabel` e
  `DetailFirst`/`DetailSecond`.
- `BackpackUpgradeTests` (atualizado): `CommerceViewports` inclui 320×180;
  `ExpandedCommerceInventoryFitsAndHitTestsAtEveryCapacity` confirma que cada slot
  cabe em `InventoryPanel`, que o painel não sobrepõe `Panel`/`Close`/`BuyTab`/`GoldBox`
  e que o layout acompanha 12/24/36 slots.
- **Resultado:** builds Debug (2,94 s) e Release (2,70 s) 0 warnings/0 erros; suíte
  **2.014/2.014** em Debug e Release, 0 falhas/0 skips; `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/commerce-smoke-20261229-YcVGsA` rc=0 (`189 updates,
  180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
- **Limites:** os testes cobrem geometria pura, hit testing, capacidades e ausência de
  símbolos/abas antigos sem `GraphicsDevice`/`DemoScene`; a aparência/encaixe do painel,
  caixa de ouro, ajuda contextual, repetição do botão direito e venda em `./play`
  permanecem `NOT VERIFIED` e são do proprietário; o smoke não exercita o modal. F32-007
  permanece aberto.

## Refino do modal de compra: painel compacto sem abas, sem estoque/limite visível e sem legenda inferior (29/12/2026)

- `CommerceMenuLayoutTests` (atualizado): cobre 480×270, 320×200, 320×180 e 800×600
  com `InventoryCount` 12 (e 24/36 nos testes de inventário/compactação); valida painel
  compacto acima do inventário, `Close`/`Title`/`Status`, ausência reflexiva de
  `BuyTab`/`Detail`/`Feedback`/`TabWidth`/`TabHeight`/`BuyTabIndex`
  (`WindowHasNoTabOrBottomDetailAndHelpRegions`), `InventoryPanel` colado ao rodapé e
  `GoldBox` à esquerda, sem sobreposição ou saída da tela; `OfferRowMetrics` atualizado
  (480/800 = pitch 34/ícone 32/escala 1,5; 320×200 = 33/32/1,25; 320×180 = 28/27/1,25);
  `InventorySizes` (pitch 20 em 320×180/320×200 e 28 em 480×270/800×600);
  `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows` (barra só com overflow);
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` (12/24/36 slots em 12 colunas,
  pitch, célula, `InventorySlotAt` sempre ativo e rejeições de índice/posição); teoria
  `CompactPanelAdaptsVisibleRowsAboveExpandedInventory` (320×180 com 12/24/36, 320×200
  com 36, 480×270 com 36 → 3 linhas/pitch 24, 4/23, 4/34); ausência de `Selling`,
  `SellTab`, `FooterClose`, `TabAt`, `InventoryLabel` e `DetailFirst`/`DetailSecond`.
- `BackpackUpgradeTests` (atualizado): `CommerceViewports` inclui 320×180;
  `ExpandedCommerceInventoryFitsAndHitTestsAtEveryCapacity` confirma que cada slot
  cabe em `InventoryPanel`, que o painel não sobrepõe `Panel`/`Close`/`GoldBox`
  (a asserção de `BuyTab` foi removida) e que o layout acompanha 12/24/36 slots.
- **Resultado:** builds Debug (34,19 s) e Release (20,33 s) 0 warnings/0 erros; suíte
  **2.020/2.020** em Debug (35,75 s) e Release (33,42 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0
  (`275 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Logs em `/tmp/opencode/commerce-refine-*.log`.
- **Limites:** os testes cobrem geometria pura, hit testing, capacidades, ofertas
  esgotadas omitidas pela lógica de montagem da lista (`AddBuyEntry`/`RefreshCommerceEntries`
  não testados diretamente com `DemoGame` sem `GraphicsDevice`) e ausência de
  símbolos/abas/legenda antigos; a aparência/encaixe do painel compacto, tooltip,
  feedback no cabeçalho, caixa de ouro, repetição do botão direito e venda em `./play`
  permanecem `NOT VERIFIED` e são do proprietário; o smoke não exercita o modal. F32-007
  permanece aberto.

## Lançamento de pesca com barra de carga e mordida por timing (29/12/2026)

- **Novo `FishingCastTests` (8 fatos):** `FishingConfigUsesStardew800MsBiteWindow`
  (`fishing.json` com `BiteWindowSeconds == 0.8`), `PowerMeterRisesAndFallsOverTwoSecondCycle`
  (0→1→0 em 2 s, ciclo completo e duração negativa), `MaxPowerRequiresMoreThan99Percent`
  (0,99 falso; 0,9901/1 verdadeiro), `DistanceTilesUsesMinimumTwoAndRoundsNearest`
  (mínimo 2, arredondamento, alcance 0/1/2/3/4/5, clamps), `BobberShakeIsDeterministicBoundedAndAdvancesEach50Ms`
  (mesmo passo <50 ms, mudança em 50 ms, 40 passos em -1..1, repetível),
  `PowerCastUsesChargeDistanceAndRequiresExactWaterLanding` (água/lago em
  `(15,48)` ao sul com forças/alcances; falha para alcance 0, direção diagonal, terra
  e mapa desconhecido), `CastDirectionUsesAimedWaterProjectionWithFacingFallback`
  (clique na água projeta eixo, fallback para facing, alvos fora de alcance/terra,
  alcance 0 e facing inválido) e `RecurringBiteRollsStayDeterministicAndRespectRules`
  (seeds por índice/canal, repetibilidade, faixa 2,2–4,8 s com multiplicadores e
  clamps 0,25–4, mínimo 0,5 s).
- **Resultado real:** builds Debug/Release 0 warnings/0 erros; suíte **2.031/2.031**
  em Debug e Release, 0 falhas/0 skips; `--validate-content` 0/0; smoke Release isolado
  rc=0 (`193 updates, 180 frames`); captura `--phase30-capture` isolada rc=0
  (`92 updates, 9 frames`, 9 PNGs); `git diff --check` limpo.
- **Limites:** os testes cobrem regras puras, resolução de mapa e configuração; não
  há teste com `DemoScene`/`GraphicsDevice` para o loop de input charge/release,
  desenho da barra/bóia/`!`, áudio ou minijogo em tela. A revisão visual/interativa
  manual permanece `NOT VERIFIED`; as capturas 09 e 02 foram inspecionadas apenas
  como imagens estáticas. F32-007 permanece aberto.

## Corte de encerramento da Fase 32 (31/12/2026)

- **Resultado real:** builds Debug/Release 0 warnings/0 erros; suíte **2.036/2.036**
  em Debug e Release (0 falhas/0 skips); `--validate-content src/CCChaos.Game` 0/0;
  `--phase31-capture` Release isolado rc=0 (15 PNGs, 446 updates/15 frames, descarte
  0/0/0); `git diff --check` limpo.
- **Encerramento:** por solicitação explícita do proprietário, a Fase 32 foi encerrada
  em 31/12/2026 com commit, tag anotada `phase-32` e push de `main`/tag para `origin`;
  revisão manual/interativa permanece `NOT VERIFIED` e Fases 33+ não foram iniciadas.
