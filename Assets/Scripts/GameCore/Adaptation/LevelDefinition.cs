using System;

namespace BioAdaptStation.Domain
{
    public sealed class LevelDefinition
    {
        public int Number { get; }
        public int Size { get; }
        public string Title { get; }
        public string Intro { get; }
        public bool HasInflux { get; }
        public int MoveLimit { get; }
        readonly bool[] active;
        readonly PieceKind[] pieces;

        public LevelDefinition(int number, string title, string intro, string[] mask, string[] board, bool influx, int moveLimit = 0)
        {
            if (mask == null || board == null || mask.Length < 3 || mask.Length != board.Length) throw new ArgumentException("Invalid board dimensions.");
            if (moveLimit < 0) throw new ArgumentOutOfRangeException(nameof(moveLimit));
            Number = number; Size = mask.Length; Title = title; Intro = intro; HasInflux = influx; MoveLimit = moveLimit;
            active = new bool[Size * Size]; pieces = new PieceKind[active.Length];
            int count = 0;
            for (int row = 0; row < Size; row++)
            {
                var tokens = board[row].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (mask[row].Length != Size || tokens.Length != Size) throw new ArgumentException("Invalid column count.");
                for (int col = 0; col < Size; col++)
                {
                    int index = row * Size + col;
                    if (mask[row][col] != '0' && mask[row][col] != '1') throw new ArgumentException("Invalid mask.");
                    active[index] = mask[row][col] == '1'; pieces[index] = Parse(tokens[col]);
                    if (active[index] == (pieces[index] == PieceKind.Void)) throw new ArgumentException("Mask and pieces disagree.");
                    if (active[index]) count++;
                }
            }
            if (count < 2) throw new ArgumentException("Board requires active cells.");
        }

        public bool IsActive(CellPosition position) => position.Row >= 0 && position.Column >= 0 && position.Row < Size && position.Column < Size && active[position.Row * Size + position.Column];
        public PieceKind GetInitialKind(CellPosition position) => IsActive(position) ? pieces[position.Row * Size + position.Column] : PieceKind.Void;
        static PieceKind Parse(string token)
        {
            switch (token)
            {
                case "V": return PieceKind.Void;
                case "F": return PieceKind.Factor;
                case "S": return PieceKind.RoundPassenger;
                case "T": return PieceKind.AngularPassenger;
                case "A": return PieceKind.Adapted;
                case "Q": return PieceKind.Squid;
                case "P": return PieceKind.Parent;
                case "C": return PieceKind.Child;
                case "R": return PieceKind.Spore;
                default: throw new ArgumentException($"Unknown piece token '{token}'.");
            }
        }
    }

    public sealed class RuleSettings
    {
        public int SquidInterval { get; }
        public int SporeInterval { get; }
        public int InfluxInterval { get; }
        public int PreviewRows { get; }
        public int ChildGraceSteps { get; }
        public double FactorChance { get; }
        public double SquidChance { get; }
        public double FamilyChance { get; }
        public RuleSettings(int squidInterval = 2, int sporeInterval = 3, int influxInterval = 4, int previewRows = 5, int childGraceSteps = 3, double factorChance = .18, double squidChance = .10, double familyChance = .10)
        {
            if (squidInterval < 1 || sporeInterval < 1 || influxInterval < 1 || previewRows < 1 || childGraceSteps < 0) throw new ArgumentOutOfRangeException(nameof(squidInterval));
            if (factorChance < 0 || squidChance < 0 || familyChance < 0 || factorChance + squidChance > 1 || familyChance > 1) throw new ArgumentOutOfRangeException(nameof(factorChance));
            SquidInterval = squidInterval; SporeInterval = sporeInterval; InfluxInterval = influxInterval; PreviewRows = previewRows; ChildGraceSteps = childGraceSteps;
            FactorChance = factorChance; SquidChance = squidChance; FamilyChance = familyChance;
        }
    }
}
