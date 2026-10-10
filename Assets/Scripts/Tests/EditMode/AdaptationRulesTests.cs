using System;
using System.Linq;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using NUnit.Framework;
using UnityEditor;

namespace BioAdaptStation.Tests
{
    public sealed class AdaptationRulesTests
    {
        static LevelDefinition Level(string[] board, bool influx = false, string[] mask = null)
        {
            return new LevelDefinition(1, "Test", "", mask ?? board.Select(row => new string(row.Split(' ').Select(token => token == "V" ? '0' : '1').ToArray())).ToArray(), board, influx);
        }
        static AdaptationSession Session(string[] board, RuleSettings rules = null, bool influx = false, int seed = 233) => new AdaptationSession(Level(board, influx), rules, seed);
        static readonly CellPosition BottomLeft = new CellPosition(2, 0);
        static readonly CellPosition BottomMiddle = new CellPosition(2, 1);
        static PieceSnapshot At(AdaptationSession session, int row, int col) => session.Snapshot.GetPiece(new CellPosition(row, col));
        static TurnResolution BottomSwap(AdaptationSession session) => session.Swap(BottomLeft, BottomMiddle);

        [TestCase(1, 6, 36)] [TestCase(2, 6, 22)] [TestCase(3, 7, 31)] [TestCase(4, 8, 44)]
        [TestCase(5, 8, 60)] [TestCase(6, 8, 44)] [TestCase(7, 8, 56)] [TestCase(8, 8, 64)] [TestCase(9, 8, 64)]
        public void NineLevelAssetsPreservePrototypeLayout(int number, int size, int count)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/GameResources/Configurations/Levels/Level Catalog.asset");
            Assert.That(catalog, Is.Not.Null); Assert.That(catalog.Count, Is.EqualTo(9));
            var snapshot = new AdaptationSession(catalog.GetLevel(number).CreateDefinition()).Snapshot;
            Assert.That(snapshot.Size, Is.EqualTo(size));
            Assert.That(Enumerable.Range(0, size * size).Count(index => snapshot.IsActive(new CellPosition(index / size, index % size))), Is.EqualTo(count));
            Assert.That(snapshot.WaitingRows.Count, Is.EqualTo(number >= 7 ? 5 : 0));
        }
        [Test]
        public void SwapWithoutTripleIsStillAValidAction()
        {
            var session = Session(new[] { "S T S", "T S T", "S T S" });
            Assert.That(BottomSwap(session).Accepted, Is.True); Assert.That(session.Snapshot.Moves, Is.EqualTo(1));
            Assert.That(At(session, 2, 0).Kind, Is.EqualTo(PieceKind.AngularPassenger));
        }
        [Test]
        public void InvalidSwapDoesNotConsumeAnAction()
        {
            var session = Session(new[] { "A S V", "S T S", "T S T" });
            Assert.That(session.Swap(new CellPosition(0, 0), new CellPosition(0, 1)).Rejection, Is.EqualTo(SwapRejection.Locked));
            Assert.That(session.Swap(new CellPosition(0, 1), new CellPosition(0, 2)).Rejection, Is.EqualTo(SwapRejection.OutsideBoard));
            Assert.That(session.Swap(new CellPosition(0, 1), new CellPosition(2, 1)).Rejection, Is.EqualTo(SwapRejection.NotAdjacent));
            Assert.That(session.Snapshot.Moves, Is.Zero);
        }
        [Test]
        public void AdaptiveKindsCanMixAndPropagateAcrossTheWholeLine()
        {
            var session = Session(new[] { "F A F S", "S T S T", "S T S T", "S T S T" });
            session.Swap(new CellPosition(3, 0), new CellPosition(3, 1));
            Assert.That(At(session, 0, 3).IsAdapted, Is.True);
        }
        [Test]
        public void AGapInterruptsTheTriggerButNotAnAlreadyTriggeredWave()
        {
            var session = Session(new[] { "F F V F F", "S T S T S", "S T S T S", "S T S T S", "S T S T S" });
            var result = session.Swap(new CellPosition(4, 0), new CellPosition(4, 1));
            Assert.That(result.Frames.Any(frame => frame.Kind == FrameKind.Wave), Is.False);
            var triggered = Session(new[] { "F F F V S", "S T S T S", "S T S T S", "S T S T S", "S T S T S" });
            triggered.Swap(new CellPosition(4, 0), new CellPosition(4, 1));
            Assert.That(At(triggered, 0, 4).IsAdapted, Is.True);
        }
        [Test]
        public void ChainContinuesUntilNoNewLinesExist()
        {
            var session = Session(new[] { "F F F S", "S T S F", "S T S F", "S F F S" });
            var result = session.Swap(new CellPosition(1, 0), new CellPosition(1, 1));
            Assert.That(result.Frames.Count(frame => frame.Kind == FrameKind.Wave), Is.GreaterThan(1));
            Assert.That(At(session, 3, 0).IsAdapted, Is.True);
            Assert.That(result.Frames.Where(frame => frame.Kind == FrameKind.Wave).SelectMany(frame => frame.Rows).Distinct().Count(), Is.EqualTo(2));
        }
        [Test]
        public void SporeRequiresTwoDifferentOrientations()
        {
            var session = Session(new[] { "F F F R", "S T S T", "S T S T", "S T S T" });
            session.Swap(new CellPosition(3, 0), new CellPosition(3, 1));
            var spore = At(session, 0, 3); Assert.That(spore.Horizontal, Is.True); Assert.That(spore.Vertical, Is.False); Assert.That(spore.IsAdapted, Is.False);
            var crossing = Session(new[] { "F F F R", "S T S F", "T S T F", "S T S F" });
            crossing.Swap(new CellPosition(3, 0), new CellPosition(3, 1));
            Assert.That(At(crossing, 0, 3).IsAdapted, Is.True);
        }
        [Test]
        public void NewSporesDoNotTickOrInfectAgainInTheirBirthTurn()
        {
            var session = Session(new[] { "R S S", "S S S", "S T S" }, new RuleSettings(sporeInterval: 1));
            var result = BottomSwap(session);
            Assert.That(result.Frames.Count(frame => frame.Kind == FrameKind.SporeBurst), Is.EqualTo(1));
            Assert.That(At(session, 0, 1).Kind, Is.EqualTo(PieceKind.Spore)); Assert.That(At(session, 0, 1).Timer, Is.EqualTo(1));
            Assert.That(At(session, 0, 2).Kind, Is.EqualTo(PieceKind.RoundPassenger));
        }
        [Test]
        public void SporeBurstsAreSimultaneousAndProtectNonOrdinaryPieces()
        {
            var session = Session(new[] { "R F R S", "P C Q S", "S T S S", "S T S T" }, new RuleSettings(sporeInterval: 1, squidInterval: 99));
            var result = session.Swap(new CellPosition(3, 0), new CellPosition(3, 1));
            Assert.That(result.Frames.Count(frame => frame.Kind == FrameKind.SporeBurst), Is.EqualTo(1));
            Assert.That(At(session, 0, 1).Kind, Is.EqualTo(PieceKind.Factor)); Assert.That(At(session, 1, 0).Kind, Is.EqualTo(PieceKind.Parent));
            Assert.That(At(session, 1, 1).Kind, Is.EqualTo(PieceKind.Child)); Assert.That(At(session, 1, 2).Kind, Is.EqualTo(PieceKind.Squid));
        }
        [Test]
        public void FamilySeparationLocksChildAndCountsOncePerEffectiveAction()
        {
            var session = Session(new[] { "P C S", "S T S", "S T S" });
            session.Swap(new CellPosition(0, 0), new CellPosition(1, 0));
            Assert.That(At(session, 0, 1).IsCrying, Is.True); Assert.That(At(session, 0, 1).AwaySteps, Is.EqualTo(1));
            Assert.That(session.Swap(new CellPosition(0, 1), new CellPosition(0, 2)).Rejection, Is.EqualTo(SwapRejection.Locked));
            BottomSwap(session); BottomSwap(session); Assert.That(session.Snapshot.Status, Is.EqualTo(SessionStatus.Playing));
            BottomSwap(session); Assert.That(session.Snapshot.Status, Is.EqualTo(SessionStatus.Lost));
        }
        [Test]
        public void ReunitingBeforeTheFourthCountResetsTheGracePeriod()
        {
            var session = Session(new[] { "P C S", "S T S", "S T S" });
            session.Swap(new CellPosition(0, 0), new CellPosition(1, 0)); BottomSwap(session); BottomSwap(session);
            session.Swap(new CellPosition(1, 0), new CellPosition(0, 0));
            Assert.That(At(session, 0, 1).IsCrying, Is.False); Assert.That(At(session, 0, 1).AwaySteps, Is.Zero);
            Assert.That(session.Snapshot.Status, Is.EqualTo(SessionStatus.Playing));
        }
        [Test]
        public void ParentAdaptationRescuesOnlyItsOwnChild()
        {
            var session = Session(new[] { "F F F P", "S S S C", "P C S S", "S T S T" });
            session.Swap(new CellPosition(3, 0), new CellPosition(3, 1));
            Assert.That(At(session, 1, 3).Kind, Is.EqualTo(PieceKind.Adapted)); Assert.That(At(session, 2, 1).Kind, Is.EqualTo(PieceKind.Child));
        }
        [Test]
        public void SquidsMoveEveryTwoActionsAndNeverSwapFactors()
        {
            var session = Session(new[] { "Q F S", "F F S", "S T S" }); int id = At(session, 0, 0).Id;
            BottomSwap(session); Assert.That(session.Snapshot.GetPiece(new CellPosition(0, 0)).Id, Is.EqualTo(id));
            var second = BottomSwap(session); Assert.That(second.Frames.Any(frame => frame.Kind == FrameKind.Squid), Is.False);
            Assert.That(At(session, 0, 0).Timer, Is.EqualTo(2));
        }
        [Test]
        public void SquidUsesAMovablePassengerInItsThreeByThreeNeighborhood()
        {
            var session = Session(new[] { "Q S S", "A F S", "S T S" }); int id = At(session, 0, 0).Id;
            BottomSwap(session); BottomSwap(session);
            Assert.That(session.Snapshot.TryFindPiece(id, out var position), Is.True); Assert.That(position, Is.EqualTo(new CellPosition(0, 1)));
        }
        [Test]
        public void InfluxPreservesVoidsAndPushesAlongActiveCellsOnly()
        {
            var session = Session(new[] { "V S V", "S T S", "S T S" }, new RuleSettings(influxInterval: 1, factorChance: 1, squidChance: 0, familyChance: 0), true);
            int retained = At(session, 1, 0).Id; BottomSwap(session);
            Assert.That(At(session, 0, 0).Kind, Is.EqualTo(PieceKind.Void)); Assert.That(At(session, 2, 0).Id, Is.EqualTo(retained));
            Assert.That(At(session, 1, 0).Kind, Is.EqualTo(PieceKind.Factor)); Assert.That(session.Snapshot.WaitingRows.Count, Is.EqualTo(5));
        }
        [Test]
        public void BottomSporeBlocksOnlyItsColumnAndRetainsThatPreviewPiece()
        {
            var session = Session(new[] { "S T S", "S T S", "R S T" }, new RuleSettings(influxInterval: 1, sporeInterval: 99), true);
            int top = At(session, 0, 0).Id, preview = session.Snapshot.WaitingRows[0][0].Id;
            session.Swap(new CellPosition(1, 1), new CellPosition(1, 2));
            Assert.That(At(session, 0, 0).Id, Is.EqualTo(top)); Assert.That(session.Snapshot.WaitingRows[0][0].Id, Is.EqualTo(preview));
            Assert.That(session.Snapshot.WaitingRows[0][1].Id, Is.Zero); Assert.That(session.Snapshot.ShiftCount, Is.EqualTo(1));
        }
        [Test]
        public void IncomingSquidsTickWithoutLevelMechanicFlags()
        {
            var session = Session(new[] { "S T S", "S T S", "S T S" }, new RuleSettings(influxInterval: 4, factorChance: 0, squidChance: 1, familyChance: 0), true);
            for (int i = 0; i < 4; i++) BottomSwap(session);
            int squidId = At(session, 0, 0).Id; Assert.That(At(session, 0, 0).Timer, Is.EqualTo(2));
            BottomSwap(session); Assert.That(session.Snapshot.TryFindPiece(squidId, out var position), Is.True); Assert.That(session.Snapshot.GetPiece(position).Timer, Is.EqualTo(1));
        }
        [Test]
        public void NoNewSporeIsGeneratedInThePreview()
        {
            var session = Session(new[] { "S T S", "S T S", "S T S" }, influx: true);
            Assert.That(session.Snapshot.WaitingRows.SelectMany(row => row).Any(piece => piece.Kind == PieceKind.Spore), Is.False);
        }
        [Test]
        public void SnapshotsRemainUnchangedAfterLaterTurns()
        {
            var session = Session(new[] { "S T S", "S T S", "S T S" }, influx: true);
            var snapshot = session.Snapshot; int piece = snapshot.GetPiece(BottomLeft).Id;
            BottomSwap(session); BottomSwap(session);
            Assert.That(snapshot.Moves, Is.Zero); Assert.That(snapshot.GetPiece(BottomLeft).Id, Is.EqualTo(piece));
        }
        [Test]
        public void SeedReproducesQueueAndSpecialMovement()
        {
            var board = new[] { "Q S S", "S T S", "S T S" }; var a = Session(board, influx: true); var b = Session(board, influx: true);
            for (int turn = 0; turn < 8; turn++)
            {
                BottomSwap(a); BottomSwap(b);
                for (int row = 0; row < 3; row++) for (int col = 0; col < 3; col++) Assert.That(At(a, row, col).Id, Is.EqualTo(At(b, row, col).Id));
            }
        }
        [Test]
        public void TerminalSessionsRejectFurtherActions()
        {
            var session = Session(new[] { "F F F S", "A A A A", "A A A A", "A A A A" });
            session.Swap(new CellPosition(0, 0), new CellPosition(0, 1));
            Assert.That(session.Snapshot.Status, Is.EqualTo(SessionStatus.Won));
            Assert.That(BottomSwap(session).Rejection, Is.EqualTo(SwapRejection.Finished));
        }
        [Test]
        public void ChildDoesNotBecomeLostWhileItsParentIsStillWaitingToEnter()
        {
            var session = Session(new[] { "S T S", "S T S", "R S T" }, new RuleSettings(squidInterval: 99, sporeInterval: 99, factorChance: 0, squidChance: 0, familyChance: 1), true, 1);
            for (int i = 0; i < 7; i++) session.Swap(new CellPosition(2, 1), new CellPosition(2, 2));
            Assert.That(session.Snapshot.Status, Is.EqualTo(SessionStatus.Playing));
            Assert.That(At(session, 0, 1).Kind, Is.EqualTo(PieceKind.Child)); Assert.That(At(session, 0, 1).IsAwaitingParent, Is.True);
            Assert.That(At(session, 0, 1).AwaySteps, Is.Zero);
        }
        [Test]
        public void ParentAdaptationAlsoReachesItsChildInABlockedPreviewColumn()
        {
            var session = Session(new[] { "S T S T S", "S T S T S", "S T S T S", "S T S T S", "R S T S T" }, new RuleSettings(squidInterval: 99, sporeInterval: 99, factorChance: 1, squidChance: 0, familyChance: 1), true, 56);
            int childId = session.Snapshot.WaitingRows[0][0].Id;
            Assert.That(session.Snapshot.WaitingRows[0][0].Kind, Is.EqualTo(PieceKind.Child));
            for (int i = 0; i < 4; i++) session.Swap(new CellPosition(4, 3), new CellPosition(4, 4));
            var child = session.Snapshot.WaitingRows.SelectMany(row => row).Single(piece => piece.Id == childId);
            Assert.That(child.IsAdapted, Is.True); Assert.That(child.Kind, Is.EqualTo(PieceKind.Adapted));
        }
        [Test]
        public void InvalidContentAndProbabilitiesFailAtTheirOwner()
        {
            Assert.Throws<ArgumentException>(() => Level(new[] { "S S S", "S S S", "S S S" }, mask: new[] { "000", "111", "111" }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RuleSettings(factorChance: .9, squidChance: .5));
        }
    }
}
