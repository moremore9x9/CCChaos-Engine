# Fase 33 — Relatório técnico

Data: 31/12/2026 · base `8aecbef` (branch `main`) · estado: **executada em
31/12/2026 e aceita/encerrada formalmente pelo proprietário em 01/01/2027, com tag
anotada `phase-33`** (`main` e tag enviados ao `origin`); nenhuma Fase 34 iniciada.

Este relatório registra o que foi encontrado, alterado, verificado e permanece
pendente. A auditoria detalhada, o grafo, a matriz de ownership, o mapa de APIs, as
16 decisões arquiteturais e as auditorias de content pipeline/persistência/ciclo de
vida estão em `ENGINE_REUSE_AUDIT.md`; a paridade funcional por categoria está em
`ENGINE_CAPABILITY_PARITY.md`; o caminho para um novo jogo está em `NEW_GAME_GUIDE.md`.

## 1. Escopo executado e limites

- Auditoria completa do caminho de reutilização da Engine, com evolução mínima e
  compatível, prova em segundo consumidor independente e remediação dos achados
  autorizados da Fase 32 (`F32-002` a `F32-007`) e do achado de diagnóstico `F33-004`.
- **Sem** nova fase, nova jogabilidade, progressão, habilidades, XP, profissões,
  mineração, novo conteúdo/arte/mapa/save no `CCChaos.Game`.
- **Sem** atualização de SDK, .NET, MonoGame ou pacotes; **sem** edição de arte/PNGs/
  manifestos do proprietário; **sem** acesso a saves pessoais.
- **Sem** mutação Git durante a execução: sem stage/commit/tag/push/reset/clean/
  checkout/switch/rebase/merge/stash/restore. Após a revisão documental, foi criado um
  commit local em 31/12/2026; naquele momento não havia tag `phase-33` nem push. O
  encerramento formal ocorreu depois, em 01/01/2027, com o aceite do proprietário, o
  commit de encerramento, a tag anotada `phase-33` e o push de `main`/tag (§12).
- `CCChaos.Engine` continua sem referência ao `CCChaos.Game`; a amostra não referencia
  o Game direta ou transitivamente.

## 2. Decisão de ownership (resumo)

- **Engine — `KEEP` + 2 `EXTEND`:** os 77 arquivos/7.164 linhas já fornecem mapas,
  colisão, navegação, mundo/áreas, tempo, RNG, input, alvos, entidades, containers,
  diálogo, UI, render, áudio, cenas, animação, combate, diagnóstico e persistência
  genérica. Únicas evoluções: `AreaWorldState.Enumerate()` aditivo (sem boxing;
  endereça `F32-003`) e limite de bytes durante a escrita no `JsonSaveStore<T>`
  (`BoundedWriteStream`; endereça `F32-004`). Nenhuma API removida ou quebrada.
- **Game — `KEEP` + adoções pontuais:** nenhum sistema de gameplay movido para a
  Engine. O Game passou a usar `Enumerate()` em quatro chamadas
  (`DemoScene.cs` ×3, `SprinklerIrrigation.cs` ×1), recebeu o cache por revisão em
  `ForagingSession` (`F32-002`) e a correção de expectativa de diagnóstico
  `Textures == 0` (`F33-004`).
- **Sem `MOVE` e sem módulo compartilhado (`F33-003`):** não existe contrato de
  domínio comum comprovado por dois jogos; a política de fazenda/economia/pesca/NPC/
  clima permanece no Game e a amostra tem política própria. `DECISIONS.md` não foi
  alterado (sem decisão arquitetural nova que justifique `Dnnn`).
- **Novo:** amostra independente `CCChaos.Engine.PortabilitySample` (“Lumen Drift”),
  suíte `CCChaos.Engine.PortabilitySample.Tests`, novos contratos Engine-only e
  testes de forragem (47 casos novos no total).

## 3. Mudanças por arquivo

### 3.1. Código de produção

