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
    /// YANKI — ses halkasi yayar. Hasari SON BIRKAC SANIYEDEKI OLDURME SAYISINA baglidir.
    ///
    /// Tasarim niyeti: diger silahlar "ne kadar guclusun" diye sorar, bu silah
    /// "su an ne kadar iyi oynuyorsun" diye sorar. Combo dustugunde zayiflar,
    /// bu yuzden oyuncuyu kalabaliga girmeye ve ritmi korumaya iter.
    /// </summary>
    public class ResonanceWeapon : WeaponBase
    {
        readonly List<EnemyBase> buffer = new List<EnemyBase>(64);
        readonly Queue<float> recentKills = new Queue<float>(64);

        EnemyManager enemies;
        PoolRegistry pools;

        /// <summary>Guncel combo carpani (HUD'da gosterilebilir).</summary>
        public float ComboMultiplier { get; private set; } = 1f;
        public int ComboCount => recentKills.Count;

        protected override void OnInit()
        {
            enemies = Services.Get<EnemyManager>();
            pools = Services.Get<PoolRegistry>();
            GameEvents.EnemyKilled += OnEnemyKilled;
        }

        void OnDestroy()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
        }

        public override void Cleanup()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
            recentKills.Clear();
        }

        void OnEnemyKilled(Vector2 position, int xp, int gold)
        {
            recentKills.Enqueue(Time.time);
        }

        protected override void OnTick(float dt)
        {
            // pencereden dusen oldurmeleri at
            float cutoff = Time.time - Data.comboWindow;
            while (recentKills.Count > 0 && recentKills.Peek() < cutoff) recentKills.Dequeue();

            ComboMultiplier = Mathf.Min(Data.comboMaxMultiplier,
                                        1f + recentKills.Count * Data.comboDamageStep);
        }

        protected override bool TryFire()
        {
            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (pools == null) pools = Services.Get<PoolRegistry>();
            if (enemies == null) return false;

            Vector2 center = Owner.Position;
            float radius = Data.AreaRadiusAt(Level) * Mathf.Max(0.4f, Stats.Get(Stat.Area));

            // combo ne kadar yuksekse halka hem daha genis hem daha sert
            float comboRadius = radius * Mathf.Lerp(1f, 1.35f, (ComboMultiplier - 1f) / Mathf.Max(0.01f, Data.comboMaxMultiplier - 1f));
            float damage = CurrentDamage * ComboMultiplier;

            int hits = AreaDamage.Apply(enemies, buffer, center, comboRadius, damage, Stats, Data.knockback * 0.4f);

            SpawnRing(center, comboRadius);
            if (hits > 0 && ComboMultiplier > 2f)
                Services.Get<CameraShake>()?.Shake(0.2f, 0.16f);

            return true;
        }

        void SpawnRing(Vector2 center, float radius)
        {
            if (Data.areaEffectPrefab == null || pools == null) return;

            var go = pools.Spawn(Data.areaEffectPrefab, center);
            var fx = go != null ? go.GetComponent<OneShotEffect>() : null;

            // combo yukseldikce renk sariya kayar
            float t = Mathf.InverseLerp(1f, Data.comboMaxMultiplier, ComboMultiplier);
            var color = Color.Lerp(new Color(0.18f, 0.90f, 1f), new Color(1f, 0.88f, 0.4f), t);
            fx?.Play(color, radius * 2f);
        }
    }
}
