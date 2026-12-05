using Akim.Core;
using Akim.Player;
using Akim.Pooling;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// Merkezden disa yayilan sok halkasi. Uzerinde BIR BOSLUK vardir —
    /// oyuncu o boslugu bulup icinden gecmek zorundadir.
    ///
    /// Tasarim niyeti: kacilamaz hasar degil, OKUNABILIR patern.
    /// Vurulursan hatan, cunku bosluk hep gorunuyordu.
    /// </summary>
    public class ShockRing : MonoBehaviour, IPoolable
    {
        public SpriteRenderer spriteRenderer;
        [Tooltip("Boslugu cizen ikinci sprite (halkayi kesen koyu dilim).")]
        public SpriteRenderer gapRenderer;

        float speed;
        float damage;
        float maxRadius;
        float gapAngle;
        float gapCenter;
        float radius;
        bool live;
        bool hitPlayer;

        PlayerController player;
        PoolRegistry pools;

        public bool IsLive => live;

        void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void Launch(float speed, float damage, float maxRadius, float gapAngle, float gapCenterDegrees, Color color)
        {
            this.speed = speed;
            this.damage = damage;
            this.maxRadius = maxRadius;
            this.gapAngle = gapAngle;
            gapCenter = gapCenterDegrees;

            radius = 0.4f;
            live = true;
            hitPlayer = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
                spriteRenderer.transform.localScale = Vector3.one * (radius * 2f);
            }

            if (gapRenderer != null)
            {
                gapRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, gapCenter);
                gapRenderer.enabled = gapAngle > 1f;
            }
        }

        void Update()
        {
            if (!live) return;

            float dt = Time.deltaTime;
            radius += speed * dt;

            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localScale = Vector3.one * (radius * 2f);

                // disa gittikce soner
                var c = spriteRenderer.color;
                c.a = Mathf.Clamp01(1f - radius / maxRadius);
                spriteRenderer.color = c;
            }

            if (gapRenderer != null)
                gapRenderer.transform.localScale = Vector3.one * (radius * 2f);

            CheckPlayer();

            if (radius >= maxRadius) Finish();
        }

        void CheckPlayer()
        {
            if (hitPlayer) return;
            if (player == null) player = Services.Get<PlayerController>();
            if (player == null || player.Health == null || !player.Health.IsAlive) return;

            Vector2 center = transform.position;
            Vector2 delta = player.Position - center;
            float distance = delta.magnitude;

            // halkanin kalinligi: oyuncunun yaricapi kadar bir bant
            float band = player.Radius + 0.35f;
            if (Mathf.Abs(distance - radius) > band) return;

            // boslukta mi?
            if (gapAngle > 1f && distance > 0.01f)
            {
                float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                float diff = Mathf.Abs(Mathf.DeltaAngle(angle, gapCenter));
                if (diff <= gapAngle * 0.5f) return;   // bosluktan gecti, hasar yok
            }

            hitPlayer = true;
            player.Health.TakeDamage(new Combat.DamageInfo(damage, player.Position));
        }

        void Finish()
        {
            live = false;
            if (pools == null) pools = Services.Get<PoolRegistry>();
            if (pools != null) pools.Despawn(gameObject);
            else gameObject.SetActive(false);
        }

        public void OnSpawned() { live = true; hitPlayer = false; }
        public void OnDespawned() { live = false; }
    }
}
