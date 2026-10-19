using System;
using System.Collections;
using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using BioAdaptStation.Presentation;
using UnityEngine;

namespace BioAdaptStation.Runtime
{
    public sealed class GameController : MonoBehaviour, IBioAdaptGame
    {
        [SerializeField] LevelCatalog catalog;
        [SerializeField] BoardView boardView;
        [SerializeField] BoardAudioFeedback audioFeedback;
        [SerializeField, Min(1)] int startingLevel = 1;
        [SerializeField] int randomSeed = 233;
        [SerializeField] bool startOnEnable = true;
        AdaptationSession session;
        Coroutine playback;
        TurnResolution interruptedTurn;
        TurnResolution activeTurn;
        bool turnCompletionReported;
        bool levelResultReported;
        int generation;
        readonly List<SwapCommand> acceptedSwaps = new List<SwapCommand>();
        public IReadOnlyList<SwapCommand> AcceptedSwaps => acceptedSwaps.AsReadOnly();
        public int SessionSeed { get; private set; }
        public SessionSnapshot CommittedSnapshot => session?.Snapshot;
        int inputSuppressedFrame = -1;
        public bool IsInputSuppressed => Time.frameCount == inputSuppressedFrame;
        public void SuppressInputForCurrentFrame() { inputSuppressedFrame = Time.frameCount; }
        public SessionSnapshot Snapshot { get; private set; }
        public int LevelCount => catalog == null ? 0 : catalog.Count;
        public RuleSettings Rules => catalog.CreateRules();
        public int SessionRevision => generation;
        public bool IsBusy { get; private set; }
        public bool IsPaused { get; private set; }
        public CellPosition Selection { get; private set; }
        public Direction SelectionDirection { get; private set; }
        public BoardView BoardView => boardView;
        public event Action<SessionSnapshot> SnapshotChanged;
        public event Action<CellPosition, PieceSnapshot> PieceInspected;
        public event Action<CellPosition, Direction> SelectionChanged;
        public event Action<TurnResolution> TurnResolved;
        public event Action<SessionSnapshot> LevelEnded;
        public event Action<bool> PauseChanged;
        public event Action<SwapRejection> SwapRejected;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (Snapshot == null && startOnEnable && catalog != null && boardView != null) StartLevel(startingLevel);
            else if (Snapshot != null && boardView != null)
            {
                int version = generation;
                if (interruptedTurn != null) IsBusy = true;
                boardView.SetPaused(IsPaused); boardView.Show(Snapshot, true); UpdateSelection(true);
                if (version != generation) return;
                if (interruptedTurn != null) { IsBusy = true; playback = StartCoroutine(RestoreCompletion(generation)); }
                else { SnapshotChanged?.Invoke(Snapshot); if (Snapshot.Status != SessionStatus.Playing) boardView.ShowResult(Snapshot.Status); }
            }
        }
        void OnDisable()
        {
            if (!Application.isPlaying) return;
            if (activeTurn != null) interruptedTurn = activeTurn;
            generation++; if (playback != null) StopCoroutine(playback); playback = null; IsBusy = false;
            if (session != null) Snapshot = session.Snapshot;
            if (boardView != null) boardView.ClearEffects();
        }
        public void Configure(LevelCatalog levelCatalog, BoardView view, BoardAudioFeedback audio)
        {
            catalog = levelCatalog; boardView = view; audioFeedback = audio;
        }
        public void StartLevel(int number)
        {
            if (!isActiveAndEnabled) return;
            var definition = catalog.GetLevel(number).CreateDefinition(); var rules = catalog.CreateRules();
            int seed = randomSeed + number * 1009;
            InstallSession(new AdaptationSession(definition, rules, seed), seed, null);
        }
        public void RestoreLevel(int number, int seed, IReadOnlyList<SwapCommand> commands)
        {
            if (!isActiveAndEnabled) throw new InvalidOperationException("The game is inactive.");
            var history = commands == null ? new List<SwapCommand>() : new List<SwapCommand>(commands);
            var restored = new AdaptationSession(catalog.GetLevel(number).CreateDefinition(), catalog.CreateRules(), seed);
            foreach (var command in history)
                if (!restored.Swap(command.From, command.To).Accepted) throw new ArgumentException("The saved run contains an invalid exchange.", nameof(commands));
            InstallSession(restored, seed, history);
        }
        void InstallSession(AdaptationSession next, int seed, IReadOnlyList<SwapCommand> commands)
        {
            generation++; if (playback != null) StopCoroutine(playback); playback = null; interruptedTurn = null; activeTurn = null;
            turnCompletionReported = false; levelResultReported = false;
            int version = generation;
            session = next; SessionSeed = seed; IsBusy = false;
            acceptedSwaps.Clear(); if (commands != null) acceptedSwaps.AddRange(commands);
            if (IsPaused) { IsPaused = false; PauseChanged?.Invoke(false); }
            if (version != generation || !isActiveAndEnabled) return;
            Snapshot = session.Snapshot; Selection = FindSelection(); SelectionDirection = Direction.Right; EnsureDirection();
            boardView.SetPaused(false); boardView.ClearEffects(); boardView.Show(Snapshot, true); UpdateSelection(true);
            if (version != generation || !isActiveAndEnabled) return;
            SnapshotChanged?.Invoke(Snapshot);
            if (version != generation || !isActiveAndEnabled || Snapshot.Status == SessionStatus.Playing) return;
            boardView.ShowResult(Snapshot.Status); levelResultReported = true; LevelEnded?.Invoke(Snapshot);
        }
        public void RestartLevel() { if (Snapshot != null) StartLevel(Snapshot.LevelNumber); }
        public bool NextLevel()
        {
            if (Snapshot == null || Snapshot.Status != SessionStatus.Won || IsBusy || Snapshot.LevelNumber >= LevelCount) return false;
            StartLevel(Snapshot.LevelNumber + 1); return true;
        }
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused; if (boardView != null) boardView.SetPaused(paused); PauseChanged?.Invoke(paused);
        }
        public void InspectPiece(CellPosition position)
        {
            if (Snapshot != null && Snapshot.IsActive(position)) PieceInspected?.Invoke(position, Snapshot.GetPiece(position));
        }
        public bool SetSelection(CellPosition position)
        {
            if (!CanSelect || !Snapshot.IsActive(position)) return false;
            var previous = Selection; Selection = position;
            if (!EnsureDirection()) { Selection = previous; return false; }
            UpdateSelection(); return true;
        }
        public bool MoveSelection(int rowDelta, int columnDelta)
        {
            if (!CanSelect) return false;
            var candidate = new CellPosition(Selection.Row + rowDelta, Selection.Column + columnDelta);
            if (!Snapshot.IsActive(candidate) || !Snapshot.IsActive(candidate.Neighbor(SelectionDirection))) return false;
            Selection = candidate; UpdateSelection(); audioFeedback?.PlaySelection(); return true;
        }
        public bool RotateSelection()
        {
            if (!CanSelect) return false;
            for (int offset = 1; offset <= 4; offset++)
            {
                var next = (Direction)(((int)SelectionDirection + offset) % 4);
                if (!Snapshot.IsActive(Selection.Neighbor(next))) continue;
                SelectionDirection = next; UpdateSelection(); audioFeedback?.PlaySelection(); return true;
            }
            return false;
        }
        public bool ConfirmSwap() => !IsBusy && TrySwap(Selection, Selection.Neighbor(SelectionDirection));
        public bool TrySwap(CellPosition from, CellPosition to)
        {
            if (session == null || !isActiveAndEnabled) return false;
            if (IsBusy) return Reject(SwapRejection.Busy);
            if (IsPaused) return Reject(SwapRejection.Paused);
            var resolution = session.Swap(from, to);
            if (!resolution.Accepted) return Reject(resolution.Rejection);
            acceptedSwaps.Add(new SwapCommand(from, to));
            Selection = from;
            for (int direction = 0; direction < 4; direction++) if (from.Neighbor((Direction)direction) == to) SelectionDirection = (Direction)direction;
            int version = generation;
            IsBusy = true; activeTurn = resolution; turnCompletionReported = false; UpdateSelection();
            if (version != generation || !isActiveAndEnabled) return true;
            var started = StartCoroutine(PlayResolution(resolution, version));
            if (version == generation && ReferenceEquals(activeTurn, resolution)) playback = started;
            return true;
        }
        IEnumerator PlayResolution(TurnResolution resolution, int version)
        {
            foreach (var frame in resolution.Frames)
            {
                while (IsPaused) yield return null;
                if (version != generation) yield break;
                Snapshot = frame.Snapshot; SnapshotChanged?.Invoke(Snapshot);
                if (version != generation) yield break;
                audioFeedback?.Play(frame);
                yield return boardView.Play(frame);
            }
            if (version != generation) yield break;
            IsBusy = false; playback = null;
            ReportCompletion(resolution, version);
        }
        IEnumerator RestoreCompletion(int version)
        {
            yield return null;
            if (version != generation) yield break;
            var resolution = interruptedTurn; interruptedTurn = null; activeTurn = resolution; playback = null;
            SnapshotChanged?.Invoke(Snapshot);
            if (version != generation) yield break;
            IsBusy = false;
            ReportCompletion(resolution, version);
        }
        void ReportCompletion(TurnResolution resolution, int version)
        {
            if (version != generation || !ReferenceEquals(activeTurn, resolution)) return;
            if (!turnCompletionReported) { turnCompletionReported = true; TurnResolved?.Invoke(resolution); }
            if (version != generation || !ReferenceEquals(activeTurn, resolution)) return;
            UpdateSelection();
            if (version != generation || !ReferenceEquals(activeTurn, resolution)) return;
            if (Snapshot.Status != SessionStatus.Playing)
            {
                boardView.ShowResult(Snapshot.Status);
                if (!levelResultReported) { levelResultReported = true; LevelEnded?.Invoke(Snapshot); }
            }
            if (version == generation) activeTurn = null;
        }
        bool Reject(SwapRejection reason)
        {
            if (reason == SwapRejection.Locked || reason == SwapRejection.OutsideBoard || reason == SwapRejection.NotAdjacent) { boardView.RejectSelection(); audioFeedback?.PlayRejected(); }
            SwapRejected?.Invoke(reason); return false;
        }
        bool CanSelect => isActiveAndEnabled && Snapshot != null && !IsPaused && (IsBusy || Snapshot.Status == SessionStatus.Playing);
        bool EnsureDirection()
        {
            for (int offset = 0; offset < 4; offset++)
            {
                var direction = (Direction)(((int)SelectionDirection + offset) % 4);
                if (!Snapshot.IsActive(Selection.Neighbor(direction))) continue;
                SelectionDirection = direction; return true;
            }
            return false;
        }
        CellPosition FindSelection()
        {
            int middle = Snapshot.Size / 2;
            var center = new CellPosition(middle - 1, middle - 1);
            if (Snapshot.IsActive(center) && Snapshot.IsActive(center.Neighbor(Direction.Right))) return center;
            for (int row = 0; row < Snapshot.Size; row++) for (int col = 0; col < Snapshot.Size; col++)
            {
                var position = new CellPosition(row, col); if (!Snapshot.IsActive(position)) continue;
                for (int direction = 0; direction < 4; direction++) if (Snapshot.IsActive(position.Neighbor((Direction)direction))) return position;
            }
            return default;
        }
        void UpdateSelection(bool instant = false)
        {
            boardView.SetSelection(Selection, SelectionDirection, IsBusy, instant); SelectionChanged?.Invoke(Selection, SelectionDirection);
        }
    }
}
