using Akim.Core;
using Akim.Player;
using Akim.Utils;
using UnityEngine;

namespace Akim.Feel
{
    /// <summary>
    /// Perlin tabanli ekran sarsintisi. CameraFollow'dan sonra calisir ve offset ekler,
    /// boylece takip ile sarsinti birbirini bozmaz.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraShake : MonoBehaviour
    {
        [Tooltip("Sarsintinin dunya birimi cinsinden en buyuk genligi.")]
        public float maxOffset = 0.55f;
        [Tooltip("En buyuk donme acisi (derece).")]
        public float maxRoll = 1.6f;
        public float frequency = 22f;

        Transform tf;
        float trauma;
        float decay = 1.6f;
        float seed;

        void Awake()
        {
            tf = transform;
            seed = Random.value * 100f;
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<CameraShake>() == this) Services.Unregister<CameraShake>();
        }

        /// <summary>amount 0..1 arasinda; birikir. duration sonme hizini belirler.</summary>
        public void Shake(float amount, float duration = 0.25f)
        {
            trauma = Mathf.Clamp01(trauma + amount);
            decay = 1f / Mathf.Max(0.05f, duration);
        }

        void LateUpdate()
        {
            if (trauma <= 0f)
            {
                if (tf.localRotation != Quaternion.identity) tf.localRotation = Quaternion.identity;
                return;
            }

            // karesel sonme daha dogal hissettirir
            float shake = trauma * trauma;
            float t = Time.unscaledTime * frequency;

            float ox = (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f;
            float oy = (Mathf.PerlinNoise(seed + 13.7f, t) - 0.5f) * 2f;
            float or = (Mathf.PerlinNoise(seed + 27.3f, t) - 0.5f) * 2f;

            tf.position += new Vector3(ox * maxOffset * shake, oy * maxOffset * shake, 0f);
            tf.localRotation = Quaternion.Euler(0f, 0f, or * maxRoll * shake);

            trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);
        }
    }
}
