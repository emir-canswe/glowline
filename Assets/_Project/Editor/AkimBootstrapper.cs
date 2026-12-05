using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Akim.EditorTools
{
    /// <summary>
    /// AKIM'in tek tiklik kurulum araci.
    ///
    /// Tools > AKIM > Her Seyi Kur  dedigin anda sirasiyla:
    ///   1. Proje ayarlari (dikey ekran, Android, Linear renk, Input System)
    ///   2. URP 2D boru hatti
    ///   3. TextMeshPro kaynaklari
    ///   4. PNG -> Sprite ice aktarma
    ///   5. ScriptableObject icerigi
    ///   6. Prefab'lar
    ///   7. 02_Game sahnesi
    /// </summary>
    public static class AkimBootstrapper
    {
        const string Menu = "Tools/AKIM/";
        const string UrpFolder = "Assets/_Project/Rendering";

        [MenuItem(Menu + "Her Seyi Kur", false, 0)]
        public static void SetupEverything()
        {
            try
            {
                EditorUtility.DisplayProgressBar("AKIM", "Proje ayarlari uygulaniyor...", 0.05f);
                bool needsRestart = ApplyProjectSettings();

                EditorUtility.DisplayProgressBar("AKIM", "URP 2D kuruluyor...", 0.18f);
                SetupRenderPipeline();

                EditorUtility.DisplayProgressBar("AKIM", "TextMeshPro kaynaklari...", 0.28f);
                EnsureTextMeshPro();

                // Yazi tipleri sahnelerden ONCE hazir olmali: butun yazilar
                // kurulurken bu varliklara baglaniyor.
                EditorUtility.DisplayProgressBar("AKIM", "Yazi tipleri...", 0.34f);
                if (!AkimFonts.AllPresent()) AkimFonts.CreateAll();

                EditorUtility.DisplayProgressBar("AKIM", "Sprite'lar ice aktariliyor...", 0.40f);
                var sprites = AkimSpriteImporter.ImportAll();

                // SIRA: prefab'lar once, veri sonra. Silah ve dusman verileri
                // mermi/mayin/dron prefab'larina referans tuttugu icin tersi calismaz.
                EditorUtility.DisplayProgressBar("AKIM", "Prefab'lar kuruluyor...", 0.55f);
                var config = AkimDataSeeder.LoadOrCreateConfig();
                AkimPrefabFactory.BuildAll(config, sprites);

                EditorUtility.DisplayProgressBar("AKIM", "Icerik uretiliyor...", 0.72f);
                AkimDataSeeder.Seed(sprites, config);

                EditorUtility.DisplayProgressBar("AKIM", "Oyun sahnesi kuruluyor...", 0.86f);
                AkimSceneBuilder.Build(config, sprites);

                EditorUtility.DisplayProgressBar("AKIM", "Menu sahnesi kuruluyor...", 0.94f);
                AkimMenuSceneBuilder.Build(config, sprites);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.ClearProgressBar();

                string message =
                    "AKIM kurulumu tamamlandi.\n\n" +
                    "Sahne: Assets/_Project/Scenes/02_Game.unity\n" +
                    "Play tusuna basip oynayabilirsin.\n\n" +
                    (needsRestart
                        ? "DIKKAT: Input System etkinlestirildi. Unity yeniden baslatilmali.\n"
                        : "");

                Debug.Log("[AKIM] " + message.Replace("\n\n", "\n"));
                EditorUtility.DisplayDialog("AKIM", message, "Tamam");

                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(AkimSceneBuilder.ScenePath);
                if (scene != null) EditorGUIUtility.PingObject(scene);
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogError("[AKIM] Kurulum basarisiz: " + e);
                throw;
            }
        }

        [MenuItem(Menu + "Sadece Sprite'lari Yenile", false, 20)]
        public static void ReimportSprites()
        {
            var sprites = AkimSpriteImporter.ImportAll(true);
            Debug.Log($"[AKIM] {sprites.Count} sprite yenilendi.");
        }

        [MenuItem(Menu + "Sadece Sahneyi Yeniden Kur", false, 21)]
        public static void RebuildScene()
        {
            var config = AssetDatabase.LoadAssetAtPath<Data.GameConfig>(
                AkimDataSeeder.DataRoot + "/GameConfig.asset");

            if (config == null)
            {
                EditorUtility.DisplayDialog("AKIM",
                    "GameConfig bulunamadi. Once 'Her Seyi Kur' calistirilmali.", "Tamam");
                return;
            }

            var sprites = AkimSpriteImporter.ImportAll();
            AkimSceneBuilder.Build(config, sprites);
        }

        // ------------------------------------------------------------------
        // 1. PROJE AYARLARI
        // ------------------------------------------------------------------

        /// <summary>Unity yeniden baslatilmasi gerekiyorsa true doner.</summary>
        public static bool ApplyProjectSettings()
        {
            PlayerSettings.companyName = AkimAndroidBuild.GameName;
            PlayerSettings.productName = AkimAndroidBuild.GameName;

            // dikey ekran kilidi
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // neon icin dogru isik matematigi
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // mobil hedefi
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AkimAndroidBuild.AppId);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                // Unity 6.3 itibariyle desteklenen en dusuk seviye 25
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.startInFullscreen = true;
                PlayerSettings.Android.renderOutsideSafeArea = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AKIM] Android ayarlari uygulanamadi (modul kurulu olmayabilir): " + e.Message);
            }

            QualitySettings.vSyncCount = 0;

            return EnableInputSystem();
        }

        /// <summary>
        /// "Active Input Handling" ayarinin public bir API'si yok; ProjectSettings.asset
        /// uzerinden serilestirilmis alan dogrudan yazilir. 2 = Both (ikisi de calisir).
        /// </summary>
        static bool EnableInputSystem()
        {
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets == null || assets.Length == 0) return false;

                var so = new SerializedObject(assets[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop == null) return false;
                if (prop.intValue == 2) return false;

                prop.intValue = 2;
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();

                Debug.Log("[AKIM] Active Input Handling -> Both olarak ayarlandi. Unity yeniden baslatilmali.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AKIM] Input System ayari degistirilemedi: " + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------
        // 2. URP 2D
        // ------------------------------------------------------------------

        public static void SetupRenderPipeline()
        {
            var existing = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (existing != null)
            {
                ApplyUrpTuning(existing);
                return;
            }

            // projede zaten bir URP asset'i var mi?
            var guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            UniversalRenderPipelineAsset asset = null;

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            }
            else
            {
                asset = TryCreateUrpAsset();
            }

            if (asset == null)
            {
                Debug.LogWarning(
                    "[AKIM] URP asset'i otomatik olusturulamadi.\n" +
                    "Elle: Assets > Create > Rendering > URP Asset (with 2D Renderer) olustur, " +
                    "sonra Project Settings > Graphics > Default Render Pipeline alanina surukle " +
                    "ve 'Tools > AKIM > Her Seyi Kur' komutunu tekrar calistir.");
                return;
            }

            ApplyUrpTuning(asset);
            GraphicsSettings.defaultRenderPipeline = asset;

            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[AKIM] URP 2D boru hatti etkinlestirildi.");
        }

        static UniversalRenderPipelineAsset TryCreateUrpAsset()
        {
            try
            {
                AkimDataSeeder.EnsureFolder(UrpFolder);

                var rendererData = ScriptableObject.CreateInstance<Renderer2DData>();
                rendererData.name = "Akim_Renderer2D";
                ReloadNullResources(rendererData);
                AssetDatabase.CreateAsset(rendererData, UrpFolder + "/Akim_Renderer2D.asset");

                var pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                pipeline.name = "Akim_URP";
                AssetDatabase.CreateAsset(pipeline, UrpFolder + "/Akim_URP.asset");
                AssetDatabase.SaveAssets();

                return pipeline;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AKIM] URP asset olusturma hatasi: " + e.Message);
                return null;
            }
        }

        /// <summary>
        /// Kodla olusturulan URP asset'lerinde shader referanslari bos kalabilir.
        /// Core RP paketinin ResourceReloader'i bunlari doldurur; API surumler arasi
        /// degisebildigi icin yansima ile cagriliyor.
        /// </summary>
        static void ReloadNullResources(ScriptableObject target)
        {
            try
            {
                var type = Type.GetType("UnityEditor.Rendering.ResourceReloader, Unity.RenderPipelines.Core.Editor")
                           ?? Type.GetType("UnityEngine.Rendering.ResourceReloader, Unity.RenderPipelines.Core.Runtime");
                if (type == null) return;

                var method = type.GetMethod("ReloadAllNullIn",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                    null, new[] { typeof(UnityEngine.Object), typeof(string) }, null);

                if (method == null) return;

                string packagePath = "Packages/com.unity.render-pipelines.universal";
                method.Invoke(null, new object[] { target, packagePath });
            }
            catch
            {
                // sessizce gec: asset yine de olusur, en fazla elle duzeltilir
            }
        }

        static void ApplyUrpTuning(UniversalRenderPipelineAsset asset)
        {
            if (asset == null) return;

            asset.msaaSampleCount = 1;              // mobilde pahali, bloom zaten yumusatiyor
            asset.renderScale = 1f;
            asset.supportsHDR = true;               // bloom'un duzgun calismasi icin sart
            asset.shadowDistance = 0f;
            EditorUtility.SetDirty(asset);
        }

        // ------------------------------------------------------------------
        // 3. TEXTMESHPRO
        // ------------------------------------------------------------------

        /// <summary>
        /// TextMeshPro kaynaklarini ice aktarir.
        ///
        /// DIKKAT: AssetDatabase.ImportPackage ASENKRONDUR. Batch modda cagrildiginda
        /// Unity kapanmadan once bitmiyor ve kaynaklar hic gelmiyor — sonuc olarak
        /// oyundaki BUTUN yazilar gorunmez oluyor (hata vermeden).
        /// Bu yuzden once senkron yollar deneniyor.
        /// </summary>
        public static void EnsureTextMeshPro()
        {
            if (HasTextMeshProResources())
            {
                Debug.Log("[AKIM] TextMeshPro kaynaklari zaten yerinde.");
                return;
            }

            Debug.Log("[AKIM] TextMeshPro kaynaklari ice aktariliyor...");

            // 1) TMP'nin kendi ice aktaricisi (senkron)
            if (TryImportViaTmpImporter() && HasTextMeshProResources())
            {
                Debug.Log("[AKIM] TextMeshPro kaynaklari TMP ice aktaricisiyla geldi.");
                return;
            }

            // 2) .unitypackage'i SENKRON ice aktar
            string package = FindTmpPackage();
            if (package != null && TryImportPackageImmediately(package))
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (HasTextMeshProResources())
                {
                    Debug.Log("[AKIM] TextMeshPro kaynaklari paketten geldi.");
                    return;
                }
            }

            // 3) son care: asenkron (editorde calisir, batch modda yetismeyebilir)
            if (package != null)
            {
                AssetDatabase.ImportPackage(package, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (HasTextMeshProResources()) return;
            }

            Debug.LogError(
                "[AKIM] TextMeshPro kaynaklari ICE AKTARILAMADI.\n" +
                "Bu sekilde oyundaki butun yazilar GORUNMEZ olur.\n" +
                "Unity'yi acip 'Window > TextMeshPro > Import TMP Essential Resources' calistir, " +
                "sonra 'Tools > AKIM > Her Seyi Kur' komutunu tekrarla.");
        }

        /// <summary>Font asset'i gercekten projede mi?</summary>
        public static bool HasTextMeshProResources()
        {
            if (TMPro.TMP_Settings.instance == null) return false;
            if (TMPro.TMP_Settings.defaultFontAsset != null) return true;

            // ayar henuz yuklenmemis olabilir: diske bak
            var guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            return guids != null && guids.Length > 0;
        }

        static string FindTmpPackage()
        {
            string[] candidates =
            {
                "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage",
                "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage"
            };

            foreach (var path in candidates)
                if (File.Exists(path)) return path;

            return null;
        }

        /// <summary>TMP'nin kendi ice aktaricisi; surumler arasi degistigi icin yansima ile.</summary>
        static bool TryImportViaTmpImporter()
        {
            try
            {
                var type = Type.GetType("TMPro.TMP_PackageResourceImporter, Unity.TextMeshPro.Editor")
                           ?? Type.GetType("TMPro.TMP_PackageResourceImporter, Unity.ugui.Editor");
                if (type == null) return false;

                var method = type.GetMethod("ImportResources",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Static);
                if (method == null) return false;

                var parameters = method.GetParameters();
                object[] args = parameters.Length == 3
                    ? new object[] { true, false, false }
                    : new object[] { true, false };

                method.Invoke(null, args);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AKIM] TMP ice aktaricisi calismadi: " + e.Message);
                return false;
            }
        }

        /// <summary>AssetDatabase.ImportPackageImmediately internal; yansima ile cagriliyor.</summary>
        static bool TryImportPackageImmediately(string packagePath)
        {
            try
            {
                var method = typeof(AssetDatabase).GetMethod("ImportPackageImmediately",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Static);
                if (method == null) return false;

                method.Invoke(null, new object[] { packagePath });
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AKIM] Senkron paket ice aktarma calismadi: " + e.Message);
                return false;
            }
        }
    }
}
