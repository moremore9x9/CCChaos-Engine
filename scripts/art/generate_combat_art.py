#!/usr/bin/env python3
"""Gera o ícone de Gosma (frame 29 de Farming.png) e o atlas Textures/Combat.png.

Os frames 0–28 de Farming.png permanecem pixel a pixel inalterados. O script é
determinístico e usa apenas Pillow, a mesma dependência dos demais geradores.
"""

from argparse import ArgumentParser
from pathlib import Path

from PIL import Image
from art_policy import require_owner_art_authorization

ROOT = Path(__file__).resolve().parents[2]
FARMING_ATLAS = ROOT / "src" / "CCChaos.Game" / "Content" / "Farming.png"
COMBAT_ATLAS = ROOT / "src" / "CCChaos.Game" / "Content" / "Textures" / "Combat.png"

CELL = 16
FRAME_STARTER_SWORD = 28
FRAME_SLIME = 29

# Paleta compartilhada com as ferramentas de Farming.png.
SWORD_PALETTE = {
    "o": (84, 94, 103, 255),    # contorno metálico
    "m": (166, 178, 188, 255),  # lâmina base
    "h": (225, 233, 238, 255),  # brilho da lâmina
    "d": (88, 55, 31, 255),     # contorno de madeira/couro
    "w": (145, 96, 54, 255),    # empunhadura
    "g": (199, 150, 92, 255),   # guarda
}

SWORD_ICON_16 = [
    "................",
    "................",
    "...........oooo.",
    "..........ohhmmo",
    ".........ohhmmo.",
    "........ohhmmo..",
    ".......ohhmmo...",
    "......ohhmmo....",
    "....ddohhmmo....",
    "...dggghmmo.....",
    "....dgggmo......",
    "...dwdggd.......",
    "..dwddgd........",
    "..dd..d.........",
    "................",
    "................",
]

DUMMY_PALETTE = {
    "d": (74, 46, 26, 255),     # contorno de madeira
    "w": (132, 86, 48, 255),    # madeira média
    "l": (176, 124, 72, 255),   # madeira clara
    "s": (184, 146, 74, 255),   # palha escura
    "y": (222, 186, 104, 255),  # palha média
    "k": (244, 218, 142, 255),  # palha clara
    "r": (188, 62, 54, 255),    # alvo vermelho
    "c": (236, 224, 200, 255),  # alvo claro
}

DUMMY_INTACT_16X24 = [
    "................",
    "......dddd......",
    ".....dykkyd.....",
    "....dykkkkyd....",
    "....dykkkkyd....",
    ".....dyssyd.....",
    "......dddd......",
    "...ddddwwdddd...",
    "..dwwyyccyywwd..",
    "..dwwycrrcywwd..",
    "...ddyyccyydd...",
    "....dyyyyyyd....",
    "....dyyyyyyd....",
    "....dssssssd....",
    ".....dddddd.....",
    "......dwwd......",
    "......dwwd......",
    "......dwwd......",
    "......dwwd......",
    ".....dlwwld.....",
    ".....dwwwwd.....",
    "....dddddddd....",
    "................",
    "................",
]

DUMMY_DEFEATED_16X24 = [
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "......dddd......",
    ".....dwwwwd.....",
    "....dwwsswwd....",
    "..ddyykkkkssdd..",
    ".dykkccykssykkd.",
    ".dykcrrcsykkssd.",
    "..ddssccssssdd..",
    "....dddddddd....",
    ".....dlwwld.....",
    "....dddddddd....",
    "................",
    "................",
]

SWING_PALETTE = {
    "o": (94, 112, 136, 220),   # borda externa fria
    "m": (186, 210, 236, 235),  # rastro médio
    "h": (242, 248, 255, 255),  # fio brilhante
    "g": (212, 166, 98, 255),   # guarda
}


def draw_grid(
    image: Image.Image,
    origin_x: int,
    origin_y: int,
    rows: list[str],
    palette: dict[str, tuple[int, int, int, int]],
    expected_w: int,
    expected_h: int,
) -> None:
    if len(rows) != expected_h or any(len(row) != expected_w for row in rows):
        raise ValueError(f"Esperada grade {expected_w}x{expected_h}.")
    for y, line in enumerate(rows):
        for x, symbol in enumerate(line):
            if symbol == ".":
                continue
            image.putpixel((origin_x + x, origin_y + y), palette[symbol])


