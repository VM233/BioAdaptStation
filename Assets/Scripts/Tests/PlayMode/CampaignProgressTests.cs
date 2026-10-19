using System.Collections;
using System.Collections.Generic;
using System.Text;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using BioAdaptStation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BioAdaptStation.Tests
{
    public sealed class CampaignProgressTests
    {
        const string Slot = "BioAdaptStation.Tests.Progress";
        GameController game;
        StationScreenFlow screens;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            Bind(); game.GetComponent<CampaignProgress>().Clear();
            screens.StartGame(false); yield return null;
        }
        void Bind()
        {
            game = Object.FindObjectOfType<GameController>(); screens = game.GetComponent<StationScreenFlow>();
            game.GetComponent<StationOnboarding>().AutomaticallyShow = false;
            game.GetComponent<CampaignProgress>().Configure(game, Slot);
        }
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            game.GetComponent<CampaignProgress>().Clear(); game.gameObject.SetActive(false); yield return null;
        }
        [UnityTest]
        public IEnumerator NativeMovementWorksDuringAnimationAndEnterDoesNotQueueAnotherTurn()
        {
            var original = Keyboard.current;
            var disabled = new List<InputDevice>();
            foreach (var device in InputSystem.devices) if (device is Keyboard && device.enabled) disabled.Add(device);
            foreach (var device in disabled) InputSystem.DisableDevice(device);
            var keyboard = InputSystem.AddDevice<Keyboard>("BusyMovementTest"); keyboard.MakeCurrent();
            try
            {
                int rejections = 0; game.SwapRejected += _ => rejections++;
                game.TrySwap(new CellPosition(2, 2), new CellPosition(3, 2));
                Assert.That(game.IsBusy, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.Enter)); InputSystem.Update();
                Assert.That(game.Selection.Row, Is.EqualTo(1));
                Assert.That(game.AcceptedSwaps.Count, Is.EqualTo(1));
                Assert.That(rejections, Is.Zero);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                yield return Settled();
                Assert.That(game.Snapshot.Moves, Is.EqualTo(1));
                Assert.That(game.Selection.Row, Is.EqualTo(1));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                foreach (var device in disabled) InputSystem.EnableDevice(device);
                if (original != null) original.MakeCurrent();
            }
        }
        [UnityTest]
        public IEnumerator ExhaustedBudgetShowsTheCorrectArtworkAboveTheHudAndCanRestart()
        {
            for (int i = 0; i < 8; i++)
            {
                Assert.That(game.TrySwap(new CellPosition(0, 0), new CellPosition(0, 1)), Is.True);
                yield return Settled();
            }
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(game.Snapshot.Failure, Is.EqualTo(SessionFailure.MoveLimit));
            var canvas = game.GetComponentInChildren<Canvas>();
            var counter = canvas.transform.Find("Station Interface/Status HUD/Move Counter").GetComponent<Text>();
            StringAssert.Contains("8/8", counter.text);
            var hint = canvas.transform.Find("Station Interface/Temporary Results/Result Card/Failure Hint").GetComponent<Image>();
            Assert.That(hint.gameObject.activeInHierarchy, Is.True);
            Assert.That(hint.sprite.name, Is.EqualTo("Move Limit Failure"));
            var result = game.GetComponent<TemporaryResultPanel>();
            Canvas.ForceUpdateCanvases();
            var point = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, result.ActionButton.transform.position);
            var data = new PointerEventData(EventSystem.current) { position = point };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            Assert.That(hits[0].gameObject.transform.IsChildOf(result.ActionButton.transform) || hits[0].gameObject == result.ActionButton.gameObject, Is.True);
            result.ActionButton.onClick.Invoke(); yield return null;
            Assert.That(game.Snapshot.Moves, Is.Zero); Assert.That(game.Snapshot.MovesRemaining, Is.EqualTo(8));
            Assert.That(result.IsVisible, Is.False);
        }
        [UnityTest]
        public IEnumerator ANewSceneRestoresTheWholeBoardQueueTimersAndNextRandomOutcome()
        {
            game.StartLevel(7);
            for (int i = 0; i < 4; i++)
            {
                Assert.That(game.TrySwap(new CellPosition(0, 2), new CellPosition(0, 3)), Is.True);
                yield return Settled();
            }
            Assert.That(game.Snapshot.ShiftCount, Is.EqualTo(1));
            string expected = Fingerprint(game.Snapshot);
            var history = new List<SwapCommand>(game.AcceptedSwaps); int seed = game.SessionSeed;
            var command = FindMovablePair(game.Snapshot);
            game.TrySwap(command.From, command.To); yield return Settled();
            string expectedNext = Fingerprint(game.Snapshot);
            game.RestoreLevel(7, seed, history);
            Assert.That(Fingerprint(game.Snapshot), Is.EqualTo(expected));
            game.GetComponent<CampaignProgress>().Save();
            yield return SceneManager.LoadSceneAsync("Main"); yield return null;
            Bind(); Assert.That(game.GetComponent<CampaignProgress>().CanResume, Is.True);
            screens.ResumeGame(); yield return null;
            Assert.That(Fingerprint(game.Snapshot), Is.EqualTo(expected));
            Assert.That(game.IsPaused, Is.False); Assert.That(game.IsBusy, Is.False);
            Assert.That(game.TrySwap(command.From, command.To), Is.True); yield return Settled();
            Assert.That(Fingerprint(game.Snapshot), Is.EqualTo(expectedNext));
        }
        SwapCommand FindMovablePair(SessionSnapshot snapshot)
        {
            for (int row = 0; row < snapshot.Size; row++) for (int col = 0; col < snapshot.Size; col++)
            {
                var a = new CellPosition(row, col);
                if (!snapshot.IsActive(a) || !snapshot.GetPiece(a).IsMovable) continue;
                for (int direction = 0; direction < 4; direction++)
                {
                    var b = a.Neighbor((Direction)direction);
                    if (snapshot.IsActive(b) && snapshot.GetPiece(b).IsMovable) return new SwapCommand(a, b);
                }
            }
            Assert.Fail("No movable pair."); return default;
        }
        static string Fingerprint(SessionSnapshot snapshot)
        {
            var result = new StringBuilder();
            result.Append(snapshot.LevelNumber).Append(':').Append(snapshot.Moves).Append(':').Append(snapshot.ShiftCount).Append(':').Append(snapshot.Status).Append(':').Append(snapshot.Failure);
            for (int row = 0; row < snapshot.Size; row++) for (int col = 0; col < snapshot.Size; col++) Add(snapshot.GetPiece(new CellPosition(row, col)));
            foreach (var row in snapshot.WaitingRows) { result.Append('/'); foreach (var piece in row) Add(piece); }
            return result.ToString();
            void Add(PieceSnapshot piece)
            {
                result.Append('|').Append(piece.Id).Append(',').Append(piece.Kind).Append(',').Append(piece.Appearance).Append(',').Append(piece.FamilyId)
                    .Append(',').Append(piece.Timer).Append(',').Append(piece.AwaySteps).Append(',').Append(piece.Horizontal).Append(',').Append(piece.Vertical)
                    .Append(',').Append(piece.IsCrying).Append(',').Append(piece.IsAdapted).Append(',').Append(piece.IsAwaitingParent);
            }
        }
        IEnumerator Settled()
        {
            float end = Time.realtimeSinceStartup + 10;
            while (game.IsBusy && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(game.IsBusy, Is.False); yield return null;
        }
    }
}
