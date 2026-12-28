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
