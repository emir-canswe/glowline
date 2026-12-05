using Akim.Core;
using Akim.Pooling;
using UnityEngine;

namespace Akim.Feel
{
    /// <summary>
    /// Tek seferlik gorsel efekt (vurus kivilcimi, olum patlamasi).
    /// Partikul sistemi varsa onu oynatir; yoksa sprite'i buyutup soldurur.
    /// Omru bitince kendini havuza iade eder.
    /// </summary>
    public class OneShotEffect : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        public ParticleSystem particles;

        [Header("Sprite animasyonu")]
        public float duration = 0.3f;
        public float startScale = 0.4f;
        public float endScale = 1.5f;
        [Tooltip("Baslangicta eklenen rastgele donme.")]
        public bool randomRotation = true;

        Transform tf;
        float timer;
        bool running;
        Color color = Color.white;
        float sizeMultiplier = 1f;
        PoolRegistry pools;

        void Awake()
        {
            tf = transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (particles == null) particles = GetComponentInChildren<ParticleSystem>();
        }

        public void Play(Color tint, float size = 1f)
        {
            color = tint;
            sizeMultiplier = Mathf.Max(0.1f, size);
            timer = 0f;
            running = true;

            if (randomRotation) tf.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
                spriteRenderer.transform.localScale = Vector3.one * (startScale * sizeMultiplier);
            }

            if (particles != null)
            {
                var main = particles.main;
                main.startColor = color;

                // zerreler efektin buyuklugune gore olceklenir: kucuk bir vurus ile
                // dev bir patlama ayni boyutta parcacik savurmamali
                var shape = particles.shape;
                shape.radius = 0.12f * sizeMultiplier;

                particles.transform.localScale = Vector3.one * Mathf.Clamp(sizeMultiplier, 0.4f, 3f);

                particles.Clear();
                particles.Play();
            }
        }

        void Update()
        {
            if (!running) return;

            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / duration);

            if (spriteRenderer != null)
            {
                float s = Mathf.LerpUnclamped(startScale, endScale, Utils.Tweener.Evaluate(t, Utils.Ease.OutCubic));
                spriteRenderer.transform.localScale = Vector3.one * (s * sizeMultiplier);

                var c = color;
                c.a = 1f - t;
                spriteRenderer.color = c;
            }

            if (t >= 1f)
            {
                running = false;
                if (pools == null) pools = Services.Get<PoolRegistry>();
                if (pools != null) pools.Despawn(gameObject);
                else gameObject.SetActive(false);
            }
        }

        public void OnSpawned() { running = true; }
        public void OnDespawned() { running = false; }
    }
}
