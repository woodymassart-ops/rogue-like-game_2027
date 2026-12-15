"""Decoupe, detoure (fond magenta #FF00FF), recadre et exporte les planches Antigravity.

Usage depuis la racine du projet :
    py -3.13 docs/sources/art/antigravity/decouper_planches.py

Entrees (dans ce dossier) :
  - icones-effets-terrain.png : grille 5x4, 18 icones (11 effets durables + 7 terrains)
  - auron-marche-4dir.png     : grille 4x4, 4 directions (bas, gauche, droite, haut) x 4 images

Sorties :
  - Assets/_Project/Art/UI/Resources/Manor/Effects/*.png  (32x32, RGBA, fond transparent)
  - Assets/_Project/Art/UI/Resources/Manor/Terrain/*.png  (64x64, RGBA, fond transparent)
  - Assets/_Project/Art/Decor/Domaine/Resources/Domaine/Auron/{down,left,right,up}_{0..3}.png
    (80x72, RGBA, ancre pieds a (40, 71), echelle alignee sur auron_0.png)
"""

from collections import deque
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]

EFFECTS_OUT = ROOT / "Assets/_Project/Art/UI/Resources/Manor/Effects"
TERRAIN_OUT = ROOT / "Assets/_Project/Art/UI/Resources/Manor/Terrain"
AURON_OUT = ROOT / "Assets/_Project/Art/Decor/Domaine/Resources/Domaine/Auron"

# Ordre exact de la planche icones-effets-terrain.png (5 colonnes x 4 rangees, 18 icones).
ICON_SPECS = [
    ("effect", "poison"),
    ("effect", "burn"),
    ("effect", "corruption"),
    ("effect", "regeneration"),
    ("effect", "bleed"),
    ("effect", "haste"),
    ("effect", "slow"),
    ("effect", "mark"),
    ("effect", "soullink"),
    ("effect", "mute"),
    ("effect", "freeze"),
    ("terrain", "altar"),
    ("terrain", "thorns"),
    ("terrain", "mist"),
    ("terrain", "spring"),
    ("terrain", "frost"),
    ("terrain", "embers"),
    ("terrain", "rune"),
]

EFFECT_SIZE = 32
TERRAIN_SIZE = 64

# Ordre des rangees de auron-marche-4dir.png : bas, gauche, droite, haut.
DIRECTIONS = ["down", "left", "right", "up"]
# Toile commune pour les 16 images de marche d'Auron dans le Domaine :
# auron_0.png fait 68x63 (hauteur totale 63 px, corps 60 px).
# Dans la planche 4x4, Auron mesure 236 px de haut (corps 212 px) et jusqu'a 192 px de large.
# Avec une hauteur cible de 64 px (echelle ~0.271), la largeur max est ~52 px ;
# une toile 80x72 ancree au milieu des pieds (40, 71) loge les 4 directions sans decalage.
AURON_CANVAS = (80, 72)
AURON_ANCHOR = (40, 71)
AURON_TARGET_HEIGHT = 64


def is_seed_magenta(r: int, g: int, b: int) -> bool:
    """Magenta franc du fond (#FF00FF et tres proches voisins)."""
    return r >= 232 and b >= 232 and g <= 35 and abs(r - b) <= 22


def is_fringe_magenta(r: int, g: int, b: int) -> bool:
    """Liseret magenta anti-aliase au bord immediat du fond (1 a 2 px max)."""
    if g > 85:
        return False
    chroma = min(r, b) - g
    return r >= 155 and b >= 155 and abs(r - b) <= 32 and chroma >= 100


