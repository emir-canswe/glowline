# -*- coding: utf-8 -*-
"""
AKIM - oyuncuya gorunen yazilari GERCEK TURKCEYE cevirir.

Eski yazi tipi Turkce harfleri tasimadigi icin butun metinler "CEKIRDEK ODASI",
"Kacan yildiz" gibi aksansiz yazilmisti. Yeni yazi tipleri (Orbitron, Chakra
Petch) latin-ext kapsiyor; bu betik metinleri bir kerede duzeltir.

GUVENLIK: Kelime kelime degil, TAM SABIT eslesmesiyle calisir. Yani yalnizca
asagidaki tabloda birebir yazan "..." sabitleri degisir; kimlikler ("kuf",
"wicon_zincir"), nesne adlari ("Label", "Fill") ve log satirlari degismez.

Tekrar calistirmak guvenlidir (cevrilmis metin tabloda olmadigi icin atlanir).
"""
import io, os, glob

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "_Project")

FILES = []
FILES += glob.glob(os.path.join(ROOT, "Editor", "Akim*Seeder.cs"))
FILES += [os.path.join(ROOT, "Editor", "AkimSceneBuilder.cs"),
          os.path.join(ROOT, "Editor", "AkimMenuSceneBuilder.cs")]
FILES += glob.glob(os.path.join(ROOT, "Scripts", "UI", "*.cs"))
FILES += glob.glob(os.path.join(ROOT, "Scripts", "Progression", "*.cs"))
FILES += [os.path.join(ROOT, "Scripts", "Data", "LevelData.cs"),
          os.path.join(ROOT, "Scripts", "Player", "PlayerHealth.cs"),
          os.path.join(ROOT, "Tests", "PlayMode", "AkimUiShotTests.cs")]

