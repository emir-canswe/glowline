using System.Collections.Generic;
using UnityEngine;

namespace Akim.Data
{
    [System.Serializable]
    public class SpawnEntry
    {
        public EnemyData enemy;
        [Tooltip("Bu dusmanin havuza girdigi dakika.")]
        public float fromMinute = 0f;
        [Tooltip("Bu dusmanin havuzdan ciktigi dakika. 0 = hic cikmaz.")]
        public float untilMinute = 0f;
        [Tooltip("Havuzdaki agirligi.")]
        public float weight = 1f;
    }

    [CreateAssetMenu(fileName = "GameConfig", menuName = "AKIM/Oyun Ayarlari", order = 0)]
    public class GameConfig : ScriptableObject
    {
        [Header("Prefab'lar")]
        public GameObject playerPrefab;
        public GameObject enemyPrefab;
        public GameObject projectilePrefab;
        public GameObject orbitBladePrefab;
        public GameObject xpGemPrefab;
        public GameObject goldCoinPrefab;
        public GameObject damageTextPrefab;
        public GameObject hitSparkPrefab;
        public GameObject deathBurstPrefab;
        public GameObject chestPrefab;
        public GameObject chainArcPrefab;
        public GameObject beamPrefab;
        public GameObject minePrefab;
        public GameObject singularityPrefab;
        public GameObject dronePrefab;
        public GameObject hazardPrefab;
        [Tooltip("Dusmanlarin attigi asit/karanlik mermisi.")]
        public GameObject enemyProjectilePrefab;

        [Header("Boss prefab'lari")]
        public GameObject breakerBossPrefab;
        public GameObject choirBossPrefab;
        public GameObject queenBossPrefab;
        public GameObject zeroBossPrefab;
        public GameObject shockRingPrefab;
        public GameObject bossArmPrefab;

        [Header("Ses")]
        [Tooltip("SfxId -> klip eslemesi. Bos birakilabilir; sesler sessizce atlanir.")]
        public Akim.Audio.AudioBank audioBank;
        [Tooltip("Oyun ici dongulu muzik (tools/audio/gen_audio.py).")]
        public AudioClip musicGame;
        [Tooltip("Ana menu muzigi.")]
        public AudioClip musicMenu;
        [Tooltip("Boss savasi muzigi.")]
        public AudioClip musicBoss;

        [Header("Efektler (cila)")]
        [Tooltip("Seviye atlama / kombo odulunde aractan yayilan halka.")]
        public GameObject levelPulsePrefab;
        [Tooltip("Olumde kisa, parlak patlama flasi.")]
        public GameObject deathFlashPrefab;

        [Header("Karakterler")]
        public List<CharacterData> characters = new List<CharacterData>();

        [Header("Kalici ilerleme")]
        public List<MetaUpgradeData> metaUpgrades = new List<MetaUpgradeData>();

        [Header("Sefer")]
        [Tooltip("order alanina gore sirayla acilir.")]
        public List<LevelData> levels = new List<LevelData>();

        [Header("Boss'lar")]
        [Tooltip("spawnMinute degerine gore sirayla gelirler.")]
        public List<BossData> bosses = new List<BossData>();

        [Header("Yukseltme havuzu")]
        public List<UpgradeData> upgrades = new List<UpgradeData>();

        [Tooltip("Kosu boyunca suren, bedeli olan gucler.")]
        public List<RelicData> relics = new List<RelicData>();

        [Tooltip("Sonsuz modda kalinti teklifi yapilan dakikalar. Sefer kendi suresini kullanir.")]
        public List<float> relicOfferMinutes = new List<float> { 4f, 9f, 14f, 19f };
        [Tooltip("Seviye atlayinca kac kart gosterilir.")]
        public int cardsPerLevelUp = 3;
        [Tooltip("Ayni anda tasinabilecek silah sayisi.")]
        public int weaponSlots = 6;
        [Tooltip("Ayni anda tasinabilecek pasif sayisi.")]
        public int passiveSlots = 6;

        [Header("XP egrisi")]
        [Tooltip("next = a + b*level + c*level^2")]
        public float xpCurveA = 5f;
        public float xpCurveB = 4f;
        public float xpCurveC = 0.35f;

        [Header("Dusman dalgalari")]
        public List<SpawnEntry> spawnTable = new List<SpawnEntry>();
        [Tooltip("Saniyede dogan dusman sayisi (dakika 0).")]
        public float baseSpawnRate = 3.4f;
        [Tooltip("Her dakika spawn hizina eklenen miktar.")]
        public float spawnRatePerMinute = 1.8f;
        public float maxSpawnRate = 24f;
        [Tooltip("Ayni anda sahnede bulunabilecek en fazla dusman.")]
        public int maxAliveEnemies = 300;
        [Tooltip("Dusman canina her dakika eklenen carpan.")]
        public float enemyHealthPerMinute = 0.16f;
        [Tooltip("Dusman hasarina her dakika eklenen carpan.")]
        public float enemyDamagePerMinute = 0.07f;

        [Header("Spawn halkasi")]
        [Tooltip("Kameranin yarim yuksekliginin kaci kadar disarida doganlar.")]
        public float spawnRingPadding = 1.35f;
        [Tooltip("Bu kadar uzaga giden dusman geri cagirilir.")]
        public float despawnDistanceMultiplier = 2.6f;

        [Header("Kamera")]
        public float cameraSize = 7.2f;
        [Tooltip("Ekrana sigmasi gereken dunya genisligi. Dikey telefonda asil belirleyici bu.")]
        public float cameraWidth = 10f;
        public float cameraFollowSmoothing = 0.001f;

        [Header("Toplama")]
        public float magnetSpeed = 14f;
        [Tooltip("Kristalin oyuncuya yapisma mesafesi.")]
        public float collectDistance = 0.45f;

        [Header("Havuz on isitma")]
        public int prewarmEnemies = 160;
        public int prewarmProjectiles = 120;
        public int prewarmGems = 200;
        public int prewarmDamageText = 48;

        /// <summary>Verilen seviyeden bir sonrakine gecmek icin gereken XP.</summary>
        public int XpToNext(int level)
        {
            float v = xpCurveA + xpCurveB * level + xpCurveC * level * level;
            return Mathf.Max(3, Mathf.RoundToInt(v));
        }

        public float SpawnRateAt(float minutes)
        {
            return Mathf.Min(maxSpawnRate, baseSpawnRate + spawnRatePerMinute * minutes);
        }

        public float EnemyHealthMultiplier(float minutes) => 1f + enemyHealthPerMinute * minutes;
        public float EnemyDamageMultiplier(float minutes) => 1f + enemyDamagePerMinute * minutes;
    }
}
