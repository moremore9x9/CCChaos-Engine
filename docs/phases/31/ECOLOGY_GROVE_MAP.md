# Mapa Bosque Ecológico (`ecologyGrove`) — Fase 31

Mapa original de validação integrada da Fase 31, carregado pelo runtime real com os
mesmos serviços de mapas, colisão, interação, clima, calendário, forragem, inventário,
save e renderização dos demais mapas. **Não é uma região de progressão** (Fase 45) e
não cria conteúdo ou regras exclusivas: usa o mesmo `ForagingCatalog`/`foraging.json`
de qualquer mapa, apenas com os metadados e a composição ecológica necessários para
exercitar todas as famílias da fase.

- **Arquivo:** `src/CCChaos.Game/Content/Maps/EcologyGrove.tmj` (60×42 tiles de
  16×16 = 960×672 px; `mapId: ecologyGrove`, `climate: outdoor`,
  `contentRevision: phase31-1`).
- **Gerador determinístico (editar o script, nunca o `.tmj` à mão):**
  `docs/phases/31/build_ecology_map.py` — gera o mapa e, de forma idempotente, a
  trilha sul/placa na `Farm`: trilha de terra em `x=60..61`, `y=59..74` no mesmo
  padrão do caminho vertical existente, transição de contato `toEcologyGrove` em
  (60,74) 2×1 (`requiresInteraction: false`, `targetSpawn: fromFarm`), retorno
  `fromEcologyGrove` em (60,72) e placa `sign.ecologyTrail` em (59,73) com obstáculo
  sólido (o antigo portal/placa do leste em (86,19)/(87,21)/(85,18) foi removido).
  O portal do mapa `toFarm` (3,36, `CheckAction`) leva de volta a
  `farm/fromEcologyGrove`, tornando a entrada/saída reversível e isolada de qualquer
  progressão; o marcador `ecologyGrove` também consta em `PlayerMenuMap`/mapa
  ilustrado e em `settings.json`/`title-text.json` (“Bosque Ecológico” / “Ecology
  Grove”).
- **Tilesets:** `EcologyTerrain` (128×128, 8×8 tiles 16×16: `grass`, `meadow`,
  `forestFloor`, `wetGround`, `sand`, `soil`, `eventMoss`, `water`; cada linha com
  variantes de borda) com sazonais `EcologyTerrainSeason1..3` (verão/outono/inverno)
  resolvidos por `MapAssets.SeasonalAsset`; `FarmProps` é reutilizado para os
  obstáculos colocados/props. Semântica de terreno em `ForagingCatalog`/mapa:
  `eventMoss` não é farmável; `water` é sólido; `sand`/`wetGround`/`forestFloor` etc.
  seguem `TerrainSemantics`.
