#!/usr/bin/env python3
"""Bande de flammes animées (4 images de 8x12) + halo, dans layers/ambiance/. Couleurs de la palette du salon."""
import os
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "layers", "ambiance"); os.makedirs(OUT, exist_ok=True)
OR, YE, PA = (255, 154, 60, 255), (255, 211, 107, 255), (255, 241, 184, 255)
# chaque image : liste de (y, x0, x1) pour le corps ; le coeur est plus étroit. Pointe qui oscille d'une image à l'autre.
SHAPES = [
    [(1, 4, 4), (2, 3, 4), (3, 3, 4), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
    [(0, 4, 4), (1, 3, 4), (2, 3, 4), (3, 3, 5), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
    [(1, 3, 3), (2, 3, 4), (3, 3, 4), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
    [(0, 3, 3), (1, 3, 4), (2, 3, 4), (3, 2, 4), (4, 2, 5), (5, 2, 5), (6, 2, 5), (7, 2, 5), (8, 3, 4)],
]
strip = Image.new("RGBA", (8 * 4, 12), (0, 0, 0, 0))
for i, shape in enumerate(SHAPES):
    f = Image.new("RGBA", (8, 12), (0, 0, 0, 0)); d = ImageDraw.Draw(f)
    for y, x0, x1 in shape:
        d.line([(x0, y + 1), (x1, y + 1)], fill=OR)
    for y, x0, x1 in shape[2:-1]:
        if x1 - x0 >= 1:
            d.line([(x0 + 1 if x1 - x0 > 2 else x0, y + 1), (x1 - 1 if x1 - x0 > 2 else x1, y + 1)], fill=YE)
    for y, x0, x1 in shape[-4:-1]:
        d.point((3, y + 1), fill=PA); d.point((4, y + 1), fill=PA)
    strip.alpha_composite(f, (i * 8, 0))
strip.save(os.path.join(OUT, "flamme-4x.png"))
# halo : disque doux de 32x32 en 4 niveaux d'alpha (additif ou normal), 3 teintes de la palette
halo = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(halo)
for r, a in ((15, 22), (11, 34), (7, 50), (3, 70)):
    d.ellipse([16 - r, 16 - r, 16 + r - 1, 16 + r - 1], fill=(255, 170, 70, a))
halo.save(os.path.join(OUT, "halo-flamme.png"))
# poussière : 3 grains (1x1, 2x1, 2x2) alpha pleine, la transparence est animée par le moteur
dust = Image.new("RGBA", (8, 2), (0, 0, 0, 0)); d = ImageDraw.Draw(dust)
c = (207, 228, 255, 255)
d.point((0, 0), fill=c); d.line([(2, 0), (3, 0)], fill=c); d.rectangle([5, 0, 6, 1], fill=c)
dust.save(os.path.join(OUT, "poussiere-3.png"))
print("ok")
