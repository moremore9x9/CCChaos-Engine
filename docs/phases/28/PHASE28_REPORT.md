# Fase 28 — Agricultura avançada: relatório de implementação

Data do lote final: 18/12/2026. Branch `main`, HEAD `fb2171a` mais o trabalho não
commitado da Fase 28. Fase 28 **não aceita**; Fase 29 **não iniciada**.
Este relatório é factual e separa domínio testado de integração visual pendente.
Inclui o ajuste de teste pedido pelo proprietário (baú da Fase 28 em frente à casa,
itens de teste em jogo novo e portas da casa com interação obrigatória), as correções
dos bugs reportados (plantio de árvores frutíferas, acumulação de clique direito no
baú/inventário e fechamento do jogo ao alterar/avançar o dia na devtools), o lote
final de pendências (gate da estufa, virada sazonal de culturas e fertilizantes,
evidência de árvores na estufa, assets provisórios, organização de `Content/` e
capturas reais) e o refinamento visual autorizado de baú, casa e cama em `Props.png`
(18/12/2026). O plano detalhado está em
[`PHASE28_TEST_PLAN.md`](PHASE28_TEST_PLAN.md).

## Ajuste do proprietário — posição e acesso à estufa (18/12/2026)

Atendendo ao pedido do proprietário para entrar na estufa pela porta por interação,
como na casa, e posicioná-la ao lado da casa conforme o mapa de Stardew Valley, a
estufa foi reposicionada para o lado **oeste/esquerdo da casa** na Fazenda, conforme a
Standard Farm, e a entrada/saída passou a ser exclusivamente por interação de porta
(`CheckAction`).

- **Posição e colisão:** a estrutura exterior de 7×6 tiles (112×96 px, origem px
  `1168,96`) ocupa `x73..79,y6..11`, imediatamente à esquerda da casa (`x80..85,y6..11`),
  nos dois casos na faixa superior da Fazenda. A camada `FarmGreenhouse` tem 42 tiles
  (GIDs 193..234), `depthMode=feet`, `FeetY=192` e `VisualBounds=(73*16,6*16,112,96)`;
  `Obstacles` totaliza 83 células sólidas (42 anteriores + 41 da nova estufa, deixando o
  vão da porta em `(76,11)` livre); o local antigo `x85..91,y13..18` ficou livre. O
  tilesheet provisório `FarmGreenhouse.png` (7×6, `firstgid=193`) foi integrado ao
  `Farm.tmj`, ao `Content.mgcb` e ao manifesto.
- **Portas e spawns:** `Farm.tmj` tem `toGreenhouse` em `(76,11)` 16×16 px
  (`1216,176`) para `greenhouse/start`, `requiresInteraction=true`, e spawn
  `greenhouseDoor` em `(76,14)` (`1216,224`); `Greenhouse.tmj` tem `toFarm` em
  `(9..10,14)` 32×16 px (`144,224`) para `farm/greenhouseDoor`, também
  `requiresInteraction=true`. `DemoScene.Update` não dispara esses portais por contato;
  `CheckAction` (X/clique direito) usa `TransitionInteraction.Find` e aceita jogador ou
  tile alvo no vão. O sandbox mantém o botão idempotente `Desbloquear estufa (sandbox)`.
- **Recursos:** `resources.json` preservou as 82 instâncias e realocou três árvores para
  abrir espaço: `FarmTree10` `(76,4)→(76,2)` (bloqueio `(77,5)`), `FarmTree24`
  `(72,7)→(72,2)` (bloqueio `(73,5)`) e `FarmTree17` `(76,11)→(72,12)` (bloqueio
  `(73,15)`).
- **Estado normal e fixture técnica:** `GreenhouseState.Default` passou a ser
  `CreateRestored()`; `FromLegacySave()` retorna restaurado; o novo
  `FromNormalPlaySave(GreenhouseSaveData?)` promove qualquer save normal — inclusive um
  `Unrestored` persistido — a `Restored`, usando `FromSaveData(data).Unlock()`.
  `DemoGame.RestoreLoadedData` usa `FromNormalPlaySave`; `CreateUnrestored()` e
  `FromSaveData()` permanecem fixtures explícitas para o gate técnico
  `GreenhouseRules.CanEnterInterior`, aplicado ao portal, à troca por F3 e ao plantio em
  `DemoScene.PlantSeed`. O schema/DTO v1 não mudou.
- **Captura e testes:** o cenário 7 foi renomeado para
  `07-greenhouse-accessible-farm.png` (estufa à esquerda, casa à direita, câmera em
  `79.5*16,9*16`, zoom 135, `GreenhouseState.Default`, anotação `Default Restored:
  CanEnterInterior=True; porta por CheckAction`) e as 15 capturas foram regeradas;
  `FarmMapTests`, `GreenhouseMapTests`, `ContentStructureTests`,
  `TransitionInteractionTests`, `GreenhouseDomainTests` e `FruitTreePlantingTests`
  foram atualizados.
- **Ownership:** Engine **KEEP** sem alteração de fonte neste ajuste — transição
  interativa, relógio, save e mapas existentes atendiam; posição, portais, estado normal
  e fixtures são política do Game. A Fase 28 continua **PARTIAL e não aceita**; a Fase
  29 não foi iniciada; arte final `BLOCKED_OWNER_ASSET`; `OWNER_VISUAL_REVIEW = NOT VERIFIED`.

Verificação real após o ajuste: Debug e Release com 0 avisos/0 erros; **1.433/1.433**
testes em cada configuração, 0 falhas/skips; `--validate-content` Release 0/0; smoke
Release isolado de 180 frames com exit 0 (**187 updates / 180 frames**, descarte limpo);
captura Release em diretório novo com exit 0 (**57 updates / 15 frames**, 15 PNGs
480×270 RGBA opacos, `07-greenhouse-accessible-farm.png`); `git diff --check` limpo.
Nenhuma operação Git mutável, nenhum save pessoal ou PNG autoral existente tocado.

## Refinamento visual autorizado — baú, casa e cama (18/12/2026)

A pedido explícito do proprietário (“refazer a sprite do baú, da casa e da cama, sem
alterar o tamanho, só mudança visual e refinamento da pixel art”), o agente refez
visualmente apenas esses três recortes de
`src/CCChaos.Game/Content/Sprites/Objects/Props.png`, no mesmo espírito de pixel art
original dos assets provisórios da Fase 28. A exceção pontual à autoria pessoal está
registrada em `docs/ART_PRODUCTION.md`; nenhum gerador bloqueado de `scripts/art/` foi
executado.

- **Preservação de contrato:** o atlas continua 256×160 RGBA com alfa binário
  (somente 0/255). Os crops de `props.json` não mudaram: baú `(48,16,16,16)`, casa
  `(64,0,96,112)` e cama `(16,0,48,16)`. Compondo os três recortes novos sobre uma
  cópia do atlas original, **0 pixels** diferem fora deles (árvore, placa, mesa,
  cadeira, planta, suporte e cerca preservados byte a byte). Nenhum código, mapa, JSON
  ou manifesto foi alterado; o MGCB recompilou `Props.xnb` a partir do PNG.
