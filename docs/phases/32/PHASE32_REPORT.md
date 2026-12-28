# Relatório da Fase 32 — Revisão estrutural e técnica abrangente

## Estado desta entrega

**Fase 32 contínua — auditoria inicial e linha de base concluídas (28/12/2026).**
A Fase 32 não é um lote fechado com tamanho ou escopo predeterminados: ela permanece
aberta até declaração explícita de encerramento pelo proprietário. Esta entrega não
altera código, conteúdo, arte, dados ou saves; registra a linha de base real, o plano
curto de auditoria e os achados iniciais priorizados/classificados. Nenhuma Fase 33–53
foi iniciada e nenhum scaffold foi criado.

**Entrega posterior na mesma fase (28/12/2026):** ajuste **Corrida automática
(Auto Run)** no menu Opções, ajuste visual do **HUD vertical de estamina e vida**,
**leitura numérica ao pairar sobre as barras** e **correção do colapso obrigatório de
energia sob `--dev-tools`**, descritos nas seções próprias abaixo; a fase permanece
aberta.

## Objetivo e limites

- Revisar tecnicamente a solução, a fronteira `CCChaos.Engine`/`CCChaos.Game`, o ciclo
  MonoGame e recursos, tempo/determinismo, mundo/colisão/navegação, entidades/NPCs,
  inventário/containers/transações, persistência/migrações, renderização/UI/entrada,
  efeitos/partículas, testes, desempenho/memória e documentação.
- Classificar achados com evidência concreta; suspeitas não são registradas como bug.
- Não reescrever sistemas, não trocar MonoGame/DesktopGL/pipeline/renderer, não adicionar
  ECS/IoC/event bus/reflection/job system/scripting nem mecânicas de gameplay.
- Não tocar saves pessoais: toda prova de runtime usou diretórios isolados em
  `/tmp/opencode/phase32-audit/`.
- Git somente leitura: sem stage, commit, tag, push, reset, clean, checkout/switch,
  rebase, merge, cherry-pick ou branch.

## Linha de base real (resumo)

| Verificação | Resultado | Log |
|---|---|---|
| Build Debug (`--no-restore -m:1`) | 0 warnings, 0 erros (37,65 s) | `/tmp/opencode/phase32-audit/baseline-core.log` |
| Testes Debug | **1.895/1.895**, 0 falhas, 0 skips (34 s 503 ms) | idem |
| Build Release (`--no-restore -m:1`) | 0 warnings, 0 erros (18,99 s) | idem |
| Testes Release | **1.895/1.895**, 0 falhas, 0 skips (30 s 235 ms) | idem |
| `--validate-content src/CCChaos.Game` (Release) | 0 erros, 0 avisos | `/tmp/opencode/phase32-audit/validate-content.log` |
| Smoke Release isolado `--frames 180` | rc=0; `3738 updates, 180 frames`; descarte 0/0/0; iluminação 0 | `/tmp/opencode/phase32-audit/smoke-release.log` |
| Repetição isolada do smoke Release | rc=0; `194 updates, 180 frames`; descarte 0/0/0; iluminação 0 | `/tmp/opencode/phase32-audit/smoke-release-repeat.log` |

O primeiro smoke registrou throttling inicial (~0,1–1 FPS/UPS até 30, intervalo de
~10,97 s) antes de estabilizar em ~58–59 FPS; a repetição isolada não reproduziu o
mesmo padrão (~47–60 FPS desde o início). A causa não foi atribuída e o evento ficou
como `F32-006` (`NOT_VERIFIED`). Detalhes em `PHASE32_BASELINE_REPORT.md` e
`PHASE32_RUNTIME_VALIDATION.md`.

## Achados iniciais priorizados

Registro completo, com evidência, impacto, menor correção, alternativas, testes e risco
de regressão, em `PHASE32_FINDINGS.md`.

