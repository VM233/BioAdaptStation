using System.Collections.Generic;

namespace BioAdaptStation.Domain
{
    internal static class AdaptationRules
    {
        public static void Resolve(BoardState state, List<ResolutionFrame> frames)
        {
            var firedRows = new HashSet<int>(); var firedColumns = new HashSet<int>(); int chain = 0;
            while (true)
            {
                var rows = new List<int>(); var columns = new List<int>();
                for (int line = 0; line < state.Level.Size; line++)
                {
                    if (!firedRows.Contains(line) && HasTriple(state, line, true)) rows.Add(line);
                    if (!firedColumns.Contains(line) && HasTriple(state, line, false)) columns.Add(line);
                }
                if (rows.Count + columns.Count == 0) return;
                chain++; var affected = new HashSet<CellPosition>();
                foreach (int row in rows)
                {
                    firedRows.Add(row);
                    for (int col = 0; col < state.Level.Size; col++) ApplyWave(state, new CellPosition(row, col), true, affected);
                }
                foreach (int col in columns)
                {
                    firedColumns.Add(col);
                    for (int row = 0; row < state.Level.Size; row++) ApplyWave(state, new CellPosition(row, col), false, affected);
                }
                frames.Add(new ResolutionFrame(FrameKind.Wave, state.Capture(), affected, rows, columns, chain));
            }
        }
        static bool HasTriple(BoardState state, int line, bool horizontal)
        {
            int run = 0;
            for (int cell = 0; cell < state.Level.Size; cell++)
            {
                var position = horizontal ? new CellPosition(line, cell) : new CellPosition(cell, line);
                if (state.Level.IsActive(position) && state[position].Snapshot.IsAdaptive) { if (++run >= 3) return true; }
                else run = 0;
            }
            return false;
        }
        static void ApplyWave(BoardState state, CellPosition position, bool horizontal, HashSet<CellPosition> affected)
        {
            if (!state.Level.IsActive(position)) return;
            var piece = state[position]; affected.Add(position);
            switch (piece.Kind)
            {
                case PieceKind.RoundPassenger:
                case PieceKind.AngularPassenger:
                case PieceKind.Squid:
                    piece.Adapt(); break;
                case PieceKind.Spore:
                    if (horizontal) piece.Horizontal = true; else piece.Vertical = true;
                    if (piece.Horizontal && piece.Vertical) piece.Adapt();
                    break;
                case PieceKind.Parent:
                    state.AdaptFamily(piece.FamilyId, affected); break;
                case PieceKind.Child:
                    piece.Adapted = true; break;
            }
        }
    }
}
