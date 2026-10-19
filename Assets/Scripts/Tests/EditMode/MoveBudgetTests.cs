using System.Linq;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using NUnit.Framework;
using UnityEditor;

namespace BioAdaptStation.Tests
{
    public sealed class MoveBudgetTests
    {
        static LevelDefinition Level(string[] rows, int limit)
        {
            return new LevelDefinition(1, "Budget", "", rows.Select(row => new string('1', rows.Length)).ToArray(), rows, false, limit);
        }
        static readonly CellPosition A = new CellPosition(2, 0);
        static readonly CellPosition B = new CellPosition(2, 1);

        [TestCase(1, 8)] [TestCase(2, 10)] [TestCase(3, 12)] [TestCase(4, 12)] [TestCase(5, 24)]
        [TestCase(6, 45)] [TestCase(7, 30)] [TestCase(8, 30)] [TestCase(9, 10)]
        public void CampaignUsesTheRequestedMoveLimits(int number, int limit)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/GameResources/Configurations/Levels/Level Catalog.asset");
            var session = new AdaptationSession(catalog.GetLevel(number).CreateDefinition());
            Assert.That(session.Snapshot.MoveLimit, Is.EqualTo(limit));
            Assert.That(session.Snapshot.MovesRemaining, Is.EqualTo(limit));
        }
        [Test]
        public void FailedCommandsDoNotSpendTheBudget()
        {
            var session = new AdaptationSession(Level(new[] { "A S T", "S T S", "T S T" }, 2));
            Assert.That(session.Swap(new CellPosition(0, 0), new CellPosition(0, 1)).Rejection, Is.EqualTo(SwapRejection.Locked));
            Assert.That(session.Swap(new CellPosition(-1, 0), A).Rejection, Is.EqualTo(SwapRejection.OutsideBoard));
            Assert.That(session.Swap(new CellPosition(0, 1), B).Rejection, Is.EqualTo(SwapRejection.NotAdjacent));
            Assert.That(session.Snapshot.MovesRemaining, Is.EqualTo(2));
        }
        [Test]
        public void TheFinalPermittedActionSettlesBeforeLosingAndCannotBeRepeated()
        {
            var session = new AdaptationSession(Level(new[] { "S T S", "T S T", "S T S" }, 2));
            session.Swap(A, B);
            Assert.That(session.Snapshot.Status, Is.EqualTo(SessionStatus.Playing));
            Assert.That(session.Snapshot.MovesRemaining, Is.EqualTo(1));
            var result = session.Swap(A, B);
            Assert.That(result.Frames.Last().Kind, Is.EqualTo(FrameKind.Settled));
            Assert.That(result.FinalSnapshot.Status, Is.EqualTo(SessionStatus.Lost));
            Assert.That(result.FinalSnapshot.Failure, Is.EqualTo(SessionFailure.MoveLimit));
            Assert.That(result.FinalSnapshot.MovesRemaining, Is.Zero);
            Assert.That(session.Swap(A, B).Rejection, Is.EqualTo(SwapRejection.Finished));
            Assert.That(session.Snapshot.Moves, Is.EqualTo(2));
        }
        [Test]
        public void WinningOnTheLastMoveTakesPriorityOverBudgetFailure()
        {
            var session = new AdaptationSession(Level(new[] { "F F F S", "A A A A", "A A A A", "A A A A" }, 1));
            var result = session.Swap(new CellPosition(0, 0), new CellPosition(0, 1));
            Assert.That(result.Frames.Any(frame => frame.Kind == FrameKind.Wave), Is.True);
            Assert.That(result.FinalSnapshot.MovesRemaining, Is.Zero);
            Assert.That(result.FinalSnapshot.AdaptationRate, Is.EqualTo(1));
            Assert.That(result.FinalSnapshot.Status, Is.EqualTo(SessionStatus.Won));
            Assert.That(result.FinalSnapshot.Failure, Is.EqualTo(SessionFailure.None));
        }
        [Test]
        public void AChildLostOnTheLastMoveRetainsTheCorrectFailureReason()
        {
            var session = new AdaptationSession(Level(new[] { "P C S", "S T S", "S T S" }, 4));
            session.Swap(new CellPosition(0, 0), new CellPosition(1, 0));
            session.Swap(A, B); session.Swap(A, B); session.Swap(A, B);
            Assert.That(session.Snapshot.MovesRemaining, Is.Zero);
            Assert.That(session.Snapshot.Failure, Is.EqualTo(SessionFailure.ChildLost));
        }
    }
}
