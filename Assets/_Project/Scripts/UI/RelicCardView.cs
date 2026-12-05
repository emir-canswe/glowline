using Akim.Core;
using System;
using Akim.Data;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Tek bir kalinti karti.
    ///
    /// Kartin govdesi ikiye bolunmustur: UST yarisi yesil (armagan), ALT yarisi
    /// kirmizi (bedel). Oyuncu karti okumadan once bile iki parcali oldugunu
    /// gorur — "bunun bir bedeli var" mesaji renkten gelir.
    /// </summary>
    public class RelicCardView : MonoBehaviour
    {
        [Header("Parcalar")]
        public Button button;
        public Image background;
        public Image border;
        public Image iconImage;
        public Image boonStripe;
        public Image costStripe;
        public TextMeshProUGUI nameLabel;
        public TextMeshProUGUI boonLabel;
        public TextMeshProUGUI costLabel;

        [Header("Renkler")]
        [Tooltip("Serit ZEMINI: yaziyi bastirmamasi icin kasitli olarak cok soluk.")]
        public Color boonColor = new Color(0.49f, 1f, 0.70f, 0.13f);
        public Color costColor = new Color(1f, 0.23f, 0.42f, 0.13f);

        RelicData data;
        Action<RelicData> onChosen;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        public void Bind(RelicData relic, Action<RelicData> callback, int index)
        {
            data = relic;
            onChosen = callback;

            if (relic == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (nameLabel != null)
            {
                nameLabel.text = Loc.T(relic.displayName);
                nameLabel.color = relic.tint;
            }

            if (boonLabel != null) boonLabel.text = Loc.T(relic.boonText);
            if (costLabel != null) costLabel.text = Loc.T(relic.costText);

            if (boonStripe != null) boonStripe.color = boonColor;
            if (costStripe != null) costStripe.color = costColor;

            if (iconImage != null)
            {
                iconImage.sprite = relic.icon;
                iconImage.enabled = relic.icon != null;
                iconImage.color = Color.white;
            }

            if (border != null) border.color = relic.tint;

            // kartlar sirayla girer: goz her birini ayri ayri yakalayabilsin
            transform.localScale = Vector3.one * 0.9f;
            Tweener.PunchScale(transform, 0.9f, 1f, 0.3f, 0.06f + index * 0.08f);
        }

        public void SetInteractable(bool value)
        {
            if (button != null) button.interactable = value;
        }

        void HandleClick()
        {
            if (data == null) return;
            Tweener.PunchScale(transform, 1.06f, 1f, 0.18f);
            onChosen?.Invoke(data);
        }
    }
}
