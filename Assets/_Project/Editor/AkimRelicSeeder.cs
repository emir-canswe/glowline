using System.Collections.Generic;
using Akim.Combat;
using Akim.Data;
using UnityEditor;
using UnityEngine;

namespace Akim.EditorTools
{
    /// <summary>
    /// KALINTILAR — 8 adet, hepsi elle dengelendi.
    ///
    /// Kural: her kalinti oyuncunun oynama BICIMINI degistirmeli, sadece
    /// sayisini degil. "Hasar +%10" bir kalinti degildir; "hasar +%35 ama
    /// isigin yarisi soner" bir karardir.
    ///
    /// Ikinci kural: hicbiri kesin dogru secim olmamali. Kirik Lens hasar
    /// karakterine yarar, Cam Zirh acemiye yarar, Sonuk Yildiz meta biriktiren
    /// oyuncuya yarar. Hangisi dogru, kimin oynadigina bagli.
    /// </summary>
    public static class AkimRelicSeeder
    {
        const string Folder = AkimDataSeeder.DataRoot + "/Relics";

        struct Recipe
        {
            public string Id, Name, Icon, Boon, Cost, Hex;
            public (Stat stat, float flat, float mult)[] Mods;
            public float Light, Drain, DamageTaken;
            public int HealEvery, Block;
            public float HealAmount;
            public bool NoRegen;
        }

        public static List<RelicData> Seed(Dictionary<string, Sprite> sprites)
        {
            AkimDataSeeder.EnsureFolder(Folder);

            var recipes = BuildRecipes();
            var result = new List<RelicData>(recipes.Length);

            foreach (var recipe in recipes)
            {
                var relic = AkimDataSeeder.CreateOrLoad<RelicData>($"{Folder}/RelicData_{recipe.Id}.asset");

                relic.id = recipe.Id;
                relic.displayName = recipe.Name;
                relic.boonText = recipe.Boon;
                relic.costText = recipe.Cost;
                relic.tint = AkimPalette.Hex(recipe.Hex);

                if (sprites != null && sprites.TryGetValue(recipe.Icon, out var icon)) relic.icon = icon;
                else Debug.LogWarning($"[AKIM] Kalinti ikonu bulunamadi: {recipe.Icon}");

                relic.mods.Clear();
                if (recipe.Mods != null)
                {
                    foreach (var (stat, flat, mult) in recipe.Mods)
                        relic.mods.Add(new RelicStatMod { stat = stat, flat = flat, mult = mult });
                }

                relic.lightRadiusMultiplier = recipe.Light <= 0f ? 1f : recipe.Light;
                relic.healEveryKills = recipe.HealEvery;
                relic.healAmount = recipe.HealAmount;
                relic.healthDrainPerSecond = recipe.Drain;
                relic.damageTakenMultiplier = recipe.DamageTaken <= 0f ? 1f : recipe.DamageTaken;
                relic.blockCharges = recipe.Block;
                relic.disableRegen = recipe.NoRegen;

                EditorUtility.SetDirty(relic);
                result.Add(relic);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        static Recipe[] BuildRecipes()
        {
            return new[]
            {
                new Recipe
                {
                    Id = "lens", Name = "Kırık Lens", Icon = "ricon_lens", Hex = "#FFC447",
                    Boon = "Hasarın +%35",
                    Cost = "Işığın %40 kısalır — düşmanı geç görürsün",
                    Mods = new[] { (Stat.Damage, 0f, 0.35f) },
                    Light = 0.6f
                },
                new Recipe
                {
                    Id = "cekirdek", Name = "Aç Çekirdek", Icon = "ricon_cekirdek", Hex = "#2EE6FF",
                    Boon = "Tecrübe +%60 — çok daha hızlı büyürsün",
                    Cost = "Azami canın -%30",
                    Mods = new[] { (Stat.XpGain, 0f, 0.60f), (Stat.MaxHealth, 0f, -0.30f) }
                },
                new Recipe
                {
                    Id = "miknatis", Name = "Ters Mıknatıs", Icon = "ricon_miknatis", Hex = "#7CFFB2",
                    Boon = "Toplama yarıçapı ×3, altın +%25",
                    Cost = "Hareket hızın -%20",
                    Mods = new[]
                    {
                        (Stat.PickupRadius, 0f, 2.0f),
                        (Stat.GoldGain, 0f, 0.25f),
                        (Stat.MoveSpeed, 0f, -0.20f)
                    }
                },
                new Recipe
                {
                    Id = "kan", Name = "Kan Devresi", Icon = "ricon_kan", Hex = "#FF3B6B",
                    Boon = "Her 12 öldürmede 1 can",
                    Cost = "Saniyede yarım can sızar — durmak ölüm",
                    HealEvery = 12, HealAmount = 1f, Drain = 0.5f
                },
                new Recipe
                {
                    Id = "yuk", Name = "Aşırı Yük", Icon = "ricon_yuk", Hex = "#FFE066",
                    Boon = "Atış hızın +%45",
                    Cost = "Aldığın hasar +%30",
                    Mods = new[] { (Stat.FireRate, 0f, 0.45f) },
                    DamageTaken = 1.30f
                },
                new Recipe
                {
                    Id = "cam", Name = "Cam Zırh", Icon = "ricon_cam", Hex = "#9BD4FF",
                    Boon = "İlk 3 vuruşu tamamen yutar",
                    Cost = "Kırıldıktan sonra aldığın hasar +%25",
                    Block = 3, DamageTaken = 1.25f
                },
                new Recipe
                {
                    Id = "yanki", Name = "Yankı Taşı", Icon = "ricon_yanki", Hex = "#C08BFF",
                    Boon = "Alan etkisi +%40, mermi sayısı +1",
                    Cost = "Atış hızın -%25",
                    Mods = new[]
                    {
                        (Stat.Area, 0f, 0.40f),
                        (Stat.ProjectileCount, 1f, 0f),
                        (Stat.FireRate, 0f, -0.25f)
                    }
                },
                new Recipe
                {
                    Id = "sonuk", Name = "Sönük Yıldız", Icon = "ricon_sonuk", Hex = "#FFC447",
                    Boon = "Altın ×2, tecrübe +%20",
                    Cost = "Zırhın 3 azalır ve can yenilenmesi durur",
                    Mods = new[]
                    {
                        (Stat.GoldGain, 0f, 1.0f),
                        (Stat.XpGain, 0f, 0.20f),
                        (Stat.Armor, -3f, 0f)
                    },
                    NoRegen = true
                }
            };
        }
    }
}
