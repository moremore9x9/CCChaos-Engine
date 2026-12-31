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

## Saída automática por contato de casa e estufa (28/12/2026)

### Alterado

- `src/CCChaos.Game/Content/Maps/Farmhouse.tmj`: `toFarm` em `(15..16,20)` (32×16,
  alvo `farm/houseDoor`) com `requiresInteraction: false`.
- `src/CCChaos.Game/Content/Maps/Greenhouse.tmj`: `toFarm` em `(9..10,14)` (32×16,
  alvo `farm/greenhouseDoor`) com `requiresInteraction: false`.
- `src/CCChaos.Game/World/TransitionInteraction.cs`: novo
  `TriggersOnContact(transition, position, size)`; documentação da classe atualizada
  para separar entradas interativas e saídas internas por contato.
- `src/CCChaos.Game/Gameplay/DemoScene.cs`: uso de `TriggersOnContact` no Update e
  comentário do `CheckAction` atualizado.
- Testes: `TransitionInteractionTests.cs` reescrito (4 Fatos),
  `ContentStructureTests.cs` e `GreenhouseMapTests.cs` com as saídas internas `false`.

### Alterado (documentação)

- `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/PROGRESS.md`, `docs/phases/32/PHASE32_REPORT.md`, `PHASE32_CHANGELOG.md`,
  `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`,
  `PHASE32_BASELINE_REPORT.md`, `PHASE32_FINDINGS.md`,
  `PHASE32_ARCHITECTURE_REVIEW.md` e `.omo/state.md` (ignorado pelo Git).

### Não alterado

