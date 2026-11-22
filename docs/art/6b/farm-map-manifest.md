# Lote 6B/6C — mapa Farm

**Prévia estática, não screenshot.** As imagens desta pasta são derivadas de
`src/CCChaos.Game/Data/Maps/Farm.tmj` e dos PNGs finais do Lote 6A por
`scripts/art/generate_farm_map.py`. O jogador na prévia de oclusão é ilustrativo
e não faz parte do mapa.

## Status

- **Técnico:** o 6B criou o mapa e o 6C o registrou como área jogável, com spawns,
  portais recíprocos, colisão de tronco e regiões de farming. A suíte tem 919
  testes em Debug/Release; o smoke isolado de 180 frames iniciou na Fazenda, os
  1.000 ciclos de cena a exercitaram e o perfil Release de 1.800 frames, iniciado
  explicitamente no Pátio, completou com quatro cenários e recursos 0/0/0 após o
  descarte.
- **Visual:** provisório/parcial. Usa a arte do 6A, não tem prédios finais e não
  passou por aprovação estética nem por screenshot de runtime. A travessia,
  farming e sono por input físico não foram automatizados.

## Arquivo e dimensões

- `src/CCChaos.Game/Data/Maps/Farm.tmj`: 80×64 tiles, 16×16 px, 1280×1024 px.
- `mapId`: `farm`; registrado em `Data/settings.json` como primeira entrada de
  `mapFiles`, portanto é a área inicial de um jogo novo. Saves existentes mantêm
  `areaId` como autoridade.
- Camada de terreno única: `Ground` (`layerRole=terrain`, `renderLayer=background`).
- `Details`: `renderLayer=world`, plana, com cercas, arbustos, rochas, troncos e overlays.
- 13 camadas `Tree_*`: `renderLayer=world`, `depthMode=feet`, uma composição 3×4 por árvore.
- `Obstacles`: `renderLayer=world`, invisível (tile 63 de `FarmProps` é transparente),
  sólida apenas nos troncos.
- `Locations`: `objectgroup` com 2 spawns e 2 transições.

## Objetos autorados (6C)

| Objeto | Tipo | Tile/pixel | Destino |
|---|---|---|---|
| `start` | spawn | `(5,9)` / `80,144` | início de jogo novo e chegada do Pátio |
| `room` | spawn | `(10,9)` / `160,144` | chegada da Sala |
| `toCourtyard` | transition | `(2,9)` 16×16 | `courtyard` / `start` |
| `toRoom` | transition | `(10,8)` 16×16 | `room` / `farm` |

O Pátio recebeu `toFarm` em `(3..4,13..14)` mirando `farm/start`; a Sala recebeu
`toFarm` em `(11..12,13..14)` mirando `farm/room`. O spawn de chegada nunca
sobrepõe o portal de retorno, evitando loop de contato. Pátio↔Sala foi preservado.

## Tilesets e GIDs

| Tileset | firstgid | tilecount | asset |
|---|---:|---:|---|
| `FarmTerrain` | 1 | 64 | `Textures/FarmTerrain` |
| `FarmProps` | 65 | 64 | `Textures/FarmProps` |

Os GIDs são locais deste mapa. Não reutilize `firstgid=9/73` do Pátio.

- Grama: IDs locais 0–2 (GIDs 1–3), `terrain=grass`, farmável/escavável.
- Terra: IDs locais 3–4 e 22–37 (GIDs 4–5 e 23–38), `terrain=dirt`, farmável/escavável.
- Trilha: IDs locais 5–21 (GIDs 6–22), `terrain=dirtPath`, não farmável, escavável.
- Água: IDs locais 38–54 (GIDs 39–55), `terrain=water`, `solid=true`,
  não farmável, não escavável.
- `FarmProps` ID local 63 (GID 128): transparente, `solid=true`; usado só em `Obstacles`.

## Regiões autorais

| Reserva | Retângulo (tiles) | Material |
|---|---|---|
| Casa | `(6..15, 3..8)` | trilha (pátio) |
| Caixa de entrega | `(17..18, 4..5)` | trilha (pátio) |
| Caixa de correio | `(17, 7)` | trilha (pátio) |
| Estufa | `(21..29, 2..8)` | trilha (pátio) |
| Celeiro | `(31..39, 2..8)` | trilha (pátio) |
| Canteiro principal | `(9..30, 20..36)` — 22×17 | terra |
| Canteiro secundário | `(36..44, 24..32)` — 9×9 | terra |
| **Área de teste livre** | **`(11..18, 23..28)` — 8×6** | terra |

`Data/farmland.json` declara `farm.main` (`9,20,22,17`) e `farm.secondary`
(`36,24,9,9`), além de preservar `courtyard.garden`. A área de teste fica dentro
de `farm.main` e não recebe uma região separada.

## Água, troncos e conectividade

- O lago é um único componente de água com 367 células, dentro da margem do mapa.
- A caixa delimitadora é `(58..76, 33..57)`; a forma é orgânica, com lóbulos.
- Cada árvore tem colisão estática apenas no tile do tronco `(x+1,y+3)`, via
  `Obstacles`. A copa 3×4 continua sem colisão; a colisão de cerca permanece
  decorativa e documentada como provisória.
- O gerador executa BFS a partir de `(5,9)` ignorando água e troncos; todas as
  células restantes são alcançáveis. A rede de trilhas e os acessos aos canteiros
  continuam abertos.

## Árvores

Cada árvore é uma composição 3×4 com âncora na base da linha mais baixa
(`FeetY=(y+4)*16`) e bounds visuais `(x*16, y*16, 48, 64)`. As camadas são
`Tree_West_A..D`, `Tree_North_A..D`, `Tree_East_A..B` e `Tree_South_A..C`.
A colisão de tronco não transforma a copa inteira em obstáculo.

## Prévia de oclusão

`farm_tree_occlusion_4x.png` recorta a árvore `Tree_West_B` em `(2,22)` e mostra
o jogador existente atrás e à frente da base. A ordenação usa `FeetY`; o jogador
é apenas uma referência visual e não é uma entidade autorada no mapa.

## Arquivos de prévia

| Arquivo | Conteúdo |
|---|---|
| `farm_map_1x.png` | mapa completo em 1× |
| `farm_plot_4x.png` | recorte do canteiro principal e da área de teste, 4× nearest |
| `farm_lake_4x.png` | recorte do lago e da margem, 4× nearest |
| `farm_tree_occlusion_4x.png` | recorte da árvore com jogador atrás/à frente, 4× nearest |

## Reprodução

```sh
python3 scripts/art/generate_farm_map.py
```

O script grava o `.tmj`, relê o arquivo gravado e gera as prévias a partir dos
PNGs finais. Não há asset, recorte ou coordenada de Stardew Valley.

## Lacunas e limites

- Sem sprites finais de casa, estufa, celeiro, caixa de envio ou correio;
  os pátios de trilha são apenas reservas de footprint.
- Sem portas interativas, construção, clima, estações no mapa ou animação.
- Cercas não colidem; a colisão de tronco é estática e não destrutível.
- A agenda de `courtyard.greeter` visita a fazenda por portais diretos; não há
  rota multi-hop, clones, novo scheduler ou NPC autorado no Farm.
- A arte continua provisória e não houve aceite estético humano.
