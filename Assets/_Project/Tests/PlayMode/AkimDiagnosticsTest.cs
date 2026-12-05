using System.Collections;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Akim.Tests
{
    /// <summary>
    /// Tahmin etmek yerine olcer: oyun calisirken sahnede GERCEKTEN ne var?
    /// Konum, olcek, sprite, materyal, renderer durumu — hepsi loga basilir.
    /// Gorsel bir sorun "render hatasi mi, mantik hatasi mi" sorusunu bu cevaplar.
    /// </summary>
    public class AkimDiagnosticsTest
    {
        const string SceneName = "02_Game";

        /// <summary>Tip referansi olmadan bir ozellik/alan okur.</summary>
        static object Read(object target, string member)
        {
            if (target == null) return "-";
            var type = target.GetType();
            var prop = type.GetProperty(member);
            if (prop != null) return prop.GetValue(target) ?? "null";
            var field = type.GetField(member);
            if (field != null) return field.GetValue(target) ?? "null";
            return "?";
        }

        [UnityTest]
        public IEnumerator Sahne_Durumunu_Raporla()
        {
            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;

            // Ekran goruntusuyle ayni ani olc ki iki rapor ortussun.
            float elapsed = 0f;
            while (elapsed < 20f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            var sb = new StringBuilder();
            sb.AppendLine("[AKIM TANI] ---- sahne durumu ----");

            var cam = Camera.main;
            if (cam != null)
                sb.AppendLine($"Kamera: pos={cam.transform.position} size={cam.orthographicSize} aspect={cam.aspect:F3}");
            else
                sb.AppendLine("Kamera: YOK");

            var player = GameObject.Find("Player");
            if (player == null)
            {
                sb.AppendLine("Oyuncu: BULUNAMADI");
            }
            else
            {
                sb.AppendLine($"Oyuncu: pos={player.transform.position} aktif={player.activeInHierarchy}");
                var renderers = player.GetComponentsInChildren<SpriteRenderer>(true);
                sb.AppendLine($"Oyuncu altinda {renderers.Length} SpriteRenderer:");
                foreach (var r in renderers)
                {
                    sb.AppendLine(
                        $"   - '{r.name}' aktif={r.gameObject.activeInHierarchy} enabled={r.enabled} " +
                        $"sprite={(r.sprite != null ? r.sprite.name : "YOK")} " +
                        $"renk={r.color} olcek={r.transform.lossyScale.x:F2} " +
                        $"sira={r.sortingOrder} mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "YOK")} " +
                        $"gorunur={r.isVisible}");
                }
            }

            // DIKKAT: havuzlu nesneler [Systems] altinda duruyor, bu yuzden
            // transform.root adina bakmak yanlis sonuc verir. Nesnenin KENDI adina bakilir.
            int enemies = 0, enemiesOnScreen = 0, projectiles = 0, gems = 0;
            float nearestEnemy = float.MaxValue;
            Vector3 playerPos = player != null ? player.transform.position : Vector3.zero;

            float halfH = cam != null ? cam.orthographicSize : 7.2f;
            float halfW = cam != null ? halfH * cam.aspect : halfH;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;

            var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (!t.gameObject.activeInHierarchy) continue;

                if (t.name == "Enemy")
                {
                    enemies++;
                    float d = Vector3.Distance(t.position, playerPos);
                    if (d < nearestEnemy) nearestEnemy = d;
                    if (Mathf.Abs(t.position.x - camPos.x) <= halfW &&
                        Mathf.Abs(t.position.y - camPos.y) <= halfH) enemiesOnScreen++;
                }
                else if (t.name == "Projectile_Bolt") projectiles++;
                else if (t.name == "XpGem") gems++;
            }

            sb.AppendLine($"Aktif dusman: {enemies}  (ekranda {enemiesOnScreen}, en yakini {(enemies > 0 ? nearestEnemy.ToString("F1") : "-")} birim)");
            sb.AppendLine($"Aktif mermi: {projectiles}");
            sb.AppendLine($"Yerdeki kristal: {gems}");
            sb.AppendLine($"Kamera gorus alani: {halfW * 2f:F1} x {halfH * 2f:F1} birim");

            // Proje tipleri test asmdef'inden referans alinamadigi icin
            // tip ADI + yansima ile okunuyor.
            int lightCount = 0;
            var behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);

            foreach (var b in behaviours)
            {
                if (b == null) continue;
                var type = b.GetType();

                switch (type.Name)
                {
                    case "Light2D":
                        lightCount++;
                        sb.AppendLine($"   Isik '{b.name}' tip={Read(b, "lightType")} siddet={Read(b, "intensity")} " +
                                      $"aktif={b.gameObject.activeInHierarchy}");
                        break;

                    case "PlayerHealth":
                        sb.AppendLine($"OYUNCU CANI: {Read(b, "Current")} / {Read(b, "Max")}  " +
                                      $"hayatta={Read(b, "IsAlive")}  dokunulmaz={Read(b, "IsInvulnerable")}");
                        break;

                    case "GameManager":
                        sb.AppendLine($"OYUN DURUMU: {Read(b, "State")}  sure={Read(b, "ElapsedTime")}  " +
                                      $"oldurme={Read(b, "Kills")}  altin={Read(b, "Gold")}");
                        break;

                    case "WeaponInventory":
                        sb.AppendLine($"Tasinan silah: {Read(b, "Count")}");
                        break;

                    case "XpSystem":
                        sb.AppendLine($"Seviye: {Read(b, "Level")}  xp={Read(b, "CurrentXp")}/{Read(b, "XpToNext")}");
                        break;
                }
            }
            sb.AppendLine($"Sahnedeki Light2D sayisi: {lightCount}");

            var trails = Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None);
            if (trails.Length > 0)
            {
                var t = trails[0];
                sb.AppendLine($"Iz materyali: {(t.sharedMaterial != null ? t.sharedMaterial.name : "YOK")} " +
                              $"shader={(t.sharedMaterial != null && t.sharedMaterial.shader != null ? t.sharedMaterial.shader.name : "YOK")}");
            }
            else sb.AppendLine("Iz: hic TrailRenderer yok");

            var grid = GameObject.Find("GridBackground");
            if (grid != null)
            {
                var mr = grid.GetComponent<MeshRenderer>();
                sb.AppendLine($"Izgara: pos={grid.transform.position} olcek={grid.transform.localScale} " +
                              $"mat={(mr != null && mr.sharedMaterial != null ? mr.sharedMaterial.shader.name : "YOK")}");
            }

            sb.AppendLine("[AKIM TANI] ---- bitti ----");
            Debug.Log(sb.ToString());

            Assert.Pass();
        }
    }
}
