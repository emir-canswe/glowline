using Akim.Audio;
using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// Butun dusmanlari tek dongude surer: hareket, ayirma (separation), temas hasari,
    /// menzil disi geri cagirma. Ayrica uzamsal hash grid'i her adimda yeniden kurar;
    /// silahlar ve mermiler hedef aramasini buradan yapar.
    /// </summary>
    public class EnemyManager : MonoBehaviour
    {
        [Header("Ayirma")]
        [Tooltip("Dusmanlarin birbirini itme kuvveti.")]
        public float separationStrength = 14f;

        [Tooltip("Dusmanlar arasi bosluk carpani. 1 = carpisma yaricaplari degecek kadar. " +
                 "Gorseller yaricaptan genis oldugu icin 1'de ust uste biniyorlardi.")]
        public float spacing = 1.35f;

        [Header("Oyuncu darbe alinca")]
        [Tooltip("Darbe aninda bu yaricaptaki dusmanlar geri puskurtulur.")]
        public float hitPushRadius = 2.6f;
        [Tooltip("Puskurtme hizi (birim/sn).")]
        public float hitPushSpeed = 9f;
        [Tooltip("Hash grid hucre boyutu. Ortalama dusman capinin 3-4 kati iyi calisir.")]
        public float gridCellSize = 1.6f;

        readonly List<EnemyBase> active = new List<EnemyBase>(512);
        readonly List<EnemyBase> queryBuffer = new List<EnemyBase>(64);
        /// <summary>Hareket ettirilmeyen ama silahlarca hedeflenen ek hedefler (boss vekili).</summary>
        readonly List<EnemyBase> extraTargets = new List<EnemyBase>(2);

        public void RegisterExtraTarget(EnemyBase target)
        {
            if (target != null && !extraTargets.Contains(target)) extraTargets.Add(target);
        }

        public void UnregisterExtraTarget(EnemyBase target) => extraTargets.Remove(target);

        readonly List<EnemyBase> deadBuffer = new List<EnemyBase>(64);

        SpatialHashGrid<EnemyBase> grid;
        GameConfig config;
        PoolRegistry pools;
        Pickups.PickupManager pickups;
        PlayerController player;

        float healthMultiplier = 1f;
        float damageMultiplier = 1f;
        float despawnDistance = 40f;

        public int AliveCount => active.Count;
        public SpatialHashGrid<EnemyBase> Grid => grid;

        void Awake()
        {
            grid = new SpatialHashGrid<EnemyBase>(gridCellSize);
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<EnemyManager>() == this) Services.Unregister<EnemyManager>();
        }

        void Start()
        {
            config = Services.Get<GameManager>()?.Config;
            pools = Services.Get<PoolRegistry>();
            player = Services.Get<PlayerController>();
        }

        public void SetDifficulty(float healthMul, float damageMul)
        {
            healthMultiplier = healthMul;
            damageMultiplier = damageMul;
        }

        public void SetDespawnDistance(float distance)
        {
            despawnDistance = distance;
        }

        public EnemyBase Spawn(EnemyData data, Vector2 position)
        {
            return SpawnInternal(data, position, healthMultiplier, damageMultiplier, 0, 1f);
        }

        /// <summary>Mitoz'un oldukten sonra biraktigi kucuk kopyalar icin.</summary>
        public void SpawnSplit(EnemyData data, Vector2 position, int generation, float scale)
        {
            SpawnInternal(data, position, healthMultiplier, damageMultiplier, generation, scale);
        }

        EnemyBase SpawnInternal(EnemyData data, Vector2 position, float hpMul, float dmgMul, int generation, float scale)
        {
            if (data == null || config == null || pools == null) return null;

            var go = pools.Spawn(config.enemyPrefab, position);
            if (go == null) return null;

            var enemy = go.GetComponent<EnemyBase>();
            if (enemy == null) return null;

            enemy.Setup(data, hpMul, dmgMul, generation, scale);
            active.Add(enemy);
            return enemy;
        }

        /// <summary>EnemyBase olurken cagirir. Odulleri burada dagitiriz.</summary>
        public void NotifyDeath(EnemyBase enemy)
        {
            deadBuffer.Add(enemy);

            Vector2 pos = enemy.Position;
            var data = enemy.Data;

            GameEvents.RaiseEnemyKilled(pos, data.xpValue, data.goldValue);
            AudioManager.Trigger(enemy.IsElite ? SfxId.EliteDeath : SfxId.EnemyDeath);

            if (config != null && pools != null)
            {
                if (pickups == null) pickups = Services.Get<Pickups.PickupManager>();
                if (config.xpGemPrefab != null && pickups != null)
                    pickups.Drop(config.xpGemPrefab, Pickups.PickupKind.Xp, pos, data.xpValue);

                bool dropsGold = data.goldValue > 0 || Random.value < data.goldChance;
                if (dropsGold && config.goldCoinPrefab != null)
                {
                    int amount = Mathf.Max(1, data.goldValue);
                    Vector2 offset = Mathx.RandomDirection() * 0.3f;
                    pickups?.Drop(config.goldCoinPrefab, Pickups.PickupKind.Gold, pos + offset, amount);
                }

                if (config.deathBurstPrefab != null)
                {
                    var burst = pools.Spawn(config.deathBurstPrefab, pos);
                    var fx = burst != null ? burst.GetComponent<Feel.OneShotEffect>() : null;
                    fx?.Play(data.deathParticleColor, enemy.Radius * 2.2f);
                }

                if (config.deathFlashPrefab != null)
                {
                    var flash = pools.Spawn(config.deathFlashPrefab, pos);
                    flash?.GetComponent<Feel.OneShotEffect>()?.Play(
                        Color.Lerp(data.deathParticleColor, Color.white, 0.55f), enemy.Radius * (enemy.IsElite ? 4f : 2.4f));
                }

                // elitler sandik dusurur
                if (data.dropsChest && config.chestPrefab != null)
                {
                    pools.Spawn(config.chestPrefab, pos)
                         ?.GetComponent<Pickups.Pickup>()
                         ?.Setup(Pickups.PickupKind.Chest, 1);
                }

                // Pas Devi gibi dusmanlar arkalarinda tehlike birakir
                if (data.deathHazardPrefab != null)
                {
                    pools.Spawn(data.deathHazardPrefab, pos)
                         ?.GetComponent<HazardArea>()
                         ?.Activate(enemy.Radius * 2.4f);
                }
            }

            if (enemy.IsElite)
            {
                Services.Get<Feel.CameraShake>()?.Shake(0.5f, 0.35f);
                Services.Get<Feel.HitStop>()?.Stop(0.07f);
            }
        }

        /// <summary>
        /// Simulasyon UPDATE'te doner (bkz. PlayerController): 50 Hz sabit adim
        /// 60 Hz ekranda surekli takilma yaratiyordu.
        /// </summary>
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f) return;
            if (player == null) player = Services.Get<PlayerController>();
            if (player == null) return;

            Vector2 playerPos = player.Position;

            // 1) olenleri listeden cikar ve havuza iade et
            if (deadBuffer.Count > 0)
            {
                for (int i = 0; i < deadBuffer.Count; i++)
                {
                    active.Remove(deadBuffer[i]);
                    pools?.Despawn(deadBuffer[i].gameObject);
                }
                deadBuffer.Clear();
            }

            // 2) hash grid'i bastan kur
            grid.Clear();
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].IsAlive) grid.Insert(active[i], active[i].Position);
            }
            for (int i = extraTargets.Count - 1; i >= 0; i--)
            {
                var t = extraTargets[i];
                if (t == null) { extraTargets.RemoveAt(i); continue; }
                if (t.IsAlive) grid.Insert(t, t.Position);
            }

            // 3) hareket
            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                if (e.IsAlive) e.Tick(dt, playerPos);
            }

            // 4) ayirma: ust uste binmesinler, suru "aksin"
            ApplySeparation(dt);

            // 5) temas hasari + aura + menzil disi geri cagirma
            float playerRadius = player.Radius;
            bool playerAlive = player.Health.IsAlive;
            float worstAura = 0f;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var e = active[i];
                if (!e.IsAlive) continue;

                Vector2 pos = e.Position;

                // Karartı aurasi: en siddetlisi gecerli, birikmez
                if (e.AuraRadius > 0f && Mathx.WithinRange(pos, playerPos, e.AuraRadius))
                {
                    if (e.AuraPenalty > worstAura) worstAura = e.AuraPenalty;
                }

                // Suluk temas hasari vermez; yapisip can emer (EnemyBase icinde)
                float touch = playerRadius + e.Radius;
                if (playerAlive && !e.IsAttached && Mathx.WithinRange(pos, playerPos, touch))
                {
                    if (e.UsesContactDamage)
                    {
                        bool wasVulnerable = !player.Health.IsInvulnerable;
                        player.Health.TakeDamage(new DamageInfo(e.ContactDamage, pos));
                        if (wasVulnerable && player.Health.IsInvulnerable) playerWasHit = true;
                    }

                    // DUSMAN OYUNCUNUN ICINE GIREMEZ. Eskiden merkeze kadar
                    // yuruyup ust uste biniyorlardi: arac surunun altinda
                    // kayboluyor, oyuncu neye carptigini goremiyordu.
                    Vector2 away = pos - playerPos;
                    float d = away.magnitude;
                    Vector2 dirOut = d > 0.0001f ? away / d : Mathx.RandomDirection();
                    e.Nudge(dirOut * (touch - d));
                    pos = e.Position;
                }

                if ((pos - playerPos).sqrMagnitude > despawnDistance * despawnDistance)
                {
                    e.Recycle();
                    active.RemoveAt(i);
                    pools?.Despawn(e.gameObject);
                }
            }

            player.SetRangePenalty(worstAura);

            // Darbe alindiysa cevredeki suruyu geri puskurt: oyuncuya kacacak
            // bir nefes alani acilir. Bu olmadan dokunulmazlik biter bitmez
            // ayni halka yine vurur ve oyuncu sikisip olur.
            if (playerWasHit)
            {
                playerWasHit = false;
                PushAway(playerPos, hitPushRadius, hitPushSpeed);
            }
        }

        bool playerWasHit;

        /// <summary>Merkezden disari dogru, yakin olan daha sert itilecek sekilde puskurtur.</summary>
        public void PushAway(Vector2 center, float radius, float speed)
        {
            queryBuffer.Clear();
            grid.Query(center, radius, queryBuffer);

            for (int i = 0; i < queryBuffer.Count; i++)
            {
                var e = queryBuffer[i];
                if (e == null || !e.IsAlive || e.IsAttached) continue;

                Vector2 delta = e.Position - center;
                float dist = delta.magnitude;
                if (dist > radius) continue;

                Vector2 dir = dist > 0.0001f ? delta / dist : Mathx.RandomDirection();
                float falloff = 1f - Mathf.Clamp01(dist / radius) * 0.6f;
                e.Push(dir * (speed * falloff));
            }
        }

        void ApplySeparation(float dt)
        {
            if (separationStrength <= 0f) return;

            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                if (!e.IsAlive || e.Data.separation <= 0f) continue;

                float r = e.Radius * 2f * spacing + 0.2f;
                queryBuffer.Clear();
                grid.Query(e.Position, r, queryBuffer);
                if (queryBuffer.Count <= 1) continue;

                Vector2 push = Vector2.zero;
                Vector2 pos = e.Position;
                int counted = 0;

                for (int j = 0; j < queryBuffer.Count; j++)
                {
                    var other = queryBuffer[j];
                    if (other == e || !other.IsAlive) continue;

                    Vector2 delta = pos - other.Position;
                    float sqr = delta.sqrMagnitude;
                    float minDist = (e.Radius + other.Radius) * spacing;
                    if (sqr > minDist * minDist || sqr < 0.000001f) continue;

                    float dist = Mathf.Sqrt(sqr);
                    push += delta / dist * (1f - dist / minDist);
                    counted++;
                    if (counted >= 6) break; // maliyet tavani
                }

                if (counted > 0)
                {
                    // Tek karede en fazla yarim yaricap: sikisik suruda titreme olmasin.
                    Vector2 step = push * (separationStrength * e.Data.separation * dt);
                    float maxStep = e.Radius * 0.5f;
                    if (step.sqrMagnitude > maxStep * maxStep) step = step.normalized * maxStep;
                    e.Nudge(step);
                }
            }
        }

        /// <summary>Menzildeki en yakin dusman. Silahlarin hedefleme kaynagi.</summary>
        public EnemyBase FindNearest(Vector2 position, float maxRange)
        {
            return grid.FindNearest(position, maxRange, out _);
        }

        public void QueryRadius(Vector2 center, float radius, List<EnemyBase> results)
        {
            grid.Query(center, radius, results);
        }

        public void ClearAll()
        {
            for (int i = 0; i < active.Count; i++)
            {
                active[i].Recycle();
                pools?.Despawn(active[i].gameObject);
            }
            active.Clear();
            deadBuffer.Clear();
            grid.Clear();
        }
    }
}
