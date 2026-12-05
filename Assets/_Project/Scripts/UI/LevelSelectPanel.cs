using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Akim.UI
{
    /// <summary>
    /// SEFER — 24 seviyelik kampanya haritasi.
    ///
    /// Harita KAYDIRILMAZ: 4 bolge x 6 seviye tek ekrana sigar. Kaydirmali bir
    /// liste "nerede kaldim" sorusunu her acilista yeniden sordurur; ayrica
    /// maske + yerlesim + kaydirma katmani ucu de sessizce bozulabilen uc ayri
    /// yer demekti. Tek ekranda 24 kare hem daha okunakli hem daha az kirilgan.
    ///
    /// Kilit kurali seffaf: bir onceki seviyeyi bitirdiysen sonraki acilir.
    /// Kilitli seviyeler gizlenmez, solgun gosterilir — oyuncu yolun tamamini gorsun.
    /// </summary>
    public class LevelSelectPanel : MonoBehaviour
    {
        [Header("Veri")]
        public GameConfig config;

        [Header("Parcalar")]
        [Tooltip("24 kare, bolge bolge sirali. Sahne kurucusu doldurur.")]
        public LevelButton[] slots;
        public TextMeshProUGUI starTotalLabel;
        [Tooltip("Siradaki seviyenin adini ve kural kirici ozelliklerini yazar.")]
        public TextMeshProUGUI hintLabel;

        [Header("Sahne")]
        public string gameSceneName = "02_Game";

        readonly List<LevelData> ordered = new List<LevelData>(24);

        MetaProgression meta;
        bool built;

        void Start()
        {
            meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;
            Build();
        }

        void OnEnable()
        {
            if (built) Refresh();
        }

        void Build()
        {
            if (built || config == null || slots == null) return;

            ordered.Clear();
            foreach (var level in config.levels)
                if (level != null) ordered.Add(level);

            ordered.Sort((a, b) => a.order.CompareTo(b.order));

            built = true;
            Refresh();
        }

        public void Refresh()
        {
            if (meta == null) meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;
            if (slots == null) return;

            bool previousCleared = true;   // ilk seviye her zaman acik
            int totalStars = 0;
            LevelData nextLevel = null;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;

                var level = i < ordered.Count ? ordered[i] : null;

                int stars = meta?.Data != null && level != null ? meta.Data.GetStars(level.id) : 0;
                bool cleared = stars > 0;
                bool unlocked = previousCleared;
                bool isNext = unlocked && !cleared;

                if (isNext && nextLevel == null) nextLevel = level;

                slots[i].Bind(level, stars, unlocked, isNext, OnLevelChosen);

                totalStars += stars;
                previousCleared = cleared;
            }

            if (starTotalLabel != null)
                starTotalLabel.text = $"{totalStars} / {ordered.Count * 3}";

            if (hintLabel != null)
                hintLabel.text = BuildHint(nextLevel);
        }

        /// <summary>
        /// Ipucu satiri siradaki seviyeyi tanitir. Karede sadece numara var;
        /// oyuncunun neye gireceğini buradan ogrenmesi gerekiyor.
        /// </summary>
        string BuildHint(LevelData next)
        {
            if (next == null) return Loc.T("Sefer tamamlandı. Her kare üç yıldız mı?");

            string line = $"{Loc.T("SIRADAKİ")}  {next.region}-{next.indexInRegion}  {Loc.T(next.displayName)}";

            string modifiers = next.ModifierText();
            if (!string.IsNullOrEmpty(modifiers)) line += $"   •   {modifiers}";
            else if (next.boss != null) line += "   •   BOSS";

            return line;
        }

        void OnLevelChosen(LevelData level)
        {
            if (level == null) return;

            GameManager.RequestedMode = RunMode.Campaign;
            GameManager.RequestedLevel = level;

            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            meta?.Save();

            SceneManager.LoadScene(gameSceneName);
        }
    }
}
