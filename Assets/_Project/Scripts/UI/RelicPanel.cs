using Akim.Core;
using System;
using System.Collections.Generic;
using Akim.Data;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Kalinti secim paneli. timeScale = 0 iken calisir, bu yuzden butun
    /// animasyonlar olceksiz zamanla surulur.
    ///
    /// Ucuncu secenek DOKUNMA kasitli olarak diger ikisi kadar belirgin:
    /// "hicbirini alma" bir kacis degil, gecerli bir strateji.
    /// </summary>
    public class RelicPanel : MonoBehaviour
    {
        [Header("Parcalar")]
        public CanvasGroup group;
        public TextMeshProUGUI headerLabel;
        public TextMeshProUGUI subLabel;
        public RelicCardView[] cards;
        public Button skipButton;

        [Header("Animasyon")]
        public float fadeDuration = 0.22f;

        Action<RelicData> onChosen;

        void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (skipButton != null) skipButton.onClick.AddListener(Skip);
        }

        public void Show(List<RelicData> relics, Action<RelicData> callback)
        {
            onChosen = callback;

            gameObject.SetActive(true);

            if (group != null)
            {
                group.blocksRaycasts = true;
                group.interactable = true;
                Tweener.FadeCanvas(group, 0f, 1f, fadeDuration);
            }

            if (headerLabel != null)
            {
                headerLabel.text = Loc.T("KALINTI");
                Tweener.PunchScale(headerLabel.transform, 1.5f, 1f, 0.42f);
            }

            if (subLabel != null)
                subLabel.text = Loc.T("Her gücün bir bedeli var. İstersen dokunma.");

            if (cards != null)
            {
                for (int i = 0; i < cards.Length; i++)
                {
                    var card = cards[i];
                    if (card == null) continue;

                    if (relics != null && i < relics.Count)
                    {
                        card.Bind(relics[i], Choose, i);
                        card.SetInteractable(true);
                    }
                    else
                    {
                        card.gameObject.SetActive(false);
                    }
                }
            }

            if (skipButton != null) skipButton.interactable = true;
        }

        void Choose(RelicData relic)
        {
            LockCards();
            onChosen?.Invoke(relic);
        }

        void Skip()
        {
            LockCards();
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
            onChosen?.Invoke(null);
        }

        void LockCards()
        {
            if (cards != null)
                for (int i = 0; i < cards.Length; i++)
                    cards[i]?.SetInteractable(false);

            if (skipButton != null) skipButton.interactable = false;
        }

        public void Hide(bool instant)
        {
            if (group != null)
            {
                group.blocksRaycasts = false;
                group.interactable = false;

                if (instant) group.alpha = 0f;
                else Tweener.FadeCanvas(group, group.alpha, 0f, fadeDuration * 0.8f);
            }

            if (instant) gameObject.SetActive(false);
        }
    }
}
