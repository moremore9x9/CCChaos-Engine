"""Fonte editável do atlas original da Fase 29-B (ShippingSummary.png, 128x64).

Arte criada especificamente para o resumo noturno de remessas, sem assets de terceiros
nem referências copiadas de Stardew Valley. Paleta própria, pixels nativos, alfa binário
(0/255), sem blur/AA. 32 células 16x16 (8 colunas x 4 linhas). Execute apenas para
regenerar o PNG desta fase; o arquivo final vive em src/CCChaos.Game/Content/Sprites/UI/.
"""
from pathlib import Path
from PIL import Image

W = H = 16
COLS = 8
OUT = Path(__file__).resolve().parents[4] / "src/CCChaos.Game/Content/Sprites/UI/ShippingSummary.png"
PREVIEW = Path(__file__).resolve().parent / "ShippingSummary_preview_8x.png"

P = {
    "o": (38, 24, 40, 255),
    "s": (74, 43, 46, 255),
    "d": (96, 57, 45, 255),
    "w": (139, 86, 55, 255),
    "l": (190, 130, 78, 255),
    "p": (222, 191, 142, 255),
    "c": (242, 219, 172, 255),
    "h": (255, 242, 208, 255),
    "g": (166, 102, 45, 255),
    "y": (235, 180, 82, 255),
    "Y": (255, 225, 138, 255),
    "n": (48, 99, 68, 255),
    "N": (95, 158, 91, 255),
    "L": (152, 204, 116, 255),
    "r": (146, 63, 66, 255),
    "R": (211, 104, 91, 255),
    "P": (245, 161, 126, 255),
    "u": (222, 132, 66, 255),
    "k": (20, 25, 48, 255),
    "K": (30, 38, 71, 255),
    "b": (47, 60, 104, 255),
    "z": (76, 141, 171, 255),
    "Z": (153, 208, 218, 255),
    "m": (140, 158, 177, 255),
    "M": (214, 225, 229, 255),
    "q": (122, 86, 145, 255),
    "Q": (180, 143, 200, 255),
    "t": (117, 80, 58, 255),
    "f": (247, 232, 176, 255),
    "x": (73, 83, 98, 255),
}

# rows: 16 linhas de até 16 caracteres; '.' = transparente; linhas curtas são completadas.
ART = {}

ART[0] = [  # crops: abóbora/couve-flor alaranjada com folhas
    "................",
    ".....o..o.......",
    "....oNooNo......",
    "...oNNNNNNo.....",
    "..oNNLNNNLo.....",
    "..oNNoLNNNo.....",
    "...oNNNNNNo.....",
    "....ouuuuo......",
    "...ouuyuuuo.....",
    "..ouuyYuuuuo....",
    "..ouuyuuuuuo....",
    "..ouuuuuuuuo....",
    "...ouuuuuuo.....",
    "....ouuuuo......",
    ".....oooo.......",
    "................",
]

ART[1] = [  # seeds: pacote de sementes com broto
    "................",
    ".....oooooo.....",
    "....owllllwo....",
    "...oohcccccoo...",
    "...ohccccccco...",
    "...ohccnNncco...",
    "...ohccNNLNco...",
    "...ohcNcNccco...",
    "...ohccNnccco...",
    "...ohccccccco...",
    "...ohccccccco...",
    "...ohccccccco...",
    "...ohccccccco...",
    "...oogggggggo...",
    "....oooooooo....",
    "................",
]

ART[2] = [  # fertilizers: saco de adubo amarrado com folha
    "................",
    "......o..o......",
    ".....owoowo.....",
    "....oowwwoo.....",
    "...oollllloo....",
    "..olllllllllo...",
    "..ollcccccllo...",
    "..ollcNNncclo...",
    "..ollcNLncclo...",
    "..ollcNnncclo...",
    "..ollcccccllo...",
    "..olllllllllo...",
    "..olllllllllo...",
    "..ooggggggggo...",
    "...oooooooooo...",
    "................",
]

ART[3] = [  # sprinklers: aspersor com gotas
    "................",
    "....o......o....",
    "...oZo....oZo...",
    "...oZooooo.oZ...",
    "....ooZZZoo.....",
    ".....oZzzo......",
    "...ooozzzooo....",
    "..oZZzzzzzzZo...",
    "...oozzzzzoo....",
    ".....ozzzo......",
    "......ozzo......",
    ".....oozzoo.....",
    "....oozzzzoo....",
    "....oooooooo....",
    "................",
    "................",
]

