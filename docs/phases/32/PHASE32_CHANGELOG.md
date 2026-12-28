# Fase 32 — Changelog

## Entrega inicial — auditoria e linha de base (28/12/2026)

### Criado

- `docs/phases/32/PHASE32_REPORT.md`
- `docs/phases/32/PHASE32_BASELINE_REPORT.md`
- `docs/phases/32/PHASE32_ARCHITECTURE_REVIEW.md`
- `docs/phases/32/PHASE32_FINDINGS.md`
- `docs/phases/32/PHASE32_TEST_MATRIX.md`
- `docs/phases/32/PHASE32_RUNTIME_VALIDATION.md`
- `docs/phases/32/PHASE32_CHANGELOG.md`

### Atualizado

- `docs/PROGRESS.md`: nova seção datada no topo registrando a linha de base e a auditoria
  inicial da Fase 32; histórico anterior preservado.
- `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`: ponteiros de estado atual
  atualizados para registrar o início da Fase 32 como revisão contínua (F32-001),
  preservando o planejamento e o histórico datados.
- `docs/README.md`: índice da subpasta `phases/32/`.
- `.omo/state.md` (ignorado pelo Git): estado da sessão atualizado para a Fase 32.

### Não alterado

- Nenhum arquivo em `src/`, `tests/`, `Content/`, `Data/`, `scripts/` ou arte.
- Nenhum save pessoal, nenhuma operação Git mutável (sem stage, commit, tag, push,
  reset, clean, checkout/switch, rebase, merge, cherry-pick ou branch).

### Verificação desta entrega

- Edição exclusivamente documental; build/testes não são afetados pelo conteúdo.
- `git diff --check` executado antes da entrega.
- Evidências de baseline em `/tmp/opencode/phase32-audit/` (não rastreadas).

## Segunda entrega — Corrida automática (Auto Run) (28/12/2026)

### Adicionado

- `tests/CCChaos.Engine.Tests/PlayerAutoRunTests.cs` (Theory com 4 combinações de
  `DemoScene.CalculateMoveSpeed` incluindo escala de energia).

### Alterado (código, conteúdo e testes)

- `src/CCChaos.Game/Persistence/PlayerMenuPreferences.cs`: propriedade `AutoRun` (`init`,
  default `true`) fora do construtor posicional.
- `src/CCChaos.Game/Presentation/UI/Title/TitleText.cs` e
  `src/CCChaos.Game/Content/Localization/title-text.json`: `TitleKey.MenuAutoRun`
  ("Corrida automática" / "Auto Run").
- `src/CCChaos.Game/Presentation/UI/PlayerMenu/DemoGame.PlayerMenu.cs`: linha na aba
  Opções entre `MenuSnow` e `MenuControls`, alternância/persistência, cache e refresh.
- `src/CCChaos.Game/DemoGame.cs` e `src/CCChaos.Game/Gameplay/DemoScene.cs`: callback
  `AutoRunEnabled` e `CalculateMoveSpeed` (`running = autoRun != sprintHeld`).
- `src/CCChaos.Game/Content/Data/settings.json`: instrução `Shift: correr/andar`.
- `tests/CCChaos.Engine.Tests/PlayerMenuTests.cs`: persistência legada/round-trip de
  `AutoRun`.
- `tests/CCChaos.Engine.Tests/TitleIntegrationTests.cs`: traduções pt/en de
  `MenuAutoRun`.

### Alterado (documentação)

- `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/DECISIONS.md` (D107), `docs/PROGRESS.md`, `docs/README.md`,
  `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`.
- `docs/phases/32/PHASE32_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_BASELINE_REPORT.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_CHANGELOG.md`.
- `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine`, arte, saves pessoais ou `scripts/`; nenhuma
  operação Git mutável (sem stage, commit, tag, push, reset, clean, checkout/switch,
  rebase, merge, cherry-pick ou branch).

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; testes **1.900/1.900** em Debug e Release;
  `--validate-content` 0/0; smoke Release isolado `--frames 180` rc=0 com descarte 0/0/0
  e iluminação 0 (`/tmp/opencode/autorun-*.log`).


## Terceira entrega — HUD vertical de estamina e vida (28/12/2026)

### Alterado (código e testes)

- `src/CCChaos.Game/Presentation/UI/DemoHudLayout.cs`: constantes e cálculo adaptativo
  das barras verticais (energia 12×72, vida 12×54, gap 2, canto inferior direito e
  deslocamento acima da hotbar em escala alta), validação e remoção de
  `GetPlayerHealthBounds(bool)`.
