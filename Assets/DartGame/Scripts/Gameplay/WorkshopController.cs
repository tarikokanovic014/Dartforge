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
        VisualElement m_StatsPanel;
        Label m_Weight, m_Details, m_Saved;
        VisualElement m_BarBalance, m_BarStability, m_BarDrag;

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
            AddPart("Cove", cove, MaterialFactory.Lit("Studio Backdrop", new Color(0.16f, 0.165f, 0.18f), 0f, 0.3f), Vector3.zero, Quaternion.identity);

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
            RoomBuilder.SetupAmbient();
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
            if (m_Saved != null) m_Saved.text = "Änderungen werden gespeichert ...";
            if (rebuildUi) BuildUi();
            UpdateStats();
        }

        void FlushSave()
        {
            if (m_Edit == null || m_SaveAt < 0f) return;
            m_Library.Store(m_Edit.Clone());
            m_SaveAt = -1f;
            if (m_Saved != null) m_Saved.text = "Gespeichert";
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

        void BuildUi()
        {
            var layer = m_Ui.WorkshopLayer;
            layer.Clear();

            m_ListPanel = UIKit.Panel(16f);
            m_ListPanel.style.position = Position.Absolute;
            m_ListPanel.style.left = 24f;
            m_ListPanel.style.top = 24f;
            m_ListPanel.style.bottom = 24f;
            m_ListPanel.style.width = 300f;
            layer.Add(m_ListPanel);
            RefreshList();

            m_EditorPanel = UIKit.Panel(18f);
            m_EditorPanel.style.position = Position.Absolute;
            m_EditorPanel.style.right = 24f;
            m_EditorPanel.style.top = 24f;
            m_EditorPanel.style.bottom = 24f;
            m_EditorPanel.style.width = 560f;
            layer.Add(m_EditorPanel);
            BuildEditor();

            m_StatsPanel = UIKit.Panel(14f);
            m_StatsPanel.style.position = Position.Absolute;
            m_StatsPanel.style.left = 348f;
            m_StatsPanel.style.right = 608f;
            m_StatsPanel.style.bottom = 24f;
            m_StatsPanel.pickingMode = PickingMode.Ignore;
            layer.Add(m_StatsPanel);
            m_Weight = UIKit.Display("", 40f, UIKit.Cream);
            m_StatsPanel.Add(m_Weight);
            m_Details = UIKit.Text("", 15f, false, UIKit.Cream);
            m_StatsPanel.Add(m_Details);
            m_BarBalance = AddStatBar("Schwerpunkt (vorne - hinten)");
            m_BarStability = AddStatBar("Flugstabilität");
            m_BarDrag = AddStatBar("Luftwiderstand");
            m_Saved = UIKit.Text("Gespeichert", 13f, false, UIKit.Muted);
            m_Saved.style.marginTop = 6f;
            m_StatsPanel.Add(m_Saved);
            UIKit.IgnorePicking(m_StatsPanel);
            UpdateStats();
        }

        VisualElement AddStatBar(string label)
        {
            var row = UIKit.Row();
            row.style.marginTop = 6f;
            var l = UIKit.Text(label, 14f, false, UIKit.Muted);
            l.style.width = 230f;
            row.Add(l);
            var bar = UIKit.Bar(0.5f, UIKit.Accent, 220f, 8f);
            row.Add(bar);
            m_StatsPanel.Add(row);
            return bar;
        }

        void RefreshList()
        {
            if (m_ListPanel == null) return;
            m_ListPanel.Clear();
            m_ListPanel.Add(UIKit.Kicker("04 · Pfeil-Editor"));
            m_ListPanel.Add(UIKit.Display("DEIN PFEIL.", 34f, UIKit.Cream));
            m_ListPanel.Add(UIKit.Display("DEINE REGELN.", 34f, UIKit.Cream));
            var mine = UIKit.Mono("MEINE PFEILE", 12f, UIKit.Muted, 1.6f);
            mine.style.marginTop = 10f;
            m_ListPanel.Add(mine);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.style.marginTop = 8f;
            foreach (var d in m_Library.Designs)
            {
                var design = d;
                var m = DartPhysicalModel.Compute(design);
                bool selected = m_Edit != null && design.id == m_Edit.id;
                var b = UIKit.Choice($"{design.name}  ·  {m.NominalWeightGrams:0.0} g", () => Select(design), () => selected, 15f);
                b.style.unityTextAlign = TextAnchor.MiddleLeft;
                b.style.marginRight = 0f;
                scroll.Add(b);
            }
            m_ListPanel.Add(scroll);

            m_ListPanel.Add(UIKit.Button("Neuer Dart", () =>
            {
                var d = DartCatalog.CreatePresets()[0].CloneWithNewId();
                d.name = m_Library.UniqueName("Neuer Dart");
                m_Library.Store(d);
                Select(d);
            }, false, 0f, 16f));
            m_ListPanel.Add(UIKit.Button("Duplizieren", () =>
            {
                FlushSave();
                var d = m_Edit.CloneWithNewId();
                d.name = m_Library.UniqueName(m_Edit.name + " Kopie");
                m_Library.Store(d);
                Select(d);
            }, false, 0f, 16f));
            m_ListPanel.Add(UIKit.Button("Löschen", () =>
            {
                if (m_Library.Designs.Count <= 1)
                {
                    m_Ui.Message("Mindestens ein Dart muss bleiben", UIKit.Accent, 2f);
                    return;
                }
                m_SaveAt = -1f;
                m_Library.Delete(m_Edit.id);
                Select(m_Library.Active);
            }, false, 0f, 16f));
            m_ListPanel.Add(UIKit.Spacer(10f));
            m_ListPanel.Add(UIKit.Button("Testwurf", () =>
            {
                FlushSave();
                TestThrowRequested?.Invoke(m_Library.Get(m_Edit.id) ?? m_Edit);
            }, true, 0f, 18f));
            m_ListPanel.Add(UIKit.Button("Zurück", () => BackRequested?.Invoke(), false, 0f, 18f));
        }

        void BuildEditor()
        {
            m_EditorPanel.Clear();
            var d = m_Edit;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            m_EditorPanel.Add(scroll);
            const float lw = 190f;

            scroll.Add(UIKit.TextInput("Name", d.name, 24, v => { d.name = v; Changed(); RefreshListLater(); }, lw));

            scroll.Add(UIKit.SectionTitle("Barrel"));
            scroll.Add(UIKit.Dropdown("Material", DartCatalog.BarrelMaterialNames, (int)d.barrelMaterial, i => { d.barrelMaterial = (BarrelMaterial)i; Changed(); }, lw));
            scroll.Add(UIKit.Dropdown("Form", DartCatalog.BarrelShapeNames, (int)d.barrelShape, i => { d.barrelShape = (BarrelShape)i; Changed(); }, lw));
            scroll.Add(ValueSlider("Länge", DartLimits.BarrelLengthMin, DartLimits.BarrelLengthMax, d.barrelLength, "mm", v => { d.barrelLength = v; Changed(); }, lw));
            scroll.Add(ValueSlider("Durchmesser", DartLimits.BarrelDiameterMin, DartLimits.BarrelDiameterMax, d.barrelDiameter, "mm", v => { d.barrelDiameter = v; Changed(); }, lw));
            scroll.Add(UIKit.Dropdown("Griffzone", DartCatalog.GripNames, (int)d.gripStyle, i => { d.gripStyle = (GripStyle)i; Changed(); }, lw));
            scroll.Add(ValueSlider("Grifftiefe", DartLimits.GripMin, DartLimits.GripMax, d.gripDepth, "x", v => { d.gripDepth = v; Changed(); }, lw));
            scroll.Add(UIKit.Dropdown("Beschichtung", DartCatalog.FinishNames, (int)d.finish, i => { d.finish = (BarrelFinish)i; Changed(); }, lw));
            scroll.Add(UIKit.Toggle("Rillen farbig", d.colorGrooves, v => { d.colorGrooves = v; Changed(true); }, lw));
            if (d.colorGrooves)
                scroll.Add(UIKit.ColorPicker("Rillenfarbe", d.grooveColor, c => { d.grooveColor = c; Changed(); }, lw));

            scroll.Add(UIKit.SectionTitle("Spitze"));
            scroll.Add(ValueSlider("Länge", DartLimits.TipMin, DartLimits.TipMax, d.tipLength, "mm", v => { d.tipLength = v; Changed(); }, lw));
            scroll.Add(UIKit.Dropdown("Schliff", DartCatalog.TipNames, (int)d.tipStyle, i => { d.tipStyle = (TipStyle)i; Changed(); }, lw));
            scroll.Add(UIKit.Toggle("Schwarz beschichtet", d.tipBlack, v => { d.tipBlack = v; Changed(); }, lw));

            scroll.Add(UIKit.SectionTitle("Schaft"));
            scroll.Add(UIKit.Dropdown("Material", DartCatalog.ShaftMaterialNames, (int)d.shaftMaterial, i => { d.shaftMaterial = (ShaftMaterial)i; Changed(); }, lw));
            scroll.Add(ValueSlider("Länge", DartLimits.ShaftMin, DartLimits.ShaftMax, d.shaftLength, "mm", v => { d.shaftLength = v; Changed(); }, lw));
            scroll.Add(UIKit.ColorPicker("Farbe", d.shaftColor, c => { d.shaftColor = c; Changed(); }, lw));

            scroll.Add(UIKit.SectionTitle("Flight"));
            scroll.Add(UIKit.Dropdown("Form", DartCatalog.FlightShapeNames, (int)d.flightShape, i => { d.flightShape = (FlightShape)i; Changed(); }, lw));
            int thick = Array.IndexOf(DartCatalog.FlightThicknesses, d.flightMicron);
            scroll.Add(UIKit.Dropdown("Folienstärke", new[] { "75 µm (leicht)", "100 µm (Standard)", "150 µm (robust)" }, thick < 0 ? 1 : thick, i => { d.flightMicron = DartCatalog.FlightThicknesses[i]; Changed(); }, lw));
            scroll.Add(UIKit.Dropdown("Motiv", DartCatalog.FlightPatternNames, (int)d.flightPattern, i => { d.flightPattern = (FlightPattern)i; Changed(); }, lw));
            scroll.Add(UIKit.ColorPicker("Farbe 1", d.flightColorA, c => { d.flightColorA = c; Changed(); }, lw));
            scroll.Add(UIKit.ColorPicker("Farbe 2", d.flightColorB, c => { d.flightColorB = c; Changed(); }, lw));
            scroll.Add(UIKit.ColorPicker("Farbe 3", d.flightColorC, c => { d.flightColorC = c; Changed(); }, lw));
            scroll.Add(UIKit.TextInput("Initialen (max. 3)", d.flightText, 3, v => { d.flightText = v; Changed(); }, lw));
            scroll.Add(UIKit.Toggle("Glänzende Folie", d.flightGloss, v => { d.flightGloss = v; Changed(); }, lw));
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

        void UpdateStats()
        {
            if (m_Edit == null || m_Weight == null) return;
            var m = DartPhysicalModel.Compute(m_Edit);
            m_Weight.text = $"{m.NominalWeightGrams:0.0} g";
            m_Details.text = $"Barrel {m.BarrelMass * 1000f:0.0} g  ·  Spitze {m.TipMass * 1000f:0.0} g  ·  Schaft {m.ShaftMass * 1000f:0.00} g  ·  Flights {m.FlightMass * 1000f:0.00} g\n" +
                             $"Gesamt {m.TotalWeightGrams:0.0} g  ·  Länge {m.Length * 1000f:0} mm  ·  Schwerpunkt {m.CenterOfMass * 1000f:0} mm ab Spitze";
            UIKit.SetBar(m_BarBalance, m.CenterOfMass / Mathf.Max(0.01f, m.Length) * 1.6f - 0.2f);
            UIKit.SetBar(m_BarStability, (m.Stability - 0.3f) / 0.3f);
            UIKit.SetBar(m_BarDrag, (m.DragArea * 1e6f - 60f) / 110f);
        }
    }
}
