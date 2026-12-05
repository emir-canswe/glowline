# AKIM - kucuk sprite'lari (mermi / toplanabilir / efekt) dosyaya yazar.
# Tek seferlik uretici; SVG'ler yazildiktan sonra elle duzenlenebilir.
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "art-source", "svg")
os.makedirs(OUT, exist_ok=True)

S = {}

S["proj_bolt"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Oyuncu mermisi: kivilcim boltu (ileri = yukari) -->
<defs>
  <linearGradient id="b" x1="0.5" y1="1" x2="0.5" y2="0">
    <stop offset="0" stop-color="#FF8A3C" stop-opacity="0"/>
    <stop offset="0.35" stop-color="#FFC447"/>
    <stop offset="0.75" stop-color="#FFF4C2"/>
    <stop offset="1" stop-color="#FFFFFF"/>
  </linearGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="6"/></filter>
  <filter id="t" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="2"/></filter>
</defs>
<g filter="url(#g)" opacity="0.9"><ellipse cx="64" cy="60" rx="17" ry="40" fill="#FFC447"/></g>
<path d="M64,8 L80,52 L72,104 L56,104 L48,52 Z" fill="url(#b)"/>
<ellipse cx="64" cy="40" rx="8" ry="22" fill="#FFFFFF" filter="url(#t)"/>
<path d="M64,8 L80,52" stroke="#FFFFFF" stroke-opacity="0.9" stroke-width="2.4" fill="none"/>
</svg>"""

S["proj_blade"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Yorunge bicagi -->
<defs>
  <linearGradient id="b" x1="0.2" y1="0" x2="0.8" y2="1">
    <stop offset="0" stop-color="#FFFFFF"/><stop offset="0.28" stop-color="#CFF8FF"/>
    <stop offset="0.7" stop-color="#4E9CB8"/><stop offset="1" stop-color="#102430"/>
  </linearGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="5"/></filter>
</defs>
<g filter="url(#g)" opacity="0.75"><path d="M64,10 C86,30 92,74 76,110 C96,70 92,28 64,10 Z" fill="#2EE6FF"/></g>
<path d="M64,8 C88,28 96,74 78,114 C72,76 66,42 52,22 Z" fill="url(#b)"/>
<path d="M64,8 C88,28 96,74 78,114" fill="none" stroke="#FFFFFF" stroke-opacity="0.95" stroke-width="3"/>
<path d="M62,22 C78,40 84,70 76,96" fill="none" stroke="#2EE6FF" stroke-opacity="0.65" stroke-width="2.4"/>
<rect x="46" y="14" width="22" height="18" rx="6" fill="#1A3240" stroke="#6FD8F0" stroke-opacity="0.7" stroke-width="2.2"/>
</svg>"""

S["proj_shard"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Prizma kirigi (bumerang mermisi) -->
<defs>
  <linearGradient id="a" x1="0.1" y1="0" x2="0.9" y2="1">
    <stop offset="0" stop-color="#FFFFFF"/><stop offset="0.3" stop-color="#CFF8FF"/>
    <stop offset="1" stop-color="#1A4458"/>
  </linearGradient>
  <linearGradient id="r" x1="0" y1="0" x2="1" y2="1">
    <stop offset="0" stop-color="#FF3B6B" stop-opacity="0.7"/><stop offset="0.5" stop-color="#FFC447" stop-opacity="0.6"/>
    <stop offset="1" stop-color="#2EE6FF" stop-opacity="0.7"/>
  </linearGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="5"/></filter>
</defs>
<g filter="url(#g)" opacity="0.8"><circle cx="64" cy="64" r="34" fill="#9BF3FF" opacity="0.6"/></g>
<g transform="translate(64,64)">
  <path d="M0,0 L-6,-56 L14,-16 Z" fill="url(#a)"/>
  <path d="M0,0 L52,24 L14,24 Z" fill="url(#a)" opacity="0.92"/>
  <path d="M0,0 L-42,38 L-12,18 Z" fill="url(#a)" opacity="0.85"/>
  <path d="M0,0 L-6,-56 L14,-16 Z" fill="url(#r)" opacity="0.45"/>
  <circle cx="0" cy="0" r="9" fill="#0C1A24" stroke="#CFF8FF" stroke-opacity="0.85" stroke-width="2.2"/>
  <circle cx="0" cy="0" r="4" fill="#FFFFFF"/>
</g>
</svg>"""

S["proj_mine"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Isik mayini -->
<defs>
  <linearGradient id="c" x1="0.2" y1="0" x2="0.8" y2="1">
    <stop offset="0" stop-color="#C4A86E"/><stop offset="0.4" stop-color="#5E4A2A"/><stop offset="1" stop-color="#191510"/>
  </linearGradient>
  <radialGradient id="e" cx="0.5" cy="0.4" r="0.6">
    <stop offset="0" stop-color="#FFFFFF"/><stop offset="0.35" stop-color="#FFF4C2"/>
    <stop offset="0.72" stop-color="#FFC447"/><stop offset="1" stop-color="#FFC447" stop-opacity="0"/>
  </radialGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="6"/></filter>
  <filter id="t" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="2"/></filter>
</defs>
<g filter="url(#g)" opacity="0.8"><circle cx="64" cy="64" r="32" fill="#FFC447" opacity="0.75"/></g>
<g fill="#2A2418">
  <path d="M64,14 L72,32 L56,32 Z"/><path d="M64,114 L56,96 L72,96 Z"/>
  <path d="M14,64 L32,56 L32,72 Z"/><path d="M114,64 L96,72 L96,56 Z"/>
  <path d="M29,29 L46,36 L36,46 Z"/><path d="M99,29 L92,46 L82,36 Z"/>
  <path d="M29,99 L36,82 L46,92 Z"/><path d="M99,99 L82,92 L92,82 Z"/>
</g>
<circle cx="64" cy="64" r="30" fill="url(#c)"/>
<circle cx="64" cy="64" r="30" fill="none" stroke="#0E0C08" stroke-opacity="0.8" stroke-width="2.4"/>
<path d="M40,56 A30,30 0 0 1 74,36" fill="none" stroke="#F0DCA8" stroke-opacity="0.75" stroke-width="3"/>
<circle cx="64" cy="64" r="21" fill="none" stroke="#3A3222" stroke-width="5"/>
<circle cx="64" cy="64" r="16" fill="url(#e)"/>
<circle cx="64" cy="64" r="6.5" fill="#FFFFFF" filter="url(#t)"/>
</svg>"""

S["proj_asit"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Dusman mermisi: asit damlasi -->
<defs>
  <radialGradient id="a" cx="0.4" cy="0.35" r="0.7">
    <stop offset="0" stop-color="#EAFFB0"/><stop offset="0.32" stop-color="#8FD12A"/>
    <stop offset="0.75" stop-color="#2E4F10"/><stop offset="1" stop-color="#121D07"/>
  </radialGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="6"/></filter>
</defs>
<g filter="url(#g)" opacity="0.8"><circle cx="64" cy="66" r="30" fill="#8FD12A" opacity="0.7"/></g>
<path d="M64,12 C78,40 92,52 92,70 C92,90 80,104 64,104 C48,104 36,90 36,70 C36,52 50,40 64,12 Z" fill="url(#a)"/>
<path d="M64,12 C50,40 36,52 36,70" fill="none" stroke="#EAFFB0" stroke-opacity="0.8" stroke-width="3"/>
<ellipse cx="54" cy="62" rx="9" ry="12" fill="#FFFFFF" opacity="0.45"/>
<g fill="#D2EC94" opacity="0.6"><circle cx="76" cy="84" r="5"/><circle cx="58" cy="90" r="3.4"/></g>
</svg>"""

S["proj_karabolt"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Dusman mermisi: karanlik boltu -->
<defs>
  <radialGradient id="a" cx="0.42" cy="0.38" r="0.68">
    <stop offset="0" stop-color="#E0C2FF"/><stop offset="0.3" stop-color="#8B5CF6"/>
    <stop offset="0.72" stop-color="#3A1070"/><stop offset="1" stop-color="#0A0214"/>
  </radialGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="6"/></filter>
</defs>
<g filter="url(#g)" opacity="0.8"><circle cx="64" cy="64" r="30" fill="#8B5CF6" opacity="0.75"/></g>
<path d="M64,10 L92,46 L82,100 L46,100 L36,46 Z" fill="url(#a)"/>
<path d="M64,10 L36,46 L46,100" fill="none" stroke="#D8C2FF" stroke-opacity="0.8" stroke-width="2.8"/>
<ellipse cx="64" cy="58" rx="11" ry="16" fill="#02000A"/>
<ellipse cx="64" cy="58" rx="5" ry="8" fill="#FF3B6B"/>
</svg>"""

S["pick_xp"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- XP kristali -->
<defs>
  <linearGradient id="a" x1="0.1" y1="0" x2="0.9" y2="1">
    <stop offset="0" stop-color="#FFFFFF"/><stop offset="0.25" stop-color="#CFF8FF"/>
    <stop offset="0.7" stop-color="#2EE6FF"/><stop offset="1" stop-color="#0E4A66"/>
  </linearGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="7"/></filter>
  <filter id="t" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="2.4"/></filter>
</defs>
<g filter="url(#g)" opacity="0.85"><path d="M64,10 L104,64 L64,118 L24,64 Z" fill="#2EE6FF"/></g>
<path d="M64,10 L100,64 L64,118 L28,64 Z" fill="url(#a)"/>
<path d="M64,10 L64,118" stroke="#0A3A52" stroke-opacity="0.5" stroke-width="2.4"/>
<path d="M28,64 L100,64" stroke="#0A3A52" stroke-opacity="0.4" stroke-width="2"/>
<path d="M64,10 L28,64" fill="none" stroke="#FFFFFF" stroke-opacity="0.95" stroke-width="3"/>
<path d="M64,10 L100,64" fill="none" stroke="#9BF3FF" stroke-opacity="0.6" stroke-width="2.6"/>
<path d="M50,52 L64,34 L58,58 Z" fill="#FFFFFF" opacity="0.7" filter="url(#t)"/>
</svg>"""

S["pick_gold"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Altin para -->
<defs>
  <linearGradient id="a" x1="0.2" y1="0" x2="0.8" y2="1">
    <stop offset="0" stop-color="#FFF4C2"/><stop offset="0.3" stop-color="#FFC447"/>
    <stop offset="0.75" stop-color="#B8740A"/><stop offset="1" stop-color="#5E3A04"/>
  </linearGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="6"/></filter>
  <filter id="t" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="2"/></filter>
</defs>
<g filter="url(#g)" opacity="0.8"><ellipse cx="64" cy="64" rx="38" ry="42" fill="#FFC447" opacity="0.75"/></g>
<ellipse cx="64" cy="64" rx="34" ry="40" fill="url(#a)"/>
<ellipse cx="64" cy="64" rx="34" ry="40" fill="none" stroke="#4A2E04" stroke-opacity="0.7" stroke-width="2.6"/>
<ellipse cx="64" cy="64" rx="24" ry="29" fill="none" stroke="#8A5806" stroke-opacity="0.75" stroke-width="3"/>
<path d="M64,42 L70,58 L86,58 L73,68 L78,84 L64,74 L50,84 L55,68 L42,58 L58,58 Z" fill="#FFF4C2" opacity="0.9"/>
<path d="M40,46 A34,40 0 0 1 64,26" fill="none" stroke="#FFFFFF" stroke-opacity="0.85" stroke-width="3.4" filter="url(#t)"/>
</svg>"""

S["pick_can"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Can kuresi -->
<defs>
  <radialGradient id="a" cx="0.38" cy="0.32" r="0.72">
    <stop offset="0" stop-color="#FFFFFF"/><stop offset="0.22" stop-color="#D8FFE8"/>
    <stop offset="0.6" stop-color="#7CFFB2"/><stop offset="1" stop-color="#0E5A3A"/>
  </radialGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="7"/></filter>
</defs>
<g filter="url(#g)" opacity="0.85"><circle cx="64" cy="66" r="36" fill="#7CFFB2" opacity="0.8"/></g>
<circle cx="64" cy="66" r="34" fill="url(#a)"/>
<circle cx="64" cy="66" r="34" fill="none" stroke="#D8FFE8" stroke-opacity="0.6" stroke-width="2.4"/>
<path d="M64,80 C50,70 44,62 48,55 C52,49 60,51 64,57 C68,51 76,49 80,55 C84,62 78,70 64,80 Z" fill="#FFFFFF" opacity="0.9"/>
<ellipse cx="50" cy="50" rx="11" ry="8" fill="#FFFFFF" opacity="0.5"/>
</svg>"""

S["pick_sandik"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Sandik (elitlerden duser) -->
<defs>
  <linearGradient id="w" x1="0.2" y1="0" x2="0.8" y2="1">
    <stop offset="0" stop-color="#6E8CA8"/><stop offset="0.45" stop-color="#2C4154"/><stop offset="1" stop-color="#101A24"/>
  </linearGradient>
  <linearGradient id="m" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#FFE066"/><stop offset="1" stop-color="#9A6A08"/>
  </linearGradient>
  <filter id="g" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="6"/></filter>
</defs>
<g filter="url(#g)" opacity="0.7"><rect x="24" y="44" width="80" height="48" fill="#FFC447" opacity="0.5"/></g>
<path d="M22,54 C22,30 106,30 106,54 L106,64 L22,64 Z" fill="url(#w)"/>
<rect x="22" y="64" width="84" height="44" rx="6" fill="url(#w)"/>
<path d="M22,54 C22,30 64,30 64,30" fill="none" stroke="#B4CCE0" stroke-opacity="0.7" stroke-width="3"/>
<rect x="18" y="60" width="92" height="10" rx="4" fill="url(#m)"/>
<rect x="54" y="56" width="20" height="30" rx="4" fill="url(#m)"/>
<circle cx="64" cy="72" r="5" fill="#2C2008"/>
<g fill="none" stroke="#0A121A" stroke-opacity="0.8" stroke-width="2.4">
  <path d="M22,88 L106,88"/><path d="M36,64 L36,108"/><path d="M92,64 L92,108"/>
</g>
<g fill="#FFE066" opacity="0.9">
  <circle cx="30" cy="46" r="3"/><circle cx="98" cy="46" r="3"/>
  <circle cx="30" cy="100" r="3"/><circle cx="98" cy="100" r="3"/>
</g>
</svg>"""

S["fx_ring"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" width="256" height="256">
<!-- Sok dalgasi halkasi (nova / yanki / seviye atlama) -->
<defs>
  <radialGradient id="r" cx="0.5" cy="0.5" r="0.5">
    <stop offset="0.6" stop-color="#FFFFFF" stop-opacity="0"/>
    <stop offset="0.82" stop-color="#FFFFFF" stop-opacity="0.95"/>
    <stop offset="0.93" stop-color="#FFC447" stop-opacity="0.6"/>
    <stop offset="1" stop-color="#FFC447" stop-opacity="0"/>
  </radialGradient>
</defs>
<circle cx="128" cy="128" r="126" fill="url(#r)"/>
<circle cx="128" cy="128" r="104" fill="none" stroke="#FFFFFF" stroke-opacity="0.85" stroke-width="5"/>
<circle cx="128" cy="128" r="116" fill="none" stroke="#FFE066" stroke-opacity="0.45" stroke-width="2.4" stroke-dasharray="7 13"/>
</svg>"""

S["fx_carpma"] = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 128 128" width="128" height="128">
<!-- Vurus kivilcimi -->
<defs>
  <radialGradient id="c" cx="0.5" cy="0.5" r="0.5">
    <stop offset="0" stop-color="#FFFFFF"/><stop offset="0.35" stop-color="#FFF4C2"/>
    <stop offset="0.7" stop-color="#FFC447" stop-opacity="0.5"/><stop offset="1" stop-color="#FFC447" stop-opacity="0"/>
  </radialGradient>
  <filter id="t" x="-80%" y="-80%" width="260%" height="260%"><feGaussianBlur stdDeviation="2.4"/></filter>
</defs>
<circle cx="64" cy="64" r="40" fill="url(#c)"/>
<g stroke="#FFFFFF" stroke-width="5" stroke-linecap="round" filter="url(#t)">
  <path d="M64,16 L64,42"/><path d="M64,112 L64,86"/><path d="M16,64 L42,64"/><path d="M112,64 L86,64"/>
</g>
<g stroke="#FFE066" stroke-width="3.4" stroke-linecap="round" opacity="0.9">
  <path d="M30,30 L46,46"/><path d="M98,30 L82,46"/><path d="M30,98 L46,82"/><path d="M98,98 L82,82"/>
</g>
<circle cx="64" cy="64" r="11" fill="#FFFFFF"/>
</svg>"""

for name, svg in S.items():
    with open(os.path.join(OUT, name + ".svg"), "w", encoding="utf-8") as f:
        f.write(svg + "\n")
print(f"{len(S)} SVG yazildi -> {OUT}")
