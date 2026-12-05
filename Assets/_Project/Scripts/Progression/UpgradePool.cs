using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using UnityEngine;

namespace Akim.Progression
{
    /// <summary>
    /// Seviye atlayinca sunulacak kartlari secer.
    ///
    /// Kurallar:
    ///  - EVRIM hazirsa diger her sey susar, tek altin kart cikar.
    ///  - Sahip olunan bir silahin yukseltmesi oncelikli havuza konur (build hissi surer).
    ///  - Slotlar doluysa yeni silah/pasif cikmaz.
    ///  - Max olan kartlar havuzdan duser.
    ///  - Hicbir sey kalmazsa anlik kartlar (can) sunulur.
    /// </summary>
    public class UpgradePool : MonoBehaviour
    {
        readonly Dictionary<UpgradeData, int> stacks = new Dictionary<UpgradeData, int>(32);
        readonly List<UpgradeData> candidates = new List<UpgradeData>(32);
        readonly List<UpgradeData> picked = new List<UpgradeData>(4);
        readonly List<UpgradeData> evolutions = new List<UpgradeData>(8);

        GameConfig config;
        PlayerController player;
        XpSystem xp;

        int passiveCount;

        /// <summary>Gizli sinerji katmani. Bkz. ResonanceTracker.</summary>
        public ResonanceTracker Resonance { get; } = new ResonanceTracker();

        void Awake()
        {
            Services.Register(this);
        }

        public void Setup(GameConfig gameConfig, PlayerController owner)
        {
            config = gameConfig;
            player = owner;
            xp = Services.Get<XpSystem>();
            stacks.Clear();
            Resonance.Reset();
            passiveCount = 0;

            // Rezonans bonusu gizli ACILIR ama sessiz kalmamali:
            // oyuncu bir sey kazandigini gormeli, ne oldugunu kesfetmeli.
            Resonance.ResonanceUnlocked -= OnResonanceUnlocked;
            Resonance.ResonanceUnlocked += OnResonanceUnlocked;
        }

        void OnDestroy()
        {
            Resonance.ResonanceUnlocked -= OnResonanceUnlocked;
            if (Services.Get<UpgradePool>() == this) Services.Unregister<UpgradePool>();
        }

        void OnResonanceUnlocked(ResonanceTag tag, string description)
        {
            GameEvents.RaiseNotice(Loc.T("REZONANS"), Loc.T(description), ResonanceColor(tag));
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.ResonanceUnlock);
        }

        static Color ResonanceColor(ResonanceTag tag)
        {
            switch (tag)
            {
                case ResonanceTag.Akim:    return new Color(1f, 0.88f, 0.40f);
                case ResonanceTag.Isik:    return new Color(0.49f, 1f, 0.70f);
                case ResonanceTag.Kinetik: return new Color(1f, 0.23f, 0.42f);
                case ResonanceTag.Bosluk:  return new Color(0.18f, 0.90f, 1f);
                default: return Color.white;
            }
        }

        public int StacksOf(UpgradeData data)
        {
            return data != null && stacks.TryGetValue(data, out int n) ? n : 0;
        }

        /// <summary>Istenen sayida farkli kart dondurur. Evrim varsa tek kart doner.</summary>
        public List<UpgradeData> Draw(int count)
        {
            picked.Clear();
            if (config == null || player == null) return picked;

            // 1) EVRIM her seyin onunde gelir
            CollectEvolutions();
            if (evolutions.Count > 0)
            {
                picked.Add(evolutions[Random.Range(0, evolutions.Count)]);
                return picked;
            }

            BuildCandidates();
            if (candidates.Count == 0) return picked;

            // 2) en az bir tanesi sahip olunan silahin yukseltmesi olsun
            var weaponUpgrade = PickWeighted(c => c.kind == UpgradeKind.WeaponLevel);
            if (weaponUpgrade != null)
            {
                picked.Add(weaponUpgrade);
                candidates.Remove(weaponUpgrade);
            }

            while (picked.Count < count && candidates.Count > 0)
            {
                var pick = PickWeighted(null);
                if (pick == null) break;
                picked.Add(pick);
                candidates.Remove(pick);
            }

            return picked;
        }

        void CollectEvolutions()
        {
            evolutions.Clear();
            for (int i = 0; i < config.upgrades.Count; i++)
            {
                var up = config.upgrades[i];
                if (up != null && IsEvolutionReady(up)) evolutions.Add(up);
            }
        }

        /// <summary>Evrim kosullari: taban silah MAX + gerekli pasif yeterince yiginlanmis.</summary>
        public bool IsEvolutionReady(UpgradeData up)
        {
            if (up == null || !up.isEvolution) return false;
            if (up.weapon == null || up.requiresWeapon == null) return false;

            var inventory = player.Weapons;
            if (inventory.Has(up.weapon)) return false;                       // zaten evrilmis
            if (!inventory.Has(up.requiresWeapon)) return false;              // taban silah yok
            if (inventory.LevelOf(up.requiresWeapon) < up.requiresWeapon.maxLevel) return false;

            if (up.requiresUpgrade != null && StacksOf(up.requiresUpgrade) < up.requiresUpgradeStacks)
                return false;

            return true;
        }

