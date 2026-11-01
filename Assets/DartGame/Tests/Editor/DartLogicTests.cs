using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace DartGame.Tests
{
    public class BoardGeometryTests
    {
        static Vector2 At(float angle, float radiusMm) => BoardGeometry.PointAt(angle, radiusMm / 1000f);

        [Test]
        public void BullsAreScoredCorrectly()
        {
            Assert.AreEqual(50, BoardGeometry.Score(Vector2.zero).Score);
            Assert.AreEqual(50, BoardGeometry.Score(At(123f, 6f)).Score);
            Assert.AreEqual(25, BoardGeometry.Score(At(200f, 10f)).Score);
            Assert.IsTrue(BoardGeometry.Score(Vector2.zero).IsDouble, "Inner bull counts as double");
        }

        [Test]
        public void SectorOrderMatchesRegulationBoard()
        {
            int[] expected = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
            for (int i = 0; i < expected.Length; i++)
            {
                var hit = BoardGeometry.Score(At(i * 18f, 130f));
                Assert.AreEqual(expected[i], hit.Number, "Sector " + i);
                Assert.AreEqual(1, hit.Multiplier);
            }
        }

        [Test]
        public void RingsAreScoredCorrectly()
        {
            Assert.AreEqual("T20", BoardGeometry.Score(At(0f, 103f)).Label);
            Assert.AreEqual("D20", BoardGeometry.Score(At(0f, 166f)).Label);
            Assert.AreEqual("20", BoardGeometry.Score(At(0f, 50f)).Label);
            Assert.AreEqual("T3", BoardGeometry.Score(At(180f, 103f)).Label);
            Assert.AreEqual("D6", BoardGeometry.Score(At(90f, 166f)).Label);
            Assert.AreEqual("D11", BoardGeometry.Score(At(270f, 166f)).Label);
            Assert.IsTrue(BoardGeometry.Score(At(0f, 180f)).IsMiss, "Outside the double ring scores nothing");
            Assert.IsTrue(BoardGeometry.Score(At(0f, 240f)).IsMiss);
        }

        [Test]
        public void SectorBoundariesAreAtNineDegrees()
        {
            Assert.AreEqual(20, BoardGeometry.Score(At(8.9f, 130f)).Number);
            Assert.AreEqual(1, BoardGeometry.Score(At(9.1f, 130f)).Number);
            Assert.AreEqual(5, BoardGeometry.Score(At(350.9f, 130f)).Number);
            Assert.AreEqual(20, BoardGeometry.Score(At(351.1f, 130f)).Number);
        }

        [Test]
        public void TargetPointsScoreTheirTarget()
        {
            for (int n = 1; n <= 20; n++)
            {
                Assert.AreEqual("T" + n, BoardGeometry.Score(BoardGeometry.TargetPoint(n, 3)).Label);
                Assert.AreEqual("D" + n, BoardGeometry.Score(BoardGeometry.TargetPoint(n, 2)).Label);
                Assert.AreEqual(n.ToString(), BoardGeometry.Score(BoardGeometry.TargetPoint(n, 1)).Label);
            }
            Assert.AreEqual("Bull", BoardGeometry.Score(BoardGeometry.TargetPoint(HitResult.Double(25))).Label);
            Assert.AreEqual("25", BoardGeometry.Score(BoardGeometry.TargetPoint(HitResult.Single(25))).Label);
        }

        [Test]
        public void WireDistanceFindsRingAndRadialWires()
        {
            float d = BoardGeometry.DistanceToNearestWire(At(40f, 107.3f), out Vector2 away);
            Assert.AreEqual(0.0003, d, 0.00005);
            Assert.Greater(Vector2.Dot(away, At(40f, 1f).normalized), 0.99f);

            // 1 mm clockwise of the 20/1 boundary at r = 130 mm.
            float angle = 9f + Mathf.Rad2Deg * (0.001f / 0.13f);
            d = BoardGeometry.DistanceToNearestWire(At(angle, 130f), out away);
            Assert.AreEqual(0.001, d, 0.00005);
            Assert.Greater(away.x, 0.9f, "Away direction points clockwise (towards the 1)");
        }
    }

    public class CheckoutTests
    {
        [Test]
        public void ClassicCheckouts()
        {
            Assert.AreEqual("T20  T20  Bull", Checkout.Format(Checkout.Suggest(170, 3, OutMode.DoubleOut)));
            Assert.AreEqual("D16", Checkout.Format(Checkout.Suggest(32, 3, OutMode.DoubleOut)));
            Assert.AreEqual("T20  D20", Checkout.Format(Checkout.Suggest(100, 3, OutMode.DoubleOut)));
            Assert.AreEqual("T19  D12", Checkout.Format(Checkout.Suggest(81, 3, OutMode.DoubleOut)));
            Assert.AreEqual("T20  T20  D10", Checkout.Format(Checkout.Suggest(140, 3, OutMode.DoubleOut)));
            Assert.AreEqual("T20  T19  Bull", Checkout.Format(Checkout.Suggest(167, 3, OutMode.DoubleOut)));
        }

        [Test]
        public void ImpossibleCheckouts()
        {
            foreach (int bogey in new[] { 169, 168, 166, 165, 163, 162, 159 })
                Assert.IsNull(Checkout.Suggest(bogey, 3, OutMode.DoubleOut), bogey + " has no checkout");
            Assert.IsNull(Checkout.Suggest(101, 1, OutMode.DoubleOut));
            Assert.IsNull(Checkout.Suggest(1, 3, OutMode.DoubleOut));
        }

        [Test]
        public void EveryRouteAddsUpAndEndsCorrectly()
        {
            for (int rest = 2; rest <= 170; rest++)
            {
                for (int darts = 1; darts <= 3; darts++)
                {
                    var route = Checkout.Suggest(rest, darts, OutMode.DoubleOut);
                    if (route == null) continue;
                    int sum = 0;
                    foreach (var h in route) sum += h.Score;
                    Assert.AreEqual(rest, sum);
                    Assert.LessOrEqual(route.Count, darts);
                    Assert.IsTrue(route[route.Count - 1].IsDouble);
                }
            }
        }
    }

    public class GameModeTests
    {
        static MatchSettings Settings(GameType type, int players = 2)
        {
            var s = new MatchSettings { type = type, legsToWin = 1 };
            for (int i = 0; i < players; i++) s.players.Add(new PlayerSetup { name = "P" + i });
            return s;
        }

        [Test]
        public void X01ScoresAndSwitchesPlayer()
        {
            var game = GameMode.Create(Settings(GameType.X501));
            game.Begin();
            game.RegisterDart(HitResult.Treble(20), Vector2.zero);
            game.RegisterDart(HitResult.Treble(20), Vector2.zero);
            var r = game.RegisterDart(HitResult.Treble(20), Vector2.zero);
            Assert.AreEqual(DartOutcome.VisitComplete, r.Outcome);
            Assert.AreEqual(321, game.Players[0].Remaining);
            Assert.AreEqual(1, game.Players[0].Stats.Count180);
            game.NextPlayer();
            Assert.AreEqual(1, game.CurrentIndex);
        }

        [Test]
        public void X01BustRestoresScore()
        {
            var game = GameMode.Create(Settings(GameType.X301));
            game.Begin();
            var p = game.Players[0];
            p.Remaining = 40;
            game.RegisterDart(HitResult.Single(20), Vector2.zero);
            Assert.AreEqual(20, p.Remaining);
            var r = game.RegisterDart(HitResult.Treble(20), Vector2.zero);
            Assert.AreEqual(DartOutcome.Bust, r.Outcome);
            Assert.AreEqual(40, p.Remaining);
            Assert.AreEqual(0, game.VisitScore);
        }

        [Test]
        public void X01NeedsDoubleToFinish()
        {
            var game = GameMode.Create(Settings(GameType.X501));
            game.Begin();
            var p = game.Players[0];
            p.Remaining = 20;
            var r = game.RegisterDart(HitResult.Single(20), Vector2.zero);
            Assert.AreEqual(DartOutcome.Bust, r.Outcome, "Single finish is a bust in double out");
            game.NextPlayer();
            game.NextPlayer();
            r = game.RegisterDart(HitResult.Single(18), Vector2.zero);
            Assert.AreEqual(DartOutcome.Continue, r.Outcome, "Leaving 2 is fine");
            Assert.AreEqual(2, p.Remaining);
            r = game.RegisterDart(HitResult.Single(1), Vector2.zero);
            Assert.AreEqual(DartOutcome.Bust, r.Outcome, "Leaving 1 is a bust in double out");
            Assert.AreEqual(20, p.Remaining);
        }

        [Test]
        public void X01CheckoutWinsMatch()
        {
            var game = GameMode.Create(Settings(GameType.X501));
            game.Begin();
            game.Players[0].Remaining = 40;
            var r = game.RegisterDart(HitResult.Double(20), Vector2.zero);
            Assert.AreEqual(DartOutcome.MatchWon, r.Outcome);
            Assert.IsTrue(game.IsFinished);
            Assert.AreEqual(game.Players[0], game.Winner);
            Assert.AreEqual(40, game.Players[0].Stats.HighestCheckout);
        }

        [Test]
        public void DoubleInIgnoresDartsUntilDouble()
        {
            var s = Settings(GameType.X501);
            s.inMode = InMode.DoubleIn;
            var game = GameMode.Create(s);
            game.Begin();
            game.RegisterDart(HitResult.Treble(20), Vector2.zero);
            Assert.AreEqual(501, game.Players[0].Remaining);
            game.RegisterDart(HitResult.Double(10), Vector2.zero);
            Assert.AreEqual(481, game.Players[0].Remaining);
        }

        [Test]
        public void CricketMarksAndPoints()
        {
            var game = (CricketMode)GameMode.Create(Settings(GameType.Cricket));
            game.Begin();
            var p = game.Players[0];
            game.RegisterDart(HitResult.Treble(20), Vector2.zero);
            Assert.AreEqual(3, p.CricketMarks[0]);
            Assert.AreEqual(0, p.CricketPoints);
            game.RegisterDart(HitResult.Double(20), Vector2.zero);
            Assert.AreEqual(40, p.CricketPoints);
            game.RegisterDart(HitResult.Single(5), Vector2.zero);
            Assert.AreEqual(40, p.CricketPoints);
        }

        [Test]
        public void AroundTheClockAdvances()
        {
            var game = GameMode.Create(Settings(GameType.AroundTheClock, 1));
            game.Begin();
            game.RegisterDart(HitResult.Single(1), Vector2.zero);
            game.RegisterDart(HitResult.Treble(2), Vector2.zero);
            game.RegisterDart(HitResult.Single(5), Vector2.zero);
            Assert.AreEqual("3", game.MainScore(game.Players[0]));
        }

        [Test]
        public void CpuTakesCheckoutRoute()
        {
            var game = GameMode.Create(Settings(GameType.X501));
            game.Begin();
            game.Players[0].Remaining = 100;
            Assert.AreEqual("T20", game.CpuTarget(game.Players[0]).Label);
            game.Players[0].Remaining = 32;
            Assert.AreEqual("D16", game.CpuTarget(game.Players[0]).Label);
        }

        static void Visit(GameMode game, params HitResult[] darts)
        {
            foreach (var d in darts) game.RegisterDart(d, Vector2.zero);
            if (!game.IsFinished && game.RoundLimitWinner == null) game.NextPlayer();
        }

        [Test]
        public void ShanghaiCountsOnlyTheRoundNumber()
        {
            var game = (ShanghaiMode)GameMode.Create(Settings(GameType.Shanghai));
            game.Begin();
            Assert.AreEqual(1, game.TargetNumber);
            Visit(game, HitResult.Treble(1), HitResult.Single(20), HitResult.Double(1));
            Assert.AreEqual(5, game.Players[0].GamePoints, "T1 + D1, the 20 does not count");
            Visit(game, HitResult.Single(1), HitResult.Single(1), HitResult.Miss);
            Assert.AreEqual(2, game.Players[1].GamePoints);
            Assert.AreEqual(2, game.TargetNumber, "Round 2 is played on the 2");
            Visit(game, HitResult.Treble(2), HitResult.Treble(1), HitResult.Miss);
            Assert.AreEqual(11, game.Players[0].GamePoints);
        }

        [Test]
        public void ShanghaiWinsAtOnce()
        {
            var game = GameMode.Create(Settings(GameType.Shanghai));
            game.Begin();
            game.RegisterDart(HitResult.Single(1), Vector2.zero);
            game.RegisterDart(HitResult.Treble(1), Vector2.zero);
            var r = game.RegisterDart(HitResult.Double(1), Vector2.zero);
            Assert.AreEqual(DartOutcome.MatchWon, r.Outcome);
            Assert.AreEqual("SHANGHAI!", r.Message);
            Assert.AreEqual(game.Players[0], game.Winner);
        }

        [Test]
        public void ShanghaiMostPointsWinAfterLastRound()
        {
            var game = GameMode.Create(Settings(GameType.Shanghai));
            game.Begin();
            for (int round = 1; round <= 7; round++)
            {
                Visit(game, HitResult.Single(round), HitResult.Miss, HitResult.Miss);
                Visit(game, HitResult.Treble(round), HitResult.Miss, HitResult.Miss);
            }
            Assert.IsNotNull(game.RoundLimitWinner, "After round 7 the game is over");
            Assert.AreEqual(game.Players[1], game.RoundLimitWinner);
            Assert.AreEqual(DartOutcome.MatchWon, game.AwardRoundLimitLeg());
            Assert.AreEqual(game.Players[1], game.Winner);
            Assert.AreEqual(84, game.Players[1].GamePoints);
        }

        [Test]
        public void ShanghaiCpuGoesForTheMissingBed()
        {
            var game = GameMode.Create(Settings(GameType.Shanghai, 1));
            game.Begin();
            game.RegisterDart(HitResult.Treble(1), Vector2.zero);
            game.RegisterDart(HitResult.Single(1), Vector2.zero);
            Assert.AreEqual("D1", game.CpuTarget(game.Players[0]).Label);
        }

        [Test]
        public void Bobs27AddsAndSubtracts()
        {
            var game = GameMode.Create(Settings(GameType.Bobs27, 1));
            game.Begin();
            var p = game.Players[0];
            Assert.AreEqual(27, p.GamePoints);
            Visit(game, HitResult.Double(1), HitResult.Single(1), HitResult.Double(1));
            Assert.AreEqual(31, p.GamePoints, "Two hits on D1 = +4");
            game.RegisterDart(HitResult.Single(2), Vector2.zero);
            game.RegisterDart(HitResult.Double(3), Vector2.zero);
            var r = game.RegisterDart(HitResult.Miss, Vector2.zero);
            Assert.AreEqual(DartOutcome.VisitComplete, r.Outcome);
            Assert.AreEqual(27, p.GamePoints, "No D2 in round 2 = -4");
            Assert.AreEqual(-4, game.VisitScore);
            Assert.IsFalse(string.IsNullOrEmpty(r.Message));
        }

        [Test]
        public void Bobs27PlayerIsOutAtZero()
        {
            var game = GameMode.Create(Settings(GameType.Bobs27, 1));
            game.Begin();
            var p = game.Players[0];
            // 27 - 2 - 4 - 6 - 8 = 7, then -10 in round 5.
            for (int i = 0; i < 4; i++) Visit(game, HitResult.Miss, HitResult.Miss, HitResult.Miss);
            Assert.AreEqual(7, p.GamePoints);
            Assert.IsFalse(p.IsOut);
            Visit(game, HitResult.Miss, HitResult.Miss, HitResult.Miss);
            Assert.IsTrue(p.IsOut);
            Assert.IsNotNull(game.RoundLimitWinner, "The single player game ends when the player is out");
            Assert.AreEqual(DartOutcome.MatchWon, game.AwardRoundLimitLeg());
        }

        [Test]
        public void Bobs27SkipsPlayersThatAreOut()
        {
            var game = GameMode.Create(Settings(GameType.Bobs27, 2));
            game.Begin();
            var a = game.Players[0];
            var b = game.Players[1];
            a.GamePoints = 1;
            Visit(game, HitResult.Miss, HitResult.Miss, HitResult.Miss); // a is out
            Assert.IsTrue(a.IsOut);
            Visit(game, HitResult.Double(1), HitResult.Miss, HitResult.Miss); // b, round 1
            Assert.AreEqual(1, game.CurrentIndex, "a is skipped");
            Assert.AreEqual(2, game.Round);
            Assert.AreEqual("D2", game.CpuTarget(b).Label);
        }

        [Test]
        public void Bobs27EndsWithTheBull()
        {
            var game = GameMode.Create(Settings(GameType.Bobs27, 1));
            game.Begin();
            var p = game.Players[0];
            for (int round = 1; round <= 20; round++)
                Visit(game, HitResult.Double(round), HitResult.Miss, HitResult.Miss);
            Assert.AreEqual("Bull", game.CpuTarget(p).Label);
            Assert.IsNull(game.RoundLimitWinner);
            Visit(game, HitResult.Double(25), HitResult.Double(25), HitResult.Miss);
            Assert.AreEqual(27 + 420 + 100, p.GamePoints);
            Assert.AreEqual(p, game.RoundLimitWinner);
        }
    }

    public class DartPhysicsTests
    {
        [Test]
        public void PresetWeightsAreRealistic()
        {
            foreach (var d in DartCatalog.CreatePresets())
            {
                var m = DartPhysicalModel.Compute(d);
                Assert.Greater(m.NominalWeightGrams, 14f, d.name);
                Assert.Less(m.NominalWeightGrams, 32f, d.name);
                Assert.Greater(m.Length, 0.12f, d.name);
                Assert.Less(m.Length, 0.18f, d.name);
                // Centre of mass must be in the barrel.
                Assert.Greater(m.CenterOfMass, m.TipEnd, d.name);
                Assert.Less(m.CenterOfMass, m.BarrelEnd, d.name);
            }
        }

        [Test]
        public void WebsitePresetsHaveTheirWebsiteWeights()
        {
            var expected = new Dictionary<string, float>
            {
                { "Torpedo Pro", 22f }, { "Stealth", 24f }, { "Goldfinger", 23f }, { "Old School", 20f }, { "Ice", 21f }
            };
            var presets = DartCatalog.CreateWebsitePresets();
            Assert.AreEqual(expected.Count, presets.Count);
            foreach (var d in presets)
                Assert.AreEqual(expected[d.name], DartPhysicalModel.Compute(d).NominalWeightGrams, 0.25f, d.name);
        }

        [Test]
        public void ProPresetsHaveTheirWeightsAndChangedNames()
        {
            var expected = new Dictionary<string, float>
            {
                { "Luke Lidler", 23f }, { "Mike van Gerben", 23f }, { "Phil Tayler", 26f }, { "Gerwin Preis", 23f }, { "Peter Rite", 22f },
                { "Luke Humfrey", 24f }, { "Mike Smyth", 23f }, { "Fallon Shamrock", 20f }, { "Ray van Barnfeld", 23f }
            };
            var presets = DartCatalog.CreateProPresets();
            Assert.AreEqual(expected.Count, presets.Count);
            foreach (var d in presets)
            {
                Assert.AreEqual(expected[d.name], DartPhysicalModel.Compute(d).NominalWeightGrams, 0.25f, d.name);
                Assert.LessOrEqual(d.name.Length, 24, d.name);
            }
        }

        [Test]
        public void PresetNamesAreUnique()
        {
            var names = new HashSet<string>();
            foreach (var d in DartCatalog.CreatePresets())
                Assert.IsTrue(names.Add(d.name), "Duplicate preset " + d.name);
        }

        [Test]
        public void HeavierMaterialIsHeavier()
        {
            var a = new DartDesign { barrelMaterial = BarrelMaterial.Brass };
            var b = new DartDesign { barrelMaterial = BarrelMaterial.Tungsten97 };
            Assert.Greater(DartPhysicalModel.Compute(b).Mass, DartPhysicalModel.Compute(a).Mass * 1.8f);
        }

        [Test]
        public void SolverHitsTarget()
        {
            var model = DartPhysicalModel.Compute(new DartDesign());
            var release = new Vector3(0.04f, 1.66f, -1.85f);
            var target = new Vector3(0.05f, 1.80f, 0f);
            var v = LaunchSolver.SolveVelocity(model, release, target, 6f);
            var p = LaunchSolver.Predict(model, release, v, Quaternion.LookRotation(v), Vector3.zero, 0f);
            Assert.IsTrue(p.Reached);
            Assert.AreEqual(target.x, p.TipPoint.x, 0.0005);
            Assert.AreEqual(target.y, p.TipPoint.y, 0.0005);
            Assert.AreEqual(6f, v.magnitude, 0.001);
        }

        [Test]
        public void FlightsStabiliseTheDart()
        {
            var model = DartPhysicalModel.Compute(new DartDesign());
            var sim = new DartFlightSimulator(model);
            var v = new Vector3(0f, 0.5f, 6f);
            sim.Reset(new Vector3(0f, 1.7f, -2f), v, Quaternion.AngleAxis(-8f, Vector3.right) * Quaternion.LookRotation(v), Vector3.zero);
            for (int i = 0; i < 600; i++) sim.Step();
            Assert.Less(sim.AngleOfAttack, 4f, "Angle of attack must decay");
        }

        [Test]
        public void DesignSurvivesJsonRoundTrip()
        {
            var d = DartCatalog.CreatePresets()[1];
            var copy = d.Clone();
            Assert.AreEqual(d.name, copy.name);
            Assert.AreEqual(d.barrelShape, copy.barrelShape);
            Assert.AreEqual(d.flightColorB, copy.flightColorB);
            Assert.AreEqual(d.id, copy.id);
            Assert.AreNotEqual(d.id, d.CloneWithNewId().id);
        }
    }

    public class ImpactTests
    {
        [Test]
        public void CleanHitsStickWhereTheyLand()
        {
            var p = BoardGeometry.TargetPoint(20, 3);
            var d = ImpactResolver.Resolve(p, 10f, 0.4f, new Rng(1));
            Assert.IsFalse(d.BounceOut);
            Assert.AreEqual(p.x, d.Point.x, 1e-6);
            Assert.AreEqual(p.y, d.Point.y, 1e-6);
        }

        [Test]
        public void GlancingHitsBounceOut()
        {
            Assert.IsTrue(ImpactResolver.Resolve(BoardGeometry.TargetPoint(20, 1), 75f, 0.4f, new Rng(1)).BounceOut);
        }

        [Test]
        public void WireHitsBounceOrSlideIntoABed()
        {
            var rng = new Rng(7);
            int bounces = 0, slides = 0;
            for (int i = 0; i < 2000; i++)
            {
                // Right on top of the treble ring's outer wire, random angle around the board.
                float angle = rng.Range(0f, 360f);
                float r = BoardGeometry.TrebleOuterRadius + rng.Range(-0.0006f, 0.0006f);
                var p = BoardGeometry.PointAt(angle, r);
                var d = ImpactResolver.Resolve(p, 12f, 0.4f, rng);
                if (d.BounceOut) { bounces++; continue; }
                slides++;
                float wire = BoardGeometry.DistanceToNearestWire(d.Point, out _);
                Assert.GreaterOrEqual(wire, BoardGeometry.WireRadius, "Point must end up beside the wire");
            }
            Assert.Greater(bounces, 20, "Some darts bounce out");
            Assert.Greater(slides, bounces, "Most wire hits still stick");
        }

        [Test]
        public void HeavierThrowsBounceLess()
        {
            int Count(float energy)
            {
                var rng = new Rng(3);
                int n = 0;
                for (int i = 0; i < 3000; i++)
                {
                    var p = BoardGeometry.PointAt(rng.Range(0f, 360f), BoardGeometry.DoubleInnerRadius + rng.Range(-0.0003f, 0.0003f));
                    if (ImpactResolver.Resolve(p, 10f, energy, rng).BounceOut) n++;
                }
                return n;
            }
            Assert.Greater(Count(0.25f), Count(0.6f));
        }
    }
}

