# -*- coding: utf-8 -*-
"""docs/store/LISTING.md icindeki magaza metinlerinin Play sinirlarini kontrol eder."""
import io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
text = io.open(os.path.join(ROOT, "docs", "store", "LISTING.md"), encoding="utf-8").read()
LIMITS = [("App name", 30), ("Short description", 80), ("Full description", 4000), ("Release notes", 500),
          ("Uygulama adı", 30), ("Kısa açıklama", 80), ("Tam açıklama", 4000), ("Sürüm notları", 500)]
ok = True
for label, limit in LIMITS:
    m = re.search(r"\*\*" + re.escape(label) + r"\*\*[^\n]*\n```\n(.*?)\n```", text, re.S)
    if not m:
        print(f"BULUNAMADI: {label}")
        ok = False
        continue
    n = len(m.group(1))
    flag = "TAMAM" if n <= limit else "FAZLA!"
    ok &= n <= limit
    print(f"{label:20s} {n:5d} / {limit:<5d} {flag}")
sys.exit(0 if ok else 1)