| ID | Classificação | Prioridade | Estado | Verificação | Resumo |
|---|---|---|---|---|---|
| F32-001 | `POTENTIAL_IMPROVEMENT` | P4 | `FIXED_PENDING_OWNER_REVIEW` | PASS | Documentos canônicos diziam "Fase 32 não iniciada"; ponteiros de estado sincronizados nesta entrega, preservando histórico datado. |
| F32-002 | `PERFORMANCE_FINDING` | P4 | `OPEN` | PARTIAL | `DemoScene.DrawForaging` chama `ActiveForMap`/`TreesForMap`/`BushesForMap` por frame; LINQ aloca listas/views e há busca linear de espécie por arbusto/árvore. |
| F32-003 | `POTENTIAL_IMPROVEMENT` | P4 | `OPEN` | NOT VERIFIED | `AreaWorldState.GetAll()` exposto como `IReadOnlyCollection` sobre `Dictionary.Values`; possível boxing do enumerador struct em `foreach` por frame (`DrawPlaceables`, `RebuildStaticDrawItems`). |
| F32-004 | `POTENTIAL_IMPROVEMENT` | P4 | `OPEN` | PARTIAL | `JsonSaveStore.Save` serializa o candidato inteiro antes de validar `_maxFileBytes`; rejeita sem publicar/corromper, mas o custo/uso de disco ocorre antes do limite. |
| F32-005 | `OWNER_DECISION_REQUIRED` | P4 | `OPEN` | PASS | O roadmap ainda reserva "Fase 32 — Minas, geologia e aventura subterrânea"; o número 32 foi usado pelo proprietário para a revisão estrutural/técnica contínua. |
| F32-006 | `NOT_VERIFIED` | P3 | `OPEN` | NOT VERIFIED | Throttling inicial no primeiro smoke Release não reproduzido na repetição isolada; causa não identificada. |
| F32-007 | `POTENTIAL_IMPROVEMENT` | P4 | `OPEN` | PARTIAL | Referências diretas esparsas em testes para alguns componentes (`ForagingTransaction`, `SpriteRenderer`, contratos pontuais de Engine); mapeamento em `PHASE32_TEST_MATRIX.md`. |

Nenhum `CONFIRMED_BUG`, `ARCHITECTURAL_DEFECT` ou `DATA_OR_SAVE_RISK` foi confirmado
nesta primeira passagem. Áreas auditadas sem defeito confirmado e limites observados
estão em `PHASE32_ARCHITECTURE_REVIEW.md`.

## Decisão de ownership Engine/Game

A auditoria inicial não encontrou violação da fronteira: `CCChaos.Engine` não referencia
`CCChaos.Game`, e o projeto `CCChaos.Engine.Contracts.Tests` referencia somente a
Engine. As recomendações de F32-002/F32-003 são de apresentação/cache no Game ou de
exposição somente-leitura na Engine sem mover regras de jogo. Nenhuma mudança de
ownership foi executada nesta entrega. O ajuste posterior de Auto Run estendeu somente
políticas do Game (persistência/UI/movimento já existentes); a Engine permaneceu
**KEEP**.

## Ajuste posterior — Corrida automática (Auto Run) (28/12/2026)

Dentro da Fase 32 contínua, a pedido do proprietário, foi adicionada a opção **Corrida
automática** (`TitleKey.MenuAutoRun`, pt-BR "Corrida automática", en "Auto Run") na aba
Opções do menu do jogador, com padrão ligado como no Stardew Valley: correr é o
movimento normal e `Shift` desacelera para caminhada; desligada, `Shift` corre.

- **Preferência/persistência:** `PlayerMenuPreferences.AutoRun` (`init`, default `true`)
  fora do construtor posicional; `title-options.json` legado sem `autoRun` carrega
  ligado; gravação atômica no catálogo local, separada do save do mundo.
- **UI/movimento:** linha entre `MenuSnow` e `MenuControls`, cache/refresh e persistência
  antes de aplicar; `DemoGame` expõe `AutoRunEnabled` e `DemoScene.CalculateMoveSpeed`
  aplica `running = autoRun != sprintHeld` sobre `RunSpeedMultiplier` preservando o
  multiplicador de energia; `DemoAction.Sprint` permanece inalterado para comércio e
  demais usos. `settings.json` mostra `Shift: correr/andar`.
- **Ownership:** Game **EXTEND**; Engine **KEEP** (nenhuma alteração em
  `src/CCChaos.Engine`). Decisão registrada em `docs/DECISIONS.md` D107.