- `src/CCChaos.Game/DemoGame.cs`: paleta original e desenho em código das barras
  verticais (`DrawPlayerMeter`, glifos `E`/`H`), remoção dos textos numéricos/cache,
  ocultação em modais e união de tooltip atualizada.
- `tests/CCChaos.Engine.Tests/DemoHudLayoutTests.cs`: geometria vertical, não
  sobreposição, adaptação em 150% e escalas.
- `tests/CCChaos.Engine.Tests/CombatEncounterTests.cs`: geometria da vida/energia nas
  escalas suportadas (substitui expectativa horizontal `Width >= 80`).

### Alterado (documentação)

- `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/PROGRESS.md`.
- `docs/phases/32/PHASE32_REPORT.md`, `PHASE32_CHANGELOG.md`,
  `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`.
- `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine`, `Content/`, arte, saves pessoais ou `scripts/`;
  sem novo asset/MGCB/manifesto/validador; sem operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; testes **1.901/1.901** em Debug e Release;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`243 updates, 180 frames`, descarte 0/0/0, iluminação 0); captura Phase 31 isolada
  rc=0 com 12 PNGs (`/tmp/opencode/stamina-capture`); `git diff --check` limpo.

## Quarta entrega — Leitura ao pairar sobre estamina e vida (28/12/2026)

### Adicionado

- `src/CCChaos.Game/Presentation/UI/DemoPlayerMeterTooltipView.cs`: formatação
  `atual/máximo` de energia/vida e desenho do texto sem caixa (energia marfim, vida
  salmão, sombra de 1 px) com `SpriteRenderer.DrawText`.
- `tests/CCChaos.Engine.Tests/DemoPlayerMeterTooltipTests.cs`: 3 fatos de formatação,
  truncamento em zero e limitação de vida.

### Alterado (código e testes)

- `src/CCChaos.Game/Presentation/UI/DemoHudLayout.cs`: `PlayerMeterHover`,
  `HitTestPlayerMeters`, `GetPlayerMeterTooltipBounds` e constantes de gap/offset.
- `src/CCChaos.Game/DemoGame.cs`: chamada de `DemoPlayerMeterTooltipView.Draw` junto das
  barras, no gameplay normal.
- `tests/CCChaos.Engine.Tests/DemoHudLayoutTests.cs`: 3 fatos novos (hit testing,
  posição à esquerda das barras e deslocamento em 150%) e asserções de contenção.

### Alterado (documentação)

- `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/PROGRESS.md`.
- `docs/phases/32/PHASE32_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_CHANGELOG.md`.
- `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine`, `Content/`, arte, saves pessoais ou
  `scripts/`; sem novo asset/MGCB/manifesto/validador; sem operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; testes **1.907/1.907** em Debug e Release;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`192 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo
  (`/tmp/opencode/hover-*.log`).

## Quinta entrega — Colapso de energia e snapshot opcional de desenvolvedor (28/12/2026)

### Adicionado

- `src/CCChaos.Game/Presentation/UI/DeveloperTools/DeveloperPanelState.cs`:
  `DeveloperTransitionSnapshotAttempt` (snapshot ou falha; `Captured` e
  `BlocksTransition(voluntarySleep)`).
- `tests/CCChaos.Engine.Tests/DeveloperPanelStateTests.cs`: 2 fatos novos — snapshot
  desabilitado/falho/obrigatório x voluntário e snapshot válido com propagação de erro
  inesperado.
- `tests/CCChaos.Engine.Tests/DayTransitionTransactionTests.cs`: `Theory` com 2 casos
  (`-15`, `-16.5`) de colapso de energia antes de 26:00 com despertar > 0, exaustão
  limpa, venda da remessa, crédito no ouro e `ShippingSummary` pendente.

### Alterado (código e testes)

- `src/CCChaos.Game/Presentation/UI/DeveloperTools/DemoGame.DeveloperTools.cs`:
  `CaptureDeveloperTransitionSnapshot(bool enabled, Func<DeveloperSnapshot>)` captura e
  valida o snapshot opcional, devolvendo a falha em vez de lançar no fluxo de transição.
- `src/CCChaos.Game/DemoGame.cs`: `TryStartDayTransition` só bloqueia por snapshot
  incompleto em sono voluntário; no colapso obrigatório a transação canônica conclui e o
  status registra `Transição canônica concluída; rewind indisponível: ...`, limpando
  dirty/override/checkpoint de clima. `EnergySaveData` permanece estrito.

### Alterado (documentação)

- `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/PROGRESS.md`.
- `docs/phases/32/PHASE32_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_FINDINGS.md`, `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`,
  `PHASE32_CHANGELOG.md`.
- `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine`, `Content/`, arte, saves pessoais ou
  `scripts/`; sem novo asset/MGCB/manifesto/validador; sem operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; testes **1.911/1.911** em Debug e Release;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`229 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente);
  `git diff --check` limpo (`/tmp/opencode/collapse-*.log`).

