#!/usr/bin/env python3
"""Maquettes du plateau en vue de côté (1280x720), composées à partir des vrais assets.

Usage :  py build_maquette.py
Sorties (même dossier) : maquette-cote-preparation.png, maquette-cote-combat.png,
                         maquette-cote-duo.png (variante 2x10 en coop, préparation).

Principe : le monde (dalles, estrade, sprites, barres de vie) est dessiné sur une toile
« logique » puis agrandi au plus proche voisin (préparation 640x360 x2, combat 512x288 x2,5),
l'interface est dessinée ensuite directement en 1280x720 sur une grille de 8 px.
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
SPR = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "Prototype", "Resources", "PrototypeUnits")
DECOR = os.path.join(ROOT, "Assets", "_Project", "Art", "Decor", "Manoir")
ITEMS = os.path.join(ROOT, "Assets", "_Project", "Art", "Items", "Resources", "Items")
FONT = os.path.join(ROOT, "Assets", "_Project", "UI", "Fonts", "PixelifySans.ttf")

# --- Palette (docs/briefs/art/plateau-manoir.md + ART.md) -------------------------------
INK = "#1b1028"
VIOLET_D = "#2a1a3d"
VIOLET_M = "#3a2a52"
VIOLET_L = "#4d3a6b"
GOLD_D = "#7a5a2a"
GOLD = "#b88a2e"
GOLD_L = "#e6b84a"
GOLD_XL = "#ffe08a"
IVORY = "#e9dcc3"
IVORY_D = "#b9a98f"
ALLY = "#3DDCDC"      # joueur 1
ALLY2 = "#FF8C42"     # joueur 2
ENEMY = "#FF4D6D"
TXT = "#f4ecd8"
TXT_DIM = "#a99bc4"


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# --- Polices ------------------------------------------------------------------------------
_fonts = {}


def font(size):
    if size not in _fonts:
        f = ImageFont.truetype(FONT, size)
        try:
            f.set_variation_by_axes([400])
        except Exception:
            pass
        _fonts[size] = f
    return _fonts[size]


def text(img, xy, s, size=16, fill=TXT, anchor="la", shadow=True):
    d = ImageDraw.Draw(img)
    d.fontmode = "1"
    if shadow:
        d.text((xy[0], xy[1] + 2), s, font=font(size), fill=rgb(INK), anchor=anchor)
        d.text((xy[0] + 2, xy[1] + 2), s, font=font(size), fill=rgb(INK), anchor=anchor)
    d.text(xy, s, font=font(size), fill=rgb(fill) if isinstance(fill, str) else fill, anchor=anchor)


# --- Sprites -------------------------------------------------------------------------------
# Sens naturel de chaque sprite livré (R = regarde à droite, L = à gauche).
NATURAL = {"auron": "R", "thierry": "R", "dagslys": "R", "brok": "R", "peikko": "R", "haraald": "R",
           "guerrier": "L", "archer": "L", "ignaf": "R", "miguel": "R", "alchimiste": "L", "spectre": "R"}
_sprites = {}


def sprite(name, facing):
    key = (name, facing)
    if key not in _sprites:
        im = Image.open(os.path.join(SPR, name + "_0.png")).convert("RGBA")
        if NATURAL.get(name, "R") != facing:
            im = im.transpose(Image.FLIP_LEFT_RIGHT)
        _sprites[key] = im
    return _sprites[key]


def item_icon(name):
    return Image.open(os.path.join(ITEMS, name + ".png")).convert("RGBA")


def over(base, im, xy):
    base.alpha_composite(im, (int(xy[0]), int(xy[1])))


def layer(size):
    return Image.new("RGBA", size, (0, 0, 0, 0))


# --- Géométrie du plateau (toile logique) ---------------------------------------------------
class Geo:
    """Positions des cases. Toile logique ; col 0 = rang arrière (bord), col 1 = rang avant (centre)."""

    def __init__(self, cw, ch, pitch, f0, gap, colgap, stagger, rows, cx, inset=6, thick=5, voies=1, voie_dx=0, voie_dy=0):
        self.cw, self.ch, self.pitch, self.f0 = cw, ch, pitch, f0
        self.gap, self.colgap, self.stagger, self.rows = gap, colgap, stagger, rows
        self.cx, self.inset, self.thick = cx, inset, thick
        self.voies, self.voie_dx, self.voie_dy = voies, voie_dx, voie_dy
        self.rp = cw + colgap + (voie_dx if voies > 1 else 0)

    def cell(self, side, col, row, voie=0):
        """Centre (x, y) de la dalle ; y du sol (pieds) = y + 0."""
        sgn = -1 if side == "ally" else 1
        off = self.gap + self.cw / 2 + col_off(col) * self.rp + voie * self.voie_dx
        x = self.cx + sgn * off
        # quinconce : les rangées impaires se décalent vers le centre ; les 2 rangs de la même
        # rangée suivent le même décalage
        x -= sgn * (self.stagger if row % 2 else 0)
        y = self.f0 + self.pitch * row - 6 + voie * self.voie_dy
        return x, y

    def feet(self, side, col, row, voie=0):
        x, y = self.cell(side, col, row, voie)
        return x, y + 5

    def extents(self):
        half = self.gap + self.cw + self.rp + (self.voies - 1) * self.voie_dx
        top = self.f0 - 6 - self.ch / 2
        bot = self.f0 + self.pitch * (self.rows - 1) - 6 + self.ch / 2 + self.thick + (self.voies - 1) * self.voie_dy
        return half, top, bot


def col_off(col):
    # col 1 = avant (le plus proche du centre) -> 0 ; col 0 = arrière -> 1
    return 0 if col == 1 else 1


def poly_cell(g, x, y):
    t = g.inset
    return [(x - g.cw / 2 + t, y - g.ch / 2), (x + g.cw / 2 - t, y - g.ch / 2),
            (x + g.cw / 2, y + g.ch / 2), (x - g.cw / 2, y + g.ch / 2)]


def draw_cell(canvas, g, x, y, side, parity, rng, hot=None):
    """Une dalle de marbre : face, veines, arête éclairée, tranche."""
    if side == "ally":
        face = ["#43789a", "#3a6a8c"][parity]
        lite, veinc, edge = "#8fb4e8", "#5d93b8", "#2f4a8a"
        slab = "#1e2f5e"
    else:
        face = ["#8c3a5c", "#7e3454"][parity]
        lite, veinc, edge = "#c8688a", "#a04d70", "#6b2c4a"
        slab = "#4a1f3a"
    w, h = canvas.size
    lay = layer((w, h))
    d = ImageDraw.Draw(lay)
    pts = poly_cell(g, x, y)
    # tranche
    front = [pts[3], pts[2], (pts[2][0], pts[2][1] + g.thick), (pts[3][0], pts[3][1] + g.thick)]
    d.polygon(front, fill=rgb(slab))
    d.polygon(pts, fill=rgb(face))
    # veines
    mask = layer((w, h))
    ImageDraw.Draw(mask).polygon(pts, fill=(255, 255, 255, 255))
    vl = layer((w, h))
    vd = ImageDraw.Draw(vl)
    for _ in range(3):
        vx = x + rng.randint(-int(g.cw / 2) + 8, int(g.cw / 2) - 14)
        vy = y + rng.randint(-int(g.ch / 2) + 4, int(g.ch / 2) - 4)
        for i in range(rng.randint(4, 8)):
            vd.point((vx + i, vy + (i // 3) * rng.choice([0, 1])), fill=rgb(veinc))
    lay.paste(Image.composite(vl, layer((w, h)), mask.split()[3]), (0, 0), vl)
    d = ImageDraw.Draw(lay)
    # arête éclairée (haut-gauche) et ombre (bas-droite)
    d.line([pts[0], pts[1]], fill=rgb(lite))
    d.line([pts[0], pts[3]], fill=rgb(lite))
    d.line([pts[1], pts[2]], fill=rgb(edge))
    d.line([pts[3], pts[2]], fill=rgb(edge))
    # contour sombre
    d.line(pts + [pts[0]], fill=rgb(INK))
    d.line([front[2], front[3]], fill=rgb(INK))
    d.line([pts[3], front[3]], fill=rgb(INK))
    d.line([pts[2], front[2]], fill=rgb(INK))
    if hot:
        d.polygon(pts, fill=rgb(hot, 70))
        d.line(pts + [pts[0]], fill=rgb(hot))
    canvas.alpha_composite(lay)


def draw_stage(canvas, g, stage_tint=None):
    """Estrade : grande dalle sombre sous les cases, filets or, tranche."""
    half, top, bot = g.extents()
    cx = g.cx
    m = 12
    t_in = 14
    pts = [(cx - half - m + t_in, top - m), (cx + half + m - t_in, top - m),
           (cx + half + m, bot + 4), (cx - half - m, bot + 4)]
    d = ImageDraw.Draw(canvas)
    # tranche (épaisseur)
    d.polygon([pts[3], pts[2], (pts[2][0], pts[2][1] + 9), (pts[3][0], pts[3][1] + 9)], fill=rgb("#1b1028"))
    d.polygon([pts[3], pts[2], (pts[2][0], pts[2][1] + 6), (pts[3][0], pts[3][1] + 6)], fill=rgb("#3b2430"))
    d.polygon(pts, fill=rgb(VIOLET_D))
    # damier très discret
    rng = random.Random(7)
    lay = layer(canvas.size)
    ld = ImageDraw.Draw(lay)
    for _ in range(260):
        px = rng.randint(int(pts[0][0]), int(pts[1][0]))
        py = rng.randint(int(pts[0][1]), int(pts[3][1]))
        ld.point((px, py), fill=rgb(VIOLET_L, 120))
    msk = layer(canvas.size)
    ImageDraw.Draw(msk).polygon(pts, fill=(255, 255, 255, 255))
    canvas.alpha_composite(Image.composite(lay, layer(canvas.size), msk.split()[3]))
    d = ImageDraw.Draw(canvas)
    d.line(pts + [pts[0]], fill=rgb(GOLD), width=1)
    inner = [(pts[0][0] + 3, pts[0][1] + 3), (pts[1][0] - 3, pts[1][1] + 3), (pts[2][0] - 4, pts[2][1] - 3),
             (pts[3][0] + 4, pts[3][1] - 3)]
    d.line(inner + [inner[0]], fill=rgb(GOLD_D))
    d.line([pts[0], pts[1]], fill=rgb(GOLD_XL))
    d.line([pts[0], pts[3]], fill=rgb(GOLD_L))
    return pts


def draw_frontier(canvas, g):
    """Ligne de frontière centrale : damier d'ivoire et d'ébène, bordée d'or."""
    half, top, bot = g.extents()
    cx = g.cx
    d = ImageDraw.Draw(canvas)
    x0, x1 = int(cx - 3), int(cx + 3)
    y0, y1 = int(top - 4), int(bot + 1)
    d.rectangle([x0 - 1, y0 - 1, x1 + 1, y1 + 1], fill=rgb(INK))
    for yy in range(y0, y1 + 1, 3):
        for k in range(2):
            c = IVORY if ((yy // 3 + k) % 2 == 0) else "#2a1a3d"
            d.rectangle([x0 + 3 * k, yy, x0 + 3 * k + 2, min(yy + 2, y1)], fill=rgb(c))
    d.line([(x0 - 2, y0 - 1), (x0 - 2, y1 + 1)], fill=rgb(GOLD))
    d.line([(x1 + 2, y0 - 1), (x1 + 2, y1 + 1)], fill=rgb(GOLD))
    # gemmes d'or aux extrémités
    for yy in (y0 - 3, y1 + 3):
        d.rectangle([cx - 3, yy - 2, cx + 2, yy + 2], fill=rgb(GOLD_L), outline=rgb(INK))
        d.point((cx - 1, yy - 1), fill=rgb(GOLD_XL))


def ellipse_shadow(canvas, x, y, w, color=INK, alpha=120, h=None):
    lay = layer(canvas.size)
    h = h or max(5, int(w * 0.25))
    ImageDraw.Draw(lay).ellipse([x - w / 2, y - h / 2, x + w / 2, y + h / 2], fill=rgb(color, alpha))
    canvas.alpha_composite(lay)


def socle(canvas, x, y, w, color):
    h = max(6, int(w * 0.26))
    lay = layer(canvas.size)
    d = ImageDraw.Draw(lay)
    d.ellipse([x - w / 2, y - h / 2, x + w / 2, y + h / 2], fill=rgb(color, 55), outline=rgb(color, 230))
    canvas.alpha_composite(lay)


def put_unit(canvas, name, side, fx, fy, color, flash=False, bar=None, star=0, hero=False):
    """Pose un sprite pieds en (fx, fy), avec ombre et socle de camp."""
    facing = "R" if side == "ally" else "L"
    im = sprite(name, facing)
    socle(canvas, fx, fy, 38, color)
    ellipse_shadow(canvas, fx, fy, 26, INK, 150)
    x, y = fx - im.width / 2, fy - im.height + 3
    if flash:
        al = im.split()[3]
        px = Image.new("RGBA", im.size, (255, 255, 255, 255))
        im = Image.blend(im.convert("RGBA"), px, 0.6)
        im.putalpha(al)
    over(canvas, im, (x, y))
    if bar:
        hp, mana = bar
        bw = 26
        bx, by = fx - bw / 2, y - 6
        d = ImageDraw.Draw(canvas)
        d.rectangle([bx - 1, by - 1, bx + bw, by + (5 if mana is not None else 3)], fill=rgb(INK))
        d.rectangle([bx, by, bx + bw - 1, by + 2], fill=rgb("#2a1a3d"))
        d.rectangle([bx, by, bx + max(1, int((bw - 1) * hp)), by + 2],
                    fill=rgb("#6fd16a" if side == "ally" else "#e86a7a"))
        if mana is not None:
            d.rectangle([bx, by + 4, bx + 1 + int((bw - 2) * mana), by + 4], fill=rgb("#4d73b8"))
    return im, (x, y)


# --- Éléments d'interface (écran 1280x720, grille de 8 px) -----------------------------------
def panel(img, box, fill=VIOLET_D, border=GOLD_D, hi=GOLD, alpha=235):
    x0, y0, x1, y1 = box
    lay = layer(img.size)
    d = ImageDraw.Draw(lay)
    d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=rgb(INK))
    d.rectangle([x0 + 2, y0 + 2, x1 - 3, y1 - 3], fill=rgb(border))
    d.rectangle([x0 + 4, y0 + 4, x1 - 5, y1 - 5], fill=rgb(fill, alpha))
    d.rectangle([x0 + 4, y0 + 4, x1 - 5, y0 + 5], fill=rgb(hi, 150))
    # coins coupés
    for cx_, cy_ in ((x0, y0), (x1 - 2, y0), (x0, y1 - 2), (x1 - 2, y1 - 2)):
        d.rectangle([cx_, cy_, cx_ + 1, cy_ + 1], fill=(0, 0, 0, 0))
    img.alpha_composite(lay)


def button(img, box, label, size=16, primary=False, color=None):
    x0, y0, x1, y1 = box
    fill = "#2f6f78" if primary else "#2f4a8a"
    hi = "#8ff0e8" if primary else "#8fb4e8"
    d = ImageDraw.Draw(img)
    d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=rgb(INK))
    d.rectangle([x0 + 2, y0 + 2, x1 - 3, y1 - 3], fill=rgb(fill))
    d.rectangle([x0 + 2, y0 + 2, x1 - 3, y0 + 3], fill=rgb(hi))
    d.rectangle([x0 + 2, y1 - 5, x1 - 3, y1 - 3], fill=rgb("#1e2f5e" if not primary else "#1d4a50"))
    text(img, ((x0 + x1) // 2, (y0 + y1) // 2 - 2), label, size, fill=color or TXT, anchor="mm")


def slot(img, box, border=VIOLET_L):
    x0, y0, x1, y1 = box
    d = ImageDraw.Draw(img)
    d.rectangle([x0, y0, x1 - 1, y1 - 1], fill=rgb(INK))
    d.rectangle([x0 + 2, y0 + 2, x1 - 3, y1 - 3], fill=rgb("#22153a"), outline=rgb(border))


def pip(img, xy, color, size=8, filled=True):
    d = ImageDraw.Draw(img)
    x, y = xy
    d.rectangle([x, y, x + size - 1, y + size - 1], fill=rgb(INK))
    d.rectangle([x + 2, y + 2, x + size - 3, y + size - 3], fill=rgb(color) if filled else rgb("#22153a"))


def diamond(img, cx, cy, r, color):
    d = ImageDraw.Draw(img)
    d.polygon([(cx, cy - r - 2), (cx + r + 2, cy), (cx, cy + r + 2), (cx - r - 2, cy)], fill=rgb(INK))
    d.polygon([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], fill=rgb(color))


def portrait(name, side, size=44):
    """Tête du sprite recadrée pour les cartes de la frise (échelle 1)."""
    im = sprite(name, "R" if side == "ally" else "L")
    bbox = im.getbbox()
    im = im.crop(bbox)
    w = min(im.width, size)
    top = im.crop((max(0, (im.width - w) // 2), 0, max(0, (im.width - w) // 2) + w, min(im.height, size - 4)))
    return top


def fit_icon(im, box, scale=None):
    """Mise à l'échelle entière d'une icône pour qu'elle tienne dans la boîte."""
    bw, bh = box
    s = scale or max(1, min(bw // im.width, bh // im.height))
    if s < 1:
        s = 1
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


def frise(img, x0, y0, cards, card_w=124, card_h=48, gap=6, active=0):
    for i, (name, side, label) in enumerate(cards):
        x = x0 + i * (card_w + gap)
        col = ALLY if side == "ally" else ENEMY
        act = i == active
        panel(img, (x, y0, x + card_w, y0 + card_h), fill="#2a1a3d" if not act else "#4d3a6b",
              border=GOLD_L if act else "#4d3a6b", hi=col)
        d = ImageDraw.Draw(img)
        d.rectangle([x + 4, y0 + 6, x + 7, y0 + card_h - 7], fill=rgb(col))
        pt = portrait(name, side, 40)
        over(img, pt, (x + 12 + (36 - pt.width) // 2, y0 + 5))
        lines = label.split("\n")
        for k, ln in enumerate(lines):
            text(img, (x + card_w - 8, y0 + 8 + 18 * k if len(lines) > 1 else y0 + 14), ln, 16,
                 fill=GOLD_XL if (act and k == 0 and len(lines) > 1) else TXT, anchor="ra")


def bg_scene(dark=0.78):
    bg = Image.open(os.path.join(DECOR, "fond-salon.png")).convert("RGBA").resize((1280, 720), Image.NEAREST)
    shade = Image.new("RGBA", bg.size, (27, 16, 40, int(255 * (1 - dark))))
    bg.alpha_composite(shade)
    # vignette
    vg = layer(bg.size)
    vd = ImageDraw.Draw(vg)
    for i in range(14):
        a = int(10 * (14 - i))
        vd.rectangle([i * 6, i * 6, 1279 - i * 6, 719 - i * 6], outline=(14, 6, 24, min(a, 90)), width=6)
    bg.alpha_composite(vg)
    return bg


def upscale(canvas, scale):
    return canvas.resize((int(canvas.width * scale), int(canvas.height * scale)), Image.NEAREST)


# --- Données de la scène ---------------------------------------------------------------------
# (nom, col, row) col 1 = rang avant, col 0 = rang arrière
ALLIES = [("haraald", 1, 1), ("thierry", 1, 3), ("auron", 0, 2), ("dagslys", 0, 4), ("peikko", 0, 0)]
ENEMIES = [("guerrier", 1, 1), ("guerrier", 1, 3), ("archer", 0, 2)]


def build_world(size, geo, allies, enemies, labels=True, combat=None, hot=None):
    """Dessine estrade, dalles, frontière, unités. Renvoie la toile logique."""
    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    draw_stage(canvas, geo)
    rng = random.Random(42)
    hot_cells = dict((combat or {}).get("hot", {}))
    hot_cells.update(hot or {})
    for side in ("enemy", "ally"):
        for col in (0, 1):
            cells = [(geo.cell(side, col, row, v)[1], v, row) for row in range(geo.rows) for v in range(geo.voies)]
            for _, v, row in sorted(cells):
                x, y = geo.cell(side, col, row, v)
                draw_cell(canvas, geo, x, y, side, (col + row + v) % 2, rng, hot_cells.get((side, col, row)))
    draw_frontier(canvas, geo)
    if labels:
        # étiquettes de rang posées sur le bord de l'estrade
        for side in ("ally", "enemy"):
            for col in (0, 1):
                x, y = geo.cell(side, col, 0)
                lab = "AVANT" if col == 1 else "ARRIERE"
                pass
    # unités rangées par profondeur (pieds) pour un recouvrement correct
    items = []
    for t in allies:
        items.append(("ally", t[0], t[1], t[2], t[3] if len(t) > 3 else 0))
    for t in enemies:
        items.append(("enemy", t[0], t[1], t[2], t[3] if len(t) > 3 else 0))
    items.sort(key=lambda t: (geo.feet(t[0], t[2], t[3], t[4])[1], t[2]))
    for side, n, c, r, v in items:
        fx, fy = geo.feet(side, c, r, v)
        ov = (combat or {}).get("override", {}).get((side, n, c, r))
        extra = (combat or {}).get("units", {}).get((side, n, c, r), {})
        if ov:
            fx, fy = ov
        col = (ALLY if v == 0 else ALLY2) if side == "ally" else ENEMY
        if combat and "ghost" in extra:
            for gx, ga in extra["ghost"]:
                gim = sprite(n, "R")
                al = gim.split()[3].point(lambda v, ga=ga: v * ga // 255)
                tint = Image.new("RGBA", gim.size, rgb("#7fe8ff", 255))
                tint.putalpha(al)
                over(canvas, tint, (gx - gim.width / 2, fy - gim.height + 3))
        put_unit(canvas, n, side, fx, fy, col, flash=extra.get("flash", False), bar=extra.get("bar"),
                 hero=(n == "auron"))
    return canvas


def tags_prep(img, geo, scale):
    """Étiquettes AVANT / ARRIÈRE en bas de l'estrade (écran)."""
    half, top, bot = geo.extents()
    for side in ("ally", "enemy"):
        for col in (0, 1):
            x, _ = geo.cell(side, col, 0)
            lab = "Avant" if col == 1 else "Arrière"
            text(img, (x * scale, (bot + 11) * scale), lab, 16, fill=TXT_DIM, anchor="mt")


def common_header(img, combat=False):
    pass


# ============================================================================================
#                                      PRÉPARATION
# ============================================================================================
def preparation(rows=5, name="maquette-cote-preparation.png"):
    img = bg_scene()
    # géométrie logique 640x360 (x2)
    if rows == 5:
        geo = Geo(cw=86, ch=32, pitch=44, f0=88, gap=14, colgap=4, stagger=7, rows=5, cx=320)
        spr_scale = 1
    else:  # duo : chaque rang compte 10 cases en zigzag (2 voies de 5, J2 décalée d'un demi-pas)
        geo = Geo(cw=62, ch=24, pitch=38, f0=95, gap=12, colgap=6, stagger=0, rows=5, cx=320, thick=4,
                  voies=2, voie_dx=46, voie_dy=19, inset=5)
    allies, enemies = ALLIES, ENEMIES
    if rows == 10:
        allies = [("haraald", 1, 1, 0), ("thierry", 1, 3, 0), ("auron", 0, 2, 0), ("dagslys", 0, 4, 0), ("peikko", 0, 0, 0),
                  ("brok", 1, 0, 1), ("miguel", 1, 2, 1), ("nox", 1, 4, 1), ("ignaf", 0, 1, 1), ("brikk", 0, 3, 1)]
        enemies = [("guerrier", 1, 1, 0), ("guerrier", 1, 3, 0), ("archer", 0, 2, 0), ("slime", 1, 2, 1),
                   ("archer", 0, 0, 1), ("guerrier", 1, 4, 1), ("spectre", 0, 3, 1)]
    world = build_world((640, 360), geo, allies, enemies, hot={("ally", 1, 2): "#6fd16a"} if rows == 5 else None)
    # le duo est tracé avec les sprites à l'échelle 1 (décision de brief)
    img.alpha_composite(upscale(world, 2))
    if rows == 10:
        half, top, bot = geo.extents()
        # légende des voies (J1 cyan, J2 orange), en bas de l'estrade
        yy = int((bot + 18) * 2) - 6
        for k, (lab, colr) in enumerate((("J1", ALLY), ("J2", ALLY2))):
            x = int((320 - half + 10) * 2) + k * 70
            ImageDraw.Draw(img).rectangle([x, yy - 6, x + 12, yy + 6], fill=rgb(colr), outline=rgb(INK))
            text(img, (x + 20, yy), lab, 16, fill=colr, anchor="lm")

    # --- En-tête : titre | frise | round -----------------------------------------------------
    panel(img, (8, 6, 230, 58))
    text(img, (119, 32), "MANOIR DES HAUKKE", 16, fill=GOLD_XL, anchor="mm")
    cards = [("auron", "ally", "Ultime\ndans 1"), ("thierry", "ally", "dans 2"), ("guerrier", "enemy", "dans 3"),
             ("archer", "enemy", "dans 4"), ("haraald", "ally", "dans 5"), ("guerrier", "enemy", "dans 6")]
    text(img, (240, 32), "FRISE", 16, fill=TXT_DIM, anchor="lm", shadow=True)
    frise(img, 296, 8, cards, card_w=116, card_h=48, gap=6, active=0)
    panel(img, (1050, 6, 1272, 58))
    text(img, (1062, 20), "Round 1 · Avant-poste 1", 16, fill=GOLD_XL, anchor="lm")
    text(img, (1062, 42), "Voile 20  ·  6 lueurs", 16, fill=TXT, anchor="lm")
    if rows == 10:
        # duo : panneaux repliés en rails d'icônes, le plateau prend toute la largeur
        for x0, items_ in ((8, ("BANC", "MALLE", "SYN.")), (1224, ("SYN.", "VENTE", ""))):
            pass
        panel(img, (8, 66, 70, 330))
        text(img, (39, 84), "BANC", 16, fill=GOLD_XL, anchor="mm")
        for i, n in enumerate(("miguel", "brok")):
            slot(img, (14, 98 + i * 66, 64, 160 + i * 66 - 4))
            im = sprite(n, "R")
            over(img, im.resize((im.width * 4 // 5, im.height * 4 // 5), Image.NEAREST), (19, 102 + i * 66))
        panel(img, (8, 340, 70, 586))
        text(img, (39, 358), "MALLE", 16, fill=GOLD_XL, anchor="mm")
        for i, n in enumerate(("lame", "orbe", "sceau")):
            slot(img, (14, 372 + i * 52, 64, 420 + i * 52))
            ic = fit_icon(item_icon(n), (40, 40))
            over(img, ic, (39 - ic.width // 2, 396 + i * 52 - ic.height // 2))
        panel(img, (1210, 66, 1272, 330))
        text(img, (1241, 84), "SYN.", 16, fill=GOLD_XL, anchor="mm")
        for i, col in enumerate(("#6a994e", "#9ad1d4", "#e6b84a", "#c4a0e8")):
            diamond(img, 1241, 112 + i * 40, 8, col)
            text(img, (1241, 130 + i * 40), ["2/4", "1/2", "1/2", "1/3"][i], 16, fill=TXT, anchor="mm")
        button(img, (1210, 506, 1272, 586), "Prêt", size=16, primary=True)
    else:
        # --- Colonne gauche : banc et malle (proches des alliés) ---------------------------------
        panel(img, (8, 66, 230, 262))
        text(img, (20, 84), "BANC  2/6", 16, fill=GOLD_XL, anchor="lm")
        for i in range(6):
            bx = 18 + (i % 3) * 68
            by = 100 + (i // 3) * 76
            slot(img, (bx, by, bx + 64, by + 72))
        for i, n in enumerate(("miguel", "brok")):
            im = sprite(n, "R")
            bx = 18 + i * 68
            over(img, im, (bx + (64 - im.width) // 2, 100 + 72 - im.height - 2))
        panel(img, (8, 270, 230, 424))
        text(img, (20, 288), "MALLE  3/6", 16, fill=GOLD_XL, anchor="lm")
        names = ["lame", "orbe", "sceau"]
        for i in range(6):
            bx = 18 + (i % 3) * 68
            by = 304 + (i // 3) * 56
            slot(img, (bx, by, bx + 64, by + 52))
            if i < len(names):
                ic = item_icon(names[i])
                ic = fit_icon(ic, (56, 44))
                over(img, ic, (bx + (64 - ic.width) // 2, by + (52 - ic.height) // 2))
        # graine / recommencer
        panel(img, (8, 432, 230, 586))
        text(img, (20, 450), "Graine 17", 16, fill=TXT_DIM, anchor="lm")
        button(img, (18, 470, 220, 508), "Recommencer")
        text(img, (20, 528), "Glisse vers le plateau", 16, fill=TXT_DIM, anchor="lm")
        text(img, (20, 556), "Vente : zone à droite", 16, fill=TXT_DIM, anchor="lm")
        # --- Colonne droite : équipe, synergies, vente, Prêt -------------------------------------
        panel(img, (1050, 66, 1272, 118))
        text(img, (1062, 84), "Équipe  5/8", 16, fill=GOLD_XL, anchor="lm")
        for i in range(8):
            pip(img, (1062 + i * 22, 98), ALLY if i < 5 else "#22153a", size=16 if False else 12, filled=i < 5)
        panel(img, (1050, 126, 1272, 432))
        text(img, (1062, 144), "SYNERGIES", 16, fill=GOLD_XL, anchor="lm")
        syn = [("Terre", 2, 4, "#6a994e", "+2 PV (équipe)", True), ("Céleste", 1, 2, "#9ad1d4", "Aube : +1 ATQ", False),
               ("Nain", 1, 2, "#e6b84a", "Rempart", False), ("Humain", 1, 3, "#c4a0e8", "Soin +2", False)]
        for i, (nm, c, mx, col, desc, on) in enumerate(syn):
            y = 166 + i * 64
            slot(img, (1060, y, 1262, y + 58), border="#6a994e" if on else VIOLET_L)
            diamond(img, 1080, y + 22, 8, col if on else "#62508a")
            text(img, (1098, y + 14), nm, 16, fill=TXT if on else TXT_DIM, anchor="lm")
            text(img, (1250, y + 14), f"{c}/{mx}", 16, fill=GOLD_XL if on else TXT_DIM, anchor="rm")
            text(img, (1072, y + 42), desc, 16, fill=GOLD_L if on else "#8a7d78", anchor="lm", shadow=False)
        panel(img, (1050, 440, 1272, 496))
        text(img, (1161, 468), "Glisse ici pour vendre", 16, fill=TXT_DIM, anchor="mm")
        button(img, (1050, 506, 1272, 586), "Prêt", size=24, primary=True)
    # --- Bas : étal --------------------------------------------------------------------------
    text(img, (12, 602), "ÉTAL", 16, fill=GOLD_XL, anchor="lm")
    button(img, (960, 590, 1118, 614), "Relancer (1)")
    button(img, (1126, 590, 1272, 614), "Agrandir (2)")
    stock = [("thierry", "Thierry", "Wombrat · Terre", "Avant", 1), ("dagslys", "Dagslys", "Humain · Céleste", "Arrière", 2),
             ("haraald", "Haraald", "Nain · Terre", "Avant", 1), ("haraald", "Haraald", "Nain · Terre", "Avant", 1),
             ("thierry", "Thierry", "Wombrat · Terre", "Avant", 1)]
    cw = 248
    for i, (n, nm, fam, rg, cost) in enumerate(stock):
        x = 8 + i * (cw + 6)
        panel(img, (x, 618, x + cw, 714), fill="#2a2150", border="#4d3a6b", hi="#8fb4e8")
        pt = portrait(n, "ally", 44)
        over(img, pt, (x + 12 + (44 - pt.width) // 2, 632))
        text(img, (x + 66, 636), nm, 16, fill=TXT, anchor="lm")
        text(img, (x + 66, 656), fam, 16, fill=TXT_DIM, anchor="lm", shadow=False)
        text(img, (x + cw - 12, 636), rg, 16, fill=GOLD_L, anchor="rm", shadow=False)
        button(img, (x + 12, 676, x + cw - 12, 704), f"Acheter ({cost})")
    img.convert("RGB").save(os.path.join(HERE, name))


# ============================================================================================
#                                        COMBAT
# ============================================================================================
def combat():
    img = bg_scene(0.72)
    SC = 2.5
    geo = Geo(cw=100, ch=32, pitch=42, f0=88, gap=14, colgap=4, stagger=8, rows=5, cx=256, inset=7, thick=5)
    # positions
    tx, ty = geo.feet("ally", 1, 3)       # Thierry : la ruée vers le guerrier ennemi de la rangée 3
    ex, ey = geo.feet("enemy", 1, 3)
    rush_x = 256 - 14                       # il a traversé la frontière
    hot = {("enemy", 1, 3): "#ffd36b"}
    combat_cfg = {
        "hot": hot,
        "override": {("ally", "thierry", 1, 3): (rush_x, ey)},
        "units": {
            ("ally", "haraald", 1, 1): {"bar": (0.85, 0.3)},
            ("ally", "thierry", 1, 3): {"bar": (0.7, 0.55), "ghost": [(rush_x - 18, 70), (rush_x - 36, 40), (rush_x - 54, 20)]},
            ("ally", "auron", 0, 2): {"bar": (1.0, 0.9)},
            ("ally", "dagslys", 0, 4): {"bar": (1.0, 0.4)},
            ("ally", "peikko", 0, 0): {"bar": (0.6, 0.2)},
            ("enemy", "guerrier", 1, 1): {"bar": (0.9, None)},
            ("enemy", "guerrier", 1, 3): {"bar": (0.35, None), "flash": True},
            ("enemy", "archer", 0, 2): {"bar": (0.8, None)},
        },
    }
    world = build_world((512, 288), geo, ALLIES, ENEMIES, labels=False, combat=combat_cfg)
    # --- FX dans la toile logique (même grille de pixels que le décor) -------------------------
    d = ImageDraw.Draw(world)
    # traînée de vitesse + poussière derrière Thierry
    for k in range(4):
        yy = ey - 40 + k * 9
        d.line([(rush_x - 66 - k * 4, yy), (rush_x - 30, yy)], fill=rgb("#cfe4ff", 150 - k * 20))
    for k, (dx, dy, r) in enumerate([(-30, 1, 6), (-44, -1, 5), (-58, 2, 4), (-72, 1, 3)]):
        lay = layer(world.size)
        ImageDraw.Draw(lay).ellipse([rush_x + dx - r, ey + dy - r, rush_x + dx + r, ey + dy + r], fill=rgb(IVORY, 150 - k * 28))
        world.alpha_composite(lay)
    # projectile d'Auron (rangée 2) vers l'archer ennemi
    ax, ay = geo.feet("ally", 0, 2)
    bx, by = geo.feet("enemy", 0, 2)
    py = ay - 28
    px = 256 + 12
    for k in range(9):          # traîne
        lay = layer(world.size)
        ImageDraw.Draw(lay).ellipse([px - 11 - k * 5 - 3 + k * 0.4, py - 3 + k * 0.3, px - 11 - k * 5 + 3, py + 3],
                                    fill=rgb("#8fe8ff", max(0, 190 - k * 22)))
        world.alpha_composite(lay)
    d = ImageDraw.Draw(world)
    d.polygon([(px - 12, py - 4), (px + 12, py), (px - 12, py + 4)], fill=rgb(INK))
    d.polygon([(px - 11, py - 3), (px + 10, py), (px - 11, py + 3)], fill=rgb("#8fe8ff"))
    d.polygon([(px - 9, py - 1), (px + 9, py), (px - 9, py + 1)], fill=rgb("#ffffff"))
    d.rectangle([px - 18, py - 1, px - 12, py + 1], fill=rgb("#cfe4ff"))
    for ox, oy in [(-26, -6), (-30, 5), (-36, -2)]:
        d.rectangle([px + ox, py + oy, px + ox + 1, py + oy + 1], fill=rgb("#8fe8ff"))
    # éclat au point de tir (main d'Auron)
    hx, hy = ax + 21, py
    for ox, oy in [(-4, 0), (4, 0), (0, -4), (0, 4)]:
        d.line([(hx, hy), (hx + ox, hy + oy)], fill=rgb("#ffffff"))
    d.rectangle([hx - 1, hy - 1, hx + 1, hy + 1], fill=rgb("#8fe8ff"))
    # impact sur le guerrier : étincelles
    for ox, oy in [(-10, -52), (6, -58), (12, -46), (-4, -40), (14, -34)]:
        d.rectangle([ex + ox, ey + oy, ex + ox + 1, ey + oy + 1], fill=rgb(GOLD_XL))
    d.line([(ex - 14, ey - 46), (ex - 4, ey - 40)], fill=rgb("#ffffff"))
    d.line([(ex - 14, ey - 40), (ex - 4, ey - 46)], fill=rgb("#ffffff"))
    img.alpha_composite(upscale(world, SC))
    # chiffres de dégâts (écran)
    text(img, (int((ex + 26) * SC), int((ey - 66) * SC)), "-8", 40, fill="#ffd36b", anchor="mm")
    # --- Interface minimale ---------------------------------------------------------------
    cards = [("auron", "ally", "Ultime\ndans 1"), ("thierry", "ally", "dans 2"), ("guerrier", "enemy", "dans 3"),
             ("archer", "enemy", "dans 4"), ("haraald", "ally", "dans 5"), ("guerrier", "enemy", "dans 6")]
    frise(img, 328, 8, cards, card_w=104, card_h=44, gap=6, active=1)
    panel(img, (8, 8, 244, 52))
    text(img, (126, 30), "Round 1 · Avant-poste 1", 16, fill=GOLD_XL, anchor="mm")
    panel(img, (1034, 8, 1272, 52))
    text(img, (1153, 30), "Voile 20  ·  8 lueurs", 16, fill=TXT, anchor="mm")
    # synergies actives, repliées en icônes à gauche
    for i, col in enumerate(("#6a994e", "#9ad1d4")):
        panel(img, (8, 64 + i * 44, 52, 104 + i * 44))
        diamond(img, 30, 84 + i * 44, 8, col)
    # bas : journal + vitesse + passer
    panel(img, (8, 682, 468, 714), alpha=210)
    text(img, (22, 698), "Tic 90 · Thierry inflige 8 PV", 16, fill=TXT, anchor="lm")
    text(img, (806, 698), "Vitesse", 16, fill=TXT_DIM, anchor="rm")
    button(img, (816, 682, 888, 714), "×1", primary=True)
    button(img, (896, 682, 968, 714), "×2")
    button(img, (976, 682, 1048, 714), "×4")
    button(img, (1064, 682, 1272, 714), "Passer")
    img.convert("RGB").save(os.path.join(HERE, "maquette-cote-combat.png"))


if __name__ == "__main__":
    preparation(5, "maquette-cote-preparation.png")
    combat()
    preparation(10, "maquette-cote-duo.png")
    print("ok")
