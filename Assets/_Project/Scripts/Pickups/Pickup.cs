using Akim.Pooling;
using UnityEngine;

namespace Akim.Pickups
{
    public enum PickupKind
    {
        Xp = 0,
        Gold = 1,
        Health = 2,
        /// <summary>Elitlerden duser; alinca bedava yukseltme verir.</summary>
        Chest = 3
    }

    /// <summary>
    /// Yerde duran toplanabilir. Update'i yok; PickupManager surer.
    /// Oyuncunun miknatis yaricapina girince ona dogru hizlanarak ucar.
    /// </summary>
    public class Pickup : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        public SpriteRenderer halo;
        public TrailRenderer trail;
        [Tooltip("Yerde dururken hafif salinim genligi.")]
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 3.2f;

        public PickupKind Kind { get; private set; }
        public int Amount { get; private set; }
        public bool IsActive { get; private set; }
        public bool Attracted { get; private set; }

        /// <summary>PickupManager listesinde mi (O(1) tekrar-kayit kontrolu).</summary>
        public bool Registered { get; set; }

        Transform tf;
        Vector2 basePosition;
        float bobPhase;
        float speed;
        float spawnPop;
        float sizeMul = 1f;

        /// <summary>
        /// Prefab'ta yazili gercek boyut. Dogus animasyonu bunu carpanla olceklendirir;
        /// dogrudan Vector3.one kullanmak kristali/altini prefab boyutundan kopariyordu.
        /// </summary>
        Vector3 baseScale = Vector3.one;

        void Awake()
        {
            tf = transform;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseScale = spriteRenderer.transform.localScale;
        }

        public void Setup(PickupKind kind, int amount)
        {
            Kind = kind;
            Amount = Mathf.Max(1, amount);
            IsActive = true;
            Attracted = false;
            speed = 0f;
            bobPhase = Random.value * 6.28f;
            basePosition = tf.position;
            spawnPop = 0f;
            sizeMul = 1f;

            var manager = Core.Services.Get<PickupManager>();
            manager?.Register(this);
        }

        /// <summary>
        /// Sinir asildiginda yeni kristal yerine bu kristale deger eklenir.
        /// Biriktikce biraz buyur ki oyuncu "dolu" kristali ayirt etsin.
        /// </summary>
        public void AddAmount(int amount)
        {
            Amount += Mathf.Max(1, amount);
            float grow = Mathf.Clamp(1f + Mathf.Log10(Amount) * 0.25f, 1f, 1.7f);
            sizeMul = grow;
            if (spriteRenderer != null && spawnPop >= 1f)
                spriteRenderer.transform.localScale = baseScale * sizeMul;
        }

        public void BeginAttraction()
        {
            Attracted = true;
        }

        /// <summary>PickupManager cagirir. False -> toplandi veya olcu disi.</summary>
        public bool Tick(float dt, Vector2 playerPos, float magnetRadius, float magnetSpeed, float collectDistance)
        {
            if (!IsActive) return false;

            // dogusta kucuk bir "pop"
            if (spawnPop < 1f)
            {
                spawnPop = Mathf.Min(1f, spawnPop + dt * 6f);
                float s = Utils.Tweener.Evaluate(spawnPop, Utils.Ease.OutBack);
                if (spriteRenderer != null)
                    spriteRenderer.transform.localScale = baseScale * (s * sizeMul);
            }

            Vector2 pos = tf.position;
            float sqrDistance = (playerPos - pos).sqrMagnitude;

            if (!Attracted && sqrDistance <= magnetRadius * magnetRadius)
                Attracted = true;

            if (trail != null && trail.emitting != Attracted) trail.emitting = Attracted;
            if (halo != null)
            {
                var hc = halo.color;
                hc.a = 0.22f + 0.12f * Mathf.Sin(bobPhase * 2.1f);
                halo.color = hc;
            }

            if (Attracted)
            {
                speed = Mathf.Min(magnetSpeed, speed + magnetSpeed * 3.5f * dt);
                Vector2 dir = (playerPos - pos).normalized;
                tf.position = pos + dir * (speed * dt);

                if (sqrDistance <= collectDistance * collectDistance)
                    return false; // toplandi
            }
            else
            {
                bobPhase += bobSpeed * dt;
                tf.position = basePosition + new Vector2(0f, Mathf.Sin(bobPhase) * bobAmplitude);
            }

            return true;
        }

        public void OnSpawned()
        {
            IsActive = true;
            if (trail != null) { trail.Clear(); trail.emitting = false; }
            spawnPop = 0f;
            if (spriteRenderer != null) spriteRenderer.transform.localScale = Vector3.zero;
        }

        public void OnDespawned()
        {
            IsActive = false;
            if (trail != null) { trail.emitting = false; trail.Clear(); }
            Attracted = false;
        }
    }
}
