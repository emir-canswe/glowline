using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Akim.Feel
{
    /// <summary>
    /// PERFORMANS YÖNETİCİSİ (yalnızca telefonda).
    ///
    /// Telefonda asıl yük işlemcide değil ekran kartında: oyun dünyası tam
    /// çözünürlükte (1080x2340) HDR + bloom ile çiziliyordu. Bu bileşen dünyanın
    /// çizim çözünürlüğünü (URP render scale) kare hızına göre ayarlar:
    ///   - 0.85 ile başlar,
    ///   - ortalama 52 FPS'in altına düşerse adım adım 0.65'e kadar iner,
    ///   - uzun süre rahat 60 FPS'te kalırsa 0.9'a kadar çıkar.
    /// Arayüz (Screen Space Overlay) bundan ETKİLENMEZ: yazılar hep keskin kalır.
    /// Seçilen değer sahne değişse de korunur.
    /// </summary>
    public class PerformanceGovernor : MonoBehaviour
    {
        public float startScale = 0.85f;
        public float minScale = 0.65f;
        public float maxScale = 0.9f;
        public float step = 0.05f;
        public float window = 2f;
        public float lowFps = 52f;
        public float highFps = 58.5f;

        static float current = -1f;
        public static float CurrentScale => current;

        UniversalRenderPipelineAsset urp;
        float timer, sum, warmup = 3f;
        int frames, goodWindows;

        // telefonda gercek olcum: logcat'te "[AKIM PERF]" satirlari
        ProfilerRecorder allocRec;
        float logTimer, logSum;
        int logFrames;
        long allocSum;

        void Awake()
        {
            if (!Application.isMobilePlatform || Application.isEditor) { enabled = false; return; }

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) { enabled = false; return; }

            if (current < 0f) current = startScale;
            Apply();
            allocRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        void OnDestroy()
        {
            if (allocRec.Valid) allocRec.Dispose();
        }

        void LogStats(float dt)
        {
            logTimer += dt; logSum += dt; logFrames++;
            if (allocRec.Valid) allocSum += allocRec.LastValue;
            if (logTimer < 10f) return;
            float fps = logFrames / Mathf.Max(0.0001f, logSum);
            Debug.Log($"[AKIM PERF] fps={fps:0.0} cizimOlcegi={current:0.00} gcKB/kare={allocSum / 1024f / Mathf.Max(1, logFrames):0.0}");
            logTimer = 0f; logSum = 0f; logFrames = 0; allocSum = 0;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (warmup > 0f) { warmup -= dt; return; }     // sahne yukleme takilmasini sayma
            if (dt > 0.25f) return;                         // arka plandan donus vb.
            LogStats(dt);

            sum += dt; frames++; timer += dt;
            if (timer < window) return;

            float fps = frames / Mathf.Max(0.0001f, sum);
            timer = 0f; sum = 0f; frames = 0;

            if (fps < lowFps && current > minScale + 0.001f)
            {
                current = Mathf.Max(minScale, current - step);
                goodWindows = 0;
                Apply();
            }
            else if (fps > highFps)
            {
                // yukari cikmakta temkinli: 3 rahat pencere (6 sn) bekle
                if (++goodWindows >= 3 && current < maxScale - 0.001f)
                {
                    current = Mathf.Min(maxScale, current + step);
                    goodWindows = 0;
                    Apply();
                }
            }
            else goodWindows = 0;
        }

        void Apply()
        {
            if (urp != null) urp.renderScale = current;
        }
    }
}