| Arquivo | Mudança |
|---|---|
| `src/CCChaos.Engine/World/WorldState.cs` | `AreaWorldState.Enumerate()` + enumerador struct sem boxe; `GetAll()` preservado |
| `src/CCChaos.Engine/Persistence/JsonSaveStore.cs` | `BoundedWriteStream` privado aplica o limite de bytes durante a serialização, antes de flush/publicação; envelope/atomicidade preservados |
| `src/CCChaos.Game/Gameplay/DemoScene.cs` | 3 chamadas migradas para `Enumerate()` |
| `src/CCChaos.Game/Gameplay/Farming/SprinklerIrrigation.cs` | 1 chamada migrada para `Enumerate()` |
| `src/CCChaos.Game/Gameplay/Foraging/ForagingSession.cs` | Caches por revisão (`ActiveForMap`, `TreesForMap`, `BushesForMap`; `_viewRevision++` em `AdvanceDay`, `CollectAt`, `PlantWildSeed`, `ChopWildTree`), eliminando LINQ/alocações por frame (`F32-002`) |
| `src/CCChaos.Game/Diagnostics/DemoPerformanceRun.cs` | Expectativa de cena sem textura própria: `Textures == 0` (`F33-004`) |
| `src/CCChaos.Game/Diagnostics/SceneStressCheck.cs` | Idem; mensagem “A cena deve possuir uma ativação viva e nenhuma textura própria.” |
| `src/CCChaos.Game/Diagnostics/TitleDiagnostics.cs` | Idem na entrada de gameplay |
| `src/CCChaos.Game/Diagnostics/SceneResourceCounts.cs` | Comentário alinhado; removidos métodos mortos `TextureCreated()`/`TextureDisposed()` |
| `CCChaos.sln` | Inclusão dos projetos da amostra e dos testes da amostra |

### 3.2. Amostra e testes novos

| Caminho | Conteúdo |
|---|---|
| `src/CCChaos.Engine.PortabilitySample/` | 6 `.cs` (1.476 linhas): `PortabilitySampleGame.cs`, `SampleWorldSession.cs`, `SampleRules.cs`, `SampleSaveData.cs`, `PixelText.cs`, `Program.cs`; 2 mapas Tiled próprios (`courtyard.json`, `terrace.json`); `.csproj` (`Exe`, `IsPackable=false`, referência só à Engine, MonoGame 3.8.6) |
| `tests/CCChaos.Engine.Contracts.Tests/AreaWorldStateEnumerationContractTests.cs` | 1 caso: `Enumerate` equivale a `GetAll` e não boxa em regime estável |
| `tests/CCChaos.Engine.Contracts.Tests/JsonSaveStoreBoundContractTests.cs` | 2 casos: rejeição de payload acima do limite sem resíduo/sem trocar slot; fronteira exata salva e recarrega |
| `tests/CCChaos.Engine.Contracts.Tests/EnginePublicApiBoundaryTests.cs` | 3 casos: assemblies reais sem Game/Sample/Gameplay; API pública só Engine/System/MonoGame; identificadores sem termos exclusivos do CCChaos |
| `tests/CCChaos.Engine.Contracts.Tests/ParticlePoolContractTests.cs` | 6 casos: capacidade, rejeição de NaN/Infinity/inválido, saturação/expiração, `CountDue` e validação de resto |
| `tests/CCChaos.Engine.Contracts.Tests/RenderingSettingsContractTests.cs` | 6 casos: dimensões válidas e padrão `Integer`; 4 dimensões inválidas; modo de escala indefinido |
| `tests/CCChaos.Engine.Tests/ForagingTransactionTests.cs` | 3 casos: argumentos nulos/vazio sem efeito, falha atômica após recompensa válida, consumo cross-stack atômico e validação |
| `tests/CCChaos.Engine.Tests/ForagingViewCacheTests.cs` | 1 caso: 0 B em 1.000 chamadas em regime estável + invalidação em coleta/troca de dia |
| `tests/CCChaos.Engine.PortabilitySample.Tests/` | 25 casos em `SampleWorldSessionTests` (8), `SamplePersistenceTests` (4), `SamplePresentationTests` (4), `SampleArchitectureTests` (5), `SolutionArchitectureTests` (4) |

### 3.3. Documentação

- `docs/phases/33/ENGINE_REUSE_AUDIT.md`, `ENGINE_CAPABILITY_PARITY.md`,
  `PHASE33_REPORT.md`, `NEW_GAME_GUIDE.md` — reescritos/ampliados conforme §21.
- `README.md`, `docs/README.md`, `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`,
  `docs/GAME_DEVELOPMENT_GUIDE.md` — atualizados para o estado final da Fase 33
  (contagens 2.083, remediação, amostra, comandos e limitações).
- `CCChaosEngine - Fase 33.md` — prompt autorizado presente como arquivo não rastreado
  fornecido pelo proprietário; não foi alterado.
- `.omo/state.md` — estado de trabalho/continuidade atualizado (fora do Git rastreado).
- **Não alterados:** `docs/DECISIONS.md`, `AGENTS.md`, arte/PNGs/manifests, mapas,
  dados, saves, `scripts/publish.sh`, `global.json`, `Directory.*.props`, pacotes.

