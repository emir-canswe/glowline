using UnityEngine;

namespace Akim.Data
{
    /// <summary>Rezonans etiketi: ayni etiketten 3 parca toplayinca gizli bonus acilir.</summary>
    public enum ResonanceTag
    {
        None = 0,
        Akim,     // elektrik
        Isik,     // isik / alan
        Kinetik,  // fiziksel
        Bosluk    // void / cekim
    }

    public enum WeaponKind
    {
        /// <summary>En yakin hedefe mermi atar. Kivilcim Tabancasi.</summary>
        Projectile = 0,
        /// <summary>Oyuncunun etrafinda doner, temas hasari verir. Yorunge Bicaklari.</summary>
        Orbit = 1,
        /// <summary>Periyodik alan patlamasi + itme. Nabiz.</summary>
        Nova = 2,
        /// <summary>Hedeften hedefe atlayan yildirim. Zincir.</summary>
        Chain = 3,
        /// <summary>Oyuncudan bagimsiz hedef secen refakatci. Dron.</summary>
        Drone = 4,
        /// <summary>Surekli delici isin, hedefe yavasca doner. Fener.</summary>
        Beam = 5,
        /// <summary>Yuruyunce arkada mayin birakir. Isik Mayinlari.</summary>
        Mine = 6,
        /// <summary>Firlatilir, geri doner, iki yonde deler. Prizma Kirigi.</summary>
        Boomerang = 7,
        /// <summary>Dusmanlari ceken, sonra patlayan kure. Tekillik.</summary>
        Singularity = 8,
        /// <summary>Son saniyelerdeki oldurme sayisiyla guclenen halka. Yanki.</summary>
        Resonance = 9
    }

    [CreateAssetMenu(fileName = "WeaponData_", menuName = "AKIM/Silah", order = 20)]
    public class WeaponData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "kivilcim";
        public string displayName = "Kivilcim Tabancasi";
        [TextArea(2, 4)] public string description = "En yakin dusmana otomatik ates eder.";
        public Sprite icon;
        public ResonanceTag resonance = ResonanceTag.Kinetik;
        public WeaponKind kind = WeaponKind.Projectile;

        [Header("Seviye")]
        public int maxLevel = 5;
        [Tooltip("Bu silahin kart havuzuna girdigi en dusuk oyuncu seviyesi. Nadir silahlari geciktirir.")]
        public int minLevelInPool = 1;

        [Header("Hasar ve tempo")]
        public float damage = 6f;
        public float damagePerLevel = 2.5f;
        [Tooltip("Iki atis arasindaki saniye.")]
        public float cooldown = 0.85f;
        [Tooltip("Her seviyede cooldown'dan dusulen saniye.")]
        public float cooldownPerLevel = 0.07f;
        public float minCooldown = 0.12f;
        [Tooltip("Hedef arama menzili (dunya birimi).")]
        public float range = 7f;
        public float rangePerLevel = 0.4f;

        [Header("Mermi (Projectile)")]
        public GameObject projectilePrefab;
        public float projectileSpeed = 12f;
        public float projectileLife = 2.2f;
        public float projectileSize = 0.45f;
        public int projectileCount = 1;
        [Tooltip("Her kac seviyede bir +1 mermi. 0 = asla.")]
        public int extraProjectileEveryLevels = 3;
        [Tooltip("Coklu mermide toplam yayilim acisi (derece).")]
        public float spreadAngle = 14f;
        public int pierce = 0;
        public int piercePerLevel = 0;

        [Header("Yorunge (Orbit)")]
        public GameObject orbitPrefab;
        public int orbitCount = 1;
        [Tooltip("Her kac seviyede bir +1 bicak.")]
        public int extraOrbitEveryLevels = 2;
        public float orbitRadius = 1.8f;
        public float orbitRadiusPerLevel = 0.12f;
        public float orbitSpeed = 180f;
        public float orbitSize = 0.5f;
        [Tooltip("Ayni dusmana tekrar vurma araligi.")]
        public float orbitHitInterval = 0.45f;

        [Header("Alan (Nova / Tekillik / Yanki)")]
        [Tooltip("Etki yaricapi (dunya birimi).")]
        public float areaRadius = 2.6f;
        public float areaRadiusPerLevel = 0.3f;
        [Tooltip("Dusmanlari geriye itme kuvveti.")]
        public float knockback = 5f;
        [Tooltip("Alan efekti prefab'i (fx_ring tabanli).")]
        public GameObject areaEffectPrefab;

