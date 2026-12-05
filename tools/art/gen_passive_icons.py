# AKIM - pasif yukseltme karti ikonlari.
# Ortak stil: arkada yumusak parlama, gliflerde beyaz -> vurgu rengi -> koyu gecis,
# sol-ust kenarda rim light, koyu ic cizgiler. Hepsi 128x128 tuval.
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "art-source", "svg")
os.makedirs(OUT, exist_ok=True)


def wrap(name, accent, glow, body, extra_defs=""):
    return f"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / Pasif ikon : {name} -->
<defs>
  <linearGradient id="g" x1="0.2" y1="0" x2="0.8" y2="1">
    <stop offset="0" stop-color="#FFFFFF"/>
    <stop offset="0.3" stop-color="{accent}"/>
    <stop offset="1" stop-color="{glow}"/>
  </linearGradient>
  <radialGradient id="halo" cx="0.5" cy="0.5" r="0.5">
    <stop offset="0" stop-color="{accent}" stop-opacity="0.55"/>
    <stop offset="1" stop-color="{accent}" stop-opacity="0"/>
  </radialGradient>
  <filter id="s" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="4"/></filter>
{extra_defs}</defs>
<circle cx="64" cy="64" r="60" fill="url(#halo)"/>
{body}
</svg>"""


S = {}

# --- OFKE : hasar / kirik pala ---
S["picon_ofke"] = wrap("Ofke", "#FF3B6B", "#4A0A1E", """
<path d="M86,16 L104,34 L52,100 L30,104 L34,82 Z" fill="url(#g)"/>
<path d="M86,16 L104,34" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3" fill="none"/>
<path d="M34,82 L52,100" stroke="#2A0610" stroke-opacity="0.8" stroke-width="3" fill="none"/>
<path d="M80,26 L46,80" stroke="#2A0610" stroke-opacity="0.55" stroke-width="3" fill="none"/>
<g stroke="#FF8FAC" stroke-width="4" stroke-linecap="round" opacity="0.9">
  <path d="M24,40 L10,28"/><path d="M40,26 L34,10"/><path d="M110,70 L124,78"/>
</g>""")

# --- TETIK : atis hizi / cift ok ---
S["picon_tetik"] = wrap("Tetik", "#FFE066", "#7A5A08", """
<path d="M26,18 L70,64 L26,110 L26,82 L48,64 L26,46 Z" fill="url(#g)"/>
<path d="M62,18 L106,64 L62,110 L62,82 L84,64 L62,46 Z" fill="url(#g)" opacity="0.92"/>
<path d="M26,18 L70,64" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3" fill="none"/>
<path d="M62,18 L106,64" stroke="#FFFFFF" stroke-opacity="0.6" stroke-width="3" fill="none"/>
<path d="M26,110 L48,64" stroke="#3A2A04" stroke-opacity="0.6" stroke-width="2.6" fill="none"/>""")

# --- KOSU : hareket hizi / hiz cizgileri ---
S["picon_kosu"] = wrap("Kosu", "#7CFFB2", "#0E5A3A", """
<path d="M96,22 L112,64 L96,106 L58,88 L72,64 L58,40 Z" fill="url(#g)"/>
<path d="M96,22 L112,64" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3" fill="none"/>
<path d="M58,40 L72,64 L58,88" stroke="#07301F" stroke-opacity="0.65" stroke-width="3" fill="none"/>
<g stroke="#C9FFE2" stroke-linecap="round" opacity="0.9">
  <path d="M44,38 L14,38" stroke-width="7"/>
  <path d="M36,64 L8,64" stroke-width="7"/>
  <path d="M44,90 L16,90" stroke-width="7"/>
