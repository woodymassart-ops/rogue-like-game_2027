"""Python 3 + Pillow. Lancer depuis tout dossier, --preview fichier.png pour le contrôle ×4."""
from pathlib import Path
from argparse import ArgumentParser
from PIL import Image, ImageColor, ImageDraw

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[3] / "Assets/_Project/Art/UI/Kit"
OUT.mkdir(parents=True, exist_ok=True)
parser = ArgumentParser()
parser.add_argument("--preview", type=Path)
args = parser.parse_args()
colors = "1b1028 2a1a33 3a2340 5a3a4a 80465b 3b3a52 5b5a78 9491ab 9a6a30 efb661 ffe9a8 1b2045 262c5a 9deff2 141322 ffda83 683249 fff3dc"
palette = [ImageColor.getrgb("#" + c) + (255,) for c in colors.split()]
ink, dark, wood, grain, light, iron, steel, silver, bronze, gold, shine, night, blue, cyan, pit, amber, plum, cream = palette
clear = (0, 0, 0, 0)
assets = []


def grid(name, w, h):
    # Les découpes ont déjà subi la division par quatre de build_kit.py.
    src = Image.open(HERE / "decoupes" / (name + ".png")).convert("RGBA")
    src = src.crop(src.getbbox()).resize((w, h), Image.Resampling.NEAREST)

    def match(pixel):
        if pixel[3] < 128:
            return clear
        return min(palette, key=lambda c: sum((a-b)**2 for a, b in zip(pixel[:3], c)))

    table = {p: match(p) for _, p in src.getcolors(w*h)}
    src.putdata([table[src.getpixel((x, y))] for y in range(h) for x in range(w)])
    return src


def vote(im, rect):
    return max(im.crop(rect).getcolors())[1]


def save(name, im, x, y):
    w, h = im.size
    # Une seule colonne et une seule ligne doivent suffire pour tout étirement.
    if x < w//2:
        assert all(im.crop((i, 0, i+1, h)) == im.crop((x, 0, x+1, h)) for i in range(x, w-x)), name
    if y < h//2:
        assert all(im.crop((0, i, w, i+1)) == im.crop((0, y, w, y+1)) for i in range(y, h-y)), name
    assert im.getchannel("A").getextrema()[1] == 255
    assert all(c[3] in (0, 255) for _, c in im.getcolors())
    im.save(OUT / ("kit-" + name + ".png"))
    assets.append(Image.open(OUT / ("kit-" + name + ".png")).convert("RGBA"))


def rim(im, layers, bevel=2):
    w, h = im.size
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w-1, h-1), clear)
    for i, pair in enumerate(layers):
        a, b = pair if len(pair) == 2 else (pair, pair)
        r, t = w-1-i, h-1-i
        cut = max(0, bevel-i)
        d.polygon([(i+cut,i), (r-cut,i), (r,i+cut), (r,t-cut), (r-cut,t),
                   (i+cut,t), (i,t-cut), (i,i+cut)], a)
        d.line([(i+cut,t), (r-cut,t), (r,t-cut), (r,i+cut)], b)
    return d


def mirror(im, x, y):
    corner = im.crop((0, 0, x, y))
    for u in (0, 1):
        for v in (0, 1):
            part = corner.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if u else corner
            if v:
                part = part.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
            im.paste(part, ((im.width-x)*u, (im.height-y)*v))


for name, source, size, cut in [("case", "case", 32, 5), ("panneau", "panneau", 48, 10),
                                ("fenetre", "modale", 64, 12), ("carte", "carte", 40, 6)]:
    im = grid(source, size, 64 if name == "carte" else size)
    m = size//2
    center = vote(im, (m-5, m-5, m+5, m+5))
    if name in ("case", "carte"):
        d = rim(im, [ink, (steel, iron) if name == "case" else (grain, wood), center])
        d.line((1, 4, 1, 1, 4, 1), silver if name == "case" else gold)
        d.point((2, 2), iron)
    else:
        timber = vote(im, (1, m-6, 4, m+6))
        window = name == "fenetre"
        layers = [ink, (gold, bronze) if window else (light, dark), timber, wood, dark, gold, ink]
        d = rim(im, layers + ([bronze] if window else []) + [center], 3)
        d.polygon([(1,2),(2,1),(9,1),(9,3),(6,3),(3,6),(3,9),(1,9)], iron, ink)
        d.line((1,8,1,2,2,1,8,1), gold if window else steel)
        d.rectangle((2,2,4,4), bronze if window else steel)
        d.point((2,2), shine if window else silver)
        if window:
            d.line((2,10,3,9,3,7,7,3,9,3,10,2), gold)
            d.line((6,10,10,6), gold)
            d.point((7,7), shine)
    mirror(im, cut, cut)
    save(name, im, cut, cut)

