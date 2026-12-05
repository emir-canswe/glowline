using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// BOSS GERÇEKTEN VURULABİLİYOR MU?
    ///
    /// Silahlar hedefi düşman grid'inden seçiyordu ve boss orada yoktu: hiçbir
    /// silah boss'a ateş etmiyor, mermiler ona çarpmıyordu. Mevcut "zaferle biter"
    /// testi boss'a hasarı doğrudan verdiği için bunu görmedi. Bu test boss'u
    /// oyuncunun yanına koyar, yalnızca otomatik silahlara bırakır ve canın
    /// düştüğünü ister.
    /// </summary>
    public class AkimBossTests
    {
        static MonoBehaviour Find(string typeName)
        {
            foreach (var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b != null && b.GetType().Name == typeName) return b;
            return null;
        }

        static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
                foreach (var t in types)
                    if (t != null && t.Name == name && t.Namespace != null && t.Namespace.StartsWith("Akim")) return t;
            }
            return null;
        }

        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Boss_Otomatik_Silahlarla_Hasar_Alir()
        {
            var gameType = FindType("GameManager");
            gameType?.GetField("RequestedLevel", BindingFlags.Public | BindingFlags.Static)?.SetValue(null, null);
            gameType?.GetField("RequestedMode", BindingFlags.Public | BindingFlags.Static)
                    ?.SetValue(null, Enum.Parse(FindType("RunMode"), "Endless"));

            var load = SceneManager.LoadSceneAsync("02_Game", LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
            yield return null;

            var game = Find("GameManager");
            var player = Find("PlayerController");
            var bosses = Find("BossManager");
            Assert.IsNotNull(bosses, "BossManager yok");

            var config = gameType.GetProperty("Config", All)?.GetValue(game);
            var list = config?.GetType().GetField("bosses")?.GetValue(config) as IList;
            Assert.IsTrue(list != null && list.Count > 0, "Config'te boss yok");

            // olumsuz oyuncu
            var health = player.GetType().GetProperty("Health", All)?.GetValue(player);

            bosses.GetType().GetMethod("BeginIntro", All).Invoke(bosses, new[] { list[0] });

            MonoBehaviour boss = null;
            float wait = 0f;
            while (boss == null && wait < 15f)
            {
                boss = bosses.GetType().GetProperty("Current", All)?.GetValue(bosses) as MonoBehaviour;
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.IsNotNull(boss, "Boss dogmadi");

            var normalized = boss.GetType().GetProperty("HealthNormalized", All);
            float start = (float)normalized.GetValue(boss);

            float t = 0f;
            while (t < 8f && boss != null)
            {
                health?.GetType().GetField("current", All)?.SetValue(health, 9999f);
                // boss'u silah menzilinde tut
                boss.transform.position = player.transform.position + new Vector3(0f, 3.2f, 0f);
                t += Time.deltaTime;
                yield return null;
            }

            float end = boss != null ? (float)normalized.GetValue(boss) : 0f;
            Assert.Less(end, start - 0.005f,
                $"Boss 8 saniyede hasar almadi (can {start:0.000} -> {end:0.000}): silahlar boss'u hedeflemiyor.");
        }
    }
}
