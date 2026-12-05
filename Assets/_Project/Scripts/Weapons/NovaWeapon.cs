using Akim.Audio;
using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Feel;
using Akim.Pooling;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// NABIZ — oyuncudan periyodik olarak yayilan sok dalgasi.
    /// Hedef aramaz, her zaman patlar: sikisinca nefes aldiran silah budur.
    /// </summary>
    public class NovaWeapon : WeaponBase
    {
        readonly List<EnemyBase> buffer = new List<EnemyBase>(64);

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

            Vector2 center = Owner.Position;
            float radius = Data.AreaRadiusAt(Level) * Mathf.Max(0.4f, Stats.Get(Stat.Area));

            int hits = AreaDamage.Apply(enemies, buffer, center, radius, CurrentDamage, Stats, Data.knockback);

            SpawnRing(center, radius);
            AudioManager.Trigger(SfxId.ShootNova, 0.6f);
            if (hits > 0) Services.Get<CameraShake>()?.Shake(Mathf.Min(0.25f, 0.05f + hits * 0.015f), 0.18f);

            return true;   // dusman olmasa da ates eder
        }

        void SpawnRing(Vector2 center, float radius)
        {
            var prefab = Data.areaEffectPrefab;
            if (prefab == null || pools == null) return;

            var go = pools.Spawn(prefab, center);
            var fx = go != null ? go.GetComponent<OneShotEffect>() : null;
            // fx_ring sprite'i 1 birim capinda; yaricapi capa cevirmek icin x2
            fx?.Play(new Color(1f, 0.77f, 0.28f, 1f), radius * 2f);
        }
    }
}
