using UnityEngine;

namespace Akim.Data
{
    [CreateAssetMenu(fileName = "CharacterData_", menuName = "AKIM/Karakter", order = 5)]
    public class CharacterData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "kivilcim";
        public string displayName = "KIVILCIM";
        [TextArea(2, 4)] public string tagline = "Dengeli mudahale avcisi.";

        [Header("Gorsel")]
        public Sprite craftSprite;
        [Tooltip("Sadece HALKA'da kullanilir: govdenin etrafinda bagimsiz donen halka.")]
        public Sprite ringSprite;
        public float visualSize = 1.1f;
        public Color lightColor = new Color(0.49f, 1f, 0.70f);
        public float lightRadius = 6f;
        [Tooltip("1'in ustunde tutmak cevredeki sprite'lari HDR'a cikarir ve bloom esigini astirir — neon parlama buradan gelir.")]
        public float lightIntensity = 2.4f;

        [Header("Taban istatistikler")]
        public float maxHealth = 100f;
        public float moveSpeed = 5f;
        public float armor = 0f;
        public float pickupRadius = 1.6f;
        [Tooltip("Carpisma yaricapi.")]
        public float radius = 0.42f;
        [Tooltip("Hasar aldiktan sonraki dokunulmazlik suresi.")]
        public float invulnerability = 0.6f;

        [Header("Kimlik bonusu")]
        public float xpGainBonus = 0.10f;
        public float goldGainBonus = 0f;

        [Header("Baslangic")]
        public WeaponData startingWeapon;

        [Header("Kilit")]
        public bool unlockedByDefault = true;
        public int goldCost = 0;
    }
}