- **Baú:** tampa arqueada em degraus, tábuas com veios, faixa dourada, placa de
  fechadura em T com furo de chave e rebites; silhueta 16×16.
- **Casa:** telhado de telhas terracota com cumeeira/bargeboards e musgo, janela
  circular de água-vidro na empena com madeira e pinázio dourado, estrutura de madeira
  aparente, quatro janelas superiores âmbar, duas janelas inferiores de vidro
  azul-esverdeado com caixilhos, floreiras com flores, porta central de madeira com
  vidro e ferragens, soleira e fundação de pedra; 96×112, linha 111 transparente e
  porta dentro do vão de `toFarmhouse`.
- **Cama:** moldura de madeira com postes e cantoneiras, travesseiro creme com emblema
  e sombra de contato, lençol em dobras suaves e colcha patchwork vermelha com acentos
  azul-petróleo/dourados; 48×16.
- **Manifesto/ownership:** `sprite.objects.props` permanece `owner-authored`
  (46 entradas: 42 `owner-authored` + 4 `provisional`), sem edição; a autoria do
  refinamento é do agente sob autorização explícita e pontual do proprietário. A
  aprovação estética final continua exclusiva do proprietário e não foi registrada.
- **Captura e limites:** as 15 capturas do pacote foram regeradas em Release a partir
  de diretório temporário vazio e copiadas para `artifacts/phase28-owner-review/`.
  No cenário 7 (`07-greenhouse-accessible-farm.png`) aparecem a casa e o baú refinados
  ao lado da estufa; a comparação de pixels com o pacote anterior alterou somente a
  região de casa/baú no cenário 7 e o texto de FPS nos cenários 01/02. A cama não
  aparece em nenhum dos 15 cenários; seu recorte foi verificado por preview de atlas,
  dimensões/alfa, `ContentStructureTests` e testes de conteúdo, não por captura de
  runtime.

| Verificação pós-refinamento | Resultado |
|---|---|
| Builds Debug / Release | PASS — 0 avisos / 0 erros; MGCB recompilou `Props.xnb` |
| Testes Debug / Release | PASS — **1.433/1.433** em cada configuração, 0 falhas/skips |
| `--validate-content` Release | PASS — 0 erros, 0 avisos |
| Smoke isolado Release (180 frames) | PASS — exit 0, descarte limpo, 3.589 updates / 180 frames sob throttling (contagem não é benchmark de FPS) |
| Captura Release (`--phase28-capture`, diretório vazio) | PASS (runtime) — exit 0, **58 updates / 15 frames**, 15 PNGs 480×270 RGBA opacos, save temporário isolado |
| Revisão visual do proprietário / arte final | `OWNER_VISUAL_REVIEW = NOT VERIFIED` / `BLOCKED_OWNER_ASSET` |

A Engine não foi alterada (**KEEP**); a tarefa foi exclusivamente visual no Game. A
Fase 28 continua **PARTIAL e não aceita** e a Fase 29 não foi iniciada.

## Lote final de pendências — 18/12/2026

> **Nota de superação (18/12/2026):** o ajuste de posição e acesso à estufa descrito
> acima substitui, neste relatório, as afirmações abaixo sobre novos jogos `Unrestored`,
> portal automático e métricas antigas da captura (`110 updates`) e do smoke
> (`191 updates`). As demais conclusões do lote final permanecem válidas. A execução de
> captura após o refinamento visual de `Props.png` está registrada na seção anterior
> (`58 updates / 15 frames`); as métricas `187 updates` e `57 updates` referem-se à
> execução do ajuste da estufa.

**Status: PARTIAL.** O tecnicamente verificável deste lote foi concluído, mas a Fase 28
continua aberta por decisões e arte do proprietário. `Pronto para revisão do
proprietário: NÃO`; `OWNER_VISUAL_REVIEW = NOT VERIFIED`.

### Etapa Zero — estado encontrado antes deste lote

| Pendência | Estado encontrado | Arquivos/call sites | Testes atuais | Ação mínima |
|---|---|---|---|---|
| Gate da estufa | Portal já consultava `_greenhouse.IsRestored`; troca por F3 e plantio de cultura não consultavam o gate | `DemoGame.cs`, `DemoScene.cs`, `GreenhouseRules.cs`; `GreenhouseState`/save | `GreenhouseDomainTests`, `GreenhouseMapTests` | Centralizar `CanEnterInterior`, aplicar no portal, F3 e plantio |
| Culturas na virada sazonal | Morte externa e limpeza de fertilizante básicas existiam; cultura madura multiestação ainda sobrevivia à virada | `FarmingState.AdvanceDay`, `CropDefinition.GrowsInSeason`, `CropState.IsMature` | `SeasonalCropTests` parcial | Matar cultura madura pronta para colher na virada externa e cobrir as quatro transições |
| Fertilizantes na viagem sazonal | Expiração básica existia; faltava cobertura explícita das exceções (multiestação, estufa, solo vazio) | `FarmingState.AdvanceDay`, `FarmTileState`, `GreenhouseRules` | `FertilizerDomainTests`, `SeasonalCropTests` parcial | Verificar/testar expiração externa e retenção protegida sem alterar a aplicação |
| Árvores na estufa | Plantio periférico implementado; centro sem evidência primária; nenhuma captura real das árvores | `FruitTreePlanting`, `DemoScene.TryPlantFruitTree`, `GreenhouseRules` | `FruitTreePlantingTests`, `GreenhouseDomainTests` | Validar 8 slots periféricos não sobrepostos; manter centro `NOT VERIFIED`; capturar árvores crescidas |
| Assets visuais | Ícones/atlas provisórios existiam; tilesheet da estufa na Fazenda ausente | `Phase28Icons.png`, `FruitTrees.png`, `assets.json`, `Content.mgcb`, `Farm.tmj` | `FarmingContentTests`, `ContentStructureTests` | Criar `FarmGreenhouse.png` original provisório 112×96, integrar mapa/manifesto e validar |
| `Content/` | `Audio/SoundEffects` e `Effects` ausentes; `Textures/New/` legado presente | `Content/`, `Content.mgcb`, manifesto | `ContentStructureTests` | Criar categorias reservadas com README, preservar legado e validar referências |
| Evidências visuais | Sem modo de captura e sem pacote de evidências da Fase 28 | `Program.cs`, `DemoGame.cs` | Nenhum teste de captura | Adicionar `--phase28-capture` opt-in, 15 PNGs reais e README de revisão |

### Resultado do lote

