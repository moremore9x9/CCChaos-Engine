"""Arte original da Fase 24. Requer o mesmo Pillow dos demais geradores locais."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw
from art_policy import require_owner_art_authorization
require_owner_art_authorization("generate_player_menu.py")

root = Path(__file__).resolve().parents[2] / "src/CCChaos.Game/Content/Textures"
atlas = Image.new("RGBA", (192, 160))
ink, gold, leaf, sky, red, pale = "#49302b", "#e9b367", "#6d954e", "#5c9baa", "#b95046", "#ffe8ad"
palette = dict(i=ink, g=gold, l=leaf, s=sky, r=red, p=pale)
# Silhuetas desenhadas em matriz própria, sem amostragem da referência.
icons = [
    ["..iii...",".igggi..",".igpgi..","igggggi.","igppggi.","igggggi.",".iiiii.."],
    [".....ii.","....ili.","..i.ili.",".is.ili.",".is.ili.","igisili.","iiiiiiii"],
    ["....iii.","..iriiri",".irrrrri",".irrrri.","..irri..","...ii..."],
    [".ii..ii.","ispiglgi","islilsgi","ilpilggi","igpissgi",".ii..ii."],
    ["..iiii..",".isssii.","..iiii..","...gi...","..gi....",".gi.....","ii......"],
    ["..ipp...",".ippgii.","ipppgi..","ipppppi.","ipppppi.",".iiiii..","..g.g..."],
    ["...i....","..igi...","iigpgii.",".igpgi..","..igi...","...i...."],
    [".iiiiii.","igpgggii","igpgggii","igpgsgii","igpgggii",".iiiiii."],
    ["..i..i..",".isiisi.","iissssii",".ssipss.","iissssii",".isiisi.","..i..i.."],
    [".iiiiii.","igggisi.","igipisi.","igggisi.","igpissi.","igisssi.",".iiiiii."],
    ["..iiii..",".iiiiii.","..issi..","..issi..","..issi..","..iiii.."],
    ["....ii..","...igi..","..igi...",".igig...","igig....",".ii....."],
    ["........","..iiii..",".ippppi.",".ippppi.",".iiiiii.",".iggggi.",".iiiiii."],
    ["..iiii..",".iggggi.","iiiiiiii","..p..p.."],
    ["ii.gg.ii","igigiggi","iggggggi","..iggi..","..iggi..","..iiii.."],
    [".iiiii..",".igggi..",".igggi..",".iggii..",".igi.i..",".ii..i.."],
    ["i..i....","iggi....","iggi....","iggi....","iggggi..",".iiiii.."],
    ["..iii...",".igggi..","igi.igi.","igi.igi.",".igggi..","..iii..."],
    [".iiiiii.","iggggggi","igssgggi","igssgggi","iggggggi",".iiiiii."],
    ["...ii...","..illi..",".illlli.","...ii...","...ii..."],
]
d = ImageDraw.Draw(atlas)
for n, icon in enumerate(icons):
    ox, oy = n % 12 * 16, n // 12 * 16
    for y, row in enumerate(icon):
        for x, pixel in enumerate(row):
            if pixel != ".":
                d.rectangle((ox + x * 2, oy + y * 2, ox + x * 2 + 1, oy + y * 2 + 1), fill=palette[pixel])

d.rectangle((0,40,191,159), fill="#9db277")
d.polygon([(0,40),(191,40),(191,66),(157,87),(104,67),(69,82),(30,64),(0,72)], fill="#78946f")
d.polygon([(0,40),(64,40),(99,55),(125,42),(191,40),(191,57),(146,72),(100,61),(51,67),(27,55),(0,62)], fill="#557762")
d.polygon([(0,113),(37,101),(65,112),(88,148),(125,158),(0,159)], fill="#658f91")
d.line([(0,109),(37,97),(65,108),(92,145),(133,159)], fill="#d3c68c", width=4)
random = Random(24)
for _ in range(190):
    x, y = random.randrange(192), random.randrange(43, 158)
    c = atlas.getpixel((x, y))
    d.line((x, y, min(191, x + random.randrange(1, 5)), y),
           fill=tuple(max(0, channel - 10) for channel in c[:3]))
for x, y in [(13,80),(23,88),(35,78),(175,86),(182,101),(165,143),(117,87),(70,94),(16,143)]:
    d.polygon([(x,y-6),(x-4,y+2),(x+4,y+2)], fill="#41664c")
    d.line((x,y+2,x,y+4), fill="#66513a")
atlas.save(root / "PlayerMenu.png", optimize=True)
