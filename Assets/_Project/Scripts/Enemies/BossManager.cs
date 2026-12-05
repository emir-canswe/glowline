using Akim.Audio;
using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using Akim.Spawning;
using Akim.Utils;
using UnityEngine;

namespace Akim.Enemies
{
    /// <summary>
    /// Boss'larin ne zaman gelecegine karar verir, onlari surer ve yenildiklerinde
    /// normal dalgalari geri acar.
    ///
    /// Boss normal dusman listesinde DEGIL: hash grid'e girmez, ayrilma kuvvetine
    /// kapilmaz, menzil disi geri cagrilmaz. Tek ve ozel olmali.
    /// </summary>
    public class BossManager : MonoBehaviour
    {
        [Tooltip("Boss gelmeden once ekranin temizlenmesi icin beklenen sure.")]
        public float introDelay = 1.2f;
        [Tooltip("Boss oyuncudan bu kadar uzakta belirir.")]
        public float spawnDistance = 8f;

        readonly HashSet<string> spawned = new HashSet<string>();

        GameConfig config;
        WaveDirector waves;
        PlayerController player;

        BossBase current;
        float introTimer;
        BossData pending;

        public bool BossActive => current != null && current.IsAlive;
        public BossBase Current => current;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<BossManager>() == this) Services.Unregister<BossManager>();
        }

        void Start()
        {
            config = Services.Get<GameManager>()?.Config;
            waves = Services.Get<WaveDirector>();
            player = Services.Get<PlayerController>();
        }

        public void ResetState()
        {
            spawned.Clear();
            pending = null;
            introTimer = 0f;
            if (current != null)
            {
                Destroy(current.gameObject);
                current = null;
            }
        }

        void Update()
        {
            TickBoss();

            if (config == null) config = Services.Get<GameManager>()?.Config;
            if (waves == null) waves = Services.Get<WaveDirector>();
            if (config == null || waves == null) return;
            if (config.bosses == null || config.bosses.Count == 0) return;

            // giris geri sayimi
            if (pending != null)
            {
                introTimer -= Time.deltaTime;
                if (introTimer <= 0f) SpawnPending();
                return;
            }

            if (BossActive) return;

            var game = Services.Get<GameManager>();

            // SEFER: sadece seviyenin kendi boss'u, suresi dolunca.
            if (game != null && game.Mode == RunMode.Campaign)
            {
                var levelBoss = game.Level != null ? game.Level.boss : null;
                if (levelBoss == null || levelBoss.prefab == null) return;
                if (spawned.Contains(levelBoss.id)) return;
                if (game.ElapsedTime < game.Level.duration) return;

                BeginIntro(levelBoss);
                return;
            }

            // SONSUZ: dakikaya gore sirayla
            float minutes = waves.Minutes;

            for (int i = 0; i < config.bosses.Count; i++)
            {
                var boss = config.bosses[i];
                if (boss == null || boss.prefab == null) continue;
                if (spawned.Contains(boss.id)) continue;
                if (minutes < boss.spawnMinute) continue;

                BeginIntro(boss);
                break;
            }
        }

        void BeginIntro(BossData boss)
        {
            pending = boss;
            introTimer = introDelay;
            spawned.Add(boss.id);

            if (boss.pauseWaves) waves?.Stop();

            GameEvents.RaiseBossSpawned(Loc.T(boss.displayName), Loc.T(boss.subtitle));
            AudioManager.Trigger(SfxId.BossSpawn);
            Services.Get<Feel.CameraShake>()?.Shake(0.6f, 0.9f);
        }

        void SpawnPending()
        {
            var boss = pending;
            pending = null;
            if (boss == null || boss.prefab == null) return;

            if (player == null) player = Services.Get<PlayerController>();
            Vector2 center = player != null ? player.Position : Vector2.zero;
            Vector2 position = center + Mathx.RandomDirection() * spawnDistance;

            var go = Instantiate(boss.prefab, position, Quaternion.identity);
            go.name = "Boss_" + boss.id;

            current = go.GetComponent<BossBase>();
            if (current == null)
            {
                Debug.LogError($"[AKIM] Boss prefab'inda BossBase yok: {boss.prefab.name}");
                Destroy(go);
                return;
            }

            float minutes = waves != null ? waves.Minutes : 0f;
            current.Setup(boss,
                config.EnemyHealthMultiplier(minutes),
                config.EnemyDamageMultiplier(minutes));

            GameEvents.RaiseBossHealthChanged(1f);
        }

        /// <summary>Boss'un hareketi ve saldirilari. Update'ten cagrilir (sabit adim yok).</summary>
        void TickBoss()
        {
            if (current == null || !current.IsAlive) return;
            if (player == null) player = Services.Get<PlayerController>();
            if (player == null) return;

            float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
            if (dt > 0f) current.Tick(dt, player.Position);
        }

        public void NotifyBossDefeated(BossBase boss)
        {
            if (boss != current) return;

            var go = current.gameObject;
            current = null;

            Destroy(go, 0.1f);

            // Sefer modunda seviyenin boss'u yenilince seviye BITER.
            var game = Services.Get<GameManager>();
            if (game != null && game.Mode == RunMode.Campaign && game.Level != null && game.Level.boss != null)
            {
                game.OnLevelCleared();
                return;
            }

            // Sonsuz modda dalgalar geri acilir
            waves?.Begin();
        }
    }
}
