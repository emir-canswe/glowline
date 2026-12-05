# Glowline: Neon Survivor

<p align="center"><img src="docs/store/feature_1024x500.png" alt="Glowline" width="720"></p>

Tek parmakla oynanan, dikey ekran **neon hayatta kalma** oyunu (Unity 6, Android).
Sürüden kaç, silahların kendiliğinden ateş etsin, her öldürmede güçlen — ışık sönmeden ne kadar dayanabilirsin?

*A one-thumb, portrait **neon survivor shooter** for Android, built with Unity 6.*

| | |
|---|---|
| <img src="docs/store/screenshots/en/01_savas.png" width="260"> | <img src="docs/store/screenshots/en/03_boss.png" width="260"> |

## Özellikler

- 10 silah ve 10 evrim, otomatik yükseltme (oyun hiç durmaz)
- 13 düşman türü (her 30 saniyede yeni bir tehdit), 4 boss
- 24 bölümlük sefer + sonsuz mod, kombolar, kalıntılar, kalıcı yükseltmeler
- Sentezlenmiş özgün müzik ve efektler (hazır/ücretli varlık yok)
- Türkçe ve İngilizce
- Çevrimdışı, reklamsız, veri toplamaz ([Gizlilik](docs/PRIVACY.md))

## Proje yapısı

| Klasör | İçerik |
|---|---|
| `Assets/_Project/Scripts` | Oyun kodu (Core, Player, Enemies, Weapons, UI, …) |
| `Assets/_Project/Editor` | Sahne/prefab/veri kurucuları, Android derleme, doğrulama |
| `Assets/_Project/Tests` | PlayMode testleri (duman, stres, boss, ekran görüntüleri) |
| `art-source/svg` | Elle çizilmiş vektör kaynaklar (sprite'lar buradan üretilir) |
| `tools/` | Sanat, ses, yerelleştirme ve derleme betikleri |
| `docs/` | Tasarım belgesi, durum, mağaza varlıkları |

## Kurulum ve derleme

Unity **6000.3.25f1** + Android Build Support gerekir.

```powershell
powershell -ExecutionPolicy Bypass -File tools\full_check.ps1                  # kurulum + doğrulama + testler
powershell -ExecutionPolicy Bypass -File tools\unity_run.ps1 -Method Akim.EditorTools.AkimAndroidBuild.BuildApk -Log build.log   # test APK
powershell -ExecutionPolicy Bypass -File tools\build_release.ps1               # Play Store paketi (.aab)
```

Varlık üretimi (Python 3 + numpy/scipy/Pillow, Node):

```powershell
node tools/art/render.mjs              # SVG -> sprite
python tools/art/gen_space_bg.py       # uzay zemini
python tools/audio/gen_audio.py        # efektler
python tools/audio/gen_music.py        # müzik
python tools/store/make_store_shots.py # mağaza ekran görüntüleri
python tools/loc_check.py              # çeviri kapsamı
```

## Yayın

Adım adım: [docs/store/PUBLISHING.md](docs/store/PUBLISHING.md) · Mağaza metinleri: [docs/store/LISTING.md](docs/store/LISTING.md)
