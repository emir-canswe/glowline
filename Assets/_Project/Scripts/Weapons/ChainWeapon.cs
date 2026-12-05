using Akim.Audio;
using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// ZINCIR YILDIRIM — ilk hedefi vurur, oradan en yakin vurulmamis dusmana atlar.
    /// Her atlamada hasar ARTAR (falloff > 1): kalabaliga girmeyi odullendirir.
    /// </summary>
    public class ChainWeapon : WeaponBase
    {
        readonly List<EnemyBase> buffer = new List<EnemyBase>(48);
        readonly List<EnemyBase> alreadyHit = new List<EnemyBase>(12);
        readonly List<Vector3> points = new List<Vector3>(12);

        EnemyManager enemies;
        PoolRegistry pools;

        protected override void OnInit()
        {
            enemies = Services.Get<EnemyManager>();
            pools = Services.Get<PoolRegistry>();
        }

        protected override bool TryFire()
        {
            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (pools == null) pools = Services.Get<PoolRegistry>();
            if (enemies == null) return false;

            Vector2 origin = Owner.Position;
            var target = enemies.FindNearest(origin, CurrentRange);
            if (target == null) return false;

            alreadyHit.Clear();
            points.Clear();
            points.Add(origin);

            float damage = CurrentDamage;
            int jumps = Data.ChainCountAt(Level);
            var current = target;

            for (int i = 0; i < jumps && current != null; i++)
            {
                current.TakeDamage(DamageMath.Roll(damage, Stats, current.Position,
                    (current.Position - origin).normalized * 1.2f));

                alreadyHit.Add(current);
                points.Add(current.Position);

                damage *= Data.chainDamageFalloff;
                current = FindNextTarget(current.Position);
            }

            SpawnArc();
            AudioManager.Trigger(SfxId.ShootChain, 0.5f);
            return true;
        }

        EnemyBase FindNextTarget(Vector2 from)
        {
            buffer.Clear();
            enemies.QueryRadius(from, Data.chainRange, buffer);

            EnemyBase best = null;
            float bestSqr = float.MaxValue;

            for (int i = 0; i < buffer.Count; i++)
            {
                var candidate = buffer[i];
                if (candidate == null || !candidate.IsAlive) continue;
                if (alreadyHit.Contains(candidate)) continue;

                float sqr = (candidate.Position - from).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }
            return best;
        }

        void SpawnArc()
        {
            if (points.Count < 2 || Data.chainEffectPrefab == null || pools == null) return;

            var go = pools.Spawn(Data.chainEffectPrefab, points[0]);
            var arc = go != null ? go.GetComponent<ChainArcEffect>() : null;
            arc?.Play(points);
        }
    }
}
