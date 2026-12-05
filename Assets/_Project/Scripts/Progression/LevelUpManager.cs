using Akim.Audio;
using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.UI;
using UnityEngine;

namespace Akim.Progression
{
    /// <summary>
    /// Seviye atlama akisini yonetir: oyunu durdurur, panelden kart secimi ister,
    /// secileni uygular ve kuyrukta baska seviye varsa tekrar acar.
    ///
    /// Panelin kendisi (gorsel) UI katmaninda; burasi sadece kurallari bilir.
    /// </summary>
    public class LevelUpManager : MonoBehaviour
    {
        [Tooltip("Panel acilmadan once oyunun yavaslayacagi sure.")]
        public float slowInDuration = 0.18f;
        public LevelUpPanel panel;

        [Tooltip("Acikken seviye atlamada oyun DURMAZ; yukseltme kendiliginden uygulanir.")]
        public bool autoUpgrade = true;

        [Tooltip("Bu oldurme sayilarinda yeni silah verilir (otomatik modda).")]
        public int[] weaponKillMilestones = { 12, 45, 110, 220, 380, 600 };

        int kills;
        int nextMilestone;

        readonly Queue<int> pending = new Queue<int>();

        GameManager game;
        UpgradePool pool;
        GameConfig config;
        bool open;
        float slowTimer;
        bool slowing;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<LevelUpManager>() == this) Services.Unregister<LevelUpManager>();
        }

        void OnEnable()
        {
            GameEvents.LeveledUp += OnLeveledUp;
            GameEvents.EnemyKilled += OnEnemyKilled;
        }

        void OnDisable()
        {
            GameEvents.LeveledUp -= OnLeveledUp;
            GameEvents.EnemyKilled -= OnEnemyKilled;
        }

        void OnEnemyKilled(Vector2 pos, int xpValue, int gold)
        {
            if (!autoUpgrade) return;
            kills++;
            if (nextMilestone >= weaponKillMilestones.Length || kills < weaponKillMilestones[nextMilestone]) return;
            nextMilestone++;

            if (game != null && game.State == GameState.Dead) return;
            if (pool == null) pool = Services.Get<UpgradePool>();
            var unlock = pool != null ? pool.PickUnlock() : null;
            if (unlock == null) unlock = pool != null ? pool.PickAuto() : null; // slot doluysa guclendir
            if (unlock == null) return;

            pool.Apply(unlock);
            bool major = unlock.kind == UpgradeKind.WeaponUnlock;
            GameEvents.RaiseUpgradeGained(unlock, major);
            if (major)
            {
                GameEvents.RaiseNotice(Loc.T("YENİ SİLAH"), Loc.T(unlock.title) + "  ·  " + Loc.F("{0} öldürme", kills), unlock.accent);
                AudioManager.Trigger(SfxId.Evolution);
                Services.Get<Feel.CameraShake>()?.Shake(0.25f, 0.2f);
            }
        }

        void AutoApply()
        {
            if (game != null && game.State == GameState.Dead) return;
            if (pool == null) pool = Services.Get<UpgradePool>();
            var pick = pool != null ? pool.PickAuto() : null;
            AudioManager.Trigger(SfxId.LevelUp, 0.7f);

            // aractan yayilan isik halkasi: oyun durmadan "seviye atladin" demenin yolu
            var player = Services.Get<Akim.Player.PlayerController>();
            var cfg = game != null ? game.Config : null;
            var pools = Services.Get<Akim.Pooling.PoolRegistry>();
            if (player != null && cfg != null && cfg.levelPulsePrefab != null && pools != null)
            {
                var go = pools.Spawn(cfg.levelPulsePrefab, player.Position);
                go?.GetComponent<Feel.OneShotEffect>()?.Play(new Color(0.18f, 0.9f, 1f, 0.6f), 1f);
            }
            if (pick == null) return;

            pool.Apply(pick);
            bool major = pick.isEvolution;
            GameEvents.RaiseUpgradeGained(pick, major);
        }

        void Start()
        {
            game = Services.Get<GameManager>();
            pool = Services.Get<UpgradePool>();
            config = game?.Config;
            if (panel != null) panel.Hide(true);
        }

        void OnLeveledUp(int newLevel)
        {
            if (autoUpgrade) { AutoApply(); return; }

            pending.Enqueue(newLevel);
            if (!open && !slowing) BeginSlowIn();
        }

        void BeginSlowIn()
        {
            if (game != null && game.State == GameState.Dead) return;
            slowing = true;
            slowTimer = 0f;

            // HitStop'un timeScale'i geri 1'e cekmesini engellemek icin
            // duraklama bildirimi yavaslama BASLARKEN yapilir, panel acilirken degil.
            game?.SetLevelUpState(true);
            GameEvents.RaiseLevelUpPanelToggled(true);
            AudioManager.Trigger(SfxId.LevelUp);
        }

        void Update()
        {
            if (!slowing) return;

            slowTimer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(slowTimer / Mathf.Max(0.01f, slowInDuration));
            Time.timeScale = Mathf.Lerp(1f, 0f, t);

            if (t >= 1f)
            {
                slowing = false;
                OpenPanel();
            }
        }

        void OpenPanel()
        {
            if (pending.Count == 0) { Close(); return; }

            int level = pending.Dequeue();
            open = true;
            Time.timeScale = 0f;

            if (pool == null) pool = Services.Get<UpgradePool>();
            if (config == null) config = Services.Get<GameManager>()?.Config;

            int cardCount = config != null ? config.cardsPerLevelUp : 3;
            var cards = pool != null ? pool.Draw(cardCount) : null;

            if (panel == null || cards == null || cards.Count == 0)
            {
                // sunacak kart yoksa akisi kilitleme
                Close();
                return;
            }

            panel.Show(level, cards, OnCardChosen);
        }

        void OnCardChosen(UpgradeData chosen)
        {
            pool?.Apply(chosen);

            if (pending.Count > 0)
            {
                panel.Hide(false);
                OpenPanel();
            }
            else
            {
                panel.Hide(false);
                Close();
            }
        }

        void Close()
        {
            open = false;
            slowing = false;
            Time.timeScale = 1f;
            game?.SetLevelUpState(false);
            GameEvents.RaiseLevelUpPanelToggled(false);
        }
    }
}
