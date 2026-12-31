# Mapas ecológicos da Fase 31 — revisão multi-mapa (31/12/2026)

A Fase 31 nasceu com um único mapa `ecologyGrove` (Bosque Ecológico, 60×42) que
reunia todas as famílias ecológicas. Em 31/12/2026, a pedido do proprietário, esse
mapa foi substituído por **sete mapas focados** que aprofundam cada conjunto de
funcionalidades (prado sazonal, bosque de árvores, viveiro silvestre, bosque
sombrio, sebe de arbustos, praia das marés e clareira âmbar). As árvores silvestres
deixaram de usar os frames 0–11 de `ForagingSprites.png` e passaram a reutilizar o
sprite de árvore existente em `Sprites/Objects/FarmProps` (256×128, três variantes
de 48×64) através de `WildTreeAtlas`.

Os sete mapas são originais, carregados pelo runtime real com os mesmos serviços de
mapas, colisão, interação, clima, calendário, forragem, inventário, save e
renderização dos demais mapas. **Não são regiões de progressão** (Fase 45): não há
regras exclusivas de mapa; todos usam o mesmo `ForagingCatalog`/`foraging.json`, com
budgets, salts e composição próprios por mapa.

## Estrutura de hub e satélites

- **Acesso:** a `Farm` ganhou uma trilha sul de terra em `x=60..61`, `y=59..74` e uma
  transição de contato `toEcologyMeadow` em (60,74) 2×1 (`requiresInteraction: false`,
  `targetSpawn: fromEcologyMeadow`); o retorno `fromEcologyMeadow` fica em (60,72),
  acima do gatilho, e a placa `sign.ecologyTrail` em (59,73) é sólida. Os antigos
  `fromEcologyGrove`/`toEcologyGrove` e a placa/obstáculo do leste em
  (86,19)/(87,21)/(85,18) foram removidos por `build_ecology_map.py`.
- **Hub:** `EcologyMeadow.tmj` (48×34, `ecologyMeadow`, "Prado Sazonal") tem spawn
  `start` em (23,20), `fromFarm` em (23,30) e um portal interativo `toFarm` 2×1 em
  (23,32). Seis transições interativas (`requiresInteraction: true`) levam aos
  satélites: `toGrove` (8,1), `toNursery` (22,1), `toShaded` (1,12), `toBramble`
  (46,12), `toBeach` (1,24) e `toAmberGlade` (46,24).
- **Satélites:** cada satélite tem `start`, `fromMeadow` e um único retorno interativo
  `toMeadow` para `ecologyMeadow/<from...>`; nenhum satélite conecta diretamente a
  outro satélite. Todos os mapas são `climate: outdoor` e
  `contentRevision: phase31-2`.
- **Registro:** os sete mapas estão em `settings.json` (ordem `Farm`, `Farmhouse`,
  `Greenhouse`, depois os sete ecológicos), `mapFiles`, `sceneNames`,
  `title-text.json` (`TitleKey`) e `PlayerMenuMap` (dez marcadores `Place` e rótulos
  em pt-BR/en). `assets.json` registra os `.tmj` e os tilesets.
- **Placas:** cada mapa tem uma placa `prop` sólida com `checkDialogueId` próprio
  (`sign.meadow`, `sign.grove`, `sign.nursery`, `sign.shaded`, `sign.bramble`,
  `sign.beach`, `sign.amber`) e a trilha da `Farm` usa `sign.ecologyTrail`; os
  diálogos correspondentes estão em `Content/Localization/dialogue.json` e explicam
  o intuito de cada área. `ContentValidator` valida as referências.
- **Gerador determinístico:** `docs/phases/31/build_ecology_map.py` gera os sete
  `.tmj` e aplica a trilha/placa na `Farm` de forma idempotente. Nunca editar os
  `.tmj` à mão.

## Os sete mapas

