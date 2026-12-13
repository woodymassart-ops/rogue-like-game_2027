#!/usr/bin/env python3
"""Maquette de la scène du plateau (1280x720) : couches de scene-salon/layers + vrais sprites x2 + marques
de préparation + interface actuelle en surimpression.

Usage : py build_scene.py
Sorties (ce dossier) : maquette-scene.png (préparation, interface), maquette-scene-sans-interface.png,
                       maquette-scene-survol.png (une rune allumée), runes.png (états de la marque au sol).
L'interface est celle de ../plateau-cote/build_maquette.py (importée, pas recopiée).
"""
import json, math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "plateau-cote"))
import build_maquette as bm  # noqa: E402

L = os.path.join(HERE, "layers")
POS = json.load(open(os.path.join(HERE, "positions.json")))
W, H = 640, 360

# --- Données de la scène ---------------------------------------------------------------------
ALLIES = {"AF1": "haraald", "AF3": "thierry", "AB2": "auron", "AB4": "dagslys", "AB0": "peikko"}
ENEMIES = {"EF1": "guerrier", "EF3": "guerrier", "EB2": "archer"}
HOVER = "AF4"   # emplacement survolé pendant le glisser-déposer


def load(name):
    return Image.open(os.path.join(L, name)).convert("RGBA")


def rgba(h, a=255):
    return bm.rgb(h, a)


# --- Marques au sol : runes pâles -----------------------------------------------------------
RX, RY = 26, 7


