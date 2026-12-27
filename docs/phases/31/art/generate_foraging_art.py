#!/usr/bin/env python3
"""Gera arte provisória ORIGINAL da Fase 31 (coleta silvestre e ecologia sazonal).

Não copia, recorta, recolore nem referencia sprites de terceiros ou de Stardew Valley.
Pixels são desenhados por primitivas duras (sem antialiasing, sem blur), com alfa binário.
Os arquivos gerados são registrados como state="provisional" no manifesto de assets.
"""
from __future__ import annotations

import hashlib
import json
import random
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
CONTENT = ROOT / "src" / "CCChaos.Game" / "Content"
ART_DIR = Path(__file__).resolve().parent


def new_image(width: int, height: int) -> Image.Image:
    return Image.new("RGBA", (width, height), (0, 0, 0, 0))


def px(img: Image.Image, x: int, y: int, color: tuple[int, int, int, int] | None) -> None:
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), color if color is not None else (0, 0, 0, 0))


def rect(img: Image.Image, x: int, y: int, w: int, h: int, color: tuple[int, int, int, int]) -> None:
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            px(img, xx, yy, color)


def line(img: Image.Image, x0: int, y0: int, x1: int, y1: int, color: tuple[int, int, int, int]) -> None:
    dx, dy = abs(x1 - x0), abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx - dy
    while True:
        px(img, x0, y0, color)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 > -dy:
            err -= dy
            x0 += sx
        if e2 < dx:
            err += dx
            y0 += sy


