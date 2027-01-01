# Fase 33 — Auditoria integral de reutilização da Engine

Data: 31/12/2026. Escopo: auditoria técnica da fronteira `CCChaos.Engine` ×
`CCChaos.Game`, evolução da Engine somente onde houvesse lacuna genérica comprovada,
prova por um segundo consumidor independente (`CCChaos.Engine.PortabilitySample`),
testes de fronteira e documentação. A Fase 33 foi **executada em 31/12/2026 e aceita e
encerrada formalmente pelo proprietário em 01/01/2027, com a tag anotada `phase-33`**
(`main` e tag enviados ao `origin`); nenhuma Fase 34 foi iniciada. Durante a execução, o
Git permaneceu somente leitura (sem stage, commit, tag, push, reset, clean,
checkout/switch, rebase, merge, stash ou restore); após a revisão documental, um commit
local foi criado em 31/12/2026 e o encerramento foi consolidado em 01/01/2027.

## 1. Escopo e limites verificados

- Sem nova jogabilidade, conteúdo, mapa, arte ou save no `CCChaos.Game`; as únicas
  mudanças no Game são correções de desempenho/diagnóstico já autorizadas na remediação
  (`F32-002`, `F33-004`) e a adoção de `AreaWorldState.Enumerate()` em quatro chamadas.
- Sem progressão, habilidades, XP, profissões ou qualquer sistema de Fase 34.
- Sem troca de MonoGame 3.8.6/DesktopGL, .NET 10, SDK 10.0.403 ou pacotes.
- Sem edição de arte, PNG, manifesto ou asset do proprietário.
- Sem leitura/escrita de saves pessoais: toda prova de runtime usou diretórios isolados
  em `/tmp/opencode/phase33/` e a suíte usa diretórios temporários.
- `CCChaos.Engine` continua sem referência a `CCChaos.Game`; a amostra e seus testes
  também não referenciam o Game, direta ou transitivamente.
- `docs/DECISIONS.md` não foi alterado: as duas mudanças da Engine são extensões
  compatíveis sem migração de save/dado e não houve decisão arquitetural nova que exija
  `Dnnn`; `F33-003` (nenhum módulo de gameplay compartilhado) está registrada aqui, na
  matriz de paridade e no guia de novo jogo.

## 2. Linha de base e estado final

A linha de base foi medida na HEAD `8aecbef`, branch `main`, árvore inicialmente limpa.
SDK 10.0.403, runtime 10.0.14, MonoGame 3.8.6.

| Verificação | Antes das alterações | Depois da remediação | Evidência final |
|---|---|---|---|
| Build Debug (`--no-restore -m:1`) | rc=0, 0 warnings, 0 erros | rc=0, 0 warnings, 0 erros | `/tmp/opencode/phase33/final/build-debug.log` |
| Build Release (`--no-restore -m:1`) | rc=0, 0 warnings, 0 erros | rc=0, 0 warnings, 0 erros | `/tmp/opencode/phase33/final/build-release.log` |
| Testes Debug | **2.036/2.036**, 0 falhas, 0 skips | **2.083/2.083**, 0 falhas, 0 skips | `/tmp/opencode/phase33/final/test-debug.log` |
| Testes Release | **2.036/2.036**, 0 falhas, 0 skips | **2.083/2.083**, 0 falhas, 0 skips | `/tmp/opencode/phase33/final/test-release.log` |
| `--validate-content src/CCChaos.Game` (Release) | rc=0, 0 erros, 0 avisos | rc=0, 0 erros, 0 avisos | `/tmp/opencode/phase33/final/validate-content.log` |
| Smoke do Game Release `--frames 180` isolado | rc=0; 223 updates/180 frames; `Cenas/texturas: 1/0` | rc=0; descarte 0/0/0; iluminação 0 | `/tmp/opencode/phase33/final/smoke-game.log` |
| `--profile 1800` Release isolado | **rc=1** (`Recursos ativos inconsistentes durante o perfil`) | **rc=0** | `/tmp/opencode/phase33/final/profile.log` |
| `--scene-cycles 2` Release isolado | **rc=1** (`A cena deve possuir exatamente uma textura e uma ativação viva`) | **rc=0** | `/tmp/opencode/phase33/final/scene-cycles.log` |
| Amostra Release, 330 frames, save/captura isolados (1ª e 2ª execuções) | não existia | rc=0 nas duas; `load=Missing` → `save=Saved`, depois `load=Loaded`; descarte limpo; PNG 768×448 | `final/sample-run1.log`, `final/sample-run2.log`, `final/sample-capture.png` |
| `--validate-content` | 0/0 | 0/0 | `final/validate-content.log` |

As falhas de `--profile`/`--scene-cycles` eram um defeito pré-existente de diagnóstico
do Game (`F33-004`), não da Engine: desde a Fase 32 `DemoScene` não possui textura
própria e o contador correto é `0`, mas os diagnósticos ainda exigiam `1`. A remediação
ajustou a expectativa para `0` em `DemoPerformanceRun`, `SceneStressCheck` e
`TitleDiagnostics` e removeu os métodos sem chamadas de produção
`SceneResourceCounts.TextureCreated()`/`TextureDisposed()`.

## 3. Grafo de dependências

```mermaid
graph LR
  MG["MonoGame.Framework.DesktopGL 3.8.6"]
  CBT["MonoGame.Content.Builder.Task 3.8.6"]
  ENG["CCChaos.Engine<br/>biblioteca, sem ProjectReference"]
  GAME["CCChaos.Game<br/>exe DesktopGL"]
  SAMPLE["CCChaos.Engine.PortabilitySample<br/>exe DesktopGL, IsPackable=false"]
  IT["tests/CCChaos.Engine.Tests<br/>xunit.v3 4.0.2"]
  CT["tests/CCChaos.Engine.Contracts.Tests<br/>xunit.v3 4.0.2"]
  ST["tests/CCChaos.Engine.PortabilitySample.Tests<br/>xunit.v3 4.0.2"]
  ENG --> MG
  GAME --> ENG
  GAME --> CBT
  SAMPLE --> ENG
  IT --> ENG
  IT --> GAME
  CT --> ENG
  ST --> SAMPLE
  ST --> ENG
```

- Todos os projetos têm `TargetFramework net10.0`, `Nullable`, `ImplicitUsings`,
  `Deterministic` e `TreatWarningsAsErrors` do `Directory.Build.props`; a versão de
  desenvolvimento é `0.3.2`.
- `CCChaos.Engine.csproj`: único `PackageReference` é
  `MonoGame.Framework.DesktopGL 3.8.6` com `PrivateAssets=all`; zero
  `ProjectReference`.
- `CCChaos.Game.csproj`: `ProjectReference` apenas para a Engine; pacotes MonoGame
  DesktopGL e Content.Builder.Task 3.8.6; conteúdo `Data/`, `Localization/`, `Maps/`
  e `Manifests/` copiado para a saída; `README.md` e avisos de licença incluídos.
- `CCChaos.Engine.PortabilitySample.csproj`: `Exe`, `IsPackable=false`,
  `ProjectReference` apenas para a Engine, pacote MonoGame DesktopGL 3.8.6, dois mapas
  JSON copiados para saída/publicação. Sem MGCB, PNG, fonte ou asset do Game.
- Testes: `Contracts.Tests` referencia somente Engine (+ xunit/MonoGame);
  `PortabilitySample.Tests` referencia somente a amostra e a Engine (+ xunit/MonoGame);
  `Engine.Tests` é a suíte mista histórica que referencia Engine e Game.
- Verificação automatizada do grafo: `SolutionArchitectureTests` lê todos os `.csproj`
  reais (excluindo `bin/`, `obj/`, `artifacts/`, `.git/`), valida a lista fechada de
  arestas aprovadas, detecta ciclos por DFS, calcula fechos transitivos (excluindo o
  próprio nó) e exige que qualquer projeto `CCChaos.Gameplay.*` dependa da Engine e
  nunca do Game (hoje existem zero desses módulos). `SampleArchitectureTests` inspeciona
  o fecho de `ProjectReference`, pacotes, assemblies, `deps.json`, ausência de
  `CCChaos.Game.dll` na saída e conteúdo Tiled próprio. `EnginePublicApiBoundaryTests`
  inspeciona os assemblies reais: a Engine não referencia Game/Sample/Gameplay e toda
  assinatura pública usa somente tipos de `CCChaos.Engine`, `System`/Bcl e
  `MonoGame.Framework` (nenhum tipo de domínio do Game).

