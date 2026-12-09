#!/usr/bin/env python3
"""Gera Farm.tmj e as prévias estáticas do Lote 6B (CCChaos).

O mapa é uma composição original inspirada na distribuição de uma fazenda
inicial, não uma cópia de coordenadas, mapas ou arte de Stardew Valley. O
script é determinístico e específico deste mapa; não é um gerador genérico.
As prévias são derivadas do .tmj gravado e dos PNGs finais do Lote 6A.
"""
from __future__ import annotations

import json
import re
from pathlib import Path

from PIL import Image
from art_policy import require_owner_art_authorization

ROOT = Path(__file__).resolve().parents[2]
GAME = ROOT / "src" / "CCChaos.Game"
MAP_PATH = GAME / "Data" / "Maps" / "Farm.tmj"
RESOURCE_PATH = GAME / "Data" / "resources.json"
PREVIEW = ROOT / "docs" / "art" / "6b"
TILE = 16
W, H = 80, 64
TERRAIN_FIRST = 1
PROPS_FIRST = 65
TILESET_COUNT = 64
COLUMNS = 8

GRASS, DIRT, PATH, WATER = range(4)

# FarmTerrain: IDs locais documentados no manifesto 6A.
GRASS_IDS = (0, 1, 2)
DIRT_BASE_IDS = (3, 4)
PATH_CENTER_ID = 5
PATH_MASK_BASE = 6
DIRT_MASK_BASE = 22
WATER_MASK_BASE = 38
WATER_CENTER_B = 54
TUFT, FLOWERS_WHITE, FLOWERS_YELLOW, PEBBLES = 55, 56, 57, 58

# FarmProps: IDs locais da árvore 3x4 e dos props 2x2/1x1.
TREE_ROWS = (
    (0, 1, 2),
    (8, 9, 10),
    (16, 17, 18),
    (24, 25, 26),
)
BUSH = (3, 4, 11, 12)
ROCK = (5, 6, 13, 14)
LOG = (19, 20, 27, 28)
FENCE_H, FENCE_V, FENCE_CORNER, FENCE_POST = 32, 33, 34, 35

# O tile 63 de FarmProps é totalmente transparente no atlas do 6A. Ele é
# marcado como sólido e usado apenas na camada Obstacles, criando a colisão
# estática de troncos, cercas e footprints de props sem um segundo sistema de
# colisão nem um sprite visível.
OBSTACLE_LOCAL = 63
OBSTACLE_GID = PROPS_FIRST + OBSTACLE_LOCAL
TREE_TRUNK_ROW = 3
TREE_TRUNK_COLUMN = 1
TREE_STUMP_ROWS = 1
ROCK_STUMP_ROWS = 0

TREES = (
    ("Tree_West_A", 1, 12),
    ("Tree_West_B", 2, 22),
    ("Tree_West_C", 1, 40),
    ("Tree_West_D", 2, 50),
    ("Tree_North_A", 46, 2),
    ("Tree_North_B", 52, 4),
    ("Tree_North_C", 58, 2),
    ("Tree_North_D", 66, 4),
    ("Tree_East_A", 74, 8),
    ("Tree_East_B", 76, 18),
    ("Tree_South_A", 6, 58),
    ("Tree_South_B", 44, 59),
    ("Tree_South_C", 70, 59),
)

ROCKS = (
    ("Rock_West", 4, 26),
    ("Rock_East_A", 60, 28),
    ("Rock_East_B", 72, 30),
    ("Rock_Lake", 50, 44),
    ("Rock_South", 18, 52),
)


def resource_id(layer_name: str) -> str:
    """ID estável derivado da camada visual: Tree_West_A -> farm.tree.west_a."""
    kind, _, rest = layer_name.partition("_")
    if not kind or not rest:
        raise ValueError(f"Camada de recurso sem tipo/nome: '{layer_name}'.")
    return f"farm.{kind.lower()}.{rest.lower()}"


def tree_footprint(x: int, y: int) -> tuple[tuple[int, int], ...]:
    return ((x + TREE_TRUNK_COLUMN, y + TREE_TRUNK_ROW),)


def rock_footprint(x: int, y: int) -> tuple[tuple[int, int], ...]:
    return ((x, y + 1), (x + 1, y + 1))


def resource_catalog(trees: tuple[tuple[str, int, int], ...],
                     rocks: tuple[tuple[str, int, int], ...]) -> dict[str, object]:
    """Catálogo Game-owned derivado da mesma autoria do mapa, sem depender do .tmj gravado."""
    instances: list[dict[str, object]] = []
    for name, x, y in trees:
        instances.append({
            "id": resource_id(name),
            "areaId": "farm",
            "typeId": "tree",
            "visual": {
                "layerId": name,
                "tileX": x,
                "tileY": y,
                "width": 3,
                "height": 4,
                "stumpRows": TREE_STUMP_ROWS,
            },
            "blockingCells": [{"x": cx, "y": cy} for cx, cy in tree_footprint(x, y)],
        })
    for name, x, y in rocks:
        instances.append({
            "id": resource_id(name),
            "areaId": "farm",
            "typeId": "rock",
            "visual": {
                "layerId": name,
                "tileX": x,
                "tileY": y,
                "width": 2,
                "height": 2,
                "stumpRows": ROCK_STUMP_ROWS,
            },
            "blockingCells": [{"x": cx, "y": cy} for cx, cy in rock_footprint(x, y)],
        })
    ids = [instance["id"] for instance in instances]
    layers = [instance["visual"]["layerId"] for instance in instances]
    if len(ids) != len(set(ids)) or len(layers) != len(set(layers)):
        raise ValueError("IDs ou camadas de recurso duplicados na autoria.")
    return {
        "version": 2,
        "types": [
            {
                "id": "tree",
                "displayName": "Árvore",
                "intactHits": 10,
                "stumpHits": 5,
                "toolItemId": "axe",
                "intactReward": {"itemId": "wood", "quantity": 12},
                "stumpReward": {"itemId": "wood", "quantity": 5},
            },
            {
                "id": "rock",
                "displayName": "Pedra",
                "intactHits": 1,
                "stumpHits": 0,
                "toolItemId": "pickaxe",
                "intactReward": {"itemId": "stone", "quantity": 1},
            },
        ],
        "instances": instances,
    }


