using UnityEngine;

namespace Akim.Feel
{
    /// <summary>
    /// Kamerayı ekranın GENİŞLİĞİNE göre ayarlar.
    ///
    /// Eskiden ortografik boyut sabitti (yarı yükseklik = 6). Dikey bir telefonda
    /// bu, yatayda sadece ~5.5 birim görmek demekti: silah menzili 7.5 birimken
    /// vuruşların çoğu EKRANIN DIŞINDA oluyor, sürü de yandan gelirken ancak
    /// burnunun dibinde görünüyordu. "Vuruş hissi yok" şikâyetinin yarısı buydu.
    ///
    /// Şimdi her cihaz yatayda aynı dünyayı görür; uzun ekranlı telefon sadece
    /// yukarı-aşağı daha fazlasını görür. Oynanış cihazdan cihaza değişmez.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        [Tooltip("Ekrana sığması gereken dünya genişliği (birim).")]
        public float targetWidth = 10f;

        [Tooltip("Tablet gibi geniş ekranlarda görüşün fazla daralmaması için alt sınır.")]
        public float minHalfHeight = 7f;

        Camera cam;
        float lastAspect = -1f;

        void Awake()
        {
            cam = GetComponent<Camera>();
            Apply();
        }

        void Update()
        {
            // Katlanır telefon / çoklu pencere: oran koşu sırasında değişebilir.
            if (!Mathf.Approximately(cam.aspect, lastAspect)) Apply();
        }

        void Apply()
        {
            if (cam == null) return;
            lastAspect = cam.aspect;

            float halfHeight = targetWidth / (2f * Mathf.Max(0.1f, cam.aspect));
            cam.orthographicSize = Mathf.Max(minHalfHeight, halfHeight);
        }
    }
}
