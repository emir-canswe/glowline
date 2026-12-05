using Akim.Core;
using Akim.Data;
using Akim.Pooling;
using TMPro;
using UnityEngine;

namespace Akim.Feel
{
    /// <summary>
    /// GameEvents.DamageDealt'i dinler, havuzdan yazi cikarir ve hepsini tek dongude surer.
    /// Ayni noktada ust uste yazi birikmesin diye kucuk bir rastgele kaydirma uygular.
    /// </summary>
    public class DamageTextSpawner : MonoBehaviour
    {
        [Tooltip("Bu degerin altindaki hasarlar yazi olusturmaz (ekran kalabaligini onler).")]
        public float minimumDamage = 0f;
        [Tooltip("Ayni karede en fazla kac yazi cikabilir.")]
        public int maxPerFrame = 4;
        [Tooltip("Ekranda ayni anda en fazla kac yazi. Sinirsizken gec oyunda 300+ TMP nesnesi telefonu kasiyordu; kritikler sinirda da cikar.")]
        public int maxAlive = 48;

        readonly System.Collections.Generic.List<DamageText> active = new System.Collections.Generic.List<DamageText>(64);

        GameConfig config;
        PoolRegistry pools;
        int spawnedThisFrame;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<DamageTextSpawner>() == this) Services.Unregister<DamageTextSpawner>();
        }

        void Start()
        {
            config = Services.Get<GameManager>()?.Config;
            pools = Services.Get<PoolRegistry>();
        }

        void OnEnable()
        {
            GameEvents.DamageDealt += OnDamage;
        }

        void OnDisable()
        {
            GameEvents.DamageDealt -= OnDamage;
        }

        [Header("Vurus kivilcimi")]
        [Tooltip("Ayni karede en fazla kac kivilcim cikabilir.")]
        public int maxSparksPerFrame = 14;
        public Color sparkColor = new Color(1f, 0.88f, 0.4f);
        public Color critSparkColor = Color.white;

        int sparksThisFrame;
        CameraShake shake;

        /// <summary>
        /// Her isabette kivilcim. Prefab bastan beri uretilip havuza aliniyordu
        /// ama HICBIR YERDE dogurulmuyordu: mermi dusmana carptiginda ekranda
        /// hicbir sey olmuyordu.
        /// </summary>
        void SpawnSpark(Vector2 position, bool crit)
        {
            if (sparksThisFrame >= maxSparksPerFrame) return;
            if (config == null || pools == null || config.hitSparkPrefab == null) return;

            var go = pools.Spawn(config.hitSparkPrefab, position);
            var fx = go != null ? go.GetComponent<OneShotEffect>() : null;
            if (fx == null) return;

            fx.Play(crit ? critSparkColor : sparkColor, crit ? 1.5f : 1f);
            sparksThisFrame++;

            // Kritik vurus hafifce sarsar: "bu farkliydi" hissi.
            if (crit)
            {
                if (shake == null) shake = Services.Get<CameraShake>();
                shake?.Shake(0.16f, 0.1f);
            }
        }

        void OnDamage(float amount, Vector2 position, bool crit)
        {
            if (config == null) config = Services.Get<GameManager>()?.Config;
            if (pools == null) pools = Services.Get<PoolRegistry>();

            SpawnSpark(position, crit);

            if (amount < minimumDamage) return;
            if (spawnedThisFrame >= maxPerFrame) return;
            if (active.Count >= maxAlive && !(crit && active.Count < maxAlive + 12)) return;
            if (config == null) config = Services.Get<GameManager>()?.Config;
            if (pools == null) pools = Services.Get<PoolRegistry>();
            if (config == null || pools == null || config.damageTextPrefab == null) return;

            Vector2 offset = new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(0f, 0.2f));
            var go = pools.Spawn(config.damageTextPrefab, position + offset);
            if (go == null) return;

            var text = go.GetComponent<DamageText>();
            if (text == null) return;

            text.Show(amount, crit);
            active.Add(text);
            spawnedThisFrame++;
        }

        void LateUpdate()
        {
            spawnedThisFrame = 0;
            sparksThisFrame = 0;
            float dt = Time.unscaledDeltaTime;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var t = active[i];
                if (t == null) { active.RemoveAt(i); continue; }
                if (!t.Tick(dt))
                {
                    active.RemoveAt(i);
                    pools?.Despawn(t.gameObject);
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < active.Count; i++)
                if (active[i] != null) pools?.Despawn(active[i].gameObject);
            active.Clear();
        }
    }
}
