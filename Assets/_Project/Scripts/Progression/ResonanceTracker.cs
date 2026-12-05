using System;
using System.Collections.Generic;
using Akim.Combat;
using Akim.Data;
using Akim.Player;
using UnityEngine;

namespace Akim.Progression
{
    /// <summary>
    /// REZONANS — gizli sinerji katmani.
    ///
    /// Her silah ve pasif bir etiket tasir (AKIM / ISIK / KINETIK / BOSLUK).
    /// Ayni etiketten UC parca toplayan oyuncu, kendisine soylenmeyen bir bonus kazanir.
    /// Amac: kart secimini "en buyuk sayiyi al"dan cikarip INSA ETMEYE cevirmek.
    /// Oyuncuya once sadece bir bildirim gosterilir; ne oldugunu kesfetmesi beklenir.
    /// </summary>
    public class ResonanceTracker
    {
        public const int Threshold = 3;

        readonly Dictionary<ResonanceTag, int> counts = new Dictionary<ResonanceTag, int>(8);
        readonly HashSet<ResonanceTag> awarded = new HashSet<ResonanceTag>();

        /// <summary>Bir rezonans acildiginda haber verir. (etiket, aciklama)</summary>
        public event Action<ResonanceTag, string> ResonanceUnlocked;

        public int CountOf(ResonanceTag tag) => counts.TryGetValue(tag, out int n) ? n : 0;
        public bool IsUnlocked(ResonanceTag tag) => awarded.Contains(tag);

        public void Reset()
        {
            counts.Clear();
            awarded.Clear();
        }

        /// <summary>Yeni bir silah/pasif alindiginda cagrilir.</summary>
        public void Register(ResonanceTag tag, PlayerController player)
        {
            if (tag == ResonanceTag.None || player == null) return;

            counts.TryGetValue(tag, out int current);
            current++;
            counts[tag] = current;

            if (current < Threshold || awarded.Contains(tag)) return;

            awarded.Add(tag);
            string description = ApplyBonus(tag, player);
            ResonanceUnlocked?.Invoke(tag, description);
        }

        /// <summary>Bonusu uygular ve ne oldugunu anlatan metni dondurur.</summary>
        static string ApplyBonus(ResonanceTag tag, PlayerController player)
        {
            switch (tag)
            {
                case ResonanceTag.Akim:
                    player.Stats.AddMult(Stat.FireRate, 0.18f);
                    player.Stats.AddFlat(Stat.CritChance, 0.05f);
                    return "AKIM REZONANSI — atış hızı +%18, kritik +%5";

                case ResonanceTag.Isik:
                    player.Stats.AddMult(Stat.Area, 0.22f);
                    player.Stats.AddFlat(Stat.Regen, 0.4f);
                    return "IŞIK REZONANSI — alan +%22, saniyede 0.4 can";

                case ResonanceTag.Kinetik:
                    player.Stats.AddMult(Stat.Damage, 0.18f);
                    player.Stats.AddFlat(Stat.Pierce, 1f);
                    return "KİNETİK REZONANS — hasar +%18, +1 delme";

                case ResonanceTag.Bosluk:
                    player.Stats.AddMult(Stat.PickupRadius, 0.5f);
                    player.Stats.AddMult(Stat.GoldGain, 0.3f);
                    return "BOŞLUK REZONANSI — toplama +%50, altın +%30";

                default:
                    return string.Empty;
            }
        }
    }
}
