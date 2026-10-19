using System;
using System.Collections.Generic;

namespace BioAdaptStation.Domain
{
    internal sealed class BoardState
    {
        public readonly LevelDefinition Level;
        public readonly RuleSettings Rules;
        public readonly Random Random;
        public readonly List<CellPosition> Positions = new List<CellPosition>();
        public readonly List<PieceState[]> Queue = new List<PieceState[]>();
        public int Moves;
        public int ShiftCount;
        public SessionStatus Status;
        public string FailureReason = "";
        public SessionFailure Failure;
        readonly PieceState[] cells;
        int nextId = 1;
        int nextFamily = 1;
        public PieceState this[CellPosition position] { get => cells[position.Row * Level.Size + position.Column]; set => cells[position.Row * Level.Size + position.Column] = value; }

        public BoardState(LevelDefinition level, RuleSettings rules, int seed)
        {
            Level = level; Rules = rules; Random = new Random(seed); cells = new PieceState[level.Size * level.Size];
            for (int row = 0; row < level.Size; row++) for (int col = 0; col < level.Size; col++)
            {
                var position = new CellPosition(row, col);
                if (!level.IsActive(position)) continue;
                Positions.Add(position); this[position] = Create(level.GetInitialKind(position));
            }
            PairFamilies();
            if (level.HasInflux) EnsureQueue();
        }

        public PieceState Create(PieceKind kind, int familyId = 0)
        {
            return new PieceState { Id = nextId++, Kind = kind, Appearance = kind, FamilyId = familyId, Timer = kind == PieceKind.Squid ? Rules.SquidInterval : kind == PieceKind.Spore ? Rules.SporeInterval : 0, CreatedAtMove = Moves };
        }
        void PairFamilies()
        {
            var available = new List<CellPosition>();
            foreach (var position in Positions) if (this[position].Kind == PieceKind.Child) available.Add(position);
            foreach (var position in Positions)
            {
                if (this[position].Kind != PieceKind.Parent) continue;
                int family = nextFamily++; this[position].FamilyId = family;
                int best = -1, distance = int.MaxValue;
                for (int i = 0; i < available.Count; i++) if (position.Distance(available[i]) < distance) { best = i; distance = position.Distance(available[i]); }
                if (best >= 0) { this[available[best]].FamilyId = family; available.RemoveAt(best); }
            }
            foreach (var child in available) this[child].FamilyId = nextFamily++;
        }
        public bool TryFind(int id, out CellPosition result)
        {
            foreach (var position in Positions) if (this[position].Id == id) { result = position; return true; }
            result = default; return false;
        }
        public bool TryFindFamily(int familyId, PieceKind kind, out CellPosition result)
        {
            foreach (var position in Positions) if (this[position].FamilyId == familyId && this[position].Kind == kind) { result = position; return true; }
            result = default; return false;
        }
        public void Swap(CellPosition a, CellPosition b) { var previous = this[a]; this[a] = this[b]; this[b] = previous; }
        public SessionSnapshot Capture() => new SessionSnapshot(this);
        public bool IsParentWaiting(int familyId)
        {
            foreach (var row in Queue) foreach (var piece in row) if (piece != null && piece.Kind == PieceKind.Parent && piece.FamilyId == familyId) return true;
            return false;
        }
        public void AdaptFamily(int familyId, HashSet<CellPosition> affected)
        {
            foreach (var position in Positions)
            {
                var piece = this[position];
                if (piece.FamilyId == familyId && (piece.Kind == PieceKind.Parent || piece.Kind == PieceKind.Child)) { piece.Adapt(); affected.Add(position); }
            }
            foreach (var row in Queue) foreach (var piece in row)
                if (piece != null && piece.FamilyId == familyId && piece.Kind == PieceKind.Child) piece.Adapt();
        }

        PieceState[] CreateWaitingRow()
        {
            int size = Level.Size; var row = new PieceState[size];
            if (Random.NextDouble() < Rules.FamilyChance)
            {
                int col = Random.Next(size - 1), family = nextFamily++;
                bool parentFirst = Random.Next(2) == 0;
                row[col] = Create(parentFirst ? PieceKind.Parent : PieceKind.Child, family);
                row[col + 1] = Create(parentFirst ? PieceKind.Child : PieceKind.Parent, family);
            }
            for (int col = 0; col < size; col++)
            {
                if (row[col] != null) continue;
                double roll = Random.NextDouble();
                var kind = roll < Rules.FactorChance ? PieceKind.Factor : roll < Rules.FactorChance + Rules.SquidChance ? PieceKind.Squid : Random.Next(2) == 0 ? PieceKind.RoundPassenger : PieceKind.AngularPassenger;
                row[col] = Create(kind);
            }
            return row;
        }
        public void EnsureQueue() { while (Queue.Count < Rules.PreviewRows) Queue.Add(CreateWaitingRow()); }
        public PieceState TakeIncoming(int column)
        {
            foreach (var row in Queue)
            {
                if (row[column] == null) continue;
                var piece = row[column]; row[column] = null; piece.CreatedAtMove = Moves; return piece;
            }
            var fresh = CreateWaitingRow(); Queue.Add(fresh);
            var incoming = fresh[column]; fresh[column] = null; incoming.CreatedAtMove = Moves; return incoming;
        }
        public void CompactQueue()
        {
            Queue.RemoveAll(row => { foreach (var piece in row) if (piece != null) return false; return true; });
            EnsureQueue();
        }
    }
}
