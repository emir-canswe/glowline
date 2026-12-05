using System;
using System.Collections.Generic;
using Akim.Combat;
using UnityEngine;

namespace Akim.Data
{
    /// <summary>
    /// Bir istatistige yapilan tek dokunus. Duz ekleme ve carpan ayri tutulur:
    /// carpanlar toplanip bir kere uygulanir, boylece sira onemli olmaz.
    /// </summary>
    [Serializable]
    public struct RelicStatMod
    {
        public Stat stat;
        public float flat;
        [Tooltip("0.35 = +%35. Negatif de olabilir.")]
        public float mult;
    }

    /// <summary>
    /// KALINTI — kosu boyunca suren, bedeli olan guc.
    ///
    /// Tasarim niyeti: yukseltme karti "daha iyi oldun" der; kalinti
    /// "neyi feda edersin?" diye sorar. Bu yuzden her kalintinin ekranda
    /// YAN YANA duran bir armagani ve bir bedeli vardir — biri digerini
    /// gizlemez. Oyuncu pisman olabilmeli, yoksa secim degildir.
    ///
    /// Bolge boss'u dustugunde iki kalinti teklif edilir; ucuncu secenek
    /// "DOKUNMA" — hicbirini almamak da gecerli bir oyundur.
    /// </summary>
    [CreateAssetMenu(menuName = "AKIM/Relic", fileName = "RelicData_")]
    public class RelicData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id;
        public string displayName;
        public Sprite icon;
        public Color tint = new Color(1f, 0.77f, 0.28f);

        [Header("Metin")]
        [Tooltip("Kazandigin sey. Kisa ve somut yazilir.")]
        [TextArea(2, 3)] public string boonText;
        [Tooltip("Odedigin sey. Asla gizlenmez.")]
        [TextArea(2, 3)] public string costText;

        [Header("Istatistikler")]
        public List<RelicStatMod> mods = new List<RelicStatMod>();

        [Header("Ozel etkiler")]
        [Tooltip("Oyuncunun isik yaricapi carpani. 1 = degisiklik yok.")]
        public float lightRadiusMultiplier = 1f;

        [Tooltip("Kac oldurmede bir can verilir. 0 = kapali.")]
        public int healEveryKills;
        public float healAmount;

        [Tooltip("Saniyede sizan can. Dokunulmazligi atlar.")]
        public float healthDrainPerSecond;

        [Tooltip("Alinan hasar carpani. 1 = degisiklik yok.")]
        public float damageTakenMultiplier = 1f;

        [Tooltip("Tamamen yutulan ilk vurus sayisi.")]
        public int blockCharges;

        [Tooltip("Can yenilenmesini tamamen durdurur.")]
        public bool disableRegen;

        /// <summary>Kartta ve HUD'da tek satirlik ozet.</summary>
        public string Summary => $"{boonText}  —  {costText}";
    }
}