def resource_cells() -> set[tuple[int, int]]:
    cells: list[tuple[int, int]] = []
    for _, x, y in TREES:
        cells.extend(tree_footprint(x, y))
    for _, x, y in ROCKS:
        cells.extend(rock_footprint(x, y))
    if len(cells) != len(set(cells)):
        raise ValueError("Footprints de recursos sobrepostos na autoria.")
    return set(cells)


def hash2(x: int, y: int, seed: int) -> int:
    value = ((x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)) & 0xFFFFFFFF
    value ^= value >> 13
    return (value * 1274126177) & 0xFFFFFFFF


def fill_rect(grid: list[list[int]], x0: int, y0: int, x1: int, y1: int, material: int) -> None:
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            grid[y][x] = material


def lake_cells() -> set[tuple[int, int]]:
    # Quatro lóbulos sobrepostos formam um lago fechado, sem tocar as bordas.
    blobs = ((69, 45, 8, 10), (63, 41, 6, 6), (72, 37, 5, 5), (66, 54, 6, 4))
    cells: set[tuple[int, int]] = set()
    for cx, cy, rx, ry in blobs:
        for y in range(max(0, int(cy - ry)), min(H - 1, int(cy + ry)) + 1):
            for x in range(max(0, int(cx - rx)), min(W - 1, int(cx + rx)) + 1):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    cells.add((x, y))
    # Remove esporões de uma célula (um único vizinho ortogonal). Isso suaviza
    # a silhueta sem criar cantos diagonais ou um autotiling que não existe.
    changed = True
    while changed:
        changed = False
        for x, y in list(cells):
            neighbors = sum(
                (nx, ny) in cells
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))
            )
            if neighbors <= 1:
                cells.remove((x, y))
                changed = True
    return cells


def mask_for(grid: list[list[int]], x: int, y: int, match: int) -> int:
    mask = 0
    if y > 0 and grid[y - 1][x] == match:
        mask |= 1
    if x < W - 1 and grid[y][x + 1] == match:
        mask |= 2
    if y < H - 1 and grid[y + 1][x] == match:
        mask |= 4
    if x > 0 and grid[y][x - 1] == match:
        mask |= 8
    return mask


def water_mask(grid: list[list[int]], x: int, y: int) -> int:
    # Para água, o bit ligado indica vizinho terrestre (qualquer material != água).
    mask = 0
    if y == 0 or grid[y - 1][x] != WATER:
        mask |= 1
    if x == W - 1 or grid[y][x + 1] != WATER:
        mask |= 2
    if y == H - 1 or grid[y + 1][x] != WATER:
        mask |= 4
    if x == 0 or grid[y][x - 1] != WATER:
        mask |= 8
    return mask


def terrain_gid(grid: list[list[int]], x: int, y: int) -> int:
    material = grid[y][x]
    h = hash2(x, y, 23)
    if material == GRASS:
        return TERRAIN_FIRST + GRASS_IDS[h % len(GRASS_IDS)]
    if material == DIRT:
        mask = mask_for(grid, x, y, GRASS)
        if mask == 0:
            return TERRAIN_FIRST + DIRT_BASE_IDS[h % len(DIRT_BASE_IDS)]
        return TERRAIN_FIRST + DIRT_MASK_BASE + mask
    if material == PATH:
        mask = mask_for(grid, x, y, GRASS)
        if mask == 0:
            return TERRAIN_FIRST + PATH_CENTER_ID
        return TERRAIN_FIRST + PATH_MASK_BASE + mask
    if material == WATER:
        mask = water_mask(grid, x, y)
        if mask == 0:
            return TERRAIN_FIRST + (WATER_CENTER_B if h % 2 == 0 else WATER_MASK_BASE)
        return TERRAIN_FIRST + WATER_MASK_BASE + mask
    raise ValueError(f"Material desconhecido em ({x}, {y}): {material}")


