using Akim.Core;
using Akim.Utils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Akim.InputSys
{
    /// <summary>
    /// Ekranin herhangi bir yerine dokununca o noktada beliren joystick.
    /// Kendisi tam ekran, seffaf bir raycast hedefidir; iki cocugu vardir: taban ve topuz.
    /// EventSystem uzerinden calisir, dolayisiyla eski veya yeni Input backend'i fark etmez.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Referanslar")]
        public RectTransform baseRing;
        public RectTransform handle;
        public CanvasGroup visual;
        [Tooltip("Tabanin kenarinda gidilen yonu gosteren ok (istege bagli).")]
        public RectTransform arrow;

        [Header("Ayar")]
        [Tooltip("Topuzun tabandan uzaklasabilecegi en fazla piksel (referans cozunurlukte).")]
        public float handleRange = 100f;
        [Tooltip("Bu esigin altindaki giris yok sayilir.")]
        public float deadZone = 0.10f;
        [Tooltip("Topuz bu orana ulasinca arac TAM hizda gider. Kalan yol sadece yon icindir.")]
        [Range(0.2f, 1f)] public float fullSpeedAt = 0.38f;
        public float fadeDuration = 0.12f;

        RectTransform rect;
        Canvas canvas;
        Camera uiCamera;
        InputReader input;
        int activePointerId = -99;
        Vector2 origin;

        void Awake()
        {
            rect = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                uiCamera = canvas.worldCamera;

            if (visual != null) visual.alpha = 0f;

            // KONUM HATASI: dokunus noktasi bu katmanin PIVOT'una gore hesaplaniyor
            // (ScreenPointToLocalPointInRectangle) ama taban/topuz sol-alt koseye
            // capali kurulmustu. Imlec parmagin altinda degil, yarim ekran sol
            // asagida -cogu zaman ekran disinda- cikiyordu. Capalari pivot'a esitle.
            Vector2 pivot = rect.pivot;
            foreach (var r in new[] { baseRing, handle, arrow })
            {
                if (r == null) continue;
                r.anchorMin = pivot;
                r.anchorMax = pivot;
            }
            if (arrow != null) arrow.gameObject.SetActive(false);
        }

        void Start()
        {
            input = Services.Get<InputReader>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId != -99) return;
            activePointerId = eventData.pointerId;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rect, eventData.position, uiCamera, out origin))
                return;

            if (baseRing != null) baseRing.anchoredPosition = origin;
            if (handle != null) handle.anchoredPosition = origin;

            if (visual != null)
            {
                Tweener.FadeCanvas(visual, visual.alpha, 1f, fadeDuration);
                Tweener.PunchScale(baseRing, 0.75f, 1f, 0.18f);
            }

            Report(Vector2.zero);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rect, eventData.position, uiCamera, out var local))
                return;

            Vector2 delta = local - origin;
            float magnitude = delta.magnitude;

            // TABAN PARMAGI IZLER: parmak menzilin disina tasinca taban da
            // arkasindan surukleniyor. Boylece yon degistirmek icin parmagi
            // geri getirmek gerekmiyor — kucuk bir bilek hareketi yetiyor.
            if (magnitude > handleRange)
            {
                origin += delta.normalized * (magnitude - handleRange);
                if (baseRing != null) baseRing.anchoredPosition = origin;
                delta = local - origin;
                magnitude = handleRange;
            }

            if (handle != null) handle.anchoredPosition = origin + delta;

            if (arrow != null)
            {
                bool show = magnitude > handleRange * deadZone;
                if (arrow.gameObject.activeSelf != show) arrow.gameObject.SetActive(show);
                if (show)
                {
                    Vector2 dirN = delta / magnitude;
                    arrow.anchoredPosition = origin + dirN * (handleRange * 1.55f);
                    arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dirN.y, dirN.x) * Mathf.Rad2Deg - 90f);
                }
            }

            // Hiz ANALOG DEGIL: kucuk bir esikten sonra arac tam hizda gider.
            // Survivor turunde yarim hiz hicbir ise yaramaz; analog cubuk
            // sadece "arac yavas" hissi uretiyordu.
            float amount = magnitude / handleRange;
            Vector2 value = Vector2.zero;
            if (amount >= deadZone && magnitude > 0.001f)
            {
                float speed = Mathf.Clamp01((amount - deadZone) / Mathf.Max(0.01f, fullSpeedAt - deadZone));
                value = delta / magnitude * speed;
            }

            Report(value);
        }

        // KILITLENME KORUMASI: parmak basiliyken uygulama arka plana gider ya da
        // ustune panel acilirsa OnPointerUp HIC gelmeyebilir; joystick parmagi
        // basili sanip kilitlenir, donuste arac kipirdamaz. Ekranda gercekten
        // basili parmak yoksa birak.
        void Update()
        {
            if (activePointerId == -99) return;
#if ENABLE_INPUT_SYSTEM
            bool anyPressed = false;
            var touch = UnityEngine.InputSystem.Touchscreen.current;
            if (touch != null)
            {
                foreach (var t in touch.touches)
                    if (t.press.isPressed) { anyPressed = true; break; }
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed) anyPressed = true;
            if (!anyPressed) Release();
#endif
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && activePointerId != -99) Release();
        }

        void Release()
        {
            activePointerId = -99;
            Report(Vector2.zero);
            if (arrow != null) arrow.gameObject.SetActive(false);
            if (visual != null) Tweener.FadeCanvas(visual, visual.alpha, 0f, fadeDuration);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            activePointerId = -99;

            Report(Vector2.zero);
            if (arrow != null) arrow.gameObject.SetActive(false);
            if (visual != null) Tweener.FadeCanvas(visual, visual.alpha, 0f, fadeDuration);
        }

        void Report(Vector2 value)
        {
            if (input == null) input = Services.Get<InputReader>();
            input?.SetJoystick(value);
        }

        void OnDisable()
        {
            activePointerId = -99;
            Report(Vector2.zero);
            if (visual != null) visual.alpha = 0f;
        }
    }
}