- Nenhum arquivo em `src/CCChaos.Engine` (Engine **KEEP**); `Farm.tmj` e
  `EcologyGrove.tmj` preservados; sem arte, saves pessoais, scripts, novo `Dnnn` (D107
  mantido) ou operação Git mutável.

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros (Debug 27,64 s; Release 20,47 s); testes
  **1.930/1.930** em Debug (33,191 s) e Release (28,187 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado
  `--frames 180` rc=0 (`1401 updates, 180 frames`, descarte 0/0/0, iluminação 0;
  `/tmp/opencode/exit-door-smoke.log`); logs em `/tmp/opencode/exit-door-*.log`;
  `git diff --check` limpo. Confirmação visual/manual em `./play` `NOT VERIFIED`.

## Casa compacta, arte provisória e revisão `phase32-1` (28/12/2026)

### Alterado

- `src/CCChaos.Game/Content/Maps/Farmhouse.tmj`: 12×11 (192×176), interior útil 10×7,
  cama vertical/televisão reposicionadas, mesa/cadeira/planta/tapete/janela compactos,
  saída `toFarm` em `(3..4,9)`, `start` em `(3,6)`, `wake`/`sleep` em `(9,8)` e
  `contentRevision` `phase32-1`.
- `src/CCChaos.Game/Content/Sprites/Objects/Props.png`: arte provisória original de
  cama (16×32 em `160,0`), mesa (32×16 em `0,64`), cadeira (16×16 em `32,64`) e planta
  (16×32 em `48,48`); 1.696 px alterados, 0 fora; alfa binário; 22 cores; demais crops
  preservados.
- `src/CCChaos.Game/Content/Data/props.json`: `bed` com `sourceX=160`, `sourceY=0`,
  16×32 e footprint 16×32.
- `src/CCChaos.Game/Persistence/DemoSaveData.cs`: revisões `phase32-1`/`phase29-2`/
  `phase29-1`/`phase25-1`; reconciliação da casa em `MigrateLegacyContent` e
  `MigrateContentRevision` (atores inválidos para `start`; objetos realocados com
  footprint real ou erro sem espaço), aceitando `playerSize`/`getProp`.
- `src/CCChaos.Game/Persistence/SaveMigrationGuard.cs`: `IsPreviousRevision` aceita
  `TravelerOnlyContentRevision`.
- `src/CCChaos.Game/DemoGame.cs`: `RestoreLoadedData` passa tamanho do jogador e
  resolvedor de props às migrações.
- Testes: `ContentStructureTests`, `TransitionInteractionTests`, `BedInteractionTests`,
  `NpcScheduleTests`, `DemoSaveValidationTests` e `SaveMigrationTests` atualizados e
  ampliados (reconciliação, sem espaço, revisão atual rejeitada, legado em farmhouse).
- Documentação: `docs/ART_PRODUCTION.md`, `docs/PROGRESS.md`, `README.md`,
  `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, os sete `PHASE32_*.md` e
  `.omo/state.md` (ignorado).

### Criado

- `docs/phases/32/art/farmhouse-props-preview-8x.png` (preview 8× não rastreado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `FarmhouseTerrain.png`, `Atmosphere.png`,
  `Farm.tmj`, `Greenhouse.tmj`, `EcologyGrove.tmj`; demais recortes de `Props.png`;
  `docs/DECISIONS.md` (D107 mantido).

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; suíte **1.935/1.935** em Debug e Release
  (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  smoke Release isolado rc=0 (`426 updates, 180 frames`, descarte 0/0/0, iluminação 0);
  logs em `/tmp/opencode/farmhouse-*.log`; confirmação visual/manual em `./play`
  `NOT VERIFIED`; sem commit/tag/push.

## Cartão superior do HUD com arte provisória original (28/12/2026)

### Criado

- `src/CCChaos.Game/Content/Sprites/UI/HudCard.png` (atlas provisório original 128×32,
  10 frames 16×16, 20 cores opacas, alfa binário; SHA-256
  `33fc10072fb6acf1eb342d2fc1e5d5e5d1d9c92af4d1b1aec02e5c0c3e72a55c`).
- `src/CCChaos.Game/Presentation/UI/HudCardAtlas.cs` (contrato do atlas, frames,
  `Cell`, `WeatherFrame`, `SeasonFrame`).
- `src/CCChaos.Game/Presentation/UI/DemoHudCardView.cs` (desenho procedural da moldura,
  papel, medalhões e rodapé + ícones do atlas + textos).
- `tests/CCChaos.Engine.Tests/HudCardAtlasTests.cs` (3 fatos).
- Previews e capturas runtime não rastreadas em `docs/phases/32/art/`:
  `hud-card-atlas-preview-8x.png`, `hud-card-preview-4x.png`,
  `hud-card-scene-preview-2x.png`, `hud-card-runtime-960x540.png`,
  `hud-card-runtime-escala-960x540.png` e `hud-card-runtime-nativa-480x270.png`.

### Atualizado

- `src/CCChaos.Game/Presentation/UI/DemoHudLayout.cs`: constantes do cartão e
  `GetHudCardBounds` (substitui `GetPlayerGoldBounds`).
- `src/CCChaos.Game/Presentation/UI/DemoHotbarPlacement.cs`: `TopHudOffsetY` baseado na
  altura do cartão (17 em 480×270 com hotbar elevada).
- `src/CCChaos.Game/DemoGame.cs`: `DrawHudCard`, `RefreshCalendarText` com
  data/horário/estação separados; removidos `DrawCalendarText`/`_calendarText`/
  `_calendarFormat`.
- `src/CCChaos.Game/Presentation/UI/DemoGame.Commerce.cs`: removido `DrawEconomyHud`,
  mantido `RefreshEconomyHud`.
- `src/CCChaos.Game/Presentation/UI/PlayerMenu/DemoGame.PlayerMenu.cs`: carga e
  validação de `_hudCardAtlas` (128×32).
- `src/CCChaos.Game/Presentation/UI/Title/DemoGame.Title.cs`: reset de
  `_calendarDate`/`_calendarTime`/`_calendarSeason`.
- `src/CCChaos.Game/Content/Content.mgcb` (`HudCard.png`, `ColorKeyEnabled=False`),
  `Content/Manifests/assets.json` (`sprite.ui.hudcard`, `provisional`, `runtime`) e
  `ContentValidation/ContentValidator.cs` (`AssetUsage.HudCard`, dimensão 128×32).
- Testes: `DemoHudLayoutTests`, `DemoHotbarPlacementTests`, `DemoUiStateTests` e
  `ContentValidatorTests.HudCardAtlasDimensionsMustMatchTheContract`.
- Documentação: `docs/ART_PRODUCTION.md`, `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/ART_DIRECTION.md`, `README.md`,
  `docs/README.md`, os sete `PHASE32_*.md` e `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `DemoUiPointer`/`DemoUiPointerTests`;
  `settings.json`/`DemoConfiguration`/`GameCalendar` (`calendarFormat`/`dateFormat`
  preservados); assets autorais existentes (`FarmhouseTerrain.png`, `Atmosphere.png`,
  `PlayerMenu.png`, `ShippingSummary.png`, `Props.png` etc.); `docs/DECISIONS.md` (D107
  mantido).

### Verificação desta entrega

- Builds Debug/Release 0 warnings/0 erros; suíte **1.940/1.940** em Debug e Release
  (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  captura Release isolada rc=0 com 12 PNGs; smoke Release isolado rc=0 (`189 updates,
  180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/hud-*.log`; revisão visual/manual em `./play` `OWNER_VISUAL_REVIEW = NOT VERIFIED`;
  sem commit/tag/push.

## Ajuste — borda natural da Fazenda sem tiles de pedra (29/12/2026)

### Alterado

- `src/CCChaos.Game/Content/Maps/Farm.tmj`: as 407 células de pedra (`gid` 33/34) das
  duas primeiras linhas (`y=0..1`) e três primeiras colunas (`x=0..2`) do `Ground`
  passaram a grama natural determinística (`gid` 1..6, fórmula
  `1 + (x*7 + y*11) % 6`); nenhum tile `stone` permanece no mapa. Demais camadas,
  objetos, colisões, contagens e `contentRevision=phase29-2` preservados.
- Testes: `FarmMapTests.cs` (novo
  `FarmMapBorderIsNaturalGrassWithoutStoneTiles`, incluindo colisão externa sólida, e
  expectativa de `(0,0)` como grama) e `TerrainSemanticsTests.cs` (idem para `(0,0)`).
- Documentação: `docs/PROGRESS.md`, `docs/GAME_DEVELOPMENT_GUIDE.md` (§7.8) e este
  changelog; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `Farmhouse.tmj`, `Greenhouse.tmj`,
  `EcologyGrove.tmj`, demais assets e mapas; geradores históricos
  (`scripts/generate_phase25_content.py`, `scripts/art/generate_farm_map.py`) não foram
  executados nem editados; `docs/DECISIONS.md` (D107 mantido).

### Verificação

- Builds Debug/Release 0 warnings/0 erros; suíte **1.941/1.941** em Debug e Release
  (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`222 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/farm-border-*.log`; revisão visual/manual em `./play` `NOT VERIFIED`;
  sem commit/tag/push.

## Ajuste — página Ouro & cheats no Developer Tools (29/12/2026)

### Alterado

- `src/CCChaos.Game/Presentation/UI/DeveloperTools/DeveloperPanelState.cs`: enum
  `DeveloperPanelPage.Gold` entre `Farm` e `Player`.
- `src/CCChaos.Game/Presentation/UI/DeveloperTools/DemoGame.DeveloperTools.cs`: aba
  **Ouro** (título **Ouro & cheats**) com cinco botões fixos (`Adicionar 100g`,
  `1.000g`, `10.000g`, `100.000g`, `1.000.000g`), estado saldo/revisão/teto/ganhos
  vitalícios/ledger, ativação com `TryCreateDeveloperGoldGrant` (transação
  `AdministrativeAdjustment` no ledger real via `Wallet.TryRecord`, sem truncar teto
  ou revisão), captura de checkpoint, `RefreshEconomyHud`, marcação dirty e status;
  fechar o painel mantém a sessão e só o save explícito/normal persiste.
- Testes: novo `tests/CCChaos.Engine.Tests/DeveloperGoldCheatTests.cs` (4 fatos:
  crédito administrativo auditável/round-trip, créditos sequenciais com chaves
  idempotentes únicas, rejeições de valor/instante/teto/revisão saturada e seleção
  da página).
- Documentação: `docs/PROGRESS.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/ARCHITECTURE.md`, `README.md`, `docs/README.md` e este changelog;
  `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `Wallet`/`EconomyPricing`, schema de save,
  `contentRevision` e arte; `docs/DECISIONS.md` (D107 mantido). Sem campo de valor
  livre nem remoção de ouro nesta página.

### Verificação

- Builds Debug/Release 0 warnings/0 erros; suíte **1.945/1.945** em Debug e Release
  (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`222 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/devtools-gold-*.log`; revisão visual/manual em `./play`
  `NOT VERIFIED`; sem commit/tag/push.

## Ajuste — estufa separada horizontalmente da casa (29/12/2026)

### Alterado

- `src/CCChaos.Game/Content/Maps/Farm.tmj`: estrutura externa de 7×6 tiles (112×96 px)
  movida de `x73..79,y6..11` para `x36..42,y6..11`, com separação central de 43,5 tiles
  (~43,5% da largura, próxima dos ~43,75% do mapa padrão de Stardew Valley) e campo
  aberto em `x43..79,y6..11`; 42 tiles `FarmGreenhouse` (`FeetY=192`) e 41 obstáculos
  correspondentes realocados, vão da porta em `(39,11)`, `toGreenhouse` em `(39,11)`
  16×16 e spawn `greenhouseDoor` em `(39,14)`; `FarmTree37`/`farm.tree.37` deslocada para
  `x57..59,y7..10` (bloqueio `(58,10)`); fala do viajante atualizada; `contentRevision`
  permanece `phase29-2`.
- `src/CCChaos.Game/Content/Data/resources.json`: nova posição/bloqueio de
  `farm.tree.37`; contagens de 52 árvores e 30 rochas preservadas.
- Testes: `FarmMapTests.cs`, `ContentStructureTests.cs` e `TransitionInteractionTests.cs`
  atualizados para as novas coordenadas e para a asserção de que o campo entre estufa e
  casa permanece livre.
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md` e este changelog; `.omo/state.md`
  (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `Greenhouse.tmj`, `Farmhouse.tmj`,
  `EcologyGrove.tmj`, demais assets e mapas; geradores históricos não foram executados
  nem editados; `docs/DECISIONS.md` (D107 mantido).

### Verificação

- Builds Debug/Release 0 warnings/0 erros; suíte **1.964/1.964** em Debug e Release
  (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`223 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/greenhouse-sep-*.log`; revisão visual/manual em `./play`
  `NOT VERIFIED`; sem commit/tag/push.

## Ajuste — bordas da estufa sem tiles de pedra (29/12/2026)

### Alterado

- `src/CCChaos.Game/Content/Maps/Greenhouse.tmj`: 154 células de `Ground` com `gid 13`
  (`dirtPath`, contorno de terra/pedra) e 66 células de `Obstacles` com `gid 33`
  (`stone`, anel externo sólido) foram substituídas por espaço vazio (`gid 0`). Ficaram
  apenas a grama farmável (120 células, `gid 1`), o piso de madeira (46, `gid 65`) e as
  paredes de madeira sólidas (46, `gid 80`); vão da porta em `(9..10,13)` e portal
  `toFarm` em `(9..10,14)` preservados. Colisão do jogador permanece contida pelas
  paredes de madeira e pelos limites do mapa; `contentRevision` continua `phase28-1`.
- Testes: novo `GreenhouseOuterBorderHasNoStoneTilesAndLeavesEmptySpace` em
  `GreenhouseMapTests.cs` (contagens e ausência de gids 13/33, borda vazia, portal e
  moldura preservados) e asserções de colisão em `ContentStructureTests.cs`.
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md` e este changelog; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `Farm.tmj`, `Farmhouse.tmj`,
  `EcologyGrove.tmj`, assets, manifestos e `docs/DECISIONS.md` (D107 mantido); demais
  camadas e objetos de `Greenhouse.tmj`.

### Verificação

- Builds Debug/Release 0 warnings/0 erros; suíte **1.965/1.965** em Debug e Release
  (0 falhas/0 skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`222 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/greenhouse-border-*.log`; revisão visual/manual em `./play`
  `NOT VERIFIED`; sem commit/tag/push.

## Ajuste — itens do inventário jogados no chão (29/12/2026)

### Alterado

- `src/CCChaos.Game/World/DroppedItemCollection.cs` (novo): `DroppedItem`,
  `DroppedPickupResult` e `DroppedItemCollection` com `Add`/`Remove`/`Advance`/
  `CollectNear`/`CaptureState`/`Restore`/`ValidateSaveStructure`/
  `TryChooseDropTile`; atraso de coleta de 0,35 s, raio de 11 px, `VisualSize = 8`,
  `PickupArmed` (pilha largada sob o jogador só é recolhida após sair do raio) e
  escolha determinística de tile livre à frente com 16 deslocamentos.
- `src/CCChaos.Game/Gameplay/DemoScene.cs`: atualização e coleta por update,
  `SpawnDroppedItem` no centro do tile livre, desenho do ícone 8×8 com sombra e salto
  de 0,30 s, ordenado por profundidade (`dropped.Y + VisualSize/2`, ID).
- `src/CCChaos.Game/Gameplay/Farming/InventoryEdit.cs` (`TryTakeHeldForDrop`);
  `src/CCChaos.Game/Presentation/UI/PlayerMenu/PlayerMenuLayout.cs` (`IsOutsideMenu`);
  `src/CCChaos.Game/Presentation/UI/PlayerMenu/DemoGame.PlayerMenu.cs` (soltura fora
  do painel/janela, proteção de itens de slot único/mochila e devolução ao cancelar).
- `src/CCChaos.Game/DemoGame.cs` e `src/CCChaos.Game/Persistence/DemoSaveData.cs`:
  campo aditivo opcional `DroppedItems`, captura, validação e restauração após carga.
- Testes: novo `tests/CCChaos.Engine.Tests/DroppedItemTests.cs` (13 casos);
  `PlayerMenuTests.cs` (+6 casos); `DemoSaveValidationTests.cs` (+1 caso).
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md`, `docs/README.md`, relatório/matriz/
  validação runtime/changelog da Fase 32; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); câmera, colisão, `DepthSort`, entrada e
  `SlotGridLayout` existentes já atendiam. Sem novo asset, sem novo `Dnnn` (D107
  mantido); demais sistemas, conteúdo e mapas preservados.

### Verificação

- Builds Debug (29,83 s) e Release (14,20 s) 0 warnings/0 erros; suíte
  **1.985/1.985** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Debug 0 erros/0 avisos; smoke Release isolado `--frames 180`
  rc=0 (`189 updates, 180 frames`, descarte 0/0/0, iluminação 0; o smoke anterior de
  60 frames registrou throttling inicial de 6.905 ms e estabilizou em ~58,6 FPS);
  `git diff --check` limpo. Logs em `/tmp/opencode/drop-*.log`; revisão visual/manual
  do gesto em `./play` `NOT VERIFIED`; sem commit/tag/push.

## Ajuste — notificações de item recebido no HUD (29/12/2026)

### Alterado

- `src/CCChaos.Game/Presentation/UI/PickupNoticeFeed.cs` (novo): `PickupNotice` e
  `PickupNoticeFeed` com permanência de 3,5 s, mesclagem por `ItemId` somando a
  quantidade e reiniciando tempo/opacidade, `PopScale` de entrada, fade de 0,02 por
  atualização ao expirar, remoção em transparência negativa, `Update`/`Clear` e
  validação de entradas.
- `src/CCChaos.Game/Presentation/UI/DemoPickupNoticeView.cs` (novo): desenho das
  caixas no canto inferior esquerdo com primitivas do renderer, fonte e atlas de
  ícones existentes, nome com ajuste/elipse, ícone com escala de entrada, quantidade
  somente quando >1 e fallback de inicial; sem novo asset.
- `src/CCChaos.Game/Presentation/UI/DemoHudLayout.cs`: geometria das notificações
  (altura 24, gap 4, passo 28, ícone 26, texto em x+30, padding direito 6, mínimo 36,
  base acima da hotbar, topo abaixo do cabeçalho com diagnósticos, largura máxima antes
  das barras do jogador, linhas visíveis e `GetPickupNoticeBounds`).
- `src/CCChaos.Game/Presentation/Effects/SceneEffects.cs`: removido `pickupText`/
  `_pickup` e o texto flutuante; `Pickup(Vector2)` só dispara partículas.
- `src/CCChaos.Game/Gameplay/Resources/ResourceActionExecutor.cs`:
  `ResourceActionResult.Reward` opcional somente em sucesso aplicado.
- `src/CCChaos.Game/Gameplay/DemoScene.cs`: callback opcional `itemGained`,
  `NotifyItemGained`/`NotifyForageGain` e notificações nas aquisições reais (arena,
  itens no chão, pesca/covos, coleta silvestre, árvores, cultivos, recursos, remoção de
  objetos/árvores), sem notificar falhas/reembolsos.
- `src/CCChaos.Game/DemoGame.cs` e `Presentation/UI/Title/DemoGame.Title.cs`: feed/view,
  atualização por frame, resolução de nome, desenho fora de menu/diálogo/painel e
  limpeza ao iniciar/restaurar/descartar.
- Testes: novo `tests/CCChaos.Engine.Tests/PickupNoticeTests.cs` (5 casos);
  `DemoHudLayoutTests.cs` (+1 fato e teoria de 16 escalas 75–150%);
  `AtmosphereTests.cs` atualizado para o novo contrato de `SceneEffects`.
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md`, `docs/README.md`, relatório/matriz/
  validação runtime/changelog da Fase 32; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); renderer, fonte, UI modal e atlas existentes
  já atendiam. Sem novo asset e sem novo `Dnnn` (D107 mantido); mapas, saves e demais
  sistemas preservados.

### Verificação

- Builds Debug (42,40 s) e Release (11,35 s) 0 warnings/0 erros; suíte
  **2.007/2.007** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/pickup-smoke-20261229` rc=0 (`240 updates, 180
  frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/pickup-*.log`; revisão visual/manual em `./play` `NOT VERIFIED`; sem
  commit/tag/push.

## Ajuste — itens no chão sem sobreposição e texto das notificações nítido (29/12/2026)

### Alterado

- `src/CCChaos.Game/World/DroppedItemCollection.cs`: novo
  `OccupiesTile(string areaId, int tileX, int tileY, int tileSize)`, com validação de
  área e tamanho e consulta por área, para detectar item já largado no tile.
- `src/CCChaos.Game/Gameplay/DemoScene.cs`: `TryFindDropTile` rejeita candidatos
  sólidos ou ocupados por item largado, evitando que dois drops caiam no mesmo ponto e
  fiquem visualmente sobrepostos.
- `src/CCChaos.Game/Presentation/UI/DemoPickupNoticeView.cs`: nome desenhado uma única
  vez em tinta escura, removendo a segunda chamada deslocada que parecia duplicar as
  letras e a constante `ShadowWood` não utilizada.
- `tests/CCChaos.Engine.Tests/DroppedItemTests.cs`: novo teste
  `DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems` (independência entre
  áreas, escolha do primeiro tile livre, segundo drop em tile distinto e validação de
  `tileSize`).
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md`, `docs/phases/32/PHASE32_CHANGELOG.md`,
  `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_REPORT.md`;
  `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); sem novo asset, sem novo `Dnnn` (D107
  mantido); mapas, save `DroppedItems` e demais sistemas preservados.

### Verificação

- Builds Debug (8,41 s) e Release (10,43 s) 0 warnings/0 erros; suíte
  **2.008/2.008** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/drop-visual-smoke-20261229` rc=0 (`217 updates, 180
  frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/drop-visual-*.log`; revisão visual/manual em `./play` `NOT VERIFIED`;
  sem commit/tag/push.

## Ajuste — janela de compra no estilo do Stardew Valley (29/12/2026)

### Alterado

- `src/CCChaos.Game/Presentation/UI/CommerceMenuLayout.cs`: novo layout em que
  `CommerceMenuLayout(Point Size, int EntryCount, int SelectedIndex, int ScrollOffset,
  int InventoryCount = 12)` não tem mais `Selling`, `SellTab`, `FooterClose`, `TabAt`,
  `SellTabIndex`, `InventoryLabel`, `DetailFirst` ou `DetailSecond`. O painel de ofertas
  (largura até 452, altura até 264, `ScreenMargin`/`PanelGap` 4) fica imediatamente
  acima do `InventoryPanel`, com `Close` X no topo direito, `BuyTab` única (62×16),
  `Title`, `Status` ancorado à direita, `Detail` e `Feedback` nas duas linhas inferiores;
  as ofertas usam até 4 linhas visíveis (`RowPitch` 20–34, ícone 19–32, texto
  1,25–1,5) e barra de rolagem apenas com overflow (`HasScrollBar`). O `InventoryPanel`
  tem 12 colunas × 1–3 linhas conforme `InventoryCount` (12/24/36), `InventoryPitch`
  `clamp((Size.X - 78) / 12, 20, 28)` (20 em 320×180/320×200; 28 em 480×270/800×600),
  fica no rodapé central (`Size.Y - 4`), e recebe `GoldBox` 58×18 à esquerda
  (`GoldGap = 4`) alinhado ao topo do grid; `InventorySlotAt` está sempre ativo e
  `EntryAt` não filtra mais por `Selling`.
- `src/CCChaos.Game/Presentation/UI/DemoGame.Commerce.cs`: removidos
  `CommerceModal.Selling`, `SetCommerceTab`, a aba vender e `FooterClose`;
  `TryOpenCommerce`/`RefreshCommerceEntries`/`BuildCommerceLayout` usam só
  `InventoryCount`. `DrawCommerce` mostra a aba única **Comprar**, o painel de ofertas
  com ícone/nome/preço, o inventário sempre no rodapé sem rótulo "Inventário" e a caixa
  de ouro com `HudCardAtlas.Coin` + `_economyMenuText`; `Detail` é uma linha única
  (nome, estoque, limite e preço unitário) e a ajuda no rodapé troca entre
  `CommerceHelp` e `CommerceSellHelp` conforme o ponteiro está ou não sobre um slot do
  inventário. Compra: clique esquerdo na oferta compra 1/seleciona; `CheckAction` (`X`)
  compra 1 da selecionada (ou, no inventário, vende 1/metade com `Sprint`); botão direito
  na oferta compra 1 e, mantido, repete via `CommerceBuyRepeat` somente enquanto o
  ponteiro permanece sobre a oferta (senão `Reset`). Venda/cursor: cursor vazio + clique
  esquerdo no slot vende a pilha (`quantity: null`), clique direito vende 1, Shift+clique
  direito vende `(Quantity + 1) / 2`; cursor carregado só move/empilha e fechar resolve a
  pilha ou bloqueia sem perda; rejeitados ficam esmaecidos.
- `tests/CCChaos.Engine.Tests/CommerceMenuLayoutTests.cs`: viewports 480×270, 320×200,
  320×180 e 800×600; regras de abas removidas; valida painel/inventário/ouro dentro da
  tela e sem sobreposição, `OfferRowMetrics` (320×200 = 4/26/25/1,25; 320×180 =
  4/21/20/1,25; 480/800 = 4/34/32/1,5), `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`,
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` (12/24/36, 12 colunas, pitch,
  célula, hit testing e rejeições).
- `tests/CCChaos.Engine.Tests/BackpackUpgradeTests.cs`: `CommerceViewports` inclui
  320×180 e `ExpandedCommerceInventoryFitsAndHitTestsAtEveryCapacity` valida
  `InventoryPanel`, contenção dos slots e ausência de sobreposição com
  `Panel`/`Close`/`BuyTab`/`GoldBox`, sem `Selling`/`SellTab`.
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md`, `docs/README.md`,
  `docs/phases/32/PHASE32_CHANGELOG.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_REPORT.md`; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `CommerceService`/`CommerceSession`,
  carteira, ledger, save, mapas, dados e textos existentes preservados; sem novo asset,
  MGCB ou `Dnnn` (D107 mantido).

### Verificação

- Builds Debug (2,94 s) e Release (2,70 s) 0 warnings/0 erros; suíte
  **2.014/2.014** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/commerce-smoke-20261229-YcVGsA` rc=0 (`189 updates,
  180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/commerce-*.log`; revisão visual/manual em `./play` `NOT VERIFIED`
  (o smoke não exercita o modal); sem commit/tag/push.

## Refino — modal de compra compacto sem abas, sem estoque/limite visível e sem legenda inferior (29/12/2026)

Substitui o layout de aba única registrado na seção anterior; o inventário no rodapé e a
caixa de ouro foram preservados.

### Alterado

- `src/CCChaos.Game/Presentation/UI/CommerceMenuLayout.cs`: removidos `TabWidth`,
  `TabHeight`, `BuyTabIndex`, `BuyTab`, `MaximumPanelHeight`, `Detail` e `Feedback`;
  adicionados `HeaderHeight = 24` e `PanelBottomPadding = 4`. O painel de ofertas passou
  a ser compacto, ancorado com base em `InventoryPanel.Y - PanelGap`:
  `AvailableRowsHeight = max(0, InventoryPanel.Y - PanelGap - ScreenMargin - HeaderHeight - PanelBottomPadding)`,
  `VisibleRows = clamp(AvailableRowsHeight / 20, 2, 4)`,
  `RowPitch = clamp(AvailableRowsHeight / VisibleRows, 20, 34)`,
  `PanelHeight = HeaderHeight + VisibleRows * RowPitch - 1 + PanelBottomPadding`;
  `Panel` centralizado com largura `min(Size.X - 12, 452)`; `Close` em
  `(Panel.Right - 22, Panel.Y + 4, 17, 17)`, `Title` em `(Panel.X + 8, Panel.Y + 7)`,
  `Status` ancorado em `Panel.Right - 26`, `RowsStart = Panel.Y + HeaderHeight`.
  Métricas em `InventoryCount = 12`: 480×270 → 4 linhas/pitch 34/ícone 32/escala 1,5/
  altura 163/y 65; 320×200 → 4/33/32/1,25/altura 159/y 7; 320×180 → 4/28/27/1,25/
  altura 139/y 7; 800×600 → 4/34/32/1,5/altura 163/y 395. Com 36 slots: 320×180 →
  3 linhas/pitch 24; 320×200 → 4/23; 480×270 → 4/34; 800×600 → 4/34.
- `src/CCChaos.Game/Presentation/UI/DemoGame.Commerce.cs`: removidos `DrawCommerceTab`
  e a chamada de aba, o bloco inferior de detalhe (nome/estoque/limite/preço) e a
  legenda/ajuda contextual (`CommerceHelp`/`CommerceSellHelp`/feedback inferior).
  `CommerceEntry` passou a `record CommerceEntry(string ItemId, CropQuality Quality,
  long UnitPrice)`; `SameIdentity` compara só `ItemId`/`Quality`; `AddBuyEntry` retorna
  sem adicionar quando `remaining == 0` e não carrega mais `Available`/`Limit`/
  `InventoryCount`. O cabeçalho usa `_commerceFeedback ?? status` como texto direito,
  calcula espaço entre `Title.X` e `Status.X`, encolhe título/texto com `FitSingleLine`
  para evitar sobreposição e desenha o texto direito em `Status.X - TextWidth` (erro em
  `(151,66,52)`, neutro em `MutedInk`, status aberto em verde). O tooltip de oferta
  mostra só nome e categoria (sem estoque); a lista vazia usa `FitSingleLine` em
  `Panel.Y + 32`. Inventário 12/24/36 no rodapé, caixa de ouro, X, rolagem, tooltips de
  inventário, cursor carregado, compra/venda/repetição e guarda de 180 ms preservados.
- `tests/CCChaos.Engine.Tests/CommerceMenuLayoutTests.cs`: removidas as expectativas de
  `BuyTab`/`Detail`/`Feedback`; novo fato reflexivo
  `WindowHasNoTabOrBottomDetailAndHelpRegions`; altura compacta, `Close` antes das linhas
  e última linha em `Panel.Bottom - PanelBottomPadding`; `OfferRowMetrics` atualizado;
  nova teoria `CompactPanelAdaptsVisibleRowsAboveExpandedInventory` (320×180 com
  12/24/36, 320×200 com 36, 480×270 com 36).
- `tests/CCChaos.Engine.Tests/BackpackUpgradeTests.cs`: removida a asserção de
  `BuyTab`; mantida a verificação de `InventoryPanel`/slots sem sobreposição com
  `Panel`/`Close`/`GoldBox`.
- Documentação atualizada: `README.md`, `docs/README.md`, `docs/PROGRESS.md`,
  `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/phases/32/PHASE32_CHANGELOG.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_REPORT.md`; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**); `CommerceService`/`CommerceSession`,
  `commerce.json`, carteira, ledger, save, mapas, dados e textos existentes preservados
  (estoque/limites/restock diário continuam no domínio; apenas a UI os omite). As chaves
  antigas de ajuda/estoque/limite/detalhe permanecem em `title-text.json`/`TitleKey` sem
  uso na UI. Sem novo asset, MGCB ou `Dnnn` (D107 mantido).

### Verificação

- Builds Debug (34,19 s) e Release (20,33 s) 0 warnings/0 erros; suíte
  **2.020/2.020** em Debug (35,75 s) e Release (33,42 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0
  (`275 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Logs em `/tmp/opencode/commerce-refine-*.log`; revisão visual/manual em `./play`
  `NOT VERIFIED` (o smoke não exercita o modal); sem commit/tag/push.

## Lançamento de pesca com barra de carga, bóia tremendo e fisgada por timing (29/12/2026)

### Adicionado

- `src/CCChaos.Game/Gameplay/Fishing/FishingCastRules.cs`: `EvaluatePower` (onda
  triangular 0→1→0 em 2 s), `IsMaxPower` (>0,99), `ResolveDistanceTiles` (mínimo 2
  tiles, proporcional à força, arredondamento e limite de alcance) e
  `BobberShakeOffset` (deslocamento determinístico -1..1 em passos de 50 ms).
- `tests/CCChaos.Engine.Tests/FishingCastTests.cs` (8 fatos: janela de 0,8 s,
  potência, máximo, distância, tremor, pouso exato, direção e recorrência de mordida).
- `docs/phases/30/captures/09-carregamento-lancamento-960x540.png` e 9 PNGs de captura
  regenerados em `docs/phases/30/captures/`.

### Alterado (código, dados, conteúdo e testes)

- `FishingWaterResolver.cs`: `TryResolveFacingCast`, `TryResolveAimedCast`,
  `TryResolveCastDirection` e `TryResolvePowerCast` para direção por clique/facing e
  pouso exato na água conforme a carga.
- `FishingEncounter.cs`: `RecurringBiteChannel = 0x56`, `DeriveRecurringBiteSeed` e
  `RollRecurringBiteSeconds` para nova espera quando a janela de mordida expira.
- `DemoScene.cs`: `FishingPhase` ganhou `Casting`; `BeginFishingCharge` e
  `ReleaseFishingCast` (custo 8 de energia, validações, pouso, encontro e estado);
  cancelamento por `UseTool` em `Waiting`; janela de mordida de 0,8 s com recorrência
  sem fuga; `DrawFishing` com barra procedural 38×9, `Máx`, linha, bóia, tremor e `!`.
- `DemoGame.cs`: `DrawFishingHud` só desenha o painel escuro no minijogo;
  `FishingStatusText` inclui `Casting`; dicas permanecem condicionadas à preferência.
- `DemoGame.Phase30Capture.cs`/`Program.cs`: 9º estágio `PreparePhase30Casting` com
  força 0,995.
- `Content/Data/fishing.json`: `biteWindowSeconds` 0,9→0,8 (tesouro 1,234 s/30 s e
  ajustes de espécies preservados da entrega anterior).
- `Content/Localization/title-text.json`: `FishingCastHint` e `FishingCastMax`.
- Documentação: `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md`, `docs/README.md`,
  `docs/phases/30/captures/README.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_REPORT.md`; `.omo/state.md` (ignorado).

### Não alterado

- `src/CCChaos.Engine` (Engine **KEEP**; nenhuma alteração); saves, mapas, atlas,
  `FishingIcons.png`, sprites, MGCB, `Dnnn` e dados de inventário/economia preservados.
  A barra, linha, `!` e fallback são procedurais; a bóia reutiliza o ícone provisório
  `bobber` existente.

### Verificação

- Builds Debug (15,58 s) e Release (12,71 s) 0 warnings/0 erros; suíte
  **2.031/2.031** em Debug (37,43 s) e Release (33,80 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/fishing-final-smoke-QMIOEJ` rc=0
  (`193 updates, 180 frames`, descarte 0/0/0, iluminação 0); `--phase30-capture`
  isolado rc=0 (`92 updates, 9 frames`, 9 PNGs); `git diff --check` limpo. Logs em
  `/tmp/opencode/fishing-final-*.log`. Inspeção visual apenas das imagens estáticas 09
  (barra verde + `Máx`) e 02 (bóia + `!`, sem painel preto); interação manual, áudio
  e aceite estético permanecem `NOT VERIFIED`. Sem commit, tag ou push; Fase 32 aberta.

## Encerramento da Fase 32 (31/12/2026)

Por solicitação explícita do proprietário, a Fase 32 foi encerrada em 31/12/2026 com
commit, tag anotada `phase-32` e push de `main`/tag para `origin`. O corte final inclui
as alterações finais de código, testes e documentação da revisão contínua, com builds
Debug/Release 0 warnings/0 erros, suíte **2.036/2.036** em Debug e Release (0 falhas/0
skips), `--validate-content src/CCChaos.Game` 0 erros/0 avisos, `--phase31-capture`
Release isolado rc=0 (15 PNGs, 446 updates/15 frames, descarte 0/0/0) e `git diff
--check` limpo. Revisão manual/interativa e aprovação estética permanecem `NOT
VERIFIED`; Fases 33+ não foram iniciadas.

## Atualização posterior — versão 0.3.2 e build local (31/12/2026)

- **Versão:** após o encerramento, a pedido do proprietário, `Directory.Build.props`
  passou de `0.2.9` para `0.3.2`; o título do painel Developer Tools e o `README.md`
  foram alinhados. O README registra que **0.3.2 corresponde à Fase 32 aceita**
  (commit `9cbd1d9`, tag `phase-32`).
- **Build local:** `scripts/publish.sh --version 0.3.2 --target both` (rc=0), com
  `--validate-content` 0 erros/0 avisos e `release_package.py verify` rc=0 nos dois
  pacotes. Artefatos em `artifacts/release/0.3.2/`:
  `CCChaos-0.3.2-linux-x64.tar.gz` (SHA-256
  `c100151303411d185ec83e4126b9af50e5070d4b5f645f2eb53b41ec0bb9c9af`),
  `CCChaos-0.3.2-win-x64.zip` (SHA-256
  `07d3710b137c66535afb52f0e7c2aa58f3dddf47e6131c757a527745c5336e26`), pastas
  publicadas e `SHA256SUMS`. `release.json`: `head: 9cbd1d9`, `dirty: true`,
  `version: 0.3.2`, SDK 10.0.403, runtime 10.0.14, MonoGame 3.8.6.
- **Limites:** a build 0.3.2 anterior foi substituída e não havia builds antigas
  (0.2.9/0.3.0/0.3.1) em `artifacts/release`, no home ou em `/tmp`; smoke gráfico não
  reexecutado nesta atualização; alterações de versão/documentação permanecem sem
  commit, tag ou push.
