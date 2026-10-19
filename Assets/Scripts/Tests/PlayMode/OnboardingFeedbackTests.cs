using System.Collections;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BioAdaptStation.Tests
{
    public sealed class OnboardingFeedbackTests
    {
        GameController game;
        StationScreenFlow screens;
        StationTutorial guide;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Campaign"); screens = game.GetComponent<StationScreenFlow>();
            guide = game.GetComponentInChildren<StationTutorial>(true);
        }
        [UnityTearDown]
        public IEnumerator Cleanup() { if (game != null) game.gameObject.SetActive(false); yield return null; }

        [UnityTest]
        public IEnumerator CampaignEntryShowsOnlyItsOwnGuideAndBlocksTheBoardUntilDismissed()
        {
            Assert.That(screens.IsHomeVisible, Is.True); Assert.That(screens.IsTutorialVisible, Is.False);
            screens.StartGame(false);
            Assert.That(screens.IsTutorialVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Movement)); Assert.That(guide.PageCount, Is.EqualTo(4));
            yield return new WaitForSecondsRealtime(.4f); AcceptanceCapture.Save("intro-basics");
            guide.NextPage(); Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Exchange));
            guide.NextPage(); Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Adaptation)); guide.NextPage();
            Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Mission)); guide.NextPage();
            Assert.That(game.IsPaused, Is.False); Assert.That(game.Snapshot.Moves, Is.Zero);
            var levels = new[] { 2, 3, 5, 7 };
            var topics = new[] { TutorialTopic.Squid, TutorialTopic.Family, TutorialTopic.Spore, TutorialTopic.Influx };
            for (int i = 0; i < levels.Length; i++)
            {
                game.StartLevel(levels[i]); yield return new WaitForSecondsRealtime(.4f); AcceptanceCapture.Save("intro-level-" + levels[i]);
                Assert.That(screens.IsTutorialVisible, Is.True); Assert.That(guide.CurrentTopic, Is.EqualTo(topics[i]));
                Assert.That(guide.PageCount, Is.EqualTo(1)); Assert.That(game.IsPaused, Is.True);
                Assert.That(game.ConfirmSwap(), Is.False); Assert.That(game.Snapshot.Moves, Is.Zero);
                guide.NextPage(); yield return null;
                Assert.That(screens.IsTutorialVisible, Is.False); Assert.That(game.IsPaused, Is.False);
                game.RestartLevel(); yield return null; Assert.That(screens.IsTutorialVisible, Is.False);
            }
            foreach (int level in new[] { 4, 6, 8, 9 }) { game.StartLevel(level); yield return null; Assert.That(screens.IsTutorialVisible, Is.False); }
            screens.OpenTutorial(); Assert.That(guide.PageCount, Is.EqualTo(8)); Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Movement));
            screens.CloseModal(); screens.ShowHome(); screens.StartGame(false);
            Assert.That(screens.IsTutorialVisible, Is.True); Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Movement));
        }

        [UnityTest]
        public IEnumerator DeferredGuideWaitsForSettingsAndSurvivesModuleDisable()
        {
            screens.StartGame(false); Dismiss(); screens.OpenSettings(); game.StartLevel(2); yield return null;
            Assert.That(screens.IsSettingsVisible, Is.True); Assert.That(screens.IsTutorialVisible, Is.False);
            screens.CloseModal(); yield return null;
            Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Squid)); Assert.That(game.IsPaused, Is.True);
            game.gameObject.SetActive(false); yield return null; game.gameObject.SetActive(true); yield return null;
            Assert.That(screens.IsTutorialVisible, Is.True); Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Squid));
            guide.NextPage(); Assert.That(screens.IsTutorialVisible, Is.False); Assert.That(game.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator ReentrantLevelSwitchCannotShowThePreviousLevelsGuide()
        {
            screens.StartGame(false); Dismiss(); var onboarding = game.GetComponent<StationOnboarding>(); onboarding.enabled = false;
            System.Action<SessionSnapshot> switchLevel = snapshot => { if (snapshot.LevelNumber == 2) game.StartLevel(3); };
            game.SnapshotChanged += switchLevel;
            try
            {
                onboarding.enabled = true; game.StartLevel(2); yield return null;
                Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(3)); Assert.That(guide.CurrentTopic, Is.EqualTo(TutorialTopic.Family));
                Assert.That(screens.IsTutorialVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            }
            finally { game.SnapshotChanged -= switchLevel; }
        }

        [UnityTest]
        public IEnumerator HomePromptPulsesWhileTheGameIsPausedAndTelevisionRunsAtTwentyFourFps()
        {
            var canvas = game.GetComponentInChildren<Canvas>().transform;
            var prompt = canvas.Find("Station Interface/Home Screen/Start Prompt").GetComponent<Text>();
            float minimum = 1, maximum = 0, end = Time.realtimeSinceStartup + 1.5f; bool capturedBright = false, capturedDim = false;
            while (Time.realtimeSinceStartup < end)
            {
                minimum = Mathf.Min(minimum, prompt.color.a); maximum = Mathf.Max(maximum, prompt.color.a);
                if (!capturedBright && prompt.color.a > .95f) { AcceptanceCapture.Save("home-bright"); capturedBright = true; }
                if (!capturedDim && prompt.color.a < .3f) { AcceptanceCapture.Save("home-dim"); capturedDim = true; }
                yield return null;
            }
            Assert.That(game.IsPaused, Is.True); Assert.That(maximum - minimum, Is.GreaterThan(.65f));
            screens.StartGame(false); Dismiss(); var player = game.GetComponentInChildren<SpriteSequencePlayer>();
            Assert.That(player.FramesPerSecond, Is.EqualTo(24));
            int changes = 0, frame = player.FrameIndex; end = Time.realtimeSinceStartup + .55f;
            while (Time.realtimeSinceStartup < end) { yield return null; if (player.FrameIndex != frame) changes++; frame = player.FrameIndex; }
            Assert.That(changes, Is.GreaterThan(8));
            game.SetPaused(true); frame = player.FrameIndex; yield return new WaitForSecondsRealtime(.2f); Assert.That(player.FrameIndex, Is.EqualTo(frame));
        }

        [UnityTest]
        public IEnumerator ButtonsCompressImmediatelyAndReboundIncludingTextAndResultButtons()
        {
            screens.StartGame(false); Dismiss();
            foreach (var button in game.GetComponentsInChildren<Button>(true))
            {
                Assert.That(button.GetComponent<ElasticButtonFeedback>(), Is.Not.Null, button.name);
                Assert.That(button.GetComponent<ElasticButtonFeedback>().Visual, Is.Not.Null, button.name);
            }
            var canvas = game.GetComponentInChildren<Canvas>().transform;
            var icon = canvas.Find("Station Interface/Toolbar/Settings").GetComponent<Button>();
            yield return PressAndRelease(icon);
            screens.TogglePause(); yield return new WaitForSecondsRealtime(.3f);
            var text = canvas.Find("Station Interface/Pause Screen/Panel/Continue").GetComponent<Button>();
            yield return PressAndRelease(text);
            text.interactable = false; var rect = text.GetComponent<ElasticButtonFeedback>().Visual; var resting = rect.localScale;
            ExecuteEvents.Execute(text.gameObject, Pointer(), ExecuteEvents.pointerDownHandler);
            Assert.That(rect.localScale, Is.EqualTo(resting));
        }

        IEnumerator PressAndRelease(Button button)
        {
            var hit = (RectTransform)button.transform; var hitPosition = hit.anchoredPosition;
            var rect = button.GetComponent<ElasticButtonFeedback>().Visual; var position = rect.anchoredPosition; var data = Pointer();
            Canvas.ForceUpdateCanvases(); data.position = RectTransformUtility.WorldToScreenPoint(Camera.main, hit.TransformPoint(new Vector3(hit.rect.xMax - 2, hit.rect.yMax - 2)));
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
            Assert.That(rect.localScale.y, Is.LessThan(.8f)); Assert.That(rect.anchoredPosition.y, Is.LessThan(position.y - 5));
            Assert.That(hit.anchoredPosition, Is.EqualTo(hitPosition)); Assert.That(hit.localScale, Is.EqualTo(Vector3.one));
            var hits = new System.Collections.Generic.List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0)); Assert.That(hits[0].gameObject, Is.EqualTo(button.gameObject));
            AcceptanceCapture.Save("button-pressed-" + button.name);
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
            float maximum = 0, end = Time.realtimeSinceStartup + .35f;
            while (Time.realtimeSinceStartup < end) { maximum = Mathf.Max(maximum, rect.localScale.y); yield return null; }
            Assert.That(maximum, Is.GreaterThan(1.04f));
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerExitHandler); yield return new WaitForSecondsRealtime(.5f);
            Assert.That(rect.localScale.y, Is.EqualTo(1).Within(.015f)); Assert.That(rect.anchoredPosition.y, Is.EqualTo(position.y).Within(.1f));
        }
        static PointerEventData Pointer() => new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left };
        void Dismiss() { while (screens.IsTutorialVisible) guide.NextPage(); }
    }
}
