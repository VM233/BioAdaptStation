using System.Collections.Generic;

namespace BioAdaptStation.Domain
{
    internal static class InfluxRules
    {
        public static void Advance(BoardState state, List<ResolutionFrame> frames)
        {
            if (!state.Level.HasInflux || state.Moves % state.Rules.InfluxInterval != 0) return;
            var affected = new List<CellPosition>(); state.EnsureQueue();
            for (int col = 0; col < state.Level.Size; col++)
            {
                var lane = new List<CellPosition>();
                for (int row = 0; row < state.Level.Size; row++)
                {
                    var position = new CellPosition(row, col); if (state.Level.IsActive(position)) lane.Add(position);
                }
                if (lane.Count == 0) continue;
                var bottom = lane[lane.Count - 1];
                if (state[bottom].Kind == PieceKind.Spore) continue;
                var incoming = state.TakeIncoming(col);
                for (int index = lane.Count - 1; index > 0; index--) state[lane[index]] = state[lane[index - 1]];
                state[lane[0]] = incoming; affected.AddRange(lane);
            }
            state.ShiftCount++; state.CompactQueue();
            frames.Add(new ResolutionFrame(FrameKind.Influx, state.Capture(), affected));
            FamilyRules.Evaluate(state, frames, false); AdaptationRules.Resolve(state, frames);
        }
    }
}
