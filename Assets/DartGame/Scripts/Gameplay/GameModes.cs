using System;
using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    public enum PlayerKind
    {
        Human,
        Cpu
    }

    public enum GameType
    {
        X501,
        X301,
        X701,
        Cricket,
        AroundTheClock,
        Training,
        Shanghai,
        Bobs27
    }

    [Serializable]
    public class PlayerSetup
    {
        public string name = "Spieler";
        public PlayerKind kind = PlayerKind.Human;
        public int cpuLevel = 3;
        public string dartId = "";
    }

    [Serializable]
    public class MatchSettings
    {
        public GameType type = GameType.X501;
        public InMode inMode = InMode.StraightIn;
        public OutMode outMode = OutMode.DoubleOut;
        public int legsToWin = 1;
        /// <summary>Shanghai: 7 (numbers 1-7) or 20 rounds (1-20).</summary>
        public int rounds = 7;
        public List<PlayerSetup> players = new List<PlayerSetup>();
    }

    public class PlayerStats
    {
        public int Darts;
        public int Points;
        public int Visits;
        public int HighestVisit;
        public int Count180;
        public int Count140;
        public int Count100;
        public int CheckoutAttempts;
        public int Checkouts;
        public int HighestCheckout;
        public int First9Darts;
        public int First9Points;
        public int Marks;      // cricket
        public int Hits;       // around the clock / training "useful" darts
        public readonly List<Vector2> HitPositions = new List<Vector2>();

        public float Average3 => Darts > 0 ? Points * 3f / Darts : 0f;
        public float First9Average => First9Darts > 0 ? First9Points * 3f / First9Darts : 0f;
        public float CheckoutRate => CheckoutAttempts > 0 ? (float)Checkouts / CheckoutAttempts : 0f;
        public float MarksPerRound => Darts > 0 ? Marks * 3f / Darts : 0f;
        public float HitRate => Darts > 0 ? (float)Hits / Darts : 0f;
    }

    public class PlayerState
    {
        public PlayerSetup Setup;
        public int Remaining;
        public bool HasStarted;
        public int LegsWon;
        public int LegDarts;
        public readonly int[] CricketMarks = new int[7];
        public int CricketPoints;
        public int ClockIndex;
        /// <summary>Score in Shanghai and Bob's 27.</summary>
        public int GamePoints;
        /// <summary>Bob's 27: score dropped to zero or below.</summary>
        public bool IsOut;
        /// <summary>Visits completed in the current leg (Bob's 27: rounds survived).</summary>
        public int GameRounds;
        public readonly PlayerStats Stats = new PlayerStats();

        public string Name => Setup.name;
        public bool IsCpu => Setup.kind == PlayerKind.Cpu;
    }

    public enum DartOutcome
    {
        Continue,
        VisitComplete,
        Bust,
        LegWon,
        MatchWon
    }

    public struct DartReport
    {
        public DartOutcome Outcome;
        public int Counted;
        public string Message;
    }

    /// <summary>Base class for all rule sets. Pure logic, no Unity objects, fully unit testable.</summary>
    public abstract class GameMode
    {
        public const int DartsPerVisit = 3;

        public readonly List<PlayerState> Players = new List<PlayerState>();
        public readonly List<HitResult> Visit = new List<HitResult>();
        public MatchSettings Settings { get; private set; }
        public int CurrentIndex { get; protected set; }
        public int LegStarter { get; protected set; }
        public int LegNumber { get; protected set; } = 1;
        public int Round { get; protected set; } = 1;
        public bool IsFinished { get; protected set; }
        public PlayerState Winner { get; protected set; }
        public PlayerState CurrentPlayer => Players[CurrentIndex];
        public int DartsLeftInVisit => DartsPerVisit - Visit.Count;
        public int VisitScore { get; protected set; }

        public abstract string Title { get; }
        public virtual bool IsTraining => false;

        protected GameMode(MatchSettings settings)
        {
            Settings = settings;
            foreach (var setup in settings.players)
                Players.Add(new PlayerState { Setup = setup });
            if (Players.Count == 0)
                Players.Add(new PlayerState { Setup = new PlayerSetup() });
        }

        public void Begin()
        {
            ResetLeg();
            CurrentIndex = LegStarter;
        }

        public DartReport RegisterDart(HitResult hit, Vector2 boardPoint)
        {
            if (IsFinished) return new DartReport { Outcome = DartOutcome.MatchWon };

            var p = CurrentPlayer;
            Visit.Add(hit);
            p.Stats.Darts++;
            p.LegDarts++;
            if (hit.Multiplier > 0 || hit.Ring == BoardRing.Outside)
                p.Stats.HitPositions.Add(boardPoint);

            var report = Evaluate(p, hit);
            VisitScore += report.Counted;

            if (report.Outcome == DartOutcome.Continue && Visit.Count >= DartsPerVisit)
                report.Outcome = DartOutcome.VisitComplete;

            if (report.Outcome != DartOutcome.Continue)
            {
                OnVisitEnded(p, report.Outcome);
                if (!string.IsNullOrEmpty(VisitEndMessage))
                {
                    report.Message = VisitEndMessage;
                    VisitEndMessage = null;
                }
            }

            if (report.Outcome == DartOutcome.MatchWon)
            {
                IsFinished = true;
                Winner = p;
            }
            return report;
        }

        /// <summary>Hands the throw to the next player. Call after the darts have been collected.</summary>
        public void NextPlayer()
        {
            Visit.Clear();
            VisitScore = 0;
            // Players that are out (Bob's 27) are skipped; passing the leg starter's seat starts a new round.
            for (int i = 0; i < Players.Count; i++)
            {
                int previous = CurrentIndex;
                CurrentIndex = (CurrentIndex + 1) % Players.Count;
                if (CurrentIndex == LegStarter && previous != CurrentIndex) Round++;
                else if (Players.Count == 1) Round++;
                if (CanThrow(CurrentPlayer)) break;
            }
            OnTurnStarted(CurrentPlayer);
        }

        /// <summary>Message produced at the end of a visit (e.g. points lost in Bob's 27).</summary>
        protected string VisitEndMessage;

        /// <summary>Legs needed to win the match.</summary>
        public virtual int LegsToWin => Mathf.Max(1, Settings.legsToWin);

        /// <summary>False for players that may not throw any more (out in Bob's 27).</summary>
        protected virtual bool CanThrow(PlayerState p) => true;

        /// <summary>Set when a round limit ended the leg; the match controller then awards the leg.</summary>
        public PlayerState RoundLimitWinner { get; protected set; }

        /// <summary>Text shown when the round limit decides the leg.</summary>
        public virtual string RoundLimitMessage(PlayerState winner) => $"Rundenlimit – Leg an {winner.Name}";

        public DartOutcome AwardRoundLimitLeg()
        {
            var w = RoundLimitWinner;
            RoundLimitWinner = null;
            if (w == null) return DartOutcome.Continue;
            var outcome = WinLeg(w);
            if (outcome == DartOutcome.MatchWon)
            {
                IsFinished = true;
                Winner = w;
            }
            return outcome;
        }

        /// <summary>Player with the most game points (ties: more hits, then seat order).</summary>
        protected PlayerState MostGamePoints()
        {
            PlayerState best = Players[0];
            foreach (var o in Players)
                if (o.GamePoints > best.GamePoints || (o.GamePoints == best.GamePoints && o.Stats.Hits > best.Stats.Hits)) best = o;
            return best;
        }

        public void StartNextLeg()
        {
            Visit.Clear();
            VisitScore = 0;
            LegNumber++;
            Round = 1;
            LegStarter = (LegStarter + 1) % Players.Count;
            CurrentIndex = LegStarter;
            ResetLeg();
        }

        protected virtual void OnVisitEnded(PlayerState p, DartOutcome outcome) { }
        protected virtual void OnTurnStarted(PlayerState p) { }

        protected abstract void ResetLeg();
        protected abstract DartReport Evaluate(PlayerState p, HitResult hit);

        /// <summary>Large number shown on the scoreboard (remaining score, points ...).</summary>
        public abstract string MainScore(PlayerState p);
        /// <summary>Small secondary line on the scoreboard.</summary>
        public abstract string SubLine(PlayerState p);
        /// <summary>Hint for the current thrower (checkout route, next target ...).</summary>
        public virtual string Hint() => string.Empty;
        /// <summary>What the computer opponent aims at with its next dart.</summary>
        public abstract HitResult CpuTarget(PlayerState p);

        public static GameMode Create(MatchSettings s)
        {
            switch (s.type)
            {
                case GameType.X301: return new X01Mode(s, 301);
                case GameType.X701: return new X01Mode(s, 701);
                case GameType.Cricket: return new CricketMode(s);
                case GameType.AroundTheClock: return new AroundTheClockMode(s);
                case GameType.Training: return new TrainingMode(s);
                case GameType.Shanghai: return new ShanghaiMode(s);
                case GameType.Bobs27: return new Bobs27Mode(s);
                default: return new X01Mode(s, 501);
            }
        }

        public static string TypeName(GameType t)
        {
            switch (t)
            {
                case GameType.X301: return "301";
                case GameType.X701: return "701";
                case GameType.Cricket: return "Cricket";
                case GameType.AroundTheClock: return "Around the Clock";
                case GameType.Training: return "Freies Training";
                case GameType.Shanghai: return "Shanghai";
                case GameType.Bobs27: return "Bob's 27";
                default: return "501";
            }
        }

        protected DartOutcome WinLeg(PlayerState p)
        {
            p.LegsWon++;
            return p.LegsWon >= LegsToWin ? DartOutcome.MatchWon : DartOutcome.LegWon;
        }
    }

    public class X01Mode : GameMode
    {
        readonly int m_StartScore;
        int m_VisitStartRemaining;
        bool m_VisitStartHasStarted;
        int m_VisitStatPoints;
        int m_VisitFirst9Points;

        public X01Mode(MatchSettings s, int startScore) : base(s)
        {
            m_StartScore = startScore;
        }

        public int StartScore => m_StartScore;
        public override string Title => m_StartScore + (Settings.outMode == OutMode.DoubleOut ? " · Double Out" : Settings.outMode == OutMode.MasterOut ? " · Master Out" : " · Single Out")
                                        + (Settings.inMode == InMode.DoubleIn ? " · Double In" : string.Empty);

        protected override void ResetLeg()
        {
            foreach (var p in Players)
            {
                p.Remaining = m_StartScore;
                p.HasStarted = Settings.inMode == InMode.StraightIn;
                p.LegDarts = 0;
            }
        }

        protected override DartReport Evaluate(PlayerState p, HitResult hit)
        {
            if (Visit.Count == 1)
            {
                m_VisitStartRemaining = p.Remaining;
                m_VisitStartHasStarted = p.HasStarted;
                m_VisitStatPoints = 0;
                m_VisitFirst9Points = 0;
            }

            bool countsForFirst9 = p.LegDarts <= 9;
            if (countsForFirst9) p.Stats.First9Darts++;

            if (p.HasStarted && IsOneDartFinish(p.Remaining))
                p.Stats.CheckoutAttempts++;

            if (!p.HasStarted)
            {
                if (!hit.IsDouble)
                    return new DartReport { Outcome = DartOutcome.Continue, Counted = 0, Message = hit.Multiplier > 0 ? "Double zum Start!" : null };
                p.HasStarted = true;
            }

            int newRemaining = p.Remaining - hit.Score;
            bool validFinish = newRemaining == 0 && Checkout.IsValidFinish(hit, Settings.outMode);
            if (newRemaining < 0 || (newRemaining == 0 && !validFinish) || Checkout.IsDeadEnd(newRemaining, Settings.outMode))
            {
                // Bust: the whole visit does not count.
                p.Remaining = m_VisitStartRemaining;
                p.HasStarted = m_VisitStartHasStarted;
                p.Stats.Points -= m_VisitStatPoints;
                p.Stats.First9Points -= m_VisitFirst9Points;
                int reverted = VisitScore;
                return new DartReport { Outcome = DartOutcome.Bust, Counted = -reverted, Message = "Überworfen!" };
            }

            p.Remaining = newRemaining;
            p.Stats.Points += hit.Score;
            m_VisitStatPoints += hit.Score;
            if (countsForFirst9)
            {
                p.Stats.First9Points += hit.Score;
                m_VisitFirst9Points += hit.Score;
            }

            if (newRemaining == 0)
            {
                int checkout = m_VisitStartRemaining;
                p.Stats.Checkouts++;
                if (checkout > p.Stats.HighestCheckout) p.Stats.HighestCheckout = checkout;
                var outcome = WinLeg(p);
                return new DartReport { Outcome = outcome, Counted = hit.Score, Message = "Game Shot!" };
            }

            return new DartReport { Outcome = DartOutcome.Continue, Counted = hit.Score };
        }

        protected override void OnVisitEnded(PlayerState p, DartOutcome outcome)
        {
            p.Stats.Visits++;
            int visit = outcome == DartOutcome.Bust ? 0 : m_VisitStartRemaining - p.Remaining;
            if (visit > p.Stats.HighestVisit) p.Stats.HighestVisit = visit;
            if (visit == 180) p.Stats.Count180++;
            else if (visit >= 140) p.Stats.Count140++;
            else if (visit >= 100) p.Stats.Count100++;
        }

        bool IsOneDartFinish(int remaining)
        {
            switch (Settings.outMode)
            {
                case OutMode.DoubleOut: return remaining == 50 || (remaining <= 40 && remaining % 2 == 0 && remaining > 0);
                case OutMode.MasterOut: return remaining == 50 || (remaining <= 40 && remaining % 2 == 0 && remaining > 0) || (remaining <= 60 && remaining % 3 == 0 && remaining > 0);
                default: return remaining <= 20 || remaining == 25 || remaining == 50 || (remaining <= 40 && remaining % 2 == 0) || (remaining <= 60 && remaining % 3 == 0);
            }
        }

        public override string MainScore(PlayerState p) => p.Remaining.ToString();

        public override string SubLine(PlayerState p)
        {
            string legs = LegsToWin > 1 ? $"Legs {p.LegsWon}  ·  " : string.Empty;
            return $"{legs}Ø {p.Stats.Average3:0.0}";
        }

        public override string Hint()
        {
            var p = CurrentPlayer;
            if (!p.HasStarted) return "Double zum Starten";
            var route = Checkout.Suggest(p.Remaining, DartsLeftInVisit, Settings.outMode);
            if (route != null) return "Checkout  " + Checkout.Format(route).Replace("  ", " · ");
            if (p.Remaining <= 170 && Settings.outMode == OutMode.DoubleOut && Checkout.Suggest(p.Remaining, 3, Settings.outMode) == null)
                return "Kein Checkout möglich";
            return string.Empty;
        }

        public List<HitResult> CurrentRoute()
        {
            var p = CurrentPlayer;
            return p.HasStarted ? Checkout.Suggest(p.Remaining, DartsLeftInVisit, Settings.outMode) : null;
        }

        public override HitResult CpuTarget(PlayerState p)
        {
            if (!p.HasStarted) return HitResult.Double(20);

            var route = Checkout.Suggest(p.Remaining, DartsLeftInVisit, Settings.outMode);
            if (route != null) return route[0];

            if (p.Remaining > 220) return HitResult.Treble(20);

            // Set up a comfortable finish for the next visit.
            HitResult best = HitResult.Treble(20);
            float bestCost = float.MaxValue;
            for (int m = 3; m >= 1; m -= 2)
            {
                for (int n = 20; n >= 1; n--)
                {
                    var t = m == 3 ? HitResult.Treble(n) : HitResult.Single(n);
                    int rest = p.Remaining - t.Score;
                    if (rest < 2) continue;
                    float cost = LeaveCost(rest, DartsLeftInVisit - 1) + (m == 3 ? 0.35f : 0f) + (n >= 16 ? 0f : 0.1f);
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        best = t;
                    }
                }
            }
            return best;
        }

        float LeaveCost(int rest, int dartsAfter)
        {
            if (dartsAfter > 0)
            {
                var now = Checkout.Suggest(rest, dartsAfter, Settings.outMode);
                if (now != null) return now.Count * 0.5f;
            }
            var next = Checkout.Suggest(rest, 3, Settings.outMode);
            if (next == null) return 10f + rest * 0.01f;
            return 2f + next.Count;
        }
    }

    public class CricketMode : GameMode
    {
        public static readonly int[] Numbers = { 20, 19, 18, 17, 16, 15, 25 };
        public const int MaxRounds = 20;

        public CricketMode(MatchSettings s) : base(s) { }

        public override string Title => "Cricket";

        protected override void ResetLeg()
        {
            foreach (var p in Players)
            {
                Array.Clear(p.CricketMarks, 0, p.CricketMarks.Length);
                p.CricketPoints = 0;
                p.LegDarts = 0;
            }
        }

        public static int IndexOf(int number)
        {
            for (int i = 0; i < Numbers.Length; i++)
                if (Numbers[i] == number) return i;
            return -1;
        }

        public bool IsClosedByAllOthers(PlayerState p, int index)
        {
            foreach (var o in Players)
                if (o != p && o.CricketMarks[index] < 3) return false;
            return true;
        }

        protected override DartReport Evaluate(PlayerState p, HitResult hit)
        {
            int idx = hit.Multiplier > 0 ? IndexOf(hit.Number) : -1;
            int counted = 0;
            if (idx >= 0)
            {
                int marks = hit.Multiplier;
                int before = p.CricketMarks[idx];
                int closing = Mathf.Min(marks, Mathf.Max(0, 3 - before));
                int extra = marks - closing;
                p.CricketMarks[idx] = Mathf.Min(3, before + marks);
                p.Stats.Marks += marks;
                p.Stats.Hits++;
                if (extra > 0 && !IsClosedByAllOthers(p, idx))
                {
                    counted = extra * Numbers[idx];
                    p.CricketPoints += counted;
                    p.Stats.Points += counted;
                }
            }

            if (HasWon(p))
                return new DartReport { Outcome = WinLeg(p), Counted = counted, Message = "Cricket gewonnen!" };

            return new DartReport { Outcome = DartOutcome.Continue, Counted = counted };
        }

        bool HasWon(PlayerState p)
        {
            for (int i = 0; i < Numbers.Length; i++)
                if (p.CricketMarks[i] < 3) return false;
            foreach (var o in Players)
                if (o != p && o.CricketPoints > p.CricketPoints) return false;
            return true;
        }

        protected override void OnVisitEnded(PlayerState p, DartOutcome outcome)
        {
            p.Stats.Visits++;
        }

        protected override void OnTurnStarted(PlayerState p)
        {
            if (Round <= MaxRounds || IsFinished) return;
            // Round limit reached: most points (then most marks) wins the leg.
            PlayerState best = Players[0];
            foreach (var o in Players)
            {
                int oMarks = TotalMarks(o), bMarks = TotalMarks(best);
                if (o.CricketPoints > best.CricketPoints || (o.CricketPoints == best.CricketPoints && oMarks > bMarks)) best = o;
            }
            RoundLimitWinner = best;
        }

        static int TotalMarks(PlayerState p)
        {
            int m = 0;
            foreach (var v in p.CricketMarks) m += v;
            return m;
        }

        public override string MainScore(PlayerState p) => p.CricketPoints.ToString();

        public override string SubLine(PlayerState p) => $"MPR {p.Stats.MarksPerRound:0.00}";

        public override string Hint() => $"Runde {Mathf.Min(Round, MaxRounds)}/{MaxRounds}";

        public override HitResult CpuTarget(PlayerState p)
        {
            int maxOpp = 0;
            foreach (var o in Players)
                if (o != p) maxOpp = Mathf.Max(maxOpp, o.CricketPoints);

            // Behind on points: score on a number we own.
            if (p.CricketPoints < maxOpp)
            {
                for (int i = 0; i < Numbers.Length; i++)
                    if (p.CricketMarks[i] >= 3 && !IsClosedByAllOthers(p, i))
                        return Numbers[i] == 25 ? HitResult.Double(25) : HitResult.Treble(Numbers[i]);
            }

            for (int i = 0; i < Numbers.Length; i++)
            {
                if (p.CricketMarks[i] < 3)
                    return Numbers[i] == 25 ? HitResult.Double(25) : HitResult.Treble(Numbers[i]);
            }
            return HitResult.Double(25);
        }
    }

    public class AroundTheClockMode : GameMode
    {
        public AroundTheClockMode(MatchSettings s) : base(s) { }

        public override string Title => "Around the Clock";

        public static int TargetNumber(int index) => index >= 20 ? 25 : index + 1;

        protected override void ResetLeg()
        {
            foreach (var p in Players)
            {
                p.ClockIndex = 0;
                p.LegDarts = 0;
            }
        }

        protected override DartReport Evaluate(PlayerState p, HitResult hit)
        {
            int target = TargetNumber(p.ClockIndex);
            if (hit.Multiplier > 0 && hit.Number == target)
            {
                p.Stats.Hits++;
                p.Stats.Points += 1;
                if (target == 25)
                    return new DartReport { Outcome = WinLeg(p), Counted = 1, Message = "Runde geschafft!" };
                p.ClockIndex++;
                return new DartReport { Outcome = DartOutcome.Continue, Counted = 1 };
            }
            return new DartReport { Outcome = DartOutcome.Continue, Counted = 0 };
        }

        protected override void OnVisitEnded(PlayerState p, DartOutcome outcome)
        {
            p.Stats.Visits++;
        }

        public override string MainScore(PlayerState p)
        {
            int t = TargetNumber(p.ClockIndex);
            return t == 25 ? "Bull" : t.ToString();
        }

        public override string SubLine(PlayerState p) => $"Trefferquote {p.Stats.HitRate * 100f:0}%";

        public override string Hint()
        {
            int t = TargetNumber(CurrentPlayer.ClockIndex);
            return t == 25 ? "Ziel: Bull" : "Ziel: " + t;
        }

        public override HitResult CpuTarget(PlayerState p)
        {
            int t = TargetNumber(p.ClockIndex);
            return t == 25 ? HitResult.Double(25) : HitResult.Single(t);
        }
    }

    public class TrainingMode : GameMode
    {
        public TrainingMode(MatchSettings s) : base(s) { }

        public override string Title => "Freies Training";
        public override bool IsTraining => true;

        protected override void ResetLeg()
        {
            foreach (var p in Players) p.LegDarts = 0;
        }

        protected override DartReport Evaluate(PlayerState p, HitResult hit)
        {
            p.Stats.Points += hit.Score;
            if (hit.Multiplier > 0) p.Stats.Hits++;
            return new DartReport { Outcome = DartOutcome.Continue, Counted = hit.Score };
        }

        protected override void OnVisitEnded(PlayerState p, DartOutcome outcome)
        {
            p.Stats.Visits++;
            if (VisitScore > p.Stats.HighestVisit) p.Stats.HighestVisit = VisitScore;
            if (VisitScore == 180) p.Stats.Count180++;
            else if (VisitScore >= 140) p.Stats.Count140++;
            else if (VisitScore >= 100) p.Stats.Count100++;
        }

        public override string MainScore(PlayerState p) => $"{p.Stats.Average3:0.0}";
        public override string SubLine(PlayerState p) => $"Pfeile {p.Stats.Darts}  ·  Höchste {p.Stats.HighestVisit}";
        public override string Hint() => "Training – wirf, so viel du willst";
        public override HitResult CpuTarget(PlayerState p) => HitResult.Treble(20);
    }

    /// <summary>
    /// Shanghai: round n is played on number n (1-7 or 1-20). Every hit on the number counts its value
    /// (single x1, double x2, treble x3). Single, double and treble of the number in one visit ("Shanghai")
    /// wins the leg at once; otherwise the most points after the last round win.
    /// </summary>
    public class ShanghaiMode : GameMode
    {
        public ShanghaiMode(MatchSettings s) : base(s) { }

        public int RoundCount => Settings.rounds >= 20 ? 20 : 7;
        public override string Title => $"Shanghai · {RoundCount} Runden";

        /// <summary>The number of the current round.</summary>
        public int TargetNumber => Mathf.Clamp(Round, 1, RoundCount);

        protected override void ResetLeg()
        {
            foreach (var p in Players)
            {
                p.GamePoints = 0;
                p.LegDarts = 0;
            }
        }

        protected override DartReport Evaluate(PlayerState p, HitResult hit)
        {
            int target = TargetNumber;
            if (hit.Multiplier == 0 || hit.Number != target)
                return new DartReport { Outcome = DartOutcome.Continue, Counted = 0 };

            int counted = hit.Score;
            p.GamePoints += counted;
            p.Stats.Points += counted;
            p.Stats.Hits++;
            if (IsShanghai(Visit, target))
                return new DartReport { Outcome = WinLeg(p), Counted = counted, Message = "SHANGHAI!" };
            return new DartReport { Outcome = DartOutcome.Continue, Counted = counted };
        }

        /// <summary>True if the visit contains a single, a double and a treble of the number.</summary>
        public static bool IsShanghai(IList<HitResult> visit, int number)
        {
            bool single = false, dbl = false, treble = false;
            foreach (var h in visit)
            {
                if (h.Number != number) continue;
                if (h.Multiplier == 1) single = true;
                else if (h.Multiplier == 2) dbl = true;
                else if (h.Multiplier == 3) treble = true;
            }
            return single && dbl && treble;
        }

        protected override void OnVisitEnded(PlayerState p, DartOutcome outcome)
        {
            p.Stats.Visits++;
            p.GameRounds++;
            if (VisitScore > p.Stats.HighestVisit) p.Stats.HighestVisit = VisitScore;
        }

        protected override void OnTurnStarted(PlayerState p)
        {
            if (Round <= RoundCount || IsFinished || RoundLimitWinner != null) return;
            RoundLimitWinner = MostGamePoints();
        }

        public override string RoundLimitMessage(PlayerState winner) =>
            Players.Count == 1 ? $"Geschafft – {winner.GamePoints} Punkte" : $"{winner.Name} gewinnt mit {winner.GamePoints} Punkten";

        public override string MainScore(PlayerState p) => p.GamePoints.ToString();

        public override string SubLine(PlayerState p)
        {
            string legs = LegsToWin > 1 ? $"Legs {p.LegsWon}  ·  " : string.Empty;
            return $"{legs}Trefferquote {p.Stats.HitRate * 100f:0}%";
        }

        public override string Hint() => $"Runde {TargetNumber}/{RoundCount}  ·  Ziel: {TargetNumber}  ·  Single + Double + Triple = Shanghai";

        public override HitResult CpuTarget(PlayerState p)
        {
            int n = TargetNumber;
            bool single = false, dbl = false, treble = false;
            foreach (var h in Visit)
            {
                if (h.Number != n) continue;
                if (h.Multiplier == 1) single = true;
                else if (h.Multiplier == 2) dbl = true;
                else if (h.Multiplier == 3) treble = true;
            }
            // The last dart can still complete a Shanghai: go for the missing bed.
            if (DartsLeftInVisit == 1)
            {
                if (single && treble && !dbl) return HitResult.Double(n);
                if (dbl && treble && !single) return HitResult.Single(n);
                if (single && dbl && !treble) return HitResult.Treble(n);
            }
            if (DartsLeftInVisit == 2 && treble && !dbl && !single) return HitResult.Double(n);
            return HitResult.Treble(n);
        }
    }

    /// <summary>
    /// Bob's 27 (doubles training by Bob Anderson): start with 27 points, then one round on each double from
    /// D1 to D20 and finally the bull. Every hit on the double adds its value, a round without a hit costs the
    /// value of the double. At zero or below you are out.
    /// </summary>
    public class Bobs27Mode : GameMode
    {
        public const int StartPoints = 27;
        public const int Rounds = 21;

        public Bobs27Mode(MatchSettings s) : base(s) { }

        public override string Title => "Bob's 27";
        public override int LegsToWin => 1;

        /// <summary>Number of the double played in a round (round 21 is the bull).</summary>
        public static int TargetNumber(int round) => round >= Rounds ? 25 : Mathf.Clamp(round, 1, 20);

        /// <summary>Points of one hit (and of a missed round) in the given round.</summary>
        public static int TargetValue(int round) => TargetNumber(round) == 25 ? 50 : TargetNumber(round) * 2;

        int CurrentRound => Mathf.Clamp(Round, 1, Rounds);

        static string DoubleName(int round) => TargetNumber(round) == 25 ? "Bull" : "D" + TargetNumber(round);

        protected override void ResetLeg()
        {
            foreach (var p in Players)
            {
                p.GamePoints = StartPoints;
                p.IsOut = false;
                p.GameRounds = 0;
                p.LegDarts = 0;
            }
        }

        protected override bool CanThrow(PlayerState p) => !p.IsOut;

        protected override DartReport Evaluate(PlayerState p, HitResult hit)
        {
            int round = CurrentRound;
            if (hit.Multiplier == 2 && hit.Number == TargetNumber(round))
            {
                int value = TargetValue(round);
                p.GamePoints += value;
                p.Stats.Hits++;
                p.Stats.Points += value;
                return new DartReport { Outcome = DartOutcome.Continue, Counted = value };
            }
            return new DartReport { Outcome = DartOutcome.Continue, Counted = 0 };
        }

        protected override void OnVisitEnded(PlayerState p, DartOutcome outcome)
        {
            p.Stats.Visits++;
            int round = CurrentRound;
            if (VisitScore == 0)
            {
                int value = TargetValue(round);
                p.GamePoints -= value;
                VisitScore = -value;
                if (p.GamePoints <= 0)
                {
                    p.IsOut = true;
                    VisitEndMessage = $"Raus! Kein {DoubleName(round)} getroffen";
                }
                else
                {
                    VisitEndMessage = $"−{value} – kein {DoubleName(round)}";
                }
            }
            if (!p.IsOut) p.GameRounds = round;
        }

        protected override void OnTurnStarted(PlayerState p)
        {
            if (IsFinished || RoundLimitWinner != null) return;
            bool allOut = Players.TrueForAll(o => o.IsOut);
            if (Round > Rounds || allOut) RoundLimitWinner = MostGamePoints();
        }

        public override string RoundLimitMessage(PlayerState winner)
        {
            if (Players.Count == 1)
                return winner.IsOut ? $"Raus in Runde {winner.GameRounds + 1} – versuch's nochmal!" : $"Alle Doppel geschafft – {winner.GamePoints} Punkte";
            return $"{winner.Name} gewinnt mit {winner.GamePoints} Punkten";
        }

        public override string MainScore(PlayerState p) => p.IsOut ? "Raus" : p.GamePoints.ToString();

        public override string SubLine(PlayerState p) => $"Doppel {p.Stats.Hits}/{p.Stats.Darts}  ·  Runde {Mathf.Min(p.GameRounds + (p.IsOut ? 0 : 1), Rounds)}/{Rounds}";

        public override string Hint()
        {
            int round = CurrentRound;
            return $"Runde {round}/{Rounds}  ·  Ziel: {DoubleName(round)}  ·  Treffer +{TargetValue(round)}, kein Treffer −{TargetValue(round)}";
        }

        public override HitResult CpuTarget(PlayerState p) => HitResult.Double(TargetNumber(CurrentRound));
    }
}
