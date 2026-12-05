# -*- coding: utf-8 -*-
"""Veri varliklarindaki (.asset) oyuncuya gorunen metinleri toplar (UTF-8 dosyaya yazar)."""
import glob, io, os, re, sys, json

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(ROOT, "Assets", "_Project", "Data")
FIELDS = ("title", "description", "displayName", "subtitle", "tagline", "boonText", "costText", "flavor")
LINE = re.compile(r"^\s+(%s): (.*)$" % "|".join(FIELDS))


def decode(v):
    v = v.strip()
    if v.startswith('"') and v.endswith('"'):
        v = v[1:-1]
        v = v.encode("latin-1", "backslashreplace").decode("unicode_escape")
        try:
            v = v.encode("latin-1").decode("utf-8")
        except UnicodeError:
            pass
    elif v.startswith("'") and v.endswith("'"):
        v = v[1:-1].replace("''", "'")
    return v


out = set()
for f in glob.glob(os.path.join(DATA, "**", "*.asset"), recursive=True):
    lines = io.open(f, encoding="utf-8").read().split("\n")
    i = 0
    while i < len(lines):
        m = LINE.match(lines[i])
        if m:
            v = m.group(2)
            # cok satirli tirnakli deger
            while v.startswith('"') and not (v.rstrip().endswith('"') and len(v.strip()) > 1) and i + 1 < len(lines):
                i += 1
                v += " " + lines[i].strip()
            s = decode(v)
            if s and re.search("[A-Za-zÇĞİÖŞÜçğıöşü]", s):
                out.add(s)
        i += 1

dest = sys.argv[1] if len(sys.argv) > 1 else "data_strings.txt"
io.open(dest, "w", encoding="utf-8").write("\n".join(sorted(out)))
print(len(out), "metin ->", dest)