# Bandeau compact : conserver le bois latéral sans recouvrir la frise.
im = grid("panneau", 48, 24)
d = rim(im, [ink, (gold, bronze), night], 2)
d.rectangle((2,2,6,21), wood, grain)
d.rectangle((2,2,5,5), steel, iron)
d.point((3,3), silver)
mirror(im, 8, 6)
im.paste(im.crop((0,6,8,18)).transpose(Image.Transpose.FLIP_LEFT_RIGHT), (40,6))
save("panneau-fin", im, 8, 6)

# L'arche reste à taille fixe, hors de la tranche centrale.
im = grid("modale", 106, 71).crop((33, 0, 73, 10))
d = ImageDraw.Draw(im)
for x in range(20):
    y = max(0, 9 - (x-5)*2//3)
    d.line((x,0,x,9), clear)
    if y < 9:
        d.line((x,y,x,9), wood)
        for k, c in enumerate([ink, gold, bronze, dark, grain, gold, ink, night, night, night]):
            if y+k < 10:
                d.point((x,y+k), c)
im.paste(im.crop((0,0,20,10)).transpose(Image.Transpose.FLIP_LEFT_RIGHT), (20,0))
save("fenetre-arche", im, 20, 5)

for state in ("normal", "survol", "presse", "desactive"):
    im = grid("bouton-" + state, 40, 24)
    base = vote(im, (8, 7, 32, 17))
    trim = vote(im, (6, 2, 34, 3))
    pressed = vote(im, (6, 7, 34, 10))
    for primary in (False, True):
        face, edge, top, bottom = base, trim, light, dark
        if state == "survol":
            face, edge, top = base, cyan, shine
        if state == "presse":
            face, edge, top, bottom = pressed, trim, ink, grain
        if primary:
            face = {"normal": gold, "survol": amber, "presse": gold, "desactive": iron}[state]
            if state == "normal":
                edge, top = bronze, shine
        if state == "desactive":
            face, edge, top, bottom = base if primary else iron, trim, silver, dark
        d = rim(im, [ink, edge, (top, bottom), face], 3)
        # Rivets aux quatre angles, jamais sur une tranche verticale extensible.
        d.rectangle((3, 3, 5, 5), ink)
        d.point((4, 4), silver if state == "desactive" else shine)
        mirror(im, 6, 6)
        save("bouton-" + ("primaire-" if primary else "") + state, im, 11, 6)

im = grid("titre", 80, 28)
paper = vote(im, (27, 9, 53, 19))
d = rim(im, [ink, grain, bronze, shine, paper], 5)
d.polygon([(0,8),(5,3),(10,3),(10,24),(5,24),(0,19)], wood, ink)
d.polygon([(1,13),(4,10),(7,13),(4,16)], gold, bronze)
d.point((4,12), shine)
d.rectangle((8,1,15,26), bronze, ink)
d.rectangle((10,2,13,25), shine)
d.rectangle((9,3,14,5), paper, bronze)
d.line((11,4,13,4), grain)
mirror(im, 17, 7)
im.paste(im.crop((0,0,17,28)).transpose(Image.Transpose.FLIP_LEFT_RIGHT), (63,0))
save("titre", im, 22, 14)

im = Image.new("RGBA", (40, 14))
d = ImageDraw.Draw(im)
d.polygon([(0,1),(39,1),(36,7),(39,12),(0,12),(3,7)], "#999999", ink)
d.rectangle((4,0,35,13), "#ffffff", ink)
d.line((5,12,34,12), "#cccccc")
save("ruban-rarete", im, 10, 7)

for kind in ("vie", "mana"):
    im = grid("barre-" + kind, 64, 10)
    cap = vote(im, (1,3,5,7))
    d = rim(im, [ink, (steel, iron), pit], 3)
    d.polygon([(0,4),(4,0),(8,4),(8,5),(4,9),(0,5)], gold, ink)
    d.rectangle((2,2,6,7), cap, bronze)
    d.line((4,4,4,5), cyan if kind == "mana" else shine)
    mirror(im, 10, 5)
    save("barre-hud-" + kind, im, 10, 4)

if args.preview:
    sheet = Image.new("RGB", (240, 185), "#423754")
    x = y = height = 0
    for im in assets:
        if x + im.width > sheet.width:
            x, y, height = 0, y + height + 3, 0
        sheet.paste(im, (x, y), im)
        x += im.width + 3
        height = max(height, im.height)
    assert y + height <= sheet.height
    sheet.resize((960, 740), Image.Resampling.NEAREST).save(args.preview)

