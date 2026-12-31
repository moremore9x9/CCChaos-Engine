# Fase 33 — Matriz de paridade de capacidades

Data: 31/12/2026. Esta matriz confronta cada categoria funcional do demo
`CCChaos.Game` com a camada que a implementa, o que um novo jogo configura, o que
permanece política específica, o uso real feito pela amostra independente
`Lumen Drift` (`CCChaos.Engine.PortabilitySample`) e a evidência de teste. A Fase 33
aguarda revisão/aceite do proprietário (commit local criado em 31/12/2026, sem tag/push).

## Como ler

- **Camadas:** `MONOGAME_NATIVE` (base de execução/conteúdo/entrada/áudio),
  `ENGINE_CORE` (mecanismo genérico em `CCChaos.Engine`), `SHARED_GAMEPLAY_MODULE`
  (módulo de domínio comum; **nenhum existe hoje**), `GAME_SPECIFIC` (regra/conteúdo
  do jogo) e `ADAPTER_OR_COMPOSITION` (host/composição que liga Engine e MonoGame).
- **Status:** `REUSED` (a amostra chama a API real da Engine), `CONFIGURED` (a amostra
  configura um serviço/contrato reutilizável), `SHARED_MODULE` (módulo compartilhado
  com consumidores reais; nenhum nesta fase), `GAME_SPECIFIC` (o comportamento é
  política/conteúdo do jogo e não existe módulo comum), `MISSING` (lacuna concreta
  para o novo jogo), `NOT_APPLICABLE` (não se aplica à Engine/novo jogo técnico) ou
  `NOT_VERIFIED` (capacidade existe, mas sem segundo consumidor ou prova manual).
- “Uso real na amostra” só registra chamadas existentes no código de runtime/testes
  da amostra; recursos não exercitados por ela permanecem explicitamente não
  verificados, sem presumir adoção. `PresentationLayout` aparece apenas em
  `SamplePresentationTests.cs` (teste), não no loop da amostra.

## 1. Execução e infraestrutura

