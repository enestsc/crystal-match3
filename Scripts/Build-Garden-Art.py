"""Original procedural greenhouse background. No remote artwork or fonts bundled."""
from pathlib import Path
from random import Random
import math
from PIL import Image, ImageDraw, ImageFilter

root = Path(__file__).resolve().parent.parent
out = root / 'Assets/Match3/Resources/GardenBackdrop.png'
out.parent.mkdir(parents=True, exist_ok=True)
w, h = 1600, 1338
im = Image.new('RGB', (w, h))
p = im.load()
for y in range(h):
    for x in range(w):
        halo = math.exp(-(((x - 1170) / 650) ** 2 + ((y - 290) / 520) ** 2))
        edge = min(1, min(x, w - x) / 300 + .25)
        p[x, y] = tuple(int(a + b * halo * edge) for a, b in ((8, 18), (20, 35), (28, 34)))
d = ImageDraw.Draw(im)
rng = Random(19)
for i in range(130):
    x, y = rng.randrange(w), rng.randrange(900)
    a = rng.randrange(35, 85)
    d.ellipse((x, y, x + 2, y + 2), fill=(a, a + 15, a + 8))
moon = Image.new('RGBA', im.size)
md = ImageDraw.Draw(moon)
for radius in range(150, 49, -1):
    a = int((1 - (radius - 50) / 100) ** 2 * 3)
    md.ellipse((1190 - radius, 195 - radius, 1190 + radius, 195 + radius), fill=(216, 230, 192, a))
md.ellipse((1143, 148, 1237, 242), fill=(209, 222, 193, 255))
md.ellipse((1160, 138, 1249, 229), fill=(31, 55, 55, 255))
im = Image.alpha_composite(im.convert('RGBA'), moon)
d = ImageDraw.Draw(im)
# Tall glasshouse arches, brass ribs and distant illuminated windows.
for cx in (130, 510, 890, 1270, 1650):
    for inset in (0, 13):
        box = (cx - 190 + inset, 120 + inset, cx + 190 - inset, 720 - inset)
        d.arc(box, 180, 360, fill=(54, 76, 71, 200), width=3 if inset == 0 else 1)
    d.line((cx - 190, 420, cx - 190, h), fill=(44, 64, 60, 255), width=5)
    d.line((cx + 190, 420, cx + 190, h), fill=(44, 64, 60, 255), width=5)
    d.line((cx, 120, cx, 1150), fill=(39, 59, 57, 255), width=2)
for y in (550, 890, 1150):
    d.line((0, y, w, y), fill=(42, 61, 58, 255), width=2)
# Layered botanical silhouettes: stems and paired long leaves.
for layer in range(3):
    foliage = Image.new('RGBA', im.size)
    f = ImageDraw.Draw(foliage)
    for side in (-1, 1):
        for plant in range(10):
            base_x = rng.randint(-160, 200) if side == -1 else rng.randint(w - 200, w + 160)
            base_y = rng.randint(1000, h + 180)
            reach = rng.randint(240, 570)
            lean = rng.randint(20, 140) * -side
            color = ((16, 40, 40, 220), (12, 33, 34, 245), (7, 24, 28, 255))[layer]
            f.line((base_x, base_y, base_x + lean, base_y - reach), fill=color, width=4 + layer)
            for step in range(2, 10):
                t = step / 10
                sx, sy = base_x + lean * t, base_y - reach * t
                for direction in (-1, 1):
                    length = (1 - t * .7) * rng.randint(70, 155)
                    tip = (sx + direction * length, sy - length * .55)
                    f.polygon(((sx, sy + 5), (sx + direction * length * .48, sy - length * .55), tip,
                               (sx + direction * length * .62, sy + length * .03)), fill=color)
    if layer == 0:
        foliage = foliage.filter(ImageFilter.GaussianBlur(2))
    im = Image.alpha_composite(im, foliage)
im.convert('RGB').save(out, optimize=True)
print(out)
