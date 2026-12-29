# Fase 32 — Registro de achados

Atualizado em 28/12/2026 (auditoria inicial). Classificações, estados e verificações
seguem o escopo da Fase 32. Prioridade não autoriza implementação automática.

> **Nota de entrega posterior (28/12/2026):** a Fase 32 contínua recebeu ainda os ajustes
> **Corrida automática (Auto Run)** no menu Opções (Engine **KEEP**, Game **EXTEND**,
> registrado em D107), **HUD vertical de estamina e vida**, **leitura ao pairar**,
> **correção do colapso obrigatório de energia sob `--dev-tools`**,
> **repetição contínua ao segurar UseTool**, **janela de dicas só sob preferência**,
> **hotbar dinâmica/Travar barra de ferramentas**, **saídas automáticas**,
> **casa compacta 12×11** e **cartão superior do HUD com arte provisória original
> `HudCard.png`** (Game **EXTEND**, Engine **KEEP**), registrados em
> `PHASE32_REPORT.md`, `PHASE32_CHANGELOG.md` e nos demais artefatos da fase. Não são
> achados da auditoria inicial; os F32-001..F32-007 abaixo permanecem como registrados.

| ID | Classificação | Prioridade | Estado | Verificação | Área |
|---|---|---|---|---|---|
| F32-001 | `POTENTIAL_IMPROVEMENT` | P4 | `FIXED_PENDING_OWNER_REVIEW` | PASS | Documentação de estado |
| F32-002 | `PERFORMANCE_FINDING` | P4 | `OPEN` | PARTIAL | Renderização/apresentação de forragem |
| F32-003 | `POTENTIAL_IMPROVEMENT` | P4 | `OPEN` | NOT VERIFIED | Enumeração de estado colocado |
| F32-004 | `POTENTIAL_IMPROVEMENT` | P4 | `OPEN` | PARTIAL | Persistência JSON |
| F32-005 | `OWNER_DECISION_REQUIRED` | P4 | `OPEN` | PASS | Roadmap/numeração de fases |
| F32-006 | `NOT_VERIFIED` | P3 | `OPEN` | NOT VERIFIED | Runtime/smoke Release |
| F32-007 | `POTENTIAL_IMPROVEMENT` | P4 | `OPEN` | PARTIAL | Cobertura de testes |

## F32-001 — Documentos canônicos afirmavam "Fase 32 não iniciada"

- **Evidência:** `README.md:7`, `docs/ARCHITECTURE.md:7,15`,
  `docs/GAME_DEVELOPMENT_GUIDE.md:7`, `docs/PROGRESS.md:27-28` e
  `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md:9` continham a afirmação no
  snapshot de 27/12/2026. `docs/PROGRESS.md:111` mantinha "iniciar a Fase 32" como
  próximo passo permitido da Fase 31.
- **Estado observado:** documentação de estado desatualizada em relação à autorização
  de 28/12/2026 para a Fase 32 como revisão contínua.
- **Comportamento esperado/fonte:** ponteiros de estado atuais devem refletir a fase em
  andamento; seções datadas preservam o que era verdade na data (convenção de
  `docs/README.md` e `AGENTS.md`).
- **Impacto:** Engine/Game/saves/conteúdo/fases futuras — apenas orientação de leitura e
  continuidade; sem impacto de runtime.
- **Menor correção:** atualizar os ponteiros atuais em README/ARCHITECTURE/GUIDE/roadmap,
  adicionar seção datada no topo de `docs/PROGRESS.md` e registrar este relatório; manter
  intocado o histórico datado de 27/12.
- **Alternativas:** reescrever seções históricas (rejeitado — perde trilha) ou deixar
  como está e registrar apenas em `docs/phases/32/` (menos claro para novas sessões).
- **Testes/verificação:** revisão textual e `grep` por referências remanescentes;
  `git diff --check`.
- **Risco de regressão:** baixo; somente documentação.
- **Executado nesta entrega:** ponteiros atualizados e seção nova em `docs/PROGRESS.md`.

## F32-002 — Alocações LINQ por frame no desenho de forragem

