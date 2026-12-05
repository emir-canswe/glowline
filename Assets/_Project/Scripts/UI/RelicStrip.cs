using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// HUD'un kosesindeki kucuk kalinti seridi.
    ///
    /// Neden var: kalintinin bedeli KALICI. Oyuncu 8. dakikada "neden bu kadar
    /// cabuk oluyorum" diye sordugunda cevabi ekranda gorebilmeli. Gizli ceza,
    /// haksiz ceza gibi hissettirir.
    /// </summary>
    public class RelicStrip : MonoBehaviour
    {
        [Tooltip("Ilk ikon; digerleri bundan cogaltilir.")]
        public Image slotTemplate;
        public RectTransform slotParent;
        [Tooltip("Ikonlar arasi yatay mesafe (piksel).")]
        public float spacing = 62f;

        readonly List<Image> slots = new List<Image>(8);

        void Awake()
        {
            if (slotTemplate != null) slotTemplate.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            GameEvents.RelicTaken += OnRelicTaken;
        }

        void OnDisable()
        {
            GameEvents.RelicTaken -= OnRelicTaken;
        }

        void OnRelicTaken(RelicData relic)
        {
            if (relic == null || slotTemplate == null) return;

            var slot = slots.Count == 0
                ? slotTemplate
                : Instantiate(slotTemplate, slotParent != null ? slotParent : slotTemplate.transform.parent);

            slot.gameObject.SetActive(true);
            slot.sprite = relic.icon;
            slot.color = Color.white;
            slot.preserveAspect = true;
            slot.raycastTarget = false;

            var rect = slot.rectTransform;
            rect.anchoredPosition = new Vector2(slots.Count * spacing, 0f);

            slots.Add(slot);

            // yeni kalinti goze carpsin: bir kere buyuyup yerine oturur
            Tweener.PunchScale(rect, 1.9f, 1f, 0.45f);
        }
    }
}
