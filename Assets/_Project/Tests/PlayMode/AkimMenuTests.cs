using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// Menu sahnesini gercekten calistirir: panelleri gezer, Cekirdek Odasi'ndan
    /// yukseltme satin alir, kaydin diske yazildigini dogrular.
    ///
    /// Menu "sadece arayuz" degil — altin, kalici yukseltmeler ve kayit burada
    /// isleniyor. Bozulursa oyuncu ilerlemesini kaybeder.
    /// </summary>
    public class AkimMenuTests
    {
        const string MenuScene = "01_MainMenu";

        readonly List<string> errors = new List<string>();

        void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}");
        }

        static MonoBehaviour Find(string typeName)
        {
            var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (var b in all)
                if (b != null && b.GetType().Name == typeName) return b;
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

        [UnitySetUp]
        public IEnumerator Setup()
        {
            errors.Clear();
            Application.logMessageReceived += OnLog;

            var load = SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Single);
            Assert.IsNotNull(load, $"'{MenuScene}' Build Settings'te degil.");
            while (load != null && !load.isDone) yield return null;

            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Menu_Panelleri_Hatasiz_Gezilir()
        {
            var controller = Find("MainMenuController");
            Assert.IsNotNull(controller, "MainMenuController yok.");

            var show = controller.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(show, "MainMenuController.Show bulunamadi.");

            var panelEnum = controller.GetType().GetNestedType("Panel");
            Assert.IsNotNull(panelEnum, "Panel enum'u bulunamadi.");

            // butun panelleri sirayla ac ve kapat
            foreach (var value in System.Enum.GetValues(panelEnum))
            {
                show.Invoke(controller, new object[] { value, false });

                float wait = 0f;
                while (wait < 0.6f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (errors.Count > 0)
                Assert.Fail("Menu gezilirken hata olustu:\n  " + string.Join("\n  ", errors));
        }

        [UnityTest]
        public IEnumerator Yukseltme_Satin_Alinir_Ve_Diske_Yazilir()
        {
            var meta = Find("MetaProgression");
            Assert.IsNotNull(meta, "MetaProgression yok.");

            // Test BILINEN bir durumdan baslamali. Onceki kosularin kayitli
            // ilerlemesi birikince yukseltme max seviyeye ulasiyor ve satin alma
            // hakli olarak reddediliyordu — testin kendi kirliligine takilmasi.
            var reset = meta.GetType().GetMethod("ResetProgress", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(reset, "MetaProgression.ResetProgress bulunamadi.");
            reset.Invoke(meta, null);

            var data = Read(meta, "Data");
            Assert.IsNotNull(data, "Kayit verisi okunamadi.");

            // test icin altin ver
            var goldField = data.GetType().GetField("gold", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(goldField, "SaveData.gold bulunamadi.");
            goldField.SetValue(data, 99999);

            var upgrades = Read(meta, "upgrades") as IList;
            Assert.IsNotNull(upgrades, "Meta yukseltme listesi okunamadi.");
            Assert.Greater(upgrades.Count, 0, "Hic meta yukseltme tanimli degil.");

            var purchase = meta.GetType().GetMethod("Purchase", BindingFlags.Public | BindingFlags.Instance);
            var levelOf = meta.GetType().GetMethod("LevelOf", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(purchase, "MetaProgression.Purchase bulunamadi.");
            Assert.IsNotNull(levelOf, "MetaProgression.LevelOf bulunamadi.");

            object first = upgrades[0];
            int before = (int)levelOf.Invoke(meta, new[] { first });

            bool bought = (bool)purchase.Invoke(meta, new[] { first });
            Assert.IsTrue(bought, "Bol altina ragmen yukseltme satin alinamadi.");

            int after = (int)levelOf.Invoke(meta, new[] { first });
            Assert.AreEqual(before + 1, after, "Yukseltme seviyesi artmadi.");

            yield return null;

            // kayit dosyasi gercekten yazilmis mi?
            string path = Path.Combine(Application.persistentDataPath, "akim_save.json");
            Assert.IsTrue(File.Exists(path), $"Kayit dosyasi olusmadi: {path}");

            string json = File.ReadAllText(path);
            Assert.IsNotEmpty(json, "Kayit dosyasi bos.");
            Assert.IsTrue(json.Contains("metaUpgrades"), "Kayitta yukseltme bolumu yok.");

            Debug.Log($"[AKIM TEST] Kayit yazildi: {path} ({json.Length} karakter)");

            // Test kendi verdigi altini ve aldigi yukseltmeleri GERCEK kayitta
            // birakmamali; yoksa oyuncunun ilerlemesini kirletir.
            reset.Invoke(meta, null);
            Debug.Log("[AKIM TEST] Kayit temizlendi.");

            if (errors.Count > 0)
                Assert.Fail("Satin alma sirasinda hata olustu:\n  " + string.Join("\n  ", errors));
        }

    }
}