| Comportamento no CCChaos | Camada | API/módulo | O que o novo jogo configura | Regra própria restante | Uso real na amostra | Evidência/testes | Status |
|---|---|---|---|---|---|---|---|
| Inicialização, janela, loop `Update`/`Draw`, encerramento | `MONOGAME_NATIVE` + `ADAPTER_OR_COMPOSITION` | `Microsoft.Xna.Framework.Game`; `PortabilitySampleGame : Game`, `Program.cs` | Classe `Game`, `GraphicsDeviceManager`, conteúdo, ciclo e CLI | Janela, título, opções, ordem de update/draw e encerramento | `PortabilitySampleGame` com `LoadContent`/`Update`/`Draw`/`Dispose`, CLI `--version`/`--frames`/`--save-directory`/`--capture` | Smokes Release `sample-run1.log`/`sample-run2.log`; `SampleArchitectureTests`; `frame`/`version` logs | `REUSED` (MonoGame nativo) + host próprio em `GAME_SPECIFIC` |
| Resolução interna, escala inteira, layout e métricas de exibição | `ENGINE_CORE` | `RenderingSettings`, `DisplayMetrics`, `PresentationLayout`, `ScalingMode`, `WindowSettings` | `new RenderingSettings { InternalWidth = 384, InternalHeight = 224 }` no host | Proporção/letterbox, HUD e escolha de resolução | `RenderingSettings` no `LoadContent`; `DisplayMetrics` no loop; `PresentationLayout` só em `SamplePresentationTests.cs:52` | `RenderingSettingsContractTests` (6); `PresentationLayoutTests` (29); `SamplePresentationTests`; smoke 768×448 | `REUSED`/`CONFIGURED` (layout de runtime não usado pela amostra) |
| Tempo de simulação, passo fixo, agendamento e pausa | `ENGINE_CORE` | `SimulationClock`, `FixedStepTimeline`, `SimulationScheduler`, `SimulationPauseController<T>` | Relógio/timeline/scheduler e domínio de pausa próprios | Quais sistemas pausam, duração do dia, acontecimentos | `SimulationClock`, `FixedStepTimeline`, `SimulationScheduler`, pausa da amostra; resumo de ticks/steps no smoke | `SimulationClockTests` (17), `SimulationSchedulerTests` (12), `EngineSimulationInfrastructureTests` (8), `SampleWorldSessionTests` | `REUSED` |
| Foco/perda de foco, release barrier, pausa modal e bloqueio de input | `ENGINE_CORE` | `GameplayInputGate`, `ActionInput<T>`, `CompositeInputSource<T>` | Ações próprias, prioridade modal, regras de consumo | Quando diálogo/menu bloqueia e qual foco conta | `GameplayInputGate`, `ActionInput`, fontes compostas; diálogo bloqueia no smoke/teste | `ActionInputTests` (8), `GameplayInputGateTests` (4), `DialogueSessionTests` (3), `SampleWorldSessionTests` | `REUSED` |
| Render 2D, câmera, zoom, culling, depth sort, luz e fade | `ENGINE_CORE` | `SpriteRenderer`, `Camera2D`, `DepthSort`, `Light2D`, `ScreenFade` | `SpriteRenderer(device, rendering, enableLighting:true)`, câmera, até 4 luzes, alvos de fade | Pixels/arte, ordem de camadas, conteúdo e composição visual | Host cria `SpriteRenderer`/câmera; sessão usa `ScreenFade`, `Light2D` (beacon) e desenha mapas/sprites; captura PNG | `Camera2DTests` (42), `ScreenFadeTests` (5), `Light2D` em `AtmosphereTests`/`SamplePresentationTests`; smokes e PNG 768×448 | `REUSED` |
| Entrada teclado/mouse, ações lógicas, pressed/held/released e roda | `ENGINE_CORE` | `KeyboardInputSource<T>`, `MouseInputSource<T>`, `CompositeInputSource<T>`, `ActionInput<T>`, `HoldInputTracker<T>`, `GameplayInputGate` | Mapa de ações e binds do jogo; `GameplayInputGate` | Significado das ações e prioridade | Teclado/mouse e composição na amostra; `HoldInputTracker` não usado pela amostra (coberto por Fishing/Engine) | `ActionInputTests` (8), `MouseInputSourceTests` (11), `SampleWorldSessionTests` (input/diálogo) | `REUSED`; `HoldInputTracker` `NOT_VERIFIED` como 2º consumidor |
| Geometria de UI, slots, seleção, foco, rolagem, texto e tooltip | `ENGINE_CORE` + `GAME_SPECIFIC` | `SlotGridLayout`, `SlotSelection`, `MenuFocus`, `ScrollWindow`, `TextEntry`, `TextWrapper`, `TooltipPlacement`; telas no jogo | Dimensões/células, seleção, telas e textos próprios | Visual, layout de cada menu, navegação e textos | `SlotGridLayout`/`SlotSelection` no baú/inventário; `DialogueSession`; HUD bitmap próprio (`PixelText`); demais widgets não usados pela amostra | `SlotGridLayoutTests` (18), `SlotSelectionTests` (8), `TextWrapperTests` (9), `TooltipPlacementLayoutTests`, `DialogueSessionTests` (3); `SampleWorldSessionTests` | `REUSED` (subconjunto); widgets não usados `NOT_VERIFIED` como 2º consumidor |
| Áudio, música, efeitos e volumes | `ENGINE_CORE` (canal) + `GAME_SPECIFIC` | `AudioChannel`; `DemoAudio`, preferências de áudio no Game | Arquivos, política de música/ambiente/efeitos e volumes | Todo o projeto sonoro e assets | Amostra **não** usa áudio | Testes de áudio/Game e `--scene-cycles` (descarte de canais); nenhum caso da amostra | `NOT_VERIFIED` (2º consumidor) / `GAME_SPECIFIC` |
| Diagnóstico, contadores, perfil, ciclos de cena e dev tools | `ENGINE_CORE` + `GAME_SPECIFIC` | `FrameDiagnostics`; `DemoPerformanceRun`, `SceneStressCheck`, `TitleDiagnostics`, `DeveloperTools` no Game | Ativar/ler contadores e imprimir resumo; ferramentas próprias | Relatórios, página de dev tools, perfis de cena | `FrameDiagnostics` no host/sessão; resumo de recursos/descarte da amostra | `FrameDiagnosticsTests` (5), `SamplePresentationTests`; `--profile` e `--scene-cycles` rc=0; `--validate-content` 0/0 | `REUSED` (métricas) / `GAME_SPECIFIC` (dev tools) |

## 2. Mundo

