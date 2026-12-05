using Akim.Core;
using Akim.Data;
using Akim.Meta;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Kosu sonu ekrani. Iki durumu da gosterir:
    ///   - OLUM (Sonsuz veya Sefer): sure, oldurme, altin, seviye
    ///   - ZAFER (Sefer): kazanilan yildizlar + sonraki seviye butonu
    ///
    /// Yildizlar sirayla ve ziplayarak gelir; ucuncu yildiz hep en gec gelir ki
    /// oyuncu "acaba uc mu olacak" gerilimini yasasin.
    /// </summary>
    public class ResultPanel : MonoBehaviour
    {
        [Header("Parcalar")]
        public CanvasGroup group;
        public TextMeshProUGUI titleLabel;
        public TextMeshProUGUI timeValue;
        public TextMeshProUGUI killValue;
        public TextMeshProUGUI goldValue;
        public TextMeshProUGUI levelValue;
        public Button restartButton;
        public Button menuButton;
        public Button nextButton;
        [Tooltip("Menu sahnesinin adi.")]
        public string menuSceneName = "01_MainMenu";

        [Header("Yildizlar")]
        public Image[] stars;
        public Sprite starOnSprite;
        public Sprite starOffSprite;
        [Tooltip("Her yildizin neden kazanildigini/kacirildigini yazar.")]
        public TextMeshProUGUI starHint;
        public Color starEarned = new Color(1f, 0.77f, 0.28f);
        public Color starMissed = new Color(1f, 1f, 1f, 0.15f);

        [Header("Ayar")]
        public float appearDelay = 0.9f;
        public float fadeDuration = 0.4f;

        GameManager game;
        LevelData nextLevel;

        void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (restartButton != null) restartButton.onClick.AddListener(OnRestart);
            if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
            if (nextButton != null) nextButton.onClick.AddListener(OnNext);
        }

        void OnEnable()
        {
            GameEvents.RunEnded += OnRunEnded;
            GameEvents.RunWon += OnRunWon;
        }

        void OnDisable()
        {
            GameEvents.RunEnded -= OnRunEnded;
            GameEvents.RunWon -= OnRunWon;
        }

        void Start()
        {
            game = Services.Get<GameManager>();
            HideInstant();
        }

        /// <summary>
        /// Gorunmez yapar ama nesneyi KAPATMAZ.
        ///
        /// Bu panel RunEnded/RunWon olaylarini KENDISI dinliyor. Kapali bir
        /// nesnede OnEnable hic calismaz; kapatirsak abone olamaz ve ne olum
        /// ekrani ne zafer ekrani bir daha acilir. Bu yuzden gorunurluk
        /// tamamen CanvasGroup'un isi.
        /// </summary>
        void HideInstant()
        {
            if (group == null) return;

            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        // ------------------------------------------------------------------

        void OnRunEnded(float time, int kills, int gold, int level)
        {
            Show("IŞIK SÖNDÜ", time, kills, gold, level, stars: -1);
        }

        void OnRunWon(int starCount, float time, int kills, int gold)
        {
            if (game == null) game = Services.Get<GameManager>();
            // Basligi seviyenin kendi adi yapmak zaferi kisisellestirir:
            // "SEVİYE TAMAM" degil, "ŞALTER" dusurduk.
            var level = game != null ? game.Level : null;
            string title = level != null && !string.IsNullOrEmpty(level.displayName)
                ? Loc.Upper(Loc.T(level.displayName))
                : Loc.T("SEVİYE TAMAM");

            Show(title, time, kills, gold, game != null ? game.PlayerLevel : 1, starCount);
        }

        void Show(string title, float time, int kills, int gold, int level, int stars)
        {

            if (titleLabel != null)
            {
                titleLabel.text = title;
                titleLabel.color = stars >= 0 ? new Color(0.49f, 1f, 0.70f) : new Color(1f, 0.23f, 0.42f);
            }

            int seconds = Mathf.FloorToInt(time);
            if (timeValue != null) timeValue.text = $"{seconds / 60}:{seconds % 60:00}";
            if (killValue != null) killValue.text = kills.ToString();
            if (goldValue != null) goldValue.text = gold.ToString();
            if (levelValue != null) levelValue.text = level.ToString();

            ShowStars(stars);
            ResolveNextLevel(stars >= 0);

            if (group != null)
            {
                group.blocksRaycasts = true;
                group.interactable = true;
                Tweener.FadeCanvas(group, 0f, 1f, fadeDuration, appearDelay);
            }

            if (titleLabel != null)
                Tweener.PunchScale(titleLabel.transform, 1.8f, 1f, 0.5f, appearDelay);
        }

        void ShowStars(int earned)
        {
            bool campaign = earned >= 0;

            if (starHint != null)
            {
                starHint.gameObject.SetActive(campaign);
                if (campaign) starHint.text = BuildStarHint(earned);
            }

            if (stars == null) return;

            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                if (star == null) continue;

                star.gameObject.SetActive(campaign);
                if (!campaign) continue;

                bool got = i < earned;

                // Kacirilan yildiz sonuna kadar sonuk kalir; kazanilan once
                // sonuk baslar, sonra sirasi gelince parlar.
                if (starOffSprite != null) star.sprite = starOffSprite;
                star.color = starOffSprite != null ? Color.white : starMissed;
                star.transform.localScale = Vector3.one;

                if (!got) continue;

                int index = i;
                float at = appearDelay + 0.35f + index * 0.28f;

                if (starOnSprite != null)
                {
                    // sprite degisimi tek anda olmali: yarim yildiz diye bir sey yok
                    Tweener.Play(0.01f, _ =>
                    {
                        if (star == null) return;
                        star.sprite = starOnSprite;
                        star.color = Color.white;
                    }, Ease.Linear, at);
                }
                else
                {
                    Tweener.Play(0.3f, t =>
                    {
                        if (star == null) return;
                        star.color = Color.Lerp(starMissed, starEarned, t);
                    }, Ease.OutQuad, at);
                }

                Tweener.PunchScale(star.transform, 1.9f, 1f, 0.42f, at);
            }
        }

        /// <summary>
        /// Kacirilan yildizin SEBEBINI soyler. "2/3 aldin" demek yetmez; oyuncu
        /// tekrar oynayacaksa neyi duzeltecegini bilmeli.
        /// </summary>
        string BuildStarHint(int earned)
        {
            if (earned >= 3) return Loc.T("Tam puan. Bu seviyede öğreneceğin kalmadı.");

            var level = game != null ? game.Level : null;
            if (level == null) return string.Empty;

            bool damageStar = game.DamageTaken <= level.starDamageLimit;
            bool killStar = game.Kills >= level.starKillTarget;

            if (!damageStar && !killStar)
                return Loc.F("Hasarsız yıldız: en fazla {0} hasar", Mathf.RoundToInt(level.starDamageLimit)) + "   •   " +
                       Loc.F("Avcı yıldızı: {0} öldürme", level.starKillTarget);

            if (!damageStar)
                return Loc.F("Kaçan yıldız: en fazla {0} hasar almalıydın ({1} aldın).",
                             Mathf.RoundToInt(level.starDamageLimit), Mathf.RoundToInt(game.DamageTaken));

            return Loc.F("Kaçan yıldız: {0} düşman gerekiyordu ({1} öldürdün).", level.starKillTarget, game.Kills);
        }

        /// <summary>Kazanildiysa sonraki seviyeyi bul; yoksa butonu gizle.</summary>
        void ResolveNextLevel(bool won)
        {
            nextLevel = null;

            if (!won || game == null || game.Config == null || game.Level == null)
            {
                if (nextButton != null) nextButton.gameObject.SetActive(false);
                return;
            }

            int wantedOrder = game.Level.order + 1;
            var levels = game.Config.levels;

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] != null && levels[i].order == wantedOrder)
                {
                    nextLevel = levels[i];
                    break;
                }
            }

            if (nextButton != null) nextButton.gameObject.SetActive(nextLevel != null);
        }

        // ------------------------------------------------------------------

        void OnNext()
        {
            if (nextLevel == null) return;

            GameManager.RequestedMode = RunMode.Campaign;
            GameManager.RequestedLevel = nextLevel;

            Time.timeScale = 1f;
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        void OnMenu()
        {
            Time.timeScale = 1f;
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
            UnityEngine.SceneManagement.SceneManager.LoadScene(menuSceneName);
        }

        void OnRestart()
        {
            if (game == null) game = Services.Get<GameManager>();
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            game?.Restart();
        }
    }
}
