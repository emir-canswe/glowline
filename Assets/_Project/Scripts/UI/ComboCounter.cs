using Akim.Audio;
using Akim.Core;
using Akim.Pickups;
using Akim.Utils;
using TMPro;
using UnityEngine;

namespace Akim.UI
{
    /// <summary>
    /// KOMBO SAYACI — art arda öldürmeler.
    ///
    /// Her öldürme pencereyi tazeler (window sn). Sayı büyüdükçe yazı büyür,
    /// rengi kademelenir ve her öldürmede perdesi biraz daha yükselen bir "tık"
    /// çalar: oyuncu ritmi kulağıyla hisseder. Her <see cref="rewardEvery"/>
    /// komboda ödül: ekrandaki bütün kristaller oyuncuya çekilir (MIKNATIS DALGASI)
    /// ve araçtan bir ışık halkası yayılır. Pencere dolunca sayaç söner.
    /// </summary>
    public class ComboCounter : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform root;
        public TextMeshProUGUI countLabel;
        public TextMeshProUGUI captionLabel;
        public UnityEngine.UI.Image timerFill;

        public float window = 2.4f;
        public int showFrom = 5;
        public int rewardEvery = 50;

        int count;
        float timer;
        float punch;
        int nextReward;

        static readonly Color[] Tiers =
        {
            new Color(0.75f, 0.92f, 1f),      // 5+
            new Color(0.18f, 0.90f, 1f),      // 25+
            new Color(0.49f, 1f, 0.70f),      // 50+
            new Color(1f, 0.77f, 0.28f),      // 100+
            new Color(1f, 0.31f, 0.85f)       // 200+
        };

        public int Count => count;

        void OnEnable() => GameEvents.EnemyKilled += OnKill;
        void OnDisable() => GameEvents.EnemyKilled -= OnKill;

        void Start()
        {
            if (group != null) group.alpha = 0f;
            nextReward = rewardEvery;
        }

        void OnKill(Vector2 pos, int xp, int gold)
        {
            count++;
            timer = window;
            punch = 1f;

            if (count >= showFrom)
            {
                // perde 1.0 -> ~1.8, cok yuksek kombolarda sabitlenir
                float pitch = 1f + Mathf.Min(count, 80) * 0.01f;
                AudioManager.TriggerPitched(SfxId.ComboTick, 0.32f, pitch);
            }

            if (count >= nextReward)
            {
                nextReward += rewardEvery;
                Reward();
            }

            Refresh();
        }

        void Reward()
        {
            Services.Get<PickupManager>()?.AttractAll();
            AudioManager.Trigger(SfxId.ComboReward);
            GameEvents.RaiseNotice(Loc.F("x{0} KOMBO", count), Loc.T("Mıknatıs dalgası: bütün kristaller sana geliyor"),
                                   Tiers[Mathf.Min(Tiers.Length - 1, TierOf(count))]);

            var player = Services.Get<Player.PlayerController>();
            var config = Services.Get<GameManager>()?.Config;
            var pools = Services.Get<Pooling.PoolRegistry>();
            if (player != null && config != null && config.levelPulsePrefab != null && pools != null)
            {
                var go = pools.Spawn(config.levelPulsePrefab, player.Position);
                go?.GetComponent<Feel.OneShotEffect>()?.Play(new Color(1f, 0.77f, 0.28f, 0.65f), 1.15f);
            }
            Services.Get<Feel.CameraShake>()?.Shake(0.3f, 0.25f);
        }

        static int TierOf(int n) => n >= 200 ? 4 : n >= 100 ? 3 : n >= 50 ? 2 : n >= 25 ? 1 : 0;

        void Refresh()
        {
            if (countLabel == null) return;
            countLabel.text = $"x{count}";
            var c = Tiers[TierOf(count)];
            countLabel.color = c;
            if (timerFill != null) timerFill.color = new Color(c.r, c.g, c.b, 0.8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;   // duraklatmada akmasin
            if (count > 0)
            {
                timer -= dt;
                if (timer <= 0f)
                {
                    count = 0;
                    nextReward = rewardEvery;
                }
            }

            bool visible = count >= showFrom;
            if (group != null)
                group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * (visible ? 10f : 3f));

            punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 6f);
            if (root != null)
            {
                float grow = 1f + Mathf.Min(0.35f, count * 0.0025f);
                float s = grow * (1f + Tweener.Evaluate(punch, Ease.OutQuad) * 0.22f);
                root.localScale = new Vector3(s, s, 1f);
            }
            if (timerFill != null) timerFill.fillAmount = Mathf.Clamp01(timer / window);
        }
    }
}
