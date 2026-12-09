#!/usr/bin/env python3
"""Desenha os ícones originais de madeira e pedra no atlas de farming.

Os frames 0-25 são preservados. Os materiais ocupam as células 26 e 27, que
estavam reservadas no atlas 128x64 do 18B; 28-31 continuam reservadas.
O script é idempotente e usa somente Pillow, a mesma dependência dos demais
geradores de arte do projeto.
"""

from pathlib import Path

from PIL import Image
from art_policy import require_owner_art_authorization

ROOT = Path(__file__).resolve().parents[2]
ATLAS = ROOT / "src" / "CCChaos.Game" / "Content" / "Farming.png"
CELL = 16
FRAME_WOOD = 26
FRAME_STONE = 27

WOOD = {
    "d": (61, 36, 20, 255),
    "l": (157, 101, 49, 255),
    "m": (112, 68, 34, 255),
    "r": (214, 163, 92, 255),
}

STONE = {
    "d": (45, 49, 57, 255),
    "l": (112, 118, 128, 255),
    "h": (164, 170, 181, 255),
}

WOOD_PIXELS = [
    "................",
    "................",
    "................",
    "....dddddddd....",
    "...dllllllllmd..",
    "..dlrrlllllllmd.",
    "..drrrrllllllmd.",
    "..dlrrlllllllmd.",
    "...dllllllllmd..",
    "....dddddddd....",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
]

STONE_PIXELS = [
    "................",
    "................",
    "................",
    "......dddd......",
    "....ddllllldd...",
    "...dllllllllld..",
    "..dlllhhlllllld.",
    "..dllhhhhllllld.",
    "..dlllhhlllllld.",
    "...dllllllllld..",
    "....ddllllldd...",
    "......dddd......",
    "................",
    "................",
    "................",
    "................",
]


def draw_frame(image: Image.Image, frame: int, rows: list[str], palette: dict[str, tuple[int, int, int, int]]) -> None:
    if len(rows) != CELL or any(len(row) != CELL for row in rows):
        raise ValueError(f"O frame {frame} precisa ser uma matriz {CELL}x{CELL}.")
    column, row = frame % 8, frame // 8
    for y, line in enumerate(rows):
        for x, symbol in enumerate(line):
            if symbol == ".":
                continue
            image.putpixel((column * CELL + x, row * CELL + y), palette[symbol])


def main() -> None:
    require_owner_art_authorization("generate_farming_materials.py")
    image = Image.open(ATLAS).convert("RGBA")
    if image.size != (128, 64):
        raise ValueError(f"O atlas de farming deve medir 128x64, não {image.size}.")
    draw_frame(image, FRAME_WOOD, WOOD_PIXELS, WOOD)
    draw_frame(image, FRAME_STONE, STONE_PIXELS, STONE)
    image.save(ATLAS)
    print(f"Farming.png atualizado: frames {FRAME_WOOD} (madeira) e {FRAME_STONE} (pedra).")


if __name__ == "__main__":
    main()
