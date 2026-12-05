using System.Collections.Generic;
using Akim.Data;
using Akim.Enemies;
using Akim.Feel;
using Akim.Pickups;
using Akim.Player;
using Akim.Pooling;
using Akim.Weapons;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Akim.EditorTools
{
    /// <summary>
    /// Asama 1 prefab'larini kodla uretir. Elle Inspector doldurmaya gerek yok.
    /// Siralama duzeni (sortingOrder):
    ///   zemin -100 | toplanabilir 0 | dusman 10 | oyuncu 20 | mermi 30 | efekt 40 | hasar yazisi 50
    /// </summary>
    public static class AkimPrefabFactory
    {
        public const string PrefabRoot = "Assets/_Project/Prefabs";

        public const int OrderPickup = 0;
        public const int OrderEnemy = 10;
        public const int OrderPlayer = 20;
        public const int OrderProjectile = 30;
        public const int OrderEffect = 40;
        public const int OrderText = 50;

        public static void BuildAll(GameConfig config, Dictionary<string, Sprite> sprites)
        {
            AkimDataSeeder.EnsureFolder(PrefabRoot);
            AkimDataSeeder.EnsureFolder(PrefabRoot + "/Actors");
            AkimDataSeeder.EnsureFolder(PrefabRoot + "/Projectiles");
            AkimDataSeeder.EnsureFolder(PrefabRoot + "/Pickups");
            AkimDataSeeder.EnsureFolder(PrefabRoot + "/VFX");

            config.playerPrefab = BuildPlayer(sprites, config);
            config.enemyPrefab = BuildEnemy();
            config.projectilePrefab = BuildProjectile(sprites);
            config.orbitBladePrefab = BuildOrbitBlade(sprites);
            config.xpGemPrefab = BuildPickup("XpGem", sprites, "pick_xp", AkimPalette.Xp, 0.30f);
            config.goldCoinPrefab = BuildPickup("GoldCoin", sprites, "pick_gold", AkimPalette.Gold, 0.28f);
            config.damageTextPrefab = BuildDamageText();
            // vurusta birkac hizli kivilcim; olumde dagilan isik zerreleri
            // Boyutlar genis kameraya gore: eski degerler yeni gorus alaninda
            // birkac piksele denk geliyordu.
            config.hitSparkPrefab = BuildOneShot("HitSpark", sprites, "fx_carpma", 0.55f, 1.7f, 0.2f,
                particleCount: 7, particleSpeed: 5.5f, particleSize: 0.17f);
            config.deathBurstPrefab = BuildOneShot("DeathBurst", sprites, "fx_ring", 0.4f, 2.3f, 0.4f,
                particleCount: 16, particleSpeed: 6.5f, particleSize: 0.22f);
            // cila: olumde parlak cekirdek flasi + seviye/kombo halkasi
            config.deathFlashPrefab = BuildOneShot("DeathFlash", sprites, "fx_dot", 0.35f, 1.5f, 0.14f);
            // ince halka (fx_pulse): fx_ring buyutulunce kalinlasip ekrani kapatiyordu
            config.levelPulsePrefab = BuildOneShot("LevelPulse", sprites, "fx_pulse", 0.3f, 5.5f, 0.5f,
                particleCount: 18, particleSpeed: 8f, particleSize: 0.16f);

            // --- Asama 2 ---
            config.chestPrefab = BuildChest(sprites);
            config.chainArcPrefab = BuildChainArc();
            config.beamPrefab = BuildBeam();
            config.minePrefab = BuildMine(sprites);
            config.singularityPrefab = BuildSingularity(sprites);
            config.dronePrefab = BuildDrone(sprites);
            config.hazardPrefab = BuildHazard(sprites);
            config.enemyProjectilePrefab = BuildEnemyProjectile(sprites);

            // --- Boss ---
            config.shockRingPrefab = BuildShockRing(sprites);
            config.bossArmPrefab = BuildBossArm();
            config.breakerBossPrefab = BuildBreakerBoss(sprites);
            config.choirBossPrefab = BuildBoss<ChoirBoss>("Boss_Koro", sprites, "boss_koro");
            config.queenBossPrefab = BuildBoss<QueenBoss>("Boss_Kralice", sprites, "boss_kralice");
            config.zeroBossPrefab = BuildBoss<ZeroBoss>("Boss_Sifir", sprites, "boss_sifir");

            // NOT: Silah/dusman verileri prefab referanslarina ihtiyac duydugu icin
            // prefab'lar ONCE uretilir, veri seeder'i SONRA calisir (bkz. AkimBootstrapper).
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------

        static GameObject BuildPlayer(Dictionary<string, Sprite> sprites, GameConfig config)
        {
            var root = new GameObject("Player");

            var craft = NewSpriteChild(root.transform, "Craft", Get(sprites, "craft_kivilcim"), OrderPlayer);
            var ring = NewSpriteChild(root.transform, "Ring", Get(sprites, "craft_halka_ring"), OrderPlayer - 1);
            ring.gameObject.SetActive(false);

            // Isik: Asama 3'te sprite materyalleri Sprite-Lit-Default'a gecince anlam kazanir
            var lightGo = new GameObject("PlayerLight");
            lightGo.transform.SetParent(root.transform, false);
            // Oyuncu arenanin tek gercek isik kaynagi. Siddeti 1'in USTUNDE tutuluyor
            // ki cevresindeki sprite'lar HDR'a cikip bloom esigini assin — "parlama"
            // hissi buradan geliyor. Arena karardikca bu ada daha belirgin olur.
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = AkimPalette.PlayerLight;
            light.intensity = 2.4f;
            light.pointLightInnerRadius = 1.6f;
            light.pointLightOuterRadius = 9.5f;
            light.falloffIntensity = 0.65f;

            // SIRA ONEMLI: PlayerController'da [RequireComponent(typeof(PlayerHealth))] var.
            // Once Controller eklenirse Unity ikinci bir PlayerHealth yaratir ve
            // GetComponent<PlayerHealth>() yanlis ornegi dondurur (flashTarget bos kalir).
            var health = root.AddComponent<PlayerHealth>();
            var controller = root.AddComponent<PlayerController>();
            if (root.GetComponent<WeaponInventory>() == null) root.AddComponent<WeaponInventory>();

            controller.craftRenderer = craft;
            controller.ringTransform = ring.transform;
            health.flashTarget = craft;

            // MOTOR: arac kipirdayinca arkasinda yumusak bir isik izi, burnunun
            // tersinde surekli bir motor parlamasi. Arac donunce iz de doner.
            var glow = NewSpriteChild(craft.transform, "EngineGlow",
                AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/fx_dot.png"), OrderPlayer - 1);
            glow.transform.localPosition = new Vector3(0f, -0.46f, 0f);
            glow.transform.localScale = new Vector3(0.55f, 0.75f, 1f);
            glow.color = new Color(0.45f, 1f, 0.78f, 0.6f);

            var pShadow = NewSpriteChild(root.transform, "Shadow",
                AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/fx_dot.png"), OrderEnemy - 2);
            pShadow.color = new Color(0f, 0f, 0.02f, 0.5f);
            pShadow.transform.localPosition = new Vector3(0.14f, -0.22f, 0f);
            pShadow.transform.localScale = new Vector3(1.0f, 0.8f, 1f);

            var trailGo = new GameObject("EngineTrail");
            trailGo.transform.SetParent(craft.transform, false);
            trailGo.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.minVertexDistance = 0.04f;
            trail.widthMultiplier = 0.34f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.material = TexturedLineMaterial("TrailSoft", "Assets/_Project/Art/Generated/Fx/fx_beam_soft.png");
            trail.textureMode = LineTextureMode.Stretch;
            trail.sortingOrder = OrderPlayer - 2;
            trail.numCapVertices = 4;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(new Color(0.75f, 1f, 0.9f), 0f), new GradientColorKey(AkimPalette.PlayerLight, 0.4f), new GradientColorKey(AkimPalette.Xp, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = tg;

            return SavePrefab(root, PrefabRoot + "/Actors/Player.prefab");
        }

        static GameObject BuildEnemy()
        {
            var root = new GameObject("Enemy");
            // golge: zeminin ustunde suzuluyormus derinligi (tum dusmanlar ayni katmanda)
            var shadow = NewSpriteChild(root.transform, "Shadow",
                AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/fx_dot.png"), OrderEnemy - 2);
            shadow.color = new Color(0f, 0f, 0.02f, 0.55f);
            shadow.transform.localPosition = new Vector3(0.1f, -0.16f, 0f);
            var sr = NewSpriteChild(root.transform, "Sprite", null, OrderEnemy);

            var enemy = root.AddComponent<EnemyBase>();
            enemy.spriteRenderer = sr;
            enemy.shadow = shadow;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Actors/Enemy.prefab");
        }

        static GameObject BuildProjectile(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("Projectile_Bolt");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "proj_bolt"), OrderProjectile);

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(root.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.widthMultiplier = 0.44f;
            trail.minVertexDistance = 0.05f;
            trail.numCapVertices = 4;
            trail.sortingOrder = OrderProjectile - 1;
            trail.material = DefaultSpriteMaterial();

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(AkimPalette.Bullet, 0f),
                    new GradientColorKey(AkimPalette.Hex("#FF8A3C"), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;

            var projectile = root.AddComponent<Projectile>();
            projectile.spriteRenderer = sr;
            projectile.trail = trail;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Projectiles/Projectile_Bolt.prefab");
        }

        static GameObject BuildOrbitBlade(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("OrbitBlade");
            NewSpriteChild(root.transform, "Sprite", Get(sprites, "proj_blade"), OrderProjectile);
            return SavePrefab(root, PrefabRoot + "/Projectiles/OrbitBlade.prefab");
        }

        static GameObject BuildPickup(string name, Dictionary<string, Sprite> sprites,
                                      string spriteKey, Color lightColor, float size)
        {
            var root = new GameObject(name);
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, spriteKey), OrderPickup);
            sr.transform.localScale = Vector3.one * size;

            var pickup = root.AddComponent<Pickup>();
            pickup.spriteRenderer = sr;

            // hale: kristal karanlik zeminde "isik" gibi dursun
            var halo = NewSpriteChild(root.transform, "Halo",
                AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/fx_dot.png"), OrderPickup - 1);
            halo.transform.localScale = Vector3.one * size * 2.2f;
            halo.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0.3f);
            pickup.halo = halo;

            // miknatisa yakalaninca kisa bir iz birakir
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.14f;
            trail.minVertexDistance = 0.03f;
            trail.widthMultiplier = size * 0.55f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.material = TexturedLineMaterial("TrailSoft", "Assets/_Project/Art/Generated/Fx/fx_beam_soft.png");
            trail.sortingOrder = OrderPickup - 1;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(lightColor, 1f) },
                      new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            pickup.trail = trail;

            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Pickups/" + name + ".prefab");
        }

        static GameObject BuildDamageText()
        {
            var root = new GameObject("DamageText");
            var textGo = new GameObject("Label");
            textGo.transform.SetParent(root.transform, false);

            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.text = "0";
            tmp.fontSize = 4.4f;
            if (AkimFonts.Ui != null) tmp.font = AkimFonts.Ui;
            // koyu kontur: sayi parlak efektlerin ustunde de okunur
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(4, 8, 18, 255);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1.2f);

            var renderer = textGo.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder = OrderText;
            }

            var damageText = root.AddComponent<DamageText>();
            damageText.label = tmp;
            damageText.normalColor = Color.white;
            damageText.critColor = AkimPalette.Gold;
            damageText.normalSize = 3.2f;
            damageText.critSize = 5.4f;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/VFX/DamageText.prefab");
        }

        static GameObject BuildOneShot(string name, Dictionary<string, Sprite> sprites, string spriteKey,
                                       float startScale, float endScale, float duration,
                                       int particleCount = 0, float particleSpeed = 0f, float particleSize = 0f)
        {
            var root = new GameObject(name);
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, spriteKey), OrderEffect);

            var fx = root.AddComponent<OneShotEffect>();
            fx.spriteRenderer = sr;
            fx.startScale = startScale;
            fx.endScale = endScale;
            fx.duration = duration;

            if (particleCount > 0)
                fx.particles = BuildBurstParticles(root.transform, particleCount, particleSpeed, particleSize, duration);

            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/VFX/" + name + ".prefab");
        }

        /// <summary>
        /// "Isik zerreleri": olen dusmanin saldigi parcaciklar.
        /// Disa savrulup yavaslayarak soner — GDD'deki "yuttugu isigi geri birakir"
        /// fikrinin gorsel karsiligi.
        /// </summary>
        static ParticleSystem BuildBurstParticles(Transform parent, int count, float speed, float size, float life)
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(parent, false);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life * 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(8, count * 2);
            // seviye atlama paneli timeScale=0 iken de efektler akmali
            main.useUnscaledTime = true;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.12f;
            shape.radiusThickness = 1f;

            // disa savrulup yavaslar: "dagilip sonuyor" hissi
            var velocity = ps.limitVelocityOverLifetime;
            velocity.enabled = true;
            velocity.dampen = 0.35f;
            velocity.limit = new ParticleSystem.MinMaxCurve(speed * 0.25f);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var sizeCurve = new AnimationCurve();
            sizeCurve.AddKey(0f, 1f);
            sizeCurve.AddKey(0.35f, 0.85f);
            sizeCurve.AddKey(1f, 0f);
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = OrderEffect + 1;
            renderer.material = ParticleMaterial();
            renderer.alignment = ParticleSystemRenderSpace.View;

            return ps;
        }

        static Material particleMaterial;

        /// <summary>
        /// Parcacik materyali. Additive degil, normal alfa: koyu arenada additive
        /// cok cabuk beyaza doyuyor ve bloom'la birlesince okunaksiz oluyor.
        /// </summary>
        static Material ParticleMaterial()
        {
            const string path = "Assets/_Project/Art/Materials/Particle.mat";

            // Yumusak yuvarlak zerre dokusu. Dokusuz materyalde her parcacik
            // duz bir KARE olarak ciziliyordu.
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(AkimSpriteImporter.SpriteFolder + "/fx_dot.png");

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                if (dot != null && existing.mainTexture != dot)
                {
                    existing.mainTexture = dot;
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                }
                return existing;
            }

            AkimDataSeeder.EnsureFolder("Assets/_Project/Art/Materials");

            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            var material = new Material(shader) { name = "Particle" };
            if (dot != null) material.mainTexture = dot;
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            return material;
        }

        // ------------------------------------------------------------------
        // ASAMA 2 PREFAB'LARI
        // ------------------------------------------------------------------

        static GameObject BuildChest(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("Chest");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "pick_sandik"), OrderPickup + 1);
            sr.transform.localScale = Vector3.one * 0.7f;

            var pickup = root.AddComponent<Pickup>();
            pickup.spriteRenderer = sr;
            pickup.bobAmplitude = 0.12f;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Pickups/Chest.prefab");
        }

        static GameObject BuildChainArc()
        {
            var root = new GameObject("ChainArc");

            var line = root.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 0;
            line.widthMultiplier = 0.16f;
            line.numCapVertices = 2;
            line.textureMode = LineTextureMode.Stretch;
            line.sortingOrder = OrderEffect;
            line.material = DefaultSpriteMaterial();
            line.alignment = LineAlignment.View;

            root.AddComponent<ChainArcEffect>();
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/VFX/ChainArc.prefab");
        }

        /// <summary>
        /// FENER isini: katmanli gorunum (BeamVisual). Eskisi tek duz serit idi.
        /// Dokular: tools/art/gen_fx_textures.py (enine yumusak profil).
        /// </summary>
        static GameObject BuildBeam()
        {
            var root = new GameObject("Beam");
            var visual = root.AddComponent<BeamVisual>();

            var softMat = TexturedLineMaterial("BeamSoft", "Assets/_Project/Art/Generated/Fx/fx_beam_soft.png");
            var coreMat = TexturedLineMaterial("BeamCore", "Assets/_Project/Art/Generated/Fx/fx_beam_core.png");

            visual.glow = NewBeamLine(root.transform, "Glow", softMat, OrderProjectile - 1);
            visual.core = NewBeamLine(root.transform, "Core", coreMat, OrderProjectile + 1);
            visual.arc = NewBeamLine(root.transform, "Arc", coreMat, OrderProjectile + 2);

            var dot = AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/fx_dot.png");
            var ring = AssetDatabase.LoadAssetAtPath<Sprite>($"{AkimSpriteImporter.SpriteFolder}/fx_ring.png");

            visual.muzzle = NewSpriteChild(root.transform, "Muzzle", dot, OrderProjectile + 3);
            visual.tip = NewSpriteChild(root.transform, "Tip", ring != null ? ring : dot, OrderProjectile + 3);

            return SavePrefab(root, PrefabRoot + "/Projectiles/Beam.prefab");
        }

        static LineRenderer NewBeamLine(Transform parent, string name, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 6;
            line.textureMode = LineTextureMode.Stretch;
            line.alignment = LineAlignment.View;
            line.sortingOrder = order;
            line.material = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        static Material TexturedLineMaterial(string name, string texturePath)
        {
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            AkimDataSeeder.EnsureFolder("Assets/_Project/Art/Materials");

            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Default || importer.wrapMode != TextureWrapMode.Clamp))
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) Debug.LogError($"[AKIM] Isin dokusu yok: {texturePath} (python tools/art/gen_fx_textures.py)");

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Sprites/Default");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = tex;
            EditorUtility.SetDirty(material);
            return material;
        }

        static GameObject BuildMine(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("LightMine");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "proj_mine"), OrderPickup + 1);
            sr.transform.localScale = Vector3.one * 0.55f;

            var mine = root.AddComponent<LightMine>();
            mine.spriteRenderer = sr;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Projectiles/LightMine.prefab");
        }

        static GameObject BuildSingularity(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("Singularity");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "wicon_tekillik"), OrderProjectile);

            var orb = root.AddComponent<Singularity>();
            orb.spriteRenderer = sr;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Projectiles/Singularity.prefab");
        }

        static GameObject BuildDrone(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("Drone");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "wicon_dron"), OrderPlayer - 1);
            sr.transform.localScale = Vector3.one * 0.5f;

            return SavePrefab(root, PrefabRoot + "/Actors/Drone.prefab");
        }

        static GameObject BuildHazard(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("HazardArea");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "fx_ring"), OrderPickup - 1);

            var hazard = root.AddComponent<HazardArea>();
            hazard.spriteRenderer = sr;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/VFX/HazardArea.prefab");
        }

        static GameObject BuildEnemyProjectile(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("EnemyProjectile");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "proj_asit"), OrderProjectile);

            var projectile = root.AddComponent<Projectile>();
            projectile.spriteRenderer = sr;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/Projectiles/EnemyProjectile.prefab");
        }

        // ------------------------------------------------------------------
        // BOSS
        // ------------------------------------------------------------------

        static GameObject BuildShockRing(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("ShockRing");
            var sr = NewSpriteChild(root.transform, "Ring", Get(sprites, "fx_ring"), OrderEffect - 1);

            var ring = root.AddComponent<ShockRing>();
            ring.spriteRenderer = sr;
            root.AddComponent<PooledObject>();

            return SavePrefab(root, PrefabRoot + "/VFX/ShockRing.prefab");
        }

        static GameObject BuildBossArm()
        {
            var root = new GameObject("BossArm");

            var line = root.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = 0.42f;
            line.numCapVertices = 4;
            line.sortingOrder = OrderProjectile;
            line.material = DefaultSpriteMaterial();
            line.alignment = LineAlignment.View;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(AkimPalette.Boss, 0.35f),
                    new GradientColorKey(AkimPalette.EnemyDanger, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.4f, 1f)
                });
            line.colorGradient = gradient;

            return SavePrefab(root, PrefabRoot + "/VFX/BossArm.prefab");
        }

        static GameObject BuildBreakerBoss(Dictionary<string, Sprite> sprites)
        {
            var root = new GameObject("Boss_Salter");
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, "boss_salter"), OrderEnemy + 5);

            var boss = root.AddComponent<BreakerBoss>();
            boss.spriteRenderer = sr;
            boss.armCount = 4;

            return SavePrefab(root, PrefabRoot + "/Actors/Boss_Salter.prefab");
        }

        /// <summary>Tek bir boss prefab'i: sprite + verilen BossBase turevi.</summary>
        static GameObject BuildBoss<T>(string name, Dictionary<string, Sprite> sprites, string spriteKey)
            where T : BossBase
        {
            var root = new GameObject(name);
            var sr = NewSpriteChild(root.transform, "Sprite", Get(sprites, spriteKey), OrderEnemy + 5);

            var boss = root.AddComponent<T>();
            boss.spriteRenderer = sr;

            return SavePrefab(root, PrefabRoot + "/Actors/" + name + ".prefab");
        }

        // ------------------------------------------------------------------

        static SpriteRenderer NewSpriteChild(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>
        /// Iz (trail) icin materyal. DIKKAT: new Material(...) ile uretilip asset olarak
        /// KAYDEDILMEZSE prefab'a yazilan referans bos kalir ve iz macenta gorunur.
        /// Bu yuzden materyal projeye gercek bir asset olarak yazilir.
        /// </summary>
        static Material DefaultSpriteMaterial()
        {
            const string path = "Assets/_Project/Art/Materials/SpriteTrail.mat";

            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            AkimDataSeeder.EnsureFolder("Assets/_Project/Art/Materials");

            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("[AKIM] Iz materyali icin shader bulunamadi.");
                return null;
            }

            var material = new Material(shader) { name = "SpriteTrail" };
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            return material;
        }

        static Sprite Get(Dictionary<string, Sprite> sprites, string key)
        {
            return sprites != null && sprites.TryGetValue(key, out var s) ? s : null;
        }

        static GameObject SavePrefab(GameObject instance, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }
    }
}
