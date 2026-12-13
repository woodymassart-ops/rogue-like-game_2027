"""Planche de revue : nouveaux ennemis + 2 ennemis existants + 2 héros, échelle du jeu (x2 sur 1280x720), fonds crypte et bibliothèque.
Usage : py -3.13 docs/sources/art/ennemis-run-long/make_planche.py"""
from pathlib import Path
from PIL import Image, ImageDraw
ROOT = Path(__file__).resolve().parents[4]
U = ROOT / "Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits"
F = Path(__file__).parent / "final"
def spr(i): return Image.open((F if (F / f"{i}_0.png").exists() else U) / f"{i}_0.png").convert("RGBA")
def panel(bg, ids, title):
    L = ROOT / f"docs/sources/art/{bg}/layers"; base = Image.new("RGBA", (640, 360), (0, 0, 0, 255))
    for n, o in (("fond-nuit", (-8, -8)), ("loin", (220, 0)), ("mur", (-4, 0)), ("sol", (0, 117))):
        base.alpha_composite(Image.open(L / f"{n}.png").convert("RGBA"), (max(o[0], 0), max(o[1], 0)) if o[0] >= 0 and o[1] >= 0 else (0, 0)) if o[0] >= 0 and o[1] >= 0 else base.alpha_composite(Image.open(L / f"{n}.png").convert("RGBA").crop((-o[0], -o[1], -o[0] + 640, -o[1] + 360)), (0, 0))
    c = base.resize((1280, 720), Image.NEAREST); fg = Image.open(L / "premier-plan.png").convert("RGBA")
    d = ImageDraw.Draw(c)
    tot = sum(spr(i).width * 2 for i in ids) + 22 * (len(ids) - 1); x = (1280 - tot) // 2; ground = 600
    for i in ids:
        s = spr(i); s = s.resize((s.width * 2, s.height * 2), Image.NEAREST)
        if i in ("auron", "dagslys"): s = s  # héros déjà tournés vers la droite
        ell = Image.new("RGBA", (s.width, 20), (0, 0, 0, 0)); ImageDraw.Draw(ell).ellipse((6, 2, s.width - 6, 18), fill=(0, 0, 0, 110))
        c.alpha_composite(ell, (x, ground - 12)); c.alpha_composite(s, (x, ground - s.height + 4))
        d.text((x, ground + 14), i, fill=(255, 255, 255, 255)); x += s.width + 22
    fgc = fg.crop((12, 0, 652, 360)).resize((1280, 720), Image.NEAREST); c.alpha_composite(fgc)
    d.rectangle((0, 0, 1280, 22), fill=(0, 0, 0, 170)); d.text((8, 5), title, fill=(255, 255, 255, 255))
    return c
a = panel("scene-crypte", ["auron", "dagslys", "guerrier", "spectre", "veilleur"], "Crypte : heros (droite) | guerrier, spectre (existants) | Veilleur des tombes (nouveau)")
a2 = panel("scene-crypte", ["auron", "dagslys", "orsolf", "orsolf-ombre"], "Crypte, round 22 : heros | Orsolf le Gisant (phase 1) | Orsolf l'Ombre (phase 2)")
b = panel("scene-bibliotheque", ["auron", "dagslys", "tour", "guerrier", "grimoire", "orelie"], "Bibliotheque : heros | tour, guerrier (existants) | Grimoire hante, Dame Orelie (nouveaux)")
out = Image.new("RGBA", (1280, 2160))
for k, im in enumerate((a, a2, b)): out.paste(im, (0, 720 * k))
out.convert("RGB").save(Path(__file__).parent / "planche-revue.png")
