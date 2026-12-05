using Akim.Audio;
using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Feel;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Yere birakilan tek mayin. Kisa bir kurulum suresinden sonra silahlanir;
    /// yakinina dusman girince veya omru dolunca patlar.
    /// </summary>
    public class LightMine : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        [Tooltip("Birakildiktan sonra silahlanma suresi.")]
        public float armDelay = 0.35f;
        [Tooltip("Dusman taramasi araligi (saniye). Her kare taramaya gerek yok.")]
        public float scanInterval = 0.12f;

        readonly List<EnemyBase> buffer = new List<EnemyBase>(32);

        float damage;
        float blastRadius;
        float triggerRadius;
        float lifetime;
        float knockback;
        StatBlock stats;
        GameObject blastEffect;

        float armTimer;
        float scanTimer;
        bool live;

        public bool IsLive => live;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Arm(float damage, float blastRadius, float triggerRadius, float lifetime,
                        float knockback, StatBlock stats, GameObject blastEffect)
        {
            this.damage = damage;
            this.blastRadius = blastRadius;
            this.triggerRadius = triggerRadius;
            this.lifetime = lifetime;
            this.knockback = knockback;
            this.stats = stats;
            this.blastEffect = blastEffect;

            armTimer = armDelay;
            scanTimer = 0f;
            live = true;

            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 1f, 1f, 0.55f);
        }

        void Update()
        {
            if (!live) return;

            float dt = Time.deltaTime;
            lifetime -= dt;

            if (armTimer > 0f)
            {
                armTimer -= dt;
                if (armTimer <= 0f && spriteRenderer != null)
                    spriteRenderer.color = Color.white;   // silahlandi
                return;
            }

            if (lifetime <= 0f)
            {
                Detonate();
                return;
            }

            scanTimer -= dt;
            if (scanTimer > 0f) return;
            scanTimer = scanInterval;

            var enemies = Services.Get<EnemyManager>();
            if (enemies == null) return;

            buffer.Clear();
            enemies.QueryRadius(transform.position, triggerRadius, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                var enemy = buffer[i];
                if (enemy == null || !enemy.IsAlive) continue;
                if (!Mathx.WithinRange(transform.position, enemy.Position, triggerRadius + enemy.Radius)) continue;

                Detonate();
                return;
            }
        }

        public void Detonate()
        {
            if (!live) return;
            live = false;

            Vector2 center = transform.position;
            var enemies = Services.Get<EnemyManager>();

            if (enemies != null)
                AreaDamage.Apply(enemies, buffer, center, blastRadius, damage, stats, knockback);

            var pools = Services.Get<PoolRegistry>();

            if (blastEffect != null && pools != null)
            {
                var go = pools.Spawn(blastEffect, center);
                go?.GetComponent<OneShotEffect>()?.Play(new Color(1f, 0.85f, 0.35f, 1f), blastRadius * 2f);
            }

            Services.Get<CameraShake>()?.Shake(0.18f, 0.16f);
            AudioManager.Trigger(SfxId.MineExplode, 0.7f);

            if (pools != null) pools.Despawn(gameObject);
            else gameObject.SetActive(false);
        }

        public void OnSpawned() { live = true; }
        public void OnDespawned() { live = false; }
    }
}
