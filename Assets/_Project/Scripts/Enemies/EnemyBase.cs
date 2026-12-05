using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using Akim.Pooling;
using Akim.Utils;
using Akim.Weapons;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// Tek bir dusman ornegi. DIKKAT: Update() yok — butun dusmanlar EnemyManager'in
    /// tek dongusunden Tick() ile surulur. 400 ayri Update cagrisi mobilde pahalidir.
    ///
    /// Hareket kalibi EnemyData.behaviour'dan gelir; kalkan / aura / yansitma gibi
    /// ozellikler bagimsiz alanlardir ve her kalipla birlesebilir.
    /// </summary>
    public class EnemyBase : MonoBehaviour, IDamageable, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        public SpriteRenderer shadow;

        // --- durum ---
        public EnemyData Data { get; private set; }
        public bool IsAlive { get; private set; }
        public Vector2 Position => tf.position;
        public float Radius { get; private set; }
        public float ContactDamage { get; private set; }

        /// <summary>Suluk yapisikken normal temas hasari uygulanmaz, can emer.</summary>
        public bool UsesContactDamage => Data == null || Data.behaviour != EnemyBehaviour.Leech;

        public bool IsElite => Data != null && Data.isElite;
        public bool ReflectsProjectiles => Data != null && Data.reflectsProjectiles;
        public float AuraRadius => Data != null ? Data.auraRadius : 0f;
        public float AuraPenalty => Data != null ? Data.auraRangePenalty : 0f;

        float health;
        float maxHealth;
        int generation;
        float scaleMul = 1f;

        // atilim (Dasher)
        enum DashState { Approach, Telegraph, Dash, Rest }
        DashState dashState;
        float dashTimer;
        Vector2 dashDirection;

        // menzilli (Ranged)
        float attackTimer;
        bool charging;

        // isinlanma (dogus animasyonu): 0 -> 1
        float spawnT = 1f;
        const float WarpDuration = 0.3f;

        // yuva (Nest)
        float nestTimer;
        int spawnedTotal;

        // suluk (Leech)
        bool attached;
        Vector2 lastPlayerPosition;
        float playerTravelled;

        float contactCooldown;
        float flashTimer;
        Vector2 knockbackVelocity;
        Vector2 facing = Vector2.up;

        Transform tf;
        Color baseColor = Color.white;
        const float FlashDuration = 0.09f;

        void Awake()
        {
            tf = transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        // --- vekil hedef (boss) ---------------------------------------------
        // Butun silahlar hedefi EnemyManager'in grid'inden seciyor. Boss bu
        // listede olmadigi icin HICBIR silah ona ates etmiyor, mermiler de
        // carpmiyordu: boss gelince dalgalar durur, ekran bosalir, silahlar
        // susar, boss olumsuz kalirdi. Boss'un cocugu olan bu vekil grid'e
        // girer ve aldigi hasari boss'a aktarir.
        IDamageable forwardTo;
        public bool IsProxy => forwardTo != null;

        public void SetupAsProxy(IDamageable target, float radius)
        {
            if (tf == null) tf = transform;
            forwardTo = target;
            Data = null;
            Radius = radius;
            IsAlive = true;
        }

        public void SetProxyAlive(bool alive) => IsAlive = alive && forwardTo != null;

        public void Setup(EnemyData data, float healthMul, float damageMul, int generation = 0, float scaleMultiplier = 1f)
        {
            Data = data;
            this.generation = generation;
            scaleMul = scaleMultiplier;

            maxHealth = data.maxHealth * healthMul * scaleMul;
            health = maxHealth;
            ContactDamage = data.contactDamage * damageMul;
            Radius = data.radius * scaleMul;
            IsAlive = true;

            contactCooldown = 0f;
            flashTimer = 0f;
            knockbackVelocity = Vector2.zero;
            dashState = DashState.Approach;
            dashTimer = 0f;
            attackTimer = Random.Range(0f, data.attackInterval);
            nestTimer = data.spawnInterval * 0.5f;
            spawnedTotal = 0;
            attached = false;
            playerTravelled = 0f;
            facing = Vector2.up;
            spawnT = 0f;
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.EnemyWarp);

            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = data.sprite;
                baseColor = data.tint;
                spriteRenderer.color = baseColor;
                spriteRenderer.transform.localScale = Vector3.one * (data.visualSize * scaleMul);
                spriteRenderer.transform.localRotation = Quaternion.identity;
            }
            if (shadow != null)
            {
                float s = data.visualSize * scaleMul * 0.85f;
                shadow.transform.localScale = new Vector3(s, s * 0.75f, 1f);
                shadow.enabled = true;
            }
        }

        /// <summary>EnemyManager her karede cagirir.</summary>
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

            // ISINLANMA: dusman "patlayarak belirmek" yerine beyaz bir parilti
            // icinden buyuyerek gelir; suru kenardan akarken goze guzel gelir.
            if (spawnT < 1f && spriteRenderer != null)
            {
                spawnT = Mathf.Min(1f, spawnT + dt / WarpDuration);
                float e = Tweener.Evaluate(spawnT, Ease.OutBack);
                spriteRenderer.transform.localScale = Vector3.one * (Data.visualSize * scaleMul * Mathf.Max(0.05f, e));
                var wc = Color.Lerp(Color.white, baseColor, spawnT * spawnT);
                wc.a = baseColor.a * Mathf.Clamp01(spawnT * 2.2f);
                spriteRenderer.color = wc;
                if (shadow != null) shadow.color = new Color(0f, 0f, 0.02f, 0.55f * spawnT);
            }

            Vector2 pos = tf.position;
            Vector2 toPlayer = playerPos - pos;
            float distance = toPlayer.magnitude;
            Vector2 dir = distance > 0.0001f ? toPlayer / distance : Vector2.up;
            facing = dir;

            Vector2 move;

            switch (Data.behaviour)
            {
                case EnemyBehaviour.Dasher:
                    move = TickDasher(dt, dir, distance);
                    break;

                case EnemyBehaviour.Ranged:
                    move = TickRanged(dt, pos, dir, distance);
                    break;

                case EnemyBehaviour.Nest:
                    TickNest(dt, pos);
                    move = Vector2.zero;
                    break;

                case EnemyBehaviour.Leech:
                    move = TickLeech(dt, pos, dir, distance, playerPos);
                    break;

                default: // Chase, Splitter
                    move = dir * Data.moveSpeed;
                    break;
            }

            if (knockbackVelocity.sqrMagnitude > 0.01f)
            {
                move += knockbackVelocity;
                knockbackVelocity = Mathx.Damp(knockbackVelocity, Vector2.zero, 0.0001f, dt);
            }
            else knockbackVelocity = Vector2.zero;

            if (move.sqrMagnitude > 0.0001f)
            {
                tf.position = pos + move * dt;
            }

            if (spriteRenderer != null && Data.behaviour != EnemyBehaviour.Nest)
            {
                spriteRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathx.AngleFor(dir));
            }
        }

        // ------------------------------------------------------------------

        Vector2 TickDasher(float dt, Vector2 dir, float distance)
        {
            dashTimer -= dt;

            switch (dashState)
            {
                case DashState.Approach:
                    if (distance <= Data.dashTriggerRange)
                    {
                        dashState = DashState.Telegraph;
                        dashTimer = Data.dashTelegraph;
                        dashDirection = dir;
                    }
                    return dir * Data.moveSpeed;

                case DashState.Telegraph:
                    // telgraf: yerinde titrer ve parlar — "simdi kac" sinyali
                    dashDirection = Vector2.Lerp(dashDirection, dir, 3f * dt).normalized;
                    if (spriteRenderer != null)
                    {
                        float pulse = Mathf.PingPong(Time.time * 14f, 1f);
                        spriteRenderer.color = Color.Lerp(baseColor, Color.white, pulse * 0.75f);
                    }
                    if (dashTimer <= 0f)
                    {
                        dashState = DashState.Dash;
                        dashTimer = Data.dashDuration;
                    }
                    return Vector2.zero;

                case DashState.Dash:
                    if (dashTimer <= 0f)
                    {
                        dashState = DashState.Rest;
                        dashTimer = Data.dashRest;
                        if (spriteRenderer != null) spriteRenderer.color = baseColor;
                    }
                    return dashDirection * Data.dashSpeed;

                default: // Rest
                    if (dashTimer <= 0f) dashState = DashState.Approach;
                    return dir * (Data.moveSpeed * 0.25f);
            }
        }

        Vector2 TickRanged(float dt, Vector2 pos, Vector2 dir, float distance)
        {
            attackTimer -= dt;

            // TELGRAF: atistan hemen once govde parlar -> oyuncu "geliyor" diye okur.
            bool inRange = distance <= Data.attackRange;
            charging = inRange && attackTimer <= Data.attackTelegraph;

            if (attackTimer <= 0f && inRange)
            {
                attackTimer = Data.attackInterval * Random.Range(0.9f, 1.1f);
                charging = false;
                FireAtPlayer(pos, dir);
            }
            else if (!inRange && attackTimer < Data.attackTelegraph)
            {
                // menzil disinda telgraf suresinde bekle: menzile girdigi karede
                // uyarisiz ates etmesin, once parlasin.
                attackTimer = Data.attackTelegraph;
            }

            if (spriteRenderer != null && flashTimer <= 0f && spawnT >= 1f)
            {
                float baseScale = Data.visualSize * scaleMul;
                if (charging)
                {
                    float k = 1f - Mathf.Clamp01(attackTimer / Mathf.Max(0.01f, Data.attackTelegraph));
                    float blink = 0.6f + 0.4f * Mathf.Sin(Time.time * 42f);
                    var hot = Color.Lerp(Data.deathParticleColor, Color.white, 0.35f);
                    spriteRenderer.color = Color.Lerp(baseColor, hot, k * blink);
                    spriteRenderer.transform.localScale = Vector3.one * (baseScale * (1f + 0.14f * k));
                }
                else
                {
                    spriteRenderer.color = baseColor;
                    spriteRenderer.transform.localScale = Vector3.one * baseScale;
                }
            }

            // tercih ettigi mesafeyi korumaya calisir
            float delta = distance - Data.keepDistance;
            if (Mathf.Abs(delta) < 0.4f) return Vector2.zero;

            return dir * (Data.moveSpeed * Mathf.Sign(delta));
        }

        void FireAtPlayer(Vector2 pos, Vector2 dir)
        {
            if (Data.projectilePrefab == null) return;

            var projectiles = Services.Get<ProjectileManager>();
            if (projectiles == null) return;

            int count = Mathf.Max(1, Data.projectileCount);
            float start = -Data.projectileSpread * (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector2 shot = count > 1 ? Mathx.Rotate(dir, start + Data.projectileSpread * i) : dir;
                var spec = ProjectileSpec.Basic(Data.projectilePrefab, pos + shot * (Radius + 0.1f), shot,
                    Data.projectileSpeed, Data.projectileDamage, false, 6f, 0, Data.projectileSize);
                spec.Hostile = true;
                projectiles.Fire(spec);
            }
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.EnemyShoot, 0.45f);
        }

        void TickNest(float dt, Vector2 pos)
        {
            if (Data.spawnEnemy == null || spawnedTotal >= Data.maxSpawned) return;

            nestTimer -= dt;
            if (nestTimer > 0f) return;
            nestTimer = Data.spawnInterval;

            var manager = Services.Get<EnemyManager>();
            if (manager == null) return;

            for (int i = 0; i < Data.spawnCount && spawnedTotal < Data.maxSpawned; i++)
            {
                Vector2 offset = Mathx.RandomDirection() * (Radius + 0.5f);
                manager.Spawn(Data.spawnEnemy, pos + offset);
                spawnedTotal++;
            }

            // doguran yuva kisa sure parlar: oyuncuya "burayi kes" der
            if (spriteRenderer != null) flashTimer = FlashDuration;
        }

        Vector2 TickLeech(float dt, Vector2 pos, Vector2 dir, float distance, Vector2 playerPos)
        {
            var player = Services.Get<PlayerController>();

            if (!attached)
            {
                if (distance <= Radius + (player != null ? player.Radius : 0.4f))
                {
                    attached = true;
                    lastPlayerPosition = playerPos;
                    playerTravelled = 0f;
                }
                return dir * Data.moveSpeed;
            }

            // yapisik: oyuncuyla birlikte hareket eder ve can emer
            playerTravelled += Vector2.Distance(playerPos, lastPlayerPosition);
            lastPlayerPosition = playerPos;

            if (playerTravelled >= Data.detachDistance)
            {
                attached = false;
                playerTravelled = 0f;
                // silkelenince geriye savrulur
                knockbackVelocity = -dir * 6f;
                return Vector2.zero;
            }

            if (player != null && player.Health != null && player.Health.IsAlive)
            {
                player.Health.Drain(Data.drainPerSecond * dt);
            }

            // oyuncunun uzerinde kalsin
            tf.position = playerPos - dir * (Radius * 0.5f);
            return Vector2.zero;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Hasar vermeden iter. Oyuncu darbe aldiginda cevresindeki suruyu
        /// geri puskurtmek icin kullanilir.
        /// </summary>
        public void Push(Vector2 velocity)
        {
            if (!IsAlive || Data == null) return;
            knockbackVelocity += velocity * (1f - Mathf.Clamp01(Data.knockbackResist) * 0.6f);
        }

        /// <summary>Konumu dogrudan duzeltir (carpisma cozumu). Davranis durumuna dokunmaz.</summary>
        public void Nudge(Vector2 offset)
        {
            tf.position += (Vector3)offset;
        }

        /// <summary>Yapismis suluk mu? Oyuncunun ustunde durmasi KASITLI oldugu icin itilmez.</summary>
        public bool IsAttached => attached;

        public void TakeDamage(in DamageInfo info)
        {
            if (!IsAlive) return;
            if (forwardTo != null) { forwardTo.TakeDamage(info); return; }

            float amount = info.Amount;

            // kalkan: onden gelen hasari emer
            if (Data.frontalDamageReduction > 0f)
            {
                Vector2 fromHit = info.Point - Position;
                if (fromHit.sqrMagnitude > 0.0001f)
                {
                    float angle = Vector2.Angle(facing, fromHit.normalized);
                    if (angle <= Data.shieldArc * 0.5f)
                        amount *= 1f - Data.frontalDamageReduction;
                }
            }

            health -= amount;
            flashTimer = FlashDuration;

            if (info.Knockback.sqrMagnitude > 0.0001f)
                knockbackVelocity += info.Knockback * (1f - Mathf.Clamp01(Data.knockbackResist));

            GameEvents.RaiseDamageDealt(amount, info.Point, info.Crit);

            if (health <= 0f) Die();
            else Akim.Audio.AudioManager.Trigger(info.Crit ? Akim.Audio.SfxId.HitCritical : Akim.Audio.SfxId.HitEnemy);
        }

        void Die()
        {
            if (!IsAlive) return;
            IsAlive = false;

            Vector2 pos = tf.position;

            // bolunen dusman: kucuk kopyalarini birakir
            if (Data.behaviour == EnemyBehaviour.Splitter && generation < Data.splitGenerations)
            {
                var manager = Services.Get<EnemyManager>();
                if (manager != null)
                {
                    var child = Data.splitInto != null ? Data.splitInto : Data;
                    float childScale = scaleMul * Data.splitScale;
                    for (int i = 0; i < Data.splitCount; i++)
                    {
                        float angle = 360f / Data.splitCount * i + Random.Range(-20f, 20f);
                        Vector2 offset = Mathx.Rotate(Vector2.up, angle) * (Radius * 1.3f);
                        manager.SpawnSplit(child, pos + offset, generation + 1, childScale);
                    }
                }
            }

            Services.Get<EnemyManager>()?.NotifyDeath(this);
        }

        /// <summary>Menzil disina cikan dusmani sessizce geri alir (odul vermez).</summary>
        public void Recycle()
        {
            IsAlive = false;
        }

        public void OnSpawned()
        {
            IsAlive = true;
        }

        public void OnDespawned()
        {
            IsAlive = false;
            attached = false;
            knockbackVelocity = Vector2.zero;
        }
    }
}
