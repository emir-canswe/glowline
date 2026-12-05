using System.Collections.Generic;
using Akim.Core;
using UnityEngine;

namespace Akim.Audio
{
    /// <summary>
    /// Tek ses cikis noktasi. Oyun kodu yalnizca AudioManager.Play(SfxId) der.
    ///
    /// Tasarim karari: ses dosyasi OLMADAN da calisir. Klip bulunamazsa sessizce
    /// gecer, hata basmaz. Boylece butun tetikleme noktalari simdiden yerine konur
    /// ve ses eklendiginde tek satir kod degismez.
    ///
    /// AudioSource'lar havuzlu; her ses icin yeni nesne yaratilmaz.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Banka")]
        public AudioBank bank;

        [Header("Havuz")]
        [Tooltip("Ayni anda calabilecek en fazla ses.")]
        public int voiceCount = 16;
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Tooltip("Kapaliyken hicbir ses calmaz (ayarlar menusu icin).")]
        public bool muted;

        [Header("Muzik")]
        public AudioClip music;
        [Tooltip("Boss gelince bu parcaya gecilir (capraz gecis).")]
        public AudioClip bossMusic;
        public float crossfade = 1.6f;
        [Range(0f, 1f)] public float musicVolume = 0.42f;
        public float musicFadeIn = 1.5f;

        AudioSource musicSource;
        AudioSource bossSource;
        float musicFade;
        float normalWeight = 1f, bossWeight;
        bool bossActive;
        float duck = 1f;

        void OnEnable()
        {
            GameEvents.BossSpawned += OnBossSpawned;
            GameEvents.BossDefeated += OnBossDefeated;
            GameEvents.RunEnded += OnRunEnded;
        }

        void OnDisable()
        {
            GameEvents.BossSpawned -= OnBossSpawned;
            GameEvents.BossDefeated -= OnBossDefeated;
            GameEvents.RunEnded -= OnRunEnded;
        }

        void OnBossSpawned(string name, string subtitle)
        {
            if (bossSource == null) return;
            bossActive = true;
            if (!bossSource.isPlaying) { bossSource.time = 0f; bossSource.Play(); }
        }

        void OnBossDefeated(string name) => bossActive = false;

        // olumde muzik geri cekilir: sonuc ekrani "nefes alir"
        void OnRunEnded(float time, int kills, int gold, int level) { duck = 0.35f; bossActive = false; }

        readonly List<AudioSource> voices = new List<AudioSource>(16);
        readonly Dictionary<SfxId, float> lastPlayed = new Dictionary<SfxId, float>(32);

        int nextVoice;

        void Awake()
        {
            Services.Register(this);
            BuildVoices();
        }

        void Start()
        {
            // AYAR HATASI: sessiz/ses seviyesi yalnizca menude uygulaniyordu; oyun
            // sahnesinin kendi AudioManager'i kaydi hic okumuyordu. Burada oku.
            var meta = Akim.Meta.MetaProgression.Instance;
            if (meta != null && meta.Data != null)
            {
                muted = meta.Data.muted;
                masterVolume = Mathf.Clamp01(meta.Data.masterVolume);
            }

            // Bilgisayarda otomatik testler oyunu gercekten oynatiyor; sesi
            // kullanicinin kulakligina gitmesin.
            if (Application.isBatchMode) muted = true;

            if (music != null)
            {
                var go = new GameObject("Music");
                go.transform.SetParent(transform, false);
                musicSource = go.AddComponent<AudioSource>();
                musicSource.clip = music;
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
                musicSource.priority = 0;          // efekt seli muzigi asla kesmesin
                musicSource.volume = 0f;
                musicSource.Play();
            }

            if (bossMusic != null)
            {
                var go = new GameObject("BossMusic");
                go.transform.SetParent(transform, false);
                bossSource = go.AddComponent<AudioSource>();
                bossSource.clip = bossMusic;
                bossSource.loop = true;
                bossSource.playOnAwake = false;
                bossSource.spatialBlend = 0f;
                bossSource.priority = 0;
                bossSource.volume = 0f;
            }
        }

        void Update()
        {
            if (musicSource == null && bossSource == null) return;
            float udt = Time.unscaledDeltaTime;
            musicFade = Mathf.MoveTowards(musicFade, 1f, udt / Mathf.Max(0.01f, musicFadeIn));
            float step = udt / Mathf.Max(0.01f, crossfade);
            normalWeight = Mathf.MoveTowards(normalWeight, bossActive ? 0f : 1f, step);
            bossWeight = Mathf.MoveTowards(bossWeight, bossActive ? 1f : 0f, step);

            float vol = muted ? 0f : musicVolume * masterVolume * musicFade * duck;
            if (musicSource != null) musicSource.volume = vol * normalWeight;
            if (bossSource != null)
            {
                bossSource.volume = vol * bossWeight;
                if (bossWeight <= 0f && bossSource.isPlaying) bossSource.Stop();
            }
            // oyun durunca (timeScale 0) muzik kesilmesin: AudioSource zaten unscaled calar
        }

        void OnDestroy()
        {
            if (Services.Get<AudioManager>() == this) Services.Unregister<AudioManager>();
        }

        void BuildVoices()
        {
            for (int i = 0; i < voiceCount; i++)
            {
                var go = new GameObject($"Voice{i:00}");
                go.transform.SetParent(transform, false);

                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;      // 2D oyun: konumsal ses gereksiz karmasiklik
                source.rolloffMode = AudioRolloffMode.Linear;
                voices.Add(source);
            }
        }

        /// <summary>Oyun kodunun kullandigi tek cagri.</summary>
        public void Play(SfxId id, float volumeScale = 1f)
        {
            if (muted || id == SfxId.None || bank == null) return;

            var entry = bank.Get(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return;

            // ayni ses cok sik calmasin (yuzlerce mermi ayni karede ates ediyor)
            if (entry.minInterval > 0f &&
                lastPlayed.TryGetValue(id, out float last) &&
                Time.unscaledTime - last < entry.minInterval)
                return;

            lastPlayed[id] = Time.unscaledTime;

            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null) return;

            var voice = NextVoice();
            if (voice == null) return;

            voice.clip = clip;
            voice.volume = entry.volume * volumeScale * masterVolume;
            voice.pitch = 1f + Random.Range(-entry.pitchJitter, entry.pitchJitter);
            voice.Play();
        }

        AudioSource NextVoice()
        {
            if (voices.Count == 0) return null;

            // once bos olani ara
            for (int i = 0; i < voices.Count; i++)
            {
                int index = (nextVoice + i) % voices.Count;
                if (!voices[index].isPlaying)
                {
                    nextVoice = (index + 1) % voices.Count;
                    return voices[index];
                }
            }

            // hepsi mesgulse en eskisinin uzerine yaz
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Count;
            return voice;
        }

        public void SetMuted(bool value) => muted = value || Application.isBatchMode;
        public void SetMasterVolume(float value) => masterVolume = Mathf.Clamp01(value);

        /// <summary>Perdesi elle verilen ses (kombo tiki her olumde biraz yukselir).</summary>
        public void PlayPitched(SfxId id, float volumeScale, float pitch)
        {
            if (muted || bank == null) return;
            var entry = bank.Get(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return;
            if (entry.minInterval > 0f && lastPlayed.TryGetValue(id, out float last) &&
                Time.unscaledTime - last < entry.minInterval) return;
            lastPlayed[id] = Time.unscaledTime;

            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            var voice = NextVoice();
            if (clip == null || voice == null) return;
            voice.clip = clip;
            voice.volume = entry.volume * volumeScale * masterVolume;
            voice.pitch = pitch;
            voice.Play();
        }

        public static void TriggerPitched(SfxId id, float volumeScale, float pitch)
        {
            Services.Get<AudioManager>()?.PlayPitched(id, volumeScale, pitch);
        }

        /// <summary>Servis hazir degilse sessizce gecen kisa yol.</summary>
        public static void Trigger(SfxId id, float volumeScale = 1f)
        {
            Services.Get<AudioManager>()?.Play(id, volumeScale);
        }
    }
}
