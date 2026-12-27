#!/usr/bin/env python3
"""Gera o mapa original EcologyGrove e adiciona a trilha ecológica à Farm (Fase 31).

O mapa é autoral, determinístico e usa apenas o tileset original EcologyTerrain,
mais o tileset de props já existente para colisão de objeto colocado.
"""
from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAPS = ROOT / "src" / "CCChaos.Game" / "Content" / "Maps"
FARM_PATH = MAPS / "Farm.tmj"
OUT_PATH = MAPS / "EcologyGrove.tmj"

W, H = 60, 42
TS = 16

# Linhas do tileset EcologyTerrain (8x8): terra, sólido, farmável, escavável.
ROW_SPECS = [
    ("grass", False, True, True),
    ("meadow", False, True, True),
    ("forestFloor", False, True, True),
    ("wetGround", False, False, True),
    ("sand", False, False, True),
    ("soil", False, True, True),
    ("eventMoss", False, False, True),
    ("water", True, False, False),
]


def prop(name: str, kind: str, value):
    return {"name": name, "type": kind, "value": value}


def cell(x: int, y: int) -> tuple[int, int, int]:
    return x, y, 0


def main() -> None:
    farm = json.loads(FARM_PATH.read_text(encoding="utf-8"))
    farm_props_tileset = json.loads(json.dumps(farm["tilesets"][1]))

    # Matriz de estilos por linha do tileset.
    style = [[0 for _ in range(W)] for _ in range(H)]

    def fill(x0: int, y0: int, x1: int, y1: int, row: int) -> None:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if 0 <= x < W and 0 <= y < H:
                    style[y][x] = row

    # Clareira (primavera/verão/outono/inverno): grama e prados.
    fill(2, 2, 25, 14, 0)
    for y in range(4, 13):
        for x in range(25, 14, -2) if False else range(16, 24):
            if (x + y) % 3 == 0:
                style[y][x] = 1

    # Bosque multi-espécie.
    fill(28, 2, 44, 14, 2)
    fill(28, 2, 30, 3, 0)

    # Espaço de evento.
    fill(46, 2, 57, 14, 6)
    fill(46, 12, 57, 14, 0)

    # Úmido/sombreado.
    fill(2, 17, 21, 34, 2)
    for y in range(18, 33):
        for x in range(3, 20):
            if (x * 3 + y * 5) % 4 == 0 or (x + y) % 7 == 0:
                style[y][x] = 3
    fill(4, 19, 9, 23, 3)
    fill(11, 27, 18, 32, 3)

    # Arbustos.
    fill(23, 17, 35, 26, 0)

    # Plantio ecológico.
    fill(23, 28, 38, 39, 5)

    # Costa: areia e água; ilha de areia inacessível cercada por água.
    fill(40, 17, 57, 33, 4)
    fill(40, 34, 59, 41, 7)
    fill(48, 36, 50, 38, 4)

    # Variação determinística dos tiles de cada linha.
    data: list[int] = []
    for y in range(H):
        for x in range(W):
            row = style[y][x]
            variant = (x * 7 + y * 11 + (x ^ y)) % 8
            # Faixas de areia e água usam variação mais suave.
            if row in (4, 7):
                variant = (x + y * 3) % 8
            data.append(1 + row * 8 + variant)

    tileset_props = []
    for row, (terrain, solid, farmable, diggable) in enumerate(ROW_SPECS):
        for col in range(8):
            tile_id = row * 8 + col
            properties = [
                prop("terrain", "string", terrain),
                prop("farmable", "bool", farmable),
                prop("diggable", "bool", diggable),
            ]
            if solid:
                properties.insert(1, prop("solid", "bool", True))
            tileset_props.append({"id": tile_id, "properties": properties})

    # Garante a propriedade solid do tile 127 do FarmProps (colisão de props).
    if not any(tile.get("id") == 127 for tile in farm_props_tileset.get("tiles", [])):
        farm_props_tileset.setdefault("tiles", []).append(
            {"id": 127, "properties": [prop("solid", "bool", True)]})

    def obj_point(obj_id: int, name: str, kind: str, tx: int, ty: int, properties=None):
        item = {
            "id": obj_id,
            "name": name,
            "type": kind,
            "x": tx * TS,
            "y": ty * TS,
            "width": 0,
            "height": 0,
            "visible": True,
            "rotation": 0,
            "opacity": 1,
            "point": True,
        }
        if properties:
            item["properties"] = properties
        return item

    def obj_rect(obj_id: int, name: str, kind: str, tx: int, ty: int, tw: int, th: int, properties=None):
        item = {
            "id": obj_id,
            "name": name,
            "type": kind,
            "x": tx * TS,
            "y": ty * TS,
            "width": tw * TS,
            "height": th * TS,
            "visible": True,
            "rotation": 0,
            "opacity": 1,
        }
        if properties:
            item["properties"] = properties
        return item

    objects = []
    next_id = 1

    def add(item):
        nonlocal next_id
        item["id"] = next_id
        next_id += 1
        objects.append(item)
        return item

    # Spawns e transição para a fazenda.
    add(obj_point(0, "start", "spawn", 7, 36))
    add(obj_point(0, "fromFarm", "spawn", 7, 37))
    add(obj_rect(0, "toFarm", "transition", 3, 36, 2, 2, [
        prop("targetMap", "string", "farm"),
        prop("targetSpawn", "string", "fromEcologyGrove"),
        prop("requiresInteraction", "bool", True),
    ]))

    # Sete zonas ecológicas.
    zones = [
        ("clearingZone", "clearing", 2, 2, 24, 13),
        ("groveZone", "grove", 28, 2, 17, 13),
        ("eventZone", "event", 46, 2, 12, 13),
        ("shadedZone", "shaded", 2, 17, 20, 18),
        ("bushZone", "bushes", 23, 17, 13, 10),
        ("plantingZone", "planting", 23, 28, 16, 12),
        ("coastZone", "coast", 40, 17, 18, 22),
    ]
    for name, kind, tx, ty, tw, th in zones:
        add(obj_rect(0, name, "forageZone", tx, ty, tw, th, [prop("zoneKind", "string", kind)]))

    # Arbustos sazonais persistentes.
    bushes = [
        ("bush.ecology.spring", "springBush", 25, 20),
        ("bush.ecology.autumn", "autumnBush", 30, 22),
        ("bush.ecology.winter", "winterBush", 34, 24),
    ]
    for entity_id, species, tx, ty in bushes:
        add(obj_point(0, entity_id, "forageBush", tx, ty, [
            prop("entityId", "string", entity_id),
            prop("speciesId", "string", species),
        ]))

    # Árvores silvestres autoradas (bosque, sombreado e plantio).
    trees = [
        ("tree.ecology.sunwillow01", "sunwillow", 31, 5, 4),
        ("tree.ecology.sunwillow02", "sunwillow", 42, 5, 3),
        ("tree.ecology.ironoak01", "ironoak", 35, 8, 4),
        ("tree.ecology.ironoak02", "ironoak", 41, 11, 2),
        ("tree.ecology.mistpine01", "mistpine", 6, 21, 4),
        ("tree.ecology.mistpine02", "mistpine", 13, 29, 3),
        ("tree.ecology.mistpine03", "mistpine", 18, 32, 2),
        ("tree.ecology.ironoak03", "ironoak", 36, 37, 4),
    ]
    for entity_id, species, tx, ty, stage in trees:
        add(obj_point(0, entity_id, "forageTree", tx, ty, [
            prop("entityId", "string", entity_id),
            prop("speciesId", "string", species),
            prop("stage", "int", stage),
        ]))

    # Objeto colocado (caso negativo de ocupação/colisão) no bosque.
    sign_tx, sign_ty = 38, 12
    add(obj_rect(0, "ecologySign", "prop", sign_tx, sign_ty, 1, 1, [
        prop("entityId", "string", "sign.ecologyGrove"),
        prop("propId", "string", "sign"),
    ]))

    obstacles = [0] * (W * H)
    # Tile 192 (FarmProps 127, sólido) cria casos negativos intencionais em cada zona:
    # placa do bosque, rochas nas bordas de clareira/evento/sombra/plantio e água na costa.
    for obstacle_x, obstacle_y in [(sign_tx, sign_ty), (24, 13), (56, 13), (20, 33), (24, 39)]:
        obstacles[obstacle_y * W + obstacle_x] = 192

    map_doc = {
        "type": "map",
        "version": "1.10",
        "orientation": "orthogonal",
        "renderorder": "right-down",
        "infinite": False,
        "width": W,
        "height": H,
        "tilewidth": TS,
        "tileheight": TS,
        "nextlayerid": 4,
        "nextobjectid": next_id,
        "properties": [
            prop("mapId", "string", "ecologyGrove"),
            prop("climate", "string", "outdoor"),
            prop("contentRevision", "string", "phase31-1"),
        ],
        "tilesets": [
            {
                "firstgid": 1,
                "name": "EcologyTerrain",
                "tilewidth": TS,
                "tileheight": TS,
                "columns": 8,
                "tilecount": 64,
                "image": "../Tilesheets/EcologyTerrain.png",
                "imagewidth": 128,
                "imageheight": 128,
                "properties": [prop("contentAsset", "string", "Tilesheets/EcologyTerrain")],
                "tiles": tileset_props,
            },
            dict(farm_props_tileset, firstgid=65),
        ],
        "layers": [
            {
                "id": 1,
                "name": "Ground",
                "type": "tilelayer",
                "width": W,
                "height": H,
                "x": 0,
                "y": 0,
                "visible": True,
                "opacity": 1,
                "data": data,
                "properties": [
                    prop("renderLayer", "string", "background"),
                    prop("layerRole", "string", "terrain"),
                ],
            },
            {
                "id": 2,
                "name": "Obstacles",
                "type": "tilelayer",
                "width": W,
                "height": H,
                "x": 0,
                "y": 0,
                "visible": True,
                "opacity": 1,
                "data": obstacles,
                "properties": [prop("renderLayer", "string", "world")],
            },
            {
                "id": 3,
                "name": "Locations",
                "type": "objectgroup",
                "x": 0,
                "y": 0,
                "visible": True,
                "opacity": 1,
                "draworder": "topdown",
                "objects": objects,
            },
        ],
    }
    OUT_PATH.write_text(json.dumps(map_doc, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")

    # Acesso sul da Farm: trilha visível no mesmo padrão do caminho vertical existente
    # (x=60..61), transição de contato na última linha e placa ao lado da saída.
    farm_width = farm["width"]
    farm_layers = {layer["name"]: layer for layer in farm["layers"]}
    farm_ground = farm_layers["Ground"]
    farm_obstacles = farm_layers["Obstacles"]
    trail_tiles = [(13, 15), (14, 16), (15, 13), (16, 14)]
    for trail_y in range(59, 75):
        left, right = trail_tiles[trail_y % 4]
        farm_ground["data"][trail_y * farm_width + 60] = left
        farm_ground["data"][trail_y * farm_width + 61] = right

    # Remove a placa/portal antigos do lado leste e mantém apenas a saída sul.
    old_sign_x, old_sign_y = 85, 18
    farm_obstacles["data"][old_sign_y * farm_width + old_sign_x] = 0
    sign_x, sign_y = 59, 73
    farm_obstacles["data"][sign_y * farm_width + sign_x] = 192

    locations = farm_layers["Locations"]
    next_farm_object = farm["nextobjectid"]

    def upsert_farm_object(template):
        nonlocal next_farm_object
        existing = next((item for item in locations["objects"] if item["name"] == template["name"]), None)
        if existing is None:
            template["id"] = next_farm_object
            next_farm_object += 1
            locations["objects"].append(template)
            return
        existing_id = existing["id"]
        existing.clear()
        existing.update(template)
        existing["id"] = existing_id

    upsert_farm_object(obj_point(0, "fromEcologyGrove", "spawn", 60, 72))
    upsert_farm_object(obj_rect(0, "toEcologyGrove", "transition", 60, 74, 2, 1, [
        prop("targetMap", "string", "ecologyGrove"),
        prop("targetSpawn", "string", "fromFarm"),
        prop("requiresInteraction", "bool", False),
    ]))
    upsert_farm_object(obj_rect(0, "ecologyTrailSign", "prop", sign_x, sign_y, 1, 1, [
        prop("entityId", "string", "sign.ecologyTrail"),
        prop("propId", "string", "sign"),
    ]))
    farm["nextobjectid"] = next_farm_object
    FARM_PATH.write_text(json.dumps(farm, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")

    print(f"Mapa gerado: {OUT_PATH} ({W}x{H}, {len(objects)} objetos)")


if __name__ == "__main__":
    main()
