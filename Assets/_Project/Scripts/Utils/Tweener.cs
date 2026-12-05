using System;
using System.Collections.Generic;
using UnityEngine;

namespace Akim.Utils
{
    public enum Ease
    {
        Linear,
        OutQuad,
        OutCubic,
        OutBack,     // hafif asip yerine oturur - UI icin
        OutElastic,
        InQuad,
        InOutQuad
    }

    /// <summary>
    /// DOTween yerine kendi tween sistemimiz. Bagimlilik yok, allocation'i minimum.
    /// Zamanlayici unscaledTime kullanabilir (seviye atlama paneli timeScale=0 iken calisir).
    /// </summary>
    public class Tweener : MonoBehaviour
    {
        class Tween
        {
            public float Duration;
            public float Elapsed;
            public float Delay;
            public Ease Ease;
            public bool Unscaled;
            public Action<float> OnUpdate;
            public Action OnComplete;
            public bool Dead;
        }

        static Tweener instance;
        readonly List<Tween> active = new List<Tween>(64);
        readonly Stack<Tween> pool = new Stack<Tween>(64);

        public static Tweener Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Tweener]");
                    instance = go.AddComponent<Tweener>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
        }

        public static void Play(float duration, Action<float> onUpdate,
                                Ease ease = Ease.OutQuad, float delay = 0f,
                                bool unscaled = true, Action onComplete = null)
        {
            var inst = Instance;
            var t = inst.pool.Count > 0 ? inst.pool.Pop() : new Tween();
            t.Duration = Mathf.Max(0.0001f, duration);
            t.Elapsed = 0f;
            t.Delay = delay;
            t.Ease = ease;
            t.Unscaled = unscaled;
            t.OnUpdate = onUpdate;
            t.OnComplete = onComplete;
            t.Dead = false;
            inst.active.Add(t);
        }

        /// <summary>Hedefi belirli bir olcege yaylanarak goturur (UI "pop" animasyonu).</summary>
        public static void PunchScale(Transform target, float from, float to, float duration, float delay = 0f)
        {
            if (target == null) return;
            Play(duration, p =>
            {
                if (target == null) return;
                float s = Mathf.LerpUnclamped(from, to, p);
                target.localScale = new Vector3(s, s, 1f);
            }, Ease.OutBack, delay);
        }

        public static void FadeCanvas(CanvasGroup group, float from, float to, float duration, float delay = 0f, Action onComplete = null)
        {
            if (group == null) return;
            group.alpha = from;
            Play(duration, p =>
            {
                if (group == null) return;
                group.alpha = Mathf.LerpUnclamped(from, to, p);
            }, Ease.OutQuad, delay, true, onComplete);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var t = active[i];
                float step = t.Unscaled ? udt : dt;

                if (t.Delay > 0f)
                {
                    t.Delay -= step;
                    if (t.Delay > 0f) continue;
                    step = -t.Delay;
                    t.Delay = 0f;
                }

                t.Elapsed += step;
                float raw = Mathf.Clamp01(t.Elapsed / t.Duration);
                float eased = Evaluate(raw, t.Ease);

                try { t.OnUpdate?.Invoke(eased); }
                catch (Exception e) { Debug.LogException(e); t.Dead = true; }

                if (raw >= 1f || t.Dead)
                {
                    try { if (!t.Dead) t.OnComplete?.Invoke(); }
                    catch (Exception e) { Debug.LogException(e); }

                    t.OnUpdate = null;
                    t.OnComplete = null;
                    active.RemoveAt(i);
                    pool.Push(t);
                }
            }
        }

        public static float Evaluate(float t, Ease ease)
        {
            switch (ease)
            {
                case Ease.Linear: return t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.InQuad: return t * t;
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.OutBack:
                {
                    const float c1 = 1.70158f;
                    const float c3 = c1 + 1f;
                    float p = t - 1f;
                    return 1f + c3 * p * p * p + c1 * p * p;
                }
                case Ease.OutElastic:
                {
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    const float c4 = (2f * Mathf.PI) / 3f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
                }
                default: return t;
            }
        }
    }
}
