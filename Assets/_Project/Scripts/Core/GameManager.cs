using Akim.Data;
using Akim.Meta;
using Akim.Enemies;
using Akim.Feel;
using Akim.InputSys;
using Akim.Pickups;
using Akim.Player;
using Akim.Pooling;
using Akim.Progression;
using Akim.Spawning;
using Akim.Weapons;
using UnityEngine;

namespace Akim.Core
{
    public enum GameState
    {
        Boot,
        Playing,
        LevelUp,
        Paused,
        Dead,
        /// <summary>Sefer seviyesi kazanildi.</summary>
        Won
    }

    public enum RunMode
    {
        /// <summary>Sonsuz: hedef yok, ne kadar dayanirsan.</summary>
        Endless = 0,
        /// <summary>Sefer: belirli bir seviyeyi bitirmek.</summary>
        Campaign = 1
    }

    /// <summary>
    /// Kosunun sahibi. Sistemleri kurar, baslatir, istatistikleri tutar ve bitirir.
    /// Kendisi oynanis mantigi icermez — sadece akisi yonetir.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        [Header("Veri")]
        public GameConfig config;
        [Tooltip("Bos birakilirsa config'teki ilk karakter kullanilir.")]
        public CharacterData character;

        [Header("Sefer")]
        [Tooltip("Oyun sahnesini tek basina calistirirken kullanilan seviye. Menuden gelince ezilir.")]
        public LevelData level;

        [Header("Sahne referanslari")]
        public Transform playerSpawnPoint;

        /// <summary>Menuden secilen mod; sahne yuklenmeden once yazilir.</summary>
        public static RunMode RequestedMode = RunMode.Endless;
        /// <summary>Menuden secilen sefer seviyesi.</summary>
        public static LevelData RequestedLevel;

        public GameConfig Config => config;
        public GameState State { get; private set; } = GameState.Boot;
        public PlayerController Player { get; private set; }

        public RunMode Mode { get; private set; } = RunMode.Endless;
        public LevelData Level { get; private set; }
        public float ElapsedTime { get; private set; }
        /// <summary>Sefer modunda kalan sure; Sonsuz'da anlamsiz.</summary>
        public float TimeRemaining => Level != null ? Mathf.Max(0f, Level.duration - ElapsedTime) : 0f;
        /// <summary>Yildiz hesabi icin: kosu boyunca alinan toplam hasar.</summary>
        public float DamageTaken { get; private set; }
        /// <summary>Kosu sonunda rekoru dogru karaktere yazmak icin.</summary>
        public string activeCharacterId { get; private set; } = "kivilcim";
        public int Kills { get; private set; }

        /// <summary>Kosu ici seviye; sonuc ekrani okur.</summary>
        public int PlayerLevel => xp != null ? xp.Level : 1;
        public int Gold { get; private set; }

        WaveDirector waves;
        XpSystem xp;
        UpgradePool upgrades;
        PoolRegistry pools;
        EnemyManager enemies;
        ProjectileManager projectiles;
        PickupManager pickups;
        InputReader input;
        CameraFollow cameraFollow;
        HitStop hitStop;

        void Awake()
        {
            // DIKKAT: Services.Clear() burada cagrilmaz. Ayni GameObject uzerindeki
            // diger sistemler Awake'te kendini kaydeder ve sira garantisi yoktur;
            // temizlemek o kayitlari silebilir. Sahne yeniden yuklendiginde her tip
            // zaten yeni ornegiyle uzerine yazilir.
            GameEvents.ClearAll();
            Services.Register(this);
            Time.timeScale = 1f;

            // Mobilde hedef 60 FPS
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        void OnDestroy()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.PlayerDamaged -= OnPlayerDamaged;
            if (Services.Get<GameManager>() == this) Services.Unregister<GameManager>();
            Time.timeScale = 1f;
        }

        void Start()
        {
            ResolveServices();
            StartRun();
        }

        void ResolveServices()
        {
            pools = Services.Get<PoolRegistry>();
            enemies = Services.Get<EnemyManager>();
            projectiles = Services.Get<ProjectileManager>();
            pickups = Services.Get<PickupManager>();
            waves = Services.Get<WaveDirector>();
            xp = Services.Get<XpSystem>();
            upgrades = Services.Get<UpgradePool>();
            input = Services.Get<InputReader>();
            cameraFollow = Services.Get<CameraFollow>();
            hitStop = Services.Get<HitStop>();
        }

