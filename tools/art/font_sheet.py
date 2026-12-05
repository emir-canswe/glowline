# -*- coding: utf-8 -*-
"""
Baslik yazi tipi adaylarini oyunun gercek metinleriyle yan yana cizer.
Kullanim: python tools/art/font_sheet.py <font_klasoru> <cikti.png>
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

src, out = sys.argv[1], sys.argv[2]
body = os.path.join(src, "ChakraPetch-Regular.ttf")

CANDIDATES = [
    ("A", "Russo One", "RussoOne-Regular.ttf"),
    ("B", "Black Ops One", "BlackOpsOne-Regular.ttf"),
    ("C", "Audiowide", "Audiowide-Regular.ttf"),
    ("D", "Chakra Petch Bold", "ChakraPetch-Bold.ttf"),
    ("E", "Michroma (şu anki)", "Michroma-Regular.ttf"),
]

W, ROW = 1080, 400
img = Image.new("RGB", (W, ROW * len(CANDIDATES) + 40), (8, 11, 22))
CYAN, MAG, WHITE, DIM = (60, 235, 255), (255, 70, 190), (236, 244, 255), (120, 140, 175)


def glow_text(base, xy, text, font, color, radius=10):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.text(xy, text, font=font, fill=color + (255,))
    blur = layer.filter(ImageFilter.GaussianBlur(radius))
    base.paste(blur, (0, 0), blur)
    base.paste(layer, (0, 0), layer)


small = ImageFont.truetype(body, 26)
for i, (key, name, file) in enumerate(CANDIDATES):
    y0 = 20 + i * ROW
    d = ImageDraw.Draw(img)
    d.rectangle([24, y0, W - 24, y0 + ROW - 24], outline=(40, 60, 95), width=2)
    d.text((44, y0 + 14), f"{key}  —  {name}", font=small, fill=DIM)

    f = os.path.join(src, file)
    title = ImageFont.truetype(f, 120)
    glow_text(img, (44, y0 + 50), "AKIM", title, CYAN, 14)

    btn = ImageFont.truetype(f, 44)
    d = ImageDraw.Draw(img)
    bx, by = 520, y0 + 70
    d.rectangle([bx, by, bx + 500, by + 90], outline=MAG, width=3)
    tw = d.textlength("SEFERE BAŞLA", font=btn)
    d.text((bx + (500 - tw) / 2, by + 18), "SEFERE BAŞLA", font=btn, fill=WHITE)

    hud = ImageFont.truetype(f, 40)
    d.text((44, y0 + 220), "SEVİYE 12   03:45   ÖLDÜRME 1.284", font=hud, fill=WHITE)
    d.text((44, y0 + 280), "GÜÇ ÇEKİRDEĞİ · ŞİMŞEK İĞNESİ", font=ImageFont.truetype(f, 34), fill=CYAN)
    d.text((44, y0 + 330), "Gövde metni (sabit): Kristalleri topla, çağı aş.", font=small, fill=DIM)

img.save(out)
print(out)
