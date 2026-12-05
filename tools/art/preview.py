# AKIM - sprite'lari oyunun koyu arka planinda kontak sayfasi olarak birlestirir
import sys, os, math
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SPR  = os.path.join(ROOT, "Assets", "_Project", "Art", "Generated", "Sprites")
OUT  = os.path.join(ROOT, "docs", "art-preview")
BG, GRID, TEXT = (6,10,20), (18,26,46), (160,200,220)

def load_font(sz):
    for p in (r"C:\Windows\Fonts\segoeui.ttf", r"C:\Windows\Fonts\arial.ttf"):
        if os.path.exists(p):
            return ImageFont.truetype(p, sz)
    return ImageFont.load_default()

def sheet(names, cell=256, cols=4, title="AKIM", out="preview.png", pad=18):
    rows = math.ceil(len(names)/cols)
    head, label = 54, 26
    W = cols*(cell+pad)+pad
    H = head + rows*(cell+pad+label)+pad
    img = Image.new("RGB", (W,H), BG)
    d = ImageDraw.Draw(img)
    for x in range(0, W, 32): d.line([(x,0),(x,H)], fill=GRID)
    for y in range(0, H, 32): d.line([(0,y),(W,y)], fill=GRID)
    d.text((pad, 16), title, font=load_font(26), fill=(124,255,178))
    f = load_font(15)
    for i, n in enumerate(names):
        p = os.path.join(SPR, n+".png")
        cx = pad + (i%cols)*(cell+pad)
        cy = head + (i//cols)*(cell+pad+label)
        d.rectangle([cx-1,cy-1,cx+cell,cy+cell], outline=(28,40,64))
        if os.path.exists(p):
            s = Image.open(p).convert("RGBA")
            s.thumbnail((cell,cell), Image.LANCZOS)
            img.paste(s, (cx+(cell-s.width)//2, cy+(cell-s.height)//2), s)
        else:
            d.text((cx+8, cy+8), "YOK", font=f, fill=(255,59,107))
        d.text((cx+2, cy+cell+5), n, font=f, fill=TEXT)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, out)
    img.save(path)
    print(path, img.size)

if __name__ == "__main__":
    args = sys.argv[1:]
    if args and args[0] == "--group":
        pre = args[1]
        names = sorted(f[:-4] for f in os.listdir(SPR) if f.endswith(".png") and f.startswith(pre))
        sheet(names, cols=min(4,max(1,len(names))), title="AKIM  /  "+pre, out=pre.rstrip('_')+".png")
    else:
        names = sorted(f[:-4] for f in os.listdir(SPR) if f.endswith(".png"))
        sheet(names, title="AKIM  /  tum sprite'lar", out="all.png")
