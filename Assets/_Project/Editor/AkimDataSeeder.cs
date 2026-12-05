using System.Collections.Generic;
using System.IO;
using Akim.Combat;
using Akim.Data;
using UnityEditor;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// Oyun icerigini ScriptableObject olarak uretir.
    ///
    /// Sira onemli: prefab'lar bu seeder'dan ONCE uretilir, cunku silah ve dusman
    /// verileri mermi/mayin/dron gibi prefab'lara referans tutar.
    /// </summary>
    public static class AkimDataSeeder
    {
        public const string DataRoot = "Assets/_Project/Data";

        public static GameConfig LoadOrCreateConfig()
        {
            EnsureFolder(DataRoot);
            return CreateOrLoad<GameConfig>(DataRoot + "/GameConfig.asset");
        }

        public static GameConfig Seed(Dictionary<string, Sprite> sprites, GameConfig config)
        {
            EnsureFolder(DataRoot);
            EnsureFolder(DataRoot + "/Characters");
            EnsureFolder(DataRoot + "/Weapons");
            EnsureFolder(DataRoot + "/Enemies");
            EnsureFolder(DataRoot + "/Upgrades");
            EnsureFolder(DataRoot + "/Relics");

            CleanupStaleAssets();

            var weapons = AkimWeaponSeeder.Seed(sprites, config);
            var enemies = AkimEnemySeeder.Seed(sprites, config);

            var characters = SeedCharacters(sprites, weapons);
            var upgrades = SeedUpgrades(sprites, weapons);

            config.characters = characters;
            config.upgrades = upgrades;
            config.bosses = SeedBosses(sprites, config, enemies);
            config.levels = AkimLevelSeeder.Seed(sprites, enemies, config.bosses);
            config.relics = AkimRelicSeeder.Seed(sprites);
            config.audioBank = SeedAudioBank();
            config.musicGame = LoadAudio("music_game", true);
            config.musicMenu = LoadAudio("music_menu", true);
            config.musicBoss = LoadAudio("music_boss", true);
            config.metaUpgrades = SeedMetaUpgrades(sprites);
            config.cardsPerLevelUp = 3;

            // Kalinti teklifi: ilk tekliften once oyuncu silahini kurmus olmali,
            // yoksa ne kaybettigini anlayamaz. 4. dakika olcumde dogru yer cikti.
            config.relicOfferMinutes = new List<float> { 4f, 9f, 14f, 19f };
            config.weaponSlots = 6;
            config.passiveSlots = 6;

            // XP egrisi: ilk seviye ~10 saniyede gelmeli.
            // Olcumde 18 saniye cikmisti; dusman XP degerleri ikiye katlandi
            // ve egrinin tabani biraz dusuruldu.
            config.xpCurveA = 4f;
            config.xpCurveB = 3.6f;
            config.xpCurveC = 0.38f;

            config.spawnTable = BuildSpawnTable(enemies);

            // Gorus alani ~3 kat buyudu; ayni yogunluk icin daha cok dusman
            // gerekiyor. Ilk saniyeler yine sakin: oyuncu once silahini gorsun.
            // Baslangic silahi saniyede ~2.9 dusman indirebiliyor; dogum hizi
            // bunun hemen altinda baslar ki ekran dolu ama oyuncu ustun olsun,
            // sonra hizla one gecer ve yukseltme almaya zorlar.
            config.baseSpawnRate = 3.4f;   // 2.4 iken dusman ekrana girer girmez oluyordu, ekran bos gorunuyordu
            config.spawnRatePerMinute = 3.4f;
            config.maxSpawnRate = 42f;
            config.maxAliveEnemies = 300; // orta segment telefonda 420 ayrisma hesabiyla kare dusuruyordu
            config.enemyHealthPerMinute = 0.2f;
            config.enemyDamagePerMinute = 0.07f;
            config.spawnRingPadding = 1.35f;
            config.despawnDistanceMultiplier = 2.6f;
            config.cameraSize = 7.0f;
            config.cameraWidth = 10f;
            config.magnetSpeed = 15f;
            config.collectDistance = 0.45f;

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>
        /// Asama 1'de farkli isimle uretilmis, artik kullanilmayan kartlari siler.
        /// Yoksa Project penceresinde havuza girmeyen yetim asset'ler birikir.
        /// </summary>
        static void CleanupStaleAssets()
        {
            string[] stale =
            {
                $"{DataRoot}/Upgrades/UpgradeData_Kivilcim.asset",
                $"{DataRoot}/Upgrades/UpgradeData_Yorunge.asset",
                $"{DataRoot}/Upgrades/UpgradeData_Yorunge_Seviye.asset"
            };

            foreach (var path in stale)
            {
                if (AssetDatabase.LoadAssetAtPath<UpgradeData>(path) != null)
                    AssetDatabase.DeleteAsset(path);
            }
        }

        // ------------------------------------------------------------------
        // DALGA TABLOSU — GDD'deki zorluk egrisi
        // ------------------------------------------------------------------

        static List<SpawnEntry> BuildSpawnTable(Dictionary<string, EnemyData> e)
        {
            return new List<SpawnEntry>
            {
                // HER 30 SANIYEDE YENI BIR TIP (kullanici istegi). Ates edenler
                // erken gelir ama seyrek; WaveDirector yeni gireni 30 sn one cikarir.
                Entry(e, "kuf",      0f,    10f),
                Entry(e, "tirmik",   0.5f,  3.5f),
                Entry(e, "tukuruk",  1.0f,  1.6f),   // ilk atici
                Entry(e, "ari",      1.5f,  3.0f),
                Entry(e, "mitoz",    2.0f,  2.5f),
                Entry(e, "nisanci",  2.5f,  1.2f),   // uzaktan isabetli
                Entry(e, "suluk",    3.0f,  2.0f),
                Entry(e, "zirh",     3.5f,  1.8f),
                Entry(e, "yelpaze",  4.0f,  1.0f),   // 3'lu yelpaze
                Entry(e, "kulucka",  4.5f,  0.5f),
                Entry(e, "karanti",  5.5f,  1.2f),
                Entry(e, "yansima",  6.5f,  0.25f),
                Entry(e, "pasdevi",  7.5f,  0.25f)
            };
        }

        static SpawnEntry Entry(Dictionary<string, EnemyData> map, string id, float fromMinute, float weight)
        {
            map.TryGetValue(id, out var enemy);
            return new SpawnEntry { enemy = enemy, fromMinute = fromMinute, weight = weight };
        }

        /// <summary>
        /// CEKIRDEK ODASI — altinla alinan kalici yukseltmeler.
        /// Fiyatlar kasitli olarak artan: ilk seviyeler hizli gelir ve oyuncuyu
        /// sisteme baglar, son seviyeler uzun vadeli hedef olur.
        /// </summary>
        static List<MetaUpgradeData> SeedMetaUpgrades(Dictionary<string, Sprite> sprites)
        {
            EnsureFolder(DataRoot + "/Meta");
            var list = new List<MetaUpgradeData>(8);

            list.Add(Meta("govde", "Gövde", "Her seviyede +12 maksimum can.",
                Stat.MaxHealth, 12f, 0f, 6, 100, 90, AkimPalette.PlayerLight, sprites, "picon_oz", 0));

            list.Add(Meta("zirh", "Zırh Plakası", "Her seviyede alınan hasar -1.",
                Stat.Armor, 1f, 0f, 5, 160, 150, AkimPalette.EnemyElite, sprites, "picon_zirh", 1));

            list.Add(Meta("guc", "Güç", "Her seviyede tüm hasar +%6.",
                Stat.Damage, 0f, 0.06f, 6, 140, 130, AkimPalette.EnemyDanger, sprites, "picon_ofke", 2));

            list.Add(Meta("tempo", "Tempo", "Her seviyede atış hızı +%5.",
                Stat.FireRate, 0f, 0.05f, 5, 180, 160, AkimPalette.Bullet, sprites, "picon_tetik", 3));

            list.Add(Meta("itki", "İtki", "Her seviyede hareket hızı +%4.",
                Stat.MoveSpeed, 0f, 0.04f, 5, 150, 140, AkimPalette.PlayerLight, sprites, "picon_kosu", 4));

            list.Add(Meta("cekim", "Çekim", "Her seviyede toplama yarıçapı +%15.",
                Stat.PickupRadius, 0f, 0.15f, 4, 120, 110, AkimPalette.Xp, sprites, "picon_miknatis", 5));

            list.Add(Meta("talih", "Talih", "Her seviyede kritik şansı +%3.",
                Stat.CritChance, 0.03f, 0f, 5, 200, 190, AkimPalette.Gold, sprites, "picon_sans", 6));

            list.Add(Meta("acgozluluk", "Açgözlülük", "Her seviyede altın kazancı +%12.",
                Stat.GoldGain, 0f, 0.12f, 5, 130, 120, AkimPalette.Gold, sprites, "picon_hirs", 7));

            return list;
        }

        static MetaUpgradeData Meta(string id, string title, string description,
            Stat stat, float flat, float mult, int maxLevel, int baseCost, int costPerLevel,
            Color accent, Dictionary<string, Sprite> sprites, string iconKey, int order)
        {
            var data = CreateOrLoad<MetaUpgradeData>($"{DataRoot}/Meta/MetaUpgradeData_{Cap(id)}.asset");
            data.id = id;
            data.title = title;
            data.description = description;
            data.icon = Sprite(sprites, iconKey);
            data.accent = accent;
            data.stat = stat;
            data.flatPerLevel = flat;
            data.multPerLevel = mult;
            data.maxLevel = maxLevel;
            data.baseCost = baseCost;
            data.costPerLevel = costPerLevel;
            data.order = order;
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>
        /// Butun SfxId'ler icin bos kayit uretir. Ses dosyasi eklemek icin
        /// Project penceresinden AudioBank'i acip klibi ilgili satira surukle;
        /// kod degismez.
        /// </summary>
        static Akim.Audio.AudioBank SeedAudioBank()
        {
            EnsureFolder(DataRoot + "/Audio");
            var bank = CreateOrLoad<Akim.Audio.AudioBank>($"{DataRoot}/Audio/AudioBank.asset");

            var existing = new HashSet<Akim.Audio.SfxId>();
            foreach (var e in bank.entries)
                if (e != null) existing.Add(e.id);

            foreach (Akim.Audio.SfxId id in System.Enum.GetValues(typeof(Akim.Audio.SfxId)))
            {
                if (id == Akim.Audio.SfxId.None || existing.Contains(id)) continue;
                bank.entries.Add(new Akim.Audio.AudioBank.Entry { id = id });
            }

            // Sentezlenen klipleri bagla (sfx_<Id>_<n>.wav). Banka bastan beri
            // bostu: oyunda HIC ses yoktu. Elle klip eklenmisse ona dokunma.
            int linked = 0;
            foreach (var e in bank.entries)
            {
                if (e == null || e.id == Akim.Audio.SfxId.None) continue;
                if (e.clips != null && e.clips.Length > 0 && e.clips[0] != null &&
                    !AssetDatabase.GetAssetPath(e.clips[0]).Contains("/Audio/Generated/")) continue;

                var clips = new List<AudioClip>();
                for (int v = 0; v < 6; v++)
                {
                    var clip = LoadAudio($"sfx_{e.id}_{v}", false);
                    if (clip == null) break;
                    clips.Add(clip);
                }
                if (clips.Count == 0) continue;

                e.clips = clips.ToArray();
                TuneEntry(e);
                linked++;
            }
            Debug.Log($"[AKIM] Ses bankasi: {linked} efekt baglandi.");

            EditorUtility.SetDirty(bank);
            return bank;
        }

        /// <summary>Sik calan sesler kisik ve aralikli; nadir anlar yuksek.</summary>
        static void TuneEntry(Akim.Audio.AudioBank.Entry e)
        {
            switch (e.id)
            {
                case Akim.Audio.SfxId.ShootBolt:   e.volume = 0.45f; e.minInterval = 0.06f; e.pitchJitter = 0.10f; break;
                case Akim.Audio.SfxId.ShootBeam:   e.volume = 0.35f; e.minInterval = 0.12f; break;
                case Akim.Audio.SfxId.ShootChain:  e.volume = 0.5f;  e.minInterval = 0.08f; break;
                case Akim.Audio.SfxId.HitEnemy:    e.volume = 0.35f; e.minInterval = 0.045f; e.pitchJitter = 0.15f; break;
                case Akim.Audio.SfxId.HitCritical: e.volume = 0.5f;  e.minInterval = 0.08f; break;
                case Akim.Audio.SfxId.EnemyDeath:  e.volume = 0.5f;  e.minInterval = 0.035f; e.pitchJitter = 0.12f; break;
                case Akim.Audio.SfxId.EnemyShoot:  e.volume = 0.5f;  e.minInterval = 0.1f; break;
                case Akim.Audio.SfxId.PickupXp:    e.volume = 0.3f;  e.minInterval = 0.03f; e.pitchJitter = 0.06f; break;
                case Akim.Audio.SfxId.PickupGold:  e.volume = 0.5f;  e.minInterval = 0.05f; break;
                case Akim.Audio.SfxId.MineExplode: e.volume = 0.7f;  e.minInterval = 0.06f; break;
                case Akim.Audio.SfxId.PlayerHurt:  e.volume = 0.8f;  e.minInterval = 0.15f; e.pitchJitter = 0.05f; break;
                case Akim.Audio.SfxId.ComboTick:   e.volume = 0.5f;  e.minInterval = 0.025f; e.pitchJitter = 0f; break;
                case Akim.Audio.SfxId.ComboReward: e.volume = 0.9f;  e.minInterval = 0.3f; break;
                case Akim.Audio.SfxId.LowHealthBeat: e.volume = 0.75f; e.minInterval = 0.3f; e.pitchJitter = 0f; break;
                case Akim.Audio.SfxId.EnemyWarp:   e.volume = 0.22f; e.minInterval = 0.12f; e.pitchJitter = 0.12f; break;
                case Akim.Audio.SfxId.UiTap:
                case Akim.Audio.SfxId.UiBack:      e.volume = 0.6f;  e.minInterval = 0.03f; e.pitchJitter = 0.02f; break;
                default:                           e.volume = 0.8f;  e.minInterval = 0.05f; e.pitchJitter = 0.04f; break;
            }
        }

        const string AudioFolder = "Assets/_Project/Audio/Generated";

        /// <summary>
        /// Klibi yukler ve mobil icin ice aktarma ayarini yapar: efektler bellege
        /// acilir (gecikmesiz), muzik akistan calar (bellek dostu).
        /// </summary>
        static AudioClip LoadAudio(string name, bool isMusic)
        {
            string path = $"{AudioFolder}/{name}.wav";
            if (!System.IO.File.Exists(path)) return null;

            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                var s = importer.defaultSampleSettings;
                var want = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                var fmt = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                bool mono = !isMusic;   // muzik stereo (gen_music.py), efektler mono
                if (s.loadType != want || s.compressionFormat != fmt || importer.forceToMono != mono)
                {
                    s.loadType = want;
                    s.compressionFormat = fmt;
                    s.quality = isMusic ? 0.6f : 1f;
                    importer.defaultSampleSettings = s;
                    importer.forceToMono = mono;
                    importer.loadInBackground = isMusic;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        // ------------------------------------------------------------------
        // BOSS'LAR
        // ------------------------------------------------------------------

        static List<BossData> SeedBosses(Dictionary<string, Sprite> sprites, GameConfig config,
                                         Dictionary<string, EnemyData> enemies)
        {
            EnsureFolder(DataRoot + "/Bosses");

            var salter = CreateOrLoad<BossData>($"{DataRoot}/Bosses/BossData_Salter.asset");
            salter.id = "salter";
            salter.displayName = "ŞALTER";
            salter.subtitle = "Devre Mahallesi'nin bekçisi";
            salter.kind = BossKind.Breaker;
            salter.sprite = Sprite(sprites, "boss_salter");
            salter.tint = Color.white;
            salter.visualSize = 3.4f;
            salter.radius = 1.5f;

            salter.maxHealth = 1400f;
            salter.contactDamage = 24f;
            salter.moveSpeed = 0.85f;
            salter.xpValue = 150;
            salter.goldValue = 80;

            salter.spawnMinute = 5f;
            salter.pauseWaves = true;
            salter.enrageAt = 0.4f;
            salter.enrageSpeedMultiplier = 1.7f;

            // 1. faz: donen lazer kollari — surekli hareket ettirir
            salter.armSweepSpeed = 42f;
            salter.armSweepDuration = 6.5f;
            salter.armDamage = 18f;
            salter.armLength = 7.5f;
            salter.armWidth = 0.42f;

            // 2. faz: bosluklu sok halkalari — paterni okutur
            salter.ringPhaseDuration = 5f;
            salter.ringInterval = 1.3f;
            salter.ringSpeed = 6f;
            salter.ringDamage = 20f;
            salter.ringGapAngle = 55f;

            // 3. faz: suru cagirma — hedef secimi ikilemi yaratir
            salter.summonPhaseDuration = 3.5f;
            salter.summonEnemy = enemies.TryGetValue("kuf", out var kuf) ? kuf : null;
            salter.summonCount = 12;

            salter.prefab = config.breakerBossPrefab;
            salter.shockRingPrefab = config.shockRingPrefab;
            salter.armPrefab = config.bossArmPrefab;
            salter.deathParticleColor = AkimPalette.Boss;

            EditorUtility.SetDirty(salter);

            // ---------------- KORO (Bolge II, 10. dk) ----------------
            var koro = CreateOrLoad<BossData>($"{DataRoot}/Bosses/BossData_Koro.asset");
            koro.id = "koro";
            koro.displayName = "KORO";
            koro.subtitle = "Pas Kanalları'nın üç sesi";
            koro.kind = BossKind.Choir;
            koro.sprite = Sprite(sprites, "boss_koro");
            koro.tint = Color.white;
            koro.visualSize = 3.0f;
            koro.radius = 1.3f;
            koro.maxHealth = 2400f;
            koro.contactDamage = 26f;
            koro.moveSpeed = 0.6f;
            koro.xpValue = 240;
            koro.goldValue = 130;
            koro.spawnMinute = 10f;
            koro.pauseWaves = true;
            koro.enrageAt = 0.33f;
            koro.enrageSpeedMultiplier = 1.5f;
            koro.summonEnemy = enemies.TryGetValue("mitoz", out var mitoz) ? mitoz : null;
            koro.prefab = config.choirBossPrefab;
            koro.shockRingPrefab = config.shockRingPrefab;
            koro.armPrefab = config.bossArmPrefab;
            koro.deathParticleColor = AkimPalette.Xp;
            EditorUtility.SetDirty(koro);

            // ---------------- SULUK KRALICE (Bolge III, 15. dk) ----------------
            var kralice = CreateOrLoad<BossData>($"{DataRoot}/Bosses/BossData_Kralice.asset");
            kralice.id = "kralice";
            kralice.displayName = "SÜLÜK KRALİÇE";
            kralice.subtitle = "Yuva'nın annesi";
            kralice.kind = BossKind.Queen;
            kralice.sprite = Sprite(sprites, "boss_kralice");
            kralice.tint = Color.white;
            kralice.visualSize = 3.6f;
            kralice.radius = 1.6f;
            kralice.maxHealth = 3800f;
            kralice.contactDamage = 30f;
            kralice.moveSpeed = 1.5f;
            kralice.xpValue = 360;
            kralice.goldValue = 200;
            kralice.spawnMinute = 15f;
            kralice.pauseWaves = true;
            kralice.enrageAt = 0.4f;
            kralice.enrageSpeedMultiplier = 1.6f;
            kralice.summonEnemy = enemies.TryGetValue("suluk", out var suluk) ? suluk : null;
            kralice.prefab = config.queenBossPrefab;
            kralice.shockRingPrefab = config.shockRingPrefab;
            kralice.armPrefab = config.bossArmPrefab;
            kralice.deathParticleColor = AkimPalette.EnemyDanger;
            EditorUtility.SetDirty(kralice);

            // ---------------- SIFIR (Final, 20. dk) ----------------
            var sifir = CreateOrLoad<BossData>($"{DataRoot}/Bosses/BossData_Sifir.asset");
            sifir.id = "sifir";
            sifir.displayName = "SIFIR";
            sifir.subtitle = "Işığın bittiği yer";
            sifir.kind = BossKind.Zero;
            sifir.sprite = Sprite(sprites, "boss_sifir");
            sifir.tint = Color.white;
            sifir.visualSize = 4.2f;
            sifir.radius = 1.8f;
            sifir.maxHealth = 6000f;
            sifir.contactDamage = 34f;
            sifir.moveSpeed = 0.5f;
            sifir.xpValue = 600;
            sifir.goldValue = 400;
            sifir.spawnMinute = 20f;
            sifir.pauseWaves = true;
            sifir.enrageAt = 0.35f;
            sifir.enrageSpeedMultiplier = 1.5f;
            sifir.summonEnemy = enemies.TryGetValue("karanti", out var karanti) ? karanti : null;
            sifir.prefab = config.zeroBossPrefab;
            sifir.shockRingPrefab = config.shockRingPrefab;
            sifir.armPrefab = config.bossArmPrefab;
            sifir.deathParticleColor = AkimPalette.Hex("#C77CFF");
            EditorUtility.SetDirty(sifir);

            return new List<BossData> { salter, koro, kralice, sifir };
        }

        // ------------------------------------------------------------------
        // KARAKTERLER
        // ------------------------------------------------------------------

        static List<CharacterData> SeedCharacters(Dictionary<string, Sprite> sprites,
                                                  Dictionary<string, WeaponData> weapons)
        {
            var kivilcim = Character("kivilcim", "KIVILCIM", "Dengeli müdahale avcısı.",
                sprites, "craft_kivilcim", null, weapons, "kivilcim");
            kivilcim.visualSize = 1.25f; kivilcim.lightColor = AkimPalette.PlayerLight;
            kivilcim.lightRadius = 9.5f; kivilcim.lightIntensity = 2.4f;
            kivilcim.maxHealth = 100f; kivilcim.moveSpeed = 5f; kivilcim.armor = 0f;
            kivilcim.pickupRadius = 1.7f; kivilcim.radius = 0.40f; kivilcim.invulnerability = 0.6f;
            kivilcim.xpGainBonus = 0.10f;
            kivilcim.unlockedByDefault = true; kivilcim.goldCost = 0;
            EditorUtility.SetDirty(kivilcim);

            var halka = Character("halka", "HALKA", "Ağır jiro-tank. Düşmanın içine girer.",
                sprites, "craft_halka", "craft_halka_ring", weapons, "yorunge");
            halka.visualSize = 1.35f; halka.lightColor = AkimPalette.EnemyElite; halka.lightRadius = 8f;
            halka.maxHealth = 130f; halka.moveSpeed = 4.25f; halka.armor = 3f;
            halka.pickupRadius = 2.2f; halka.radius = 0.46f; halka.invulnerability = 0.7f;
            halka.unlockedByDefault = false; halka.goldCost = 500;
            EditorUtility.SetDirty(halka);

            var iz = Character("iz", "İZ", "En hızlı. Asla durmaz.",
                sprites, "craft_iz", null, weapons, "mayin");
            iz.visualSize = 1.2f; iz.lightColor = AkimPalette.Gold; iz.lightRadius = 7.5f;
            iz.maxHealth = 70f; iz.moveSpeed = 6.25f;
            iz.pickupRadius = 1.6f; iz.radius = 0.36f; iz.invulnerability = 0.75f;
            iz.unlockedByDefault = false; iz.goldCost = 1200;
            EditorUtility.SetDirty(iz);

            var yanki = Character("yanki", "YANKI", "Zincir avcısı. Yüksek risk.",
                sprites, "craft_yanki", null, weapons, "yanki");
            yanki.visualSize = 1.3f; yanki.lightColor = AkimPalette.Xp; yanki.lightRadius = 9f;
            yanki.maxHealth = 85f; yanki.moveSpeed = 5.25f;
            yanki.pickupRadius = 1.9f; yanki.radius = 0.42f; yanki.invulnerability = 0.6f;
            yanki.unlockedByDefault = false; yanki.goldCost = 2500;
            EditorUtility.SetDirty(yanki);

            return new List<CharacterData> { kivilcim, halka, iz, yanki };
        }

        static CharacterData Character(string id, string name, string tagline,
            Dictionary<string, Sprite> sprites, string craftKey, string ringKey,
            Dictionary<string, WeaponData> weapons, string weaponId)
        {
            var data = CreateOrLoad<CharacterData>($"{DataRoot}/Characters/CharacterData_{Cap(id)}.asset");
            data.id = id;
            data.displayName = name;
            data.tagline = tagline;
            data.craftSprite = Sprite(sprites, craftKey);
            data.ringSprite = ringKey != null ? Sprite(sprites, ringKey) : null;
            data.startingWeapon = weapons != null && weapons.TryGetValue(weaponId, out var w) ? w : null;
            return data;
        }

        // ------------------------------------------------------------------
        // YUKSELTME KARTLARI
        // ------------------------------------------------------------------

        static List<UpgradeData> SeedUpgrades(Dictionary<string, Sprite> sprites,
                                              Dictionary<string, WeaponData> weapons)
        {
            var list = new List<UpgradeData>(48);

            // --- pasifler (once uretilir; evrimler bunlara referans verir) ---
            var ofke      = Passive(list, sprites, "ofke", "Öfke", "Tüm hasar +%14", Stat.Damage, 0f, 0.14f, AkimPalette.EnemyDanger, ResonanceTag.Kinetik, "picon_ofke", 5, 1.3f);
            var tetik     = Passive(list, sprites, "tetik", "Tetik", "Atış hızı +%12", Stat.FireRate, 0f, 0.12f, AkimPalette.Bullet, ResonanceTag.Akim, "picon_tetik", 5, 1.2f);
            var kosu      = Passive(list, sprites, "kosu", "Koşu", "Hareket hızı +%9", Stat.MoveSpeed, 0f, 0.09f, AkimPalette.PlayerLight, ResonanceTag.Isik, "picon_kosu", 5, 1f);
            var oz        = Passive(list, sprites, "oz", "Öz", "Maksimum can +22", Stat.MaxHealth, 22f, 0f, AkimPalette.PlayerLight, ResonanceTag.Isik, "picon_oz", 5, 1.1f);
            var zirh      = Passive(list, sprites, "zirh", "Zırh", "Alınan hasar -2", Stat.Armor, 2f, 0f, AkimPalette.EnemyElite, ResonanceTag.Kinetik, "picon_zirh", 4, 0.9f);
            var miknatis  = Passive(list, sprites, "miknatis", "Mıknatıs", "Toplama yarıçapı +%35", Stat.PickupRadius, 0f, 0.35f, AkimPalette.Xp, ResonanceTag.Bosluk, "picon_miknatis", 4, 0.95f);
            var sans      = Passive(list, sprites, "sans", "Şans", "Kritik şansı +%8", Stat.CritChance, 0.08f, 0f, AkimPalette.Gold, ResonanceTag.Akim, "picon_sans", 5, 1f);
            var vahset    = Passive(list, sprites, "vahset", "Vahşet", "Kritik hasarı +%45", Stat.CritDamage, 0.45f, 0f, AkimPalette.EnemyDanger, ResonanceTag.Akim, "picon_vahset", 4, 0.85f);
            var alan      = Passive(list, sprites, "alan", "Alan", "Alan etkileri +%16", Stat.Area, 0f, 0.16f, AkimPalette.Boss, ResonanceTag.Isik, "picon_alan", 4, 0.9f);
            var coklu     = Passive(list, sprites, "coklu", "Çoklu Atış", "+1 mermi", Stat.ProjectileCount, 1f, 0f, AkimPalette.Bullet, ResonanceTag.Kinetik, "picon_coklu", 2, 0.6f, 5);
            var delme     = Passive(list, sprites, "delme", "Delme", "Mermiler +1 düşman deler", Stat.Pierce, 1f, 0f, AkimPalette.EnemyElite, ResonanceTag.Kinetik, "picon_delme", 3, 0.7f, 4);
            var yenilenme = Passive(list, sprites, "yenilenme", "Yenilenme", "Saniyede 0.6 can", Stat.Regen, 0.6f, 0f, AkimPalette.PlayerLight, ResonanceTag.Isik, "picon_yenilenme", 3, 0.75f, 6);
            var hirs      = Passive(list, sprites, "hirs", "Hırs", "Altın kazancı +%25", Stat.GoldGain, 0f, 0.25f, AkimPalette.Gold, ResonanceTag.Bosluk, "picon_hirs", 3, 0.6f);

            // --- her silah icin: acma karti + seviye karti ---
            string[] baseWeapons = { "kivilcim", "yorunge", "zincir", "nabiz", "dron",
                                     "fener", "mayin", "kirik", "tekillik", "yanki" };

            foreach (var id in baseWeapons)
            {
                if (!weapons.TryGetValue(id, out var weapon) || weapon == null) continue;
                WeaponCards(list, weapon);
            }

            // --- EVRIMLER: taban silah MAX + belirli pasif yiginlanmis ---
            Evolution(list, weapons, "prizma",      "kivilcim", coklu,     2, "Kıvılcım Tabancası MAKS + Çoklu Atış");
            Evolution(list, weapons, "saturn",      "yorunge",  miknatis,  3, "Yörünge Bıçakları MAKS + Mıknatıs");
            Evolution(list, weapons, "firtina",     "zincir",   tetik,     3, "Zincir Yıldırım MAKS + Tetik");
            Evolution(list, weapons, "supernova",   "nabiz",    oz,        3, "Nabız MAKS + Öz");
            Evolution(list, weapons, "surumzekasi", "dron",     sans,      3, "Dron MAKS + Şans");
            Evolution(list, weapons, "gundogumu",   "fener",    alan,      3, "Fener MAKS + Alan");
            Evolution(list, weapons, "iz",          "mayin",    kosu,      3, "Işık Mayınları MAKS + Koşu");
            Evolution(list, weapons, "giyotin",     "kirik",    vahset,    3, "Prizma Kırığı MAKS + Vahşet");
            Evolution(list, weapons, "olayufku",    "tekillik", hirs,      2, "Tekillik MAKS + Hırs");
            Evolution(list, weapons, "koda",        "yanki",    ofke,      3, "Yankı MAKS + Öfke");

            // --- anlik ---
            var heal = CreateOrLoad<UpgradeData>($"{DataRoot}/Upgrades/UpgradeData_Onarim.asset");
            heal.id = "onarim"; heal.title = "Onarım";
            heal.description = "Anında 35 can doldurur.";
            heal.icon = Sprite(sprites, "picon_yenilenme");
            heal.accent = AkimPalette.PlayerLight;
            heal.kind = UpgradeKind.Instant; heal.instantHeal = 35f;
            heal.maxStacks = 99; heal.weight = 0.35f;
            heal.isEvolution = false; heal.requiresWeapon = null; heal.requiresUpgrade = null;
            EditorUtility.SetDirty(heal);
            list.Add(heal);

            return list;
        }

        static void WeaponCards(List<UpgradeData> list, WeaponData weapon)
        {
            string cap = Cap(weapon.id);

            var unlock = CreateOrLoad<UpgradeData>($"{DataRoot}/Upgrades/UpgradeData_{cap}_Ac.asset");
            unlock.id = weapon.id + "_unlock";
            unlock.title = weapon.displayName;
            unlock.description = weapon.description;
            unlock.icon = weapon.icon;
            unlock.accent = AkimPalette.Bullet;
            unlock.kind = UpgradeKind.WeaponUnlock;
            unlock.weapon = weapon;
            unlock.resonance = weapon.resonance;
            unlock.maxStacks = weapon.maxLevel;
            unlock.weight = 1.4f;
            unlock.minPlayerLevel = weapon.minLevelInPool;
            unlock.isEvolution = false; unlock.requiresWeapon = null; unlock.requiresUpgrade = null;
            EditorUtility.SetDirty(unlock);
            list.Add(unlock);

            var level = CreateOrLoad<UpgradeData>($"{DataRoot}/Upgrades/UpgradeData_{cap}_Seviye.asset");
            level.id = weapon.id + "_level";
            level.title = weapon.displayName;
            level.description = weapon.description;
            level.icon = weapon.icon;
            level.accent = AkimPalette.Bullet;
            level.kind = UpgradeKind.WeaponLevel;
            level.weapon = weapon;
            level.resonance = weapon.resonance;
            level.maxStacks = weapon.maxLevel;
            level.weight = 3f;
            level.minPlayerLevel = 1;
            level.isEvolution = false; level.requiresWeapon = null; level.requiresUpgrade = null;
            EditorUtility.SetDirty(level);
            list.Add(level);
        }

        static void Evolution(List<UpgradeData> list, Dictionary<string, WeaponData> weapons,
                              string evolvedId, string baseId, UpgradeData requiredPassive,
                              int requiredStacks, string hint)
        {
            if (!weapons.TryGetValue(evolvedId, out var evolved) || evolved == null) return;
            if (!weapons.TryGetValue(baseId, out var baseWeapon) || baseWeapon == null) return;

            var card = CreateOrLoad<UpgradeData>($"{DataRoot}/Upgrades/UpgradeData_Evrim_{Cap(evolvedId)}.asset");
            card.id = "evo_" + evolvedId;
            card.title = evolved.displayName;
            card.description = evolved.description + "\n(" + hint + ")";
            card.icon = evolved.icon;
            card.accent = AkimPalette.Gold;
            card.kind = UpgradeKind.WeaponUnlock;
            card.weapon = evolved;
            card.resonance = evolved.resonance;
            card.maxStacks = 1;
            card.weight = 100f;
            card.minPlayerLevel = 1;

            card.isEvolution = true;
            card.requiresWeapon = baseWeapon;
            card.requiresUpgrade = requiredPassive;
            card.requiresUpgradeStacks = requiredStacks;

            EditorUtility.SetDirty(card);
            list.Add(card);
        }

        static UpgradeData Passive(List<UpgradeData> list, Dictionary<string, Sprite> sprites,
            string id, string title, string description, Stat stat, float flat, float mult,
            Color accent, ResonanceTag tag, string iconName, int maxStacks, float weight, int minLevel = 1)
        {
            var up = CreateOrLoad<UpgradeData>($"{DataRoot}/Upgrades/UpgradeData_{title.Replace(" ", "")}.asset");
            up.id = id;
            up.title = title;
            up.description = description;
            up.icon = Sprite(sprites, iconName);
            up.accent = accent;
            up.resonance = tag;
            up.kind = UpgradeKind.Passive;
            up.stat = stat;
            up.flatBonus = flat;
            up.multBonus = mult;
            up.maxStacks = maxStacks;
            up.weight = weight;
            up.minPlayerLevel = minLevel;
            up.isEvolution = false; up.requiresWeapon = null; up.requiresUpgrade = null;
            EditorUtility.SetDirty(up);
            list.Add(up);
            return up;
        }

        // ------------------------------------------------------------------

        static Sprite Sprite(Dictionary<string, Sprite> sprites, string key)
        {
            if (sprites != null && key != null && sprites.TryGetValue(key, out var s)) return s;
            return null;
        }

        static string Cap(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        public static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf)) return;

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