| Comportamento no CCChaos | Camada | API/módulo | O que o novo jogo configura | Regra própria restante | Uso real na amostra | Evidência/testes | Status |
|---|---|---|---|---|---|---|---|
| Mapas Tiled JSON, tilesets, camadas, objetos e propriedades | `ENGINE_CORE` | `TiledMapReader`, `TileMap`, `TileLayer`, `TileSet`, `MapObject` | Mapas JSON próprios, tile size (16), tileset, camadas e caminhos | Conteúdo, IDs, semântica de camadas/objetos e validação de domínio | `courtyard.json` e `terrace.json` (24×14, `DriftTiles`), carregados via `TiledMapReader` | `TiledMapTests` (49), `SampleArchitectureTests` (mapas próprios), `SampleWorldSessionTests` (2 áreas), smoke | `REUSED` |
| Coordenadas, ocupação, consultas de grade, reachability e linha de visão | `ENGINE_CORE` | `TileGridQuery`, `TileGridAnalysis`, `GridReachability`, `TileCollision`, `TileGridQuery` | Grade/tile size e consultas do mapa | Regras de alcance/interação | Amostra usa `TileCollision` e consultas de mapa na sessão; reachability/LOS não usados diretamente pela amostra | `TileCollisionTests` (11), contratos de LOS (7) e reachability (3), `TileGridQuery` em Engine.Tests | `REUSED` (colisão/grade); reachability/LOS `NOT_VERIFIED` como 2º consumidor |
| Colisão estática e obstáculos dinâmicos independentes | `ENGINE_CORE` | `ICollisionSource`, `TileCollision`, `DynamicObstacleGrid` | Fonte estática do mapa e obstáculos dinâmicos do jogo | Quem ocupa o quê e regras de passagem | Amostra usa `TileCollision` + `DynamicObstacleGrid` para ator/objetos | `TileCollisionTests` (11), `DynamicObstacleGridTests` (12), `SampleWorldSessionTests` (movimento/colisão) | `REUSED` |
| Navegação e pathfinding BFS determinísticos | `ENGINE_CORE` | `GridPathfinder`, `GridPathResult`, `GridPathFollower` | Grade, bloqueios e destino | Destinos, agendas e decisões de NPC | Amostra usa `GridPathfinder` para rota do guardião/portal; `GridPathFollower` não usa | `GridPathfinderTests` (15), `GridPathFollowerTests` (23), `SampleWorldSessionTests` | `REUSED` (BFS); `GridPathFollower` `NOT_VERIFIED` como 2º consumidor |
| Áreas, portais, destinos, spawns e transições | `ENGINE_CORE` | `WorldState`, `AreaWorldState`, `AreaGraph`, `AreaNode`, `AreaLink`, `AreaDestination` | Áreas, links direcionados (comporta/portal), spawn e condições | Condições de portal, regras de entrada/saída e apresentação | Amostra define `courtyard`/`terrace`, `AreaGraph`, portal com `ScreenFade`, spawn e transição; `Enumerate()` no save/consulta | `WorldStateTests` (13), `AreaGraph` contrato (4), contrato de enumeração (1), `SampleWorldSessionTests` (portal/transição), save | `REUSED`/`CONFIGURED` (`Enumerate` EXTEND) |
| Objetos colocados, recursos, propostas, árvores/arbustos e itens largados | `ENGINE_CORE` (estado) + `GAME_SPECIFIC` | `PlacedObjectState`, `WorldState`; domínio ecológico/recursos/cultivos/itens no Game | Schema de objetos colocados e regras de interação/coleta | Tipos, pools, regeneração, drops, cultivo e colheita | Amostra usa `PlacedObjectState` para beacon/baú e objetos por área; regras de “acender uma vez” são próprias | `WorldStateTests` (13), `SampleWorldSessionTests` (beacon), testes de forragem/recursos do Game | `REUSED` (estado); `GAME_SPECIFIC` (regras) |

## 3. Simulação e gameplay