## 4. Camadas de responsabilidade

### 4.1. MonoGame nativo

Continua sendo a base de execução, janela, dispositivo gráfico, conteúdo, entrada e
áudio. A amostra usa diretamente `Game`, `GraphicsDeviceManager`, `Texture2D` geradas
em runtime (sem PNG/MGCB/fonte), `KeyboardState`/`MouseState` via fontes da Engine e o
pacote `MonoGame.Framework.DesktopGL` 3.8.6. A escolha do backend e o loop do host
pertencem a cada executável; a Engine referencia MonoGame apenas para compilar
mecanismos que usam tipos gráficos.

### 4.2. Núcleo reutilizável da Engine (sem domínio CCChaos)

`src/CCChaos.Engine` contém 77 arquivos `.cs` (7.164 linhas) em 19 namespaces, com 121
tipos públicos. A auditoria de API pública encontrou cobertura de contrato/uso para
todos, com exceções de renderização dependente de `GraphicsDevice` comprovadas apenas
em runtime/smoke (ver §9). Nenhum módulo contém regras de fazenda, calendário, clima,
economia, pesca, coleta, NPC ou conteúdo do Game.

### 4.3. Módulo de gameplay compartilhável

Nenhum projeto `CCChaos.Gameplay.*` foi criado. Candidatos naturais (transição de
áreas, inventário/contêineres, agenda de pulsos, interação contextual) já têm o
**mecanismo** na Engine (`AreaGraph`, `ScreenFade`, `ContainerTransaction`,
`SimulationScheduler`, `TargetResolver`) e deixam no jogo apenas **política e
vocabulário** próprios: a amostra usa `courtyard`/`terrace`, `drift.pebble`,
`drift.beacon`, pulsos de 1 s e ator 12×12; o Game usa fazenda, estações, economia,
pesca, clima, HUD e save `v1`. Sem dois consumidores com contrato comum, extrair regras
seria congelar política de um jogo (ver critérios e decisão `F33-003`).

### 4.4. Específico do Game

Permanecem no `CCChaos.Game` (183 arquivos `.cs`, 42.375 linhas): conteúdo e 197
arquivos em `Content/`, catálogos e validadores semânticos, 7 mapas ecológicos + 3
mapas de fazenda/estufa/casa, calendário/transição diária, clima, economia/comércio,
save `v1`/migrações/preferências, HUD/UI, áudio, arte, ferramentas de desenvolvedor e
capturas. A amostra replica a separação com `SampleSaveData` v1
(`drift-save.json`), mapas Tiled próprios (`courtyard.json`, `terrace.json`, tileset
`DriftTiles`) e `SampleWorldSession` pura.

## 5. Inventário funcional do demo (§6.3)

Cada comportamento existente no demo foi localizado, classificado e ligado à camada
que o implementa. A coluna “Decisão” usa o vocabulário oficial da Fase 33.

| Categoria | Comportamento/capacidade do CCChaos | Implementação/local | Decisão |
|---|---|---|---|
| Execução e infraestrutura | Inicialização do host, janela, ciclo Update/Draw, encerramento e descarte | MonoGame `DemoGame : Game`, `Program.cs`; `WindowSettings`, `DisplayMetrics`, `SpriteRenderer` na Engine | `KEEP` Engine / `GAME_SPECIFIC` host |
| Execução e infraestrutura | Resolução interna 480×270, escala inteira/letterbox, F11/F2 e política de janela mínima | `PresentationLayout`, `DisplayMetrics`, `ScalingMode`, `WindowSettings`; política de janela/F2 em `DemoGame` | `KEEP` mecanismo / `GAME_SPECIFIC` política |
| Execução e infraestrutura | Tempo de simulação, passo fixo, pausa por domínio e agendamento | `SimulationClock`, `FixedStepTimeline`, `SimulationScheduler`, `SimulationPauseController<T>` | `KEEP` |
| Execução e infraestrutura | Foco/perda de foco, barreira de release, pausa modal e bloqueio de input | `GameplayInputGate`, `ActionInput<T>`, fontes de input; prioridade modal no `DemoGame` | `KEEP` mecanismo / `GAME_SPECIFIC` prioridade |
| Execução e infraestrutura | Render 2D em passes, câmera, zoom, culling, depth sort e luzes | `SpriteRenderer`, `Camera2D`, `DepthSort`, `Light2D`, `ScreenFade` | `KEEP` |
| Execução e infraestrutura | Entrada teclado/mouse, mapeamento de ações, pressed/held/released e roda | `ActionInput<T>`, `KeyboardInputSource<T>`, `MouseInputSource<T>`, `CompositeInputSource<T>`, `HoldInputTracker<T>` | `KEEP` mecanismo / `GAME_SPECIFIC` bindings |
| Execução e infraestrutura | UI: geometria de slots, seleção, foco, rolagem, texto e tooltip | `SlotGridLayout`, `SlotSelection`, `MenuFocus`, `ScrollWindow`, `TextEntry`, `TextWrapper`, `TooltipPlacement`; layout específico no Game | `KEEP` mecanismo / `GAME_SPECIFIC` telas |
| Execução e infraestrutura | Áudio: música, efeitos, canais e volumes | `AudioChannel` na Engine; `DemoAudio` e preferências no Game | `KEEP` mecanismo / `GAME_SPECIFIC` assets/política |
| Execução e infraestrutura | Diagnóstico, contadores, perfil, ciclos de cena e dev tools | `FrameDiagnostics`; `DemoPerformanceRun`, `SceneStressCheck`, `TitleDiagnostics`, `DeveloperTools` no Game | `KEEP` medição / `GAME_SPECIFIC` relatórios e dev tools |
| Mundo | Mapas Tiled JSON, tilesets, camadas, objetos e propriedades | `TiledMapReader`, `TileMap`, `TileLayer`, `TileSet`, `MapObject`; mapas e validação semântica no Game | `KEEP` leitor / `GAME_SPECIFIC` conteúdo |
| Mundo | Coordenadas, ocupação, consultas de grade, reachability e linha de visão | `TileGridQuery`, `TileGridAnalysis`, `GridReachability`, `TileCollision` | `KEEP` |
| Mundo | Colisão estática e obstáculos dinâmicos independentes | `ICollisionSource`, `TileCollision`, `DynamicObstacleGrid` | `KEEP` |
| Mundo | Navegação e pathfinding BFS determinísticos | `GridPathfinder`, `GridPathResult`, `GridPathFollower` | `KEEP` |
| Mundo | Áreas, portais, destinos, spawns e transições | `WorldState`, `AreaWorldState`, `AreaGraph`, `AreaNode`, `AreaLink`, `AreaDestination`; regras de portal no Game | `KEEP`; `EXTEND` em `AreaWorldState.Enumerate()` |
| Mundo | Objetos colocados, recursos, propostas, árvores/arbustos e itens largados | `PlacedObjectState`, `WorldState`; domínio ecológico/recursos/cultivos no Game | `KEEP` estado / `GAME_SPECIFIC` regras |
| Simulação e gameplay | Relógio, calendário, dia/estação, clima e transição diária | `SimulationClock`; `GameCalendar`, `GameDate`, `ValleyWeather`, `DayTransitionRunner` no Game | `GAME_SPECIFIC` |
| Simulação e gameplay | Agricultura, cultivos, qualidade, fertilizantes, aspersores, pomar e estufa | `ForagingSession`/`FarmingSession` etc. no Game; mecanismos de grade/tempo/containers na Engine | `GAME_SPECIFIC` |
| Simulação e gameplay | Pesca: lançamento, mordida, minijogo, covos, catálogo e coleção | `Fishing*` no Game; mecanismos de input/tempo/render na Engine | `GAME_SPECIFIC` |
| Simulação e gameplay | Coleta silvestre, pools, regeneração, árvores/arbustos e eventos | `Foraging*` no Game; `AreaWorldState`, RNG e tempo na Engine | `GAME_SPECIFIC` (performance corrigida em `F32-002`) |
| Simulação e gameplay | Inventário, hotbar, mochilas, baús, containers e transações atômicas | `ItemContainer`, `ItemStack`, `ContainerTransaction`, `IContainerPolicy`; UI/regras de itens no Game | `KEEP` mecanismo / `GAME_SPECIFIC` itens/UI |
| Simulação e gameplay | Economia, carteira, ledger, lojas, comprador, comerciante e remessas | `Containers`/`Simulation` na Engine; `Economy/*`, `Commerce/*`, `Shipping/*` no Game | `GAME_SPECIFIC` |
| Simulação e gameplay | NPCs, diálogo, rotinas, presença e navegação | `DialogueSession`, `GridPathfinder`, `EntityCollection`; `Npc/*` e `Scheduler` no Game | `KEEP` mecanismo / `GAME_SPECIFIC` IA/rotinas |
| Simulação e gameplay | Combate: vida, ataque, impacto, recuo e alvos | `Combat/*` e `TargetResolver` na Engine; arena/inimigos no Game | `KEEP` núcleo / `GAME_SPECIFIC` encontros |
| Simulação e gameplay | Energia, exaustão, sono, cama e transição de dia | `EnergySaveData`, `BedInteraction`, `DayTransition*` no Game; `SimulationPauseController` na Engine | `GAME_SPECIFIC` |
| Simulação e gameplay | Interações contextuais, ferramentas, uso de item e alvo | `TargetResolver`, `TileTarget`, `ActionInput`, `GameplayInputGate`; execução em `DemoScene`/`Tool*` | `KEEP` mecanismo / `GAME_SPECIFIC` efeitos |
| Persistência e produto | Schema de save, `contentRevision`, migrações e legado | `DemoSaveData`, `SaveMigrationGuard`, `LocalProfiles` no Game; `JsonSaveStore<T>`, `IStorageLocation` na Engine | `GAME_SPECIFIC` schema / `KEEP` store; `EXTEND` escrita limitada |
| Persistência e produto | Preferências, perfis, opções de título e áudio | `PlayerMenuPreferences`, `TitlePreferences`, `LocalProfiles` no Game; store genérico na Engine | `GAME_SPECIFIC` |
| Persistência e produto | Dados, catálogos, localização, validação de conteúdo e manifesto | `ContentValidator` (4 arquivos, 1.111 linhas), `ContentValidationCommand`, JSONs e `Manifests/assets.json` no Game; `TiledMapReader` genérico na Engine | `GAME_SPECIFIC` validação semântica; `KEEP` leitor |
| Persistência e produto | Arte, atlas, sprites, mapas, MGCB e pipeline de conteúdo | `Content/` do Game (197 arquivos, `Content.mgcb`, `Diagnostics.spritefont`, PNGs, `.tmj`); MonoGame nativo; `TileMapRenderer`/`SpriteRenderer` na Engine | `GAME_SPECIFIC` assets / `KEEP` render; sem assets na Engine |
| Persistência e produto | Publicação DesktopGL, scripts de release, artefatos e licenças | `scripts/publish.sh`, `README`, avisos de licença e projeto Game; `IsPackable=false` na amostra | `GAME_SPECIFIC` produto; `NOT_APPLICABLE` à Engine |

