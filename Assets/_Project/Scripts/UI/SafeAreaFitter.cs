using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// Centikli / delikli ekranlarda arayuzun guvenli alana oturmasini saglar.
    /// Ekran dondugunde veya cozunurluk degistiginde kendini gunceller.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Sadece ust kenari guvenli alana cek (alt kenar tam ekran kalsin).")]
        public bool topOnly = false;

        RectTransform rect;
        Rect lastSafeArea;
        Vector2Int lastResolution;
        ScreenOrientation lastOrientation;

        void Awake()
        {
            rect = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastResolution.x ||
                Screen.height != lastResolution.y ||
                Screen.orientation != lastOrientation)
            {
                Apply();
            }
        }

        void Apply()
        {
            if (rect == null) return;

            var safe = Screen.safeArea;
            lastSafeArea = safe;
            lastResolution = new Vector2Int(Screen.width, Screen.height);
            lastOrientation = Screen.orientation;

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;

            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            if (topOnly)
            {
                min.x = 0f;
                min.y = 0f;
                max.x = 1f;
            }

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