- **Verificação:** builds Debug/Release 0 warnings/0 erros, **1.900/1.900** testes em
  Debug e Release (logs `/tmp/opencode/autorun-*.log`), `--validate-content` 0 erros/0
  avisos, smoke Release isolado `--frames 180` rc=0 (`237 updates, 180 frames`, descarte
  0/0/0, iluminação 0). O primeiro intervalo do smoke registrou 6.516,54 ms antes de
  ~59,6–59,8 FPS (mesmo padrão de F32-006, sem causa atribuída).
- **Limites:** revisão visual/manual e interação física do proprietário `NOT VERIFIED`;
  sem arte nova; sem commit/tag/push; Fase 32 aberta, Fases 33+ não iniciadas.

## Verificação e limitações

- **Executado:** builds e testes Debug/Release, `--validate-content`, dois smokes
  Release isolados, inspeção estática de código, dependências e documentação.
- **Não executado:** revisão visual/manual do proprietário, percurso físico de
  gameplay, capturas novas, benchmark dedicado de alocação/tempo de quadro, teste em
  Windows/Android. Arte permanece provisória e a aprovação estética é exclusiva do
  proprietário (`BLOCKED_OWNER_ASSET` para arte final).
- Logs e saves temporários vivem em `/tmp/opencode/phase32-audit/` e não são
  rastreados pelo Git.

## Documentos desta entrega

- `PHASE32_BASELINE_REPORT.md` — ambiente, Git, comandos e resultados reais.
- `PHASE32_ARCHITECTURE_REVIEW.md` — fronteira Engine/Game, inventário de auditoria e
  decisão KEEP/EXTEND/MOVE/NEW (sem alterações de código).
- `PHASE32_FINDINGS.md` — registro estruturado de achados e suspeitas descartadas.
- `PHASE32_TEST_MATRIX.md` — projetos, contagem e cobertura direta/indireta.
- `PHASE32_RUNTIME_VALIDATION.md` — smokes, alocações observadas, descarte e lacunas.
- `PHASE32_CHANGELOG.md` — arquivos criados/editados nesta entrega documental.
- `PHASE32_REPORT.md` — este resumo.

## Próximo passo permitido

Aguardar exigências específicas do proprietário para a Fase 32. Não encerrar a fase,
não iniciar Fases 33+ e não executar operações Git mutáveis sem autorização explícita.

## Ajuste posterior — HUD vertical de estamina e vida (28/12/2026)

Dentro da Fase 32 contínua, a pedido do proprietário, a estamina foi redesenhada como
barra vertical original no canto inferior direito, seguindo a disposição do HUD de
Stardew Valley; a vida acompanha o conjunto à esquerda.

- **Geometria:** `DemoHudLayout` define largura 12, gap 2, energia 12×72 e vida 12×54.
  Em 480×270: energia `(464,194,12,72)` e vida `(450,212,12,54)`, base no fundo da
  hotbar e margem direita 4; em 150% (320×180) sobem acima da hotbar: energia
  `(304,70,12,72)` e vida `(290,88,12,54)`. A validação interna cobre viewport,
  barra de dicas, hotbar e separação.
- **Desenho:** pixels lógicos originais em código via `DrawRectangle`, sem novo asset
  nem cópia de pixels/paleta: moldura âmbar em bisel, contorno, placa superior `E`/`H`
  3×5, interior marfim e fill de baixo para cima. Sem rótulos numéricos. Energia
  preserva limiares verde/amarelo (<20)/vermelho (<15); vida preserva cores, flash de
  dano e acento de guarda. Modais ocultam as barras; removido `GetPlayerHealthBounds`.
- **Ownership:** Game **EXTEND**; Engine **KEEP** (nenhuma alteração em
  `src/CCChaos.Engine`).
- **Verificação:** builds Debug/Release 0/0; **1.901/1.901** testes em Debug e Release;
  `--validate-content` 0/0; smoke Release isolado rc=0 (`243 updates, 180 frames`,
  descarte 0/0/0, iluminação 0); captura Phase 31 isolada rc=0 com 12 PNGs em
  `/tmp/opencode/stamina-capture` e inspeção do PNG nativo 480×270 da barra de energia
  cheia no canto inferior direito. Logs em `/tmp/opencode/stamina-*.log`.
