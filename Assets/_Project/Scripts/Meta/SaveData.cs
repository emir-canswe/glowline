using System;
using System.Collections.Generic;

namespace Akim.Meta
{
    /// <summary>
    /// Diske yazilan kayit. JsonUtility kullandigimiz icin Dictionary yok,
    /// duz listelerle calisiyoruz — tasinabilir ve elle okunabilir kaliyor.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Kayit bicimi degisirse eski kayitlari tasimak icin.</summary>
        public int version = 1;

        [Serializable]
        public class LevelEntry
        {
            public string id;
            public int level;
        }

        [Serializable]
        public class LevelRecord
        {
            public string id;
            public int stars;
        }

        [Serializable]
        public class BestEntry
        {
            public string characterId;
            public float bestTime;
            public int bestKills;
            public int bestLevel;
        }

        // --- para birimi ---
        public int gold;
        public int totalGoldEarned;

        // --- kalici yukseltmeler ---
        public List<LevelEntry> metaUpgrades = new List<LevelEntry>();

        // --- acilan icerik ---
        public List<string> unlockedCharacters = new List<string>();

        // --- sefer ilerlemesi ---
        public List<LevelRecord> levels = new List<LevelRecord>();

        // --- rekorlar ---
        public List<BestEntry> records = new List<BestEntry>();
        public int totalRuns;
        public int totalKills;

        // --- ayarlar ---
        public bool muted;
        public float masterVolume = 1f;
        public bool hapticsEnabled = true;
        /// <summary>"tr" / "en". Bos = telefonun dili.</summary>
        public string language = "";

        // ------------------------------------------------------------------

        public int GetUpgradeLevel(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            for (int i = 0; i < metaUpgrades.Count; i++)
                if (metaUpgrades[i].id == id) return metaUpgrades[i].level;
            return 0;
        }

        public void SetUpgradeLevel(string id, int level)
        {
            if (string.IsNullOrEmpty(id)) return;

            for (int i = 0; i < metaUpgrades.Count; i++)
            {
                if (metaUpgrades[i].id != id) continue;
                metaUpgrades[i].level = level;
                return;
            }

            metaUpgrades.Add(new LevelEntry { id = id, level = level });
        }

        public int GetStars(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return 0;
            for (int i = 0; i < levels.Count; i++)
                if (levels[i].id == levelId) return levels[i].stars;
            return 0;
        }

        /// <summary>Yildiz sayisini SADECE artiyorsa gunceller; kotu bir tekrar oynama rekoru silmez.</summary>
        public bool SetStars(string levelId, int stars)
        {
            if (string.IsNullOrEmpty(levelId)) return false;

            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].id != levelId) continue;
                if (stars <= levels[i].stars) return false;
                levels[i].stars = stars;
                return true;
            }

            levels.Add(new LevelRecord { id = levelId, stars = stars });
            return true;
        }

        public bool IsLevelCompleted(string levelId) => GetStars(levelId) > 0;

        public int TotalStars()
        {
            int total = 0;
            for (int i = 0; i < levels.Count; i++) total += levels[i].stars;
            return total;
        }

        public bool IsCharacterUnlocked(string id)
        {
            return !string.IsNullOrEmpty(id) && unlockedCharacters.Contains(id);
        }

        public void UnlockCharacter(string id)
        {
            if (string.IsNullOrEmpty(id) || unlockedCharacters.Contains(id)) return;
            unlockedCharacters.Add(id);
        }

        public BestEntry GetRecord(string characterId)
        {
            for (int i = 0; i < records.Count; i++)
                if (records[i].characterId == characterId) return records[i];

            var entry = new BestEntry { characterId = characterId };
            records.Add(entry);
            return entry;
        }

        /// <summary>Kosu sonunda cagrilir; sadece gelisen rekorlari gunceller.</summary>
        public void SubmitRun(string characterId, float time, int kills, int level, int goldEarned)
        {
            totalRuns++;
            totalKills += kills;
            gold += goldEarned;
            totalGoldEarned += goldEarned;

            var record = GetRecord(characterId);
            if (time > record.bestTime) record.bestTime = time;
            if (kills > record.bestKills) record.bestKills = kills;
            if (level > record.bestLevel) record.bestLevel = level;
        }
    }
}
