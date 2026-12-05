using Akim.Audio;
using Akim.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// DÜŞÜK CAN UYARISI. Can %30'un altına inince ekran kenarları kalp atışı
    /// ritminde kırmızı nabız atar ve hafif bir kalp sesi çalar. Can düştükçe
    /// nabız hızlanır ve koyulaşır. Oyuncu can barına bakmadan tehlikeyi hisseder.
    /// </summary>
    public class LowHealthVignette : MonoBehaviour
    {
        public Image image;
        [Range(0f, 1f)] public float threshold = 0.3f;

        float ratio = 1f;
        float beatClock;
        float hitFlash;

        void OnEnable()
        {
            GameEvents.HealthChanged += OnHealth;
            GameEvents.PlayerDamaged += OnDamaged;
        }

        void OnDisable()
        {
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.PlayerDamaged -= OnDamaged;
        }

        void Start()
        {
            if (image != null) image.color = new Color(1f, 1f, 1f, 0f);
        }

        void OnHealth(float current, float max) => ratio = max > 0f ? current / max : 1f;

        // her darbede kisa bir kirmizi flas (can ne olursa olsun)
        void OnDamaged(float amount) => hitFlash = 0.35f;

        void Update()
        {
            if (image == null) return;
            float dt = Time.deltaTime;

            bool low = ratio > 0f && ratio <= threshold;
            float danger = low ? 1f - ratio / threshold : 0f;           // 0..1
            float alpha = 0f;

            if (low && dt > 0f)
            {
                float bpm = Mathf.Lerp(70f, 130f, danger);
                float prev = beatClock;
                beatClock += dt * bpm / 60f;
                if (Mathf.Floor(beatClock) > Mathf.Floor(prev))
                    AudioManager.Trigger(SfxId.LowHealthBeat, 0.5f + 0.4f * danger);

                float phase = beatClock % 1f;
                // "lub-dub": iki tepe
                float pulse = Mathf.Exp(-phase * 9f) + 0.6f * Mathf.Exp(-Mathf.Abs(phase - 0.22f) * 14f);
                alpha = (0.25f + 0.35f * danger) + pulse * (0.25f + 0.25f * danger);
            }

            hitFlash = Mathf.MoveTowards(hitFlash, 0f, Time.unscaledDeltaTime * 1.6f);
            alpha = Mathf.Max(alpha, hitFlash);

            var c = image.color;
            c.a = Mathf.Lerp(c.a, Mathf.Clamp01(alpha), 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            image.color = c;
        }
    }
}
