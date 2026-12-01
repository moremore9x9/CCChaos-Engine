# Lote 6B/6C — mapa Farm

**Prévia estática, não screenshot.** As imagens desta pasta são derivadas de
`src/CCChaos.Game/Data/Maps/Farm.tmj` e dos PNGs finais do Lote 6A por
`scripts/art/generate_farm_map.py`. O jogador na prévia de oclusão é ilustrativo
e não faz parte do mapa.

## Status

- **Técnico:** o 6B criou o mapa e o 6C o registrou como área jogável, com spawn,
  portal para o Pátio, colisão permanente de cercas/props, recursos com colisão
  reidratada e regiões de farming. O 18A converteu árvores/pedras em catálogo próprio;
  o 18B expôs machado/picareta, dano, toco e remoção com colisão atualizada.
- **Visual:** provisório/parcial. Usa a arte do 6A, não tem prédios finais e não
  passou por aprovação estética nem por screenshot de runtime.

## Arquivo e dimensões

- `src/CCChaos.Game/Data/Maps/Farm.tmj`: 80×64 tiles, 16×16 px, 1280×1024 px.
- `mapId`: `farm`; registrado em `Data/settings.json` como primeira entrada de
  `mapFiles`, portanto é a área inicial de um jogo novo. Saves existentes mantêm
  `areaId` como autoridade.
- Camada de terreno única: `Ground` (`layerRole=terrain`, `renderLayer=background`).
- `Details`: `renderLayer=world`, plana, com cercas, arbustos, troncos e overlays.
- 13 camadas `Tree_*`: `renderLayer=world`, `depthMode=feet`, uma composição 3×4 por árvore.
- 5 camadas `Rock_*`: `renderLayer=world`, `depthMode=feet`, uma composição 2×2 por pedra com oclusão correta.
- `Obstacles`: `renderLayer=world`, invisível (tile 63 de `FarmProps` é transparente),
  sólida nos footprints permanentes (120 células: cercas, arbustos e troncos caídos).
- `Locations`: `objectgroup` com 1 spawn e 1 transição.
- `Data/resources.json`: catálogo Game-owned de 18 recursos conversíveis (13 árvores e 5 pedras).
  Seus 23 tiles de colisão não estão em `Obstacles`; a cena os reidrata em runtime.

## Objetos autorados

| Objeto | Tipo | Tile/pixel | Destino |
|---|---|---|---|
| `start` | spawn | `(5,9)` / `80,144` | início de jogo novo e chegada do Pátio |
| `toCourtyard` | transition | `(2,9)` 16×16 | `courtyard` / `start` |

O Pátio recebeu `toFarm` em `(3..4,13..14)` mirando `farm/start`. O portal
Farm→Room e o link reverso Room→Farm foram removidos: o topo da Fazenda não
teleporta mais. A Sala continua acessível por `F3` e pelo Pátio, com o ponto de
sono e o ciclo diário preservados.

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

## Água, obstáculos e conectividade

- O lago é um único componente de água com 367 células, dentro da margem do mapa.
- A caixa delimitadora é `(58..76, 33..57)`; a forma é orgânica, com lóbulos.
- Cercas bloqueiam cada célula ocupada, mantendo as aberturas autoradas. Arbustos
  e troncos caídos bloqueiam somente a linha inferior 2×1 do footprint.
- Cada árvore tem colisão apenas no tile do tronco `(x+1,y+3)`, fornecida por
  `resources.json` e reidratada como obstáculo dinâmico. A copa 3×4 continua sem colisão.
- Cada pedra 2×2 bloqueia apenas a linha inferior de 2 tiles, também reidratada.
- O gerador executa BFS a partir de `(5,9)` ignorando água, obstáculos permanentes e
  footprints de recursos; todas as células restantes são alcançáveis. A rede de trilhas
  e os acessos aos canteiros continuam abertos.

## Recursos conversíveis

`Data/resources.json` é emitido pelo mesmo gerador a partir das listas `TREES` e `ROCKS`,
portanto IDs, camadas e footprints não podem divergir do mapa. O catálogo é autoridade de
gameplay; a arte continua nas camadas `Tree_*`/`Rock_*`.

| Tipo | IDs | Ferramenta | Estágios | Hits | Recompensa | Footprint |
|---|---|---|---|---:|---|---|
| `tree` | `farm.tree.*` (13) | `axe` | intacto → toco → removido | 10 + 5 | 12 madeira + 5 madeira | tronco 1×1 |
| `rock` | `farm.rock.*` (5) | `pickaxe` | intacto → removido | 1 | 1 pedra | base 2×1 |

O 18C aplica a ferramenta autorada por `UseTool` e concede a recompensa somente ao
concluir cada transição. Ferramenta errada e golpes intermediários não geram itens.
Se a recompensa inteira não couber no inventário, o golpe final não altera estágio,
HP, colisão nem itens. No toco, a árvore desenha apenas a linha inferior da camada;
ao remover, a camada deixa de ser desenhada e o footprint sai da colisão. Estágio e
HP restante são persistidos no save principal; não há regeneração.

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
- Cercas, arbustos e troncos caídos têm colisão estática e não são destrutíveis.
- Árvores e pedras já aceitam machado/picareta, dano, toco e remoção, mas ainda não
  concedem recompensa, não regeneram e não gravam o estágio no save.
- A agenda de `courtyard.greeter` visita a fazenda pelo Pátio e retorna por lá;
  a Sala continua no fluxo por Pátio e `F3`, sem portal direto Farm↔Room.
- A arte continua provisória e não houve aceite estético humano.
