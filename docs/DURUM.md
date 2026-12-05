# AKIM — Proje Durumu

Son güncelleme: 2026-11-06

---

## Tek bakışta

| Aşama | Durum |
|---|---|
| **1 — Oynanabilir çekirdek** | ✅ Tamam |
| **2 — İçerik** | ✅ Tamam (Sefer modu ve Kalıntılar dâhil) |
| **3 — Görsel cila** | ✅ Tamam |
| **4 — Meta ve menüler** | ✅ Tamam (yıldız sistemi dâhil) |

**Doğrulama:** derleme **0 hata** · kurulum doğrulaması **1022 kontrol, 0 hata** · play-mode testleri **22/22**.

**APK hazır (yenilenmiş sürüm):** `Build/AKIM.apk` (32.0 MB, ARM64/IL2CPP, dikey, Vulkan+GLES3). Sıradaki tek iş: **telefonda test**. Bkz. [KURULUM.md](KURULUM.md#telefona-almak-android).

![Oyun](art-preview/ingame.png)
![Menü](art-preview/menu.png)
![Sefer](art-preview/sefer.png)
![Kalıntı](art-preview/kalinti.png)
![Zafer](art-preview/zafer.png)
![Olum](art-preview/olum.png)
![Cekirdek Odasi](art-preview/cekirdek.png)
![Araclar](art-preview/araclar.png)

---

## Oyunda ne var

**Çekirdek oynanış**
Floating joystick, ivmeli hareket, otomatik ateş. Düşmanlar kameranın hemen dışındaki halkada doğuyor, zamanla hızlanıyor ve güçleniyor. XP kristalleri mıknatısla çekiliyor; seviye atlayınca zaman duruyor ve üç kart çıkıyor.

**İki mod**
- **SONSUZ** — hedefsiz, ne kadar dayanırsan. Boss'lar 5./10./15./20. dakikada.
- **SEFER** — 24 el yapımı seviye, 4 bölge, 3 yıldız hedefi.

**10 silah, 10 ayrı arketip**
Kıvılcım Tabancası · Yörünge Bıçakları · Zincir Yıldırım (atlama başına hasarı *artar*) · Nabız · Dron (kendi hedefini seçer) · Fener (yavaş döner, düşmanı önüne sürüklemen gerekir) · Işık Mayınları (bekleme sayacına değil *kat ettiğin yola* bağlı) · Prizma Kırığı (dönüşte iki kat) · Tekillik · Yankı (son 3 saniyedeki öldürmeyle güçlenir).

**10 evrim + rezonans**
Taban silah max + belirli pasif → tek altın kart. Dört rezonans etiketi; aynı etiketten üç parça toplayınca gizli bonus açılıyor ve ekranda bildirim çıkıyor.

**10 düşman**
Küf (sürü) · Tırmık (telegraflı atılım) · Mitoz (bölünen) · Tükürük (menzilli) · Zırh (önden vurulmaz) · Sülük (yapışıp can emer) · Kuluçka (yavru doğuran, sabit) · Karartı (menzil kısaltan aura) · Yansıma (mermi yansıtan elit) · Pas Devi (ölünce asit bırakan elit).

**4 boss**
ŞALTER — dönen lazer kolları, boşluklu şok halkaları, sürü çağırma.
KORO — üç bağlı küre, aralarında lazer bağ, daralan üçgen.
SÜLÜK KRALİÇE — hat hücumu + asit izi, gömülüp telegraflı çıkış, yavrulama.
SIFIR — spiral mermi, arenayı söndüren karanlık fazı, hareketini taklit eden üç kopya.

**Sefer — 24 seviye**
Devre Mahallesi → Pas Kanalları → Yuva → Çekirdek. Her seviyenin kendi dalga tablosu var; genel dakika kapıları kısa seviyelerde devre dışı bırakıldı, yoksa geç gelen düşmanlar hiç çıkmıyordu.

Altı modifier kuralı bozuyor: **Karanlık Kuşatma** (ışığın yarısı söner), **Sel** (×1.6 düşman / ×0.55 can), **Tek Kurşun** (1 can, ×3 hasar), **Mıknatıs Yok**, **Fırtına**, **Elit Akını**.

Yıldızlar: 1 = bitir · 2 = hasar sınırının altında kal · 3 = öldürme hedefini tuttur. Zafer ekranı yıldızları sırayla getiriyor ve **kaçırdığın yıldızın sebebini yazıyor** — "2/3" demek tek başına oyuncuya ne yapacağını söylemiyor.

**Kalıntılar — "neyi feda edersin?"**
Koşu boyunca süren, bedeli olan 8 güç. Teklif: Sonsuz'da 4./9./14./19. dakika, Sefer'de seviye süresinin %45'inde. Ekranda 2 kalıntı + **DOKUNMA**; kartın üst yarısı yeşil (armağan), alt yarısı kırmızı (bedel). Alınanlar HUD'ın sol üstünde şerit olarak duruyor — bedel kalıcı olduğu için gizlenmiyor.

Örnek: *Kırık Lens* hasar +%35 ama ışık yarıçapı −%40 · *Cam Zırh* ilk 3 vuruşu yutar ama sonrasında alınan hasar +%25 · *Kan Devresi* her 12 öldürmede 1 can ama saniyede yarım can sızar.

**Görsel ve his**
"Karanlık ışığı yer": düşman baskısı arttıkça arena kararıyor, öldürme anında parlıyor. Partikül efektleri, hit-stop, ekran sarsıntısı, hasar sayıları, bildirim şeridi, haptik.

**Menü ve kalıcı ilerleme**
Ana menü (SONSUZ / SEFER / ARAÇLAR / ÇEKİRDEK ODASI / AYARLAR), araç seçimi (3'ü altınla açılıyor), Çekirdek Odası (8 kalıcı düğüm), ayarlar. Otomatik kayıt; yıldızlar da kayıtta.

---

## Nasıl çalıştırılır

```
Assets/_Project/Scenes/01_MainMenu.unity  →  Play
```

Komut satırından doğrulama:

```bash
powershell -File tools/unity_run.ps1 -Method Akim.EditorTools.AkimVerify.Verify -Log verify.log
```

```bash
powershell -File tools/unity_test.ps1
```

Üçünü birden (kurulum → doğrulama → testler):

```bash
powershell -File tools/full_check.ps1
```

Telefon için APK:

```bash
powershell -File tools/unity_run.ps1 -Method Akim.EditorTools.AkimAndroidBuild.BuildApk -Log apk.log
```

Detay: [KURULUM.md](KURULUM.md) · Tasarım: [GDD.md](GDD.md)

---

## Kalan işler

**Sıradaki**
- **Gerçek cihazda test ve 60 FPS profillemesi** — `Build/AKIM.apk` hazır, telefona kurup bakılacak.
  Bakılacaklar: joystick hissi ve ölü bölge, 50+ düşmanda kare hızı, boss fazlarında takılma,
  çentikli ekranda HUD'un güvenli alanda kalması, pil ısınması.

**Cila**
- Zincir combo ekran efekti, boss girişinde letterbox
- Işık Kuyusu (GDD §8.2) ve Yeni Oyun+ katmanı
- Ses dosyaları — sistem hazır, 29 olayın klipleri boş. `Assets/_Project/Data/Audio/AudioBank.asset` içine sürüklemek yeterli, kod değişmiyor.

---

## Doğrulama disiplini

Bu projede "derlendi" ile "çalışıyor" aynı şey değil. Dört katman var:

1. `tools/lint_cs.py` — yapısal tarama (parantez dengesi, namespace, dosya başına tek MonoBehaviour)
2. **Batch derleme + `AkimVerify`** — 882 kontrol; "MetaProgression GameManager ile aynı GameObject'te olamaz", "her kalıntının ölçülebilir bir bedeli olmalı" gibi değişmezleri kodla sabitliyor
3. **PlayMode testleri** — bütün silahları zorla kuşanıyor, dört boss'u çağırıyor, sekiz kalıntıyı alıyor, Sefer zaferini koşturuyor
4. **Ekran görüntüleri** — sekiz ekranın da karesi `docs/art-preview/` altına yazılıyor: menü, oyun içi, Sefer haritası, kalıntı seçimi, zafer, ölüm, Çekirdek Odası, araçlar

---

## Telefon testinden sonra: his + arayüz yenilemesi

İlk APK telefonda (Galaxy A24, 1080×2340) denendi ve dört şikâyet geldi: vuruş hissi yok, hareket hantal, düşmanlar üste yığılıyor, ekran boş ve ölü; ayrıca yazı tipleri kötü. Hepsinin somut bir sebebi vardı:

| Şikâyet | Asıl sebep | Düzeltme |
|---|---|---|
| Hareket hantal | Simülasyon 50 Hz sabit adımda, ekran 60 Hz → sürekli mikro takılma. Üstel yumuşatma "sünger" his veriyordu. Joystick analogdu: tam hız için 110 px sürüklemek gerekiyordu | Oyuncu, düşman ve boss `Update`'te; sabit ivme (0→tam hız ~0.07 sn); joystick küçük eşikten sonra tam hız, taban parmağı izliyor |
| Vuruş hissi yok | Dikey ekranda yatay görüş 5.5 birim, menzil 7.5 → vuruşlar **ekran dışında**. Başlangıç silahı 0.8 sn'de tek mermi. Vuruş kıvılcımı prefab'ı üretilip **hiç doğurulmuyordu** | Kamera genişliğe göre (10 birim); silah 0.34 sn; her isabette kıvılcım, namlu parlaması, büyük ölüm patlaması, konturlu hasar sayıları |
| Düşmanlar yığılıyor | Düşmanlar oyuncunun **merkezine** yürüyordu; ayırma mesafesi görselden dardı; saniyede 1.6 doğum vs 0.6 öldürme | Düşman oyuncunun içine giremiyor; aralık ×1.35; darbe alınca çevre geri püskürtülüyor; ilk düşman tek mermide ölüyor |
| Ekran boş ve ölü | Çemberde doğum → yandan gelenler 6-7 birim boşa yürüyordu; ızgara neredeyse görünmüyordu | Görüş dikdörtgeninin kenarında doğum; parlak ızgara; dünya uzayında ışık zerreleri (hareket edince geride kalır) |
| Yazı tipleri kötü | Her şey Unity'nin varsayılan LiberationSans'ı; paneller varsayılan UI sprite'ı; joystick **iki düz kare** | Michroma (başlık) + Chakra Petch (arayüz), ikisi de OFL; kırpık köşeli arayüz kiti; çizilmiş logo ve joystick; **gerçek Türkçe** (201 metin) |

Not: ilk seçilen başlık fontu Orbitron'da Ğ, İ ve Ş yoktu — "latin-ext destekliyor" varsayımı yanlıştı. Artık doğrulama her yazı tipinin Türkçe harfleri üretebildiğini ölçüyor.

---

## Bu turda yakalanan gerçek hatalar

Sefer ve Kalıntılar yazılırken, **mevcut kodda** iki ciddi hata ortaya çıktı:

1. **Sonuç ekranı hiç çalışmıyordu.** `ResultPanel`'in kökü sahnede kapalı bırakılmıştı. Kapalı bir nesnede `OnEnable` hiç çalışmaz, yani panel `RunEnded`/`RunWon` olaylarına **abone bile olamıyordu** — ne ölüm ekranı ne zafer ekranı açılırdı. Hiçbir hata vermiyordu. Artık kök açık kalıyor, görünürlüğü yalnızca `CanvasGroup` taşıyor ve doğrulama bunu ayrıca kontrol ediyor.
2. **Ölünce altın kazanılmıyordu.** `MetaProgression.SubmitRun` imzası `(id, süre, öldürme, SEVİYE, ALTIN)` iken ölüm yolunda **altın ve seviye ters** veriliyordu: oyuncunun kasasına altın yerine "seviye kadar" (1–2) altın yazılıyordu. Koşuların çoğu ölümle bittiği için meta ilerleme pratikte hiç işlemiyordu. Artık `Olumde_Kazanilan_Altin_Kayda_Gider` testi bunu ölçüyor.

Ayrıca ekran kareleri üç kez yanlış alındı (bkz. GDD §10.4b): `CanvasScaler` batch modda `Screen.width/height`'e baktığı için kareler telefondaki yerleşimle alakasız çıkıyor, "Sefer haritası bozuk" sanılıyordu. Doğru yöntem canvas'ı dünya uzayında 1080×1920 birim yapıp kendi kamerasıyla çizmek.

Bunların dışında kare yakalama düzeldikten sonra görülüp düzeltilen yerleşim hataları: Araçlar panelinde son kartın GERİ butonuyla çakışması, Sefer karelerinde kilidin numaranın üstüne binmesi, XP barındaki seviye yazısının okunmaması, menüde başlık ile butonlar arasındaki aşırı boşluk, kilitli araçların tanıtım yazısının hiç görünmemesi.

---

## Önceki turda yakalanan gerçek hatalar

Doğrulama ve testler yazılmasaydı gözden kaçacak olanlar:

1. `RequireComponent` ikinci bir `PlayerHealth` yaratıyordu → hasar flash'ı hiç çalışmayacaktı
2. `VolumeProfile` efektleri diske yazılmıyordu → Bloom sessizce kayboluyordu
3. `TrailRenderer` materyali asset değildi → mermi izi macenta çıkıyordu
4. URP'de `Camera.Render()` eksik kare üretiyordu
5. Kristal/altın prefab boyutunu kaybediyordu → 3 kat büyük görünüyorlardı
6. **`MetaProgression` `[Systems]` üzerindeydi; singleton koruması sahne geçişinde bütün oyun sistemlerini siliyordu** → oyun açılıyor ama oyuncu hiç doğmuyordu
7. `RectMask2D` + `ScrollRect`, ilklenmemiş TextMeshPro nesnelerinde Unity'nin kendi kodunda patlıyordu
8. **TextMeshPro kaynakları hiç içe aktarılmamıştı** → oyundaki *bütün yazılar görünmez*di. `AssetDatabase.ImportPackage` asenkron çalışıyor ve batch modda Unity kapanmadan bitmiyor. Hiçbir hata vermiyordu.

3, 4, 5 ve 8'i yalnızca **ekran görüntüsü** yakaladı; 6 ve 7'yi yalnızca **play-mode testleri**.

8 numara en sinsisiydi: kurulum "başarılı" diyordu, kontroller geçiyordu, testler yeşildi — ama menü karesinde butonlar vardı, yazılar yoktu. Artık doğrulama bunu da kontrol ediyor.
