using Akim.Audio;
using System.Collections.Generic;
using Akim.Combat;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using Akim.Pooling;
using Akim.Progression;
using UnityEngine;

namespace Akim.Pickups
{
    /// <summary>
    /// Yerdeki butun kristal/altin/can nesnelerini tek dongude surer ve toplanmalarini isler.
    /// </summary>
    public class PickupManager : MonoBehaviour
    {
        readonly List<Pickup> active = new List<Pickup>(512);

        /// <summary>
        /// Yerde ayni anda durabilecek kristal/altin sayisi. Uzun kosuda toplanmayan
        /// kristaller binlerce nesneye ulasip telefonu kasip kapatiyordu; sinirin
        /// ustunde yeni nesne dogmaz, degeri en yakin mevcut kristale eklenir.
        /// </summary>
        public const int MaxXpOnGround = 220;
        public const int MaxGoldOnGround = 60;

        readonly int[] kindCounts = new int[4];

        GameConfig config;
        PlayerController player;
        PoolRegistry pools;
        XpSystem xp;
        GameManager game;

        public int ActiveCount => active.Count;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<PickupManager>() == this) Services.Unregister<PickupManager>();
        }

        void Start()
        {
            game = Services.Get<GameManager>();
            config = game?.Config;
            player = Services.Get<PlayerController>();
            pools = Services.Get<PoolRegistry>();
            xp = Services.Get<XpSystem>();
        }

        public int CountOf(PickupKind kind) => kindCounts[(int)kind];

        public void Register(Pickup pickup)
        {
            // Contains her kayitta listeyi bastan tariyordu (O(n)); bayrak yeterli.
            if (pickup == null || pickup.Registered) return;
            pickup.Registered = true;
            active.Add(pickup);
            kindCounts[(int)pickup.Kind]++;
        }

        void Unregister(int index)
        {
            var p = active[index];
            int last = active.Count - 1;
            active[index] = active[last];
            active.RemoveAt(last);
            if (p == null) return;
            p.Registered = false;
            kindCounts[(int)p.Kind] = Mathf.Max(0, kindCounts[(int)p.Kind] - 1);
        }

        /// <summary>
        /// Odul birakir. Kristal/altin sinirdaysa yeni nesne dogurmak yerine degeri
        /// en yakin (henuz cekilmeyen) ayni turdeki nesneye ekler.
        /// </summary>
        public Pickup Drop(GameObject prefab, PickupKind kind, Vector2 pos, int amount)
        {
            if (prefab == null) return null;

            int cap = kind == PickupKind.Xp ? MaxXpOnGround : kind == PickupKind.Gold ? MaxGoldOnGround : int.MaxValue;
            if (kindCounts[(int)kind] >= cap)
            {
                // Yakinda bir kristal varsa ona ekle.
                var target = NearestOfKind(kind, pos, out float sqr);
                if (target != null && sqr <= MergeRadius * MergeRadius)
                {
                    target.AddAmount(amount);
                    return target;
                }

                // Yoksa oyuncuya EN UZAK kristali topla, degerini burada dogacak
                // yeniye aktar. (Eskiden deger uzaktaki bir kristale gidiyor,
                // oyuncu oraya hic donmezse XP fiilen kayboluyordu.)
                int far = FarthestIndexOfKind(kind);
                if (far >= 0)
                {
                    var old = active[far];
                    amount += old.Amount;
                    Unregister(far);
                    if (pools == null) pools = Services.Get<PoolRegistry>();
                    pools?.Despawn(old.gameObject);
                }
            }

            if (pools == null) pools = Services.Get<PoolRegistry>();
            var go = pools != null ? pools.Spawn(prefab, pos) : null;
            var pickup = go != null ? go.GetComponent<Pickup>() : null;
            pickup?.Setup(kind, amount);
            return pickup;
        }

        const float MergeRadius = 4f;

        int FarthestIndexOfKind(PickupKind kind)
        {
            if (player == null) player = Services.Get<PlayerController>();
            Vector2 from = player != null ? player.Position : Vector2.zero;
            int best = -1;
            float bestSqr = -1f;
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i];
                if (p == null || !p.IsActive || p.Attracted || p.Kind != kind) continue;
                float d = ((Vector2)p.transform.position - from).sqrMagnitude;
                if (d > bestSqr) { bestSqr = d; best = i; }
            }
            return best;
        }

        Pickup NearestOfKind(PickupKind kind, Vector2 pos, out float bestSqr)
        {
            Pickup best = null;
            bestSqr = float.MaxValue;
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i];
                if (p == null || !p.IsActive || p.Attracted || p.Kind != kind) continue;
                float d = ((Vector2)p.transform.position - pos).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = p; }
            }
            return best;
        }

        void Update()
        {
            if (player == null) player = Services.Get<PlayerController>();
            if (config == null) { game = Services.Get<GameManager>(); config = game?.Config; }
            if (player == null || config == null) return;

            float dt = Time.deltaTime;
            Vector2 playerPos = player.Position;
            float magnetRadius = player.Stats.Get(Stat.PickupRadius);
            float magnetSpeed = config.magnetSpeed;
            float collect = config.collectDistance;

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                if (p == null || !p.IsActive)
                {
                    Unregister(i);
                    continue;
                }

                if (!p.Tick(dt, playerPos, magnetRadius, magnetSpeed, collect))
                {
                    Collect(p);
                    Unregister(i);
                    pools?.Despawn(p.gameObject);
                }
            }
        }

        void Collect(Pickup pickup)
        {
            switch (pickup.Kind)
            {
                case PickupKind.Xp:
                    if (xp == null) xp = Services.Get<XpSystem>();
                    xp?.AddXp(pickup.Amount);
                    AudioManager.Trigger(SfxId.PickupXp, 0.5f);
                    break;

                case PickupKind.Gold:
                    if (game == null) game = Services.Get<GameManager>();
                    game?.AddGold(pickup.Amount);
                    AudioManager.Trigger(SfxId.PickupGold, 0.6f);
                    break;

                case PickupKind.Health:
                    player?.Health.Heal(pickup.Amount);
                    break;

                case PickupKind.Chest:
                    OpenChest();
                    break;
            }
        }

        /// <summary>
        /// Sandik: 1-3 bedava yukseltme. Asama 3'te slot-makinesi animasyonu gelecek;
        /// simdilik aninda uygulanip ekran sarsiliyor.
        /// </summary>
        void OpenChest()
        {
            var pool = Services.Get<UpgradePool>();
            if (pool == null) return;

            int count = Random.Range(1, 4);
            int granted = pool.GrantRandom(count);
            AudioManager.Trigger(SfxId.ChestOpen);

            if (granted > 0)
            {
                Services.Get<Feel.CameraShake>()?.Shake(0.4f, 0.3f);
                Services.Get<Feel.HitStop>()?.Stop(0.06f);
            }
        }

        /// <summary>Ekrandaki tum kristalleri oyuncuya ceker (sandik/kuyu odulu).</summary>
        public void AttractAll()
        {
            for (int i = 0; i < active.Count; i++) active[i]?.BeginAttraction();
        }

        public void ClearAll()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] == null) continue;
                active[i].Registered = false;
                pools?.Despawn(active[i].gameObject);
            }
            active.Clear();
            System.Array.Clear(kindCounts, 0, kindCounts.Length);
        }
    }
}
