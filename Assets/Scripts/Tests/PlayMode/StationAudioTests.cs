using System.Collections;
using System.Linq;
using BioAdaptStation.Content;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BioAdaptStation.Tests
{
    public sealed class StationAudioTests
    {
        GameController game;
        StationScreenFlow screens;
        StationMusicPlayer music;
        StationAudioSettings settings;
        StationAudioDirector director;
        AudioSource[] musicChannels;
        AudioSource tutorial;
        bool hadVolume;
        float savedVolume;
        float originalTimeScale;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            hadVolume = PlayerPrefs.HasKey(StationAudioSettings.VolumeKey); savedVolume = PlayerPrefs.GetFloat(StationAudioSettings.VolumeKey);
            originalTimeScale = Time.timeScale;
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>(); screens = game.GetComponent<StationScreenFlow>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Audio");
            game.GetComponent<CampaignProgress>().Clear(); game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            music = game.GetComponentInChildren<StationMusicPlayer>(); director = music.GetComponent<StationAudioDirector>();
            settings = music.GetComponent<StationAudioSettings>(); settings.Volume = .7f;
            musicChannels = music.GetComponentsInChildren<AudioSource>().Where(channel => channel.loop).ToArray();
            tutorial = music.transform.Find("Tutorial Cue").GetComponent<AudioSource>();
            Assert.That(musicChannels.Length, Is.EqualTo(2));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = originalTimeScale;
            if (hadVolume) PlayerPrefs.SetFloat(StationAudioSettings.VolumeKey, savedVolume); else PlayerPrefs.DeleteKey(StationAudioSettings.VolumeKey);
            PlayerPrefs.Save();
            if (game != null) { game.GetComponent<CampaignProgress>().Clear(); game.gameObject.SetActive(false); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MusicFollowsHomeStoryAndLevelGroupsWithoutRestartingWithinAGroup()
        {
            yield return MusicIs(StationMusicContext.Home, "Home");
            screens.StartGame(); yield return MusicIs(StationMusicContext.Story, "Story");
            screens.StartGame(false); yield return MusicIs(StationMusicContext.EarlyLevels, "Levels 01-05");
            var early = musicChannels.Single(source => source.isPlaying); int before = early.timeSamples;
            game.StartLevel(5); yield return new WaitForSecondsRealtime(.3f);
            Assert.That(music.CurrentClip.name, Is.EqualTo("Levels 01-05")); Assert.That(early.timeSamples, Is.GreaterThan(before));
            game.StartLevel(6); yield return MusicIs(StationMusicContext.LateLevels, "Levels 06-09");
            var late = musicChannels.Single(source => source.isPlaying); before = late.timeSamples;
            game.StartLevel(9); yield return new WaitForSecondsRealtime(.3f);
            Assert.That(late.timeSamples, Is.GreaterThan(before));
            screens.TogglePause(); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(music.CurrentClip, Is.EqualTo(late.clip)); Assert.That(late.isPlaying, Is.True);
            screens.ShowHome(); yield return MusicIs(StationMusicContext.Home, "Home");
        }

        [UnityTest]
        public IEnumerator TutorialSoundsOncePerOpeningAndVolumeControlsEveryLiveChannel()
        {
            screens.StartGame(false); yield return MusicIs(StationMusicContext.EarlyLevels, "Levels 01-05");
            screens.OpenTutorial(); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(tutorial.isPlaying, Is.True); Assert.That(tutorial.clip.name, Is.EqualTo("Tutorial Open"));
            yield return new WaitForSecondsRealtime(1.4f);
            game.GetComponentInChildren<StationTutorial>().NextPage(); yield return new WaitForSecondsRealtime(.6f);
            Assert.That(tutorial.isPlaying, Is.False, "Changing tutorial pages must not replay the opening cue.");
            screens.CloseModal(); yield return null; screens.OpenTutorial(); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(tutorial.isPlaying, Is.True);
            var slider = game.GetComponent<StationSettings>().VolumeSlider;
            slider.value = 0;
            var channels = game.GetComponentsInChildren<AudioSource>(); Assert.That(channels.Length, Is.EqualTo(4));
            foreach (var source in channels) Assert.That(source.volume, Is.Zero, source.name);
            Assert.That(game.GetComponent<BoardAudioFeedback>().Volume, Is.Zero);
            slider.value = .37f;
            Assert.That(PlayerPrefs.GetFloat(StationAudioSettings.VolumeKey), Is.EqualTo(.37f).Within(.001f));
            Assert.That(musicChannels.Single(source => source.isPlaying).volume, Is.EqualTo(.37f * .65f).Within(.001f));
            Assert.That(tutorial.volume, Is.EqualTo(.37f * .85f).Within(.001f));
            Assert.That(game.GetComponent<AudioSource>().volume, Is.EqualTo(.37f * .2f).Within(.001f));
        }

        [UnityTest]
        public IEnumerator CrossfadesUseUnscaledTimeAndDisablingTheModuleStopsAllChannels()
        {
            Time.timeScale = 0;
            yield return MusicIs(StationMusicContext.Home, "Home");
            screens.StartGame(); yield return null; screens.ShowHome(); yield return null; screens.StartGame(false);
            yield return MusicIs(StationMusicContext.EarlyLevels, "Levels 01-05");
            screens.OpenTutorial(); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(tutorial.isPlaying, Is.True);
            var channels = game.GetComponentsInChildren<AudioSource>(); game.gameObject.SetActive(false);
            foreach (var source in channels) Assert.That(source.isPlaying, Is.False, source.name);
            game.gameObject.SetActive(true); yield return MusicIs(StationMusicContext.EarlyLevels, "Levels 01-05");
            Assert.That(musicChannels.Count(source => source.isPlaying), Is.EqualTo(1));
        }

        IEnumerator MusicIs(StationMusicContext context, string clip)
        {
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(director.Context, Is.EqualTo(context)); Assert.That(music.CurrentClip.name, Is.EqualTo(clip));
            Assert.That(music.IsTransitioning, Is.False); Assert.That(musicChannels.Count(source => source.isPlaying), Is.EqualTo(1));
            var active = musicChannels.Single(source => source.isPlaying);
            Assert.That(active.clip, Is.EqualTo(music.CurrentClip)); Assert.That(active.timeSamples, Is.GreaterThan(0));
            Assert.That(active.volume, Is.GreaterThan(0));
        }
    }
}
