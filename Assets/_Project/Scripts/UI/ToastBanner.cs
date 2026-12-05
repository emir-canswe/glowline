using System.Collections.Generic;
using Akim.Core;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Kisa bildirim seridi: rezonans acildi, evrim kazanildi.
    ///
    /// Neden gerekli: rezonans bonusu oyuncuya SOYLENMEDEN uygulaniyor.
    /// Hicbir geri bildirim olmazsa oyuncu kazandigi seyi fark etmez ve
    /// "gizli sinerji" fikri tamamen kaybolur. Burada amac spoiler vermek degil,
    /// "bir sey oldu, bak" demek.
    ///
    /// Bildirimler kuyruga girer, teker teker gosterilir — ust uste binmez.
    /// </summary>
    public class ToastBanner : MonoBehaviour
    {
        struct Notice
        {
            public string Title;
            public string Body;
            public Color Accent;
        }

        [Header("Parcalar")]
        public CanvasGroup group;
        public RectTransform panel;
        public Image accentBar;
        public TextMeshProUGUI titleLabel;
        public TextMeshProUGUI bodyLabel;

        [Header("Zamanlama")]
        public float slideIn = 0.28f;
        public float hold = 2.2f;
        public float fadeOut = 0.4f;
        [Tooltip("Panelin girise basladigi yatay kayma (piksel).")]
        public float slideOffset = 420f;

        readonly Queue<Notice> queue = new Queue<Notice>(8);

        bool showing;
        float timer;
        Vector2 restPosition;

        void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (panel != null) restPosition = panel.anchoredPosition;
        }

        void OnEnable()
        {
            GameEvents.Notice += OnNotice;
        }

        void OnDisable()
        {
            GameEvents.Notice -= OnNotice;
        }

        void Start()
        {
            Hide();
        }

        void Hide()
        {
            showing = false;
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = false;
                group.interactable = false;
            }
            if (panel != null) panel.anchoredPosition = restPosition;
        }

        void OnNotice(string title, string body, Color accent)
        {
            queue.Enqueue(new Notice { Title = title, Body = body, Accent = accent });
        }

        void Update()
        {
            if (showing)
            {
                timer -= Time.unscaledDeltaTime;
                if (timer <= 0f) BeginFadeOut();
                return;
            }

            if (queue.Count > 0) Show(queue.Dequeue());
        }

        void Show(Notice notice)
        {
            showing = true;
            timer = hold;

            if (titleLabel != null)
            {
                titleLabel.text = Loc.T(notice.Title);
                titleLabel.color = notice.Accent;
            }
            if (bodyLabel != null) bodyLabel.text = Loc.T(notice.Body);
            if (accentBar != null) accentBar.color = notice.Accent;

            if (group != null)
            {
                group.gameObject.SetActive(true);
                Tweener.FadeCanvas(group, 0f, 1f, slideIn);
            }

            // yandan kayarak girer
            if (panel != null)
            {
                Vector2 from = restPosition + new Vector2(slideOffset, 0f);
                Tweener.Play(slideIn, t =>
                {
                    if (panel == null) return;
                    panel.anchoredPosition = Vector2.LerpUnclamped(from, restPosition, t);
                }, Ease.OutBack);
            }
        }

        void BeginFadeOut()
        {
            showing = false;

            if (group == null) return;

            Vector2 to = restPosition + new Vector2(slideOffset * 0.5f, 0f);
            Tweener.Play(fadeOut, t =>
            {
                if (panel == null) return;
                panel.anchoredPosition = Vector2.LerpUnclamped(restPosition, to, t);
            }, Ease.InQuad);

            Tweener.FadeCanvas(group, group.alpha, 0f, fadeOut, 0f, () =>
            {
                if (panel != null) panel.anchoredPosition = restPosition;
            });
        }
    }
}
