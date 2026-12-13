"""Maquettes de la refonte d'interface (docs/design/ui-refonte.md).

Compose des PNG 1280x720 a partir de VRAIES captures (dossier avant/) : decor et sprites du jeu
conserves, panneaux d'interface redessines par-dessus aux couleurs du kit (bois, fer, or).
Aucun code du jeu n'est touche. Lancer depuis n'importe ou :
    py -3 build_mockups.py          (Pillow, numpy)
Sorties : base-*.png (decors propres), refonte-preparation.png, refonte-preparation-tiroirs.png,
refonte-combat.png, refonte-mobile-preparation.png.
Tout est dessine sur la grille d'art (multiples de 2 px). Textes : 16 / 24 / 32 seulement.
"""
import os
from PIL import Image, ImageDraw, ImageFont
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
AVANT = os.path.join(HERE, 'avant')
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..', '..'))
ART = os.path.join(ROOT, 'Assets', '_Project', 'Art')
UNITS = os.path.join(ART, 'Sprites', 'Prototype', 'Resources', 'PrototypeUnits')
ICONS = os.path.join(ART, 'UI', 'Resources', 'Manor')
ITEMS = os.path.join(ART, 'Items', 'Resources', 'Items')
EXTRA = os.path.join(ART, 'Items', 'Extra')
FONT = os.path.join(ROOT, 'Assets', '_Project', 'UI', 'Fonts', 'PixelifySans.ttf')

# --- palette du kit (docs/briefs/art/kit-interface.md) --------------------------------------
INK = (0x1b, 0x10, 0x28)
WOOD_D, WOOD, WOOD_L = (0x2a, 0x1a, 0x33), (0x3a, 0x23, 0x40), (0x5a, 0x3a, 0x4a)
IRON, IRON_L = (0x3b, 0x3a, 0x52), (0x5b, 0x5a, 0x78)
GOLD, GOLD_L, GOLD_D = (0xef, 0xb6, 0x61), (0xff, 0xe9, 0xa8), (0x9a, 0x6a, 0x30)
NIGHT, NIGHT_L = (0x1b, 0x20, 0x45), (0x26, 0x2c, 0x5a)
CREAM, GOLDTXT, CYAN = (0xff, 0xf3, 0xdc), (0xff, 0xda, 0x83), (0x9d, 0xef, 0xf2)
DIM = (0xc9, 0xb8, 0xd6)
ROSE = (0xe9, 0x6f, 0x86)
GREEN, BLUE = (0x85, 0xec, 0x8a), (0x62, 0xbd, 0xfa)
RARITY = {'commune': (0xb8, 0xb8, 0xb8), 'peu': (0x53, 0xe4, 0xbf), 'rare': (0x4e, 0xa8, 0xde)}

_fonts = {}


def font(size):
    if size not in _fonts:
        _fonts[size] = ImageFont.truetype(FONT, size)
    return _fonts[size]


def load(path):
    return Image.open(path).convert('RGBA')


def up(im, k):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


# --- decors propres -----------------------------------------------------------------------------
def _ring_mask(arr, box, teal):
    x0, y0, x1, y1 = box
    r, g, b = [arr[y0:y1, x0:x1, i].astype(int) for i in range(3)]
    m = ((g - r) > 25) if teal else (((r - g) > 50) & (b > 100))
    return m


def build_bases():
    res = Image.open(os.path.join(AVANT, '05-resultat.png')).convert('RGB')        # decor sans panneaux
    prep = Image.open(os.path.join(AVANT, '02h-frise-prevue.png')).convert('RGB')
    base = res.copy()
    base.paste(prep.crop((252, 76, 1030, 590)), (252, 76))                           # plateau et unites
    arr = np.array(base)
    # La capture s'arrete a y=590 (etal) : la derniere rangee d'anneaux est coupee. Les anneaux
    # sont identiques d'une rangee a l'autre, on recopie ceux de la rangee 4 (decalage de 80 px).
    src = np.array(prep)
    jobs = [  # (boite de recherche rangee 5, gabarit rangee 4, teal)
        ((280, 575, 420, 592), (300, 496, 425, 536), True),
        ((440, 575, 590, 592), (300, 496, 425, 536), True),
        ((700, 575, 830, 592), (870, 496, 985, 536), False),
        ((870, 575, 990, 592), (870, 496, 985, 536), False),
    ]
    for tgt, tpl, teal in jobs:
        mt = _ring_mask(src, tpl, teal)
        ys, xs = np.nonzero(mt)
        tcx = tpl[0] + (xs.min() + xs.max()) / 2
        ty0 = tpl[1] + ys.min()
        mm = _ring_mask(src, tgt, teal)
        yy, xx = np.nonzero(mm)
        if len(xx) < 20:
            continue
        gcx = tgt[0] + (xx.min() + xx.max()) / 2
        dx, dy = int(round(gcx - tcx)), 580 - ty0
        for y, x in zip(ys, xs):
            py, px = tpl[1] + y + dy, tpl[0] + x + dx
            if 0 <= py < 720 and 0 <= px < 1280:
                arr[py, px] = src[tpl[1] + y, tpl[0] + x]
    base = Image.fromarray(arr)
    base.save(os.path.join(HERE, 'base-preparation.png'))

    cb = Image.open(os.path.join(AVANT, '04b-ultime.png')).convert('RGB')
    comb = cb.copy()
    comb.paste(res.crop((0, 0, 1280, 72)), (0, 0))
    comb.paste(res.crop((0, 650, 1280, 720)), (0, 650))
    comb.save(os.path.join(HERE, 'base-combat.png'))
    return base, comb


