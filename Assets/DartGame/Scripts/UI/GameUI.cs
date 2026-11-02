using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DartGame
{
    /// <summary>
    /// All menus and the in-game HUD, built in code with UI Toolkit (German texts).
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        public event Action<MatchSettings> StartMatchRequested;
        public event Action TrainingRequested;
        public event Action WorkshopRequested;
        public event Action ResumeRequested;
        public event Action MainMenuRequested;
        public event Action RematchRequested;
        public event Action SettingsChanged;
        public event Action PauseRequested;

        UIDocument m_Document;
        VisualElement m_Root;
        VisualElement m_Screens;
        VisualElement m_Hud;
        VisualElement m_Overlay;
        public VisualElement WorkshopLayer { get; private set; }

        GameSettings m_Settings;
        DartLibrary m_Library;
        Camera m_Camera;

        // HUD elements
        VisualElement m_Scoreboard;
        Label m_GameTitle;
        Label m_LegInfo;
        readonly Label[] m_DartSlots = new Label[3];
        Label m_VisitTotal;
        Label m_Hint;
        Label m_Message;
        Label m_MessageSub;
        float m_MessageUntil;
        VisualElement m_PopLayer;
        readonly List<Pop> m_Pops = new List<Pop>();

        class Pop
        {
            public VisualElement Element;
            public Vector3 World;
            public float Born;
        }
        VisualElement m_PowerPanel;
        VisualElement m_PowerFill;
        VisualElement m_LateralMark;
        Label m_PowerText;
        float m_PowerUntil;
        VisualElement m_AimDot;
        Label m_DartInfo;
        Label m_Controls;
        Label m_Concentration;
        VisualElement m_Pause;

        // Loading (website preloader: DARTFORGE, counter 000 -> 180, red bar)
        VisualElement m_Loading;
        Label m_LoadingStatus;
        Label m_LoadingCounter;
        VisualElement m_LoadingBar;

        MatchSettings m_Setup;
        Action m_SettingsBack;

        bool m_PauseVisible;

        public bool IsBlockingScreenOpen => m_Screens.childCount > 0 || m_PauseVisible;

        public void Init(GameSettings settings, DartLibrary library, Camera camera)
        {
            m_Settings = settings;
            m_Library = library;
            m_Camera = camera;

            gameObject.SetActive(false);
            m_Document = gameObject.AddComponent<UIDocument>();
            var panel = Resources.Load<PanelSettings>("DartGame/DartPanelSettings");
            if (panel == null)
            {
                Debug.LogWarning("DartGame: PanelSettings not found in Resources, creating a default one (controls may look unstyled).");
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
            }
            m_Document.panelSettings = panel;
            gameObject.SetActive(true);

            m_Root = m_Document.rootVisualElement;
            m_Root.style.flexGrow = 1f;
            m_Root.pickingMode = PickingMode.Ignore;
            Fonts.Apply(m_Root, Fonts.Body);

            m_Hud = UIKit.Fill("hud");
            WorkshopLayer = UIKit.Fill("workshop");
            m_Screens = UIKit.Fill("screens");
            m_Overlay = UIKit.Fill("overlay");
            m_Root.Add(m_Hud);
            m_Root.Add(WorkshopLayer);
            m_Root.Add(m_Screens);
            m_Root.Add(m_Overlay);

            BuildHud();
            BuildOverlay();
            m_Hud.style.display = DisplayStyle.None;
            m_Setup = LoadSetup();
        }

        public bool IsPointerOverUI(Vector2 screenPosition)
        {
            var panel = m_Root?.panel;
            if (panel == null) return false;
            Vector2 flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 p = RuntimePanelUtils.ScreenToPanel(panel, flipped);
            var picked = panel.Pick(p);
            return picked != null && picked.pickingMode == PickingMode.Position && picked != m_Root;
        }

        // ----- Screens ----------------------------------------------------------------------------------------

        void ClearScreens() => m_Screens.Clear();

        /// <summary>
        /// Full screen page in the style of a website section: opaque background, kicker + big headline,
        /// scrollable content and a fixed footer for the buttons.
        /// </summary>
        VisualElement Page(string kicker, string title, out ScrollView scroll, out VisualElement footer, float width = 1180f)
        {
            ClearScreens();
            var page = UIKit.Fill("page");
            page.style.backgroundColor = UIKit.Background;
            page.style.alignItems = Align.Center;
            page.pickingMode = PickingMode.Position;

            // Thin bar in the website colours (green · cream · red) along the top.
            var bar = UIKit.Row();
            bar.style.position = Position.Absolute;
            bar.style.left = 0f;
            bar.style.right = 0f;
            bar.style.top = 0f;
            bar.style.height = 3f;
            foreach (var c in new[] { UIKit.Green, UIKit.Sand, UIKit.Accent })
            {
                var part = UIKit.Element();
                part.style.flexGrow = 1f;
                part.style.height = 3f;
                part.style.backgroundColor = c;
                bar.Add(part);
            }
            page.Add(bar);

            var column = UIKit.Column();
            column.style.width = width;
            column.style.maxWidth = Length.Percent(94f);
            column.style.flexGrow = 1f;
            column.style.paddingTop = 44f;
            column.style.paddingBottom = 26f;
            page.Add(column);

            var head = UIKit.Row();
            head.Add(Logo(22f));
            var kick = UIKit.Kicker(kicker);
            kick.style.marginLeft = 12f;
            kick.style.marginBottom = 0f;
            head.Add(kick);
            column.Add(head);
            var headline = UIKit.Display(title, 66f, UIKit.Cream);
            headline.style.marginTop = 4f;
            column.Add(headline);

            scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.style.flexShrink = 1f;
            scroll.style.marginTop = 6f;
            column.Add(scroll);

            footer = UIKit.Row();
            footer.style.marginTop = 14f;
            footer.style.paddingTop = 16f;
            footer.style.borderTopWidth = 1f;
            footer.style.borderTopColor = UIKit.Line;
            column.Add(footer);

            m_Screens.Add(page);
            return column;
        }

        public void HideScreens() => ClearScreens();

        public void ShowMainMenu()
        {
            ClearScreens();
            m_Hud.style.display = DisplayStyle.None;
            WorkshopLayer.Clear();
            HidePause();

            var holder = UIKit.Fill();
            // Dark shade on the left so the text reads well over the 3D scene (like the website hero).
            var shade = UIKit.Row();
            shade.style.position = Position.Absolute;
            shade.style.left = 0f;
            shade.style.top = 0f;
            shade.style.bottom = 0f;
            shade.style.width = Length.Percent(62f);
            shade.style.alignItems = Align.Stretch;
            const int strips = 16;
            for (int i = 0; i < strips; i++)
            {
                var strip = UIKit.Element();
                strip.style.flexGrow = 1f;
                float k = i / (float)(strips - 1);
                strip.style.backgroundColor = new Color(UIKit.Background.r, UIKit.Background.g, UIKit.Background.b, Mathf.Lerp(0.9f, 0f, k * k * (3f - 2f * k)));
                strip.pickingMode = PickingMode.Ignore;
                shade.Add(strip);
            }
            shade.pickingMode = PickingMode.Ignore;
            holder.Add(shade);

            holder.Add(TopBar());

            var col = UIKit.Column();
            col.style.position = Position.Absolute;
            col.style.left = 120f;
            col.style.top = 0f;
            col.style.bottom = 0f;
            col.style.width = 640f;
            col.style.justifyContent = Justify.Center;
            col.pickingMode = PickingMode.Ignore;

            var eyebrow = UIKit.Row();
            eyebrow.Add(Dot(UIKit.Accent, 8f));
            var eyebrowText = UIKit.Mono("EIN DARTSPIEL VON TARIK  ·  STEEL-TIP", 14f, new Color(0.81f, 0.8f, 0.83f), 2f);
            eyebrowText.style.marginLeft = 10f;
            eyebrow.Add(eyebrowText);
            col.Add(eyebrow);

            var dart = UIKit.Display("DART", 168f, UIKit.Cream);
            dart.style.marginTop = 6f;
            dart.style.marginBottom = -46f;
            col.Add(dart);
            var forge = UIKit.Display("FORGE", 168f, new Color(UIKit.Cream.r, UIKit.Cream.g, UIKit.Cream.b, 0.04f));
            forge.style.unityTextOutlineWidth = 0.22f;
            forge.style.unityTextOutlineColor = UIKit.Cream;
            col.Add(forge);

            var tagline = UIKit.Mono("Schmiede deinen Pfeil. Wirf die 180.", 22f, UIKit.Accent, 0.5f);
            tagline.style.marginTop = 4f;
            col.Add(tagline);
            var lead = UIKit.Text("Ein ultrarealistisches Dartspiel, in dem du deine Pfeile selbst baust: Gewicht, Barrel, Grip und Flights. " +
                                  "Jede Entscheidung verändert, wie dein Pfeil fliegt.", 18f, false, new Color(0.71f, 0.7f, 0.73f));
            lead.style.maxWidth = 500f;
            lead.style.marginTop = 16f;
            lead.style.marginBottom = 30f;
            col.Add(lead);

            var ctas = UIKit.Row();
            ctas.pickingMode = PickingMode.Ignore;
            var play = UIKit.Button("Spielen   →", ShowSetup, true, 230f, 20f);
            play.style.marginRight = 12f;
            ctas.Add(play);
            ctas.Add(UIKit.Button("Pfeil-Editor", () => WorkshopRequested?.Invoke(), false, 210f, 20f));
            col.Add(ctas);

            var more = UIKit.Row();
            more.style.marginTop = 6f;
            more.pickingMode = PickingMode.Ignore;
            void More(string label, Action action)
            {
                var b = UIKit.Button(label, action, false, 0f, 16f);
                b.style.marginRight = 10f;
                more.Add(b);
            }
            More("Training", () => TrainingRequested?.Invoke());
            More("Einstellungen", () => ShowSettings(ShowMainMenu));
            More("Beenden", Quit);
            col.Add(more);
            holder.Add(col);

            // Small card bottom right: the active dart (like the "Probewurf" HUD on the website).
            var active = m_Library.Active;
            if (active != null)
            {
                var m = DartPhysicalModel.Compute(active);
                var card = UIKit.Panel(18f);
                card.style.position = Position.Absolute;
                card.style.right = 48f;
                card.style.bottom = 44f;
                card.style.width = 300f;
                card.pickingMode = PickingMode.Position;
                var head = UIKit.Row();
                head.Add(UIKit.Kicker("Dein Pfeil"));
                head.Add(UIKit.Spacer());
                head.Add(UIKit.Mono($"{m.NominalWeightGrams:0.0} g", 13f, UIKit.Muted));
                card.Add(head);
                card.Add(UIKit.Display(active.name.ToUpperInvariant(), 34f, UIKit.Cream));
                card.Add(UIKit.Mono($"{DartCatalog.BarrelMaterialNames[(int)active.barrelMaterial]}  ·  {DartCatalog.BarrelShapeNames[(int)active.barrelShape]}  ·  {DartCatalog.GripNames[(int)active.gripStyle]}", 12f, UIKit.Muted, 0.4f));
                var change = UIKit.Button("Pfeil ändern", () => WorkshopRequested?.Invoke(), false, 0f, 14f);
                change.style.marginTop = 12f;
                card.Add(change);
                holder.Add(card);
            }
            m_Screens.Add(holder);
        }

        /// <summary>DARTFORGE logo: the dartboard rings of the website (green, cream, red bull).</summary>
        static VisualElement Logo(float size = 20f)
        {
            var outer = UIKit.Element();
            outer.style.width = size;
            outer.style.height = size;
            UIKit.Radius(outer, size * 0.5f);
            UIKit.Border(outer, size * 0.1f, UIKit.Green);
            outer.style.alignItems = Align.Center;
            outer.style.justifyContent = Justify.Center;
            var mid = UIKit.Element();
            mid.style.width = size * 0.55f;
            mid.style.height = size * 0.55f;
            UIKit.Radius(mid, size * 0.275f);
            UIKit.Border(mid, size * 0.075f, UIKit.Sand);
            mid.style.alignItems = Align.Center;
            mid.style.justifyContent = Justify.Center;
            mid.Add(Dot(UIKit.AccentDark, size * 0.24f));
            outer.Add(mid);
            outer.pickingMode = PickingMode.Ignore;
            return outer;
        }

        static VisualElement Dot(Color color, float size)
        {
            var d = UIKit.Element();
            d.style.width = size;
            d.style.height = size;
            UIKit.Radius(d, size * 0.5f);
            d.style.backgroundColor = color;
            d.pickingMode = PickingMode.Ignore;
            return d;
        }

        /// <summary>Navigation bar of the website: logo left, small status pill right.</summary>
        static VisualElement TopBar()
        {
            var bar = UIKit.Row();
            bar.style.position = Position.Absolute;
            bar.style.top = 18f;
            bar.style.left = 24f;
            bar.style.right = 24f;
            bar.style.height = 52f;
            bar.style.backgroundColor = new Color(0.04f, 0.04f, 0.047f, 0.82f);
            UIKit.Radius(bar, 16f);
            UIKit.Border(bar, 1f, UIKit.Line);
            UIKit.Padding(bar, 0f, 18f);
            bar.Add(Logo(20f));
            var name = UIKit.Display("DARTFORGE", 24f, UIKit.Cream);
            name.style.marginLeft = 10f;
            name.style.letterSpacing = 1.5f;
            bar.Add(name);
            bar.Add(UIKit.Spacer());
            var pill = UIKit.Row();
            pill.style.backgroundColor = UIKit.Mix(UIKit.Background, UIKit.Accent, 0.1f);
            UIKit.Border(pill, 1f, UIKit.Mix(UIKit.Background, UIKit.Accent, 0.4f));
            UIKit.Radius(pill, 10f);
            UIKit.Padding(pill, 6f, 12f);
            pill.Add(Dot(UIKit.Accent, 7f));
            var pillText = UIKit.Mono("SPIELBEREIT  ·  V" + GameVersion.Current, 11f, new Color(1f, 0.54f, 0.54f), 1.2f);
            pillText.style.marginLeft = 8f;
            pill.Add(pillText);
            bar.Add(pill);
            UIKit.IgnorePicking(bar);
            return bar;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ----- Match setup ------------------------------------------------------------------------------------

        struct ModeCard
        {
            public GameType Type;
            public string Name;
            public string Short;
            public string Rules;
            public Color Color;
        }

        // Mode cards with the colours and texts of the website ("05 · Spielmodi").
        static readonly ModeCard[] k_Modes =
        {
            new ModeCard { Type = GameType.X501, Name = "501", Short = "Hauptmodus · Double Out", Color = UIKit.Hex(0xff3b3b),
                Rules = "Der Klassiker. Von 501 runter auf genau null, der letzte Pfeil muss ein Doppel sein." },
            new ModeCard { Type = GameType.X301, Name = "301", Short = "Für zwischendurch", Color = UIKit.Hex(0xff3b3b),
                Rules = "Wie 501, nur kürzer. Ideal für eine schnelle Runde." },
            new ModeCard { Type = GameType.X701, Name = "701", Short = "Für lange Abende", Color = UIKit.Hex(0xff3b3b),
                Rules = "Wie 501, mit mehr Anlauf. Gut für Teams und lange Duelle." },
            new ModeCard { Type = GameType.Cricket, Name = "Cricket", Short = "15–20 + Bull schließen", Color = UIKit.Hex(0x16a35a),
                Rules = "15 bis 20 und Bull jeweils dreimal treffen, um sie zu schließen. Danach punktest du, wo der Gegner noch offen ist." },
            new ModeCard { Type = GameType.AroundTheClock, Name = "Around\nthe Clock", Short = "1 → 20, dann Bull", Color = UIKit.Hex(0x22d3ee),
                Rules = "Triff alle Zahlen von 1 bis 20 der Reihe nach, zum Schluss das Bull. Perfekt zum Aufwärmen und für die Präzision." },
            new ModeCard { Type = GameType.Shanghai, Name = "Shanghai", Short = "S + D + T = Sieg", Color = UIKit.Hex(0xff2e88),
                Rules = "Jede Runde eine neue Zahl. Single, Double und Triple in derselben Aufnahme gewinnen das Spiel sofort." },
            new ModeCard { Type = GameType.Bobs27, Name = "Bob's 27", Short = "Doppel-Training", Color = UIKit.Hex(0xa78bfa),
                Rules = "Du startest mit 27 Punkten und gehst alle Doppel durch (D1 bis D20, dann Bull). Treffer bringen Punkte, Fehlwürfe kosten welche." }
        };

        static ModeCard CardOf(GameType t)
        {
            foreach (var m in k_Modes)
                if (m.Type == t) return m;
            return k_Modes[0];
        }

        MatchSettings LoadSetup()
        {
            try
            {
                string json = PlayerPrefs.GetString("DartGame.LastSetup", "");
                if (!string.IsNullOrEmpty(json))
                {
                    var s = JsonUtility.FromJson<MatchSettings>(json);
                    if (s != null && s.players != null && s.players.Count > 0) return s;
                }
            }
            catch (Exception)
            {
                // Ignore broken preferences.
            }
            var def = new MatchSettings();
            def.players.Add(new PlayerSetup { name = "Spieler 1", kind = PlayerKind.Human });
            def.players.Add(new PlayerSetup { name = "CPU", kind = PlayerKind.Cpu, cpuLevel = 3 });
            return def;
        }

        void SaveSetup()
        {
            PlayerPrefs.SetString("DartGame.LastSetup", JsonUtility.ToJson(m_Setup));
            PlayerPrefs.Save();
        }

        VisualElement m_SetupCards, m_SetupRules, m_SetupPlayers;

        public void ShowSetup()
        {
            if (m_Setup.type == GameType.Training) m_Setup.type = GameType.X501;
            Page("Neues Spiel", "GAME ON.", out var scroll, out var footer);

            scroll.Add(UIKit.SectionTitle("01 · Spielmodus"));
            m_SetupCards = UIKit.Column();
            scroll.Add(m_SetupCards);
            scroll.Add(UIKit.SectionTitle("02 · Regeln"));
            m_SetupRules = UIKit.Column();
            scroll.Add(m_SetupRules);
            scroll.Add(UIKit.SectionTitle("03 · Spieler"));
            m_SetupPlayers = UIKit.Column();
            scroll.Add(m_SetupPlayers);
            RefreshSetup();

            footer.Add(UIKit.Button("Zurück", ShowMainMenu, false, 180f));
            footer.Add(UIKit.Spacer());
            footer.Add(UIKit.Button("Game on   →", () =>
            {
                foreach (var pl in m_Setup.players)
                {
                    if (string.IsNullOrWhiteSpace(pl.name)) pl.name = pl.kind == PlayerKind.Cpu ? "CPU" : "Spieler";
                    if (m_Library.Get(pl.dartId) == null) pl.dartId = m_Library.Active?.id;
                }
                SaveSetup();
                StartMatchRequested?.Invoke(m_Setup);
            }, true, 280f, 20f));
        }

        /// <summary>Rebuilds the parts of the setup page (keeps the page and its scroll position).</summary>
        void RefreshSetup()
        {
            BuildModeCards(m_SetupCards);
            BuildRules(m_SetupRules);
            BuildPlayers(m_SetupPlayers);
        }

        void BuildModeCards(VisualElement root)
        {
            root.Clear();
            var cards = UIKit.Row();
            cards.style.flexWrap = Wrap.Wrap;
            cards.style.alignItems = Align.Stretch;
            foreach (var mode in k_Modes)
            {
                var m = mode;
                bool selected = m_Setup.type == m.Type;
                Color normal = selected ? UIKit.Tint(m.Color, 0.16f) : UIKit.Card;
                var card = new Button(() =>
                {
                    AudioManager.Ui(Sfx.Click, 0.6f);
                    m_Setup.type = m.Type;
                    RefreshSetup();
                });
                card.text = string.Empty;
                card.style.width = 156f;
                card.style.height = 134f;
                card.style.flexDirection = FlexDirection.Column;
                card.style.alignItems = Align.FlexStart;
                card.style.justifyContent = Justify.FlexStart;
                card.style.unityTextAlign = TextAnchor.UpperLeft;
                UIKit.Padding(card, 14f, 14f);
                UIKit.Margin(card, 0f, 10f, 10f, 0f);
                UIKit.Radius(card, 16f);
                card.style.backgroundColor = normal;
                UIKit.Border(card, selected ? 2f : 1f, selected ? m.Color : UIKit.Line);

                var stripe = UIKit.Element();
                stripe.style.width = 28f;
                stripe.style.height = 4f;
                stripe.style.marginBottom = 14f;
                UIKit.Radius(stripe, 2f);
                stripe.style.backgroundColor = m.Color;
                card.Add(stripe);
                bool twoLines = m.Name.Contains("\n");
                var title = UIKit.Display(m.Name.ToUpperInvariant(), twoLines ? 24f : (m.Name.Length > 7 ? 26f : 32f), UIKit.Cream);
                title.style.unityTextAlign = TextAnchor.UpperLeft;
                card.Add(title);
                card.Add(UIKit.Spacer());
                var sub = UIKit.Mono(m.Short, 11f, selected ? UIKit.Cream : UIKit.Muted, 0.3f);
                sub.style.unityTextAlign = TextAnchor.LowerLeft;
                card.Add(sub);
                card.RegisterCallback<PointerEnterEvent>(_ => { if (m_Setup.type != m.Type) card.style.backgroundColor = UIKit.CardHover; });
                card.RegisterCallback<PointerLeaveEvent>(_ => card.style.backgroundColor = normal);
                foreach (var child in card.Children()) child.pickingMode = PickingMode.Ignore;
                cards.Add(card);
            }
            root.Add(cards);

            var current = CardOf(m_Setup.type);
            var info = UIKit.Row();
            info.style.alignItems = Align.FlexStart;
            info.style.backgroundColor = UIKit.Card;
            UIKit.Border(info, 1f, UIKit.Line);
            UIKit.Radius(info, 14f);
            UIKit.Padding(info, 14f, 16f);
            info.style.marginTop = 4f;
            info.style.marginRight = 10f;
            var dot = Dot(current.Color, 10f);
            dot.style.marginTop = 6f;
            dot.style.marginRight = 12f;
            info.Add(dot);
            var text = UIKit.Column();
            text.style.flexShrink = 1f;
            text.Add(UIKit.Text(current.Name.Replace("\n", " "), 18f, true, UIKit.Cream));
            text.Add(UIKit.Text(current.Rules, 16f, false, UIKit.Hex(0xb5b2ba)));
            info.Add(text);
            root.Add(info);
        }

        void BuildRules(VisualElement root)
        {
            root.Clear();
            var t = m_Setup.type;
            bool x01 = t == GameType.X501 || t == GameType.X301 || t == GameType.X701;
            if (t == GameType.Bobs27)
            {
                root.Add(UIKit.FormRow("Ablauf", UIKit.Text("21 Runden: D1 bis D20, dann Bull. Start mit 27 Punkten, bei null ist man raus.", 16f, false, UIKit.Muted)));
            }
            else
            {
                var legs = new[] { "1", "2", "3", "4", "5", "6", "7" };
                root.Add(UIKit.FormRow("Legs zum Sieg (First to)", UIKit.Segmented(legs, Mathf.Clamp(m_Setup.legsToWin, 1, 7) - 1, i => m_Setup.legsToWin = i + 1)));
            }
            if (x01)
            {
                root.Add(UIKit.FormRow("Start", UIKit.Segmented(new[] { "Straight In", "Double In" }, (int)m_Setup.inMode, i => m_Setup.inMode = (InMode)i)));
                root.Add(UIKit.FormRow("Finish", UIKit.Segmented(new[] { "Double Out", "Master Out", "Single Out" }, (int)m_Setup.outMode, i => m_Setup.outMode = (OutMode)i)));
            }
            if (t == GameType.Shanghai)
                root.Add(UIKit.FormRow("Runden", UIKit.Segmented(new[] { "7 Runden (1–7)", "20 Runden (1–20)" }, m_Setup.rounds >= 20 ? 1 : 0, i => m_Setup.rounds = i == 1 ? 20 : 7)));
        }

        void BuildPlayers(VisualElement root)
        {
            root.Clear();
            var dartNames = new List<string>();
            foreach (var d in m_Library.Designs)
                dartNames.Add($"{d.name}  ·  {DartPhysicalModel.Compute(d).NominalWeightGrams:0.0} g");
            for (int i = 0; i < m_Setup.players.Count; i++)
            {
                var p = m_Setup.players[i];
                int index = i;
                var row = UIKit.Row();
                row.style.marginBottom = 8f;
                row.style.marginRight = 10f;
                row.style.backgroundColor = UIKit.Card;
                UIKit.Border(row, 1f, UIKit.Line);
                UIKit.Radius(row, 14f);
                UIKit.Padding(row, 10f, 14f);

                var number = UIKit.Display((i + 1).ToString(), 30f, UIKit.Accent);
                number.style.width = 30f;
                row.Add(number);

                var name = new TextField();
                name.value = p.name;
                name.maxLength = 14;
                name.style.width = 190f;
                name.style.fontSize = 16f;
                name.RegisterValueChangedCallback(e => p.name = e.newValue);
                row.Add(name);

                var kind = UIKit.Segmented(new[] { "Mensch", "CPU" }, (int)p.kind, k =>
                {
                    p.kind = (PlayerKind)k;
                    if (p.kind == PlayerKind.Cpu && (p.name.StartsWith("Spieler") || string.IsNullOrWhiteSpace(p.name))) p.name = "CPU " + (index + 1);
                    if (p.kind == PlayerKind.Human && p.name.StartsWith("CPU")) p.name = "Spieler " + (index + 1);
                    BuildPlayers(root);
                }, 14f);
                kind.style.marginLeft = 8f;
                kind.style.flexWrap = Wrap.NoWrap;
                row.Add(kind);

                if (p.kind == PlayerKind.Cpu)
                {
                    var level = UIKit.Stepper(CpuProfile.LevelNames, CpuProfile.ClampLevel(p.cpuLevel) - 1, l => p.cpuLevel = l + 1, 220f);
                    level.style.marginLeft = 8f;
                    row.Add(level);
                }

                int dartIndex = 0;
                for (int k = 0; k < m_Library.Designs.Count; k++)
                    if (m_Library.Designs[k].id == p.dartId) dartIndex = k;
                if (m_Library.Get(p.dartId) == null && m_Library.Active != null)
                {
                    for (int k = 0; k < m_Library.Designs.Count; k++)
                        if (m_Library.Designs[k].id == m_Library.Active.id) dartIndex = k;
                    p.dartId = m_Library.Designs[dartIndex].id;
                }
                var dart = new DropdownField(dartNames, dartIndex);
                dart.style.flexGrow = 1f;
                dart.style.marginLeft = 8f;
                dart.RegisterValueChangedCallback(_ => p.dartId = m_Library.Designs[dart.index].id);
                row.Add(dart);

                if (m_Setup.players.Count > 1)
                {
                    var remove = UIKit.Button("Entfernen", () =>
                    {
                        m_Setup.players.RemoveAt(index);
                        BuildPlayers(root);
                    }, false, 0f, 14f);
                    remove.style.marginLeft = 8f;
                    row.Add(remove);
                }
                root.Add(row);
            }

            if (m_Setup.players.Count < 4)
            {
                var add = UIKit.Button("+ Spieler hinzufügen", () =>
                {
                    int n = m_Setup.players.Count + 1;
                    m_Setup.players.Add(new PlayerSetup { name = "Spieler " + n, kind = PlayerKind.Human, dartId = m_Library.Active?.id });
                    BuildPlayers(root);
                }, false, 260f, 16f);
                root.Add(add);
            }
        }

        // ----- Settings -----------------------------------------------------------------------------------------

        public void ShowSettings(Action back)
        {
            m_SettingsBack = back;
            Page("DARTFORGE", "EINSTELLUNGEN", out var scroll, out var footer, 980f);
            var s = m_Settings;

            void Changed()
            {
                s.Save();
                SettingsChanged?.Invoke();
            }

            scroll.Add(UIKit.SectionTitle("01 · Wurf"));
            scroll.Add(UIKit.FormRow("Wurfsteuerung", UIKit.Segmented(GameSettings.ThrowControlNames, (int)s.throwControl, i => { s.throwControl = (ThrowControl)i; Changed(); })));
            scroll.Add(UIKit.FormRow("Schwierigkeit", UIKit.Segmented(GameSettings.DifficultyNames, (int)s.difficulty, i => { s.difficulty = (Difficulty)i; Changed(); })));
            scroll.Add(UIKit.Slider("Gesten-Empfindlichkeit", 0.4f, 2.5f, s.sensitivity, v => { s.sensitivity = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Wurfkraft automatisch kalibrieren", s.autoCalibrateFlick, v => { s.autoCalibrateFlick = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Zielpunkt anzeigen", s.showAimPoint, v => { s.showAimPoint = v; Changed(); }));
            scroll.Add(UIKit.Slider("Sichtfeld (Zoom)", 14f, 45f, s.fieldOfView, v => { s.fieldOfView = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Nahansicht nach jeder Aufnahme", s.closeUpAfterVisit, v => { s.closeUpAfterVisit = v; Changed(); }));

            scroll.Add(UIKit.SectionTitle("02 · Grafik"));
            scroll.Add(UIKit.FormRow("Board-Beleuchtung", UIKit.Segmented(GameSettings.LightingNames, (int)s.lighting, i => { s.lighting = (BoardLighting)i; Changed(); })));
            scroll.Add(UIKit.Toggle("Tiefenunschärfe", s.depthOfField, v => { s.depthOfField = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Ultra-Texturen 4K (Neustart)", s.ultraTextures, v => { s.ultraTextures = v; Changed(); }));
            scroll.Add(UIKit.Slider("Board-Abnutzung (Neustart)", 0f, 1f, s.boardWear, v => { s.boardWear = v; Changed(); }));

            scroll.Add(UIKit.SectionTitle("03 · Audio"));
            scroll.Add(UIKit.Slider("Lautstärke", 0f, 1f, s.masterVolume, v => { s.masterVolume = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Kneipen-Atmosphäre", s.ambience, v => { s.ambience = v; Changed(); }));

            footer.Add(UIKit.Mono("DARTFORGE  ·  VERSION " + GameVersion.Current, 12f, UIKit.Muted, 1.5f));
            footer.Add(UIKit.Spacer());
            footer.Add(UIKit.Button("Fertig", () => m_SettingsBack?.Invoke(), true, 220f));
        }

        // ----- Pause & results ------------------------------------------------------------------------------

        public void ShowPause()
        {
            if (m_Pause == null)
            {
                m_Pause = UIKit.Fill("pause");
                m_Pause.style.alignItems = Align.Center;
                m_Pause.style.justifyContent = Justify.Center;
                m_Pause.style.backgroundColor = new Color(0.027f, 0.027f, 0.031f, 0.8f);
                m_Pause.pickingMode = PickingMode.Position;
                m_Overlay.Add(m_Pause);
            }
            m_Pause.Clear();
            var panel = UIKit.Panel(28f);
            panel.style.width = 440f;
            UIKit.Border(panel, 1f, UIKit.GhostBorder);
            panel.Add(UIKit.Kicker("Spiel angehalten"));
            panel.Add(UIKit.Display("PAUSE", 52f, UIKit.Cream));
            panel.Add(UIKit.Spacer(12f));
            panel.Add(UIKit.Button("Weiterspielen", () => ResumeRequested?.Invoke(), true));
            panel.Add(UIKit.Button("Einstellungen", () =>
            {
                m_Pause.style.display = DisplayStyle.None;
                m_PauseVisible = false;
                ShowSettings(() =>
                {
                    ClearScreens();
                    ShowPause();
                });
            }));
            panel.Add(UIKit.Button("Zum Hauptmenü", () => MainMenuRequested?.Invoke()));
            m_Pause.Add(panel);
            m_Pause.style.display = DisplayStyle.Flex;
            m_PauseVisible = true;
        }

        public void HidePause()
        {
            if (m_Pause != null) m_Pause.style.display = DisplayStyle.None;
            m_PauseVisible = false;
            ClearScreens();
        }

        public void ShowResults(GameMode game)
        {
            m_Hud.style.display = DisplayStyle.None;
            bool solo = game.Players.Count == 1;
            string winner = game.Winner != null ? game.Winner.Name : "-";
            string headline = game.Winner == null ? "SPIEL BEENDET" : solo ? "GESCHAFFT!" : winner.ToUpperInvariant() + " GEWINNT!";
            if (game is Bobs27Mode && solo && game.Winner != null && game.Winner.IsOut) headline = "RAUS!";
            Page(game.Title, headline, out var scroll, out var footer);
            var line = UIKit.Mono(game is X01Mode ? "GAME SHOT AND THE MATCH" : "SPIELENDE", 14f, UIKit.Accent, 2f);
            line.style.marginBottom = 14f;
            scroll.Add(line);

            bool x01 = game is X01Mode;
            bool cricket = game is CricketMode;
            bool points = game is ShanghaiMode || game is Bobs27Mode;
            string[] headers = x01
                ? new[] { "Spieler", "Legs", "Ø 3 Darts", "Ø First 9", "180er", "140+", "Höchstes Finish", "Doppelquote", "Darts" }
                : cricket
                    ? new[] { "Spieler", "Legs", "Punkte", "MPR", "Darts" }
                    : points
                        ? new[] { "Spieler", game is Bobs27Mode ? "Runden" : "Legs", "Punkte", game is Bobs27Mode ? "Doppel" : "Trefferquote", "Darts" }
                        : new[] { "Spieler", "Legs", "Trefferquote", "Darts" };

            var table = UIKit.Column();
            table.style.backgroundColor = UIKit.Card;
            UIKit.Border(table, 1f, UIKit.Line);
            UIKit.Radius(table, 16f);
            UIKit.Padding(table, 6f, 10f);
            table.Add(TableRow(headers, true));
            foreach (var p in game.Players)
            {
                var st = p.Stats;
                string[] cells = x01
                    ? new[] { p.Name, p.LegsWon.ToString(), st.Average3.ToString("0.00"), st.First9Average.ToString("0.00"), st.Count180.ToString(), st.Count140.ToString(), st.HighestCheckout > 0 ? st.HighestCheckout.ToString() : "-", st.CheckoutAttempts > 0 ? $"{st.CheckoutRate * 100f:0}% ({st.Checkouts}/{st.CheckoutAttempts})" : "-", st.Darts.ToString() }
                    : cricket
                        ? new[] { p.Name, p.LegsWon.ToString(), p.CricketPoints.ToString(), st.MarksPerRound.ToString("0.00"), st.Darts.ToString() }
                        : points
                            ? new[] { p.Name, game is Bobs27Mode ? $"{p.GameRounds}/{Bobs27Mode.Rounds}" : p.LegsWon.ToString(), p.GamePoints.ToString(), game is Bobs27Mode ? $"{st.Hits}/{st.Darts}" : $"{st.HitRate * 100f:0}%", st.Darts.ToString() }
                            : new[] { p.Name, p.LegsWon.ToString(), $"{st.HitRate * 100f:0}%", st.Darts.ToString() };
                table.Add(TableRow(cells, false, p == game.Winner && !solo));
            }
            scroll.Add(table);

            footer.Add(UIKit.Button("Hauptmenü", () => MainMenuRequested?.Invoke(), false, 220f));
            footer.Add(UIKit.Spacer());
            footer.Add(UIKit.Button(solo ? "Nochmal   ↑" : "Revanche   ↑", () => RematchRequested?.Invoke(), true, 260f, 20f));
        }

        VisualElement TableRow(string[] cells, bool header, bool highlight = false)
        {
            var row = UIKit.Row();
            UIKit.Padding(row, 7f, 8f);
            row.style.borderBottomWidth = 1f;
            row.style.borderBottomColor = UIKit.Line;
            if (highlight) row.style.backgroundColor = UIKit.Tint(UIKit.Accent, 0.14f);
            for (int i = 0; i < cells.Length; i++)
            {
                var l = header ? UIKit.Mono(cells[i].ToUpperInvariant(), 11f, UIKit.Muted, 1f) : UIKit.Text(cells[i], 18f, i == 0, UIKit.Cream);
                l.style.width = i == 0 ? 190f : 112f;
                l.style.unityTextAlign = i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                row.Add(l);
            }
            return row;
        }

        // ----- Loading ------------------------------------------------------------------------------------------

        void BuildOverlay()
        {
            m_Loading = UIKit.Fill("loading");
            m_Loading.style.backgroundColor = UIKit.Hex(0x050506);
            m_Loading.style.alignItems = Align.Center;
            m_Loading.style.justifyContent = Justify.Center;
            m_Loading.pickingMode = PickingMode.Position;
            var word = UIKit.Display("D A R T F O R G E", 20f, UIKit.Muted);
            word.style.letterSpacing = 8f;
            m_Loading.Add(word);
            m_LoadingCounter = UIKit.Display("000", 260f, UIKit.Cream);
            m_LoadingCounter.style.marginTop = -10f;
            m_LoadingCounter.style.marginBottom = -6f;
            m_Loading.Add(m_LoadingCounter);
            var barBg = UIKit.Element();
            barBg.style.width = 320f;
            barBg.style.height = 2f;
            barBg.style.backgroundColor = UIKit.Hex(0x1c1c20);
            m_LoadingBar = UIKit.Element();
            m_LoadingBar.style.height = 2f;
            m_LoadingBar.style.width = Length.Percent(0f);
            m_LoadingBar.style.backgroundColor = UIKit.Accent;
            barBg.Add(m_LoadingBar);
            m_Loading.Add(barBg);
            m_LoadingStatus = UIKit.Mono("", 13f, UIKit.Hex(0x5c5a62), 2f);
            m_LoadingStatus.style.marginTop = 16f;
            m_Loading.Add(m_LoadingStatus);
            m_Overlay.Add(m_Loading);
            m_Loading.style.display = DisplayStyle.None;

            m_PopLayer = UIKit.Fill("pops");
            m_Overlay.Add(m_PopLayer);

            var messageBox = UIKit.Column();
            messageBox.style.position = Position.Absolute;
            messageBox.style.left = 0f;
            messageBox.style.right = 0f;
            messageBox.style.top = Length.Percent(30f);
            messageBox.style.alignItems = Align.Center;
            messageBox.pickingMode = PickingMode.Ignore;
            m_Message = UIKit.Display("", 96f, UIKit.Cream);
            m_Message.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_Message.style.unityTextOutlineWidth = 0.12f;
            m_Message.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.85f);
            m_Message.style.opacity = 0f;
            messageBox.Add(m_Message);
            m_MessageSub = UIKit.Mono("", 18f, UIKit.Accent, 2.5f);
            m_MessageSub.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_MessageSub.style.opacity = 0f;
            messageBox.Add(m_MessageSub);
            m_Overlay.Add(messageBox);
        }

        public void ShowLoading(string status, float progress)
        {
            m_Loading.style.display = DisplayStyle.Flex;
            progress = Mathf.Clamp01(progress);
            m_LoadingStatus.text = (status ?? "").ToUpperInvariant();
            m_LoadingBar.style.width = Length.Percent(progress * 100f);
            int counter = Mathf.RoundToInt(progress * 180f);
            m_LoadingCounter.text = counter.ToString("000");
            m_LoadingCounter.style.color = counter >= 180 ? UIKit.Accent : UIKit.Cream;
        }

        public void HideLoading() => m_Loading.style.display = DisplayStyle.None;

        // ----- HUD --------------------------------------------------------------------------------------------

        void BuildHud()
        {
            m_Scoreboard = UIKit.Panel(12f);
            m_Scoreboard.style.position = Position.Absolute;
            m_Scoreboard.style.left = 24f;
            m_Scoreboard.style.top = 24f;
            m_Scoreboard.style.minWidth = 330f;
            m_Scoreboard.pickingMode = PickingMode.Ignore;
            m_Hud.Add(m_Scoreboard);

            var top = UIKit.Column();
            top.style.position = Position.Absolute;
            top.style.top = 20f;
            top.style.left = 0f;
            top.style.right = 0f;
            top.style.alignItems = Align.Center;
            top.pickingMode = PickingMode.Ignore;
            m_GameTitle = UIKit.Display("", 26f, UIKit.Cream);
            m_GameTitle.style.letterSpacing = 1f;
            m_GameTitle.style.unityTextOutlineWidth = 0.12f;
            m_GameTitle.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.7f);
            m_LegInfo = UIKit.Mono("", 12f, UIKit.Muted, 1.8f);
            top.Add(m_GameTitle);
            top.Add(m_LegInfo);
            m_Hud.Add(top);

            var bottom = UIKit.Column();
            bottom.style.position = Position.Absolute;
            bottom.style.bottom = 26f;
            bottom.style.left = 0f;
            bottom.style.right = 0f;
            bottom.style.alignItems = Align.Center;
            bottom.pickingMode = PickingMode.Ignore;
            var visit = UIKit.Panel(10f);
            visit.style.flexDirection = FlexDirection.Row;
            visit.style.alignItems = Align.Center;
            visit.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < 3; i++)
            {
                var slot = UIKit.Display("–", 28f, UIKit.Hex(0x46444c));
                slot.style.width = 100f;
                slot.style.height = 54f;
                slot.style.unityTextAlign = TextAnchor.MiddleCenter;
                slot.style.backgroundColor = UIKit.Hex(0x0d0d10);
                UIKit.Border(slot, 1f, UIKit.Hex(0x1f1f25));
                UIKit.Radius(slot, 12f);
                UIKit.Margin(slot, 0f, 7f, 0f, 0f);
                m_DartSlots[i] = slot;
                visit.Add(slot);
            }
            var total = UIKit.Row();
            total.style.width = 124f;
            total.style.height = 54f;
            total.style.justifyContent = Justify.Center;
            total.style.backgroundColor = UIKit.Tint(UIKit.Accent, 0.12f);
            UIKit.Border(total, 1f, UIKit.Mix(UIKit.Card, UIKit.Accent, 0.45f));
            UIKit.Radius(total, 12f);
            total.Add(UIKit.Mono("Σ", 14f, UIKit.Accent, 0f));
            m_VisitTotal = UIKit.Display("0", 32f, UIKit.Cream);
            m_VisitTotal.style.marginLeft = 8f;
            m_VisitTotal.style.unityTextAlign = TextAnchor.MiddleCenter;
            total.Add(m_VisitTotal);
            visit.Add(total);
            bottom.Add(visit);
            m_Hint = UIKit.Mono("", 16f, UIKit.Accent, 1.6f);
            m_Hint.style.marginTop = 10f;
            m_Hint.style.unityTextOutlineWidth = 0.12f;
            m_Hint.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.8f);
            bottom.Add(m_Hint);
            m_Hud.Add(bottom);

            // Flick power meter.
            m_PowerPanel = UIKit.Panel(10f);
            m_PowerPanel.style.position = Position.Absolute;
            m_PowerPanel.style.right = 28f;
            m_PowerPanel.style.bottom = 150f;
            m_PowerPanel.style.width = 84f;
            m_PowerPanel.style.alignItems = Align.Center;
            m_PowerPanel.pickingMode = PickingMode.Ignore;
            var label = UIKit.Text("Wurf", 13f, true, UIKit.Muted);
            m_PowerPanel.Add(label);
            var bar = UIKit.Element();
            bar.style.width = 16f;
            bar.style.height = 150f;
            bar.style.marginTop = 6f;
            bar.style.backgroundColor = new Color(1f, 1f, 1f, 0.08f);
            bar.style.justifyContent = Justify.FlexEnd;
            UIKit.Radius(bar, 8f);
            m_PowerFill = UIKit.Element();
            m_PowerFill.style.width = 16f;
            m_PowerFill.style.backgroundColor = UIKit.Green;
            UIKit.Radius(m_PowerFill, 8f);
            bar.Add(m_PowerFill);
            var ideal = UIKit.Element();
            ideal.style.position = Position.Absolute;
            ideal.style.left = -6f;
            ideal.style.width = 28f;
            ideal.style.height = 2f;
            ideal.style.bottom = 75f;
            ideal.style.backgroundColor = UIKit.Cream;
            bar.Add(ideal);
            m_PowerPanel.Add(bar);
            var lat = UIKit.Element();
            lat.style.width = 64f;
            lat.style.height = 6f;
            lat.style.marginTop = 10f;
            lat.style.backgroundColor = new Color(1f, 1f, 1f, 0.08f);
            UIKit.Radius(lat, 3f);
            m_LateralMark = UIKit.Element();
            m_LateralMark.style.position = Position.Absolute;
            m_LateralMark.style.width = 6f;
            m_LateralMark.style.height = 10f;
            m_LateralMark.style.top = -2f;
            m_LateralMark.style.backgroundColor = UIKit.Cream;
            lat.Add(m_LateralMark);
            m_PowerPanel.Add(lat);
            m_PowerText = UIKit.Text("", 13f, false, UIKit.Cream);
            m_PowerText.style.marginTop = 6f;
            m_PowerText.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_PowerPanel.Add(m_PowerText);
            m_PowerPanel.style.opacity = 0f;
            m_Hud.Add(m_PowerPanel);

            m_AimDot = UIKit.Element("aim");
            m_AimDot.style.position = Position.Absolute;
            m_AimDot.style.width = 8f;
            m_AimDot.style.height = 8f;
            m_AimDot.style.backgroundColor = new Color(1f, 0.25f, 0.2f, 0.9f);
            UIKit.Radius(m_AimDot, 4f);
            UIKit.Border(m_AimDot, 1f, new Color(1f, 1f, 1f, 0.8f));
            m_AimDot.pickingMode = PickingMode.Ignore;
            m_AimDot.style.display = DisplayStyle.None;
            m_Hud.Add(m_AimDot);

            m_DartInfo = UIKit.Mono("", 12f, UIKit.Muted, 1f);
            m_DartInfo.style.position = Position.Absolute;
            m_DartInfo.style.right = 28f;
            m_DartInfo.style.top = 28f;
            m_DartInfo.style.unityTextAlign = TextAnchor.UpperRight;
            m_Hud.Add(m_DartInfo);

            m_Concentration = UIKit.Mono("", 12f, UIKit.Green, 1.5f);
            m_Concentration.style.position = Position.Absolute;
            m_Concentration.style.right = 28f;
            m_Concentration.style.top = 52f;
            m_Hud.Add(m_Concentration);

            m_Controls = UIKit.Mono("", 11f, new Color(1f, 1f, 1f, 0.5f), 0.5f);
            m_Controls.style.position = Position.Absolute;
            m_Controls.style.left = 24f;
            m_Controls.style.bottom = 20f;
            m_Controls.style.maxWidth = 520f;
            m_Hud.Add(m_Controls);

            UIKit.IgnorePicking(top);
            UIKit.IgnorePicking(bottom);
            UIKit.IgnorePicking(m_PowerPanel);

            var pause = UIKit.Button("II", () => PauseRequested?.Invoke(), false, 52f, 16f);
            pause.style.position = Position.Absolute;
            pause.style.right = 24f;
            pause.style.bottom = 20f;
            m_Hud.Add(pause);
        }

        public void ShowHud(GameMode game)
        {
            ClearScreens();
            HidePause();
            m_Hud.style.display = DisplayStyle.Flex;
            m_GameTitle.text = game.Title;
            RefreshControlsHelp();
            RefreshScoreboard(game);
        }

        public void HideHud() => m_Hud.style.display = DisplayStyle.None;

        public void RefreshControlsHelp()
        {
            m_Controls.text = m_Settings.throwControl == ThrowControl.Flick
                ? "Maus: zielen  ·  Linke Taste halten, kurz zurückziehen und nach oben schnippen: werfen\nRechte Taste: konzentrieren  ·  Mausrad: Zoom  ·  Esc: Pause"
                : "Maus: zielen  ·  Linksklick: werfen\nRechte Taste: konzentrieren  ·  Mausrad: Zoom  ·  Esc: Pause";
        }

        public void RefreshScoreboard(GameMode game)
        {
            m_Scoreboard.Clear();
            var cricket = game as CricketMode;
            m_LegInfo.text = (game.IsTraining ? "" : (game.LegsToWin > 1 ? $"Leg {game.LegNumber}  ·  First to {game.LegsToWin}" : $"Runde {game.Round}")).ToUpperInvariant();

            for (int i = 0; i < game.Players.Count; i++)
            {
                var p = game.Players[i];
                bool current = i == game.CurrentIndex && !game.IsFinished;
                var row = UIKit.Column();
                UIKit.Padding(row, 8f, 14f);
                UIKit.Radius(row, 14f);
                row.style.marginBottom = 6f;
                UIKit.Border(row, 1f, current ? UIKit.Mix(UIKit.Card, UIKit.Accent, 0.6f) : UIKit.Line);
                row.style.backgroundColor = current ? UIKit.Tint(UIKit.Accent, 0.12f) : UIKit.Card;
                row.pickingMode = PickingMode.Ignore;

                var line = UIKit.Row();
                line.Add(Dot(current ? UIKit.Accent : UIKit.GhostBorder, 8f));
                var name = UIKit.Text(p.Name + (p.IsCpu ? "  ·  CPU" : ""), 17f, true, current ? UIKit.Cream : UIKit.Muted);
                name.style.marginLeft = 10f;
                name.style.flexGrow = 1f;
                line.Add(name);
                var score = UIKit.Display(game.MainScore(p), 48f, current ? UIKit.Cream : UIKit.Muted);
                score.style.marginLeft = 16f;
                line.Add(score);
                row.Add(line);

                var sub = UIKit.Mono(game.SubLine(p), 12f, UIKit.Muted, 0.6f);
                sub.style.marginLeft = 18f;
                sub.style.marginTop = -4f;
                row.Add(sub);

                if (cricket != null) row.Add(CricketMarks(p));
                m_Scoreboard.Add(row);
            }
            UIKit.IgnorePicking(m_Scoreboard);
        }

        static VisualElement CricketMarks(PlayerState p)
        {
            var grid = UIKit.Row();
            grid.style.marginLeft = 18f;
            grid.style.marginTop = 4f;
            for (int i = 0; i < CricketMode.Numbers.Length; i++)
            {
                var cell = UIKit.Column();
                cell.style.alignItems = Align.Center;
                cell.style.width = 36f;
                var n = UIKit.Text(i == 6 ? "B" : CricketMode.Numbers[i].ToString(), 12f, true, UIKit.Muted);
                cell.Add(n);
                int marks = p.CricketMarks[i];
                var m = UIKit.Text(marks == 0 ? "" : marks == 1 ? "/" : "X", 16f, true, marks >= 3 ? UIKit.Green : UIKit.Cream);
                m.style.width = 22f;
                m.style.height = 22f;
                m.style.unityTextAlign = TextAnchor.MiddleCenter;
                if (marks >= 3)
                {
                    UIKit.Radius(m, 11f);
                    UIKit.Border(m, 2f, UIKit.Green);
                }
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
                slot.style.fontSize = t.Length > 6 ? 16f : 28f;
                Color text = UIKit.Hex(0x46444c), bg = UIKit.Hex(0x0d0d10), border = UIKit.Hex(0x1f1f25);
                if (!empty)
                {
                    text = UIKit.Cream;
                    border = UIKit.Hex(0x3a3a44);
                    if (t.StartsWith("T")) { text = UIKit.Accent; bg = UIKit.Tint(UIKit.Accent, 0.1f); border = UIKit.Mix(UIKit.Card, UIKit.Accent, 0.5f); }
                    else if (t.StartsWith("D")) { text = UIKit.Hex(0x4ade80); border = UIKit.Mix(UIKit.Card, UIKit.Hex(0x4ade80), 0.45f); }
                    else if (t == "Bull" || t == "25") { text = UIKit.Gold; border = UIKit.Mix(UIKit.Card, UIKit.Gold, 0.45f); }
                }
                slot.style.color = text;
                slot.style.backgroundColor = bg;
                UIKit.Border(slot, 1f, border);
            }
            m_VisitTotal.text = total.ToString();
            m_Hint.text = (hint ?? "").ToUpperInvariant();
        }

        /// <summary>
        /// Floating score at the dart (like the website: "T20 +60"). colour: treble red, double green, bull gold.
        /// </summary>
        public void PopAt(Vector3 world, string label, string sub)
        {
            if (m_PopLayer == null || string.IsNullOrEmpty(label)) return;
            Color c = UIKit.Cream;
            if (label.StartsWith("T")) c = UIKit.Accent;
            else if (label.StartsWith("D")) c = UIKit.Hex(0x4ade80);
            else if (label == "Bull" || label == "25") c = UIKit.Gold;
            else if (sub == "daneben") c = UIKit.Hex(0x777777);

            var box = UIKit.Column();
            box.style.position = Position.Absolute;
            box.style.alignItems = Align.Center;
            box.style.width = 160f;
            var main = UIKit.Display(label.ToUpperInvariant(), 34f, c);
            main.style.unityTextAlign = TextAnchor.MiddleCenter;
            main.style.unityTextOutlineWidth = 0.12f;
            main.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.8f);
            box.Add(main);
            if (!string.IsNullOrEmpty(sub))
            {
                var small = UIKit.Mono(sub, 12f, UIKit.Cream, 0.5f);
                small.style.backgroundColor = new Color(0.03f, 0.03f, 0.035f, 0.85f);
                UIKit.Radius(small, 6f);
                UIKit.Padding(small, 2f, 7f);
                small.style.marginTop = -2f;
                box.Add(small);
            }
            UIKit.IgnorePicking(box);
            box.style.opacity = 0f;
            m_PopLayer.Add(box);
            m_Pops.Add(new Pop { Element = box, World = world, Born = Time.unscaledTime });
        }

        public void SetDartInfo(string text) => m_DartInfo.text = text;

        public void Message(string text, Color color, float seconds = 1.6f, string sub = null)
        {
            text = text ?? "";
            bool big = text.Length <= 22;
            m_Message.text = big ? text.ToUpperInvariant() : text;
            if (big) Fonts.Apply(m_Message, Fonts.Display);
            else Fonts.Apply(m_Message, Fonts.Bold);
            m_Message.style.fontSize = big ? (text.Length <= 6 ? 150f : 92f) : 30f;
            m_Message.style.whiteSpace = big ? WhiteSpace.NoWrap : WhiteSpace.Normal;
            m_Message.style.maxWidth = big ? new StyleLength(StyleKeyword.None) : new StyleLength(900f);
            m_Message.style.color = color;
            m_Message.style.opacity = 1f;
            m_MessageSub.text = sub ?? "";
            m_MessageSub.style.opacity = string.IsNullOrEmpty(sub) ? 0f : 1f;
            m_MessageUntil = Time.unscaledTime + seconds;
        }

        public void SetPower(float ratio, float lateral)
        {
            float h = Mathf.Clamp01(ratio * 0.5f);
            m_PowerFill.style.height = Length.Percent(h * 100f);
            float err = Mathf.Abs(ratio - 1f);
            m_PowerFill.style.backgroundColor = err < 0.06f ? UIKit.Green : err < 0.15f ? UIKit.Gold : UIKit.Accent;
            m_LateralMark.style.left = 29f + Mathf.Clamp(lateral, -1f, 1f) * 29f;
            m_PowerText.text = ratio < 0.94f ? "zu schwach" : ratio > 1.06f ? "zu stark" : "perfekt";
            m_PowerPanel.style.opacity = 1f;
            m_PowerUntil = Time.unscaledTime + 3.5f;
        }

        public void SetConcentration(float value)
        {
            m_Concentration.text = value > 0.05f ? $"Konzentration {value * 100f:0}%" : "";
        }

        void UpdatePops()
        {
            if (m_Pops.Count == 0) return;
            for (int i = m_Pops.Count - 1; i >= 0; i--)
            {
                var pop = m_Pops[i];
                float age = Time.unscaledTime - pop.Born;
                if (age > 1.75f || m_Camera == null || m_Root.panel == null)
                {
                    pop.Element.RemoveFromHierarchy();
                    m_Pops.RemoveAt(i);
                    continue;
                }
                Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(m_Root.panel, pop.World, m_Camera);
                // Pop in (0.35 s, slight overshoot), stay, then rise and fade out (like the website).
                float appear = Mathf.Clamp01(age / 0.35f);
                float scale = appear < 1f ? Mathf.Lerp(0.3f, 1.08f, appear) : Mathf.Lerp(1.08f, 1f, Mathf.Clamp01((age - 0.35f) / 0.15f));
                float leave = Mathf.Clamp01((age - 0.85f) / 0.9f);
                // Above the dart (not on top of the board segments it hit), then rising away.
                pop.Element.style.left = p.x - 80f;
                pop.Element.style.top = p.y - 118f - leave * leave * 60f;
                pop.Element.style.opacity = Mathf.Min(appear * 1.5f, 1f - leave);
                pop.Element.style.scale = new Scale(new Vector3(scale, scale, 1f));
            }
        }

        /// <summary>Shows the aim dot at a world position (or hides it with null).</summary>
        public void SetAim(Vector3? world)
        {
            if (!world.HasValue || m_Camera == null || m_Root.panel == null || !m_Settings.showAimPoint)
            {
                m_AimDot.style.display = DisplayStyle.None;
                return;
            }
            Vector2 p = RuntimePanelUtils.CameraTransformWorldToPanel(m_Root.panel, world.Value, m_Camera);
            m_AimDot.style.display = DisplayStyle.Flex;
            m_AimDot.style.left = p.x - 4f;
            m_AimDot.style.top = p.y - 4f;
        }

        void Update()
        {
            if (m_Message != null && m_Message.style.opacity.value > 0f)
            {
                float left = m_MessageUntil - Time.unscaledTime;
                m_Message.style.opacity = Mathf.Clamp01(left / 0.4f);
                if (m_MessageSub.style.opacity.value > 0f) m_MessageSub.style.opacity = Mathf.Clamp01(left / 0.4f);
            }
            UpdatePops();
            if (m_PowerPanel != null && m_PowerPanel.style.opacity.value > 0f)
            {
                float left = m_PowerUntil - Time.unscaledTime;
                m_PowerPanel.style.opacity = Mathf.Clamp01(left / 0.6f);
            }
        }
    }
}