def build_layout() -> tuple[list[list[int]], set[tuple[int, int]], dict[tuple[int, int], int],
                            set[tuple[int, int]]]:
    grid = [[GRASS for _ in range(W)] for _ in range(H)]
    lake = lake_cells()
    if min(x for x, _ in lake) <= 1 or max(x for x, _ in lake) >= W - 2:
        raise ValueError("O lago deve manter margem nas bordas horizontais.")
    if min(y for _, y in lake) <= 1 or max(y for _, y in lake) >= H - 2:
        raise ValueError("O lago deve manter margem nas bordas verticais.")

    # A camada Obstacles guarda somente os footprints físicos: troncos, cercas e
    # a linha inferior dos props 2x2. A arte continua no atlas e na camada Details.
    obstacles: set[tuple[int, int]] = set()

    # Núcleo rural: pátios de trilha reservam os footprints das construções.
    # Sem sprites finais, a trilha distingue a reserva do solo agrícola escuro.
    fill_rect(grid, 6, 3, 15, 8, PATH)    # casa
    fill_rect(grid, 17, 4, 18, 5, PATH)   # caixa de entrega
    fill_rect(grid, 17, 7, 17, 7, PATH)   # caixa de correio
    fill_rect(grid, 21, 2, 29, 8, PATH)   # estufa
    fill_rect(grid, 31, 2, 39, 8, PATH)   # celeiro

    # Canteiros autorais; o retângulo de teste fica dentro do canteiro principal.
    fill_rect(grid, 9, 20, 30, 36, DIRT)
    fill_rect(grid, 36, 24, 44, 32, DIRT)

    def path_rect(x0: int, y0: int, x1: int, y1: int) -> None:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if (x, y) not in lake:
                    grid[y][x] = PATH

    # Rede de trilhas conectada; a água nunca é sobrescrita.
    path_rect(4, 9, 45, 9)      # trilha do quintal
    path_rect(18, 6, 18, 9)     # conector da caixa de entrega
    path_rect(4, 16, 55, 16)    # trilha norte
    path_rect(32, 9, 32, 44)    # espinha central
    path_rect(4, 40, 56, 40)    # trilha sul
    path_rect(55, 16, 55, 50)   # trilha do lago
    path_rect(45, 9, 45, 16)    # ligação quintal/norte
    path_rect(15, 17, 16, 19)   # entrada norte do canteiro principal (2 tiles de vão)
    path_rect(15, 37, 16, 39)   # entrada sul do canteiro principal (2 tiles de vão)
    path_rect(32, 28, 35, 29)   # acesso ao canteiro secundário (2 tiles de vão)
    path_rect(56, 40, 56, 40)   # mirante do lago

    for x, y in lake:
        grid[y][x] = WATER

    details: dict[tuple[int, int], int] = {}

    def put_tile(x: int, y: int, gid: int) -> None:
        if not (0 <= x < W and 0 <= y < H):
            raise ValueError(f"Tile fora do mapa em ({x}, {y}).")
        if (x, y) in details:
            raise ValueError(f"Detalhe sobreposto em ({x}, {y}).")
        details[(x, y)] = gid

    def put_2x2(x: int, y: int, ids: tuple[int, int, int, int]) -> None:
        for dy in range(2):
            for dx in range(2):
                put_tile(x + dx, y + dy, PROPS_FIRST + ids[dy * 2 + dx])
        # Somente a linha inferior representa o footprint físico do arbusto,
        # pedra ou tronco caído; a metade superior continua decorativa.
        obstacles.add((x, y + 1))
        obstacles.add((x + 1, y + 1))

    def fence_h(x: int, y: int) -> None:
        put_tile(x, y, PROPS_FIRST + FENCE_H)
        obstacles.add((x, y))

    def fence_v(x: int, y: int) -> None:
        put_tile(x, y, PROPS_FIRST + FENCE_V)
        obstacles.add((x, y))

    def fence_post(x: int, y: int) -> None:
        put_tile(x, y, PROPS_FIRST + FENCE_POST)
        obstacles.add((x, y))

    # Cerca em L do quintal. O portão sul coincide com a trilha da casa (2 tiles).
    fence_post(4, 2)
    for x in range(5, 17):
        fence_h(x, 2)
    for y in range(3, 8):
        fence_v(4, y)
    fence_post(4, 8)
    fence_post(4, 10)
    for x in range(5, 17):
        if x not in (8, 9):
            fence_h(x, 10)

    # Cerca do canteiro principal, com entradas norte, leste, sul e oeste
    # ampliadas para 2 tiles para permitir passagem suave do colisor 16×16.
    for x in range(9, 31):
        if x not in (15, 16):
            fence_h(x, 19)
    for x in range(9, 31):
        if x not in (15, 16):
            fence_h(x, 37)
    for y in range(20, 37):
        if y not in (24, 25):
            fence_v(8, y)
    for y in range(20, 37):
        if y not in (28, 29):
            fence_v(31, y)
    fence_post(8, 19)
    fence_post(31, 19)
    fence_post(8, 37)
    put_tile(31, 37, PROPS_FIRST + FENCE_CORNER)
    obstacles.add((31, 37))

    # Vegetação e troncos caídos; pedras são geradas em camadas depthMode=feet próprias.
    put_2x2(5, 17, BUSH)
    put_2x2(53, 25, BUSH)
    put_2x2(7, 44, BUSH)
    put_2x2(64, 14, BUSH)
    put_2x2(54, 60, BUSH)
    put_2x2(5, 32, LOG)
    put_2x2(47, 52, LOG)
    put_2x2(70, 24, LOG)

    # Árvores e pedras conversíveis não entram na camada Obstacles: seu footprint é
    # reidratado em runtime a partir de resources.json e pode ser removido por estado.

    # Flores explícitas junto ao quintal, antes dos overlays determinísticos.
    explicit_overlays = (
        (5, 4, FLOWERS_WHITE), (5, 6, FLOWERS_YELLOW),
        (16, 4, TUFT), (16, 6, FLOWERS_WHITE),
        (20, 4, FLOWERS_YELLOW), (30, 4, TUFT), (40, 4, FLOWERS_WHITE),
    )
    for x, y, local in explicit_overlays:
        if grid[y][x] == GRASS and (x, y) not in details:
            details[(x, y)] = TERRAIN_FIRST + local

    tree_cells: set[tuple[int, int]] = set()
    for _, x, y in TREES:
        if x < 0 or x + 2 >= W or y < 0 or y + 3 >= H:
            raise ValueError(f"Árvore fora do mapa em ({x}, {y}).")
        for dy in range(4):
            for dx in range(3):
                cell = (x + dx, y + dy)
                if grid[cell[1]][cell[0]] != GRASS:
                    raise ValueError(f"Árvore sobre terreno não gramado em {cell}.")
                if cell in details:
                    raise ValueError(f"Árvore sobre detalhe em {cell}.")
                tree_cells.add(cell)

    # Overlays de baixa frequência apenas em grama livre.
    for y in range(H):
        for x in range(W):
            if grid[y][x] != GRASS or (x, y) in details or (x, y) in tree_cells:
                continue
            h = hash2(x, y, 101)
            if h % 97 == 0:
                details[(x, y)] = TERRAIN_FIRST + TUFT
            elif h % 131 == 0:
                details[(x, y)] = TERRAIN_FIRST + FLOWERS_WHITE
            elif h % 149 == 0:
                details[(x, y)] = TERRAIN_FIRST + FLOWERS_YELLOW
            elif h % 173 == 0:
                details[(x, y)] = TERRAIN_FIRST + PEBBLES

    # Uma célula de recurso não pode pertencer a cerca, arbusto, tronco caído ou
    # outro obstáculo permanente: remover o recurso jamais deve liberar colisão alheia.
    shared = resource_cells() & obstacles
    if shared:
        raise ValueError(f"Recurso compartilha célula com obstáculo permanente: {sorted(shared)[:8]}")

    return grid, lake, details, obstacles


