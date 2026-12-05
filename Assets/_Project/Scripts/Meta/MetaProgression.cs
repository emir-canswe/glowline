using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using UnityEngine;

namespace Akim.Meta
{
    /// <summary>
    /// Kalici ilerlemenin sahibi: kaydi tutar, kosu basinda bonuslari uygular,
    /// kosu sonunda altini ve rekorlari yazar.
    ///
    /// Sahneden bagimsiz yasar (DontDestroyOnLoad) cunku menu ile oyun sahnesi
    /// arasinda gidip gelirken kaybolmamali.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class MetaProgression : MonoBehaviour
    {
        public static MetaProgression Instance { get; private set; }

        [Header("Icerik")]
        public List<MetaUpgradeData> upgrades = new List<MetaUpgradeData>();

        [Header("Kayit")]
        [Tooltip("Her satin almadan sonra diske yaz. Kapatirsan sadece kosu sonunda yazar.")]
        public bool saveOnEveryChange = true;

        public SaveData Data { get; private set; }

        /// <summary>Altin degisince haber verir (menu guncellemesi icin).</summary>
        public event System.Action<int> GoldChanged;
        /// <summary>Bir yukseltme satin alindi.</summary>
        public event System.Action<MetaUpgradeData, int> UpgradePurchased;

        void Awake()
        {
            // Kare hizi siniri BURADA kuruluyor, oyun sahnesinde degil:
            // MetaProgression iki sahnede de yasiyor. Menude sinirsiz calismak
            // telefonu isitip bataryayi bosa harciyordu.
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;

            if (Instance != null && Instance != this)
            {
                // Nesneyi degil SADECE bu bileseni yok et. Tarihsel bir hata:
                // [Systems] uzerindeyken Destroy(gameObject) butun oyun
                // sistemlerini siliyordu ve oyuncu hic dogmuyordu.
                Destroy(this);
                return;
            }

            if (transform.parent != null) transform.SetParent(null);

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Services.Register(this);

            Data = SaveSystem.Load();
            Akim.Core.Loc.Init(Data != null ? Data.language : "");
        }

        void OnDestroy()
        {
            if (Services.Get<MetaProgression>() == this) Services.Unregister<MetaProgression>();
            if (Instance == this) Instance = null;
        }

        void OnApplicationPause(bool paused)
        {
            // mobilde uygulama her an oldurulebilir: arka plana gecerken yaz
            if (paused) Save();
        }

        void OnApplicationQuit()
        {
            Save();
        }

        public void Save()
        {
            if (Data != null) SaveSystem.Save(Data);
        }

        // ------------------------------------------------------------------
        // Yukseltmeler
        // ------------------------------------------------------------------

        public int Gold => Data != null ? Data.gold : 0;

        public int LevelOf(MetaUpgradeData upgrade)
        {
            return upgrade != null && Data != null ? Data.GetUpgradeLevel(upgrade.id) : 0;
        }

        public int CostOf(MetaUpgradeData upgrade)
        {
            return upgrade != null ? upgrade.CostFor(LevelOf(upgrade)) : 0;
        }

        public bool CanAfford(MetaUpgradeData upgrade)
        {
            if (upgrade == null || Data == null) return false;
            int level = LevelOf(upgrade);
            return !upgrade.IsMaxed(level) && Data.gold >= upgrade.CostFor(level);
        }

        public bool Purchase(MetaUpgradeData upgrade)
        {
            if (!CanAfford(upgrade)) return false;

            int level = LevelOf(upgrade);
            int cost = upgrade.CostFor(level);

            Data.gold -= cost;
            Data.SetUpgradeLevel(upgrade.id, level + 1);

            GoldChanged?.Invoke(Data.gold);
            UpgradePurchased?.Invoke(upgrade, level + 1);

            if (saveOnEveryChange) Save();
            return true;
        }

        // ------------------------------------------------------------------
        // Karakterler
        // ------------------------------------------------------------------

        public bool IsUnlocked(CharacterData character)
        {
            if (character == null) return false;
            if (character.unlockedByDefault) return true;
            return Data != null && Data.IsCharacterUnlocked(character.id);
        }

        public bool UnlockCharacter(CharacterData character)
        {
            if (character == null || Data == null) return false;
            if (IsUnlocked(character)) return false;
            if (Data.gold < character.goldCost) return false;

            Data.gold -= character.goldCost;
            Data.UnlockCharacter(character.id);

            GoldChanged?.Invoke(Data.gold);
            if (saveOnEveryChange) Save();
            return true;
        }

        // ------------------------------------------------------------------
        // Kosu baglantisi
        // ------------------------------------------------------------------

        /// <summary>
        /// Kosu baslarken cagrilir. Kalici bonuslari oyuncunun istatistiklerine
        /// ekler. DIKKAT: StatBlock her kosuda sifirlandigi icin burada eklemek
        /// guvenli, birikmez.
        /// </summary>
        public void ApplyTo(PlayerController player)
        {
            if (player == null || Data == null) return;

            for (int i = 0; i < upgrades.Count; i++)
            {
                var upgrade = upgrades[i];
                if (upgrade == null) continue;

                int level = Data.GetUpgradeLevel(upgrade.id);
                if (level <= 0) continue;

                if (!Mathf.Approximately(upgrade.flatPerLevel, 0f))
                    player.Stats.AddFlat(upgrade.stat, upgrade.flatPerLevel * level);

                if (!Mathf.Approximately(upgrade.multPerLevel, 0f))
                    player.Stats.AddMult(upgrade.stat, upgrade.multPerLevel * level);
            }
        }

        /// <summary>Kosu bitince altini ve rekorlari yazar.</summary>
        public void SubmitRun(string characterId, float time, int kills, int level, int goldEarned)
        {
            if (Data == null) return;

            Data.SubmitRun(characterId, time, kills, level, goldEarned);
            GoldChanged?.Invoke(Data.gold);
            Save();
        }

        // ------------------------------------------------------------------
        // Ayarlar
        // ------------------------------------------------------------------

        public void ApplySettings()
        {
            if (Data == null) return;

            var audio = Services.Get<Akim.Audio.AudioManager>();
            if (audio != null)
            {
                audio.SetMuted(Data.muted);
                audio.SetMasterVolume(Data.masterVolume);
            }

            Services.Get<Feel.Haptics>()?.SetEnabled(Data.hapticsEnabled);
        }

        /// <summary>Hata ayiklama / ayarlar menusu icin.</summary>
        public void ResetProgress()
        {
            SaveSystem.Delete();
            Data = new SaveData();
            GoldChanged?.Invoke(Data.gold);
            Save();
        }
    }
}