## 6. Matriz de subsistemas — 12 campos (§6.2)

Legenda: **Ownership recomendado** usa a classificação oficial; **Decisão final** é
`KEEP`, `EXTEND`, `EXTRACT_TO_ENGINE`, `EXTRACT_TO_SHARED_GAMEPLAY_MODULE`, `ADAPTER`,
`GAME_SPECIFIC`, `REMOVE_DUPLICATE`, `DEFER` ou `OWNER_DECISION_REQUIRED`.

| # | Componente / arquivos | Projeto / namespace / assembly | Propósito real | Consumidores em produção | Dependências diretas/transitivas | APIs públicas principais | Manutenção / cobertura | Ownership recomendado | Justificativa semântica | Riscos / custo de migração | Evidência em 2º consumidor | Decisão final |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Mapas, colisão, grade e navegação: `Maps/*`, `Collision/*`, `Navigation/*` | Engine / `CCChaos.Engine.{Maps,Collision,Navigation}` | Ler Tiled, representar tiles, colidir, consultar grade e navegar | Game e amostra | MonoGame; Engine base | `TiledMapReader`, `TileMap*`, `TileCollision`, `DynamicObstacleGrid`, `TileGridQuery`, `GridPathfinder` | 49 `TiledMapTests`, 11 `TileCollisionTests`, 12 `DynamicObstacleGridTests`, 15 `GridPathfinderTests`, 23 `GridPathFollowerTests`; contratos de LOS/reachability | Engine (`KEEP`) | Sem vocabulário de jogo; funciona em mapas e regras distintas | Baixo: sem quebra de API; extração já concluída em fase anterior | Sim: dois mapas Tiled originais, colisão, BFS e grade na amostra | `KEEP` |
| 2 | Mundo e áreas: `World/WorldState.cs` | Engine / `CCChaos.Engine.World` | Estado persistente de objetos por área e grafo de portais | Game e amostra | System.Collections; Engine `Maps`, `UI` | `WorldState`, `AreaWorldState`, `PlacedObjectState`, `AreaGraph`, `AreaDestination`, `Enumerate()` | `WorldStateTests` (13), contrato de enumeração (1), `SampleWorldSessionTests` | Engine (`EXTEND`) | Estado genérico por área; regras de objeto ficam no jogo | Baixo: adição aditiva; risco restrito a ordem de enumeração não garantida | Sim: `AreaWorldState.Enumerate()` na sessão, save/restore e portal | `EXTEND` |
| 3 | Tempo, simulação e RNG: `Simulation/*`, `Randomness/*` | Engine / `CCChaos.Engine.Simulation`, `.Randomness` | Passo fixo, pausa, agendamento e aleatoriedade determinística | Game e amostra | System | `SimulationClock`, `FixedStepTimeline`, `SimulationScheduler`, `SimulationPauseController<T>`, `DeterministicRandom` | `SimulationClockTests` 17, `SimulationSchedulerTests` 12, `EngineSimulationInfrastructureTests` 8, contrato de RNG 8, sessão da amostra | Engine (`KEEP`) | Contratos temporais independentes de domínio | Baixo; nenhum estado novo de save na Engine | Sim: passo fixo, pausa, pulsos e RNG serializado na amostra | `KEEP` |
| 4 | Entrada, alvo e interação: `Input/*`, `Targeting/*`, `Entities/*` | Engine / `CCChaos.Engine.{Input,Targeting,Entities}` | Fontes/composição de input, barreiras de ação, alvos contextuais e entidades | Game e amostra | MonoGame input; Engine `Rendering`, `World` | `ActionInput<T>`, `GameplayInputGate`, `TargetResolver`, `TileTarget`, `EntityCollection`, `InteractionQuery` | `ActionInputTests` 8, `GameplayInputGateTests` 4, `TargetResolverTests` 38, `EntityTests` 13, `SceneManagerTests` etc.; amostra usa alvo/input | Engine (`KEEP`) | Mecanismo de entrada/alvo não carrega regra de uso de item | Baixo; bindings/política permanecem no jogo | Sim: bindings próprios, cursor/mouse, guardião/baú e bloqueio modal | `KEEP` |
| 5 | Contêineres, diálogo e UI: `Containers/*`, `UI/*` | Engine / `CCChaos.Engine.{Containers,UI}` | Pilhas, transações atômicas, política de container, diálogo, geometria e widgets | Game e amostra | System; Engine base | `ItemContainer`, `ContainerTransaction`, `IContainerPolicy`, `DialogueSession`, `SlotGridLayout`, `SlotSelection`, `MenuFocus`, `TextWrapper`, `TooltipPlacement` | Contratos de container/transação (7+9), `DialogueSessionTests` 3, `SlotGridLayoutTests` 18, `SlotSelectionTests` 8, `TextWrapperTests` 9, `TooltipPlacementLayoutTests`; amostra usa diálogo/slots/transação | Engine (`KEEP`) | Mecanismo de estado/UI reutilizável; catálogo e telas são do jogo | Médio se mudar API de transação; aqui não mudou | Parcial/Sim: baú/inventário, diálogo e slots na amostra; widgets não usados ficam cobertos por testes | `KEEP` |
| 6 | Render, apresentação e diagnóstico: `Rendering/*`, `Diagnostics/*` | Engine / `CCChaos.Engine.{Rendering,Diagnostics}` | Câmera, layout, passe 2D, luz, fade, partículas, escala, métricas | Game e amostra | MonoGame Graphics; Engine base | `SpriteRenderer`, `Camera2D`, `PresentationLayout`, `DisplayMetrics`, `Light2D`, `ScreenFade`, `FrameDiagnostics`, `RenderingSettings` | 29 `PresentationLayoutTests`, 42 `Camera2DTests`, 50 `UiScaleTransformTests`, 11 `SpriteSheetTests`, 5 `ScreenFadeTests`, 5 `FrameDiagnosticsTests`, 6 contrato `RenderingSettings`, smokes | Engine (`KEEP`) | Renderização genérica; assets e composição de UI ficam no jogo | Médio/alto (depende de `GraphicsDevice`); contratos headless cobrem matemática, runtime cobre GPU | Sim: `SpriteRenderer`, `Camera2D`, `Light2D`, `ScreenFade`, `RenderingSettings`; layout em teste de apresentação | `KEEP` |
| 7 | Persistência genérica: `Persistence/*` | Engine / `CCChaos.Engine.Persistence` | Envelope versionado, escrita atômica, validação de tamanho e status | Game e amostra | System.Text.Json; Engine base | `JsonSaveStore<T>`, `IStorageLocation`, `SaveWriteResult`, `SaveLoadResult`, `SaveWriteMetrics` | `JsonSaveStoreTests` 25, contratos de limite (2), `SamplePersistenceTests` 4 | Engine (`EXTEND`) | Primitiva de armazenamento sem schema de jogo | Baixo: API preservada; limite agora vale durante a escrita | Sim: `drift-save.json` v1, limite 64 KiB, recarga e rejeição atômica | `EXTEND` |
| 8 | Cenas, animação, áudio e combate de núcleo opcional: `Scenes/*`, `Animation/*`, `Audio/*`, `Combat/*` | Engine / `CCChaos.Engine.{Scenes,Animation,Audio,Combat}` | Interfaces/gerenciamento de cena, clipes, canais de áudio e geometria/linha de ataque | Game (áudio/cenas/combate/anim.) | MonoGame Audio/Graphics; System | `IScene`, `SceneManager`, `AnimationClip`, `AnimationPlayer`, `AudioChannel`, `HealthState`, `AttackTimeline`, `CombatBox`, `HitQuery`, `ImpactReceiver`, `RecoilMotion` | `AnimationTests` 7, `SceneManagerTests` 17, `CombatCoreTests` 9, `CombatImpactTests` 7; testes de áudio/cenário no Game | Engine (`KEEP`; não extrair mais) | Mecanismos opcionais sem regra de jogo; consumidor adicional é hipotético | Baixo; não usados pela amostra, sem prova de segundo consumidor | Não para cenas/animação/áudio/combate na amostra; Game usa | `KEEP` |
| 9 | Conteúdo, dados e validação de domínio do Game: `ContentValidation/*`, `Content/Data`, `Content/Localization`, `Content/Maps` | Game / `CCChaos.Game.ContentValidation` | Regras de itens, cultivos, peixes, economia, mapas, localização e checagem semântica | Game | Engine `TiledMapReader`; JSON/System.Text.Json; assets | `ContentValidator`, `ContentValidationCommand`, `ContentValidationReport`; arquivos JSON/TMJ | 10 classes/266 casos de conteúdo; `--validate-content` 0/0 | Game (`GAME_SPECIFIC`) | Validador conhece regras e IDs do CCChaos; não é camada genérica | Alto se movido: acoplaria Engine a dados do jogo | Não aplicável (amostra tem mapa/IDs próprios e valida na própria sessão) | `GAME_SPECIFIC` |
| 10 | Gameplay do Game: fazenda, pesca, coleta, calendário, clima, economia, NPC, combate e ferramentas | Game / `CCChaos.Game.Gameplay.*` | Regras, conteúdo e estado de jogo específicos | Game | Engine (tempo, mapas, containers, entidades, RNG, input) | Tipos internos/públicos do Game | 1.452 casos da suíte mista (108 arquivos com referência ao Game) | Game (`GAME_SPECIFIC`) | Vocabulário e regras de Stardew/CCChaos; mecanismo já está na Engine | Alto; extração violaria fronteira sem contrato comum | Não: amostra tem regras próprias mínimas | `GAME_SPECIFIC` |
| 11 | Apresentação, UI, diagnóstico e dev tools do Game | Game / `CCChaos.Game.Presentation.*`, `Diagnostics/*`, `DemoGame.*` | HUD, menus, título, capturas, diagnóstico, painel de desenvolvedor e composição do host | Game | Engine `Rendering`, `UI`, `Diagnostics`; assets | `DemoGame`, `DemoHudLayout`, `DemoGame.*`, `DeveloperPanelState` etc. | Testes mistos de HUD/UI/diagnóstico; smokes e `--profile`/`--scene-cycles` | Game (`GAME_SPECIFIC`) | Composição e telas são do produto; Engine fornece primitivas | Médio; já há separação de layout compartilhado no Game | Não; amostra tem HUD bitmap próprio | `GAME_SPECIFIC` |
| 12 | Persistência do Game: `DemoSaveData`, `SaveMigrationGuard`, `LocalProfiles`, preferências | Game / `CCChaos.Game.Persistence` | Schema v1, revisão de conteúdo, migração, perfis e opções | Game | Engine `JsonSaveStore<T>`, `IStorageLocation` | DTOs internos/públicos do Game; `LocalProfiles`, `DesktopStorageLocation` | `SaveCompatibilityIntegrationTests`, `DemosSaveValidationTests`, `JsonSaveStoreTests` (Engine.Tests), testes de preferências | Game (`GAME_SPECIFIC`) | Schema/campos e migrações são do CCChaos | Alto; mover acoplaria Engine a dados de jogo | Não; amostra tem `SampleSaveData` v1 independente | `GAME_SPECIFIC` |
| 13 | Amostra independente `Lumen Drift` | Sample / `CCChaos.Engine.PortabilitySample` | Segundo executável/jogo técnico sobre a Engine | Usuário/testes | Engine; MonoGame; nenhum Game | `PortabilitySampleGame`, `SampleWorldSession`, `SampleSaveData` | 25 testes de amostra/arquitetura; 2 smokes Release + captura | Jogo separado (`ADAPTER` para composição; `GAME_SPECIFIC` para domínio) | Identidade, mapas, regras e save próprios; host explícito | Não se aplica (novo, fora do Game) | É o segundo consumidor | `ADAPTER` + `GAME_SPECIFIC` |
| 14 | Módulos de gameplay compartilhados / roadmap de Minas | — | Eventual contrato comum entre jogos | Nenhum | — | — | Zero módulos; testes arquiteturais garantem que não referenciem Game | `DEFER` / `OWNER_DECISION_REQUIRED` | Sem dois consumidores reais; Minas futuro depende de decisão do proprietário | Criar antes da hora geraria framework especulativo | Não | `DEFER` (F33-003); F32-005: `OWNER_DECISION_REQUIRED` fora desta fase |

