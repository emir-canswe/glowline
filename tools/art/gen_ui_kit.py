# -*- coding: utf-8 -*-
"""
AKIM - arayuz kiti (teknik neon).

Butun paneller, butonlar ve cerceveler AYNI sekil dilini konusur: sol-ust ve
sag-alt kosesi kirpik dikdortgen. Tek tek ekran tasarlamak yerine bu birkac
parca her yerde kullanilir; oyunun "tek elden cikmis" gorunmesinin sebebi bu.

Parcalar BEYAZ cizilir ve Unity'de renklendirilir (Image.color), boylece ayni
sekil hem yesil ana buton hem lacivert kart hem kirmizi uyari olabilir.

Calistir:  python tools/art/gen_ui_kit.py   sonra   node tools/art/render.mjs ui_
"""
import io, os

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
                   "art-source", "svg")

SVG = {}

# Kirpik kose yolu (128x128, 2px ic pay, kirpma 18px)
CUT = "M20,2 H126 V108 L108,126 H2 V20 Z"
CUT_IN = "M21.5,4 H124 V107.2 L107.2,124 H4 V21.5 Z"

# ---------------------------------------------------------------- dolgu
SVG["ui_fill"] = f"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / UI kiti : dolgu. Beyaz; Unity'de renklendirilir. 9-dilim. -->
<path d="{CUT}" fill="#FFFFFF"/>
</svg>
"""

# ---------------------------------------------------------------- cerceve
SVG["ui_frame"] = f"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / UI kiti : ince cerceve + kirpik koselerde kalin vurgu. 9-dilim. -->
<path d="{CUT_IN}" fill="none" stroke="#FFFFFF" stroke-opacity="0.55" stroke-width="2.5" stroke-linejoin="miter"/>
<!-- kose vurgulari: seklin imzasi -->
<path d="M4,34 V21.5 L21.5,4 H34" fill="none" stroke="#FFFFFF" stroke-width="5" stroke-linecap="square"/>
<path d="M124,94 V107.2 L107.2,124 H94" fill="none" stroke="#FFFFFF" stroke-width="5" stroke-linecap="square"/>
</svg>
"""

