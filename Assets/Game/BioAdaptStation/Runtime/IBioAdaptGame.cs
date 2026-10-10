using System;
using BioAdaptStation.Domain;

namespace BioAdaptStation.Runtime
{
    public interface IBioAdaptGame
    {
        SessionSnapshot Snapshot { get; }
        int LevelCount { get; }
        int SessionRevision { get; }
        bool IsBusy { get; }
        bool IsPaused { get; }
        CellPosition Selection { get; }
        Direction SelectionDirection { get; }
        event Action<SessionSnapshot> SnapshotChanged;
        event Action<CellPosition, PieceSnapshot> PieceInspected;
        event Action<CellPosition, Direction> SelectionChanged;
        event Action<TurnResolution> TurnResolved;
        event Action<SessionSnapshot> LevelEnded;
        event Action<bool> PauseChanged;
        event Action<SwapRejection> SwapRejected;
        void StartLevel(int number);
        void RestartLevel();
        bool NextLevel();
        void SetPaused(bool paused);
        bool SetSelection(CellPosition position);
        bool MoveSelection(int rowDelta, int columnDelta);
        bool RotateSelection();
        bool ConfirmSwap();
        bool TrySwap(CellPosition from, CellPosition to);
        void InspectPiece(CellPosition position);
    }
}
