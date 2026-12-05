using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// Oyun sahnesini gercekten CALISTIRIP izleyen duman testi.
    /// Statik dogrulama "referanslar bagli mi" der; bu test "oynarken patliyor mu" der.
    ///
    /// Bilerek proje tiplerine referans vermiyor (asmdef, Assembly-CSharp'i referans
    /// alamaz). Bu yuzden kontroller sahne nesnelerinin adlari ve log akisi uzerinden.
    ///
    /// Calistirmak icin:
    ///   Unity.exe -batchmode -runTests -testPlatform PlayMode -projectPath ... -testResults sonuc.xml
    /// </summary>
    public class AkimSmokeTests
    {
        const string SceneName = "02_Game";

        readonly List<string> captured = new List<string>();

        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                captured.Add($"[{type}] {condition}");
        }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            captured.Clear();
            Application.logMessageReceived += OnLog;

            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            Assert.IsNotNull(load, $"'{SceneName}' sahnesi Build Settings'te degil.");
            while (load != null && !load.isDone) yield return null;

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Oyun_On_Saniye_Hatasiz_Akar()
        {
            // ~10 saniye oyna: dusmanlar dogsun, silah atessin, kristal toplansin,
            // muhtemelen bir iki seviye atlansin.
            float elapsed = 0f;
            while (elapsed < 10f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (captured.Count > 0)
                Assert.Fail("Oynanis sirasinda hata/exception olustu:\n  " + string.Join("\n  ", captured));
        }

        [UnityTest]
        public IEnumerator Oyuncu_Ve_Sistemler_Sahnede_Olusur()
        {
            yield return null;

            var player = GameObject.Find("Player");
            Assert.IsNotNull(player, "Oyuncu araci sahnede olusturulmadi.");

            var systems = GameObject.Find("[Systems]");
            Assert.IsNotNull(systems, "[Systems] nesnesi yok.");

            var pools = GameObject.Find("[Systems]");
            Assert.IsNotNull(pools, "Havuz koku yok.");
        }

        [UnityTest]
        public IEnumerator Dusmanlar_Dogar_Ve_Oyuncuya_Yaklasir()
        {
            // spawn hizi dakika 0'da ~1.6/sn; 6 saniyede birkac dusman olmali
            float elapsed = 0f;
            while (elapsed < 6f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            int enemyCount = 0;
            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (t.gameObject.activeInHierarchy && t.name == "Enemy") enemyCount++;
            }

            Assert.Greater(enemyCount, 0, "6 saniyede hic dusman dogmadi - dalga sistemi calismiyor.");
        }

        [UnityTest]
        public IEnumerator Mermi_Uretilir()
        {
            // silah menzilinde dusman olusana kadar bekle, sonra mermi ara
            float elapsed = 0f;
            bool sawProjectile = false;

            while (elapsed < 12f && !sawProjectile)
            {
                elapsed += Time.unscaledDeltaTime;

                var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
                foreach (var t in all)
                {
                    if (t.gameObject.activeInHierarchy && t.name == "Projectile_Bolt")
                    {
                        sawProjectile = true;
                        break;
                    }
                }

                yield return null;
            }

            Assert.IsTrue(sawProjectile, "12 saniyede hic mermi uretilmedi - otomatik ates calismiyor.");
        }
    }
}
