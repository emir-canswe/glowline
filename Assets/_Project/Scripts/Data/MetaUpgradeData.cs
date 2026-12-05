using Akim.Combat;
using UnityEngine;

namespace Akim.Data
{
    /// <summary>
    /// Kalici yukseltme (Cekirdek Odasi). Altinla satin alinir, HER kosuda gecerlidir.
    ///
    /// Mobil icin kritik: duvara carpan oyuncu oyunu silmemeli. Burada harcadigi
    /// altin, "bu sefer biraz daha ileri gidebilirim" hissi verir.
    /// </summary>
    [CreateAssetMenu(fileName = "MetaUpgradeData_", menuName = "AKIM/Meta Yukseltme", order = 50)]
    public class MetaUpgradeData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "can";
        public string title = "Govde";
        [TextArea(2, 3)] public string description = "Her seviyede +10 maksimum can.";
        public Sprite icon;
        public Color accent = new Color(0.49f, 1f, 0.70f);

        [Header("Etki")]
        public Stat stat = Stat.MaxHealth;
        [Tooltip("Her seviyede eklenen duz miktar.")]
        public float flatPerLevel = 10f;
        [Tooltip("Her seviyede eklenen carpan. 0.04 = seviye basina +%4")]
        public float multPerLevel = 0f;

        [Header("Seviye ve fiyat")]
        public int maxLevel = 5;
        [Tooltip("Ilk seviyenin fiyati.")]
        public int baseCost = 100;
        [Tooltip("Her seviyede fiyata eklenen miktar.")]
        public int costPerLevel = 80;

        [Tooltip("Siralamada once gelen daha ucuzdur; menu bu siraya gore dizilir.")]
        public int order;

        public int CostFor(int currentLevel)
        {
            return baseCost + costPerLevel * currentLevel;
        }

        public bool IsMaxed(int currentLevel) => currentLevel >= maxLevel;

        /// <summary>Kartta gosterilecek etki metni.</summary>
        public string EffectText(int level)
        {
            if (!Mathf.Approximately(flatPerLevel, 0f))
                return $"+{flatPerLevel * level:0.##}";
            return Akim.Core.Loc.Pct(multPerLevel * level * 100f);
        }
    }
}
