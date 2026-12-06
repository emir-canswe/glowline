using Akim.Core;
using Akim.InputSys;
using TMPro;
using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// İLK OYUN İPUCU. Oyunu ilk kez açan biri ne yapacağını bilmiyordu: hiçbir
    /// yerde "dokun ve sürükle" yazmıyordu. Yalnızca ilk koşularda (kayıtta 2'den
    /// az koşu) ekranın altında nabız gibi atan bir ipucu çıkar; araç hareket
    /// edince ya da 7 saniye sonra kaybolur.
    /// </summary>
    public class FirstRunHint : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform finger;
        public TextMeshProUGUI label;
        public float maxTime = 7f;

        InputReader input;
        float t;
        bool done;

        void Start()
        {
            var meta = Akim.Meta.MetaProgression.Instance;
            int runs = meta != null && meta.Data != null ? meta.Data.totalRuns : 0;
            if (runs >= 2) { gameObject.SetActive(false); return; }
            if (label != null) label.text = Loc.T("Ekrana dokun ve sürükle");
            if (group != null) group.alpha = 0f;
        }

        void Update()
        {
            if (input == null) input = Services.Get<InputReader>();
            t += Time.unscaledDeltaTime;
            if (!done && ((input != null && input.HasInput && t > 0.6f) || t > maxTime)) done = true;

            float target = done ? 0f : 1f;
            if (group != null)
            {
                group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * (done ? 2.5f : 3f));
                if (done && group.alpha <= 0f) { gameObject.SetActive(false); return; }
            }

            // parmak sola-saga suzulur: "surukle" hareketini gosterir
            if (finger != null)
                finger.anchoredPosition = new Vector2(Mathf.Sin(t * 2.4f) * 120f, 120f + Mathf.Abs(Mathf.Sin(t * 4.8f)) * 10f);
        }
    }
}
