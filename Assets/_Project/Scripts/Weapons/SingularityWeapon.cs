using Akim.Core;
using Akim.Enemies;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// TEKILLIK — yavas suzulen bir kure birakir. Cevresindeki dusmanlari ice ceker,
    /// sonra patlar. Hasardan cok KONUM silahi: sureyi topladigi icin diger
    /// silahlarin isini kolaylastirir.
    /// </summary>
    public class SingularityWeapon : WeaponBase
    {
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
            if (pools == null || Data.singularityPrefab == null) return false;

            Vector2 origin = Owner.Position;
            var target = enemies != null ? enemies.FindNearest(origin, CurrentRange) : null;

            Vector2 dir = target != null
                ? (target.Position - origin).normalized
                : (Owner.Velocity.sqrMagnitude > 0.05f ? Owner.Velocity.normalized : Mathx.RandomDirection());

            var go = pools.Spawn(Data.singularityPrefab, origin);
            var orb = go != null ? go.GetComponent<Singularity>() : null;
            if (orb == null) return false;

            float radius = Data.AreaRadiusAt(Level) * Mathf.Max(0.4f, Stats.Get(Combat.Stat.Area));

            orb.Launch(dir, Data.singularitySpeed, radius, Data.singularityDuration,
                       Data.singularityPull, CurrentDamage, Stats, Data.areaEffectPrefab);

            return true;
        }
    }
}
