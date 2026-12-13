"""Bibliotheque de la maquette de la carte du manoir (option B de pistes-fun.md, idee 1).

Tout est compose sur la grille d'art du jeu : une couche 640x360 (1 pixel d'art = 2 pixels ecran,
comme l'interface de ui-refonte.md), agrandie x2 en plus proche voisin, puis l'interface (cadres,
textes en 16 / 24 / 32 px) est dessinee par-dessus a 1280x720 (voir carte_ui.py).
Le fond (parchemin) vient de route_media.py ; a defaut, bg_procedural() fournit un fond de secours.
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'ui-refonte'))
import build_mockups as bm  # noqa: E402
from build_mockups import (INK, WOOD, WOOD_D, WOOD_L, IRON, IRON_L, GOLD, GOLD_L, GOLD_D, NIGHT, NIGHT_L,  # noqa: E402,F401
                           CREAM, GOLDTXT, CYAN, DIM, ROSE, GREEN, BLUE, font, load, up)

AW, AH = 640, 360          # couche d'art
SW, SH = 1280, 720

# ---------------------------------------------------------------------------------------------
# Graphe de l'acte 1 (le Salon) : 7 etapes = 7 rounds, une colonne par round.
# ---------------------------------------------------------------------------------------------
COL_X = [50 + 90 * i for i in range(7)]       # centres des colonnes (art)
ROW_Y = [106, 190, 274]                        # trois rangees (art)
MID = 190
DOOR = 12                                       # decalage des portes (art)

NODES = {}


def _n(nid, col, y, kind, name, label=None, plan='nuee'):
    NODES[nid] = dict(id=nid, col=col, x=COL_X[col], y=y, kind=kind, name=name, label=label or name,
                      round=col + 1, plan=plan)


_n('n1', 0, MID, 'combat', "Hall d'entrée", 'Hall')
_n('n2a', 1, 148, 'armes', "Salle d'armes")
_n('n2b', 1, 232, 'combat', 'Cuisines')
_n('n3a', 2, ROW_Y[0], 'combat', 'Salle à manger', plan='revenants')
_n('n3b', 2, ROW_Y[1], 'combat', 'Antichambre')
_n('n3c', 2, ROW_Y[2], 'colporteur', 'Colporteur')
_n('n4a', 3, ROW_Y[0], 'combat', 'Office', plan='revenants')
_n('n4b', 3, ROW_Y[1], 'autel', 'Autel du duc')
_n('n4c', 3, ROW_Y[2], 'echecs', 'Salle des échecs', plan='revenants')
_n('n5a', 4, ROW_Y[0], 'fantome', 'Fantôme égaré', plan='revenants')
_n('n5b', 4, ROW_Y[1], 'combat', 'Galerie', plan='revenants')
_n('n5c', 4, ROW_Y[2], 'froide', 'Chambre froide')
_n('n6', 5, MID, 'elite', "Boudoir d'Ysold", 'Boudoir (élite)', plan='revenants')
_n('n7', 6, MID, 'boss', 'Salon du duc', 'Varimas')

EDGES = [('n1', 'n2a'), ('n1', 'n2b'),
         ('n2a', 'n3a'), ('n2a', 'n3b'), ('n2b', 'n3b'), ('n2b', 'n3c'),
         ('n3a', 'n4a'), ('n3a', 'n4b'), ('n3b', 'n4b'), ('n3b', 'n4c'), ('n3c', 'n4c'),
         ('n4a', 'n5a'), ('n4a', 'n5b'), ('n4b', 'n5b'), ('n4b', 'n5c'), ('n4c', 'n5c'),
         ('n5a', 'n6'), ('n5b', 'n6'), ('n5c', 'n6'),
         ('n6', 'n7')]

PLANS = {
    'nuee': dict(nom='La Nuée', desc='Petits, en mêlée.', tetes=['guerrier', 'slime', 'archer']),
    'revenants': dict(nom='Les Restants', desc='Spectres, mana volé.', tetes=['spectre', 'alchimiste', 'guerrier']),
}

# Textes provisoires (a relire avec le narrative-designer).
INFO = {
    'combat': dict(effet='Un combat sans détour : la porte la plus sûre.', contre='Aucune salle, aucune surprise.', tag='Sûre'),
    'elite': dict(effet='Ysold la succube, annoncée : son Charme vole une unité.', contre='Combat plus dur ; objet au choix en récompense.', tag='Élite'),
    'armes': dict(effet='Un râtelier de vieilles lames : un objet commun gratuit pour ce combat.', contre='Aucune contrepartie.', tag='Sûre'),
    'colporteur': dict(effet='Trois objets en vente, prix annoncés.', contre='Les lueurs dépensées ne rapportent plus d’intérêts.', tag='Sûre'),
    'autel': dict(effet='Offre une unité du banc, reçois une relique.', contre='Une unité de moins.', tag='Échange'),
    'echecs': dict(effet='Mise des lueurs sur ce combat : gagné, gain ×2.', contre='Perdu, la mise est perdue.', tag='Pari'),
    'froide': dict(effet='Quelqu’un dort ici : soigne +3 Voile.', contre='Prochain round sans revenu de base.', tag='Soin'),
    'fantome': dict(effet='Un spectre et sa dernière volonté : recrute un Restant, une fois.', contre='Il disparaît à la fin de l’acte.', tag='Recrue'),
    'boss': dict(effet='Varimas, duc des Haukke. Coup du roi : il échange la place de deux unités.', contre='Rendez-vous écrit : une seule porte.', tag='Gardien'),
}


# ---------------------------------------------------------------------------------------------
# Geometrie
# ---------------------------------------------------------------------------------------------
def room_size(n):
    return (80, 76) if n['kind'] == 'boss' else (56, 48)


def room_rect(n):
    w, h = room_size(n)
    return (n['x'] - w // 2, n['y'] - h // 2, n['x'] + w // 2, n['y'] + h // 2)


def edge_points(a, b):
    na, nb = NODES[a], NODES[b]
    ra, rb = room_rect(na), room_rect(nb)
    oo = 0 if na['y'] == nb['y'] else (DOOR if nb['y'] > na['y'] else -DOOR)
    io = 0 if na['y'] == nb['y'] else (-DOOR if na['y'] < nb['y'] else DOOR)
    ys, yt = na['y'] + oo, nb['y'] + io
    xs, xt = ra[2], rb[0]
    xj = (xs + xt) // 2
    pts = [(xs - 4, ys), (xj, ys), (xj, yt), (xt + 4, yt)]
    out = [pts[0]]
    for p in pts[1:]:
        if p != out[-1]:
            out.append(p)
    return out


def polyline_len(pts):
    return sum(abs(q[0] - p[0]) + abs(q[1] - p[1]) for p, q in zip(pts, pts[1:]))


def polyline_at(pts, s):
    for i, (p, q) in enumerate(zip(pts, pts[1:])):
        d = abs(q[0] - p[0]) + abs(q[1] - p[1])
        if s <= d or i == len(pts) - 2:
            f = 0 if d == 0 else min(1.0, s / d)
            return (p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f)
        s -= d
    return pts[-1]


def truncate(pts, s):
    out = [pts[0]]
    for p, q in zip(pts, pts[1:]):
        d = abs(q[0] - p[0]) + abs(q[1] - p[1])
        if s >= d:
            out.append(q)
            s -= d
        else:
            f = s / d if d else 0
            out.append((round(p[0] + (q[0] - p[0]) * f), round(p[1] + (q[1] - p[1]) * f)))
            break
    return out


def successors(a):
    return [b for x, b in EDGES if x == a]


def descendants(ids):
    seen, stack = set(), list(ids)
    while stack:
        a = stack.pop()
        for b in successors(a):
            if b not in seen:
                seen.add(b)
                stack.append(b)
    return seen


SAFE_KINDS = ('combat', 'armes', 'colporteur')


def safe_path():
    """Un chemin de salles sures (combat simple, armes, colporteur) du depart jusqu'a l'elite (rendez-vous ecrit)."""
    def walk(a, path):
        if NODES[a]['kind'] == 'elite':
            return path
        for b in successors(a):
            if NODES[b]['kind'] in SAFE_KINDS + ('elite',):
                r = walk(b, path + [b])
                if r:
                    return r
        return None
    return walk('n1', ['n1'])


def check_graph():
    """Controles de la generation : entrees/sorties, colonnes, salle sure par colonne, pas de croisement."""
    ins = {n: 0 for n in NODES}
    for a, b in EDGES:
        ins[b] += 1
        assert NODES[b]['col'] == NODES[a]['col'] + 1
    for n in NODES:
        assert n == 'n1' or ins[n] >= 1, n
        assert n == 'n7' or successors(n), n
    cols = {}
    for n in NODES.values():
        cols.setdefault(n['col'], []).append(n)
    for c, ns in cols.items():
        if len(ns) >= 2:
            assert any(n['kind'] in SAFE_KINDS for n in ns), c
    for (a, b), (c, d) in [(e1, e2) for i, e1 in enumerate(EDGES) for e2 in EDGES[i + 1:]]:
        if NODES[a]['col'] == NODES[c]['col']:
            assert (NODES[a]['y'] - NODES[c]['y']) * (NODES[b]['y'] - NODES[d]['y']) >= 0, ((a, b), (c, d))
    assert safe_path(), 'pas de chemin sur'
    return [len(v) for _, v in sorted(cols.items())], safe_path()


def node_states(current, visited):
    """visited / current / open (accessible) / future / closed (plus atteignable)."""
    opens = set(successors(current))
    fut = descendants(opens) - opens
    st = {}
    for nid in NODES:
        if nid == current:
            st[nid] = 'current'
        elif nid in visited:
            st[nid] = 'visited'
        elif nid in opens:
            st[nid] = 'open'
        elif nid in fut:
            st[nid] = 'future'
        else:
            st[nid] = 'closed'
    return st


# ---------------------------------------------------------------------------------------------
# Fond de secours (a defaut de l'image generee) : parchemin sombre, aplats, fantome de plan
# ---------------------------------------------------------------------------------------------
def bg_procedural(seed=3):
    from scipy.ndimage import gaussian_filter
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:AH, 0:AW].astype(float)
    cx, cy = AW * 0.52, AH * 0.50
    r = np.sqrt(((xx - cx) / (AW * 0.62)) ** 2 + ((yy - cy) / (AH * 0.66)) ** 2)
    light = np.clip(1.08 - r ** 1.5, 0, 1)
    blots = gaussian_filter(rng.normal(size=(AH, AW)), 22)
    blots = blots / blots.std()
    small = gaussian_filter(rng.normal(size=(AH, AW)), 4)
    small = small / small.std()
    v = 0.30 + 0.34 * light + 0.045 * blots + 0.012 * small
    plan = np.zeros((AH, AW))
    walls = [(14, 20, 626, 28), (14, 332, 626, 340), (14, 20, 22, 340), (618, 20, 626, 340),
             (14, 120, 400, 126), (14, 240, 400, 246), (400, 20, 406, 340), (206, 20, 212, 120),
             (206, 246, 212, 340), (470, 20, 476, 130), (470, 230, 476, 340), (110, 126, 116, 240)]
    for x0, y0, x1, y1 in walls:
        plan[y0:y1, x0:x1] -= 1
    rooms = [(24, 30, 204, 118), (214, 30, 398, 118), (24, 248, 204, 330), (214, 248, 398, 330),
             (478, 30, 616, 128), (478, 232, 616, 330), (24, 128, 108, 238), (118, 128, 398, 238)]
    for x0, y0, x1, y1 in rooms:
        plan[y0:y1, x0:x1] += 0.55
    yc, xc = np.mgrid[0:AH, 0:AW]
    plan[((xc - 556) ** 2 + (yc - 180) ** 2) < 34 ** 2] -= 0.7
    plan[((xc - 556) ** 2 + (yc - 180) ** 2) < 26 ** 2] += 0.9
    v = v + 0.026 * plan * (0.55 + 0.45 * light)
    edge = np.minimum(np.minimum(xx, AW - 1 - xx), np.minimum(yy, AH - 1 - yy))
    burn = np.clip(1 - edge / 22.0, 0, 1) ** 1.6 + 0.4 * np.clip(1 - edge / 44.0, 0, 1) * (blots > 0.4)
    v = np.clip(v - 0.20 * burn, 0, 1)
    stops = [(0.00, (0x1b, 0x10, 0x28)), (0.22, (0x2a, 0x1a, 0x3d)), (0.34, (0x3b, 0x2a, 0x40)),
             (0.44, (0x52, 0x3a, 0x48)), (0.54, (0x6c, 0x4e, 0x54)), (0.64, (0x86, 0x66, 0x5c)),
             (0.76, (0xa4, 0x84, 0x68)), (1.00, (0xc4, 0xa4, 0x7a))]
    out = np.zeros((AH, AW, 3))
    for c in range(3):
        out[..., c] = np.interp(v, [s[0] for s in stops], [s[1][c] for s in stops])
    im = Image.fromarray(out.astype('uint8'), 'RGB')
    return im.quantize(colors=16, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')


# ---------------------------------------------------------------------------------------------
# Icones de salle (24 x 24 pixels d'art, dessinees en primitives, contour d'encre automatique)
# ---------------------------------------------------------------------------------------------
BONE, BONE_S = (255, 243, 220), (201, 184, 214)
RED, RED_L = (214, 64, 96), (255, 122, 140)
STEEL, STEEL_D, STEEL_L = (172, 188, 224), (110, 120, 170), (232, 240, 255)
BROWN, BROWN_D, BROWN_L = (176, 118, 76), (118, 76, 56), (214, 160, 108)
PURPLE_L = (214, 182, 255)
ICE, ICE_D = (190, 246, 255), (86, 168, 220)
GHOST, GHOST_D = (226, 242, 255), (150, 184, 232)
FLAME, FLAME_L = (255, 154, 60), (255, 230, 120)
GOLDC = (255, 200, 90)


def _canvas():
    im = Image.new('RGBA', (24, 24), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def outline(im, color=INK, thick=1):
    a = np.array(im.split()[3]) > 0
    big = np.pad(a, thick)
    grown = big.copy()
    for dx in range(-thick, thick + 1):
        for dy in range(-thick, thick + 1):
            grown |= np.roll(np.roll(big, dx, 1), dy, 0)
    out = Image.new('RGBA', (im.width + 2 * thick, im.height + 2 * thick), (0, 0, 0, 0))
    ring = Image.fromarray((grown * 255).astype('uint8'))
    out.paste(Image.new('RGBA', out.size, tuple(color) + (255,)), (0, 0), ring)
    out.alpha_composite(im, (thick, thick))
    return out


def icon_skull(crown=False):
    im, d = _canvas()
    oy = 3 if crown else 0
    d.ellipse([4, 2 + oy, 19, 15 + oy], fill=BONE)
    d.rectangle([8, 13 + oy, 15, 19 + oy], fill=BONE)
    d.rectangle([14, 8 + oy, 19, 14 + oy], fill=BONE_S)
    d.rectangle([15, 13 + oy, 15, 19 + oy], fill=BONE_S)
    d.rectangle([7, 8 + oy, 10, 12 + oy], fill=INK)
    d.rectangle([13, 8 + oy, 16, 12 + oy], fill=INK)
    d.rectangle([8, 10 + oy, 9, 11 + oy], fill=RED_L if crown else RED)
    d.rectangle([14, 10 + oy, 15, 11 + oy], fill=RED_L if crown else RED)
    d.polygon([(11, 13 + oy), (13, 13 + oy), (12, 15 + oy)], fill=INK)
    for x in (9, 11, 13):
        d.line([(x, 17 + oy), (x, 19 + oy)], fill=INK)
    if crown:
        d.rectangle([5, 4, 18, 7], fill=GOLDC)
        for x in (5, 9, 13, 17):
            d.rectangle([x, 1, x + 1, 4], fill=GOLDC)
        d.rectangle([5, 7, 18, 7], fill=GOLD_D)
        d.rectangle([11, 5, 12, 6], fill=RED)
        d.point([(7, 5)], fill=GOLD_L)
    return im


def icon_armes():
    im, d = _canvas()
    d.line([(4, 3), (19, 18)], fill=STEEL, width=3)
    d.line([(19, 3), (4, 18)], fill=STEEL, width=3)
    d.line([(4, 2), (19, 17)], fill=STEEL_L, width=1)
    d.line([(19, 2), (4, 17)], fill=STEEL_L, width=1)
    d.line([(3, 15), (8, 20)], fill=GOLDC, width=2)
    d.line([(20, 15), (15, 20)], fill=GOLDC, width=2)
    d.rectangle([2, 19, 5, 22], fill=BROWN_D)
    d.rectangle([18, 19, 21, 22], fill=BROWN_D)
    d.rectangle([1, 22, 2, 23], fill=GOLDC)
    d.rectangle([21, 22, 22, 23], fill=GOLDC)
    d.rectangle([11, 10, 12, 11], fill=GOLD_L)
    return im


def icon_colporteur():
    im, d = _canvas()
    d.ellipse([3, 9, 20, 22], fill=BROWN)
    d.ellipse([12, 11, 20, 21], fill=BROWN_D)
    d.polygon([(8, 10), (15, 10), (14, 5), (9, 5)], fill=BROWN)
    d.rectangle([8, 9, 15, 10], fill=GOLDC)
    d.polygon([(7, 3), (9, 6), (14, 6), (16, 3), (12, 5)], fill=BROWN_L)
    d.ellipse([8, 12, 17, 21], fill=GOLDC)
    d.ellipse([9, 13, 16, 20], outline=GOLD_D)
    d.line([(12, 14), (12, 19)], fill=GOLD_D)
    d.rectangle([10, 14, 11, 15], fill=GOLD_L)
    d.ellipse([17, 1, 22, 6], fill=GOLDC)
    d.point([(18, 2), (19, 2)], fill=GOLD_L)
    return im


def icon_autel():
    im, d = _canvas()
    d.rectangle([3, 15, 20, 20], fill=STEEL_D)
    d.rectangle([3, 15, 20, 16], fill=STEEL)
    d.rectangle([5, 20, 18, 22], fill=(84, 90, 140))
    d.rectangle([13, 17, 20, 20], fill=(92, 100, 150))
    d.rectangle([4, 10, 6, 14], fill=BONE)
    d.rectangle([17, 10, 19, 14], fill=BONE)
    d.polygon([(5, 5), (7, 9), (3, 9)], fill=FLAME)
    d.polygon([(18, 5), (20, 9), (16, 9)], fill=FLAME)
    d.point([(5, 8), (18, 8)], fill=FLAME_L)
    d.polygon([(8, 8), (16, 8), (14, 14), (10, 14)], fill=GOLDC)
    d.rectangle([11, 14, 12, 16], fill=GOLD_D)
    d.rectangle([9, 15, 14, 16], fill=GOLDC)
    d.rectangle([9, 8, 15, 9], fill=PURPLE_L)
    d.point([(9, 10), (10, 10)], fill=GOLD_L)
    return im


def icon_echecs():
    im, d = _canvas()
    d.ellipse([8, 2, 15, 9], fill=BONE)
    d.rectangle([10, 1, 13, 2], fill=BONE)
    d.rectangle([7, 9, 16, 10], fill=BONE)
    d.polygon([(9, 10), (14, 10), (17, 19), (6, 19)], fill=BONE)
    d.polygon([(13, 10), (14, 10), (17, 19), (13, 19)], fill=BONE_S)
    d.rectangle([5, 19, 18, 21], fill=BONE)
    d.rectangle([4, 21, 19, 22], fill=BONE_S)
    d.rectangle([14, 3, 15, 8], fill=BONE_S)
    d.rectangle([9, 4, 10, 5], fill=STEEL_L)
    d.point([(9, 14), (9, 15)], fill=STEEL_L)
    return im


def icon_froide():
    im, d = _canvas()
    c = 12
    d.line([(c, 1), (c, 22)], fill=ICE, width=2)
    d.line([(2, 6), (21, 17)], fill=ICE, width=2)
    d.line([(2, 17), (21, 6)], fill=ICE, width=2)
    d.line([(c - 3, 3), (c, 6), (c + 3, 3)], fill=ICE_D)
    d.line([(c - 3, 20), (c, 17), (c + 3, 20)], fill=ICE_D)
    d.ellipse([9, 9, 14, 14], fill=(255, 255, 255))
    d.ellipse([10, 10, 13, 13], fill=ICE_D)
    d.point([(11, 11)], fill=(255, 255, 255))
    for x, y in ((2, 6), (21, 17), (2, 17), (21, 6), (11, 1), (11, 22)):
        d.rectangle([x - 1, y - 1, x + 1, y + 1], fill=(255, 255, 255))
    return im


def icon_fantome():
    im, d = _canvas()
    d.ellipse([4, 1, 19, 14], fill=GHOST)
    d.rectangle([4, 8, 19, 20], fill=GHOST)
    for x0 in (4, 9, 14):
        d.polygon([(x0, 20), (x0 + 5, 20), (x0 + 2, 23)], fill=GHOST)
    d.rectangle([15, 6, 19, 20], fill=GHOST_D)
    d.rectangle([7, 7, 9, 11], fill=INK)
    d.rectangle([13, 7, 15, 11], fill=INK)
    d.point([(8, 8), (14, 8)], fill=(255, 255, 255))
    d.ellipse([10, 13, 13, 16], fill=INK)
    d.line([(1, 12), (4, 14)], fill=GHOST_D, width=2)
    d.line([(19, 14), (22, 12)], fill=GHOST_D, width=2)
    d.point([(6, 3), (7, 3)], fill=(255, 255, 255))
    return im


ICON_MAKERS = {'combat': lambda: icon_skull(False), 'elite': lambda: icon_skull(True), 'armes': icon_armes,
               'colporteur': icon_colporteur, 'autel': icon_autel, 'echecs': icon_echecs, 'froide': icon_froide,
               'fantome': icon_fantome}
_icons = {}


def room_icon(kind):
    """Icone avec contour d'encre (26 x 26). Le boss utilise le vrai sprite de Varimas."""
    if kind not in _icons:
        if kind == 'boss':
            sp = load(os.path.join(bm.UNITS, 'varimas_0.png'))
            bx = sp.getbbox()
            cx = (bx[0] + bx[2]) // 2
            _icons[kind] = outline(sp.crop((cx - 31, bx[1], cx + 31, bx[1] + 58)), INK, 1)
        else:
            _icons[kind] = outline(ICON_MAKERS[kind](), INK, 1)
    return _icons[kind]


