using Akim.Core;
using Akim.Meta;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Ana menunun yonlendiricisi. Panelleri acip kapatir ve oyunu baslatir.
    ///
    /// Menu ile oyun AYRI SAHNELER: oyun sahnesi her kosuda sifirdan kurulur,
    /// menude kalan bayat nesneler kosuya sizmaz. Kalici ilerleme
    /// (MetaProgression) DontDestroyOnLoad ile ikisi arasinda tasinir.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public enum Panel { Home, Campaign, Characters, Core, Settings }

        [Header("Paneller")]
        public CanvasGroup homePanel;
        public CanvasGroup campaignPanel;
        public CanvasGroup charactersPanel;
        public CanvasGroup corePanel;
        public CanvasGroup settingsPanel;

        [Header("Butonlar")]
        public Button playButton;
        public Button campaignButton;
        public Button charactersButton;
        public Button coreButton;
        public Button settingsButton;
        public Button backButton;

        [Header("Ust bilgi")]
        public TextMeshProUGUI goldLabel;
        public TextMeshProUGUI bestLabel;

        [Header("Sahne")]
        public string gameSceneName = "02_Game";
        public float fadeDuration = 0.22f;

        MetaProgression meta;
        Panel current = Panel.Home;

        void Start()
        {
            meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;

            if (playButton != null) playButton.onClick.AddListener(StartRun);
            if (campaignButton != null) campaignButton.onClick.AddListener(() => Show(Panel.Campaign));
            if (charactersButton != null) charactersButton.onClick.AddListener(() => Show(Panel.Characters));
            if (coreButton != null) coreButton.onClick.AddListener(() => Show(Panel.Core));
            if (settingsButton != null) settingsButton.onClick.AddListener(() => Show(Panel.Settings));
            if (backButton != null) backButton.onClick.AddListener(() => Show(Panel.Home));

            if (meta != null)
            {
                meta.GoldChanged += OnGoldChanged;
                meta.ApplySettings();
            }

            RefreshHeader();
            Show(Panel.Home, instant: true);
        }

        void OnDestroy()
        {
            if (meta != null) meta.GoldChanged -= OnGoldChanged;
        }

        void OnGoldChanged(int gold) => RefreshHeader();

        void RefreshHeader()
        {
            if (meta == null || meta.Data == null) return;

            if (goldLabel != null) goldLabel.text = meta.Data.gold.ToString();

            if (bestLabel != null)
            {
                var record = meta.Data.GetRecord(SelectedCharacterId);
                int seconds = Mathf.FloorToInt(record.bestTime);
                bestLabel.text = record.bestTime > 0f
                    ? $"{Loc.T("EN İYİ")}  {seconds / 60}:{seconds % 60:00}"
                    : Loc.T("İLK KOŞU");
            }
        }

        /// <summary>Secili karakter; karakter paneli degistirir, oyun sahnesi okur.</summary>
        public static string SelectedCharacterId { get; set; } = "kivilcim";

        /// <summary>Geri tusu: alt paneldeyse ana ekrana doner (true); ana ekrandaysa false.</summary>
        public bool GoBack()
        {
            if (current == Panel.Home) return false;
            Show(Panel.Home);
            return true;
        }

        /// <summary>Dil degisince kodla yazilan ust bilgi de yenilensin.</summary>
        public void RefreshTexts() => RefreshHeader();

        public void Show(Panel panel, bool instant = false)
        {
            current = panel;

            Toggle(homePanel, panel == Panel.Home, instant);
            Toggle(campaignPanel, panel == Panel.Campaign, instant);
            Toggle(charactersPanel, panel == Panel.Characters, instant);
            Toggle(corePanel, panel == Panel.Core, instant);
            Toggle(settingsPanel, panel == Panel.Settings, instant);

            if (backButton != null) backButton.gameObject.SetActive(panel != Panel.Home);

            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            RefreshHeader();
        }

        void Toggle(CanvasGroup group, bool visible, bool instant)
        {
            if (group == null) return;

            group.blocksRaycasts = visible;
            group.interactable = visible;

            if (instant)
            {
                group.alpha = visible ? 1f : 0f;
                group.gameObject.SetActive(visible);
                return;
            }

            if (visible)
            {
                group.gameObject.SetActive(true);
                Tweener.FadeCanvas(group, 0f, 1f, fadeDuration);
                Tweener.PunchScale(group.transform, 0.96f, 1f, fadeDuration * 1.4f);
            }
            else if (group.gameObject.activeSelf)
            {
                Tweener.FadeCanvas(group, group.alpha, 0f, fadeDuration * 0.7f, 0f, () =>
                {
                    if (group != null && current != PanelOf(group)) group.gameObject.SetActive(false);
                });
            }
        }

        Panel PanelOf(CanvasGroup group)
        {
            if (group == homePanel) return Panel.Home;
            if (group == campaignPanel) return Panel.Campaign;
            if (group == charactersPanel) return Panel.Characters;
            if (group == corePanel) return Panel.Core;
            return Panel.Settings;
        }

        /// <summary>SONSUZ: hedefsiz, ne kadar dayanirsan.</summary>
        public void StartRun()
        {
            Core.GameManager.RequestedMode = Core.RunMode.Endless;
            Core.GameManager.RequestedLevel = null;

            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            meta?.Save();
            SceneManager.LoadScene(gameSceneName);
        }
    }
}
