using Akim.Audio;
using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Feel;
using Akim.Player;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// Boss iskeleti: can, fazlar, ofke, temas hasari, olum odulu.
    /// Saldiri kaliplari turetilen sinifta (ornegin BreakerBoss).
    ///
    /// Normal dusmanlardan ayri tutuluyor cunku boss'un hash grid'e girmesi,
    /// ayrilma kuvvetine kapilmasi veya menzil disi geri cagrilmasi istenmez.
    /// </summary>
    public abstract class BossBase : MonoBehaviour, IDamageable
    {
        public SpriteRenderer spriteRenderer;

        public BossData Data { get; private set; }
        public bool IsAlive { get; private set; }
        public Vector2 Position => tf.position;
        public float Radius { get; private set; }
        public float HealthNormalized => maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
        public bool IsEnraged { get; private set; }

        /// <summary>
        /// Gomulme / faz gecisi gibi anlarda hasar almaz. Oyuncuya "simdi vuramazsin,
        /// kac" sinyali verir; boss'un ritmini oyuncunun ritmine cevirir.
        /// </summary>
        public bool IsInvulnerable { get; protected set; }

        /// <summary>Ofkeliyken saldiri temposu carpani.</summary>
        protected float TempoMultiplier => IsEnraged ? Data.enrageSpeedMultiplier : 1f;

        protected Transform tf;
        protected PlayerController Player;

        float health;
        float maxHealth;
        float damageMultiplier = 1f;
        float contactCooldown;
        float flashTimer;
        Color baseColor = Color.white;
        const float FlashDuration = 0.08f;

        protected virtual void Awake()
        {
            tf = transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Setup(BossData data, float healthMultiplier, float damageMul)
        {
            Data = data;
            maxHealth = data.maxHealth * healthMultiplier;
            health = maxHealth;
            damageMultiplier = damageMul;
            Radius = data.radius;
            IsAlive = true;
            IsEnraged = false;
            contactCooldown = 0f;
            flashTimer = 0f;

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = data.sprite;
                baseColor = data.tint;
                spriteRenderer.color = baseColor;
                spriteRenderer.transform.localScale = Vector3.one * data.visualSize;
            }

            Player = Services.Get<PlayerController>();
            EnsureHitbox();
            OnSetup();
        }

        protected virtual void OnSetup() { }

        EnemyBase hitbox;

        /// <summary>Silahlarin boss'u gorup vurabilmesi icin grid'e vekil koyar.</summary>
        void EnsureHitbox()
        {
            if (hitbox == null)
            {
                var go = new GameObject("BossHitbox");
                go.transform.SetParent(transform, false);
                hitbox = go.AddComponent<EnemyBase>();
            }
            hitbox.SetupAsProxy(this, Radius);
            Services.Get<EnemyManager>()?.RegisterExtraTarget(hitbox);
        }

        protected virtual void OnDestroy()
        {
            if (hitbox != null) Services.Get<EnemyManager>()?.UnregisterExtraTarget(hitbox);
        }

        /// <summary>BossManager her FixedUpdate'te cagirir.</summary>
        public void Tick(float dt, Vector2 playerPos)
        {
            if (!IsAlive) return;

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (spriteRenderer != null)
                    spriteRenderer.color = Color.Lerp(baseColor, Color.white, Mathf.Clamp01(flashTimer / FlashDuration));
            }

            if (contactCooldown > 0f) contactCooldown -= dt;

            TickAttacks(dt, playerPos);
            ApplyContactDamage(playerPos);
        }

        protected abstract void TickAttacks(float dt, Vector2 playerPos);

        /// <summary>Boss'un oyuncuya dogru yavasca suzulmesi (turetilen sinif kullanabilir).</summary>
        protected void DriftToward(Vector2 playerPos, float dt, float speedMultiplier = 1f)
        {
            Vector2 pos = tf.position;
            Vector2 delta = playerPos - pos;
            if (delta.sqrMagnitude < 0.01f) return;

            tf.position = pos + delta.normalized * (Data.moveSpeed * speedMultiplier * dt);
        }

        void ApplyContactDamage(Vector2 playerPos)
        {
            if (Player == null) Player = Services.Get<PlayerController>();
            if (Player == null || Player.Health == null || !Player.Health.IsAlive) return;
            if (contactCooldown > 0f) return;
            if (!Mathx.WithinRange(Position, playerPos, Radius + Player.Radius)) return;

            contactCooldown = 0.5f;
            Player.Health.TakeDamage(new DamageInfo(Data.contactDamage * damageMultiplier, Position));
        }

        /// <summary>Turetilen siniflarin saldirilarinda oyuncuya hasar vermesi icin.</summary>
        protected void DamagePlayer(float amount, Vector2 point)
        {
            if (Player == null) Player = Services.Get<PlayerController>();
            if (Player == null || Player.Health == null || !Player.Health.IsAlive) return;

            Player.Health.TakeDamage(new DamageInfo(amount * damageMultiplier, point));
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive) return;

            if (IsInvulnerable)
            {
                // sessizce yutma: oyuncu neden hasar vermedigini gormeli
                flashTimer = FlashDuration;
                return;
            }

            health -= info.Amount;
            flashTimer = FlashDuration;

            GameEvents.RaiseDamageDealt(info.Amount, info.Point, info.Crit);
            GameEvents.RaiseBossHealthChanged(HealthNormalized);

            if (!IsEnraged && HealthNormalized <= Data.enrageAt)
            {
                IsEnraged = true;
                OnEnrage();
                AudioManager.Trigger(SfxId.BossEnrage);
                Services.Get<CameraShake>()?.Shake(0.7f, 0.5f);
            }

            if (health <= 0f) Die();
        }

        /// <summary>%40 canda tetiklenir. Turetilen sinif paterni sertlestirir.</summary>
        protected virtual void OnEnrage() { }

        void Die()
        {
            if (!IsAlive) return;
            IsAlive = false;
            if (hitbox != null)
            {
                hitbox.SetProxyAlive(false);
                Services.Get<EnemyManager>()?.UnregisterExtraTarget(hitbox);
            }

            Vector2 pos = tf.position;
            OnDefeated();

            var config = Services.Get<GameManager>()?.Config;
            var pools = Services.Get<PoolRegistry>();

            if (config != null && pools != null)
            {
                // boss bol odul birakir: ekran kristal ve altinla dolar
                for (int i = 0; i < 12; i++)
                {
                    Vector2 offset = Mathx.RandomDirection() * Random.Range(0.4f, Radius * 1.6f);
                    if (config.xpGemPrefab != null)
                        pools.Spawn(config.xpGemPrefab, pos + offset)
                             ?.GetComponent<Pickups.Pickup>()
                             ?.Setup(Pickups.PickupKind.Xp, Mathf.Max(1, Data.xpValue / 12));
                }

                for (int i = 0; i < 6; i++)
                {
                    Vector2 offset = Mathx.RandomDirection() * Random.Range(0.4f, Radius * 1.4f);
                    if (config.goldCoinPrefab != null)
                        pools.Spawn(config.goldCoinPrefab, pos + offset)
                             ?.GetComponent<Pickups.Pickup>()
                             ?.Setup(Pickups.PickupKind.Gold, Mathf.Max(1, Data.goldValue / 6));
                }

                if (config.chestPrefab != null)
                    pools.Spawn(config.chestPrefab, pos)
                         ?.GetComponent<Pickups.Pickup>()
                         ?.Setup(Pickups.PickupKind.Chest, 1);

                if (config.deathBurstPrefab != null)
                    pools.Spawn(config.deathBurstPrefab, pos)
                         ?.GetComponent<OneShotEffect>()
                         ?.Play(Data.deathParticleColor, Radius * 4f);
            }

            Services.Get<CameraShake>()?.Shake(1f, 0.8f);
            Services.Get<HitStop>()?.Stop(0.12f);

            GameEvents.RaiseBossDefeated(Data.displayName);
            AudioManager.Trigger(SfxId.BossDeath);
            Services.Get<BossManager>()?.NotifyBossDefeated(this);
        }

        /// <summary>Olurken yapilacak temizlik (kollari kapat vb.).</summary>
        protected virtual void OnDefeated() { }

        // ------------------------------------------------------------------
        // Turetilen boss'larin paylastigi saldiri araclari
        // ------------------------------------------------------------------

        /// <summary>Oyuncuya dogru tek bir dusman mermisi.</summary>
        protected void FireBullet(Vector2 origin, Vector2 direction, float speed, float damage, float size = 0.45f)
        {
            var config = Services.Get<GameManager>()?.Config;
            if (config == null || config.enemyProjectilePrefab == null) return;

            var projectiles = Services.Get<Weapons.ProjectileManager>();
            if (projectiles == null) return;

            var spec = Weapons.ProjectileSpec.Basic(config.enemyProjectilePrefab, origin,
                direction.normalized, speed, damage * damageMultiplier, false, 8f, 0, size);
            spec.Hostile = true;

            projectiles.Fire(spec);
        }

        /// <summary>Merkezden disa dogru esit araliklarla mermi yelpazesi.</summary>
        protected void FireRadial(Vector2 origin, int count, float startAngle, float speed, float damage, float size = 0.45f)
        {
            if (count <= 0) return;

            float step = 360f / count;
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Mathx.Rotate(Vector2.up, startAngle + step * i);
                FireBullet(origin, dir, speed, damage, size);
            }
        }

        /// <summary>Iki nokta arasindaki hatta duran oyuncuya hasar verir (lazer bag, hat hucumu).</summary>
        protected bool DamagePlayerOnLine(Vector2 from, Vector2 to, float width, float damage)
        {
            if (Player == null) Player = Services.Get<PlayerController>();
            if (Player == null || Player.Health == null || !Player.Health.IsAlive) return false;

            float distance = AreaDamage.DistanceToSegment(Player.Position, from, to);
            if (distance > width * 0.5f + Player.Radius) return false;

            DamagePlayer(damage, Player.Position);
            return true;
        }

        /// <summary>Yerde kalici tehlike birakir (asit izi).</summary>
        protected void DropHazard(Vector2 position, float diameter)
        {
            var config = Services.Get<GameManager>()?.Config;
            var pools = Services.Get<PoolRegistry>();
            if (config == null || pools == null || config.hazardPrefab == null) return;

            pools.Spawn(config.hazardPrefab, position)
                 ?.GetComponent<HazardArea>()
                 ?.Activate(diameter);
        }
    }
}
