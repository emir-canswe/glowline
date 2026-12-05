using System;
using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Progression;
using Akim.Utils;
using TMPro;
using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// Seviye atlama paneli. timeScale = 0 iken calistigi icin butun animasyonlar
    /// unscaled zamanla surulur.
    /// </summary>
    public class LevelUpPanel : MonoBehaviour
    {
        [Header("Parcalar")]
        public CanvasGroup group;
        public RectTransform content;
        public TextMeshProUGUI headerLabel;
        public UpgradeCardView[] cards;

        [Header("Animasyon")]
        public float fadeDuration = 0.2f;

        Action<UpgradeData> onChosen;
        UpgradePool pool;
        bool visible;

        void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
        }

        void Start()
        {
            pool = Services.Get<UpgradePool>();

            // DONMA HATASI: panel sahnede kapali basliyor. Ilk seviye atlamada
            // Show() paneli acinca Unity Start'i BIR SONRAKI karede calistiriyor;
            // burada kosulsuz Hide(true) paneli hemen geri kapatiyordu. Zaman 0'da,
            // kart yok -> oyun kilitleniyordu. Gorunurse dokunma.
            if (!visible) Hide(true);
        }

        public void Show(int level, List<UpgradeData> upgrades, Action<UpgradeData> callback)
        {
            if (pool == null) pool = Services.Get<UpgradePool>();
            onChosen = callback;
            visible = true;

            gameObject.SetActive(true);
            if (group != null)
            {
                group.blocksRaycasts = true;
                group.interactable = true;
                Tweener.FadeCanvas(group, 0f, 1f, fadeDuration);
            }

            if (headerLabel != null)
            {
                headerLabel.text = Loc.F("SEVİYE {0}", level);
                Tweener.PunchScale(headerLabel.transform, 1.6f, 1f, 0.4f);
            }

            int shown = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == null) continue;

                if (i < upgrades.Count)
                {
                    var data = upgrades[i];
                    int current = pool != null ? pool.DisplayLevelOf(data) : 0;
                    int max = pool != null ? pool.DisplayMaxOf(data) : 1;
                    card.Bind(data, current, max, Choose, i);
                    card.SetInteractable(true);
                    shown++;
                }
                else
                {
                    card.gameObject.SetActive(false);
                }
            }

            if (shown == 0) Choose(null);
        }

        void Choose(UpgradeData data)
        {
            if (!visible) return;
            visible = false;

            for (int i = 0; i < cards.Length; i++)
                if (cards[i] != null) cards[i].SetInteractable(false);

            var callback = onChosen;
            onChosen = null;
            callback?.Invoke(data);
        }

        public void Hide(bool instant)
        {
            visible = false;

            if (group != null)
            {
                group.blocksRaycasts = false;
                group.interactable = false;

                if (instant)
                {
                    group.alpha = 0f;
                    gameObject.SetActive(false);
                }
                else
                {
                    Tweener.FadeCanvas(group, group.alpha, 0f, fadeDuration, 0f, () =>
                    {
                        if (!visible) gameObject.SetActive(false);
                    });
                }
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
