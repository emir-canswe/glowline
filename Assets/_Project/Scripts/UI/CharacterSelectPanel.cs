using System.Collections.Generic;
using Akim.Core;
using Akim.Data;
using Akim.Meta;
using Akim.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Akim.UI
{
    /// <summary>
    /// Karakter secimi. Kilitli karakterler gorunur ama solgun ve fiyatiyla gosterilir:
    /// oyuncu neyi hedefledigini bilsin, kilit bir sir olmasin.
    /// </summary>
    public class CharacterSelectPanel : MonoBehaviour
    {
        [System.Serializable]
        public class Slot
        {
            public Button button;
            public Image portrait;
            public Image frame;
            public TextMeshProUGUI nameLabel;
            public TextMeshProUGUI taglineLabel;
            public TextMeshProUGUI costLabel;
            public GameObject lockedOverlay;
        }

        [Header("Veri")]
        public GameConfig config;

        [Header("Slotlar")]
        public List<Slot> slots = new List<Slot>();

        [Header("Renkler")]
        public Color selectedFrame = new Color(0.49f, 1f, 0.70f);
        public Color normalFrame = new Color(1f, 1f, 1f, 0.18f);
        public Color lockedTint = new Color(0.4f, 0.45f, 0.55f, 0.75f);

        MetaProgression meta;

        void Start()
        {
            meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;
            Bind();
        }

        void OnEnable()
        {
            if (meta != null) Refresh();
        }

        void Bind()
        {
            if (config == null) return;

            for (int i = 0; i < slots.Count; i++)
            {
                int index = i;
                var slot = slots[i];
                if (slot?.button == null) continue;

                slot.button.onClick.AddListener(() => OnSlotClicked(index));
            }

            Refresh();
        }

        void OnSlotClicked(int index)
        {
            if (config == null || index >= config.characters.Count) return;

            var character = config.characters[index];
            if (character == null) return;

            if (meta != null && !meta.IsUnlocked(character))
            {
                // kilitliyse once satin alinir
                if (meta.UnlockCharacter(character))
                {
                    Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.Evolution);
                    MainMenuController.SelectedCharacterId = character.id;
                }
                else
                {
                    // parasi yetmedi: slotu salla, sessizce reddetme
                    if (slots[index].frame != null)
                        Tweener.PunchScale(slots[index].frame.transform, 1.06f, 1f, 0.22f);
                    Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiBack);
                }

                Refresh();
                return;
            }

            MainMenuController.SelectedCharacterId = character.id;
            Akim.Audio.AudioManager.Trigger(Akim.Audio.SfxId.UiTap);
            Refresh();
        }

        public void Refresh()
        {
            if (config == null) return;
            if (meta == null) meta = Services.Get<MetaProgression>() ?? MetaProgression.Instance;

            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null) continue;

                bool hasCharacter = i < config.characters.Count && config.characters[i] != null;
                if (slot.button != null) slot.button.gameObject.SetActive(hasCharacter);
                if (!hasCharacter) continue;

                var character = config.characters[i];
                bool unlocked = meta == null || meta.IsUnlocked(character);
                bool selected = character.id == MainMenuController.SelectedCharacterId;

                if (slot.portrait != null)
                {
                    slot.portrait.sprite = character.craftSprite;
                    slot.portrait.color = unlocked ? Color.white : lockedTint;
                    slot.portrait.preserveAspect = true;
                }

                if (slot.nameLabel != null)
                {
                    slot.nameLabel.text = Loc.T(character.displayName);
                    slot.nameLabel.color = unlocked ? Color.white : lockedTint;
                }

                // Kilitli aracin tanitimi da yazilir: oyuncu NE satin aldigini
                // bilmeden 2500 altin harcamaz.
                if (slot.taglineLabel != null)
                {
                    slot.taglineLabel.text = Loc.T(character.tagline);
                    slot.taglineLabel.color = unlocked
                        ? new Color(0.70f, 0.80f, 0.90f, 0.75f)
                        : new Color(0.45f, 0.52f, 0.62f, 0.75f);
                }

                if (slot.costLabel != null)
                {
                    slot.costLabel.gameObject.SetActive(!unlocked);
                    slot.costLabel.text = character.goldCost + " " + Loc.T("ALTIN");
                }

                if (slot.lockedOverlay != null)
                    slot.lockedOverlay.SetActive(!unlocked);

                if (slot.frame != null)
                    slot.frame.color = selected && unlocked ? selectedFrame : normalFrame;
            }
        }
    }
}
