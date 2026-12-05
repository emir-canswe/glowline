using Akim.Core;
using Akim.Spawning;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Ust arayuz: can, XP, seviye, sure, oldurme, altin.
    /// Hicbir sistemi tanimaz; sadece GameEvents dinler.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("Can")]
        public Image healthFill;
        public TextMeshProUGUI healthLabel;

        [Header("XP")]
        public Image xpFill;
        public TextMeshProUGUI levelLabel;

        [Header("Sayaclar")]
        public TextMeshProUGUI timerLabel;
        public TextMeshProUGUI killLabel;
        public TextMeshProUGUI goldLabel;

        [Header("Animasyon")]
        [Tooltip("Can barinin arkasindaki gecikmeli kirmizi bar.")]
        public Image healthGhost;
        public float ghostCatchUpDelay = 0.35f;
        public float ghostSpeed = 1.4f;

        GameManager game;
        WaveDirector waves;
        Akim.Enemies.BossManager bosses;
        string lastBossText;

        static readonly Color BossOrange = new Color(1f, 0.42f, 0f);

        float displayedHealth = 1f;
        float ghostValue = 1f;
        float ghostTimer;
        int lastShownSecond = -1;

        // XP bari aninda ziplamak yerine akarak dolar — kristal toplamak
        // boylece surekli bir "ilerliyorum" hissi verir
        float displayedXp;
        float targetXp;
        int shownLevel = 1;
        [Header("XP bari")]
        public float xpFillSpeed = 2.6f;

        void OnEnable()
        {
            GameEvents.HealthChanged += OnHealth;
            GameEvents.XpChanged += OnXp;
            GameEvents.GoldChanged += OnGold;
            GameEvents.KillCountChanged += OnKills;
            GameEvents.LeveledUp += OnLevelUp;
        }

        void OnDisable()
        {
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.XpChanged -= OnXp;
            GameEvents.GoldChanged -= OnGold;
            GameEvents.KillCountChanged -= OnKills;
            GameEvents.LeveledUp -= OnLevelUp;
        }

        void Start()
        {
            game = Services.Get<GameManager>();
            waves = Services.Get<WaveDirector>();
            bosses = Services.Get<Akim.Enemies.BossManager>();
            OnGold(0);
            OnKills(0);
        }

        void OnHealth(float current, float max)
        {
            float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (normalized < displayedHealth) ghostTimer = ghostCatchUpDelay;
            else ghostValue = normalized;

            displayedHealth = normalized;

            if (healthFill != null) UiFill.Set(healthFill, normalized);
            if (healthLabel != null)
                healthLabel.text = $"{Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }

        void OnXp(int level, float progress)
        {
            float clamped = Mathf.Clamp01(progress);

            // Seviye atlayinca ilerleme ~1'den ~0'a duser. Yumusak gecis bunu
            // GERI SARIYORMUS gibi gosterirdi; onun yerine bari bir an doldurup
            // sifirliyoruz: "doldu ve yeniden basladi" okunur.
            if (level != shownLevel)
            {
                shownLevel = level;
                if (xpFill != null) UiFill.Set(xpFill, 1f);
                displayedXp = 0f;
            }

            targetXp = clamped;
            // Rozetin ustunde "SEVİYE" yaziyor; burasi sadece rakam.
            if (levelLabel != null) levelLabel.text = level.ToString();
        }

        void OnLevelUp(int level)
        {
            if (levelLabel != null) Tweener.PunchScale(levelLabel.transform, 1.5f, 1f, 0.35f);
        }

        void OnGold(int gold)
        {
            if (goldLabel == null) return;
            goldLabel.text = gold.ToString();
            Tweener.PunchScale(goldLabel.transform, 1.25f, 1f, 0.22f);
        }

        void OnKills(int kills)
        {
            if (killLabel != null) killLabel.text = kills.ToString();
        }

        void Update()
        {
            // Sure: Sonsuz'da YUKARI sayar (ne kadar dayandin),
            // Sefer'de GERI sayar (ne kadar kaldi). Ikisi farkli duygu.
            if (timerLabel != null && game != null)
            {
                bool campaign = game.Mode == RunMode.Campaign && game.Level != null;
                int totalSeconds = campaign
                    ? Mathf.CeilToInt(game.TimeRemaining)
                    : Mathf.FloorToInt(game.ElapsedTime);

                // Sefer'de sure bitince boss geliyor. Donmus bir "0:00" oyuncuya
                // sayacin bozuldugunu dusundurur; yerine ne oldugunu yaziyoruz.
                bool bossPhase = campaign && totalSeconds <= 0;
                if (bossPhase)
                {
                    string text = bosses != null && bosses.BossActive ? "BOSS" : "GELİYOR";
                    if (text != lastBossText)
                    {
                        lastBossText = text;
                        lastShownSecond = int.MinValue;
                        timerLabel.text = text;
                        timerLabel.color = BossOrange;
                        Tweener.PunchScale(timerLabel.transform, 1.35f, 1f, 0.3f);
                    }
                }
                else if (totalSeconds != lastShownSecond)
                {
                    lastShownSecond = totalSeconds;
                    timerLabel.text = $"{totalSeconds / 60}:{totalSeconds % 60:00}";

                    // son 10 saniyede kirmizilasip nabiz atar
                    if (campaign && totalSeconds <= 10 && totalSeconds > 0)
                    {
                        timerLabel.color = new Color(1f, 0.23f, 0.42f);
                        Tweener.PunchScale(timerLabel.transform, 1.3f, 1f, 0.25f);
                    }
                }
            }

            // XP bari akarak dolar
            if (xpFill != null && !Mathf.Approximately(displayedXp, targetXp))
            {
                displayedXp = Mathf.MoveTowards(displayedXp, targetXp,
                                                xpFillSpeed * Time.unscaledDeltaTime);
                UiFill.Set(xpFill, displayedXp);
            }

            // gecikmeli can bari
            if (healthGhost != null)
            {
                if (ghostTimer > 0f) ghostTimer -= Time.unscaledDeltaTime;
                else if (ghostValue > displayedHealth)
                    ghostValue = Mathf.MoveTowards(ghostValue, displayedHealth, ghostSpeed * Time.unscaledDeltaTime);

                UiFill.Set(healthGhost, ghostValue);
            }
        }
    }
}