GEL_OUTLINE = (31, 82, 45, 255)
GEL_DARK = (45, 126, 67, 255)
GEL_BODY = (75, 178, 93, 255)
GEL_LIGHT = (151, 232, 151, 255)
GEL_EYE = (20, 44, 28, 255)
GEL_SHINE = (225, 255, 225, 255)


def draw_gel(atlas: Image.Image, origin_x: int, origin_y: int, kind: str) -> None:
    """Desenha um gel 24x24 por primitivas determinísticas; não usa assets externos."""
    cx, cy, rx, ry = {
        "idle": (12, 14, 9, 7),
        "chase": (12, 14, 9, 7),
        "windup": (12, 18, 10, 4),
        "lunge": (12, 13, 11, 6),
        "hit": (14, 15, 7, 6),
        "defeated": (12, 20, 10, 3),
    }[kind]

    for y in range(24):
        for x in range(24):
            nx = (x - cx) / rx
            ny = (y - cy) / ry
            distance = nx * nx + ny * ny
            if distance > 1.0:
                continue
            color = GEL_BODY
            if distance > 0.72:
                color = GEL_OUTLINE
            elif distance > 0.48 and y < cy:
                color = GEL_DARK
            elif distance < 0.18 and x < cx:
                color = GEL_LIGHT
            atlas.putpixel((origin_x + x, origin_y + y), color)

    if kind == "lunge":
        for x in range(2, 8):
            atlas.putpixel((origin_x + x, origin_y + 12), GEL_LIGHT)
            atlas.putpixel((origin_x + x, origin_y + 15), GEL_DARK)
    elif kind == "defeated":
        for x, y in ((8, 18), (9, 19), (10, 20), (15, 18), (14, 19), (13, 20)):
            atlas.putpixel((origin_x + x, origin_y + y), GEL_EYE)
        return
    elif kind == "hit":
        for x, y in ((12, 13), (13, 14), (14, 15), (15, 14), (16, 13)):
            atlas.putpixel((origin_x + x, origin_y + y), GEL_EYE)

    eye_y = 14 if kind in ("idle", "chase") else 17 if kind == "windup" else 12
    eye_dx = 4 if kind != "windup" else 5
    atlas.putpixel((origin_x + cx - eye_dx, origin_y + eye_y), GEL_EYE)
    atlas.putpixel((origin_x + cx + eye_dx, origin_y + eye_y), GEL_EYE)
    if kind in ("idle", "chase", "windup"):
        atlas.putpixel((origin_x + cx - 5, origin_y + eye_y - 3), GEL_SHINE)
        atlas.putpixel((origin_x + cx - 4, origin_y + eye_y - 3), GEL_SHINE)


def build_swing_right() -> list[str]:
    grid = [["." for _ in range(24)] for _ in range(32)]
    # Arco frontal de varredura (24x32) saindo da borda esquerda em direção à direita.
    arc_points = [
        (3, 4, "o"), (4, 4, "o"), (5, 5, "o"), (7, 6, "o"), (9, 7, "o"),
        (11, 8, "o"), (13, 10, "o"), (15, 12, "o"), (16, 14, "o"), (16, 15, "o"),
        (16, 16, "o"), (16, 17, "o"), (15, 19, "o"), (13, 21, "o"), (11, 23, "o"),
        (9, 24, "o"), (7, 25, "o"), (5, 26, "o"), (4, 27, "o"), (3, 27, "o"),
    ]
    for x, y, c in arc_points:
        grid[y][x] = c
    for y in range(6, 26):
        dy = abs(y - 15.5)
        outer = int(round(15.0 - (dy * dy) * 0.11))
        inner = max(2, outer - 4)
        for x in range(inner, outer + 1):
            if x == outer or x == outer - 1:
                grid[y][x] = "h"
            else:
                grid[y][x] = "m"
    # Lâmina central horizontal estendida para leitura clara da direção.
    for x in range(1, 20):
        grid[15][x] = "h"
        grid[16][x] = "m"
    grid[14][1] = "g"
    grid[15][1] = "g"
    grid[16][1] = "g"
    grid[17][1] = "g"
    grid[15][20] = "h"
    grid[16][20] = "o"
    return ["".join(row) for row in grid]


