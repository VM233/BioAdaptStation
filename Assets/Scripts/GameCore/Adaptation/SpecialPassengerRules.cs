using System.Collections.Generic;

namespace BioAdaptStation.Domain
{
    internal static class SpecialPassengerRules
    {
        public static void TickSquids(BoardState state, List<ResolutionFrame> frames)
        {
            var due = new List<int>();
            foreach (var position in state.Positions)
            {
                var piece = state[position];
                if (piece.Kind == PieceKind.Squid && piece.CreatedAtMove != state.Moves && --piece.Timer <= 0) due.Add(piece.Id);
            }
            foreach (int id in due)
            {
                if (!state.TryFind(id, out var position) || state[position].Kind != PieceKind.Squid) continue;
                var squid = state[position]; var choices = new List<CellPosition>();
                for (int row = position.Row - 1; row <= position.Row + 1; row++) for (int col = position.Column - 1; col <= position.Column + 1; col++)
                {
                    var target = new CellPosition(row, col);
                    if (target == position || !state.Level.IsActive(target)) continue;
                    var snapshot = state[target].Snapshot;
                    if (snapshot.IsMovable && snapshot.IsPassenger) choices.Add(target);
                }
                squid.Timer = state.Rules.SquidInterval; squid.CreatedAtMove = state.Moves;
                if (choices.Count == 0) continue;
                var destination = choices[state.Random.Next(choices.Count)]; state.Swap(position, destination);
                frames.Add(new ResolutionFrame(FrameKind.Squid, state.Capture(), new[] { position, destination }));
                FamilyRules.Evaluate(state, frames, false);
            }
        }
        public static void TickSpores(BoardState state, List<ResolutionFrame> frames)
        {
            var centers = new List<CellPosition>(); var area = new HashSet<CellPosition>();
            foreach (var position in state.Positions)
            {
                var piece = state[position];
                if (piece.Kind == PieceKind.Spore && piece.CreatedAtMove != state.Moves && --piece.Timer <= 0) centers.Add(position);
            }
            if (centers.Count == 0) return;
            foreach (var center in centers)
            {
                for (int row = center.Row - 1; row <= center.Row + 1; row++) for (int col = center.Column - 1; col <= center.Column + 1; col++)
                {
                    var position = new CellPosition(row, col); if (state.Level.IsActive(position)) area.Add(position);
                }
            }
            foreach (var position in area)
            {
                var piece = state[position];
                if (piece.Kind != PieceKind.RoundPassenger && piece.Kind != PieceKind.AngularPassenger) continue;
                piece.Kind = PieceKind.Spore; piece.Appearance = PieceKind.Spore; piece.Timer = state.Rules.SporeInterval;
                piece.Horizontal = false; piece.Vertical = false; piece.CreatedAtMove = state.Moves;
            }
            foreach (var center in centers) { state[center].Timer = state.Rules.SporeInterval; state[center].CreatedAtMove = state.Moves; }
            frames.Add(new ResolutionFrame(FrameKind.SporeBurst, state.Capture(), area));
        }
    }
}