- **Gate da estufa:** `GreenhouseRules.CanEnterInterior(state)` é o ponto único e exige
  `Restored`. O portal, a troca de cena por F3 e o plantio de cultura em `DemoScene`
  consultam o gate. O estado `Unrestored/Restored` continua persistido; no ajuste de
  18/12/2026 `GreenhouseState.Default` e `FromNormalPlaySave` passaram a entregar
  `Restored` em jogo novo e saves normais, enquanto `CreateUnrestored`/`FromSaveData`
  permanecem fixtures técnicas explícitas. As capturas 09/10 mostram somente o
  gate técnico.
- **Culturas:** na virada sazonal externa real, uma cultura incompatível **ou pronta
  para colher** morre (`IsDead=true`), o fertilizante é limpo e o tile preparado é
  preservado; a planta morta é removida pela picareta. Cultura multiestação ainda em
  crescimento sobrevive com progresso e fertilizante. Solo externo vazio e fertilizado
  perde o fertilizante. A estufa preserva cultura e fertilizante até reset explícito do
  solo. A regra é idempotente por dia. A produção tem `cropA`/`cropB`
  (primavera/verão/outono); as quatro transições são cobertas com catálogo sintético.
- **Fertilizantes:** a expiração externa e as exceções foram verificadas; a estufa
  restaurada manteve o fertilizante na virada fall→winter. Não existe sprite dedicado de
  fertilizante no solo; as capturas 13/14 anotam o estado real de `FarmTileState` sobre
  os tiles de runtime, sem inventar um visual.
- **Árvores na estufa:** o plantio periférico foi validado em 8 slots não sobrepostos,
  nas quatro faixas exteriores. A captura 15 planta 8 mudas reais e avança dias reais
  até estágios variados. O plantio no centro da estufa permanece **NOT VERIFIED** por
  falta de evidência primária; não foi criada uma regra global de 18 árvores. Os 18
  slots periféricos nominais têm espaçamento 2 e footprints 3×3 imaturos que se
  sobrepõem; isso está documentado, não “corrigido” por suposição.
- **Assets:** o manifesto atual tem **46 entradas**: 42 `owner-authored` e 4
  `provisional` — `sprite.farming.fruittrees` (`Sprites/Farming/FruitTrees.png`),
  `sprite.farming.phase28icons` (`Sprites/Farming/Phase28Icons.png`),
  `tilesheet.farmgreenhouse` (`Tilesheets/FarmGreenhouse.png`) e `map.greenhouse`
  (`Maps/Greenhouse.tmj`). O novo tilesheet é original provisório, 112×96 (7×6 tiles),
  integrado a `Content.mgcb`, ao manifesto e ao `Farm.tmj`; a árvore de recurso
  `FarmTree07` foi movida para `(96,26)` e a célula bloqueante para `(97,29)`. Nenhum
  PNG autoral existente foi editado.
- **`Content/`:** `Audio/` contém `Music`, `SoundEffects`, `Ambience` e `UI`;
  `Effects/` é categoria reservada com README e sem áudio/arte falsos. O legado
  `Content/Textures/New/` (44 arquivos) foi preservado e documentado. A validação de
  conteúdo não encontrou referências quebradas.
- **Captura real:** `--phase28-capture <diretório absoluto novo/vazio>` é opt-in,
  recusa `--personal`, `--dev-tools`, saves/perfis e modos conflitantes, usa save
  temporário isolado, força execução direta e grava cada PNG com `FileMode.CreateNew`.
  As 15 capturas finais foram geradas em Release pelos passes normais do jogo, com
  **57 updates / 15 frames**, 480×270 RGBA; o cenário 7 foi renomeado para
  `07-greenhouse-accessible-farm.png`. O README do pacote documenta fixtures,
  anotações de runtime, perfil fixo `Produtor/Fazenda/Frutas`, ocultação dos marcadores
  demonstrativos legados, datas de calendário restauradas e limitações.
- **Correção de runtime:** `RebuildStaticDrawItems` passou a ignorar aspersores
  colocados antes de consultar o catálogo de props; eles são desenhados por
  `DrawPlaceables`/atlas de farming. A captura 03 coloca três aspersores reais, aplica
  irrigação real e renderiza sem crash; não foi adicionado teste unitário específico
  para esse skip.

### Verificação do lote final

- Debug: build 0 avisos/0 erros; **1.433/1.433** testes, 0 falhas/skips.
- Release: build 0 avisos/0 erros; **1.433/1.433** testes, 0 falhas/skips.
- `--validate-content` Release: **0 erros, 0 avisos**.
- Smoke isolado Release de 180 frames: exit 0, **187 updates / 180 frames**, recursos
  de cena 0/0/0, descarte limpo e `drawAllocated=0` no trecho estável.
- Capturas finais: 15 PNGs em `artifacts/phase28-owner-review/`, todos 480×270 RGBA e
  não vazios, gerados em Release com **57 updates / 15 frames**; o cenário 7 passou a
  `07-greenhouse-accessible-farm.png`.
- `git diff --check` limpo; nenhuma operação Git mutável; nenhum save pessoal ou arte
  autoral final tocado.
- O perfil de 1.800 frames **não foi repetido**: o modo de captura é opt-in e não
  participa do caminho normal. Permanece a evidência funcional anterior, sem alegação
  de 60 FPS estáveis.
- A Engine não foi alterada neste lote nem no ajuste de 18/12/2026 (KEEP); gate,
  posição/portas da estufa, sazonalidade, árvores, captura e fixtures são política do
  Game. A infraestrutura existente (`SimulationClock`, save, cena, renderer) foi
  reutilizada.

### Pendências remanescentes

Plantio no centro da estufa (`NOT VERIFIED`); arte autoral final e aprovação estética
(`BLOCKED_OWNER_ASSET`); inspeção visual/input/sandbox do proprietário
(`OWNER_VISUAL_REVIEW = NOT VERIFIED`); recarga de água da estufa; aquisição normal de
fertilizantes/mudas; Speed-Gro contra calendários nomeados; benchmark de escala e
perfil de 1.800 frames não repetido. A Fase 28 não está aceita e a Fase 29 não foi
iniciada.

---

> As seções 1–13 abaixo preservam o relatório histórico do lote anterior
> (HEAD `7136316`). Onde houver divergência de contagem, status ou pendência,
> prevalece a seção do lote final acima.

## 1. Resumo e status

