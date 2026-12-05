using Akim.Core;
using TMPro;
using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// Sahnede SABİT duran yazıyı seçili dile çevirir (sahne kurucu her yazıya ekler).
    ///
    /// Kod tarafından değiştirilen yazıları (sayaçlar, seviye, isimler) EZMEZ:
    /// yalnızca yazı hâlâ kaynak metnin Türkçesi ya da İngilizcesi ise dokunur.
    /// Dil ayarlardan değişince kendini yeniler.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [Tooltip("Türkçe kaynak metin (anahtar).")]
        public string source;

        TMP_Text text;

        void Awake()
        {
            text = GetComponent<TMP_Text>();
            if (string.IsNullOrEmpty(source) && text != null) source = text.text;
        }

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() => Loc.Changed -= Apply;

        void Apply()
        {
            if (text == null || string.IsNullOrEmpty(source)) return;
            string current = text.text;
            if (current != source && current != Loc.English(source)) return;   // kod yazmis
            text.text = Loc.T(source);
        }
    }
}
