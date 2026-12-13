"""Interface de la carte du manoir a 1280 x 720 : cadre bois et or, en-tete, etiquettes, plaque parchemin.
Textes en 16 / 24 / 32 px seulement (ui-refonte.md section 4.1). Les cadres reprennent le kit de build_mockups.py.
"""
import os

from PIL import Image, ImageDraw

import carte_lib as L
from carte_lib import (bm, INK, WOOD, WOOD_D, WOOD_L, IRON, IRON_L, GOLD, GOLD_L, GOLD_D, NIGHT, CREAM, GOLDTXT, CYAN, DIM,
                       ROSE, font, load, NODES, SW, SH)

PARCH = (0xe4, 0xd0, 0xa6)
PARCH_S = (0xd0, 0xb8, 0x8c)
PARCH_D = (0xb4, 0x98, 0x6c)
INKT = (0x2a, 0x1a, 0x33)
WINE = (0x8c, 0x2a, 0x4c)
WINE_D = (0x5c, 0x20, 0x3c)
PW = 440


def wrap(text, f, width):
    lines, cur = [], ''
    for w in text.split(' '):
        trial = (cur + ' ' + w).strip()
        if f.getlength(trial) <= width or not cur:
            cur = trial
        else:
            lines.append(cur)
            cur = w
    return lines + ([cur] if cur else [])


def plaque_layout(n):
    info = L.INFO[n['kind']]
    le = wrap(info['effet'], font(16), PW - 56)
    lc = wrap(info['contre'], font(16), PW - 76)
    h = 30 + 38 + len(le) * 22 + 8 + len(lc) * 22 + 14 + 8 + 64 + 14 + 16
    return h + (h % 2), le, lc