## Consolidação documental da Fase 32 (28/12/2026)

### Atualizado (somente documentação)

- `README.md`: item 6e do roteiro manual (Auto Run, HUD vertical/hover e colapso),
  link para `docs/phases/32/PHASE32_REPORT.md` e registro `D001`–`D107`.
- `docs/README.md`: descrição de `phases/32/` com os quatro ajustes posteriores.
- `docs/ARCHITECTURE.md`: snapshot em 28/12/2026 (1.911/1.911), resumos atualizados e
  seções finais de HUD vertical/hover e colapso obrigatório.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: metadados de último lote/revisão e seção final de
  HUD vertical, hover e colapso.
- `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`: nota de status com os
  ajustes da Fase 32.
- `docs/phases/32/PHASE32_BASELINE_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_REPORT.md`, `PHASE32_CHANGELOG.md`.
- `docs/PROGRESS.md` e `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/`, `tests/`, `Content/`, arte, saves pessoais ou `scripts/`;
  nenhuma operação Git mutável. `docs/DECISIONS.md` mantém D107 (Auto Run), sem novo
  `Dnnn` para HUD/hover/colapso (extensões/correções locais do Game).

### Verificação desta entrega

- Alteração somente documental: revisão de conteúdo, links relativos tocados e
  `git diff --check` limpo; sem rebuild ou nova execução de testes.

## Repetição contínua ao segurar UseTool (28/12/2026)

### Adicionado

- `src/CCChaos.Game/Gameplay/Tools/ToolUseHold.cs`: helper puro de repetição contínua
  (`IsArmed`, `UsesMouse`, `ItemId`, `CanRepeat`, `Arm`, `MarkImpact`, `Observe`,
  `WantsRepeat`, `Reset`), com mouse exigindo ponteiro não consumido/layout atual/alvo
  de cursor e teclado usando alvo direcional.
- `tests/CCChaos.Engine.Tests/ToolUseHoldTests.cs`: 5 fatos cobrindo arme/impacto,
  mouse/teclado, soltura/troca/reset, limpeza por novo golpe e integração com
  `ToolActionState` (475 ms).

### Alterado

- `src/CCChaos.Game/Gameplay/DemoScene.cs`: `_toolHold`; observação de held/item antes
  da timeline; `StartToolAction(..., bool usesMouse)` arma o helper; após a conclusão,
  hold pressionado com impacto repetível inicia novo golpe; `ResolveToolImpact` marca
  repetível somente árvore silvestre `Damaged` e recurso com `Blocks` após sucesso;
  `CancelToolAction`/`Exit` resetam.
- `README.md`, `docs/README.md`, `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`,
  `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/PROGRESS.md`,
  `docs/phases/32/PHASE32_BASELINE_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_REPORT.md`, `PHASE32_CHANGELOG.md`, `PHASE32_RUNTIME_VALIDATION.md`,
  `PHASE32_TEST_MATRIX.md`, `PHASE32_FINDINGS.md` e `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine`, `Content/`, arte, saves pessoais ou
  `scripts/`; sem novo asset/MGCB/manifesto/validador; sem novo `Dnnn` (D107 mantido);
  sem operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; testes **1.916/1.916** em Debug e Release;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`214 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente);
  `git diff --check` limpo (`/tmp/opencode/hold-*.log`). A confirmação interativa do
  clique/tecla segurados permanece `NOT VERIFIED`.

## Janela de dicas oculta pela preferência (28/12/2026)

### Alterado

- `src/CCChaos.Game/Presentation/UI/DemoUiState.cs`: novo
  `ShouldShowHintStrip(bool developerPanelOpen)`, exigindo `ShowDiagnosticsAndHints` e
  ausência de menu, prompt de sono e painel de desenvolvedor.
- `src/CCChaos.Game/DemoGame.cs`: a faixa preta de dicas passou a usar somente
  `ShouldShowHintStrip`; removido o desenho forçado por `EssentialFeedback`, combate,
  barreira ou pesca.
- `src/CCChaos.Game/Gameplay/DemoScene.cs`: removidos `EssentialFeedback` e o
  temporizador `_feedbackRemaining`; `_farmingStatusText` segue alimentando
  `StatusText` quando a faixa está habilitada.
- `tests/CCChaos.Engine.Tests/DemoUiStateTests.cs`: novo fato
  `HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`.
- `README.md`, `docs/README.md`, `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`,
  `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/PROGRESS.md`,
  `docs/phases/32/PHASE32_BASELINE_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_REPORT.md`, `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_FINDINGS.md` e `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine`, `Content/`, arte, saves pessoais ou
  `scripts/`; sem novo asset/MGCB/manifesto/validador; sem novo `Dnnn` (D107 mantido);
  sem operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; testes **1.917/1.917** em Debug e Release;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`200 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente);
  `git diff --check` limpo (`/tmp/opencode/hint-*.log`). A confirmação visual/manual
  em `./play` permanece `NOT VERIFIED`.

