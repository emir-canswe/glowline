using System;
using UnityEngine;

namespace Akim.Core
{
    /// <summary>
    /// Sistemler arasi gevsek bagli iletisim. UI dusmani tanimaz, dusman UI'yi tanimaz.
    /// DIKKAT: static event'ler sahne degisiminde temizlenmeli -> ClearAll().
    /// </summary>
    public static class GameEvents
    {
        // --- Savas ---
        /// <summary>Hasar uygulandi. (miktar, dunya konumu, kritik mi)</summary>
        public static event Action<float, Vector2, bool> DamageDealt;
        /// <summary>Bir dusman oldu. (dunya konumu, dusmanin XP degeri, altin degeri)</summary>
        public static event Action<Vector2, int, int> EnemyKilled;
        /// <summary>Oyuncu hasar aldi. (miktar)</summary>
        public static event Action<float> PlayerDamaged;

        // --- Oyuncu durumu ---
        /// <summary>(mevcut can, maksimum can)</summary>
        public static event Action<float, float> HealthChanged;
        /// <summary>(seviye, bu seviyedeki ilerleme 0..1)</summary>
        public static event Action<int, float> XpChanged;
        /// <summary>Seviye atlandi. (yeni seviye)</summary>
        public static event Action<int> LeveledUp;
        public static event Action<int> GoldChanged;
        public static event Action<int> KillCountChanged;

        // --- Akis ---
        public static event Action RunStarted;
        /// <summary>Kosu bitti. (hayatta kalinan sure, oldurme, kazanilan altin, ulasilan seviye)</summary>
        public static event Action<float, int, int, int> RunEnded;
        /// <summary>Sefer seviyesi KAZANILDI. (yildiz, sure, oldurme, altin)</summary>
        public static event Action<int, float, int, int> RunWon;

        /// <summary>Seviye atlama paneli acildi/kapandi.</summary>
        public static event Action<bool> LevelUpPanelToggled;

        /// <summary>
        /// Kisa bildirim (rezonans acildi, evrim kazanildi gibi).
        /// (baslik, aciklama, vurgu rengi)
        /// </summary>
        public static event Action<string, string, Color> Notice;
        /// <summary>Otomatik yukseltme uygulandi. major = yeni silah / evrim.</summary>
        public static event Action<Akim.Data.UpgradeData, bool> UpgradeGained;
        public static void RaiseUpgradeGained(Akim.Data.UpgradeData data, bool major) => UpgradeGained?.Invoke(data, major);

        // --- Boss ---
        /// <summary>Boss sahneye girdi. (ad, alt baslik)</summary>
        public static event Action<string, string> BossSpawned;
        /// <summary>Boss cani degisti. (0..1)</summary>
        public static event Action<float> BossHealthChanged;
        /// <summary>Boss yenildi. (ad)</summary>
        public static event Action<string> BossDefeated;

        /// <summary>Kalinti alindi; HUD seridi dinler.</summary>
        public static event Action<Akim.Data.RelicData> RelicTaken;

        public static void RaiseDamageDealt(float amount, Vector2 pos, bool crit) => DamageDealt?.Invoke(amount, pos, crit);
        public static void RaiseEnemyKilled(Vector2 pos, int xp, int gold) => EnemyKilled?.Invoke(pos, xp, gold);
        public static void RaisePlayerDamaged(float amount) => PlayerDamaged?.Invoke(amount);
        public static void RaiseHealthChanged(float cur, float max) => HealthChanged?.Invoke(cur, max);
        public static void RaiseXpChanged(int level, float progress) => XpChanged?.Invoke(level, progress);
        public static void RaiseLeveledUp(int level) => LeveledUp?.Invoke(level);
        public static void RaiseGoldChanged(int gold) => GoldChanged?.Invoke(gold);
        public static void RaiseKillCountChanged(int kills) => KillCountChanged?.Invoke(kills);
        public static void RaiseRunStarted() => RunStarted?.Invoke();
        public static void RaiseRunEnded(float time, int kills, int gold, int level) => RunEnded?.Invoke(time, kills, gold, level);
        public static void RaiseRunWon(int stars, float time, int kills, int gold) => RunWon?.Invoke(stars, time, kills, gold);
        public static void RaiseLevelUpPanelToggled(bool open) => LevelUpPanelToggled?.Invoke(open);
        public static void RaiseNotice(string title, string body, Color accent) => Notice?.Invoke(title, body, accent);
        public static void RaiseBossSpawned(string name, string subtitle) => BossSpawned?.Invoke(name, subtitle);
        public static void RaiseBossHealthChanged(float normalized) => BossHealthChanged?.Invoke(normalized);
        public static void RaiseBossDefeated(string name) => BossDefeated?.Invoke(name);
        public static void RaiseRelicTaken(Akim.Data.RelicData relic) => RelicTaken?.Invoke(relic);

        /// <summary>Sahne yuklenirken cagrilir. Olu abonelerin event'i tutmasini engeller.</summary>
        public static void ClearAll()
        {
            DamageDealt = null;
            EnemyKilled = null;
            UpgradeGained = null;
            PlayerDamaged = null;
            HealthChanged = null;
            XpChanged = null;
            LeveledUp = null;
            GoldChanged = null;
            KillCountChanged = null;
            RunStarted = null;
            RunEnded = null;
            RunWon = null;
            LevelUpPanelToggled = null;
            Notice = null;
            BossSpawned = null;
            BossHealthChanged = null;
            BossDefeated = null;
            RelicTaken = null;
        }
    }
}
