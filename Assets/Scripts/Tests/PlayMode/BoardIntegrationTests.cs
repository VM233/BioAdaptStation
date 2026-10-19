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
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace BioAdaptStation.Tests
{
    public sealed class BoardIntegrationTests
    {
        GameController game;
        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            game = Object.FindObjectOfType<GameController>();
            game.GetComponent<CampaignProgress>().Configure(game, "BioAdaptStation.Tests.Campaign"); Assert.That(game, Is.Not.Null); Assert.That(game.Snapshot, Is.Not.Null);
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            game.GetComponent<StationScreenFlow>().StartGame(false);
        }
        [UnityTest]
        public IEnumerator AllNineBoardsRenderTheCorrectActivePieces()
        {
            for (int level = 1; level <= 9; level++)
            {
                game.StartLevel(level); yield return null; Canvas.ForceUpdateCanvases();
                int count = 0;
                for (int row = 0; row < game.Snapshot.Size; row++) for (int col = 0; col < game.Snapshot.Size; col++) if (game.Snapshot.IsActive(new CellPosition(row, col))) count++;
                Assert.That(game.BoardView.VisiblePieceCount, Is.EqualTo(count)); Assert.That(game.Snapshot.Moves, Is.Zero);
                Assert.That(game.BoardView.GetComponentsInChildren<Text>(true), Is.Empty);
                if (level == 1 || level == 3 || level == 5 || level == 7 || level == 9) Capture("board-level" + level.ToString("00"));
            }
        }
        [UnityTest]
        public IEnumerator SwapPlaysItsFramesAndRejectsConcurrentInput()
        {
            var from = new CellPosition(0, 0); var to = new CellPosition(0, 1);
            int piece = game.Snapshot.GetPiece(from).Id, completions = 0; game.TurnResolved += _ => completions++;
            Assert.That(game.TrySwap(from, to), Is.True); Assert.That(game.IsBusy, Is.True); Assert.That(game.TrySwap(from, to), Is.False);
            yield return Settled();
            Assert.That(game.Snapshot.Moves, Is.EqualTo(1)); Assert.That(game.Snapshot.GetPiece(to).Id, Is.EqualTo(piece)); Assert.That(completions, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator PauseFreezesAnimationAndRejectsCommands()
        {
            game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)); game.SetPaused(true);
            var views = Object.FindObjectsOfType<PieceView>(); var before = views[0].transform.localPosition;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(game.IsBusy, Is.True); Assert.That(views[0].transform.localPosition, Is.EqualTo(before));
            Assert.That(game.MoveSelection(1, 0), Is.False); Assert.That(game.ConfirmSwap(), Is.False);
            game.SetPaused(false); yield return Settled(); Assert.That(game.Snapshot.Moves, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator RestartCancelsPreviousFramesAndCallbacks()
        {
            int completions = 0; game.TurnResolved += _ => completions++;
            game.TrySwap(new CellPosition(2, 2), new CellPosition(3, 2)); yield return null;
            game.RestartLevel(); yield return new WaitForSecondsRealtime(.8f);
            Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.IsBusy, Is.False); Assert.That(completions, Is.Zero); Assert.That(game.BoardView.VisiblePieceCount, Is.EqualTo(36));
        }
        [UnityTest]
        public IEnumerator DisableAndReenableRestoreTheAuthoritativeBoard()
        {
            game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)); yield return null;
            game.gameObject.SetActive(false); yield return null; game.gameObject.SetActive(true); yield return null; yield return null;
            Assert.That(game.IsBusy, Is.False); Assert.That(game.Snapshot.Moves, Is.EqualTo(1)); Assert.That(game.BoardView.VisiblePieceCount, Is.EqualTo(36));
            Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True); yield return Settled();
        }
        [UnityTest]
        public IEnumerator MouseRaycastInspectionAndDragUseTheActualBoardSurface()
        {
            var input = game.GetComponentInChildren<BoardInput>(); var from = new CellPosition(0, 0); var to = new CellPosition(0, 1);
            Canvas.ForceUpdateCanvases(); var camera = Camera.main; var grid = game.BoardView.Grid;
            Vector2 Screen(CellPosition position) => RectTransformUtility.WorldToScreenPoint(camera, grid.TransformPoint(game.BoardView.Position(position)));
            var data = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = Screen(from), clickCount = 1 };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits.Count, Is.GreaterThan(0)); data.pointerPressRaycast = hits[0];
            int inspected = 0; game.PieceInspected += (_, piece) => { inspected = piece.Id; };
            ExecuteEvents.Execute(input.gameObject, data, ExecuteEvents.pointerDownHandler);
            Assert.That(inspected, Is.EqualTo(game.Snapshot.GetPiece(from).Id));
            data.position = Screen(to); ExecuteEvents.Execute(input.gameObject, data, ExecuteEvents.dragHandler); ExecuteEvents.Execute(input.gameObject, data, ExecuteEvents.pointerUpHandler);
            yield return Settled(); Assert.That(game.Snapshot.Moves, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator ARealCascadeChangesTheModelAndItsRenderedOrganisms()
        {
            game.TrySwap(new CellPosition(2, 2), new CellPosition(3, 2));
            yield return new WaitForSecondsRealtime(.35f); Capture("board-wave"); yield return Settled();
            Assert.That(game.Snapshot.AdaptedCount, Is.EqualTo(3)); Assert.That(game.BoardView.VisiblePieceCount, Is.EqualTo(36));
            game.TrySwap(new CellPosition(3, 2), new CellPosition(3, 3)); yield return Settled();
            Assert.That(game.Snapshot.AdaptedCount, Is.GreaterThan(3)); Capture("board-adapted");
        }
        [UnityTest]
        public IEnumerator InterruptedLosingTurnReportsItsResultExactlyOnceAfterReenable()
        {
            game.StartLevel(3); game.TrySwap(new CellPosition(3, 1), new CellPosition(3, 0)); yield return Settled();
            for (int i = 0; i < 2; i++) { game.TrySwap(new CellPosition(5, 1), new CellPosition(5, 2)); yield return Settled(); }
            int turns = 0, endings = 0; SessionSnapshot terminal = null;
            game.TurnResolved += _ => turns++; game.LevelEnded += snapshot => { endings++; terminal = snapshot; };
            game.TrySwap(new CellPosition(5, 1), new CellPosition(5, 2)); game.gameObject.SetActive(false); yield return null;
            game.gameObject.SetActive(true); yield return null; yield return null;
            Assert.That(game.IsBusy, Is.False); Assert.That(turns, Is.EqualTo(1)); Assert.That(endings, Is.EqualTo(1));
            Assert.That(terminal.Status, Is.EqualTo(SessionStatus.Lost)); Assert.That(terminal.Moves, Is.EqualTo(4));
            game.gameObject.SetActive(false); yield return null; game.gameObject.SetActive(true); yield return null; yield return null;
            Assert.That(endings, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator InfluxRetiringPiecesFreezeOnPauseAndDisappearOnRestart()
        {
            game.StartLevel(7);
            for (int i = 0; i < 3; i++) { Assert.That(game.TrySwap(new CellPosition(7, 0), new CellPosition(7, 1)), Is.True); yield return Settled(); }
            game.TrySwap(new CellPosition(7, 0), new CellPosition(7, 1));
            float limit = Time.realtimeSinceStartup + 8;
            while (game.Snapshot.ShiftCount == 0 && Time.realtimeSinceStartup < limit) yield return null;
            yield return null; Assert.That(game.Snapshot.ShiftCount, Is.EqualTo(1)); game.SetPaused(true);
            var retiring = new List<PieceView>(); var positions = new List<Vector3>();
            foreach (var view in Object.FindObjectsOfType<PieceView>()) if (view.IsRetiring) { retiring.Add(view); positions.Add(view.transform.localPosition); }
            Assert.That(retiring.Count, Is.GreaterThan(0)); yield return new WaitForSecondsRealtime(.15f);
            for (int i = 0; i < retiring.Count; i++) { Assert.That(retiring[i], Is.Not.Null); Assert.That(retiring[i].transform.localPosition, Is.EqualTo(positions[i])); }
            game.RestartLevel(); yield return null;
            Assert.That(Object.FindObjectsOfType<PieceView>().Length, Is.EqualTo(game.BoardView.VisiblePieceCount));
        }
        [UnityTest]
        public IEnumerator HidingTheBoardInsideCompletionCallbacksDoesNotLoseOrRepeatTheResult()
        {
            for (int stage = 0; stage < 2; stage++)
            {
                game.StartLevel(3); game.TrySwap(new CellPosition(3, 1), new CellPosition(3, 0)); yield return Settled();
                for (int i = 0; i < 2; i++) { game.TrySwap(new CellPosition(5, 1), new CellPosition(5, 2)); yield return Settled(); }
                int turns = 0, endings = 0, observedStage = stage; bool hidden = false;
                System.Action<CellPosition, Direction> selection = (_, __) =>
                {
                    if (observedStage != 0 || hidden || game.IsBusy || game.Snapshot.Status != SessionStatus.Lost) return;
                    hidden = true; game.gameObject.SetActive(false);
                };
                System.Action<TurnResolution> completed = resolution =>
                {
                    turns++;
                    if (observedStage != 1 || hidden || resolution.FinalSnapshot.Status != SessionStatus.Lost) return;
                    hidden = true; game.gameObject.SetActive(false);
                };
                System.Action<SessionSnapshot> ended = snapshot => { endings++; Assert.That(snapshot.Status, Is.EqualTo(SessionStatus.Lost)); };
                game.SelectionChanged += selection; game.TurnResolved += completed; game.LevelEnded += ended;
                game.TrySwap(new CellPosition(5, 1), new CellPosition(5, 2));
                float limit = Time.realtimeSinceStartup + 8;
                while (game.gameObject.activeSelf && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(hidden, Is.True); game.gameObject.SetActive(true); yield return null; yield return null;
                Assert.That(turns, Is.EqualTo(1)); Assert.That(endings, Is.EqualTo(1)); Assert.That(game.IsBusy, Is.False);
                game.gameObject.SetActive(false); yield return null; game.gameObject.SetActive(true); yield return null; yield return null;
                Assert.That(turns, Is.EqualTo(1)); Assert.That(endings, Is.EqualTo(1));
                game.SelectionChanged -= selection; game.TurnResolved -= completed; game.LevelEnded -= ended;
            }
        }
        [UnityTest]
        public IEnumerator ACompletionCallbackCanStartAnotherTurnWithoutLosingItsRecovery()
        {
            for (int stage = 0; stage < 2; stage++)
            {
                game.StartLevel(1); int turns = 0, observedStage = stage; bool accepted = false, requested = false;
                void RequestNext()
                {
                    if (requested) return;
                    requested = true; accepted = game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1));
                }
                System.Action<TurnResolution> completed = _ => { turns++; if (observedStage == 0 && turns == 1) RequestNext(); };
                System.Action<CellPosition, Direction> selection = (_, __) => { if (observedStage == 1 && !game.IsBusy && game.Snapshot.Moves == 1) RequestNext(); };
                game.TurnResolved += completed; game.SelectionChanged += selection;
                game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1));
                float limit = Time.realtimeSinceStartup + 8;
                while (!accepted && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(accepted, Is.True); Assert.That(game.IsBusy, Is.True);
                game.gameObject.SetActive(false); yield return null; game.gameObject.SetActive(true); yield return null; yield return null;
                Assert.That(game.Snapshot.Moves, Is.EqualTo(2)); Assert.That(turns, Is.EqualTo(2)); Assert.That(game.IsBusy, Is.False);
                game.TurnResolved -= completed; game.SelectionChanged -= selection;
            }
        }
        [UnityTest]
        public IEnumerator AnExternalUiCanSwitchLevelDuringASnapshotEvent()
        {
            game.SnapshotChanged += snapshot => { if (snapshot.LevelNumber == 1 && snapshot.Moves == 1) game.StartLevel(2); };
            game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)); yield return new WaitForSecondsRealtime(.5f);
            Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.IsBusy, Is.False); Assert.That(game.BoardView.VisiblePieceCount, Is.EqualTo(22));
        }
        [UnityTest]
        public IEnumerator SelectionCallbacksCanReplaceTheSessionAtEitherEndOfPlayback()
        {
            for (int stage = 0; stage < 2; stage++)
            {
                game.StartLevel(1); int turns = 0, observedStage = stage; bool switched = false;
                System.Action<TurnResolution> completed = _ => turns++;
                System.Action<CellPosition, Direction> selection = (_, __) =>
                {
                    if (game.Snapshot.LevelNumber != 1 || (observedStage == 0 ? !game.IsBusy : game.IsBusy || game.Snapshot.Moves == 0)) return;
                    switched = true; game.StartLevel(2);
                };
                game.TurnResolved += completed; game.SelectionChanged += selection;
                game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)); yield return new WaitForSecondsRealtime(.8f);
                Assert.That(switched, Is.True); Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2)); Assert.That(game.Snapshot.Moves, Is.Zero);
                Assert.That(game.IsBusy, Is.False); Assert.That(turns, Is.EqualTo(stage)); Assert.That(game.BoardView.VisiblePieceCount, Is.EqualTo(22));
                game.TurnResolved -= completed; game.SelectionChanged -= selection;
            }
        }
        [UnityTest]
        public IEnumerator PointerGestureFromThePreviousSessionCannotActAfterRestart()
        {
            var input = game.GetComponentInChildren<BoardInput>(); Canvas.ForceUpdateCanvases();
            Vector2 Screen(CellPosition cell) => RectTransformUtility.WorldToScreenPoint(Camera.main, game.BoardView.Grid.TransformPoint(game.BoardView.Position(cell)));
            var data = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = Screen(new CellPosition(0, 0)) };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits); data.pointerPressRaycast = hits[0];
            input.OnPointerDown(data); game.RestartLevel(); data.position = Screen(new CellPosition(0, 1)); input.OnDrag(data); input.OnPointerUp(data);
            yield return null; Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.IsBusy, Is.False);
            System.Action<CellPosition, PieceSnapshot> inspect = (_, __) => game.RestartLevel(); game.PieceInspected += inspect;
            data.position = Screen(new CellPosition(0, 0)); input.OnPointerDown(data); game.PieceInspected -= inspect;
            data.position = Screen(new CellPosition(0, 1)); input.OnDrag(data); input.OnPointerUp(data);
            yield return null; Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.IsBusy, Is.False);
            data.position = Screen(new CellPosition(0, 0)); input.OnPointerDown(data);
            data.position = Screen(new CellPosition(0, 1)); input.OnDrag(data); input.OnPointerUp(data);
            yield return Settled(); Assert.That(game.Snapshot.Moves, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator BoardKeepsFamilyDataAndRendersGraphicalIndicatorsWithoutText()
        {
            var definition = new LevelDefinition(1, "Family", "Keep this family together", new[] { "111", "111", "111" }, new[] { "P S T", "C T S", "S S T" }, false);
            var session = new AdaptationSession(definition, new RuleSettings(childGraceSteps: 5));
            session.Swap(new CellPosition(0, 0), new CellPosition(0, 1)); var snapshot = session.Snapshot;
            game.BoardView.Show(snapshot, true); yield return null;
            Assert.That(snapshot.LevelTitle, Is.EqualTo("Family")); Assert.That(snapshot.LevelIntro, Is.EqualTo("Keep this family together"));
            Assert.That(snapshot.ChildGraceSteps, Is.EqualTo(5)); Assert.That(game.BoardView.GetComponentsInChildren<Text>(true), Is.Empty);
            Canvas.ForceUpdateCanvases(); PieceView child = null, parent = null;
            foreach (var view in game.BoardView.GetComponentsInChildren<PieceView>())
            {
                if (view.PieceId == snapshot.GetPiece(new CellPosition(1, 0)).Id) child = view;
                if (view.PieceId == snapshot.GetPiece(new CellPosition(0, 1)).Id) parent = view;
            }
            var pips = child.transform.Find("Action Pips").GetComponent<OrganicGraphic>(); Assert.That(pips.gameObject.activeSelf, Is.True);
            var mesh = pips.canvasRenderer.GetMesh();
            var shape = new List<Vector4>(); var state = new List<Vector4>(); mesh.GetUVs(1, shape); mesh.GetUVs(2, state);
            Assert.That(shape[0].y, Is.EqualTo(6)); Assert.That(state[0].x, Is.EqualTo(1));
            var childMark = child.transform.Find("Family Mark").GetComponent<OrganicGraphic>();
            var parentMark = parent.transform.Find("Family Mark").GetComponent<OrganicGraphic>();
            var childMesh = childMark.canvasRenderer.GetMesh(); var parentMesh = parentMark.canvasRenderer.GetMesh();
            var childShape = new List<Vector4>(); var parentShape = new List<Vector4>(); childMesh.GetUVs(1, childShape); parentMesh.GetUVs(1, parentShape);
            Assert.That(childShape[0].y, Is.EqualTo(parentShape[0].y));
        }
        [UnityTest]
        public IEnumerator WinningReportsOnceAndNextLevelStopsAtTheFinalLevel()
        {
            var first = ScriptableObject.CreateInstance<LevelAsset>(); var second = ScriptableObject.CreateInstance<LevelAsset>();
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>(); var mask = new[] { "1111", "1111", "1111", "1111" };
            var board = new[] { "F F F S", "A A A A", "A A A A", "A A A A" };
            first.Configure(1, "First", "", mask, board, false); second.Configure(2, "Last", "", mask, board, false); catalog.Configure(new[] { first, second });
            game.Configure(catalog, game.BoardView, game.GetComponent<BoardAudioFeedback>()); game.StartLevel(1);
            int endings = 0; game.LevelEnded += _ => endings++;
            Assert.That(game.NextLevel(), Is.False); Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True);
            Assert.That(game.NextLevel(), Is.False); yield return Settled();
            Assert.That(game.Snapshot.Status, Is.EqualTo(SessionStatus.Won)); Assert.That(endings, Is.EqualTo(1));
            Assert.That(game.ConfirmSwap(), Is.False); Assert.That(game.NextLevel(), Is.True); Assert.That(game.Snapshot.LevelNumber, Is.EqualTo(2));
            game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)); yield return Settled();
            Assert.That(endings, Is.EqualTo(2)); Assert.That(game.NextLevel(), Is.False);
            Object.Destroy(first); Object.Destroy(second); Object.Destroy(catalog);
        }
        [UnityTest]
        public IEnumerator NativeInputEventsRotateAndSwapTheBoard()
        {
            var keyboard = Keyboard.current; Assert.That(keyboard, Is.Not.Null); var original = game.SelectionDirection;
            SendKey(keyboard.spaceKey, true); SendKey(keyboard.spaceKey, false);
            Assert.That(game.SelectionDirection, Is.Not.EqualTo(original)); Assert.That(game.Snapshot.Moves, Is.Zero);
            game.SetSelection(new CellPosition(0, 0));
            SendKey(keyboard.enterKey, true); SendKey(keyboard.enterKey, false);
            yield return Settled(); Assert.That(game.Snapshot.Moves, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator SelectionRotationAndMovementAreFreeAndRespectMapHoles()
        {
            var original = game.SelectionDirection; Assert.That(game.RotateSelection(), Is.True); Assert.That(game.SelectionDirection, Is.Not.EqualTo(original));
            game.MoveSelection(1, 0); Assert.That(game.Snapshot.Moves, Is.Zero);
            game.StartLevel(2); Assert.That(game.SetSelection(new CellPosition(0, 0)), Is.False); Assert.That(game.Snapshot.Moves, Is.Zero); yield return null;
        }
        IEnumerator Settled()
        {
            float limit = Time.realtimeSinceStartup + 12;
            while (game.IsBusy && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(game.IsBusy, Is.False, "Turn playback timed out."); yield return null;
        }
        static void SendKey(KeyControl key, bool pressed)
        {
            using (StateEvent.From(key.device, out var inputEvent))
            {
                key.WriteValueIntoEvent(pressed ? 1f : 0f, inputEvent); InputSystem.QueueEvent(inputEvent);
            }
            InputSystem.Update();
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
}