## 4. Checkpoints da execução (§16.1)

Cada checkpoint registra: encontrado; alterado; não alterado e por quê; evidência;
riscos; decisões pendentes; próximo passo dentro da Fase 33.

### 4.1. Etapa A — auditoria e linha de base (relatório intermediário produzido)

- **Encontrado:** 2.036/2.036 testes Debug/Release; build 0/0; `--validate-content`
  0/0; smoke Release OK com `Cenas/texturas: 1/0`; `--profile 1800` e
  `--scene-cycles 2` falhavam rc=1 por expectativa `Textures == 1`; `F32-002` ainda
  alocava por frame; `F32-003`/`F32-004` sem correção; `F32-005` sem decisão de Minas.
- **Alterado:** somente relatório intermediário de auditoria e execução de logs em
  `/tmp/opencode/phase33/`.
- **Não alterado:** nenhum código de produção — a etapa era diagnóstica.
- **Evidência:** `baseline-build-*.log`, `baseline-test-*.log`,
  `baseline-validate-content.log`, `baseline-smoke-release.log`,
  `baseline-profile-release.log`, `baseline-scene-cycles-release.log`.
- **Riscos:** falhas pré-existentes atribuídas por engano à Fase 33; separadas como
  `F33-004`.
- **Decisões pendentes:** onde intervir sem ampliar escopo; resolvido no checkpoint
  seguinte.
- **Próximo passo:** propor arquitetura mínima e amostra.

### 4.2. Arquitetura proposta

- **Encontrado:** Engine já concentra mecanismos genéricos; nenhum consumidor
  compartilhado de domínio; `AreaWorldState.GetAll()` boxa; `JsonSaveStore` não limita
  bytes durante a serialização.
- **Alterado:** decisão registrada de manter uma assembly, sem DI/ECS/registry/plugins,
  sem módulo de gameplay compartilhado (`F33-003`), aceitando somente dois `EXTEND`s
  compatíveis e uma amostra técnica independente.
- **Não alterado:** nenhuma API existente, namespace, projeto do Game ou estrutura de
  save/dados; sem segundo consumidor comum, extração seria especulativa.
- **Evidência:** `ENGINE_REUSE_AUDIT.md` §7–§8 e matriz de paridade.
- **Riscos:** API nova sem consumidor real; mitigado por testes de contrato e uso na
  amostra/Game.
- **Decisões pendentes:** validação prática dos dois `EXTEND`s.
- **Próximo passo:** implementar o primeiro lote mínimo na Engine.

### 4.3. Primeiro lote evoluído na Engine (2 `EXTEND`s)

- **Encontrado:** `GetAll()` gerava boxe por chamada (40 B/chamada); serializar grande
  payload podia exceder o limite antes de rejeitar.
- **Alterado:** `AreaWorldState.Enumerate()` e `BoundedWriteStream` no
  `JsonSaveStore`; contratos `AreaWorldStateEnumerationContractTests` e
  `JsonSaveStoreBoundContractTests`.
- **Não alterado:** `GetAll()`, envelope/atomicidade/status públicos, `ContentValidator`
  ou qualquer schema do Game; compatibilidade preservada.
- **Evidência:** contratos isolados passando; 0 B/chamada e rejeição de ~2 MB sem
  resíduo/troca de slot.
- **Riscos:** comportamento de enumeração durante mutação concorrente (documentado
  como não garantido; uso single-threaded no Game/amostra).
- **Decisões pendentes:** nenhuma.
- **Próximo passo:** adotar no Game e provar na amostra.

### 4.4. Prova de uso no Game e na amostra

- **Encontrado:** Game tinha 4 usos quentes de `GetAll`; não havia segundo jogo.
- **Alterado:** 4 call sites migrados; criada `Lumen Drift` com mapas, input, mundo,
  interação, tempo, containers, render, save próprio `drift-save.json` v1 e CLI; 25
  testes da amostra/arquitetura.
- **Não alterado:** nenhuma regra/conteúdo/asset do Game; a amostra não usa mapas,
  IDs, fontes, imagens ou save do CCChaos.
- **Evidência:** `SampleArchitectureTests`, `SolutionArchitectureTests`,
  `EnginePublicApiBoundaryTests`; smokes Release `sample-run1.log`/`sample-run2.log`:
  primeira execução `load=Missing`, `save=Saved`; segunda `load=Loaded`,
  `loadedFromSave=True`; descarte renderer 1/1, texturas 2/2, iluminação 4,
  entidades ativas 0; PNG 768×448 gerado.