def assert_connectivity(grid: list[list[int]], start: tuple[int, int],
                        obstacles: set[tuple[int, int]]) -> None:
    # A conectividade é autoral: qualquer célula não-água e não-ocupada por
    # tronco, cerca ou footprint 2x2 deve ser alcançável a pé a partir do spawn.
    from collections import deque

    if grid[start[1]][start[0]] == WATER or start in obstacles:
        raise ValueError(f"Spawn candidato bloqueado em {start}.")
    seen = {start}
    queue = deque([start])
    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if not (0 <= nx < W and 0 <= ny < H):
                continue
            if grid[ny][nx] == WATER or (nx, ny) in obstacles or (nx, ny) in seen:
                continue
            seen.add((nx, ny))
            queue.append((nx, ny))
    unreachable = [(x, y) for y in range(H) for x in range(W)
                   if grid[y][x] != WATER and (x, y) not in obstacles and (x, y) not in seen]
    if unreachable:
        raise ValueError(f"Regiões não conectadas ao spawn candidato: {unreachable[:8]}")


def terrain_property(name: str, value: object) -> dict[str, object]:
    kind = "bool" if isinstance(value, bool) else "string"
    return {"name": name, "type": kind, "value": value}


def tile_definition(local_id: int, terrain: str, farmable: bool, diggable: bool,
                    solid: bool = False) -> dict[str, object]:
    properties = []
    if solid:
        properties.append(terrain_property("solid", True))
    properties.extend((
        terrain_property("terrain", terrain),
        terrain_property("farmable", farmable),
        terrain_property("diggable", diggable),
    ))
    return {"id": local_id, "properties": properties}


def terrain_tiles() -> list[dict[str, object]]:
    tiles = []
    for local in range(0, 3):
        tiles.append(tile_definition(local, "grass", True, True))
    for local in range(3, 5):
        tiles.append(tile_definition(local, "dirt", True, True))
    for local in range(5, 22):
        tiles.append(tile_definition(local, "dirtPath", False, True))
    for local in range(22, 38):
        tiles.append(tile_definition(local, "dirt", True, True))
    for local in range(38, 55):
        tiles.append(tile_definition(local, "water", False, False, solid=True))
    return tiles


def layer(layer_id: int, name: str, data: list[int], properties: list[dict[str, object]]) -> dict[str, object]:
    return {
        "id": layer_id,
        "name": name,
        "type": "tilelayer",
        "width": W,
        "height": H,
        "x": 0,
        "y": 0,
        "opacity": 1,
        "visible": True,
        "properties": properties,
        "data": data,
    }