- **Limites:** aceitação estética/manual do proprietário, estados de energia baixa,
  dano/guarda e escalas 75–150% em execução interativa permanecem `NOT VERIFIED`; ar
  original provisória até revisão do proprietário; sem commit/tag/push; Fase 32 aberta.

## Ajuste posterior — Leitura ao pairar sobre estamina e vida (28/12/2026)

Dentro da Fase 32 contínua, a pedido do proprietário, o HUD passou a mostrar a
quantidade restante ao pairar o ponteiro sobre a barra de estamina ou de vida, no
formato `atual/máximo` e sem caixa, como no Stardew Valley.

- **Hit testing e posição:** `DemoHudLayout.HitTestPlayerMeters` testa os retângulos
  exatos das barras (vida somente se visível; vão de 2 px inerte). O texto fica 4 px à
  esquerda de todas as barras visíveis, 10 px abaixo do topo da barra apontada e é
  limitado à margem lógica de 4 px; `GetPlayerMeterTooltipBounds` é validado em
  320×180, 480×270 e 720×405 sem sobrepor barras ou hotbar.
- **Desenho e regras:** `DemoPlayerMeterTooltipView` usa a fonte `Diagnostics` e
  `SpriteRenderer.DrawText` (energia marfim, vida salmão, sombra de 1 px), sem criar
  recursos nem consumir cliques. Energia trunca o atual em ≥ 0 e arredonda o máximo;
  vida limita ao intervalo válido. A leitura só é desenhada no bloco de gameplay
  normal das barras: diálogo, menu, prompt de sono e painel de desenvolvedor ocultam
  tudo; sem ponteiro lógico ou layout atual, nada aparece. O tooltip de item preserva
  sua geometria e reserva.
- **Ownership:** Game **EXTEND** (`DemoHudLayout`, `DemoPlayerMeterTooltipView`,
  `DemoGame`); Engine **KEEP** (nenhuma alteração em `src/CCChaos.Engine`).
