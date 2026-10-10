using System;

namespace BioAdaptStation.Domain
{
    public enum PieceKind { Void, Factor, RoundPassenger, AngularPassenger, Adapted, Squid, Parent, Child, Spore }
    public enum SessionStatus { Playing, Won, Lost }
    public enum Direction { Right, Down, Left, Up }
    public enum FrameKind { Swap, Family, Wave, Squid, SporeBurst, Influx, Settled }
    public enum SwapRejection { None, Busy, Paused, Finished, OutsideBoard, NotAdjacent, Locked }

    public readonly struct CellPosition : IEquatable<CellPosition>
    {
        public readonly int Row;
        public readonly int Column;
        public CellPosition(int row, int column) { Row = row; Column = column; }
        public CellPosition Neighbor(Direction direction)
        {
            switch (direction)
            {
                case Direction.Right: return new CellPosition(Row, Column + 1);
                case Direction.Down: return new CellPosition(Row + 1, Column);
                case Direction.Left: return new CellPosition(Row, Column - 1);
                default: return new CellPosition(Row - 1, Column);
            }
        }
        public int Distance(CellPosition other) => Math.Abs(Row - other.Row) + Math.Abs(Column - other.Column);
        public bool Equals(CellPosition other) => Row == other.Row && Column == other.Column;
        public override bool Equals(object obj) => obj is CellPosition other && Equals(other);
        public override int GetHashCode() => (Row * 397) ^ Column;
        public static bool operator ==(CellPosition a, CellPosition b) => a.Equals(b);
        public static bool operator !=(CellPosition a, CellPosition b) => !a.Equals(b);
        public override string ToString() => $"{(char)('A' + Row)}{Column + 1}";
    }

    public readonly struct PieceSnapshot
    {
        public readonly int Id;
        public readonly PieceKind Kind;
        public readonly PieceKind Appearance;
        public readonly int FamilyId;
        public readonly int Timer;
        public readonly int AwaySteps;
        public readonly bool Horizontal;
        public readonly bool Vertical;
        public readonly bool IsCrying;
        public readonly bool IsAdapted;
        public readonly bool IsAwaitingParent;
        public bool IsPassenger => Kind != PieceKind.Void && Kind != PieceKind.Factor;
        public bool IsAdaptive => Kind == PieceKind.Factor || IsAdapted;
        public bool IsMovable => Kind != PieceKind.Void && Kind != PieceKind.Adapted && !(Kind == PieceKind.Child && IsCrying);

        internal PieceSnapshot(PieceState piece)
        {
            Id = piece.Id; Kind = piece.Kind; Appearance = piece.Appearance; FamilyId = piece.FamilyId;
            Timer = piece.Timer; AwaySteps = piece.AwaySteps; Horizontal = piece.Horizontal;
            Vertical = piece.Vertical; IsCrying = piece.Crying; IsAdapted = piece.Kind == PieceKind.Adapted || piece.Adapted;
            IsAwaitingParent = piece.AwaitingParent;
        }
    }

    internal sealed class PieceState
    {
        public int Id;
        public PieceKind Kind;
        public PieceKind Appearance;
        public int FamilyId;
        public int Timer;
        public int CreatedAtMove;
        public int AwaySteps;
        public bool Horizontal;
        public bool Vertical;
        public bool Crying;
        public bool Adapted;
        public bool AwaitingParent;
        public PieceSnapshot Snapshot => new PieceSnapshot(this);
        public void Adapt() { Kind = PieceKind.Adapted; Adapted = true; Crying = false; AwaitingParent = false; AwaySteps = 0; Timer = 0; }
    }
}
