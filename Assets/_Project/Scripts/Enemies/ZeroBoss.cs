using System.Collections.Generic;
using Akim.Core;
using Akim.Feel;
using Akim.Player;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// SIFIR — final boss. Oyunun temasinin somutlasmis hali: mutlak karanlik.
    ///
    /// Uc faz:
    ///   1. SPIRAL   — iki ters yonde donen mermi kollari. Klasik ama okunabilir.
    ///   2. KARANLIK — arena neredeyse tamamen soner. Sadece kendi silahlarinin
    ///                 parlamasiyla gorursun. Oyunun en akilda kalan 40 saniyesi.
    ///   3. KOPYALAR — senin uc karanlik kopyani cikarir; hareketini gecikmeyle
    ///                 taklit ederler. Kendi oynayisina karsi savasirsin.
    ///
    /// Karanlik fazinda boss'un GOZLERI acik kalir: nereye bakacagini onlar soyler.
    /// Kacinilmaz karanlik degil, okunabilir karanlik.
    /// </summary>
    public class ZeroBoss : BossBase
    {
        enum Phase { Spiral, Darkness, Clones }

        [Header("Faz 1 — spiral")]
        public float spiralDuration = 8f;
        public float spiralRotateSpeed = 95f;
        public int spiralArms = 2;
        public float spiralFireInterval = 0.11f;
        public float spiralBulletSpeed = 4.4f;
        public float spiralBulletDamage = 13f;

        [Header("Faz 2 — karanlik")]
        public float darknessDuration = 9f;
        [Tooltip("Arena bu siddete iner. 0.1 = neredeyse kapkaranlik.")]
        public float darknessIntensity = 0.12f;
        [Tooltip("Karanlikta daha yavas ama daha yogun mermi.")]
        public float darkFireInterval = 0.4f;
        public int darkBulletsPerVolley = 10;
        public float darkBulletSpeed = 3.2f;
        public float darkBulletDamage = 16f;

        [Header("Faz 3 — kopyalar")]
        public float clonePhaseDuration = 14f;
        public int cloneCount = 3;
        public float cloneDelay = 1.1f;

        Phase phase = Phase.Spiral;
        float phaseTimer;
        float spiralAngle;
        float fireTimer;
        bool clonesSpawned;

        readonly List<MirrorClone> clones = new List<MirrorClone>(4);
        LightDirector lights;

        protected override void OnSetup()
        {
            phase = Phase.Spiral;
            phaseTimer = spiralDuration;
            spiralAngle = 0f;
            fireTimer = 0f;
            clonesSpawned = false;
            lights = Services.Get<LightDirector>();
        }

        protected override void TickAttacks(float dt, Vector2 playerPos)
        {
            // SIFIR kovalamaz: yerinde durur ve oyuncuyu kendi alanina ceker
            DriftToward(playerPos, dt, 0.25f);

            if (spriteRenderer != null)
                spriteRenderer.transform.Rotate(0f, 0f, 12f * TempoMultiplier * dt);

            phaseTimer -= dt * TempoMultiplier;

            switch (phase)
            {
                case Phase.Spiral:   TickSpiral(dt);              break;
                case Phase.Darkness: TickDarkness(dt, playerPos); break;
                case Phase.Clones:   TickClones(dt, playerPos);   break;
            }

            if (phaseTimer <= 0f) AdvancePhase();
        }

        void AdvancePhase()
        {
            switch (phase)
            {
                case Phase.Spiral:
                    phase = Phase.Darkness;
                    phaseTimer = darknessDuration;
                    fireTimer = 0f;
                    EnterDarkness();
                    break;

                case Phase.Darkness:
                    phase = Phase.Clones;
                    phaseTimer = clonePhaseDuration;
                    clonesSpawned = false;
                    ExitDarkness();
                    break;

                default:
                    phase = Phase.Spiral;
                    phaseTimer = spiralDuration;
                    DismissClones();
                    break;
            }
        }

        // --- FAZ 1: spiral ---
        void TickSpiral(float dt)
        {
            spiralAngle += spiralRotateSpeed * TempoMultiplier * dt;
            if (spiralAngle > 360f) spiralAngle -= 360f;

            fireTimer -= dt;
            if (fireTimer > 0f) return;
            fireTimer = spiralFireInterval / TempoMultiplier;

            Vector2 origin = Position;

            // iki kol ters yonde doner: sabit bir "guvenli acı" olmaz
            for (int arm = 0; arm < spiralArms; arm++)
            {
                float sign = arm % 2 == 0 ? 1f : -1f;
                float angle = spiralAngle * sign + (360f / spiralArms) * arm;
                Vector2 dir = Mathx.Rotate(Vector2.up, angle);
                FireBullet(origin + dir * Radius, dir, spiralBulletSpeed, spiralBulletDamage, 0.4f);
            }
        }

        // --- FAZ 2: karanlik ---
        void EnterDarkness()
        {
            if (lights == null) lights = Services.Get<LightDirector>();
            lights?.SetOverride(darknessIntensity);

            Services.Get<CameraShake>()?.Shake(0.5f, 0.8f);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.BossEnrage);

            // boss'un gozleri acik kalir: karanlikta tek referans noktasi
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 1f, 1f, 1f);
        }

        void ExitDarkness()
        {
            if (lights == null) lights = Services.Get<LightDirector>();
            lights?.ClearOverride();

            if (spriteRenderer != null) spriteRenderer.color = Data.tint;
        }

        void TickDarkness(float dt, Vector2 playerPos)
        {
            fireTimer -= dt;
            if (fireTimer > 0f) return;
            fireTimer = darkFireInterval / TempoMultiplier;

            // karanlikta mermi yavas: gormek zor ama kacmak mumkun
            float baseAngle = Mathx.AngleFor((playerPos - Position).normalized) + 90f;
            FireRadial(Position, darkBulletsPerVolley, baseAngle, darkBulletSpeed, darkBulletDamage, 0.46f);
        }

        // --- FAZ 3: kopyalar ---
        void TickClones(float dt, Vector2 playerPos)
        {
            if (!clonesSpawned)
            {
                clonesSpawned = true;
                SpawnClones();
            }

            // kopyalar yasarken boss arada tek mermi atar: baski surer
            fireTimer -= dt;
            if (fireTimer <= 0f)
            {
                fireTimer = 1.1f / TempoMultiplier;
                Vector2 dir = (playerPos - Position).normalized;
                FireBullet(Position + dir * Radius, dir, spiralBulletSpeed, spiralBulletDamage, 0.5f);
            }

            // olen kopyalari listeden dusur
            for (int i = clones.Count - 1; i >= 0; i--)
                if (clones[i] == null || !clones[i].IsLive) clones.RemoveAt(i);
        }

        void SpawnClones()
        {
            var player = Services.Get<PlayerController>();
            if (player == null) return;

            Sprite craftSprite = null;
            float size = 1f;
            if (player.craftRenderer != null)
            {
                craftSprite = player.craftRenderer.sprite;
                size = player.craftRenderer.transform.localScale.x;
            }

            for (int i = 0; i < cloneCount; i++)
            {
                var go = new GameObject("MirrorClone" + i);
                var sr = new GameObject("Sprite");
                sr.transform.SetParent(go.transform, false);
                var renderer = sr.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = 18;

                var clone = go.AddComponent<MirrorClone>();
                clone.spriteRenderer = renderer;
                clone.delay = cloneDelay + i * 0.35f;
                clone.lifetime = clonePhaseDuration;

                // kopya oyuncunun karanlik hali: ayni silüet, mor-siyah ton
                clone.Spawn(craftSprite, new Color(0.45f, 0.28f, 0.75f, 0.95f), size,
                            360f / cloneCount * i);

                clones.Add(clone);
            }

            Services.Get<CameraShake>()?.Shake(0.7f, 0.5f);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.BossAttack);
        }

        void DismissClones()
        {
            for (int i = 0; i < clones.Count; i++)
                if (clones[i] != null) clones[i].Dismiss();
            clones.Clear();
        }

        protected override void OnEnrage()
        {
            spiralFireInterval *= 0.7f;
            darkBulletsPerVolley += 4;
        }

        protected override void OnDefeated()
        {
            DismissClones();
            if (lights == null) lights = Services.Get<LightDirector>();
            lights?.ClearOverride();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();   // boss vekilini (hitbox) grid'den cikarir
            // boss yok edilirken arena karanlikta kalmasin
            Services.Get<LightDirector>()?.ClearOverride();
            DismissClones();
        }
    }
}
