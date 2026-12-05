using Akim.Core;
using Akim.Data;
using Akim.Pooling;
using TMPro;
using UnityEngine;

namespace Akim.Feel
{

    /// <summary>Havuzlu hasar yazisi. Yukari zipilar, buyur-kucul, solar.</summary>
    public class DamageText : MonoBehaviour, IPoolable
    {
        public TextMeshPro label;

        [Header("Hareket")]
        public float riseSpeed = 2.4f;
        public float drift = 0.7f;
        public float lifetime = 0.65f;

        [Header("Renk")]
        public Color normalColor = new Color(1f, 1f, 1f, 1f);
        public Color critColor = new Color(1f, 0.78f, 0.27f, 1f);
        public float normalSize = 3.2f;
        public float critSize = 4.6f;

        Transform tf;
        float timer;
        Vector2 velocity;
        float baseScale;
        bool running;

        public bool IsRunning => running;

        void Awake()
        {
            tf = transform;
            if (label == null) label = GetComponentInChildren<TextMeshPro>();
        }

        public void Show(float amount, bool crit)
        {
            if (label == null) return;

            int rounded = Mathf.Max(1, Mathf.RoundToInt(amount));
            label.text = crit ? rounded + "!" : rounded.ToString();
            label.color = crit ? critColor : normalColor;
            label.fontSize = crit ? critSize : normalSize;

            velocity = new Vector2(Random.Range(-drift, drift), riseSpeed);
            timer = 0f;
            baseScale = crit ? 1.3f : 1f;
            running = true;
            tf.localScale = Vector3.zero;
        }

        /// <summary>DamageTextSpawner surer. False -> havuza don.</summary>
        public bool Tick(float dt)
        {
            if (!running) return false;

            timer += dt;
            float t = timer / lifetime;
            if (t >= 1f) { running = false; return false; }

            tf.position += (Vector3)(velocity * dt);
            velocity.y -= 3.2f * dt; // hafif yercekimi

            // ilk %25'te buyur, sonra kuculerek sol
            float scale = t < 0.25f
                ? Utils.Tweener.Evaluate(t / 0.25f, Utils.Ease.OutBack)
                : Mathf.Lerp(1f, 0.75f, (t - 0.25f) / 0.75f);
            tf.localScale = Vector3.one * (scale * baseScale);

            if (label != null)
            {
                var c = label.color;
                c.a = t < 0.6f ? 1f : Mathf.InverseLerp(1f, 0.6f, t);
                label.color = c;
            }

            return true;
        }

        public void OnSpawned() { running = true; }
        public void OnDespawned() { running = false; }
    }
}
