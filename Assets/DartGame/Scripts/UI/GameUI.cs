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
        float m_MessageUntil;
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

        // Loading
        VisualElement m_Loading;
        Label m_LoadingStatus;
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

        VisualElement CenteredScreen(float width)
        {
            ClearScreens();
            var holder = UIKit.Fill();
            holder.style.alignItems = Align.Center;
            holder.style.justifyContent = Justify.Center;
            holder.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            holder.pickingMode = PickingMode.Position;
            var panel = UIKit.Panel(28f);
            panel.style.width = width;
            panel.style.maxHeight = Length.Percent(92f);
            holder.Add(panel);
            m_Screens.Add(holder);
            return panel;
        }

        public void HideScreens() => ClearScreens();

        public void ShowMainMenu()
        {
            ClearScreens();
            m_Hud.style.display = DisplayStyle.None;
            WorkshopLayer.Clear();
            HidePause();

            var holder = UIKit.Fill();
            holder.style.justifyContent = Justify.Center;
            holder.style.paddingLeft = 110f;
            var col = UIKit.Column();
            col.style.width = 440f;
            col.pickingMode = PickingMode.Position;

            var title = UIKit.Text("DARTS", 96f, true, UIKit.Cream);
            title.style.letterSpacing = 18f;
            title.style.unityTextOutlineWidth = 0.1f;
            title.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.6f);
            col.Add(title);
            var sub = UIKit.Text("Realistische Dart-Simulation", 22f, false, UIKit.Gold);
            sub.style.letterSpacing = 3f;
            sub.style.marginBottom = 36f;
            col.Add(sub);

            col.Add(UIKit.Button("Spielen", ShowSetup, true));
            col.Add(UIKit.Button("Training", () => TrainingRequested?.Invoke()));
            col.Add(UIKit.Button("Dart-Werkstatt", () => WorkshopRequested?.Invoke()));
            col.Add(UIKit.Button("Einstellungen", () => ShowSettings(ShowMainMenu)));
            col.Add(UIKit.Button("Beenden", Quit));

            var active = m_Library.Active;
            if (active != null)
            {
                var m = DartPhysicalModel.Compute(active);
                var info = UIKit.Text($"Aktiver Dart: {active.name}  ·  {m.NominalWeightGrams:0.0} g", 15f, false, UIKit.Muted);
                info.style.marginTop = 24f;
                col.Add(info);
            }
            holder.Add(col);
            m_Screens.Add(holder);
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

        static readonly GameType[] k_SetupTypes = { GameType.X501, GameType.X301, GameType.X701, GameType.Cricket, GameType.AroundTheClock };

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

        public void ShowSetup()
        {
            var panel = CenteredScreen(900f);
            panel.Add(UIKit.Text("Neues Spiel", 34f, true));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexShrink = 1f;
            panel.Add(scroll);

            scroll.Add(UIKit.SectionTitle("Spielmodus"));
            var types = UIKit.Row();
            types.style.flexWrap = Wrap.Wrap;
            foreach (var t in k_SetupTypes)
            {
                var type = t;
                types.Add(UIKit.Choice(GameMode.TypeName(type), () =>
                {
                    m_Setup.type = type;
                    ShowSetup();
                }, () => m_Setup.type == type));
            }
            scroll.Add(types);

            bool x01 = m_Setup.type == GameType.X501 || m_Setup.type == GameType.X301 || m_Setup.type == GameType.X701;
            scroll.Add(UIKit.SectionTitle("Regeln"));
            var legs = new SliderInt("Legs zum Sieg (First to)", 1, 7);
            legs.value = Mathf.Clamp(m_Setup.legsToWin, 1, 7);
            legs.showInputField = true;
            legs.labelElement.style.color = UIKit.Cream;
            legs.labelElement.style.width = 220f;
            legs.labelElement.style.minWidth = 220f;
            legs.RegisterValueChangedCallback(e => m_Setup.legsToWin = e.newValue);
            scroll.Add(legs);
            if (x01)
            {
                scroll.Add(UIKit.Dropdown("Start", new[] { "Straight In", "Double In" }, (int)m_Setup.inMode, i => m_Setup.inMode = (InMode)i));
                scroll.Add(UIKit.Dropdown("Finish", new[] { "Double Out", "Master Out", "Single Out" }, (int)m_Setup.outMode, i => m_Setup.outMode = (OutMode)i));
            }

            scroll.Add(UIKit.SectionTitle("Spieler"));
            var dartNames = new List<string>();
            foreach (var d in m_Library.Designs) dartNames.Add(d.name);
            for (int i = 0; i < m_Setup.players.Count; i++)
            {
                var p = m_Setup.players[i];
                int index = i;
                var row = UIKit.Row();
                row.style.marginBottom = 6f;
                row.style.backgroundColor = UIKit.PanelLight;
                UIKit.Radius(row, 8f);
                UIKit.Padding(row, 6f, 10f);

                var name = new TextField();
                name.value = p.name;
                name.maxLength = 14;
                name.style.width = 180f;
                name.style.fontSize = 16f;
                name.RegisterValueChangedCallback(e => p.name = e.newValue);
                row.Add(name);

                var kind = new DropdownField(new List<string> { "Mensch", "CPU" }, (int)p.kind);
                kind.style.width = 120f;
                kind.RegisterValueChangedCallback(_ =>
                {
                    p.kind = (PlayerKind)kind.index;
                    if (p.kind == PlayerKind.Cpu && (p.name.StartsWith("Spieler") || string.IsNullOrWhiteSpace(p.name))) p.name = "CPU " + (index + 1);
                    ShowSetup();
                });
                row.Add(kind);

                if (p.kind == PlayerKind.Cpu)
                {
                    var level = new DropdownField(new List<string>(CpuProfile.LevelNames), CpuProfile.ClampLevel(p.cpuLevel) - 1);
                    level.style.width = 200f;
                    level.RegisterValueChangedCallback(_ => p.cpuLevel = level.index + 1);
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
                dart.RegisterValueChangedCallback(_ => p.dartId = m_Library.Designs[dart.index].id);
                row.Add(dart);

                if (m_Setup.players.Count > 1)
                {
                    var remove = UIKit.Button("Entfernen", () =>
                    {
                        m_Setup.players.RemoveAt(index);
                        ShowSetup();
                    }, false, 0f, 14f);
                    remove.style.marginLeft = 8f;
                    row.Add(remove);
                }
                scroll.Add(row);
            }

            if (m_Setup.players.Count < 4)
            {
                var add = UIKit.Button("+ Spieler hinzufügen", () =>
                {
                    int n = m_Setup.players.Count + 1;
                    m_Setup.players.Add(new PlayerSetup { name = "Spieler " + n, kind = PlayerKind.Human, dartId = m_Library.Active?.id });
                    ShowSetup();
                }, false, 260f, 16f);
                scroll.Add(add);
            }

            var buttons = UIKit.Row();
            buttons.style.marginTop = 18f;
            buttons.Add(UIKit.Button("Zurück", ShowMainMenu, false, 180f));
            buttons.Add(UIKit.Spacer());
            buttons.Add(UIKit.Button("Spiel starten", () =>
            {
                foreach (var pl in m_Setup.players)
                {
                    if (string.IsNullOrWhiteSpace(pl.name)) pl.name = pl.kind == PlayerKind.Cpu ? "CPU" : "Spieler";
                    if (m_Library.Get(pl.dartId) == null) pl.dartId = m_Library.Active?.id;
                }
                SaveSetup();
                StartMatchRequested?.Invoke(m_Setup);
            }, true, 260f));
            panel.Add(buttons);
        }

        // ----- Settings -----------------------------------------------------------------------------------------

        public void ShowSettings(Action back)
        {
            m_SettingsBack = back;
            var panel = CenteredScreen(820f);
            panel.Add(UIKit.Text("Einstellungen", 34f, true));
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexShrink = 1f;
            panel.Add(scroll);
            var s = m_Settings;

            void Changed()
            {
                s.Save();
                SettingsChanged?.Invoke();
            }

            scroll.Add(UIKit.SectionTitle("Wurf"));
            scroll.Add(UIKit.Dropdown("Wurfsteuerung", GameSettings.ThrowControlNames, (int)s.throwControl, i => { s.throwControl = (ThrowControl)i; Changed(); }));
            scroll.Add(UIKit.Dropdown("Schwierigkeit", GameSettings.DifficultyNames, (int)s.difficulty, i => { s.difficulty = (Difficulty)i; Changed(); }));
            scroll.Add(UIKit.Slider("Gesten-Empfindlichkeit", 0.4f, 2.5f, s.sensitivity, v => { s.sensitivity = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Wurfkraft automatisch kalibrieren", s.autoCalibrateFlick, v => { s.autoCalibrateFlick = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Zielpunkt anzeigen", s.showAimPoint, v => { s.showAimPoint = v; Changed(); }));
            scroll.Add(UIKit.Slider("Sichtfeld (Zoom)", 14f, 45f, s.fieldOfView, v => { s.fieldOfView = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Nahansicht nach jeder Aufnahme", s.closeUpAfterVisit, v => { s.closeUpAfterVisit = v; Changed(); }));

            scroll.Add(UIKit.SectionTitle("Grafik"));
            scroll.Add(UIKit.Dropdown("Board-Beleuchtung", GameSettings.LightingNames, (int)s.lighting, i => { s.lighting = (BoardLighting)i; Changed(); }));
            scroll.Add(UIKit.Toggle("Tiefenunschärfe", s.depthOfField, v => { s.depthOfField = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Ultra-Texturen 4K (Neustart)", s.ultraTextures, v => { s.ultraTextures = v; Changed(); }));
            scroll.Add(UIKit.Slider("Board-Abnutzung (Neustart)", 0f, 1f, s.boardWear, v => { s.boardWear = v; Changed(); }));

            scroll.Add(UIKit.SectionTitle("Audio"));
            scroll.Add(UIKit.Slider("Lautstärke", 0f, 1f, s.masterVolume, v => { s.masterVolume = v; Changed(); }));
            scroll.Add(UIKit.Toggle("Kneipen-Atmosphäre", s.ambience, v => { s.ambience = v; Changed(); }));

            var row = UIKit.Row();
            row.style.marginTop = 18f;
            row.Add(UIKit.Spacer());
            row.Add(UIKit.Button("Fertig", () => m_SettingsBack?.Invoke(), true, 220f));
            panel.Add(row);
        }

        // ----- Pause & results ------------------------------------------------------------------------------

        public void ShowPause()
        {
            if (m_Pause == null)
            {
                m_Pause = UIKit.Fill("pause");
                m_Pause.style.alignItems = Align.Center;
                m_Pause.style.justifyContent = Justify.Center;
                m_Pause.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
                m_Pause.pickingMode = PickingMode.Position;
                m_Overlay.Add(m_Pause);
            }
            m_Pause.Clear();
            var panel = UIKit.Panel(28f);
            panel.style.width = 420f;
            panel.Add(UIKit.Text("Pause", 34f, true));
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
            var panel = CenteredScreen(1100f);
            string winner = game.Winner != null ? game.Winner.Name : "-";
            var title = UIKit.Text(game.Winner != null ? winner + " gewinnt!" : "Spiel beendet", 40f, true, UIKit.Gold);
            panel.Add(title);
            panel.Add(UIKit.Text(game.Title, 18f, false, UIKit.Muted));
            panel.Add(UIKit.Spacer(16f));

            bool x01 = game is X01Mode;
            bool cricket = game is CricketMode;
            string[] headers = x01
                ? new[] { "Spieler", "Legs", "Ø 3 Darts", "Ø First 9", "180er", "140+", "Höchstes Finish", "Doppelquote", "Darts" }
                : cricket
                    ? new[] { "Spieler", "Legs", "Punkte", "MPR", "Darts" }
                    : new[] { "Spieler", "Legs", "Trefferquote", "Darts" };

            var table = UIKit.Column();
            table.Add(TableRow(headers, true));
            foreach (var p in game.Players)
            {
                var st = p.Stats;
                string[] cells = x01
                    ? new[] { p.Name, p.LegsWon.ToString(), st.Average3.ToString("0.00"), st.First9Average.ToString("0.00"), st.Count180.ToString(), st.Count140.ToString(), st.HighestCheckout > 0 ? st.HighestCheckout.ToString() : "-", st.CheckoutAttempts > 0 ? $"{st.CheckoutRate * 100f:0}% ({st.Checkouts}/{st.CheckoutAttempts})" : "-", st.Darts.ToString() }
                    : cricket
                        ? new[] { p.Name, p.LegsWon.ToString(), p.CricketPoints.ToString(), st.MarksPerRound.ToString("0.00"), st.Darts.ToString() }
                        : new[] { p.Name, p.LegsWon.ToString(), $"{st.HitRate * 100f:0}%", st.Darts.ToString() };
                table.Add(TableRow(cells, false, p == game.Winner));
            }
            panel.Add(table);

            var row = UIKit.Row();
            row.style.marginTop = 22f;
            row.Add(UIKit.Button("Hauptmenü", () => MainMenuRequested?.Invoke(), false, 220f));
            row.Add(UIKit.Spacer());
            row.Add(UIKit.Button("Revanche", () => RematchRequested?.Invoke(), true, 240f));
            panel.Add(row);
        }

        VisualElement TableRow(string[] cells, bool header, bool highlight = false)
        {
            var row = UIKit.Row();
            UIKit.Padding(row, 7f, 8f);
            row.style.borderBottomWidth = 1f;
            row.style.borderBottomColor = UIKit.Line;
            if (highlight) row.style.backgroundColor = new Color(0.12f, 0.6f, 0.34f, 0.18f);
            for (int i = 0; i < cells.Length; i++)
            {
                var l = UIKit.Text(cells[i], header ? 14f : 18f, header || i == 0, header ? UIKit.Muted : UIKit.Cream);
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
            m_Loading.style.backgroundColor = new Color(0.02f, 0.02f, 0.025f, 1f);
            m_Loading.style.alignItems = Align.Center;
            m_Loading.style.justifyContent = Justify.Center;
            m_Loading.pickingMode = PickingMode.Position;
            var t = UIKit.Text("DARTS", 72f, true);
            t.style.letterSpacing = 14f;
            m_Loading.Add(t);
            m_LoadingStatus = UIKit.Text("", 18f, false, UIKit.Muted);
            m_LoadingStatus.style.marginTop = 12f;
            m_Loading.Add(m_LoadingStatus);
            var barBg = UIKit.Element();
            barBg.style.width = 420f;
            barBg.style.height = 6f;
            barBg.style.marginTop = 18f;
            barBg.style.backgroundColor = new Color(1f, 1f, 1f, 0.1f);
            UIKit.Radius(barBg, 3f);
            m_LoadingBar = UIKit.Element();
            m_LoadingBar.style.height = 6f;
            m_LoadingBar.style.width = Length.Percent(0f);
            m_LoadingBar.style.backgroundColor = UIKit.Accent;
            UIKit.Radius(m_LoadingBar, 3f);
            barBg.Add(m_LoadingBar);
            m_Loading.Add(barBg);
            m_Overlay.Add(m_Loading);
            m_Loading.style.display = DisplayStyle.None;

            m_Message = UIKit.Text("", 64f, true, UIKit.Cream);
            m_Message.style.position = Position.Absolute;
            m_Message.style.left = 0f;
            m_Message.style.right = 0f;
            m_Message.style.top = Length.Percent(36f);
            m_Message.style.unityTextAlign = TextAnchor.MiddleCenter;
            m_Message.style.unityTextOutlineWidth = 0.15f;
            m_Message.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.8f);
            m_Message.style.opacity = 0f;
            m_Overlay.Add(m_Message);
        }

        public void ShowLoading(string status, float progress)
        {
            m_Loading.style.display = DisplayStyle.Flex;
            m_LoadingStatus.text = status;
            m_LoadingBar.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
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
            m_GameTitle = UIKit.Text("", 20f, true, UIKit.Cream);
            m_GameTitle.style.unityTextOutlineWidth = 0.12f;
            m_GameTitle.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.7f);
            m_LegInfo = UIKit.Text("", 15f, false, UIKit.Muted);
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
                var slot = UIKit.Text("", 24f, true);
                slot.style.width = 104f;
                slot.style.height = 50f;
                slot.style.unityTextAlign = TextAnchor.MiddleCenter;
                slot.style.backgroundColor = new Color(1f, 1f, 1f, 0.05f);
                UIKit.Radius(slot, 8f);
                UIKit.Margin(slot, 0f, 6f, 0f, 0f);
                m_DartSlots[i] = slot;
                visit.Add(slot);
            }
            m_VisitTotal = UIKit.Text("0", 34f, true, UIKit.Gold);
            m_VisitTotal.style.width = 100f;
            m_VisitTotal.style.unityTextAlign = TextAnchor.MiddleCenter;
            visit.Add(m_VisitTotal);
            bottom.Add(visit);
            m_Hint = UIKit.Text("", 19f, true, UIKit.Gold);
            m_Hint.style.marginTop = 8f;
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

            m_DartInfo = UIKit.Text("", 14f, false, UIKit.Muted);
            m_DartInfo.style.position = Position.Absolute;
            m_DartInfo.style.right = 28f;
            m_DartInfo.style.top = 28f;
            m_DartInfo.style.unityTextAlign = TextAnchor.UpperRight;
            m_Hud.Add(m_DartInfo);

            m_Concentration = UIKit.Text("", 14f, true, UIKit.Green);
            m_Concentration.style.position = Position.Absolute;
            m_Concentration.style.right = 28f;
            m_Concentration.style.top = 52f;
            m_Hud.Add(m_Concentration);

            m_Controls = UIKit.Text("", 13f, false, new Color(1f, 1f, 1f, 0.55f));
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
            m_LegInfo.text = game.IsTraining ? "" : (game.Settings.legsToWin > 1 ? $"Leg {game.LegNumber}  ·  First to {game.Settings.legsToWin}" : $"Runde {game.Round}");

            for (int i = 0; i < game.Players.Count; i++)
            {
                var p = game.Players[i];
                bool current = i == game.CurrentIndex && !game.IsFinished;
                var row = UIKit.Column();
                UIKit.Padding(row, 8f, 12f);
                UIKit.Radius(row, 8f);
                row.style.marginBottom = 4f;
                if (current) row.style.backgroundColor = new Color(0.12f, 0.6f, 0.34f, 0.22f);
                row.pickingMode = PickingMode.Ignore;

                var line = UIKit.Row();
                var marker = UIKit.Element();
                marker.style.width = 8f;
                marker.style.height = 8f;
                UIKit.Radius(marker, 4f);
                marker.style.backgroundColor = current ? UIKit.Accent : new Color(1f, 1f, 1f, 0.12f);
                marker.style.marginRight = 10f;
                line.Add(marker);
                var name = UIKit.Text(p.Name + (p.IsCpu ? "  (CPU)" : ""), 19f, true, current ? UIKit.Cream : UIKit.Muted);
                name.style.flexGrow = 1f;
                line.Add(name);
                var score = UIKit.Text(game.MainScore(p), 36f, true, current ? UIKit.Gold : UIKit.Cream);
                score.style.marginLeft = 16f;
                line.Add(score);
                row.Add(line);

                var sub = UIKit.Text(game.SubLine(p), 14f, false, UIKit.Muted);
                sub.style.marginLeft = 18f;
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
                m_DartSlots[i].text = t;
                bool special = t.StartsWith("T") || t.StartsWith("D") || t == "Bull";
                m_DartSlots[i].style.color = special ? UIKit.Gold : UIKit.Cream;
                m_DartSlots[i].style.backgroundColor = string.IsNullOrEmpty(t) ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.12f);
            }
            m_VisitTotal.text = total.ToString();
            m_Hint.text = hint ?? "";
        }

        public void SetDartInfo(string text) => m_DartInfo.text = text;

        public void Message(string text, Color color, float seconds = 1.6f)
        {
            m_Message.text = text;
            m_Message.style.color = color;
            m_Message.style.opacity = 1f;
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
            }
            if (m_PowerPanel != null && m_PowerPanel.style.opacity.value > 0f)
            {
                float left = m_PowerUntil - Time.unscaledTime;
                m_PowerPanel.style.opacity = Mathf.Clamp01(left / 0.6f);
            }
        }
    }
}
