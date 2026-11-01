using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Runs a match: whose turn it is, human and CPU throws, scoring feedback, the walk to the board to pull the
    /// darts, legs and the final result.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        GameSettings m_Settings;
        DartLibrary m_Library;
        Dartboard m_Board;
        ThrowController m_Throw;
        CameraRig m_Rig;
        GameUI m_Ui;
        RoomBuilder m_Room;

        GameMode m_Game;
        MatchSettings m_MatchSettings;
        Coroutine m_Loop;
        DartProjectile m_LastThrown;
        readonly List<DartProjectile> m_VisitDarts = new List<DartProjectile>();
        readonly List<string> m_VisitLabels = new List<string>();
        readonly Rng m_Rng = Rng.FromTime();
        int m_Seed = 5000;

        public bool InMatch => m_Game != null;
        public bool IsPaused { get; private set; }
        public GameMode Game => m_Game;

        public void Init(GameSettings settings, DartLibrary library, Dartboard board, ThrowController throwController, CameraRig rig, GameUI ui, RoomBuilder room)
        {
            m_Settings = settings;
            m_Library = library;
            m_Board = board;
            m_Throw = throwController;
            m_Rig = rig;
            m_Ui = ui;
            m_Room = room;
            m_Throw.Thrown += OnThrown;
            m_Throw.Hint += h => m_Ui.Message(h, UIKit.Cream, 2.6f);
        }

        void OnThrown(DartProjectile dart)
        {
            m_LastThrown = dart;
            if (m_Settings.throwControl == ThrowControl.Flick) m_Ui.SetPower(m_Throw.LastPowerRatio, m_Throw.LastLateral);
        }

        public void StartMatch(MatchSettings settings)
        {
            Abort(false);
            m_MatchSettings = settings;
            DartVisual.ClearCache();
            m_Game = GameMode.Create(settings);
            m_Ui.ShowHud(m_Game);
            m_Loop = StartCoroutine(MatchLoop());
        }

        public void StartTraining(DartDesign design)
        {
            var s = new MatchSettings { type = GameType.Training, legsToWin = 1 };
            s.players.Add(new PlayerSetup { name = "Training", kind = PlayerKind.Human, dartId = design != null ? design.id : "" });
            StartMatch(s);
        }

        public void Rematch()
        {
            if (m_MatchSettings != null) StartMatch(m_MatchSettings);
        }

        /// <summary>Stops the running match and clears the board.</summary>
        public void Abort(bool toMenu = true)
        {
            if (m_Loop != null) StopCoroutine(m_Loop);
            m_Loop = null;
            m_Throw.End();
            foreach (var d in m_VisitDarts)
                if (d != null) Destroy(d.gameObject);
            m_VisitDarts.Clear();
            if (m_LastThrown != null && !m_LastThrown.HasLanded) Destroy(m_LastThrown.gameObject);
            m_LastThrown = null;
            m_Game = null;
            SetPaused(false);
            m_Ui.SetAim(null);
            if (toMenu) m_Rig.SetMode(CameraMode.Menu, 1.5f);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused) m_Ui.ShowPause();
            else m_Ui.HidePause();
        }

        void Update()
        {
            if (m_Game == null) return;
            bool aiming = m_Throw.Active && !IsPaused;
            m_Ui.SetAim(aiming && m_Throw.HasAim ? m_Throw.AimWorld : (Vector3?)null);
            m_Ui.SetConcentration(aiming ? m_Throw.Concentration : 0f);
            Cursor.visible = !aiming || m_Ui.IsBlockingScreenOpen;
        }

        IEnumerator MatchLoop()
        {
            m_Game.Begin();
            WriteChalk();
            bool firstVisit = true;

            while (!m_Game.IsFinished)
            {
                var player = m_Game.CurrentPlayer;
                var design = m_Library.GetOrDefault(player.Setup.dartId);
                var model = DartPhysicalModel.Compute(design);
                m_Ui.RefreshScoreboard(m_Game);
                m_VisitLabels.Clear();
                m_Ui.SetVisit(m_VisitLabels, 0, m_Game.Hint());
                m_Ui.SetDartInfo($"{design.name}  ·  {model.NominalWeightGrams:0.0} g");
                m_Rig.SetMode(player.IsCpu ? CameraMode.Spectator : CameraMode.Throw, 2.5f);
                if (m_Game.Players.Count > 1 || firstVisit)
                    m_Ui.Message(m_Game.IsTraining ? "Training" : player.Name, UIKit.Cream, 1.1f);
                firstVisit = false;
                yield return new WaitForSeconds(0.7f);

                DartOutcome outcome = DartOutcome.Continue;
                while (outcome == DartOutcome.Continue)
                {
                    m_LastThrown = null;
                    if (player.IsCpu)
                        yield return CpuThrow(player, design);
                    else
                    {
                        m_Throw.Begin(design);
                        while (m_LastThrown == null) yield return null;
                    }

                    var dart = m_LastThrown;
                    while (dart != null && !dart.HasLanded) yield return null;
                    if (dart == null) continue;

                    m_VisitDarts.Add(dart);
                    var info = dart.Landing;
                    var report = m_Game.RegisterDart(info.Hit, info.BoardPoint);
                    outcome = report.Outcome;

                    string label = info.Kind == LandingKind.BounceOut ? "Abpraller" : info.Kind == LandingKind.RobinHood ? "Robin Hood" : info.Hit.Label;
                    m_VisitLabels.Add(label);
                    if (info.Kind == LandingKind.Board || info.Kind == LandingKind.Surround)
                    {
                        // Score pops up right at the dart, like on the DARTFORGE website.
                        int value = info.Hit.Score;
                        m_Ui.PopAt(m_Board.ToWorld(info.BoardPoint), info.Hit.Multiplier > 0 ? info.Hit.Label : "Miss", value > 0 ? "+" + value : "daneben");
                    }
                    m_Ui.SetVisit(m_VisitLabels, m_Game.VisitScore, outcome == DartOutcome.Continue ? m_Game.Hint() : "");
                    m_Ui.RefreshScoreboard(m_Game);
                    DartFeedback(info, report);
                    yield return new WaitForSeconds(outcome == DartOutcome.Continue ? 0.25f : 0.6f);
                }

                m_Throw.End();
                VisitFeedback(player, outcome);
                yield return CollectDarts();

                if (outcome == DartOutcome.MatchWon) break;
                if (outcome == DartOutcome.LegWon)
                {
                    m_Ui.Message($"Leg an {player.Name}!", UIKit.Gold, 2f);
                    yield return new WaitForSeconds(1.2f);
                    m_Game.StartNextLeg();
                }
                else
                {
                    m_Game.NextPlayer();
                    if (m_Game.RoundLimitWinner != null)
                    {
                        var winner = m_Game.RoundLimitWinner;
                        string text = m_Game.RoundLimitMessage(winner);
                        var result = m_Game.AwardRoundLimitLeg();
                        m_Ui.Message(text, UIKit.Gold, 2.4f);
                        yield return new WaitForSeconds(1.5f);
                        if (result == DartOutcome.MatchWon) break;
                        m_Game.StartNextLeg();
                    }
                }
                WriteChalk();
            }

            WriteChalk();
            m_Ui.RefreshScoreboard(m_Game);
            yield return new WaitForSeconds(1.2f);
            m_Rig.SetMode(CameraMode.Menu, 1.2f);
            Cursor.visible = true;
            m_Ui.ShowResults(m_Game);
            m_Loop = null;
        }

        void DartFeedback(LandingInfo info, DartReport report)
        {
            if (report.Outcome == DartOutcome.Bust)
            {
                m_Ui.Message("Bust!", UIKit.Accent, 1.8f, "ÜBERWORFEN – DIE AUFNAHME ZÄHLT NICHT");
                return;
            }
            if (report.Outcome == DartOutcome.LegWon || report.Outcome == DartOutcome.MatchWon)
            {
                bool shanghai = report.Message == "SHANGHAI!";
                m_Ui.Message(string.IsNullOrEmpty(report.Message) ? "Game Shot!" : report.Message, UIKit.Cream, 2.4f,
                    report.Outcome == DartOutcome.MatchWon ? (shanghai ? "SINGLE · DOUBLE · TRIPLE" : "AND THE MATCH") : "AND THE LEG");
                if (shanghai || m_Game is X01Mode) AudioManager.Ui(Sfx.Fanfare, 0.8f);
                AudioManager.Ui(Sfx.Applause, 0.9f);
                return;
            }
            if (!string.IsNullOrEmpty(info.Note) && info.Kind != LandingKind.Board)
                m_Ui.Message(info.Note, info.Kind == LandingKind.RobinHood ? UIKit.Gold : UIKit.Cream, 1.4f);
            else if (!string.IsNullOrEmpty(report.Message))
                m_Ui.Message(report.Message, UIKit.Cream, 1.4f);
        }

        void VisitFeedback(PlayerState player, DartOutcome outcome)
        {
            if (outcome == DartOutcome.Bust || outcome == DartOutcome.LegWon || outcome == DartOutcome.MatchWon) return;
            int score = m_Game.VisitScore;
            if (m_Game is X01Mode || m_Game.IsTraining)
            {
                if (score == 180)
                {
                    m_Ui.Message("180!", UIKit.Cream, 2.8f, "ONE HUNDRED AND EIGHTY!");
                    AudioManager.Ui(Sfx.Fanfare, 0.9f);
                    AudioManager.Ui(Sfx.Applause, 1f);
                }
                else if (score >= 100)
                {
                    m_Ui.Message("TON!", UIKit.Sand, 1.8f, score + " PUNKTE");
                    if (score >= 140) AudioManager.Ui(Sfx.Applause, 0.5f);
                }
            }
        }

        IEnumerator CollectDarts()
        {
            // Let falling darts settle.
            float wait = 0f;
            while (wait < 1.5f)
            {
                bool settled = true;
                foreach (var d in m_VisitDarts)
                    if (d != null && !d.IsAtRest) settled = false;
                if (settled) break;
                wait += Time.deltaTime;
                yield return null;
            }

            bool anyOnBoard = false;
            Vector3 focus = Vector3.zero;
            int n = 0;
            foreach (var d in m_VisitDarts)
            {
                if (d != null && d.IsStuckInBoard)
                {
                    anyOnBoard = true;
                    focus += d.Visual.TipPosition;
                    n++;
                }
            }

            if (m_Settings.closeUpAfterVisit && anyOnBoard)
            {
                m_Rig.CloseUpFocus = focus / n;
                m_Rig.SetMode(CameraMode.CloseUp, 2.2f);
                yield return new WaitForSeconds(1.9f);
            }
            else
            {
                yield return new WaitForSeconds(0.8f);
            }

            for (int i = 0; i < m_VisitDarts.Count; i++)
                if (m_VisitDarts[i] != null) m_VisitDarts[i].Collect(i * 0.14f);
            yield return new WaitForSeconds(0.25f + m_VisitDarts.Count * 0.14f);
            m_VisitDarts.Clear();
            m_Board.FlushHoles();
        }

        IEnumerator CpuThrow(PlayerState player, DartDesign design)
        {
            var target = m_Game.CpuTarget(player);
            m_Ui.SetVisit(m_VisitLabels, m_Game.VisitScore, $"{player.Name} zielt auf {target.Label}");
            yield return new WaitForSeconds(CpuProfile.ThinkTime(m_Rng));

            Vector2 aimBoard = CpuProfile.AimWithError(target, player.Setup.cpuLevel, m_Rng);
            Vector3 aim = m_Board.ToWorld(aimBoard);
            Vector3 hand = new Vector3(0.05f + m_Rng.Range(-0.008f, 0.008f), 1.64f + m_Rng.Range(-0.01f, 0.01f), -1.9f);

            var visual = DartVisual.Create(design, 1f, true);
            float speed = ThrowController.ReferenceSpeed * (1f + m_Rng.Gaussian() * 0.002f);
            Vector3 velocity = LaunchSolver.SolveVelocity(visual.Model, hand, aim, speed);
            Vector3 dir = velocity.normalized;
            Quaternion rotation = Quaternion.LookRotation(dir, Vector3.up);

            // Short wind-up: the dart is drawn back and pushed forward before it leaves the hand.
            float t = 0f;
            const float windUp = 0.42f;
            while (t < windUp)
            {
                t += Time.deltaTime;
                float k = t / windUp;
                float back = Mathf.Sin(k * Mathf.PI) * 0.07f * (1f - k * 0.3f);
                visual.transform.SetPositionAndRotation(hand - dir * back - Vector3.up * back * 0.3f, rotation);
                yield return null;
            }

            float aoa = Mathf.Abs(m_Rng.Gaussian()) * 0.8f;
            Quaternion launchRot = Quaternion.AngleAxis(aoa, new Vector3(m_Rng.Range(-1f, 1f), m_Rng.Range(-1f, 1f), 0f).normalized) * rotation;
            Vector3 omega = launchRot * new Vector3(0f, 0f, m_Rng.Range(20f, 60f));
            var projectile = visual.gameObject.AddComponent<DartProjectile>();
            visual.name = "Dart (CPU)";
            projectile.Launch(m_Board, hand, velocity, launchRot, omega, m_Seed++);
            m_LastThrown = projectile;
        }

        void WriteChalk()
        {
            if (m_Game == null || m_Room == null) return;
            var left = new List<string>();
            var right = new List<string>();
            left.Add(m_Game.IsTraining ? "TRAINING" : m_Game is X01Mode x ? x.StartScore.ToString() : m_Game is CricketMode ? "CRICKET"
                : m_Game is ShanghaiMode ? "SHANGHAI" : m_Game is Bobs27Mode ? "BOBS 27" : "CLOCK");
            right.Add("LEGS  AVG");
            foreach (var p in m_Game.Players)
            {
                string name = p.Name.Length > 8 ? p.Name.Substring(0, 8) : p.Name;
                left.Add($"{name.ToUpperInvariant()}  {m_Game.MainScore(p)}");
                right.Add($"{name.ToUpperInvariant().Substring(0, Mathf.Min(3, name.Length))}  {p.LegsWon}  {p.Stats.Average3:0}");
            }
            m_Room.WriteChalkboards(left, right);
        }
    }
}
