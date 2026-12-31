# Relatório da Fase 32 — Revisão estrutural e técnica abrangente

## Estado de encerramento

**Fase 32 encerrada por solicitação explícita do proprietário em 31/12/2026.** O corte
final foi consolidado em commit, marcado com a tag anotada `phase-32` e enviado ao
remoto (`main` e tag). As seções abaixo preservam o histórico datado das entregas
contínuas; a fase permaneceu aberta até este encerramento. Nenhuma Fase 33+ foi
iniciada.

## Estado desta entrega

**Fase 32 contínua — auditoria inicial e linha de base concluídas (28/12/2026).**
A Fase 32 não é um lote fechado com tamanho ou escopo predeterminados: ela permaneceu
aberta até a declaração explícita de encerramento pelo proprietário em 31/12/2026. Esta entrega não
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

## Ajuste posterior — Saída automática por contato de casa e estufa (28/12/2026)

A pedido do proprietário, as saídas internas da casa e da estufa deixaram de exigir
`CheckAction` e passaram a disparar automaticamente ao pisar na região demarcada de
saída, mantendo o fade out/fade in. A consulta à wiki de Stardew Valley
(`Modding:Maps` e o tutorial de warps) descreve warps de saída como gatilhos de passo
nos tiles de borda com fade para preto e fade in no destino, enquanto entradas de
construções usam ações de porta acionadas por clique/interação; o warp de entrada fica
afastado do de saída para evitar re-disparo.

- **Implementação:** `Farmhouse.tmj` (`toFarm` em `(15..16,20)`, 32×16, alvo
  `farm/houseDoor`) e `Greenhouse.tmj` (`toFarm` em `(9..10,14)`, 32×16, alvo
  `farm/greenhouseDoor`) passaram `requiresInteraction` de `true` para `false`.
  `Farm.tmj` manteve `toFarmhouse`, `toGreenhouse` e `toEcologyGrove`; `EcologyGrove.tmj`
  manteve o retorno interativo. `TransitionInteraction.TriggersOnContact` centraliza
  `!RequiresInteraction && Region.Intersects(...)`; `TransitionInteraction.Find`
  continua restrito a `RequiresInteraction`, e `DemoScene.Update` chama o helper no
  contato. O fade já existente em `DemoGame` (`_areaFade`/`ScreenFade`, 420 ms out e
  320 ms in, bloqueio de relógio/gameplay/input e troca no preto) cobre o fluxo.
