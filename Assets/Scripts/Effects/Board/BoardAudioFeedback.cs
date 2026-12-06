using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class BoardAudioFeedback : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float volume = .12f;
        [SerializeField] StationAudioSettings settings;
        public float Volume
        {
            get => settings != null ? settings.Volume : volume;
            set { if (settings != null) settings.Volume = value; else { volume = Mathf.Clamp01(value); ApplyVolume(volume); } }
        }
        public void Configure(StationAudioSettings preferences) { settings = preferences; }
        AudioSource source;
        AudioClip select;
        AudioClip swap;
        AudioClip wave;
        AudioClip spore;
        AudioClip reject;
        void Awake()
        {
            source = GetComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0;
            select = Tone("Cursor", 530, .055f, .15f); swap = Tone("Swap", 230, .18f, 1.5f);
            wave = Tone("Resonance", 660, .38f, .5f); spore = Tone("Bloom", 130, .28f, 2.1f); reject = Tone("Locked", 95, .12f, .3f);
        }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (settings != null) settings.VolumeChanged += ApplyVolume;
            ApplyVolume(Volume);
        }
        void ApplyVolume(float value) { if (source != null) source.volume = settings != null ? value * .2f : value; }
        AudioClip Tone(string clipName, float frequency, float seconds, float glide)
        {
            const int rate = 22050; int count = Mathf.CeilToInt(seconds * rate); var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate; float progress = t / seconds;
                float envelope = Mathf.Sin(Mathf.PI * progress) * Mathf.Exp(-progress * 4);
                samples[i] = (Mathf.Sin(2 * Mathf.PI * frequency * t * (1 + glide * progress)) + Mathf.Sin(2 * Mathf.PI * frequency * .5f * t) * .3f) * envelope * .5f;
            }
            var clip = AudioClip.Create(clipName, count, 1, rate, false); clip.SetData(samples, 0); return clip;
        }
        public void PlaySelection() { if (source != null) source.PlayOneShot(select, .5f); }
        public void PlayRejected() { if (source != null) source.PlayOneShot(reject); }
        public void Play(ResolutionFrame frame)
        {
            if (source == null) return;
            if (frame.Kind == FrameKind.Swap || frame.Kind == FrameKind.Squid || frame.Kind == FrameKind.Influx) source.PlayOneShot(swap);
            if (frame.Kind == FrameKind.SporeBurst) source.PlayOneShot(spore);
            if (frame.Kind == FrameKind.Wave) { source.pitch = 1 + Mathf.Min(frame.Chain - 1, 5) * .09f; source.PlayOneShot(wave); }
            else source.pitch = 1;
        }
        void OnDisable()
        {
            if (settings != null) settings.VolumeChanged -= ApplyVolume;
            if (source != null) source.Stop();
        }
        void OnDestroy()
        {
            if (select != null) Destroy(select); if (swap != null) Destroy(swap); if (wave != null) Destroy(wave); if (spore != null) Destroy(spore); if (reject != null) Destroy(reject);
        }
    }
}
