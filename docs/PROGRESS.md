# Progresso

> **Nota de leitura do histórico.** Este arquivo é um registro cronológico de rodadas datadas, não uma descrição do estado atual. As seções antigas são snapshots do momento em que foram escritas: frases como “sem commit/tag/push”, “não aceita”, “aguardando revisão/aceite” e “Fases 33+ não iniciadas” descrevem aquele momento, não a situação de hoje. As Fases 28, 29, 30, 31 e 32 foram aceitas depois (tags `phase-28` a `phase-32`); os aceites, commits e correções posteriores estão nas seções seguintes, no topo deste arquivo e no Git. O estado corrente é o da seção mais recente (topo), do código/testes na HEAD e das tags reais; na data desta leitura: Fase 32 aceita em `9cbd1d9` (`phase-32`, versão `0.3.2`) e Fase 33 executada em 31/12/2026, aceita e encerrada em 01/01/2027 com tag `phase-33` (`main` e tag no `origin`), sem Fase 34 autorizada. Datas, contagens de testes e hashes citados no histórico são evidências datadas — reconfirme na HEAD antes de usá-los.

## Encerramento formal da Fase 33 (01/01/2027)

Por solicitação explícita do proprietário (“feche a fase 33, adicione a tag correspondente à fase, faça commit e push por último”), a **Fase 33 — Auditoria técnica, evolução da Engine e prova de reuso** foi **aceita e encerrada formalmente em 01/01/2027**. O escopo consolidado reúne a auditoria técnica e a amostra independente **Lumen Drift Portability Sample 1.0.0**, os dois `EXTEND` compatíveis na Engine, as remediações `F32-002`/`F33-004`, a rotina autorada do Vizinho na Fazenda (`farm.neighbor`, variante `winter:1`) e a adoção da **The Unlicense** (`LICENSE`, auditoria em `docs/phases/33/PHASE33_LICENSE_REPORT.md`). A versão permanece **0.3.2** (Fase 32 aceita) e nenhum pacote local novo foi gerado.

- **Ownership:** Engine **KEEP** + 2 `EXTEND` compatíveis (`AreaWorldState.Enumerate()` sem boxing e escrita limitada em `JsonSaveStore<T>` via `BoundedWriteStream` privado); Game **EXTEND** em remediações/consumo dos `EXTEND` e em dados/testes da rotina do Vizinho, sem código de runtime novo para a rotina; amostra independente consome somente `CCChaos.Engine` + MonoGame; nenhum módulo de gameplay compartilhado foi criado.
- **Verificação real do corte (01/01/2027):** builds Debug e Release `0 warnings/0 erros`; testes **2.086/2.086** em Debug e Release (0 falhas/0 skips; 47 novos da auditoria + 3 da rotina do Vizinho sobre 2.036); `--validate-content src/CCChaos.Game` **0 erros/0 avisos** em Debug e Release; `LICENSE` comparado ao texto oficial de https://unlicense.org/ e normalizado contra SPDX/OSI; links relativos/âncoras verificados; `git diff --check` limpo; diff integral revisado. Log da verificação executada: `/tmp/opencode/phase33-closure-20270101-082008.log`. Não houve novo smoke gráfico nesta rodada; revisão manual/visual/estética, áudio, input físico, HiDPI e Windows permanecem `NOT VERIFIED`.
- **Git e encerramento:** commit de encerramento consolidou o escopo da Fase 33 (código/testes da rotina do Vizinho, documentação, `LICENSE` e relatório de licença), preservando fora do commit o prompt não rastreado `CCChaosEngine - Fase 33.md` e a alteração apenas de modo em `src/CCChaos.Engine.PortabilitySample/Program.cs`; em seguida foram criados a tag anotada **`phase-33`** e enviados `main` e a tag ao `origin` em 01/01/2027. O hash do commit de encerramento e a confirmação do push estão registrados no Git e no relatório final da sessão. As seções seguintes permanecem snapshots datados; **a Fase 34 não está autorizada**.

## Licenciamento livre sob The Unlicense (01/01/2027)

Atividade adicional exclusivamente documental dentro do escopo da Fase 33 (ainda aguardando revisão/aceite do proprietário; Fase 34 não autorizada), sem alteração de código, gameplay, assets, saves, scripts ou pacotes e sem executar build ou testes completos.

- **Decisão e arquivos:** `LICENSE` criado com o texto oficial integral de **The Unlicense** (`SPDX-License-Identifier: Unlicense`) obtido de https://unlicense.org/ (24 linhas, 1.212 bytes, sem copyright/ano inventado). `README.md`, `THIRD_PARTY_NOTICES.md`, `CONTRIBUTING.md`, `SECURITY.md`, `docs/README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/operations/GITHUB_READINESS.md` e este arquivo foram reconciliados; o relatório completo está em [`docs/phases/33/PHASE33_LICENSE_REPORT.md`](phases/33/PHASE33_LICENSE_REPORT.md) e o adendo §11 em [`docs/phases/33/PHASE33_REPORT.md`](phases/33/PHASE33_REPORT.md).
- **Escopo e terceiros:** a Unlicense cobre somente o material original que o proprietário tem direito de licenciar — código, testes, documentação, mapas, dados, scripts, textos, arte e áudio originais, incluindo a arte provisória original registrada como `provisional` — sem exigência de atribuição ou copyleft. MonoGame (Ms-PL/porções MIT), SDL (zlib), OpenAL Soft (LGPL/BSD), NVorbis (MIT), runtime .NET 10.0.14, xUnit/Microsoft.Testing.Platform e DejaVu Sans (Bitstream Vera/Arev) permanecem sob suas próprias licenças e avisos, assim como marcas/patentes/direitos de terceiros. `DEPENDENCY-NOTICES.txt`, os textos de terceiros em `THIRD_PARTY_NOTICES.md` e os assets não foram alterados.
- **Auditoria:** 741 arquivos rastreados e 88 commits em HEAD (`moremore9x9` em 84 e `Moremore` em 4 edições web do README; sem CLA/DCO/assinaturas; dois commits de 10/11/2026 com `Co-authored-by: Copilot`, `a4723ba` e `906e341`); arte provisória assistida por agentes/scripts sob autorização registrada em `docs/ART_PRODUCTION.md`; único asset de terceiro confirmado é `DejaVuSans.ttf`. A confirmação formal de titularidade de conteúdo assistido por IA/agentes está como `BLOCKED_OWNER_CONFIRMATION`, e proveniências históricas não localizadas, revisão jurídica independente e pendências correlatas estão como `NOT VERIFIED` no relatório, que também registra inconsistências não corrigidas em `assets.json`/manifesto provisório. Status global da atividade: **PARTIAL** (texto oficial e documentação `PASS`; pacotes locais/pipeline 0.3.2 ainda não incluem `LICENSE` e não foram modificados/regenerados).
- **Verificações:** `LICENSE` comparado byte a byte com o texto de https://unlicense.org/ e normalizado contra as versões SPDX e OSI; links relativos e nomes verificados; `git diff --check` limpo; diff integral revisado; estado Git conferido antes/depois. Nenhum build, teste executável, gerador de arte, operação Git mutável, save pessoal ou pacote foi tocado; a Fase 33 permanece aguardando revisão/aceite e a Fase 34 não está autorizada.

## Rotina autorada do Vizinho na Fazenda (01/01/2027)

Dentro do escopo da Fase 33 (ainda aguardando revisão/aceite do proprietário; Fase 34 não autorizada), a agenda já implementada foi exercitada com uma rotina completa de produção para o NPC `farm.neighbor` (Vizinho comprador, comércio `farm.buyer`), percorrendo a Fazenda, atravessando portais e alternando entre `farm` e `farmhouse`.

- **Comportamento autorado:** `src/CCChaos.Game/Content/Data/schedules.json` expandiu `farm.neighbor.default` para 9 entradas: `06:00` `stay` em `farm (12,18)` `down`; `08:00` `visit` em `(38,14)` `right`; `10:00` `visit` em `(46,18)` `down`; `12:00` `travel` para `farmhouse (6,5)` `down` (portal `toFarmhouse`); `14:00` `visit` em `farmhouse (4,5)` `left`; `15:00` `travel` de volta a `farm (79,16)` `left` (portal `toFarm`); `16:00` `visit` em `(74,18)` `up`; `17:00` e `20:00` `stay` em `farm (12,18)` `down`. A variante exata `winter:1` define uma rotina de inverno com 9 entradas: `06:00` `stay` em `(12,18)`; `07:00` `visit` em `(20,18)`; `08:00` `travel` para `farmhouse (6,5)`; `11:00` `visit` em `(4,5)`; `12:30` `visit` em `(5,5)`; `14:00` `travel` para `farm (62,32)`; `16:00` `visit` em `(38,14)`; `18:30` e `20:00` `stay` em `(12,18)`. `farm.traveler`, `farm.itinerant`, as posições autoradas nos mapas e o comércio não foram alterados.
- **Reuso e ownership:** Engine **KEEP** — `GridPathfinder`, `DynamicObstacleGrid`, `SimulationClock`/`NpcScheduleRunner` e o planejador de portais existentes atenderam sem API nova; Game **EXTEND** apenas em dados autorados e cobertura de teste, sem alterar código de runtime do Game.
- **Testes e validação:** `tests/CCChaos.Engine.Tests/NpcScheduleTests.cs` ganhou 3 casos (`AuthoredFarmNeighborSelectsWinterFirstVariantAndDefaultOtherwise` e o `[Theory]` `AuthoredFarmNeighborRoutineCompletesEveryCommitmentBeforeTheNextDeparture` para `default`/`winter:1`), que selecionam a variante no catálogo de produção e simulam o dia inteiro com o relógio 600/7, colisão dinâmica de `resources.json` na Fazenda, projeção do ator entre áreas, travessia bidirecional pelos portais e verificação de área/tile/facing de cada compromisso antes da partida seguinte e ao final (`FiredCount=9`, entidade ativa). Nenhum teste fixa posições/conteúdo da agenda fora os novos casos. Verificação real: `NpcScheduleTests` 15/15; builds Debug e Release 0 warnings/0 erros; suíte completa **2.086/2.086** em Debug e em Release (0 falhas/0 skips; baseline 2.083 + 3 novos casos); `--validate-content` 0 erros/0 avisos em Debug e Release; `git diff --check` limpo.
- **Limitações e estado Git:** a simulação é headless; caminhada/travessia visual em `./play`, áudio e aprovação estética permanecem `NOT VERIFIED`. Alteração local não commitada sobre a HEAD `23fdb26` (documentação da Fase 33; código em `1ac1b66`), sem commit, tag ou push nesta rodada; versão permanece `0.3.2`, Fase 33 aguardando revisão/aceite e próximo passo permitido é essa revisão/eventual aceite, sem iniciar Fase 34.

## Consolidação documental, generalização de caminhos e roadmap Fases 31–53 (01/01/2027)

Rodada exclusivamente documental, sem alteração de código, Engine, Game, amostra, assets, script `play`, build, testes, tag ou push. Foi consolidada em commit local nesta data, posterior ao commit de código da Fase 33 (`1ac1b66`); a Fase 33 continua aguardando revisão/aceite do proprietário e a Fase 34 não está autorizada.

- **Auditoria documental:** varredura de todos os `.md` do repositório com verificação de links relativos e âncoras (0 problemas) e `git diff --check` limpo. Foram alinhados ao estado real, sem reescrever relatórios históricos datados: `docs/ART_PRODUCTION.md` (situação da Fase 33 sem produção de arte; assets provisórios atuais das Fases 28–32), `docs/ART_DIRECTION.md` (contratos e proveniência dos atlas provisórios da Fase 31: `ForagingIcons.png`, `ForagingSprites.png`, `EcologyTerrain*.png`), `docs/DECISIONS.md` (nota de leitura histórica e nota de estado posterior em D105; D001–D108), `CONTRIBUTING.md` (guia oficial na leitura recomendada; PR no remoto real `origin`/`main`), `SECURITY.md`, `THIRD_PARTY_NOTICES.md` (runtime 10.0.14 dos pacotes 0.3.2 e proveniência de arte provisória por scripts de fase) e `docs/phases/33/NEW_GAME_GUIDE.md` (nota apontando para o guia oficial vigente).
- **Generalização de caminhos e comandos atuais:** `README.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `CONTRIBUTING.md` e a seção corrente da Fase 33 neste arquivo deixaram de depender de caminhos/comandos específicos da máquina do proprietário. O README passou a usar a URL real do remoto (`https://github.com/moremore9x9/ccchaos.git`); diretórios de save/captura/logs usam `mktemp -d` ou placeholders portáteis; a preparação do SDK .NET descreve `PATH`/`DOTNET_ROOT` de forma genérica (placeholder de caminho); limitações de input/captura foram descritas como sessão gráfica Linux/real, mantendo `NOT VERIFIED`. O script `play` não foi alterado: continua detectando o SDK por `DOTNET_ROOT`, `PATH` e localizações usuais do sistema/usuário, e o uso de `./play` permanece válido. Evidências históricas datadas em `docs/phases/`, `DECISIONS.md`, `ART_PRODUCTION.md` e seções antigas preservam seus caminhos e registros originais.
- **Roadmap Fases 31–53:** o proprietário substituiu o antigo `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md` por `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_31-53.md`, que detalha o planejamento futuro. O novo arquivo recebeu nota de status (01/01/2027) e notas de situação/numeração nas Fases 31–33 e nas dependências críticas: Fases 31 e 32 aceitas (`phase-31`, `phase-32`); Fase 33 executada como auditoria técnica/Engine/amostra em `1ac1b66` (aguardando aceite); o bloco planejado de revisão de gameplay/experiência não foi executado e aguarda decisão sobre numeração/escopo; Fases 34+ não autorizadas. Referências históricas ao nome antigo do roadmap foram preservadas nos relatórios datados.
- **Observação fora do escopo (não corrigida):** `.github/workflows/ci.yml` dispara em `push` para o branch `master`, enquanto o branch real/remoto é `main`; PR e execução manual continuam disparando o workflow. Alteração de CI não integra esta rodada documental.

## Revisão integral do guia de desenvolvimento (01/01/2027)

Rodada exclusivamente documental: `docs/GAME_DEVELOPMENT_GUIDE.md` foi reescrito do zero como guia técnico oficial de desenvolvimento de jogos sobre a CCChaos Engine, substituindo as 4.286 linhas da versão anterior por **1.785 linhas** organizadas em Parte I (Fundamentos, capítulos 1–5), Parte II (A Engine por subsistema, capítulos 6–10), Parte III (Construindo um jogo, capítulos 11–16), Parte IV (Qualidade, operação e referência, capítulos 17–20) e Apêndice A (Mapa dos Documentos e do Histórico). A cronologia detalhada de fases foi removida do guia e remetida a este `PROGRESS.md`, a `docs/phases/` e a `docs/DECISIONS.md`; o capítulo 20 mantém o título e a âncora `#capítulo-20-fluxo-de-trabalho-prático-de-desenvolvimento` usados pelo `README.md`. Conteúdo alinhado ao estado real de 01/01/2027: três produtos, seis projetos, fronteira Engine/Game, APIs verificadas no código, comandos/CLI/launcher, publicação, 2.083 testes (baseline Fase 33), validação headless com seus limites, Developer Tools, regras de arte/provisório e fluxo prático. Links relativos e âncoras internas do guia e dos documentos modificados foram checados por script; `git diff --check` limpo. Nesta rodada não houve alteração de código, build, testes, commit, tag, push ou início de Fase 34; a Fase 33 continua no commit local `1ac1b66` aguardando revisão/aceite do proprietário e a versão permanece `0.3.2` (Fase 32 aceita, tag `phase-32`). Verificação manual/visual adicional não foi executada.

## Sincronização documental com a Fase 33 (01/01/2027)

Atualização exclusivamente documental, sem alteração de código, Engine, Game ou amostra e sem executar builds/testes. `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/README.md`, `docs/operations/GITHUB_READINESS.md` e `AGENTS.md` foram alinhados ao estado local real: HEAD `1ac1b66` (Fase 33 no commit local, aguardando revisão/aceite; sem tag/push), sobre a Fase 32 aceita (`9cbd1d9`, tag `phase-32`, versão 0.3.2). Foram corrigidos snapshots e frases desatualizadas de “sem commit”, baseline 2.036, contagem de decisões (`D001`–`D108`) e ausências da amostra nos produtos, na estrutura e no mapa de dependências; as evidências técnicas continuam as registradas na Fase 33 (2.083/2.083 testes, builds 0/0, `--validate-content` 0/0, smoke/`--profile`/`--scene-cycles` rc=0 e amostra em duas execuções isoladas). Nenhum código foi recompilado ou testado nesta rodada documental; a verificação limitou-se a inspeção de links/conteúdo e `git diff --check`. A Fase 33 continua aguardando revisão/aceite do proprietário; próximo passo permitido é essa revisão e eventual aceite, sem tag, push ou Fase 34 automáticos.

## Fase 33 — Auditoria da Engine, evolução compatível e amostra independente (31/12/2026)

A **Fase 33** foi executada em 31/12/2026 sobre a HEAD `8aecbef` (versão 0.3.2, Fase 32 aceita). Ela **aguarda revisão/aceite do proprietário**; nenhuma Fase 34 foi iniciada. Durante a execução, o Git permaneceu somente leitura (sem add, commit, tag, push, reset, clean ou checkout/switch); após a revisão documental, foi criado o commit local `1ac1b66` em 31/12/2026, sem tag ou push.

- **Objetivo e limites:** auditar a fronteira Engine/Game, evoluir `CCChaos.Engine` apenas onde houvesse lacuna genérica comprovada e provar reuso por uma amostra independente com identidade, mapas, regras e save próprios, sem referenciar `CCChaos.Game` direta ou transitivamente. Sem nova jogabilidade/conteúdo no Game, sem habilidades/XP/profissões, sem upgrade de SDK/MonoGame/pacotes, sem edição de arte/PNG do proprietário, sem saves pessoais e sem release público.
- **Linha de base real:** HEAD `8aecbef` limpa; SDK 10.0.403, runtime 10.0.14, MonoGame 3.8.6; builds Debug/Release 0/0; **2.036/2.036** testes em Debug e Release; `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0. Dois diagnósticos do Game já falhavam na baseline: `--profile 1800` (`Recursos ativos inconsistentes durante o perfil`, `DemoPerformanceRun.RecordUpdate:130`) e `--scene-cycles 2` (`SceneStressCheck.Observe:25`), ambos causados por `SceneResourceCounts.TextureCreated()/TextureDisposed()` sem chamadas de produção (`Cenas/texturas: 1/0`). Registrados como `F33-004` (`CONFIRMED_BUG`, depois `FIXED_PENDING_OWNER_REVIEW`, `PASS` após a remediação descrita abaixo).
- **Engine — dois EXTEND compatíveis:**
  - `src/CCChaos.Engine/World/WorldState.cs`: `AreaWorldState.Enumerate()` e `struct Enumerator` sem boxing em laços; `GetAll()` preservado. Fecha a lacuna genérica de F32-003/F33-001; medição estável registrou 40 B/chamada em `GetAll()` e 0 B/chamada em `Enumerate()`. Quatro call sites quentes do Game (`DemoScene` ×3 e `SprinklerIrrigation` ×1) passaram a usar `Enumerate()`, sem mudar regras.
  - `src/CCChaos.Engine/Persistence/JsonSaveStore.cs`: serialização passa por `BoundedWriteStream` privado e rejeita bytes além de `_maxFileBytes` **durante** a escrita, preservando envelope, status, mensagem `"Save excede o limite de tamanho."`, flush e publicação atômica. Fecha F32-004/F33-002; payload de ~2 MB foi rejeitado sem temporário residual nem substituição do slot anterior.
- **Decisão de ownership:** `KEEP` para tempo, mapas, colisão, mundo, entidades, navegação, input, alvo, diálogo, UI, câmera, render, luz/fade, containers, persistência e diagnóstico já adequados; **dois EXTEND** acima; `MOVE` nenhum; **nenhum módulo de gameplay compartilhado** foi criado (`F33-003`, `ARCHITECTURAL_DECISION`/`DOCUMENTED`) porque as regras observadas são específicas de cada jogo e o mecanismo já vive na Engine. `F32-002`/`F33-005` (LINQ/alocações no desenho de forragem) foi corrigido no Game com caches por revisão em `ForagingSession` (`ActiveForMap`, `TreesForMap`, `BushesForMap`; invalidação em `AdvanceDay`/`CollectAt`/`PlantWildSeed`/`ChopWildTree`): 2.752 B/frame em 100 frames com 6 views no Meadow → 0 B/1.000 chamadas, sem mover regra para a Engine.
- **Amostra independente `Lumen Drift Portability Sample` 1.0.0:** novo projeto `src/CCChaos.Engine.PortabilitySample/` referenciando somente `CCChaos.Engine` e MonoGame DesktopGL 3.8.6; resolução interna 384×224/janela 768×448, dois mapas Tiled JSON originais 24×14 (`Content/Maps/courtyard.json`, `terrace.json`, tileset `DriftTiles`, objetos `drift.*`), texturas procedurais sem PNG/MGCB, `SampleWorldSession` pura e host `PortabilitySampleGame : Game`. Exercita mapas/render, colisão estática/dinâmica, `WorldState`/`AreaWorldState`, `AreaGraph`/portal com `ScreenFade`, `EntityCollection`, `TargetResolver`, `GridPathfinder`, input/gate modal, `SimulationClock`/`FixedStepTimeline`/`SimulationScheduler`/`SimulationPauseController`, `DeterministicRandom`, `DialogueSession`, `ItemContainer`/`ContainerTransaction`, `Camera2D`/`DisplayMetrics` (`PresentationLayout` é exercitado só em `SamplePresentationTests`, não no runtime), `SpriteRenderer`, `Light2D`, `SlotGridLayout`/`SlotSelection`, `FrameDiagnostics` e `JsonSaveStore<SampleSaveData>` com schema v1 próprio (`drift-save.json`, envelope `{version,data}`). CLI própria `--version`, `--frames`, `--save-directory`, `--capture`; save/restore valida todo o candidato antes de trocar a sessão e mantém o invariante de pulsos.
- **Testes e fronteira:** novo `tests/CCChaos.Engine.PortabilitySample.Tests/` com 25 testes (`SampleWorldSessionTests` 8, `SamplePersistenceTests` 4, `SamplePresentationTests` 4, `SampleArchitectureTests` 5, `SolutionArchitectureTests` 4; referência somente amostra + Engine + xunit.v3 4.0.2 + MonoGame), 18 contratos Engine-only novos em `tests/CCChaos.Engine.Contracts.Tests/` (`AreaWorldStateEnumerationContractTests` ×1, `JsonSaveStoreBoundContractTests` ×2, `EnginePublicApiBoundaryTests` ×3, `ParticlePoolContractTests` ×6, `RenderingSettingsContractTests` ×6) e 4 testes de forragem em `tests/CCChaos.Engine.Tests/` (`ForagingTransactionTests` ×3, `ForagingViewCacheTests` ×1). A matriz arquitetural prova fecho de `ProjectReference` sem `CCChaos.Game`, pacotes/assemblies/`deps.json` sem o Game, ausência de `CCChaos.Game.dll` na saída, Engine sem `ProjectReference`, API pública sem termos exclusivos do CCChaos e qualquer futuro `CCChaos.Gameplay.*` dependendo da Engine e nunca do Game. `CCChaos.sln` tem 6 projetos; são **47 testes novos** sobre a baseline 2.036 (25 amostra + 18 contratos + 4 forragem). Classificação real: 105 `ENGINE_CONTRACT_TEST` em Contracts; 501 `ENGINE_UNIT_TEST` em `Engine.Tests` (33 arquivos de teste sem Game + 1 auxiliar `MapTestData.cs`); 1.452 `GAME_UNIT_TEST`/`GAME_INTEGRATION_TEST`/`CONTENT_VALIDATION_TEST` em `Engine.Tests` (108 arquivos com casos de teste + 6 auxiliares; 10 classes/266 de conteúdo); smokes/perfil/ciclos/capturas são `RUNTIME_OR_GRAPHICS_TEST` fora do xunit; nenhum teste instancia `GraphicsDevice`/`Game`.
- **Verificação real final:** builds Debug e Release da solução rc=0, **0 warnings/0 erros**; **2.083/2.083** testes em Debug e Release (0 falhas/0 skips) = 2.036 anteriores + 47 novos; `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release do Game `--frames 180` isolado rc=0 (246 updates/180 frames; `Cenas/texturas: 1/0`; descarte cenas=0/texturas=0/entidades=0; iluminação 0; encerramento normal); `--profile 1800` Release isolado rc=0 (2264 updates/1800 frames; descarte 0/0/0; recursos/iluminação finais zerados; `farmStable` draw 0 B, update 5.504 B acumulados em 100 draws); `--scene-cycles 2` rc=0 (Cenas 2/2, texturas 0, entidades 1, canais próprios 0, descarte 0/0/0, 66 updates/22 frames). Amostra Release isolada em diretório temporário: `--version` rc=0 (`Lumen Drift Portability Sample 1.0.0`); 1ª execução `--frames 330 --capture .../sample-capture.png` rc=0 com `load=Missing`, `save=Saved`, inventário `drift.pebble x1` + `drift.spark x1`, baú `drift.pebble x2`, `lit=1`, `pulses=3`, `clockTicks=34499862`, `timelineSteps=207`, descarte renderer `1/1`, texturas `2/2`, `lightingOwned=4`, entidades ativas `0`, PNG 768×448; 2ª execução no mesmo save rc=0 com `load=Loaded`, `loadedFromSave=True`, inventário `pebble x2` + `spark x1`, baú `pebble x1`, `lit=1`, `pulses=6`, `clockTicks=69333056`, `timelineSteps=416`, mesmo descarte, PNG 768×448. `F32-002` medido antes/depois (2.752 B/frame em 100 frames/6 views → 0 B/1.000 chamadas; `ForagingViewCacheTests`; 70 testes de forragem Release OK). `F32-006`: 3 runs Release controlados rc=0; primeiro intervalo 39,7/33,5/36,4 FPS e depois 59,5–59,8 estáveis — variância de aquecimento/compositor, `NOT VERIFIED` como defeito da Engine. Logs finais e de auditoria/remediação em diretórios temporários fora do repositório (não versionados).
- **Limitações e status:** `--profile`/`--scene-cycles` passaram a rc=0 após `F33-004`; capturas PNG (amostra e Game) validadas por assinatura/dimensões, sem inspeção visual/pixel; áudio, input físico/interativo, HiDPI/redimensionamento, Windows e aprovação estética permanecem `NOT VERIFIED`; a amostra é prova técnica, não jogo completo, e não exerce cenas (`IScene`/`SceneManager`), áudio, animação, combate, partículas, `HoldInputTracker`, `GridPathFollower`, `SpriteSheet`, `UiRasterSnap`, `UiScaleTransform`, `TextWrapper`/`ScrollWindow`/`TooltipPlacement` (ver matriz de paridade); `F32-005` (Minas) segue decisão futura do proprietário, sem Fase 34; nenhum `Dnnn` novo. Documentos: `docs/phases/33/` (`ENGINE_REUSE_AUDIT.md`, `ENGINE_CAPABILITY_PARITY.md`, `NEW_GAME_GUIDE.md`, `PHASE33_REPORT.md`), com gates §20.1–20.6 avaliados.
- **Próximo passo permitido:** revisão do proprietário e eventual aceite da Fase 33. Commit local `1ac1b66` criado em 31/12/2026 após revisão documental, sem tag, push ou Fase 34; os 5 documentos canônicos e os 4 documentos da fase foram atualizados para o estado final; nenhum novo `Dnnn` foi criado (extensões compatíveis sem migração/exceção arquitetural nova).

## Build de distribuição 0.3.2 (31/12/2026)

A pedido do proprietário, após o encerramento e aceite da Fase 32, a identidade de versão foi atualizada de **`0.2.9`** para **`0.3.2`** em `Directory.Build.props` (`Version`, `PackageVersion`, `AssemblyVersion`, `FileVersion`, `InformationalVersion`), no literal do painel Developer Tools (`DemoGame.DeveloperTools.cs`) e nas referências do `README.md`; o README passou a declarar que a versão 0.3.2 corresponde à Fase 32 aceita (commit `9cbd1d9`, tag `phase-32`). A build local foi regenerada com `scripts/publish.sh --version 0.3.2 --target both` (rc=0; `--validate-content` 0 erros/0 avisos em ambos os alvos; `python3 scripts/release_package.py verify` rc=0 para o `.tar.gz` e o `.zip`). Ambiente: SDK 10.0.403, runtime 10.0.14 e MonoGame 3.8.6. Artefatos em `artifacts/release/0.3.2/`: `CCChaos-0.3.2-linux-x64.tar.gz` (SHA-256 `c100151303411d185ec83e4126b9af50e5070d4b5f645f2eb53b41ec0bb9c9af`), `CCChaos-0.3.2-win-x64.zip` (SHA-256 `07d3710b137c66535afb52f0e7c2aa58f3dddf47e6131c757a527745c5336e26`), `SHA256SUMS` e as pastas publicadas linux-x64/win-x64; `release.json` registra `head: 9cbd1d9`, `dirty: true`, `version: 0.3.2`. A build anterior de 0.3.2 foi substituída; buscas em `artifacts/release`, no home e em `/tmp` não localizaram builds antigas 0.2.9/0.3.0/0.3.1. Nesta rodada o smoke gráfico não foi reexecutado; as alterações de versão/README permaneciam sem commit, tag ou push naquela rodada e foram posteriormente consolidadas no commit `8aecbef`.

## Fase 32 — encerramento formal (31/12/2026)

Por solicitação explícita do proprietário, a **Fase 32 — Revisão estrutural e técnica abrangente** foi encerrada em 31/12/2026, consolidada em commit e marcada com a tag anotada `phase-32`, com push de `main` e da tag para `origin`.

- **Escopo consolidado:** revisão contínua iniciada em 28/12/2026, com Auto Run, HUD vertical de estamina/vida e leitura no hover, colapso obrigatório sob `--dev-tools`, repetição contínua ao segurar `UseTool`, dicas sob preferência, hotbar dinâmica com Travar barra de ferramentas e HUD superior/cartão de HUD, página Ouro & cheats, borda natural da Fazenda, casa compacta 12×11, saída automática de construções, estufa separada, expansões de mochila 12/24/36, itens do inventário no chão, notificações de item recebido, janela de compra compacta e lançamento de pesca com barra de carga e fisgada por timing. O corte final inclui as alterações finais de código e testes da revisão contínua.
- **Ownership:** a entrega final não altera `src/CCChaos.Engine` (Engine **KEEP**); o Game consolidou o restante (**EXTEND**). O histórico detalhado de cada lote permanece nas seções datadas abaixo e em `docs/phases/32/PHASE32_REPORT.md`.
- **Verificação real do corte:** builds Debug e Release 0 warnings/0 erros; testes **2.036/2.036** em Debug e Release (0 falhas/0 skips); `--validate-content src/CCChaos.Game` 0 erros/0 avisos; `--phase31-capture` Release isolado rc=0 (15 PNGs, 446 updates/15 frames, descarte 0/0/0); `git diff --check` limpo. Logs em `/tmp/opencode/*.log`.
- **Limites e sucessão:** revisão manual/interativa em `./play` e aprovação estética permanecem `NOT VERIFIED`; até o encerramento da Fase 32, Fases 33+ não haviam sido iniciadas (a Fase 33 foi executada em 31/12/2026 e aceita/encerrada em 01/01/2027 com a tag `phase-33` — ver seção no topo).

## Fase 31 — correções pós-revisão: ícones da hotbar, colisão de arbustos e placas interativas (31/12/2026)

Ajustes autorizados após a revisão do proprietário sobre a revisão pós-aceite da Fase 31:

- **Hotbar (inventário minimizado):** `DemoHotbarView` passou a selecionar atlas e célula por
  `entry.IconTextureAsset` — `FishingIconAtlas`, `ForagingIconAtlas`, `BackpackIconAtlas` e
  fallback `FarmingIconAtlas` — em vez de tratar somente pesca e farming; `DemoGame` injeta
  `ForagingIconTexture` e `BackpackIconTexture`. Itens de coleta silvestre deixam de aparecer
  com o sprite de farming na hotbar; o inventário completo já usava o caminho canônico
  `FarmingAssets.GetIconTexture/GetIconCell`.
- **Colisão ecológica:** `DemoScene.SyncForagingCollision` mantém na grade dinâmica as células
  das árvores enraizadas (`Stage >= 1`) e agora também de todos os arbustos persistentes de
  `ForagingSession.BushesForMap`, via `ForagingCollisionCells` (regra pura testável); mudas
  `Stage 0` continuam livres por contrato. O `TEMP SYNC` de diagnóstico foi removido.
- **Placas:** os sete mapas ecológicos (`sign.meadow`, `sign.grove`, `sign.nursery`,
  `sign.shaded`, `sign.bramble`, `sign.beach`, `sign.amber`) e `sign.ecologyTrail` na `Farm`
  receberam `checkDialogueId` apontando para novos diálogos em `dialogue.json` que explicam o
  intuito de cada mapa/trilha; `docs/phases/31/build_ecology_map.py` passou a gerar a mesma
  propriedade e diálogo. `ContentValidator` confirma que todas as referências existem.
- **Ownership:** Engine **KEEP** (nenhum arquivo em `src/CCChaos.Engine`); Game **EXTEND**
  (`DemoHotbarView`, `DemoGame`, `DemoScene`, mapas/diálogo/gerador e testes). Sem alteração
  de save, schema ou arte.
- **Verificação real:** builds Debug e Release 0 warnings/0 erros; testes **2.034/2.034** em
  Debug e Release (0 falhas/0 skips; logs `/tmp/opencode/test-debug.log`,
  `/tmp/opencode/test-release.log`); `--validate-content src/CCChaos.Game` 0 erros/0 avisos;
  `--phase31-capture` Release isolado rc=0 (15 PNGs, 451 updates/15 frames, descarte 0/0/0;
  `/tmp/opencode/phase31-capture-fix`); `git diff --check` limpo.
- **Limitações:** revisão manual/interativa em `./play` e aprovação visual do proprietário
  permanecem `NOT VERIFIED`; capturas não exercitam input físico nem toda a navegação. As
  árvores `Stage 0` do Bosque são mudas e não bloqueiam; o grid já bloqueava as árvores
  enraizadas e a captura confirmou células sólidas.
- **Estado Git:** alterações uncommitted/untracked preservadas, sem commit, tag ou push;
  HEAD `46fd338`; Fases 33+ não iniciadas.

## Fase 31 — revisão pós-aceite: sete mapas ecológicos focados e árvores via FarmProps (31/12/2026)

Dentro do escopo autorizado de revisão da Fase 31 (fase aceita em 27/12/2026, tag
`phase-31`), o antigo mapa único `EcologyGrove` foi substituído por **sete mapas
ecológicos focados** para demonstrar cada família de funcionalidades com profundidade,
e as árvores silvestres passaram a reutilizar o sprite existente de `FarmProps.png`
em lugar do sprite gerado especificamente para a fase.

- **Objetivo e decisões:** `ecologyMeadow` (Prado Sazonal, 48×34, `clearing`) é o hub
  ligado à trilha sul da `Farm` por contato (`toEcologyMeadow` em (60,74),
  `fromEcologyMeadow` em (60,72)) e aos seis satélites por transições interativas;
  `ecologyGrove` (44×32, 12 árvores), `ecologyNursery` (40×30, plantio + 4 árvores),
  `ecologyShaded` (42×32, 6 mistpines/água), `ecologyBramble` (44×30, 6 arbustos),
  `ecologyBeach` (48×34, água/ilha) e `ecologyAmberGlade` (40×30, evento), cada um com
  `start`, `fromMeadow` e retorno `toMeadow`. `foraging.json` foi dividido em 7 mapas e
  11 pools com budgets próprios (Prado 6/24/24; Bosque 4/16/16; Viveiro 2/8/8; Sombra
  4/16/16; Sebe 3/12/12; Praia 5/20/20; Âmbar 3/12/8), spacing 2, expiração 3 e
  distância mínima 3; `settings.json`, `title-text.json`, `TitleKey`, `PlayerMenuMap`
  e `assets.json` registram os 10 mapas. `WildTreeAtlas` desenha as árvores por
  `Sprites/Objects/FarmProps` (256×128, quadro 48×64, variantes sunwillow/ironoak/
  mistpine = 0/1/2, estágios 0–4 com âncora inferior-central) e aposenta em runtime os
  frames 0–11 de `ForagingSprites.png` (PNG/manifesto intactos); frames 12–23 seguem
  para arbustos, musgo e evento.
- **Ownership:** Engine **KEEP** — nenhum arquivo em `src/CCChaos.Engine` foi alterado;
  `ForagingSession`/`ForagingCatalog` já eram multi-mapa, `TileGridQuery`, `ScreenFade`,
  `ContainerTransaction` e persistência continuaram suficientes. Game **EXTEND**: novos
  `.tmj`, `foraging.json`, `WildTreeAtlas.cs`, `FarmingAssets`/`DemoGame`/`DemoScene`,
  captura e testes; o gerador determinístico `docs/phases/31/build_ecology_map.py` foi
  reescrito para os sete mapas e o patch idempotente de `Farm.tmj`.
- **Arquivos principais:** `src/CCChaos.Game/Content/Maps/Ecology*.tmj` (sete mapas),
  `Farm.tmj`, `Gameplay/Foraging/WildTreeAtlas.cs`, `Gameplay/DemoScene.cs`,
  `Gameplay/Farming/FarmingAssets.cs`, `DemoGame.cs`,
  `Gameplay/DemoGame.Phase31Capture.cs`, `Program.cs`,
  `Content/Data/foraging.json`, `settings.json`, `title-text.json`,
  `Content/Manifests/assets.json`, `Presentation/UI/Title/TitleText.cs`,
  `Presentation/UI/PlayerMenu/PlayerMenuMap.cs`, `tests/CCChaos.Engine.Tests/Foraging*.cs`
  e testes de estrutura/mapa/transição/transição diária/estações.
- **Verificação real:** builds Debug e Release 0 warnings/0 erros; testes
  **2.032/2.032** em Debug e Release (0 falhas/0 skips; logs
  `/tmp/opencode/test-debug.log`, `/tmp/opencode/test-release.log`);
  `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
  src/CCChaos.Game` 0 erros/0 avisos; `--phase31-capture` em Debug
  (`/tmp/opencode/phase31-capture-new-debug`, 451 updates/15 frames) e Release
  (`/tmp/opencode/phase31-captures-release`, 448 updates/15 frames, descarte 0/0/0),
  ambos rc=0 e com os 15 PNGs byte-idênticos entre Debug e Release; pacote substituído
  em `docs/phases/31/captures/` e README reescrito. Nenhuma execução gráfica concorrente;
  `SIG`/logs em `/tmp/opencode`.
- **Documentação:** `docs/phases/31/ECOLOGY_GROVE_MAP.md` (agora multi-mapa),
  `captures/README.md`, `PHASE31_REPORT.md` e `PHASE31_TEST_PLAN.md` (adendas
  pós-aceite), `README.md`, `docs/README.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/ART_PRODUCTION.md`, `docs/DECISIONS.md`
  (D108), roadmap da Fase 31 e `.omo/state.md`.
- **Limitações:** revisão visual/estética e aceite continuam exclusivos do proprietário
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`); a arte não alterada permanece provisória e os
  frames antigos de árvore só foram aposentados em runtime; capturas não provam input
  físico, áudio, transições contínuas nem Windows/Android; o smoke/captura usam save
  temporário isolado e não exercitam o percurso manual completo.
- **Estado Git e próximo passo permitido:** alterações uncommitted/untracked, sem
  commit, tag ou push; HEAD permanece `46fd338`; revisão do proprietário em `./play`
  e aguardo de novo ajuste autorizado. Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: lançamento de pesca com barra de carga, bóia tremendo e fisgada no estilo Stardew Valley (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a pesca passou a
seguir o fluxo de lançamento e fisgada do Stardew Valley. Segurando `UseTool` com uma vara
selecionada, uma barra de força aparece acima da cabeça do jogador (onda triangular
completa de 2 s: 0→1 em 1 s e 1→0 em 1 s) com preenchimento vermelho→amarelo→verde e
destaque `Máx` acima de 99%; soltar lança a bóia a uma distância proporcional à força
(mínimo de 2 tiles, limitada ao alcance da vara: 3/4/5), exigindo que o tile exato de
pouso seja água. Enquanto a bóia está na água, o antigo painel preto de diagnóstico
(local/profundidade/alcance) não é mais desenhado; a linha da vara e a bóia aparecem no
mundo com balanço suave. Quando o peixe morde, a bóia treme de forma determinística por
25–75 ms equivalentes em passos de 50 ms (±2 px, limitado a -1..1) e um `!` saltitante
aparece sobre o jogador durante a janela de **0,8 s** (`maxTimeToNibble=800`, confirmado
no decompilado `FishingRod.cs`); pressionar `UseTool` dentro da janela inicia o minijogo
(ou conclui o `Quick` de lixo/alga). Se a janela expirar sem fisgada, o peixe não foge:
o contador `_fishingMissedBites` avança e uma nova espera de mordida é sorteada por
`FishingEncounterRules.RollRecurringBiteSeconds` (canal determinístico `0x56`). O painel
escuro da UI permanece apenas no minijogo; a faixa de dica continua condicionada à
preferência `ShowDiagnosticsAndHints`.

- **Evidência Stardew Valley:** Wiki `Fishing` (segurar `Use Tool` mostra o medidor e soltar
  lança; bóia balança com `!` e som; clicar em `Use Tool` inicia o minijogo; >99% mostra
  `Max`; mínimo de 2 tiles) e decompilado `StardewValley.Tools.FishingRod` (onda de carga
  `castingTimerSpeed=0.001` por ms, mínimo 2 tiles, `maxTimeToNibble=800 ms`, tremor
  aleatório de 25–75 ms com ±5 px e escala ±0,2, balanço senoidal na espera, `!` sobre o
  jogador, recaída de mordida após expirar sem fuga, popup `Max` de 800 ms no pós-soltura
  e wind-up de 350 ms com arco da bóia). A pesquisa orientou o comportamento; não foi
  copiado código ou arte proprietária.
- **Código (Game EXTEND, Engine KEEP):** `Gameplay/Fishing/FishingCastRules.cs` (novo:
  `EvaluatePower`, `IsMaxPower`, `ResolveDistanceTiles`, `BobberShakeOffset`);
  `FishingWaterResolver.cs` (`TryResolveFacingCast`, `TryResolveAimedCast`,
  `TryResolveCastDirection`, `TryResolvePowerCast`); `FishingEncounter.cs`
  (`RecurringBiteChannel`, `DeriveRecurringBiteSeed`, `RollRecurringBiteSeconds`);
  `DemoScene.cs` (`FishingPhase` agora `{Idle,Casting,Waiting,BiteWindow,Quick,Minigame}`,
  `BeginFishingCharge`, `ReleaseFishingCast`, cancelamento na espera, recorrência de
  mordida, `DrawFishing` com barra procedural 38×9 acima da cabeça, linha, bóia e `!`);
  `DemoGame.cs` (`FishingStatusText`, `DrawFishingHud` só no minijogo);
  `DemoGame.Phase30Capture.cs`/`Program.cs` (9ª captura, `09-carregamento-lancamento-960x540.png`);
  `Content/Data/fishing.json` (`biteWindowSeconds` 0,8; tesouro 1,234 s/30 s já do ajuste
  anterior); `Content/Localization/title-text.json` (`FishingCastHint`, `FishingCastMax`).
  A barra, linha, `!` e fallback são retângulos procedurais; a bóia reutiliza o ícone
  provisório `bobber` existente, sem criar ou alterar pixels.
- **Testes:** novo `tests/CCChaos.Engine.Tests/FishingCastTests.cs` (8 fatos cobrindo
  configuração 0,8 s, onda de potência, limiar de máximo, distância mínima/arredondamento/
  alcance, tremor determinístico em 50 ms, pouso exato na água, direção por clique com
  fallback e recorrência de mordida por índice/canal). Suíte total **2.031/2.031** em Debug
  e Release, 0 falhas/0 skips; builds Debug e Release 0 warnings/0 erros;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/fishing-final-smoke-QMIOEJ` rc=0
  (`193 updates, 180 frames`, descarte 0/0/0, iluminação 0); `--phase30-capture` isolado
  rc=0 (`92 updates, 9 frames`) com 9 PNGs atualizados em `docs/phases/30/captures/`;
  `git diff --check` limpo. Logs em `/tmp/opencode/fishing-final-*.log`.
- **Ownership e limites:** **Game EXTEND**; **Engine KEEP** — nenhuma alteração em
  `src/CCChaos.Engine`; `DeterministicRandom`, input/hold, relógio/update, grade e mapa
  existentes atendem às regras de pesca específicas do Game. Sem novo asset, MGCB, save,
  mapa, dado ou `Dnnn`. Simplificações conhecidas em relação ao SDV: medidor lógico 38×9
  em vez de fundo 47×12 escalado; `Máx` aparece durante a carga em vez de popup pós-soltura
  de 800 ms; não há wind-up de 350 ms nem arco de voo da bóia; tremor determinístico de
  50 ms/±2 px em vez de aleatório 25–75 ms/±5 px com escala; espera-base de mordida
  2,2–4,8 s (com multiplicadores de isca/acessório existentes) em vez de 0,6–30 s por
  nível e sem fator de primeira fisgada 0,75; sem áudio e sem XP/níveis. A inspeção visual
  manual/interativa em `./play` (input, sensação de timing, áudio e aceite estético)
  permanece `NOT VERIFIED`; as capturas 09 (barra verde com `Máx`) e 02 (bóia com `!`, sem
  painel preto) foram apenas inspecionadas como imagens estáticas. Sem commit, tag ou push;
  a Fase 32 continua aberta e Fases 33+ não foram iniciadas.

## Fase 32 — revisão contínua: modal de compra compacto, sem abas, sem estoque/limite visível e sem legenda inferior (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, o modal de compra
foi refinado para ficar mais próximo do Stardew Valley e substitui o layout de aba única
registrado na seção seguinte: a aba **Comprar** foi removida (não há mais abas), o painel
de ofertas passou a ser compacto e ancorado imediatamente acima do inventário, e a linha
inferior de detalhe (nome, estoque, limite e preço) e a legenda/ajuda contextual
(`CommerceHelp`/`CommerceSellHelp`/feedback inferior) deixaram de existir. O inventário
real continua sempre visível no rodapé central em 1–3 linhas de 12 slots (12/24/36
conforme a mochila), com a caixa de ouro à esquerda alinhada ao topo do grid, o X no
canto superior direito e a rolagem lateral quando há overflow. Como a janela não exibe
mais estoque/limite, ofertas com estoque zerado são omitidas da lista; o tooltip de
oferta mostra apenas nome e descrição de categoria, e o feedback transitório aparece no
cabeçalho à direita substituindo o status quando presente (cor de erro ou texto suave).
O estoque/limites, o restock diário, o comportamento de compra única das mochilas e o
save continuam inalterados no domínio (`commerce.json`, `CommerceService`,
`CommerceSession`); as chaves antigas de localização permanecem em `title-text.json`/
`TitleKey` sem uso na UI. As interações PC 1.6 e a guarda de 180 ms foram preservadas.

- **Geometria (`CommerceMenuLayout`, Game):** record
  `(Point Size, int EntryCount, int SelectedIndex, int ScrollOffset, int InventoryCount = 12)`;
  removidos `TabWidth`, `TabHeight`, `BuyTabIndex`, `BuyTab`, `MaximumPanelHeight`,
  `Detail` e `Feedback`. `HeaderHeight = 24`, `PanelBottomPadding = 4`;
  `PanelWidth = min(Size.X - 12, 452)`;
  `AvailableRowsHeight = max(0, InventoryPanel.Y - PanelGap - ScreenMargin - HeaderHeight - PanelBottomPadding)`;
  `VisibleRows = clamp(AvailableRowsHeight / 20, 2, 4)`;
  `RowPitch = clamp(AvailableRowsHeight / VisibleRows, 20, 34)`;
  `PanelHeight = HeaderHeight + VisibleRows * RowPitch - 1 + PanelBottomPadding`;
  `Panel` fica centralizado com base em `InventoryPanel.Y - PanelGap`; `Close = (Panel.Right - 22, Panel.Y + 4, 17, 17)`,
  `Title = (Panel.X + 8, Panel.Y + 7)`, `Status = (Panel.Right - 26, Panel.Y + 7)`,
  `RowsStart = Panel.Y + HeaderHeight`. Métricas verificadas em `InventoryCount = 12`:
  480×270 → 4 linhas, pitch 34, ícone 32, escala 1,5, altura 163, y 65; 320×200 →
  4/33/32/1,25, altura 159, y 7; 320×180 → 4/28/27/1,25, altura 139, y 7; 800×600 →
  4/34/32/1,5, altura 163, y 395. Com 36 slots: 320×180 → 3 linhas/pitch 24; 320×200 →
  4/23; 480×270 → 4/34; 800×600 → 4/34.
- **UI e dados (`DemoGame.Commerce.cs`, Game):** removidos `DrawCommerceTab`/aba e o
  bloco inferior de detalhe/legenda; `CommerceEntry` passou a
  `(string ItemId, CropQuality Quality, long UnitPrice)` e `AddBuyEntry` ignora ofertas
  com `remaining == 0`; o cabeçalho ajusta título e texto direito com
  `FitSingleLine` para não sobrepor, usando `_commerceFeedback` quando presente e o
  status do comércio caso contrário; a lista vazia usa mensagem em uma linha em
  `Panel.Y + 32`. Compra, repetição do botão direito, venda/cursor, rejeitados
  esmaecidos, tooltips de inventário e item carregado seguem as regras anteriores.
- **Arquivos e testes:** `src/CCChaos.Game/Presentation/UI/CommerceMenuLayout.cs`,
  `src/CCChaos.Game/Presentation/UI/DemoGame.Commerce.cs`,
  `tests/CCChaos.Engine.Tests/CommerceMenuLayoutTests.cs` (geometria compacta, ausência
  reflexiva de `BuyTab`/`Detail`/`Feedback`/`TabWidth`/`TabHeight`/`BuyTabIndex`,
  `OfferRowMetrics` atualizado, teoria `CompactPanelAdaptsVisibleRowsAboveExpandedInventory`
  em 320×180/320×200/480×270 com 12/24/36 slots) e
  `tests/CCChaos.Engine.Tests/BackpackUpgradeTests.cs` (removida a asserção de
  `BuyTab`). Documentação atualizada nesta passagem: `README.md`, `docs/README.md`,
  `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/phases/32/PHASE32_CHANGELOG.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_RUNTIME_VALIDATION.md` e `PHASE32_REPORT.md`.
- **Verificações executadas:** builds Debug (34,19 s) e Release (20,33 s) 0 warnings/0
  erros; suíte **2.020/2.020** em Debug (35,75 s) e Release (33,42 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/commerce-refine-smoke-KsFVCf` rc=0
  (`275 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Logs em `/tmp/opencode/commerce-refine-*.log`.
- **Ownership e limites:** **Game EXTEND** (layout, UI e testes do Game); **Engine KEEP**
  — nenhuma alteração em `src/CCChaos.Engine`; `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, geometria/input/atlas existentes bastavam. Sem novo
  asset, `Dnnn`, MGCB, save, mapa ou dado. A inspeção visual/manual do modal refinado em
  `./play` (painel compacto sem abas/legenda, encaixe acima do inventário, tooltip e
  feedback no cabeçalho) e o aceite do proprietário permanecem `NOT VERIFIED`; o smoke
  não exercita o modal. Sem commit, tag ou push; Fase 32 continua aberta e Fases 33+ não
  foram iniciadas.

## Fase 32 — revisão contínua: janela de compra no estilo do Stardew Valley, com aba única e inventário no rodapé (29/12/2026)

> **Substituída no mesmo dia:** o refino registrado na seção de topo removeu a aba única,
> o detalhe inferior e a ajuda contextual, mantendo o inventário no rodapé e a caixa de
> ouro. Consulte o modal de compra compacto para o contrato atual.

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a janela de
compra foi reorganizada para se aproximar do layout do Stardew Valley: deixou de ter
as abas **Comprar** e **Inventário** e passou a manter uma única aba **Comprar** no
painel superior de ofertas (até 4 linhas visíveis, com ícone, nome e preço unitário,
barra de rolagem lateral quando há overflow e roda do mouse movendo a seleção),
enquanto o inventário real permanece sempre visível no rodapé central em 1–3 linhas
de 12 slots (12/24/36 conforme as expansões de mochila) e a caixa de ouro fica
imediatamente à esquerda do inventário, alinhada ao topo do grid. O fechamento
ocorre pelo X superior (ou teclas de menu/cancelar), sem botão "Fechar" no rodapé.
As interações seguem o fluxo do PC 1.6: clique esquerdo em oferta compra 1 e
seleciona; `X`/`CheckAction` compra 1 da oferta selecionada; pressionar o botão
direito compra 1 e segurá-lo repete após >650 ms (reinício de 600 ms por repetição);
com o cursor vazio, clique esquerdo em slot do inventário vende a pilha inteira,
clique direito vende 1 e Shift+clique direito vende a metade arredondada para cima;
`CheckAction` sobre um slot do inventário vende 1 (ou metade com Shift); item
comprado no cursor só move/empilha e fechar devolve a pilha ou bloqueia sem perda;
itens rejeitados ficam esmaecidos; o rodapé do painel mostra ajuda contextual
(compra ou venda) e feedback.

- **Arquivos e testes:** `src/CCChaos.Game/Presentation/UI/CommerceMenuLayout.cs`
  (novo record sem `Selling`, `SellTab`, `FooterClose`, `TabAt`, `SellTabIndex`,
  `InventoryLabel`, `DetailFirst` e `DetailSecond`; painel de ofertas acima do
  `InventoryPanel`, `GoldBox` à esquerda, `InventorySlotAt` sempre ativo para
  12/24/36, `HasScrollBar` por overflow; viewports 480×270, 320×200, 320×180 e
  800×600, pitch de inventário 20–28 e linhas de oferta 2–4);
  `src/CCChaos.Game/Presentation/UI/DemoGame.Commerce.cs` (aba única Comprar,
  inventário sempre desenhado e testado no rodapé, caixa de ouro com
  `HudCardAtlas.Coin` + `_economyMenuText`, sem `SetCommerceTab`/aba vender/botão
  Fechar de rodapé, clique direito com repetição somente sobre oferta, ajuda
  contextual, tooltips); testes atualizados em
  `tests/CCChaos.Engine.Tests/CommerceMenuLayoutTests.cs` (layout e rejeições,
  `OfferRowMetrics` em 480/800/320×200/320×180, `ScrollBarExistsOnlyWhenEntriesExceedVisibleRows`,
  `InventoryIsAlwaysVisibleAndHitTestsEveryCapacity` em 12/24/36) e
  `tests/CCChaos.Engine.Tests/BackpackUpgradeTests.cs` (`CommerceViewports` com
  320×180 e verificação de `InventoryPanel` sem sobreposição com painel/X/aba/ouro).
- **Verificações executadas:** builds Debug (2,94 s) e Release (2,70 s) 0 warnings/0
  erros; suíte **2.014/2.014** em Debug e Release (0 falhas/0 skips);
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory /tmp/opencode/commerce-smoke-20261229-YcVGsA`
  rc=0 (`189 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check`
  limpo. Logs em `/tmp/opencode/commerce-*.log`.
- **Ownership e limites:** **Game EXTEND** (layout, UI e testes do Game); **Engine
  KEEP** — nenhuma alteração em `src/CCChaos.Engine`; `ItemContainer`,
  `ContainerTransaction`, `ItemCatalogContainerPolicy`, atlas/UI e input existentes
  já bastavam. Sem novo asset, sem novo `Dnnn` (D107 mantido), sem mudança de save,
  mapas ou dados. A inspeção visual/manual em `./play` (encaixe do painel e do
  inventário, caixa de ouro, ajuda contextual, repetição do botão direito e venda)
  e o aceite do proprietário permanecem `NOT VERIFIED`; o smoke não exercita o modal.
  Sem commit, tag ou push; Fase 32 continua aberta e Fases 33+ não foram iniciadas.

## Fase 32 — revisão contínua: itens no chão sem sobreposição e texto das notificações nítido (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, dois ajustes
foram feitos. Primeiro, ao jogar mais de um item para fora do inventário, apenas o
primeiro aparecia visualmente no chão: a escolha do tile de queda só consultava a
colisão estática e não considerava os itens já largados, então todos caíam no mesmo
tile e ficavam sobrepostos no mesmo ponto. `DroppedItemCollection.OccupiesTile(areaId,
tileX, tileY, tileSize)` passou a detectar itens já presentes naquele tile (por área,
com validação de entrada), e `DemoScene.TryFindDropTile` agora rejeita candidatos
sólidos **ou** ocupados por item largado; quedas sucessivas usam os próximos
deslocamentos determinísticos livres. Segundo, o nome nas caixas de notificação do
canto inferior esquerdo parecia duplicado por causa de uma sombra deslocada desenhada
como segundo texto; `DemoPickupNoticeView` passou a desenhar o nome uma única vez em
tinta escura nítida sobre o papel, removendo a constante de sombra não utilizada.

- **Arquivos e testes:** `src/CCChaos.Game/World/DroppedItemCollection.cs`
  (`OccupiesTile` por área e validação de parâmetros);
  `src/CCChaos.Game/Gameplay/DemoScene.cs` (`TryFindDropTile` considera colisão e
  ocupação por itens largados); `src/CCChaos.Game/Presentation/UI/DemoPickupNoticeView.cs`
  (nome em chamada única de `DrawText`, sem sombra duplicada). Novo teste em
  `tests/CCChaos.Engine.Tests/DroppedItemTests.cs`
  (`DropTileSelectionSkipsTilesOccupiedByExistingDroppedItems`) cobre independência
  entre áreas, primeiro tile livre, segundo tile distinto e rejeição de `tileSize`
  não positivo.
- **Verificações executadas:** builds Debug (8,41 s) e Release (10,43 s) 0 warnings/0
  erros; suíte **2.008/2.008** em Debug e Release (0 falhas/0 skips);
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory /tmp/opencode/drop-visual-smoke-20261229`
  rc=0 (`217 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check`
  limpo. Logs em `/tmp/opencode/drop-visual-*.log`.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em
  `src/CCChaos.Engine`; `SpriteRenderer`, `SpriteFont`, colisão e a coleção de itens
  largados do Game já bastavam. **Game EXTEND** — ocupação de tile, predicado de
  queda, desenho do texto e testes. Sem novo asset, sem novo `Dnnn` (D107 mantido). A
  confirmação visual/manual dos dois itens no chão e do texto nítido das notificações
  em `./play` permanece `NOT VERIFIED`; sem commit, tag ou push.

## Fase 32 — revisão contínua: notificações de item recebido no HUD (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, o feedback de
coleta deixou de mostrar o texto flutuante `+N Gosma` no mundo e passou a usar
notificações de item recebido no canto inferior esquerdo, inspiradas no
`HUDMessage`/`ForItemGained` do Stardew Valley 1.6: sprite do item, nome e quantidade
(oculta quando igual a 1 e exibida quando maior, como no original), permanência de
3,5 s, mesclagem por ID do item somando a quantidade e reiniciando o tempo na mesma
posição, entrada do ícone de aproximadamente 1,55× até 1× nos primeiros 0,5 s, fade de
0,02 por atualização ao expirar e empilhamento das mensagens mais novas junto à base,
acima da hotbar. As caixas usam somente as primitivas do renderer, a fonte do HUD e os
atlas de ícones já existentes, em papel/madeira original no mesmo estilo visual do
cartão superior, sem novo asset. O HUD de notificações fica oculto em menu, diálogo e
painel de desenvolvedor e é limpo ao iniciar/restaurar o mundo e ao descartar a sessão.
Todas as aquisições reais notificam: gosma da arena e itens largados no chão, capturas
e covos de pesca, coleta silvestre, colheita de cultivos e árvores frutíferas, corte de
árvore silvestre, recompensas de recursos, remoção de objeto colocado e de árvore
frutífera; falhas e devoluções de inventário cheio não notificam. `SceneEffects.Pickup`
mantém apenas a explosão de partículas.

- **Arquivos e testes:** `src/CCChaos.Game/Presentation/UI/PickupNoticeFeed.cs` (novo,
  `PickupNotice` e `PickupNoticeFeed` com `Add`, `Update`, `Clear`, `Count`, `Notices`,
  mesclagem, timer e fade); `src/CCChaos.Game/Presentation/UI/DemoPickupNoticeView.cs`
  (novo, desenho empilhado, ajuste/elipse do nome, ícone com escala de entrada,
  quantidade no canto do ícone e fallback de inicial);
  `src/CCChaos.Game/Presentation/UI/DemoHudLayout.cs` (geometria
  `PickupNoticeHeight=24`, `PickupNoticeGap=4`, `PickupNoticeStackStep=28`,
  `PickupNoticeIconWidth=26`, `PickupNoticeTextOffsetX=30`,
  `PickupNoticeRightPadding=6`, `PickupNoticeMinimumWidth=36`, limite superior abaixo
  do cabeçalho com diagnósticos, largura máxima antes das barras do jogador,
  `VisiblePickupNoticeCount` e `GetPickupNoticeBounds`; 4 linhas visíveis em 480×270 e
  1 em 150%); `src/CCChaos.Game/Presentation/Effects/SceneEffects.cs` (remove texto
  `pickupText`/`_pickup`; `Pickup(Vector2)` só dispara faíscas);
  `src/CCChaos.Game/Gameplay/Resources/ResourceActionExecutor.cs`
  (`ResourceActionResult.Reward` opcional apenas em sucesso); `DemoScene.cs` (callback
  `itemGained`, auxiliares `NotifyItemGained`/`NotifyForageGain` e ganchos acima);
  `DemoGame.cs` e `Presentation/UI/Title/DemoGame.Title.cs` (feed/view, atualização a
  cada frame, desenho no bloco jogável, resolução do nome, limpeza e restauração).
  Testes novos/atualizados: `tests/CCChaos.Engine.Tests/PickupNoticeTests.cs` (novo, 5
  fatos: inclusão, mesclagem, timer/fade/remoção, tempo inválido e entradas
  inválidas/limpeza), `DemoHudLayoutTests.cs` (novo fato de geometria e teoria de 16
  escalas 75–150% sem sobreposição) e `AtmosphereTests.cs` (construtor de
  `SceneEffects` e `Pickup` sem texto).
- **Verificações executadas:** builds Debug (42,40 s) e Release (11,35 s) 0 warnings/
  0 erros; suíte **2.007/2.007** em Debug e Release (0 falhas/0 skips);
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory /tmp/opencode/pickup-smoke-20261229` rc=0
  (`240 updates, 180 frames`, descarte 0/0/0, iluminação 0); `git diff --check` limpo.
  Logs em `/tmp/opencode/pickup-*.log`.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em
  `src/CCChaos.Engine`; `SpriteRenderer`, `SpriteFont`, câmera, UI modal e os atlas de
  ícones existentes já bastavam. **Game EXTEND** — feed, view, geometria, callbacks de
  aquisição e testes. Sem novo asset nem novo `Dnnn` (D107 permanece o único registro da
  Fase 32). O layout limita as linhas visíveis para não invadir cabeçalho, barras ou
  hotbar; as notificações antigas excedentes permanecem na fila. A confirmação
  visual/manual das caixas em `./play` permanece `NOT VERIFIED`; sem commit, tag ou
  push.

## Fase 32 — revisão contínua: itens do inventário jogados no chão (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, pilhas do
inventário agora podem ser largadas no chão com o gesto de Stardew Valley: clicar no
slot, arrastar para fora do painel do menu (inclusive para fora da área lógica da
janela, com ponteiro nulo) e soltar. A pilha sai do slot e aparece no primeiro tile
livre nas imediações do jogador, priorizando a direção em que ele está olhando com até
16 deslocamentos determinísticos; o item é desenhado em 8×8 (metade do tile) com sombra
e um pequeno salto de 0,30 s, ordenado por profundidade. Ferramentas, itens de slot
único e mochilas ficam protegidos e permanecem no cursor; fechar o menu ou perder o
ponteiro cancela a captura sem perder a pilha. A coleta automática preserva item,
quantidade e qualidade, respeita atraso de 0,35 s e raio de 11 px, deixa o restante no
chão quando o inventário está parcialmente cheio, avisa uma vez quando está cheio
(`FullNoticeShown`) e exige que o jogador saia do raio antes de recolher uma pilha que
tenha sido largada sob ele. O save ganhou o campo aditivo opcional `DroppedItems`
(identidade, área, item, quantidade, qualidade e posição), com validação estrutural,
rejeição de item desconhecido/protegido/acima do estoque/qualidade inválida/área ou
coordenadas fora do mapa e restauração com sequência de IDs preservada.

- **Arquivos e testes:** `src/CCChaos.Game/World/DroppedItemCollection.cs` (novo,
  `DroppedItemSaveData`, `DroppedItemsSaveData`, `DroppedItem`,
  `DroppedPickupResult` e `DroppedItemCollection` com `Add`, `Remove`, `Advance`,
  `CollectNear`, `CaptureState`, `Restore`, `ValidateSaveStructure` e
  `TryChooseDropTile`); `src/CCChaos.Game/Gameplay/DemoScene.cs` (atualização, coleta,
  escolha de tile com colisão, `SpawnDroppedItem` e desenho por profundidade);
  `src/CCChaos.Game/Gameplay/Farming/InventoryEdit.cs` (`TryTakeHeldForDrop`);
  `src/CCChaos.Game/Presentation/UI/PlayerMenu/PlayerMenuLayout.cs`
  (`IsOutsideMenu`) e `DemoGame.PlayerMenu.cs` (soltura fora do menu e proteção);
  `src/CCChaos.Game/DemoGame.cs` e `src/CCChaos.Game/Persistence/DemoSaveData.cs`
  (captura, restauração e validação do save). Testes novos/atualizados:
  `tests/CCChaos.Engine.Tests/DroppedItemTests.cs` (novo, 13 casos: áreas/IDs,
  round-trip, rejeições de restauração e estrutura, escolha de tile, atraso/raio/
  qualidade/capacidade parcial, inventário cheio e pilha largada sob o jogador),
  `PlayerMenuTests.cs` (6 casos novos: drop da pilha preserva qualidade, proteção de
  slot único, revisão obsoleta e classificação de fora do menu) e
  `DemoSaveValidationTests.cs` (`AcceptsValidDroppedItemsAndRejectsInvalidAreaOrBounds`).
- **Verificações executadas:** builds Debug (29,83 s) e Release (14,20 s) 0 warnings/
  0 erros; suíte **1.985/1.985** em Debug e Release (0 falhas/0 skips);
  `--validate-content src/CCChaos.Game` Debug 0 erros/0 avisos; smoke Release isolado
  `--frames 180 --save-directory /tmp/opencode/ccchaos-drop-smoke180-BLkp1I` rc=0
  (`189 updates, 180 frames`, descarte 0/0/0, iluminação 0, ~59 FPS ao final; o smoke
  anterior de 60 frames teve throttling inicial de 6.905 ms antes de estabilizar em
  ~58,6 FPS). Logs em `/tmp/opencode/drop-*.log`; `git diff --check` limpo.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  entrada física/ponteiro, UI modal, `SlotGridLayout`, colisão, câmera e `DepthSort`
  existentes já atendiam. **Game EXTEND** — coleção, política de drop/coleta, save, HUD
  de desenho e testes. Sem novo asset nem novo `Dnnn` (D107 permanece o único registro
  da Fase 32). A confirmação visual/manual do gesto de arrastar e soltar em `./play`
  permanece `NOT VERIFIED`; sem commit, tag ou push.

## Fase 32 — revisão contínua: bordas da estufa sem tiles de pedra (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, o mapa interno
`Greenhouse.tmj` deixou de exibir os tiles de pedra ao redor da estufa: as **154**
células de `Ground` com o contorno de terra/pedra (`gid 13`, `dirtPath`) foram
substituídas por espaço vazio (`gid 0`), e as **66** células de `Obstacles` com o anel de
pedra externo (`gid 33`, `stone`, sólido) também viraram `0`. Permanecem apenas a grama
farmável do interior (120 células, `gid 1`), o piso de madeira (46, `gid 65`) e as
paredes de madeira sólidas (46, `gid 80`), com o mesmo vão da porta em `(9..10,13)` e o
portal de contato `toFarm` em `(9..10,14)`; o contorno externo agora é o fundo escuro do
jogo, sem moldura de pedra. A colisão continua contendo o jogador pelas paredes de
madeira e pelos limites do mapa; o mapa interno, os objetos, `contentRevision`
(`phase28-1`) e o save não mudaram.

- **Arquivos e testes:** `src/CCChaos.Game/Content/Maps/Greenhouse.tmj`;
  `tests/CCChaos.Engine.Tests/GreenhouseMapTests.cs` (novo
  `GreenhouseOuterBorderHasNoStoneTilesAndLeavesEmptySpace`, contagens 120/46/154 no
  `Ground` e 46/274 no `Obstacles`, ausência de 13/33, borda vazia e moldura preservada)
  e `ContentStructureTests.cs` (colisão apenas nas paredes de madeira; `(0,0)`, `(1,14)` e
  `(10,15)` livres; vão da porta e portal livres).
- **Verificações executadas:** builds Debug e Release 0 warnings/0 erros; suíte
  **1.965/1.965** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/greenhouse-border-smoke-1798543365` rc=0 (`222 updates,
  180 frames`, descarte 0/0/0, iluminação 0). Logs em
  `/tmp/opencode/greenhouse-border-*.log`; `git diff --check` limpo.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  leitor Tiled, colisão e renderização existentes já suportam `gid 0`. **Game EXTEND** —
  mapa, testes e documentação. Sem novo `Dnnn` (D107 permanece o único registro da Fase
  32). A revisão visual/manual em `./play` permanece `NOT VERIFIED`; sem commit, tag ou
  push.

## Fase 32 — revisão contínua: estufa separada horizontalmente da casa (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a estufa externa
foi afastada horizontalmente da casa para se aproximar da disposição do mapa padrão de
Stardew Valley. Em `Farm.tmj`, a estrutura de 7×6 tiles (112×96 px) passou de
`x73..79,y6..11` (colada à casa em `x80..85,y6..11`) para `x36..42,y6..11`; a
separação entre centros ficou em 43,5 tiles (~43,5% da largura de 100 tiles), próxima
dos ~43,75% do mapa padrão, deixando um campo aberto de 37 colunas (`x43..79`) entre a
estufa e a casa. Os 42 tiles da camada `FarmGreenhouse` (`FeetY=192`) foram movidos
juntos, assim como os 41 obstáculos da estrutura; o vão da porta continua livre na linha
11, agora em `(39,11)`. `toGreenhouse` foi para `(39,11)` 16×16 (px `624,176`),
`requiresInteraction=true`, e o spawn `greenhouseDoor` para `(39,14)` (px `624,224`).
`farm.tree.37` foi deslocada de `x41..43,y7..10` para `x57..59,y7..10` (bloqueio em
`(58,10)`) para liberar a área da estufa; totais de 52 árvores, 30 rochas, 42 tiles da
estufa, 86 obstáculos, 83 camadas de profundidade e 23 objetos foram preservados. A fala
do viajante em `Farm.tmj` foi atualizada para mencionar a estufa a oeste depois do campo.
`contentRevision=phase29-2` e o save não mudaram.

- **Arquivos e testes:** `src/CCChaos.Game/Content/Maps/Farm.tmj` (camadas
  `FarmGreenhouse`, `Obstacles`, `Locations` e `FarmTree37`), `Content/Data/resources.json`
  (`farm.tree.37`), `tests/CCChaos.Engine.Tests/FarmMapTests.cs`, `ContentStructureTests.cs` e
  `TransitionInteractionTests.cs` (novas coordenadas e asserção de que o campo
  `x43..79,y6..11` entre estufa e casa permanece livre).
- **Verificações executadas:** builds Debug e Release 0 warnings/0 erros; suíte
  **1.964/1.964** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/greenhouse-sep-smoke-1798542741` rc=0 (`223 updates,
  180 frames`, descarte 0/0/0, iluminação 0). Logs em
  `/tmp/opencode/greenhouse-sep-*.log`. `git diff --check` limpo.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  leitura Tiled, colisão, profundidade e transições genéricas já atendiam. **Game
  EXTEND** — mapa, recursos, testes e documentação. Sem novo `Dnnn` (D107 permanece o
  único registro da Fase 32). A revisão visual/manual em `./play` permanece
  `NOT VERIFIED`; sem commit, tag ou push.

## Fase 32 — revisão contínua: página Ouro & cheats no Developer Tools (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, o Developer
Tools ganhou uma página **Ouro & cheats** no estilo de menus de cheat de Stardew
Valley: cinco botões de valor fixo (`Adicionar 100g`, `1.000g`, `10.000g`,
`100.000g` e `1.000.000g`) creditam ouro real no sandbox. Não há campo numérico
livre. Cada clique registra um lançamento `AdministrativeAdjustment` no ledger
existente da `Wallet` via `Wallet.TryRecord`, com chave idempotente
`developer-gold:{revisão+1}`, motivo `devtools-gold`, canal `developer-tools` e
metadata `cheat=add-gold`, sem alterar ganhos vitalícios. A carteira continua
imutável: valores não positivos, instante inválido, revisão esgotada, chave
duplicada ou teto `MaximumGold` ultrapassado são recusados sem truncar o saldo. A
ativação captura o checkpoint do painel antes de mutar (quando disponível),
atualiza o HUD econômico com `RefreshEconomyHud` e marca o sandbox como dirty;
fechar o painel mantém o ouro na sessão e nada é salvo automaticamente — somente
`Salvar sandbox`/F5 ou o save normal do sono persistem, e rewind/checkpoint/restauração
desfazem a mutação pelo estado já capturado. O painel passou a ter dez abas, com
**Ouro** entre **Fazenda** e **Jogador**; os cinco botões cabem na área visível sem
rolagem.

- **Arquivos e testes:** `Presentation/UI/DeveloperTools/DeveloperPanelState.cs`
  (`DeveloperPanelPage.Gold`); `Presentation/UI/DeveloperTools/DemoGame.DeveloperTools.cs`
  (aba, título, botões, desenho, `TryCreateDeveloperGoldGrant`, `FormatDeveloperGold`
  e ativação com checkpoint/dirty/HUD); novo
  `tests/CCChaos.Engine.Tests/DeveloperGoldCheatTests.cs` (4 fatos: lançamento
  administrativo auditável e round-trip da Wallet, sequência de créditos com chaves
  únicas, rejeições de valor/instante/teto/revisão e seleção da página no estado do
  painel).
- **Verificações executadas:** builds Debug e Release 0 warnings/0 erros; suíte
  **1.945/1.945** em Debug e Release (0 falhas/0 skips; baseline anterior 1.941);
  `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release
  isolado `--frames 180 --save-directory /tmp/opencode/devtools-gold-smoke-save-*`
  rc=0 (`222 updates, 180 frames`, descarte 0/0/0, iluminação 0). Logs em
  `/tmp/opencode/devtools-gold-*.log`; `git diff --check` limpo.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  `SimulationClock` e a validação/transação já existentes bastavam. **Game EXTEND** —
  painel, testes e documentação; a `Wallet` existente foi reutilizada sem alterar o
  schema de save ou `contentRevision`. Sem arte nova e sem novo `Dnnn` (D107 permanece
  o único registro da Fase 32). A revisão visual/manual/interativa da página em
  `./play` permanece `NOT VERIFIED`; o agente verificou testes, build, validação de
  conteúdo e smoke, sem prova visual manual. Fase 32 continua aberta, Fases 33+ não
  iniciadas, alterações não commitadas, sem commit, tag ou push.

## Fase 32 — revisão contínua: borda natural da Fazenda sem tiles de pedra (29/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a Fazenda teve
as bordas corrigidas para se aproximar do design do mapa padrão de Stardew Valley:
**407 tiles de pedra** (`gid` 33/34, terreno `stone`) que formavam uma moldura cinza nas
duas primeiras linhas (`y=0..1`) e nas três primeiras colunas (`x=0..2`) de
`Farm.tmj` foram substituídos por grama natural determinística (`gid` 1..6, mesma
fórmula `1 + (x*7 + y*11) % 6` já usada pelo gerador da Fase 25), integrando-se à grama
vizinha. Não restou nenhum tile `stone` no mapa; as 12 células de grama já preservadas
e todas as demais camadas, objetos, colisões autoradas, contagens de água, árvores,
rochas, casa, estufa, trilhas e locais foram mantidos intactos. Não houve nova arte,
novo asset, mudança de `contentRevision` (`phase29-2`) ou migração de save: a alteração
é apenas de terreno. As bordas continuam intransponíveis para fora da grade, pois
`DynamicObstacleGrid`/`TileCollision` tratam coordenadas fora do mapa como sólidas; por
dentro, a borda de grama agora é caminhável, farmável e escarificável até o limite do
mapa, coerente com a borda natural de árvores/folhagem do mapa padrão. Os geradores
históricos `scripts/generate_phase25_content.py` e `scripts/art/generate_farm_map.py`
(já desatualizados em relação ao mapa atual e o segundo bloqueado pela política de arte)
não foram executados nem editados; a edição foi feita diretamente no `.tmj`, conforme o
fluxo documentado.

- **Arquivos e testes:** `src/CCChaos.Game/Content/Maps/Farm.tmj` (somente `Ground`);
  `tests/CCChaos.Engine.Tests/FarmMapTests.cs` ganhou
  `FarmMapBorderIsNaturalGrassWithoutStoneTiles` (varre todo o mapa sem `stone`, valida
  grama farmável/escarificável/caminhável nas bordas e a colisão externa sólida) e teve a
  asserção de pedra em `(0,0)` substituída por grama;
  `tests/CCChaos.Engine.Tests/TerrainSemanticsTests.cs` atualizou a expectativa de
  `(0,0)` para grama farmável/escarificável/caminhável.
- **Verificações executadas:** build Debug e Release 0 warnings/0 erros; suíte
  **1.941/1.941** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180
  --save-directory /tmp/opencode/farm-border-smoke-save` rc=0 (`222 updates, 180
  frames`, descarte 0/0/0, iluminação 0). Logs em `/tmp/opencode/farm-border-*.log`;
  prévias visuais do mapa antes/depois em `/tmp/opencode/farm-*-after.png` (não
  rastreadas). `git diff --check` limpo.
- **Ownership e limites:** **Engine KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  `DynamicObstacleGrid`, `TileCollision` e o leitor Tiled existentes já garantiam o
  limite externo e a semântica de terreno. **Game EXTEND** — mapa e testes de conteúdo.
  Sem novo `Dnnn` (D107 permanece o único registro da Fase 32). A revisão visual/manual
  da borda no jogo pelo proprietário permanece `NOT VERIFIED`; a inspeção atual é da
  prévia renderizada e dos testes. Fase 32 continua aberta, Fases 33+ não iniciadas,
  alterações não commitadas, sem commit, tag ou push.

## Fase 32 — revisão contínua: cartão superior do HUD com arte provisória original (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a barra
superior do HUD que mostra dia/estação/ano, horário, clima e ouro foi redesenhada como
um cartão compacto original, inspirado apenas na função e legibilidade do HUD de
Stardew Valley, sem copiar, traçar ou reutilizar pixels, composição reconhecível ou
paleta do jogo ou de terceiros. As regras de calendário, estação, horário, clima,
economia e persistência não mudaram: a alteração é visual e de layout.

- **Arte provisória:** sob autorização explícita, `Content/Sprites/UI/HudCard.png`
  (128×32 RGBA, 8 colunas × 2 linhas de células 16×16) reúne 10 ícones originais:
  frames 0–4 de clima (sol, chuva, vento, trovoada e neve), 5–8 de estações
  (primavera, verão, outono e inverno) e 9 de moeda; as seis células restantes ficam
  transparentes. Usa 20 cores opacas originais (paleta do próprio CCChaos derivada da
  usada no resumo de remessa), alfa binário 0/255 e nenhum antialiasing, blur ou
  gradiente. Foi gerada por script Python/Pillow inline em
  `/tmp/opencode/build_hud_atlas.py` (fora do repositório, matrizes de pixels próprias),
  sem executar os geradores bloqueados de `scripts/art/*` nem usar
  `CCCHAOS_OWNER_ART_GENERATION`; nenhum asset autoral existente foi editado. SHA-256:
  `33fc10072fb6acf1eb342d2fc1e5d5e5d1d9c92af4d1b1aec02e5c0c3e72a55c`. Previews
  nearest-neighbor em `docs/phases/32/art/hud-card-atlas-preview-8x.png` (1024×256),
  `hud-card-preview-4x.png` (624×224) e `hud-card-scene-preview-2x.png` (960×540); a
  exceção e seus limites estão registrados em `docs/ART_PRODUCTION.md`
  (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).
- **Integração e pipeline:** novo `Presentation/UI/HudCardAtlas.cs` (contrato
  128×32/16 células, `Cell`, `WeatherFrame` e `SeasonFrame`), novo
  `Presentation/UI/DemoHudCardView.cs` (draw estático sem estado/alocação por frame; a
  moldura de madeira, o papel, os medalhões de estação/clima e o rodapé são desenhados
  em código por `DrawRectangle`, e os ícones por `DrawSprite` via `renderer.DrawSprite`),
  `Content/Content.mgcb` (`ColorKeyEnabled=False`), manifesto `assets.json` com
  `sprite.ui.hudcard` em estado `provisional` e consumidor `runtime`, e
  `ContentValidation/ContentValidator.cs` (`AssetUsage.HudCard`, validação 128×32 e
  teste negativo de dimensões em `ContentValidatorTests`). `DemoGame.PlayerMenu` carrega
  `_hudCardAtlas` em `LoadPlayerMenu` e valida 128×32. O cartão substitui os dois
  desenhos anteriores (`DrawCalendarText` e `DrawEconomyHud`, removidos) quando o menu
  e o painel de desenvolvimento estão fechados.
- **Geometria e layout:** `DemoHudLayout` passou a expor constantes do cartão
  (`HudCardMinWidth = 148`, altura total 48 = painel principal 30 + faixa de ouro 18) e
  `GetHudCardBounds(dateTextWidth, goldTextWidth, offsetY = 0)`, que mede a largura
  necessária para data/hora e para o ouro, mantém o cartão no topo direito
  (`480×270`: `(328,21,148,48)`), recua horizontalmente para não sobrepor as barras de
  vida/energia quando deslocado em escalas maiores (150% com offset 17:
  `(140,38,148,48)`) e rejeita larguras negativas ou posição fora da tela. A data
  (`_calendarDate`) continua vindo de `GameCalendar.FormatDate`, o horário
  (`_calendarTime`) de `GameCalendar.DisplayBlockText`, a estação (`_calendarSeason`) de
  `GameDate.FromDayIndex(day).SeasonIndex` e o clima de `_weather.Today`; o ouro segue
  formatado por `EconomyHudFormat` em `RefreshEconomyHud`. `calendarFormat` e
  `dateFormat` permanecem no contrato de `settings.json`, `DemoConfiguration` e
  `GameCalendar` (com testes), ainda que o cartão desenhe data e hora em posições
  separadas. `DemoHotbarPlacement.TopHudOffsetY` agora considera a altura do cartão:
  com a hotbar elevada no topo em 480×270 o deslocamento é **17 px** (era 15), e o
  cartão fica em `(328,38,148,48)`; sem hotbar elevada ou com a hotbar abaixo do cartão
  o offset é 0. Previews de desenvolvedor não alteram o cartão; ele usa o estado real.
- **Testes e verificações executadas:** novas coberturas em `HudCardAtlasTests` (3
  fatos), `DemoHudLayoutTests` (cartão padrão/dinâmico, recuo em 150% e rejeições),
  `DemoHotbarPlacementTests` (offset 17 e encaixe sem sobreposição),
  `DemoUiStateTests` (offset 17) e
  `ContentValidatorTests.HudCardAtlasDimensionsMustMatchTheContract`. Build Debug e
  Release 0 warnings/0 erros; suíte **1.940/1.940** em Debug e Release (0 falhas/0
  skips); `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos; captura
  runtime Release isolada `--phase31-capture` rc=0 com 12 PNGs (copiadas evidências
  representativas para `docs/phases/32/art/hud-card-runtime-960x540.png`,
  `hud-card-runtime-escala-960x540.png` e `hud-card-runtime-nativa-480x270.png`); smoke
  Release isolado `--frames 180 --save-directory /tmp/opencode/...` rc=0 (189 updates,
  180 frames, descarte 0/0/0, iluminação 0). Logs em `/tmp/opencode/hud-*.log`.
- **Ownership e limites:** **Engine KEEP** — `SpriteRenderer`, `SpriteFont` e a escala
  lógica existentes já atendiam, sem alteração em `src/CCChaos.Engine`; **Game
  EXTEND** para geometria, view, contrato do atlas, pipeline e testes. Sem novo `Dnnn`
  (D107 permanece o único registro da revisão contínua). A arte é provisória, não
  final; a revisão visual/manual em `./play` e a aprovação estética pertencem ao
  proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`). Fase 32 continua aberta, Fases
  33+ não foram iniciadas; alterações não commitadas, sem commit, tag ou push.

## Fase 32 — revisão contínua: casa compacta 12×11, arte provisória e revisão phase32-1 (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido explícito do proprietário, a casa padrão
da fazenda foi reduzida ao tamanho sem expansões do Stardew Valley: **12×11 tiles**
(192×176 px), com interior útil de 10×7 tiles (colunas 1–10, linhas 2–8). A cama
(`bed.farmhouse`, 16×32, vertical) foi para o canto inferior direito (tile 10,7 em px
`160,112`); a televisão/previsão (`weatherForecast`) foi para o canto superior esquerdo
(tile 2,3 em px `40,56`); mesa (5,4), cadeira (4,4), planta (1,7), janela (linha 1,
colunas 4–5) e tapete (colunas 5–8, linhas 6–8) ocupam o arranjo compacto, sem baú nem
lareira. A saída `toFarm` fica no vão da linha 9, colunas 3–4 (`48,144`, 32×16,
`requiresInteraction=false`), com `start` em `(48,96)` (tile 3,6) e `wake`/`sleep` em
`(144,128)` (tile 9,8). O mapa preserva os IDs estáveis e os quatro props autorados.

- **Arte provisória:** sob autorização explícita do proprietário e sem copiar, traçar
  ou reutilizar pixels/composição/paleta reconhecível de Stardew Valley ou terceiros,
  quatro recortes de `Content/Sprites/Objects/Props.png` foram redesenhados com script
  Python/Pillow inline fora do repositório (sem executar `scripts/art/*` bloqueados nem
  `CCCHAOS_OWNER_ART_GENERATION`): cama vertical 16×32 em `(160,0)`, mesa 32×16 em
  `(0,64)`, cadeira 16×16 em `(32,64)` e planta 16×32 em `(48,48)`. Foram 1.696 pixels
  alterados, 0 fora dessas regiões, alfa binário 0/255 e 22 cores opacas originais; os
  demais recortes do atlas foram preservados. `props.json` atualizou apenas a cama
  (`sourceX=160, sourceY=0, 16×32, footprint 16×32`). `FarmhouseTerrain.png` e
  `Atmosphere.png` (frame `ForecastBoard` da TV) não foram editados. `Props.png` passou
  de SHA-256 `a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497` para
  `e315636b5ae55376620d6128646766424b04412f3690eadf8c3d49d445e50eca`; preview
  nearest-neighbor 8× em `docs/phases/32/art/farmhouse-props-preview-8x.png`; o
  manifesto mantém `sprite.objects.props` como `provisional`; a exceção e seus limites
  estão registrados em `docs/ART_PRODUCTION.md` (`OWNER_VISUAL_REVIEW = NOT VERIFIED`).
- **Persistência e migração:** `DemoSaveData.CurrentContentRevision` passou a
  `phase32-1` (anterior `phase29-2`, `TravelerOnlyContentRevision = phase29-1`,
  `EarlierContentRevision = phase25-1`); `SaveMigrationGuard.IsPreviousRevision` aceita
  as três revisões anteriores. `MigrateLegacyContent` e `MigrateContentRevision`
  reconciliam a casa em todas as revisões aceitas, recebendo `playerSize` e um resolvedor
  de props de `DemoGame.RestoreLoadedData`: jogador e NPCs em `farmhouse` fora dos
  limites, em célula sólida ou sobre transição vão para `farmhouse.GetSpawn("start")`;
  `PlacedObjects` válidos são preservados e os inválidos (limites, colisão, transição,
  spawns, sobreposição entre objetos ou com o jogador ativo) são realocados
  deterministicamente no primeiro tile livre com o footprint real do objeto, falhando
  com `InvalidDataException` se não houver espaço. A migração de NPCs por revisão foi
  preservada (`phase25-1` adiciona `farm.traveler` e `farm.itinerant`; `phase29-1`
  adiciona apenas `farm.itinerant`; `phase29-2` não sintetiza NPCs), assim como ticks,
  inventário, recursos, relógio/calendário e cópia `.phase25-recovery`.
- **Código e testes:** `Farmhouse.tmj`, `props.json`, `Props.png`,
  `DemoSaveData.cs`, `SaveMigrationGuard.cs` e `DemoGame.cs`; testes atualizados e
  ampliados em `ContentStructureTests`, `TransitionInteractionTests`,
  `BedInteractionTests`, `NpcScheduleTests`, `DemoSaveValidationTests` (reconciliação de
  atores/objetos, falta de espaço, revisão atual sem migração) e `SaveMigrationTests`
  (legado já em `farmhouse`, revisões anteriores, validação de baús).
- **Verificações executadas:** build Debug e Release 0 warnings/0 erros; suíte
  **1.935/1.935** em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado `--frames 180` com
  save temporário em `/tmp/opencode` rc=0 (`426 updates, 180 frames`, descarte 0/0/0,
  iluminação 0). Logs em `/tmp/opencode/farmhouse-*.log`.
- **Ownership:** Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`; a
  reconciliação usa `TileCollision`, mapa e props já existentes do Game. Game
  **EXTEND** (layout, arte provisória, props, revisão/migração e testes).
- **Limites e próximo passo:** arte provisória e revisão visual/manual em `./play`
  permanecem `OWNER_VISUAL_REVIEW = NOT VERIFIED`; Fase 32 continua aberta; nenhum
  commit, tag ou push foi criado; Fases 33+ não foram iniciadas.

## Fase 32 — revisão contínua: saída automática de construções por contato (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, as saídas internas da
casa e da estufa passaram a disparar automaticamente ao pisar na região demarcada de
saída, com fade out/fade in, em vez de exigir `CheckAction`. A documentação de modding
de Stardew Valley (`Modding:Maps` e o tutorial de warps) descreve esse padrão: warps de
saída disparam ao pisar no tile com fade para preto e fade in no destino, enquanto
entradas de construções usam ações de porta acionadas por clique/interação; o warps de
entrada deve ficar afastado do de saída para evitar re-disparo. No CCChaos, as entradas
externas continuam interativas e apenas as saídas internas das construções mudaram.

- **Conteúdo:** `src/CCChaos.Game/Content/Maps/Farmhouse.tmj` (`toFarm` em
  `(15..16,20)`, 32×16, alvo `farm/houseDoor`) e
  `src/CCChaos.Game/Content/Maps/Greenhouse.tmj` (`toFarm` em `(9..10,14)`, 32×16,
  alvo `farm/greenhouseDoor`) passaram `requiresInteraction` de `true` para `false`.
  `Farm.tmj` manteve `toFarmhouse`, `toGreenhouse` e `toEcologyGrove`; `EcologyGrove.tmj`
  manteve o retorno interativo `toFarm`.
- **Gatilho:** `src/CCChaos.Game/World/TransitionInteraction.cs` ganhou
  `TriggersOnContact(transition, position, size)` (`!RequiresInteraction` e interseção
  da região); `TransitionInteraction.Find` continua resolvendo apenas transições
  `RequiresInteraction` (portanto `CheckAction` não captura mais as saídas internas).
  `src/CCChaos.Game/Gameplay/DemoScene.cs` usa o helper no teste de contato do `Update`
  e documenta no `CheckAction` que entradas externas seguem interativas.
- **Fade:** nenhuma mudança de runtime foi necessária; o contato já chama
  `RequestAreaTransition` e usa `_areaFade` (`ScreenFade` da Engine, fade out 420 ms,
  troca no preto, fade in 320 ms, bloqueio de relógio/gameplay/input e reset existentes).
- **Ownership:** Game **EXTEND** (dados dos mapas, helper de gatilho/comentários e
  testes); Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`; `ScreenFade` e o
  loop existentes já atendem. Sem novo `Dnnn` (D107 segue único registro da Fase 32),
  sem arte nova, sem commit/tag/push.
- **Testes:** `tests/CCChaos.Engine.Tests/TransitionInteractionTests.cs` reescrito
  (4 Fatos: entradas interativas x saídas por contato, casa, estufa e retorno do bosque,
  incluindo regiões, linhas vizinhas, tiles livres e rejeição de `CheckAction` nas
  saídas); `ContentStructureTests` e `GreenhouseMapTests` atualizados para as saídas
  `false`. Suíte **1.930/1.930** em Debug e Release.
- **Verificação real:** builds Debug 0/0 (27,64 s) e Release 0/0 (20,47 s); testes
  **1.930/1.930** em Debug (33,191 s) e Release (28,187 s), 0 falhas/0 skips;
  `--validate-content src/CCChaos.Game` (Release) 0 erros/0 avisos; smoke Release
  isolado `--frames 180` rc=0 (`1401 updates, 180 frames`, descarte 0/0/0, iluminação 0;
  `/tmp/opencode/exit-door-smoke.log`); logs em `/tmp/opencode/exit-door-*.log`;
  `git diff --check` limpo.
- **Limites:** a confirmação visual/interativa em `./play` (entrar por `CheckAction`,
  caminhar até o vão de saída da casa/estufa, ver o fade out/fade in e a chegada ao
  spawn externo) permanece `NOT VERIFIED` e do proprietário; a Fase 32 continua aberta e
  as Fases 33+ não foram iniciadas.

## Fase 32 — revisão contínua: hotbar dinâmica no topo e HUD superior deslocada (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, a hotbar passou a
imitar o comportamento padrão de toolbar do Stardew Valley: quando o personagem se
aproxima da borda inferior/fica atrás da barra, ela sobe para o topo da tela; a opção
**Travar barra de ferramentas** (`Lock Toolbar`, padrão desligada) no menu Opções
mantém a barra fixa na base e reduz sua opacidade quando o personagem fica atrás, como
no jogo de referência. Na entrega seguinte, também a pedido do proprietário, a hotbar
elevada passou a ocupar de fato o topo (`y = 4` em 480×270 quando **Dicas e
diagnósticos** está desligada) e o relógio/calendário e o ouro do HUD superior descem
juntos para não sobreporem a barra.

- **Colocação pura:** `src/CCChaos.Game/Presentation/UI/DemoHotbarPlacement.cs` (novo,
  Game) concentra `ShouldRaise` (com histerese `ReleaseMargin = 2`), `Opacity` para a
  barra travada (`LockedMinimumOpacity = 0.35`, progressivo conforme a penetração
  vertical) e `RaisedBounds` (mesma coluna/largura/altura da barra base; topo em
  `DemoHudLayout.EdgeMargin = 4` sem HUD superior visível, ou logo abaixo do cabeçalho
  em `y = 76`/`105` em 480×270 com dicas/diagnósticos). `TopHudOffsetY` devolve 0 na
  base ou quando a hotbar não ocupa o topo e 15 em 480×270 na hotbar elevada sem
  cabeçalho, valor aplicado ao calendário/relógio e ao ouro (base do HUD em `y = 23`).
- **Estado e entrada:** `DemoUiState` passou a manter `HotbarBounds`/`HotbarLayout`
  dinâmicos (`IsHotbarRaised`, `HotbarOpacity`, `TopHudOffsetY`,
  `UpdateHotbarPlacement`), com cache do layout elevado e reset em `ApplyLayout`;
  hover, seleção e clique usam a geometria atual. `DemoGame.Update` calcula os bounds
  lógicos do personagem a partir da câmera/`PlayerSize` (`16×16` exposto por
  `DemoScene`) e atualiza a colocação antes do hover; `DemoUiPointer.IsConsumedByUi`
  aceita `hotbarBounds` atual; `DemoGame.DrawFishingHud` evita sobrepor a barra
  elevada; `DemoHudLayout.GetPlayerGoldBounds` aceita deslocamento vertical opcional.
- **Desenho e opção:** `DemoHotbarView` aplica `HotbarOpacity` sem alocação a todas as
  cores/ícones; `DemoGame.DrawCalendarText` desloca relógio, clima, fundo e ícone por
  `TopHudOffsetY`; `DrawEconomyHud` desloca o ouro pelo mesmo valor.
  `PlayerMenuPreferences.LockToolbar { get; init; }` tem default `false` fora do
  construtor posicional para preservar `title-options.json` legado;
  `TitleKey.MenuLockToolbar` (`Travar barra de ferramentas` / `Lock Toolbar`) entrou
  nas Opções após `MenuAutoRun`, com toggle, cache/refresh e persistência existentes.
- **Ownership:** Game **EXTEND**; Engine **KEEP** — nenhuma alteração em
  `src/CCChaos.Engine` (`SlotGridLayout`, `UiScaleTransform`, `Camera2D` existentes
  bastam). Sem novo `Dnnn` (extensão local do Game; D107 segue único registro da Fase
  32), sem arte/textura nova, sem commit/tag/push.
- **Testes:** `DemoHotbarPlacementTests` (novo; 5 fatos + `Theory` de 4 casos cobrindo
  subida/histerese, lock, bounds no topo/cabeçalho, `TopHudOffsetY`, encaixe sem
  sobreposição em 75–150% e fade), casos novos em `DemoUiStateTests` (hotbar elevada
  seleciona/volta à base e lock fixa/esmaece), `DemoUiPointerTests` (consumo elevado e
  liberação da base), `PlayerMenuTests` (legado default false e round-trip true) e
  asserções pt/en em `TitleIntegrationTests`. Suíte **1.930/1.930** em Debug e Release.
- **Verificação real:** builds Debug e Release 0 warnings/0 erros; testes **1.930/1.930**
  em Debug (39,01 s) e Release (28,83 s), 0 falhas/0 skips; `--validate-content
  src/CCChaos.Game` (Release) 0 erros/0 avisos; smokes Release isolados `--frames 180`
  rc=0 (`337` e `230` updates, 180 frames, descarte 0/0/0; logs
  `/tmp/opencode/smoke-32-11.log` e `/tmp/opencode/smoke-32-11b.log`);
  `git diff --check` limpo.
- **Limites:** a confirmação visual/manual em `./play` (subida ao chegar à base do
  mapa, opção nas Opções, fade com a barra travada, topo real e deslocamento de
  relógio/ouro) permanece `NOT VERIFIED` e exclusiva do proprietário; a Fase 32 segue
  aberta e as Fases 33+ não foram iniciadas.

## Fase 32 — revisão contínua: janela de dicas só sob preferência (28/12/2026)

Dentro da Fase 32 contínua, a pedido do proprietário, a faixa preta de dicas do topo
deixou de aparecer durante uso de ferramenta, coleta, pesca, combate ou avisos de
liberação quando a preferência **Dicas e diagnósticos** está desligada. Ela volta a
renderizar somente quando essa preferência é ativada e não há diálogo, menu, prompt de
sono ou painel de desenvolvedor aberto.

- **Causa:** o desenho em `DemoGame.Draw` ainda forçava a faixa quando havia
  `DemoScene.EssentialFeedback` (mensagens temporárias de ferramentas/recursos/pesca) ou
  aviso de combate, apesar de `ShowDiagnosticsAndHints` permanecer desligado por padrão.
- **Implementação:** `DemoUiState.ShouldShowHintStrip(developerPanelOpen)` centraliza a
  regra (`ShowDiagnosticsAndHints` ligado, sem menu/prompt de sono/painel) e
  `DemoGame.Draw` a usa como única condição da faixa; `DemoScene.EssentialFeedback` e o
  temporizador `_feedbackRemaining` foram removidos, mantendo `_farmingStatusText` para
  o texto de status quando a faixa estiver visível. O consumo de ponteiro pela faixa já
  seguia `headerVisible`/preferência. Game **EXTEND**, Engine **KEEP** (nenhuma
  alteração em `src/CCChaos.Engine`).
- **Testes:** `DemoUiStateTests.HintStripIsVisibleOnlyWhenDiagnosticsAndHintsAreEnabledWithoutModals`
  cobre preferência desligada, ligada, menu, prompt de sono e painel de desenvolvedor.
- **Verificação real:** builds Debug 0/0 (13,37 s) e Release 0/0 (15,66 s); testes
  **1.917/1.917** em Debug (34 s 936 ms) e Release (28 s 250 ms), 0 falhas/0 skips;
  `--validate-content` 0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0
  (`200 updates, 180 frames`, descarte 0/0/0, iluminação 0, save temporário ausente);
  logs `/tmp/opencode/hint-*.log`; `git diff --check` limpo.
- **Limites:** a ausência visual da faixa em `./play` não foi observada por captura ou
  interação física nesta entrega; validação visual/manual permanece `NOT VERIFIED` com
  o proprietário. Sem novo `Dnnn` (correção local do Game; D107 segue único registro da
  Fase 32), sem commit/tag/push; Fase 32 aberta e Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: repetição contínua ao segurar UseTool (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, segurar o uso da
ferramenta passou a repetir golpes em alvos danificáveis, como no uso contínuo do
machado sobre uma árvore no Stardew Valley. A regra vale para `UseTool` por clique
esquerdo segurado ou `C` segurado: após um impacto repetível, o próximo golpe só começa
quando a timeline termina, se o botão continuar pressionado e o alvo permanecer
danificável.

- **Implementação:** `src/CCChaos.Game/Gameplay/Tools/ToolUseHold.cs` (novo helper puro,
  Game **EXTEND**) lembra item e origem, marca repetição apenas para impacto repetível
  e avalia disponibilidade do alvo; mouse exige ponteiro não consumido, layout atual e
  alvo de cursor, teclado usa o alvo direcional. `DemoScene` arma o helper no início do
  golpe, marca repetível somente árvore silvestre danificada (`ForagingSession`
  `Damaged`) e recurso com `Blocks` após sucesso (`ResourceActionExecutor`), inicia o
  próximo golpe somente após a conclusão da timeline e reseta em cancelamento/saída;
  `Observe` desarma ao soltar ou trocar o item. Impacto concluído/removido, falha,
  muda, semente, rega, sprinkler e árvore frutífera não repetem; clique/tecla isolado
  continua um único golpe, sem fila ou mutação dupla no mesmo update. Engine **KEEP**
  (`AttackTimeline`, `ActionInput`, `MouseInputSource` e barreira existentes).
- **Testes:** `tests/CCChaos.Engine.Tests/ToolUseHoldTests.cs` (novo, 5 fatos puros,
  incluindo integração com `ToolActionState` e cadência de 475 ms).
- **Verificação real:** builds Debug e Release 0 warnings/0 erros (Debug 16,87 s;
  Release 18,19 s); testes **1.916/1.916** em Debug (30 s 046 ms) e Release
  (30 s 331 ms), 0 falhas/0 skips; `--validate-content src/CCChaos.Game` (Release)
  0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0 (`214 updates, 180
  frames`, descarte 0/0/0, iluminação 0, save temporário ausente); logs
  `/tmp/opencode/hold-*.log`.
- **Ownership/decisões:** Game **EXTEND** (`ToolUseHold`, `DemoScene`); Engine **KEEP**
  — nenhuma alteração em `src/CCChaos.Engine`; sem novo `Dnnn` (extensão local de
  comportamento sobre input/timeline existentes; `docs/DECISIONS.md` mantém D107).
- **Limites/pendências:** o clique/tecla segurados em árvore/recurso não foram dirigidos
  interativamente; revisão manual do proprietário permanece `NOT VERIFIED`. Sem
  commit/tag/push; Fase 32 continua aberta e Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: consolidação documental (28/12/2026)

Passagem exclusivamente documental para concluir os ponteiros da Fase 32 após as cinco
entregas (auditoria/linha de base, Auto Run, HUD vertical, leitura no hover e colapso
obrigatório sob `--dev-tools`):

- **Atualizado:** `README.md` (item 6e do roteiro manual, link do relatório da Fase 32
  e `D001`–`D107`), `docs/README.md`, `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`,
  `docs/ARCHITECTURE.md` (snapshot 28/12/2026 com 1.911/1.911 e seções finais de
  HUD/hover e colapso), `docs/GAME_DEVELOPMENT_GUIDE.md` (metadados e seção final),
  `docs/phases/32/PHASE32_BASELINE_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`
  (seção do HUD vertical), `PHASE32_REPORT.md` e `PHASE32_CHANGELOG.md`;
  `.omo/state.md` (ignorado pelo Git).
- **Ownership:** todas as entregas da fase foram **Game EXTEND** com **Engine KEEP**;
  nenhuma alteração em `src/CCChaos.Engine`. `docs/DECISIONS.md` mantém D107 (Auto Run)
  sem novo `Dnnn` para HUD vertical, hover ou colapso, por serem extensões/correções
  locais do Game sem novo contrato arquitetural, migração ou exceção.
- **Sem alteração de código/testes:** nenhum rebuild ou nova regressão foi executado
  nesta passagem documental; permanecem como última evidência builds Debug/Release 0/0,
  **1.911/1.911** testes em Debug e Release, `--validate-content` 0/0 e smoke Release
  isolado rc=0 (`/tmp/opencode/collapse-*.log`). Verificação desta passagem: revisão de
  links e `git diff --check`.
- **Pendências/limites:** revisão visual/manual do proprietário de Auto Run, HUD
  vertical, leitura no hover e colapso interativo em `./play` permanece `NOT VERIFIED`;
  Fase 32 continua aberta, sem aceite, commit, tag, push ou início das Fases 33+.

## Fase 32 — revisão contínua: colapso de energia e transição garantida (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, o colapso por energia
deixou de ficar preso ao fade de ida e volta e passou a concluir o dia, despertar às
06:00 do dia seguinte e exibir a remessa noturna quando houver itens enviados, como no
Stardew Valley (colapso em energia ≤ -15 ou às 26:00, despertar no dia seguinte e
resumo noturno de remessas).

- **Causa raiz:** `DemoGame.TryStartDayTransition` tratava o snapshot de `--dev-tools`
  como pré-requisito de qualquer transição. Ao colapsar em `CurrentEnergy <= -15`,
  `EnergySaveData.Capture` rejeitava corretamente o estado (validação estrita mantida),
  o snapshot falhava e `UpdateDayTransitionFade` reabria o fade e rearmava o retry de
  1 s indefinidamente, produzindo a tela piscando sem avançar o dia.
- **Correção (`DeveloperTransitionSnapshotAttempt`):** `CaptureDeveloperTransitionSnapshot`
  devolve o snapshot ou a falha para o chamador decidir. O snapshot segue obrigatório
  no sono voluntário e no avanço explícito do painel (falha mantém bloqueio e
  notificação), mas é opcional no colapso obrigatório (energia ou 26:00) e no avanço
  forçado do relógio. Quando a captura falha no colapso, a única transação canônica do
  `DayTransitionRunner` conclui e o status do painel registra
  `Transição canônica concluída; rewind indisponível: ...`, com `_developerDirty=false`,
  `_developerOverrideUnsimulated=false` e checkpoint de clima limpo; save e rewind
  explícito continuam estritos.
- **Fluxo e remessa:** o candidato do runner calcula a energia de despertar, limpa a
  exaustão, vende a caixa de remessa uma vez, credita o pagamento e anexa o
  `ShippingSummary` pendente; `DemoGame` publica o resumo e a apresentação noturna
  bloqueia o gameplay até a dispensa. Falhas reais de validação/escrita preservam o
  retry do colapso; a falha de snapshot não aciona mais fade repetido.
- **Ownership:** Game **EXTEND** (`DemoGame`, `DemoGame.DeveloperTools`,
  `DeveloperPanelState`); Engine **KEEP** — nenhuma alteração em `src/CCChaos.Engine`;
  o runner transacional e o relógio existentes já atendiam.
- **Testes e verificação:** 2 fatos novos em `DeveloperPanelStateTests` (snapshot
  desabilitado/falho/obrigatório x voluntário, snapshot válido e propagação de erro
  inesperado) e `Theory` com 2 casos em `DayTransitionTransactionTests` (colapso em
  `-15` e `-16.5` antes de 26:00 com energia de despertar > 0, exaustão limpa, remessa
  vendida, ouro creditado e `ShippingSummary` pendente); builds Debug/Release 0/0;
  **1.911/1.911** testes em Debug e Release; `--validate-content` 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`229 updates, 180 frames`, descarte 0/0/0,
  iluminação 0, save temporário ausente; primeiro intervalo com 5.945,28 ms antes de
  ~59,5–60,1 FPS, coerente com F32-006); logs em `/tmp/opencode/collapse-*.log`;
  `git diff --check` limpo.
- **Limites:** o colapso em si (energia ≤ -15 e 26:00) não foi dirigido
  interativamente nesta entrega; a prova é de helpers/runner/validação e o proprietário
  deve confirmar em execução com `./play` que o fade ocorre uma vez, o dia avança e o
  resumo aparece e pode ser dispensado. Revisões visuais anteriores do HUD/hover/Auto
  Run permanecem `NOT VERIFIED`; sem commit/tag/push; Fase 32 aberta e Fases 33+ não
  iniciadas.

## Fase 32 — revisão contínua: leitura ao pairar sobre estamina e vida (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, passar o ponteiro sobre
a barra de estamina ou de vida passou a exibir a quantidade restante no formato
`atual/máximo`, como no HUD do Stardew Valley. A entrega preserva a aparência e a
geometria das barras verticais aprovadas anteriormente.

- **Hit testing (`DemoHudLayout`):** `PlayerMeterHover` (`None`/`Energy`/`Health`) e
  `HitTestPlayerMeters(pointer, healthVisible)` usam exatamente os retângulos visíveis
  das barras; a vida só responde quando está exibida e o vão de 2 px entre as barras não
  ativa leitura. `GetPlayerMeterTooltipBounds(hover, healthVisible, size)` posiciona o
  texto à esquerda de todas as barras visíveis, 4 px distante e 10 px abaixo do topo da
  barra apontada, limitado à margem lógica de 4 px; não cobre barras nem hotbar em
  320×180, 480×270 ou 720×405.
- **Apresentação (`DemoPlayerMeterTooltipView`, `DemoGame`):** texto sem caixa, em
  fonte `Diagnostics` com sombra de 1 px; energia em tom marfim claro e vida em salmão,
  valores em cultura invariante. Energia usa `MathF.Round` no máximo e trunca o atual
  em ≥ 0 (ex.: `-2.4` → `0/270`); vida limita atual a `0..máximo`. O desenho só ocorre
  no mesmo bloco de gameplay normal das barras: diálogo, menu, prompt de sono e painel
  de desenvolvedor ocultam barras e leitura; sem ponteiro lógico ou em escala/layout
  não atual, nada é exibido. A leitura não cria recursos, não participa do hit testing e
  não consome cliques; o tooltip de item mantém sua colocação e reserva.
- **Ownership:** Game **EXTEND** (`DemoHudLayout`, `DemoPlayerMeterTooltipView`,
  `DemoGame`); Engine **KEEP** — `SpriteRenderer.DrawText`/`DrawRectangle` e a geometria
  de tooltip existentes já bastavam; nenhuma alteração em `src/CCChaos.Engine`.
- **Testes e verificação:** 3 fatos novos em `DemoHudLayoutTests` (hit test, posição e
  escala 150%) e 3 em `DemoPlayerMeterTooltipTests` (formatação de energia/vida e
  limites); builds Debug/Release 0 warnings/0 erros; **1.907/1.907** testes em Debug e
  Release; `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release
  isolado `--frames 180` rc=0 (`192 updates, 180 frames`, descarte 0/0/0, iluminação 0,
  save temporário não criado); logs em `/tmp/opencode/hover-*.log`; `git diff --check`
  limpo.
- **Limites:** a confirmação visual/manual do hover durante o jogo (incluindo vida
  visível em combate, baixa energia e escalas 75–150%) permanece `NOT VERIFIED` e
  pertence ao proprietário; sem alteração de arte, sem commit/tag/push; Fase 32 aberta
  e Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: HUD vertical de estamina e vida (28/12/2026)

Dentro da Fase 32 contínua e aberta, a pedido do proprietário, a estamina deixou de ser
uma barra horizontal com texto e passou a seguir o HUD de Stardew Valley: barra vertical
no canto inferior direito. A vida foi alinhada ao mesmo conjunto, à esquerda da estamina.

- **Geometria (`DemoHudLayout`):** `PlayerMeterWidth=12`, `PlayerMeterGap=2`,
  `PlayerEnergyMeterHeight=72` e `PlayerHealthMeterHeight=54`. Em 480×270 a energia ocupa
  `(464,194,12,72)` e a vida `(450,212,12,54)`, com bases no fundo da hotbar (`266`) e
  margem direita 4. Quando o conjunto colidiria com a hotbar (ex.: 150%, 320×180), ambas
  sobem para acima dela: energia `(304,70,12,72)` e vida `(290,88,12,54)`. `InternalFits`
  valida contenção, hotbar, barra de dicas e separação entre as barras.
- **Aparência (`DemoGame`):** `DrawPlayerMeter` desenha pixels lógicos originais em
  código via `SpriteRenderer.DrawRectangle`, sem PNG/MGCB/manifesto/validador e sem copiar
  sprites, pixels ou paleta do Stardew Valley. Moldura âmbar em bisel, contorno escuro,
  placa superior com `E` amarelo ou `H` salmão em glifo 3×5, interior marfim e
  preenchimento de baixo para cima com realce/sombra. Energia mantém verde, amarelo abaixo
  de 20 e vermelho abaixo de 15 (`PlayerEnergyState`); vida mantém verde/amarelo/vermelho
  (>50/>25/≤25), flash de dano e acento azul de guarda. Os rótulos numéricos e os campos
  de texto em cache foram removidos. Diálogo, menu, prompt de sono e painel de
  desenvolvedor ocultam ambas as barras; não há mais reposicionamento horizontal da vida
  para a barra de dicas.
- **Ownership:** Game **EXTEND** (`DemoHudLayout`, `DemoGame`); Engine **KEEP** — o
  contrato `SpriteRenderer.DrawRectangle`/UI já atendia, sem alteração em
  `src/CCChaos.Engine`.
- **Testes e verificação:** builds Debug/Release 0 warnings/0 erros; **1.901/1.901**
  testes em Debug e Release; `--validate-content src/CCChaos.Game` 0 erros/0 avisos;
  smoke Release isolado `--frames 180` rc=0 (`243 updates, 180 frames`, descarte
  0/0/0, iluminação 0, diretório de save novo permaneceu ausente); captura Phase 31
  isolada em `/tmp/opencode/stamina-capture` rc=0 (12 PNGs), com inspeção do quadro
  nativo 480×270 confirmando a barra de energia em 270/270 no canto inferior direito.
  Logs em `/tmp/opencode/stamina-*.log`; `git diff --check` limpo.
- **Limites:** revisão estética/manual do proprietário e observação dos estados de
  energia baixa/crítica, dano/guarda e escalas 75–150% em execução interativa permanecem
  `NOT VERIFIED`; os pixels lógicos são apresentação provisória original até aprovação
  do proprietário. Sem commit/tag/push; Fase 32 continua aberta e Fases 33+ não iniciadas.

## Fase 32 — revisão contínua: Corrida automática (Auto Run) no menu Opções (28/12/2026)

Dentro da Fase 32 — Revisão estrutural e técnica abrangente (contínua, aberta), o
proprietário pediu uma opção no menu do jogador para correr sem `Shift`, com `Shift`
desacelerando, seguindo o **Auto Run** do Stardew Valley (padrão ligado). Esta entrega
não encerra a fase.

- **Preferência e compatibilidade:** `PlayerMenuPreferences` ganhou
  `public bool AutoRun { get; init; } = true;` fora do construtor posicional; o envelope
  v1 de `title-options.json` continua estrito e catálogos antigos sem `autoRun` carregam
  com a opção ligada. A alteração é persistida por `LocalProfiles.SavePreferences` antes
  de aplicar.
- **UI e localização:** `TitleKey.MenuAutoRun` (`Corrida automática` / `Auto Run`) entrou
  na aba Opções entre `MenuSnow` e `MenuControls`; `AdjustPlayerMenuOption` alterna e
  `_lastMenuAutoRun`/`_optionValues[12]`/`RefreshMenuOptions` atualizam o cache.
  `Content/Data/settings.json` passou a exibir `Shift: correr/andar`.
- **Movimento:** `DemoGame.CreateScene` injeta `() => AutoRunEnabled` em `DemoScene`;
  `DemoScene.CalculateMoveSpeed` usa `running = autoRun != sprintHeld` e preserva
  `PlayerSpeed`, `RunSpeedMultiplier` e o multiplicador de energia. `DemoAction.Sprint`
  permanece inalterado como modificador direto de comércio (Shift+clique direito vende
  metade) e demais usos existentes.
- **Ownership:** **Game** (`EXTEND` em persistência/UI/movimento já existentes);
  **Engine KEEP** — nenhum mecanismo genérico novo em input, tempo ou simulação; não
  houve alteração em `src/CCChaos.Engine`.
- **Testes e verificação (logs em `/tmp/opencode/autorun-*.log`):** builds Debug/Release
  0 warnings/0 erros; **1.900/1.900** testes em Debug e Release (0 falhas/skips), com
  `PlayerMenuTests` (legado/round-trip de `AutoRun`), `PlayerAutoRunTests` (4 combinações
  com energia) e `TitleIntegrationTests` (pt/en); `--validate-content src/CCChaos.Game`
  0 erros/0 avisos; smoke Release isolado `--frames 180` rc=0 (`237 updates, 180 frames`,
  descarte cenas/texturas/entidades 0/0/0, iluminação 0, save em
  `/tmp/opencode/autorun-smoke-save-20261228` sem arquivo criado). O primeiro intervalo
  do smoke voltou a mostrar lentidão inicial (6.516,54 ms) antes de ~59,6–59,8 FPS,
  coerente com F32-006 sem causa atribuída.
- **Documentação sincronizada:** `README.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/DECISIONS.md` (D107), `docs/README.md`,
  `docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md` e os registros em
  `docs/phases/32/` (`PHASE32_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_BASELINE_REPORT.md`, `PHASE32_TEST_MATRIX.md`,
  `PHASE32_RUNTIME_VALIDATION.md`, `PHASE32_CHANGELOG.md`).
- **Limites:** sem alteração de arte; revisão visual/manual, interação física com o menu
  e a sensação de corrida/caminhada pelo proprietário permanecem `NOT VERIFIED`; sem
  commit/tag/push; a Fase 32 continua aberta e as Fases 33+ não foram iniciadas.

## Fase 32 — Revisão estrutural e técnica abrangente: linha de base e auditoria inicial (28/12/2026)

Em 28/12/2026 o proprietário autorizou a **Fase 32 — Revisão estrutural e técnica
abrangente** como revisão contínua, iterativa e sem tamanho/escopo predeterminados; a
fase só termina quando o proprietário declarar explicitamente seu encerramento. Esta
primeira entrega é somente de auditoria e documentação: nenhum código, conteúdo, arte
ou save foi alterado.

- **Estado inicial e Git:** HEAD `bf0871b` (`phase-31`), branch `main` 4 commits à
  frente de `origin/main`, árvore trabalhista limpa; sem operações Git mutáveis, push,
  release ou tag.
- **Linha de base real (logs em `/tmp/opencode/phase32-audit/`):** SDK local 10.0.403 /
  runtime 10.0.14; build Debug e Release 0 warnings/0 erros; **1.895/1.895** testes em
  Debug e Release (0 falhas/0 skips); `--validate-content src/CCChaos.Game` 0 erros/0
  avisos; smoke Release isolado `--frames 180` com save temporário rc=0 (`3738 updates,
  180 frames`, descarte 0/0/0, iluminação 0, save vazio); repetição isolada rc=0 (`194
  updates, 180 frames`, descarte 0/0/0). O primeiro smoke mostrou throttling inicial
  (~0,1–1 FPS/UPS até 30, intervalo de ~10,97 s) antes de ~58–59 FPS; a repetição não
  reproduziu o padrão — causa não atribuída.
- **Achados iniciais (registro completo em `docs/phases/32/PHASE32_FINDINGS.md`):**
  `F32-001` `POTENTIAL_IMPROVEMENT` P4 `FIXED_PENDING_OWNER_REVIEW` — documentos
  canônicos afirmavam "Fase 32 não iniciada"; ponteiros atuais sincronizados nesta
  entrega, preservando histórico datado. `F32-002` `PERFORMANCE_FINDING` P4 `OPEN`
  (`PARTIAL`) — `DemoScene.DrawForaging` chama `ForagingSession.ActiveForMap`/
  `TreesForMap`/`BushesForMap` em todo frame, alocando LINQ/arrays e fazendo busca
  linear de espécie; smokes mostram draw alocado não nulo (`1648`–`243848` B por
  intervalo), atribuição completa não isolada. `F32-003` `POTENTIAL_IMPROVEMENT` P4
  `OPEN` (`NOT VERIFIED`) — `AreaWorldState.GetAll()` como `IReadOnlyCollection` sobre
  `Dictionary.Values` pode boxar enumerador struct em `foreach` por frame
  (`DrawPlaceables`, `RebuildStaticDrawItems`); não medido. `F32-004`
  `POTENTIAL_IMPROVEMENT` P4 `OPEN` (`PARTIAL`) — `JsonSaveStore.Save` serializa antes
  de checar `_maxFileBytes`; rejeita sem publicar/corromper, custo ocorre antes do
  limite. `F32-005` `OWNER_DECISION_REQUIRED` P4 `OPEN` — roadmap ainda reserva
  "Fase 32 — Minas" enquanto o número 32 foi usado para esta revisão contínua.
  `F32-006` `NOT_VERIFIED` P3 `OPEN` — throttling inicial divergente entre smokes
  isolados. `F32-007` `POTENTIAL_IMPROVEMENT` P4 `OPEN` (`PARTIAL`) — referências
  diretas esparsas em testes para alguns componentes (`ForagingTransaction`,
  `SpriteRenderer`, contratos pontuais de Engine).
- **Auditoria sem defeito confirmado:** fronteira Engine/Game (Engine sem referência a
  `CCChaos.Game`; `Contracts.Tests` referencia somente a Engine); save/load F9 e
  transição diária validam/restauram candidato antes de publicar e descartam cena em
  falha; `SimulationClock`/`SimulationScheduler`/`SimulationPauseController`;
  `Inventory`/`InventoryEdit`/`ContainerTransaction`/`DeterministicRandom`;
  `Camera2D`/`PresentationLayout`/`SpriteRenderer`/`ScreenFade`; `ActionInput`/
  `GameplayInputGate`/`DemoGameplayBarrier`; `TileMapRenderer`; `SceneEffects`.
- **Documentação e entrega:** documentos em `docs/phases/32/` (`PHASE32_REPORT.md`,
  `PHASE32_BASELINE_REPORT.md`, `PHASE32_ARCHITECTURE_REVIEW.md`,
  `PHASE32_FINDINGS.md`, `PHASE32_TEST_MATRIX.md`, `PHASE32_RUNTIME_VALIDATION.md`,
  `PHASE32_CHANGELOG.md`); ponteiros de estado sincronizados em `README.md`,
  `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/README.md` e no
  roadmap. A Fase 32 permanece aberta; Fases 33+ não iniciadas.
- **Pendências / próximo passo permitido:** aguardar exigências específicas do
  proprietário para a Fase 32; não encerrar a fase sem declaração explícita; não iniciar
  Fases 33+; não executar operações Git mutáveis sem autorização.

## Aceite formal da Fase 31 e tag `phase-31` (27/12/2026)

Em 27/12/2026 o proprietário declarou que a **Fase 31 está aceita** e autorizou consolidar
as alterações em commit local com a respectiva tag. O aceite formal encerra a pendência
de aceite da Fase 31 — Coleta Silvestre e Ecologia Sazonal, incluindo o acesso sul da
Fazenda ao Bosque Ecológico por contato com fade out/fade in, a arte provisória original
(`ForagingIcons.png`, `ForagingSprites.png`, `EcologyTerrain*.png`, manifesto
`provisional`), as 12 capturas runtime e as evidências técnicas. As seções históricas
abaixo preservam o estado técnico anterior ao aceite.

- **Git:** o conjunto aprovado foi consolidado em commit local sobre `33dcbb5` e marcado
  com a tag anotada `phase-31`; sem push ou release. Commits e tags anteriores foram
  preservados; `?? "FASE 31 da CCChaosEngine.md"` permanece não rastreado e fora do
  commit.
- **Verificação observada antes do fechamento:** builds Debug/Release 0 warnings/0 erros;
  **1.895/1.895** testes em Debug e Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado de 180 frames exit 0
  (`214 updates, 180 frames`, descarte 0/0/0; save temporário removido); captura Release
  isolada exit 0 (`227 updates, 12 frames`, 12 PNGs byte-idênticos aos de
  `docs/phases/31/captures/`); `git diff --check` limpo. Logs em
  `/tmp/opencode/phase31-*-south.log`. Os registros técnicos do agente (Gate O `PARTIAL`,
  percurso físico manual e observação manual do fade `NOT VERIFIED`) permanecem como
  histórico de verificação; a arte provisória não é arte final.
- **Escopo e limites:** a arte de ecologia continua **provisória** (não final, proveniência
  em D106), a arte final permanece exclusiva do proprietário, a Fase 32 não foi iniciada
  nem autorizada e as seções históricas abaixo não foram reescritas.

## Fase 31 — Coleta Silvestre e Ecologia Sazonal (27/12/2026)

Registro técnico anterior ao aceite formal: implementação completa e verificação técnica
da Fase 31 em cima de `33dcbb5` (Fase 30, tag `phase-30`), com o arquivo não rastreado
`FASE 31 da CCChaosEngine.md` preservado. Naquele momento a fase ainda não havia sido
aceita pelo proprietário; a revisão visual/estética/manual permanecia
`OWNER_VISUAL_REVIEW = NOT VERIFIED` (Gate O `PARTIAL`) e a arte é provisória original
(`provisional`), não final. O aceite formal e a consolidação em commit/tag `phase-31`
estão registrados na seção acima.

- **Escopo entregue:** catálogo data-driven `Content/Data/foraging.json` v1 (19 itens
  `Forage` + `sap`; 9 pools sazonais/regionais/clima/evento) e domínio em
  `Gameplay/Foraging` (`ForagingCatalog`, `ForagingContentValidator`,
  `ForagingSession`, `ForagingSaveData`, `ForagingTransaction`, `ForagingIconAtlas`);
  spawn noturno determinístico no ponto canônico da transição
  diária (`DayTransitionRunner`) com orçamento diário 6/semanal 24, máximo ativo 24,
  espaçamento 2, expiração 3 dias, distância mínima 3 do jogador, alcançabilidade e
  callback de ocupação; coleta atômica com inventário cheio preservando a fonte;
  arbustos sazonais persistentes (`springBush`/`autumnBush`/`winterBush`); costa por
  areia/água e clima (`coast_dry`/`coast_rain`, sem marés/pesca); três árvores
  silvestres originais (`sunwillow`/`ironoak`/`mistpine`) com plantio validado,
  estágios diários, bloqueio no inverno, competição 3×3, madeira/seiva/sementes,
  autoradas preservadas e corte persistido, `futureTapperProducts` só como metadado;
  musgo em árvores elegíveis (crescimento/limite/coleta sem derrubar); evento original
  `amberBloom` “Florescimento Âmbar” (primavera–outono, dias 8–20, chance 60%,
  duração 3 dias, bônus de musgo +25% reversível, itens `EventOnly`, sem destruir
  árvores). Integração com inventário/`ContainerTransaction`, economia/remessa Fase
  29 (`ItemCategory.Forage`, 90 itens, `farm.store`/`farm.buyer` aceitam `forage`) e
  UI (categoria Coleta, feedback textual); sem XP/profissões/receitas/máquinas/
  missões/museu/novas regiões.
- **Engine:** `TileGridQuery` estendido com `GridReachability`, `Reachable` e
  `SelectCandidates` (genérico, sem conceitos do Game), 3 testes Engine-only em
  `tests/CCChaos.Engine.Contracts.Tests/TileGridQueryReachabilityTests.cs` e call
  sites reais em `ForagingSession`. `DeterministicRandom`, `ContainerTransaction`,
  relógio/save/render/input existentes foram mantidos (KEEP).
- **Mapa e arte:** novo mapa original `Content/Maps/EcologyGrove.tmj` (60×42, sete
  zonas: clareira, bosque, sombra/úmido, arbustos, costa com água/ilha inacessível,
  plantio e evento; 3 arbustos, 8 árvores autoradas, placa, 5 obstáculos, portal
  interativo de retorno `toFarm` e marcador no mapa/menu), gerado por
  `docs/phases/31/build_ecology_map.py` e documentado em
  `docs/phases/31/ECOLOGY_GROVE_MAP.md`. **Acesso sul (pedido adicional de
  27/12/2026):** a `Farm.tmj` ganhou trilha de terra em `x=60..61`, `y=59..74`
  (continuação do caminho vertical existente), transição de contato `toEcologyGrove`
  em (60,74) 2×1 (`requiresInteraction: false`), retorno `fromEcologyGrove` em
  (60,72) e placa `sign.ecologyTrail` em (59,73) com obstáculo sólido; o antigo
  portal/placa do leste foram removidos. O `DemoGame` reutiliza o `ScreenFade` da
  Engine em `_areaFade` para todas as transições de área (fade out 420 ms, publicação
  da cena no preto, fade in 320 ms, relógio/gameplay/menu/painel bloqueados e input
  suprimido até soltar); o retorno do Bosque permanece por `CheckAction` em (3,36).
  Arte provisória original autorizada:
  `ForagingIcons.png` (128×64, 20 frames), `ForagingSprites.png` (256×128) e
  `EcologyTerrain.png` + `Season1..3` (128×128), fonte/manifesto/previews em
  `docs/phases/31/art/` e registro `provisional` em `Content.mgcb`/`assets.json`;
  nenhuma arte autoral preexistente foi alterada.
- **Capturas e evidências:** modo opt-in `--phase31-capture <dir absoluto novo/vazio>`
  (save temporário isolado) gerou **12 capturas reais** em Release
  (exit 0; `227 updates, 12 frames` na revalidação após o acesso sul/fade, contagem
  variável entre execuções), byte-idênticas à execução Debug e ao pacote copiado para
  `docs/phases/31/captures/` com README, fixtures e limitações.
- **Validação observada no corte final (reexecutada em 27/12/2026 após o acesso
  sul/fade):** builds Debug e Release 0 warnings/0 erros; **1.895/1.895** testes em
  Debug e Release (0 falhas/0 skips; +70 vs baseline: 66 Game da Fase 31 + 3
  Engine-only + 1 `TransitionInteractionTests` do gatilho sul/`CheckAction`);
  `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado de
  180 frames exit 0 (`214 updates, 180 frames`; contagem de updates variável,
  descarte 0/0/0); captura Release exit 0 com 12 PNGs byte-idênticos aos de
  `docs/phases/31/captures/`; ciclos de 28/112 dias determinísticos; balanço anual
  ~207 g/dia (417 itens, 12 espécies, 67 arbustos, 143 musgos). Logs finais em
  `/tmp/opencode/phase31-build-*-south.log`,
  `/tmp/opencode/phase31-test-*-south.log`,
  `/tmp/opencode/phase31-validate-content-south.log`,
  `/tmp/opencode/phase31-smoke-south.log`,
  `/tmp/opencode/phase31-capture-south.log` e
  `/tmp/opencode/phase31-balance.log` (execução anterior; balanceamento inalterado).
- **Documentação e pendência:** relatório completo com gates A–P em
  `docs/phases/31/PHASE31_REPORT.md` e plano/roteiro manual de 14 itens em
  `docs/phases/31/PHASE31_TEST_PLAN.md`. Gate O `PARTIAL`: percurso manual físico
  completo (incluindo descer a trilha sul e observar o fade out/fade in) e aprovação
  estética do proprietário não realizados; Fases 32+ ainda não implementadas naquele momento; nenhuma
  operação Git mutável executada. Próximo passo permitido: revisão manual/visual do
  proprietário e decisão de aceite; somente após autorização explícita consolidar
  commit/tag e iniciar a Fase 32.

## Aceite formal da Fase 30 e tag `phase-30` (26/12/2026)

Em 26/12/2026 o proprietário declarou que a **Fase 30 está aceita** e autorizou consolidar
as alterações em commit local com a tag correspondente. O aceite formal encerra a
pendência de aceite da Fase 30 — Pesca, incluindo o atlas provisório original de pesca
(D104/D105), as 8 capturas runtime e as iterações de correção do comércio no mesmo corte
(abas Comprar/Inventário, lista rolável com sprite, compra por clique/repetição com botão
direito e remoção de `Comprar`/controles de quantidade). As seções históricas abaixo
preservam o estado técnico anterior ao aceite.

- **Git:** o conjunto aprovado foi consolidado em commit local sobre `ecbfc60` e marcado
  com a tag anotada `phase-30`; sem push ou release. Commits e tags anteriores foram
  preservados.
- **Verificação observada antes do fechamento:** builds Debug/Release 0 warnings/0 erros;
  **1.825/1.825** testes em Debug e Release (0 falhas/0 skips);
  `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado de 180
  frames exit 0 (`188 updates, 180 frames`, descarte limpo; save temporário removido);
  `git diff --check` limpo. Logs em `/tmp/opencode/phase30-accept-*.log` e
  `/tmp/opencode/commerce-click-*.log`. O smoke não prova visual, áudio nem
  input físico; Windows/Android permanecem não verificados; os registros técnicos do
  agente (Gate N/visual `NOT VERIFIED`, arte final `BLOCKED_OWNER_ASSET`, Gate E
  `PARTIAL`) permanecem como histórico de verificação.
- **Escopo e limites:** a arte de pesca continua **provisória** (não final, proveniência
  em D104/D105) e a arte final permanece exclusiva do proprietário; a Fase 31 não foi
  iniciada nem autorizada. As seções históricas abaixo não foram reescritas.


## Correção de comércio: compra por clique (1 unidade), repetição segurando botão direito e remoção de Comprar/quantidade (26/12/2026)

Nova iteração da correção de comércio sobre a Fase 29 aceita, ainda no working tree da
Fase 30 (**não aceita naquele momento**; Gate N entregue pelo agente, aprovação estética/manual `NOT
VERIFIED`, arte final `BLOCKED_OWNER_ASSET`, Gate E `PARTIAL`; Fase 31 não iniciada) e
sem alterar a Fase 29-B nem a situação da Fase 30. Preserva as abas
Comprar/Inventário, a lista de ofertas com sprite e rolagem lateral, o inventário 12×1
e as regras de venda da iteração anterior; substitui a compra pelos controles
`- quantidade +`/`Comprar` e os botões inferiores de ação (e os ajustes de linha
20/19 px da iteração anterior; a lista agora usa pitch 34/ícone 32 também em 320×200,
com 2 linhas visíveis).

- **Pedido e pesquisa Stardew Valley:** o proprietário pediu que clicar com o botão
  esquerdo numa oferta compre **somente 1 unidade**, que **segurar o botão direito**
  aumente continuamente a pilha comprada (comportamento do Stardew Valley) e que o
  botão inferior `Comprar` e os controles de quantidade `-/+`, agora inúteis, sejam
  removidos. A inspeção do `ShopMenu.cs`/`Game1.cs` 1.6 decompilados confirmou:
  clique esquerdo normal compra `toBuy = 1`; clique direito normal compra 1 unidade e,
  com o botão direito pressionado, `Game1` só repete quando
  `mouseClickPolling > 650f` (contagem em milissegundos inteiros acumulados por
  `ElapsedGameTime.Milliseconds`), redefinindo `mouseClickPolling = 600` a cada
  repetição (intervalo de ~50 ms mais a granularidade do frame); soltar o botão zera a
  contagem. Não é uma regra universal de input: a guarda de UI local de 180 ms
  (`CommerceInputGuard`, 180 ms não é duração oficial do jogo) continua protegendo
  compras iniciais/`CheckAction` e vendas; os tiques de repetição não passam por ela.
- **UI e input (`Game`, `DemoGame.Commerce.cs`):** removidos `CommerceModal.Quantity`,
  `MaximumQuantity`, `AdjustCommerceQuantity`, `ExecuteCommerceAction` e os desenhos/
  tratamentos de `Minus`/`Quantity`/`Plus`/`Action`. Na aba Comprar, clique esquerdo
  numa oferta a seleciona e compra 1 unidade (`TryBuyCommerceEntry`, sem repetição);
  pressionar o botão direito numa oferta inicia `CommerceBuyRepeat` e compra 1 na hora;
  segurar o botão direito chama `Advance(gameTime.ElapsedGameTime)` e, quando dispara,
  troca a seleção para a oferta sob o ponteiro se preciso e compra 1 unidade; falha
  reseta a repetição. Soltar o botão, clique esquerdo, troca de aba, fechar/reabrir e
  venda resetam a repetição. A tecla `X` (`CheckAction`) continua comprando 1 unidade
  da oferta selecionada. `TryBuyCommerceEntry` valida o cursor com
  `CanReceivePurchase(item, 1)`, chama `CommerceService.TryBuy(quantity: 1)` com a
  carteira/estado atuais, faz commit atômico, extrai 1 unidade para o cursor via
  `CommerceSession.TakePurchased`, atualiza HUD/inventário/lista e emite feedback/
  áudio; em falha restaura avisos sem mutar o cursor. A venda na aba Inventário
  permanece inalterada.
- **Temporizador de repetição (`Game`, NEW `CommerceBuyRepeat`):** struct puro com
  `InitialThresholdMilliseconds = 650`, `ResetMilliseconds = 600`, `Begin`, `Reset` e
  `Advance(TimeSpan)`: dispara somente quando o tempo acumulado é `> 650` ms e redefine
  o acumulado para 600 ms a cada disparo; soma milissegundos inteiros, satura em
  `int.MaxValue` e rejeita `TimeSpan` negativo.
- **Layout e localização:** `CommerceMenuLayout` não tem mais `HasAction`, `Action`,
  `Minus`, `Quantity` ou `Plus`; abas, inventário 12×1, barra lateral e rolagem
  preservados. `RowsStart = Panel.Y + 36`, `Feedback = Panel.Bottom - 39`,
  `DetailFirst = Feedback.Y - 28`; para 480×270, 320×200 e 800×600 o pitch é 34
  (altura da linha 33), ícone 32×32, offset do texto 40 (`OfferIconPadding = 2`,
  `OfferTextGap = 6`) e escala do texto 1.5/1.25; 480×270/800×600 mostram 4 linhas e
  320×200 mostra 2. `CommerceHelp` agora orienta clique = comprar 1 / segurar direito =
  repetir; `CommerceDetailPriceFormat` tem um único `{0}` ("Preço unitário: {0} ouro" /
  "Unit price: {0} gold"), corrigindo o desenho do detalhe que passa só o preço
  unitário.
- **Testes:** `CommerceMenuLayoutTests` atualizado para os novos controles removidos e
  métricas 34/32 (fixture legada intocada); novo `CommerceBuyRepeatTests` cobre inativo/
  reset, limite `>650` e janela de 600 ms, passos de 16 ms e saturação/elapsed negativo;
  `CommerceDirectSaleTests.RepeatedSingleUnitPurchasesAccumulateOnCursorAtPausedTime`
  compra 12 unidades unitárias esgotando o estoque (cursor acumula 1..12, ouro 500→260,
  inventário permanece com 6 na origem), verifica que a 13ª retorna `OutOfStock` sem
  mutar carteira/inventário/estado e que `Resolve` devolve as 12 (inventário 6→18).
  **1.825/1.825** testes em Debug e Release, 0 falhas/skips; builds Debug/Release 0
  warnings/0 erros; `--validate-content src/CCChaos.Game` Release 0 erros/0 avisos;
  smoke Release isolado de 180 frames exit 0 (`244 updates, 180 frames`, descarte
  limpo, save temporário removido); `git diff --check` limpo.
- **Engine — KEEP:** `ItemContainer`, `ContainerTransaction`,
  `ItemCatalogContainerPolicy`, `IContainerPolicy`, geometria pura/slots e input já
  atendiam; nenhuma fonte da Engine foi alterada. `CommerceBuyRepeat`, regras de
  compra/repetição e apresentação comercial são específicos do Game.
- **Limites e documentação:** atualizados `README.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/PROGRESS.md` e `.omo/state.md`. Sem captura
  específica do modal; inspeção visual/manual, input físico, áudio, gamepad e
  Windows/Android permanecem `NOT VERIFIED`. Sem arte nova, sem commit/tag/push, saves
  pessoais intocados; Fase 29-B e Fase 30 mantêm sua situação.

## Correção de comércio: ofertas com sprite, lista rolável de 4 linhas e aba Inventário (26/12/2026)

> Substituída parcialmente em 26/12/2026 pela iteração acima: compra por `Comprar` e
> `- quantidade +` e métricas de linha de 20/19 px (pitch 31 em 320×200) deram lugar a
> clique = 1, segurar botão direito = repetição, sem controles de quantidade/ação, e
> pitch 34/ícone 32 nas três resoluções. Abas, rolagem, inventário 12×1 e venda foram
> preservados.

Terceira iteração da correção de comércio sobre a Fase 29 aceita, ainda no working tree
da Fase 30 (**não aceita naquele momento**; Gate N entregue pelo agente, aprovação estética/manual `NOT
VERIFIED`, arte final `BLOCKED_OWNER_ASSET`, Gate E `PARTIAL`; Fase 31 não iniciada) e
sem alterar a Fase 29-B nem a situação da Fase 30. Substitui a paginação por
Próxima/Anterior da iteração anterior, o rótulo `Vender` da aba direita e acrescenta o
sprite de cada oferta à esquerda.

- **Pedido e pesquisa Stardew Valley:** o proprietário pediu (1) o sprite de cada item à
  esquerda nas ofertas de compra, "assim como é ao comprar algo do Pierre"; (2)
  funcionamento real do Stardew Valley, sem precisar repetir as regras: só 4 itens
  visíveis por vez, sem botões Próxima/Anterior, com barra de rolagem lateral para
  descer/ver todos os itens e roda do mouse descendo a seleção; (3) a aba à direita de
  `Comprar` chamada **`Inventário`** (o item comprado aparece no cursor). A pesquisa do
  `ShopMenu` 1.6 decompilado confirmou: 4 `forSaleButtons` visíveis; `scrollBarRunner`/
  `scrollBar` desenhados só quando `forSale.Count > 4`; setas cima/baixo, clique no
  trilho/arraste do polegar (`leftClickHeld`/`releaseLeftClick` com flag `scrolling`) e
  `receiveScrollWheelAction` subindo/descendo `currentItemIndex` em um item por passo;
  não há botões Próxima/Anterior nem paginação. No PC vanilla também não existem abas
  (inventário sempre à direita); o rótulo/fluxo de abas segue o pedido do proprietário.
- **Layout puro (`Game`):** `CommerceMenuLayout(Point Size, int EntryCount, int
  SelectedIndex, int ScrollOffset, bool Selling = false)` substitui `Page` por
  `ScrollOffset`. Constantes: `RowPitch = 20`, `MaximumVisibleOffers = 4`,
  `MinimumVisibleOffers = 2`, `OfferIconSlotSize = 19`, `OfferTextOffset = 23`,
  `ScrollRailWidth = 12`, `ScrollArrowSize = 12`, `MinimumScrollThumbHeight = 4`; painel
  até 452×264. `VisibleRows` = 4 em 480×270/800×600 e 2 em 320×200. Cada `Row(index)` tem
  largura `Panel.Width - 32` e `OfferIcon(index)` é um quadrado 19×19 em `row.X+2`
  (texto em `row.X+23`). Rolagem: `MaxScroll = max(0, EntryCount - VisibleRows)`,
  `CurrentScroll`/`FirstEntry` com clamp, `VisibleEntries`, `CanScrollUp`/`CanScrollDown`,
  `HasScrollBar = !Selling && EntryCount > VisibleRows`, `ScrollUp`/`ScrollDown`,
  `ScrollRunner`, `ScrollThumbHeight`/`ScrollThumbFor`/`ScrollThumb` (polegar arrastável
  dentro do trilho), `ScrollForThumbTop`/`ScrollForThumbCenter`. Foram removidos
  `PageCount`/`CurrentPage`/`CanGoPrevious`/`CanGoNext`/`SelectionForPage`/`Previous`/
  `Next`. Abas (`BuyTab`/`SellTab`/`TabAt`), `Status`, `Action`, detalhes e inventário
  12×1 (`InventoryPitch` 23/28, `InventorySlot`/`InventorySlotAt` só em Sell) preservados.
- **UI e input (`Game`):** `CommerceModal.ScrollOffset` substitui `Page`;
  `BuildCommerceLayout`, `SetCommerceScroll`, `MoveCommerceSelection` e
  `SelectCommerceEntry` mantêm a seleção visível e tocam clamp/rolagem. `DrawCommerce`
  usa `DrawMenuItem(new InventorySlot(entry.ItemId, 1, entry.Quality), layout.OfferIcon(
  visible))` à esquerda, nome em `row.X+23` e preço à direita; remove indicador de página
  e botões Próxima/Anterior; `DrawCommerceScrollBar`/`DrawCommerceScrollArrow` desenham
  trilho, setas (desabilitadas nos limites), polegar com grip e estados de hover/arraste.
  Roda do mouse | passo move a seleção (um item, com clamp); `HotbarPrevious/Next` e
  `MoveUp/MoveDown` também movem; clique nas setas rola um item; clique no trilho pula
  para a posição; clique no polegar inicia arraste com pega vertical
  (`_commerceScrollDragging`/`_commerceScrollGrabOffset`), atualizado enquanto
  `IsLeftDown` e encerrado ao soltar, trocar de aba ou fechar o modal. A aba direita usa
  `TitleKey.MenuInventory` (`Inventário`/`Inventory`), substituindo o antigo rótulo
  `CommerceSell`; `CommerceSellHelp` e `CommerceHelp` seguem em pt/en.
- **Venda e persistência:** inalteradas nesta iteração — `CommerceService` continua com
  venda parcial atômica/idempotente (`quantity`), `CommerceSession` deploya cursor com
  `ContainerTransaction`, rejeitados esmaecidos, guarda de UI de 180 ms; nenhum estado de
  save mudou.
- **Testes:** `CommerceMenuLayoutTests` reescrito: `Sizes` (480×270→4, 320×200→2,
  800×600→4), geometria do painel/abas/linhas/ícone/rolagem, janela `FirstEntry`/
  `EntryAt`/clamp, polegar/trilho/recuperação (±1 px)/recorte de `Selling` e `HasAction`,
  barra só em Comprar com excesso, abas/inventário 12×1. `CommerceDirectSaleTests` da
  iteração anterior permanece. **1.818/1.818** testes em Debug e Release, 0 falhas/skips;
  builds Debug/Release 0 warnings/0 erros; `--validate-content src/CCChaos.Game` Release
  0/0; smoke Release isolado 180 frames exit 0 (`224 updates, 180 frames`, descarte
  limpo); `git diff --check` limpo.
- **Documentação e limites:** `README.md` (estado, bullet Economia e comércio, roteiro
  manual item 6), `docs/ARCHITECTURE.md` (apresentação do layout e seção de comércio),
  `docs/GAME_DEVELOPMENT_GUIDE.md` (metadados, seção 16.22, status do capítulo 17,
  contagem e tabela), `docs/PROGRESS.md` (esta seção) e `.omo/state.md`. Inspeção
  visual/manual, captura específica do modal e input físico permanecem `NOT VERIFIED`.
  Sem arte nova, saves pessoais intocados, sem commit/tag/push; a situação da Fase 29-B
  e da Fase 30 não foi alterada.

## Correção de comércio: abas Comprar/Vender e venda parcial — iteração anterior, substituída (26/12/2026)

Rótulo `Vender` da aba direita e paginação por Próxima/Anterior foram substituídos na
iteração seguinte (aba `Inventário`, ofertas com sprite em lista rolável de 4 linhas com
barra lateral e roda do mouse).

Segunda iteração da correção de comércio, substituindo a apresentação anterior (ofertas
à esquerda + mochila 6×2 à direita). A alteração permanece no working tree da Fase 30
(**não aceita**; Gate N entregue pelo agente, mas aprovação estética/manual `NOT
VERIFIED`, arte final `BLOCKED_OWNER_ASSET`, Gate E `PARTIAL`; Fase 31 não iniciada) e
não altera a Fase 29-B nem a situação da Fase 30.

- **Pedido e pesquisa Stardew Valley:** o proprietário pediu botão `Vender` à direita
  de `Comprar`, abrindo o inventário completo como um baú. A pesquisa da Wiki
  (Inventory/Shops) e do `ShopMenu` decompilado 1.6 confirmou: no **PC 1.6 vanilla não há
  aba/botão Vender**; o inventário fica sempre visível à direita, itens não aceitos são
  cinzentos, clique esquerdo vende a pilha inteira, clique direito vende 1 e
  Shift+clique direito metade arredondada para cima, e item comprado no cursor só
  move/empilha. No **console/mobile** há abas Buy/Sell, com venda por A/Y e inventário
  cinzento para itens não vendáveis. A UI implementada segue o fluxo descrito pelo
  proprietário/console-mobile (abas no topo, Vender à direita de Comprar, inventário
  completo 12×1 estilo baú na aba Vender) e as regras de venda do PC 1.6.
- **Layout e UI (`Game`):** `CommerceMenuLayout` ganhou `Selling` (padrão `false`),
  `BuyTab`/`SellTab` lado a lado no topo (`TabAt`), `Status` deslocado para depois das
  abas, ofertas em largura total na aba Comprar (`Row = Panel.Width-16`) e inventário de
  `12×1` centralizado estilo baú na aba Vender (`InventoryPitch` 23 em 320×200 e 28 em
  480×270/800×600; `InventorySlotAt` só responde em Sell e `EntryAt` retorna -1 em
  Sell). A aba Comprar mantém paginação, quantidade, detalhe e ação `Comprar`; a aba
  Vender mostra só o inventário/feedback e nunca desenha ofertas, quantidade ou ação.
  `CommerceModal.Selling` e `SetCommerceTab` alternam as vistas; wheel/paginação/teclas
  de oferta só atuam na aba Comprar. Textos pt/en ganharam `CommerceSellHelp` e
  `CommerceHelp` foi reescrito para o fluxo de abas.
- **Venda (`Game`, EXTEND `CommerceService`):** `QuoteSellSlot`/`PrepareSellSlot`/
  `TrySellSlot` aceitam `int? quantity = null`; sem quantidade vendem a pilha inteira,
  com quantidade validam `1..slot.Quantity` (`InvalidQuantity` sem mutação), calculam
  preço/total/limite de ouro e removem só a quantidade pedida. A chave de idempotência
  padrão passou a incluir `:{quantity}`. Na aba Vender, cursor vazio + clique esquerdo
  vende a pilha; clique direito (`WasRightPressed`) vende 1; Shift+clique direito
  (`Sprint` segurado) vende `(stack+1)/2`; cursor carregado move/empilha via
  `CommerceSession.PlaceHeld` e nunca vende. Venda continua atômica, credita
  imediatamente um único lançamento `DirectSale`, não toca `ShippingBin`/resumo D+1 e
  rejeita itens não aceitos pelo comerciante (esmaecidos, com motivo no tooltip).
- **Testes:** `CommerceMenuLayoutTests` reescrito para abas e inventário 12×1;
  `CommerceDirectSaleTests` ganhou venda parcial (pilha 5 → 3 vende 3 deixa 2,
  quantidades 1/metade e inválidas sem mutação). **1.815/1.815** testes em Debug e
  Release, `--validate-content src/CCChaos.Game` 0 erros/0 avisos, smoke Release
  isolado 180 frames exit 0 (`215 updates, 180 frames`, descarte limpo). Inspeção
  visual/manual e input físico permanecem `NOT VERIFIED`; sem captura específica do
  modal.
- **Engine — KEEP:** `ItemContainer`, `ContainerTransaction`, `ItemCatalogContainerPolicy`,
  geometria pura/slots e input já atendiam; nenhuma API ou regra comercial foi movida
  ou duplicada na Engine. Sem commit/tag/push; saves pessoais intocados.

## Correção de comércio: venda direta pelo inventário real — iteração anterior, substituída (26/12/2026)

Atendendo ao pedido explícito do proprietário, o modal de lojas foi corrigido para
separar as ofertas de compra do inventário real do jogador e permitir vender clicando
diretamente nos slots da mochila, como no Stardew Valley (referência 1.6). A alteração
permanece no working tree da Fase 30 (**não aceita**; Gate N entregue pelo agente, mas
aprovação estética/manual `NOT VERIFIED`, arte final `BLOCKED_OWNER_ASSET`, Gate E
`PARTIAL`; Fase 31 não iniciada) e não altera a Fase 29-B nem a situação da Fase 30.

- **Causa original:** `DemoGame.Commerce.RefreshCommerceEntries` adicionava as ofertas
  de compra e, em seguida, todo o inventário agrupado como entradas `Buy=false` no fim
  de `modal.Entries`. Não existia área própria de mochila nem venda por clique em slot;
  o botão de ação alternava compra/venda conforme a entrada selecionada.
- **Domínio (`Game`, `EXTEND` em `CommerceService`):** `CommerceFailure.InvalidSlot`,
  `CommerceSellSlotQuote`, `QuoteSellSlot`, `PrepareSellSlot` e `TrySellSlot` vendem a
  pilha inteira de um slot real como unidade indivisível, com proposta/commit que
  revalidam slot, item, qualidade, política do comerciante, preço vigente, carteira,
  revisão do inventário e idempotência. A elegibilidade vem de
  `CommerceService.FindAccept`/`CommerceDefinition.Accepts`; `farm.itinerant` sem
  `accepts` rejeita venda, sem comprador universal. O preço, a fórmula, o saldo inicial,
  o estoque, o ledger, o histórico e as APIs legadas `PrepareSell`/`TrySell` foram
  preservados. A venda direta credita a carteira imediatamente, registra um único
  lançamento `DirectSale` e não entra na caixa de remessa nem no pagamento D+1.
- **Sessão e cursor (`Game`, `NEW` em `CommerceSession`):** a compra continua usando
  `TryBuy` atômico e depois extrai a quantidade comprada para o cursor via
  `ContainerTransaction`/`ItemContainer`; com item carregado, clicar na mochila apenas
  move/empilha em destinos compatíveis, nunca vende nem credita. Fechar tenta devolver
  toda a pilha ao inventário em uma transação; sem espaço, o fechamento é bloqueado com
  `CommerceHeldReturnBlocked` e nada é descartado ou sobrescrito.
- **Layout e UI (`Game`):** `CommerceMenuLayout` separa ofertas de compra à esquerda e
  mochila real 6×2 à direita (`InventoryBox`, `InventoryLabel`, `InventorySlot`,
  `InventorySlotAt`), com hit testing compartilhado entre desenho e clique nas escalas
  320×200/480×270/800×600. Em `DemoGame.Commerce.cs`, ofertas contêm apenas produtos de
  compra; com cursor vazio, clique primário em slot ocupado/elegível vende imediatamente
  a pilha inteira; slot vazio ou rejeitado não gera operação econômica; rejeitados são
  esmaecidos e informam o motivo. O botão de ação é apenas de compra; navegação e
  rolagem de ofertas são independentes do inventário. Textos pt/en e chaves de
  `TitleKey` foram adicionados.
- **Proteção de input (`Game`, `NEW` em `CommerceInputGuard`):** cooldown padrão de
  180 ms, configurável, aplicado a compras e vendas na camada de UI/input para impedir
  clique duplo/callback repetido; não é uma duração oficial de Stardew Valley, não
  altera a regra econômica e não bloqueia hover, rolagem ou navegação. O mesmo clique
  físico é consumido por um único caminho no update do modal.
- **Engine — KEEP:** `ItemContainer`, `ContainerTransaction`, `ContainerCursor` e
  `IContainerPolicy` já forneciam as primitivas genéricas necessárias. Nenhuma regra de
  comerciante, moeda, preço, elegibilidade ou venda foi movida para a Engine, que
  continua sem referenciar `CCChaos.Game`.
- **Testes:** novo `CommerceDirectSaleTests` (11 fatos: venda de pilha inteira e
  quantidade 1, qualidades/preços, política por comerciante incluindo `farm.itinerant`,
  rejeições sem mutação, limite de ouro, idempotência/revisão obsoleta, sessão de
  compra/cursor/devolução atômica e cooldown), novo fato de layout dividido nas três
  resoluções e round-trip de save/load da venda por slot sem fila de remessa e com
  replay idempotente. Total: **1.813/1.813** testes em Debug e Release (15 casos novos
  sobre o baseline 1.798), 0 falhas/0 skips.
- **Verificação real:** builds Debug e Release 0 warnings/0 erros; `--validate-content
  src/CCChaos.Game` Release 0 erros/0 avisos; smoke Release isolado de 180 frames exit 0
  (`240 updates, 180 frames`, descarte limpo, recursos de cena 0); captura histórica
  `--phase29b-capture` isolada exit 0 (8 PNGs, `156 updates, 8 frames`); `git diff
  --check` limpo. Logs em `/tmp/opencode/commerce-*.log`; diretórios temporários
  removidos; nenhum save pessoal acessado.
- **Limites:** não existe modo de captura específico do comércio; a nova UI não teve
  captura runtime nem inspeção visual/manual nesta entrega (`NOT VERIFIED`), assim como
  input físico, áudio e gamepad (ausente no repositório). `DemoGame`/`DemoScene` não são
  instanciados nos testes headless; Windows/Android não verificados. Sem operações Git
  mutáveis (sem stage/commit/tag/push) e sem arte nova; a situação da Fase 29-B e da
  Fase 30 permanece inalterada.

## Fase 30 — arte provisória original, capturas e evidências do Gate N (25/12/2026)

Atendendo ao pedido explícito do proprietário (“crie as pixel arts necessária,
concluindo o gate N”), foram criadas as pixel arts provisórias originais da pesca e as
evidências runtime do gate N, sob a política D104 e registradas na D105. A Fase 30
continuava **não aceita** naquele momento (aceita em 26/12/2026, tag `phase-30`): o gate N tem os entregáveis do agente concluídos, mas a
aprovação estética/manual do proprietário permanece `NOT VERIFIED` e a arte final segue
`BLOCKED_OWNER_ASSET`; o gate E permanece `PARTIAL`.

- **Atlas provisório:** `src/CCChaos.Game/Content/Sprites/Fishing/FishingIcons.png`,
  128×64 RGBA, 8×4 células 16×16 (32 frames), 30 ícones originais em 0–29
  (`bambooRod`…`ancientCoin`, os 30 itens de pesca), frames 30–31 vazios, 224 cores
  opacas, alfa binário, SHA-256
  `8a7cd95426c1adb316906e479b104ef4a2b2c09152ea1f2432b9ffd3d0d9ef23`; fonte
  reproduzível em `docs/phases/30/art/generate_fishing_icons.py` (reexecução verificada
  byte-idêntica) e preview nearest-neighbor 8× em
  `docs/phases/30/art/FishingIcons_preview_8x.png`; manifesto `assets.json` com id
  `sprite.fishing.icons`, estado `provisional`, consumidor `runtime`. Nenhum atlas
  autoral existente foi alterado (`Phase28Icons.png` preservado) e os geradores
  históricos de `scripts/art/` não foram executados.
- **Integração Engine × Game:** Engine **KEEP** (nenhuma alteração nesta etapa); Game
  **NEW/EXTEND**: `FishingIconAtlas` (contrato 16/8/4/32/30/128×64), `iconTextureAsset`
  opcional por item em `items.json`/`ItemCatalog`/`FarmingAssets.GetIconTexture/GetIconCell`
  (global de farming mantido; pesca usa `Sprites/Fishing/FishingIcons` + `iconFrame`
  0–29 + `atlasFrame:-1`), `ContentValidator` com `AssetUsage.FishingIconAtlas` e erro
  de dimensão 128×64, consumo em hotbar, inventário/coleção, remessa e HUD/minijogo.
  `FarmingAssets` carrega/valida ambos os atlas; `Dispose` continua descartando só
  `PlantTexture`.
- **Capturas runtime:** novo modo opt-in `--phase30-capture <dir absoluto novo/vazio>`
  (modelado em `--phase29b-capture`, save temporário isolado, conflitos com todos os
  outros modos, fixtures reais, clock pausado) gerou **8 PNGs reais** em
  `docs/phases/30/captures/` (README próprio): HUD espera no Grande Lago, HUD mordida
  no Lago Leste, minijogo com `bass`+tesouro em 960×540, inventário 100% com 12 itens
  de pesca, Coleções→Peixes 100%, inventário UI 150%, Coleções→Peixes UI 75% e
  minijogo `goldenKoi`+tesouro em 480×270. A primeira inspeção do agente encontrou
  sobreposição do cabeçalho genérico com resumo/linhas da coleção; o layout foi
  corrigido em `PlayerMenu.View.cs` (resumo em `body.Y+38`, linhas em `body.Y+50`) e a
  captura refeita em diretório novo. Execução final Release isolada: rc=0,
  `86 updates, 8 frames`, descarte limpo (`/tmp/opencode/phase30-capture-run-2.log`).
- **Testes adicionados/atualizados:** 3 fatos em `FishingTests` (layout do atlas,
  mapeamento único dos 30 itens, integridade PNG/alfa binário/frames 30–31 vazios/
  manifesto `provisional` via decoder PNG) e 2 fatos em `ContentValidatorTests`
  (atlas de pesca ausente e dimensão inválida, com fixture `bambooRod` e preço em
  `economy.json`); metadados também cobertos em `FarmingContentTests`/`ChestTests`.
- **Verificação real:** build Debug e Release 0 warnings/0 erros; **1.796/1.796**
  testes em Debug (`/tmp/opencode/phase30-capture-test-debug-2.log`) e **1.796/1.796**
  em Release (`/tmp/opencode/phase30-capture-test-release-2.log`); `--validate-content
  src/CCChaos.Game` 0 erros/0 avisos (`/tmp/opencode/phase30-capture-validate-content-2.log`);
  captura Release isolada rc=0 com 8 PNGs; smoke Release de 180 frames preservado
  (`/tmp/opencode/phase30-smoke2.log`). A revisão do agente sobre as capturas verificou
  ícones provisórios em hotbar/inventário/coleção nas escalas 100/150/75, HUDs de
  espera/mordida e minijogos com peixe/barra/tesouro; não houve validação manual de
  input físico, áudio ou transições.
- **Estado e limites:** `docs/ART_PRODUCTION.md`, `docs/ART_DIRECTION.md`,
  `docs/DECISIONS.md` (D105 e notas), `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, relatório/plano de testes/capturas da Fase 30,
  `README.md`, `docs/README.md` e roadmap atualizados. Sem operações Git mutáveis
  (sem stage/commit/tag/push), sem save pessoal tocado; **Fase 30 não aceita naquele momento** (aceita depois, tag `phase-30`; gate N
  `NOT VERIFIED` para aprovação estética do proprietário; Gate E `PARTIAL`; arte final
  `BLOCKED_OWNER_ASSET`); **Fase 31 não iniciada**.

## Política de pixels provisórios originais registrada (25/12/2026)

O proprietário autorizou que agentes criem pixels provisórios originais para as fases
em andamento, inclusive a Fase 30, mantendo a arte final sob sua autoria. A mudança
foi registrada sem criar arte nesta entrega:

- **Nova política (D104):** pixels provisórios só com autorização explícita da tarefa
  atual ou do proprietário; pixel art original, sem copiar/traçar/reutilizar sprites,
  mapas, personagens, composições ou paletas reconhecíveis de Stardew Valley ou de
  terceiros; respeitar dimensões, grades, margens, índices, âncoras, footprints, alfa
  binário e pipeline MGCB/JSON/TMJ/validador/testes; registrar proveniência/método,
  contrato, consumidores, SHA-256 quando aplicável e estado `provisional` no manifesto;
  não sobrescrever arte final do proprietário sem autorização explícita; aprovação
  estética final continua exclusiva do proprietário (`NOT VERIFIED` até revisão).
  Geradores históricos de `scripts/art/` continuam bloqueados.
- **Documentos atualizados:** `AGENTS.md` (§12 e §14), `docs/ART_PRODUCTION.md`
  (seção própria e situação da Fase 30), `docs/ART_DIRECTION.md` (política e
  procedimento para pixel provisório), `docs/DECISIONS.md` (D104 e nota em D103),
  relatório/plano de testes da Fase 30 e referências de estado em `README.md`,
  `docs/ARCHITECTURE.md` e `docs/GAME_DEVELOPMENT_GUIDE.md`.
- **Fase 30:** nenhum pixel provisório foi criado nesta entrega; os itens de pesca
  continuam `artless` com fallback textual e o gate N permanece `NOT VERIFIED` (arte
  final pendente do proprietário); gate E `PARTIAL`, fase não aceita naquele momento, sem
  commit/tag/push e Fase 31 não iniciada.
- **Verificação:** alteração somente documental; `git diff --check` limpo. Build,
  testes (1.791/1.791 Debug/Release), validação de conteúdo e smoke da Fase 30 não
  foram alterados por esta mudança e permanecem como evidência da entrega anterior.

## Fase 30 — Pesca (25/12/2026)

Implementada a Fase 30 — Pesca sobre a infraestrutura genérica da Engine, sem
operações Git mutáveis e sem arte nova. A fase **não está aceita**: o gate visual
permanece `NOT VERIFIED`/`BLOCKED_OWNER_ASSET` e a interação física gráfica não foi
validada manualmente (gate E `PARTIAL`). A Fase 31 **não foi iniciada**.

- **Objetivo e escopo:** pesca ativa com lançamento, espera, mordida, minijogo
  determinístico, captura/fuga/perfeito, tesouros, lixo/algas, qualidade/tamanho/
  raridade/coleção, equipamento (3 varas, 3 iscas, 2 acessórios), covos passivos,
  economia/lojas/remessas, save aditivo e transição diária; sem XP/profissões,
  culinária, fabricação, missões, amizade, tanques, museu, festivais, regiões novas
  ou peixes lendários/endgame.
- **Ownership Engine × Game:** Engine **EXTEND** em `DeterministicRandom`
  (`Restore`, `Derive`, `DeriveSeed`, `NextInt`, `NextDouble`, `NextBool`) e **NEW** em
  `HoldInputTracker<TAction>`, `FixedStepTimeline`, `SimulationPauseController<TDomain>`
  e `TileGridQuery` (`Analyze`, `Depth` borda=1, `CanPlace`), todos com testes
  Engine-only (`EngineSimulationInfrastructureTests`, 8 fatos) e call sites reais no
  Game; `ContainerTransaction` **KEEP** e reutilizado por `FishingTransaction`; relógio,
  save JSON, renderer e UI base **KEEP**. Game **NEW**: `Content/Data/fishing.json`
  (19 espécies, 2 regiões, 3 varas, 3 iscas, 2 acessórios, 5 perfis, covos, tesouros)
  e `Gameplay/Fishing/*` (catálogo/validação, encontro, minijogo, estado, persistência,
  transação, resolução de água). Game **EXTEND**: `ItemCatalog`/`Inventory`,
  `EconomyPricing`/comércio/remessa, `DemoSaveData`, `DayTransitionRunner`,
  `DemoScene`/`DemoGame`, menu/hotbar, `ContentValidator` e `TitleText`.
- **Regiões e catálogo:** `farm.lake` (âncora 16,58; 618 células) e `farm.eastPond`
  (âncora 83,49; 115 células), água tiles 17..24 do `Farm.tmj`; 12 peixes, 2 especiais
  (`moonfish`, `goldenKoi`), 3 lixos e 2 algas, filtros estritos por região,
  profundidade (min/max), estação, horário `[início,fim)` e clima; `SelectSpecies` sem
  fallback. Tesouros `sunkenChest` 60%`/`ancientCoin` 40%.
- **Minijogo e equipamento:** timestep fixo de 16 ms, perfis `smooth`/`mixed`/`dart`/
  `sink`/`rise`, dificuldade 1..10, `HoldInputTracker`, pausa do mundo apenas no
  minijogo via `SimulationPauseController<GamePauseDomain>`; tesouro descartado em fuga
  ou timeout; `Perfect` = zero passos perdidos. Varas `bambooRod` 120g, `fiberglassRod`
  840g, `carbonRod` 1900g; iscas `bait` 12g, `lureBait` 24g, `treasureBait` 50g;
  acessórios `bobber` 180g, `spinnerTackle` 280g; `crabPot` 240g.
- **Covos:** estados `Empty`/`Waiting`/`Ready`, máximo 64 covos e 8 pendências,
  `AdvanceDay` idempotente por dia, isca consumida uma vez, coleta transacional por
  `CheckAction`, remoção por `P`/`Delete` com rollback, round-trip e rejeição de
  estados incoerentes. Ajuste de balanço: chance 65→80%, `oldBoot` 12→6,
  `discardedCan` 8→4, `sunkenChest` 3→4 e `bass` peso 12 (primavera/outono), levando o
  líquido a 3,40–6,41 g/dia (retorno 37,5–70,7 dias).
- **Economia, coleção e save:** `economy.json`/`items.json` com 70 itens (8 categorias
  de pesca, itens artless com fallback textual); peixe com qualidade aceito em
  inventário, venda direta, remessa D+1 e liquidação idempotente; coleção com
  contagem, maior tamanho, melhor qualidade, primeira/última captura, região e método.
  `FishingSaveData` aditivo opcional (revisão `phase29-2` mantida, sem bump); saves
  legados e Fase 28/29 preservados. Peixe permanece em `other` no resumo noturno da
  29-B (`ShippingCategoryCatalog` não foi reaberto).
- **Balanceamento (§17, `FishingBalanceTests`):** controlador PD direto 740/800 vs
  atraso 48 ms 717/800; tempo médio direto 2,40 s (dif. 1) → 5,03 s (dif. 10); lixo+
  algas 31,3%; `lureBait` eleva o grupo-alvo; tesouro 28,2% → 40,2% com `treasureBait`;
  valor esperado por lançamento 19,47g (lago/primavera) a 41,54g (lago/verão) contra
  isca de 12g. Ciclos reais: 28 dias → ouro 1907, pesca estimada 1777 vs agricultura
  3660; 112 dias → ouro 8203, pesca estimada 9161 vs agricultura 6460, com compras de
  pesca 7108 vs agricultura 2560; 226/226 capturas, 58 perfeitas, 25 tesouros, covos
  91 coletas/42 peixes, quatro estações e todos os climas, ledger e save/load diário
  íntegros (logs `/tmp/opencode/phase30-cycle-metrics.log`).
- **Verificação:** builds Debug e Release 0 warnings/0 erros; testes **1.791/1.791**
  em Debug e **1.791/1.791** em Release (0 falhas/0 skips; baseline 1.747 + 44 novos
  fatos: 8 Engine-only + 21 `FishingTests` + 10 `FishingCoverageTests` + 2
  `FishingCycleSimulationTests` + 3 `FishingBalanceTests`); `--validate-content
  src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado de 180 frames: 1ª tentativa
  terminou em timeout (rc=124) sob throttling (~1 FPS, log preservado) e 2ª tentativa
  isolada terminou rc=0 (`207 updates, 180 frames`, descarte limpo, ~59,9 FPS). Sem
  capturas runtime da Fase 30 e sem validação manual/visual.
- **Arte e pendências:** itens de pesca `atlasFrame:-1`/`iconFrame:null` com fallback
  textual e HUD/minijogo em retângulos/texto existentes; nenhum PNG criado ou editado.
  Arte final e revisão visual/estética do proprietário `BLOCKED_OWNER_ASSET`/
  `NOT VERIFIED`; `DemoScene`/`DemoGame` não são instanciados em testes headless
  (exigem `GraphicsDevice`); gamepad ausente (N/A); Windows/Android não executados.
  Relatório e roteiro manual de 20 passos em `docs/phases/30/PHASE30_REPORT.md` e
  `docs/phases/30/PHASE30_TEST_PLAN.md`.
- **Git:** sem commit, tag, push ou qualquer operação mutável; alterações da Fase 30
  permanecem não commitadas. Próximo passo permitido: revisão/aceite do proprietário e
  fornecimento/aprovação de arte. **Fase 31 não iniciada.**

## Opção de apagar save na página de carregar (23/12/2026)

Atendendo ao pedido do proprietário, a opção **Arquivar** da lista de saves foi
substituída por **Apagar** com confirmação explícita:

- **Comportamento:** o botão da página de carregar rotula-se “Apagar”/“Delete” e abre
  uma confirmação com o nome da partida. Confirmar executa exclusão definitiva somente
  do `save.json` selecionado (`LocalProfiles.Delete`), sem criar diretório/cópia de
  arquivo, preservando arquivos vizinhos, preferências e os demais slots. Slots
  inválidos ou com identidade alterada desde a leitura da lista continuam recusados; o
  slot explícito (`--save-directory`) continua sem oferecer exclusão.
- **Interface/localização:** `TitlePage.Delete`, `TitleAction.DeleteSlot` e as chaves
  `TitleKey.Delete/DeletePrompt/DeleteFailed/Deleted` em pt-BR/en substituem as chaves
  de arquivamento; o roteiro de diagnóstico foi atualizado sem apagar o save exercitado.
- **Ownership:** **Engine KEEP** — exclusão é política do catálogo local do Game sobre
  o `JsonSaveStore` existente; nenhum contrato da Engine foi alterado.
- **Regressão:** testes de `TitleIntegrationTests` foram atualizados para verificar
  remoção do arquivo, ausência de `archive/`, preservação de vizinhos/preferências,
  recusa de slot explícito/inválido/symlink/identidade alterada e remoção de pasta vazia.
- **Verificação:** build Debug e Release 0 warnings/0 erros; testes **1.747/1.747**
  em Debug e **1.747/1.747** em Release (0 falhas/0 skips); `--validate-content
  src/CCChaos.Game` 0 erros/0 avisos; `git diff --check` limpo. Sem commit/tag/push;
  Fase 30 permanece **NOT STARTED / NOT AUTHORIZED**.

## Correção pós-relato da Fase 29-B — resumo não aparecia após dormir (23/12/2026)

O proprietário relatou “Eu acabei de dormir e não apareceu a tela”. Investigação
confirmou um defeito real introduzido pela 29-B no caminho de captura do save:

- **Causa:** `DemoGame.CaptureGameState` atribuía `ShippingSummary = _shippingSummary`
  mesmo quando `_shippingSummary` era `null` (início da partida ou sem resumo
  pendente). O init setter de `DemoSaveData.ShippingSummary` rejeita `null` explícito
  com `JsonException("O resumo da remessa presente não pode ser nulo.")` para manter
  o contrato de JSON inválido. No `./play` padrão (`--dev-tools`),
  `TryStartDayTransition` chama `CaptureDeveloperSnapshot` → `CaptureGameState` antes
  de gravar; a exceção era capturada e bloqueava a transição sem `WriteSave`,
  restaurando o fade sem publicar o resumo. F5 e snapshots DevTools também falhavam
  antes do primeiro resumo. A evidência runtime foi obtida em execução Debug isolada
  (`/tmp/opencode/repro29b-main.log`), que registrou a mensagem e deixou o sandbox sem
  save.
- **Correção:** `DemoGame.AttachOptionalShippingSummary(DemoSaveData, ShippingSummarySaveData?)`
  mantém o estado inalterado quando o resumo é `null` e só anexa o campo quando
  presente; `CaptureGameState` passou a usar o helper, preservando o contrato do DTO
  (ausência válida; `null` explícito em JSON continua inválido).
- **Regressão:** `ShippingSummaryTests.OptionalSummaryCaptureSkipsNullAndPreservesPendingSnapshot`
  cobre ausência sem lançar/sem campo no JSON e anexo `Pending` com round-trip.
- **Ownership:** **Engine KEEP** — nenhum mecanismo da Engine precisou mudar; o
  `JsonSaveStore` e o contrato de validação existentes já eram suficientes.
- **Verificação:** build Debug e Release 0 warnings/0 erros; testes **1.747/1.747**
  em Debug e **1.747/1.747** em Release; `--validate-content src/CCChaos.Game` 0
  erros/0 avisos; `git diff --check` limpo. Sem commit/tag/push; Fase 30 permanece
  **NOT STARTED / NOT AUTHORIZED**.

## Fase 29-B — Resumo Noturno de Remessas (22/12/2026)

Lote complementar isolado à Fase 29 aceita, executado sobre `main` / `918923d`
(tag `phase-29`), sem reabrir a Fase 29 e **sem mutações Git** (working tree mantém
as alterações 29-B não commitadas). A Fase 30 permanece **NOT STARTED / NOT
AUTHORIZED**.

- **Objetivo entregue:** após sono ou colapso e a transição canônica
  (`DayTransitionRunner`), o jogo exibe automaticamente um resumo noturno das
  remessas antes de devolver o controle. A UI apenas lê um snapshot imutável; o
  pagamento/liquidação D+1 e o ledger continuam no fluxo já existente. A visão geral
  lista categorias reais do CCChaos com ícone/total/expansão, data de apresentação e
  botão de confirmação; o detalhe mostra nome localizado, quantidade exibida uma vez,
  qualidade/variante, preço unitário efetivamente aplicado e total à direita. O
  layout é adaptativo (painel até 420×206 lógicas, sem esticar em telas grandes),
  paginado e com hit testing idêntico ao desenho; mouse, teclado e roda operam o
  modal, com bloqueio do gameplay atrás e sem duplo fechamento/avanço.
- **Ownership Engine × Game:** **Engine KEEP** — `ScrollWindow`, `MenuFocus`,
  `SimulationClock`, gate modal/input, `CompositeInputSource`, `JsonSaveStore` e o
  renderer foram auditados e já bastavam; nenhuma API recebeu tipos do CCChaos. No
  Game: `ShippingCategoryCatalog` (taxonomia determinística `crops`, `seeds`,
  `fertilizers`, `sprinklers`, `saplings`, `materials`, `other`; `other` só fallback;
  madeira/pedra/slime em `materials`), `ShippingSummaryReport` (projeção imutável que
  agrupa por item/qualidade/preço e reconcilia com o total persistido sem consultar
  preços atuais), `ShippingBin` estendido aditivamente (IDs, datas, categorias,
  `PresentationState Pending/Dismissed`, validação estrutural, `SellAll` categorizado
  e retry idempotente), `ShippingSummaryLayout` (geometria/hit testing),
  `DemoGame.Shipping` (UI/input/dispensa persistida), integração nos parciais do Game,
  `ShippingSummaryAtlas` + arte/conteúdo/validação/localização e o modo opt-in de
  captura `--phase29b-capture`.
- **Persistência e legado:** campos opcionais no save v1 (`SummaryId`,
  `ShipmentDate`, `PresentationDate`, `SettlementTransactionId`, `Categories`,
  `PresentationState`); `Day` segue como dia de apresentação, `ShipmentDate =
  max(0, day-1)`, `SummaryId = shipping-summary:{day}` e `SettlementTransactionId =
  shipping-payment:{day}`. `Pending` sobrevive a reload até a dispensa; `Dismissed` é
  persistido no fluxo normal de save, não paga/credita e fica oculto no reload. Saves
  legados sem metadados/categorias continuam válidos via fallback do catálogo.
- **Arte autorizada da 29-B:** `src/CCChaos.Game/Content/Sprites/UI/ShippingSummary.png`
  (128×64, 32 células 16×16, 22 cores, alfa binário, SHA-256
  `78ca4d92ed902d88460bb2fd231121343b12ad6978803f53867afd8e5887898a`), fonte editável
  `docs/phases/29b/art/generate_shipping_summary_atlas.py` (Python/Pillow, matrizes
  ASCII autorais, regeneração byte-idêntica verificada) e preview
  `docs/phases/29b/art/ShippingSummary_preview_8x.png`. Integrada via
  `Content.mgcb`, `assets.json` (`sprite.ui.shippingsummary`, state `provisional`) e
  `ContentValidator`; 14 chaves novas em pt-BR/en (250 por idioma) e fixture de
  conteúdo atualizado. Nenhum PNG/atlas autoral existente foi alterado.
- **Capturas runtime reais:** pacote Release com 8 PNGs em
  [`docs/phases/29b/captures/`](phases/29b/captures/README.md)
  (visão geral, detalhe de colheitas em duas páginas, 480×270, UI 150% em duas
  páginas e UI 75%, escalas 100/150/75), fixture dia 5 / “Primavera 6, ano 1”, 26
  pilhas, total **3118**, carteira 500→3618; modo de captura com save temporário
  isolado e sem anotações sobre o modal. Inspeção do agente confirmou “Confirmar”
  completo, sem clipping/sobreposição.
- **Verificação observada:** builds Debug e Release **0 warnings/0 erros**; testes
  **1.746/1.746** em Debug e **1.746/1.746** em Release (0 falhas/0 skips; baseline
  anterior 1.736); `--validate-content src/CCChaos.Game` **0 erros/0 avisos**; smoke
  Release isolado de 180 frames exit 0 (`239 updates, 180 frames`, descarte limpo);
  captura Release exit 0 (`91 updates, 8 frames`); `git diff --check` limpo. Logs
  temporários em `/tmp/opencode/phase29b_*.log`. Não provam input físico, gamepad,
  estética nem Windows/Android.
- **Limitações/NOT VERIFIED:** aprovação visual/manual e estética do proprietário
  `NOT VERIFIED` (atlas `provisional`); gamepad não existe no repositório
  (N/A/NOT VERIFIED); não há captura de modal vazio porque o produto não abre o
  resumo sem remessas com valor; Linux/DesktopGL apenas.
- **Documentação:** `docs/phases/29b/PHASE29B_REPORT.md`,
  `docs/phases/29b/PHASE29B_TEST_PLAN.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/DECISIONS.md` (D102),
  `docs/ART_PRODUCTION.md`, `docs/ART_DIRECTION.md`, `README.md` e `docs/README.md`.
  A Fase 29 e sua tag `phase-29` permanecem preservadas/aceitas; sem commit, tag ou
  push; **Fase 30 NOT STARTED / NOT AUTHORIZED**.

## Aceite formal da Fase 29 e tag `phase-29` (22/12/2026)

O proprietário declarou **"fase 29 aprovada"** em 22/12/2026 e autorizou criar a tag
da fase. O aceite formal encerra a condição `PARTIAL` da Fase 29, incluindo os ajustes
de arte/UI/NPC itinerante, a correção de colisão da TV da previsão, a extração Engine
(LOS, tooltip, RNG e scroll) e a documentação correspondente.

- **Git:** o conjunto aprovado foi consolidado em commit local sobre `fdc4218` e
  marcado com a tag anotada `phase-29`; sem push ou release. Commits e tags anteriores
  foram preservados.
- **Verificação observada antes do fechamento:** builds Debug/Release 0 warnings/0
  erros; **1.736/1.736** testes em Debug e Release (0 falhas/0 skips);
  `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado de 180
  frames exit 0 (`854 updates, 180 frames`, descarte limpo); `git diff --check` limpo.
  Logs em `/tmp/opencode/engine_extraction_*.log`. O smoke não prova colisão, visual ou
  áudio em runtime; execução Windows/Android continua não verificada.
- **Escopo:** nenhum sistema da Fase 30 foi iniciado. As seções históricas abaixo
  preservam o estado técnico anterior ao aceite formal.

## Extração Engine de LOS, tooltip, RNG e scroll (22/12/2026)

Após uma revisão somente leitura de `CCChaos.Engine` × `CCChaos.Game`, o proprietário
autorizou executar as correções apontadas rumo a uma engine mais completa. A mudança
permanece dentro da Fase 29 (`PARTIAL`; sem iniciar a Fase 30) e não altera saves,
conteúdo, mapas ou o comportamento de gameplay.

- **Linha de visão em grade (`MOVE/EXTEND` para `Engine.Collision`):**
  `TileCollision.HasLineOfSight(ICollisionSource, Vector2 from, Vector2 to, bool
  allowSolidTarget = false)` e a sobrecarga `TileMap` percorrem as células cruzadas pelo
  segmento (DDA/Bresenham, inclusive junto aos cantos), rejeitando origem sólida e
  células intermediárias; `allowSolidTarget` permite atingir uma célula-alvo sólida
  (usado pela previsão/TV), mas valida que o alvo está dentro da grade. Foram adicionadas
  validações de fonte nula, coordenadas não finitas e dimensões de tile/mapa inválidas.
  O método foi removido de `CombatActionExecutor` e substituído por chamadas diretas em
  combate, `ArenaVisit`, `DemoScene` (inclusive a previsão) e testes. A Engine não
  conhece combate, itens ou cenas; o Game mantém a política de alvo sólido permitido.
- **Geometria de tooltip (`MOVE` para `Engine.UI`):** `DemoTooltipPlacement` virou
  `CCChaos.Engine.UI.TooltipPlacement` (`public static`, mesmas assinaturas e validações
  de `Calculate`/`CalculateAbove`, margem 4). `DemoTooltipView` e `PlayerMenu.View`
  passaram a consumir a API da Engine; o arquivo do Game foi removido.
- **RNG determinístico (`EXTEND`/reuso):** `DeterministicRandom.NextSingle()` foi
  adicionado (float em `[0,1)` com 24 bits, derivado de `NextUInt64`). `SceneEffects`
  deixou o xorshift local e passou a usar `DeterministicRandom` com a mesma seed
  (`0x127CB31D`) para partículas e clima. O teste de atmosfera que comparava posições
  com 3 casas foi ajustado para tolerância absoluta de `0.001` porque a nova sequência
  muda um arredondamento de borda em ~3e-5; o comportamento visual é equivalente.
- **Scroll do painel de desenvolvedor (reuso):** `DeveloperPanelState` delega
  `ScrollOffset`, `Reveal` e clamp a `Engine.UI.ScrollWindow`, preservando a API pública
  e as chamadas existentes do `DemoGame.DeveloperTools`; `Open`/`SelectPage` resetam a
  janela. Nenhuma regra de snapshot, página ou avanço de dia mudou.
- **Mantido no Game (`KEEP`):** `ContentValidationReport`/`ContentValidationCommand`
  seguem no Game por não haver segundo consumidor real; layouts de HUD/menus, regras de
  combate/recursos/economia, agenda de NPCs, perfis, saves e o painel de desenvolvedor
  continuam sendo política do jogo. A Engine não referencia o Game.
- **Testes:** novo `TileCollisionLineOfSightTests` (7 casos, somente Engine),
  `TooltipPlacementTests` (10 casos puros, somente Engine), 3 testes de integração de
  layout em `TooltipPlacementLayoutTests`, `NextSingle` em
  `DeterministicRandomContractTests` e 2 testes de foco/scroll em
  `DeveloperPanelStateTests`.
- **Verificação observada:** build Debug 0 warnings/0 erros; **1.736/1.736** testes
  em Debug; build Release 0 warnings/0 erros; **1.736/1.736** testes em Release (0
  falhas/0 skips); `--validate-content src/CCChaos.Game` 0 erros/0 avisos; smoke Release
  isolado com 180 frames exit 0 (`854 updates, 180 frames`, descarte limpo
  `cenas=0; texturas=0; entidades=0; iluminação=0`); `git diff --check` limpo. Logs em
  `/tmp/opencode/engine_extraction_*.log`. O smoke não prova colisão, visual ou áudio em
  runtime; o aceite visual/manual e o teste Windows/Android permanecem `NOT VERIFIED`.
  Fase 29 segue `PARTIAL`; sem commit, tag ou push; Fase 30 `NOT STARTED / NOT AUTHORIZED`.

## Ajustes da Fase 29: arte do armazém/previsão, modal comercial e itinerante (22/12/2026)

A pedido do proprietário, ainda na Fase 29 (`PARTIAL`, sem Fase 30), foram feitos três
ajustes: refinamento autorizado de duas artes, correção do modal comercial sem itens e
mudança do comerciante itinerante para um NPC real na Fazenda.

- **Arte autorizada pelo proprietário:** o recorte `rack` (armazém) em
  `Content/Sprites/Objects/Props.png` `(0,112,32,16)` virou uma lojinha rural original
  (16 cores opacas + transparência, alfa binário, bbox `(1,0,31,16)`, SHA-256 do arquivo
  `a9cccc12e6a27a85c59b3521b1e53a684f7d4505b29db8bb318e6be55c10c497`); o frame
  `ForecastBoard` em `Content/Sprites/Effects/Atmosphere.png` `(128,0,16,16)` virou uma
  TV CRT retrô com a previsão na tela (12 cores opacas + transparência, alfa binário,
  bbox `(1,0,15,16)`, SHA-256 do arquivo
  `ee212aacbe9aa8b212443838529ebca371d1b4a9cb2b061a99bfc12e76c3f2f0`). Dimensões,
  crops, footprints e o restante dos atlas foram preservados; nenhuma outra arte foi
  tocada e nenhum gerador bloqueado foi executado. Exceções registradas em
  `docs/ART_PRODUCTION.md`; aprovação estética segue `NOT VERIFIED`.
- **Botão \"Fechar\" duplicado no modal comercial:** a causa era `DrawCommerce` exibir
  sempre o botão `Action` e usar `TitleKey.CommerceClose` como rótulo quando não havia
  entrada selecionada (vizinho sem itens ou itinerante fechado/sem oferta). Foi adicionada
  `CommerceMenuLayout.HasAction`; desenho, clique e `ExecuteCommerceAction` só reagem à
  ação quando há entrada selecionada, e o rótulo de ação nunca é `CommerceClose`. O X
  superior e o `FooterClose` continuam fechando o modal; sem seleção, o modal vazio mostra
  o status e a mensagem de indisponível, sem segundo \"Fechar\" nem feedback enganoso.
  (Atualização 26/12/2026: `HasAction`, `Action` e `ExecuteCommerceAction` foram
  removidos junto com os controles de quantidade/ação na compra por clique/repetição;
  ver a seção de comércio no topo.)
- **Comerciante itinerante (`farm.itinerant`):** deixou de ser a mesa `table.farmhouse`
  dentro da casa; agora é o NPC Tiled `farm.itinerant` na Fazenda em `(48,18)`
  (px `768,288`), com `patrolDistance=32`, `patrolSpeed=12`, `commerceId=farm.itinerant`,
  agenda em `schedules.json` (06:00/18:00 `(48,18)`, 10:00 `(54,18)`, 14:00 `(46,18)`),
  diálogo em `dialogue.json` e nome no Social via `TitleKey.MenuNpcItinerant`
  (\"Comerciante Itinerante\"/\"Traveling merchant\"). A mesa da casa permanece apenas
  decorativa (sem `commerceId`). `commerce.json` aponta `mapId=farm` /
  `pointId=farm.itinerant`; o atendimento continua só sextas/domingos 08:00–20:00, com
  ofertas determinísticas persistidas, estoque 2 e limite 1. Fora desses dias/horários o
  modal abre fechado sem o botão duplicado. Engine **KEEP**: nenhum arquivo da Engine foi
  alterado; roster, agenda/BFS, patrulha, diálogo, comércio, UI, save e migração
  reutilizaram mecanismos existentes.
- **Revisão e save:** `Farm.tmj` e `DemoSaveData.CurrentContentRevision` passaram a
  `phase29-2`. `SaveMigrationGuard` aceita `phase29-2` (atual), `phase29-1` e `phase25-1`
  anteriores (todos exigem baús) e legado `null`; `MigrateContentRevision` adiciona
  somente `farm.itinerant` ausente em `phase29-1`, adiciona `farm.traveler` e
  `farm.itinerant` ausentes em `phase25-1`, preserva estados existentes e promove a
  revisão; não sintetiza NPCs anteriores ausentes (`farm.neighbor` continua obrigatório).
- **Verificação:** build Debug 0 warnings/0 erros; **1.724/1.724** testes em Debug e
  Release (0 falhas/0 skips); build Release 0 warnings/0 erros; `--validate-content
  src/CCChaos.Game` 0 erros/0 avisos; smoke Release isolado com 180 frames exit 0 (`236
  updates, 180 frames`, descarte limpo, 4 entidades na cena Fazenda). Logs em
  `/tmp/opencode/task29_*.log`. A revisão visual/manual do proprietário, inclusive das
  duas artes refinadas e dos modais, permanece `NOT VERIFIED`; sem teste Windows/Android;
  sem commit, tag ou push.

## Segundo NPC interativo: viajante da estrada (22/12/2026)

A pedido do proprietário, a Fazenda ganhou um segundo NPC interativo, `farm.traveler`, sem
comércio e com diálogo próprio; `farm.neighbor`/`farm.buyer` foi preservado. A mudança
permanece dentro da Fase 29 (`PARTIAL`, aceite visual/manual pendente); a Fase 30 não foi
iniciada nem autorizada.

- **Conteúdo:** `Farm.tmj` recebeu o objeto Tiled `traveler` (id 19, point em `(88,18)`,
  `entityId=farm.traveler`, `patrolDistance=32`, `patrolSpeed=12`,
  `dialogueId=farm.traveler`, sem `commerceId`) e passou a `contentRevision=phase29-1`;
  `Content/Data/schedules.json` ganhou a rotina de `farm.traveler` (06:00/18:00 em
  `(88,18)`, 10:00 em `(84,18)`, 14:00 em `(88,21)`); `dialogue.json` ganhou
  `farm.traveler` ("Viajante da estrada", 4 falas originais). `title-text.json`/`TitleKey`
  e o Social do `PlayerMenu` mostram "Viajante da Estrada" (en: "Road traveler").
- **Engine — KEEP:** roster, agenda/BFS, diálogo, patrulha, proteção de posicionamento e
  save store existentes bastaram; nenhuma API da Engine foi alterada.
- **Save/migração:** `DemoSaveData.CurrentContentRevision` passou a `phase29-1` (anterior
  `phase25-1`); `SaveMigrationGuard` aceita legado `null` e a revisão anterior com baús, e
  rejeita revisão desconhecida. `MigrateContentRevision` reconcilia apenas `farm.traveler`
  ausente em saves `phase25-1` na posição autorada, preservando os estados existentes;
  `farm.neighbor` ausente continua sendo erro de validação. `DemoGame.RestoreLoadedData`
  aplica a migração antes de `Validate`.
- **Arte:** nenhuma arte nova ou editada; o NPC reutiliza o sprite/tint existente de
  `PlayerAssets` (limitação visual conhecida, sem sprite dedicado).
- **Verificação:** builds Debug/Release exit 0, 0 warnings/erros; **1.721/1.721** testes em
  Debug e Release, 0 falhas/skips; `--validate-content src/CCChaos.Game` 0 erros/0 avisos;
  smoke Release isolado com 180 frames terminou com exit 0 (`203 updates, 180 frames`,
  descarte limpo). Aceite visual/manual do NPC e dos textos permanece `NOT VERIFIED`; sem
  teste Windows/Android; sem commit, tag ou push nesta alteração.

## Build de distribuição 0.2.9 (21/12/2026)

A pedido do proprietário, a identidade central em `Directory.Build.props` foi atualizada de
`0.2.7.2` para **`0.2.9`** (`Version`, `PackageVersion`, `AssemblyVersion`, `FileVersion`,
`InformationalVersion`), junto do literal do painel Developer Tools e das referências de
versão no `README.md`. O verificador de pacote passou a conferir `Content/Data/*.json` no
layout atual do publish (antes aceitava apenas `Data/` na raiz). Builds Debug/Release e a
suíte .NET passaram (1719/1719 em ambas, 0 warnings/erros); os 7 testes Python do pipeline
passaram; o binário Linux extraído reportou `CCChaos.Game 0.2.9 (linux-x64, ...)` e o
`--validate-content` dos pacotes Linux/Windows retornou 0 erros/0 avisos.

Artefatos em `artifacts/release/0.2.9/` (gerados por
`scripts/publish.sh --version 0.2.9 --target both`, base `6233aa3` + alterações de versão
na árvore, runtime 10.0.14, SDK 10.0.403): `CCChaos-0.2.9-linux-x64.tar.gz` (SHA-256
`61839be4843e4638c485ab2a18e14282ccb8376fbacab6912bd3b23a76eefb6f`),
`CCChaos-0.2.9-win-x64.zip` (SHA-256
`14f9a02ee931e8dc512b7cb376586948f41027670ff83eeb62ebc3d55d9b9a78`) e `SHA256SUMS`.
O smoke isolado do binário Linux publicado terminou com código 0 (`255 updates, 180
frames`, descarte limpo, sem save). Windows foi empacotado e validado estruturalmente, não
executado. Sem commit, tag ou push dessas alterações de versão.

## Fase 29 — Economia, remessas e comércio (21/12/2026)

A Fase 29 foi implementada e verificada tecnicamente até o Lote H e consolidada em
commit local em 21/12/2026, a pedido explícito do proprietário (sem tag ou push).
**Status do relatório: PARTIAL** — todos os critérios técnicos verificáveis
passaram; o aceite visual/manual do proprietário permanece `NOT VERIFIED` e não há captura
nova da UI desta fase. A Fase 28 foi aceita pelo proprietário em 18/12/2026 (`phase-28`,
HEAD `4581f34`); a Fase 30 continua **NOT STARTED / NOT AUTHORIZED**. Relatório completo em
[`docs/phases/29/PHASE29_REPORT.md`](phases/29/PHASE29_REPORT.md).

### Ownership e implementação

- **Engine — EXTEND:** `ContainerTransaction` em `Containers/ContainerTransfer.cs` e
  `ItemContainer.cs` (plano, revisão esperada, validação e commit atômico único), usado por
  `ChestSession`, `EconomyTrading` e `CommerceService`, com 9 testes de contrato Engine-only.
  **Engine — NEW:** `DeterministicRandom` (`Randomness/DeterministicRandom.cs`, SplitMix64,
  seed padrão `0x9E3779B97F4A7C15`, seed zero normalizado, `NextBounded` estrito), testado
  apenas em `CCChaos.Engine.Contracts.Tests`. A Engine não referencia o Game nem contém
  regras de dinheiro, itens, preços, lojas ou remessas.
- **Game — economia:** `EconomyPricing`/`economy.json` (40 itens estritos; compra base×200%,
  venda base×qualidade, piso 1 por etapa, limite de ouro `int.MaxValue`), `Wallet` imutável
  (500g iniciais, ledger de 64 lançamentos/256 chaves de idempotência, `LifetimeEarnings` =
  vendas diretas + pagamentos de remessa, nunca negativo/overflow) e `EconomyTrading` atômico.
- **Game — comércio:** `CommerceCatalog`/`commerce.json`, `CommerceState` e `CommerceService`
  com três comércios autorados: `farm.store` (Armazém da Fazenda em `rack.farm`, 06–18h,
  fechado domingos, estoque diário/limites e `wood` infinito), `farm.buyer` (NPC
  `farm.neighbor`, 06–20h, aceita produção + madeira/pedra/gosma) e `farm.itinerant`
  (mesa `table.farmhouse`, 08–20h, dias `day%7` 4/6, pool de 10 itens, 3 ofertas
  determinísticas persistidas, estoque 2, máximo 1, preço 120–300%). Horário `[start,end)`,
  virada de meia-noite, dias/estações/anos, flags de desbloqueio, estoque e aceitação são
  validados antes de preparar a transação; `CommercePlan.Commit` revalida revisões e devolve
  `StaleState` sem mutação parcial; repetição devolve `Duplicate`.
- **Game — remessa:** `ShippingBin`/`ShippingSession` preservam lista ordenada sem slots
  fixos, retirada apenas do último grupo homogêneo no mesmo dia, envios antigos pendentes
  e irrecuperáveis, preço fixado, venda noturna agregada em `Int128`, pagamento D+1 com chave
  `shipping-payment:{day}`, resumo persistido com dia, itens, total, saldo antes/depois e
  vendas diretas do dia anterior, sem duplicar em retry/reload. `DayTransitionRunner` aplica
  `SellAll`, `Restock` e `EnsureItinerantOffer` no candidato e só publica após validação/gravação.
- **Game — UI:** o HUD de dinheiro fica no topo direito abaixo do relógio/calendário e
  mostra apenas `{0}g` (`DemoHudLayout.GetPlayerGoldBounds`); o menu de inventário mostra
  fazenda, saldo atual e data no canto inferior direito, sem Pendente/Ganhos; modais de loja,
  comprador, comerciante e remessa/resumo usam `CommerceMenuLayout`, `ShippingMenuLayout` e
  `ShippingSummaryLayout` puros para desenho e hit testing. Chaves de `title-text.json`
  preservadas, apenas formatos/valores ajustados em pt-BR/en.
- **Game — save e conteúdo:** `DemoSaveData` mantém envelope v1 e aceita campos opcionais
  `Wallet`, `ShippingBin`, `ShippingSummary` e `Commerce` (ausência restaura padrões; `null`
  explícito inválido; saves D095/D096 migrados). `ContentValidator` valida `economy.json`,
  `commerce.json` e bindings `commerceId` em `Farm.tmj`/`Farmhouse.tmj` via `MapAssets`.
  Nenhuma arte nova foi gerada/editada; PNGs de referência removidos pelo proprietário não
  foram restaurados.

### Verificações reais

- **Builds Debug e Release:** exit 0, 0 warnings, 0 erros.
- **Testes:** **1719/1719** em Debug e **1719/1719** em Release, 0 falhas, 0 skips.
- **Ciclos econômicos:** `EconomyCycleSimulationTests` (2/2, ~2,5 s) com save/load real e
  auditoria contábil. 28 dias: dia 28 Verão ano 1, ouro 3774, ganhos 3938, compras 664 (5),
  vendas diretas 288 (3), remessas 3650 (12 dias), depósitos 15, colheitas 80, frutos 0,
  perdas 0, ledger 36/36, revisão 36, `cropA:8`/`cropB:72`. 112 dias: dia 112 Primavera ano 2,
  ouro 19591, ganhos 20139, compras 1048 (6), vendas diretas 2305 (15), remessas 17834
  (53 dias), depósitos 67, colheitas 367, frutos 36 (14 coletas), perdas 12, ledger 64/141,
  revisão 141, `cropA:3`/`cropB:364`. Identidades: `500-664+288+3650=3774` e
  `500-1048+2305+17834=19591`.
- **Validação de conteúdo Release:** `--validate-content src/CCChaos.Game` → 0 erros,
  0 avisos, exit 0 (`/tmp/opencode/phase29_validate_content.log`).
- **Smoke Release isolado:** `/tmp/opencode/ccchaos-29-smoke-6bRCC1` com `SDL_AUDIODRIVER=dummy`
  e `--frames 180` → exit 0, `257 updates, 180 frames`, descarte limpo; não prova visual,
  áudio nem FPS estáveis (`/tmp/opencode/phase29_smoke_release.log`).

### Documentação e pendências

Atualizados `docs/phases/29/PHASE29_REPORT.md`, `docs/ARCHITECTURE.md`,
`docs/GAME_DEVELOPMENT_GUIDE.md`, `README.md`, `docs/DECISIONS.md` (D097), este arquivo e o
roadmap. As alterações da Fase 29 foram consolidadas em commit local em 21/12/2026, a
pedido do proprietário, sem tag ou push (`git diff --check` exit 0 antes do commit); os PNGs de referência `CCChaos_Farm_Map_Current_Minimap_Reference.png`
e `CCChaos_Farm_Map_Current_Screen_Reference.png` permanecem ausentes. **Pendente:** aceite
visual/manual do proprietário (HUD, inventário, lojas, comprador, itinerante, erros,
remessa/resumo e save/load em sessão real); sem teste Windows/Android; arte final da Fase 28
e aprovação estética D096 continuam do proprietário. **Próximo passo permitido:** revisão e
aceite do proprietário ou correções por ele autorizadas; Fase 30 não autorizada.

## Correção de retirada, contagem, posição e arte da caixa de remessa — 20/12/2026 (D096)

O proprietário rejeitou a estética da primeira pixel art da caixa de remessa e pediu uma
nova arte inspirada na caixa de Stardew Valley, além de quatro ajustes de jogo: somente o
último grupo/tipo enviado pode ser retirado no mesmo dia, os envios anteriores continuam
pendentes para venda mas ficam irrecuperáveis, a caixa de remessa ocupa o lugar atual da
caixa de ferramentas com a caixa de ferramentas à sua esquerda, e o slot de remessa mostra
a quantidade acumulada ao enviar itens de um em um. Esta correção substitui os pontos
correspondentes do registro D095 abaixo; o restante do Lote D permanece válido.

### Comportamento e ownership

- **Game — EXTEND:** `ShippingBin` mantém a lista ordenada de envios e um contador
  `_retrievableCount` para o sufixo final recuperável (mesmo `ItemId` e qualidade). Se não
  há grupo recuperável (0), um novo envio abre um grupo novo e bloqueia todos os anteriores;
  o mesmo item/qualidade do grupo atual apenas o estende. `LastItem` agrega as quantidades
  desse sufixo ou retorna nulo quando count 0, mesmo havendo envios antigos armazenados;
  `PrepareAppend`/`PrepareRemoveLast`/`Publish(ShippingBinState)` publicam itens e contador
  atomicamente. `RetrieveLast` devolve o grupo inteiro somente se couber no inventário;
  retirar o grupo zera o contador e não torna recuperável nenhum envio anterior.
  `HasUnretrievableItems` sinaliza antigos bloqueados; `SellAll` continua vendendo todos os
  pendentes, sem alterar as origens.
- **Contagem visual:** o slot/tooltip de remessa usam o `LastItem` agregado. Em
  `PlayerMenu.View.DrawMenuItem`, quantidades acima da tabela `MenuNumbers` (999) usam
  fallback por `CultureInfo.InvariantCulture`, evitando exceção com grupos grandes. O modal
  mostra os avisos/hints de envios antigos irrecuperáveis.
- **Save:** `ShippingBinSaveData.RetrievableCount` (`int?`) preserva o bloqueio após
  retirada/F5/F9; `Capture` sempre grava o campo, inclusive 0. Saves D095 sem o campo
  inferem o sufixo final homogêneo como recuperável (ou 0 se vazios). `Restore` rejeita
  `null` explícito, contagem negativa/acima das entradas, sufixo não homogêneo, mistura com
  `Slots` e `Slots` legado com contador explícito; a migração dos 36 slots antigos continua.
- **Engine — KEEP:** `ContainerTransaction`, `Inventory.PublishMenuEdit`, `JsonSaveStore` e
  `SimulationClock` foram reutilizados sem nova API; a política de agrupamento/retirada é
  específica do Game.

### Mapa e arte

- `Content/Maps/Farm.tmj`: `shippingBin` (`shipping.farm`/`farmhouse.shipping`) foi para
  `x=1184,y=272` (32×16, tiles 74–75,17; antes ocupava o tile 87,12) e `toolRack`
  (`rack.farm`) foi para `x=1152,y=272` (32×16, tiles 72–73,17). A camada `Obstacles` tem
  **85 células sólidas**: 72,17 e 73,17 passaram a sólidas, 74,17 e 75,17 permanecem
  sólidas e 87,12 foi liberada; o baú em `(84,12)` permanece. `props.json` usa para
  `shippingBin` crop `(32,112,32,32)`, footprint 32×16 e offset visual `(0,-16)`; `rack`
  permanece inalterado. `FarmMapTests` e `ContentStructureTests` cobrem posições,
  `FindPropAt`, colisões e contagem de sólidos.
- `Props.png`: o recorte `(32,112,32,32)` foi refeito com uma caixa de madeira aberta
  original, 32×32, 11 cores opacas + transparência, alfa binário e bbox `(2,3,30,30)`,
  com abertura escura em perspectiva, borda iluminada, tábuas, ferragens/cantoneiras
  metálicas e rebites; paleta própria, sem copiar pixels, composição ou paleta reconhecível
  de Stardew Valley e sem executar geradores bloqueados de `scripts/art/`. O restante do
  atlas foi preservado. `docs/ART_PRODUCTION.md` registra a exceção; `assets.json` mantém
  `sprite.objects.props` como `provisional` e a aprovação estética segue do proprietário.
- Previews de inspeção: `/tmp/opencode/shipping-d096-preview.png` (ampliação nearest) e
  `/tmp/opencode/props-atlas-after-d096.png`; a caixa de madeira é legível no atlas.

### Verificações reais

- Builds Debug e Release (`--no-restore -m:1`): exit 0, 0 warnings/0 erros.
- Testes Debug e Release (`dotnet test --solution CCChaos.sln -c Debug/Release --no-build`):
  **1.616/1.616** passaram, 0 falhas/skips. Novos/ajustados em `ShippingSessionTests`,
  `ShippingBinTests`, `ShippingStorageMigrationTests`, `ShippingPersistenceTests`,
  `FarmMapTests` e `ContentStructureTests`.
- `--validate-content src/CCChaos.Game` em Release: 0 erros/0 avisos.
- Smoke Release isolado (`/tmp/opencode/ccchaos-d096-smoke-1797757714`, 180 frames):
  exit 0, `239 updates, 180 frames`, descarte de cena/texturas/entidades 0/0/0 e iluminação
  0; sem prova de 60 FPS estáveis.
- Captura Release isolada (`/tmp/opencode/ccchaos-d096-capture-1797757751`): exit 0, 15
  PNGs, `147 updates, 15 frames`, descarte 0/0/0 e iluminação 0. **Limitação:** nenhum dos
  15 quadros fixos enquadrou a caixa de remessa, portanto a captura não comprova
  visualmente a nova posição; a arte/atlas foram inspecionados por preview ampliado e a
  posição é coberta pelos testes de mapa/conteúdo. Uma tentativa extra de screenshot via
  execução normal/`import` X não gerou artefato e não deixou processo gráfico rodando.

## Correção funcional e visual da caixa de remessa — 18/12/2026

O proprietário rejeitou a interface de 36 slots do primeiro Lote D e pediu o fluxo da
caixa de remessa de Stardew Valley, além de uma pixel art própria. Esta seção substitui
as decisões de UI/armazenamento fixo do Lote D abaixo; venda noturna, carteira, resumo,
local no mapa e transação diária permanecem.

### Comportamento e ownership

- A página [Shipping da Stardew Valley Wiki](https://stardewvalleywiki.com/Shipping),
  consultada em 18/12/2026, documenta usar a caixa para abrir o inventário e clicar
  numa pilha para enviá-la; a alternativa é clicar na caixa com o item selecionado.
  O pagamento chega após dormir; no mesmo dia somente o último envio pode ser retirado.
- **Game — EXTEND:** `ShippingBin` agora mantém envios em ordem, sem grade nem limite de
  36 entradas. `ShippingSession` envia uma unidade com clique direito ou a pilha inteira
  com clique esquerdo, confirma revisão do inventário antes de publicar ambas as
  alterações, e retorna somente a última pilha quando o inventário consegue recebê-la.
  A interface mostra o inventário e uma única posição para o último envio; não usa
  transferência por cursor nem botão de organizar.
- **Save:** `ShippingBinSaveData.Items` grava a lista atual. `Restore` converte saves
  locais da implementação anterior (`Slots` de 36 posições) para a lista ordenada,
  preservando a ordem das posições ocupadas. O envelope v1 não muda; F5/F9, retry e
  pagamento da transição continuam transacionais.
- **Engine — KEEP:** `ContainerTransaction`, `Inventory.PublishMenuEdit`, `JsonSaveStore`
  e `SimulationClock` permanecem suficientes. A política de envio/retirada é própria do
  Game; a sessão de baú não precisa mais do filtro `canStore` introduzido para o modelo
  antigo e voltou ao contrato anterior.

### Pixel art

`Props.png` recebeu no recorte antes transparente `(32,112,32,32)` uma caixa de madeira
aberta, com carga geométrica, ferragens e marca de folha original do projeto. O sprite
tem 32×32 pixels, 14 cores opacas e transparência binária; foi rasterizado por um script
Python em coordenadas inteiras, sem filtragem, suavização ou redimensionamento. O crop
`shippingBin` usa footprint 16×16 e offset visual `(-8,-16)`. O objeto foi posicionado em
`(87,12)` (px `1392,192`), com célula sólida correspondente, para o sprite 32×32 não
sobrepor o baú em `(84,12)` nem a fachada; a captura runtime confirmou o resultado. O
pedido do proprietário autoriza esta exceção específica; nenhum sprite de Stardew Valley
foi copiado. A revisão estética final ainda é do proprietário.

### Estado das verificações

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e Release: exit 0, 0 warnings/0 erros.
- `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release: **1.600/1.600**
  passaram, 0 falhas/skips (1.584 antes dos 16 novos casos; `ShippingMenuLayoutTests`,
  `ShippingSummaryLayoutTests` com 37/160 linhas, `ShippingSessionTests` e
  `ShippingStorageMigrationTests`).
- `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content src/CCChaos.Game`:
  exit 0, 0 erros/0 avisos.
- Smoke Release isolado (`SDL_AUDIODRIVER=dummy`, `--frames 180`, save novo em
  `/tmp/opencode/ccchaos-d095b-smoke-1797672684`): exit 0, `191 updates, 180 frames`,
  descarte de cena/texturas/entidades 0/0/0 e iluminação 0; sem prova de 60 FPS estáveis.
- Captura Release isolada (`--phase28-capture /tmp/opencode/ccchaos-d095b-capture-1797672621`):
  exit 0, 15 PNGs, `195 updates, 15 frames`, descarte 0/0/0 e iluminação 0. Inspeção em
  ampliação nearest-neighbor confirmou a caixa de remessa própria à direita do baú, sem
  sobreposição. A aprovação estética e a verificação manual do fluxo interativo permanecem
  do proprietário.

## Fase 29 — Lote D: remessa e pagamento diário (18/12/2026)

O proprietário autorizou, após os Lotes A, B e C, somente o Lote D da Fase 29: caixa de
remessa, venda noturna, pagamento na manhã seguinte e resumo, sem lojas, HUD de ouro,
profissões, Lote E ou Fase 30. Nenhum commit, tag ou push foi criado neste lote.

### Objetivo e ownership

O jogo já tinha carteira e preços, mas não havia canal de venda de produção nem pagamento
diário. Decisão: **NEW** no Game para `Gameplay/Economy/ShippingBin.cs` (DTOs, caixa de 36
slots e venda integral), `Presentation/UI/DemoGame.Shipping.cs` e
`Presentation/UI/ShippingSummaryLayout.cs`; **EXTEND** no Game para `ChestSession` (filtro
opcional `canStore`), `DemoSaveData`, `DayTransitionRunner`, `DemoScene`, `MapAssets`,
`props.json` e `Farm.tmj`. A Engine ficou **KEEP** no lote: `ContainerTransaction`,
`ItemContainer`, `ItemCatalogContainerPolicy`, `Inventory`, `JsonSaveStore` e
`SimulationClock` já atendiam à transação, ao cursor, ao save e ao tempo; nenhuma API da
Engine foi alterada no Lote D.

### Alterações

- **Caixa de remessa:** `ShippingBin` mantém 36 slots com `ItemCatalogContainerPolicy`;
  `Restore` valida a estrutura e só aceita itens com preço `Sellable` (qualidade não Normal
  somente em `ItemCategory.Produce`). `SellAll` agrega linhas por item e qualidade, calcula
  preços com `EconomyPricing.GetSellPrice`, soma com `Int128`, recusa excesso de limite de
  ouro e credita `Wallet.TryApply(total, "shipping", out _)`; devolve a caixa limpa e um
  `ShippingSummarySaveData` com `Day = plan.FarmingDay`, sem mutar a caixa nem a carteira de
  origem. Caixa vazia preserva a carteira e não cria resumo.
- **Sessão filtrada:** `ChestSession` recebeu o quarto parâmetro opcional
  `Func<string, bool>? canStore`; o filtro bloqueia apenas depósito no contêiner
  (`Place(Chest)` e `TryResolveInto(Chest)`) e não altera a política, a retirada nem a
  devolução ao inventário. Assim itens não vendáveis podem ser retirados da remessa para o
  cursor e devolvidos ao inventário, mas não entram nela; a UI informa o motivo.
- **Transição e save:** `DayTransitionContext` ganhou `ShippingBin` e `Pricing` opcionais. O
  runner restaura a caixa, executa a venda sobre a carteira ativa e aplica carteira, caixa
  limpa e resumo ao candidato antes de `Validate`; somente depois de `write` bem-sucedido o
  candidato é publicado. `DemoSaveData.ShippingBin`/`ShippingSummary` são opcionais
  (`WhenWritingNull`), rejeitam `null` explícito e têm validação estrutural; restauração e
  transição validam estrutura e conteúdo. Save legado sem os campos restaura caixa vazia e
  resumo ausente; falha de gravação/validação não altera estado vivo nem duplica pagamento.
- **Mapa e modais:** `MapAssets` lê `shippingBinId`, rejeita conflito com `containerId` e
  duplicidade e expõe `PropPlacement.ShippingBinId`. `Farm.tmj` recebeu a célula sólida
  `(85,12)` e o prop `shipping.farm`/`farmhouse.shipping`; `props.json` ganhou `shippingBin`
  reutilizando o recorte existente `chest` (arte definitiva autoral ausente; nenhuma arte foi
  criada ou editada). `DemoScene` despacha `TryOpenContainer`; `DemoGame.Shipping` oferece os
  modais de remessa e resumo, pausa o `SimulationClock`, bloqueia gameplay modal e pagina o
  resumo em 9 linhas por página (até 36 linhas) com `Anterior`/`Próxima`/`Fechar`. O resumo é
  exibido ao publicar/restaurar e limpo da memória ao dispensar; não há ack persistido, então
  recarregar antes de um novo save o reexibe sem duplicar o pagamento. Não há HUD geral de
  ouro nem lojas.

### Verificação real

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e Release: exit 0, 0 warnings/0 erros.
- `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release: **1585/1585**
  passaram, 0 falhas/skips (baseline Lote C: 1537; **48 novos casos** em
  `ShippingBinTests`, `ShippingPersistenceTests`, `ShippingMapTests`,
  `ShippingSummaryLayoutTests` e ampliações de `ChestTests`/`DayTransitionTransactionTests`,
  além das expectativas de mapa da Fazenda para 84 sólidos e 7 props).
- `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content src/CCChaos.Game`:
  exit 0, 0 erros/0 avisos.
- Smoke Release isolado `SDL_AUDIODRIVER=dummy ... --frames 180 --save-directory /tmp/opencode/ccchaos-shipping-smoke-1797621424`:
  exit 0, `1462 updates, 180 frames`, descarte de cena/texturas/entidades 0/0/0 e
  iluminação 0; a primeira amostragem registrou throttling inicial (~1 FPS) e depois ~59,7
  FPS, sem validar 60 FPS estáveis nem revisão visual.
- `git diff --check` limpo.

### Limites e próximo passo

O Lote D não inclui lojas, UI/HUD geral de ouro, remessa por NPC, profissões, preços
dinâmicos, Lote E em diante nem Fase 30. O prop de remessa reutiliza o sprite `chest` até
arte autoral definitiva; a revisão visual/manual continua do proprietário. O próximo passo
permitido é aguardar autorização explícita para qualquer lote seguinte.

## Fase 29 — Lote C: preços, carteira e trocas atômicas (18/12/2026)

O proprietário aceitou a Fase 28 em 18/12/2026 (tag `phase-28` em `4581f34`) e, após os
Lotes A e B, autorizou somente o Lote C da Fase 29. A Fase 29 não está concluída: os lotes
seguintes e a Fase 30 não foram autorizados. Nenhum commit, tag ou push foi criado neste lote.

### Objetivo, lacuna e ownership

O jogo não tinha preços, moeda persistida nem operação de compra/venda; mutar inventário e
saldo em sequência poderia deixar estado parcial em falha. Decisão: **NEW** no Game para
`EconomyPricing`, `Wallet` e `EconomyTrading` (`Gameplay/Economy/`), com conteúdo e save
estendidos no Game. A Engine ficou **KEEP**: `ContainerTransaction`/`ItemContainer` fornecem
o staging e o commit atômico, `JsonSaveStore` o envelope versionado e `SimulationClock` o
tempo; nenhuma API genérica precisou mudar e a Engine continua sem referência ao Game.

### Alterações

- **Conteúdo e preços:** novo `Content/Data/economy.json` estrito com saldo inicial 500,
  limite `int.MaxValue`, percentuais de compra/venda, qualidade e categoria (1–1000) e os
  40 itens do catálogo de produção (`items.json`); fixture legada equivalente cobre os 12
  itens antigos. `EconomyPricing.ReadDocument` recusa campos desconhecidos, duplicados,
  ausentes, nulos, IDs inválidos/duplicados e faixas fora do contrato. Compra aplica
  `base × buy% × progressão%`; venda aplica `base × qualidade% × categoria% × sell% ×
  progressão%`, com `Int128`, truncamento e piso 1 a cada etapa. Qualidade não normal só é
  aceita em `ItemCategory.Produce`. `EconomyContentValidator` cruza preços e catálogo;
  `ContentValidator` lê `economy.json` e reporta divergências.
- **Carteira:** `Wallet` imutável com saldo, limite, revisão monotônica e no máximo 64
  lançamentos mais recentes (`Sequence`, `Delta`, `BalanceAfter`, `Reason`). `TryApply`
  recusa delta zero, motivo inválido, excesso de limite e revisão saturada. `Wallet.Restore`
  aceita `null` de save legado (cria 500, revisão 0), valida cadeia/âncora inicial e faixas
  do pricing; `DemoSaveData.Wallet` é opcional, gravado só quando presente, e JSON com
  `"wallet": null` explícito é rejeitado.
- **Trocas:** `EconomyTrading` prepara compra e venda em `ItemContainer` de staging via
  `ContainerTransaction`, confere revisão e publica pelo inventário existente em um plano
  de uso único. Compra debita com motivo `"buy"`, soma pilhas compatíveis e respeita
  `UsesSingleSlot` (quantidade 1, sem item já possuído); venda credita com `"sell"`,
  preservando qualidade/restos e múltiplos stacks. Falhas (`InvalidItem`, `InvalidQuantity`,
  `NotBuyable`, `NotSellable`, `InvalidQuality`, `AlreadyOwned`, `InsufficientGold`,
  `InsufficientItems`, `InsufficientSpace`, `GoldLimitExceeded`, `StaleState`) não alteram
  inventário nem carteira; plano obsoleto ou segundo commit também não muta nada.
- **Integração:** `DemoGame` carrega o pricing, cria a carteira no mundo novo, inclui-a em
  `CaptureGameState`/save, restaura-a em `RestoreLoadedData`, snapshots/overrides e no
  `DayTransitionRunner` (contexto opcional `Wallet` propagado ao candidato e restaurado
  após publicar). Não há lojas, UI de ouro, remessa, profissões, agenda comercial nem
  alteração de controles ou arte.

### Verificação real

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e Release: exit 0, 0 warnings/0 erros.
- `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release: **1537/1537**
  passaram, 0 falhas/skips (baseline Lote B: 1476; **61 testes novos**: 39 de pricing,
  5 de carteira, 12 de trocas, 4 de persistência e 1 de transição diária).
- `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content src/CCChaos.Game`:
  exit 0, 0 erros/0 avisos.
- Smoke Release isolado `--frames 180 --save-directory /tmp/opencode/ccchaos-phase29-loteC-smoke-20261218-01`
  com `SDL_AUDIODRIVER=dummy`: exit 0, `243 updates, 180 frames`, descarte de cena 0/0/0
  e de iluminação 0. A primeira amostra registrou atraso inicial; o smoke não prova
  60 FPS, comportamento visual nem revisão manual.

### Limites e próximo passo

O Lote C entrega somente a fundação de economia no Game. Lojas, compra/venda por interface,
HUD de ouro, remessa, profissões, preços dinâmicos, Lote D em diante e Fase 30 não foram
implementados nem autorizados. O próximo passo permitido é aguardar autorização explícita.

## Fase 29 — Lote B: transação atômica de contêineres (18/12/2026)

O proprietário aceitou a Fase 28 em 18/12/2026 (tag `phase-28` em `4581f34`) e autorizou,
após o Gate A do Lote A, somente o Lote B da Fase 29. A Fase 29 não está concluída: os lotes
seguintes e a Fase 30 não foram autorizados. Nenhum commit, tag ou push foi criado neste lote.

### Objetivo, lacuna e ownership

`ContainerTransfer` transferia entre dois slots mutando origem e destino em sequência, com
reversão best-effort; não havia plano multi-container, revisão esperada nem commit atômico.
Decisão: **EXTEND** na Engine para a transação genérica (`ContainerTransaction`) e **EXTEND**
no call site real do Game (`ChestSession`), mantendo **KEEP** para `ItemCatalog`, política de
itens, baú, save e regras de gameplay. A Engine continua sem referência ao Game.

### Alterações

- **Engine (`Containers/`):** `ContainerTransaction` com `Begin`, `Add`, `Remove`, `Transfer`,
  `HasChangesFor`, `Validate` e `Commit`; planes mantêm cópias de trabalho e `ExpectedRevision`,
  recusam estado obsoleto (`StaleState`) sem mutar contêineres, validam candidatos antes de
  aplicar e aceitam um único commit (o segundo não reaplica). `Transfer` no mesmo contêiner
  valida o candidato final. `ItemContainer` ganhou aplicação interna de snapshot validado,
  preservando a revisão monotônica; APIs antigas de `ContainerTransfer`/`ContainerCursor`
  permanecem.
- **Game (`Gameplay/Containers/ChestSession.cs`):** sessão modal passa a usar
  `ContainerTransaction` e um contêiner de cursor de 1 slot em `Take`, `Place` (incluindo
  troca) e `Resolve`; `TryCommit` confere a revisão esperada do inventário, publica via
  `Inventory.PublishMenuEdit` e compensa os snapshots de baú/cursor se a publicação falhar.
  API interna, `ChestStore`, `ItemCatalogContainerPolicy` e `DemoGame.Chest.cs` preservados.
- **Testes Engine-only:** novo `tests/CCChaos.Engine.Contracts.Tests/ContainerTransactionContractTests.cs`
  com 9 testes (add dividido/metadados/revisão, recusa sem efeito, transferência parcial/total,
  incompatibilidade/capacidade, operações inválidas, remoção exata, mesmo contêiner e troca
  multioperação, plano obsoleto e commit duplicado). O projeto referencia somente a Engine.

### Verificação real

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1`: exit 0, 0 warnings/0 erros.
- `dotnet build CCChaos.sln -c Release --no-restore -m:1`: exit 0, 0 warnings/0 erros.
- `dotnet test --solution CCChaos.sln -c Debug --no-build`: **1476/1476** passaram, 0 falhas/skips.
- `dotnet test --solution CCChaos.sln -c Release --no-build`: **1476/1476** passaram, 0 falhas/skips
  (baseline do Lote A: 1467 testes).
- `--validate-content src/CCChaos.Game` em Release: exit 0, 0 erros/0 avisos.
- Smoke Release isolado com save temporário (`--frames 180 --save-directory /tmp/opencode/phase29-lote-b-smoke-G57dwf`,
  `SDL_AUDIODRIVER=dummy`): exit 0, `236 updates, 180 frames`, descarte de recursos 0/0/0 e
  `drawAllocatedBytes=0` nas amostras estáveis. A primeira amostra teve atraso inicial (~7397 ms)
  e depois ~59,7 FPS; o smoke não prova 60 FPS nem substitui revisão visual.

### Limites e próximo passo

Nenhuma economia, moeda, preço, loja, remessa, agenda comercial ou conteúdo novo foi
implementado; não houve alteração de save schema, conteúdo, arte ou comandos. O próximo passo
permitido é aguardar autorização explícita para um lote seguinte; a Fase 29 permanece incompleta.

## Estabilização pré-Fase 29 — zoom do mundo e escala da UI (18/12/2026)

Lote técnico autorizado para corrigir a degradação visual persistente quando o zoom
do mundo e/ou a escala da interface ficam abaixo de 100%, sem mascarar defeitos nem
iniciar a Fase 29. A Fase 28 continuava **PARTIAL e não aceita** naquele momento (aceita em 18/12/2026, tag `phase-28`), a arte final
`BLOCKED_OWNER_ASSET` e o aceite visual do proprietário `OWNER_VISUAL_REVIEW = NOT VERIFIED`. Nenhum commit,
tag, push ou operação Git mutável foi executado neste lote.

### 1. Objetivo e escopo

Corrigir a perda de legibilidade causada por zoom do mundo e/ou escala da UI
reduzidos, preservando a independência entre mundo e UI, a resolução lógica/interna
480×270, as faixas reais (mundo 75–200%, UI 75–150%, passos de 5%, defaults 100%) e o
alinhamento entre desenho, hit testing, tooltips, slots, baús e câmera. Não foram
alterados assets, fontes, contraste, regras de gameplay, saves, `settings.json` nem
o schema de conteúdo; capturas/diagnósticos ficaram fora de `Content/`, em
`/tmp/ccchaos-zoom-investigation/`, com save temporário isolado.

### 2. Estado inicial, baseline e divergências

- Branch `main`; `HEAD` `fb2171a75198589a22a9aacb6559be4de3259acb`; working tree com
  24 arquivos rastreados modificados de tarefas anteriores (estufa, farming, Props,
  docs) + não rastreados preservados (`CCChaos_Farm_Map_*Reference.png`,
  `Content/Audio/SoundEffects/`, `Content/Effects/README.md`,
  `Content/Tilesheets/FarmGreenhouse.png`, `Gameplay/DemoGame.Phase28Capture.cs`).
- SDK .NET efetivo **10.0.403** em `~/.local/share/ccchaos/dotnet`; versão do jogo
  **0.2.7.2**; MonoGame DesktopGL 3.8.6; `TreatWarningsAsErrors`.
- Baseline de compilação/testes antes do lote: Debug e Release 0 warnings/0 erros;
  1.433/1.433 testes em cada configuração; `--validate-content` 0 erros/0 avisos.
- Divergência registrada: o estado informado mencionava apenas a conclusão prévia do
  ajuste da estufa/Props; o working tree já continha essas alterações não commitadas,
  que foram preservadas integralmente.

### 3. Auditoria e causa raiz comprovada

Foram auditados `GraphicsDeviceManager`/backbuffer, `PresentationLayout`,
`Camera2D`, `SpriteRenderer`, `UiScaleTransform`, `UiRasterSnap`, todos os usos de
`DrawText`/`DrawSprite`/`DrawRectangle`/`BeginUi`, `TileMapRenderer`, `DemoScene`,
`DemoCharacter`, `SceneEffects`, `TargetResolver`, views de HUD/hotbar/tooltip/
diálogo/menu/baú/título e o pipeline de conteúdo. Dois defeitos foram confirmados por
reprodução antes/depois:

- **H1 — minificação Point na UI abaixo de 100% (causa principal):** o RT único fixo
  480×270 era rasterizado com `BeginUi(scale)` (`Matrix.CreateScale(0.75)`) e
  `SamplerState.PointClamp`; em 75%, glifos DejaVu Sans 8 pt viravam ~6 pt lógicos por
  descarte de colunas/linhas e ícones 16×16 perdiam traços (texto “Inventário” ficava
  ilegível). No mundo em zoom 75%, o nearest também descartava texels (treliça/janelas
  simplificadas), embora restasse nítido.
- **H3 — escala duplicada em `SpriteRenderer.DrawSprite(Texture2D, Vector2, Color,
  Rectangle?)` no passe UI:** `UiRasterSnap.SnapSize` devolvia o tamanho já em pixels
  internos (16 px → 12 px em 75%), mas esse valor era usado como escala lógica do
  `SpriteBatch.Draw` sob `CreateScale(0.75)`: 16 × (12/16) × 0,75 = **9 px internos**
  em vez de **12 px** (0,75²). Afetava `DemoHotbarView.cs` (linhas 48 e 53) e o ícone
  de clima em `DemoGame.cs:985`. O overload por `Rectangle` e `DrawRectangle` já
  convertiam corretamente.

As demais hipóteses foram individualmente descartadas ou delimitadas: minificação
Point confirmada (H1); `LinearClamp` inadequado não era usado no mundo/UI (H2, só na
máscara de luz); escala duplicada confirmada (H3); escalas divergentes mundo/UI são
independência legítima (H4); posições fracionárias do zoom são esperadas e
compartilham a origem quantizada (H5); arredondamento inconsistente não existia além
de H3 (H6); transform por elemento só em H3 (H7); RT inadequado confirmado como
estrutura que forçava a minificação antes do upscale (H8); UI/mundo não estavam
misturados — `BeginUi` sem câmera, `BeginWorld` com câmera (H9); fonte 8 pt não era
inadequada, apenas minificada (H10); source rects/atlas sem bleed novo sob PointClamp
(H11); viewport/scissor não eram a causa — sem scissor, RT = `Destination` exato
(H12); DPI/backbuffer não participam do cálculo atual (H13; HiDPI/DPI fracionário do
SO não verificável neste ambiente); não há shader/pós-processamento (H14).

### 4. Solução implementada (Engine `EXTEND`; Game `KEEP`)

- `PresentationLayout.DestinationScale`: pixels físicos do destino por unidade interna
  (`Destination / InternalSize`; zero se não desenhável), inclusive fracionário/não
  uniforme em `Fit`.
- `Camera2D.GetRasterViewMatrix(Vector2 pixelScale)`: valida escala finita/positiva e
  compõe `GetViewMatrix() * Scale(pixelScale)`; world/overlay com câmera rasterizam
  no destino mantendo a origem alinhada (`round(Position × Zoom)`).
- `UiRasterSnap.SnapDrawScale(sourceSize, scale)`: devolve a escala lógica correta para
  o `Draw` sob transformação da UI, descontando `scale` para não duplicá-la
  (`sourceSize × scale × drawScale == SnapSize`).
- `SpriteRenderer`: único `RenderTarget2D` agora dimensionado a `Layout.Destination`
  via `EnsureFrameTarget` (recria/descarta somente quando o layout muda; sem alocação
  por frame estável; limpo em reset/descarte). `BeginWorld`/`BeginOverlay(camera)` usam
  `GetRasterViewMatrix(DestinationScale)`; `BeginOverlay()` sem câmera e
  `ComposeLighting` (máscara 480×270) aplicam `Scale(DestinationScale)`;
  `BeginUi(scale)` aplica `Scale(scale × DestinationScale)`; `DrawSprite(Vector2)` usa
  `SnapDrawScale`; `EndFrame` limpa letterbox e desenha o alvo 1:1 em `Destination`
  com `PointClamp`/opaco; `CaptureFrame` salva na resolução do destino.
- Game: nenhuma regra de produção alterada. O harness diagnóstico não rastreado
  `DemoGame.Phase28Capture.cs` passou a truncar a legenda com `...` via `FitCaptureLine`
  quando a largura lógica cai em UI 150% (antes lançava exceção antes de capturar).
- Ownership: infraestrutura genérica (layout, câmera, snap, alvo/render) na Engine
  (`EXTEND`); limites 75–200%/75–150%, passos de 5%, composição e persistência no
  Game (`KEEP`); Engine não referencia o Game. Nenhum shader, `UiManager`, segunda
  câmera, segundo renderer ou target adicional. Alternativas rejeitadas em D091
  (filtro linear global/bleed, segundo RT 2× com downsample, render direto no
  backbuffer mudando contratos, escalas inteiras/zoom mínimo, fixar resolução/janela,
  alterar fontes/arte, pós-processamento).

### 5. Passes e transformações

| Passe | Conteúdo | Espaço de entrada | Escala/transform | RT/alvo | Sampler | Composição |
|---|---|---|---|---|---|---|
| `BeginWorld` (Background/World/Foreground) | tiles, solo, props, árvores, personagens, partículas, projéteis | mundo | `GetRasterViewMatrix(DestinationScale)` = Zoom × origem snap × escala destino | único alvo do destino | PointClamp | camadas crescentes, Deferred |
| `BeginOverlay(camera)` | barras de vida, labels, ataque | mundo | `GetRasterViewMatrix(DestinationScale)` | alvo do destino | PointClamp | overlay antes da UI |
| `BeginOverlay()` sem câmera | `DrawAir`/neve/partículas aéreas | interno (480×270) | `Scale(DestinationScale)` | alvo do destino | PointClamp | overlay antes da UI |
| luz / `ComposeLighting` | máscara/radial 64×64 | interno | máscara 480×270 multiplicada com `Scale(DestinationScale)` | `_lightMask` 480×270 → alvo destino | LinearClamp na máscara; PointClamp na composição | antes da UI |
| `BeginUi(scale)` | HUD, hotbar, menus, tooltip, diálogo, título, texto | lógico | `Scale(scale × DestinationScale)` | alvo do destino | PointClamp | antes de `EndFrame` |
| `DrawText` | glifos 8 pt | lógico | posição snapped; glifos pelo passe UI sem minificação destrutiva | alvo do destino | PointClamp | — |
| `DrawSprite(Rectangle)`/`DrawRectangle` | ícones, painéis, slots | lógico/interno | `UiRasterSnap.Snap` em px internos, sem escala dupla | alvo do destino | PointClamp | — |
| `DrawSprite(Vector2)` UI | ícones de hotbar/clima | lógico | `SnapPosition` + `SnapDrawScale` | alvo do destino | PointClamp | — |
| `EndFrame` | apresentação | alvo destino | 1:1 em `Layout.Destination` | backbuffer | PointClamp | clear letterbox, blend opaco |

Cadeia numérica: em UI 75% com janela 960×540 (`Integer` 2×), após a correção cada
unidade lógica ocupa 0,75 (UI) × 2 (destino) = **1,5 pixel físico** (sem minificação);
um ícone de 16 px lógicos ocupa 24 px físicos = 12 px internos equivalentes, contra
9 px internos antes por causa da escala dupla. Em 100% são 2 px físicos por unidade
(equivalente ao upscale nearest 2×, com antialiasing de fonte preservado em resolução
maior); em 200% são 4 px físicos. Mundo 75%: 0,75 × 2 = 1,5 px físico por unidade
mundial, preservando todos os texels (blocos físicos de 1–2 px, nítidos, sem blur).

### 6. Ownership detalhado

| Componente | Dono | Classificação | Justificativa |
|---|---|---|---|
| `PresentationLayout.DestinationScale` | Engine | EXTEND | pixels físicos por unidade interna, inclusive Fit fracionário |
| `Camera2D.GetRasterViewMatrix` | Engine | EXTEND | compõe escala física depois do zoom/origem |
| `UiRasterSnap.SnapDrawScale` | Engine | EXTEND | corrige escala duplicada em UI sem conhecer HUD |
| `SpriteRenderer` alvo único/`EnsureFrameTarget` | Engine | EXTEND | lifecycle de RT por layout, sem alloc por frame estável |
| `DemoConfiguration`, `DemoUiState`, `DemoGame` | Game | KEEP | limites, passos, persistência e composição de gameplay |
| `DemoGame.Phase28Capture.cs` (não rastreado) | Game | EXTEND | apenas diagnóstico de captura (truncar legenda em 150%) |

### 7. Arquivos deste lote

- `src/CCChaos.Engine/Rendering/SpriteRenderer.cs`
- `src/CCChaos.Engine/Rendering/PresentationLayout.cs`
- `src/CCChaos.Engine/Rendering/Camera2D.cs`
- `src/CCChaos.Engine/Rendering/UiRasterSnap.cs`
- `tests/CCChaos.Engine.Tests/PresentationLayoutTests.cs`
- `tests/CCChaos.Engine.Tests/Camera2DTests.cs`
- `tests/CCChaos.Engine.Tests/UiRasterSnapTests.cs`
- `src/CCChaos.Game/Gameplay/DemoGame.Phase28Capture.cs` (não rastreado, preservado e
  ajustado apenas no diagnóstico)
- Documentação: `README.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`,
  `docs/DECISIONS.md` (D091), `docs/PROGRESS.md` e `.omo/state.md`.

### 8. Testes, build e runtime observados

- Builds Debug e Release: **0 warnings, 0 erros**.
- Suíte completa: **1.467/1.467** testes aprovados em Debug e em Release (0 falhas,
  0 skips; baseline 1.433 + 34 novos de Engine).
- `--validate-content`: **0 erros, 0 avisos**.
- Smoke `--frames 180` (save isolado): exit 0, 199 updates/180 frames, steady-state
  draw alocado **0 bytes**, descarte 0.
- `--profile 1800` (Release): exit 0, 4 cenários com `drawAllocatedBytes=0`;
  throttling histórico de ~1 FPS registrado, sem alegar benchmark de FPS.
- `--scene-cycles 1000`: exit 0, 16 trocas de escala, 8 redimensionamentos, descarte
  0, sem vazamento persistente.
- Cenários extras de layout: `Fit` janela 960×700 → captura 960×540; `Fit` 803×487 →
  captura 803×451 (`DestinationScale` fracionário/não uniforme); `Integer` 1280×720 →
  captura 960×540; todos exit 0.
- Capturas reais dos passes internos via `--phase28-capture` (15 PNGs por caso, agora
  **960×540** na janela padrão, resolução do destino): matriz A–I com
  100/100, 75/75, 75/100, 100/75, 75/150, 200/75, 200/150, 100/150 e 200/100
  (200/200 é inválido: UI máxima 150%). Inspeção visual confirmou UI 75% legível e
  nítida, ícones/slots alinhados, mundo 75% nítido, UI 150% ampliada sem clipping e
  textos PT-BR/acentos presentes. `200/150` e `75/150`/`100/150` só passaram a ser
  capturáveis após o truncamento diagnóstico da legenda (`FitCaptureLine`).
- `git diff --check` limpo (exit 0).

### 9. Matriz A–I

| Caso | Zoom mundo | Escala UI | Estado |
|---|---|---|---|
| A | 100% | 100% | Baseline; capturas 100/100, UI/mundo nítidos |
| B | 75% | 75% | Capturas 75/75; UI legível, mundo 75% nítido |
| C | 75% | 100% | Capturas 75/100; UI 100% intacta, mundo 75% nítido |
| D | 100% | 75% | Capturas 100/75; UI 75% legível/nítida, mundo 100% |
| E | 75% | 150% | Capturas 75/150; UI ampliada sem clipping, legenda truncada |
| F | 200% | 75% | Capturas 200/75; mundo ampliado, UI 75% legível |
| G | 200% | 150% | Capturas 200/150 (200/200 inválido); UI ampliada, mundo 200% |
| H | 100% | 150% | Capturas 100/150; UI ampliada, legenda truncada |
| I | 200% | 100% | Capturas 200/100; mundo ampliado, UI 100% |

Capturas adicionais de `Fit` e `Integer` 1280×720 descritas no item 8 confirmam
letterbox/composição 1:1 e `DestinationScale` não uniforme. As capturas de HUD,
inventário, mundo, estufa/exterior e cenas da Fase 28 foram inspecionadas; título,
baú, sono, tooltip e diálogo foram verificados por código/testes e pela geometria
compartilhada, mas não foram todos recapturados nesta rodada — a revisão estética e de
input físico/HiDPI continua do proprietário.

### 10. Gates de verificação A–M

- **A. Auditoria completa:** PASS (mapa de passes, transforms, samplers, RTs e views;
  arquivos e métodos citados no relatório).
- **B. Causa raiz numérica antes/depois:** PASS (H1 e H3 reproduzidas; 16 px → 9 px
  internos antes vs 12 px esperados/obtidos depois).
- **C. Implementação e ownership:** PASS (Engine `EXTEND`, Game `KEEP`; sem segundo
  target/renderer/câmera/manager; D091 registrada).
- **D. Capturas reais da matriz A–I:** PASS para as capturas internas de runtime
  (9 casos + extras Fit/Integer; não é PASS baseado apenas em teste matemático).
- **E. Aceite visual/input físico do proprietário:** PARTIAL / NOT VERIFIED (capturas
  reais foram produzidas e inspecionadas pelo agente; input físico, desktop real,
  HiDPI/DPI fracionário e aprovação estética do proprietário não foram executados).
- **F. Build Debug/Release:** PASS (0 warnings/0 erros).
- **G. Testes automatizados:** PASS (1.467/1.467 em Debug e Release).
- **H. Legibilidade, ícones e alinhamento:** PASS nas capturas internas; PT-BR/acentos
  visíveis; UI 75% legível; sem bleed ou blur; limitação da janela mínima p=1
  documentada, não coberta por captura própria.
- **I. Independência mundo/UI, zoom, resize e hit testing:** PASS técnico (fluxos
  separados; `DestinationScale`/matriz compartilhada; `UiScaleTransform`/`TryWindowToLogical`
  preservados; resize/Fit/Integer exercitados; input físico não verificado).
- **J. Runtime, alocações e descarte:** PASS (smoke/profile/cycles descritos;
  throttling histórico explicitado, sem prometer desempenho medido).
- **K. Documentação e limites:** PASS (README, ARCHITECTURE, guia, PROGRESS, D091 e
  `.omo/state.md` atualizados).
- **L. Escopo e bloqueios:** PASS (Fase 29 não iniciada; Fase 28 PARTIAL/não aceita;
  arte final `BLOCKED_OWNER_ASSET`; sem Git mutável, assets/fontes/saves preservados).
- **M. Revisão manual/estética do proprietário:** NOT VERIFIED (`OWNER_VISUAL_REVIEW =
  NOT VERIFIED`; aguarda aceite humano).

### 11. Limitações e riscos conhecidos

- Janela mínima 480×270 com `Integer` 1× e zoom/UI a 75%: a escala física efetiva do
  estágio é 0,75 (<1), então o `PointClamp` ainda minifica por nearest; não foi
  imposto zoom mínimo nem resolução fixa. Em `Integer` 2× (janela padrão 960×540) e
  nos demais casos da matriz, a escala efetiva é ≥1.
- `Fit` fracionário/não uniforme rasteriza no destino e pode exibir larguras físicas
  variáveis, nítidas e sem blur, como previsto no contrato de apresentação.
- A memória do alvo único cresce com a resolução do destino (960×540 na janela
  padrão, 1920×1080 em 1080p); a realocação ocorre apenas em mudança de layout, sem
  alocação por frame estável, mas não foi medido consumo de memória de GPU em todas as
  plataformas.
- Input físico, DPI fracionário do SO, janela real/HiDPI, Windows e Android não foram
  verificados; as capturas são internas do renderer, não screenshots do desktop.
- Perfis históricos seguem sujeitos a throttling do compositor (1 FPS); os números de
  alocação são os observados, não um benchmark de FPS.

### 12. Estado documental e próximo passo permitido

`README.md` foi atualizado para a resolução de destino das capturas e o estado do
lote; `docs/ARCHITECTURE.md`, `docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/DECISIONS.md`
(D091), `docs/phases/28/PHASE28_REPORT.md`, `docs/phases/28/PHASE28_TEST_PLAN.md`,
`docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`, este `docs/PROGRESS.md` e
`.omo/state.md` registram o novo contrato e a remoção da Fase 42 espúria. O próximo
passo permitido é a revisão visual/input físico pelo proprietário e eventual aceite
da Fase 28; a Fase 29 continua **não iniciada**, a arte final permanece bloqueada
e nenhum commit, tag ou push foi criado. Trabalho anterior (estufa oeste e refinamento
visual de `Props.png`) permanece preservado no working tree. Referências espúrias à
Fase 42 foram removidas de docs e código; essa fase não existe.

## Fase 28 — Agricultura avançada (17/12/2026)

A Fase 28 foi autorizada pelo proprietário e este lote implementou o núcleo de domínio
e as integrações com contrato existente. A fase **não está aceita** e a Fase 29 não foi
iniciada. Relatório detalhado: `docs/phases/28/PHASE28_REPORT.md`; plano de verificação:
`docs/phases/28/PHASE28_TEST_PLAN.md`.

### Ajuste de posição e acesso à estufa (18/12/2026)

A pedido do proprietário, a estufa foi movida para o lado **oeste da casa**
(`x73..79,y6..11` na Fazenda, 7×6 tiles, 112×96 px), reproduzindo a disposição do
Standard Farm de Stardew Valley (a referência confirma a estufa à esquerda da casa).
A estrutura, os 42 tiles da camada `FarmGreenhouse`, os obstáculos, o portal, o spawn
`greenhouseDoor` em `(76,14)` e três árvores de `resources.json` (`FarmTree10`,
`FarmTree24`, `FarmTree17`) foram realocados; a antiga área `x85..91,y13..18` ficou
livre. O acesso passou a ser **somente pela porta interativa** (`requiresInteraction=true`
nas duas pontas): `toGreenhouse` em `(76,11)` 16×16 e `toFarm` em `(9..10,14)` 32×16
exigem `CheckAction` (X/clique direito), sem disparo por contato; o botão de sandbox
continua existindo de forma idempotente. `GreenhouseState.Default` agora nasce
`Restored`, `FromLegacySave()` retorna restaurado e o novo `FromNormalPlaySave()`
promove qualquer save existente (inclusive um `Unrestored` persistido) a restaurado;
`Unrestored` permanece apenas como fixture técnica explícita de `CreateUnrestored()` /
`FromSaveData()`, e `GreenhouseRules.CanEnterInterior` continua como gate técnico
aplicado ao portal, à troca por F3 e ao plantio. O cenário 7 da captura foi renomeado
para `07-greenhouse-accessible-farm.png` (estufa à esquerda, casa à direita,
`Default` restaurado) e as 15 capturas foram regeradas.

Verificação após o ajuste: Debug e Release com 0 avisos/0 erros; **1.433/1.433**
testes em cada configuração, 0 falhas/skips; `--validate-content` Release 0/0; smoke
Release isolado de 180 frames com exit 0 (**187 updates / 180 frames**, descarte
limpo); captura Release em diretório novo com exit 0 (**57 updates / 15 frames**,
15 PNGs 480×270 RGBA opacos, `07-greenhouse-accessible-farm.png`). A Engine não foi
alterada (KEEP): transição interativa, relógio, save e mapas já sustentam o ajuste;
a posição, os portões lógicos e as fixtures são política do Game. A Fase 28 continua
**PARTIAL e não aceita** naquele momento, a Fase 29 não foi iniciada, a arte final
`BLOCKED_OWNER_ASSET` e a revisão
visual/input/sandbox do proprietário `OWNER_VISUAL_REVIEW = NOT VERIFIED`.

### Refinamento visual autorizado de baú, casa e cama (18/12/2026)

Atendendo a pedido explícito do proprietário, o agente refez visualmente três recortes
do atlas legado `src/CCChaos.Game/Content/Sprites/Objects/Props.png`, preservando
exatamente dimensões e posições de `props.json` (nenhum código, mapa, JSON ou manifesto
alterado; o MGCB recompilou `Props.xnb` a partir do PNG):

- **Baú** `(48,16,16,16)`: silhueta de tampa arqueada, tábuas, faixa dourada, placa de
  fechadura em T e rebites.
- **Casa** `(64,0,96,112)`: telhado de telhas terracota, janela circular de água-vidro
  na empena, estrutura de madeira aparente, quatro janelas superiores âmbar, duas
  janelas inferiores de vidro azul-esverdeado, floreiras e porta central de madeira.
- **Cama** `(16,0,48,16)`: estrutura de madeira com cantoneiras, travesseiro claro com
  emblema e sombra de contato, lençol em dobras suaves e colcha patchwork vermelha com
  acentos azul-petróleo/dourados.

Os demais recortes de `Props.png` permanecem byte a byte idênticos; o atlas continua
256×160 RGBA com alfa binário (0/255). A exceção pontual está registrada em
`docs/ART_PRODUCTION.md`; `sprite.objects.props` permanece `owner-authored` no
manifesto, sem alteração. A Fase 28 continuava **PARTIAL e não aceita** naquele momento (aceita em 18/12/2026, tag `phase-28`), a arte final
`BLOCKED_OWNER_ASSET` e a revisão
visual/input/sandbox do proprietário `OWNER_VISUAL_REVIEW = NOT VERIFIED`.

Verificação após a edição: Debug e Release com 0 avisos/0 erros e **1.433/1.433** testes
em cada configuração, 0 falhas/skips; `--validate-content` Release 0 erros/0 avisos;
smoke Release isolado de 180 frames com exit 0 e descarte limpo (**3.589 updates / 180
frames** sob throttling de ambiente; a contagem não é benchmark de FPS); captura Release
em diretório temporário novo com exit 0 (**58 updates / 15 frames**, 15 PNGs 480×270
RGBA opacos; em relação à execução anterior, apenas o cenário 7 mudou pixels de
casa/baú e 01/02 variaram no texto de FPS). A cama não aparece nos 15 cenários de
captura; foi verificada por preview de atlas, validação de conteúdo e testes. A Engine
não foi alterada (**KEEP**): a tarefa foi somente visual no Game.

### Lote final de pendências (18/12/2026)

> **Nota de superação (18/12/2026):** o ajuste de posição e acesso à estufa acima
> substitui as afirmações desta subseção sobre novos jogos `Unrestored` e portal
> automático, bem como as métricas antigas (`191 updates` no smoke e `110 updates` na
> captura). Jogo novo e save normal carregam `Restored` e as portas da estufa exigem
> `CheckAction`; as evidências atualizadas estão na subseção superior.

O lote final concluiu o tecnicamente verificável da Fase 28, sem aceitar a fase nem
iniciar a Fase 29. O gate da estufa foi centralizado em
`GreenhouseRules.CanEnterInterior` e aplicado ao portal, à troca por F3 e ao plantio de
cultura; novos jogos começam `Unrestored`, saves legados restauram a estufa e a
gate técnico `Unrestored/Restored` permanece explícito. Na virada
sazonal externa, cultura incompatível ou pronta para colher morre, o fertilizante é
limpo e o solo preparado permanece; cultura multiestação em crescimento sobrevive com
progresso e fertilizante, solo externo vazio perde o fertilizante e a estufa preserva
até reset explícito. As quatro transições são cobertas por testes; a produção tem
`cropA`/`cropB`.

O plantio periférico de árvores foi validado em 8 slots não sobrepostos e capturado com
árvores crescidas; o centro permanece `NOT VERIFIED` e nenhuma regra global de 18
árvores foi criada. O manifesto tem 46 entradas (42 `owner-authored`, 4 `provisional`),
incluindo o novo `FarmGreenhouse.png` provisório 112×96 integrado ao `Farm.tmj` e ao
`Content.mgcb`; `Content/Audio/{Music,SoundEffects,Ambience,UI}` e `Content/Effects`
foram organizados sem assets falsos, e `Content/Textures/New/` foi preservado. A captura
opt-in `--phase28-capture` gerou 15 PNGs reais 480×270 RGBA em
`artifacts/phase28-owner-review/`, com save temporário isolado, README de fixtures e
anotações; a revisão visual do proprietário não foi executada
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`). `RebuildStaticDrawItems` passou a ignorar
aspersores antes de consultar props, evitando crash com placeables reais.

Verificação: Debug/Release com 0 avisos/0 erros; **1.433/1.433** testes em cada
configuração, 0 falhas/skips; `--validate-content` Release 0/0; smoke Release isolado de
180 frames com exit 0 (**191 updates / 180 frames**, recursos 0/0/0, `drawAllocated=0`
no trecho estável); captura final com 110 updates/15 frames; `git diff --check` limpo;
nenhuma operação Git mutável, nenhum save pessoal ou arte autoral final tocado. O perfil
de 1.800 frames não foi repetido porque o modo de captura é opt-in e não participa do
caminho normal; a baseline anterior permanece funcional, sem alegação de 60 FPS. A
Engine não mudou neste lote (gate, sazonalidade, árvores, captura e fixtures são
política do Game). Pendências: centro da estufa, arte final,
inspeção manual/sandbox, recarga de água, aquisição normal de fertilizantes/mudas,
Speed-Gro em calendários nomeados e benchmark de escala. A Fase 28 **não estava aceita** naquele momento;
a Fase 29 **não foi iniciada**.

> **Nota histórica:** as seções seguintes preservam registros de lotes anteriores da
> Fase 28 (1.424 testes, portal automático, novos jogos `Unrestored`, cultura madura
> sobrevivendo externamente etc.). Onde divergirem, valem as subseções de 18/12/2026 no
> topo deste arquivo.

**Organização da pasta `docs/` (17/12/2026, somente documentação).** Foi criado o
índice [`docs/README.md`](README.md). Sem alterar conteúdo histórico: os documentos
canônicos (`ARCHITECTURE.md`, `DECISIONS.md`, `PROGRESS.md`,
`GAME_DEVELOPMENT_GUIDE.md`, `ART_DIRECTION.md`, `ART_PRODUCTION.md`) permanecem na raiz
de `docs/` por serem referenciados pelas regras permanentes do repositório; o relatório
e o plano da Fase 28 foram movidos para `docs/phases/28/`, o roadmap de longo prazo para
`docs/planning/` e a auditoria de publicação para `docs/operations/GITHUB_READINESS.md`.
Os links relativos e caminhos citados em README/docs foram atualizados; nenhum código,
teste, asset ou save foi alterado.

**Correções dos bugs reportados pelo proprietário (plantio e clique direito).**
O plantio de árvores frutíferas falhava porque `DemoScene.StartToolAction` aceitava
apenas Tool/Seed/Sprinkler e rejeitava `Sapling` (e também `Fertilizer`) antes de
chegar ao efeito, e porque `TryPlantFruitTree` rejeitava a pegada 3x3 se ela
intersectasse o jogador. `FarmingActions.AcceptsToolAction` agora aceita `Sapling` e
`Fertilizer`; o novo helper Game `FruitTreePlanting` valida solo não arado (regra da
Wiki), slot periférico da estufa restaurada e só consome uma muda após plantar com
sucesso; o jogador não bloqueia mais a pegada 3x3 (o jogador fica adjacente ao tile
central). Na estufa, o plantio periférico ignora a colisão estática das paredes
(`DynamicObstacleGrid.IsOccupied` com limites do mapa) e usa `allowEdgeOverhang=true`;
na fazenda continua consultando `IsSolid`. Para o clique direito, o `ContainerCursor`
da Engine (em `Containers/ContainerTransfer.cs`) ganhou política opcional: `TryPickup`
acumula retiradas unitárias compatíveis (mesmo item e atributos/qualidade) até
`MaxStack`; `TryPlace`/`TryReturn` recusam atomicamente quando o destino não comporta a
pilha inteira, e a retirada de pilha inteira foi corrigida para não construir resto
zero. `ChestSession` usa o `ContainerCursor` e `Take(single:true)` acumula com cursor
ocupado; `DemoGame.UpdateChest` removeu o guard `Held is null`. No inventário,
`InventoryEdit.Transfer(single:true)` com cursor ocupado retira 1 de um slot
compatível e acumula no cursor, sem depositar no slot pelo clique direito; slot vazio,
item/qualidade diferente ou cursor cheio são no-op, alinhado ao comportamento
decompilado de Stardew (`InventoryMenu.rightClick`). Testes novos/atualizados:
`FruitTreePlantingTests`, `ChestTests`, `PlayerMenuTests` e `ContractTests`.

**Correção do fechamento da devtools ao alterar/avançar o dia (17/12/2026).** O crash
reportado pelo proprietário foi reproduzido pelo clique em `Data +1 dia · override`:
`InvalidDataException` em `ValleyWeather.ValidateSoil` ("O solo e o clima precisam
estar no mesmo dia."). `ApplyDateOverride` montava o candidato atualizando apenas
`WorldTime`/`Weather`; `Farming.LastProcessedDay` e `FruitTrees.LastAdvancedDay`
ficavam no dia anterior. `ApplyDomainOverride` chamava
`RestoreLoadedData(notifyInvalid:false)` sem tratar a exceção, que escapava até
`Program.Main`. Além disso, `WeatherForDate` podia lançar `InvalidOperationException`
em datas fixas de chuva/tempestade por não encontrar seed seco. A correção é
Game-only: `TryCreateDateOverrideCandidate` sincroniza `WorldTime`,
`Farming.LastProcessedDay` e `FruitTrees.LastAdvancedDay` com o alvo, valida o alvo
jogável e rejeita data atrás do progresso processado ou chuva com solo arado seco;
`WeatherForDate` usa o fallback determinístico `ValleyWeather.Create(seed,
targetDay)`; `ApplyDomainOverride` captura falhas de validação/restauração e mantém o
estado atual sem fechar o jogo. A transição canônica passa a criar a cena de despertar
com a coleção candidata/restaurada de árvores frutíferas (`CreateScene` e delegate de
5 argumentos de `DayTransitionRunner`), e a captura/validação/adição do snapshot
pós-transição é protegida sem derrubar o jogo. A Engine não mudou (KEEP); os contratos
de save e validação permanecem no Game. Novo arquivo
`tests/CCChaos.Engine.Tests/DeveloperDateOverrideTests.cs` com 4 regressões
(sincronização, chuva fixa determinística, rejeição sem lançar e coleção candidata na
cena de despertar). O caminho do handler foi exercitado por invocação programática de
`ActivateDeveloperButton` (override de data, avanço canônico e override+avanço), sem
exceção e com transições/save válidos; o clique X11 real pós-correção não foi
reproduzido de forma confiável no ambiente mutter/Wayland e permanece **NOT VERIFIED**
(ver `docs/phases/28/PHASE28_TEST_PLAN.md`).

**Dicas e diagnósticos desativados por padrão (17/12/2026).** A pedido do proprietário,
`DemoUiState.ShowDiagnosticsAndHints` agora inicia `false` e o construtor de
`DemoUiState` aceita `showDiagnosticsAndHints` opcional (`false` por padrão). Com a
preferência desligada, o jogo interativo não mostra cabeçalho diagnóstico, legenda de
controles, janela de dicas nem overlay de F12; o menu Opções continua alternando a
preferência e persistindo em `title-options.json` quando aplicável, e preferências
salvas com valor explícito continuam respeitadas. Os modos scripted (`--frames`,
`--scene-cycles` e `--profile`) passam `showDiagnosticsAndHints: true` em `DemoGame`
para preservar a baseline diagnóstica da Fase 16E. A Engine não mudou (preferência e
apresentação pertencem ao Game). Testes atualizados em `DemoUiStateTests` e
`AtmosphereTests` (incluindo o construtor scripted); Debug/Release com 0 avisos/0
erros; **1.424/1.424** testes em Debug e Release, 0 falhas/skips; smoke isolado Release
de 180 frames terminou com exit 0 (`190 updates, 180 frames`, descarte limpo).

**Ajuste de teste (baú e portas da casa).** O baú saiu da casa e está em frente à
fachada em `Farm.tmj`, tile `(84,12)` (px `1344,192`), mantendo
`entityId=chest.farmhouse`/`containerId=farmhouse.chest` para compatibilidade; a célula
é sólida em `Obstacles` (42 células autorais) e a célula `(22,4)` da casa voltou a ser
livre. Em jogo novo, `Phase28TestChest` semeia 28 pilhas determinísticas (9
fertilizantes ×15, 3 aspersores ×3, 8 mudas ×5, 8 frutas ×5; 28 dos 36 slots);
`InitializeChests` aplica a semente apenas na criação do mundo e saves restaurados
preservam o conteúdo salvo sem reaplicá-la. `MapAssets.Transition` ganhou o booleano
opcional `requiresInteraction` (default `false`, tipo inválido rejeitado). As portas
`toFarmhouse` (Farm) e `toFarm` (Farmhouse) o declaram `true`; a região da porta da
Fazenda encolheu de 32×32 para 32×16 na linha 12 (colunas 82–83, vão real) e a saída
da casa permanece 32×16 no vão (linhas 20). `DemoScene.Update` não dispara transições
com `RequiresInteraction` por contato; o `CheckAction` consulta
`TransitionInteraction.Find` (jogador sobre a região ou tile alvo intersectando-a) e
os portais da estufa continuam automáticos. As dicas de `settings.json` mencionam a
porta. `README.md` e o roteiro manual foram atualizados; a inspeção manual do baú e
das portas permanece **NOT VERIFIED** e a arte, **BLOCKED_OWNER_ASSET**.

**Qualidade de colheita.** `CropQuality { Normal, Silver, Gold, Iridium }` e
`CropQualityPolicy` implementam as fórmulas e a ordem sequencial da referência:
Ouro → Prata condicional → Normal sem Deluxe; Irídio → Ouro → Prata com Deluxe.
O sorteio é determinístico por área/tile/dia/fase (`FarmingQualityRandom`, SplitMix64),
a qualidade é decidida só na colheita e entra na identidade do slot; qualidades
diferentes não fundem. O inventário, os baús, o save e a hotbar/menu do jogador
preservam qualidade e exibem ícone pelo novo `FarmingIconAtlas` quando o item tem
`iconFrame`; o tooltip continua com texto. `FarmingSkill.Level` é o ponto de consulta
da Fase 33, com nível 0 e sem XP/UI nova.

**Fertilizantes.** Nove itens camelCase (`fertilizerQualityBasic` etc.) em três
famílias, com `FertilizerCatalog`. `FarmTileState.FertilizerId` é persistido; um
fertilizante por tile; Basic/Quality exigem solo antes da emergência; Deluxe aceita
cultura crescida/madura. `FarmingGrowth.EffectivePhaseDays` aplica o orçamento
`ceil(total × modificador)`, reduz uma fase por passagem na ordem, no máximo três
passagens e mínimo de um dia por fase; Speed-Gro não reduz regrowth. A retenção
33/66/100% é determinística por área/tile/dia e só mantém água já existente. A
aplicação contextual rejeita sem consumir e as mensagens novas estão no JSON.
A qualidade do fertilizante participa do roll de colheita: `FarmingSession.Harvest`
passa `FertilizerCatalog.QualityLevel(tile.FertilizerId)` para `CropQualityPolicy`, e
um teste de integração prova que Deluxe altera o resultado determinístico esperado.
Na virada de estação externa, solo/cultura que não sobrevivem perdem o fertilizante;
solo já arado e vazio também perde o fertilizante na virada. A obtenção em jogo
(fontes/receitas) permanece **PARTIAL**: os itens existem no catálogo e o baú de teste
em jogo novo contém os nove fertilizantes, mas ainda não há loja, crafting ou grant
sandbox integrado. A validação Speed-Gro contra calendários
nomeados de Stardew continua **NOT VERIFIED** (o catálogo de conteúdo só tem os
cultivos genéricos A/B).

**Aspersores.** `SprinklerCatalog` define as coberturas 4 ortogonais, 8 no anel 3x3 e
24 na área 5x5, sempre sem o tile central. `SprinklerIrrigation.Apply` percorre os
objetos persistidos no `WorldState`, irriga somente solo arado e seco e é idempotente.
O `DayTransitionRunner` aplica a irrigação depois de `PrepareFarming` e antes da chuva,
cobrindo todas as áreas persistentes. `PlaceableCatalog`, três itens de aspersor,
colocação/retirada pelo fluxo contextual e persistência em `AreaWorldState` foram
integrados; o desenho no mundo usa os quadros 28–30 do `FarmingIconAtlas` provisório.
A aquisição normal continua **PARTIAL**: existe grant controlado apenas no sandbox
`--dev-tools`, sem loja/crafting. A inspeção visual manual permanece **NOT VERIFIED**.

**Árvores frutíferas.** O domínio em `Gameplay/Farming/FruitTrees` cobre oito espécies,
catálogo, regras de 3x3, estágios de 28 dias, multiplicadores de muda, produção/
qualidade por idade, coleta, remoção por machado/enxada e DTO de save. O catálogo de
itens ganhou 8 frutas e 8 mudas (com `iconFrame` 18–27); `DemoScene` planta mudas,
colhe por `CheckAction` e remove com machado/enxada, desenhando pelo `FruitTreeAtlas`
provisório (8 espécies × 4 estágios, 32×48). `DemoGame` e `DayTransitionRunner`
persistem e avançam a coleção global, com `LastAdvancedDay` idempotente. Mudas no
primeiro estágio devolvem apenas a muda da espécie quando removidas com machado; nos
demais estágios devolvem madeira + muda. Na estufa, o plantio é restrito por
`GreenhouseRules.CanPlantFruitTree` aos 18 slots periféricos, com `allowEdgeOverhang`
opcional para não quebrar a regra externa de borda. A arte autoral final e a inspeção
visual permanecem **BLOCKED_OWNER_ASSET / NOT VERIFIED**.

**Estufa.** O domínio em `Gameplay/Farming/Greenhouse` define 120 tiles internos 12x10,
moldura de um tile, faixa externa de dois tiles, 18 posições periféricas, estado
Unrestored/Restored, regras sem estação/chuva e DTO v1. O mapa `Content/Maps/Greenhouse.tmj`
tem 20x16, clima `protected`, interior de grama farmable 12x10 em (4,3), piso e parede
de madeira de um tile com vão de saída, exterior de terra e contorno de pedra; o portal
`Farm.tmj → greenhouse/start` e a volta `greenhouse/toFarm → farm/greenhouseDoor` são
reais. O portal agora é bloqueado quando a estufa está `Unrestored`, com aviso; o painel
sandbox (`--dev-tools`) ganhou o botão `Desbloquear estufa (sandbox)`. Novos jogos
começam `Unrestored`; saves antigos sem o campo usam `GreenhouseState.FromLegacySave()`
(restaurado). A captura `greenhouse2-0010.png` mostra a borda e o interior. A
divergência de árvores no centro ficou **NOT VERIFIED**; a restauração narrativa
da estufa, a recarga de água pelo ponto da estufa e o bloqueio de entrada
via F3 continuam pendentes. Status **PARTIAL / BLOCKED_OWNER_ASSET**.

**Sazonalidade e remoção.** As definições de cultura declaram `seasons`
(`spring`/`summer`/`fall`; inverno inválido para os cultivos atuais). Na virada externa
para estação não suportada, a cultura vira `CropState.IsDead=true` (sem apagar a
planta) e o fertilizante do tile é removido; cultura madura sobrevive se a estação
seguinte for permitida. Solo protegido da estufa preserva planta e fertilizante. Com a
picareta, planta morta é removida (`CropRemoved`), mantendo o solo arado; nova picareta
em solo vazio reseta para não arado (`SoilReset`). Cultura viva não é removida pela
picareta. A planta morta é desenhada pelo quadro 31 do `FarmingIconAtlas`.

**Save e integração.** `DemoSaveData` ganhou campos opcionais `Greenhouse` e
`FruitTrees`, com validação; `DemoGame.CaptureGameState`/`RestoreLoadedData` capturam e
restauram `_greenhouse` e `_fruitTrees`, e o runner publica o candidato avançado.
Saves antigos continuam válidos, incluindo `IsDead` no DTO de cultura e a migração de
estufa via `FromLegacySave`. Os novos atlas provisórios `Phase28Icons.png` (128×64) e
`FruitTrees.png` (128×384) entraram no `Content.mgcb`, no manifesto (45 entradas) e na
validação de conteúdo; `Content/Data/items.json` declara `iconTextureAsset` e
`iconFrame` para os 40 itens. Nenhuma autoridade de relógio, calendário, terreno,
inventário ou save foi duplicada; os sistemas novos usam `FarmingSession`,
`FarmingState`, `WorldState` e o `DayTransitionRunner` existentes.

**Verificação:** Debug e Release com 0 avisos/0 erros; **1.424/1.424** testes em cada
configuração, 0 falhas/skips (inclui as regressões de plantio, acumulação de clique
direito, `TransitionInteractionTests`, a semente do baú em `ChestTests` e as 4
regressões de `DeveloperDateOverrideTests`); `--validate-content` Release 0
erros/0 avisos. Smoke isolado de 180 frames em Release após a correção da devtools
terminou com exit 0 e descarte limpo (`214 updates, 180 frames`, recursos de cena
0/0/0 e `drawAllocated=0`; save temporário em `/tmp/opencode/fix-smoke`). A captura
`greenhouse2-0010.png` mostra a estufa em runtime. O perfil isolado pós-integração de 1.800 frames (anterior ao ajuste
de baú/portas, não reexecutado) concluiu em
background com exit 0, **22.995 updates / 1.800 frames**, descarte limpo e
`drawAllocated=0` nos quatro cenários; a apresentação sofreu throttling próximo de
1 FPS em três cenários (`inactiveUpdates=503`), com apenas `farmStable` em ~59 FPS /
60 UPS, portanto o resultado é evidência funcional/descarte, não benchmark de frame time
(o baseline anterior já tinha descarte limpo e `drawAllocated=0`). Qualidade, fertilizante, aspersor, árvore e estufa não tiveram
inspeção visual manual completa: a matriz visual desses sistemas permanece
**NOT VERIFIED / BLOCKED_OWNER_ASSET**, com PNGs provisórios sujeitos à arte autoral
do proprietário. O baú externo, a semente de jogo novo, a hitbox da porta, a
entrada/saída interativa, o plantio manual de mudas e a acumulação manual do clique
direito também não foram exercitados pelo agente; o checklist está em
`docs/phases/28/PHASE28_TEST_PLAN.md` e o sandbox `--dev-tools` permanece **NOT VERIFIED** neste
ajuste; o clique X11 real pós-correção do crash da devtools também ficou **NOT
VERIFIED**, enquanto o handler equivalente e a transação diária foram exercitados por
testes e invocação programática. Nenhum asset, PNG existente, save pessoal ou operação Git
mutável foi tocado. A Fase 28 continua aberta e a Fase 29 não foi iniciada.

## Colapso de energia às 02:00 sem fade-loop (14/12/2026)

O fade-out/fade-in repetido ao desmaiar acontecia quando a energia chegava a −15 no
mesmo update em que o relógio cruzava 26:00. O `DemoGame` pedia o colapso por energia
com a intenção `energyCollapse:true`; na tela preta, o `DayTransitionRunner` escolhia
sempre `PlanEnergyCollapse`, que exige um dia jogável e lança depois das 02:00. A falha
fazia fade-in, rearmava `_collapseBlocked` e repetia a mesma intenção para sempre, sem
publicar a cena de despertar.

O runner agora escolhe o plano canônico pelo horário: sono voluntário usa `PlanSleep`;
colapso por energia antes de 26:00 usa `PlanEnergyCollapse`; colapso por energia em ou
depois de 26:00 usa `PlanCollapse`. O restante da transação — candidato, validação,
gravação, publicação, despertar às 06:00, energia calculada e exaustão limpa — não
mudou. A correção é Game-only; a Engine não precisou de novo contrato.

`EnergyCollapseAtTwoAmUsesTheTimeCollapseAndStillWakesNextMorning` cobre o limite exato
com os mapas reais, energia −15, exaustão verdadeira e save de sucesso: a transação
publica uma vez, avança exatamente um dia, acorda às 06:00 com a energia calculada e
`isExhausted=false`.

**Verificação:** Debug e Release com 0 avisos/0 erros; **1.297/1.297** testes em cada
configuração, 0 falhas/skips; `--validate-content` 0 erros/0 avisos. A reprodução
visual manual do colapso exatamente às 02:00 permanece `PARTIAL / OWNER REVIEW
REQUIRED`; a evidência de runtime anterior mostra o fluxo canônico de colapso em dia
jogável (preto e despertar ao lado da cama às 06:00).

## Hitbox lateral de árvore e pedra (14/12/2026)

A dificuldade de acertar árvore e pedra pelas laterais vinha de o alvo de ferramenta
resolver um único tile e o recurso só aceitar a célula sólida. A árvore ocupa 3x4 com
bloqueio no centro da base; a pedra 2x2 compacta tem bloqueio na base esquerda. Um golpe
na célula imediatamente ao lado (ou uma linha acima/abaixo, no caso da pedra) não
encontrava o recurso, embora o visual estivesse ali.

`ResourceTargeting` (Game) mantém o alvo exato como prioridade e, quando ele não tem
recurso, testa as duas células **perpendiculares** ao facing travado. A tolerância só
vale para o `ToolItemId` correto do tipo, então machado não ganha a área da picareta e
enxada não intercepta recursos. O eixo frontal continua com um tile: não foi aumentado
o alcance seguro, e a colisão, o save, o loot e a apresentação não mudaram. A mudança é
Game-specific; a Engine não precisou de novo contrato.

`ResourceTargetingTests` cobre árvore abaixo-esquerda/abaixo-direita, ombro lateral,
pedra acima/abaixo, ferramenta errada, facing diagonal, recurso removido, preservação
do alcance frontal e mutação real pelo `ResourceActionExecutor` com limpeza apenas da
célula sólida. Verificação: Debug e Release com 0 avisos/0 erros; **1.296/1.296**
testes em cada configuração, 0 falhas/skips; `--validate-content` 0/0. A inspeção
manual da sensação de alvo permanece `PARTIAL / OWNER REVIEW REQUIRED`.

## Colapso, pedras comuns, toco e sono na cama (13/12/2026)

Este lote fecha quatro itens da Fase 27 sem iniciar a Fase 28 e sem declarar aceite.
A correção de colapso introduz um fade de apresentação reutilizável na Engine e mantém
uma única transação de dia no Game.

**Colapso.** A causa do congelamento percebido era a transição síncrona disparada no
próprio update, sem estado visual de saída: a construção/validação/gravação do candidato
bloqueava o loop e uma falha deixava o gameplay bloqueado em retry, sem tela preta. O
`ScreenFade` público da Engine fornece `FadeOut` (420 ms), `Black` e `FadeIn` (320 ms),
com um único `ReadyToTransition`. O `DemoGame` agenda a intenção (`voluntarySleep` ou
`energyCollapse`), pausa o gameplay, desenha preto no passe de UI e só então chama o
`DayTransitionRunner` canônico. Sucesso publica a cena de despertar sob o preto e faz
fade-in; falha também faz fade-in e preserva o retry do colapso. O despertar usa o spawn
`wake` da Fazenda/Casa, 06:00, `CalculateWakeEnergy` e limpeza de exaustão somente após
a publicação. O fluxo foi exercitado em runtime com uma fixture isolada e um gatilho
sintético temporário, removido do código final: a captura mostra a tela totalmente
preta e, em seguida, o jogador ao lado da cama na Casa da Fazenda às 06:00, com
`Energia 135/270` e exaustão limpa. A interação manual completa do colapso e do sono
permanece `PARTIAL / OWNER REVIEW REQUIRED`; XTEST/Mutter não ativou o SDL de forma
confiável.

**Pedras comuns.** `ResourcePresentation` mantém a autoria 2x2, mas desenha as pedras
com divisor inteiro 2: cada célula nativa vira um destino 8x8, formando um sprite 16x16
apoiado na única célula de colisão inferior esquerda. `TileMapRenderer` ganhou
`TileSize` e uma sobrecarga de desenho por destino; nenhum PNG/atlas foi editado. A
colisão, o alvo, o ID persistente e o loot continuam os mesmos; o Y-sort usa a âncora
inferior original. A captura `rock2-0006.png` mostra a pedra compacta acima do jogador.

**Toco.** O recorte comparava a linha local do toco (3) com a linha absoluta da camada
(31), então desenhava a árvore inteira. `RebuildStaticDrawItems` agora passa
`TileY + VisibleMinimumRow` e o `DrawItem` compara linhas absolutas. A captura
`stump4-0010.png` mostra somente a base do tronco, sem copa nem parte superior; a
colisão e os 5 golpes restantes do toco não mudaram.

**Cama.** `BedInteraction` encontra o prop estável `bed.farmhouse`, usa a footprint
inflada pelo alcance e exige linha de visão; sem o prop, conserva o ponto de sono
autoral como compatibilidade. O alvo da linha de visão é o ponto exterior mais próximo
da footprint, nunca o centro da cama: o centro é sólido e fazia a checagem falhar
sempre. `BedInteractionTests` cobre o grid real da Casa da Fazenda a partir de três
lados. `CheckAction` abre o mesmo modal de confirmação, não inicia durante timeline de
ferramenta, e cancelar não altera estado. Confirmar agenda o fade e a transição
canônica de sono. A captura `bed2-0005.png` mostra a cama e o jogador no ponto seguro;
a sequência interativa completa permanece `PARTIAL / OWNER REVIEW REQUIRED`.

**Verificação:** Debug e Release com 0 avisos/0 erros; **1.290/1.290** testes em cada
configuração, 0 falhas/skips; `--validate-content` 0/0. Capturas de runtime em
`/tmp/opencode/ccchaos-phase27-visual/{rock2,stump4,bed2,collapse}`; o colapso teve
tela preta e despertar às 06:00 ao lado da cama com 135/270, obtidos por gatilho
sintético temporário removido do código final. O sono confirmado por input real e a
cadência de golpes permanecem `PARTIAL / OWNER REVIEW REQUIRED`. Nenhum save pessoal,
asset autoral ou operação Git mutativa foi tocado. A Fase 27 continua aberta.

## Energia do jogador e cadência de ferramentas (13/12/2026)

Este lote da estabilização da Fase 27 adiciona dois subsistemas independentes, ambos
Game-owned e integrados pelo ciclo de ação: um recurso real de energia persistido e
exibido no HUD, e uma linha de tempo de uso de ferramenta que impede golpes instantâneos
ou múltiplas mutações por spam/hold. A referência funcional foi Stardew Valley PC 1.6,
com adaptações registradas quando o CCChaos ainda não possui o sistema correspondente.
Não foram adicionados skills/proficiências, alimentos, receitas, economia, vara de pesca,
foice, upgrades ou capacidade de água do regador; não há assets novos.

**Energia.** `PlayerEnergyState` começa em 270/270, mantém `CurrentEnergy` fracionário,
`MaximumEnergy` explícito e `IsExhausted` persistente até o sono. O valor pode cruzar
zero e chegar a −15 para o colapso canônico; a persistência rejeita energia ≤ −15, pois
esse estado encerra o dia. Gastar uma ferramenta não bloqueia o uso por si só; restaurar
acima de zero devolve o movimento, mas a exaustão continua e mantém as ferramentas mais
lentas. O HUD desenha uma barra verde de 96×14 à esquerda da barra de vida, no passe de
UI (screen-space), com amarelo abaixo de 20 e vermelho abaixo de 15; o tooltip reserva a
união dos dois retângulos. A barra não usa a câmera e foi capturada em 100%, 75% e 150%
de escala de UI e em 75%/200% de zoom do mundo.

**Persistência e sono.** `EnergySaveData` v1 é opcional no envelope v1. Save legado sem
o campo carrega 270/270/não exausto; campo presente e nulo, valores não finitos, máximo
inválido, exaustão incoerente ou energia ≤ −15 são rejeitados antes da publicação. O
`DayTransitionRunner` calcula a energia do novo dia pelo relógio canônico: até 00:00,
recuperação integral; depois, passos de 10 minutos com as penalidades documentadas
(25% às 01:00 e 50% às 02:00), somadas à penalidade de 50% por exaustão. Fora da exaustão,
o valor atual nunca é reduzido pelo cálculo; o novo dia tem no mínimo 1. O candidato é
validado e gravado antes de publicar a cena e a energia; falha de escrita/validação
preserva o estado vivo. Energia ≤ −15 aciona a mesma transação canônica antes das 02:00,
com flag de retry própria, sem duplicar HP, sono ou colapso por horário.

**Cadência.** `ToolActionState` (Game) reutiliza o `AttackTimeline` genérico da Engine.
Ferramentas pesadas levam 475 ms: machado/picareta/enxada para baixo usam
230/40/205 ms (preparação/ativa/recuperação), e as demais direções 180/40/255 ms. O
regador usa 675 ms (175/40/460) e sementes usam 300 ms (120/40/140). A exaustão multiplica
preparação e recuperação por 1,5. O item, a direção e o tile são travados na aceitação;
não há fila nem reinício, o movimento/animação ficam bloqueados durante a ação, e o
impacto é emitido no máximo uma vez, mesmo com catch-up ou vários updates. O alvo é
revalidado no impacto; cancelar antes dele não muta o mundo nem cobra energia, cancelar
depois preserva a mutação já aplicada. Custos no impacto: machado/picareta 2 em sucesso e
1 em falha resolvida; enxada 2; regador 2 somente em rega efetiva; sementes, espada e item
vazio 0. A espada continua no caminho de combate existente.

**Ownership:** Game **NEW/EXTEND** para energia, custos, HUD, sono/colapso, save e
`ToolActionState`; Engine **KEEP** para `AttackTimeline`, `HealthState`, `SimulationClock`,
câmera, renderer e store, pois os contratos existentes já atendiam. Nenhuma regra de
Stardew, custo concreto ou política agrícola foi colocada na Engine.

**Verificação:** builds Debug/Release com 0 avisos/0 erros; **1.274/1.274** testes em
Debug e **1.274/1.274** em Release, 0 falhas/0 skips; `--validate-content` Release com
0 erros/0 avisos. Smoke isolado de 180 frames (`239 updates/180 frames`) e perfil de
atmosfera de 1.800 frames (`1.929 updates/1.800 frames`, clima Rain, `restored=true`,
`peakParticles=165`, `droppedParticles=0`, save de 7.338 bytes) encerraram com código 0 e
descarte limpo; o pico isolado de frame do perfil é o throttling já conhecido, não um
benchmark. O perfil de cena de 100 ciclos também encerrou limpo. As capturas reais do HUD
estão em `/tmp/opencode/ccchaos-energy-hud-capture2/energy-0010.png` (270/270),
`/tmp/opencode/ccchaos-energy-low-capture/low-0010.png` (10/270),
`/tmp/opencode/ccchaos-energy-zero-capture2/zero-0010.png` (0/270),
`/tmp/opencode/ccchaos-energy-ui150-zoom75-capture/ui150z75-0000.png` e
`/tmp/opencode/ccchaos-energy-ui75-zoom200-capture/ui75z200-0000.png`. A inspeção visual
da cadência de golpes e a aceitação estética do HUD permanecem
`PARTIAL / OWNER REVIEW REQUIRED`; não foram adicionados assets, saves pessoais ou
operações Git. A Fase 27 continua aberta e a Fase 28 não foi iniciada.

## Reorganização agrícola da Fazenda (13/12/2026)

Este lote corretivo da Fase 27 atua somente na composição Game-owned da Fazenda; não
é recolorização de arte e não cria sistemas de farming. A causa da leitura fragmentada
do mapa e do menu Mapa era o gerador `scripts/generate_phase25_content.py`: as quatro
regiões de farmland eram preenchidas com terra marrom (`dirt`) e o restante do terreno
recebia manchas senoidais aleatórias de terra, além dos caminhos. O mapa do menu é
derivado do TMJ real, portanto herdava exatamente essa fragmentação.

A composição agora mantém uma **área agrícola contínua dominante** de grama farmável,
delimitada por caminhos e recursos, com os quatro IDs de região preservados:
`farm.main` em (9,20) 35×27, `farm.centralClearing` em (44,20) 16×27,
`farm.southClearing` em (40,47) 18×10 e `farm.eastClearing` em (65,24) 12×9. Main e
central são adjacentes e formam 51×27; south continua abaixo, e east permanece uma
clareira secundária. O total do catálogo subiu de 858 para **1.665 células**, com
componentes contíguos `[1.557, 108]`, maior componente de 1.557 e maior retângulo de
51×27. A terra deixou de ser o preenchimento do campo: restaram somente caminhos
intencionais (423 células, um único componente) e nenhuma mancha marrom aleatória.
A rede de caminhos contorna o campo e liga casa, lago, clareira leste, treino e sul;
a placa foi movida para (63,31), e recursos continuam nas margens em zonas explícitas.

**Compatibilidade:** todas as 858 células de cultivo antigas continuam cobertas pelo
novo catálogo (nenhuma célula perdida), preservando plantações de saves existentes;
`farm.main` e `farm.centralClearing` são apenas IDs de autoria, não são persistidos.
Os IDs fixos `farm.tree.west_a`, `farm.tree.west_b` e `farm.rock.west` e suas células
foram mantidos; instâncias geradas podem mudar de célula, mas o save as reidrata pelo
ID estável. `contentRevision=phase25-1` não foi alterado.

**Ownership:** Game **EXTEND** no gerador, `Farm.tmj`, `farmland.json`, `resources.json`
e testes de conteúdo; a Engine foi **KEEP**, pois reader Tiled, semântica de terreno,
colisão, BFS e catálogo já atendiam. Nenhum asset/PNG, save pessoal ou contrato de
Engine foi alterado.

**Verificação:** gerador executado duas vezes com `--regenerate-world` e hashes
idênticos para `Farm.tmj`, `farmland.json`, `resources.json` e `props.json`; builds
Debug/Release 0 avisos/0 erros; **1.245/1.245** testes em Debug e **1.245/1.245** em
Release, 0 falhas/0 skips; `--validate-content` Release 0 erros/0 avisos; smoke
isolado `--frames 180` estável a 60 FPS/UPS com descarte limpo. A captura real do
menu (`--player-menu-tour`, 34 PNGs internos 480×270) mostra a aba Mapa com campo verde
contínuo, caminhos coerentes, lagos e casa, sem retângulos marrons fragmentados. Uma
captura real do mundo confirma o campo no runtime, mas o cabeçalho/instruções de
diagnóstico cobre a parte superior; a inspeção visual do mundo fica
`PARTIAL / OWNER REVIEW REQUIRED`, sem declarar aceite estético. A Fase 27 permanece
aberta; a Fase 28 não foi iniciada.

## Identidade de versão 0.2.7.2 (13/12/2026)

Por solicitação do proprietário, a identidade de desenvolvimento do projeto passou de
`0.2.5` para `0.2.7.2` em `Directory.Build.props` (`Version`, `PackageVersion`,
`AssemblyVersion`, `FileVersion` e `InformationalVersion`). O painel Developer Tools
e os comandos/versão de aceite do README refletem a nova identidade. O pipeline local
de publicação passou a aceitar versões com quatro componentes numéricos e usa o
caminho absoluto do projeto, preservando a execução fora da raiz do repositório.
Os registros históricos da Fase 25 continuam mencionando `0.2.5`, que é a versão
daquele lote, e não foram reescritos.

**Verificação:** build Debug 0 avisos/0 erros; build Release 0 avisos/0 erros;
1.245/1.245 testes em Debug e 1.245/1.245 em Release; `--version` de desenvolvimento
retornou `CCChaos.Game 0.2.7.2`; testes Python do pipeline de release 7/7. Nenhum
save, schema, asset, conteúdo de arte ou regra de gameplay foi alterado. A Fase 27
permanece aberta e aguardando revisão visual do proprietário; a Fase 28 não foi
iniciada. As alterações desta identidade ainda não foram commitadas.

## Estabilização visual da Fase 27 — passos e jitter sob zoom (13/12/2026)

Este lote continua a estabilização da Fase 27. No início, a árvore tinha as oito
modificações do lote anterior (`Camera2D`, `DemoScene`, `SceneEffects`, dois testes,
três documentos) e dois arquivos não rastreados preservados: o roadmap do proprietário
e `tests/CCChaos.Engine.Contracts.Tests/CameraPixelAlignmentTests.cs`. Baseline
histórica do lote anterior: 1.234 testes em Debug e Release. Branch `main`, `HEAD
5685fd3`, versão 0.2.5, SDK 10.0.403/runtime 10.0.14 e MonoGame DesktopGL 3.8.6.
Nenhum asset, save pessoal ou operação de Git foi alterado.

**Bug A — poeira dos passos sobre a frente do personagem.** O personagem caminhando
para baixo emitia poeira no ponto dos pés, mas `SceneEffects.Walk` a colocava no pool
mundial genérico e `DrawWorld` desenhava esse pool depois de todo o merge ordenado.
Assim, a poeira aparecia por cima de qualquer corpo, com a frente virada para a câmera.
A correção separa um pool `_steps` (capacidade 64) com a mesma `ParticlePool`, adiciona
`Particle.DepthY` como âncora fixa dos pés no instante da emissão e insere cada passo no
`_drawOrder` do `DemoScene` como um `DrawItem`. A chave é `DepthY` (pés), portanto o
passo é desenhado antes do jogador, cuja chave é `Entity.Position.Y + Size.Y`; objetos
com pés mais baixos continuam na frente. `DrawFootstep` reutiliza o visual anterior,
projeta pela câmera uma única vez e arredonda após o zoom. `DrawWorld` não desenha mais
passos, e o pool continua a ser limpo em `Clear`/troca de cena.

**Bug B — tremulação do jogador no zoom mínimo/máximo com a câmera seguindo.** A causa
não era a origem da câmera (já alinhada após o zoom), mas o sprite do jogador:
`DemoCharacter.Draw` arredondava `Entity.Position` em pixels do mundo *antes* de a
câmera projetar e quantizar a origem. Em zooms fracionários, dois arredondamentos em
pontos diferentes faziam o jogador alternar ou recuar um pixel em relação ao cenário
enquanto a câmera rolava. A posição autoritativa de física/collision permanece
contínua. A Engine ganhou `Camera2D.SnapWorldPosition`, que projeta, arredonda para o
pixel interno e volta ao mundo; `DemoCharacter` e inimigos móveis usam esse ponto de
desenho, e a matriz/`WorldToInternal`/culling continuam compartilhando a mesma origem.
Não há segunda câmera, offset fixo, redução de opacidade ou mudança de velocidade.

**Ownership:** Engine **EXTEND** em `Camera2D` (`SnapWorldPosition`) e em
`ParticlePool`/`Particle` (`DepthY` e `Capacity`); Game **EXTEND** em `SceneEffects`
(pool de passos, emissão, desenho e chave), `DemoCharacter` (snap de apresentação),
`DemoScene` (merge de profundidade) e no desenho de inimigos. `SpriteRenderer`,
resolução interna, `PointClamp`, UI scale, clima mundial, física, colisão e targeting
foram mantidos (KEEP). Nenhuma dependência Engine → Game foi criada.

**Verificação deste lote:** builds Debug/Release sem avisos/erros; testes totais
**1.245/1.245** em Debug e **1.245/1.245** em Release, 0 falhas/0 skips. O projeto
Engine-only cobre 75/100/125/200% para o snap e para o jogador seguido, além de câmera
fixa sem retrocesso; os testes de atmosfera cobrem o pool de passos, âncora fixa,
remoção do pool mundial, molhado e limite de capacidade. `--validate-content` Release:
0 erros/0 avisos. Smoke `--frames 180` isolado: 60 FPS/UPS, 186 updates/180 frames,
descarte limpo. `--profile-atmosphere 1800`: chuva, 2 transições, `restored=true`, pico
de 272 partículas, 0 descartes, descarte limpo; `farmStable` teve um pico de 1 s no
aquecimento (FPS 57,7), mediana de 16,67 ms e draw médio de 0,92 ms. `--scene-cycles
100`: 100 transições (50 Fazenda/50 Casa), 1 redimensionamento, 2 trocas de escala,
zero chuva na casa, 21 reproduções na Fazenda, heap estável (~23,3–23,7 MiB) e descarte
limpo; o terminal registrou o throttling histórico de 1 FPS durante a prova.
Perfis sintéticos adicionais a 75% e 200% de zoom, com UI 150%, passaram 201 amostras
de caminhada a ~60 FPS, pico de 11 partículas e 0 descartes.

**Validação visual (parcial).** Capturas reais da janela via Xlib/Pillow no Xwayland,
com `SDL_VIDEODRIVER=x11` e `vblank_mode=0`, usando uma cópia temporária do código para
um roteiro sintético que caminha para baixo/cima (o repositório não foi alterado para
isso). A 100%, 75% e 200% de zoom, o retângulo do tronco ficou fixo em,
respectivamente, `(515,510)-(526,517)`, `(513,506)-(520,511)` e
`(525,526)-(548,533)` durante dezenas de frames, enquanto o cenário rolava; a poeira
apareceu abaixo dos pés e não sobre o tronco nas subidas/descidas observadas. A 150% de
UI, o texto permaneceu legível em 48 frames. O teste interativo por XTEST não recebe
foco do Mutter/Xwayland; as capturas são de roteiro sintético, não de jogo manual. A
matriz de inspeção visual (movimento contínuo, todas as direções, resize, clima e
interior) permanece `PARTIAL / OWNER REVIEW REQUIRED`.

Nenhum defeito fora dos dois alvos foi incluído. Próximo passo permitido: revisão
visual do proprietário; a Fase 27 permanece aberta e a Fase 28 não foi iniciada.

## Estabilização visual da Fase 27 — câmera pixel-aligned e clima (12/12/2026)

Este lote permanece dentro da Fase 27. Baseline: `main`, `HEAD 5685fd3`, versão
0.2.5, .NET SDK 10.0.403/runtime 10.0.14 e MonoGame DesktopGL 3.8.6. O working
tree inicial tinha somente o arquivo não rastreado
`docs/planning/CCChaos_Roadmap_Longo_Prazo_Fases_27-51.md`; ele foi preservado. A baseline
passou 1.202 testes em Debug e Release, sem falhas ou skips.

**Bug A — nitidez e movimento da câmera.** A resolução lógica continua fixa em
480×270; `SpriteRenderer` usa um único `RenderTarget2D` nesse tamanho e `PointClamp`
na composição final. O zoom 75–200% entra uma vez na matriz de `Camera2D`; a UI
75–150% fica no passe separado. A causa confirmada no código era arredondar a
origem da câmera em pixels do mundo antes do zoom: por exemplo, um passo mundial
com zoom de 125% movia a origem 1,25 pixels internos e mudava a fase de amostragem.
`Camera2D` agora alinha a origem depois do zoom (`round(Position × Zoom)`), e usa
esse mesmo valor na matriz, conversões, targeting e culling; o clamp evita avançar
a origem além da borda do mapa. UI scale, opções salvas e valores de zoom não foram
alterados. Ampliação fracionária ainda reparte texels em larguras internas diferentes;
`Fit` também pode dar larguras físicas diferentes. Ambos usam nearest-neighbor sem
blur; o modo `Integer` continua sendo a escolha para blocos físicos uniformes.

**Bug B — precipitação aparentemente presa ao jogador.** `SceneEffects` criava chuva
e neve em coordenadas internas e `DrawAir` usava overlay sem câmera. Como o jogador
fica centralizado, o cenário se movia por trás de partículas fixas à tela. A causa
confirma a observação visual do proprietário. O pool climático agora armazena
posições e trajetórias em coordenadas do mundo; cada atualização emite sobre a área
mundial visível, converte velocidade/distribuição pelo zoom e não altera partículas
existentes ao mudar a câmera. `DrawAir` projeta cada posição uma vez pela câmera e
alinha o draw à viewport. Uma mudança para sol (incluindo áreas internas/protegidas)
ou para outro tipo de clima limpa o pool antigo; partículas de ação continuam no
pool mundial existente. A margem de culling do `DrawAir` considera a metade do frame
escalada pelo zoom (`ceil(8 × Zoom) + 4`) para não remover gotas/flocos que ainda
tocam a borda visível. Nenhuma regra de agricultura/clima ou arte mudou.

**Ownership:** `Camera2D` foi estendida na Engine por ser transformação genérica; o
projeto `CCChaos.Engine.Contracts.Tests` referencia somente a Engine. Composição,
distribuição e limpeza de clima foram estendidas no Game (`SceneEffects`/`DemoScene`).
`SpriteRenderer`, resolução interna, viewport, escala UI, preferências e `ParticlePool`
foram mantidos; não há dependência Engine → Game.

**Verificação deste lote:** baseline Debug/Release: 1.202/1.202 aprovados. Após as
correções, Debug e Release passaram 1.234/1.234 testes, 0 falhas/0 skips; o projeto
Engine-only cobre 27 casos de zoom e clamp, e o novo caso garante que trocar o tipo
de precipitação não mistura os dois pools. A validação de conteúdo Release terminou
com 0 erros/0 avisos. O smoke final `--frames 180` (save isolado) encerrou com código
0, 60 FPS/UPS, 186 updates/180 frames e descarte limpo (cenas/texturas/entidades/luz
= 0). O roteiro `--profile-atmosphere 1800` no código final confirmou chuva, queda,
agricultura, 2 trocas de cena e restauração (`restored=true`), pico de 272 partículas,
0 descartes e save de 7.224 bytes; `farmStable` mediu 60 FPS, draw médio de 0,91 ms e
0 bytes alocados no draw. `--scene-cycles 100` concluiu 100 transições (50 Fazenda/50
Casa), com uma cena/textura ativa, 1 redimensionamento, 2 trocas de escala, zero chuva
na casa, 34 reproduções de chuva na Fazenda e heap estável (~23,9 MiB), encerrando com
código 0. Uma primeira repetição do perfil em janela desfocada rodou a 1 FPS,
atravessou a virada das 2h e falhou o invariante do próprio roteiro (3 transições,
`restored=false`); repetida com `SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS=0` e
`vblank_mode=0`, passou como acima. O proprietário confirmou a persistência visual do
sintoma antes da correção. Minha captura X11 tentou ocorrer com o jogo aberto, mas
retornou a tela preta e o runtime reportou falha Mesa/Dri3 (`crocus`); portanto não é
evidência visual pós-correção. A matriz manual de UI 75/100/150%, zoom 75/100/200%,
combinações, resize, chuva/neve, movimento de câmera e entrada/saída da casa segue
`PARTIAL / OWNER REVIEW REQUIRED`.

Nenhum asset, save pessoal ou histórico/índice Git foi alterado. Nenhum defeito
adicional fora dos dois alvos foi incluído. Próximo passo permitido: revisão visual
do proprietário nos cenários da matriz acima; a Fase 27 permanece aberta e a Fase 28
não foi iniciada.

## Fase 27 — Developer Sandbox & Runtime Control Panel (10/12/2026)

Implementação local sobre a baseline real `HEAD 755b9e6`, branch `main`, tag local
mais recente `phase-25`; a baseline histórica informada (`7b778e7`) não corresponde
ao HEAD atual. A árvore estava limpa no início da Fase 27. A versão continua
**0.2.5**. SDK efetivo: .NET 10.0.403 / runtime 10.0.14; MonoGame DesktopGL 3.8.6.
O código da fase foi commitado em `3332950` (`feat: add phase 27 developer sandbox`),
sem tag ou push. A Fase 28 não foi iniciada. O ajuste atual do launcher padrão está
implementado na árvore local, ainda sem commit adicional.

### Ajuste pós-commit — Developer Tools por padrão no launcher

Por solicitação do proprietário, `./play` e `./play --release` agora passam
`--dev-tools` por padrão e criam sandbox temporário novo por execução. Use
`--no-dev-tools` para desativar no launcher. `--personal` desativa o padrão para
proteger saves pessoais; solicitar `--dev-tools` junto a `--personal` continua
sendo recusado. Chamadas diretas ao `CCChaos.Game` e pacotes publicados continuam
com a ferramenta desligada sem `--dev-tools`. Este ajuste é de lançamento e não
altera a versão 0.2.5 nem os resultados de verificação registrados abaixo.

### Ajuste solicitado — alterações continuam após fechar o painel

O fechamento da janela não limpa previews de estação, horário ou clima, nem o
overlay de colisão; eles permanecem ativos na sessão até o respectivo botão limpar
ou alternar, ou até trocar/reiniciar a sessão. Aplicar o clima selecionado agora
altera o `ValleyWeather` autoritativo para hoje ou amanhã, atualiza a cena e os
canais de áudio, e permanece depois de fechar o painel. O botão de desfazer restaura
somente o clima anterior, com identidade de sessão/perfil. Override de hoje não
irriga retroativamente; override de amanhã só produz consequências no
`DayTransitionRunner`. O formato Weather v2 aceita saves v1 anteriores e grava os
marcadores necessários de override/efeitos. As mudanças ficam dirty e são gravadas
pelo botão Salvar sandbox ou pelo fluxo normal de sono/colapso, nunca automaticamente
ao fechar o painel.

**Verificação do ajuste:** builds Debug/Release passaram sem warnings/erros;
`dotnet test --solution CCChaos.sln --no-restore` passou em ambas: 1.202 testes,
0 falhas e 0 skips em cada configuração. Isso inclui round-trip do override
climático, leitura do Weather v1, chuva de hoje sem irrigação retroativa e previsão
chuvosa consumida pelo runner diário canônico. `./play --frames 180` abriu a Fazenda
com Developer Tools habilitado em sandbox temporário e encerrou normalmente: 231 updates/180 frames,
recursos de cena/iluminação 0 no descarte. O primeiro draw levou ~8,5 s; frames
seguintes ficaram entre 57,8 e 60,4 FPS, sem usar a janela inicial como benchmark.
O smoke não enviou `I` nem cliques; abrir o painel e selecionar/aplicar/fechar e
observar a tela continuam pendentes de verificação visual/input.

### Ownership e capacidades conferidas (Gate A)

| Sistema | Estado/API real | Dono e segurança no painel |
|---|---|---|
| Tempo/calendário | Disponível: `SimulationClock` é único, taxa 600/7, 06:00–26:00; `GameCalendar` representa 4×28 dias e formata 24:00–26:00. Dia da semana não é fornecido. | Engine mantém relógio/scheduler; Game mantém data, sono e política. O painel pausa o relógio existente. |
| Agenda/scheduler e fim do dia | Disponível: `SimulationScheduler`, `NpcScheduleRunner`, `DayTransitionRunner.TryRun`; sono e colapso usam a transação canônica. | Game. O step +10 min despacha relógio/scheduler/agendas e reconcilia; avanço de dia processa uma transição por chamada. |
| Clima | Disponível: `ValleyWeather`, previsão e overrides de hoje/amanhã para `Sunny`, `Rain`, `Wind`, `Storm`, `Snow`. | Game. Preview visual persiste até ser limpo; override atual é não simulado, override de previsão é consumido na transição canônica. Chuva não retroage. |
| Mundo/áreas | Disponível: `WorldState`, `AreaWorldState`, `AreaGraph`; áreas reais confirmadas `farm` e `farmhouse`. | Dados e destinos no Game; Engine fornece grafo/cenas. Warp usa spawn declarado e cena candidata. |
| Agricultura/recursos | Disponível: `FarmingSession`, `FarmingState`, `ResourceSession`, obstáculos e drops. | Game. Painel lê contagem, tile/cultivo/umidade e, quando selecionado, ID/estágio/HP/colisão do recurso; crescimento/destruição só pelos caminhos de gameplay/transição existentes. Sem comando instantâneo. |
| Inventário/hotbar/baú | Disponível: 12 slots, seleção real e baú persistente de 36 slots; `ChestStore.Count`. | Regras no Game, contêiner/transferência na Engine. Painel lê slots/seleção e move a hotbar; grant, transferência ou reset de recurso não foram adicionados. |
| Jogador/HP | Disponível: posição, perfil e `PlayerCombatState.RestoreFull`. | Game. A cura de teste é opt-in, sandbox-only, cria checkpoint e fica dirty; bloqueada se combate não puder ser capturado integralmente. |
| NPC/agenda/navegação | Disponível: roster atual, diálogo, `NpcScheduleRunner`, BFS e `NpcPatrolNavigator`. | Game para NPC e agendas; Engine para follower BFS. Painel lista área, posição, compromisso e estado do path; sem teleporte/edição social. |
| Combate | Parcial: treino com gel/espada e boneco existem, mas só com `--combat-demo`; IA/timers do inimigo não são totalmente persistidos. | Game. Página é diagnóstica; snapshots/transições bloqueiam IA ativa, ação/timers transitórios ou boneco ferido. Nenhum inimigo permanente foi criado. |
| Luzes/partículas/render | Parcial: `Light2D`, `ParticlePool`, renderer/depth e colisão existem. | Engine mantém mecanismos; Game compõe clima e efeitos. O painel mede contadores disponíveis e oferece só overlay de colisão; depth/nav/footprints/luz não têm overlay aqui. |
| Áudio/métricas | Parcial: contagem de canais próprios, luzes e partículas está exposta; `FrameDiagnostics` tem acumuladores e snapshot não consumidor. | Engine para medições genéricas. Média/acumuladores são reais; P95/GC por frame não são medidos e aparecem explicitamente assim. |
| Saves/perfis | Disponível: `SaveStore`, catálogo local e transação de publicação existentes. | Host seleciona sandbox temporário por `--dev-tools`; o Game grava apenas o slot escolhido. Rewind é memória; avançar dia grava pelo runner no sandbox. |

### Implementação e semânticas (Gates B–G)

| Gate | Resultado | Evidência/limite |
|---|---|---|
| A — auditoria | PASS documental | Contratos, owners, `I` livre e referência Stardew/CJB confrontados com código/HEAD. |
| B — painel/flag/sandbox | PARTIAL | Painel habilitado por padrão no `./play`, `--no-dev-tools` para desligar e sandbox novo por execução; abrir/fechar com tecla, foco/modal e save isolado em interação não capturados. |
| C — calendário/tempo | PARTIAL | Controles usam calendar/clock reais e testes de estado passam; rollover/step/override pelo painel sem input automatizado. |
| D — clima | PARTIAL | Enum e forecast reais; preview visual separado; override persistido de hoje/amanhã e desfazer por checkpoint climático. Testes cobrem round-trip, solo sem efeito retroativo e aplicação de chuva de previsão na transição canônica. Interação em runtime ainda sem captura. |
| E — avanço/rewind | PARTIAL, condicionado | Dia usa transação canônica; snapshots/hash/candidatos e teto 7 implementados; sem ciclo runtime completo comparado. Combate transitório bloqueia captura completa. |
| F — showcase | PARTIAL | Nove páginas consultam dados reais e expõem cura/hotbar/warp/overlay e override climático; grants, teleporte NPC, reset de recurso, ações de combate e outros overlays ausentes ficam indisponíveis. |
| G — Engine/testes/desempenho | PARTIAL | Engine-only contracts, builds/testes/content e smokes PASS. Overhead aberto/fechado, P95, foco, ciclos de UI e runtime Windows não verificados. |
| H — docs/capturas | PARTIAL | README, progresso, arquitetura, guia, decisão e AGENTS atualizados. Capturas reais abaixo NOT VERIFIED; roteiro manual incluso. |

- `I` abre/fecha o painel quando o host habilita `--dev-tools` (o launcher `./play`
  faz isso por padrão), em sessão jogável, janela ativa e sem outro modal, transição,
  derrota ou captura de texto. `--no-dev-tools` deixa a tecla sem consumo no launcher.
  `Esc`, Tab/Shift+Tab, setas, Enter/Espaço,
  clique e roda ficam consumidos pelo modal. HUD e preview não recebem input do mundo.
- O mundo para pela pausa do `SimulationClock` existente e retoma no update normal,
  sem compensar tempo real. Preview sazonal, horário, clima e overlay permanecem
  ativos ao fechar, até limpar/toggle ou trocar a sessão. Preview de clima afeta
  paleta/luz; precipitação e áudio de preview não são implementados. Clima atual e
  previsão aparecem separados.
- Tempo oferece step processado de 10 minutos; data/hora diretas são `OVERRIDE —
  NOT SIMULATED`, validadas e com checkpoint reversível. Avançar 1 ou 3 dias chama
  `TryStartDayTransition`/`DayTransitionRunner`; dias múltiplos são individuais,
  canceláveis entre fronteiras atômicas. `Winter 28 → Spring 1` permanece no
  calendário autoritativo. Não existe botão de override persistente de clima.
- Rewind guarda até sete snapshots em memória, por sessão/perfil, antes de toda
  transição canônica quando Developer Tools está habilitado. O estado combina o
  `DemoSaveData` validado, runtime de NPC (rota/cursor BFS, agenda, facing, rota de
  viagem e resposta), clock/remainder, hotbar, zoom e flags de sessão. O snapshot
  clona referências mutáveis na entrada e saída. SHA-256 do
  payload JSON é comparado depois da restauração; o futuro é descartado após rewind.
  Navegação/agenda dos NPCs é validada no roster/cena candidata antes de publicá-la.
  Histórico limpa ao trocar sessão/save. Save em disco não é revertido pelo rewind.
- Limites exatos: snapshots bloqueiam ataque/guarda/recuo/invulnerabilidade/flash
  ativos, inimigo/IA viva e boneco de treino com HP alterado. Animações, partículas,
  reprodução de áudio e notificações visuais não são domínio persistente. Em estado
  de combate instável não se afirma rewind completo; o painel explica o bloqueio.
- Páginas existentes: Visão, Tempo, Clima, Fazenda, Jogador, NPCs, Mundo, Combate e
  Engine. Inventário/HP/seleção, calendário, farming, recursos, NPC, combate, luzes,
  partículas, áudio e áreas apresentam somente dados reais. Não implementados no
  painel: override de clima, grant/remoção de itens, reset de recursos, teleporte de
  NPC, edição de amizade, overlays depth/nav/footprint/luz e ação de combate.
- **KEEP:** `SimulationClock`, scheduler, modal/barreira de gameplay, `SceneManager`,
  `DayTransitionRunner`, `AreaGraph`, store, renderer e sistemas Game existentes.
  **EXTEND:** Engine recebe `FrameDiagnostics.CaptureTotals/SnapshotSince` e
  `GridPathFollower.CaptureState/RestoreState`, abstrações neutras reutilizáveis.
  **NEW:** somente UI/snapshot/comandos em `CCChaos.Game`; Engine não referencia
  Game. Não foi criado framework de plugins/mods.

### Verificação e capturas (Gates G–H)

- Builds Debug/Release: 0 warnings/0 errors. Testes Debug/Release: **1.201 aprovados,
  0 falhas e 0 skips**. Validação de conteúdo na origem e saída compilada: 0 erros,
  0 avisos. São 7 testes além da baseline histórica de 1.194: estado modal/lotes,
  snapshots imutáveis/histórico, roster serializável, janela de diagnóstico e estado
  do follower Engine-only.
- Smokes Debug reais do renderer, cada um com save temporário isolado: normal
  `180 draws / 243 updates`, Developer Tools `180 / 190`; ambos encerraram com cenas,
  texturas, entidades, luzes e canais descartados (`0`). A medição inicial sofreu
  uma janela de primeiro draw de ~10,8 s; janelas seguintes ficaram perto de 54–60
  FPS. Não usar esse primeiro intervalo como benchmark.
- Após o ajuste do launcher, `./play --frames 600` imprimiu a confirmação de
  Developer Tools ativo e o caminho do sandbox novo, e iniciou na Fazenda. A janela
  perdeu foco, caiu para ~1 FPS e foi interrompida; isso confirma o encaminhamento
  da flag, mas não conta como smoke completo nem valida a tecla `I`.
- `NOT VERIFIED` — não há captura válida do painel em runtime nem prova de input
  físico, foco, scroll, click-through, pause/reopen ou interação de cada página. As
  dez capturas solicitadas (Overview, calendário, preview sazonal/climático,
  override, avanço, rewind, Engine, overlays, NPC/farm/recursos/combate) permanecem
  NOT VERIFIED. O smoke abriu o renderer e o opt-in, mas não teve automação de
  teclado/ponteiro para produzir esses estados. Nenhuma imagem foi gerada ou alterada.
- Lista da captura H.1, todas `NOT VERIFIED`: (1) Overview/Fazenda; (2) Time &
  Calendar; (3) preview sazonal; (4) chuva/neve; (5) override marcado; (6) dia
  processado; (7) rewind após hash; (8) Engine; (9) overlay colisão/depth/nav (só
  colisão foi codificado); (10) páginas com estado de NPC/farming/recursos/combate.
  O painel não oferece ainda os overlays depth/nav; a captura 9 não poderá mostrar
  esses dois sem implementação futura autorizada.
- Não foi medido perfil Release comparativo com painel aberto/fechado, janela de
  P95/FPS do painel, nem ciclo repetido de UI. Os contadores mostram média/acúmulo,
  sem afirmar overhead zero. Windows não foi executado.
- Referência consultada para taxonomia/calendário/tempo e organização de menu:
  [Day Cycle](https://stardewvalleywiki.com/Day_Cycle),
  [Seasons](https://stardewvalleywiki.com/Seasons),
  [Weather](https://stardewvalleywiki.com/Weather),
  [Controls](https://stardewvalleywiki.com/Controls) e
  [CJB Cheats Menu docs](https://github.com/CJBok/SDV-Mods/tree/master/CJBCheatsMenu/docs).
  Contratos Stardew 1.6 orientam vocabulário, não inventam clima/efeitos ausentes.

### Roteiro manual recomendado e próximo passo permitido

1. Execute `./play` (Debug) ou `./play --release`; confira
   no log que a raiz é temporária. Crie um perfil sandbox novo e abra a sessão.
2. Pressione `I`; com o painel aberto, aguarde e confirme relógio/NPC parados. Teste
   clique fora, roda, Tab/Shift+Tab, setas, Enter e `Esc`; confirme que nenhuma ação
   alcança o mapa e que `E`/hotbar voltam ao funcionar após fechar.
3. Navegue pelas nove páginas, confira clima/forecast e estado real de tile/NPC/HP.
   Teste previews sazonais, horário e clima; feche e confirme que seguem visíveis
   sem alterar o domínio, depois reabra e limpe-os pelos controles. Aplique clima a
   hoje/amanhã, feche o painel e confirme que o estado segue ativo; salve e recarregue
   somente no perfil sandbox.
4. Use `+10 min`, data/hora override, checkpoint, cura e hotbar; confira o rótulo
   dirty. Salve pelo botão sandbox e confirme que não houve escrita no catálogo
   pessoal.
5. Avance dias, incluindo fronteira de estação/ano, confirme o pipeline, use rewind
   e compare calendário, clima, cultivos, recursos, baús, jogador e NPC. Confirme
   limite de sete, ramo novo após rewind e estado do save em disco separado.
6. Repita com `--combat-demo`: IA/timers ativos devem informar bloqueio até estado
   restituível; confirme que o painel não oferece rewind parcial. Capture as dez
   telas reais em resolução/escala registradas. Inspeção visual e aceite pertencem
   ao proprietário.

**Fase 27 permanece aberta**, conforme orientação do proprietário. Capturas/input
  físico e perfil comparativo seguem NOT VERIFIED; continuar corrigindo e verificando
  os gaps desta fase. Não iniciar a Fase 28.

## Restauração visual para a Fase 25 (10/12/2026)

Por decisão do proprietário, a reforma visual da Fase 26 foi revertida. Código,
mapas, atlas e metadados de runtime voltaram ao estado de `7b778e7` (Fase 25,
versão **0.2.5**); a documentação de fase também foi restaurada. A política
permanente de autoria exclusiva do proprietário foi mantida em `AGENTS.md`,
`docs/ART_DIRECTION.md`, `docs/ART_PRODUCTION.md` e nos bloqueios dos scripts.
Nenhuma arte nova foi gerada nesta restauração. Os arquivos não rastreados do
proprietário foram preservados e incluídos neste commit local, que não cria nova
tag nem release. A inspeção manual da restauração continua pendente.

## Fase 25 — Fazenda Standard original e hub Farm/Farmhouse (05/12/2026)

A Fase 25 foi autorizada pelo proprietário como um lote único de reconstrução do hub, demonstração dos sistemas existentes e evolução reutilizável da Engine para **0.2.5**. O trabalho permanece **não commitado, não tagueado e não publicado**; não há aceite humano presumido.

- **Mapas de produção:** `Farm` 100×75 e `Farmhouse` 32×22. Courtyard, Room e Arena foram retirados do registro e do fluxo normal. A Fazenda tem casa a nordeste, lago principal a sudoeste, segundo lago a leste, quatro clareiras agrícolas, 52 árvores e 30 rochas destrutíveis, um NPC e uma clareira de treino isolada. A casa tem cama, baú de 36 slots, mesa, cadeira, planta, previsão e porta bidirecional.
- **Engine 0.2.5:** `Directory.Build.props` centraliza versão e metadados; `Containers` oferece `ItemStack`/`ItemContainer`/`ContainerTransfer`/`ContainerCursor` genéricos, e `AreaGraph` registra áreas e links sem conhecer o Game. O projeto independente `tests/CCChaos.Engine.Contracts.Tests` referencia somente a Engine e cobre dois contêineres de capacidades distintas e três áreas neutras.
- **Jogo:** baú real persistente, sessão transacional de cursor, migração de save com `contentRevision=phase25-1` e cópia de recuperação `.phase25-recovery`, treino de combate opt-in na Fazenda, NPC local, mapa do menu com duas áreas, cama/sono na casa e remoção dos marcadores de debug antigos.
- **Evidência local atual:** build Debug e Release com 0 warnings/0 erros; **1.194 testes aprovados em cada configuração**, 0 falhas/0 skips; validação de conteúdo 0/0 na origem, na saída Debug e na saída Release; smoke `--frames 180` encerrou com 210 updates/180 frames e recursos 0/0/0; treino diagnóstico encerrou com descarte limpo; previews originais em `docs/art/25/` e capturas reais em `docs/art/25/runtime/`.
- **Limites:** a captura do modal de baú e de interações internas pelo X11 não foi estável; a UI tem prova automatizada, mas a captura visual de baú/cama ficou NOT VERIFIED. Inspeção estética/áudio/input físico, execução Windows e aceite permanecem pendentes. A licença principal do repositório continua sendo decisão do proprietário.

### Evidência final de regressão e distribuição (09/12/2026)

- **Testes e validação:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e o mesmo em Release terminaram com 0 avisos/0 erros. `dotnet test --solution CCChaos.sln -c Debug --no-build` e a execução Release somaram **1.194 aprovados, 0 falhas e 0 skips em cada configuração**. As validações de conteúdo na origem e nas saídas Debug/Release deram 0/0. `git diff --check` não apontou problemas.
- **Perfis Release (1800 frames, saves isolados):** Fazenda padrão executou 1.804 updates/1.800 draws, sem updates inativos, P95 entre 16,89 e 17,12 ms nas janelas estáveis e 0 B alocados em Update/Draw; 11 partículas no pico. Atmosfera de chuva executou 1.812/1.800, com 272 partículas no pico, nenhuma descartada, P95 estável 17,05 ms e pico de transição 136,31 ms. O combate diagnóstico executou 1.812/1.800, com 12 golpes, 1 guarda, 10 contatos aceitos, 1 derrota, 2 coletas, F5/F9 e 1 Gosma final. `--scene-cycles 1000` fez 1.064 updates/1.059 frames e terminou com cena/textura/entidade, luzes e canais em 0.
- **Pacotes 0.2.5:** `scripts/publish.sh --target both` gerou, após derivar a versão efetiva do MSBuild, `artifacts/release/0.2.5/CCChaos-0.2.5-linux-x64.tar.gz` (38.298.134 bytes, SHA-256 `ab730dcfbfc5077ab4721767fc6421622a088bb51a3ca9a7de0cebd28761ba4c`) e `CCChaos-0.2.5-win-x64.zip` (38.371.134 bytes, SHA-256 `6d7b57e081f27748a7b949a16cbe55c11d0363b912dc2f1af7795a588863fb90`). O verificador aprovou ambos; os metadados registram assembly 0.2.5.0, SDK 10.0.403, runtime 10.0.14, MonoGame 3.8.6, HEAD `aacbe8bfd6669ce9929322982d482d652e095c4d` e árvore suja. O tar não contém mapas aposentados nem save. O Linux extraído, executado de `/tmp`, validou conteúdo 0/0 e desenhou 180 frames com 210 updates e descarte limpo. **Windows foi apenas empacotado e verificado estruturalmente; não foi executado.** Android está fora do escopo.
- **Limites visuais:** as capturas externas e as abas de inventário/mapa/Social são reais; modal de baú, conversa, sequência de sono e golpe de combate não têm captura válida. Elas possuem prova automatizada, mas permanecem **NOT VERIFIED** para aparência e input físico. Não há comparação percentual de fidelidade nem aceite estético presumido.

### Matriz E.1 — sistemas na Fazenda e na casa

| Sistema | API de produção | Objeto/ação no hub | Evidência automatizada | Evidência de runtime | Limite |
|---|---|---|---|---|---|
| Boot, título e perfis | `DemoGame`, `LocalProfiles`, `TitleDiagnostics` | Novo jogo entra na Fazenda; carregar/retornar mantém o perfil | `Title`, `PlayerMenuTests`, tours de perfil e save | título e abas capturados | aceite manual pendente |
| Input, câmera e render | `ActionInput`, `Camera2D`, `SpriteRenderer`, `PresentationLayout` | WASD/correr, zoom, resize, alvo e ocultação de HUD | testes de input, câmera, layout e diagnóstico | captura externa com HUD; mapa sem HUD | X11 não permitiu roteiro visual completo |
| Agricultura | `FarmingSession`, `TerrainSemantics`, `FarmingTestData` | quatro clareiras, arar, plantar, regar, colher, chuva e processamento interno | `Farming*`, `SeasonalIntegrationTests` | previews do mapa e captura externa | sem captura de cada estágio |
| Recursos e objetos | `ResourceSession`, `ResourceCollisionHydrator`, `TargetResolver` | 52 árvores, 30 rochas, tocos e remoção | `Resource*`, `FarmMapTests` | exterior com árvores/rocha | captura única, sem sequência de corte |
| NPC, diálogo e Social | `NpcRoster`, `NpcScheduleCatalog`, `NpcPatrolNavigator` | `farm.neighbor`, patrulha e resposta local | `NpcScheduleTests`, matriz Social | aba Social capturada | conversa em tela não capturada |
| Combate diagnóstico | `GreenGel`, `CombatActionExecutor`, `ArenaVisit` | clareira de treino isolada em `--combat-demo` | `Combat*Tests`, política de sessão isolada | sessão de 90 frames encerrada; sem captura de golpe | demo visual de combate NOT VERIFIED |
| Inventário e UI | `Inventory`, `PlayerMenu`, `SlotGridLayout` | hotbar, dez abas, arrastar/dividir/trocar | `PlayerMenuTests`, `ChestTests` | abas e mapa capturados | captura de item no cursor de fases antigas |
| Baú e transferência | `ItemContainer`, `ContainerTransfer`, `ChestSession` | baú de 36 slots em frente à casa (28 itens de teste em jogo novo) | `ChestTests` + contratos neutros da Engine | modal não capturado | captura visual NOT VERIFIED |
| Tempo, clima e sono | `SimulationClock`, `DayTransitionRunner`, `ValleyWeather` | cama, sono/cancelar, colapso, previsão | `DayTransition*`, `GameCalendarTests` | relógio e interior capturados | sequência de sono visual NOT VERIFIED |
| Persistência e migração | `DemoSaveData`, `SaveMigrationGuard`, `JsonSaveStore` | F5/F9, revisão `phase25-1`, cópia `.phase25-recovery` | `SaveCompatibility*`, `SaveMigrationTests`, `ChestTests` | perfil tour salva/carrega | F9 visual dentro da casa NOT VERIFIED |
| Mapa e transições | `MapAssets`, `SceneManager`, `AreaGraph` | Fazenda ↔ casa, porta bidirecional | `FarmMapTests`, `ContentStructureTests`, contratos de três áreas | aba Mapa real capturada | marcador em cada variante não capturado |
| Conteúdo e distribuição | `ContentValidator`, MGCB, `scripts/publish.sh` | dois mapas, atlas, props, baú e NPC | validação 0/0, pipeline e pacotes | previews e pacote extraído | Windows não executado |

## Checkpoint de prontidão para GitHub (05/12/2026)

Auditoria local de manutenção, **não** uma fase de gameplay nem aceite formal de fases.

- HEAD de partida: `437caa4` (`feat: complete phase 24 player inventory and menu`); branch `master`; tag local `phase-24`; nenhum remote configurado.
- Baseline automatizada: 1.165 testes aprovados em Debug e Release, 0 falhas/0 skips, builds com 0 warnings/erros e validação de conteúdo 0/0 nas formas de origem e compilada.
- Fases 0–24 têm trabalho implementado e relatórios; os aceites e limites de cada fase permanecem os registrados abaixo. **Nenhuma Fase 25 está autorizada.**
- O repositório foi preparado localmente para revisão: README público, guia/arquitetura/progresso atualizados, regras de ignore/atributos, launcher portátil, avisos de terceiros, contribuição/segurança, templates e CI.
- A publicação continua bloqueada até decisão do proprietário sobre licença, visibilidade, canais de segurança, referências e limpeza de qualquer dado que venha a ser identificado. O CI remoto ainda não foi executado.
- Nenhum arquivo foi staged, commitado, tagueado ou enviado. Consulte [GITHUB_READINESS.md](operations/GITHUB_READINESS.md) para os gates, riscos e decisões pendentes.

---

## Fase 24 — Inventário e menu do jogador

A baseline local foi `c81002a` com `phase-21`. As Fases 22 e 23 estavam presentes na árvore de trabalho, incluindo título, catálogo, idioma e pipeline local autocontido. Debug começou com 1.151 testes aprovados. O SDK usado foi o local 10.0.403, com MonoGame DesktopGL 3.8.6. O índice começou e terminou vazio. Os pacotes anteriores, scripts do proprietário, caches e saves pessoais ficaram fora do trabalho.

### Contratos, arquitetura e fidelidade

| Propriedade | Decisão | Implementação |
|---|---|---|
| Engine / input e UI | EXTEND / NEW | `KeyboardInputSource` aceita amostra injetável preservando validação e bindings. `MenuFocus` cancela captura. `ScrollWindow` limita a janela de linhas e permite revelar foco. |
| Engine / world, save e render | KEEP | `SimulationClock`, `SimulationScheduler`, `GameplayInputGate`, `SceneManager`, `JsonSaveStore`, transformações do renderer e descarte já cobriam os contratos. O atlas novo é gerido pelo ContentManager. |
| Game / inventário | EXTEND | `Farming/InventoryEdit` opera sobre candidato de 12 posições com publicação por revisão em `Inventory`. O HUD e gameplay continuam lendo o mesmo inventário. |
| Game / UI | NEW / EXTEND | `Presentation/UI/PlayerMenu` reúne layout, páginas, interação e mapa. Substitui o painel 4×3. `DemoUiState` mantém hotbar e modal de sono. O título removeu Co-op, seus fluxos, arte exclusiva e traduções. |
| Game / metadados | EXTEND | Campo opcional `Menu` nas preferências do catálogo v1, limitado a 4 KiB pelo store existente. Gravação de preferências interativas antecede aplicação. Formatos de mundo, calendário e clima permanecem v1. |
| Infra / publish | KEEP | MSBuild/MGCB e pipeline da Fase 23 incluem Engine, Game, traduções e atlas sem mudanças de empacotamento. |

A comparação funcional usa **Stardew Valley PC 1.6 em inglês**, com a [ordem das abas documentada para 1.6.9](https://stardewvalleywiki.com/User%3ACheese80) e a seção History de [Player Menu](https://stardewvalleywiki.com/Player_Menu) para delimitar a geração das telas. A documentação visual de Inventário, Habilidades, Mapa e Animais foi confrontada com as referências de tela. A tabela descreve a equivalência funcional e as diferenças para as dez páginas. A revisão de aparência pelo proprietário permanece pendente.

| Aba | Capacidade CCChaos | Relação com PC 1.6 |
|---|---|---|
| Inventário | FUNCTIONAL para 12 posições reais | Grade visual 3×12, primeira linha ativa, retrato/equipamento na base à esquerda e perfil/data à direita. Equipamento e economia indisponíveis. A pilha no cursor é uma transação e descarte tem confirmação. [Inventory](https://stardewvalleywiki.com/Inventory) · [Controls](https://stardewvalleywiki.com/Controls) · [Trash Cans](https://stardewvalleywiki.com/Trash_Cans) |
| Habilidades | NOT IMPLEMENTED | Retrato e cinco trilhas com marcas 5/10. Os segmentos indicam estrutura, sem representar nível zero. XP, profissões e maestria indisponíveis. [Skills](https://stardewvalleywiki.com/Skills) |
| Social | PARTIAL | Linha com retrato e função do `farm.neighbor`, o NPC real do roster atual. Seleção mostra a localização mesmo fora da área ativa. Corações inativos e aviso para amizade, presentes e registro de gostos. [Friendship](https://stardewvalleywiki.com/Friendship) |
| Mapa | FUNCTIONAL (Fase 25) | Mapa desenhado a partir do terreno real da Fazenda e da casa, casa, lagos, clareiras e marcador da posição real do jogador. Duas áreas, sem teleporte ao clicar. A descrição de quatro marcos desta seção foi superada pela Fase 25. [Player Menu](https://stardewvalleywiki.com/Player_Menu) |
| Artesanato | NOT IMPLEMENTED | Grade visual e aviso. A colocação disponível por P é diagnóstico, usa um objeto autorado diretamente e não um item de catálogo. Uma receita utilizável dependeria de introduzir o domínio de item colocável. [Crafting](https://stardewvalleywiki.com/Crafting) |
| Animais | NOT IMPLEMENTED | Composição de lista e estado indisponível. Sem animais ou cuidado inferido. [Animals](https://stardewvalleywiki.com/Animals) |
| Itens especiais e poderes | NOT IMPLEMENTED | Grupos visualmente distintos para itens, livros e maestria, sem desbloqueios sintéticos. [Special Items & Powers](https://stardewvalleywiki.com/Special_Items_%26_Powers) |
| Coleções | PARTIAL | Oito categorias navegáveis. Registros indisponíveis, pois a posse não comprova envio, pesca, doação ou conquista. [Collections](https://stardewvalleywiki.com/Collections) |
| Opções | FUNCTIONAL para os controles existentes | Lista rolável, idioma, som, mute, escala, zoom, apresentação, dicas, clarões e neve. Bindings existentes ficam informativos. [Options](https://stardewvalleywiki.com/Options) |
| Sair do jogo | FUNCTIONAL | Retorno ao título e saída do desktop, com confirmação e cancelamento. Volta ao último F5 ou sono publicado. [Player Menu](https://stardewvalleywiki.com/Player_Menu) |

| Operação | Invariante |
|---|---|
| Clique inteiro, arrastar e troca | Publicação somente quando o cursor esvazia. Se fecha ou troca de aba com item no cursor, os slots originais continuam autoritativos. |
| Unidade e merge | Clique direito pega ou coloca uma unidade. Limite do catálogo em cada pilha. Excedente fica no cursor. |
| Organizar | Ordem do catálogo, combinações dentro do limite, ferramentas e armas conservam posição. Repetir com os mesmos dados não incrementa a revisão. |
| Lixeira | Confirmação explícita. Ferramentas e armas protegidas, inclusive espada inicial. Descarte não gera dinheiro nem item físico. |
| Preferências e saves | F5/F9/F10 de gameplay bloqueados durante modal. Revisão ou identidade divergente invalida o candidato. Sair não salva. O formato de mundo mantém limite de 1 MiB e valores legados. |

A 150% de escala, o espaço lógico menor compacta os slots e limita o número de linhas visíveis. O input usa a transformação inversa da mesma UI. A área de jogo continua desenhada ao abrir o menu e o HUD volta ao fechar. Os controles extras do título permanecem separados. O gerador próprio produziu resultados idênticos em duas execuções. `PlayerMenu.png` 192×160 tem SHA-256 `22785741a41512136e03411abd8f9beb0c2e8795ef55a1811ba4a01c34522fd6`. A moldura, os símbolos e a ilustração foram criados para CCChaos. O gerador do título mantém a paisagem e remove somente o símbolo exclusivo de Co-op.

### Gates e evidências

| Gate | Resultado | Evidência e limite |
|---|---|---|
| A — baseline e fronteiras | PASS | Código e contratos das Fases 22/23 conferidos. Projeto e namespaces mantêm a dependência Engine → Game ausente. |
| B — título | PASS automatizado | Testes de ordem, hitboxes e rejeição do quarto índice. Capturas do título com três botões. Roteiro de criação, carga, idioma, créditos, cancelamento e retorno a partir dos dois perfis sintéticos. |
| C — menu modal | PASS automatizado | Dez páginas, 200 ciclos de abertura e fechamento, 1.000 comandos Tab injetados, relógio imóvel em cada abertura, F3/F5/F9/F10/C bloqueados com item no cursor. Layout lógico testado de 75% a 150%. Capturas em PT-BR/EN, com resize de 960×540 para 803×487, UI 150% e zoom 200%. |
| D — inventário | PASS automatizado | Testes de troca, divisão, merge parcial, limite, slots bloqueados, descarte protegido, organização idempotente e cancelamento. Em runtime, a enxada foi movida para o índice 7, usada para arar e reaberta nesse índice após F5/F9. O cancelamento preservou a partida, e dois perfis permaneceram independentes. |
| E — páginas de domínio | PARTIAL | Sete páginas renderizadas e navegáveis, Social com roster real e Mapa com quatro áreas validadas. A projeção e o hit-test dos quatro marcos foram testados. O roteiro não captura o marcador após cada variante de transição. Nenhum resultado de artesanato utilizável foi encontrado no catálogo atual. |
| F — opções e saída | PARTIAL | Preferências com round-trip independente e restauração do idioma no reinício. Retorno ao título confirmado em runtime e cancelamento exercitado. Confirmação final de saída para o desktop via aba interna ficou sem verificação gráfica válida. |
| G — regressão e publicação | PARTIAL | 1.165 testes em cada configuração, sete testes do pipeline, builds e conteúdo limpos, smoke e reabertura Linux pelo pacote extraído. ZIP Windows validado estruturalmente. A janela estável da primeira execução ficou ativa. As amostras de interação perderam foco nas duas execuções. |
| H — capturas e aceite | PARTIAL | Título e dez abas capturados em runtime, com exemplos de item no cursor, tooltip, rolagem e confirmação. A divisão de pilha tem prova automatizada. A tentativa complementar de capturá-la via ponteiro X11 perdeu foco. Inspeção estética, áudio, input físico e execução nativa Windows seguem NOT VERIFIED. |

### Regressão, persistência e perfil

- Foram executados `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e `dotnet test --solution CCChaos.sln -c Debug --no-build`, e os mesmos comandos em Release. Houve 1.165 aprovações em cada configuração, 14 a mais que a baseline, zero falhas e zero skips. Os builds registraram zero avisos e erros. `./play --validate-content src/CCChaos.Game`, `./play --validate-content`, `./play --release --validate-content` e as validações dos pacotes deram 0/0. O smoke isolado `./play -- --save-directory DIR --frames 180` encerrou com 205 updates, 180 frames e contadores finais de cena e iluminação zerados.
- O roteiro Release rodou no apphost do pacote `0.24.0-dev.1` extraído, a partir de outro diretório corrente, com `--player-menu-tour --save-root DIR --title-capture CAPTURAS`. Cada execução completou 200 ciclos, injetou 1.000 comandos Tab e reportou quatro entradas e quatro retornos ao título. As contagens de recursos do roteiro terminaram em zero. `--title-reopen` reabriu os dois perfis em outro processo. As capturas também encontraram um rótulo de economia cortado no layout compacto. O texto foi encurtado e aparece inteiro na captura em UI 150%.
- A janela estável de 185 updates e 180 draws da primeira execução teve zero updates inativos e alocou 0 B em Update e Draw. P50, P95 e máximo de frame ficaram em 16,60 / 19,13 / 24,71 ms. Fora da captura PNG, o conjunto de interações alocou 316.640 B no Update e 0 B no Draw, com 2.360 updates inativos no roteiro. A repetição teve 3.195 updates inativos e uma janela estável inteiramente sem foco. A captura PNG ficou contabilizada separadamente. Esses dados não estabelecem uma cadência ou alocação geral para interações. O ambiente foi Mesa/llvmpipe sob Wayland.
- O pacote final `0.24.0-dev.2` preserva o gameplay e omite da preferência o campo calculado de validação. O apphost Linux extraído carregou sem alterar os arquivos do catálogo de prévia, dois perfis gerados pelo pacote real da Fase 23 e um save sintético v1 sem os blocos de perfil, clima e combate. O leitor novo aceita preferências legadas. Antes de voltar a um binário antigo, use uma cópia da raiz de dados compatível com ele.

### Artefatos locais

| Arquivo em `artifacts/release/0.24.0-dev.2/` | Bytes | SHA-256 |
|---|---:|---|
| `CCChaos-0.24.0-dev.2-linux-x64.tar.gz` | 38.306.315 | `39cd5756f1b415bbfd28710d8d1875cb9c9ba73b10d4a2391d5789d1411511a4` |
| `CCChaos-0.24.0-dev.2-win-x64.zip` | 38.381.641 | `db38070d658a7f6efaf7d6b83514d42643c22b5fb5214311a86c36e0b6c8ac56` |

O pipeline da Fase 23 gerou os dois pacotes usando `scripts/publish.sh --version 0.24.0-dev.2 --target both`. O atlas compilado está nos dois manifestos e o executável Windows foi identificado como PE32+ x64. `SHA256SUMS` e o verificador de arquivos passaram. Os logs estão em `artifacts/phase-24/evidence/`. As capturas originais estão em `artifacts/phase-24/captures/` e o painel com as dez abas em `artifacts/phase-24/runtime-contact.png`. Use o roteiro isolado do README para conferir entrada física, aparência e áudio. No encerramento do lote, o HEAD permaneceu `c81002a` com `phase-21`, índice vazio e `git diff --check` aprovado. O lote foi posteriormente commitado como `437caa4` e recebeu a tag local `phase-24`; este relatório preserva o estado observado durante a execução.

## Fase 23 — Distribuição desktop de desenvolvimento

A publicação desktop retoma a distribuição adiada pela Fase 22. O checkout começou em `c81002a8d819fc2c18e8ec8d41402053c73f3111`, com tag `phase-21` e a Fase 22 presente na árvore de trabalho. O título, os perfis e a preferência de idioma entraram nos pacotes e foram exercitados no Linux. O aceite manual da Fase 22 e o Gate D parcial da Fase 21 permanecem como em seus relatórios. O índice Git ficou vazio. Os arquivos locais do proprietário foram preservados. A baseline Debug teve 1.146 testes aprovados, build sem avisos ou erros e SDK 10.0.403.

### Gates e propriedade

| Gate | Resultado | Evidência |
|---|---|---|
| A — baseline | PASS | .NET SDK 10.0.403, `net10.0`, runtime 10.0.14, MonoGame DesktopGL 3.8.6. Host Manjaro x64, glibc 2.44, Wayland com DISPLAY e Mesa/llvmpipe. |
| B — publicação | PASS | `scripts/publish.sh` gerou ambos os RIDs nas versões A e B. Verificação de hashes, nomes, arquitetura, manifesto, arquivos declarados no deps e conteúdo pelo validador de produção. A colisão com a saída B devolveu 2. |
| C — dados | PASS | Instalações Linux de leitura, caminhos com espaços e acentos, cwd distinto, SDK e checkout ocultos, HOME/XDG isolados. Catálogo, slot legado e preferências exercitados. A recusa de escrita em volume somente leitura preservou os bytes da raiz de teste. |
| D — atualização | PASS | A criou e gravou João e Lúcia. B carregou os dois, executou o sono de João pela rotina de produção, reabriu os dois e preservou Lúcia e a preferência byte a byte. A voltou a carregar uma cópia isolada do backup. Alterações na Engine, Game e conteúdo foram incluídas pela mesma receita em fonte de teste. |
| E — execução | Linux RUNTIME PASS. Windows BUILD/PACKAGE PASS, RUNTIME NOT VERIFIED. | Apphost Linux das instalações extraídas, host trace com `libhostfxr`, `libhostpolicy` e `libcoreclr` locais. Windows publicado e inspecionado em Linux pelo cabeçalho PE x64, deps/runtimeconfig, imports, cases, conteúdo e ZIP. |
| F — regressão | PASS | Builds Debug e Release limpos, 1.151 testes aprovados em cada, zero falhas ou skips. Três validações de conteúdo de desenvolvimento e as validações dos pacotes com 0 erros e 0 avisos. Sete testes do pipeline. |
| G — entrega | PASS técnico | Instruções e roteiro Linux e PowerShell no README, ownership na arquitetura, evolução no guia e decisão D085. Avaliação física, visual e sonora NOT VERIFIED. Android fora do escopo. |

**Engine KEEP.** SceneManager, renderização, input, relógio, combate, efeitos e JsonSaveStore já forneciam os mecanismos de produção. **Game KEEP** nas regras de gameplay, formatos e migrações de saves, catálogo de perfis e conteúdo. **Game EXTEND** no host `Program.cs` e `Persistence/DesktopStorageLocation.cs` para selecionar a raiz estável em executável publicado, expor `--version` e `--data-root` e manter os overrides existentes. `Diagnostics/TitleDiagnostics.cs` e `DemoGame.Title.cs` estendem o roteiro sintético para salvar pelo sono. **Infra EXTEND** em `scripts/publish.sh` e **NEW** em `scripts/release_package.py`, na leitura de pacote e nos testes focais. O build normal não depende da distribuição. Os assets declarados são incluídos por MSBuild/MGCB. A publicação não alterou o schema.

### Arquivos entregues

Ambos os lotes têm `release.json` e `MANIFEST.json` por pasta de RID e `SHA256SUMS` ao lado dos archives. Os builds apontam para o HEAD acima com `dirty=true` e versão de assembly `1.0.0.0`. O SHA-256 das entradas de A é `295b96923dc3249d86546e9dd5f45cb89f52ab6d026269907bcbefaf6daabc0a` e o de B é `c1feb66d2e1541d5470a01acc8684a074ae0f4b0e970a6f9dc397c81654690e2`. O snapshot inclui a documentação copiada. Os binários da Engine e do Game são idênticos entre A e B em ambos os RIDs.

| Archive sob `artifacts/release/<versão>/` | Bytes | SHA-256 |
|---|---:|---|
| `CCChaos-0.23.0-dev.1-linux-x64.tar.gz` | 38.284.274 | `75511276ff57f03269c1d4faef51e1371aba3afd5233988f3620f67b7b9a66a5` |
| `CCChaos-0.23.0-dev.1-win-x64.zip` | 38.358.604 | `f49f9317e6139ca8b1a5bffd362c253c32c3c7583d998d81b4ea7f713f352355` |
| `CCChaos-0.23.0-dev.2-linux-x64.tar.gz` | 38.285.018 | `cd3048793d384a555f530c8db4214dae0ca65cd2a5fd258b05b6e9e296293ceb` |
| `CCChaos-0.23.0-dev.2-win-x64.zip` | 38.360.220 | `f59e945b45153e6640328ccd1911e6bc8b3eb56ed97bc19c6cd39787c770aa25` |

Cada manifesto B registra 243 arquivos. Linux inclui SDL2 e OpenAL Soft. O maior símbolo versionado GLIBC encontrado nas bibliotecas nativas examinadas foi `GLIBC_2.34`. Isso descreve a inspeção estática e não estabelece uma versão mínima validada da distribuição. Ldd resolveu as ligações diretas, incluindo libstdc++ e glibc no host. ICU, OpenSSL e as dependências dinâmicas do backend gráfico/áudio seguem os requisitos do host e do .NET. Windows inclui SDL2 e OpenAL Soft para o RID com imports, entre outros, do UCRT, Win32 e áudio. Avisos de MonoGame, SDL, OpenAL e fonte acompanham o pacote, junto da licença e dos avisos do runtime. Requisitos e referências oficiais estão no README.

### Prova e reprodução

- Use `scripts/publish.sh --version 0.23.0-dev.3 --target both` para a próxima versão, `sha256sum -c SHA256SUMS` dentro da saída e `python3 scripts/release_package.py verify CAMINHO_DO_ARCHIVE` para conferir um pacote. O alvo Windows isolado também foi publicado e validado com `--target windows` em outro destino. A publicação mantém o cache HTTP NuGet em seu staging para lidar com cache de host somente leitura. A consulta ao caminho do runtime pack ocorre depois do restore do RID, pois o valor MSBuild ainda não estava inicializado numa cópia nova.
- O pacote A rodou o título padrão sem criar a raiz de dados. O smoke direto encerrou com 246 updates e 180 frames. `--title-cycles 100` registrou 100 ciclos medidos, 106 entradas e retornos, nove redimensionamentos, dano durante a Arena e zero cenas, texturas, entidades, iluminação, inscrições de texto e canais próprios de título ao sair. Foram 531 updates inativos no roteiro de título. Esses números verificam o funcionamento do pacote e descarte, sem servirem como benchmark. O primeiro sandbox bloqueou a fonte de entropia ao montar os dispositivos como somente leitura. Vincular os dispositivos normalmente e manter apenas a instalação somente leitura corrigiu a prova.
- Reproduza A/B com os comandos de catálogo sintético no README. B abriu a raiz de A sem alteração de bytes. Após o sono de João, a área passou de Fazenda para Sala e o cursor diário de 0 para 1. Identidade, seed, inventário e recursos de João foram conferidos. B reabriu o slot legado standalone sem `Profile`, `Weather` e `Combat`. A falha de escrita do diagnóstico retornou 1 e preservou todos os bytes do catálogo. A restauração recuperou o backup numa terceira raiz isolada. As duas versões usam a mesma implementação, o que prova o fluxo lado a lado e não simula uma migração de schema futura.
- Em slots adicionais, os roteiros `--profile-atmosphere 1800` e `--profile-arena 1800` em A produziram snapshots de produção. A Fazenda guardou dia absoluto 2, chuva, solo e árvore em toco. A Arena guardou posição, 95 HP, gel derrotado e uma Gosma após 12 golpes, guarda, dano e F5/F9. B abriu os dois com `--frames 180 --save-directory DIR` e manteve os hashes. A executou 3.744 updates de Fazenda e 3.429 de Arena, ambos com 1.800 draws. Houve respectivamente 3.611 e 743 updates inativos contabilizados pelo diagnóstico. Os cenários servem como prova de restauração e não como comparação de desempenho. Ambos desmontaram cenas e iluminação sem recursos próprios remanescentes nas contagens.
- Para os inputs novos, uma cópia temporária recebeu novas classes com metadados próprios na Engine e no Game, um JSON declarado e um XNB autorado pelo MGCB. A versão de prova `0.23.0-dev.90` incorporou os quatro sem edição no pipeline. A configuração de idioma malformada interrompeu a versão de prova `0.23.0-dev.91` no validador de produção, sem destino final. As versões anteriores mantiveram suas somas.
- A regressão usou `dotnet build CCChaos.sln -c Debug --no-restore -m:1`, `dotnet test --solution CCChaos.sln -c Debug --no-build` e os mesmos comandos em Release. As três validações usaram `./play --validate-content src/CCChaos.Game`, `./play --validate-content` e `./play --release --validate-content`. O smoke de desenvolvimento com `./play -- --save-directory DIR --frames 180` encerrou com 289 updates, 180 draws e contadores finais de cena e iluminação zerados. Rode os focais de empacotamento com `python3 tests/release_pipeline_test.py`. Não houve mudanças no renderer, timestep nem ownership gráfico nesta fase. As métricas históricas de perfil e o estado parcial de Arena/outono não foram reclassificados. `git diff --check` passou.

Logs locais da execução e inspeção estão em `/tmp/ccchaos-23-runtime.2WSh9P74/`. A prova de novos inputs e da recusa de conteúdo está em `/tmp/ccchaos-23-inputs.ROvz0CbM/`.

Use o checklist isolado do README para aceite manual em ambas as plataformas. Windows nativo, teclado/mouse físico, aparência e audição continuam pendentes. A próxima versão segue o mesmo pipeline e exige backup de toda a raiz de dados antes de abrir uma instalação nova. Os schemas só evoluem quando necessários e com migração testada. Sem publicação remota, tag, empacotamento móvel ou definição de fase posterior.

## Fase 22 — Título e partidas locais

O escopo da Fase 22 foi substituído a pedido do proprietário. O trabalho começou em `c81002a` (`phase-21`), com as tags `phase-18` a `phase-21` existentes e sem diff rastreado. O status inicial tinha somente `.omo/`, `AGENTS.md`, `docs/.obsidian/` e cache Python. SDK local 10.0.403. Baseline Debug com 1.127 testes aprovados e build sem erros ou avisos. Distribuição e empacotamento continuam adiados, conforme D084.

### Contratos e ownership

| Projeto | Classificação | Implementação |
|---|---|---|
| Engine | NEW | `UI/MenuFocus` concentra foco e pressão/soltura por índice. `UI/TextEntry` concentra caret, seleção, exclusão e limite defensivo. Os dois independem de jogo e GraphicsDevice. |
| Engine | EXTEND | `Rendering/SpriteRenderer` oferece recortes escalados no retângulo lógico e captura discreta após os passes. `Scenes/SceneManager` libera a cena corrente sem encerrar o gerenciador. |
| Engine | KEEP | `JsonSaveStore` continua com escrita atômica e leitura limitada. Layout de apresentação, conversão de ponteiro, barreira de ações, SpriteBatch e ContentManager já forneciam os mecanismos usados. |
| Game | NEW | `Presentation/UI/Title` contém páginas, layout, traduções e a ligação do host. `Persistence/LocalProfiles` contém as regras de catálogo, preferência e arquivo. `PlayerProfile` valida identidade e aparência. `Diagnostics/TitleDiagnostics` aciona os caminhos de produção. |
| Game | EXTEND | `DemoGame`, `DemoScene`, `DayTransitionRunner`, `DemoSaveData` e `DemoAudio` separam título de gameplay, propagam perfil no save e liberam a sessão no retorno confirmado. CLI e launcher distinguem modo direto, slot explícito e raiz. |
| Game | KEEP | Calendário, clima, agricultura, inventário, NPCs, combate, regras de F5/F9/sono e conteúdo histórico. O novo campo opcional `Profile` conserva o envelope v1. |

A navegação começa sem foco selecionado. Confirmações de ponteiro exigem pressão e soltura no mesmo controle. Foco perdido congela o tempo de apresentação e desarma o input. `Window.TextInput` está ligado somente no título. A aparência reaproveita a tonalidade já aplicada por `DemoCharacter` no sprite e nas poses. A primeira gravação ocorre por F5 ou sono. Abrir o título, cancelar criação e abandonar uma sessão não criam um save. `--save-directory` continua ligado a `DIR/save.json`. O catálogo acrescenta `profiles/<GUID>/save.json` e inclui o legado na raiz. O modo de arquivo compara o perfil e o instante do snapshot apresentado antes de mover. O limite de 1 MiB por save continua no store. A busca verifica caminhos contidos e recusa reparse points. O modelo é local, de um escritor, sem garantia contra corrida adversarial no filesystem.

Arte nova desenhada pelo gerador com seed fixa. A miniatura usa terreno de `Farm.tmj` e regiões de `farmland.json`. A fonte DejaVu Sans e as faixas Music/Interact são as mesmas licenciadas/originais já descritas no README. O áudio de título possui dois canais, e o de gameplay quatro, sem loop de clima no menu. A camada de UI permanece no espaço lógico 75–150%. A escala do mundo é independente.

### Equivalência funcional

| Referência PC | CCChaos e evidência | Diferença deliberada |
|---|---|---|
| Título com placa, paisagem e quatro ações | Placa original sobre relevo animado. Ordem provada em teste e captura. | Paleta, logotipo, ícones e cenário próprios. |
| Novo e opções avançadas | Campos, retrato, Fazenda, chave inglesa e opções desabilitadas nas capturas. Duas identidades e duas tonalidades chegam aos saves do roteiro. | Fazenda padrão jogável. Sete mapas alternativos, animais, introdução, Stardrop e sistemas avançados ficam indisponíveis. |
| Carregar e remover partida | Lista real, data e retrato. Round-trip de perfis, reinício, arquivo e recusa de dados inválidos. | A remoção arquiva somente o save, com restauração manual. Slot explícito conserva o destino e não oferece remoção. |
| Entrar e Hospedar | Duas abas navegáveis. | Multiplayer funcional indisponível. |
| Idioma e créditos | Balão, grade PT-BR/English, persistência após reinício e páginas de créditos. | A tradução abrange textos desta fase. HUD e falas do gameplay permanecem no idioma histórico. |
| Sair e voltar ao título | Confirmações, descarte de alterações e contadores no roteiro. | Escape na tela principal permanece no título. A remoção da sessão não grava e o F10 histórico é preservado. |

A composição foi comparada à [captura oficial histórica do título](https://www.stardewvalley.net/wp-content/uploads/2020/02/Picture1.png) e à miniatura da [gravação de título em PC publicada em 2024](https://www.youtube.com/watch?v=rayiA_zdJHk). O rótulo exato de build não vem identificado nessa gravação. Os oito mapas e os ajustes da versão foram conferidos no [changelog 1.6](https://www.stardewvalley.net/stardew-valley-1-6-update-full-changelog/) e na [documentação dos mapas](https://stardewvalleywiki.com/Farm_Maps). Abas, créditos, opções avançadas e saída foram confrontados com o [guia oficial de multiplayer](https://www.stardewvalley.net/multiplayer-troubleshooting-guide/), a [FAQ](https://www.stardewvalley.net/faq/), as [opções](https://stardewvalleywiki.com/Options), o [menu de jogador](https://stardewvalleywiki.com/Player_Menu) e a [descrição da abertura no Wikibooks](https://en.wikibooks.org/wiki/Stardew_Valley/Getting_Started). As URLs iniciais do blog e da captura histórica de idiomas ficaram inacessíveis. A integração de texto segue a [API MonoGame](https://docs.monogame.net/api/Microsoft.Xna.Framework.GameWindow.html).

### Provas automatizadas e de runtime

- **Regressão**. `dotnet build CCChaos.sln -c Debug|Release --no-restore -m:1` e `dotnet test --solution CCChaos.sln -c Debug|Release --no-build`, executados separadamente com o SDK local. **1.146 testes em cada configuração**, 19 a mais que a baseline, zero falhas/skips e builds sem erros/avisos. `./play --validate-content src/CCChaos.Game`, `./play --validate-content` e `./play --release --validate-content` deram **0 erros/0 avisos**. O gerador reproduziu os dois hashes de título e os 23 PNG/WAV/TTF históricos conferidos são idênticos ao HEAD. `git diff --check` passou.
- **Duas partidas**. O roteiro criou João/Vale do Ipê (aparência 0) e Lúcia/Sol da Serra (aparência 1), com «Café» nos metadados. Usou arar, plantar e regar pelo domínio de produção e gravou pelo caminho de F5. Cancelou o retorno de João após uma mudança em memória e restaurou pelo caminho de F9. O save de João ficou com Fazenda e Primavera 1. Com Lúcia, o runner de sono publicou Sala e Primavera 2 no slot correto. O caminho de restart abriu os dois snapshots por nome e verificou língua inglesa e bytes. A criação de Lúcia, a passagem pela Arena e os abandonos não alteraram o arquivo de João.
- **Arena e limpeza**. Após F9 no percurso de João, o diagnóstico posicionou o jogador em um ponto transitável da Arena e aguardou contato do Gel pelo Update normal. O retorno partiu com HP reduzido e visita ativa. A criação seguinte verificou HP 100, clima/dia inicial, Fazenda e espada inicial. O fluxo de título verificou ausência de relógio, farming, roster, cena e áudio de gameplay em todos os updates de menu.
- **Falhas**. Testes de catálogo cobrem raiz/ID inválidos, symlinks Linux, slot removido ou corrompido, capacidade do catálogo (96 slots de perfil mais o legado), origem explícita, perfil modificado antes de arquivar e preferência corrompida. O arquivamento confirmou bytes no arquivo de destino e preservou o arquivo vizinho. O roteiro cancelou o modal com o save intacto. Os testes históricos de falha de ativação e I/O continuam no caminho de preparo/commit que o host usa. No boot direto com slot truncado, exit code 1 foi esperado e o slot permaneceu idêntico. A falha de ativação não foi induzida em um dispositivo gráfico.
- **Vida útil**. `--title-cycles 100` fez 104 reaberturas, das quais quatro de aquecimento, mais duas criações. Foram 106 entradas/106 retornos, 1.017 updates e 620 draws totais (495 no título), 9 redimensionamentos incluindo a primeira mudança da criação e oito durante os ciclos. Cliente/backbuffer alternaram 960×540 e 803×487. UI 75% e 150% foram exercitadas no host, além do padrão 100%. Heap amostrado sem GC forçado de 14.301.608 a 17.952.552 bytes. Ao retornar, havia zero cenas, texturas de cena, entidades ou luzes da sessão. Foram observados 4 canais de gameplay e 2 de título. A saída confirmou zero recursos de cena, canais de título e inscrições de texto. `--title-reopen` confirmou duas recargas em novo processo.
- **CLI histórica**. `--frames 180` desenhou a Fazenda (202 updates no smoke após correções). O perfil padrão do Pátio completou 1.800 draws com 354 updates inativos, evidência funcional. `--scene-cycles 1000` manteve 1.000 transições após o aquecimento, 16 trocas de escala, 8 redimensionamentos e contadores de descarte zerados. Os cenários Arena e outono completaram 1.800 draws cada e tiveram zero updates inativos nas repetições. Arena fez 12 golpes, 1 guarda e 1 contato aceito, duas gravações/restaurações e 1 Gosma final. P95 de 18,17 ms na janela estável e 18,38 ms no combate, com 0/0 B estáveis e 2.264/0 B no combate. Outono registrou vento, uma queda, aração, F9 e duas transições. P95 estável 18,48 ms e 0/0 B. Esses são resultados focais de compatibilidade e foco nesta fase. O registro histórico da Fase 21 permanece preservado.

As capturas vieram do alvo interno da demo em Release. A inspeção das imagens conferiu a ordem principal, painéis, texto acentuado, legibilidade no layout compacto e retorno ao título, incluindo as duas abas de Co-op. A imagem não comprova qualidade sonora ou input físico. Os testes de geometria também cobrem 1280×720, 1920×1080, 4:3 e ultrawide.

### Perfil do título e classificação

O comando `./play --release -- --title-profile 1800 --save-root DIR --title-capture PNG` completou 1.800 draws do título nas duas medições concluídas. A repetição isolada usou o hint de processo `SDL_VIDEO_MINIMIZE_ON_FOCUS_LOSS=0`, sem alterar configuração global. A contagem continuou identificando perda de foco. Uma tentativa intermediária foi interrompida com código 143 antes de emitir amostras. O modo medido não mistura ações físicas com as ações do roteiro.

| Janela | Updates / draws | Updates inativos | Update / Draw (bytes) | P50 / P95 / máx. (ms) |
|---|---:|---:|---:|---:|
| Estável, primeira medição | 2.199 / 1.410 | 2.005 | 40 / 0 | 27,27 / 28,90 / 33,57 |
| Estável, repetição isolada | 2.022 / 1.410 | 1.549 | 40 / 0 | 27,00 / 28,86 / 35,42 |
| Mudanças, primeira medição | navegação, I/O, transições e capturas | agregado | 13.081.776 / 8.239.408 | 28,24 / 99,51 / 996,73 |
| Mudanças, repetição isolada | navegação, I/O, transições e capturas | agregado | 13.083.984 / 8.242.184 | 28,30 / 93,17 / 1.008,92 |

Os intervalos medem tempo entre draws. A janela de mudanças inclui a primeira preparação de conteúdo, leitura de arquivos e readback dos PNGs diagnósticos, que não é executado na entrada interativa. O Draw estável alocou zero nas duas janelas. Os 40 bytes de Update são o total por janela, não uma taxa por quadro. O foco impede tratar esses intervalos como um perfil com a janela ativa durante todos os draws. Os avisos DRM/Mesa foram preservados nos logs. Não há inferência de VRAM ou de FPS em outro host.

Os defeitos reproduzidos durante a implementação foram o índice do botão Sair apontando para Idioma, a entrada física concorrendo com o roteiro de título e a possibilidade de truncar a listagem quando o legado ocupava uma vaga no limite. A ordem agora é explícita e testada. O diagnóstico isola as fontes físicas. O catálogo aceita 96 slots de perfil mais o legado e rejeita ultrapassar a capacidade sem ocultar uma parte arbitrária.

| Gate | Resultado |
|---|---|
| A — Bootstrap e transições | **PASS automatizado e runtime**. Entrada interativa observada sem mundo, sem criar raiz ou slot durante a espera. O roteiro executou Novo, Carregar e retorno. |
| B — Arte, layout, input e áudio | **PASS técnico**. Capturas runtime, viewport compacto, geometria/ponteiro testados, glifos e canais verificados. Input físico, audição e avaliação estética do proprietário **NOT VERIFIED**. |
| C — Criação | **PASS automatizado e runtime**. Identidades e visuais diferentes, validação, F5/sono e round-trip. |
| D — Catálogo e proteção | **PASS automatizado e runtime** para seleção, isolamento e restart. Corrupção, links e arquivamento confirmados por testes de filesystem. Falha de ativação gráfica permaneceu fora da injeção runtime. |
| E — Co-op, idioma, créditos e saída | **PASS automatizado e runtime** para navegação, persistência e encerramento. Multiplayer funcional permanece indisponível. |
| F — Voltar e integrar com gameplay | **PASS automatizado e runtime**. Cancelamento, F9, noite, contato do Gel e limpeza da sessão. A prova de interação usa comandos do roteiro e testes de input, além do smoke. |
| G — Desempenho e recursos | **PARTIAL para latência com foco**. 1.800 draws, capturas e vida útil comprovados. Perda de foco nos dois perfis completos. |
| H — Regressão e documentação | **PASS automatizado Linux**. Windows e Android **NOT VERIFIED**. |

**Artefatos:** `/tmp/ccchaos-22-runtime.OYaSpI/fichas-do-titulo.png` e PNGs individuais em `/tmp/ccchaos-22-runtime.OYaSpI/final-captures/`. Logs principais no mesmo diretório (`cycles.log`, `restart.log`, `profile.log`, `final-profile.log` e regressão). As regressões gráficas históricas estão em `/tmp/ccchaos-22-verify.9Xjf1a`. Os comandos e o roteiro do proprietário estão registrados neste relatório.

O HEAD final continua em `c81002a` (`phase-21`), com a Fase 22 no working tree e índice vazio. Arquivos locais e saves pessoais foram preservados. Multiplayer funcional, mapas alternativos, sistemas avançados e tradução integral do gameplay continuam fora desta entrega. O aceite manual permanece pendente.

## Fase 21 — Integração, persistência e estabilidade

A sessão começou em `b4a8b75` (`phase-20`), com `phase-19` em `f1aee7a` e `phase-18` em `699e36d`. As únicas entradas iniciais no status eram os arquivos e diretórios locais do proprietário. A baseline Debug com o SDK local **10.0.403** teve **1.108 testes aprovados**, zero falhas, avisos ou skips. Ao encerrar a verificação técnica, o HEAD ainda estava em `b4a8b75` e o índice estava vazio.

### Correções e propriedade

| Projeto | Classificação | Arquivos e contrato |
|---|---|---|
| Engine | EXTEND | `Scenes/SceneManager.cs` agora prepara e cancela uma cena candidata sem tirar do ar a corrente. A publicação não repete a ativação. A API existente `RequestChange` conserva a ordem original de saída e entrada. |
| Engine | EXTEND | `Persistence/JsonSaveStore.cs` limita a leitura entregue ao parser, mede serialização/flush/renomeação e preserva o contrato de publicação no mesmo diretório. Testes usam leitores, DTOs e cenas mínimos independentes do Game. |
| Engine | KEEP | Relógio, scheduler, input, colisão, BFS, targeting, timeline, layout, partículas, iluminação, renderização, navegação e áudio genérico continuam proprietários das mesmas infraestruturas. A Engine não referencia Game. |
| Game | EXTEND | `DemoGame`, `DayTransitionRunner` e `DemoScene` preparam a ativação no sono, colapso, F9 e resgate. O candidato noturno descartado não muda o estado vivo. `DemoSaveData` reprova coordenadas de prop que estouravam a soma inteira e verifica sobreposição com o footprint fracionário do jogador. Um save inválido no boot não recebe novo jogo de fallback. |
| Game | EXTEND | O calendário reaproveita as horas formatadas, armazena a data por dia e escreve o cabeçalho em buffer reutilizável. O diagnóstico registra etapas de captura, validação, arquivo e cena. O roteiro de ciclos usa chuva e luz noturnas, observa canais próprios e alterna apresentação e dimensões. |
| Game | KEEP | Agricultura, recursos, inventário, agendas, dano, HP estável, loot, clima do vale e visita da Arena mantêm as autoridades de domínio. Sem mudanças de balanceamento, mapas, conteúdo, esquema de save ou bindings. |

D083 registra a fronteira da publicação. Antes, `Enter` do novo dia podia falhar depois de publicar o arquivo e retirar a cena viva. A injeção de falha antes da publicação confirma propriedade e cancelamento em `SceneManagerTests` e `DayTransitionTransactionTests`. O store mantém a expectativa de um escritor e renomeação no mesmo filesystem. A evidência não garante durabilidade contra falta de energia. Falhas inesperadas de teardown após o commit são fatais e não reabrem o slot anterior.

### Evidência funcional e de persistência

- A suíte composta `SeasonalIntegrationTests` usa os mapas/catálogos reais, `SimulationClock`, `NpcRoster`, executores de farming/recursos/combate, `DayTransitionRunner` e `JsonSaveStore`. Confere recusa/retentativa da pedra com inventário cheio, 12+5 madeiras, 1 pedra, cerca preservada, objeto colocado, solo vazio e cultivo da área inativa. Na Primavera 3 do ano 1 usa chuva, ataque em 12 golpes, guarda, contato, recuo e o snapshot de Gel morto antes e depois da coleta. O inventário final tem 2 Cultivos B, 1 Cultivo A, 17 madeiras, 1 pedra e 1 Gosma. A prova headless usa o limite de criação de cena do runner e as provas de projeção e input ficam nos modos gráficos e nos testes de agenda/layout.
- Seed `0xC21A2026`. **114 amanheceres publicados no percurso principal**, até Primavera 3 do Ano 2. O replay abre o quarto checkpoint e grava dois amanheceres em outro slot. Os checkpoints são os dias absolutos 28, 56, 84 e 112 (base zero). Houve 114 escritas de noite no percurso, duas escritas da visita à Arena e duas de replay. Uma recusa por limite de bytes na virada 27→28 manteve clima, roster, solo e slot, seguida de retry. A comparação do final com o replay é semântica em JSON.
- `SaveCompatibilityIntegrationTests` cria cinco formatos sintéticos representativos, de antes do farming até o v1 atual, com migração e regravação idempotentes. A espada é concedida pela ação da placa. Foram testados um snapshot de 176.548 bytes com os 479 solos autorados, cultivados e regados, e o teto real de 1.048.576 bytes no store genérico. O byte excedente é rejeitado sem perder o slot anterior. Casos de rejeição também cobrem JSON truncado, formatos/versões desconhecidos, duplicatas, coordenadas, inventário, previsão/rega, HP e visita/pickup incoerentes. Falhas de I/O injetadas antes da abertura do temporário, serialização, flush e renomeação preservaram os bytes publicados, liberaram o temporário e aceitaram retry.

### Execuções Linux

- **Build e regressão.** Debug e Release sem erros/avisos, **1.127 testes aprovados em cada**, zero falhas/skips. Validadores de origem, output Debug e output Release com **0 erros/0 avisos**. Smoke Fazenda `--frames 180` em Debug deu 204 updates. Reinício Release com o slot isolado da Arena fez 202 updates/180 draws e restaurou o snapshot gravado. O boot com JSON truncado saiu com código 1, informou o caminho e preservou os bytes.
- **Transições no jogo.** Com `--frames` em cópias do save isolado da Arena, o colapso partiu de 1 s simulado antes das 26h e publicou Sala, 06:00, HP 50, previsão promovida, inventário/recursos preservados e visita encerrada. A prova de resgate começou com 1 HP e Gel vivo na vizinhança do jogador. O dano real levou ao Pátio com 10 HP exatamente uma vez e o slot ficou idêntico. Foram 310 updates/180 draws no colapso e 561/300 no resgate. O sono voluntário tem prova do runner, com interação física da cama pendente.
- **Ciclos.** `--scene-cycles 1000` em Release executou 1.000 trocas após 64 de aquecimento (1.064 updates/1.032 draws). Cada área recebeu 250 entradas. Entidades observadas Fazenda/Pátio/Sala/Arena foram 1/2/2/1, com uma cena e uma textura próprias. Os quatro recursos de luz e quatro canais próprios permaneceram estáveis. O loop de chuva esteve em reprodução em 250 entradas em cada exterior e em zero na Sala e Arena. Houve 16 trocas Integer/Fit e oito mudanças de tamanho pelo manager gráfico. Heap gerenciado de 8.447.512 a 8.648.360 bytes. No final, cena/textura/entidade 0/0/0, luz 0 e canais 0. O ciclo mede descarte. O combate com estado modificado foi exercitado pelo perfil e pela suíte.
- **Perfis.** `--profile-atmosphere 1800`, `--profile-arena 1800`, `--profile 1800` e `--profile-atmosphere 1800 --preview-season 2`, todos Release com pastas isoladas e sequência sem janelas gráficas concorrentes. Fazenda repetida após 2.740 updates inativos e validada com zero inativos, 1.828 updates e 1.800 draws. Pátio com zero inativos, 1.823/1.800. Arena e outono completaram os roteiros funcionais, mas permaneceram parciais para comparação de latência, mesmo após uma repetição isolada. Arena teve 264 e 754 updates inativos. Outono teve 1.483 e 3.242. Os dados abaixo para ambos são da repetição e incluem esse efeito.
- **Roteiros e atmosfera.** Fazenda chuvosa às 22h com duas luzes visíveis, uma queda, uma aração molhada e duas transições com F9 restaurando os estados. Pico de 271 partículas. Outono com vento executou a mesma rota, com pico de 198. Arena registrou 13 perseguições, duas investidas, 12 golpes, uma guarda, um contato aceito, uma derrota do Gel, duas coletas separadas pelo rollback intencional, dois F5/F9, cinco trocas e 16 eventos visuais. O estado final preservou 95 HP e uma Gosma. Pico de 18 partículas. Nenhum descarte de partículas nos roteiros.

Os intervalos são medianas, P95 e máximos entre draws. As alocações são totais gerenciados no thread da janela de medição, em bytes.

| Janela Release | Updates / draws | Update / Draw (B) | Mediana / P95 / máx. (ms) |
|---|---:|---:|---:|
| Fazenda estável antes | 1.446 / 1.445 | 1.376 / 0 | 16,66 / 18,78 / 24,16 |
| Fazenda estável final | 1.445 / 1.444 | 0 / 0 | 16,66 / 18,27 / 21,75 |
| Fazenda ações | 259 / 258 | 27.856 / 0 | 16,58 / 18,49 / 45,54 |
| Fazenda F5/F9 e troca | 3 / 2 | 1.270.768 / 0 | 45,49 / 99,51 / 99,51 |
| Pátio diálogo | 91 / 91 | 0 / 0 | 16,62 / 18,07 / 19,69 |
| Pátio movimento | 162 / 162 | 0 / 0 | 16,56 / 18,73 / 21,75 |
| Pátio colisão | 41 / 41 | 0 / 0 | 16,61 / 18,12 / 18,55 |
| Pátio câmera | 81 / 81 | 0 / 0 | 16,82 / 18,41 / 20,04 |
| Arena estável, inatividade | 289 / 145 | 40 / 0 | 32,05 / 34,45 / 39,02 |
| Arena combate, inatividade | 459 / 234 | 2.264 / 0 | 32,39 / 34,73 / 79,74 |
| Arena F5/F9 e trocas | 7 / 6 | 1.316.072 / 32 | 33,91 / 135,80 / 135,80 |
| Outono estável, inatividade | 3.040 / 1.560 | 0 / 0 | 32,58 / 34,10 / 40,49 |
| Outono ações, inatividade | 259 / 154 | 27.864 / 0 | 32,15 / 35,56 / 53,86 |
| Outono F5/F9 e troca | 3 / 2 | 1.270.560 / 0 | 84,77 / 120,27 / 120,27 |

A comparação direcionada na Fazenda reproduziu quatro ocorrências de 344 bytes no cabeçalho antigo. As strings intermediárias de data e hora eram recalculadas a cada mudança de bloco. O cache eliminou a recorrência na janela estável ativa. O primeiro uso do cabeçalho no perfil, fora da janela estável, continuou pagando a inicialização das tabelas e do formatador. Os 40 B isolados em algumas janelas afetadas pelo foco e os 32 B de Draw durante troca continuam registrados.

`PROFILE_STAGE` separou os custos do slot da Fazenda (2.681 B). Captura 22,79 ms, duas validações 9,20 ms somadas, serialização 46,62 ms, flush 0,017 ms, renomeação 0,14 ms, leitura 21,33 ms e restauração 5,65 ms. São amostras com primeira utilização dos codecs. A construção das três cenas somou 16,76 ms, com 0,11 ms para ativar a candidata de F9 e 8,39 ms de publicação agregada. Trocas comuns ainda contabilizam ativação na troca em si. Na Arena, o slot chegou a 2.706 B e duas serializações somaram 62,74 ms, com 62,49 ms na primeira. Essas latências referem-se ao host e filesystem usados. Sono tem evidência funcional e de falha/retry, sem amostra dedicada de latência. O probe GLX independente encontrou `llvmpipe` (Mesa 26.2.4) e registrou falha ao carregar crocus. Os logs da demo também registraram falha de consulta DRM. As medidas não representam VRAM nem sustentam inferência de desempenho em GPU acelerada ou em outro host.

### Gates e encaminhamento

| Gate | Resultado |
|---|---|
| A — Integração funcional | **PASS automatizado**, com a suíte composta, agendas/portais autorados, Arena ativa, colapso e resgate no host. Sono voluntário e pausa/layout têm provas headless. Input físico, inspeção de toda a rota jogada e aparência ficam pendentes. |
| B — Saves e falhas | **PASS automatizado**. Migração, write/retry, recusa de boot, restart da Arena e separação da fronteira pós-commit. |
| C — Simulação de 114 dias | **PASS automatizado**. Quatro checkpoints, um retry de fronteira e dois dias de replay comparável. |
| D — Desempenho e lifetime | **PARTIAL**. Fazenda/Pátio medidos com janela ativa, Arena/outono com limitação de foco. Descarte e prova funcional dos perfis passaram. |
| E — Regressão e documentação | **PASS automatizado Linux**. Inspeção manual, qualidade de áudio, Windows e Android **NOT VERIFIED**. |

Para repetir o soak, compile Debug e rode `dotnet test --solution CCChaos.sln -c Debug --no-build -- --filter-class '*SeasonalIntegrationTests' '*SaveCompatibilityIntegrationTests'`. Os comandos dos perfis, roteiro manual e recuperação por cópia isolada estão neste relatório e no [guia de desenvolvimento](GAME_DEVELOPMENT_GUIDE.md). As provas do host usaram o diretório de logs temporário `/tmp/ccchaos-21-verify.xle1GO`.

Os contratos mantêm a aproximação a Stardew Valley, incluindo crescimento diário com umidade e retorno seguro da exploração. O inventário de 12 slots, dano e loot determinísticos, vida após colapso, ausência de morte sazonal, mapas fixos e F5/F9 continuam escolhas locais.

**Inventário para a Fase 22.** SDK 10.0.403, runtime local 10.0.14 e TFM `net10.0`. DesktopGL e MGCB usam MonoGame 3.8.6. O output carrega `Content/` com XNB de fontes, atlas e áudio, além de `Data/` com JSON e mapas Tiled, relativos ao diretório do executável. Preserve maiúsculas/minúsculas em caminhos. SDL2 e OpenAL aparecem nas dependências nativas DesktopGL. O host precisa de backend gráfico e diretório de save absoluto com escrita. `play` usa slot temporário por padrão e aceita `--save-directory`. O executável sem override usa LocalApplicationData/CCChaos/Demo. O `scripts/publish.sh` existente referencia linux-x64 e win-x64. Windows carece de execução real e não há projeto Android nem workloads instalados. Nenhum pacote foi gerado nesta fase. A próxima fase depende de autorização explícita e o aceite manual permanece com o proprietário.

## Fase 20 — Partículas, luz, clima e apresentação

A Fase 20 está integrada ao `./play` sobre o working tree de 19A–C em `699e36d` (`phase-18`). A Engine mantém animação, câmera, colisão, sprites, cenas e store. O lote introduz `ParticlePool` e `Light2D`, estende o renderer com passes multiplicativos e reutiliza os recortes Tiled para a queda lateral. O Game mantém a política sazonal e a emissão por resultados confirmados. Farming, inventário, recursos, HP e visita da Arena continuam com as autoridades anteriores.

- O clima v1 tem hoje e amanhã persistidos e uma exceção de sol para saves legados. Fazenda e Pátio são externos, Sala é interna e Arena é protegida. A previsão é lida em um quadro na Sala. O crescimento usa a rega de ontem. No despertar, a precipitação molha solos externos existentes, inclusive inativos e vazios. A aração durante chuva molha o tile no mesmo golpe. Snapshots chuvosos incoerentes são rejeitados antes de publicar o candidato.
- Os efeitos da cena usam duas capacidades configuráveis, 512/256 por padrão. As partículas do tempo usam o espaço interno. Respingos, queda e impactos usam o mundo. As ferramentas continuam instantâneas para gameplay e recebem poses cosméticas cardinais. Espada lê as fases da timeline existente. Partículas, poses, clarões e textos são transitórios.
- Paletas sazonais preservam GIDs e regiões. A luz é contínua, multiplicativa e anterior à interface. A neve e o clarão seguem opções da sessão. Chuva e vento usam loops originais no canal de efeitos do jogo. O gerador produziu 13 assets com hashes idênticos em duas execuções. Seis texturas históricas, inclusive Farming, Combat e Player, permaneceram byte a byte iguais.

### Evidência

- SDK **10.0.403**, baseline Debug confirmada com **1076/1076**. Após a alteração, **111/111** provas focais, **1108/1108** testes Debug e Release, sem falhas ou skips. Builds limpos. Conteúdo na origem e nos outputs Debug e Release com **0 erros e 0 avisos**. `git diff --check` passou.
- A primeira regressão apontou um teste histórico da Fazenda que contava todos os objetos, inclusive as duas luzes novas. A expectativa agora confere quatro objetos, identifica os dois tipos de gameplay históricos e valida as duas luzes pontuais. Um teste de textura passou a conferir separadamente o original e as três referências sazonais. O validador evita repetir erros de áudio quando a pasta inteira de conteúdo está ausente.
- Smoke Debug na Fazenda: **204 updates / 180 frames**. Ciclos em Release: **1.000 transições medidas após 64 de aquecimento**, **1.064 updates / 705 frames** e heap de **8.431.192–8.632.536 bytes**. As quatro áreas exercitaram luz e recursos e terminaram com contadores de cena **0/0/0** e iluminação **0**.
- Perfil final Release da Fazenda na chuva às 22h: **1.829 updates / 1.800 frames**, **0 inativos**, duas luzes visíveis, pico de **271 partículas**, zero descartadas, uma queda lateral, uma aração com solo úmido e duas trocas com F9 restaurando ambos. Antes da repetição, a execução completou as mesmas ações com **335 updates inativos** e serviu apenas para prova funcional. As métricas finais estão na tabela abaixo.
- Perfil final Release da Arena: **2.209 updates / 1.800 frames**, **0 inativos**, 12 acertos, 1 guarda, 1 contato com dano, 1 derrota, 2 coletas através de snapshots, 5 transições e **16 eventos visuais confirmados**. O mesmo roteiro terminou com **95 HP e 1 Gosma**. Pico de 18 partículas e nenhuma descartada. A janela de combate mantém os 2.608 bytes de Update observados na 19C e zero no Draw.
- Os perfis sazonais registraram chuva, tempestade, vento e neve, cada um com queda, aração, troca e F9. Os maiores picos combinados de partículas foram 271, 323, 198 e 224, respectivamente. O inverno e o verão completaram 1.839 e 1.830 updates para 1.800 frames com zero inativos. Todos os saves de perfil usaram diretórios isolados. A música e a ambiência foram carregadas pelo pipeline. A qualidade sonora não foi inspecionada.

| Janela Release | Updates / draws | Alocação Update / Draw | Intervalo entre draws, mediana / P95 / máximo |
|---|---:|---:|---:|
| Fazenda estável | 1.446 / 1.445 | 1.376 B / 0 B | 16,68 / 18,55 / 21,59 ms |
| Fazenda ações | 259 / 258 | 27.856 B / 0 B | 16,57 / 18,39 / 48,64 ms |
| Fazenda escrita, F3 e F9 | 3 / 2 | 1.271.096 B / 0 B | 48,61 / 98,89 / 98,89 ms |
| Arena estável | 289 / 285 | 0 B / 0 B | 16,69 / 18,20 / 19,57 ms |
| Arena combate | 459 / 458 | 2.608 B / 0 B | 16,66 / 18,47 / 44,72 ms |
| Arena escrita, leituras e trocas | 7 / 7 | 1.218.424 B / 32 B | 20,17 / 89,29 / 89,29 ms |

A mediana é o percentil nearest-rank. Os quatro intervalos estáveis da Fazenda que alocaram em Update registraram 344 bytes cada. A medição periódica do calendário formata textos, e os demais intervalos estáveis reportaram 0 bytes. As execuções gráficas no Linux emitiram avisos Mesa de DRI3/crocus. Tempos reais incluem o desktop e a apresentação. A instrumentação do jogo mede CPU e alocação gerenciada por thread.

- Perfil final Release do Pátio: **1.824 updates / 1.800 frames**, **0 inativos** e **0/0 bytes** nas quatro janelas. Na primeira tentativa houve 102 updates inativos. A mediana final variou de 16,59 a 16,75 ms e o P95 de 18,31 a 18,38 ms.
- A repetição do outono completou **2.198 updates / 1.800 frames**, com os eventos esperados e Draw **0 B** nas janelas estável e de ação. A janela ficou inativa em **749 updates** (821 na primeira execução), por isso os tempos do outono ficam **PARTIAL** para comparação de desempenho.
- Um novo processo abriu o save final da Fazenda com chuva, terra arada úmida em (9, 24) e previsão persistida. Concluiu **202 updates / 180 frames**, com descarte **0/0/0** e iluminação **0**.

**Gates.** A **PASS automatizado** para partículas, emissões aceitas, poses e pausa. B **PASS automatizado** para calendário, chuva, rollback noturno, F5/F9 e reinício. C **PASS automatizado** para geometria, composição de referência, mapas, conteúdo e renderização gráfica. D **PASS funcional automatizado**, com **PARTIAL** no benchmark do outono por inatividade do desktop. Input físico, leitura visual em todas as escalas e audição seguem **NOT VERIFIED**.

### Revisão do proprietário

Use o checklist e os comandos registrados neste relatório. Input físico, decisão estética, inspeção de áudio, Windows e Android dependem de verificação separada. D082 descreve o contrato para etapas futuras. A Fase 21 depende de nova autorização.

## Fase 19C — Ciclo de combate, persistência e integração — 02/12/2026

O 19C integra a visita à Arena, a saúde da sessão, a recompensa de combate, a espada legada e o save. O trabalho 19A–19C permanece no working tree sobre `699e36d` (`phase-18`). O aceite manual do proprietário continua pendente.

- **Engine KEEP** para vida, geometria, timeline, deduplicação, recuo, colisão, navegação, cenas, renderer e store. **Engine EXTEND** em `ImpactReceiver`, com proteção temporária explícita de até a duração configurada para dano.
- **Game NEW** em `ArenaVisit` e DTOs de combate. **Game EXTEND** em `PlayerCombatState`, `CombatActionExecutor`, `DemoScene`, `DemoGame`, `DayTransitionRunner`, validação de conteúdo e diagnóstico. Uma visita preserva IDs, HP, posições e recompensas de géis vivos ou mortos, mesmo se a projeção mudar. Uma publicação para outra área encerra a visita e descarta pickups pendentes. O frame 29 de `Farming.png` é arte original. Comparação com a imagem anterior comprovou a preservação pixel a pixel dos frames 0–28 e 30–31. Duas gerações produziram o mesmo SHA-256 e mantiveram `Combat.png` byte a byte.
- **Saúde e relógio.** Sono voluntário restaura 100 HP. Colapso às 2h usa `max(HP anterior, 50)`. O retorno ao Pátio publica 10 HP no mesmo dia. Uma falha no preparo do resgate pede nova tentativa via X/clique direito. HP zero bloqueia F5, F9 e gameplay. O resgate e o colapso usam updates separados. A preparação do sono inclui a saúde no candidato da transação D078.
- **Compatibilidade.** Envelope v1, calendário v1 e limite de 1 MiB. A ausência de `Combat` restaura HP 100 e, na Arena, um encontro inicial. Um bloco presente inválido rejeita o candidato. Saves anteriores sem farming recebem ferramentas e sementes. A espada permanece no slot 7 do jogo novo e é oferecida por confirmação na placa para quem ainda não a possui. A proteção de 500 ms permite restaurar sobreposição legítima jogador/gel. O boneco de treino continua transitório.
- **Defeitos encontrados durante a integração.** O gel morto agora cancela o recuo antes que ele possa divergir da posição do pickup. O impulso zero do catálogo passa pelo mesmo fluxo sem iniciar um recuo inválido. A investida limita o deslocamento ao tempo restante e permite contato no último passo. O roteiro da Arena seleciona a espada pelo input normal antes dos golpes. A busca por destino voltou a percorrer os mapas sem criar uma closure a cada update. A lista de itens mantém a ordem histórica e acrescenta Gosma após a espada.

### Verificação

- SDK local **10.0.403**. Baseline reexecutada antes da edição com **1057/1057** em Debug. No código final, builds Debug e Release com **0 warnings e 0 erros**, **28/28 provas focais** e **1076/1076 testes** em cada configuração, sem falhas ou skips. `--validate-content` na origem e nos outputs Debug e Release apresentou **0 erros e 0 avisos**. `git diff --check` passou.
- Smoke Debug na Fazenda com **197 updates / 180 frames**. Ciclos Debug com **1000 transições medidas após 64 de aquecimento**, **1064 updates / 1046 frames**, e heap de **8.342.184 a 8.473.936 bytes**. Os recursos finais de cena encerraram em **0/0/0** nas duas provas.
- Perfil Release padrão no Pátio com **2862 updates / 1800 frames** e **0 bytes** de update e draw em diálogo, caminhada, colisão e câmera. A primeira tentativa falhou na janela de caminhada. A repetição separou a supressão de foco físico da entrada simulada e completou as quatro janelas. Registrou **337 updates inativos** nas janelas, portanto seus intervalos de apresentação são observações do desktop durante a execução.
- Perfil Release ativo da Arena com `./play --release -- --save-directory "$(mktemp -d /tmp/ccchaos-19c-arena.XXXXXX)" --profile-arena 1800`. Completou **1822 updates / 1800 frames**, sem updates inativos nas janelas, e descartou todos os recursos de cena (**0/0/0**). Registrou **13 entradas em perseguição, 2 investidas, 1 bloqueio, 1 contato com dano, 12 acertos, 1 gel derrotado, 2 coletas e 5 transições**. Os dois F5/F9 provaram o estado antes e após a coleta. A primeira coleta foi desfeita pelo F9 intencional. O inventário final exibiu **1 Gosma**, o HP permaneceu em **95** e a nova visita apresentou gel íntegro. Um processo Release separado abriu o mesmo save na Arena e concluiu **196 updates / 180 frames**. O slot persistia HP 95, gel morto, nenhum pickup e uma Gosma.
- As janelas Release da Arena totalizaram **289 updates / 286 draws estáveis** com **0/0 bytes**, **459/459 em combate** com **2.608/0 bytes** e **7/7 de escrita, leitura e troca** com **1.018.024/32 bytes** (update/draw). Máximo de intervalo entre frames em combate de **20,16 ms**. A configuração gráfica emitiu avisos do Mesa sobre DRI3 e crocus, mas as provas concluíram. Os tempos descrevem esta execução Linux.
- Evidência por gate: **A PASS** para HP, HUD em testes de geometria e permanência de HP no perfil. **B PASS headless** para resgate, ordem perante colapso e rollback/retry do candidato noturno. **C PASS headless** para oferta, capacidade e persistência da posse. **D/E PASS** para visita, deduplicação, alcance, capacidade, perfil e portais. **F PASS** para store, rejeição de snapshots, preservação do slot em falha de escrita e F5/F9 e reinício válidos no MonoGame. **G PASS** na regressão Linux automatizada. As verificações físicas permanecem **NOT VERIFIED**.

### Pendências e transferência

Input físico, inspeção visual dos extremos de UI/zoom, áudio e plataformas Windows/Android permanecem para conferência. O roteiro manual da 19C está registrado neste relatório e usa diretório isolado. D081 registra os contratos que uma fase posterior deve preservar. Próximo passo autorizado é a revisão do proprietário. Fase 20 depende de autorização explícita.

## Fase 19B — Encontro Ativo com Gel Verde — 01/12/2026

Este lote executou **somente o 19B**: a Engine ganhou recepção genérica de impacto com invulnerabilidade pós-acerto e recuo físico varrido; o Game ganhou uma espécie original, uma Arena registrada, vida/defesa/guarda do jogador, dano bidirecional, retorno seguro após derrota e apresentação compacta. **19C (integração definitiva, persistência de combate, respawn e espada em saves legados) não foi iniciado; a Fase 19 não está concluída.**

- **Estado Git:** `HEAD` continua em `699e36d` (`feat: complete phase 18 resource gameplay integration`), tag `phase-18` presente; o trabalho 19A/19B permanece **não commitado**, sem commit, stage, tag, push, reset ou clean. Os aceites manuais da Fase 18, 19A e 19B continuam pendentes.

### Engine (`CCChaos.Engine.Combat`)

- **`ImpactReceiver` (`NEW`):** janela de invulnerabilidade por alvo configurada em `TimeSpan`, iniciada **somente após dano aceito**, com `Advance`, saturação em zero, `Reset`, `RemainingInvulnerability` e resultados explícitos `Accepted`/`BlockedByInvulnerability`/`AlreadyDefeated`. `HealthState` continua sendo a única autoridade de HP; defesa, direção de bloqueio e política de guarda ficam no Game.
- **`RecoilMotion` (`NEW`):** impulso limitado por distância e duração, substituído em vez de acumulado, subdividido em passos de no máximo metade do tile e resolvido por `TileCollision.Move`/varredura existentes. Parede/água/obstáculo dinâmico interrompem o impulso, a tentativa bloqueada é revertida por inteiro, e vetor zero usa fallback determinístico. Testes cobrem isolamento entre instâncias, parede com `elapsed` grande, fracionamento temporal, fim do impulso e substituição.
- **KEEP:** `HealthState`, `CombatBox`, `CombatGeometry`, `AttackTimeline` e `HitQuery` continuam atendendo; a deduplicação por ID foi reutilizada para múltiplos alvos. Não houve ECS, behavior tree, física paralela, scheduler de combate, RNG ou dependência de Game na Engine.

### Game (`CCChaos.Game.Combat`, mapas e apresentação)

- **Catálogo/validação:** `Data/enemies.json` version 1 define `green_gel` (`maximumHealth=24`, `contactDamage=5`, `defense=1`, velocidade 32 px/s, detecção Chebyshev 64 px, perda após 96 px/1 s, alcance de investida 48 px, preparação 450 ms, investida 120 px/s por 300 ms, recuperação 650 ms, reação/recuo 120 ms/8 px, invulnerabilidade 300 ms, footprint 16×16 e visual 24×24). `EnemyCatalog` valida IDs, finitude, faixas, referências e spawns; `EnemyValidator` valida mapa, terreno transitável, props/portais/NPCs/boneco/cama, sobreposição de spawns e distância inicial fora da detecção. O spawn real e estável é `arena.green_gel.01` em `Arena.tmj`.
- **IA `GreenGel`:** estados explícitos `Idle → Chase → Windup → Lunge → Recovery`, com `HitReaction`/`Defeated` interrompendo; perseguição lenta com colisão e BFS sob bloqueio (repath limitado a 0,5 s e invalidação em mudança de alvo/obstáculo), direção de investida travada na preparação, sprite comprimido no windup, colisão real na investida, parede encerra em recovery, recuo cancela ação e morte não anda/ataca/gera contato. Contato só em Chase/Lunge, com interseção real e linha de visão; no máximo um contato por lunge e a janela global de 900 ms do jogador limita repetição.
- **Jogador/guarda:** `PlayerCombatState` pertence à sessão do `DemoGame`: 100 HP, defesa 0, invulnerabilidade de 900 ms, recuo de 12 px/150 ms, guarda frontal de 250 ms com cooldown de 1500 ms a partir do início, proteção de 250 ms após bloqueio e cancelamento por troca de item/saída. `X`/clique direito reutiliza `CheckAction`; a resolução contextual existente (UI, NPC, colheita, placa, sono) sempre vem primeiro, e a guarda só é tentada quando nada consumiu o evento, a espada está selecionada e a área tem combate. Troca de item, modal, foco perdido e clique de UI não iniciam guarda.
- **Ataque múltiplo:** `CombatActionExecutor` itera alvos determinísticos com ID/hurtbox/defesa atuais, usa a mesma hitbox frontal, LOS em mundo e `HitQuery` por golpe; alvos mortos, atrás, fora de alcance ou interceptados por parede não recebem dano, e cada ID recebe no máximo um golpe por swing. Dano com defesa é `max(1, dano - defesa)`; a espada 3 contra defesa 1 causa 2 e derrota o gel em 12 acertos. O boneco de 12 HP/defesa 0 continua com 4 acertos e o caminho de recursos não foi alterado.
- **Arena e circulação:** `Arena.tmj` (40×30 tiles, `mapId=arena`) tem spawn seguro `start` a oeste, portal recíproco `toCourtyard`/`arenaReturn`, um obstáculo interno para LOS/recuo e o gel em `(320, 224)`. O Pátio ganhou o portal sul `toArena`, o spawn `arenaReturn` e a placa `sign.arena` com diálogo `courtyard.arenaSign`; a passagem é voluntária, o corredor inicial fica fora da detecção e a saída permanece acessível sem espada. `settings.json` registra `Maps/Arena.tmj` e a cena “Arena de treino” no fim da lista, preservando as três áreas e IDs anteriores; Farm continua inicial e `F3` passou a acomodar a quarta área.
- **HP/derrota/ciclo:** vida e morte são da sessão, não da cena. Troca de área/F3 preserva HP e limpa timers/recuo/guarda; F9 bem-sucedido e reinício recriam 100 HP; sono/colapso bem-sucedido restaura a vida apenas na publicação após save válido, e falha de validação/escrita mantém o HP vivo. Zero HP cancela golpes/IA, bloqueia input/transições de gameplay e usa `SceneManager`/release barrier para ativar o spawn seguro `arenaReturn`; a vida só é restaurada após a ativação confirmada, com erro notificado e nova tentativa enquanto bloqueado. Não avança relógio/dia, não processa noite, não salva automaticamente e cede prioridade ao colapso de 26:00. HP/derrota ainda **não** são gravados no save v1.
- **Apresentação:** `Textures/Combat.png` passou a 160×96 preservando os recortes 19A e adicionando seis quadros 24×24 do gel (idle, chase, windup comprimido, lunge, hit e derrotado) gerados por `scripts/art/generate_combat_art.py`. `CombatAtlas` e `ContentValidator` validam o novo tamanho/recortes. A HUD desenha HP compacto acima da hotbar em área de combate ou com vida incompleta, independente de diagnósticos/dicas, sem sobrepor hotbar/menu/tooltip/diálogo; dano usa flash/contorno e barra vermelha, guarda usa linha frontal e indicador azul, windup usa o quadro comprimido e a derrota usa sprite/barra vazia. `LoadContent` mantém uma única textura compartilhada e o caminho de desenho usa buffers ordenados e culling existentes.

### Verificação executada

- Builds Debug e Release com **0 warnings/0 erros**.
- **1057/1057 testes** em Debug e **1057/1057** em Release (0 falhas, 0 skips). Inclui os novos testes headless de impacto/recuo, catálogo/validação, rejeição de spawns fora do mapa/em parede/em portal/próximos da entrada, spawn real da Arena, IA, 12 golpes de 2, alvos múltiplos por ID, guarda frontal/traseira/cooldown, HP/restore e geometria do HUD.
- `--validate-content` (Debug, Release e raiz de origem) com **0 erros/0 avisos** nas três execuções.
- Smoke Debug 180 frames na Fazenda: `243 updates/180 frames`, recursos `0/0/0`, draw estável 0 bytes. Smoke Release: `240 updates/180 frames`, `0/0/0`, 0 bytes estáveis. Perfil Release 1800 no Pátio: `1824 updates/1800 frames`, 0 bytes estáveis de update/draw nos quatro cenários; `frameMaxMs=32,2499` em `camera` (sem pico reproduzido). 1000 ciclos de cena incluindo a Arena: `1065 updates/1041 frames`, recursos finais `0/0/0`, heap gerenciado observado de `4.239.784` a `8.433.040` bytes; as amostras de ciclo não são benchmark isolado de combate.
- A Arena foi instanciada/renderizada no ciclo de cenas, mas **a interação física do gel (perseguição visual, lunge, dano recebido, guarda e derrota) não foi exercitada por input real** nesta sessão; os fluxos foram provados por testes de integração headless usando os executores de produção. Inspeção visual/manual, áudio, F5/F9 interativo, Windows e Android continuam **NÃO VERIFICADOS**.

### Pendências e próximo passo

- 19C deve definir persistência de HP/derrota/respawn definitivo, migração/concessão de espada a saves legados e integração de save; nada disso foi antecipado.
- Permanecem fora do lote: RNG/crítico/XP/energia/profissões/loot/equipamento/projéteis/mineração/penalidades econômicas/Debuff Slimed e efeitos de partículas.
- Próximo passo permitido: **inspeção manual do 19B** ou **19C somente com autorização explícita**.


## Fase 19A — Combat Foundation & Directional Sword — 01/12/2026

Este lote executou **somente o 19A** e inicia a Fase 19 com a fundação genérica de combate 2D em `CCChaos.Engine.Combat` e a fatia jogável na demo (espada inicial `starterSword`, golpe direcional com intervalo entre ataques, alvo de treino passivo na Sala e feedback localizado/HUD). **Inimigos ativos (19B) e integração definitiva/migração de saves (19C) não foram iniciados; a Fase 19 não está concluída.**

- **Estado Git verificado na partida e no encerramento:** `HEAD` em `699e36d` (`feat: complete phase 18 resource gameplay integration`), tag `phase-18` presente no repositório; o trabalho do 19A permanece **não commitado**, sem commit, stage, tag, push, reset ou clean. Os aceites manuais pendentes da Fase 18 e desta entrega 19A continuam pendentes.

### Núcleo na Engine (`CCChaos.Engine.Combat`)

- **`HealthState` / `DamageResult` (`NEW`):** vida positiva com limites `[0, MaximumHealth]`, estado derivado `IsAlive`/`IsDefeated`, dano inteiro positivo com saturação sem underflow/overflow, transição única `DefeatedNow` ao atingir zero e `Restore(int)` validado para uso futuro; recursos destrutíveis permanecem no domínio próprio (`ResourceSession`) e `EntityState` não foi alterado.
- **`CombatBox` / `CombatGeometry` (`NEW`):** AABB de mundo com dimensões positivas e preservação de precisão `float` (`Intersects` estrito: tangência não acerta); `FrontalBox` constrói a região frontal cardinal a partir da borda do footprint do atacante com `reach` e `lateralExtension`.
- **`AttackTimeline` (`NEW`):** janelas semiabertas `Idle → Preparation → Active → Recovery → Idle` movidas exclusivamente pelo `elapsed` do gameplay (`Update`), com travamento de reentrada/fila durante o golpe, reset explícito (`Cancel`) e resolução segura em catch-up (a janela ativa não é pulada nem aplicada duas vezes).
- **`HitQuery` (`NEW`):** deduplicação por ID (`TryRegisterHit`/`BeginAttack`/`Reset`), permitindo múltiplos alvos distintos no mesmo golpe e garantindo no máximo um dano por alvo por golpe, sem depender de invulnerabilidade global.

### Integração jogável no Game (`CCChaos.Game.Combat` e `Farming`/`ContentValidation`)

- **Espada e atlas (`Data/items.json`, `FarmingAtlas`, `CombatAtlas`, `scripts/art/generate_combat_art.py`):** `starterSword` ("Espada Simples", categoria `weapon`, `maxStack=1`, `atlasFrame=28`) com `WeaponDefinition` (`damage=3`, `reach=24`, `lateralExtension=8`, `preparationMilliseconds=80`, `activeMilliseconds=100`, `recoveryMilliseconds=220`; total 400 ms). `Farming.png` recebeu apenas o ícone da espada no frame 28 (frames 0–27 verificados bit a bit por SHA-256). `Content/Textures/Combat.png` (128×64, registrado em `Content.mgcb`) armazena os sprites do boneco intacto/derrotado (16×24) e das varreduras cardinais (24×32 e 32×24), validados em `ContentValidator` e `DemoGame.LoadContent`.
- **Inventário e saves:** `Inventory.CreateStarting` adiciona `starterSword` no slot 6 (após os 6 slots históricos do kit inicial, preservando IDs e quantidades). Saves sem bloco `farming` recebem o mesmo kit inicial; saves com inventário persistido não ganham a espada por reload e preservam a reconciliação 18C de machado/picareta; saves que contêm `starterSword` fazem round-trip no schema v1 existente sem campos de combate.
- **Execução e alvo (`CombatActionExecutor`, `TrainingDummy`, `Room.tmj`, `DemoScene`):** `UseTool` (LMB/`C`) despacha `IsWeapon` antes de `ExecuteToolAction`; o ponteiro em coordenadas de mundo (LMB) ou o `facing` (`C`, ou desempate diagonal determinístico/cursor no centro) trava a direção no início do golpe e mantém o jogador imóvel durante o golpe. Troca de item selecionado (`CancelIfSelectionChanged`), `Exit()` (troca de área, `F3`, `F9`, sono publicado) cancelam o golpe; pausa modal congela `DemoScene.Update` (com release barrier ao retomar) e perda de foco desabilita novas entradas com supressão até liberação ao reativar. `HasLineOfSight` sobre `ICollisionSource` impede golpe através de paredes sólidas. O boneco `training.room` em `(320, 272)` na Sala tem 12 de vida (4 golpes de 3), é transitório (reinicia ao entrar na área ou carregar save), exibe flash de impacto, barra compacta de HP em coordenadas de mundo e sprite derrotado distinto.
- **Diferenças conscientes da referência (Stardew Valley):** dano fixo 3 (sem RNG), sem gasto de energia, sem bloqueio secundário no RMB/`X` (`CheckAction` preservado), sem knockback, sem críticos/defesa/XP e sem drop; alcance 24 px + extensão lateral 8 px + timing 80/100/220 ms são parâmetros próprios da CCChaos para 19A.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes:** **1040/1040** em Debug e **1040/1040** em Release (0 falhas, 0 skips): +20 testes novos/ampliados (núcleo da Engine sem `GraphicsDevice`, integração `CombatIntegrationTests` sobre produção/saves/UI/zoom, validações negativas em `ContentValidatorTests` e atualização de 5 arquivos de testes existentes para o novo slot 6 do kit inicial).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game`, `--validate-content` e `--release --validate-content` concluíram com **0 erros e 0 avisos**.
- **Smoke gráfico (180 frames, save isolado):** iniciou na **Fazenda**, código 0, **241 updates / 180 frames**, recursos descartados `0/0/0`, **0 bytes** de alocação no draw nos intervalos estáveis.
- **Perfil Release (1800 frames, save isolado):** iniciou no **Pátio**, código 0, **1817 updates / 1800 frames**, `inactiveUpdates=0`, recursos `0/0/0`; nos quatro cenários (`dialogue`, `walking`, `collision`, `camera`), **0 bytes** em `updateAllocatedBytes` e **0 bytes** em `drawAllocatedBytes` (houve um pico isolado `frameMaxMs=67,71` em `walking`, média 17,25 ms / P95 17,13 ms). O perfil no Pátio não exercita o combate na Sala.
- **Ciclos de cena (1000 transições, save isolado):** código 0, **1000 transições** (`1088 updates / 383 frames`), atores/recursos estáveis em `1/1/2`, descarte final `0/0/0`, heap entre 3.938.288 e 8.135.472 bytes.
- **Limitações e pendências:** testes automatizados não instanciam `DemoScene`/`DemoGame` (`GraphicsDevice`), portanto aparência visual dos sprites, feedback de impacto e controle físico do combate na Sala exigem verificação manual (checklist sugerida não executada pelo agente). **Próximo passo permitido:** inspeção manual do 19A ou execução do **19B** mediante autorização explícita (reutilizando `HealthState`/`DamageResult`, `CombatBox`/`CombatGeometry`, `AttackTimeline`, `HitQuery`, `CombatActionExecutor` e `Textures/Combat.png`).

---

## Fase 18D — Integração jogável, fidelidade e validação final — 30/11/2026

Este lote executou **somente o 18D** e encerra a Fase 18 no código e na verificação automática, sem commit, stage, tag ou push. O 18D não adiciona uma nova mecânica de recursos: consolida o caminho de produção já usado pelo jogo, prova a transação de sono/colapso e cobre a integração entre ação, inventário, colisão, navegação e save. **A Fase 19 não foi iniciada.**

### Integração de produção

- `ResourceActionExecutor` é o caminho único usado por `DemoScene.ExecuteToolAction`: recebe o `ResourceState` resolvido pelo `TargetResolver`, consulta o item selecionado, pré-valida a recompensa inteira com `Inventory.CanAdd`, aplica o golpe e só publica a recompensa quando o resultado é uma transição. Em mudança de estágio, reaplica `ResourceCollisionHydrator`, invalida a navegação de NPCs e reconstrói a faixa estática; não existe resolver, renderer ou inventário paralelo.
- `DayTransitionRunner` extrai a orquestração compartilhada de sono voluntário e colapso usada por `DemoGame`: planeja, prepara farming/clock/NPCs, captura recursos e inventário, valida o candidato, cria a cena de destino, grava e só então publica. Falha de validação ou de escrita descarta a cena candidata, não altera o estado vivo e não publica; a nova tentativa avança exatamente um dia. A política de sono voluntário versus colapso automático permanece no `DemoGame`.
- A Engine continuou em **KEEP**: `DynamicObstacleGrid`, `DepthElement`/`DepthSort`, `JsonSaveStore` e as APIs de cena já atendiam. Catálogo, recompensa, capacidade, colisão, save e diagnóstico continuam Game-owned.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes:** **1020/1020** em Debug e **1020/1020** em Release (0 falhas, 0 skips). O 18D adicionou/ajustou provas focais: caminho de produção com +12/+5/+1, ferramenta errada, alvo fora de alcance, recusa atômica com inventário cheio, aceitação com doze slots ocupados e pilha compatível, invalidação/replanilha de navegação, round-trip com área inativa e rebind Fazenda→Pátio→Fazenda, candidato noturno sem mutação viva, falha de escrita/validação sem publicação e retry de um dia, além do legado sem recursos e dos snapshots malformados.
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game`, `--validate-content` e `--release --validate-content` concluíram com **0 erros e 0 avisos**.
- **Smoke gráfico (180 frames, save isolado em `/tmp/ccchaos-18d-smoke.393Poi`):** iniciou na **Fazenda**, encerrou com código 0, **318 updates / 180 frames**, recursos de cena descartados `0/0/0` e **0 bytes de alocação no draw** nos frames estáveis.
- **Perfil Release (1800 frames, save isolado em `/tmp/ccchaos-18d-profile.T382rb`):** iniciou no **Pátio**, encerrou com código 0, **1845 updates / 1800 frames**, quatro cenários, **0 bytes** de alocação estável em draw/update, `inactiveUpdates=0`, recursos `0/0/0`. O perfil não mede a destruição de recursos na Fazenda.
- **Ciclos de cena (1000 transições, save isolado em `/tmp/ccchaos-18d-cycles.nPOOTR`):** encerrou com código 0, **1000 transições**, **1065 updates / 1051 frames**, cenas/texturas/entidades estáveis em `1/1/2`, recursos finais `0/0/0` e heap entre 3.883.640 e 8.076.528 bytes. A alocação de update observada (~4,4 MB por 60 ciclos) vem da reconstrução de cena, não do draw por frame.
- **Pendente de inspeção manual:** golpes reais, toco/remoção, ícones e tooltips de madeira/pedra, inventário cheio, F5/F9 em novo processo, sono, troca de área e reinício. Os testes não instanciam `DemoScene`/`DemoGame` porque exigem `GraphicsDevice`; exercitam as mesmas classes de produção `ResourceActionExecutor` e `DayTransitionRunner`. A aparência, o input físico, o áudio, Windows e Android não foram verificados. O próximo passo depende de autorização explícita; o 18D termina aqui.

---

## Fase 18C — Recompensas, inventário e persistência dos recursos — 30/11/2026

Este lote executou **somente o 18C** sobre o 18A/18B: madeira e pedra entram no inventário real ao concluir transições elegíveis, o último golpe é recusado atomicamente quando a recompensa não cabe, e estágio/HP/remoção/colisão dos 18 recursos passam a acompanhar o save. **O 18D e a Fase 19 não foram iniciados.** Não há drop físico, RNG, regeneração, profissão, energia/XP, crafting, ferramenta melhorada ou UI nova. Nenhum commit, stage, tag ou push foi criado.

### Recompensas e inventário

- `Data/resources.json` v2 declara `intactReward`/`stumpReward` por tipo: árvore `intact→stump` = **12 wood**, `stump→removed` = **5 wood**; pedra `intact→removed` = **1 stone**. O parser exige quantidade entre 1 e 999; o validador compartilhado exige item existente, empilhável e compatível com o estágio (toco só existe em tipo com `stumpHits > 0`).
- `wood` e `stone` são itens `produce`/`maxStack=99` nos frames **26/27** de `Farming.png` 128×64; os frames 0–25 permanecem intactos e 28–31 continuam reservados. Os ícones foram gerados por `scripts/art/generate_farming_materials.py` na pipeline existente; não há textura criada por frame nem `SpriteBatch` paralelo.
- `ResourceSession.ApplyHit` devolve `ResourceHitOutcome(Result, Reward)`: golpe intermediário, ferramenta errada e recurso removido não devolvem recompensa. Antes de concluir a transição, `DemoScene` consulta `Inventory.CanAdd` para a recompensa **inteira**; se não couber, devolve `InventoryFull` sem alterar HP, estágio, `Version`, colisão ou itens e mostra `"Inventário cheio."`. Doze slots ocupados com espaço em stack compatível **não** são inventário cheio.
- `DemoScene.ExecuteResourceHit` só publica a recompensa depois do resultado de transição, adiciona ao mesmo `Inventory` vivo (sem trocar a instância) e só então reaplica o hidratador, invalida a navegação e reconstrói o desenho. Nenhuma recompensa é concedida em load, reidratação, reconstrução de cena, troca de área ou processamento noturno.

### Persistência e legado

- `DemoSaveData.Resources` é um campo **opcional e aditivo**: lista esparsa de divergências com `areaId`, `instanceId` estável, `stage` (`intact`/`stump`/`removed`) e `remainingHits`. Ausência significa estado autoral inicial, nunca removido. A ordem de captura segue o catálogo, sem GID, índice de camada ou posição visual.
- `ResourceSession.Restore` valida o DTO inteiro antes de publicar: duplicata, ID desconhecido, área divergente, estágio inválido, HP fora de `1..intactHits`/`1..stumpHits`, removido com HP diferente de zero, coleção nula e excesso de entradas. `DemoSaveData.Validate` usa a sessão restaurada para validar jogador/NPC/objetos sobre células que deixaram de bloquear; save inválido não altera o estado vivo.
- O envelope do save continua **v1**, `CalendarVersion=1`, escrita atômica e limite de 1 MiB. F5 captura inventário e recursos no mesmo `DemoSaveData`; F9 só substitui `_worldResources` depois de validar e construir a cena candidata. Trocas de área compartilham a mesma sessão viva. O candidato de sono/colapso inclui recursos, inventário, clock, farming e NPCs e só publica depois da gravação bem-sucedida.
- Saves sem `resources` restauram as 18 instâncias intactas. Inventários legados sem axe/pickaxe recebem **uma única reconciliação** em slots vazios, sem recriar o kit inicial nem sobrescrever itens; se não houver espaço, `ToolReconciliationPending` persiste e só é consumido por um evento real de capacidade (plantar a última semente), nunca por polling ou reload.
- A Engine permaneceu em **KEEP**: `DynamicObstacleGrid`, `DepthElement`/`DepthSort`, `JsonSaveStore` e as APIs de cena já bastavam. Toda a política de recompensa, capacidade, catálogo, colisão e save continua Game-owned.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes:** **1012/1012** em Debug e **1012/1012** em Release (0 falhas, 0 skips; +14 focais sobre os 998 do 18B), cobrindo recompensa única por transição, ferramenta errada, atomicidade de inventário cheio, 12 slots com stack compatível, round-trip real no `JsonSaveStore`, área inativa, F9 repetido sem duplicação, candidato noturno, save legado sem recursos, snapshots malformados e reconciliação pendente de ferramentas.
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` e `--validate-content` na saída Release concluíram com **0 erros e 0 avisos**.
- **Smoke gráfico (180 frames, save isolado em `/tmp/opencode/ccchaos-18c-20261130-065003/save`):** iniciou na **Fazenda**, encerrou com código 0, **215 updates / 180 frames**, recursos de cena descartados `0/0/0` e **0 bytes de alocação no draw** nos frames estáveis.
- **Pendente de inspeção manual:** derrubar/remover árvore e quebrar pedra com as teclas reais; conferir ícones/tooltips de madeira e pedra; encher o inventário e validar a recusa sem perda; testar F5/F9 em novo processo, sono e troca de área. Windows, Android e áudio não foram testados. O próximo passo depende de autorização explícita; o 18D **não foi iniciado**.

---

## Fase 18B — Uso de ferramenta, dano e estágios visuais de recursos — 28/11/2026

Este lote executou **somente o 18B**: expôs machado/picareta via `UseTool`, aplicou dano e transições `intact` → `stump` → `removed` nas 13 árvores e 5 pedras, atualizou colisão/navegação e adicionou o recorte visual mínimo do toco. **O 18C, o 18D e a Fase 19 não foram iniciados.** Não há recompensa, queda de item, regeneração, persistência do estágio no save nem migração de inventário. Nenhum commit, stage, tag ou push foi criado.

### Contrato de dados e itens

- `Data/resources.json` passou ao **v2**: cada tipo declara `toolItemId` (`tree` → `axe`, `rock` → `pickaxe`) e cada `visual` declara `stumpRows` (árvore `1`, pedra `0`). O gerador `scripts/art/generate_farm_map.py` emite os dois campos a partir das mesmas listas de `Farm.tmj`; duas execuções produziram hashes idênticos.
- O parser rejeita ferramenta ausente/inválida, `stumpRows` fora da altura, tipo com toco sem linha visível e tipo sem toco com `stumpRows` diferente de zero. O validador exige que a ferramenta exista em `items.json` e pertença à categoria `tool`; `DemoGame.LoadContent` e `--validate-content` passam o `ItemCatalog` real.
- `Data/items.json` ganhou `axe` (frame 24) e `pickaxe` (frame 25), ambos `tool`/`maxStack=1`. `Content/Farming.png` foi ampliado de 128×48 para **128×64** (8×4, 32 células); os frames 0–23 permanecem intactos e 26–31 ficam reservados. `FarmingAtlas` acompanhou o novo layout.
- O inventário inicial de um jogo novo passou a ser: enxada, regador, machado, picareta, 6 sementes A e 4 sementes B; os seis slots restantes continuam vazios. Saves legados sem o bloco `farming` recebem esse inventário uma única vez; saves com inventário persistido **não** ganham as ferramentas automaticamente, pois não houve migração neste lote.

### Runtime e apresentação

- `ResourceSession.ApplyHit(id, selectedItemId)` só muta com a ferramenta autorada. Ferramenta errada devolve `WrongTool` sem incrementar `Version`; recurso removido devolve `Unchanged`. `TryGetAt(areaId, x, y)` localiza apenas células bloqueantes vivas — copas e células livres não são alvo.
- `DemoScene.ExecuteToolAction` consulta o recurso bloqueante **antes** do farmland. Em mudança de estágio, reaplica `ResourceCollisionHydrator`, invalida a navegação de NPCs e reconstrói os itens estáticos de desenho. O toco continua bloqueando; a remoção libera somente a contribuição dinâmica, nunca uma célula estática compartilhada.
- O desenho por profundidade ganhou uma linha mínima visível por item: intacto desenha todas as células, toco desenha apenas as `stumpRows` inferiores e removido não desenha a camada. Não há sprite paralelo nem camada extra.
- A barra de dicas usa `farming-messages.json` para informar dano com acertos restantes, entrada no toco, remoção e ferramenta errada.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes:** **998/998** em Debug e **998/998** em Release (0 falhas, 0 skips; +2 focais em relação ao 18A: `TryGetAt` em células bloqueantes e rejeição de ferramenta inexistente/não-tool; os testes existentes de árvore/pedra/colisão foram estendidos para ferramenta e `stumpRows`).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` e `--validate-content` na saída compilada concluíram com **0 erros e 0 avisos**.
- **Gerador:** duas execuções consecutivas produziram hashes idênticos de `Farm.tmj`, `resources.json`, manifesto e prévias; `Farm.tmj` e as prévias não mudaram, somente o catálogo e o texto do manifesto.
- **Smoke gráfico (180 frames, save isolado em `/tmp/ccchaos-18b-smoke`):** iniciou na **Fazenda**, encerrou com código 0, **241 updates / 180 frames**, recursos de cena descartados `0/0/0` e **0 bytes de alocação no draw** nos frames estáveis.
- **Pendente de inspeção manual:** golpear uma árvore 15 vezes (10 intacto + 5 toco), uma pedra 1 vez, conferir a mensagem de ferramenta errada, o recorte do toco, a colisão após remoção e a seleção dos novos ícones na hotbar/menu; confirmar que carregar save reinicia os recursos intactos. Windows, Android e áudio não foram testados. O próximo lote depende de autorização explícita; o 18C **não foi iniciado**.

---

## Fase 18A — Autoria e domínio de recursos / colisão de base — 27/11/2026

Este lote executou **somente o 18A**: criou o catálogo Game-owned de recursos conversíveis, retirou da colisão estática apenas os 23 footprints convertidos, reidratou essa colisão pela sessão de recursos e comprovou os estados puros `intact`/`stump`/`removed`. **O 18B, o 18C, o 18D e a Fase 19 não foram iniciados.** Não há ferramenta, dano jogável, recompensa, migração visual nem persistência de estado de recurso neste lote. Nenhum commit, stage, tag ou push foi criado.

### Catálogo e autoria

- `src/CCChaos.Game/Data/resources.json` é **gerado por `scripts/art/generate_farm_map.py`** a partir das mesmas listas `TREES` e `ROCKS` que produzem `Farm.tmj`; IDs, camadas visuais e footprints não podem divergir do mapa. Duas execuções do gerador produziram hashes idênticos para `.tmj`, catálogo, manifesto e prévias.
- O catálogo v1 declara 2 tipos (`tree`: 10 acertos intacto + 5 toco; `rock`: 1 acerto, sem toco) e **18 instâncias** — 13 árvores e 5 pedras — com IDs estáveis (`farm.tree.west_a` … `farm.rock.south`), `areaId`, `typeId`, retângulo visual da camada `Tree_*`/`Rock_*` e `blockingCells`.
- Footprints: árvore bloqueia apenas o tronco 1×1 `(x+1,y+3)`; pedra bloqueia a linha inferior 2×1. Copa/corpo superior continuam livres. Cercas, arbustos, troncos caídos e demais props permanecem estáticos e intocáveis.
- `Farm.tmj` passou de **143 para 120 células** em `Obstacles`: foram removidas somente as 23 células dos recursos convertidos, sem compartilhar célula com cerca, poste, prop, spawn, portal, farmland ou rota de NPC. O gerador rejeita interseção entre footprint de recurso e obstáculo permanente.
- A representação visual continua sendo **apenas** as camadas `Tree_*`/`Rock_*`; o 18A não duplica sprites nem migra o desenho.

### Runtime, colisão e validação

- Novos tipos Game-owned em `Gameplay/Resources/`: `ResourceCatalog` (leitura/limites), `ResourceState`/`ResourceSession` (estado puro e versão), `ResourceCollisionHydrator` (reidratação) e `ResourceValidator` (autoria contra os mapas reais).
- `DemoGame` é dono de uma única `ResourceSession`, como já ocorre com `FarmingSession`; ela sobrevive a trocas de área durante a sessão e é reiniciada ao carregar save. Cada `DemoScene` cria seu `DynamicObstacleGrid`, aplica props/objetos colocados e reidrata os recursos da área ativa; o `Update` reaplica somente quando a versão da sessão muda.
- O hidratador mantém exatamente uma contribuição por célula, remove só o que ele próprio adicionou e nunca altera `TileMap.IsSolid`. Uma célula estática compartilhada por cerca/água permanece sólida mesmo após a remoção do recurso.
- `ResourceValidator` é compartilhado por `DemoGame.LoadContent` e `--validate-content`: confere área carregada, camada de profundidade existente, bounds visuais exatos, retângulo completo, footprint dentro do visual, células disjuntas, ausência de colisão estática, farmland, props, spawns, portais e área protegida de NPC.
- `DemoSaveData.Validate` recebe o catálogo opcional e trata todo recurso como intacto ao validar jogador/NPC/objeto, já que o save 18A não persiste o estágio. O envelope e o schema de save **não mudaram**; carregar um save reinicia os recursos intactos.
- **Ownership:** Engine em **KEEP** — `DynamicObstacleGrid` já oferece contagem independente por célula, `add/remove` e composição com a base estática. Catálogo, regras de tipo, estado e validação são política do Game. Nenhuma API da Engine foi alterada.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes:** **996/996** em Debug e **996/996** em Release (0 falhas, 0 skips; +7 focais: catálogo, hidratação, árvore intacto→toco→removido, pedra em um acerto, troca de área, autorias inválidas e validador negativo).
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` e `--validate-content` na saída compilada concluíram com **0 erros e 0 avisos**.
- **Gerador:** duas execuções consecutivas produziram hashes idênticos de `Farm.tmj`, `resources.json`, manifesto e prévias.
- **Smoke gráfico (180 frames, save isolado em `/tmp/ccchaos-18a-smoke`):** iniciou na **Fazenda**, encerrou com código 0, **346 updates / 180 frames**, recursos de cena descartados `0/0/0` e **0 bytes de alocação no draw**.
- **Pendente:** inspeção manual do bloqueio das árvores/pedras, da troca de área e do save/load no runtime; aceite do proprietário. O `NpcScheduleValidator` ainda raciocina sobre a colisão estática; as rotas atuais da Fazenda não cruzam os recursos, mas a integração com o catálogo dinâmico deve ser reavaliada quando o catálogo crescer. A remoção visual, ferramentas, recompensas e persistência pertencem ao 18B+ e **não foram iniciadas**.

---

## Fase 17.3 — Correções de colisão localizada e ocultação de dicas na Fazenda — 22/11/2026

Este lote executou **somente o patch corretivo 17.3**, tratando pontualmente os três defeitos residuais observados pelo proprietário em teste manual após a Fase 17.2. **A Fase 18 não foi iniciada**, nenhum asset novo foi adicionado e os contratos existentes foram preservados.

### Três correções implementadas

1. **A. Colisão e profundidade das rochas (Defeito A):**
   - **Causa raiz:** as 5 rochas 2×2 da Fazenda eram geradas na camada plana `Details`, sem ordenação por profundidade (`depthMode="feet"`). Ao se aproximar pelo norte (linha 26), o ator tinha `FeetY` menor que o objeto, mas por estar na camada de atores desenhada após `Details`, suas pernas apareciam desenhadas sobre a rocha.
   - **Correção:** as rochas foram extraídas da camada plana `Details` e autoradas em 5 camadas independentes de profundidade (`Rock_West`, `Rock_East_A`, `Rock_East_B`, `Rock_Lake`, `Rock_South`) com `depthMode="feet"`, `renderLayer="world"` e `FeetY = (row + 2) * 16`. Na camada `Obstacles`, a colisão estática permaneceu apenas na linha inferior física de 2×1 tiles (`(row + 1)`), permitindo que a metade superior do visual faça oclusão determinística do ator quando este estiver no norte (pernas ocluídas pela rocha), enquanto no sul o ator é desenhado na frente.
2. **B. Passagem física pelas cercas (Defeito B):**
   - **Causa raiz:** todas as aberturas das cercas tinham largura de apenas 1 tile (16 px). Um ator com colisão 16×16 navegando com fração subpixel colidia com os segmentos laterais ao tentar entrar nos canteiros da fazenda.
   - **Correção:** todas as aberturas de cerca foram ampliadas para 2 tiles inteiros (32 px) em `scripts/art/generate_farm_map.py` (aberturas norte `x=15..16, y=19`, sul `x=15..16, y=37`, leste `x=31, y=28..29` e sul do pátio `x=8..9, y=10`), e foi adicionada uma abertura oeste (`x=8, y=24..25`) que conecta diretamente o pátio ao canteiro de testes 8×6. A camada `Obstacles` passou de 149 para 143 células e a BFS confirma navegação sem atrito de corpos 16×16 para todas as parcelas agrícolas.
3. **C. Ocultação completa de diagnósticos e barra de dicas (Defeito C):**
   - **Causa raiz:** em `DemoGame.cs`, `hud.HintStripBounds` e o texto de dicas eram desenhados mesmo com `!_uiState.ShowDiagnosticsAndHints`. Além disso, `DemoUiPointer.cs` consumia cliques sobre a faixa de dicas mesmo quando o cabeçalho/diagnósticos estavam ocultos.
   - **Correção:** a renderização da barra de dicas e de seus textos foi condicionada a `_uiState.ShowDiagnosticsAndHints`. Quando desativada, a barra superior preta desaparece por completo; a exibição do relógio/calendário recebeu um fundo preto compacto autossuficiente para manter a legibilidade sem depender da barra de diagnósticos. `DemoUiPointer` foi atualizado para não consumir cliques na área da barra quando `headerVisible` for falso.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes unitários/integração:** **989/989 testes** em Debug e **989/989** em Release (0 falhas, 0 skips, +2 testes novos cobrindo ordenação por pés de rochas e passabilidade física 16×16 nas cercas).
- **Validação de conteúdo:** `./play --validate-content src/CCChaos.Game` e `./play --release --validate-content` concluíram com **0 erros e 0 avisos**.
- **Smoke gráfico (180 frames):** execução normal com save isolado em `/tmp/ccchaos-play-1000`, 60 FPS cravado, 0 bytes alocados no draw e descarte total de recursos (`0/0/0`).
- **Pendente:** inspeção e aceite manual do proprietário via `./play`.

---

## Fase 17.2 — Patch corretivo pós-teste manual da Fazenda — 22/11/2026

Este lote executou **somente o patch corretivo 17.2**, posterior aos lotes World & Art Fidelity 6A–6C, tratando exclusivamente os seis defeitos observados pelo proprietário ao jogar com `./play`. **A Fase 18 não foi iniciada** e este lote não reabre a Fase 17. A tag `phase-17` continua sendo a última tag formal; nenhuma tag `phase-17.2`, commit ou push foi criado, aguardando aceite manual do proprietário.

### Seis correções implementadas

1. **A. Colisão dos props da Fazenda:** a camada `Obstacles` em `Farm.tmj` e no gerador `scripts/art/generate_farm_map.py` recebeu 149 células sólidas (GID 128 com `solid=true`), cobrindo o footprint físico de cercas (com aberturas transitáveis preservadas), troncos cortados, pedras e arbustos, além dos 13 troncos de árvore. A BFS confirma conectividade para todas as áreas e canteiros.
2. **B. Remoção do portal Farm→Room no topo:** o gatilho automático `toRoom` na borda superior da Fazenda e o link reverso órfão em `Room.tmj` foram removidos; a faixa superior é caminhável ou limitada por bordas normais. A Sala continua acessível via Pátio e pelo atalho de depuração `F3`.
3. **C. Solo molhado sob cultivo:** corrigida a sobreposição visual sem alterar atlas ou IDs. `FarmingAtlas.CreatePlantLayer` deriva `PlantTexture` removendo o fundo de solo seco dos frames de cultivo; a cena desenha o solo preparado (seco ou molhado, respeitando o estado real) e a planta transparente por cima na ordenação por profundidade.
4. **D. Legibilidade da UI em escalas reduzidas (75–150%):** introduzido `UiRasterSnap` na Engine para alinhar bordas, ícones e glifos aos pixels internos do render target sob `SamplerState.PointClamp`, eliminando distorções de escala fracionária mantendo a resolução lógica 480×270 e a paridade exata entre desenho e hit testing.
5. **E. Remoção de nomes espremidos no menu 4×3:** o menu de inventário não desenha mais os nomes sob cada slot; o nome completo e a quantidade são exibidos contextualmente no `DemoTooltipView` ao passar o mouse ou selecionar o item via teclado.
6. **F. Toggle no menu para ocultar diagnósticos e dicas:** adicionada a opção "Mostrar diagnósticos e dicas" no menu `E`/`Esc`. Quando desativada (`off`), o cabeçalho diagnóstico, a legenda de comandos, a janela de dicas e o overlay de F12 deixam de ser renderizados e de ocupar espaço na gameplay. O estado é transitório da sessão, sobrevivendo a transições de área sem poluir `settings.json` ou `save.json`.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug/Release --no-restore -m:1`).
- **Testes unitários/integração:** **987/987 testes** em Debug e **987/987** em Release (0 falhas, 0 skips).
- **Validação de conteúdo:** `./play --validate-content src/CCChaos.Game` e `./play --release --validate-content` concluíram com **0 erros e 0 avisos**.
- **Smoke Debug/Release (180 frames):** execução normal com save isolado em `/tmp/ccchaos-play-1000`, recursos descartados (`cenas=0, texturas=0, entidades=0`).
- **Perfil Release (1.800 frames):** **1.819 updates / 1.800 frames**, recursos descartados (`0/0/0`) e **0 bytes de alocação no draw** nos quatro cenários (`dialogue`, `walking`, `collision`, `camera`).
- **Pendente:** inspeção e aceite manual do proprietário via `./play`.

---

## World & Art Fidelity — Lote 6C: Fazenda jogável, links, farming e visita de NPC — 22/11/2026

Este lote executou somente o **6C**: registrar `Farm.tmj` como área inicial jogável, conectar Fazenda↔Pátio e Fazenda↔Sala, habilitar farming nas parcelas, adicionar colisão estática de tronco e uma visita do NPC existente, com persistência e validação. **A Fase 18 não foi iniciada.** O trabalho de 6A/6B/6C foi registrado no commit local `8f9b024`; o `HEAD` anterior era `51ba7a3` (tag `Fidelidade`), a última tag `phase-N` continua `phase-17`, e nenhuma tag, push, reset ou clean adicional foi criado. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e intocados.

### Registro, links e spawns

- `Data/settings.json`: `Maps/Farm.tmj` é a primeira entrada de `mapFiles`; `sceneNames` passou a `["Fazenda", "Pátio", "Sala de teste"]`. Jogo novo abre a primeira cena; save existente continua usando `areaId` como autoridade.
- `Farm.tmj`: 80×64, `mapId=farm`, **17 camadas** (Ground, Details, 13 `Tree_*`, `Obstacles` e `Locations`) e **4 objetos**. Spawns `start (5,9)/(80,144)` e `room (10,9)/(160,144)`; transições `toCourtyard (2,9)` → `courtyard/start` e `toRoom (10,8)` → `room/farm`.
- `Courtyard.tmj`: `toFarm (3..4,13..14)` → `farm/start`. `Room.tmj`: `toFarm (11..12,13..14)` → `farm/room` e spawn `farm (13,13)`. Pátio↔Sala foi preservado.
- Todos os links são recíprocos e os spawns de chegada ficam fora dos retângulos de portal; não há loop imediato. Testes cobrem reciprocidade e ausência de sobreposição.
- O gerador `scripts/art/generate_farm_map.py` foi atualizado junto com o `.tmj`; duas execuções produziram hashes idênticos. As prévias e o manifesto em `docs/art/6b/` foram atualizados para o 6C.

### Farming, colisão e NPC

- `Data/farmland.json`: `farm.main` `(9,20,22,17)` e `farm.secondary` `(36,24,9,9)`; `courtyard.garden` foi preservado. A parcela de teste `(11..18,23..28)` é 8×6 e permanece inteira dentro de `farm.main`.
- Colisão de tronco: camada `Obstacles` com o tile local 63 de `FarmProps` (GID 128), transparente e `solid=true`, na base central de cada árvore `(x+1,y+3)`. São 13 células; a copa 3×4 continua livre. Cercas continuam decorativas e não colidem — limitação provisória documentada.
- A BFS do gerador, ignorando água e troncos, confirma que canteiros, margem do lago, clareiras e reservas continuam alcançáveis a partir de `(5,9)`.
- `Data/schedules.json`: a agenda `default` de `courtyard.greeter` viaja às 10:00 para `farm/(11,9)`, visita `(5,16)` às 11:00 e segue às 12:00 para a Sala. Reutiliza roster, scheduler e portais existentes; não há NPC novo, clone, rota multi-hop ou scheduler paralelo.
- Testes de farming cobrem till→plant→water→sono→crescimento→colheita na Fazenda, um dia seco sem avanço e round-trip de save com progresso inativo no Pátio. A validação rejeita jogador/objeto sobre tronco, portal ou farmland e aceita saves legados no Pátio/Sala.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Leitura Tiled, tilesets, GIDs, camadas e `IsSolid` | Engine (`TiledMapReader`, `TileSet`, `TileMap`) | KEEP | a camada `Obstacles` usa o `solid` de tile já existente; nenhuma lacuna genérica apareceu |
| Colisão, cena, navegação e persistência | Engine | KEEP | portais, BFS, roster e save v1 já atendiam; não foi criado segundo mecanismo |
| Registro, spawns/portais e agenda | Game (`settings.json`, mapas, `schedules.json`) | NEW/EXTEND conteúdo | política específica do jogo |
| Regiões de farming | Game (`farmland.json`) | EXTEND conteúdo | duas regiões sobre terra já autorada; schema preservado |
| Perfil de desempenho | Game (`DemoPerformanceRun`, `DemoGame`) | EXTEND diagnóstico | cenário inicial explícito e roteiro estável; a Engine permaneceu KEEP |
| Testes de integração e conteúdo | `tests/CCChaos.Engine.Tests` | NEW/EXTEND testes | cobrem o comportamento concreto do 6C |

A Engine **não foi alterada** e continua sem referência ao Game. Não foi criado renderizador, colisor, scheduler ou parser concorrente.

### Correção do perfil de desempenho

A mudança de default para a Fazenda deslocou o roteiro de `--profile` para outro cenário: o `SwitchScene` inicial é suprimido pela barreira, então o perfil passou a executar na Fazenda e falhou na amostra de diálogo (`O roteiro do perfil não atingiu diálogo/câmera livre`). A correção ficou no Game, sem alterar a Engine:

- `DemoPerformanceRun.StartingAreaId = "courtyard"` declara o cenário explicitamente; `DemoGame` resolve o índice pelo `mapId` e não herda mais a primeira entrada de `mapFiles`.
- O roteiro aproxima o jogador do NPC antes do `CheckAction`, evita o novo portal `toFarm` no caminho de colisão e concentra as quatro amostras nos primeiros 1.100 updates. O `SwitchScene` inicial, que era suprimido, foi removido.
- `PerformanceProfileStartsWithExplicitRegisteredArea` verifica que o cenário do perfil está registrado e não é o mapa inicial de jogo novo. A suíte passou de 918 para **919** testes.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug|Release --no-restore -m:1`).
- **Testes:** **919/919** em Debug e **919/919** em Release, 0 falhas e 0 skips (909 anteriores + 9 focais/integração do 6C + 1 da regressão do perfil).
- **Conteúdo:** `--validate-content src/CCChaos.Game` (origem) e `--validate-content` nas saídas compiladas Debug e Release retornaram **0 erros e 0 avisos**.
- **Smoke Debug isolado:** a primeira execução terminou com código 0, iniciou em **Cena: Fazenda**, registrou **850 updates / 180 frames** e recursos **0/0/0** após o descarte; a amostra inicial sofreu throttling (1001,44 ms entre frames). A reexecução final, após a correção do perfil, registrou **190 updates / 180 frames**, **Cena: Fazenda** e recursos **0/0/0**. O smoke prova carga/renderização inicial da Fazenda e descarte, **não** travessia, farming ou sono por input.
- **Ciclos de cena:** `./play -- --save-directory /tmp/ccchaos-6c-cycles --scene-cycles 1000` concluiu **1.065 updates / 1.035 frames**, exercitou a Fazenda e terminou com recursos **0/0/0**.
- **Perfil Release:** `--profile 1800` com save isolado, iniciado explicitamente no Pátio, concluiu **1.822 updates / 1.800 frames**, `inactiveUpdates=0`, os quatro cenários amostrados (`dialogue` 91/91, `walking` 162/159, `collision` 41/41, `camera` 81/81), **0 bytes de alocação no draw** em todos e recursos **0/0/0** após o descarte. A primeira tentativa, ainda sem cenário explícito, falhou no roteiro e motivou a correção acima.
- **Não executado:** automação de teclado/mouse para atravessar portais, preparar/regar/plantar/colher, dormir e retornar; inspeção visual em runtime, áudio, Windows/Android e aceite estético.

### Limitações e próximo passo

- A Fazenda é tecnicamente jogável e inicial, mas a arte continua a do 6A, **provisória**: não há sprites finais de casa, estufa, celeiro, entrega ou correio, e não houve aceite estético humano.
- Cercas não colidem; a colisão de tronco é estática e não destrutível. Portões/interações de construção continuam ausentes.
- O smoke não substitui a verificação manual do fluxo completo. A visita do NPC é provada por testes de agenda/portal, não por inspeção visual da caminhada.
- Próximo passo permitido: avaliação do proprietário e aceite formal do 6C; **não iniciar a Fase 18** sem autorização explícita.

## World & Art Fidelity — Lote 6B: mapa Farm original e lançador `./play` — 21/11/2026

Este lote executou somente o **6B**: criar e validar o mapa `Farm.tmj` (80×64) inspirado na distribuição da Standard Farm, produzir prévias estáticas e adicionar o lançador `./play`. **6C e a Fase 18 não foram iniciados.** A fazenda **não foi registrada** como área jogável; `settings.json`, `Courtyard.tmj`, `Room.tmj`, spawns, portais, NPCs, agendas, input, câmera, farming, saves e schemas não foram alterados. O trabalho do 6A e do 6B permanece **não commitado**; `HEAD` observado é `51ba7a3`, a última tag continua `phase-17`, e nenhum commit, stage, tag, push, reset ou clean foi criado. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e intocados.

### Mapa e autoria

- `src/CCChaos.Game/Data/Maps/Farm.tmj`: 80×64 tiles de 16×16 (1280×1024 px), `mapId=farm`, 15 camadas. Duas camadas planas (`Ground` como única `layerRole=terrain`, `Details` em `renderLayer=world`) e 13 camadas `Tree_*` (`renderLayer=world`, `depthMode=feet`, composição 3×4 por árvore).
- Tilesets locais: `FarmTerrain` (`firstgid=1`, 64 tiles) e `FarmProps` (`firstgid=65`, 64 tiles), ambos 128×128 RGBA com `contentAsset`. Os `firstgid=9/73` do Pátio não foram reutilizados.
- Núcleo rural no topo: pátios de trilha não farmáveis reservam casa `(6..15,3..8)`, caixa de entrega `(17..18,4..5)`, correio `(17,7)`, estufa `(21..29,2..8)` e celeiro `(31..39,2..8)`. Não há sprite de construção, porta, interação ou colisão fictícia.
- Campo principal `(9..30,20..36)` — 22×17 tiles — e campo secundário `(36..44,24..32)` — 9×9 — em terra `farmable=true`/`diggable=true`. A parcela de teste é `(11..18,23..28)` — **8×6**, sem props, cerca, árvore ou água dentro do retângulo.
- Lago orgânico de **367 células**, bbox `(58..76,33..57)`, com máscaras ortogonais do 6A. A água declara `terrain=water`, `solid=true`, não farmável/escavável **somente neste mapa**; `TileMap.IsSolid` já a bloqueia. O Pátio mantém a água decorativa e passável.
- Conectividade autoral verificada por BFS a partir do spawn candidato `(5,9)` (pixel `80,144`): todas as células não-água são alcançáveis; o lago é um único componente. O gerador repete essa checagem antes de gravar.
- Árvores: 13 composições 3×4, cada uma em camada própria `depthMode=feet`, com `FeetY=(y+4)*16` e bounds `(x*16,y*16,48,64)`. `Tree_West_B` em `(2,22)` tem `FeetY=416` e bounds `(32,352,48,64)`; a prévia mostra o jogador atrás/à frente. Nenhuma árvore colide neste lote.
- A fonte autoral é `scripts/art/generate_farm_map.py` (determinístico, sem gerador genérico). O `.tmj` gravado é relido e as prévias são compostas a partir dele e dos PNGs finais do 6A. Duas execuções produziram hashes idênticos.
- Correções feitas durante a autoria: o lóbulo do lago que invadia a margem foi reposicionado; a cerca oeste não duplica mais o poste; esporões de uma célula foram removidos do lago; os pátios de construção passaram de terra para trilha para não parecerem canteiros; o marcador da caixa de entrega deixou de ter silhueta de árvore. Nenhum PNG do 6A foi alterado.

### Prévia estática

- `docs/art/6b/farm_map_1x.png`: 1280×1024 RGBA.
- `docs/art/6b/farm_plot_4x.png`: 1536×1344, recorte 4× nearest do campo principal/parcela de teste.
- `docs/art/6b/farm_lake_4x.png`: 1664×2112, recorte 4× do lago e margem.
- `docs/art/6b/farm_tree_occlusion_4x.png`: 896×896, recorte 4× da árvore com jogador atrás/à frente.
- `docs/art/6b/farm-map-manifest.md`: dimensões, tilesets/GIDs, regiões, spawn candidato, parcela, água/colisão, árvores, lacunas e hand-off.
- As imagens são **prévia estática**, não screenshot; não provam ordenação dinâmica, colisão em runtime, jogabilidade nem FPS da fazenda.

### Lançador `./play`

- `play` na raiz, Bash com `set -euo pipefail`, raiz via `${BASH_SOURCE[0]}`, arrays e sem `eval`.
- SDK fixado em `$HOME/.local/share/ccchaos/dotnet`; se ausente, informa o caminho e para, sem fallback ao .NET do sistema.
- Default: `--save-directory` isolado em `${TMPDIR:-/tmp}/ccchaos-play-<UID>`, injetado uma vez só em modos compatíveis. `--personal` usa o save padrão e é opt-in; combinar com `--save-directory` explícito é rejeitado. `--validate-content` não recebe injeção.
- `--build` executa `dotnet build CCChaos.sln -c Debug|Release --no-restore -m:1`; sem ele, `dotnet run --project src/CCChaos.Game -c Debug|Release --no-build --no-restore -- ...`. Não faz restore, publish nem build implícito; o código de saída é preservado por `exec`.
- Argumentos após `--` são repassados intactos; sem `--`, a primeira opção desconhecida inicia os argumentos do jogo (ex.: `./play --frames 180`). Flags desconhecidas não são absorvidas: chegam ao parser do jogo.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c Debug --no-restore -m:1`; Release via `./play --release --build -- --validate-content src/CCChaos.Game`).
- **Testes:** **909/909** em Debug e **909/909** em Release, 0 falhas e 0 skips (905 anteriores + 4 focais de `FarmMapTests`). Os testes carregam o `.tmj` pelo `TiledMapReader` real, leem `MapAssets.Definition`, validam os dois tilesets/GIDs, a camada única de terreno, água sólida, parcela 8×6, conectividade por células passáveis, lago único e a árvore `depthMode=feet` com âncora/bounds.
- **Conteúdo:** `./play --validate-content src/CCChaos.Game` (origem, Debug) e `./play --release --validate-content` (saída compilada Release) passaram com **0 erros e 0 avisos**. A fazenda não está registrada, então o validador global continua cobrindo apenas Pátio/Sala; a prova do Farm é o teste focal.
- **Smoke Debug:** `./play --frames 180` terminou com código 0, **223 updates / 180 frames** e recursos **0/0/0** após descarte. A primeira amostra registrou throttling (9491,71 ms entre frames); as seguintes estabilizaram perto de 59,8 FPS. O smoke usa o Pátio, **não a fazenda**.
- **Smoke Release:** `./play --release --frames 180` terminou com código 0, **186 updates / 180 frames**, recursos **0/0/0** e ~59,8 FPS.
- **Save explícito:** `./play -- --save-directory /tmp/ccchaos-manual --frames 60` terminou com código 0, **65 updates / 60 frames** e imprimiu `Slot de save: /tmp/ccchaos-manual/save.json`; o diretório não foi criado porque nenhum save foi gravado. O save isolado padrão `/tmp/ccchaos-play-1000` foi criado pelo lançador.
- **Lançador:** `chmod +x play`, `bash -n play`, `./play --help`, `./play --validate-content ...`, `./play --release --build -- --validate-content ...` e a rejeição estática `./play --personal --save-directory /tmp/x` (exit 2) passaram. `--personal` não foi executado.
- **Prévias:** dimensões conferidas (1280×1024, 1536×1344, 1664×2112, 896×896), todas RGBA; duas execuções do gerador produziram hashes idênticos para o `.tmj` e as quatro imagens.
- **Não executado:** a fazenda não foi aberta no runtime; não há screenshot, FPS, colisão de árvore/cerca ou exploração manual da fazenda. `--profile 1800` e `--scene-cycles` não foram repetidos porque o runtime/ciclo de vida não mudou e o lote não registra a área. Windows/Android, áudio e input físico não foram verificados.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Leitura Tiled, tilesets, GIDs, camadas e colisão por tile | Engine (`TiledMapReader`, `TileSet`, `TileMap`, `TileMapRenderer`) | KEEP | o subset existente atendeu dois atlas, camadas planas, `depthMode=feet` e `solid`; nenhuma lacuna genérica apareceu |
| Semântica de terreno e validação de mapa | Game (`TerrainSemantics`, `MapAssets`) | KEEP | o Farm reutiliza a mesma leitura e o mesmo `layerRole=terrain` do Pátio |
| Composição, tilesets locais e prévias | Game (`Data/Maps/Farm.tmj`, `scripts/art/generate_farm_map.py`, `docs/art/6b/`) | NEW conteúdo | autoria específica da fazenda, sem sistema novo |
| Lançador local | raiz (`play`) | NEW ferramenta | conveniência de execução com SDK fixado e save isolado; não é build system nem parser de jogo |
| Teste focal do mapa | `tests/CCChaos.Engine.Tests/FarmMapTests.cs` | NEW teste | prova o contrato do mapa sem registrá-lo como área |

A Engine **não foi alterada** neste lote. Não foi criado renderizador, asset manager, autotiler, segundo parser Tiled ou sistema de colisão paralelo.

### Limitações e próximo passo

- **Mapa tecnicamente preparado ≠ mapa jogável ≠ arte aprovada.** O Farm não está em `settings.json`, não tem spawn/portal/NPC/save/região de farming e não foi carregado no runtime. A arte continua a do 6A, provisória; os pátios de construção são reservas sem sprites finais.
- Cercas e árvores não colidem; a água colide apenas pelo `solid` do tile neste mapa. A colisão do tronco, portões, interações e eventuais construções ficam para o 6C, se autorizadas.
- A máscara ortogonal do 6A não cobre diagonais nem autotiling avançado; a cerca tem um único canto W+N. O lago foi suavizado removendo esporões de uma célula, sem inventar peças.
- O smoke prova o Pátio e o descarte; **não prova a fazenda**. A inspeção visual das prévias foi feita pelo agente, mas não houve aceite estético humano.
- Próximo passo permitido: **6C**, somente com autorização explícita — registrar a área, adicionar spawn/transição, validar links, carregar no runtime e então tratar colisão/farming da fazenda. **Não iniciar a Fase 18.**

## World & Art Fidelity — Lote 6A: primeira fatia visual de primavera — 21/11/2026

Este lote executou somente o **6A**: criar uma primeira fatia visual original de primavera, integrá-la de forma aditiva ao Pátio e documentar o suficiente para o futuro 6B. **6B, 6C e a Fase 18 não foram iniciados.** O trabalho do 6A permanece **não commitado**; `HEAD` observado é `51ba7a3` (Lotes 5A–5C), a última tag de fase continua `phase-17`, e nenhum commit, tag, push, reset ou clean foi criado. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e intocados.

### Arte produzida e procedência

- Rota adotada: **C — desenho local deliberado, pixel a pixel, determinístico**. Não houve geração por modelo de imagem, download de pacote, recorte, redução ou recoloração de material de Stardew Valley ou de mods. A fonte reproduzível é `scripts/art/generate_farm_art.py` (Pillow); os PNGs finais são a saída desse script.
- `src/CCChaos.Game/Content/Textures/FarmTerrain.png`: **128×128 RGBA**, grade 16×16, 8 colunas, IDs 0–58 usados (0–2 grama; 3–4 terra; 5 trilha central; 6–21 máscaras de trilha; 22–37 máscaras de terra; 38–53 máscaras de água; 54 água central B; 55 tufo; 56 flores brancas; 57 flores amarelas; 58 cascalho).
- `src/CCChaos.Game/Content/Textures/FarmProps.png`: **128×128 RGBA**, grade 16×16. Árvore 48×64 (3×4 tiles), arbusto/rocha/tronco 32×32 (2×2), cerca 16×16 (trilhos E-W/N-S e canto W+N), poste isolado e placa 16×32.
- `docs/art/6a/`: `scene_sample_1x.png` (192×144), `scene_sample_4x.png`, `farm_terrain_atlas_4x.png`, `farm_props_atlas_4x.png`, `fence_preview_4x.png` e `manifest.txt`. As prévias são derivadas dos **PNGs finais**, não de mockups separados. O jogador existente aparece na amostra apenas para escala.
- Correção de uma iteração após inspeção: o trecho reto da cerca passou a usar `fence_h` em todas as células (os trilhos encostam nas bordas; `fence_post` ficou documentado como poste isolado, sem conexão), e terra/trilha receberam menos detalhe e bisel mais suave. Nenhum ID ou retângulo do atlas mudou.
- Paleta: grama `#2E4228`–`#90AE6E`, terra `#3B2B1D`–`#B58D60`, trilha `#4A3D2B`–`#CEB88E`, água `#1B3D47`–`#8CC0B8`, folhagem `#203A24`–`#7DAA6A`, madeira `#332218`–`#B78E5B`, rocha `#303536`–`#888F8C`. Sombras usam alfa intencional (86/110); não há halo com RGB em pixel totalmente transparente.

### Integração aditiva no Pátio

- `Content/Content.mgcb` registra `Textures/FarmTerrain.png` e `Textures/FarmProps.png` com o mesmo `TextureImporter`/`TextureProcessor` das texturas existentes (sem mipmaps, `Color` premultiplicado). Os assets compilados são `Textures/FarmTerrain` e `Textures/FarmProps`.
- `Courtyard.tmj` ganhou os tilesets embutidos `FarmTerrain` (`firstgid=9`, 64 tiles) e `FarmProps` (`firstgid=73`, 64 tiles), cada um com `contentAsset`. Os tilesets, GIDs, `firstgid`, `tilecount`, `depthMode`, spawns, portais, NPC, placa, cama, colisão, farming, relógio e save existentes foram preservados.
- `FarmDetails` (`renderLayer=world`, plano) contém **9 overlays decorativos não colidíveis** em células livres: `(14,9)=64`, `(23,12)=66`, `(14,13)=65`, `(16,14)=66`, `(13,15)=67`, `(18,15)=64`, `(22,15)=64`, `(12,16)=67`, `(21,16)=65`. Nenhuma célula é sólida nem coincide com footprint de prop.
- `FarmTree` (`renderLayer=world`, `depthMode=feet`) contém a árvore 3×4 em `(20..22, 8..11)`, `FeetY=192`, bounds visuais `(320,128,48,64)`. A camada é uma unidade de profundidade, como `GardenHedge`; a árvore não cria colisão. O `Overhang` continua `foreground` e cobre parte da base da árvore, demonstrando a oclusão existente sem alterar o passe.
- O mesmo recorte 48×64 usado na amostra é o desenhado no mapa: as 12 células da árvore usam os GIDs 73–75, 81–83, 89–91 e 97–99; os overlays usam os IDs 55–58 do `FarmTerrain` (GIDs 64–67).

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Leitura de tilesets, `contentAsset`, GIDs e camadas | Engine (`TiledMapReader`, `TileMap`, `TileMapRenderer`) | KEEP | já atende múltiplos tilesets, camadas planas e `depthMode`; nenhuma lacuna genérica apareceu |
| Ordenação por pés e desenho de células | Engine (`DepthSort`, `TileMapRenderer.DrawTileCell`) | KEEP | a árvore reutiliza a composição existente do 5B |
| Novos atlas e recortes | Game (`Content/Textures`, `Content.mgcb`) | NEW conteúdo | arte específica do jogo, sem contrato de engine |
| Autoria dos tilesets e camadas | Game (`Courtyard.tmj`) | NEW conteúdo | composição do Pátio, sem sistema novo |
| Metadados/validação de terreno e props | Game (`MapAssets`, `ContentValidator`) | KEEP | os tilesets e overlays passam pela validação existente |

A Engine **não foi alterada** neste lote. O caminho já existente de `contentAsset`, tilesets embutidos, camadas `world`/`foreground`, `depthMode=feet` e culling foi suficiente; criar uma API de atlas, autotiling ou “asset manager” seria infraestrutura sem demanda concreta.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **905/905** em cada configuração, 0 falhas e 0 skips. O teste de estrutura do mapa foi estendido para provar os dois tilesets, a camada `FarmDetails`, os 9 overlays em células livres/sem prop, a camada `FarmTree` como unidade de profundidade e a preservação do `Overhang`.
- **Conteúdo:** `--validate-content src/CCChaos.Game` (Debug, origem) e `--validate-content` na saída compilada Release passaram com **0 erros e 0 avisos**. Os `.xnb` de `FarmTerrain` e `FarmProps` foram gerados em `Content/bin/DesktopGL/Content/Textures` e nas saídas Debug/Release.
- **Smoke:** `--frames 180 --save-directory /tmp/opencode/ccchaos-6a-v4-save` terminou com código 0, **225 updates / 180 frames** e recursos **0/0/0** após o descarte. O smoke prova carregamento das texturas, desenho do Pátio e encerramento sem exceção; **não prova aparência**.
- **Não executado:** `--profile 1800` (o lote só acrescenta conteúdo estático de mapa; não há trabalho novo por frame) e `--scene-cycles` (não houve mudança de ownership, ativação ou descarte de cena). Inspeção visual em jogo, áudio, input físico e Windows/Android não foram executados.
- **Inspeção de arte:** as prévias 1×/4× e os atlas foram abertos e examinados pelo agente. A leitura de materiais é reconhecível e a água forma um lago fechado; a amostra ainda é **provisória** (textura de grama estilizada, copa compacta, contornos fortes e base do Pátio ainda diagnóstica). Não houve aprovação estética humana.

### Limitações e próximo passo

- **Arte provisória / aprovação estética pendente.** O 6A técnico está completo, mas o conjunto não deve ser tratado como arte final nem como equivalente à linguagem visual de Stardew Valley. A escala, a silhueta da árvore, a repetição da grama e a integração com o piso legado do Pátio precisam de avaliação do proprietário.
- As máscaras de transição usam apenas os quatro vizinhos ortogonais; combinações de canto com apenas um vizinho diagonal não são cobertas. A cerca tem um único canto (W+N); não há variantes espelhadas, autotiling, portão ou colisão. `fence_post` é decorativo e não conecta trilhos.
- A água é apenas desenho: não altera passabilidade, farming, save ou regras. A árvore nova não tem colisão nem interação; `FarmDetails` é decoração. O piso geral do Pátio continua sendo a arte de diagnóstico existente, portanto a cena integrada não é uma fazenda completa.
- Próximo passo permitido: avaliação visual do proprietário sobre `docs/art/6a/` e o Pátio. O 6B só deve começar com autorização explícita; não iniciar a Fase 18.

## Fidelidade 5.0 — Lote 5C: escala independente da interface — 19/11/2026

Este lote executou somente o 5C: adicionar escala independente da interface, de **75% a 150% em passos de 5%**, com controle no menu existente, preservando a resolução interna **480×270**, o zoom do mundo do 5A e a oclusão autorada do 5B. O trabalho permanece **não commitado**; `HEAD` é `5d931bd` (Lotes 1–4), a última tag aceita continua `phase-17`, e nenhum commit, tag ou push foi criado. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e intocados. A Fase 18 não foi iniciada.

### Configuração e contrato

- `Data/settings.json` ganhou `uiScalePercent`, inteiro de **75 a 150 em passos de 5**, com ausência equivalendo a **100**. Tipo errado, `null`, overflow, valor fora da faixa ou fora do passo falham com `JsonException`; não há normalização silenciosa. O campo é independente de `worldZoomPercent`, que continua em 75–200 e altera somente a câmera/mundo.
- A escala é aplicada na inicialização a partir da configuração. O controle do menu altera apenas a sessão: `settings.json` e `save.json` não são reescritos, e reiniciar restaura o valor autorado. Não foi criada tela de opções, persistência nova ou atalho global.
- O render target interno continua **480×270**. O mundo segue `world → Camera2D.Zoom → interno`; a UI segue `lógica → uiScale → interno`; o ponteiro faz `janela → interno (apresentação) → lógico (UI)`. Nenhum caminho de UI altera câmera, culling, targeting, farming, calendário, NPCs ou composição final.
- Tamanhos lógicos: **640×360** em 75%, **480×270** em 100%, **384×216** em 125% e **320×180** em 150%. A divisão usa `Floor` e mantém todas as coordenadas lógicas dentro do render target; bordas de retângulo continuam half-open.

### Engine e Game

- A Engine ganhou `UiScaleTransform` (`Scale`, `FromPercent`, `GetLogicalSize`, `ToInternal`, `ToLogical` e `TryWindowToLogical`). A conversão de janela reutiliza `PresentationLayout.TryWindowToInternal` e só então divide pela escala da UI; letterbox e coordenadas inválidas continuam rejeitados antes da escala. `SpriteRenderer.BeginUi(float scale)` abre o passe de UI com a transformação, sem segundo renderer, câmera ou target.
- `DemoUiState` valida o percentual, mantém a transformação, o tamanho lógico, o texto `NN%` e a geometria do HUD/menu. `DemoHudLayout` recebe o tamanho lógico; `DemoGame` re-quebra as instruções para a largura lógica e reconstrói HUD, diálogo e catálogo fora do draw. `DemoDialogue` pagina no espaço lógico; `DemoTooltipView` usa `LogicalBounds`; `DemoUiPointer` usa a mesma inversa do desenho.
- Em 150%, a hotbar mantém os 12 slots, o menu mantém a grade 4×3, o tooltip abre acima da barra, o diálogo/calendário/F12/prompt de sono cabem na viewport e a barra de dicas trunca com `...`. O truncamento é cacheado por texto/largura e não mede a fonte a cada frame. O áudio do cabeçalho pode ser omitido e os diagnósticos compactados para preservar a hotbar.
- O menu existente ganhou o rodapé **“Escala da interface”** com `−`, valor e `+`. Cada clique ajusta **5 pontos**; os botões ficam desabilitados em 75/150, sem wrap, repetição por botão mantido ou dupla ativação. O clique é consumido uma única vez, a nova geometria só vale no update seguinte e ponteiro/hover são limpos. O controle exige menu aberto e não atua durante diálogo ou prompt de sono. Não há novo atalho global; `F2` continua alternando somente `integer`/`fit`.
- Em 100%, a geometria histórica do HUD é preservada; a partir de 125%, o menu compacta slot/gap/padding para continuar acima da hotbar. A hotbar, o menu e os controles usam a mesma geometria lógica para desenho e hit testing.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Transformação lógica/interna e inversa do ponteiro | Engine (`UiScaleTransform`) | NEW | matemática genérica de UI, sem conhecimento de menu ou HUD |
| Passe de UI escalado | Engine (`SpriteRenderer.BeginUi`) | EXTEND | reutiliza o batch e o render target existentes |
| Apresentação e letterbox | Engine (`PresentationLayout`) | KEEP | continua sendo a única conversão janela → interno |
| Validação/default de `uiScalePercent` | Game (`DemoConfiguration`, `DemoUiScale`) | NEW | política de configuração do jogo |
| Geometria lógica, reflow e hit testing | Game (`DemoUiState`, `DemoHudLayout`) | EXTEND | HUD, menu, tooltip e modal pertencem ao jogo |
| Rodapé de escala e consumo do clique | Game (`DemoMenuView`, `DemoGame`) | EXTEND | reutiliza o menu modal e o gate de input existentes |
| Câmera, zoom do mundo, culling, save | existentes | KEEP | nenhum contrato novo necessário |

A Engine não referencia o Game. Não foram criados segundo renderer, segunda câmera, segundo `UiManager`, render target adicional ou schema de save.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **905/905** em cada configuração, 0 falhas e 0 skips. A baseline do 5B era 780; o 5C acrescentou 125 casos: as 16 escalas válidas, configuração inválida/tipo/overflow, independência de `worldZoomPercent`, 803×487 em `integer`/`fit`, round-trip e bordas half-open, layout/click em 75–150, menu compacto, limites do controle, clique consumido uma vez, truncamento de dica e preservação de câmera/mundo.
- **Conteúdo:** `--validate-content src/CCChaos.Game` passou com **0 erros e 0 avisos**.
- **Smoke 100%:** `--frames 180 --save-directory /tmp/opencode/ccchaos-5c-debug-100` terminou com código 0, **188 updates / 180 frames** e recursos **0/0/0** após o descarte.
- **Smoke 150%:** execução isolada de uma cópia da saída Debug com `uiScalePercent = 150` terminou com código 0, **188 updates / 180 frames** e recursos **0/0/0**. O smoke prova inicialização, reflow e encerramento sem exceção; não prova a aparência.
- **Perfil:** `--profile 1800` em Release, com save isolado, completou **1.800 frames / 1.826 updates** nos quatro cenários (`dialogue` 182/180, `walking` 324/322, `collision` 82/81, `camera` 81/81), **0 bytes de alocação no draw** em todos e **344 bytes** no update de `walking`; recursos **0/0/0** após o descarte. O resultado não é benchmark universal.
- **Reexecução final da retomada (19/11/2026):** builds Debug/Release 0 warnings/0 erros; **905/905** testes em ambas as configurações; `--validate-content` na origem e na saída compilada com **0 erros/0 avisos**; smokes 100% e 150% com **187 updates / 180 frames** e **0/0/0**; perfil 1.800 frames com **1.825 updates** (`dialogue` 182/179, `walking` 324/322, `collision` 82/82, `camera` 81/81), 0 bytes no draw e 344 bytes no update de `walking`. As diferenças de ±1 em updates/draws são variação de execução, não regressão.
- **Não executado:** `--scene-cycles` (o lote não altera ativação/descarte de cenas nem criação de recursos), inspeção visual manual, áudio, input físico e Windows/Android.

### Limitações e próximo passo

- A aparência em 75/125/150%, a legibilidade dos textos re-quebrados, o menu compacto, o clique nos botões `−`/`+`, F2/resize e a troca de área dependem de aceite manual. Checklist: hotbar e menu sem sobreposição em 150%; tooltip e diálogo dentro da viewport; `−`/`+` ajustando 5 pontos e parando nos limites; clique não atravessando para o mundo; zoom do mundo e escala da UI independentes.
- A escala é **somente de sessão** quando alterada pelo menu. O valor autorado em `settings.json` é lido na inicialização; não há gravação automática, tela de opções ou atalho dedicado.
- Próximo passo permitido: aguardar aceite do Lote 5C. Não iniciar a Fase 18 sem autorização.

## Fidelidade 5.0 — Lote 5B: profundidade autorada e oclusão condicional — 19/11/2026

Este lote executou somente o 5B: fazer uma camada autorada do mapa participar da oclusão condicional por posição, preservando o primeiro plano permanente, a ordenação da Fase 10 e o zoom do 5A. O trabalho permanece **não commitado**; `HEAD` é `5d931bd` (Lotes 1–4), a última tag aceita continua `phase-17`, e nenhum commit, tag ou push foi criado. O 5A não commitado foi preservado; `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e intocados. 5C e a Fase 18 não foram iniciados.

### Lacuna e correção

- A árvore runtime já alternava profundidade e o `Foreground` já era fixo, mas nenhum elemento **autorado no mapa** participava da lista ordenável. O Pátio ganhou a camada original `GardenHedge` (6 células de `treeCanopyOverlay`, 3×2, em `(16..18, 10..11)`), marcada com `depthMode: "feet"` e `renderLayer: "world"`.
- A camada é uma única unidade visual: âncora `FeetY = 192` (base da linha mais baixa), `Id = "depth:GardenHedge"` e bounds visuais `(256, 160, 48, 32)`. Jogador/NPC usam o `FeetY` existente; quem está ao norte/atrás é desenhado antes e fica coberto, quem está ao sul/à frente é desenhado depois e cobre a camada.
- `TileMapRenderer.DrawLayer` pula camadas `IsDepthSorted`, portanto a camada não é desenhada duas vezes. `DrawTileCell` desenha cada célula no passe `World` já aberto, na posição decidida pelo jogo. A ordem interna é row-major e o grupo nunca é intercalado com um ator.
- O `Foreground` existente (`Overhang`) permanece fixo e fora da lista dinâmica: continua sendo desenhado após o mundo, independentemente do Y do ator. Nenhuma colisão, footprint, água, farming, portal, spawn, agenda de NPC, targeting ou save foi alterado; `DemoSaveData` não ganhou campos.
- O culling do elemento usa os bounds visuais completos, não apenas a linha de apoio: a copa pode continuar visível com a base fora da viewport. Células fora da área visual não são enviadas ao batch. A câmera, o zoom e o culling genérico de tiles continuam os do 5A.
- `DemoScene` separa uma faixa estática (`_staticDrawOrder`: jogador, props autorados, objetos persistidos e elementos de profundidade) da faixa de trabalho (`_drawOrder`), copiada a cada frame e completada somente com NPCs ativos. Inserção/remoção de objeto reconstrói a faixa estática; transição, F9 e roster não deixam itens obsoletos. O array é reutilizado, sem LINQ ou buffer por frame.
- Convenção opcional: `depthMode` aceita `flat` (padrão) ou `feet`; `feet` exige `renderLayer=world`, não pode ser a camada de terreno, precisa ter nome único e ao menos uma célula. Runtime (`MapAssets.Definition.Read`) e `--validate-content` usam a mesma leitura; mapas sem o metadado continuam válidos.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Leitura de `depthMode` e flag `IsDepthSorted` | Engine (`TiledMapReader`, `TileLayer`) | EXTEND | metadado genérico de camada, sem semântica de gameplay |
| Exclusão do passe plano e desenho por célula | Engine (`TileMapRenderer`) | EXTEND | evita duplicação e permite ao chamador ordenar a composição |
| Culling visual em espaço de mundo | Engine (`Camera2D.GetVisibleWorldBounds`) | KEEP | já entregue no 5A e suficiente para elementos altos |
| Chave e comparação de profundidade | Engine (`DepthSortKey`, `DepthSort`) | KEEP | `FeetY`/`Id`/`PartIndex`/`Sequence` já atendem |
| Convenção, âncora, bounds e validação da camada | Game (`MapAssets`) | NEW | autoria e regra de apresentação pertencem ao jogo |
| Composição do buffer e culling do elemento | Game (`DemoScene`) | EXTEND | reutiliza `DrawItem` e a ordenação existentes |
| Camada original `GardenHedge` | Game (`Courtyard.tmj`) | NEW conteúdo | composição com tiles originais, sem colisão ou gameplay novo |
| Câmera/zoom, save, farming, roster | existentes | KEEP | nenhum contrato novo necessário |

A Engine não referencia o Game. Não foram criados segundo renderer, segundo sort, `DepthManager`, render target ou schema de save.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **780/780** em cada configuração, 0 falhas e 0 skips. A baseline do 5A era 763; o 5B acrescentou 17 casos: leitura da camada como unidade, âncora/bounds/células, culling visual, ordenação antes/depois do ator em 100/125/200%, empate determinístico, ausência de metadado, rejeição de terreno/`renderLayer` inválido, `depthMode` inválido e viewport em espaço de mundo.
- **Conteúdo:** `--validate-content src/CCChaos.Game` (Debug) e `--validate-content` na saída compilada Release passaram com **0 erros e 0 avisos**.
- **Smoke:** `--frames 180 --save-directory /tmp/opencode/ccchaos-5b-debug-smoke` terminou com código 0, **221 updates / 180 frames** e recursos **0/0/0** após o descarte. O primeiro intervalo registrou 9,4 s por recuperação de atraso na inicialização; os intervalos finais ficaram em ~59,5 FPS. Não é benchmark de frame time.
- **Perfil:** a primeira execução de `--profile 1800` (Release, save isolado) abortou no roteiro por não atingir diálogo/câmera livre sob throttling (FPS 6,9–21,9), reproduzindo a fragilidade já registrada no 5A. A repetição isolada completou **1.800 frames / 1.817 updates** com os quatro cenários (dialogue 182/181, walking 324/322, collision 82/81, camera 81/80), **0 bytes de alocação no draw**, 344 bytes no update de `walking` e recursos **0/0/0**. O resultado não é benchmark universal.
- **Não executado:** `--scene-cycles` (o lote não altera ativação/descarte de cenas nem criação de recursos), inspeção visual manual, áudio, input físico e Windows/Android.

### Limitações e próximo passo

- A aparência da cobertura, a leitura da âncora em 100/125/200%, F2/F4, a troca Pátio/Room e `P`/`Delete` dependem de aceite manual. Checklist: jogador/NPC atrás e à frente da `GardenHedge`; `Overhang` cobrindo mesmo ao sul; árvore da Fase 10; zoom 100/125/200; troca de área; inserção/remoção de objeto sem item fantasma.
- O `depthMode=feet` é uma convenção de renderização; não cria colisão, terreno cultivável, portal ou interação. Camadas ocultas ou com opacidade zero não entram na lista. Não há animação, máscara por pixel, oclusão por silhueta nem suporte a GID flipado.
- Próximo passo permitido: aguardar aceite do Lote 5B. Não iniciar 5C nem a Fase 18 sem autorização.

## Fidelidade 5.0 — Lote 5A: zoom do mundo, câmera e precisão do ponteiro — 19/11/2026

Este lote executou somente a etapa 5A autorizada: adicionar zoom real do mundo, independente da UI, sobre a câmera e o pipeline existentes. O trabalho está **não commitado**; `HEAD` é `5d931bd` (Lotes 1–4), a última tag aceita continua `phase-17`, e nenhum commit, tag ou push foi criado. `AGENTS.md` e `docs/.obsidian/` permanecem não rastreados e intocados. 5B, 5C e a Fase 18 não foram iniciados.

### Configuração e runtime

- `Data/settings.json` ganhou `worldZoomPercent`, inteiro de **75 a 200 em passos de 5**, com ausência equivalendo a **100**. Presença inválida (fora da faixa, fora do passo, tipo errado ou overflow) falha com `JsonException`; não há normalização silenciosa nem arquivo/tela/persistência de save novos.
- `DemoConfiguration.WorldZoomPercent` é aplicado no construtor de cada `DemoScene` como `Camera.Zoom = percent / 100f`. Cada transição de área, sono/despertar e F9 cria uma cena nova e, portanto, uma câmera nova com o zoom configurado, sem herdar centro/limites da área anterior. A API `Camera2D.Zoom` é pública e alterável em runtime para o futuro 5C, sem atalho de teclado neste lote.
- O zoom não altera `WorldState`, farming, calendário, roster de NPCs nem o schema/versão do save. Nenhum recurso de renderização é recriado por variação de zoom.

### Câmera, enquadramento e desenho

- `Camera2D` agora expõe `Zoom` (finito e positivo; 1 = 100%), `GetVisibleWorldSize` (`InternalSize / Zoom`) e `ClampToWorld`. A matriz do passe de mundo é `Translation(-DrawPosition) * Scale(Zoom)`; `WorldToInternal` e `InternalToWorld` usam exatamente a mesma transformação e o mesmo `DrawPosition` arredondado.
- `ClampToWorld` impede a exposição das bordas em mapas maiores que a área visível, centraliza mapas menores com deslocamento negativo estável e trata o caso de dimensões exatamente iguais sem intervalo invertido, `NaN` ou infinito. O clamp é aplicado tanto no seguimento do jogador quanto na câmera livre (F4).
- `TileMap.GetVisibleTileBounds` ganhou sobrecarga em pixels do mundo, usada por `TileMapRenderer` com `Camera.GetVisibleWorldSize`; o culling acompanha o zoom sem duplicar fórmulas no Game.
- `SpriteRenderer` publica `Layout` no draw e expõe `IsLayoutCurrent`. Em resize/F2, `DemoGame` e `DemoScene` bloqueiam hover e ações de ponteiro enquanto o layout desenhado diverge do atual, de modo que um clique nunca usa uma transformação diferente da imagem do frame. `TryWindowToInternal` continua rejeitando letterbox e coordenadas inválidas; o targeting usa `Camera.InternalToWorld` e o alcance continua em coordenadas de mundo.
- O passe de UI não recebe câmera: HUD, hotbar, menu, diálogo, tooltips e prompt de sono continuam em 480×270 e não são afetados pelo zoom.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Zoom, área visível e clamp da câmera | Engine (`Camera2D`) | EXTEND | transformação genérica compartilhada por desenho, culling e targeting |
| Culling de tiles em espaço de mundo | Engine (`TileMap`, `TileMapRenderer`) | EXTEND | a API só aceitava viewport interna fixa; não havia mecanismo equivalente |
| Snapshot de layout para input | Engine (`SpriteRenderer.IsLayoutCurrent`) | EXTEND | evita corrida entre layout desenhado e ponteiro sem novo renderizador |
| Aplicação do percentual e intervalo de câmera | Game (`DemoConfiguration`, `DemoScene`) | EXTEND | política de configuração e enquadramento é do jogo |
| Gate de ponteiro durante resize/F2 | Game (`DemoGame`, `DemoScene`) | NEW | usa o snapshot da Engine; não cria serviço de câmera |
| Render target, passes e UI | Engine existente | KEEP | nenhum pipeline paralelo ou UI Scale foi introduzido |

A Engine não referencia o Game. Não foram criados `ZoomManager`, `CameraService`, segundo relógio, segundo renderizador ou menu de opções.

### Verificação executada

- **Builds:** Debug e Release com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **763/763** em cada configuração. A baseline era 705; o lote acrescentou 58 casos: validação/default do `worldZoomPercent`, projeção e inversa em 75/100/125/200%, `integer`/`fit`, janela 803×487, culling em espaço de mundo, limites para mapa maior/menor/igual, alvos por mouse com zoom, letterbox/alcance e rejeição de zoom inválido.
- **Conteúdo:** `--validate-content src/CCChaos.Game` (Debug) e `--validate-content` sobre a saída compilada Release passaram com **0 erros e 0 avisos**.
- **Smoke 100%:** `--frames 180 --save-directory /tmp/opencode/ccchaos-5a-debug-100` terminou com código 0, **180 frames** e recursos **0/0/0** após o descarte. O log registrou 5.351 updates e FPS 1,0 por recuperação de atraso/throttling na inicialização; não é benchmark de frame time.
- **Smoke 200%:** execução isolada de uma cópia da saída Debug com `worldZoomPercent = 200` terminou com código 0, **186 updates / 180 frames**, câmera em **120,100** contra **0,0** na execução a 100%, recursos **0/0/0** e FPS ~59,8 no intervalo final. A diferença de câmera é compatível com a área visível menor (240×135), mas o smoke não prova a aparência.
- **Perfil:** a primeira tentativa de `--profile 1800` abortou no roteiro (`walking`); uma cópia limpa do HEAD reproduziu falha do mesmo roteiro em outro cenário, indicando fragilidade de foco/roteiro preexistente. Uma segunda tentativa isolada completou **1.800 frames** com os quatro cenários, ~59 FPS, atualizações/draws sem alocação medida exceto 344 bytes no update de `walking`. O resultado não é benchmark universal.
- **Não executado:** `--scene-cycles` (o lote não cria/descarta cenas nem recursos por zoom), inspeção visual manual de 75/125/200% e teste físico de mouse/teclado/áudio. Windows e Android não foram testados.

### Limitações e próximo passo

- A seleção do mesmo alvo visível em zooms fracionários está coberta por testes puros de projeção/inversa; a confirmação visual e a sensação de movimento com zoom fracionário dependem de aceite manual. Não há promessa de pixel-perfect em 5% steps.
- `F2` continua apenas alternando `integer`/`fit`; `F4` continua a câmera livre; roda, `+`/`-`, F6–F8 e o gameplay dos Lotes 1–4 não foram remapeados.
- Próximo passo permitido: aguardar aceite do Lote 5A. Não iniciar 5B (camadas/oclusão), 5C (escala de UI) nem Fase 18 sem autorização.

## Fidelidade 5.0 — Lote 4: agenda de NPCs, presença lógica e travessia entre áreas — 19/11/2026

Este lote executou a quarta etapa autorizada do **Programa de Fidelidade 5.0**: dar aos NPCs uma agenda diária orientada a dados, manter uma única fonte lógica de presença independente da cena ativa e permitir travessia válida entre Pátio e Sala de teste usando a navegação e os portais existentes. O trabalho continua **não commitado**; `HEAD` permanece `534b420`, a última tag aceita continua `phase-17`, e nenhum commit, tag ou push foi criado. Os Lotes 1–3 foram preservados. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e fora do escopo.

A referência funcional foi a agenda de Stardew Valley: horário como **partida**, variantes por estação/dia, fallback documentado e presença contínua do NPC enquanto a cena não está carregada. A demo implementou essas regras sobre os próprios contratos e não copiou código, dados, sprites, mapas, diálogos ou áudio do jogo original.

### Agenda autorada e seleção

- `Data/schedules.json` é copiado para a saída pelo item `Data/**` já existente. O documento exige um `default` não vazio por NPC e aceita variantes exatas de estação/dia.
- `courtyard.greeter` tem sete compromissos no default, cobrindo permanência, deslocamento dentro do Pátio, viagem para a Sala de teste, permanência/deslocamento na Sala e retorno ao Pátio. `room.greeter` também possui agenda própria; não foi criado um NPC novo nem um segundo ator para representar a mesma pessoa.
- A variante real é **Primavera, dia 5**, com sete entradas para `courtyard.greeter`, incluindo uma estadia inicial no jardim, deslocamento no Pátio, viagem à Sala, permanência e retorno ao jardim. Nos outros dias o `default` é usado sem erro.
- `NpcScheduleCatalog` valida a forma: horário `HH:MM`, primeira entrada exatamente 06:00, horários estritamente crescentes, blocos de dez minutos e janela de 06:00 a 26:00; `commitment` aceita `stay`, `visit` ou `travel`; `facing` é obrigatório e aceita `up`, `down`, `left` ou `right`. Horário é **partida**, não chegada.
- A seleção ignora o ano e usa a chave exata `estação:dia`; uma variante ausente cai no `default`. Default ausente/vazio, variante duplicada, estação inválida, dia fora de 1–28 ou entrada malformada são erros de conteúdo. Referências de área, alvo e rota são validadas separadamente contra os mapas.

### Roster lógico e projeção de cena

- `NpcRoster` é a fonte lógica única, pertencente ao processo/`DemoGame`. Ele constrói um `DemoNpc` por definição autorada, com runner de agenda próprio quando existe definição em `schedules.json`, e sobrevive à troca de cena. NPC sem agenda continua no roster e preserva a patrulha legada.
- `NpcScheduleRunner` mantém o dia selecionado, a última entrada aplicada e o contador de partidas. `Initialize` posiciona o cursor no instante restaurado sem repetir o passado; `Restart` reinicia no começo de um novo dia; `Advance` devolve **todas** as partidas atravessadas desde a chamada anterior. O runner conclui o dia sem perder entradas quando um update grande cruza vários horários.
- `NpcRoster.Advance` aplica cada entrada devida em ordem. O último compromisso define o estado físico final; caminhos intermediários não são mantidos como estado obsoleto.
- `DemoScene` recebe o roster, mantém um array fixo de atores e projeta somente os que estão na área corrente. `SyncNpcActivation` adiciona/remove a mesma `Entity` do ator na `EntityCollection` e ajusta os contadores de recursos; não há cópia de NPC por cena. `EntityCount` reflete entidades ativas, e `scene-cycles`/perfil continuam comparando o contador dinâmico.
- O ator fora da área não é atualizado fisicamente na cena, mas continua tendo sua agenda avançada. Ao voltar à área ativa, é o mesmo objeto lógico que reaparece, na posição reconciliada.

### Travessia, navegação e presença fora da tela

- `NpcTravelPlanner` resolve somente uma viagem **direta** entre áreas autoradas: procura um portal de saída cujo `targetMap` coincide, valida uma célula livre do portal por BFS a partir do tile atual e exige que o `targetSpawn` exista no mapa de destino. Não foi criado A*, navmesh, mapa de navegação paralelo ou rota multi-hop.
- `DemoNpc` usa o `NpcPatrolNavigator` existente. Foram acrescentados `GoTo`, `ClearDestination`, `Rebind`, `HoldAt`, `HasArrived` e `DirectDestination`, sem um segundo navegador. Um ator ativo caminha até o portal pela BFS; ao chegar, troca a área lógica, entra no **spawn de destino** e mantém o tile da agenda como destino pendente. A próxima sincronização o desativa na origem; quando a cena de destino é projetada, o mesmo ator continua do spawn até o alvo por BFS.
- Um ator inativo que precisa mudar de área é reconciliado por teleporte/hold no estado lógico, porque não há simulação visual fora da cena. Se o destino já é a área ativa, ele entra pelo spawn do portal e continua por BFS até o tile da agenda; se não é, permanece no destino lógico até a projeção.
- `Deactivate` conclui uma viagem pendente no spawn de destino em vez de deixar o ator reaparecer no portal de origem. `HoldAt` fixa a presença sem inventar uma patrulha; `ResetForNewDay` restaura a primeira presença da agenda. Para NPCs sem agenda, o reset mantém a patrulha autorada em vez de fixá-los em `HoldAt`.
- A orientação (`facing`) é aplicada quando o ator alcança o destino final, inclusive após a continuação a partir do spawn; chegadas por teleporte/hold também aplicam a direção autorada. A caminhada não aplica a direção da agenda antes da chegada.
- O NPC ativo continua sujeito ao comportamento existente: ele para perto do jogador/resposta, usa a mesma colisão dinâmica e invalida a rota após `P`/`Delete`. Não há colisão entre NPCs, avoidance ou prioridade de passagem.

### Save, restauração e sono

- O envelope `JsonSaveStore` permanece na versão **1** e `DemoSaveData.CalendarVersion` permanece **1**. Não houve bump nem migração de save.
- `Npcs` passa a representar o roster lógico completo. `DemoNpc.State` ganhou `AreaId` opcional, serializado somente quando difere da área ativa; com valor nulo o JSON mantém exatamente `entity` + `interactionCount`, preservando o formato anterior.
- A validação aceita saves legados que contenham somente os NPCs da área ativa; os atores ausentes são restaurados na posição autorada. Ela exige os NPCs da área ativa, rejeita ID duplicado/desconhecido, área inexistente e posição obstruída. Áreas inativas podem estar ausentes do array.
- A restauração aplica a posição e a área salvas (inclusive quando o ator está fora da área ativa) e inicializa o cursor da agenda **sem** disparar partidas passadas. A posição salva continua autoritativa até a próxima partida. Se o save foi gravado no meio de uma travessia, o compromisso corrente reconcilia a área lógica; caso contrário, a área salva é preservada. NPCs sem agenda mantêm a patrulha legada ao voltar à cena.
- O fluxo de sono/colapso do Lote 2 continua único e atômico: cria um `NpcRoster` candidato no instante do despertar, reinicia a agenda no começo do dia, captura o estado, valida o `DemoSaveData` inteiro, grava e só então publica relógio, farming, roster e cena. Falha de gravação preserva o estado vivo e o último save íntegro.
- O cursor da agenda, a rota, o temporizador de resposta e a área transitória de uma viagem não são serializados; são reconstruídos deterministicamente. O contador `InteractionCount` e a semântica de `EntityState` foram preservados.

### Validação compartilhada

- `NpcScheduleCatalog.ReadDocument` e `NpcScheduleValidator.Validate` são usados tanto por `DemoGame.LoadContent` quanto por `ContentValidator`/`--validate-content`. O runtime lança o primeiro erro formatado; a CLI acumula diagnósticos com caminho, nome, mensagem e requisito.
- O validador exige que todo `npcId` de agenda exista em um único mapa, mas **não** exige que todo NPC autorado tenha agenda; sem definição, o ator conserva a patrulha legada. Ele confere alvo dentro do mapa, não sólido, fora de prop autorado, portal, spawn, ponto de sono, farmland e área protegida de outro NPC, além do `facing` obrigatório.
- A primeira entrada deve ser `stay` na área autorada e alcançável por BFS a partir da posição do NPC. Mudanças na mesma área exigem rota BFS; mudanças entre áreas exigem `travel`, portal direto e rota BFS tanto até o portal quanto do spawn de chegada até o alvo.
- Erros de topologia de mapas são relatados primeiro e interrompem a validação de rotas, evitando uma cascata de diagnósticos derivados. `Data/schedules.json` ausente é erro de conteúdo.
- A agenda autorada atual passa com **0 erros e 0 avisos**; testes negativos cobrem horário fora da grade, `facing` ausente ou inválido, alvo em portal, área inexistente, arquivo ausente e referências inválidas.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Catálogo, variantes e parser de agenda | Game (`Gameplay/Npc/NpcScheduleCatalog`) | NEW | formato e seleção são política de gameplay |
| Cursor e entrega de partidas | Game (`Gameplay/Npc/NpcScheduleRunner`) | NEW | semântica de partida, salto e fallback é do jogo |
| Roster lógico e restore | Game (`Gameplay/Npc/NpcRoster`) | NEW | presença/ownership do processo, não da cena |
| Ator, viagem e hold | Game (`Gameplay/Npc/DemoNpc`) | EXTEND | reutiliza `NpcPatrolNavigator` e colisão existentes |
| Resolução de portal | Game (`Gameplay/Npc/NpcTravelPlanner`) | NEW | usa `GridPathfinder` da Engine; não cria navegação paralela |
| Validação de referências | Game (`Gameplay/Npc/NpcScheduleValidator`) | NEW | compartilhada por runtime e conteúdo |
| BFS e seguimento | Engine (`GridPathfinder`, `GridPathFollower`) | KEEP | capacidade genérica já suficiente |
| Colisão, entidades, cena e clock | Engine existente | KEEP | nenhum contrato novo necessário |
| Projeção/ativação por área | Game (`Gameplay/DemoScene`) | EXTEND | roster é a autoridade; cena apenas apresenta |
| Save e validação de roster | Game (`Persistence/DemoSaveData`) | EXTEND | extensão aditiva mínima e compatibilidade legada |

A Engine **não** recebeu agenda, NPC, área lógica ou portal. A responsabilidade é específica do jogo; `GridPathfinder` já oferecia a busca necessária. Nenhum arquivo foi movido neste lote.

### Verificação executada

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e o equivalente Release concluíram com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **705 testes aprovados, 0 falhas e 0 skips** em cada configuração. A baseline era 684; o lote acrescentou 21 casos de agenda, variante/fallback, blocos de 10 minutos, salto grande, `facing`, NPC sem agenda, travessia/continuação por spawn, roster, presença fora da cena, serialização/restauração de `AreaId`, save legado e validação de conteúdo.
- **Conteúdo:** `--validate-content src/CCChaos.Game` em Debug e `--validate-content` na saída compilada Release passaram com **0 erros e 0 avisos**.
- **Smoke Debug:** `--frames 180 --save-directory /tmp/opencode/ccchaos-lote4-debug-final2` terminou com código 0, **190 updates / 180 frames** e recursos **0/0/0** após o descarte. Uma execução anterior na mesma sessão registrou 2306/180 updates por recuperação de atraso na inicialização; o smoke não é benchmark de frame time.
- **Smoke Release:** `--frames 180 --save-directory /tmp/opencode/ccchaos-lote4-release-final` terminou com código 0, **187 updates / 180 frames** e recursos **0/0/0** após o descarte.
- **Ciclos:** `--scene-cycles 1000 --save-directory /tmp/opencode/ccchaos-lote4-cycles-final` concluiu **1.000/1.000 transições**, **1.065 updates / 953 frames**, recursos **0/0/0** após o descarte; os logs servem como prova de transição/recursos, não como benchmark isolado.
- **Perfil:** não foi reexecutado neste lote. Não há alegação nova de frame time ou de zero alocação no update; a evidência de perfil do Lote 3 permanece histórica e não é reapresentada como medição do Lote 4.
- **Limitações:** a caminhada/travessia visual, o áudio, a confirmação física de sono, F5/F9 interativos, Windows e Android não foram executados pelo agente. Os testes e o smoke provam contratos e ciclo de vida, não a aparência final.

### Diferenças restantes e limites

- A agenda cobre os dois NPCs atuais, com `facing` por compromisso, e é recorrente por estação/dia; o ano é ignorado. NPCs sem definição continuam na patrulha legada. Não há clima, festivais, aniversários, relações, condições sociais, cutscenes ou comandos de agenda.
- A travessia é **direta** por um portal autorado; não há roteamento multi-hop entre áreas nem horários de trânsito compartilhados. Os mapas atuais possuem apenas Pátio e Sala de teste.
- O NPC ativo conclui a mudança lógica de área ao alcançar o portal e entra pelo spawn de destino; a caminhada final até o tile da agenda ocorre quando a cena de destino é projetada. Não foi criada animação de entrada/saída, fila de portal ou colisão entre NPCs.
- `stay` e `visit` são intenções de autoria; o deslocamento físico usa a mesma BFS quando o tile muda. A agenda não bloqueia o jogador nem reserva o alvo depois da chegada.
- A posição salva é autoritativa até a próxima partida; se o jogador salvar durante uma caminhada, a rota não é retomada, apenas o compromisso corrente é reconciliado.
- A inspeção visual da agenda em execução, o áudio, F5/F9, Windows e Android permanecem pendentes de verificação manual.

### Próximo passo permitido

Aguardar autorização explícita do proprietário para o próximo lote. Não iniciar o Lote 5 nem a Fase 18, não criar tag, não commitar e não fazer push. As diferenças acima ficam registradas como limites, não como autorização para corrigi-las nesta sessão.

## Fidelidade 5.0 — Lote 3: terreno autorado, ocupação e interação de mapa — 18/11/2026

Este lote executou a terceira etapa autorizada do **Programa de Fidelidade 5.0**: aproximar mapas, localizações, terreno cultivável e interações contextuais do comportamento funcional de Stardew Valley, sem reimplementar os Lotes 1/2, sem criar uma segunda infraestrutura no Game e sem alterar o schema de save. O trabalho continua **não commitado**; `HEAD` permanece `534b420`, a última tag aceita continua `phase-17`, e nenhum commit, tag ou push foi criado. Os Lotes 1 e 2 foram preservados. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e fora do escopo.

### Fatos de referência consultados

- A página [Modding:Maps](https://stardewvalleywiki.com/Modding:Maps) foi usada para distinguir `Passable T` em `Back`/`Buildings` da propriedade `Diggable T`, que documenta a atuação da enxada e o plantio. A demo não copiou o formato de mapas do jogo original; usou o subset Tiled já existente.
- A página [Modding:Trigger actions](https://stardewvalleywiki.com/Modding:Trigger_actions) foi usada para distinguir `Action` (interação/clique) de `TouchAction` (contato). A demo manteve portais por contato e a placa por `CheckAction`, sem criar um interpretador genérico de ações.
- O comportamento implementado é uma aproximação funcional da demo, não uma alegação de equivalência completa. Não foram copiados código, sprites, mapas, diálogos, áudio nem outros assets de Stardew Valley.

### Engine: leitura genérica de propriedades

- `TileLayer.Properties` expõe as propriedades autoradas da camada como `IReadOnlyDictionary<string, JsonElement>`, sem interpretar gameplay.
- `TileMap.GetTileProperties(layer, column, row)` resolve as propriedades tipadas do tile pelo GID da camada, rejeita uma camada que não pertence ao mapa e retorna a coleção vazia para célula vazia. A interpretação de `terrain`, `farmable`, `diggable` e `checkDialogueId` permanece no Game.
- `TiledMapReader` preserva as propriedades de camada já aceitas pelo subset Tiled. Nenhum conceito de farming, diálogo ou conteúdo entrou na Engine.
- A extensão é genérica e tem testes em `TiledMapTests`; a Engine continua sem referência a `CCChaos.Game`.

### Game: semântica de terreno e validação compartilhada

- `World/TerrainSemantics` exige exatamente uma camada com `layerRole = "terrain"`. Ausência, tipo inválido ou duas camadas com o papel falham com contexto.
- Cada tile não vazio precisa declarar `terrain` (string não vazia). `farmable` e `diggable` são opcionais, assumem `false` e precisam ser bool; `farmable: true` exige `diggable: true`.
- `TerrainCell.Passable` é derivado de `TileMap.IsSolid` apenas para leitura combinada; ele não substitui `ICollisionSource`, `TileCollision` nem a consulta de ocupação. Célula sólida não é farmável nem escavável.
- `MapAssets.Definition.Read` aplica a validação no carregamento, e `ContentValidator` reutiliza a mesma leitura para a região `courtyard.garden`. Não existe parser paralelo de Tiled nem cópia da semântica no validador.
- `Diggable` permanece **metadado**: a enxada atual continua restrita à região `courtyard.garden` e a células `farmable`. Um caminho `diggable` não é plantável nem amplia a área da enxada.

### Mapas, placa e prioridade de interação

- `Courtyard.tmj` e `Room.tmj` declaram a camada `Ground` com `layerRole: "terrain"`. O tileset embutido tipa `grass`, `woodFloor`, `stone`, `woodWall`, `dirtPath` e `water`; a região `courtyard.garden` (`x=12..17`, `y=20..23`) continua farmável.
- O Pátio autora a placa `sign.courtyard` em `(19,15)`, com footprint sólido, `checkDialogueId: "courtyard.gardenSign"`, não removível e sem estado persistido. O diálogo é resolvido por `Data/dialogue.json`.
- `CheckAction` mantém prioridade determinística: NPC no alvo, cultivo/farmland, prop autorado com diálogo, ponto de sono e, por fim, o NPC mais próximo para o teclado. A placa reutiliza `TargetResolver`, a barreira de input e o diálogo existentes; cada ramo encerra a ação.
- Portais continuam por **contato** (interseção no Update), enquanto placa e cama usam **checagem contextual**. Não foi criado um sistema universal de `TouchAction`.
- O fluxo de sono do Lote 2 não foi alterado: ponto `(19,11)`/pixel `(304,176)`, cama `48×16` em `(304,192)`, spawn `wake` coincidente e confirmação modal. A placa não ocupa o ponto de sono.

### Persistência, validação e compatibilidade

- O schema de save permanece o mesmo: envelope `JsonSaveStore` versão 1, `DemoSaveData.CalendarVersion = 1` e `Farming` opcional. O Lote 3 **não** adiciona terreno persistido, não muda a versão e não cria migração.
- A validação do candidato continua rejeitando objetos salvos sobre terreno sólido (incluindo footprints de props), farmland, corredor de NPC, portal, spawn ou jogador. O novo metadado não mudou esse contrato.
- `layerRole` e `terrain` em célula não vazia são **obrigatórios**. Um mapa anterior ao lote, sem esses campos, é rejeitado; apenas `farmable`/`diggable` têm default `false`. A frase “mapas legados continuam carregando” vale somente para a ausência das capacidades opcionais, não para a ausência da camada de terreno.
- A placa ocupa o footprint sólido em `(19–21, 12–15)`. Um save legado que tenha o jogador, um NPC ou um objeto colocado nessa área pode ser rejeitado pela validação do candidato; não foi criada migração específica para esse caso.

### Ownership

| Componente | Local | Decisão | Justificativa |
|---|---|---|---|
| Leitura de camadas/GIDs e propriedades de tile | Engine (`TileLayer`, `TileMap`) | EXTEND | API tipada e testada; lacuna genérica real |
| Formato Tiled e subset | Engine (`TiledMapReader`) | KEEP | nenhum formato novo; parser único |
| Semântica de terreno do jogo | Game (`World/TerrainSemantics`) | NEW | `layerRole`/`terrain`/`farmable`/`diggable`, validação e consultas |
| Parsing/validação de objetos e props | Game (`World/MapAssets`) | EXTEND | `checkDialogueId`, `FindPropAt`, validação de terreno |
| Região de farming e regras de plantio | Game (`Gameplay/Farming`) | KEEP | nenhuma regra agrícola movida |
| Uso contextual e prioridade | Game (`Gameplay/DemoScene`) | EXTEND | placa, cama, NPC, cultivo e portal reutilizam a infraestrutura |
| Colisão, estado mundial e save | Engine/Game existentes | KEEP | contratos da Fase 11 e do Lote 2 preservados |
| Validação de conteúdo | Game (`ContentValidation`) | EXTEND | runtime e validador compartilham `TerrainSemantics` |

Nenhum arquivo foi movido neste lote. A Engine recebeu apenas a extensão de leitura; o Game manteve o ownership de terreno, farming, conteúdo e interação. Não foram criadas pastas vazias, stubs, ECS, framework de UI ou assets proprietários.

### Verificação executada

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e o equivalente Release concluíram com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **684 testes aprovados, 0 falhas e 0 skips** em cada configuração. A baseline era 669; o lote acrescentou metadados de camada/tile, semântica de terreno, região farmável, defaults opcionais, rejeição de bool inválido e referência `checkDialogueId`.
- **Conteúdo:** `--validate-content src/CCChaos.Game` e `--validate-content` na saída compilada passaram com **0 erros e 0 avisos**, código 0.
- **Smoke isolado:** `--frames 180 --save-directory /tmp/opencode/ccchaos-lote3-final-save` terminou com código 0, **193 updates / 180 frames**, **352/0 bytes** de alocação update/draw e contadores de cena/textura/entidade em **0/0/0** após o descarte. Log em `/tmp/opencode/ccchaos-lote3-final-smoke.log`.
- **Perfil isolado:** a execução válida anterior terminou com código 0, **1.800 frames**, quatro cenários amostrados e **0 bytes de alocação no draw**; o cenário de câmera registrou um frame máximo anômalo de ~1.001 ms. Uma repetição posterior foi executada com o jogo em segundo plano, sob throttling de **1 FPS / 30 UPS**, e falhou no cenário `walking` com `O roteiro do perfil não produziu movimento livre` após 9 trocas de cena. O proprietário esclareceu que a queda de FPS decorre de o jogo rodar em segundo plano enquanto a máquina é usada para outras tarefas; essa execução é **ambiental e não é evidência de regressão do Lote 3**. O caminho e o bloco sólido já existiam no `HEAD`. Uma nova repetição foi interrompida ao confirmar o mesmo 1 FPS, sem produzir linhas `PROFILE`. Logs em `/tmp/opencode/ccchaos-lote3-final-profile.log` e `/tmp/opencode/ccchaos-lote3-reprofile.log`.
- **Ciclos de cena:** `--scene-cycles 1000 --save-directory <tmp>` concluiu **1.000/1.000 transições**, com contadores **0/0/0** após o descarte; os logs dessa execução foram usados apenas como prova de transição/recursos, não como benchmark isolado.
- **Limitações:** a inspeção visual da placa e do terreno, o áudio, a confirmação física do sono, Windows e Android não foram executados pelo agente. O perfil não é uma prova de jogabilidade manual; a repetição em segundo plano não é apresentada como evidência, por limitação ambiental de FPS.

### Diferenças restantes com Stardew Valley

- A água do Pátio em `(25,13)–(26,14)` é **passável** na colisão estática atual, embora o metadado declare `terrain: "water"`. Stardew trata água como intransponível; corrigir isso exige decidir entre marcar o tile como sólido ou criar uma regra de terreno, com impacto em mapas e saves.
- `diggable` é validado e exposto, mas a enxada continua restrita à região `courtyard.garden` e a `farmable`. Não há preparo de solo fora da região, mesmo em caminho `diggable`.
- A camada de terreno e `terrain` são contratos obrigatórios; mapas legados sem eles não carregam. Não há migração de autoria de mapas.
- A placa é a única interação autorada nova. Não há placas genéricas, `TouchAction` universal, cutscenes, comandos arbitrários ou remoção de props autorados.
- O novo footprint sólido da placa pode invalidar um save legado que ocupasse a área; não há migração específica.
- A inspeção visual, o áudio, o input físico de sono, Windows e Android permanecem pendentes de aceite manual.

### Próximo passo permitido

Aguardar autorização explícita do proprietário para o próximo lote. Não iniciar o Lote 4 nem a Fase 18, não criar tag, não commitar e não fazer push. A passabilidade da água fica registrada como diferença, não como autorização para corrigi-la nesta sessão. A falha de perfil em segundo plano é ambiental; a execução válida anterior permanece como evidência.

## Fidelidade 5.0 — Lote 2: calendário 6h–2h, sono, agricultura noturna e migração temporal — 17/11/2026

Este lote executou a segunda etapa autorizada do **Programa de Fidelidade 5.0**: substituir o tempo contínuo de 24 h por um dia ativo de Stardew-like, com calendário de quatro estações, sono voluntário contextual, desmaio às 2h, processamento noturno da agricultura, reconciliação de áreas inativas, save/migração e apresentação compacta. O trabalho continua **não commitado**; HEAD permanece `534b420`, a última tag aceita continua `phase-17`, e nenhum commit, tag ou push foi criado. O Lote 1 foi preservado. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e fora do escopo.

### Fatos de referência consultados

- A página [Day Cycle](https://stardewvalleywiki.com/Day_Cycle) descreve o dia comum das 6h às 2h, o desmaio às 2h, o sono antecipado e a passagem de dez minutos de jogo por sete segundos reais em condições normais. A página [Seasons](https://stardewvalleywiki.com/Seasons) descreve quatro estações de 28 dias e a passagem de Inverno 28 para Primavera 1 do ano seguinte.
- A página [Crops](https://stardewvalleywiki.com/Crops) foi usada para as regras de crescimento dependente de água, regrowth e colheita; [Modding:Crop data](https://stardewvalleywiki.com/Modding:Crop_data) e [Modding:Modder_Guide/Game_Fundamentals](https://stardewvalleywiki.com/Modding:Modder_Guide/Game_Fundamentals) foram consultados para distinguir dados documentados de inferência sobre a arquitetura interna. A página [Saves](https://stardewvalleywiki.com/Saves) foi usada como referência de que o save comum ocorre na transição diária, não como prova do formato interno do jogo original.
- O comportamento implementado é uma aproximação funcional da demo, não uma alegação de equivalência completa. Não foram copiados código, sprites, mapas, diálogos ou áudio de Stardew Valley.

### Modelo temporal e calendário

- `SimulationClock.WorldTicks` continua sendo a única autoridade temporal. Zero representa **Primavera 1, Ano 1, 06:00**. O índice do dia é `WorldTicks / 24h`; a janela jogável vai de 06:00 a 26:00 (20 h simuladas). O despertar ocorre sempre no próximo limite de 24 h, portanto às 06:00 do dia seguinte; o resto racional do clock é zerado no despertar.
- A taxa `600/7` foi preservada: dez minutos simulados por sete segundos reais, com resto fracionário. O tempo só avança no `Update` de gameplay; `Draw` não altera o relógio. Menus, diálogo, prompt de sono e bloqueio de colapso pausam o avanço.
- `GameCalendar` deriva data e horário sem conhecer cena, textura ou `GraphicsDevice`. O horário é quantizado em blocos de dez minutos por aritmética inteira — `06:50 → 07:00`, `23:50 → 24:00`, `25:50 → 26:00` — e não por soma sobre um número `HHMM`. `GameDate` converte o índice absoluto em ano/estação/dia: quatro estações de 28 dias, com Inverno 28 seguido de Primavera 1 do ano seguinte.
- Os três componentes puros ficam em `Gameplay/Calendar/`: `GameCalendar`, `GameDate` e `DayTransitionPlanner`. Não existe segundo relógio, calendário paralelo ou contador independente de estação/ano.

### Sono, desmaio e transição diária

- O ponto de sono foi autorado no mapa **Room**: tile `(19,11)`, pixel `(304,176)`. O spawn de despertar usa o mesmo ponto e o mapa declara a cama como prop de `48×16` em `(304,192)`, sobre os tiles sólidos `(19–21,12)`. `MapAssets` valida o vínculo entre ponto de sono, spawn `wake` e mapa; `--validate-content` exige o ponto.
- `CheckAction` (clique direito ou `X`) a até `interactionRange` (24 px) do ponto abre a confirmação modal. Não foi criada tecla obrigatória de dormir. Confirmar usa `CheckAction` ou `AdvanceDialogue` (`X`/clique direito, `E`/`Enter`/`Espaço`); `Esc` cancela sem alterar data, relógio ou agricultura. O menu e o prompt de sono são mutuamente exclusivos, e o ponteiro é consumido pelo modal.
- O sono é aceito em qualquer instante jogável, inclusive depois da meia-noite. O desmaio é devido a partir de 26:00 e não permite um instante jogável em 26:10.
- Os dois caminhos usam o mesmo `TryStartDayTransition`, protegido por `_transitionInProgress` e pela barreira de gameplay. A ordem é: bloquear gameplay; preparar um `FarmingSession` candidato a partir de uma cópia restaurada; calcular o despertar; montar jogador/NPCs/câmera/áreas no DTO candidato; validar o candidato inteiro; gravar no slot existente; somente então publicar relógio, agricultura e cena. Nada da sessão viva é mutado antes da gravação bem-sucedida.
- `PublishWakeScene` descarta uma troca de cena ainda pendente em vez de ativá-la, suprime o input até todos os dispositivos serem liberados e ativa a cena de despertar com tempo zero; o primeiro update dessa cena é ignorado para não repetir a borda de `CheckAction` que confirmou o sono.
- Falha de gravação no sono antecipado mantém o prompt aberto para nova tentativa. Falha no colapso mantém o gameplay bloqueado e repete a transição após um segundo real, sem avançar o dia nem duplicar crescimento. A última gravação íntegra permanece no disco porque `JsonSaveStore` publica por arquivo temporário e renomeação.
- `SimulationScheduler.DiscardDue` descarta callbacks vencidos até `wake - 1` sem executá-los, preservando eventos exatamente no início do novo dia e os posteriores. O load reconstrói o scheduler no tempo restaurado; não há segunda fila temporal no Game.

### Agricultura noturna e áreas inativas

- O dia do plantio não conta como noite completa: o crescimento só é aplicado no limite de fim de dia. Um cultivo de quatro dias plantado e regado no dia 1 amadurece no dia 5 após quatro noites elegíveis. Uma rega vale no máximo um passo de crescimento e é consumida nesse limite; solo seco não cresce nem mata o cultivo. `LastProcessedDay` impede reprocessar o mesmo dia, e a preparação repetida a partir da mesma sessão viva é idempotente.
- `FarmingState.AdvanceToDay` percorre todas as áreas persistidas em uma passagem, inclusive aquelas cuja cena não está carregada. A cena é apenas apresentação; o estado autoritativo continua em `FarmingSession`. Regrowth e colheita foram preservados, e o processamento noturno não concede itens.
- Naquele lote, as definições de `crops.json` ainda não declaravam estações e não havia morte sazonal; a Fase 28 posterior acrescentou `seasons`, morte externa com `IsDead=true` e preservação na estufa (ver seção da Fase 28 no topo).

### Save, migração e UI

- O envelope JSON continua na versão **1**. `DemoSaveData` ganhou `CalendarVersion`; o valor atual é **1** e `WorldTime` continua no mesmo DTO. Saves legados sem o campo são versão **0** e passam por `MigrateCalendar` uma única vez no load: o horário intradiário é limitado ao último instante jogável do mesmo dia, o dia e o dia processado pelo farming são preservados e os cursores temporais de área são limitados ao novo instante. A migração é idempotente. Save legado sem farming permanece versão 0 e tolerante, mas o horário também é limitado.
- A validação do calendário atual exige horário jogável, farming presente e `LastProcessedDay` não superior ao dia do relógio. A validação completa continua rejeitando área, jogador, NPCs, objetos e props inconsistentes. F5/F9 continuam usando o mesmo `JsonSaveStore` e o mesmo slot; não há arquivo de calendário separado, autosave paralelo ou bump do envelope.
- O cabeçalho desenha data e horário compactos na linha do título, alinhados à direita e atualizados somente quando o bloco de dez minutos muda. O prompt de sono reutiliza `DemoUiState`, o pixel branco, a fonte e o passe de UI existentes. Hotbar, menu, tooltip, HUD, F12, foco modal e consumo de ponteiro foram preservados.
- Em runtime, um save de teste no dia 3 às 25:59 foi carregado, sofreu desmaio e acordou no dia 4 às 06:00, com `LastProcessedDay=4`, água consumida e fase do cultivo avançando de 0 para 1. A repetição do load manteve o arquivo byte a byte idêntico (mesmo SHA-256) e não duplicou crescimento. Um save legado `calendarVersion=0` no dia 2 às 22h foi migrado, sofreu colapso para o dia 3 às 06:00 e foi reescrito como versão 1, com apenas um passo de crescimento. Um teste com o diretório de save somente leitura registrou três falhas de escrita, manteve o estado bloqueado e, após restaurar a permissão, gravou uma única vez o dia seguinte, com um único passo de crescimento.

### Ownership e auditoria de pastas

- **Engine:** `SimulationScheduler.DiscardDue` é a menor extensão genérica para descartar eventos vencidos sem executar callbacks; `SceneManager.DiscardPendingChange` libera com segurança uma cena pendente que não deve ser ativada quando o despertar prevalece. Ambas têm testes próprios. `SimulationClock`, `JsonSaveStore`, `SimulationScheduler.ProcessDue` e `SceneManager.RequestChange` mantiveram suas semânticas.
- **Game:** calendário, regras de sono/desmaio, plano de transição, candidato de agricultura, DTO/migração e apresentação. Nenhuma regra de farming ou calendário foi movida para a Engine; a Engine continua sem referência a `CCChaos.Game`.
- **DemoGame:** continua coordenando sessão, cena, save e input; a aritmética de calendário, o plano de fim de dia, a preparação do candidato e a migração foram extraídos para componentes com limite real. Não foi feita refatoração geral da classe.

| Área | Situação verificada | Decisão |
|---|---|---|
| `Gameplay/Farming` | Módulo puro já existente; passou a ser preparado em cópia candidata e processado no limite de dia | KEEP |
| `Gameplay/Calendar` | Necessidade real de agrupar data, aritmética e plano de transição; não existia | NEW |
| `World` | Já possui `MapAssets`/`PropAssets`; ganhou parsing/validação de sono e despertar | EXTEND |
| `Persistence` | Já possui `DemoSaveData`/`JsonSaveStore`; ganhou versão de calendário e migração | EXTEND |
| `Presentation/UI` | Já possui estado/ponteiro/vistas; ganhou prompt de sono e texto compacto | EXTEND |
| `Presentation/Rendering` | Nenhuma mudança necessária; cama reutiliza `Props.png` e a ordenação existente | KEEP |
| `Diagnostics` | Nenhuma mudança necessária; `DiscardDue`/transição não alteram o contrato de perfil | KEEP |
| Engine temporal | Clock e scheduler genéricos já existiam; faltava descarte de eventos vencidos | EXTEND |
| Engine de cenas | `SceneManager` já possuía transição pendente; faltava descartá-la com segurança | EXTEND |

Nenhum arquivo foi movido neste lote. A raiz de `CCChaos.Game` continua com `Program.cs`, `DemoGame.cs`, `DemoConfiguration.cs` e o `.csproj`; `Gameplay/Calendar/` contém apenas os três componentes puros, e `Presentation/UI/DemoSleepPromptView.cs` é a única vista nova. Não foram criadas pastas vazias, stubs, ECS, framework de UI ou assets proprietários.

### Verificação executada

- **Builds:** Debug e Release concluíram com **0 warnings e 0 erros** (`dotnet build CCChaos.sln -c <config> --no-restore -m:1`).
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e o equivalente Release passaram com **669 testes aprovados, 0 falhas e 0 skips** em cada configuração. A baseline informada era 636; o lote acrescentou calendário, datas, plano de transição, candidato noturno, descarte no scheduler, versão/migração de save, descarte de cena pendente, prompt de sono e validações de conteúdo.
- **Conteúdo:** `--validate-content` passou com **0 erros e 0 avisos** nas saídas compiladas Debug e Release. A validação exige ponto de sono, vínculo de despertar e `dayLengthWorldTicks` de 24 h no farmland.
- **Smoke isolado:** `--frames 180 --save-directory /tmp/opencode/ccchaos-lote2-save-smoke-final` terminou com código 0, **188 updates / 180 frames** e contadores de cena/textura/entidade em **0/0/0**. Log em `/tmp/opencode/ccchaos-lote2-smoke-final.log`.
- **Perfil isolado:** `--profile 1800 --save-directory /tmp/opencode/ccchaos-lote2-save-profile` terminou com código 0, **1.826 updates / 1.800 frames**, quatro cenários e **0 bytes de alocação no draw** em todos eles. Log em `/tmp/opencode/ccchaos-lote2-profile.log`.
- **Ciclos de cena:** `--scene-cycles 1000 --save-directory /tmp/opencode/ccchaos-lote2-save-cycles` concluiu **1.000/1.000 transições após o aquecimento**, **1.073 updates / 333 frames** e contadores **0/0/0** após o descarte; o cenário registrou alocação no update (~948 KB na amostra final) e 488 bytes no draw, sem ser benchmark isolado. Log em `/tmp/opencode/ccchaos-lote2-cycles.log`.
- **Runtime de colapso:** save isolado no dia 3 às 25:59; desmaio, despertar no dia 4 às 06:00, `LastProcessedDay=4`, água consumida e um passo de crescimento. Log em `/tmp/opencode/ccchaos-lote2-collapse-run.log`.
- **Retry seguro:** diretório somente leitura, três falhas de escrita registradas e retry bem-sucedido após restaurar permissão; o dia e o crescimento avançaram exatamente uma vez. Log em `/tmp/opencode/ccchaos-lote2-retry.log`.
- **Migração legada:** save `calendarVersion=0` no dia 2 às 22h carregado, migrado e colapsado para o dia 3 às 06:00; arquivo reescrito como `calendarVersion=1`, farming no dia 3 e um passo de crescimento. Log em `/tmp/opencode/ccchaos-lote2-legacy.log`.
- **Reload:** o mesmo save foi carregado novamente por 300 frames e permaneceu byte a byte idêntico (SHA-256), sem crescimento duplicado. Log em `/tmp/opencode/ccchaos-lote2-reload.log`.
- **Limitações:** a confirmação de sono por input físico não foi verificada em runtime; a tentativa com XTEST não entregou teclas ao processo por foco/janela, então não há alegação de verificação manual do prompt ou do clique na cama. O caminho de colapso exercita a mesma transição e o mesmo processamento noturno em runtime. Inspeção visual, áudio, Windows e Android continuam não executados. Nenhum save pessoal foi tocado.

### Diferenças restantes com Stardew Valley

- Não há custo financeiro, hospital, energia/health, penalidade de desmaio ou escolha de local de despertar; o despertar é fixo na cama da Room.
- Não há clima, chuva, estações aplicadas aos cultivos, fertilizantes, qualidade, sprinklers, sorte diária, festivais, TV, correio, lojas ou agendas completas de NPC. As definições atuais de cultivo não declaram estação, então a morte sazonal não foi implementada.
- O sono é um ponto único autorado; não há cama móvel, múltiplas camas, casa evolutiva ou animação de dormir. O prompt tem confirmação/cancelamento textual, sem arte dedicada.
- O calendário não tem feriados, aniversários, clima previsto ou histórico; a UI mostra apenas data e horário compactos.
- Menus e modais pausam o tempo, mas não há todas as exceções de velocidade temporal de eventos/cutscenes do jogo original.

### Próximo passo permitido

Aguardar autorização explícita do proprietário para o próximo lote. Não iniciar o Lote 3 nem a Fase 18, não criar tag, não commitar e não fazer push. A confirmação interativa do sono e as inspeções visuais/áudio permanecem pendentes de aceite manual.

## Fidelidade 5.0 — Lote 1: controles contextuais, seam de input e organização segura do Game — 17/11/2026

Este lote executou a primeira etapa autorizada do **Programa de Fidelidade 5.0**. O objetivo foi aproximar o esquema padrão de PC de Stardew Valley sem iniciar a Fase 18: adotar `UseTool`/`CheckAction` contextuais, completar a infraestrutura de mouse da Engine apenas onde havia lacuna genérica, reorganizar mecanicamente `CCChaos.Game` e verificar o conjunto com save isolado. O trabalho está **não commitado**; HEAD permanece `534b420`, a última tag aceita continua `phase-17` e nenhum commit, push ou tag foi criado. `AGENTS.md` e `docs/.obsidian/` continuam não rastreados e fora do escopo.

### Fatos de referência consultados

- A página [Controls](https://stardewvalleywiki.com/Controls) descreve o esquema de PC: WASD/setas para mover, clique esquerdo ou `C` para usar a ferramenta, clique direito ou `X` para checar/interagir, `E`/`Esc` para menu, `1`–`0`, `-`/`+` e roda do mouse para a hotbar, e `Left Shift` para correr. A página [Options](https://stardewvalleywiki.com/Options) foi usada apenas como referência de categorias de opções e escala de UI.
- O comportamento implementado é uma aproximação funcional para a demo atual, não uma alegação de equivalência completa. `Tab` para linhas adicionais de inventário, diário e mapa continuam ausentes; por isso não foram mapeados.

### Modelo de ações adotado

- `DemoAction` agora possui `UseTool`, `CheckAction`, `InspectTarget`, `Sprint`, `CancelDialogue` e `HotbarSlot1`–`HotbarSlot10`. As ações antigas `Interact`, `SelectTarget`, `UseFarmingTool`, `PlantSeed` e `HarvestCrop` foram removidas; a máscara de `DemoGameplayBarrier` foi reclassificada por completo.
- `UseTool` resolve o item selecionado: enxada prepara, regador rega e semente planta. `CheckAction` prioriza um NPC no tile alvo e, na ausência dele, colhe um cultivo maduro. Nenhuma das duas ações remove objetos colocados; `P` continua colocando e `Delete` continua removendo apenas objetos de runtime.
- Mouse usa o alvo do cursor (`TargetResolver.GetCursorTarget`); teclado usa o alvo direcional (`GetDirectionalTarget`). Clique esquerdo/direito continua passando pela mesma barreira de borda do composto teclado/mouse, e cliques consumidos pela UI não alcançam o mundo.
- Atalhos de desenvolvimento não conflitantes: `F3` troca de área, `F10` sai, `F1`/botão do meio inspecionam, `F12` alterna diagnósticos, `F2` alterna escala, `F4` alterna câmera, `F5`/`F9` salvam/carregam. `Esc` fecha o menu; durante diálogo, `Esc` cancela e `E`/`Enter`/`Espaço`/cliques avançam.
- `HotbarSlot1`–`HotbarSlot10` selecionam diretamente os dez primeiros slots; `-`/`+` movem com wrap e a roda do mouse percorre a hotbar. `Tab`, `F` e `M` permanecem sem binding para não sugerir inventário multi-linha, diário ou mapa inexistentes.

### Alterações na Engine

- `MouseInputSource<TAction>` passou a expor `WheelDelta`, `WasLeftPressed`, `WasRightPressed` e `WasMiddlePressed`, além de um construtor que aceita `Func<MouseState>` para leitura determinística em testes.
- `IMouseInputState` documenta o contrato reutilizável de posição, roda e bordas de botão. Nenhum tipo de farming, inventário ou NPC foi movido para a Engine; `CompositeInputSource`, `ActionInput` e `GameplayInputGate` continuaram sendo o mecanismo compartilhado.
- A suíte da Engine cobre roda, bordas de botão, fonte desabilitada, provider determinístico e binding físico duplicado produzindo uma única borda lógica até todos os dispositivos liberarem.

### Organização mecânica do Game

- `Gameplay/Input/`: `DemoAction`, `DemoGameplayBarrier`.
- `Gameplay/Npc/`: `DemoNpc`, `DialogueCatalog`, `NpcPatrolNavigator`, `NpcPlacementProtection`.
- `Gameplay/Farming/`: os 17 arquivos do módulo de farming, antes em `src/CCChaos.Game/Farming/`.
- `World/`: `MapAssets`, `PropAssets`.
- `Presentation/UI/`: diálogo, hotbar, menu, HUD, tooltip e ponteiro.
- `Presentation/Rendering/`: `PlayerAssets`; `Presentation/Audio/`: `DemoAudio`.
- `Persistence/`: `DemoSaveData`, `DesktopStorageLocation`.
- `Diagnostics/`: `DemoPerformanceRun`, `SceneResourceCounts`, `SceneStressCheck`.

Os namespaces foram preservados (`CCChaos.Game` e `CCChaos.Game.Farming`), assim como classes, APIs e comportamento. `git mv` foi usado nos arquivos rastreados; a mudança é mecânica e separável do diff de comportamento.

### Verificação executada

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e o equivalente Release concluíram com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release passaram com **636 testes aprovados, 0 falhas e 0 skips** em cada configuração. O total subiu de 631 para 636 com os testes de roda/bordas, bindings, seleção direta de hotbar e binding físico duplicado.
- **Conteúdo:** `--validate-content` passou com **0 erros e 0 avisos** na origem, na saída Debug e na saída Release.
- **Smoke isolado:** `--frames 180 --save-directory <tmp>` terminou com código 0, **200 updates / 180 frames** e contadores de cena/textura/entidade em **0/0/0** após o descarte. Log em `/tmp/opencode/ccchaos-smoke.log`.
- **Perfil isolado:** `--profile 1800 --save-directory <tmp>` terminou com código 0, **1.825 updates / 1.800 frames**, os quatro cenários amostrados e **0 bytes de alocação no draw** em todos eles. O cenário de caminhada registrou ~111 KB de alocação no update e o de câmera ~55 KB, consistente com a navegação BFS/atualização já documentada. Log em `/tmp/opencode/ccchaos-profile.log`.
- **Ciclos de cena:** `--scene-cycles 1000 --save-directory <tmp>` terminou com código 0, **1.064 transições**, **1.091 updates / 183 frames** e contadores **0/0/0** após o descarte. A amostra final registrou ~130 KB no update e 488 bytes no draw; não é benchmark isolado. Log em `/tmp/opencode/ccchaos-cycles.log`.
- **Limitações:** inspeção visual, áudio e interação manual não foram executados pelo agente. Não houve execução em Windows ou Android. O smoke e o perfil usam saves temporários isolados; nenhum save pessoal foi tocado.

### Backlog compacto de diferenças (Fidelidade 5.0)

| ID | Stardew (referência) | CCChaos atual | Desvio | Owner | Prioridade | Verificação | Status |
|---|---|---|---|---|---|---|---|
| FID-01 | [Time](https://stardewvalleywiki.com/Time) e [Day Cycle](https://stardewvalleywiki.com/Day_Cycle) | `SimulationClock` + calendário 6h–2h, sono/colapso e processamento noturno implementados no Lote 2 | Sem clima, festivais, penalidades de desmaio ou estações aplicadas aos cultivos | Game (política sobre o clock) | Média | Testes de fronteira, sono, migração de save e runtime | Parcial |
| FID-02 | [Inventory](https://stardewvalleywiki.com/Inventory) | 12 slots em uma linha; `Tab` sem binding | Sem linhas adicionais, baús ou organização por `Tab` | Game + primitivas de UI da Engine | Alta, somente em lote próprio | Layout, seleção, ponteiro e save | Bloqueado por escopo |
| FID-03 | [Quests](https://stardewvalleywiki.com/Quests) e [World Map](https://stardewvalleywiki.com/World_Map) | Nenhum diário ou mapa; `F`/`M` sem binding | Funcionalidade ausente, não apenas atalho | Game | Média | Só quando houver conteúdo real | Não iniciado |
| FID-04 | [Schedule data](https://stardewvalleywiki.com/Modding:Schedule_data) | NPC patrulha uma rota fixa por BFS | Sem agenda por hora, destino ou condições | Game | Média | Testes determinísticos de agenda e navegação | Aberto |
| FID-05 | [Crops](https://stardewvalleywiki.com/Crops) | Till/water/plant/harvest, regrowth e calendário 6h–2h | Sem estações aplicadas, clima, fertilizante, qualidade, sprinklers, lojas ou evolução de ferramentas | Game | Média/Alta | Conteúdo + regras + persistência | Parcial |
| FID-06 | [Tools](https://stardewvalleywiki.com/Tools) | `CheckAction` cobre NPC, cultivo maduro, placa autorada e cama; `UseTool` cobre enxada, regador e semente | Sem objetos de mundo genéricos, forrageamento ou remoção de props autorados | Game | Média | Testes de ação contextual | Parcial |
| FID-07 | [Options](https://stardewvalleywiki.com/Options) | Escala interna fixa 480×270 com `integer`/`fit` | Sem escala de UI configurável ou acessibilidade visual | Engine/Game | Baixa | Layout + inspeção manual | Aberto |
| FID-08 | [Controls](https://stardewvalleywiki.com/Controls) | Teclado + mouse; gamepad não mapeado | Esquema de PC aproximado, sem controle/gamepad equivalente | Engine | Baixa | Mapeamento e testes por dispositivo | Aberto |

### Próximo passo permitido

Aguardar autorização explícita do proprietário para o próximo lote. Não iniciar a Fase 18, não implementar `Tab`/diário/mapa sem decisão de escopo, não criar tag e não realizar commit ou push.

## Fase 17D — Regressão completa, carga de farming, documentação e prontidão para aceite — 17/11/2026

O Stage 17D executou a regressão final da Fase 17 sobre o estado real do repositório: HEAD `0dc9cd7`, `phase-16` como última tag aceita e todo o trabalho dos Stages 17A/17B/17C não commitado. Nenhum arquivo de implementação de farming foi refeito nesta etapa. O escopo incluiu builds Debug/Release, suíte completa nas duas configurações, validação de conteúdo na origem e nas saídas compiladas, smoke gráfico, perfil de 1800 frames, 1.000 transições de cena, uma carga representativa de 24 células cultivadas e a documentação do estado final. O 17D em si **não** cria tag, commit ou push; o aceite formal e a integração Git posteriores estão registrados na D067.

### Verificação executada no 17D

- **Builds:** `dotnet build CCChaos.sln -c Debug --no-restore -m:1` e o equivalente Release concluíram com **0 warnings e 0 erros**.
- **Testes:** `dotnet test --solution CCChaos.sln -c Debug --no-build` e Release passaram com **631 testes aprovados, 0 falhas e 0 skips** em cada configuração. O número subiu de 630 para 631 com o novo teste permanente de carga de farming.
- **Validação de conteúdo:** `--validate-content src/CCChaos.Game` e `--validate-content` (saídas compiladas) retornaram **0 erros, 0 avisos** e código de saída 0 em Debug e Release.
- **Smoke `--frames 180`:** encerramento normal, **188 updates / 180 frames**, recursos de cena **0/0/0** após descarte e código de saída 0.
- **Perfil padrão `--profile 1800`:** duas tentativas iniciais falharam sob o throttling histórico próximo de 1 FPS. A primeira terminou com `O roteiro do perfil não produziu movimento livre.`; a segunda, com `O roteiro do perfil não atingiu diálogo/câmera livre.`. Os logs foram preservados; as falhas são de ambiente/roteiro sob throttling, não exceções funcionais observadas. Com a carga da máquina em 0,82, uma terceira tentativa isolada encerrou normalmente: **1.824 updates / 1.800 frames**, `inactiveUpdates=0`, **0 bytes de alocação no draw** nos quatro cenários, GC **1/0/0**, janelas de diálogo 182/180, caminhada 324/321, colisão 82/82 e câmera 81/81; o update alocou 0/121.368/2.624/55.472 bytes respectivamente, compatível com o replanejamento BFS histórico. Uma execução anterior com overlay oculto (`CCCHAOS_OVERLAY_VISIBLE=false`) também passou com 1.853/1.800 e 0 bytes de draw, mas permanece como evidência suplementar; a terceira execução padrão é a evidência principal.
- **`--scene-cycles 1000`:** **1.000 transições** concluídas, **1.080 updates / 364 frames**, recursos de cena **0/0/0** após descarte e heap gerenciado entre **2.359.984 e 2.866.432 bytes**. A execução sofreu throttling próximo de 1 FPS e amostras de update com cerca de 947 KB alocados, compatíveis com replanejamento BFS histórico; não é um benchmark isolado de frame time.
- **Carga de farming em runtime:** um save isolado em `/tmp/ccchaos-17d-farming-save` com as **24 células** de `courtyard.garden` preparadas/regadas e cultivos em fases variadas foi carregado com `--frames 600`. O jogo cruzou o limite de dia e exibiu `Novo dia 6. Os cultivos regados avançaram.`, encerrou normalmente com **733 updates / 600 frames**, recursos **0/0/0** e **0 bytes de draw** nas amostras. Uma repetição com o jogador no spawn registrou **608 updates / 600 frames**, update de aproximadamente **0,05–0,06 ms**, draw de **0,66–0,72 ms** e **0 bytes de draw**. Um save equivalente com a área ativa na Sala de teste encerrou com **308 updates / 300 frames** e recursos **0/0/0**.
- **Alocações de update:** o padrão intermitente de aproximadamente 57 KB por amostra também aparece em um save do Pátio **sem** dados de farming. Ele não é atribuído ao novo código de farming; permanece compatível com atividade preexistente de NPC/BFS.
- **Teste permanente de carga:** `FarmingWorkloadTests` ocupa as 24 células, planta 12 do Cultivo A e 12 do Cultivo B, rega e avança quatro dias, colhe todos, verifica o regrowth do Cultivo B, atualiza a UI e faz round-trip de save. Em Debug, quatro limites de dia para 24 células custaram **5,46 ms** e a captura/restauração custou **19,57 ms**, com guardas generosas de 5 s para detectar regressões patológicas. Os tempos são evidência local dessa máquina, não um benchmark universal.

### Cobertura de regressão

A suíte automatizada cobre movimento e câmera, colisão, navegação/patrulha de NPC, diálogo, P/X, targeting, hotbar/menu, F12, validação de conteúdo, scheduler, save/load, compatibilidade legada, limites e corrupção, além das fixtures A–H do 17C e do novo workload de 24 células. O smoke, o perfil e os ciclos exercitam criação/descarte de cenas e recursos, mas **não** provam visual, áudio, foco de janela ou interação manual. O perfil padrão com overlay visível passou na terceira tentativa, após a carga da máquina cair; a primeira e a segunda falharam sob throttling e permanecem registradas.

### Desvios da especificação que permanecem

- **Controles:** a implementação mantém `G` = usar ferramenta selecionada, `H` = plantar a semente selecionada e `N` = colher o alvo. A especificação preferia `G` = usar o item selecionado (incluindo semente), `H` = colher e `N` = avançar para o próximo dia. A implementação foi documentada assim nos Stages 17B/17C; o 17D **não a alterou silenciosamente**.
- **Salto manual de dia:** não existe ação para pular para o próximo limite. O tempo só avança naturalmente pela taxa `600/7` (aproximadamente 16,8 minutos reais por dia simulado). A carga de runtime usou um save isolado posicionado pouco antes do limite para observar a virada; isso não é equivalente a um controle de “dormir/avançar dia”.
- **Aceite do desvio:** em 17/11/2026, o proprietário aceitou formalmente os controles atuais e o avanço natural de dia como desvio documentado (D066). O critério de bindings preferidos e o salto manual de dia **não são atendidos**, mas deixam de bloquear a conformidade da Fase 17. A verificação manual de quatro dias regados no Cultivo A continua impraticável sem espera longa ou save preparado, e a alternativa 17B.1 permanece não autorizada.
- **Limites de save:** foram preservados os limites já decididos no 17C — 1 MiB por arquivo, 32 áreas e 4.096 células totais — em vez dos valores máximos sugeridos na especificação (4 MiB e 16.384 células). A justificativa está na D065 e permanece válida para a região autorada de 24 células.

### Checklist manual recomendada (não executada pelo agente)

1. Iniciar com diretório de save isolado, selecionar a enxada com `Q`/`R`, posicionar-se diante de `courtyard.garden` (`x=12..17`, `y=20..23`) e usar `G`; conferir solo seco e a mensagem.
2. Selecionar uma semente e usar `H`; conferir o consumo de exatamente uma unidade e o cultivo no tile. Selecionar o regador e usar `G`.
3. Observar um limite de dia natural (ou carregar um save isolado preparado pouco antes do limite, como no teste de carga); confirmar que só cultivos regados avançam e que a rega é consumida.
4. Repetir rega/limite até a maturidade do Cultivo A, colher com `N`, conferir a recompensa na hotbar e no menu `I`. Repetir com o Cultivo B para observar o regrowth de dois dias.
5. Sair para a Sala de teste, salvar com `F5`, reiniciar e carregar com `F9`; voltar ao Pátio e conferir solo, cultivos, inventário e dia.
6. Testar terreno inválido fora da região, alvo ocupado, menu/diálogo bloqueando `G`/`H`/`N`, `F2` (escala), `F12` (diagnósticos) e `F5`/`F9` com um save legado sem `farming`.

### Situação de aceite e próximo passo

O Stage 17D está **implementado e verificado automaticamente**, o desvio de controles/avanço de dia foi **formalmente aceito** pelo proprietário em 17/11/2026 (D066) e a Fase 17 foi **formalmente aceita e encerrada com a tag anotada `phase-17`** no commit de aceite (D067). O push não foi realizado. `phase-17` é a última tag. Permanecem pendentes a checklist manual e as limitações já documentadas; os registros históricos dos Stages 17B/17C mantêm o estado da época.

## Fase 17C — Save/load, compatibilidade legada e reconciliação de áreas inativas — 17/11/2026

O Stage 17C fecha a persistência do farming iniciada no 17A e integrada ao jogo no 17B. O escopo aprovado inclui captura e restauração do estado autoritativo, inventário de 12 slots, compatibilidade com saves legados, validação de limites e dados malformados, marcador de dia, reconciliação de áreas inativas sem processamento repetido e preservação da publicação atômica. Nenhuma API de farming foi adicionada à engine; o estado continua game-owned em `CCChaos.Game.Farming` e o envelope `DemoSaveData` continua na versão 1.

### Implementado no 17C

- **Candidate-state e atomicidade:** o load continua construindo `SimulationClock`, `WorldState` e `FarmingSession` substitutos antes de atribuir `_simulationClock`, `_worldState` e `_farming`. `DemoSaveData.Validate`, `CreateRestoredState` e `RestoreFarming` precisam concluir sem exceção; caso contrário, a sessão ativa e o arquivo publicado permanecem intactos. O `JsonSaveStore` mantém temporário no mesmo diretório, `Flush(flushToDisk: true)` e `File.Move(overwrite: true)`.
- **Save do farming:** `DemoSaveData.Farming` é opcional e embutido no `save.json` v1; `null` ou campo ausente representam save legado. O DTO guarda `LastProcessedDay`, o inventário de 12 slots e as células esparsas por área. `FarmingState.CaptureState` ordena áreas por ID e células por `(y, x)` para serialização determinística.
- **Validação no save:** o caminho de F5 agora passa `FarmingAssets.Farmland` para `DemoSaveData.Validate`, impedindo que um prop colocado sobre farmland seja publicado e só rejeitado no próximo load. A validação de carga já rejeitava objetos persistidos sobre farmland.
- **Compatibilidade legada:** save sem farming cria a sessão inicial no dia corrente do mundo, sem células cultivadas e com enxada, regador, 6 sementes do Cultivo A e 4 do Cultivo B. O inventário inicial é concedido uma única vez; o save seguinte serializa o estado resultante e um novo load restaura as mesmas quantidades, sem duplicação.
- **Reconciliação de áreas inativas:** `FarmingState.AdvanceDay` processa todas as células persistidas, inclusive de áreas não carregadas. A regra de rega é consumida no primeiro limite, então uma única rega registrada avança no máximo um passo de crescimento, mesmo que o jogador passe vários dias fora. `LastProcessedDay` é monotônico e impede processar o mesmo limite duas vezes ao entrar e sair da área ou ao recarregar o save.
- **Salto limitado:** `FarmingSession.AdvanceToDay` deixou de percorrer um laço por dia e passou a reconciliar o salto em uma única passagem por célula. A semântica é equivalente à regra do 17A/17B — no máximo um passo por rega —, mas o custo é proporcional ao número de células, não à distância entre o marcador salvo e o dia atual; um save antigo ou adulterado não provoca um laço praticamente ilimitado.
- **Limites e rejeições:** exatamente 12 slots; quantidades positivas dentro do `maxStack`; ferramentas sem duplicata; 32 áreas; 4.096 células totais; IDs de item, cultivo e área conhecidos; células dentro do farmland autorado; sem áreas/células duplicadas; `LastProcessedDay` não negativo e não à frente do dia do mundo; estado de cultivo/regrowth coerente; 1 MiB por arquivo. O DTO malformado é rejeitado: somente campo ausente ou `null` é tratado como legado.
- **Testes de persistência:** novo `tests/CCChaos.Engine.Tests/FarmingPersistenceTests.cs` com as fixtures A–H: jogo novo, save antes do crescimento, limite regado, dias secos em área inativa, regrowth com duas colheitas, save na Sala com farming no Pátio, save legado e saves corrompidos (cultivo desconhecido, dia inválido, célula duplicada, contagem de slots, overflow de quantidade, limite de áreas, JSON/DTO malformado e arquivo acima de 1 MiB), sempre conferindo que a sessão viva não foi substituída.

### Arquivos principais alterados no 17C

- `src/CCChaos.Game/Farming/FarmingSession.cs`: reconciliação em lote e documentação do contrato.
- `src/CCChaos.Game/Farming/FarmingState.cs`: documentação do avanço em lote (sem mudança de regra).
- `src/CCChaos.Game/DemoGame.cs`: validação do save com o catálogo de farmland.
- `src/CCChaos.Game/Data/settings.json`: heading da demo para a Fase 17C.
- `tests/CCChaos.Engine.Tests/FarmingPersistenceTests.cs`: fixtures A–H.
- `README.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md` e `docs/GAME_DEVELOPMENT_GUIDE.md`: estado, contrato e contagem da suíte.

### Verificação executada no 17C

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1`: **0 warnings, 0 erros**.
- `dotnet build CCChaos.sln -c Release --no-restore -m:1`: **0 warnings, 0 erros**.
- `dotnet test --solution CCChaos.sln -c Debug --no-build`: **630 testes aprovados**, 0 falhas, 0 skips (10 casos novos em relação aos 620 do 17B).
- `dotnet test --solution CCChaos.sln -c Release --no-build`: **630 testes aprovados**, 0 falhas, 0 skips.
- `--validate-content src/CCChaos.Game` e `--validate-content` (saídas compiladas): **0 erros, 0 avisos** em Debug e Release.
- Smoke Release `--frames 600` com save isolado em `/tmp` (binários finais): encerramento normal, **614 updates / 600 frames**, recursos de cena **0/0/0** após descarte e **0 bytes de draw**. A contagem de updates varia com o catch-up do MonoGame; a evidência é o encerramento normal e a liberação dos recursos.
- `--scene-cycles 20` com save isolado (binários finais): **20 transições** concluídas, recursos **0/0/0** após descarte; heap observado entre 2.871.520 e 2.876.384 bytes. A faixa de heap varia entre execuções e não é usada como alegação de tendência.
- Nenhum perfil de 1800 frames foi reexecutado no 17C. A evidência de perfil do 17B permanece a registrada, incluindo a primeira execução afetada pelo throttling histórico e a repetição isolada aprovada; não se afirma que o perfil foi repetido nesta etapa.

### Checklist manual recomendada para o proprietário (não executada pelo agente)

1. Salvar antes de qualquer limite de dia com solo preparado, semente plantada e rega; reiniciar e carregar, conferindo inventário, solo, rega e ausência de crescimento falso.
2. Regar uma vez, sair do Pátio, avançar vários dias na Sala e voltar; confirmar que o cultivo avançou no máximo um passo e que a rega não foi reaplicada.
3. Colher o Cultivo B, regar e avançar os dias de regrowth; salvar no meio do processo, recarregar, concluir e confirmar exatamente duas recompensas, sem duplicação.
4. Plantar no Pátio, entrar na Sala, salvar ali, reiniciar e carregar; voltar ao Pátio e conferir cultivo, inventário e dia.
5. Carregar um save antigo sem `farming`; confirmar objetos/tempo preservados e inventário inicial concedido uma única vez. Salvar, recarregar e confirmar que as sementes não dobraram.
6. Corromper uma cópia isolada do save (cultivo desconhecido, dia à frente, célula duplicada, slot errado) e confirmar a mensagem de save inválido sem perda da sessão atual.
7. Tentar salvar com uma árvore colocada sobre farmland e confirmar a rejeição antes da publicação do arquivo.

### Limites e próximo passo

O Stage 17C está implementado e verificado automaticamente, mas **não foi formalmente aceito** e nenhuma tag `phase-17` foi criada. Ficam fora deste estágio: mudança de versão do save, arquivo separado, autosave, migração para 4 MiB, limites por área além do limite global de 4.096 células, API de farming na engine e as features adiadas da Fase 17. O próximo passo permitido é a conferência manual do proprietário; somente após o aceite formal deve ocorrer o encerramento da Fase 17 e a criação da tag.

## Fase 17B — Integração do farming ao jogo: inventário real, ações, renderização e save — 17/11/2026

O Stage 17B integra ao jogo a fundação de farming validada no 17A. O escopo aprovado inclui carregar catálogos e atlas, usar o inventário game-owned de 12 slots na hotbar/menu, adicionar ações e bindings de ferramenta/plantio/colheita, selecionar a célula farmável com `TargetResolver`, renderizar solo e cultivos com ordenação determinística, processar limites de dia do `SimulationClock` e embutir o estado no save principal com validação. Nenhum contrato da engine foi alterado: farming permanece em `CCChaos.Game.Farming`, e `CCChaos.Engine` continua sem API de farming.

### Implementado no 17B

- **Composição e sessão:** `DemoGame` carrega `FarmingAssets` (itens, cultivos, farmland, mensagens e atlas), cria `FarmingSession.CreateStarting` no startup e mantém uma única sessão durante a vida do jogo, inclusive nas trocas de área. A cena recebe a sessão emprestada; não há cópia por cena nem segundo inventário.
- **Inventário real:** o inventário de 12 slots é autoritativo no domínio e inclui enxada, regador, 6 sementes do Cultivo A e 4 sementes do Cultivo B nos quatro primeiros slots. `DemoHotbarContent` deriva entradas de apresentação do inventário real, com nome, rótulo compacto, quantidade e frame do atlas. `DemoUiState.RefreshInventory` reconstrói as entradas somente quando a instância do inventário ou `Inventory.Revision` muda; a lista exposta mantém a mesma instância durante o draw. Hotbar, menu modal e tooltip deixam de usar conteúdo demonstrativo e exibem ícones/quantidades reais.
- **Input e targeting:** `DemoAction` ganhou `UseFarmingTool`, `PlantSeed` e `HarvestCrop`, mapeadas em `settings.json` para `G`, `H` e `N`. As três ações entram na barreira de gameplay. A cena resolve o alvo direcional uma vez por update com `TargetResolver.GetDirectionalTarget`; a seleção de farming é apenas visual até uma ação ser pressionada.
- **Regras de ação:** `G` usa a ferramenta selecionada (enxada prepara solo, regador rega); `H` planta a semente selecionada; `N` colhe o cultivo do alvo, independentemente do item selecionado. Ações fora de região farmável usam `NotFarmland`; ferramenta/semente inválida usa `SelectTool`/`SelectSeed`; alvo ocupado por entidade ou objeto colocado usa `Blocked`. O inventário e o tile só mudam quando a transação pura retorna sucesso.
- **Renderização:** solo preparado é desenhado antes dos objetos de mundo, com frame seco/regado do atlas; o cursor de seleção aparece somente sobre uma célula farmável. Cultivos entram na mesma ordenação por pés/ID/sequência de personagens e props, com ID estável `farm:x,y` e desempate determinístico. O atlas é carregado uma vez e emprestado; não há textura, fonte, render target ou alocação por frame no caminho estável.
- **Farmland e props:** props dinâmicos não podem ser colocados sobre células farmáveis, e o carregamento rejeita objetos salvos que ocupariam farmland. A região autorada permanece `courtyard.garden`, em `courtyard` `x=12..17, y=20..23`; a checagem de conteúdo do 17A continua válida.
- **Dias:** o comprimento do dia é `864000000000` ticks simulados (24 h), lido de `farmland.json`. `DemoGame.AdvanceFarmingDay` converte o tempo do mundo em índice de dia e chama `FarmingSession.AdvanceToDay` somente quando o dia avança; cada limite processa no máximo um passo de crescimento por chamada, consome a rega e vale para todas as áreas persistidas, inclusive inativas. A UI mostra uma notificação com o novo dia.
- **Save e restauração:** `DemoSaveData.Farming` é um campo opcional embutido no envelope v1 existente; `null` representa save legado. `FarmingSession.RestoreForWorldDay` cria a sessão inicial em save legado, aplica limites pendentes quando o estado está atrasado e rejeita estado à frente do dia do mundo. O DTO inteiro é validado antes de instalar a sessão substituta; falhas preservam sessão e arquivo. O limite de 1 MiB do `JsonSaveStore` foi preservado.
- **Configuração e textos:** `settings.json` atualizado para o heading 17B, instruções com `G`/`H`/`N`, novos bindings e `farmingDayNotification`. `DemoConfiguration` valida o novo texto.

### Arquivos principais alterados no 17B

- `src/CCChaos.Game/DemoGame.cs`, `DemoScene.cs`, `DemoSaveData.cs`, `DemoAction.cs`, `DemoGameplayBarrier.cs`, `DemoConfiguration.cs` e `Data/settings.json`.
- `src/CCChaos.Game/DemoUiState.cs`, `DemoHotbarContent.cs`, `DemoHotbarView.cs`, `DemoMenuView.cs` e `DemoTooltipView.cs`.
- `src/CCChaos.Game/Farming/FarmingSession.cs` e `FarmingVisuals.cs`.
- `tests/CCChaos.Engine.Tests/FarmingIntegrationTests.cs`, `DemoUiStateTests.cs`, `DemoConfigurationTests.cs` e `DemoSaveDataTests.cs`.

### Verificação executada no 17B

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1`: **0 warnings, 0 erros**.
- `dotnet build CCChaos.sln -c Release --no-restore -m:1`: **0 warnings, 0 erros**.
- `dotnet test --solution CCChaos.sln -c Debug --no-build`: **620 testes aprovados**, 0 falhas, 0 skips.
- `dotnet test --solution CCChaos.sln -c Release --no-build`: **620 testes aprovados**, 0 falhas, 0 skips.
- `--validate-content src/CCChaos.Game` e `--validate-content` (saídas compiladas): **0 erros, 0 avisos** em Debug e Release, incluindo `Farming.xnb`.
- Smoke Release `--frames 600` com save isolado: encerramento normal, **797 updates / 600 frames**, recursos de cena **0/0/0** após descarte e **0 bytes de draw**.
- `--scene-cycles 20` com save isolado: **20 transições** concluídas e recursos **0/0/0** após descarte.
- Perfil Release `--profile 1800` com save isolado: a primeira execução sofreu o throttling histórico próximo de 1 FPS e falhou com `O roteiro do perfil não atingiu diálogo/câmera livre`. A repetição isolada passou com **1.820 updates / 1.800 frames**, `inactiveUpdates=0`, GC **0/0/0** e **0 bytes de draw** nos quatro cenários. O log da primeira execução foi preservado; a falha é tratada como limitação de ambiente, não como regressão funcional, pois a repetição não alterou código.
- Os testes novos cobrem ferramenta/semente selecionadas, dias e regrowth, restauração legada/atrasada/à frente, roundtrip de save com farming, validação de footprint sobre farmland, frames visuais e bindings `G`/`H`/`N`.

### Checklist manual recomendada para o proprietário (não executada pelo agente)

1. Partir de save isolado e confirmar a hotbar com enxada, regador, 6 sementes A e 4 sementes B; navegar com `Q`/`R` e abrir o menu com `I`.
2. No Pátio, posicionar-se diante de `courtyard.garden` e usar `G` com a enxada e o regador; confirmar solo seco/regado, mensagens e ausência de ação fora da região.
3. Selecionar sementes A/B e usar `H`; confirmar consumo do inventário, cursor de seleção e ordem visual dos cultivos em relação ao jogador e aos props.
4. Aguardar o limite de dia, confirmar a notificação e o crescimento apenas de cultivos regados; testar a colheita com `N`, o item no inventário e o regrowth do Cultivo B.
5. Salvar com `F5`, sair e carregar com `F9` (ou reiniciar): confirmar inventário, solo, cultivos, dia e notificação. Testar também um save legado sem o campo `Farming`.
6. Tentar colocar uma árvore sobre farmland e confirmar a rejeição; carregar um save que tente ocupar farmland e confirmar a recusa sem substituir a sessão.

### Limites e próximo passo

A integração está implementada e verificada automaticamente, mas o Stage 17B **não foi formalmente aceito** e nenhuma tag `phase-17` foi criada. Ficam fora deste estágio: API de farming na engine, mudança de versão do save, arquivo de save separado, autosave, equipamento, slots de save na UI e qualquer migração de schema além do campo opcional `Farming`. O próximo passo permitido é a conferência manual do proprietário e, somente após o aceite formal, o encerramento documental/tag da Fase 17.

## Fase 17A — Fundação de farming: conteúdo, domínio puro e contratos de save — 17/11/2026

O Stage 17A inicia a Fase 17 com a fundação de farming, sem integrar gameplay, renderização em runtime, UI, input ou persistência ao save principal. O design check foi incorporado ao próprio estágio: os contratos existentes de `SimulationClock`, `WorldState`, `DemoSaveData`, HUD, `TargetResolver`, mapas, `ContentValidator` e `JsonSaveStore` foram verificados antes das alterações, e nenhum conflito arquitetural material exigiu parada. O trabalho para no limite do 17A; o 17B permanece planejado.

### Implementado no 17A

- **Atlas original:** `Content/Farming.png`, 128×48 px, 8 colunas × 3 linhas, 24 células de 16×16. Frames 0–1: solo seco/regado; 2–4: fases do Cultivo A; 5: restolho; 6: cursor; 7: água; 8–10: fases do Cultivo B; 11: regrowth; 12–13: slot vazio/bloqueado; 14: brilho; 15: reservado; 16–17: enxada/regador; 18–19: sementes A/B; 20–21: produtos A/B; 22: cesto; 23: reservado. A arte é original e gerada para o projeto; nenhum asset de terceiros foi copiado. `/build:Farming.png` foi adicionado ao `Content.mgcb`.
- **Content layer:** `Data/items.json` (6 itens; ferramentas com stack 1; sementes/produtos com stack 99 e frames 16–21), `Data/crops.json` (Cultivo A com `daysInPhase: [1,1,2]` e colheita única; Cultivo B com `[1,2,1]`, `regrowDays: 2` e frame 11), `Data/farmland.json` (`dayLengthWorldTicks: 864000000000`, região `courtyard.garden` em `x=12, y=20, 6×4`) e `Data/farming-messages.json` (14 mensagens com placeholders validados).
- **Catálogos puros:** `FarmingAtlas`, `FarmingIdentifier`, `FarmingItemIds`, `FarmingCropIds`, `ItemCatalog`, `CropCatalog`, `FarmlandCatalog` e `FarmingMessages`. Os leitores rejeitam propriedades desconhecidas, IDs inválidos/repetidos, frames fora do atlas ou reutilizados entre fases, stacks inválidos, referências cruzadas quebradas, fases não positivas, regiões sobrepostas, coordenadas fora do intervalo e limites excedidos.
- **Domínio puro:** `Inventory` de 12 slots com `CreateStarting` (enxada, regador, 6 sementes A e 4 sementes B), inserção que empilha antes de ocupar slots vazios, remoção transacional e restauração validada; `FarmTileState`/`CropState` imutáveis; `FarmingActions` para till/water/plant/harvest; `FarmingCalendar` baseado em ticks; `FarmingState` com células por área, avanço monotônico de dia e captura/restauração; DTOs `FarmingStateSaveData`, `FarmAreaSaveData`, `FarmTileSaveData`, `CropSaveData`, `InventorySaveData` e `InventorySlotSaveData`.
- **Regras de crescimento:** a rega é consumida no limite do dia. Sem rega, o cultivo não avança; um cultivo maduro permanece maduro. O Cultivo A amadurece após 4 dias regados. O Cultivo B amadurece em 4 dias, entra em regrowth por 2 dias após a colheita e volta a amadurecer para novas colheitas. Saltos de vários dias aplicam no máximo um passo de crescimento, pois a rega só existe no primeiro limite; o comportamento está coberto por teste e documentado na D063.
- **Limites e restauração:** inventário salvo exige exatamente 12 slots, itens conhecidos, quantidades dentro do `maxStack`, ferramentas não duplicadas e slots vazios com quantidade zero. O estado de farming salvo limita-se a 32 áreas e 4.096 células, exige áreas e células conhecidas pelo farmland autorado, rejeita duplicatas e valida cada célula antes de construir o estado substituto. `JsonSaveStore` continua com o limite existente de **1 MiB**; não houve alteração do schema de `DemoSaveData`.
- **Validação de conteúdo:** `ContentValidator`/`--validate-content` passam a ler os quatro JSONs de farming, validar o atlas `Farming` (existência e 128×48), as referências e frames únicos e as regiões contra mapas carregados: limites, terreno sólido, portal, spawn do jogador, corredor/AABB de NPC e prop autorado. Quando o conjunto de mapas está incompleto, a validação de regiões é omitida para não gerar erros em cascata; os códigos de saída existentes foram preservados.

### Verificação executada no 17A

- `dotnet build CCChaos.sln -c Debug --no-restore -m:1`: **0 warnings, 0 erros**.
- `dotnet build CCChaos.sln -c Release --no-restore -m:1`: **0 warnings, 0 erros**.
- `dotnet test --solution CCChaos.sln -c Debug --no-build`: **611 testes aprovados**, 0 falhas, 0 skips (90 casos novos em relação aos 521 da baseline 16.1).
- `dotnet test --solution CCChaos.sln -c Release --no-build`: **611 testes aprovados**, 0 falhas, 0 skips.
- `dotnet run --project src/CCChaos.Game -c Debug --no-build -- --validate-content src/CCChaos.Game` e o equivalente Release: **0 erros, 0 avisos**, código de saída 0. A validação sem argumento também retornou **0 erros, 0 avisos** nas saídas compiladas Debug e Release, incluindo o `Farming.xnb`.
- Os testes novos cobrem atlas e IDs, conteúdo válido/inválido, referências e frames, farmland e mensagens, inventário e stacks, plantio/colheita, crescimento e regrowth, calendário e overflow, estado e DTOs, limites de áreas/células e integração do validador com os mapas.
- **Não executados neste estágio:** smoke gráfico, perfil, `--scene-cycles` e qualquer checklist manual. O 17A não altera renderização, input ou fluxo interativo; esses testes pertencem à integração do 17B. Nenhum save pessoal foi acessado.

### Fora do escopo do 17A

Não foram adicionados bindings `G`/`H`/`N`, ações no `DemoAction`, HUD de farming, uso de ferramentas em cena, renderização do atlas, hotbar integrada ao inventário real, F5/F9, reconciliação de áreas inativas ou arquivo de save separado. `DemoSaveData`, `DemoGame` e `DemoScene` permanecem inalterados.

### Próximo passo proposto — 17B (não iniciado)

O 17B deve integrar o domínio já validado, sem reabrir os contratos do 17A: carregar catálogos e atlas no jogo, associar o inventário game-owned de 12 slots à hotbar/menu existentes, adicionar ações e bindings após conferir conflitos com `DemoAction`, settings e `DemoGameplayBarrier`, usar `TargetResolver` para selecionar a célula farmável, renderizar solo/cultivos com ordenação determinística, processar limites de dia do `SimulationClock`, embutir `FarmingStateSaveData` no envelope de save com validação e reconciliação de áreas inativas, e então executar testes de integração, smoke, perfil e checklist manual. Nenhum item do 17B foi executado nesta sessão.

## Ajuste 16.1 — Diagnósticos sob demanda (F12), barra de dicas no topo e hotbar na base — 16/11/2026

O Ajuste 16.1 aplica ajustes ergonômicos pós-aceite da UI da Fase 16 solicitados pelo proprietário: a janela de diagnósticos não abre por padrão, passando a abrir somente sob demanda com `F12` (desvinculando `F3`), a barra de dicas (antigo rodapé) sobe para o topo da tela, e a hotbar é posicionada na base da tela (com tooltips abrindo acima da barra). O trabalho foi implementado em estágio único e documentado na decisão D062.

### Implementado no Ajuste 16.1

- **Diagnósticos sob demanda:** a visibilidade inicial no modo interativo passa a ser oculta por padrão (`DefaultDiagnosticsVisible = false`). A ação `DemoAction.ToggleDiagnostics` foi remapeada para a tecla `F12` em `settings.json`; a tecla `F3` tornou-se livre e desvinculada. `ToggleDiagnostics` continua classificada como ação de borda excluída da barreira e alterna a visibilidade sob qualquer estado, inclusive com menus modais ou diálogos abertos. Os modos scripted (`--frames`, `--profile`, `--scene-cycles`) mantêm explicitamente a baseline da Fase 16E (`ScriptedDiagnosticsVisible = true`), com suporte à variável `CCCHAOS_OVERLAY_VISIBLE` para testes isolados com overlay oculto. A visibilidade é transitória: não é salva em save nem altera o schema. O cabeçalho compacto de 68 px (título, instruções e áudio) permanece sempre visível quando o overlay de diagnósticos está oculto.
- **Fonte única de geometria (`DemoHudLayout`):** consolida todas as dimensões e retângulos do HUD na resolução interna 480×270 para desenho, hit testing e consumo de ponteiro:
  - **Barra de dicas:** retângulo `(4, 4, 472, 18)` no topo da tela, preservando cores, duração de três segundos de gameplay e consumo com cena ativa e diálogo fechado; oculta durante diálogo e menu modal.
  - **Cabeçalho:** retângulo `(4, 26, 472, H)` imediatamente abaixo da barra de dicas (`H = 68` compacto; `H = 180` com diagnósticos sob demanda).
  - **Hotbar:** 12 slots de 22×22, gap 2, padding 4, grade em `(97, 240, 286, 22)` e barra em `(93, 236, 294, 30)`, terminando em `y = 266` com margem de 4 px da base.
  - **Tooltips da hotbar acima da barra:** `DemoTooltipPlacement.CalculateAbove` posiciona o tooltip sobre o slot com borda inferior a 4 px do topo da barra (`y = barBounds.Top - 4 - height`), com clamp às margens da tela `[4, 476]` para todos os slots (inclusive o primeiro e o último). O menu preserva o posicionamento por offset do cursor `(8,8)` com inversão e clamp (`DemoTooltipPlacement.Calculate`).
- **Consumo de ponteiro reposicionado:** `DemoUiPointer` consome cliques no cabeçalho, na barra de dicas e na hotbar a partir de `DemoHudLayout`. Cliques na antiga posição do rodapé (`y = 248`) fora da hotbar alcançam o mundo normalmente.
- **Nomenclatura:** "rodapé" renomeado para "barra de dicas" (*hint strip*) nos identificadores e na documentação corrente em pt-BR.
- **Zero alocações novas:** desenho mantém **0 bytes de draw** nos quatro cenários do perfil; nenhuma nova textura, fonte, render target, dependência ou alteração de schema adicionados.

### Verificação automatizada do Ajuste 16.1

- Builds Debug e Release: **0 warnings e 0 erros** com `TreatWarningsAsErrors`.
- **521 testes aprovados** em Debug e **521** em Release (10 novos testes em relação aos 511 da Fase 16, cobrindo `DemoHudLayout`, invariants de layout sem sobreposição, bindings F12/F3, tooltips acima da barra e regras de consumo reposicionadas), 0 falhas, 0 skips.
- CLI `--validate-content`: **0 erros e 0 avisos** (código 0) na raiz de origem `src/CCChaos.Game` e nas saídas compiladas Debug e Release.
- Smoke `--frames 180` (save isolado em `/tmp/ccchaos-phase16-1-save`): primeira execução com 555 updates / 180 frames com breve throttling inicial registrado honestamente; repetição isolada encerrou com **187 updates / 180 frames**, encerramento normal e recursos de cena **0/0/0 após descarte**.
- Perfil Release `--profile 1800` (save isolado):
  - **Caso padrão scripted (overlay visível, baseline 16E):** encerrou com **1.822 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Update: 0 bytes em diálogo, 111.000 bytes em caminhada, 0 bytes em colisão e 55.472 bytes em câmera. FPS: diálogo 59,8, caminhada 59,6, colisão 59,8, câmera 59,8. Recursos 0/0/0 após descarte.
  - **Caso pontual com overlay oculto (`CCCHAOS_OVERLAY_VISIBLE=false`):** encerrou com **1.835 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Update: 0/111.000/0/55.472 bytes. FPS: diálogo 59,1, caminhada 59,6, colisão 59,1, câmera 58,2. Recursos 0/0/0 após descarte.
- 1000 ciclos de cena Release (`--scene-cycles 1000`, save isolado): **1.065 updates / 1.037 frames**, 1000 transições concluídas com sucesso, recursos 1/1/2 durante o teste e **0/0/0 após descarte**. Heap observado entre 2.411.008 e 2.432.928 bytes.

### Checklist manual recomendada para o proprietário (não executada pelo agente)

1. Ao abrir o jogo normalmente, a janela de diagnósticos não deve estar visível.
2. `F12` abre e fecha o overlay de diagnósticos; `F3` não faz nada e está desvinculado; `F12` funciona com diálogo e menu abertos e chega ao jogo nesta sessão do desktop (o agente não pode provar se o ambiente gráfico/terminal captura `F12`).
3. A barra preta de dicas está no topo: clique de inspeção, resposta de NPC e notificação aparecem nela por cerca de três segundos.
4. A hotbar está na parte inferior, com 4 px de margem em relação à borda da tela, e `Q`, `R` e clique continuam selecionando normalmente.
5. A dica (tooltip) do slot aparece acima da hotbar, inclusive no primeiro e no último slot, sem sair da tela.
6. Com `F12` ligado, o painel de diagnósticos fica abaixo da barra de dicas, sem sobreposição.
7. Clicar na barra de dicas ou na hotbar não inspeciona o mundo; clicar no restante da tela inspeciona normalmente, inclusive onde ficava a barra antiga.
8. `F2`, redimensionar a janela e clicar nas barras pretas continuam funcionando perfeitamente.
9. Menu aberto e diálogo aberto continuam funcionando e sem sobreposição com a hotbar.
10. Carregar com `F9` mantém o comportamento anterior.

---

## Fase 16 aceita e tagueada — 16/11/2026

O proprietário declarou a Fase 16 concluída e autorizou explicitamente a criação da tag anotada `phase-16`. A autorização é do proprietário e não equivale a afirmar que o agente executou as checklists manuais: F5/F9 interativos, inspeção visual e a UI da Fase 16 continuam sem execução registrada pelo agente.

- O histórico até este commit contém as etapas 16A–16D, a regressão 16E e os documentos atualizados; a tag `phase-16` aponta para o commit de aceite.
- Builds Debug/Release: 0 warnings e 0 erros; **511 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- CLI `--validate-content`: **0 erros e 0 avisos**, código 0, na raiz de origem e nas saídas compiladas Debug e Release.
- Smoke `--frames 180`: **186 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0.
- Perfil Release válido de 1800 frames: **1.825 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0, **0 bytes de draw** nos quatro cenários e update de 0/111.000/0/55.472 bytes. A primeira execução foi descartada por throttling.
- 1000 ciclos de cena: **1.065 updates / 1.015 frames**, 1000 transições e recursos 0/0/0 após o descarte.
- A checklist manual da UI permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 16E — Regressão final e consolidação documental — 16/11/2026

A 16E encerra a Fase 16 com regressão automatizada e consolidação documental. Não há recurso novo, alteração de código de produção, asset, dependência, schema de save ou API pública. Na época da 16E, a Fase 16 permanecia pendente de aceite formal; `phase-15` era a última tag. O aceite posterior está registrado no topo.

### Documentação consolidada na 16E

- `README.md`: estado da Fase 16, controles `Q`/`R`/`I`, menu/tooltip, seção “UI de apresentação — Fase 16”, nota sobre o perfil e os números atuais de testes, smoke, ciclos e validação de conteúdo.
- `docs/ARCHITECTURE.md`: lista de documentos autoritativos com o guia e seção “UI de apresentação — Fase 16”, cobrindo `SlotGridLayout`/`SlotSelection`, `DemoUiState`, views, geometria, modalidade, consumo de ponteiro e limites.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: metadados para 16E/15, tabela 1.6, estrutura de projetos e namespace `CCChaos.Engine.UI`, classes da demo, comandos e contagem de testes, nova seção 13.5, capítulo 17 com as referências da 16E e capítulo 19 atualizado.
- `docs/DECISIONS.md`: D060 registra o encerramento da 16E e a pendência de aceite naquela etapa; D061 registra o aceite formal posterior e a tag.
- As seções históricas deste `PROGRESS.md` foram preservadas; as referências históricas da 15E no guia continuam identificadas como tais.

### Regressão automatizada da 16E

- Builds Debug e Release da solução: **0 warnings e 0 erros**.
- **511 testes aprovados** em Debug e **511** em Release, zero falhas e zero skips.
- CLI `--validate-content src/CCChaos.Game`, CLI sem caminho na saída compilada Debug e CLI sem caminho na saída compilada Release: **0 erros, 0 avisos**, código 0.
- Smoke `--frames 180`, com save isolado: **186 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0 após o descarte.
- Perfil Release `--profile 1800`, com save isolado: a primeira execução foi descartada por throttling (`inactiveUpdates=375`, picos próximos de 1 s, FPS entre 19,8 e 37,4 e uma coleta gen 0). A repetição válida encerrou com **1.825 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Por cenário: diálogo 182/181, caminhada 324/321 (111.000 bytes transitórios de update), colisão 82/82 e câmera 81/79 (55.472 bytes transitórios de update). O update mediu 0/111.000/0/55.472 bytes em diálogo/caminhada/colisão/câmera.
- 1000 ciclos de cena Release, com save isolado: **1.065 updates / 1.015 frames**, 1000 transições concluídas, recursos 1/1/2 durante a prova e **0/0/0 após o descarte**. O heap observado ficou entre 2.640.832 e 2.662.752 bytes; os intervalos incluíram stalls do ambiente e não são uma medição de desempenho.

### Limitações da 16E

- O perfil não abre o menu nem exibe tooltip; a prova de **0 bytes de draw** cobre somente os quatro cenários instrumentados e não representa zero alocação universal.
- As checklists manuais da 16C e da 16D permanecem pendentes de execução pelo proprietário; a regressão desta etapa é automatizada.
- A 16E não alterou código de produção; a regressão foi executada com o código da 16D.
- Na época da 16E, a Fase 16 não havia sido declarada aceita, nenhuma tag `phase-16` tinha sido criada e nada havia sido enviado ao remoto. O aceite posterior e a tag estão registrados no topo.

**Encerramento:** a 16E está concluída e verificada automaticamente. A Fase 16 parou aqui para revisão e aceite do proprietário; o aceite posterior e a tag `phase-16` estão registrados no topo.

## Fase 16D — Menu modal e tooltips — 16/11/2026

A 16D entrega o menu modal, `ToggleMenu` = `I`, o tooltip e o predicado modal único sobre a UI de apresentação da Fase 16. Não há inventário real, item persistente, asset novo ou alteração de schema; a consolidação documental continua na 16E.

### Implementado na 16D

- `DemoAction.ToggleMenu` foi adicionado no fim da enumeração e `toggleMenu` = `I` foi incluído em `settings.json`, com a linha de instruções atualizada. `DemoGameplayBarrier` classifica `ToggleMenu` como ação de borda excluída; Q/R continuam segurando a barreira.
- `DemoUiState` passou a manter a grade do menu, a seleção transitória e o hover da superfície ativa. O menu abre no primeiro slot, reinicia seleção e hover ao abrir, preserva a seleção da hotbar ao fechar e usa `Clamp`; a hotbar continua usando `Wrap` e só reseta no load bem-sucedido.
- A navegação do menu reutiliza as ações `Move`: o eixo horizontal para na borda da linha e o vertical preserva a coluna, sem wrap. Gaps não são atingíveis e as bordas esquerda/topo são inclusivas.
- `DemoGame` usa `dialogue.IsOpen || menu.IsOpen` como foco modal, mantendo também o frame de fechamento barrado. `Esc` fecha o menu antes de avaliar `Exit`; a barreira impede que a mesma borda de `Esc` encerre o jogo. `TryOpenDialogue` rejeita a abertura com o menu ativo, e `CreateScene` fecha o menu em qualquer rebuild/load.
- `DemoMenuView` desenha o painel e a grade 4×3 no passe de UI; `DemoTooltipView` desenha rótulo e quantidade pré-formatada sob o ponteiro; `DemoTooltipPlacement` concentra a geometria pura de inversão e clamp com margem de 4 px. Nenhum view cria textura, fonte, render target ou asset.
- `DemoUiPointer` preserva as regras da 16C para diálogo, `TryWindowToInternal`, cabeçalho e rodapé e adiciona o painel do menu. O painel inteiro consome cliques, inclusive gaps e padding; a hotbar continua consumindo cliques com o menu aberto, mas não altera a seleção; tooltips não participam do hit testing e não consomem nada.
- A hotbar permanece desenhada com o menu aberto, mas seus cliques ficam desabilitados enquanto o modal está ativo. O menu é desenhado depois da hotbar e o tooltip depois de ambos.

### Layout confirmado

- Hotbar inalterada: 12 slots de 22×22, gap 2, grade de 286×22 em `x=97`, `y=218`; barra em `(93, 214, 294, 30)`.
- Menu: 12 slots de 32×32, 4 colunas, gap 4 e padding 8; grade em `(170, 83, 140, 104)` e painel em `(162, 75, 156, 120)` na resolução interna 480×270.
- O painel do menu termina em `y=195`, acima da hotbar em `y=214`; não há sobreposição. O tooltip é posicionado a partir do ponteiro com offset `(8,8)` e clamp à tela interna.

### Testes automatizados

- **511 testes aprovados** em Debug e em Release, zero falhas e zero skips; eram 491 após a 16C, portanto **20 casos novos**.
- Cobertura nova: layout do menu; abertura no primeiro slot; reset da seleção do menu; preservação da hotbar; clique em slots, gaps e padding; navegação com clamp sem atravessar linhas; hover exclusivo da superfície ativa; `TooltipIndex`; cliques da hotbar bloqueados com o menu aberto; consumo do painel do menu; painel fechado e cliques fora do painel; tooltip com posição normal, inversão e clamp nas bordas; binding `I`; classificação da barreira; e ações novas liberadas no roteiro do perfil.
- Os testes continuam puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`.

### Verificação automatizada e gráfica

- Builds Debug e Release da solução: **0 warnings e 0 erros**.
- CLI `--validate-content src/CCChaos.Game`, CLI sem caminho na saída compilada Debug e CLI sem caminho na saída compilada Release: **0 erros, 0 avisos**, código 0.
- Smoke `--frames 180`, com save isolado: **242 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0 após o descarte.
- Perfil Release `--profile 1800`, com save isolado, executado sozinho: **1.849 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0 e **0 bytes de draw nos quatro cenários**. Por cenário: diálogo 182/181 (FPS 59,70), caminhada 324/313 (FPS 58,23; 111.000 bytes transitórios de update), colisão 82/82 (FPS 59,75) e câmera 81/80 (FPS 59,11; 55.472 bytes transitórios de update). Não houve execução descartada por throttling nesta etapa.
- O perfil não abre o menu nem exibe tooltip; a prova de **0 bytes de draw** cobre somente os quatro cenários instrumentados e não representa zero alocação universal.
- 1000 ciclos de cena Release, com save isolado: **1.078 updates / 966 frames**, 1000 transições concluídas, recursos ativos 1/1/2 durante a prova e **0/0/0 após o descarte**. O heap observado ficou entre 2.640.800 e 2.669.936 bytes. Os intervalos incluíram stalls do ambiente e não são uma medição de desempenho.

### Checklist manual da 16D (pendente)

1. **Abrir e fechar:** `I` abre o menu no primeiro slot e `I` novamente fecha; reabrir deve voltar ao primeiro slot e preservar a seleção anterior da hotbar.
2. **Exclusão com diálogo:** com o menu aberto, `E`/`Enter` não deve abrir diálogo; com diálogo aberto, `I` não deve abrir o menu.
3. **Esc:** com o menu aberto, `Esc` fecha o menu e não encerra o jogo; após liberar `Esc`, uma nova pressão deve encerrar normalmente.
4. **Navegação:** setas/WASD movem a seleção; o horizontal não cruza linhas; o vertical preserva a coluna; as bordas param por clamp; gaps não recebem seleção nem tooltip.
5. **Tooltip:** passar o ponteiro sobre slots da hotbar com o menu fechado e sobre slots do menu com ele aberto deve mostrar rótulo e quantidade; nas bordas direita/inferior o tooltip deve inverter ou deslocar sem ultrapassar a tela interna; clicar sobre o tooltip não deve selecionar nem inspecionar.
6. **Consumo:** clicar em slot, gap ou padding do menu não deve alcançar o mundo; a hotbar continua visível e consome cliques, mas não muda de seleção; clicar fora do painel não deve ser consumido pelo menu e a jogabilidade permanece suspensa pelo gate.
7. **Resize/F2/letterbox:** alternar escala inteira/ajustada e redimensionar a janela; menu, hotbar e tooltip devem permanecer alinhados, e os cliques devem acertar os slots após o frame de atualização do layout.
8. **Rebuild/load:** fechar o menu, carregar um save válido com F9 e confirmar que o menu continua fechado e a hotbar volta ao primeiro slot; um load ausente ou inválido não deve descartar a seleção corrente. Rebuilds de cena devem manter o menu fechado.

### Limitações da 16D

- As entradas continuam demonstrativas e não representam inventário, itens ou equipamento reais.
- O perfil não cobre menu nem tooltip; não há medição de alocação de draw para esses caminhos.
- A checklist manual acima não foi executada pelo agente; os resultados desta seção são automatizados.
- README, ARCHITECTURE e GAME_DEVELOPMENT_GUIDE ainda não foram atualizados para menu e tooltip; a consolidação documental pertence à 16E.
- As seções antigas do `PROGRESS.md` continuam preservadas sem correção, conforme instrução.
- Nenhuma tag `phase-16` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 16D está concluída e verificada automaticamente; a 16E não foi iniciada.

## Fase 16C — Hotbar de acesso rápido — 15/11/2026

A 16C entrega a hotbar fim a fim: estado transitório, bindings, consumo de ponteiro, seleção por clique, desenho no passe de UI e testes puros. O menu, o tooltip, o predicado modal e `ToggleMenu` permanecem fora desta etapa, conforme D058.

### Implementado na 16C

- `DemoUiPointer` extrai as regras de `DemoGame.IsMouseInputConsumedByUi` para uma função pura, sem `Game`/`GraphicsDevice`. O comportamento anterior foi preservado: diálogo aberto consome, falha de `TryWindowToInternal` consome, cabeçalho consome com altura 68 ou 180 conforme diagnósticos e o rodapé consome somente com cena ativa.
- A hotbar é uma região adicional de consumo: a barra inteira, incluindo slots, gaps e padding, não deixa o clique alcançar o mundo. Somente um ponteiro sobre um slot seleciona.
- `DemoUiState` é um estado coeso, pertencente a `DemoGame`, transitório e sem recursos gráficos. Mantém `SlotSelection` com `Wrap`, as 12 entradas de apresentação, o índice de hover e a barra. A seleção sobrevive à troca de área e `ResetHotbar` é chamado somente no caminho de load bem-sucedido.
- `DemoHotbarContent` é o tipo demo claramente marcado que concentra os 12 rótulos neutros em pt-BR e as quantidades pré-formatadas. Essa é a exceção aprovada em D058 até existirem itens reais; não há inventário, item persistente ou schema de save novo.
- `HotbarPrevious` = `Q` e `HotbarNext` = `R` foram adicionados no fim de `DemoAction` e em `settings.json`. `DemoConfiguration.Read` já exige binding para toda ação da enumeração e agora é coberto por testes específicos para as duas ações novas.
- `DemoGameplayBarrier` classifica explicitamente todas as ações entre “segura a barreira” e “excluída”. `AnyGameplayActionHeld` passou a percorrer essa classificação, eliminando a omissão silenciosa. Q/R seguram a barreira; F2/F3 e as ações de áudio continuam explicitamente excluídas.
- `DemoPerformanceRun` continua com máscara `ulong`; as ações novas cabem nos 64 bits, não foram adicionadas ao roteiro do perfil e permanecem liberadas. Um teste verifica o tipo da máscara, a faixa dos valores e a ausência de Q/R no script.
- `SlotGridLayout.Bounds` foi adicionado como propriedade pura e coberta por testes. `SlotSelection` continua sendo uma classe; um teste impede regressão para holder de struct mutável.
- `DemoHotbarView` desenha a barra no passe de UI com o mesmo `SlotGridLayout` usado na hit testing. Usa somente o pixel branco e a fonte existentes, com borda de seleção, tint de hover, rótulo e quantidade; não cria `Texture2D`, `SpriteFont`, render target, asset ou textura de cena.

### Layout confirmado

- 12 slots de 22×22, gap 2, `y=218` na resolução interna 480×270.
- Grade de 286×22 centralizada em `x=97`; barra com padding de 4 px em `(93, 214, 294, 30)`.
- A barra termina em `y=244`, acima do rodapé real em `y=248`; não há sobreposição.
- O diálogo ocupa uma região que se sobrepõe à hotbar, mas a hotbar não é desenhada enquanto o diálogo está aberto.

### Entradas da demonstração

As 12 entradas são apenas de apresentação: `Pedr/12`, `Made/3`, `Fibr/1`, `Seme/8`, `Água/24`, `Pão/5`, `Erva/2`, `Argi/16`, `Carv/7`, `Cogu/4`, `Ferr/1` e `Mapa/9`. Os rótulos têm no máximo quatro caracteres para caberem no slot; as quantidades já são strings formatadas. Nenhuma entrada é item real, equipamento ou estado salvo.

### Testes automatizados

- **491 testes aprovados** em Debug e em Release, zero falhas e zero skips; eram 464 antes da 16C, portanto **27 casos novos**.
- Cobertura nova: função de consumo com diálogo, letterbox, falha de conversão, cabeçalho com/sem diagnósticos e rodapé; hotbar em slots/gaps/padding; `Bounds`; seleção com `Wrap`; hover; clique que consome sem selecionar; reset; bindings Q/R; allow-list de teclas compartilhadas; classificação de todas as ações da barreira; máscara do perfil e Q/R liberadas no roteiro.
- Os testes não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`.

### Verificação automatizada e gráfica

- Builds Debug e Release da solução: **0 warnings e 0 erros**.
- CLI `--validate-content src/CCChaos.Game` e CLI sem caminho (saída compilada): **0 erros, 0 avisos**, código 0 em ambas.
- Smoke `--frames 180`, com save isolado: **264 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0 após o descarte. Os intervalos registrados mostraram 0/0 bytes de alocação em update/draw e FPS entre 58,1 e 60,2; a contagem de updates acima dos frames acompanha o catch-up do passo fixo e não representa trabalho de UI por frame.
- Perfil Release `--profile 1800`, com save isolado: a primeira execução foi **descartada por throttling** — os cenários registraram 5,6–11,2 FPS, p95 de aproximadamente 1 s e apenas 49–176 draws por cenário, sem valor probatório. A repetição sozinha terminou com **1.821 updates / 1.800 frames**, `inactiveUpdates=0`, GC 0/0/0, recursos de cena 0/0/0 após o descarte e draw **0 bytes nos quatro cenários**. O cenário de diálogo manteve a hotbar oculta; caminhada, colisão e câmera a mantiveram visível.
- Perfil válido, por cenário: diálogo 182/182 (FPS 59,84; draw 0), caminhada 324/320 (FPS 59,41; draw 0; update com 111.000 bytes transitórios), colisão 82/80 (FPS 58,70; draw 0) e câmera 81/81 (FPS 59,74; draw 0; update com 55.472 bytes transitórios). A execução descartada foi mantida no registro acima para transparência; não houve throttle na repetição válida.
- O perfil não representa zero alocação universal: as alocações de update em caminhada/câmera já pertencem aos caminhos de navegação/cena, não à UI. A prova de alocação do draw é específica dos quatro cenários instrumentados.
- 1000 ciclos de cena Release, com save isolado: **1.065 updates / 1.052 frames**, 1000 transições concluídas, recursos ativos 1/1/2 durante a prova e **0/0/0 após o descarte**. O heap observado ficou entre 2.640.592 e 2.665.168 bytes. Os ciclos não são a prova de alocação do perfil; os logs de intervalo podem incluir reconstrução de cena.

### Checklist manual da 16C (pendente)

1. **Posição:** confirmar a hotbar centralizada, com 12 slots de 22×22 e gap 2, acima do rodapé e sem cobrir o cabeçalho.
2. **Q/R com wrap:** o primeiro slot começa selecionado; `Q` vai para o último e `R` retorna ao primeiro; manter a tecla não deve repetir a cada frame, pois a ação é de borda.
3. **Seleção por clique:** clicar em um slot deve mover a borda de seleção e aplicar o tint de hover sem executar ação de mundo.
4. **Clique na barra não inspeciona o mundo:** clicar em slot, gap ou padding não deve alterar o texto de alvo inspecionado; clicar fora da barra deve continuar inspecionando normalmente.
5. **Oculta no diálogo:** abrir conversa com `E`/`Enter`; a hotbar deve desaparecer. Fechar o diálogo deve revelar a hotbar com a seleção anterior.
6. **F2 e resize:** alternar escala inteira/ajustada e redimensionar a janela; a hotbar deve permanecer alinhada e os cliques devem continuar corretos após o frame de atualização do layout.
7. **Letterbox:** clicar nas barras pretas não deve selecionar nem inspecionar; clicar em um slot visível deve selecionar o slot correto.
8. **Seleção após Tab:** trocar de área com `Tab`; a seleção da hotbar deve permanecer.
9. **Seleção após F9:** carregar um save válido; a seleção deve voltar ao primeiro slot. Um load ausente/inválido não deve descartar a seleção corrente.

Essa checklist não foi executada pelo agente nesta etapa; os resultados acima são automatizados.

### Deferido para a 16D

- Menu modal, `ToggleMenu` = `I`, predicado único `dialogue.IsOpen || menu.IsOpen`, tooltip e prioridade do `Esc`.
- Testes puros de transições do menu, navegação 2D sem atravessar linhas, `Clamp`, tooltip com clamp nas bordas, binding `I` e consumo dos painéis do menu.
- Checklist manual da 16D: `I` abre/fecha, menu e diálogo mutuamente exclusivos, `Esc` fecha o menu antes de sair, navegação não cruza linhas, tooltip não ultrapassa bordas, clique fora do painel, resize/F2/letterbox e F9 fecha/reseta o menu.

### Limitações da 16C

- As entradas são demonstrativas e não representam inventário, itens ou equipamento reais; não há slots desabilitados.
- A hotbar não tem tooltip; o tooltip continua na 16D.
- O atraso de um frame entre Update e Draw após resize/F2 permanece documentado, mas não foi alterado nesta etapa.
- README, ARCHITECTURE e GAME_DEVELOPMENT_GUIDE ainda não foram atualizados para a hotbar; a consolidação documental pertence à 16E.
- As seções antigas do `PROGRESS.md` continuam preservadas sem correção, conforme instrução.
- Nenhuma tag `phase-16` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 16C está concluída e verificada automaticamente; a 16D não foi iniciada.

## Fase 16B — Geometria e seleção puras de slots — 15/11/2026

A 16B implementa a fundação pura da UI de apresentação da Fase 16: geometria de grade de slots e seleção linear, sem conteúdo, input, renderização, `Game`/`GraphicsDevice`, assets ou schema de save. A integração com a demo permanece nas etapas 16C–16E.

### Implementado na 16B

- `CCChaos.Engine.UI.SlotGridLayout` define origem, tamanho do slot, gap, colunas e contagem; calcula linhas e expõe `GetBounds`/`TryGetBounds`. A construção valida dimensões, gap, colunas, contagem e limites de `Rectangle`, falhando rápido em argumentos inválidos.
- `SlotGridLayout.TryHitTest` rejeita pontos fora da grade, gaps e células vazias da última linha; `HitTest` retorna `-1` quando nenhum slot é atingido. As bordas esquerda/topo são inclusivas e direita/baixo são exclusivas. Não há alocação por chamada nem acesso fora da contagem.
- `CCChaos.Engine.UI.SlotSelection` mantém contagem e índice, oferece seleção direta validada e movimento por `Clamp` ou `Wrap` por meio de `SlotSelectionPolicy`. Contagem zero usa índice `-1`; pedidos inválidos preservam a seleção; deltas extremos usam aritmética larga.
- **22 casos novos** de testes puros cobrem layout vazio, um slot, múltiplas linhas, bounds, bordas, gaps, última linha parcial, ponteiros dentro/fora, composição com `PresentationLayout.TryWindowToInternal` nos modos inteiro e ajustado com rejeição de letterbox, layout antigo, seleção vazia/única/múltipla, seleção direta válida/inválida, `Clamp`, `Wrap`, deltas extremos e políticas inválidas.
- D056 registra que o Plano 3.0 é externo e que a especificação da Fase 16 é a autoridade de escopo; D057 registra a arquitetura e as políticas aprovadas. Nenhum arquivo de `DemoGame`, `DemoScene`, `settings.json`, `DemoAction`, assets, rendering ou save foi alterado.

### Verificação da 16B

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **464 aprovados** em cada configuração, zero falhas e zero skips.
- CLI `--validate-content` com a raiz de origem `src/CCChaos.Game`: **0 erros, 0 avisos**, código 0.
- CLI sem caminho, usando a saída compilada: **0 erros, 0 avisos**, código 0.
- Nenhuma execução gráfica foi necessária nesta etapa: a 16B não alterou `DemoGame`, `DemoScene`, rendering, assets ou input de runtime. Smoke, `--scene-cycles` e `--profile` não foram executados e não são usados como evidência da 16B.
- Os testes não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`.

### Limites da 16B

- `DemoUiState`, bindings, gate modal, desenho de hotbar/menu/tooltip e consumo de ponteiro continuam para 16C–16E.
- `SlotSelection` é linear; a navegação 2D do menu deve ser mapeada pelo jogo usando `SlotGridLayout.Columns`, sem antecipar essa integração na engine.
- Não há slots desabilitados, conteúdo de slot, tooltip, ícones novos ou persistência de seleção. A seleção é estado transitório por decisão D057.
- O atraso de um frame entre Update e Draw após resize/F2 está documentado por teste, mas não foi corrigido nesta etapa.
- Não há checagem global de teclas duplicadas; os novos bindings de 16C deverão ser testados contra os existentes.
- Não há prova visual nem alegação de desempenho da UI; a 16B não mede caminhos gráficos.

### Achados para a 16C

- `DemoGame.IsMouseInputConsumedByUi` já consome cliques no diálogo, no cabeçalho e no rodapé, e rejeita conversões fora da área interna. A 16C deve estender esse ponto central para slots e painéis do menu, mantendo tooltips não interativos.
- `DemoGame` usa hoje `_dialogue.IsOpen` como `modalActive`; a 16C deve trocar pelo predicado único `dialogue.IsOpen || menu.IsOpen` e revisar `AnyGameplayActionHeld` para as novas ações.
- `DemoPerformanceRun` usa uma máscara de 19 bits e um script de perfil; novos valores de `DemoAction` no fim do enum exigem revisão para não quebrar `--profile` ou `--scene-cycles`.

**Encerramento:** a 16B está concluída e verificada automaticamente. A 16C não foi iniciada; nenhuma tag `phase-16` foi criada e nada foi enviado ao remoto.

## Fase 15 aceita e tagueada — 15/11/2026

O proprietário declarou a Fase 15 concluída e autorizou explicitamente a criação da tag anotada `phase-15`. A autorização é do proprietário e não equivale a afirmar que o agente executou a checklist manual: F5/F9 interativos e a inspeção visual continuam sem execução registrada pelo agente.

- O histórico até este commit contém as etapas 15B–15D, a regressão 15E e os documentos atualizados; a tag `phase-15` aponta para o commit de aceite.
- Builds Debug/Release: 0 warnings e 0 erros; **442 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- CLI `--validate-content`: **0 erros e 0 avisos**, código 0, na raiz de origem e na saída compilada.
- Smoke `--frames 180`: **237 updates / 180 frames**, encerramento normal e recursos de cena 0/0/0.
- Os 1000 ciclos de cena e o perfil Release de 1800 frames estão registrados na seção 15E abaixo e nos testes automatizados.
- A checklist manual permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 15E — Regressão final e documentação — 14/11/2026

A 15E revalidou a solução completa com a validação de conteúdo e a CLI da Fase 15 ativas e encerrou a documentação da fase. Nenhum código de produção, asset, configuração de build, dependência ou schema de save foi alterado nesta etapa. README, arquitetura e guia passaram a documentar o validador headless, a CLI e seus limites.

### Documentação da 15E

- `README.md`: estado da Fase 15 na época (pendente de aceite), **442 testes**, comandos `--validate-content` e seção de validação de conteúdo.
- `docs/ARCHITECTURE.md`: ownership da validação no jogo, semântica compartilhada com o runtime, fluxo do relatório, contrato da CLI e limites.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: metadados da 15E, **442 testes em 33 arquivos**, status, comandos, seção 17.9 e referências da regressão 15E.
- `docs/DECISIONS.md`: D054 registra o encerramento da 15E e a pendência de aceite.
- Referências históricas da 14E mantêm **359 testes**; apenas o estado atual da suíte foi atualizado para **442**.

### Verificação da 15E

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **442 aprovados** em cada configuração, zero falhas e zero skips.
- CLI `--validate-content` com a raiz de origem `src/CCChaos.Game`: **0 erros, 0 avisos**, código 0.
- CLI sem caminho, usando a saída compilada: **0 erros, 0 avisos**, código 0.
- Smoke Debug `--frames 180 --save-directory /tmp/opencode/ccchaos-phase15-15e-smoke-save`: encerramento normal com **237 updates / 180 frames**, código 0 e recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0.
- `--scene-cycles 1000` Release: **1.065 updates / 1.055 frames**, código 0, recursos 0/0/0 no descarte e heap observado de **2.556.936 a 2.561.848 bytes**.
- `--profile 1800` Release: encerramento normal com **1.825 updates / 1.800 frames**, código 0, recursos 0/0/0, GC 0/0/0 e `inactiveUpdates=0`. O draw mediu **0 bytes nos quatro cenários**; o update mediu **0/111.000/0/55.472 bytes** em diálogo/caminhada/colisão/câmera, compatíveis com arrays transitórios do BFS ao replanejar. `managedBytes=5.011.944` e `workingSetBytes=134.184.960`.
- A execução de perfil completou sem throttling problemático. Não há alegação de zero alocação universal nem garantia para conteúdos ou máquinas futuras.

### Limites da 15E

- F5/F9 interativos, inspeção visual e aceite manual não foram executados pelo agente.
- A CLI não valida assets fixos no código, o manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG, o caminho `image` do tileset, glifos ou paginação de diálogo.
- Não há integração de CI, saída legível por máquina ou teste de pixels/áudio.
- Na época da 15E, a Fase 15 permanecia implementada e verificada automaticamente, mas **não havia sido aceita formalmente**. Nenhuma tag `phase-15` foi criada naquela etapa e nada foi enviado ao remoto.

**Encerramento:** a 15E está concluída. A Fase 15 parou aqui para revisão e aceite do proprietário; o aceite posterior e a tag `phase-15` estão registrados no topo.

## Fase 15D — CLI de validação de conteúdo — 14/11/2026

A 15D expõe o núcleo headless da 15C como uma entrada de linha de comando, sem abrir janela nem criar `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. A validação continua sendo a mesma função usada pelos testes; a CLI apenas seleciona a raiz, imprime o relatório e traduz o resultado em código de saída.

### Implementado na 15D

- `ContentValidationCommand.Run(contentRoot, output, error)` executa `ContentValidator.Validate`, escreve o relatório, retorna `0` quando não há erros e `1` quando há erros de conteúdo. Avisos não fazem a validação falhar.
- `Program` reconhece `--validate-content` antes de carregar a configuração ou inicializar `DemoGame`. Sem caminho, a raiz é `AppContext.BaseDirectory`; com um argumento, a raiz informada é repassada ao validador. Caminhos relativos e absolutos são aceitos; a normalização e as regras de contenção de assets continuam no validador.
- Códigos de saída: `0` para conteúdo válido, `1` para erros de conteúdo e `2` para uso inválido da CLI. Os modos existentes (`--frames`, `--scene-cycles`, `--profile`, `--save-directory`) preservam seus códigos e comportamento.
- `--validate-content` não pode ser combinado com os modos existentes. Argumentos extras ou um caminho iniciado por `--` exibem o uso e retornam `2`.
- Diagnósticos e resumo são escritos em stdout no mesmo formato do relatório da 15B/15C; quando há erros, uma linha concisa também é escrita em stderr.
- Não foram adicionadas dependências, entradas do MGCB, assets, alterações de schema de save ou APIs públicas.

### Verificação da 15D

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **442 aprovados** em cada configuração, zero falhas e zero skips. Os **3 casos novos** cobrem sucesso com resumo, falha com diagnósticos e rejeição de raiz em branco.
- CLI com a raiz de origem `src/CCChaos.Game`: **0**, com `0 erros, 0 avisos`.
- CLI sem caminho, usando a saída compilada: **0**, com `0 erros, 0 avisos`.
- CLI com uma raiz vazia: **1**, com diagnóstico `Data` e mensagem de falha.
- CLI com argumento extra: **2**, com o texto de uso.
- Smoke Debug `--frames 180 --save-directory /tmp/opencode/ccchaos-phase15-15d-save`: encerramento normal com **185 updates / 180 frames**, saída 0 e recursos de cena 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0.
- Os testes permanecem puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`; a CLI é exercitada sem inicializar gráficos.

### Limites da 15D

- Não há integração em build/CI, saída legível por máquina ou tratamento diferenciado para avisos; a CLI usa o relatório textual existente.
- Permanecem fora do escopo as limitações herdadas da 15C: assets fixos no código, manifesto `.mgcb`, dimensões de `.xnb`, formatos de origem diferentes de PNG e caminho `image` do tileset.
- `README.md` e `docs/GAME_DEVELOPMENT_GUIDE.md` ainda não documentam a CLI; a atualização final pertence à 15E.
- F5/F9 interativos e inspeção visual não foram executados. Nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 15D está implementada e verificada automaticamente. A 15E depende de autorização separada do proprietário; nada foi enviado ao remoto.

## Fase 15C — Referências semânticas e existência de assets — 14/11/2026

A 15C estende a validação headless da 15B com referências cruzadas entre mapas, diálogos e assets, sem CLI e sem código de saída. A interpretação semântica dos objetos de mapa foi extraída de `MapAssets` para que validação e runtime compartilhem a mesma fonte. Nenhuma dependência, entrada do MGCB, asset, schema de save ou API pública existente foi alterada.

### Implementado na 15C

- `MapAssets.Definition.Read` concentra a leitura e a validação dos objetos visíveis do mapa: spawns, transições, NPCs e props. `MapAssets.Load` passou a chamar essa definição depois de carregar as texturas, preservando a ordem de erro do runtime, e `MapAssets.ValidateLinks` usa a mesma semântica de vínculos.
- `MapAssets.Definition.FindLinkErrors` reúne os vínculos entre mapas: `mapId` único, `initialSpawn` presente em todos os mapas, `entityId` globalmente único e diferente de `player`, `targetMap` registrado em `mapFiles` e `targetSpawn` existente no destino. O runtime continua lançando o primeiro erro formatado; a validação acumula todos.
- A validação semântica reutiliza as regras reais de spawn obstruído ou sobreposto a gatilho, retângulo de transição, alinhamento e corredor de patrulha de NPC, footprint sólido e área visual de prop, além da correspondência entre `tileSize` do mapa e `settings.json`.
- Referências de textura declaradas em dados são verificadas em `Content/`: `textureAsset` de `props.json`, `textureAsset` de `player-animation.json` e `contentAsset` de cada tileset. O asset pode existir como fonte (`.png`, `.jpg`, `.jpeg`, `.bmp`, `.tga`, `.dds`) ou como `.xnb`. Caminhos absolutos ou com travessia são rejeitados. Se `Content/` não existir e houver referências, um único erro `Content` é emitido em vez de repetir o problema por asset.
- Para PNGs de origem, as dimensões são lidas diretamente do cabeçalho IHDR, sem `GraphicsDevice` ou `ContentManager`. A validação confronta a geometria real dos quadros e os frames usados pelos clipes de `player-animation.json`, os recortes de `props.json` e as dimensões declaradas pelo atlas de cada tileset.
- NPCs com `dialogueId` são conferidos contra os ids de `Data/dialogue.json`. A validação de forma e unicidade dos diálogos permanece independente; a checagem de referência depende apenas da leitura bem-sucedida dos mapas e das definições de props/player.
- A extração semântica dos mapas é adiada quando `props.json` ou `player-animation.json` falham, evitando cascatas. As checagens de vínculo entre mapas só rodam quando todos os mapas listados foram lidos e têm o `tileSize` esperado.

### Verificação da 15C

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **439 aprovados** em cada configuração, zero falhas e zero skips. Os **23 casos novos** incluem 22 testes do validador e 1 teste direto de extração semântica de mapa sem gráficos.
- O conteúdo atual passa com **0 erros e 0 avisos**.
- Smoke Debug `--frames 180 --save-directory /tmp/ccchaos-phase15-15c-save`: encerramento normal com **214 updates / 180 frames**, saída 0 e recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160 bytes no update e 154.776 no draw; os intervalos posteriores observados registraram 0/0. Não há alegação de zero alocação universal.
- Os testes permanecem puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`. O smoke confirma que o carregamento de mapas continua funcionando após a extração.

### Limites da 15C

- Apenas texturas referenciadas por dados são verificadas. Fontes e sons carregados diretamente pelo código (`Fonts/Diagnostics`, `Audio/Music` e `Audio/Interact`) continuam fora do escopo, assim como a validação do manifesto `.mgcb`.
- Assets disponíveis somente como `.xnb` são aceitos, mas suas dimensões não são inspecionadas; a checagem de dimensão exige um PNG de origem. Formatos de origem diferentes de PNG são aceitos sem leitura de dimensões.
- O caminho `image` do tileset não é validado; a verificação usa `contentAsset` e confronta `imagewidth`/`imageheight` declarados com o PNG correspondente quando disponível.
- Cobertura de glifos, paginação de diálogo e validação de fonte continuam no runtime. Não há CLI `--validate-content`, código de saída dedicado, integração de build ou relatório público de validação.
- F5/F9 interativos, inspeção visual e as etapas 15D–15E não foram executados. Nenhuma tag `phase-15` foi criada e nada foi enviado ao remoto.

**Encerramento:** a 15C está implementada e verificada automaticamente. A 15D depende de autorização separada do proprietário; nada foi enviado ao remoto.

## Fase 15B — Núcleo de validação estrutural headless — 14/11/2026

A 15B implementa o núcleo de diagnóstico e a validação estrutural de conteúdo sem criar `Game`, `GraphicsDevice`, `ContentManager` ou `SpriteFont`. A CLI `--validate-content`, o mapeamento de códigos de saída e as referências cruzadas semânticas continuam fora desta etapa. O runtime preserva os mesmos carregadores e o mesmo comportamento; as partes puras foram extraídas para que a validação e o carregamento compartilhem uma única semântica.

### Implementado na 15B

- `CCChaos.Game.ContentValidation` contém `ContentDiagnostic`, `ContentValidationReport` e `ContentValidator`. O relatório separa `erro` e `aviso`, expõe `HasErrors` e ordena os diagnósticos por caminho, localização, nome, mensagem e requisito em ordem ordinal determinística.
- `ContentValidator.Validate(contentRoot)` valida `Data/settings.json`, `Data/props.json`, `Data/player-animation.json`, `Data/dialogue.json` e somente os mapas listados em `mapFiles`. Um `settings.json` inválido não dispara validação de mapas, evitando cascatas; os demais JSON são validados independentemente.
- Caminhos de mapa precisam ser relativos, sem `.`/`..` e contidos em `Data/`; violações são diagnosticadas sem abrir o arquivo. Mapas não listados são ignorados, como no runtime. A leitura de mapas reutiliza `TiledMapReader.Read(Stream, sourceName)`, sem um segundo parser Tiled.
- Diagnósticos usam caminhos relativos com `/`, localização opcional `linha N, byte M` (1-based a partir de `JsonException`) e mensagens em pt-BR com o detalhe da exceção quando aplicável. O conteúdo atual passa sem erros nem avisos.
- `SpriteSheet.ValidateFrameGeometry` foi extraído como helper público da engine e é usado pelo construtor de `SpriteSheet` e por `PlayerAssets.BuildClips`.
- `DemoConfiguration.Read(Stream)`, `PropAssets.ReadDocument(Stream)`/`BuildDefinitions(Definition, Point?)`, `PlayerAssets.ReadDocument(Stream)`/`BuildClips(Definition, int?)` e `DialogueCatalog.ReadDocument(Stream)`/`ValidateShape(Definition)` foram extraídos dos carregadores. `Load`/`LoadContent` continuam chamando esses mesmos caminhos.
- `BuildDefinitions` com `textureSize: null` valida dimensões, footprint e recortes não negativos, mas adia o limite real da textura. `BuildClips` com `frameCount: null` rejeita frames negativos, mas adia o limite do atlas. O runtime passa as dimensões reais da textura e `sheet.FrameCount`.
- `ValidateShape` valida id, falante e lista de falas sem medir glifos ou paginar; cobertura de fonte, quebra de linha e páginas continuam dependentes de `SpriteFont` no runtime.
- Nenhuma dependência, entrada do MGCB, asset, schema de save ou API pública existente foi alterada; o único acréscimo público é `SpriteSheet.ValidateFrameGeometry`.

### Verificação da 15B

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **416 aprovados** em cada configuração, zero falhas e zero skips. Os **57 casos novos** cobrem a validação do conteúdo atual, ausência de `Data`/`settings.json`, JSON malformado com localização, erros independentes, determinismo, travessia de caminho, recursos Tiled não suportados, flags de GID, quantidade de GIDs, mapas não listados, campos opcionais, id de diálogo repetido, leitura sem alterar arquivos, ordenação do relatório e as extrações puras de props, animação, diálogo, configuração e geometria de `SpriteSheet`.
- Smoke Debug `--frames 180 --save-directory /tmp/ccchaos-phase15-15b-save`: encerramento normal com **189 updates / 180 frames**, saída 0 e recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0. Não há alegação de zero alocação universal.
- Os testes são puros e não instanciam `Game`, `GraphicsDevice` ou `SpriteBatch`; o smoke confirma que o carregamento de runtime continua funcionando após as extrações. F5/F9 interativos, inspeção visual e a CLI de validação não foram executados nesta etapa.

### Limites da 15B

- Não há CLI, código de saída dedicado, integração de build ou relatório de validação para consumidores externos. O núcleo expõe `HasErrors`, `ErrorCount`, `WarningCount` e a coleção de diagnósticos, sem um contrato público de linha de comando.
- Validações semânticas e de existência cruzada ficam para a 15C: por exemplo, `contentAsset` de tileset, `targetMap`/`targetSpawn`, spawns, NPCs, props, ids de diálogo referenciados e alinhamento/colisão de objetos do mapa.
- O limite de recorte dos props e o limite de frames da animação só são verificados quando a textura real está disponível. Cobertura de glifos e paginação de diálogo continuam no runtime.
- Não foram alterados o schema de save, o clock, o scheduler, a navegação, a colisão, o MGCB ou os assets. As etapas 15C–15E não foram iniciadas e nenhuma tag `phase-15` foi criada.

**Encerramento:** a 15B está implementada e verificada automaticamente. A 15C depende de autorização separada do proprietário; nada foi enviado ao remoto.

## Fase 14 aceita e tagueada — 13/11/2026

O proprietário declarou a Fase 14 concluída e autorizou explicitamente a criação da tag anotada `phase-14`. A autorização é do proprietário e não equivale a afirmar que o agente executou a checklist manual: F5/F9 interativos, a inspeção visual de desvios e a validação visual do marcador continuam sem execução registrada pelo agente.

- O histórico até este commit contém as etapas 14B–14D, a regressão 14E e os documentos atualizados; a tag `phase-14` aponta para o commit de aceite.
- Builds Debug/Release: 0 warnings e 0 erros; **359 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- Smoke `--frames 180`: 186 updates/180 frames, encerramento normal e recursos de cena 0/0/0.
- Os 1000 ciclos de cena e o perfil Release de 1800 frames estão registrados na seção 14E abaixo e nos testes automatizados.
- A checklist manual permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 14E — Regressão automatizada e documentação final — 12/11/2026

A 14E revalidou a solução completa com a navegação da Fase 14 ativa e encerrou a documentação da fase. Nenhum código de produção, asset, configuração de build ou schema de save foi alterado nesta etapa. A Fase 14 permanece implementada e verificada automaticamente, sem aceite formal, sem tag `phase-14` e sem envio ao remoto.

### Verificação da 14E

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **359 aprovados** em cada configuração, zero falhas e zero skips.
- Smoke Debug `--frames 180` com diretório isolado: encerramento normal, **186 updates / 180 frames**, recursos de cena descartados 0/0/0. O primeiro intervalo mediu 1.160/154.776 bytes em update/draw; os intervalos posteriores observados registraram 0/0.
- `--scene-cycles 1000` Release: **1000 transições**, encerramento normal com **1.065 updates / 1.049 frames**, recursos 0/0/0 e heap observado de 2.081.784 a 2.561.752 bytes.
- `--profile 1800` Release: encerramento normal com **2.880 updates / 1.800 frames** e recursos 0/0/0. O draw mediu **0 bytes nos quatro cenários**; o update alocou arrays transitórios do BFS ao replanejar. `inactiveUpdates=342`; GC 1/0/0; `managedBytes=3.563.728`; `workingSetBytes=136.290.304`.

| Cenário | Updates/draws | Bytes update/draw | p95 frame (ms) | Máximo (ms) |
|---|---:|---:|---:|---:|
| Diálogo | 273/214 | 40/0 | 16,96 | 1.023,50 |
| Caminhada | 486/328 | 166.472/0 | 17,02 | 1.011,72 |
| Colisão | 82/42 | 0/0 | 33,53 | 1.001,45 |
| Câmera | 162/81 | 110.944/0 | 17,07 | 1.000,66 |

- A primeira tentativa de `--profile 1800` foi descartada: a janela ficou limitada a 1 FPS e o roteiro falhou com `O roteiro do perfil não produziu movimento livre.` A segunda execução completou, mas registrou stalls de cerca de 1 s nos máximos de frame. Os números acima são uma amostra desta máquina e não uma garantia de cadence.
- Não há alegação de zero alocação universal: a referência de 0 bytes vale para o draw e para o caminho estável; o replanejamento BFS aloca arrays transitórios no update.

### Documentação encerrada na 14E

- `README.md`: estado da Fase 14, 359 testes, navegação transitória, invalidação P/X e ressalva de alocações do perfil.
- `docs/ARCHITECTURE.md`: seção de navegação da Fase 14, semântica de restauração e limites de alocação.
- `docs/GAME_DEVELOPMENT_GUIDE.md`: status 14E, API de navegação, comandos e referências de smoke/ciclos/perfil, matriz de limitações e não-promessas.
- `docs/PROGRESS.md` e `docs/DECISIONS.md`: este registro e a decisão D049.

### Checklist manual recomendada para o aceite da Fase 14

Esta checklist não foi executada pelo agente; ela permanece como regressão manual recomendada antes do aceite formal.

1. **Patrulha:** iniciar a demo e observar os greeters do Pátio e do Quarto entre os extremos autorados, com parada perto do jogador e retomada após a resposta. Os corredores atuais são retos por proteção da Fase 11; não espere desvios visuais no conteúdo existente.
2. **P/X:** colocar e remover props fora do corredor protegido; a cena não deve falhar nem deixar NPCs presos. Desvios e replanejamento são exercitados por testes que alteram a grade diretamente, sem enfraquecer a proteção.
3. **Diálogo e pausa:** abordar um NPC, abrir/fechar o diálogo e confirmar que ele não se move durante a resposta e que a barreira de input evita movimento residual.
4. **Save/load e transições:** executar F5/F9 e Tab/portal; a posição do NPC e a rota são transitórias, o save continua na versão 1 e nenhum campo de navegação deve aparecer no JSON.
5. **Regressão visual:** conferir F2/F3/F4, resize, colisão do jogador, targeting do mouse, props/ordenação, áudio, HUD e encerramento com recursos 0/0/0.
6. **Diagnóstico:** esperar alocações transitórias no update quando o BFS replanejar; zero bytes no draw não implica zero no update.

**Encerramento:** a 14E está concluída como regressão e documentação final da fase. A Fase 14 está implementada e verificada automaticamente, mas não foi aceita nem tagueada; a tag `phase-14` não foi criada e nada foi enviado ao remoto. O aceite e a tag dependem de autorização explícita do proprietário.

## Fase 14D implementada — 12/11/2026

A 14D integra a navegação em grade ao patrulhamento dos NPCs. A cena passa a fornecer o `DynamicObstacleGrid`, valida o próximo waypoint antes do movimento e invalida as rotas após P/X. A tag `phase-14` não foi criada e a 14E não foi iniciada.

### Implementado na 14D

- `NpcPatrolNavigator` (jogo): compõe `GridPathfinder`, `GridPathFollower`, `TileCollision` e a fonte de colisão recebida. Planeja sob demanda para o extremo atual da patrulha, valida a célula do próximo waypoint antes de mover e aplica no máximo um segmento cardinal por atualização. Não mantém mapa de colisão paralelo nem altera `DynamicObstacleGrid`.
- `DemoNpc`: substitui o avanço horizontal direto pelo navegador, mantém a pausa para interação/resposta e expõe `InvalidateNavigation`. O snapshot continua sendo somente `EntityState` + `InteractionCount`; rota, orientação e temporizadores são transitórios.
- `DemoScene`: passa `_collisionGrid` aos NPCs e invalida todas as rotas após colocação (P) ou remoção (X) bem-sucedida. A validação de colocação continua rejeitando interseção com a AABB atual do NPC e com o corredor reto de patrulha.
- `NpcPlacementProtection`: extrai a checagem da Fase 11 para uma função pura, preservando exatamente a área protegida e permitindo regressão sem instanciar `Game`/`GraphicsDevice`.
- `MapAssets`: exige origem e `patrolDistance` alinhadas à grade de tiles para que os extremos da patrulha sejam células exatas. Os mapas atuais já satisfazem a condição.
- Save: nenhum campo ou versão foi alterado. Um teste verifica que o JSON de `DemoNpc.State` continua expondo apenas `entity` e `interactionCount`, e que `EntityState` continua com `id`, `x` e `y`.

### Verificação da 14D

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **359 aprovados** em cada configuração, zero falhas e zero skips. Os **38 casos novos** cobrem patrulha reta e reversão, desvio BFS sem diagonais, limite de um segmento por atualização, validação do próximo waypoint, invalidação P/X com adição e remoção, destinos inalcançável/sólido, alinhamento a partir de posição fora do canto do tile, AABB atual bloqueada, determinismo, tamanho de tile configurado, proteção do corredor e schema do save.
- Smoke automatizado `--frames 180` com diretório de save isolado: encerramento normal, **213 updates / 180 frames**, recursos de cena descartados 0/0/0. O intervalo final registrou 0/0 bytes em update/draw, mas o BFS aloca arrays transitórios ao replanejar; não há alegação de zero alocação universal.
- Não foram executados F5/F9 interativos, conferência visual de desvios ou validação manual. Os greeters atuais têm corredor reto de um tile e a proteção da Fase 11 impede P/X dentro dele; por isso o caminho visível da demo continua reto. O replanejamento é exercitado pelos testes com mudanças diretas na grade, sem enfraquecer a proteção.

**Encerramento:** a 14D está implementada e verificada automaticamente. A 14E (regressão completa e documentação final da fase) não foi iniciada; nenhuma tag `phase-14` foi criada e nada foi enviado ao remoto.

## Fase 14C implementada — 12/11/2026

A 14C adiciona somente o seguimento puro de rotas na engine. A integração com `DemoNpc`/`DemoScene`, a validação de colisão durante o movimento e a invalidação por mudanças P/X continuam fora desta etapa.

- `CCChaos.Engine.Navigation.GridPathFollower` copia waypoints ortogonalmente adjacentes e os converte para pixels usando o tamanho de tile configurado. A posição é interpretada como canto superior esquerdo de uma pegada de 1×1 tile.
- `Advance(position, maxDistance)` percorre a rota em um eixo por segmento, consome waypoints ao alcançá-los exatamente e nunca ultrapassa o destino final. O resultado informa posição, movimento total, direção do último eixo, se algum waypoint foi alcançado e se a rota terminou.
- A rota é copiada na construção, então mutações no array original não alteram o seguidor. Waypoints diagonais, repetidos ou com saltos são rejeitados. Posição fora ou além do segmento cardinal atual gera `InvalidOperationException`; distância ou posição não finita/negativa é rejeitada.
- O seguidor não consulta colisão e não decide replanejamento. O chamador deve validar a fonte de colisão e limitar o avanço ao segmento atual antes de aplicar o movimento.

### Verificação da 14C

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **321 aprovados** em cada configuração, zero falhas e zero skips. Os 23 casos novos cobrem rota vazia, avanço parcial, consumo de múltiplos waypoints, curvas, tamanho de tile configurado, quatro direções, entrada inválida, posição fora ou além do segmento, cópia defensiva e estado restante.
- Os testes são puros e não criam `Game`, `GraphicsDevice` ou `SpriteBatch`. Smoke gráfico, perfil, F5/F9 e conferência manual não foram executados nesta etapa porque o seguidor ainda não está integrado ao loop do jogo; não há alegação de zero alocações universais.

**Encerramento:** a 14C está implementada e verificada automaticamente. A integração com NPCs, a validação de colisão no movimento e o replanejamento por P/X pertencem à 14D e não foram iniciados.

## Fase 14B implementada — 12/11/2026

A auditoria 14A foi concluída e aprovada sem alterações de código. A 14B adiciona somente a busca de caminho determinística na engine; não inicia a 14C e não cria a tag `phase-14`.

- `CCChaos.Engine.Navigation.GridPathfinder` executa BFS em quatro direções sobre `ICollisionSource`, com ordem fixa de vizinhos: norte, leste, sul e oeste. Não há diagonais nem cache de traversabilidade entre buscas.
- O resultado usa `GridPathStatus` (`Found`, `AlreadyAtDestination`, `Unreachable`, `InvalidStart`, `InvalidDestination`) e `Point[]` de waypoints. Em `Found`, os pontos começam no primeiro passo após a origem e terminam no destino; falhas retornam waypoints vazios, sem rota parcial.
- A expansão é limitada pelo número de células da grade. Arrays de visitados, pais e fila são transitórios e pertencem a cada busca; obstruções são consultadas na fonte no momento da busca.
- A sobrecarga com pegada aceita somente 1×1 tile; dimensões diferentes são rejeitadas com `NotSupportedException`, e dimensões não positivas com `ArgumentOutOfRangeException`.
- Nenhuma alteração foi feita em `DemoNpc`, `DemoScene`, `DynamicObstacleGrid`, `TileCollision`, `DemoSaveData`, assets ou schema de save. O estado de navegação continua transitório e não foi integrado ao jogo.

### Verificação da 14B

- Builds da solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors` preservado.
- xUnit Debug e Release: **298 aprovados** em cada configuração, zero falhas e zero skips. Os 15 testes novos cobrem caminhos retos, desvio de parede, rotas equivalentes com ordem fixa, origem/destino bloqueados ou fora dos limites, destino inalcançável sem rota parcial, corredor de um tile, inserção/remoção dinâmica, bloqueadores independentes, pegada não suportada, determinismo e preservação do estado de colisão.
- Os testes são puros e não criam `Game`, `GraphicsDevice` ou `SpriteBatch`. Smoke gráfico, perfil, F5/F9 e conferência manual não foram executados nesta etapa porque a pathfinding ainda não está integrada ao loop do jogo; não há alegação de zero alocações universais.

**Encerramento:** a 14B está implementada e verificada automaticamente. A integração com NPCs, o seguimento de rota e a invalidação dinâmica pertencem às etapas seguintes e não foram iniciados.

## Fase 13 aceita e tagueada — 12/11/2026

O proprietário declarou a Fase 13 concluída e autorizou explicitamente a criação da tag anotada `phase-13`. A autorização é do proprietário e não equivale a afirmar que o agente executou a checklist manual: F5/F9 interativos e a validação visual do marcador continuam sem execução registrada pelo agente.

- O commit de aceite contém as etapas 13B–13D, a regressão 13E e os documentos atualizados; a tag `phase-13` aponta para esse commit.
- Builds Debug/Release revalidados em 12/11/2026: 0 warnings e 0 erros; **283 testes aprovados** em cada configuração, 0 falhas e 0 skips.
- Smoke `--frames 180` revalidado em 12/11/2026: 217 updates/180 draws, encerramento normal e recursos de cena 0/0/0.
- O perfil Release de 1800 draws, os ciclos de cena e o round-trip temporal estão registrados na seção 13E abaixo e nos testes automatizados.
- A checklist manual permanece em `docs/PROGRESS.md` como regressão recomendada; ela não foi usada como evidência automatizada.

## Fase 13E — Regressão automatizada — 10/11/2026

Os componentes das etapas 13B–13D foram revalidados como solução. A validação manual interativa não foi realizada pelo agente neste registro; o aceite do proprietário e a tag estão documentados na seção superior de 12/11/2026.

- Solução Debug/Release: builds sem warnings/erros; **283 testes aprovados** em cada configuração.
- Smoke Debug de 180 frames: encerramento normal e recursos de cena 0/0/0. Os intervalos mostraram uma alocação isolada de 40 bytes em update e zeros nos demais intervalos pós-aquecimento observados; não alegar zero alocações universal.
- `--scene-cycles 1000` Release: 1000 transições concluídas, encerramento com recursos 0/0/0. O heap oscilou entre checkpoints com coletas; não há conclusão de ganho ou estabilidade baseada somente nessas leituras.
- `--profile 1800` Release: 1822 updates/1800 draws; quatro cenários com **0 bytes** em update/draw, GC 0/0/0, `inactiveUpdates=0` e recursos 0/0/0. FPS observado 58,39–59,81; o maior frame registrado foi 35,34 ms. É uma amostra desta máquina, não uma garantia de cadence.

| Cenário | Updates/draws | FPS | p95 frame (ms) | Máximo (ms) | Bytes update/draw |
|---|---:|---:|---:|---:|---:|
| Diálogo | 182/182 | 59,80 | 17,03 | 20,81 | 0/0 |
| Movimento | 324/323 | 59,62 | 17,43 | 31,76 | 0/0 |
| Colisão | 82/81 | 59,81 | 17,04 | 18,08 | 0/0 |
| Câmera | 81/79 | 58,39 | 19,41 | 35,34 | 0/0 |

O pico de 35,34 ms não teve causa isolada; não foi observado aumento de alocações estáveis ou GC nos trechos medidos.

- Save v1 foi exercitado com fixtures antigos, round-trip do `SimulationClockState` e `LastProcessedWorldTicks`, estado multiárea, rejeição de tempo/cursor inválidos e JSON corrompido, em diretórios temporários. O caminho F5/F9 da janela não foi executado interativamente.
- A fronteira diagnóstica e o marcador por área foram verificados por testes e smoke; a exibição visual do rodapé e a sequência completa de navegação/save/restart permanecem como conferência manual recomendada, sem execução registrada pelo agente.

### Checklist manual para o aceite da Fase 13

1. **Clock:** iniciar a demo e observar a notificação após uma hora simulada; o ritmo configurado é dez minutos simulados por sete segundos reais.
2. **Pausa:** abrir/avançar diálogo antes de uma fronteira; o mundo/clock deve pausar enquanto UI e diálogo continuam. Após fechar, a barreira de liberação deve impedir avanço até soltar as ações.
3. **Transições:** alternar Courtyard/Room antes e depois do marco; o tempo global não reinicia na troca de cena.
4. **Progressão inativa:** sair do Courtyard antes de duas horas simuladas, deixar o tempo avançar no Room e voltar. O status do Pátio deve mostrar o marcador avançado; sair e voltar sem novo tempo não deve repetir a mudança.
5. **Save/load:** no diretório isolado (`--save-directory /tmp/ccchaos-phase13-manual-save`), avançar tempo e estado, F5, alterar a área/estado, então F9 ou reiniciar. Conferir relógio, objetos e marcador por área. Também testar uma save v1 antiga sem campos temporais, que deve começar em zero.
6. **Regressão visual/gameplay:** conferir movimento/animação, P/X, NPC/diálogo, targeting do mouse, UI, resize/câmera, colisão e transições; nenhum recurso de cena deve sobreviver ao encerramento.

O perfil Release de 1800 frames foi concluído com os resultados acima. O proprietário autorizou o aceite e a tag `phase-13` em 12/11/2026; a checklist acima permanece como regressão manual recomendada, sem alegar que o agente a executou.

## Fase 13D implementada — 10/11/2026

Stage 13C foi implementada e verificada. A 13D acrescenta persistência temporal mínima e reconciliação sob demanda de uma área, sem autosave, calendário ou simulação de áreas descarregadas.

- `SimulationClockState` é gravado em `DemoSaveData.WorldTime`, incluindo ticks, taxa e resto de conversão. O envelope permanece na versão 1; saves antigos sem `worldTime` recebem zero e taxa atual por inicialização compatível.
- `AreaWorldState.LastProcessedWorldTicks` guarda o limite temporal já processado pela área, dentro do `WorldState` existente. `AreaSaveData` persiste o cursor e inclui áreas com objetos ou progresso temporal.
- `DemoTemporalProgression` contém a regra de demonstração: o marcador do Pátio muda uma vez após duas horas simuladas. Só a área ativa é reconciliada; ao voltar para ela, o estado é atualizado e mostrado no rodapé. Entradas repetidas sem avanço não repetem o efeito.
- F5 salva tempo e estado multiárea no mesmo slot existente; F9/startup valida o DTO inteiro, prepara `WorldState` e clock candidatos e só então solicita a transição e troca o estado da sessão. O scheduler é recriado a partir do clock; callbacks não são salvos.
- Saves v1 antigos sem `worldTime` e sem `lastProcessedWorldTicks` carregam com valores zero. Dados temporais negativos, taxa/remainder incompatíveis e cursor de área à frente do clock são rejeitados antes de substituir a sessão.

### Verificação da 13D

- Builds da solução Debug e Release: **0 warnings e 0 erros**.
- xUnit Debug e Release: **283 aprovados**, zero falhas/skips. Testes novos cobrem fixture legado da `DemoSaveData`, round-trip através de `JsonSaveStore`, restauração do clock/áreas, tempo inválido, JSON corrompido, reconciliação de área inativa e idempotência.
- Smoke Debug de 180 frames: encerramento normal e recursos de cena 0/0/0. As amostras incluíram um intervalo com 40 bytes em update e os demais intervalos pós-aquecimento observados registraram zero; não se afirma zero alocações em todo o smoke.
- Os testes salvaram e reconstruíram DTOs em store temporário, sem tocar o save pessoal. Não executei a sequência F5/F9 interativamente nem conferi visualmente o rodapé.
- `--scene-cycles 1000`: mil transições concluídas após aquecimento; encerramento com recursos 0/0/0. O heap reportado variou durante o processo e não é usado aqui como alegação de tendência ou ganho.
- O perfil Release de 1800 frames continua inconclusivo, conforme registrado na 13B.

**Encerramento:** 13D está implementada e verificada automaticamente; não iniciei 13E. O round-trip foi exercitado com o DTO/store real e reconstrução de um novo estado, mas não executei F5/F9 interativamente nem reiniciei a aplicação gráfica. A validação manual e a regressão integrada final permanecem para a etapa 13E.

## Fase 13C implementada — 10/11/2026

Stage 13B estava implementada e aprovada antes desta etapa. A 13C acrescenta somente observabilidade de fronteiras e agendamento one-shot; não iniciei a 13D.

- `SimulationScheduler` agenda callbacks runtime com vencimento futuro, ordena por tick e sequência de registro, e processa o intervalo `(anterior, atual]`, inclusive quando o update aterrissa exatamente no vencimento.
- O scheduler processa no máximo 256 eventos por chamada e limita a 4096 eventos pendentes. O retorno sinaliza backlog sem descartar eventos. Callbacks são removidos antes de executar; exceções propagam e eventos posteriores permanecem na fila.
- `DemoGame` agenda uma única fronteira após uma hora simulada (aproximadamente 42 segundos reais na taxa 600/7). Ao cruzá-la, muda um flag transitório e chama a notificação do jogo. O código e o smoke produziram a mensagem uma vez; não observei manualmente a apresentação visual no rodapé.
- Não há calendário/dia, recorrência, cancelamento, serialização de callbacks, save temporal, evento de sono ou progressão em área inativa. O estado do marcador não é persistido.

### Verificação da 13C

- Builds da solução Debug e Release: **0 warnings e 0 erros**.
- xUnit Debug e Release: **270 aprovados**, zero falhas/skips (9 novos testes do scheduler).
- Smoke Debug de 180 frames: encerramento normal e recursos 0/0/0.
- Execução de 2700 draws: evento diagnóstico apareceu uma vez no log; encerramento normal com recursos 0/0/0. MonoGame executou 7297 updates fixos, demonstrando que o clock acompanha updates, não draws.
- Os testes cobrem limite exato, eventos múltiplos e simultâneos, reconsulta sem repetição, salto grande, backlog limitado, ordem estável, entrada inválida, pausa e propagação de exceções.

**Encerramento:** 13C está implementada e verificada; não iniciei 13D. O perfil Release de 1800 frames segue inconclusivo conforme registrado na 13B.

## Fase 13B implementada — 10/11/2026

Stage 13A foi read-only e concluiu que não havia bloqueio crítico da Fase 12. O proprietário autorizou a 13B. A implementação fica restrita ao clock autoritativo; não inclui scheduler, calendário, persistência de save ou progressão inativa.

- `SimulationClock` guarda ticks inteiros de `TimeSpan`, usa razão racional configurável, preserva o resto e rejeita tempo negativo, taxas inválidas, snapshots incompatíveis e overflow sem mutação parcial.
- `DemoGame` possui o clock pela duração da sessão e o avança uma vez junto do `SceneManager.Update`. A taxa usada na demo é 600/7 (dez minutos simulados por sete segundos); não há dependência de `Draw` nem reset em transições de cena.
- O gate de diálogo pausa o clock durante o bloqueio de gameplay sem interromper UI/renderização. A política de foco não mudou: como antes, quando MonoGame atualiza a janela inativa, o mundo também pode receber updates.
- Snapshot serializável contém ticks, taxa e resto fracionário. Não foi integrado ao save nesta etapa; `DemoSaveData` e a versão do slot permanecem inalterados.

### Verificação da 13B

- Builds da solução Debug e Release: **0 warnings e 0 erros**.
- xUnit Debug e Release: **261 aprovados**, zero falhas/skips (17 novos casos/instâncias do clock).
- Smoke Debug de 180 frames: encerramento normal, recursos de cena 0/0/0 e 0 bytes nos trechos estáveis de update/draw.
- `git diff --check` e status conferidos; nenhum dado de save pessoal foi acessado ou modificado.

**Encerramento:** 13B está implementada e verificada; não iniciei 13C. Uma tentativa do perfil Release de 1800 frames não terminou nem gerou relatório após mais de quatro minutos; o processo foi encerrado, portanto o perfil do clock permanece inconclusivo.

## Fase 12 implementada e aceita — 10/11/2026

As etapas 12A–12E implementam a infraestrutura de ações contextuais, targeting espacial e integração mínima na demo. O proprietário confirmou a Fase 12 e autorizou sua tag anotada `phase-12`, atualmente em `005fa43`. A confirmação explícita registrada sobre interação manual foi a inspeção básica por mouse; isso não afirma que cada item da checklist tenha sido reproduzido independentemente nesta auditoria.

### Implementado

- `PresentationLayout` e `Camera2D` convertem coordenadas de cursor da janela para o mundo sem divergência com o desenho, rejeitando letterboxing, bordas e posições fora do mapa.
- `TargetResolver` resolve alvos por direção ou cursor na área ativa; tile, entidade e objeto colocado mantêm candidatos separados. Alcance, direção cardinal e desempates são determinísticos. A identidade retornada pelos caminhos direcional e cursor é coberta por teste.
- `CompositeInputSource` une teclado e mouse antes do rastreamento de bordas. Entrada é bloqueada até a liberação completa após foco/resize; diálogo e regiões de UI consomem ações de gameplay.
- P/X conservam suas validações e mutações autoritativas existentes. A inspeção pelo clique esquerdo é não mutável, mostra tile/IDs no rodapé e não mantém referências após troca de cena. O texto de inspeção é cacheado no clique, evitando formatação por frame.
- Save continua sem migração; `WorldState`/`AreaWorldState` permanecem autoritativos. Props Tiled e seus bloqueadores estáticos continuam não removíveis. Nenhum sistema de farming, mining, combate ou inventário foi adicionado.

### Evidências automatizadas

- Solução Debug e Release: **0 warnings e 0 erros**, com `TreatWarningsAsErrors`.
- xUnit Debug e Release: **244 aprovados**, zero falhas/skips. A cobertura inclui limites/escala/câmera, letterboxing, range inválido, resolução determinística, identidade direcional/cursor, bordas de input, supressão modal, estado de mundo, colisão, round-trip de `PlacedObjectState` e contratos genéricos de save.
- Smoke Debug de 180 frames: saída normal e descarte 0/0/0.
- Perfil Release de 1800 draws: 1826 updates/1800 draws; **0 bytes em update/draw nas quatro janelas estáveis**, GC 0/0/0 e recursos descartados 0/0/0.
- `--scene-cycles 1000`: 1000 transições concluídas; heap observado de 2.541.600 a 2.546.512 bytes, sem crescimento contínuo; recursos 0/0/0 no encerramento.
- A suíte e o perfil não simulam cliques reais nem executam `DemoSaveData` por F5/F9 interativamente. A checklist abaixo serve como regressão manual recomendada; não foi usada como evidência automatizada. O schema de save não mudou.

### Checklist manual de regressão

Execute a demo com um diretório de save isolado (`--save-directory /tmp/ccchaos-phase12-manual-save`) e confira:

1. **Alvo direcional:** mover o personagem, observar a prioridade cardinal em movimento diagonal e pressionar P/X uma vez; alvo válido coloca/remove o objeto esperado sem repetição por tecla mantida.
2. **Seleção por mouse:** o proprietário confirmou que a ação básica de inspecionar funciona. Para ampliar a regressão, clicar em NPC e objeto runtime dentro do alcance, verificando tile/IDs e que tiles vazios ou fora do alcance não selecionam outro objeto.
3. **Coordenadas mundo/tela:** mover a câmera com F4 e selecionar alvos conhecidos; o tile/ID deve acompanhar a posição desenhada, sem deslocamento de câmera.
4. **Resize/letterboxing:** redimensionar a janela (por exemplo, 803×487), alternar F2 entre escala inteira e `fit`, e confirmar que barras/cliques fora da viewport não selecionam.
5. **P/X e integridade:** confirmar colocação inválida bloqueada, remoção somente de objeto runtime, colisão/renderização imediatas e que prop autorado no Tiled permanece intacto.
6. **Diálogo e UI:** clicar/segurar ações durante diálogo e sobre HUD/rodapé; nada deve interagir com o mundo. Após fechar modal, gameplay só retorna depois de soltar as ações mantidas.
7. **Transições:** selecionar alvo, atravessar portal ou usar Tab, e confirmar que a seleção antiga não aparece e que a área nova resolve seus próprios alvos.
8. **Save/load:** com o diretório isolado, criar objetos nas duas áreas, salvar com F5, alterar estado, carregar com F9 e conferir restauração, colisão e renderização; também confirmar que a versão do save permanece compatível.

## Aceite da Fase 11 — 08/11/2026

Sessão de 08/11/2026. Modo: decisão do proprietário e registro documental. O proprietário **confirmou que a Fase 11 está testada e funcionando** ("Tudo testado e funcionando. Continue"). A decisão está registrada em D038.

- A tag `phase-11` é criada no commit deste registro. O aceite cobre:
  - Abstração e composição de colisão (`ICollisionSource`, `DynamicObstacleGrid`, extensão de `TileCollision`).
  - Colocação e remoção de objetos em tempo de execução via teclas P e X com validação atômica e estrita.
  - Atualização imediata de colisão dinâmica e ordenação de profundidade sem corromper o terreno estático do mapa Tiled.
  - Diferimento seguro da remoção de props autorados.
  - Persistência multi-área isolada através de `WorldState` e `AreaWorldState` com IDs estáveis e determinação da sequência.
  - Persistência em disco via `DemoSaveData` (versão 1 estendida com `Areas`), validação estrita de integridade e compatibilidade retroativa total com saves de fases anteriores.
  - Zero alocações por frame em estado estável (`Array.Sort` em fatia com `IComparable<DrawItem>`), verificado em benchmarks de 1800 frames e 1000 transições de cenas.
- Na data deste registro, a próxima fase aguardava um prompt revisado individualmente; a Fase 12 posterior está documentada no topo deste arquivo.

## Fase 11 implementada (Mundos Mutáveis e Objetos Persistentes) — 08/11/2026

Sessão de 08/11/2026. Modo: implementação incremental da Fase 11 cobrindo os Estágios 11A, 11B, 11C, 11D e 11E. Conforme a regra de governança, a tag `phase-11` **não foi criada**, aguardando verificação e aprovação do proprietário.

### Implementado na Fase 11

- **Engine (`CCChaos.Engine.Collision`):**
  - `ICollisionSource`: interface desacoplada expondo `TileSize`, `PixelSize` e `IsSolid(int column, int row)`. Implementada por `TileMap` e `DynamicObstacleGrid`.
  - `TileCollision`: métodos estendidos para operar sobre `ICollisionSource`, preservando sobrecargas originais de `TileMap`.
  - `DynamicObstacleGrid`: decorador de colisão dinâmica com contagem de bloqueadores independentes por célula (`int[] _dynamicBlockers`), permitindo adicionar e remover obstáculos sem desobstruir terreno permanente ou bloqueadores sobrepostos. Fornece `IsSolid`, `IsOccupied`, `CanPlace`, `AddObstacle`, `RemoveObstacle` e `ClearDynamicObstacles`.
- **Engine (`CCChaos.Engine.World`):**
  - `PlacedObjectState`: DTO imutável puro contendo `Id`, `DefinitionId`, `TileX` e `TileY`.
  - `AreaWorldState`: gerenciador persistente por área indexando objetos por ID e por posição `Point`. Gera IDs estáveis (`placed.{AreaId}.{X}.{Y}.{Seq}`) e previne colisões de identificadores em restaurações.
  - `WorldState`: repositório raiz multi-área de propriedade do jogo.
- **Jogo (`CCChaos.Game`):**
  - `DemoCharacter`: rastreia `FacingDirection` (`Point`) baseando-se na direção de movimento e aceita `ICollisionSource` em `Move`.
  - `DemoAction`: adicionadas as ações `PlaceObject` (P) e `RemoveObject` (X), com bindings em `settings.json` e atualização do texto de instruções.
  - `MapAssets`: expõe `Spawns` de forma somente leitura para proteção de áreas de surgimento.
  - `DemoScene`:
    - Constrói `DynamicObstacleGrid` sobre o mapa base e hidrata com os objetos da `AreaWorldState`.
    - Validação atômica ao colocar objetos: limites, colisão do terreno base, ocupação dinâmica, AABB do jogador (evita prender o personagem), AABBs e corredores de patrulha de NPCs, portais de transição e spawns protegidos.
    - Atualização imediata de colisão dinâmica e do buffer de desenho ordenado.
    - Buffer de desenho dinâmico com crescimento controlado (`Array.Resize`) e ordenação da fatia ativa com `Array.Sort(_drawOrder, 0, _drawCount)` e `IComparable<DrawItem>`, mantendo zero alocações por frame em estado estável.
    - Diferimento seguro da remoção de props autorados para proteger o terreno permanente do mapa.
  - `DemoSaveData` & `DemoGame`:
    - Adicionada propriedade opcional `Areas` (versão 1), mantendo compatibilidade retroativa total com saves da Fase 10.
    - Validação minuciosa de objetos salvos contra mapas, definições de props, limites, colisão estática, sobreposições mútuas e colisão com a posição salva do jogador.
    - Restauração atômica do `WorldState` e reconstrução completa de cenas ao carregar.

### Evidências executadas

- **Builds Debug e Release:** compilação limpa, **zero warnings e zero erros**, `TreatWarningsAsErrors` estritamente preservado.
- **Testes xUnit:** **201 passaram** em Debug e Release (25 testes novos: 12 em `DynamicObstacleGridTests` e 13 em `WorldStateTests`), zero falhas, zero skips.
- **Smoke gráfico:** `--frames 180`, saída 0, 185 updates / 180 draws, recursos descartados 0/0/0, **0 bytes alocados em estado estável**.
- **Perfil Release (`--profile 1800`):** 1816 updates / 1800 draws, código 0. **Zero alocações** em update e draw em todos os 4 cenários (diálogo, caminhada, colisão, câmera); GC 0/0/0; recursos descartados 0/0/0.
- **Regressão de ciclo de cenas (`--scene-cycles 1000`):** 1000 trocas completadas, saída 0, heap estável (2.520.776 B a 2.525.688 B), recursos descartados 0/0/0.

### Conferência manual recomendada para o proprietário

Executar a demo interativamente:
```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```
1. **Colocar objeto (P):** posicionar o personagem voltado para uma célula livre e pressionar `P`. Uma árvore será imediatamente colocada à frente do jogador.
2. **Colisão imediata:** tentar andar em direção à árvore colocada. O movimento é imediatamente bloqueado pelo footprint de 1 tile.
3. **Ordenação imediata de profundidade:** caminhar logo acima da copa da árvore colocada (o personagem fica atrás da copa) e caminhar logo abaixo da base (o personagem fica na frente da base).
4. **Remover objeto (X):** posicionar o personagem de frente para a árvore colocada e pressionar `X`. A árvore é removida, sua renderização cessa e a colisão é imediatamente liberada, permitindo andar sobre o tile.
5. **Tentativa de remover prop autorado:** posicionar o personagem de frente para a árvore original do mapa e pressionar `X`. A árvore NÃO é removida e a colisão permanente permanece intacta (remoção de props autorados diferida com segurança).
6. **Persistência multi-área (Tab):** colocar uma árvore no Pátio, pressionar `Tab` para ir para a Sala de Teste, colocar uma árvore na Sala de Teste, e pressionar `Tab` para retornar ao Pátio. A árvore do Pátio permanece lá com colisão e ordenação corretas. Retornar à Sala de Teste e verificar que a sua árvore também permanece intacta.
7. **Persistência de Save/Load (F5/F9):** colocar árvores em ambas as áreas, pressionar `F5` para salvar. Mover-se ou fechar o jogo, reabrir a demo e pressionar `F9` (ou reiniciar o jogo). As árvores em ambas as áreas são totalmente restauradas com colisão e renderização perfeitas.

## Aceite da Fase 10 e autorização da Fase 11 — 08/11/2026

Sessão de 08/11/2026. Modo: decisão do proprietário e registro documental. O proprietário **confirmou que a Fase 10 está testada e funcionando** e **autorizou a continuidade para a Fase 11 (Mundos Mutáveis e Objetos Persistentes)**. A decisão está registrada em D036.

- A tag `phase-10` é criada no commit deste registro. O aceite cobre a ordenação determinística de profundidade por Y dos pés (`FeetY`), desempate ordinal estável (`Id`, `PartIndex`, `Sequence`), props altos com footprint separado da área visual (`Props.png`, `props.json`, árvore 16×48), oclusão estática/dinâmica e ausência de alocações por frame no desenho.
- A Fase 11 está autorizada com o escopo: separação conceitual e estrutural entre dados autorados de mapa, runtime de mundo e estado persistente; colocação e remoção de objetos com identidades estáveis; consultas de ocupação de células e atualização dinâmica de colisão; persistência entre transições de cena e reinicializações de aplicação (save/load) sem corrupção das definições de mapa.

## Fase 10 implementada — 08/11/2026

Sessão de 08/11/2026. Modo: implementação incremental da Fase 10 autorizada em D034, com testes reais, perfil, smoke e publicação. Nenhuma fase posterior foi implementada; a tag `phase-10` **não foi criada**, aguardando verificação visual do proprietário conforme o plano.

### Implementado na Fase 10

- **Engine (`CCChaos.Engine.Rendering`):**
  - `DepthSortKey`: chave de profundidade por `FeetY`, `Id` (string ordinal), `PartIndex` e `Sequence`. Implementa `IComparable<DepthSortKey>`, `IEquatable<DepthSortKey>` e operadores `<, <=, >, >=, ==, !=`. Rejeita valores não finitos ou negativos de parte/sequência.
  - `DepthSort`: comparação pura e determinística `Compare(in DepthSortKey left, in DepthSortKey right)` sem dependências externas.
- **Jogo (`CCChaos.Game`):**
  - Asset original `Content/Textures/Props.png` (16×48, árvore de diagnóstico original criada para esta fase) e processado via MGCB em `Props.xnb`.
  - `props.json`: define o prop `tree` com recorte 16×48 e footprint 16×16 na base (`VisualOffset = (0, -32)`).
  - `PropAssets`: carrega a textura de props e suas definições tipadas, validando dimensões e recortes.
  - `MapAssets`: interpreta objetos Tiled de type `prop`, validando que sejam retângulos alinhados à grade, contidos no mapa, com área visual válida e cujo footprint esteja integralmente marcado como sólido na camada de colisão.
  - `DemoScene`: unifica o desenho de jogador, NPCs e props em um único buffer pré-alocado `DrawItem[] _drawOrder`, com chave atualizada a cada frame e ordenado com `DepthSort.Compare`, sem alocações por frame.
  - Mapas: árvore adicionada em `Courtyard.tmj` (x=208, y=160) e em `Room.tmj` (x=368, y=208), com footprint sólido na camada `Obstacles`. O posicionamento no pátio permite passagem livre nas quatro direções (atrás da copa e na frente da base) e não obstrui o roteiro do perfil da Fase 9.

### Evidências executadas

- **Builds Debug e Release:** compilação limpa, **zero warnings e zero erros**, `TreatWarningsAsErrors` preservado.
- **Testes xUnit:** **176 passaram** em Debug e Release (7 testes novos de `DepthSortKey` e `DepthSort`), zero falhas, zero skips. Nenhum teste cria Game/device/áudio.
- **Smoke gráfico:** `--frames 180 --save-directory /tmp/ccchaos-phase10-smoke-save`, saída 0, 199 updates / 180 draws, recursos descartados 0/0/0, 0 bytes alocados em estado estável.
- **Perfil Release (`--profile 1800`):** 1816 updates / 1800 draws, código 0. Zero alocações em update e draw nos 4 cenários (diálogo, caminhada, colisão, câmera); GC 0/0/0; recursos descartados 0/0/0.
- **Regressão de ciclo de cenas (`--scene-cycles 1000`):** 1000 trocas completadas, saída 0, recursos descartados 0/0/0.
- **Publicação:** `scripts/publish.sh` validado com sucesso para `linux-x64` e `win-x64`. Smoke da versão publicada Linux executou com código 0 e recursos descartados 0/0/0.

### Conferência manual recomendada para o proprietário

Executar a demo interativamente:
```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```
1. **Passagem por trás da árvore:** mover o personagem até a posição acima do tronco (ex.: Y ≈ 140–150 na coluna X ≈ 208). O personagem deve ficar visualmente atrás da copa da árvore (a copa oclui o corpo do personagem).
2. **Passagem na frente da árvore:** mover o personagem para logo abaixo da base (ex.: Y ≈ 176–190 na coluna X ≈ 208). O personagem deve ficar visualmente na frente do tronco (o personagem oclui a base da árvore).
3. **Colisão:** tentar andar diretamente sobre a base (X=208, Y=160). O movimento deve ser bloqueado pelo footprint sólido.
4. **Oclusão estática (Foreground):** caminhar sob os beirais/overhangs do mapa (ex.: X=192–224, Y=176). A camada foreground continua ocluindo o personagem e props.

## Aceite da Fase 9 com limitação Windows — 08/11/2026

Sessão de 08/11/2026. Modo: decisão do proprietário e registro documental; nenhuma implementação nova nesta etapa. O proprietário **aceitou a Fase 9 com a limitação Windows documentada** e **autorizou explicitamente o escopo mínimo da Fase 10** proposto na auditoria. A decisão está registrada em D034.

- A tag `phase-9` é criada no commit deste registro. O aceite cobre o que foi realmente verificado: builds/testes Debug e Release, perfis Linux e da pasta publicada, smoke publicado, inspeção de manifestos/avisos e o pacote `win-x64` apenas como build/cross-publish.
- Execução Windows, janela/DPI/driver, áudio, save e descarte naquele OS **não foram realizados e não são alegados**. A checklist do README permanece como validação futura recomendada, mas não bloqueia mais o aceite.
- A Fase 10 está autorizada com o escopo mínimo: ordenação determinística de profundidade, um sprite alto/multi-tile de prova, oclusão por foreground, testes puros, smoke e checklist visual. Sem ECS, física, shader, render graph, dependência nova ou Android.
- A Fase 10 não recebe a tag `phase-10` antes da verificação visual do proprietário; o trabalho deve parar antes da Fase 11.

## Auditoria de compatibilidade com o Plano 3.0 — 08/11/2026

Sessão de 08/11/2026. Modo: inspeção do repositório, leitura de fontes/documentação, builds/testes reais e smoke gráfico; nenhuma fase nova foi implementada. O estado de partida é o commit `b9833ff`, árvore limpa e tags `phase-0` a `phase-8`; a Fase 9 continuava sem tag/aceite (decisão posterior registrada no topo). O Plano 3.0 consolidado foi adotado e substitui a proposta anterior de um segundo jogo consumidor.

### Evidência executada

- SDK real 10.0.403/runtime 10.0.14; MonoGame 3.8.6; nenhuma dependência nova.
- Builds Debug e Release da solução: **zero warnings/erros**, `TreatWarningsAsErrors` mantido. Logs `/tmp/ccchaos-plan3-audit-build-{debug,release}.log`.
- xUnit em Debug e Release: **169 passaram**, zero falhas/skips; nenhum teste cria Game/device/áudio. Logs `/tmp/ccchaos-plan3-audit-test-{debug,release}.log`.
- Smoke gráfico real: `--frames 180 --save-directory /tmp/ccchaos-plan3-audit-save`, saída 0; **213 updates/180 draws**, cenas/texturas/entidades 1/1/2 e 0/0/0 no descarte, 0 bytes nos trechos medidos. Log `/tmp/ccchaos-plan3-audit-smoke.log`.

### Resultado

- **Fronteiras:** `CCChaos.Engine` não referencia `CCChaos.Game`; o jogo consome somente API pública; MonoGame continua responsável por lifecycle, timing, device, SpriteBatch, Content, input, áudio e matemática. Nenhuma duplicação de framework foi encontrada.
- **Fases 0–8:** os sistemas aceitos permanecem compatíveis com os requisitos gerais do Plano 3.0. Persistência versionada/atômica, subset Tiled estrito, entidades por composição, input por ações, diálogo modal e separação engine/jogo continuam válidos. As ausências de mundo persistente multiárea, relógio de simulação, pipeline genérico de ações, navegação, UI de slots e validação headless correspondem às fases 11–16 e não são regressões da fundação.
- **Fase 9:** implementação e evidência de perfil/publicação existem; a execução Windows e a conferência manual do proprietário continuam pendentes. O Plano 3.0 admite validação Windows "where possible"; portanto a lacuna é de aceite humano, não de código já conhecido. A decisão posterior do proprietário (aceite com limitação) está no topo e em D034.
- **Fase 10:** a lacuna real é de renderização avançada. A demo ordena personagens por Y dos pés + ID e usa passes Background/World/Foreground, mas a ordenação é local ao jogo; não há sprite alto/multi-tile de objeto nem um caso que prove personagem atrás/na frente de um objeto alto. O alvo da Fase 10 não está implementado.
- **Riscos para a Fase 10:** separar bounds visuais, colisão e oclusão; manter o renderer/SpriteBatch atuais; não introduzir sorting instável, shader, render graph, ECS ou dependência nova; preservar as fases 1–9 e o save atual.

### Proposta para a Fase 10 (aguardando autorização)

1. Introduzir na engine apenas uma estrutura pequena de ordenação determinística de sprites de mundo por Y dos pés e desempate estável (ID + parte), reutilizando `SpriteBatch`/`SpriteRenderer`; sem novo backend, shader ou render graph.
2. Provar composição multi-tile com um objeto alto original (por exemplo, árvore 16×48) desenhado como frame regular ou partes com a mesma chave de profundidade; colisão restrita ao footprint, distinta da área visual.
3. Colocar personagens e objetos altos no mesmo fluxo ordenado; manter as camadas de tiles Background/World/Foreground e usar o foreground/parte superior para oclusão quando o personagem estiver atrás.
4. Testes determinísticos de ordenação/empate e geometria; smoke gráfico e checklist visual de "atrás/na frente"; atualizar os quatro documentos e os avisos de assets.
5. Não implementar mundo persistente, relógio, navegação, ferramentas ou inventário nesta fase.

**Aceite proposto:** personagens passam corretamente na frente e atrás de objetos altos, a ordem é determinística inclusive em empates, a composição multi-tile não altera colisão/ocupação, e as fases anteriores continuam com build/testes/smoke sem regressão. A aprovação do escopo e a decisão sobre a pendência da Fase 9 eram do proprietário; ambas foram respondidas e estão no topo e em D034.

## Fase 9 preparada — aceita com limitação Windows em 08/11/2026

Sessão de 02/11/2026. Modo: edição do repositório e execução real de comandos. O proprietário confirmou todos os testes e funcionamento da Fase 8 e autorizou continuar. Aceite registrado em `e80d6d0`, tag `phase-8`; implementação de áudio/save em `31a3b16`. A Fase 9 possui perfil e publicação no checkpoint `a7fbd65`. O proprietário adiou a conferência manual e autorizou continuar; depois escolheu definir o próximo marco da engine. Na sessão de 08/11/2026, aceitou a Fase 9 **com a limitação Windows documentada**, sem alegar execução naquele OS; o registro e a tag `phase-9` estão no topo deste documento e em D034.

## Histórico e ambiente

- Fases aceitas: phase-0 `ec69179`, phase-1 `9fa0db9`, phase-2 `a238c01`, phase-3 `e2abbe4`, phase-4 `7b4b39f`, phase-5 `2540f50`, phase-6 `51866a6`, phase-7 `0172421`, phase-8 `e80d6d0`, phase-9 no commit do aceite de 08/11/2026 (limitação Windows documentada), phase-10 `43976cd586692d5a499b8769abd8fd2b169830f1`, phase-11 `cbbed2177ae6dc9f4c6547f00227ba976cb7cf1a`, phase-12 `005fa43127ca3fd6f35752d6cde9b92251f111b8`, phase-13 `e8b9639a1e92c889a2b8a0baebc28aab96a2bed0`, phase-14 `7bbf1812a0e3db233010badfc57c9fe2c071be80`, phase-15 `3d982df9aa0c38f0b22ef6d4f41b7c1d80ae04b4`, phase-16 `22701cf1293a096d8e7cc0cd4a68cff720706ab6`.
- .NET SDK oficial 10.0.403/runtime 10.0.14 em `~/.local/share/ccchaos/dotnet`; global.json sem roll-forward. SDK do sistema 10.0.111/runtime 10.0.11 exige GLIBC_2.44 e foi preservado. Usar exports abaixo. MonoGame 3.8.6, xUnit v3 4.0.2, MTP 2.5.1 mantidos.
- Referência: Manjaro/i5-3330, aproximadamente 3,71 GiB utilizáveis, Intel HD Graphics 2500/i915, Mesa 26.1.1/OpenGL 4.2; Wayland com janela X11/XWayland. Levantamento detalhado em ARCHITECTURE.md. VS Code Microsoft nativo ao lado do Flatpak aprovado; debug interativo, Tiled e Android não executados pelo agente. Sem remote/provedor CI configurado.
- Nenhuma dependência nova, atualização de pacote, shader, workload, pooling, threading ou mudança de timestep. Runtime packs oficiais .NET 10.0.14 dos dois RIDs foram baixados no restore para self-contained; versão conferida nos BundledVersions.props do SDK e runtimeconfig das publicações.

## Implementado na Fase 9

- `DemoPerformanceRun`, somente no jogo, implementa a fonte de ações existente. --profile N aceita 1800–36000 draws, exclusivo com --frames/--scene-cycles. Ignora teclado e saves locais; não grava. Roteiro de 1200 polls alterna área, conversa, movimento, contato com parede, câmera livre e retorno. Valida movimento/contato reais, diálogo aberto, câmera e contadores de recursos. Dados/defaults alterados podem exigir adaptar o roteiro; não é um benchmark genérico.
- Janelas estáveis excluem eventos/aquecimento (diálogo 140–230, movimento 270–350/390–470, colisão 560–600, câmera 750–830). Cronômetros/alocações existentes reutilizados; buffers de intervalos por cenário são alocados antes do jogo. Relatório após Dispose calcula média, p95 nearest-rank e máximo, separa FPS/UPS, CPU e bytes. GC/memória são capturados antes da formatação final; memória inclui buffers retidos e não força coleta. Interromper antes do limite retorna 1; argumentos inválidos, 2.
- Release usa Optimize/Deterministic do SDK. scripts/publish.sh produz linux-x64 e win-x64 self-contained, runtime fixado 10.0.14, sem trimming/single-file/AOT/ReadyToRun, mantendo JIT/tiered defaults medidos. Exige saída nova e não remove diretórios. Manifestos SHA-256 ordenam caminhos relativos e ficam fora das pastas publicadas. Nenhuma promessa de hashes iguais entre commits distintos: versão informativa inclui SourceRevisionId.
- Content/Data/README e DEPENDENCY-NOTICES.txt acompanham cada pacote. Avisos originais de MonoGame, SDL, NVorbis e OpenAL Soft, inclusive LGPL v2 e referência ao commit da fonte usada, foram preservados. O SDK não copiou automaticamente LICENSE.TXT/THIRD-PARTY-NOTICES.TXT do runtime pack nesta versão; script consulta NuGetPackageRoot e copia como DOTNET-LICENSE.txt/DOTNET-NOTICES.txt. Avisos da fonte continuam no README, sem alteração de TTF.
- Plano Android em ARCHITECTURE.md: projeto/Activity próprios, recompilar fontes contra pacote Android, input touch/gamepad, métricas físicas/área útil/rotação, storage privado, JSON por streams de assets, XNB para o target, lifecycle/surface loss e linker/reflection. As três seams existem; loaders da demo ainda usam paths desktop e precisam de abertura compatível com assets no host móvel. Nenhum projeto ou abstração móvel antecipada. D028–D030 registradas.

## Verificações reais

- Builds Debug/Release: **zero warnings/erros**, TreatWarningsAsErrors mantido. xUnit em ambos: **164 passaram**, zero falhas/skips; engine/lógica anteriores preservadas. Nenhum teste xUnit cria Game/device/áudio. O novo diagnóstico pertence ao jogo e verifica seus invariantes no runtime gráfico.
- --profile 0, 1799 e 36001 retornaram 2; combinar --profile/--frames retornou 2. Script recusou saída existente com código 2 antes de publicar, preservando-a. Bash -n e formatação/diff conferidos.
- Perfil Release de **3600 draws/3654 updates**, saída 0, sem debugger nem outra prova gráfica simultânea. Contadores conferidos durante todos os updates, 0/0/0 no descarte. Janelas medidas abaixo; não incluir eventos/primeiros frames nas conclusões de estado estável. Log `/tmp/ccchaos-phase9-profile.log`.

| Cenário | Updates/draws | FPS / UPS | Frame médio / p95 / máximo (ms) | CPU update / draw média (ms) | Bytes update/draw |
|---|---|---|---|---|---|
| Diálogo | 273/271 | 59,60 / 60,04 | 16,778 / 17,134 / 35,690 | 0,0072 / 0,5494 | 0/0 |
| Movimento | 486/485 | 59,82 / 59,95 | 16,716 / 17,018 / 20,146 | 0,0243 / 0,5347 | 0/0 |
| Colisão | 123/122 | 59,80 / 60,29 | 16,722 / 17,139 / 17,355 | 0,0269 / 0,5879 | 0/0 |
| Câmera | 243/242 | 59,83 / 60,08 | 16,715 / 17,126 / 18,834 | 0,0270 / 0,5469 | 0/0 |

- Perfil inicial: zero updates medidos sem foco e GC 0/0/0 na execução. Máximo CPU update 0,0919 ms; draw 3,8981 ms. A cadência teve picos maiores que 16,67 ms, sem causa isolada; isso não comprova gargalo em callback nem garante todos os frames dentro do orçamento. Nenhuma otimização foi proposta/alegada. Fonte da medição inclui startup/transições fora das janelas e buffers, logo não comparar heap diretamente com scene-cycles como se fosse ganho/regressão da engine.
- Primeira publicação dos dois RIDs concluiu, com apphost ELF/PE x64 e runtime coreclr da arquitetura correta. Cinco XNB e cinco arquivos de dados em cada; MonoGame/NVorbis e SDL/OpenAL presentes. Runtimeconfig confirma includedFrameworks Microsoft.NETCore.App 10.0.14. ldd de SDL/OpenAL Linux não apontou dependência ausente. Isso não testa execução Windows nem todas as dependências/carregamentos opcionais do sistema.
- Smoke publicado Linux, executado a partir de `/tmp` com DOTNET_ROOT/DOTNET_ROOT_X64 removidos do processo: **184 updates/180 draws**, saída 0 e descarte 0/0/0. Amostras estáveis 0/0 bytes; log `/tmp/ccchaos-phase9-published-smoke.log`. Não usou diretório de trabalho do checkout nem o SDK para iniciar o apphost.
- Segunda publicação com avisos completos em `/tmp/ccchaos-phase9-verified-release`: todos os avisos .NET comparados byte a byte aos packs resolvidos, README idêntico ao checkout, dados/Content conferidos. Tamanho dos arquivos da pasta: linux-x64 89163018 bytes; win-x64 86263197 bytes. Pastas com runtime, não instaladores; não incluem driver OpenGL/serviços/bibliotecas do OS.

- Perfil da pasta publicada, com os campos finais do relatório, **1844 updates/1800 draws**, saída 0. Quatro cenários com zero bytes em update/draw; FPS 59,64–59,82, p95 17,00–17,18 ms, máximo 32,25 ms (movimento). Zero updates medidos sem foco, GC 0/0/0; snapshot após Dispose e antes da formatação com 4236536 bytes gerenciados/RSS 140095488 bytes. O slot de teste continha JSON inválido; `cmp` confirmou que foi ignorado/preservado. Log `/tmp/ccchaos-phase9-published-profile.log`.
- Regressão da pasta publicada --scene-cycles 1000: **1065 updates/1056 draws**, saída 0; 64 trocas de aquecimento e 1000 medidas. Cenas/texturas/entidades em 1/1/2 nos cinco checkpoints, 0/0/0 no descarte. Heap gerenciado: 2369256, 2373088, 2373088, 2373088 e 1889008 bytes; RSS 145436672–147312640 bytes. A queda final não foi atribuída a otimização; coletas forçadas/caches e timing tornam esse modo impróprio como benchmark de FPS. Log `/tmp/ccchaos-phase9-published-cycles.log`.
- Publicação repetida em `/tmp/ccchaos-phase9-reproduced-release`, sem mudar inputs/commit/toolchain: `cmp` dos dois manifestos confirmou **212 arquivos idênticos em cada RID**, incluindo DLL/PDB, executável, runtime, Content/Data/README/avisos. Logs `/tmp/ccchaos-phase9-{verified,reproduced}-publish.log`. Artefatos finais são novamente publicados após o commit do checkpoint, para incorporar seu SourceRevisionId.

## Limites e evidência preservada

As Fases 0–16 estão aceitas (phase-16 aceita pelo proprietário em 16/11/2026). A Fase 8 verificou round-trip real entre processos, F5/F9/modal, contador saturado, arquivos corrompidos/versões desconhecidas preservados e áudio nativo/disposal; o proprietário confirmou audição e comportamento. A Fase 9 foi aceita com a execução Windows documentada como não realizada. Save continua sendo um snapshot da área ativa, sem autosave nem estado de todas as áreas.

O bloqueio inicial de ~17,7 s da Fase 8 ocorreu com provas gráficas simultâneas, não reapareceu no smoke isolado; não foi atribuída causa. A Fase 9 executa uma prova gráfica por vez. Picos reais de apresentação continuam documentados; CPU medido não é GPU e não inclui todo o loop. Não prometer jitter zero, desempenho de mundos maiores ou outras máquinas. Perfil é uma medição representativa da demo existente, não de todos os sistemas futuros. Publicar Windows não valida janela, DPI, driver, som, saves ou descarte naquele OS. Android é plano de compatibilidade, sem build/runtime.

## Conferência manual da Fase 9 — limitação documentada

A Fase 9 foi aceita sem a execução Windows. O README contém a checklist completa, mantida como validação futura recomendada. Artefatos do checkpoint de revisão: `artifacts/release-review/linux-x64` e `artifacts/release-review/win-x64`, com manifestos ao lado. Para desenvolvimento nesta máquina:

```sh
export DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
dotnet run --project src/CCChaos.Game
```

No Linux, executar a pasta publicada e conferir controles/renderização/áudio/save e ausência de pausa perceptível depois do aquecimento. No Windows compatível, copiar a pasta win-x64 inteira e executar no PowerShell:

```powershell
.\CCChaos.Game.exe --frames 180 --save-directory "$env:TEMP\CCChaos-Phase9-Save"
$LASTEXITCODE
.\CCChaos.Game.exe --save-directory "$env:TEMP\CCChaos-Phase9-Save"
```

Confirmar código 0/recursos 0/0/0, janela e diagnósticos; movimento/colisão/portais/Tab; animação/NPC/diálogo/acentos; F2 em 803×487, F3/F4, resize/minimizar/foco/DPI; áudio/F6–F8; F5/F9 e persistência após reiniciar; bloqueio durante diálogo e encerramento sem exceção. Informar versão de Windows, CPU/GPU/driver e escala do desktop. Runtime .NET já acompanha o pacote.

## Revisão posterior ao checkpoint

- Encontrado e reproduzido um erro de ownership no SceneManager: nos callbacks Enter/Exit/Dispose era possível aceitar novamente a instância em ativação/liberação ou o destino já reservado, gerando reativação após descarte. Três casos falharam antes da correção; dois casos de transição legítima passaram.
- Corrigido com reservas temporárias de referências e limpeza em finally. Sem nova API pública nem mudança de ordem/Current. Pedidos para outra cena dentro de callbacks continuam deferidos, preservando D014. D031 registra a correção.
- Após a correção: builds Debug/Release sem warnings/erros; **169 testes passaram em ambos**, sem falhas/skips. Cinco casos novos de lifecycle. Logs `/tmp/ccchaos-review-scenes-{before,after}.log`.
- Regressão nativa Release após a correção: --scene-cycles 1000 terminou com código 0, **1065 updates/1043 draws**, contadores de cena/textura/entidade em 1/1/2 e 0/0/0 no descarte. Heap observado 2255712–2260624 bytes, sem alegação de otimização. Log `/tmp/ccchaos-scenes-review-cycles.log`.
- Validação manual Windows permanecia adiada pelo proprietário (D032). O aceite posterior com limitação está registrado no topo deste documento e em D034; nenhum resultado de build/test foi usado para alegar execução Windows.

## Proposta anterior — superada pelo Plano 3.0

A proposta de um segundo jogo consumidor (`samples/CCChaos.SampleGame`), registrada em 02/11/2026, foi substituída pelo Plano 3.0. Ela não está autorizada e não deve ser implementada; o próximo marco é a Fase 10 descrita acima. O histórico completo permanece no Git.

## Próximo passo

A próxima fase será definida pelo proprietário. Não iniciar nova fase, criar tag ou enviar ao remoto sem autorização explícita.
