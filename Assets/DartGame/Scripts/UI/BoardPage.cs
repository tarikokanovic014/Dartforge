using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DartGame
{
    /// <summary>
    /// "Board &amp; Kulisse": venue, light, board colours, spider, number ring and catch ring. The panel sits on
    /// the left, the camera shows the board on the right, every change is applied at once.
    /// </summary>
    public partial class GameUI
    {
        /// <summary>true: the board page opened (camera to the showcase view), false: closed.</summary>
        public event Action<bool> ShowcaseRequested;

        // Three colours per venue for the small preview strip on its card.
        static readonly Color[][] k_VenueColors =
        {
            new[] { UIKit.Hex(0x1a1a1d), UIKit.Hex(0x5a3a26), UIKit.Hex(0xff3b3b) },
            new[] { UIKit.Hex(0x050507), UIKit.Hex(0xff3b3b), UIKit.Hex(0xf4f1ea) },
            new[] { UIKit.Hex(0x8c3b26), UIKit.Hex(0x6b6b6b), UIKit.Hex(0xc49a64) },
            new[] { UIKit.Hex(0x4a5a4c), UIKit.Hex(0x4e2f1c), UIKit.Hex(0x8a1d16) },
        };

        public void ShowBoardPage(Action back, bool showcase = true)
        {
            ClearScreens();
            var s = m_Settings;
            if (showcase) ShowcaseRequested?.Invoke(true);

            void Changed()
            {
                s.Save();
                SettingsChanged?.Invoke();
            }

            void Done()
            {
                if (showcase) ShowcaseRequested?.Invoke(false);
                back?.Invoke();
            }

            var holder = UIKit.Fill("board-page");
            var panel = UIKit.Column();
            panel.style.position = Position.Absolute;
            panel.style.left = 28f;
            panel.style.top = 28f;
            panel.style.bottom = 28f;
            panel.style.width = 620f;
            panel.style.backgroundColor = UIKit.Background;
            panel.style.overflow = Overflow.Hidden;
            UIKit.Radius(panel, 20f);
            UIKit.Border(panel, 1f, UIKit.Line);
            panel.pickingMode = PickingMode.Position;
            holder.Add(panel);

            var bar = UIKit.Row();
            bar.style.height = 3f;
            foreach (var c in new[] { UIKit.Green, UIKit.Sand, UIKit.Accent })
            {
                var part = UIKit.Element();
                part.style.flexGrow = 1f;
                part.style.height = 3f;
                part.style.backgroundColor = c;
                bar.Add(part);
            }
            panel.Add(bar);

            var head = UIKit.Column();
            UIKit.Padding(head, 22f, 28f);
            head.style.paddingBottom = 6f;
            var kick = UIKit.Row();
            kick.Add(Logo(18f));
            var kicker = UIKit.Kicker("DARTFORGE · DEIN SETUP");
            kicker.style.marginLeft = 10f;
            kicker.style.marginBottom = 0f;
            kick.Add(kicker);
            head.Add(kick);
            head.Add(UIKit.Display("BOARD & KULISSE", 52f, UIKit.Cream));
            head.Add(UIKit.Text("Alles ändert sich sofort – rechts siehst du das Ergebnis.", 15f, false, UIKit.Muted));
            panel.Add(head);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.style.flexShrink = 1f;
            scroll.contentContainer.style.paddingLeft = 28f;
            scroll.contentContainer.style.paddingRight = 22f;
            scroll.contentContainer.style.paddingBottom = 12f;
            panel.Add(scroll);

            // ----- 01 Venue
            scroll.Add(UIKit.SectionTitle("01 · Kulisse"));
            var venues = UIKit.Row();
            venues.style.flexWrap = Wrap.Wrap;
            venues.style.alignItems = Align.FlexStart;
            var venueCards = new List<(Button card, int index)>();
            void RefreshVenues()
            {
                foreach (var (card, index) in venueCards) StyleCard(card, (int)s.venue == index);
            }
            for (int i = 0; i < GameSettings.VenueNames.Length; i++)
            {
                int index = i;
                var card = OptionCard(() =>
                {
                    s.venue = (Venue)index;
                    RefreshVenues();
                    Changed();
                }, 272f);
                var strip = UIKit.Row();
                strip.style.height = 6f;
                strip.style.marginBottom = 10f;
                foreach (var c in k_VenueColors[i])
                {
                    var part = UIKit.Element();
                    part.style.flexGrow = 1f;
                    part.style.height = 6f;
                    part.style.backgroundColor = c;
                    strip.Add(part);
                }
                UIKit.Radius(strip, 3f);
                strip.style.overflow = Overflow.Hidden;
                card.Add(strip);
                card.Add(UIKit.Display(GameSettings.VenueNames[i].ToUpperInvariant(), 24f, UIKit.Cream));
                var desc = UIKit.Text(GameSettings.VenueDescriptions[i], 13f, false, UIKit.Muted);
                desc.style.marginTop = 4f;
                card.Add(desc);
                UIKit.IgnorePicking(card);
                card.pickingMode = PickingMode.Position;
                venueCards.Add((card, index));
                venues.Add(card);
            }
            RefreshVenues();
            scroll.Add(venues);

            // ----- 02 Light
            scroll.Add(UIKit.SectionTitle("02 · Licht"));
            scroll.Add(UIKit.Segmented(GameSettings.LightingNames, (int)s.lighting, i => { s.lighting = (BoardLighting)i; Changed(); }));
            scroll.Add(Note("Strahler: klassisch mit Schatten · LED-Ring: gleichmäßig, fast schattenfrei · Bühnenlicht: zwei Spots wie im Fernsehen."));

            // ----- 03 Board
            scroll.Add(UIKit.SectionTitle("03 · Board"));
            scroll.Add(SubTitle("Farben"));
            var palettes = UIKit.Row();
            palettes.style.flexWrap = Wrap.Wrap;
            var paletteCards = new List<(Button card, int index)>();
            void RefreshPalettes()
            {
                foreach (var (card, index) in paletteCards) StyleCard(card, (int)s.boardColors == index);
            }
            for (int i = 0; i < GameSettings.BoardColorNames.Length; i++)
            {
                int index = i;
                var card = OptionCard(() =>
                {
                    s.boardColors = (BoardColors)index;
                    RefreshPalettes();
                    Changed();
                }, 132f);
                var face = BoardPalette.Face((BoardColors)i);
                var dots = UIKit.Row();
                dots.style.marginBottom = 8f;
                foreach (var v in new[] { face.Dark, face.Light, face.RingOnDark, face.RingOnLight })
                {
                    var dot = Dot(new Color(v.x, v.y, v.z), 18f);
                    dot.style.marginRight = 4f;
                    UIKit.Border(dot, 1f, new Color(1f, 1f, 1f, 0.18f));
                    dots.Add(dot);
                }
                card.Add(dots);
                card.Add(UIKit.Text(GameSettings.BoardColorNames[i], 15f, true, UIKit.Cream));
                UIKit.IgnorePicking(card);
                card.pickingMode = PickingMode.Position;
                paletteCards.Add((card, index));
                palettes.Add(card);
            }
            RefreshPalettes();
            scroll.Add(palettes);

            scroll.Add(SubTitle("Drahtspinne"));
            scroll.Add(UIKit.Segmented(GameSettings.SpiderNames, (int)s.spider, i => { s.spider = (SpiderStyle)i; Changed(); }));
            scroll.Add(SubTitle("Zahlenring"));
            scroll.Add(UIKit.Segmented(GameSettings.NumberRingNames, (int)s.numberRing, i => { s.numberRing = (NumberRingStyle)i; Changed(); }));
            scroll.Add(Note("„Weiß gedruckt“ ist am besten lesbar, die Drahtzahlen sehen am echtesten aus."));

            // ----- 04 Surround
            scroll.Add(UIKit.SectionTitle("04 · Surround"));
            var swatches = UIKit.Row();
            var swatchList = new List<(Button b, int index)>();
            Label surroundName = UIKit.Text(GameSettings.SurroundNames[(int)s.surround], 15f, true, UIKit.Cream);
            void RefreshSwatches()
            {
                foreach (var (b, index) in swatchList)
                {
                    bool on = (int)s.surround == index;
                    UIKit.Border(b, on ? 3f : 1f, on ? UIKit.Accent : UIKit.GhostBorder);
                }
                surroundName.text = GameSettings.SurroundNames[(int)s.surround];
            }
            for (int i = 0; i < GameSettings.SurroundNames.Length; i++)
            {
                int index = i;
                var sw = new Button(() =>
                {
                    AudioManager.Ui(Sfx.Click, 0.5f);
                    s.surround = (SurroundColor)index;
                    RefreshSwatches();
                    Changed();
                });
                sw.text = string.Empty;
                sw.style.width = 44f;
                sw.style.height = 44f;
                // The foam colours are dark; show them a bit brighter so the swatches can be told apart.
                Color c = BoardPalette.Surround((SurroundColor)i);
                sw.style.backgroundColor = new Color(Mathf.Min(1f, c.r * 1.8f + 0.04f), Mathf.Min(1f, c.g * 1.8f + 0.04f), Mathf.Min(1f, c.b * 1.8f + 0.04f));
                UIKit.Radius(sw, 22f);
                UIKit.Margin(sw, 2f, 10f, 2f, 0f);
                UIKit.Padding(sw, 0f);
                swatchList.Add((sw, index));
                swatches.Add(sw);
            }
            surroundName.style.marginLeft = 6f;
            swatches.Add(surroundName);
            RefreshSwatches();
            scroll.Add(swatches);
            scroll.Add(UIKit.Toggle("DARTFORGE-Aufdruck", s.surroundLogo, v => { s.surroundLogo = v; Changed(); }));

            var footer = UIKit.Row();
            UIKit.Padding(footer, 14f, 28f);
            footer.style.borderTopWidth = 1f;
            footer.style.borderTopColor = UIKit.Line;
            footer.Add(UIKit.Mono("WIRD AUTOMATISCH GESPEICHERT", 11f, UIKit.Muted, 1.5f));
            footer.Add(UIKit.Spacer());
            footer.Add(UIKit.Button("Fertig", Done, true, 200f, 18f));
            panel.Add(footer);

            m_Screens.Add(holder);
        }

        /// <summary>Clickable card (for option grids); call <see cref="StyleCard"/> to show the selection.</summary>
        static Button OptionCard(Action onClick, float width)
        {
            var b = new Button(() =>
            {
                AudioManager.Ui(Sfx.Click, 0.6f);
                onClick?.Invoke();
            });
            b.text = string.Empty;
            b.style.width = width;
            b.style.flexDirection = FlexDirection.Column;
            b.style.alignItems = Align.FlexStart;
            b.style.justifyContent = Justify.FlexStart;
            b.style.backgroundColor = UIKit.Card;
            UIKit.Padding(b, 14f, 14f);
            UIKit.Radius(b, 14f);
            UIKit.Margin(b, 4f, 10f, 6f, 0f);
            b.style.whiteSpace = WhiteSpace.Normal;
            return b;
        }

        static void StyleCard(Button card, bool selected)
        {
            card.style.backgroundColor = selected ? UIKit.Tint(UIKit.Accent, 0.12f) : UIKit.Card;
            UIKit.Border(card, selected ? 2f : 1f, selected ? UIKit.Accent : UIKit.Line);
        }

        static Label SubTitle(string text)
        {
            var l = UIKit.Mono(text.ToUpperInvariant(), 11f, UIKit.Muted, 1.8f);
            UIKit.Margin(l, 10f, 0f, 4f, 0f);
            return l;
        }

        static Label Note(string text)
        {
            var l = UIKit.Text(text, 13f, false, UIKit.Muted);
            UIKit.Margin(l, 4f, 0f, 2f, 0f);
            return l;
        }
    }
}
