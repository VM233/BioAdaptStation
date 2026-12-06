using System;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    [DefaultExecutionOrder(-1100)]
    public sealed class StationAudioSettings : MonoBehaviour
    {
        public const string VolumeKey = "BioAdaptStation.Settings.SfxVolume";
        [SerializeField, Range(0, 1)] float volume = .65f;
        public event Action<float> VolumeChanged;
        public float Volume
        {
            get => volume;
            set
            {
                float next = Mathf.Clamp01(value);
                if (Mathf.Approximately(volume, next)) return;
                volume = next; VolumeChanged?.Invoke(volume);
            }
        }

        void Awake() { if (Application.isPlaying) Volume = PlayerPrefs.GetFloat(VolumeKey, volume); }
        public void SaveVolume(float value)
        {
            Volume = value; PlayerPrefs.SetFloat(VolumeKey, volume); PlayerPrefs.Save();
        }
    }
}
