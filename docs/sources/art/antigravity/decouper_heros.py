"""Découpe #138 avec Pillow. Lancer depuis la racine du dépôt."""
from pathlib import Path
from uuid import uuid4

from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[3] / "Assets/_Project/Art/Sprites/Prototype/Resources/PrototypeUnits"


def export(name, image):
    path = OUT / f"{name}_0.png"
    image.save(path)
    meta = path.with_suffix(".png.meta")
    if not meta.exists():
        template = (OUT / "peikko_0.png.meta").read_text(encoding="utf-8")
        lines = [f"guid: {uuid4().hex}" if line.startswith("guid: ") else line
                 for line in template.replace("peikko_0", name + "_0").splitlines()]
        meta.write_text("\n".join(lines) + "\n", encoding="utf-8")


def cut(name, source, box):
    image = Image.open(HERE / source).convert("RGBA").crop(box)
    # Fond compressé et ombres violettes, y compris entre les pieds.
    for y in range(image.height):
        for x in range(image.width):
            r, g, b, a = image.getpixel((x, y))
            if a < 100 or min(r, b) > g + (16 if g < 80 else 34):
                image.putpixel((x, y), (0, 0, 0, 0))
    image = image.crop(image.getbbox())
    width = round(image.width * 64 / image.height)
    # Moyenne des couleurs opaques seulement, pour éviter les franges.
    out = Image.new("RGBA", (width, 64))
    for j in range(64):
        for i in range(width):
            xs = range(round(i * image.width / width), round((i+1) * image.width / width))
            ys = range(round(j * image.height / 64), round((j+1) * image.height / 64))
            pixels = [image.getpixel((x, y)) for x in xs for y in ys]
            solid = [p for p in pixels if p[3]]
            n, s = len(pixels), len(solid)
            if 4*s >= n:
                rgb = tuple(sum(p[c] for p in solid) // s for c in range(3))
                out.putpixel((i, j), (*rgb, 255 if 4*s >= 3*n else 255*s // n))
    export(name, out)


if __name__ == "__main__":
    cut("fab", "heros/fab.png", (0, 0, 237, 328))
    cut("lysanne", "heros-planche-1.png", (890, 215, 1115, 553))
    cut("yunnah", "yunnah-planche-1.png", (45, 190, 420, 640))
