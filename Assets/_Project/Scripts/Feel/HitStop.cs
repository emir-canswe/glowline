using Akim.Core;
using UnityEngine;

namespace Akim.Feel
{
    /// <summary>
    /// Vurus hissinin yarisi burada: isabet aninda oyunu 20-50 ms dondurmak,
    /// darbenin "agirligini" hissettirir. Ayrica kisa yavas-cekim destegi var.
    ///
    /// DIKKAT: timeScale'i baskasi da degistirebilir (seviye atlama paneli),
    /// bu yuzden panel aciksa hit-stop devreye girmez.
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        float freezeTimer;
        float slowTimer;
        float slowScale = 1f;
        bool suspended;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<HitStop>() == this) Services.Unregister<HitStop>();
            Time.timeScale = 1f;
        }

        void OnEnable()
        {
            GameEvents.LevelUpPanelToggled += OnPanelToggled;
        }

        void OnDisable()
        {
            GameEvents.LevelUpPanelToggled -= OnPanelToggled;
        }

        void OnPanelToggled(bool open)
        {
            suspended = open;
            if (open)
            {
                freezeTimer = 0f;
                slowTimer = 0f;
            }
        }

        /// <summary>Kisa tam duraklama.</summary>
        public void Stop(float duration)
        {
            if (suspended) return;
            freezeTimer = Mathf.Max(freezeTimer, duration);
        }

        /// <summary>Belirli sure boyunca zamani yavaslatir. scale 0..1</summary>
        public void SlowMotion(float scale, float duration)
        {
            if (suspended) return;
            slowScale = Mathf.Clamp(scale, 0.05f, 1f);
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        void Update()
        {
            if (suspended) return;

            float udt = Time.unscaledDeltaTime;

            if (freezeTimer > 0f)
            {
                freezeTimer -= udt;
                Time.timeScale = 0f;
                return;
            }

            if (slowTimer > 0f)
            {
                slowTimer -= udt;
                Time.timeScale = slowScale;
                return;
            }

            if (!Mathf.Approximately(Time.timeScale, 1f)) Time.timeScale = 1f;
        }

        public void ResetAll()
        {
            freezeTimer = 0f;
            slowTimer = 0f;
            if (!suspended) Time.timeScale = 1f;
        }
    }
}
