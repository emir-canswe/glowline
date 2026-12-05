# AKIM — Oyun Tasarım Belgesi (GDD)

> **Tagline:** *"Işık sönmeden ne kadar dayanabilirsin?"*
> Sürüm: 0.1 (tasarım onayı bekliyor) · Tarih: 2026-11-05 · Tür: 2D Survivor-like / Bullet Heaven · Platform: Android (dikey)

---

## 1. Oyunun Adı ve Kimliği

### 1.1 İsim

**AKIM** (alt başlık: *Son Çekirdek*). Mağaza adı: **AKIM: Neon Survivor**.

Neden bu isim: tek kelime, akılda kalıcı, hem "elektrik akımı" hem "akış/sel" anlamı taşıyor — hem oyunun elektrik-neon temasını hem de üstüne akan düşman selini anlatıyor. Türkçe-İngilizce ikisinde de telaffuz edilebilir.

### 1.2 Hikâye (oyunun ruhu — 3 cümle)

Dünya bir devre kartıydı ve şalteri indi. Şehrin bütün ışığı söndüğünde geriye sadece bir **Kıvılcım** kaldı: sen. Karanlık canlı ve açtır — adı **Kesinti** — ve yuttuğu her ışığı içinde taşır; onu öldürdüğünde o ışık geri döner, işte topladığın o kristaller.

Bu hikâye dekoratif değil, **mekaniği doğruluyor**:

| Hikâye | Mekanik karşılığı | Durum |
|---|---|---|
| Sen ışıksın | Oyuncu tek gerçek ışık kaynağı (Point Light2D, şiddet 2.4 — çevresindeki sprite'ları HDR'a çıkarıp bloom eşiğini aştırır) | ✅ |
| Karanlık ışığı yer | `LightDirector` oyuncunun 5.5 birim çevresindeki düşmanı sayar; 22 düşmanda global ışık 1.25'ten 0.45'e iner. Izgara zemin de birlikte kararır | ✅ |
| Ölen düşman ışığı salar | Her öldürmede ışık anlık +0.055 parlar, sönerek geri çekilir | ✅ |
| Seviye atlamak = güçlenen ışık | Seviye atlamada büyük ışık patlaması (+0.9) | ✅ |
| Boss gelince karanlık çöker | Boss girişinde arena bir anda kararır | ✅ |

**Oynanabilirlik sınırı:** taban aydınlık asla `minIntensity` (0.45) altına inmez ve doğrulama bunu kontrol eder — %30'un altı "okunamaz arena" sayılır ve hata verir.

