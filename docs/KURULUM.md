# AKIM — Kurulum ve Çalıştırma

Dört aşama da bitti **ve kurulum zaten çalıştırıldı.** Proje derlendi, asset'ler üretildi, iki sahne de kuruldu.

- Unity sürümü: **6000.3.25f1** (`%USERPROFILE%\Unity\Hub\Editor\`)
- Android Build Support: kurulu (OpenJDK + SDK + NDK dâhil)
- Derleme: `Assembly-CSharp.dll` + `Assembly-CSharp-Editor.dll`, **sıfır hata**
- Kurulum doğrulaması: **882 kontrol, 0 hata**
- Play-mode testleri: bütün silahlar, dört boss, sekiz kalıntı ve Sefer zaferi gerçekten koşturuluyor
- Ekran kareleri: `docs/art-preview/` (menü, oyun içi, Sefer haritası, kalıntı seçimi, zafer ekranı)

---

## 1. Projeyi aç ve oyna

Unity Hub → **Add** → **Add project from disk**:

```
<projenin klonlandigi klasor>
```

Sonra **menü sahnesini** aç ve **Play**'e bas:

```
Assets/_Project/Scenes/01_MainMenu.unity
```

Menüden araç seçebilir, Çekirdek Odası'nda altın harcayabilir, ayarları değiştirebilirsin. **SONSUZ** oyunu başlatır.

Doğrudan oyuna girmek istersen `Assets/_Project/Scenes/02_Game.unity` sahnesini aç — o zaman Inspector'daki **GameManager > Character** alanındaki araç kullanılır.

- **Editörde:** WASD veya ok tuşlarıyla hareket
- **Telefonda / Simulator'de:** ekranın herhangi bir yerine bas, joystick orada belirir

Game penceresini **Portrait (1080×1920)** çözünürlüğe alman görsel olarak doğru sonucu verir.

> Kurulum sırasında Active Input Handling "Both" olarak ayarlandı. Unity'yi ilk kez açtığında yeniden başlatma isteyebilir — onayla.

---

## 2. Kurulumu yeniden çalıştırmak

İçeriği değiştirdiysen veya sahneyi sıfırlamak istiyorsan:

```
Tools > AKIM > Her Seyi Kur
```

| Adım | Ne yapar |
|---|---|
| 1 | Proje ayarları: dikey ekran kilidi, Linear renk uzayı, Android/IL2CPP/ARM64, Input System |
| 2 | URP 2D boru hattı oluşturur ve atar |
| 3 | TextMeshPro kaynaklarını içe aktarır |
| 4 | `Art/Generated/Sprites` altındaki 54 PNG'yi sprite olarak içe aktarır |
| 5 | Karakter, silah, düşman ve yükseltme ScriptableObject'lerini üretir |
| 6 | Oyuncu, düşman, mermi, kristal, hasar yazısı prefab'larını kurar |
| 7 | `02_Game` sahnesini kamera, ışık, post-processing ve tüm arayüzle birlikte kurar |

Diğer komutlar:

| Menü | Ne yapar |
|---|---|
| `Tools > AKIM > Kurulumu Dogrula` | Sahneyi açıp bağlı olması gereken her referansı tek tek kontrol eder, konsola rapor basar |
| `Tools > AKIM > Sadece Sprite'lari Yenile` | PNG'leri yeniden içe aktarır |
| `Tools > AKIM > Sadece Sahneyi Yeniden Kur` | Sahneyi sıfırdan kurar |

## 3. Unity'yi kapatmadan komut satırından çalıştırmak

Editörü açmadan derleme/kurulum/doğrulama yapmak için:

```bash
powershell -File tools/unity_run.ps1 -Log build.log
```

```bash
powershell -File tools/unity_run.ps1 -Method Akim.EditorTools.AkimVerify.Verify -Log verify.log
```

Script önceki Unity örneğinin çıkmasını bekler (aksi hâlde proje kilidi yüzünden hata alırsın) ve sonunda derleme hatalarını özetler.

**Duman testi** (oyunu gerçekten oynatıp hata çıkıyor mu bakar):

```bash
powershell -File tools/unity_test.ps1
```

Çalışan testler:

| Test | Ne doğrular |
|---|---|
| `Oyun_On_Saniye_Hatasiz_Akar` | 10 saniye oynanışta hiç error/exception yok |
| `Oyuncu_Ve_Sistemler_Sahnede_Olusur` | Araç ve sistemler kuruluyor |
| `Dusmanlar_Dogar_Ve_Oyuncuya_Yaklasir` | Dalga sistemi çalışıyor |
| `Mermi_Uretilir` | Otomatik ateş çalışıyor |
| `Butun_Silahlar_Kusanilinca_Hatasiz_Calisir` | **10 silahın hepsi** zorla kuşandırılıp çalıştırılıyor |
| `Butun_Bosslar_Hatasiz_Calisir` | **4 boss** sırayla çağrılıp saldırı fazları döndürülüyor |
| `Menu_Panelleri_Hatasiz_Gezilir` | Menünün bütün panelleri açılıp kapanıyor |
| `Yukseltme_Satin_Alinir_Ve_Diske_Yazilir` | Çekirdek Odası'ndan alım yapılıp **kayıt diske yazılıyor** |
| `Butun_Kalintilar_Hatasiz_Uygulanir` | **8 kalıntının hepsi** sırayla alınıp birlikte çalıştırılıyor |
| `Kalinti_Etkileri_Gercekten_Uygulanir` | Kırık Lens hasarı **ölçülerek** artırıyor mu, Cam Zırh vuruşu yutuyor mu |
| `Kalinti_Paneli_Acilip_Oyunu_Birakir` | Teklif paneli açılıp kapanıyor, `timeScale` 1'e dönüyor (oyun kilitlenmiyor) |
| `Sefer_Seviyesi_Zaferle_Bitebilir` | Sefer seviyesi kazanılıyor, yıldız hesaplanıp **diske yazılıyor** |
| `Olumde_Kazanilan_Altin_Kayda_Gider` | Ölünce koşudaki altın gerçekten kasaya geçiyor |
| `Sahne_Durumunu_Raporla` | Çalışan sahnenin gerçek durumunu loglar |
| `AkimUiShotTests` (8 test) | Sekiz ekranın da gerçek karesini üretir |

> **Dikkat:** Testler satın alma ve yıldız kaydını gerçekten diske yazıp sonra temizliyor, yani **bilgisayardaki oyuncu ilerlemesi sıfırlanır**. Telefondaki kayıt ayrıdır, etkilenmez.

Üçünü birden çalıştırmak için (kurulum → doğrulama → testler):

```bash
powershell -File tools/full_check.ps1
```

## 4. Oyna

```
Assets/_Project/Scenes/02_Game.unity
```

Sahneyi aç, **Play**'e bas.

- **Editörde:** WASD veya ok tuşlarıyla hareket
- **Telefonda / Simulator'de:** ekranın herhangi bir yerine bas, joystick orada belirir

Game penceresini **Portrait (1080×1920)** çözünürlüğe alman görsel olarak doğru sonucu verir.

---

## Sprite'ları değiştirmek

Çizimler `art-source/svg/` altında düzenlenebilir SVG dosyaları. Bir şeyi değiştirdikten sonra:

```bash
node tools/art/render.mjs
```

Sonra Unity'de:

```
Tools > AKIM > Sadece Sprite'lari Yenile
```

Detaylar: [art-source/README.md](../art-source/README.md)

---

## Oyunda ne var

**Oynanış**
- Floating joystick ile ivmeli hareket, araç gittiği yöne dönüyor ve hafif yana yatıyor
- **10 silah**, her biri ayrı arketip: Kıvılcım Tabancası, Yörünge Bıçakları, Zincir Yıldırım, Nabız, Dron, Fener, Işık Mayınları, Prizma Kırığı, Tekillik, Yankı
- **10 evrim**: taban silah max seviye + belirli pasif → tek altın kart
- **Rezonans**: aynı etiketten 3 parça toplayınca gizli bonus açılıyor, ekranda bildirim çıkıyor
- **10 düşman**: sürü, telegraflı atılım, bölünen, menzilli, kalkanlı, yapışıp can emen, yavru doğuran yuva, menzil kısaltan aura, mermi yansıtan elit, ölünce asit bırakan elit
- **4 boss**: ŞALTER (5. dk), KORO (10. dk), SÜLÜK KRALİÇE (15. dk), SIFIR (20. dk)
- Sandık, ortam tehlikeleri (asit alanları)
- XP kristalleri mıknatısla çekiliyor, seviye atlayınca oyun duruyor ve 3 kart çıkıyor
- Temas hasarı + i-frame, ölünce sonuç ekranı ve menüye dönüş

**Sefer (kampanya)**
- **24 el yapımı seviye, 4 bölge**: Devre Mahallesi → Pas Kanalları → Yuva → Çekirdek
- Her seviyenin **kendi dalga tablosu** var; genel dakika kapıları kısa seviyelerde devre dışı
- **6 modifier** kuralı bozuyor: Karanlık Kuşatma (ışığın yarısı), Sel (×1.6 düşman, ×0.55 can), Tek Kurşun (1 can / ×3 hasar), Mıknatıs Yok, Fırtına, Elit Akını
- **3 yıldız**: 1 = bitir, 2 = hasar sınırının altında kal, 3 = öldürme hedefini tuttur
- Kilit zinciri: bir seviyeyi bitirince sonraki açılır; yıldızlar kalıcı kaydediliyor
- Bölge sonlarında boss: 1-6 ŞALTER, 2-6 KORO, 3-6 SÜLÜK KRALİÇE, 4-6 SIFIR
- Zafer ekranı yıldızları sırayla getiriyor ve **kaçırdığın yıldızın sebebini** yazıyor

**Kalıntılar**
- Koşu boyunca süren, **bedeli olan** 8 güç — bkz. GDD §8.5
- Teklif anı: Sonsuz'da 4./9./14./19. dakika, Sefer'de seviye süresinin %45'inde
- Ekran: 2 kalıntı + **DOKUNMA**; kartın üst yarısı yeşil (armağan), alt yarısı kırmızı (bedel)
- Alınanlar HUD'ın sol üstünde şerit olarak duruyor — bedel gizlenmiyor

**Menü ve kalıcı ilerleme**
- Ana menü: **SONSUZ** / **SEFER** / araç seçimi / Çekirdek Odası / ayarlar
- **Çekirdek Odası**: 8 kalıcı yükseltme, altınla alınıyor, her koşuda geçerli
- Dört araçtan üçü altınla açılıyor (500 / 1200 / 2500)
- Kayıt otomatik; ayarlardan ses, titreşim ve ilerleme sıfırlama

**Ses**
- `AudioManager.Trigger(SfxId.X)` ile tek satırlık tetikleme; 26 ses olayı için çağrılar kodun içine yerleştirildi
- **Ses dosyası olmadan da çalışır** — klip bulunamazsa sessizce geçer, hata basmaz
- Dosya eklemek için: `Assets/_Project/Data/Audio/AudioBank.asset` içinde ilgili `SfxId` satırına klibi sürükle. Kod değişmez.
- Havuzlu 16 AudioSource, aynı sesin üst üste binmesini engelleyen minimum aralık, rastgele perde

**Işık — "karanlık ışığı yer"**
- Oyuncu arenanın tek gerçek ışık kaynağı (şiddet 2.4)
- Etrafındaki düşman sayısı arttıkça global ışık 1.25'ten 0.45'e iniyor, ızgara zemin de birlikte kararıyor
- Her öldürme anlık ışık parlaması, seviye atlama büyük patlama, boss girişinde ani kararma

**Hissiyat**
- Vuruşta beyaz flash, zıplayan hasar sayıları (kritikte büyük ve sarı)
- Hit-stop, perlin tabanlı ekran sarsıntısı (dönme dâhil)
- Can %15'in altına inince kısa yavaş çekim
- Seviye atlarken zaman yavaşlayıp duruyor, kartlar sırayla uçarak geliyor
- Bloom + vignette + hafif kromatik aberasyon
- Gecikmeli kırmızı can barı (ne kadar hasar aldığını gösterir)

**Altyapı**
- `Update` içinde `FindObjectOfType`/`GetComponent` **yok** — her şey `Services` üzerinden bir kez çözülüyor
- Düşmanlar ve mermiler kendi `Update`'ine sahip değil; merkezi yöneticiler tek döngüde sürüyor
- Uzamsal hash grid: "en yakın düşmanı bul" sorgusu 400 düşmanda bile ucuz
- Her şey havuzlu: düşman, mermi, kristal, altın, hasar yazısı, efekt
- Rigidbody2D yok; hareket ve çarpışma elle, ayırma (separation) kuvvetiyle sürü akıyor
- Tüm içerik ScriptableObject — yeni düşman/silah/kart eklemek kod gerektirmiyor

---

## Henüz **olmayanlar**

- Zincir combo ekran efekti, boss girişinde letterbox
- Işık Kuyusu (GDD §8.2) ve Yeni Oyun+ katmanı
- Ses dosyaları (sistem hazır, klipler boş — oyun sessiz çalışıyor, hata vermiyor)
- **Gerçek cihaz testi ve 60 FPS profillemesi** — sıradaki iş

---

## Telefona almak (Android)

Android Build Support, OpenJDK, SDK ve NDK bu makinede kurulu — ek indirme gerekmiyor.

Unity açıkken menüden:

```
Tools > AKIM > Android APK Uret
```

Komut satırından (Unity kapalıyken):

```
powershell -File tools\unity_run.ps1 -Method Akim.EditorTools.AkimAndroidBuild.BuildApk -Log apk.log
```

> İlk APK uzun sürer: IL2CPP bütün oyunu C++'a çevirip derliyor (15–30 dk). Sonraki derlemeler çok daha hızlı.

Sonuç: `Build/AKIM.apk`

**Uygulanan ayarlar** (elle girmene gerek yok, `AkimAndroidBuild.ApplySettings` koda gömülü):

| Ayar | Değer | Neden |
|---|---|---|
| Yönelim | Yalnız Portrait | Oyun dikey tasarlandı; otomatik dönüş kapalı |
| Paket adı | `com.akim.neonsurvivor` | Kurulum aracıyla aynı; farklı olsa telefona iki ayrı uygulama kurulurdu |
| Min SDK | 24 (Android 7.0) | Altında Vulkan ve ASTC sorun çıkarıyor |
| Mimari | ARM64, IL2CPP | Play Store zorunluluğu + performans |
| Grafik API | Vulkan → OpenGLES3 | GLES2 Linear renk uzayını desteklemiyor |
| Renk uzayı | Linear | Bloom'un doğru görünmesi için şart |
| vSync | Kapalı | 60 FPS hedefi kodda sınırlanıyor |
| Safe area | Çentik altına çiziliyor | UI'yi `SafeAreaFitter` koruyor |

Telefona kurmak için APK'yı cihaza kopyalayıp aç (bilinmeyen kaynaklara izin vermen gerekebilir), ya da USB hata ayıklama açıkken:

```
adb install -r Build/AKIM.apk
```

---

## Sorun giderme

**"The type or namespace name 'Light2D' could not be found"**
URP paketi henüz inmemiş. Window > Package Manager'dan *Universal RP*'nin kurulu olduğunu doğrula, Unity'yi yeniden başlat.

**Yazılar görünmüyor**
TextMeshPro kaynakları eksik demektir — bu durumda oyundaki *bütün* yazılar (HUD, hasar sayıları, kartlar, menü) sessizce kaybolur, hata bile vermez. Kurulum aracı bunu otomatik içe aktarıyor ve doğrulama ayrıca kontrol ediyor. Yine de olursa: `Window > TextMeshPro > Import TMP Essential Resources` çalıştır, sonra `Tools > AKIM > Her Seyi Kur` komutunu tekrarla.

**Ekran mor / pembe**
URP asset'i atanmamış. `Project Settings > Graphics > Default Render Pipeline` alanında `Assets/_Project/Rendering/Akim_URP.asset` olmalı. Yoksa `Assets > Create > Rendering > URP Asset (with 2D Renderer)` ile oluşturup oraya sürükle, kurulumu tekrar çalıştır.

**Joystick çalışmıyor**
Active Input Handling ayarı uygulandıktan sonra Unity yeniden başlatılmamış olabilir. Yeniden başlat ve kurulumu tekrarla.

**Hiç sprite yok**
`node tools/art/render.mjs` çalıştırılmamış. Önce `cd tools/art && npm install`, sonra proje kökünde `node tools/art/render.mjs`.
