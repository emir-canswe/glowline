# -*- coding: utf-8 -*-
"""
Her karede calisan metotlarda (Update/LateUpdate/FixedUpdate/Tick) bellek ayiran
ya da pahali kaliplari listeler. Telefonda GC duraklamasi = takilma.

    python tools/perf_scan.py
"""
import glob, io, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "_Project", "Scripts")
HOT = re.compile(r"\b(void|bool)\s+(Update|LateUpdate|FixedUpdate|Tick\w*|Apply\w*)\s*\(")
BAD = [
    (r"\bnew\s+List<", "her karede yeni List"),
    (r"\bnew\s+\w+\[\s*\w", "her karede yeni dizi"),
    (r"\$\"", "string interpolasyonu (bellek)"),
    (r"string\.Format|\.ToString\(", "string uretimi"),
    (r"\bFindObject|FindFirstObjectByType|GameObject\.Find", "sahne aramasi"),
    (r"\bGetComponent(InChildren)?<", "GetComponent"),
    (r"\.(Where|Select|OrderBy|ToArray|ToList|Any|First)\(", "LINQ"),
    (r"Camera\.main", "Camera.main"),
    (r"\bforeach\s*\(", "foreach (koleksiyona gore bellek)"),
]

for f in sorted(glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True)):
    lines = io.open(f, encoding="utf-8").read().split("\n")
    i = 0
    while i < len(lines):
        m = HOT.search(lines[i])
        if m and not lines[i].strip().startswith("//"):
            depth = 0
            started = False
            j = i
            while j < len(lines):
                l = lines[j]
                code = l.split("//")[0]
                if started or j > i:
                    for pat, why in BAD:
                        if re.search(pat, code):
                            print(f"{os.path.relpath(f, SRC)}:{j + 1}  [{m.group(2)}]  {why}:  {l.strip()[:110]}")
                depth += code.count("{") - code.count("}")
                if "{" in code:
                    started = True
                if started and depth <= 0:
                    break
                j += 1
            i = j
        i += 1
