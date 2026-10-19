using System.Collections.Generic;

namespace BioAdaptStation.Domain
{
    internal static class FamilyRules
    {
        public static void Evaluate(BoardState state, List<ResolutionFrame> frames, bool countStep)
        {
            var changed = new List<CellPosition>();
            foreach (var position in state.Positions)
            {
                var child = state[position]; if (child.Kind != PieceKind.Child) continue;
                bool parentPresent = state.TryFindFamily(child.FamilyId, PieceKind.Parent, out var parent);
                bool awaiting = !parentPresent && state.IsParentWaiting(child.FamilyId);
                if (child.AwaitingParent != awaiting) changed.Add(position);
                child.AwaitingParent = awaiting;
                bool adjacent = parentPresent && position.Distance(parent) == 1;
                if (awaiting)
                {
                    if (child.Crying || child.AwaySteps != 0) changed.Add(position);
                    child.Crying = false; child.AwaySteps = 0; continue;
                }
                if (adjacent)
                {
                    if (child.Crying || child.AwaySteps != 0) changed.Add(position);
                    child.Crying = false; child.AwaySteps = 0; continue;
                }
                if (!child.Crying) { child.Crying = true; child.AwaySteps = 0; changed.Add(position); }
                if (!countStep) continue;
                child.AwaySteps++; if (!changed.Contains(position)) changed.Add(position);
                if (child.AwaySteps > state.Rules.ChildGraceSteps)
                {
                    state.Status = SessionStatus.Lost; state.Failure = SessionFailure.ChildLost;
                    state.FailureReason = $"家庭 {child.FamilyId} 的孩子离开家长超过 {state.Rules.ChildGraceSteps} 步。";
                    break;
                }
            }
            if (changed.Count > 0) frames.Add(new ResolutionFrame(FrameKind.Family, state.Capture(), changed));
        }
    }
}
