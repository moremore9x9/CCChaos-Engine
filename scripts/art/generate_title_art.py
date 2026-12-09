#!/usr/bin/env python3
"""Ilustração original da entrada da CCChaos, desenhada diretamente em pixels."""
import json
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw
from art_policy import require_owner_art_authorization

GAME = Path(__file__).resolve().parents[2] / "src/CCChaos.Game"
ROOT = GAME / "Content/Textures"
rng = Random(2206)


def landscape():
    art = Image.new("RGBA", (480, 270))
    draw = ImageDraw.Draw(art)
    for y in range(0, 270, 5):
        t = min(y / 170, 1)
        draw.rectangle((0, y, 479, y + 4), fill=(int(40+124*t), int(92+109*t), int(151+72*t)))
    for _ in range(40):
        x, y = rng.randrange(480), rng.randrange(85)
        draw.point((x, y), fill="#9dc9db")
    draw.ellipse((389, 26, 425, 62), fill="#f4dfa5")
    draw.ellipse((396, 31, 420, 55), fill="#fff1bf")
    ranges = [
        ("#789fb5", [(0,128),(60,89),(105,112),(178,66),(205,88),(224,87),(286,136),(376,81),(425,112),(480,70)]),
        ("#5f8e9b", [(0,144),(34,133),(77,112),(110,129),(155,110),(221,145),(293,106),(328,128),(373,126),(429,148),(480,104)]),
        ("#407d7f", [(0,167),(46,128),(98,153),(120,164),(195,134),(234,151),(282,151),(341,179),(408,128),(480,156)]),
        ("#2c6863", [(0,189),(75,168),(153,189),(227,170),(304,184),(380,172),(441,187),(480,165)]),
    ]
    for color, ridge in ranges:
        draw.polygon(ridge + [(480,270),(0,270)], fill=color)
    draw.polygon([(202,182),(222,182),(260,202),(236,217),(272,235),(420,270),
                  (310,270),(224,235),(205,218),(242,201)], fill="#619e9c")
    draw.line([(204,183),(242,201),(206,218),(226,236),(310,269)], fill="#add0a9", width=2)
    for _ in range(260):
        x, y = rng.randrange(480), rng.randrange(188,270)
        draw.line((x,y,x+rng.randrange(1,5),y), fill=rng.choice(["#80a38a","#367464","#4c826f"]))
    for edge in (False, True):
        for dx in range(0, 92, 8):
            x = 479-dx if edge else dx
            y = rng.randrange(218, 274)
            h = rng.randrange(20, 64)
            draw.rectangle((x-1,y-8,x+1,269), fill="#1a4947")
            for k in range(3):
                w = 3 + k * 4
                top = y-h+k*h//5
                draw.polygon([(x,top),(x-w,top+h//2),(x+w,top+h//2)], fill="#1a4947")
                draw.line((x-1,top+4,x-w+2,top+h//2-2), fill="#356557")
    art.save(ROOT / "TitleLandscape.png", optimize=True)


def plank(draw, x, y, w, h):
    draw.rounded_rectangle((x+2,y+4,x+w-1,y+h-1), 7, fill="#302024")
    draw.rounded_rectangle((x,y,x+w-3,y+h-5), 7, fill="#4e2c2b")
    draw.rounded_rectangle((x+3,y+3,x+w-6,y+h-8), 5, fill="#f3b66b")
    draw.rounded_rectangle((x+5,y+5,x+w-8,y+h-10), 3, fill="#ab5b39")
    for row in range(y+7,y+h-11,13):
        draw.line((x+8,row,x+w-11,row), fill="#d18449")
        draw.line((x+8,row+1,x+w-11,row+1), fill="#884631")
        for _ in range(4):
            p = rng.randrange(x+9,x+w-14)
            draw.line((p,row+5,min(p+rng.randrange(4,25),x+w-10),row+5), fill="#b9693c")
    for px in (x+8,x+w-12):
        draw.rectangle((px,y+7,px+2,y+9), fill="#59372d")
        draw.point((px,y+7), fill="#edc38c")


def atlas():
    art = Image.new("RGBA", (384, 208))
    d = ImageDraw.Draw(art)
    plank(d,0,0,368,98)
    for x, flip in [(12,1),(352,-1)]:
        d.line((x,75,x+31*flip,90), fill="#294b37", width=2)
        for i in range(4):
            a=x+7*i*flip
            b=71+i*4
            d.ellipse((a-6,b-7,a+6,b+2), fill="#4c7851")
            d.line((a-4,b-2,a+3,b-3), fill="#a7b371")
    plank(d,0,104,104,54)
    plank(d,112,104,30,30)
    for i in range(2):
        offset = 64*i
        d.rounded_rectangle((offset+1, 169, offset+57,183),7,fill="#b9d9e2")
        d.ellipse((offset+11,162,offset+34,183),fill="#e2edf0")
        d.ellipse((offset+25,158,offset+44,183),fill="#e7eff0")
        d.rectangle((offset+9,177,offset+50,181),fill="#d4e8e9")
    # Ícones de semente, diário, porta, idioma, créditos e opções.
    ink, light = "#59372d", "#ffe2a6"
    for i in range(7):
        if i == 2:
            continue
        x = 154 + i*20
        d.rounded_rectangle((x,104,x+15,119),3,fill=ink)
        if i == 0:
            d.line((x+8,116,x+8,109),fill=light,width=2)
            d.polygon([(x+8,112),(x+3,108),(x+4,112)],fill=light)
            d.polygon([(x+9,111),(x+13,106),(x+13,111)],fill=light)
        elif i == 1:
            d.rectangle((x+4,108,x+11,116),fill=light)
            d.line((x+6,110,x+10,110),fill=ink)
            d.line((x+6,113,x+10,113),fill=ink)
        elif i == 3:
            d.rectangle((x+5,107,x+11,116),outline=light)
            d.point((x+9,112),fill=light)
        elif i == 4:
            d.rectangle((x+3,108,x+12,113),fill=light)
            d.point((x+5,114),fill=light)
        elif i == 5:
            d.line((x+5,108,x+10,108,x+10,111,x+8,112),fill=light,width=2)
            d.point((x+8,115),fill=light)
        else:
            d.line((x+4,116,x+11,108),fill=light,width=2)
            d.line((x+9,107,x+13,108,x+12,111),fill=light,width=2)
    letters = {
        "C": ["01111","11000","10000","10000","10000","11000","01111"],
        "H": ["11011","11011","11011","11111","11011","11011","11011"],
        "A": ["01110","11011","11011","11111","11011","11011","11011"],
        "O": ["01110","11011","11011","11011","11011","11011","01110"],
        "S": ["01111","11000","11000","01110","00011","00011","11110"],
    }
    for index, letter in enumerate("CCCHAOS"):
        for y, row in enumerate(letters[letter]):
            for x, bit in enumerate(row):
                if bit == "1":
                    a, b = 63+36*index+x*6, 17+y*6
                    d.rectangle((a+2,b+3,a+7,b+8),fill="#68382e")
                    d.rectangle((a,b,a+5,b+5),fill="#ffe4a2")
                    d.line((a,b+5,a+5,b+5),fill="#e6a95e")
    # Projeta terreno e parcelas do mapa autorado em uma miniatura própria.
    farm = json.loads((GAME / "Data/Maps/Farm.tmj").read_text())
    regions = json.loads((GAME / "Data/farmland.json").read_text())["regions"]
    ground = next(layer["data"] for layer in farm["layers"] if layer["name"] == "Ground")
    terrain = {tile["id"] + farm["tilesets"][0]["firstgid"]: next(
        (prop["value"] for prop in tile.get("properties", ()) if prop["name"] == "terrain"), "")
        for tile in farm["tilesets"][0]["tiles"]}
    palette = {"grass": "#4a855e", "dirtPath": "#e0c28d", "water": "#659eab", "dirt": "#997452"}
    for y in range(42):
        for x in range(64):
            gx = x * farm["width"] // 64
            gy = y * farm["height"] // 42
            tile = ground[gy * farm["width"] + gx]
            d.point((318+x,160+y), fill=palette.get(terrain.get(tile), "#3b7757"))
    for region in regions:
        if region["areaId"] != "farm":
            continue
        x = 318 + region["tileX"] * 64 // farm["width"]
        y = 160 + region["tileY"] * 42 // farm["height"]
        right = x + region["width"] * 64 // farm["width"] - 1
        bottom = y + region["height"] * 42 // farm["height"] - 1
        d.rectangle((x,y,right,bottom), fill="#a16d45")
        for line in range(y + 1, bottom, 2):
            d.line((x+1,line,right-1,line), fill="#c99058")
    art.save(ROOT / "TitleAtlas.png", optimize=True)


if __name__ == "__main__":
    require_owner_art_authorization("generate_title_art.py")
    landscape()
    atlas()
