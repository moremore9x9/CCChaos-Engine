#!/usr/bin/env python3
"""Gera os mapas ecológicos focados da Fase 31 e a trilha sul da Farm.

Cada mapa é autoral, determinístico e usa apenas o tileset original EcologyTerrain,
mais o tileset de props já existente (FarmProps) para colisão de obstáculos.
Os mapas são inspirados nas regiões de Stardew Valley (prado, bosque, viveiro,
bosque sombrio, sebes, praia e clareira de evento), sem copiar layouts ou arte.
"""
from __future__ import annotations

import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MAPS = ROOT / "src" / "CCChaos.Game" / "Content" / "Maps"
FARM_PATH = MAPS / "Farm.tmj"
TS = 16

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

REVISION = "phase31-2"


def prop(name: str, kind: str, value):
    return {"name": name, "type": kind, "value": value}


class MapBuilder:
    def __init__(self, map_id: str, width: int, height: int, base_row: int = 0):
        self.map_id = map_id
        self.width = width
        self.height = height
        self.style = [[base_row for _ in range(width)] for _ in range(height)]
        self.obstacles = [0] * (width * height)
        self.objects = []
        self._next_id = 1

    def fill(self, x0: int, y0: int, x1: int, y1: int, row: int) -> None:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if 0 <= x < self.width and 0 <= y < self.height:
                    self.style[y][x] = row

    def obstacle(self, tx: int, ty: int) -> None:
        self.obstacles[ty * self.width + tx] = 192

    def _add(self, item):
        item["id"] = self._next_id
        self._next_id += 1
        self.objects.append(item)
        return item

    def point(self, name: str, kind: str, tx: int, ty: int, properties=None):
        item = {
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
        return self._add(item)

    def rect(self, name: str, kind: str, tx: int, ty: int, tw: int, th: int, properties=None):
        item = {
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
        return self._add(item)

    def spawn(self, name: str, tx: int, ty: int) -> None:
        self.point(name, "spawn", tx, ty)

    def transition(self, name: str, tx: int, ty: int, tw: int, th: int,
                   target_map: str, target_spawn: str, interactive: bool = True) -> None:
        self.rect(name, "transition", tx, ty, tw, th, [
            prop("targetMap", "string", target_map),
            prop("targetSpawn", "string", target_spawn),
            prop("requiresInteraction", "bool", interactive),
        ])

    def zone(self, name: str, zone_kind: str, tx: int, ty: int, tw: int, th: int) -> None:
        self.rect(name, "forageZone", tx, ty, tw, th, [prop("zoneKind", "string", zone_kind)])

    def bush(self, entity_id: str, species: str, tx: int, ty: int) -> None:
        self.point(entity_id, "forageBush", tx, ty, [
            prop("entityId", "string", entity_id),
            prop("speciesId", "string", species),
        ])

    def tree(self, entity_id: str, species: str, tx: int, ty: int, stage: int) -> None:
        self.point(entity_id, "forageTree", tx, ty, [
            prop("entityId", "string", entity_id),
            prop("speciesId", "string", species),
            prop("stage", "int", stage),
        ])

    def sign(self, entity_id: str, tx: int, ty: int, dialogue_id: str) -> None:
        self.rect(entity_id, "prop", tx, ty, 1, 1, [
            prop("entityId", "string", entity_id),
            prop("propId", "string", "sign"),
            prop("checkDialogueId", "string", dialogue_id),
        ])
        self.obstacle(tx, ty)

    def to_document(self, tileset_props: list[dict], farm_props_tileset: dict) -> dict:
        data: list[int] = []
        for y in range(self.height):
            for x in range(self.width):
                row = self.style[y][x]
                variant = (x * 7 + y * 11 + (x ^ y)) % 8
                if row in (4, 7):
                    variant = (x + y * 3) % 8
                data.append(1 + row * 8 + variant)
        return {
            "type": "map",
            "version": "1.10",
            "orientation": "orthogonal",
            "renderorder": "right-down",
            "infinite": False,
            "width": self.width,
            "height": self.height,
            "tilewidth": TS,
            "tileheight": TS,
            "nextlayerid": 4,
            "nextobjectid": self._next_id,
            "properties": [
                prop("mapId", "string", self.map_id),
                prop("climate", "string", "outdoor"),
                prop("contentRevision", "string", REVISION),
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
                    "width": self.width,
                    "height": self.height,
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
                    "width": self.width,
                    "height": self.height,
                    "x": 0,
                    "y": 0,
                    "visible": True,
                    "opacity": 1,
                    "data": self.obstacles,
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
                    "objects": self.objects,
                },
            ],
        }


def build_meadow() -> MapBuilder:
    b = MapBuilder("ecologyMeadow", 48, 34)
    # Prado central com trevos e flores: grama e prado, cortado por trilhas de folhas.
    for y in range(3, 29):
        for x in range(4, 44):
            if (x * 3 + y * 5) % 5 == 0:
                b.style[y][x] = 1
    for x in range(2, 46):
        b.style[16][x] = 2
    for y in range(1, 34):
        b.style[y][23] = 2
        b.style[y][24] = 2
    for y in range(1, 17):
        b.style[y][9] = 2
        b.style[y][10] = 2
    for x in range(1, 46):
        b.style[13][x] = 2
        b.style[25][x] = 2
    b.zone("clearingZone", "clearing", 4, 3, 40, 26)
    for cx, cy in [(7, 5), (40, 5), (7, 27), (40, 27)]:
        b.obstacle(cx, cy)
    # Água no canto sudeste, fora da zona de coleta.
    b.fill(36, 29, 43, 32, 7)
    # Entrada/saída da fazenda e portais interativos para os seis mapas focados.
    b.transition("toFarm", 23, 32, 2, 1, "farm", "fromEcologyMeadow", interactive=True)
    b.transition("toGrove", 8, 1, 3, 1, "ecologyGrove", "fromMeadow", interactive=True)
    b.transition("toNursery", 22, 1, 3, 1, "ecologyNursery", "fromMeadow", interactive=True)
    b.transition("toShaded", 1, 12, 1, 3, "ecologyShaded", "fromMeadow", interactive=True)
    b.transition("toBramble", 46, 12, 1, 3, "ecologyBramble", "fromMeadow", interactive=True)
    b.transition("toBeach", 1, 24, 1, 3, "ecologyBeach", "fromMeadow", interactive=True)
    b.transition("toAmberGlade", 46, 24, 1, 3, "ecologyAmberGlade", "fromMeadow", interactive=True)
    b.spawn("start", 23, 20)
    b.spawn("fromFarm", 23, 30)
    b.spawn("fromGrove", 9, 3)
    b.spawn("fromNursery", 23, 3)
    b.spawn("fromShaded", 3, 13)
    b.spawn("fromBramble", 44, 13)
    b.spawn("fromBeach", 3, 25)
    b.spawn("fromAmberGlade", 44, 25)
    b.sign("sign.meadow", 26, 31, "sign.meadow")
    return b


def build_grove() -> MapBuilder:
    b = MapBuilder("ecologyGrove", 44, 32, base_row=2)
    # Pequenas clareiras de grama entremeadas ao chão de folhas.
    b.fill(3, 3, 5, 4, 0)
    b.fill(18, 4, 19, 5, 0)
    b.fill(31, 18, 33, 19, 0)
    b.fill(13, 19, 15, 20, 0)
    b.fill(36, 24, 38, 26, 7)
    b.zone("groveZone", "grove", 3, 3, 38, 26)
    for cx, cy in [(38, 6), (5, 27), (12, 10)]:
        b.obstacle(cx, cy)
    trees = [
        ("tree.grove.sunwillow01", "sunwillow", 8, 8, 4),
        ("tree.grove.sunwillow02", "sunwillow", 12, 6, 3),
        ("tree.grove.sunwillow03", "sunwillow", 6, 13, 1),
        ("tree.grove.sunwillow04", "sunwillow", 15, 13, 0),
        ("tree.grove.ironoak01", "ironoak", 26, 8, 4),
        ("tree.grove.ironoak02", "ironoak", 32, 12, 3),
        ("tree.grove.ironoak03", "ironoak", 28, 17, 2),
        ("tree.grove.ironoak04", "ironoak", 22, 21, 0),
        ("tree.grove.mistpine01", "mistpine", 10, 22, 4),
        ("tree.grove.mistpine02", "mistpine", 16, 25, 2),
        ("tree.grove.mistpine03", "mistpine", 34, 24, 4),
        ("tree.grove.mistpine04", "mistpine", 36, 8, 1),
    ]
    for entity_id, species, tx, ty, stage in trees:
        b.tree(entity_id, species, tx, ty, stage)
    b.transition("toMeadow", 20, 30, 3, 1, "ecologyMeadow", "fromGrove", interactive=True)
    b.spawn("start", 21, 16)
    b.spawn("fromMeadow", 21, 28)
    b.sign("sign.grove", 18, 29, "sign.grove")
    return b


def build_nursery() -> MapBuilder:
    b = MapBuilder("ecologyNursery", 40, 30)
    # Viveiro de solo para plantio silvestre e uma faixa de bosque com chão de folhas.
    b.fill(4, 5, 28, 25, 5)
    b.fill(30, 4, 37, 26, 2)
    b.fill(35, 23, 37, 25, 0)
    b.zone("plantingZone", "planting", 4, 5, 25, 21)
    b.zone("groveZone", "grove", 30, 4, 8, 23)
    for cx, cy in [(10, 10), (20, 16), (25, 20), (36, 8)]:
        b.obstacle(cx, cy)
    b.fill(2, 27, 4, 29, 7)
    b.fill(6, 27, 10, 29, 4)
    trees = [
        ("tree.nursery.sunwillow01", "sunwillow", 5, 7, 4),
        ("tree.nursery.ironoak01", "ironoak", 26, 24, 4),
        ("tree.nursery.mistpine01", "mistpine", 33, 10, 3),
        ("tree.nursery.sunwillow02", "sunwillow", 33, 20, 2),
    ]
    for entity_id, species, tx, ty, stage in trees:
        b.tree(entity_id, species, tx, ty, stage)
    b.transition("toMeadow", 18, 28, 3, 1, "ecologyMeadow", "fromNursery", interactive=True)
    b.spawn("start", 19, 3)
    b.spawn("fromMeadow", 19, 26)
    b.sign("sign.nursery", 22, 27, "sign.nursery")
    return b


def build_shaded() -> MapBuilder:
    b = MapBuilder("ecologyShaded", 42, 32, base_row=2)
    for y in range(4, 29):
        for x in range(3, 39):
            if (x * 3 + y * 5) % 4 == 0 or (x + y) % 7 == 0:
                b.style[y][x] = 3
    b.fill(24, 18, 27, 20, 7)
    b.zone("shadedZone", "shaded", 3, 3, 36, 26)
    for cx, cy in [(36, 6), (6, 26), (38, 20)]:
        b.obstacle(cx, cy)
    trees = [
        ("tree.shaded.mistpine01", "mistpine", 8, 9, 4),
        ("tree.shaded.mistpine02", "mistpine", 14, 8, 3),
        ("tree.shaded.mistpine03", "mistpine", 24, 10, 2),
        ("tree.shaded.mistpine04", "mistpine", 32, 14, 1),
        ("tree.shaded.mistpine05", "mistpine", 12, 23, 4),
        ("tree.shaded.mistpine06", "mistpine", 20, 22, 0),
    ]
    for entity_id, species, tx, ty, stage in trees:
        b.tree(entity_id, species, tx, ty, stage)
    b.transition("toMeadow", 19, 30, 3, 1, "ecologyMeadow", "fromShaded", interactive=True)
    b.spawn("start", 20, 16)
    b.spawn("fromMeadow", 20, 28)
    b.sign("sign.shaded", 17, 29, "sign.shaded")
    return b


def build_bramble() -> MapBuilder:
    b = MapBuilder("ecologyBramble", 44, 30, base_row=0)
    for y in range(4, 27):
        for x in range(4, 40):
            if (x + y * 3) % 6 == 0:
                b.style[y][x] = 2
    b.zone("bushZone", "bushes", 4, 4, 36, 23)
    for cx, cy in [(6, 7), (28, 14), (36, 22)]:
        b.obstacle(cx, cy)
    bushes = [
        ("bush.bramble.spring01", "springBush", 8, 10),
        ("bush.bramble.spring02", "springBush", 14, 20),
        ("bush.bramble.autumn01", "autumnBush", 24, 10),
        ("bush.bramble.autumn02", "autumnBush", 30, 20),
        ("bush.bramble.winter01", "winterBush", 34, 9),
        ("bush.bramble.winter02", "winterBush", 20, 23),
    ]
    for entity_id, species, tx, ty in bushes:
        b.bush(entity_id, species, tx, ty)
    b.transition("toMeadow", 20, 28, 3, 1, "ecologyMeadow", "fromBramble", interactive=True)
    b.spawn("start", 21, 15)
    b.spawn("fromMeadow", 21, 26)
    b.sign("sign.bramble", 18, 27, "sign.bramble")
    return b


def build_beach() -> MapBuilder:
    b = MapBuilder("ecologyBeach", 48, 34, base_row=4)
    b.fill(0, 27, 47, 33, 7)
    b.fill(22, 29, 25, 31, 4)
    b.zone("coastZone", "coast", 3, 3, 42, 24)
    for cx, cy in [(7, 8), (40, 20), (15, 24)]:
        b.obstacle(cx, cy)
    b.transition("toMeadow", 22, 1, 3, 1, "ecologyMeadow", "fromBeach", interactive=True)
    b.spawn("start", 23, 12)
    b.spawn("fromMeadow", 23, 3)
    b.sign("sign.beach", 20, 2, "sign.beach")
    return b


def build_amber_glade() -> MapBuilder:
    b = MapBuilder("ecologyAmberGlade", 40, 30, base_row=0)
    b.fill(4, 4, 35, 25, 6)
    for y in range(4, 26):
        for x in range(4, 36):
            if (x * 3 + y * 5) % 7 == 0:
                b.style[y][x] = 0
    b.zone("eventZone", "event", 4, 4, 32, 22)
    for cx, cy in [(7, 6), (32, 7), (7, 23), (32, 22)]:
        b.obstacle(cx, cy)
    b.transition("toMeadow", 18, 28, 3, 1, "ecologyMeadow", "fromAmberGlade", interactive=True)
    b.spawn("start", 19, 15)
    b.spawn("fromMeadow", 19, 26)
    b.sign("sign.amber", 16, 27, "sign.amber")
    return b


def patch_farm(farm: dict) -> None:
    farm_width = farm["width"]
    farm_layers = {layer["name"]: layer for layer in farm["layers"]}
    farm_ground = farm_layers["Ground"]
    farm_obstacles = farm_layers["Obstacles"]
    trail_tiles = [(13, 15), (14, 16), (15, 13), (16, 14)]
    for trail_y in range(59, 75):
        left, right = trail_tiles[trail_y % 4]
        farm_ground["data"][trail_y * farm_width + 60] = left
        farm_ground["data"][trail_y * farm_width + 61] = right

    old_sign_x, old_sign_y = 85, 18
    farm_obstacles["data"][old_sign_y * farm_width + old_sign_x] = 0
    sign_x, sign_y = 59, 73
    farm_obstacles["data"][sign_y * farm_width + sign_x] = 192

    locations = farm_layers["Locations"]
    for stale in ("fromEcologyGrove", "toEcologyGrove"):
        locations["objects"] = [item for item in locations["objects"] if item.get("name") != stale]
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

    def point(name, kind, tx, ty):
        return {
            "name": name, "type": kind, "x": tx * TS, "y": ty * TS,
            "width": 0, "height": 0, "visible": True, "rotation": 0,
            "opacity": 1, "point": True,
        }

    def rect(name, kind, tx, ty, tw, th, properties):
        return {
            "name": name, "type": kind, "x": tx * TS, "y": ty * TS,
            "width": tw * TS, "height": th * TS, "visible": True, "rotation": 0,
            "opacity": 1, "properties": properties,
        }

    upsert_farm_object(point("fromEcologyMeadow", "spawn", 60, 72))
    upsert_farm_object(rect("toEcologyMeadow", "transition", 60, 74, 2, 1, [
        prop("targetMap", "string", "ecologyMeadow"),
        prop("targetSpawn", "string", "fromFarm"),
        prop("requiresInteraction", "bool", False),
    ]))
    upsert_farm_object(rect("ecologyTrailSign", "prop", sign_x, sign_y, 1, 1, [
        prop("entityId", "string", "sign.ecologyTrail"),
        prop("propId", "string", "sign"),
        prop("checkDialogueId", "string", "sign.ecologyTrail"),
    ]))
    farm["nextobjectid"] = next_farm_object


def main() -> None:
    farm = json.loads(FARM_PATH.read_text(encoding="utf-8"))
    farm_props_tileset = json.loads(json.dumps(farm["tilesets"][1]))
    if not any(tile.get("id") == 127 for tile in farm_props_tileset.get("tiles", [])):
        farm_props_tileset.setdefault("tiles", []).append(
            {"id": 127, "properties": [prop("solid", "bool", True)]})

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

    builders = [
        build_meadow(),
        build_grove(),
        build_nursery(),
        build_shaded(),
        build_bramble(),
        build_beach(),
        build_amber_glade(),
    ]
    for builder in builders:
        document = builder.to_document(tileset_props, farm_props_tileset)
        path = MAPS / f"{builder.map_id[0].upper()}{builder.map_id[1:]}.tmj"
        path.write_text(json.dumps(document, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print(f"Mapa gerado: {path.name} ({builder.width}x{builder.height}, {len(builder.objects)} objetos)")

    patch_farm(farm)
    FARM_PATH.write_text(json.dumps(farm, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"Fazenda atualizada: {FARM_PATH.name}")


if __name__ == "__main__":
    main()
