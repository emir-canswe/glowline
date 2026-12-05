using System.Collections.Generic;
using Akim.Core;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// KORO — Bolge II'nin boss'u. Uc bagli kure, ortak can havuzu.
    ///
    /// Kureler arasinda LAZER BAG var; baga degmek hasar verir. Kureler yavasca
    /// birbirine yaklasip ucgeni kucultur — yani guvenli alan surekli daralir.
    ///
    /// Can dustukce bir kure kirilir: kalan kureler hizlanir ve mermi yagdirir.
    /// Ucgen daralirken cikis araman gerekir; "kacacak yer" oyuncunun isi.
    /// </summary>
    public class ChoirBoss : BossBase
    {
        [Header("Kureler")]
        public int orbCount = 3;
        [Tooltip("Baslangic yaricapi.")]
        public float startRadius = 6.5f;
        [Tooltip("Ucgenin daralabilecegi en kucuk yaricap.")]
        public float minRadius = 2.4f;
        [Tooltip("Yaricapin saniyede kuculme hizi.")]
        public float contractSpeed = 0.35f;
        public float orbitSpeed = 26f;
        [Tooltip("Lazer bagin kalinligi.")]
        public float linkWidth = 0.5f;
        [Tooltip("Baga degince saniyede alinan hasar.")]
        public float linkDamagePerSecond = 26f;

        [Header("Mermi yagmuru")]
        [Tooltip("Bir kure kirildiktan sonra baslayan atis araligi.")]
        public float volleyInterval = 1.6f;
        public int volleyBullets = 7;
        public float volleySpeed = 4.2f;
        public float volleyDamage = 14f;

        readonly List<Transform> orbs = new List<Transform>(3);
        readonly List<LineRenderer> links = new List<LineRenderer>(3);

        Transform orbRoot;
        float angle;
        float radius;
        int brokenOrbs;
        float volleyTimer;
        float linkTickTimer;

        protected override void OnSetup()
        {
            radius = startRadius;
            angle = Random.Range(0f, 360f);
            brokenOrbs = 0;
            volleyTimer = volleyInterval;
            linkTickTimer = 0f;

            BuildOrbs();

            // govdenin kendisi gorunmez: boss'u kureler temsil eder
            if (spriteRenderer != null) spriteRenderer.enabled = false;
        }

        void BuildOrbs()
        {
            if (orbRoot == null)
            {
                orbRoot = new GameObject("Orbs").transform;
                orbRoot.SetParent(tf, false);
                orbRoot.localPosition = Vector3.zero;
            }

            while (orbs.Count < orbCount)
            {
                var go = new GameObject("Orb" + orbs.Count);
                go.transform.SetParent(orbRoot, false);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Data.sprite;
                sr.color = Data.tint;
                sr.sortingOrder = 15;
                go.transform.localScale = Vector3.one * (Data.visualSize * 0.42f);

                orbs.Add(go.transform);
            }

            while (links.Count < orbCount)
            {
                var go = new GameObject("Link" + links.Count);
                go.transform.SetParent(tf, false);

                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.widthMultiplier = linkWidth;
                line.numCapVertices = 4;
                line.sortingOrder = 14;
                line.alignment = LineAlignment.View;

                if (Data.armPrefab != null)
                {
                    var template = Data.armPrefab.GetComponentInChildren<LineRenderer>();
                    if (template != null)
                    {
                        line.sharedMaterial = template.sharedMaterial;
                        line.colorGradient = template.colorGradient;
                    }
                }

                links.Add(line);
            }
        }

        protected override void TickAttacks(float dt, Vector2 playerPos)
        {
            DriftToward(playerPos, dt, 0.5f);

            // ucgen daralir: guvenli alan surekli kuculur
            radius = Mathf.Max(minRadius, radius - contractSpeed * TempoMultiplier * dt);
            angle += orbitSpeed * TempoMultiplier * dt;
            if (angle > 360f) angle -= 360f;

            PositionOrbs();
            TickLinks(dt);
            TickVolley(dt, playerPos);
        }

        void PositionOrbs()
        {
            int alive = AliveOrbCount;
            if (alive <= 0) return;

            float step = 360f / Mathf.Max(1, orbs.Count);

            for (int i = 0; i < orbs.Count; i++)
            {
                bool broken = i < brokenOrbs;
                orbs[i].gameObject.SetActive(!broken);
                if (broken) continue;

                Vector2 offset = Mathx.Rotate(Vector2.up, angle + step * i) * radius;
                orbs[i].localPosition = offset;
            }
        }

        int AliveOrbCount => Mathf.Max(0, orbs.Count - brokenOrbs);

        void TickLinks(float dt)
        {
            // baga surekli degen oyuncu saniyede sabit hasar almali:
            // her karede tam hasar vermek yerine tick'e bolunur
            linkTickTimer -= dt;
            bool applyDamage = linkTickTimer <= 0f;
            if (applyDamage) linkTickTimer = 0.15f;

            int drawn = 0;
            for (int i = 0; i < orbs.Count; i++)
            {
                int next = (i + 1) % orbs.Count;
                bool aOk = i >= brokenOrbs;
                bool bOk = next >= brokenOrbs;

                var line = links[i];
                if (line == null) continue;

                if (!aOk || !bOk || AliveOrbCount < 2)
                {
                    line.enabled = false;
                    continue;
                }

                line.enabled = true;
                Vector2 a = orbs[i].position;
                Vector2 b = orbs[next].position;
                line.SetPosition(0, a);
                line.SetPosition(1, b);
                line.widthMultiplier = linkWidth;
                drawn++;

                if (applyDamage)
                    DamagePlayerOnLine(a, b, linkWidth, linkDamagePerSecond * 0.15f);
            }

            if (drawn == 0 && AliveOrbCount == 1)
            {
                // tek kure kaldi: bag yok, ama mermi yagmuru hizlanir
                volleyTimer -= dt * 0.5f;
            }
        }

        void TickVolley(float dt, Vector2 playerPos)
        {
            if (brokenOrbs == 0) return;   // ilk kure kirilmadan atis yok

            volleyTimer -= dt * TempoMultiplier;
            if (volleyTimer > 0f) return;
            volleyTimer = volleyInterval;

            for (int i = 0; i < orbs.Count; i++)
            {
                if (i < brokenOrbs) continue;

                Vector2 origin = orbs[i].position;
                Vector2 toPlayer = (playerPos - origin).normalized;
                float baseAngle = Mathx.AngleFor(toPlayer) + 90f;

                // oyuncuya dogru dar bir yelpaze: kacilabilir ama bedava degil
                int bullets = Mathf.Max(1, volleyBullets / Mathf.Max(1, AliveOrbCount));
                float spread = 42f;
                float start = baseAngle - spread * 0.5f;
                float step = bullets > 1 ? spread / (bullets - 1) : 0f;

                for (int b = 0; b < bullets; b++)
                {
                    Vector2 dir = Mathx.Rotate(Vector2.up, start + step * b);
                    FireBullet(origin, dir, volleySpeed, volleyDamage, 0.42f);
                }
            }

            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.BossAttack, 0.6f);
        }

        /// <summary>Can dustukce kure kirilir: tehdit azalmaz, SEKIL degistirir.</summary>
        void UpdateBrokenOrbs()
        {
            int shouldBeBroken = 0;
            float hp = HealthNormalized;

            if (hp <= 0.66f) shouldBeBroken = 1;
            if (hp <= 0.33f) shouldBeBroken = 2;

            if (shouldBeBroken <= brokenOrbs) return;

            brokenOrbs = shouldBeBroken;
            volleyTimer = 0.4f;

            Services.Get<Feel.CameraShake>()?.Shake(0.55f, 0.4f);
            Services.Get<Feel.HitStop>()?.Stop(0.06f);

            // kirilan kurenin yerinde patlama
            int index = brokenOrbs - 1;
            if (index >= 0 && index < orbs.Count)
            {
                var config = Services.Get<GameManager>()?.Config;
                var pools = Services.Get<Pooling.PoolRegistry>();
                if (config != null && pools != null && config.deathBurstPrefab != null)
                {
                    pools.Spawn(config.deathBurstPrefab, orbs[index].position)
                         ?.GetComponent<Feel.OneShotEffect>()
                         ?.Play(Data.deathParticleColor, 2.5f);
                }
            }
        }

        void LateUpdate()
        {
            if (IsAlive) UpdateBrokenOrbs();
        }

        protected override void OnEnrage()
        {
            contractSpeed *= 1.5f;
        }

        protected override void OnDefeated()
        {
            for (int i = 0; i < links.Count; i++)
                if (links[i] != null) links[i].enabled = false;

            if (orbRoot != null) Destroy(orbRoot.gameObject);
            orbs.Clear();
            links.Clear();
        }
    }
}