def flip_horizontal(rows: list[str]) -> list[str]:
    return [row[::-1] for row in rows]


def transpose(rows: list[str]) -> list[str]:
    h = len(rows)
    w = len(rows[0])
    return ["".join(rows[y][x] for y in range(h)) for x in range(w)]


def flip_vertical(rows: list[str]) -> list[str]:
    return list(reversed(rows))


def update_farming_sword_icon() -> None:
    image = Image.open(FARMING_ATLAS).convert("RGBA")
    if image.size != (128, 64):
        raise ValueError(f"Farming.png deve medir 128x64, não {image.size}.")
    before_0_27 = image.crop((0, 0, 128, 48)).tobytes()
    before_row3_left = image.crop((0, 48, 64, 64)).tobytes()

    cx, cy = (FRAME_STARTER_SWORD % 8) * CELL, (FRAME_STARTER_SWORD // 8) * CELL
    for y in range(CELL):
        for x in range(CELL):
            image.putpixel((cx + x, cy + y), (0, 0, 0, 0))
    draw_grid(image, cx, cy, SWORD_ICON_16, SWORD_PALETTE, CELL, CELL)

    after_0_27 = image.crop((0, 0, 128, 48)).tobytes()
    after_row3_left = image.crop((0, 48, 64, 64)).tobytes()
    if before_0_27 != after_0_27 or before_row3_left != after_row3_left:
        raise AssertionError("Os frames 0-27 de Farming.png não podem ser alterados.")
    image.save(FARMING_ATLAS)


def update_farming_slime_icon() -> None:
    image = Image.open(FARMING_ATLAS).convert("RGBA")
    if image.size != (128, 64):
        raise ValueError(f"Farming.png deve medir 128x64, não {image.size}.")
    rows = [
        "................",
        "................",
        "................",
        "................",
        "......ooo.......",
        ".....ohggo......",
        "....ohggggo.....",
        "....oggghgo.....",
        "....oggggdo.....",
        ".....oddodoo....",
        "......ooo.o.....",
        "................",
        "................",
        "................",
        "................",
        "................",
    ]
    palette = {
        "o": (29, 66, 53, 255),
        "g": (83, 181, 98, 255),
        "h": (168, 231, 137, 255),
        "d": (47, 118, 74, 255),
    }
    x, y = (FRAME_SLIME % 8) * CELL, (FRAME_SLIME // 8) * CELL
    image.paste((0, 0, 0, 0), (x, y, x + CELL, y + CELL))
    draw_grid(image, x, y, rows, palette, CELL, CELL)
    image.save(FARMING_ATLAS)


def generate_combat_atlas() -> None:
    atlas = Image.new("RGBA", (160, 96), (0, 0, 0, 0))
    draw_grid(atlas, 0, 0, DUMMY_INTACT_16X24, DUMMY_PALETTE, 16, 24)
    draw_grid(atlas, 16, 0, DUMMY_DEFEATED_16X24, DUMMY_PALETTE, 16, 24)

    swing_right = build_swing_right()
    swing_left = flip_horizontal(swing_right)
    swing_down = transpose(swing_right)
    swing_up = flip_vertical(swing_down)

    draw_grid(atlas, 0, 24, swing_right, SWING_PALETTE, 24, 32)
    draw_grid(atlas, 24, 24, swing_left, SWING_PALETTE, 24, 32)
    draw_grid(atlas, 48, 24, swing_down, SWING_PALETTE, 32, 24)
    draw_grid(atlas, 80, 24, swing_up, SWING_PALETTE, 32, 24)

    for index, kind in enumerate(("idle", "chase", "windup", "lunge", "hit", "defeated")):
        draw_gel(atlas, index * 24, 64, kind)

    COMBAT_ATLAS.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(COMBAT_ATLAS)


def main() -> None:
    require_owner_art_authorization("generate_combat_art.py")
    parser = ArgumentParser()
    parser.add_argument("--regenerate-sword", action="store_true",
                        help="Também regenera o frame 28 a partir da arte da espada.")
    if parser.parse_args().regenerate_sword:
        update_farming_sword_icon()
    update_farming_slime_icon()
    generate_combat_atlas()
    print(f"Farming.png frame {FRAME_SLIME} e {COMBAT_ATLAS.relative_to(ROOT)} gerados.")


if __name__ == "__main__":
    main()
