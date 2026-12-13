#!/usr/bin/env python3
"""Peintures générées -> couches pixel hi-bit 640x360 d'une variante (bibliothèque, crypte) dans <scène>/layers/.

Même méthode que scene-salon/process_layers.py (recadrage 16:9 focus 0.5/0.3, plinthe à y = 117, palette de 32
couleurs propre au lieu, partagée par la plate, le premier plan et le lointain), sans les retouches propres au salon.

Usage : py process_variant.py <bibliotheque|crypte> [prise-plate] [prise-fore] [prise-far]
Lit ../scene-<nom>/variant.json et ../scene-<nom>/out/<prise>/... ; écrit layers/{fond-nuit,loin,mur,sol,premier-plan}.png.
"""
import json, os, shutil, subprocess, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
SK = os.path.join(ROOT, ".claude", "skills", "generate2dmap", "scripts")
sys.path.insert(0, SK)
import forge_hibit as fh  # noqa

name = sys.argv[1]
D = os.path.abspath(os.path.join(HERE, "..", "scene-" + name))
V = json.load(open(os.path.join(D, "variant.json"), encoding="utf-8"))
plate_p = sys.argv[2] if len(sys.argv) > 2 else V["sources"]["plate"]
fore_p = sys.argv[3] if len(sys.argv) > 3 else V["sources"]["fore"]
far_p = sys.argv[4] if len(sys.argv) > 4 else V["sources"]["far"]
RAW = os.path.join(D, "out", "raw")
FOCUS = (0.5, 0.3)
SIZE = (640, 360)
FILL = tuple(int(V["fill"].lstrip("#")[i:i + 2], 16) for i in (0, 2, 4))
BASE = 117


def src(p):
    return Image.open(os.path.join(D, p)).convert("RGB")


def magenta_mask(im):
    a = np.asarray(im).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    return (r > 170) & (b > 150) & (g < 110) & (abs(r - b) < 110) & (r - g > 90) & (b - g > 80)


def dilate(m, n=2):
    for _ in range(n):
        p = np.pad(m, 1)
        m = p[1:-1, 1:-1] | p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    return m


def warp_baseline(im, b):
    """Ramène la plinthe peinte (ligne y = b de l'image source) à y = 329, soit 117 sur la toile logique : le haut
    (mur) est écrasé verticalement, le sol est gardé tel quel (le bas est prolongé par sa dernière ligne)."""
    target = 329
    if b is None or abs(b - target) <= 1:
        return im
    a = im.crop((0, 0, im.width, b)).resize((im.width, target), Image.LANCZOS)
    floor = im.crop((0, b, im.width, im.height))
    out = Image.new("RGB", im.size)
    out.paste(a, (0, 0))
    out.paste(floor.crop((0, 0, im.width, im.height - target)), (0, target))
    return out


def crop_box(im):
    return fh.plate_crop(im.width, im.height, SIZE[0], SIZE[1], FOCUS[0], FOCUS[1])


def run_hibit(im, outname, palette=None, colors=32, focus=FOCUS):
    tmp = os.path.join(D, "out", outname + "-in.png")
    im.save(tmp)
    out = os.path.join(D, "out", outname)
    if os.path.exists(out):
        shutil.rmtree(out)
    cmd = [sys.executable, os.path.join(SK, "hibit_plate.py"), "plate", "--input", tmp, "--output-dir", out,
           "--size", "640x360", "--focus", "%s,%s" % focus, "--smooth", "1"]
    cmd += ["--palette", palette] if palette else ["--colors", str(colors)]
    r = subprocess.run(cmd, capture_output=True, text=True, env=dict(os.environ, PYTHONUTF8="1"))
    if r.returncode != 0:
        print(r.stdout[-400:], r.stderr[-400:])
    return out


def small_mask(mask, box):
    x0, y0, x1, y1 = box
    m = Image.fromarray((mask[y0:y1, x0:x1] * 255).astype(np.uint8)).resize(SIZE, Image.BOX)
    return np.asarray(m) > 127


def with_alpha(plate_png, key_mask):
    a = np.asarray(Image.open(plate_png).convert("RGB"))
    return Image.fromarray(np.dstack([a, np.where(key_mask, 0, 255).astype(np.uint8)]), "RGBA")


def extend(im, n):
    a = np.asarray(im)
    return Image.fromarray(np.pad(a, ((0, 0), (n, n), (0, 0)), mode="edge"), "RGBA")


def main():
    os.makedirs(RAW, exist_ok=True)
    layers = os.path.join(D, "layers")
    os.makedirs(layers, exist_ok=True)
    plate_src = warp_baseline(src(plate_p), V.get("baseline_src"))
    plate_src.save(os.path.join(D, "out", "plate-calee.png"))
    m = magenta_mask(plate_src)
    clean = np.asarray(plate_src).copy()
    clean[dilate(m, 3)] = FILL
    out = run_hibit(Image.fromarray(clean), "hibit-plate", colors=32)
    hole = small_mask(dilate(m, 1), crop_box(plate_src))
    mur = with_alpha(os.path.join(out, "plate.png"), hole)
    pal = os.path.join(out, "palette.json")
    extend(mur, 4).save(os.path.join(layers, "mur.png"))                          # 648x360, origine (-4, 0)
    sol = np.asarray(mur).copy()
    sol[:BASE, :, 3] = 0
    Image.fromarray(sol, "RGBA").crop((0, BASE, 640, 360)).save(os.path.join(layers, "sol.png"))  # 640x243, (0, 117)

    fore_src = src(fore_p)
    fm = dilate(magenta_mask(fore_src), 1)
    fclean = np.asarray(fore_src).copy()
    fclean[fm] = FILL
    fo = run_hibit(Image.fromarray(fclean), "hibit-fore", palette=pal)
    fore = with_alpha(os.path.join(fo, "plate.png"), small_mask(fm, crop_box(fore_src)))
    extend(fore, 12).save(os.path.join(layers, "premier-plan.png"))               # 664x360, origine (-12, 0)

    ff = (0.5, V.get("far_focus", 0.3))
    fa = run_hibit(src(far_p), "hibit-far", palette=pal, focus=ff)
    far = Image.open(os.path.join(fa, "plate.png")).convert("RGBA")
    far.save(os.path.join(D, "out", "loin-plein.png"))
    far.crop((220, 22, 420, 162)).save(os.path.join(layers, "loin.png"))          # 200x140, origine (220, 0)
    bg = tuple(int(V["fond"].lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
    Image.new("RGBA", (656, 376), bg).save(os.path.join(layers, "fond-nuit.png"))  # origine (-8, -8)
    print("ok", name)


if __name__ == "__main__":
    main()