        void BuildCandidates()
        {
            candidates.Clear();
            var inventory = player.Weapons;
            int playerLevel = xp != null ? xp.Level : 1;

            for (int i = 0; i < config.upgrades.Count; i++)
            {
                var up = config.upgrades[i];
                if (up == null) continue;
                if (up.isEvolution) continue;              // evrimler ayri yoldan gelir
                if (playerLevel < up.minPlayerLevel) continue;

                switch (up.kind)
                {
                    case UpgradeKind.WeaponUnlock:
                        if (up.weapon == null) continue;
                        if (inventory.Has(up.weapon)) continue;
                        if (inventory.IsFull) continue;
                        break;

                    case UpgradeKind.WeaponLevel:
                        if (up.weapon == null) continue;
                        if (!inventory.CanLevel(up.weapon)) continue;
                        break;

                    case UpgradeKind.Passive:
                        if (StacksOf(up) >= up.maxStacks) continue;
                        if (StacksOf(up) == 0 && passiveCount >= config.passiveSlots) continue;
                        break;

                    case UpgradeKind.Instant:
                        break;
                }

                candidates.Add(up);
            }
        }

        UpgradeData PickWeighted(System.Predicate<UpgradeData> filter)
        {
            float total = 0f;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (filter != null && !filter(candidates[i])) continue;
                total += Mathf.Max(0.01f, candidates[i].weight);
            }
            if (total <= 0f) return null;

            float roll = Random.value * total;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (filter != null && !filter(candidates[i])) continue;
                roll -= Mathf.Max(0.01f, candidates[i].weight);
                if (roll <= 0f) return candidates[i];
            }

            for (int i = candidates.Count - 1; i >= 0; i--)
            {
                if (filter == null || filter(candidates[i])) return candidates[i];
            }
            return null;
        }

        /// <summary>
        /// OTOMATIK SECIM (oyun durmaz). Seviye atlayinca: once evrim, sonra
        /// sahip olunan silahin seviyesi, sonra pasif. Yeni silah buradan gelmez,
        /// oldurme esiklerinden gelir (PickUnlock) — boylece silahlar adim adim acilir.
        /// </summary>
        public UpgradeData PickAuto()
        {
            if (config == null || player == null) return null;

            CollectEvolutions();
            if (evolutions.Count > 0) return evolutions[Random.Range(0, evolutions.Count)];

            BuildCandidates();
            if (candidates.Count == 0) return null;

            UpgradeData pick = null;
            if (Random.value < 0.6f) pick = PickWeighted(c => c.kind == UpgradeKind.WeaponLevel);
            if (pick == null) pick = PickWeighted(c => c.kind == UpgradeKind.Passive || c.kind == UpgradeKind.WeaponLevel);
            if (pick == null) pick = PickWeighted(c => c.kind != UpgradeKind.WeaponUnlock);
            if (pick == null) pick = PickWeighted(null);   // baska hicbir sey kalmadiysa silah da olur
            return pick;
        }

        /// <summary>Oldurme esiginde verilecek yeni silah (yoksa null).</summary>
        public UpgradeData PickUnlock()
        {
            if (config == null || player == null) return null;
            BuildCandidates();
            return PickWeighted(c => c.kind == UpgradeKind.WeaponUnlock);
        }

        /// <summary>Secilen karti uygular.</summary>
        public void Apply(UpgradeData data)
        {
            if (data == null || player == null) return;

            switch (data.kind)
            {
                case UpgradeKind.WeaponUnlock:
                case UpgradeKind.WeaponLevel:
                    // evrimde taban silah yerini evrilmis hale birakir
                    if (data.isEvolution && data.requiresWeapon != null)
                    {
                        player.Weapons.RemoveWeapon(data.requiresWeapon);
                        GameEvents.RaiseNotice(Loc.T("EVRİM"), data.weapon != null ? Loc.T(data.weapon.displayName) : "",
                                               new Color(1f, 0.77f, 0.28f));
                        Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.Evolution);
                    }

                    bool isNew = !player.Weapons.Has(data.weapon);
                    player.Weapons.AddOrLevelWeapon(data.weapon);
                    if (isNew && data.weapon != null)
                        Resonance.Register(data.weapon.resonance, player);
                    break;

                case UpgradeKind.Passive:
                    if (StacksOf(data) == 0)
                    {
                        passiveCount++;
                        Resonance.Register(data.resonance, player);
                    }
                    if (!Mathf.Approximately(data.flatBonus, 0f)) player.Stats.AddFlat(data.stat, data.flatBonus);
                    if (!Mathf.Approximately(data.multBonus, 0f)) player.Stats.AddMult(data.stat, data.multBonus);
                    break;

                case UpgradeKind.Instant:
                    if (data.instantHeal > 0f) player.Health.Heal(data.instantHeal);
                    break;
            }

            stacks.TryGetValue(data, out int current);
            stacks[data] = current + 1;
        }

        /// <summary>
        /// Sandik odulu: panel acmadan N rastgele yukseltme verir.
        /// Gercekten uygulanan sayiyi dondurur (havuz bosalmis olabilir).
        /// </summary>
        public int GrantRandom(int count)
        {
            if (config == null || player == null) return 0;

            int granted = 0;
            for (int i = 0; i < count; i++)
            {
                BuildCandidates();
                if (candidates.Count == 0) break;

                var pick = PickWeighted(null);
                if (pick == null) break;

                Apply(pick);
                granted++;
            }
            return granted;
        }

        /// <summary>Kartin ustunde gosterilecek seviye noktalari icin.</summary>
        public int DisplayLevelOf(UpgradeData data)
        {
            if (data == null) return 0;
            if (data.kind == UpgradeKind.WeaponLevel || data.kind == UpgradeKind.WeaponUnlock)
                return player != null ? player.Weapons.LevelOf(data.weapon) : 0;
            return StacksOf(data);
        }

        public int DisplayMaxOf(UpgradeData data)
        {
            if (data == null) return 1;
            if (data.kind == UpgradeKind.WeaponLevel || data.kind == UpgradeKind.WeaponUnlock)
                return data.weapon != null ? data.weapon.maxLevel : 1;
            return data.maxStacks;
        }
    }
}