def build_map(grid: list[list[int]], details: dict[tuple[int, int], int],
              obstacles: set[tuple[int, int]]) -> dict[str, object]:
    ground = [terrain_gid(grid, x, y) for y in range(H) for x in range(W)]
    detail_data = [0] * (W * H)
    for (x, y), gid in details.items():
        detail_data[y * W + x] = gid

    layers = [
        layer(1, "Ground", ground, [
            {"name": "renderLayer", "type": "string", "value": "background"},
            {"name": "layerRole", "type": "string", "value": "terrain"},
        ]),
        layer(2, "Details", detail_data, [
            {"name": "renderLayer", "type": "string", "value": "world"},
        ]),
    ]

    for index, (name, x, y) in enumerate(TREES, start=3):
        data = [0] * (W * H)
        for dy in range(4):
            for dx in range(3):
                data[(y + dy) * W + (x + dx)] = PROPS_FIRST + TREE_ROWS[dy][dx]
        layers.append(layer(index, name, data, [
            {"name": "renderLayer", "type": "string", "value": "world"},
            {"name": "depthMode", "type": "string", "value": "feet"},
        ]))

    rock_start = 3 + len(TREES)
    for index, (name, x, y) in enumerate(ROCKS, start=rock_start):
        data = [0] * (W * H)
        for dy in range(2):
            for dx in range(2):
                data[(y + dy) * W + (x + dx)] = PROPS_FIRST + ROCK[dy * 2 + dx]
        layers.append(layer(index, name, data, [
            {"name": "renderLayer", "type": "string", "value": "world"},
            {"name": "depthMode", "type": "string", "value": "feet"},
        ]))

    # Camada invisível de colisão: tile transparente sólido nos footprints físicos.
    obstacle_layer_id = rock_start + len(ROCKS)
    obstacle_data = [0] * (W * H)
    for x, y in obstacles:
        obstacle_data[y * W + x] = OBSTACLE_GID
    layers.append(layer(obstacle_layer_id, "Obstacles", obstacle_data, [
        {"name": "renderLayer", "type": "string", "value": "world"},
    ]))

    locations = {
        "id": obstacle_layer_id + 1,
        "name": "Locations",
        "type": "objectgroup",
        "draworder": "topdown",
        "objects": [
            {"id": 1, "name": "start", "type": "spawn", "point": True,
             "x": 80, "y": 144, "width": 0, "height": 0, "rotation": 0, "visible": True},
            {"id": 2, "name": "toCourtyard", "type": "transition",
             "x": 32, "y": 144, "width": 16, "height": 16, "rotation": 0, "visible": True,
             "properties": [
                 {"name": "targetMap", "type": "string", "value": "courtyard"},
                 {"name": "targetSpawn", "type": "string", "value": "start"},
             ]},
        ],
    }
    layers.append(locations)

    return {
        "type": "map",
        "version": "1.10",
        "orientation": "orthogonal",
        "renderorder": "right-down",
        "infinite": False,
        "width": W,
        "height": H,
        "tilewidth": TILE,
        "tileheight": TILE,
        "nextlayerid": obstacle_layer_id + 2,
        "nextobjectid": 3,
        "properties": [
            {"name": "mapId", "type": "string", "value": "farm"},
        ],
        "tilesets": [
            {
                "firstgid": TERRAIN_FIRST,
                "name": "FarmTerrain",
                "tilewidth": TILE,
                "tileheight": TILE,
                "tilecount": TILESET_COUNT,
                "columns": COLUMNS,
                "image": "../../Content/Textures/FarmTerrain.png",
                "imagewidth": 128,
                "imageheight": 128,
                "margin": 0,
                "spacing": 0,
                "properties": [
                    {"name": "contentAsset", "type": "string", "value": "Textures/FarmTerrain"},
                ],
                "tiles": terrain_tiles(),
            },
            {
                "firstgid": PROPS_FIRST,
                "name": "FarmProps",
                "tilewidth": TILE,
                "tileheight": TILE,
                "tilecount": TILESET_COUNT,
                "columns": COLUMNS,
                "image": "../../Content/Textures/FarmProps.png",
                "imagewidth": 128,
                "imageheight": 128,
                "margin": 0,
                "spacing": 0,
                "properties": [
                    {"name": "contentAsset", "type": "string", "value": "Textures/FarmProps"},
                ],
                "tiles": [
                    {"id": OBSTACLE_LOCAL, "properties": [
                        {"name": "solid", "type": "bool", "value": True},
                    ]},
                ],
            },
        ],
        "layers": layers,
    }


def write_map(map_data: dict[str, object]) -> None:
    text = json.dumps(map_data, indent=2, ensure_ascii=False)

    def compact_data(match: re.Match[str]) -> str:
        numbers = [item.strip() for item in match.group(1).split(",") if item.strip()]
        lines = []
        for start in range(0, len(numbers), 32):
            chunk = ", ".join(numbers[start:start + 32])
            comma = "," if start + 32 < len(numbers) else ""
            lines.append("        " + chunk + comma)
        return '"data": [\n' + "\n".join(lines) + "\n      ]"

    text = re.sub(r'"data": \[\s*([0-9,\s]+?)\s*\]', compact_data, text, flags=re.DOTALL)
    MAP_PATH.parent.mkdir(parents=True, exist_ok=True)
    MAP_PATH.write_text(text + "\n", encoding="utf-8")


def write_resources() -> None:
    text = json.dumps(resource_catalog(TREES, ROCKS), indent=2, ensure_ascii=False)
    RESOURCE_PATH.parent.mkdir(parents=True, exist_ok=True)
    RESOURCE_PATH.write_text(text + "\n", encoding="utf-8")


def load_tilesets(map_data: dict[str, object]) -> list[tuple[int, int, int, Image.Image]]:
    tilesets = []
    for entry in map_data["tilesets"]:
        image_path = (MAP_PATH.parent / entry["image"]).resolve()
        atlas = Image.open(image_path).convert("RGBA")
        tilesets.append((entry["firstgid"], entry["tilecount"], entry["columns"], atlas))
    return tilesets


