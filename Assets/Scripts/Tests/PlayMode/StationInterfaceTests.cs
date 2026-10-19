using System.Collections;
using System.Collections.Generic;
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
    public sealed class StationInterfaceTests
    {
        GameController game;
        StationScreenFlow screens;
        readonly List<Object> fixtures = new List<Object>();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Campaign"); screens = game.GetComponent<StationScreenFlow>();
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (game != null) game.gameObject.SetActive(false);
            foreach (var fixture in fixtures) Object.Destroy(fixture);
            fixtures.Clear(); yield return null;
        }

        [UnityTest]
        public IEnumerator HomeBlocksTheBoardAndTheVisibleStartSurfaceEntersLevelOne()
        {
            Assert.That(screens.IsHomeVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.False);
            Click("Home Screen/Start Game"); yield return null;
            Assert.That(screens.IsHomeVisible, Is.True);
            Assert.That(game.GetComponentInChildren<StationHomeMenu>().IsMenuVisible, Is.True);
            Click("Home Screen/Home Composition/Work Menu/New Work");
            Assert.That(screens.IsCinematicVisible, Is.True);
            var opening = game.GetComponentInChildren<StationIllustrationSequence>();
            for (int i = 0; i < 3; i++) { yield return new WaitForSecondsRealtime(1.55f); opening.Advance(); }
            yield return null;
            Assert.That(screens.IsHomeVisible, Is.False); Assert.That(game.IsPaused, Is.False);
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1)); Assert.That(game.Snapshot.Moves, Is.Zero);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Null);
        }

        [UnityTest]
        public IEnumerator SettingsAndTutorialRestoreThePauseStateTheyTemporarilyOwn()
        {
            screens.StartGame(false); Click("Toolbar/Settings"); yield return null;
            Assert.That(screens.IsSettingsVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            Click("Settings Screen/Panel/Close Settings"); yield return null;
            Assert.That(game.IsPaused, Is.False);
            Click("Toolbar/Pause"); yield return null;
            Assert.That(screens.IsPauseVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            screens.OpenTutorial(); yield return null;
            Assert.That(screens.IsPauseVisible, Is.False);
            screens.CloseModal(); yield return null;
            Assert.That(screens.IsPauseVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            Click("Pause Screen/Panel/Continue"); yield return null;
            Assert.That(game.IsPaused, Is.False); Assert.That(screens.IsPauseVisible, Is.False);
            game.SetPaused(true); screens.OpenSettings(); screens.CloseModal();
            Assert.That(game.IsPaused, Is.True);
        }

        [UnityTest]
        public IEnumerator AllTutorialPagesAreReachableAndTheLastActionReturnsToTheBoard()
        {
            screens.StartGame(false); Click("Toolbar/Tutorial"); yield return new WaitForSecondsRealtime(.3f);
            var tutorial = game.GetComponentInChildren<StationTutorial>(true);
            Assert.That(tutorial.PageIndex, Is.Zero);
            var order = new[] { TutorialTopic.Movement, TutorialTopic.Exchange, TutorialTopic.Adaptation, TutorialTopic.Mission,
                TutorialTopic.Squid, TutorialTopic.Family, TutorialTopic.Spore, TutorialTopic.Influx };
            for (int i = 0; i < tutorial.PageCount - 1; i++)
            {
                Click("Tutorial Screen/Panel/Next Page"); yield return null;
                Assert.That(tutorial.CurrentTopic, Is.EqualTo(order[i + 1])); Assert.That(game.IsPaused, Is.True);
            }
            Click("Tutorial Screen/Panel/Next Page"); yield return null;
            Assert.That(screens.IsTutorialVisible, Is.False); Assert.That(game.IsPaused, Is.False);
            Assert.That(game.Snapshot.Moves, Is.Zero);
        }

        [UnityTest]
        public IEnumerator DisablingTheScreenFlowHidesItsScreensAndRestoresThemWithPause()
        {
            screens.StartGame(false); screens.TogglePause(); yield return null;
            var root = game.GetComponentInChildren<Canvas>().transform.Find("Station Interface").gameObject;
            Assert.That(root.activeInHierarchy, Is.True); Assert.That(game.IsPaused, Is.True);
            screens.enabled = false; yield return null;
            Assert.That(root.activeInHierarchy, Is.False); Assert.That(game.IsPaused, Is.False);
            screens.enabled = true; yield return null;
            Assert.That(root.activeInHierarchy, Is.True); Assert.That(screens.IsPauseVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            screens.TogglePause(); Assert.That(game.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator InfluxPreviewShowsFiveRowsAndRefreshesAfterAColumnShift()
        {
            screens.StartGame(false); game.StartLevel(7); yield return null;
            var preview = game.GetComponent<StationInfluxPreview>();
            Assert.That(preview.VisiblePassengerCount, Is.EqualTo(40));
            for (int i = 0; i < 4; i++) { Assert.That(game.TrySwap(new CellPosition(0, 2), new CellPosition(0, 3)), Is.True); yield return Settled(); }
            int expected = 0;
            foreach (var row in game.Snapshot.WaitingRows) foreach (var piece in row) if (piece.Id != 0) expected++;
            Assert.That(game.Snapshot.ShiftCount, Is.EqualTo(1)); Assert.That(preview.VisiblePassengerCount, Is.EqualTo(expected));
            game.StartLevel(1); yield return null;
            Assert.That(game.GetComponentInChildren<Canvas>().transform.Find("Station Interface/Toolbar/Influx Preview").gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator VolumeSliderControlsTheRealAudioChannelAndSavesThePreference()
        {
            bool existed = PlayerPrefs.HasKey(StationSettings.VolumeKey); float stored = PlayerPrefs.GetFloat(StationSettings.VolumeKey);
            var audio = game.GetComponent<BoardAudioFeedback>(); float original = audio.Volume;
            try
            {
                screens.StartGame(false); screens.OpenSettings(); yield return null;
                game.GetComponent<StationSettings>().VolumeSlider.value = .37f;
                Assert.That(audio.Volume, Is.EqualTo(.37f).Within(.001f));
                Assert.That(PlayerPrefs.GetFloat(StationSettings.VolumeKey), Is.EqualTo(.37f).Within(.001f));
                screens.CloseModal(); screens.OpenSettings();
                Assert.That(game.GetComponent<StationSettings>().VolumeSlider.value, Is.EqualTo(.37f).Within(.001f));
            }
            finally
            {
                game.GetComponent<StationSettings>().VolumeSlider.SetValueWithoutNotify(original); audio.Volume = original;
                if (existed) PlayerPrefs.SetFloat(StationSettings.VolumeKey, stored); else PlayerPrefs.DeleteKey(StationSettings.VolumeKey);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator RestartAndHomeButtonsCancelAnActiveTurnAndResetTheNextSession()
        {
            screens.StartGame(false); game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1));
            screens.TogglePause(); yield return new WaitForSecondsRealtime(.2f);
            Click("Pause Screen/Panel/Restart Level"); yield return null;
            Assert.That(game.IsBusy, Is.False); Assert.That(game.IsPaused, Is.False); Assert.That(game.Snapshot.Moves, Is.Zero);
            screens.TogglePause(); yield return new WaitForSecondsRealtime(.3f); Click("Pause Screen/Panel/Return Home"); yield return null;
            Assert.That(screens.IsHomeVisible, Is.True); Assert.That(game.IsPaused, Is.True);
            Click("Home Screen/Home Composition/Work Menu/Resume Work"); yield return null;
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(1)); Assert.That(game.IsPaused, Is.False);
        }

        [UnityTest]
        public IEnumerator FamilyExpressionsFollowSeparationAndReunionAndBroadcastFreezesWithPause()
        {
            screens.StartGame(false);
            var level = ScriptableObject.CreateInstance<LevelAsset>(); var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            fixtures.Add(level); fixtures.Add(catalog);
            level.Configure(1, "", "", new[] { "111", "111", "111" }, new[] { "P C S", "S T S", "T S T" }, false);
            catalog.Configure(new[] { level }); game.Configure(catalog, game.BoardView, game.GetComponent<BoardAudioFeedback>()); game.StartLevel(1);
            var parent = FindArtwork(game.Snapshot.GetPiece(new CellPosition(0, 0)).Id);
            var child = FindArtwork(game.Snapshot.GetPiece(new CellPosition(0, 1)).Id);
            Assert.That(parent.BodySprite.name, Is.EqualTo("Parent Together"));
            game.TrySwap(new CellPosition(0, 1), new CellPosition(0, 2)); yield return Settled();
            Assert.That(child.BodySprite.name, Is.EqualTo("Child Separated")); Assert.That(parent.BodySprite.name, Is.EqualTo("Parent Separated"));
            game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)); yield return Settled();
            Assert.That(child.BodySprite.name, Is.EqualTo("Child Together")); Assert.That(parent.BodySprite.name, Is.EqualTo("Parent Together"));
            var player = game.GetComponentInChildren<SpriteSequencePlayer>(); Assert.That(player.FrameCount, Is.EqualTo(12));
            game.SetPaused(true); int frame = player.FrameIndex; var rotation = parent.transform.GetChild(1).localRotation;
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(player.FrameIndex, Is.EqualTo(frame)); Assert.That(parent.transform.GetChild(1).localRotation, Is.EqualTo(rotation));
            game.SetPaused(false); yield return new WaitForSecondsRealtime(.38f); Assert.That(player.FrameIndex, Is.Not.EqualTo(frame));
        }

        PassengerArtView FindArtwork(int id)
        {
            foreach (var piece in game.BoardView.GetComponentsInChildren<PieceView>()) if (piece.PieceId == id) return piece.GetComponentInChildren<PassengerArtView>();
            Assert.Fail("Missing passenger " + id); return null;
        }

        IEnumerator Settled()
        {
            float timeout = Time.realtimeSinceStartup + 10;
            while (game.IsBusy && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.That(game.IsBusy, Is.False); yield return null;
        }

        void Click(string path)
        {
            Canvas.ForceUpdateCanvases(); var button = game.GetComponentInChildren<Canvas>().transform.Find("Station Interface/" + path).GetComponent<Button>();
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(Camera.main, button.transform.position) };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            Assert.That(button.interactable, Is.True, path); Assert.That(hits.Count, Is.GreaterThan(0), path);
            Assert.That(hits[0].gameObject, Is.EqualTo(button.gameObject), path);
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }
    }
}