        public void StartRun()
        {
            if (config == null)
            {
                Debug.LogError("[AKIM] GameConfig atanmamis. Tools > AKIM > Projeyi Kur calistirilmali.");
                return;
            }

            ElapsedTime = 0f;
            Kills = 0;
            Gold = 0;
            DamageTaken = 0f;

            // Menuden gelen secim Inspector'daki degerleri ezer; oyun sahnesini
            // tek basina calistirirken Inspector gecerli kalir.
            Mode = RequestedMode;
            Level = RequestedLevel != null ? RequestedLevel : level;
            if (Mode == RunMode.Campaign && Level == null) Mode = RunMode.Endless;

            PrewarmPools();

            // Menuden secilen karakter onceliklidir; Inspector'daki alan
            // sadece oyun sahnesini tek basina calistirirken devreye girer.
            var chosen = FindSelectedCharacter() ?? character
                ?? (config.characters.Count > 0 ? config.characters[0] : null);

            if (chosen == null)
            {
                Debug.LogError("[AKIM] Karakter verisi yok.");
                return;
            }

            SpawnPlayer(chosen);
            activeCharacterId = chosen.id;

            // Kalici yukseltmeler karakterin taban degerlerinin USTUNE biner.
            // StatBlock her kosuda sifirlandigi icin birikme riski yok.
            Services.Get<MetaProgression>()?.ApplyTo(Player);
            ApplyLevelModifiers();

            // Kalintilar oyuncuya yazar; oyuncu dogduktan SONRA baglanmali.
            Services.Get<Progression.RelicSystem>()?.Bind(Player);

            xp?.Setup(config, Player);
            upgrades?.Setup(config, Player);
            waves?.Setup(config);

            cameraFollow?.SnapToPlayer();

            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.PlayerDamaged -= OnPlayerDamaged;
            GameEvents.PlayerDamaged += OnPlayerDamaged;

            GameEvents.RaiseGoldChanged(Gold);
            GameEvents.RaiseKillCountChanged(Kills);

            State = GameState.Playing;
            input?.SetEnabled(true);
            waves?.Begin();
            GameEvents.RaiseRunStarted();
        }

        /// <summary>Menude secilen aracin verisini bulur.</summary>
        CharacterData FindSelectedCharacter()
        {
            string id = UI.MainMenuController.SelectedCharacterId;
            if (string.IsNullOrEmpty(id) || config == null) return null;

            for (int i = 0; i < config.characters.Count; i++)
            {
                var c = config.characters[i];
                if (c != null && c.id == id) return c;
            }
            return null;
        }

        void PrewarmPools()
        {
            if (pools == null) return;
            if (config.enemyPrefab != null) pools.Prewarm(config.enemyPrefab, config.prewarmEnemies);
            if (config.projectilePrefab != null) pools.Prewarm(config.projectilePrefab, config.prewarmProjectiles);
            if (config.xpGemPrefab != null) pools.Prewarm(config.xpGemPrefab, config.prewarmGems);
            if (config.goldCoinPrefab != null) pools.Prewarm(config.goldCoinPrefab, 40);
            if (config.damageTextPrefab != null) pools.Prewarm(config.damageTextPrefab, config.prewarmDamageText);
            if (config.hitSparkPrefab != null) pools.Prewarm(config.hitSparkPrefab, 48);
            if (config.deathBurstPrefab != null) pools.Prewarm(config.deathBurstPrefab, 48);
        }

        void SpawnPlayer(CharacterData data)
        {
            if (Player == null)
            {
                Vector3 pos = playerSpawnPoint != null ? playerSpawnPoint.position : Vector3.zero;
                var go = Instantiate(config.playerPrefab, pos, Quaternion.identity);
                go.name = "Player";
                Player = go.GetComponent<PlayerController>();
            }
            else
            {
                Player.transform.position = playerSpawnPoint != null ? playerSpawnPoint.position : Vector3.zero;
            }

            Player.Setup(data);
        }

        void Update()
        {
            if (State != GameState.Playing) return;

            ElapsedTime += Time.deltaTime;

            // Sefer: sure dolunca kazanilir. Boss'lu seviyelerde boss'un
            // yenilmesi de bitirir (BossManager bildirir).
            if (Mode == RunMode.Campaign && Level != null && Level.boss == null &&
                ElapsedTime >= Level.duration)
            {
                OnLevelCleared();
            }
        }

        void OnPlayerDamaged(float amount)
        {
            DamageTaken += amount;
        }

        /// <summary>Seviyeye ozel kurallari uygular. Sonsuz modda hicbir sey yapmaz.</summary>
        void ApplyLevelModifiers()
        {
            if (Mode != RunMode.Campaign || Level == null || Player == null) return;

            if (Level.Has(LevelModifier.KaranlikKusatma))
            {
                var light = Player.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>(true);
                if (light != null) light.pointLightOuterRadius *= 0.5f;
            }

            if (Level.Has(LevelModifier.TekKursun))
            {
                // hasarin x3, canin 1: her temas olumcul
                Player.Stats.AddMult(Combat.Stat.Damage, 2f);
                Player.Stats.SetBase(Combat.Stat.MaxHealth, 1f);
            }

            if (Level.Has(LevelModifier.MiknatisYok))
            {
                Player.Stats.SetBase(Combat.Stat.PickupRadius, 0.5f);
            }

            Player.Health.Setup(Player, Player.Character.invulnerability);
        }

