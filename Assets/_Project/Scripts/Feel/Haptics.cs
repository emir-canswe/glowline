using Akim.Core;
using UnityEngine;

namespace Akim.Feel
{
    public enum HapticStrength
    {
        Light = 0,
        Medium = 1,
        Heavy = 2
    }

    /// <summary>
    /// Titresim geri bildirimi.
    ///
    /// Unity'nin tasinabilir API'si yalnizca tek bir sabit sureli titresim sunar
    /// (Handheld.Vibrate). Siddet farkini TEKRAR SAYISIYLA degil, ARALIKLA
    /// taklit etmiyoruz — ust uste titresim telefonu kilitliyor gibi hissettiriyor.
    /// Bunun yerine: hafif olaylar seyrekleştirilir, agir olaylar her zaman gecer.
    ///
    /// Android disinda hicbir sey yapmaz. Ayarlardan kapatilabilir.
    /// </summary>
    public class Haptics : MonoBehaviour
    {
        [Tooltip("Kapaliyken hic titresim olmaz (ayarlar menusu icin).")]
        public bool enabledHaptics = true;

        [Tooltip("Iki titresim arasindaki en kisa sure. Cok sik titresim rahatsiz eder.")]
        public float minInterval = 0.12f;

        float lastVibration = -999f;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<Haptics>() == this) Services.Unregister<Haptics>();
        }

        void OnEnable()
        {
            GameEvents.PlayerDamaged += OnPlayerDamaged;
            GameEvents.LeveledUp += OnLeveledUp;
            GameEvents.BossSpawned += OnBossSpawned;
            GameEvents.BossDefeated += OnBossDefeated;
        }

        void OnDisable()
        {
            GameEvents.PlayerDamaged -= OnPlayerDamaged;
            GameEvents.LeveledUp -= OnLeveledUp;
            GameEvents.BossSpawned -= OnBossSpawned;
            GameEvents.BossDefeated -= OnBossDefeated;
        }

        void OnPlayerDamaged(float amount) => Play(HapticStrength.Medium);
        void OnLeveledUp(int level) => Play(HapticStrength.Light);
        void OnBossSpawned(string n, string s) => Play(HapticStrength.Heavy);
        void OnBossDefeated(string n) => Play(HapticStrength.Heavy);

        public void Play(HapticStrength strength)
        {
            if (!enabledHaptics) return;

            // hafif olaylar sik geliyorsa atlanir; agir olaylar her zaman gecer
            if (strength != HapticStrength.Heavy &&
                Time.unscaledTime - lastVibration < minInterval)
                return;

            lastVibration = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        public void SetEnabled(bool value) => enabledHaptics = value;

        /// <summary>Servis yoksa sessizce gecen kisa yol.</summary>
        public static void Trigger(HapticStrength strength)
        {
            Services.Get<Haptics>()?.Play(strength);
        }
    }
}
