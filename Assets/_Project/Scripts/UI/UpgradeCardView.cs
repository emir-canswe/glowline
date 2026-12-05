using Akim.Core;
using Akim.Audio;
using System;
using Akim.Data;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>Tek bir yukseltme karti. Ikon, baslik, aciklama ve seviye noktalari.</summary>
    public class UpgradeCardView : MonoBehaviour
    {
        [Header("Parcalar")]
        public Button button;
        public Image background;
        public Image accentBar;
        public Image iconImage;
        public TextMeshProUGUI titleLabel;
        public TextMeshProUGUI descriptionLabel;
        public RectTransform pipRoot;
        public Image[] pips;

        [Header("Renk")]
        public Color pipFilled = Color.white;
        public Color pipEmpty = new Color(1f, 1f, 1f, 0.18f);

        Action<UpgradeData> onClick;
        UpgradeData data;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        public void Bind(UpgradeData upgrade, int currentLevel, int maxLevel, Action<UpgradeData> callback, int index)
        {
            data = upgrade;
            onClick = callback;

            if (titleLabel != null) titleLabel.text = Loc.T(upgrade.title);
            if (descriptionLabel != null) descriptionLabel.text = Loc.T(upgrade.DescriptionFor(currentLevel));

            if (iconImage != null)
            {
                iconImage.sprite = upgrade.icon;
                iconImage.enabled = upgrade.icon != null;
                iconImage.color = Color.white;
            }

            if (accentBar != null) accentBar.color = upgrade.accent;

            UpdatePips(currentLevel, maxLevel);

            // kartlar sirayla ucarak gelsin
            gameObject.SetActive(true);
            var rt = transform as RectTransform;
            if (rt != null)
            {
                Tweener.PunchScale(rt, 0.7f, 1f, 0.32f, index * 0.07f);
                var group = GetComponent<CanvasGroup>();
                if (group != null) Tweener.FadeCanvas(group, 0f, 1f, 0.22f, index * 0.07f);
            }
        }

        void UpdatePips(int currentLevel, int maxLevel)
        {
            if (pips == null) return;

            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                bool visible = i < maxLevel;
                pips[i].gameObject.SetActive(visible);
                if (!visible) continue;
                // mevcut seviye + bu kartla kazanilacak olan
                pips[i].color = i < currentLevel + 1 ? pipFilled : pipEmpty;
            }
        }

        void HandleClick()
        {
            var callback = onClick;
            onClick = null;           // cift tiklamayi engelle
            AudioManager.Trigger(SfxId.CardSelect);
            callback?.Invoke(data);
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
        }
    }
}
