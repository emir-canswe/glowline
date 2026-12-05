using Akim.Combat;
using Akim.Data;
using Akim.Player;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Butun silahlarin ortak iskeleti. Bekleme sayaci burada doner; ne zaman ateslenecegine
    /// burasi karar verir, nasil ateslenecegine turetilen sinif.
    /// </summary>
    public abstract class WeaponBase : MonoBehaviour
    {
        public WeaponData Data { get; private set; }
        public int Level { get; private set; } = 1;
        protected PlayerController Owner { get; private set; }
        protected StatBlock Stats => Owner.Stats;

        float cooldownTimer;

        public bool IsMaxLevel => Data != null && Level >= Data.maxLevel;

        public virtual void Init(PlayerController owner, WeaponData data)
        {
            Owner = owner;
            Data = data;
            Level = 1;
            cooldownTimer = Random.Range(0f, 0.25f); // ayni anda ates etmesinler
            OnInit();
            OnLevelChanged();
        }

        public void LevelUp()
        {
            if (IsMaxLevel) return;
            Level++;
            OnLevelChanged();
        }

        /// <summary>WeaponInventory her karede cagirir.</summary>
        public void Tick(float dt)
        {
            if (Data == null || Owner == null) return;

            OnTick(dt);

            if (!UsesCooldown) return;

            cooldownTimer -= dt;
            if (cooldownTimer > 0f) return;

            if (TryFire())
            {
                float fireRate = Mathf.Max(0.1f, Stats.Get(Stat.FireRate));
                cooldownTimer = Data.CooldownAt(Level) / fireRate;
            }
            else
            {
                // hedef yoksa kisa sure sonra tekrar dene
                cooldownTimer = 0.1f;
            }
        }

        /// <summary>Yorunge gibi surekli silahlar false doner.</summary>
        protected virtual bool UsesCooldown => true;

        protected virtual void OnInit() { }
        protected virtual void OnTick(float dt) { }
        protected virtual void OnLevelChanged() { }

        /// <summary>Ateslendiyse true. False donerse bekleme sayaci kisa tutulur.</summary>
        protected virtual bool TryFire() => false;

        protected float CurrentDamage => Data.DamageAt(Level);

        /// <summary>
        /// Etkin menzil. Karartı aurasindayken kisalir — oyuncu "silahim yetmiyor"
        /// hissini yasar ve aurayi once temizlemeye zorlanir.
        /// </summary>
        protected float CurrentRange =>
            Data.RangeAt(Level) * Mathf.Max(0.5f, Stats.Get(Stat.Area)) * (1f - Owner.RangePenalty);

        public virtual void Cleanup() { }
    }
}