# ---------------------------------------------------------------- parilti
SVG["ui_glow"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / UI kiti : neon parilti. Ana butonlarin ARKASINA konur. 9-dilim. -->
<defs><filter id="b" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="9"/></filter></defs>
<path d="M40,28 H100 V84 L84,100 H28 V40 Z" fill="#FFFFFF" filter="url(#b)" opacity="0.9"/>
</svg>
"""

# ---------------------------------------------------------------- bar ucu egik
SVG["ui_bar"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 64" width="128" height="64">
<!-- AKIM / UI kiti : egik uclu bar (can / tecrube). Beyaz. 9-dilim (yatay). -->
<path d="M18,2 H126 L110,62 H2 Z" fill="#FFFFFF"/>
</svg>
"""

# ---------------------------------------------------------------- joystick
SVG["ui_joy_base"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" width="256" height="256">
<!-- AKIM / Joystick tabani: ince halka + dort yon isareti. -->
<defs>
  <radialGradient id="f" cx="0.5" cy="0.5" r="0.5">
    <stop offset="0" stop-color="#7CFFB2" stop-opacity="0.10"/>
    <stop offset="0.75" stop-color="#7CFFB2" stop-opacity="0.05"/>
    <stop offset="1" stop-color="#7CFFB2" stop-opacity="0"/>
  </radialGradient>
</defs>
<circle cx="128" cy="128" r="120" fill="url(#f)"/>
<circle cx="128" cy="128" r="112" fill="none" stroke="#7CFFB2" stroke-opacity="0.38" stroke-width="3"/>
<g fill="none" stroke="#7CFFB2" stroke-opacity="0.9" stroke-width="7" stroke-linecap="round">
  <path d="M105.6,18.2 A112,112 0 0 1 150.4,18.2"/>
  <path d="M237.8,105.6 A112,112 0 0 1 237.8,150.4"/>
  <path d="M150.4,237.8 A112,112 0 0 1 105.6,237.8"/>
  <path d="M18.2,150.4 A112,112 0 0 1 18.2,105.6"/>
</g>
<circle cx="128" cy="128" r="66" fill="none" stroke="#FFFFFF" stroke-opacity="0.10" stroke-width="2" stroke-dasharray="4 10"/>
</svg>
"""

SVG["ui_joy_knob"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / Joystick topuzu: isiyan cekirdek. -->
<defs>
  <radialGradient id="k" cx="0.42" cy="0.38" r="0.62">
    <stop offset="0" stop-color="#FFFFFF"/>
    <stop offset="0.35" stop-color="#B9FFD6"/>
    <stop offset="1" stop-color="#34C987"/>
  </radialGradient>
  <filter id="g" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="9"/></filter>
</defs>
<circle cx="64" cy="64" r="40" fill="#7CFFB2" filter="url(#g)" opacity="0.75"/>
<circle cx="64" cy="64" r="34" fill="url(#k)"/>
<circle cx="64" cy="64" r="34" fill="none" stroke="#0E3A26" stroke-opacity="0.5" stroke-width="2.5"/>
<path d="M44,50 A24,24 0 0 1 64,38" fill="none" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="4" stroke-linecap="round"/>
</svg>
"""

SVG["ui_joy_arrow"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / Joystick yon oku: tabanin kenarinda gidilen yonu gosterir (yukari bakar). -->
<defs><filter id="g" x="-60%" y="-60%" width="220%" height="220%"><feGaussianBlur stdDeviation="6"/></filter></defs>
<path d="M64,14 L100,62 L78,56 L64,72 L50,56 L28,62 Z" fill="#7CFFB2" filter="url(#g)" opacity="0.8"/>
<path d="M64,14 L100,62 L78,56 L64,72 L50,56 L28,62 Z" fill="#E9FFF3" stroke="#7CFFB2" stroke-width="4" stroke-linejoin="round"/>
</svg>
"""

# ---------------------------------------------------------------- ikonlar
SVG["ui_icon_gear"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / ikon : ayarlar (dislisi kirpik koseli, oyunun sekil diliyle). -->
<defs><filter id="g" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4"/></filter></defs>
<g transform="translate(64 64)">
  <g id="teeth" fill="#5CC8FF">
    <path d="M-9,-50 H9 L12,-36 H-12 Z"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(45)"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(90)"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(135)"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(180)"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(225)"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(270)"/>
    <path d="M-9,-50 H9 L12,-36 H-12 Z" transform="rotate(315)"/>
  </g>
  <circle r="38" fill="#5CC8FF" filter="url(#g)" opacity="0.55"/>
  <circle r="36" fill="#5CC8FF"/>
  <circle r="30" fill="#0B1A2C"/>
  <circle r="16" fill="none" stroke="#E6F7FF" stroke-width="7"/>
  <path d="M-22,-14 A26,26 0 0 1 -4,-25" fill="none" stroke="#E6F7FF" stroke-opacity="0.8" stroke-width="4" stroke-linecap="round"/>
</g>
</svg>
"""

SVG["ui_sweep"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 256" width="128" height="256">
<!-- AKIM / buton isik suzmesi: yatay yumusak beyaz serit (buton uzerinde kayar). -->
<defs><linearGradient id="s" x1="0" x2="1" y1="0" y2="0">
  <stop offset="0" stop-color="#FFFFFF" stop-opacity="0"/>
  <stop offset="0.5" stop-color="#FFFFFF" stop-opacity="0.85"/>
  <stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/>
</linearGradient></defs>
<rect x="0" y="0" width="128" height="256" fill="url(#s)"/>
</svg>
"""

SVG["ui_icon_kill"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / ikon : oldurme sayaci (nisangah). -->
<g fill="none" stroke="#FF3B6B" stroke-linecap="round">
  <circle cx="64" cy="64" r="36" stroke-width="8"/>
  <path d="M64,10 V34 M64,94 V118 M10,64 H34 M94,64 H118" stroke-width="9"/>
</g>
<path d="M64,48 L80,64 L64,80 L48,64 Z" fill="#FFD3DE"/>
</svg>
"""

SVG["ui_icon_time"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- AKIM / ikon : sure. -->
<circle cx="64" cy="68" r="42" fill="none" stroke="#E6F2FF" stroke-width="9"/>
<path d="M64,44 V68 L82,80" fill="none" stroke="#E6F2FF" stroke-width="9" stroke-linecap="round" stroke-linejoin="round"/>
<path d="M50,10 H78" fill="none" stroke="#E6F2FF" stroke-width="9" stroke-linecap="round"/>
</svg>
"""

# ---------------------------------------------------------------- logo
SVG["ui_logo"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="-16 -22 1010 296" width="1010" height="296">
<!-- GLOWLINE logotipi.
     Harfler tek kalinlikta, kirpik koseli hatlardan kurulu (oyunun arayuz dili).
     Kelimenin altinda bastan sona akan bir ISIK HATTI var; W'nin altinda kalp
     atisi gibi sicrar: ismin anlamini (parlayan hat) sekle tasiyan tek sus. -->
<defs>
  <linearGradient id="ink" gradientUnits="userSpaceOnUse" x1="20" y1="30" x2="950" y2="190">
    <stop offset="0" stop-color="#D9FFE9"/>
    <stop offset="0.45" stop-color="#7CFFB2"/>
    <stop offset="1" stop-color="#2EE6FF"/>
  </linearGradient>
  <linearGradient id="beam" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="950" y2="0">
    <stop offset="0" stop-color="#FFFFFF" stop-opacity="0.15"/>
    <stop offset="0.4" stop-color="#FFFFFF"/>
    <stop offset="0.6" stop-color="#FFFFFF"/>
    <stop offset="1" stop-color="#FFFFFF" stop-opacity="0.15"/>
  </linearGradient>
  <filter id="glow" x="-20%" y="-40%" width="140%" height="180%"><feGaussianBlur stdDeviation="10"/></filter>
  <filter id="soft" x="-20%" y="-40%" width="140%" height="180%"><feGaussianBlur stdDeviation="2.6"/></filter>
  <filter id="dotglow" x="-200%" y="-200%" width="500%" height="500%"><feGaussianBlur stdDeviation="8"/></filter>
</defs>

<!-- arka parilti -->
<g fill="none" stroke="#7CFFB2" stroke-width="30" stroke-linejoin="miter" stroke-miterlimit="1.6" stroke-linecap="square"
   filter="url(#glow)" opacity="0.55">
  <path d="M116,64 L86,34 H50 L20,64 V156 L50,186 H86 L116,156 V112 H72"/>
  <path d="M150,34 V186 H240"/>
  <path d="M304,34 H340 L370,64 V156 L340,186 H304 L274,156 V64 Z"/>
  <path d="M404,34 L426,186 L460,96 L494,186 L516,34"/>
  <path d="M550,34 V186 H640"/>
  <path d="M684,34 V186"/>
  <path d="M728,186 V34 L818,186 V34"/>
  <path d="M942,34 H852 V186 H942 M852,110 H918"/>
</g>

<!-- harfler -->
<g fill="none" stroke="url(#ink)" stroke-width="24" stroke-linejoin="miter" stroke-miterlimit="1.6" stroke-linecap="square">
  <path d="M116,64 L86,34 H50 L20,64 V156 L50,186 H86 L116,156 V112 H72"/>
  <path d="M150,34 V186 H240"/>
  <path d="M304,34 H340 L370,64 V156 L340,186 H304 L274,156 V64 Z"/>
  <path d="M404,34 L426,186 L460,96 L494,186 L516,34"/>
  <path d="M550,34 V186 H640"/>
  <path d="M684,34 V186"/>
  <path d="M728,186 V34 L818,186 V34"/>
  <path d="M942,34 H852 V186 H942 M852,110 H918"/>
</g>

<!-- isik hatti -->
<path d="M4,228 H372 L392,204 L414,256 L436,228 H452 L462,214 L472,228 H964" fill="none" stroke="#2EE6FF" stroke-width="16" stroke-linejoin="round"
      stroke-linecap="round" filter="url(#glow)" opacity="0.7"/>
<path d="M4,228 H372 L392,204 L414,256 L436,228 H452 L462,214 L472,228 H964" fill="none" stroke="url(#beam)" stroke-width="7" stroke-linejoin="round"
      stroke-linecap="round" filter="url(#soft)"/>
<path d="M4,228 H372 L392,204 L414,256 L436,228 H452 L462,214 L472,228 H964" fill="none" stroke="url(#beam)" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"/>
<circle cx="964" cy="228" r="7" fill="#FFFFFF"/>
<circle cx="964" cy="228" r="16" fill="#2EE6FF" filter="url(#dotglow)" opacity="0.8"/>

<!-- I harfinin uclarinda lehim noktalari -->
<g fill="#FFFFFF" opacity="0.9">
  <rect x="678" y="14" width="12" height="12"/>
  <rect x="678" y="194" width="12" height="12"/>
</g>
</svg>
"""

for name, body in SVG.items():
    path = os.path.join(OUT, name + ".svg")
    io.open(path, "w", encoding="utf-8").write(body)
    print("yazildi:", name + ".svg")