# --- petits pictogrammes en bitmap -----------------------------------------------------------------
BMP = {
    'lock': ["..XXX..", ".X...X.", ".X...X.", "XXXXXXX", "XXX.XXX", "XXX.XXX", "XXXXXXX"],
    'die': ["XXXXXXX", "X.....X", "X.X.X.X", "X..X..X", "X.X.X.X", "X.....X", "XXXXXXX"],
    'up': ["...X...", "..XXX..", ".XXXXX.", "XXXXXXX", "..XXX..", "..XXX..", "..XXX.."],
    'down': ["XX...XX", ".XX.XX.", "..XXX.."],
    'skull': [".XXXXXXX.", "XXXXXXXXX", "XX.XXX.XX", "XX.XXX.XX", "XXXXXXXXX", ".XXXXXXX.", "..X.X.X..", "..XXXXX.."],
    'fwd': ["X..X....", ".X..X...", "..X..X..", "...X..X.", "..X..X..", ".X..X...", "X..X...."],
    'back': ["....X..X", "...X..X.", "..X..X..", ".X..X...", "..X..X..", "...X..X.", "....X..X"],
    'play': ["X....", "XX...", "XXX..", "XXXX.", "XXX..", "XX...", "X...."],
    'skip': ["X....X", "XX...X", "XXX..X", "XXXX.X", "XXX..X", "XX...X", "X....X"],
    'flag': ["XXXXX", "XXXXX", "X.XXX", "X....", "X....", "X....", "X...."],
    'warn': ["...X...", "..XXX..", "..X.X..", ".XX.XX.", ".XXXXX.", "XXX.XXX", "XXXXXXX"],
}


def bitmap(name, color, k=2, outline=True):
    rows = BMP[name]
    h, w = len(rows), len(rows[0])
    pad = 1 if outline else 0
    im = Image.new('RGBA', (w + 2 * pad, h + 2 * pad), (0, 0, 0, 0))
    px = im.load()
    pts = [(x, y) for y, r in enumerate(rows) for x, c in enumerate(r) if c == 'X']
    if outline:
        for x, y in pts:
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    px[x + pad + dx, y + pad + dy] = INK + (255,)
    for x, y in pts:
        px[x + pad, y + pad] = tuple(color) + (255,)
    return up(im, k)


def outlined(im):
    """Contour 1 px d'art (encre) autour d'un sprite RGBA."""
    a = im.split()[3]
    big = Image.new('RGBA', (im.width + 2, im.height + 2), (0, 0, 0, 0))
    mask = Image.new('L', big.size, 0)
    mask.paste(a, (1, 1))
    ink = Image.new('RGBA', big.size, INK + (255,))
    ring = Image.new('L', big.size, 0)
    ma = np.array(mask) > 0
    grown = ma.copy()
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            grown |= np.roll(np.roll(ma, dx, 1), dy, 0)
    ring = Image.fromarray((grown * 255).astype('uint8'))
    big.paste(ink, (0, 0), ring)
    big.alpha_composite(im, (1, 1))
    return big


def icon(name, k=3):
    return up(outlined(load(os.path.join(ICONS, name + '.png'))), k) if False else up(load(os.path.join(ICONS, name + '.png')), k)


def item(name, k=1):
    p = os.path.join(ITEMS, name + '.png')
    if not os.path.exists(p):
        p = os.path.join(EXTRA, name + '.png')
    return up(load(p), k)


HEADS = {  # centre x de la tete, haut de la tete (pixels d'art), releves a la main sur la planche
    'thierry': (23, 2), 'dagslys': (28, 1), 'haraald': (25, 1), 'auron': (37, 2), 'brok': (21, 2),
    'nox': (20, 3), 'crocs': (22, 3), 'guerrier': (30, 2), 'archer': (36, 6), 'slime': (23, 4),
}


