"""Découpe la planche 4x4 d'icônes d'objets (fond magenta) en icônes pixel 32x32 (28 px utiles), alpha binaire, palette réduite.
Usage : py -3.13 slice_icons.py <planche.png> <dossier_sortie> [--preview <png>]"""
import sys, numpy as np
from PIL import Image

CELLS = ["fer", "lame", "eperon", "encensoir", "sablier", "razolnilas", "pion_duc", "slot_arme",
         "cotte", "targe", "reliquaire", "mantille", "cadran", "sceau", "orbe", "slot_parure"]
SIZE, INNER, OUTLINE = 32, 28, (27, 16, 40)


def icon(cell):
    a = np.asarray(cell.convert("RGB")).astype(np.int32)
    key = (a[..., 0] > 200) & (a[..., 1] < 90) & (a[..., 2] > 200)
    near = (a[..., 0] > 150) & (a[..., 2] > 150) & (a[..., 1] < 120) & (np.abs(a[..., 0] - a[..., 2]) < 70)
    alpha = np.where(key | near, 0, 255).astype(np.uint8)
    ys, xs = np.nonzero(alpha)
    rgba = np.dstack([a.astype(np.uint8), alpha])[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    im = Image.fromarray(rgba, "RGBA")
    s = INNER / max(im.size)
    w, h = max(1, round(im.width * s)), max(1, round(im.height * s))
    p = np.asarray(im).astype(np.float32); p[..., :3] *= p[..., 3:4] / 255
    small = np.asarray(Image.fromarray(p.astype(np.uint8), "RGBA").resize((w, h), Image.BOX)).astype(np.float32)
    al = small[..., 3]; rgb = np.where(al[..., None] > 0, small[..., :3] * 255 / np.maximum(al[..., None], 1), 0)
    out = np.dstack([np.clip(rgb, 0, 255), np.where(al >= 110, 255, 0)]).astype(np.uint8)
    q = Image.fromarray(out[..., :3]).quantize(16, method=Image.MEDIANCUT).convert("RGB")
    out = np.dstack([np.asarray(q), out[..., 3]])
    canvas = np.zeros((SIZE, SIZE, 4), np.uint8)
    ox, oy = (SIZE - w) // 2, (SIZE - h) // 2
    canvas[oy:oy + h, ox:ox + w] = out
    m = canvas[..., 3] > 0  # contour d'un pixel, couleur des sprites
    ring = np.zeros_like(m)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        ring |= np.roll(np.roll(m, dy, 0), dx, 1)
    ring &= ~m
    canvas[ring] = (*OUTLINE, 255)
    return Image.fromarray(canvas, "RGBA")


def main():
    sheet = Image.open(sys.argv[1]); out = sys.argv[2]
    import os; os.makedirs(out, exist_ok=True)
    cw, ch = sheet.width / 4, sheet.height / 4
    icons = []
    for i, name in enumerate(CELLS):
        r, c = divmod(i, 4)
        im = icon(sheet.crop((round(c * cw), round(r * ch), round((c + 1) * cw), round((r + 1) * ch))))
        im.save(f"{out}/{name}.png"); icons.append(im)
    if "--preview" in sys.argv:
        prev = Image.new("RGBA", (SIZE * 8 * 2, SIZE * 2 * 2 + 40), (40, 30, 60, 255))
        for i, im in enumerate(icons):
            prev.alpha_composite(im.resize((SIZE * 2, SIZE * 2), Image.NEAREST), ((i % 8) * SIZE * 2, (i // 8) * SIZE * 2))
            prev.alpha_composite(im, ((i % 16) * 34, SIZE * 4 + 4))
        prev.save(sys.argv[sys.argv.index("--preview") + 1])
    print(len(icons), "icônes")


if __name__ == "__main__":
    main()
