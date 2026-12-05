# -*- coding: utf-8 -*-
"""
GLOWLINE - Play Store ekran goruntuleri (1080x1920, 9:16), Turkce + Ingilizce.

Her kare: ust baslik (beyaz satir + buyuk degrade satir), egik telefon
cercevesinde GERCEK oyun karesi, alt seritte ilerleme/kadro ikonlari,
arka planda oyunun nebula zemini ve suzulen kristaller.

Girdi : docs/art-preview/store/*.png   (Unity testi: AkimUiShotTests.Magaza_Kareleri)
Cikti : docs/store/screenshots/<dil>/0N_<ad>.png

Calistir: python tools/store/make_store_shots.py
"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SHOTS = os.environ.get("STORE_SHOTS") or os.path.join(ROOT, "docs", "art-preview", "store")
SPRITES = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Sprites")
BG = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Backgrounds", "bg_space_tile.png")
FONT_D = os.path.join(ROOT, "Assets", "_Project", "Art", "Fonts", "RussoOne-Regular.ttf")
FONT_B = os.path.join(ROOT, "Assets", "_Project", "Art", "Fonts", "ChakraPetch-Bold.ttf")
OUT = os.environ.get("STORE_OUT") or os.path.join(ROOT, "docs", "store", "screenshots")
W, H = 1080, 1920

MINT, CYAN, GOLD, PINK = (124, 255, 178), (46, 230, 255), (255, 196, 71), (255, 79, 216)

SLIDES = [
    dict(shot="savas", glow=CYAN, grad=(GOLD, (255, 236, 160)),
         tr=("SÜRÜYE KARŞI", "DAYAN!"), en=("SURVIVE THE", "SWARM!"),
         strip_tr="13 DÜŞMAN TÜRÜ", strip_en="13 ENEMY TYPES", arrows=False,
         items=[("enemy_kuf", "KÜF", "MOLD"), ("enemy_ari", "ARI", "WASP"), ("enemy_tirmik", "TIRMIK", "RAKER"),
                ("enemy_nisanci", "NİŞANCI", "SNIPER"), ("enemy_yelpaze", "YELPAZE", "FAN")]),
    dict(shot="silah", glow=GOLD, grad=(CYAN, MINT),
         tr=("SİLAHLARINI", "GÜÇLENDİR!"), en=("POWER UP YOUR", "WEAPONS!"),
         strip_tr="10 SİLAH · 10 EVRİM", strip_en="10 WEAPONS · 10 EVOLUTIONS", arrows=False,
         items=[("wicon_kivilcim", "KIVILCIM", "SPARK"), ("wicon_yorunge", "YÖRÜNGE", "ORBIT"),
                ("wicon_zincir", "ZİNCİR", "CHAIN"), ("wicon_fener", "FENER", "LANTERN"),
                ("wicon_tekillik", "TEKİLLİK", "SINGULARITY")]),
    dict(shot="boss", glow=(255, 90, 60), grad=((255, 120, 60), GOLD),
         tr=("DESTANSI", "BOSS SAVAŞLARI!"), en=("EPIC", "BOSS FIGHTS!"),
         strip_tr="4 DEV BOSS", strip_en="4 GIANT BOSSES", arrows=True,
         items=[("boss_salter", "ŞALTER", "BREAKER"), ("boss_koro", "KORO", "CHOIR"),
                ("boss_kralice", "KRALİÇE", "QUEEN"), ("boss_sifir", "SIFIR", "ZERO")]),
    dict(shot="araclar", glow=MINT, grad=(MINT, CYAN),
         tr=("ARACINI", "SEÇ!"), en=("PICK YOUR", "CRAFT!"),
         strip_tr="4 FARKLI OYUN TARZI", strip_en="4 UNIQUE PLAYSTYLES", arrows=False,
         items=[("craft_kivilcim", "KIVILCIM", "SPARK"), ("craft_halka", "HALKA", "HALO"),
                ("craft_iz", "İZ", "TRAIL"), ("craft_yanki", "YANKI", "ECHO")]),
    dict(shot="sefer", glow=PINK, grad=(GOLD, (255, 236, 160)),
         tr=("24 BÖLÜMLÜK", "SEFER!"), en=("24-LEVEL", "CAMPAIGN!"),
         strip_tr="4 BÖLGE · 72 YILDIZ", strip_en="4 REGIONS · 72 STARS", arrows=True,
         items=[("enemy_kuf", "DEVRE", "CIRCUIT"), ("enemy_tukuruk", "KANALLAR", "CANALS"),
                ("enemy_kulucka", "YUVA", "NEST"), ("boss_sifir", "ÇEKİRDEK", "CORE")]),
]

rng = random.Random(11)


def font(path, size):
    return ImageFont.truetype(path, size)


def sprite(name):
    return Image.open(os.path.join(SPRITES, name + ".png")).convert("RGBA")


def background(glow):
    tile = Image.open(BG).convert("RGB")
    bg = Image.new("RGB", (W, H))
    t = tile.resize((900, 900))
    for x in range(0, W, 900):
        for y in range(0, H, 900):
            bg.paste(t, (x, y))
    bg = Image.blend(bg, Image.new("RGB", (W, H), (6, 9, 22)), 0.35)
    # dikey karartma (ust ve alt daha koyu, baslik ve serit okunsun)
    grad = Image.new("L", (1, H))
    for y in range(H):
        v = y / H
        grad.putpixel((0, y), int(255 * (0.55 * (1 - math.sin(math.pi * v)) ** 1.4)))
    dark = Image.new("RGB", (W, H), (3, 5, 14))
    bg = Image.composite(dark, bg, grad.resize((W, H)))
    # telefonun arkasinda renkli isima
    g = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(g)
    d.ellipse([90, 560, 990, 1640], fill=glow + (120,))
    g = g.filter(ImageFilter.GaussianBlur(140))
    bg = bg.convert("RGBA")
    bg.alpha_composite(g)
    # isik huzmeleri (ustten)
    rays = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rays)
    for i in range(7):
        x = 120 + i * 150 + rng.randint(-40, 40)
        rd.polygon([(x, -50), (x + 60, -50), (x + 260, 900), (x + 120, 900)], fill=(170, 230, 255, 16))
    bg.alpha_composite(rays.filter(ImageFilter.GaussianBlur(18)))
    # yildiz parildamalari
    sd = ImageDraw.Draw(bg)
    for _ in range(160):
        x, y = rng.randint(0, W), rng.randint(0, H)
        r = rng.choice([1, 1, 1, 2, 2, 3])
        a = rng.randint(90, 230)
        sd.ellipse([x - r, y - r, x + r, y + r], fill=(220, 240, 255, a))
    return bg


def floaters(img, glow):
    """Suzulen kristaller ve soluk dusman siluetleri (ornekteki kabarciklarin karsiligi)."""
    xp = sprite("pick_xp")
    for _ in range(14):
        s = rng.randint(28, 70)
        k = xp.resize((s, s)).rotate(rng.randint(-30, 30), expand=True)
        a = k.split()[3].point(lambda v: int(v * rng.uniform(0.35, 0.8)))
        k.putalpha(a)
        x = rng.choice([rng.randint(10, 150), rng.randint(930, 1060)])
        y = rng.randint(420, 1500)
        img.alpha_composite(k, (x - s // 2, y - s // 2))
    for name, pos, size in (("enemy_mitoz", (40, 1180), 150), ("enemy_zirh", (930, 700), 170),
                            ("enemy_karanti", (960, 1350), 120)):
        e = sprite(name).resize((size, size)).filter(ImageFilter.GaussianBlur(2))
        a = e.split()[3].point(lambda v: int(v * 0.35))
        e.putalpha(a)
        img.alpha_composite(e, (pos[0] - size // 2, pos[1] - size // 2))


def text_layer(txt, fnt, fill, stroke=10, shadow=True, size=(W, 260)):
    """Kalin konturlu, golgeli, istenirse degrade dolgulu baslik satiri."""
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    bbox = d.textbbox((0, 0), txt, font=fnt, stroke_width=stroke)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    x = (size[0] - tw) // 2 - bbox[0]
    y = (size[1] - th) // 2 - bbox[1]
    if shadow:
        sh = Image.new("RGBA", size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).text((x + 8, y + 14), txt, font=fnt, fill=(0, 0, 0, 200), stroke_width=stroke,
                                stroke_fill=(0, 0, 0, 200))
        layer.alpha_composite(sh.filter(ImageFilter.GaussianBlur(6)))
    ImageDraw.Draw(layer).text((x, y), txt, font=fnt, fill=(10, 16, 40, 255), stroke_width=stroke,
                               stroke_fill=(10, 16, 40, 255))
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).text((x, y), txt, font=fnt, fill=255)
    if isinstance(fill, tuple) and isinstance(fill[0], tuple):
        top, bot = fill
        g = Image.new("RGBA", size)
        gd = ImageDraw.Draw(g)
        for yy in range(size[1]):
            t = min(1, max(0, (yy - y) / max(1, th)))
            col = tuple(int(bot[i] + (top[i] - bot[i]) * (1 - t)) for i in range(3))
            gd.line([(0, yy), (size[0], yy)], fill=col + (255,))
        # parlak ust yansima
        hl = Image.new("L", size, 0)
        ImageDraw.Draw(hl).rectangle([0, y, size[0], y + th * 0.42], fill=70)
        white = Image.new("RGBA", size, (255, 255, 255, 255))
        g = Image.composite(white, g, hl)
        layer.paste(g, (0, 0), mask)
    else:
        layer.paste(Image.new("RGBA", size, fill + (255,)), (0, 0), mask)
    return layer


def fit_font(txt, path, start, max_w, stroke):
    s = start
    while s > 40:
        f = font(path, s)
        b = ImageDraw.Draw(Image.new("L", (10, 10))).textbbox((0, 0), txt, font=f, stroke_width=stroke)
        if b[2] - b[0] <= max_w:
            return f
        s -= 4
    return font(path, s)


def phone(shot):
    """Telefon govdesi + ekran + kamera deligi. Ekran 700x1244."""
    sw, sh = 700, 1244
    bez = 22
    pw, ph = sw + bez * 2, sh + bez * 2
    body = Image.new("RGBA", (pw + 40, ph + 40), (0, 0, 0, 0))
    d = ImageDraw.Draw(body)
    d.rounded_rectangle([20, 20, 20 + pw, 20 + ph], radius=78, fill=(12, 16, 30, 255))
    d.rounded_rectangle([20, 20, 20 + pw, 20 + ph], radius=78, outline=(120, 150, 190, 255), width=5)
    d.rounded_rectangle([27, 27, 13 + pw, 13 + ph], radius=72, outline=(40, 52, 80, 255), width=3)
    scr = shot.resize((sw, sh), Image.LANCZOS)
    m = Image.new("L", (sw, sh), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, sw, sh], radius=58, fill=255)
    body.paste(scr, (20 + bez, 20 + bez), m)
    cx = 20 + pw // 2
    d.ellipse([cx - 11, 20 + bez + 14, cx + 11, 20 + bez + 36], fill=(5, 6, 10, 255))
    return body


def strip(img, items, caption, lang, arrows, accent):
    x0, y0, x1, y1 = 50, 1590, 1030, 1880
    panel = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(panel)
    d.rounded_rectangle([x0, y0, x1, y1], radius=46, fill=(10, 16, 38, 238))
    d.rounded_rectangle([x0, y0, x1, y1], radius=46, outline=accent + (255,), width=6)
    d.rounded_rectangle([x0 + 10, y0 + 10, x1 - 10, y1 - 10], radius=38, outline=(255, 255, 255, 40), width=2)
    img.alpha_composite(panel)
    # baslik cipi
    cf = font(FONT_D, 34)
    cw = ImageDraw.Draw(Image.new("L", (1, 1))).textlength(caption, font=cf)
    chip = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    cd = ImageDraw.Draw(chip)
    cx = W // 2
    cd.rounded_rectangle([cx - cw / 2 - 30, y0 - 30, cx + cw / 2 + 30, y0 + 30], radius=30, fill=accent + (255,))
    cd.text((cx - cw / 2, y0 - 22), caption, font=cf, fill=(10, 16, 38, 255))
    img.alpha_composite(chip)

    n = len(items)
    slot = (x1 - x0 - 40) / n
    lf = font(FONT_D, 30 if n <= 4 else 26)
    d = ImageDraw.Draw(img)
    for i, (spr, tr, en) in enumerate(items):
        cxi = int(x0 + 20 + slot * (i + 0.5))
        size = int(min(150, slot * 0.82) * (1 + 0.12 * i / max(1, n - 1)) if arrows else min(150, slot * 0.82))
        s = sprite(spr)
        s.thumbnail((size, size), Image.LANCZOS)
        glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(glow).ellipse([cxi - 70, y0 + 40, cxi + 70, y0 + 180], fill=accent + (70,))
        img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(22)))
        img.alpha_composite(s, (cxi - s.width // 2, y0 + 112 - s.height // 2))
        label = tr if lang == "tr" else en
        lw = d.textlength(label, font=lf)
        d.text((cxi - lw / 2, y0 + 200), label, font=lf, fill=accent, stroke_width=3, stroke_fill=(5, 8, 20))
        if arrows and i < n - 1:
            ax = int(x0 + 20 + slot * (i + 1))
            ay = y0 + 112
            d.polygon([(ax - 14, ay - 22), (ax + 14, ay), (ax - 14, ay + 22)], fill=GOLD)


def make(slide, lang, index):
    src = os.path.join(SHOTS, f"{slide['shot']}_{lang}.png")
    if not os.path.exists(src):
        print("  ATLANDI (kare yok):", src)
        return None
    shot = Image.open(src).convert("RGB")
    img = background(slide["glow"])
    floaters(img, slide["glow"])

    # telefon: hafif egik, golgeli
    ph = phone(shot)
    shadow = Image.new("RGBA", ph.size, (0, 0, 0, 0))
    shadow.paste((0, 0, 0, 170), (0, 0), ph.split()[3])
    shadow = shadow.filter(ImageFilter.GaussianBlur(26))
    angle = -4 if index % 2 == 0 else 4
    ph_r = ph.rotate(angle, resample=Image.BICUBIC, expand=True)
    sh_r = shadow.rotate(angle, resample=Image.BICUBIC, expand=True)
    px = (W - ph_r.width) // 2
    py = 470
    img.alpha_composite(sh_r, (px + 16, py + 30))
    img.alpha_composite(ph_r, (px, py))

    # baslik
    l1, l2 = slide[lang]
    f1 = fit_font(l1, FONT_D, 104, 960, 9)
    f2 = fit_font(l2, FONT_D, 170, 1000, 12)
    img.alpha_composite(text_layer(l1, f1, (255, 255, 255), stroke=9, size=(W, 200)), (0, 40))
    img.alpha_composite(text_layer(l2, f2, slide["grad"], stroke=12, size=(W, 250)), (0, 190))

    strip(img, slide["items"], slide["strip_" + lang], lang, slide["arrows"], slide["glow"] if slide["glow"] != (255, 90, 60) else GOLD)

    out_dir = os.path.join(OUT, lang)
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, f"0{index + 1}_{slide['shot']}.png")
    img.convert("RGB").save(path, optimize=True)
    return path


if __name__ == "__main__":
    for lang in ("tr", "en"):
        for i, sl in enumerate(SLIDES):
            p = make(sl, lang, i)
            if p:
                print("yazildi:", os.path.relpath(p, ROOT), f"{os.path.getsize(p) // 1024} KB")
