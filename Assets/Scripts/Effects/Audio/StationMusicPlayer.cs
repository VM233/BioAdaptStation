using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class StationMusicPlayer : MonoBehaviour
    {
        [SerializeField] StationAudioSettings settings;
        [SerializeField] AudioSource first;
        [SerializeField] AudioSource second;
        [SerializeField, Min(.05f)] float fadeSeconds = .65f;
        [SerializeField, Range(0, 1)] float gain = .65f;
        float firstWeight;
        float secondWeight;
        float firstStart;
        float secondStart;
        float firstTarget;
        float secondTarget;
        float transition = 1;
        public AudioClip CurrentClip { get; private set; }
        public bool IsTransitioning => transition < 1;

        public void Configure(StationAudioSettings preferences, AudioSource channelOne, AudioSource channelTwo)
        {
            settings = preferences; first = channelOne; second = channelTwo;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            settings.VolumeChanged += ApplyVolume; ApplyVolume(settings.Volume);
        }

        public void Play(AudioClip clip)
        {
            if (CurrentClip == clip) return;
            AudioSource target = null;
            if (clip != null)
            {
                if (first.clip == clip && first.isPlaying) target = first;
                else if (second.clip == clip && second.isPlaying) target = second;
                else
                {
                    target = firstWeight <= secondWeight ? first : second;
                    target.Stop(); target.clip = clip; target.volume = 0; target.Play();
                }
            }
            CurrentClip = clip;
            firstStart = firstWeight; secondStart = secondWeight;
            firstTarget = target == first ? 1 : 0; secondTarget = target == second ? 1 : 0; transition = 0;
        }

        void Update()
        {
            if (transition >= 1) return;
            transition = Mathf.Min(1, transition + Time.unscaledDeltaTime / fadeSeconds);
            float blend = Mathf.SmoothStep(0, 1, transition);
            firstWeight = Mathf.Lerp(firstStart, firstTarget, blend);
            secondWeight = Mathf.Lerp(secondStart, secondTarget, blend);
            ApplyVolume(settings.Volume);
            if (transition < 1) return;
            if (firstTarget == 0) first.Stop();
            if (secondTarget == 0) second.Stop();
        }

        void ApplyVolume(float volume)
        {
            first.volume = firstWeight * volume * gain; second.volume = secondWeight * volume * gain;
        }

        void OnDisable()
        {
            if (!Application.isPlaying) return;
            settings.VolumeChanged -= ApplyVolume;
            first.Stop(); second.Stop(); first.volume = second.volume = 0;
            firstWeight = secondWeight = firstStart = secondStart = firstTarget = secondTarget = 0;
            transition = 1; CurrentClip = null;
        }
    }
}