def ellipse(img: Image.Image, cx: int, cy: int, rx: int, ry: int,
            fill: tuple[int, int, int, int], outline: tuple[int, int, int, int] | None = None,
            highlight: tuple[int, int, int, int] | None = None) -> None:
    for y in range(img.height):
        for x in range(img.width):
            nx = (x - cx) / max(rx, 0.5)
            ny = (y - cy) / max(ry, 0.5)
            d = nx * nx + ny * ny
            if d <= 1.0:
                px(img, x, y, fill if d < 0.72 else (outline or fill))
    if highlight and rx >= 2 and ry >= 2:
        px(img, cx - max(1, rx // 2), cy - max(1, ry // 2), highlight)
        px(img, cx - max(1, rx // 2) + 1, cy - max(1, ry // 2), highlight)


def outline_sprite(img: Image.Image) -> None:
    """Contorno escuro de 1px nos pixels opacos sem vizinho transparente (alfa binário)."""
    src = img.copy()
    dark = (24, 22, 32, 255)
    for y in range(img.height):
        for x in range(img.width):
            if src.getpixel((x, y))[3] != 0:
                continue
            opaque = False
            for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + ox, y + oy
                if 0 <= nx < img.width and 0 <= ny < img.height and src.getpixel((nx, ny))[3] == 255:
                    opaque = True
                    break
            if opaque:
                px(img, x, y, dark)


# Paleta original da Fase 31.
P = {
    "leaf": (82, 150, 76, 255), "leaf2": (52, 110, 68, 255), "leaf3": (122, 184, 92, 255),
    "forest": (46, 92, 64, 255), "forest_d": (32, 66, 52, 255), "trunk": (116, 78, 52, 255),
    "trunk_d": (78, 52, 40, 255), "gold": (226, 186, 82, 255), "amber": (204, 132, 48, 255),
    "violet": (146, 102, 190, 255), "violet_l": (194, 154, 228, 255), "clover": (108, 176, 104, 255),
    "peach": (232, 146, 104, 255), "peach_l": (248, 190, 138, 255), "red": (196, 72, 68, 255),
    "red_d": (140, 44, 52, 255), "cream": (244, 232, 204, 255), "sand": (226, 206, 156, 255),
    "sea": (126, 206, 200, 255), "sea_l": (198, 240, 232, 255), "glass": (132, 200, 214, 255),
    "snow": (232, 242, 246, 255), "ice": (170, 206, 228, 255), "brown": (136, 96, 62, 255),
    "brown_d": (90, 62, 44, 255), "moss": (124, 158, 74, 255), "moss_d": (86, 118, 58, 255),
    "sap": (226, 164, 78, 255), "sap_l": (248, 206, 126, 255), "berry_s": (238, 118, 130, 255),
    "berry_a": (206, 96, 66, 255), "berry_w": (150, 180, 232, 255), "white": (252, 250, 242, 255),
    "dark": (28, 26, 38, 255),
}


def draw_icon(frame: int) -> Image.Image:
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    if frame == 0:  # dawnClover
        line(img, 8, 14, 8, 8, P["leaf2"])
        for cx, cy in ((5, 6), (11, 6), (8, 9), (8, 3)):
            ellipse(img, cx, cy, 2, 2, P["clover"], P["leaf2"], P["leaf3"])
        px(img, 8, 6, P["cream"])
    elif frame == 1:  # meadowViolet
        line(img, 8, 14, 8, 8, P["leaf2"])
        px(img, 6, 11, P["leaf"])
        px(img, 10, 12, P["leaf"])
        for cx, cy in ((8, 4), (5, 7), (11, 7), (8, 10)):
            rect(img, cx - 1, cy - 1, 3, 3, P["violet"])
        rect(img, 7, 6, 2, 2, P["gold"])
    elif frame == 2:  # amberMorel
        rect(img, 7, 10, 2, 4, P["cream"])
        ellipse(img, 8, 7, 5, 4, P["amber"], P["brown_d"], P["gold"])
        for x, y in ((5, 6), (8, 4), (11, 7), (7, 8), (10, 9)):
            px(img, x, y, P["brown_d"])
    elif frame == 3:  # sunPeach
        ellipse(img, 8, 9, 5, 5, P["peach"], P["brown_d"], P["peach_l"])
        px(img, 8, 4, P["leaf2"])
        px(img, 9, 4, P["leaf3"])
        px(img, 7, 4, P["leaf"])
        px(img, 8, 3, P["brown"])
    elif frame == 4:  # fireCaps
        ellipse(img, 6, 7, 3, 2, P["red"], P["red_d"], P["peach_l"])
        ellipse(img, 11, 10, 3, 2, P["red"], P["red_d"], P["gold"])
        rect(img, 5, 9, 2, 4, P["cream"])
        rect(img, 11, 12, 2, 2, P["cream"])
        px(img, 5, 6, P["cream"])
        px(img, 10, 9, P["cream"])
    elif frame == 5:  # duneLily
        line(img, 8, 14, 8, 7, P["leaf2"])
        for dx, dy in ((0, -3), (-3, -1), (3, -1), (-2, 2), (2, 2)):
            ellipse(img, 8 + dx, 7 + dy, 2, 2, P["cream"], P["sand"], P["white"])
        rect(img, 7, 6, 2, 2, P["gold"])
    elif frame == 6:  # russetPear
        ellipse(img, 8, 10, 4, 5, P["amber"], P["brown_d"], P["gold"])
        rect(img, 7, 4, 2, 3, P["trunk"])
        px(img, 10, 4, P["leaf"])
        px(img, 11, 5, P["leaf2"])
    elif frame == 7:  # goldenFern
        line(img, 8, 14, 8, 5, P["leaf2"])
        for i, y in enumerate((11, 9, 7, 5)):
            spread = 4 - i
            line(img, 8, y, 8 - spread, y - 1, P["gold"])
            line(img, 8, y, 8 + spread, y - 1, P["gold"])
        px(img, 8, 4, P["cream"])
    elif frame == 8:  # tideGlass
        ellipse(img, 8, 8, 5, 4, P["glass"], P["sea"], P["sea_l"])
        line(img, 5, 7, 8, 4, P["white"])
        px(img, 11, 10, P["sea"])
    elif frame == 9:  # winterRoot
        line(img, 8, 3, 8, 5, P["leaf"])
        px(img, 6, 4, P["leaf2"])
        px(img, 10, 4, P["leaf2"])
        ellipse(img, 8, 10, 4, 4, P["brown"], P["brown_d"], P["sap"])
        line(img, 8, 12, 8, 15, P["brown_d"])
        px(img, 5, 11, P["brown_d"])
    elif frame == 10:  # snowTrumpet
        line(img, 8, 14, 8, 8, P["leaf2"])
        for cx, cy in ((8, 4), (5, 7), (11, 7)):
            ellipse(img, cx, cy, 2, 3, P["snow"], P["ice"], P["white"])
        px(img, 8, 8, P["gold"])
    elif frame == 11:  # galeBloom
        line(img, 8, 15, 8, 9, P["violet"])
        for cx, cy in ((8, 4), (4, 8), (12, 8), (6, 12), (10, 12)):
            ellipse(img, cx, cy, 2, 2, P["amber"], P["brown_d"], P["gold"])
        ellipse(img, 8, 8, 2, 2, P["violet_l"], P["violet"], P["white"])
    elif frame in (12, 13, 14):  # berries
        color = {12: P["berry_s"], 13: P["berry_a"], 14: P["berry_w"]}[frame]
        line(img, 8, 3, 8, 7, P["leaf2"])
        for cx, cy in ((6, 8), (10, 8), (8, 11), (5, 12), (11, 12)):
            ellipse(img, cx, cy, 2, 2, color, P["dark"], P["white"])
    elif frame == 15:  # sunwillowSeed
        ellipse(img, 8, 8, 4, 5, P["gold"], P["brown_d"], P["cream"])
        line(img, 6, 8, 10, 8, P["brown_d"])
        px(img, 8, 4, P["trunk"])
    elif frame == 16:  # ironoakSeed
        ellipse(img, 8, 8, 4, 5, P["brown"], P["brown_d"], P["sap"])
        rect(img, 6, 5, 5, 2, P["trunk_d"])
        px(img, 8, 3, P["brown_d"])
    elif frame == 17:  # mistpineSeed
        ellipse(img, 8, 9, 3, 4, P["forest"], P["forest_d"], P["leaf"])
        line(img, 5, 6, 11, 6, P["forest_d"])
        line(img, 6, 4, 10, 4, P["leaf2"])
        px(img, 8, 3, P["leaf3"])
    elif frame == 18:  # treeMoss
        for cx, cy in ((5, 10), (8, 8), (11, 10), (7, 12)):
            ellipse(img, cx, cy, 2, 2, P["moss"], P["moss_d"], P["leaf3"])
        px(img, 4, 8, P["moss_d"])
        px(img, 12, 8, P["moss_d"])
    elif frame == 19:  # sap
        ellipse(img, 8, 11, 4, 4, P["sap"], P["brown_d"], P["sap_l"])
        rect(img, 7, 4, 2, 4, P["sap"])
        px(img, 8, 3, P["sap_l"])
        px(img, 6, 10, P["sap_l"])
    elif frame == 20:  # amberMorel alternate cap
        rect(img, 7, 10, 3, 4, P["cream"])
        ellipse(img, 8, 6, 4, 3, P["brown"], P["brown_d"], P["amber"])
    else:
        rect(img, 6, 6, 4, 4, P["leaf"])
    outline_sprite(img)
    return img


def draw_world(frame: int) -> Image.Image:
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    if frame < 12:  # árvores: 3 espécies x 4 estágios (0..3)
        species, stage = divmod(frame, 4)
        trunk = (P["trunk"], P["trunk_d"])
        foliage = ((P["leaf"], P["leaf3"], P["leaf2"], P["cream"]),
                   (P["leaf2"], P["leaf3"], P["forest"], P["gold"]),
                   (P["forest"], P["leaf"], P["forest_d"], P["ice"]))[species]
        if stage == 0:
            rect(img, 15, 22, 2, 5, trunk[0])
            ellipse(img, 16, 20, 4, 3, foliage[1], foliage[2], foliage[3])
            px(img, 13, 22, P["leaf2"])
            px(img, 19, 22, P["leaf2"])
        elif stage == 1:
            rect(img, 15, 20, 3, 8, trunk[0])
            ellipse(img, 16, 16, 6, 5, foliage[1], foliage[2], foliage[3])
        elif stage == 2:
            rect(img, 14, 18, 4, 11, trunk[0])
            rect(img, 15, 19, 1, 9, trunk[1])
            ellipse(img, 16, 13, 8, 7, foliage[0], foliage[2], foliage[1])
            px(img, 11, 15, foliage[2]); px(img, 21, 16, foliage[2])
        else:
            rect(img, 14, 17, 5, 13, trunk[0])
            rect(img, 15, 18, 1, 11, trunk[1])
            px(img, 13, 26, trunk[0]); px(img, 19, 26, trunk[0])
            ellipse(img, 16, 11, 10, 8, foliage[0], foliage[2], foliage[3] if species == 0 else foliage[1])
            for x, y in ((9, 12), (13, 7), (18, 6), (22, 11), (12, 16), (20, 16)):
                px(img, x, y, foliage[2])
            if species == 1:
                for x, y in ((10, 10), (14, 6), (19, 8), (22, 13)):
                    rect(img, x, y, 2, 2, P["leaf2"])
            elif species == 2:
                for y in (7, 10, 13):
                    line(img, 10, y, 22, y, P["forest_d"])
    elif frame < 15:  # arbustos carregados: primavera, outono, inverno
        berry = (P["berry_s"], P["berry_a"], P["berry_w"])[frame - 12]
        ellipse(img, 12, 22, 5, 4, P["leaf"], P["forest_d"], P["leaf3"])
        ellipse(img, 20, 22, 5, 4, P["leaf"], P["forest_d"], P["leaf3"])
        ellipse(img, 16, 19, 6, 4, P["leaf2"], P["forest_d"], P["leaf"])
        line(img, 16, 26, 16, 21, P["trunk"])
        for x, y in ((9, 20), (13, 17), (18, 18), (22, 21), (14, 24), (19, 24), (16, 22)):
            ellipse(img, x, y, 2, 2, berry, P["dark"], P["white"])
    elif frame == 15:  # arbusto colhido / dormente
        ellipse(img, 12, 22, 5, 4, P["leaf"], P["leaf2"], P["leaf3"])
        ellipse(img, 20, 22, 5, 4, P["leaf"], P["leaf2"], P["leaf3"])
        ellipse(img, 16, 20, 6, 4, P["leaf2"], P["leaf"], P["leaf3"])
        line(img, 16, 26, 16, 21, P["trunk"])
        line(img, 13, 25, 11, 21, P["trunk"])
        line(img, 19, 25, 21, 21, P["trunk"])
        for x, y in ((11, 21), (16, 18), (21, 21), (14, 24), (19, 24)):
            px(img, x, y, P["leaf3"])
    else:  # flora/marco de evento e cobertura de musgo
        colors = [P["amber"], P["violet"], P["gold"], P["leaf3"]]
        color = colors[(frame - 16) % 4]
        if frame % 2 == 0:
            for x, y in ((8, 20), (16, 14), (23, 21), (12, 25), (20, 26)):
                ellipse(img, x, y, 2, 2, color, P["dark"], P["cream"])
        else:
            for x, y in ((9, 22), (14, 20), (19, 23), (24, 20)):
                ellipse(img, x, y, 3, 2, color, P["moss_d"] if color == P["leaf3"] else P["dark"], P["cream"])
    outline_sprite(img)
    return img


def tile_palette(season: int) -> dict[str, tuple[int, int, int, int]]:
    grass = [(84, 154, 78), (66, 142, 72), (112, 168, 82), (192, 214, 196)]
    if season == 1:
        grass = [(62, 140, 66), (48, 122, 60), (102, 164, 74), (220, 204, 122)]
    elif season == 2:
        grass = [(156, 134, 62), (132, 104, 52), (188, 158, 76), (214, 104, 58)]
    elif season == 3:
        grass = [(196, 214, 222), (168, 194, 208), (224, 236, 240), (130, 164, 190)]
    def rgba(c): return (c[0], c[1], c[2], 255)
    return {
        "grass": rgba(grass[0]), "grass_d": rgba(grass[1]), "grass_l": rgba(grass[2]), "motif": rgba(grass[3]),
        "meadow": rgba(tuple(min(255, c + 12) for c in grass[0][:3])),
        "forest": (58, 96, 66, 255) if season != 3 else (168, 190, 204, 255),
        "forest_d": (42, 72, 52, 255) if season != 3 else (136, 164, 184, 255),
        "forest_l": (84, 128, 76, 255) if season != 3 else (206, 224, 232, 255),
        "wet": (62, 104, 96, 255) if season != 3 else (126, 164, 174, 255),
        "wet_l": (88, 140, 126, 255) if season != 3 else (170, 202, 210, 255),
        "sand": (224, 202, 152, 255) if season != 3 else (222, 226, 224, 255),
        "sand_d": (190, 160, 108, 255) if season != 3 else (180, 194, 200, 255),
        "soil": (142, 96, 62, 255) if season != 3 else (152, 128, 116, 255),
        "soil_d": (104, 68, 46, 255) if season != 3 else (116, 96, 88, 255),
        "event": (154, 124, 86, 255) if season != 3 else (188, 190, 198, 255),
        "event_l": (218, 166, 74, 255) if season != 3 else (224, 224, 232, 255),
        "water": (68, 122, 178, 255) if season != 3 else (142, 170, 196, 255),
        "water_l": (128, 184, 226, 255) if season != 3 else (196, 216, 232, 255),
        "stone": (130, 136, 146, 255), "stone_d": (88, 94, 108, 255),
    }


def draw_terrain_tiles(season: int) -> Image.Image:
    cols = 8
    tiles = new_image(cols * 16, cols * 16)
    pal = tile_palette(season)
    rng = random.Random(3100 + season)

    def cell(cx: int, cy: int) -> tuple[int, int]:
        return cx * 16, cy * 16

    def fill_ground(tx: int, ty: int, base, dark, light, motif, style: str) -> None:
        ox, oy = cell(tx, ty)
        rect(tiles, ox, oy, 16, 16, base)
        for _ in range(9):
            x, y = rng.randrange(16), rng.randrange(16)
            px(tiles, ox + x, oy + y, dark if rng.random() < 0.55 else light)
        if style == "grass":
            for x, y in ((3, 4), (10, 2), (6, 11), (13, 9)):
                line(tiles, ox + x, oy + y, ox + x, oy + y - 2, light)
                px(tiles, ox + x - 1, oy + y, dark)
            if tx == 7:
                rect(tiles, ox + 5, oy + 7, 2, 2, motif)
                px(tiles, ox + 6, oy + 6, motif)
        elif style == "meadow":
            line(tiles, ox + 4, oy + 6, ox + 4, oy + 12, dark)
            line(tiles, ox + 8, oy + 4, ox + 8, oy + 11, dark)
            line(tiles, ox + 11, oy + 7, ox + 11, oy + 13, light)
            if tx % 2 == 0:
                rect(tiles, ox + 6, oy + 3, 2, 2, motif)
                px(tiles, ox + 7, oy + 4, light)
        elif style == "forest":
            for x, y in ((2, 5), (9, 3), (5, 12), (12, 10), (14, 4)):
                line(tiles, ox + x - 1, oy + y, ox + x + 1, oy + y, dark)
                px(tiles, ox + x, oy + y - 1, light)
            px(tiles, ox + 7, oy + 8, motif)
        elif style == "wet":
            for x, y in ((3, 5), (9, 4), (12, 11), (5, 12)):
                line(tiles, ox + x, oy + y, ox + x + 2, oy + y, light)
                px(tiles, ox + x + 1, oy + y + 1, dark)
            px(tiles, ox + 8, oy + 13, dark)
        elif style == "sand":
            for x, y in ((3, 6), (10, 4), (12, 11), (6, 13)):
                px(tiles, ox + x, oy + y, dark)
                px(tiles, ox + x + 1, oy + y, dark)
            if tx % 2 == 1:
                px(tiles, ox + 7, oy + 8, P["cream"])
                px(tiles, ox + 8, oy + 8, P["sea"])
        elif style == "soil":
            for y in (4, 8, 12):
                line(tiles, ox + 3, oy + y, ox + 12, oy + y, dark if y != 8 else light)
            px(tiles, ox + 7, oy + 10, P["leaf2"])
        elif style == "event":
            for x, y in ((4, 5), (10, 7), (6, 12), (12, 13)):
                ellipse(tiles, ox + x, oy + y, 1, 1, P["amber"] if season != 3 else P["gold"], P["brown_d"])
            px(tiles, ox + 8, oy + 3, P["violet_l"])
        elif style == "water":
            for y in (3, 8, 13):
                line(tiles, ox + 2, oy + y, ox + 13, oy + y, dark)
            line(tiles, ox + 6, oy + 5, ox + 10, oy + 5, light)
            px(tiles, ox + 4, oy + 10, light)
        elif style == "stone":
            rect(tiles, ox + 2, oy + 3, 12, 10, base)
            rect(tiles, ox + 2, oy + 11, 12, 2, dark)
            line(tiles, ox + 4, oy + 5, ox + 9, oy + 5, light)
            line(tiles, ox + 10, oy + 7, ox + 12, oy + 7, dark)

    styles = ["grass", "meadow", "forest", "wet", "sand", "soil", "event", "water", "stone"]
    for ty in range(8):
        for tx in range(8):
            style = styles[ty]
            if style == "grass":
                fill_ground(tx, ty, pal["grass"], pal["grass_d"], pal["grass_l"], pal["motif"], "grass")
            elif style == "meadow":
                fill_ground(tx, ty, pal["meadow"], pal["grass_d"], pal["grass_l"], pal["motif"], "meadow")
            elif style == "forest":
                fill_ground(tx, ty, pal["forest"], pal["forest_d"], pal["forest_l"], pal["motif"], "forest")
            elif style == "wet":
                fill_ground(tx, ty, pal["wet"], pal["wet_l"], pal["wet_l"], P["moss"], "wet")
            elif style == "sand":
                fill_ground(tx, ty, pal["sand"], pal["sand_d"], P["cream"], pal["motif"], "sand")
            elif style == "soil":
                fill_ground(tx, ty, pal["soil"], pal["soil_d"], P["amber"], P["leaf2"], "soil")
            elif style == "event":
                fill_ground(tx, ty, pal["event"], pal["soil_d"], pal["event_l"], pal["event_l"], "event")
            elif style == "water":
                fill_ground(tx, ty, pal["water"], pal["water_l"], pal["water_l"], pal["water_l"], "water")
            else:
                fill_ground(tx, ty, pal["stone"], pal["stone_d"], P["cream"], P["stone_d"], "stone")
    return tiles


def save_png(img: Image.Image, rel: str) -> Path:
    path = CONTENT / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path, format="PNG", optimize=False)
    return path


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def build() -> None:
    icons = new_image(128, 64)
    for frame in range(32):
        icon = draw_icon(frame)
        icons.alpha_composite(icon, (frame % 8 * 16, frame // 8 * 16))
    icons_path = save_png(icons, "Sprites/Foraging/ForagingIcons.png")

    sprites = new_image(256, 128)
    for frame in range(32):
        sprite = draw_world(frame)
        sprites.alpha_composite(sprite, (frame % 8 * 32, frame // 8 * 32))
    sprites_path = save_png(sprites, "Sprites/Foraging/ForagingSprites.png")

    terrain_paths = []
    for season in range(4):
        name = "Tilesheets/EcologyTerrain.png" if season == 0 else f"Tilesheets/EcologyTerrainSeason{season}.png"
        terrain_paths.append(save_png(draw_terrain_tiles(season), name))

    # Preview ampliado com vizinho mais próximo para inspeção manual (não vai ao Content pipeline).
    ART_DIR.mkdir(parents=True, exist_ok=True)
    icons.resize((icons.width * 6, icons.height * 6), Image.Resampling.NEAREST).save(
        ART_DIR / "preview_foraging_icons_x6.png")
    sprites.resize((sprites.width * 4, sprites.height * 4), Image.Resampling.NEAREST).save(
        ART_DIR / "preview_foraging_sprites_x4.png")
    Image.open(terrain_paths[0]).resize((128 * 4, 128 * 4), Image.Resampling.NEAREST).save(
        ART_DIR / "preview_ecology_terrain_x4.png")

    metadata = {
        "phase": 31,
        "provenance": "Procedural original pixel art generated by docs/phases/31/art/generate_foraging_art.py",
        "license": "Original CCChaos project art; provisional pending owner final art",
        "state": "provisional",
        "alpha": "binary {0,255}",
        "files": [
            {"path": path.relative_to(CONTENT).as_posix(),
             "size": f"{Image.open(path).width}x{Image.open(path).height}", "sha256": sha256(path)}
            for path in [icons_path, sprites_path, *terrain_paths]
        ],
    }
    (ART_DIR / "art_manifest_provisional.json").write_text(json.dumps(metadata, indent=2) + "\n")
    print(json.dumps(metadata, indent=2))


if __name__ == "__main__":
    build()
