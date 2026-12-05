using System.Collections.Generic;
using UnityEngine;

namespace Akim.Audio
{
    /// <summary>
    /// SfxId -> ses dosyasi eslemesi. Bos birakilan kayitlar sessizce atlanir,
    /// yani ses dosyalari sonradan eklenebilir ve oyun bu sirada bozulmaz.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioBank", menuName = "AKIM/Ses Bankasi", order = 40)]
    public class AudioBank : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public SfxId id = SfxId.None;
            [Tooltip("Birden fazla klip varsa rastgele secilir — tekrar hissini kirar.")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Perde rastgeleligi. 0.1 = +-%10")]
            [Range(0f, 0.5f)] public float pitchJitter = 0.08f;
            [Tooltip("Ayni sesin ust uste binmesini engelleyen en kisa aralik.")]
            public float minInterval = 0.04f;
        }

        public List<Entry> entries = new List<Entry>();

        Dictionary<SfxId, Entry> lookup;

        public Entry Get(SfxId id)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<SfxId, Entry>(entries.Count);
                foreach (var e in entries)
                {
                    if (e != null && e.id != SfxId.None) lookup[e.id] = e;
                }
            }

            return lookup.TryGetValue(id, out var entry) ? entry : null;
        }

        void OnValidate()
        {
            lookup = null;   // editorde degisiklik olunca tabloyu tazele
        }
    }
}