Coordenadas em tiles (16×16 px); retângulos de zona com limites superior/inferior
exclusivos. Todos os mapas usam `EcologyTerrain` + `EcologyTerrainSeason1..3` e
`FarmProps` (props/obstáculos), com arte provisional registrada.

| Mapa | Arquivo / dimensões | Zona e terreno | Fontes autoradas | Foco demonstrado |
|---|---|---|---|---|
| **Prado Sazonal** (`ecologyMeadow`) | `EcologyMeadow.tmj` 48×34 (768×544) | `clearing` — (4,3,40,26): `grass`, `meadow`, trilhas de folhas | Pools `clearing_spring/summer/autumn/winter` (terreno `grass`/`meadow`, 1 por estação): primavera `dawnClover`/`meadowViolet`/`sunPeach`; verão `dawnClover`/`meadowViolet`/`sunPeach`; outono `goldenFern`/`russetPear`/`meadowViolet`; inverno `winterRoot`/`snowTrumpet`/`goldenFern`. Budget 6/24/24, salt `ecology-meadow-v1`. | Hub com trilha sul, seis portais e retorno à fazenda; pools puramente sazonais e coleta de chão; cenário principal de inventário cheio/menu nas capturas |
| **Bosque das Árvores** (`ecologyGrove`) | `EcologyGrove.tmj` 44×32 (704×512) | `grove` — (3,3,38,26): `forestFloor` com faixas de `grass` | 12 árvores autoradas: `sunwillow` estágios 4,3,1,0 em `tree.grove.sunwillow01..04`; `ironoak` 4,3,2,0 em `tree.grove.ironoak01..04`; `mistpine` 4,2,4,1 em `tree.grove.mistpine01..04`. Pool `grove_floor` (4 estações, `sunPeach` verão/outono, `russetPear` outono, `goldenFern` outono/inverno, `dawnClover` primavera, `winterRoot` inverno). Budget 4/16/16, salt `ecology-grove-v1`. | Espécies e todos os estágios visuais 0–4 via `FarmProps`/`WildTreeAtlas`; musgo em árvores maduras; sacudir sementes; cortar madeira/seiva; persistência e não recriação após corte |
| **Viveiro Silvestre** (`ecologyNursery`) | `EcologyNursery.tmj` 40×30 (640×480) | `planting` — (4,5,25,21): `soil` amplo; `grove` — (30,4,8,23): `forestFloor` | 4 árvores autoradas: `sunwillow` estágios 4 e 2, `ironoak` 4, `mistpine` 3 (`tree.nursery.*`); pool `grove_floor` restrito à faixa `grove`. Budget 2/8/8, salt `ecology-nursery-v1`. | Plantio de `sunwillowSeed`/`ironoakSeed`/`mistpineSeed` em solo, validação de zona/terreno/limite/ocupação, estágios diários, parada no inverno, competição 3×3, musgo e crescimento com estágios variados |
| **Bosque Sombrio** (`ecologyShaded`) | `EcologyShaded.tmj` 42×32 (672×512) | `shaded` — (3,3,36,26): `forestFloor` com manchas de `wetGround` | 6 `mistpine` autorados em estágios 4,3,2,1,4,0 (`tree.shaded.mistpine01..06`). Pool `shaded_damp` (`amberMorel` primavera/outono/inverno; `fireCaps` verão/outono; `snowTrumpet` e `winterRoot` inverno). Budget 4/16/16, salt `ecology-shaded-v1`. | Cogumelos e plantas de sub-bosque por estação; elegibilidade de musgo em `mistpine`; terrenos úmidos/sombreados e tiles inelegíveis; competição e crescimento |
| **Sebe dos Arbustos** (`ecologyBramble`) | `EcologyBramble.tmj` 44×30 (704×480) | `bushes` — (4,4,36,23): `grass`/`forestFloor` | 6 arbustos persistentes: `springBush` em (8,10) e (14,20); `autumnBush` em (24,10) e (30,20); `winterBush` em (34,9) e (20,23) (`bush.bramble.*`). Pool `bramble_floor` (4 estações, `dawnClover` primavera, `sunPeach` verão, `goldenFern`/`russetPear` outono, `winterRoot`/`snowTrumpet` inverno). Budget 3/12/12, salt `ecology-bramble-v1`. | Janelas sazonais (primavera dias 5–18, outono 1–14, inverno 10–20), quantidades 2/2/1, estado carregado/colhido/dormente, cooldown diário, indisponibilidade fora da janela e inventário cheio |
| **Praia das Marés** (`ecologyBeach`) | `EcologyBeach.tmj` 48×34 (768×544) | `coast` — (3,3,42,24): `sand` costeiro, água e ilha de areia inacessível cercada por água | Pools `coast_dry` (`tideGlass` todo o ano, `duneLily` primavera/verão, `goldenFern` outono) e `coast_rain` (somente `Rain`/`Storm`, `tideGlass` com peso 45). Budget 5/20/20, salt `ecology-beach-v1`. | Fontes costeiras apenas em areia alcançável; água e ilha inacessível nunca recebem spawn; clima de chuva/tempestade libera o pool `coast_rain`; passagem de clima pelo `DayTransitionRunner` |
| **Clareira Âmbar** (`ecologyAmberGlade`) | `EcologyAmberGlade.tmj` 40×30 (640×480) | `event` — (4,4,32,22): `eventMoss` (não farmável) com faixa de `grass` | Pool `event_bloom` (`galeBloom` peso 50 e `amberMorel` peso 12, ambos `eventOnly`, custo 2), terreno `eventMoss`/`grass`. Evento `amberBloom` "Florescimento Âmbar": estações 0–2, início buscado entre dias 8–20 com chance 60%, duração 3 dias, bônus de musgo +25%. Budget 3/12/8, salt `ecology-amberglade-v1`. | Evento ecológico original determinístico (não Green Rain): ativação/duração/reversão, itens raros `EventOnly`, bônus de musgo reversível, remoção apenas das fontes do evento sem destruir árvores, persistência e não reativação no mesmo dia |

