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
    /// Tekillik kuresi: suzulurken cevresindeki dusmanlari merkeze ceker,
    /// sure dolunca buyuk bir patlamayla yok olur.
    /// </summary>
    public class Singularity : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        [Tooltip("Kurenin kendi donme hizi (gorsel).")]
        public float spinSpeed = 120f;

        readonly List<EnemyBase> buffer = new List<EnemyBase>(64);

        Vector2 direction;
        float speed;
        float radius;
        float duration;
        float pullForce;
        float damage;
        StatBlock stats;
        GameObject blastEffect;

        float timer;
        bool live;

        public bool IsLive => live;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Launch(Vector2 direction, float speed, float radius, float duration,
                           float pullForce, float damage, StatBlock stats, GameObject blastEffect)
        {
            this.direction = direction.normalized;
            this.speed = speed;
            this.radius = radius;
            this.duration = duration;
            this.pullForce = pullForce;
            this.damage = damage;
            this.stats = stats;
            this.blastEffect = blastEffect;

            timer = 0f;
            live = true;

            if (spriteRenderer != null)
                spriteRenderer.transform.localScale = Vector3.one * (radius * 0.9f);
        }

        void Update()
        {
            if (!live) return;

            float dt = Time.deltaTime;
            timer += dt;

            transform.position += (Vector3)(direction * (speed * dt));

            if (spriteRenderer != null)
                spriteRenderer.transform.Rotate(0f, 0f, spinSpeed * dt);

            PullEnemies(dt);

            if (timer >= duration) Implode();
        }

        void PullEnemies(float dt)
        {
            var enemies = Services.Get<EnemyManager>();
            if (enemies == null) return;

            Vector2 center = transform.position;

            buffer.Clear();
            enemies.QueryRadius(center, radius, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                var enemy = buffer[i];
                if (enemy == null || !enemy.IsAlive) continue;

                Vector2 delta = center - enemy.Position;
                float distance = delta.magnitude;
                if (distance < 0.05f) continue;

                // merkeze yaklastikca cekim guclenir
                float strength = pullForce * (1f - Mathf.Clamp01(distance / radius));
                enemy.transform.position += (Vector3)(delta / distance * (strength * dt));
            }
        }

        void Implode()
        {
            if (!live) return;
            live = false;

            Vector2 center = transform.position;
            var enemies = Services.Get<EnemyManager>();

            if (enemies != null)
                AreaDamage.Apply(enemies, buffer, center, radius * 1.15f, damage, stats, 2f);

            var pools = Services.Get<PoolRegistry>();

            if (blastEffect != null && pools != null)
            {
                var go = pools.Spawn(blastEffect, center);
                go?.GetComponent<OneShotEffect>()?.Play(new Color(0.78f, 0.49f, 1f, 1f), radius * 2.4f);
            }

            Services.Get<CameraShake>()?.Shake(0.3f, 0.25f);
            AudioManager.Trigger(SfxId.SingularityImplode);

            if (pools != null) pools.Despawn(gameObject);
            else gameObject.SetActive(false);
        }

        public void OnSpawned() { live = true; }
        public void OnDespawned() { live = false; }
    }
}