ART[4] = [  # saplings: muda com copa e tronco
    "................",
    "......oNoo......",
    ".....oNLLNo.....",
    "....oNLNNNNo....",
    "...oNNLNNNNNo...",
    "..oNNNLNNNNNNo..",
    "..oNNNNNLNNNNo..",
    "...oNNNNNNNNo...",
    "....ooNNNNoo....",
    "......owwo......",
    "......owwo......",
    "......owlo......",
    "......owwo......",
    ".....oowwoo.....",
    "....otttttto....",
    ".....oooooo.....",
]

ART[5] = [  # materials: feixe de tábuas amarrado
    "................",
    "................",
    "...oooooooooo...",
    "..owwllwllwwwo..",
    "..owlwoowowwwo..",
    "..owlllllllllo..",
    "..oogggggggggo..",
    "..owwllwllwwwo..",
    "..owlwoowowwwo..",
    "..owlllllllllo..",
    "..oowwwwwwwwwo..",
    "...otttttttto...",
    "....oooooooo....",
    "................",
    "................",
    "................",
]

ART[6] = [  # other: caixa selada com fita
    "................",
    "....oooooooo....",
    "...owwllllwwo...",
    "...owllllllwo...",
    "...ogooooogoo...",
    "...owllggllo....",
    "...owllggllo....",
    "...owllllllwo...",
    "...owllllllwo...",
    "...owllllllwo...",
    "...oowwwwwwoo...",
    "....oooooooo....",
    "................",
    "................",
    "................",
    "................",
]

ART[7] = [  # chevron direita
    "................",
    "................",
    "................",
    "......oo........",
    ".....oYyo.......",
    "....oYYyyo......",
    "...oYYyyyyo.....",
    "..oYYyyyyyyo....",
    "...oYYyyyyo.....",
    "....oYYyyo......",
    ".....oYYyo......",
    "......oo........",
    "................",
    "................",
    "................",
    "................",
]

ART[8] = [  # seta voltar
    "................",
    "................",
    "................",
    "......oo........",
    ".....oYyo.......",
    "....oYYyyo......",
    "...oYYyyyyo.....",
    "..oYYoooooooo...",
    "..oYYYYYYYYYYo..",
    "..oYYoooooooo...",
    "...oYYyyyyo.....",
    "....oYYyyo......",
    ".....oYyo.......",
    "......oo........",
    "................",
    "................",
]

ART[9] = [  # confirmar: visto verde
    "................",
    "................",
    "..............o.",
    ".............oNo",
    "............oNNo",
    "...........oNNo.",
    "..oo......oNNo..",
    ".oNNo....oNNo...",
    ".oNNNo..oNNo....",
    "..oNNNooNNo.....",
    "...oNNNNNo......",
    "....oNNNo.......",
    ".....oNo........",
    "......o.........",
    "................",
    "................",
]

ART[10] = [  # fechar: X vermelho
    "................",
    "................",
    "................",
    "...oo....oo.....",
    "..oRro..orRo....",
    "..oRRo..oRRo....",
    "...oRRooRRo.....",
    "....oRRRRo......",
    ".....oRRo.......",
    ".....oRRo.......",
    "....oRRRRo......",
    "...oRRooRRo.....",
    "..oRRo..oRRo....",
    "..orRo..oRro....",
    "...oo....oo.....",
    "................",
]

ART[11] = [  # página anterior
    "................",
    "................",
    "................",
    "......oo........",
    ".....oYyo.......",
    "....oYYyyo......",
    "...oYYyyyyo.....",
    "..oYYYyyyyyo....",
    ".oYYYYyyyyyyo...",
    "..oYYyyyyyyo....",
    "...oYYyyyyo.....",
    "....oYYyyo......",
    ".....oYyo.......",
    "......oo........",
    "................",
    "................",
]

ART[12] = [  # próxima página
    "................",
    "................",
    "................",
    "........oo......",
    ".......oYyo.....",
    "......oYYyyo....",
    ".....oYYyyyyo...",
    "....oYYYyyyyyo..",
    "...oYYYYyyyyyyo.",
    "....oYYyyyyyyo..",
    ".....oYYyyyyo...",
    "......oYYyyo....",
    ".......oYyo.....",
    "........oo......",
    "................",
    "................",
]

ART[13] = [  # lua
    "................",
    "......oooo......",
    "....oohYYYoo....",
    "...ohYYYYYYo....",
    "..ohYYYoooo.....",
    "..ohYYYo........",
    ".ohYYYo.........",
    ".ohYYYo.........",
    ".ohYYYo.........",
    ".ohYYYoo........",
    "..ohYYYYooo.....",
    "..ohYYYYYYYo....",
    "...ohYYYYYYo....",
    "....oohYYYoo....",
    "......oooo......",
    "................",
]