## Árvores silvestres, musgo e renderização

- **Catálogo:** `foraging.json` mantém três espécies (`sunwillow`, `ironoak`,
  `mistpine`) com sementes, madeira, seiva, hits de corte, dias por estágio
  (2,2,3,3 / 3,3,4,4 / 2,2,2,3), estágio maduro 4, chance de semente (55/45/35%),
  terrenos e zonas válidos, futuros produtos de tapper e regras de musgo (estações,
  chance diária, bônus de chuva e de evento, nível máximo 3).
- **Renderização:** `WildTreeAtlas.cs` mapeia `sunwillow`→variante 0,
  `ironoak`→variante 1, `mistpine`→variante 2 em
  `Sprites/Objects/FarmProps` (256×128; cada variante 48×64, 3×4 tiles dentro da
  folha). Os estágios 0–4 escalam `[0.375, 0.5, 0.675, 0.825, 1]` com âncora
  inferior-central no tile; o destino é calculado por `GetDestination` sem números
  mágicos duplicados em `Draw`. `FarmingAssets` carrega/valida `FarmPropsTexture`,
  `DemoGame.CreateScene` a injeta e `DemoScene.DrawForaging` desenha as árvores por
  `WildTreeAtlas`; musgo, arbustos e sobreposição de evento continuam nos frames
  12–23 de `ForagingSprites.png` (17/19 para musgo).
- **Frames aposentados:** os frames 0–11 de `ForagingSprites.png` (árvores
  desenhadas na Fase 31) não são mais referenciados em runtime; o PNG e o manifesto
  `provisional` original foram preservados intactos (sem edição de arte). A arte
  provisória restante continua registrada em `Content.mgcb`,
  `Content/Manifests/assets.json` e `docs/phases/31/art/`.
