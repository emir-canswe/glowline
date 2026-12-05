using UnityEngine;

namespace Akim.Data
{
    /// <summary>
    /// Dusmanin HAREKET/SALDIRI kalibi. Kalkan, aura, yansitma gibi ozellikler
    /// bundan bagimsiz alanlardir; boylece istenen ozellik istenen kalipla birlesir
    /// (orn. kalkanli bir atilimci yapmak icin kod yazmaya gerek yok).
    /// </summary>
    public enum EnemyBehaviour
    {
        /// <summary>Duz takip. Kuf.</summary>
        Chase = 0,
        /// <summary>Menzile girince telgraf -> atilim -> yorgunluk. Tirmik.</summary>
        Dasher = 1,
        /// <summary>Olunce kucuk kopyalara bolunur. Mitoz.</summary>
        Splitter = 2,
        /// <summary>Mesafeyi korur, mermi atar. Tukuruk.</summary>
        Ranged = 3,
        /// <summary>Sabit durur, yavru dogurur. Kulucka.</summary>
        Nest = 4,
        /// <summary>Temas edince yapisir, can emer. Suluk.</summary>
        Leech = 5
    }

    [CreateAssetMenu(fileName = "EnemyData_", menuName = "AKIM/Dusman", order = 10)]
    public class EnemyData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "kuf";
        public string displayName = "Kuf";
        public Sprite sprite;
        [Tooltip("Sprite'in uzerine carpilan renk. Beyaz = cizimin kendi rengi.")]
        public Color tint = Color.white;
        [Tooltip("Dunya biriminde gorsel buyuklugu.")]
        public float visualSize = 0.9f;
        [Tooltip("Carpisma yaricapi (dunya birimi).")]
        public float radius = 0.4f;

        [Header("Istatistik")]
        public float maxHealth = 10f;
        public float moveSpeed = 1.8f;
        public float contactDamage = 8f;
        [Tooltip("Temas hasari arasindaki en kisa sure.")]
        public float contactInterval = 0.6f;
        public int xpValue = 1;
        public int goldValue = 0;
        [Tooltip("Altin dusurme ihtimali 0..1")]
        [Range(0f, 1f)] public float goldChance = 0.08f;

        [Header("Davranis")]
        public EnemyBehaviour behaviour = EnemyBehaviour.Chase;
        [Tooltip("Birbirini itme kuvveti. Yuksek = surunun ici daha acik.")]
        public float separation = 1f;
        [Tooltip("Hasar alinca geriye itilme miktari.")]
        public float knockbackResist = 0.5f;

        [Header("Atilim (Dasher)")]
        public float dashTriggerRange = 4.5f;
        public float dashTelegraph = 0.75f;
        public float dashSpeed = 13f;
        public float dashDuration = 0.35f;
        public float dashRest = 0.8f;

        [Header("Bolunme (Splitter)")]
        public EnemyData splitInto;
        public int splitCount = 2;
        [Tooltip("Kac kez bolunebilir. 0 = artik bolunmez.")]
        public int splitGenerations = 2;
        [Tooltip("Her nesilde boyut ve can carpani.")]
        public float splitScale = 0.65f;

        [Header("Menzilli (Ranged)")]
        public GameObject projectilePrefab;
        [Tooltip("Ates acma menzili.")]
        public float attackRange = 6.5f;
        [Tooltip("Iki atis arasi sure.")]
        public float attackInterval = 2.2f;
        [Tooltip("Bu mesafeden yakina gelmemeye calisir.")]
        public float keepDistance = 4.6f;
        public float projectileSpeed = 5.5f;
        public float projectileDamage = 9f;
        public float projectileSize = 0.4f;
        [Tooltip("Tek atista cikan mermi sayisi (yelpaze).")]
        public int projectileCount = 1;
        [Tooltip("Mermiler arasi aci (derece).")]
        public float projectileSpread = 0f;
        [Tooltip("Ates etmeden once parlayarak uyarma suresi. Oyuncu kacabilsin diye.")]
        public float attackTelegraph = 0.35f;

        [Header("Suluk (Leech)")]
        [Tooltip("Yapisikken saniyede emdigi can.")]
        public float drainPerSecond = 6f;
        [Tooltip("Oyuncu bu kadar yol alinca suluk dusser.")]
        public float detachDistance = 2.4f;

        [Header("Kulucka (Nest)")]
        [Tooltip("Dogurdugu dusman turu.")]
        public EnemyData spawnEnemy;
        public float spawnInterval = 4f;
        public int spawnCount = 3;
        [Tooltip("Bu yuvanin toplam dogurabilecegi en fazla yavru.")]
        public int maxSpawned = 18;

        [Header("Kalkan")]
        [Tooltip("Onden gelen hasarin ne kadari engellenir. 0.9 = %90 azalir.")]
        [Range(0f, 0.98f)] public float frontalDamageReduction = 0f;
        [Tooltip("Kalkanin kapsadigi aci (derece). 120 = onunde genis bir yay.")]
        [Range(0f, 180f)] public float shieldArc = 120f;

        [Header("Aura (Karartı)")]
        [Tooltip("0'dan buyukse oyuncu bu yaricapta iken silah menzili kisalir.")]
        public float auraRadius = 0f;
        [Tooltip("Menzilin ne kadarini kisar. 0.3 = %30.")]
        [Range(0f, 0.8f)] public float auraRangePenalty = 0.3f;

        [Header("Elit")]
        public bool isElite = false;
        [Tooltip("Olunce sandik dusurur.")]
        public bool dropsChest = false;
        [Tooltip("Duz ucan mermileri geri yansitir. (Yansima)")]
        public bool reflectsProjectiles = false;

        [Header("Olum")]
        public Color deathParticleColor = new Color(0.55f, 0.36f, 0.96f, 1f);
        [Tooltip("Olunce birakilan tehlike alani prefab'i (Pas Devi'nin asidi).")]
        public GameObject deathHazardPrefab;
    }
}
