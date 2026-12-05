using System.Collections.Generic;
using Akim.Core;
using Akim.Enemies;
using Akim.Player;
using Akim.Pooling;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Butun mermileri tek dongude surer. Mermi basina Update cagrisi yok.
    /// Hem oyuncunun hem dusmanlarin mermileri buradan gecer.
    /// </summary>
    public class ProjectileManager : MonoBehaviour
    {
        readonly List<Projectile> active = new List<Projectile>(256);
        readonly List<EnemyBase> queryBuffer = new List<EnemyBase>(32);

        PoolRegistry pools;
        EnemyManager enemies;
        PlayerController player;

        public int ActiveCount => active.Count;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<ProjectileManager>() == this) Services.Unregister<ProjectileManager>();
        }

        void Start()
        {
            pools = Services.Get<PoolRegistry>();
            enemies = Services.Get<EnemyManager>();
            player = Services.Get<PlayerController>();
        }

        public void Fire(in ProjectileSpec spec)
        {
            if (spec.Prefab == null) return;
            if (pools == null) pools = Services.Get<PoolRegistry>();
            if (pools == null) return;

            var go = pools.Spawn(spec.Prefab, spec.Origin);
            if (go == null) return;

            var projectile = go.GetComponent<Projectile>();
            if (projectile == null) return;

            projectile.Launch(spec);
            active.Add(projectile);
        }

        /// <summary>Duz mermi icin kisa yol.</summary>
        public void Fire(GameObject prefab, Vector2 origin, Vector2 direction, float speed,
                         float damage, bool crit, float life, int pierce, float size)
        {
            Fire(ProjectileSpec.Basic(prefab, origin, direction, speed, damage, crit, life, pierce, size));
        }

        void Update()
        {
            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (player == null) player = Services.Get<PlayerController>();

            float dt = Time.deltaTime;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                if (p == null) { active.RemoveAt(i); continue; }

                if (!p.Tick(dt, enemies, player, queryBuffer))
                {
                    active.RemoveAt(i);
                    pools?.Despawn(p.gameObject);
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] != null) pools?.Despawn(active[i].gameObject);
            }
            active.Clear();
        }
    }
}
