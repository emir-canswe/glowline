using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Enemies;
using Akim.Feel;
using Akim.InputSys;
using Akim.Pickups;
using Akim.Player;
using Akim.Pooling;
using Akim.Progression;
using Akim.Spawning;
using Akim.UI;
using Akim.Weapons;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Akim.EditorTools
{
    /// <summary>02_Game sahnesini bastan kurar. Var olan sahnenin uzerine yazar.</summary>
    public static class AkimSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/02_Game.unity";
        static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        public static void Build(GameConfig config, Dictionary<string, Sprite> sprites)
        {
            AkimDataSeeder.EnsureFolder("Assets/_Project/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera(config);
            BuildBackground();
            BuildLighting();
            BuildPostProcessing();
            var systems = BuildSystems(config);
            BuildUI(config, systems, sprites);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddSceneToBuildSettings(ScenePath);
            Debug.Log($"[AKIM] Sahne olusturuldu: {ScenePath}");
        }

        // ------------------------------------------------------------------

        static void BuildCamera(GameConfig config)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = config.cameraSize;

            // Gercek boyutu CameraFit belirler: her cihaz yatayda ayni dunyayi gorur.
            var fit = cam.gameObject.AddComponent<CameraFit>();
            fit.targetWidth = config.cameraWidth;
            fit.minHalfHeight = config.cameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = AkimPalette.Background;
            cam.nearClipPlane = -50f;
            cam.farClipPlane = 100f;

            var urpData = go.GetComponent<UniversalAdditionalCameraData>();
            if (urpData == null) urpData = go.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;

            go.AddComponent<AudioListener>();

            var follow = go.AddComponent<CameraFollow>();
            // Siki takip + kisa ileri-bakis: arac keskin hareket ediyor, kamera
            // arkasindan salinirsa oyuncu kendini kaybediyor.
            follow.smoothing = 0.00002f;
            follow.lookAhead = 0.12f;

            go.AddComponent<CameraShake>();
        }

        static void BuildBackground()
        {
            // Oyunda da hafif suzulme: arac dursa bile uzay "yasiyor".
            BuildSpaceBackdrop(1f, new Vector2(0.22f, 0.65f));   // 0.16 gozle fark edilmiyordu
            BuildAmbientMotes();
        }

        public const string BackgroundFolder = "Assets/_Project/Art/Generated/Backgrounds";

        /// <summary>
        /// UZAY ZEMINI. Izgara cizgileri kaldirildi (kullanici: "cizgiler kotu").
        /// Iki katman: opak nebula zemini dunyaya sabit kayar, saydam uzak
        /// yildizlar paralaksla YAVAS kayar -> derinlik ve hareket hissi.
        /// Dokular: tools/art/gen_space_bg.py
        /// </summary>
        public static GridBackground BuildSpaceBackdrop(float parallaxScale, Vector2 drift)
        {
            var main = CreateBackdropLayer("GridBackground", LoadTileTexture("bg_space_tile"), -100, 10f, false);
            main.tileWorldSize = 22f;
            main.parallax = 1f * parallaxScale;
            main.drift = drift;

            var far = CreateBackdropLayer("StarsFar", LoadTileTexture("bg_stars_far"), -99, 9.9f, true);
            far.tileWorldSize = 15f;
            far.parallax = 0.45f * parallaxScale;
            far.drift = new Vector2(-drift.x * 1.3f, drift.y * 0.5f);   // farkli yon + hiz: derinlik

            return main;
        }

        static GridBackground CreateBackdropLayer(string name, Texture2D tex, int order, float depth, bool transparent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;

            var collider = quad.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = order;

            quad.transform.position = new Vector3(0f, 0f, depth);
            var layer = quad.AddComponent<GridBackground>();
            layer.tileTexture = tex;
            layer.transparent = transparent;
            layer.depth = depth;
            return layer;
        }

        static Texture2D LoadTileTexture(string name)
        {
            string path = $"{BackgroundFolder}/{name}.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                bool dirty = importer.textureType != TextureImporterType.Default
                          || importer.wrapMode != TextureWrapMode.Repeat
                          || !importer.mipmapEnabled
                          || importer.maxTextureSize != 1024;
                if (dirty)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.mipmapEnabled = true;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.alphaIsTransparency = name.Contains("stars");
                    importer.maxTextureSize = 1024;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) Debug.LogError($"[AKIM] Zemin dokusu yok: {path} (python tools/art/gen_space_bg.py)");
            return tex;
        }

        /// <summary>
        /// Havada asili isik zerreleri. Dunya uzayinda yasarlar, bu yuzden arac
        /// hareket edince geride kalirlar: hem hiz hissi verir hem de bos
        /// ekrani "yasayan" bir yere cevirir.
        /// </summary>
        static void BuildAmbientMotes()
        {
            var cam = Camera.main;
            if (cam == null) return;

            var go = new GameObject("AmbientMotes");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 12f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.49f, 1f, 0.70f, 0.55f), new Color(0.18f, 0.90f, 1f, 0.55f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;

            var emission = ps.emission;
            emission.rateOverTime = 16f;

            // Gorus alanindan buyuk bir kutu: kenardan girenler de dogal gorunur.
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 30f, 0.1f);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f),
                    new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f)
                });
            colorOverLife.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = -90;
            renderer.material = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/Materials/Particle.mat");
        }

        static void BuildLighting()
        {
            var go = new GameObject("GlobalLight2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            // hafif soguk ton: nötr beyaz yerine arenanin lacivert atmosferini destekler
            light.color = new Color(0.86f, 0.92f, 1f);
            light.intensity = 1.25f;

            // "karanlik isigi yer" mekanigini suren bilesen
            var director = go.AddComponent<LightDirector>();
            director.globalLight = light;
            director.maxIntensity = 1.25f;
            director.minIntensity = 0.45f;
            director.pressureRadius = 5.5f;
            director.pressureForFullDark = 22;
        }

        static void BuildPostProcessing()
        {
            const string profilePath = "Assets/_Project/Data/AkimPostProcess.asset";

            // Profili her seferinde bastan kur. Sebep: VolumeComponent'ler profilin
            // ALT ASSET'i olarak kaydedilmek zorunda; eskisinin uzerine eklemek
            // yetim alt asset birakir.
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath) != null)
                AssetDatabase.DeleteAsset(profilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);

            // Neon hissin kaynagi burasi. Esik DUSUK tutuluyor ki sprite'larin
            // acik tonlari da parlasin; yogunluk yuksek cunku 2D sahnede bloom
            // disinda "isiyor" izlenimi verecek baska bir sey yok.
            var bloom = AddEffect<Bloom>(profile);
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 3.2f;   // yeni flas ve izlerle 4.2 ekrani beyaza bogabiliyordu
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.42f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.82f;
            bloom.tint.overrideState = true;
            bloom.tint.value = new Color(0.88f, 0.96f, 1f);
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = false;   // mobilde pahali
            // dorte bir cozunurlukte hesapla: gorunum neredeyse ayni, maliyet ~4 kat dusuk
            bloom.downscale.overrideState = true;
            bloom.downscale.value = BloomDownscaleMode.Quarter;
            bloom.maxIterations.overrideState = true;
            bloom.maxIterations.value = 5;

            var vignette = AddEffect<Vignette>(profile);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.32f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.45f;
            vignette.color.overrideState = true;
            vignette.color.value = new Color(0.02f, 0.01f, 0.06f);

            var ca = AddEffect<ChromaticAberration>(profile);
            ca.intensity.overrideState = true;
            ca.intensity.value = 0.12f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("PostProcessVolume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.sharedProfile = profile;
        }

        /// <summary>
        /// Efekti profile ekler VE profilin alt asset'i olarak kaydeder.
        /// AddObjectToAsset cagrilmazsa efekt diske yazilmaz; profil yeniden
        /// yuklendiginde Bloom/Vignette kaybolur.
        /// </summary>
        static T AddEffect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>(true);
            component.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        static GameObject BuildSystems(GameConfig config)
        {
            var root = new GameObject("[Systems]");

            // DIKKAT: MetaProgression KENDI nesnesinde durmali.
            // DontDestroyOnLoad'i ve tekil korumasini kullaniyor; [Systems] uzerinde
            // olsaydi ikinci sahnede Destroy(gameObject) butun sistemleri silerdi.
            var metaRoot = new GameObject("[Meta]");
            var meta = metaRoot.AddComponent<Akim.Meta.MetaProgression>();
            meta.upgrades = config.metaUpgrades;

            var game = root.AddComponent<GameManager>();
            game.config = config;
            game.character = config.characters.Count > 0 ? config.characters[0] : null;

            root.AddComponent<PoolRegistry>();
            root.AddComponent<InputReader>();
            root.AddComponent<HitStop>();
            root.AddComponent<Haptics>();

            var enemies = root.AddComponent<EnemyManager>();
            enemies.separationStrength = 6f;
            enemies.gridCellSize = 1.6f;

            root.AddComponent<ProjectileManager>();
            root.AddComponent<PickupManager>();
            root.AddComponent<WaveDirector>();
            root.AddComponent<BossManager>();
            root.AddComponent<XpSystem>();
            root.AddComponent<UpgradePool>();
            root.AddComponent<DamageTextSpawner>();
            root.AddComponent<PerformanceGovernor>();   // telefonda cizim cozunurlugunu kare hizina gore ayarlar

            var audio = root.AddComponent<Akim.Audio.AudioManager>();
            audio.bank = config.audioBank;
            audio.voiceCount = 20;
            audio.music = config.musicGame;
            audio.bossMusic = config.musicBoss;
            audio.musicVolume = 0.38f;
            root.AddComponent<LevelUpManager>();
            root.AddComponent<RelicSystem>();

            var spawnPoint = new GameObject("PlayerSpawn");
            spawnPoint.transform.SetParent(root.transform, false);
            game.playerSpawnPoint = spawnPoint.transform;

            return root;
        }

        // ------------------------------------------------------------------
        // ARAYUZ
        // ------------------------------------------------------------------

        static void BuildUI(GameConfig config, GameObject systems, Dictionary<string, Sprite> sprites)
        {
            // EventSystem
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif

            // Canvas
            var canvasGo = new GameObject("UICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Joystick en altta: panellerin altinda kalsin
            var joystick = BuildJoystick(canvasGo.transform);

            // HUD guvenli alanda
            var safe = AkimPalette.CreateRect("SafeArea", canvasGo.transform);
            AkimPalette.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var hud = BuildHud(safe);
            var bossBanner = BuildBossBanner(safe);
            var toast = BuildToast(safe);
            BuildUpgradeFeed(safe);
            BuildCombo(safe);
            BuildLowHealthVignette(canvasGo.transform);

            var levelUpPanel = BuildLevelUpPanel(canvasGo.transform);
            var relicPanel = BuildRelicPanel(canvasGo.transform);
            var resultPanel = BuildResultPanel(canvasGo.transform, sprites);
            var pause = BuildPause(safe, canvasGo.transform);
            canvasGo.AddComponent<BackButtonHandler>().pause = pause;   // Android geri tusu
            BuildFirstRunHint(safe);

            // baglantilari kur
            var levelUpManager = systems.GetComponent<LevelUpManager>();
            levelUpManager.panel = levelUpPanel;

            var relicSystem = systems.GetComponent<RelicSystem>();
            relicSystem.panel = relicPanel;

            // joystick InputReader'i Services uzerinden bulur, ek baglanti gerekmez
            if (joystick == null) Debug.LogWarning("[AKIM] Joystick kurulamadi.");
            if (hud == null) Debug.LogWarning("[AKIM] HUD kurulamadi.");
            if (bossBanner == null) Debug.LogWarning("[AKIM] Boss afisi kurulamadi.");
            if (toast == null) Debug.LogWarning("[AKIM] Bildirim seridi kurulamadi.");
            if (resultPanel == null) Debug.LogWarning("[AKIM] Sonuc paneli kurulamadi.");
        }

        /// <summary>
        /// Otomatik yukseltme akisi: sol kenarda, sayaclarin altinda kayan satirlar.
        /// Oyun artik seviye atlamada durmuyor; oyuncu ne aldigini buradan goruyor.
        /// </summary>
        static UpgradeFeed BuildUpgradeFeed(Transform parent)
        {
            var root = AkimPalette.CreateRect("UpgradeFeed", parent);
            AkimPalette.Place(root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -250f), new Vector2(520f, 340f));
            root.pivot = new Vector2(0f, 1f);

            var feed = root.gameObject.AddComponent<UpgradeFeed>();
            feed.rows = new UpgradeFeed.Row[4];

            for (int i = 0; i < feed.rows.Length; i++)
            {
                var row = AkimPalette.CreateRect("Row" + i, root);
                row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
                row.pivot = new Vector2(0f, 1f);
                row.sizeDelta = new Vector2(470f, 72f);
                row.anchoredPosition = new Vector2(0f, -i * 84f);

                var group = row.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;

                var bg = row.gameObject.AddComponent<Image>();
                bg.sprite = AkimPalette.Kit("ui_fill");
                bg.type = Image.Type.Sliced;
                bg.color = new Color(0.03f, 0.06f, 0.12f, 0.82f);
                bg.raycastTarget = false;

                var accent = AkimPalette.CreateImage("Accent", row, AkimPalette.Gold, false);
                AkimPalette.SetAnchors(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(0f, 8f), new Vector2(6f, -8f));
                accent.raycastTarget = false;

                var icon = AkimPalette.CreateImage("Icon", row, Color.white, false);
                icon.preserveAspect = true;
                AkimPalette.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(18f, 0f), new Vector2(58f, 58f));
                icon.raycastTarget = false;

                var label = AkimPalette.CreateText("Label", row, "+ YÜKSELTME", 28f, Color.white,
                    TextAlignmentOptions.MidlineLeft, AkimPalette.FontRole.Ui);
                AkimPalette.SetAnchors(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                    new Vector2(88f, 0f), new Vector2(-12f, 0f));
                label.characterSpacing = 0f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;

                feed.rows[i] = new UpgradeFeed.Row
                {
                    rect = row, group = group, icon = icon, accent = accent, label = label
                };
            }

            return feed;
        }

        /// <summary>
        /// Duraklatma: sag ustte kucuk buton + tam ekran panel (DEVAM / YENIDEN / MENU).
        /// Telefon arka plana gidince PauseController oyunu kendiliginden durdurur.
        /// </summary>
        static PauseController BuildPause(Transform safe, Transform canvas)
        {
            // --- buton ---
            var btnRect = AkimPalette.CreateRect("PauseButton", safe);
            AkimPalette.Place(btnRect, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-36f, -188f), new Vector2(96f, 96f));
            var btnBg = btnRect.gameObject.AddComponent<Image>();
            btnBg.sprite = AkimPalette.Kit("ui_fill");
            btnBg.type = Image.Type.Sliced;
            btnBg.color = new Color(0.05f, 0.09f, 0.16f, 0.85f);
            AkimPalette.AddFrame(btnRect, new Color(1f, 1f, 1f, 0.3f));
            for (int i = 0; i < 2; i++)
            {
                var bar = AkimPalette.CreateImage("Bar" + i, btnRect, Color.white, false);
                AkimPalette.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(i == 0 ? -13f : 13f, 0f), new Vector2(14f, 44f));
                bar.raycastTarget = false;
            }
            var pauseButton = btnRect.gameObject.AddComponent<Button>();
            pauseButton.targetGraphic = btnBg;

            // --- panel ---
            var root = AkimPalette.CreateRect("PausePanel", canvas);
            AkimPalette.Stretch(root);
            var group = root.gameObject.AddComponent<CanvasGroup>();

            var dim = AkimPalette.CreateImage("Dim", root, new Color(0.01f, 0.02f, 0.05f, 0.86f), false);
            AkimPalette.Stretch(dim.rectTransform);

            var title = AkimPalette.CreateText("Title", root, "DURAKLATILDI", 76f, AkimPalette.Xp,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Display);
            AkimPalette.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 330f), new Vector2(900f, 110f));

            var hint = AkimPalette.CreateText("Hint", root, "Işık seni bekliyor.", 30f, AkimPalette.TextDim,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Body);
            AkimPalette.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(900f, 50f));

            var resume = PanelButton(root, "Resume", "DEVAM", AkimPalette.PlayerLight, new Color(0.02f, 0.08f, 0.06f),
                new Vector2(0f, 60f), new Vector2(720f, 150f), 56f);
            var restart = PanelButton(root, "Restart", "YENİDEN BAŞLA", new Color(0.055f, 0.095f, 0.165f), AkimPalette.TextPrimary,
                new Vector2(0f, -110f), new Vector2(720f, 118f), 38f);
            var menu = PanelButton(root, "Menu", "ANA MENÜ", new Color(0.055f, 0.095f, 0.165f), AkimPalette.TextPrimary,
                new Vector2(0f, -250f), new Vector2(720f, 118f), 38f);

            // Kontrolcu her zaman AKTIF ayri nesnede: panel/buton gizlenince kapanirsa
            // Update ve arka plan (OnApplicationPause) olaylari hic gelmez.
            var system = new GameObject("PauseSystem");
            system.transform.SetParent(canvas, false);
            var controller = system.AddComponent<PauseController>();
            controller.pauseButton = pauseButton;
            controller.panel = group;
            controller.resumeButton = resume;
            controller.restartButton = restart;
            controller.menuButton = menu;

            return controller;
        }

        static Button PanelButton(Transform parent, string name, string label, Color fill, Color textColor,
            Vector2 pos, Vector2 size, float fontSize)
        {
            var rect = AkimPalette.CreateRect(name, parent);
            AkimPalette.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = AkimPalette.Kit("ui_fill");
            img.type = Image.Type.Sliced;
            img.color = fill;
            AkimPalette.AddFrame(rect, new Color(1f, 1f, 1f, 0.45f));
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var text = AkimPalette.CreateText("Label", rect, label, fontSize, textColor,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Ui);
            AkimPalette.Stretch(text.rectTransform);
            text.characterSpacing = 3f;
            return button;
        }

        /// <summary>Ilk koşularda "dokun ve surukle" ipucu (alt orta).</summary>
        static FirstRunHint BuildFirstRunHint(Transform parent)
        {
            var root = AkimPalette.CreateRect("FirstRunHint", parent);
            AkimPalette.Place(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 260f), new Vector2(900f, 360f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var ring = AkimPalette.CreateIcon("Ring", root, AkimPalette.Kit("ui_joy_base"), 220f);
            ring.color = new Color(1f, 1f, 1f, 0.55f);
            AkimPalette.Place(ring.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(220f, 220f));

            var finger = AkimPalette.CreateIcon("Finger", root, AkimPalette.Kit("ui_joy_knob"), 120f);
            AkimPalette.Place(finger.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(120f, 120f));

            var label = AkimPalette.CreateText("Label", root, "Ekrana dokun ve sürükle", 40f, Color.white,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Ui);
            AkimPalette.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(900f, 60f));
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(4, 8, 18, 255);

            var hint = root.gameObject.AddComponent<FirstRunHint>();
            hint.group = group;
            hint.finger = finger.rectTransform;
            hint.label = label;
            return hint;
        }

        /// <summary>Sag kenarda kombo sayaci (duraklatma butonunun altinda).</summary>
        static ComboCounter BuildCombo(Transform parent)
        {
            var root = AkimPalette.CreateRect("Combo", parent);
            AkimPalette.Place(root, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -310f), new Vector2(320f, 140f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var count = AkimPalette.CreateText("Count", root, "x0", 76f, Color.white,
                TextAlignmentOptions.TopRight, AkimPalette.FontRole.Display);
            AkimPalette.SetAnchors(count.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -90f), Vector2.zero);
            count.characterSpacing = 0f;
            count.outlineWidth = 0.18f;
            count.outlineColor = new Color32(4, 8, 18, 255);

            var caption = AkimPalette.CreateText("Caption", root, "KOMBO", 24f,
                new Color(0.75f, 0.85f, 1f, 0.85f), TextAlignmentOptions.TopRight, AkimPalette.FontRole.Ui);
            AkimPalette.SetAnchors(caption.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -122f), new Vector2(0f, -90f));
            caption.characterSpacing = 6f;

            var barBg = AkimPalette.CreateImage("TimerBg", root, new Color(1f, 1f, 1f, 0.12f), false);
            AkimPalette.Place(barBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -128f), new Vector2(200f, 6f));
            var fill = AkimPalette.CreateImage("TimerFill", barBg.rectTransform, Color.white, false);
            AkimPalette.Stretch(fill.rectTransform);
            fill.sprite = AkimPalette.Kit("ui_fill");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Right;
            barBg.raycastTarget = false;
            fill.raycastTarget = false;

            var combo = root.gameObject.AddComponent<ComboCounter>();
            combo.group = group;
            combo.root = root;
            combo.countLabel = count;
            combo.captionLabel = caption;
            combo.timerFill = fill;
            root.pivot = new Vector2(1f, 1f);
            return combo;
        }

        /// <summary>Tam ekran kirmizi kenar: can azalinca kalp ritminde nabiz atar.</summary>
        static LowHealthVignette BuildLowHealthVignette(Transform canvas)
        {
            var img = AkimPalette.CreateImage("LowHealthVignette", canvas, new Color(1f, 1f, 1f, 0f), false);
            img.sprite = AkimPalette.Kit("ui_vignette");
            img.raycastTarget = false;
            AkimPalette.Stretch(img.rectTransform);
            // HUD'un ALTINDA (joystick katmaninin hemen ustunde): can bari ve
            // sayaclar kirmiziya boyanmasin, okunur kalsin.
            img.transform.SetSiblingIndex(1);
            var v = img.gameObject.AddComponent<LowHealthVignette>();
            v.image = img;
            return v;
        }

        /// <summary>Rezonans / evrim bildirim seridi (ekranin sag ortasi).</summary>
        static ToastBanner BuildToast(Transform parent)
        {
            var root = AkimPalette.CreateRect("ToastBanner", parent);
            AkimPalette.Stretch(root);

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var panel = AkimPalette.CreateRect("Panel", root);
            AkimPalette.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 260f), new Vector2(760f, 150f));

            var bg = panel.gameObject.AddComponent<Image>();
            bg.sprite = AkimPalette.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.05f, 0.08f, 0.14f, 0.94f);
            bg.raycastTarget = false;

            var accent = AkimPalette.CreateImage("Accent", panel, AkimPalette.Gold, false);
            AkimPalette.SetAnchors(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 10f), new Vector2(10f, -10f));
            accent.raycastTarget = false;

            var title = AkimPalette.CreateText("Title", panel, "REZONANS", 40f, AkimPalette.Gold,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(34f, -60f), new Vector2(-24f, -12f));

            var body = AkimPalette.CreateText("Body", panel, "", 26f, AkimPalette.TextDim,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(body.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(34f, 14f), new Vector2(-24f, -66f));

            var toast = root.gameObject.AddComponent<ToastBanner>();
            toast.group = group;
            toast.panel = panel;
            toast.accentBar = accent;
            toast.titleLabel = title;
            toast.bodyLabel = body;

            return toast;
        }

        /// <summary>Boss giris yazisi + ust kisimdaki boss can bari.</summary>
        static BossBanner BuildBossBanner(Transform parent)
        {
            var root = AkimPalette.CreateRect("BossBanner", parent);
            AkimPalette.Stretch(root);

            var banner = root.gameObject.AddComponent<BossBanner>();

            // --- giris yazisi (ekran ortasi) ---
            var introRect = AkimPalette.CreateRect("Intro", root);
            AkimPalette.Stretch(introRect);
            var introGroup = introRect.gameObject.AddComponent<CanvasGroup>();
            introGroup.alpha = 0f;
            introGroup.blocksRaycasts = false;
            introGroup.interactable = false;

            var nameLabel = AkimPalette.CreateText("Name", introRect, "ŞALTER", 110f, AkimPalette.Boss);
            AkimPalette.Place(nameLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 60f), new Vector2(980f, 150f));

            var subtitle = AkimPalette.CreateText("Subtitle", introRect, "", 34f, AkimPalette.TextDim);
            AkimPalette.Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(980f, 60f));

            // --- can bari (HUD'in altinda) ---
            var barRect = AkimPalette.CreateRect("BossBar", root);
            AkimPalette.Place(barRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -182f), new Vector2(780f, 70f));
            var barGroup = barRect.gameObject.AddComponent<CanvasGroup>();
            barGroup.alpha = 0f;
            barGroup.blocksRaycasts = false;

            var barName = AkimPalette.CreateText("BarName", barRect, "ŞALTER", 24f, AkimPalette.Boss);
            AkimPalette.Place(barName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 0f), new Vector2(780f, 30f));

            var barBg = AkimPalette.CreateImage("Back", barRect, new Color(0f, 0f, 0f, 0.6f));
            AkimPalette.Place(barBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -32f), new Vector2(780f, 30f));
            barBg.raycastTarget = false;

            var ghost = AkimPalette.CreateImage("Ghost", barBg.rectTransform, new Color(1f, 0.23f, 0.42f, 0.6f));
            AkimPalette.Stretch(ghost.rectTransform, 4f);
            ghost.type = Image.Type.Filled;
            ghost.fillMethod = Image.FillMethod.Horizontal;
            ghost.fillAmount = 1f;
            ghost.raycastTarget = false;

            var fill = AkimPalette.CreateImage("Fill", barBg.rectTransform, AkimPalette.Boss);
            AkimPalette.Stretch(fill.rectTransform, 4f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;

            banner.introGroup = introGroup;
            banner.nameLabel = nameLabel;
            banner.subtitleLabel = subtitle;
            banner.barGroup = barGroup;
            banner.healthFill = fill;
            banner.healthGhost = ghost;
            banner.barNameLabel = barName;

            introRect.gameObject.SetActive(false);
            barRect.gameObject.SetActive(false);

            return banner;
        }

        static FloatingJoystick BuildJoystick(Transform parent)
        {
            var layer = AkimPalette.CreateRect("JoystickLayer", parent);
            AkimPalette.Stretch(layer);

            // tam ekran, gorunmez ama dokunus alan bir katman
            var hit = layer.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            var visualRect = AkimPalette.CreateRect("Visual", layer);
            AkimPalette.Stretch(visualRect);
            var group = visualRect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Eskiden taban ve topuz iki DUZ KAREYDI. Artik cizilmis halka + isiyan topuz.
            var baseRing = AkimPalette.CreateImage("Base", visualRect, Color.white, false);
            baseRing.sprite = AkimPalette.Kit("ui_joy_base");
            baseRing.preserveAspect = true;
            baseRing.rectTransform.sizeDelta = new Vector2(320f, 320f);
            baseRing.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            baseRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            baseRing.raycastTarget = false;

            var handle = AkimPalette.CreateImage("Handle", visualRect, Color.white, false);
            handle.sprite = AkimPalette.Kit("ui_joy_knob");
            handle.preserveAspect = true;
            handle.rectTransform.sizeDelta = new Vector2(160f, 160f);
            handle.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            handle.raycastTarget = false;

            var arrow = AkimPalette.CreateImage("Arrow", visualRect, Color.white, false);
            arrow.sprite = AkimPalette.Kit("ui_joy_arrow");
            arrow.preserveAspect = true;
            arrow.rectTransform.sizeDelta = new Vector2(84f, 84f);
            arrow.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            arrow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            arrow.raycastTarget = false;

            var joystick = layer.gameObject.AddComponent<FloatingJoystick>();
            joystick.baseRing = baseRing.rectTransform;
            joystick.handle = handle.rectTransform;
            joystick.visual = group;
            joystick.arrow = arrow.rectTransform;
            joystick.handleRange = 100f;
            joystick.deadZone = 0.10f;
            joystick.fullSpeedAt = 0.38f;

            return joystick;
        }

        static HudController BuildHud(Transform parent)
        {
            var hudRect = AkimPalette.CreateRect("HUD", parent);
            AkimPalette.Stretch(hudRect);

            var hud = hudRect.gameObject.AddComponent<HudController>();

            // YERLESIM: ust serit boydan boya. Solda seviye rozeti, saginda
            // ust uste can ve tecrube barlari. Eskiden barlar ekranin ortasinda
            // 620 piksellik bir adacikti; yarim kalmis gibi duruyordu.
            const float side = 36f;      // kenar payi
            const float badge = 132f;    // seviye rozeti genisligi
            const float barLeft = side + badge + 14f;

            // ---- seviye rozeti ----
            var levelBadge = AkimPalette.CreatePanel("LevelBadge", hudRect,
                new Color(0.05f, 0.09f, 0.16f, 0.92f), AkimPalette.Xp);
            AkimPalette.Place(levelBadge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(side, -30f), new Vector2(badge, 78f));
            levelBadge.raycastTarget = false;

            var levelCaption = AkimPalette.CreateText("Caption", levelBadge.rectTransform, "SEVİYE", 15f,
                new Color(0.55f, 0.85f, 0.95f, 0.9f), TextAlignmentOptions.Center, AkimPalette.FontRole.Body);
            AkimPalette.Place(levelCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -7f), new Vector2(badge, 20f));
            levelCaption.characterSpacing = 4f;

            var levelLabel = AkimPalette.CreateText("Level", levelBadge.rectTransform, "1", 44f,
                Color.white, TextAlignmentOptions.Center, AkimPalette.FontRole.Display);
            AkimPalette.Place(levelLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 4f), new Vector2(badge, 52f));
            levelLabel.characterSpacing = 0f;

            // ---- can bari ----
            var healthBg = AkimPalette.CreateBar("HealthBar", hudRect,
                new Color(0.02f, 0.04f, 0.08f, 0.85f), AkimPalette.PlayerLight, out var healthFill, 5f);
            AkimPalette.SetAnchors(healthBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(barLeft, -76f), new Vector2(-side, -30f));

            // Hayalet bar dolgunun ALTINDA: ne kadar can gittigini gosterir.
            var ghost = AkimPalette.CreateBarFill("Ghost", healthBg.rectTransform,
                new Color(1f, 0.23f, 0.42f, 0.85f), 5f);
            ghost.transform.SetSiblingIndex(0);

            var healthLabel = AkimPalette.CreateText("Label", healthBg.rectTransform, "100/100", 26f,
                new Color(0.02f, 0.10f, 0.07f), TextAlignmentOptions.Center, AkimPalette.FontRole.Ui);
            AkimPalette.Stretch(healthLabel.rectTransform);
            // koyu yazi yesil dolguda okunur; dolgu cekilince acik kontur devreye girer
            healthLabel.outlineWidth = 0.18f;
            healthLabel.outlineColor = new Color32(210, 255, 232, 160);

            // ---- tecrube bari ----
            var xpBg = AkimPalette.CreateBar("XpBar", hudRect,
                new Color(0.02f, 0.04f, 0.08f, 0.85f), AkimPalette.Xp, out var xpFill, 3f);
            AkimPalette.SetAnchors(xpBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(barLeft - 10f, -108f), new Vector2(-side - 10f, -84f));

            // ---- sure ----
            var timer = AkimPalette.CreateText("Timer", hudRect, "0:00", 60f, AkimPalette.TextPrimary,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Display);
            AkimPalette.Place(timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -132f), new Vector2(420f, 76f));
            timer.characterSpacing = 4f;

            // ---- sayaclar: ikon + rakam, iki yanda ----
            var killChip = BuildCounterChip(hudRect, "Kills", AkimPalette.Kit("ui_icon_kill"),
                AkimPalette.TextPrimary, leftSide: true, side);
            var goldChip = BuildCounterChip(hudRect, "Gold", AkimPalette.Kit("pick_gold"),
                AkimPalette.Gold, leftSide: false, side);

            hud.healthFill = healthFill;
            hud.healthGhost = ghost;
            hud.healthLabel = healthLabel;
            hud.xpFill = xpFill;
            hud.levelLabel = levelLabel;
            hud.timerLabel = timer;
            hud.killLabel = killChip;
            hud.goldLabel = goldChip;

            BuildRelicStrip(hudRect);

            return hud;
        }

        /// <summary>Ikon + rakamdan olusan kucuk sayac. Donen yazi rakamin kendisidir.</summary>
        static TextMeshProUGUI BuildCounterChip(RectTransform parent, string name, Sprite iconSprite,
                                                Color textColor, bool leftSide, float side)
        {
            var chip = AkimPalette.CreatePanel(name + "Chip", parent,
                new Color(0.05f, 0.09f, 0.16f, 0.78f), new Color(1f, 1f, 1f, 0.22f));
            chip.raycastTarget = false;

            var anchor = leftSide ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            AkimPalette.Place(chip.rectTransform, anchor, anchor,
                new Vector2(leftSide ? side : -side, -134f), new Vector2(190f, 62f));

            var icon = AkimPalette.CreateIcon("Icon", chip.rectTransform, iconSprite, 40f);
            AkimPalette.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(40f, 40f));

            var label = AkimPalette.CreateText(name, chip.rectTransform, "0", 32f, textColor,
                TextAlignmentOptions.Right);
            AkimPalette.SetAnchors(label.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(60f, 4f), new Vector2(-18f, -4f));

            return label;
        }

        /// <summary>
        /// Kalinti seridi: sol altta, joystick'in uzaginda. Oyuncu hangi bedelleri
        /// kabul ettigini kosunun her aninda gorebilmeli.
        /// </summary>
        static RelicStrip BuildRelicStrip(RectTransform parent)
        {
            var root = AkimPalette.CreateRect("RelicStrip", parent);
            AkimPalette.Place(root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(36f, -214f), new Vector2(520f, 56f));

            var template = AkimPalette.CreateImage("Slot", root, Color.white, false);
            template.preserveAspect = true;
            template.raycastTarget = false;
            AkimPalette.Place(template.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(52f, 52f));
            template.gameObject.SetActive(false);

            var strip = root.gameObject.AddComponent<RelicStrip>();
            strip.slotTemplate = template;
            strip.slotParent = root;
            strip.spacing = 62f;

            return strip;
        }

        static LevelUpPanel BuildLevelUpPanel(Transform parent)
        {
            var root = AkimPalette.CreateRect("LevelUpPanel", parent);
            AkimPalette.Stretch(root);

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var dim = AkimPalette.CreateImage("Dim", root, new Color(0.01f, 0.02f, 0.05f, 0.88f), false);
            AkimPalette.Stretch(dim.rectTransform);

            var header = AkimPalette.CreateText("Header", root, "SEVİYE 2", 72f, AkimPalette.PlayerLight);
            AkimPalette.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -220f), new Vector2(900f, 100f));

            var sub = AkimPalette.CreateText("Sub", root, "BİR YÜKSELTME SEÇ", 30f, AkimPalette.TextDim);
            AkimPalette.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -310f), new Vector2(900f, 50f));

            var cards = new UpgradeCardView[3];
            float cardHeight = 300f;
            float spacing = 28f;
            float totalHeight = cardHeight * 3 + spacing * 2;
            float startY = totalHeight * 0.5f - cardHeight * 0.5f;

            for (int i = 0; i < 3; i++)
            {
                float y = startY - i * (cardHeight + spacing);
                cards[i] = BuildCard(root, i, new Vector2(0f, y - 40f), new Vector2(880f, cardHeight));
            }

            var panel = root.gameObject.AddComponent<LevelUpPanel>();
            panel.group = group;
            panel.content = root;
            panel.headerLabel = header;
            panel.cards = cards;

            root.gameObject.SetActive(false);
            return panel;
        }

        static UpgradeCardView BuildCard(Transform parent, int index, Vector2 position, Vector2 size)
        {
            var cardRect = AkimPalette.CreateRect("Card" + index, parent);
            AkimPalette.Place(cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

            var bg = cardRect.gameObject.AddComponent<Image>();
            bg.sprite = AkimPalette.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = AkimPalette.CardFill;
            AkimPalette.AddFrame(cardRect, new Color(1f, 1f, 1f, 0.2f));

            var button = cardRect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.85f, 0.95f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            cardRect.gameObject.AddComponent<CanvasGroup>();

            // sol kenarda renk seridi
            var accent = AkimPalette.CreateImage("Accent", cardRect, AkimPalette.Bullet, false);
            AkimPalette.SetAnchors(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 12f), new Vector2(10f, -12f));
            accent.raycastTarget = false;

            // ikon
            var icon = AkimPalette.CreateImage("Icon", cardRect, Color.white, false);
            AkimPalette.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(36f, 0f), new Vector2(190f, 190f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // baslik
            var title = AkimPalette.CreateText("Title", cardRect, "Başlık", 42f, AkimPalette.TextPrimary,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(246f, -92f), new Vector2(-40f, -30f));

            // aciklama
            var desc = AkimPalette.CreateText("Desc", cardRect, "Açıklama", 28f, AkimPalette.TextDim,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(desc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(246f, 60f), new Vector2(-40f, -100f));

            // seviye noktalari
            var pipRoot = AkimPalette.CreateRect("Pips", cardRect);
            AkimPalette.Place(pipRoot, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(246f, 28f), new Vector2(400f, 24f));

            var pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = AkimPalette.CreateImage("Pip" + i, pipRoot, new Color(1f, 1f, 1f, 0.18f), false);
                AkimPalette.Place(pip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * 32f, 0f), new Vector2(22f, 22f));
                pip.raycastTarget = false;
                pips[i] = pip;
            }

            var view = cardRect.gameObject.AddComponent<UpgradeCardView>();
            view.button = button;
            view.background = bg;
            view.accentBar = accent;
            view.iconImage = icon;
            view.titleLabel = title;
            view.descriptionLabel = desc;
            view.pipRoot = pipRoot;
            view.pips = pips;

            return view;
        }

        /// <summary>
        /// Kalinti secimi: iki kart + DOKUNMA. Kartlar seviye atlama kartlarindan
        /// DAHA BUYUK, cunku burada verilen karar kosunun geri kalanini belirler.
        /// </summary>
        static RelicPanel BuildRelicPanel(Transform parent)
        {
            var root = AkimPalette.CreateRect("RelicPanel", parent);
            AkimPalette.Stretch(root);

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var dim = AkimPalette.CreateImage("Dim", root, new Color(0.03f, 0.01f, 0.00f, 0.90f), false);
            AkimPalette.Stretch(dim.rectTransform);

            var header = AkimPalette.CreateText("Header", root, "KALINTI", 76f, AkimPalette.Gold);
            AkimPalette.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -230f), new Vector2(900f, 110f));

            var sub = AkimPalette.CreateText("Sub", root, "Her gücün bir bedeli var.", 30f, AkimPalette.TextDim);
            AkimPalette.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -328f), new Vector2(920f, 54f));

            var cards = new RelicCardView[2];
            float cardHeight = 420f;
            float spacing = 36f;
            float totalHeight = cardHeight * 2 + spacing;
            float startY = totalHeight * 0.5f - cardHeight * 0.5f;

            for (int i = 0; i < 2; i++)
            {
                float y = startY - i * (cardHeight + spacing);
                cards[i] = BuildRelicCard(root, i, new Vector2(0f, y + 60f), new Vector2(900f, cardHeight));
            }

            // DOKUNMA: diger iki secenek kadar gorunur olmali
            var skipRect = AkimPalette.CreateRect("SkipButton", root);
            AkimPalette.Place(skipRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 190f), new Vector2(900f, 112f));

            var skipImage = skipRect.gameObject.AddComponent<Image>();
            skipImage.sprite = AkimPalette.RoundedSprite;
            skipImage.type = Image.Type.Sliced;
            skipImage.color = new Color(0.10f, 0.13f, 0.19f, 0.98f);

            var skipButton = skipRect.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = skipImage;

            var skipBorder = AkimPalette.CreateImage("Border", skipRect, new Color(1f, 1f, 1f, 0.10f), true);
            AkimPalette.Stretch(skipBorder.rectTransform);
            skipBorder.raycastTarget = false;

            var skipText = AkimPalette.CreateText("Label", skipRect, "DOKUNMA", 38f, AkimPalette.TextDim);
            AkimPalette.Place(skipText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(860f, 52f));

            var skipHint = AkimPalette.CreateText("Hint", skipRect, "Temiz koşu da bir seçimdir", 24f,
                new Color(0.55f, 0.63f, 0.75f, 0.8f));
            AkimPalette.Place(skipHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), new Vector2(860f, 38f));

            var panel = root.gameObject.AddComponent<RelicPanel>();
            panel.group = group;
            panel.headerLabel = header;
            panel.subLabel = sub;
            panel.cards = cards;
            panel.skipButton = skipButton;

            root.gameObject.SetActive(false);
            return panel;
        }

        static RelicCardView BuildRelicCard(Transform parent, int index, Vector2 position, Vector2 size)
        {
            var cardRect = AkimPalette.CreateRect("RelicCard" + index, parent);
            AkimPalette.Place(cardRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

            var bg = cardRect.gameObject.AddComponent<Image>();
            bg.sprite = AkimPalette.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.06f, 0.08f, 0.14f, 0.99f);
            AkimPalette.AddFrame(cardRect, new Color(1f, 1f, 1f, 0.2f));

            var button = cardRect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.75f, 0.85f, 0.95f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            // sol kenar: kalintinin kendi rengi
            var border = AkimPalette.CreateImage("Border", cardRect, AkimPalette.Gold, false);
            AkimPalette.SetAnchors(border.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 14f), new Vector2(11f, -14f));
            border.raycastTarget = false;

            var icon = AkimPalette.CreateImage("Icon", cardRect, Color.white, false);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            AkimPalette.Place(icon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(42f, -34f), new Vector2(116f, 116f));

            var name = AkimPalette.CreateText("Name", cardRect, "Kalıntı", 44f, AkimPalette.Gold,
                TextAlignmentOptions.Left);
            AkimPalette.SetAnchors(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(176f, -108f), new Vector2(-40f, -34f));

            // ARMAGAN seridi
            var boonStripe = AkimPalette.CreateImage("BoonStripe", cardRect, AkimPalette.PlayerLight, false);
            AkimPalette.SetAnchors(boonStripe.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(42f, -258f), new Vector2(-42f, -166f));
            boonStripe.color = new Color(0.49f, 1f, 0.70f, 0.13f);
            boonStripe.raycastTarget = false;

            var boon = AkimPalette.CreateText("Boon", cardRect, "", 30f, new Color(0.60f, 1f, 0.78f),
                TextAlignmentOptions.Left);
            AkimPalette.SetAnchors(boon.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(66f, -252f), new Vector2(-66f, -172f));

            // BEDEL seridi
            var costStripe = AkimPalette.CreateImage("CostStripe", cardRect, AkimPalette.EnemyDanger, false);
            AkimPalette.SetAnchors(costStripe.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(42f, -384f), new Vector2(-42f, -282f));
            costStripe.color = new Color(1f, 0.23f, 0.42f, 0.13f);
            costStripe.raycastTarget = false;

            var cost = AkimPalette.CreateText("Cost", cardRect, "", 28f, new Color(1f, 0.56f, 0.68f),
                TextAlignmentOptions.Left);
            AkimPalette.SetAnchors(cost.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(66f, -378f), new Vector2(-66f, -288f));

            var view = cardRect.gameObject.AddComponent<RelicCardView>();
            view.button = button;
            view.background = bg;
            view.border = border;
            view.iconImage = icon;
            view.boonStripe = boonStripe;
            view.costStripe = costStripe;
            view.nameLabel = name;
            view.boonLabel = boon;
            view.costLabel = cost;

            return view;
        }

        static ResultPanel BuildResultPanel(Transform parent, Dictionary<string, Sprite> sprites)
        {
            var root = AkimPalette.CreateRect("ResultPanel", parent);
            AkimPalette.Stretch(root);

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var dim = AkimPalette.CreateImage("Dim", root, new Color(0.02f, 0.01f, 0.04f, 0.92f), false);
            AkimPalette.Stretch(dim.rectTransform);

            var title = AkimPalette.CreateText("Title", root, "IŞIK SÖNDÜ", 86f, AkimPalette.EnemyDanger);
            AkimPalette.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -340f), new Vector2(900f, 120f));

            // Yildizlar: sadece Sefer modunda gorunur, ResultPanel kapatir.
            Sprite starOn = null, starOff = null;
            if (sprites != null)
            {
                sprites.TryGetValue("ui_yildiz", out starOn);
                sprites.TryGetValue("ui_yildiz_bos", out starOff);
            }

            var starImages = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var star = AkimPalette.CreateImage("Star" + i, root, Color.white, false);
                star.sprite = starOff;
                star.preserveAspect = true;
                star.raycastTarget = false;
                AkimPalette.Place(star.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2((i - 1) * 150f, -492f), new Vector2(112f, 112f));
                starImages[i] = star;
            }

            var starHint = AkimPalette.CreateText("StarHint", root, "", 28f, AkimPalette.TextDim);
            AkimPalette.Place(starHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -975f), new Vector2(880f, 90f));

            var rows = new (string label, string name)[]
            {
                ("SÜRE", "Time"),
                ("ÖLDÜRME", "Kill"),
                ("ALTIN", "Gold"),
                ("SEVİYE", "Level")
            };

            // Istatistik karti: degerler bosta yuzmesin, cerceveli bir kartta dursun.
            var card = AkimPalette.CreatePanel("StatsCard", root, new Color(0.04f, 0.07f, 0.13f, 0.92f),
                new Color(0.36f, 0.78f, 1f, 0.55f));
            AkimPalette.Place(card.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -540f), new Vector2(820f, 404f));
            card.raycastTarget = false;
            for (int i = 1; i < rows.Length; i++)
            {
                var line = AkimPalette.CreateImage("Sep" + i, root, new Color(0.36f, 0.78f, 1f, 0.16f), false);
                AkimPalette.Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -560f - i * 96f + 18f), new Vector2(740f, 2f));
                line.raycastTarget = false;
            }

            var values = new TextMeshProUGUI[4];
            for (int i = 0; i < rows.Length; i++)
            {
                float y = -560f - i * 96f;

                var key = AkimPalette.CreateText(rows[i].name + "Key", root, rows[i].label, 34f, AkimPalette.TextDim,
                    TextAlignmentOptions.Left);
                AkimPalette.Place(key.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 1f),
                    new Vector2(-340f, y), new Vector2(340f, 60f));

                var value = AkimPalette.CreateText(rows[i].name + "Value", root, "0", 40f, AkimPalette.TextPrimary,
                    TextAlignmentOptions.Right);
                AkimPalette.Place(value.rectTransform, new Vector2(0.5f, 1f), new Vector2(1f, 1f),
                    new Vector2(340f, y), new Vector2(340f, 60f));

                values[i] = value;
            }

            // sonraki seviye: sadece Sefer zaferinde acilir
            var nextRect = AkimPalette.CreateRect("NextButton", root);
            AkimPalette.Place(nextRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 470f), new Vector2(720f, 140f));

            var nextImage = nextRect.gameObject.AddComponent<Image>();
            nextImage.sprite = AkimPalette.RoundedSprite;
            nextImage.type = Image.Type.Sliced;
            nextImage.color = AkimPalette.Gold;

            var nextButton = nextRect.gameObject.AddComponent<Button>();
            nextButton.targetGraphic = nextImage;

            var nextText = AkimPalette.CreateText("Label", nextRect, "SONRAKİ", 42f,
                new Color(0.10f, 0.07f, 0.02f));
            AkimPalette.Stretch(nextText.rectTransform);
            nextRect.gameObject.SetActive(false);

            // tekrar butonu
            var buttonRect = AkimPalette.CreateRect("RestartButton", root);
            AkimPalette.Place(buttonRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 310f), new Vector2(720f, 136f));

            var buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.sprite = AkimPalette.RoundedSprite;
            buttonImage.type = Image.Type.Sliced;
            buttonImage.color = AkimPalette.PlayerLight;

            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;

            var buttonText = AkimPalette.CreateText("Label", buttonRect, "TEKRAR DENE", 40f, new Color(0.02f, 0.08f, 0.06f));
            AkimPalette.Stretch(buttonText.rectTransform);

            // menuye don
            var menuRect = AkimPalette.CreateRect("MenuButton", root);
            AkimPalette.Place(menuRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 170f), new Vector2(720f, 112f));

            var menuImage = menuRect.gameObject.AddComponent<Image>();
            menuImage.sprite = AkimPalette.RoundedSprite;
            menuImage.type = Image.Type.Sliced;
            menuImage.color = new Color(0.12f, 0.20f, 0.30f);

            var menuButton = menuRect.gameObject.AddComponent<Button>();
            menuButton.targetGraphic = menuImage;

            var menuText = AkimPalette.CreateText("Label", menuRect, "MENÜ", 34f, AkimPalette.TextPrimary);
            AkimPalette.Stretch(menuText.rectTransform);

            var panel = root.gameObject.AddComponent<ResultPanel>();
            panel.menuButton = menuButton;
            panel.group = group;
            panel.titleLabel = title;
            panel.timeValue = values[0];
            panel.killValue = values[1];
            panel.goldValue = values[2];
            panel.levelValue = values[3];
            panel.restartButton = button;
            panel.nextButton = nextButton;
            panel.stars = starImages;
            panel.starOnSprite = starOn;
            panel.starOffSprite = starOff;
            panel.starHint = starHint;

            // Panel KAPATILMAZ: olaylara abone kalmasi icin acik durmali.
            // Gorunurlugu CanvasGroup tasiyor (alpha 0, raycast kapali).
            return panel;
        }

        // ------------------------------------------------------------------

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path) return;
            }
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
