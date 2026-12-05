using System.Collections.Generic;
using Akim.Data;
using UnityEditor;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// 8 dusman + 2 elit. Her biri oyuncuyu FARKLI bir sey yapmaya zorlar;
    /// "daha cok canli" olan tek bir dusman yok.
    /// </summary>
    public static class AkimEnemySeeder
    {
        const string Folder = AkimDataSeeder.DataRoot + "/Enemies";

        public static Dictionary<string, EnemyData> Seed(Dictionary<string, Sprite> sprites, GameConfig config)
        {
            AkimDataSeeder.EnsureFolder(Folder);
            var map = new Dictionary<string, EnemyData>(16);

            // --- 1. KUF: surunun temeli, baski yaratir ---
            var kuf = Make(map, sprites, "kuf", "Küf", "enemy_kuf", EnemyBehaviour.Chase);
            // Suru dusmani: tek tek zayif, sayica cok. Tek mermide olmesi
            // "bicme" hissinin temeli; tehdit sayidan gelir.
            kuf.visualSize = 0.74f; kuf.radius = 0.30f;
            kuf.maxHealth = 6f; kuf.moveSpeed = 1.9f; kuf.contactDamage = 5f;
            kuf.xpValue = 2; kuf.goldChance = 0.06f;
            kuf.separation = 1f; kuf.knockbackResist = 0.35f;
            kuf.deathParticleColor = AkimPalette.EnemyNormal;
            Save(kuf);

            // --- 2. TIRMIK: telgrafli atilim, kacmayi ogretir ---
            var tirmik = Make(map, sprites, "tirmik", "Tırmık", "enemy_tirmik", EnemyBehaviour.Dasher);
            tirmik.visualSize = 0.95f; tirmik.radius = 0.36f;
            tirmik.maxHealth = 22f; tirmik.moveSpeed = 2.4f; tirmik.contactDamage = 13f;
            tirmik.xpValue = 4; tirmik.goldChance = 0.12f;
            tirmik.dashTriggerRange = 4.6f; tirmik.dashTelegraph = 0.72f;
            tirmik.dashSpeed = 13.5f; tirmik.dashDuration = 0.34f; tirmik.dashRest = 0.85f;
            tirmik.separation = 0.7f; tirmik.knockbackResist = 0.5f;
            tirmik.deathParticleColor = AkimPalette.EnemyDanger;
            Save(tirmik);

            // --- 3. MITOZ: bolunur, tek hedefli build'i cezalandirir ---
            var mitoz = Make(map, sprites, "mitoz", "Mitoz", "enemy_mitoz", EnemyBehaviour.Splitter);
            mitoz.visualSize = 1.15f; mitoz.radius = 0.46f;
            mitoz.maxHealth = 34f; mitoz.moveSpeed = 1.45f; mitoz.contactDamage = 11f;
            mitoz.xpValue = 5; mitoz.goldChance = 0.14f;
            mitoz.splitInto = null; mitoz.splitCount = 2; mitoz.splitGenerations = 2; mitoz.splitScale = 0.62f;
            mitoz.separation = 1.1f; mitoz.knockbackResist = 0.6f;
            mitoz.deathParticleColor = AkimPalette.Hex("#C77CFF");
            Save(mitoz);

            // --- YENI: NISANCI — uzaktan, hizli ve isabetli tek mermi ---
            var nisanci = Make(map, sprites, "nisanci", "Nişancı", "enemy_nisanci", EnemyBehaviour.Ranged);
            nisanci.visualSize = 1.0f; nisanci.radius = 0.34f;
            nisanci.maxHealth = 20f; nisanci.moveSpeed = 1.7f; nisanci.contactDamage = 6f;
            nisanci.xpValue = 5; nisanci.goldChance = 0.15f;
            nisanci.attackRange = 8.5f; nisanci.attackInterval = 2.8f; nisanci.keepDistance = 6.6f;
            nisanci.attackTelegraph = 0.6f;
            nisanci.projectilePrefab = config.enemyProjectilePrefab;
            nisanci.projectileSpeed = 10f; nisanci.projectileDamage = 12f; nisanci.projectileSize = 0.3f;
            nisanci.separation = 1.3f; nisanci.knockbackResist = 0.3f;
            nisanci.deathParticleColor = AkimPalette.Hex("#FF3B6B");
            Save(nisanci);

            // --- YENI: YELPAZE — yavas, dayanikli, 3'lu yelpaze atis ---
            var yelpaze = Make(map, sprites, "yelpaze", "Yelpaze", "enemy_yelpaze", EnemyBehaviour.Ranged);
            yelpaze.visualSize = 1.25f; yelpaze.radius = 0.5f;
            yelpaze.maxHealth = 60f; yelpaze.moveSpeed = 1.1f; yelpaze.contactDamage = 12f;
            yelpaze.xpValue = 8; yelpaze.goldChance = 0.25f;
            yelpaze.attackRange = 6.8f; yelpaze.attackInterval = 3.0f; yelpaze.keepDistance = 4.8f;
            yelpaze.attackTelegraph = 0.5f;
            yelpaze.projectilePrefab = config.enemyProjectilePrefab;
            yelpaze.projectileSpeed = 4.8f; yelpaze.projectileDamage = 9f; yelpaze.projectileSize = 0.42f;
            yelpaze.projectileCount = 3; yelpaze.projectileSpread = 22f;
            yelpaze.separation = 1.2f; yelpaze.knockbackResist = 0.75f;
            yelpaze.deathParticleColor = AkimPalette.Hex("#FF8A3C");
            Save(yelpaze);

            // --- YENI: ARI — kucuk, cok hizli suru; tek mermide olur ---
            var ari = Make(map, sprites, "ari", "Arı", "enemy_ari", EnemyBehaviour.Chase);
            ari.visualSize = 0.62f; ari.radius = 0.24f;
            ari.maxHealth = 4f; ari.moveSpeed = 3.4f; ari.contactDamage = 4f;
            ari.xpValue = 1; ari.goldChance = 0.04f;
            ari.separation = 0.8f; ari.knockbackResist = 0.2f;
            ari.deathParticleColor = AkimPalette.Hex("#FF4FD8");
            Save(ari);

            // --- 4. TUKURUK: menzilli, "kac" refleksini kirar ---
            var tukuruk = Make(map, sprites, "tukuruk", "Tükürük", "enemy_tukuruk", EnemyBehaviour.Ranged);
            tukuruk.visualSize = 1.0f; tukuruk.radius = 0.38f;
            tukuruk.maxHealth = 26f; tukuruk.moveSpeed = 1.5f; tukuruk.contactDamage = 8f;
            tukuruk.xpValue = 5; tukuruk.goldChance = 0.15f;
            tukuruk.attackRange = 6.5f; tukuruk.attackInterval = 2.2f; tukuruk.keepDistance = 4.6f;
            tukuruk.projectilePrefab = config.enemyProjectilePrefab;
            tukuruk.projectileSpeed = 5.5f; tukuruk.projectileDamage = 10f; tukuruk.projectileSize = 0.4f;
            tukuruk.separation = 1.2f; tukuruk.knockbackResist = 0.4f;
            tukuruk.deathParticleColor = AkimPalette.Hex("#9FE234");
            Save(tukuruk);

            // --- 5. ZIRH: onden vurulmaz, arkasina dolanmak gerekir ---
            var zirh = Make(map, sprites, "zirh", "Zırh", "enemy_zirh", EnemyBehaviour.Chase);
            zirh.visualSize = 1.1f; zirh.radius = 0.44f;
            zirh.maxHealth = 46f; zirh.moveSpeed = 1.3f; zirh.contactDamage = 14f;
            zirh.xpValue = 7; zirh.goldChance = 0.2f;
            zirh.frontalDamageReduction = 0.85f; zirh.shieldArc = 130f;
            zirh.separation = 1f; zirh.knockbackResist = 0.8f;
            zirh.deathParticleColor = AkimPalette.EnemyElite;
            Save(zirh);

            // --- 6. SULUK: yapisir, can emer; hareketi surdurmeyi ogretir ---
            var suluk = Make(map, sprites, "suluk", "Sülük", "enemy_suluk", EnemyBehaviour.Leech);
            suluk.visualSize = 0.9f; suluk.radius = 0.32f;
            suluk.maxHealth = 18f; suluk.moveSpeed = 3.1f; suluk.contactDamage = 0f;
            suluk.xpValue = 4; suluk.goldChance = 0.1f;
            suluk.drainPerSecond = 7f; suluk.detachDistance = 2.4f;
            suluk.separation = 0.5f; suluk.knockbackResist = 0.2f;
            suluk.deathParticleColor = AkimPalette.EnemyDanger;
            Save(suluk);

            // --- 7. KULUCKA: sabit, yavru dogurur; hedef onceliklendirmeyi ogretir ---
            var kulucka = Make(map, sprites, "kulucka", "Kuluçka", "enemy_kulucka", EnemyBehaviour.Nest);
            kulucka.visualSize = 1.35f; kulucka.radius = 0.6f;
            kulucka.maxHealth = 90f; kulucka.moveSpeed = 0f; kulucka.contactDamage = 10f;
            kulucka.xpValue = 12; kulucka.goldChance = 0.45f; kulucka.goldValue = 3;
            kulucka.spawnEnemy = kuf; kulucka.spawnInterval = 4f; kulucka.spawnCount = 3; kulucka.maxSpawned = 18;
            kulucka.separation = 0f; kulucka.knockbackResist = 1f;
            kulucka.deathParticleColor = AkimPalette.Hex("#E045C8");
            Save(kulucka);

            // --- 8. KARARTI: aurasinda silah menzili kisalir ---
            var karanti = Make(map, sprites, "karanti", "Karartı", "enemy_karanti", EnemyBehaviour.Chase);
            karanti.visualSize = 1.2f; karanti.radius = 0.42f;
            karanti.maxHealth = 40f; karanti.moveSpeed = 1.6f; karanti.contactDamage = 9f;
            karanti.xpValue = 8; karanti.goldChance = 0.25f;
            karanti.auraRadius = 4.2f; karanti.auraRangePenalty = 0.35f;
            karanti.separation = 1f; karanti.knockbackResist = 0.5f;
            karanti.deathParticleColor = AkimPalette.Hex("#3A1070");
            Save(karanti);

            // --- ELIT 1. YANSIMA: duz mermileri geri gonderir ---
            var yansima = Make(map, sprites, "yansima", "Yansıma", "elite_yansima", EnemyBehaviour.Chase);
            yansima.visualSize = 1.5f; yansima.radius = 0.62f;
            yansima.maxHealth = 260f; yansima.moveSpeed = 1.1f; yansima.contactDamage = 18f;
            yansima.xpValue = 30; yansima.goldValue = 12; yansima.goldChance = 1f;
            yansima.reflectsProjectiles = true;
            yansima.isElite = true; yansima.dropsChest = true;
            yansima.separation = 0.8f; yansima.knockbackResist = 0.9f;
            yansima.deathParticleColor = AkimPalette.EnemyElite;
            Save(yansima);

            // --- ELIT 2. PAS DEVI: yavas, cok canli, olunce asit birakir ---
            var pasdevi = Make(map, sprites, "pasdevi", "Pas Devi", "elite_pasdevi", EnemyBehaviour.Chase);
            pasdevi.visualSize = 1.8f; pasdevi.radius = 0.75f;
            pasdevi.maxHealth = 420f; pasdevi.moveSpeed = 0.95f; pasdevi.contactDamage = 24f;
            pasdevi.xpValue = 40; pasdevi.goldValue = 18; pasdevi.goldChance = 1f;
            pasdevi.isElite = true; pasdevi.dropsChest = true;
            pasdevi.deathHazardPrefab = config.hazardPrefab;
            pasdevi.separation = 0.6f; pasdevi.knockbackResist = 0.95f;
            pasdevi.deathParticleColor = AkimPalette.Boss;
            Save(pasdevi);

            AssetDatabase.SaveAssets();
            return map;
        }

        static EnemyData Make(Dictionary<string, EnemyData> map, Dictionary<string, Sprite> sprites,
            string id, string displayName, string spriteKey, EnemyBehaviour behaviour)
        {
            string path = $"{Folder}/EnemyData_{Capitalize(id)}.asset";
            var data = AkimDataSeeder.CreateOrLoad<EnemyData>(path);

            data.id = id;
            data.displayName = displayName;
            data.sprite = sprites != null && sprites.TryGetValue(spriteKey, out var s) ? s : null;
            data.tint = Color.white;
            data.behaviour = behaviour;

            map[id] = data;
            return data;
        }

        static void Save(EnemyData data) => EditorUtility.SetDirty(data);

        static string Capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }
}