T = {
    # ---------------------------------------------------------------- kalici yukseltmeler
    "Govde": "Gövde",
    "Zirh Plakasi": "Zırh Plakası",
    "Her seviyede alinan hasar -1.": "Her seviyede alınan hasar -1.",
    "Guc": "Güç",
    "Her seviyede tum hasar +%6.": "Her seviyede tüm hasar +%6.",
    "Her seviyede atis hizi +%5.": "Her seviyede atış hızı +%5.",
    "Itki": "İtki",
    "Her seviyede hareket hizi +%4.": "Her seviyede hareket hızı +%4.",
    "Cekim": "Çekim",
    "Her seviyede toplama yaricapi +%15.": "Her seviyede toplama yarıçapı +%15.",
    "Her seviyede kritik sansi +%3.": "Her seviyede kritik şansı +%3.",
    "Acgozluluk": "Açgözlülük",
    "Her seviyede altin kazanci +%12.": "Her seviyede altın kazancı +%12.",

    # ---------------------------------------------------------------- boss'lar
    "SALTER": "ŞALTER",
    "Devre Mahallesi'nin bekcisi": "Devre Mahallesi'nin bekçisi",
    "Pas Kanallari'nin uc sesi": "Pas Kanalları'nın üç sesi",
    "SULUK KRALICE": "SÜLÜK KRALİÇE",
    "Yuva'nin annesi": "Yuva'nın annesi",
    "Isigin bittigi yer": "Işığın bittiği yer",

    # ---------------------------------------------------------------- araclar
    "Dengeli mudahale avcisi.": "Dengeli müdahale avcısı.",
    "Agir jiro-tank. Dusmanin icine girer.": "Ağır jiro-tank. Düşmanın içine girer.",
    "IZ": "İZ",
    "En hizli. Asla durmaz.": "En hızlı. Asla durmaz.",
    "Zincir avcisi. Yuksek risk.": "Zincir avcısı. Yüksek risk.",

    # ---------------------------------------------------------------- yukseltme kartlari
    "Ofke": "Öfke",
    "Tum hasar +%14": "Tüm hasar +%14",
    "Atis hizi +%12": "Atış hızı +%12",
    "Kosu": "Koşu",
    "Hareket hizi +%9": "Hareket hızı +%9",
    "Oz": "Öz",
    "Zirh": "Zırh",
    "Alinan hasar -2": "Alınan hasar -2",
    "Miknatis": "Mıknatıs",
    "Toplama yaricapi +%35": "Toplama yarıçapı +%35",
    "Sans": "Şans",
    "Kritik sansi +%8": "Kritik şansı +%8",
    "Vahset": "Vahşet",
    "Kritik hasari +%45": "Kritik hasarı +%45",
    "Coklu Atis": "Çoklu Atış",
    "Mermiler +1 dusman deler": "Mermiler +1 düşman deler",
    "Hirs": "Hırs",
    "Altin kazanci +%25": "Altın kazancı +%25",
    "Kivilcim Tabancasi MAX + Coklu Atis": "Kıvılcım Tabancası MAKS + Çoklu Atış",
    "Yorunge Bicaklari MAX + Miknatis": "Yörünge Bıçakları MAKS + Mıknatıs",
    "Zincir Yildirim MAX + Tetik": "Zincir Yıldırım MAKS + Tetik",
    "Nabiz MAX + Oz": "Nabız MAKS + Öz",
    "Dron MAX + Sans": "Dron MAKS + Şans",
    "Fener MAX + Alan": "Fener MAKS + Alan",
    "Isik Mayinlari MAX + Kosu": "Işık Mayınları MAKS + Koşu",
    "Prizma Kirigi MAX + Vahset": "Prizma Kırığı MAKS + Vahşet",
    "Tekillik MAX + Hirs": "Tekillik MAKS + Hırs",
    "Yanki MAX + Ofke": "Yankı MAKS + Öfke",
    "Onarim": "Onarım",
    "Aninda 35 can doldurur.": "Anında 35 can doldurur.",

    # ---------------------------------------------------------------- dusmanlar
    "Yansima": "Yansıma",
    "Kuf": "Küf",
    "Tirmik": "Tırmık",
    "Tukuruk": "Tükürük",
    "Suluk": "Sülük",
    "Kulucka": "Kuluçka",
    "Kararti": "Karartı",

    # ---------------------------------------------------------------- sefer seviyeleri
    "Ilk Kivilcim": "İlk Kıvılcım",
    "Tirmiklar": "Tırmıklar",
    "Bolunme": "Bölünme",
    "Karanlik Kusatma": "Karanlık Kuşatma",
    "Pas Kanallari": "Pas Kanalları",
    "Suluk Yatagi": "Sülük Yatağı",
    "Miknatis Yok": "Mıknatıs Yok",
    "Zirhli Devriye": "Zırhlı Devriye",
    "Firtina": "Fırtına",
    "Tek Kursun": "Tek Kurşun",
    "Elit Akini": "Elit Akını",
    "Sonen Kanallar": "Sönen Kanallar",
    "Cekirdek": "Çekirdek",
    "Korluk": "Körlük",
    "Tasma": "Taşma",
    "Son Kapi": "Son Kapı",
    "KARANLIK KUSATMA": "KARANLIK KUŞATMA",
    "TEK KURSUN": "TEK KURŞUN",
    "ELIT AKINI": "ELİT AKINI",

    # ---------------------------------------------------------------- menu
    "ILK KOSU": "İLK KOŞU",
    "GERI": "GERİ",
    "ISIK SONMEDEN NE KADAR DAYANABILIRSIN?": "IŞIK SÖNMEDEN NE KADAR DAYANABİLİRSİN?",
    "ARACLAR": "ARAÇLAR",
    "CEKIRDEK ODASI": "ÇEKİRDEK ODASI",
    "I  DEVRE MAHALLESI": "I  DEVRE MAHALLESİ",
    "IV  CEKIRDEK": "IV  ÇEKİRDEK",
    "ARAC SEC": "ARAÇ SEÇ",
    "SESSIZ": "SESSİZ",
    "TITRESIM": "TİTREŞİM",
    "ILERLEMEYI SIFIRLA": "İLERLEMEYİ SIFIRLA",
    "EMIN MISIN? TEKRAR BAS": "EMİN MİSİN? TEKRAR BAS",
    "Buradaki yukseltmeler HER kosuda gecerlidir.": "Buradaki yükseltmeler HER koşuda geçerlidir.",
    "EN IYI  {seconds / 60}:{seconds % 60:00}": "EN İYİ  {seconds / 60}:{seconds % 60:00}",
    "Toplam kosu: {data.totalRuns}\\n": "Toplam koşu: {data.totalRuns}\\n",
    "Toplam oldurme: {data.totalKills}\\n": "Toplam öldürme: {data.totalKills}\\n",
    "Toplam altin: {data.totalGoldEarned}": "Toplam altın: {data.totalGoldEarned}",
    "Sefer tamamlandi. Her kare uc yildiz mi?": "Sefer tamamlandı. Her kare üç yıldız mı?",
    "SIRADAKI  {next.region}-{next.indexInRegion}  {next.displayName}":
        "SIRADAKİ  {next.region}-{next.indexInRegion}  {next.displayName}",
    "SIRADAKI": "SIRADAKİ",

    # ---------------------------------------------------------------- kalintilar
    "Kirik Lens": "Kırık Lens",
    "Ac Cekirdek": "Aç Çekirdek",
    "Ters Miknatis": "Ters Mıknatıs",
    "Asiri Yuk": "Aşırı Yük",
    "Cam Zirh": "Cam Zırh",
    "Yanki Tasi": "Yankı Taşı",
    "Sonuk Yildiz": "Sönük Yıldız",
    "Hareket hizin -%20": "Hareket hızın -%20",
    "Her 12 oldurmede 1 can": "Her 12 öldürmede 1 can",
    "Saniyede yarim can sizar — durmak olum": "Saniyede yarım can sızar — durmak ölüm",
    "Atis hizin +%45": "Atış hızın +%45",
    "Aldigin hasar +%30": "Aldığın hasar +%30",
    "Ilk 3 vurusu tamamen yutar": "İlk 3 vuruşu tamamen yutar",
    "Kirildiktan sonra aldigin hasar +%25": "Kırıldıktan sonra aldığın hasar +%25",
    "Alan etkisi +%40, mermi sayisi +1": "Alan etkisi +%40, mermi sayısı +1",
    "Atis hizin -%25": "Atış hızın -%25",
    "Altin x2, tecrube +%20": "Altın ×2, tecrübe +%20",
    "Zirhin 3 azalir ve can yenilenmesi durur": "Zırhın 3 azalır ve can yenilenmesi durur",
    "Hasarin +%35": "Hasarın +%35",
    "Isigin %40 kisalir — dusmani gec gorursun": "Işığın %40 kısalır — düşmanı geç görürsün",
    "Tecrube +%60 — cok daha hizli buyursun": "Tecrübe +%60 — çok daha hızlı büyürsün",
    "Azami canin -%30": "Azami canın -%30",
    "Toplama yaricapi x3, altin +%25": "Toplama yarıçapı ×3, altın +%25",
    "Her gucun bir bedeli var.": "Her gücün bir bedeli var.",
    "Her gucun bir bedeli var. Istersen dokunma.": "Her gücün bir bedeli var. İstersen dokunma.",
    "Temiz kosu da bir secimdir": "Temiz koşu da bir seçimdir",
    "Kalinti": "Kalıntı",
    "{blockCharges} yuk kaldi": "{blockCharges} yük kaldı",
    "Cam kirildi": "Cam kırıldı",

    # ---------------------------------------------------------------- oyun ici paneller
    "MENU": "MENÜ",
    "SEVIYE 2": "SEVİYE 2",
    "SEVIYE {level}": "SEVİYE {level}",
    "BIR YUKSELTME SEC": "BİR YÜKSELTME SEÇ",
    "Baslik": "Başlık",
    "Aciklama": "Açıklama",
    "ISIK SONDU": "IŞIK SÖNDÜ",
    "SURE": "SÜRE",
    "OLDURME": "ÖLDÜRME",
    "SEVIYE": "SEVİYE",
    "SONRAKI": "SONRAKİ",
    "SEVIYE TAMAM": "SEVİYE TAMAM",
    "GELIYOR": "GELİYOR",
    "EVRIM": "EVRİM",
    "Tam puan. Bu seviyede ogrenecegin kalmadi.": "Tam puan. Bu seviyede öğreneceğin kalmadı.",
    "Hasarsiz yildiz: en fazla {Mathf.RoundToInt(level.starDamageLimit)} hasar   •   ":
        "Hasarsız yıldız: en fazla {Mathf.RoundToInt(level.starDamageLimit)} hasar   •   ",
    "Avci yildizi: {level.starKillTarget} oldurme": "Avcı yıldızı: {level.starKillTarget} öldürme",
    "Kacan yildiz: en fazla {Mathf.RoundToInt(level.starDamageLimit)} hasar almaliydin ":
        "Kaçan yıldız: en fazla {Mathf.RoundToInt(level.starDamageLimit)} hasar almalıydın ",
    "({Mathf.RoundToInt(game.DamageTaken)} aldin).": "({Mathf.RoundToInt(game.DamageTaken)} aldın).",
    "Kacan yildiz: {level.starKillTarget} dusman gerekiyordu ({game.Kills} oldurdun).":
        "Kaçan yıldız: {level.starKillTarget} düşman gerekiyordu ({game.Kills} öldürdün).",

    # ---------------------------------------------------------------- rezonans
    "AKIM REZONANSI — atis hizi +%18, kritik +%5": "AKIM REZONANSI — atış hızı +%18, kritik +%5",
    "ISIK REZONANSI — alan +%22, saniyede 0.4 can": "IŞIK REZONANSI — alan +%22, saniyede 0.4 can",
    "KINETIK REZONANS — hasar +%18, +1 delme": "KİNETİK REZONANS — hasar +%18, +1 delme",
    "BOSLUK REZONANSI — toplama +%50, altin +%30": "BOŞLUK REZONANSI — toplama +%50, altın +%30",

    # ---------------------------------------------------------------- silahlar
    "Kivilcim Tabancasi": "Kıvılcım Tabancası",
    "En yakin dusmana otomatik ates eder.": "En yakın düşmana otomatik ateş eder.",
    "PRIZMA": "PRİZMA",
    "Isin uce kirilir, her biri delip gecer.": "Işın üçe kırılır, her biri delip geçer.",
    "Yorunge Bicaklari": "Yörünge Bıçakları",
    "Etrafinda donen bicaklar temas edene hasar verir.": "Etrafında dönen bıçaklar temas edene hasar verir.",
    "SATURN": "SATÜRN",
    "Ic ve dis halka ters doner, dusmani ice ceker.": "İç ve dış halka ters döner, düşmanı içe çeker.",
    "Zincir Yildirim": "Zincir Yıldırım",
    "Hedeften hedefe atlar; her atlamada daha cok yakar.": "Hedeften hedefe atlar; her atlamada daha çok yakar.",
    "FIRTINA CEKIRDEGI": "FIRTINA ÇEKİRDEĞİ",
    "Kesintisiz ark: menzildeki herkes surekli yanar.": "Kesintisiz ark: menzildeki herkes sürekli yanar.",
    "Nabiz": "Nabız",
    "Periyodik sok dalgasi; dusmani geriye iter.": "Periyodik şok dalgası; düşmanı geriye iter.",
    "SUPERNOVA": "SÜPERNOVA",
    "Dev patlama; arkasinda yanan bir halka birakir.": "Dev patlama; arkasında yanan bir halka bırakır.",
    "Kendi hedefini secen refakatci.": "Kendi hedefini seçen refakatçi.",
    "SURU ZEKASI": "SÜRÜ ZEKÂSI",
    "Uc dron ayni hedefe kilitlenir.": "Üç dron aynı hedefe kilitlenir.",
    "Surekli delici isin; hedefe yavas doner.": "Sürekli delici ışın; hedefe yavaş döner.",
    "GUN DOGUMU": "GÜN DOĞUMU",
    "Arenayi tarayan genis gunes isini.": "Arenayı tarayan geniş güneş ışını.",
    "Isik Mayinlari": "Işık Mayınları",
    "Yurudukce arkanda mayin birakir. Durursan hicbir sey birakmazsin.":
        "Yürüdükçe arkanda mayın bırakır. Durursan hiçbir şey bırakmazsın.",
    "Surekli yanan isik izi; uzerinden gecen erir.": "Sürekli yanan ışık izi; üzerinden geçen erir.",
    "Prizma Kirigi": "Prizma Kırığı",
    "Firlatilir ve geri doner; donuste iki kat vurur.": "Fırlatılır ve geri döner; dönüşte iki kat vurur.",
    "GIYOTIN": "GİYOTİN",
    "Dev kirik arenayi sonsuz turlar.": "Dev kırık arenayı sonsuz turlar.",
    "Dusmanlari ceken, sonra patlayan kure.": "Düşmanları çeken, sonra patlayan küre.",
    "Yerinde duran kara delik; icine gireni ogutur.": "Yerinde duran kara delik; içine gireni öğütür.",
    "Yanki": "Yankı",
    "Son saniyelerde ne kadar cok oldurduysen o kadar sert vurur.":
        "Son saniyelerde ne kadar çok öldürdüysen o kadar sert vurur.",
    "Combo 20'yi gecince butun ekran beyazlar.": "Kombo 20'yi geçince bütün ekran beyazlar.",
}

total = 0
for path in FILES:
    if not os.path.exists(path):
        continue
    s = io.open(path, encoding="utf-8").read()
    original = s
    count = 0
    for old, new in T.items():
        needle = '"' + old + '"'
        if needle in s:
            count += s.count(needle)
            s = s.replace(needle, '"' + new + '"')
    if s != original:
        io.open(path, "w", encoding="utf-8").write(s)
        total += count
        print(f"  {count:3d}  {os.path.relpath(path, ROOT)}")

print(f"\n{total} yazi Turkcelestirildi.")
