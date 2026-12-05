using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Oyuncunun etrafinda donen bicaklar. Temas ettigi dusmana surekli hasar verir,
    /// ama ayni dusmana belirli bir araliktan once tekrar vurmaz.
    /// Bekleme sayaci kullanmaz; her karede calisir.
    /// </summary>
    public class OrbitWeapon : WeaponBase
    {
        class Blade
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public readonly Dictionary<EnemyBase, float> HitCooldowns = new Dictionary<EnemyBase, float>(8);
            public readonly List<EnemyBase> Expired = new List<EnemyBase>(8);
        }

        protected override bool UsesCooldown => false;

        readonly List<Blade> blades = new List<Blade>(8);
        readonly List<EnemyBase> queryBuffer = new List<EnemyBase>(16);

        Transform pivot;
        EnemyManager enemies;
        float angle;
        float cleanupTimer;

        protected override void OnInit()
        {
            enemies = Services.Get<EnemyManager>();

            pivot = new GameObject("OrbitPivot").transform;
            pivot.SetParent(Owner.transform, false);
            pivot.localPosition = Vector3.zero;
        }

        protected override void OnLevelChanged()
        {
            RebuildBlades();
        }

        void RebuildBlades()
        {
            int wanted = Data.OrbitCountAt(Level);

            while (blades.Count > wanted)
            {
                var last = blades[blades.Count - 1];
                if (last.Transform != null) Object.Destroy(last.Transform.gameObject);
                blades.RemoveAt(blades.Count - 1);
            }

            while (blades.Count < wanted)
            {
                GameObject go;
                if (Data.orbitPrefab != null)
                {
                    go = Object.Instantiate(Data.orbitPrefab, pivot);
                }
                else
                {
                    go = new GameObject("Blade");
                    go.transform.SetParent(pivot, false);
                    go.AddComponent<SpriteRenderer>();
                }

                var blade = new Blade
                {
                    Transform = go.transform,
                    Renderer = go.GetComponentInChildren<SpriteRenderer>()
                };
                blades.Add(blade);
            }

            LayoutBlades();
        }

        void LayoutBlades()
        {
            float radius = Data.OrbitRadiusAt(Level) * Mathf.Max(0.5f, Stats.Get(Stat.Area));
            float size = Data.orbitSize * Mathf.Max(0.5f, Stats.Get(Stat.Area));

            for (int i = 0; i < blades.Count; i++)
            {
                float a = 360f / blades.Count * i;
                Vector2 offset = Mathx.Rotate(Vector2.up, a) * radius;
                blades[i].Transform.localPosition = offset;
                blades[i].Transform.localRotation = Quaternion.Euler(0f, 0f, a);
                blades[i].Transform.localScale = Vector3.one * size;
            }
        }

        protected override void OnTick(float dt)
        {
            if (pivot == null) return;
            if (enemies == null) enemies = Services.Get<EnemyManager>();

            float speed = Data.orbitSpeed * Mathf.Max(0.3f, Stats.Get(Stat.FireRate));
            angle += speed * dt;
            if (angle > 360f) angle -= 360f;
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);

            LayoutBlades();

            if (enemies == null) return;

            float hitRadius = Data.orbitSize * Mathf.Max(0.5f, Stats.Get(Stat.Area)) * 0.55f;
            float damage = CurrentDamage;

            cleanupTimer -= dt;
            bool doCleanup = cleanupTimer <= 0f;
            if (doCleanup) cleanupTimer = 1.5f;

            for (int b = 0; b < blades.Count; b++)
            {
                var blade = blades[b];
                Vector2 pos = blade.Transform.position;

                queryBuffer.Clear();
                enemies.QueryRadius(pos, hitRadius + 0.6f, queryBuffer);

                for (int i = 0; i < queryBuffer.Count; i++)
                {
                    var enemy = queryBuffer[i];
                    if (enemy == null || !enemy.IsAlive) continue;
                    if (!Mathx.WithinRange(pos, enemy.Position, hitRadius + enemy.Radius)) continue;

                    if (blade.HitCooldowns.TryGetValue(enemy, out float readyAt) && Time.time < readyAt)
                        continue;

                    blade.HitCooldowns[enemy] = Time.time + Data.orbitHitInterval;

                    Vector2 knock = (enemy.Position - (Vector2)Owner.transform.position).normalized * 3.2f;
                    var info = DamageMath.Roll(damage, Stats, pos, knock);
                    enemy.TakeDamage(info);
                }

                // olu dusmanlarin sozlukte birikmesini onle
                if (doCleanup)
                {
                    blade.Expired.Clear();
                    foreach (var kv in blade.HitCooldowns)
                    {
                        if (kv.Key == null || !kv.Key.IsAlive || Time.time > kv.Value + 2f)
                            blade.Expired.Add(kv.Key);
                    }
                    for (int e = 0; e < blade.Expired.Count; e++)
                        blade.HitCooldowns.Remove(blade.Expired[e]);
                }
            }
        }

        public override void Cleanup()
        {
            if (pivot != null) Object.Destroy(pivot.gameObject);
            blades.Clear();
        }
    }
}
