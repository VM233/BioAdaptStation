using System.Collections;
using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BioAdaptStation.Tests
{
    public sealed class OpeningStoryTimingTests
    {
        GameController game;
        StationScreenFlow screens;
        StationIllustrationSequence opening;
        Keyboard keyboard;
        Keyboard originalKeyboard;
        float originalTimeScale;
        readonly List<InputDevice> disabled = new List<InputDevice>();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            originalTimeScale = Time.timeScale;
            originalKeyboard = Keyboard.current;
            foreach (var device in InputSystem.devices) if (device is Keyboard && device.enabled) disabled.Add(device);
            foreach (var device in disabled) InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>("OpeningTimingTest"); keyboard.MakeCurrent();
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>(); screens = game.GetComponent<StationScreenFlow>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.OpeningTiming");
            game.GetComponent<CampaignProgress>().Clear();
            foreach (var sequence in game.GetComponentsInChildren<StationIllustrationSequence>(true))
                if (sequence.name == "Opening Story") opening = sequence;
            Assert.That(opening, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = originalTimeScale;
            if (game != null) { game.GetComponent<CampaignProgress>().Clear(); game.gameObject.SetActive(false); }
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            foreach (var device in disabled) InputSystem.EnableDevice(device);
            disabled.Clear();
            if (originalKeyboard != null) originalKeyboard.MakeCurrent();
            yield return null;
        }

        [UnityTest]
        public IEnumerator EarlyAndHeldKeysAreIgnoredAndFreshKeysAdvanceEachPage()
        {
            screens.StartGame();
            Assert.That(opening.transform.Find("Illustration Canvas/Next Illustration").gameObject.activeSelf, Is.False);
            yield return SetKeys(Key.A);
            Assert.That(opening.PageIndex, Is.Zero);
            yield return new WaitForSecondsRealtime(1.6f);
            Assert.That(opening.PageIndex, Is.Zero, "Holding an early key must not become a skip later.");
            yield return SetKeys(); yield return SetKeys(Key.A);
            Assert.That(opening.PageIndex, Is.EqualTo(1));
            opening.Advance(); opening.Back();
            Assert.That(opening.PageIndex, Is.EqualTo(1));
            yield return SetKeys(); yield return SetKeys(Key.Space);
            Assert.That(opening.PageIndex, Is.EqualTo(1), "The second page needs its own lock.");
            yield return SetKeys(); yield return new WaitForSecondsRealtime(1.6f);
            yield return SetKeys(Key.Escape);
            Assert.That(opening.PageIndex, Is.EqualTo(2));
            Assert.That(screens.IsPauseVisible, Is.False);
            yield return SetKeys(); yield return SetKeys(Key.Space);
            Assert.That(opening.PageIndex, Is.EqualTo(2), "The third page needs its own lock.");
            yield return SetKeys(); yield return new WaitForSecondsRealtime(1.6f);
            yield return SetKeys(Key.Enter);
            AssertTutorialWithoutMoves();
        }

        [UnityTest]
        public IEnumerator EveryPageAutomaticallyAdvancesAtThreeUnscaledSeconds()
        {
            Time.timeScale = 0;
            int completed = 0; opening.Completed += () => completed++;
            screens.StartGame();
            for (int page = 0; page < 3; page++)
            {
                float began = Time.unscaledTime;
                yield return new WaitForSecondsRealtime(2.75f);
                Assert.That(opening.gameObject.activeInHierarchy, Is.True);
                Assert.That(opening.PageIndex, Is.EqualTo(page));
                while (opening.gameObject.activeInHierarchy && opening.PageIndex == page && Time.unscaledTime - began < 4) yield return null;
                Assert.That(Time.unscaledTime - began, Is.InRange(2.95f, 3.6f));
            }
            yield return null;
            AssertTutorialWithoutMoves();
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(completed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator NewGameRestartsTheComicAndItsSkipLock()
        {
            screens.StartGame(); yield return new WaitForSecondsRealtime(1.6f);
            yield return SetKeys(Key.A); Assert.That(opening.PageIndex, Is.EqualTo(1));
            yield return SetKeys(); yield return new WaitForSecondsRealtime(1.6f);
            screens.ShowHome(); screens.StartGame();
            yield return SetKeys(Key.A);
            Assert.That(opening.PageIndex, Is.Zero);
            Assert.That(screens.IsCinematicVisible, Is.True);
            Assert.That(game.Snapshot.Moves, Is.Zero);
        }

        [UnityTest]
        public IEnumerator LastPageSkipDoesNotAlsoOpenThePauseMenu()
        {
            screens.StartGame();
            for (int page = 0; page < 2; page++)
            {
                yield return new WaitForSecondsRealtime(1.6f); opening.Advance();
            }
            yield return new WaitForSecondsRealtime(1.6f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); InputSystem.Update();
            opening.Advance();
            typeof(StationScreenFlow).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(screens, null);
            yield return null; yield return null;
            Assert.That(screens.IsPauseVisible, Is.False);
            AssertTutorialWithoutMoves();
        }

        [UnityTest]
        public IEnumerator EndingRemainsManualAfterThreeSeconds()
        {
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            screens.StartGame(false);
            StationIllustrationSequence ending = null;
            foreach (var sequence in game.GetComponentsInChildren<StationIllustrationSequence>(true))
                if (sequence.name == "Ending Screen") ending = sequence;
            Assert.That(ending, Is.Not.Null); ending.Play();
            Assert.That(ending.transform.Find("Illustration Canvas/Next Illustration").gameObject.activeSelf, Is.True);
            yield return new WaitForSecondsRealtime(3.2f);
            Assert.That(ending.gameObject.activeInHierarchy, Is.True);
            yield return SetKeys(Key.Enter);
            Assert.That(screens.IsHomeVisible, Is.True);
            Assert.That(ending.gameObject.activeSelf, Is.False);
        }

        IEnumerator SetKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            yield return null; yield return null;
        }

        void AssertTutorialWithoutMoves()
        {
            Assert.That(screens.IsCinematicVisible, Is.False);
            Assert.That(screens.IsTutorialVisible, Is.True);
            Assert.That(game.GetComponentInChildren<StationTutorial>().CurrentTopic, Is.EqualTo(TutorialTopic.Movement));
            Assert.That(game.IsPaused, Is.True);
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1));
            Assert.That(game.Snapshot.Moves, Is.Zero);
        }
    }
}
