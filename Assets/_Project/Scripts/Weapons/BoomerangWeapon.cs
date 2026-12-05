using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// PRIZMA KIRIGI — firlatilir, bir sure gider, sonra geri doner.
    /// Donuste hasari katlanir ve ayni dusmanlari tekrar vurabilir:
    /// yani dusmanin ICINDEN gecirmek iki kat odul demek.
    /// </summary>
    public class BoomerangWeapon : WeaponBase
    {
        EnemyManager enemies;
        ProjectileManager projectiles;

        protected override void OnInit()
        {
            enemies = Services.Get<EnemyManager>();
            projectiles = Services.Get<ProjectileManager>();
        }

        protected override bool TryFire()
        {
            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (projectiles == null) projectiles = Services.Get<ProjectileManager>();
            if (enemies == null || projectiles == null) return false;

            Vector2 origin = Owner.Position;
            var target = enemies.FindNearest(origin, CurrentRange);

            // hedef yoksa bakilan yone firlat; bumerang nasilsa geri gelir
            Vector2 dir = target != null
                ? (target.Position - origin).normalized
                : (Owner.Velocity.sqrMagnitude > 0.05f ? Owner.Velocity.normalized : Vector2.up);

            int count = Data.ProjectileCountAt(Level) + Stats.GetInt(Stat.ProjectileCount);
            count = Mathf.Max(1, count);

            float spread = count > 1 ? Data.spreadAngle : 0f;
            float start = -spread * (count - 1) * 0.5f;

            float size = Data.projectileSize * Mathf.Max(0.4f, Stats.Get(Stat.Area));
            float speed = Data.projectileSpeed * Mathf.Max(0.3f, Stats.Get(Stat.ProjectileSpeed));

            for (int i = 0; i < count; i++)
            {
                Vector2 shotDir = Mathx.Rotate(dir, start + spread * i);
                var info = DamageMath.Roll(CurrentDamage, Stats, origin);

                var spec = ProjectileSpec.Basic(Data.projectilePrefab, origin, shotDir, speed,
                    info.Amount, info.Crit, Data.projectileLife,
                    Data.PierceAt(Level) + Stats.GetInt(Stat.Pierce), size);

                spec.Boomerang = true;
                spec.BoomerangOutTime = Data.boomerangOutTime;
                spec.BoomerangReturnBonus = Data.boomerangReturnBonus;
                spec.ReturnTo = Owner.transform;

                projectiles.Fire(spec);
            }

            return true;
        }
    }
}