def rune(state="repos", side="ally", rank="avant"):
    """Sprite de rune (60x20, centre = pied). Trois états : repos, survol, valide."""
    w, h = 60, 20
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    base = "#9deff2" if side == "ally" else "#ff9aa8"
    alpha = {"repos": 105, "survol": 215, "valide": 235, "cible": 235}[state]
    col = {"repos": base, "survol": "#ffe9a8", "valide": "#85ec8a", "cible": "#ffda83"}[state]
    cx, cy = w // 2, h // 2 + 1
    if state != "repos":      # lueur
        glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(glow).ellipse([cx - RX - 1, cy - RY - 1, cx + RX + 1, cy + RY + 1], fill=rgba(col, 70))
        im.alpha_composite(glow)
        d = ImageDraw.Draw(im)
    d.ellipse([cx - RX, cy - RY, cx + RX, cy + RY], outline=rgba(col, alpha))
    d.ellipse([cx - RX + 5, cy - RY + 2, cx + RX - 5, cy + RY - 2], outline=rgba(col, alpha // 2))
    # marques : 4 losanges aux pôles pour le rang avant, 4 encoches pour le rang arrière (forme, pas que la couleur)
    for k in range(4):
        ang = k * math.pi / 2 + (math.pi / 4 if side == "enemy" else 0)
        px, py = cx + math.cos(ang) * (RX - 2), cy + math.sin(ang) * (RY - 1)
        if rank == "avant":
            d.polygon([(px, py - 2), (px + 2, py), (px, py + 2), (px - 2, py)], fill=rgba(col, alpha))
        else:
            d.rectangle([px - 1, py - 1, px, py], fill=rgba(col, alpha))
    return im


def draw_runes(canvas, hover=None, side_alpha=1.0):
    for side in ("ally", "enemy"):
        for p in POS[side]:
            st = "survol" if p["id"] == hover else "repos"
            r = rune(st, side, p["rank"])
            canvas.alpha_composite(r, (p["x"] - 30, p["y"] - 11))


# --- Unités ---------------------------------------------------------------------------------
def draw_units(canvas, with_marks=True):
    items = []
    for side, table in (("ally", ALLIES), ("enemy", ENEMIES)):
        for p in POS[side]:
            if p["id"] in table:
                items.append((p["y"], p["x"], side, table[p["id"]]))
    for fy, fx, side, name in sorted(items):
        facing = "R" if side == "ally" else "L"
        im = bm.sprite(name, facing)
        # ombre de contact + socle de camp (cyan allié, rouge ennemi) : lisibilité de l'appartenance
        bm.ellipse_shadow(canvas, fx, fy, 30, "#0e0618", 150)
        bm.socle(canvas, fx, fy, 40, bm.ALLY if side == "ally" else bm.ENEMY)
        canvas.alpha_composite(im, (int(fx - im.width / 2), int(fy - im.height + 3)))


# --- Lumières et poussière (aperçu statique de l'animation d'ambiance) --------------------------
FLAMES = [(224, 33), (241, 33), (396, 33), (413, 33), (47, 176), (30, 189), (64, 189), (15, 198), (78, 198),
          (586, 275), (568, 288), (605, 290)]


def ambiance(canvas, seed=3):
    rng = random.Random(seed)
    glow = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for x, y in FLAMES:
        for r, a in ((16, 16), (10, 26), (5, 40)):
            gd.ellipse([x - r, y - r + 4, x + r, y + r + 4], fill=(255, 170, 70, a))
    glow = glow.filter(ImageFilter.GaussianBlur(1.2))
    canvas.alpha_composite(glow)
    d = ImageDraw.Draw(canvas)
    # poussière dans les faisceaux de lune (points clairs à 1 px, quelques-uns plus gros)
    for zone in (((20, 130), (190, 225)), ((440, 560), (130, 215))):
        for _ in range(14):
            x = rng.randint(*zone[0]); y = rng.randint(*zone[1])
            a = rng.choice([70, 100, 150])
            d.point((x, y), fill=(207, 228, 255, a))
    # lueur le long du tapis (frontière) : filet de lumière chaude
    for y in range(118, 360):
        x0 = 320
        a = 40 + int(24 * math.sin(y * 0.09))
        d.point((x0, y), fill=(255, 224, 138, a))


def paste_at(canvas, im, xy):
    """Pose une couche dont l'origine peut être négative (surépaisseur de parallaxe)."""
    x, y = xy
    crop = im.crop((max(0, -x), max(0, -y), min(im.width, canvas.width - x), min(im.height, canvas.height - y)))
    canvas.alpha_composite(crop, (max(0, x), max(0, y)))


def scene(with_units=True, hover=None, marks=True, fore=True, marks_floor=False):
    c = Image.new("RGBA", (W, H), rgba("#1b1028"))
    far = load("loin.png")
    c.alpha_composite(far, (220, 0))
    c.alpha_composite(load("mur.png"), (0, 0)) if False else paste_at(c, load("mur.png"), (-4, 0))
    if marks:
        draw_runes(c, hover)
    if with_units:
        draw_units(c)
    if marks_floor:
        pass
    if fore:
        paste_at(c, load("premier-plan.png"), (-12, 0))
    ambiance(c)
    return c


def up2(im):
    return im.resize((W * 2, H * 2), Image.NEAREST)


def vignette(img, strength=0.55):
    vg = Image.new("RGBA", img.size, (0, 0, 0, 0))
    vd = ImageDraw.Draw(vg)
    w, h = img.size
    for i in range(16):
        vd.rectangle([i * 5, i * 5, w - 1 - i * 5, h - 1 - i * 5], outline=(14, 6, 24, int(strength * (16 - i) * 4)), width=5)
    img.alpha_composite(vg)


def build():
    # 1) planches de runes
    sheet = Image.new("RGBA", (60 * 4 * 4 + 20, 20 * 2 * 4 + 12), (27, 16, 40, 255))
    for j, (side, rank) in enumerate((("ally", "avant"), ("enemy", "arriere"))):
        for i, st in enumerate(("repos", "survol", "valide", "cible")):
            r = rune(st, side, rank).resize((240, 80), Image.NEAREST)
            sheet.alpha_composite(r, (4 + i * 244, 4 + j * 84))
    sheet.convert("RGB").save(os.path.join(HERE, "runes.png"))
    runes_dir = os.path.join(HERE, "layers", "runes")
    os.makedirs(runes_dir, exist_ok=True)
    for side in ("ally", "enemy"):
        for rank in ("avant", "arriere"):
            for st in ("repos", "survol", "valide", "cible"):
                rune(st, side, rank).save(os.path.join(runes_dir, f"rune-{side}-{rank}-{st}.png"))

    # 2) scène seule
    sc = up2(scene(hover=None))
    vignette(sc, 0.35)
    sc.convert("RGB").save(os.path.join(HERE, "maquette-scene-sans-interface.png"))

    # 3) maquette avec interface actuelle (préparation) : on greffe la scène dans le script d'interface
    bm.HERE = HERE
    full = up2(scene(hover=HOVER))
    vignette(full, 0.35)
    bm.bg_scene = lambda dark=0.78: full.copy()
    bm.build_world = lambda *a, **k: Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bm.preparation(5, "maquette-scene.png")
    print("ok")


if __name__ == "__main__":
    build()