        /// <summary>Sefer seviyesi basariyla bitti.</summary>
        public void OnLevelCleared()
        {
            if (State != GameState.Playing) return;
            State = GameState.Won;

            waves?.Stop();
            input?.SetEnabled(false);
            hitStop?.ResetAll();

            int stars = CalculateStars();
            int reward = Level != null ? Level.goldReward + Level.goldPerStar * stars : 0;
            Gold += reward;

            var meta = Services.Get<MetaProgression>();
            if (meta != null && Level != null)
            {
                meta.Data?.SetStars(Level.id, stars);
                meta.SubmitRun(activeCharacterId, ElapsedTime, Kills, xp != null ? xp.Level : 1, Gold);
            }

            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.LevelUp);
            GameEvents.RaiseRunWon(stars, ElapsedTime, Kills, Gold);
        }

        /// <summary>
        /// 1 yildiz: bitirdin. 2: az hasar aldin. 3: cok dusman oldurdun.
        /// Hedefler oyuncuyu "sadece hayatta kal"dan cikarip oynamaya iter.
        /// </summary>
        public int CalculateStars()
        {
            if (Level == null) return 1;

            int stars = 1;
            if (DamageTaken <= Level.starDamageLimit) stars++;
            if (Kills >= Level.starKillTarget) stars++;
            return stars;
        }

        void OnEnemyKilled(Vector2 position, int xpValue, int goldValue)
        {
            Kills++;
            GameEvents.RaiseKillCountChanged(Kills);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            float mult = Player != null ? Player.Stats.Get(Combat.Stat.GoldGain) : 1f;
            Gold += Mathf.Max(1, Mathf.RoundToInt(amount * mult));
            GameEvents.RaiseGoldChanged(Gold);
        }

        /// <summary>LevelUpManager panel acarken/kapatirken cagirir.</summary>
        public void SetLevelUpState(bool active)
        {
            if (State == GameState.Dead) return;
            State = active ? GameState.LevelUp : GameState.Playing;
            input?.SetEnabled(!active);
        }

        /// <summary>
        /// DURAKLATMA. Durum enum'unda "Paused" vardi ama hic kullanilmiyordu:
        /// oyunda duraklatma yoktu, telefon arka plana gidip donunce oyun aniden
        /// devam ediyordu. HitStop'u da askiya alir (yoksa timeScale'i 1'e ceker).
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (paused && State != GameState.Playing) return;
            if (!paused && State != GameState.Paused) return;

            State = paused ? GameState.Paused : GameState.Playing;
            input?.SetEnabled(!paused);
            Time.timeScale = paused ? 0f : 1f;
            GameEvents.RaiseLevelUpPanelToggled(paused);
        }

        /// <summary>Duraklatma menusunden cikis: toplanan altin yine kaydedilir.</summary>
        public void AbandonRun()
        {
            if (State == GameState.Dead || State == GameState.Won) return;
            int level = xp != null ? xp.Level : 1;
            Services.Get<MetaProgression>()?.SubmitRun(activeCharacterId, ElapsedTime, Kills, level, Gold);
            State = GameState.Dead;
            Time.timeScale = 1f;
        }

        public void OnPlayerDied()
        {
            if (State == GameState.Dead) return;
            State = GameState.Dead;

            waves?.Stop();
            input?.SetEnabled(false);
            hitStop?.ResetAll();

            Services.Get<CameraShake>()?.Shake(1f, 0.6f);

            int level = xp != null ? xp.Level : 1;

            // altin ve rekorlar diske yazilir: oyuncu kaybetse de ilerler.
            // DIKKAT: imza (id, sure, oldurme, SEVIYE, ALTIN). Burada altin ve
            // seviye ters verilmisti; olen oyuncu altin yerine "seviye kadar"
            // altin aliyordu — yani neredeyse hic. Kosularin cogu olumle
            // bittigi icin meta ilerleme pratikte calismiyordu.
            Services.Get<MetaProgression>()?.SubmitRun(activeCharacterId, ElapsedTime, Kills, level, Gold);

            GameEvents.RaiseRunEnded(ElapsedTime, Kills, Gold, level);
        }

        /// <summary>Sonuc ekranindaki "Tekrar" butonu.</summary>
        public void Restart()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
        }

        public void ClearRunObjects()
        {
            enemies?.ClearAll();
            projectiles?.ClearAll();
            pickups?.ClearAll();
            Services.Get<DamageTextSpawner>()?.ClearAll();
        }
    }
}
