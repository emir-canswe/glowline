using System.Collections.Generic;
using System.Text;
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
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Akim.EditorTools
{
    /// <summary>
    /// Kurulumdan sonra "gercekten calisir durumda mi" kontrolu.
    /// Sahneyi acar, bagli olmasi gereken her referansi tek tek dogrular ve rapor basar.
    /// Batch modda da calisir:  -executeMethod Akim.EditorTools.AkimVerify.Verify
    /// </summary>
    public static class AkimVerify
    {
        static List<string> errors;
        static List<string> warnings;
        static int checks;

        [MenuItem("Tools/AKIM/Kurulumu Dogrula", false, 40)]
        public static void Verify()
        {
            errors = new List<string>();
            warnings = new List<string>();
            checks = 0;

            VerifyFonts();
            VerifyConfig();
            VerifyScene();
            VerifyMenuScene();

            var sb = new StringBuilder();
            sb.AppendLine($"[AKIM] DOGRULAMA: {checks} kontrol, {errors.Count} hata, {warnings.Count} uyari");

            foreach (var w in warnings) sb.AppendLine("  UYARI: " + w);
            foreach (var e in errors) sb.AppendLine("  HATA : " + e);

            if (errors.Count == 0)
                sb.AppendLine("  Sonuc: KURULUM SAGLAM - sahne acilip oynanabilir.");
            else
                sb.AppendLine("  Sonuc: EKSIK VAR - yukaridaki hatalar giderilmeli.");

            if (errors.Count > 0) Debug.LogError(sb.ToString());
            else Debug.Log(sb.ToString());

            // Komut satirindan calisirken hata varsa SIFIRDAN FARKLI cik:
            // "tam tur" betigi dogrulama basarisizken testlere ve APK'ya
            // devam ediyordu, cunku cikis kodu hep 0'di.
            if (Application.isBatchMode && errors.Count > 0) EditorApplication.Exit(3);
        }

        /// <summary>
        /// Yazi tipi kontrolu. TMP kaynaklari yoksa oyun HATA VERMEDEN butun
        /// yazilari gizler — HUD, hasar sayilari, kartlar, menu. Sessiz ve olumcul.
        /// </summary>
        static void VerifyFonts()
        {
            bool hasResources = AkimBootstrapper.HasTextMeshProResources();
            Check(hasResources,
                "TextMeshPro kaynaklari yok — oyundaki BUTUN yazilar gorunmez olur. " +
                "'Window > TextMeshPro > Import TMP Essential Resources' calistir.");

            if (!hasResources) return;

            Check(TMPro.TMP_Settings.defaultFontAsset != null,
                "TMP varsayilan font asset'i atanmamis — yazilar bos gorunur");

            // Oyunun kendi yazi tipleri. Asil kontrol TURKCE KAPSAM: ilk secilen
            // baslik fontunda (Orbitron) G, I ve S'nin Turkce halleri yoktu ve
            // bunu kurulum logundaki tek satirlik uyaridan baska hicbir sey
            // soylemiyordu. Artik eksik harf dogrulamayi dusurur.
            const string turkish = "ÇĞİÖŞÜçğıöşü";

            CheckFont(AkimFonts.Display, "BASLIK", turkish);
            CheckFont(AkimFonts.Ui, "ARAYUZ", turkish);
            CheckFont(AkimFonts.Body, "GOVDE", turkish);
        }

        static void CheckFont(TMPro.TMP_FontAsset font, string label, string required)
        {
            if (!Check(font != null, $"{label} yazi tipi varligi yok (Tools > AKIM > Yazi Tiplerini Kur)")) return;

            Check(font.material != null, $"{label} yazi tipinin materyali yok — yazilar macenta cikar");
            Check(font.atlasTextures != null && font.atlasTextures.Length > 0 && font.atlasTextures[0] != null,
                $"{label} yazi tipinin atlas dokusu yok");

            // tryAddCharacter: true -> "su an atlasta basili mi" degil, "font bu
            // harfi URETEBILIYOR mu" diye sorar. Dinamik yazi tiplerinin atlasi
            // editor kapaninca temizlendigi icin ilk soru her zaman "hayir" der.
            bool complete = font.HasCharacters(required, out uint[] missing, false, true);
            string list = "";
            if (missing != null)
                foreach (uint code in missing) list += (char)code;

            Check(complete, $"{label} yazi tipi su Turkce harfleri uretemiyor: {list}");
        }

        /// <summary>Sonucu dondurur ki cagiran, basarisiz kontrolden sonra devam etmeyi secebilsin.</summary>
        static bool Check(bool condition, string message)
        {
            checks++;
            if (!condition) errors.Add(message);
            return condition;
        }

        static void Warn(bool condition, string message)
        {
            checks++;
            if (!condition) warnings.Add(message);
        }

        // ------------------------------------------------------------------

        static void VerifyConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(AkimDataSeeder.DataRoot + "/GameConfig.asset");
            Check(config != null, "GameConfig.asset bulunamadi");
            if (config == null) return;

            Check(config.playerPrefab != null, "GameConfig.playerPrefab bos");
            Check(config.enemyPrefab != null, "GameConfig.enemyPrefab bos");
            Check(config.projectilePrefab != null, "GameConfig.projectilePrefab bos");
            Check(config.xpGemPrefab != null, "GameConfig.xpGemPrefab bos");
            Check(config.goldCoinPrefab != null, "GameConfig.goldCoinPrefab bos");
            Check(config.damageTextPrefab != null, "GameConfig.damageTextPrefab bos");
            Check(config.hitSparkPrefab != null, "GameConfig.hitSparkPrefab bos");
            Check(config.deathBurstPrefab != null, "GameConfig.deathBurstPrefab bos");
            Check(config.orbitBladePrefab != null, "GameConfig.orbitBladePrefab bos");

            Check(config.characters.Count >= 4, $"Karakter sayisi {config.characters.Count}, 4 bekleniyordu");
            foreach (var c in config.characters)
            {
                Check(c != null, "Karakter listesinde bos kayit var");
                if (c == null) continue;
                Check(c.craftSprite != null, $"Karakter '{c.displayName}' sprite'i yok");
                Check(c.startingWeapon != null, $"Karakter '{c.displayName}' baslangic silahi yok");
            }

            Check(config.spawnTable.Count >= 3, $"Spawn tablosunda {config.spawnTable.Count} kayit var, 3 bekleniyordu");
            foreach (var e in config.spawnTable)
            {
                Check(e != null && e.enemy != null, "Spawn tablosunda bos dusman kaydi var");
                if (e?.enemy == null) continue;
                Check(e.enemy.sprite != null, $"Dusman '{e.enemy.displayName}' sprite'i yok");
            }

            Check(config.upgrades.Count >= 12, $"Yukseltme havuzunda {config.upgrades.Count} kart var, en az 12 bekleniyordu");

            int noIcon = 0;
            bool hasWeaponLevel = false;
            foreach (var u in config.upgrades)
            {
                if (u == null) { errors.Add("Yukseltme havuzunda bos kayit var"); continue; }
                if (u.icon == null) noIcon++;
                if (u.kind == UpgradeKind.WeaponLevel) hasWeaponLevel = true;
                if (u.kind == UpgradeKind.WeaponLevel || u.kind == UpgradeKind.WeaponUnlock)
                    Check(u.weapon != null, $"Yukseltme '{u.title}' silah referansi bos");
            }
            Check(hasWeaponLevel, "Havuzda hic 'silah seviyesi' karti yok - build hissi olusmaz");
            Warn(noIcon == 0, $"{noIcon} yukseltme kartinin ikonu yok");

            // silahlarin mermi/bicak prefab'lari bagli mi
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponData>(AkimDataSeeder.DataRoot + "/Weapons/WeaponData_Kivilcim.asset");
            Check(pistol != null && pistol.projectilePrefab != null, "Kivilcim Tabancasi'nin mermi prefab'i bagli degil");
            var orbit = AssetDatabase.LoadAssetAtPath<WeaponData>(AkimDataSeeder.DataRoot + "/Weapons/WeaponData_Yorunge.asset");
            Check(orbit != null && orbit.orbitPrefab != null, "Yorunge Bicaklari'nin bicak prefab'i bagli degil");

            // prefab bilesenleri
            VerifyPrefab(config.playerPrefab, typeof(PlayerController), typeof(PlayerHealth), typeof(WeaponInventory));
            VerifyPrefab(config.enemyPrefab, typeof(EnemyBase), typeof(PooledObject));
            VerifyPrefab(config.projectilePrefab, typeof(Projectile), typeof(PooledObject));
            VerifyPrefab(config.xpGemPrefab, typeof(Pickup), typeof(PooledObject));
            VerifyPrefab(config.damageTextPrefab, typeof(DamageText), typeof(PooledObject));
            VerifyPrefab(config.hitSparkPrefab, typeof(OneShotEffect), typeof(PooledObject));

            // Asama 3: efektlerde gercek partikul sistemi olmali
            if (config.deathBurstPrefab != null)
            {
                var fx = config.deathBurstPrefab.GetComponent<OneShotEffect>();
                Check(fx != null && fx.particles != null,
                    "DeathBurst prefab'inda partikul sistemi yok - olum sadece sprite olarak gorunur");
            }
            if (config.hitSparkPrefab != null)
            {
                var fx = config.hitSparkPrefab.GetComponent<OneShotEffect>();
                Check(fx != null && fx.particles != null, "HitSpark prefab'inda partikul sistemi yok");
            }

            // oyuncu prefab'inin ic referanslari
            if (config.playerPrefab != null)
            {
                var pc = config.playerPrefab.GetComponent<PlayerController>();
                Check(pc != null && pc.craftRenderer != null, "Player prefab: craftRenderer bagli degil");
                var ph = config.playerPrefab.GetComponent<PlayerHealth>();
                Check(ph != null && ph.flashTarget != null, "Player prefab: flashTarget bagli degil");
            }

            // XP egrisi mantikli mi
            Check(config.XpToNext(1) > 0 && config.XpToNext(1) < 30, $"Ilk seviye XP esigi beklenmedik: {config.XpToNext(1)}");
            Check(config.XpToNext(20) > config.XpToNext(1), "XP egrisi artmiyor");

            VerifyPhase2(config);
        }

        /// <summary>Asama 2: 10 silah, 10 dusman, 10 evrim ve destek prefab'lari.</summary>
        static void VerifyPhase2(GameConfig config)
        {
            // --- destek prefab'lari ---
            Check(config.chestPrefab != null, "GameConfig.chestPrefab bos (elit sandigi dusmez)");
            Check(config.chainArcPrefab != null, "GameConfig.chainArcPrefab bos (zincir gorseli olmaz)");
            Check(config.beamPrefab != null, "GameConfig.beamPrefab bos");
            Check(config.musicGame != null, "Oyun muzigi bagli degil (tools/audio/gen_music.py)");
            Check(config.musicMenu != null, "Menu muzigi bagli degil");
            Check(config.musicBoss != null, "Boss muzigi bagli degil");
            Check(config.levelPulsePrefab != null, "Seviye halkasi prefab'i yok");
            Check(config.deathFlashPrefab != null, "Olum flasi prefab'i yok");
            if (config.audioBank != null)
                foreach (var e in config.audioBank.entries)
                    if (e != null && e.id != Akim.Audio.SfxId.None)
                        Check(e.clips != null && e.clips.Length > 0 && e.clips[0] != null, $"Ses yok: {e.id}");
            Check(config.minePrefab != null, "GameConfig.minePrefab bos");
            Check(config.singularityPrefab != null, "GameConfig.singularityPrefab bos");
            Check(config.dronePrefab != null, "GameConfig.dronePrefab bos");
            Check(config.hazardPrefab != null, "GameConfig.hazardPrefab bos");
            Check(config.enemyProjectilePrefab != null, "GameConfig.enemyProjectilePrefab bos (Tukuruk ates edemez)");

            VerifyPrefab(config.chestPrefab, typeof(Pickup), typeof(PooledObject));
            VerifyPrefab(config.minePrefab, typeof(LightMine), typeof(PooledObject));
            VerifyPrefab(config.singularityPrefab, typeof(Singularity), typeof(PooledObject));
            VerifyPrefab(config.hazardPrefab, typeof(HazardArea), typeof(PooledObject));
            VerifyPrefab(config.chainArcPrefab, typeof(ChainArcEffect), typeof(PooledObject));
            VerifyPrefab(config.enemyProjectilePrefab, typeof(Projectile), typeof(PooledObject));

            // --- 10 taban silah: her biri kendi kipine gereken prefab'i tasimali ---
            string[] baseWeapons = { "Kivilcim", "Yorunge", "Zincir", "Nabiz", "Dron",
                                     "Fener", "Mayin", "Kirik", "Tekillik", "Yanki" };
            int weaponsFound = 0;
            var kindsSeen = new HashSet<WeaponKind>();

            foreach (var name in baseWeapons)
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(
                    $"{AkimDataSeeder.DataRoot}/Weapons/WeaponData_{name}.asset");

                Check(weapon != null, $"Silah bulunamadi: WeaponData_{name}");
                if (weapon == null) continue;

                weaponsFound++;
                kindsSeen.Add(weapon.kind);
                Check(weapon.icon != null, $"Silah '{weapon.displayName}' ikonu yok");
                Check(weapon.damage > 0f, $"Silah '{weapon.displayName}' hasari sifir");
                CheckWeaponWiring(weapon);
            }

            Check(weaponsFound == 10, $"{weaponsFound}/10 taban silah bulundu");
            Check(kindsSeen.Count == 10, $"{kindsSeen.Count}/10 farkli silah arketipi var — tasarim '10 ayri arketip' diyor");

            // --- 13 dusman ---
            string[] enemyNames = { "Kuf", "Tirmik", "Mitoz", "Tukuruk", "Zirh",
                                    "Suluk", "Kulucka", "Karanti", "Yansima", "Pasdevi",
                                    "Nisanci", "Yelpaze", "Ari" };
            int enemiesFound = 0;

            foreach (var name in enemyNames)
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyData>(
                    $"{AkimDataSeeder.DataRoot}/Enemies/EnemyData_{name}.asset");

                Check(enemy != null, $"Dusman bulunamadi: EnemyData_{name}");
                if (enemy == null) continue;

                enemiesFound++;
                Check(enemy.sprite != null, $"Dusman '{enemy.displayName}' sprite'i yok");
                Check(enemy.maxHealth > 0f, $"Dusman '{enemy.displayName}' cani sifir");

                if (enemy.behaviour == EnemyBehaviour.Ranged)
                    Check(enemy.projectilePrefab != null, $"'{enemy.displayName}' menzilli ama mermisi yok");

                if (enemy.behaviour == EnemyBehaviour.Nest)
                    Check(enemy.spawnEnemy != null, $"'{enemy.displayName}' yuva ama doguracagi dusman yok");
            }

            Check(enemiesFound == enemyNames.Length, $"{enemiesFound}/{enemyNames.Length} dusman bulundu");

            // --- evrimler ---
            int evolutions = 0;
            foreach (var up in config.upgrades)
            {
                if (up == null || !up.isEvolution) continue;
                evolutions++;

                Check(up.weapon != null, $"Evrim '{up.title}' hedef silahi yok");
                Check(up.requiresWeapon != null, $"Evrim '{up.title}' taban silahi yok");
                Check(up.requiresUpgrade != null, $"Evrim '{up.title}' gerekli pasifi yok");

                if (up.requiresUpgrade != null)
                {
                    Check(up.requiresUpgradeStacks <= up.requiresUpgrade.maxStacks,
                        $"Evrim '{up.title}' {up.requiresUpgrade.title} x{up.requiresUpgradeStacks} istiyor " +
                        $"ama o kart en fazla {up.requiresUpgrade.maxStacks} kez alinabiliyor — ULASILAMAZ");
                }

                if (up.weapon != null && up.requiresWeapon != null)
                    Check(up.weapon != up.requiresWeapon, $"Evrim '{up.title}' kendine evriliyor");
            }

            Check(evolutions == 10, $"{evolutions}/10 evrim karti bulundu");

            VerifyBosses(config);
            VerifyMeta(config);
            VerifyCampaign(config);
            VerifyRelics(config);
        }

        /// <summary>SEFER: 24 seviye, kesintisiz kilit zinciri, ulasilabilir yildiz hedefleri.</summary>
        /// <summary>
        /// Kalinti kontrolleri. Asil derdi su: HER kalintinin gercek bir bedeli
        /// olmali. Bedelsiz kalinti sadece bir yukseltme kartidir ve sistemin
        /// butun anlamini bosa dusurur — bu yuzden burada sertce aranir.
        /// </summary>
        static void VerifyRelics(GameConfig config)
        {
            Check(config.relics != null && config.relics.Count >= 8,
                $"{(config.relics?.Count ?? 0)} kalinti tanimli (en az 8)");
            if (config.relics == null) return;

            var seen = new HashSet<string>();

            foreach (var relic in config.relics)
            {
                if (!Check(relic != null, "Kalinti listesinde bos kayit yok")) continue;

                string tag = string.IsNullOrEmpty(relic.displayName) ? relic.name : relic.displayName;

                Check(!string.IsNullOrEmpty(relic.id), $"{tag}: kimlik dolu");
                Check(seen.Add(relic.id), $"{tag}: kimlik benzersiz ({relic.id})");
                Check(!string.IsNullOrEmpty(relic.displayName), $"{tag}: adi var");
                Check(relic.icon != null, $"{tag}: ikonu var");
                Check(!string.IsNullOrEmpty(relic.boonText), $"{tag}: armagan metni var");
                Check(!string.IsNullOrEmpty(relic.costText), $"{tag}: bedel metni var");

                bool hasBoon = false;
                bool hasCost = false;

                foreach (var mod in relic.mods)
                {
                    if (mod.flat > 0f || mod.mult > 0f) hasBoon = true;
                    if (mod.flat < 0f || mod.mult < 0f) hasCost = true;
                }

                if (relic.blockCharges > 0) hasBoon = true;
                if (relic.healEveryKills > 0 && relic.healAmount > 0f) hasBoon = true;

                if (relic.lightRadiusMultiplier < 1f) hasCost = true;
                if (relic.damageTakenMultiplier > 1f) hasCost = true;
                if (relic.healthDrainPerSecond > 0f) hasCost = true;
                if (relic.disableRegen) hasCost = true;

                Check(hasBoon, $"{tag}: olculebilir bir armagani var");
                Check(hasCost, $"{tag}: olculebilir bir bedeli var");

                Check(relic.lightRadiusMultiplier > 0f, $"{tag}: isik carpani sifir degil");
                Check(relic.damageTakenMultiplier > 0f, $"{tag}: hasar carpani sifir degil");
            }

            Check(config.relicOfferMinutes != null && config.relicOfferMinutes.Count > 0,
                "Sonsuz modda kalinti teklif zamanlari tanimli");

            if (config.relicOfferMinutes != null)
            {
                for (int i = 1; i < config.relicOfferMinutes.Count; i++)
                {
                    Check(config.relicOfferMinutes[i] > config.relicOfferMinutes[i - 1],
                        $"Kalinti teklif zamanlari artan sirada ({i})");
                }
            }
        }

        static void VerifyCampaign(GameConfig config)
        {
            Check(config.levels != null && config.levels.Count == 24,
                $"{(config.levels?.Count ?? 0)}/24 sefer seviyesi tanimli");
            if (config.levels == null) return;

            var seenOrders = new HashSet<int>();
            var seenIds = new HashSet<string>();
            int bossLevels = 0;

            foreach (var level in config.levels)
            {
                Check(level != null, "Seviye listesinde bos kayit var");
                if (level == null) continue;

                Check(!string.IsNullOrEmpty(level.id), "Seviyenin id'si bos");
                Check(seenIds.Add(level.id), $"Seviye id tekrar ediyor: '{level.id}' — yildizlar birbirini ezer");
                Check(seenOrders.Add(level.order), $"Seviye sirasi tekrar ediyor: {level.order} — kilit zinciri kirilir");

                Check(level.order >= 1 && level.order <= 24, $"'{level.id}' sirasi araligin disinda: {level.order}");
                Check(level.duration > 20f, $"'{level.id}' suresi cok kisa: {level.duration}s");
                Check(level.spawnTable != null && level.spawnTable.Count > 0,
                    $"'{level.id}' dalga tablosu bos — hic dusman gelmez");

                if (level.spawnTable != null)
                {
                    foreach (var entry in level.spawnTable)
                        Check(entry != null && entry.enemy != null, $"'{level.id}' tablosunda bos dusman kaydi var");
                }

                Check(level.starKillTarget > 0, $"'{level.id}' oldurme hedefi sifir — ucuncu yildiz bedava");
                Check(level.starDamageLimit > 0f, $"'{level.id}' hasar siniri sifir — ikinci yildiz imkansiz");

                if (level.boss != null) bossLevels++;
            }

            // kilit zinciri: 1'den 24'e kesintisiz olmali
            for (int order = 1; order <= 24; order++)
                Check(seenOrders.Contains(order), $"Sefer zincirinde {order}. sira eksik — sonrasi hic acilmaz");

            Check(bossLevels == 4, $"{bossLevels}/4 seviyede boss var (her bolge sonunda bir tane olmali)");
        }

        /// <summary>Kalici ilerleme: dugumler, fiyatlar ve erisilebilirlik.</summary>
        static void VerifyMeta(GameConfig config)
        {
            Check(config.metaUpgrades != null && config.metaUpgrades.Count >= 8,
                $"{(config.metaUpgrades?.Count ?? 0)} meta yukseltme var, en az 8 bekleniyordu");
            if (config.metaUpgrades == null) return;

            var ids = new HashSet<string>();
            foreach (var up in config.metaUpgrades)
            {
                Check(up != null, "Meta listesinde bos kayit var");
                if (up == null) continue;

                Check(!string.IsNullOrEmpty(up.id), "Meta yukseltmenin id'si bos");
                Check(ids.Add(up.id), $"Meta id tekrar ediyor: '{up.id}' — kayit birbirini ezer");
                Check(up.icon != null, $"Meta '{up.title}' ikonu yok");
                Check(up.maxLevel > 0, $"Meta '{up.title}' maxLevel sifir");
                Check(up.baseCost > 0, $"Meta '{up.title}' fiyati sifir — bedava alinir");
                Check(!Mathf.Approximately(up.flatPerLevel, 0f) || !Mathf.Approximately(up.multPerLevel, 0f),
                    $"Meta '{up.title}' hicbir sey yapmiyor (flat ve mult sifir)");
            }
        }

        static void VerifyBosses(GameConfig config)
        {
            Check(config.breakerBossPrefab != null, "GameConfig.breakerBossPrefab bos");
            Check(config.shockRingPrefab != null, "GameConfig.shockRingPrefab bos");
            Check(config.bossArmPrefab != null, "GameConfig.bossArmPrefab bos");

            VerifyPrefab(config.shockRingPrefab, typeof(ShockRing), typeof(PooledObject));
            VerifyPrefab(config.breakerBossPrefab, typeof(BreakerBoss));
            VerifyPrefab(config.choirBossPrefab, typeof(ChoirBoss));
            VerifyPrefab(config.queenBossPrefab, typeof(QueenBoss));
            VerifyPrefab(config.zeroBossPrefab, typeof(ZeroBoss));

            Check(config.bosses != null && config.bosses.Count == 4,
                $"{(config.bosses?.Count ?? 0)}/4 boss tanimli (SALTER, KORO, SULUK KRALICE, SIFIR)");
            Check(config.choirBossPrefab != null, "GameConfig.choirBossPrefab bos");
            Check(config.queenBossPrefab != null, "GameConfig.queenBossPrefab bos");
            Check(config.zeroBossPrefab != null, "GameConfig.zeroBossPrefab bos");
            if (config.bosses == null) return;

            foreach (var boss in config.bosses)
            {
                Check(boss != null, "Boss listesinde bos kayit var");
                if (boss == null) continue;

                Check(boss.sprite != null, $"Boss '{boss.displayName}' sprite'i yok");
                Check(boss.prefab != null, $"Boss '{boss.displayName}' prefab'i yok");
                Check(boss.shockRingPrefab != null, $"Boss '{boss.displayName}' sok halkasi prefab'i yok");
                Check(boss.armPrefab != null, $"Boss '{boss.displayName}' kol prefab'i yok");
                Check(boss.summonEnemy != null, $"Boss '{boss.displayName}' caracagi dusman yok");
                Check(boss.maxHealth > 0f, $"Boss '{boss.displayName}' cani sifir");
                Check(boss.spawnMinute > 0f, $"Boss '{boss.displayName}' spawnMinute sifir — kosu basinda cikar");

                // saldiri fazlarinin hepsi sureye sahip olmali, yoksa dongu kilitlenir
                Check(boss.armSweepDuration > 0f, $"Boss '{boss.displayName}' kol fazi suresi sifir");
                Check(boss.ringPhaseDuration > 0f, $"Boss '{boss.displayName}' halka fazi suresi sifir");
                Check(boss.summonPhaseDuration > 0f, $"Boss '{boss.displayName}' cagirma fazi suresi sifir");
                Check(boss.ringInterval > 0f, $"Boss '{boss.displayName}' halka araligi sifir — sonsuz halka uretir");
            }
        }

        /// <summary>Her silah kipi kendi calismasi icin gereken prefab'i tasiyor mu?</summary>
        static void CheckWeaponWiring(WeaponData w)
        {
            switch (w.kind)
            {
                case WeaponKind.Projectile:
                case WeaponKind.Boomerang:
                    Check(w.projectilePrefab != null, $"'{w.displayName}' mermi prefab'i bagli degil");
                    break;
                case WeaponKind.Orbit:
                    Check(w.orbitPrefab != null, $"'{w.displayName}' bicak prefab'i bagli degil");
                    break;
                case WeaponKind.Chain:
                    Check(w.chainEffectPrefab != null, $"'{w.displayName}' zincir efekti bagli degil");
                    break;
                case WeaponKind.Drone:
                    Check(w.dronePrefab != null, $"'{w.displayName}' dron prefab'i bagli degil");
                    Check(w.projectilePrefab != null, $"'{w.displayName}' dron mermisi bagli degil");
                    break;
                case WeaponKind.Beam:
                    Check(w.beamPrefab != null, $"'{w.displayName}' isin prefab'i bagli degil");
                    break;
                case WeaponKind.Mine:
                    Check(w.minePrefab != null, $"'{w.displayName}' mayin prefab'i bagli degil");
                    break;
                case WeaponKind.Singularity:
                    Check(w.singularityPrefab != null, $"'{w.displayName}' tekillik prefab'i bagli degil");
                    break;
                case WeaponKind.Nova:
                case WeaponKind.Resonance:
                    Check(w.areaEffectPrefab != null, $"'{w.displayName}' alan efekti bagli degil");
                    break;
            }
        }

        static void VerifyPrefab(GameObject prefab, params System.Type[] required)
        {
            if (prefab == null) return;
            foreach (var t in required)
            {
                Check(prefab.GetComponent(t) != null, $"Prefab '{prefab.name}' uzerinde {t.Name} yok");
            }
        }

        // ------------------------------------------------------------------

        static void VerifyScene()
        {
            var scene = EditorSceneManager.OpenScene(AkimSceneBuilder.ScenePath, OpenSceneMode.Single);
            Check(scene.IsValid(), "02_Game sahnesi acilamadi");
            if (!scene.IsValid()) return;

            // sistemler
            Check(Object.FindFirstObjectByType<GameManager>() != null, "Sahnede GameManager yok");
            Check(Object.FindFirstObjectByType<PoolRegistry>() != null, "Sahnede PoolRegistry yok");
            Check(Object.FindFirstObjectByType<EnemyManager>() != null, "Sahnede EnemyManager yok");
            Check(Object.FindFirstObjectByType<ProjectileManager>() != null, "Sahnede ProjectileManager yok");
            Check(Object.FindFirstObjectByType<PickupManager>() != null, "Sahnede PickupManager yok");
            Check(Object.FindFirstObjectByType<WaveDirector>() != null, "Sahnede WaveDirector yok");
            Check(Object.FindFirstObjectByType<BossManager>() != null, "Sahnede BossManager yok");
            Check(Object.FindFirstObjectByType<Akim.Audio.AudioManager>() != null, "Sahnede AudioManager yok");
            Check(Object.FindFirstObjectByType<Haptics>(FindObjectsInactive.Include) != null, "Sahnede Haptics yok");

            var toast = Object.FindFirstObjectByType<ToastBanner>(FindObjectsInactive.Include);
            Check(toast != null, "Sahnede ToastBanner yok - rezonans bonusu sessizce acilir, oyuncu fark etmez");
            if (toast != null)
            {
                Check(toast.group != null, "ToastBanner: CanvasGroup bagli degil");
                Check(toast.titleLabel != null, "ToastBanner: baslik bagli degil");
                Check(toast.bodyLabel != null, "ToastBanner: govde bagli degil");
            }

            var director = Object.FindFirstObjectByType<LightDirector>();
            Check(director != null, "Sahnede LightDirector yok - 'karanlik isigi yer' mekanigi calismaz");
            if (director != null)
            {
                Check(director.globalLight != null, "LightDirector: global isik bagli degil");
                Check(director.minIntensity >= 0.3f,
                    $"LightDirector.minIntensity {director.minIntensity} - %30'un altinda arena okunamaz hale gelir");
                Check(director.maxIntensity > director.minIntensity, "LightDirector: max <= min");
            }
            Check(Object.FindFirstObjectByType<BossBanner>(FindObjectsInactive.Include) != null, "Sahnede BossBanner yok");
            Check(Object.FindFirstObjectByType<XpSystem>() != null, "Sahnede XpSystem yok");
            Check(Object.FindFirstObjectByType<UpgradePool>() != null, "Sahnede UpgradePool yok");
            Check(Object.FindFirstObjectByType<InputReader>() != null, "Sahnede InputReader yok");
            Check(Object.FindFirstObjectByType<HitStop>() != null, "Sahnede HitStop yok");
            Check(Object.FindFirstObjectByType<DamageTextSpawner>() != null, "Sahnede DamageTextSpawner yok");

            // MetaProgression DontDestroyOnLoad kullanir; sistemlerle ayni
            // nesnede olursa sahne gecisinde hepsini birlikte goturur.
            var metaComponent = Object.FindFirstObjectByType<Akim.Meta.MetaProgression>(FindObjectsInactive.Include);
            Check(metaComponent != null, "Sahnede MetaProgression yok");
            if (metaComponent != null)
            {
                Check(metaComponent.GetComponent<GameManager>() == null,
                    "MetaProgression, GameManager ile ayni GameObject uzerinde — sahne gecisinde butun sistemler silinir");
                Check(metaComponent.transform.parent == null,
                    "MetaProgression bir cocuk nesne — DontDestroyOnLoad calismaz");
            }

            var game = Object.FindFirstObjectByType<GameManager>();
            if (game != null)
            {
                Check(game.config != null, "GameManager.config atanmamis");
                Check(game.character != null, "GameManager.character atanmamis");
                Check(game.playerSpawnPoint != null, "GameManager.playerSpawnPoint atanmamis");
            }

            // kamera
            var cam = Camera.main;
            Check(cam != null, "Sahnede MainCamera etiketli kamera yok");
            if (cam != null)
            {
                Check(cam.orthographic, "Kamera ortografik degil");
                Check(cam.GetComponent<CameraFollow>() != null, "Kamerada CameraFollow yok");
                Check(cam.GetComponent<CameraShake>() != null, "Kamerada CameraShake yok");
            }

            // arayuz
            var joystick = Object.FindFirstObjectByType<FloatingJoystick>(FindObjectsInactive.Include);
            Check(joystick != null, "Sahnede FloatingJoystick yok");
            if (joystick != null)
            {
                Check(joystick.baseRing != null, "Joystick: baseRing bagli degil");
                Check(joystick.handle != null, "Joystick: handle bagli degil");
                Check(joystick.visual != null, "Joystick: visual (CanvasGroup) bagli degil");
            }

            var hud = Object.FindFirstObjectByType<HudController>(FindObjectsInactive.Include);
            Check(hud != null, "Sahnede HudController yok");
            if (hud != null)
            {
                Check(hud.healthFill != null, "HUD: healthFill bagli degil");
                Check(hud.xpFill != null, "HUD: xpFill bagli degil");
                Check(hud.timerLabel != null, "HUD: timerLabel bagli degil");
                Check(hud.levelLabel != null, "HUD: levelLabel bagli degil");
                Check(hud.killLabel != null, "HUD: killLabel bagli degil");
                Check(hud.goldLabel != null, "HUD: goldLabel bagli degil");
            }

            var panel = Object.FindFirstObjectByType<LevelUpPanel>(FindObjectsInactive.Include);
            Check(panel != null, "Sahnede LevelUpPanel yok");
            if (panel != null)
            {
                Check(panel.group != null, "LevelUpPanel: CanvasGroup bagli degil");
                Check(panel.headerLabel != null, "LevelUpPanel: headerLabel bagli degil");
                Check(panel.cards != null && panel.cards.Length == 3, "LevelUpPanel: 3 kart bagli degil");
                if (panel.cards != null)
                {
                    for (int i = 0; i < panel.cards.Length; i++)
                    {
                        var c = panel.cards[i];
                        Check(c != null, $"LevelUpPanel: {i}. kart bos");
                        if (c == null) continue;
                        Check(c.button != null, $"Kart {i}: button bagli degil");
                        Check(c.iconImage != null, $"Kart {i}: iconImage bagli degil");
                        Check(c.titleLabel != null, $"Kart {i}: titleLabel bagli degil");
                        Check(c.pips != null && c.pips.Length == 5, $"Kart {i}: 5 seviye noktasi bagli degil");
                    }
                }
            }

            var result = Object.FindFirstObjectByType<ResultPanel>(FindObjectsInactive.Include);
            Check(result != null, "Sahnede ResultPanel yok");
            if (result != null)
            {
                // GERCEK HATA buydu: panel kokü sahnede kapali birakilmisti.
                // Kapali nesnede OnEnable calismaz, panel RunEnded/RunWon
                // olaylarina abone olamaz ve olum/zafer ekrani ASLA acilmaz.
                Check(result.gameObject.activeInHierarchy,
                    "ResultPanel kapali — olaylara abone olamaz, sonuc ekrani hic acilmaz");
                Check(result.group != null && Mathf.Approximately(result.group.alpha, 0f),
                    "ResultPanel baslangicta gorunur olmamali (CanvasGroup alpha 0)");
                Check(result.nextButton != null, "ResultPanel: nextButton bagli degil");
                Check(result.stars != null && result.stars.Length == 3,
                    "ResultPanel: uc yildiz gorseli bagli degil");
                Check(result.starHint != null, "ResultPanel: starHint bagli degil");
                Check(result.restartButton != null, "ResultPanel: restartButton bagli degil");
                Check(result.timeValue != null, "ResultPanel: timeValue bagli degil");
            }

            var levelUpManager = Object.FindFirstObjectByType<LevelUpManager>(FindObjectsInactive.Include);
            Check(levelUpManager != null, "Sahnede LevelUpManager yok");
            Check(levelUpManager == null || levelUpManager.panel != null, "LevelUpManager.panel bagli degil");

            // gorsel katman
            Check(Object.FindFirstObjectByType<GridBackground>(FindObjectsInactive.Include) != null, "Sahnede GridBackground yok");
            var volume = Object.FindFirstObjectByType<Volume>(FindObjectsInactive.Include);
            Check(volume != null, "Sahnede post-process Volume yok");
            Check(volume == null || volume.sharedProfile != null, "Volume profili atanmamis");
            Check(volume == null || volume.sharedProfile == null || volume.sharedProfile.Has<Bloom>(), "Volume profilinde Bloom yok");

            Check(Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include) != null,
                "Sahnede EventSystem yok - arayuz dokunuslari calismaz");

            // boru hatti
            Check(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset,
                "Default Render Pipeline bir URP asset'i degil");
        }

        /// <summary>Menu sahnesi: paneller, butonlar ve kalici ilerleme bagli mi?</summary>
        static void VerifyMenuScene()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(AkimMenuSceneBuilder.ScenePath);
            Check(asset != null, "01_MainMenu sahnesi yok");
            if (asset == null) return;

            var scene = EditorSceneManager.OpenScene(AkimMenuSceneBuilder.ScenePath, OpenSceneMode.Single);
            Check(scene.IsValid(), "01_MainMenu acilamadi");
            if (!scene.IsValid()) return;

            var levelSelect = Object.FindFirstObjectByType<Akim.UI.LevelSelectPanel>(FindObjectsInactive.Include);
            if (levelSelect != null)
            {
                Check(levelSelect.slots != null && levelSelect.slots.Length == 24,
                    "Sefer haritasinda 24 kare bagli degil");
                Check(levelSelect.config != null, "Sefer haritasina GameConfig bagli degil");
                Check(levelSelect.hintLabel != null, "Sefer haritasinda ipucu satiri yok");

                if (levelSelect.slots != null)
                {
                    for (int i = 0; i < levelSelect.slots.Length; i++)
                    {
                        var slot = levelSelect.slots[i];
                        if (!Check(slot != null, $"Sefer karesi {i + 1} bos")) continue;

                        Check(slot.numberLabel != null, $"Sefer karesi {i + 1}: numara yazisi yok");
                        Check(slot.stars != null && slot.stars.Length == 3,
                            $"Sefer karesi {i + 1}: uc yildiz yok");
                        Check(slot.starOnSprite != null && slot.starOffSprite != null,
                            $"Sefer karesi {i + 1}: yildiz gorselleri bagli degil");
                        Check(slot.lockedOverlay != null, $"Sefer karesi {i + 1}: kilit katmani yok");
                    }
                }
            }

            var controller = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            Check(controller != null, "Menude MainMenuController yok");
            if (controller != null)
            {
                Check(controller.playButton != null, "Menu: OYNA butonu bagli degil");
                Check(controller.homePanel != null, "Menu: ana panel bagli degil");
                Check(controller.charactersPanel != null, "Menu: arac paneli bagli degil");
                Check(controller.corePanel != null, "Menu: Cekirdek Odasi paneli bagli degil");
                Check(controller.settingsPanel != null, "Menu: ayarlar paneli bagli degil");
                Check(controller.backButton != null, "Menu: geri butonu bagli degil");
                Check(controller.goldLabel != null, "Menu: altin yazisi bagli degil");
            }

            var characters = Object.FindFirstObjectByType<CharacterSelectPanel>(FindObjectsInactive.Include);
            Check(characters != null, "Menude CharacterSelectPanel yok");
            if (characters != null)
            {
                Check(characters.config != null, "Karakter paneli: GameConfig bagli degil");
                Check(characters.slots.Count >= 4, $"Karakter paneli {characters.slots.Count} slot, 4 bekleniyordu");
            }

            var core = Object.FindFirstObjectByType<MetaUpgradePanel>(FindObjectsInactive.Include);
            Check(core != null, "Menude MetaUpgradePanel yok");
            if (core != null)
            {
                Check(core.config != null, "Cekirdek Odasi: GameConfig bagli degil");
                Check(core.rowTemplate != null, "Cekirdek Odasi: satir sablonu bagli degil");
                Check(core.rowParent != null, "Cekirdek Odasi: liste kapsayicisi bagli degil");
            }

            var settings = Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
            Check(settings != null, "Menude SettingsPanel yok");
            if (settings != null)
            {
                Check(settings.volumeSlider != null, "Ayarlar: ses kaydiricisi bagli degil");
                Check(settings.resetButton != null, "Ayarlar: sifirlama butonu bagli degil");
            }

            Check(Object.FindFirstObjectByType<Akim.Meta.MetaProgression>(FindObjectsInactive.Include) != null,
                "Menude MetaProgression yok - altin ve kalici yukseltmeler calismaz");
            Check(Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include) != null,
                "Menude EventSystem yok - butonlar calismaz");

            // iki sahne de derlemeye dahil mi?
            bool gameInBuild = false, menuInBuild = false;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == AkimSceneBuilder.ScenePath) gameInBuild = true;
                if (s.path == AkimMenuSceneBuilder.ScenePath) menuInBuild = true;
            }
            Check(gameInBuild, "02_Game Build Settings'te yok");
            Check(menuInBuild, "01_MainMenu Build Settings'te yok");
        }
    }
}
