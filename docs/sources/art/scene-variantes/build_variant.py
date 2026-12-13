#!/usr/bin/env python3
"""Runes, ambiance, scene.json et maquettes 1280x720 d'une variante (bibliothèque, crypte).

Usage : py build_variant.py <bibliotheque|crypte>
Lit ../scene-<nom>/variant.json (couleurs de runes, flammes, faisceaux, poussière...) et layers/*.png.
Écrit dans ../scene-<nom>/ : layers/runes/*.png (16), layers/ambiance/*.png, scene.json, positions.json (copie
exacte de celui du salon), maquette-scene-sans-interface.png, maquette-scene.png (avec l'interface), runes.png.
La géométrie (20 emplacements) est celle du salon : jamais recalculée ici.
"""
import json, math, os, random, shutil, sys
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, ".."))
sys.path.insert(0, os.path.join(ART, "plateau-cote"))
import build_maquette as bm  # noqa: E402

name = sys.argv[1]
D = os.path.join(ART, "scene-" + name)
V = json.load(open(os.path.join(D, "variant.json"), encoding="utf-8"))
L = os.path.join(D, "layers")
shutil.copyfile(os.path.join(ART, "scene-salon", "positions.json"), os.path.join(D, "positions.json"))
POS = json.load(open(os.path.join(D, "positions.json")))
W, H = 640, 360
ALLIES = {"AF1": "haraald", "AF3": "thierry", "AB2": "auron", "AB4": "dagslys", "AB0": "peikko"}
ENEMIES = {"EF1": "guerrier", "EF3": "guerrier", "EB2": "archer"}
HOVER = "AF4"


def rgba(h, a=255):
    return bm.rgb(h, a)


def load(n):
    return Image.open(os.path.join(L, n)).convert("RGBA")


# --- runes --------------------------------------------------------------------------------------
RX, RY = 26, 7


