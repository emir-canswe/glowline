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
    /// Asama 2 icerigini GERCEKTEN calistirip hata ariyor.
    ///
    /// Normal duman testi sadece baslangic silahini kullanir; 8 yeni silahin
    /// ve boss'un kodu hic calismaz. Bu testler onlari zorla devreye sokar.
    ///
    /// Proje tiplerine referans verilemedigi icin (test asmdef'i Assembly-CSharp'i
    /// referans alamaz) her sey tip ADI + yansima ile yapiliyor.
    /// </summary>
    public class AkimContentTests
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

        static MonoBehaviour FindByTypeName(string typeName)
        {
            var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var b in all)
            {
                if (b != null && b.GetType().Name == typeName) return b;
            }
            return null;
        }

        static object Read(object target, string member)
        {
            if (target == null) return null;
            var type = target.GetType();
            var prop = type.GetProperty(member, BindingFlags.Public | BindingFlags.Instance);
            if (prop != null) return prop.GetValue(target);
            var field = type.GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(target);
        }

        static void Write(object target, string member, object value)
        {
            if (target == null) return;
            var field = target.GetType().GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(target, value);
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            errors.Clear();
            Application.logMessageReceived += OnLog;

            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            yield return null;
        }

        // ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Butun_Silahlar_Kusanilinca_Hatasiz_Calisir()
        {
            // oyuncunun olusmasini bekle
            yield return null;
            yield return null;

            var game = FindByTypeName("GameManager");
            Assert.IsNotNull(game, "GameManager yok.");

            var config = Read(game, "Config") ?? Read(game, "config");
            Assert.IsNotNull(config, "GameConfig okunamadi.");

            var pool = FindByTypeName("UpgradePool");
            Assert.IsNotNull(pool, "UpgradePool yok.");

            var apply = pool.GetType().GetMethod("Apply", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(apply, "UpgradePool.Apply bulunamadi.");

            var upgrades = Read(config, "upgrades") as IEnumerable;
            Assert.IsNotNull(upgrades, "Yukseltme havuzu okunamadi.");

            int equipped = 0;
            foreach (var up in upgrades)
            {
                if (up == null) continue;
                string kind = Read(up, "kind")?.ToString();
                bool isEvolution = Read(up, "isEvolution") is bool b && b;

                if (kind != "WeaponUnlock" || isEvolution) continue;

                apply.Invoke(pool, new[] { up });
                equipped++;
            }

            Assert.Greater(equipped, 5, $"Sadece {equipped} silah kusanildi; 10 bekleniyordu.");

            // hepsi ates etsin diye birkac saniye oynat
            float elapsed = 0f;
            while (elapsed < 12f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            var inventory = FindByTypeName("WeaponInventory");
            int carried = inventory != null && Read(inventory, "Count") is int c ? c : 0;
            Debug.Log($"[AKIM TEST] {equipped} silah uygulandi, {carried} tanesi tasiniyor " +
                      $"(slot siniri geregi hepsi tasinmaz).");

            if (errors.Count > 0)
                Assert.Fail("Silahlar calisirken hata olustu:\n  " + string.Join("\n  ", errors));
        }

        /// <summary>
        /// DORT BOSS'UN HEPSINI sirayla sahneye cagirir ve saldiri fazlarini dondurur.
        /// Birinin calismasi digerlerinin calistigini gostermez — her biri ayri
        /// patern, ayri kod yolu.
        /// </summary>
        [UnityTest]
        public IEnumerator Butun_Bosslar_Hatasiz_Calisir()
        {
            yield return null;

            var bossManager = FindByTypeName("BossManager");
            Assert.IsNotNull(bossManager, "BossManager sahnede yok.");

            var game = FindByTypeName("GameManager");
            var config = Read(game, "Config") ?? Read(game, "config");
            var bosses = Read(config, "bosses") as IList;
            Assert.IsNotNull(bosses, "Boss listesi okunamadi.");
            Assert.AreEqual(4, bosses.Count, "4 boss bekleniyordu.");

            var beginIntro = bossManager.GetType().GetMethod("BeginIntro",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(beginIntro, "BossManager.BeginIntro bulunamadi.");

            var currentField = bossManager.GetType().GetField("current",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(currentField, "BossManager.current bulunamadi.");

            for (int i = 0; i < bosses.Count; i++)
            {
                object bossData = bosses[i];
                string name = Read(bossData, "displayName")?.ToString() ?? $"#{i}";

                beginIntro.Invoke(bossManager, new[] { bossData });

                // giris gecikmesi + sahneye gelme
                float wait = 0f;
                bool appeared = false;
                while (wait < 6f && !appeared)
                {
                    wait += Time.unscaledDeltaTime;
                    appeared = Read(bossManager, "BossActive") is bool a && a;
                    yield return null;
                }

                Assert.IsTrue(appeared, $"Boss '{name}' sahneye gelmedi.");

                // butun saldiri fazlarinin en az bir tur donmesi icin yeterli sure
                float watch = 0f;
                while (watch < 16f)
                {
                    watch += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (errors.Count > 0)
                    Assert.Fail($"Boss '{name}' calisirken hata olustu:\n  " +
                                string.Join("\n  ", errors));

                // sonraki boss icin sahneyi temizle
                var bossComponent = currentField.GetValue(bossManager) as MonoBehaviour;
                if (bossComponent != null) Object.Destroy(bossComponent.gameObject);
                currentField.SetValue(bossManager, null);

                yield return null;
                yield return null;
            }

            if (errors.Count > 0)
                Assert.Fail("Boss turlarinda hata olustu:\n  " + string.Join("\n  ", errors));
        }
    }
}