- **Verificação:** builds Debug/Release 0/0; **1.907/1.907** testes em Debug e Release
  (3 fatos novos em `DemoHudLayoutTests` e 3 em `DemoPlayerMeterTooltipTests`);
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`192 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente);
  `git diff --check` limpo; logs em `/tmp/opencode/hover-*.log`.
- **Limites:** a confirmação visual/interativa do hover pelo proprietário (energia e
  vida, valores baixos, escalas 75–150%) permanece `NOT VERIFIED`; sem nova captura
  nesta entrega; sem commit/tag/push; Fase 32 aberta e Fases 33+ não iniciadas.

## Ajuste posterior — Colapso de energia e snapshot opcional de desenvolvedor (28/12/2026)

Dentro da Fase 32 contínua, a pedido do proprietário, o colapso por energia deixou de
ficar preso ao fade de ida e volta e passou a concluir o dia, despertar às 06:00 do dia
seguinte e exibir a remessa noturna quando houver itens enviados, como no Stardew Valley
(colapso em energia ≤ -15 ou às 26:00, despertar no dia seguinte e resumo noturno de
remessas).

- **Causa raiz:** `DemoGame.TryStartDayTransition` tratava o snapshot de `--dev-tools`
  como pré-requisito de qualquer transição. Em `CurrentEnergy <= -15`,
  `EnergySaveData.Capture` rejeita corretamente o estado (validação estrita mantida), o
  snapshot falhava e `UpdateDayTransitionFade` reabria o fade e rearmava o retry de 1 s
  indefinidamente, produzindo a tela piscando sem avançar o dia.
- **Correção:** `DeveloperTransitionSnapshotAttempt` e
  `DemoGame.CaptureDeveloperTransitionSnapshot` capturam e validam o snapshot opcional
  devolvendo snapshot ou falha. O snapshot segue obrigatório no sono voluntário e no
  avanço explícito do painel (falha mantém bloqueio e notificação), mas é opcional no
  colapso obrigatório (energia ou 26:00) e no avanço forçado do relógio. No colapso, a
  única transação canônica do `DayTransitionRunner` conclui e o status do painel
  registra `Transição canônica concluída; rewind indisponível: ...`, com
  `_developerDirty=false`, `_developerOverrideUnsimulated=false` e checkpoint de clima
  limpo; save e rewind explícito continuam estritos.
- **Fluxo e remessa:** o candidato do runner calcula a energia de despertar, limpa a
  exaustão, vende a caixa de remessa uma vez, credita o pagamento e anexa o
  `ShippingSummary` pendente; `DemoGame` publica o resumo e a apresentação noturna
  bloqueia o gameplay até a dispensa. Falhas reais de validação/escrita preservam o
  retry do colapso; a falha de snapshot não aciona mais fade repetido.
- **Ownership:** Game **EXTEND** (`DemoGame`, `DemoGame.DeveloperTools`,
  `DeveloperPanelState`); Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  o runner transacional e o relógio existentes já atendiam.
- **Verificação:** 2 fatos novos em `DeveloperPanelStateTests` (snapshot
  desabilitado/falho/obrigatório x voluntário, snapshot válido e propagação de erro
  inesperado) e `Theory` com 2 casos em `DayTransitionTransactionTests` (colapso em
  `-15` e `-16.5` antes de 26:00 com energia de despertar > 0, exaustão limpa, remessa
  vendida, ouro creditado e `ShippingSummary` pendente); builds Debug/Release 0/0;
  **1.911/1.911** testes em Debug e Release; `--validate-content` 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`229 updates, 180 frames`, descarte 0/0/0,
  iluminação 0, save temporário ausente; primeiro intervalo com 5.945,28 ms antes de
  ~59,5–60,1 FPS, coerente com F32-006); logs em `/tmp/opencode/collapse-*.log`;
  `git diff --check` limpo.
- **Limites:** o colapso em si (energia ≤ -15 e 26:00) não foi dirigido interativamente
  nesta entrega; a prova é de helpers/runner/validação e o proprietário deve confirmar
  em `./play` que o fade ocorre uma vez, o dia avança para 06:00 e o resumo aparece e
  pode ser dispensado. Revisões visuais anteriores do HUD/hover/Auto Run permanecem
  `NOT VERIFIED`; sem commit/tag/push; Fase 32 aberta e Fases 33+ não iniciadas.

## Consolidação documental (28/12/2026)

Passagem exclusivamente documental para fechar os ponteiros e artefatos da Fase 32
após as cinco entregas (auditoria/linha de base, Auto Run, HUD vertical, leitura no
hover e colapso obrigatório sob `--dev-tools`):

- `README.md`: item **6e** no roteiro de aceite manual (Auto Run, HUD vertical/hover
  e colapso em `./play`), link para este relatório e registro `D001`–`D107`.
- `docs/README.md` e `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`:
  descrição da Fase 32 atualizada com os quatro ajustes posteriores.
- `docs/ARCHITECTURE.md`: snapshot datado em 28/12/2026 com suíte 1.911/1.911 e seções
  finais de HUD vertical/hover e colapso obrigatório; `docs/GAME_DEVELOPMENT_GUIDE.md`:
  metadados e seção final equivalentes.
- `PHASE32_BASELINE_REPORT.md` (tabela consolidada após HUD/hover/colapso) e
  `PHASE32_ARCHITECTURE_REVIEW.md` (seção do HUD vertical).
- `docs/PROGRESS.md`, `PHASE32_CHANGELOG.md` e `.omo/state.md` (ignorado pelo Git).
- `docs/DECISIONS.md` mantém apenas D107 (Auto Run): HUD vertical, hover e colapso são
  extensões/correções locais do Game, sem novo contrato arquitetural, migração ou
  exceção que justifique outro `Dnnn`.

Nenhum código, teste, conteúdo, arte ou save foi alterado nesta passagem; nenhuma
operação Git mutável foi executada. A verificação foi documental (`git diff --check` e
conferência de links); não houve rebuild/regressão por se tratar de mudança somente
documental. As verificações automáticas das entregas permanecem as registradas acima
(última: builds 0/0, **1.911/1.911** em Debug e Release, `--validate-content` 0/0,
smoke Release isolado rc=0). Continua pendente a revisão manual/visual do proprietário
(HUD, hover, Auto Run e colapso em `./play`), todos `NOT VERIFIED`; a Fase 32 segue
aberta, sem aceite, commit, tag, push ou início das Fases 33+.

## Ajuste posterior — Repetição contínua ao segurar UseTool (28/12/2026)

A pedido do proprietário, dentro da Fase 32 contínua, segurar o uso da ferramenta
(`UseTool`: clique esquerdo ou `C`) passou a repetir golpes em alvos danificáveis, como
no uso contínuo do machado sobre uma árvore no Stardew Valley.

- **Regra:** um clique/tecla isolado continua gerando um único golpe. Após um impacto
  repetível em alvo ainda danificável, o próximo golpe só começa quando a timeline
  termina, se `UseTool` continuar pressionado e o alvo permanecer disponível. Mouse usa
  o alvo de cursor somente com layout atual e ponteiro não consumido; teclado usa o alvo
  direcional. Soltar, trocar o item, cancelar, abrir modal ou perder foco encerra a
  repetição. Impacto concluído/removido, falha, muda, semente, rega, sprinkler e árvore
  frutífera não repetem; um novo golpe limpa seu estado repetível até o próprio impacto.
- **Implementação:** `src/CCChaos.Game/Gameplay/Tools/ToolUseHold.cs` (novo helper
  puro, Game **EXTEND**) concentra `Arm`, `MarkImpact`, `Observe`, `WantsRepeat` e
  `Reset`. `src/CCChaos.Game/Gameplay/DemoScene.cs` cria `_toolHold`, arma no início do
  golpe, observa held/item antes da timeline, marca repetível apenas árvore silvestre
  `Damaged` e recurso com `Blocks` após sucesso, inicia o próximo golpe após a
  conclusão sem fila/mutação dupla e reseta em `CancelToolAction`/`Exit` (modal e perda
  de foco passam pelo cancelamento). Engine **KEEP** — `AttackTimeline`, `ActionInput`,
  `MouseInputSource` e a barreira existentes bastam.
- **Testes:** `tests/CCChaos.Engine.Tests/ToolUseHoldTests.cs` (novo, 5 fatos puros):
  arme/impacto e alvo de mouse; teclado com alvo direcional ignora bloqueio de
  ponteiro; soltura/troca/reset; novo golpe limpa repetição; integração com
  `ToolActionState` em 475 ms (230 preparação + 40 ativa + 205 recuperação) inicia o
  próximo golpe somente após a conclusão e para quando o impacto seguinte não é
  repetível.
- **Verificação:** build Debug 0/0 (16,87 s) e Release 0/0 (18,19 s); testes
  **1.916/1.916** em Debug (30 s 046 ms) e Release (30 s 331 ms), 0 falhas/0 skips;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`214 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente);
  logs `/tmp/opencode/hold-*.log`; `git diff --check` limpo.
