"""Installe les sprites pixel art d'Agent Sprite Forge dans le jeu.

Pour chaque personnage qui a son master pixel (.forge/<id>/look/master.png, ou look3 pour Auron), remplace
Resources/PrototypeUnits/<id>_0..4.png par une seule image <id>_0.png (l'UI anime alors l'image par code).
Les élites reçoivent la même image, avec une couronne dorée en pixel art posée au-dessus de la tête.

Usage : py -3.13 docs/sources/art/forge-essai/integrate_sprites.py --dest <chemin vers Resources/PrototypeUnits>
"""
import argparse
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[4]
ELITES = ["guerrier", "archer", "slime", "petit-slime", "alchimiste", "spectre", "pion", "tour", "fou"]
CROWN = ["k.k.k.k.k", "kgkgkgkgk", "kgggggggk", "kgygygygk", "kkkkkkkkk"]
PAL = {"k": (27, 16, 40, 255), "g": (255, 200, 60, 255), "y": (255, 240, 170, 255)}

def master(uid):
    p = ROOT / ".forge" / uid / ("look3" if uid == "auron" else "look") / "master.png"
    return p if p.exists() else None

def crowned(im):
    box = im.getbbox(); pad = len(CROWN) + 1
    out = Image.new("RGBA", (im.width, im.height + pad), (0, 0, 0, 0)); out.paste(im, (0, pad))
    cx = (box[0] + box[2]) // 2 - len(CROWN[0]) // 2; top = box[1] + pad - len(CROWN) + 1
    for y, row in enumerate(CROWN):
        for x, c in enumerate(row):
            if c != ".": out.putpixel((cx + x, top + y), PAL[c])
    return out

def install(dest, uid, im):
    for f in list(dest.glob(f"{uid}_*.png")) + list(dest.glob(f"{uid}_*.png.meta")):
        stem = f.name.split(".")[0]
        if stem.rsplit("_", 1)[-1] != "0": f.unlink()
    im.save(dest / f"{uid}_0.png")

def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--dest", required=True); a = ap.parse_args()
    dest = Path(a.dest); done = []
    ids = sorted({p.name.rsplit("_", 1)[0] for p in dest.glob("*_0.png")} - {f"{e}-elite" for e in ELITES})
    for uid in ids:
        m = master(uid)
        if not m: continue
        im = Image.open(m).convert("RGBA"); install(dest, uid, im); done.append(uid)
        if uid in ELITES: install(dest, f"{uid}-elite", crowned(im)); done.append(f"{uid}-elite")
    print("installés :", ", ".join(done)); print("restent en ancien style :", ", ".join(i for i in ids if i not in done))

if __name__ == "__main__":
    main()