ART[14] = [  # moeda de ouro
    "................",
    ".....oooooo.....",
    "...ooYYYYYYoo...",
    "..oYYyyyyyyYYo..",
    ".oYYyyYYYYyyYYo.",
    ".oYyyYhhYYyyYo..",
    "oYYyYhYYyYyyYYo.",
    "oYYyyYYyyYyyYYo.",
    "oYYyyYYyyYyyYYo.",
    "oYYyyyYyyYyyYYo.",
    ".oYyyyYYYyyyYo..",
    ".oYYyyYYyyyyYYo.",
    "..oYYyyyyyyYYo..",
    "...ooYYYYYYoo...",
    ".....oooooo.....",
    "................",
]

ART[15] = [  # brilho de quatro pontas
    "................",
    "................",
    ".......oo.......",
    "......oYyo......",
    "......oYyo......",
    ".....oYYyyo.....",
    "..ooooYYYYoooo..",
    ".oYYYYhYYYhYYYo.",
    "..ooooYYYYoooo..",
    ".....oYYyyo.....",
    "......oYyo......",
    "......oYyo......",
    ".......oo.......",
    "................",
    "................",
    "................",
]

CORNER_TL = [
    "................",
    "................",
    "..oooooooooo....",
    "..oYYYYYYYYo....",
    "..oYoooooooo....",
    "..oYo...........",
    "..oYo...........",
    "..oYo....oo.....",
    "..oYo...oYyo....",
    "..oYo....oo.....",
    "..oYo...........",
    "..oYo...........",
    "..oYo...........",
    "..oYo...........",
    "..oYo...........",
    "..ooo...........",
]


def mirror_rows(rows):
    return [row[::-1] for row in rows]


def mirror_cols(rows):
    return list(reversed(rows))


ART[16] = CORNER_TL
ART[17] = [row[::-1] for row in CORNER_TL]
ART[18] = list(reversed(CORNER_TL))
ART[19] = [row[::-1] for row in reversed(CORNER_TL)]

ART[20] = [  # régua/ornamento de cabeçalho
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "..ooo......ooo..",
    ".oYYYooooooYYYo.",
    "..ooo......ooo..",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
]

RIBBON_LEFT = [
    "................",
    "................",
    "................",
    "....oooooooooooo",
    "...oRRRRRRRRRRRR",
    "..oRRPPPPRRRRRRR",
    ".oRRoRRRRRRRRRRR",
    ".oRo.oRRRRRRRRRR",
    ".oRo.oRRRRRRRRRR",
    ".oRRoRRRRRRRRRRR",
    "..oRRPPPPRRRRRRR",
    "...oRRRRRRRRRRRR",
    "....oooooooooooo",
    "................",
    "................",
    "................",
]
ART[21] = RIBBON_LEFT
ART[22] = [row[::-1] for row in RIBBON_LEFT]

ART[23] = [  # puxador de rolagem
    "................",
    "................",
    ".....ooooo......",
    "....oYYYYYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYyYyYo.....",
    "....oYYYYYo.....",
    ".....ooooo......",
    "................",
    "................",
]

ART[24] = [  # calendário
    "................",
    "...o.o....o.o...",
    "...obo....obo...",
    "..oooooooooooo..",
    "..oRRRRRRRRRRo..",
    "..oRRRRRRRRRRo..",
    "..ooccccccccco..",
    "..occcccccccco..",
    "..ocooocooocco..",
    "..occcccccccco..",
    "..ocooocooocco..",
    "..occcccccccco..",
    "..ocooocooocco..",
    "..occcccccccco..",
    "...oooooooooo...",
    "................",
]

ART[25] = [  # livro-razão
    "................",
    "....oooooooo....",
    "...oRRRRRRRRo...",
    "..oRRRRRRRRRRo..",
    "..oRRrrrrrrRRo..",
    "..oRRrYYYYrRRo..",
    "..oRRrYffYrRRo..",
    "..oRRrYffYrRRo..",
    "..oRRrYYYYrRRo..",
    "..oRRrrrrrrRRo..",
    "..oRRRRRRRRRRo..",
    "..oRRRRRgRRRRo..",
    "..oRRRRRRRRRRo..",
    "..oRRRRRRRRRRo..",
    "...oooooooooo...",
    "................",
]