## 7. Mapa de APIs públicas por namespace

| Namespace | Principais tipos públicos | Papel na Engine | Consumidor real |
|---|---|---|---|
| `CCChaos.Engine` | `WindowSettings` | Ajustes de janela validáveis | Game |
| `CCChaos.Engine.Animation` | `AnimationClip`, `AnimationPlayer` | Clipes e reprodução | Game/testes |
| `CCChaos.Engine.Audio` | `AudioChannel` | Canal de áudio descartável | Game |
| `CCChaos.Engine.Collision` | `TileCollision`, `DynamicObstacleGrid`, `ICollisionSource` | Colisão AABB, LOS e obstáculos dinâmicos | Game, amostra |
| `CCChaos.Engine.Combat` | `HealthState`, `AttackTimeline`, `CombatBox`, `HitQuery`, `ImpactReceiver`, `RecoilMotion` | Núcleo determinístico de combate | Game/testes |
| `CCChaos.Engine.Containers` | `ItemStack`, `ItemContainer`, `ContainerTransaction`, `IContainerPolicy` | Pilhas, transferências e transações atômicas | Game, amostra |
| `CCChaos.Engine.Diagnostics` | `FrameDiagnostics`, `DiagnosticsSnapshot`, `DiagnosticsTotals` | Métricas de frame/update/draw | Game, amostra |
| `CCChaos.Engine.Entities` | `Entity`, `EntityCollection`, `EntityState`, `InteractionQuery` | Entidades e coleção | Game, amostra |
| `CCChaos.Engine.Input` | `ActionInput<T>`, fontes de teclado/mouse, `CompositeInputSource<T>`, `GameplayInputGate`, `HoldInputTracker<T>` | Leitura, composição e barreiras | Game, amostra |
| `CCChaos.Engine.Maps` | `TiledMapReader`, `TileMap`, `TileLayer`, `TileSet`, `MapObject`, `TileMapRenderer`, `TileGridQuery` | Leitura/render de Tiled e consultas espaciais | Game, amostra |
| `CCChaos.Engine.Navigation` | `GridPathfinder`, `GridPathFollower`, `GridPathResult` | BFS e seguimento de rota | Game, amostra (BFS) |
| `CCChaos.Engine.Persistence` | `JsonSaveStore<T>`, `IStorageLocation`, resultados/métricas | Persistência genérica versionada | Game, amostra |
| `CCChaos.Engine.Randomness` | `DeterministicRandom` | RNG determinístico serializável | Game, amostra |
| `CCChaos.Engine.Rendering` | `SpriteRenderer`, `Camera2D`, `PresentationLayout`, `RenderingSettings`, `Light2D`, `ScreenFade`, `DepthSort`, `SpriteSheet`, `ParticlePool`, `UiRasterSnap`, `UiScaleTransform` | Render 2D, câmera, luz, fade e escala | Game, amostra (subconjunto) |
| `CCChaos.Engine.Scenes` | `IScene`, `SceneManager` | Troca/transição de cenas | Game/testes |
| `CCChaos.Engine.Simulation` | `SimulationClock`, `FixedStepTimeline`, `SimulationScheduler`, `SimulationPauseController<T>` | Tempo, passo, agenda e pausa | Game, amostra |
| `CCChaos.Engine.Targeting` | `TargetResolver`, `TileTarget` | Alvo direcional/mundo/mouse/cursor | Game, amostra |
| `CCChaos.Engine.UI` | `DialogueSession`, `SlotGridLayout`, `SlotSelection`, `TooltipPlacement`, `TextWrapper`, etc. | Diálogo, geometria e widgets | Game, amostra (diálogo/slots) |
| `CCChaos.Engine.World` | `WorldState`, `AreaWorldState`, `PlacedObjectState`, `AreaGraph`, `AreaDestination` | Estado por área e grafo de portais | Game, amostra |

