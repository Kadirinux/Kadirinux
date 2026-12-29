"""Kareleri yan yana tek görselde toplar: python sheet.py <klasör> <çıktı> [ad parçası...]"""
import pathlib
import sys

from PIL import Image

names = sys.argv[3:]
files = sorted(p for p in pathlib.Path(sys.argv[1]).glob("*.png") if not names or any(n in p.name for n in names))
images = [Image.open(f).convert("RGB") for f in files]
sheet = Image.new("RGB", (sum(i.width + 10 for i in images), max(i.height for i in images)), "white")
x = 0
for image in images:
    sheet.paste(image, (x, 0))
    x += image.width + 10
sheet.save(sys.argv[2])