- **Riscos:** amostra é prova técnica, não jogo completo; não cobre áudio/animação/
  cenas/combate/partículas nem todos os widgets.
- **Decisões pendentes:** nenhuma para a prova técnica; aprovação manual/visual é do
  proprietário.
- **Próximo passo:** remediar achados e fechar lacunas de auditoria/testes.

### 4.5. Remediação, auditoria e resultados comparativos

- **Encontrado:** `F32-002` ativo (2.752 B/frame em 100 frames com 6 views no Meadow);
  `F33-004` causando falha de `--profile`/`--scene-cycles`; `F32-006` observado só em
  perfil antigo; cobertura de API pública com lacuna em `RenderingSettings` e testes
  arquiteturais ausentes.
- **Alterado:** cache por revisão em `ForagingSession`; expectativa `Textures==0` nos
  três diagnósticos e remoção de dois métodos sem uso; `RenderingSettingsContractTests`;
  `ForagingTransactionTests`; `ForagingViewCacheTests`; 3 execuções controladas de
  throttling; auditoria de todas as categorias/APIs; documentação completa desta fase.
- **Não alterado:** regras de forragem, recompensas, schema de save, arte, mapas,
  `SceneResourceCounts` em runtime além do comentário/remoção de métodos mortos.
- **Evidência:** antes 2.752 B/frame → depois 0 B/1.000 chamadas; 70 testes de forragem
  Release; `--profile 1800` rc=0 (`remediation-profile.log`: draws 0 B, farmStable
  update 1.664 B, 7.882 updates/1.800 frames, descarte 0/0/0, Cenas/texturas 1/0);
  `--scene-cycles 2` rc=0 (`remediation-scene-cycles.log`: Cenas 2/2, texturas 0,
  entidades 1, descarte 0/0/0, 66 updates/59 frames); 3 runs de throttling rc=0 com
  primeiro intervalo 39,7/33,5/36,4 FPS e depois 59,5–59,8 FPS estáveis — variância de
  aquecimento/compositor, `NOT VERIFIED` como defeito da Engine.
- **Riscos:** throttling continua sensível ao ambiente gráfico; não foi alterado o
  loop para “corrigir” sintoma não reproduzível como defeito da Engine.
- **Decisões pendentes:** `F32-005` (Minas) segue decisão do proprietário para escopo
  futuro; não bloqueia a Fase 33.
- **Próximo passo:** regressão completa e documentação canônica.

### 4.6. Regressão final e documentação

- **Encontrado:** estado final de código com 2.083 casos potenciais após
  `RenderingSettingsContractTests`; docs ainda com 2.060/F33-004 aberto.
- **Alterado:** build/testes Debug e Release completos, `--validate-content`, smoke do
  Game, `--profile`/`--scene-cycles`, amostra/válido/save/recarga/captura em execução
  isolada; atualização dos 4 documentos da fase e dos 5 canônicos.
- **Não alterado:** nenhum código além do já listado; sem commit/tag/push até a
  verificação final (commit local criado depois, após revisão documental).
- **Evidência:** tabela §5, logs em `/tmp/opencode/phase33/final/`, `git diff --check`
  limpo.
- **Riscos/limitações:** ver §7; aprovação visual/manual e Windows/HiDPI continuam
  `NOT VERIFIED`.
- **Decisões pendentes à época:** revisão/aceite do proprietário; a Fase 33 foi aceita
  e encerrada formalmente em 01/01/2027 (§12).
- **Próximo passo à época:** permitido apenas revisar/aceitar a Fase 33; nenhuma Fase 34
  autorizada.

## 5. Verificação final realmente executada

Comandos com `DOTNET_ROOT="$HOME/.local/share/ccchaos/dotnet"` e `PATH` ajustado.