- **Mudança de estado:** nenhuma alteração de rules/regras de crescimento, corte,
  musgo, evento, save ou economia foi necessária; `ForagingSession`,
  `ForagingCatalog` e a persistência já eram multi-mapa e foram reutilizados.
- **Colisão dinâmica:** `DemoScene.SyncForagingCollision` bloqueia na grade dinâmica a
  célula base de cada árvore enraizada (`Stage >= 1`) e de cada arbusto persistente
  (`BushesForMap`), removendo apenas células que deixaram de existir; mudas `Stage 0`
  não bloqueiam. Árvores, musgo e arbustos continuam sob os mesmos atlas existentes.

## Cenários negativos e casos de teste

| Caso | Onde | Como é provado |
|---|---|---|
| Água / ilha inacessível | `water` e ilha de areia da praia | `ForagingMapTests`: nenhum item em água, ocupado, reservado ou inalcançável via `TileGridQuery.Reachable` |
| Objetos colocados / colisão | tiles sólidos (`FarmProps`) e props dos mapas | `ForagingSession` consulta callback de ocupação (`IsForagingTileOccupied`) e grade de colisão; nenhum spawn em tile bloqueado |
| Limites / fora das zonas | bordas externas e corredores sem `forageZone` | zona obrigatória (`zoneKind`) e bounds verificados em `CandidateCells`/`MapAssets`; validação de zonas na carga |
| Terreno incompatível | `grass`/`forestFloor` para pools que exigem `meadow`/`wetGround`/`sand`/`eventMoss` | pool filtra por `terrainTags`; tile sem tag/zona elegível é rejeitado |
| Limite/orçamento por mapa | todos os mapas | budgets/maxActive por mapa em `foraging.json` (Prado 6/24/24, Bosque 4/16/16, Viveiro 2/8/8, Sombrio 4/16/16, Sebe 3/12/12, Praia 5/20/20, Âmbar 3/12/8), expiração 3 dias, espaçamento 2, distância mínima 3; coleta não devolve orçamento; save/load não duplica |
| Inventário cheio | prado, arbusto, musgo e árvore | coleta real falha com feedback e preserva a fonte (`ForagingInventoryTests`, captura 13) |
| Arbusto fora de estação | `bush.bramble.autumn01` em (24,10) na primavera | `ForageActionResult.Unavailable`, feedback textual (captura 09) |
| Evento fora da janela/estações | `amberBloom` nunca inicia no inverno; itens `eventOnly` só na clareira âmbar durante evento | `ForagingEventTests` e validação de conteúdo |

## Testes dedicados

`tests/CCChaos.Engine.Tests/ForagingMapTests.cs` (6 factos + 1 teoria de 2 seeds = 7
execuções):

1. `EcologyMapsHaveExpectedZonesAuthoredSourcesAndEligibleAndIneligibleTiles` —
   valida os sete mapas, dimensões, zonas, cobertura elegível/inelegível por zona,
   12 árvores autoradas no bosque, 4 no viveiro, 6 no sombrio, 6 arbustos na sebe,
   retornos `toMeadow` e portais do hub.
2. `FarmSouthTrailLeadsToMeadowHubAndLinksAllSatelliteMaps` — trilha sul
   caminhável, gatilho de contato `toEcologyMeadow`, retorno `fromEcologyMeadow` fora
   do gatilho, placa sólida, remoção do portal antigo e seis transições do hub.
3. `EcologySignsHaveDialoguesAndCollisionCoversRootedTreesAndBushes` — confirma
   `DialogueId` e diálogo existente nas oito placas, e que `ForagingCollisionCells`
   cobre árvores enraizadas e todos os arbustos (sem bloquear mudas `Stage 0`).
4. `SpawnsAcrossSeasonsAreReachableOnEligibleTerrainAndNeverReservedOrOccupied`
   (seeds 31 e 77) — quatro estações e múltiplas seeds em todos os mapas: item ativo
   em tile elegível, alcançável e livre de colisão/reserva.
