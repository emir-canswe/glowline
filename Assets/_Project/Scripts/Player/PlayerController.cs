using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.InputSys;
using Akim.Utils;
using Akim.Weapons;
using UnityEngine;

namespace Akim.Player
{
    /// <summary>
    /// Oyuncu araci. Sadece hareketten ve kendi parcalarini bir arada tutmaktan sorumlu.
    /// Can -> PlayerHealth, silahlar -> WeaponInventory, toplama -> PlayerMagnet.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Gorsel")]
        public SpriteRenderer craftRenderer;
        public Transform ringTransform;       // HALKA'nin donen halkasi (opsiyonel)
        public float ringSpinSpeed = 55f;

        [Header("Hareket hissi")]
        [Tooltip("Tam hiza cikis ivmesi (birim/sn^2). 5 birim/sn hiza ~0.07 sn'de ulasir.")]
        public float acceleration = 75f;
        [Tooltip("Parmak kalkinca durus ivmesi. Yuksek = kaymadan durur.")]
        public float braking = 95f;
        [Tooltip("Araci hareket yonune dondurme hizi (derece/sn). 0 = donmez.")]
        public float turnSpeed = 900f;
        [Tooltip("Hareket ederken hafif yana yatma acisi.")]
        public float bankAngle = 9f;

        public StatBlock Stats { get; private set; }
        public PlayerHealth Health { get; private set; }
        public WeaponInventory Weapons { get; private set; }
        public CharacterData Character { get; private set; }
        public Vector2 Position => transform.position;
        public Vector2 Velocity => velocity;
        public float Radius { get; private set; } = 0.42f;

        /// <summary>
        /// Karartı aurasi icindeyken silah menzilinin ne kadarinin kesildigi (0..0.8).
        /// EnemyManager her adimda tazeler; silahlar CurrentRange hesabinda okur.
        /// </summary>
        public float RangePenalty { get; private set; }

        public void SetRangePenalty(float value)
        {
            RangePenalty = Mathf.Clamp(value, 0f, 0.8f);
        }

        /// <summary>
        /// Tehlike alanlari bunu her kare cagirir. En siddetli yavaslama gecerlidir
        /// ve her FixedUpdate sonunda sifirlanir, boylece alandan cikinca hemen gecer.
        /// </summary>
        float slowFactor = 1f;

        public void ApplySlow(float factor)
        {
            if (factor < slowFactor) slowFactor = Mathf.Clamp(factor, 0.15f, 1f);
        }

        InputReader input;
        Vector2 velocity;
        float currentAngle;
        Transform tf;

        void Awake()
        {
            tf = transform;
            Stats = new StatBlock();
            Health = GetComponent<PlayerHealth>();
            Weapons = GetComponent<WeaponInventory>();
            if (Weapons == null) Weapons = gameObject.AddComponent<WeaponInventory>();
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<PlayerController>() == this) Services.Unregister<PlayerController>();
        }

        void Start()
        {
            input = Services.Get<InputReader>();
        }

        /// <summary>Kosu baslarken GameManager tarafindan cagrilir.</summary>
        public void Setup(CharacterData character)
        {
            Character = character;
            Radius = character.radius;

            Stats.Reset();
            Stats.SetBase(Stat.MaxHealth, character.maxHealth);
            Stats.SetBase(Stat.MoveSpeed, character.moveSpeed);
            Stats.SetBase(Stat.Armor, character.armor);
            Stats.SetBase(Stat.PickupRadius, character.pickupRadius);
            Stats.AddMult(Stat.XpGain, character.xpGainBonus);
            Stats.AddMult(Stat.GoldGain, character.goldGainBonus);

            if (craftRenderer != null)
            {
                craftRenderer.sprite = character.craftSprite;
                craftRenderer.transform.localScale = Vector3.one * character.visualSize;
            }

            if (ringTransform != null)
            {
                var ringSr = ringTransform.GetComponent<SpriteRenderer>();
                bool hasRing = character.ringSprite != null;
                ringTransform.gameObject.SetActive(hasRing);
                if (hasRing && ringSr != null)
                {
                    ringSr.sprite = character.ringSprite;
                    ringTransform.localScale = Vector3.one * (character.visualSize * 1.5f);
                }
            }

            var light2d = GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>(true);
            if (light2d != null)
            {
                light2d.color = character.lightColor;
                light2d.pointLightOuterRadius = character.lightRadius;
                light2d.intensity = character.lightIntensity;
            }

            Health.Setup(this, character.invulnerability);
            Weapons.Setup(this);
            if (character.startingWeapon != null) Weapons.AddOrLevelWeapon(character.startingWeapon);

            velocity = Vector2.zero;
            currentAngle = 0f;
        }

        /// <summary>
        /// Hareket UPDATE'te, FixedUpdate'te degil.
        ///
        /// Eskiden simulasyon 50 Hz sabit adimda donuyordu; ekran ise 60 Hz.
        /// Her alti karede bir arac hic kipirdamiyor, kamera da onu izledigi
        /// icin butun dunya surekli mikro-takiliyordu. "Hantal" hissinin en
        /// buyuk kaynagi buydu. Fizik motoru kullanmadigimiz icin sabit adima
        /// ihtiyacimiz yok.
        /// </summary>
        void Update()
        {
            if (ringTransform != null && ringTransform.gameObject.activeSelf)
                ringTransform.Rotate(0f, 0f, ringSpinSpeed * Time.deltaTime);

            if (!Health.IsAlive) return;

            // Takilan bir karede arac isinlanmasin diye adim sinirlanir.
            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt <= 0f) return;

            Vector2 wish = input != null ? input.Move : Vector2.zero;
            float speed = Stats.Get(Stat.MoveSpeed) * slowFactor;
            Vector2 target = wish * speed;

            // Ustel yumusatma yerine SABIT IVME: hedefe hep ayni surede varir,
            // sonu uzayan "sunger" his olusmaz. Durus kalkistan da hizlidir —
            // oyuncu parmagini kaldirdiginda arac orada durmalidir.
            float rate = wish.sqrMagnitude > 0.0001f ? acceleration : braking;
            velocity = Vector2.MoveTowards(velocity, target, rate * dt);

            if (velocity.sqrMagnitude > 0.0001f)
                tf.position += (Vector3)(velocity * dt);

            UpdateFacing(dt);

            slowFactor = 1f;   // tehlike alanlari her kare yeniden bildirir
        }

        void UpdateFacing(float dt)
        {
            if (craftRenderer == null) return;

            if (turnSpeed > 0f && velocity.sqrMagnitude > 0.25f)
            {
                float targetAngle = Mathx.AngleFor(velocity.normalized);
                currentAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, turnSpeed * dt);
            }

            // hafif yana yatma: donus yonune gore
            float bank = 0f;
            if (bankAngle > 0f && velocity.sqrMagnitude > 0.25f)
            {
                float delta = Mathf.DeltaAngle(currentAngle, Mathx.AngleFor(velocity.normalized));
                bank = Mathf.Clamp(delta, -1f, 1f) * bankAngle;
            }

            craftRenderer.transform.rotation = Quaternion.Euler(0f, 0f, currentAngle + bank);
        }

    }
}
