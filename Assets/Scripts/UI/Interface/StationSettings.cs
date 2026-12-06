using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationSettings : MonoBehaviour
    {
        public const string VolumeKey = StationAudioSettings.VolumeKey;
        [SerializeField] StationAudioSettings audioSettings;
        [SerializeField] Slider volume;
        [SerializeField] Toggle fullscreen;
        public Slider VolumeSlider => volume;
        public Toggle FullscreenToggle => fullscreen;

        public void Configure(StationAudioSettings audio, Slider volumeSlider, Toggle fullscreenToggle)
        {
            audioSettings = audio; volume = volumeSlider; fullscreen = fullscreenToggle;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            volume.SetValueWithoutNotify(audioSettings.Volume);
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
            audioSettings.SaveVolume(value);
        }

        void SetFullscreen(bool value)
        {
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
    }
}