Cobertura de tipos públicos: a varredura de 121 tipos públicos encontrou inicialmente
7 sem menção direta em testes (`AudioChannel`, `Enumerator`, `IContainerPolicy`,
`MapObject`, `RenderingSettings`, `SpriteRenderer`, `TileMapRenderer`). Desses,
`RenderingSettings.Validate` e o valor padrão ganharam contrato dedicado (6 casos);
`Enumerator` é exercitado pelo contrato de enumeração; `AudioChannel` é exercitado pela
suíte de áudio do Game; `IContainerPolicy` por testes de containers/transações;
`MapObject` pela leitura/objetos de `TiledMapTests`; `SpriteRenderer` e
`TileMapRenderer` dependem de `GraphicsDevice` e são provados em runtime/smoke, não em
testes headless.

## 8. Decisões arquiteturais avaliadas (§7.2)

As 16 questões foram examinadas sem obrigação de implementar todas. A opção escolhida
privilegia simplicidade e evidência real; nenhuma nova abstração foi criada sem
consumidor.

| # | Problema real | Opção mais simples | Decisão | Custo/benefício e risco | Evidência/2º consumidor |
|---|---|---|---|---|---|
| 1 | Engine única × módulos separados | Manter uma assembly | `KEEP` assembly única | Baixo custo; evita versionamento e grafo de pacotes; Engine tem 77 arquivos | Game e amostra referenciam a mesma DLL |
| 2 | Módulos opcionais de apresentação/mundo/UI/persistência/gameplay | Um projeto `CCChaos.Gameplay.*` só quando houver contrato comum | `DEFER` | Extrair agora duplicaria fronteira/pacotes e congelaria política; ganho zero nesta fase | Amostra usa apresentação/mundo/UI/persistência pelo núcleo; zero módulos compartilhados |
| 3 | Abstrações puras × APIs com `GraphicsDevice` | Manter tipos MonoGame concretos onde gráficos são necessários | `KEEP` | Menos adaptadores; testes headless cobrem matemática e runtime cobre GPU; risco de não testar render sem dispositivo | `SpriteRenderer`/`TileMapRenderer` usados na amostra e Game, validados em smoke/capture |
| 4 | Interface `Game` do MonoGame × host próprio | Herdar `Microsoft.Xna.Framework.Game` | `KEEP` MonoGame `Game` | Loop nativo, sem framework concorrente; host explícito em 2 executáveis | `DemoGame` e `PortabilitySampleGame` herdam `Game` |
| 5 | Organização/leitor de conteúdo | `TiledMapReader` genérico + conteúdo no jogo | `KEEP` | Não presume assets do CCChaos; validação semântica permanece no Game | Dois mapas próprios da amostra e 10 mapas do Game |
| 6 | Serviços e inicialização | Composição explícita no host/sessão, sem container | `KEEP` | Sem DI/reflexão; custo é escrever o host, mitigado pelo guia/amostra | `PortabilitySampleGame` compõe serviços diretamente |
| 7 | Logging/diagnóstico | `FrameDiagnostics` e contadores de recurso explícitos | `KEEP` | Métricas simples e testáveis; sem logging global/plugável | Game perfil/ciclos; amostra imprime resumo e PNG |
| 8 | Sistema de cenas/áreas | `SceneManager` opcional na Engine; áreas via `WorldState`/`AreaGraph` | `KEEP` | A amostra troca áreas com `AreaGraph` + `ScreenFade` e não força cenas; sem generalização extra | Game usa `SceneManager`; amostra usa troca de área direta |
| 9 | API de persistência | `JsonSaveStore<T>` com envelope e `IStorageLocation` | `EXTEND` escrita limitada | Mantém API e adiciona proteção contra payload grande durante serialização | `SamplePersistenceTests` + contratos + save do Game |
| 10 | Modelo de entidade | `Entity`/`EntityCollection` mínimos | `KEEP` | Sem ECS/IA; cada jogo adiciona estado específico | Ator/guardião na amostra; Game usa entidades/elenco próprio |
| 11 | Arquitetura orientada a eventos | Chamadas diretas e callbacks explícitos | `KEEP` | Menos indireção; eventos onde já existem (scheduler/callbacks) são suficientes | Amostra usa callbacks/sessão; sem barramento novo |
| 12 | ECS | Não adotar | `KEEP` sem ECS | Não há necessidade demonstrada; ECS adicionaria conceitos e migração sem ganho comprovado | Nenhum consumidor pede ECS |
| 13 | Injeção de dependência | Sem container DI | `KEEP` composição manual | Evita registro/reflexão e mantém o ciclo visível; boilerplate documentado | Host da amostra e Game compõem manualmente |
| 14 | Plugins/mods | Não introduzir | `KEEP` fora da Engine | Sem requisito/segundo consumidor; risco de API prematura e segurança | Nenhum plugin no repo; não previsto nesta fase |
| 15 | NuGet × referência de projeto | `ProjectReference` no repositório | `KEEP` referência de projeto | Simples, determinístico, sem publicação remota; distribuição externa não é escopo | Sample e Game referenciam Engine por projeto; `SolutionArchitectureTests` validam |
| 16 | Template de projeto | Amostra executável + guia; sem template agora | `DEFER` template | Guia/amostra já provam o caminho e evitam projeto gerado obsoleto; reavaliar se houver terceiros | `Lumen Drift` compila/roda/testa; guia §13 |

