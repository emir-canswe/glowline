using UnityEngine;
using UnityEngine.UI;

namespace Akim.Utils
{
    /// <summary>
    /// Bar doluluğunu ayarlar.
    ///
    /// Image.fillAmount sadece "Filled" tipinde çalışır ve o tip 9-dilimi YOK
    /// SAYAR: köşeli/eğik uçlu bar sprite'ı boydan boya gerilip mercek gibi
    /// görünüyordu. Dilimli (Sliced) barlarda doluluk, sağ çapayı kaydırarak
    /// verilir; böylece uçlar her dolulukta biçimini korur.
    /// </summary>
    public static class UiFill
    {
        public static void Set(Image image, float value)
        {
            if (image == null) return;

            value = Mathf.Clamp01(value);

            if (image.type == Image.Type.Filled)
            {
                image.fillAmount = value;
                return;
            }

            var rect = image.rectTransform;
            var max = rect.anchorMax;
            if (Mathf.Approximately(max.x, value)) return;

            max.x = value;
            rect.anchorMax = max;

            // Tamamen boşken eğik uçlar ters dönüp artık çizmesin.
            image.enabled = value > 0.004f;
        }
    }
}