| Comportamento no CCChaos | Camada | API/módulo | O que o novo jogo configura | Regra própria restante | Uso real na amostra | Evidência/testes | Status |
|---|---|---|---|---|---|---|---|
| Relógio, calendário, dia/estação, clima e transição diária | `ENGINE_CORE` (tempo) + `GAME_SPECIFIC` | `SimulationClock`, `SimulationScheduler`; `GameCalendar`, `GameDate`, `ValleyWeather`, `DayTransitionRunner` no Game | Relógio/pulsos e regras de calendário próprias | Estações, clima, sono, eventos e save de data | Amostra usa relógio e pulsos próprios de 1 s (`pulses`), sem calendário/clima | `SimulationClockTests`, `SampleWorldSessionTests` (pulsos/relógio); suíte de calendário/clima do Game | `REUSED` (mecanismo de tempo) / `GAME_SPECIFIC` (calendário/clima) |
| Agricultura, cultivos, qualidade, fertilizantes, aspersores, pomar e estufa | `GAME_SPECIFIC` | `Gameplay/Farming/*`, `FruitTrees/*`, `Greenhouse/*`; mecanismos de grade/tempo/containers na Engine | Nenhum módulo agrícola compartilhado | Todo o domínio agrícola, dados, arte e UI | Não usada pela amostra | Testes de agricultura/estufa/pomar no Game; `--validate-content` | `GAME_SPECIFIC` |
| Pesca: lançamento, mordida, minijogo, covos, catálogo e coleção | `GAME_SPECIFIC` | `Gameplay/Fishing/*`; input/tempo/render da Engine | Nenhum módulo de pesca compartilhado | Todo o domínio de pesca, dados e minijogo | Não usada pela amostra | `FishingTests`, `FishingCastTests`, `FishingCoverageTests`, `FishingBalanceTests`; `--validate-content` | `GAME_SPECIFIC` |
| Coleta silvestre, pools, regeneração, eventos, árvores/arbustos | `GAME_SPECIFIC` (regras) + `ENGINE_CORE` (`AreaWorldState`, RNG, tempo) | `Gameplay/Foraging/*`, `ForagingSession`; `DeterministicRandom`, `AreaWorldState` | Mapa/pools/regras próprios | Recompensas, pools, regeneração e eventos | Amostra não usa forragem; cobre cache/transação no Game | `ForagingViewCacheTests` (1), `ForagingTransactionTests` (3), 70 testes de forragem Release | `GAME_SPECIFIC` |
| Inventário, hotbar, mochilas, baús, containers e transações atômicas | `ENGINE_CORE` (mecanismo) + `GAME_SPECIFIC` (itens/UI) | `ItemContainer`, `ItemStack`, `ContainerTransaction`, `IContainerPolicy`, `SlotGridLayout`, `SlotSelection` | Capacidade, política de empilhamento, itens e UI | Catálogo, preços, mochilas, hotbar e apresentação | Amostra usa `ItemContainer`/`ContainerTransaction`/`SlotGridLayout`/`SlotSelection` no baú e inventário; `ContainerTransaction` valida/transfere | Contratos de container/transação (7+9), `SlotGridLayoutTests` (18), `SampleWorldSessionTests` (baú cheio/vazio/transferência), `SamplePersistenceTests` | `REUSED` |
| Economia, carteira, ledger, lojas, comprador, comerciante e remessas | `GAME_SPECIFIC` | `Gameplay/Economy/*`, `Commerce/*`, `Shipping/*`; mecanismos de containers/tempo na Engine | Nenhum módulo econômico compartilhado | Preços, ofertas, moeda, remessas, save e UI | Não usada pela amostra | Testes de economia/comércio/remessas no Game; `--validate-content` | `GAME_SPECIFIC` |
| NPCs, diálogo, rotinas, presença e navegação | `ENGINE_CORE` (diálogo BFS/entidades) + `GAME_SPECIFIC` (IA) | `DialogueSession`, `EntityCollection`, `GridPathfinder`; `Gameplay/Npc/*`, `NpcSchedule` | Grafo de falas, entidades e rotas próprias | Agendas, presença, condições e texto | Amostra usa `DialogueSession` com o guardião e `EntityCollection`/BFS | `DialogueSessionTests` (3), `GridPathfinderTests` (15), `SampleWorldSessionTests` (guardião), `SamplePersistenceTests` | `REUSED` (diálogo/rota) / `GAME_SPECIFIC` (rotinas) |
| Combate: vida, ataque, impacto, recuo e alvos | `ENGINE_CORE` + `GAME_SPECIFIC` | `HealthState`, `AttackTimeline`, `CombatBox`, `HitQuery`, `ImpactReceiver`, `RecoilMotion`, `TargetResolver`; arena/inimigos no Game | Regras de dano/alcance/timeline e alvos | Inimigos, arenas, armas, loot e balanceamento | Amostra não usa combate; usa `TargetResolver` para interação/alvo | `CombatCoreTests` (9), `CombatImpactTests` (7), `TargetResolverTests` (38), `SampleWorldSessionTests` (alvo) | `REUSED` (alvo) / `NOT_VERIFIED` (combate sem 2º consumidor) |
| Energia, exaustão, sono, cama e transição de dia | `GAME_SPECIFIC` | `Gameplay/Combat/PlayerEnergyState`, `EnergySaveData`, `Gameplay/BedInteraction`, `DayTransition*`, pausa da Engine | Nenhum módulo de energia/sono compartilhado | Regras de exaustão, cama, dia e save | Não usada pela amostra | Testes de transição diária/energia/cama no Game | `GAME_SPECIFIC` |
| Interações contextuais, ferramentas, uso de item e alvo | `ENGINE_CORE` (alvo/input) + `GAME_SPECIFIC` (efeitos) | `TargetResolver`, `TileTarget`, `ActionInput`, `GameplayInputGate`; `DemoScene`, `Tool*` | Ações/binds, alcance, alvo e efeito próprio | Efeitos de ferramenta/item, regras de alcance e consequências | Amostra usa `TargetResolver`, `TileTarget`, `ActionInput` e `GameplayInputGate` para baú/beacon/porta/diálogo | `TargetResolverTests` (38), `ActionInputTests` (8), `SampleWorldSessionTests` | `REUSED` (mecanismo) / `GAME_SPECIFIC` (efeitos) |