| Sistema | Status | Evidência |
|---|---|---|
| A. Baseline e auditoria | PASS | build Debug/Release, 1.424 testes e conteúdo 0/0 |
| B. Ownership Engine/Game | PASS | Engine estendida apenas em `ContainerCursor` genérico; catálogo, agricultura, UI e save no Game; Engine sem referência ao Game |
| C. Qualidade de colheita | PASS (domínio/integração) | política, RNG, inventário, save, baús e hotbar; rótulo textual de qualidade |
| D. Nove fertilizantes | PARTIAL (implementação; aquisição/visual pendentes) | catálogo, aplicação, Speed-Gro, retenção, save e remoção sazonal; obtenção normal sem fonte (baú de teste em jogo novo contém os 9 fertilizantes); visual NOT VERIFIED |
| E. Três aspersores | PASS (implementação; visual NOT VERIFIED) | catálogo, itens, colocação/remoção, irrigação diária, save, ícone e sprite mundial provisórios; grant sandbox |
| F. Oito árvores frutíferas | PASS (implementação; visual NOT VERIFIED) | 16 itens, plantio/coleta/remoção integrados na cena, progresso, save global, atlas provisório e 18 posições periféricas da estufa; plantio em solo não arado corrigido no gate e na pegada 3x3; centro NOT VERIFIED |
| G. Estufa 12x10 | PARTIAL / BLOCKED_OWNER_ASSET | domínio 120 tiles, mapa real 20x16, borda, portal com gate Unrestored/Restored, desbloqueio sandbox e saves legados; recarga de água e arte final pendentes |
| H. Save e migração | PASS (schema/runtime) | árvores e estufa capturados/restaurados; saves legados sem o campo restauram a estufa; no registro histórico novos jogos começavam Unrestored (desde 18/12/2026 `Default`/`FromNormalPlaySave` carregam `Restored` e `Unrestored` é fixture técnica) |
| I. Integração/regressão | PASS (automatizado) | 1.424 testes; validação visual parcial |
| J. Testes Debug/Release | PASS | 1.424/1.424 em cada configuração, 0 falhas/skips |
| K. Visual/manual/assets | PARTIAL / BLOCKED_OWNER_ASSET | captura real da estufa; dois atlas provisórios novos; qualidade/fertilizante/aspersor/árvore/morte sazonal/baú/portas sem inspeção manual |
| L. Documentação | PASS | PROGRESS, ARCHITECTURE, GUIDE, README, PHASE28_TEST_PLAN e este relatório atualizados |
| M. Git/Fase 29/arte | PASS | nenhuma operação Git mutável, nenhum PNG existente editado, Fase 29 não iniciada |
| N. Baú/portas e plano de testes | PASS (automatizado/smoke); manual NOT VERIFIED | baú em frente à casa em `(84,12)` com 28 itens de teste só em jogo novo; `requiresInteraction` e hitbox 32×16 nas portas da casa; plano em `PHASE28_TEST_PLAN.md` |
| O. Plantio de árvores (bug do proprietário) | PASS (automatizado); manual NOT VERIFIED | `StartToolAction` aceita `Sapling`/`Fertilizer`; `FruitTreePlanting` valida solo não arado, 3x3, estufa e consome 1 muda; jogador não bloqueia mais o plantio adjacente |
| P. Clique direito acumulativo (bug do proprietário) | PASS (automatizado); manual NOT VERIFIED | `ContainerCursor` com política acumula 1 por clique até `MaxStack` com identidade/qualidade e colocação atômica; baú e `InventoryEdit` acumulam no cursor; slot vazio/diferente/cheio é no-op |
| Q. Crash da devtools ao alterar/avançar dia (bug do proprietário) | PASS (automatizado/programático); clique X11 real pós-correção NOT VERIFIED | `TryCreateDateOverrideCandidate` sincroniza farming/árvores e clima determinístico, rejeita alvo atrasado/chuva com solo seco sem lançar; `ApplyDomainOverride` preserva estado em falha; transição entrega coleção candidata à cena; 4 regressões em `DeveloperDateOverrideTests` |

**Status geral: PARTIAL.** Qualidade, fertilizantes, aspersores, árvores frutíferas e
estufa têm implementação integrada e testada; a estufa tem domínio, mapa real, portal
bidirecional com gate Unrestored/Restored, desbloqueio isolado no sandbox e migração de
saves legados. A Fase 28 permanece aberta porque a recarga de água da estufa, a aquisição normal de fertilizantes/mudas, a arte
autoral final, a inspeção visual manual, a divergência de árvores no centro, a validação
de Speed-Gro contra calendários nomeados e o benchmark em escala ainda não estão
fechados. Os dois bugs reportados pelo proprietário foram corrigidos e cobertos por
testes automatizados, mas a validação manual de input continua pendente. Não há aceite
da fase.

## 2. Estado inicial

- Branch `main`, HEAD `7136316`, sete commits à frente de `origin/main`.
- Baseline: Debug e Release 0 avisos/0 erros, **1.297/1.297** testes, `--validate-content` 0/0.
- Agricultura existente limitada a quatro culturas, umidade por tile, inventário de 12
  slots sem qualidade, sem fertilizante, aspersor, árvore frutífera ou estufa.
- Nenhuma falha preexistente observada.
- Trabalho anterior da Fase 27 preservado; nenhum save pessoal ou asset autoral existente
  tocado.

## 3. Auditoria KEEP / EXTEND / NEW

| Responsabilidade | Classificação | Dono |
|---|---|---|
| Relógio, calendário, transição de dia, terreno, colisão, save e renderização | KEEP | Engine/Game existentes |
| `FarmingSession`, `FarmingState`, inventário, UI, save e runner | EXTEND | Game |
| Qualidade, fertilizante, crescimento efetivo, aspersores, árvores, estufa e atlas de ícones/árvores | NEW | Game |
| `ContainerCursor` (acumulação por política e colocação atômica) | EXTEND (genérico) | Engine (`Containers/ContainerTransfer.cs`) |
| Contrato de fade, célula de tile em destino e testes Engine-only | KEEP (sem alteração na F28) | Engine |

A Engine não referencia o Game. Nenhum tipo agrícola foi criado na Engine. A única
alteração de fonte da Engine neste lote foi a extensão genérica de `ContainerCursor`
para acumular retiradas compatíveis via `IContainerPolicy` e recusar colocação parcial
atomicamente; `ItemCatalogContainerPolicy`, `ChestSession`, `InventoryEdit`,
`FruitTreePlanting` e todas as regras agrícolas/UI permanecem no Game. A infraestrutura
existente (`SimulationClock`, `WorldState`, `AreaWorldState`, `PlacedObjectState`,
`TileMap`, colisão, renderização, `JsonSaveStore` e o runner de transição) foi suficiente
para o restante.

## 4. Implementações

### Qualidade

- `CropQuality { Normal, Silver, Gold, Iridium }` e `CropQualityPolicy` com a fórmula e
  a ordem sequencial da referência (Ouro→Prata→Normal; Irídio→Ouro→Prata com Deluxe).
- `FarmingQualityRandom` determinístico por área/tile/dia/fase (SplitMix64/FNV).
- Qualidade decidida na colheita, incluída na identidade do slot; qualidades diferentes
  não fundem. Inventário, baús, save, hotbar e tooltip preservam/expõem a qualidade.
- `FarmingSkill.Level` é ponto de consulta com nível 0; sem XP/UI, para a Fase 33.
- O fertilizante de qualidade participa do roll via
  `FertilizerCatalog.QualityLevel(tile.FertilizerId)`.

### Fertilizantes

- Nove IDs camelCase e catálogo tipado: Quality Basic/Quality/Deluxe, Speed-Gro,
  Deluxe Speed-Gro, Hyper Speed-Gro, Retaining Basic/Quality/Deluxe.
