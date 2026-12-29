# Fase 32 — Revisão de arquitetura (auditoria inicial)

## Escopo e método

Inspeção somente-leitura do código real, projetos, `.csproj`, `Content/`, `Data/` e
testes, confrontada com `AGENTS.md`, `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
`docs/DECISIONS.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md` e roadmap. Nenhuma
alteração de código foi feita nesta entrega.

## Fronteira Engine/Game

| Verificação | Resultado |
|---|---|
| `CCChaos.Engine` referencia `CCChaos.Game`? | Não (`.csproj` sem ProjectReference; busca por `CCChaos.Game` em `src/CCChaos.Engine` sem ocorrências) |
| `CCChaos.Engine.Contracts.Tests` referencia somente Engine? | Sim |
| Engine expõe mecanismos genéricos com call sites reais no Game? | Sim — ver tabela abaixo |
| Game contém política específica do jogo? | Sim — calendário semanal/estações, farming, pesca, foragem, economia, comércio, save DTOs, UI |

Capacidades da Engine examinadas nesta passagem:

| Componente | Dono / classificação | Observação da auditoria |
|---|---|---|
| `SimulationClock`, `SimulationScheduler`, `SimulationPauseController<TDomain>` | Engine (`KEEP`) | Clock racional com resto preservado; scheduler priority queue determinística com limites 256 callbacks/processo e 4096 pendentes; pausa cooperativa por domínio sem apagar motivos alheios. `DemoGame.UpdateGameplay` lança `InvalidOperationException` se `HasMoreDueEvents`; hoje o Game agenda apenas `DiagnosticBoundaryTicks`, então o limite é guarda de contrato, não bug reproduzível. |
| `JsonSaveStore<T>` | Engine (`KEEP`, ver F32-004) | Escrita atômica via arquivo temporário + troca; valida versão com `SaveMigrationGuard`; em excesso de tamanho retorna falha e apaga o temporário, sem publicar no slot existente. Serializa antes de checar `_maxFileBytes`. |
| `SceneManager`, `Camera2D`, `PresentationLayout`, `SpriteRenderer`, `ScreenFade` | Engine (`KEEP`) | Cena prepara/commita troca; câmera e layout compartilham origem/transform; renderer usa `RenderTarget2D` redimensionável, `PointClamp`, passes ordenados e escala de UI com snap; fade genérico reutilizado por `_dayFade` e `_areaFade`. |
| `Input`: `ActionInput`, `CompositeInputSource`, `GameplayInputGate`, `HoldInputTracker`, `TileCollision`, `TileGridQuery` | Engine (`KEEP`) | Ações indexadas por enum, supressão até release, barreira modal, alcance/linha de visão em grade e BFS determinístico. |
| `ContainerTransaction`, `DeterministicRandom`, `ParticlePool` | Engine (`KEEP`) | Transação atômica com revisão esperada; SplitMix64 com estado explícito/restauração; pool de partículas com span e emissão determinística. |
| `TileMapRenderer` | Engine (`KEEP`) | `DrawLayer` itera apenas células visíveis sem LINQ/alocação por chamada; `Owns` é O(camadas) apenas em métodos de célula única. |
| `WorldState`/`AreaWorldState` | Engine (`KEEP`, ver F32-003) | Estado persistente por área, bloqueadores independentes; `GetAll()` retorna `IReadOnlyCollection` sobre `Dictionary.Values`. |

## Transações e integridade de estado (Game)

- **Save/load (F9 / `LoadSavedScene` / `RestoreLoadedData`):** o candidato é lido,
  migrado/validado e restaurado em estado local antes de `PublishScene`; falhas de
  leitura/validação restauram ou preservam o estado vivo e descartam a cena candidata.
  `DemoSaveData.Validate` cobre calendário, tempo, clima, áreas, jogador, NPCs, objetos
  colocados, solo/cultivos, estufa, árvores frutíferas, inventário, combate, energia,
  carteira, remessa, resumo, comércio, pesca, foragem, áudio e perfil.
- **Transição diária (`DayTransitionRunner`):** clona farming/foraging/árvores
  frutíferas, avança o dia no candidato, valida, cria cena, grava e só então publica;
  falha de validação descarta a cena e notifica; falha de gravação descarta a cena via
  `finally`. `ForagingSession.AdvanceDay` é idempotente por `LastProcessedDay`.
- **Inventário (`Inventory`/`InventoryEdit`):** 12 slots, `Revision` monotônica,
  restauração valida item/quantidade/ferramenta única/qualidade; edição de cursor mantém
  candidato até entrega integral e publica com revisão esperada, sem perda em conflito.
- **Forragem (`ForagingSession`):** estado explícito, orçamento e evento persistidos,
  `BlocksCell` O(n) sobre árvores (fora do loop de movimento; impacto menor), listas de
  apresentação com LINQ por chamada (F32-002).

## Padrões de ciclo de vida e recursos

- `DemoGame` inicializa recursos em `LoadContent`, troca cenas via `SceneManager`,
  libera targets/texturas próprios e mede descarte; smokes reportaram descarte 0/0/0 e
  iluminação 0.
- 4 recursos próprios de iluminação são criados no boot e liberados no encerramento,
  conforme logs de smoke.
- `SpriteRenderer` mantém um único `RenderTarget2D` redimensionável e proíbe troca de
  escala dentro do frame.

## Documentação × estado real

- `README.md` (linha 7), `docs/ARCHITECTURE.md` (linhas 7, 15), `docs/GAME_DEVELOPMENT_GUIDE.md`
  (linha 7), `docs/PROGRESS.md` (linha 27, seção datada de 27/12) e o roadmap
  (`docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`, linha 9) afirmavam que a
  Fase 32 não havia sido iniciada. Os ponteiros de estado atuais foram atualizados nesta
  entrega (F32-001), preservando o histórico datado.
- O roadmap mantém a seção "Fase 32 — Minas, geologia e aventura subterrânea" (linha
  123) e as fases seguintes (33–51) como planejamento não executado. Conflito de
  numeração/escopo registrado como `F32-005` (`OWNER_DECISION_REQUIRED`); nenhuma
  renumeração foi feita.
- Registros históricos de fases anteriores que citam "Fase 31 não foi iniciada" ou
  contagens antigas foram preservados por serem datados; não são regressões atuais.

## Suspeitas descartadas / limites observados

- `DemoSaveData.Validate` inclui validação de clima (`ValleyWeather.Validate`); a
  suspeita de omissão foi descartada.
- `SimulationScheduler` rejeita agendamento `<= CurrentTimeTicks`, processamento
  reentrante e retrocesso de tempo; `DiscardDue` descarta vencidos sem executar.
- `SimulationClock` usa `OverflowException` ao exceder `long` de ticks (séculos de
  tempo simulado); não há caminho de jogo real para o limite.
- Não foram encontrados `TODO`/`FIXME`/`HACK`/`XXX` em `src/` ou `tests/`.

## Decisão de ownership desta entrega

Nenhuma alteração de código foi autorizada/executada nesta auditoria inicial. Para os
achados abertos: F32-002 e F32-003 são candidatos a cache/otimização de apresentação no
Game e/ou exposição somente-leitura na Engine, sem mover regras de jogo; F32-004 é
ajuste localizado na Engine (`JsonSaveStore`) com testes de limite; F32-005 depende de
decisão do proprietário.

## Ajuste posterior — Auto Run (28/12/2026)

A pedido do proprietário dentro da Fase 32 contínua, a opção **Corrida automática**
(`PlayerMenuPreferences.AutoRun`, `TitleKey.MenuAutoRun`) foi adicionada ao menu Opções
com padrão ligado (`Shift` caminha) e movimento por `DemoScene.CalculateMoveSpeed`
(`running = autoRun != sprintHeld`). A mudança permaneceu no **Game** (`EXTEND` em
persistência/UI/movimento já existentes, incluindo o callback `() => AutoRunEnabled` de
`DemoGame.CreateScene`); a **Engine** ficou **KEEP** e nenhum arquivo de
`src/CCChaos.Engine` foi alterado. Detalhes em `PHASE32_REPORT.md`, D107 e
`docs/ARCHITECTURE.md`.

## Ajuste posterior — HUD vertical de estamina e vida (28/12/2026)

A pedido do proprietário, as barras horizontais de estamina e vida foram substituídas
por barras verticais originais desenhadas em código no passe de UI. `DemoHudLayout`
concentra a geometria (largura 12, gap 2, energia 12×72 à direita, vida 12×54 à
esquerda, margem direita 4 e subida acima da hotbar em escalas altas) e o `DemoGame`
desenha molduras, placas `E`/`H`, interior e preenchimento com `DrawRectangle`, sem
novo asset. A mudança é **Game EXTEND** (`DemoHudLayout`, `DemoGame`); a **Engine
permaneceu KEEP** e nenhum arquivo de `src/CCChaos.Engine` foi alterado. Detalhes e
verificação em `PHASE32_REPORT.md` e `PHASE32_TEST_MATRIX.md`.

## Ajuste posterior — Leitura ao pairar sobre estamina e vida (28/12/2026)

A leitura `atual/máximo` do hover foi adicionada como apresentação específica do
jogador: `DemoHudLayout` concentra hit testing e posição, `DemoPlayerMeterTooltipView`
formata e desenha com `SpriteRenderer.DrawText`, e `DemoGame` chama o view apenas no
bloco de gameplay normal em que as barras existem. A **Engine permaneceu KEEP**:
`SpriteRenderer` já oferecia desenho de texto/formas, e nenhum mecanismo genérico novo
de UI, input ou tooltip foi necessário. A mudança é **Game EXTEND**, sem alteração em
`src/CCChaos.Engine` e sem novo asset.

## Ajuste posterior — Colapso obrigatório e snapshot opcional (28/12/2026)

O colapso por energia ou às 26:00 não pode ser bloqueado pelo snapshot opcional de
`--dev-tools`. `DeveloperTransitionSnapshotAttempt` e
`DemoGame.CaptureDeveloperTransitionSnapshot` separam captura bem-sucedida, falha
recuperável e bloqueio de sono voluntário; `DemoGame.TryStartDayTransition` segue com
o snapshot válido para rewind quando disponível, mas conclui a transação canônica única
do `DayTransitionRunner` no colapso obrigatório e registra rewind indisponível no
status. A validação de `EnergySaveData` não foi relaxada, o save/rewind explícito
permanecem estritos e o retry de fade só ocorre em falha real de validação/escrita.
A mudança é **Game EXTEND** (`DemoGame`, `DemoGame.DeveloperTools`,
`DeveloperPanelState`); a **Engine permaneceu KEEP** — `DayTransitionRunner`,
`SimulationClock`, `ShippingSummary` e o store existentes já sustentavam o fluxo sem
API genérica nova.

## Ajuste posterior — Repetição contínua ao segurar UseTool (28/12/2026)

A pedido do proprietário, segurar o uso da ferramenta (`UseTool` por clique esquerdo
ou `C`) passou a repetir golpes em alvos danificáveis. `ToolUseHold` (Game, NEW,
`Gameplay/Tools/ToolUseHold.cs`) é um helper puro que lembra item e origem ao armar o
golpe, aceita `MarkImpact` apenas quando o impacto é repetível e decide `WantsRepeat`
somente após a timeline terminar, com alvo disponível e botão pressionado; mouse exige
ponteiro não consumido/layout atual/alvo de cursor e teclado usa o alvo direcional.
`DemoScene` marca repetível apenas árvore silvestre `Damaged` e recurso com `Blocks`
após sucesso (não ação concluída/removida, falha, semente, rega, sprinkler ou árvore
frutífera), inicia o próximo golpe sem fila ou mutação dupla e reseta em
cancelamento/saída; `Observe` desarma ao soltar ou trocar o item, e modal/foco usam o
cancelamento existente. A mudança é **Game EXTEND** (`ToolUseHold` + `DemoScene`); a
**Engine permaneceu KEEP** — `AttackTimeline`, `ActionInput`, `MouseInputSource` e a
barreira de input existentes já atendiam, sem mecanismo genérico novo. Testes em
`ToolUseHoldTests` (5 fatos, incluindo integração com `ToolActionState` em 475 ms);
suíte **1.916/1.916** em Debug e Release. A revisão manual do clique/tecla segurados
permanece `NOT VERIFIED` e a Fase 32 segue aberta.

## Ajuste posterior — Janela de dicas oculta pela preferência (28/12/2026)

A faixa preta de dicas não deve ser forçada durante uso de ferramentas, coleta, pesca,
combate ou barreira quando **Dicas e diagnósticos** está desligada. A regra pura ficou em
`DemoUiState.ShouldShowHintStrip(developerPanelOpen)`: `ShowDiagnosticsAndHints` ativo e
sem menu, prompt de sono ou painel de desenvolvedor. `DemoGame.Draw` usa a mesma regra
como única condição de desenho; o consumo de ponteiro pela faixa permanece atrelado a
`headerVisible` (`ShowDiagnosticsAndHints`). `DemoScene.EssentialFeedback` e o
temporizador `_feedbackRemaining` foram removidos, mantendo `_farmingStatusText` como
texto de `StatusText` para o modo diagnóstico. A mudança é **Game EXTEND**
(`DemoUiState`, `DemoGame`, `DemoScene`); a **Engine permaneceu KEEP** — `SpriteRenderer`,
`ActionInput` e `SpriteFont` existentes já atendem, sem API genérica nova. O teste
`DemoUiStateTests.HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`
cobre preferência desligada, ativada, menu, prompt de sono e painel; suíte
**1.917/1.917** em Debug e Release. A confirmação visual/manual permanece
`NOT VERIFIED`.

## Hotbar dinâmica, Travar barra de ferramentas e HUD superior (28/12/2026)

A política de colocação da hotbar foi isolada em `DemoHotbarPlacement` (Game, puro):
`ShouldRaise` (histerese de 2 px), `Opacity` (travada, 1→0,35), `RaisedBounds` (topo
`y = 4` sem HUD superior ou abaixo do cabeçalho em `76`/`105` em 480×270) e
`TopHudOffsetY` (15 quando a barra ocupa o topo). `DemoUiState` mantém a geometria
dinâmica e cacheia o `SlotGridLayout` elevado; `DemoGame.Update` deriva os bounds
lógicos do personagem da câmera/`PlayerSize`/`UiScale`, e desenho, hover, clique,
tooltip e `DemoUiPointer` consomem a mesma geometria. `DemoGame.DrawCalendarText` e
`DrawEconomyHud` aplicam o deslocamento vertical ao relógio/calendário e ao ouro;
`DemoHotbarView` aplica a opacidade sem alocação. A preferência
`PlayerMenuPreferences.LockToolbar` (`init`, default `false`) preserva o JSON legado e
`TitleKey.MenuLockToolbar` (`Travar barra de ferramentas`/`Lock Toolbar`) entra nas
Opções. **Ownership:** Game **EXTEND**, Engine **KEEP** (`SlotGridLayout`,
`UiScaleTransform` e `Camera2D` existentes); sem novo `Dnnn`. Testes em
`DemoHotbarPlacementTests`, `DemoUiStateTests`, `DemoUiPointerTests`, `PlayerMenuTests`
e `TitleIntegrationTests`; suíte **1.930/1.930** em Debug e Release, `--validate-content`
0/0 e smokes Release isolados rc=0. Confirmação visual/manual em `./play` permanece
`NOT VERIFIED`.

## Saída automática de construções por contato (28/12/2026)

A política de gatilho por contato ficou em `TransitionInteraction.TriggersOnContact`
(Game) sobre os dados autorados dos mapas; `TransitionInteraction.Find` permanece
exclusivo para transições com `RequiresInteraction` (entradas da casa/estufa e retorno
do bosque). `DemoScene.Update` usa o helper no contato e o fade de área já existente
(`DemoGame` + `ScreenFade`) cobre a transição. **Ownership:** Game **EXTEND** (política
e dados, sem mecanismo genérico novo); Engine **KEEP** — `ScreenFade` e o loop de
atualização existentes já atendiam. Sem novo `Dnnn` (D107 mantido); `Farmhouse.tmj` e
`Greenhouse.tmj` alterados, `Farm.tmj`/`EcologyGrove.tmj` preservados; testes em
`TransitionInteractionTests`, `ContentStructureTests` e `GreenhouseMapTests`. Suíte
**1.930/1.930**, `--validate-content` 0/0 e smoke Release isolado rc=0; confirmação
visual/manual em `./play` permanece `NOT VERIFIED`.

## Casa compacta, arte provisória e revisão `phase32-1` (28/12/2026)

**Classificação:** Game **EXTEND**; Engine **KEEP** (nenhuma alteração em
`src/CCChaos.Engine`). Os dados de mapa/props (`Farmhouse.tmj`, `props.json`,
`Props.png`) e a arte provisória original dos quatro móveis pertencem ao Game, conforme
`docs/ART_PRODUCTION.md`; a migração/reconciliação em `DemoSaveData` usa contratos já
existentes do Game/Engine (`TileCollision`, `MapAssets`, `PlaceableCatalog` e props),
sem necessidade de mecanismo genérico novo. `SaveMigrationGuard` apenas amplia a cadeia
aceita (`phase25-1`, `phase29-1`, `phase29-2` → `phase32-1`), preservando a síntese de
NPCs por revisão e exigindo baús; `DemoGame.RestoreLoadedData` injeta `playerSize` e o
resolvedor de props. Objetos colocados inválidos são realocados deterministicamente
com o footprint real ou a migração falha com `InvalidDataException` sem espaço livre;
jogador/NPCs inválidos vão para o `start` da casa. Sem novo `Dnnn` (D107 mantido); sem
commit/tag/push; Fase 32 continua aberta e Fases 33+ não foram iniciadas.

## Cartão superior do HUD (28/12/2026)

**Classificação:** Game **EXTEND**; Engine **KEEP** (nenhuma alteração em
`src/CCChaos.Engine`). A política visual e a geometria do HUD superior ficam no Game:
`DemoHudLayout` (constantes do cartão e `GetHudCardBounds` puro), `DemoHudCardView`
(desenho estático por `SpriteRenderer.DrawRectangle`/`DrawSprite`/`DrawText`, sem
alocação por frame), `HudCardAtlas` (contrato do atlas provisório original
`Sprites/UI/HudCard`, 128×32, 16 células, frames de clima/estação/moeda),
`DemoHotbarPlacement.TopHudOffsetY` (17 em 480×270 com hotbar elevada, baseado na altura
do cartão), `DemoGame` (data/horário/estação separados e `DrawHudCard` sob as mesmas
condições de menu/painel), e o pipeline `Content.mgcb`/`assets.json`/`ContentValidator`.
A Engine só fornece os mecanismos já existentes (`SpriteRenderer`, `SpriteFont`, escala
lógica e hotbar), sem API genérica nova. `calendarFormat`/`dateFormat` permanecem no
contrato de `settings.json`/`DemoConfiguration`/`GameCalendar`; o cartão apenas desenha
data e hora em campos próprios. A arte provisória original está registrada em
`docs/ART_PRODUCTION.md` e `docs/phases/32/art/` (`provisional`). Sem novo `Dnnn` (D107
mantido); testes `HudCardAtlasTests`, `DemoHudLayoutTests`, `DemoHotbarPlacementTests`,
`DemoUiStateTests` e `ContentValidatorTests` (suíte **1.940/1.940** em Debug e Release,
builds 0/0, `--validate-content` 0/0, captura e smoke Release isolados rc=0).
`OWNER_VISUAL_REVIEW = NOT VERIFIED`; Fase 32 aberta e Fases 33+ não iniciadas.
