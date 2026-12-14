#!/usr/bin/env python3
"""Ferramenta histórica de regeneração dos mapas da Fase 25.

A geração artística foi desativada: os atlas finais pertencem ao proprietário e
não podem ser redesenhados por script. Este arquivo preserva apenas a composição
técnica dos mapas Tiled, e exige ``--regenerate-world`` para sobrescrever mapas.
"""
from __future__ import annotations

import json
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "src" / "CCChaos.Game"
TEXTURES = PROJECT / "Content" / "Textures"
MAPS = PROJECT / "Data" / "Maps"
DATA = PROJECT / "Data"
SEED = 25025
RNG = random.Random(SEED)

# Paleta autoral, quente e rural.
GRASS = [(83, 133, 71), (91, 143, 76), (76, 124, 66), (98, 150, 81), (70, 116, 61), (105, 156, 86)]
DIRT = [(142, 101, 67), (151, 109, 72), (132, 93, 62), (160, 117, 78), (123, 86, 57), (169, 126, 85)]
PATH = [(174, 137, 92), (181, 143, 97), (165, 128, 86), (189, 151, 104)]
WATER = [(53, 104, 138), (61, 117, 151), (47, 94, 127), (69, 128, 159), (55, 108, 143)]
SHORE = [(196, 172, 119), (204, 181, 128), (186, 160, 109)]
STONE = [(113, 116, 112), (124, 127, 121), (102, 105, 102), (137, 139, 130)]
WOOD = [(129, 83, 52), (143, 94, 58), (111, 70, 45), (156, 105, 66)]
LEAF = [(47, 91, 54), (56, 107, 61), (38, 76, 46), (68, 121, 70), (31, 67, 42)]
INK = (42, 31, 25)
PAPER = (235, 214, 168)


def px(draw: ImageDraw.ImageDraw, box, color):
    draw.rectangle(box, fill=color)


def scatter(draw, x, y, rng, palette, count=6, area=12):
    for _ in range(count):
        dx = rng.randrange(area)
        dy = rng.randrange(area)
        c = palette[rng.randrange(len(palette))]
        draw.point((x + dx, y + dy), fill=c)