</g>""")

# --- OZ : max can / cekirdek kalp ---
S["picon_oz"] = wrap("Oz", "#7CFFB2", "#0E5A3A", """
<path d="M64,108 C28,82 14,62 22,44 C30,28 52,30 64,46 C76,30 98,28 106,44 C114,62 100,82 64,108 Z" fill="url(#g)"/>
<path d="M64,46 C52,30 30,28 22,44" stroke="#FFFFFF" stroke-opacity="0.85" stroke-width="3.4" fill="none"/>
<path d="M64,96 C36,76 24,60 29,47" stroke="#07301F" stroke-opacity="0.45" stroke-width="3" fill="none"/>
<circle cx="64" cy="62" r="15" fill="#FFFFFF" filter="url(#s)" opacity="0.85"/>
<circle cx="64" cy="62" r="8" fill="#FFFFFF"/>""")

# --- ZIRH : duz hasar azaltma / plaka kalkan ---
S["picon_zirh"] = wrap("Zirh", "#9BD4FF", "#13293E", """
<path d="M64,12 L108,30 L104,72 C100,94 84,108 64,116 C44,108 28,94 24,72 L20,30 Z" fill="url(#g)"/>
<path d="M64,12 L20,30 L24,72" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3.4" fill="none"/>
<path d="M64,26 L94,38 L91,70 C88,86 78,96 64,102 Z" fill="#0E2436" opacity="0.5"/>
<g stroke="#0C1E2E" stroke-opacity="0.7" stroke-width="3" fill="none">
  <path d="M24,56 L104,56"/><path d="M64,12 L64,116"/>
</g>
<g fill="#E4F4FF" opacity="0.8">
  <circle cx="40" cy="40" r="4"/><circle cx="88" cy="40" r="4"/>
  <circle cx="42" cy="80" r="4"/><circle cx="86" cy="80" r="4"/>
</g>""")

# --- MIKNATIS : toplama yaricapi ---
S["picon_miknatis"] = wrap("Miknatis", "#2EE6FF", "#0E4A66", """
<path d="M26,96 L26,56 C26,34 46,18 64,18 C82,18 102,34 102,56 L102,96 L78,96 L78,56 C78,46 72,40 64,40 C56,40 50,46 50,56 L50,96 Z" fill="url(#g)"/>
<path d="M26,96 L26,56 C26,34 46,18 64,18" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3.4" fill="none"/>
<rect x="24" y="92" width="28" height="18" rx="4" fill="#FF3B6B"/>
<rect x="76" y="92" width="28" height="18" rx="4" fill="#E6F2FF"/>
<g fill="#CFF8FF" opacity="0.85">
  <circle cx="110" cy="30" r="4"/><circle cx="18" cy="34" r="3.4"/><circle cx="64" cy="8" r="3.4"/>
</g>""")

# --- SANS : kritik sansi / yildiz ---
S["picon_sans"] = wrap("Sans", "#FFC447", "#5E3A04", """
<path d="M64,10 L78,48 L118,48 L86,72 L98,110 L64,86 L30,110 L42,72 L10,48 L50,48 Z" fill="url(#g)"/>
<path d="M64,10 L50,48 L10,48" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3.4" fill="none"/>
<path d="M64,34 L72,56 L94,56 L76,70 L83,92 L64,78 L45,92 L52,70 L34,56 L56,56 Z" fill="#3A2404" opacity="0.35"/>
<circle cx="64" cy="64" r="10" fill="#FFFFFF" filter="url(#s)" opacity="0.8"/>""")

# --- VAHSET : kritik hasari / patlama ---
S["picon_vahset"] = wrap("Vahset", "#FF3B6B", "#4A0A1E", """
<path d="M64,6 L78,38 L112,28 L92,58 L122,76 L86,82 L92,118 L64,94 L36,118 L42,82 L6,76 L36,58 L16,28 L50,38 Z" fill="url(#g)"/>
<path d="M64,6 L50,38 L16,28" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3.4" fill="none"/>
<circle cx="64" cy="64" r="22" fill="#2A0610" opacity="0.55"/>
<circle cx="64" cy="64" r="14" fill="#FFE066" filter="url(#s)"/>
<circle cx="64" cy="64" r="7" fill="#FFFFFF"/>""")

# --- ALAN : alan etkisi / yayilan halkalar ---
S["picon_alan"] = wrap("Alan", "#FF6A00", "#5A2200", """
<circle cx="64" cy="64" r="54" fill="none" stroke="url(#g)" stroke-width="5" opacity="0.5"/>
<circle cx="64" cy="64" r="38" fill="none" stroke="url(#g)" stroke-width="7" opacity="0.8"/>
<circle cx="64" cy="64" r="20" fill="url(#g)"/>
<circle cx="64" cy="64" r="9" fill="#FFFFFF" filter="url(#s)"/>
<path d="M26,26 A54,54 0 0 1 64,10" stroke="#FFFFFF" stroke-opacity="0.85" stroke-width="4" fill="none"/>
<g fill="#FFD9A8" opacity="0.9">
  <path d="M64,2 L71,16 L57,16 Z"/><path d="M126,64 L112,71 L112,57 Z"/>
  <path d="M64,126 L57,112 L71,112 Z"/><path d="M2,64 L16,57 L16,71 Z"/>
