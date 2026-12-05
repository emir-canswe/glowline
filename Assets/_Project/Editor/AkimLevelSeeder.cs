using System.Collections.Generic;
using Akim.Data;
using UnityEditor;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// SEFER — 24 el yapimi seviye, 4 bolge.
    ///
    /// Tasarim niyeti: zorluk sadece "daha cok can" ile artmaz. Her seviye ya
    /// YENI BIR DUSMAN tanitir ya da MEVCUT KURALI BOZAN bir modifier getirir.
    /// Bolge sonlari boss, boss oncesi seviye nefes aldirir.
    ///
    /// Her seviye KENDI dalga tablosunu tasir: genel tablo dakikaya gore acilir
    /// ve kisa bir sefer seviyesinde gec gelen dusmanlar hic cikmazdi.
    /// </summary>
    public static class AkimLevelSeeder
    {
        const string Folder = AkimDataSeeder.DataRoot + "/Levels";

        /// <summary>Tek bir seviyenin tarifi. Tablo halinde okunur, tek tek yazilmaz.</summary>
        struct Recipe
        {
            public int Region, Index;
            public string Name;
            public float Duration;
            public LevelModifier Modifiers;
            public float Health, Damage, SpawnRate;
            public string BossId;
            public int KillTarget;
            public float DamageLimit;
            public (string id, float weight)[] Enemies;
        }

        public static List<LevelData> Seed(Dictionary<string, Sprite> sprites,
                                           Dictionary<string, EnemyData> enemies,
                                           List<BossData> bosses)
        {
            AkimDataSeeder.EnsureFolder(Folder);

            var recipes = BuildRecipes();
            var result = new List<LevelData>(recipes.Length);

            for (int i = 0; i < recipes.Length; i++)
            {
                var recipe = recipes[i];
                int order = i + 1;

                string id = $"{recipe.Region}-{recipe.Index}";
                var level = AkimDataSeeder.CreateOrLoad<LevelData>($"{Folder}/LevelData_{recipe.Region}_{recipe.Index}.asset");

                level.id = id;
                level.displayName = recipe.Name;
                level.region = recipe.Region;
                level.indexInRegion = recipe.Index;
                level.order = order;

                level.duration = recipe.Duration;
                level.modifiers = recipe.Modifiers;
                level.healthMultiplier = recipe.Health;
                level.damageMultiplier = recipe.Damage;
                level.spawnRateMultiplier = recipe.SpawnRate;

                level.boss = FindBoss(bosses, recipe.BossId);

                level.starKillTarget = recipe.KillTarget;
                level.starDamageLimit = recipe.DamageLimit;

                // odul bolge ilerledikce artar
                level.goldReward = 50 + recipe.Region * 25;
                level.goldPerStar = 30 + recipe.Region * 10;

                level.spawnTable = BuildTable(enemies, recipe.Enemies);

                EditorUtility.SetDirty(level);
                result.Add(level);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        static BossData FindBoss(List<BossData> bosses, string id)
        {
            if (string.IsNullOrEmpty(id) || bosses == null) return null;
            for (int i = 0; i < bosses.Count; i++)
                if (bosses[i] != null && bosses[i].id == id) return bosses[i];
            return null;
        }

        /// <summary>Sefer seviyelerinde dusmanlar dakika kapisina takilmamali: hepsi 0'dan acik.</summary>
        static List<SpawnEntry> BuildTable(Dictionary<string, EnemyData> enemies, (string id, float weight)[] entries)
        {
            var table = new List<SpawnEntry>(entries.Length);

            foreach (var (id, weight) in entries)
            {
                if (!enemies.TryGetValue(id, out var enemy) || enemy == null) continue;
                table.Add(new SpawnEntry { enemy = enemy, fromMinute = 0f, weight = weight });
            }

            return table;
        }

        // ------------------------------------------------------------------

        static Recipe[] BuildRecipes()
        {
            return new[]
            {
                // ========== BOLGE I — DEVRE MAHALLESI ==========
                // Ogretici egri: once sadece suru, sonra kacma, sonra bolunme.
                New(1, 1, "İlk Kıvılcım", 150f, LevelModifier.None, 1.0f, 1.0f, 1.00f, null, 90, 140f,
                    ("kuf", 10f)),
                New(1, 2, "Tırmıklar", 160f, LevelModifier.None, 1.05f, 1.05f, 1.05f, null, 110, 130f,
                    ("kuf", 8f), ("tirmik", 4f)),
                New(1, 3, "Bölünme", 170f, LevelModifier.None, 1.10f, 1.05f, 1.05f, null, 130, 130f,
                    ("kuf", 7f), ("tirmik", 3f), ("mitoz", 3f)),
                New(1, 4, "Karanlık Kuşatma", 170f, LevelModifier.KaranlikKusatma, 1.10f, 1.10f, 1.05f, null, 130, 120f,
                    ("kuf", 8f), ("tirmik", 4f)),
                New(1, 5, "Sel", 180f, LevelModifier.Sel, 1.10f, 1.05f, 1.10f, null, 220, 140f,
                    ("kuf", 10f), ("ari", 5f), ("tirmik", 4f), ("mitoz", 2f)),
                New(1, 6, "ŞALTER", 120f, LevelModifier.None, 1.15f, 1.10f, 1.00f, "salter", 110, 160f,
                    ("kuf", 8f), ("tirmik", 4f), ("mitoz", 3f)),

                // ========== BOLGE II — PAS KANALLARI ==========
                // Menzilli ve yapisan dusmanlar: "kac" refleksi yetmemeye baslar.
                New(2, 1, "Pas Kanalları", 180f, LevelModifier.None, 1.25f, 1.15f, 1.10f, null, 150, 125f,
                    ("kuf", 7f), ("tirmik", 3f), ("mitoz", 3f), ("tukuruk", 3f), ("nisanci", 1.5f)),
                New(2, 2, "Sülük Yatağı", 185f, LevelModifier.None, 1.30f, 1.15f, 1.10f, null, 160, 120f,
                    ("kuf", 6f), ("tirmik", 3f), ("suluk", 4f), ("tukuruk", 2f)),
                New(2, 3, "Mıknatıs Yok", 180f, LevelModifier.MiknatisYok, 1.30f, 1.15f, 1.10f, null, 150, 120f,
                    ("kuf", 8f), ("mitoz", 3f), ("tukuruk", 3f)),
                New(2, 4, "Zırhlı Devriye", 190f, LevelModifier.None, 1.35f, 1.20f, 1.10f, null, 150, 115f,
                    ("kuf", 6f), ("zirh", 4f), ("tirmik", 3f), ("yelpaze", 2f)),
                New(2, 5, "Fırtına", 190f, LevelModifier.Firtina, 1.35f, 1.20f, 1.25f, null, 240, 125f,
                    ("kuf", 7f), ("ari", 5f), ("tirmik", 5f), ("suluk", 4f)),
                New(2, 6, "KORO", 140f, LevelModifier.None, 1.40f, 1.20f, 1.05f, "koro", 130, 150f,
                    ("kuf", 6f), ("mitoz", 4f), ("tukuruk", 3f)),

                // ========== BOLGE III — YUVA ==========
                // Hedef onceliklendirme ve menzil kaybi: artik dusunmek gerekiyor.
                New(3, 1, "Yuva", 200f, LevelModifier.None, 1.55f, 1.25f, 1.10f, null, 170, 110f,
                    ("kuf", 6f), ("kulucka", 2f), ("tirmik", 3f), ("zirh", 2f)),
                New(3, 2, "Karartı", 200f, LevelModifier.None, 1.60f, 1.30f, 1.15f, null, 180, 110f,
                    ("kuf", 6f), ("karanti", 3f), ("nisanci", 2f), ("suluk", 2f)),
                New(3, 3, "Tek Kurşun", 170f, LevelModifier.TekKursun, 1.40f, 1.00f, 1.00f, null, 140, 1f,
                    ("kuf", 8f), ("tirmik", 3f), ("mitoz", 2f)),
                New(3, 4, "Elit Akını", 210f, LevelModifier.ElitAkini, 1.60f, 1.30f, 1.10f, null, 170, 105f,
                    ("kuf", 6f), ("yansima", 1.2f), ("zirh", 3f), ("tukuruk", 2f)),
                New(3, 5, "Sönen Kanallar", 210f, LevelModifier.KaranlikKusatma | LevelModifier.Sel, 1.55f, 1.30f, 1.20f, null, 280, 115f,
                    ("kuf", 10f), ("karanti", 2f), ("suluk", 3f), ("mitoz", 3f)),
                New(3, 6, "SÜLÜK KRALİÇE", 160f, LevelModifier.None, 1.70f, 1.35f, 1.05f, "kralice", 150, 145f,
                    ("kuf", 5f), ("suluk", 4f), ("kulucka", 1f)),

                // ========== BOLGE IV — CEKIRDEK ==========
                // Her sey bir arada. Buraya gelen oyuncu artik sistemi biliyor.
                New(4, 1, "Çekirdek", 220f, LevelModifier.None, 1.90f, 1.40f, 1.20f, null, 200, 100f,
                    ("kuf", 6f), ("tirmik", 3f), ("mitoz", 3f), ("tukuruk", 3f), ("zirh", 3f), ("suluk", 3f)),
                New(4, 2, "Pas Devi", 230f, LevelModifier.ElitAkini, 2.00f, 1.45f, 1.15f, null, 190, 100f,
                    ("kuf", 6f), ("pasdevi", 1.2f), ("zirh", 3f), ("karanti", 2f)),
                New(4, 3, "Körlük", 220f, LevelModifier.TekKursun | LevelModifier.KaranlikKusatma, 1.70f, 1.00f, 1.05f, null, 170, 1f,
                    ("kuf", 7f), ("tirmik", 4f), ("karanti", 2f)),
                New(4, 4, "Taşma", 240f, LevelModifier.Sel | LevelModifier.Firtina, 2.00f, 1.45f, 1.40f, null, 360, 110f,
                    ("kuf", 10f), ("tirmik", 5f), ("suluk", 4f), ("mitoz", 4f)),
                New(4, 5, "Son Kapı", 250f, LevelModifier.ElitAkini | LevelModifier.MiknatisYok, 2.20f, 1.50f, 1.20f, null, 220, 95f,
                    ("kuf", 6f), ("yansima", 1.5f), ("pasdevi", 1f), ("kulucka", 1.5f), ("karanti", 2f)),
                New(4, 6, "SIFIR", 180f, LevelModifier.None, 2.40f, 1.60f, 1.10f, "sifir", 180, 140f,
                    ("kuf", 6f), ("karanti", 3f), ("zirh", 3f), ("suluk", 3f))
            };
        }

        static Recipe New(int region, int index, string name, float duration, LevelModifier modifiers,
            float health, float damage, float spawnRate, string bossId, int killTarget, float damageLimit,
            params (string id, float weight)[] enemies)
        {
            return new Recipe
            {
                Region = region,
                Index = index,
                Name = name,
                Duration = duration,
                Modifiers = modifiers,
                Health = health,
                Damage = damage,
                SpawnRate = spawnRate,
                BossId = bossId,
                KillTarget = killTarget,
                DamageLimit = damageLimit,
                Enemies = enemies
            };
        }
    }
}
