using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace DartGame
{
    /// <summary>
    /// The dart workshop: a photo studio with a turntable where the player designs darts part by part. Every
    /// change updates the 3D model and the physically computed weight, balance point and flight behaviour.
    /// </summary>
    public class WorkshopController : MonoBehaviour
    {
        public static readonly Vector3 StudioOrigin = new Vector3(40f, 0f, 0f);
        static readonly Vector3 DartCenter = StudioOrigin + new Vector3(0f, 1.05f, 0f);

        public event Action BackRequested;
        public event Action<DartDesign> TestThrowRequested;

        DartLibrary m_Library;
        CameraRig m_Rig;
        GameUI m_Ui;
        RoomBuilder m_Room;
        readonly List<Light> m_Lights = new List<Light>();
        ReflectionProbe m_Probe;
        GameObject m_Studio;

        DartDesign m_Edit;
        DartVisual m_Preview;
        bool m_Dirty;
        float m_LastBuild;
        float m_SaveAt = -1f;
        float m_Spin;
        float m_IdleTime;
        bool m_Dragging;
        Vector2 m_LastPointer;
        public bool IsOpen { get; private set; }

        // UI
        VisualElement m_ListPanel;
        VisualElement m_EditorPanel;
        VisualElement m_TabContent;
        VisualElement m_StatsPanel;
        Label m_Weight, m_Saved, m_Summary;
        Label m_Total, m_Length, m_Balance;
        VisualElement m_MassBar;
        Meter m_MeterBalance, m_MeterStability, m_MeterDrag;
        static int s_Tab;

        sealed class Meter
        {
            public VisualElement Fill;
            public Label Value;
        }

        public void Init(DartLibrary library, CameraRig rig, GameUI ui, RoomBuilder room)
        {
            m_Library = library;
            m_Rig = rig;
            m_Ui = ui;
            m_Room = room;
            BuildStudio();
            m_Studio.SetActive(false);
        }

        // ----- Studio -----------------------------------------------------------------------------------------

        void BuildStudio()
        {
            m_Studio = new GameObject("Workshop Studio");
            m_Studio.transform.SetParent(transform, false);
            m_Studio.transform.position = StudioOrigin;

            // Infinity cove: floor curving up into the back wall.
            var cove = new MeshData();
            var pts = new List<Vector2>();
            for (int i = 0; i <= 8; i++) pts.Add(new Vector2(-3f + i * 0.5f, 0f));
            for (int i = 1; i <= 12; i++)
            {
                float a = i / 12f * Mathf.PI * 0.5f;
                pts.Add(new Vector2(1f + Mathf.Sin(a) * 1.4f, 1.4f - Mathf.Cos(a) * 1.4f));
            }
            pts.Add(new Vector2(2.4f, 4f));
            int cols = pts.Count;
            for (int i = 0; i < cols; i++)
            {
                Vector2 prev = pts[Mathf.Max(0, i - 1)], next = pts[Mathf.Min(cols - 1, i + 1)];
                Vector2 d = (next - prev).normalized;
                Vector3 n = new Vector3(0f, d.x, -d.y);
                for (int s = 0; s <= 1; s++)
                {
                    float x = s == 0 ? -4f : 4f;
                    cove.AddVertex(new Vector3(x, pts[i].y, pts[i].x), n, new Vector2(s * 4f, i * 0.25f));
                }
            }
            for (int i = 0; i + 1 < cols; i++)
                MeshBuilders.AddOriented(cove, 0, i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
            AddPart("Cove", cove, MaterialFactory.Lit("Studio Backdrop", new Color(0.12f, 0.12f, 0.135f), 0f, 0.3f), Vector3.zero, Quaternion.identity);

            // Pedestal.
            var ped = new MeshData();
            var profile = new List<ProfilePoint>
            {
                new ProfilePoint(0.9f, 0.001f, 1f, 0f, 0f),
                new ProfilePoint(0.9f, 0.16f, 1f, 0f, 1f),
                new ProfilePoint(0.9f, 0.165f, 0.3f, 1f, 0f, 0, true),
                new ProfilePoint(0.88f, 0.165f, 0f, 1f, 0f),
                new ProfilePoint(0f, 0.18f, 0f, 1f, 1f),
            };
            MeshBuilders.Lathe(ped, profile, 64);
            AddPart("Pedestal", ped, MaterialFactory.Lit("Pedestal", new Color(0.05f, 0.05f, 0.055f), 0.2f, 0.62f), new Vector3(0f, 0f, 0f), Quaternion.Euler(-90f, 0f, 0f));

            // Soft boxes: they are what the polished metal reflects.
            var softbox = MaterialFactory.Emissive("Softbox", Color.white, new Color(3.2f, 3.2f, 3.4f));
            AddSoftbox(softbox, new Vector3(0f, 2.4f, -0.2f), Quaternion.Euler(90f, 0f, 0f), 1.6f, 0.9f);
            AddSoftbox(softbox, new Vector3(-1.4f, 1.3f, -0.8f), Quaternion.Euler(0f, 55f, 0f), 0.5f, 1.4f);
            AddSoftbox(softbox, new Vector3(1.5f, 1.4f, 0.6f), Quaternion.Euler(0f, -120f, 0f), 0.4f, 1.2f);

            AddLight("Key", LightType.Spot, new Vector3(-0.9f, 2.1f, -1.2f), 5.5f, 5600f, true);
            AddLight("Rim", LightType.Spot, new Vector3(1.1f, 1.8f, 1.1f), 4f, 6500f, false);
            AddLight("Fill", LightType.Point, new Vector3(0.6f, 1.2f, -1.5f), 0.7f, 5000f, false);
            // Red glow on the backdrop behind the dart (the accent light of the website).
            var glow = new GameObject("Backdrop Glow");
            glow.transform.SetParent(m_Studio.transform, false);
            glow.transform.localPosition = new Vector3(0.2f, 0.35f, 0.4f);
            glow.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.3f, 1.6f, 2.3f) - glow.transform.localPosition);
            var glowLight = glow.AddComponent<Light>();
            glowLight.type = LightType.Spot;
            glowLight.color = new Color(1f, 0.23f, 0.23f);
            glowLight.intensity = 2.2f;
            glowLight.range = 4f;
            glowLight.spotAngle = 70f;
            glowLight.innerSpotAngle = 20f;
            glowLight.shadows = LightShadows.None;
            m_Lights.Add(glowLight);

            var probeGo = new GameObject("Studio Reflections");
            probeGo.transform.SetParent(m_Studio.transform, false);
            probeGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            m_Probe = probeGo.AddComponent<ReflectionProbe>();
            m_Probe.mode = ReflectionProbeMode.Realtime;
            m_Probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            m_Probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            m_Probe.size = new Vector3(8f, 5f, 8f);
            m_Probe.resolution = 256;
            m_Probe.hdr = true;
            m_Probe.importance = 2;
            m_Probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            m_Probe.backgroundColor = new Color(0.05f, 0.05f, 0.055f);
        }

        void AddPart(string name, MeshData data, Material mat, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(m_Studio.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Create(data, name, true);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        void AddSoftbox(Material mat, Vector3 localPos, Quaternion rot, float w, float h)
        {
            var quad = new MeshData();
            MeshBuilders.Quad(quad, Vector3.zero, Quaternion.identity, w, h);
            var go = new GameObject("Softbox");
            go.transform.SetParent(m_Studio.transform, false);
            go.transform.localPosition = localPos;
            // Face the dart.
            go.transform.localRotation = Quaternion.LookRotation(localPos - new Vector3(0f, 1.05f, 0f)) * Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Create(quad, "Softbox");
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void AddLight(string name, LightType type, Vector3 localPos, float intensity, float kelvin, bool shadows)
        {
            var go = new GameObject(name + " Light");
            go.transform.SetParent(m_Studio.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1.05f, 0f) - localPos);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.intensity = intensity;
            l.color = Mathf.CorrelatedColorTemperatureToRGB(kelvin);
            l.range = 6f;
            l.spotAngle = 50f;
            l.innerSpotAngle = 25f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowBias = 0.01f;
            l.shadowNormalBias = 0.1f;
            m_Lights.Add(l);
        }

        // ----- Open / close -----------------------------------------------------------------------------------

        public void Open()
        {
            IsOpen = true;
            m_Studio.SetActive(true);
            m_Room.SetRoomLightsActive(false);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.22f, 0.24f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.14f, 0.15f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.06f, 0.065f);

            m_Rig.WorkshopTarget = DartCenter;
            m_Rig.WorkshopYaw = 25f;
            m_Rig.WorkshopPitch = 14f;
            m_Rig.WorkshopDistance = 0.36f;
            m_Rig.SetMode(CameraMode.Workshop, 2f);

            var design = m_Library.Active ?? m_Library.Designs[0];
            Select(design);
            m_Probe.RenderProbe();
            UnityEngine.Cursor.visible = true;
        }

        public void Close()
        {
            FlushSave();
            IsOpen = false;
            if (m_Preview != null) Destroy(m_Preview.gameObject);
            m_Preview = null;
            m_Studio.SetActive(false);
            m_Room.SetRoomLightsActive(true);
            m_Room.ApplyAmbient();
            m_Ui.WorkshopLayer.Clear();
            DartVisual.ClearCache();
        }

        void Select(DartDesign design)
        {
            FlushSave();
            m_Edit = design.Clone();
            m_Library.ActiveId = design.id;
            m_Dirty = true;
            BuildUi();
        }

        void Changed(bool rebuildUi = false)
        {
            m_Edit.Validate();
            m_Dirty = true;
            m_SaveAt = Time.unscaledTime + 0.6f;
            if (m_Saved != null) m_Saved.text = "SPEICHERT …";
            if (rebuildUi) BuildTab();
            UpdateStats();
        }

        void FlushSave()
        {
            if (m_Edit == null || m_SaveAt < 0f) return;
            m_Library.Store(m_Edit.Clone());
            m_SaveAt = -1f;
            if (m_Saved != null) m_Saved.text = "GESPEICHERT";
            RefreshList();
        }

        void Update()
        {
            if (!IsOpen) return;

            if (m_SaveAt > 0f && Time.unscaledTime > m_SaveAt) FlushSave();

            if (m_Dirty && Time.unscaledTime - m_LastBuild > 0.08f)
            {
                m_Dirty = false;
                m_LastBuild = Time.unscaledTime;
                if (m_Preview == null) m_Preview = DartVisual.Create(m_Edit, 1f, false, transform);
                else m_Preview.Build(m_Edit, 1f, false);
                m_Preview.name = "Workshop Dart";
                UpdateStats();
            }

            HandleOrbit();

            if (m_Preview != null)
            {
                // The dart lies horizontally, its balance point over the pedestal, slowly turning.
                m_IdleTime += Time.unscaledDeltaTime;
                if (m_IdleTime > 2.5f) m_Spin += Time.unscaledDeltaTime * 14f;
                Quaternion rot = Quaternion.AngleAxis(m_Spin, Vector3.up) * Quaternion.LookRotation(Vector3.right, Vector3.up);
                float roll = Time.unscaledTime * 10f;
                m_Preview.transform.SetPositionAndRotation(DartCenter, rot * Quaternion.AngleAxis(roll, Vector3.forward));
            }
        }

        void HandleOrbit()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && !m_Ui.IsPointerOverUI(pos))
            {
                m_Dragging = true;
                m_LastPointer = pos;
            }
            if (!mouse.leftButton.isPressed) m_Dragging = false;
            if (m_Dragging)
            {
                Vector2 d = pos - m_LastPointer;
                m_LastPointer = pos;
                m_Rig.WorkshopYaw += d.x * 0.25f;
                m_Rig.WorkshopPitch = Mathf.Clamp(m_Rig.WorkshopPitch - d.y * 0.2f, -10f, 70f);
                m_IdleTime = 0f;
            }
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !m_Ui.IsPointerOverUI(pos))
                m_Rig.WorkshopDistance = Mathf.Clamp(m_Rig.WorkshopDistance - Mathf.Sign(scroll) * 0.03f, 0.14f, 0.8f);
        }

        // ----- UI ---------------------------------------------------------------------------------------------

        static readonly string[] k_Tabs = { "Barrel", "Spitze", "Schaft", "Flight" };
        const float LabelWidth = 150f;

        void BuildUi()
        {
            var layer = m_Ui.WorkshopLayer;
            layer.Clear();

            m_ListPanel = UIKit.Panel(18f);
            m_ListPanel.style.position = Position.Absolute;
            m_ListPanel.style.left = 24f;
            m_ListPanel.style.top = 24f;
            m_ListPanel.style.bottom = 24f;
            m_ListPanel.style.width = 330f;
            layer.Add(m_ListPanel);
            RefreshList();

            m_EditorPanel = UIKit.Panel(0f);
            m_EditorPanel.style.position = Position.Absolute;
            m_EditorPanel.style.right = 24f;
            m_EditorPanel.style.top = 24f;
            m_EditorPanel.style.bottom = 24f;
            m_EditorPanel.style.width = 560f;
            m_EditorPanel.style.overflow = Overflow.Hidden;
            layer.Add(m_EditorPanel);
            BuildEditor();

            var hint = UIKit.Mono("LINKE MAUSTASTE: DREHEN  ·  MAUSRAD: ZOOM", 11f, UIKit.Muted, 1.6f);
            hint.style.position = Position.Absolute;
            hint.style.top = 30f;
            hint.style.left = 378f;
            hint.style.right = 608f;
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            layer.Add(hint);

            BuildStats(layer);
            UpdateStats();
        }

        // ----- Left: my darts, templates, actions

        void RefreshList()
        {
            if (m_ListPanel == null) return;
            m_ListPanel.Clear();
            m_ListPanel.Add(UIKit.Kicker("04 · Pfeil-Editor"));
            m_ListPanel.Add(UIKit.Display("DEINE PFEILE", 36f, UIKit.Cream));

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.style.flexShrink = 1f;
            scroll.style.marginTop = 10f;
            foreach (var d in m_Library.Designs)
            {
                var design = d;
                scroll.Add(DartCard(design, m_Edit != null && design.id == m_Edit.id));
            }
            m_ListPanel.Add(scroll);

            // Templates: website darts and the pro style darts, always available as a fresh copy.
            var templates = new List<DartDesign>();
            templates.AddRange(DartCatalog.CreateWebsitePresets());
            templates.AddRange(DartCatalog.CreateProPresets());
            var names = new List<string> { "Vorlage laden …" };
            foreach (var t in templates) names.Add($"{t.name}  ·  {DartPhysicalModel.Compute(t).NominalWeightGrams:0} g");
            var pick = UIKit.Dropdown("", names, 0, i =>
            {
                if (i <= 0) return;
                FlushSave();
                var copy = templates[i - 1].CloneWithNewId();
                copy.name = m_Library.UniqueName(templates[i - 1].name);
                m_Library.Store(copy);
                Select(copy);
            }, 0f);
            pick.style.marginTop = 10f;
            m_ListPanel.Add(pick);

            var actions = UIKit.Row();
            actions.style.marginTop = 2f;
            Button Small(string text, Action a)
            {
                var b = UIKit.Button(text, a, false, 0f, 14f);
                b.style.flexGrow = 1f;
                b.style.marginRight = 6f;
                UIKit.Padding(b, 0f, 8f);
                actions.Add(b);
                return b;
            }
            Small("Neu", () =>
            {
                FlushSave();
                var d = DartCatalog.CreatePresets()[0].CloneWithNewId();
                d.name = m_Library.UniqueName("Neuer Dart");
                m_Library.Store(d);
                Select(d);
            });
            Small("Kopie", () =>
            {
                FlushSave();
                var d = m_Edit.CloneWithNewId();
                d.name = m_Library.UniqueName(m_Edit.name + " Kopie");
                m_Library.Store(d);
                Select(d);
            });
            Small("Würfeln", () =>
            {
                FlushSave();
                var d = RandomDesign(new Rng(Environment.TickCount));
                d.name = m_Library.UniqueName("Zufallspfeil");
                m_Library.Store(d);
                Select(d);
            });
            var del = Small("Löschen", () =>
            {
                if (m_Library.Designs.Count <= 1)
                {
                    m_Ui.Message("Mindestens ein Dart muss bleiben", UIKit.Accent, 2f);
                    return;
                }
                m_SaveAt = -1f;
                m_Library.Delete(m_Edit.id);
                Select(m_Library.Active);
            });
            del.style.marginRight = 0f;
            m_ListPanel.Add(actions);

            var test = UIKit.Button("Testwurf   →", () =>
            {
                FlushSave();
                TestThrowRequested?.Invoke(m_Library.Get(m_Edit.id) ?? m_Edit);
            }, true, 0f, 18f);
            test.style.marginTop = 10f;
            m_ListPanel.Add(test);
            m_ListPanel.Add(UIKit.Button("Zurück", () => BackRequested?.Invoke(), false, 0f, 16f));
        }

        VisualElement DartCard(DartDesign design, bool selected)
        {
            var m = DartPhysicalModel.Compute(design);
            var card = new Button(() =>
            {
                AudioManager.Ui(Sfx.Click, 0.6f);
                Select(design);
            });
            card.text = string.Empty;
            card.style.flexDirection = FlexDirection.Row;
            card.style.alignItems = Align.Center;
            card.style.height = 58f;
            UIKit.Padding(card, 0f, 10f);
            UIKit.Radius(card, 12f);
            UIKit.Margin(card, 3f, 4f, 3f, 0f);
            card.style.backgroundColor = selected ? UIKit.Tint(UIKit.Accent, 0.12f) : UIKit.Card;
            UIKit.Border(card, selected ? 2f : 1f, selected ? UIKit.Accent : UIKit.Line);

            // Mini dart: barrel colour + flight colours.
            DartMaterials.FinishColor(design, out Color barrel, out _, out _);
            var swatch = UIKit.Row();
            swatch.style.width = 46f;
            swatch.style.height = 14f;
            swatch.style.marginRight = 10f;
            UIKit.Radius(swatch, 7f);
            swatch.style.overflow = Overflow.Hidden;
            foreach (var (c, w) in new[] { (new Color(0.75f, 0.75f, 0.77f), 6f), (barrel, 18f), (design.shaftColor, 8f), (design.flightColorA, 14f) })
            {
                var part = UIKit.Element();
                part.style.width = w;
                part.style.height = 14f;
                part.style.backgroundColor = c;
                swatch.Add(part);
            }
            card.Add(swatch);

            var text = UIKit.Column();
            text.style.flexGrow = 1f;
            text.style.flexShrink = 1f;
            var name = UIKit.Text(design.name, 16f, true, UIKit.Cream);
            name.style.whiteSpace = WhiteSpace.NoWrap;
            name.style.overflow = Overflow.Hidden;
            name.style.textOverflow = TextOverflow.Ellipsis;
            text.Add(name);
            text.Add(UIKit.Mono($"{m.NominalWeightGrams:0.0} G  ·  {DartCatalog.BarrelMaterialNames[(int)design.barrelMaterial].ToUpperInvariant()}", 10f, UIKit.Muted, 1f));
            card.Add(text);
            UIKit.IgnorePicking(card);
            card.pickingMode = PickingMode.Position;
            return card;
        }

        /// <summary>A random but sensible dart (for the "Würfeln" button).</summary>
        static DartDesign RandomDesign(Rng rng)
        {
            var d = new DartDesign();
            T Pick<T>(int count) => (T)Enum.ToObject(typeof(T), rng.Range(0, count));
            Color Bright() => Color.HSVToRGB(rng.Value(), rng.Range(0.55f, 0.95f), rng.Range(0.6f, 0.95f));
            d.barrelMaterial = rng.Chance(0.8f) ? (BarrelMaterial)rng.Range(0, 3) : Pick<BarrelMaterial>(6);
            d.barrelShape = Pick<BarrelShape>(5);
            d.barrelLength = rng.Range(44f, 54f);
            d.barrelDiameter = rng.Range(6.4f, 7.6f);
            d.gripStyle = Pick<GripStyle>(6);
            d.gripDepth = rng.Range(0.6f, 1.3f);
            d.finish = Pick<BarrelFinish>(9);
            d.colorGrooves = rng.Chance(0.3f);
            d.grooveColor = Bright();
            d.tipLength = rng.Range(28f, 36f);
            d.tipStyle = Pick<TipStyle>(3);
            d.tipBlack = rng.Chance(0.3f);
            d.shaftMaterial = Pick<ShaftMaterial>(4);
            d.shaftLength = rng.Range(32f, 46f);
            d.shaftColor = rng.Chance(0.5f) ? new Color(0.06f, 0.06f, 0.07f) : Bright();
            d.flightShape = Pick<FlightShape>(5);
            d.flightPattern = Pick<FlightPattern>(11);
            d.flightColorA = Bright();
            d.flightColorB = rng.Chance(0.5f) ? new Color(0.04f, 0.04f, 0.05f) : Bright();
            d.flightColorC = rng.Chance(0.5f) ? new Color(0.95f, 0.95f, 0.95f) : Bright();
            d.flightMicron = DartCatalog.FlightThicknesses[rng.Range(0, 3)];
            d.flightGloss = rng.Chance(0.6f);
            d.Validate();
            return d;
        }

        // ----- Right: the parts, one tab each

        void BuildEditor()
        {
            m_EditorPanel.Clear();
            var d = m_Edit;

            var head = UIKit.Column();
            UIKit.Padding(head, 18f, 22f);
            head.style.paddingBottom = 6f;
            head.Add(UIKit.TextInput("Name", d.name, 24, v => { d.name = v; Changed(); RefreshListLater(); }, 90f));
            var tabs = UIKit.Segmented(k_Tabs, s_Tab, i =>
            {
                s_Tab = i;
                BuildTab();
            }, 16f);
            tabs.style.marginTop = 6f;
            head.Add(tabs);
            m_EditorPanel.Add(head);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.style.flexShrink = 1f;
            scroll.contentContainer.style.paddingLeft = 22f;
            scroll.contentContainer.style.paddingRight = 18f;
            scroll.contentContainer.style.paddingBottom = 16f;
            m_EditorPanel.Add(scroll);
            m_TabContent = scroll;
            BuildTab();
        }

        void BuildTab()
        {
            if (m_TabContent == null) return;
            m_TabContent.Clear();
            var d = m_Edit;
            var c = m_TabContent;
            switch (s_Tab)
            {
                case 1:
                    c.Add(Group("Spitze", "Länge und Schliff ändern Gewicht und Halt im Board."));
                    c.Add(ValueSlider("Länge", DartLimits.TipMin, DartLimits.TipMax, d.tipLength, "mm", v => { d.tipLength = v; Changed(); }, LabelWidth));
                    c.Add(Caption("Schliff"));
                    c.Add(UIKit.Segmented(DartCatalog.TipNames, (int)d.tipStyle, i => { d.tipStyle = (TipStyle)i; Changed(); }));
                    c.Add(UIKit.Toggle("Schwarz beschichtet", d.tipBlack, v => { d.tipBlack = v; Changed(); }, LabelWidth));
                    break;
                case 2:
                    c.Add(Group("Schaft", "Längere Schäfte machen den Pfeil hecklastiger und ruhiger im Flug."));
                    c.Add(Caption("Material"));
                    c.Add(UIKit.Segmented(DartCatalog.ShaftMaterialNames, (int)d.shaftMaterial, i => { d.shaftMaterial = (ShaftMaterial)i; Changed(); }));
                    c.Add(ValueSlider("Länge", DartLimits.ShaftMin, DartLimits.ShaftMax, d.shaftLength, "mm", v => { d.shaftLength = v; Changed(); }, LabelWidth));
                    c.Add(UIKit.ColorPicker("Farbe", d.shaftColor, col => { d.shaftColor = col; Changed(); }, LabelWidth));
                    break;
                case 3:
                    c.Add(Group("Flight", "Große Flights stabilisieren, kleine sind schneller."));
                    c.Add(Caption("Form"));
                    c.Add(UIKit.Segmented(DartCatalog.FlightShapeNames, (int)d.flightShape, i => { d.flightShape = (FlightShape)i; Changed(); }));
                    int thick = Array.IndexOf(DartCatalog.FlightThicknesses, d.flightMicron);
                    c.Add(Caption("Folienstärke"));
                    c.Add(UIKit.Segmented(new[] { "75 µm leicht", "100 µm Standard", "150 µm robust" }, thick < 0 ? 1 : thick, i => { d.flightMicron = DartCatalog.FlightThicknesses[i]; Changed(); }));
                    c.Add(UIKit.Dropdown("Motiv", DartCatalog.FlightPatternNames, (int)d.flightPattern, i => { d.flightPattern = (FlightPattern)i; Changed(); }, LabelWidth));
                    c.Add(UIKit.ColorPicker("Farbe 1", d.flightColorA, col => { d.flightColorA = col; Changed(); }, LabelWidth));
                    c.Add(UIKit.ColorPicker("Farbe 2", d.flightColorB, col => { d.flightColorB = col; Changed(); }, LabelWidth));
                    c.Add(UIKit.ColorPicker("Farbe 3", d.flightColorC, col => { d.flightColorC = col; Changed(); }, LabelWidth));
                    c.Add(UIKit.TextInput("Initialen", d.flightText, 3, v => { d.flightText = v; Changed(); }, LabelWidth));
                    c.Add(UIKit.Toggle("Glänzende Folie", d.flightGloss, v => { d.flightGloss = v; Changed(); }, LabelWidth));
                    break;
                default:
                    c.Add(Group("Barrel", "Der Barrel bestimmt fast das ganze Gewicht und wie der Pfeil in der Hand liegt."));
                    c.Add(Caption("Material"));
                    c.Add(UIKit.Segmented(DartCatalog.BarrelMaterialNames, (int)d.barrelMaterial, i => { d.barrelMaterial = (BarrelMaterial)i; Changed(); }, 14f));
                    c.Add(Caption("Form"));
                    c.Add(UIKit.Segmented(DartCatalog.BarrelShapeNames, (int)d.barrelShape, i => { d.barrelShape = (BarrelShape)i; Changed(); }, 14f));
                    c.Add(ValueSlider("Länge", DartLimits.BarrelLengthMin, DartLimits.BarrelLengthMax, d.barrelLength, "mm", v => { d.barrelLength = v; Changed(); }, LabelWidth));
                    c.Add(ValueSlider("Durchmesser", DartLimits.BarrelDiameterMin, DartLimits.BarrelDiameterMax, d.barrelDiameter, "mm", v => { d.barrelDiameter = v; Changed(); }, LabelWidth));
                    c.Add(Caption("Griffzone"));
                    c.Add(UIKit.Segmented(DartCatalog.GripNames, (int)d.gripStyle, i => { d.gripStyle = (GripStyle)i; Changed(); }, 14f));
                    c.Add(ValueSlider("Grifftiefe", DartLimits.GripMin, DartLimits.GripMax, d.gripDepth, "x", v => { d.gripDepth = v; Changed(); }, LabelWidth));
                    c.Add(Caption("Beschichtung"));
                    c.Add(FinishSwatches(d));
                    c.Add(UIKit.Toggle("Rillen farbig", d.colorGrooves, v => { d.colorGrooves = v; Changed(); BuildTab(); }, LabelWidth));
                    if (d.colorGrooves)
                        c.Add(UIKit.ColorPicker("Rillenfarbe", d.grooveColor, col => { d.grooveColor = col; Changed(); }, LabelWidth));
                    break;
            }
        }

        VisualElement FinishSwatches(DartDesign d)
        {
            var root = UIKit.Column();
            var row = UIKit.Row();
            row.style.flexWrap = Wrap.Wrap;
            var label = UIKit.Text(DartCatalog.FinishNames[(int)d.finish], 14f, true, UIKit.Cream);
            var buttons = new List<Button>();
            void Refresh()
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    bool on = (int)d.finish == i;
                    UIKit.Border(buttons[i], on ? 3f : 1f, on ? UIKit.Accent : UIKit.GhostBorder);
                }
                label.text = DartCatalog.FinishNames[(int)d.finish];
            }
            var probe = d.Clone();
            for (int i = 0; i < DartCatalog.FinishNames.Length; i++)
            {
                int index = i;
                probe.finish = (BarrelFinish)i;
                DartMaterials.FinishColor(probe, out Color col, out _, out _);
                var b = new Button(() =>
                {
                    AudioManager.Ui(Sfx.Click, 0.5f);
                    d.finish = (BarrelFinish)index;
                    Refresh();
                    Changed();
                });
                b.text = string.Empty;
                b.style.width = 36f;
                b.style.height = 36f;
                b.style.backgroundColor = col;
                UIKit.Radius(b, 18f);
                UIKit.Margin(b, 3f, 8f, 3f, 0f);
                UIKit.Padding(b, 0f);
                buttons.Add(b);
                row.Add(b);
            }
            root.Add(row);
            label.style.marginTop = 2f;
            root.Add(label);
            Refresh();
            return root;
        }

        static VisualElement Group(string title, string text)
        {
            var g = UIKit.Column();
            g.style.marginTop = 10f;
            g.Add(UIKit.Display(title.ToUpperInvariant(), 30f, UIKit.Cream));
            g.Add(UIKit.Text(text, 13f, false, UIKit.Muted));
            return g;
        }

        static Label Caption(string text)
        {
            var l = UIKit.Mono(text.ToUpperInvariant(), 11f, UIKit.Muted, 1.8f);
            UIKit.Margin(l, 12f, 0f, 2f, 0f);
            return l;
        }

        float m_ListRefreshAt = -1f;

        void RefreshListLater() => m_ListRefreshAt = Time.unscaledTime + 0.7f;

        void LateUpdate()
        {
            if (m_ListRefreshAt > 0f && Time.unscaledTime > m_ListRefreshAt)
            {
                m_ListRefreshAt = -1f;
                FlushSave();
            }
        }

        static VisualElement ValueSlider(string label, float min, float max, float value, string unit, Action<float> onChange, float labelWidth)
        {
            var row = UIKit.Row();
            Label valueLabel = null;
            var slider = UIKit.Slider(label, min, max, value, v =>
            {
                valueLabel.text = unit == "x" ? $"{v:0.0}x" : $"{v:0.0} {unit}";
                onChange(v);
            }, labelWidth);
            slider.style.flexGrow = 1f;
            row.Add(slider);
            valueLabel = UIKit.Text(unit == "x" ? $"{value:0.0}x" : $"{value:0.0} {unit}", 15f, true, UIKit.Gold);
            valueLabel.style.width = 74f;
            valueLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(valueLabel);
            return row;
        }

        // ----- Bottom: what the dart is like

        void BuildStats(VisualElement layer)
        {
            m_StatsPanel = UIKit.Panel(16f);
            m_StatsPanel.style.position = Position.Absolute;
            m_StatsPanel.style.left = 378f;
            m_StatsPanel.style.right = 608f;
            m_StatsPanel.style.bottom = 24f;
            layer.Add(m_StatsPanel);

            var top = UIKit.Row();
            top.style.alignItems = Align.FlexEnd;
            var weight = UIKit.Column();
            weight.Add(UIKit.Mono("GEWICHT · BARREL + SPITZE", 10f, UIKit.Muted, 1.6f));
            m_Weight = UIKit.Display("", 54f, UIKit.Cream);
            weight.Add(m_Weight);
            top.Add(weight);
            top.Add(UIKit.Spacer());
            Label Stat(string caption)
            {
                var col = UIKit.Column();
                col.style.alignItems = Align.FlexEnd;
                col.style.marginLeft = 18f;
                col.style.marginBottom = 8f;
                var value = UIKit.Display("", 22f, UIKit.Cream);
                col.Add(value);
                col.Add(UIKit.Mono(caption, 9f, UIKit.Muted, 1.4f));
                top.Add(col);
                return value;
            }
            m_Total = Stat("GESAMT");
            m_Length = Stat("LÄNGE");
            m_Balance = Stat("SCHWERPUNKT AB SPITZE");
            m_StatsPanel.Add(top);

            // Where the mass is: tip, barrel, shaft, flight.
            m_MassBar = UIKit.Row();
            m_MassBar.style.height = 10f;
            m_MassBar.style.marginTop = 4f;
            m_MassBar.style.overflow = Overflow.Hidden;
            UIKit.Radius(m_MassBar, 5f);
            m_StatsPanel.Add(m_MassBar);
            var legend = UIKit.Row();
            legend.style.marginTop = 6f;
            foreach (var (c, t) in new[] { (UIKit.Muted, "SPITZE"), (UIKit.Sand, "BARREL"), (UIKit.Accent, "SCHAFT"), (UIKit.Green, "FLIGHT") })
            {
                legend.Add(Dot(c, 7f));
                var l = UIKit.Mono(t, 9f, UIKit.Muted, 1.2f);
                l.style.marginLeft = 5f;
                l.style.marginRight = 14f;
                legend.Add(l);
            }
            m_StatsPanel.Add(legend);

            m_MeterBalance = AddMeter("Balance", "VORNE", "HINTEN");
            m_MeterStability = AddMeter("Flugstabilität", "UNRUHIG", "SEHR RUHIG");
            m_MeterDrag = AddMeter("Luftwiderstand", "SCHNELL", "BREMST");

            var bottom = UIKit.Row();
            bottom.style.marginTop = 10f;
            m_Summary = UIKit.Mono("", 12f, UIKit.Accent, 1.6f);
            bottom.Add(m_Summary);
            bottom.Add(UIKit.Spacer());
            m_Saved = UIKit.Mono("GESPEICHERT", 10f, UIKit.Muted, 1.4f);
            bottom.Add(m_Saved);
            m_StatsPanel.Add(bottom);
            UIKit.IgnorePicking(m_StatsPanel);
        }

        static VisualElement Dot(Color c, float size)
        {
            var d = UIKit.Element();
            d.style.width = size;
            d.style.height = size;
            d.style.backgroundColor = c;
            UIKit.Radius(d, size * 0.5f);
            return d;
        }

        Meter AddMeter(string label, string low, string high)
        {
            var row = UIKit.Row();
            row.style.marginTop = 8f;
            var l = UIKit.Text(label, 14f, false, UIKit.Cream);
            l.style.width = 130f;
            row.Add(l);
            var lowL = UIKit.Mono(low, 9f, UIKit.Muted, 1f);
            lowL.style.width = 58f;
            row.Add(lowL);
            var track = UIKit.Element();
            track.style.flexGrow = 1f;
            track.style.height = 8f;
            track.style.backgroundColor = new Color(1f, 1f, 1f, 0.08f);
            UIKit.Radius(track, 4f);
            var fill = UIKit.Element();
            fill.style.height = 8f;
            fill.style.backgroundColor = UIKit.Accent;
            UIKit.Radius(fill, 4f);
            track.Add(fill);
            row.Add(track);
            var highL = UIKit.Mono(high, 9f, UIKit.Muted, 1f);
            highL.style.width = 70f;
            highL.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(highL);
            var value = UIKit.Mono("", 10f, UIKit.Cream, 1.2f);
            value.style.width = 96f;
            value.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(value);
            m_StatsPanel.Add(row);
            return new Meter { Fill = fill, Value = value };
        }

        static void SetMeter(Meter meter, float value01, string text)
        {
            meter.Fill.style.width = Length.Percent(Mathf.Lerp(4f, 100f, Mathf.Clamp01(value01)));
            meter.Value.text = text.ToUpperInvariant();
        }

        void UpdateStats()
        {
            if (m_Edit == null || m_Weight == null) return;
            var m = DartPhysicalModel.Compute(m_Edit);
            m_Weight.text = $"{m.NominalWeightGrams:0.0} G";
            m_Total.text = $"{m.TotalWeightGrams:0.0} g";
            m_Length.text = $"{m.Length * 1000f:0} mm";
            m_Balance.text = $"{m.CenterOfMass * 1000f:0} mm";

            m_MassBar.Clear();
            float total = Mathf.Max(1e-6f, m.Mass);
            foreach (var (mass, c) in new[] { (m.TipMass, UIKit.Muted), (m.BarrelMass, UIKit.Sand), (m.ShaftMass, UIKit.Accent), (m.FlightMass, UIKit.Green) })
            {
                var part = UIKit.Element();
                part.style.height = 10f;
                part.style.width = Length.Percent(mass / total * 100f);
                part.style.backgroundColor = c;
                m_MassBar.Add(part);
            }

            SetMeter(m_MeterBalance, DartCharacter.Balance01(m), DartCharacter.BalanceLabel(m));
            SetMeter(m_MeterStability, DartCharacter.Stability01(m), DartCharacter.StabilityLabel(m));
            SetMeter(m_MeterDrag, DartCharacter.Drag01(m), DartCharacter.DragLabel(m));
            m_Summary.text = DartCharacter.Summary(m);
        }
    }
}
