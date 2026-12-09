#!/usr/bin/env python3
"""Gera o conjunto visual original da Fase 26 da CCChaos.

Todos os desenhos são procedurais, determinísticos e criados para o projeto.
As dimensões e os contratos de retângulos dos atlases existentes são preservados.
Executar a partir da raiz do repositório:

    python3 scripts/art/generate_phase26_art.py
"""
from __future__ import annotations

import json
import math
from pathlib import Path

from PIL import Image, ImageDraw
from art_policy import require_owner_art_authorization

ROOT = Path(__file__).resolve().parents[2]
TEX = ROOT / "src" / "CCChaos.Game" / "Content" / "Textures"
CONTENT = ROOT / "src" / "CCChaos.Game" / "Content"
OUT = ROOT / "docs" / "art" / "26" / "previews"

# ---------------------------------------------------------------------------
# Paleta mestre. Sombras deslocadas para o azul/roxo, luz quente no topo/esquerda.
# ---------------------------------------------------------------------------
P = {
    "ink": (38, 31, 28, 255),
    "ink_soft": (55, 43, 37, 255),
    "outline_blue": (39, 43, 57, 255),
    "skin": (239, 181, 128, 255),
    "skin_light": (255, 208, 156, 255),
    "skin_shadow": (196, 128, 88, 255),
    "hair": (105, 63, 38, 255),
    "hair_light": (148, 92, 52, 255),
    "hair_shadow": (68, 42, 31, 255),
    "shirt": (63, 128, 74, 255),
    "shirt_light": (91, 163, 92, 255),
    "shirt_shadow": (42, 91, 58, 255),
    "pants": (52, 79, 128, 255),
    "pants_light": (73, 108, 161, 255),
    "pants_shadow": (34, 53, 94, 255),
    "boot": (91, 58, 40, 255),
    "boot_light": (125, 81, 52, 255),
    "gold": (230, 182, 78, 255),
    "gold_light": (255, 224, 139, 255),
    "gold_shadow": (171, 119, 47, 255),
    "wood": (139, 91, 54, 255),
    "wood_light": (181, 125, 75, 255),
    "wood_shadow": (94, 58, 39, 255),
    "wood_deep": (65, 42, 33, 255),
    "stone": (119, 119, 113, 255),
    "stone_light": (158, 157, 148, 255),
    "stone_shadow": (82, 82, 81, 255),
    "water_deep": (31, 78, 108, 255),
    "water": (42, 111, 139, 255),
    "water_light": (75, 154, 174, 255),
    "water_glint": (155, 224, 223, 255),
    "sand": (204, 181, 126, 255),
    "sand_light": (230, 208, 155, 255),
    "sand_shadow": (163, 139, 94, 255),
    "white": (250, 246, 228, 255),
    "transparent": (0, 0, 0, 0),
}

GRASS = {
    0: [(62, 105, 57, 255), (75, 124, 64, 255), (91, 145, 73, 255), (112, 166, 86, 255), (140, 190, 104, 255)],
    1: [(51, 103, 57, 255), (64, 126, 66, 255), (80, 150, 76, 255), (101, 174, 89, 255), (129, 198, 109, 255)],
    2: [(92, 99, 54, 255), (112, 117, 62, 255), (133, 135, 72, 255), (156, 153, 84, 255), (181, 174, 103, 255)],
    3: [(211, 226, 230, 255), (190, 209, 218, 255), (167, 188, 201, 255), (145, 167, 183, 255), (120, 143, 158, 255)],
}
DIRT = [(101, 68, 43, 255), (119, 82, 51, 255), (139, 99, 60, 255), (160, 118, 73, 255), (181, 139, 90, 255)]
PATH = [(119, 98, 70, 255), (141, 118, 86, 255), (163, 138, 102, 255), (185, 160, 122, 255), (207, 183, 144, 255)]
FETCH = 0


def rgba(hex_or_tuple):
    if isinstance(hex_or_tuple, tuple):
        return hex_or_tuple
    h = hex_or_tuple.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def px(im, x, y, col):
    if 0 <= x < im.width and 0 <= y < im.height:
        im.putpixel((x, y), col if len(col) == 4 else col + (255,))


def rect(im, x, y, w, h, col):
    d = ImageDraw.Draw(im)
    d.rectangle([x, y, x + w - 1, y + h - 1], fill=col)


def line(im, x0, y0, x1, y1, col, width=1):
    ImageDraw.Draw(im).line([x0, y0, x1, y1], fill=col, width=width)


def ellipse(im, x0, y0, x1, y1, col):
    ImageDraw.Draw(im).ellipse([x0, y0, x1, y1], fill=col)


