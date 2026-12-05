using System.Collections.Generic;
using Akim.Core;
using Akim.Player;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// SIFIR'in ucuncu fazinda cikardigi karanlik kopya.
    ///
    /// Oyuncunun hareketini GECIKMEYLE taklit eder: ne yaparsan birkac saniye
    /// sonra sana geri doner. Kendi build'ine karsi savasma fikrinin en ucuz ama
    /// en etkili hali — kopya senin kadar hizli, senin kadar oynak.
    ///
    /// Aci bir sekilde: kacmak ise yaramaz, cunku kopya da kaciyor. Durup
    /// karsilamak gerekir.
    /// </summary>
    public class MirrorClone : MonoBehaviour
    {
        struct Sample
        {
            public Vector2 Position;
            public float Time;
        }

        public SpriteRenderer spriteRenderer;

        [Header("Taklit")]
        [Tooltip("Oyuncunun hareketini kac saniye gecikmeyle tekrarlar.")]
        public float delay = 1.1f;
        [Tooltip("Kopyanin oyuncudan ne kadar uzakta dogacagi (acisal kayma).")]
        public float angularOffset;

        [Header("Saldiri")]
        public float fireInterval = 1.3f;
        public float bulletSpeed = 5.5f;
        public float bulletDamage = 13f;
        public float contactDamage = 16f;
        public float contactInterval = 0.8f;

        [Header("Omur")]
        public float lifetime = 14f;

        readonly Queue<Sample> trail = new Queue<Sample>(128);

        PlayerController player;
        Transform tf;
        float fireTimer;
        float contactTimer;
        float age;
        bool live;

        public bool IsLive => live;

        void Awake()
        {
            tf = transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Spawn(Sprite sprite, Color tint, float size, float angleOffset)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
                spriteRenderer.color = tint;
                spriteRenderer.transform.localScale = Vector3.one * size;
            }

            angularOffset = angleOffset;
            fireTimer = Random.Range(0f, fireInterval);
            contactTimer = 0f;
            age = 0f;
            trail.Clear();
            live = true;

            player = Services.Get<PlayerController>();
            if (player != null)
            {
                // dogarken oyuncunun etrafinda bir noktada belir
                Vector2 offset = Mathx.Rotate(Vector2.up, angularOffset) * 3.5f;
                tf.position = player.Position + offset;
            }
        }

        void Update()
        {
            if (!live) return;

            float dt = Time.deltaTime;
            age += dt;

            if (age >= lifetime)
            {
                Dismiss();
                return;
            }

            if (player == null) player = Services.Get<PlayerController>();
            if (player == null || player.Health == null || !player.Health.IsAlive) return;

            RecordAndReplay(dt);
            TickFire(dt);
            TickContact(dt);
        }

        void RecordAndReplay(float dt)
        {
            float now = Time.time;
            trail.Enqueue(new Sample { Position = player.Position, Time = now });

            // gecikme suresinden eski ornegi hedef al
            Sample target = default;
            bool found = false;

            while (trail.Count > 0 && now - trail.Peek().Time >= delay)
            {
                target = trail.Dequeue();
                found = true;
            }

            if (!found) return;

            // kopya oyuncunun gecmisteki konumunun etrafinda dolanir
            Vector2 offset = Mathx.Rotate(Vector2.up, angularOffset) * 2.2f;
            Vector2 wanted = target.Position + offset;

            Vector2 pos = tf.position;
            Vector2 delta = wanted - pos;
            if (delta.sqrMagnitude < 0.0001f) return;

            // oyuncunun hizina yakin hizda takip: kacilamaz ama anlik da degil
            float speed = player.Stats.Get(Combat.Stat.MoveSpeed) * 0.95f;
            tf.position = pos + delta.normalized * Mathf.Min(speed * dt, delta.magnitude);

            if (spriteRenderer != null)
                spriteRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathx.AngleFor(delta.normalized));
        }

        void TickFire(float dt)
        {
            fireTimer -= dt;
            if (fireTimer > 0f) return;
            fireTimer = fireInterval;

            Vector2 origin = tf.position;
            Vector2 dir = (player.Position - origin).normalized;
            if (dir.sqrMagnitude < 0.0001f) return;

            var config = Services.Get<GameManager>()?.Config;
            var projectiles = Services.Get<Weapons.ProjectileManager>();
            if (config == null || projectiles == null || config.enemyProjectilePrefab == null) return;

            var spec = Weapons.ProjectileSpec.Basic(config.enemyProjectilePrefab, origin, dir,
                bulletSpeed, bulletDamage, false, 6f, 0, 0.4f);
            spec.Hostile = true;
            projectiles.Fire(spec);
        }

        void TickContact(float dt)
        {
            if (contactTimer > 0f) { contactTimer -= dt; return; }
            if (!Mathx.WithinRange(tf.position, player.Position, 0.5f + player.Radius)) return;

            contactTimer = contactInterval;
            player.Health.TakeDamage(new Combat.DamageInfo(contactDamage, player.Position));
        }

        public void Dismiss()
        {
            if (!live) return;
            live = false;

            var config = Services.Get<GameManager>()?.Config;
            var pools = Services.Get<Pooling.PoolRegistry>();
            if (config != null && pools != null && config.deathBurstPrefab != null)
            {
                pools.Spawn(config.deathBurstPrefab, tf.position)
                     ?.GetComponent<Feel.OneShotEffect>()
                     ?.Play(new Color(0.55f, 0.36f, 0.96f), 1.6f);
            }

            Destroy(gameObject);
        }
    }
}
