using UnityEngine;

namespace Akim.Data
{
    public enum BossKind
    {
        /// <summary>SALTER — donen lazer kollari, sok halkalari, surü cagirma.</summary>
        Breaker = 0,
        /// <summary>KORO — uc bagli kure. (sonraki)</summary>
        Choir = 1,
        /// <summary>SULUK KRALICE — gomulme, hat hucumu, yavrulama. (sonraki)</summary>
        Queen = 2,
        /// <summary>SIFIR — mutlak karanlik. (sonraki)</summary>
        Zero = 3
    }

    [CreateAssetMenu(fileName = "BossData_", menuName = "AKIM/Boss", order = 15)]
    public class BossData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "salter";
        public string displayName = "SALTER";
        [TextArea(2, 3)] public string subtitle = "Devre Mahallesi'nin bekcisi";
        public BossKind kind = BossKind.Breaker;
        public Sprite sprite;
        public Color tint = Color.white;
        [Tooltip("Dunya biriminde boyutu. Boss ekrani doldurmali.")]
        public float visualSize = 3.4f;
        public float radius = 1.5f;

        [Header("Istatistik")]
        public float maxHealth = 1400f;
        public float contactDamage = 24f;
        public float moveSpeed = 0.85f;
        public int xpValue = 150;
        public int goldValue = 80;

        [Header("Ne zaman gelir")]
        [Tooltip("Kosunun kacinci dakikasinda cikar.")]
        public float spawnMinute = 5f;
        [Tooltip("Boss sahnedeyken normal dalgalar duraklasin mi?")]
        public bool pauseWaves = true;

        [Header("Ofke")]
        [Tooltip("Can bu oranin altina dusunce ofkelenir.")]
        [Range(0.05f, 0.9f)] public float enrageAt = 0.4f;
        [Tooltip("Ofkelenince saldiri temposu bu kadar hizlanir.")]
        public float enrageSpeedMultiplier = 1.7f;

        [Header("Saldiri temposu")]
        [Tooltip("Lazer kollarinin donus hizi (derece/sn).")]
        public float armSweepSpeed = 42f;
        public float armSweepDuration = 6.5f;
        public float armDamage = 18f;
        public float armLength = 7.5f;
        public float armWidth = 0.42f;

        [Tooltip("Sok halkasi fazinin suresi.")]
        public float ringPhaseDuration = 5f;
        public float ringInterval = 1.3f;
        public float ringSpeed = 6f;
        public float ringDamage = 20f;
        [Tooltip("Halkadaki bosluk acisi — oyuncu buradan gecer.")]
        public float ringGapAngle = 55f;

        [Tooltip("Cagirma fazinin suresi.")]
        public float summonPhaseDuration = 3.5f;
        public EnemyData summonEnemy;
        public int summonCount = 12;

        [Header("Prefab'lar")]
        [Tooltip("Sahneye konulacak boss prefab'i (BossBase turevi tasimali).")]
        public GameObject prefab;
        public GameObject shockRingPrefab;
        public GameObject armPrefab;

        [Header("Gorsel")]
        public Color deathParticleColor = new Color(1f, 0.42f, 0f, 1f);
    }
}
