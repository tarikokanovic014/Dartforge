using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DartGame
{
    /// <summary>
    /// In-game scoreboard in the style of a TV graphic (top left) and the visit bar with the checkout route
    /// (bottom centre). Opaque dark surfaces, the player at the oche gets a red bar and a red score cell.
    /// </summary>
    public partial class GameUI
    {
        VisualElement m_Scoreboard;
        VisualElement m_ScoreRows;
        Label m_GameTitle;
        Label m_LegInfo;
        readonly Label[] m_DartSlots = new Label[3];
        readonly VisualElement[] m_DartCells = new VisualElement[3];
        Label m_VisitTotal;
        VisualElement m_HintChip;
        Label m_HintKicker;
        Label m_Hint;

        static readonly Color ScoreBoardBg = UIKit.Hex(0x0b0b0e);
        static readonly Color ScoreHeaderBg = UIKit.Hex(0x070709);
        static readonly Color ScoreRowBg = UIKit.Hex(0x101014);
        static readonly Color ScoreRowActive = UIKit.Hex(0x18181e);
        static readonly Color ScoreCellBg = UIKit.Hex(0x0c0c0f);
        static readonly Color ScoreDim = UIKit.Hex(0xb9b6af);
        static readonly Color DoubleGreen = UIKit.Hex(0x4ade80);

        const float ScoreboardWidth = 452f;

        void BuildScoreboardHud()
        {
            m_Scoreboard = UIKit.Column();
            m_Scoreboard.style.position = Position.Absolute;
            m_Scoreboard.style.left = 24f;
            m_Scoreboard.style.top = 24f;
            m_Scoreboard.style.width = ScoreboardWidth;
            m_Scoreboard.style.backgroundColor = ScoreBoardBg;
            m_Scoreboard.style.overflow = Overflow.Hidden;
            UIKit.Radius(m_Scoreboard, 14f);
            UIKit.Border(m_Scoreboard, 1f, UIKit.Line);

            var header = UIKit.Row();
            header.style.height = 36f;
            header.style.backgroundColor = ScoreHeaderBg;
            UIKit.Padding(header, 0f, 14f);
            header.Add(Logo(14f));
            m_GameTitle = UIKit.Mono("", 12f, UIKit.Cream, 1.8f);
            m_GameTitle.style.marginLeft = 10f;
            m_GameTitle.style.flexGrow = 1f;
            header.Add(m_GameTitle);
            m_LegInfo = UIKit.Mono("", 11f, UIKit.Muted, 1.4f);
            header.Add(m_LegInfo);
            m_Scoreboard.Add(header);

            // Thin bar in the website colours (green · cream · red).
            var accent = UIKit.Row();
            accent.style.height = 2f;
            foreach (var c in new[] { UIKit.Green, UIKit.Sand, UIKit.Accent })
            {
                var part = UIKit.Element();
                part.style.flexGrow = 1f;
                part.style.height = 2f;
                part.style.backgroundColor = c;
                accent.Add(part);
            }
            m_Scoreboard.Add(accent);

            m_ScoreRows = UIKit.Column();
            m_Scoreboard.Add(m_ScoreRows);
            m_Hud.Add(m_Scoreboard);
            UIKit.IgnorePicking(m_Scoreboard);

            // Visit bar: three darts and the visit total in one connected bar.
            var bottom = UIKit.Column();
            bottom.style.position = Position.Absolute;
            bottom.style.bottom = 24f;
            bottom.style.left = 0f;
            bottom.style.right = 0f;
            bottom.style.alignItems = Align.Center;

            var bar = UIKit.Row();
            bar.style.backgroundColor = ScoreBoardBg;
            bar.style.overflow = Overflow.Hidden;
            UIKit.Radius(bar, 14f);
            UIKit.Border(bar, 1f, UIKit.Line);
            for (int i = 0; i < 3; i++)
            {
                var cell = UIKit.Column();
                cell.style.width = 104f;
                cell.style.height = 66f;
                cell.style.alignItems = Align.Center;
                cell.style.justifyContent = Justify.Center;
                cell.style.borderRightWidth = 1f;
                cell.style.borderRightColor = UIKit.Line;
                var small = UIKit.Mono("PFEIL " + (i + 1), 9f, UIKit.Muted, 1.6f);
                cell.Add(small);
                var slot = UIKit.Display("–", 30f, UIKit.Hex(0x46444c));
                slot.style.unityTextAlign = TextAnchor.MiddleCenter;
                cell.Add(slot);
                m_DartSlots[i] = slot;
                m_DartCells[i] = cell;
                bar.Add(cell);
            }
            var total = UIKit.Column();
            total.style.width = 132f;
            total.style.height = 66f;
            total.style.alignItems = Align.Center;
            total.style.justifyContent = Justify.Center;
            total.style.backgroundColor = UIKit.Tint(UIKit.Accent, 0.18f);
            total.Add(UIKit.Mono("AUFNAHME", 9f, UIKit.Hex(0xff8a8a), 1.6f));
            m_VisitTotal = UIKit.Display("0", 34f, UIKit.Cream);
            m_VisitTotal.style.unityTextAlign = TextAnchor.MiddleCenter;
            total.Add(m_VisitTotal);
            bar.Add(total);
            bottom.Add(bar);

            m_HintChip = UIKit.Row();
            m_HintChip.style.marginTop = 10f;
            m_HintChip.style.height = 40f;
            UIKit.Padding(m_HintChip, 0f, 16f);
            UIKit.Radius(m_HintChip, 12f);
            m_HintKicker = UIKit.Mono("CHECKOUT", 11f, DoubleGreen, 1.8f);
            m_HintKicker.style.marginRight = 12f;
            m_HintChip.Add(m_HintKicker);
            m_Hint = UIKit.Display("", 24f, UIKit.Cream);
            m_HintChip.Add(m_Hint);
            m_HintChip.style.display = DisplayStyle.None;
            bottom.Add(m_HintChip);
            m_Hud.Add(bottom);
            UIKit.IgnorePicking(bottom);
        }

        public void RefreshScoreboard(GameMode game)
        {
            m_GameTitle.text = game.Title.ToUpperInvariant();
            m_LegInfo.text = game.IsTraining ? "TRAINING"
                : game.LegsToWin > 1 ? $"FIRST TO {game.LegsToWin}  ·  LEG {game.LegNumber}"
                : $"RUNDE {game.Round}";
            m_ScoreRows.Clear();
            bool legs = game.LegsToWin > 1 && !game.IsTraining;
            var cricket = game as CricketMode;

            for (int i = 0; i < game.Players.Count; i++)
            {
                var p = game.Players[i];
                bool current = i == game.CurrentIndex && !game.IsFinished;
                bool last = i == game.Players.Count - 1;

                var block = UIKit.Column();
                block.style.backgroundColor = current ? ScoreRowActive : ScoreRowBg;
                if (!last)
                {
                    block.style.borderBottomWidth = 1f;
                    block.style.borderBottomColor = UIKit.Line;
                }

                var row = UIKit.Row();
                row.style.height = 68f;
                row.style.alignItems = Align.Stretch;

                var marker = UIKit.Element();
                marker.style.width = 5f;
                marker.style.backgroundColor = current ? UIKit.Accent : new Color(0f, 0f, 0f, 0f);
                row.Add(marker);

                var info = UIKit.Column();
                info.style.flexGrow = 1f;
                info.style.flexShrink = 1f;
                info.style.justifyContent = Justify.Center;
                info.style.paddingLeft = 14f;
                info.style.paddingRight = 8f;
                var nameRow = UIKit.Row();
                var name = UIKit.Text(p.Name.ToUpperInvariant(), 19f, true, current ? UIKit.Cream : ScoreDim);
                name.style.whiteSpace = WhiteSpace.NoWrap;
                name.style.overflow = Overflow.Hidden;
                name.style.textOverflow = TextOverflow.Ellipsis;
                name.style.maxWidth = 190f;
                nameRow.Add(name);
                if (p.IsCpu)
                {
                    var chip = UIKit.Mono("CPU · " + CpuProfile.LevelName(p.Setup.cpuLevel).ToUpperInvariant(), 9f, UIKit.Muted, 1.2f);
                    chip.style.marginLeft = 8f;
                    UIKit.Padding(chip, 2f, 6f);
                    UIKit.Radius(chip, 6f);
                    UIKit.Border(chip, 1f, UIKit.GhostBorder);
                    chip.style.whiteSpace = WhiteSpace.NoWrap;
                    nameRow.Add(chip);
                }
                info.Add(nameRow);

                var subRow = UIKit.Row();
                subRow.style.marginTop = 4f;
                var sub = UIKit.Mono(game.SubLine(p).ToUpperInvariant(), 11f, UIKit.Muted, 1f);
                sub.style.whiteSpace = WhiteSpace.NoWrap;
                subRow.Add(sub);
                if (current && !game.IsTraining)
                {
                    // Darts still in the hand this visit.
                    subRow.Add(UIKit.Spacer());
                    for (int d = 0; d < 3; d++)
                    {
                        var pip = Dot(d < game.DartsLeftInVisit ? UIKit.Accent : UIKit.Hex(0x2a2a32), 7f);
                        pip.style.marginLeft = 5f;
                        subRow.Add(pip);
                    }
                }
                info.Add(subRow);
                row.Add(info);

                if (legs)
                {
                    var legCell = UIKit.Column();
                    legCell.style.width = 58f;
                    legCell.style.alignItems = Align.Center;
                    legCell.style.justifyContent = Justify.Center;
                    legCell.style.backgroundColor = ScoreCellBg;
                    legCell.style.borderLeftWidth = 1f;
                    legCell.style.borderLeftColor = UIKit.Line;
                    legCell.Add(UIKit.Display(p.LegsWon.ToString(), 28f, UIKit.Cream));
                    legCell.Add(UIKit.Mono("LEGS", 9f, UIKit.Muted, 1.4f));
                    row.Add(legCell);
                }

                var scoreCell = UIKit.Element();
                scoreCell.style.width = 124f;
                scoreCell.style.alignItems = Align.Center;
                scoreCell.style.justifyContent = Justify.Center;
                scoreCell.style.backgroundColor = current ? UIKit.Accent : ScoreCellBg;
                scoreCell.style.borderLeftWidth = 1f;
                scoreCell.style.borderLeftColor = current ? UIKit.Accent : UIKit.Line;
                string main = game.MainScore(p);
                var score = UIKit.Display(main.ToUpperInvariant(), main.Length > 4 ? 30f : 46f, current ? Color.white : ScoreDim);
                score.style.unityTextAlign = TextAnchor.MiddleCenter;
                scoreCell.Add(score);
                row.Add(scoreCell);
                block.Add(row);

                if (cricket != null) block.Add(CricketMarks(p));
                m_ScoreRows.Add(block);
            }
            UIKit.IgnorePicking(m_Scoreboard);
        }

        static VisualElement CricketMarks(PlayerState p)
        {
            var grid = UIKit.Row();
            grid.style.paddingLeft = 19f;
            grid.style.paddingBottom = 8f;
            for (int i = 0; i < CricketMode.Numbers.Length; i++)
            {
                var cell = UIKit.Column();
                cell.style.alignItems = Align.Center;
                cell.style.width = 40f;
                cell.Add(UIKit.Mono(i == 6 ? "B" : CricketMode.Numbers[i].ToString(), 10f, UIKit.Muted, 0.5f));
                int marks = p.CricketMarks[i];
                var m = UIKit.Display(marks == 0 ? "·" : marks == 1 ? "/" : "X", 16f, marks >= 3 ? UIKit.Ink : UIKit.Cream);
                m.style.width = 22f;
                m.style.height = 22f;
                m.style.unityTextAlign = TextAnchor.MiddleCenter;
                UIKit.Radius(m, 11f);
                if (marks >= 3) m.style.backgroundColor = DoubleGreen;
                else UIKit.Border(m, 1f, marks > 0 ? UIKit.GhostBorder : UIKit.Line);
                cell.Add(m);
                grid.Add(cell);
            }
            return grid;
        }

        public void SetVisit(IList<string> labels, int total, string hint)
        {
            for (int i = 0; i < 3; i++)
            {
                string t = labels != null && i < labels.Count ? labels[i] : "";
                var slot = m_DartSlots[i];
                bool empty = string.IsNullOrEmpty(t);
                slot.text = empty ? "–" : t.ToUpperInvariant();
                slot.style.fontSize = t.Length > 6 ? 16f : 30f;
                Color text = UIKit.Hex(0x46444c), bg = ScoreBoardBg;
                if (!empty)
                {
                    text = UIKit.Cream;
                    bg = ScoreRowActive;
                    if (t.StartsWith("T")) { text = UIKit.Accent; bg = UIKit.Tint(UIKit.Accent, 0.14f); }
                    else if (t.StartsWith("D")) { text = DoubleGreen; bg = UIKit.Tint(DoubleGreen, 0.1f); }
                    else if (t == "Bull" || t == "25") { text = UIKit.Gold; bg = UIKit.Tint(UIKit.Gold, 0.1f); }
                }
                slot.style.color = text;
                m_DartCells[i].style.backgroundColor = bg;
            }
            m_VisitTotal.text = total.ToString();

            hint = hint ?? "";
            if (hint.Length == 0)
            {
                m_HintChip.style.display = DisplayStyle.None;
                return;
            }
            m_HintChip.style.display = DisplayStyle.Flex;
            const string checkout = "Checkout";
            if (hint.StartsWith(checkout))
            {
                m_HintKicker.style.display = DisplayStyle.Flex;
                m_HintKicker.text = "CHECKOUT";
                m_Hint.text = hint.Substring(checkout.Length).Trim().ToUpperInvariant();
                Fonts.Apply(m_Hint, Fonts.Display);
                m_Hint.style.fontSize = 24f;
                m_Hint.style.letterSpacing = 1f;
                m_Hint.style.color = UIKit.Cream;
                m_HintChip.style.backgroundColor = UIKit.Tint(DoubleGreen, 0.12f);
                UIKit.Border(m_HintChip, 1f, UIKit.Mix(UIKit.Card, DoubleGreen, 0.5f));
            }
            else
            {
                m_HintKicker.style.display = DisplayStyle.None;
                m_Hint.text = hint.ToUpperInvariant();
                Fonts.Apply(m_Hint, Fonts.Mono);
                m_Hint.style.fontSize = 13f;
                m_Hint.style.letterSpacing = 1.4f;
                m_Hint.style.color = UIKit.Cream;
                m_HintChip.style.backgroundColor = ScoreBoardBg;
                UIKit.Border(m_HintChip, 1f, UIKit.Line);
            }
        }
    }
}