def sprinkles(im, x, y, w, h, colors, seed, density=13):
    """Textura determinística em clusters, sem ruído de um pixel isolado."""
    for i in range(w * h // density):
        n = (i * 1103515245 + seed * 12345 + 7919) & 0x7FFFFFFF
        cx = x + n % w
        cy = y + (n // max(w, 1)) % h
        c = colors[(n // 97) % len(colors)]
        px(im, cx, cy, c)
        if (n // 11) % 4 == 0:
            px(im, cx + 1, cy, c)
        if (n // 17) % 5 == 0:
            px(im, cx, cy + 1, c)


def dither_band(im, x, y, w, h, c1, c2, phase=0):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            if (xx + yy + phase) % 4 == 0:
                px(im, xx, yy, c2)
            else:
                px(im, xx, yy, c1)


# ---------------------------------------------------------------------------
# Terreno
# ---------------------------------------------------------------------------
def grass_tile(im, tx, ty, season, variant):
    x, y = tx * 16, ty * 16
    pal = GRASS[season]
    # Todas as variantes compartilham a mesma base; só os detalhes mudam.
    # Isso evita o tabuleiro 16x16 que aparece quando cada tile tem valor próprio.
    base = pal[2]
    rect(im, x, y, 16, 16, base)
    # Manchas 2x2 muito discretas para quebrar a repetição sem criar ruído.
    specks = [(2, 3), (8, 1), (12, 6), (4, 10), (9, 13), (14, 11), (6, 6), (1, 14)]
    for i, (sx, sy) in enumerate(specks):
        if (variant + i) % 3 == 0:
            px(im, x + sx, y + sy, pal[1])
            px(im, x + sx + 1, y + sy, pal[1])
    # Tufos: três lâminas curtas, base escura e ponta iluminada.
    tufts = [
        (4, 5, 0), (11, 4, 1), (7, 11, 2), (13, 10, 0), (2, 13, 1),
        (5, 14, 2), (14, 2, 2), (9, 7, 1),
    ]
    for i, (bx, by, style) in enumerate(tufts):
        if (variant + i) % 3 != 0:
            continue
        px(im, x + bx, y + by, pal[0])
        px(im, x + bx, y + by - 1, pal[1])
        px(im, x + bx - 1, y + by, pal[0])
        px(im, x + bx + 1, y + by - 1, pal[3] if style != 1 else pal[2])
    if season != 3:
        flowers = [(4, 6, (244, 219, 121, 255)), (12, 9, (232, 156, 171, 255)), (8, 3, (212, 222, 236, 255))]
        for i, (fx, fy, fc) in enumerate(flowers):
            if variant == 3 + (i // 2) or (variant == 1 and i == 0):
                px(im, x + fx, y + fy, P["gold_light"] if i == 0 else fc)
                px(im, x + fx + 1, y + fy + 1, pal[0])
    if season == 3:
        # Geada em pequenos aglomerados, não em ruído uniforme.
        for i in range(9):
            n = variant * 31 + i * 17
            fx, fy = x + 1 + n % 14, y + 1 + (n // 5) % 14
            px(im, fx, fy, pal[3])
            px(im, fx + 1, fy, pal[4])
            if i % 3 == 0:
                px(im, fx, fy + 1, pal[2])


def dirt_tile(im, tx, ty, variant, wet=False):
    x, y = tx * 16, ty * 16
    pal = DIRT
    if wet:
        pal = [(63, 49, 39, 255), (76, 58, 43, 255), (91, 69, 49, 255), (108, 83, 58, 255), (129, 100, 69, 255)]
    rect(im, x, y, 16, 16, pal[2])
    # Sulcos horizontais para leitura imediata de solo agrícola.
    for row in range(2, 15, 4):
        dither_band(im, x + 1, y + row, 14, 2, pal[1], pal[0], row + variant)
        for xx in range(x + 2 + variant % 2, x + 15, 5):
            px(im, xx, y + row, pal[3])
    for i in range(5):
        n = variant * 19 + i * 31
        bx, by = x + 1 + n % 14, y + 1 + (n // 5) % 14
        px(im, bx, by, pal[4] if i % 2 else pal[0])


def path_tile(im, tx, ty, variant):
    x, y = tx * 16, ty * 16
    pal = PATH
    rect(im, x, y, 16, 16, pal[2])
    # Textura de terra batida em aglomerados, não em ruído de um pixel.
    for i in range(7):
        n = 90 + variant * 41 + i * 23
        sx, sy = x + n % 14, y + (n // 7) % 14
        px(im, sx, sy, pal[1])
        px(im, sx + 1, sy, pal[1])
        if i % 3 == 0:
            px(im, sx, sy + 1, pal[3])
    # Pedras achatadas e marcas de uso.
    stones = [(3, 4, 3, 2), (10, 8, 4, 2), (5, 12, 2, 2), (12, 2, 2, 1)]
    for i, (sx, sy, sw, sh) in enumerate(stones):
        if (i + variant) % 2 == 0:
            rect(im, x + sx, y + sy, sw, sh, pal[2])
            px(im, x + sx, y + sy, pal[4])
            px(im, x + sx, y + sy + sh - 1, pal[0])
    for i in range(3):
        px(im, x + 3 + i * 5, y + 14, pal[1])
        px(im, x + 4 + i * 5, y + 14, pal[0])


def water_tile(im, tx, ty, variant, deep=False):
    x, y = tx * 16, ty * 16
    base = (28, 79, 103, 255) if deep else P["water"]
    rect(im, x, y, 16, 16, base)
    # Profundidade em faixas horizontais amplas, com dithering de 1 px.
    if deep:
        dither_band(im, x, y, 16, 16, base, (24, 66, 90, 255), variant)
    for yy in (3, 8, 13):
        off = (variant * 3 + yy) % 5
        for xx in range(off, 16, 5):
            px(im, x + xx, y + yy, P["water_light"] if not deep else (54, 118, 141, 255))
            px(im, x + xx + 1, y + yy, P["water_light"] if not deep else (54, 118, 141, 255))
    glints = [(2, 5), (10, 2), (6, 11), (13, 9)]
    for i, (gx, gy) in enumerate(glints):
        if (i + variant) % 3 == 0:
            px(im, x + gx, y + gy, P["water_glint"])
            px(im, x + gx + 1, y + gy, P["water_glint"])
    if variant in (2, 5, 7) and not deep:
        for xx in range(2, 14, 3):
            px(im, x + xx, y + 7 + (xx + variant) % 2, P["water_light"])


def shore_tile(im, tx, ty, variant):
    x, y = tx * 16, ty * 16
    rect(im, x, y, 16, 16, P["sand"])
    # Areia úmida e pedrinhas, com pouca variação de valor.
    for i in range(16):
        n = variant * 53 + i * 29
        sx, sy = x + n % 16, y + (n // 7) % 16
        px(im, sx, sy, P["sand_light"] if i % 3 else P["sand_shadow"])
    for i in range(3):
        gx = x + 2 + (i * 5 + variant) % 12
        gy = y + 5 + (i * 4 + variant) % 9
        rect(im, gx, gy, 2, 1, P["sand_light"])
        px(im, gx, gy + 1, P["sand_shadow"])
    if variant % 2 == 0:
        # Linha de água/espuma na borda, sem faixa chapada.
        for xx in range(0, 16, 2):
            if (xx + variant) % 3:
                px(im, x + xx, y + 1, P["water_glint"])
                px(im, x + xx + 1, y + 1, P["water_light"])
            px(im, x + xx, y + 3, P["sand_shadow"])
    if variant in (3, 6):
        for cx, cy in [(5, 12), (11, 5)]:
            px(im, x + cx, y + cy, P["stone_light"])
            px(im, x + cx + 1, y + cy, P["stone"])
            px(im, x + cx, y + cy + 1, P["sand_shadow"])


def stone_tile(im, tx, ty, variant, moss=False):
    x, y = tx * 16, ty * 16
    # Borda de mata: musgo escuro, folhas e pequenos matacões.
    pal = GRASS[0]
    rect(im, x, y, 16, 16, pal[0])
    for i in range(18):
        n = variant * 47 + i * 29
        bx, by = x + n % 16, y + (n // 7) % 16
        px(im, bx, by, pal[1] if i % 3 else pal[2])
    stones = [(3, 3, 5, 4), (9, 8, 4, 3), (2, 11, 3, 3)]
    for i, (bx, by, bw, bh) in enumerate(stones):
        if (i + variant) % 2:
            continue
        sx, sy = x + bx, y + by
        rect(im, sx, sy, bw, bh, (78, 82, 66, 255))
        rect(im, sx, sy, bw - 1, bh - 1, (112, 115, 94, 255))
        rect(im, sx, sy, bw - 2, 1, (150, 150, 122, 255))
        px(im, sx + bw - 1, sy + bh - 1, (58, 66, 52, 255))
    for mx, my in ((6, 1), (13, 5), (7, 9), (12, 13), (1, 7)):
        px(im, x + mx, y + my, pal[2])
        px(im, x + mx + 1, y + my, pal[3])
    if variant % 3 == 0:
        px(im, x + 4, y + 6, (193, 118, 66, 255))
        px(im, x + 5, y + 6, (160, 91, 54, 255))


def decor_tile(im, tx, ty, variant):
    x, y = tx * 16, ty * 16
    v = variant % 16
    if v == 0:
        # Tufo alto.
        for ox, oy in [(5, 8), (7, 6), (9, 8), (6, 11), (10, 11)]:
            line(im, x + ox, y + oy, x + ox - 2, y + oy - 5, GRASS[0][3])
            px(im, x + ox - 2, y + oy - 6, GRASS[0][4])
    elif v == 1:
        # Flores amarelas.
        for fx, fy in [(4, 9), (8, 5), (11, 11)]:
            line(im, x + fx, y + fy, x + fx, y + fy + 4, GRASS[0][1])
            px(im, x + fx, y + fy - 1, P["white"])
            for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1)]:
                px(im, x + fx + dx, y + fy + dy, P["gold_light"])
            px(im, x + fx, y + fy, P["gold"])
    elif v == 2:
        # Flores rosadas.
        for fx, fy in [(5, 7), (10, 10)]:
            line(im, x + fx, y + fy, x + fx, y + fy + 5, GRASS[0][1])
            for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1)]:
                px(im, x + fx + dx, y + fy + dy, (235, 159, 167, 255))
            px(im, x + fx, y + fy, P["gold_light"])
    elif v in (3, 4):
        # Pedras soltas.
        for i, (sx, sy, sw) in enumerate([(3, 6, 4), (9, 10, 3), (6, 12, 2)]):
            rect(im, x + sx, y + sy, sw, 2, P["stone"])
            px(im, x + sx, y + sy, P["stone_light"])
            px(im, x + sx + sw - 1, y + sy + 1, P["stone_shadow"])
    elif v == 5:
        # Cogumelo.
        rect(im, x + 7, y + 8, 2, 4, P["white"])
        ellipse(im, x + 4, y + 4, x + 11, y + 8, (188, 77, 65, 255))
        px(im, x + 6, y + 5, P["white"])
        px(im, x + 9, y + 6, P["white"])
    elif v == 6:
        # Arbusto pequeno.
        ellipse(im, x + 2, y + 6, x + 13, y + 14, GRASS[0][0])
        ellipse(im, x + 4, y + 5, x + 11, y + 11, GRASS[0][2])
        px(im, x + 6, y + 7, GRASS[0][4])
        px(im, x + 9, y + 6, GRASS[0][4])
    elif v == 7:
        # Folhas secas.
        for lx, ly in [(3, 5), (10, 9), (6, 12)]:
            px(im, x + lx, y + ly, P["wood_light"])
            px(im, x + lx + 1, y + ly, P["gold_shadow"])
            px(im, x + lx, y + ly + 1, P["wood_shadow"])
    elif v == 8:
        # Graveto.
        line(im, x + 3, y + 12, x + 12, y + 5, P["wood_shadow"])
        line(im, x + 8, y + 8, x + 12, y + 9, P["wood"])
        px(im, x + 12, y + 4, P["wood_light"])
    elif v == 9:
        # Trevo.
        for dx, dy in [(-2, 0), (2, 0), (0, -2), (0, 2)]:
            ellipse(im, x + 7 + dx, y + 8 + dy, x + 9 + dx, y + 10 + dy, GRASS[1][3])
    elif v == 10:
        # Moita de flores azuis.
        ellipse(im, x + 3, y + 8, x + 13, y + 14, GRASS[0][1])
        for fx, fy in [(5, 5), (8, 4), (11, 6)]:
            px(im, x + fx, y + fy, (151, 184, 228, 255))
            px(im, x + fx + 1, y + fy, (198, 219, 244, 255))
    elif v == 11:
        # Cogumelos pequenos.
        for mx, my in [(4, 9), (10, 6)]:
            px(im, x + mx, y + my, P["white"])
            ellipse(im, x + mx - 2, y + my - 2, x + mx + 2, y + my, P["gold"])
    elif v == 12:
        # Grama alta dourada.
        for ox in (3, 6, 9, 12):
            line(im, x + ox, y + 14, x + ox - 2, y + 4, GRASS[0][3])
            px(im, x + ox - 3, y + 3, GRASS[0][4])
    elif v == 13:
        # Seixo grande.
        ellipse(im, x + 4, y + 7, x + 12, y + 13, P["stone"])
        ellipse(im, x + 5, y + 8, x + 10, y + 11, P["stone_light"])
        px(im, x + 4, y + 12, P["stone_shadow"])
    elif v == 14:
        # Trepadeira baixa.
        for i in range(5):
            px(im, x + 3 + i * 2, y + 13 - (i % 2), GRASS[0][2])
            px(im, x + 4 + i * 2, y + 12 - (i % 2), GRASS[0][4])
    else:
        # Cogumelo branco e folhas.
        ellipse(im, x + 5, y + 6, x + 11, y + 11, P["white"])
        px(im, x + 8, y + 11, P["sand_shadow"])
        px(im, x + 7, y + 12, P["white"])


def make_farm_terrain(season: int) -> Image.Image:
    im = new(128, 128)
    # A posição de cada tile é derivada do índice local no atlas 8x8.
    for i in range(6):
        grass_tile(im, i % 8, i // 8, season, i)
    for i in range(6, 12):
        dirt_tile(im, i % 8, i // 8, i - 6)
    for i in range(12, 16):
        path_tile(im, i % 8, i // 8, i - 12)
    for i in range(16, 24):
        water_tile(im, i % 8, i // 8, i - 16, deep=(i - 16) >= 4)
    for i in range(24, 32):
        shore_tile(im, i % 8, i // 8, i - 24)
    for i in range(32, 40):
        stone_tile(im, i % 8, i // 8, i - 32, moss=i in (33, 34, 38))
    for i in range(40, 64):
        decor_tile(im, i % 8, i // 8, i - 40)
    if season == 3:
        for y in range(0, 32):
            for x in range(0, 128):
                c = im.getpixel((x, y))
                if c[3] and (x + y) % 23 == 0:
                    im.putpixel((x, y), GRASS[3][4])
    return im


def make_farmhouse_terrain():
    im = new(128, 128)
    # 0..5 assoalho: tábuas largas de carvalho, veios e nós discretos.
    for i in range(6):
        x, y = (i % 8) * 16, (i // 8) * 16
        rect(im, x, y, 16, 16, (155, 108, 70, 255))
        for row in range(0, 16, 6):
            rect(im, x, y + row, 16, 1, (104, 70, 49, 255))
            rect(im, x, y + row + 1, 16, 1, (181, 130, 84, 255))
            px(im, x + (i * 7 + row) % 14, y + row + 2, (191, 142, 93, 255))
            py = y + row + 4
            px(im, x + (i * 5 + row) % 15, py, (127, 84, 55, 255))
        line(im, x, y, x, y + 15, (112, 75, 51, 255))
        if i % 2 == 0:
            px(im, x + 3, y + 5, (94, 62, 44, 255))
            px(im, x + 4, y + 5, (184, 132, 84, 255))
        px(im, x + 1, y + 1, (198, 148, 99, 255))
    # 6..9 tapete: lã vermelha com motivo geométrico contínuo e bordas suaves.
    rug = [(116, 55, 48, 255), (145, 70, 56, 255), (183, 112, 76, 255), (224, 185, 124, 255)]
    for i in range(6, 10):
        x, y = (i % 8) * 16, (i // 8) * 16
        v = i - 6
        rect(im, x, y, 16, 16, rug[0])
        for row in range(0, 16, 4):
            rect(im, x, y + row, 16, 1, rug[1])
            px(im, x + (v * 3 + row) % 15, y + row + 2, rug[1])
        # Losangos pequenos, alinhados ao centro de cada célula.
        for cx, cy in ((4, 4), (12, 12)):
            px(im, x + cx, y + cy, rug[3])
            px(im, x + cx - 1, y + cy, rug[2])
            px(im, x + cx + 1, y + cy, rug[2])
            px(im, x + cx, y + cy - 1, rug[2])
            px(im, x + cx, y + cy + 1, rug[1])
        # Fio transversal que se repete sem virar grade de alto contraste.
        rect(im, x, y + 7, 16, 1, rug[1])
        if v in (0, 3):
            line(im, x + 1, y + 1, x + 14, y + 14, rug[1])
    # 10..13 limiar da porta: assoalho contínuo, tapete de entrada e sombra.
    for i in range(10, 14):
        x, y = (i % 8) * 16, (i // 8) * 16
        rect(im, x, y, 16, 16, (141, 96, 62, 255))
        for row in range(0, 16, 6):
            rect(im, x, y + row, 16, 1, (104, 70, 49, 255))
            px(im, x + (i * 5 + row) % 15, y + row + 2, (181, 130, 84, 255))
        rect(im, x + 2, y + 2, 12, 12, (112, 64, 53, 255))
        rect(im, x + 3, y + 3, 10, 10, (145, 86, 65, 255))
        for k in range(2):
            rect(im, x + 5 + k * 5, y + 5, 3, 6, (184, 137, 89, 255))
        rect(im, x + 6, y + 12, 4, 1, (86, 50, 43, 255))
        rect(im, x, y, 16, 1, (88, 58, 42, 255))
        rect(im, x, y, 1, 16, (88, 58, 42, 255))
        rect(im, x + 15, y, 1, 16, (88, 58, 42, 255))
    for i in range(14, 22):
        x, y = (i % 8) * 16, (i // 8) * 16
        v = i - 14
        rect(im, x, y, 16, 16, (207, 172, 120, 255))
        # Papel de parede discreto, com pequenos losangos em tom quente.
        for wx, wy in ((3, 2), (11, 2), (7, 5), (3, 8), (11, 8)):
            px(im, x + wx, y + wy, (190, 152, 102, 255))
            px(im, x + wx - 1, y + wy, (218, 183, 134, 255))
        # Rodapé de madeira e faixa de sombra sob o lambri.
        rect(im, x, y + 10, 16, 6, (121, 80, 50, 255))
        rect(im, x, y + 9, 16, 1, (78, 51, 38, 255))
        rect(im, x, y + 13, 16, 1, (98, 63, 42, 255))
        for k in range(3):
            px(im, x + 2 + k * 5, y + 12, (154, 104, 63, 255))
            px(im, x + 3 + k * 5, y + 12, (143, 93, 57, 255))
        rect(im, x, y, 16, 1, (241, 205, 146, 255))
        if v % 2 == 0:
            px(im, x + 2, y + 3, (188, 144, 94, 255))
            px(im, x + 3, y + 3, (188, 144, 94, 255))
    for i in range(22, 30):
        x, y = (i % 8) * 16, (i // 8) * 16
        v = i - 22
        rect(im, x, y, 16, 16, (115, 75, 48, 255))
        rect(im, x + 2, y + 2, 12, 12, (80, 139, 163, 255))
        for k in range(3):
            rect(im, x + 3, y + 3 + k * 4, 10, 1, (150, 207, 214, 255))
        line(im, x + 7, y + 2, x + 7, y + 13, (98, 62, 42, 255))
        line(im, x + 2, y + 7, x + 13, y + 7, (98, 62, 42, 255))
        rect(im, x + 1, y + 14, 14, 2, (55, 37, 31, 255))
        if v % 3 == 0:
            rect(im, x + 1, y + 1, 3, 12, (218, 186, 135, 255))
    # 30..62 piso com detalhes.
    for i in range(30, 63):
        x, y = (i % 8) * 16, (i // 8) * 16
        rect(im, x, y, 16, 16, (156, 106, 65, 255))
        for row in range(0, 16, 5):
            rect(im, x, y + row, 16, 1, (112, 73, 49, 255))
        line(im, x + (i * 5) % 16, y, x + (i * 5) % 16, y + 15, (130, 87, 55, 255))
        if i % 7 == 0:
            px(im, x + 4, y + 7, (192, 143, 90, 255))
            px(im, x + 5, y + 7, (192, 143, 90, 255))
    # 63 invisível sólido.
    return im


def tree(im, ox, oy, variant, season):
    """Árvore 48x64: copa em camadas, tronco com casca e raízes."""
    palettes = {
        0: [(39, 73, 43, 255), (55, 99, 48, 255), (76, 128, 59, 255), (105, 161, 76, 255), (146, 194, 98, 255), (231, 174, 200, 255)],
        1: [(31, 72, 43, 255), (45, 98, 49, 255), (62, 125, 59, 255), (88, 156, 74, 255), (127, 188, 95, 255), (240, 199, 112, 255)],
        2: [(77, 63, 37, 255), (104, 82, 41, 255), (134, 102, 44, 255), (166, 129, 52, 255), (203, 162, 77, 255), (190, 73, 47, 255)],
        3: [(83, 93, 101, 255), (111, 123, 130, 255), (144, 157, 164, 255), (181, 195, 201, 255), (224, 235, 240, 255), (244, 249, 251, 255)],
    }
    c = palettes[season]
    layouts = [
        [(13, 19, 10, 8), (25, 12, 11, 9), (37, 21, 8, 7), (18, 30, 9, 7), (31, 31, 8, 7)],
        [(24, 10, 9, 8), (14, 18, 8, 8), (34, 18, 8, 8), (19, 27, 9, 8), (30, 29, 8, 7)],
        [(10, 24, 8, 8), (20, 14, 10, 9), (34, 16, 8, 8), (39, 27, 7, 7), (24, 29, 10, 8)],
    ]
    # Tronco e galhos aparecem por baixo da copa.
    branch = (83, 52, 35, 255)
    if season == 3:
        branch = (88, 70, 58, 255)
    trunk_x = ox + 20 + (1 if variant == 2 else 0)
    rect(im, trunk_x, oy + 32, 9, 29, (71, 45, 33, 255))
    rect(im, trunk_x + 2, oy + 32, 3, 27, (105, 68, 43, 255))
    line(im, trunk_x + 6, oy + 34, trunk_x + 6, oy + 59, (53, 35, 29, 255))
    line(im, trunk_x + 1, oy + 42, trunk_x + 1, oy + 49, (139, 92, 55, 255))
    line(im, trunk_x + 7, oy + 38, trunk_x + 10, oy + 46, (53, 35, 29, 255))
    rect(im, trunk_x - 3, oy + 58, 15, 4, (63, 42, 31, 255))
    px(im, trunk_x - 4, oy + 61, (63, 42, 31, 255))
    px(im, trunk_x + 10, oy + 61, (63, 42, 31, 255))
    # Galhos que atravessam a copa, visíveis nos vãos.
    line(im, trunk_x + 4, oy + 34, ox + 13, oy + 22, branch, 2)
    line(im, trunk_x + 6, oy + 32, ox + 34, oy + 20, branch, 2)
    line(im, trunk_x + 5, oy + 30, ox + 25, oy + 10, branch, 1)
    for cx, cy, rx, ry in layouts[variant]:
        # Massa escura que define a silhueta recortada.
        ellipse(im, ox + cx - rx - 1, oy + cy - ry - 1, ox + cx + rx + 1, oy + cy + ry + 1, c[0])
        ellipse(im, ox + cx - rx, oy + cy - ry, ox + cx + rx - 2, oy + cy + ry - 2, c[2])
        ellipse(im, ox + cx - rx + 3, oy + cy - ry + 2, ox + cx + rx - 5, oy + cy + ry - 6, c[3])
    # Manchas de folhas e brilho, agrupadas em pequenos tufos.
    highlights = [(17, 16), (27, 8), (36, 19), (14, 27), (30, 25), (22, 22)]
    for hx, hy in highlights:
        px(im, ox + hx, oy + hy, c[4])
        px(im, ox + hx + 1, oy + hy, c[4])
        if (hx + hy) % 2:
            px(im, ox + hx, oy + hy + 1, c[3])
    # Tufos extras quebram o contorno elíptico e criam uma silhueta de copa.
    edge = [(6, 17, 5, 4), (9, 9, 4, 4), (39, 12, 4, 5), (43, 22, 3, 5),
            (8, 31, 4, 3), (24, 37, 5, 3), (35, 34, 4, 3), (20, 4, 4, 3)]
    for i, (ex, ey, ew, eh) in enumerate(edge):
        clump = c[1] if i % 3 == 0 else c[2]
        ellipse(im, ox + ex - ew, oy + ey - eh, ox + ex + ew, oy + ey + eh, clump)
        px(im, ox + ex - 2, oy + ey - 2, c[3])
        px(im, ox + ex - 1, oy + ey - 2, c[4] if i % 2 else c[3])
    # Vãos pequenos entre galhos: a copa não é um disco fechado.
    for gx, gy in ((19, 18), (29, 16), (26, 28), (34, 27), (13, 23)):
        if (gx + gy + variant) % 3:
            px(im, ox + gx, oy + gy, c[0])
        if (gx + gy + variant) % 5 == 0:
            im.putpixel((ox + gx + 1, oy + gy), (0, 0, 0, 0))
    for i in range(16):
        n = i * 67 + variant * 41 + season * 19
        lx = 6 + n % 36
        ly = 4 + (n // 7) % 31
        if season == 3:
            col = c[0] if i % 3 == 0 else c[4]
        else:
            col = c[0] if i % 4 == 0 else c[1]
        if im.getpixel((ox + lx, oy + ly))[3] and im.getpixel((ox + lx, oy + ly)) != (0, 0, 0, 0):
            px(im, ox + lx, oy + ly, col)
    # Copa de neve por cima das massas, mantendo galhos visíveis.
    if season == 3:
        for cx, cy, rx, ry in layouts[variant]:
            ellipse(im, ox + cx - rx + 2, oy + cy - ry + 1, ox + cx + rx - 3, oy + cy - 2, c[4])
            for i in range(4):
                px(im, ox + cx - rx + 4 + i * 3, oy + cy - ry + 3, c[5])
    # Floração/frutos por estação.
    if variant == 2:
        fruit = None
        if season == 0:
            fruit = (244, 207, 220, 255)
        elif season == 1:
            fruit = (213, 112, 64, 255)
        elif season == 2:
            fruit = (188, 62, 46, 255)
        if fruit:
            for fx, fy in [(13, 24), (23, 17), (32, 27), (38, 22), (27, 34)]:
                px(im, ox + fx, oy + fy, fruit)
                px(im, ox + fx + 1, oy + fy, (248, 198, 142, 255) if season else fruit)
                px(im, ox + fx, oy + fy + 1, (126, 55, 42, 255))


def rock(im, ox, oy, variant):
    # Sombra de contato.
    ellipse(im, ox + 3, oy + 23, ox + 30, oy + 31, (59, 52, 45, 120))
    ellipse(im, ox + 4, oy + 10, ox + 28, oy + 27, (78, 78, 75, 255))
    ellipse(im, ox + 6, oy + 7, ox + 25, oy + 23, (125, 126, 120, 255))
    if variant % 2 == 0:
        ellipse(im, ox + 8, oy + 8, ox + 23, oy + 20, (161, 161, 151, 255))
        ellipse(im, ox + 10, oy + 9, ox + 19, oy + 15, (190, 188, 173, 255))
        line(im, ox + 16, oy + 16, ox + 22, oy + 22, (91, 91, 87, 255), 2)
    else:
        ellipse(im, ox + 7, oy + 13, ox + 21, oy + 21, (151, 151, 141, 255))
        ellipse(im, ox + 10, oy + 8, ox + 20, oy + 15, (174, 173, 160, 255))
        line(im, ox + 11, oy + 12, ox + 16, oy + 22, (82, 82, 80, 255), 2)
    # Musgo e fissuras.
    for mx, my in [(7, 18), (9, 19), (24, 20), (25, 19), (21, 24)]:
        px(im, ox + mx, oy + my, (82, 113, 63, 255))
    px(im, ox + 18, oy + 22, (58, 57, 55, 255))
    px(im, ox + 19, oy + 23, (58, 57, 55, 255))


def make_farm_props(season):
    im = new(256, 128)
    for v in range(3):
        tree(im, v * 48, 0, v, season)
    rock(im, 144, 0, 0)
    rock(im, 176, 0, 1)
    # Arbustos floridos 32x32.
    for v in range(2):
        ox, oy = 208 + v * 32, 0
        ellipse(im, ox + 2, oy + 12, ox + 29, oy + 31, GRASS[season][0])
        ellipse(im, ox + 4, oy + 9, ox + 26, oy + 25, GRASS[season][2])
        for i in range(6):
            px(im, ox + 6 + (i * 7) % 20, oy + 8 + (i * 5) % 13, (235, 163, 177, 255) if i % 2 else P["white"])
    # Flores, grama e pedras na metade inferior.
    for i in range(32):
        ox, oy = (i % 8) * 32, 32 + (i // 8) * 32
        if oy >= 128:
            continue
        for j in range(3):
            gx = ox + 5 + (i * 7 + j * 9) % 22
            gy = oy + 8 + (i + j * 5) % 20
            line(im, gx, gy, gx - 1, gy - 5, GRASS[season][3])
            px(im, gx - 1, gy - 6, GRASS[season][4])
        if i % 4 == 0:
            for fx, fy in [(ox + 10, oy + 12), (ox + 20, oy + 19)]:
                px(im, fx, fy, P["gold_light"])
                px(im, fx + 1, fy, (237, 170, 101, 255))
                px(im, fx, fy + 1, P["gold"])
    # Cerca de madeira modular no canto inferior.
    # local 64.. (row 4) is not used; keep transparent-ish.
    return im


# ---------------------------------------------------------------------------
# Props e casa
# ---------------------------------------------------------------------------
def make_props():
    im = new(256, 160)
    # Árvore antiga 16x48 (usada fora da fazenda).
    tree_old = new(48, 64)
    tree(tree_old, 0, 0, 0, 0)
    # Recorte central de 16 px, mantendo o contrato 16x48 de props.json.
    im.alpha_composite(tree_old.crop((16, 8, 32, 56)), (0, 0))
    # Cama 48x16
    ox, oy = 16, 0
    rect(im, ox, oy + 3, 48, 13, P["wood_deep"])
    rect(im, ox + 1, oy + 4, 46, 10, (196, 147, 99, 255))
    rect(im, ox + 1, oy + 3, 9, 13, (132, 81, 57, 255))
    rect(im, ox + 10, oy + 4, 22, 10, (230, 223, 201, 255))
    rect(im, ox + 10, oy + 4, 22, 3, (248, 244, 224, 255))
    rect(im, ox + 32, oy + 4, 15, 10, (151, 73, 89, 255))
    rect(im, ox + 32, oy + 5, 15, 2, (193, 107, 116, 255))
    for i in range(4):
        px(im, ox + 3 + i * 3, oy + 8, (151, 104, 68, 255))
    # Placa 16x16
    ox, oy = 32, 16
    rect(im, ox + 3, oy + 8, 2, 7, P["wood_shadow"])
    rect(im, ox + 1, oy + 2, 14, 8, P["wood"])
    rect(im, ox + 2, oy + 3, 12, 5, (194, 139, 83, 255))
    for i in range(3):
        rect(im, ox + 3, oy + 4 + i * 2, 10, 1, (111, 72, 49, 255))
    # Baú 16x16
    ox, oy = 48, 16
    rect(im, ox + 1, oy + 5, 14, 10, (105, 63, 37, 255))
    rect(im, ox + 2, oy + 6, 12, 4, (153, 94, 47, 255))
    rect(im, ox + 2, oy + 10, 12, 4, (133, 78, 40, 255))
    rect(im, ox + 6, oy + 9, 4, 3, P["gold"])
    px(im, ox + 7, oy + 10, P["gold_light"])
    for bx in (3, 12):
        rect(im, ox + bx, oy + 6, 1, 8, (78, 48, 34, 255))
    # Casa 96x112
    house(im, 64, 0)
    # Mesa 32x16
    ox, oy = 0, 64
    rect(im, ox + 1, oy + 3, 30, 3, P["wood_light"])
    rect(im, ox + 2, oy + 6, 28, 6, (142, 91, 55, 255))
    for i in range(3):
        rect(im, ox + 4, oy + 6 + i * 2, 24, 1, (106, 67, 43, 255))
    rect(im, ox + 3, oy + 12, 3, 4, P["wood_deep"])
    rect(im, ox + 26, oy + 12, 3, 4, P["wood_deep"])
    # Cadeira 16x16
    ox, oy = 32, 64
    rect(im, ox + 3, oy + 1, 9, 8, P["wood"])
    rect(im, ox + 4, oy + 2, 7, 5, P["wood_light"])
    rect(im, ox + 3, oy + 8, 10, 4, (154, 101, 59, 255))
    rect(im, ox + 4, oy + 12, 2, 3, P["wood_deep"])
    rect(im, ox + 10, oy + 12, 2, 3, P["wood_deep"])
    # Planta 16x32
    ox, oy = 48, 48
    rect(im, ox + 4, oy + 22, 9, 8, (163, 92, 55, 255))
    rect(im, ox + 5, oy + 21, 7, 3, (208, 128, 78, 255))
    for i in range(6):
        dx = [-4, 3, -3, 4, -1, 1][i]
        line(im, ox + 8, oy + 21, ox + 8 + dx, oy + 8 + (i % 3) * 3, (56, 115, 55, 255))
        ellipse(im, ox + 5 + dx, oy + 6 + (i % 3) * 3, ox + 11 + dx, oy + 12 + (i % 3) * 3, (83, 153, 73, 255))
    # Rack de ferramentas 32x16
    ox, oy = 0, 112
    rect(im, ox + 1, oy + 10, 30, 3, P["wood_shadow"])
    for i, (tool, tx) in enumerate([("axe", 4), ("hoe", 13), ("pick", 22)]):
        rect(im, ox + tx + 3, oy + 2, 2, 9, P["wood_light"])
        if tool == "axe":
            rect(im, ox + tx, oy + 1, 8, 4, P["stone_light"])
            px(im, ox + tx, oy + 3, P["stone_shadow"])
        elif tool == "hoe":
            rect(im, ox + tx + 1, oy + 1, 7, 2, P["stone_light"])
        else:
            rect(im, ox + tx, oy + 1, 9, 2, P["stone_light"])
    rect(im, ox + 1, oy + 13, 30, 2, (94, 58, 39, 255))
    # Cerca 16x16
    ox, oy = 16, 16
    # provided by fence drawing below; clear previous sign area? sign is 32,16
    fence(im, ox, oy)
    return im


def fence(im, ox, oy):
    rect(im, ox + 2, oy + 4, 2, 11, P["wood_shadow"])
    rect(im, ox + 11, oy + 4, 2, 11, P["wood_shadow"])
    rect(im, ox + 1, oy + 6, 14, 2, P["wood_light"])
    rect(im, ox + 1, oy + 10, 14, 2, P["wood"])
    px(im, ox + 2, oy + 5, (179, 125, 78, 255))
    px(im, ox + 11, oy + 5, (179, 125, 78, 255))


def house(im, ox, oy):
    # Sombra e fundação
    rect(im, ox + 3, oy + 96, 90, 14, (58, 47, 40, 70))
    rect(im, ox + 4, oy + 88, 88, 20, (102, 98, 89, 255))
    for i in range(5):
        rect(im, ox + 6 + i * 17, oy + 90 + (i % 2) * 4, 13, 7, (132, 127, 114, 255))
        rect(im, ox + 7 + i * 17, oy + 91 + (i % 2) * 4, 11, 2, (158, 151, 135, 255))
    # Parede de madeira/tinta clara
    rect(im, ox + 6, oy + 40, 84, 52, (224, 194, 143, 255))
    rect(im, ox + 7, oy + 41, 82, 3, (240, 214, 166, 255))
    for i in range(0, 84, 12):
        rect(im, ox + 7 + i, oy + 46, 9, 40, (210, 178, 128, 255))
        rect(im, ox + 7 + i, oy + 46, 1, 40, (189, 153, 108, 255))
    # Vigas
    for vx in (8, 82):
        rect(im, ox + vx, oy + 41, 6, 49, (122, 79, 50, 255))
        rect(im, ox + vx + 1, oy + 42, 2, 47, (157, 104, 63, 255))
    rect(im, ox + 7, oy + 81, 82, 4, (114, 72, 46, 255))
    # Telhado em camadas, beiral amplo
    rect(im, ox + 2, oy + 36, 92, 6, (81, 52, 39, 255))
    for row in range(7):
        y = oy + 6 + row * 5
        inset = row * 3
        rect(im, ox + 4 + inset, y, 88 - inset * 2, 6, (155, 72, 49, 255) if row % 2 == 0 else (137, 59, 45, 255))
        for i in range(6):
            sx = ox + 8 + inset + i * 14
            if sx + 12 < ox + 92 - inset:
                rect(im, sx, y + 1, 12, 3, (181, 91, 60, 255) if row % 2 == 0 else (159, 75, 52, 255))
                px(im, sx + 1, y + 1, (211, 125, 80, 255))
        rect(im, ox + 4 + inset, y + 5, 88 - inset * 2, 1, (92, 51, 39, 255))
    # Cumeeira
    rect(im, ox + 32, oy + 2, 32, 5, (104, 55, 42, 255))
    rect(im, ox + 36, oy + 3, 24, 2, (178, 107, 69, 255))
    # Chaminé
    rect(im, ox + 72, oy + 1, 9, 24, (113, 83, 68, 255))
    rect(im, ox + 71, oy + 1, 11, 3, (79, 58, 51, 255))
    for i in range(3):
        px(im, ox + 73 + i * 2, oy + 7, (147, 111, 91, 255))
    # Janelas com caixilho e floreiras
    for wx in (16, 62):
        wy = oy + 51
        rect(im, ox + wx - 2, wy - 2, 22, 20, (94, 60, 42, 255))
        rect(im, ox + wx, wy, 18, 16, (76, 134, 159, 255))
        rect(im, ox + wx + 1, wy + 1, 7, 6, (146, 200, 210, 255))
        rect(im, ox + wx + 10, wy + 1, 7, 6, (118, 177, 195, 255))
        rect(im, ox + wx, wy + 7, 18, 2, (87, 58, 42, 255))
        rect(im, ox + wx + 7, wy + 1, 2, 14, (87, 58, 42, 255))
        rect(im, ox + wx - 2, wy + 15, 22, 5, (119, 76, 47, 255))
        for fx in range(0, 18, 4):
            px(im, ox + wx + fx, wy + 15, (233, 154, 165, 255))
            px(im, ox + wx + fx + 1, wy + 14, (104, 169, 83, 255))
    # Porta central, alinhada ao portal (local x 32..64, y 88..111)
    rect(im, ox + 33, oy + 86, 30, 26, (86, 55, 40, 255))
    rect(im, ox + 36, oy + 89, 24, 23, (125, 72, 45, 255))
    for i in range(4):
        rect(im, ox + 34 + i * 7, oy + 90, 6, 20, (145, 86, 51, 255))
        rect(im, ox + 35 + i * 7, oy + 91, 2, 18, (169, 106, 61, 255))
    rect(im, ox + 35, oy + 99, 26, 2, (96, 57, 39, 255))
    px(im, ox + 56, oy + 100, P["gold_light"])
    px(im, ox + 57, oy + 101, P["gold"])
    rect(im, ox + 30, oy + 85, 36, 3, (72, 47, 37, 255))
    # Degrau de pedra
    rect(im, ox + 31, oy + 108, 34, 3, (144, 139, 125, 255))
    # Trepadeira e vasos
    for i in range(5):
        px(im, ox + 10 + (i % 2), oy + 44 + i * 6, (83, 145, 70, 255))
        px(im, ox + 9 + (i % 2), oy + 43 + i * 6, (111, 168, 83, 255))
    for px0 in (10, 78):
        rect(im, ox + px0, oy + 78, 8, 5, (153, 94, 57, 255))
        ellipse(im, ox + px0 - 1, oy + 71, ox + px0 + 8, oy + 79, (79, 137, 66, 255))
        px(im, ox + px0 + 2, oy + 73, (232, 169, 181, 255))


# ---------------------------------------------------------------------------
# Personagem, NPC e poses
# ---------------------------------------------------------------------------
def player_frame(direction: str, step: int, palette=None, npc=False):
    """Protagonista 16x16, pés em y=15, leitura forte a 1x."""
    pal = palette or P
    if npc:
        hair, hair_l, hair_s = (177, 174, 158, 255), (215, 212, 194, 255), (111, 112, 105, 255)
        shirt, shirt_l, shirt_s = (178, 133, 61, 255), (207, 166, 89, 255), (128, 88, 47, 255)
        pants, pants_l = (104, 92, 74, 255), (133, 118, 92, 255)
        hat = True
    else:
        hair, hair_l, hair_s = pal["hair"], pal["hair_light"], pal["hair_shadow"]
        shirt, shirt_l, shirt_s = pal["shirt"], pal["shirt_light"], pal["shirt_shadow"]
        pants, pants_l = pal["pants"], pal["pants_light"]
        hat = False
    im = new(16, 16)
    ink = pal["ink_soft"]
    skin, skin_l, skin_s = pal["skin"], pal["skin_light"], pal["skin_shadow"]
    boot, boot_l = pal["boot"], pal["boot_light"]
    stride = 1 if step > 0 else -1 if step < 0 else 0

    # Pernas primeiro, para o tronco cobrir a articulação.
    if direction in ("left", "right"):
        rect(im, 7, 12, 3, 3, ink)
        rect(im, 8, 12, 2, 3, pants)
        rect(im, 6 + stride, 13, 4, 2, ink)
        rect(im, 7 + stride, 13, 3, 1, boot)
        px(im, 9 + stride, 14, boot_l)
        px(im, 6, 14, boot)
    else:
        rect(im, 4, 12, 3, 3, ink)
        rect(im, 9, 12, 3, 3, ink)
        rect(im, 5, 12, 2, 3, pants)
        rect(im, 9, 12, 2, 3, pants)
        rect(im, 4 + (1 if step > 0 else 0), 14, 3, 2, ink)
        rect(im, 9 - (1 if step < 0 else 0), 14, 3, 2, ink)
        rect(im, 5 + (1 if step > 0 else 0), 14, 2, 1, boot)
        rect(im, 10 - (1 if step < 0 else 0), 14, 2, 1, boot_l)
        px(im, 6 + (1 if step > 0 else 0), 15, boot)
        px(im, 10 - (1 if step < 0 else 0), 15, boot)

    # Tronco com contorno, sombra lateral e gola.
    rect(im, 3, 8, 10, 5, ink)
    rect(im, 4, 8, 8, 4, shirt)
    rect(im, 4, 8, 7, 1, shirt_l)
    rect(im, 4, 11, 8, 1, shirt_s)
    rect(im, 5, 9, 1, 2, shirt_l)
    rect(im, 10, 9, 1, 2, shirt_s)
    # Mangas curtas e mãos.
    if direction == "right":
        rect(im, 12, 9, 2, 3, ink)
        rect(im, 12, 9, 1, 2, shirt_l)
        px(im, 13, 11, skin)
        rect(im, 2, 9, 2, 3, shirt_s)
        px(im, 2, 11, skin_s)
    elif direction == "left":
        rect(im, 2, 9, 2, 3, ink)
        rect(im, 3, 9, 1, 2, shirt_s)
        px(im, 2, 11, skin)
        rect(im, 12, 9, 2, 3, shirt_s)
        px(im, 13, 11, skin_s)
    else:
        rect(im, 2, 9, 2, 3, ink)
        rect(im, 12, 9, 2, 3, ink)
        rect(im, 3, 9, 1, 2, shirt_s)
        rect(im, 12, 9, 1, 2, shirt_s)
        px(im, 2, 11, skin if step >= 0 else skin_s)
        px(im, 13, 11, skin_s if step <= 0 else skin_l)
    # Cinto e fivela.
    rect(im, 4, 11, 8, 2, (99, 65, 39, 255))
    rect(im, 4, 11, 8, 1, (133, 91, 55, 255))
    px(im, 8, 12, P["gold"])

    # Pescoço.
    rect(im, 7, 7, 2, 2, skin_s)
    # Contorno e formato da cabeça.
    rect(im, 4, 1, 8, 7, ink)
    rect(im, 5, 2, 6, 6, hair)
    rect(im, 5, 2, 5, 1, hair_l)
    rect(im, 4, 3, 1, 5, hair)
    rect(im, 11, 3, 1, 5, hair_s)
    # Rosto e franja.
    if direction == "down":
        rect(im, 5, 4, 6, 4, skin)
        rect(im, 5, 4, 5, 1, skin_l)
        rect(im, 5, 4, 6, 1, hair_s)
        px(im, 4, 5, skin)
        px(im, 11, 5, skin_s)
        px(im, 6, 5, ink)
        px(im, 9, 5, ink)
        px(im, 6, 6, skin_s)
        px(im, 9, 6, skin_s)
        px(im, 7, 7, skin_s)
        px(im, 8, 7, skin_s)
        px(im, 7, 3, hair)
        px(im, 8, 3, hair_l)
    elif direction == "up":
        rect(im, 5, 3, 6, 5, hair)
        rect(im, 5, 3, 5, 2, hair_l)
        rect(im, 6, 6, 4, 2, hair_s)
        px(im, 7, 7, skin_s)
        px(im, 8, 7, skin_s)
    elif direction == "right":
        rect(im, 6, 4, 6, 4, skin)
        rect(im, 6, 4, 5, 1, skin_l)
        rect(im, 6, 4, 3, 1, hair_s)
        px(im, 10, 5, ink)
        px(im, 11, 5, skin_l)
        px(im, 11, 4, skin)
        px(im, 8, 7, skin_s)
        px(im, 10, 7, skin_s)
        rect(im, 3, 4, 3, 3, hair)
        rect(im, 4, 4, 2, 1, hair_l)
    else:
        rect(im, 5, 4, 6, 4, skin)
        rect(im, 6, 4, 5, 1, skin_l)
        rect(im, 7, 4, 3, 1, hair_s)
        px(im, 5, 5, ink)
        px(im, 4, 4, skin)
        px(im, 4, 5, skin_l)
        px(im, 7, 7, skin_s)
        px(im, 5, 7, skin_s)
        rect(im, 9, 4, 2, 3, hair)
        rect(im, 9, 4, 1, 1, hair_l)

    if hat:
        # Chapéu de palha: aba larga, copa e faixa escura.
        rect(im, 2, 1, 12, 2, (149, 105, 53, 255))
        rect(im, 3, 1, 10, 1, (213, 174, 92, 255))
        rect(im, 5, 0, 6, 2, (236, 203, 123, 255))
        rect(im, 5, 1, 6, 1, (166, 86, 55, 255))
        px(im, 10, 0, (207, 166, 89, 255))
    return im


def player_sheet(npc=False):
    im = new(54, 72)
    dirs = ["down", "up", "left", "right"]
    for row, direction in enumerate(dirs):
        for col, step in enumerate((0, -1, 1)):
            frame = player_frame(direction, step, npc=npc)
            im.alpha_composite(frame, (1 + col * 18, 1 + row * 18))
    return im


def mini_body(im, ox, oy, direction, phase, palette=None):
    """Reaproveita o protagonista aprovado dentro das poses de ferramenta."""
    body = player_frame(direction, 1 if phase == 1 else 0, palette=palette)
    im.alpha_composite(body, (ox, oy))

def _arm(im, x0, y0, x1, y1):
    line(im, x0, y0, x1, y1, P["ink_soft"], 3)
    line(im, x0, y0, x1, y1, P["skin_light"], 1)
    px(im, x1, y1, P["skin_light"])


def _handle(im, x0, y0, x1, y1):
    line(im, x0, y0, x1, y1, P["ink"], 4)
    line(im, x0, y0, x1, y1, P["wood"], 2)
    line(im, x0 - 1, y0 - 1, x1 - 1, y1 - 1, P["wood_light"], 1)


def _steel_head(im, x, y, kind, horizontal):
    # Cabeça com contorno escuro, corpo claro e brilho superior-esquerdo.
    if horizontal:
        w, h = (9, 4) if kind == "pick" else ((8, 5) if kind == "axe" else (3, 8))
        rect(im, x - w // 2 - 1, y - h // 2 - 1, w + 2, h + 2, P["ink"])
        rect(im, x - w // 2, y - h // 2, w, h, P["stone_light"])
        rect(im, x - w // 2, y - h // 2, w, 1, (214, 220, 220, 255))
        px(im, x + w // 2 - 1, y + h // 2 - 1, P["stone_shadow"])
    else:
        w, h = (4, 9) if kind == "pick" else ((5, 8) if kind == "axe" else (8, 3))
        rect(im, x - w // 2 - 1, y - h // 2 - 1, w + 2, h + 2, P["ink"])
        rect(im, x - w // 2, y - h // 2, w, h, P["stone_light"])
        rect(im, x - w // 2, y - h // 2, 1, h, (214, 220, 220, 255))
        px(im, x + w // 2 - 1, y + h // 2 - 1, P["stone_shadow"])
    px(im, x, y, P["white"])


def _can(im, x, y, direction, phase):
    # Corpo do regador, alça e bico coerentes com a direção.
    rect(im, x - 4, y - 4, 8, 8, P["ink"])
    rect(im, x - 3, y - 3, 6, 6, (89, 137, 146, 255))
    rect(im, x - 2, y - 2, 4, 2, (151, 199, 198, 255))
    rect(im, x - 1, y + 1, 2, 2, (57, 96, 111, 255))
    if direction == "left":
        line(im, x - 3, y - 2, x - 9, y - 7, P["ink"], 3)
        line(im, x - 3, y - 2, x - 9, y - 7, (151, 199, 198, 255), 1)
        for yy in (y - 1, y + 2):
            px(im, x - 8, yy, (170, 222, 224, 255))
    elif direction == "right":
        line(im, x + 3, y - 2, x + 9, y - 7, P["ink"], 3)
        line(im, x + 3, y - 2, x + 9, y - 7, (151, 199, 198, 255), 1)
        for yy in (y - 1, y + 2):
            px(im, x + 8, yy, (170, 222, 224, 255))
    else:
        line(im, x - 5, y - 3, x - 8, y - 6, P["ink"], 3)
        line(im, x - 5, y - 3, x - 8, y - 6, (151, 199, 198, 255), 1)
        px(im, x - 7, y - 5, (170, 222, 224, 255))
    if phase >= 1:
        for i in range(3):
            px(im, x - 6 + i * 3, y + 5 + (i % 2), (170, 222, 224, 210))


def draw_tool(im, direction, tool, phase, ox, oy):
    """Ferramenta 32x32 presa às mãos; fases 0/1/2 preservam o timing."""
    # Pontos de ombro, mão e extremidade por direção e fase.
    if direction == "right":
        shoulder = (ox + 21, oy + 16)
        grips = [(ox + 22, oy + 14), (ox + 25, oy + 18), (ox + 25, oy + 22)]
        ends = [(ox + 24, oy + 5), (ox + 31, oy + 15), (ox + 29, oy + 28)]
    elif direction == "left":
        shoulder = (ox + 10, oy + 16)
        grips = [(ox + 9, oy + 14), (ox + 6, oy + 18), (ox + 6, oy + 22)]
        ends = [(ox + 7, oy + 5), (ox + 0, oy + 15), (ox + 2, oy + 28)]
    elif direction == "down":
        shoulder = (ox + 19, oy + 15)
        grips = [(ox + 22, oy + 17), (ox + 21, oy + 21), (ox + 19, oy + 23)]
        ends = [(ox + 28, oy + 9), (ox + 22, oy + 29), (ox + 14, oy + 29)]
    else:
        shoulder = (ox + 12, oy + 15)
        grips = [(ox + 10, oy + 17), (ox + 15, oy + 15), (ox + 18, oy + 20)]
        ends = [(ox + 4, oy + 9), (ox + 15, oy + 1), (ox + 26, oy + 8)]

    gx, gy = grips[phase]
    ex, ey = ends[phase]
    _arm(im, shoulder[0], shoulder[1], gx, gy)
    if tool == 1:
        _can(im, ex, ey, direction, phase)
        return
    _handle(im, gx, gy, ex, ey)
    horizontal = direction in ("left", "right")
    kinds = {0: "hoe", 2: "axe", 3: "pick", 4: "sword"}
    kind = kinds[tool]
    if tool == 4:
        # Lâmina longa e guarda dourada.
        line(im, gx, gy, ex, ey, P["ink"], 3)
        line(im, gx, gy, ex, ey, (207, 216, 223, 255), 1)
        px(im, ex, ey, P["white"])
        if horizontal:
            line(im, gx - 1, gy - 2, gx + 1, gy + 2, P["gold"], 3)
        else:
            line(im, gx - 2, gy - 1, gx + 2, gy + 1, P["gold"], 3)
        _steel_head(im, ex, ey, "hoe", horizontal)
    else:
        _steel_head(im, ex, ey, kind, horizontal)


def tool_poses():
    im = new(128, 480)
    dirs = ["down", "up", "left", "right"]
    for tool in range(5):
        for phase in range(3):
            for d, direction in enumerate(dirs):
                cell = new(32, 32)
                mini_body(cell, 8, 11, direction, phase)
                draw_tool(cell, direction, tool, phase, 0, 0)
                im.alpha_composite(cell, (d * 32, (tool * 3 + phase) * 32))
    return im


# ---------------------------------------------------------------------------
# Ícones de agricultura, combate, atmosfera, menus e título
# ---------------------------------------------------------------------------
def soil_icon(wet=False):
    im = new(16, 16)
    dirt_tile(im, 0, 0, 1, wet=wet)
    return im


def crop_icon(stage, variant):
    im = soil_icon(False)
    if variant == 0:
        colors = [(77, 132, 62, 255), (113, 170, 78, 255), (152, 197, 96, 255)]
        if stage == 0:
            for x in (5, 8, 11):
                line(im, x, 12, x, 8, colors[0])
                px(im, x - 1, 8, colors[1]); px(im, x + 1, 8, colors[1])
        elif stage == 1:
            for x, y in [(5, 9), (10, 10), (8, 6)]:
                line(im, x, y + 4, x, y, colors[0])
                ellipse(im, x - 3, y - 2, x + 2, y + 2, colors[1])
        else:
            for x, y in [(4, 10), (10, 11), (12, 7)]:
                line(im, x, y + 4, x, y, colors[0])
                ellipse(im, x - 2, y - 3, x + 3, y + 2, colors[1])
            # fruto alaranjado
            ellipse(im, 5, 8, 9, 12, (218, 126, 68, 255))
            px(im, 6, 9, (248, 178, 92, 255))
            px(im, 7, 8, (158, 76, 45, 255))
    else:
        colors = [(61, 120, 66, 255), (92, 159, 75, 255), (137, 192, 97, 255)]
        if stage == 0:
            for x in (5, 9, 12):
                line(im, x, 12, x, 7, colors[0])
                px(im, x - 1, 7, colors[1]); px(im, x + 1, 6, colors[1])
        elif stage == 1:
            for x in (5, 10):
                line(im, x, 12, x, 5, colors[0])
                for y in (6, 8):
                    ellipse(im, x - 3, y, x + 2, y + 3, colors[1])
        else:
            for x in (4, 11):
                line(im, x, 12, x, 4, colors[0])
                for y in (5, 8):
                    ellipse(im, x - 3, y, x + 2, y + 3, colors[1])
            # fruto vermelho e brilho
            ellipse(im, 6, 7, 11, 12, (186, 66, 58, 255))
            px(im, 7, 8, (232, 120, 94, 255))
            px(im, 9, 10, (126, 42, 45, 255))
            line(im, 9, 7, 9, 4, colors[0])
    return im


def item_icon(kind):
    im = new(16, 16)
    if kind == "hoe":
        line(im, 4, 12, 10, 4, P["wood_light"])
        rect(im, 9, 2, 5, 2, P["stone_light"])
        rect(im, 9, 4, 2, 2, P["stone_shadow"])
        px(im, 11, 2, P["white"])
    elif kind == "can":
        rect(im, 4, 6, 8, 6, (77, 124, 137, 255))
        rect(im, 5, 5, 6, 1, (126, 176, 179, 255))
        rect(im, 3, 7, 2, 4, (54, 91, 108, 255))
        line(im, 11, 6, 14, 2, (56, 98, 113, 255), 2)
        px(im, 13, 2, (170, 222, 224, 255))
        px(im, 5, 8, (151, 204, 204, 255))
    elif kind == "axe":
        line(im, 4, 13, 10, 4, P["wood_light"])
        ellipse(im, 8, 1, 15, 7, P["stone_light"])
        rect(im, 9, 2, 4, 3, (178, 178, 169, 255))
        px(im, 13, 2, P["white"])
        px(im, 9, 6, P["stone_shadow"])
    elif kind == "pick":
        line(im, 5, 13, 9, 4, P["wood_light"])
        line(im, 3, 5, 14, 4, P["stone_light"], 2)
        px(im, 3, 6, P["stone_shadow"]); px(im, 13, 5, P["white"])
    elif kind == "sword":
        line(im, 4, 12, 11, 3, (210, 219, 223, 255), 2)
        px(im, 11, 2, P["white"]); px(im, 12, 2, P["white"])
        rect(im, 3, 11, 4, 2, P["gold"])
        rect(im, 2, 13, 2, 1, P["wood"])
    elif kind in ("seedA", "seedB"):
        rect(im, 3, 4, 10, 10, (198, 166, 112, 255))
        rect(im, 4, 3, 8, 2, (233, 203, 147, 255))
        rect(im, 4, 12, 8, 2, (158, 124, 78, 255))
        if kind == "seedA":
            ellipse(im, 5, 6, 9, 10, (117, 167, 82, 255))
            px(im, 6, 7, (174, 207, 121, 255))
        else:
            ellipse(im, 7, 6, 11, 10, (174, 84, 72, 255))
            px(im, 8, 7, (226, 143, 112, 255))
        px(im, 6, 3, P["white"])
    elif kind == "produceA":
        ellipse(im, 3, 5, 12, 14, (218, 126, 68, 255))
        ellipse(im, 4, 5, 9, 10, (240, 164, 86, 255))
        px(im, 6, 7, (255, 214, 145, 255))
        line(im, 8, 5, 8, 1, (80, 132, 61, 255))
        ellipse(im, 9, 1, 13, 5, (108, 164, 76, 255))
    elif kind == "produceB":
        ellipse(im, 3, 5, 12, 14, (179, 55, 55, 255))
        ellipse(im, 4, 5, 8, 10, (220, 94, 78, 255))
        px(im, 6, 7, (247, 164, 133, 255))
        line(im, 8, 5, 9, 1, (73, 122, 59, 255))
        ellipse(im, 9, 1, 13, 5, (105, 160, 75, 255))
    elif kind == "wood":
        for i, y in enumerate((6, 10, 13)):
            rect(im, 2 + i, y, 10 - i, 3, P["wood"])
            rect(im, 3 + i, y, 8 - i, 1, P["wood_light"])
            px(im, 2 + i, y + 2, P["wood_shadow"])
    elif kind == "stone":
        ellipse(im, 3, 5, 12, 13, P["stone"])
        ellipse(im, 4, 5, 10, 10, P["stone_light"])
        px(im, 4, 8, P["stone_shadow"])
    elif kind == "slime":
        ellipse(im, 2, 6, 13, 14, (72, 145, 74, 255))
        ellipse(im, 3, 4, 12, 12, (99, 177, 84, 255))
        rect(im, 3, 10, 10, 4, (72, 145, 74, 255))
        px(im, 5, 8, P["ink_soft"]); px(im, 10, 8, P["ink_soft"])
        px(im, 5, 7, (200, 237, 155, 255)); px(im, 10, 7, (200, 237, 155, 255))
    elif kind == "chest":
        rect(im, 2, 5, 12, 9, (117, 68, 38, 255))
        rect(im, 3, 6, 10, 4, (161, 100, 49, 255))
        rect(im, 4, 2, 8, 4, (145, 87, 44, 255))
        rect(im, 7, 6, 2, 4, P["gold"])
        px(im, 8, 7, P["gold_light"])
    return im


def make_farming():
    im = new(128, 64)
    im.alpha_composite(soil_icon(False), (0, 0))
    im.alpha_composite(soil_icon(True), (16, 0))
    for i, stage in enumerate((0, 1, 2)):
        im.alpha_composite(crop_icon(stage, 0), (32 + i * 16, 0))
    # célula 5: terra fertilizada; 6 seleção; 7 água
    till = soil_icon(False)
    for x in range(2, 14, 4):
        rect(till, x, 2, 1, 12, (142, 124, 67, 255))
    im.alpha_composite(till, (80, 0))
    sel = new(16, 16)
    for x in range(16):
        for y in range(16):
            if x < 2 or y < 2 or x > 13 or y > 13:
                if (x + y) % 2 == 0:
                    px(sel, x, y, (255, 241, 178, 200))
    im.alpha_composite(sel, (0, 16))
    water = new(16, 16)
    for x, y in [(3, 3), (8, 5), (11, 2), (5, 9), (10, 11), (2, 12)]:
        px(water, x, y, (172, 226, 235, 255))
        px(water, x + 1, y, (119, 192, 216, 255))
        px(water, x, y + 1, (69, 143, 176, 255))
    im.alpha_composite(water, (16, 16))
    for i, stage in enumerate((0, 1, 2)):
        im.alpha_composite(crop_icon(stage, 1), (32 + i * 16, 16))
    im.alpha_composite(crop_icon(2, 1), (80, 16))
    # slots 12..15
    for i in range(4):
        slot = new(16, 16)
        rect(slot, 1, 1, 14, 14, (67, 53, 40, 255))
        rect(slot, 2, 2, 12, 12, (47, 38, 32, 255))
        if i == 1:
            px(slot, 7, 5, (167, 139, 92, 255)); px(slot, 8, 5, (167, 139, 92, 255))
            rect(slot, 5, 7, 6, 1, (167, 139, 92, 255))
        im.alpha_composite(slot, (i * 16, 32))
    icons = [("hoe", 16, 0), ("can", 17, 0), ("seedA", 18, 0), ("seedB", 19, 0),
             ("produceA", 20, 0), ("produceB", 21, 0), ("chest", 22, 0), ("seedB", 23, 0),
             ("axe", 24, 0), ("pick", 25, 0), ("wood", 26, 0), ("stone", 27, 0),
             ("sword", 28, 0), ("slime", 29, 0), ("hoe", 30, 0), ("can", 31, 0)]
    for kind, col, row in icons:
        im.alpha_composite(item_icon(kind), (col * 16, row * 16 + 32))
    return im


def make_combat():
    im = new(160, 96)
    # Dummy / espantalho de treino 16x24.
    for ox, defeated in ((0, False), (16, True)):
        if not defeated:
            rect(im, ox + 2, 2, 12, 9, (194, 152, 85, 255))
            rect(im, ox + 3, 3, 10, 3, (226, 185, 113, 255))
            rect(im, ox + 4, 8, 8, 2, (123, 86, 53, 255))
            line(im, ox + 8, 11, ox + 8, 23, P["wood_shadow"], 2)
            line(im, ox + 3, 15, ox + 13, 15, P["wood"], 2)
            rect(im, ox + 2, 21, 12, 3, P["wood_deep"])
            px(im, ox + 5, 5, P["ink_soft"]); px(im, ox + 10, 5, P["ink_soft"])
            px(im, ox + 7, 7, (164, 82, 62, 255))
        else:
            rect(im, ox + 4, 15, 10, 6, (150, 111, 65, 255))
            rect(im, ox + 2, 21, 13, 3, (88, 56, 40, 255))
            line(im, ox + 6, 16, ox + 13, 21, (111, 76, 48, 255), 2)
            px(im, ox + 8, 17, (204, 92, 72, 255))
    # Efeitos direcionais, preservando retângulos.
    # right 24x32
    def swing(ox, oy, w, h, direction):
        # Arco sólido com núcleo creme, borda dourada e rastro de movimento.
        if direction == "right":
            pivot, a0, a1 = (ox + 5, oy + h // 2), -68, 68
        elif direction == "left":
            pivot, a0, a1 = (ox + w - 5, oy + h // 2), 112, 248
        elif direction == "down":
            pivot, a0, a1 = (ox + w // 2, oy + 5), 22, 158
        else:
            pivot, a0, a1 = (ox + w // 2, oy + h - 5), 202, 338
        for deg in range(a0, a1 + 1, 2):
            rad = math.radians(deg)
            for radius, col, width in ((11, (255, 207, 116, 255), 3), (8, (255, 247, 214, 255), 2)):
                x = int(pivot[0] + math.cos(rad) * radius)
                y = int(pivot[1] + math.sin(rad) * radius)
                if ox <= x < ox + w and oy <= y < oy + h:
                    px(im, x, y, col)
                    if width > 2:
                        px(im, x + 1, y, col)
        # Faíscas concentradas na ponta do golpe.
        tip_deg = math.radians(a0 + (a1 - a0) * 0.78)
        tx = int(pivot[0] + math.cos(tip_deg) * 11)
        ty = int(pivot[1] + math.sin(tip_deg) * 11)
        for i, (dx, dy) in enumerate(((2, -2), (4, 1), (1, 4), (-2, 3))):
            if ox <= tx + dx < ox + w and oy <= ty + dy < oy + h:
                px(im, tx + dx, ty + dy, (255, 249, 221, 255))
    swing(0, 24, 24, 32, "right")
    swing(24, 24, 24, 32, "left")
    swing(48, 24, 32, 24, "down")
    swing(80, 24, 32, 24, "up")
    # Green gel 24x24 frames.
    for frame in range(6):
        ox = frame * 24
        oy = 64
        if frame == 5:
            # derrotado: poça
            ellipse(im, ox + 3, oy + 15, ox + 21, oy + 22, (60, 101, 55, 255))
            ellipse(im, ox + 7, oy + 16, ox + 17, oy + 20, (91, 149, 72, 255))
            px(im, ox + 10, oy + 18, (155, 198, 102, 255))
            continue
        squash = [0, 1, -1, 2, 0, 0][frame]
        body_top = oy + 5 - squash
        body_bottom = oy + 22
        ellipse(im, ox + 2, body_top, ox + 21, body_bottom, (39, 78, 44, 255))
        ellipse(im, ox + 3, body_top + 1, ox + 20, body_bottom - 2, (70, 132, 58, 255))
        ellipse(im, ox + 4, body_top + 2, ox + 18, body_bottom - 5, (92, 158, 70, 255))
        ellipse(im, ox + 5, body_top + 2, ox + 15, body_top + 9, (116, 181, 86, 255))
        # Facetas de luz e sombra dão volume de gelatina.
        for i in range(5):
            px(im, ox + 7 + i * 2, body_top + 4 + (i % 2), (161, 209, 113, 255))
        for i in range(6):
            px(im, ox + 4 + i * 3, body_bottom - 3 - (i % 2), (52, 108, 48, 255))
        # Olhos com brilho, boca e rubor.
        ey = body_top + 7
        rect(im, ox + 8, ey, 2, 2, P["ink_soft"])
        rect(im, ox + 15, ey, 2, 2, P["ink_soft"])
        px(im, ox + 8, ey, (231, 245, 204, 255)); px(im, ox + 15, ey, (231, 245, 204, 255))
        px(im, ox + 6, ey + 2, (122, 174, 90, 255)); px(im, ox + 18, ey + 2, (122, 174, 90, 255))
        if frame in (2, 3):
            rect(im, ox + 10, ey + 4, 5, 2, (36, 72, 42, 255))
            px(im, ox + 11, ey + 3, P["white"]); px(im, ox + 14, ey + 3, P["white"])
        else:
            rect(im, ox + 11, ey + 4, 3, 1, (36, 72, 42, 255))
        px(im, ox + 7, body_top + 3, (191, 231, 148, 255))
        px(im, ox + 8, body_top + 3, (191, 231, 148, 255))
    return im


def make_atmosphere():
    im = new(144, 16)
    def cell(i):
        return new(16, 16)
    # Dust
    c = cell(0)
    for x, y in [(4, 10), (8, 7), (11, 11), (6, 13)]:
        px(c, x, y, (239, 225, 196, 130)); px(c, x + 1, y, (239, 225, 196, 80))
    im.alpha_composite(c, (0, 0))
    # Drop
    c = cell(1)
    for x, y in [(7, 3), (7, 4), (6, 5), (7, 5), (8, 5), (6, 6), (7, 6), (8, 6)]:
        px(c, x, y, (207, 235, 246, 220))
    px(c, 7, 4, (255, 255, 255, 240))
    im.alpha_composite(c, (16, 0))
    # Leaf
    c = cell(2)
    for x, y in [(4, 6), (5, 5), (6, 5), (7, 6), (8, 7), (8, 8), (7, 9), (6, 9), (5, 8), (4, 7)]:
        px(c, x, y, (234, 185, 96, 230))
    line(c, 4, 8, 8, 5, (167, 113, 58, 230)); px(c, 6, 7, (255, 222, 146, 230))
    im.alpha_composite(c, (32, 0))
    # Chip
    c = cell(3)
    rect(c, 5, 7, 6, 3, (181, 143, 96, 230)); rect(c, 6, 6, 4, 1, (219, 181, 128, 230))
    im.alpha_composite(c, (48, 0))
    # Stone
    c = cell(4)
    ellipse(c, 5, 6, 11, 12, (170, 170, 165, 230)); px(c, 7, 7, (220, 219, 206, 230))
    im.alpha_composite(c, (64, 0))
    # Spark
    c = cell(5)
    line(c, 8, 2, 8, 13, (255, 239, 167, 235)); line(c, 3, 8, 13, 8, (255, 239, 167, 235))
    line(c, 5, 5, 11, 11, (255, 250, 215, 210)); line(c, 11, 5, 5, 11, (255, 250, 215, 210))
    im.alpha_composite(c, (80, 0))
    # Rain streak
    c = cell(6)
    for i in range(5):
        x, y = 11 - i * 2, 3 + i * 2
        px(c, x, y, (197, 228, 242, 210)); px(c, x + 1, y + 1, (130, 184, 211, 150))
    im.alpha_composite(c, (96, 0))
    # Snow
    c = cell(7)
    for x, y in [(8, 3), (8, 5), (7, 6), (9, 6), (8, 7), (5, 9), (6, 9), (11, 9), (10, 9), (8, 11), (8, 13)]:
        px(c, x, y, (250, 253, 255, 235))
    im.alpha_composite(c, (112, 0))
    # Forecast board
    c = cell(8)
    rect(c, 1, 2, 14, 12, (90, 64, 45, 235)); rect(c, 2, 3, 12, 10, (235, 224, 189, 235))
    rect(c, 4, 5, 4, 4, (237, 183, 71, 235)); line(c, 9, 5, 12, 5, (87, 114, 140, 235)); line(c, 9, 7, 12, 7, (87, 114, 140, 235))
    line(c, 4, 11, 12, 11, (112, 100, 83, 235))
    im.alpha_composite(c, (128, 0))
    return im


def make_player_menu():
    im = new(192, 160)
    # Fundo inferior decorativo, sem interferir na faixa de ícones.
    for y in range(32, 160):
        t = (y - 32) / 127
        col = (66 + int(36 * t), 102 + int(30 * t), 74 + int(22 * t), 255)
        rect(im, 0, y, 192, 1, col)
    # colinas e cerca
    ellipse(im, -40, 58, 120, 190, (98, 139, 88, 255))
    ellipse(im, 70, 72, 240, 205, (84, 124, 78, 255))
    for i in range(10):
        rect(im, i * 22 + 6, 116, 3, 32, (132, 95, 60, 255))
        rect(im, i * 22 + 5, 121, 24, 2, (167, 120, 74, 255))
        rect(im, i * 22 + 5, 132, 24, 2, (146, 103, 66, 255))
    # flores e árvores distantes
    for i in range(18):
        x = 4 + i * 11
        px(im, x, 139 - (i * 7) % 12, (225, 172, 182, 255))
        px(im, x + 1, 138 - (i * 7) % 12, (243, 214, 150, 255))
    for tx in (18, 158):
        rect(im, tx, 96, 5, 28, (98, 65, 45, 255))
        ellipse(im, tx - 12, 75, tx + 18, 105, (60, 104, 57, 255))
        ellipse(im, tx - 8, 78, tx + 10, 97, (82, 133, 71, 255))
    # Ícones 16x16 em duas linhas.
    icons = {
        0: "backpack", 1: "skills", 2: "social", 3: "map", 4: "craft", 5: "animal",
        6: "power", 7: "book", 8: "gear", 9: "exit", 10: "trash", 11: "organize",
        12: "close", 13: "hoe", 14: "can", 15: "axe", 16: "pick", 17: "sword",
    }
    for index, kind in icons.items():
        cell = new(16, 16)
        icon_draw(cell, kind)
        im.alpha_composite(cell, ((index % 12) * 16, (index // 12) * 16))
    return im


def icon_draw(c, kind):
    if kind == "backpack":
        rect(c, 3, 5, 10, 9, (163, 111, 64, 255)); rect(c, 4, 3, 8, 3, (194, 141, 82, 255))
        rect(c, 5, 7, 6, 4, (205, 158, 96, 255)); rect(c, 6, 9, 4, 1, (111, 76, 50, 255))
    elif kind == "skills":
        pts = [(8, 1), (10, 5), (14, 6), (11, 9), (12, 14), (8, 11), (4, 14), (5, 9), (2, 6), (6, 5)]
        ImageDraw.Draw(c).polygon(pts, fill=(238, 190, 75, 255))
        px(c, 8, 5, (255, 240, 162, 255))
    elif kind == "social":
        ellipse(c, 2, 3, 8, 10, (215, 112, 112, 255)); ellipse(c, 8, 3, 14, 10, (215, 112, 112, 255))
        ImageDraw.Draw(c).polygon([(3, 8), (13, 8), (8, 14)], fill=(215, 112, 112, 255))
        px(c, 5, 5, (246, 178, 170, 255))
    elif kind == "map":
        rect(c, 2, 3, 12, 11, (225, 207, 158, 255)); rect(c, 3, 4, 10, 3, (112, 164, 105, 255))
        line(c, 4, 11, 12, 6, (175, 108, 66, 255)); px(c, 10, 8, (194, 74, 64, 255))
    elif kind == "craft":
        line(c, 4, 13, 11, 2, (144, 99, 58, 255), 2); rect(c, 10, 1, 5, 4, (151, 151, 145, 255))
        px(c, 11, 2, (207, 207, 193, 255))
    elif kind == "animal":
        ellipse(c, 3, 6, 12, 13, (239, 237, 220, 255)); ellipse(c, 10, 3, 14, 8, (239, 237, 220, 255))
        px(c, 11, 5, P["ink"]); px(c, 13, 2, (199, 78, 70, 255)); px(c, 5, 9, (202, 198, 181, 255))
    elif kind == "power":
        ellipse(c, 2, 2, 13, 13, (80, 122, 168, 255)); ellipse(c, 3, 3, 12, 12, (110, 158, 199, 255))
        for x, y in [(6, 4), (9, 7), (5, 9), (10, 11)]:
            px(c, x, y, (218, 240, 250, 255))
    elif kind == "book":
        rect(c, 2, 3, 12, 10, (152, 76, 59, 255)); rect(c, 3, 2, 10, 3, (189, 111, 80, 255))
        rect(c, 5, 3, 6, 9, (231, 214, 174, 255)); line(c, 6, 6, 10, 6, (170, 141, 94, 255)); line(c, 6, 8, 9, 8, (170, 141, 94, 255))
    elif kind == "gear":
        ellipse(c, 3, 3, 12, 12, (137, 143, 137, 255)); ellipse(c, 6, 6, 9, 9, (76, 83, 79, 255))
        for x, y in [(7, 0), (7, 14), (0, 7), (14, 7)]: rect(c, x, y, 2, 2, (137, 143, 137, 255))
    elif kind == "exit":
        rect(c, 2, 2, 7, 12, (142, 91, 54, 255)); rect(c, 4, 5, 3, 3, (108, 70, 45, 255))
        line(c, 8, 8, 14, 8, (199, 81, 66, 255), 2); line(c, 11, 4, 15, 8, (199, 81, 66, 255)); line(c, 11, 12, 15, 8, (199, 81, 66, 255))
    elif kind == "trash":
        rect(c, 4, 4, 8, 10, (125, 128, 123, 255)); rect(c, 3, 2, 10, 2, (157, 160, 153, 255))
        for x in (6, 8, 10): line(c, x, 6, x, 12, (87, 90, 86, 255))
    elif kind == "organize":
        for y in (3, 7, 11):
            rect(c, 2, y, 5, 2, (115, 156, 180, 255)); rect(c, 9, y, 5, 2, (115, 156, 180, 255))
    elif kind == "close":
        line(c, 3, 3, 12, 12, (191, 75, 63, 255), 2); line(c, 12, 3, 3, 12, (191, 75, 63, 255), 2)
    elif kind == "hoe":
        line(c, 4, 11, 9, 5, P["wood_light"]); rect(c, 8, 3, 5, 2, P["stone_light"])
    elif kind == "can":
        rect(c, 4, 6, 7, 6, (75, 125, 140, 255)); line(c, 10, 6, 13, 3, (75, 125, 140, 255), 2)
    elif kind == "axe":
        line(c, 4, 12, 9, 5, P["wood_light"]); ellipse(c, 8, 2, 14, 8, P["stone_light"])
    elif kind == "pick":
        line(c, 5, 13, 8, 5, P["wood_light"]); line(c, 3, 6, 13, 4, P["stone_light"], 2)
    elif kind == "sword":
        line(c, 4, 12, 11, 3, (217, 227, 230, 255), 2); rect(c, 3, 11, 4, 2, P["gold"])


def title_atlas():
    im = new(384, 208)
    # Placa principal 368x98.
    rect(im, 0, 0, 368, 98, (117, 75, 47, 255))
    rect(im, 2, 2, 364, 92, (164, 112, 68, 255))
    rect(im, 4, 4, 360, 86, (203, 156, 99, 255))
    for y in range(10, 88, 13):
        line(im, 8, y, 360, y, (177, 130, 80, 255))
    # Emblema e logo CCCHAOS
    ellipse(im, 22, 12, 82, 72, (94, 135, 105, 255))
    ellipse(im, 26, 16, 78, 68, (132, 174, 124, 255))
    # montanhas e sol
    ellipse(im, 40, 21, 64, 45, (250, 210, 108, 255))
    ImageDraw.Draw(im).polygon([(26, 62), (48, 34), (68, 62)], fill=(76, 109, 92, 255))
    ImageDraw.Draw(im).polygon([(48, 62), (70, 42), (82, 62)], fill=(61, 89, 80, 255))
    # Letras grandes estilizadas (CCCHAOS) desenhadas em blocos.
    letters = [
        (96, "C"), (122, "C"), (148, "H"), (174, "A"), (200, "O"), (226, "S"),
    ]
    for x, ch in letters:
        draw_block_letter(im, x, 22, ch, (84, 48, 35, 255), (253, 232, 180, 255))
    # subtítulo / faixa
    rect(im, 96, 68, 190, 3, (122, 76, 50, 255))
    for i in range(6):
        rect(im, 105 + i * 29, 75, 18, 2, (143, 95, 61, 255))
    # Pregos
    for x, y in [(11, 15), (356, 15), (11, 82), (356, 82)]:
        ellipse(im, x, y, x + 5, y + 5, (117, 86, 60, 255)); px(im, x + 2, y + 1, (208, 174, 120, 255))
    # Plank 104x54 (0,104)
    rect(im, 0, 104, 104, 54, (92, 58, 40, 255)); rect(im, 2, 106, 100, 50, (151, 101, 62, 255))
    for y in range(111, 154, 9): line(im, 5, y, 98, y, (118, 77, 49, 255))
    # Small plaque 30x30 (112,104)
    rect(im, 112, 104, 30, 30, (96, 60, 41, 255)); rect(im, 114, 106, 26, 26, (170, 119, 72, 255))
    # Icon strip (154,104) 16x16 icons 0..4
    icon_cols = [(240, 201, 100, 255), (113, 162, 92, 255), (92, 132, 177, 255), (198, 108, 79, 255), (174, 147, 102, 255)]
    for i, col in enumerate(icon_cols):
        ox = 154 + i * 20
        rect(im, ox, 104, 16, 16, (84, 57, 42, 255))
        rect(im, ox + 2, 106, 12, 12, col)
        if i == 0:
            ellipse(im, ox + 5, 108, ox + 11, 114, (255, 240, 172, 255))
        elif i == 1:
            rect(im, ox + 5, 109, 6, 5, (67, 114, 66, 255))
        elif i == 2:
            line(im, ox + 4, 109, ox + 11, 114, (223, 235, 236, 255)); line(im, ox + 4, 114, ox + 11, 109, (223, 235, 236, 255))
        elif i == 3:
            ellipse(im, ox + 5, 108, ox + 11, 114, (239, 226, 198, 255)); rect(im, ox + 5, 112, 5, 3, (123, 82, 53, 255))
        else:
            rect(im, ox + 4, 108, 8, 7, (183, 145, 92, 255))
    # Thumbnail 64x42 (318,160)
    rect(im, 318, 160, 64, 42, (73, 58, 45, 255)); rect(im, 319, 161, 62, 40, (121, 164, 119, 255))
    ellipse(im, 322, 178, 380, 202, (80, 125, 148, 255))
    ImageDraw.Draw(im).polygon([(318, 178), (338, 158), (352, 178)], fill=(95, 122, 111, 255))
    ImageDraw.Draw(im).polygon([(340, 180), (360, 162), (376, 180)], fill=(80, 103, 99, 255))
    # Clouds (0,158) and (64,158) 60x27
    for ox in (0, 64):
        for cx, cy, r in [(15, 15, 11), (31, 12, 13), (46, 16, 10)]:
            ellipse(im, ox + cx - r, 158 + cy - r, ox + cx + r, 158 + cy + r, (240, 235, 219, 255))
        rect(im, ox + 5, 169, 50, 6, (240, 235, 219, 255))
        for i in range(8):
            px(im, ox + 8 + i * 6, 174, (219, 211, 194, 255))
    return im


def draw_block_letter(im, x, y, ch, dark, light):
    # 16x24 letras de bloco, 2 px de espessura.
    rect(im, x, y + 3, 18, 18, dark)
    rect(im, x + 2, y + 2, 14, 16, light)
    cut = (76, 48, 38, 255)
    if ch == "C":
        rect(im, x + 5, y + 5, 8, 3, cut); rect(im, x + 4, y + 8, 3, 8, cut); rect(im, x + 5, y + 14, 8, 3, cut)
    elif ch == "H":
        rect(im, x + 5, y + 5, 3, 12, cut); rect(im, x + 11, y + 5, 3, 12, cut); rect(im, x + 7, y + 10, 4, 3, cut)
    elif ch == "A":
        ImageDraw.Draw(im).polygon([(x + 9, y + 4), (x + 14, y + 17), (x + 11, y + 17), (x + 9, y + 12), (x + 7, y + 17), (x + 4, y + 17)], fill=cut)
        rect(im, x + 7, y + 11, 5, 2, light)
    elif ch == "O":
        rect(im, x + 5, y + 5, 9, 3, cut); rect(im, x + 4, y + 8, 3, 8, cut); rect(im, x + 11, y + 8, 3, 8, cut); rect(im, x + 5, y + 14, 9, 3, cut)
    elif ch == "S":
        rect(im, x + 5, y + 5, 9, 3, cut); rect(im, x + 4, y + 7, 3, 4, cut); rect(im, x + 6, y + 10, 7, 3, cut); rect(im, x + 11, y + 13, 3, 3, cut); rect(im, x + 5, y + 15, 8, 3, cut)


def title_landscape():
    import math
    im = new(480, 270)
    sky = [
        (49, 73, 105), (60, 86, 119), (74, 101, 133), (91, 119, 145),
        (112, 140, 154), (139, 160, 159), (169, 179, 157), (204, 191, 155),
        (231, 205, 158), (244, 220, 172),
    ]
    boundaries = [0, 18, 38, 58, 78, 98, 116, 132, 146, 158, 180]
    for band in range(len(sky)):
        y0, y1 = boundaries[band], boundaries[band + 1]
        rect(im, 0, y0, 480, y1 - y0, sky[band] + (255,))
        if band:
            for x in range((band * 7) % 5, 480, 5):
                px(im, x, y0, sky[band - 1] + (255,))
    # Sol baixo, halo em anéis discretos e não um círculo vetorial perfeito.
    for radius, col in ((30, (241, 214, 159, 90)), (25, (247, 226, 171, 130)), (20, (252, 238, 191, 255))):
        ellipse(im, 358 - radius, 38 - radius, 358 + radius, 38 + radius, col)
    for i in range(34):
        a = i * 6.283 / 34
        px(im, int(358 + 23 * math.cos(a)), int(38 + 23 * math.sin(a)), (255, 245, 203, 255))
    # Nuvens construídas por blocos, com sombra inferior e borda superior clara.
    for cx, cy, scale in ((72, 44, 17), (128, 54, 11), (286, 30, 12), (246, 68, 8), (398, 84, 9)):
        for dx, dy, rr in ((0, 0, scale), (scale, -3, scale + 2), (2 * scale, 1, scale - 3), (scale // 2, 4, scale - 2)):
            ellipse(im, cx + dx - rr, cy + dy - rr, cx + dx + rr, cy + dy + rr, (231, 222, 200, 255))
        for dx in range(-scale, 2 * scale + scale // 2):
            for dy in range(3, 9):
                if (dx * dx + dy * dy) % 5 < 2:
                    px(im, cx + dx, cy + dy, (207, 196, 179, 255))
    # Serras distantes com facetas e neve nas cristas.
    far = [(0, 166), (38, 116), (72, 141), (112, 82), (150, 138), (194, 96),
           (238, 150), (286, 104), (332, 142), (372, 88), (416, 134), (480, 100), (480, 190), (0, 190)]
    ImageDraw.Draw(im).polygon(far, fill=(82, 106, 112, 255))
    near = [(0, 184), (52, 146), (94, 174), (142, 128), (196, 178), (252, 138),
            (310, 182), (364, 142), (424, 180), (480, 136), (480, 210), (0, 210)]
    ImageDraw.Draw(im).polygon(near, fill=(65, 92, 91, 255))
    for x, y, h in ((38, 116, 20), (112, 82, 25), (194, 96, 19), (286, 104, 17), (372, 88, 22), (480, 100, 20)):
        ImageDraw.Draw(im).polygon([(x - h // 2, y + h), (x, y), (x + h // 2, y + h)], fill=(111, 132, 128, 255))
        for k in range(6):
            px(im, x - 5 + k * 2, y + 4 + k % 3, (205, 210, 195, 255))
    for i in range(80):
        x = (i * 53 + 17) % 480
        y = 120 + (i * 29) % 80
        px(im, x, y, (52, 75, 78, 255) if i % 2 else (74, 101, 99, 255))
    # Campos em retalhos e bosque médio.
    for y, col in ((188, (101, 133, 77)), (204, (79, 115, 67)), (222, (65, 101, 62)), (244, (53, 88, 57))):
        rect(im, 0, y, 480, 270 - y, col + (255,))
    for i in range(260):
        x = (i * 71 + 13) % 480
        y = 188 + (i * 37) % 80
        px(im, x, y, (91, 124, 72, 255) if i % 3 else (60, 96, 61, 255))
    # Hera/linha de árvores do horizonte.
    for i in range(34):
        x = 4 + i * 14
        y = 180 + (i * 11) % 24
        rr = 8 + (i * 7) % 6
        ellipse(im, x - rr, y - rr, x + rr, y + rr, (47, 82, 55, 255))
        ellipse(im, x - rr + 3, y - rr + 2, x + rr - 3, y + rr - 3, (68, 108, 66, 255))
        for k in range(3):
            px(im, x - 4 + k * 4, y - 2 + (k % 2) * 3, (105, 143, 82, 255))
    # Rio sinuoso, margens escuras e reflexos pontuais.
    ImageDraw.Draw(im).polygon([(310, 270), (286, 244), (304, 222), (276, 198), (296, 184), (322, 196), (336, 220), (324, 248), (352, 270)], fill=(49, 96, 112, 255))
    ImageDraw.Draw(im).polygon([(318, 270), (298, 244), (314, 222), (292, 200), (306, 192), (326, 202), (338, 224), (328, 248), (348, 270)], fill=(68, 130, 143, 255))
    for i in range(18):
        x = 302 + (i * 23) % 38
        y = 202 + (i * 13) % 66
        line(im, x, y, x + 5, y, (134, 190, 190, 160))
    # Caminho de terra e ponte.
    ImageDraw.Draw(im).polygon([(0, 260), (160, 232), (250, 240), (320, 260), (320, 270), (0, 270)], fill=(137, 108, 72, 255))
    for i in range(28):
        px(im, (i * 37) % 300, 250 + (i * 13) % 18, (170, 136, 91, 255))
    for x in range(276, 344, 7):
        rect(im, x, 224, 5, 3, (128, 86, 54, 255))
        rect(im, x, 227, 5, 2, (91, 61, 43, 255))
    # Celeiro à esquerda, com telhado em duas águas e madeira trabalhada.
    bx, by = 76, 176
    rect(im, bx, by + 22, 88, 54, (139, 82, 55, 255))
    for y in range(by + 26, by + 74, 8):
        rect(im, bx + 2, y, 84, 1, (103, 62, 45, 255))
    ImageDraw.Draw(im).polygon([(bx - 10, by + 26), (bx + 44, by - 18), (bx + 98, by + 26)], fill=(91, 48, 42, 255))
    ImageDraw.Draw(im).polygon([(bx - 3, by + 24), (bx + 44, by - 10), (bx + 91, by + 24)], fill=(157, 72, 55, 255))
    for y in range(by - 4, by + 23, 6):
        rect(im, bx + 18, y, 54, 2, (120, 53, 45, 255))
    rect(im, bx + 34, by + 44, 22, 32, (86, 51, 40, 255))
    rect(im, bx + 37, by + 47, 16, 29, (117, 72, 48, 255))
    line(im, bx + 45, by + 47, bx + 45, by + 74, (72, 45, 36, 255))
    for k in range(4):
        px(im, bx + 39 + k * 4, by + 54, (160, 101, 61, 255))
    # Casa da fazenda à direita.
    hx, hy = 362, 190
    rect(im, hx, hy + 14, 58, 34, (211, 181, 130, 255))
    ImageDraw.Draw(im).polygon([(hx - 7, hy + 16), (hx + 29, hy - 10), (hx + 65, hy + 16)], fill=(119, 58, 48, 255))
    ImageDraw.Draw(im).polygon([(hx - 1, hy + 14), (hx + 29, hy - 5), (hx + 59, hy + 14)], fill=(179, 83, 59, 255))
    rect(im, hx + 24, hy + 28, 12, 18, (103, 61, 43, 255))
    rect(im, hx + 8, hy + 22, 10, 8, (104, 165, 173, 255))
    rect(im, hx + 42, hy + 22, 10, 8, (104, 165, 173, 255))
    px(im, hx + 10, hy + 24, (190, 226, 222, 255)); px(im, hx + 44, hy + 24, (190, 226, 222, 255))
    # Pomar: árvores com copas em camadas e troncos visíveis.
    for tx, ty, rr in ((18, 204, 13), (198, 212, 12), (232, 202, 9), (430, 210, 11), (458, 202, 8), (168, 200, 8)):
        rect(im, tx - 2, ty + rr // 2, 5, rr, (84, 57, 42, 255))
        rect(im, tx - 1, ty + rr // 2, 2, rr, (119, 81, 52, 255))
        for dx, dy, r in ((-rr // 2, 0, rr), (rr // 2, 0, rr - 2), (0, -rr // 2, rr + 1)):
            ellipse(im, tx + dx - r, ty + dy - r, tx + dx + r, ty + dy + r, (43, 79, 51, 255))
            ellipse(im, tx + dx - r + 3, ty + dy - r + 2, tx + dx + r - 4, ty + dy + r - 3, (66, 105, 62, 255))
        for k in range(5):
            px(im, tx - 6 + k * 3, ty - 5 + (k % 2) * 4, (106, 143, 78, 255))
    # Cerca viva, flores e arbustos no primeiro plano.
    for i in range(19):
        x = 6 + i * 26
        rect(im, x, 238, 3, 18, (137, 94, 61, 255))
        rect(im, x, 242, 24, 2, (168, 118, 75, 255))
        rect(im, x, 249, 24, 2, (119, 80, 55, 255))
    for i in range(80):
        x = (i * 67 + 9) % 480
        y = 248 + (i * 31) % 22
        col = [(235, 177, 186, 255), (245, 214, 136, 255), (194, 216, 238, 255), (225, 151, 117, 255)][i % 4]
        px(im, x, y, (57, 93, 58, 255))
        px(im, x, y - 1, col)
        px(im, x + 1, y - 1, col)
    # Vinheta de cantos discretos, sem escurecer a cena toda.
    for y in range(250, 270):
        for x in range(480):
            if (x < 40 or x > 440) and (y + x) % 3 == 0:
                px(im, x, y, (44, 68, 48, 255))
    return im


def make_terrain(season):
    im = new(72, 36)
    # 4x2 tiles de 18x18, contrato legado preservado.
    for idx in range(8):
        ox, oy = (idx % 4) * 18, (idx // 4) * 18
        tile = new(18, 18)
        if idx <= 1:
            pal = GRASS[season]
            rect(tile, 0, 0, 18, 18, pal[1])
            sprinkles(tile, 0, 0, 18, 18, [pal[0], pal[2], pal[3]], 31 + idx, 10)
            for x in (3, 9, 14):
                px(tile, x, 10, pal[3]); px(tile, x - 1, 9, pal[4])
        elif idx == 2:
            rect(tile, 0, 0, 18, 18, PATH[1]); sprinkles(tile, 0, 0, 18, 18, [PATH[0], PATH[2], PATH[3]], 7, 7)
        elif idx == 3:
            rect(tile, 0, 0, 18, 18, P["water"]); 
            for y in range(2, 18, 4):
                line(tile, 1, y, 16, y, P["water_light"])
        elif idx == 4:
            rect(tile, 0, 0, 18, 18, P["sand"]); sprinkles(tile, 0, 0, 18, 18, [P["sand_shadow"], P["sand_light"]], 12, 9)
        elif idx == 5:
            rect(tile, 0, 0, 18, 18, P["stone"]); 
            for y in range(1, 18, 5): line(tile, 1, y, 16, y, P["stone_shadow"])
        elif idx == 6:
            rect(tile, 0, 0, 18, 18, (112, 87, 57, 255)); sprinkles(tile, 0, 0, 18, 18, [DIRT[2], DIRT[3], DIRT[4]], 4, 8)
        else:
            rect(tile, 0, 0, 18, 18, (84, 130, 72, 255)); 
            for i in range(7):
                px(tile, 2 + i * 2, 8 + (i % 3) * 2, P["gold_light"])
        im.alpha_composite(tile, (ox, oy))
    return im


# ---------------------------------------------------------------------------
# Exportação
# ---------------------------------------------------------------------------
def save(im, name, soft_alpha=False):
    if not soft_alpha:
        pixels = im.load()
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, a = pixels[x, y]
                if 0 < a < 255:
                    pixels[x, y] = (r, g, b, 255 if a >= 128 else 0)
    target = CONTENT if name == "Farming.png" else TEX
    im.save(target / name, optimize=False)


def contact_sheet():
    OUT.mkdir(parents=True, exist_ok=True)
    names = ["FarmTerrain", "FarmTerrainSeason1", "FarmTerrainSeason2", "FarmTerrainSeason3",
             "FarmhouseTerrain", "FarmProps", "FarmPropsSeason1", "FarmPropsSeason2", "FarmPropsSeason3",
             "Props", "Player", "Neighbor", "ToolPoses", "Farming", "Combat", "Atmosphere",
             "PlayerMenu", "TitleAtlas", "TitleLandscape", "Terrain", "TerrainSeason1",
             "TerrainSeason2", "TerrainSeason3"]
    scale = 3
    pad = 12
    cols = 3
    cellw = 460
    cellh = 300
    sheet = Image.new("RGBA", (cols * cellw, ((len(names) + cols - 1) // cols) * cellh), (38, 34, 30, 255))
    draw = ImageDraw.Draw(sheet)
    for i, name in enumerate(names):
        im = Image.open(CONTENT / f"{name}.png" if name == "Farming" else TEX / f"{name}.png").convert("RGBA")
        maxw, maxh = cellw - pad, cellh - pad - 24
        ratio = min(maxw / im.width, maxh / im.height, scale)
        thumbs = im.resize((max(1, int(im.width * ratio)), max(1, int(im.height * ratio))), Image.Resampling.NEAREST)
        x = (i % cols) * cellw + (cellw - thumbs.width) // 2
        y = (i // cols) * cellh + 24 + (maxh - thumbs.height) // 2
        sheet.alpha_composite(thumbs, (x, y))
        draw.text((x, (i // cols) * cellh + 5), f"{name} {im.width}x{im.height}", fill=(240, 230, 205, 255))
    sheet.save(OUT / "phase26-atlas-contact.png")


def patch_farm_ground():
    """Mantém a geometria da Fase 25, mas remove o xadrez grama/terra dos canteiros.

    O solo arado continua sendo desenhado pela camada de farming; as áreas
    cultiváveis ficam como pastagem contínua, como na referência de fazenda.
    """
    game = ROOT / "src" / "CCChaos.Game"
    map_path = game / "Data" / "Maps" / "Farm.tmj"
    data = json.loads(map_path.read_text(encoding="utf-8"))
    regions = json.loads((game / "Data" / "farmland.json").read_text(encoding="utf-8"))["regions"]
    ground = next(layer for layer in data["layers"] if layer.get("name") == "Ground")
    width, height = data["width"], data["height"]
    cells = ground["data"]
    for region in regions:
        for y in range(region["tileY"], region["tileY"] + region["height"]):
            for x in range(region["tileX"], region["tileX"] + region["width"]):
                # Variantes de grama 1..6, distribuição sem padrão de tabuleiro.
                cells[y * width + x] = 1 + ((x * 5 + y * 7 + (x * y) % 3) % 6)
    # A borda rochosa e a água ganham variação suficiente para não repetir
    # o mesmo bloco a cada 16 px. Nenhum GID muda de semântica.
    for y in range(height):
        for x in range(width):
            i = y * width + x
            gid = cells[i]
            if gid in (6, 7, 8, 9):
                # Antigos retângulos de terra solta viram pastagem contínua;
                # o solo arado real é desenhado pela camada de farming.
                cells[i] = 1 + ((x * 5 + y * 7 + (x * y) % 3) % 6)
            elif gid in (33, 34):
                cells[i] = 33 + ((x * 7 + y * 3 + (x // 3) * 5) % 8)
            elif gid in (25, 26, 27):
                cells[i] = 25 + ((x * 3 + y * 5) % 8)
            elif 17 <= gid <= 24:
                near_land = False
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if nx < 0 or ny < 0 or nx >= width or ny >= height:
                        near_land = True
                        break
                    if not (17 <= cells[ny * width + nx] <= 24):
                        near_land = True
                        break
                cells[i] = 17 + ((x * 3 + y * 5) % 4) if near_land else 21 + ((x * 5 + y * 3) % 4)
    map_path.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")


def main():
    require_owner_art_authorization("generate_phase26_art.py")
    TEX.mkdir(parents=True, exist_ok=True)
    for season, name in enumerate(["FarmTerrain", "FarmTerrainSeason1", "FarmTerrainSeason2", "FarmTerrainSeason3"]):
        save(make_farm_terrain(season), f"{name}.png")
    save(make_farmhouse_terrain(), "FarmhouseTerrain.png")
    for season, name in enumerate(["FarmProps", "FarmPropsSeason1", "FarmPropsSeason2", "FarmPropsSeason3"]):
        save(make_farm_props(season), f"{name}.png")
    save(make_props(), "Props.png")
    save(player_sheet(False), "Player.png")
    save(player_sheet(True), "Neighbor.png")
    save(tool_poses(), "ToolPoses.png")
    save(make_farming(), "Farming.png")
    save(make_combat(), "Combat.png")
    save(make_atmosphere(), "Atmosphere.png", soft_alpha=True)
    save(make_player_menu(), "PlayerMenu.png", soft_alpha=True)
    save(title_atlas(), "TitleAtlas.png", soft_alpha=True)
    save(title_landscape(), "TitleLandscape.png", soft_alpha=True)
    for season, name in enumerate(["Terrain", "TerrainSeason1", "TerrainSeason2", "TerrainSeason3"]):
        save(make_terrain(season), f"{name}.png")
    patch_farm_ground()
    contact_sheet()
    print("Fase 26: atlases gerados em", TEX)
    print("Contato:", OUT / "phase26-atlas-contact.png")


if __name__ == "__main__":
    main()