def make_farm_terrain() -> None:
    # Atlas 8×8. Cada tile é desenhado na posição exata usada pelos IDs locais.
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    rng = random.Random(SEED + 1)

    def tile(index: int, base, palette, texture: str):
        x = (index % 8) * 16
        y = (index // 8) * 16
        d = ImageDraw.Draw(img)
        d.rectangle((x, y, x + 15, y + 15), fill=base)
        if texture == "grass":
            scatter(d, x, y, rng, palette, 9)
            if index % 2 == 0:
                d.line((x + 3, y + 12, x + 5, y + 8, x + 7, y + 11), fill=palette[4])
            if index == 3:
                d.point((x + 10, y + 4), fill=(213, 191, 95))
        elif texture == "dirt":
            scatter(d, x, y, rng, palette, 11)
            for k in range(3):
                d.line((x + 3 + k * 4, y + 3, x + 4 + k * 4, y + 13), fill=palette[2])
        elif texture == "path":
            scatter(d, x, y, rng, palette, 8)
            d.point((x + 4, y + 5), fill=(118, 89, 60))
            d.point((x + 11, y + 11), fill=(118, 89, 60))
        elif texture == "water":
            for yy in (4, 10):
                d.line((x + 2, y + yy, x + 8, y + yy), fill=WATER[3])
                d.point((x + 11, y + yy), fill=WATER[1])
            if index % 3 == 1:
                d.line((x + 4, y + 13, x + 7, y + 13), fill=(111, 159, 166))
        elif texture == "shore":
            scatter(d, x, y, rng, palette, 7)
            d.line((x + 1, y + 3, x + 14, y + 3), fill=(177, 151, 102))
            d.point((x + 5, y + 10), fill=(132, 112, 81))
        elif texture == "stone":
            d.polygon([(x + 2, y + 12), (x + 5, y + 4), (x + 8, y + 9),
                       (x + 12, y + 2), (x + 14, y + 13)], fill=palette[1])
            d.line((x + 4, y + 9, x + 8, y + 6), fill=palette[3])
        elif texture == "decor":
            if index % 4 == 0:
                d.line((x + 7, y + 13, x + 7, y + 8), fill=LEAF[0])
                d.point((x + 6, y + 7), fill=(240, 215, 120))
                d.point((x + 8, y + 7), fill=(240, 215, 120))
            elif index % 4 == 1:
                d.line((x + 4, y + 13, x + 5, y + 10), fill=LEAF[1])
                d.line((x + 8, y + 13, x + 8, y + 9), fill=LEAF[2])
                d.point((x + 11, y + 7), fill=(214, 168, 110))
            elif index % 4 == 2:
                d.ellipse((x + 4, y + 5, x + 7, y + 8), fill=(238, 196, 118))
                d.point((x + 6, y + 9), fill=LEAF[2])
            else:
                d.line((x + 3, y + 12, x + 8, y + 12), fill=(120, 91, 64))
                d.point((x + 10, y + 9), fill=(205, 178, 126))

    for i in range(6):
        tile(i, GRASS[0], GRASS, "grass")
    for i in range(6, 12):
        tile(i, DIRT[0], DIRT, "dirt")
    for i in range(12, 16):
        tile(i, PATH[0], PATH, "path")
    for i in range(16, 24):
        tile(i, WATER[i % 3], WATER, "water")
    for i in range(24, 32):
        tile(i, SHORE[0], SHORE, "shore")
    for i in range(32, 40):
        tile(i, STONE[0], STONE, "stone")
    for i in range(40, 64):
        tile(i, (0, 0, 0, 0), GRASS, "decor")
    img.save(TEXTURES / "FarmTerrain.png")


def draw_tree(size, rng, tone=0):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    w, h = size
    trunk_w = max(6, w // 6)
    cx = w // 2
    # Copa em três massas com contorno escuro.
    masses = [(-w * .26, -h * .18, w * .28, h * .22), (w * .02, -h * .25, w * .30, h * .26),
              (0, -h * .06, w * .38, h * .28), (-w * .06, -h * .38, w * .25, h * .22)]
    for ox, oy, rw, rh in masses:
        box = (cx + ox - rw / 2, h * .55 + oy - rh / 2, cx + ox + rw / 2, h * .55 + oy + rh / 2)
        d.ellipse(box, fill=LEAF[tone])
        if box[2] - box[0] > 7 and box[3] - box[1] > 7:
            inner = (box[0] + 2, box[1] + 2, box[2] - 2, box[3] - 2)
            d.ellipse(inner, fill=LEAF[1 + tone])
    for _ in range(24):
        x = rng.randrange(cx - w // 3, cx + w // 3)
        y = rng.randrange(2, int(h * .58))
        if 0 <= x < w and 0 <= y < h:
            d.point((x, y), fill=LEAF[3])
    d.rectangle((cx - trunk_w // 2, int(h * .46), cx + trunk_w // 2, h - 2), fill=WOOD[0])
    d.line((cx - trunk_w // 2 + 1, int(h * .47), cx - trunk_w // 2 + 1, h - 2), fill=WOOD[2])
    d.line((cx + trunk_w // 2, int(h * .47), cx + trunk_w // 2, h - 2), fill=WOOD[3])
    d.ellipse((cx - w * .30, h - 5, cx + w * .30, h), fill=GRASS[4])
    return img


def draw_rock(size, rng, dark=False):
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    w, h = size
    base = STONE[2] if dark else STONE[0]
    d.ellipse((1, h * .28, w - 2, h - 1), fill=(70, 72, 69))
    d.ellipse((2, h * .22, w - 3, h - 3), fill=base)
    d.ellipse((w * .16, h * .18, w * .58, h * .48), fill=STONE[1])
    d.ellipse((w * .50, h * .30, w * .84, h * .54), fill=STONE[3])
    d.line((w * .25, h * .66, w * .48, h * .60), fill=STONE[2])
    return img


def make_farm_props() -> None:
    # 16 colunas × 8 linhas = 128 tiles; árvores usam blocos 3×4.
    img = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    rng = random.Random(SEED + 2)
    for variant, (col, tone) in enumerate(((0, 0), (3, 1), (6, 2))):
        tree = draw_tree((48, 64), rng, tone)
        img.alpha_composite(tree, (col * 16, 0))
    rock_a = draw_rock((32, 32), rng)
    rock_b = draw_rock((32, 32), rng, dark=True)
    img.alpha_composite(rock_a, (9 * 16, 0))
    img.alpha_composite(rock_b, (11 * 16, 0))
    # Arbustos 2×2 e tufos de detalhe.
    d = ImageDraw.Draw(img)
    for col, tone in ((13, 1), (15, 2)):
        x, y = col * 16, 0
        d.ellipse((x + 1, y + 10, x + 30, y + 30), fill=(38, 72, 45))
        d.ellipse((x + 2, y + 8, x + 28, y + 27), fill=LEAF[tone])
        d.ellipse((x + 7, y + 5, x + 25, y + 19), fill=LEAF[3])
        d.point((x + 10, y + 10), fill=(220, 170, 160))
        d.point((x + 21, y + 13), fill=(220, 170, 160))
    # Linha 4: canteiros, flores, madeira, placa.
    for i, color in enumerate(((222, 176, 108), (230, 195, 137), (194, 146, 92))):
        x = 16 * i
        d.rectangle((x + 1, 64 + 7, x + 14, 64 + 14), fill=WOOD[0])
        d.line((x + 2, 64 + 8, x + 13, 64 + 8), fill=color)
    for i in range(3, 7):
        x = 16 * i
        d.line((x + 8, 64 + 5, x + 8, 64 + 14), fill=LEAF[0])
        d.ellipse((x + 5, 64 + 5, x + 7, 64 + 7), fill=(238, 196, 118))
        d.ellipse((x + 9, 64 + 8, x + 11, 64 + 10), fill=(228, 158, 132))
    for i in range(7, 12):
        x = 16 * i
        for k in range(3):
            d.line((x + 3, 64 + 14 - k * 2, x + 11, 64 + 14 - k * 2), fill=WOOD[1])
        d.point((x + 8, 64 + 8), fill=WOOD[2])
    # Placa 16×16.
    d.rectangle((32, 80, 47, 95), fill=WOOD[0])
    d.rectangle((34, 82, 46, 91), fill=WOOD[1])
    d.line((39, 92, 39, 95), fill=WOOD[2])
    # Marcador sólido invisível local 127 (GID 192).
    img.save(TEXTURES / "FarmProps.png")
    for season, tint in ((1, (198, 210, 174)), (2, (230, 205, 148)), (3, (204, 216, 238))):
        out = img.copy()
        overlay = Image.new("RGBA", out.size, tint + (0,))
        alpha = out.getchannel("A")
        overlay.putalpha(alpha)
        out = Image.alpha_composite(overlay, out)
        out.save(TEXTURES / f"FarmPropsSeason{season}.png")


def make_farmhouse_terrain() -> None:
    img = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    rng = random.Random(SEED + 3)

    def tile(index: int, fill, kind: str):
        x = (index % 8) * 16
        y = (index // 8) * 16
        d = ImageDraw.Draw(img)
        d.rectangle((x, y, x + 15, y + 15), fill=fill)
        if kind == "floor":
            for k in range(2):
                d.line((x, y + 3 + k * 8, x + 15, y + 3 + k * 8), fill=(151, 103, 62))
            d.line((x + 2 + (index % 4) * 4, y, x + 2 + (index % 4) * 4, y + 15), fill=(160, 111, 68))
            d.point((x + 5, y + 6), fill=(188, 139, 86))
        elif kind == "rug":
            d.rectangle((x + 1, y + 1, x + 14, y + 14), fill=(137, 83, 97))
            d.line((x + 3, y + 5, x + 12, y + 5), fill=(190, 143, 89))
            d.line((x + 3, y + 10, x + 12, y + 10), fill=(190, 143, 89))
            d.point((x + 8, y + 7), fill=(225, 190, 120))
        elif kind == "stone":
            d.rectangle((x, y, x + 15, y + 15), fill=STONE[2])
            d.line((x, y, x + 15, y), fill=STONE[1])
            d.point((x + 4, y + 6), fill=STONE[3])
            d.point((x + 11, y + 11), fill=STONE[3])
        elif kind == "wall":
            d.rectangle((x, y, x + 15, y + 15), fill=(139, 91, 61))
            d.line((x, y + 4, x + 15, y + 4), fill=(112, 69, 48))
            d.line((x, y + 12, x + 15, y + 12), fill=(112, 69, 48))
            if index % 2 == 0:
                d.line((x + 4, y + 4, x + 4, y + 12), fill=(120, 77, 53))
        elif kind == "window":
            d.rectangle((x, y, x + 15, y + 15), fill=(91, 73, 63))
            d.rectangle((x + 2, y + 2, x + 13, y + 13), fill=(126, 159, 164))
            d.line((x + 8, y + 2, x + 8, y + 13), fill=(169, 196, 188))
            d.line((x + 2, y + 8, x + 13, y + 8), fill=(169, 196, 188))
            d.point((x + 4, y + 5), fill=(221, 233, 214))

    for i in range(6):
        tile(i, (177, 126, 76), "floor")
    for i in range(6, 10):
        tile(i, (107, 76, 92), "rug")
    for i in range(10, 14):
        tile(i, STONE[2], "stone")
    for i in range(14, 22):
        tile(i, (139, 91, 61), "wall")
    for i in range(22, 30):
        tile(i, (91, 73, 63), "window")
    for i in range(30, 63):
        tile(i, (177, 126, 76), "floor")
    # Local 63 é um marcador invisível de colisão.
    img.save(TEXTURES / "FarmhouseTerrain.png")


def make_props() -> None:
    # Atlas único de props: mantém árvore/cama/placa antigos e acrescenta casa, baú e mobília.
    img = Image.new("RGBA", (256, 160), (0, 0, 0, 0))
    rng = random.Random(SEED + 4)
    tree = draw_tree((16, 48), rng, 1)
    img.alpha_composite(tree, (0, 0))
    d = ImageDraw.Draw(img)
    # Cama 48×16.
    d.rectangle((16, 0, 63, 15), fill=WOOD[0])
    d.rectangle((19, 2, 60, 13), fill=(229, 220, 197))
    d.rectangle((44, 3, 59, 12), fill=(155, 75, 66))
    d.rectangle((22, 3, 38, 12), fill=(207, 188, 153))
    d.rectangle((16, 12, 63, 15), fill=WOOD[2])
    # Placa 16×16.
    d.rectangle((32, 16, 47, 31), fill=WOOD[0])
    d.rectangle((34, 18, 46, 27), fill=(208, 179, 126))
    d.line((39, 28, 39, 31), fill=WOOD[2])
    # Baú 16×16.
    d.rectangle((48, 16, 63, 31), fill=WOOD[0])
    d.rectangle((50, 18, 61, 29), fill=(174, 118, 67))
    d.rectangle((48, 20, 63, 22), fill=(213, 170, 91))
    d.rectangle((54, 22, 57, 25), fill=(245, 219, 137))
    # Casa 96×112.
    hx, hy = 64, 0
    d.rectangle((hx + 8, hy + 24, hx + 87, hy + 107), fill=(188, 143, 91))
    d.rectangle((hx + 8, hy + 24, hx + 87, hy + 31), fill=(116, 70, 47))
    for i in range(4):
        d.rectangle((hx + 10 + i * 20, hy + 34, hx + 24 + i * 20, hy + 45), fill=(112, 79, 55))
        d.rectangle((hx + 12 + i * 20, hy + 36, hx + 22 + i * 20, hy + 43), fill=(208, 174, 112))
    d.polygon([(hx, hy + 30), (hx + 48, hy), (hx + 95, hy + 30)], fill=(121, 70, 50))
    d.polygon([(hx + 6, hy + 30), (hx + 48, hy + 5), (hx + 89, hy + 30)], fill=(158, 91, 62))
    for i in range(8):
        d.line((hx + 9 + i * 10, hy + 28, hx + 15 + i * 10, hy + 10), fill=(189, 119, 76))
    d.rectangle((hx + 30, hy + 62, hx + 44, hy + 78), fill=(86, 57, 43))
    d.rectangle((hx + 33, hy + 65, hx + 41, hy + 72), fill=(178, 211, 210))
    d.rectangle((hx + 55, hy + 62, hx + 69, hy + 78), fill=(86, 57, 43))
    d.rectangle((hx + 58, hy + 65, hx + 66, hy + 72), fill=(178, 211, 210))
    d.rectangle((hx + 44, hy + 82, hx + 56, hy + 107), fill=(91, 59, 44))
    d.rectangle((hx + 47, hy + 85, hx + 53, hy + 103), fill=(131, 85, 56))
    d.point((hx + 52, hy + 95), fill=(235, 196, 102))
    d.rectangle((hx + 4, hy + 104, hx + 91, hy + 110), fill=STONE[2])
    # Mesa 32×16.
    d.rectangle((0, 64, 31, 79), fill=WOOD[0])
    d.rectangle((2, 65, 29, 70), fill=(190, 143, 88))
    d.line((4, 72, 27, 72), fill=WOOD[2])
    d.line((5, 74, 5, 79), fill=WOOD[2])
    d.line((26, 74, 26, 79), fill=WOOD[2])
    # Cadeira 16×16.
    d.rectangle((32, 64, 47, 79), fill=WOOD[0])
    d.rectangle((34, 65, 45, 69), fill=(194, 146, 91))
    d.line((36, 70, 43, 70), fill=WOOD[2])
    d.line((35, 72, 35, 79), fill=WOOD[2])
    d.line((44, 72, 44, 79), fill=WOOD[2])
    # Vaso 16×32.
    d.rectangle((48, 48, 63, 79), fill=(169, 93, 62))
    d.rectangle((50, 49, 61, 55), fill=(109, 68, 49))
    d.ellipse((50, 42, 62, 56), fill=LEAF[0])
    d.line((55, 45, 55, 54), fill=LEAF[2])
    # Rack/armário externo 32×16.
    d.rectangle((0, 112, 31, 127), fill=WOOD[0])
    d.rectangle((2, 114, 29, 125), fill=(158, 105, 63))
    d.line((7, 115, 7, 125), fill=WOOD[2])
    d.line((16, 114, 16, 126), fill=WOOD[2])
    d.line((25, 115, 25, 125), fill=WOOD[2])
    d.rectangle((8, 118, 14, 124), fill=(190, 192, 197))
    img.save(TEXTURES / "Props.png")


def tile_props(terrain: str, farmable: bool, diggable: bool, solid: bool = False):
    props = [{"name": "terrain", "type": "string", "value": terrain}]
    if solid:
        props.append({"name": "solid", "type": "bool", "value": True})
    props.append({"name": "farmable", "type": "bool", "value": farmable})
    props.append({"name": "diggable", "type": "bool", "value": diggable})
    return props


def farm_terrain_tileset():
    tiles = []
    groups = [
        (0, 6, "grass", True, True, False),
        (6, 6, "dirt", True, True, False),
        (12, 4, "dirtPath", False, True, False),
        (16, 8, "water", False, False, True),
        (24, 8, "shore", False, False, False),
        (32, 8, "stone", False, False, True),
        (40, 24, "decoration", False, False, False),
    ]
    for start, count, name, farmable, diggable, solid in groups:
        for i in range(count):
            tiles.append({"id": start + i, "properties": tile_props(name, farmable, diggable, solid)})
    return {
        "firstgid": 1, "name": "FarmTerrain", "tilewidth": 16, "tileheight": 16,
        "tilecount": 64, "columns": 8, "image": "../../Content/Textures/FarmTerrain.png",
        "imagewidth": 128, "imageheight": 128, "margin": 0, "spacing": 0,
        "properties": [{"name": "contentAsset", "type": "string", "value": "Textures/FarmTerrain"}],
        "tiles": tiles,
    }


def farm_props_tileset():
    return {
        "firstgid": 65, "name": "FarmProps", "tilewidth": 16, "tileheight": 16,
        "tilecount": 128, "columns": 16, "image": "../../Content/Textures/FarmProps.png",
        "imagewidth": 256, "imageheight": 128, "margin": 0, "spacing": 0,
        "properties": [{"name": "contentAsset", "type": "string", "value": "Textures/FarmProps"}],
        "tiles": [{"id": 127, "properties": [{"name": "solid", "type": "bool", "value": True}]}],
    }


def farmhouse_tileset():
    tiles = []
    for i in range(64):
        if i < 6:
            tiles.append({"id": i, "properties": tile_props("woodFloor", False, False)})
        elif i < 10:
            tiles.append({"id": i, "properties": tile_props("rug", False, False)})
        elif i < 14:
            tiles.append({"id": i, "properties": tile_props("stone", False, False)})
        elif i < 22:
            tiles.append({"id": i, "properties": tile_props("woodWall", False, False, True)})
        elif i < 30:
            tiles.append({"id": i, "properties": tile_props("windowWall", False, False, True)})
        elif i == 63:
            tiles.append({"id": i, "properties": tile_props("marker", False, False, True)})
        else:
            tiles.append({"id": i, "properties": tile_props("woodFloor", False, False)})
    return {
        "firstgid": 1, "name": "FarmhouseTerrain", "tilewidth": 16, "tileheight": 16,
        "tilecount": 64, "columns": 8, "image": "../../Content/Textures/FarmhouseTerrain.png",
        "imagewidth": 128, "imageheight": 128, "margin": 0, "spacing": 0,
        "properties": [{"name": "contentAsset", "type": "string", "value": "Textures/FarmhouseTerrain"}],
        "tiles": tiles,
    }


def tile_layer(name: int, width: int, height: int, data, render="world", depth=False):
    props = [{"name": "renderLayer", "type": "string", "value": render}]
    if depth:
        props.append({"name": "depthMode", "type": "string", "value": "feet"})
    return {"id": name, "name": f"Layer{name}", "type": "tilelayer", "width": width, "height": height,
            "x": 0, "y": 0, "opacity": 1, "visible": True, "properties": props, "data": data}


def obj(oid, name, typ, x, y, width=0, height=0, point=False, props=None):
    o = {"id": oid, "name": name, "type": typ, "x": x, "y": y, "width": width, "height": height,
         "visible": True, "rotation": 0, "opacity": 1}
    if point:
        o["point"] = True
    if props:
        o["properties"] = props
    return o


def prop(name, value, typ="string"):
    return {"name": name, "type": typ, "value": value}


def make_farm_map():
    W, H = 100, 75
    ground = [1] * (W * H)
    details = [0] * (W * H)
    obstacles = [0] * (W * H)
    # Lagos irregulares (coordenadas de tile).
    def blob(cx, cy, rx, ry, phase):
        cells = set()
        for ty in range(H):
            for tx in range(W):
                wobble = 1.0 + .10 * math.sin(tx * .43 + phase) + .07 * math.cos(ty * .61 - phase)
                if ((tx - cx) / (rx * wobble)) ** 2 + ((ty - cy) / (ry * wobble)) ** 2 <= 1:
                    cells.add((tx, ty))
        return cells
    lake = blob(17, 60, 20, 11, .8)
    pond = blob(84, 49, 7, 5, 1.7)
    sand = set()
    for (x, y) in lake | pond:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if (x + dx, y + dy) not in lake and (x + dx, y + dy) not in pond and 0 <= x + dx < W and 0 <= y + dy < H:
                    sand.add((x + dx, y + dy))
    # Malha de caminhos intencional: contorna o campo em vez de atravessá-lo.
    paths = set()
    def road(points, half=1):
        for i in range(len(points) - 1):
            x0, y0 = points[i]; x1, y1 = points[i + 1]
            steps = max(abs(x1 - x0), abs(y1 - y0)) * 2
            for s in range(steps + 1):
                t = s / max(1, steps)
                x = round(x0 + (x1 - x0) * t); y = round(y0 + (y1 - y0) * t)
                for dx in range(-half, half + 1):
                    for dy in range(-half, half + 1):
                        if abs(dx) + abs(dy) <= half + 1:
                            paths.add((x + dx, y + dy))
    # Acesso norte e ligação com a porta da casa; o campo começa em y=20.
    road([(6, 18), (83, 18)], half=0)
    road([(6, 19), (83, 19)], half=0)
    road([(82, 12), (82, 18)], half=1)
    # Borda leste do campo, ramal da clareira e acesso sul.
    road([(60, 20), (60, 58)], half=0)
    road([(61, 20), (61, 58)], half=0)
    road([(62, 28), (64, 28)], half=0)
    road([(62, 29), (64, 29)], half=0)
    road([(40, 57), (80, 57)], half=0)
    road([(40, 58), (80, 58)], half=0)
    # Trilha da margem norte do lago e conector até o acesso sul.
    road([(9, 47), (39, 47)], half=0)
    road([(38, 47), (38, 57)], half=0)
    road([(39, 47), (39, 57)], half=0)
    # Campo principal contínuo, clareira leste e extensão sul.
    regions = [
        ("farm.main", 9, 20, 35, 27),
        ("farm.centralClearing", 44, 20, 16, 27),
        ("farm.eastClearing", 65, 24, 12, 9),
        ("farm.southClearing", 40, 47, 18, 10),
    ]
    farm_cells = set()
    for _, x, y, w, h in regions:
        for ty in range(y, y + h):
            for tx in range(x, x + w):
                farm_cells.add((tx, ty))
    # Define terreno.
    for ty in range(H):
        for tx in range(W):
            i = ty * W + tx
            if (tx, ty) in lake or (tx, ty) in pond:
                ground[i] = 17 + ((tx * 3 + ty * 5) % 4)
            elif (tx, ty) in sand:
                ground[i] = 25 + ((tx + ty) % 3)
            elif (tx, ty) in paths:
                ground[i] = 13 + ((tx * 2 + ty) % 4)
            elif (tx, ty) in farm_cells:
                # O campo é terreno cultivável verde; terra marrom fica reservada
                # a caminhos intencionais e não a manchas aleatórias.
                ground[i] = 1 + (tx * 7 + ty * 11) % 6
            else:
                ground[i] = 1 + (tx * 7 + ty * 11) % 6
            if 0 <= tx < 3 or 0 <= ty < 2:
                if (tx, ty) not in paths:
                    ground[i] = 33 + ((tx + ty) % 2)
    # As duas árvores e a pedra de compatibilidade ficam em solo transitável,
    # mesmo quando o canto do mapa é revestido de pedra decorativa.
    for bx, by, bw, bh in ((1, 12, 3, 4), (2, 22, 3, 4), (4, 26, 2, 2)):
        for ty in range(by, by + bh):
            for tx in range(bx, bx + bw):
                ground[ty * W + tx] = 1 + (tx * 7 + ty * 11) % 6
                obstacles[ty * W + tx] = 0
                details[ty * W + tx] = 0
    # Detalhes e pedras estáticas no perímetro.
    rng = random.Random(SEED + 5)
    for ty in range(2, H - 2):
        for tx in range(3, W - 3):
            i = ty * W + tx
            if (tx, ty) in paths or (tx, ty) in farm_cells or (tx, ty) in lake or (tx, ty) in pond or (tx, ty) in sand:
                continue
            roll = rng.random()
            if roll < .055:
                details[i] = 1 + 40 + rng.randrange(20)  # tufos/flowers (FarmTerrain local 40+)
            elif roll < .071:
                details[i] = 0
    # Expande detalhes 2x2 de arbustos com tiles coerentes.
    for ty in range(1, H - 1):
        for tx in range(1, W - 1):
            if details[ty * W + tx] == 65 + 13 * 16:
                for dy in range(-1, 1):
                    for dx in range(-1, 1):
                        ix = (tx + 1 + dx) + (ty + 1 + dy) * W
                        details[ix] = 65 + (13 + (dx + 1)) + (dy + 1) * 16 * 0
    # Remove detalhes acidentais sobre propriedades.
    # Casa no nordeste. Footprint sólido 6×6, visual maior no atlas Props.
    house_x, house_y, house_w, house_h = 80, 6, 6, 6
    for ty in range(house_y, house_y + house_h):
        for tx in range(house_x, house_x + house_w):
            ground[ty * W + tx] = 13 + (tx + ty) % 4
            obstacles[ty * W + tx] = 65 + 127
            details[ty * W + tx] = 0
            farm_cells.discard((tx, ty))
    # Reserva de clareira de combate (sem inimigos no fluxo normal).
    combat = [(x, y) for y in range(59, 69) for x in range(76, 90)]
    for (tx, ty) in combat:
        if (tx, ty) in lake or (tx, ty) in pond or (tx, ty) in sand:
            continue
        ground[ty * W + tx] = 1 + (tx + ty) % 3
        details[ty * W + tx] = 0
        obstacles[ty * W + tx] = 0
        farm_cells.discard((tx, ty))
    # Evita recursos em caminhos, água, casa, NPC, clareiras e margem.
    blocked = set(lake) | set(pond) | set(sand) | set(paths) | set(farm_cells) | set(combat)
    for ty in range(H):
        for tx in range(W):
            if 0 <= tx < 2 or 0 <= ty < 2 or tx >= W - 2 or ty >= H - 2:
                blocked.add((tx, ty))

    npc_tile = (12, 18)
    house_door = (82, 12)
    sword_tile = (74, 17)
    sign_tile = (63, 31)
    for tx, ty in [npc_tile, house_door, sword_tile, (82, 18), sign_tile, (81, 64)]:
        for dx in range(-2, 3):
            for dy in range(-2, 3):
                blocked.add((tx + dx, ty + dy))
    # Props externos e a casa precisam de folga visual para que copas e rochas
    # não sejam geradas sobre telhado, rack, placa ou cercas.
    for prop_x, prop_y, prop_w, prop_h in (
        (80, 6, 6, 6), (74, 17, 2, 1), (sign_tile[0], sign_tile[1], 1, 1),
        (96, 22, 1, 1), (97, 22, 1, 1),
    ):
        for ty in range(prop_y - 1, prop_y + prop_h + 1):
            for tx in range(prop_x - 1, prop_x + prop_w + 1):
                blocked.add((tx, ty))

    # Árvores 3×4, toco no centro da base. Duas instâncias históricas
    # mantêm IDs e células estáveis para os contratos de compatibilidade;
    # as demais são geradas organicamente.
    fixed_trees = [
        ("farm.tree.west_a", 1, 12, 0, 15),
        ("farm.tree.west_b", 2, 22, 1, 25),
    ]
    for _, tx, ty, _, _ in fixed_trees:
        for dx in range(-1, 4):
            for dy in range(-1, 5):
                blocked.add((tx + dx, ty + dy))
    # Árvores apenas em faixas de margem deliberadas: norte, nordeste, leste,
    # oeste, sul e sudeste. O miolo permanece aberto para o campo contínuo.
    tree_zones = [
        (4, 2, 70, 11),
        (68, 2, 80, 17),
        (86, 2, 96, 18),
        (79, 20, 95, 43),
        (3, 28, 8, 48),
        (38, 59, 75, 72),
        (90, 56, 96, 72),
    ]
    tree_spots = []
    attempts = 0
    while len(tree_spots) < 50 and attempts < 30000:
        attempts += 1
        zx0, zy0, zx1, zy1 = tree_zones[rng.randrange(len(tree_zones))]
        tx = rng.randrange(zx0, zx1 - 2)
        ty = rng.randrange(zy0, zy1 - 3)
        if any((tx + dx, ty + dy) in blocked for dx in range(3) for dy in range(4)):
            continue
        if any(abs(tx - x) < 4 and abs(ty - y) < 5 for x, y, _, _ in tree_spots):
            continue
        tree_spots.append((tx, ty, rng.randrange(3), ty + 3))
        for dx in range(3):
            for dy in range(4):
                blocked.add((tx + dx, ty + dy))
        # Um pouco de espaço ao redor para copas/rotas.
        for dx in range(-1, 4):
            for dy in range(-1, 5):
                blocked.add((tx + dx, ty + dy))
    fixed_rocks = [("farm.rock.west", 4, 26)]
    for _, tx, ty in fixed_rocks:
        for dx in range(-1, 3):
            for dy in range(-1, 3):
                blocked.add((tx + dx, ty + dy))
    # Rochas seguem as mesmas margens, com um grupo extra na borda da clareira leste.
    rock_zones = [
        (4, 2, 70, 17),
        (68, 2, 96, 17),
        (79, 18, 95, 43),
        (3, 28, 8, 48),
        (38, 59, 75, 72),
        (90, 56, 96, 72),
        (62, 30, 79, 43),
    ]
    rock_spots = []
    attempts = 0
    while len(rock_spots) < 29 and attempts < 30000:
        attempts += 1
        zx0, zy0, zx1, zy1 = rock_zones[rng.randrange(len(rock_zones))]
        tx = rng.randrange(zx0, zx1 - 1)
        ty = rng.randrange(zy0, zy1 - 1)
        if any((tx + dx, ty + dy) in blocked for dx in range(2) for dy in range(2)):
            continue
        if any(abs(tx - x) < 3 and abs(ty - y) < 3 for x, y, _ in rock_spots):
            continue
        rock_spots.append((tx, ty, rng.randrange(2)))
        for dx in range(2):
            for dy in range(2):
                blocked.add((tx + dx, ty + dy))
    # Preenche detalhes decorativos restantes.
    for ty in range(2, H - 2):
        for tx in range(2, W - 2):
            i = ty * W + tx
            if details[i] == 0 and (tx, ty) not in blocked and (tx, ty) not in paths:
                if rng.random() < .025:
                    details[i] = 1 + 40 + rng.randrange(16)

    layers = []
    layers.append({
        "id": 1, "name": "Ground", "type": "tilelayer", "width": W, "height": H,
        "x": 0, "y": 0, "opacity": 1, "visible": True,
        "properties": [prop("renderLayer", "background"), prop("layerRole", "terrain")],
        "data": ground,
    })
    layers.append({
        "id": 2, "name": "Details", "type": "tilelayer", "width": W, "height": H,
        "x": 0, "y": 0, "opacity": 1, "visible": True,
        "properties": [prop("renderLayer", "world")],
        "data": details,
    })
    layer_id = 3
    resource_instances = []
    for index, (tx, ty, variant, trunk_y) in enumerate(tree_spots, start=1):
        data = [0] * (W * H)
        base_col = variant * 3
        for row in range(4):
            for col in range(3):
                local = (row * 16) + base_col + col
                data[(ty + row) * W + tx + col] = 65 + local
        name = f"FarmTree{index:02d}"
        layers.append({
            "id": layer_id, "name": name, "type": "tilelayer", "width": W, "height": H,
            "x": 0, "y": 0, "opacity": 1, "visible": True,
            "properties": [prop("renderLayer", "world"), prop("depthMode", "feet")],
            "data": data,
        })
        layer_id += 1
        resource_instances.append({
            "id": f"farm.tree.{index:02d}", "areaId": "farm", "typeId": "tree",
            "visual": {"layerId": name, "tileX": tx, "tileY": ty, "width": 3, "height": 4, "stumpRows": 1},
            "blockingCells": [{"x": tx + 1, "y": ty + 3}],
        })
    for fixed_id, tx, ty, variant, trunk_y in fixed_trees:
        data = [0] * (W * H)
        base_col = variant * 3
        for row in range(4):
            for col in range(3):
                local = (row * 16) + base_col + col
                data[(ty + row) * W + tx + col] = 65 + local
        name = fixed_id.rsplit(".", 1)[-1].title().replace("_", "")
        layer_name = f"FarmTree{name}"
        layers.append({
            "id": layer_id, "name": layer_name, "type": "tilelayer", "width": W, "height": H,
            "x": 0, "y": 0, "opacity": 1, "visible": True,
            "properties": [prop("renderLayer", "world"), prop("depthMode", "feet")],
            "data": data,
        })
        layer_id += 1
        resource_instances.append({
            "id": fixed_id, "areaId": "farm", "typeId": "tree",
            "visual": {"layerId": layer_name, "tileX": tx, "tileY": ty, "width": 3, "height": 4, "stumpRows": 1},
            "blockingCells": [{"x": tx + 1, "y": trunk_y}],
        })
    for index, (tx, ty, variant) in enumerate(rock_spots, start=1):
        data = [0] * (W * H)
        base_col = 9 + variant * 2
        for row in range(2):
            for col in range(2):
                local = (row * 16) + base_col + col
                data[(ty + row) * W + tx + col] = 65 + local
        name = f"FarmRock{index:02d}"
        layers.append({
            "id": layer_id, "name": name, "type": "tilelayer", "width": W, "height": H,
            "x": 0, "y": 0, "opacity": 1, "visible": True,
            "properties": [prop("renderLayer", "world"), prop("depthMode", "feet")],
            "data": data,
        })
        layer_id += 1
        resource_instances.append({
            "id": f"farm.rock.{index:02d}", "areaId": "farm", "typeId": "rock",
            "visual": {"layerId": name, "tileX": tx, "tileY": ty, "width": 2, "height": 2, "stumpRows": 0},
            "blockingCells": [{"x": tx, "y": ty + 1}],
        })
    for fixed_id, tx, ty in fixed_rocks:
        data = [0] * (W * H)
        base_col = 9
        for row in range(2):
            for col in range(2):
                local = (row * 16) + base_col + col
                data[(ty + row) * W + tx + col] = 65 + local
        layer_name = "FarmRockWest"
        layers.append({
            "id": layer_id, "name": layer_name, "type": "tilelayer", "width": W, "height": H,
            "x": 0, "y": 0, "opacity": 1, "visible": True,
            "properties": [prop("renderLayer", "world"), prop("depthMode", "feet")],
            "data": data,
        })
        layer_id += 1
        resource_instances.append({
            "id": fixed_id, "areaId": "farm", "typeId": "rock",
            "visual": {"layerId": layer_name, "tileX": tx, "tileY": ty, "width": 2, "height": 2, "stumpRows": 0},
            "blockingCells": [{"x": tx, "y": ty + 1}],
        })
    layers.append({
        "id": layer_id, "name": "Obstacles", "type": "tilelayer", "width": W, "height": H,
        "x": 0, "y": 0, "opacity": 1, "visible": True,
        "properties": [prop("renderLayer", "world")], "data": obstacles,
    })
    layer_id += 1
    locations = []
    oid = 1
    location_objects = []
    location_objects.append(obj(oid, "start", "spawn", 78 * 16, 18 * 16, point=True)); oid += 1
    location_objects.append(obj(oid, "houseDoor", "spawn", 82 * 16, 15 * 16, point=True)); oid += 1
    location_objects.append(obj(oid, "training", "spawn", 80 * 16, 61 * 16, point=True)); oid += 1
    location_objects.append(obj(oid, "npcCorner", "spawn", 14 * 16, 17 * 16, point=True)); oid += 1
    location_objects.append(obj(oid, "toFarmhouse", "transition", 82 * 16, 12 * 16, 32, 32,
        props=[prop("targetMap", "farmhouse"), prop("targetSpawn", "start")])); oid += 1
    location_objects.append(obj(oid, "npc", "npc", 12 * 16, 18 * 16, point=True,
        props=[prop("entityId", "farm.neighbor"), prop("patrolDistance", 32, "float"),
               prop("patrolSpeed", 12, "float"), prop("dialogueId", "farm.neighbor"),
               prop("responseText", "Vizinho: A fazenda está quieta hoje. A casa fica ao nordeste.")])); oid += 1
    location_objects.append(obj(oid, "house", "prop", 80 * 16, 6 * 16, 96, 96,
        props=[prop("entityId", "house.farm"), prop("propId", "house")])); oid += 1
    location_objects.append(obj(oid, "toolRack", "prop", 74 * 16, 17 * 16, 32, 16,
        props=[prop("entityId", "rack.farm"), prop("propId", "rack"),
               prop("checkDialogueId", "farm.toolRack")])); oid += 1
    location_objects.append(obj(oid, "farmSign", "prop", sign_tile[0] * 16, sign_tile[1] * 16, 16, 16,
        props=[prop("entityId", "sign.farm"), prop("propId", "sign"),
               prop("checkDialogueId", "farm.sign")])); oid += 1
    location_objects.append(obj(oid, "porchLight", "light", 82 * 16, 12 * 16, point=True,
        props=[prop("radius", 96, "float"), prop("rgb", "ffd59a"), prop("intensity", .82, "float")])); oid += 1
    location_objects.append(obj(oid, "cornerLamp", "light", 14 * 16, 18 * 16, point=True,
        props=[prop("radius", 88, "float"), prop("rgb", "ffcf92"), prop("intensity", .74, "float")])); oid += 1
    # Boneco de treino na clareira de combate, sem inimigos no fluxo normal.
    location_objects.append(obj(oid, "trainingDummy", "trainingDummy", 81 * 16, 64 * 16, 16, 16,
        props=[prop("entityId", "training.farm")])); oid += 1
    # Footprints de props externos: o runtime exige solo sólido sob todo prop.
    for tx, ty, tw, th in ((74, 17, 2, 1), (sign_tile[0], sign_tile[1], 1, 1), (96, 22, 1, 1), (97, 22, 1, 1)):
        for yy in range(ty, ty + th):
            for xx in range(tx, tx + tw):
                obstacles[yy * W + xx] = 65 + 127
    # Cerca visual de saídas futuras (sem portais falsos).
    for idx, (x, y) in enumerate([(96, 22), (97, 22)]):
        location_objects.append(obj(oid, f"futureFence{idx}", "prop", x * 16, y * 16, 16, 16,
            props=[prop("entityId", f"fence.farm.{idx}"), prop("propId", "fence")])); oid += 1
    locations = {"id": layer_id, "name": "Locations", "type": "objectgroup", "x": 0, "y": 0,
                 "opacity": 1, "visible": True, "draworder": "topdown", "objects": location_objects}
    layers.append(locations)
    map_doc = {
        "type": "map", "version": "1.10", "orientation": "orthogonal", "renderorder": "right-down",
        "infinite": False, "width": W, "height": H, "tilewidth": 16, "tileheight": 16,
        "nextlayerid": layer_id + 1, "nextobjectid": oid,
        "properties": [prop("mapId", "farm"), prop("climate", "outdoor"),
                       prop("contentRevision", "phase25-1")],
        "tilesets": [farm_terrain_tileset(), farm_props_tileset()],
        "layers": layers,
    }
    (MAPS / "Farm.tmj").write_text(json.dumps(map_doc, ensure_ascii=False, separators=(",", ":")))
    (DATA / "resources.json").write_text(json.dumps({
        "version": 2,
        "types": [
            {"id": "tree", "displayName": "Árvore", "intactHits": 10, "stumpHits": 5,
             "toolItemId": "axe", "intactReward": {"itemId": "wood", "quantity": 12},
             "stumpReward": {"itemId": "wood", "quantity": 5}},
            {"id": "rock", "displayName": "Pedra", "intactHits": 1, "stumpHits": 0,
             "toolItemId": "pickaxe", "intactReward": {"itemId": "stone", "quantity": 1}},
        ],
        "instances": resource_instances,
    }, ensure_ascii=False, indent=2) + "\n")
    (DATA / "farmland.json").write_text(json.dumps({
        "dayLengthWorldTicks": 864000000000,
        "regions": [{"id": name, "areaId": "farm", "tileX": x, "tileY": y, "width": w, "height": h}
                    for name, x, y, w, h in regions],
    }, ensure_ascii=False, indent=2) + "\n")
    return W, H, tree_spots, rock_spots, regions


def make_house_map():
    W, H = 32, 22
    ground = [0] * (W * H)
    obstacles = [0] * (W * H)
    overhang = [0] * (W * H)
    # Piso de madeira em todo o interior; tapete central.
    for ty in range(1, H - 1):
        for tx in range(1, W - 1):
            ground[ty * W + tx] = 1 + (tx * 3 + ty) % 6
    for ty in range(8, 13):
        for tx in range(9, 22):
            ground[ty * W + tx] = 7 + ((tx + ty) % 4)
    # Parede superior e laterais. GID = local + 1.
    for ty in range(0, 2):
        for tx in range(0, W):
            obstacles[ty * W + tx] = 1 + 15 + (tx % 6 if ty == 0 else 0)
    for ty in range(0, H):
        for tx in (0, W - 1):
            obstacles[ty * W + tx] = 1 + 15
    for ty in range(H - 2, H):
        for tx in range(0, W):
            obstacles[ty * W + tx] = 1 + 15
    # Janelas na parede superior.
    for tx in (5, 6, 24, 25):
        obstacles[1 * W + tx] = 1 + 22
    # Footprints sólidos dos móveis usam o marcador invisível local 63 (GID 64).
    for tx, ty, tw, th in ((5, 4, 3, 1), (22, 4, 1, 1), (17, 9, 2, 1), (17, 11, 1, 1), (27, 7, 1, 2)):
        for yy in range(ty, ty + th):
            for xx in range(tx, tx + tw):
                obstacles[yy * W + xx] = 64
    # Vão da porta (sem colisão) e tapete de entrada.
    for tx in (15, 16):
        obstacles[(H - 2) * W + tx] = 0
        obstacles[(H - 1) * W + tx] = 0
        ground[(H - 2) * W + tx] = 11 + (tx % 2)
        ground[(H - 1) * W + tx] = 11 + (tx % 2)
    # Rodapé/overhang superior.
    for tx in range(1, W - 1):
        overhang[2 * W + tx] = 1 + 15
    layers = [
        {"id": 1, "name": "Ground", "type": "tilelayer", "width": W, "height": H, "x": 0, "y": 0,
         "opacity": 1, "visible": True,
         "properties": [prop("renderLayer", "background"), prop("layerRole", "terrain")], "data": ground},
        {"id": 2, "name": "Obstacles", "type": "tilelayer", "width": W, "height": H, "x": 0, "y": 0,
         "opacity": 1, "visible": True, "properties": [prop("renderLayer", "world")], "data": obstacles},
        {"id": 3, "name": "Overhang", "type": "tilelayer", "width": W, "height": H, "x": 0, "y": 0,
         "opacity": 1, "visible": True,
         "properties": [prop("renderLayer", "foreground"), prop("depthMode", "flat")], "data": overhang},
    ]
    objects = []
    oid = 1
    def add(*args, **kwargs):
        nonlocal oid
        objects.append(obj(oid, *args, **kwargs)); oid += 1
    add("start", "spawn", 15 * 16, 17 * 16, point=True)
    add("wake", "spawn", 8 * 16, 6 * 16, point=True)
    add("toFarm", "transition", 15 * 16, 20 * 16, 32, 16,
        props=[prop("targetMap", "farm"), prop("targetSpawn", "houseDoor")])
    add("bed", "prop", 5 * 16, 4 * 16, 48, 16,
        props=[prop("entityId", "bed.farmhouse"), prop("propId", "bed")])
    add("sleep", "sleep", 8 * 16, 6 * 16, point=True)
    add("chest", "prop", 22 * 16, 4 * 16, 16, 16,
        props=[prop("entityId", "chest.farmhouse"), prop("propId", "chest"),
               prop("containerId", "farmhouse.chest")])
    add("table", "prop", 17 * 16, 9 * 16, 32, 16,
        props=[prop("entityId", "table.farmhouse"), prop("propId", "table")])
    add("chair", "prop", 17 * 16, 11 * 16, 16, 16,
        props=[prop("entityId", "chair.farmhouse"), prop("propId", "chair")])
    add("plant", "prop", 27 * 16, 7 * 16, 16, 32,
        props=[prop("entityId", "plant.farmhouse"), prop("propId", "plant")])
    add("houseLamp", "light", 16 * 16, 5 * 16, point=True,
        props=[prop("radius", 108, "float"), prop("rgb", "ffd39a"), prop("intensity", .88, "float")])
    add("forecast", "weatherForecast", 9 * 16, 15 * 16, point=True)
    locations = {"id": 4, "name": "Locations", "type": "objectgroup", "x": 0, "y": 0,
                 "opacity": 1, "visible": True, "draworder": "topdown", "objects": objects}
    layers.append(locations)
    map_doc = {
        "type": "map", "version": "1.10", "orientation": "orthogonal", "renderorder": "right-down",
        "infinite": False, "width": W, "height": H, "tilewidth": 16, "tileheight": 16,
        "nextlayerid": 5, "nextobjectid": oid,
        "properties": [prop("mapId", "farmhouse"), prop("climate", "indoor"),
                       prop("contentRevision", "phase25-1")],
        "tilesets": [farmhouse_tileset()],
        "layers": layers,
    }
    (MAPS / "Farmhouse.tmj").write_text(json.dumps(map_doc, ensure_ascii=False, separators=(",", ":")))
    return W, H


def update_props_json():
    props = {
        "textureAsset": "Textures/Props",
        "props": {
            "tree": {"sourceX": 0, "sourceY": 0, "width": 16, "height": 48,
                     "footprintWidth": 16, "footprintHeight": 16},
            "bed": {"sourceX": 16, "sourceY": 0, "width": 48, "height": 16,
                    "footprintWidth": 48, "footprintHeight": 16},
            "sign": {"sourceX": 32, "sourceY": 16, "width": 16, "height": 16,
                     "footprintWidth": 16, "footprintHeight": 16},
            "chest": {"sourceX": 48, "sourceY": 16, "width": 16, "height": 16,
                      "footprintWidth": 16, "footprintHeight": 16},
            "house": {"sourceX": 64, "sourceY": 0, "width": 96, "height": 112,
                      "footprintWidth": 96, "footprintHeight": 96},
            "table": {"sourceX": 0, "sourceY": 64, "width": 32, "height": 16,
                      "footprintWidth": 32, "footprintHeight": 16},
            "chair": {"sourceX": 32, "sourceY": 64, "width": 16, "height": 16,
                      "footprintWidth": 16, "footprintHeight": 16},
            "plant": {"sourceX": 48, "sourceY": 48, "width": 16, "height": 32,
                      "footprintWidth": 16, "footprintHeight": 32},
            "rack": {"sourceX": 0, "sourceY": 112, "width": 32, "height": 16,
                     "footprintWidth": 32, "footprintHeight": 16},
            "fence": {"sourceX": 16, "sourceY": 16, "width": 16, "height": 16,
                      "footprintWidth": 16, "footprintHeight": 16},
        },
    }
    (DATA / "props.json").write_text(json.dumps(props, ensure_ascii=False, indent=2) + "\n")


def main():
    if "--regenerate-world" not in sys.argv:
        print(
            "Regeneração de mundo bloqueada. Os mapas e atlas autorados não são "
            "sobrescritos sem pedido explícito.\n"
            "Uso técnico consciente: python scripts/generate_phase25_content.py "
            "--regenerate-world\n"
            "A geração de arte permanece removida por política de autoria.",
            file=sys.stderr,
        )
        raise SystemExit(2)

    # A arte final é do proprietário. Este script não desenha nem sobrescreve
    # nenhum PNG; apenas recompõe mapas e metadados técnicos a partir dos atlas
    # existentes.
    update_props_json()
    W, H, trees, rocks, regions = make_farm_map()
    hw, hh = make_house_map()
    print(f"Farm {W}x{H}: {len(trees)} árvores, {len(rocks)} pedras, {len(regions)} regiões")
    print(f"Farmhouse {hw}x{hh}")


if __name__ == "__main__":
    main()
