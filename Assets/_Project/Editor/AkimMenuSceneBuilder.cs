using System.Collections.Generic;
using Akim.Data;
using Akim.Feel;
using Akim.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Akim.EditorTools
{
    /// <summary>
    /// 01_MainMenu sahnesini kurar: ana ekran, karakter secimi, Cekirdek Odasi, ayarlar.
    ///
    /// Menu ve oyun AYRI SAHNELER. Oyun sahnesi her kosuda sifirdan kuruldugu icin
    /// menuden sizan bayat nesne olmaz; kalici ilerleme DontDestroyOnLoad ile tasinir.
    /// </summary>
    public static class AkimMenuSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
        static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        public static void Build(GameConfig config, Dictionary<string, Sprite> sprites)
        {
            AkimDataSeeder.EnsureFolder("Assets/_Project/Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera();
            BuildBackdrop();
            BuildSystems(config);
            BuildUI(config, sprites);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddSceneToBuildSettings(ScenePath);
            Debug.Log($"[AKIM] Menu sahnesi olusturuldu: {ScenePath}");
        }

        // ------------------------------------------------------------------

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = AkimPalette.Background;
            cam.nearClipPlane = -50f;

            var urp = go.GetComponent<UniversalAdditionalCameraData>();
            if (urp == null) urp = go.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;

            go.AddComponent<AudioListener>();
        }

        /// <summary>Menude de ayni izgara: oyunla ayni dunyada oldugun hissi.</summary>
        static void BuildBackdrop()
        {
            // Oyunla ayni uzay; menude kamera durdugu icin zemin kendiliginden
            // yavasca suzulur (uzak yildizlar daha yavas): ekran canli durur.
            AkimSceneBuilder.BuildSpaceBackdrop(0f, new Vector2(0.15f, 0.55f));

            var light = new GameObject("GlobalLight2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = new Color(0.86f, 0.92f, 1f);
            light.intensity = 1.1f;
        }

        static void BuildSystems(GameConfig config)
        {
            var root = new GameObject("[Systems]");

            // Kendi nesnesinde: DontDestroyOnLoad ile oyuna tasinirken
            // yaninda menunun diger sistemlerini surüklemesin.
            var metaRoot = new GameObject("[Meta]");
            var meta = metaRoot.AddComponent<Akim.Meta.MetaProgression>();
            meta.upgrades = config.metaUpgrades;

            var audio = root.AddComponent<Akim.Audio.AudioManager>();
            audio.bank = config.audioBank;
            audio.music = config.musicMenu;
            audio.musicVolume = 0.5f;

            root.AddComponent<Haptics>();
            root.AddComponent<PerformanceGovernor>();
        }

        // ------------------------------------------------------------------

        static void BuildUI(GameConfig config, Dictionary<string, Sprite> sprites)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif

            var canvasGo = new GameObject("UICanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safe = AkimPalette.CreateRect("SafeArea", canvasGo.transform);
            AkimPalette.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var controller = canvasGo.AddComponent<MainMenuController>();

            // --- ust bilgi seridi ---
            // Ust serit: iki kirpik koseli cip (ikon + deger). Eskiden ciplak yazilardi.
            var goldLabel = BuildHeaderChip(safe, "Gold", "pick_gold", "0", AkimPalette.Gold,
                new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(250f, 76f));
            var bestLabel = BuildHeaderChip(safe, "Best", "ui_icon_time", "İLK KOŞU", AkimPalette.TextPrimary,
                new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(330f, 76f));

            var backButton = MakeButton("Back", safe, "GERİ", 30f, new Color(0.14f, 0.18f, 0.26f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 60f), new Vector2(260f, 96f));

            // --- paneller ---
            var home = BuildHome(safe, controller);
            var campaign = BuildCampaign(safe, config, sprites);
            var characters = BuildCharacters(safe, config);
            var core = BuildCore(safe, config);
            var settings = BuildSettings(safe);

            controller.homePanel = home.group;
            controller.campaignPanel = campaign;
            controller.charactersPanel = characters;
            controller.corePanel = core;
            controller.settingsPanel = settings;
            controller.playButton = home.play;
            controller.campaignButton = home.campaign;
            controller.charactersButton = home.characters;
            controller.coreButton = home.core;
            controller.settingsButton = home.settings;
            controller.backButton = backButton;
            controller.goldLabel = goldLabel;
            controller.bestLabel = bestLabel;
            controller.gameSceneName = "02_Game";

            // Android geri tusu: alt panel -> ana ekran, ana ekran -> cikis
            canvasGo.AddComponent<BackButtonHandler>().menu = controller;
        }

        static TextMeshProUGUI BuildHeaderChip(Transform parent, string name, string icon, string value,
            Color valueColor, Vector2 corner, Vector2 pos, Vector2 size)
        {
            var bg = AkimPalette.CreatePanel(name + "Chip", parent, new Color(0.04f, 0.07f, 0.13f, 0.88f),
                new Color(0.36f, 0.78f, 1f, 0.55f));
            AkimPalette.Place(bg.rectTransform, corner, corner, pos, size);
            bg.raycastTarget = false;

            var img = AkimPalette.CreateIcon("Icon", bg.rectTransform, AkimPalette.Kit(icon), 46f);
            AkimPalette.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(16f, 0f), new Vector2(46f, 46f));

            var label = AkimPalette.CreateText(name, bg.rectTransform, value, 30f, valueColor,
                TextAlignmentOptions.MidlineRight, AkimPalette.FontRole.Ui);
            AkimPalette.SetAnchors(label.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(72f, 0f), new Vector2(-20f, 0f));
            label.characterSpacing = 1f;
            return label;
        }

        struct HomeRefs
        {
            public CanvasGroup group;
            public Button play, campaign, characters, core, settings;
        }

        static HomeRefs BuildHome(Transform parent, MainMenuController controller)
        {
            var rect = AkimPalette.CreateRect("HomePanel", parent);
            AkimPalette.Stretch(rect);
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            var anim = rect.gameObject.AddComponent<MenuAnimator>();

            // ---------------------------------------------------- uzak dusmanlar
            // Kahramanin cevresinde yari saydam, yavas donen siluetler: "disarida
            // bir suru var". Butonlarin ve logonun ARKASINDA kalsinlar diye ilk.
            var drifters = new List<RectTransform>();
            void Drifter(string sprite, Vector2 pos, float size, float alpha)
            {
                var img = AkimPalette.CreateIcon("Drift_" + sprite, rect, AkimPalette.Kit(sprite), size);
                img.color = new Color(1f, 1f, 1f, alpha);
                img.raycastTarget = false;
                AkimPalette.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
                drifters.Add(img.rectTransform);
            }
            Drifter("enemy_kuf", new Vector2(-380f, 360f), 120f, 0.35f);
            Drifter("enemy_tirmik", new Vector2(390f, 440f), 140f, 0.32f);
            Drifter("enemy_zirh", new Vector2(-420f, 40f), 150f, 0.28f);
            Drifter("enemy_mitoz", new Vector2(410f, 90f), 110f, 0.30f);
            Drifter("enemy_karanti", new Vector2(440f, 610f), 84f, 0.24f);
            Drifter("enemy_suluk", new Vector2(-440f, 600f), 84f, 0.24f);

            // ---------------------------------------------------- logo + slogan
            var logo = AkimPalette.CreateIcon("Logo", rect, AkimPalette.Kit("ui_logo"), 720f);
            AkimPalette.Place(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(720f, 280f));

            var subtitle = AkimPalette.CreateText("Subtitle", rect, "IŞIK SÖNMEDEN NE KADAR DAYANABİLİRSİN?",
                26f, new Color(0.62f, 0.86f, 1f, 0.85f), TextAlignmentOptions.Center, AkimPalette.FontRole.Body);
            AkimPalette.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -432f), new Vector2(980f, 50f));
            subtitle.characterSpacing = 3f;

            // ---------------------------------------------------- kahraman
            var heroRoot = AkimPalette.CreateRect("Hero", rect);
            AkimPalette.Place(heroRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(520f, 520f));

            var halo = AkimPalette.CreateIcon("Halo", heroRoot, AkimPalette.Kit("fx_dot"), 520f);
            halo.color = new Color(0.30f, 1f, 0.70f, 0.20f);
            halo.raycastTarget = false;
            AkimPalette.Stretch(halo.rectTransform);

            var ring = AkimPalette.CreateIcon("Ring", heroRoot, AkimPalette.Kit("fx_ring"), 440f);
            ring.color = new Color(0.36f, 0.95f, 1f, 0.45f);
            ring.raycastTarget = false;
            AkimPalette.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(440f, 440f));

            var orbit = AkimPalette.CreateRect("Orbit", heroRoot);
            AkimPalette.Place(orbit, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            for (int i = 0; i < 3; i++)
            {
                float ang = i * Mathf.PI * 2f / 3f;
                var blade = AkimPalette.CreateIcon("Blade" + i, orbit, AkimPalette.Kit("proj_blade"), 70f);
                blade.raycastTarget = false;
                AkimPalette.Place(blade.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 205f, new Vector2(70f, 70f));
                blade.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
            }

            var ship = AkimPalette.CreateRect("Ship", heroRoot);
            AkimPalette.Place(ship, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 260f));

            var engine = AkimPalette.CreateIcon("Engine", ship, AkimPalette.Kit("fx_dot"), 150f);
            engine.color = new Color(0.45f, 1f, 0.80f, 0.8f);
            engine.raycastTarget = false;
            AkimPalette.Place(engine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -110f), new Vector2(120f, 170f));

            var craft = AkimPalette.CreateIcon("Craft", ship, AkimPalette.Kit("craft_kivilcim"), 260f);
            craft.raycastTarget = false;
            AkimPalette.Stretch(craft.rectTransform);

            // ---------------------------------------------------- butonlar
            var play = MakeButton("Play", rect, "OYNA", 74f, AkimPalette.PlayerLight,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(720f, 180f),
                new Color(0.02f, 0.08f, 0.06f));
            var playLabel = play.transform.Find("Label") as RectTransform;
            if (playLabel != null) { playLabel.offsetMin = new Vector2(0f, 34f); playLabel.offsetMax = Vector2.zero; }
            var playSub = AkimPalette.CreateText("Sub", play.transform, "SONSUZ MOD", 24f,
                new Color(0.02f, 0.12f, 0.08f, 0.8f), TextAlignmentOptions.Bottom, AkimPalette.FontRole.Ui);
            AkimPalette.SetAnchors(playSub.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(0f, 54f));
            playSub.characterSpacing = 6f;

            // isik suzmesi: butonun icinde kirpilan yumusak beyaz serit
            var clip = AkimPalette.CreateRect("SweepClip", play.transform);
            AkimPalette.Stretch(clip, 4f);
            clip.gameObject.AddComponent<RectMask2D>();
            var sweep = AkimPalette.CreateImage("Sweep", clip, new Color(1f, 1f, 1f, 0.35f), false);
            sweep.sprite = AkimPalette.Kit("ui_sweep");
            sweep.raycastTarget = false;
            sweep.rectTransform.anchorMin = sweep.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sweep.rectTransform.sizeDelta = new Vector2(150f, 320f);
            sweep.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);

            // SEFER: koyu dolgu + altin cerceve ve yazi; OYNA ile yarismasin.
            var campaign = MakeButton("Campaign", rect, "SEFER", 46f, new Color(0.10f, 0.08f, 0.03f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -400f), new Vector2(720f, 124f));
            var campaignLabel = campaign.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (campaignLabel != null) campaignLabel.color = AkimPalette.Gold;
            var campaignFrame = campaign.transform.Find("Fill/Frame")?.GetComponent<Image>();
            if (campaignFrame != null) campaignFrame.color = new Color(1f, 0.77f, 0.28f, 0.9f);

            // alt sira: ikonlu uc kare
            var characters = MakeTile("Characters", rect, "ARAÇLAR", "craft_iz", new Vector2(-245f, -610f));
            var core = MakeTile("Core", rect, "ÇEKİRDEK", "ricon_cekirdek", new Vector2(0f, -610f));
            var settings = MakeTile("Settings", rect, "AYARLAR", "ui_icon_gear", new Vector2(245f, -610f));

            // ---------------------------------------------------- animasyon baglantilari
            anim.logo = logo.rectTransform;
            anim.hero = ship;
            anim.heroRing = ring.rectTransform;
            anim.orbit = orbit;
            anim.engineGlow = engine;
            anim.drifters = drifters.ToArray();
            anim.playButton = play.transform as RectTransform;
            anim.playGlow = play.transform.Find("Glow")?.GetComponent<Image>();
            anim.sweep = sweep.rectTransform;
            anim.entrance = new[]
            {
                subtitle.rectTransform, heroRoot,
                (RectTransform)play.transform, (RectTransform)campaign.transform,
                (RectTransform)characters.transform, (RectTransform)core.transform, (RectTransform)settings.transform
            };

            return new HomeRefs { group = group, play = play, campaign = campaign,
                                  characters = characters, core = core, settings = settings };
        }

        /// <summary>Ikon ustte, yazi altta kare menu kutusu.</summary>
        static Button MakeTile(string name, Transform parent, string label, string icon, Vector2 pos)
        {
            var button = MakeButton(name, parent, "", 26f, new Color(0.12f, 0.20f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(225f, 190f));

            var img = AkimPalette.CreateIcon("Icon", button.transform, AkimPalette.Kit(icon), 96f);
            img.raycastTarget = false;
            AkimPalette.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -22f), new Vector2(96f, 96f));

            var text = button.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (text != null)
            {
                text.text = label;
                text.gameObject.AddComponent<LocalizedText>().source = label;
                text.fontSize = 28f;
                text.alignment = TextAlignmentOptions.Bottom;
                text.characterSpacing = 2f;
                AkimPalette.SetAnchors(text.rectTransform, Vector2.zero, new Vector2(1f, 0f),
                    new Vector2(0f, 20f), new Vector2(0f, 60f));
            }
            return button;
        }

        // Sefer haritasi olculeri: 4 bolge x 6 seviye, tek ekran, kaydirma yok.
        const float TileSize = 132f;
        const float TileGap = 18f;
        const float RegionGap = 54f;

        static readonly string[] RegionNames =
        {
            "I  DEVRE MAHALLESİ",
            "II  PAS KANALLARI",
            "III  YUVA",
            "IV  ÇEKİRDEK"
        };

        static readonly Color[] RegionTints =
        {
            new Color(0.49f, 1f, 0.70f),
            new Color(1f, 0.77f, 0.28f),
            new Color(0.61f, 0.83f, 1f),
            new Color(1f, 0.42f, 0f)
        };

        /// <summary>
        /// SEFER haritasi. 24 kare tek ekrana sigdirildi: kaydirma, maske ve
        /// yerlesim grubu tamamen kaldirildi. Oncekinde bu uc katman birlikte
        /// calismiyordu ve kareler bos cikiyordu.
        /// </summary>
        static CanvasGroup BuildCampaign(Transform parent, GameConfig config, Dictionary<string, Sprite> sprites)
        {
            var rect = AkimPalette.CreateRect("CampaignPanel", parent);
            AkimPalette.Stretch(rect);
            var group = rect.gameObject.AddComponent<CanvasGroup>();

            var header = AkimPalette.CreateText("Header", rect, "SEFER", 64f, AkimPalette.Gold,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Display);
            AkimPalette.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(900f, 86f));

            var starTotal = AkimPalette.CreateText("Stars", rect, "0 / 72", 38f, AkimPalette.Gold);
            AkimPalette.Place(starTotal.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -238f), new Vector2(500f, 52f));

            var starOnSprite = Get(sprites, "ui_yildiz");
            var starOffSprite = Get(sprites, "ui_yildiz_bos");
            var lockSprite = Get(sprites, "ui_kilit");

            var slots = new LevelButton[24];

            float rowWidth = TileSize * 6f + TileGap * 5f;
            float left = -rowWidth * 0.5f + TileSize * 0.5f;
            float y = -366f;   // ust kenardan ilk bolge basligi

            for (int region = 0; region < 4; region++)
            {
                var label = AkimPalette.CreateText($"Region{region + 1}", rect, RegionNames[region],
                    26f, RegionTints[region], TextAlignmentOptions.Left);
                AkimPalette.Place(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, y), new Vector2(rowWidth, 38f));

                float tileY = y - 38f - TileSize * 0.5f - 6f;

                for (int index = 0; index < 6; index++)
                {
                    var tile = BuildLevelTile(rect, region * 6 + index,
                        new Vector2(left + index * (TileSize + TileGap), tileY),
                        starOnSprite, starOffSprite, lockSprite);

                    slots[region * 6 + index] = tile;
                }

                y = tileY - TileSize * 0.5f - RegionGap;
            }

            var hint = AkimPalette.CreateText("Hint", rect, "", 26f, AkimPalette.TextPrimary);
            AkimPalette.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y - 24f), new Vector2(1000f, 90f));

            var panel = rect.gameObject.AddComponent<LevelSelectPanel>();
            panel.config = config;
            panel.slots = slots;
            panel.starTotalLabel = starTotal;
            panel.hintLabel = hint;
            panel.gameSceneName = "02_Game";

            return group;
        }

        /// <summary>Tek bir seviye karesi: numara, uc yildiz, kilit ve boss isareti.</summary>
        static LevelButton BuildLevelTile(Transform parent, int order, Vector2 position,
                                          Sprite starOn, Sprite starOff, Sprite lockSprite)
        {
            var rect = AkimPalette.CreateRect("Level" + (order + 1), parent);
            AkimPalette.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                position, new Vector2(TileSize, TileSize));

            var bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = AkimPalette.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = AkimPalette.CardFill;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.75f, 0.85f, 0.95f, 1f);
            colors.disabledColor = Color.white;     // solgunlugu kendimiz veriyoruz
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            // Cerceve: karenin tamamini saran ince hat. Durumu TEK basina anlatir.
            var border = AkimPalette.CreateImage("Border", rect, new Color(1f, 1f, 1f, 0.08f));
            border.sprite = AkimPalette.Kit("ui_frame");
            AkimPalette.Stretch(border.rectTransform);
            border.raycastTarget = false;

            var number = AkimPalette.CreateText("Number", rect, "1", 52f, AkimPalette.TextPrimary);
            AkimPalette.Place(number.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(TileSize, 66f));

            // BOSS yazisi numaranin hemen altinda; kilit asagida duruyor ki
            // ikisi ust uste binmesin.
            var bossMark = AkimPalette.CreateText("Boss", rect, "BOSS", 16f, AkimPalette.Boss);
            AkimPalette.Place(bossMark.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(TileSize, 20f));

            var stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var star = AkimPalette.CreateImage("Star" + i, rect, Color.white, false);
                star.sprite = starOff;
                star.preserveAspect = true;
                star.raycastTarget = false;
                AkimPalette.Place(star.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2((i - 1) * 30f, 10f), new Vector2(26f, 26f));
                stars[i] = star;
            }

            var locked = AkimPalette.CreateImage("Locked", rect, new Color(0.02f, 0.03f, 0.06f, 0.78f));
            AkimPalette.Stretch(locked.rectTransform, 3f);
            locked.raycastTarget = false;

            var lockIcon = AkimPalette.CreateImage("LockIcon", locked.rectTransform, Color.white, false);
            lockIcon.sprite = lockSprite;
            lockIcon.preserveAspect = true;
            lockIcon.raycastTarget = false;
            // Kilit, karenin ALT serdine oturuyor: numara ve BOSS yazisi
            // ustte okunur kalsin, kilit yildizlarin yerini alsin.
            AkimPalette.Place(lockIcon.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 24f), new Vector2(38f, 38f));

            var view = rect.gameObject.AddComponent<LevelButton>();
            view.button = button;
            view.background = bg;
            view.border = border;
            view.numberLabel = number;
            view.stars = stars;
            view.starOnSprite = starOn;
            view.starOffSprite = starOff;
            view.lockedOverlay = locked.gameObject;
            view.bossMark = bossMark.gameObject;

            return view;
        }

        static CanvasGroup BuildCharacters(Transform parent, GameConfig config)
        {
            var rect = AkimPalette.CreateRect("CharactersPanel", parent);
            AkimPalette.Stretch(rect);
            var group = rect.gameObject.AddComponent<CanvasGroup>();

            var header = AkimPalette.CreateText("Header", rect, "ARAÇ SEÇ", 60f, AkimPalette.TextPrimary);
            AkimPalette.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(800f, 90f));

            var panel = rect.gameObject.AddComponent<CharacterSelectPanel>();
            panel.config = config;

            // Yigin basligin hemen altinda baslayip GERI butonunun uzerinde
            // bitmeli. Onceki degerlerde ustte 535 piksel bosluk vardi ve son
            // kart GERI butonunun uzerine biniyordu.
            float cardHeight = 250f;
            float spacing = 24f;
            float firstY = 356f;   // merkeze gore; ust kenardan 479 px

            for (int i = 0; i < 4; i++)
            {
                float y = firstY - i * (cardHeight + spacing);
                panel.slots.Add(BuildCharacterSlot(rect, i, new Vector2(0f, y), new Vector2(880f, cardHeight)));
            }

            return group;
        }

        static CharacterSelectPanel.Slot BuildCharacterSlot(Transform parent, int index, Vector2 pos, Vector2 size)
        {
            var rect = AkimPalette.CreateRect("Slot" + index, parent);
            AkimPalette.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

            var bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = AkimPalette.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = AkimPalette.CardFill;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;

            var frame = AkimPalette.CreateImage("Frame", rect, new Color(1f, 1f, 1f, 0.18f), false);
            AkimPalette.SetAnchors(frame.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 10f), new Vector2(12f, -10f));
            frame.raycastTarget = false;

            var portrait = AkimPalette.CreateImage("Portrait", rect, Color.white, false);
            AkimPalette.Place(portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(40f, 0f), new Vector2(180f, 180f));
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            var name = AkimPalette.CreateText("Name", rect, "KIVILCIM", 44f, Color.white,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(name.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(240f, -86f), new Vector2(-30f, -24f));

            var tagline = AkimPalette.CreateText("Tagline", rect, "", 26f, AkimPalette.TextDim,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(tagline.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(240f, 60f), new Vector2(-30f, -96f));

            var cost = AkimPalette.CreateText("Cost", rect, "", 30f, AkimPalette.Gold,
                TextAlignmentOptions.BottomLeft);
            AkimPalette.Place(cost.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(240f, 20f), new Vector2(400f, 44f));

            var locked = AkimPalette.CreateImage("Locked", rect, new Color(0f, 0f, 0f, 0.45f));
            AkimPalette.Stretch(locked.rectTransform, 4f);
            locked.raycastTarget = false;

            return new CharacterSelectPanel.Slot
            {
                button = button,
                portrait = portrait,
                frame = frame,
                nameLabel = name,
                taglineLabel = tagline,
                costLabel = cost,
                lockedOverlay = locked.gameObject
            };
        }

        static CanvasGroup BuildCore(Transform parent, GameConfig config)
        {
            var rect = AkimPalette.CreateRect("CorePanel", parent);
            AkimPalette.Stretch(rect);
            var group = rect.gameObject.AddComponent<CanvasGroup>();

            var header = AkimPalette.CreateText("Header", rect, "ÇEKİRDEK ODASI", 56f, AkimPalette.Gold);
            AkimPalette.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -140f), new Vector2(900f, 80f));

            var hint = AkimPalette.CreateText("Hint", rect, "", 24f, AkimPalette.TextDim);
            AkimPalette.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -210f), new Vector2(900f, 50f));

            var gold = AkimPalette.CreateText("Gold", rect, "0", 44f, AkimPalette.Gold);
            AkimPalette.Place(gold.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -280f), new Vector2(400f, 60f));

            // kaydirilabilir liste
            var viewport = AkimPalette.CreateRect("Viewport", rect);
            AkimPalette.SetAnchors(viewport, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(60f, 200f), new Vector2(-60f, -340f));
            // DIKKAT: Burada RectMask2D KULLANILMIYOR.
            // RectMask2D, ScrollRect'in zorladigi canvas guncellemesinde heniz
            // ilklenmemis TextMeshPro nesnelerinin Cull() yolunu tetikliyor ve
            // Unity'nin kendi kodunda NullReferenceException atiyor.
            // Mask ayni kirpmayi yapar, o yola girmez.
            var maskImage = viewport.gameObject.AddComponent<Image>();
            maskImage.color = Color.white;

            var mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var content = AkimPalette.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 1200f);

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;

            var template = BuildMetaRow(content);

            var panel = rect.gameObject.AddComponent<MetaUpgradePanel>();
            panel.config = config;
            panel.rowTemplate = template;
            panel.rowParent = content;
            panel.goldLabel = gold;
            panel.hintLabel = hint;

            return group;
        }

        static MetaUpgradeRow BuildMetaRow(Transform parent)
        {
            var rect = AkimPalette.CreateRect("MetaRow", parent);
            rect.sizeDelta = new Vector2(0f, 150f);

            var bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = AkimPalette.RoundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = AkimPalette.CardFill;

            var layoutElement = rect.gameObject.AddComponent<LayoutElement>();
            layoutElement.preferredHeight = 150f;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;

            var accent = AkimPalette.CreateImage("Accent", rect, AkimPalette.Gold, false);
            AkimPalette.SetAnchors(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 8f), new Vector2(9f, -8f));
            accent.raycastTarget = false;

            var icon = AkimPalette.CreateImage("Icon", rect, Color.white, false);
            AkimPalette.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(104f, 104f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var title = AkimPalette.CreateText("Title", rect, "Gövde", 36f, AkimPalette.TextPrimary,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(150f, -58f), new Vector2(-180f, -14f));

            var effect = AkimPalette.CreateText("Effect", rect, "", 24f, AkimPalette.TextDim,
                TextAlignmentOptions.TopLeft);
            AkimPalette.SetAnchors(effect.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(150f, 44f), new Vector2(-180f, -62f));

            var cost = AkimPalette.CreateText("Cost", rect, "0", 34f, AkimPalette.Gold,
                TextAlignmentOptions.Right);
            AkimPalette.Place(cost.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-26f, 0f), new Vector2(170f, 60f));

            var pipRoot = AkimPalette.CreateRect("Pips", rect);
            AkimPalette.Place(pipRoot, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(150f, 18f), new Vector2(300f, 20f));

            var pips = new Image[6];
            for (int i = 0; i < pips.Length; i++)
            {
                var pip = AkimPalette.CreateImage("Pip" + i, pipRoot, new Color(1f, 1f, 1f, 0.16f), false);
                AkimPalette.Place(pip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * 28f, 0f), new Vector2(19f, 19f));
                pip.raycastTarget = false;
                pips[i] = pip;
            }

            var row = rect.gameObject.AddComponent<MetaUpgradeRow>();
            row.button = button;
            row.background = bg;
            row.iconImage = icon;
            row.accentBar = accent;
            row.titleLabel = title;
            row.effectLabel = effect;
            row.costLabel = cost;
            row.pips = pips;

            return row;
        }

        static CanvasGroup BuildSettings(Transform parent)
        {
            var rect = AkimPalette.CreateRect("SettingsPanel", parent);
            AkimPalette.Stretch(rect);
            var group = rect.gameObject.AddComponent<CanvasGroup>();

            var header = AkimPalette.CreateText("Header", rect, "AYARLAR", 56f, AkimPalette.TextPrimary);
            AkimPalette.Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(800f, 90f));

            var volumeLabel = AkimPalette.CreateText("VolumeLabel", rect, "SES  %100", 32f, AkimPalette.TextPrimary);
            AkimPalette.Place(volumeLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -300f), new Vector2(700f, 50f));

            var slider = BuildSlider("Volume", rect, new Vector2(0f, -370f), new Vector2(700f, 50f));
            var mute = BuildToggle("Mute", rect, "SESSİZ", new Vector2(0f, -460f));
            var haptics = BuildToggle("Haptics", rect, "TİTREŞİM", new Vector2(0f, -550f));

            var stats = AkimPalette.CreateText("Stats", rect, "", 26f, AkimPalette.TextDim);
            AkimPalette.Place(stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -120f), new Vector2(760f, 160f));

            var resetButton = MakeButton("Reset", rect, "İLERLEMEYİ SIFIRLA", 30f,
                new Color(0.35f, 0.10f, 0.16f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 240f), new Vector2(620f, 110f));

            var language = MakeButton("Language", rect, "DİL: TÜRKÇE", 30f, new Color(0.12f, 0.20f, 0.30f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -640f), new Vector2(620f, 100f));

            var panel = rect.gameObject.AddComponent<SettingsPanel>();
            panel.languageButton = language;
            var version = AkimPalette.CreateText("Version", rect, "", 22f, AkimPalette.TextDim,
                TextAlignmentOptions.Center, AkimPalette.FontRole.Body);
            AkimPalette.Place(version.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 160f), new Vector2(600f, 40f));
            panel.versionLabel = version;
            panel.languageLabel = language.GetComponentInChildren<TextMeshProUGUI>();
            panel.volumeSlider = slider;
            panel.muteToggle = mute;
            panel.hapticsToggle = haptics;
            panel.volumeLabel = volumeLabel;
            panel.resetButton = resetButton;
            panel.resetLabel = resetButton.GetComponentInChildren<TextMeshProUGUI>();
            panel.statsLabel = stats;

            return group;
        }

        static Slider BuildSlider(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var rect = AkimPalette.CreateRect(name, parent);
            AkimPalette.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size);

            var slider = rect.gameObject.AddComponent<Slider>();

            var background = AkimPalette.CreateImage("Background", rect, new Color(0f, 0f, 0f, 0.5f));
            AkimPalette.Stretch(background.rectTransform);

            var fillArea = AkimPalette.CreateRect("FillArea", rect);
            AkimPalette.Stretch(fillArea, 6f);
            var fill = AkimPalette.CreateImage("Fill", fillArea, AkimPalette.PlayerLight);
            AkimPalette.Stretch(fill.rectTransform);

            var handleArea = AkimPalette.CreateRect("HandleArea", rect);
            AkimPalette.Stretch(handleArea);
            var handle = AkimPalette.CreateImage("Handle", handleArea, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(44f, 64f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.value = 1f;

            return slider;
        }

        static Toggle BuildToggle(string name, Transform parent, string label, Vector2 pos)
        {
            var rect = AkimPalette.CreateRect(name, parent);
            AkimPalette.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, new Vector2(700f, 70f));

            var toggle = rect.gameObject.AddComponent<Toggle>();

            var box = AkimPalette.CreateImage("Box", rect, new Color(0f, 0f, 0f, 0.5f));
            AkimPalette.Place(box.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(60f, 60f));

            var check = AkimPalette.CreateImage("Check", box.rectTransform, AkimPalette.PlayerLight);
            AkimPalette.Stretch(check.rectTransform, 12f);

            var text = AkimPalette.CreateText("Label", rect, label, 32f, AkimPalette.TextPrimary,
                TextAlignmentOptions.Left);
            AkimPalette.SetAnchors(text.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(84f, 0f), new Vector2(0f, 0f));

            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = true;

            return toggle;
        }

        static Sprite Get(Dictionary<string, Sprite> sprites, string key)
        {
            if (sprites != null && sprites.TryGetValue(key, out var sprite)) return sprite;
            Debug.LogWarning($"[AKIM] Menu sprite bulunamadi: {key}");
            return null;
        }

        /// <summary>
        /// Oyunun butonu. Iki turu var:
        ///   ANA (textColor verilmis)  — parlak dolgu + arkasinda neon parilti.
        ///                               Ekranda en fazla iki tane olur.
        ///   IKINCIL                   — koyu dolgu + ince neon cerceve.
        /// Ikisi de ayni kirpik koseli sekli kullanir.
        /// </summary>
        static Button MakeButton(string name, Transform parent, string label, float fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color? textColor = null)
        {
            var rect = AkimPalette.CreateRect(name, parent);
            AkimPalette.Place(rect, anchor, pivot, pos, size);

            bool primary = textColor.HasValue;

            if (primary)
            {
                var glow = AkimPalette.CreateImage("Glow", rect, new Color(color.r, color.g, color.b, 0.42f), false);
                glow.sprite = AkimPalette.Kit("ui_glow");
                glow.type = Image.Type.Sliced;
                glow.raycastTarget = false;
                AkimPalette.Stretch(glow.rectTransform, -34f);
            }

            var image = AkimPalette.CreateImage("Fill", rect,
                primary ? color : new Color(0.055f, 0.095f, 0.165f, 0.94f));
            AkimPalette.Stretch(image.rectTransform);

            AkimPalette.AddFrame(image.rectTransform,
                primary ? new Color(1f, 1f, 1f, 0.7f) : new Color(0.36f, 0.78f, 1f, 0.75f));

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.72f, 0.82f, 0.9f, 1f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            var text = AkimPalette.CreateText("Label", rect, label, fontSize,
                textColor ?? AkimPalette.TextPrimary);
            AkimPalette.Stretch(text.rectTransform);
            text.characterSpacing = primary ? 6f : 2f;   // Russo One genis aralikla dagiliyor

            return button;
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
                if (scenes[i].path == path) return;

            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
