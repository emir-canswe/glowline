using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Player;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Tek mermi. Update'i yok — ProjectileManager surer.
    ///
    /// Uc kip destekler:
    ///   - duz ucus (delme sayisi bitince yok olur)
    ///   - bumerang (sure dolunca sahibine doner, donuste daha cok vurur)
    ///   - dusman mermisi (oyuncuya hasar verir)
    /// </summary>
    public class Projectile : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        public TrailRenderer trail;

        Transform tf;
        Vector2 direction;
        float speed;
        float damage;
        float life;
        float radius;
        int pierceLeft;
        bool crit;
        bool alive;
        bool hostile;

        // bumerang
        bool boomerang;
        float outTime;
        float returnBonus;
        Transform returnTo;
        float elapsed;
        bool returning;

        readonly List<EnemyBase> alreadyHit = new List<EnemyBase>(8);

        public bool IsAlive => alive;
        public bool IsHostile => hostile;
        public Vector2 Position => tf.position;

        void Awake()
        {
            tf = transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (trail == null) trail = GetComponentInChildren<TrailRenderer>();
        }

        public void Launch(in ProjectileSpec spec)
        {
            tf.position = spec.Origin;
            tf.rotation = Mathx.RotationFor(spec.Direction);

            direction = spec.Direction.normalized;
            speed = spec.Speed;
            damage = spec.Damage;
            crit = spec.Crit;
            life = spec.Life;
            pierceLeft = spec.Pierce;
            radius = spec.Size * 0.5f;
            hostile = spec.Hostile;

            boomerang = spec.Boomerang;
            outTime = spec.BoomerangOutTime;
            returnBonus = spec.BoomerangReturnBonus <= 0f ? 1f : spec.BoomerangReturnBonus;
            returnTo = spec.ReturnTo;
            elapsed = 0f;
            returning = false;

            alive = true;
            alreadyHit.Clear();

            if (spriteRenderer != null)
                spriteRenderer.transform.localScale = Vector3.one * spec.Size;

            if (trail != null)
            {
                trail.Clear();
                trail.widthMultiplier = spec.Size * 0.7f;
            }
        }

        /// <summary>ProjectileManager cagirir. False donerse havuza iade edilir.</summary>
        public bool Tick(float dt, EnemyManager enemies, PlayerController player, List<EnemyBase> buffer)
        {
            if (!alive) return false;

            elapsed += dt;
            life -= dt;
            if (life <= 0f) { alive = false; return false; }

            Vector2 pos = tf.position;

            // bumerang: sure dolunca sahibine yonel
            if (boomerang && !returning && elapsed >= outTime)
            {
                returning = true;
                damage *= returnBonus;
                alreadyHit.Clear();   // donuste ayni dusmanlari tekrar vurabilsin
            }

            if (boomerang && returning)
            {
                Vector2 target = returnTo != null ? (Vector2)returnTo.position : pos;
                Vector2 toTarget = target - pos;

                if (toTarget.sqrMagnitude < 0.36f) { alive = false; return false; }  // eve vardi

                direction = Vector2.Lerp(direction, toTarget.normalized, 8f * dt).normalized;
            }

            Vector2 next = pos + direction * (speed * dt);
            tf.position = next;
            tf.rotation = Mathx.RotationFor(direction);

            return hostile ? TickHostile(next, player) : TickFriendly(next, enemies, buffer);
        }

        bool TickFriendly(Vector2 position, EnemyManager enemies, List<EnemyBase> buffer)
        {
            if (enemies == null) return true;

            buffer.Clear();
            enemies.QueryRadius(position, radius + 0.35f, buffer);

            for (int i = 0; i < buffer.Count; i++)
            {
                var enemy = buffer[i];
                if (enemy == null || !enemy.IsAlive) continue;
                if (!Mathx.WithinRange(position, enemy.Position, radius + enemy.Radius)) continue;
                if (alreadyHit.Contains(enemy)) continue;

                // YANSIMA eliti duz ucan mermiyi geri gonderir ve mermi artik
                // oyuncuya zarar verir. Bumerang kavisli ucar, yansimaz.
                if (enemy.ReflectsProjectiles && !boomerang)
                {
                    direction = -direction;
                    hostile = true;
                    alreadyHit.Clear();
                    life = Mathf.Max(life, 1.5f);
                    SpawnHitSpark(position);
                    return true;
                }

                alreadyHit.Add(enemy);
                enemy.TakeDamage(new DamageInfo(damage, position, crit, direction * 2.4f));
                SpawnHitSpark(position);

                if (boomerang) continue;   // bumerang delme harcamaz, ucmaya devam eder

                if (pierceLeft <= 0)
                {
                    alive = false;
                    return false;
                }
                pierceLeft--;
            }

            return true;
        }

        bool TickHostile(Vector2 position, PlayerController player)
        {
            if (player == null || player.Health == null || !player.Health.IsAlive) return true;
            if (!Mathx.WithinRange(position, player.Position, radius + player.Radius)) return true;

            player.Health.TakeDamage(new DamageInfo(damage, position));
            SpawnHitSpark(position);
            alive = false;
            return false;
        }

        void SpawnHitSpark(Vector2 point)
        {
            var config = Services.Get<GameManager>()?.Config;
            if (config == null || config.hitSparkPrefab == null) return;

            var pools = Services.Get<PoolRegistry>();
            if (pools == null) return;

            var go = pools.Spawn(config.hitSparkPrefab, point);
            go?.GetComponent<Feel.OneShotEffect>()?.Play(
                crit ? new Color(1f, 0.88f, 0.4f) : Color.white,
                crit ? 0.9f : 0.6f);
        }

        public void OnSpawned() { alive = true; }

        public void OnDespawned()
        {
            alive = false;
            returning = false;
            alreadyHit.Clear();
            if (trail != null) trail.Clear();
        }
    }
}