| Verificação | Resultado | Log |
|---|---|---|
| `dotnet build CCChaos.sln -c Debug --no-restore -m:1` | rc=0, 0 warnings, 0 erros | `/tmp/opencode/phase33/final/build-debug.log` |
| `dotnet build CCChaos.sln -c Release --no-restore -m:1` | rc=0, 0 warnings, 0 erros | `/tmp/opencode/phase33/final/build-release.log` |
| `dotnet test --solution CCChaos.sln -c Debug --no-build` | **2.083/2.083**, 0 falhas, 0 skips | `/tmp/opencode/phase33/final/test-debug.log` |
| `dotnet test --solution CCChaos.sln -c Release --no-build` | **2.083/2.083**, 0 falhas, 0 skips | `/tmp/opencode/phase33/final/test-release.log` |
| `dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content src/CCChaos.Game` | rc=0, 0 erros, 0 avisos | `/tmp/opencode/phase33/final/validate-content.log` |
| Smoke Game Release `--frames 180 --save-directory /tmp/opencode/phase33/final/smoke-game` | rc=0, 246 updates/180 frames, `Cenas/texturas: 1/0`, descarte 0/0/0, encerramento normal | `/tmp/opencode/phase33/final/smoke-game.log` |
| `--profile 1800` Release isolado | rc=0; descarte 0/0/0; Cenas/texturas 1/0 | `/tmp/opencode/phase33/final/profile.log` |
| `--scene-cycles 2` Release isolado | rc=0; Cenas 2/2, texturas 0, descarte 0/0/0 | `/tmp/opencode/phase33/final/scene-cycles.log` |
| Amostra Release `--version` | rc=0; identifica “Lumen Drift Portability Sample 1.0.0” | `/tmp/opencode/phase33/final/sample-version.log` |
| Amostra Release 330 frames, save isolado e captura (1ª execução) | rc=0; `load=Missing`, `save=Saved`; inventário/baú, luz, pulsos, relógio/timeline; renderer 1/1, texturas 2/2, iluminação 4, entidades ativas 0; PNG 768×448 | `/tmp/opencode/phase33/final/sample-run1.log`, `sample-capture.png` |
| Amostra Release 330 frames no mesmo save (2ª execução) | rc=0; `load=Loaded`, `loadedFromSave=True`; estado acumulado coerente; descarte limpo; PNG 768×448 | `/tmp/opencode/phase33/final/sample-run2.log`, `sample-capture2.png` |
| Suítes por projeto (release, logs de auditoria) | Contracts 105/105; Sample 25/25; Engine.Tests 1.953/1.953 | `report-contracts.log`, `contracts-final-test.log`, `report-sample.log`, `report-engine.log` |
| `git diff --check` | sem saída (limpo) | execução final |

Contagem final: **2.083 casos** = 1.953 (`CCChaos.Engine.Tests`, mista) + 105
(`CCChaos.Engine.Contracts.Tests`, Engine-only) + 25
(`CCChaos.Engine.PortabilitySample.Tests`, amostra). Linha de base: 2.036 →
**+47 casos novos** (18 contratos, 25 amostra, 4 forragem).

## 6. Reavaliação de achados

| ID | Estado final | Evidência |
|---|---|---|
| F32-001 | **Fechado** (documentação alinhada) | este relatório, auditoria, paridade, guia e docs canônicos atualizados |
| F32-002 | **Corrigido** | cache por revisão em `ForagingSession`; 2.752 B/frame → 0 B/1.000 chamadas; `ForagingViewCacheTests`; 70 testes de forragem |
| F32-003 | **Corrigido** | `AreaWorldState.Enumerate()`; 40 B/chamada → 0 B/chamada; 4 call sites; contrato dedicado |
| F32-004 | **Corrigido** | `BoundedWriteStream`; ~2 MB rejeitado sem temporário resíduo/sem publicar e slot anterior preservado; limite exato OK; contratos + amostra |
| F32-005 | **Encaminhado/documentado** | nota no roadmap; Minas não implementadas; decisão futura do proprietário; sem Fase 34 |
| F32-006 | **Não reproduzido como defeito da Engine** | 3 runs Release isolados rc=0; variância de primeiro intervalo; `NOT VERIFIED` como defeito da Engine |
| F32-007 | **Fechado por auditoria + testes** | classificação por dependências reais; lacunas de API cobertas; tipos GPU documentados como runtime; testes arquiteturais reais |
| F33-001 | `FIXED_PENDING_OWNER_REVIEW` | `Enumerate()` + contrato (PASS) |
| F33-002 | `FIXED_PENDING_OWNER_REVIEW` | escrita limitada + contratos (PASS) |
| F33-003 | `DOCUMENTED` | zero módulos compartilhados; critérios na paridade (PASS) |
| F33-004 | `FIXED_PENDING_OWNER_REVIEW` | expectativa `Textures == 0`, métodos mortos removidos; `--profile` e `--scene-cycles` rc=0 (PASS) |
| F33-005 | `FIXED_PENDING_OWNER_REVIEW` | cache de forragem (PASS) |
| F33-006 | `NOT_VERIFIED` | revisão visual/manual, áudio, input físico, HiDPI/resize, Windows e aprovação estética pendentes do proprietário |

Detalhamento adicional: `ENGINE_REUSE_AUDIT.md` §9 e §15.

## 7. Limitações e o que permanece `NOT VERIFIED`