## 4. Persistência e produto

| Comportamento no CCChaos | Camada | API/módulo | O que o novo jogo configura | Regra própria restante | Uso real na amostra | Evidência/testes | Status |
|---|---|---|---|---|---|---|---|
| Schema de save, `contentRevision`, migrações e legado | `GAME_SPECIFIC` (schema) + `ENGINE_CORE` (store) | `DemoSaveData`, `SaveMigrationGuard`, `LocalProfiles`; `JsonSaveStore<T>`, `IStorageLocation` | Schema/versionamento/migração próprios; localização do arquivo | Campos, revisão de conteúdo, migrações e validação semântica | Amostra define `SampleSaveData` v1 e `SampleStorageLocation`; salva em `drift-save.json` (limite 64 KiB) | `JsonSaveStoreTests` (25), `JsonSaveStoreBoundContractTests` (2), `SamplePersistenceTests` (4), `SaveCompatibilityIntegrationTests` (Game) | `REUSED` (store) / `GAME_SPECIFIC` (schema) |
| Preferências, perfis, opções de título e áudio | `GAME_SPECIFIC` | `PlayerMenuPreferences`, `TitlePreferences`, `LocalProfiles`, `DesktopStorageLocation`; store genérico | Estrutura de preferências/perfis e UI próprios | Campos, validação e apresentação | Amostra não tem perfis/opções; tem CLI e save próprio | Testes de preferências/perfis no Game; `SamplePersistenceTests` | `GAME_SPECIFIC` / `NOT_VERIFIED` (amostra sem perfis) |
| Dados, catálogos, localização, validação de conteúdo e manifesto | `GAME_SPECIFIC` | `ContentValidator`, `ContentValidationCommand`, `ContentValidationReport`, JSONs, `Manifests/assets.json`; `TiledMapReader` na Engine | Dados/formato próprios e validação na sessão/ferramenta | Regras e IDs do jogo | Amostra carrega mapas próprios e valida objetos na sessão; não usa `ContentValidator` do Game | 10 classes/266 casos de conteúdo no Game; `--validate-content` 0/0; `SampleWorldSessionTests`/`SampleArchitectureTests` | `GAME_SPECIFIC` (validação semântica) / `REUSED` (leitor Tiled) |
| Arte, atlas, sprites, mapas, MGCB e pipeline de conteúdo | `MONOGAME_NATIVE` + `ENGINE_CORE` (render/leitor) + `GAME_SPECIFIC` (assets) | `Content.mgcb`, `ContentManager`, `.tmj`, PNGs, fontes; `TiledMapReader`, `TileMapRenderer`, `SpriteRenderer` | Conteúdo do jogo e decisão de usar MGCB/pipeline nativo ou texturas próprias | Todos os assets e sua proveniência | Amostra não usa MGCB/PNG/fonte: gera duas texturas procedurais e `PixelText`; mapas JSON copiados | `Content/` 197 arquivos no Game; `SampleArchitectureTests`; smoke/captura 768×448; `TiledMapTests` | `GAME_SPECIFIC` (assets) / `REUSED` (leitura/render) |
| Publicação DesktopGL, scripts de release, artefatos e licenças | `GAME_SPECIFIC` / `MONOGAME_NATIVE` | `scripts/publish.sh`, csproj de publicação, avisos de licença; amostra `IsPackable=false` | Publicação e licenças do novo jogo | Pipeline de release e empacotamento | Amostra só executa local via `dotnet run`/build; sem publicação remota | `scripts/publish.sh` preservado; `SampleArchitectureTests`; nenhum pacote publicado | `NOT_APPLICABLE` (à Engine) / `GAME_SPECIFIC` |

