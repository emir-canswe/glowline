using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using UnityEngine;

namespace Akim.Progression
{
    /// <summary>
    /// XP birikimi ve seviye atlama. Egri GameConfig'te: next = a + b*lv + c*lv^2
    /// Bir karede birden fazla seviye atlanabilir (buyuk kristal yagmuru); hepsi kuyruga girer.
    /// </summary>
    public class XpSystem : MonoBehaviour
    {
        GameConfig config;
        PlayerController player;

        int level = 1;
        int currentXp;
        int xpToNext = 10;

        public int Level => level;
        public int CurrentXp => currentXp;
        public int XpToNext => xpToNext;
        public float Progress => xpToNext > 0 ? (float)currentXp / xpToNext : 0f;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<XpSystem>() == this) Services.Unregister<XpSystem>();
        }

        public void Setup(GameConfig gameConfig, PlayerController owner)
        {
            config = gameConfig;
            player = owner;
            level = 1;
            currentXp = 0;
            xpToNext = config.XpToNext(level);
            GameEvents.RaiseXpChanged(level, 0f);
        }

        public void AddXp(int amount)
        {
            if (config == null || amount <= 0) return;

            float gain = player != null ? player.Stats.Get(Stat.XpGain) : 1f;
            int scaled = Mathf.Max(1, Mathf.RoundToInt(amount * gain));
            currentXp += scaled;

            int levelsGained = 0;
            while (currentXp >= xpToNext)
            {
                currentXp -= xpToNext;
                level++;
                levelsGained++;
                xpToNext = config.XpToNext(level);
            }

            GameEvents.RaiseXpChanged(level, Progress);

            for (int i = 0; i < levelsGained; i++)
                GameEvents.RaiseLeveledUp(level - (levelsGained - 1 - i));
        }
    }
}