def draw_gid(canvas: Image.Image, tilesets: list[tuple[int, int, int, Image.Image]],
             gid: int, x: int, y: int) -> None:
    for first, count, columns, atlas in reversed(tilesets):
        if first <= gid < first + count:
            local = gid - first
            sx = (local % columns) * TILE
            sy = (local // columns) * TILE
            canvas.alpha_composite(atlas.crop((sx, sy, sx + TILE, sy + TILE)),
                                   (x * TILE, y * TILE))
            return
    raise ValueError(f"GID {gid} não pertence a nenhum tileset.")


def layer_properties(entry: dict[str, object]) -> dict[str, object]:
    return {item["name"]: item["value"] for item in entry.get("properties", [])}


def render_map(map_data: dict[str, object]) -> Image.Image:
    canvas = Image.new("RGBA", (W * TILE, H * TILE), (0, 0, 0, 0))
    tilesets = load_tilesets(map_data)

    def draw_flat(layer_entry: dict[str, object]) -> None:
        for index, gid in enumerate(layer_entry["data"]):
            if gid:
                draw_gid(canvas, tilesets, gid, index % W, index // W)

    background = []
    world = []
    depth = []
    foreground = []
    for entry in map_data["layers"]:
        if entry["type"] != "tilelayer" or not entry.get("visible", True):
            continue
        properties = layer_properties(entry)
        render_layer = properties.get("renderLayer", "background")
        if properties.get("depthMode") == "feet":
            max_row = max((index // W for index, gid in enumerate(entry["data"]) if gid), default=-1)
            depth.append(((max_row + 1) * TILE, entry["name"], entry))
        elif render_layer == "background":
            background.append(entry)
        elif render_layer == "foreground":
            foreground.append(entry)
        else:
            world.append(entry)

    for entry in background:
        draw_flat(entry)
    for entry in world:
        draw_flat(entry)
    for _, _, entry in sorted(depth, key=lambda item: (item[0], item[1])):
        draw_flat(entry)
    for entry in foreground:
        draw_flat(entry)
    return canvas


def crop_scaled(canvas: Image.Image, box: tuple[int, int, int, int], scale: int,
                path: Path) -> None:
    crop = canvas.crop(box)
    crop.resize((crop.width * scale, crop.height * scale), Image.Resampling.NEAREST).save(path)


def tree_occlusion_preview(canvas: Image.Image, map_data: dict[str, object]) -> Image.Image:
    # A árvore oeste B é usada como demonstração; o jogador é apenas ilustrativo.
    tree_name = "Tree_West_B"
    tree_x, tree_y = 2, 22
    tree_feet = (tree_y + 4) * TILE
    player_path = GAME / "Content" / "Textures" / "Player.png"
    player = Image.open(player_path).convert("RGBA").crop((1, 1, 17, 17))
    preview = canvas.copy()
    player_x = tree_x * TILE + 24 - 8
    behind_y = tree_feet - 24
    front_y = tree_feet - 8
    preview.alpha_composite(player, (player_x, behind_y))
    tree = next(entry for entry in map_data["layers"] if entry["name"] == tree_name)
    tilesets = load_tilesets(map_data)
    for index, gid in enumerate(tree["data"]):
        if gid:
            draw_gid(preview, tilesets, gid, index % W, index // W)
    preview.alpha_composite(player, (player_x, front_y))
    return preview


def write_manifest(lake: set[tuple[int, int]], obstacle_count: int, resource_count: int) -> None:
    lines = [
        "# Lote 6B/6C — mapa Farm",
        "",
        "**Prévia estática, não screenshot.** As imagens desta pasta são derivadas de",
        "`src/CCChaos.Game/Data/Maps/Farm.tmj` e dos PNGs finais do Lote 6A por",
        "`scripts/art/generate_farm_map.py`. O jogador na prévia de oclusão é ilustrativo",
        "e não faz parte do mapa.",
        "",
        "## Status",
        "",
        "- **Técnico:** o 6B criou o mapa e o 6C o registrou como área jogável, com spawn,",
        "  portal para o Pátio, colisão permanente de cercas/props, recursos com colisão",
        "  reidratada e regiões de farming. O 18A converteu árvores/pedras em catálogo próprio;",
        "  o 18B expôs machado/picareta, dano, toco e remoção com colisão atualizada.",
        "- **Visual:** provisório/parcial. Usa a arte do 6A, não tem prédios finais e não",
        "  passou por aprovação estética nem por screenshot de runtime.",
        "",
        "## Arquivo e dimensões",
        "",
        "- `src/CCChaos.Game/Data/Maps/Farm.tmj`: 80×64 tiles, 16×16 px, 1280×1024 px.",
        "- `mapId`: `farm`; registrado em `Data/settings.json` como primeira entrada de",
        "  `mapFiles`, portanto é a área inicial de um jogo novo. Saves existentes mantêm",
        "  `areaId` como autoridade.",
        "- Camada de terreno única: `Ground` (`layerRole=terrain`, `renderLayer=background`).",
        "- `Details`: `renderLayer=world`, plana, com cercas, arbustos, troncos e overlays.",
        "- 13 camadas `Tree_*`: `renderLayer=world`, `depthMode=feet`, uma composição 3×4 por árvore.",
        "- 5 camadas `Rock_*`: `renderLayer=world`, `depthMode=feet`, uma composição 2×2 por pedra com oclusão correta.",
        "- `Obstacles`: `renderLayer=world`, invisível (tile 63 de `FarmProps` é transparente),",
        f"  sólida nos footprints permanentes ({obstacle_count} células: cercas, arbustos e troncos caídos).",
        "- `Locations`: `objectgroup` com 1 spawn e 1 transição.",
        "- `Data/resources.json`: catálogo Game-owned de 18 recursos conversíveis (13 árvores e 5 pedras).",
        f"  Seus {resource_count} tiles de colisão não estão em `Obstacles`; a cena os reidrata em runtime.",
        "",
        "## Objetos autorados",
        "",
        "| Objeto | Tipo | Tile/pixel | Destino |",
        "|---|---|---|---|",
        "| `start` | spawn | `(5,9)` / `80,144` | início de jogo novo e chegada do Pátio |",
        "| `toCourtyard` | transition | `(2,9)` 16×16 | `courtyard` / `start` |",
        "",
        "O Pátio recebeu `toFarm` em `(3..4,13..14)` mirando `farm/start`. O portal",
        "Farm→Room e o link reverso Room→Farm foram removidos: o topo da Fazenda não",
        "teleporta mais. A Sala continua acessível por `F3` e pelo Pátio, com o ponto de",
        "sono e o ciclo diário preservados.",
        "",
        "## Tilesets e GIDs",
        "",
        "| Tileset | firstgid | tilecount | asset |",
        "|---|---:|---:|---|",
        "| `FarmTerrain` | 1 | 64 | `Textures/FarmTerrain` |",
        "| `FarmProps` | 65 | 64 | `Textures/FarmProps` |",
        "",
        "Os GIDs são locais deste mapa. Não reutilize `firstgid=9/73` do Pátio.",
        "",
        "- Grama: IDs locais 0–2 (GIDs 1–3), `terrain=grass`, farmável/escavável.",
        "- Terra: IDs locais 3–4 e 22–37 (GIDs 4–5 e 23–38), `terrain=dirt`, farmável/escavável.",
        "- Trilha: IDs locais 5–21 (GIDs 6–22), `terrain=dirtPath`, não farmável, escavável.",
        "- Água: IDs locais 38–54 (GIDs 39–55), `terrain=water`, `solid=true`,",
        "  não farmável, não escavável.",
        "- `FarmProps` ID local 63 (GID 128): transparente, `solid=true`; usado só em `Obstacles`.",
        "",
        "## Regiões autorais",
        "",
        "| Reserva | Retângulo (tiles) | Material |",
        "|---|---|---|",
        "| Casa | `(6..15, 3..8)` | trilha (pátio) |",
        "| Caixa de entrega | `(17..18, 4..5)` | trilha (pátio) |",
        "| Caixa de correio | `(17, 7)` | trilha (pátio) |",
        "| Estufa | `(21..29, 2..8)` | trilha (pátio) |",
        "| Celeiro | `(31..39, 2..8)` | trilha (pátio) |",
        "| Canteiro principal | `(9..30, 20..36)` — 22×17 | terra |",
        "| Canteiro secundário | `(36..44, 24..32)` — 9×9 | terra |",
        "| **Área de teste livre** | **`(11..18, 23..28)` — 8×6** | terra |",
        "",
        "`Data/farmland.json` declara `farm.main` (`9,20,22,17`) e `farm.secondary`",
        "(`36,24,9,9`), além de preservar `courtyard.garden`. A área de teste fica dentro",
        "de `farm.main` e não recebe uma região separada.",
        "",
        "## Água, obstáculos e conectividade",
        "",
        f"- O lago é um único componente de água com {len(lake)} células, dentro da margem do mapa.",
        f"- A caixa delimitadora é `({min(x for x, _ in lake)}..{max(x for x, _ in lake)}, "
        f"{min(y for _, y in lake)}..{max(y for _, y in lake)})`; a forma é orgânica, com lóbulos.",
        "- Cercas bloqueiam cada célula ocupada, mantendo as aberturas autoradas. Arbustos",
        "  e troncos caídos bloqueiam somente a linha inferior 2×1 do footprint.",
        "- Cada árvore tem colisão apenas no tile do tronco `(x+1,y+3)`, fornecida por",
        "  `resources.json` e reidratada como obstáculo dinâmico. A copa 3×4 continua sem colisão.",
        "- Cada pedra 2×2 bloqueia apenas a linha inferior de 2 tiles, também reidratada.",
        "- O gerador executa BFS a partir de `(5,9)` ignorando água, obstáculos permanentes e",
        "  footprints de recursos; todas as células restantes são alcançáveis. A rede de trilhas",
        "  e os acessos aos canteiros continuam abertos.",
        "",
        "## Recursos conversíveis",
        "",
        "`Data/resources.json` é emitido pelo mesmo gerador a partir das listas `TREES` e `ROCKS`,",
        "portanto IDs, camadas e footprints não podem divergir do mapa. O catálogo é autoridade de",
        "gameplay; a arte continua nas camadas `Tree_*`/`Rock_*`.",
        "",
        "| Tipo | IDs | Ferramenta | Estágios | Hits | Recompensa | Footprint |",
        "|---|---|---|---|---:|---|---|",
        "| `tree` | `farm.tree.*` (13) | `axe` | intacto → toco → removido | 10 + 5 | 12 madeira + 5 madeira | tronco 1×1 |",
        "| `rock` | `farm.rock.*` (5) | `pickaxe` | intacto → removido | 1 | 1 pedra | base 2×1 |",
        "",
        "O 18C aplica a ferramenta autorada por `UseTool` e concede a recompensa somente ao",
        "concluir cada transição. Ferramenta errada e golpes intermediários não geram itens.",
        "Se a recompensa inteira não couber no inventário, o golpe final não altera estágio,",
        "HP, colisão nem itens. No toco, a árvore desenha apenas a linha inferior da camada;",
        "ao remover, a camada deixa de ser desenhada e o footprint sai da colisão. Estágio e",
        "HP restante são persistidos no save principal; não há regeneração.",
        "",
        "## Árvores",
        "",
        "Cada árvore é uma composição 3×4 com âncora na base da linha mais baixa",
        "(`FeetY=(y+4)*16`) e bounds visuais `(x*16, y*16, 48, 64)`. As camadas são",
        "`Tree_West_A..D`, `Tree_North_A..D`, `Tree_East_A..B` e `Tree_South_A..C`.",
        "A colisão de tronco não transforma a copa inteira em obstáculo.",
        "",
        "## Prévia de oclusão",
        "",
        "`farm_tree_occlusion_4x.png` recorta a árvore `Tree_West_B` em `(2,22)` e mostra",
        "o jogador existente atrás e à frente da base. A ordenação usa `FeetY`; o jogador",
        "é apenas uma referência visual e não é uma entidade autorada no mapa.",
        "",
        "## Arquivos de prévia",
        "",
        "| Arquivo | Conteúdo |",
        "|---|---|",
        "| `farm_map_1x.png` | mapa completo em 1× |",
        "| `farm_plot_4x.png` | recorte do canteiro principal e da área de teste, 4× nearest |",
        "| `farm_lake_4x.png` | recorte do lago e da margem, 4× nearest |",
        "| `farm_tree_occlusion_4x.png` | recorte da árvore com jogador atrás/à frente, 4× nearest |",
        "",
        "## Reprodução",
        "",
        "```sh",
        "python3 scripts/art/generate_farm_map.py",
        "```",
        "",
        "O script grava o `.tmj`, relê o arquivo gravado e gera as prévias a partir dos",
        "PNGs finais. Não há asset, recorte ou coordenada de Stardew Valley.",
        "",
        "## Lacunas e limites",
        "",
        "- Sem sprites finais de casa, estufa, celeiro, caixa de envio ou correio;",
        "  os pátios de trilha são apenas reservas de footprint.",
        "- Sem portas interativas, construção, clima, estações no mapa ou animação.",
        "- Cercas, arbustos e troncos caídos têm colisão estática e não são destrutíveis.",
        "- Árvores e pedras já aceitam machado/picareta, dano, toco e remoção, mas ainda não",
        "  concedem recompensa, não regeneram e não gravam o estágio no save.",
        "- A agenda de `courtyard.greeter` visita a fazenda pelo Pátio e retorna por lá;",
        "  a Sala continua no fluxo por Pátio e `F3`, sem portal direto Farm↔Room.",
        "- A arte continua provisória e não houve aceite estético humano.",
        "",
    ]
    PREVIEW.mkdir(parents=True, exist_ok=True)
    (PREVIEW / "farm-map-manifest.md").write_text("\n".join(lines), encoding="utf-8")

def main() -> None:
    require_owner_art_authorization("generate_farm_map.py")
    grid, lake, details, obstacles = build_layout()
    footprints = resource_cells()
    assert_connectivity(grid, (5, 9), obstacles | footprints)
    if any((x, y) in footprints for x in range(9, 31) for y in range(20, 37)):
        raise ValueError("Recurso dentro do campo principal.")
    if any((x, y) in footprints for x in range(36, 45) for y in range(24, 33)):
        raise ValueError("Recurso dentro do campo secundário.")
    if (5, 9) in footprints:
        raise ValueError("Recurso sobre o spawn autorado.")
    if (2, 9) in footprints:
        raise ValueError("Recurso sobre o portal autorado.")
    map_data = build_map(grid, details, obstacles)
    write_map(map_data)
    write_resources()
    map_data = json.loads(MAP_PATH.read_text(encoding="utf-8"))
    canvas = render_map(map_data)
    PREVIEW.mkdir(parents=True, exist_ok=True)
    canvas.save(PREVIEW / "farm_map_1x.png")
    crop_scaled(canvas, (8 * TILE, 17 * TILE, 32 * TILE, 38 * TILE), 4,
                PREVIEW / "farm_plot_4x.png")
    crop_scaled(canvas, (54 * TILE, 28 * TILE, 80 * TILE, 61 * TILE), 4,
                PREVIEW / "farm_lake_4x.png")
    occlusion = tree_occlusion_preview(canvas, map_data)
    crop_scaled(occlusion, (0, 17 * TILE, 14 * TILE, 31 * TILE), 4,
                PREVIEW / "farm_tree_occlusion_4x.png")
    write_manifest(lake, len(obstacles), len(footprints))
    print(f"Farm.tmj: {W}x{H}, {len(map_data['layers'])} camadas")
    print(f"Água: {len(lake)} células; obstáculos estáticos: {len(obstacles)}; "
          f"footprints de recursos: {len(footprints)}; prévias em {PREVIEW}")


if __name__ == "__main__":
    main()