def head(name, size_art=28, k=2):
    """Portrait = tete du sprite, carre de size_art pixels d'art, agrandi k fois (pixel perfect)."""
    im = load(os.path.join(UNITS, name + '_0.png'))
    cx, top = HEADS.get(name, (im.width // 2, 0))
    x0 = max(0, min(im.width - size_art, cx - size_art // 2))
    y0 = max(0, min(im.height - size_art, top - 1))
    return up(im.crop((x0, y0, x0 + size_art, y0 + size_art)), k)


class Canvas:
    def __init__(self, base, W=1280, H=720):
        self.im = base.convert('RGB')
        self.d = ImageDraw.Draw(self.im, 'RGBA')
        self.d.fontmode = '1'
        self.W, self.H = W, H
        self.rects = []        # emprises des elements (mesure de couverture)

    # texte : 'l' gauche, 'm' milieu, 'r' droite ; verticalement centre sur y
    def text(self, x, y, s, size=16, color=CREAM, anchor='l', shadow=True):
        a = {'l': 'lm', 'm': 'mm', 'r': 'rm'}[anchor]
        f = font(size)
        if shadow:
            self.d.text((x, y + 2), s, font=f, fill=INK, anchor=a)
            self.d.text((x + 2, y + 2), s, font=f, fill=INK, anchor=a) if size >= 24 else None
        self.d.text((x, y), s, font=f, fill=color, anchor=a)
        return f.getlength(s)

    def paste(self, im, x, y):
        self.im.paste(im, (int(x), int(y)), im)

    def rect(self, r, fill=None, outline=None, w=2):
        self.d.rectangle([r[0], r[1], r[2] - 1, r[3] - 1], fill=fill, outline=outline, width=w)

    # --- cadres du kit -----------------------------------------------------------------------
    def case(self, r, alpha=225, border=IRON_L, glow=None):
        """Niveau 1 : case. Bord de fer fin, fond creuse."""
        x0, y0, x1, y1 = r
        self.rect(r, outline=INK, w=2)
        self.rect((x0 + 2, y0 + 2, x1 - 2, y1 - 2), fill=NIGHT + (alpha,), outline=border if glow is None else glow, w=2)
        self.d.line([(x0 + 4, y0 + 4), (x1 - 5, y0 + 4)], fill=(255, 255, 255, 28), width=2)
        self.rects.append(r)

    def panel(self, r, alpha=235):
        """Niveau 2 : panneau. Bois, filet d'or interieur, rivets de fer."""
        x0, y0, x1, y1 = r
        self.rect(r, outline=INK, w=2)
        self.rect((x0 + 2, y0 + 2, x1 - 2, y1 - 2), fill=WOOD + (alpha,))
        self.d.line([(x0 + 2, y0 + 3), (x1 - 3, y0 + 3)], fill=WOOD_L + (255,), width=2)
        self.d.line([(x0 + 3, y0 + 2), (x0 + 3, y1 - 3)], fill=WOOD_L + (255,), width=2)
        self.d.line([(x0 + 2, y1 - 3), (x1 - 3, y1 - 3)], fill=WOOD_D + (255,), width=2)
        self.rect((x0 + 6, y0 + 6, x1 - 6, y1 - 6), fill=NIGHT + (alpha,), outline=GOLD, w=2)
        for cx, cy in ((x0 + 2, y0 + 2), (x1 - 6, y0 + 2), (x0 + 2, y1 - 6), (x1 - 6, y1 - 6)):
            self.rect((cx, cy, cx + 4, cy + 4), fill=IRON_L, outline=None)
        self.rects.append(r)

    def button(self, r, state='normal', primary=False):
        x0, y0, x1, y1 = r
        self.rect(r, outline=INK, w=2)
        if primary:
            top, bot, line = GOLD_L, GOLD, GOLD_D
            self.rect((x0 + 2, y0 + 2, x1 - 2, y1 - 2), fill=GOLD, outline=GOLD_D, w=2)
            self.d.line([(x0 + 4, y0 + 4), (x1 - 5, y0 + 4)], fill=GOLD_L, width=2)
            self.d.line([(x0 + 4, y1 - 5), (x1 - 5, y1 - 5)], fill=GOLD_D, width=2)
            for cx in (x0 + 6, x1 - 10):
                self.rect((cx, (y0 + y1) // 2 - 2, cx + 4, (y0 + y1) // 2 + 2), fill=GOLD_D)
        elif state == 'disabled':
            self.rect((x0 + 2, y0 + 2, x1 - 2, y1 - 2), fill=IRON, outline=IRON_L, w=2)
        else:
            self.rect((x0 + 2, y0 + 2, x1 - 2, y1 - 2), fill=WOOD_L, outline=GOLD, w=2)
            self.d.line([(x0 + 4, y1 - 5), (x1 - 5, y1 - 5)], fill=WOOD, width=2)
            for cx in (x0 + 6, x1 - 10):
                self.rect((cx, (y0 + y1) // 2 - 2, cx + 4, (y0 + y1) // 2 + 2), fill=GOLD_D)
        self.rects.append(r)

    def gold_chip(self, r, label, size=16):
        """Pastille de prix : pastille d'or avec eclat."""
        x0, y0, x1, y1 = r
        self.rect(r, outline=INK, w=2)
        self.rect((x0 + 2, y0 + 2, x1 - 2, y1 - 2), fill=NIGHT, outline=GOLD, w=2)
        im = icon('Light', 2)
        self.paste(im, x0 + 6, (y0 + y1) // 2 - im.height // 2)
        self.text(x1 - 8, (y0 + y1) // 2, label, size, GOLDTXT, 'r')

    def ribbon(self, r, tint, alpha=255):
        x0, y0, x1, y1 = r
        base = tuple(int(c * 0.45 + w * 0.55) for c, w in zip(tint, WOOD))
        self.rect(r, fill=base + (alpha,), outline=INK, w=2)
        self.d.line([(x0 + 2, y0 + 2), (x1 - 3, y0 + 2)], fill=tint + (255,), width=2)

    def save(self, name):
        p = os.path.join(HERE, name)
        self.im.save(p)
        return p


# --- composants -------------------------------------------------------------------------------
def pill_round(c, x, y, titre='Round 1/22', sous='Acte 1 · Manoir des Haukke'):
    c.case((x, y, x + 240, y + 56))
    c.text(x + 14, y + 17, titre, 24, GOLDTXT)
    c.text(x + 14, y + 41, sous, 16, DIM)


def menu_button(c, x=1216, y=12):
    c.button((x, y, x + 48, y + 48))
    for i in range(3):
        c.rect((x + 12, y + 14 + i * 8, x + 36, y + 18 + i * 8), fill=CREAM)
    c.rects.append((x, y, x + 48, y + 48))


def resources(c, voile=30, lueurs=6):
    c.case((1000, 12, 1096, 60))
    c.paste(icon('Veil', 3), 1010, 21)
    c.text(1088, 36, str(voile), 24, CREAM, 'r')
    c.case((1100, 12, 1208, 60), glow=GOLD)
    c.paste(icon('Light', 3), 1110, 21)
    c.text(1198, 36, str(lueurs), 24, GOLDTXT, 'r')
    menu_button(c)


def frise(c, noms, actif=0, ultime=None):
    """6 vignettes de 64 x 72 centrees. Portrait = tete du sprite x2 (48 px), barre de camp, delai."""
    n = len(noms)
    w, g = 64, 8
    x = (1280 - (n * w + (n - 1) * g)) // 2
    for i, (nom, camp) in enumerate(noms):
        y = 8 - (6 if i == ultime else 0)
        r = (x, y, x + w, y + 72)
        lueur = GOLD if i == actif or i == ultime else None
        c.case(r, alpha=235, glow=lueur)
        c.paste(head(nom, 24, 2), x + 8, y + 4)
        col = CYAN if camp == 'a' else ROSE
        c.rect((x + 6, y + 53, x + w - 6, y + 55), fill=col)
        c.text(x + w // 2, y + 63, 'dans %d' % (i + 1), 16, GOLDTXT if i == actif else CREAM, 'm')
        x += w + g


def synergie_pill(c, x, y, ico, texte, tier, actif=True):
    """Pastille verticale de 64 x 64 : icone, compte/seuil, bord selon le palier (bronze, argent, or)."""
    cols = {0: IRON_L, 1: (0xc4, 0x7a, 0x44), 2: (0xc9, 0xd2, 0xe6), 3: GOLD}
    r = (x, y, x + 64, y + 64)
    c.case(r, alpha=225 if actif else 150, border=cols[tier], glow=cols[tier] if tier else None)
    im = icon(ico, 3)
    if not actif:
        im = im.copy()
        im.putalpha(im.split()[3].point(lambda v: int(v * 0.5)))
    c.paste(im, x + 17, y + 8)
    c.text(x + 32, y + 49, texte, 16, CREAM if actif else DIM, 'm')
    for i in range(3):
        col = cols[tier] if i < tier else (IRON + (255,))
        c.rect((x + 18 + i * 10, y + 4, x + 24 + i * 10, y + 8), fill=col if i < tier else IRON)


def reserve(c):
    """Banc (unites) et malle (objets) regroupes dans un rail etroit, cases vides en filigrane."""
    r = (92, 76, 232, 512)
    c.rect(r, fill=NIGHT + (120,), outline=None)
    c.rect(r, outline=GOLD_D + (200,), w=2)
    c.rects.append(r)
    # en-tetes : icone + compte
    c.paste(head('crocs', 24, 1), 98, 78)
    c.text(120, 94, '1/6', 16, CREAM)
    c.paste(item('reliquaire', 1).resize((24, 24), Image.NEAREST), 166, 82)
    c.text(196, 94, '2/6', 16, CREAM)
    for col in range(2):
        x0 = 100 + col * 64
        for i in range(6):
            y0 = 120 + i * 64
            rr = (x0, y0, x0 + 56, y0 + 56)
            if col == 0 and i == 0:
                c.case(rr, glow=CYAN)
                c.paste(head('crocs', 26, 2), x0 + 2, y0 + 2)
            elif col == 1 and i < 2:
                c.case(rr, glow=CYAN)
                it = item(['sablier', 'cotte'][i], 1)
                c.paste(it, x0 + 12, y0 + 12)
            else:
                c.rect(rr, fill=(0, 0, 0, 70), outline=IRON_L + (110,), w=2)


def etal(c, vendre=False):
    # colonne d'actions (relancer, agrandir), 160 x 44
    for i, (lab, ic, prix) in enumerate((('Relancer', 'die', '1'), ('Rang 2', 'up', '2'))):
        y = 616 + i * 52
        c.button((16, y, 176, y + 44))
        bm = bitmap(ic, CREAM, 2)
        c.paste(bm, 28, y + 22 - bm.height // 2)
        c.text(54, y + 22, lab, 16, CREAM)
        c.rect((132, y + 6, 168, y + 38), fill=NIGHT, outline=GOLD, w=2)
        ic2 = icon('Light', 2)
        c.paste(ic2, 136, y + 22 - ic2.height // 2)
        c.text(164, y + 22, prix, 16, GOLDTXT, 'r')
    cartes = [('Thierry', 'commune', 1, 'Earth', False, 'fwd', 1, 1), ('Dagslys', 'peu', 2, 'Celestial', False, 'back', 2, 1),
              ('Haraald Féfroi', 'commune', 1, 'Earth', True, 'fwd', 1, 1), ('Haraald Féfroi', 'commune', 1, 'Earth', True, 'fwd', 1, 1),
              ('Thierry', 'commune', 1, 'Earth', False, 'fwd', 1, 2)]
    sprite = {'Thierry': 'thierry', 'Dagslys': 'dagslys', 'Haraald Féfroi': 'haraald'}
    x = 184
    for nom, rar, prix, el, bonus, pos, gems, copies in cartes:
        r = (x, 616, x + 164, 712)
        tint = RARITY[rar]
        c.rect(r, outline=INK, w=2)
        c.rect((x + 2, 618, x + 162, 710), fill=WOOD + (240,), outline=tuple(int(a * 0.6 + b * 0.4) for a, b in zip(tint, GOLD)), w=2)
        c.ribbon((x + 4, 620, x + 160, 644), tint)
        c.text(x + 12, 633, nom, 16, CREAM)
        for g in range(gems):                                    # rarete aussi en nombre de losanges
            gx = x + 150 - g * 10
            c.d.polygon([(gx, 628), (gx + 4, 632), (gx, 636), (gx - 4, 632)], fill=INK)
            c.d.polygon([(gx, 630), (gx + 2, 632), (gx, 634), (gx - 2, 632)], fill=tint)
        # fenetre du portrait (tete du sprite x2)
        c.rect((x + 6, 648, x + 66, 708), fill=NIGHT, outline=INK, w=2)
        c.paste(head(sprite[nom], 28, 2), x + 8, 650)
        for k in range(3):                                       # exemplaires vers la fusion
            c.rect((x + 10 + k * 8, 652, x + 16 + k * 8, 658), fill=GOLD if k < copies else IRON, outline=INK, w=0)
        # ligne A : synergie (+1 si l'achat l'active) et rang de combat
        ic = icon(el, 2)
        wa = 52 if bonus else 24
        c.rect((x + 72, 650, x + 72 + wa, 674), fill=NIGHT, outline=GOLD if bonus else IRON_L, w=2)
        c.paste(ic, x + 74, 652)
        if bonus:
            c.text(x + 100, 662, '+1', 16, GOLDTXT)
        pb = bitmap(pos, GOLDTXT if pos == 'fwd' else CYAN, 2)
        c.rect((x + 132, 650, x + 158, 674), fill=NIGHT, outline=IRON_L, w=2)
        c.paste(pb, x + 145 - pb.width // 2, 662 - pb.height // 2)
        # ligne B : cadenas + prix (la carte entiere est la cible d'achat)
        c.button((x + 72, 678, x + 100, 706))
        lk = bitmap('lock', CREAM, 2, outline=False)
        c.paste(lk, x + 86 - lk.width // 2, 692 - lk.height // 2)
        c.rect((x + 104, 678, x + 158, 706), fill=NIGHT, outline=GOLD, w=2)
        ic2 = icon('Light', 2)
        c.paste(ic2, x + 108, 692 - ic2.height // 2)
        c.text(x + 152, 692, str(prix), 24, GOLDTXT, 'r')
        c.rects.append(r)
        x += 172
    if vendre:
        c.rect((0, 612, 1280, 720), fill=(120, 30, 40, 150))


def pret(c, libres=1, equipe=4, cap=5, maxi=8):
    c.case((1048, 586, 1264, 622))
    c.text(1058, 604, 'Équipe %d/%d' % (equipe, cap), 16, CYAN)
    for i in range(maxi):                                      # places : occupee (or), libre (cyan), verrouillee
        px = 1158 + i * 12
        if i < equipe:
            c.rect((px, 599, px + 8, 609), fill=GOLD, outline=None)
        elif i < cap:
            c.rect((px, 599, px + 8, 609), fill=NIGHT, outline=CYAN, w=2)
        else:
            c.rect((px, 599, px + 8, 609), fill=IRON, outline=None)
    c.button((1048, 630, 1264, 712), primary=True)
    c.text(1156, 658, 'Prêt', 32, INK, 'm', shadow=False)
    if libres:
        wb = bitmap('warn', INK, 2, outline=False)
        c.paste(wb, 1088, 693 - wb.height // 2)
        c.text(1106, 693, '%d place libre' % libres, 16, INK, 'l', shadow=False)


def rival_pill(c, ouvert=False):
    if not ouvert:
        r = (1104, 72, 1264, 108)
        c.case(r, glow=ROSE)
        sk = bitmap('skull', ROSE, 2)
        c.paste(sk, 1114, 90 - sk.height // 2)
        c.text(1142, 90, 'Rival · Nuée', 16, CREAM)
        ch = bitmap('down', CREAM, 2)
        c.paste(ch, 1244 - ch.width // 2, 90 - ch.height // 2)
    else:
        r = (964, 72, 1264, 262)
        c.panel(r)
        sk = bitmap('skull', ROSE, 2)
        c.paste(sk, 984, 94)
        c.text(1010, 102, 'Rival', 24, GOLDTXT)
        ch = bitmap('down', CREAM, 2)
        c.paste(ch.rotate(180), 1236, 96)
        c.text(984, 140, 'Le Rival mise sur la Nuée.', 16, CREAM)
        c.text(984, 166, 'Son équipe au round 2', 16, DIM)
        x = 984
        for nom, etoiles in (('guerrier', 2), ('guerrier', 2), ('archer', 1), ('archer', 1), ('slime', 1)):
            im = load(os.path.join(UNITS, nom + '_0.png'))
            im = im.resize((im.width // 2 + im.width % 2, im.height // 2 + im.height % 2), Image.NEAREST)
            im.thumbnail((48, 48))
            c.rect((x, 182, x + 48, 238), fill=NIGHT, outline=INK, w=2)
            c.paste(im, x + (48 - im.width) // 2, 236 - im.height)
            for s in range(etoiles):
                c.rect((x + 4 + s * 8, 186, x + 10 + s * 8, 192), fill=GOLD)
            x += 52
        c.rects.append(r)


def fiche_synergie(c):
    r = (88, 76, 348, 308)
    c.panel(r)
    c.paste(icon('Earth', 3), 106, 94)
    c.text(146, 110, 'Terre 2/4', 24, GOLDTXT)
    c.text(104, 148, '2 · premier rang :', 16, GOLDTXT)
    c.text(104, 170, '5 de bouclier initial.', 16, CREAM)
    c.text(104, 200, '4 · premier rang :', 16, DIM)
    c.text(104, 222, '15 de bouclier initial.', 16, DIM)
    c.text(104, 254, 'Comptent : Thierry, Brok.', 16, CYAN)
    c.text(104, 278, 'Une unité compte une fois.', 16, DIM)


# --- ecrans ---------------------------------------------------------------------------------------
FRISE_PREP = [('brok', 'a'), ('nox', 'a'), ('auron', 'a'), ('guerrier', 'e'), ('thierry', 'a'), ('guerrier', 'e')]


def preparation(base, tiroirs=False):
    c = Canvas(base)
    pill_round(c, 16, 8)
    frise(c, FRISE_PREP, actif=0)
    resources(c)
    rival_pill(c, ouvert=tiroirs)
    synergie_pill(c, 16, 80, 'Earth', '2/4', 1)
    synergie_pill(c, 16, 152, 'Void', '2/3', 1)
    synergie_pill(c, 16, 224, 'Celestial', '1/2', 0, actif=False)
    reserve(c)
    etal(c)
    pret(c)
    if tiroirs:
        fiche_synergie(c)
    return c


def combat(base):
    c = Canvas(base)
    pill_round(c, 16, 8)
    c.case((16, 72, 256, 128))
    c.text(28, 88, 'Aurun Steinhart', 16, CREAM)
    for i, (col, ratio) in enumerate(((GREEN, 0.6), (BLUE, 0.35))):
        y = 102 + i * 12
        c.rect((28, y, 244, y + 8), fill=INK)
        c.rect((30, y + 2, 30 + int(212 * ratio), y + 6), fill=col)
    frise(c, [('guerrier', 'e'), ('auron', 'a'), ('guerrier', 'e'), ('nox', 'a'), ('guerrier', 'e'), ('crocs', 'a')], actif=1, ultime=1)
    c.text(640, 94, 'Ultime', 16, GOLDTXT, 'm')
    c.rect((608, 82, 672, 106), outline=GOLD, w=2)
    menu_button(c)
    # journal : une ligne, en bas a gauche
    c.case((16, 664, 440, 704), alpha=190)
    c.text(28, 684, 'Tic 78 · Aurun : Essence partagée', 16, CREAM)
    # vitesse + passer
    c.case((920, 656, 1112, 704))
    for i, v in enumerate(('×1', '×2', '×4')):
        x = 924 + i * 62
        if i == 0:
            c.rect((x, 660, x + 62, 700), fill=GOLD, outline=GOLD_D, w=2)
            c.text(x + 31, 680, v, 24, INK, 'm', shadow=False)
        else:
            c.text(x + 31, 680, v, 24, CREAM, 'm')
    c.button((1120, 656, 1264, 704))
    c.text(1180, 680, 'Passer', 16, CREAM, 'm')
    sk = bitmap('skip', CREAM, 2)
    c.paste(sk, 1226, 680 - sk.height // 2)
    return c



# --- mobile paysage 19,5:9 : UI en 780 x 360 logiques, dessinee a l'echelle x2 (1560 x 720) ---------
def base_mobile(base):
    w = Image.new('RGB', (1560, 720))
    w.paste(base, (140, 0))
    w.paste(base.crop((0, 0, 140, 720)).transpose(Image.FLIP_LEFT_RIGHT), (0, 0))
    w.paste(base.crop((1140, 0, 1280, 720)).transpose(Image.FLIP_LEFT_RIGHT), (1420, 0))
    return w


def mobile_preparation(base):
    c = Canvas(base_mobile(base), 1560, 720)
    # barre du haut : 3 groupes, cibles de 72 px (36 logiques = 0,27 po)
    c.case((88, 8, 316, 80))
    c.text(104, 44, 'Round 1/22', 32, GOLDTXT)
    n, w, g = 6, 80, 8
    x = (1560 - (n * w + (n - 1) * g)) // 2
    for i, (nom, camp) in enumerate(FRISE_PREP):
        c.case((x, 8, x + w, 104), glow=GOLD if i == 0 else None)
        c.paste(head(nom, 24, 2), x + 16, 12)
        c.rect((x + 8, 64, x + w - 8, 67), fill=CYAN if camp == 'a' else ROSE)
        c.text(x + w // 2, 86, str(i + 1), 32, GOLDTXT if i == 0 else CREAM, 'm')
        x += w + g
    c.case((1136, 8, 1260, 80))
    c.paste(icon('Veil', 3), 1146, 28)
    c.text(1250, 46, '30', 32, CREAM, 'r')
    c.case((1264, 8, 1388, 80), glow=GOLD)
    c.paste(icon('Light', 3), 1274, 28)
    c.text(1378, 46, '6', 32, GOLDTXT, 'r')
    c.button((1400, 8, 1472, 80))
    for i in range(3):
        c.rect((1416, 26 + i * 12, 1456, 32 + i * 12), fill=CREAM)
    c.case((1296, 92, 1472, 164), glow=ROSE)
    sk = bitmap('skull', ROSE, 4)
    c.paste(sk, 1310, 128 - sk.height // 2)
    c.text(1360, 128, 'Rival', 32, CREAM)
    # rail de synergies : icone + compte, 76 x 88
    for i, (ic, tx, tier, act) in enumerate((('Earth', '2/4', 1, True), ('Void', '2/3', 1, True), ('Celestial', '1/2', 0, False))):
        y = 92 + i * 96
        cols = {0: IRON_L, 1: (0xc4, 0x7a, 0x44)}
        c.case((88, y, 164, y + 88), alpha=225 if act else 150, border=cols[tier], glow=cols[tier] if tier else None)
        im = icon(ic, 4)
        if not act:
            im = im.copy(); im.putalpha(im.split()[3].point(lambda v: int(v * 0.5)))
        c.paste(im, 126 - 20, y + 8)
        c.text(126, y + 66, tx, 32, CREAM if act else DIM, 'm')
    # reserve : banc (3 x 2) et malle (3 x 2), cases de 68 px
    r = (172, 92, 404, 482)
    c.rect(r, fill=NIGHT + (120,))
    c.rect(r, outline=GOLD_D + (200,), w=2)
    c.rects.append(r)
    c.paste(head('crocs', 24, 1), 180, 100)
    c.text(214, 116, '1/6', 32, CREAM)
    for k in range(2):
        for i in range(3):
            xx, yy = 180 + i * 72, 140 + k * 72
            rr = (xx, yy, xx + 68, yy + 68)
            if k == 0 and i == 0:
                c.case(rr, glow=CYAN); c.paste(head('crocs', 26, 2), xx + 8, yy + 8)
            else:
                c.rect(rr, fill=(0, 0, 0, 70), outline=IRON_L + (110,), w=2)
    c.paste(item('reliquaire', 1), 180, 288)
    c.text(222, 304, '2/6', 32, CREAM)
    for k in range(2):
        for i in range(3):
            xx, yy = 180 + i * 72, 332 + k * 72
            rr = (xx, yy, xx + 68, yy + 68)
            if k == 0 and i < 2:
                c.case(rr, glow=CYAN); c.paste(item(['sablier', 'cotte'][i], 2).resize((56, 56), Image.NEAREST), xx + 6, yy + 6)
            else:
                c.rect(rr, fill=(0, 0, 0, 70), outline=IRON_L + (110,), w=2)
    # bas : actions, etal (cartes courtes), Pret
    for i, (ic, prix) in enumerate((('die', '1'), ('up', '2'))):
        y = 548 + i * 72
        c.button((88, y, 248, y + 68))
        bm = bitmap(ic, CREAM, 4)
        c.paste(bm, 104, y + 34 - bm.height // 2)
        c.paste(icon('Light', 3), 156, y + 34 - 15)
        c.text(232, y + 34, prix, 32, GOLDTXT, 'r')
    cartes = [('thierry', 'commune', 1, 'Earth', 1), ('dagslys', 'peu', 2, 'Celestial', 1), ('haraald', 'commune', 1, 'Earth', 1),
              ('haraald', 'commune', 1, 'Earth', 1), ('thierry', 'commune', 1, 'Earth', 2)]
    x = 256
    for idx, (sp, rar, prix, el, copies) in enumerate(cartes):
        sel = idx == 1
        y0 = 524 if sel else 548
        tint = RARITY[rar]
        c.rect((x, y0, x + 188, 688), outline=INK, w=2)
        c.rect((x + 2, y0 + 2, x + 186, 686), fill=WOOD + (245,), outline=GOLD if sel else tuple(int(a * 0.6 + b * 0.4) for a, b in zip(tint, GOLD)), w=2)
        c.rect((x + 4, y0 + 4, x + 184, y0 + 12), fill=tuple(int(a * 0.45 + b * 0.55) for a, b in zip(tint, WOOD)))
        c.rect((x + 8, y0 + 16, x + 112, y0 + 120 - (24 - 24)), fill=NIGHT, outline=INK, w=2)
        c.paste(head(sp, 24, 4).crop((0, 0, 96, 96)), x + 12, y0 + 20)
        for k in range(3):
            c.rect((x + 16 + k * 14, y0 + 24, x + 26 + k * 14, y0 + 34), fill=GOLD if k < copies else IRON, w=0)
        c.rect((x + 122, y0 + 16, x + 180, y0 + 62), fill=NIGHT, outline=IRON_L, w=2)
        c.paste(icon(el, 3), x + 137, y0 + 24)
        c.rect((x + 122, y0 + 70, x + 180, y0 + 120), fill=NIGHT, outline=GOLD, w=2)
        c.paste(icon('Light', 2), x + 126, y0 + 84)
        c.text(x + 174, y0 + 96, str(prix), 32, GOLDTXT, 'r')
        x += 196
    # carte selectionnee : fenetre d'achat (premier appui = fiche + actions, deuxieme appui = acheter)
    c.panel((412, 316, 700, 512))
    c.text(432, 348, 'Dagslys', 32, GOLDTXT)
    c.text(432, 384, 'Peu commune', 32, DIM)
    c.paste(icon('Celestial', 4), 432, 400)
    pb = bitmap('back', CYAN, 4)
    c.paste(pb, 490, 420 - pb.height // 2)
    c.button((428, 440, 600, 504), primary=True)
    c.text(514, 472, 'Acheter', 32, INK, 'm', shadow=False)
    c.button((608, 440, 684, 504))
    lk = bitmap('lock', CREAM, 4, outline=False)
    c.paste(lk, 646 - lk.width // 2, 472 - lk.height // 2)
    c.case((1240, 500, 1472, 540))
    c.text(1256, 520, 'Équipe 4/5', 32, CYAN)
    c.button((1240, 548, 1472, 688), primary=True)
    c.text(1356, 598, 'Prêt', 64, INK, 'm', shadow=False)
    wb = bitmap('warn', INK, 3, outline=False)
    c.paste(wb, 1262, 656 - wb.height // 2)
    c.text(1292, 656, '1 libre', 32, INK, 'l', shadow=False)
    return c


def couverture(rects, W=1280, H=720):
    m = np.zeros((H, W), bool)
    for x0, y0, x1, y1 in rects:
        m[max(0, y0):min(H, y1), max(0, x0):min(W, x1)] = True
    return m.mean()


if __name__ == '__main__':
    bp, bc = build_bases()
    p = preparation(bp)
    print(p.save('refonte-preparation.png'), 'couverture %.1f %%' % (100 * couverture(p.rects)))
    t = preparation(bp, tiroirs=True)
    print(t.save('refonte-preparation-tiroirs.png'))
    m = mobile_preparation(bp)
    print(m.save('refonte-mobile-preparation.png'), 'couverture %.1f %%' % (100 * couverture(m.rects, 1560, 720)))
    k = combat(bc)
    print(k.save('refonte-combat.png'), 'couverture %.1f %%' % (100 * couverture(k.rects)))
    # etat actuel (mesure grossiere des panneaux de la capture 02h)
    avant = [(14, 8, 1266, 71), (16, 86, 235, 576), (1044, 86, 1251, 567), (16, 592, 1265, 710)]
    print('avant : %.1f %%' % (100 * couverture(avant)))
