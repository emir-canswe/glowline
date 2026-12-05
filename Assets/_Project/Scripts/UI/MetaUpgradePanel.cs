using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Meta;
using Akim.Utils;
using TMPro;
using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// CEKIRDEK ODASI — altinin kalici guce donustugu yer.
    ///
    /// Mobil survivor'da bu ekran "kaybettim ama bos gecmedi" hissini tasir.
    /// Duvara carpan oyuncu oyunu silmez; altin toplar, biraz guclenir, tekrar dener.
    /// </summary>
    public class MetaUpgradePanel : MonoBehaviour
    {
        [Header("Veri")]
        public GameConfig config;

        [Header("Parcalar")]
        public MetaUpgradeRow rowTemplate;
        public RectTransform rowParent;
        public TextMeshProUGUI goldLabel;
        public TextMeshProUGUI hintLabel;

        readonly List<MetaUpgradeRow> rows = new List<MetaUpgradeRow>(12);

        MetaProgression meta;
        bool built;

        void Start()
        {
            meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;
            Build();
        }

        void OnEnable()
        {
            if (built) Refresh();
        }

        void Build()
        {
            if (built || config == null || rowTemplate == null || rowParent == null) return;

            var list = new List<MetaUpgradeData>(config.metaUpgrades);
            list.Sort((a, b) =>
            {
                if (a == null) return 1;
                if (b == null) return -1;
                return a.order.CompareTo(b.order);
            });

            for (int i = 0; i < list.Count; i++)
            {
                var row = i == 0 ? rowTemplate : Instantiate(rowTemplate, rowParent);
                row.transform.SetParent(rowParent, false);
                rows.Add(row);
            }

            // sablonun kendisi de kullanildi; fazlasi yoksa gizlenir
            if (rows.Count == 0) rowTemplate.gameObject.SetActive(false);

            built = true;
            Refresh();
        }

        public void Refresh()
        {
            if (meta == null) meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;
            if (config == null) return;

            var list = new List<MetaUpgradeData>(config.metaUpgrades);
            list.Sort((a, b) =>
            {
                if (a == null) return 1;
                if (b == null) return -1;
                return a.order.CompareTo(b.order);
            });

            for (int i = 0; i < rows.Count; i++)
            {
                var upgrade = i < list.Count ? list[i] : null;
                if (rows[i] == null) continue;

                int level = meta != null ? meta.LevelOf(upgrade) : 0;
                int cost = meta != null ? meta.CostOf(upgrade) : 0;
                bool canAfford = meta != null && meta.CanAfford(upgrade);

                rows[i].Bind(upgrade, level, cost, canAfford, OnPurchase);
            }

            if (goldLabel != null && meta != null)
                goldLabel.text = meta.Gold.ToString();

            if (hintLabel != null)
                hintLabel.text = Loc.T("Buradaki yükseltmeler HER koşuda geçerlidir.");
        }

        void OnPurchase(MetaUpgradeData upgrade)
        {
            if (meta == null || upgrade == null) return;

            if (!meta.Purchase(upgrade))
            {
                Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
                return;
            }

            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.CardSelect);
            if (goldLabel != null) Tweener.PunchScale(goldLabel.transform, 1.25f, 1f, 0.22f);

            Refresh();
        }
    }
}
