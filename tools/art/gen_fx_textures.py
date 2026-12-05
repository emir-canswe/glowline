# -*- coding: utf-8 -*-
"""
AKIM - efekt dokulari (LineRenderer icin).

fx_beam_soft.png : isinin ENINE yumusak profili. LineRenderer dokuyu boyuna
                   (u) gerer, enine (v) bu profili kullanir: ortasi beyaz ve
                   dolu, kenara dogru gauss gibi soner. Duz renkli cizgi yerine
                   "isik" gibi gorunen isin bundan gelir.
fx_beam_core.png : ayni profilin cok dar ve sert hali (parlak cekirdek).

Calistir: python tools/art/gen_fx_textures.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Fx")
os.makedirs(OUT, exist_ok=True)

H, W = 128, 8
v = (np.arange(H) + 0.5) / H - 0.5          # -0.5 .. 0.5


def save(name, alpha):
    rgba = np.zeros((H, W, 4), dtype=np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = (np.clip(alpha, 0, 1) * 255).astype(np.uint8)[:, None]
    Image.fromarray(rgba, "RGBA").save(os.path.join(OUT, name))
    print("yazildi:", name)


soft = np.exp(-(v / 0.22) ** 2) * 0.85 + np.exp(-(v / 0.07) ** 2) * 0.15
save("fx_beam_soft.png", soft / soft.max())

core = np.clip(1.0 - (np.abs(v) / 0.32) ** 3, 0, 1)
save("fx_beam_core.png", core)

# ui_vignette.png: dusuk can uyarisi. Ortasi tamamen saydam, kenarlara dogru
# yumusak koyu-kirmizi. Beyaz yerine kirmizi cizilir ki Image.color ile
# sadece alfa oynatilsin. Sprite klasorune gider (UI'da Image olarak).
VS = 512
yy, xx = (np.mgrid[0:VS, 0:VS] + 0.5) / VS - 0.5
r = np.sqrt((xx / 0.5) ** 2 + (yy / 0.5) ** 2)          # 0 merkez, ~1 kenar ortasi
a = np.clip((r - 0.55) / 0.6, 0, 1) ** 1.6
rgba = np.zeros((VS, VS, 4), dtype=np.uint8)
rgba[..., 0] = 255
rgba[..., 1] = (40 * (1 - a)).astype(np.uint8)
rgba[..., 2] = (60 * (1 - a)).astype(np.uint8)
rgba[..., 3] = (a * 255).astype(np.uint8)
sprite_dir = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Sprites")
Image.fromarray(rgba, "RGBA").save(os.path.join(sprite_dir, "ui_vignette.png"))
print("yazildi: ui_vignette.png")
