"""Découpe sans interpolation, hors des cadres et des ornements d’angle."""
from pathlib import Path
from PIL import Image

source = Path(__file__).resolve().parent
destination = source.parents[3] / "Assets/_Project/Art/UI/Resources/Manor"
with Image.open(source / "scenes-evenements.png") as sheet:
    if sheet.size != (1344, 756):
        raise ValueError("Grille attendue de 1344 × 756 pixels")
    for index, kind in enumerate(("Mystery", "Rest", "Merchant", "Treasure")):
        x = 38 + index % 2 * 672
        y = 31 + index // 2 * 378
        sheet.crop((x, y, x + 596, y + 316)).save(destination / f"Scene{kind}.png")