def rune(state, side, rank):
    w, h = 60, 20
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rc = V["runes"]
    base = rc["ally"] if side == "ally" else rc["enemy"]
    alpha = {"repos": rc.get("alpha_repos", 105), "survol": 215, "valide": 235, "cible": 235}[state]
    col = {"repos": base, "survol": "#ffe9a8", "valide": "#85ec8a", "cible": "#ffda83"}[state]
    cx, cy = w // 2, h // 2 + 1
    if state != "repos":
        glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(glow).ellipse([cx - RX - 1, cy - RY - 1, cx + RX + 1, cy + RY + 1], fill=rgba(col, 70))
        im.alpha_composite(glow)
        d = ImageDraw.Draw(im)
    d.ellipse([cx - RX, cy - RY, cx + RX, cy + RY], outline=rgba(col, alpha))
    d.ellipse([cx - RX + 5, cy - RY + 2, cx + RX - 5, cy + RY - 2], outline=rgba(col, alpha // 2))
    for k in range(4):
        ang = k * math.pi / 2 + (math.pi / 4 if side == "enemy" else 0)
        px, py = cx + math.cos(ang) * (RX - 2), cy + math.sin(ang) * (RY - 1)
        if rank == "avant":
            d.polygon([(px, py - 2), (px + 2, py), (px, py + 2), (px - 2, py)], fill=rgba(col, alpha))
        else:
            d.rectangle([px - 1, py - 1, px, py], fill=rgba(col, alpha))
    return im


def draw_runes(c, hover=None):
    for side in ("ally", "enemy"):
        for p in POS[side]:
            c.alpha_composite(rune("survol" if p["id"] == hover else "repos", side, p["rank"]), (p["x"] - 30, p["y"] - 11))


# --- ambiance : flammes, halo, poussière --------------------------------------------------------
def hexrgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


SHAPES = [
    [(1, 4, 4), (2, 3, 4), (3, 3, 4), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
    [(0, 4, 4), (1, 3, 4), (2, 3, 4), (3, 3, 5), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
    [(1, 3, 3), (2, 3, 4), (3, 3, 4), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
    [(0, 3, 3), (1, 3, 4), (2, 3, 4), (3, 2, 4), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
]


def make_ambiance():
    out = os.path.join(L, "ambiance")
    os.makedirs(out, exist_ok=True)
    f = V["flame"]
    OR, YE, PA = (hexrgb(f["outer"]) + (255,), hexrgb(f["mid"]) + (255,), hexrgb(f["core"]) + (255,))
    strip = Image.new("RGBA", (32, 12), (0, 0, 0, 0))
    for i, shape in enumerate(SHAPES):
        fr = Image.new("RGBA", (8, 12), (0, 0, 0, 0)); d = ImageDraw.Draw(fr)
        for y, x0, x1 in shape:
            d.line([(x0, y + 1), (x1, y + 1)], fill=OR)
        for y, x0, x1 in shape[2:-1]:
            if x1 - x0 >= 1:
                d.line([(x0 + 1 if x1 - x0 > 2 else x0, y + 1), (x1 - 1 if x1 - x0 > 2 else x1, y + 1)], fill=YE)
        for y, x0, x1 in shape[-4:-1]:
            d.point((3, y + 1), fill=PA); d.point((4, y + 1), fill=PA)
        strip.alpha_composite(fr, (i * 8, 0))
    strip.save(os.path.join(out, "flamme-4x.png"))
    halo = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(halo)
    for r, a in ((15, 22), (11, 34), (7, 50), (3, 70)):
        d.ellipse([16 - r, 16 - r, 16 + r - 1, 16 + r - 1], fill=hexrgb(V["halo"]) + (a,))
    halo.save(os.path.join(out, "halo-flamme.png"))
    dust = Image.new("RGBA", (8, 2), (0, 0, 0, 0)); d = ImageDraw.Draw(dust)
    c = hexrgb(V["dust"]["color"]) + (255,)
    d.point((0, 0), fill=c); d.line([(2, 0), (3, 0)], fill=c); d.rectangle([5, 0, 6, 1], fill=c)
    dust.save(os.path.join(out, "poussiere-3.png"))
    if V.get("mist"):      # bande de brume (crypte) : 96x24, ellipses empilées, alpha très faible
        mist = Image.new("RGBA", (96, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(mist)
        mc = hexrgb(V["mist"])
        for k, a in enumerate((14, 20, 26)):
            d.ellipse([k * 6, 2 + k * 3, 96 - k * 6 - 1, 24 - k * 3 - 1], fill=mc + (a,))
        mist.save(os.path.join(out, "brume.png"))


def ambiance(c, seed=3):
    rng = random.Random(seed)
    glow = Image.new("RGBA", c.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    hc = hexrgb(V["halo"])
    for x, y in V["flames"] + V.get("halos_extra", []):
        for r, a in ((16, 16), (10, 26), (5, 40)):
            gd.ellipse([x - r, y - r + 4, x + r, y + r + 4], fill=hc + (a,))
    glow = glow.filter(ImageFilter.GaussianBlur(1.2))
    c.alpha_composite(glow)
    # flammes dessinées (image 0 de la bande) sur les flammes peintes
    strip = Image.open(os.path.join(L, "ambiance", "flamme-4x.png")).convert("RGBA")
    for i, (x, y) in enumerate(V["flames"]):
        c.alpha_composite(strip.crop(((i % 4) * 8, 0, (i % 4) * 8 + 8, 12)), (x - 4, y - 1))
    d = ImageDraw.Draw(c)
    dc = hexrgb(V["dust"]["color"])
    for zone in V["dust_zones"]:
        for _ in range(V["dust"]["count"]):
            x = rng.randint(zone[0], zone[2]); y = rng.randint(zone[1], zone[3])
            d.point((x, y), fill=dc + (rng.choice([70, 100, 150]),))
    if V.get("mist"):
        mist = Image.open(os.path.join(L, "ambiance", "brume.png")).convert("RGBA")
        for (x, y) in V["mist_spots"]:
            c.alpha_composite(mist, (x, y))
    lc = hexrgb(V["line"]["color"])
    for y in range(118, 360):
        a = V["line"]["alpha"] + int(V["line"]["amp"] * math.sin(y * 0.09))
        d.point((320, y), fill=lc + (a,))


# --- scène --------------------------------------------------------------------------------------
def paste_at(c, im, xy):
    x, y = xy
    crop = im.crop((max(0, -x), max(0, -y), min(im.width, c.width - x), min(im.height, c.height - y)))
    c.alpha_composite(crop, (max(0, x), max(0, y)))


def draw_units(c):
    items = []
    for side, table in (("ally", ALLIES), ("enemy", ENEMIES)):
        for p in POS[side]:
            if p["id"] in table:
                items.append((p["y"], p["x"], side, table[p["id"]]))
    for fy, fx, side, nm in sorted(items):
        im = bm.sprite(nm, "R" if side == "ally" else "L")
        bm.ellipse_shadow(c, fx, fy, 30, "#0e0618", 150)
        bm.socle(c, fx, fy, 40, bm.ALLY if side == "ally" else bm.ENEMY)
        c.alpha_composite(im, (int(fx - im.width / 2), int(fy - im.height + 3)))


def scene(hover=None, units=True):
    c = Image.new("RGBA", (W, H), rgba(V["fond"]))
    c.alpha_composite(load("loin.png"), (220, 0))
    paste_at(c, load("mur.png"), (-4, 0))
    draw_runes(c, hover)
    if units:
        draw_units(c)
    paste_at(c, load("premier-plan.png"), (-12, 0))
    ambiance(c)
    return c


def up2(im):
    return im.resize((W * 2, H * 2), Image.NEAREST)


def vignette(img, s=0.35):
    vg = Image.new("RGBA", img.size, (0, 0, 0, 0)); vd = ImageDraw.Draw(vg)
    w, h = img.size
    for i in range(16):
        vd.rectangle([i * 5, i * 5, w - 1 - i * 5, h - 1 - i * 5], outline=(14, 6, 24, int(s * (16 - i) * 4)), width=5)
    img.alpha_composite(vg)


def write_scene_json():
    sal = json.load(open(os.path.join(ART, "scene-salon", "scene.json"), encoding="utf-8"))
    sal["scene"] = name
    sal["flames"] = V["flames"]
    sal["flame_layer"] = V["flame_layer"]
    sal["halos_extra"] = V.get("halos_extra", [])
    sal["moon_beams"] = V["beams"]
    sal["dust_zones"] = V["dust_zones"]
    sal["carpet"]["line_color"] = V["line"]["color"]
    sal["carpet"]["kind"] = V["frontier"]
    sal["ambiance"] = {"flame_colors": V["flame"], "halo": V["halo"], "dust": V["dust"], "runes": V["runes"],
                       "mist": V.get("mist"), "mist_spots": V.get("mist_spots"), "beam_color": V["beam_color"]}
    json.dump(sal, open(os.path.join(D, "scene.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)


def build():
    runes_dir = os.path.join(L, "runes")
    os.makedirs(runes_dir, exist_ok=True)
    sheet = Image.new("RGBA", (60 * 4 * 4 + 20, 20 * 2 * 4 + 12), hexrgb(V["fond"]) + (255,))
    for j, (side, rank) in enumerate((("ally", "avant"), ("enemy", "arriere"))):
        for i, st in enumerate(("repos", "survol", "valide", "cible")):
            sheet.alpha_composite(rune(st, side, rank).resize((240, 80), Image.NEAREST), (4 + i * 244, 4 + j * 84))
    sheet.convert("RGB").save(os.path.join(D, "runes.png"))
    for side in ("ally", "enemy"):
        for rank in ("avant", "arriere"):
            for st in ("repos", "survol", "valide", "cible"):
                rune(st, side, rank).save(os.path.join(runes_dir, f"rune-{side}-{rank}-{st}.png"))
    make_ambiance()
    write_scene_json()
    sc = up2(scene())
    vignette(sc)
    sc.convert("RGB").save(os.path.join(D, "maquette-scene-sans-interface.png"))
    full = up2(scene(hover=HOVER))
    vignette(full)
    bm.HERE = D
    bm.bg_scene = lambda dark=0.78: full.copy()
    bm.build_world = lambda *a, **k: Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bm.preparation(5, "maquette-scene.png")
    print("ok", name)


if __name__ == "__main__":
    build()
