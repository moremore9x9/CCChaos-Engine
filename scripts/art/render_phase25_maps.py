#!/usr/bin/env python3
"""Renderiza prévias estáticas determinísticas da Fazenda e da casa da Fase 25.

As imagens são derivadas dos TMJ e dos PNGs versionados do próprio projeto.
Não há captura, recorte ou asset de Stardew Valley.
"""
from __future__ import annotations

import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
GAME = ROOT / "src" / "CCChaos.Game"
OUT = ROOT / "docs" / "art" / "25"


def render(name: str, scale: int) -> Path:
    map_path = GAME / "Data" / "Maps" / f"{name}.tmj"
    data = json.loads(map_path.read_text(encoding="utf-8"))
    width, height = data["width"], data["height"]
    tile = data["tilewidth"]
    canvas = Image.new("RGBA", (width * tile, height * tile), (0, 0, 0, 0))

    tiles: dict[int, Image.Image] = {}
    for tileset in data["tilesets"]:
        atlas = Image.open((map_path.parent / tileset["image"]).resolve()).convert("RGBA")
        columns = tileset["columns"]
        first = tileset["firstgid"]
        for index in range(tileset["tilecount"]):
            x = (index % columns) * tile
            y = (index // columns) * tile
            tiles[first + index] = atlas.crop((x, y, x + tile, y + tile))

    def draw(layer: dict[str, object]) -> None:
        for index, raw_gid in enumerate(layer["data"]):
            if not raw_gid:
                continue
            gid = int(raw_gid) & 0x1FFFFFFF
            image = tiles.get(gid)
            if image is None:
                raise ValueError(f"GID {gid} ausente em {name}.")
            x = (index % width) * tile
            y = (index // width) * tile
            canvas.alpha_composite(image, (x, y))

    background: list[dict[str, object]] = []
    world: list[dict[str, object]] = []
    depth: list[tuple[int, str, dict[str, object]]] = []
    foreground: list[dict[str, object]] = []
    for layer in data["layers"]:
        if layer["type"] != "tilelayer" or not layer.get("visible", True):
            continue
        properties = {item["name"]: item["value"] for item in layer.get("properties", [])}
        if properties.get("depthMode") == "feet":
            bottom = max((index // width for index, gid in enumerate(layer["data"]) if gid), default=-1)
            depth.append((bottom, layer["name"], layer))
        elif properties.get("renderLayer") == "background":
            background.append(layer)
        elif properties.get("renderLayer") == "foreground":
            foreground.append(layer)
        else:
            world.append(layer)

    for layer in background:
        draw(layer)
    for layer in world:
        draw(layer)
    for _, _, layer in sorted(depth, key=lambda item: (item[0], item[1])):
        draw(layer)

    prop_document = json.loads((GAME / "Data" / "props.json").read_text(encoding="utf-8"))
    prop_atlas = Image.open((GAME / "Content" / f"{prop_document['textureAsset']}.png").resolve()).convert("RGBA")
    for object_group in data["layers"]:
        if object_group["type"] != "objectgroup":
            continue
        for item in object_group["objects"]:
            if item.get("type") != "prop":
                continue
            properties = {entry["name"]: entry["value"] for entry in item.get("properties", [])}
            definition = prop_document["props"][properties["propId"]]
            source = (
                definition["sourceX"], definition["sourceY"],
                definition["sourceX"] + definition["width"],
                definition["sourceY"] + definition["height"],
            )
            visual = prop_atlas.crop(source)
            offset_x = definition.get("visualOffsetX", (definition["footprintWidth"] - definition["width"]) // 2)
            offset_y = definition.get("visualOffsetY", definition["footprintHeight"] - definition["height"])
            canvas.alpha_composite(visual, (round(item["x"] + offset_x), round(item["y"] + offset_y)))

    for layer in foreground:
        draw(layer)

    if scale != 1:
        canvas = canvas.resize((canvas.width * scale, canvas.height * scale), Image.Resampling.NEAREST)
    OUT.mkdir(parents=True, exist_ok=True)
    suffix = "" if scale == 1 else f"_{scale}x"
    path = OUT / f"{name.lower()}_map{suffix}.png"
    canvas.save(path)
    print(f"{path.relative_to(ROOT)}: {canvas.width}x{canvas.height}")
    return path


if __name__ == "__main__":
    render("Farm", 1)
    render("Farm", 2)
    render("Farmhouse", 1)
    render("Farmhouse", 2)