- **Ownership:** Game **EXTEND** (dados autorados, helper de gatilho, comentários e
  testes); Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`; `ScreenFade` e o
  loop existentes já atendem. Sem novo `Dnnn` (D107 segue único registro da Fase 32),
  sem arte nova, sem commit/tag/push.
- **Testes e verificação:** `TransitionInteractionTests` reescrito com 4 Fatos
  (entradas interativas x saídas por contato, casa, estufa e retorno do bosque, com
  regiões, linhas vizinhas, tiles livres e rejeição de `CheckAction` nas saídas);
  `ContentStructureTests` e `GreenhouseMapTests` ajustados. Builds Debug/Release 0/0
  (27,64 s / 20,47 s); suíte **1.930/1.930** em Debug (33,191 s) e Release (28,187 s),
  0 falhas/0 skips; `--validate-content` 0/0; smoke Release isolado `--frames 180` rc=0
  (`1401 updates, 180 frames`, descarte 0/0/0, iluminação 0;
  `/tmp/opencode/exit-door-smoke.log`); `git diff --check` limpo.
- **Limites:** a confirmação visual/interativa em `./play` (entrar por `CheckAction`,
  caminhar até o vão de saída da casa/estufa, observar o fade out/fade in e a chegada
  ao spawn externo) permanece `NOT VERIFIED` e do proprietário; a Fase 32 continua
  aberta e as Fases 33+ não foram iniciadas.

## Ajuste posterior — Casa compacta 12×11, arte provisória e revisão `phase32-1` (28/12/2026)

A pedido explícito do proprietário, o interior da casa padrão foi reduzido ao padrão
sem expansões do Stardew Valley (**12×11 tiles**, interior útil 10×7) e os móveis foram
reposicionados mantendo cama e televisão:

- **Mapa/layout:** `Farmhouse.tmj` com interior útil em colunas 1–10 e linhas 2–8;
  cama vertical `bed.farmhouse` 16×32 em `(160,112)` (canto inferior direito, tiles
  10,7–8); televisão/previsão `weatherForecast` em `(40,56)` (canto superior esquerdo,
  tile 2,3); mesa `(80,64)`, cadeira `(64,64)`, planta `(16,112)`, janela (linha 1,
  colunas 4–5), tapete (colunas 5–8, linhas 6–8) e lâmpada `(104,88)`; sem baú nem
  lareira. Saída `toFarm` em `(48,144)` (linha 9, colunas 3–4, 32×16,
  `requiresInteraction=false`), `start` em `(48,96)` (3,6) e `wake`/`sleep` em
  `(144,128)` (9,8). `Props.Count` continua 4 e a revisão do mapa é `phase32-1`.
- **Arte provisória original:** sob autorização explícita e sem copiar/traçar/reutilizar
  pixels, composição ou paleta reconhecível de terceiros, `Props.png` teve quatro
  recortes redesenhados por script Python inline fora do repositório (sem geradores
  bloqueados e sem `CCCHAOS_OWNER_ART_GENERATION`): cama vertical 16×32 em `(160,0)`,
  mesa 32×16 em `(0,64)`, cadeira 16×16 em `(32,64)` e planta 16×32 em `(48,48)` —
  1.696 pixels alterados, 0 fora das regiões, 22 cores opacas e alfa binário 0/255.
  Demais recortes preservados; `props.json` atualizou apenas `bed` para a nova origem e
  footprint 16×32; `Atmosphere.png` e `FarmhouseTerrain.png` intocados. SHA-256 de
  `Props.png`: antes `a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497`,
  depois `e315636b5ae55376620d6128646766424b04412f3690eadf8c3d49d445e50eca`; preview
  nearest-neighbor 8× em `docs/phases/32/art/farmhouse-props-preview-8x.png`; exceção e
  limites em `docs/ART_PRODUCTION.md`; manifesto mantém `sprite.objects.props`
  `provisional`; `OWNER_VISUAL_REVIEW = NOT VERIFIED`.
- **Revisão e migração:** `CurrentContentRevision=phase32-1`, `PreviousContentRevision=phase29-2`,
  `TravelerOnlyContentRevision=phase29-1`, `EarlierContentRevision=phase25-1`;
  `SaveMigrationGuard` aceita as três anteriores e exige baús. `MigrateLegacyContent` e
  `MigrateContentRevision` reconciliam `farmhouse`: player/NPCs fora dos limites, em
  célula sólida ou sobre transição vão para `GetSpawn("start")`; objetos colocados
  válidos permanecem e os inválidos são realocados deterministicamente no primeiro tile
  livre com o footprint real (`getProp`/`PlaceableCatalog`, fallback 1×1), falhando com
  `InvalidDataException` sem espaço; ticks, recursos, inventário e calendário
  preservados. A síntese de NPCs por revisão permanece (`phase25-1` adiciona traveler e
  itinerant; `phase29-1` adiciona apenas itinerant; `phase29-2` não sintetiza NPCs).
- **Ownership:** Game **EXTEND** (mapa, props, arte provisória, migração/reconciliação);
  Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`; a reconciliação reutiliza
  `TileCollision`, mapa e props existentes.
- **Verificações realmente executadas:** builds Debug/Release 0 warnings/0 erros; suíte
  **1.935/1.935** em Debug e Release, 0 falhas/0 skips; `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180` com
  save temporário `/tmp/opencode/ccchaos-farmhouse-smoke` rc=0 (`426 updates, 180
  frames`, descarte 0/0/0, iluminação 0); logs em `/tmp/opencode/farmhouse-*.log`.
- **Limites e estado:** a confirmação visual/manual em `./play` da nova planta e da arte
  provisória permanece `NOT VERIFIED` e do proprietário; a Fase 32 continua aberta;
  Fases 33+ não iniciadas; sem commit, tag ou push.

## Ajuste posterior — Cartão superior do HUD com arte provisória original (28/12/2026)

A pedido explícito do proprietário, dentro da Fase 32 contínua e aberta, o HUD
superior direito (dia/estação/ano, horário, clima e ouro) foi redesenhado como um
cartão compacto original. A inspiração em Stardew Valley foi de função e legibilidade;
não houve cópia, traço, recorte ou reutilização de pixels, composição reconhecível ou
paleta do jogo ou de terceiros. As regras de calendário, estação, horário, clima,
economia e save não mudaram.

- **Arte provisória original:** `Content/Sprites/UI/HudCard.png` (128×32 RGBA, 8×2
  células 16×16), com 10 frames usados — 0–4 clima (sol, chuva, vento, trovoada, neve),
  5–8 estações (primavera, verão, outono, inverno) e 9 moeda — e 6 células vazias; 20
  cores opacas originais, alfa binário 0/255 e sem AA/blur/gradiente. Gerada por script
  Python/Pillow inline em `/tmp/opencode/build_hud_atlas.py` (fora do repositório,
  matrizes próprias), sem executar os geradores bloqueados de `scripts/art/*` nem usar
  `CCCHAOS_OWNER_ART_GENERATION`. SHA-256:
  `33fc10072fb6acf1eb342d2fc1e5d5e5d1d9c92af4d1b1aec02e5c0c3e72a55c`. Previews
  nearest-neighbor e capturas runtime em `docs/phases/32/art/hud-card-*`; exceção,
  hashes e limites em `docs/ART_PRODUCTION.md`.
