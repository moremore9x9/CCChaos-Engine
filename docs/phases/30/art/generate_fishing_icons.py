#!/usr/bin/env python3
"""Gera o atlas provisório original de ícones da Fase 30 — Pesca.

Pixel art autoral do agente (sem modelos externos, sem assets de terceiros,
sem cópia de Stardew Valley). Matrizes ASCII 16x16, paleta própria, alfa binário.
"""
from __future__ import annotations

import hashlib
import sys
from pathlib import Path

from PIL import Image

CELL = 16
COLS = 8
ROWS = 4
WIDTH = COLS * CELL
HEIGHT = ROWS * CELL

# Paleta base reutilizada quando o ícone não sobrescreve um caractere.
BASE = {
    "K": "#1e1a2b",  # contorno escuro (índigo/aubergine)
    "k": "#332c44",  # contorno suave
    ".": None,
}

ICONS: list[tuple[str, dict[str, str | None], list[str]]] = []


def icon(name: str, palette: dict[str, str | None], rows: list[str]) -> None:
    ICONS.append((name, palette, rows))


# ---------------------------------------------------------------------------
# 0 — bambooRod
# ---------------------------------------------------------------------------
icon(
    "bambooRod",
    {
        "K": "#221c2b", "B": "#e4bb69", "b": "#b5823f", "d": "#74502c",
        "G": "#6ca551", "g": "#3d6d3f", "L": "#ece8d2", "H": "#c9d2de",
        "W": "#f8f0d0",
    },
    [
        "................",
        "...........KK...",
        "..........KWBK..",
        ".........KBbKK..",
        "........KBbK....",
        ".......KdBbK....",
        "......KBBbK.....",
        ".....KBBbK......",
        "....KdBbK.......",
        "...KBBbK........",
        "..KGBbK.........",
        ".KGgBK..........",
        "KGgGgK..........",
        "KGGgK...........",
        ".KKK............",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 1 — fiberglassRod
# ---------------------------------------------------------------------------
icon(
    "fiberglassRod",
    {
        "K": "#1b2330", "T": "#9be3d8", "t": "#45a5a0", "d": "#23606a",
        "G": "#efdca9", "g": "#b38a52", "R": "#f0bd4f", "r": "#a66c2a",
        "L": "#e9e8dc", "B": "#7fcfc4",
    },
    [
        "................",
        "............KK..",
        "...........KTTK.",
        "..........KTtK..",
        ".........KTTtK..",
        "........KTtK....",
        ".......KTTtK....",
        "......KTtK......",
        ".....KTTtK......",
        "....KdTtK.......",
        "...KRRBK........",
        "..KRRrGK........",
        "..KGGgK.........",
        ".KGgGK..........",
        "..KKK...........",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 2 — carbonRod
# ---------------------------------------------------------------------------
icon(
    "carbonRod",
    {
        "K": "#12141f", "L": "#aeb9cf", "M": "#5a6580", "D": "#2a3047",
        "R": "#e5493f", "r": "#982c32", "S": "#d6dde8", "s": "#7a8699",
    },
    [
        "................",
        "............KK..",
        "...........KLK..",
        "..........KMDK..",
        ".........KMDK...",
        "........KMDK....",
        ".......KMDK.....",
        "......KMDK......",
        ".....KMDK.......",
        "....KMDK........",
        "...RKMDK........",
        "..RKKsSK........",
        ".KrRKKSK........",
        ".KrKKK..........",
        "..K.............",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 3 — bait
# ---------------------------------------------------------------------------
icon(
    "bait",
    {
        "K": "#231a24", "T": "#c9d5db", "t": "#7f96a0", "d": "#4a5d69",
        "L": "#f2e5bd", "R": "#c95246", "W": "#f8b5b1", "w": "#e26c7d",
        "p": "#ad425c", "b": "#8a5a3a", "G": "#5a8c56",
    },
    [
        "................",
        "......KKK.......",
        ".....KWWpK......",
        "....KWwwpK..KK..",
        "...KKwwpK..KTTK.",
        "..KTTKKKK.KTttK.",
        "..KTtTTTTKTTtK..",
        ".KTtLLLLLLKtK...",
        ".KtLRRRRLLKK....",
        ".KtLRRRRLLtK....",
        ".KTtLLLLLtK.....",
        "..KTtTTTtTK.....",
        "..KttdddttK.....",
        "...KKKKKKK......",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 4 — lureBait
# ---------------------------------------------------------------------------
icon(
    "lureBait",
    {
        "K": "#201825", "S": "#e8edf0", "s": "#8e9aa8", "R": "#e6494e",
        "r": "#a32f3d", "Y": "#ffd05a", "y": "#f08b3a", "P": "#f78fb3",
        "p": "#c95484", "H": "#ffffff", "M": "#b8c2cf",
    },
    [
        "................",
        "..........KKK...",
        ".........KSSSK..",
        "........KSHPPK..",
        ".......KSHPPpK..",
        "......KRRPppK...",
        ".....KRYRppK....",
        "....KRYyppK.....",
        "...KRYyRK.......",
        "..KRYyRK........",
        "..KSyRK.........",
        ".KKSKK..........",
        ".KHK............",
        "..KMK...........",
        "...KMKK.........",
        "....KKK.........",
    ],
)

# ---------------------------------------------------------------------------
# 5 — treasureBait
# ---------------------------------------------------------------------------
icon(
    "treasureBait",
    {
        "K": "#241a2e", "G": "#f6c84c", "g": "#b57a2a", "H": "#fff1a8",
        "C": "#6fe0dc", "c": "#2a8b96", "P": "#8d6bd1", "p": "#5b3d96",
        "S": "#c9d2de", "W": "#ffffff",
    },
    [
        ".......H........",
        "......HGH.......",
        ".....KGGGK......",
        "....KGHGGgK.....",
        "...KGGCCCgK.....",
        "...KGCCcCgK.....",
        "...KGGCCcgK.....",
        "...KGGGgggK.....",
        "....KGGgKK......",
        "...KKGgK........",
        "..KPKgK.........",
        ".KPPK...........",
        ".KPK............",
        "..K.KK..........",
        "....KK..........",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 6 — bobber
# ---------------------------------------------------------------------------
icon(
    "bobber",
    {
        "K": "#211a28", "R": "#e64c4c", "r": "#ff8a7a", "W": "#f7f2e2",
        "w": "#c9c6b8", "L": "#e9e8da", "S": "#b8c2cf", "A": "#6fb6d6",
        "a": "#3c7a9e", "H": "#ffffff",
    },
    [
        "......KK........",
        ".....KRRK.......",
        ".....KrrK.......",
        "......KK........",
        "....KKWWKK......",
        "...KRRRRRRK.....",
        "..KRrrRRRRRK....",
        "..KRRRRRRRRK....",
        "..KWWWWWWWWK....",
        "..KWWWWWWWWK....",
        "..KwwWWWWwwK....",
        "...KwwwwwwK.....",
        "....KKKKKK......",
        "......KSSK......",
        ".....KSSKK......",
        "....AAKKaa......",
    ],
)

# ---------------------------------------------------------------------------
# 7 — spinnerTackle
# ---------------------------------------------------------------------------
icon(
    "spinnerTackle",
    {
        "K": "#1e1a29", "S": "#d7e0e6", "s": "#8b98a6", "C": "#e8914a",
        "c": "#a85a2a", "G": "#64b75b", "g": "#2f6e3f", "R": "#e04d4d",
        "H": "#ffffff", "M": "#b9c4d0",
    },
    [
        "............KK..",
        "...........KSSK.",
        "..........KSHSSK",
        ".........KSHSSsK",
        "........KSSSsK..",
        ".......KSSsK....",
        "......KSSsKK....",
        ".....KKsKK......",
        "....KCRGGK......",
        "...KCRGGK.......",
        "..KKcKKK........",
        ".KHK.K..........",
        ".KHK.KK.........",
        "..K.KHK.........",
        "....KHK.........",
        ".....K..........",
    ],
)

# ---------------------------------------------------------------------------
# 8 — crabPot
# ---------------------------------------------------------------------------
icon(
    "crabPot",
    {
        "K": "#211a28", "W": "#d6b079", "w": "#a37445", "d": "#66442b",
        "M": "#c9d1d6", "m": "#6c7680", "R": "#e26b4a", "r": "#a84435",
        "D": "#2b2428", "B": "#6fb6d6",
    },
    [
        "....KK..........",
        "...KRRK...KKK...",
        "...KrrK..KMMMK..",
        "....KK..KMwMwMK.",
        "....K...KwwwwwK.",
        "...KK...KWMwMWK.",
        "..KMMKKKKKMMMKK.",
        "..KMwMwMwMwMwMK.",
        ".KMwdddddddwMwK.",
        ".KwdwdddddwdwwK.",
        ".KwdwKddKwdwwwK.",
        ".KwddKddKdwddwK.",
        ".KwwwwwwwwwwwdK.",
        "..KKKKKKKKKKKK..",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 9 — carp
# ---------------------------------------------------------------------------
icon(
    "carp",
    {
        "K": "#221c22", "G": "#d6bb62", "g": "#a58a3f", "d": "#6e5a2c",
        "Y": "#f0dea0", "F": "#cf8340", "f": "#93542f", "E": "#ffffff",
        "e": "#2a2024", "W": "#fff0b8",
    },
    [
        "................",
        "................",
        "................",
        "...........KGGK.",
        "..KKKK....KGgGK.",
        ".KGGGGKKKKGggK..",
        "KGGEeGGGGGGggK..",
        "KGGgggggggFFgK..",
        ".KggggddggFFfK..",
        "..KYYYddgFFK....",
        "...KYYYYKK......",
        "....KKKK........",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 10 — sunfish
# ---------------------------------------------------------------------------
icon(
    "sunfish",
    {
        "K": "#231c28", "Y": "#ffe169", "y": "#f2b83c", "o": "#d97b2c",
        "W": "#fff0c0", "B": "#3f93a3", "b": "#2a6675", "E": "#ffffff",
        "e": "#2a2024", "F": "#e8963a", "f": "#b56526",
    },
    [
        "................",
        "......KKKK......",
        ".....KYYYYK.....",
        "....KYYyBYYK....",
        "..KKYYyBYYyKK...",
        ".KYYBYYyYYyYYK..",
        "KYYEeYyYYyYYyKK.",
        "KYYBoYyYYyYYyFKK",
        ".KYyYyBYYyYYyFfK",
        "..KKYyYyYYyKKK..",
        "....KYYyYYK.....",
        ".....KKKKK......",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 11 — bass
# ---------------------------------------------------------------------------
icon(
    "bass",
    {
        "K": "#1f231d", "G": "#9fbf58", "g": "#6a8f3d", "d": "#354f2e",
        "Y": "#e6dfae", "F": "#d6a945", "f": "#9a6e2e", "E": "#ffffff",
        "e": "#1d241d", "W": "#d9e89a",
    },
    [
        "................",
        ".....K.K.K......",
        "....KGKGKGK.....",
        "...KGGGGGGGK....",
        "..KGGGGGGGGGKK..",
        ".KGGEGGGGGGGgGK.",
        "KGGEeGddddGGgKgK",
        "KGGGGGddddgGgK..",
        ".KggggddddggFFK.",
        "..KKgggggggFFfK.",
        "...KYYYYYggFFK..",
        "....KKKKKKKK....",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 12 — catfish
# ---------------------------------------------------------------------------
icon(
    "catfish",
    {
        "K": "#201d22", "G": "#a08c6f", "g": "#6f6150", "d": "#453c34",
        "Y": "#dccba6", "W": "#e9dcc0", "E": "#ffffff", "e": "#241e1c",
        "F": "#8a7458", "f": "#5c4f40",
    },
    [
        "................",
        "................",
        "......KKKK......",
        "....KKGGGGKK....",
        "..KKGGGGGGGGKK..",
        ".KGGGGGGGGGGGGK.",
        "WKGGEeGGGGGGGGGK",
        "WKgGGGGgggggFFK.",
        ".WKggggggggFFfK.",
        "..WKKggggggFFK..",
        "...KYYYYgKKK....",
        "....KKKKK.......",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 13 — trout
# ---------------------------------------------------------------------------
icon(
    "trout",
    {
        "K": "#1d2421", "G": "#5c8a6a", "g": "#8fae7c", "C": "#c2d6a4",
        "P": "#e07b86", "p": "#b35262", "Y": "#f2ecd2", "D": "#334c3f",
        "F": "#c8964e", "f": "#8e6532", "E": "#ffffff", "e": "#1c2420",
    },
    [
        "................",
        "................",
        "................",
        "...........KGGK.",
        "..KKKK....KGgGK.",
        ".KGGGGKKKKGggK..",
        "KGGEeGGGGGGggK..",
        "KGGPPPPPPPPFgK..",
        ".KggPPpPPpFFfK..",
        "..KKCCCCCCFFK...",
        "...KKYYYYKK.....",
        ".....KKKK.......",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 14 — pike
# ---------------------------------------------------------------------------
icon(
    "pike",
    {
        "K": "#1e211c", "G": "#a9be5c", "g": "#6f8838", "d": "#3e532c",
        "Y": "#e7dea8", "F": "#c98d3d", "f": "#8e5d2b", "E": "#ffffff",
        "e": "#1b211a", "W": "#dbe89a",
    },
    [
        "................",
        "................",
        "................",
        "................",
        "......KKKK......",
        ".KKKKGGGGGKKK...",
        "KGGGGGGGGGGGgKK.",
        "KGEeGddddgggggGK",
        ".KGGggggggggFFK.",
        "..KKYYYYgggFFfK.",
        "...KKKKKKKKK....",
        "................",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 15 — salmon
# ---------------------------------------------------------------------------
icon(
    "salmon",
    {
        "K": "#221b1e", "S": "#ffb07a", "s": "#ee774f", "d": "#a8442e",
        "G": "#7a9a62", "g": "#5a7a4a", "Y": "#ffe0b8", "F": "#d45c3e", "f": "#973a2a",
        "E": "#ffffff", "e": "#2a1c1e",
    },
    [
        "................",
        "......KKKK......",
        "....KKGGGGKK....",
        "..KKGGGsssGKK...",
        ".KGGEeGsssssGKK.",
        "KGGGGGGsssssdgGK",
        "KGGGssssssddFFK.",
        ".KGssssssssFFfK.",
        "..KKsssssssFFK..",
        "...KYYYYYssKK...",
        "....KKKKKKK.....",
        "................",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 16 — sturgeon
# ---------------------------------------------------------------------------
icon(
    "sturgeon",
    {
        "K": "#211e1c", "G": "#a39276", "g": "#7b6a52", "d": "#4f4437",
        "Y": "#e2d7bd", "C": "#f0e7cf", "F": "#7a5c42", "f": "#594231",
        "E": "#ffffff", "e": "#231d1a",
    },
    [
        "................",
        "................",
        ".............KK.",
        "...........KKGC.",
        ".KKKKKKKKKKGGgK.",
        "KGGCGGGGCGGGGgK.",
        "KGEeGgCgCgFFgK..",
        "KggggggggggFfK..",
        ".KKYYYYYgggFFK..",
        "..KKKKKKKKKK....",
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 17 — flounder
# ---------------------------------------------------------------------------
icon(
    "flounder",
    {
        "K": "#241d19", "G": "#c79c63", "g": "#9a7447", "d": "#674c30",
        "Y": "#ead6a8", "O": "#55402a", "F": "#d9b57a", "f": "#a38153",
        "E": "#ffffff", "e": "#241b15",
    },
    [
        "................",
        "................",
        "................",
        "...........KKK..",
        "....KKKKKKKGGK..",
        "..KKGGGGGGGGgK..",
        ".KGGEeGOGOGGgK..",
        ".KGGGGGGGGGGgKK.",
        ".KggOGOgOGgggFFK",
        "..KggggggggggFFK",
        "...KKYYYYYgggKK.",
        ".....KKKKKKK....",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 18 — herring
# ---------------------------------------------------------------------------
icon(
    "herring",
    {
        "K": "#1c2029", "B": "#5b8fb8", "b": "#35648a", "S": "#d8e4eb",
        "s": "#a9bcc9", "Y": "#f2f6f7", "D": "#233f5c", "E": "#ffffff",
        "e": "#1c2430", "F": "#9fc0d2", "f": "#6d93ad", "G": "#a9d0e4",
    },
    [
        "................",
        "................",
        "................",
        "................",
        "...........KKK..",
        "...KKKK...KBbK..",
        ".KKBBBBKKKBbK...",
        "KGBEeBSSSSSbK...",
        "KbSSSSSSSSsFFK..",
        ".KsssSSSSsFFK...",
        "..KKYYYYsFFK....",
        "....KKKKKK......",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 19 — perch
# ---------------------------------------------------------------------------
icon(
    "perch",
    {
        "K": "#212018", "Y": "#c9c652", "y": "#989a3c", "d": "#4f5e2f",
        "O": "#e17632", "o": "#a34e22", "C": "#eee8b0", "E": "#ffffff",
        "e": "#231f18", "F": "#e0913c", "f": "#a85d27", "g": "#7d8a38",
    },
    [
        "................",
        "....K.K.K.K.....",
        "...KYKYKYKYK....",
        "...KYYyYYyYYK...",
        "..KKYYdYYdYYKK..",
        ".KYYEYdYYdYYYYK.",
        "KYYEeYdYYdYYYYgK",
        "KYYyYYdYYdYYyFFK",
        ".KKyyydyydyyFFK.",
        "..KKgggggggFFfK.",
        "...KKCOOOOFFfK..",
        ".....KKKKKKK....",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 20 — eel
# ---------------------------------------------------------------------------
icon(
    "eel",
    {
        "K": "#1d241f", "G": "#6d8a4e", "g": "#496238", "d": "#2d3f2c",
        "Y": "#c9c47a", "F": "#93a85c", "f": "#5f7440", "E": "#ffffff",
        "e": "#1c221a",
    },
    [
        "................",
        "....KKKK........",
        "...KGGGGK.......",
        "..KGEeGGGK......",
        "..KgggGGGK......",
        "...KKgggGGK.....",
        ".....KKgggGK....",
        ".......KgggKK...",
        "......KGGgggGK..",
        ".....KGGGGgggK..",
        "....KGGgKKKKK...",
        "....KggK........",
        "....KGGK........",
        "...KGGgK........",
        "...KKKKK........",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 21 — moonfish
# ---------------------------------------------------------------------------
icon(
    "moonfish",
    {
        "K": "#1d1c34", "B": "#6366b5", "b": "#45468c", "L": "#a9a3e8",
        "C": "#d8e6ff", "Y": "#ffe98a", "y": "#e2b94e", "O": "#2f3066",
        "E": "#ffffff", "e": "#211d3a", "g": "#34356f",
    },
    [
        "................",
        "................",
        "......KKKK......",
        "....KKLLBBKK....",
        "...KLLBBBBbbK...",
        "..KLBYYCCBBbbK..",
        ".KLBYCCCCBBbbKK.",
        ".KLBYYCBCBBbbBgK",
        ".KBBBBBCBBBbgK..",
        "..KbbBBBBBBgKK..",
        "...KKbbbbggK....",
        ".....KKKKK......",
        "................",
        "................",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 22 — goldenKoi
# ---------------------------------------------------------------------------
icon(
    "goldenKoi",
    {
        "K": "#241c1c", "G": "#f4cb52", "g": "#d69a32", "L": "#fff0a6",
        "R": "#e05c34", "r": "#a83926", "W": "#fff8dc", "Y": "#ffe6a0",
        "E": "#ffffff", "e": "#2a1e18",
    },
    [
        "................",
        "................",
        ".....KKKK.......",
        "...KKGGGGKK...K.",
        "..KGGEeGGGGKKGGK",
        ".KGGGgGRRGGgGgK.",
        "KGGggRRRRggGgK..",
        ".KggRRRggRRgGK..",
        "..KggRRggggGK...",
        "...KYYYgggGK....",
        "....KKKKgGK.....",
        "......KGGK......",
        ".....KGGgK......",
        "....KKKKK.......",
        "................",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 23 — oldBoot
# ---------------------------------------------------------------------------
icon(
    "oldBoot",
    {
        "K": "#211b1d", "B": "#b07a4a", "b": "#7f5432", "d": "#4f3322",
        "S": "#2e2624", "s": "#4b3f3a", "M": "#7ea152", "m": "#4e733a",
        "H": "#e0c48a", "W": "#7fb8cc", "w": "#4a8aa3",
    },
    [
        "................",
        ".......KKKK.....",
        "......KBBBBK....",
        "......KBbBbK....",
        "......KBBbBK....",
        "......KBbBbK....",
        "....KKKBBbBK....",
        "...KBBBBbBBK....",
        "..KBBbbbbBBKKK..",
        "..KBbMMMMbBBBBK.",
        ".KBbMmmMMbbbbBK.",
        ".KBBbbbbbbbbbsK.",
        ".KSSSSSSSSSSSSK.",
        ".KsssssssssssK..",
        "..KKKKKKKKKKK...",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 24 — discardedCan
# ---------------------------------------------------------------------------
icon(
    "discardedCan",
    {
        "K": "#1f1d25", "S": "#e3e9ea", "s": "#a9b5bd", "d": "#65727d",
        "R": "#d05a4a", "r": "#933a36", "C": "#f2e4bf", "T": "#4f9e9a",
        "t": "#2e6a6d", "H": "#ffffff", "L": "#c7d0d6", "c": "#b84a3f",
    },
    [
        "................",
        "................",
        ".......KKKK.....",
        ".....KKssssKK...",
        "....KsSHHLLssK..",
        "...KSSsssssssK..",
        "...KsRRRRRRRRK..",
        "..KSSrCCCCCcrK..",
        "..KSSrCTTTccrK..",
        "..KssrCTTTccrK..",
        "..KdsrCCCCccrK..",
        "..KdssrrrrrrrK..",
        "...KdsddddddK...",
        "...KddKKKKKK....",
        "....KK..........",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 25 — driftwood
# ---------------------------------------------------------------------------
icon(
    "driftwood",
    {
        "K": "#211c1c", "W": "#cdb693", "w": "#9a8264", "d": "#66523f",
        "M": "#7c9c57", "m": "#4d6e3d", "B": "#74b3c7", "b": "#3f809b",
    },
    [
        "................",
        "...KKKK.........",
        "..KWWWWK........",
        "..KWwBWWK.......",
        "...KWwwWWK......",
        "....KWwdWWK.....",
        ".....KWwdWWK....",
        "......KWwdWWK...",
        ".......KWwdWWK..",
        "........KWwdWWK.",
        ".........KWwdWK.",
        "........KKWwdWK.",
        ".......KMmKWdK..",
        "......KMmmKKK...",
        ".....KKmmK......",
        ".......KK.......",
    ],
)

# ---------------------------------------------------------------------------
# 26 — greenAlgae
# ---------------------------------------------------------------------------
icon(
    "greenAlgae",
    {
        "K": "#17241d", "G": "#b6e36a", "g": "#79bd4a", "d": "#3f8238",
        "D": "#285a2f", "Y": "#d9ee8a", "B": "#9fe0d8",
    },
    [
        "................",
        ".......KK.......",
        "......KGGK..KK..",
        "...KK.KGgK.KGGK.",
        "..KGGKKGgK.KGgK.",
        "..KGgKKgGKKKGgK.",
        "...KGGGgGGGGGdK.",
        "..KKGgGdGgGdKK..",
        ".KGGGdGGGdGdK...",
        ".KGgdGGgdGdK....",
        "..KGGdGgdgdK....",
        "..KKgdGGgdK.....",
        "...KGGdgdK......",
        "....KgdgK.......",
        ".....KKK........",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 27 — seaweed
# ---------------------------------------------------------------------------
icon(
    "seaweed",
    {
        "K": "#161f21", "T": "#2f7f6a", "t": "#6fbd8b", "D": "#1b554e",
        "O": "#b0b85a", "o": "#7c873a", "B": "#8ed8d0",
    },
    [
        "................",
        "......KK........",
        ".....KtTK.......",
        "......KTtK......",
        "....KKKTTK......",
        "...KtTKTTK......",
        "...KTTKTtK......",
        "...KTtKTTK...KK.",
        "..KKTTKtTK..KtK.",
        "..KtTKTTOK..KTK.",
        ".KKTTKTOoK.KTtK.",
        ".KtTKTTOoK.KTOK.",
        "..KTTKTOK..KOoK.",
        "..KTTTOOK..KOoK.",
        "...KKKKK....KK..",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 28 — sunkenChest
# ---------------------------------------------------------------------------
icon(
    "sunkenChest",
    {
        "K": "#1f1a1c", "W": "#b77a47", "w": "#8a5734", "d": "#563523",
        "G": "#f0c252", "g": "#a9772b", "H": "#fff0a3", "T": "#62b0a0",
        "t": "#39756e", "B": "#8fd5e6", "L": "#2e2327",
    },
    [
        "................",
        "................",
        "....KKKKKKKK....",
        "...KWWWWWWWWK...",
        "..KTWwWWwWWwwK..",
        "..KGGGGGGGGGGK..",
        "..KwWwwwwwwwwK..",
        "..KKKKKKKKKKKK..",
        "..KWWwWWwWWwwK..",
        "..KGwWWwWWwGgK..",
        "..KwwWWGGGwwgK..",
        "..KwwWWGgLwwgK..",
        "..KwwwwGgLwwgK..",
        "..KGGGGGGGGggK..",
        "..KKKKKKKKKKKK..",
        "................",
    ],
)

# ---------------------------------------------------------------------------
# 29 — ancientCoin
# ---------------------------------------------------------------------------
icon(
    "ancientCoin",
    {
        "K": "#192024", "T": "#9ed9b9", "t": "#5aa892", "d": "#2f6d68",
        "G": "#e8c15a", "g": "#9f7a30", "H": "#fdf3b8", "D": "#234f50",
    },
    [
        "................",
        "....KKKKKK......",
        "..KKGGTTTTKK....",
        ".KGGTTTTTTttK...",
        ".KGTTTTttttttK..",
        "KGGTTTHHtttttdK.",
        "KGTttTHHTTtttdK.",
        "KGTtTTTTTHTttdK.",
        "KGTtTTHTTTTttdK.",
        "KGTttTHTTTtttdK.",
        ".KGtttTTTtttdK..",
        ".KGGtttttttddK..",
        "..KKddddddddK...",
        "....KKKKKKK.....",
        "................",
        "................",
    ],
)


def hex_to_rgba(value: str | None) -> tuple[int, int, int, int]:
    if value is None:
        return (0, 0, 0, 0)
    value = value.lstrip("#")
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), 255)


def build_atlas() -> Image.Image:
    if len(ICONS) != 30:
        raise RuntimeError(f"esperados 30 ícones, encontrados {len(ICONS)}")
    names = [name for name, _, _ in ICONS]
    if len(set(names)) != len(names):
        raise RuntimeError("nomes de ícone repetidos")
    atlas = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))
    pixels = atlas.load()
    for frame, (name, palette, rows) in enumerate(ICONS):
        if len(rows) != CELL:
            raise RuntimeError(f"{name}: {len(rows)} linhas (esperado 16)")
        for y, row in enumerate(rows):
            if len(row) != CELL:
                raise RuntimeError(f"{name}: linha {y} tem {len(row)} colunas: {row!r}")
        merged = dict(BASE)
        merged.update(palette)
        ox = (frame % COLS) * CELL
        oy = (frame // COLS) * CELL
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch not in merged:
                    raise RuntimeError(f"{name}: caractere {ch!r} sem paleta")
                rgba = hex_to_rgba(merged[ch])
                pixels[ox + x, oy + y] = rgba
    return atlas


def validate_alpha(atlas: Image.Image) -> None:
    for y in range(atlas.height):
        for x in range(atlas.width):
            a = atlas.getpixel((x, y))[3]
            if a not in (0, 255):
                raise RuntimeError(f"alfa inválido em {(x, y)}: {a}")


def main() -> int:
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("FishingIcons.png")
    preview = Path(sys.argv[2]) if len(sys.argv) > 2 else out.with_name("FishingIcons_preview_8x.png")
    atlas = build_atlas()
    validate_alpha(atlas)
    out.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(out, format="PNG", optimize=False)
    colors = len({atlas.getpixel((x, y)) for y in range(atlas.height) for x in range(atlas.width)
                  if atlas.getpixel((x, y))[3] == 255})
    print(f"atlas: {out} ({atlas.width}x{atlas.height}), {colors} cores opacas, "
          f"sha256={hashlib.sha256(out.read_bytes()).hexdigest()}")
    # Frames 30 e 31 devem permanecer vazios.
    for frame in (30, 31):
        ox = (frame % COLS) * CELL
        oy = (frame // COLS) * CELL
        if any(atlas.getpixel((ox + x, oy + y))[3] != 0 for y in range(CELL) for x in range(CELL)):
            raise RuntimeError(f"frame {frame} deveria estar vazio")
    preview.parent.mkdir(parents=True, exist_ok=True)
    atlas.resize((WIDTH * 8, HEIGHT * 8), Image.Resampling.NEAREST).save(preview)
    print(f"preview: {preview}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
