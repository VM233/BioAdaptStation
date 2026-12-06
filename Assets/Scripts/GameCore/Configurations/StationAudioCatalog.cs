using UnityEngine;

namespace BioAdaptStation.Content
{
    [CreateAssetMenu(menuName = "Bio Adapt Station/Audio Catalog")]
    public sealed class StationAudioCatalog : ScriptableObject
    {
        [SerializeField] AudioClip home;
        [SerializeField] AudioClip story;
        [SerializeField] AudioClip earlyLevels;
        [SerializeField] AudioClip lateLevels;
        [SerializeField] AudioClip tutorialOpen;
        public AudioClip TutorialOpen => tutorialOpen;

        public void Configure(AudioClip homeMusic, AudioClip storyMusic, AudioClip firstLevels, AudioClip finalLevels, AudioClip tutorial)
        {
            home = homeMusic; story = storyMusic; earlyLevels = firstLevels; lateLevels = finalLevels; tutorialOpen = tutorial;
        }

        public AudioClip MusicFor(StationMusicContext context)
        {
            switch (context)
            {
                case StationMusicContext.Home: return home;
                case StationMusicContext.Story: return story;
                case StationMusicContext.EarlyLevels: return earlyLevels;
                case StationMusicContext.LateLevels: return lateLevels;
                default: return null;
            }
        }
    }
}
