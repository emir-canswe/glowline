using Akim.Core;
using Akim.Player;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// Yerde kalan tehlike alani (Pas Devi'nin asidi, boss'un biraktigi iz).
    /// Icindeki oyuncuyu yavaslatir ve surekli can eritir.
    ///
    /// Oyuncuya degil ARENAYA tehdit ekler: "nereye basacagim" sorusunu dogurur.
    /// </summary>
    public class HazardArea : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;

        [Header("Etki")]
        public float lifetime = 6f;
        public float damagePerSecond = 7f;
        [Tooltip("Icindeyken hareket hizi carpani.")]
        [Range(0.2f, 1f)] public float slowFactor = 0.6f;
        public Color tint = new Color(0.62f, 0.90f, 0.16f, 0.75f);

        [Header("Belirme")]
        public float fadeInTime = 0.25f;

        float radius;
        float timer;
        bool live;
        PlayerController player;
        PoolRegistry pools;

        public bool IsLive => live;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Activate(float diameter)
        {
            radius = Mathf.Max(0.3f, diameter * 0.5f);
            timer = 0f;
            live = true;

            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localScale = Vector3.one * diameter;
                spriteRenderer.color = new Color(tint.r, tint.g, tint.b, 0f);
            }
        }

        void Update()
        {
            if (!live) return;

            float dt = Time.deltaTime;
            timer += dt;

            if (spriteRenderer != null)
            {
                float alpha = timer < fadeInTime
                    ? Mathf.Lerp(0f, tint.a, timer / fadeInTime)
                    : Mathf.Lerp(tint.a, 0f, Mathf.Clamp01((timer - fadeInTime) / Mathf.Max(0.01f, lifetime - fadeInTime)));
                spriteRenderer.color = new Color(tint.r, tint.g, tint.b, alpha);
            }

            if (timer >= lifetime)
            {
                live = false;
                if (pools == null) pools = Services.Get<PoolRegistry>();
                if (pools != null) pools.Despawn(gameObject);
                else gameObject.SetActive(false);
                return;
            }

            if (timer < fadeInTime) return;   // henuz etkin degil

            if (player == null) player = Services.Get<PlayerController>();
            if (player == null || player.Health == null || !player.Health.IsAlive) return;

            if (!Mathx.WithinRange(transform.position, player.Position, radius + player.Radius)) return;

            player.Health.Drain(damagePerSecond * dt);
            player.ApplySlow(slowFactor);
        }

        public void OnSpawned() { live = true; }
        public void OnDespawned() { live = false; }
    }
}
