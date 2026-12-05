using System.Collections.Generic;
using Akim.Core;
using Akim.Pooling;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Zincir yildirimin gorseli. Verilen noktalari tirtikli bir polyline ile birlestirir
    /// ve hizla soner. Havuzludur; her ateste yeni LineRenderer yaratilmaz.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class ChainArcEffect : MonoBehaviour, IPoolable
    {
        [Tooltip("Iki dugum arasina eklenen kirik sayisi. Yuksek = daha tirtikli.")]
        public int segmentsPerJump = 4;
        [Tooltip("Kiriklarin dogrudan sapma miktari.")]
        public float jitter = 0.28f;
        public float duration = 0.16f;
        public Color startColor = new Color(0.82f, 0.95f, 1f, 1f);
        public Color endColor = new Color(0.18f, 0.90f, 1f, 0f);

        LineRenderer line;
        readonly List<Vector3> path = new List<Vector3>(48);
        float timer;
        bool running;
        float baseWidth;
        PoolRegistry pools;

        void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            baseWidth = line.widthMultiplier;
        }

        public void Play(List<Vector3> nodes)
        {
            if (line == null || nodes == null || nodes.Count < 2) return;

            path.Clear();
            for (int i = 0; i < nodes.Count - 1; i++)
            {
                Vector3 a = nodes[i];
                Vector3 b = nodes[i + 1];
                path.Add(a);

                for (int s = 1; s < segmentsPerJump; s++)
                {
                    float t = s / (float)segmentsPerJump;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    Vector3 normal = Vector3.Cross((b - a).normalized, Vector3.forward);
                    p += normal * Random.Range(-jitter, jitter);
                    path.Add(p);
                }
            }
            path.Add(nodes[nodes.Count - 1]);

            line.positionCount = path.Count;
            for (int i = 0; i < path.Count; i++) line.SetPosition(i, path[i]);

            line.startColor = startColor;
            line.endColor = startColor;
            line.widthMultiplier = baseWidth;

            timer = 0f;
            running = true;
        }

        void Update()
        {
            if (!running) return;

            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);

            var color = Color.Lerp(startColor, endColor, t);
            line.startColor = color;
            line.endColor = color;
            line.widthMultiplier = Mathf.Lerp(baseWidth, baseWidth * 0.3f, t);

            if (t >= 1f)
            {
                running = false;
                if (pools == null) pools = Services.Get<PoolRegistry>();
                if (pools != null) pools.Despawn(gameObject);
                else gameObject.SetActive(false);
            }
        }

        public void OnSpawned() { running = true; }

        public void OnDespawned()
        {
            running = false;
            if (line != null) line.positionCount = 0;
        }
    }
}
