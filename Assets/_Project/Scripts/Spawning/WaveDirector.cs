using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Enemies;
using Akim.Player;
using Akim.Utils;
using UnityEngine;

namespace Akim.Spawning
{
    /// <summary>
    /// Zamana gore dusman dogurur. Doganlar kameranin hemen disindaki halkada belirir,
    /// boylece oyuncu "yoktan var oldu" hissi yasamaz.
    /// Zorluk GameConfig'teki egriden okunur; dalga tablosu da orada.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        GameConfig config;
        EnemyManager enemies;
        PlayerController player;
        Camera cam;

        readonly List<SpawnEntry> available = new List<SpawnEntry>(16);

        float spawnCarry;
        float elapsed;
        bool running;

        public float Elapsed => elapsed;
        public float Minutes => elapsed / 60f;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<WaveDirector>() == this) Services.Unregister<WaveDirector>();
        }

        LevelData level;
        float spawnRateMultiplier = 1f;
        float healthMultiplier = 1f;
        float damageMultiplier = 1f;

        public void Setup(GameConfig gameConfig)
        {
            config = gameConfig;

            // Sefer modunda seviye kendi tablosunu ve zorluk carpanlarini dayatir.
            var game = Services.Get<GameManager>();
            level = game != null && game.Mode == RunMode.Campaign ? game.Level : null;

            spawnRateMultiplier = 1f;
            healthMultiplier = 1f;
            damageMultiplier = 1f;

            if (level != null)
            {
                spawnRateMultiplier = level.spawnRateMultiplier;
                healthMultiplier = level.healthMultiplier;
                damageMultiplier = level.damageMultiplier;

                // SEL: cok daha fazla dusman ama her biri kirilgan
                if (level.Has(LevelModifier.Sel))
                {
                    spawnRateMultiplier *= 1.6f;
                    healthMultiplier *= 0.55f;
                }

                // FIRTINA: hizli ve kirilgan
                if (level.Has(LevelModifier.Firtina))
                {
                    healthMultiplier *= 0.7f;
                    damageMultiplier *= 1.15f;
                }
            }
            enemies = Services.Get<EnemyManager>();
            player = Services.Get<PlayerController>();
            cam = Camera.main;
            elapsed = 0f;
            spawnCarry = 0f;
            running = false;
            announced.Clear();
            featured = null;
            featuredUntil = 0f;
        }

        // --- ONE CIKAN TIP: her 30 saniyede bir tur sahneye agirlikli girer ---
        // Kullanici "her 30 sn farkli dusmanlar gelsin" dedi. Yeni acilan tip
        // ilk 30 sn boyunca one cikar ve ekranda "YENI TEHDIT" yazar; yeni tip
        // yoksa mevcutlardan biri 30 sn icin one cikar. Boylece dalga hep degisir.
        const float FeaturePeriod = 30f;
        const float FeatureWeight = 3f;
        readonly System.Collections.Generic.HashSet<EnemyData> announced = new System.Collections.Generic.HashSet<EnemyData>();
        SpawnEntry featured;
        float featuredUntil;

        void UpdateFeatured()
        {
            for (int i = 0; i < available.Count; i++)
            {
                var e = available[i];
                if (!announced.Add(e.enemy)) continue;
                if (elapsed < 2f) continue;   // acilistaki temel suru icin bildirim yok

                featured = e;
                featuredUntil = elapsed + FeaturePeriod;
                GameEvents.RaiseNotice(Loc.T("YENİ TEHDİT"), Loc.T(e.enemy.displayName) + "  ·  " + Loc.T(HintFor(e.enemy)),
                                       e.enemy.deathParticleColor);
                return;
            }

            if (elapsed < featuredUntil || available.Count < 2) return;
            featured = available[Random.Range(0, available.Count)];
            featuredUntil = elapsed + FeaturePeriod;
        }

        static string HintFor(EnemyData d)
        {
            switch (d.behaviour)
            {
                case EnemyBehaviour.Ranged:
                    return d.projectileCount > 1 ? "yelpaze ateşi, parlayınca kaç" : "uzaktan ateş eder, parlayınca kaç";
                case EnemyBehaviour.Dasher: return "atılır, yönünü değiştir";
                case EnemyBehaviour.Splitter: return "ölünce bölünür";
                case EnemyBehaviour.Leech: return "yapışır, hızlan";
                case EnemyBehaviour.Nest: return "yavru doğurur, önce onu vur";
                default: return d.moveSpeed > 3f ? "çok hızlı sürü" : (d.isElite ? "elit" : "sürü");
            }
        }

        public void Begin()
        {
            running = true;
        }

        public void Stop()
        {
            running = false;
        }

        void Update()
        {
            if (!running || config == null) return;
            if (enemies == null) enemies = Services.Get<EnemyManager>();
            if (player == null) player = Services.Get<PlayerController>();
            if (enemies == null || player == null) return;

            float dt = Time.deltaTime;
            elapsed += dt;

            float minutes = Minutes;
            enemies.SetDifficulty(config.EnemyHealthMultiplier(minutes) * healthMultiplier,
                                  config.EnemyDamageMultiplier(minutes) * damageMultiplier);

            float ringRadius = ComputeRingRadius();
            enemies.SetDespawnDistance(ringRadius * config.despawnDistanceMultiplier);

            if (enemies.AliveCount >= config.maxAliveEnemies) return;

            spawnCarry += config.SpawnRateAt(minutes) * spawnRateMultiplier * dt;
            int toSpawn = Mathf.FloorToInt(spawnCarry);
            if (toSpawn < 3) return;   // kume biriksin: kare basina 1 dusman suru olusturmaz
            spawnCarry -= toSpawn;

            // tek karede cok fazla dogurup tepe olusturma
            toSpawn = Mathf.Min(toSpawn, 12);

            BuildAvailable(minutes);
            if (available.Count == 0) return;
            UpdateFeatured();

            // SURU HALINDE: tek tek dagilan dusmanlar ekrana girer girmez oluyor,
            // ekran bos gorunuyordu. Ayni kenar noktasinda 3-5'lik kume dogar;
            // oyuncu "bir akin geliyor" diye okur.
            int i = 0;
            while (i < toSpawn)
            {
                Vector2 anchor = RandomEdgePoint();

                // kume tek tip: "bir ari surusu", "uc nisanci" gibi okunur
                var entry = PickEntry();
                bool swarm = entry?.enemy != null && entry.enemy.maxHealth <= 5f;
                bool heavy = entry?.enemy != null && (entry.enemy.behaviour == EnemyBehaviour.Ranged || entry.enemy.isElite);
                int pack = swarm ? Random.Range(5, 9) : heavy ? Random.Range(1, 3) : Random.Range(3, 6);
                pack = Mathf.Max(1, Mathf.Min(toSpawn - i, pack));

                for (int k = 0; k < pack; k++, i++)
                {
                    if (enemies.AliveCount >= config.maxAliveEnemies) return;
                    if (entry?.enemy == null) continue;
                    enemies.Spawn(entry.enemy, anchor + Random.insideUnitCircle * (swarm ? 1.2f : 0.9f));
                }
            }
        }

        /// <summary>
        /// Gorus DIKDORTGENININ hemen disinda rastgele bir nokta.
        ///
        /// Eskiden dusmanlar kose mesafesindeki bir CEMBERDE doguyordu. Dikey
        /// ekranda bu, yandan gelenlerin ekrana girmeden once 6-7 birim bosuna
        /// yurumesi demekti: ilk saniyeler bos geciyor, surunun nereden
        /// geldigi de okunmuyordu. Kenar boyunca dogunca her dusman 1-2
        /// saniyede sahneye girer ve baski her yonden esit gelir.
        /// </summary>
        Vector2 RandomEdgePoint()
        {
            if (cam == null) cam = Camera.main;

            float halfH = cam != null ? cam.orthographicSize : 7f;
            float halfW = cam != null ? halfH * cam.aspect : halfH * 0.56f;

            float margin = config.spawnRingPadding;          // birim cinsinden pay
            halfH += margin * Random.Range(1f, 1.5f);
            halfW += margin * Random.Range(1f, 1.5f);

            // Cevre uzunluguyla orantili secim: uzun kenardan daha cok dusman gelir.
            float roll = Random.value * (halfW + halfH);
            Vector2 local;

            if (roll < halfW)
            {
                // ust ya da alt kenar
                local = new Vector2(Random.Range(-halfW, halfW), Random.value < 0.5f ? halfH : -halfH);
            }
            else
            {
                // sol ya da sag kenar
                local = new Vector2(Random.value < 0.5f ? halfW : -halfW, Random.Range(-halfH, halfH));
            }

            Vector2 center = cam != null ? (Vector2)cam.transform.position : player.Position;
            return center + local;
        }

        float ComputeRingRadius()
        {
            if (cam == null) cam = Camera.main;
            float halfHeight = cam != null ? cam.orthographicSize : 7f;
            float halfWidth = cam != null ? halfHeight * cam.aspect : halfHeight * 0.56f;
            float corner = Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight);
            return corner * config.spawnRingPadding;
        }

        void BuildAvailable(float minutes)
        {
            available.Clear();

            // seviye kendi tablosunu verdiyse onu kullan
            var table = level != null && level.spawnTable != null && level.spawnTable.Count > 0
                ? level.spawnTable
                : config.spawnTable;

            for (int i = 0; i < table.Count; i++)
            {
                var e = table[i];
                if (e == null || e.enemy == null) continue;
                if (minutes < e.fromMinute) continue;
                if (e.untilMinute > 0f && minutes > e.untilMinute) continue;
                available.Add(e);
            }
        }

        float WeightOf(SpawnEntry e)
        {
            float w = Mathf.Max(0.01f, e.weight);
            return e == featured ? w * FeatureWeight + 2f : w;
        }

        SpawnEntry PickEntry()
        {
            float total = 0f;
            for (int i = 0; i < available.Count; i++) total += WeightOf(available[i]);
            if (total <= 0f) return null;

            float roll = Random.value * total;
            for (int i = 0; i < available.Count; i++)
            {
                roll -= WeightOf(available[i]);
                if (roll <= 0f) return available[i];
            }
            return available[available.Count - 1];
        }
    }
}
