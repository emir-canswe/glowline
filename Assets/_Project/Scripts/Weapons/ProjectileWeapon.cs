using Akim.Audio;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Menzildeki EN YAKIN dusmani kendisi bulur ve ona mermi atar.
    /// Oyuncu nisan almaz — bu yuzden konumlanma bir hedef secme araci olur.
    /// </summary>
    public class ProjectileWeapon : WeaponBase
    {
        EnemyManager enemies;
        ProjectileManager projectiles;
        Pooling.PoolRegistry pools;
        Akim.Data.GameConfig config;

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
            if (target == null) return false;

            Vector2 dir = (target.Position - origin).normalized;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;

            int count = Data.ProjectileCountAt(Level) + Stats.GetInt(Stat.ProjectileCount);
            count = Mathf.Max(1, count);

            float speed = Data.projectileSpeed * Mathf.Max(0.3f, Stats.Get(Stat.ProjectileSpeed));
            int pierce = Data.PierceAt(Level) + Stats.GetInt(Stat.Pierce);
            float size = Data.projectileSize * Mathf.Max(0.4f, Stats.Get(Stat.Area));

            float totalSpread = count > 1 ? Data.spreadAngle * (count - 1) : 0f;
            float start = -totalSpread * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float angle = count > 1 ? start + Data.spreadAngle * i : 0f;
                Vector2 shotDir = Mathx.Rotate(dir, angle);

                var info = DamageMath.Roll(CurrentDamage, Stats, origin, shotDir * 2.4f);
                projectiles.Fire(Data.projectilePrefab, origin, shotDir, speed,
                                 info.Amount, info.Crit, Data.projectileLife, pierce, size);
            }

            // Namlu parlamasi: ates ettigin, mermi gozden kaybolsa bile belli olsun.
            if (pools == null) pools = Services.Get<Pooling.PoolRegistry>();
            if (config == null) config = Services.Get<GameManager>()?.Config;
            if (pools != null && config != null && config.hitSparkPrefab != null)
            {
                var flash = pools.Spawn(config.hitSparkPrefab, origin + dir * 0.55f);
                flash?.GetComponent<Feel.OneShotEffect>()?.Play(new Color(1f, 0.95f, 0.6f), 0.8f);
            }

            AudioManager.Trigger(SfxId.ShootBolt, 0.35f);
            return true;
        }
    }
}