- **Evidência de código:** `src/CCChaos.Game/Gameplay/Foraging/ForagingSession.cs:168-197`
  — `ActiveForMap`, `TreesForMap` e `BushesForMap` executam
  `Where/OrderBy/ThenBy/Select/ToArray` e criam novos `ActiveForageView`/`WildTreeView`/
  `ForageBushView` a cada chamada. `src/CCChaos.Game/Gameplay/DemoScene.cs:1714` chama
  `DrawForaging()` em todo `Draw`; o corpo em `DemoScene.cs:2226-2316` chama as três
  APIs por frame (`2257`, `2275`, `2293`) e refaz busca linear de espécie em
  `_foragingCatalog.BushSpecies` (`2280-2285`) e `_foragingCatalog.TreeSpecies`
  (`2298-2303`) por arbusto/árvore visível. `HasWildTreeNear`/`HasForageSourceAt`
  (`2174-2191`) e `SyncForagingCollision` (`2209-2224`) reutilizam as mesmas listas em
  interação/mudança de mundo, com `HashSet<Point>`/`List<Point>` adicionais.
- **Evidência de runtime:** os logs de smoke mostram alocação de draw não nula por
  intervalo (`1648` bytes no cenário inicial; `19776–243848` bytes/intervalo na cena
  ativa). A atribuição completa entre LINQ de forragem, `DrawString`/MonoGame e outros
  draws não foi isolada por teste dedicado; por isso a verificação de runtime é
  `PARTIAL`. O alocamento por chamada nas APIs de forragem é certo pela leitura do
  código.
- **Comportamento esperado/fonte:** `GAME_DEVELOPMENT_GUIDE.md` assume alocações
  controladas e zero alocação no desenho/ordenação em estado estacionário; listas de
  apresentação deveriam ser reutilizadas ou validadas por snapshot invalidado apenas em
  mutação relevante.
- **Impacto:** Game/apresentação; pressão de GC proporcional ao número de itens/árvores/
  arbustos; sem impacto direto em saves/conteúdo/fronteira Engine. Em mapas maiores ou
  muitos ativos aumenta o custo por frame.
- **Menor correção:** cachear as listas de apresentação por mapa/dia/revisão da sessão
  (invalidado em coleta, spawn, avanço diário, plantio/corte, mudança de evento),
  expor `IReadOnlyList` sem recriar arrays por frame, e indexar espécies por dicionário
  no catálogo ou reutilizar o índice já resolvido.
- **Alternativas:** expor views imutáveis internas e desenhar diretamente sobre os
  dicionários internos via API `ReadOnlySpan`/enumerador da sessão; ou manter LINQ
  apenas para consumidores não-hospedeiros e criar caminho de desenho sem alocação.
  Evitar mover regras de forragem para a Engine.
- **Testes/risco de regressão:** testes de invariância visual/ordenação (Y/X/ID),
  atualização após coleta/plantio/virada de dia, e captura/checagem de alocação; risco
  de cache obsoleto se a invalidação não cobrir mutações de sessão.

## F32-003 — `GetAll()` pode boxar enumerador em `foreach` por frame

- **Evidência:** `src/CCChaos.Engine/World/WorldState.cs:39` define
  `IReadOnlyCollection<PlacedObjectState> GetAll() => _objectsById.Values;`.
  `DemoScene.cs:2089` (`DrawPlaceables`, chamado em todo `Draw` via `1712`) e
  `DemoScene.cs:1666` (`RebuildStaticDrawItems`) fazem `foreach` sobre o tipo de
  interface; `SprinklerIrrigation.cs:21` e `DemoScene.cs:321` idem em caminhos menos
  frequentes. Em .NET, `foreach` sobre `IReadOnlyCollection<T>` obtido de
  `Dictionary<,>.ValueCollection` chama `IEnumerable<T>.GetEnumerator()` e boxa o
  enumerador struct.
- **Estado observado:** alocação pequena por chamada é esperada pela semântica da
  interface; o boxing não foi medido isoladamente (`NOT VERIFIED`).
- **Comportamento esperado/fonte:** contratos de renderização/hot path devem evitar
  alocação por frame quando possível (guia de desenvolvimento; smoke mede bytes de draw).
- **Impacto:** Engine (contrato público `IReadOnlyCollection`) e Game (chamadas por
  frame); baixo volume, sem impacto de dados/saves.
