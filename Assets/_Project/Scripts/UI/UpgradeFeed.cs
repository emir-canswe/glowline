using Akim.Core;
using Akim.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// OTOMATİK YÜKSELTME AKIŞI — sol kenarda kayan küçük satırlar.
    ///
    /// Eskiden her seviye atlamada oyun durup kart seçtiriyordu; akış kesiliyordu.
    /// Artık yükseltme kendiliğinden uygulanıyor ve oyuncu ne aldığını buradan
    /// görüyor: ikon + ad + seviye, sola doğru kayarak girer, birkaç saniye sonra söner.
    /// Yeni silah / evrim satırı daha uzun kalır ve parlak çerçeveyle gelir.
    /// </summary>
    public class UpgradeFeed : MonoBehaviour
    {
        [System.Serializable]
        public class Row
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Image icon;
            public Image accent;
            public TextMeshProUGUI label;
            [System.NonSerialized] public float age = 99f;
            [System.NonSerialized] public float life;
        }

        public Row[] rows;
        public float rowHeight = 84f;
        public float holdTime = 2.4f;
        public float majorHoldTime = 4f;

        int next;

        void OnEnable() => GameEvents.UpgradeGained += OnGained;
        void OnDisable() => GameEvents.UpgradeGained -= OnGained;

        void Start()
        {
            if (rows == null) return;
            foreach (var r in rows) if (r?.group != null) r.group.alpha = 0f;
        }

        void OnGained(UpgradeData data, bool major)
        {
            if (data == null || rows == null || rows.Length == 0) return;

            var row = rows[next];
            next = (next + 1) % rows.Length;

            row.age = 0f;
            row.life = major ? majorHoldTime : holdTime;
            if (row.icon != null)
            {
                row.icon.sprite = data.icon;
                row.icon.enabled = data.icon != null;
            }
            if (row.accent != null) row.accent.color = data.accent;

            var pool = Services.Get<Progression.UpgradePool>();
            int level = pool != null ? pool.DisplayLevelOf(data) : 0;
            string prefix = major ? Loc.T(data.isEvolution ? "EVRİM" : "YENİ") + "  " : "+ ";
            string lv = level > 0 ? $"  <size=75%><color=#9FB3D1>{Loc.T("Sv.")}{level}</color></size>" : "";
            if (row.label != null)
            {
                row.label.text = prefix + Loc.T(data.title) + lv;
                row.label.color = major ? data.accent : Color.white;
            }

            row.rect.SetAsLastSibling();
            // yeni satir dogrudan en uste: alttan yukari kayarken digerlerinin
            // ustunden gecip yazilari ust uste bindiriyordu
            row.rect.anchoredPosition = new Vector2(row.rect.anchoredPosition.x, 0f);
        }

        void Update()
        {
            if (rows == null) return;
            float dt = Time.unscaledDeltaTime;

            // en yeni satır en üstte: yaşa göre sırala
            int slot = 0;
            for (int pass = 0; pass < rows.Length; pass++)
            {
                Row best = null;
                float bestAge = float.MaxValue;
                foreach (var r in rows)
                {
                    if (r == null || r.age >= r.life + 0.4f) continue;
                    if (r.age < bestAge)
                    {
                        bool used = false;
                        for (int k = 0; k < slot; k++) if (ordered[k] == r) used = true;
                        if (!used) { bestAge = r.age; best = r; }
                    }
                }
                if (best == null) break;
                ordered[slot++] = best;
            }

            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                r.age += dt;

                float inT = Mathf.Clamp01(r.age / 0.22f);
                float outT = Mathf.Clamp01((r.age - r.life) / 0.4f);
                float alpha = inT * (1f - outT);
                if (r.group != null) r.group.alpha = alpha;

                int index = System.Array.IndexOf(ordered, r, 0, slot);
                if (index < 0) continue;
                float targetY = -index * rowHeight;
                float x = (1f - Utils.Tweener.Evaluate(inT, Utils.Ease.OutBack)) * -260f;
                var pos = r.rect.anchoredPosition;
                pos.y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-14f * dt));
                pos.x = x;
                r.rect.anchoredPosition = pos;
            }
        }

        readonly Row[] ordered = new Row[8];
    }
}
