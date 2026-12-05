using System.Collections.Generic;
using Akim.Data;
using UnityEditor;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// 10 silah + 10 evrim. Her silah FARKLI bir atis arketipi; "ayni mermi ama daha cok"
    /// tuzagina bilerek dusulmuyor.
    ///
    /// Evrim kurali: taban silah MAX seviye + belirli bir pasif yeterince yiginlanmis.
    /// Hangi pasifin hangi silahi evirdigi oyuncuya soylenmez, kesfedilir.
    /// </summary>
    public static class AkimWeaponSeeder
    {
        const string Folder = AkimDataSeeder.DataRoot + "/Weapons";

        public static Dictionary<string, WeaponData> Seed(Dictionary<string, Sprite> sprites, GameConfig config)
        {
            AkimDataSeeder.EnsureFolder(Folder);
            var map = new Dictionary<string, WeaponData>(24);

            // ---------------- 1. KIVILCIM TABANCASI ----------------
            var pistol = Make(map, sprites, "kivilcim", "Kıvılcım Tabancası",
                "En yakın düşmana otomatik ateş eder.", "wicon_kivilcim",
                WeaponKind.Projectile, ResonanceTag.Kinetik);
            // Eski hali 0.8 sn'de TEK mermiydi: saniyede 1.6 dusman dogarken
            // oyuncu saniyede 0.6 olduruyordu ve ekranda ates ettigi bile
            // gorunmuyordu. Simdi ilk saniyeden itibaren surekli ates var ve
            // baslangic dusmani tek mermide oluyor.
            pistol.damage = 6f; pistol.damagePerLevel = 2.4f;
            pistol.cooldown = 0.34f; pistol.cooldownPerLevel = 0.026f; pistol.minCooldown = 0.13f;
            pistol.range = 7.5f; pistol.rangePerLevel = 0.35f;
            pistol.projectilePrefab = config.projectilePrefab;
            pistol.projectileSpeed = 16f; pistol.projectileLife = 1.6f; pistol.projectileSize = 0.52f;
            pistol.extraProjectileEveryLevels = 3; pistol.spreadAngle = 13f;
            Save(pistol);

            var prisma = Make(map, sprites, "prizma", "PRİZMA",
                "Işın üçe kırılır, her biri delip geçer.", "wicon_kivilcim",
                WeaponKind.Projectile, ResonanceTag.Kinetik);
            prisma.damage = 16f; prisma.damagePerLevel = 6f;
            prisma.cooldown = 0.42f; prisma.cooldownPerLevel = 0.03f; prisma.minCooldown = 0.12f;
            prisma.range = 9.5f;
            prisma.projectilePrefab = config.projectilePrefab;
            prisma.projectileSpeed = 16f; prisma.projectileLife = 2.6f; prisma.projectileSize = 0.5f;
            prisma.projectileCount = 3; prisma.spreadAngle = 11f;
            prisma.pierce = 3; prisma.maxLevel = 1;
            Save(prisma);

            // ---------------- 2. YORUNGE BICAKLARI ----------------
            var orbit = Make(map, sprites, "yorunge", "Yörünge Bıçakları",
                "Etrafında dönen bıçaklar temas edene hasar verir.", "wicon_yorunge",
                WeaponKind.Orbit, ResonanceTag.Kinetik);
            orbit.damage = 5f; orbit.damagePerLevel = 2.6f;
            orbit.orbitCount = 1; orbit.extraOrbitEveryLevels = 2;
            orbit.orbitRadius = 1.75f; orbit.orbitRadiusPerLevel = 0.14f;
            orbit.orbitSpeed = 185f; orbit.orbitSize = 0.55f; orbit.orbitHitInterval = 0.42f;
            orbit.orbitPrefab = config.orbitBladePrefab;
            Save(orbit);

            var saturn = Make(map, sprites, "saturn", "SATÜRN",
                "İç ve dış halka ters döner, düşmanı içe çeker.", "wicon_yorunge",
                WeaponKind.Orbit, ResonanceTag.Kinetik);
            saturn.damage = 14f; saturn.damagePerLevel = 5f;
            saturn.orbitCount = 6; saturn.extraOrbitEveryLevels = 0;
            saturn.orbitRadius = 2.6f; saturn.orbitSpeed = 250f;
            saturn.orbitSize = 0.7f; saturn.orbitHitInterval = 0.26f;
            saturn.orbitPrefab = config.orbitBladePrefab;
            saturn.maxLevel = 1;
            Save(saturn);

            // ---------------- 3. ZINCIR YILDIRIM ----------------
            var chain = Make(map, sprites, "zincir", "Zincir Yıldırım",
                "Hedeften hedefe atlar; her atlamada daha çok yakar.", "wicon_zincir",
                WeaponKind.Chain, ResonanceTag.Akim);
            chain.damage = 6f; chain.damagePerLevel = 2.8f;
            chain.cooldown = 1.15f; chain.cooldownPerLevel = 0.09f; chain.minCooldown = 0.3f;
            chain.range = 6.5f; chain.rangePerLevel = 0.6f;
            chain.chainCount = 2; chain.extraChainEveryLevels = 1;
            chain.chainRange = 3.4f; chain.chainDamageFalloff = 1.12f;
            chain.chainEffectPrefab = config.chainArcPrefab;
            Save(chain);

            var storm = Make(map, sprites, "firtina", "FIRTINA ÇEKİRDEĞİ",
                "Kesintisiz ark: menzildeki herkes sürekli yanar.", "wicon_zincir",
                WeaponKind.Chain, ResonanceTag.Akim);
            storm.damage = 11f; storm.damagePerLevel = 4f;
            storm.cooldown = 0.25f; storm.minCooldown = 0.18f;
            storm.range = 8f;
            storm.chainCount = 8; storm.extraChainEveryLevels = 0;
            storm.chainRange = 4.2f; storm.chainDamageFalloff = 1.06f;
            storm.chainEffectPrefab = config.chainArcPrefab;
            storm.maxLevel = 1;
            Save(storm);

            // ---------------- 4. NABIZ ----------------
            var nova = Make(map, sprites, "nabiz", "Nabız",
                "Periyodik şok dalgası; düşmanı geriye iter.", "wicon_nabiz",
                WeaponKind.Nova, ResonanceTag.Isik);
            nova.damage = 9f; nova.damagePerLevel = 4.2f;
            nova.cooldown = 2.1f; nova.cooldownPerLevel = 0.14f; nova.minCooldown = 0.9f;
            nova.areaRadius = 2.6f; nova.areaRadiusPerLevel = 0.32f;
            nova.knockback = 6f;
            nova.areaEffectPrefab = config.deathBurstPrefab;
            Save(nova);

            var supernova = Make(map, sprites, "supernova", "SÜPERNOVA",
                "Dev patlama; arkasında yanan bir halka bırakır.", "wicon_nabiz",
                WeaponKind.Nova, ResonanceTag.Isik);
            supernova.damage = 26f; supernova.damagePerLevel = 9f;
            supernova.cooldown = 1.5f; supernova.minCooldown = 0.8f;
            supernova.areaRadius = 4.6f; supernova.knockback = 9f;
            supernova.areaEffectPrefab = config.deathBurstPrefab;
            supernova.maxLevel = 1;
            Save(supernova);

            // ---------------- 5. DRON ----------------
            var drone = Make(map, sprites, "dron", "Dron",
                "Kendi hedefini seçen refakatçi.", "wicon_dron",
                WeaponKind.Drone, ResonanceTag.Akim);
            drone.damage = 6f; drone.damagePerLevel = 2.6f;
            drone.cooldown = 1.0f; drone.cooldownPerLevel = 0.08f; drone.minCooldown = 0.25f;
            drone.range = 6.5f; drone.rangePerLevel = 0.4f;
            drone.dronePrefab = config.dronePrefab;
            drone.droneCount = 1; drone.extraDroneEveryLevels = 2;
            drone.droneOrbitRadius = 2.2f; drone.droneOrbitSpeed = 55f;
            drone.projectilePrefab = config.projectilePrefab;
            drone.projectileSpeed = 12f; drone.projectileLife = 1.8f; drone.projectileSize = 0.34f;
            Save(drone);

            var swarm = Make(map, sprites, "surumzekasi", "SÜRÜ ZEKÂSI",
                "Üç dron aynı hedefe kilitlenir.", "wicon_dron",
                WeaponKind.Drone, ResonanceTag.Akim);
            swarm.damage = 15f; swarm.damagePerLevel = 5f;
            swarm.cooldown = 0.38f; swarm.minCooldown = 0.2f;
            swarm.range = 8.5f;
            swarm.dronePrefab = config.dronePrefab;
            swarm.droneCount = 3; swarm.extraDroneEveryLevels = 0;
            swarm.droneOrbitRadius = 2.6f; swarm.droneOrbitSpeed = 90f;
            swarm.projectilePrefab = config.projectilePrefab;
            swarm.projectileSpeed = 15f; swarm.projectileLife = 2f; swarm.projectileSize = 0.4f;
            swarm.maxLevel = 1;
            Save(swarm);

            // ---------------- 6. FENER ----------------
            var beam = Make(map, sprites, "fener", "Fener",
                "Sürekli delici ışın; hedefe yavaş döner.", "wicon_fener",
                WeaponKind.Beam, ResonanceTag.Isik);
            beam.damage = 3.4f; beam.damagePerLevel = 1.6f;
            beam.range = 6.5f; beam.rangePerLevel = 0.6f;
            beam.beamTurnSpeed = 95f; beam.beamWidth = 0.35f; beam.beamWidthPerLevel = 0.08f;
            beam.beamTickInterval = 0.22f;
            beam.beamPrefab = config.beamPrefab;
            Save(beam);

            var sunrise = Make(map, sprites, "gundogumu", "GÜN DOĞUMU",
                "Arenayı tarayan geniş güneş ışını.", "wicon_fener",
                WeaponKind.Beam, ResonanceTag.Isik);
            sunrise.damage = 9f; sunrise.damagePerLevel = 3f;
            sunrise.range = 10f;
            sunrise.beamTurnSpeed = 150f; sunrise.beamWidth = 1.1f;
            sunrise.beamTickInterval = 0.14f;
            sunrise.beamPrefab = config.beamPrefab;
            sunrise.maxLevel = 1;
            Save(sunrise);

            // ---------------- 7. ISIK MAYINLARI ----------------
            var mine = Make(map, sprites, "mayin", "Işık Mayınları",
                "Yürüdükçe arkanda mayın bırakır. Durursan hiçbir şey bırakmazsın.", "wicon_mayin",
                WeaponKind.Mine, ResonanceTag.Kinetik);
            mine.damage = 14f; mine.damagePerLevel = 6f;
            mine.areaRadius = 1.5f; mine.areaRadiusPerLevel = 0.18f;
            mine.knockback = 3f;
            mine.minePrefab = config.minePrefab;
            mine.mineDropDistance = 1.4f; mine.mineLifetime = 7f;
            mine.mineTriggerRadius = 0.75f; mine.maxActiveMines = 4; mine.extraMineEveryLevels = 2;
            mine.areaEffectPrefab = config.deathBurstPrefab;
            Save(mine);

            var trail = Make(map, sprites, "iz", "İZ",
                "Sürekli yanan ışık izi; üzerinden geçen erir.", "wicon_mayin",
                WeaponKind.Mine, ResonanceTag.Kinetik);
            trail.damage = 22f; trail.damagePerLevel = 8f;
            trail.areaRadius = 1.9f; trail.knockback = 2f;
            trail.minePrefab = config.minePrefab;
            trail.mineDropDistance = 0.55f; trail.mineLifetime = 4.5f;
            trail.mineTriggerRadius = 0.9f; trail.maxActiveMines = 14; trail.extraMineEveryLevels = 0;
            trail.areaEffectPrefab = config.deathBurstPrefab;
            trail.maxLevel = 1;
            Save(trail);

            // ---------------- 8. PRIZMA KIRIGI ----------------
            var shard = Make(map, sprites, "kirik", "Prizma Kırığı",
                "Fırlatılır ve geri döner; dönüşte iki kat vurur.", "wicon_kirik",
                WeaponKind.Boomerang, ResonanceTag.Kinetik);
            shard.damage = 10f; shard.damagePerLevel = 4.4f;
            shard.cooldown = 1.3f; shard.cooldownPerLevel = 0.1f; shard.minCooldown = 0.45f;
            shard.range = 7f;
            shard.projectilePrefab = config.projectilePrefab;
            shard.projectileSpeed = 9f; shard.projectileLife = 3.2f; shard.projectileSize = 0.55f;
            shard.extraProjectileEveryLevels = 2; shard.spreadAngle = 22f;
            shard.boomerangOutTime = 0.55f; shard.boomerangReturnBonus = 2f;
            Save(shard);

            var guillotine = Make(map, sprites, "giyotin", "GİYOTİN",
                "Dev kırık arenayı sonsuz turlar.", "wicon_kirik",
                WeaponKind.Boomerang, ResonanceTag.Kinetik);
            guillotine.damage = 28f; guillotine.damagePerLevel = 10f;
            guillotine.cooldown = 1.1f; guillotine.minCooldown = 0.6f;
            guillotine.range = 9f;
            guillotine.projectilePrefab = config.projectilePrefab;
            guillotine.projectileSpeed = 11f; guillotine.projectileLife = 6f; guillotine.projectileSize = 1.1f;
            guillotine.projectileCount = 2; guillotine.spreadAngle = 160f;
            guillotine.boomerangOutTime = 2.2f; guillotine.boomerangReturnBonus = 2.5f;
            guillotine.maxLevel = 1;
            Save(guillotine);

            // ---------------- 9. TEKILLIK ----------------
            var singularity = Make(map, sprites, "tekillik", "Tekillik",
                "Düşmanları çeken, sonra patlayan küre.", "wicon_tekillik",
                WeaponKind.Singularity, ResonanceTag.Bosluk);
            singularity.damage = 18f; singularity.damagePerLevel = 7f;
            singularity.cooldown = 3.4f; singularity.cooldownPerLevel = 0.22f; singularity.minCooldown = 1.6f;
            singularity.range = 7f;
            singularity.areaRadius = 2.2f; singularity.areaRadiusPerLevel = 0.3f;
            singularity.singularitySpeed = 3.2f; singularity.singularityDuration = 2.2f;
            singularity.singularityPull = 4.5f;
            singularity.singularityPrefab = config.singularityPrefab;
            singularity.areaEffectPrefab = config.deathBurstPrefab;
            singularity.minLevelInPool = 8;
            Save(singularity);

            var horizon = Make(map, sprites, "olayufku", "OLAY UFKU",
                "Yerinde duran kara delik; içine gireni öğütür.", "wicon_tekillik",
                WeaponKind.Singularity, ResonanceTag.Bosluk);
            horizon.damage = 46f; horizon.damagePerLevel = 16f;
            horizon.cooldown = 3.0f; horizon.minCooldown = 1.4f;
            horizon.areaRadius = 3.6f;
            horizon.singularitySpeed = 0.6f; horizon.singularityDuration = 3.4f;
            horizon.singularityPull = 8.5f;
            horizon.singularityPrefab = config.singularityPrefab;
            horizon.areaEffectPrefab = config.deathBurstPrefab;
            horizon.maxLevel = 1;
            Save(horizon);

            // ---------------- 10. YANKI ----------------
            var echo = Make(map, sprites, "yanki", "Yankı",
                "Son saniyelerde ne kadar çok öldürdüysen o kadar sert vurur.", "wicon_yanki",
                WeaponKind.Resonance, ResonanceTag.Akim);
            echo.damage = 7f; echo.damagePerLevel = 3f;
            echo.cooldown = 1.4f; echo.cooldownPerLevel = 0.1f; echo.minCooldown = 0.6f;
            echo.areaRadius = 2.8f; echo.areaRadiusPerLevel = 0.3f;
            echo.knockback = 2.5f;
            echo.comboWindow = 3f; echo.comboDamageStep = 0.12f; echo.comboMaxMultiplier = 3f;
            echo.areaEffectPrefab = config.deathBurstPrefab;
            Save(echo);

            var coda = Make(map, sprites, "koda", "KODA",
                "Kombo 20'yi geçince bütün ekran beyazlar.", "wicon_yanki",
                WeaponKind.Resonance, ResonanceTag.Akim);
            coda.damage = 16f; coda.damagePerLevel = 6f;
            coda.cooldown = 0.9f; coda.minCooldown = 0.4f;
            coda.areaRadius = 4.2f; coda.knockback = 4f;
            coda.comboWindow = 4f; coda.comboDamageStep = 0.16f; coda.comboMaxMultiplier = 5f;
            coda.areaEffectPrefab = config.deathBurstPrefab;
            coda.maxLevel = 1;
            Save(coda);

            AssetDatabase.SaveAssets();
            return map;
        }

        static WeaponData Make(Dictionary<string, WeaponData> map, Dictionary<string, Sprite> sprites,
            string id, string displayName, string description, string iconKey,
            WeaponKind kind, ResonanceTag tag)
        {
            string path = $"{Folder}/WeaponData_{Capitalize(id)}.asset";
            var data = AkimDataSeeder.CreateOrLoad<WeaponData>(path);

            data.id = id;
            data.displayName = displayName;
            data.description = description;
            data.icon = sprites != null && sprites.TryGetValue(iconKey, out var s) ? s : null;
            data.kind = kind;
            data.resonance = tag;
            data.maxLevel = 5;
            data.minLevelInPool = 1;

            map[id] = data;
            return data;
        }

        static void Save(WeaponData data) => EditorUtility.SetDirty(data);

        static string Capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }
}
