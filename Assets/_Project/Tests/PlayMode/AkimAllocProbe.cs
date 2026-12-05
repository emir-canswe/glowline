using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// BELLEK AYIRMA TESPITI (GC baskisinin kaynagi).
    ///  1) Bos sahnede editorun kendi payi olculur (telefonda bu yok).
    ///  2) Oyun sahnesi zaman DURDURULARAK sabitlenir (dusman sayisi degismesin),
    ///     sonra zaman akarken olculur.
    ///  3) Her bilesen turu kapatilir; kapatmadan once ve sonra olculen degerlerin
    ///     ortalamasiyla karsilastirilir (kayma ayiklanir).
    /// Sonuc logda "[AKIM ALLOC]".
    /// </summary>
    public class AkimAllocProbe
    {
        static IEnumerator Measure(ProfilerRecorder rec, int frames, Action<double> done)
        {
            yield return null;
            yield return null;
            long sum = 0;
            for (int i = 0; i < frames; i++)
            {
                yield return null;
                sum += rec.LastValue;
            }
            done(sum / (double)frames / 1024.0);
        }

        // Yalnizca oyun/arayuz/girdi bilesenleri: test calistiricisini kapatmak testi durdurur.
        static bool Probeable(Type t)
        {
            string ns = t.Namespace ?? "";
            return ns.StartsWith("Akim") || ns == "TMPro" || ns.StartsWith("UnityEngine.UI") ||
                   ns.StartsWith("UnityEngine.EventSystems") || ns.StartsWith("UnityEngine.InputSystem") ||
                   ns.StartsWith("UnityEngine.Rendering");
        }

        // Teshis araci: normal turda calismaz, yalnizca adiyla secilince calisir:
        //   tools/unity_test.ps1 -Filter "Akim.Tests.AkimAllocProbe"
        [UnityTest]
        [Explicit]
        [Timeout(300000)]
        public IEnumerator Bellek_Ayiran_Sistemi_Bul()
        {
            var rec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var sb = new StringBuilder();

            // 1) test baslangic sahnesi zaten bos: editorun kendi payi
            // (DIKKAT: kok nesneleri kapatma; test calistiricisi da orada, test durur)
            double editor = 0;
            yield return Measure(rec, 90, v => editor = v);
            sb.AppendLine($"[AKIM ALLOC] bos sahne (editor payi): {editor:0.0} KB/kare");

            // 2) oyun sahnesi
            var load = SceneManager.LoadSceneAsync("02_Game", LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            for (float t = 0; t < 4f; t += Time.deltaTime) yield return null;

            double running = 0;
            yield return Measure(rec, 90, v => running = v);
            sb.AppendLine($"[AKIM ALLOC] oyun akarken: {running:0.0} KB/kare");

            // zamani durdur: sahne sabit, karsilastirma adil
            var waves = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.GetType().Name == "WaveDirector");
            waves?.GetType().GetMethod("Stop", Type.EmptyTypes)?.Invoke(waves, null);
            double frozenBase = 0;
            yield return Measure(rec, 90, v => frozenBase = v);
            sb.AppendLine($"[AKIM ALLOC] dalga durunca: {frozenBase:0.0} KB/kare");

            // 3) bilesen bilesen
            var groups = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(b => b != null && b.enabled && Probeable(b.GetType()))
                .GroupBy(b => b.GetType())
                .ToList();

            var results = new List<(string name, double kb)>();
            foreach (var group in groups)
            {
                var list = group.Where(b => b != null && b.enabled).ToList();
                if (list.Count == 0) continue;
                double before = 0, off = 0, after = 0;
                yield return Measure(rec, 25, v => before = v);
                foreach (var b in list) b.enabled = false;
                yield return Measure(rec, 25, v => off = v);
                foreach (var b in list) if (b != null) b.enabled = true;
                yield return Measure(rec, 25, v => after = v);
                results.Add((group.Key.Name + $" (x{list.Count})", (before + after) * 0.5 - off));
            }

            rec.Dispose();

            foreach (var r in results.OrderByDescending(r => r.kb).Take(18))
                sb.AppendLine($"[AKIM ALLOC] {r.name,-44} kapatinca -{r.kb:0.0} KB/kare");
            Debug.Log(sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