- Um fertilizante por tile em `FarmTileState.FertilizerId`; aplicação contextual,
  rejeição sem consumo, janelas Basic/Quality antes da emergência e Deluxe em qualquer
  estágio.
- `FarmingGrowth.EffectivePhaseDays` aplica orçamento `ceil(total × modificador)`,
  redução em ordem, três passagens e mínimo de um dia por fase; regrowth não é reduzido.
- Retenção 33/66/100% determinística por área/tile/dia, apenas sobre água existente.
- Na virada para uma estação externa não permitida, uma planta viva seca
  (`CropState.IsDead = true`), o fertilizante do tile é removido e a planta morta
  permanece removível pela picareta; o fertilizante em solo externo vazio também
  expira. Cultura madura sobrevive enquanto a estação seguinte for permitida. A estufa
  protegida preserva planta e fertilizante.
- Persistência no save por tile e mensagens dedicadas no JSON/validador.
- Cada fertilizante tem `iconFrame` no atlas provisório de ícones; a obtenção normal em
  jogo continua **PARTIAL** (sem loja, crafting ou grant sandbox específico).

### Aspersores

- `SprinklerCatalog`: 4 ortogonais, 8 no anel 3x3 e 24 na área 5x5, sem o tile central.
- `SprinklerIrrigation.Apply` percorre objetos persistidos no `WorldState`, irriga apenas
  solo arado/seco e é idempotente.
- `DayTransitionRunner` aplica a irrigação depois de `PrepareFarming` e antes da chuva,
  em todas as áreas persistentes.
- `PlaceableCatalog`, três itens, ícone no atlas provisório e sprite mundial por
  `FarmingIconAtlas.SprinklerWorldFrame`; colocação/retirada via fluxo contextual. O
  sandbox `--dev-tools` concede um aspersor de cada tipo.

### Árvores frutíferas

- Oito espécies, catálogo, estágios de 28 dias em quatro fases, multiplicadores de muda
  1/2/3/5 e qualidade por idade pós-maturidade.
- Plantio 3x3, produção máxima de três frutos, coleta atômica e remoção por machado ou
  enxada. Machado em muda no primeiro estágio devolve apenas a muda original com sua
  qualidade, sem madeira; nos demais estágios devolve madeira e muda. `FruitTreeCollection`
  e DTO de save com limite 512.
- Integração completa na `DemoScene`: plantio por `UseTool`, colheita por `CheckAction`,
  remoção por machado/picareta, inventário global, hotbar/menu com ícones, save global em
  `DemoGame` e avanço diário idempotente por `LastAdvancedDay`.
- `FruitTrees.png` (128x384; 8 espécies x 4 estágios de 32x48 px) desenhado pela cena via
  `FruitTreeAtlas`. Arte provisória, sujeita a substituição autoral.
- Na estufa, o plantio é restrito por `GreenhouseRules.CanPlantFruitTree` às 18 posições
  periféricas e usa `allowEdgeOverhang` para permitir as bordas do mapa sem alterar a
  regra padrão de 3x3 no restante do mundo.

### Estufa

- Domínio 12x10 = 120 tiles, moldura de um tile, faixa externa de dois tiles e 18
  posições periféricas; estado Unrestored/Restored, regras sem estação/chuva e DTO v1.
- Mapa real `Content/Maps/Greenhouse.tmj` 20x16, clima `protected`, interior de grama
  farmable 12x10 em (4,3), piso/parede de madeira de um tile com vão de saída, exterior
  de terra e contorno de pedra. Usa apenas tilesets existentes; nenhum PNG existente foi
  editado.
- Portal `Farm.tmj → greenhouse/start` e volta `greenhouse/toFarm → farm/greenhouseDoor`
  ligados no grafo; `settings.json` inclui o mapa e `farmland.json` registra os 120 tiles.
- Novos jogos começam com `GreenhouseState.Default` (`Unrestored`); o portal bloqueia a
  entrada enquanto `!_greenhouse.IsRestored` com a mensagem de restauração pendente.
  Saves anteriores sem o campo usam `GreenhouseState.FromLegacySave()`, que restaura a
  estufa para não bloquear progresso legado. O sandbox `--dev-tools` oferece
  `Desbloquear estufa (sandbox)` e grava somente no save de teste selecionado.
- A recarga do regador no ponto de água da estufa ainda é apenas um
  marcador visual e não está integrada. O gate fica no portal; a troca diagnóstica de cena
  (F3) não consulta o estado e o plantio de cultura na cena não chama
  `GreenhouseRules.CanPlantCrop`.
- Runtime carregou a estufa com 300/900 frames e descarte limpo; a captura
  `greenhouse2-0010.png` mostra a borda de madeira, o piso externo e o interior.
- Divergência de árvores no centro da Wiki: **NOT VERIFIED**, não implementada.

> **Nota de superação (18/12/2026):** registro histórico do lote anterior. O lote final
> centralizou o gate em `GreenhouseRules.CanEnterInterior` (portal, F3 e
> `DemoScene.PlantSeed`), e o ajuste do proprietário de 18/12/2026 moveu a estufa para
> `x73..79,y6..11` a oeste da casa, tornou as portas `toGreenhouse`/`toFarm` interativas
> (`requiresInteraction=true`) e passou a carregar `Default`/`FromNormalPlaySave` como
> `Restored`, restando `Unrestored` como fixture técnica. Permanecem pendentes a
> recarga de água e o centro da estufa.

### Ajuste de teste: baú em frente à casa e portas interativas

- O prop `chest` saiu de `Farmhouse.tmj` (a célula `(22,4)` voltou a ser livre) e foi
  para `Farm.tmj` no tile `(84,12)` (px `1344,192`), à direita da porta e encostado à
  fachada; a célula também é sólida em `Obstacles` (42 células sólidas autorais).
  Mantiveram-se `entityId=chest.farmhouse` e `containerId=farmhouse.chest` para
  compatibilidade de saves.
- `Phase28TestChest` (Game) concentra a lista determinística de 28 itens: 9
  fertilizantes ×15, 3 aspersores ×3, 8 mudas ×5 e 8 frutas ×5, todos em pilhas que
  cabem no `maxStack` e ocupando 28 dos 36 slots. `DemoGame.InitializeChests` chama
  `Phase28TestChest.Populate` somente no caminho de jogo novo; `RestoreLoadedData`
  substitui o `ChestStore` pelo conteúdo salvo, sem reaplicar a semente em saves
  legados/restaurados.
- `MapAssets.Transition` ganhou o booleano opcional `requiresInteraction` (default
  `false`; valor de tipo inválido é rejeitado). `toFarmhouse` (Farm) e `toFarm`
  (Farmhouse) declaram `true`; os portais da estufa permanecem automáticos neste
  registro histórico (desde 18/12/2026 as portas da estufa também declaram
  `requiresInteraction=true` e exigem `CheckAction`).