## 9. Reavaliação de F32-001..007

| Achado | Estado anterior | Reavaliação Fase 33 | Evidência final |
|---|---|---|---|
| F32-001 (docs desatualizados) | Corrigido anteriormente | **Fechado**: documentos canônicos e da fase revisados e alinhados; nova remediação atualizou contagens e achados | Docs atualizados; `git diff --check` limpo |
| F32-002 (alocações LINQ por frame na forragem) | Aberto/parcial antes da remediação | **Fechado**: `ForagingSession` ganhou caches por revisão (`ActiveForMap`, `TreesForMap`, `BushesForMap`), invalidados em `AdvanceDay`/`CollectAt`/`PlantWildSeed`/`ChopWildTree`; medição 2.752 B/frame (100 frames, 6 views no Meadow) → 0 B/1000 chamadas | `ForagingViewCacheTests` (1 caso), `ForagingTransactionTests` (3), 70 testes de forragem Release |
| F32-003 (`GetAll` boxando) | Aberto | **Fechado**: `AreaWorldState.Enumerate()` sem boxing; 40 B/chamada → 0 B/chamada; 4 call sites no Game adotaram | `AreaWorldStateEnumerationContractTests`; `DemoScene` (3), `SprinklerIrrigation` (1) |
| F32-004 (`JsonSaveStore` sem limite durante serialização) | Aberto | **Fechado**: `BoundedWriteStream` privado limita durante a escrita; payload ~2 MB rejeitado sem temporário residual, sem flush/publicação e preservando slot anterior; fronteira exata salva/carrega | `JsonSaveStoreBoundContractTests` (2), `SamplePersistenceTests` |
| F32-005 (Minas/roadmap) | Registrado | **Documentado**: nota de status no roadmap; Minas não implementadas; decisão do proprietário para escopo futuro permanece `OWNER_DECISION_REQUIRED`, sem bloquear a Fase 33 | `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_31-53.md`; nenhuma Fase 34 iniciada |
| F32-006 (throttling/primeiro intervalo) | Observação de perfil | **Não reproduzido como defeito da Engine**: 3 execuções Release isoladas controladas (`--frames 180`) rc=0; primeiro intervalo FPS 39,7/33,5/36,4 e UPS 60,5/60,1/60,1 (25,19/29,87/27,44 ms), depois estável 59,5–59,8 FPS (~16,7 ms); ambiente `DISPLAY=:0`, Wayland (`WAYLAND_DISPLAY=wayland-0`) | `throttle-run1..3.log`; conclusão: variância de aquecimento/início de janela/compositor, `NOT VERIFIED` como defeito da Engine |
| F32-007 (auditoria de cobertura) | Pendente | **Fechado por auditoria + testes não redundantes**: classificação dos testes, contratos de fronteira/partículas/rendering, testes arquiteturais e de forragem; tipos de render dependentes de GPU documentados como cobertura de runtime | §10 abaixo; suítes 2.083/2.083 |

## 10. Classificação e cobertura dos testes (§14.1 e §14.4)

### 10.1. Classificação por dependências reais (não por pasta)

| Rótulo | Projeto/arquivos | Casos | Dependências reais | O que comprova |
|---|---|---:|---|---|
| `ENGINE_CONTRACT_TEST` | `CCChaos.Engine.Contracts.Tests` (15 classes) | **105** | Somente `CCChaos.Engine` + xunit/MonoGame; sem Game | Contratos públicos, limites, invariantes e fronteira da API |
| `ENGINE_UNIT_TEST` | `CCChaos.Engine.Tests`, 33 arquivos de teste sem `using CCChaos.Game`/`CCChaos.Game.` (+ 1 auxiliar `MapTestData.cs`) | **501** | Engine (+ Game no projeto, mas não nos arquivos) | Algoritmos e mecanismos da Engine (mapa, câmera, layout, input, tempo, containers, UI core) |
| `GAME_UNIT_TEST` + `GAME_INTEGRATION_TEST` + `CONTENT_VALIDATION_TEST` | `CCChaos.Engine.Tests`, 108 arquivos com referência ao Game; 1.452 casos | **1.452** | Engine + Game | Regras, integração de sistemas, save/migração, UI e validação de conteúdo (10 classes/266 casos de conteúdo) |
| `RUNTIME_OR_GRAPHICS_TEST` | smokes/capturas/profile/scene-cycles (fora da suíte xunit) | 0 casos xunit | Executável Release + dispositivo gráfico | Loop, descarte, PNG e diagnóstico; nenhuma asserção gráfica em teste headless |
| Testes da amostra independente | `CCChaos.Engine.PortabilitySample.Tests` (5 classes) | **25** | Amostra + Engine + xunit/MonoGame; sem Game | Sessão/persistência/apresentação da amostra + arquitetura do grafo |

Total da suíte: 105 + 501 + 1.452 + 25 = **2.083 casos**. `Engine.Tests` contém 141
classes de teste; 114 arquivos citam o Game — 108 arquivos com casos de teste (1.452
casos) + 6 auxiliares sem casos — e 34 não citam — 33 arquivos de teste (501 casos) +
1 auxiliar (`MapTestData.cs`).
Nenhum teste instancia `GraphicsDevice`, `Game`, `DemoGame`, `Texture2D` ou
`SpriteBatch`; as únicas referências a `DemoGame` em testes são métodos estáticos
puros. Não houve renomeação em massa nem criação de novos projetos de teste além dos
dois já previstos (contratos e amostra).

### 10.2. Cobertura comportamental auditada (§14.4)

| Dimensão | Onde está coberto | Observação |
|---|---|---|
| Normal/feliz | Suítes de Engine, contratos, amostra e Game | Inclui `SampleWorldSessionTests` de ponta a ponta |
| Entradas inválidas/limites | Contratos de `RenderingSettings` (dimensões/modo), `ParticlePool` (capacidade/NaN/Infinity/emit inválido), `JsonSaveStore` (tamanho/envelope), `TargetResolver`, containers | Erros validados antes de mutar estado |
| Overflow/underflow/limites numéricos | `CameraPixelAlignmentTests` (zoom/percentuais), `UiScaleTransformTests`, contratos de partículas/grid/LOS, simulação | Cobertura de matemática e saturação |
| NaN/Infinity/não finito | `ParticlePoolContractTests` rejeita; validações de posição/velocidade e saves da amostra (`float.IsFinite`) | `RenderingSettings` exige dimensões positivas |
| Estados inválidos/transição | `SceneManagerTests`, `DialogueSessionTests`, `SimulationSchedulerTests`, `ContainerTransactionContractTests`, sessão da amostra | Falhas preservam estado anterior |
| Idempotência | `SamplePersistenceTests` (recarga), `ForagingViewCacheTests` (cache estável), `ParticlePool` expiração, `ScreenFade` one-shot | Sem duplicação de recompensa/transação |
| Falha e recuperação | `JsonSaveStoreBoundContractTests`, `SamplePersistenceTests` (save adulterado, envelope inválido, limite), `ForagingTransactionTests` (falha após recompensa válida), `Combat*` | Escrita atômica e rollback lógico |
| Determinismo | `DeterministicRandom` contrato, simulação, `GridPathfinder` BFS, amostra (pulso/RNG após reload) | Estado RNG/relógio no save |
| Descarte/ciclo de vida | `ScreenFade`, `SceneManager`, `AudioChannel`, `SpriteRenderer` em runtime, resumo de descarte da amostra/Game | Sem `GraphicsDevice` em testes headless |
| Compatibilidade | `JsonSaveStore` envelope, `SaveMigrationGuard`/migrações no Game, `SampleSaveData` v1 | Goldens/legado preservados |
| Arquitetura/fronteira | `EnginePublicApiBoundaryTests` (3), `SolutionArchitectureTests` (4), `SampleArchitectureTests` (5) | Inspeção de assemblies e `.csproj` reais |

