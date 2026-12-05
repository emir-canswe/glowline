using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// Oyuncunun tasidigi silahlar. Yeni silah eklemek icin tek yapilacak sey
    /// WeaponKind'a karsilik gelen sinifi burada esleştirmek.
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponInventory : MonoBehaviour
    {
        readonly List<WeaponBase> weapons = new List<WeaponBase>(8);
        readonly Dictionary<WeaponData, WeaponBase> byData = new Dictionary<WeaponData, WeaponBase>(8);

        PlayerController owner;
        Transform weaponRoot;
        int slotLimit = 6;

        public IReadOnlyList<WeaponBase> Weapons => weapons;
        public int Count => weapons.Count;
        public bool IsFull => weapons.Count >= slotLimit;

        public void Setup(PlayerController player)
        {
            owner = player;

            var config = Services.Get<GameManager>()?.Config;
            if (config != null) slotLimit = config.weaponSlots;

            if (weaponRoot == null)
            {
                weaponRoot = new GameObject("Weapons").transform;
                weaponRoot.SetParent(transform, false);
            }

            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < weapons.Count; i++)
            {
                weapons[i].Cleanup();
                Destroy(weapons[i].gameObject);
            }
            weapons.Clear();
            byData.Clear();
        }

        public bool Has(WeaponData data) => data != null && byData.ContainsKey(data);

        /// <summary>
        /// Evrim icin: taban silahi kaldirir ki yerine evrilmis hali gelsin.
        /// Slot sayisi degismez, oyuncu bir slot kaybetmez.
        /// </summary>
        public bool RemoveWeapon(WeaponData data)
        {
            if (data == null || !byData.TryGetValue(data, out var weapon)) return false;

            weapon.Cleanup();
            weapons.Remove(weapon);
            byData.Remove(data);
            Destroy(weapon.gameObject);
            return true;
        }

        public int LevelOf(WeaponData data)
        {
            return data != null && byData.TryGetValue(data, out var w) ? w.Level : 0;
        }

        public bool CanLevel(WeaponData data)
        {
            return data != null && byData.TryGetValue(data, out var w) && !w.IsMaxLevel;
        }

        /// <summary>Silah yoksa ekler, varsa seviyesini arttirir.</summary>
        public void AddOrLevelWeapon(WeaponData data)
        {
            if (data == null) return;

            if (byData.TryGetValue(data, out var existing))
            {
                existing.LevelUp();
                return;
            }

            if (IsFull) return;

            var go = new GameObject("W_" + data.id);
            go.transform.SetParent(weaponRoot, false);

            WeaponBase weapon = CreateBehaviour(go, data.kind);
            if (weapon == null)
            {
                Destroy(go);
                Debug.LogWarning($"[AKIM] {data.kind} icin silah davranisi tanimli degil: {data.displayName}");
                return;
            }

            weapon.Init(owner, data);
            weapons.Add(weapon);
            byData[data] = weapon;
        }

        /// <summary>
        /// Yeni silah eklemek icin tek yapilacak sey: WeaponKind'a bir deger,
        /// WeaponBase'den turetilen bir sinif ve buraya bir satir.
        /// </summary>
        static WeaponBase CreateBehaviour(GameObject host, WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Projectile:  return host.AddComponent<ProjectileWeapon>();
                case WeaponKind.Orbit:       return host.AddComponent<OrbitWeapon>();
                case WeaponKind.Nova:        return host.AddComponent<NovaWeapon>();
                case WeaponKind.Chain:       return host.AddComponent<ChainWeapon>();
                case WeaponKind.Drone:       return host.AddComponent<DroneWeapon>();
                case WeaponKind.Beam:        return host.AddComponent<BeamWeapon>();
                case WeaponKind.Mine:        return host.AddComponent<MineWeapon>();
                case WeaponKind.Boomerang:   return host.AddComponent<BoomerangWeapon>();
                case WeaponKind.Singularity: return host.AddComponent<SingularityWeapon>();
                case WeaponKind.Resonance:   return host.AddComponent<ResonanceWeapon>();
                default: return null;
            }
        }

        void Update()
        {
            if (owner == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < weapons.Count; i++) weapons[i].Tick(dt);
        }
    }
}
