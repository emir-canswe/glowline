# -*- coding: utf-8 -*-
"""
Oyundaki oyuncuya gorunen Turkce metinleri toplar (C# string sabitleri).
Ingilizce ceviri tablosunu (Assets/_Project/Resources/loc_en.txt) eksiksiz
tutmak icin: yeni metin eklenince calistir, eksik satirlari listeler.

    python tools/loc_extract.py            -> eksikleri yazar
    python tools/loc_extract.py --all      -> butun adaylari yazar
"""
import glob, io, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = os.path.join(ROOT, "Assets", "_Project")
LIT = re.compile(r'(?<!@)\$?"((?:[^"\\]|\\.)*)"')
SKIP_LINE = ("Debug.Log", "Check(", "MenuItem", "DisplayProgressBar", "DisplayDialog",
             "LoadAssetAtPath", "Shader.Find", "GameObject.Find", "CreateRect(", "Find(\"",
             "AssetDatabase", "PropertyToID", "SetFloat", "SetColor", "Kit(", "Get(sprites")
TR = re.compile(r"[ÇĞİÖŞÜçğıöşü]")


def candidates():
    out = set()
    files = glob.glob(os.path.join(P, "Scripts", "**", "*.cs"), recursive=True) + \
        glob.glob(os.path.join(P, "Editor", "*.cs"))
    for f in files:
        if "Verify" in f:
            continue
        for line in io.open(f, encoding="utf-8"):
            t = line.strip()
            if t.startswith("//") or any(k in t for k in SKIP_LINE):
                continue
            for m in LIT.finditer(line):
                s = m.group(1)
                if len(s) < 2 or s.startswith("[AKIM]") or s.startswith("Assets/"):
                    continue
                if re.fullmatch(r"[a-z_0-9.]+", s):          # kimlik (kuf, ui_fill...)
                    continue
                if re.fullmatch(r"[A-Za-z]+[A-Z][A-Za-z]*", s) and not TR.search(s):  # CamelCase ad
                    continue
                if TR.search(s) or re.search(r"\b[A-Z]{3,}\b", s) or (" " in s and re.search("[a-z]", s)):
                    out.add(s)
    return out


def table():
    path = os.path.join(P, "Resources", "loc_en.txt")
    d = {}
    if os.path.exists(path):
        for line in io.open(path, encoding="utf-8"):
            if "\t" in line and not line.startswith("#"):
                k, v = line.rstrip("\n").split("\t", 1)
                d[k] = v
    return d


if __name__ == "__main__":
    c = sorted(candidates())
    if "--all" in sys.argv:
        print("\n".join(c))
    else:
        t = table()
        miss = [s for s in c if s not in t]
        print("\n".join(miss))
        print(f"# {len(miss)} eksik / {len(c)} aday", file=sys.stderr)