- A região `toFarmhouse` encolheu de 32×32 para 32×16 na linha 12 (colunas 82–83),
  cobrindo só o vão visual da porta; `toFarm` mantém 32×16 no vão da casa (colunas
  15–16, linha 20).
- `DemoScene.Update` ignora transições `RequiresInteraction` no teste de contato
  automático. O `CheckAction` (X/clique direito) verifica `TransitionInteraction.Find`
  depois de NPC/coleta/colheita/baú/diálogo e antes de previsão/cama/NPC mais próximo,
  aceitando o jogador sobre o retângulo da porta ou mirando um tile que o sobreponha;
  portais automáticos não são retornados por esse helper. As dicas de
  `settings.json` mencionam a porta.
- `TransitionInteractionTests` cobre flag/hitbox, entrada/saída só por interação,
  rejeição de linhas vizinhas e portais da estufa; `ChestTests` cobre a semente de 28
  itens, os 8 slots livres, quantidades válidas e round-trip de save. `FarmMapTests` e
  `ContentStructureTests` foram atualizados para as novas contagens e posições.
- O `README.md` e o roteiro manual foram atualizados; o plano completo (automatizado,
  conteúdo, smoke, sandbox, checklist de baú/portas e critérios de evidência) está em
  [`PHASE28_TEST_PLAN.md`](PHASE28_TEST_PLAN.md). A execução manual e a aprovação
  visual continuam **NOT VERIFIED / BLOCKED_OWNER_ASSET**.

### Correções dos bugs reportados pelo proprietário (plantio e clique direito)

- **Plantio de árvores frutíferas:** `DemoScene.StartToolAction` só aceitava
  `Tool`/`Seed`/`Sprinkler`, rejeitando `Sapling` e `Fertilizer` com `NotFarmland` antes
  de `ResolveToolImpact`. O gate agora usa `FarmingActions.AcceptsToolAction`, que
  inclui `Sapling` e `Fertilizer`. `TryPlantFruitTree` foi separado no helper Game
  `FruitTreePlanting`: `IsSiteEligible` rejeita solo arado (`IsTilled`, regra da Wiki:
  árvore frutífera é plantada diretamente em solo não arado) e, na estufa, exige
  `GreenhouseRules.CanPlantFruitTree` (estado restaurado + slot periférico); `TryPlant`
  valida inventário, site, limites/3x3/ocupação via `FruitTreeCollection.Plant` e só
  então consome exatamente 1 muda. A pegada 3x3 não rejeita mais o jogador: em Stardew o
  jogador fica adjacente ao tile central e não é obstáculo para a muda. Na Fazenda o
  predicado de bloqueio continua `DynamicObstacleGrid.IsSolid`; na estufa usa
  `IsOccupied` (apenas bloqueadores dinâmicos, com limites do mapa) e
  `allowEdgeOverhang=true`, porque as posições periféricas ficam sobre a estrutura
  estática do mapa.
- **Clique direito no baú e no inventário:** o comportamento de referência decompilado
  (`InventoryMenu.rightClick`) tira 1 item quando o cursor está vazio e, com cursor
  ocupado, apenas acumula +1 de uma pilha empilhável compatível enquanto houver
  capacidade; slot vazio, item diferente ou cursor cheio não fazem nada (o clique
  direito nunca deposita no slot). Na Engine, `ContainerCursor` ganhou construtor com
  `IContainerPolicy?`, `TryPickup` passa a acumular retiradas unitárias compatíveis
  (mesmo `ItemId` e atributos, o que inclui qualidade) até `MaxStack` sem mutar em
  recusa, e `TryPlace`/`TryReturn` pré-validam a capacidade inteira para não mover
  parcialmente antes de um falso. Também foi corrigido o caso de retirada de pilha
  inteira (`WithQuantity(0)` não é mais construído). `ChestSession` passou a usar
  `ContainerCursor`; `Take(single:true)` acumula com cursor ocupado, `Place`/`Resolve`
  preservam a atomicidade e `DemoGame.UpdateChest` removeu o guard `Held is null`.
  `InventoryEdit.Transfer(single:true)` com cursor ocupado retira 1 de um slot
  compatível e acumula no cursor; slot vazio, item/qualidade diferente ou cursor no
  máximo retornam falso sem mutar; o clique esquerdo mantém troca/merge/depósito.
- **Testes e evidência:** `FruitTreePlantingTests` cobre gate, solo não arado da
  Fazenda com `Farm.tmj` real, 3x3 bloqueada/sobreposta, consumo de 1 muda, estufa
  restaurada/periférica/centro e estado não restaurado; `ContractTests` cobre acumulação
  e recusa atômica de `ContainerCursor`; `ChestTests` cobre múltiplos cliques direitos
  no inventário/baú, identidade de qualidade e limite `MaxStack`; `PlayerMenuTests` cobre
  acúmulo de 1 em 1, no-op e cursor cheio. A validação manual do input físico e o
  aceite visual permanecem **NOT VERIFIED** (o agente não executou jogo interativo).

## 5. Migração e persistência

- `InventorySlot` ganhou `Quality` com default Normal e
  `InventorySlotSaveData.Quality` com default Normal; slots antigos carregam como Normal.
- `FarmTileSaveData.FertilizerId` é opcional/null; `FarmTileSaveData.Crop.IsDead` é
  opcional e saves antigos permanecem válidos. `CropState.IsDead` é validado sem
  `IsRegrowing`/regrow pendente.
- `DemoSaveData` ganhou `Greenhouse` e `FruitTrees` opcionais, ignorados quando nulos,
  com validação. `Capture` recebe esses estados; `DemoGame.CaptureGameState` e
  `RestoreLoadedData` capturam/restauram `_greenhouse` e `_fruitTrees`, e o
  `DayTransitionRunner` avança a coleção de árvores e publica o candidato.
- `GreenhouseSaveData` é validado por versão, área e estado; ausência do bloco em save
  legado resulta em `GreenhouseState.FromLegacySave()` (restaurado). Desde o ajuste de
  18/12/2026, `GreenhouseState.Default` também nasce restaurado e
  `DemoGame.RestoreLoadedData` usa `FromNormalPlaySave(data.Greenhouse)`, promovendo
  qualquer save normal (inclusive `Unrestored` persistido) a `Restored`; `FromSaveData`
  estrito permanece para a fixture técnica `CreateUnrestored()`.
- `LastAdvancedDay` das árvores é persistido, validado e restaurado para impedir avanço
  duplicado do mesmo dia.
- Nenhum save pessoal foi lido ou gravado nos testes; todas as provas usaram diretórios
  temporários isolados em `/tmp/opencode`.

## 6. Testes e comandos

Comandos executados com o SDK em `~/.local/share/ccchaos/dotnet`:

```sh
dotnet build CCChaos.sln -c Debug --no-restore -m:1
dotnet test --solution CCChaos.sln -c Debug --no-build
dotnet build CCChaos.sln -c Release --no-restore -m:1
dotnet test --solution CCChaos.sln -c Release --no-build
dotnet run --project src/CCChaos.Game -c Release --no-build -- --validate-content
dotnet run --project src/CCChaos.Game -c Release --no-build -- --frames 180 --save-directory DIR
```

Resultados desta revisão:

- Debug: build 0 avisos/0 erros; **1.424/1.424** testes, 0 falhas/skips.
- Release: build 0 avisos/0 erros; **1.424/1.424** testes, 0 falhas/skips.
- `--validate-content`: **0 erros, 0 avisos**; o validador agora cobre
  `iconTextureAsset`/`Phase28Icons` (128x64), `FruitTrees` (128x384) e o manifesto de 45
  entradas.
- 127 testes novos em relação ao baseline de 1.297 (inclui as 4 regressões de
  `DeveloperDateOverrideTests`): qualidade,
  fertilizante, aspersores, árvores frutíferas, estufa/mapa, ícones/atlas,
  estações/morte sazonal, remoção por picareta, gate/migração, integração da colheita, o
  ajuste de baú/portas (`TransitionInteractionTests` e o teste de semente do baú em
  `ChestTests`) e as regressões de plantio/clique direito (`FruitTreePlantingTests`,
  `ContractTests`, `ChestTests`, `PlayerMenuTests`).
- Smoke isolado de 180 frames em Release após a correção da devtools: exit 0,
  `214 updates, 180 frames`, recursos de cena 0/0/0, descarte limpo e `drawAllocated=0`
  no trecho estável; save temporário em `/tmp/opencode/fix-smoke`.
- Caminho do handler da devtools exercitado programaticamente para override de data,
  avanço canônico e override+avanço, sem exceção e com save/transições válidos; o
  clique X11 real pós-correção ficou `NOT VERIFIED` no ambiente mutter/Wayland.
- Perfil isolado de 1.800 frames em Release (`--profile 1800 --save-directory
  /tmp/opencode/f28-profile-1797504751`): a tentativa excedeu 300 s em primeiro plano e
  concluiu em background com exit 0, **22.995 updates / 1.800 frames**, descarte limpo
  e `drawAllocated=0` nos quatro cenários. A apresentação sofreu throttling em três
  cenários (intervalos ~1.001 ms, FPS ~1; apenas `farmStable` atingiu 58,96 FPS / 60,15
  UPS, com `updates=101, draws=99` e 1.536 B de update); `inactiveUpdates=503`, GC
  4/2/1, `managedBytes=24.467.096`, `workingSetBytes=186.388.480`. Trata-se de evidência
  funcional/descarte sob throttling, não de 60 FPS estáveis em todos os cenários; o
  baseline anterior de 1.800 frames teve descarte limpo, 60 FPS/UPS e `drawAllocated=0`.
  Log inicial preservado em `/home/chayoss/.local/share/opencode/shell/8137fdf9a7c8de6a4d51e79c77e2ee516b2627ec/sh_283a1d614001ZPEjbRLQ1D7UQ0.out`.
- Nenhum teste falhou ou foi marcado skip na execução final. Falhas intermediárias de
  fixture legada e expectativas de Speed/estágio 1 foram corrigidas antes da contagem
  final.

## 7. Engine-only

A infraestrutura existente (`WorldState`, `SimulationClock`, `TileMap`, colisão,
renderização, `ItemContainer`/`ContainerTransfer`) foi suficiente para o domínio. A única
alteração de fonte em `src/CCChaos.Engine` neste lote foi a extensão genérica de
`ContainerCursor` em `Containers/ContainerTransfer.cs`: construtor opcional com
`IContainerPolicy`, acumulação de retiradas compatíveis em `TryPickup` até `MaxStack`,
pré-validação atômica em `TryPlace`/`TryReturn` e correção da retirada de pilha inteira.
Nenhum tipo de item, qualidade, agricultura ou UI entrou na Engine; `CCChaos.Engine`
continua sem referência a `CCChaos.Game`. `SprinklerIrrigation` usa
`WorldState`/`AreaWorldState` já existentes; `FarmingIconAtlas`, `FruitTreeAtlas`,
`ItemCatalogContainerPolicy`, `ChestSession`, `InventoryEdit` e `FruitTreePlanting` são
Game. Contratos Engine-only (incluindo a acumulação do cursor) permanecem cobertos por
`CCChaos.Engine.Contracts.Tests`.

## 8. Conteúdo e assets

Os assets provisórios da Fase 28 estão registrados em `Content.mgcb` e `assets.json`
(`state: "provisional"`, 4 entradas entre 46) e validados por dimensão:

| Asset | Estado | Especificação atual | Consumidor |
|---|---|---|---|
| `Sprites/Farming/Phase28Icons.png` | provisório, 128x64 | 8 colunas x 4 linhas de 16 px; 28 ícones de item (frames 0–27), 3 aspersores colocados (28–30) e planta morta (31) | hotbar, menu, cena |
| `Sprites/Farming/FruitTrees.png` | provisório, 128x384 | 4 estágios x 8 espécies de 32x48 px | `DemoScene`/árvores |
| `Tilesheets/FarmGreenhouse.png` | provisório, 112x96 | 7x6 tiles (42 tiles, `firstgid=193` no `Farm.tmj`); estufa exterior provisória | mapa/cena |
| `Maps/Greenhouse.tmj` | provisório | mapa 20x16 com tilesets existentes e interior 12x10 | área/portal |

Arte autoral final ainda necessária para: 9 ícones de fertilizante, 3 ícones e 3 sprites
de aspersor colocado, 8 frutos, 8 mudas/estágios de árvore frutífera, estufa
externa/interna final e portais, e eventual indicador visual de qualidade (hoje a
qualidade é rótulo textual). Nenhum PNG/atlas existente foi editado por este lote; os
três PNGs provisórios e o mapa entram no pacote como arte provisória. Fora do conjunto
provisório, os recortes de baú `(48,16,16,16)`, casa `(64,0,96,112)` e cama
`(16,0,48,16)` do atlas legado `Props.png` foram refinados pelo agente em 18/12/2026
sob autorização explícita e pontual do proprietário, mantendo dimensões, crops e os
demais recortes; o manifesto e a entrada `sprite.objects.props` (`owner-authored`) não
foram editados, e a aprovação estética segue pendente (`OWNER_VISUAL_REVIEW = NOT
VERIFIED`).

## 9. Validação manual

A estufa foi capturada em runtime (`greenhouse2-0010.png`) com borda de madeira, piso
externo, interior de grama e jogador. Não há captura manual de qualidade, fertilizante
aplicado, aspersor irrigando/colocado, árvore com fruto, planta morta ou virada sazonal.
A matriz visual desses sistemas permanece **NOT VERIFIED / BLOCKED_OWNER_ASSET**. Build e
testes não provam aparência, legibilidade, posicionamento, escala, colisão visual ou
sensação de jogo. Também não foram executados manualmente pelo agente o baú externo, a
semente de jogo novo, a hitbox reduzida nem a entrada/saída interativa das portas; o
smoke apenas carrega a Fazenda e não abre baú nem exercita input físico. O roteiro
detalhado está em [`PHASE28_TEST_PLAN.md`](PHASE28_TEST_PLAN.md). A validação manual e
o aceite estético são do proprietário.