        [Header("Zincir")]
        [Tooltip("Ilk hedeften sonra kac dusmana atlar.")]
        public int chainCount = 1;
        [Tooltip("Her kac seviyede +1 zincir.")]
        public int extraChainEveryLevels = 1;
        [Tooltip("Bir sonraki hedefe atlama mesafesi.")]
        public float chainRange = 3.2f;
        [Tooltip("Her atlamada hasarin degisimi. 1.1 = her atlamada %10 artar.")]
        public float chainDamageFalloff = 1.1f;
        public GameObject chainEffectPrefab;

        [Header("Dron")]
        public GameObject dronePrefab;
        public int droneCount = 1;
        public int extraDroneEveryLevels = 3;
        public float droneOrbitRadius = 2.2f;
        public float droneOrbitSpeed = 55f;

        [Header("Isin (Fener)")]
        [Tooltip("Isinin hedefe donme hizi (derece/sn). Dusuk = daha zor nisanlanir.")]
        public float beamTurnSpeed = 95f;
        public float beamWidth = 0.35f;
        public float beamWidthPerLevel = 0.07f;
        [Tooltip("Ayni dusmana tekrar hasar verme araligi.")]
        public float beamTickInterval = 0.22f;
        public GameObject beamPrefab;

        [Header("Mayin")]
        public GameObject minePrefab;
        [Tooltip("Oyuncu bu kadar yol alinca bir mayin birakilir.")]
        public float mineDropDistance = 1.3f;
        public float mineLifetime = 7f;
        [Tooltip("Mayinin tetiklenme yaricapi.")]
        public float mineTriggerRadius = 0.7f;
        [Tooltip("Ayni anda yerde durabilecek en fazla mayin.")]
        public int maxActiveMines = 6;
        public int extraMineEveryLevels = 2;

        [Header("Bumerang")]
        [Tooltip("Geri donmeden once ilerledigi sure.")]
        public float boomerangOutTime = 0.55f;
        [Tooltip("Geri donuste hasar carpani.")]
        public float boomerangReturnBonus = 2f;

        [Header("Tekillik")]
        [Tooltip("Kurenin ilerleme hizi.")]
        public float singularitySpeed = 3.2f;
        [Tooltip("Patlamadan once gecen sure.")]
        public float singularityDuration = 2.2f;
        [Tooltip("Dusmanlari ice cekme kuvveti.")]
        public float singularityPull = 4.5f;
        public GameObject singularityPrefab;

        [Header("Yanki (Rezonans)")]
        [Tooltip("Combo sayaci bu sure icindeki oldurmeleri sayar.")]
        public float comboWindow = 3f;
        [Tooltip("Her oldurme basina hasar carpanina eklenen miktar.")]
        public float comboDamageStep = 0.12f;
        [Tooltip("Combo carpaninin tavani.")]
        public float comboMaxMultiplier = 3f;

        // --- seviyeye gore hesaplananlar ---
        public float AreaRadiusAt(int level) => areaRadius + areaRadiusPerLevel * (level - 1);
        public float BeamWidthAt(int level) => beamWidth + beamWidthPerLevel * (level - 1);

        public int ChainCountAt(int level)
        {
            int extra = extraChainEveryLevels > 0 ? (level - 1) / extraChainEveryLevels : 0;
            return Mathf.Max(1, chainCount + extra);
        }

        public int DroneCountAt(int level)
        {
            int extra = extraDroneEveryLevels > 0 ? (level - 1) / extraDroneEveryLevels : 0;
            return Mathf.Max(1, droneCount + extra);
        }

        public int MineCountAt(int level)
        {
            int extra = extraMineEveryLevels > 0 ? (level - 1) / extraMineEveryLevels : 0;
            return Mathf.Max(1, maxActiveMines + extra);
        }

        public float DamageAt(int level) => damage + damagePerLevel * (level - 1);
        public float CooldownAt(int level) => Mathf.Max(minCooldown, cooldown - cooldownPerLevel * (level - 1));
        public float RangeAt(int level) => range + rangePerLevel * (level - 1);
        public int PierceAt(int level) => pierce + piercePerLevel * (level - 1);

        public int ProjectileCountAt(int level)
        {
            int extra = extraProjectileEveryLevels > 0 ? (level - 1) / extraProjectileEveryLevels : 0;
            return Mathf.Max(1, projectileCount + extra);
        }

        public int OrbitCountAt(int level)
        {
            int extra = extraOrbitEveryLevels > 0 ? (level - 1) / extraOrbitEveryLevels : 0;
            return Mathf.Max(1, orbitCount + extra);
        }

        public float OrbitRadiusAt(int level) => orbitRadius + orbitRadiusPerLevel * (level - 1);
    }
}
