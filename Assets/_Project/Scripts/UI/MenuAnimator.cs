using Akim.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// ANA MENÜ HAREKETİ. Eski menü duran bir logo ve beş düz butondu; ekran
    /// "ölü" duruyordu. Bu bileşen menüyü oyunun dünyasına bağlar:
    ///
    ///   - Giriş: öğeler sırayla aşağıdan kayıp yerine oturur (her açılışta).
    ///   - Kahraman: araç süzülür, motor parlaması nabız atar, etrafında
    ///     bıçaklar döner, altındaki halka yavaşça döner.
    ///   - Uzakta düşmanlar süzülür (yarı saydam) — "dışarıda bir sürü var".
    ///   - OYNA butonu nefes alır ve üstünden düzenli bir ışık geçer.
    ///
    /// Her şey unscaled zamanla: menü timeScale'den bağımsız.
    /// </summary>
    public class MenuAnimator : MonoBehaviour
    {
        [Header("Giriş (sırayla)")]
        public RectTransform[] entrance;
        public float entranceStagger = 0.06f;
        public float entranceDuration = 0.45f;
        public float entranceOffset = 90f;

        [Header("Kahraman")]
        public RectTransform logo;
        public RectTransform hero;
        public RectTransform heroRing;
        public RectTransform orbit;
        public Graphic engineGlow;
        public RectTransform[] drifters;

        [Header("Oyna butonu")]
        public RectTransform playButton;
        public Graphic playGlow;
        public RectTransform sweep;
        public float sweepPeriod = 2.8f;

        Vector2[] entranceHome;
        CanvasGroup[] entranceGroups;
        Vector2 heroHome, logoHome;
        Vector2[] drifterHome;
        float[] drifterPhase;
        float clock;
        float sinceEnable;

        void Awake()
        {
            if (entrance != null)
            {
                entranceHome = new Vector2[entrance.Length];
                entranceGroups = new CanvasGroup[entrance.Length];
                for (int i = 0; i < entrance.Length; i++)
                {
                    if (entrance[i] == null) continue;
                    entranceHome[i] = entrance[i].anchoredPosition;
                    entranceGroups[i] = entrance[i].GetComponent<CanvasGroup>()
                                        ?? entrance[i].gameObject.AddComponent<CanvasGroup>();
                }
            }

            if (hero != null) heroHome = hero.anchoredPosition;
            if (logo != null) logoHome = logo.anchoredPosition;

            if (drifters != null)
            {
                drifterHome = new Vector2[drifters.Length];
                drifterPhase = new float[drifters.Length];
                for (int i = 0; i < drifters.Length; i++)
                {
                    if (drifters[i] == null) continue;
                    drifterHome[i] = drifters[i].anchoredPosition;
                    drifterPhase[i] = i * 1.7f;
                }
            }
        }

        void OnEnable()
        {
            sinceEnable = 0f;
            Tick(0f);
        }

        void Update()
        {
            Tick(Time.unscaledDeltaTime);
        }

        void Tick(float dt)
        {
            clock += dt;
            sinceEnable += dt;

            // ---- giriş ----
            if (entrance != null && entranceHome != null)
            {
                for (int i = 0; i < entrance.Length; i++)
                {
                    var r = entrance[i];
                    if (r == null) continue;
                    float t = Mathf.Clamp01((sinceEnable - i * entranceStagger) / entranceDuration);
                    float e = Tweener.Evaluate(t, Ease.OutBack);
                    r.anchoredPosition = entranceHome[i] + new Vector2(0f, -(1f - e) * entranceOffset);
                    if (entranceGroups[i] != null) entranceGroups[i].alpha = Mathf.Clamp01(t * 1.6f);
                }
            }

            // ---- logo: hafif nefes ----
            if (logo != null)
            {
                float s = 1f + Mathf.Sin(clock * 1.6f) * 0.012f;
                logo.localScale = new Vector3(s, s, 1f);
                logo.anchoredPosition = logoHome + new Vector2(0f, Mathf.Sin(clock * 0.9f) * 4f);
            }

            // ---- kahraman ----
            if (hero != null)
            {
                hero.anchoredPosition = heroHome + new Vector2(Mathf.Sin(clock * 0.7f) * 10f, Mathf.Sin(clock * 1.3f) * 16f);
                hero.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(clock * 0.8f) * 4f);
            }
            if (heroRing != null) heroRing.localRotation = Quaternion.Euler(0f, 0f, -clock * 14f);
            if (orbit != null) orbit.localRotation = Quaternion.Euler(0f, 0f, -clock * 120f);
            if (engineGlow != null)
            {
                var c = engineGlow.color;
                c.a = 0.55f + 0.35f * Mathf.PerlinNoise(clock * 6f, 0.3f);
                engineGlow.color = c;
            }

            // ---- uzak düşmanlar: yavaş süzülme + kendi etrafında dönme ----
            if (drifters != null && drifterHome != null)
            {
                for (int i = 0; i < drifters.Length; i++)
                {
                    var d = drifters[i];
                    if (d == null) continue;
                    float p = drifterPhase[i];
                    d.anchoredPosition = drifterHome[i] + new Vector2(
                        Mathf.Sin(clock * 0.35f + p) * 26f, Mathf.Cos(clock * 0.45f + p) * 20f);
                    d.localRotation = Quaternion.Euler(0f, 0f, clock * (i % 2 == 0 ? 18f : -14f) + p * 40f);
                }
            }

            // ---- OYNA: nefes + ışık süzmesi ----
            if (playButton != null && sinceEnable > entranceDuration)
            {
                float s = 1f + Mathf.Sin(clock * 3.2f) * 0.018f;
                playButton.localScale = new Vector3(s, s, 1f);
            }
            if (playGlow != null)
            {
                var c = playGlow.color;
                c.a = 0.30f + 0.25f * (0.5f + 0.5f * Mathf.Sin(clock * 3.2f));
                playGlow.color = c;
            }
            if (sweep != null && sweep.parent is RectTransform clip)
            {
                float w = clip.rect.width;
                float phase = (clock % sweepPeriod) / sweepPeriod;          // 0..1
                float t = Mathf.Clamp01(phase / 0.35f);                       // ilk %35'te geçer
                float x = Mathf.Lerp(-w * 0.5f - 160f, w * 0.5f + 160f, Tweener.Evaluate(t, Ease.InOutQuad));
                sweep.anchoredPosition = new Vector2(x, 0f);
            }
        }
    }
}