- **Contrato e desenho no Game:** `Presentation/UI/HudCardAtlas.cs` (NEW) define
  `TextureAsset="Sprites/UI/HudCard"`, 128×32, célula 16, 8×2, 16 frames, índices,
  `Cell(int)`, `WeatherFrame(WeatherKind)` e `SeasonFrame(int)`. `Presentation/UI/DemoHudCardView.cs`
  (NEW) desenha moldura de madeira, papel, medalhão de estação, caixa de clima, divisor e
  rodapé por `renderer.DrawRectangle`, os ícones por `renderer.DrawSprite`/`DrawSprite`
  (atlas) e data, horário e ouro com `_font` (`DrawText`); não guarda estado nem aloca
  por frame. `DemoHudLayout` ganhou as constantes do cartão e
  `GetHudCardBounds(dateTextWidth, goldTextWidth, offsetY = 0)` (mínimo 148×48 = painel
  30 + rodapé 18, largura dinâmica por data/ouro, topo `HeaderTop + offsetY`, borda
  direita `LogicalSize.X - EdgeMargin`, recuo para `min(health.Left, energy.Left) - 2 - width`
  quando cruza as barras e `ArgumentOutOfRangeException` se não couber). Em 480×270 o
  cartão padrão fica `(328,21,148,48)`; em 150% com offset 17 fica `(140,38,148,48)`.
- **Integração e pipeline:** `DemoGame.DrawHudCard` substitui `DrawCalendarText` e
  `DrawEconomyHud` (ambos removidos), chamado quando `!IsMenuOpen && !_developerPanel.IsOpen`;
  `RefreshCalendarText` deriva `_calendarDate` de `GameCalendar.FormatDate`,
  `_calendarTime` de `GameCalendar.DisplayBlockText` e `_calendarSeason` de
  `GameDate.FromDayIndex(day).SeasonIndex`; `RefreshEconomyHud` segue formatando o ouro
  com `EconomyHudFormat`. `_hudCardAtlas` é carregado/validado (128×32) em
  `DemoGame.PlayerMenu.LoadPlayerMenu`. `DemoHotbarPlacement.TopHudOffsetY` agora usa a
  altura do cartão e vale **17** em 480×270 com a hotbar elevada no topo (0 caso
  contrário), deslocando o cartão para `(328,38,148,48)`. `Content.mgcb`,
  `assets.json` (`sprite.ui.hudcard`, `provisional`, `runtime`) e `ContentValidator`
  (`AssetUsage.HudCard`, dimensão 128×32) acompanham o asset; `GetPlayerGoldBounds` e
  as constantes antigas de ícone/ouro foram removidos. `calendarFormat`/`dateFormat`
  permanecem em `settings.json`/`DemoConfiguration`/`GameCalendar` e testes.
- **Ownership:** Game **EXTEND** (geometria, view, atlas, hotbar, pipeline, docs e
  testes); Engine **KEEP** (`SpriteRenderer`, `SpriteFont` e escala existentes bastavam;
  nenhuma alteração em `src/CCChaos.Engine`). Sem novo `Dnnn` (D107 permanece o único).
- **Verificações realmente executadas:** builds Debug/Release 0 warnings/0 erros
  (Debug 13,97 s; Release 21,55 s); suíte **1.940/1.940** em Debug e Release, 0 falhas/0
  skips (Debug 44 s 744 ms; Release 25 s 367 ms); `--validate-content src/CCChaos.Game`
  Release 0 erros/0 avisos; captura Release isolada `--phase31-capture
  /tmp/opencode/hud-capture-20261228` rc=0 com 12 PNGs (`225 updates, 12 frames;
  recursos descartados`); smoke Release isolado `--frames 180 --save-directory
  /tmp/opencode/hud-smoke-20261228` rc=0 (`189 updates, 180 frames`, descarte 0/0/0,
  iluminação 0); `git diff --check` limpo. Logs em `/tmp/opencode/hud-*.log`. Testes
  novos/atualizados: `HudCardAtlasTests` (3), `DemoHudLayoutTests` (cartão, dinâmica,
  recuo e rejeições), `DemoHotbarPlacementTests`, `DemoUiStateTests` e
  `ContentValidatorTests.HudCardAtlasDimensionsMustMatchTheContract`.
