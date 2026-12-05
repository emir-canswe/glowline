# -*- coding: utf-8 -*-
"""
Bir TTF yazi tipinin Turkce harfleri gercekten tasiyip tasimadigini olcer.

Ilk secilen baslik fontu (Orbitron) "latin-ext destekli" sanilmisti ama
G, I ve S'nin Turkce halleri yoktu. Yeni font eklemeden once bunu calistir:

    python tools/font_check.py yol/Font.ttf [baska.ttf ...]
"""
import struct, sys, glob, os

NEED = "ÇĞİÖŞÜçğıöşüÂâ"


def codepoints(path):
    data = open(path, "rb").read()
    num = struct.unpack(">H", data[4:6])[0]
    tables = {}
    for i in range(num):
        tag, _, off, length = struct.unpack(">4sIII", data[12 + i * 16: 28 + i * 16])
        tables[tag.decode("latin-1")] = (off, length)
    off, _ = tables["cmap"]
    n = struct.unpack(">H", data[off + 2: off + 4])[0]
    found = set()
    for i in range(n):
        _, _, sub = struct.unpack(">HHI", data[off + 4 + i * 8: off + 12 + i * 8])
        s = off + sub
        fmt = struct.unpack(">H", data[s:s + 2])[0]
        if fmt == 4:
            segx2 = struct.unpack(">H", data[s + 6:s + 8])[0]
            seg = segx2 // 2
            ends = struct.unpack(f">{seg}H", data[s + 14: s + 14 + segx2])
            starts = struct.unpack(f">{seg}H", data[s + 16 + segx2: s + 16 + 2 * segx2])
            deltas = struct.unpack(f">{seg}h", data[s + 16 + 2 * segx2: s + 16 + 3 * segx2])
            ro_base = s + 16 + 3 * segx2
            ros = struct.unpack(f">{seg}H", data[ro_base: ro_base + segx2])
            for k in range(seg):
                for c in range(starts[k], ends[k] + 1):
                    if c == 0xFFFF:
                        continue
                    if ros[k] == 0:
                        gid = (c + deltas[k]) & 0xFFFF
                    else:
                        pos = ro_base + k * 2 + ros[k] + (c - starts[k]) * 2
                        gid = struct.unpack(">H", data[pos:pos + 2])[0]
                        if gid:
                            gid = (gid + deltas[k]) & 0xFFFF
                    if gid:
                        found.add(c)
        elif fmt == 12:
            ng = struct.unpack(">I", data[s + 12:s + 16])[0]
            for g in range(ng):
                a, b, _ = struct.unpack(">III", data[s + 16 + g * 12: s + 28 + g * 12])
                found.update(range(a, b + 1))
    return found


if __name__ == "__main__":
    ok = True
    for pattern in sys.argv[1:]:
        for f in glob.glob(pattern):
            missing = [ch for ch in NEED if ord(ch) not in codepoints(f)]
            ok &= not missing
            print(f"{os.path.basename(f):30s} {'TAM' if not missing else 'EKSIK: ' + ''.join(missing)}")
    sys.exit(0 if ok else 1)
