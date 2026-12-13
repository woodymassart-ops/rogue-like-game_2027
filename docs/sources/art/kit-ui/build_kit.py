"""Découpe la planche du kit d'interface (prise retenue), la ramène à la grille d'art
(1 pixel d'art = 4 px de la planche) et applique les 9-slices sur une capture.
Usage : py -3 build_kit.py   (depuis ce dossier ; Pillow, numpy, scipy)"""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as ndi
import os

SHEET = 'prise-2/generated.png'
CAPTURE = r'C:\Users\demol\Games\UnityProjects\RogueLikeGame-codex\Builds\Captures\080b-720\02-preparation.png'
FONT = '../../../../Assets/_Project/UI/Fonts/PixelifySans.ttf'
DIV = 4          # pixels de planche par pixel d'art
NCOL = 40        # couleurs max par élément après quantification
INK = (0x1b, 0x10, 0x28)

# (nom, boîte dans la planche) ; ordre = lecture de la planche
BOXES = {
    'panneau':   (143, 63, 532, 314),
    'modale':    (970, 28, 1395, 315),
    'case':      (689, 115, 846, 276),
    'bouton-normal':   (75, 380, 383, 475),
    'bouton-survol':   (436, 380, 746, 475),
    'bouton-presse':   (792, 380, 1102, 475),
    'bouton-desactive':(1153, 380, 1461, 475),
    'carte':     (239, 534, 510, 859),
    'titre':     (688, 606, 1320, 773),
    'barre-vie': (89, 908, 728, 987),
    'barre-mana':(803, 909, 1442, 987),
}
# marges 9-slice en pixels d'art : gauche, haut, droite, bas
SLICE = {
    'panneau': (10, 10, 10, 10), 'modale': (12, 12, 12, 12), 'case': (5, 5, 5, 5),
    'bouton-normal': (11, 8, 11, 8), 'bouton-survol': (11, 8, 11, 8),
    'bouton-presse': (11, 8, 11, 8), 'bouton-desactive': (11, 8, 11, 8),
    'carte': (10, 27, 10, 20), 'titre': (22, 14, 22, 14),
    'barre-vie': (10, 6, 10, 6), 'barre-mana': (10, 6, 10, 6),
}

def key_out(img):
    a = np.array(img.convert('RGB')).astype(int)
    d = np.sqrt((a[..., 0] - 255) ** 2 + a[..., 1] ** 2 + (a[..., 2] - 255) ** 2)
    alpha = np.where(d < 110, 0, 255).astype(np.uint8)
    # le fond contaminé par l'anti-crénelage : on grignote 1 px
    alpha = ndi.binary_erosion(alpha > 0, iterations=1).astype(np.uint8) * 255
    return alpha

def to_art(box):
    sheet = Image.open(SHEET).convert('RGB')
    x0, y0, x1, y1 = box
    crop = sheet.crop((x0, y0, x1, y1))
    alpha = key_out(crop)
    w, h = crop.size[0] // DIV, crop.size[1] // DIV
    small = crop.resize((w, h), Image.BOX)
    a_small = Image.fromarray(alpha).resize((w, h), Image.BOX).point(lambda v: 255 if v > 127 else 0)
    q = small.quantize(NCOL, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
    out = q.convert('RGBA')
    out.putalpha(a_small)
    return out

def nine(img, size, sl, scale):
    """9-slice nearest : img (art px) -> size (px écran), marges sl en art px, échelle entière."""
    l, t, r, b = sl
    W, H = img.size
    w, h = size
    src = img.resize((W * scale, H * scale), Image.NEAREST)
    L, T, R, B = l * scale, t * scale, r * scale, b * scale
    SW, SH = src.size
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    xs = [(0, L, 0, L), (L, SW - R, L, w - R), (SW - R, SW, w - R, w)]
    ys = [(0, T, 0, T), (T, SH - B, T, h - B), (SH - B, SH, h - B, h)]
    for sy0, sy1, dy0, dy1 in ys:
        for sx0, sx1, dx0, dx1 in xs:
            if dx1 <= dx0 or dy1 <= dy0:
                continue
            part = src.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST)
            out.paste(part, (dx0, dy0))
    return out

def ring(img):
    """efface la cellule centrale (garde seulement le cadre)."""
    return img  # le cadre seul est obtenu en collant par-dessus et en reconstituant le centre ci-dessous

def paste_frame(cv, name, rect, cut, scale=2, cart=None):
    """colle le cadre `name` sur `rect` ; `cut` = marge (px écran) à conserver (centre non touché)."""
    x0, y0, x1, y1 = rect
    sl = SLICE[name]
    fr = nine(ARTS[name], (x1 - x0, y1 - y0), sl, scale)
    keep = Image.new('L', fr.size, 255)
    ImageDraw.Draw(keep).rectangle((cut[0], cut[1], fr.size[0] - 1 - cut[2], fr.size[1] - 1 - cut[3]), fill=0)
    mask = Image.composite(fr.getchannel('A'), Image.new('L', fr.size, 0), keep)
    cv.paste(fr, (x0, y0), mask)

