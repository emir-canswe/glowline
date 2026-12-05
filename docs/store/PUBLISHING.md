# Glowline — Play Store'a yayın kontrol listesi

## 0. Bir kerelik hazırlık

1. **Google Play Console hesabı** — https://play.google.com/console (tek seferlik 25 $ kayıt ücreti, kimlik doğrulama).
2. **Yükleme anahtarı** (oyunun mağaza kimliği):
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\create_keystore.ps1
   ```
   Anahtar `C:\Users\<sen>\.glowline\glowline-upload.keystore` konumuna yazılır, git'e **asla** girmez.
   **Dosyayı ve şifreyi yedekle.** Kaybedersen güncelleme yükleyemezsin.

## 1. Paketi üret

```powershell
powershell -ExecutionPolicy Bypass -File tools\build_release.ps1
```
Şifreyi sorar → `Build\Glowline-1.0.0-1.aab` üretir.

Her yeni yüklemede sürüm kodu bir öncekinden **büyük** olmalı:
```powershell
powershell -ExecutionPolicy Bypass -File tools\build_release.ps1 -VersionCode 2
```
Görünen sürümü (1.0.0) değiştirmek için `Assets/_Project/Editor/AkimAndroidBuild.cs` → `VersionName`.

## 2. Play Console'da uygulamayı oluştur

**Tüm uygulamalar → Uygulama oluştur**
- Uygulama adı: `Glowline: Neon Survivor`
- Varsayılan dil: English (United States)
- Uygulama mı oyun mu: **Oyun** · Ücretsiz
- Beyanları onayla.

## 3. "Uygulamanızı ayarlayın" görevleri

| Görev | Cevap |
|---|---|
| Gizlilik politikası | `https://github.com/emir-canswe/glowline/blob/main/docs/PRIVACY.md` |
| Uygulama erişimi | Tüm işlevler özel erişim gerektirmez (giriş yok) |
| Reklamlar | **Hayır**, reklam içermiyor |
| İçerik derecelendirmesi | Kategori: **Oyun**. Şiddet: insan olmayan, fantastik/çizgi film tarzı yaratıklara karşı; kan yok. Cinsellik, kumar, uyuşturucu, küfür, kullanıcı etkileşimi, konum paylaşımı, dijital satın alma: **Hayır** → beklenen sonuç PEGI 7 / IARC 7+ civarı |
| Hedef kitle | **13 yaş ve üzeri** (13–15, 16–17, 18+). Çocuklara yönelik değil (aile programı şartlarına girmemek için) |
| Haber uygulaması | Hayır |
| Veri güvenliği | **Veri toplanmıyor, paylaşılmıyor.** "Uygulamanız gerekli kullanıcı veri türlerini topluyor veya paylaşıyor mu?" → **Hayır**. (İlerleme yalnızca cihazda saklanır, internet izni yok) |
| Devlet / finans / sağlık uygulaması | Hayır |

## 4. Mağaza girişi

Metinler: `docs/store/LISTING.md` (İngilizce + Türkçe çeviri).
Görseller:
- Simge: `docs/store/icon_512.png`
- Öne çıkan görsel: `docs/store/feature_1024x500.png`
- Telefon ekran görüntüleri: `docs/store/screenshots/en/` (varsayılan) ve `docs/store/screenshots/tr/` (Türkçe çeviriye)

## 5. Test ve yayın

1. **Dahili test** → yeni sürüm oluştur → `.aab` yükle → kendini test kullanıcısı ekle → telefona Play'den kur, kontrol et.
2. **Play App Signing** ilk yüklemede teklif edilir → **kabul et** (Google son imzayı yönetir, senin anahtarın "yükleme anahtarı" olur).
3. ⚠️ **Yeni kişisel geliştirici hesapları:** üretime çıkmadan önce **kapalı test**te en az **12 test kullanıcısı** uygulamayı **14 gün** boyunca kurulu tutmalı. Arkadaşlarını e-posta listesiyle ekle.
4. Kapalı test tamamlanınca **Üretim → Üretime erişim başvurusu** → onaydan sonra üretim sürümü oluştur → incelemeye gönder (genelde birkaç gün).

## 6. Teknik durum (otomatik doğrulanan)

| Şart | Durum |
|---|---|
| Biçim | Android App Bundle (.aab) |
| Mimari | ARM64 (64-bit zorunluluğu ✓) |
| Hedef API | En güncel yüklü SDK (Auto) — Play'in güncel hedef API şartını karşılar |
| En düşük Android | 7.1 (API 25) |
| 16 KB sayfa boyutu | Unity 6.3 ile destekleniyor |
| İzinler | Yalnızca titreşim (INTERNET kaldırıldı) |
| Paket adı | `com.glowline.game` (yayından sonra değiştirilemez) |
