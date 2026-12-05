using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Pooling;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// SALTER — Bolge I'in boss'u. Dev bir devre kesici.
    ///
    /// Uc saldiri, dongu halinde; her biri oyuncuya BASKA bir sey ogretir:
    ///   1. Kol Taramasi  -> surekli hareket et (donen lazerler arasindan kac)
    ///   2. Sok Halkalari -> paterni oku (her halkada bir bosluk var)
    ///   3. Surü Cagirma  -> karar ver (boss'a mi vuracaksin, sürüye mi)
    ///
    /// %40 canda ofkelenir: kollar hizlanir, halkalar ciftlenir.
    /// </summary>
    public class BreakerBoss : BossBase
    {
        enum Phase { Arms, Rings, Summon }

        [Header("Kollar")]
        [Tooltip("Donen lazer kolu sayisi.")]
        public int armCount = 4;

        Phase phase = Phase.Arms;
        float phaseTimer;
        float armAngle;
        float ringTimer;
        bool summoned;

        readonly List<LineRenderer> arms = new List<LineRenderer>(8);
        Transform armRoot;

        protected override void OnSetup()
        {
            phase = Phase.Arms;
            phaseTimer = Data.armSweepDuration;
            armAngle = Random.Range(0f, 360f);
            ringTimer = 0f;
            summoned = false;

            BuildArms();
            SetArmsVisible(true);
        }

        void BuildArms()
        {
            if (armRoot == null)
            {
                armRoot = new GameObject("Arms").transform;
                armRoot.SetParent(tf, false);
                armRoot.localPosition = Vector3.zero;
            }

            while (arms.Count < armCount)
            {
                GameObject go;
                if (Data.armPrefab != null)
                {
                    go = Instantiate(Data.armPrefab, armRoot);
                }
                else
                {
                    go = new GameObject("Arm");
                    go.transform.SetParent(armRoot, false);
                    go.AddComponent<LineRenderer>();
                }

                var line = go.GetComponentInChildren<LineRenderer>();
                if (line != null)
                {
                    line.useWorldSpace = true;
                    line.positionCount = 2;
                    arms.Add(line);
                }
            }
        }

        void SetArmsVisible(bool visible)
        {
            for (int i = 0; i < arms.Count; i++)
                if (arms[i] != null) arms[i].enabled = visible;
        }

        protected override void TickAttacks(float dt, Vector2 playerPos)
        {
            // boss yavasca oyuncuya yaklasir ama asla yetismez: baski yaratir, kostürmez
            DriftToward(playerPos, dt, 1f);

            if (spriteRenderer != null)
                spriteRenderer.transform.Rotate(0f, 0f, 18f * TempoMultiplier * dt);

            phaseTimer -= dt;

            switch (phase)
            {
                case Phase.Arms:   TickArms(dt);            break;
                case Phase.Rings:  TickRings(dt);           break;
                case Phase.Summon: TickSummon(dt, playerPos); break;
            }

            if (phaseTimer <= 0f) AdvancePhase();
        }

        void AdvancePhase()
        {
            switch (phase)
            {
                case Phase.Arms:
                    phase = Phase.Rings;
                    phaseTimer = Data.ringPhaseDuration;
                    ringTimer = 0f;
                    SetArmsVisible(false);
                    break;

                case Phase.Rings:
                    phase = Phase.Summon;
                    phaseTimer = Data.summonPhaseDuration;
                    summoned = false;
                    break;

                default:
                    phase = Phase.Arms;
                    phaseTimer = Data.armSweepDuration;
                    SetArmsVisible(true);
                    break;
            }
        }

        // --- 1. KOL TARAMASI ---
        void TickArms(float dt)
        {
            armAngle += Data.armSweepSpeed * TempoMultiplier * dt;
            if (armAngle > 360f) armAngle -= 360f;

            Vector2 center = Position;
            float step = 360f / Mathf.Max(1, arms.Count);

            for (int i = 0; i < arms.Count; i++)
            {
                var line = arms[i];
                if (line == null) continue;

                Vector2 dir = Mathx.Rotate(Vector2.up, armAngle + step * i);
                Vector2 end = center + dir * Data.armLength;

                line.SetPosition(0, center);
                line.SetPosition(1, end);
                line.widthMultiplier = Data.armWidth;

                // oyuncu kolun uzerinde mi?
                if (Player == null) continue;
                float distance = AreaDamage.DistanceToSegment(Player.Position, center, end);
                if (distance <= Data.armWidth * 0.5f + Player.Radius)
                    DamagePlayer(Data.armDamage, Player.Position);
            }
        }

        // --- 2. SOK HALKALARI ---
        void TickRings(float dt)
        {
            ringTimer -= dt;
            if (ringTimer > 0f) return;

            ringTimer = Data.ringInterval / TempoMultiplier;
            EmitRing();

            // ofkeliyken halkalar ciftlenir: iki ayri boslukla
            if (IsEnraged) EmitRing();
        }

        void EmitRing()
        {
            if (Data.shockRingPrefab == null) return;

            var pools = Services.Get<PoolRegistry>();
            if (pools == null) return;

            var go = pools.Spawn(Data.shockRingPrefab, Position);
            var ring = go != null ? go.GetComponent<ShockRing>() : null;
            if (ring == null) return;

            ring.Launch(Data.ringSpeed, Data.ringDamage, 16f,
                        Data.ringGapAngle, Random.Range(0f, 360f),
                        new Color(1f, 0.42f, 0f, 1f));
        }

        // --- 3. SURU CAGIRMA ---
        void TickSummon(float dt, Vector2 playerPos)
        {
            if (summoned || Data.summonEnemy == null) return;
            summoned = true;

            var manager = Services.Get<EnemyManager>();
            if (manager == null) return;

            Vector2 center = Position;
            for (int i = 0; i < Data.summonCount; i++)
            {
                float angle = 360f / Data.summonCount * i;
                Vector2 offset = Mathx.Rotate(Vector2.up, angle) * (Radius + 1.2f);
                manager.Spawn(Data.summonEnemy, center + offset);
            }

            Services.Get<Feel.CameraShake>()?.Shake(0.35f, 0.3f);
        }

        protected override void OnEnrage()
        {
            // ofkede gorsel olarak da kizarir
            if (spriteRenderer != null)
                spriteRenderer.color = new Color(1f, 0.6f, 0.45f);
        }

        protected override void OnDefeated()
        {
            SetArmsVisible(false);
            if (armRoot != null) Destroy(armRoot.gameObject);
            arms.Clear();
        }
    }
}
