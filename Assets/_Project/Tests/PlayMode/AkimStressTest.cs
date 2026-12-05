using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// UZUN KOŞU STRES TESTİ — "bir yerden sonra kasıyor, sonra kapanıyor".
    ///
    /// Kısa testler bu tür hatayı asla göremez: sorun ilk dakikada yoktur,
    /// sınırsız büyüyen bir şey (nesne, liste, bellek) zamanla oyunu boğar.
    /// Bu test oyuncuyu ölümsüz yapıp oyunu hızlandırılmış zamanda ~10 dakika
    /// oynatır, seviye kartlarını kendisi seçer ve her 30 oyun saniyesinde
    /// sahnedeki sayıları kaydeder. Sonunda büyümenin SINIRLI kaldığını ister.
    /// </summary>
    public class AkimStressTest
    {
        const float SimulatedSeconds = 600f;
        const float TimeScale = 4f;
        const float RealBudgetSeconds = 1500f;

        // Kabul sınırları: bunları aşan bir şey varsa telefonda kasma/kapanma demektir.
        const int MaxPickups = 400;
        const int MaxPooledObjects = 2600;
        const float MaxManagedGrowthMb = 150f; // editorun kendi yuku sayilmasin: ilk olcume gore buyume
        const float StuckFailSeconds = 20f;

        readonly List<string> errors = new List<string>();

        void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}");
        }

        static Type FindType(string name)
        {
            Type fallback = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
                foreach (var t in types)
                {
                    if (t == null || t.Name != name) continue;
                    if (t.Namespace != null && t.Namespace.StartsWith("Akim")) return t;
                    fallback ??= t;
                }
            }
            return fallback;
        }

        static MonoBehaviour Find(string typeName)
        {
            foreach (var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (b != null && b.GetType().Name == typeName) return b;
            return null;
        }

        static object Read(object target, string member)
        {
            if (target == null) return null;
            var t = target.GetType();
            var p = t.GetProperty(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null) return p.GetValue(target);
            return t.GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(target);
        }

        static void Write(object target, string member, object value)
        {
            target?.GetType().GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                  ?.SetValue(target, value);
        }

        static object Call(object target, string method, params object[] args)
        {
            return target?.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                         ?.Invoke(target, args);
        }

        static int PooledTotal()
        {
            var registry = Find("PoolRegistry");
            if (registry == null) return -1;

            int total = 0;
            var dict = Read(registry, "pools") as IDictionary;
            if (dict == null) return -1;
            foreach (var pool in dict.Values)
                if (Read(pool, "CreatedCount") is int c) total += c;
            return total;
        }

        [UnityTest]
        [Timeout(1800000)]
        public IEnumerator On_Dakika_Oynaninca_Sinirsiz_Buyume_Yok()
        {
            errors.Clear();
            Application.logMessageReceived += OnLog;

            var gameType = FindType("GameManager");
            gameType?.GetField("RequestedLevel", BindingFlags.Public | BindingFlags.Static)?.SetValue(null, null);
            var modeType = FindType("RunMode");
            gameType?.GetField("RequestedMode", BindingFlags.Public | BindingFlags.Static)
                    ?.SetValue(null, Enum.Parse(modeType, "Endless"));

            var load = SceneManager.LoadSceneAsync("02_Game", LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
            yield return null;

            var game = Find("GameManager");
            var player = Find("PlayerController");
            Assert.IsNotNull(game, "GameManager yok");
            Assert.IsNotNull(player, "Oyuncu yok");

            var health = Read(player, "Health");
            var enemies = Find("EnemyManager");
            var pickups = Find("PickupManager");
            var levelPanel = Find("LevelUpPanel");
            var relicPanel = Find("RelicPanel");

            var report = new StringBuilder();
            report.AppendLine("[AKIM STRES] sn | dusman | yerdeki | havuz nesnesi | yonetilen MB | ort kare ms | maks kare ms");

            int peakPickups = 0, peakPooled = 0;
            float peakMb = 0f;
            float nextSample = 0f;
            float frameSum = 0f, frameMax = 0f;

            // PERFORMANS: kare basina ayrilan bellek (GC baskisi) + ana is parcacigi suresi.
            // Telefonda takilmalarin bas sebebi GC duraklamalari; bunu sayiyla goruyoruz.
            var allocRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            long allocSum = 0, allocMax = 0, allocTotal = 0, framesTotal = 0;
            double mainSum = 0; int mainFrames = 0;
            int gcStart = System.GC.CollectionCount(0);
            int frames = 0;
            float simulated = 0f;

            Time.timeScale = TimeScale;
            float realBegin = Time.realtimeSinceStartup;
            float pausedSince = -1f;
            float stuckTotal = 0f;
            float firstMb = -1f;

            while (simulated < SimulatedSeconds)
            {
                float realStart = Time.realtimeSinceStartup;
                if (realStart - realBegin > RealBudgetSeconds)
                {
                    report.AppendLine($"[AKIM STRES] GERCEK SURE BITTI: {simulated:0} oyun sn simule edilebildi");
                    break;
                }

                // ölümsüz oyuncu: canı ve dokunulmazlığı sürekli doldur
                if (health != null)
                {
                    Write(health, "current", 9999f);
                    Write(health, "max", 9999f);
                }

                // Seviye ve kalıntı panelleri oyunu durdurur; testte ilk seçeneği al.
                if (Mathf.Approximately(Time.timeScale, 0f))
                {
                    if (pausedSince < 0f) pausedSince = realStart;
                    else if (realStart - pausedSince > 5f)
                    {
                        stuckTotal += realStart - pausedSince;
                        Debug.Log($"[AKIM STRES] TAKILDI t={simulated:0} level={(levelPanel != null && levelPanel.gameObject.activeInHierarchy)} relic={(relicPanel != null && relicPanel.gameObject.activeInHierarchy)} state={Read(game, "State")}");
                        pausedSince = realStart;
                    }
                    if (levelPanel != null && levelPanel.gameObject.activeInHierarchy &&
                        Read(levelPanel, "onChosen") != null)
                    {
                        var cards = Read(levelPanel, "cards") as Array;
                        var first = cards != null && cards.Length > 0 ? cards.GetValue(0) : null;
                        Call(first, "HandleClick");
                    }
                    else if (relicPanel != null && relicPanel.gameObject.activeInHierarchy)
                    {
                        Call(relicPanel, "Skip");
                    }
                    if (stuckTotal > StuckFailSeconds)
                    {
                        Time.timeScale = 1f;
                        Application.logMessageReceived -= OnLog;
                        Assert.Fail($"Oyun {simulated:0}. saniyede KILITLENDI: zaman durdu ama secim paneli acik degil " +
                                    $"(state={Read(game, "State")}).");
                    }
                    yield return null;
                    if (Mathf.Approximately(Time.timeScale, 0f)) continue;
                    Time.timeScale = TimeScale;
                }
                else if (!Mathf.Approximately(Time.timeScale, TimeScale))
                {
                    pausedSince = -1f;
                    Time.timeScale = TimeScale;
                }

                yield return null;

                simulated += Time.deltaTime;
                float ms = (Time.realtimeSinceStartup - realStart) * 1000f;
                frameSum += ms; frames++;
                if (ms > frameMax) frameMax = ms;
                if (allocRec.Valid)
                {
                    long a = allocRec.LastValue;
                    allocSum += a; allocTotal += a; framesTotal++;
                    if (a > allocMax) allocMax = a;
                }
                if (mainRec.Valid && mainRec.LastValue > 0) { mainSum += mainRec.LastValue / 1e6; mainFrames++; }

                if (simulated >= nextSample)
                {
                    nextSample += 30f;

                    int alive = Read(enemies, "AliveCount") is int a ? a : -1;
                    int onGround = Read(pickups, "ActiveCount") is int p ? p : -1;
                    int pooled = PooledTotal();
                    float mb = Profiler.GetMonoUsedSizeLong() / (1024f * 1024f);

                    peakPickups = Mathf.Max(peakPickups, onGround);
                    peakPooled = Mathf.Max(peakPooled, pooled);
                    if (firstMb < 0f) firstMb = mb;
                    peakMb = Mathf.Max(peakMb, mb - firstMb);

                    Debug.Log($"[AKIM STRES] {simulated,4:0} gercek={realStart - realBegin:0}s dusman={alive} yerdeki={onGround} havuz={pooled} mb={mb:0.0} ortms={frameSum / Mathf.Max(1, frames):0.00} maksms={frameMax:0.0} " +
                              $"gcKB/kare={allocSum / 1024f / Mathf.Max(1, frames):0.0} gcKBmaks={allocMax / 1024f:0.0} anaMs={(mainFrames > 0 ? mainSum / mainFrames : 0):0.00} gcSayisi={System.GC.CollectionCount(0) - gcStart}");
                    allocSum = 0; allocMax = 0; mainSum = 0; mainFrames = 0;
                    report.AppendLine($"[AKIM STRES] {simulated,4:0} | {alive,6} | {onGround,7} | {pooled,13} | " +
                                      $"{mb,11:0.0} | {frameSum / Mathf.Max(1, frames),11:0.00} | {frameMax,11:0.0}");
                    frameSum = 0f; frameMax = 0f; frames = 0;
                }
            }

            Time.timeScale = 1f;
            Application.logMessageReceived -= OnLog;

            float avgAllocKb = allocTotal / 1024f / Mathf.Max(1, framesTotal);
            report.AppendLine($"[AKIM STRES] OZET: kare basina ort. GC ayirma {avgAllocKb:0.00} KB, toplam GC {System.GC.CollectionCount(0) - gcStart}");
            allocRec.Dispose();
            mainRec.Dispose();

            Debug.Log(report.ToString());

            if (errors.Count > 0)
                Assert.Fail("Uzun koşuda hata oluştu:\n  " + string.Join("\n  ", errors.GetRange(0, Mathf.Min(10, errors.Count))));

            Assert.LessOrEqual(peakPickups, MaxPickups,
                $"Yerdeki nesne sayısı sınırsız büyüyor: {peakPickups} (sınır {MaxPickups})");
            Assert.LessOrEqual(peakPooled, MaxPooledObjects,
                $"Havuzlar sınırsız büyüyor: {peakPooled} nesne (sınır {MaxPooledObjects})");
            Assert.LessOrEqual(peakMb, MaxManagedGrowthMb,
                $"Yönetilen bellek fazla büyüyor: +{peakMb:0} MB (sınır +{MaxManagedGrowthMb})");
            Assert.GreaterOrEqual(simulated, SimulatedSeconds * 0.9f,
                $"Oyun cok yavas: gercek sure butcesinde yalnizca {simulated:0} oyun saniyesi oynanabildi");
        }
    }
}
