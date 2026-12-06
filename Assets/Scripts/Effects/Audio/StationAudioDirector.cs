using BioAdaptStation.Content;
using BioAdaptStation.Runtime;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class StationAudioDirector : MonoBehaviour
    {
        [SerializeField] StationAudioCatalog catalog;
        [SerializeField] StationAudioSettings settings;
        [SerializeField] StationMusicPlayer music;
        [SerializeField] AudioSource tutorial;
        [SerializeField, Range(0, 1)] float tutorialGain = .85f;
        GameController game;
        StationScreenFlow screens;
        bool tutorialVisible;
        public StationMusicContext Context { get; private set; }

        public void Configure(StationAudioCatalog clips, StationAudioSettings preferences, StationMusicPlayer player, AudioSource tutorialChannel)
        {
            catalog = clips; settings = preferences; music = player; tutorial = tutorialChannel; tutorial.clip = clips.TutorialOpen;
        }
        public void Bind(GameController controller, StationScreenFlow flow) { game = controller; screens = flow; }
        void OnEnable()
        {
            if (!Application.isPlaying) return;
            settings.VolumeChanged += ApplyVolume; ApplyVolume(settings.Volume);
        }
        void LateUpdate()
        {
            if (game == null || screens == null) return;
            Context = screens.IsHomeVisible ? StationMusicContext.Home : screens.IsCinematicVisible ? StationMusicContext.Story
                : game.Snapshot != null && game.Snapshot.LevelNumber >= 6 ? StationMusicContext.LateLevels : StationMusicContext.EarlyLevels;
            music.Play(catalog.MusicFor(Context));
            if (screens.IsTutorialVisible && !tutorialVisible) tutorial.Play();
            tutorialVisible = screens.IsTutorialVisible;
        }
        void ApplyVolume(float volume) { tutorial.volume = volume * tutorialGain; }
        void OnDisable()
        {
            if (!Application.isPlaying) return;
            settings.VolumeChanged -= ApplyVolume; tutorial.Stop(); tutorialVisible = false;
        }
    }
}
