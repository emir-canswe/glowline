using Akim.Combat;
using UnityEngine;

namespace Akim.Data
{
    public enum UpgradeKind
    {
        /// <summary>Sahip olunmayan bir silahi verir.</summary>
        WeaponUnlock = 0,
        /// <summary>Sahip olunan bir silahin seviyesini arttirir.</summary>
        WeaponLevel = 1,
        /// <summary>Pasif istatistik karti.</summary>
        Passive = 2,
        /// <summary>Anlik etki (can doldurma, bomba vb.).</summary>
        Instant = 3
    }

    [CreateAssetMenu(fileName = "UpgradeData_", menuName = "AKIM/Yukseltme", order = 30)]
    public class UpgradeData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "ofke";
        public string title = "Ofke";
        [TextArea(2, 4)] public string description = "Hasar +%12";
        public Sprite icon;
        public Color accent = new Color(1f, 0.77f, 0.28f);
        public ResonanceTag resonance = ResonanceTag.None;

        [Header("Tur")]
        public UpgradeKind kind = UpgradeKind.Passive;
        [Tooltip("WeaponUnlock / WeaponLevel icin hedef silah.")]
        public WeaponData weapon;

        [Header("Pasif etki")]
        public Stat stat = Stat.Damage;
        [Tooltip("Duz eklenen miktar.")]
        public float flatBonus = 0f;
        [Tooltip("Carpan olarak eklenen miktar. 0.12 = +%12")]
        public float multBonus = 0.12f;

        [Header("Anlik etki")]
        public float instantHeal = 0f;

        [Header("Evrim")]
        [Tooltip("Bu kart bir EVRIM mi? Evrim karti cikinca diger kartlar gizlenir.")]
        public bool isEvolution = false;
        [Tooltip("Evrim icin bu silahin MAX seviyede olmasi gerekir.")]
        public WeaponData requiresWeapon;
        [Tooltip("Evrim icin bu pasifin su kadar yiginlanmis olmasi gerekir.")]
        public UpgradeData requiresUpgrade;
        public int requiresUpgradeStacks = 3;

        [Header("Havuz")]
        [Tooltip("Bu kart kac kez alinabilir.")]
        public int maxStacks = 5;
        [Tooltip("Cikma agirligi. Yuksek = daha sik gorunur.")]
        public float weight = 1f;
        [Tooltip("Bu oyuncu seviyesinden once havuza girmez.")]
        public int minPlayerLevel = 1;

        public string DescriptionFor(int nextStack)
        {
            if (kind == UpgradeKind.WeaponLevel && weapon != null)
                return Akim.Core.Loc.F("{0} seviye {1}", Akim.Core.Loc.T(weapon.displayName), nextStack + 1);
            return description;
        }
    }
}
