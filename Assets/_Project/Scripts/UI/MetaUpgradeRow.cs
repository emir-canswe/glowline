using Akim.Core;
using System;
using Akim.Data;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>Cekirdek Odasi'ndaki tek bir yukseltme satiri.</summary>
    public class MetaUpgradeRow : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image iconImage;
        public Image accentBar;
        public TextMeshProUGUI titleLabel;
        public TextMeshProUGUI effectLabel;
        public TextMeshProUGUI costLabel;
        public Image[] pips;

        [Header("Renkler")]
        public Color pipFilled = Color.white;
        public Color pipEmpty = new Color(1f, 1f, 1f, 0.16f);
        public Color affordable = new Color(1f, 0.77f, 0.28f);
        public Color tooExpensive = new Color(1f, 0.35f, 0.45f);
        public Color maxed = new Color(0.49f, 1f, 0.70f);

        MetaUpgradeData data;
        Action<MetaUpgradeData> onClick;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        public void Bind(MetaUpgradeData upgrade, int level, int cost, bool canAfford, Action<MetaUpgradeData> callback)
        {
            data = upgrade;
            onClick = callback;

            if (upgrade == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (titleLabel != null) titleLabel.text = Loc.T(upgrade.title);
            if (iconImage != null)
            {
                iconImage.sprite = upgrade.icon;
                iconImage.enabled = upgrade.icon != null;
                iconImage.preserveAspect = true;
            }
            if (accentBar != null) accentBar.color = upgrade.accent;

            bool isMax = upgrade.IsMaxed(level);

            if (effectLabel != null)
                effectLabel.text = level > 0 ? $"{Loc.T(upgrade.description)}   ({upgrade.EffectText(level)})"
                                             : Loc.T(upgrade.description);

            if (costLabel != null)
            {
                if (isMax)
                {
                    costLabel.text = Loc.T("MAKS");
                    costLabel.color = maxed;
                }
                else
                {
                    costLabel.text = cost.ToString();
                    costLabel.color = canAfford ? affordable : tooExpensive;
                }
            }

            if (button != null) button.interactable = !isMax && canAfford;

            if (pips != null)
            {
                for (int i = 0; i < pips.Length; i++)
                {
                    if (pips[i] == null) continue;
                    bool visible = i < upgrade.maxLevel;
                    pips[i].gameObject.SetActive(visible);
                    if (visible) pips[i].color = i < level ? pipFilled : pipEmpty;
                }
            }
        }

        void HandleClick()
        {
            if (data == null) return;
            onClick?.Invoke(data);
            Tweener.PunchScale(transform, 1.04f, 1f, 0.18f);
        }
    }
}
