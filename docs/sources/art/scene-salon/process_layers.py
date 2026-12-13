#!/usr/bin/env python3
"""Peintures générées -> couches pixel hi-bit 640x360 dans layers/.

Usage : py process_layers.py        (lit out/prise-2/plate, out/prise-fore/p1, out/prise-far/p1)
  - mur.png     : plate hi-bit (mur + sol), l'ouverture magenta de la porte devient transparente
  - sol.png     : le plate à partir de la plinthe (haut transparent), pour une parallaxe à part
  - loin.png    : couloir lointain vu par la porte (même palette), 200x130, à poser en (220, 0)
  - premier-plan.png : piliers, rideaux, candélabres, cantonnière (RGBA), même palette
La peinture est recadrée en 16:9 avec focus (0.5, 0.3) : plinthe à y = 117 sur la toile logique.
"""
import json, os, shutil, subprocess, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
SK = os.path.join(ROOT, ".claude", "skills", "generate2dmap", "scripts")
sys.path.insert(0, SK)
import forge_hibit as fh  # noqa

RAW = os.path.join(HERE, "out", "raw")
FOCUS = (0.5, 0.3)
SIZE = (640, 360)
FILL = (42, 26, 61)  # #2a1a3d, remplace le magenta avant la quantification


def src(path):
    return Image.open(os.path.join(HERE, path)).convert("RGB")


def magenta_mask(im, tol=60):
    a = np.asarray(im).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > 170) & (b > 150) & (g < 110) & (abs(r - b) < 110) & (r - g > 90) & (b - g > 80)


def dilate(m, n=2):
    for _ in range(n):
        p = np.pad(m, 1)
        m = p[1:-1, 1:-1] | p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    return m


def crop_box(im):
    return fh.plate_crop(im.width, im.height, SIZE[0], SIZE[1], FOCUS[0], FOCUS[1])


def run_hibit(im, outname, palette=None, colors=32):
    tmp = os.path.join(HERE, "out", outname + "-in.png")
    im.save(tmp)
    out = os.path.join(HERE, "out", outname)
    if os.path.exists(out):
        shutil.rmtree(out)
    cmd = [sys.executable, os.path.join(SK, "hibit_plate.py"), "plate", "--input", tmp, "--output-dir", out,
           "--size", "640x360", "--focus", "%s,%s" % FOCUS, "--smooth", "1"]
    cmd += ["--palette", palette] if palette else ["--colors", str(colors)]
    r = subprocess.run(cmd, capture_output=True, text=True, env=dict(os.environ, PYTHONUTF8="1"))
    if r.returncode not in (0,):
        print(r.stdout[-400:], r.stderr[-400:])
    return out


def small_mask(mask, box):
    x0, y0, x1, y1 = box
    m = Image.fromarray((mask[y0:y1, x0:x1] * 255).astype(np.uint8))
    m = m.resize(SIZE, Image.BOX)
    return np.asarray(m) > 127


def with_alpha(plate_png, alpha_mask):
    a = np.asarray(Image.open(plate_png).convert("RGB"))
    out = np.dstack([a, np.where(alpha_mask, 0, 255).astype(np.uint8)])
    return Image.fromarray(out, "RGBA")


def extend(im, n):
    """Surépaisseur horizontale : répète la colonne de bord (marge de parallaxe)."""
    a = np.asarray(im)
    pad = np.pad(a, ((0, 0), (n, n), (0, 0)), mode="edge")
    return Image.fromarray(pad, "RGBA")


def export_layers(base):
    """Couches livrées dans layers/ (origine = coin haut-gauche sur la toile logique 640x360)."""
    out = os.path.join(HERE, "layers")
    os.makedirs(out, exist_ok=True)
    mur = Image.open(os.path.join(RAW, "mur.png")).convert("RGBA")
    extend(mur, 4).save(os.path.join(out, "mur.png"))                       # 648x360, origine (-4, 0)
    sol = Image.open(os.path.join(RAW, "sol.png")).convert("RGBA").crop((0, base, 640, 360))
    sol.save(os.path.join(out, "sol.png"))                                   # 640x243, origine (0, 117)
    fore = Image.open(os.path.join(RAW, "premier-plan.png")).convert("RGBA")
    extend(fore, 12).save(os.path.join(out, "premier-plan.png"))            # 664x360, origine (-12, 0)
    far = Image.open(os.path.join(HERE, "out", "loin-plein.png")).convert("RGBA")
    far.crop((220, 22, 420, 162)).save(os.path.join(out, "loin.png"))        # 200x140, origine (220, 0)
    Image.new("RGBA", (656, 376), (27, 16, 40, 255)).save(os.path.join(out, "fond-nuit.png"))  # origine (-8, -8)


def main():
    os.makedirs(RAW, exist_ok=True)
    plate_src = src(sys.argv[1] if len(sys.argv) > 1 else "out/prise-2/plate/generated.png")
    m = magenta_mask(plate_src)
    clean = np.asarray(plate_src).copy()
    clean[dilate(m, 3)] = FILL
    out = run_hibit(Image.fromarray(clean), "hibit-plate", colors=32)
    box = crop_box(plate_src)
    hole = small_mask(dilate(m, 1), box)
    mur = with_alpha(os.path.join(out, "plate.png"), hole)
    # retouche : la fenêtre à la lune (x 44-86) est cachée par le pilier du premier plan ; on l'échange avec sa voisine
    # (x 90-132) pour que la lune reste visible, au-dessus du pilier
    a_box, b_box = (44, 0, 86, 92), (90, 0, 132, 92)
    ca, cb = mur.crop(a_box), mur.crop(b_box)
    mur.paste(cb, a_box[:2])
    mur.paste(ca, b_box[:2])
    mur.save(os.path.join(RAW, "mur.png"))
    pal = os.path.join(out, "palette.json")
    # plinthe : première ligne (de haut en bas, sous la porte) où le bois du lambris cède au parquet
    plate = np.asarray(Image.open(os.path.join(out, "plate.png")).convert("RGB")).astype(int)
    col = plate[:, 40:200].mean(axis=1)
    diff = np.abs(np.diff(col.sum(axis=1)))
    base = 117
    print("plinthe détectée à y =", base)
    sol = np.asarray(mur).copy()
    sol[:base, :, 3] = 0
    Image.fromarray(sol, "RGBA").save(os.path.join(RAW, "sol.png"))

    # premier plan
    fore_src = src("out/prise-fore/p1/generated.png")
    fm = magenta_mask(fore_src, 60)
    fm = dilate(fm, 1)
    fclean = np.asarray(fore_src).copy()
    fclean[fm] = FILL
    fo = run_hibit(Image.fromarray(fclean), "hibit-fore", palette=pal)
    falpha = small_mask(fm, crop_box(fore_src))   # True = clé (transparent)
    with_alpha(os.path.join(fo, "plate.png"), falpha).save(os.path.join(RAW, "premier-plan.png"))

    # lointain
    far_src = src("out/prise-far/p1/generated.png")
    fa = run_hibit(far_src, "hibit-far", palette=pal)
    far = Image.open(os.path.join(fa, "plate.png")).convert("RGBA")
    far.save(os.path.join(HERE, "out", "loin-plein.png"))
    export_layers(base)
    print("ok", base)


if __name__ == "__main__":
    main()