## 11. Auditoria do Content Pipeline (§11)

Separação adotada: (1) base MonoGame, (2) leitores/helpers genéricos da Engine,
(3) validação de formato/estrutura, (4) conteúdo e validação semântica de cada jogo.

1. **MonoGame nativo:** `CCChaos.Game` usa `Content.mgcb`, `SpriteFont`/fonte e
   `ContentManager`; a Engine não possui pipeline MGCB, fontes nem assets. A amostra
   não usa MGCB: gera duas texturas procedurais (64×16 tiles e 80×16 sprites) em
   `Texture2D` e desenha texto com `PixelText` 3×5 via retângulos. Não há PNG, fonte,
   áudio ou efeitos no projeto da amostra.
2. **Engine genérica:** `TiledMapReader` lê o subset Tiled JSON (mapa, tilesets,
   camadas de tiles e objetos ponto); `TileMapRenderer`/`SpriteRenderer` desenham
   usando `Texture2D` e `SpriteBatch` fornecidos pelo host. A Engine não conhece
   `Content/CCChaos`, `FarmProps.png`, `FarmingAtlas`, `FishingIconAtlas`, `foraging.json`,
   `economy.json` nem qualquer ID do Game. `MapObject` é dado passivo; a interpretação
   semântica pertence ao jogo.
3. **Validação:** `CCChaos.Game.ContentValidation.ContentValidator` (982 linhas) e
   `ContentValidationCommand`/`Report` permanecem no Game porque validam catálogos,
   IDs, referências, dimensões de atlas e regras de CCChaos; a amostra valida seus
   próprios mapas/objetos ao carregar e rejeita saves inválidos. O comando
   `--validate-content` continua retornando 0 erros/0 avisos. Não há camada genérica
   de validação estrutural nova: `TiledMapReader` já rejeita formato inválido e a
   validação de domínio não justifica abstração sem segundo consumidor.
4. **Conteúdo do Game:** 197 arquivos em `Content/`: 13 JSONs de dados
   (`commerce`, `crops`, `economy`, `enemies`, `farmland`, `fishing`, `foraging`,
   `items`, `player-animation`, `props`, `resources`, `schedules`, `settings`), 3 JSONs
   de localização, 10 mapas `.tmj` (7 ecológicos + Farmhouse/Farm/Greenhouse), tilesets
   e sprites PNG, `Fonts/DejaVuSans.ttf` + `Diagnostics.spritefont`, `Manifests/assets.json`,
   `Content.mgcb` e `Effects/README.md`. Todos são específicos do Game e preservados
   sem edição nesta fase.
5. **Amostra:** dois mapas Tiled JSON originais (`courtyard.json`, `terrace.json`) de
   24×14, tile 16×16, tileset `DriftTiles`, IDs `drift.*`; copiados para
   saída/publicação. `SampleArchitectureTests` verifica que os mapas são próprios e que
   nenhum asset do Game está na saída. O carregamento em runtime foi comprovado pelos
   smokes (mapas carregados, área `courtyard`, portal/terrace, PNG 768×448).

## 12. Auditoria de persistência (§12)

| Camada | Componente | Contrato e limites | Evidência/observação |
|---|---|---|---|
| Primitiva de armazenamento | `IStorageLocation` | Abstrai leitura/escrita/exclusão; a amostra implementa `SampleStorageLocation`; o Game usa `DesktopStorageLocation` | Testes de store e amostra; caminhos absolutos/portáveis onde aplicável |
| Serialização e escrita segura | `JsonSaveStore<T>` | Envelope `{version,data}`, `JsonSaveStore` valida limite de bytes **durante** a escrita com `BoundedWriteStream`, grava em temporário, faz flush e publica atomicamente; em erro preserva slot anterior e remove temporário | `JsonSaveStoreTests` 25, `JsonSaveStoreBoundContractTests` 2, `SamplePersistenceTests` 4; ~2 MB rejeitado sem resíduo; limite exato salva/carrega |
| Versionamento genérico | `JsonSaveStore<T>` | `version` no envelope; `SaveLoadStatus`/`SaveLoadResult`/`SaveWriteResult`/métricas | Testes de envelope inválido/versão; sem compressão/criptografia (fora do escopo) |
| Schema do jogo | `DemoSaveData` v1 + `SaveMigrationGuard` | Campos do CCChaos, `contentRevision` atual/anteriores (`phase25-1`, `phase29-1`, `phase29-2`, etc.), cópia `.phase25-recovery` antes da primeira escrita migrada, validação por bloco (`Chests` etc.) e rejeição de revisão desconhecida | Testes de compatibilidade/migração/save no Game; nunca lidos saves pessoais em prova |
| Preferências/perfis | `LocalProfiles`, `PlayerMenuPreferences`, `TitlePreferences` | `title-options.json` via store (limite 4.096 B); até 96 perfis, diretórios hex de 32 caracteres, caminho legado raiz, proteção contra symlink/escape e remoção atômica | Testes de preferências/perfis e arquivos isolados |
| Amostra | `SampleSaveData` v1 + `SampleStorageLocation` | Schema próprio (`areaId`, ator/direção, áreas/objetos, inventário/baú, `litObjectIds`, relógio/timeline, `randomState`, `pulsos`, paleta/fase); `drift-save.json`, limite 64 KiB; validação integral antes de aplicar | `SamplePersistenceTests`: round-trip, falha de limite preservando slot, erros de envelope e saves adulterados; smokes 1/2 em diretório isolado |
| Proteção de save pessoal | Separação por diretório/slot | Testes usam `Directory.CreateTempSubdirectory`; provas de runtime usam `/tmp/opencode/phase33/...`; nenhum caminho pessoal foi lido/escrito | `git status` e logs isolados |

## 13. Auditoria de ciclo de vida e ownership de recursos (§13)

| Recurso | Criação/inicialização | Usuários | Descarte | Recriação após resize/reset | Evidência/limitação |
|---|---|---|---|---|---|
| `Texture2D` de conteúdo do Game | `ContentManager.Load<Texture2D>` no host/`FarmingAssets`/mapas | `DemoScene`, UI, HUD, render | `ContentManager`/`FarmingAssets` no encerramento; cena não descarta textura compartilhada | Gerenciada pelo pipeline/ContentManager; não recriada manualmente | `DemoScene` recebe texturas por parâmetro; `FarmingAssets.Dispose` no `DemoGame.Dispose`; `--scene-cycles` e `--profile` comprovam 0/0/0 |
| `Texture2D` procedurais da amostra | `PortabilitySampleGame.LoadContent` (`CreateTileTexture`, `CreateSpriteTexture`) | `SpriteRenderer`/HUD/desenho da sessão | `PortabilitySampleGame.Dispose` descarta as duas; resumo `texturas=2/2` | Não recriadas em resize; recriadas se novo host/LoadContent | `final/sample-run1.log`/`sample-run2.log` mostram descarte 2/2 |
| `RenderTarget2D` e `SpriteBatch` | `SpriteRenderer` cria `SpriteBatch`, `_renderTarget`, `_lightMask`, `_radial`, accum/multiply e pixel branco em `RecreateResources`/`EnsureFrameTarget` | `SpriteRenderer` (passes mundo/UI/luz) | `SpriteRenderer.Dispose` descarta todos; troca de tamanho descarta o RT anterior; evento `DeviceReset` invalida e recria | Sim: `EnsureFrameTarget` recria RT quando o raster muda; `RecreateResources` após `GraphicsDevice.DeviceReset` | `SpriteRenderer.Dispose` desinscreve evento e zera estado; `--profile`/`--scene-cycles` e smokes sem recursos vivos |
| `SpriteFont` | `ContentManager.Load<SpriteFont>` no Game | HUD, menus, diálogo | Ownership do `ContentManager` (não descartar manualmente) | — | `Content/Fonts/Diagnostics.spritefont`; amostra não usa fonte (PixelText) |
| `Effect` | Nenhum `Effect` carregado nos projetos atuais | — | — | — | `Content/Effects/README.md` documenta a ausência/limite; não validado |
| Buffers GPU/addicionais | MonoGame gerencia `SpriteBatch`/render targets; Engine não expõe buffers GPU próprios | — | Via `SpriteRenderer` | — | Sem `VertexBuffer`/`IndexBuffer` próprios no código auditado |
| `ContentManager` | MonoGame cria/possui no host do Game (`Content`) | Todo o Game | Descartado por `Game.Dispose`/MonoGame; nunca descartado pela Engine/Game manualmente | — | Ownership MonoGame; cena não descarta textura do manager |
| Áudio (`AudioChannel` e `DemoAudio`) | `DemoAudio.Load`/criação de canais; `AudioChannel` na Engine | Game | `DemoAudio.Dispose` e canais de título; resumo de canais próprios | Recriação por troca de áudio | `--scene-cycles` imprime canais de áudio após descarte; amostra não usa áudio (`NOT VERIFIED` para 2º consumidor) |
| Câmera/renderer/layout | Host/sessão criam `Camera2D`, `SpriteRenderer`, `PresentationLayout`/`DisplayMetrics` | Game/amostra | Renderer descartado pelo host; objetos de layout/câmera são estado gerenciado/sem recursos nativos | Layout recalculado a cada frame a partir de `DisplayMetrics`/janela | `SpriteRenderer` é `IDisposable`; amostra descarta em `Dispose`; testes de layout |
| Componentes de mundo/sessão | `WorldState`, `AreaWorldState`, `EntityCollection`, cenas, `FarmingAssets` | Game/amostra | `SceneManager.Dispose`/`DemoScene.Exit`/`PortabilitySampleGame.Dispose`/sessão | Nova cena/área recompõe estado; sessão pura testável | `SampleArchitectureTests` e `SampleWorldSessionTests`; Game `--scene-cycles` valida descarte de cena |

