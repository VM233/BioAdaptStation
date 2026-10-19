using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationSettings : MonoBehaviour
    {
        public const string VolumeKey = "BioAdaptStation.Settings.SfxVolume";
        [SerializeField] BoardAudioFeedback audioFeedback;
        [SerializeField] Slider volume;
        [SerializeField] Toggle fullscreen;
        public Slider VolumeSlider => volume;
        public Toggle FullscreenToggle => fullscreen;

        public void Configure(BoardAudioFeedback audio, Slider volumeSlider, Toggle fullscreenToggle)
        {
            audioFeedback = audio; volume = volumeSlider; fullscreen = fullscreenToggle;
        }

        void Awake()
        {
            if (!Application.isPlaying) return;
            audioFeedback.Volume = PlayerPrefs.GetFloat(VolumeKey, audioFeedback.Volume);
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            volume.SetValueWithoutNotify(audioFeedback.Volume);
            fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            volume.onValueChanged.AddListener(SetVolume);
            fullscreen.onValueChanged.AddListener(SetFullscreen);
        }

        void OnDisable()
        {
            volume.onValueChanged.RemoveListener(SetVolume);
            fullscreen.onValueChanged.RemoveListener(SetFullscreen);
        }

        void SetVolume(float value)
        {
            audioFeedback.Volume = value;
            PlayerPrefs.SetFloat(VolumeKey, value);
            PlayerPrefs.Save();
        }

        void SetFullscreen(bool value)
        {
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
    }
}
