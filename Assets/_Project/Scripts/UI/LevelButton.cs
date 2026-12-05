using Akim.Core;
using System;
using Akim.Data;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Sefer haritasinda tek bir seviye karesi.
    ///
    /// Kare kucuk oldugu icin uzerinde SADECE numara, yildizlar ve (varsa) boss
    /// isareti var; seviyenin adi ve kural kirici ozelligi haritanin altindaki
    /// ipucu satirinda yaziyor. Kucuk kareye uzun metin sigdirmaya calismak
    /// ikisini de okunmaz yapiyordu.
    ///
    /// Kilitli seviyeler GIZLENMEZ, solgun gosterilir: oyuncu ne kadar yol
    /// kaldigini ve sirada ne oldugunu gorebilmeli.
    /// </summary>
    public class LevelButton : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image border;
        public TextMeshProUGUI numberLabel;
        [Tooltip("Istege bagli; kare gorunumde kullanilmiyor.")]
        public TextMeshProUGUI nameLabel;
        public Image[] stars;
        public Sprite starOnSprite;
        public Sprite starOffSprite;
        public GameObject lockedOverlay;
        public GameObject bossMark;

        [Header("Renkler")]
        public Color unlockedFill = new Color(0.07f, 0.10f, 0.17f, 0.98f);
        public Color clearedFill = new Color(0.10f, 0.14f, 0.10f, 0.98f);
        public Color lockedFill = new Color(0.04f, 0.05f, 0.08f, 0.9f);
        public Color clearedBorder = new Color(1f, 0.77f, 0.28f);
        public Color currentBorder = new Color(0.49f, 1f, 0.70f);
        public Color lockedBorder = new Color(1f, 1f, 1f, 0.08f);
        public Color bossBorder = new Color(1f, 0.42f, 0f);
        public Color starOn = new Color(1f, 0.77f, 0.28f);
        public Color starOff = new Color(1f, 1f, 1f, 0.14f);

        LevelData data;
        Action<LevelData> onClick;

        void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(HandleClick);
        }

        public void Bind(LevelData level, int starCount, bool unlocked, bool isNext, Action<LevelData> callback)
        {
            data = level;
            onClick = callback;

            if (level == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            bool cleared = starCount > 0;
            bool isBoss = level.boss != null;

            if (numberLabel != null)
            {
                numberLabel.text = level.indexInRegion.ToString();
                numberLabel.color = unlocked
                    ? (cleared ? new Color(1f, 0.90f, 0.70f) : new Color(0.92f, 0.97f, 1f))
                    : new Color(0.40f, 0.46f, 0.56f);
            }

            if (nameLabel != null) nameLabel.text = Loc.T(level.displayName);

            if (background != null)
                background.color = !unlocked ? lockedFill : (cleared ? clearedFill : unlockedFill);

            if (border != null)
            {
                // Boss karesi her zaman kendini belli eder, kilitliyken bile:
                // oyuncu bolgenin nerede bittigini bir bakista gormeli.
                border.color = !unlocked ? (isBoss ? new Color(1f, 0.42f, 0f, 0.35f) : lockedBorder)
                             : cleared ? clearedBorder
                             : isNext ? currentBorder
                             : isBoss ? bossBorder
                             : lockedBorder;
            }

            if (lockedOverlay != null) lockedOverlay.SetActive(!unlocked);
            if (bossMark != null) bossMark.SetActive(isBoss);
            if (button != null) button.interactable = unlocked;

            if (stars != null)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (stars[i] == null) continue;

                    bool earned = i < starCount;
                    stars[i].gameObject.SetActive(unlocked);

                    var sprite = earned ? starOnSprite : starOffSprite;
                    if (sprite != null)
                    {
                        stars[i].sprite = sprite;
                        stars[i].color = Color.white;
                    }
                    else
                    {
                        stars[i].color = earned ? starOn : starOff;
                    }
                }
            }

            // sirada olan seviye hafifce nabiz atar: "buradasin"
            if (isNext) Tweener.PunchScale(transform, 1.08f, 1f, 0.55f);
            else transform.localScale = Vector3.one;
        }

        void HandleClick()
        {
            if (data == null) return;
            onClick?.Invoke(data);
        }
    }
}
