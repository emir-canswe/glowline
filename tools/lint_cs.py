# AKIM - C# kaynaklarinda kaba yapisal kontrol.
# Unity olmadan derleyemedigimiz icin en sik kirilma noktalarini tarar:
#   - parantez / suslu parantez dengesi
#   - namespace eksikligi
#   - MonoBehaviour sinif adinin dosya adiyla eslesmesi (Unity bunu zorunlu tutar)
import os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "_Project")


def strip_code(s: str) -> str:
    """Yorumlari ve string sabitlerini temizler; sayim dogru olsun diye."""
    s = re.sub(r'/\*.*?\*/', '', s, flags=re.S)
    s = re.sub(r'//[^\n]*', '', s)
    s = re.sub(r'@"(?:[^"]|"")*"', '""', s)
    s = re.sub(r'"(?:\\.|[^"\\])*"', '""', s)
    s = re.sub(r"'(?:\\.|[^'\\])'", "'x'", s)
    return s


def main() -> int:
    problems = []
    files = []
    for dirpath, _, names in os.walk(ROOT):
        for n in names:
            if n.endswith(".cs"):
                files.append(os.path.join(dirpath, n))

    mono_count = 0
    for f in sorted(files):
        rel = os.path.relpath(f, os.path.dirname(ROOT)).replace("\\", "/")
        code = strip_code(open(f, encoding="utf-8").read())

        if code.count("{") != code.count("}"):
            problems.append(f"{rel}: suslu parantez dengesiz ({code.count('{')} / {code.count('}')})")
        if code.count("(") != code.count(")"):
            problems.append(f"{rel}: parantez dengesiz ({code.count('(')} / {code.count(')')})")
        if not re.search(r'\bnamespace\s+Akim', code):
            problems.append(f"{rel}: 'namespace Akim.*' yok")

        base = os.path.splitext(os.path.basename(f))[0]
        classes = re.findall(r'\bclass\s+(\w+)\s*:\s*([^{\n]+)', code)
        monos = [name for name, bases in classes if "MonoBehaviour" in bases]
        if monos:
            mono_count += 1
            if base not in monos:
                problems.append(f"{rel}: MonoBehaviour {monos} dosya adiyla ({base}) eslesmiyor")
            if len(monos) > 1:
                problems.append(f"{rel}: ayni dosyada birden fazla MonoBehaviour: {monos}")

    print(f"{len(files)} C# dosyasi tarandi ({mono_count} MonoBehaviour dosyasi).")
    if problems:
        print("\nSORUNLAR:")
        for p in problems:
            print("  -", p)
        return 1

    print("Temiz: parantezler dengeli, namespace'ler yerinde, her MonoBehaviour kendi dosyasinda.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
