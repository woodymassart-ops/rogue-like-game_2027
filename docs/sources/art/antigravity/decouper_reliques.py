"""Decoupe, detoure (fond magenta #FF00FF), recadre et exporte la planche des 6 reliques du lot 1.

Usage depuis la racine du projet :
    py -3.13 docs/sources/art/antigravity/decouper_reliques.py

Entree (dans ce dossier) :
  - icones-reliques-1.png : grille 3x2, 6 icones de reliques d'expedition
    Ordre : Meche de suie, Balancier fou, Bourse du percepteur /
            Fiole felee, Sifflet de Gromvir, Miroir fendu

Sorties :
  - Assets/_Project/Art/UI/Resources/Manor/Relics/*.png (64x64, RGBA, fond transparent)
"""

from collections import deque
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
RELICS_OUT = ROOT / "Assets/_Project/Art/UI/Resources/Manor/Relics"

# Ordre exact de la planche icones-reliques-1.png (3 colonnes x 2 rangees).
RELIC_SPECS = [
    "soot_fuse",
    "mad_pendulum",
    "collector_purse",
    "cracked_vial",
    "gromvir_whistle",
    "split_mirror",
]

RELIC_SIZE = 64


def is_seed_magenta(r: int, g: int, b: int) -> bool:
    """Magenta franc du fond (#FF00FF et proches voisins)."""
    return r >= 220 and b >= 220 and g <= 50 and abs(r - b) <= 35


def is_magenta_halo(r: int, g: int, b: int) -> bool:
    """Pixel appartenant au fond ou a un halo anti-aliase teinte de magenta."""
    # Dominance simultanee du rouge et du bleu au-dessus du vert (signature du #FF00FF).
    chroma = min(r, b) - g
    if chroma >= 42:
        return True
    # Halo chaud (etincelle orange/jaune tres diluee dans le magenta) : rouge fort, bleu eleve, vert faible.
    if r >= 210 and b >= 145 and g <= 125 and (r + b - 2 * g) >= 150:
        return True
    # Halo froid (eclair cyan tres dilue dans le magenta) : bleu fort, rouge eleve, vert moyen/faible.
    if b >= 195 and r >= 150 and g <= 160 and (r + b - 2 * g) >= 120:
        return True
    return False


def remove_magenta(img: Image.Image) -> Image.Image:
    """Supprime le fond magenta et son halo anti-aliase, puis demixte le residu rose sur les bords."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    bg = [[False] * w for _ in range(h)]
    q = deque()

    # Graines : bords de la cellule + tout pixel magenta franc (gere les trous internes : anse, tiges, miroir).
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0 or is_seed_magenta(r, g, b):
                bg[y][x] = True
                q.append((x, y))

    # Propagation dans tout le halo magenta connecte au fond (aucune des 6 reliques n'est rose/violette).
    while q:
        x, y = q.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx]:
                r, g, b, a = px[nx, ny]
                if is_magenta_halo(r, g, b):
                    bg[ny][nx] = True
                    q.append((nx, ny))

    for y in range(h):
        for x in range(w):
            if bg[y][x]:
                px[x, y] = (0, 0, 0, 0)

    # Passe de despill sur tous les pixels restants contamines par le magenta (verre translucide, fumee, eclairs).
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            spill = min(r, b) - g
            if spill > 12:
                # Neutraliser l'exces magenta (r et b au-dessus de g) selon la teinte dominante.
                if r > b + 20:
                    # Teinte chaude (etincelle / or / cuivre) : retirer le bleu parasite.
                    nb = max(0, b - int(spill * 1.15))
                    px[x, y] = (r, g, nb, 255)
                elif b > r + 20:
                    # Teinte froide (eclair cyan / verre) : retirer le rouge parasite.
                    nr = max(0, r - int(spill * 1.15))
                    px[x, y] = (nr, g, b, 255)
                else:
                    # Neutre (fumee grise / verre clair / contour sombre) : ramener r et b vers g.
                    nr = max(g, r - int(spill * 0.95))
                    nb = max(g, b - int(spill * 0.95))
                    px[x, y] = (nr, g, nb, 255)

    # Supprimer les micro-ilots isoles (< 12 pixels) laisses par les halos d'etincelles/eclairs.
    visited = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if visited[y][x] or px[x, y][3] == 0:
                continue
            comp = []
            cq = deque([(x, y)])
            visited[y][x] = True
            while cq:
                cx, cy = cq.popleft()
                comp.append((cx, cy))
                for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                    if 0 <= nx < w and 0 <= ny < h and not visited[ny][nx] and px[nx, ny][3] > 0:
                        visited[ny][nx] = True
                        cq.append((nx, ny))
            if len(comp) < 12:
                for cx, cy in comp:
                    px[cx, cy] = (0, 0, 0, 0)

    return rgba


def crisp_resize(img: Image.Image, target_w: int, target_h: int) -> Image.Image:
    """Redimensionnement net : moyenne par zone en couleurs non-premultipliees puis alpha binaire."""
    w, h = img.size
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
                            sr += r
                            sg += g
                            sb += b
                            cnt += 1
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


def slice_relics() -> list[tuple[str, Path, Image.Image]]:
    sheet = Image.open(HERE / "icones-reliques-1.png").convert("RGBA")
    cols, rows = 3, 2
    cw, ch = sheet.width / cols, sheet.height / rows

    RELICS_OUT.mkdir(parents=True, exist_ok=True)

    exported = []
    for idx, name in enumerate(RELIC_SPECS):
        r, c = divmod(idx, cols)
        x0, y0 = int(round(c * cw)), int(round(r * ch))
        x1, y1 = int(round((c + 1) * cw)), int(round((r + 1) * ch))
        cell = remove_magenta(sheet.crop((x0, y0, x1, y1)))
        bbox = cell.getbbox()
        if bbox is None:
            raise RuntimeError(f"Icone relique vide : {name} (cellule {r},{c})")
        cropped = cell.crop(bbox)

        pad = 2
        inner = RELIC_SIZE - 2 * pad
        scale = min(inner / cropped.width, inner / cropped.height)
        nw = max(1, int(round(cropped.width * scale)))
        nh = max(1, int(round(cropped.height * scale)))
        resized = crisp_resize(cropped, nw, nh)

        canvas = Image.new("RGBA", (RELIC_SIZE, RELIC_SIZE), (0, 0, 0, 0))
        ox = (RELIC_SIZE - nw) // 2
        oy = (RELIC_SIZE - nh) // 2
        canvas.paste(resized, (ox, oy))

        out_path = RELICS_OUT / f"{name}.png"
        canvas.save(out_path)
        exported.append((name, out_path, canvas))
    return exported


def main() -> None:
    relics = slice_relics()
    print(f"Exporte {len(relics)} icones de reliques ({RELIC_SIZE}x{RELIC_SIZE}, RGBA) dans {RELICS_OUT}.")
    for name, path, _ in relics:
        print(f"  - {name}: {path.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