## 10. Performance

- Irrigação de aspersores ocorre apenas na transição diária, não por frame.
- Árvores/estufa são domínio de processamento diário; nenhuma varredura global por frame
  foi adicionada.
- O smoke de 180 frames após a correção da devtools confirmou descarte limpo (`214
  updates / 180 frames`) e `drawAllocated=0` no trecho estável.
- O ajuste de baú/portas e as correções de plantio/clique direito não adicionaram
  varredura por frame: a semente do baú ocorre na criação de jogo novo,
  `TransitionInteraction.Find` é chamado somente no `CheckAction`, o plantio ocorre na
  ação contextual e `ContainerCursor` é usado apenas em eventos de clique; o perfil de
  1.800 frames não foi reexecutado após esses ajustes.
- O perfil de 1.800 frames do baseline da Fase 28 registrou descarte limpo, 60 FPS/UPS e
  `drawAllocated=0`. A execução pós-integração concluiu com exit 0 (22.995 updates /
  1.800 frames), descarte limpo e `drawAllocated=0` nos quatro cenários, mas sofreu
  throttling de apresentação próximo de 1 FPS em três cenários e `inactiveUpdates=503`;
  apenas `farmStable` manteve ~59 FPS / 60 UPS. O resultado é funcional, não benchmark de
  frame time; o log inicial foi preservado.
- Não há benchmark específico de aspersores/árvores com milhares de instâncias; o custo
  diário permanece **PARTIAL / NOT VERIFIED** em escala.

## 11. Pendências

1. ~~Conectar a captura/restauração global de `Greenhouse` e `FruitTrees` no `DemoGame`.~~
   Concluído: `CaptureGameState`/`RestoreLoadedData` e o runner cobrem ambos.
2. ~~Integrar aspersores ao caminho contextual e a uma fonte sandbox.~~
   Concluído: `PlaceableCatalog`, três itens, colocação/retirada, ícone/sprite provisórios
   e grant `--dev-tools`.
3. ~~Integrar árvores frutíferas a `DemoScene`, inventário e save global.~~
   Concluído: 16 itens, plantio/coleta/remoção, atlas provisório, persistência global e
   18 posições periféricas na estufa.
4. ~~Integrar o estado Unrestored/Restored à abertura do portal e ao sandbox isolado.~~
   Concluído para o portal e para `Desbloquear estufa (sandbox)`, com `FromLegacySave`
   para saves antigos. O bloqueio do atalho diagnóstico F3 e a validação de
   `CanPlantCrop`/`CanEnterInterior` no plantio foram concluídos no lote final, e o
   ajuste de 18/12/2026 tornou `Default`/`FromNormalPlaySave` restaurados e as portas da
   estufa interativas. Permanece pendente a
   recarga de água no ponto de água da estufa.
5. Decidir a divergência de árvores no centro da estufa com evidência da versão 1.6.15;
   hoje **NOT VERIFIED**, não implementada.
6. ~~Implementar morte/sobrevivência sazonal de culturas externas e remoção sazonal de
   fertilizante com testes.~~ Concluído com estações `spring/summer/fall`, morte externa
   em virada para estação não permitida, remoção de fertilizante, planta morta removível
   pela picareta e preservação na estufa protegida. A validação de Speed-Gro contra
   calendários nomeados de Stardew (Blue Jazz, Parsnip, Cauliflower, Blueberry, Starfruit,
   Ancient Fruit) permanece **NOT VERIFIED**, pois o catálogo atual tem apenas `cropA` e
   `cropB`.
7. Obter/validar a arte autoral final listada na seção 8, incluindo os dois atlas
   provisórios e o mapa/tiles da estufa; aprovação estética é do proprietário.
8. Prover aquisição normal (ou grant sandbox) para fertilizantes e mudas; hoje só
   aspersores e a estufa têm ação no sandbox, e não há loja/crafting. O baú em frente à
   casa semeia os 28 itens apenas em jogo novo como apoio de teste manual; isso não é
   uma fonte de aquisição de gameplay e não sobrescreve saves restaurados.
9. Executar inspeção visual dos sistemas restantes, o checklist manual do baú externo e
   das portas (`PHASE28_TEST_PLAN.md`) e fazer benchmark de escala para
   aspersores/árvores. O perfil pós-integração de 1.800 frames foi executado (exit 0,
   descarte limpo, `drawAllocated=0`), mas ficou sob throttling em três cenários e não
   foi repetido após o ajuste de baú/portas; não é evidência de 60 FPS estáveis.
10. Executar `--dev-tools`, smoke e inspeção manual de input/visual segundo
    `PHASE28_TEST_PLAN.md`; o agente executou apenas automatizado e smoke isolado.
11. Validar manualmente o plantio de muda em solo não arado da Fazenda (inclusive no
    tile adjacente ao jogador) e a acumulação de clique direito no baú e no menu; os
    testes automatizados cobrem domínio/regra/cenário headless, não o binding físico.
    Observação não corrigida: os 18 slots periféricos da estufa têm espaçamento 2 e
    vizinhos compartilham uma linha/coluna do 3x3 sob a regra atual de não sobreposição;
    decidir com o proprietário se o layout ou a regra da estufa deve mudar.

## 12. Git

- Branch `main`, HEAD `7136316`, sete commits à frente de `origin/main`.
- **Nenhuma operação Git mutável** foi executada: sem add, commit, tag, push, reset,
  clean, checkout, switch, rebase, merge ou cherry-pick.
- 71 arquivos rastreados modificados, 40 remoções rastreadas (migração de `Data/` e
  texturas para `Content/`) e 39 entradas não rastreadas de qualidade, fertilizante,
  aspersores, árvores, estufa, mapa, atlas provisórios, manifesto, documentos, testes,
  novos arquivos do ajuste (`TransitionInteraction.cs`, `Phase28TestChest.cs`,
  `TransitionInteractionTests.cs`, `PHASE28_TEST_PLAN.md`) e deste lote
  (`FruitTreePlanting.cs`, `FruitTreePlantingTests.cs`), totalizando 150 entradas;
  `git diff --check` limpo.
- Os dois PNGs de referência do proprietário continuam não rastreados e intactos.

## 13. Próxima fase

A Fase 29 (economia/lojas/preços) **não foi iniciada**. Qualquer início exige autorização
explícita do proprietário. A Fase 28 permanece aberta até arte final, validação manual
(incluindo o checklist de baú/portas de `PHASE28_TEST_PLAN.md`), aquisição e pendências
de estufa/Speed-Gro serem concluídas e aceitas.