- **Manual/visual:** as capturas PNG da amostra e do Game foram validadas por
  execução/assinatura/dimensões, não inspecionadas visualmente; a aprovação estética e
  a revisão de UI/controles/áudio em `./play` são do proprietário.
- **Cobertura da amostra:** `Lumen Drift` é prova técnica, não jogo completo. Não
  exercita áudio, animação, `IScene`/`SceneManager`, combate, partículas,
  `TextWrapper`, `ScrollWindow`, `TooltipPlacement`, `HoldInputTracker`,
  `GridPathFollower`, `SpriteSheet`, `UiRasterSnap`, `UiScaleTransform`; usos
  parciais/ausentes estão marcados na matriz de paridade. `PresentationLayout` é usado
  apenas em teste da amostra, não no loop de runtime; `RenderingSettings` é usado no
  host.
- **Gráficos/plataforma:** `--profile`/`--scene-cycles`/capturas provam o cenário
  isolado em Linux/Wayland/DesktopGL; Windows, Android, HiDPI, redimensionamento
  manual e eventos reais de perda/recriação de dispositivo gráfico não foram
  executados (`NOT VERIFIED`). Nenhum teste headless instancia `GraphicsDevice`.
- **Métricas:** os números de perfil/alocação referem-se aos cenários medidos (6 views
  no Meadow; 100/1.000 chamadas; 1.800 frames de perfil) e não são promessa universal
  de zero alocação. Não se declara “percentual de reuso” sem denominador.
- **Throttling:** a variância do primeiro intervalo em ambiente Wayland foi observada
  em 3 runs controlados; causa exata de compositor/janela não foi isolada.
- **F32-005/Minas:** fora do escopo; nenhuma decisão de fase futura foi tomada.

## 8. Status por gate (§20)

Legenda: `PASS`, `PARTIAL`, `NOT VERIFIED`, `FAIL`, `BLOCKED_OWNER_DECISION`,
`BLOCKED_DEPENDENCY`. Gates são avaliação técnica; o aceite final é do proprietário.

| Gate | Status | Justificativa e limites |
|---|---|---|
| 20.1 Auditoria | **PASS** | Inventário completo por categoria; ownership Engine/Game/MonoGame/amostra classificado; grafo documentado e testado; F32-002..007 reavaliados e encerrados/encaminhados com evidência; documentação alinhada. |
| 20.2 Arquitetura | **PASS** | Engine sem dependência do Game (testes de assembly); nenhum módulo compartilhado criado; API pública sem tipos/identificadores do Game (teste de fronteira); Game consome `Enumerate()` em 4 pontos e `JsonSaveStore` limitado; sem duplicação nova; MonoGame mantido; nenhuma abstração/projeto sem benefício (2 EXTENDs compatíveis, amostra isolada). |
| 20.3 Segundo consumidor | **PASS** | Avaliação técnica: `Lumen Drift` existe, compila/roda em Release, não referencia Game direta/transitivamente, tem mapas/IDs/texturas/save próprios, cobre mundo/input/render/interação/simulação/persistência, usa APIs reais da Engine; matriz de paridade cobre todas as categorias. Limitações de escopo e revisão manual ficam como `NOT VERIFIED` separadas. |
| 20.4 Facilidade de criação | **PASS** | Guia passo a passo (`NEW_GAME_GUIDE.md`); boilerplate MonoGame explícito separado da infraestrutura; nenhuma necessidade de internals do CCChaos; métricas transparentes de arquivos/linhas e decisão de composição sem DI/registry; domínio restante e limitações declarados. Template/NuGet não foram necessários e foram avaliados. |
| 20.5 Estabilidade | **PASS** | Avaliação técnica: builds Debug/Release 0/0; 2.083/2.083 testes nas duas configurações; contratos Engine-only isolados; `--validate-content` 0/0; smokes Game e amostra rc=0; `--profile`/`--scene-cycles` rc=0; save/load e descarte limpos em diretórios isolados; saves/assets/dados existentes não alterados; sem regressão de comportamento conhecida. Revisão visual/manual e plataformas não executadas permanecem `NOT VERIFIED`. |
| 20.6 Honestidade | **PASS** | Status separados; capturas não são tratadas como input manual; nenhum cross-publish alegado; amostra é chamada de prova técnica, não jogo completo; APIs sem segundo consumidor não são declaradas reutilizadas pela amostra; aprovação estética/manual é do proprietário. |

## 9. Git e próximo passo

