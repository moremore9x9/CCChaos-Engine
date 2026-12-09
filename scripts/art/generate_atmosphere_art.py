#!/usr/bin/env python3
"""Gera variantes, poses, partículas e ambiência originais para a Fase 20."""
import math
from pathlib import Path
import random
import struct
import wave

from PIL import Image, ImageDraw
from art_policy import require_owner_art_authorization

CONTENT = Path(__file__).resolve().parents[2] / "src/CCChaos.Game/Content"
TEXTURES = CONTENT / "Textures"


def seasonal():
    for asset in ("Terrain", "FarmTerrain", "FarmProps"):
        original = Image.open(TEXTURES / f"{asset}.png").convert("RGBA")
        for season in (1, 2, 3):
            image = original.copy()
            for y in range(image.height):
                for x in range(image.width):
                    r, g, b, a = original.getpixel((x, y))
                    frame = (y // 16) * 8 + x // 16
                    eligible = (asset == "Terrain" and (x // 18, y // 18) in ((0, 0), (2, 1), (3, 1))
                                or asset == "FarmTerrain" and (frame < 55 or 55 <= frame <= 57)
                                or asset == "FarmProps" and y < 64 and x < 80)
                    if not eligible or a == 0 or g <= r * 1.14 or g <= b * 1.12:
                        continue
                    if season == 1:
                        rgb = (max(0, r - 9), max(0, g - 13), min(255, b + 5))
                    elif season == 2:
                        rgb = (min(255, g + 42), min(255, int(g * .72 + 2)), max(0, b - 9))
                    else:
                        rgb = (min(248, int(172 + g * .42)), min(251, int(181 + g * .38)),
                               min(255, int(198 + g * .34)))
                    image.putpixel((x, y), (*rgb, a))
            image.save(TEXTURES / f"{asset}Season{season}.png")


def effects():
    image = Image.new("RGBA", (144, 16))
    draw = ImageDraw.Draw(image)
    shapes = [
        [(5, 8), (8, 5), (11, 8), (8, 10)],
        [(6, 12), (8, 3), (10, 4), (9, 10)],
        [(3, 11), (8, 5), (12, 5), (8, 10)],
        [(3, 7), (7, 5), (12, 6), (9, 10), (5, 10)],
        [(4, 8), (8, 4), (11, 6), (10, 11), (6, 12)],
        [(8, 2), (9, 7), (14, 8), (9, 9), (8, 14), (7, 9), (2, 8), (7, 7)],
        [(3, 15), (10, 1), (12, 0), (6, 13)],
        [(7, 6), (9, 6), (10, 8), (8, 10), (6, 8)],
    ]
    for i, shape in enumerate(shapes):
        draw.polygon([(x + i * 16, y) for x, y in shape], fill="white")
    # Quadro meteorológico pequeno com moldura em madeira e papel fixado.
    draw.rectangle((130, 4, 141, 13), fill="#613c34")
    draw.rectangle((131, 5, 140, 11), fill="#ab7045")
    draw.rectangle((133, 5, 139, 11), fill="#ebe0b2")
    draw.line((134, 8, 138, 8), fill="#556f85")
    draw.line((134, 10, 137, 10), fill="#668fa1")
    draw.point((136, 5), fill="#bd5133")
    image.save(TEXTURES / "Atmosphere.png")

    # Recortes novos com pivô comum. Cada quadro empresta a base direcional original.
    source = Image.open(TEXTURES / "Player.png").convert("RGBA")
    cols = (source.width + 2) // 18
    atlas = Image.new("RGBA", (4 * 32, 5 * 3 * 32))
    metal = ("#c3b5a7", "#75b9cd", "#c8cbd1", "#b6c7c7", "#d5edec")
    for tool in range(5):
        for pose in range(3):
            for direction, (dx, dy) in enumerate(((0, 1), (0, -1), (-1, 0), (1, 0))):
                index = direction * 3
                sx, sy = 1 + index % cols * 18, 1 + index // cols * 18
                base = source.crop((sx, sy, sx + 16, sy + 16))
                frame = Image.new("RGBA", (32, 32))
                painter = ImageDraw.Draw(frame)
                hand = (16 + dx * 5, 17 + dy * 3)
                offsets = [(-5, -9), (0, 0), (2, 3)]
                ox, oy = offsets[pose]
                tip = (hand[0] + dx * (8 if pose == 1 else 4) + ox,
                       hand[1] + dy * (7 if pose == 1 else 4) + oy)
                # O tronco acompanha o golpe. Os pés ficam no mesmo pivô da base.
                lean = dx if pose == 1 else -dx if pose == 0 else 0
                lowered = 1 if pose == 1 and direction in (0, 1) else 0
                body_bottom = base.crop((0, 12, 16, 16))
                body_top = base.crop((0, 0, 16, 12))
                if direction != 1:
                    frame.alpha_composite(body_top, (8 + lean, 8 + lowered))
                    frame.alpha_composite(body_bottom, (8, 20))
                painter.line((hand, tip), fill="#744938", width=2)
                if tool == 1:
                    painter.rectangle((tip[0]-3, tip[1]-2, tip[0]+2, tip[1]+2), fill=metal[tool])
                    painter.line((tip[0], tip[1], tip[0]+3*dx, tip[1]+3*dy), fill="#a7dae2", width=2)
                elif tool == 4:
                    painter.line((hand, tip), fill=metal[tool], width=2)
                    painter.line((hand[0]-2, hand[1]+1, hand[0]+2, hand[1]+1), fill="#dcb377")
                else:
                    painter.line((tip[0]-2, tip[1]-1, tip[0]+2, tip[1]+1), fill=metal[tool], width=3)
                if direction == 1:
                    frame.alpha_composite(body_top, (8, 8 + lowered))
                    frame.alpha_composite(body_bottom, (8, 20))
                atlas.alpha_composite(frame, (32 * direction, 32 * (tool * 3 + pose)))
    atlas.save(TEXTURES / "ToolPoses.png")


def ambience():
    rng = random.Random(4518)
    rate = 22050
    length = rate * 3
    for label, k in (("Rain", .61), ("Wind", .078)):
        state = 0.0
        chunk = bytearray()
        for i in range(length):
            state += (rng.uniform(-1, 1) - state) * k
            envelope = min(1, i / 200, (length - i) / 200)
            swell = .65 + .35 * math.sin(i * math.tau / length)
            chunk.extend(struct.pack("<h", int(state * envelope * swell * 3400)))
        with wave.open(str(CONTENT / "Audio" / (label + ".wav")), "wb") as file:
            file.setparams((1, 2, rate, 0, "NONE", "not compressed"))
            file.writeframes(chunk)


if __name__ == "__main__":
    require_owner_art_authorization("generate_atmosphere_art.py")
    seasonal()
    effects()
    ambience()