**Bu, oyunun görsel imzası:** iyi oynadığında arena aydınlanır, boğulduğunda kararır. Oyuncu can barına bakmadan ne durumda olduğunu *görür*. (Not: kararma tamamen kozmetik — görünürlük asla oynanamaz seviyeye düşmez, taban aydınlık %35'in altına inmez.)

### 1.3 Görsel Kimlik

Referans prototipin yönü doğru ama **basit şekillerle yetinmiyoruz.** Hedef: **"çizilmiş neon-teknoloji illüstrasyonu"**. Her varlık elle çizilmiş, katmanlı bir obje — plaka plaka zırh, panel çizgileri, perçinler, iç gölge, tepeden gelen rim light ve emisif çekirdek. Daire-üçgen değil, **karakteri olan siluetler**.

Her sprite tek tek SVG olarak elle çizilir (`art-source/svg/`), oradan yüksek çözünürlüklü PNG'ye basılır. Ücretli asset yok, stok görsel yok — hepsi bu projeye ait. Ayrıntı için → [§10.5 Sanat Üretim Hattı](#105-sanat-üretim-hattı).

**Her çizimde uyulan 6 kural:**
1. **Değer basamakları:** her parçada koyu taban → orta plaka → açık kenar. Düz tek renk yok.
2. **Tek ışık yönü:** sol-üst. Rim light hep orada, alt kenar hep koyu. Bütün kadroda aynı.
3. **Plaka mantığı:** gövde tek parça değil; üst üste binen plakalar, aralarında koyu boşluk.
4. **Emisif çekirdek:** her varlığın "canlı" olduğu tek bir parlak noktası var — oyuncunun gözü oraya kilitlenir.
5. **Tırtıklı siluet:** dikenler, çıkıntılar, asimetri. Düz oval siluet = okunmayan siluet.
6. **Parlamanın yarısı Unity'de:** sprite'a sadece iç parlama basılır, dış hale URP Bloom'dan gelir. Böylece aynı sprite karanlıkta ve aydınlıkta farklı görünür.

**Renk paleti (hex):**

| Rol | Renk | Kod |
|---|---|---|
| Arka plan (derin) | lacivert-siyah | `#060A14` |
| Arka plan (ızgara) | soğuk gri-mavi | `#121A2E` |
| Oyuncu / Işık | nane yeşili | `#7CFFB2` → çekirdek `#FFFFFF` |
| Mermi / Isı | sıcak sarı | `#FFE066` |
| XP kristali | camgöbeği | `#2EE6FF` |
| Altın | amber | `#FFC447` |
| Düşman (normal) | solgun mor | `#8B5CF6` |
| Düşman (tehlikeli/hızlı) | kızıl pembe | `#FF3B6B` |
| Düşman (elit/kalkan) | buz mavisi | `#9BD4FF` |
| Boss | turuncu-kor | `#FF6A00` |
| Tehlike / uyarı telegrafı | kırmızı %40 alfa | `#FF2D55` |

**Kural:** Oyuncuya ait her şey **yeşil-sarı** spektrumda, düşmana ait her şey **mor-kırmızı** spektrumda. Oyuncu kaosun ortasında bir saniyede "bu bana mı zarar verir?" sorusunu renkten cevaplar. Bu, survivor türünde okunabilirliğin 1 numaralı kuralı.

**Şekil dili:** Oyuncu = **pilotlu araç** — simetrik, aerodinamik, kokpitli, iticili (yapım işi = dost). Düşman = organik/kitin, asimetrik, dikenli (doğan şey = tehdit). Toplanabilir = elmas/altıgen, berrak. Boss = ekranı dolduran asimetrik silüet. Telegraf = içi boş kırmızı çizgi, dolmaya başlayınca vuracak.

> **Not:** Oyuncu artık "parlayan bir daire" değil. Dört oynanabilir karakterin her biri kendi silüetine sahip bir **araç**: avcı, tank, speeder ve rezonatör. Bkz. §3.

### 1.4 Atmosfer ve Ses

- Müzik: düşük tempolu synthwave arka plan; dalga yoğunluğu arttıkça **ikinci katman (perküsyon + bas)** devreye girer, boss'ta üçüncü katman. (Tek parça + katman açma/kapama, dosya boyutu küçük kalır.)
- Boss girişinde müzik 0.4 sn tamamen kesilir → sadece boss kükremesi → sonra tema patlar. Bu sessizlik anı etkiyi iki katına çıkarır.
- Ses efektleri koda hazır kancalarla gelir (`SfxId` enum + `AudioManager.Play(SfxId)`), dosyalar sonradan eklenebilir, eksik dosya oyunu bozmaz.

---

## 2. Çekirdek Oynanış Döngüsü

```
HAREKET ET  →  silahlar otomatik vurur  →  düşman ölür  →  XP + altın düşer
    ↑                                                            ↓
"bir el daha"  ←  meta yükseltme (altın)  ←  ölüm/zafer  ←  seviye atla → kart seç → güçlen
```

**Oyuncu girdisi tek şey:** nereye gideceğine karar vermek. Bütün derinlik şu üç soruda:
1. **Nereye duruyorum?** (sürüyü kesmek mi, köşeye sıkışmamak mı, XP toplamak mı)
2. **Hangi kartı alıyorum?** (bu run'ın kimliği)
3. **Neyi önce öldürüyorum?** (silahlar en yakını vurduğu için *konumlanarak hedef seçiyorsun* — bu gizli derinlik katmanı)

### 2.1 Oyun Modları

Oyun iki ayrı moda açılır (ana menü iki büyük buton):

#### A) SEFER (Seviyeli mod) — ana içerik
24 el yapımı seviye, 4 bölgeye ayrılmış. Her seviye **3–5 dakika**, kendine özgü:
- **Arena düzeni** (duvar/sütun yerleşimi, boyut)
- **Dalga kompozisyonu** (hangi düşman, kaç tane, ne zaman)
- **Özel kural** (modifier): "Karanlık Kuşatma" (ışık yarıçapı yarı), "Sel" (düşman %50 fazla, %50 canlı), "Tek Kurşun" (hasar x3, canın 1), "Mıknatıs Yok" (XP'yi elle toplamalısın) vb.
- **3 yıldız hedefi:** ① Hayatta kal ② Hiç hasar almadan bitir / X altında hasar ③ X düşman öldür veya süre altında bitir

| Bölge | Seviyeler | Tema | Boss |
|---|---|---|---|
| I — Devre Mahallesi | 1–6 | Izgara, temel düşmanlar | Lv6: **ŞALTER** |
| II — Pas Kanalları | 7–12 | Asit havuzları, bölünenler | Lv12: **KORO** |
| III — Yuva | 13–18 | Kuluçkalar, menzilliler, karanlık | Lv18: **SÜLÜK KRALİÇE** |
| IV — Çekirdek | 19–24 | Hepsi + ortam tehlikeleri | Lv24: **SIFIR** |

Yıldızlar **Çekirdek Odası**nda (meta) ek düğüm açar → seviyeleri "tekrar oynama" sebebi var.

#### B) SONSUZ (Endless) — klasik survivor
Tek büyük arena, dalga dalga sonsuz artan zorluk. Her 5 dakikada bir boss. Kayıt: en uzun süre, en çok öldürme, tek run'da en çok altın. Seferde açılan karakter/silahlar burada da geçerli. **Oturum uzunluğu: 15–25 dk hedefi.**

#### C) (Aşama 4 opsiyonel) GECE — günlük
Günün tarihinden seed üretilen, herkese aynı 3 rastgele modifier'lı tek deneme run'ı.

---

## 3. Karakterler

Her karakter **bir araç + bir başlangıç silahı + bir pasif kimlik** demek; aynı oyunu 4 farklı şekilde oynatır. Dördünün de siluetleri tek bakışta ayırt edilir.

| Karakter | Araç tasarımı | Başlangıç silahı | Pasif | Can / Hız | Oynanış kimliği |
|---|---|---|---|---|---|
| **KIVILCIM** (başlangıç) | Hafif müdahale avcısı: ok uçlu gövde, çift itici, kanat kökünde namlular, nane yeşili çekirdek | Kıvılcım Tabancası | +%10 XP kazancı | 100 / 1.0 | Dengeli, öğretici |
| **HALKA** (500 altın) | Ağır jiro-tank: geniş zırhlı gövde, dört kalkan yayıcısı, **etrafında ayrı dönen bıçaklı halka** | Yörünge Bıçakları | +3 zırh, XP yarıçapı +%30 | 130 / 0.85 | Tank, düşmanın içine girer |
| **İZ** (1200 altın) | Yarışçı speeder: uzun dar gövde, geriye kırık kanatlar, altında mayın fırlatıcı podlar, amber | Işık Mayınları | Hareket ettikçe +%25'e kadar hasar | 70 / 1.25 | Hit-and-run, asla durmaz |
| **YANKI** (2500 altın veya Lv18 ★★★) | Rezonatör: akort çatalı çerçevesinde asılı çekirdek, üç uydu yayıcı, camgöbeği | Yankı (Rezonans) | Combo sayacı: 3 sn içinde öldürdükçe hasar artar | 85 / 1.05 | Yüksek risk, zincir avcısı |

> HALKA'nın dış halkası ayrı bir sprite'tır (`craft_halka_ring`) ve oyunda bağımsız döner — silah seviyesi arttıkça dönüş hızı ve bıçak sayısı değişir.

---

## 4. Silahlar (10 adet + 10 evrim)

Her silah **farklı bir atış arketipi** — "aynı mermi ama daha çok" tuzağına düşmüyoruz. Her biri Lv1→Lv5 yükselir, Lv5 + doğru pasif + koşul = **EVRİM** (altın kart olarak çıkar, ekran sarsılır).

| # | Silah | Lv1 davranışı | Lv5'te | Evrim koşulu | **EVRİM** |
|---|---|---|---|---|---|
| 1 | **Kıvılcım Tabancası** | En yakına tek sarı bolt | 3 mermi yayılım, delme 1 | + Çoklu Atış Lv3 | **PRİZMA** — ışın 3'e kırılır, duvarlardan sekerek 4 kez yansır |
| 2 | **Yörünge Bıçakları** | 1 bıçak etrafta döner, temas hasarı | 4 bıçak, 2 kat yarıçap | + Mıknatıs Lv3 | **SATÜRN** — iç + dış halka, dış halka ters döner ve düşmanı içe çeker |
| 3 | **Zincir Yıldırım** | 1 hedef + 1 zincir | 5 zincir, zincir başına %10 artan hasar | + Ateş Hızı Lv3 | **FIRTINA ÇEKİRDEĞİ** — sürekli aura, menzildeki herkese kesintisiz ark |
| 4 | **Nabız (Nova)** | 2 sn'de bir küçük AoE + itme | Büyük alan, 2 dalga | + Max Can Lv3 | **SÜPERNOVA** — dev patlama + 4 sn yanan ışık halkası bırakır |
| 5 | **Dron** | 1 dron, oyuncudan *bağımsız* en yakını vurur | 2 dron + hızlı atış | + Teknik (cooldown) Lv3 | **SÜRÜ ZEKÂSI** — 3 dron, aynı hedefe odaklanır, hedef ölünce zıplar |
| 6 | **Fener (Işın)** | Sürekli delici ince ışın, hedefe yavaş döner | Kalın ışın, yakma etkisi | + Alan Lv3 | **GÜN DOĞUMU** — arenayı tarayan geniş güneş ışını, yeri kavurur |
| 7 | **Işık Mayınları** | Yürürken arkada mayın bırakır | 2 kat mayın, patlama zinciri | + Hareket Hızı Lv3 | **İZ** — sürekli yanan ışık izi, üzerinden geçen düşman erir |
| 8 | **Prizma Kırığı (Bumerang)** | Fırlatılır, geri döner, iki yönde deler | 3 kırık, geri dönüşte x2 hasar | + Kritik Lv3 | **GİYOTİN** — dev kırık arenayı sonsuz turlar, hiç geri dönmez |
| 9 | **Tekillik** (nadir, Lv8+ havuzda) | Yavaş küre, düşmanı çeker | Büyük küre + implozyon | + Boşluk tag'i x3 | **OLAY UFKU** — 3 sn yerinde kalan kara delik, içine gireni öğütür |
| 10 | **Yankı (Rezonans)** | Ses halkası; son 3 sn'deki öldürme sayısı kadar güçlenir | 3 halka, combo tavanı x5 | + Şans Lv3 | **KODA** — combo 20'yi geçince ekran beyazlar, tüm ekrana hasar |

**Rezonans etiketleri (gizli sinerji katmanı):** her silah/pasif bir etiket taşır — ⚡**AKIM** · ☀️**IŞIK** · 🌀**KİNETİK** · 🕳️**BOŞLUK**. Aynı etiketten 3 parça toplarsan ücretsiz bir **Rezonans bonusu** kazanırsın. Oyuncuya önceden söylenmez, keşfedilir. Bu, "kart seçimi"ni basit "en yüksek sayıyı al"dan çıkarıp **inşa etmeye** dönüştürür.

| Rezonans | 3 parçada açılan bonus |
|---|---|
| ⚡ AKIM | Atış hızı +%18, kritik şansı +%5 |
| ☀️ IŞIK | Alan +%22, saniyede 0.4 can yenilenme |
| 🌀 KİNETİK | Hasar +%18, +1 delme |
| 🕳️ BOŞLUK | Toplama yarıçapı +%50, altın +%30 |

**Evrim koşulları (uygulanan hâli):** taban silah **max seviye** + belirtilen pasif yeterince yığınlanmış. Koşul sağlanınca seviye atlamada diğer kartlar gizlenir ve tek **altın kart** çıkar.

| Evrim | Gereken |
|---|---|
| PRİZMA | Kıvılcım MAX + Çoklu Atış ×2 |
| SATÜRN | Yörünge MAX + Mıknatıs ×3 |
| FIRTINA ÇEKİRDEĞİ | Zincir MAX + Tetik ×3 |
| SÜPERNOVA | Nabız MAX + Öz ×3 |
| SÜRÜ ZEKÂSI | Dron MAX + Şans ×3 |
| GÜN DOĞUMU | Fener MAX + Alan ×3 |
| İZ | Işık Mayınları MAX + Koşu ×3 |
| GİYOTİN | Prizma Kırığı MAX + Vahşet ×3 |
| OLAY UFKU | Tekillik MAX + Hırs ×2 |
| KODA | Yankı MAX + Öfke ×3 |

---

## 5. Düşmanlar (8 tip + 2 elit)

Hedef: her düşman oyuncuyu **farklı bir şey yapmaya** zorlasın.

| # | Düşman | Görsel | Davranış | Oyuncuyu zorladığı şey |
|---|---|---|---|---|
| 1 | **Küf** | Küçük mor üçgen | Düz takip, yavaş, çok sayıda | Sürüyü kesmek, sıkışmamak |
| 2 | **Tırmık** | Kızıl eşkenar dörtgen | 1 sn telegraf → hızlı atılım → 0.8 sn yorgunluk | Zamanlamalı kaçış (dodge) |
| 3 | **Mitoz** | Mor altıgen, içinde 2 nokta | Ölünce 2 küçüğe bölünür, onlar da 1 kez daha | AoE/delme istemek; tek hedef build'i cezalandırmak |
| 4 | **Tükürük** | Uzun mor dikdörtgen | Menzilde durur, 2 sn'de bir yavaş mor mermi | Yaklaşmaya zorlar — "kaç" refleksini kırar |
| 5 | **Zırh** | Buz mavisi, önünde kalkan arkı | Kalkan **oyuncuya dönük**, önden hasar %90 azalır | Arkasına dolanmak / yörünge-delme silahı istemek |
| 6 | **Sülük** | İnce kızıl solucan | Hızlı, temas edince **yapışır**, saniyede can emer; 1.5 sn hareket edince düşer | Paniklememek, hareketi sürdürmek |
| 7 | **Kuluçka** | Sabit mor yumurta, nabız atar | Hareket etmez, 4 sn'de bir 3 Küf doğurur, yüksek can | **Hedef önceliklendirme** — silahlar en yakını vurduğu için konumlanıp onu kesmen gerekir |
| 8 | **Karartı** | Siyah-mor bulut | Çevresinde ışığı söndürür: aurada oyuncunun **menzili %30 kısalır** | Aura dışına çıkmak, onu önce temizlemek |
| E1 | **Yansıma** (elit) | Aynalı altıgen | Yavaş, yüksek can, düz mermileri **geri yansıtır** | Çarpışma/alan silahlarını kullanmak; sandık düşürür |
| E2 | **Pas Devi** (elit) | Büyük köşeli kütle | Yavaş, çok can, ölünce asit havuzu bırakır | Alan kontrolü; sandık düşürür |

**Düşman AI ortak kuralları:**
- Birbirlerini hafifçe iterler (separation) → üst üste binip tek piksel olmazlar, sürü **akar**.
- Ekran dışı kuşaktan (kameranın 1.3 katı yarıçap) doğarlar; kameradan 2.5 kat uzaklaşan düşman **pool'a geri döner ve yeniden spawn edilir** (hayalet düşman kalmaz).
- Can barı yok; onun yerine **hasar aldıkça renk doygunluğu artar** (beyaz flash + kızıllaşma). Bu ekranı temiz tutar.

---

## 6. Yükseltme Kartları

Seviye atlayınca `timeScale = 0` + radial blur + 3 kart. Her kart: ikon, isim, seviye noktaları (●●○○○), kısa açıklama, etiket rozeti.

**Kart havuzu kuralları:**
- 3 karttan en az 1'i **sahip olduğun bir silahın yükseltmesi** (build hissi sürekli ilerlesin).
- Silah slotu 6, pasif slotu 6. Slotlar dolduysa yeni silah/pasif çıkmaz.
- Elindekinin tamamı max ise havuz **altın/can/bomba** gibi tüketilebilirlere döner.
- **Yenileme (Reroll)** ve **Atla (Skip → +altın)** butonu: meta'dan satın alınan sınırlı kullanım.
- Evrim kartı çıktığında: diğer 2 kart gizlenir, tek **altın kart** gelir, ekran sarsılır, müzik keser. Oyuncu "yakaladım!" hissini yaşar.

**Pasif kartlar:**

| Pasif | Etki (Lv başına) | Etiket |
|---|---|---|
| Öfke | Hasar +%12 | 🌀 |
| Tetik | Atış hızı +%10 | ⚡ |
| Tabanca Yağı | Mermi hızı +%15, delme +1 (Lv3,5) | 🌀 |
| Koşu | Hareket hızı +%8 | ☀️ |
| Öz | Max can +20 (+ anında dolum) | ☀️ |
| Zırh | Alınan hasar -2 (düz) | 🌀 |
| Yenilenme | 2 sn'de 1 can | ☀️ |
| Mıknatıs | XP toplama yarıçapı +%30 | 🕳️ |
| Şans | Kritik şansı +%8 | ⚡ |
| Vahşet | Kritik hasarı +%40 | ⚡ |
| Alan | Tüm alan etkileri +%15 | ☀️ |
| Çoklu Atış | Mermi sayısı +1 (max 3) | 🌀 |
| Teknik | Tüm bekleme süreleri -%8 | ⚡ |
| Hırs | Altın kazancı +%20 | 🕳️ |
| **Zaman Zamkı** (nadir) | Çevredeki düşmanlar %20 yavaş | 🕳️ |
| **Işık Hasadı** (nadir) | Her 40 XP'de ücretsiz küçük nova | ☀️ |
| **Hayalet** (nadir) | i-frame süresi +%60, kaçınma %8 | 🕳️ |

---

## 7. Boss Tasarımları

Her boss **yeni bir kural öğretir** ve her birinin okunabilir telegrafı var.

### 7.1 ŞALTER — Bölge I (Lv6 / Sonsuz 5. dk)
Dev dönen devre kesici. Üç saldırı, döngü hâlinde:
1. **Kol Taraması:** 4 lazer kol yavaşça döner (süpürgeç). Oyuncu kollar arası boşlukta koşar. *Öğretir: sürekli hareket.*
2. **Şok Halkaları:** Yere vurur, merkezden dışa 3 halka gider; her halkada **bir boşluk** var, oyuncu boşluğu bulmalı. *Öğretir: paterni okumak.*
3. **Kıvılcım Çağrısı:** 12 Küf doğurur, bu sırada savunmasızdır. *Öğretir: hedef değiştirme kararı.*
**%40 canda:** kollar 2 kat hızlanır, halkalar çiftlenir.

### 7.2 KORO — Bölge II (Lv12 / 10. dk)
Üç bağlı küre, ortak can havuzu. Aralarında **üçgen lazer bağ** var; bağa değmek hasar verir. Küreler yavaşça yaklaşıp üçgeni küçültür → alan daralır. Bir küreyi öldürmek bağı kırar ama kalan ikisi hızlanır ve mermi yağmuru açar. *Öğretir: öldürme sırası / alan yönetimi.*

### 7.3 SÜLÜK KRALİÇE — Bölge III (Lv18 / 15. dk)
1. **Toprağa gömülür** (dokunulmaz), 3 noktada yer kabarır → telegraf → fırlar.
2. **Hat Hücumu:** arenayı boydan boya geçer, arkasında asit izi bırakır.
3. **Doğurma:** 8 Sülük bırakır — yapışıp canını emerler; boss'a odaklanırsan ölürsün, onlara odaklanırsan boss şarj eder. *Öğretir: öncelik ikilemi.*

### 7.4 SIFIR — Final (Lv24 / 20. dk ve sonrası her 10 dk)
Oyunun temasının somutlaşması: mutlak karanlık.
- **Faz 1:** Spiral bullet-hell (iki ters yönde dönen mermi kolları). Klasik ama okunabilir.
- **Faz 2:** Arena **neredeyse tamamen kararır** — sadece kendi silahlarının parlaması ve mermilerin ışığıyla görürsün. Boss'un gözleri karanlıkta nereye bakacağını söyler. *Oyunun en akılda kalan 40 saniyesi burası.*
- **Faz 3 (öfke):** Senin 3 karanlık kopyanı çıkarır; kopyalar senin hareketini 1 sn gecikmeyle taklit eder ve senin silahlarını kullanır. Kendi build'ine karşı savaşırsın.
Ödül: büyük altın + **Çekirdek Parçası** (meta'da son sıra düğümleri açar) + "SEFER TAMAMLANDI" ekranı + Sonsuz modda yeni zorluk katmanı (New Game+: Kesinti düşmanları kırmızı varyanta döner).

---

## 8. Ekstra Mekanikler (oyunu "bir el daha" yapan şeyler)

1. **Sandık:** Elitler düşürür. Açılışta slot-makinesi animasyonu: 1–3 ücretsiz yükseltme; küçük şansla **evrim** verir. Ses + ışık şovu.
2. **Işık Kuyusu (ortam objesi):** Arenada sönmüş bir sütun. İçinde **durursan** dolar (3 sn); dolunca geniş alanda tüm düşmanları yok eder ve 20 sn arenayı aydınlatır (düşman hasarı -%20). **Risk:** durmak ölmektir. Oyuncuya "cesaret et" dedirtir.
3. **Zincir (Combo):** 2 sn içinde 10 öldürme → ekran kenarı parlar, `ZİNCİR x10` yazısı, +altın. 25'te müzik filtre atar. Skor avcıları için gizli hedef.
4. **Ortam tehlikeleri:** Asit havuzu (yavaşlat + saniyede hasar), kırılgan neon direk (vurunca patlar, alan hasarı — düşmanı direğe çekmek bir taktik), statik duvar (ikisine de hasar).
5. **Kalıntılar (Relic):** Bkz. §8.5 — run boyunca süren, **bedeli olan** güçler.
6. **Kurtarma anı:** Can %15'in altına inerse 0.6 sn boyunca zaman %40 yavaşlar + ekran kızıl vignette. Hem can kurtarır hem drama yaratır.

---

### 8.5 Kalıntılar — "Neyi feda edersin?"

Yükseltme kartı *"daha iyi oldun"* der. Kalıntı *"neyi feda edersin?"* diye sorar. Bu sistemin tek amacı, oyuncuyu koşu ortasında **pişman olabileceği** bir karara zorlamak. Pişman olunamayan seçim, seçim değildir.

**Ne zaman geliyor?**
Zamana bağlı, tek kural iki modda da geçerli:

| Mod | Teklif anı |
|---|---|
| Sonsuz | 4., 9., 14. ve 19. dakika |
| Sefer | Seviye süresinin %45'inde (seviye başına bir kalıntı) |

> **Neden boss ölümüne bağlı değil?** İlk tasarım "her bölge boss'undan 1 adet" diyordu. Sefer'de boss düştüğü an seviye bitiyor — ödülü harcayacak oyun kalmıyordu. Zamana bağlamak tek kod yolu bırakıyor ve her modda çalışıyor.

**Ekran:** 2 kalıntı + **DOKUNMA**. Üçüncü seçenek bilerek diğer ikisi kadar belirgin: hiç kalıntı almadan bitirmek ("temiz koşu") geçerli bir meydan okuma.

**Kart dili:** Her kartın gövdesi ikiye bölünür — **üst yarısı yeşil (armağan)**, **alt yarısı kırmızı (bedel)**. Oyuncu kartı okumadan önce bile iki parçalı olduğunu görür; "bunun bir bedeli var" mesajı renkten gelir. Bedel asla küçük puntoyla gizlenmez.

**HUD:** Alınan kalıntılar sol üstte küçük bir şerit olarak durur. Gerekçe: bedel **kalıcı**. Oyuncu 8. dakikada "neden bu kadar çabuk ölüyorum" diye sorduğunda cevabı ekranda görebilmeli — gizli ceza, haksız ceza gibi hissettirir.

| # | Kalıntı | Armağan | Bedel |
|---|---|---|---|
| 1 | **Kırık Lens** | Hasar +%35 | Işık yarıçapı −%40 (düşmanı geç görürsün) |
| 2 | **Aç Çekirdek** | Tecrübe +%60 | Azami can −%30 |
| 3 | **Ters Mıknatıs** | Toplama yarıçapı ×3, altın +%25 | Hareket hızı −%20 |
| 4 | **Kan Devresi** | Her 12 öldürmede 1 can | Saniyede yarım can sızar — durmak ölüm |
| 5 | **Aşırı Yük** | Atış hızı +%45 | Alınan hasar +%30 |
| 6 | **Cam Zırh** | İlk 3 vuruşu tamamen yutar | Kırıldıktan sonra alınan hasar +%25 |
| 7 | **Yankı Taşı** | Alan etkisi +%40, mermi +1 | Atış hızı −%25 |
| 8 | **Sönük Yıldız** | Altın ×2, tecrübe +%20 | Zırh −3 ve can yenilenmesi durur |

**Denge kuralı:** Hiçbiri kesin doğru seçim değil. *Kırık Lens* hasar karakterine, *Cam Zırh* acemiye, *Sönük Yıldız* meta biriktiren oyuncuya yarar. Hangisinin doğru olduğu **kimin oynadığına** bağlı — doğrulama katmanı her kalıntının ölçülebilir bir armağanı **ve** ölçülebilir bir bedeli olduğunu ayrıca denetler.


---

## 9. Zorluk Eğrisi

### 9.1 Sonsuz mod (dakika bazlı)

| Dk | Düşman/sn | Yeni tip | Oyuncu seviyesi (hedef) | Olay |
|---|---|---|---|---|
| 0–1 | 1.5 | Küf | 1–3 | Öğretici his, bol XP |
| 1–3 | 3 | Tırmık | 4–7 | İlk dodge testi |
| 3–5 | 5 | Mitoz, Tükürük | 8–11 | İlk "kalabalık" hissi |
| **5** | — | — | ~12 | **BOSS: ŞALTER** + sandık |
| 5–8 | 7 | Zırh, Sülük | 13–17 | Build kimliği oturur, ilk evrim |
| 8–10 | 10 | Kuluçka | 18–21 | Hedef önceliklendirme |
| **10** | — | — | ~22 | **BOSS: KORO** |
| 10–15 | 14 | Karartı, Yansıma | 23–30 | Ekran dolu, ikinci evrim |
| **15** | — | — | ~32 | **BOSS: SÜLÜK KRALİÇE** |
| 15–20 | 20 | Pas Devi, karışık elit dalgalar | 33–40 | "Güç fantezisi" tavanı |
| **20** | — | — | 40+ | **BOSS: SIFIR** |
| 20+ | x1.15/dk | Kırmızı varyantlar | — | Sonsuz tırmanış, ölüm kaçınılmaz |

**Tasarım niyeti:** Dk 0–5 öğretir, 5–12 build kurdurur, 12–18 **güç fantezisi** yaşatır (ekran patlar, oyuncu tanrı gibi hisseder), 18+ geri alır ve "bir daha dene" der. Survivor türünün tüm hazzı bu 12–18 penceresinde; oraya varmak kolay ama *iyi* varmak zor olmalı.

### 9.2 Sefer modu
Seviye zorluğu `düşman canı x (1 + 0.08·seviye)`, `spawn hızı x (1 + 0.06·seviye)` taban formülüyle ölçeklenir; üstüne elle yazılmış dalga kompozisyonu ve modifier gelir. Meta yükseltmeler sayesinde takılan oyuncu **grind ile geçebilir** (mobil için şart — duvara çarpan oyuncu oyunu silmez, altın toplar).

### 9.3 Matematiksel iskelet
- XP eşiği: `next = 5 + level·4 + level²·0.35` → ilk seviyeler 10 sn, 20. seviye ~40 sn arası. Seviye atlama ritmi asla durmaz.
- Oyuncu DPS: Lv1 ~8 → Lv40 ~1200 (x150). Düşman canı: 10 → 900 (x90). Oyuncu kasıtlı olarak **düşmandan hızlı güçlenir** → güç fantezisi; açığı spawn *sayısı* kapatır.

---

## 10. Teknik Mimari

### 10.1 Hedef ve varsayımlar
- **Unity 6000.0 LTS (Unity 6)**; 2022.3 LTS ile de derlenebilir şekilde API kullanımı (`FindFirstObjectByType` vb. koşullu).
- URP 2D Renderer + 2D Lights + Post Processing (Bloom, Vignette, Chromatic Aberration).
- Input System (yeni) — floating joystick.
- **Varsayım:** Makinede henüz Unity Editor sürümü kurulu değil (Hub var, editör yok). Projeyi Unity'nin doğrudan açabileceği şekilde (`Packages/manifest.json` + `ProjectSettings`) üreteceğim; sen Hub'dan Unity 6 LTS kurup klasörü "Add project from disk" ile açacaksın. Kurulumda **Android Build Support (+ OpenJDK, NDK)** modülünü seçmen gerekiyor.
- **Varsayım:** Ücretli asset yok; tüm görseller bu proje için elle çizildi. Sprite'lar prosedürel değil, **elle yazılmış SVG** kaynaklardan üretiliyor (bkz. §10.5). Partikül, shader ve ışık efektleri Unity tarafında bunların üstüne biniyor.
- **Varsayım:** DOTween yerine sıfır-bağımlılık kendi tween sistemimi yazıyorum (`Tweener` + extension metotlar) — paket indirme/lisans derdi yok, allocation'sız struct tabanlı.

### 10.2 Klasör yapısı

```
Assets/
├─ _Project/
│  ├─ Art/                 Prosedürel üretilen sprite/materyal/shader
│  │  ├─ Shaders/          HitFlash, Glow, GridBackground, Dissolve
│  │  └─ Generated/        SpriteFactory çıktıları
│  ├─ Audio/               (boş; SfxId kancaları hazır)
│  ├─ Data/                ► ScriptableObject içerikleri
│  │  ├─ Weapons/          WeaponData_*.asset
│  │  ├─ Enemies/          EnemyData_*.asset
│  │  ├─ Upgrades/         UpgradeData_*.asset
│  │  ├─ Waves/            WaveData_*, LevelData_*
│  │  ├─ Characters/       CharacterData_*.asset
│  │  └─ Meta/             MetaUpgradeData_*, GameConfig.asset
│  ├─ Prefabs/
│  │  ├─ Actors/           Player, Enemies, Bosses
│  │  ├─ Projectiles/
│  │  ├─ Pickups/          XpGem, GoldCoin, Chest, HealthOrb
│  │  ├─ VFX/              HitSpark, DeathBurst, LevelUpRing, DamageText
│  │  └─ UI/
│  ├─ Scenes/              00_Boot, 01_MainMenu, 02_Game, 03_MetaHub
│  ├─ Scripts/
│  │  ├─ Core/             GameManager, GameState, EventBus, ServiceLocator, TimeController
│  │  ├─ Player/           PlayerController, PlayerHealth, PlayerStats, PlayerMagnet, WeaponInventory
│  │  ├─ Input/            InputReader, FloatingJoystick
│  │  ├─ Weapons/          WeaponBase + 10 silah + ProjectileBase + türevleri
│  │  ├─ Enemies/          EnemyBase, EnemyHealth, hareket stratejileri, 8 tip, Boss/
│  │  ├─ Spawning/         WaveDirector, SpawnRing, LevelRunner
│  │  ├─ Progression/      XpSystem, LevelUpManager, UpgradePool, EvolutionResolver, ResonanceTracker
│  │  ├─ Pickups/          Pickup tabanı, XpGem, Gold, Chest
│  │  ├─ Combat/           DamageSystem, StatBlock, StatusEffects, Targeting
│  │  ├─ Feel/             CameraShake, HitStop, DamageTextSpawner, FlashController, LightDirector
│  │  ├─ Pooling/          ObjectPool<T>, PoolRegistry, IPoolable
│  │  ├─ UI/               HUD, LevelUpPanel, ResultPanel, Menus, SafeAreaFitter, Tween/
│  │  ├─ Meta/             SaveSystem, SaveData, MetaUpgradeManager, UnlockManager
│  │  ├─ Audio/            AudioManager, SfxId
│  │  └─ Utils/            Extensions, Mathx, Timer
│  └─ Editor/
│     ├─ ProjectBootstrapper.cs   ► TEK TIKLA her şeyi kurar
│     ├─ SpriteFactory.cs
│     ├─ DataSeeder.cs            ► örnek SO'ları üretir
│     └─ SceneBuilder.cs          ► sahne + prefab + ışık + post-process kurar
```

### 10.3 Mimari kararlar

| Karar | Neden |
|---|---|
| **EventBus** (statik, tip-güvenli `GameEvents.EnemyDied += ...`) | UIManager düşmanı tanımaz; sorumluluk ayrımı, Update içinde arama yok |
| **ServiceLocator** (sahne başında bir kez `Register`) | `FindObjectOfType` tamamen yasak; bağımlılıklar Awake'te çözülür |
| **StatBlock** (flat + çarpan katmanlı, dirty-flag ile cache) | Yükseltmeler her frame yeniden hesaplanmaz |
| **Her şey pool'lu** (`ObjectPool<T>` + `PoolRegistry`) | Mermi/düşman/kristal/partikül/hasar yazısı; prewarm sayıları `GameConfig`'te |
| **Hareket `FixedUpdate`, hedefleme zamanlayıcıyla (10 Hz)** | 300 düşman × her frame en yakını bulmak ölüm; **uzamsal hash grid** ile O(1) komşu sorgusu |
| **Rigidbody2D yerine Transform + manuel ayırma** (düşmanlar için) | Yüzlerce rigidbody mobilde ağır; çarpışma `OverlapCircle` yerine hash grid |
| **TextMeshPro + pool'lu hasar yazısı** | Instantiate yok |
| **Tek materyal + sprite atlas + GPU instancing** | Draw call düşük; hedef < 60 draw call |
| **ScriptableObject'ler saf veri, davranış `*Behaviour` sınıflarında** | Yeni silah = yeni SO + (gerekirse) 1 strateji sınıfı; içerik eklemek kod gerektirmez |

**Performans bütçesi (orta seviye telefon, 60 FPS = 16.6 ms):** oynanış ~4 ms, fizik ~2 ms, render ~6 ms, UI ~1 ms, pay ~3 ms. Hedef: aynı anda 400 düşman + 300 mermi + 500 partikül.

### 10.4b Doğrulama araçları

Unity'yi editörde açmadan, komut satırından:

| Komut / Menü | Ne yapar |
|---|---|
| `python tools/lint_cs.py` | Unity'siz kaba yapı kontrolü (parantez, namespace, MonoBehaviour dosya adı) |
| `tools/unity_run.ps1` | Batch modda derler, `error CS` listesini basar |
| `tools/unity_run.ps1 -Method ...AkimBootstrapper.SetupEverything` | Tüm kurulumu çalıştırır |
| `Tools > AKIM > Kurulumu Dogrula` | Sahneyi açıp **882** referans ve değişmez kontrolü yapar (prefab bileşenleri, UI bağlantıları, veri bütünlüğü, Sefer zinciri, kalıntı dengesi) |
| `tools/unity_test.ps1` | PlayMode duman testleri: oyunu gerçekten oynatır ve hata/exception olup olmadığına bakar |
| `AkimDiagnosticsTest` | Oyun çalışırken sahnedeki gerçek durumu loglar (konum, sprite, materyal, düşman sayısı, ışıklar) |
| `AkimUiShotTests` | **Sekiz ekranın da karesini alır** → `menu.png`, `ingame.png`, `sefer.png`, `kalinti.png`, `zafer.png`, `olum.png`, `cekirdek.png`, `araclar.png` |
| `AkimContentTests` | 10 silahın hepsini zorla kuşandırıp çalıştırır; dört boss'u erken çağırıp saldırı fazlarını döndürür |
| `AkimRelicTests` | Sekiz kalıntıyı tek tek alır, **etkiyi ölçer** (Kırık Lens hasarı gerçekten artırıyor mu, Cam Zırh vuruşu yutuyor mu), teklif panelinin oyunu kilitlemediğini doğrular ve bir Sefer seviyesini zaferle bitirir |
| `Tools > AKIM > Android APK Uret` | Oyuncu ayarlarını koddan uygular ve `Build/AKIM.apk` üretir |

> **Kare nasıl alınıyor (iki kez yanlış yapıldı):** Arayüz Screen Space Overlay olduğu için kameraya hiç girmez. Canvas'ı geçici olarak kameraya bağlamak da yetmedi — `CanvasScaler` batch modda `Screen.width/height`'e bakıyor, oysa kendi RenderTexture'ımıza çiziyoruz; kare telefondaki yerleşimle alakasız çıkıyordu (her şey iki kat büyük ve kırpık, bu yüzden "Sefer haritası bozuk" sanıldı). Doğru yöntem: canvas'ı **dünya uzayına** alıp boyutunu tam 1080×1920 birim yapmak ve yalnızca onu gören geçici bir ortografik kamerayla çizmek. Oyun dünyası ayrı çizilip arayüzün altına bindiriliyor.

> `AkimContentTests` özellikle önemli: normal duman testi yalnızca başlangıç silahını kullanır, yani 8 yeni silahın ve boss'un kodu hiç çalışmaz. Bu test onları zorla devreye sokar.

Bu katman kasıtlı: derlenmemiş kodu "çalışıyor" diye teslim etmemek için. Aşama 1'de gerçek hatalar buradan çıktı:

- `RequireComponent`'in ikinci bir `PlayerHealth` yaratması (flash efekti yanlış bileşene bağlanıyordu)
- `VolumeProfile` efektlerinin `AssetDatabase.AddObjectToAsset` olmadan diske yazılmaması (Bloom kayboluyordu)
- `TrailRenderer` materyalinin asset olarak kaydedilmemesi (mermi izi macenta görünüyordu)
- URP'de `Camera.Render()` ile eksik kare üretilmesi (doğrusu `RenderPipeline.SubmitRenderRequest`)

Son üçünü yalnızca **ekran görüntüsü** yakaladı — statik kontroller ve testler hepsinden temiz geçmişti. Görsel bir oyunda gerçek kareye bakmak ayrı bir doğrulama katmanı.

### 10.4 Juice / Hissiyat — uygulanan hâli

| Efekt | Durum |
|---|---|
| Beyaz hit flash (düşman ve oyuncu) | ✅ |
| Hasar sayıları (kritikte büyük + sarı, zıplayarak) | ✅ |
| Hit-stop (0–50 ms, hasara göre) | ✅ |
| Perlin tabanlı ekran sarsıntısı (dönme dâhil) | ✅ |
| Ölümde ışık zerresi partikülleri (10 adet, dağılıp sönen) | ✅ |
| Vuruşta kıvılcım partikülleri (4 adet) | ✅ |
| Mermi izi (TrailRenderer) | ✅ |
| Seviye atlamada zaman yavaşlayıp durur, kartlar sırayla uçarak gelir | ✅ |
| Boss girişinde isim yazısı + can barı + arena kararması | ✅ |
| Düşük canda yavaş çekim + kızıl vignette | ✅ |
| Gecikmeli kırmızı can barı (oyuncu ve boss) | ✅ |
| XP barı akarak dolar, seviye atlayınca dolup sıfırlanır | ✅ |
| Rezonans / evrim bildirim şeridi (yandan kayarak girer) | ✅ |
| Haptik titreşim (hasar, seviye, boss) | ✅ |
| SFX tetikleme sistemi (26 olay) | ✅ |
| Zincir combo'da ekran kenarı parlaması | Aşama 4 |
| Boss girişinde letterbox + kamera zoom-out | Aşama 4 |

**Partikül kararı:** parçacıklar additive değil normal alfa ile çiziliyor. Koyu arenada additive çok çabuk beyaza doyuyor ve bloom'la birleşince okunaksız bir leke oluşturuyordu.

### 10.5 Sanat Üretim Hattı

Sprite'lar Unity içinde kodla *üretilmiyor* — her biri **elle çizilmiş bir SVG dosyası**. Sebep: prosedürel şekiller basit görünür, SVG ise katmanlı plakalar, gradientler ve rim light gibi illüstrasyon tekniklerine izin verir; üstelik kaynak dosya metin olduğu için versiyonlanabilir ve tek satır değiştirerek bütün kadronun rengi güncellenebilir.

```
art-source/svg/*.svg        ← kaynak (elle çizilmiş, düzenlenebilir)
        │  node tools/art/render.mjs          (resvg, 2x supersample)
        ▼
Assets/_Project/Art/Generated/Sprites/*.png  ← Unity'nin kullandığı dosyalar
        │  python tools/art/preview.py --group <önek>
        ▼
docs/art-preview/*.png      ← kontak sayfası (koyu zeminde, hep birlikte)
```

| Komut | Ne yapar |
|---|---|
| `node tools/art/render.mjs` | Tüm SVG'leri PNG'ye basar |
| `python tools/art/gen_passive_icons.py` | Pasif kart ikonlarının SVG kaynaklarını üretir |
| `node tools/art/render.mjs enemy_` | Sadece öneki eşleşenleri basar |
| `python tools/art/preview.py --group boss_` | O grubun kontak sayfasını üretir |
| `python tools/art/preview.py` | Tüm kadroyu tek sayfada gösterir |

**Boyutlar** `art-source/manifest.json` içinde öneke göre tanımlı (craft 256, enemy 192, elite 224, boss 512, wicon 128, proj/pick/fx 64–128); her şey 2x supersample ile basılır, Unity tarafında max texture size ile kontrol edilir.

**Adlandırma kuralı:** `craft_` oyuncu araçları · `enemy_` düşmanlar · `elite_` elitler · `boss_` boss'lar · `wicon_` silah ikonları · `proj_` mermiler · `pick_` toplanabilirler · `fx_` efektler.

**Yön kuralı:** bütün varlıklar **yukarı bakar** çizilir (yukarı = ileri). Unity tarafında hareket/hedef yönüne göre Z ekseninde döndürülür. Pivot = sprite merkezi.

**Mevcut kadro — 54 sprite, hepsi çizildi:**

| Grup | Adet | İçerik |
|---|---|---|
| Araçlar | 5 | Kıvılcım, Halka (+dönen halkası), İz, Yankı |
| Düşmanlar | 8 | Küf, Tırmık, Mitoz, Tükürük, Zırh, Sülük, Kuluçka, Karartı |
| Elitler | 2 | Yansıma, Pas Devi |
| Boss'lar | 4 | Şalter, Koro, Sülük Kraliçe, Sıfır |
| Silah ikonları | 10 | On silahın her biri ayrı bir cihaz olarak |
| Pasif kart ikonları | 13 | Öfke, tetik, koşu, öz, zırh, mıknatıs, şans, vahşet, alan, çoklu atış, delme, yenilenme, hırs |
| Mermi / toplanabilir / efekt | 12 | Bolt, bıçak, kırık, mayın, asit, karabolt, XP, altın, can, sandık, halka, çarpma |

Hepsini bir arada görmek için: `docs/art-preview/all.png`

---

### 10.6 Kalıcı İlerleme — uygulanan hâli

**Çekirdek Odası:** 8 kalıcı düğüm, altınla alınır, her koşuda geçerli.

| Düğüm | Etki (seviye başına) | Max | İlk fiyat |
|---|---|---|---|
| Gövde | +12 maksimum can | 6 | 100 |
| Zırh Plakası | Alınan hasar −1 | 5 | 160 |
| Güç | Tüm hasar +%6 | 6 | 140 |
| Tempo | Atış hızı +%5 | 5 | 180 |
| İtki | Hareket hızı +%4 | 5 | 150 |
| Çekim | Toplama yarıçapı +%15 | 4 | 120 |
| Talih | Kritik şansı +%3 | 5 | 200 |
| Açgözlülük | Altın kazancı +%12 | 5 | 130 |

Fiyatlar kasıtlı olarak artıyor: ilk seviyeler hızlı gelip oyuncuyu sisteme bağlıyor, son seviyeler uzun vadeli hedef oluyor.

**Kayıt sistemi** iki güvenlik önlemiyle yazıyor, ikisi de bilinçli: (1) önce geçici dosyaya yazıp sonra yerine taşıyor — mobilde uygulama her an öldürülebilir, yarım yazılan kayıt oyunu açılmaz hâle getirmemeli; (2) bozuk kayıt okunursa yedeği deniyor, o da bozuksa sıfırdan başlıyor.

**Menü akışı:** `01_MainMenu` ve `02_Game` ayrı sahneler. Oyun sahnesi her koşuda sıfırdan kuruluyor, menüden sızan bayat nesne olmuyor; `MetaProgression` ikisi arasında `DontDestroyOnLoad` ile taşınıyor.

---

## 11. Geliştirme Aşamaları

| Aşama | İçerik | Sonunda elde edilen |
|---|---|---|
| **1 — Çekirdek** ✅ | Proje iskeleti, tek tıkla kuran editor aracı, joystick hareketi, 2 silah (otomatik ateş + yörünge), 3 düşman, hash grid, pooling, dalga sistemi, XP + seviye + 3 kart (16 yükseltme), vuruş hissi, HUD, ölüm ekranı | **Oynanabilir, eğlenceli 5 dakika** |
| **2 — İçerik** | 10 silah + evrim + rezonans, 8 düşman + 2 elit, sandık, ortam tehlikeleri, **4 boss**, **Sefer (24 seviye)**, **8 kalıntı** | **Tam oyun, 20+ dk derinlik** |
| **3 — Cila** ✅ | URP ışıklandırma + bloom, LightDirector (karanlık mekaniği), SFX kanca sistemi, partikül efektleri, bildirim şeridi, UI animasyonları, haptik | **"Pahalı" görünen oyun** |
| **4 — Meta** | Çekirdek Odası (8 düğüm), kayıt sistemi, karakter seçimi/kilitleri, ana menü, ayarlar, **yıldız sistemi**, **Android APK üretimi** · *kalan: gerçek cihazda 60 FPS profillemesi* | **Yayınlanabilir sürüm** |

Her aşama sonunda oyun **derlenir ve oynanır** durumda olacak.

> **Aşama 1 tamamlandı ve doğrulandı.** Unity 6000.3.25f1'de derlendi (sıfır hata), kurulum doğrulaması 115 kontrolden geçti, play-mode duman testleri 4/4 başarılı. Projeyi açıp oynamak için: [docs/KURULUM.md](KURULUM.md)

---

## 12. Onayına Sunulan Kararlar

Aşağıdakileri ben seçtim; itirazın varsa söyle, yoksa Aşama 1'e geçiyorum:

1. **İsim: AKIM** ("Son Çekirdek" alt başlığı ile)
2. **"Karanlık ışığı yer" mekaniği** — oyunun görsel/tematik imzası olarak merkezde (kozmetik, oynanabilirliği bozmaz)
3. **Rezonans etiket sistemi** — kart seçimine gizli sinerji katmanı
4. **4 karakter, 10 silah, 10 düşman, 4 boss, 24 seviyeli Sefer + Sonsuz**
5. **DOTween yerine kendi tween sistemim** (bağımlılık yok)
6. **Rigidbody2D yerine hash grid + manuel hareket** (performans için)
7. **Tek tıkla kuran Editor bootstrapper** (sahne, prefab, SO, ışık, post-process otomatik)
8. **Oyuncu = araç.** "Parlayan daire" yerine dört ayrı araç tasarımı: avcı, jiro-tank, speeder, rezonatör
9. **Sanat = elle çizilmiş SVG**, prosedürel şekil değil (§10.5) — 54 sprite çizildi, hepsi düzenlenebilir kaynak dosya