- **Limites:** o clique/tecla segurados em uma árvore/recurso não foram dirigidos
  interativamente nem capturados; a prova é de helpers puros + `ToolActionState`, e a
  confirmação em `./play` permanece `NOT VERIFIED` e exclusiva do proprietário. Sem
  novo `Dnnn` (extensão local do Game; D107 segue único registro da Fase 32), sem
  commit/tag/push; Fase 32 aberta e Fases 33+ não iniciadas.

## Ajuste posterior — Janela de dicas oculta pela preferência (28/12/2026)

A pedido do proprietário, a janela preta de dicas do topo deixou de aparecer ao usar
ferramentas, coletar, pescar ou receber avisos de combate/barreira quando **Dicas e
diagnósticos** está desligada (padrão interativo).

- **Regra:** `DemoUiState.ShouldShowHintStrip(developerPanelOpen)` retorna
  `ShowDiagnosticsAndHints && !IsMenuOpen && !IsSleepPromptOpen && !developerPanelOpen`.
  `DemoGame.Draw` usa essa única condição para desenhar `HintStripBounds` e o texto;
  não há mais forçamento por `EssentialFeedback` nem por aviso de combate. O bloqueio
  de ponteiro da faixa continua condicionado a `headerVisible`
  (`ShowDiagnosticsAndHints`). `DemoScene.EssentialFeedback` e `_feedbackRemaining`
  foram removidos; `_farmingStatusText` permanece como texto de `StatusText` quando a
  faixa é habilitada.
- **Ownership:** Game **EXTEND** (`DemoUiState`, `DemoGame`, `DemoScene`); Engine
  **KEEP** — nenhuma alteração em `src/CCChaos.Engine` (renderer, input e fonte
  existentes bastam).
