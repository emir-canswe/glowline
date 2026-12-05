using UnityEngine;

namespace Akim.Feel
{
    /// <summary>
    /// Sonsuz kayan izgara zemin. Kameranin altinda duran tek bir quad'dir;
    /// doku ofseti kamera konumuna gore kaydirilir, boylece arena sinirsiz gorunur.
    /// Doku kodla uretilir — disaridan asset gerekmez.
    /// </summary>
    [ExecuteAlways]
    public class GridBackground : MonoBehaviour
    {
        [Header("Gorunum")]
        public Color backgroundColor = new Color(0.024f, 0.039f, 0.078f, 1f);
        public Color lineColor = new Color(0.071f, 0.102f, 0.180f, 1f);
        public Color majorLineColor = new Color(0.110f, 0.160f, 0.280f, 1f);

        [Tooltip("Bir izgara karesinin dunya birimi cinsinden boyutu.")]
        public float cellWorldSize = 1.5f;
        [Tooltip("Kac karede bir kalin cizgi.")]
        public int majorEvery = 4;
        [Tooltip("Doku cozunurlugu (bir hucre icin piksel).")]
        public int cellPixels = 32;
        [Tooltip("Kamera hareketine gore kayma orani. 1 = birebir, <1 = paralaks.")]
        public float parallax = 1f;

        [Header("Doku (uzay zemini)")]
        [Tooltip("Verilirse izgara yerine bu dosesel doku kullanilir.")]
        public Texture2D tileTexture;
        [Tooltip("Dokunun bir karesinin dunya birimi. 0 = izgara ayarlarindan hesapla.")]
        public float tileWorldSize = 0f;
        [Tooltip("Saydam katman (uzak yildizlar). Opak zeminin ustune cizilir.")]
        public bool transparent;
        [Tooltip("Zamanla kendiliginden kayma (menude yasayan arka plan).")]
        public Vector2 drift = Vector2.zero;
        [Tooltip("Kameradan uzaklik (z). Ustteki katman biraz daha yakin olmali.")]
        public float depth = 10f;

        Vector2 driftOffset;
        bool ownsTexture;

        Camera cam;
        MeshRenderer meshRenderer;
        Material material;
        Texture2D texture;

        /// <summary>
        /// Zemin unlit cizilir (ucuz ve her zaman okunur), bu yuzden 2D isiklardan
        /// etkilenmez. "Karanlik isigi yer" mekaniginin zemine de islemesi icin
        /// LightDirector buradan parlakligi dogrudan surer.
        /// </summary>
        float brightness = 1f;

        public void SetBrightness(float value)
        {
            brightness = Mathf.Clamp(value, 0.15f, 2f);
            if (material != null) material.color = new Color(brightness, brightness, brightness, 1f);
        }
        static readonly int MainTex = Shader.PropertyToID("_BaseMap");
        static readonly int MainTexLegacy = Shader.PropertyToID("_MainTex");

        void OnEnable()
        {
            cam = Camera.main;
            Build();
        }

        void OnDisable()
        {
            if (Application.isPlaying)
            {
                if (material != null) Destroy(material);
                if (texture != null && ownsTexture) Destroy(texture);
            }
        }

        void Build()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer == null) return;

            if (texture == null)
            {
                if (tileTexture != null) { texture = tileTexture; ownsTexture = false; }
                else { texture = GenerateTexture(); ownsTexture = true; }
            }

            var shader = transparent ? Shader.Find("Sprites/Default") : Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return;

            if (material == null)
            {
                material = new Material(shader) { name = "GridBackground (runtime)" };
                material.hideFlags = HideFlags.DontSave;
            }

            if (material.HasProperty(MainTex)) material.SetTexture(MainTex, texture);
            if (material.HasProperty(MainTexLegacy)) material.SetTexture(MainTexLegacy, texture);
            material.mainTexture = texture;

            meshRenderer.sharedMaterial = material;
            SetBrightness(brightness);   // materyal yeniden kurulunca parlakligi geri uygula
        }

        Texture2D GenerateTexture()
        {
            int size = Mathf.Max(8, cellPixels) * Mathf.Max(1, majorEvery);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GridTexture (runtime)",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[size * size];
            Color32 bg = backgroundColor;
            Color32 minor = lineColor;
            Color32 major = majorLineColor;

            int cell = Mathf.Max(8, cellPixels);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color32 c = bg;

                    bool onMinor = (x % cell == 0) || (y % cell == 0);
                    bool onMajor = (x == 0) || (y == 0);

                    if (onMajor) c = major;
                    else if (onMinor) c = minor;

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || material == null) return;

            // quad'i kameranin onune koy ve gorus alanini kaplayacak kadar buyut
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            float width = halfWidth * 2.4f;
            float height = halfHeight * 2.4f;

            var camPos = cam.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, depth);
            transform.localScale = new Vector3(width, height, 1f);

            float tile = Mathf.Max(0.01f, tileWorldSize > 0f ? tileWorldSize : cellWorldSize * majorEvery);
            if (Application.isPlaying) driftOffset += drift * (Time.unscaledDeltaTime / tile);

            Vector2 tiling = new Vector2(width / tile, height / tile);
            Vector2 offset = new Vector2(camPos.x * parallax / tile, camPos.y * parallax / tile) + driftOffset;

            material.mainTextureScale = tiling;
            material.mainTextureOffset = offset;
        }
    }
}