def remove_magenta(img: Image.Image) -> Image.Image:
    """Supprime le fond magenta franc puis ronge le liseret anti-aliase sur 2 px max."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    bg = [[False] * w for _ in range(h)]
    q = deque()

    # Graines : tout pixel magenta franc (gere le tour + les trous internes : ronces, chaines, jambes).
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0 or is_seed_magenta(r, g, b):
                bg[y][x] = True
                q.append((x, y, 0))

    # Propagation bornee (2 pixels max) dans le liseret magenta directement colle au fond,
    # sans jamais mordre dans les icones violettes (Lien d'ame, Corruption, Mutisme).
    while q:
        x, y, dist = q.popleft()
        if dist >= 2:
            continue
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx]:
                r, g, b, a = px[nx, ny]
                if is_fringe_magenta(r, g, b):
                    bg[ny][nx] = True
                    q.append((nx, ny, dist + 1))

    for y in range(h):
        for x in range(w):
            if bg[y][x]:
                px[x, y] = (0, 0, 0, 0)

    # Passe de despill ciblee sur les 2 rangees de pixels opaques au contact du fond
    # (elimine le halo rose des lueurs/etincelles sans toucher aux coeurs violets proteges par leur contour).
    dist_map = [[0 if bg[y][x] else 99 for x in range(w)] for y in range(h)]
    dq = deque((x, y) for y in range(h) for x in range(w) if bg[y][x])
    while dq:
        x, y = dq.popleft()
        d = dist_map[y][x]
        if d >= 3:
            continue
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and dist_map[ny][nx] > d + 1:
                dist_map[ny][nx] = d + 1
                dq.append((nx, ny))

    for y in range(h):
        for x in range(w):
            d = dist_map[y][x]
            if d == 0 or d > 3:
                continue
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            # Uniquement les melanges magenta/rose (r >= b - 15 et r,b au-dessus de g), jamais le violet (b >> r) ni le rouge pur (b faible).
            if r >= b - 15 and r > g + 35 and b > g + 35:
                spill = min(r, b) - g
                if d <= 2 and spill >= 80 and (r + b) > 310:
                    px[x, y] = (0, 0, 0, 0)
                elif d <= 2:
                    # Reduit le bleu/rouge venant du fond magenta sur les halos jaunes/verts/oranges.
                    if r > b + 20:
                        # Halo chaud (jaune/orange + magenta) : retirer surtout l'exces de bleu.
                        nb = max(0, b - int(spill * 0.9))
                        px[x, y] = (r, g, nb, 255)
                    else:
                        nr = max(0, r - int(spill * 0.8))
                        nb = max(0, b - int(spill * 0.8))
                        px[x, y] = (nr, g, nb, 255)

    return rgba


def crisp_resize(img: Image.Image, target_w: int, target_h: int) -> Image.Image:
    """Redimensionnement net : moyenne par zone en couleurs non-premultipliees puis alpha binaire."""
    w, h = img.size
    px = img.load()
    # Dilater les couleurs RGB des bords opaques dans les pixels transparents voisins
    # afin que le reechantillonnage BOX ne tire jamais vers le noir (0,0,0) sur le contour.
    padded = img.copy()
    ppx = padded.load()
    for _ in range(3):
        updates = []
        for y in range(h):
            for x in range(w):
                if ppx[x, y][3] == 0:
                    sr = sg = sb = cnt = 0
                    for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                        if 0 <= nx < w and 0 <= ny < h and ppx[nx, ny][3] > 0:
                            r, g, b, _ = ppx[nx, ny]
                            sr += r; sg += g; sb += b; cnt += 1
                    if cnt > 0:
                        updates.append((x, y, (sr // cnt, sg // cnt, sb // cnt, 1)))
        for x, y, col in updates:
            ppx[x, y] = col

    rgb_small = padded.convert("RGB").resize((target_w, target_h), Image.Resampling.BOX)
    alpha_small = img.getchannel("A").resize((target_w, target_h), Image.Resampling.BOX)
    out = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    rpx = rgb_small.load()
    apx = alpha_small.load()
    opx = out.load()
    for y in range(target_h):
        for x in range(target_w):
            if apx[x, y] >= 128:
                r, g, b = rpx[x, y]
                opx[x, y] = (r, g, b, 255)
            else:
                opx[x, y] = (0, 0, 0, 0)
    return out


def slice_icons() -> list[tuple[str, Path, Image.Image]]:
    sheet = Image.open(HERE / "icones-effets-terrain.png").convert("RGBA")
    cols, rows = 5, 4
    cw, ch = sheet.width / cols, sheet.height / rows

    EFFECTS_OUT.mkdir(parents=True, exist_ok=True)
    TERRAIN_OUT.mkdir(parents=True, exist_ok=True)

    exported = []
    for idx, (kind, name) in enumerate(ICON_SPECS):
        r, c = divmod(idx, cols)
        x0, y0 = int(round(c * cw)), int(round(r * ch))
        x1, y1 = int(round((c + 1) * cw)), int(round((r + 1) * ch))
        cell = remove_magenta(sheet.crop((x0, y0, x1, y1)))
        bbox = cell.getbbox()
        if bbox is None:
            raise RuntimeError(f"Icone vide : {kind}/{name} (cellule {r},{c})")
        cropped = cell.crop(bbox)

        target = EFFECT_SIZE if kind == "effect" else TERRAIN_SIZE
        # 1 px de marge de respiration (2 px pour 64x64) pour ne jamais coller aux bords.
        pad = 1 if target <= 32 else 2
        inner = target - 2 * pad
        scale = min(inner / cropped.width, inner / cropped.height)
        nw = max(1, int(round(cropped.width * scale)))
        nh = max(1, int(round(cropped.height * scale)))
        resized = crisp_resize(cropped, nw, nh)

        canvas = Image.new("RGBA", (target, target), (0, 0, 0, 0))
        ox = (target - nw) // 2
        oy = (target - nh) // 2
        canvas.paste(resized, (ox, oy))

        out_dir = EFFECTS_OUT if kind == "effect" else TERRAIN_OUT
        out_path = out_dir / f"{name}.png"
        canvas.save(out_path)
        exported.append((f"{kind}/{name}", out_path, canvas))
    return exported


def slice_auron_walk() -> list[tuple[str, Path, Image.Image]]:
    sheet = Image.open(HERE / "auron-marche-4dir.png").convert("RGBA")
    cols, rows = 4, 4
    cw, ch = sheet.width // cols, sheet.height // rows

    AURON_OUT.mkdir(parents=True, exist_ok=True)

    # Extraire les 16 frames detourees et calculer une echelle unique commune.
    raw_frames = []
    max_h = 0
    for r, direction in enumerate(DIRECTIONS):
        for c in range(cols):
            cell = remove_magenta(sheet.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)))
            bbox = cell.getbbox()
            if bbox is None:
                raise RuntimeError(f"Frame Auron vide : {direction}_{c}")
            cropped = cell.crop(bbox)
            max_h = max(max_h, cropped.height)
            raw_frames.append((direction, c, cropped))

    scale = AURON_TARGET_HEIGHT / max_h
    canvas_w, canvas_h = AURON_CANVAS
    anchor_x, anchor_y = AURON_ANCHOR

    exported = []
    for direction, c, cropped in raw_frames:
        nw = max(1, int(round(cropped.width * scale)))
        nh = max(1, int(round(cropped.height * scale)))
        resized = crisp_resize(cropped, nw, nh)

        # Recalculer la ligne de sol et le centre horizontal des pieds sur la frame redimensionnee.
        px = resized.load()
        bot = max(y for y in range(nh) for x in range(nw) if px[x, y][3] > 0)
        foot_xs = [x for y in range(max(0, bot - 4), bot + 1) for x in range(nw) if px[x, y][3] > 0]
        foot_cx = int(round((min(foot_xs) + max(foot_xs)) / 2.0))

        canvas = Image.new("RGBA", (canvas_w, canvas_h), (0, 0, 0, 0))
        paste_x = anchor_x - foot_cx
        paste_y = anchor_y - (bot + 1)
        if paste_x < 0 or paste_y < 0 or paste_x + nw > canvas_w or paste_y + nh > canvas_h:
            raise RuntimeError(
                f"Frame Auron {direction}_{c} depasse la toile {AURON_CANVAS} : "
                f"pos=({paste_x},{paste_y}), taille=({nw},{nh})"
            )
        canvas.paste(resized, (paste_x, paste_y))

        out_path = AURON_OUT / f"{direction}_{c}.png"
        canvas.save(out_path)
        exported.append((f"{direction}_{c}", out_path, canvas))
    return exported


def main() -> None:
    icons = slice_icons()
    walk = slice_auron_walk()
    print(f"Exporte {len(icons)} icones ({EFFECT_SIZE}x{EFFECT_SIZE} effets, {TERRAIN_SIZE}x{TERRAIN_SIZE} terrains).")
    print(f"Exporte {len(walk)} images de marche Auron ({AURON_CANVAS[0]}x{AURON_CANVAS[1]}, ancre {AURON_ANCHOR}).")


if __name__ == "__main__":
    main()
