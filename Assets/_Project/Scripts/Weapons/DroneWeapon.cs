using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Enemies;
using Akim.Utils;
using UnityEngine;

namespace Akim.Weapons
{
    /// <summary>
    /// DRON — oyuncunun etrafinda suzulen refakatciler.
    /// Onemli ayrim: her dron KENDI en yakin hedefini secer, oyuncununkini degil.
    /// Bu yuzden sureyi genise yayar ve oyuncunun goremedigi yonu kapatir.
    /// </summary>
    public class DroneWeapon : WeaponBase
    {
        class Drone
        {
            public Transform Transform;
            public float AngleOffset;
            public float Cooldown;
        }

        protected override bool UsesCooldown => false;   // her dronun kendi sayaci var

        readonly List<Drone> drones = new List<Drone>(6);

        Transform root;
        EnemyManager enemies;
        ProjectileManager projectiles;
        float orbitAngle;

        protected override void OnInit()
        {
            enemies = Services.Get<EnemyManager>();
            projectiles = Services.Get<ProjectileManager>();

            root = new GameObject("DroneRoot").transform;
            root.SetParent(Owner.transform, false);
            root.localPosition = Vector3.zero;
        }

        protected override void OnLevelChanged()
        {
            int wanted = Data.DroneCountAt(Level);

            while (drones.Count > wanted)
            {
                var last = drones[drones.Count - 1];
                if (last.Transform != null) Object.Destroy(last.Transform.gameObject);
                drones.RemoveAt(drones.Count - 1);
            }

            while (drones.Count < wanted)
            {
                GameObject go;
                if (Data.dronePrefab != null)
                {
                    go = Object.Instantiate(Data.dronePrefab, root);
                }
                else
                {
                    go = new GameObject("Drone");
                    go.transform.SetParent(root, false);
                    go.AddComponent<SpriteRenderer>();
                }

                drones.Add(new Drone
                {
                    Transform = go.transform,
                    AngleOffset = 0f,
                    Cooldown = Random.Range(0f, 0.3f)
                });
            }

            for (int i = 0; i < drones.Count; i++)
                drones[i].AngleOffset = 360f / drones.Count * i;
        }

        protected override void OnTick(float dt)
        {
            if (root == null) return;
            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (projectiles == null) projectiles = Services.Get<ProjectileManager>();

            orbitAngle += Data.droneOrbitSpeed * dt;
            if (orbitAngle > 360f) orbitAngle -= 360f;

            float radius = Data.droneOrbitRadius * Mathf.Max(0.6f, Stats.Get(Stat.Area));
            float interval = Data.CooldownAt(Level) / Mathf.Max(0.1f, Stats.Get(Stat.FireRate));
            float range = CurrentRange;

            for (int i = 0; i < drones.Count; i++)
            {
                var drone = drones[i];
                if (drone.Transform == null) continue;

                // konumlandir
                Vector2 offset = Mathx.Rotate(Vector2.up, orbitAngle + drone.AngleOffset) * radius;
                drone.Transform.localPosition = offset;

                if (enemies == null || projectiles == null) continue;

                Vector2 dronePos = drone.Transform.position;
                var target = enemies.FindNearest(dronePos, range);

                // hedefe bak
                if (target != null)
                {
                    Vector2 look = (target.Position - dronePos).normalized;
                    drone.Transform.rotation = Mathx.RotationFor(look);
                }

                drone.Cooldown -= dt;
                if (drone.Cooldown > 0f || target == null) continue;

                drone.Cooldown = interval;

                Vector2 dir = (target.Position - dronePos).normalized;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;

                var info = DamageMath.Roll(CurrentDamage, Stats, dronePos, dir * 1.6f);
                projectiles.Fire(Data.projectilePrefab, dronePos, dir,
                    Data.projectileSpeed * Mathf.Max(0.3f, Stats.Get(Stat.ProjectileSpeed)),
                    info.Amount, info.Crit, Data.projectileLife,
                    Data.PierceAt(Level) + Stats.GetInt(Stat.Pierce),
                    Data.projectileSize * Mathf.Max(0.4f, Stats.Get(Stat.Area)));
            }
        }

        public override void Cleanup()
        {
            if (root != null) Object.Destroy(root.gameObject);
            drones.Clear();
        }
    }
}