- **Limites e estado:** a arte é provisória, não final; a revisão visual/manual do
  proprietário em `./play` permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` (capturas e
  smoke não comprovam revisão estética, input ou áudio). A Fase 32 continua aberta,
  Fases 33+ não foram iniciadas; alterações não commitadas, sem commit, tag ou push.

## Ajuste posterior — itens do inventário jogados no chão (29/12/2026)

A pedido do proprietário, dentro da Fase 32 contínua e aberta, pilhas do inventário
podem ser largadas no chão com o gesto de Stardew Valley: clicar no slot, arrastar para
fora do painel do menu/janela e soltar. A pilha é retirada do slot via
`InventoryEdit.TryTakeHeldForDrop` e aparece no primeiro tile livre próximo ao jogador
(escolha determinística de 16 deslocamentos, priorizando a direção em que ele olha); o
desenho usa o ícone do item em 8×8 com sombra e salto curto, ordenado por profundidade.
Ferramentas/itens de slot único e mochilas ficam protegidos no cursor; fechar o menu ou
perder o ponteiro cancela sem perda.

- **Domínio e coleta:** novo `World/DroppedItemCollection.cs` (Game) com `DroppedItem`,
  `DroppedPickupResult`, `Add`/`Remove`/`Advance`/`CollectNear`, atraso de 0,35 s, raio
  de 11 px, `PickupArmed` (pilha sob o jogador só recolhe após sair do raio uma vez),
  coleta parcial preservando o resto, aviso único de inventário cheio e
  `TryChooseDropTile`. `DemoScene` atualiza, coleta, escolhe tile livre com a colisão
  existente e desenha; `DemoGame`/`DemoSaveData` incluem o campo aditivo opcional
  `DroppedItems` com validação/restauro (IDs únicos, área/limites, quantidade/qualidade,
  rejeição de item desconhecido/protegido/acima do estoque).
- **UI:** `PlayerMenuLayout.IsOutsideMenu` (ponteiro nulo conta como fora) e
  `DemoGame.PlayerMenu` disparam a soltura; `InventoryEdit` ganhou
  `TryTakeHeldForDrop`. Teclado/segunda instância, fechar menu e revisão obsoleta
  preservam o inventário.
- **Ownership:** Game **EXTEND** (coleção, `DemoScene`, `InventoryEdit`,
  `PlayerMenuLayout`, `DemoGame.PlayerMenu`, `DemoSaveData`, testes e documentação);
  Engine **KEEP** — entrada/ponteiro, UI modal, colisão, câmera, `SlotGridLayout` e
  `DepthSort` existentes já bastavam; nenhuma alteração em `src/CCChaos.Engine`. Sem
  novo asset e sem novo `Dnnn` (D107 mantido).
- **Verificações realmente executadas:** builds Debug (29,83 s) e Release (14,20 s)
  0 warnings/0 erros; suíte **1.985/1.985** em Debug e Release, 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado
  `--frames 180` rc=0 (`189 updates, 180 frames`, descarte 0/0/0, iluminação 0; smoke
  anterior de 60 frames com throttling inicial de 6.905 ms e ~58,6 FPS depois);
  `git diff --check` limpo. Testes novos/atualizados: `DroppedItemTests` (13 casos),
  `PlayerMenuTests` (6 casos), `DemoSaveValidationTests` (1 caso). Logs em
  `/tmp/opencode/drop-*.log`.
- **Limites:** a confirmação visual/manual do gesto físico de arrastar/soltar, do
  desenho 8×8, da sombra/salto, da coleta e do aviso de inventário cheio em `./play`
  permanece `NOT VERIFIED` e é do proprietário; Fase 32 continua aberta, sem commit,
  tag ou push.

## Ajuste posterior — notificações de item recebido no HUD (29/12/2026)

A pedido do proprietário, dentro da Fase 32 contínua e aberta, o feedback de coleta
deixou de mostrar o texto flutuante `+N Gosma` no mundo e passou a usar notificações de
item recebido no canto inferior esquerdo, no formato do `HUDMessage`/`ForItemGained`
do Stardew Valley 1.6: sprite do item, nome e quantidade (somente quando >1, como no
original), permanência de 3,5 s, mesclagem por `ItemId` somando a quantidade e
reiniciando o tempo, entrada do ícone (~1,55× até 1× em 0,5 s), fade de 0,02 por
atualização e empilhamento das mais novas na base, acima da hotbar.

- **Domínio e apresentação:** novo `Presentation/UI/PickupNoticeFeed.cs` (Game) com
  `PickupNotice` e `PickupNoticeFeed` (`Add`, `Update`, `Clear`, mesclagem, timer/fade
  e validação); novo `Presentation/UI/DemoPickupNoticeView.cs` desenha as caixas com
  primitivas do renderer, fonte do HUD e atlas de ícones existentes, em papel/madeira
  original, com nome ajustado por elipse, ícone escalado e quantidade no canto do
  ícone quando >1. `DemoHudLayout` ganhou a geometria das notificações (24 px de
  altura, passo 28, base acima da hotbar, topo abaixo do cabeçalho com diagnósticos,
  largura limitada antes das barras do jogador, 4 linhas visíveis em 480×270 e 1 em
  150%). Não foi criado novo asset nem alterada arte existente.
- **Integração:** `SceneEffects` removeu `pickupText`/texto flutuante e `Pickup(Vector2)`
  só dispara faíscas; `ResourceActionExecutor` expõe `ResourceActionResult.Reward`
  apenas em sucesso; `DemoScene` recebe o callback opcional `itemGained` e notifica
  aquisições reais (arena, itens no chão, pesca/covos, coleta silvestre, árvores,
  cultivos, recursos e remoção de objetos/árvores), sem notificar falhas/reembolsos;
  `DemoGame` resolve o nome de exibição, atualiza o feed a cada frame, desenha fora de
  menu/diálogo/painel de desenvolvedor e limpa ao iniciar/restaurar/descartar a sessão.
- **Ownership:** Game **EXTEND** (`PickupNoticeFeed`, `DemoPickupNoticeView`,
  `DemoHudLayout`, `SceneEffects`, `ResourceActionExecutor`, `DemoScene`, `DemoGame`,
  `DemoGame.Title`, testes e documentação); Engine **KEEP** (`SpriteRenderer`,
  `SpriteFont`, UI modal e atlas existentes bastavam; nenhuma alteração em
  `src/CCChaos.Engine`). Sem novo `Dnnn` (D107 mantido).
- **Verificações realmente executadas:** builds Debug (42,40 s) e Release (11,35 s)
  0 warnings/0 erros; suíte **2.007/2.007** em Debug e Release, 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory /tmp/opencode/pickup-smoke-20261229` rc=0
  (`240 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Testes novos/atualizados: `PickupNoticeTests` (5 casos), `DemoHudLayoutTests` (+1
  fato e teoria de 16 escalas 75–150%) e `AtmosphereTests`. Logs em
  `/tmp/opencode/pickup-*.log`.
- **Limites:** a confirmação visual/manual das caixas no canto inferior esquerdo, do
  sprite/nome/quantidade, da escala de entrada, do empilhamento e do fade em `./play`
  permanece `NOT VERIFIED` e é do proprietário; o smoke não exercita aquisição de
  itens. Fase 32 continua aberta, sem commit, tag ou push.

## Ajuste posterior — itens no chão sem sobreposição e texto das notificações nítido (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, dois problemas foram
corrigidos. Ao jogar mais de um item para fora do inventário, apenas o primeiro
aparecia visualmente no chão: `DemoScene.TryFindDropTile` consultava apenas a colisão
estática e não considerava itens já largados, então quedas sucessivas escolhiam o mesmo
tile e os sprites 8×8 ficavam sobrepostos no mesmo ponto. O novo
`DroppedItemCollection.OccupiesTile(areaId, tileX, tileY, tileSize)` deteta itens por
área e `TryFindDropTile` agora rejeita tiles sólidos ou ocupados, usando o próximo
deslocamento determinístico livre. O nome nas caixas de notificação do canto inferior
esquerdo parecia duplicado por causa de uma sombra deslocada desenhada como segundo
texto; `DemoPickupNoticeView` passou a desenhar o nome uma única vez em tinta escura
nítida, removendo a constante de sombra não utilizada.

- **Arquivos e testes:** `World/DroppedItemCollection.cs`, `Gameplay/DemoScene.cs`,
  `Presentation/UI/DemoPickupNoticeView.cs` e novo teste
  `DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems` em `DroppedItemTests`.
- **Ownership:** Game **EXTEND**; Engine **KEEP** (nenhuma alteração em
  `src/CCChaos.Engine`; colisão, renderer e fonte existentes bastavam). Sem novo asset
  e sem novo `Dnnn` (D107 mantido).
- **Verificações realmente executadas:** builds Debug (8,41 s) e Release (10,43 s)
  0 warnings/0 erros; suíte **2.008/2.008** em Debug e Release, 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory
  /tmp/opencode/drop-visual-smoke-20261229` rc=0 (`217 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/drop-visual-*.log`.
- **Limites:** a confirmação visual/manual de dois itens separados no chão e do texto
  nítido das notificações em `./play` permanece `NOT VERIFIED` e é do proprietário; o
  smoke não exercita drops nem aquisição de itens. Fase 32 continua aberta, sem
  commit, tag ou push.

## Ajuste posterior — janela de compra no estilo do Stardew Valley (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, a janela de compra foi
reorganizada para se aproximar do layout do Stardew Valley. Deixou de ter as abas
**Comprar** e **Inventário**: mantém somente a aba **Comprar** no painel superior de
ofertas (até 4 linhas visíveis, 2–4 conforme o viewport e as linhas do inventário; ícone
à esquerda, nome e preço unitário, barra de rolagem lateral apenas com overflow e roda
do mouse movendo a seleção), enquanto o inventário real permanece sempre visível no
rodapé central em 1–3 linhas de 12 slots (12/24/36 conforme as expansões de mochila),
com a caixa de ouro 58×18 imediatamente à esquerda, alinhada ao topo do grid. O
fechamento é o X superior (ou teclas de menu/cancelar), sem `FooterClose`/aba Inventário.
As interações seguem o fluxo do PC 1.6: clique esquerdo em oferta compra 1 e seleciona;
`X`/`CheckAction` compra 1 da oferta selecionada; botão direito compra 1 na hora e,
mantido, repete a compra via `CommerceBuyRepeat` (>650 ms; reset 600 ms) somente enquanto
o ponteiro permanece sobre a oferta; no inventário do rodapé, com cursor vazio, clique
esquerdo vende a pilha inteira, clique direito vende 1, Shift+clique direito vende a
metade arredondada para cima e `CheckAction` sobre slot vende 1 (ou metade com Shift);
cursor carregado só move/empilha e fechar devolve a pilha ou bloqueia sem perda; itens
rejeitados ficam esmaecidos e a ajuda contextual no rodapé alterna compra/venda.

- **Arquivos e testes:** `Presentation/UI/CommerceMenuLayout.cs` (novo record sem
  `Selling`/`SellTab`/`FooterClose`/`TabAt`/`InventoryLabel`/`DetailFirst`/`DetailSecond`;
  `Panel`, `Close`, `BuyTab`, `Title`, `Status`, `Detail`, `Feedback`, `InventoryPanel`,
  `GoldBox`, `InventorySlot`/`InventorySlotAt` sempre ativos, `HasScrollBar`);
  `Presentation/UI/DemoGame.Commerce.cs` (aba única, inventário sempre desenhado,
  caixa de ouro com `HudCardAtlas.Coin`, sem `SetCommerceTab`/aba vender/botão Fechar
  de rodapé, compra/venda/cursor atuais, ajuda contextual, tooltips); testes
  `CommerceMenuLayoutTests.cs` (viewports 480×270/320×200/320×180/800×600,
  `OfferRowMetrics`, `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`,
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` em 12/24/36 e rejeições) e
  `BackpackUpgradeTests.cs` (`CommerceViewports` com 320×180, `InventoryPanel` contém
  cada slot e não sobrepõe `Panel`/`Close`/`BuyTab`/`GoldBox`).
- **Ownership:** Game **EXTEND** (layout, UI e testes do Game); Engine **KEEP**
  (nenhuma alteração em `src/CCChaos.Engine`; `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, geometria pura, input e atlas de HUD existentes
  bastavam). Sem novo asset, sem novo `Dnnn` (D107 mantido), sem mudança de
  `CommerceService`/`CommerceSession`, save, mapas ou dados.
- **Verificações realmente executadas:** builds Debug (2,94 s) e Release (2,70 s)
  0 warnings/0 erros; suíte **2.014/2.014** em Debug e Release, 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory
  /tmp/opencode/commerce-smoke-20261229-YcVGsA` rc=0 (`189 updates, 180 frames`,
  descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/commerce-*.log`.
- **Limites:** a confirmação visual/manual do modal em `./play` (encaixe do painel e do
  inventário, caixa de ouro, ajuda contextual, repetição por botão direito e venda)
  permanece `NOT VERIFIED` e é do proprietário; o smoke não exercita o modal; sem
  teste Windows/Android. Fase 32 continua aberta, sem commit, tag ou push.

## Ajuste posterior — refino do modal de compra sem abas, sem estoque/limite visível e sem legenda inferior (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, o modal de compra foi
refinado sobre o layout de aba única registrado na seção anterior. A aba **Comprar** foi
removida (não há abas), o painel de ofertas passou a ser compacto e ancorado logo acima
do inventário, e a linha inferior de detalhe (nome/estoque/limite/preço) e a
legenda/ajuda contextual (`CommerceHelp`/`CommerceSellHelp`/feedback inferior) deixaram
de existir. O inventário real permanece sempre visível no rodapé central em 1–3 linhas
de 12 slots (12/24/36 conforme a mochila), com a caixa de ouro 58×18 à esquerda e o X no
topo direito; a barra de rolagem lateral só aparece com overflow.

- **Geometria (`CommerceMenuLayout`):** removidos `TabWidth`/`TabHeight`/`BuyTabIndex`/
  `BuyTab`/`MaximumPanelHeight`/`Detail`/`Feedback`; `HeaderHeight = 24`,
  `PanelBottomPadding = 4`;
  `AvailableRowsHeight = max(0, InventoryPanel.Y - PanelGap - ScreenMargin - HeaderHeight - PanelBottomPadding)`;
  `VisibleRows = clamp(AvailableRowsHeight / 20, 2, 4)`;
  `RowPitch = clamp(AvailableRowsHeight / VisibleRows, 20, 34)`;
  `PanelHeight = HeaderHeight + VisibleRows * RowPitch - 1 + PanelBottomPadding`;
  `Panel` centralizado com base em `InventoryPanel.Y - PanelGap`; `Close`, `Title`,
  `Status` e `RowsStart = Panel.Y + HeaderHeight` reposicionados. Métricas em 12 slots:
  480×270 → 4/34/32/1,5/altura 163/y 65; 320×200 → 4/33/32/1,25/altura 159/y 7;
  320×180 → 4/28/27/1,25/altura 139/y 7; 800×600 → 4/34/32/1,5/altura 163/y 395.
  Com 36 slots: 320×180 → 3 linhas/pitch 24; 320×200 → 4/23; 480×270 → 4/34;
  800×600 → 4/34.
- **UI e dados (`DemoGame.Commerce.cs`):** removidos aba, detalhe inferior e ajuda/
  legenda; `CommerceEntry` reduzido a `(ItemId, Quality, UnitPrice)`, `SameIdentity` só
  por `ItemId`/`Quality`, `AddBuyEntry` omite ofertas com estoque zerado e não guarda
  estoque/limite; tooltip de oferta só com nome/categoria; feedback transitório no
  cabeçalho à direita substitui o status, com encolhimento via `FitSingleLine` para não
  sobrepor título/X; lista vazia em `Panel.Y + 32`. Compra/venda/cursor/repetição/
  guarda de 180 ms e inventário/ouro preservados.
- **Ownership:** Game **EXTEND** (layout, UI e testes do Game); Engine **KEEP**
  (nenhuma alteração em `src/CCChaos.Engine`; `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, geometria/input/atlas existentes bastavam). Sem novo
  asset, `Dnnn`, MGCB, save, mapa ou dado; `commerce.json`/`CommerceService`/estoque/
  restock diário e chaves antigas de localização preservados.
- **Arquivos e testes:** `Presentation/UI/CommerceMenuLayout.cs`,
  `Presentation/UI/DemoGame.Commerce.cs`, `CommerceMenuLayoutTests.cs` (geometria
  compacta, remoções, `WindowHasNoTabOrBottomDetailAndHelpRegions`,
  `OfferRowMetrics` atualizado, `CompactPanelAdaptsVisibleRowsAboveExpandedInventory`) e
  `BackpackUpgradeTests.cs` (sem asserção de `BuyTab`).
- **Verificações realmente executadas:** builds Debug (34,19 s) e Release (20,33 s)
  0 warnings/0 erros; suíte **2.020/2.020** em Debug e Release, 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory
  /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0 (`275 updates, 180 frames`,
  descarte 0/0/0, iluminação 0); `git diff --check` limpo. Logs em
  `/tmp/opencode/commerce-refine-*.log`.
- **Limites:** a confirmação visual/manual do modal refinado em `./play` (painel
  compacto sem abas/legenda, encaixe acima do inventário, tooltip e feedback no
  cabeçalho) permanece `NOT VERIFIED` e é do proprietário; o smoke não exercita o
  modal; sem teste Windows/Android. Fase 32 continua aberta, sem commit, tag ou push.

## Ajuste posterior — lançamento de pesca com barra de carga, bóia tremendo e fisgada por timing (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a pesca passou
a usar o lançamento e a fisgada no estilo Stardew Valley: segurar `UseTool` com uma vara
mostra uma barra procedural acima da cabeça (onda triangular de 2 s, vermelho→amarelo→
verde, `Máx` acima de 99%); soltar lança a bóia a uma distância proporcional à carga
(mínimo 2 tiles, alcance 3/4/5 da vara, pouso exato na água). O antigo painel preto de
diagnóstico na espera foi removido; no mundo aparecem a linha, a bóia (ícone provisório
existente ou fallback) e, na janela de mordida de **0,8 s** (`maxTimeToNibble=800` no
decompilado `FishingRod.cs`), o tremor determinístico e um `!` sobre o jogador. Pressionar
`UseTool` na janela inicia o minijogo (ou conclui lixo/alga); se expirar, o peixe não
foge e uma nova mordida é sorteada (`RecurringBiteChannel = 0x56`).

- **Ownership:** Game **EXTEND** (`FishingCastRules` novo, `FishingWaterResolver`,
  `FishingEncounter`, `DemoScene`, `DemoGame`, captura e `fishing.json`/`title-text.json`);
  Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`; `DeterministicRandom`,
  input/hold, grade, relógio e mapa existentes bastavam. Sem novo asset, MGCB, save,
  mapa, dado ou `Dnnn`; barra/linha/`!`/fallback são procedurais e a bóia reutiliza o
  ícone provisório `bobber`.
- **Arquivos e testes:** `src/CCChaos.Game/Gameplay/Fishing/FishingCastRules.cs`,
  `FishingWaterResolver.cs`, `FishingEncounter.cs`, `Gameplay/DemoScene.cs`,
  `DemoGame.cs`, `Gameplay/DemoGame.Phase30Capture.cs`, `Program.cs`,
  `Content/Data/fishing.json`, `Content/Localization/title-text.json`;
  `tests/CCChaos.Engine.Tests/FishingCastTests.cs` (8 fatos); 9 PNGs atualizados em
  `docs/phases/30/captures/` e respectivo README. Documentação sincronizada em
  `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `README.md`, `docs/README.md` e nos documentos da Fase 32.
- **Verificações realmente executadas:** builds Debug (15,58 s) e Release (12,71 s) 0
  warnings/0 erros; suíte **2.031/2.031** em Debug (37,43 s) e Release (33,80 s), 0
  falhas/0 skips; `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke
  Release isolado `--frames 180 --save-directory
  /tmp/opencode/fishing-final-smoke-QMIOEJ` rc=0 (`193 updates, 180 frames`, descarte
  0/0/0, iluminação 0); `--phase30-capture` isolado em
  `/tmp/opencode/fishing-final-capture-I3zQFK` rc=0 (`92 updates, 9 frames`); `git diff
  --check` limpo. Logs em `/tmp/opencode/fishing-final-*.log`.
- **Limites e simplificações:** interação física/manual em `./play`, sensação de
  timing, áudio e aprovação estética permanecem `NOT VERIFIED`; somente as imagens
  estáticas 09 e 02 foram inspecionadas. Em relação ao SDV, o medidor lógico é 38×9, o
  `Máx` aparece durante a carga (não apenas no popup de 800 ms pós-soltura), não há
  wind-up de 350 ms nem arco de voo, o tremor é determinístico (50 ms/±2 px) em vez de
  aleatório (25–75 ms/±5 px), a espera-base é 2,2–4,8 s sem fator de primeira fisgada
  0,75 e não há áudio nem XP/níveis. Sem commit, tag ou push; Fase 32 continua aberta e
  Fases 33+ não foram iniciadas.

## Encerramento da Fase 32 (31/12/2026)

Por solicitação explícita do proprietário, a Fase 32 foi encerrada em 31/12/2026:
o corte final foi consolidado em commit, marcado com a tag anotada `phase-32` e
enviado ao remoto (`main` e tag). O encerramento preserva todo o histórico datado
acima e registra a verificação final real: builds Debug e Release 0 warnings/0 erros;
suíte **2.036/2.036** em Debug e Release (0 falhas/0 skips); `--validate-content
src/CCChaos.Game` 0 erros/0 avisos; `--phase31-capture` Release isolado rc=0 (15 PNGs,
446 updates/15 frames, descarte 0/0/0); `git diff --check` limpo. Revisão
manual/interativa em `./play` e aprovação estética permanecem `NOT VERIFIED`; Fases
33+ não foram iniciadas.

### Atualização posterior — versão 0.3.2 e build local (31/12/2026)

Após o encerramento, por solicitação explícita do proprietário, a identidade de versão
do projeto foi atualizada de `0.2.9` para `0.3.2` em `Directory.Build.props`, no título
do painel Developer Tools (`DemoGame.DeveloperTools.cs`) e no `README.md`, que passou a
registrar explicitamente que **0.3.2 corresponde à Fase 32 aceita**. A build de
distribuição local foi gerada com `scripts/publish.sh --version 0.3.2 --target both`
(rc=0), com `--validate-content` 0 erros/0 avisos e `release_package.py verify` rc=0
para os dois pacotes em `artifacts/release/0.3.2/`:
`CCChaos-0.3.2-linux-x64.tar.gz` (SHA-256
`c100151303411d185ec83e4126b9af50e5070d4b5f645f2eb53b41ec0bb9c9af`),
`CCChaos-0.3.2-win-x64.zip` (SHA-256
`07d3710b137c66535afb52f0e7c2aa58f3dddf47e6131c757a527745c5336e26`), pastas
publicadas e `SHA256SUMS`. O `release.json` registra `head: 9cbd1d9` e `dirty: true`,
pois as alterações de versão/documentação ainda estavam sem commit. Não houve novo
smoke gráfico, commit, tag ou push nesta atualização; a execução Windows permanece não
verificada.