def _roll(w):
    """Rouleau de parchemin (16 px de haut) avec embouts d'or."""
    im = Image.new('RGBA', (w, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([8, 2, w - 9, 13], fill=INK)
    d.rectangle([8, 4, w - 9, 11], fill=PARCH_S)
    d.rectangle([8, 4, w - 9, 5], fill=PARCH)
    d.rectangle([8, 10, w - 9, 11], fill=PARCH_D)
    for x0 in (0, w - 10):
        d.rectangle([x0, 0, x0 + 9, 15], fill=INK)
        d.rectangle([x0 + 2, 2, x0 + 7, 13], fill=GOLD)
        d.rectangle([x0 + 2, 2, x0 + 3, 13], fill=GOLD_L)
        d.rectangle([x0 + 6, 2, x0 + 7, 13], fill=GOLD_D)
    return im


def plaque_sheet(n):
    """Plaque complete : (image RGBA de PW x h, h). Rouleau haut (16), feuille, rouleau bas (16)."""
    info = L.INFO[n['kind']]
    plan = L.PLANS[n['plan']]
    h, le, lc = plaque_layout(n)
    im = Image.new('RGBA', (PW, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im, 'RGBA')
    d.fontmode = '1'
    d.rectangle([8, 14, PW - 9, h - 15], fill=INK)
    d.rectangle([10, 14, PW - 11, h - 15], fill=PARCH)
    d.rectangle([10, 14, 15, h - 15], fill=PARCH_S)
    d.rectangle([PW - 17, 14, PW - 11, h - 15], fill=PARCH_S)
    d.rectangle([10, 14, PW - 11, 19], fill=PARCH_D)
    d.rectangle([10, h - 21, PW - 11, h - 15], fill=PARCH_D)
    im.alpha_composite(_roll(PW), (0, 0))
    im.alpha_composite(_roll(PW), (0, h - 16))
    x, y = 26, 30
    d.rectangle([x, y, x + 54, y + 28], fill=WINE_D, outline=INK, width=2)
    d.text((x + 27, y + 14), 'R%d' % n['round'], font=font(24), fill=CREAM, anchor='mm')
    d.text((x + 66, y + 14), n['name'], font=font(24), fill=INKT, anchor='lm')
    tag = info['tag']
    tw = int(font(16).getlength(tag)) + 20
    tw += tw % 2
    d.rectangle([PW - x - tw, y, PW - x, y + 26], fill=INK)
    d.rectangle([PW - x - tw + 2, y + 2, PW - x - 2, y + 24], fill=(0xf4, 0xe4, 0xb8), outline=GOLD_D, width=2)
    d.text((PW - x - tw // 2, y + 14), tag, font=font(16), fill=INKT, anchor='mm')
    y += 38
    for ln in le:
        y += 22
        d.text((x, y - 8), ln, font=font(16), fill=INKT, anchor='lm')
    y += 8
    warn = bm.bitmap('warn', WINE, 1, outline=False)
    for i, ln in enumerate(lc):
        y += 22
        if i == 0:
            im.alpha_composite(warn, (x, y - 8 - warn.height // 2))
        d.text((x + 22, y - 8), ln, font=font(16), fill=WINE, anchor='lm')
    y += 14
    d.line([(x, y), (PW - x, y)], fill=PARCH_D, width=2)
    y += 8
    # plan du Rival : bandeau lie de vin, nom du plan et description a gauche, trois silhouettes a droite
    d.rectangle([x, y, PW - x, y + 64], fill=WINE_D, outline=INK, width=2)
    d.rectangle([x + 4, y + 4, PW - x - 4, y + 60], outline=(0xa8, 0x48, 0x68), width=2)
    d.text((x + 14, y + 22), 'Rival · ' + plan['nom'], font=font(16), fill=GOLDTXT, anchor='lm')
    d.text((x + 14, y + 44), plan['desc'], font=font(16), fill=(0xf0, 0xd0, 0xdc), anchor='lm')
    for i, nm in enumerate(plan['tetes']):
        hd = L.outline(L.head_crop(nm, 20), INK, 1)
        hd = hd.resize((hd.width * 2, hd.height * 2), Image.NEAREST)
        sq = Image.new('RGBA', (46, 46), (0x26, 0x14, 0x30, 255))
        sq.alpha_composite(hd, ((46 - hd.width) // 2, (46 - hd.height) // 2))
        im.alpha_composite(sq, (PW - x - 12 - (3 - i) * 48 + 2, y + 9))
    return im, h, y


def plaque_at(n, p, alpha=1.0):
    """Plaque deroulee a la fraction p (0..1) : les rouleaux s'ecartent, le texte apparait."""
    full, h, _ = plaque_sheet(n)
    hs = int(36 + (h - 36) * L.smooth(p))
    hs -= hs % 2
    inner_h = hs - 32
    out = Image.new('RGBA', (PW, hs), (0, 0, 0, 0))
    out.alpha_composite(full.crop((0, 0, PW, 16)), (0, 0))
    if inner_h > 0:
        out.alpha_composite(full.crop((0, 16, PW, 16 + inner_h)), (0, 16))
    out.alpha_composite(full.crop((0, h - 16, PW, h)), (0, hs - 16))
    if alpha < 1:
        a = out.split()[3].point(lambda v: int(v * alpha))
        out.putalpha(a)
    return out, hs, h


def plaque_pos(n, h):
    cx, cy = n['x'] * 2, n['y'] * 2
    rw, rh = L.room_size(n)
    cands = [(cx + 8, cy - rh - 8 - h), (cx + 8, cy + rh + 34), (cx - 8 - PW, cy - rh - 8 - h), (cx - 8 - PW, cy + rh + 34)]
    for x, y in cands:
        if 20 <= x and x + PW <= SW - 20 and 62 <= y and y + h <= SH - 16:
            return x, y
    return max(20, min(SW - 20 - PW, cx - PW // 2)), 62


def draw_plaque(c, n, p, alpha=1.0):
    if p <= 0:
        return
    img, hs, h = plaque_at(n, p, alpha)
    x, y = plaque_pos(n, h)
    # l'ancre reste en haut si la plaque se deroule vers le bas, en bas si elle monte
    cy = n['y'] * 2
    if y + h <= cy:                        # plaque au-dessus de la salle : ancree par le bas
        y = y + (h - hs)
    c.paste(img, x, y)


# ---------------------------------------------------------------------------------------------
def frame(c):
    """Cadre bois et or autour de l'ecran (12 px) : filet d'or interieur, rivets aux coins."""
    W, H = SW, SH
    c.rect((0, 0, W, 12), fill=WOOD)
    c.rect((0, H - 12, W, H), fill=WOOD)
    c.rect((0, 0, 12, H), fill=WOOD)
    c.rect((W - 12, 0, W, H), fill=WOOD)
    c.rect((0, 0, W, 2), fill=INK)
    c.rect((0, H - 2, W, H), fill=INK)
    c.rect((0, 0, 2, H), fill=INK)
    c.rect((W - 2, 0, W, H), fill=INK)
    c.d.rectangle([12, 12, W - 13, H - 13], outline=GOLD_D, width=2)
    c.d.rectangle([14, 14, W - 15, H - 15], outline=INK, width=2)
    for x, y in ((2, 2), (W - 12, 2), (2, H - 12), (W - 12, H - 12)):
        c.rect((x, y, x + 10, y + 10), fill=GOLD, outline=INK, w=2)


def header(c, round_n=3):
    c.case((24, 20, 392, 76))
    c.text(40, 40, 'Acte 1 · Le Salon', 24, GOLDTXT)
    c.text(40, 64, 'Manoir des Haukke · étage 1', 16, DIM)
    c.text(640, 46, 'Choisis ta prochaine porte', 24, CREAM, 'm')
    bm.resources(c)


def round_tags(c, current_col):
    for i, x in enumerate(L.COL_X):
        cx = x * 2
        cur = i == current_col
        c.case((cx - 44, 90, cx + 44, 124), alpha=215, glow=GOLD if cur else None)
        col = GOLDTXT if cur else (CREAM if i < current_col + 2 else DIM)
        wr = font(16).getlength('Round')
        c.text(cx - 20 - wr / 2 + 6, 108, 'Round', 16, col, 'l')
        c.text(cx + 30, 106, str(i + 1), 24, col, 'm')


def labels(c, states):
    for nid, n in NODES.items():
        s = states[nid]
        _, _, _, y1 = L.room_rect(n)
        col = {'current': GOLDTXT, 'visited': GOLDTXT, 'open': CREAM, 'future': (0xe4, 0xd8, 0xee), 'closed': (0xb4, 0xa6, 0xc4)}[s]
        c.text(n['x'] * 2, y1 * 2 + 18, n['label'], 16, col, 'm')


def breadcrumb(c, names):
    r = (150, 650, 700, 702)
    c.case(r, alpha=225)
    f = font(16)
    sep = '  ›  '
    names = list(names)
    pre = ''
    while f.getlength(pre + sep.join(names)) > (r[2] - r[0]) - 32 and len(names) > 1:
        names.pop(0)
        pre = '…' + sep
    c.text(166, 666, 'Chemin parcouru', 16, DIM)
    c.text(166, 688, pre + sep.join(names), 16, GOLDTXT)


def entrer_button(c, enabled, label='Entrer'):
    r = (1040, 636, 1252, 700)
    c.button(r, primary=enabled, state='normal' if enabled else 'disabled')
    c.text((r[0] + r[2]) // 2, (r[1] + r[3]) // 2 - 2, label, 32, INK if enabled else DIM, 'm', shadow=False)


def compose(bg, st, plaque=None, cursor=None, entrer=False, names=None, ripple=0.0):
    """Image 1280 x 720 : couche d'art x2 + interface. plaque=(id, p, alpha) ; cursor=(x, y) en pixels ecran."""
    art = L.render_art(bg, st)
    big = art.convert('RGB').resize((SW, SH), Image.NEAREST)
    c = bm.Canvas(big)
    frame(c)
    states = L.node_states(st['current'], st['visited'])
    cur_col = NODES[st['current']]['col']
    header(c)
    round_tags(c, cur_col)
    labels(c, states)
    breadcrumb(c, names or [NODES[i]['label'] for i in sorted(st['visited'] | {st['current']}, key=lambda i: NODES[i]['col'])])
    entrer_button(c, entrer)
    if plaque:
        draw_plaque(c, NODES[plaque[0]], plaque[1], plaque[2] if len(plaque) > 2 else 1.0)
    if cursor:
        cur = L.pixel_cursor()
        cur = cur.resize((cur.width * 2, cur.height * 2), Image.NEAREST)
        if ripple > 0:
            r = int(6 + 22 * (1 - ripple))
            c.d.ellipse([cursor[0] - r, cursor[1] - r * 3 // 4, cursor[0] + r, cursor[1] + r * 3 // 4], outline=(255, 244, 200, int(255 * ripple)), width=3)
        c.paste(cur, cursor[0], cursor[1])
    return c.im
