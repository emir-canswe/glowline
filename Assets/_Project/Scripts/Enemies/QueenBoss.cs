using System.Collections.Generic;
using Akim.Core;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// SULUK KRALICE — Bolge III'un boss'u.
    ///
    /// Uc faz, hepsi ONCELIK IKILEMI uzerine kurulu:
    ///   1. Hat Hucumu  -> arenayi boydan boya geçer, arkasinda asit birakir
    ///   2. Gomulme     -> dokunulmaz olur, uc noktada yer kabarir, birinden firlar
    ///   3. Yavrulama   -> sulukler birakir; onlara bakarsan boss serbest kalir,
    ///                     boss'a bakarsan canin erir
    ///
    /// Gomulme sirasinda hasar almamasi bilerek: oyuncuya "simdi vurma, YERINI OKU"
    /// der. Boss'un ritmi oyuncunun ritmine donusur.
    /// </summary>
    public class QueenBoss : BossBase
    {
        enum Phase { Stalk, ChargeTelegraph, Charging, Burrowed, Emerging, Spawning }

        [Header("Hat hucumu")]
        public float chargeTelegraph = 0.9f;
        public float chargeSpeed = 13f;
        public float chargeDuration = 1.4f;
        public float chargeDamage = 28f;
        [Tooltip("Hucum sirasinda kac saniyede bir asit birakir.")]
        public float acidDropInterval = 0.18f;
        public float acidDiameter = 2.2f;

        [Header("Gomulme")]
        public float burrowDuration = 1.6f;
        [Tooltip("Yer kabarmalarinin sayisi — biri gercek cikis noktasi.")]
        public int telegraphSpots = 3;
        public float emergeDamage = 32f;
        public float emergeRadius = 2.6f;

        [Header("Yavrulama")]
        public float spawnPhaseDuration = 2.4f;
        public int leechCount = 8;

        [Header("Ritim")]
        public float stalkDuration = 2.2f;

        Phase phase = Phase.Stalk;
        float phaseTimer;
        Vector2 chargeDirection;
        float acidTimer;
        Vector2 emergePoint;
        readonly List<SpriteRenderer> markers = new List<SpriteRenderer>(4);
        Transform markerRoot;
        bool spawnedThisPhase;

        protected override void OnSetup()
        {
            phase = Phase.Stalk;
            phaseTimer = stalkDuration;
            IsInvulnerable = false;
            spawnedThisPhase = false;
            BuildMarkers();
            SetMarkersVisible(false);
        }

        void BuildMarkers()
        {
            if (markerRoot == null)
            {
                markerRoot = new GameObject("Telegraphs").transform;
                markerRoot.SetParent(null);   // dunyada kalsin, boss'la hareket etmesin
            }

            while (markers.Count < telegraphSpots)
            {
                var go = new GameObject("Spot" + markers.Count);
                go.transform.SetParent(markerRoot, false);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Data.shockRingPrefab != null
                    ? Data.shockRingPrefab.GetComponentInChildren<SpriteRenderer>()?.sprite
                    : null;
                sr.color = new Color(1f, 0.23f, 0.42f, 0.55f);
                sr.sortingOrder = 2;
                go.transform.localScale = Vector3.one * emergeRadius;

                markers.Add(sr);
            }
        }

        void SetMarkersVisible(bool visible)
        {
            for (int i = 0; i < markers.Count; i++)
                if (markers[i] != null) markers[i].enabled = visible;
        }

        protected override void TickAttacks(float dt, Vector2 playerPos)
        {
            phaseTimer -= dt * (phase == Phase.Charging ? 1f : TempoMultiplier);

            switch (phase)
            {
                case Phase.Stalk:            TickStalk(dt, playerPos);     break;
                case Phase.ChargeTelegraph:  TickTelegraph(dt, playerPos); break;
                case Phase.Charging:         TickCharging(dt);             break;
                case Phase.Burrowed:         TickBurrowed(dt, playerPos);  break;
                case Phase.Emerging:         TickEmerging(dt);             break;
                case Phase.Spawning:         TickSpawning(dt, playerPos);  break;
            }

            if (phaseTimer <= 0f) AdvancePhase(playerPos);
        }

        void AdvancePhase(Vector2 playerPos)
        {
            switch (phase)
            {
                case Phase.Stalk:
                    phase = Phase.ChargeTelegraph;
                    phaseTimer = chargeTelegraph;
                    chargeDirection = (playerPos - Position).normalized;
                    break;

                case Phase.ChargeTelegraph:
                    phase = Phase.Charging;
                    phaseTimer = chargeDuration;
                    acidTimer = 0f;
                    Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.BossAttack);
                    break;

                case Phase.Charging:
                    phase = Phase.Burrowed;
                    phaseTimer = burrowDuration;
                    BeginBurrow(playerPos);
                    break;

                case Phase.Burrowed:
                    phase = Phase.Emerging;
                    phaseTimer = 0.35f;
                    Emerge();
                    break;

                case Phase.Emerging:
                    phase = Phase.Spawning;
                    phaseTimer = spawnPhaseDuration;
                    spawnedThisPhase = false;
                    break;

                default:
                    phase = Phase.Stalk;
                    phaseTimer = stalkDuration;
                    break;
            }
        }

        // --- 1. takip ---
        void TickStalk(float dt, Vector2 playerPos)
        {
            DriftToward(playerPos, dt, 1f);
            FaceTowards(playerPos);
        }

        // --- 2. hucum telgrafi: nereden gececegi gorunur ---
        void TickTelegraph(float dt, Vector2 playerPos)
        {
            chargeDirection = Vector2.Lerp(chargeDirection, (playerPos - Position).normalized, 3f * dt).normalized;
            FaceDirection(chargeDirection);

            if (spriteRenderer != null)
            {
                float pulse = Mathf.PingPong(Time.time * 12f, 1f);
                spriteRenderer.color = Color.Lerp(Data.tint, Color.white, pulse * 0.8f);
            }
        }

        // --- 3. hat hucumu: arkasinda asit birakir ---
        void TickCharging(float dt)
        {
            if (spriteRenderer != null) spriteRenderer.color = Data.tint;

            tf.position += (Vector3)(chargeDirection * (chargeSpeed * dt));

            acidTimer -= dt;
            if (acidTimer <= 0f)
            {
                acidTimer = acidDropInterval;
                DropHazard(Position, acidDiameter);
            }

            // uzerinden gecerse ezer
            if (Player != null && Mathx.WithinRange(Position, Player.Position, Radius + Player.Radius))
                DamagePlayer(chargeDamage, Player.Position);
        }

        // --- 4. gomulme: dokunulmaz, uc nokta kabarir ---
        void BeginBurrow(Vector2 playerPos)
        {
            IsInvulnerable = true;
            if (spriteRenderer != null) spriteRenderer.enabled = false;

            // gercek cikis noktasi oyuncuya en yakin olan DEGIL: tahmin edilebilir olmasin
            int realIndex = Random.Range(0, markers.Count);

            for (int i = 0; i < markers.Count; i++)
            {
                float angle = 360f / markers.Count * i + Random.Range(-30f, 30f);
                Vector2 offset = Mathx.Rotate(Vector2.up, angle) * Random.Range(2.5f, 5.5f);
                Vector2 spot = playerPos + offset;

                markers[i].transform.position = spot;
                markers[i].enabled = true;
                markers[i].color = new Color(1f, 0.23f, 0.42f, 0.35f);

                if (i == realIndex) emergePoint = spot;
            }
        }

        void TickBurrowed(float dt, Vector2 playerPos)
        {
            // gercek nokta zamanla belirginlesir: okunabilir telgraf
            float t = 1f - Mathf.Clamp01(phaseTimer / burrowDuration);
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i] == null) continue;
                bool isReal = (Vector2)markers[i].transform.position == emergePoint;
                float alpha = isReal ? Mathf.Lerp(0.35f, 0.9f, t) : Mathf.Lerp(0.35f, 0.12f, t);
                markers[i].color = new Color(1f, 0.23f, 0.42f, alpha);
                markers[i].transform.localScale = Vector3.one * (emergeRadius * Mathf.Lerp(0.7f, 1.1f, t));
            }
        }

        // --- 5. cikis: patlayarak yerden firlar ---
        void Emerge()
        {
            IsInvulnerable = false;
            SetMarkersVisible(false);

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
                spriteRenderer.color = Data.tint;
            }

            tf.position = emergePoint;

            if (Player != null && Mathx.WithinRange(emergePoint, Player.Position, emergeRadius + Player.Radius))
                DamagePlayer(emergeDamage, Player.Position);

            var config = Services.Get<GameManager>()?.Config;
            var pools = Services.Get<Pooling.PoolRegistry>();
            if (config != null && pools != null && config.deathBurstPrefab != null)
            {
                pools.Spawn(config.deathBurstPrefab, emergePoint)
                     ?.GetComponent<Feel.OneShotEffect>()
                     ?.Play(Data.deathParticleColor, emergeRadius * 2f);
            }

            Services.Get<Feel.CameraShake>()?.Shake(0.6f, 0.4f);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.BossAttack);
        }

        void TickEmerging(float dt) { }

        // --- 6. yavrulama ---
        void TickSpawning(float dt, Vector2 playerPos)
        {
            DriftToward(playerPos, dt, 0.4f);

            if (spawnedThisPhase || Data.summonEnemy == null) return;
            spawnedThisPhase = true;

            var manager = Services.Get<EnemyManager>();
            if (manager == null) return;

            for (int i = 0; i < leechCount; i++)
            {
                Vector2 offset = Mathx.Rotate(Vector2.up, 360f / leechCount * i) * (Radius + 0.8f);
                manager.Spawn(Data.summonEnemy, Position + offset);
            }

            Services.Get<Feel.CameraShake>()?.Shake(0.3f, 0.25f);
        }

        void FaceTowards(Vector2 target)
        {
            FaceDirection((target - Position).normalized);
        }

        void FaceDirection(Vector2 direction)
        {
            if (spriteRenderer == null || direction.sqrMagnitude < 0.0001f) return;
            spriteRenderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathx.AngleFor(direction));
        }

        protected override void OnEnrage()
        {
            leechCount += 4;
            chargeSpeed *= 1.25f;
        }

        protected override void OnDefeated()
        {
            SetMarkersVisible(false);
            if (markerRoot != null) Destroy(markerRoot.gameObject);
            markers.Clear();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();   // boss vekilini (hitbox) grid'den cikarir
            if (markerRoot != null) Destroy(markerRoot.gameObject);
        }
    }
}