- **Menor correção:** adicionar método de enumeração estruturada/`CopyTo` ou snapshot
  cacheado invalidado por mutação em `AreaWorldState`, ou expor enumerador concreto sem
  quebrar consumidores; no Game, manter lista de placeables reconstruída em
  `RebuildStaticDrawItems` em vez de varrer `GetAll()` a cada frame.
- **Alternativas:** retornar `Dictionary<string, PlacedObjectState>.ValueCollection` diretamente
  (muda assinatura pública, expõe tipo concreto) ou `ReadOnlyCollection` pré-materializada
  (aloca em mutação, não em leitura).
- **Testes/risco:** testes Engine-only de snapshot/iteração e consistência após
  Add/Remove; medir bytes antes/depois em smoke; risco de quebrar API pública ou de
  cache desatualizado.

## F32-004 — `JsonSaveStore.Save` serializa antes de validar limite de tamanho

- **Evidência:** `src/CCChaos.Engine/Persistence/JsonSaveStore.cs` — `Save` serializa o
  arquivo temporário inteiro e só depois compara `metrics.Bytes > _maxFileBytes`
  (linha 133); em excesso retorna falha e `finally` apaga o temporário, sem publicar no
  slot existente.
- **Estado observado:** integridade preservada (sem corrupção/publicação parcial);
  limite de tamanho é verificado após o custo de serialização/gravação integral.
- **Comportamento esperado/fonte:** limite de arquivo deve proteger memória/disco e
  rejeitar candidatos excessivos preferencialmente durante a serialização, mantendo
  escrita atômica e o mesmo resultado de erro.
- **Impacto:** Engine/save; custo de CPU, memória e disco temporário para payloads
  oversized; sem impacto em saves válidos atuais. Verificação `PARTIAL` (inspeção
  estática; sem medição de payload grande).
- **Menor correção:** serializar através de stream limitado (contador que aborta ao
  exceder `_maxFileBytes` com erro de validação/serialização) preservando o arquivo
  temporário e a troca atômica; ou estimar/limitar antes em DTOs com campos grandes.
- **Alternativas:** manter comportamento e documentar o custo; adicionar limite de
  escrita por `FileStream` com checagem incremental (menor alteração comportamental
  aparente).
- **Testes/risco:** casos de payload exatamente no limite, acima do limite, arquivo
  existente preservado, temporário removido; risco de mapear a exceção para status
  errado ou de quebrar round-trip válido.

## F32-005 — Roadmap mantém "Fase 32 — Minas" após a Fase 32 ser repurposada

- **Evidência:** `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md:123` define
  "Fase 32 — Minas, geologia e aventura subterrânea" e planeja Fases 33+; em
  28/12/2026 o proprietário definiu a Fase 32 como revisão estrutural e técnica contínua.
- **Estado observado:** conflito de numeração/planejamento; nenhum código de minas foi
  implementado e o roadmap não autoriza execução automática.
- **Comportamento esperado/fonte:** roadmap é referência histórica/de planejamento;
  conflito material de escopo/numeração exige decisão do proprietário.
- **Impacto:** governança/fases futuras; sem impacto em Engine/Game/saves/conteúdo.
- **Alternativas:** registrar a revisão estrutural como Fase 32 e renomear/renumerar o
  bloco de Minas (ex.: Fase 33 ou outra) em lote futuro autorizado; manter o bloco de
  Minas sem número definitivo com nota de adiamento; ou tratar o número 32 apenas como
  revisão transitória e preservar o bloco original. Nenhuma alteração de renumeração foi
  executada nesta entrega além de nota de status no roadmap.
- **Testes:** revisão documental. Risco de regressão documental se renumerado sem
  atualizar referências cruzadas.

## F32-006 — Throttling inicial divergente entre dois smokes Release isolados

- **Evidência:** `smoke-release.log` — primeiros intervalos com FPS 0.1–1.9, UPS 2.8–46.8,
  intervalos de 10.967 s, 523,89 ms e ~1.000 ms antes de estabilizar em ~58–59 FPS;
  `smoke-release-repeat.log` — início já em 47–60 FPS, sem o mesmo padrão.
- **Estado observado:** comportamento não reproduzido; nenhuma causa atribuída. Logs
  preservados integralmente; descarte 0/0/0 e rc=0 em ambos.
