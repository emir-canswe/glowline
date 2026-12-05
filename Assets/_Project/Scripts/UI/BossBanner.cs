using Akim.Core;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Boss giris yazisi + can bari.
    ///
    /// Giris aninda muzik kesilir, isim buyuyerek gelir ve soner; geriye
    /// ekranin ustunde duran can bari kalir. Boss yenilince bar kayarak cikar.
    /// </summary>
    public class BossBanner : MonoBehaviour
    {
        [Header("Giris")]
        public CanvasGroup introGroup;
        public TextMeshProUGUI nameLabel;
        public TextMeshProUGUI subtitleLabel;
        public float introHold = 1.6f;
        public float introFade = 0.35f;

        [Header("Can bari")]
        public CanvasGroup barGroup;
        public Image healthFill;
        public Image healthGhost;
        public TextMeshProUGUI barNameLabel;
        public float ghostSpeed = 0.8f;

        float displayed = 1f;
        float ghost = 1f;
        bool visible;

        void OnEnable()
        {
            GameEvents.BossSpawned += OnBossSpawned;
            GameEvents.BossHealthChanged += OnBossHealth;
            GameEvents.BossDefeated += OnBossDefeated;
        }

        void OnDisable()
        {
            GameEvents.BossSpawned -= OnBossSpawned;
            GameEvents.BossHealthChanged -= OnBossHealth;
            GameEvents.BossDefeated -= OnBossDefeated;
        }

        void Start()
        {
            HideAll();
        }

        void HideAll()
        {
            if (introGroup != null) { introGroup.alpha = 0f; introGroup.gameObject.SetActive(false); }
            if (barGroup != null) { barGroup.alpha = 0f; barGroup.gameObject.SetActive(false); }
            visible = false;
        }

        void OnBossSpawned(string bossName, string subtitle)
        {
            if (nameLabel != null) nameLabel.text = bossName;
            if (subtitleLabel != null) subtitleLabel.text = subtitle;
            if (barNameLabel != null) barNameLabel.text = bossName;

            displayed = 1f;
            ghost = 1f;
            visible = true;

            if (healthFill != null) UiFill.Set(healthFill, 1f);
            if (healthGhost != null) UiFill.Set(healthGhost, 1f);

            // isim: buyuyerek gelir, bekler, soner
            if (introGroup != null)
            {
                introGroup.gameObject.SetActive(true);
                Tweener.FadeCanvas(introGroup, 0f, 1f, introFade);
                Tweener.PunchScale(nameLabel != null ? nameLabel.transform : introGroup.transform,
                                   2.2f, 1f, 0.55f);

                Tweener.Play(introFade, _ => { }, Ease.Linear, introHold, true, () =>
                {
                    if (introGroup == null) return;
                    Tweener.FadeCanvas(introGroup, introGroup.alpha, 0f, introFade, 0f, () =>
                    {
                        if (introGroup != null) introGroup.gameObject.SetActive(false);
                    });
                });
            }

            // can bari yukaridan kayarak iner
            if (barGroup != null)
            {
                barGroup.gameObject.SetActive(true);
                Tweener.FadeCanvas(barGroup, 0f, 1f, introFade, introHold * 0.5f);
            }
        }

        void OnBossHealth(float normalized)
        {
            displayed = Mathf.Clamp01(normalized);
            if (healthFill != null) UiFill.Set(healthFill, displayed);
        }

        void OnBossDefeated(string bossName)
        {
            visible = false;

            if (barGroup != null)
            {
                Tweener.FadeCanvas(barGroup, barGroup.alpha, 0f, 0.5f, 0.3f, () =>
                {
                    if (barGroup != null) barGroup.gameObject.SetActive(false);
                });
            }
        }

        void Update()
        {
            // gecikmeli kirmizi bar: ne kadar hasar verdigini gosterir
            if (!visible || healthGhost == null) return;

            if (ghost > displayed)
                ghost = Mathf.MoveTowards(ghost, displayed, ghostSpeed * Time.unscaledDeltaTime);
            else
                ghost = displayed;

            UiFill.Set(healthGhost, ghost);
        }
    }
}
