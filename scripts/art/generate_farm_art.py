#!/usr/bin/env python3
"""Gera a arte original de primavera do Lote 6A (CCChaos).

Rota C: desenho local deliberado, pixel a pixel, determinístico. O script é a
fonte reproduzível dos PNGs finais. Nenhum asset de Stardew Valley é usado,
recortado ou recolorido.
"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw
from art_policy import require_owner_art_authorization

ROOT = Path(__file__).resolve().parents[2]
CONTENT = ROOT / "src" / "CCChaos.Game" / "Content" / "Textures"
PREVIEW = ROOT / "docs" / "art" / "6a"
TILE = 16
COLS = 8
ROWS = 8


def c(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# Paleta coesa: verdes de primavera sem neon, terrosos quentes, madeira quente,
# água azul-esverdeada e rocha fria. Poucos níveis tonais por material.
G0, G1, G2, G3, G4, G5 = (c("2E4228"), c("3A5330"), c("4C6B3B"),
                          c("5F8047"), c("77995A"), c("90AE6E"))
D0, D1, D2, D3, D4, D5 = (c("3B2B1D"), c("503823"), c("684A2F"),
                          c("825E3B"), c("9C754B"), c("B58D60"))
P0, P1, P2, P3, P4, P5 = (c("4A3D2B"), c("62523A"), c("7C6948"),
                          c("98825B"), c("B49C72"), c("CEB88E"))
W0, W1, W2, W3, W4, W5 = (c("1B3D47"), c("24525B"), c("2F666E"),
                          c("3F7F83"), c("5C9C9A"), c("8CC0B8"))
M0, M1, M2, M3 = c("2F2A1D"), c("413A28"), c("554B33"), c("6A5D40")
T0, T1, T2, T3, T4, T5 = (c("203A24"), c("2C4E2C"), c("3A6237"),
                          c("4C7A44"), c("629356"), c("7DAA6A"))
K0, K1, K2, K3, K4, K5 = (c("332218"), c("4A3120"), c("63442A"),
                          c("7E5936"), c("9A7345"), c("B78E5B"))
S0, S1, S2, S3, S4 = (c("303536"), c("414849"), c("565D5D"),
                      c("6E7574"), c("888F8C"))
G2L, G2D = c("557440"), c("435E34")
W2L, W2D = c("356F75"), c("295A62")
WHITE, WHITE_SHADE = c("E8E4D2"), c("C4C2B0")
YELLOW, YELLOW_SHADE = c("E8C45C"), c("B08A38")
PINK, PINK_LIGHT = c("D68E96"), c("ECB2B4")
STEM = c("4A6C36")
SHADOW = c("1E2C1C", 86)
SHADOW_DARK = c("182418", 110)


def canvas(w: int, h: int) -> Image.Image:
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def put(img: Image.Image, x: int, y: int, color: tuple[int, int, int, int]) -> None:
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), color)


def rect(img: Image.Image, x0: int, y0: int, x1: int, y1: int,
         color: tuple[int, int, int, int]) -> None:
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(img, x, y, color)


def line(img: Image.Image, x0: int, y0: int, x1: int, y1: int,
         color: tuple[int, int, int, int]) -> None:
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        put(img, x0, y0, color)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def ellipse_points(cx: float, cy: float, rx: float, ry: float,
                   w: int, h: int) -> set[tuple[int, int]]:
    pts: set[tuple[int, int]] = set()
    for y in range(max(0, int(math.floor(cy - ry))), min(h - 1, int(math.ceil(cy + ry))) + 1):
        for x in range(max(0, int(math.floor(cx - rx))), min(w - 1, int(math.ceil(cx + rx))) + 1):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                pts.add((x, y))
    return pts


def fill_ellipse(img: Image.Image, cx: float, cy: float, rx: float, ry: float,
                 color: tuple[int, int, int, int]) -> None:
    for x, y in ellipse_points(cx, cy, rx, ry, img.width, img.height):
        put(img, x, y, color)


def hash2(x: int, y: int, seed: int = 0) -> int:
    v = ((x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)) & 0xFFFFFFFF
    v ^= v >> 13
    return (v * 1274126177) & 0xFFFFFFFF


# ---------------------------------------------------------------------------
# Terreno
# ---------------------------------------------------------------------------

# Perfis de borda de baixa frequência: variam em corridas de 3-5 px e fecham
# em x=15 -> x=0, evitando o serrilhado de 1 px.
PROFILE_N = [3, 3, 3, 4, 4, 4, 4, 4, 3, 3, 3, 3, 2, 2, 2, 3]
PROFILE_E = [3, 3, 2, 2, 2, 3, 3, 3, 4, 4, 4, 4, 3, 3, 3, 3]
PROFILE_S = [3, 4, 4, 4, 3, 3, 3, 2, 2, 2, 3, 3, 4, 4, 4, 3]
PROFILE_W = [3, 3, 3, 3, 4, 4, 4, 3, 3, 2, 2, 2, 3, 3, 3, 3]

def blob(img: Image.Image, x: int, y: int, pattern: list[str],
         color: tuple[int, int, int, int]) -> None:
    for row, text in enumerate(pattern):
        for col, ch in enumerate(text):
            if ch == "#":
                put(img, x + col, y + row, color)


def draw_tuft(img: Image.Image, x: int, y: int, v: int = 0) -> None:
    put(img, x, y, G1)
    put(img, x - 1, y, G1)
    put(img, x + 1, y, G1)
    put(img, x, y - 1, G2)
    put(img, x - 1, y - 1, G2)
    put(img, x + 1, y - 1, G3)
    put(img, x, y - 2, G3)
    put(img, x + 1, y - 2, G4 if v != 1 else G3)
    put(img, x, y - 3, G4)


# ---------------------------------------------------------------------------
# Terreno: detalhes agrupados e embrulhados nas bordas do tile, para que a
# repetição não desenhe uma grade e as lâminas não sejam cortadas ao meio.
# ---------------------------------------------------------------------------

GRASS_PATCH = [
    ["###", "###"],
    [".##", "###"],
    ["###", "##."],
]
GRASS_CLUMPS = [
    ["###.", ".###", "..#."],
    [".##", "###", "##."],
    ["####", ".##.", "..#."],
    ["##.", "###", ".##"],
]
GRASS_BLADES = (
    ((0, 0), (0, -1), (0, -2), (1, -2)),
    ((0, 0), (0, -1), (-1, -1), (0, -2)),
    ((0, 0), (1, 0), (0, -1), (1, -1), (1, -2)),
)

# Terra/trilha: massas irregulares de 2-3 px, sem o motivo em estrela usado na
# grama. A leitura em 1x pede menos detalhe e contraste do que a grama.
SOIL_CLUMPS = [
    ["##.", "###", ".##"],
    [".##", "###", "##."],
    ["###", ".##", "..#"],
    ["##.", ".##", "###"],
]


def put_wrapped(img: Image.Image, x: int, y: int,
                color: tuple[int, int, int, int]) -> None:
    put(img, x % img.width, y % img.height, color)


def blob_wrapped(img: Image.Image, x: int, y: int, pattern: list[str],
                 color: tuple[int, int, int, int]) -> None:
    for row, text in enumerate(pattern):
        for col, ch in enumerate(text):
            if ch == "#":
                put_wrapped(img, x + col, y + row, color)


def blade_wrapped(img: Image.Image, x: int, y: int, blade: tuple[tuple[int, int], ...]) -> None:
    for i, (dx, dy) in enumerate(blade):
        put_wrapped(img, x + dx, y + dy, G1 if i == 0 else (G3 if i < len(blade) - 1 else G4))


def grass_tile(v: int) -> Image.Image:
    img = canvas(TILE, TILE)
    rect(img, 0, 0, 15, 15, G2)
    if v == 0:
        light_patches = [(9, 10)]
        dark_patches = [(3, 5)]
        dark = [(4, 7), (13, 2)]
        light = [(7, 12)]
        blades = [(2, 14), (10, 5)]
        specks = [(6, 1, G1), (14, 14, G4), (9, 7, G3)]
    elif v == 1:
        light_patches = [(4, 2)]
        dark_patches = [(11, 8)]
        dark = [(8, 5), (1, 13)]
        light = [(11, 3)]
        blades = [(6, 9), (14, 12)]
        specks = [(3, 6, G4), (9, 15, G1), (5, 11, G3)]
    else:
        light_patches = [(12, 12)]
        dark_patches = [(6, 4)]
        dark = [(3, 9), (5, 2)]
        light = [(1, 5)]
        blades = [(9, 8), (4, 14)]
        specks = [(14, 7, G1), (7, 0, G4), (11, 13, G3)]
    for x, y in light_patches:
        blob_wrapped(img, x, y, GRASS_PATCH[(x + y) % 3], G2L)
    for x, y in dark_patches:
        blob_wrapped(img, x, y, GRASS_PATCH[(x + y + 1) % 3], G2D)
    for x, y in light:
        blob_wrapped(img, x, y, GRASS_CLUMPS[(x + y) % 4], G2L)
    for x, y in dark:
        blob_wrapped(img, x, y, GRASS_CLUMPS[(x + y + 1) % 4], G2D)
    for x, y, color in specks:
        put_wrapped(img, x, y, color)
    for i, (x, y) in enumerate(blades):
        blade_wrapped(img, x, y, GRASS_BLADES[(v + i) % 3])
    return img


DIRT_PATCH = [
    ["###.", "####", ".###"],
    [".###", "####", "###."],
    ["####", ".###", ".##."],
]


def dirt_tile(v: int) -> Image.Image:
    img = canvas(TILE, TILE)
    rect(img, 0, 0, 15, 15, D2)
    if v == 0:
        light_patches = [(2, 3)]
        dark_patches = [(9, 11)]
        dark = [(5, 8)]
        light = [(12, 14)]
        pebbles = [(8, 2)]
        cracks = [(3, 14)]
    else:
        light_patches = [(10, 2)]
        dark_patches = [(3, 7)]
        dark = [(12, 9)]
        light = [(2, 13)]
        pebbles = [(11, 14)]
        cracks = [(8, 5)]
    for x, y in light_patches:
        blob_wrapped(img, x, y, DIRT_PATCH[(x + y) % 3], D3)
    for x, y in dark_patches:
        blob_wrapped(img, x, y, DIRT_PATCH[(x + y + 1) % 3], D1)
    for x, y in light:
        blob_wrapped(img, x, y, SOIL_CLUMPS[(x + y) % 4], D4)
    for x, y in dark:
        blob_wrapped(img, x, y, SOIL_CLUMPS[(x + y + 1) % 4], D1)
    for x, y in pebbles:
        put_wrapped(img, x, y, D5)
        put_wrapped(img, x + 1, y, D4)
        put_wrapped(img, x, y + 1, D1)
    for x, y in cracks:
        put_wrapped(img, x, y, D1)
        put_wrapped(img, x, y + 1, D0)
        put_wrapped(img, x + 1, y + 1, D1)
    return img


def path_tile() -> Image.Image:
    img = canvas(TILE, TILE)
    rect(img, 0, 0, 15, 15, P2)
    # Saibro pisado: manchas largas, sem linhas horizontais regulares.
    for x, y in ((1, 4),):
        blob_wrapped(img, x, y, DIRT_PATCH[(x + y) % 3], P3)
    for x, y in ((11, 2),):
        blob_wrapped(img, x, y, DIRT_PATCH[(x + y + 1) % 3], P1)
    for x, y in ((4, 7), (12, 8)):
        put_wrapped(img, x, y, P4)
        put_wrapped(img, x + 1, y, P3)
        put_wrapped(img, x, y + 1, P1)
    put_wrapped(img, 9, 5, P5)
    put_wrapped(img, 14, 14, P0)
    return img


def water_base(v: int) -> Image.Image:
    img = canvas(TILE, TILE)
    rect(img, 0, 0, 15, 15, W2)
    shift = 2 if v else 0
    # Água calma: só uma massa profunda discreta e poucas ondulações curtas.
    blob_wrapped(img, 2 + shift, 9, GRASS_PATCH[0], W2D)
    blob_wrapped(img, 12 + shift, 3, GRASS_PATCH[1], W2L)
    for x, y, length in ((2, 6, 4), (10, 10, 3), (5, 14, 3)):
        for i in range(length):
            put_wrapped(img, x + i + shift, y, W3)
        put_wrapped(img, x + shift, y - 1, W4)
        put_wrapped(img, x + length - 1 + shift, y + 1, W1)
    return img


def solid_mask(mask: int) -> list[list[bool]]:
    """True = material (terra/trilha/água); False = grama/margem."""
    solid = [[True] * TILE for _ in range(TILE)]
    for y in range(TILE):
        for x in range(TILE):
            if (mask & 1) and y < PROFILE_N[x]:
                solid[y][x] = False
            if (mask & 2) and x >= TILE - PROFILE_E[y]:
                solid[y][x] = False
            if (mask & 4) and y >= TILE - PROFILE_S[x]:
                solid[y][x] = False
            if (mask & 8) and x < PROFILE_W[y]:
                solid[y][x] = False
    return solid


def solid_at(solid: list[list[bool]], x: int, y: int, outside: bool) -> bool:
    if 0 <= x < TILE and 0 <= y < TILE:
        return solid[y][x]
    return outside


def grass_edge(img: Image.Image, solid: list[list[bool]], mask: int) -> None:
    """Pinta a faixa de grama sobre o material, com rebordo claro/escuro."""
    for y in range(TILE):
        for x in range(TILE):
            if solid[y][x]:
                continue
            near = any(solid_at(solid, x + dx, y + dy, False)
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if near:
                if solid_at(solid, x, y + 1, False):
                    color = G4       # grama acima da borda norte, iluminada
                elif solid_at(solid, x, y - 1, False):
                    color = G1       # grama abaixo da borda sul, na sombra
                elif solid_at(solid, x - 1, y, False) or solid_at(solid, x + 1, y, False):
                    color = G3
                else:
                    color = G2
            else:
                color = G2
            put(img, x, y, color)
    # Lâminas sobre o material, ancoradas nas bordas, sem dentes de 1 px.
    blades: list[tuple[int, int, tuple[int, int, int, int]]] = []
    if mask & 1:
        blades += [(3, PROFILE_N[3], G4), (9, PROFILE_N[9], G3)]
    if mask & 4:
        blades += [(5, 15 - PROFILE_S[5], G2), (12, 15 - PROFILE_S[12], G1)]
    if mask & 8:
        blades += [(PROFILE_W[4], 4, G3), (PROFILE_W[12], 12, G4)]
    if mask & 2:
        blades += [(15 - PROFILE_E[7], 7, G2), (15 - PROFILE_E[13], 13, G1)]
    for x, y, color in blades:
        put(img, x, y, color)


def material_transition_tile(mask: int, material: str) -> Image.Image:
    img = dirt_tile(0) if material == "dirt" else path_tile()
    solid = solid_mask(mask)
    if material == "dirt":
        light, mid, dark = D3, D2, D1
    else:
        light, mid, dark = P3, P2, P1
    for y in range(TILE):
        for x in range(TILE):
            if not solid[y][x]:
                continue
            # Bisel direcional: topo pega luz, base faz sombra, laterais ficam
            # em tom intermediário. Evita o contorno preto uniforme.
            if not solid_at(solid, x, y - 1, True):
                put(img, x, y, light)
            elif not solid_at(solid, x, y + 1, True):
                put(img, x, y, dark)
            elif not solid_at(solid, x - 1, y, True) or not solid_at(solid, x + 1, y, True):
                put(img, x, y, mid)
    grass_edge(img, solid, mask)
    return img


def water_transition_tile(mask: int, variant: int = 0) -> Image.Image:
    img = water_base(variant)
    solid = solid_mask(mask)
    # Água: linha d'água escura + faixa rasa; terra: barranco úmido + grama.
    for y in range(TILE):
        for x in range(TILE):
            if solid[y][x]:
                near_land = any(0 <= x + dx < TILE and 0 <= y + dy < TILE and not solid[y + dy][x + dx]
                                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if near_land:
                    put(img, x, y, W0)
                else:
                    near_shallow = any(
                        0 <= x + dx < TILE and 0 <= y + dy < TILE and not solid[y + dy][x + dx]
                        for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2),
                                       (1, 1), (-1, 1), (1, -1), (-1, -1)))
                    if near_shallow:
                        put(img, x, y, W1)
    for y in range(TILE):
        for x in range(TILE):
            if solid[y][x]:
                continue
            d1 = any(0 <= x + dx < TILE and 0 <= y + dy < TILE and solid[y + dy][x + dx]
                     for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if d1:
                put(img, x, y, M1)
                continue
            d2 = any(0 <= x + dx < TILE and 0 <= y + dy < TILE and solid[y + dy][x + dx]
                     for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1),
                                    (2, 0), (-2, 0), (0, 2), (0, -2)))
            if d2:
                # Barranco em tons de terra molhada, sem areia clara.
                put(img, x, y, M3 if (x * 3 + y) % 5 == 0 else M2)
            else:
                put(img, x, y, G2)
    # Rebordo de grama junto ao barranco, com luz vinda de cima.
    for y in range(TILE):
        for x in range(TILE):
            if solid[y][x] or img.getpixel((x, y)) != G2:
                continue
            if any(0 <= x + dx < TILE and 0 <= y + dy < TILE
                   and img.getpixel((x + dx, y + dy)) in (M1, M2, M3)
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                put(img, x, y, G4 if not solid_at(solid, x, y - 1, False) else G3)
    # Espuma pontual na linha d'água.
    for y in range(TILE):
        for x in range(TILE):
            if not solid[y][x]:
                continue
            touches = any(0 <= x + dx < TILE and 0 <= y + dy < TILE and not solid[y + dy][x + dx]
                          for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if touches and (x * 5 + y * 3) % 13 == 0:
                put(img, x, y, W4)
    # Juncos na margem.
    reeds: list[tuple[int, int]] = []
    if mask & 1:
        reeds += [(3, 5), (10, 5)]
    if mask & 4:
        reeds += [(5, 10), (12, 10)]
    if mask & 8:
        reeds += [(4, 3), (4, 12)]
    if mask & 2:
        reeds += [(11, 4), (11, 13)]
    for x, y in reeds:
        if not solid[y][x]:
            put(img, x, y - 1, G3)
            put(img, x, y - 2, G4)
    return img


def tuft_overlay() -> Image.Image:
    img = canvas(TILE, TILE)
    for x, y in ((7, 14), (8, 14), (7, 15), (8, 15)):
        put(img, x, y, SHADOW)
    draw_tuft(img, 8, 13, 0)
    draw_tuft(img, 11, 14, 2)
    put(img, 6, 12, G3)
    return img


def flowers_overlay(white: bool) -> Image.Image:
    img = canvas(TILE, TILE)
    petal = WHITE if white else YELLOW
    shade = WHITE_SHADE if white else YELLOW_SHADE
    center = YELLOW if white else c("8A5A2A")
    for i, (x, y) in enumerate(((4, 10), (8, 6), (11, 11))):
        put(img, x, y + 1, STEM)
        put(img, x, y + 2, G1)
        if i != 1:
            put(img, x + 1, y + 2, G3)
        put(img, x - 1, y - 1, petal)
        put(img, x, y - 1, petal)
        put(img, x - 1, y, shade)
        put(img, x, y, center)
        if not white:
            put(img, x + 1, y - 1, petal)
            put(img, x + 1, y, shade)
    if white:
        put(img, 12, 8, PINK)
        put(img, 3, 7, PINK_LIGHT)
    return img


def pebbles_overlay() -> Image.Image:
    img = canvas(TILE, TILE)
    for x, y, r in ((4, 12, 2), (9, 9, 1), (11, 13, 1)):
        fill_ellipse(img, x, y, r + 1, r, S1)
        fill_ellipse(img, x - 0.3, y - 0.4, r, r - 0.4, S3)
        put(img, x, y, S4)
        put(img, x + 1, y + 1, S0)
    return img


# ---------------------------------------------------------------------------
# Props
# ---------------------------------------------------------------------------

def tree_prop() -> Image.Image:
    img = canvas(48, 64)
    # Sombra de contato deslocada para sudeste, com núcleo mais denso.
    fill_ellipse(img, 25, 61, 16, 3, SHADOW)
    fill_ellipse(img, 24, 60, 10, 2, SHADOW_DARK)
    # Tronco afunilado, leve inclinação e raízes assimétricas.
    for y in range(31, 62):
        t = (y - 31) / 30
        half = 2.2 + 2.6 * t
        cx = 23.5 + 1.5 * t
        left, right = round(cx - half), round(cx + half)
        for x in range(left, right + 1):
            put(img, x, y, K2)
        put(img, left, y, K3)
        put(img, left + 1, y, K3 if y % 4 else K4)
        put(img, right - 1, y, K1)
        put(img, right, y, K0)
    for y in range(57, 62):
        spread = y - 56
        for x in range(20 - spread, 21):
            put(img, x, y, K2)
        for x in range(29, 29 + spread):
            put(img, x, y, K2)
    for x in range(14, 36):
        if img.getpixel((x, 61))[3]:
            put(img, x, 61, K0)
    # Casca: marcas verticais curtas, sem anéis horizontais empilhados.
    for x, y0, y1 in ((22, 38, 41), (25, 47, 50), (21, 52, 54), (27, 36, 38)):
        for y in range(y0, y1 + 1):
            put(img, x, y, K1)
    put(img, 26, 43, K0)
    put(img, 27, 43, K0)
    put(img, 26, 44, K1)
    put(img, 27, 44, K0)
    put(img, 26, 45, K3)
    # Copa: massas largas com vazios internos e copa cobrindo o topo do tronco.
    mask: set[tuple[int, int]] = set()
    for cx, cy, rx, ry in ((23, 18, 12, 9), (12, 20, 8, 8), (35, 22, 7, 7),
                           (17, 10, 7, 6), (30, 9, 6, 5), (9, 15, 5, 5),
                           (40, 17, 5, 5), (14, 30, 6, 5), (23, 33, 8, 4),
                           (33, 30, 6, 5)):
        mask |= ellipse_points(cx, cy, rx, ry, 48, 64)
    for cx, cy, r in ((3, 20, 2), (45, 21, 2), (8, 34, 2), (41, 34, 2),
                      (24, 2, 2), (6, 11, 2), (42, 12, 2), (20, 4, 1.5),
                      (29, 4, 1.5)):
        mask -= ellipse_points(cx, cy, r, r, 48, 64)
    # Vazios entre folhas: deixam a grama aparecer e quebram a silhueta de bola.
    for cx, cy, r in ((15, 24, 1.5), (29, 25, 1.5), (22, 19, 1),
                      (10, 17, 1), (36, 15, 1), (19, 29, 1), (33, 28, 1)):
        mask -= ellipse_points(cx, cy, r, r, 48, 64)
    for x, y in mask:
        put(img, x, y, T2)
    for x, y in mask:
        if y >= 28:
            put(img, x, y, T1)
        if y >= 33:
            put(img, x, y, T0)
        if x >= 39 and y >= 22:
            put(img, x, y, T1)
    for x, y in mask:
        if (x - 16) ** 2 + (y - 13) ** 2 <= 80:
            put(img, x, y, T3)
        if (x - 16) ** 2 + (y - 12) ** 2 <= 28:
            put(img, x, y, T4)
        if (x - 30) ** 2 + (y - 10) ** 2 <= 18:
            put(img, x, y, T3)
    # Grupos de folhas deliberados, com luz no alto/esquerda e sombra embaixo.
    leaf_marks = [(8, 15, T3), (11, 18, T3), (15, 11, T4), (18, 15, T3),
                  (21, 9, T4), (23, 13, T3), (27, 7, T3), (30, 12, T3),
                  (34, 16, T2), (37, 20, T1), (12, 23, T3), (17, 27, T2),
                  (22, 24, T3), (27, 22, T2), (31, 25, T1), (7, 21, T2),
                  (9, 19, T3), (36, 25, T1), (38, 20, T2), (29, 17, T2),
                  (19, 19, T2), (24, 18, T2)]
    for x, y, col in leaf_marks:
        if (x, y) in mask:
            put(img, x, y, col)
        if (x + 1, y) in mask:
            put(img, x + 1, y, col)
        if (x, y + 1) in mask and col in (T1, T2):
            put(img, x, y + 1, T1)
    for x, y in ((6, 24), (7, 24), (37, 14), (38, 14), (24, 31), (25, 31),
                 (12, 29), (13, 29)):
        if (x, y) in mask:
            put(img, x, y, T0)
    # Rebordo: escuro embaixo/direita, claro em cima/esquerda.
    dark: list[tuple[int, int]] = []
    light: list[tuple[int, int]] = []
    for x, y in mask:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in mask:
                (dark if dx > 0 or dy > 0 else light).append((x, y))
                break
    for x, y in dark:
        put(img, x, y, T0)
    for x, y in light:
        if (x, y) not in dark:
            put(img, x, y, T4 if y < 18 else T3)
    # Cachos pendentes que quebram a borda inferior da copa.
    for x, y in ((14, 36), (15, 36), (16, 37), (31, 35), (32, 36)):
        if (x, y) in mask:
            put(img, x, y, T1)
    return img


def bush_prop() -> Image.Image:
    img = canvas(32, 32)
    fill_ellipse(img, 16, 29, 12, 2.5, SHADOW)
    mask: set[tuple[int, int]] = set()
    for cx, cy, rx, ry in ((10, 20, 7, 6), (16, 16, 8, 7), (22, 20, 7, 6),
                           (16, 24, 8, 5), (13, 11, 5, 4), (20, 11, 5, 4)):
        mask |= ellipse_points(cx, cy, rx, ry, 32, 32)
    for cx, cy, r in ((2, 22, 2), (30, 22, 2), (16, 5, 2)):
        mask -= ellipse_points(cx, cy, r, r, 32, 32)
    # Vazios internos pequenos, para a copa não virar uma bola compacta.
    for cx, cy, r in ((12, 18, 1), (20, 20, 1), (16, 13, 1)):
        mask -= ellipse_points(cx, cy, r, r, 32, 32)
    for x, y in mask:
        put(img, x, y, T2)
    for x, y in mask:
        if y > 20 or x > 22:
            put(img, x, y, T1)
    for x, y in mask:
        if (x - 12) ** 2 + (y - 14) ** 2 <= 30:
            put(img, x, y, T3)
        if (x - 12) ** 2 + (y - 13) ** 2 <= 10:
            put(img, x, y, T4)
    for x, y, col in ((8, 15, T3), (12, 18, T3), (18, 12, T4), (21, 16, T3),
                      (24, 20, T2), (9, 22, T2), (15, 22, T3), (19, 24, T1),
                      (6, 19, T2), (25, 14, T1), (13, 9, T4), (17, 10, T3)):
        if (x, y) in mask:
            put(img, x, y, col)
        if (x + 1, y) in mask:
            put(img, x + 1, y, col)
    dark: list[tuple[int, int]] = []
    light: list[tuple[int, int]] = []
    for x, y in mask:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in mask:
                (dark if dx > 0 or dy > 0 else light).append((x, y))
                break
    for x, y in dark:
        put(img, x, y, T0)
    for x, y in light:
        if (x, y) not in dark:
            put(img, x, y, T3 if y < 16 else T2)
    for x, y, petal in ((8, 17, WHITE), (14, 12, PINK_LIGHT),
                        (21, 17, WHITE), (17, 22, PINK)):
        put(img, x, y, petal)
        put(img, x + 1, y, petal)
        put(img, x, y + 1, YELLOW if petal == WHITE else YELLOW_SHADE)
        put(img, x + 1, y + 1, WHITE_SHADE if petal == WHITE else PINK)
    return img


def rock_prop() -> Image.Image:
    img = canvas(32, 32)
    fill_ellipse(img, 16, 29, 12, 2.5, SHADOW)
    boulder = [(4, 28), (5, 20), (9, 14), (15, 11), (23, 12), (28, 17),
               (29, 25), (25, 29), (9, 29)]
    ImageDraw.Draw(img).polygon(boulder, fill=S2)
    for points, color in (
        ([(5, 20), (9, 14), (15, 11), (17, 17), (12, 22), (6, 25)], S3),
        ([(17, 17), (23, 12), (28, 17), (29, 25), (24, 22), (20, 25)], S1),
        ([(6, 25), (12, 22), (20, 25), (25, 29), (9, 29)], S1),
    ):
        ImageDraw.Draw(img).polygon(points, fill=color)
    for x, y in ((8, 16), (10, 15), (12, 14), (14, 13), (19, 15), (22, 18),
                 (25, 21), (14, 20), (18, 23)):
        put(img, x, y, S4 if (x + y) % 3 else S3)
    for x, y in ((6, 22), (8, 24), (11, 25), (17, 27), (22, 27), (26, 24), (27, 21)):
        put(img, x, y, S0)
    for x, y in ((7, 18), (8, 17), (9, 16), (11, 15), (13, 15), (6, 20), (10, 18)):
        put(img, x, y, G2 if (x + y) % 3 else G3)
    for x, y in ((8, 19), (12, 16)):
        put(img, x, y, G4)
    line(img, 15, 18, 17, 22, S0)
    line(img, 17, 22, 16, 26, S0)
    line(img, 23, 19, 21, 23, S0)
    for x, y in boulder:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if not (0 <= nx < 32 and 0 <= ny < 32) or img.getpixel((nx, ny))[3] == 0:
                put(img, x, y, S0)
                break
    return img


def log_prop() -> Image.Image:
    img = canvas(32, 32)
    fill_ellipse(img, 16, 29, 13, 2.5, SHADOW)
    ImageDraw.Draw(img).rounded_rectangle((2, 15, 29, 28), radius=5, fill=K2)
    ImageDraw.Draw(img).rounded_rectangle((3, 16, 28, 27), radius=4, fill=K2)
    for x in range(6, 29):
        if x % 5 == 0:
            put(img, x, 17, K1)
            put(img, x, 18, K1)
            put(img, x, 24, K0)
        if x % 7 == 0:
            put(img, x, 20, K3)
    for x, y in ((9, 19), (13, 22), (17, 18), (21, 23), (25, 20)):
        put(img, x, y, K1)
    fill_ellipse(img, 7, 21.5, 4.5, 6.5, K3)
    fill_ellipse(img, 7, 21.5, 3, 5, K4)
    fill_ellipse(img, 7, 21.5, 1.5, 3, K2)
    put(img, 7, 21, K1)
    put(img, 8, 21, K1)
    for x, y in ((12, 16), (13, 16), (14, 17), (18, 16), (19, 17), (23, 17)):
        put(img, x, y, G2 if (x + y) % 3 else G3)
    put(img, 13, 15, G3)
    put(img, 18, 15, G4)
    for x in range(32):
        for y in range(32):
            if img.getpixel((x, y))[3] == 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < 32 and 0 <= ny < 32) or img.getpixel((nx, ny))[3] == 0:
                    put(img, x, y, K0)
                    break
    return img


def fence_h() -> Image.Image:
    img = canvas(16, 16)
    for y in (4, 10):
        for x in range(16):
            put(img, x, y, K4 if x % 4 else K3)
            put(img, x, y + 1, K1)
    rect(img, 6, 3, 9, 15, K2)
    rect(img, 6, 3, 6, 15, K4)
    rect(img, 9, 3, 9, 15, K0)
    put(img, 7, 2, K3)
    put(img, 8, 2, K3)
    put(img, 7, 15, K1)
    put(img, 8, 15, K1)
    put(img, 7, 5, S3)
    put(img, 9, 5, S0)
    put(img, 7, 11, S3)
    put(img, 9, 11, S0)
    return img


def fence_v() -> Image.Image:
    img = canvas(16, 16)
    for x in (4, 10):
        for y in range(16):
            put(img, x, y, K4 if y % 4 else K3)
            put(img, x + 1, y, K1)
    rect(img, 6, 5, 9, 15, K2)
    rect(img, 6, 5, 6, 15, K4)
    rect(img, 9, 5, 9, 15, K0)
    put(img, 7, 4, K3)
    put(img, 8, 4, K3)
    put(img, 7, 15, K1)
    put(img, 8, 15, K1)
    put(img, 4, 7, S3)
    put(img, 4, 9, S0)
    put(img, 11, 7, S3)
    put(img, 11, 9, S0)
    return img


def fence_corner() -> Image.Image:
    img = canvas(16, 16)
    # Trilhos vindos do oeste e do norte; poste no encontro.
    for y in (4, 10):
        for x in range(10):
            put(img, x, y, K4 if x % 4 else K3)
            put(img, x, y + 1, K1)
    for x in (4, 10):
        for y in range(10):
            put(img, x, y, K4 if y % 4 else K3)
            put(img, x + 1, y, K1)
    rect(img, 6, 5, 9, 15, K2)
    rect(img, 6, 5, 6, 15, K4)
    rect(img, 9, 5, 9, 15, K0)
    put(img, 7, 4, K3)
    put(img, 8, 4, K3)
    put(img, 7, 15, K1)
    put(img, 8, 15, K1)
    put(img, 7, 5, S3)
    put(img, 9, 5, S0)
    return img


def fence_post() -> Image.Image:
    img = canvas(16, 16)
    rect(img, 6, 4, 9, 15, K2)
    rect(img, 6, 4, 6, 15, K4)
    rect(img, 9, 4, 9, 15, K0)
    put(img, 7, 3, K3)
    put(img, 8, 3, K3)
    put(img, 7, 2, K3)
    put(img, 8, 2, K3)
    put(img, 7, 15, K1)
    put(img, 8, 15, K1)
    put(img, 7, 8, S3)
    put(img, 9, 8, S0)
    return img


def sign_prop() -> Image.Image:
    img = canvas(16, 32)
    rect(img, 7, 17, 9, 31, K2)
    rect(img, 7, 17, 7, 31, K4)
    rect(img, 9, 17, 9, 31, K0)
    ImageDraw.Draw(img).rounded_rectangle((1, 8, 14, 19), radius=1, fill=K3)
    rect(img, 2, 9, 13, 18, K3)
    rect(img, 2, 9, 13, 9, K5)
    rect(img, 2, 18, 13, 18, K1)
    rect(img, 1, 10, 1, 17, K2)
    rect(img, 14, 10, 14, 17, K1)
    for x, y in ((6, 13), (7, 12), (8, 12), (9, 13), (8, 14), (7, 14)):
        put(img, x, y, G2)
    put(img, 8, 13, G3)
    put(img, 9, 12, G4)
    put(img, 4, 11, S3)
    put(img, 11, 11, S3)
    put(img, 4, 16, S0)
    put(img, 11, 16, S0)
    return img


# ---------------------------------------------------------------------------
# Montagem dos atlas
# ---------------------------------------------------------------------------

TERRAIN_INDEX = {
    "grass_0": 0, "grass_1": 1, "grass_2": 2,
    "dirt_0": 3, "dirt_1": 4,
    "path_center": 5,
    "path_mask_0": 6,
    "dirt_mask_0": 22,
    "water_mask_0": 38,
    "water_center_b": 54,
    "tuft": 55, "flowers_white": 56, "flowers_yellow": 57, "pebbles": 58,
}


def paste_tile(atlas: Image.Image, tile: Image.Image, index: int) -> None:
    atlas.alpha_composite(tile, ((index % COLS) * TILE, (index // COLS) * TILE))


def build_terrain_atlas() -> Image.Image:
    atlas = canvas(COLS * TILE, ROWS * TILE)
    paste_tile(atlas, grass_tile(0), 0)
    paste_tile(atlas, grass_tile(1), 1)
    paste_tile(atlas, grass_tile(2), 2)
    paste_tile(atlas, dirt_tile(0), 3)
    paste_tile(atlas, dirt_tile(1), 4)
    paste_tile(atlas, path_tile(), 5)
    for mask in range(16):
        paste_tile(atlas, material_transition_tile(mask, "path"), 6 + mask)
        paste_tile(atlas, material_transition_tile(mask, "dirt"), 22 + mask)
        paste_tile(atlas, water_transition_tile(mask), 38 + mask)
    paste_tile(atlas, water_transition_tile(0, variant=1), 54)
    paste_tile(atlas, tuft_overlay(), 55)
    paste_tile(atlas, flowers_overlay(True), 56)
    paste_tile(atlas, flowers_overlay(False), 57)
    paste_tile(atlas, pebbles_overlay(), 58)
    return atlas


def build_props_atlas() -> Image.Image:
    atlas = canvas(COLS * TILE, ROWS * TILE)
    atlas.alpha_composite(tree_prop(), (0, 0))
    atlas.alpha_composite(bush_prop(), (48, 0))
    atlas.alpha_composite(rock_prop(), (80, 0))
    atlas.alpha_composite(log_prop(), (48, 32))
    atlas.alpha_composite(fence_h(), (0, 64))
    atlas.alpha_composite(fence_v(), (16, 64))
    atlas.alpha_composite(fence_corner(), (32, 64))
    atlas.alpha_composite(fence_post(), (48, 64))
    atlas.alpha_composite(sign_prop(), (64, 64))
    return atlas


# ---------------------------------------------------------------------------
# Cena de amostra 12x9
# ---------------------------------------------------------------------------

SCENE_W, SCENE_H = 12, 9

DIRT = {(3, 2), (4, 2), (5, 2), (6, 2),
        (2, 3), (3, 3), (4, 3), (5, 3), (6, 3), (7, 3),
        (2, 4), (3, 4), (4, 4), (5, 4), (6, 4), (7, 4),
        (3, 5), (4, 5), (5, 5), (6, 5)}
PATH = {(0, 4), (1, 4), (2, 4), (0, 5), (0, 6)}
WATER = {(8, 1), (9, 1), (10, 1),
         (8, 2), (9, 2), (10, 2)}
EARTH = DIRT | PATH

# Detalhes concentrados perto de caminho, água, cerca e árvore; o centro do
# gramado fica limpo para leitura de cultivo e circulação.
DETAILS = {
    (6, 0): "tuft", (7, 1): "flowers_white", (0, 2): "flowers_yellow",
    (1, 5): "tuft", (5, 6): "pebbles", (4, 7): "tuft",
    (3, 8): "flowers_white", (11, 4): "flowers_white",
    (11, 6): "tuft", (9, 7): "pebbles",
}


def scene_tile(atlas: Image.Image, col: int, row: int) -> Image.Image:
    neighbours = ((0, -1), (1, 0), (0, 1), (-1, 0))
    if (col, row) in WATER:
        mask = 0
        for bit, (dx, dy) in enumerate(neighbours):
            if (col + dx, row + dy) not in WATER:
                mask |= 1 << bit
        index = TERRAIN_INDEX["water_center_b"] if mask == 0 else 38 + mask
    elif (col, row) in EARTH:
        mask = 0
        for bit, (dx, dy) in enumerate(neighbours):
            if (col + dx, row + dy) not in EARTH:
                mask |= 1 << bit
        base = TERRAIN_INDEX["path_mask_0"] if (col, row) in PATH else TERRAIN_INDEX["dirt_mask_0"]
        index = base + mask
    else:
        index = hash2(col, row, 7) % 3
    sx, sy = (index % COLS) * TILE, (index // COLS) * TILE
    return atlas.crop((sx, sy, sx + TILE, sy + TILE))


def compose_scene(terrain: Image.Image, props: Image.Image, player_path: Path) -> Image.Image:
    scene = Image.new("RGBA", (SCENE_W * TILE, SCENE_H * TILE), G2)
    for row in range(SCENE_H):
        for col in range(SCENE_W):
            scene.alpha_composite(scene_tile(terrain, col, row), (col * TILE, row * TILE))
    for (col, row), name in DETAILS.items():
        if (col, row) in EARTH or (col, row) in WATER:
            continue
        index = TERRAIN_INDEX[name]
        sx, sy = (index % COLS) * TILE, (index // COLS) * TILE
        scene.alpha_composite(terrain.crop((sx, sy, sx + TILE, sy + TILE)), (col * TILE, row * TILE))

    def prop(rect: tuple[int, int, int, int], x: int, y: int) -> None:
        scene.alpha_composite(props.crop(rect), (x, y))

    # Cerca ao norte do canteiro (base y=32). O trecho reto usa fence_h em
    # todas as células: os trilhos chegam às bordas e os postes ficam no centro.
    for col in range(5):
        prop((0, 64, 16, 80), col * TILE, 16)
    # Jogador existente, apenas para aferir escala (base y=80).
    player = Image.open(player_path).convert("RGBA").crop((1, 1, 17, 17))
    scene.alpha_composite(player, (4 * TILE, 4 * TILE))
    # Árvore (base y=128), depois a linha de props ao sul (base y=144).
    prop((0, 0, 48, 64), 9 * TILE + 8 - 24, (7 + 1) * TILE - 64)
    prop((48, 0, 80, 32), 1 * TILE + 8 - 16, (8 + 1) * TILE - 32)
    prop((80, 0, 112, 32), 3 * TILE + 8 - 16, (8 + 1) * TILE - 32)
    prop((48, 32, 80, 64), 5 * TILE + 8 - 16, (8 + 1) * TILE - 32)
    prop((64, 64, 80, 96), 7 * TILE + 8 - 8, (8 + 1) * TILE - 32)
    return scene


def checkerboard(width: int, height: int, size: int = 8) -> Image.Image:
    img = Image.new("RGBA", (width, height), (196, 196, 196, 255))
    draw = ImageDraw.Draw(img)
    for y in range(0, height, size):
        for x in range(0, width, size):
            if ((x // size) + (y // size)) % 2:
                draw.rectangle((x, y, x + size - 1, y + size - 1), fill=(160, 160, 160, 255))
    return img


def atlas_preview(atlas: Image.Image, scale: int = 4) -> Image.Image:
    background = checkerboard(atlas.width * scale, atlas.height * scale, scale * 2)
    background.alpha_composite(atlas.resize((atlas.width * scale, atlas.height * scale),
                                            Image.Resampling.NEAREST))
    return background


def fence_preview(props: Image.Image) -> Image.Image:
    scene = Image.new("RGBA", (6 * TILE, 4 * TILE), G2)
    # Canto oeste+norte: trilho horizontal à esquerda e vertical acima.
    scene.alpha_composite(props.crop((32, 64, 48, 80)), (1 * TILE, 1 * TILE))
    scene.alpha_composite(props.crop((0, 64, 16, 80)), (0, 1 * TILE))
    scene.alpha_composite(props.crop((16, 64, 32, 80)), (1 * TILE, 0))
    # Trecho reto contínuo: fence_h em todas as células; os trilhos se tocam
    # nas bordas e os postes ficam a cada 16 px. fence_post é um poste isolado.
    for col in range(1, 5):
        scene.alpha_composite(props.crop((0, 64, 16, 80)), (col * TILE, 3 * TILE))
    return scene.resize((scene.width * 4, scene.height * 4), Image.Resampling.NEAREST)


def write_manifest(terrain: Image.Image, props: Image.Image) -> None:
    lines = [
        "CCChaos — Lote 6A — inventário de arte",
        "Gerado por scripts/art/generate_farm_art.py (fonte reproduzível).",
        "",
        f"FarmTerrain.png: {terrain.width}x{terrain.height} RGBA; grade 16x16; {COLS} colunas.",
        "  0-2   grass_0..2 (variações)",
        "  3-4   dirt_0..1",
        "  5     path_center",
        "  6-21  path_mask_0..15",
        "  22-37 dirt_mask_0..15",
        "  38-53 water_mask_0..15",
        "  54    water_center_b",
        "  55    tuft (overlay alfa)",
        "  56    flowers_white (overlay alfa)",
        "  57    flowers_yellow (overlay alfa)",
        "  58    pebbles (overlay alfa)",
        "  máscara: bit0=N, bit1=E, bit2=S, bit3=W; bit ligado = lado com grama",
        "  (dirt/path) ou lado com terra (water).",
        "",
        f"FarmProps.png: {props.width}x{props.height} RGBA; grade 16x16; {COLS} colunas.",
        "  tree         source=(0,0,48,64)    anchor=(24,64) FeetY=64  3x4 tiles; colisão prevista 2x2 na base",
        "  bush         source=(48,0,32,32)   anchor=(16,32) FeetY=32  2x2 tiles",
        "  rock         source=(80,0,32,32)   anchor=(16,32) FeetY=32  2x2 tiles (visual 32x24)",
        "  log          source=(48,32,32,32)  anchor=(16,32) FeetY=32  2x2 tiles",
        "  fence_h      source=(0,64,16,16)   anchor=(8,16)  FeetY=16  1x1; trilhos E-W contínuos",
        "  fence_v      source=(16,64,16,16)  anchor=(8,16)  FeetY=16  1x1; trilhos N-S contínuos",
        "  fence_corner source=(32,64,16,16)  anchor=(8,16)  FeetY=16  1x1; liga W+N",
        "  fence_post   source=(48,64,16,16)  anchor=(8,16)  FeetY=16  1x1; poste isolado, não conecta trilhos",
        "  sign         source=(64,64,16,32)  anchor=(8,32)  FeetY=32  1x1 (visual 16x24)",
        "  cerca: fence_h/fence_v encostam trilho com trilho nas bordas; fence_corner",
        "  só liga W+N. Não há variantes espelhadas nem autotiling; o 6B deve",
        "  escolher a orientação ou acrescentar peças espelhadas em novo lote.",
        "",
        "Paleta principal:",
        "  grama   " + " ".join(h for h in ("#2E4228", "#3A5330", "#4C6B3B", "#5F8047", "#77995A", "#90AE6E")),
        "  terra   " + " ".join(h for h in ("#3B2B1D", "#503823", "#684A2F", "#825E3B", "#9C754B", "#B58D60")),
        "  trilha  " + " ".join(h for h in ("#4A3D2B", "#62523A", "#7C6948", "#98825B", "#B49C72", "#CEB88E")),
        "  água    " + " ".join(h for h in ("#1B3D47", "#24525B", "#2F666E", "#3F7F83", "#5C9C9A", "#8CC0B8")),
        "  folhagem " + " ".join(h for h in ("#203A24", "#2C4E2C", "#3A6237", "#4C7A44", "#629356", "#7DAA6A")),
        "  madeira " + " ".join(h for h in ("#332218", "#4A3120", "#63442A", "#7E5936", "#9A7345", "#B78E5B")),
        "  rocha   " + " ".join(h for h in ("#303536", "#414849", "#565D5D", "#6E7574", "#888F8C")),
        "  variações internas de baixo contraste: grama #557440 #435E34; água #356F75 #295A62",
        "",
        "Amostra: 12x9 tiles (192x144), 1x e 4x, com o jogador existente apenas para escala.",
        "Proveniência: desenho original deste repositório; nenhum asset de Stardew Valley.",
    ]
    (PREVIEW / "manifest.txt").write_text("\n".join(lines) + "\n", encoding="utf-8")


def main() -> None:
    require_owner_art_authorization("generate_farm_art.py")
    CONTENT.mkdir(parents=True, exist_ok=True)
    PREVIEW.mkdir(parents=True, exist_ok=True)

    terrain = build_terrain_atlas()
    props = build_props_atlas()
    terrain.save(CONTENT / "FarmTerrain.png")
    props.save(CONTENT / "FarmProps.png")

    scene = compose_scene(terrain, props, CONTENT / "Player.png")
    scene.save(PREVIEW / "scene_sample_1x.png")
    scene.resize((scene.width * 4, scene.height * 4), Image.Resampling.NEAREST).save(
        PREVIEW / "scene_sample_4x.png")
    atlas_preview(terrain).save(PREVIEW / "farm_terrain_atlas_4x.png")
    atlas_preview(props).save(PREVIEW / "farm_props_atlas_4x.png")
    fence_preview(props).save(PREVIEW / "fence_preview_4x.png")
    write_manifest(terrain, props)
    print("FarmTerrain", terrain.size, "FarmProps", props.size, "scene", scene.size)
    print("previews em", PREVIEW)


if __name__ == "__main__":
    main()
