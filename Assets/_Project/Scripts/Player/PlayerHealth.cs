using Akim.Audio;
using Akim.Combat;
using Akim.Core;
using Akim.Feel;
using UnityEngine;

namespace Akim.Player
{
    /// <summary>
    /// Oyuncunun cani, i-frame'leri ve olum bildirimi.
    /// Hasar alinca: kisa dokunulmazlik + beyaz flash + ekran sarsintisi + hit-stop.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Geri bildirim")]
        public SpriteRenderer flashTarget;
        public float flashDuration = 0.12f;
        public Color flashColor = Color.white;
        [Tooltip("Can bu oranin altina dusunce zaman yavaslar.")]
        [Range(0f, 1f)] public float lowHealthThreshold = 0.15f;

        PlayerController player;
        float current;
        float max;
        float invulnerableFor;
        float invulnerabilityDuration = 0.6f;
        float regenCarry;
        bool alive;
        bool lowHealthTriggered;

        Color baseColor = Color.white;
        float flashTimer;

        /// <summary>
        /// Kalintilarin yazdigi carpanlar. Kalinti yoksa hepsi notr kalir, yani
        /// bu alanlar var diye oyunun dengesi degismez.
        /// </summary>
        [HideInInspector] public float damageTakenMultiplier = 1f;
        [HideInInspector] public int blockCharges;
        [HideInInspector] public bool regenDisabled;

        /// <summary>Kalan kalkan yuku; HUD okur.</summary>
        public int BlockCharges => blockCharges;

        public bool IsAlive => alive;
        public Vector2 Position => transform.position;
        public float Current => current;
        public float Max => max;
        public float Normalized => max > 0f ? current / max : 0f;
        public bool IsInvulnerable => invulnerableFor > 0f;

        public void Setup(PlayerController owner, float invulnerability)
        {
            player = owner;
            invulnerabilityDuration = invulnerability;
            max = player.Stats.Get(Stat.MaxHealth);
            current = max;
            alive = true;
            invulnerableFor = 0f;
            lowHealthTriggered = false;

            if (flashTarget != null) baseColor = flashTarget.color;
            GameEvents.RaiseHealthChanged(current, max);
        }

        void Update()
        {
            if (!alive) return;
            float dt = Time.deltaTime;

            if (invulnerableFor > 0f) invulnerableFor -= dt;

            // max can degistiyse (yukseltme karti) farki ekle
            float newMax = player.Stats.Get(Stat.MaxHealth);
            if (!Mathf.Approximately(newMax, max))
            {
                float delta = newMax - max;
                max = newMax;
                if (delta > 0f) current += delta;
                current = Mathf.Min(current, max);
                GameEvents.RaiseHealthChanged(current, max);
            }

            float regen = regenDisabled ? 0f : player.Stats.Get(Stat.Regen);
            if (regen > 0f && current < max)
            {
                regenCarry += regen * dt;
                if (regenCarry >= 1f)
                {
                    int amount = Mathf.FloorToInt(regenCarry);
                    regenCarry -= amount;
                    Heal(amount);
                }
            }

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTarget != null)
                {
                    float t = Mathf.Clamp01(flashTimer / flashDuration);
                    flashTarget.color = Color.Lerp(baseColor, flashColor, t);
                }
            }
        }

        public void TakeDamage(in DamageInfo info)
        {
            if (!alive || invulnerableFor > 0f) return;

            // Cam Zirh: ilk vuruslar tamamen yutulur. Yine de i-frame ve flash
            // verilir ki oyuncu "kalkanim bir yuku gitti" geri bildirimini alsin.
            if (blockCharges > 0)
            {
                blockCharges--;
                invulnerableFor = invulnerabilityDuration;
                flashTimer = flashDuration;

                AudioManager.Trigger(blockCharges > 0 ? SfxId.ShieldBlock : SfxId.ShieldBreak);
                Services.Get<CameraShake>()?.Shake(0.25f, 0.15f);
                GameEvents.RaiseNotice(Loc.T("KALKAN"), blockCharges > 0
                    ? Loc.F("{0} yük kaldı", blockCharges)
                    : Loc.T("Cam kırıldı"), new Color(0.61f, 0.83f, 1f));
                return;
            }

            float armor = player.Stats.Get(Stat.Armor);
            float amount = Mathf.Max(1f, (info.Amount - armor) * damageTakenMultiplier);

            current -= amount;
            invulnerableFor = invulnerabilityDuration;
            flashTimer = flashDuration;

            GameEvents.RaisePlayerDamaged(amount);
            AudioManager.Trigger(SfxId.PlayerHurt);
            GameEvents.RaiseHealthChanged(Mathf.Max(0f, current), max);

            Services.Get<CameraShake>()?.Shake(0.45f, 0.22f);
            Services.Get<HitStop>()?.Stop(0.05f);

            if (!lowHealthTriggered && Normalized <= lowHealthThreshold && current > 0f)
            {
                lowHealthTriggered = true;
                Services.Get<HitStop>()?.SlowMotion(0.4f, 0.6f);
            }
            if (Normalized > lowHealthThreshold) lowHealthTriggered = false;

            if (current <= 0f)
            {
                current = 0f;
                alive = false;
                AudioManager.Trigger(SfxId.PlayerDeath);
                Services.Get<GameManager>()?.OnPlayerDied();
            }
        }

        /// <summary>
        /// Surekli can emme (Suluk). Dokunulmazligi ve zirhi BILEREK atlar:
        /// i-frame'e takilsa suluk hicbir sey yapamaz, zirh dusulse kesirli kalir.
        /// Tehdidi "vurus" degil "sizinti" olarak hissettirir.
        /// </summary>
        public void Drain(float amount)
        {
            if (!alive || amount <= 0f) return;

            current -= amount;
            GameEvents.RaiseHealthChanged(Mathf.Max(0f, current), max);

            if (current <= 0f)
            {
                current = 0f;
                alive = false;
                AudioManager.Trigger(SfxId.PlayerDeath);
                Services.Get<GameManager>()?.OnPlayerDied();
            }
        }

        public void Heal(float amount)
        {
            if (!alive || amount <= 0f) return;
            float before = current;
            current = Mathf.Min(max, current + amount);
            GameEvents.RaiseHealthChanged(current, max);
            // yenilenme pasifi surekli kucuk iyilestirir; sadece belirgin olanlar ses cikarsin
            if (current - before >= 4f) Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.PlayerHeal);
        }

        public void ResetFlash()
        {
            flashTimer = 0f;
            if (flashTarget != null) flashTarget.color = baseColor;
        }
    }
}
