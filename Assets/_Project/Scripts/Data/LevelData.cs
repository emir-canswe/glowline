using System;
using System.Collections.Generic;
using UnityEngine;

namespace Akim.Data
{
    /// <summary>
    /// Seviyeye ozel kural. Ayni dalga tablosunu tamamen farkli bir deneyime cevirir —
    /// 24 seviyeyi "ayni sey ama daha zor" olmaktan kurtaran sey bu.
    /// </summary>
    [Flags]
    public enum LevelModifier
    {
        None = 0,
        /// <summary>Isik yaricapi yarilanir; arena cok daha karanlik.</summary>
        KaranlikKusatma = 1 << 0,
        /// <summary>Dusman sayisi artar ama canlari duser. Kalabalik hissi.</summary>
        Sel = 1 << 1,
        /// <summary>Hasarin x3, canin 1. Tek vurusla olursun.</summary>
        TekKursun = 1 << 2,
        /// <summary>Miknatis calismaz; kristalleri elle toplaman gerekir.</summary>
        MiknatisYok = 1 << 3,
        /// <summary>Dusmanlar daha hizli ama daha az canli.</summary>
        Firtina = 1 << 4,
        /// <summary>Elitler normal dalgada da cikar.</summary>
        ElitAkini = 1 << 5
    }

    [CreateAssetMenu(fileName = "LevelData_", menuName = "AKIM/Sefer Seviyesi", order = 60)]
    public class LevelData : ScriptableObject
    {
        [Header("Kimlik")]
        public string id = "1-1";
        public string displayName = "Devre Mahallesi";
        [Tooltip("1-4 arasi bolge numarasi.")]
        public int region = 1;
        [Tooltip("Bolge icindeki sira (1-6).")]
        public int indexInRegion = 1;
        [Tooltip("Seferdeki mutlak sira (1-24). Kilit sirasi buna gore.")]
        public int order = 1;

        [Header("Hedef")]
        [Tooltip("Hayatta kalinacak sure (saniye). Boss varsa boss olunce de biter.")]
        public float duration = 180f;
        [Tooltip("Bu seviyenin sonunda cikan boss. Bos ise sadece sureye dayanilir.")]
        public BossData boss;

        [Header("Kural")]
        public LevelModifier modifiers = LevelModifier.None;

        [Header("Zorluk")]
        [Tooltip("Dusman canina uygulanan carpan.")]
        public float healthMultiplier = 1f;
        [Tooltip("Dusman hasarina uygulanan carpan.")]
        public float damageMultiplier = 1f;
        [Tooltip("Dogma hizina uygulanan carpan.")]
        public float spawnRateMultiplier = 1f;

        [Header("Dalga tablosu")]
        [Tooltip("Bos birakilirsa GameConfig'teki genel tablo kullanilir.")]
        public List<SpawnEntry> spawnTable = new List<SpawnEntry>();

        [Header("Yildiz hedefleri")]
        [Tooltip("2. yildiz: bu kadardan AZ hasar alarak bitir.")]
        public float starDamageLimit = 120f;
        [Tooltip("3. yildiz: en az bu kadar dusman oldur.")]
        public int starKillTarget = 200;

        [Header("Odul")]
        public int goldReward = 60;
        [Tooltip("Her yildiz icin ek altin.")]
        public int goldPerStar = 40;

        /// <summary>Modifier'larin oyuncuya gosterilecek kisa adlari.</summary>
        public string ModifierText()
        {
            if (modifiers == LevelModifier.None) return "";

            var parts = new List<string>(4);
            if ((modifiers & LevelModifier.KaranlikKusatma) != 0) parts.Add(Akim.Core.Loc.T("KARANLIK KUŞATMA"));
            if ((modifiers & LevelModifier.Sel) != 0) parts.Add(Akim.Core.Loc.T("SEL"));
            if ((modifiers & LevelModifier.TekKursun) != 0) parts.Add(Akim.Core.Loc.T("TEK KURŞUN"));
            if ((modifiers & LevelModifier.MiknatisYok) != 0) parts.Add(Akim.Core.Loc.T("MIKNATIS YOK"));
            if ((modifiers & LevelModifier.Firtina) != 0) parts.Add(Akim.Core.Loc.T("FIRTINA"));
            if ((modifiers & LevelModifier.ElitAkini) != 0) parts.Add(Akim.Core.Loc.T("ELİT AKINI"));

            return string.Join(" · ", parts);
        }

        public bool Has(LevelModifier flag) => (modifiers & flag) != 0;
    }
}
