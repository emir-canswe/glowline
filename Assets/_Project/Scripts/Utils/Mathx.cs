using UnityEngine;

namespace Akim.Utils
{
    public static class Mathx
    {
        /// <summary>Kare-mesafe karsilastirmasi (sqrt'siz).</summary>
        public static bool WithinRange(Vector2 a, Vector2 b, float range)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            return dx * dx + dy * dy <= range * range;
        }

        /// <summary>Yukari bakan sprite'i verilen yone cevirecek Z acisi.</summary>
        public static float AngleFor(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }

        public static Quaternion RotationFor(Vector2 direction)
        {
            return Quaternion.Euler(0f, 0f, AngleFor(direction));
        }

        /// <summary>Kare hizindan bagimsiz yumusatma (Lerp'in dogru hali).</summary>
        public static float Damp(float current, float target, float smoothing, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Pow(smoothing, dt));
        }

        public static Vector2 Damp(Vector2 current, Vector2 target, float smoothing, float dt)
        {
            float t = 1f - Mathf.Pow(smoothing, dt);
            return Vector2.Lerp(current, target, t);
        }

        /// <summary>Birim cember uzerinde rastgele yon.</summary>
        public static Vector2 RandomDirection()
        {
            float a = Random.value * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>Vektoru Z ekseninde derece cinsinden dondurur.</summary>
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad);
            float s = Mathf.Sin(rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
