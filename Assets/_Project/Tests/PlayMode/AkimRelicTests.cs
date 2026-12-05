using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// KALINTILAR ve SEFER zaferi — iki sistemin de sadece derlenmesi yetmez,
    /// gercekten calismasi lazim.
    ///
    /// Kalintilarda asil risk sessiz basarisizlik: etki uygulanmaz ama hata da
    /// vermez; oyuncu "sanki bir sey oldu" diye oynar. Bu yuzden testler
    /// metinleri degil OLCULEN DEGERLERI kontrol eder.
    ///
    /// Test asmdef'i Assembly-CSharp'i referans alamadigi icin her sey tip ADI
    /// ve yansima ile yapilir.
    /// </summary>
    public class AkimRelicTests
    {
        const string SceneName = "02_Game";

        readonly List<string> errors = new List<string>();

        void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}");
        }

        // ------------------------------------------------------------------
        // yansima yardimcilari
        // ------------------------------------------------------------------

        /// <summary>
        /// Tip adini bulur. AKIM tiplerine ONCELIK verir: Unity'nin kendi
        /// assembly'lerinde ayni adli tipler var (ornegin RunMode) ve ilk
        /// eslesen alinirsa yanlis tip donuyor — hata da ancak Enum.Parse
        /// cagrilinca, hic alakasiz bir yerde patliyor.
        /// </summary>
        static Type FindType(string typeName)
        {
            Type fallback = null;

            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }

                foreach (var t in types)
                {
                    if (t == null || t.Name != typeName) continue;
                    if (t.Namespace != null && t.Namespace.StartsWith("Akim")) return t;
                    fallback ??= t;
                }
            }

            return fallback;
        }

        static MonoBehaviour FindByTypeName(string typeName)
        {
            var all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var b in all)
                if (b != null && b.GetType().Name == typeName) return b;
            return null;
        }

        static object Read(object target, string member)
        {
            if (target == null) return null;
            var type = target.GetType();
            var prop = type.GetProperty(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (prop != null) return prop.GetValue(target);
            var field = type.GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(target);
        }

        static void Write(object target, string member, object value)
        {
            if (target == null) return;
            var field = target.GetType().GetField(member,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(target, value);
        }

        static object Call(object target, string method, params object[] args)
        {
            if (target == null) return null;
            var m = target.GetType().GetMethod(method,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return m?.Invoke(target, args);
        }


        /// <summary>
        /// Statik uyeyi yazar. GameManager.RequestedMode bir ALAN, property degil:
        /// sadece GetProperty denenirse null doner ve yazma SESSIZCE kaybolur —
        /// test de "kampanya baslamadi" diye yanlis yere isaret eder.
        /// </summary>
        static void WriteStatic(Type type, string member, object value)
        {
            Assert.IsNotNull(type, $"Tip bulunamadi ({member} yazilamadi).");

            var prop = type.GetProperty(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop != null && prop.CanWrite) { prop.SetValue(null, value); return; }

            var field = type.GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, $"Statik uye bulunamadi: {type.Name}.{member}");
            field.SetValue(null, value);
        }

        static object ReadStatic(Type type, string member)
        {
            if (type == null) return null;

            var prop = type.GetProperty(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop != null) return prop.GetValue(null);

            return type.GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                       ?.GetValue(null);
        }

        static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        static IEnumerator LoadGame()
        {
            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            errors.Clear();
            Application.logMessageReceived += OnLog;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;

            // Kampanya istegi sonraki teste sizmamali.
            var gameType = FindType("GameManager");
            if (gameType != null)
            {
                WriteStatic(gameType, "RequestedLevel", null);
                var endlessType = FindType("RunMode");
                if (endlessType != null)
                    WriteStatic(gameType, "RequestedMode", Enum.Parse(endlessType, "Endless"));
            }

            yield return null;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Sekiz kalintinin HEPSI sirayla alinir ve oyun calismaya devam eder.
        /// Biri calisti diye digerleri calisiyor demek degil — her birinin ayri
        /// kod yolu var (isik, kalkan, sizinti, oldurme sayaci).
        /// </summary>
        [UnityTest]
        public IEnumerator Butun_Kalintilar_Hatasiz_Uygulanir()
        {
            yield return LoadGame();

            var relicSystem = FindByTypeName("RelicSystem");
            Assert.IsNotNull(relicSystem, "RelicSystem sahnede yok.");

            var game = FindByTypeName("GameManager");
            var config = Read(game, "Config");
            Assert.IsNotNull(config, "GameConfig okunamadi.");

            var relics = Read(config, "relics") as IList;
            Assert.IsNotNull(relics, "Kalinti listesi okunamadi.");
            Assert.GreaterOrEqual(relics.Count, 8, "En az 8 kalinti bekleniyordu.");

            var take = relicSystem.GetType().GetMethod("Take", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(take, "RelicSystem.Take bulunamadi.");

            for (int i = 0; i < relics.Count; i++)
            {
                take.Invoke(relicSystem, new[] { relics[i] });
                yield return null;
            }

            var owned = Read(relicSystem, "Owned") as IList;
            Assert.AreEqual(relics.Count, owned?.Count ?? 0,
                "Alinan kalinti sayisi listedekiyle ayni olmali.");

            // hepsi birlikte calisirken oyun donsun
            yield return Wait(6f);

            if (errors.Count > 0)
                Assert.Fail("Kalintilar calisirken hata olustu:\n  " + string.Join("\n  ", errors));
        }

        /// <summary>
        /// Kalinti kesinlikle OLCULEBILIR bir sey yapmali. Burada en kolay
        /// olculen ikisi deneniyor: Cam Zirh vurusu yutuyor mu, Kirik Lens
        /// hasari gercekten artiriyor mu.
        /// </summary>
        [UnityTest]
        public IEnumerator Kalinti_Etkileri_Gercekten_Uygulanir()
        {
            yield return LoadGame();

            var relicSystem = FindByTypeName("RelicSystem");
            var game = FindByTypeName("GameManager");
            var player = FindByTypeName("PlayerController");
            Assert.IsNotNull(relicSystem, "RelicSystem yok.");
            Assert.IsNotNull(player, "Oyuncu dogmamis.");

            var config = Read(game, "Config");
            var relics = Read(config, "relics") as IList;
            Assert.IsNotNull(relics);

            object lens = null, cam = null;
            foreach (var r in relics)
            {
                string id = Read(r, "id")?.ToString();
                if (id == "lens") lens = r;
                if (id == "cam") cam = r;
            }

            Assert.IsNotNull(lens, "'lens' kimlikli kalinti yok.");
            Assert.IsNotNull(cam, "'cam' kimlikli kalinti yok.");

            // --- Kirik Lens: hasar gercekten artmali ---
            var stats = Read(player, "Stats");
            Assert.IsNotNull(stats, "Oyuncunun StatBlock'u okunamadi.");

            var getMethod = stats.GetType().GetMethod("Get", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(getMethod, "StatBlock.Get bulunamadi.");

            var statType = FindType("Stat");
            object damageStat = Enum.Parse(statType, "Damage");

            float before = Convert.ToSingle(getMethod.Invoke(stats, new[] { damageStat }));
            Call(relicSystem, "Take", lens);
            yield return null;
            float after = Convert.ToSingle(getMethod.Invoke(stats, new[] { damageStat }));

            Assert.Greater(after, before * 1.2f,
                $"Kirik Lens hasari artirmadi: {before} -> {after}");

            // --- Cam Zirh: ilk vuruslari yutmali ---
            var health = Read(player, "Health") as MonoBehaviour;
            Assert.IsNotNull(health, "PlayerHealth okunamadi.");

            Call(relicSystem, "Take", cam);
            yield return null;

            int charges = Convert.ToInt32(Read(health, "BlockCharges"));
            Assert.AreEqual(3, charges, "Cam Zirh 3 yuk vermeliydi.");

            float hpBefore = Convert.ToSingle(Read(health, "Current"));

            var damageType = FindType("DamageInfo");
            var takeDamage = health.GetType().GetMethod("TakeDamage",
                BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(takeDamage, "PlayerHealth.TakeDamage bulunamadi.");

            for (int i = 0; i < 3; i++)
            {
                // i-frame'i sifirla, yoksa ikinci vurus hic islenmez
                Write(health, "invulnerableFor", 0f);

                object info = Activator.CreateInstance(damageType);
                var amountField = damageType.GetField("Amount",
                    BindingFlags.Public | BindingFlags.Instance);
                amountField?.SetValue(info, 10f);

                takeDamage.Invoke(health, new[] { info });
                yield return null;
            }

            float hpAfter = Convert.ToSingle(Read(health, "Current"));
            Assert.AreEqual(hpBefore, hpAfter, 0.01f,
                $"Cam Zirh ilk 3 vurusu yutmaliydi: {hpBefore} -> {hpAfter}");
            Assert.AreEqual(0, Convert.ToInt32(Read(health, "BlockCharges")),
                "Uc vurustan sonra kalkan yuku bitmeliydi.");

            if (errors.Count > 0)
                Assert.Fail("Kalinti etkileri sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        /// <summary>
        /// Teklif paneli acilip kapanabilmeli ve oyunu kilitlememeli.
        /// En tehlikeli hata burada: panel acilir, secim yapilir ama timeScale
        /// 0'da kalir — oyun donar.
        /// </summary>
        [UnityTest]
        public IEnumerator Kalinti_Paneli_Acilip_Oyunu_Birakir()
        {
            yield return LoadGame();

            var relicSystem = FindByTypeName("RelicSystem");
            Assert.IsNotNull(relicSystem, "RelicSystem yok.");

            // takvimi hemen tetiklenecek sekilde yeniden yaz
            var schedule = Read(relicSystem, "schedule") as IList;
            Assert.IsNotNull(schedule, "Teklif takvimi okunamadi.");
            schedule.Clear();
            schedule.Add(0f);
            Write(relicSystem, "nextOffer", 0);

            var panel = Read(relicSystem, "panel") as MonoBehaviour;
            Assert.IsNotNull(panel, "RelicPanel bagli degil.");

            // TickSchedule Update icinde; birkac kare bekle
            float waited = 0f;
            while (waited < 2f && !panel.gameObject.activeInHierarchy)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(panel.gameObject.activeInHierarchy, "Kalinti paneli acilmadi.");
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Panel acikken oyun durmaliydi.");

            var cards = Read(panel, "cards") as Array;
            Assert.IsNotNull(cards, "Kartlar okunamadi.");
            Assert.GreaterOrEqual(cards.Length, 2, "Iki kart bekleniyordu.");

            var firstCard = cards.GetValue(0) as MonoBehaviour;
            Assert.IsNotNull(firstCard, "Ilk kart yok.");
            Assert.IsTrue(firstCard.gameObject.activeSelf, "Ilk kart gosterilmedi.");

            // karta tiklanmis gibi davran
            Call(firstCard, "HandleClick");
            yield return null;
            yield return null;

            Assert.AreEqual(1f, Time.timeScale, 0.001f,
                "Secimden sonra oyun devam etmeliydi (timeScale 1).");

            var owned = Read(relicSystem, "Owned") as IList;
            Assert.AreEqual(1, owned?.Count ?? 0, "Secilen kalinti alinmis olmaliydi.");

            yield return Wait(2f);

            if (errors.Count > 0)
                Assert.Fail("Kalinti paneli sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        /// <summary>
        /// SEFER zaferi: seviye temizlenince yildiz hesaplanmali, kaydedilmeli
        /// ve sonuc ekrani acilmali.
        /// </summary>
        [UnityTest]
        public IEnumerator Sefer_Seviyesi_Zaferle_Bitebilir()
        {
            // Oyuncunun gercek kaydi kirlenmesin.
            var metaType = FindType("MetaProgression");
            var instanceProp = metaType?.GetProperty("Instance",
                BindingFlags.Public | BindingFlags.Static);

            var gameType = FindType("GameManager");
            Assert.IsNotNull(gameType, "GameManager tipi bulunamadi.");

            // once sahneyi yukle ki config ve seviyeler elimizde olsun
            yield return LoadGame();

            var game = FindByTypeName("GameManager");
            var config = Read(game, "Config");
            var levels = Read(config, "levels") as IList;
            Assert.IsNotNull(levels, "Seviye listesi okunamadi.");
            Assert.Greater(levels.Count, 0, "Hic sefer seviyesi yok.");

            object firstLevel = levels[0];
            string levelId = Read(firstLevel, "id")?.ToString();

            var meta = instanceProp?.GetValue(null);
            Call(meta, "ResetProgress");

            // kampanya olarak yeniden baslat
            var modeType = FindType("RunMode");
            WriteStatic(gameType, "RequestedMode", Enum.Parse(modeType, "Campaign"));
            WriteStatic(gameType, "RequestedLevel", firstLevel);

            yield return LoadGame();

            game = FindByTypeName("GameManager");
            Assert.IsNotNull(game, "GameManager yok.");
            Assert.AreEqual("Campaign", Read(game, "Mode")?.ToString(), "Kampanya modunda baslamadi.");
            Assert.IsNotNull(Read(game, "Level"), "Seviye verisi bagli degil.");

            yield return Wait(3f);

            Call(game, "OnLevelCleared");
            yield return null;

            Assert.AreEqual("Won", Read(game, "State")?.ToString(), "Durum 'Won' olmaliydi.");

            var result = FindByTypeName("ResultPanel");
            Assert.IsNotNull(result, "ResultPanel sahnede yok.");
            Assert.IsTrue(result.gameObject.activeInHierarchy, "Sonuc ekrani acilmadi.");

            meta = instanceProp?.GetValue(null);
            var data = Read(meta, "Data");
            int stars = Convert.ToInt32(Call(data, "GetStars", levelId));
            Assert.GreaterOrEqual(stars, 1, $"'{levelId}' icin yildiz kaydedilmedi.");
            Assert.LessOrEqual(stars, 3, "Yildiz sayisi 3'u gecemez.");

            Debug.Log($"[AKIM TEST] Sefer '{levelId}' {stars} yildizla tamamlandi.");

            // kaydi temiz birak
            Call(meta, "ResetProgress");

            if (errors.Count > 0)
                Assert.Fail("Sefer zaferi sirasinda hata:\n  " + string.Join("\n  ", errors));
        }
        /// <summary>
        /// OLUMDE KAZANILAN ALTIN KAYDA GIDER.
        ///
        /// Burada gercek bir hata vardi: MetaProgression.SubmitRun imzasi
        /// (id, sure, oldurme, SEVIYE, ALTIN) iken olum yolunda altin ve seviye
        /// TERS veriliyordu. Olen oyuncu kasasina altin yerine "seviye kadar"
        /// (yani 1-2) altin yaziyordu. Kosularin cogu olumle bittigi icin meta
        /// ilerleme pratikte hic calismiyordu ve hicbir sey hata vermiyordu.
        /// </summary>
        [UnityTest]
        public IEnumerator Olumde_Kazanilan_Altin_Kayda_Gider()
        {
            var metaType = FindType("MetaProgression");
            var instanceProp = metaType?.GetProperty("Instance",
                BindingFlags.Public | BindingFlags.Static);

            yield return LoadGame();

            var meta = instanceProp?.GetValue(null);
            Assert.IsNotNull(meta, "MetaProgression yok.");
            Call(meta, "ResetProgress");

            var game = FindByTypeName("GameManager");
            Assert.IsNotNull(game, "GameManager yok.");

            // kosuda belirgin bir altin biriktigini varsay: degeri dogrudan yaz
            const int earned = 137;
            var goldProp = game.GetType().GetProperty("Gold",
                BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(goldProp, "GameManager.Gold yok.");
            goldProp.GetSetMethod(true)?.Invoke(game, new object[] { earned });

            Assert.AreEqual(earned, Convert.ToInt32(Read(game, "Gold")),
                "Test altini yazilamadi.");

            var data = Read(meta, "Data");
            int before = Convert.ToInt32(Read(data, "gold"));

            Call(game, "OnPlayerDied");
            yield return null;

            data = Read(meta, "Data");
            int after = Convert.ToInt32(Read(data, "gold"));

            Assert.AreEqual(before + earned, after,
                $"Olunce kazanilan altin kasaya gecmedi: {before} -> {after} (beklenen +{earned})");

            Call(meta, "ResetProgress");

            if (errors.Count > 0)
                Assert.Fail("Olum sonrasi kayit sirasinda hata:\n  " + string.Join("\n  ", errors));
        }
    }
}