- **Comportamento esperado/fonte:** `AGENTS.md` alerta que picos históricos de throttling
  têm causa não comprovada e que o log inicial deve ser preservado e repetido
  isoladamente — procedimento seguido.
- **Impacto:** possível lentidão inicial de apresentação em ambiente gráfico; sem
  impacto em saves/conteúdo; não comprovado como regressão de código.
- **Menor correção:** nenhuma ação de código sem reprodução; repetir smokes isolados e
  coletar tempos de inicialização (carregamento de conteúdo/iluminação/primeiro frame)
  em investigação dedicada.
- **Alternativas:** instrumentação temporária de boot (não executada); monitoramento de
  GPU/Catalyst/throttling do ambiente (fora do repositório).
- **Testes/risco:** smoke repetido em execução isolada; risco de falso positivo se
  atribuído ao jogo sem evidência.

## F32-007 — Cobertura direta esparsa em componentes selecionados

- **Evidência:** mapeamento por referência de nome de classe em `tests/` (detalhado em
  `PHASE32_TEST_MATRIX.md`): 0 arquivos de teste citam `ForagingTransaction` e
  `SpriteRenderer`; `SimulationPauseController`, `GameplayInputGate`, `ScreenFade`,
  `ParticlePool`, `SceneEffects`, `SaveMigrationGuard` e `ForagingContentValidator`
  aparecem em 1 arquivo cada; a suíte total executada é 1.895 casos.
- **Estado observado:** muitos comportamentos podem ser exercitados indiretamente por
  suítes de integração/Foraging; a referência por nome não prova ausência de cobertura.
  Verificação `PARTIAL`.
- **Comportamento esperado/fonte:** testes Engine-only para contratos reutilizáveis e
  testes de integração do Game para regras concretas (`AGENTS.md` §10).
- **Impacto:** risco de regressão futura em contratos pouco exercitados diretamente;
  sem defeito funcional confirmado.
- **Menor correção:** auditar cenários existentes de `ForagingSession`/`Foraging*` e
  adicionar casos diretos somente onde houver lacuna comprovada (transação de forragem
  com cursor/inventário cheio, pausa cooperativa, barreira de release, fade, pool).
  `SpriteRenderer` depende de `GraphicsDevice`; manter validação headless via
  `PresentationLayout`/`UiRasterSnap` e smoke/captura.
- **Alternativas:** mapa de cobertura por linha/ramo (ferramenta externa) antes de
  escrever novos testes.
- **Testes/risco:** executar Debug/Release após qualquer teste novo; risco de testes
  frágeis se baseados em snapshots de implementação em vez de contratos observáveis.

## Áreas auditadas sem defeito confirmado

- Fronteira Engine/Game e ausência de dependência circular.
- Save/load F9 e restauração de candidato; validação abrangente de `DemoSaveData`.
- Transação de transição diária (`DayTransitionRunner`) e rollback de validação/gravação.
- `SimulationClock`, `SimulationScheduler`, `SimulationPauseController`.
- `Inventory`, `InventoryEdit`, `ContainerTransaction`, `DeterministicRandom`.
- `Camera2D`, `PresentationLayout`, `SpriteRenderer`, `ScreenFade`.
- `ActionInput`, `CompositeInputSource`, `GameplayInputGate`, `DemoGameplayBarrier`.
- `TileMapRenderer` (sem alocação por chamada no loop de células).
- `SceneEffects` (pools/spans, sem LINQ aparente em Update/Draw).

## Nota posterior — janela de dicas sob preferência (28/12/2026)

A faixa preta de dicas voltava a aparecer com **Dicas e diagnósticos** desligada por
forçamento de `EssentialFeedback`/aviso de combate em `DemoGame.Draw`. Corrigido em
`DemoUiState.ShouldShowHintStrip` + `DemoGame.Draw`, com remoção do timer
`_feedbackRemaining`/`EssentialFeedback` em `DemoScene` e teste em `DemoUiStateTests`
(suíte **1.917/1.917**). Confirmação visual/manual em `./play` permanece
`NOT VERIFIED`.

## Nota posterior — hotbar dinâmica e HUD superior (28/12/2026)