- **Arte:** provisória original gerada por
  `docs/phases/31/art/generate_foraging_art.py`, registrada como `provisional` em
  `Content.mgcb`, `Content/Manifests/assets.json` e
  `docs/phases/31/art/art_manifest_provisional.json`; previews 4×/6× em
  `docs/phases/31/art/`. Em 27/12/2026 o proprietário declarou a Fase 31 **aceita**
  (commit local e tag `phase-31`, sem push) com a arte provisória preservada; a
  aprovação estética final e a arte final continuam exclusivas do proprietário, e a
  revisão estética/manual do agente permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED`.
- **Acesso para testes (fade out/fade in):** abra o jogo com save temporário isolado
  (`--save-directory "$(mktemp -d /tmp/opencode/...)"`), desça pela trilha sul da
  `Farm` (`x=60..61`, `y=59..74`) até a borda inferior; ao entrar no gatilho de
  contato `toEcologyGrove` em (60,74), a tela faz fade out (420 ms), a cena é
  publicada no preto com o jogador em `ecologyGrove/fromFarm` e faz fade in (320 ms),
  com relógio/gameplay congelados e input suprimido até soltar as teclas/mouse. O
  mesmo fade de `ScreenFade` (`_areaFade`) vale para portas e portais interativos
  (casa, estufa e retorno `toFarm` em (3,36) do Bosque, por `CheckAction`), sem
  click-through nem transição duplicada. Ao voltar do Bosque, o jogador surge em
  `fromEcologyGrove` (60,72), acima do gatilho, sem reentrada imediata. A captura
  runtime usa o mesmo mapa via `--phase31-capture`. Nenhum save pessoal é acessado.

## Legenda das zonas (coordenadas em tiles, limites superior/inferior exclusivos)

| Zona (`zoneKind`) | Retângulo x,y,w,h | Tiles / terreno | Metadados e fontes autoradas | Cenários e testes que exercita |
|---|---|---|---|---|
| **Clareira / pradaria** (`clearing`) — (2,2,24,13) | x 2–25, y 2–14 | `grass` e `meadow` (válidos), caminhos e 2 obstáculos colocados | Pool `clearing_spring/summer/autumn/winter` (chão, 1 item); obstáculos em (24,13) e na borda da clareira; placa em (38,12) no limite externo; spawn `start` (7,36) e `fromFarm` (7,37) fora da zona | Coletáveis comuns e pools sazonais; orçamento/limite ativo (24), espaçamento mínimo 2 e distância mínima 3 do jogador; tiles ocupados/objeto colocado/inacessível; inventário cheio; save/load e retorno ao mapa (`ForagingSpawnTests`, `ForagingMapTests`, `ForagingInventoryTests`, `ForagingPersistenceTests`, `ForagingBalanceTests`) |
| **Bosque multi-espécie** (`grove`) — (28,2,17,13) | x 28–44, y 2–14 | `forestFloor` com faixa de `grass`, 2 obstáculos | 3 árvores autoradas: `sunwillow` madura e estágio 3, `ironoak` madura e estágio 2; pool `grove_floor` (verão/outono, `sunPeach`, `russetPear`, `goldenFern`, etc.) | Colher/sacudir sementes, cortar madeira/seiva, plantar novas árvores, competição 3×3, estágios diários, inverno bloqueando crescimento, musgo em espécies elegíveis, preservação de árvores autoradas no save e não recriação após corte (`ForagingTreeTests`, `ForagingSpawnTests`, `ForagingPersistenceTests`) |
| **Área sombreada e úmida** (`shaded`) — (2,17,20,18) | x 2–21, y 17–34 | `forestFloor` com manchas de `wetGround`, 1 obstáculo em (20,33) | Pool `shaded_damp` (chão, `amberMorel` primavera/outono/inverno, `fireCaps` verão/outono, `snowTrumpet`/`winterRoot` inverno); `mistpine` madura, estágio 3 e estágio 2 | Cogumelos e plantas por região/estação/clima/raridade; musgo em `mistpine`; tiles `wetGround`/`forestFloor`; crescimento e competição; solo inválido para espécies de outros biomas; `ForagingSpawnTests`, `ForagingTreeTests`, `ForagingMapTests` |
| **Zona de arbustos** (`bushes`) — (23,17,13,10) | x 23–35, y 17–26 | `grass` aberto com bordas e objeto colocado em (24,39) fora da zona | 3 arbustos autorados persistentes: `bush.ecology.spring` (25,20) `springBush`, `bush.ecology.autumn` (30,22) `autumnBush`, `bush.ecology.winter` (34,24) `winterBush` | Janelas sazonais (primavera dias 5–18, outono 1–14, inverno 10–20), estado carregado/colhido/dormente, colheita idempotente com cooldown diário, quantidade 2/2/1, inventário cheio, feedback de fonte indisponível; `ForagingSpawnTests.BushHarvestHonorsWindowQuantityCooldownAndFullInventory`, `ForagingInventoryTests`, `ForagingBalanceTests`, `ForagingMapTests` |
| **Costa** (`coast`) — (40,17,18,22) | x 40–57, y 17–38 | `sand` em y 17–33; `water` em x 40–59, y 34–41; ilha de areia inacessível em x 48–50, y 36–38 cercada por água; 1 obstáculo em (56,13) na borda superior | Pools `coast_dry` (`duneLily` primavera/verão, `tideGlass` todo o ano, `goldenFern` outono) e `coast_rain` (somente `Rain`/`Storm`, `tideGlass` 45) | Fontes costeiras só em areia alcançável; água/ilha inacessível nunca recebem spawn; clima de chuva/tempestade controla o pool; alcance/interação `UseTool`/`CheckAction` sem marés/pesca; `ForagingMapTests.WeatherGatesCoastRainPoolAndCanonicalDayTransitionPassesWakeWeather`, `...SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied`, `ForagingSpawnTests` |
| **Plantio ecológico** (`planting`) — (23,28,16,12) | x 23–38, y 28–39 | `soil` com vizinhança ampla; obstáculo em (24,39) | Sem árvores autoradas: espaço para plantio de `sunwillowSeed`/`ironoakSeed`/`mistpineSeed` em solo/terreno válido, 3×3 livre e vizinhança | Plantio válido/inválido (fora de zona, terreno errado, ocupado, colisão, limite), estágios diários, inverno bloqueando crescimento, competição 3×3, crescimento com musgo, colheita de madeira/seiva/sementes; `ForagingTreeTests.PlantWildSeedValidatesSelectionBoundsOccupancyTerrainZoneAndCallback`, `...PlantedTreeGrowsThroughStagesAndStopsInWinter`, `...TreeGrowthStopsForNeighborCompetitionAndObstacleCallback`, `ForagingMapTests`, `ForagingMapTests.IsolatedSaveProfileDoesNotTouchOtherProfileOrMainFarm` |
| **Espaço de evento** (`event`) — (46,2,12,13) | x 46–57, y 2–14 | `eventMoss` (não farmável) com faixa de `grass`, 2 obstáculos na borda | Pool `event_bloom` (custo 2, `galeBloom` 50 e `amberMorel` 12, ambos `eventOnly`); evento `amberBloom` “Florescimento Âmbar”, estações 0–2, início buscado entre dias 8–20 com chance 60%, duração 3 dias, bônus de musgo +25% | Evento ecológico original determinístico (não Green Rain): ativação/duração/reversão explícitas, itens raros `EventOnly`, bônus de musgo reversível, remoção apenas de fontes do evento sem destruir árvores, persistência/reload e não reativação no mesmo dia; `ForagingEventTests` (4), `ForagingPersistenceTests.EventPersistsAcrossSaveLoadAndResumesEndingDeterministically`, `ForagingMapTests` |

## Casos negativos intencionais

| Caso | Onde | Como é provado |
|---|---|---|
| Água / ilha inacessível | `water` em y 34–41 da costa e ilha de areia (48–50, 36–38) | `ForagingMapTests.SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied` e `NegativeCases...WaterUnreachable...`: nenhum item em água, ocupado, reservado ou inalcançável via `TileGridQuery.Reachable` |
| Objetos colocados / colisão | tiles sólidos (`FarmProps` gid 192) em (38,12) (placa), (24,13), (56,13), (20,33), (24,39) | `ForagingSession` consulta callback de ocupação do runtime (`IsForagingTileOccupied`) e grade de colisão; nenhum spawn em tile bloqueado |
| Limites do mapa / fora das zonas | bordas externas e áreas sem `forageZone` (ex.: corredores fora dos retângulos) | Regra de zona obrigatória (`zoneKind` autorada no mapa), bounds verificados em `CandidateCells`/`MapAssets`; caso `ForagingMapTests.NegativeCases...MissingTerrainTag` e validação de zonas na carga |
| Sem tag de spawn / terreno incompatível | `grass`/`forestFloor` para pools que exigem `meadow`/`wetGround`/`sand`/`eventMoss`, e corredores sem zona | Pool filtra por `terrainTags`; tile sem tag de terreno/zona elegível é rejeitado |
| Inacessível | ilha de areia cercada de água e bolsões fechados | `TileGridQuery.Reachable` a partir da posição do jogador/spawn; `TileGridQuery.SelectCandidates` |
| Limite/orçamento | qualquer zona | Orçamento diário 6, semanal 24, máximo ativo 24, expiração em 3 dias, espaçamento mínimo 2, distância mínima 3 do jogador; coleta não devolve orçamento; save/load não duplica (`ForagingSpawnTests`, `ForagingCycleTests`, `ForagingBalanceTests`) |
| Inventário cheio | clareira/arbusto/musgo/árvore | Coleta real falha com feedback e preserva a fonte (`ForagingInventoryTests`, captura 09) |
| Arbusto fora de estação | `bush.ecology.autumn` em (30,22) na primavera | `ForageActionResult.Unavailable`, feedback textual (captura 10) |

## Testes dedicados do mapa

`tests/CCChaos.Engine.Tests/ForagingMapTests.cs` (7 casos: 5 factos + 1 teoria de 2
seeds):

1. `EcologyMapHasSevenZonesAuthoredSourcesPortalAndAllZonesHaveEligibleAndIneligibleTiles` —
   valida 60×42, sete `forageZone`, cobertura elegível/inelegível por zona, 3 arbustos,
   8 árvores autoradas, portal `toFarm` → `farm/fromEcologyGrove`, placa e entradas da
   Fazenda.
2. `FarmSouthTrailLeadsToEcologyGroveByContactAndSignsTheExit` — trilha sul
   caminhável em `x=60..61`, `y=59..74`, gatilho `toEcologyGrove` em (60,74) 2×1 com
   `requiresInteraction: false`, retorno `fromEcologyGrove` em (60,72) fora do
   gatilho, placa `sign.ecologyTrail` em (59,73) sólida e remoção da placa/obstáculo
   antigos em (85,18).
3. `SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied` —
   quatro estações e múltiplas seeds: todo item ativo em tile elegível, alcançável e
   livre de colisão/reserva.
4. `NegativeCasesOccupiedLimitPlacedObjectWaterUnreachableAndMissingTerrainTagDoNotSpawn`.
5. `WeatherGatesCoastRainPoolAndCanonicalDayTransitionPassesWakeWeather`.
6. `IsolatedSaveProfileDoesNotTouchOtherProfileOrMainFarm`.

`tests/CCChaos.Engine.Tests/TransitionInteractionTests.cs` acrescenta
`FarmSouthEcologyExitIsContactOnlyAndDoesNotRespondToCheckAction`: o gatilho sul não é
retornado por `TransitionInteraction.Find` (nem sobre o portal, nem mirando os tiles
(60,74)/(61,74)) e o retorno `toFarm` do Bosque continua interativo. O fluxo
fade-out → preto → publicação → fade-in é o `ScreenFade` da Engine, coberto por
`ScreenFadeTests` (5 factos); a costura `DemoGame._areaFade` (bloqueio de gameplay,
publicação no preto, supressão de input) depende de `GraphicsDevice` e permanece
verificada por build/smoke e inspeção, com o percurso físico manual pendente.

Complementam `ForagingContentTests` (catálogo/validação), `ForagingCycleTests`
(28/112 dias e troca de estação), `ForagingBalanceTests` (simulação anual e perfis
pequeno/grande) e as capturas reais em [`captures/README.md`](captures/README.md).

## Limitações

- A composição foi inspecionada por capturas de runtime em pontos representativos das
  zonas (ver `captures/README.md`); o roteiro manual de percorrer todas as zonas com
  input físico no jogo real, inclusive descer a trilha sul e observar o fade
  out/fade in, não foi executado pelo agente e permanece `NOT VERIFIED` como registro
  técnico. Em 27/12/2026 o proprietário declarou a Fase 31 **aceita formalmente**
  (commit local e tag `phase-31`, sem push).
- A arte é provisória original (`provisional`), não final; a arte final é exclusiva do
  proprietário e nenhuma arte autoral preexistente foi alterada.
- O mapa não implementa marés, pesca, transporte rápido, progressão narrativa nem
  qualquer sistema das Fases 32+.
