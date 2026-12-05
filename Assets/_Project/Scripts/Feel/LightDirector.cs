using System.Collections.Generic;
using Akim.Core;
using Akim.Enemies;
using Akim.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Akim.Feel
{
    /// <summary>
    /// OYUNUN GORSEL IMZASI — "karanlik isigi yer".
    ///
    /// Sen isiksin, dusman isigi yiyen karanlik. Etrafinda ne kadar cok dusman
    /// varsa arena o kadar kararir; oldurdugun her dusman yuttugu isigi geri salar
    /// ve ortalik bir an aydinlanir.
    ///
    /// Bu sadece dekor degil, BILGI: oyuncu can barina bakmadan ne durumda oldugunu
    /// gorur. Boguluyorsan ekran kararir, toparliyorsan aydinlanir.
    ///
    /// Oynanabilirligi bozmamak icin taban aydinlik asla minIntensity'nin altina inmez.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class LightDirector : MonoBehaviour
    {
        [Header("Isiklar")]
        public Light2D globalLight;
        [Tooltip("Izgara zemin unlit oldugu icin ayrica surulur; bos birakilirsa sahnede aranir.")]
        public GridBackground grid;

        [Header("Baski -> karanlik")]
        [Tooltip("Oyuncunun etrafinda dusman sayilan yaricap.")]
        public float pressureRadius = 5.5f;
        [Tooltip("Bu sayida dusman varken karanlik en koyu halinde olur.")]
        public int pressureForFullDark = 22;
        [Tooltip("Hic dusman yokken global isik siddeti.")]
        public float maxIntensity = 1.25f;
        [Tooltip("Tam baski altinda global isik siddeti. Oynanabilirlik siniri.")]
        public float minIntensity = 0.45f;
        [Tooltip("Isik degisiminin yumusakligi. Kucuk = daha ani.")]
        public float smoothing = 0.0015f;
        [Tooltip("Baski kac saniyede bir sayilir. Her kare saymak gereksiz.")]
        public float sampleInterval = 0.15f;

        [Header("Olum parlamasi")]
        [Tooltip("Her oldurmede global isiga eklenen anlik miktar.")]
        public float killFlash = 0.055f;
        [Tooltip("Parlamanin ust siniri.")]
        public float killFlashCap = 0.5f;
        [Tooltip("Parlamanin sonme hizi (birim/sn).")]
        public float killFlashDecay = 0.9f;

        [Header("Seviye atlama")]
        public float levelUpFlash = 0.9f;

        readonly List<EnemyBase> buffer = new List<EnemyBase>(64);

        EnemyManager enemies;
        PlayerController player;

        float current;
        float target;
        float flash;
        float sampleTimer;

        /// <summary>0 = rahat, 1 = tam karanlik. HUD veya ses katmani kullanabilir.</summary>
        public float Pressure { get; private set; }

        /// <summary>
        /// Boss fazlari gibi anlarda isigi tamamen devralmak icin. -1 = kapali.
        /// SIFIR'in ikinci fazi arenayi neredeyse tamamen sondurur; bu, oyunun
        /// en akilda kalan anini yaratan sey.
        /// </summary>
        float overrideIntensity = -1f;

        public void SetOverride(float intensity)
        {
            overrideIntensity = intensity;
        }

        public void ClearOverride()
        {
            overrideIntensity = -1f;
        }

        void Awake()
        {
            Services.Register(this);
            if (globalLight == null) globalLight = GetComponent<Light2D>();
            current = maxIntensity;
            target = maxIntensity;
        }

        void OnDestroy()
        {
            if (Services.Get<LightDirector>() == this) Services.Unregister<LightDirector>();
        }

        void OnEnable()
        {
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.LeveledUp += OnLeveledUp;
            GameEvents.BossSpawned += OnBossSpawned;
        }

        void OnDisable()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.LeveledUp -= OnLeveledUp;
            GameEvents.BossSpawned -= OnBossSpawned;
        }

        void Start()
        {
            enemies = Services.Get<EnemyManager>();
            player = Services.Get<PlayerController>();
            if (grid == null) grid = FindFirstObjectByType<GridBackground>();
        }

        void OnEnemyKilled(Vector2 position, int xp, int gold)
        {
            // yuttugu isigi geri birakir
            flash = Mathf.Min(killFlashCap, flash + killFlash);
        }

        void OnLeveledUp(int level)
        {
            flash = Mathf.Min(killFlashCap + levelUpFlash, flash + levelUpFlash);
        }

        void OnBossSpawned(string name, string subtitle)
        {
            // boss gelince arena bir an kararir: tehdit hissi
            current = minIntensity * 0.7f;
            flash = 0f;
        }

        void Update()
        {
            if (globalLight == null) return;

            float dt = Time.unscaledDeltaTime;

            SamplePressure(dt);

            target = overrideIntensity >= 0f
                ? overrideIntensity
                : Mathf.Lerp(maxIntensity, minIntensity, Pressure);

            current = Mathf.Lerp(current, target, 1f - Mathf.Pow(smoothing, dt));

            if (flash > 0f) flash = Mathf.Max(0f, flash - killFlashDecay * dt);

            float intensity = current + flash;
            globalLight.intensity = intensity;

            // zemin isiktan biraz daha az tepki verir: tamamen kaybolmasin,
            // ama kararma hissi bir butun olsun
            if (grid != null)
                grid.SetBrightness(Mathf.Lerp(0.45f, 1.15f, Mathf.InverseLerp(minIntensity, maxIntensity, intensity)));
        }

        void SamplePressure(float dt)
        {
            sampleTimer -= dt;
            if (sampleTimer > 0f) return;
            sampleTimer = sampleInterval;

            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (player == null) player = Services.Get<PlayerController>();
            if (enemies == null || player == null)
            {
                Pressure = 0f;
                return;
            }

            buffer.Clear();
            enemies.QueryRadius(player.Position, pressureRadius, buffer);

            int count = 0;
            for (int i = 0; i < buffer.Count; i++)
                if (buffer[i] != null && buffer[i].IsAlive) count++;

            Pressure = Mathf.Clamp01(count / (float)Mathf.Max(1, pressureForFullDark));
        }
    }
}