A hotbar estava fixa em `HotbarBounds`/`HotbarLayout` e não havia opção para mantê-la
na base. Adicionados `DemoHotbarPlacement` (subida ao topo por proximidade com
histerese, `LockToolbar` com fade até 0,35, topo real e deslocamento conjunto de
relógio/ouro), geometria dinâmica em `DemoUiState`, atualização por frame em
`DemoGame`, consumo de ponteiro pela barra atual, preferência `LockToolbar` e
localização pt/en; testes em `DemoHotbarPlacementTests`, `DemoUiStateTests`,
`DemoUiPointerTests`, `PlayerMenuTests` e `TitleIntegrationTests` (suíte
**1.930/1.930**). Confirmação visual/manual em `./play` permanece `NOT VERIFIED`.

## Nota posterior — saída automática de construções por contato (28/12/2026)

As saídas internas `toFarm` da casa e da estufa ainda declaravam
`requiresInteraction=true`, contrariando o padrão de Stardew Valley em que warps de
saída disparam ao pisar com fade. Ambas passaram a `requiresInteraction=false` nos
mapas, com `TransitionInteraction.TriggersOnContact` no teste de contato de
`DemoScene.Update`; `TransitionInteraction.Find` segue só para entradas/portais
interativos (`toFarmhouse`, `toGreenhouse` e retorno do bosque). O fade de área
existente (`ScreenFade`) foi reutilizado sem alteração de Engine. Suíte
**1.930/1.930**; confirmação visual/manual em `./play` permanece `NOT VERIFIED`.

## Nota posterior — casa compacta, arte provisória e revisão `phase32-1` (28/12/2026)

Ajuste autorizado explicitamente pelo proprietário, não um novo achado de auditoria:
a casa padrão foi compactada para 12×11 (interior útil 10×7) com cama vertical no canto
inferior direito, TV no canto superior esquerdo, mesa/cadeira/planta/tapete e saída
automática em `(3..4,9)`. A arte provisória original de quatro props em `Props.png` foi
registrada em `docs/ART_PRODUCTION.md` (SHA novo, preview 8×, `provisional`,
`OWNER_VISUAL_REVIEW = NOT VERIFIED`). A revisão de conteúdo passou a `phase32-1` e a
migração reconcilia atores/objetos da casa compacta. Engine **KEEP**, Game **EXTEND**;
D107 permanece o único registro de decisão da Fase 32; F32-002..F32-007 seguem abertos.
Suíte **1.935/1.935** em Debug e Release, `--validate-content` 0/0 e smoke Release
isolado rc=0; Fase 32 continua aberta e Fases 33+ não foram iniciadas.

## Nota posterior — cartão superior do HUD com arte provisória original (28/12/2026)

Ajuste visual autorizado pelo proprietário, não um novo achado de auditoria: o HUD
superior direito passou a um cartão compacto original com data/estação/ano, ícone de
estação, clima, horário e ouro no rodapé, substituindo os backdrops pretos e `{0}g`
isolado. A arte provisória original `HudCard.png` (128×32, 10 frames 16×16, 20 cores,
alfa binário, SHA-256 `33fc1007…a55c`) e seus previews/capturas estão registrados em
`docs/ART_PRODUCTION.md` e `docs/phases/32/art/`; ela permanece `provisional` e a
revisão visual/manual é exclusiva do proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).
A geometria/layout ficou no Game (`DemoHudLayout.GetHudCardBounds`, cartão mínimo 148×48,
recuo em 150%, `TopHudOffsetY` = 17), o desenho em `DemoHudCardView`/`HudCardAtlas`, e o
pipeline em `Content.mgcb`/`assets.json`/`ContentValidator`; `calendarFormat`/`dateFormat`
continuam no contrato de configuração/`GameCalendar`. Engine **KEEP**, Game **EXTEND**;
D107 permanece o único registro de decisão da Fase 32; F32-002..F32-007 seguem abertos.
Suíte **1.940/1.940** em Debug e Release, builds 0/0, `--validate-content` 0/0, captura
Release isolada rc=0 (12 PNGs) e smoke Release isolado rc=0 (`189 updates, 180 frames`,
descarte 0/0/0, iluminação 0). A Fase 32 continua aberta, Fases 33+ não foram iniciadas;
sem commit/tag/push.