- **Teste:** `DemoUiStateTests.HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`
  cobre preferência desligada, ativada sem modais, bloqueada por menu, prompt de sono e
  painel de desenvolvedor; suíte **1.917/1.917**.
- **Limites:** a ausência visual da faixa em `./play` não foi observada por captura ou
  interação física; confirmação visual/manual do proprietário permanece
  `NOT VERIFIED`. Sem novo `Dnnn`, commit, tag ou push; Fase 32 segue aberta.

## Ajuste posterior — Hotbar dinâmica, Travar barra de ferramentas e HUD superior (28/12/2026)

A pedido do proprietário, a hotbar passou a imitar a toolbar do Stardew Valley: sobe
automaticamente para o topo da tela quando o personagem se aproxima da borda inferior
ou fica atrás dela, e a opção **Travar barra de ferramentas** (`Lock Toolbar`, padrão
desligada) no menu Opções a mantém fixa na base com opacidade reduzida (mínimo 0,35)
quando o personagem fica atrás. Em seguida, também a pedido do proprietário, a hotbar
elevada passou a ocupar de fato o topo (`y = 4` em 480×270 sem HUD superior visível;
`y = 76`/`105` sob cabeçalho compacto/com diagnósticos) e o relógio/calendário e o
ouro do HUD superior descem juntos 15 px em 480×270 para não sobrepor a barra.

- **Implementação:** `Presentation/UI/DemoHotbarPlacement.cs` (Game, novo) contém
  `ShouldRaise` com histerese (`ReleaseMargin = 2`), `Opacity` com
  `LockedMinimumOpacity = 0.35`, `RaisedBounds` e `TopHudOffsetY`. `DemoUiState` mantém
  `HotbarBounds`/`HotbarLayout` dinâmicos (`IsHotbarRaised`, `HotbarOpacity`,
  `TopHudOffsetY`, `UpdateHotbarPlacement`, cache do layout elevado e reset em
  `ApplyLayout`); `DemoGame.Update` calcula os bounds lógicos do personagem pela
  câmera/`DemoScene.PlayerSize` (`16×16`) e `UiScale.ToLogical` antes do hover;
  `DemoUiPointer` recebe o `hotbarBounds` atual; `DemoHotbarView` aplica a opacidade sem
  alocação; `DrawFishingHud` evita a barra elevada; `GetPlayerGoldBounds` aceita
  deslocamento vertical e `DrawCalendarText`/`DrawEconomyHud` usam `TopHudOffsetY`.
  `PlayerMenuPreferences.LockToolbar` (`init`, default `false`, fora do construtor
  posicional) preserva `title-options.json` legado; `TitleKey.MenuLockToolbar`
  (`Travar barra de ferramentas`/`Lock Toolbar`) entra nas Opções após `MenuAutoRun`.
- **Ownership:** Game **EXTEND**; Engine **KEEP** — nenhuma alteração em
  `src/CCChaos.Engine`; `SlotGridLayout`, `UiScaleTransform` e `Camera2D` existentes
  bastam. Sem novo `Dnnn` (D107 segue único registro da Fase 32), sem arte/textura
  nova, sem commit/tag/push.
- **Testes e verificação:** `DemoHotbarPlacementTests` (novo; 5 fatos + `Theory` de 4
  casos), casos novos em `DemoUiStateTests`, `DemoUiPointerTests` e `PlayerMenuTests`,
  e asserções pt/en em `TitleIntegrationTests`; builds Debug/Release 0/0, **1.930/1.930**
  testes em Debug (39,01 s) e Release (28,83 s), `--validate-content` 0/0, smokes
  Release isolados rc=0 (`/tmp/opencode/smoke-32-11.log` 337 updates;
  `/tmp/opencode/smoke-32-11b.log` 230 updates; descarte 0/0/0); `git diff --check`
  limpo.
- **Limites:** a confirmação visual/manual em `./play` (subida ao chegar à base do
  mapa, opção nas Opções, fade com Lock Toolbar, topo real e deslocamento de
  relógio/ouro) permanece `NOT VERIFIED` e do proprietário; a Fase 32 continua aberta e
  as Fases 33+ não foram iniciadas.