</g>""")

# --- COKLU ATIS : +1 mermi ---
S["picon_coklu"] = wrap("Coklu Atis", "#FFE066", "#7A5A08", """
<g>
  <path d="M64,8 L76,42 L70,96 L58,96 L52,42 Z" fill="url(#g)"/>
  <path d="M64,8 L52,42" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3" fill="none"/>
</g>
<g opacity="0.85">
  <path d="M26,30 L36,58 L31,104 L21,104 L16,58 Z" fill="url(#g)"/>
  <path d="M102,30 L112,58 L107,104 L97,104 L92,58 Z" fill="url(#g)"/>
</g>
<g fill="#FFFFFF" opacity="0.9">
  <circle cx="64" cy="26" r="5"/><circle cx="26" cy="46" r="3.6"/><circle cx="102" cy="46" r="3.6"/>
</g>""")

# --- DELME : mermi plakalari deler ---
S["picon_delme"] = wrap("Delme", "#9BD4FF", "#13293E", """
<g fill="#1A3A52" stroke="#5E93B8" stroke-width="2.6">
  <rect x="34" y="14" width="18" height="100" rx="5"/>
  <rect x="76" y="14" width="18" height="100" rx="5"/>
</g>
<g fill="#0A1824" opacity="0.9">
  <circle cx="43" cy="64" r="11"/><circle cx="85" cy="64" r="11"/>
</g>
<path d="M8,64 L104,52 L120,64 L104,76 Z" fill="url(#g)"/>
<path d="M8,64 L104,52" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3" fill="none"/>
<circle cx="112" cy="64" r="7" fill="#FFFFFF" filter="url(#s)"/>""")

# --- YENILENME : can yenilemesi ---
S["picon_yenilenme"] = wrap("Yenilenme", "#7CFFB2", "#0E5A3A", """
<path d="M64,14 A50,50 0 1 1 22,38" fill="none" stroke="url(#g)" stroke-width="13" stroke-linecap="round"/>
<path d="M64,14 A50,50 0 0 0 22,38" fill="none" stroke="#FFFFFF" stroke-opacity="0.7" stroke-width="4" stroke-linecap="round"/>
<path d="M18,18 L36,44 L6,46 Z" fill="url(#g)"/>
<g fill="#FFFFFF">
  <rect x="54" y="42" width="20" height="46" rx="5"/>
  <rect x="41" y="55" width="46" height="20" rx="5"/>
</g>
<circle cx="64" cy="65" r="16" fill="#7CFFB2" opacity="0.35" filter="url(#s)"/>""")

# --- HIRS : altin kazanci ---
S["picon_hirs"] = wrap("Hirs", "#FFC447", "#5E3A04", """
<g>
  <ellipse cx="64" cy="94" rx="40" ry="14" fill="#8A5806"/>
  <ellipse cx="64" cy="88" rx="40" ry="14" fill="url(#g)"/>
  <ellipse cx="64" cy="70" rx="34" ry="12" fill="#8A5806"/>
  <ellipse cx="64" cy="64" rx="34" ry="12" fill="url(#g)"/>
  <ellipse cx="64" cy="46" rx="26" ry="10" fill="#8A5806"/>
  <ellipse cx="64" cy="40" rx="26" ry="10" fill="url(#g)"/>
</g>
<path d="M38,36 A26,10 0 0 1 64,30" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="3" fill="none"/>
<path d="M64,16 L69,28 L82,28 L71,35 L75,48 L64,40 L53,48 L57,35 L46,28 L59,28 Z" fill="#FFF4C2" opacity="0.95"/>""")


for name, svg in S.items():
    with open(os.path.join(OUT, name + ".svg"), "w", encoding="utf-8") as f:
        f.write(svg + "\n")

print(f"{len(S)} pasif ikon yazildi -> {OUT}")
