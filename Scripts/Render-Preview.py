"""Artwork/layout reference using the actual C# gem pixels, not a Unity capture.

Run through Export-Preview.ps1. Pillow is optional tooling for this reference only;
the game itself has no Python or Pillow dependency.
"""
import base64
import json
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

data = json.load(sys.stdin)
root = Path(__file__).resolve().parent.parent
out = root / "Docs" / "Preview" / "ArtPreview.png"
out.parent.mkdir(parents=True, exist_ok=True)
image = Image.new("RGB", (1100, 964), '#09161d')
backdrop = Image.open(root / 'Assets/Match3/Resources/GardenBackdrop.png').convert('RGB')
image.paste(backdrop.resize((1100, 920), Image.Resampling.LANCZOS), (0, 0))
draw = ImageDraw.Draw(image)
mint, muted, panel = "#e5c688", "#aec1bb", "#12262c"
fonts = Path("C:/Windows/Fonts")


def font(size, bold=False):
    path = fonts / ("segoeuib.ttf" if bold else "segoeui.ttf")
    return ImageFont.truetype(str(path), size) if path.exists() else ImageFont.load_default(size=size)


def label(x, y, value, size=15, color=muted, bold=False):
    draw.text((x, y), value, fill=color, font=font(size, bold))


def rounded(x, y, w, h, color, radius=16):
    draw.rounded_rectangle((x, y, x + w, y + h), radius, fill=color)


def center(x, y, w, h, value, size, color, bold=True):
    draw.text((x + w / 2, y + h / 2), value, font=font(size, bold), fill=color, anchor="mm")


gems = [Image.frombytes("RGBA", (96, 96), base64.b64decode(value)) for value in data["gems"]]


def gem(x, y, kind, size=62):
    sprite = gems[kind % 5].resize((size, size), Image.Resampling.LANCZOS)
    shadow = Image.new("RGBA", sprite.size, (0, 0, 0, 0))
    shadow.putalpha(sprite.getchannel("A").point(lambda a: int(a * .28)))
    image.paste(shadow, (x + 1, y + 5), shadow)
    image.paste(sprite, (x, y), sprite)
    if kind >= 5:
        for stripe in (-1, 0, 1):
            if kind < 10:
                draw.line((x + size * .22, y + size * (.5 + stripe * .1), x + size * .78, y + size * (.5 + stripe * .1)), fill='#fff2bf', width=2)
            else:
                draw.line((x + size * (.5 + stripe * .1), y + size * .22, x + size * (.5 + stripe * .1), y + size * .78), fill='#fff2bf', width=2)


for i in range(28):
    x, y = (i * 173 + 43) % 1080, (i * 97 + 19) % 910
    draw.ellipse((x, y, x + 2, y + 2), fill="#355d62")
label(64, 28, "PRIZMA ATELIER   /   BİR KRİSTAL BULMACASI", 12, mint, True)
display = fonts / 'georgia.ttf'
draw.text((60, 65), 'Prizma Bahçesi', fill='#f4ebd6', font=ImageFont.truetype(str(display), 47) if display.exists() else font(47))
rounded(900, 62, 140, 48, '#283b50', 12)
center(900, 62, 140, 48, 'Mola / Ayar', 17, 'white')
for i, name in enumerate(('01  Ayışığı Serası', '02  Kilitli bahçe', '03  Kilitli bahçe')):
    rounded(60 + i * 328, 151, 316, 45, mint if i == 0 else '#1c3139', 12)
    center(60 + i * 328, 151, 316, 45, name, 17, '#09161d' if i == 0 else muted)
label(66, 211, "AYIŞIĞI SERASI", 12, mint, True)
label(445, 211, "4 EŞLEŞME → ÇİZGİ", 12, mint, True)
rounded(60, 248, 600, 600, "#0b1728", 24)
rounded(60, 238, 600, 600, "#334b5b", 24)
rounded(62, 240, 596, 596, panel, 22)
for row in range(8):
    for x in range(8):
        left, top = 84 + x * 70, 262 + row * 70
        rounded(left, top, 62, 62, "#1b2b3f" if (x + 7 - row) % 2 == 0 else "#1e2f43", 12)
        gem(left, top, data["tiles"][row * 8 + x])
rounded(700, 238, 340, 600, panel, 24)
label(726, 263, "BÖLÜM 01  /  HEDEFİN", 12, mint, True)
rounded(724, 312, 292, 226, "#1d3539", 18)
gem(743, 331, 2, 64)
label(821, 338, "Zümrüt topla", 19, "white")
label(822, 368, "Yeşil sekizgenler")
label(743, 408, f"{min(data['collected'], data['target'])} / {data['target']}", 53, "white", True)
rounded(746, 493, 246, 10, "#0c1425", 5)
if data['collected']:
    rounded(746, 493, int(246 * min(1, data['collected'] / data['target'])), 10, '#59e3b0', 5)
label(728, 569, "KALAN HAMLE", 12, mint, True)
label(725, 596, str(data['moves']).zfill(2), 53, "white", True)
label(858, 589, 'PUAN', 12, mint, True)
center(855, 615, 155, 44, f"{data['score']:,}", 28, 'white')
label(728, 677, 'REKOR   0')
label(728, 708, 'Dörtlü eşleştir → çizgi kristali', 12, mint, True)
rounded(724, 758, 132, 52, "#101b2b", 12)
rounded(868, 758, 148, 52, "#101b2b", 12)
rounded(724, 754, 132, 52, "#283b50", 12)
rounded(868, 754, 148, 52, mint, 12)
center(724, 754, 132, 52, "İpucu", 17, "white")
center(868, 754, 148, 52, "Yeniden", 17, "#09161d")
label(68, 866, "Sıradaki zinciri sen başlat.", 19, "white")
draw.rectangle((0, 920, 1100, 964), fill="#0c1425")
center(0, 920, 1100, 44, "ARTWORK / LAYOUT REFERENCE  ·  ACTUAL C# GEM PIXELS  ·  NOT A UNITY CAPTURE", 11, muted, False)
image.save(out)
print(out)