- Estado à época da execução: 15 arquivos rastreados modificados
  (código/documentação) + arquivos/diretórios não rastreados da Fase 33 (prompt, docs
  da fase, amostra, testes novos). Após a revisão documental, todo o escopo entregue foi
  consolidado em um commit local em 31/12/2026 (o prompt do proprietário permaneceu
  fora do commit); naquele momento não havia tag nem push. O encerramento formal ocorreu
  depois, em 01/01/2027, com o aceite do proprietário, o commit de encerramento, a tag
  anotada `phase-33` e o push de `main`/tag (§12).
- Próximo passo permitido à época: **revisão e eventual aceite da Fase 33 pelo
  proprietário**. Não iniciar Fase 34 nem qualquer backlog de fidelidade/mineração sem
  autorização; a Fase 33 foi aceita e encerrada em 01/01/2027 (§12) e a Fase 34 continua
  não autorizada.

## 10. Adendo — Rotina autorada do Vizinho na Fazenda (01/01/2027)

Ainda dentro do escopo da Fase 33 e antes do aceite, foi autorada uma rotina de produção
para `farm.neighbor` usando os sistemas de agenda, roster, navegação BFS, portais e
colisão já implementados, sem alterar código de runtime, API da Engine, mapas ou posições
autoradas dos NPCs (`Engine KEEP`; `Game EXTEND` em `Content/Data/schedules.json` e
testes).

- **Agenda:** `default` com 9 entradas (06:00–20:00), incluindo visitas na Fazenda,
  viagem de ida a `farmhouse` pelo portal `toFarmhouse` e retorno a `farm` pelo portal
  `toFarm`; variante exata `winter:1` com rotina própria de 9 entradas. `farm.traveler`
  e `farm.itinerant` permanecem intactos.
- **Verificação:** 3 casos novos em `tests/CCChaos.Engine.Tests/NpcScheduleTests.cs`
  (seleção da variante no catálogo de produção e simulação headless de `default` e
  `winter:1` com relógio 600/7 e colisão dinâmica de `resources.json`) →
  `NpcScheduleTests` 15/15, builds Debug/Release 0 warnings/0 erros,
  **2.086/2.086** testes em Debug e Release, `--validate-content` 0/0 em Debug e
  Release e `git diff --check` limpo. Sem smoke gráfico nesta rodada; caminhada/travessia
  visual e aprovação estética permanecem `NOT VERIFIED`.
- **Estado Git à época:** alteração local uncommitted sobre a HEAD `23fdb26`
  (documentação da Fase 33; código em `1ac1b66`), sem commit, tag ou push; a Fase 33
  aguardava revisão/aceite do proprietário e a Fase 34 não estava autorizada. Esse
  escopo foi posteriormente consolidado no encerramento formal de 01/01/2027 (§12).

## 11. Adendo — Licenciamento livre sob The Unlicense (01/01/2027)

Atividade adicional documental da Fase 33, sem alteração de código, gameplay, assets,
saves, scripts ou pacotes e sem executar build ou testes completos: [`LICENSE`](../../../LICENSE)
foi criado com o texto oficial integral de **The Unlicense**
(`SPDX-License-Identifier: Unlicense`) obtido de https://unlicense.org/ (24 linhas,
1.212 bytes, sem copyright/ano inventado); `README.md`, `THIRD_PARTY_NOTICES.md`,
`CONTRIBUTING.md`, `SECURITY.md`, `docs/README.md`, `docs/ARCHITECTURE.md`,
`docs/GAME_DEVELOPMENT_GUIDE.md`, `docs/PROGRESS.md` e
`docs/operations/GITHUB_READINESS.md` foram reconciliados. O inventário, a auditoria de
autoria/IA, as exceções de terceiros, as verificações e as limitações estão em
[`PHASE33_LICENSE_REPORT.md`](PHASE33_LICENSE_REPORT.md).

- **Escopo e terceiros:** a Unlicense cobre somente o material original que o proprietário
  tem direito de licenciar (código, testes, docs, mapas, dados, scripts, textos, arte e
  áudio originais, incluindo arte provisória original `provisional`); MonoGame, SDL,
  OpenAL Soft, NVorbis, runtime .NET, xUnit/Microsoft.Testing.Platform e DejaVu Sans
  mantêm suas próprias licenças e avisos, assim como marcas, patentes e direitos de
  terceiros. Nenhum texto de terceiro, asset, manifesto ou pacote foi alterado.
- **Status da atividade:** **PARTIAL** — texto oficial e documentação `PASS`; confirmação
  formal de titularidade de conteúdo assistido por IA/agentes (arte provisória e dois
  commits de 10/11/2026 com coautoria Copilot) `BLOCKED_OWNER_CONFIRMATION`;
  proveniências históricas não localizadas e revisão jurídica independente `NOT VERIFIED`;
  `LICENSE` ainda não é incluído nos pacotes locais/pipeline 0.3.2 existentes, que não
  foram modificados nem regenerados nesta atividade.