Nenhum recurso de GPU é criado em testes headless; a prova de descarte é feita em
runtime isolado e pelos resumos de recursos. Revisão visual/HiDPI/Windows e
recriação após eventos reais de dispositivo permanecem `NOT VERIFIED`.

## 14. Comparação antes/depois (§19.4)

| Dimensão | Antes (HEAD `8aecbef`/início da Fase 33) | Depois (remada final) |
|---|---|---|
| Grafo de dependências | Engine ← Game; Engine sem `ProjectReference`; uma suíte mista | Engine ← Game e Engine ← amostra independente; duas suítes de contrato/amostra; sem ciclo; amostra sem Game direto/transitivo |
| Infra duplicada removida | Não havia segundo consumidor; nenhum código duplicado extraído | Nenhum mecanismo movido/extraído; apenas 2 EXTENDs compatíveis na Engine; nenhum módulo compartilhado |
| Chamadas reais da Engine pelo Game | Grande uso histórico em 19 namespaces | Mantido; `Enumerate()` adotado em 4 call sites quentes; `JsonSaveStore` com escrita limitada usado pelo save v1 |
| Chamadas reais da Engine pela amostra | 0 (amostra não existia) | `Lumen Drift` usa mapas, colisão, mundo, áreas, entidades, alvos, input, tempo, RNG, containers, diálogo, UI de slots, câmera, luz, fade, persistência, diagnóstico e render |
| Novas APIs/trocar comportamentos | — | `AreaWorldState.Enumerate()` + enumerador struct (aditivo); `JsonSaveStore` passa a limitar durante a escrita (contrato compatível); nenhuma API removida |
| Boilerplate do consumidor | Sem segundo jogo; apenas Game com host grande | Amostra: 6 `.cs` (1.476 linhas) + 2 mapas (8.563 B), host explícito `Game` com `LoadContent/Update/Draw/Dispose`, CLI de 4 opções; nenhum helper de bootstrap/DI/registry novo na Engine |
| Módulos compartilhados e consumidores | 0 | 0 (F33-003; critérios na matriz de paridade) |
| Testes adicionados | 2.036 casos de base | +47 casos em novos arquivos: 18 contratos Engine-only (`AreaWorldState` 1, `JsonSaveStore` 2, `EnginePublicApiBoundary` 3, `ParticlePool` 6, `RenderingSettings` 6), 25 da amostra (16 de comportamento + 5 de `SampleArchitectureTests` + 4 de `SolutionArchitectureTests`) e 4 de forragem no `Engine.Tests` (transação 3 + cache 1) = **2.083** |
| Comportamento/regressões | — | F32-002 corrigido (alocações de forragem), F33-004 corrigido (`--profile`/`--scene-cycles` rc=0), `--validate-content` 0/0, smokes e recarga da amostra OK; 2.083/2.083 em Debug e Release |
| Custos remanescentes | — | Host/UI/validação semântica continuam manuais em cada jogo; módulos de cena/áudio/animação/combate/partículas/widgets sem 2º consumidor; render GPU dependente de runtime; nenhuma métrica de “percentual de reuso” é declarada sem denominador |

## 15. Achados finais da fase

| ID | Classificação | Estado | Verificação | Resumo |
|---|---|---|---|---|
| F33-001 | `PERFORMANCE_FINDING` | `FIXED_PENDING_OWNER_REVIEW` | PASS | `GetAll()` boxava (40 B/chamada); `Enumerate()` mediu 0 B/chamada; 4 call sites no Game; contrato dedicado. Endereça F32-003. |
| F33-002 | `DATA_OR_SAVE_RISK` | `FIXED_PENDING_OWNER_REVIEW` | PASS | Escrita limitada durante serialização; ~2 MB rejeitado sem temporário resíduo e com slot anterior preservado; limite exato OK. Endereça F32-004. |
| F33-003 | `ARCHITECTURAL_DECISION` | `DOCUMENTED` | PASS | Nenhum módulo de gameplay compartilhado; mecanismos na Engine, políticas nos jogos; critérios e evidências registrados. |
| F33-004 | `CONFIRMED_BUG` (Game, diagnóstico) | `FIXED_PENDING_OWNER_REVIEW` | PASS | Expectativa obsoleta `Textures==1` corrigida para `0`; métodos mortos removidos; `--profile 1800` e `--scene-cycles 2` rc=0 após remediação. |
| F33-005 | `PERFORMANCE_FINDING` | `FIXED_PENDING_OWNER_REVIEW` | PASS | F32-002: cache por revisão na forragem elimina 2.752 B/frame em 100 frames (6 views) → 0 B/1000 chamadas; invalidação testada. |
| F33-006 | `NOT_VERIFIED` | `NOT VERIFIED` | NOT VERIFIED | Revisão visual/manual de capturas, áudio, input físico, HiDPI/redimensionamento, Windows e aprovação estética do proprietário não executados; PNGs validados por assinatura/dimensões. |

## 16. Limitações e próximo passo permitido

- A amostra não exerce áudio, animação, `IScene`/`SceneManager`, combate,
  partículas, `TextWrapper`, `ScrollWindow`, `TooltipPlacement`, `HoldInputTracker`,
  `GridPathFollower`, `SpriteSheet`, `UiRasterSnap` ou `UiScaleTransform`; esses módulos
  mantêm a cobertura existente (Engine/Game) sem segundo consumidor independente.
  `PresentationLayout` é usado apenas em teste de apresentação da amostra, não no loop
  de runtime dela; `RenderingSettings` é usado no host.
- O PNG da amostra (768×448) foi validado por assinatura/dimensões e execução, não por
  inspeção visual; a aprovação estética/manual é do proprietário.
- `--profile`/`--scene-cycles` foram executados em Release isolado após a remediação;
  os números de perfil são evidência do cenário, não benchmark universal nem promessa
  de “zero alocação” para todo caminho.
- F32-005 (Minas) permanece fora do escopo e sob decisão do proprietário; nenhuma
  Fase 34 foi iniciada.
- A Fase 33 foi aceita e encerrada formalmente pelo proprietário em 01/01/2027, com tag
  anotada `phase-33` e envio de `main`/tag ao `origin`. Nenhum release ou pacote novo foi
  criado; a Fase 34 não está autorizada.