## 5. Critérios para futuro módulo de gameplay compartilhado

Um módulo `CCChaos.Gameplay.*` só deve ser extraído quando **todos** os critérios
forem atendidos, com evidência em código e testes:

1. Existirem **pelo menos dois consumidores reais** (dois jogos ou jogo + ferramenta)
   com o mesmo contrato semântico, não apenas tipos parecidos.
2. O contrato puder ser descrito sem vocabulário de CCChaos (itens, culturas, peixes,
   NPCs, cidade, fazenda, economia ou IDs do Game).
3. A política específica restante em cada jogo continuar explícita (dados, balanceamento,
   arte, UI e save).
4. O módulo referenciar apenas `CCChaos.Engine` (nunca `CCChaos.Game`) e passar nos
   testes arquiteturais de fecho/ausência de ciclo.
5. Os testes do módulo provarem contrato isolado, uso real no Game e uso real no
   segundo jogo, com falhas/limites/determinismo/descarte aplicáveis.
6. A extração reduzir duplicação comprovada ou risco relevante; se o ganho for
   hipotético, permanecer em `DEFER`.

Nenhum critério é atendido hoje por um módulo comum; por isso `F33-003` mantém zero
módulos compartilhados e a política nos jogos. Os testes `SolutionArchitectureTests`
garantem mecanicamente que qualquer `CCChaos.Gameplay.*` futuro dependa da Engine e
nunca do Game.

## 6. Rastreabilidade de testes

| Suíte | Casos | Papel na paridade |
|---|---:|---|
| `tests/CCChaos.Engine.Contracts.Tests` | 105 | Contratos públicos sem Game: `AreaGraph` (4), `AreaWorldState.Enumerate` (1), `CameraPixelAlignment` (36), `Container` (7), `ContainerTransaction` (9), `DeterministicRandom` (8), `EnginePublicApiBoundary` (3), `FrameDiagnostics` (1), `GridPathFollowerSnapshot` (2), `JsonSaveStoreBound` (2), `ParticlePool` (6), `RenderingSettings` (6), `TileCollisionLineOfSight` (7), `TileGridQueryReachability` (3), `TooltipPlacement` (10) |
| `tests/CCChaos.Engine.PortabilitySample.Tests` | 25 | `SampleWorldSessionTests` (8), `SamplePersistenceTests` (4), `SamplePresentationTests` (4), `SampleArchitectureTests` (5), `SolutionArchitectureTests` (4) |
| `tests/CCChaos.Engine.Tests` — arquivos sem Game | 501 | Unitários da Engine (mapa, câmera, layout, input, tempo, containers, UI, JSON store, forragem etc.) |
| `tests/CCChaos.Engine.Tests` — arquivos com Game | 1.452 | Regras/integração/conteúdo do Game, incluindo os 4 casos novos de forragem |
| Total | **2.083** | Debug e Release, 0 falhas/0 skips |

## 7. Lacunas e limites honestos

- `MISSING`: não há módulo compartilhado de gameplay, template de projeto nem
  validador estrutural genérico de Tiled além do `TiledMapReader`; nenhum deles é
  requisito provado para a Fase 33 (guia/amostra cobrem o caminho e a validação
  semântica permanece no jogo).
- `NOT_VERIFIED`: segundo consumidor independente de áudio, animação, cenas,
  combate, partículas, widgets não usados, `GridPathFollower`, `HoldInputTracker`,
  `TileGridQuery`/reachability/LOS, `SpriteSheet`, `UiRasterSnap`, `UiScaleTransform`;
  revisão visual/manual, áudio, HiDPI/redimensionamento, Windows e aprovação estética
  continuam pendentes do proprietário.
- Renderização GPU (`SpriteRenderer`, `TileMapRenderer`) é provada em runtime/smoke e
  captura de assinatura/dimensões, não em teste headless; não há alegação de “reuso
  percentual” nem equivalência funcional com Stardew Valley.
