using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// FENER — surekli yanan delici isin.
    /// Aninda hedefe kilitlenmez; yavasca doner. Bu yuzden dusmani isinin onune
    /// SURUKLEMEK oyuncunun isi olur: silah degil, konumlanma silahi.
    /// </summary>
    public class BeamWeapon : WeaponBase
    {
        protected override bool UsesCooldown => false;

        readonly List<EnemyBase> buffer = new List<EnemyBase>(64);

        Transform pivot;
        LineRenderer line;
        BeamVisual visual;
        EnemyManager enemies;
        float angle;
        float tickTimer;
        float power;          // 0 = sonuk, 1 = tam acik
        bool hasAimed;

        protected override void OnInit()
        {
            enemies = Services.Get<EnemyManager>();

            if (Data.beamPrefab != null)
            {
                var go = Object.Instantiate(Data.beamPrefab, Owner.transform);
                go.transform.localPosition = Vector3.zero;
                pivot = go.transform;
                visual = go.GetComponent<BeamVisual>();
                if (visual == null) line = go.GetComponentInChildren<LineRenderer>();
            }
            else
            {
                var go = new GameObject("Beam");
                go.transform.SetParent(Owner.transform, false);
                pivot = go.transform;
                line = go.AddComponent<LineRenderer>();
                line.positionCount = 2;
            }

            if (line != null)
            {
                line.useWorldSpace = true;
                line.positionCount = 2;
            }
        }

        protected override void OnTick(float dt)
        {
            if (line == null && visual == null) return;
            if (enemies == null) enemies = Services.Get<EnemyManager>();

            Vector2 origin = Owner.Position;
            float length = CurrentRange;
            float width = Data.BeamWidthAt(Level) * Mathf.Max(0.5f, Stats.Get(Stat.Area));

            // Hedef yokken isin SONER (eskiden bos yere yukari dogru acik duruyordu).
            EnemyBase target = enemies != null ? enemies.FindNearest(origin, length) : null;
            if (target != null)
            {
                float wanted = Mathx.AngleFor((target.Position - origin).normalized);
                // ilk acilista hedefe aninda kilitlen, sonra yavasca takip et
                angle = hasAimed ? Mathf.MoveTowardsAngle(angle, wanted, Data.beamTurnSpeed * dt) : wanted;
                hasAimed = true;
            }
            power = Mathf.MoveTowards(power, target != null ? 1f : 0f, dt * (target != null ? 7f : 4f));
            if (power <= 0f) hasAimed = false;

            Vector2 direction = Mathx.Rotate(Vector2.up, angle);
            Vector2 end = origin + direction * length;

            if (visual != null)
            {
                visual.Apply(origin, end, width, power);
            }
            else
            {
                line.enabled = power > 0.02f;
                line.SetPosition(0, origin);
                line.SetPosition(1, end);
                line.widthMultiplier = width * power;
            }

            if (enemies == null || power < 0.6f) return;

            tickTimer -= dt;
            if (tickTimer > 0f) return;

            float interval = Data.beamTickInterval / Mathf.Max(0.1f, Stats.Get(Stat.FireRate));
            tickTimer = interval;

            // isin tam bir "vurus" degil, sureklidir: hasar tick basina verilir
            int hits = AreaDamage.ApplyLine(enemies, buffer, origin, end, width, CurrentDamage, Stats);
            if (hits > 0) Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.ShootBeam, 0.35f);
        }

        public override void Cleanup()
        {
            if (pivot != null) Object.Destroy(pivot.gameObject);
            line = null;
            visual = null;
        }
    }
}