5. `NegativeCasesOccupiedLimitPlacedObjectWaterUnreachableAndMissingTerrainTagDoNotSpawn`.
6. `WeatherGatesBeachRainPoolAndCanonicalDayTransitionPassesWakeWeather`.
7. `IsolatedSaveProfileDoesNotTouchOtherProfileOrMainFarm`.

`tests/CCChaos.Engine.Tests/ForagingContentTests.cs` cobre catálogo/validação e o
teste `WildTreesReuseFarmPropsAtlasWithSpeciesVariantsAndContainedStages` (atlas
`FarmProps`, 256×128, variantes/espécies, retângulos de origem, estágios e âncoras).
`ForagingTestData` carrega os dez mapas e define `MeadowMapId`, `GroveMapId`,
`NurseryMapId`, `ShadedMapId`, `BrambleMapId`, `BeachMapId`, `AmberMapId` e
`EcologyMapIds`. As demais suítes foram migradas para multi-mapa:

- `ForagingTreeTests` (8) — plantio, crescimento, inverno, competição, árvores
  autoradas, musgo, corte e sacudida em viveiro/bosque.
- `ForagingSpawnTests` (9) — orçamento/limite/expiração no prado, seed determinístico,
  arbustos na sebe (janelas, quantidade, cooldown, inventário cheio).
- `ForagingCycleTests` (4) — ano completo (7 budgets, até 27 spawns/dia, 104 ativos
  globais), fronteira de estação, região ignorada e espirais.
- `ForagingEventTests` (4) — evento na clareira âmbar, exclusão de inverno, itens
  raros e bônus de musgo reversível.
- `ForagingInventoryTests` (4) — inventário cheio preserva arbusto/árvore/musgo em
  Bramble/Grove/Nursery.
- `ForagingBalanceTests` (2) — simulação anual agregada (arbustos 56/4/52/22, total
  134), perfis pequeno/grande com todos os mapas mutados, região ignorada agregada.
- `ForagingPersistenceTests` (4) — round-trip estrito (arbusto em Bramble, plantio em
  Nursery, corte em Grove), save legado (Grove 12 / Nursery 4 / Shaded 6 árvores e
  Bramble 6 arbustos), evento persistido e transição diária canônica.
- `ContentStructureTests`, `FarmMapTests`, `TransitionInteractionTests`,
  `DayTransitionTestWorld` e `SeasonalIntegrationTests` — contratos multi-mapa
  (dez mapas, trilha sul, portais, transições, save/transição diária).

`TransitionInteractionTests.FarmSouthEcologyExitIsContactOnlyAndDoesNotRespondToCheckAction`
continua provando que o gatilho sul é somente de contato e que os retornos dos
satélites/hub são interativos (`requiresInteraction: true`). O fluxo
fade-out → preto → publicação → fade-in é o `ScreenFade` da Engine.

## Capturas

As capturas de runtime estão em [`captures/README.md`](captures/README.md): 15 PNGs
gerados por `--phase31-capture` cobrindo os sete mapas, as quatro estações do prado,
chuva/seca na praia, evento âmbar, inventário cheio, menu de inventário e resolução
nativa 480×270.

## Limitações

- A revisão multi-mapa de 31/12/2026 **não altera** o aceite histórico da Fase 31
  (27/12/2026, tag `phase-31`): as novas capturas exigem revisão do proprietário; a
  revisão estética/manual do agente permanece `OWNER_VISUAL_REVIEW = NOT VERIFIED` e
  o percurso manual com input físico pelos sete mapas não foi executado.
- A arte continua **provisória original** (`provisional`); a arte final é exclusiva
  do proprietário. A reutilização de `FarmProps.png` foi autorizada pelo proprietário
  nesta tarefa; nenhum PNG/manifesto da Fase 31 foi editado.
- Os mapas não implementam marés, pesca, transporte rápido, progressão narrativa nem
  sistemas das Fases 32+; o `coast_rain` depende apenas do clima real já existente.
