using System;
using System.Collections.Generic;

namespace BioAdaptStation.Domain
{
    public sealed class AdaptationSession
    {
        readonly BoardState state;
        public SessionSnapshot Snapshot => state.Capture();
        public AdaptationSession(LevelDefinition level, RuleSettings rules = null, int seed = 1)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            state = new BoardState(level, rules ?? new RuleSettings(), seed);
            FamilyRules.Evaluate(state, new List<ResolutionFrame>(), false);
        }
        public TurnResolution Swap(CellPosition a, CellPosition b)
        {
            var frames = new List<ResolutionFrame>();
            var rejection = Validate(a, b);
            if (rejection != SwapRejection.None) return new TurnResolution(rejection, frames, state.Capture());
            state.Swap(a, b); state.Moves++;
            frames.Add(new ResolutionFrame(FrameKind.Swap, state.Capture(), new[] { a, b }));
            FamilyRules.Evaluate(state, frames, false);
            AdaptationRules.Resolve(state, frames);
            FamilyRules.Evaluate(state, frames, false);
            SpecialPassengerRules.TickSquids(state, frames);
            SpecialPassengerRules.TickSpores(state, frames);
            InfluxRules.Advance(state, frames);
            FamilyRules.Evaluate(state, frames, true);
            if (state.Status == SessionStatus.Playing)
            {
                bool complete = true;
                foreach (var position in state.Positions)
                {
                    var piece = state[position].Snapshot;
                    if (piece.IsPassenger && !piece.IsAdapted) { complete = false; break; }
                }
                if (complete) state.Status = SessionStatus.Won;
                else if (state.Level.MoveLimit > 0 && state.Moves >= state.Level.MoveLimit)
                {
                    state.Status = SessionStatus.Lost;
                    state.Failure = SessionFailure.MoveLimit;
                    state.FailureReason = $"已用完本关的 {state.Level.MoveLimit} 次行动。";
                }
            }
            var snapshot = state.Capture(); frames.Add(new ResolutionFrame(FrameKind.Settled, snapshot));
            return new TurnResolution(SwapRejection.None, frames, snapshot);
        }
        SwapRejection Validate(CellPosition a, CellPosition b)
        {
            if (state.Status != SessionStatus.Playing) return SwapRejection.Finished;
            if (!state.Level.IsActive(a) || !state.Level.IsActive(b)) return SwapRejection.OutsideBoard;
            if (a.Distance(b) != 1) return SwapRejection.NotAdjacent;
            if (!state[a].Snapshot.IsMovable || !state[b].Snapshot.IsMovable) return SwapRejection.Locked;
            return SwapRejection.None;
        }
    }
}
