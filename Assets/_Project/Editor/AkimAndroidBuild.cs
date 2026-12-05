using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Akim.EditorTools
{
    /// <summary>
    /// ANDROID — telefonda test icin APK uretir ve oncesinde butun oyuncu
    /// ayarlarini oyunun ihtiyacina gore sabitler.
    ///
    /// Ayarlar neden burada ve kodla?
    /// Elle girilen Player Settings bir makineye ozeldir: baska bir bilgisayarda
    /// veya projeyi yeniden kurdugunda sessizce kaybolur ve "telefonda neden
    /// yatay acildi" gibi sorunlar dogar. Burada tek dugmeye baglanmis olmasi,
    /// ayarin projenin PARCASI olmasini saglar.
    /// </summary>
    public static class AkimAndroidBuild
    {
        const string Menu = "Tools/AKIM/";
        const string OutputFolder = "Build";
        const string ApkName = "Glowline.apk";

        /// <summary>Oyunun MAGAZA kimligi. Yayindan sonra DEGISTIRILEMEZ.</summary>
        public const string AppId = "com.glowline.game";
        public const string GameName = "Glowline";

        /// <summary>Magazada gorunen surum. Her yayinda artir (1.0.0 -> 1.0.1 ...).</summary>
        public const string VersionName = "1.0.0";
        /// <summary>
        /// Play'in gordugu tam sayi surum. HER yuklemede bir oncekinden BUYUK olmali.
        /// Ortam degiskeni GLOWLINE_VERSION_CODE verilirse o kullanilir.
        /// </summary>
        public const int VersionCode = 1;

        static int ResolveVersionCode()
        {
            var env = Environment.GetEnvironmentVariable("GLOWLINE_VERSION_CODE");
            return int.TryParse(env, out int v) && v > 0 ? v : VersionCode;
        }
        const string IconPath = "Assets/_Project/Art/Icon/app_icon.png";

        /// <summary>
        /// Uygulama ikonu (kullanicinin hazirladigi logo). Eski, yuvarlak ve
        /// uyarlanabilir (Android 8+) ikonlarin hepsine ayni gorsel basilir;
        /// uyarlanabilir ikonda sistem kenarlari kirpar, gemi ortada kalir.
        /// </summary>
        // ------------------------------------------------------------------
        // PLAY STORE: imzali Android App Bundle (.aab)
        // ------------------------------------------------------------------

        /// <summary>
        /// Varsayilan yukleme anahtari yeri: PROJENIN DISINDA (git'e asla girmez).
        /// tools/create_keystore.ps1 burada olusturur.
        /// </summary>
        public static string DefaultKeystorePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".glowline", "glowline-upload.keystore");

        /// <summary>
        /// Magazaya yuklenecek paketi uretir. Sifreler YALNIZCA ortam degiskeninden
        /// okunur ve derleme biter bitmez bellekten silinir; hicbir dosyaya yazilmaz.
        ///   GLOWLINE_KEYSTORE       anahtar dosyasi (bos = varsayilan yer)
        ///   GLOWLINE_KEYSTORE_PASS  anahtar deposu sifresi
        ///   GLOWLINE_KEY_ALIAS      anahtar adi (bos = glowline)
        ///   GLOWLINE_KEY_PASS       anahtar sifresi (bos = depo sifresi)
        /// Kolay yol: powershell -File tools\build_release.ps1
        /// </summary>
        [MenuItem(Menu + "Play Store Paketi (AAB)", false, 42)]
        public static void BuildAab()
        {
            ApplySettings();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("Android platformuna gecilemedi.");
                return;
            }

            string keystore = Environment.GetEnvironmentVariable("GLOWLINE_KEYSTORE");
            if (string.IsNullOrEmpty(keystore)) keystore = DefaultKeystorePath;
            string storePass = Environment.GetEnvironmentVariable("GLOWLINE_KEYSTORE_PASS");
            string alias = Environment.GetEnvironmentVariable("GLOWLINE_KEY_ALIAS");
            if (string.IsNullOrEmpty(alias)) alias = "glowline";
            string keyPass = Environment.GetEnvironmentVariable("GLOWLINE_KEY_PASS");
            if (string.IsNullOrEmpty(keyPass)) keyPass = storePass;

            if (!File.Exists(keystore))
            {
                Fail($"Yukleme anahtari yok: {keystore}. Once: powershell -File tools\\create_keystore.ps1");
                return;
            }
            if (string.IsNullOrEmpty(storePass))
            {
                Fail("GLOWLINE_KEYSTORE_PASS verilmedi. Kolay yol: powershell -File tools\\build_release.ps1");
                return;
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(OutputFolder);
            string output = Path.Combine(OutputFolder, $"Glowline-{VersionName}-{PlayerSettings.Android.bundleVersionCode}.aab");

            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = storePass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                EditorUserBuildSettings.buildAppBundle = true;

                Debug.Log($"[AKIM] Play Store paketi uretiliyor -> {output}");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                });

                if (report.summary.result == BuildResult.Succeeded)
                    Debug.Log($"[AKIM] AAB HAZIR: {output}  ({report.summary.totalSize / (1024.0 * 1024.0):0.0} MB) " +
                              $"surum {VersionName} ({PlayerSettings.Android.bundleVersionCode})");
                else
                    Fail($"AAB uretilemedi: {report.summary.result} ({report.summary.totalErrors} hata)");
            }
            finally
            {
                // sifreler bellekte/ayarlarda kalmasin
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                // anahtar yolu (kullanici klasoru) proje ayarlarina, oradan git'e sizmasin
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
            }
        }

        /// <summary>Toplu modda hata kodu ile cik: betikler basarisizligi gorsun.</summary>
        static void Fail(string message)
        {
            Debug.LogError("[AKIM] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        static void ApplyIcon()
        {
            if (AssetImporter.GetAtPath(IconPath) is TextureImporter imp &&
                (imp.textureType != TextureImporterType.Default || imp.maxTextureSize != 1024 ||
                 imp.textureCompression != TextureImporterCompression.Uncompressed))
            {
                imp.textureType = TextureImporterType.Default;
                imp.maxTextureSize = 1024;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogWarning($"[AKIM] Uygulama ikonu yok: {IconPath}"); return; }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            var kinds = new[]
            {
                UnityEditor.Android.AndroidPlatformIconKind.Legacy,
                UnityEditor.Android.AndroidPlatformIconKind.Round,
                UnityEditor.Android.AndroidPlatformIconKind.Adaptive
            };
            foreach (var kind in kinds)
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var pi in icons)
                {
                    if (kind == UnityEditor.Android.AndroidPlatformIconKind.Adaptive)
                        pi.SetTextures(icon, icon);    // arka plan, on plan
                    else
                        pi.SetTexture(icon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            Debug.Log("[AKIM] Uygulama ikonu uygulandi.");
        }

        [MenuItem(Menu + "Android Ayarlarini Uygula", false, 40)]
        public static void ApplySettings()
        {
            // --- kimlik ---
            PlayerSettings.companyName = GameName;
            PlayerSettings.productName = GameName;
            // Kurulum araci bu kimligi zaten yaziyor; ikisi ayrilirsa telefona
            // IKI AYRI uygulama kurulur ve "guncelleme neden gelmedi" sorusu dogar.
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android, AppId);

            ApplyIcon();

            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = ResolveVersionCode();

            // --- yonelim: oyun DIKEY, baska hicbir yone donmesin ---
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.useAnimatedAutorotation = false;

            // --- surum araligi ---
            // 24 = Android 7.0. Daha asagisi Vulkan ve ASTC tarafinda sorun cikariyor,
            // daha yukarisi gereksiz yere cihaz disliyor.
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // --- derleme hedefi ---
            // ARM64 sart (Play Store zorunlulugu); IL2CPP hem hizli hem gerekli.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApiCompatibilityLevel(
                NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetIl2CppCompilerConfiguration(
                NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);

            // --- grafik ---
            // Linear renk uzayi bloom'un dogru gorunmesi icin sart; bu da
            // OpenGLES2'yi tamamen devre disi birakir. Vulkan once denenir.
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.MTRendering = true;
            PlayerSettings.gpuSkinning = false;        // 2D oyunda gereksiz
            PlayerSettings.Android.androidTVCompatibility = false;

            // 60 FPS hedefi: dikey senkron kapali, hiz kodda sinirlaniyor.
            QualitySettings.vSyncCount = 0;

            // --- ekran ---
            PlayerSettings.Android.renderOutsideSafeArea = true;  // centik altina cizilir,
                                                                  // UI'yi SafeAreaFitter korur
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.resizableWindow = false;

            // --- paket boyutu ---
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(
                NamedBuildTarget.Android, ManagedStrippingLevel.Low);

            // Telefonda test icin APK; magaza icin AAB'ye cevrilir.
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Development;
            EditorUserBuildSettings.development = false;

            AssetDatabase.SaveAssets();
            Debug.Log("[AKIM] Android ayarlari uygulandi (dikey, IL2CPP/ARM64, Vulkan+GLES3, Linear).");
        }

        [MenuItem(Menu + "Android APK Uret", false, 41)]
        public static void BuildApk()
        {
            ApplySettings();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[AKIM] Android platformuna geciliyor...");
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(
                        BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError("[AKIM] Android platformuna gecilemedi. Android Build Support kurulu mu?");
                    return;
                }
            }

            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[AKIM] Build Settings'te etkin sahne yok. Once 'Her Seyi Kur' calistirin.");
                return;
            }

            // Menu sahnesi ILK sirada olmali, yoksa oyun dogrudan kosuya duser.
            if (!scenes[0].EndsWith("01_MainMenu.unity"))
            {
                Debug.LogWarning($"[AKIM] Ilk sahne menu degil: {scenes[0]}");
            }

            // test APK'si: hata ayiklama anahtariyla imzalanir, paket degil APK
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;

            Directory.CreateDirectory(OutputFolder);
            string output = Path.Combine(OutputFolder, ApkName);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[AKIM] APK uretiliyor -> {output}  ({scenes.Length} sahne)");

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double mb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[AKIM] APK HAZIR: {output}  ({mb:0.0} MB, {summary.totalTime.TotalMinutes:0.0} dk)");
            }
            else
            {
                Debug.LogError($"[AKIM] APK uretilemedi: {summary.result} " +
                               $"({summary.totalErrors} hata)");
            }
        }
    }
}
