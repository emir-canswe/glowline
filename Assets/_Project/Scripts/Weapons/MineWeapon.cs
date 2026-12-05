using System.Collections.Generic;
using Akim.Core;
using Akim.Pooling;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// ISIK MAYINLARI — oyuncu YURUDUKCE arkasinda mayin birakir.
    /// Bekleme sayacina degil, kat edilen yola bagli: durursan hicbir sey birakmazsin.
    /// Hareketi odullendiren tek silah bu.
    /// </summary>
    public class MineWeapon : WeaponBase
    {
        protected override bool UsesCooldown => false;

        readonly List<LightMine> active = new List<LightMine>(16);

        PoolRegistry pools;
        Vector2 lastDropPosition;
        bool initialised;

        protected override void OnInit()
        {
            pools = Services.Get<PoolRegistry>();
            lastDropPosition = Owner.Position;
            initialised = true;
        }

        protected override void OnTick(float dt)
        {
            if (!initialised) return;
            if (pools == null) pools = Services.Get<PoolRegistry>();
            if (pools == null || Data.minePrefab == null) return;

            // sonmus mayinlari listeden dusur
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (active[i] == null || !active[i].IsLive) active.RemoveAt(i);
            }

            Vector2 position = Owner.Position;
            float needed = Data.mineDropDistance;

            if ((position - lastDropPosition).sqrMagnitude < needed * needed) return;

            lastDropPosition = position;

            // tavana ulastiysak en eskisini patlat ki yeni yer acilsin
            int limit = Data.MineCountAt(Level);
            if (active.Count >= limit && active.Count > 0)
            {
                active[0].Detonate();
                active.RemoveAt(0);
            }

            var go = pools.Spawn(Data.minePrefab, position);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.MineDrop, 0.6f);
            var mine = go != null ? go.GetComponent<LightMine>() : null;
            if (mine == null) return;

            float radius = Data.AreaRadiusAt(Level) * Mathf.Max(0.4f, Stats.Get(Combat.Stat.Area));
            mine.Arm(CurrentDamage, radius, Data.mineTriggerRadius, Data.mineLifetime,
                     Data.knockback, Stats, Data.areaEffectPrefab);

            active.Add(mine);
        }

        public override void Cleanup()
        {
            for (int i = 0; i < active.Count; i++)
                if (active[i] != null) active[i].Detonate();
            active.Clear();
        }
    }
}