def text(cv, xy, s, size=16, fill=(0xff, 0xf3, 0xdc), anchor='mm'):
    f = ImageFont.truetype(FONT, size)
    d = ImageDraw.Draw(cv)
    x, y = xy
    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1), (1, 1)):
        d.text((x + dx, y + dy), s, font=f, fill=INK, anchor=anchor)
    d.text(xy, s, font=f, fill=fill, anchor=anchor)

def tint_ribbon(img, rgb):
    """recolore le bandeau gris (pixels peu saturés, clairs) de la carte."""
    a = np.array(img).astype(float)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    grey = ((mx - mn) < 40) & (mx > 90) & (a[..., 3] > 0)
    grey[40:, :] = False
    lum = (0.3 * r + 0.59 * g + 0.11 * b) / 160.0
    for c in range(3):
        a[..., c] = np.where(grey, np.clip(lum * rgb[c], 0, 255), a[..., c])
    return Image.fromarray(a.astype(np.uint8))

ARTS = {}
def main():
    os.makedirs('decoupes', exist_ok=True)
    for n, box in BOXES.items():
        ARTS[n] = to_art(box)
        ARTS[n].save(f'decoupes/{n}.png')
    cv = Image.open(CAPTURE).convert('RGBA')
    S = 2
    # en-tête (bandeau fin = cadre « case »), colonnes latérales (panneau)
    paste_frame(cv, 'case', (12, 8, 1268, 72), (12, 12, 12, 12), S)
    ImageDraw.Draw(cv).rectangle((22, 26, 230, 58), fill=(0x1b, 0x20, 0x45))
    text(cv, (30, 41), 'MANOIR DES HAUKKE', 16, (0xff, 0xda, 0x83), 'lm')
    paste_frame(cv, 'panneau', (12, 76, 156, 486), (16, 16, 16, 16), S)
    paste_frame(cv, 'panneau', (1026, 76, 1268, 486), (16, 16, 16, 16), S)
    # bouton Prêt (normal) et boutons Relancer / Agrandir (normal), vente désactivée
    def button(state, rect, label, col=(0xff, 0xf3, 0xdc), size=16):
        x0, y0, x1, y1 = rect
        fr = nine(ARTS[state], (x1 - x0, y1 - y0), SLICE[state], S)
        cv.paste(fr, (x0, y0), fr)
        text(cv, ((x0 + x1) // 2, (y0 + y1) // 2 - 1), label, size, col)
    button('bouton-survol', (1034, 420, 1260, 488), 'Prêt', (0xff, 0xda, 0x83), 24)
    button('bouton-normal', (853, 491, 989, 539), 'Relancer (1)')
    button('bouton-normal', (999, 491, 1263, 539), "Agrandir l'avant-poste (2)")
    button('bouton-desactive', (1034, 342, 1260, 390), 'Glisse ici pour vendre', (0xb0, 0xa8, 0xc0))
    # cartes de l'étal : cadre + bandeau de rareté teinté
    cards = [(17, 'Thierry', (0xc8, 0xc8, 0xd0)), (268, 'Dagslys', (0x53, 0xe4, 0xbf)),
             (519, 'Haraald Féfroi', (0xc8, 0xc8, 0xd0)), (771, 'Haraald Féfroi', (0xc8, 0xc8, 0xd0)),
             (1022, 'Thierry', (0xc8, 0xc8, 0xd0))]
    for x, name, tint in cards:
        ARTS['carte'] = tint_ribbon(to_art(BOXES['carte']), tint)
        paste_frame(cv, 'carte', (x, 540, x + 242, 708), (20, 56, 20, 36), S)
        text(cv, (x + 121, 566), name, 16)
    # remise à zéro de la carte pour les autres usages
    ARTS['carte'] = to_art(BOXES['carte'])
    cv.convert('RGB').save('apercu-preparation-kit.png')

    # planche de contrôle des 9-slices : trois tailles par cadre
    sheet = Image.new('RGBA', (1280, 720), (0x1b, 0x10, 0x28, 255))
    x, y = 16, 16
    for n in ['panneau', 'modale', 'case', 'bouton-normal', 'bouton-survol', 'bouton-presse', 'bouton-desactive', 'carte', 'titre', 'barre-vie', 'barre-mana']:
        W, H = ARTS[n].size
        for k in (1.0, 1.7):
            size = (int(W * S * k) if n != 'carte' else int(W * S * k * 0.9), int(H * S * (1.3 if k > 1 else 1.0)))
            fr = nine(ARTS[n], size, SLICE[n], S)
            if x + fr.size[0] > 1264:
                x, y = 16, y + rowh + 12
                rowh = 0
            if 'rowh' not in dir():
                rowh = 0
            sheet.paste(fr, (x, y), fr)
            x += fr.size[0] + 12
            rowh = max(rowh, fr.size[1])
    sheet.convert('RGB').save('controle-9slice.png')
    for n in ARTS: print(n, ARTS[n].size, SLICE[n])

if __name__ == '__main__':
    rowh = 0
    main()
