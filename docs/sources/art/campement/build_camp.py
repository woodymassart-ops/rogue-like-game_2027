"""Campement-hub : découpe les accessoires (2x2 sur magenta), met le décor à 640x360, écrit les sprites et une maquette.
Usage depuis la racine du projet : py -3.13 docs/sources/art/campement/build_camp.py <dossier de sortie>
Entrées : .forge/campement/{plate,props1,props2}/generated.png (route locale Codex CLI, générées par IA)."""
import sys, json
from pathlib import Path
from PIL import Image
import numpy as np
ROOT = Path(__file__).resolve().parents[4]; F = ROOT / ".forge/campement"
OUT = Path(sys.argv[1]); OUT.mkdir(parents=True, exist_ok=True)
S = 640 / 1536  # même facteur que le décor
plate = Image.open(F / "plate/generated.png").convert("RGB")
top = (plate.height - 864) // 2 + 40
plate = plate.crop((0, top, 1536, top + 864)).resize((640, 360), Image.LANCZOS)
plate.save(OUT / "camp-fond.png")
NAMES = {(0, 0): "feu", (1, 0): "tente", (0, 1): "atelier", (1, 1): "chapelle"}
SCALE = {"feu": 0.19, "tente": 0.21, "atelier": 0.19, "chapelle": 0.19}
meta = {}
for lvl in (1, 2):
    im = Image.open(F / f"props{lvl}/generated.png").convert("RGB"); a = np.asarray(im).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    key = (r > 170) & (b > 170) & (g < 110) & (abs(r - b) < 90)
    rgba = np.dstack([a, np.where(key, 0, 255)]).astype(np.uint8)
    W, H = im.size
    for (cx, cy), name in NAMES.items():
        cell = rgba[cy * H // 2:(cy + 1) * H // 2, cx * W // 2:(cx + 1) * W // 2]
        ys, xs = np.nonzero(cell[..., 3]); cell = cell[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        spr = Image.fromarray(cell, "RGBA"); k = SCALE[name]
        spr = spr.resize((max(1, round(spr.width * k)), max(1, round(spr.height * k))), Image.LANCZOS)
        al = np.asarray(spr).copy(); al[..., 3] = np.where(al[..., 3] >= 128, 255, 0); spr = Image.fromarray(al, "RGBA")
        spr.save(OUT / f"camp-{name}-{lvl}.png"); meta[f"{name}-{lvl}"] = list(spr.size)
# Maquette : niveau 1 à gauche du sentier, démonstration du niveau 2 pour deux éléments
# Emplacements (pied au sol, x centre) : deux au fond, deux devant, le sentier passe entre eux.
SPOTS = {"atelier": (140, 228), "chapelle": (505, 226), "tente": (420, 300), "feu": (235, 304)}
meta["spots"] = SPOTS
for lvl, suffix in ((1, "-base"), (2, "")):
    mock = plate.convert("RGBA")
    for name in ("atelier", "chapelle", "feu", "tente"):
        x, gy = SPOTS[name]; spr = Image.open(OUT / f"camp-{name}-{lvl}.png")
        mock.alpha_composite(spr, (x - spr.width // 2, gy - spr.height))
    mock.resize((1280, 720), Image.NEAREST).save(ROOT / f"docs/sources/art/campement/maquette-campement{suffix}.png")
(OUT / "camp-sprites.json").write_text(json.dumps(meta, indent=1), encoding="utf-8")
print(meta)