## Hotbar dinâmica no topo e Travar barra de ferramentas (28/12/2026)

### Alterado

- `src/CCChaos.Game/Presentation/UI/DemoHotbarPlacement.cs` (novo, Game):
  `ShouldRaise` com histerese, `Opacity` para a barra travada (mínimo 0,35),
  `RaisedBounds` (topo `y = 4` sem HUD superior; `76`/`105` sob cabeçalho/diagnósticos
  em 480×270) e `TopHudOffsetY` (15 em 480×270 quando a barra ocupa o topo).
- `src/CCChaos.Game/Presentation/UI/DemoUiState.cs`: `HotbarBounds`/`HotbarLayout`
  dinâmicos, `IsHotbarRaised`, `HotbarOpacity`, `TopHudOffsetY`,
  `UpdateHotbarPlacement` com cache do layout elevado e reset em `ApplyLayout`.
- `src/CCChaos.Game/DemoGame.cs`: cálculo dos bounds lógicos do personagem pela
  câmera/`PlayerSize`/`UiScale` antes do hover; consumo de ponteiro com a hotbar atual;
  `DrawFishingHud` evita a barra elevada; `DrawCalendarText` desloca título, horário,
  clima, fundo e ícone por `TopHudOffsetY`.
- `src/CCChaos.Game/Presentation/UI/DemoHotbarView.cs`: fade de cores/ícones por
  `HotbarOpacity` sem alocação; `DemoUiPointer.cs`: parâmetro `hotbarBounds`;
  `DemoScene.cs`: `PlayerSize`; `DemoHudLayout.cs`: `GetPlayerGoldBounds(textWidth,
  offsetY = 0)`; `Presentation/UI/DemoGame.Commerce.cs`: ouro deslocado por
  `TopHudOffsetY`.
- `src/CCChaos.Game/Persistence/PlayerMenuPreferences.cs`: `LockToolbar` (`init`,
  default `false`, compatível com `title-options.json` legado).
- `src/CCChaos.Game/Presentation/UI/Title/TitleText.cs` e
  `src/CCChaos.Game/Content/Localization/title-text.json`: `TitleKey.MenuLockToolbar`
  (`Travar barra de ferramentas` / `Lock Toolbar`).
- `src/CCChaos.Game/Presentation/UI/PlayerMenu/DemoGame.PlayerMenu.cs`: linha
  **Travar barra de ferramentas** nas Opções após `MenuAutoRun`, toggle, cache/refresh e
  persistência existentes.
- Testes: `tests/CCChaos.Engine.Tests/DemoHotbarPlacementTests.cs` (novo),
  `DemoUiStateTests.cs`, `DemoUiPointerTests.cs`, `PlayerMenuTests.cs` e
  `TitleIntegrationTests.cs`.
- Documentação: `README.md`, `docs/README.md`,
  `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/PROGRESS.md`,
  `docs/phases/32/PHASE32_REPORT.md`, `PHASE32_CHANGELOG.md`,
  `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`,
  `PHASE32_BASELINE_REPORT.md`, `PHASE32_FINDINGS.md`,
  `PHASE32_ARCHITECTURE_REVIEW.md` e `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine` (Engine **KEEP**); sem arte/textura, novo
  asset/MGCB/manifesto/validador, save/schema de jogo ou `scripts/`; sem novo `Dnnn`
  (D107 mantido); sem operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros (Debug 14,26 s; Release 11,96 s); testes
  **1.930/1.930** em Debug (39,01 s) e Release (28,83 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smokes Release isolados
  `--frames 180` rc=0 (`337` e `230` updates, 180 frames, descarte 0/0/0, iluminação 0;
  logs `/tmp/opencode/smoke-32-11.log` e `/tmp/opencode/smoke-32-11b.log`);
  `git diff --check` limpo. A confirmação visual/manual em `./play` permanece
  `NOT VERIFIED`.
