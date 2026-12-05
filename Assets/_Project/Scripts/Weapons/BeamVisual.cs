using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// FENER IŞINININ GÖRÜNÜMÜ.
    ///
    /// Eskisi tek bir LineRenderer'dı: düz renkli, ucu sivri bir şerit; hedef
    /// yokken bile yukarı doğru açık duruyordu. Oyuncu bunu "kötü bir el feneri"
    /// olarak gördü. Yenisi katmanlı:
    ///
    ///   Glow  — geniş, yumuşak profilli (fx_beam_soft) ışık; hafif nabız atar.
    ///   Core  — dar, neredeyse beyaz çekirdek; titrer (flicker).
    ///   Arc   — çekirdeğin üstünde dalgalanan ince enerji çizgisi (gürültüyle).
    ///   Muzzle/Tip — namluda ve ışının ucunda parlayan halkalar.
    ///
    /// "power" 0..1: hedef yokken ışın söner, hedef gelince açılır. Genişlik ve
    /// saydamlık power ile ölçeklenir, böylece açılıp kapanma yumuşak görünür.
    /// </summary>
    public class BeamVisual : MonoBehaviour
    {
        public LineRenderer glow;
        public LineRenderer core;
        public LineRenderer arc;
        public SpriteRenderer muzzle;
        public SpriteRenderer tip;

        [Header("Renk")]
        public Color glowColor = new Color(1f, 0.78f, 0.30f, 0.55f);
        public Color coreColor = new Color(1f, 0.97f, 0.85f, 1f);
        public Color arcColor = new Color(1f, 0.92f, 0.55f, 0.9f);

        const int ArcPoints = 14;
        readonly Vector3[] arcBuffer = new Vector3[ArcPoints];
        float seed;

        void Awake()
        {
            seed = Random.value * 100f;
            if (arc != null) arc.positionCount = ArcPoints;
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            if (glow != null) glow.enabled = visible;
            if (core != null) core.enabled = visible;
            if (arc != null) arc.enabled = visible;
            if (muzzle != null) muzzle.enabled = visible;
            if (tip != null) tip.enabled = visible;
        }

        public void Apply(Vector2 origin, Vector2 end, float width, float power)
        {
            bool visible = power > 0.02f;
            SetVisible(visible);
            if (!visible) return;

            float t = Time.time + seed;
            float pulse = 1f + Mathf.Sin(t * 18f) * 0.06f + (Mathf.PerlinNoise(t * 9f, 0.2f) - 0.5f) * 0.12f;

            Vector2 dir = end - origin;
            float length = dir.magnitude;
            if (length < 0.001f) return;
            dir /= length;
            Vector2 normal = new Vector2(-dir.y, dir.x);

            // namlu payi: isin aracin ortasindan degil burnundan cikar
            Vector2 start = origin + dir * 0.35f;

            if (glow != null)
            {
                glow.SetPosition(0, start);
                glow.SetPosition(1, end);
                glow.widthMultiplier = width * 3.2f * power * pulse;
                glow.startColor = Fade(glowColor, power);
                glow.endColor = Fade(glowColor, power * 0.25f);
            }

            if (core != null)
            {
                float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(t * 30f, 1.7f);
                core.SetPosition(0, start);
                core.SetPosition(1, end);
                core.widthMultiplier = width * 0.75f * power * flicker;
                core.startColor = Fade(coreColor, power);
                core.endColor = Fade(coreColor, power * 0.5f);
            }

            if (arc != null)
            {
                float amp = width * 0.55f;
                for (int i = 0; i < ArcPoints; i++)
                {
                    float k = i / (float)(ArcPoints - 1);
                    float n = Mathf.PerlinNoise(k * 4f - t * 7f, seed) - 0.5f;
                    float envelope = Mathf.Sin(k * Mathf.PI);   // uclarda sabit, ortada dalgali
                    Vector2 p = Vector2.Lerp(start, end, k) + normal * (n * 2f * amp * envelope);
                    arcBuffer[i] = new Vector3(p.x, p.y, 0f);
                }
                arc.SetPositions(arcBuffer);
                arc.widthMultiplier = Mathf.Max(0.03f, width * 0.18f) * power;
                arc.startColor = Fade(arcColor, power);
                arc.endColor = Fade(arcColor, power * 0.3f);
            }

            if (muzzle != null)
            {
                muzzle.transform.position = start;
                float s = (0.55f + width * 1.4f) * power * pulse;
                muzzle.transform.localScale = new Vector3(s, s, 1f);
                muzzle.color = Fade(glowColor, Mathf.Min(1f, power * 1.4f));
            }

            if (tip != null)
            {
                tip.transform.position = end;
                float s = (0.45f + width * 1.2f) * power * (0.8f + 0.4f * Mathf.PerlinNoise(t * 14f, 3.1f));
                tip.transform.localScale = new Vector3(s, s, 1f);
                tip.color = Fade(arcColor, power * 0.8f);
            }
        }

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
    }
}