ART[26] = [  # tile noturno discreto (quase transparente)
    "................",
    "...b........Z...",
    ".........b......",
    "....K...........",
    "..........K.....",
    "..b...........b.",
    "........Z.......",
    "......b.........",
    "............K...",
    ".Z..............",
    ".....K....b.....",
    "................",
    "...b.......K....",
    ".........b......",
    "..K.............",
    "................",
]

ART[27] = [  # caixote
    "................",
    "...oooooooooo...",
    "..oowwwwwwwwoo..",
    "..owllllllllwo..",
    "..owlwwwwwwlwo..",
    "..owllllllllwo..",
    "..owlwwwwwwlwo..",
    "..owlllgglllwo..",
    "..owllgYYgllwo..",
    "..owlllgglllwo..",
    "..owlwwwwwwlwo..",
    "..owllllllllwo..",
    "..oowwwwwwwwoo..",
    "...oooooooooo...",
    "................",
    "................",
]

ART[28] = [  # celeiro
    "................",
    ".......oo.......",
    "......oRro......",
    ".....oRRRro.....",
    "....oRRRRRro....",
    "...oRRRRRRRro...",
    "..oRRRRRRRRRro..",
    ".oooooooooooooo.",
    ".oRRRRRRRRRRRRo.",
    ".oRRRRRRRRRRRRo.",
    ".oRRccRRRRccRRo.",
    ".oRRccRRRRccRRo.",
    ".oRRRRRRRRRRRRo.",
    ".oRRRRoooooRRRo.",
    ".oRRRRo...oRRRo.",
    ".oooooo...oooooo",
]

ART[29] = [  # espiga de trigo
    "................",
    "......o..o......",
    ".....oYooYo.....",
    ".....oYYoYo.....",
    "....oYyYoYyo....",
    "....oYyYoYyo....",
    "...oYyyYoYyyo...",
    "...oYyyyyYyyo...",
    "....oYyyYyyo....",
    ".....oYyYYo.....",
    "......oYYo......",
    ".......oyo......",
    ".......owo......",
    ".......owo......",
    ".......owo......",
    ".......ooo......",
]

ART[30] = [  # estrela pequena
    "................",
    "................",
    ".......oo.......",
    "......oYyo......",
    "......oYyo......",
    ".....oYYyyo.....",
    "....ooYhYoo.....",
    ".oYYYYYhYYYYYo..",
    "....ooYhYoo.....",
    ".....oYYyyo.....",
    "......oYyo......",
    "......oYyo......",
    ".......oo.......",
    "................",
    "................",
    "................",
]

ART[31] = [  # selo de cera
    "................",
    ".....oooooo.....",
    "...ooRRRRRRoo...",
    "..oRRRRRPPPPo...",
    "..oRRRRPPRRRRo..",
    ".oRRRRPPRRRRRRo.",
    ".oRRRRPPRRRRRRo.",
    ".oRRRRRRRRRRRRo.",
    ".oRRRRRRRRRRRRo.",
    ".oRRRRRYRRRRRRo.",
    "..oRRRYYYRRRRo..",
    "..oRRRRRYRRRRo..",
    "...ooRRRRRRoo...",
    ".....oooooo.....",
    "................",
    "................",
]


def render():
    assert len(ART) == 32, len(ART)
    atlas = Image.new("RGBA", (W * COLS, H * (32 // COLS)), (0, 0, 0, 0))
    for index, rows in ART.items():
        assert len(rows) == H, (index, len(rows))
        for y, raw in enumerate(rows):
            assert len(raw) <= W, (index, y, len(raw))
            row = raw.ljust(W, ".")
            for x, ch in enumerate(row):
                if ch == ".":
                    continue
                assert ch in P, (index, y, x, ch)
                atlas.putpixel((index % COLS * W + x, index // COLS * H + y), P[ch])
    pixels = atlas.load()
    for y in range(atlas.height):
        for x in range(atlas.width):
            assert pixels[x, y][3] in (0, 255), (x, y, pixels[x, y])
    atlas.save(OUT, format="PNG")
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    preview = Image.new("RGBA", (atlas.width * 8 + 7 * 8, atlas.height * 8 + 3 * 8), (28, 32, 44, 255))
    for index in range(32):
        cell = atlas.crop((index % COLS * W, index // COLS * H, index % COLS * W + W,
                           index // COLS * H + H)).resize((W * 8, H * 8), Image.Resampling.NEAREST)
        preview.paste(cell, ((index % COLS) * (W * 8 + 8), (index // COLS) * (H * 8 + 8)), cell)
    preview.save(PREVIEW)
    print(f"wrote {OUT} {atlas.size} {atlas.mode}; preview {PREVIEW}")


if __name__ == "__main__":
    render()
