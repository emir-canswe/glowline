# -*- coding: utf-8 -*-
"""
AKIM - uzay zemini (izgaranin yerine).

Izgara cizgileri "teknik cizim kagidi" gibi duruyordu ve kullanici sevmedi.
Yerine iki DOSESEL (kenarlari birbirine kusursuz baglanan) katman:

  bg_space_tile.png  - opak: lacivert taban + yumusak nebula sisi + ince toz +
                       cok sayida soluk kucuk yildiz. Dunyaya sabit kayar.
  bg_stars_far.png   - saydam: seyrek, parlak, hafif haleli yildizlar.
                       Paralaksla YAVAS kayar -> derinlik ve hiz hissi.

Nebula, periyodik (sarmal) gurultuyle uretilir: frekanslar dokunun tam katlari
oldugu icin desen kenarda kesilmez. Renkler oyunun paletinden: camgobegi,
mor ve cok az yesil; oyuncu/dusman renklerini bastirmamak icin KARANLIK.

Calistir: python tools/art/gen_space_bg.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Backgrounds")
os.makedirs(OUT, exist_ok=True)

N = 1024
rng = np.random.default_rng(7)
yy, xx = np.mgrid[0:N, 0:N] / N  # 0..1


def periodic_noise(octaves, base_freq, persistence=0.55, seed=0):
    """
    Fraktal gurultu: beyaz gurultu frekans uzayinda 1/f^b ile suzulur.
    FFT dogasi geregi periyodik oldugu icin doku kusursuz dosenir.
    base_freq kucuk -> buyuk bulutlar. Cikti yaklasik -1..1.
    """
    r = np.random.default_rng(seed)
    white = r.standard_normal((N, N))
    fx = np.fft.fftfreq(N)[None, :] * N
    fy = np.fft.fftfreq(N)[:, None] * N
    f = np.sqrt(fx ** 2 + fy ** 2)
    f[0, 0] = 1.0
    beta = 1.0 + (1.0 - persistence) * 2.2
    filt = 1.0 / (f ** beta)
    filt *= np.exp(-(f / (base_freq * 2.0 ** octaves)) ** 2)   # en ince detayi kes
    filt[f < base_freq * 0.5] *= 0.25                           # tek dev leke olmasin
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * filt))
    out -= out.mean()
    return out / (np.abs(out).max() + 1e-9)


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- taban + nebula
base = np.array([7, 10, 24], dtype=float) / 255.0
img = np.ones((N, N, 3)) * base

n1 = periodic_noise(5, 2, seed=11)
n2 = periodic_noise(5, 3, seed=23)
n3 = periodic_noise(4, 4, seed=37)

cyan = np.array([0.10, 0.55, 0.75])
violet = np.array([0.42, 0.16, 0.62])
teal = np.array([0.10, 0.45, 0.38])

m1 = smooth(n1, -0.05, 0.65) ** 1.5 * 0.22
m2 = smooth(n2, 0.00, 0.70) ** 1.7 * 0.19
m3 = smooth(n3, 0.15, 0.80) ** 2.0 * 0.10

img += m1[..., None] * cyan + m2[..., None] * violet + m3[..., None] * teal

# ince toz: yuksek frekans, nebula olan yerde belirgin
dust = periodic_noise(3, 40, persistence=0.8, seed=51)
img += (smooth(dust, 0.0, 0.8) * (m1 + m2) * 0.55)[..., None] * np.array([0.6, 0.8, 1.0])

# karanlik damarlar: nebulanin icinde koyu yarikler
vein = np.abs(periodic_noise(4, 5, persistence=0.7, seed=63))
img *= (0.80 + 0.20 * smooth(vein, 0.02, 0.18))[..., None]


def stamp_star(canvas, alpha, x, y, radius, color, intensity, halo):
    """Dosenme icin kenardan tasan yildizi karsi kenara da basar."""
    r = int(np.ceil(radius * (4 if halo else 2))) + 1
    for ox in (-N, 0, N):
        for oy in (-N, 0, N):
            cx, cy = x + ox, y + oy
            x0, x1 = max(0, int(cx) - r), min(N, int(cx) + r + 1)
            y0, y1 = max(0, int(cy) - r), min(N, int(cy) + r + 1)
            if x0 >= x1 or y0 >= y1:
                continue
            gy, gx = np.mgrid[y0:y1, x0:x1]
            d2 = (gx - cx) ** 2 + (gy - cy) ** 2
            core = np.exp(-d2 / (2 * radius ** 2))
            v = core * intensity
            if halo:
                v += np.exp(-d2 / (2 * (radius * 3.2) ** 2)) * intensity * 0.18
                # ince capraz isin
                spike = (np.exp(-((gx - cx) ** 2) / 0.8) * np.exp(-np.abs(gy - cy) / (radius * 4))
                         + np.exp(-((gy - cy) ** 2) / 0.8) * np.exp(-np.abs(gx - cx) / (radius * 4)))
                v += spike * intensity * 0.35
            if alpha is None:
                canvas[y0:y1, x0:x1] += v[..., None] * color
            else:
                canvas[y0:y1, x0:x1] = np.maximum(canvas[y0:y1, x0:x1], v[..., None] * color)
                alpha[y0:y1, x0:x1] = np.maximum(alpha[y0:y1, x0:x1], np.clip(v, 0, 1))


# soluk kucuk yildizlar (opak katmanda)
palette = [np.array([0.75, 0.88, 1.0]), np.array([1.0, 0.95, 0.85]), np.array([0.70, 1.0, 0.92])]
for _ in range(900):
    x, y = rng.uniform(0, N, 2)
    c = palette[rng.integers(0, 3)]
    stamp_star(img, None, x, y, rng.uniform(0.45, 0.9), c, rng.uniform(0.10, 0.45), False)

img = np.clip(img, 0, 1)
Image.fromarray((img * 255).astype(np.uint8), "RGB").save(os.path.join(OUT, "bg_space_tile.png"))

# ---------------------------------------------------------------- uzak parlak yildizlar
far = np.zeros((N, N, 3))
alpha = np.zeros((N, N))
for _ in range(70):
    x, y = rng.uniform(0, N, 2)
    c = palette[rng.integers(0, 3)]
    big = rng.random() < 0.25
    stamp_star(far, alpha, x, y, rng.uniform(1.0, 1.8) if big else rng.uniform(0.7, 1.1),
               c, rng.uniform(0.7, 1.0), big)

rgba = np.dstack([np.clip(far / np.maximum(alpha[..., None], 1e-4), 0, 1), alpha])
Image.fromarray((rgba * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "bg_stars_far.png"))
print("yazildi:", OUT)
