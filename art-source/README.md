# AKIM — Sanat Kaynakları

Buradaki `.svg` dosyaları oyunun **kaynak çizimleridir**. Unity bu klasörü görmez; `tools/art/render.mjs` bunları PNG'ye basar ve çıktılar `Assets/_Project/Art/Generated/Sprites/` altına gider.

## Komutlar

Tüm sprite'ları yeniden bas:
```bash
node tools/art/render.mjs
```

Sadece bir grubu bas (önek eşleşmesi):
```bash
node tools/art/render.mjs enemy_
```

Kontak sayfası üret (koyu oyun zemininde, hepsi bir arada):
```bash
python tools/art/preview.py
```

Tek bir grubun kontak sayfası:
```bash
python tools/art/preview.py --group boss_
```

İlk kurulumda bir kez:
```bash
cd tools/art && npm install
```

## Adlandırma

| Önek | İçerik | Çıktı boyutu |
|---|---|---|
| `craft_` | Oyuncu araçları | 256 |
| `enemy_` | Normal düşmanlar | 192 |
| `elite_` | Elit düşmanlar | 224 |
| `boss_` | Boss'lar | 512 |
| `wicon_` | Silah ikonları | 128 |
| `picon_` | Pasif yükseltme kartı ikonları | 128 |
| `ricon_` | Kalıntı kartı ikonları | 128 |
| `ui_` | Arayüz parçaları (yıldız, kilit) | 128 |
| `proj_` | Mermiler | 64 |
| `pick_` | Toplanabilirler | 96 |
| `fx_` | Efekt sprite'ları | 128 |

Boyutlar `art-source/manifest.json` içinde öneke göre tanımlı; tek bir sprite'a özel boyut vermek için `sizes` bölümüne adını yaz. Her şey **2x supersample** ile basılır.

## Çizim kuralları

1. **Tuval:** `viewBox="0 0 256 256"` (boss'larda 512). Obje ortalı, kenarlarda parlama için ~%10 boşluk.
2. **Yön:** her varlık **yukarı bakar** çizilir. Unity yönü koda göre döndürür.
3. **Işık yönü:** sol-üst. Rim light sol-üst kenarlarda, alt kenarlar koyu.
4. **Değer basamağı:** koyu taban → orta plaka → açık kenar. Düz tek renk kullanma.
5. **Emisif çekirdek:** her varlıkta tek bir parlak odak noktası olsun.
6. **Parlama:** sprite'a sadece *iç* parlama bas (`feGaussianBlur` ile yumuşak katman). Dış hale Unity'de URP Bloom'dan gelecek — SVG'ye kocaman hale koyma, iki kere parlar.
7. **Simetri:** araçlarda `<g id="half">` + `<use transform="translate(256,0) scale(-1,1)">` ile sağ yarıyı aynala. Düşmanlarda asimetri serbest, hatta tercih edilir.

## Renk paleti

| Rol | Kod |
|---|---|
| Arka plan | `#060A14` |
| Izgara | `#121A2E` |
| Oyuncu / ışık | `#7CFFB2` |
| Mermi / ısı | `#FFE066` |
| XP | `#2EE6FF` |
| Altın | `#FFC447` |
| Düşman (normal) | `#8B5CF6` |
| Düşman (tehlikeli) | `#FF3B6B` |
| Elit / kalkan | `#9BD4FF` |
| Boss | `#FF6A00` |

**Kural:** oyuncuya ait her şey yeşil-sarı, düşmana ait her şey mor-kırmızı. Oyuncu kaosun ortasında "bu bana zarar verir mi?" sorusunu renkten cevaplamalı.