- **Estado Git à época:** as alterações de licenciamento permaneceram locais e não
  commitadas sobre a HEAD `23fdb26`, sem commit, tag ou push; a Fase 33 aguardava
  revisão/aceite do proprietário e a Fase 34 não estava autorizada. Elas foram
  consolidadas no encerramento formal de 01/01/2027 (§12).

## 12. Encerramento formal — aceite do proprietário (01/01/2027)

Por solicitação explícita do proprietário (“feche a fase 33, adicione a tag correspondente
à fase, faça commit e push por último”), a **Fase 33 — Auditoria técnica, evolução da
Engine e prova de reuso** foi **aceita e encerrada formalmente em 01/01/2027**. A versão
permanece **0.3.2** (Fase 32 aceita) e nenhum pacote local ou release novo foi gerado;
os pacotes existentes em `artifacts/release/0.3.2/` não incluem `LICENSE` e não foram
regenerados nesta tarefa.

- **Escopo consolidado:** auditoria de reuso e evidências em `docs/phases/33/`, dois
  `EXTEND` compatíveis na Engine (`AreaWorldState.Enumerate()` sem boxing e escrita
  limitada em `JsonSaveStore<T>` via `BoundedWriteStream` privado), remediações
  `F32-002`/`F33-004`, amostra independente **Lumen Drift Portability Sample 1.0.0**,
  rotina autorada do Vizinho na Fazenda (`farm.neighbor`, viagem de ida e volta à casa e
  variante `winter:1`, com 3 testes novos) e adoção da **The Unlicense** (`LICENSE` e
  [`PHASE33_LICENSE_REPORT.md`](PHASE33_LICENSE_REPORT.md)), com os avisos de terceiros
  preservados.
- **Ownership:** Engine **KEEP** + 2 `EXTEND` compatíveis; Game **EXTEND** em
  remediações/consumo dos `EXTEND` e em dados/testes da rotina do Vizinho, sem código de
  runtime novo para a rotina; amostra independente referencia somente `CCChaos.Engine` +
  MonoGame; nenhum módulo de gameplay compartilhado foi criado.
- **Verificação real do corte (01/01/2027):** builds Debug e Release `0 warnings/0 erros`;
  testes **2.086/2.086** em Debug e Release (0 falhas/0 skips; 2.083 da auditoria + 3 da
  rotina do Vizinho sobre 2.036); `--validate-content src/CCChaos.Game` **0 erros/0
  avisos** em Debug e Release; `LICENSE` comparado ao texto oficial de
  https://unlicense.org/ (24 linhas, 1.212 bytes, SHA-256
  `b5065838cbac452dfc855ba6e6e031481ad2c68406f70d21ead9321374653e6c`) e normalizado
  contra SPDX/OSI; links relativos/âncoras verificados; `git diff --check` limpo; diff
  integral revisado. Evidência real da execução:
  `/tmp/opencode/phase33-closure-20270101-082008.log` (rc=0). Não houve novo smoke
  gráfico nesta rodada; revisão manual/visual/estética, áudio, input físico, HiDPI e
  Windows permanecem `NOT VERIFIED`.
- **Limitações preservadas:** o status da auditoria de licenciamento continua
  **PARTIAL**; a confirmação formal de titularidade de conteúdo assistido por
  IA/agentes/Copilot e arte provisória permanece `BLOCKED_OWNER_CONFIRMATION`, e as
  proveniências históricas não localizadas e a revisão jurídica independente permanecem
  `NOT VERIFIED`. O aceite da fase não substitui essas confirmações específicas.
- **Git e encerramento:** o commit de encerramento consolidou o escopo da Fase 33
  (código/testes da rotina do Vizinho, documentação, `LICENSE` e este relatório de
  licença), preservando fora do commit o prompt não rastreado
  `CCChaosEngine - Fase 33.md` e a alteração apenas de modo em
  `src/CCChaos.Engine.PortabilitySample/Program.cs`. Em seguida foram criados a tag
  anotada **`phase-33`** e enviados `main` e a tag ao `origin` em 01/01/2027. O hash do
  commit de encerramento e a confirmação do push estão registrados no Git e no relatório
  final da sessão.
- **Próximo passo permitido:** nenhuma Fase 34 está autorizada; qualquer fase ou
  backlog de fidelidade/mineração exige nova solicitação explícita do proprietário.
