# -*- coding: utf-8 -*-
"""Veri varliklarindaki metinlerin Ingilizce tabloda karsiligi var mi? (Loc.English mantigi)"""
import io, os, subprocess, sys, tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
table = {}
for line in io.open(os.path.join(ROOT, "Assets", "_Project", "Resources", "loc_en.txt"), encoding="utf-8"):
    line = line.rstrip("\n").rstrip("\r")
    if not line or line.startswith("#") or "\t" not in line:
        continue
    k, v = line.split("\t", 1)
    table[k.replace("\\n", "\n")] = v


def english(s):
    if s in table:
        return table[s]
    t = s.strip()
    if t != s and t in table:
        return table[t]
    if "\n" in s:
        parts = [english(x) for x in s.split("\n")]
        return None if any(p is None for p in parts) else "\n".join(parts)
    return None


tmp = os.path.join(tempfile.gettempdir(), "glowline_data_strings.txt")
subprocess.run([sys.executable, os.path.join(ROOT, "tools", "loc_data_strings.py"), tmp], check=True,
               stdout=subprocess.DEVNULL)
data = [x for x in io.open(tmp, encoding="utf-8").read().split("\n") if x]
# loc_data_strings cok satirli degerleri satir satir yaziyor: her satiri ayri kontrol et
missing = [s for s in data if english(s) is None]
print(f"tablo: {len(table)} satir | veri metni: {len(data)} | eksik: {len(missing)}")
for m in missing:
    print("  EKSIK:", m)
sys.exit(1 if missing else 0)
