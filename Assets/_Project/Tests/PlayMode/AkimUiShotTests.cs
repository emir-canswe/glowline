using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Akim.Tests
{
    /// <summary>
    /// BUTUN EKRANLARIN KARESINI ALIR: menu, oyun ici, Sefer haritasi, kalinti
    /// secimi, zafer ekrani, olum ekrani, Cekirdek Odasi, araclar.
    ///
    /// Neden sart: onceki turda bulunan 8 gercek hatanin 4'unu SADECE ekran
    /// goruntusu yakaladi. Derleme gecebilir, test yesil olabilir, dogrulama
    /// 0 hata diyebilir — ama yazi ekranin disinda kalmis olabilir.
    ///
    /// Kare NASIL alinir (bu kisim iki kez yanlis yapildi, o yuzden uzun yaziyorum):
    /// Arayuz Screen Space Overlay oldugu icin kameraya hic girmez. Canvas'i
    /// gecici olarak kameraya baglamak da yetmedi: CanvasScaler batch modda
    /// Screen.width/height'e bakiyor, biz ise kendi RenderTexture'imiza
    /// ciziyoruz — kare telefondaki yerlesimle alakasiz cikiyordu (her sey
    /// iki kat buyuk ve kirpik).
    ///
    /// Cozum: canvas DUNYA UZAYINA alinir, boyutu tam 1080x1920 birim yapilir
    /// ve sadece onu goren gecici bir ortografik kamerayla cizilir. Artik
    /// Screen'in ne oldugu hic onemli degil. Oyun dunyasi gerektiginde ayri
    /// cizilip arayuzun altina bindirilir.
    /// </summary>
    public class AkimUiShotTests
    {
        // Varsayilan kare boyutu (dogrulama kareleri). Magaza kareleri 1080x1920 ister.
        static int Width = 620;
        static int Height = 1102;

        // Oyunun tasarim cozunurlugu. Kare bununla birebir ayni oranda alinir.
        const float RefWidth = 1080f;
        const float RefHeight = 1920f;

        readonly List<string> errors = new List<string>();

        void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {condition}");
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

            var gameType = FindType("GameManager");
            if (gameType != null)
            {
                WriteStatic(gameType, "RequestedLevel", null);
                var modeType = FindType("RunMode");
                if (modeType != null)
                    WriteStatic(gameType, "RequestedMode", Enum.Parse(modeType, "Endless"));
            }

            yield return null;
        }

        // ------------------------------------------------------------------
        // yansima yardimcilari
        // ------------------------------------------------------------------

        /// <summary>
        /// Tip adini bulur. AKIM tiplerine ONCELIK verir: Unity'nin kendi
        /// assembly'lerinde ayni adli tipler var (ornegin RunMode) ve ilk
        /// eslesen alinirsa yanlis tip doner.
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
            target?.GetType()
                  .GetField(member, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                  ?.SetValue(target, value);
        }

        static object Call(object target, string method, params object[] args)
        {
            var m = target?.GetType().GetMethod(method,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            return m?.Invoke(target, args);
        }

        /// <summary>
        /// Statik uyeyi yazar. GameManager.RequestedMode bir ALAN, property degil:
        /// sadece GetProperty denenirse null doner ve yazma SESSIZCE kaybolur.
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

        static IEnumerator LoadScene(string name)
        {
            var load = SceneManager.LoadSceneAsync(name, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
            yield return null;
        }

        static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        // ------------------------------------------------------------------
        // kare yakalama
        // ------------------------------------------------------------------

        static void RenderInto(Camera cam, RenderTexture rt)
        {
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request))
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
            }
            else
            {
                var previous = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = previous;
            }
        }

        static Color[] ReadPixels(RenderTexture rt)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;

            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();

            RenderTexture.active = previous;

            var pixels = tex.GetPixels();
            UnityEngine.Object.DestroyImmediate(tex);
            return pixels;
        }

        /// <summary>
        /// Ekranin karesini yazar. includeWorld true ise once oyun dunyasi
        /// cizilir, arayuz onun UZERINE bindirilir — boylece hem HUD hem sahne
        /// gercekte gorundugu gibi cikar.
        /// </summary>
        static IEnumerator Capture(string fileName, bool includeWorld = false)
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            Assert.IsNotNull(canvas, "Sahnede Canvas yok.");

            var canvasRect = canvas.GetComponent<RectTransform>();

            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousSize = canvasRect.sizeDelta;
            var previousPos = canvasRect.position;
            var previousRot = canvasRect.rotation;
            var previousScale = canvasRect.localScale;

            var scaler = canvas.GetComponent<CanvasScaler>();
            bool scalerWasEnabled = scaler != null && scaler.enabled;
            if (scaler != null) scaler.enabled = false;   // dunya uzayinda isi yok

            // --- once oyun dunyasi (istenirse) ---
            Color[] world = null;
            if (includeWorld)
            {
                var gameCam = Camera.main;
                Assert.IsNotNull(gameCam, "Sahnede MainCamera yok.");

                canvas.enabled = false;              // arayuzu dunya karesinden cikar
                yield return null;

                var worldRt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                worldRt.Create();
                RenderInto(gameCam, worldRt);
                world = ReadPixels(worldRt);

                worldRt.Release();
                UnityEngine.Object.DestroyImmediate(worldRt);

                canvas.enabled = true;
            }

            // --- arayuzu dunya uzayinda, tam 1080x1920 birim olarak kur ---
            canvas.renderMode = RenderMode.WorldSpace;
            canvasRect.sizeDelta = new Vector2(RefWidth, RefHeight);
            canvasRect.position = new Vector3(10000f, 10000f, 0f);   // sahneden uzak
            canvasRect.rotation = Quaternion.identity;
            canvasRect.localScale = Vector3.one;

            var shotGo = new GameObject("AkimCaptureCamera");
            var shotCam = shotGo.AddComponent<Camera>();
            shotCam.orthographic = true;
            shotCam.orthographicSize = RefHeight * 0.5f;
            shotCam.aspect = RefWidth / RefHeight;
            shotCam.nearClipPlane = 0.1f;
            shotCam.farClipPlane = 5000f;
            shotCam.clearFlags = CameraClearFlags.SolidColor;
            shotCam.backgroundColor = includeWorld
                ? new Color(0f, 0f, 0f, 0f)                      // saydam: dunya altta
                : new Color(0.024f, 0.039f, 0.078f, 1f);         // oyunun koyu zemini
            shotGo.transform.position = new Vector3(10000f, 10000f, -100f);

            canvas.worldCamera = shotCam;

            // Render modu degisince TMP mesh'leri hemen yenilenmiyor.
            Canvas.ForceUpdateCanvases();
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;

            var uiRt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            uiRt.Create();
            RenderInto(shotCam, uiRt);
            var ui = ReadPixels(uiRt);

            uiRt.Release();
            UnityEngine.Object.DestroyImmediate(uiRt);
            UnityEngine.Object.DestroyImmediate(shotGo);

            // --- eski haline dondur ---
            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            canvasRect.sizeDelta = previousSize;
            canvasRect.position = previousPos;
            canvasRect.rotation = previousRot;
            canvasRect.localScale = previousScale;
            if (scaler != null) scaler.enabled = scalerWasEnabled;

            // --- birlestir ---
            if (world != null)
            {
                for (int i = 0; i < ui.Length; i++)
                {
                    float a = ui[i].a;
                    ui[i] = new Color(
                        ui[i].r * a + world[i].r * (1f - a),
                        ui[i].g * a + world[i].g * (1f - a),
                        ui[i].b * a + world[i].b * (1f - a),
                        1f);
                }
            }
            else
            {
                for (int i = 0; i < ui.Length; i++) ui[i].a = 1f;
            }

            var shot = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            shot.SetPixels(ui);
            shot.Apply();

            string dir = Path.Combine(Application.dataPath, "..", "docs", "art-preview");
            Directory.CreateDirectory(dir);
            string path = Path.GetFullPath(Path.Combine(dir, fileName));
            Directory.CreateDirectory(Path.GetDirectoryName(path));   // "store/..." alt klasoru
            File.WriteAllBytes(path, shot.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(shot);

            Debug.Log("[AKIM] Kare yazildi: " + path);
            Assert.IsTrue(File.Exists(path), $"{fileName} yazilamadi.");
        }

        // ------------------------------------------------------------------
        // menu ekranlari
        // ------------------------------------------------------------------

        /// <summary>Menuyu acar, istenen paneli gosterir ve karesini alir.</summary>
        IEnumerator MenuPanelShot(string panelName, string fileName)
        {
            yield return LoadScene("01_MainMenu");
            yield return Wait(1.0f);

            var controller = FindByTypeName("MainMenuController");
            Assert.IsNotNull(controller, "MainMenuController yok.");

            var panelEnum = controller.GetType().GetNestedType("Panel") ?? FindType("Panel");
            Assert.IsNotNull(panelEnum, "Panel enum'u bulunamadi.");

            var show = controller.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(show, "MainMenuController.Show bulunamadi.");

            show.Invoke(controller, new[] { Enum.Parse(panelEnum, panelName), (object)true });
            yield return Wait(0.9f);

            // Menunun da kendi izgara zemini var; kare onsuz oldugundan daha
            // duz gorunuyordu.
            yield return Capture(fileName, includeWorld: true);

            if (errors.Count > 0)
                Assert.Fail($"{panelName} karesi sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        [UnityTest]
        public IEnumerator Ana_Menu_Karesi()
        {
            yield return MenuPanelShot("Home", "menu.png");
        }

        // ------------------------------------------------------------------
        // MAGAZA KARELERI (Play Store): 1080x1920, Turkce + Ingilizce.
        // tools/store/make_store_shots.py bunlari telefon cercevesine yerlestirir.
        // ------------------------------------------------------------------

        static void SetField(object target, string name, object value)
        {
            var t = target.GetType();
            var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    ?? t.GetField($"<{name}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
            f?.SetValue(target, value);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Magaza_Kareleri()
        {
            var loc = FindType("Loc");
            var lang = FindType("Language");
            var set = loc.GetMethod("Set", BindingFlags.Public | BindingFlags.Static);
            int oldW = Width, oldH = Height;
            Width = 1080; Height = 1920;
            try
            {
                foreach (var code in new[] { "Turkish", "English" })
                {
                    set.Invoke(null, new[] { Enum.Parse(lang, code) });
                    string sfx = code == "English" ? "_en" : "_tr";
                    yield return MenuPanelShot("Home", $"store/menu{sfx}.png");
                    yield return MenuPanelShot("Campaign", $"store/sefer{sfx}.png");
                    yield return MenuPanelShot("Characters", $"store/araclar{sfx}.png");
                    yield return StoreBattleShot($"store/savas{sfx}.png", false, false);
                    yield return StoreBattleShot($"store/silah{sfx}.png", false, true);
                    yield return StoreBattleShot($"store/boss{sfx}.png", true, false);
                }
            }
            finally
            {
                Width = oldW; Height = oldH;
                set.Invoke(null, new[] { Enum.Parse(lang, "Turkish") });
            }
        }

        /// <summary>Yalnizca boss kareleri (duzeltme sonrasi hizli yeniden cekim).</summary>
        [UnityTest]
        [Explicit]
        [Timeout(300000)]
        public IEnumerator Magaza_Boss_Kareleri()
        {
            var loc = FindType("Loc");
            var lang = FindType("Language");
            var set = loc.GetMethod("Set", BindingFlags.Public | BindingFlags.Static);
            int oldW = Width, oldH = Height;
            Width = 1080; Height = 1920;
            try
            {
                foreach (var code in new[] { "Turkish", "English" })
                {
                    set.Invoke(null, new[] { Enum.Parse(lang, code) });
                    yield return StoreBattleShot($"store/boss{(code == "English" ? "_en" : "_tr")}.png", true, false);
                }
            }
            finally
            {
                Width = oldW; Height = oldH;
                set.Invoke(null, new[] { Enum.Parse(lang, "Turkish") });
            }
        }

        IEnumerator StoreBattleShot(string file, bool boss, bool altWeapons)
        {
            yield return LoadScene("02_Game");
            yield return Wait(0.4f);

            var game = FindByTypeName("GameManager");
            var player = FindByTypeName("PlayerController");
            var enemies = FindByTypeName("EnemyManager");
            var waves = FindByTypeName("WaveDirector");
            var pool = FindByTypeName("UpgradePool");
            var xp = FindByTypeName("XpSystem");
            Call(waves, "Stop");
            // sure 7. dakikaya cekilince kalinti teklifi acilip zamani durduruyordu
            var relics = FindByTypeName("RelicSystem");
            if (relics != null) relics.enabled = false;

            var config = Read(game, "Config");
            var upgrades = Read(config, "upgrades") as IList;
            var health = Read(player, "Health");

            // gosterisli bir yapi: fener + yorunge + zincir + nabiz, birkac seviye
            // boss karesinde isin silahi yok: genis isinlar boss'u kapatiyordu
            string[] want = boss ? new[] { "kivilcim", "yorunge", "zincir" }
                : altWeapons ? new[] { "kivilcim", "yorunge", "dron", "tekillik", "kirik" }
                : new[] { "fener", "yorunge", "zincir", "nabiz" };
            foreach (var kind in new[] { "WeaponUnlock", "WeaponLevel", "WeaponLevel", "WeaponLevel" })
                foreach (var u in upgrades)
                {
                    if (u == null || Read(u, "kind").ToString() != kind) continue;
                    var w = Read(u, "weapon");
                    string id = w != null ? Read(w, "id") as string : null;
                    if (Array.IndexOf(want, id) >= 0) Call(pool, "Apply", u);
                }

            // HUD gercekci gorunsun: 7. dakika, yuzlerce oldurme, seviye ~14
            SetField(game, "ElapsedTime", boss ? 301f : 462f);
            SetField(game, "Kills", boss ? 1186 : 1642);
            Call(game, "AddGold", 248);
            Call(xp, "AddXp", boss ? 160 : 900);   // boss karesinde evrim olmasin

            // kalabalik: oyuncunun cevresine karisik dusman halkasi
            var table = Read(config, "spawnTable") as IList;
            var pick = new List<object>();
            foreach (var e in table)
            {
                var data = Read(e, "enemy");
                string id = data != null ? Read(data, "id") as string : null;
                if (id == "kuf" || id == "tirmik" || id == "ari" || id == "mitoz" || id == "nisanci" || id == "yelpaze" || id == "zirh")
                    pick.Add(data);
            }
            Vector2 c = player.transform.position;
            var rng = new System.Random(boss ? 7 : altWeapons ? 5 : 3);
            int count = boss ? 26 : 64;
            for (int i = 0; i < count && pick.Count > 0; i++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2);
                float r = 2.2f + (float)rng.NextDouble() * (boss ? 4.5f : 5.5f);
                Call(enemies, "Spawn", pick[rng.Next(pick.Count)], c + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 1.5f) * r);
            }

            if (boss)
            {
                var bosses = FindByTypeName("BossManager");
                var list = Read(config, "bosses") as IList;
                Call(bosses, "BeginIntro", list[0]);
                MonoBehaviour b = null;
                for (float t = 0; t < 8f && b == null; t += Time.unscaledDeltaTime)
                {
                    b = Read(bosses, "Current") as MonoBehaviour;
                    yield return null;
                }
                if (b != null) b.transform.position = (Vector3)(c + new Vector2(0.2f, 3.4f));
            }
            else
            {
                // bir sonraki oldurme "x50 KOMBO" odulunu tetiklesin (bildirim + halka)
                var combo = FindByTypeName("ComboCounter");
                if (combo != null) { SetField(combo, "count", 49); SetField(combo, "timer", 2.4f); }
            }

            for (float t = 0f; t < (boss ? 1.6f : 1.25f); t += Time.unscaledDeltaTime)
            {
                SetField(health, "invulnerableFor", 99f);   // can bari dolu ve normal kalsin
                yield return null;
            }

            yield return Capture(file, includeWorld: true);

            if (errors.Count > 0)
                Assert.Fail("Magaza karesi sirasinda hata: " + string.Join(" | ", errors));
        }

        /// <summary>Ingilizce dil: menu ve cekirdek odasi (ceviri tablosu gozle kontrol).</summary>
        [UnityTest]
        public IEnumerator Ingilizce_Menu_Karesi()
        {
            var loc = FindType("Loc");
            var lang = FindType("Language");
            var set = loc.GetMethod("Set", BindingFlags.Public | BindingFlags.Static);
            set.Invoke(null, new[] { Enum.Parse(lang, "English") });
            try
            {
                yield return MenuPanelShot("Home", "menu_en.png");
                yield return MenuPanelShot("Core", "cekirdek_en.png");
            }
            finally
            {
                set.Invoke(null, new[] { Enum.Parse(lang, "Turkish") });
            }
        }

        [UnityTest]
        public IEnumerator Cekirdek_Odasi_Karesi()
        {
            // Bu panel hala Mask + ScrollRect kullaniyor; Sefer haritasinda
            // ayni yapi yazilari yutmustu. Goruntusuz guvenmiyoruz.
            yield return MenuPanelShot("Core", "cekirdek.png");
        }

        [UnityTest]
        public IEnumerator Araclar_Karesi()
        {
            yield return MenuPanelShot("Characters", "araclar.png");
        }

        [UnityTest]
        public IEnumerator Sefer_Haritasi_Karesi()
        {
            yield return LoadScene("01_MainMenu");
            yield return Wait(1.0f);

            var controller = FindByTypeName("MainMenuController");
            Assert.IsNotNull(controller, "MainMenuController yok.");

            var panelEnum = controller.GetType().GetNestedType("Panel") ?? FindType("Panel");
            var show = controller.GetType().GetMethod("Show", BindingFlags.Public | BindingFlags.Instance);
            show.Invoke(controller, new[] { Enum.Parse(panelEnum, "Campaign"), (object)true });
            yield return Wait(0.9f);

            var select = FindByTypeName("LevelSelectPanel");
            Assert.IsNotNull(select, "LevelSelectPanel sahnede yok.");
            Assert.IsTrue(select.gameObject.activeInHierarchy, "Sefer paneli acilmadi.");

            var slots = Read(select, "slots") as Array;
            Assert.IsNotNull(slots, "Seviye kareleri okunamadi.");
            Assert.AreEqual(24, slots.Length, "24 seviye karesi bekleniyordu.");

            // Kare gercekten DOLU mu? Bos kare hata vermez ama oyuncu icin
            // harita yok demektir.
            var firstTile = slots.GetValue(0) as MonoBehaviour;
            Assert.IsNotNull(firstTile, "Ilk kare yok.");
            Assert.IsTrue(firstTile.gameObject.activeInHierarchy, "Ilk kare gizli.");
            Assert.AreEqual("1", Read(Read(firstTile, "numberLabel"), "text")?.ToString(),
                "Ilk karenin numarasi yazilmamis.");

            // Ipucu satiri siradaki seviyeyi tanitmali.
            string hint = Read(Read(select, "hintLabel"), "text")?.ToString();
            Assert.IsFalse(string.IsNullOrEmpty(hint), "Ipucu satiri bos.");
            StringAssert.Contains("SIRADAKİ", hint, "Ipucu satiri siradaki seviyeyi yazmiyor.");

            yield return Capture("sefer.png", includeWorld: true);

            if (errors.Count > 0)
                Assert.Fail("Sefer haritasi karesi sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        // ------------------------------------------------------------------
        // oyun ici ekranlar
        // ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Oyun_Ici_Kare()
        {
            yield return LoadScene("02_Game");

            // dusmanlar toplansin, oyun "kalabalik" gorunsun
            yield return Wait(18f);

            yield return Capture("ingame.png", includeWorld: true);

            if (errors.Count > 0)
                Assert.Fail("Oyun ici kare sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        /// <summary>
        /// Fener isini + yeni dusmanlar (Nisanci, Yelpaze, Ari) ayni karede:
        /// yeni gorselleri gozle kontrol etmek icin.
        /// </summary>
        [UnityTest]
        public IEnumerator Fener_Ve_Yeni_Dusmanlar_Karesi()
        {
            yield return LoadScene("02_Game");
            yield return Wait(0.5f);

            var game = FindByTypeName("GameManager");
            var player = FindByTypeName("PlayerController");
            var enemies = FindByTypeName("EnemyManager");
            var waves = FindByTypeName("WaveDirector");
            Call(waves, "Stop");

            var config = Read(game, "Config");
            var upgrades = Read(config, "upgrades") as IList;
            var pool = FindByTypeName("UpgradePool");
            foreach (var u in upgrades)
            {
                if (u == null) continue;
                var w = Read(u, "weapon");
                string id = w != null ? Read(w, "id") as string : null;
                if (id == "fener" && Read(u, "kind").ToString() == "WeaponUnlock") { Call(pool, "Apply", u); break; }
            }

            // olumsuz oyuncu
            var health = Read(player, "Health");

            var table = Read(config, "spawnTable") as IList;
            Vector2 center = player.transform.position;
            string[] ids = { "nisanci", "yelpaze", "ari", "ari", "ari", "nisanci", "kuf", "ari" };
            Vector2[] offs = { new Vector2(-2.6f, 3.4f), new Vector2(2.4f, 3.0f), new Vector2(0.6f, 2.2f),
                               new Vector2(1.1f, 2.6f), new Vector2(0.2f, 2.8f), new Vector2(3.2f, -1.5f),
                               new Vector2(-2.5f, -2f), new Vector2(-1.2f, 1.8f) };
            for (int i = 0; i < ids.Length; i++)
            {
                foreach (var e in table)
                {
                    var data = Read(e, "enemy");
                    if (data != null && (Read(data, "id") as string) == ids[i])
                    {
                        Call(enemies, "Spawn", data, center + offs[i]);
                        break;
                    }
                }
            }

            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                Write(health, "current", 9999f);
                yield return null;
            }

            yield return Capture("fener_dusmanlar.png", includeWorld: true);

            if (errors.Count > 0)
                Assert.Fail("Fener karesi sirasinda hata: " + string.Join(" | ", errors));
        }

        [UnityTest]
        public IEnumerator Kalinti_Secimi_Karesi()
        {
            yield return LoadScene("02_Game");
            yield return Wait(1.0f);

            var relicSystem = FindByTypeName("RelicSystem");
            Assert.IsNotNull(relicSystem, "RelicSystem yok.");

            var schedule = Read(relicSystem, "schedule") as IList;
            Assert.IsNotNull(schedule, "Teklif takvimi okunamadi.");
            schedule.Clear();
            schedule.Add(0f);
            Write(relicSystem, "nextOffer", 0);

            var panel = Read(relicSystem, "panel") as MonoBehaviour;
            Assert.IsNotNull(panel, "RelicPanel bagli degil.");

            float waited = 0f;
            while (waited < 2f && !panel.gameObject.activeInHierarchy)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsTrue(panel.gameObject.activeInHierarchy, "Kalinti paneli acilmadi.");
            yield return Wait(0.9f);

            yield return Capture("kalinti.png", includeWorld: true);

            Call(panel, "Skip");
            Time.timeScale = 1f;

            if (errors.Count > 0)
                Assert.Fail("Kalinti karesi sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        [UnityTest]
        public IEnumerator Zafer_Ekrani_Karesi()
        {
            yield return LoadScene("02_Game");
            yield return Wait(0.5f);

            var game = FindByTypeName("GameManager");
            var config = Read(game, "Config");
            var levels = Read(config, "levels") as IList;
            Assert.IsNotNull(levels);
            Assert.Greater(levels.Count, 0);

            var gameType = FindType("GameManager");
            var modeType = FindType("RunMode");
            WriteStatic(gameType, "RequestedMode", Enum.Parse(modeType, "Campaign"));
            WriteStatic(gameType, "RequestedLevel", levels[0]);

            yield return LoadScene("02_Game");
            yield return Wait(2.0f);

            game = FindByTypeName("GameManager");
            Call(game, "OnLevelCleared");

            // yildizlar sirayla geliyor; animasyon bitsin
            yield return Wait(2.8f);

            var result = FindByTypeName("ResultPanel");
            Assert.IsNotNull(result, "ResultPanel yok.");

            var group = Read(result, "group") as CanvasGroup;
            Assert.IsNotNull(group, "ResultPanel CanvasGroup yok.");
            Assert.Greater(group.alpha, 0.9f, "Zafer ekrani gorunur hale gelmedi.");

            yield return Capture("zafer.png", includeWorld: true);

            var metaType = FindType("MetaProgression");
            var meta = metaType?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)
                               ?.GetValue(null);
            Call(meta, "ResetProgress");

            if (errors.Count > 0)
                Assert.Fail("Zafer karesi sirasinda hata:\n  " + string.Join("\n  ", errors));
        }

        [UnityTest]
        public IEnumerator Olum_Ekrani_Karesi()
        {
            yield return LoadScene("02_Game");
            yield return Wait(1.0f);

            var game = FindByTypeName("GameManager");
            Assert.IsNotNull(game, "GameManager yok.");

            // Olum ekrani hic goruntulenmemisti: panel sahnede KAPALI oldugu
            // icin olaylara abone bile olamiyordu. Gercekten aciliyor mu?
            Call(game, "OnPlayerDied");
            yield return Wait(2.8f);

            var result = FindByTypeName("ResultPanel");
            Assert.IsNotNull(result, "ResultPanel yok.");

            var group = Read(result, "group") as CanvasGroup;
            Assert.IsNotNull(group, "ResultPanel CanvasGroup yok.");
            Assert.Greater(group.alpha, 0.9f, "Olum ekrani acilmadi — panel olaylari almiyor.");

            yield return Capture("olum.png", includeWorld: true);

            if (errors.Count > 0)
                Assert.Fail("Olum karesi sirasinda hata:\n  " + string.Join("\n  ", errors));
        }
    }
}
