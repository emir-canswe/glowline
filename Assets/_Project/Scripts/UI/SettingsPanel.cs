using Akim.Core;
using Akim.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Ayarlar: ses, titresim ve ilerlemeyi sifirlama.
    ///
    /// Sifirlama IKI ADIMLI: tek dokunusla butun ilerlemenin silinmesi kaza
    /// davetiyesi olur. Once "emin misin" durumuna gecer, ikinci dokunusla siler.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Ses")]
        public Slider volumeSlider;
        public Toggle muteToggle;
        public TextMeshProUGUI volumeLabel;

        [Header("Titresim")]
        public Toggle hapticsToggle;

        [Header("Sifirlama")]
        public Button resetButton;
        public TextMeshProUGUI resetLabel;
        [Tooltip("Onay bu sure sonunda iptal olur.")]
        public float confirmWindow = 3f;

        [Header("Bilgi")]
        public TextMeshProUGUI statsLabel;
        public TextMeshProUGUI versionLabel;

        [Header("Dil")]
        public Button languageButton;
        public TextMeshProUGUI languageLabel;

        MetaProgression meta;
        bool awaitingConfirm;
        float confirmTimer;

        void Start()
        {
            meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }
            if (muteToggle != null) muteToggle.onValueChanged.AddListener(OnMuteChanged);
            if (hapticsToggle != null) hapticsToggle.onValueChanged.AddListener(OnHapticsChanged);
            if (resetButton != null) resetButton.onClick.AddListener(OnResetPressed);
            if (languageButton != null) languageButton.onClick.AddListener(OnLanguagePressed);

            LoadValues();
        }

        void OnEnable()
        {
            CancelConfirm();
            LoadValues();
        }

        void LoadValues()
        {
            UpdateLanguageLabel();
            if (versionLabel != null) versionLabel.text = "Glowline v" + Application.version;
            if (meta == null || meta.Data == null) return;

            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(meta.Data.masterVolume);
            if (muteToggle != null) muteToggle.SetIsOnWithoutNotify(meta.Data.muted);
            if (hapticsToggle != null) hapticsToggle.SetIsOnWithoutNotify(meta.Data.hapticsEnabled);

            UpdateVolumeLabel();
            UpdateStats();
        }

        void UpdateVolumeLabel()
        {
            if (volumeLabel == null || meta?.Data == null) return;
            int vol = Mathf.RoundToInt(meta.Data.masterVolume * 100f);
            volumeLabel.text = Loc.IsEnglish ? $"VOLUME  {vol}%" : $"SES  %{vol}";
        }

        void UpdateStats()
        {
            if (statsLabel == null || meta?.Data == null) return;

            var data = meta.Data;
            statsLabel.text =
                Loc.F("Toplam koşu: {0}", data.totalRuns) + "\n" +
                Loc.F("Toplam öldürme: {0}", data.totalKills) + "\n" +
                Loc.F("Toplam altın: {0}", data.totalGoldEarned);
        }

        void OnVolumeChanged(float value)
        {
            if (meta?.Data == null) return;
            meta.Data.masterVolume = value;
            meta.ApplySettings();
            meta.Save();
            UpdateVolumeLabel();
        }

        void OnMuteChanged(bool value)
        {
            if (meta?.Data == null) return;
            meta.Data.muted = value;
            meta.ApplySettings();
            meta.Save();
        }

        void OnHapticsChanged(bool value)
        {
            if (meta?.Data == null) return;
            meta.Data.hapticsEnabled = value;
            meta.ApplySettings();
            meta.Save();
        }

        void OnLanguagePressed()
        {
            var next = Loc.IsEnglish ? Language.Turkish : Language.English;
            if (meta != null && meta.Data != null)
            {
                meta.Data.language = next == Language.English ? "en" : "tr";
                meta.Save();
            }
            Loc.Set(next);
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            LoadValues();
            var menu = FindFirstObjectByType<MainMenuController>();
            menu?.RefreshTexts();
        }

        void UpdateLanguageLabel()
        {
            if (languageLabel != null) languageLabel.text = Loc.IsEnglish ? "LANGUAGE: ENGLISH" : "DİL: TÜRKÇE";
        }

        void OnResetPressed()
        {
            if (!awaitingConfirm)
            {
                awaitingConfirm = true;
                confirmTimer = confirmWindow;
                if (resetLabel != null) resetLabel.text = Loc.T("EMİN MİSİN? TEKRAR BAS");
                Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
                return;
            }

            meta?.ResetProgress();
            CancelConfirm();
            LoadValues();
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
        }

        void CancelConfirm()
        {
            awaitingConfirm = false;
            confirmTimer = 0f;
            if (resetLabel != null) resetLabel.text = Loc.T("İLERLEMEYİ SIFIRLA");
        }

        void Update()
        {
            if (!awaitingConfirm) return;

            confirmTimer -= Time.unscaledDeltaTime;
            if (confirmTimer <= 0f) CancelConfirm();
        }
    }
}
