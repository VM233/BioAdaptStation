using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BioAdaptStation.Domain
{
    public sealed class SessionSnapshot
    {
        public int LevelNumber { get; }
        public string LevelTitle { get; }
        public string LevelIntro { get; }
        public int Size { get; }
        public int ChildGraceSteps { get; }
        public int Moves { get; }
        public int MoveLimit => level.MoveLimit;
        public bool HasMoveLimit => MoveLimit > 0;
        public int MovesRemaining => HasMoveLimit ? Math.Max(0, MoveLimit - Moves) : int.MaxValue;
        public int ShiftCount { get; }
        public int StepsToInflux { get; }
        public int PassengerCount { get; }
        public int AdaptedCount { get; }
        public float AdaptationRate => PassengerCount == 0 ? 1 : (float)AdaptedCount / PassengerCount;
        public bool HasInflux { get; }
        public SessionStatus Status { get; }
        public string FailureReason { get; }
        public SessionFailure Failure { get; }
        public IReadOnlyList<IReadOnlyList<PieceSnapshot>> WaitingRows { get; }
        readonly PieceSnapshot[] cells;
        readonly LevelDefinition level;

        internal SessionSnapshot(BoardState state)
        {
            level = state.Level; Size = level.Size; LevelNumber = level.Number; Moves = state.Moves; ShiftCount = state.ShiftCount;
            LevelTitle = level.Title; LevelIntro = level.Intro; ChildGraceSteps = state.Rules.ChildGraceSteps;
            HasInflux = level.HasInflux; StepsToInflux = HasInflux ? state.Rules.InfluxInterval - Moves % state.Rules.InfluxInterval : 0;
            Status = state.Status; FailureReason = state.FailureReason; Failure = state.Failure;
            cells = new PieceSnapshot[Size * Size];
            int passengers = 0, adapted = 0;
            foreach (var position in state.Positions)
            {
                var snapshot = state[position].Snapshot; cells[position.Row * Size + position.Column] = snapshot;
                if (snapshot.IsPassenger) { passengers++; if (snapshot.IsAdapted) adapted++; }
            }
            PassengerCount = passengers; AdaptedCount = adapted;
            var waiting = new List<IReadOnlyList<PieceSnapshot>>();
            for (int row = 0; row < Math.Min(state.Queue.Count, state.Rules.PreviewRows); row++)
            {
                var result = new PieceSnapshot[Size];
                for (int col = 0; col < Size; col++) if (state.Queue[row][col] != null) result[col] = state.Queue[row][col].Snapshot;
                waiting.Add(Array.AsReadOnly(result));
            }
            WaitingRows = waiting.AsReadOnly();
        }
        public bool IsActive(CellPosition position) => level.IsActive(position);
        public PieceSnapshot GetPiece(CellPosition position) => IsActive(position) ? cells[position.Row * Size + position.Column] : default;
        public bool TryFindPiece(int id, out CellPosition position)
        {
            for (int index = 0; index < cells.Length; index++) if (id > 0 && cells[index].Id == id) { position = new CellPosition(index / Size, index % Size); return true; }
            position = default; return false;
        }
    }

    public sealed class ResolutionFrame
    {
        public FrameKind Kind { get; }
        public SessionSnapshot Snapshot { get; }
        public IReadOnlyList<CellPosition> Affected { get; }
        public IReadOnlyList<int> Rows { get; }
        public IReadOnlyList<int> Columns { get; }
        public int Chain { get; }
        public ResolutionFrame(FrameKind kind, SessionSnapshot snapshot, IEnumerable<CellPosition> affected = null, IEnumerable<int> rows = null, IEnumerable<int> columns = null, int chain = 0)
        {
            Kind = kind; Snapshot = snapshot; Chain = chain;
            Affected = new ReadOnlyCollection<CellPosition>(affected == null ? new List<CellPosition>() : new List<CellPosition>(affected));
            Rows = new ReadOnlyCollection<int>(rows == null ? new List<int>() : new List<int>(rows));
            Columns = new ReadOnlyCollection<int>(columns == null ? new List<int>() : new List<int>(columns));
        }
    }

    public sealed class TurnResolution
    {
        public SwapRejection Rejection { get; }
        public bool Accepted => Rejection == SwapRejection.None;
        public IReadOnlyList<ResolutionFrame> Frames { get; }
        public SessionSnapshot FinalSnapshot { get; }
        internal TurnResolution(SwapRejection rejection, IList<ResolutionFrame> frames, SessionSnapshot finalSnapshot)
        {
            Rejection = rejection; Frames = new ReadOnlyCollection<ResolutionFrame>(frames); FinalSnapshot = finalSnapshot;
        }
    }
}
