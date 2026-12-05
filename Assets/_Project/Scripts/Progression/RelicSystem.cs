using System.Collections.Generic;
using Akim.Audio;
using Akim.Core;
using Akim.Data;
using Akim.Player;
using Akim.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Akim.Progression
{
    /// <summary>
    /// KALINTILAR — kosu boyunca suren, bedeli olan gucler.
    ///
    /// Ne zaman: bolge boss'u dustugunde. Boss oldurmek zaten kosunun en buyuk
    /// ani; odulu "biraz daha hasar" olursa o an kuculur. Burada oyuncuya
    /// karakterini degistiren bir karar verilir.
    ///
    /// Secenekler: 2 kalinti + DOKUNMA. Ucuncu secenek bos bir nezaket degil;
    /// temiz kosu (hic kalinti almadan bitirmek) bilincli bir meydan okuma.
    ///
    /// Bu sinif kurallari bilir, gorseli bilmez: panel sadece ne secildigini soyler.
    /// </summary>
    public class RelicSystem : MonoBehaviour
    {
        [Tooltip("Boss basina kac secenek sunulur.")]
        public int offerCount = 2;
        public RelicPanel panel;

        readonly List<RelicData> owned = new List<RelicData>(8);
        readonly List<RelicData> drawBag = new List<RelicData>(16);
        readonly List<float> schedule = new List<float>(4);
        int nextOffer;

        GameManager game;
        PlayerController player;
        PlayerHealth health;
        Light2D playerLight;

        int killCounter;
        int healEveryKills;
        float healAmount;
        float drainPerSecond;
        float drainCarry;

        public IReadOnlyList<RelicData> Owned => owned;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<RelicSystem>() == this) Services.Unregister<RelicSystem>();
        }

        void OnEnable()
        {
            GameEvents.EnemyKilled += OnEnemyKilled;
        }

        void OnDisable()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
        }

        void Start()
        {
            game = Services.Get<GameManager>();
            if (panel != null) panel.Hide(true);
            BuildSchedule();
        }

        /// <summary>
        /// Kalinti ne zaman teklif edilir?
        ///
        /// Tek kural iki modda da gecerli olsun diye SURE uzerinden gidilir:
        /// Sefer'de seviyenin %45'inde bir kere, Sonsuz'da config'teki
        /// dakikalarda. Boss olumune baglamak Sefer'de ise yaramaz, cunku orada
        /// boss dustugu an seviye biter — odulu harcayacak oyun kalmaz.
        /// </summary>
        void BuildSchedule()
        {
            schedule.Clear();
            nextOffer = 0;

            if (game == null) return;

            if (game.Mode == RunMode.Campaign && game.Level != null)
            {
                schedule.Add(game.Level.duration * 0.45f);
                return;
            }

            var config = game.Config;
            if (config == null) return;

            for (int i = 0; i < config.relicOfferMinutes.Count; i++)
                schedule.Add(config.relicOfferMinutes[i] * 60f);

            schedule.Sort();
        }

        /// <summary>Oyuncu dogduktan sonra GameManager cagirir.</summary>
        public void Bind(PlayerController controller)
        {
            player = controller;
            health = controller != null ? controller.Health : null;
            playerLight = controller != null
                ? controller.GetComponentInChildren<Light2D>(true)
                : null;

            owned.Clear();
            killCounter = 0;
            healEveryKills = 0;
            healAmount = 0f;
            drainPerSecond = 0f;
            drainCarry = 0f;

            // Seviye verisi oyuncu dogdugunda kesinlesir; takvim burada tazelenir.
            BuildSchedule();
        }

        // ------------------------------------------------------------------
        // Teklif

        /// <summary>Zamani gelen teklifi acar. Seviye atlama paneli aciksa bekler.</summary>
        void TickSchedule()
        {
            if (game == null || nextOffer >= schedule.Count) return;
            if (game.State != GameState.Playing) return;
            if (game.ElapsedTime < schedule[nextOffer]) return;

            // Seviye atlama paneli aciksa State != Playing olur ve yukarida
            // zaten cikilir: iki panel ust uste binmez, teklif sadece gecikir.
            var choices = Draw(offerCount);
            nextOffer++;

            if (choices.Count == 0 || panel == null) return;

            game.SetLevelUpState(true);
            GameEvents.RaiseLevelUpPanelToggled(true);
            Time.timeScale = 0f;

            panel.Show(choices, OnChosen);
        }

        void OnChosen(RelicData relic)
        {
            if (relic != null) Take(relic);

            panel?.Hide(false);
            Time.timeScale = 1f;
            game?.SetLevelUpState(false);
            GameEvents.RaiseLevelUpPanelToggled(false);
        }

        /// <summary>Sahip olunmayanlardan rastgele secer; ayni kalinti iki kez gelmez.</summary>
        List<RelicData> Draw(int count)
        {
            var result = new List<RelicData>(count);
            var config = game != null ? game.Config : null;
            if (config == null || config.relics == null) return result;

            drawBag.Clear();
            for (int i = 0; i < config.relics.Count; i++)
            {
                var relic = config.relics[i];
                if (relic != null && !owned.Contains(relic)) drawBag.Add(relic);
            }

            for (int i = 0; i < count && drawBag.Count > 0; i++)
            {
                int index = Random.Range(0, drawBag.Count);
                result.Add(drawBag[index]);
                drawBag.RemoveAt(index);
            }

            return result;
        }

        // ------------------------------------------------------------------
        // Uygulama

        public void Take(RelicData relic)
        {
            if (relic == null || owned.Contains(relic)) return;
            owned.Add(relic);

            if (player != null)
            {
                for (int i = 0; i < relic.mods.Count; i++)
                {
                    var mod = relic.mods[i];
                    if (!Mathf.Approximately(mod.flat, 0f)) player.Stats.AddFlat(mod.stat, mod.flat);
                    if (!Mathf.Approximately(mod.mult, 0f)) player.Stats.AddMult(mod.stat, mod.mult);
                }
            }

            if (health != null)
            {
                if (!Mathf.Approximately(relic.damageTakenMultiplier, 1f))
                    health.damageTakenMultiplier *= relic.damageTakenMultiplier;

                if (relic.blockCharges > 0) health.blockCharges += relic.blockCharges;
                if (relic.disableRegen) health.regenDisabled = true;
            }

            if (playerLight != null && !Mathf.Approximately(relic.lightRadiusMultiplier, 1f))
            {
                playerLight.pointLightOuterRadius *= relic.lightRadiusMultiplier;
                playerLight.pointLightInnerRadius *= relic.lightRadiusMultiplier;
            }

            if (relic.healEveryKills > 0 && relic.healAmount > 0f)
            {
                healEveryKills = relic.healEveryKills;
                healAmount = relic.healAmount;
                killCounter = 0;
            }

            drainPerSecond += Mathf.Max(0f, relic.healthDrainPerSecond);

            AudioManager.Trigger(SfxId.RelicTaken);
            GameEvents.RaiseNotice(Loc.Upper(Loc.T(relic.displayName)), Loc.T(relic.boonText) + "  —  " + Loc.T(relic.costText), relic.tint);
            GameEvents.RaiseRelicTaken(relic);
        }

        // ------------------------------------------------------------------
        // Kosu ici etkiler

        void OnEnemyKilled(Vector2 position, int xp, int gold)
        {
            if (healEveryKills <= 0 || health == null || !health.IsAlive) return;

            killCounter++;
            if (killCounter < healEveryKills) return;

            killCounter = 0;
            health.Heal(healAmount);
        }

        void Update()
        {
            TickSchedule();

            if (drainPerSecond <= 0f || health == null || !health.IsAlive) return;
            if (game != null && game.State != GameState.Playing) return;

            // Sizinti tam sayi can olarak uygulanir: kesirli can hem HUD'da
            // hem de oyuncunun kafasinda gurultu yaratir.
            drainCarry += drainPerSecond * Time.deltaTime;
            if (drainCarry < 1f) return;

            int amount = Mathf.FloorToInt(drainCarry);
            drainCarry -= amount;
            health.Drain(amount);
        }
    }
}