def scale_icon(im, f):
    if abs(f - 1) < 0.01:
        return im
    return im.resize((max(2, int(round(im.width * f))), max(2, int(round(im.height * f)))), Image.NEAREST)


# ---------------------------------------------------------------------------------------------
# Salles et couloirs
# ---------------------------------------------------------------------------------------------
FLOORS = {
    'combat': ((0x6b, 0x2c, 0x4a), (0x5c, 0x24, 0x40)),
    'elite': ((0x8c, 0x3a, 0x5c), (0x70, 0x2a, 0x48)),
    'armes': ((0x4a, 0x5a, 0x86), (0x40, 0x4e, 0x78)),
    'colporteur': ((0x7d, 0x54, 0x40), (0x6b, 0x46, 0x36)),
    'autel': ((0x62, 0x50, 0x8a), (0x55, 0x44, 0x7a)),
    'echecs': ((0x3a, 0x2a, 0x52), (0x2a, 0x1a, 0x3d)),
    'froide': ((0x2f, 0x4a, 0x8a), (0x26, 0x3e, 0x7a)),
    'fantome': ((0x2f, 0x5a, 0x6e), (0x28, 0x4e, 0x62)),
    'boss': ((0x4a, 0x1f, 0x3a), (0x35, 0x14, 0x2c)),
}
STONE = (0x5b, 0x5a, 0x78)
STONE_L = (0x8a, 0x86, 0xa8)
STONE_D = (0x3b, 0x3a, 0x52)
BGM = (0x2e, 0x20, 0x34)          # couleur vers laquelle on estompe


