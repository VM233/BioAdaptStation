using System.Collections;
using System.Collections.Generic;
using System.IO;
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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BioAdaptStation.Tests
{
    public sealed class ResultFlowTests
    {
        GameController game;
        TemporaryResultPanel panel;
        readonly List<Object> assets = new List<Object>();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Campaign"); panel = game.GetComponent<TemporaryResultPanel>();
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            game.GetComponent<StationScreenFlow>().StartGame(false);
            Assert.That(panel, Is.Not.Null); Assert.That(panel.IsVisible, Is.False);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (game != null) game.gameObject.SetActive(false);
            foreach (var asset in assets) Object.Destroy(asset);
            assets.Clear(); yield return null;
        }

        [UnityTest]
        public IEnumerator VictoryWaitsForTheResultButtonBeforeAdvancing()
        {
            ConfigureWinningLevels(); int endings = 0; game.LevelEnded += _ => endings++;
            yield return Win(); yield return new WaitForSecondsRealtime(.6f);
            Assert.That(panel.IsVisible, Is.True); Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1));
            Assert.That(game.BoardView.GetComponentsInChildren<Text>(true), Is.Empty); Capture("result-victory");
            ClickResult(); yield return null;
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(panel.IsVisible, Is.False);
            yield return new WaitForSecondsRealtime(.5f); Assert.That(endings, Is.EqualTo(1)); Capture("result-next-level");
        }

        [UnityTest]
        public IEnumerator LossOffersRetryWithoutSkippingTheLevel()
        {
            ConfigureLevel(new[] { "111", "111", "111" }, new[] { "P S T", "C T S", "S S T" });
            Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True); yield return Settled();
            for (int i = 0; i < 3; i++) { Assert.That(game.TrySwap(new CellPosition(2, 1), new CellPosition(2, 2)), Is.True); yield return Settled(); }
            Assert.That(game.Snapshot.Status, Is.EqualTo(SessionStatus.Lost)); Assert.That(game.NextLevel(), Is.False);
            yield return new WaitForSecondsRealtime(.4f); Assert.That(panel.IsVisible, Is.True); Capture("result-loss");
            ClickResult(); yield return null;
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1)); Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.Snapshot.Status, Is.EqualTo(SessionStatus.Playing)); Assert.That(panel.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator FinalVictoryOpensTheEndingThenReturnsHome()
        {
            ConfigureWinningLevels(); game.StartLevel(2); yield return Win(); yield return new WaitForSecondsRealtime(.4f);
            Assert.That(game.NextLevel(), Is.False); Assert.That(panel.IsVisible, Is.True); ClickResult(); yield return null;
            Assert.That(game.GetComponent<StationScreenFlow>().IsCinematicVisible, Is.True);
            Assert.That(game.IsPaused, Is.True);
            yield return new WaitForSecondsRealtime(.36f);
            game.GetComponentInChildren<StationIllustrationSequence>().Advance();
            Assert.That(game.GetComponent<StationScreenFlow>().IsHomeVisible, Is.True);
        }

        [UnityTest]
        public IEnumerator RestartAndManualSwitchRemoveStaleResults()
        {
            ConfigureWinningLevels(); yield return Win(); game.RestartLevel(); yield return new WaitForSecondsRealtime(.4f);
            Assert.That(panel.IsVisible, Is.False); ClickResult(false); Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1)); Assert.That(game.Snapshot.Moves, Is.Zero);
            yield return Win(); game.StartLevel(2); yield return new WaitForSecondsRealtime(.4f);
            Assert.That(panel.IsVisible, Is.False); ClickResult(false); Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(game.Snapshot.Moves, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ReenabledModuleRestoresResultsAndOneButtonAction()
        {
            ConfigureWinningLevels(); int starts = 0; game.SnapshotChanged += snapshot => { if (snapshot.LevelNumber == 2 && snapshot.Moves == 0) starts++; };
            yield return Win(); game.gameObject.SetActive(false); yield return null; game.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(.4f); Assert.That(panel.IsVisible, Is.True);
            ClickResult(); yield return null; Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(starts, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator WinningCallbackCanSwitchLevelWithoutAnOldPanel()
        {
            ConfigureWinningLevels(); game.LevelEnded += _ => game.StartLevel(2);
            Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True); yield return Settled(); yield return new WaitForSecondsRealtime(.4f);
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(panel.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator PausedVictoryCannotAdvanceFromTheResultButton()
        {
            ConfigureWinningLevels(); yield return Win(); yield return new WaitForSecondsRealtime(.4f); game.SetPaused(true); yield return null;
            Assert.That(panel.ActionButton.interactable, Is.False); ClickResult(false); Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1));
            game.SetPaused(false); yield return null; ClickResult(); yield return null; Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ResultClickReleasesKeyboardFocusForTheNextBoard()
        {
            ConfigureWinningLevels(); yield return Win(); yield return new WaitForSecondsRealtime(.4f);
            EventSystem.current.SetSelectedGameObject(panel.ActionButton.gameObject); ClickResult(); yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Null);
            var keyboard = Keyboard.current; Assert.That(keyboard, Is.Not.Null); var before = game.SelectionDirection;
            using (StateEvent.From(keyboard, out var press)) { keyboard.spaceKey.WriteValueIntoEvent(1f, press); InputSystem.QueueEvent(press); }
            InputSystem.Update();
            using (StateEvent.From(keyboard, out var release)) { keyboard.spaceKey.WriteValueIntoEvent(0f, release); InputSystem.QueueEvent(release); }
            InputSystem.Update();
            Assert.That(game.SelectionDirection, Is.Not.EqualTo(before)); Assert.That(game.Snapshot.Moves, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ResultHidePreservesFocusMovedToAnotherUiDuringDisable()
        {
            ConfigureWinningLevels(); yield return Win(); yield return new WaitForSecondsRealtime(.4f);
            var external = new GameObject("External UI", typeof(RectTransform), typeof(Button));
            try
            {
                var redirect = panel.ActionButton.gameObject.AddComponent<ResultFocusRedirect>(); redirect.Target = external;
                EventSystem.current.SetSelectedGameObject(panel.ActionButton.gameObject); ClickResult(); yield return null;
                Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(external));
            }
            finally { Object.Destroy(external); }
        }

        [UnityTest]
        public IEnumerator BoardAndOrganismsKeepMovingAtIdleAndFreezeOnPause()
        {
            game.StartLevel(5); yield return new WaitForSecondsRealtime(.3f);
            var board = (RectTransform)game.BoardView.transform; var beforeBoard = board.anchoredPosition;
            var views = game.BoardView.GetComponentsInChildren<PieceView>(); var positions = new Vector3[views.Length]; var scales = new Vector3[views.Length];
            for (int i = 0; i < views.Length; i++) { positions[i] = views[i].transform.localPosition; scales[i] = views[i].transform.localScale; }
            Capture("board-idle-before"); yield return new WaitForSecondsRealtime(.55f); Capture("board-idle-after");
            bool moved = false, breathed = false;
            for (int i = 0; i < views.Length; i++)
            {
                moved |= Vector3.Distance(positions[i], views[i].transform.localPosition) > .1f;
                breathed |= Vector3.Distance(scales[i], views[i].transform.localScale) > .02f;
            }
            Assert.That(moved, Is.True); Assert.That(breathed, Is.True); Assert.That(Vector2.Distance(beforeBoard, board.anchoredPosition), Is.GreaterThan(.1f));
            game.SetPaused(true); var frozenBoard = board.anchoredPosition; var frozenPosition = views[0].transform.localPosition; var frozenScale = views[0].transform.localScale;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(board.anchoredPosition, Is.EqualTo(frozenBoard)); Assert.That(views[0].transform.localPosition, Is.EqualTo(frozenPosition)); Assert.That(views[0].transform.localScale, Is.EqualTo(frozenScale));
            game.SetPaused(false); yield return new WaitForSecondsRealtime(.25f); Assert.That(board.anchoredPosition, Is.Not.EqualTo(frozenBoard));
            Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.BoardView.GetComponentsInChildren<Text>(true), Is.Empty);
        }

        void ConfigureWinningLevels()
        {
            ConfigureLevel(new[] { "1111", "1111", "1111", "1111" }, new[] { "F F F S", "A A A A", "A A A A", "A A A A" }, 2);
        }

        void ConfigureLevel(string[] mask, string[] board, int count = 1)
        {
            var levels = new LevelAsset[count];
            for (int i = 0; i < count; i++) { levels[i] = ScriptableObject.CreateInstance<LevelAsset>(); levels[i].Configure(i + 1, "", "", mask, board, false); assets.Add(levels[i]); }
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>(); catalog.Configure(levels); assets.Add(catalog);
            game.Configure(catalog, game.BoardView, game.GetComponent<BoardAudioFeedback>()); game.StartLevel(1);
        }

        IEnumerator Win()
        {
            Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True); yield return Settled();
            Assert.That(game.Snapshot.Status, Is.EqualTo(SessionStatus.Won));
        }

        IEnumerator Settled()
        {
            float limit = Time.realtimeSinceStartup + 12;
            while (game.IsBusy && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(game.IsBusy, Is.False); yield return null;
        }

        void ClickResult(bool requireRaycast = true)
        {
            Canvas.ForceUpdateCanvases(); var button = panel.ActionButton;
            var data = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(Camera.main, button.transform.position) };
            if (requireRaycast)
            {
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
                Assert.That(button.interactable, Is.True); Assert.That(hits.Count, Is.GreaterThan(0)); Assert.That(hits[0].gameObject, Is.EqualTo(button.gameObject));
                ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
                Assert.That(button.GetComponent<ElasticButtonFeedback>().Visual.localScale.y, Is.LessThan(.8f)); AcceptanceCapture.Save("result-button-pressed");
                ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
            }
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        static void Capture(string name)
        {
            Canvas.ForceUpdateCanvases(); var camera = Camera.main; var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var target = new RenderTexture(1920, 1080, 24); var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); image.Apply();
                Directory.CreateDirectory("Logs/BioAdaptAcceptance"); File.WriteAllBytes("Logs/BioAdaptAcceptance/" + name + ".png", image.EncodeToPNG());
            }
            finally { camera.targetTexture = oldTarget; RenderTexture.active = oldActive; target.Release(); Object.Destroy(target); Object.Destroy(image); }
        }
    }

    public sealed class ResultFocusRedirect : MonoBehaviour
    {
        public GameObject Target;
        void OnDisable()
        {
            if (Target != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(Target);
        }
    }
}