def _floor_pattern(w, h, c1, c2, checker=False):
    yy, xx = np.mgrid[0:h, 0:w]
    m = ((xx // 4 + yy // 4) % 2) == 0 if checker else (((xx + (yy // 3 % 2) * 4) // 8) % 2 == 0)
    a = np.zeros((h, w, 3), 'uint8')
    a[m] = c1
    a[~m] = c2
    return Image.fromarray(a, 'RGB')


def room_image(n, wall=STONE, wall_hi=STONE_L, rim=None):
    """Salle vue de dessus : mur de pierre (5 px), sol a motif, piliers aux coins."""
    w, h = room_size(n)
    im = Image.new('RGBA', (w + 2, h + 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w + 1, h + 1], fill=INK)
    d.rectangle([1, 1, w, h], fill=wall)
    d.line([(1, 1), (w, 1)], fill=wall_hi)
    d.line([(1, 1), (1, h)], fill=wall_hi)
    d.line([(1, h), (w, h)], fill=STONE_D)
    d.line([(w, 1), (w, h)], fill=STONE_D)
    if rim:
        d.rectangle([1, 1, w, h], outline=rim)
    t = 5
    fl = FLOORS[n['kind']]
    pat = _floor_pattern(w - 2 * t, h - 2 * t, fl[0], fl[1], checker=n['kind'] in ('echecs', 'boss'))
    im.paste(pat, (1 + t, 1 + t))
    d.rectangle([t, t, w - t + 1, h - t + 1], outline=INK)
    d.line([(1 + t, 1 + t), (w - t, 1 + t)], fill=tuple(int(c * 0.6) for c in fl[1]))
    d.line([(1 + t, 2 + t), (w - t, 2 + t)], fill=tuple(int(c * 0.8) for c in fl[1]))
    for cx, cy in ((1, 1), (w - 3, 1), (1, h - 3), (w - 3, h - 3)):
        d.rectangle([cx, cy, cx + 3, cy + 3], fill=wall_hi, outline=INK)
    if n['kind'] == 'boss':
        d.rectangle([1 + t, h // 2 - 3, w - t, h // 2 + 5], fill=(0x8c, 0x3a, 0x5c))
        d.line([(1 + t, h // 2 - 3), (w - t, h // 2 - 3)], fill=GOLD)
        d.line([(1 + t, h // 2 + 5), (w - t, h // 2 + 5)], fill=GOLD)
    return im


def mixc(c, f, mix=BGM):
    return tuple(int(c[i] * f + mix[i] * (1 - f)) for i in range(3))


def tint(im, f, mix=BGM):
    """Estompe une image RGBA vers une couleur (f=1 : intacte, f=0 : couleur de fond)."""
    if f >= 0.999:
        return im
    a = im.split()[3]
    out = Image.blend(Image.new('RGB', im.size, mix), im.convert('RGB'), f).convert('RGBA')
    out.putalpha(a)
    return out


def lane_mask(pts, half):
    m = Image.new('L', (AW, AH), 0)
    d = ImageDraw.Draw(m)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        d.rectangle([min(x0, x1) - half, min(y0, y1) - half, max(x0, x1) + half, max(y0, y1) + half], fill=255)
    return m


_pat_cache = {}


def lane_pattern(c1, c2):
    key = (tuple(c1), tuple(c2))
    if key not in _pat_cache:
        yy, xx = np.mgrid[0:AH, 0:AW]
        m = ((xx // 5 + yy // 5) % 2) == 0
        a = np.zeros((AH, AW, 3), 'uint8')
        a[m] = c1
        a[~m] = c2
        _pat_cache[key] = Image.fromarray(a, 'RGB').convert('RGBA')
    return _pat_cache[key]


def pixel_cursor():
    rows = ["X.........", "XX........", "XWX.......", "XWWX......", "XWWWX.....", "XWWWWX....", "XWWWWWX...",
            "XWWWWWWX..", "XWWWXXXXX.", "XWXWX.....", "XX.XWX....", "X..XWX....", "....XWX...", "....XWX...", ".....XX..."]
    im = Image.new('RGBA', (10, len(rows)), (0, 0, 0, 0))
    px = im.load()
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c == 'X':
                px[x, y] = INK + (255,)
            elif c == 'W':
                px[x, y] = CREAM + (255,)
    return im


def compass(size=44):
    im = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = size // 2
    d.ellipse([3, 3, size - 4, size - 4], outline=GOLD_D)
    d.ellipse([6, 6, size - 7, size - 7], outline=(0x6a, 0x4c, 0x34))
    for pts, col in (([(c, 1), (c + 4, c), (c, c), (c - 4, c)], GOLD), ([(c, size - 2), (c + 4, c), (c, c), (c - 4, c)], GOLD_D),
                     ([(1, c), (c, c - 4), (c, c), (c, c + 4)], GOLD_D), ([(size - 2, c), (c, c - 4), (c, c), (c, c + 4)], GOLD)):
        d.polygon(pts, fill=col)
    d.ellipse([c - 2, c - 2, c + 2, c + 2], fill=CREAM)
    return outline(im, INK, 1)


# ---------------------------------------------------------------------------------------------
# Portraits : recadrages releves a la main sur les sprites (x, y du coin haut gauche, en pixels d'art)
# ---------------------------------------------------------------------------------------------
HEAD_BOX = {'thierry': (11, 4), 'dagslys': (19, 4), 'auron': (28, 4), 'guerrier': (20, 7), 'archer': (33, 3),
            'slime': (12, 10), 'spectre': (15, 2), 'alchimiste': (19, 4), 'haraald': (17, 4)}


def head_crop(name, size, margin=0):
    im = load(os.path.join(bm.UNITS, name + '_0.png'))
    x0, y0 = HEAD_BOX[name]
    return im.crop((x0 + margin, y0 + margin, x0 + margin + size, y0 + margin + size))


def portrait_tile(name, crop=20, margin=0):
    """Portrait encadre : fond nuit, filet d'or, contour d'encre."""
    s = crop + 4
    tile = Image.new('RGBA', (s, s), INK + (255,))
    d = ImageDraw.Draw(tile)
    d.rectangle([1, 1, s - 2, s - 2], fill=GOLD)
    d.rectangle([2, 2, s - 3, s - 3], fill=(0x26, 0x14, 0x30, 255))
    tile.alpha_composite(head_crop(name, crop, margin), (2, 2))
    d.rectangle([1, 1, s - 2, s - 2], outline=GOLD)
    d.rectangle([2, 2, s - 3, s - 3], outline=(0x9a, 0x6a, 0x30))
    return tile


# ---------------------------------------------------------------------------------------------
# Le pion du groupe : trois portraits de heros sur un socle
# ---------------------------------------------------------------------------------------------
_pawn = None


def pawn_image():
    global _pawn
    if _pawn is None:
        W, H = 48, 44
        im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        d.ellipse([0, 30, 47, 43], fill=INK)
        d.ellipse([1, 31, 46, 41], fill=GOLD_D)
        d.ellipse([2, 30, 45, 38], fill=GOLD)
        d.ellipse([6, 32, 41, 36], fill=(0x3a, 0x23, 0x40))
        d.arc([2, 30, 45, 38], 200, 330, fill=GOLD_L)
        for nm, hx, hy in (('thierry', 0, 14), ('auron', 24, 14), ('dagslys', 12, 5)):
            im.alpha_composite(portrait_tile(nm, 16, 2), (hx, hy))
        _pawn = im
    return _pawn


def smooth(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)


# ---------------------------------------------------------------------------------------------
# Rendu de la couche d'art
# ---------------------------------------------------------------------------------------------
DIMF = {'future': 0.62, 'closed': 0.34}
ORDER_E = ['closed', 'future', 'open', 'walked']


def edge_states(st, states, opens):
    out = {}
    for a, b in EDGES:
        if (a, b) in st['walked']:
            out[(a, b)] = 'walked'
        elif a == st['current'] and b in opens:
            out[(a, b)] = 'open'
        elif states[a] in ('open', 'future', 'visited', 'current') and states[b] in ('open', 'future'):
            out[(a, b)] = 'future'
        else:
            out[(a, b)] = 'closed'
    return out


def render_art(bg, st):
    """st : current, visited, walked + t, moving, trail=(edge, longueur), pawn=(x, y), hop,
    arriving, flash, pop_node, pop_scale, hover (id)."""
    t = st.get('t', 0.0)
    pulse = 0.5 + 0.5 * math.sin(t * 5.2)
    base = bg.convert('RGBA')
    states = node_states(st['current'], st['visited'])
    opens = set() if st.get('moving') else set(successors(st['current']))
    arriving = st.get('arriving')
    es = edge_states(st, states, opens)
    # 1. murs des couloirs
    for key, e in sorted(es.items(), key=lambda kv: ORDER_E.index(kv[1])):
        pts = edge_points(*key)
        wc = {'walked': GOLD_D, 'open': (0xa0, 0x80, 0x58), 'future': mixc(STONE, DIMF['future']),
              'closed': mixc(STONE, DIMF['closed'])}[e]
        base.paste(Image.new('RGBA', (AW, AH), INK + (255,)), (0, 0), lane_mask(pts, 5))
        base.paste(Image.new('RGBA', (AW, AH), wc + (255,)), (0, 0), lane_mask(pts, 4))
    # 2. salles
    order = ['closed', 'future', 'visited', 'open', 'current']
    for nid in sorted(NODES, key=lambda i: order.index(states[i])):
        n, s = NODES[nid], states[nid]
        rim, wall, wall_hi = None, STONE, STONE_L
        if s in ('visited', 'current'):
            wall, wall_hi = (0x9a, 0x6a, 0x30), GOLD
            rim = GOLD_L if s == 'current' else None
        elif s == 'open':
            g = 0.35 + 0.65 * pulse
            wall = tuple(int(STONE[i] * (1 - g) + (0xc4, 0x8a, 0x38)[i] * g) for i in range(3))
            wall_hi = tuple(int(STONE_L[i] * (1 - g) + GOLD_L[i] * g) for i in range(3))
            rim = tuple(int(c * (0.7 + 0.3 * pulse)) for c in GOLD)
        im = room_image(n, wall, wall_hi, rim)
        if s in DIMF:
            im = tint(im, DIMF[s])
        x0, y0, _, _ = room_rect(n)
        base.alpha_composite(im, (x0 - 1, y0 - 1))
    # 3. sols des couloirs (les portes percent les murs)
    for key, e in sorted(es.items(), key=lambda kv: ORDER_E.index(kv[1])):
        pts = edge_points(*key)
        if e == 'walked':
            c1, c2 = GOLD, (0xff, 0xda, 0x83)
        elif e == 'open':
            g = 0.5 + 0.5 * pulse
            c1 = tuple(int((0x8a, 0x6a, 0x3a)[i] * (1 - g) + GOLD[i] * g) for i in range(3))
            c2 = tuple(min(255, int((0x7a, 0x5a, 0x34)[i] * (1 - g) + GOLD_D[i] * g + 24)) for i in range(3))
        else:
            c1, c2 = mixc((0x4d, 0x3a, 0x6b), DIMF[e]), mixc((0x44, 0x32, 0x5e), DIMF[e])
        base.paste(lane_pattern(c1, c2), (0, 0), lane_mask(pts, 3))
    if st.get('trail'):
        key, s = st['trail']
        base.paste(lane_pattern(GOLD, (0xff, 0xda, 0x83)), (0, 0), lane_mask(truncate(edge_points(*key), s), 3))
    # 4. icones
    for nid, n in NODES.items():
        s = states[nid]
        ic = scale_icon(room_icon(n['kind']), st.get('pop_scale', 1.0) if nid == st.get('pop_node') else 1.0)
        if s in DIMF:
            ic = tint(ic, DIMF[s] + 0.2)
        elif s == 'visited':
            ic = tint(ic, 0.7, (0x9a, 0x6a, 0x30))
        elif s == 'current' and not st.get('moving') and nid != arriving:
            ic = tint(ic, 0.5, (0x30, 0x20, 0x30))
        cx, cy = n['x'], n['y'] + (2 if n['kind'] == 'boss' else 0)
        base.alpha_composite(ic, (int(cx - ic.width // 2), int(cy - ic.height // 2)))
        if s == 'visited':
            ck = Image.new('RGBA', (9, 9), (0, 0, 0, 0))
            dd = ImageDraw.Draw(ck)
            dd.ellipse([0, 0, 8, 8], fill=INK)
            dd.ellipse([1, 1, 7, 7], fill=GOLD)
            dd.line([(2, 4), (3, 5), (6, 2)], fill=INK)
            x0, y0, x1, y1 = room_rect(n)
            base.alpha_composite(ck, (x1 - 7, y0 - 3))
    # 5. halos des salles accessibles : anneaux en escalier + etincelles
    for nid in opens:
        n = NODES[nid]
        x0, y0, x1, y1 = room_rect(n)
        lay = Image.new('RGBA', (AW, AH), (0, 0, 0, 0))
        dd = ImageDraw.Draw(lay)
        for k, al in ((6, 40), (4, 70), (2, 110)):
            a = int(al * (0.55 + 0.45 * pulse))
            dd.rectangle([x0 - k - 1, y0 - k - 1, x1 + k, y1 + k], outline=GOLD_L + (a,), width=2)
        base.alpha_composite(lay)
        seed = sum(map(ord, nid))
        for i in range(4):
            ph = (t * 1.3 + i * 0.27 + (seed % 7) * 0.13) % 1.0
            ang = i * 1.7 + seed % 5
            px = int(n['x'] + math.cos(ang) * (34 + 4 * i))
            py = int(n['y'] + math.sin(ang) * (26 + 3 * i) - ph * 8)
            sp = Image.new('RGBA', (3, 3), (0, 0, 0, 0))
            ImageDraw.Draw(sp).point([(1, 0), (0, 1), (1, 1), (2, 1), (1, 2)], fill=GOLD_L + (int(255 * (1 - ph)),))
            base.alpha_composite(sp, (px, py))
    # 6. pion
    if st.get('pawn') is not None:
        px, py = st['pawn']
        pw = pawn_image()
        hop = st.get('hop', 0)
        if hop:
            sh = Image.new('RGBA', (30, 5), (0, 0, 0, 0))
            ImageDraw.Draw(sh).ellipse([0, 0, 29, 4], fill=(0, 0, 0, 90))
            base.alpha_composite(sh, (int(px - 15), int(py + 1)))
        base.alpha_composite(pw, (int(px - pw.width // 2), int(py - pw.height + 8 - hop)))
    # 7. flash d'ouverture : anneaux qui grandissent, voile clair, etincelles
    fl = st.get('flash', 0.0)
    if arriving and fl > 0:
        n = NODES[arriving]
        x0, y0, x1, y1 = room_rect(n)
        lay = Image.new('RGBA', (AW, AH), (0, 0, 0, 0))
        dd = ImageDraw.Draw(lay)
        k = int((1 - fl) * 26)
        dd.rectangle([x0 - k - 1, y0 - k - 1, x1 + k, y1 + k], outline=(255, 244, 200, int(230 * fl)), width=3)
        dd.rectangle([x0 - k // 2, y0 - k // 2, x1 + k // 2 - 1, y1 + k // 2 - 1], outline=(255, 214, 110, int(200 * fl)), width=2)
        dd.rectangle([x0, y0, x1 - 1, y1 - 1], fill=(255, 244, 210, int(150 * fl * fl)))
        base.alpha_composite(lay)
        rng = np.random.default_rng(7)
        for i in range(14):
            ang, spd = rng.uniform(0, 2 * math.pi), rng.uniform(0.6, 1.0)
            dist = (1 - fl) * 40 * spd + 6
            sp = Image.new('RGBA', (3, 3), (0, 0, 0, 0))
            ImageDraw.Draw(sp).point([(1, 0), (0, 1), (1, 1), (2, 1), (1, 2)], fill=(255, 240, 180, int(255 * min(1, fl * 1.6))))
            base.alpha_composite(sp, (int(n['x'] + math.cos(ang) * dist * 1.3), int(n['y'] + math.sin(ang) * dist)))
    base.alpha_composite(compass(), (22, 300))
    return base
