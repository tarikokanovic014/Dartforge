using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DartGame
{
    /// <summary>
    /// Builds the place where the board hangs. The parts every venue shares (dart mat with oche, the three board
    /// lightings and the reflection probe) are built once; the venue itself (walls, floor, board mount, props,
    /// room lights, scoreboards) can be swapped at any time, see <see cref="SwitchVenue"/> and RoomVenues.cs.
    /// World layout: board centre at (0, 1.73, 0), face at z = 0, the player stands at z ≈ −2.37.
    /// </summary>
    public partial class RoomBuilder : MonoBehaviour
    {
        /// <summary>Front of the board mount (cabinet back, backboard ...) relative to the board face.</summary>
        public const float CabinetBackZ = BoardGeometry.BoardThickness;
        public const float CabinetHalf = 0.46f;
        const float WallZ = 0.075f;

        /// <summary>Every venue has a soft mount behind the board at least this big: misses stick in it.</summary>
        public static bool IsCabinetArea(Vector2 boardPoint) => Mathf.Abs(boardPoint.x) < CabinetHalf && Mathf.Abs(boardPoint.y) < CabinetHalf;

        static Vector3 BoardCenter => new Vector3(0f, BoardGeometry.CenterHeight, 0f);

        // ----- Shared by all venues
        readonly Dictionary<BoardLighting, List<GameObject>> m_LightingObjects = new Dictionary<BoardLighting, List<GameObject>>();
        readonly List<Light> m_BoardLights = new List<Light>();
        ReflectionProbe m_Probe;
        Material m_Aluminium, m_BlackMetal, m_Mat;
        BoardLighting m_Lighting = BoardLighting.Spot;

        // ----- Current venue
        public Venue CurrentVenue { get; private set; }
        public bool IsSwitching { get; private set; }
        Transform m_VenueRoot;
        readonly List<Object> m_VenueAssets = new List<Object>();
        readonly List<Light> m_RoomLights = new List<Light>();
        bool m_TrackAssets;
        Color m_AmbientSky, m_AmbientEquator, m_AmbientGround;
        float m_ReflectionIntensity = 0.6f;

        // ----- Scoreboards next to the board (chalk on the cabinet doors or LED screens on the stage)
        readonly List<Material> m_DisplayMaterials = new List<Material>();
        readonly List<Texture2D> m_DisplayTextures = new List<Texture2D>();
        bool m_DisplayLed;
        List<string> m_LeftLines = new List<string> { "DART", "FORGE" };
        List<string> m_RightLines = new List<string> { "GAME ON" };
        Task<TextureData[]> m_DisplayTask;
        int m_DisplaySeed = 1;

        const int ChalkW = 512, ChalkH = 1024;
        const int LedW = 384, LedH = 576;

        // ===== Build ===========================================================================================

        /// <summary>Builds everything (coroutine: the venue textures are generated on a worker thread).</summary>
        public IEnumerator Build(Venue venue, BoardLighting lighting)
        {
            // Every part on its own: if one fails, the rest of the room (and the game) still starts.
            Safe(CreateSharedMaterials, "Materialien");
            Safe(BuildMat, "Matte und Oche");
            Safe(BuildBoardLamp, "Board-Strahler");
            Safe(BuildLedRing, "LED-Ring");
            Safe(BuildStageRig, "Bühnenlicht");
            Safe(BuildProbe, "Reflexionen");
            yield return SwitchVenue(venue);
            Safe(() => SetLighting(lighting), "Beleuchtung");
        }

        static void Safe(System.Action build, string what)
        {
            try
            {
                build();
            }
            catch (System.Exception e)
            {
                Debug.LogError("DARTFORGE: " + what + " konnte nicht gebaut werden: " + e);
            }
        }

        /// <summary>Replaces the venue. The old one stays visible until the new textures are ready.</summary>
        public IEnumerator SwitchVenue(Venue venue)
        {
            while (IsSwitching) yield return null;
            IsSwitching = true;
            var left = new List<string>(m_LeftLines);
            var right = new List<string>(m_RightLines);
            int seed = m_DisplaySeed++;
            var task = Task.Run(() => PrepareTextures(venue, left, right, seed));
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                Debug.LogError("DARTFORGE: Kulisse konnte nicht erzeugt werden: " + task.Exception);
                IsSwitching = false;
                yield break;
            }

            ClearVenue();
            CurrentVenue = venue;
            var root = new GameObject("Venue " + venue);
            root.transform.SetParent(transform, false);
            m_VenueRoot = root.transform;
            m_TrackAssets = true;
            try
            {
                BuildVenue(venue, task.Result);
            }
            catch (System.Exception e)
            {
                Debug.LogError("DARTFORGE: Kulisse " + venue + " konnte nicht gebaut werden: " + e);
            }
            finally
            {
                m_TrackAssets = false;
            }
            ApplyAmbient();
            yield return null;
            RefreshReflections();
            IsSwitching = false;
        }

        void ClearVenue()
        {
            if (m_VenueRoot != null) Destroy(m_VenueRoot.gameObject);
            m_VenueRoot = null;
            foreach (var a in m_VenueAssets) if (a != null) Destroy(a);
            m_VenueAssets.Clear();
            m_RoomLights.Clear();
            m_DisplayMaterials.Clear();
            m_DisplayTextures.Clear();
            m_DisplayTask = null;
        }

        void CreateSharedMaterials()
        {
            m_Aluminium = MaterialFactory.Lit("Aluminium", new Color(0.8f, 0.8f, 0.82f), 1f, 0.55f, null, DartTextures.Machined, 0.4f);
            m_BlackMetal = MaterialFactory.Lit("Black Metal", new Color(0.04f, 0.04f, 0.045f), 0.7f, 0.45f);
            m_Mat = MaterialFactory.Lit("Dart Mat", Color.white, 0f, 0.18f, TextureFactory.Create(MaterialTextures.DartMat(512, 2560, 33), "DartMat", true, TextureWrapMode.Clamp));
        }

        // ===== Helpers =========================================================================================

        Transform Parent(Transform parent) => parent != null ? parent : (m_TrackAssets && m_VenueRoot != null ? m_VenueRoot : transform);

        Material Track(Material m)
        {
            if (m_TrackAssets && m != null) m_VenueAssets.Add(m);
            return m;
        }

        Texture2D Tex(TextureData data, string name, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = TextureFactory.Create(data, name, true, wrap);
            if (m_TrackAssets) m_VenueAssets.Add(t);
            return t;
        }

        GameObject Part(string name, MeshData data, Material[] mats, Transform parent = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Parent(parent), false);
            var mesh = MeshFactory.Create(data, name, true);
            if (m_TrackAssets) m_VenueAssets.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        GameObject Part(string name, MeshData data, Material mat, Transform parent = null, bool shadows = true) => Part(name, data, new[] { mat }, parent, shadows);

        GameObject BoxPart(string name, Vector3 center, Vector3 size, Material mat, float uvScale, bool collider, Transform parent = null, bool shadows = true)
        {
            var m = new MeshData();
            MeshBuilders.Box(m, Vector3.zero, size, Quaternion.identity, uvScale);
            var go = Part(name, m, new[] { mat }, parent, shadows);
            go.transform.localPosition = center;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        GameObject QuadPart(string name, Vector3 center, Quaternion rotation, float w, float h, Material mat, Transform parent = null)
        {
            var m = new MeshData();
            MeshBuilders.Quad(m, Vector3.zero, Quaternion.identity, w, h);
            var go = Part(name, m, new[] { mat }, parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = rotation;
            return go;
        }

        Light AddLight(string name, Transform parent, Vector3 localPos, LightType type, Color color, float intensity, float range, Vector3? aimLocal = null, float spotAngle = 60f, float innerAngle = 40f, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Parent(parent), false);
            go.transform.localPosition = localPos;
            if (aimLocal.HasValue) go.transform.localRotation = Quaternion.LookRotation(aimLocal.Value - localPos, Vector3.up);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = spotAngle;
            l.innerSpotAngle = innerAngle;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        /// <summary>A light of the room (switched off in the workshop).</summary>
        Light RoomLight(string name, Transform parent, Vector3 localPos, LightType type, Color color, float intensity, float range, Vector3? aimLocal = null, float spotAngle = 60f, float innerAngle = 40f)
        {
            var l = AddLight(name, parent, localPos, type, color, intensity, range, aimLocal, spotAngle, innerAngle);
            m_RoomLights.Add(l);
            return l;
        }

        static Color Kelvin(float k) => Mathf.CorrelatedColorTemperatureToRGB(k);

        void SetAmbient(Color sky, Color equator, Color ground, float reflections)
        {
            m_AmbientSky = sky;
            m_AmbientEquator = equator;
            m_AmbientGround = ground;
            m_ReflectionIntensity = reflections;
        }

        /// <summary>Applies the ambient light of the current venue (also used after the workshop).</summary>
        public void ApplyAmbient()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = m_AmbientSky;
            RenderSettings.ambientEquatorColor = m_AmbientEquator;
            RenderSettings.ambientGroundColor = m_AmbientGround;
            RenderSettings.reflectionIntensity = m_ReflectionIntensity;
            RenderSettings.fog = false;
        }

        // ===== Dart mat and oche ===============================================================================

        void BuildMat()
        {
            var mat = new MeshData();
            float length = 3f;
            MeshBuilders.Quad(mat, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 0.6f, length);
            var go = Part("Dart Mat", mat, m_Mat, null, false);
            go.transform.localPosition = new Vector3(0f, DartProjectile.MatTop, -length * 0.5f);
            var edge = new MeshData();
            MeshBuilders.Box(edge, Vector3.zero, new Vector3(0.6f, DartProjectile.MatTop, length), Quaternion.identity, 1f);
            var edgeGo = Part("Dart Mat Body", edge, m_BlackMetal, null, false);
            edgeGo.transform.localPosition = new Vector3(0f, DartProjectile.MatTop * 0.5f - 0.0005f, go.transform.localPosition.z);
            edgeGo.AddComponent<BoxCollider>().size = new Vector3(0.6f, DartProjectile.MatTop, length);

            // Raised aluminium oche: its front edge is exactly 2.37 m from the board face.
            float depth = 0.03f;
            BoxPart("Oche", new Vector3(0f, DartProjectile.MatTop + 0.017f, -BoardGeometry.ThrowDistance - depth * 0.5f), new Vector3(0.6f, 0.034f, depth), m_Aluminium, 4f, true);
        }

        // ===== Board lights ====================================================================================

        List<GameObject> LightingList(BoardLighting mode)
        {
            if (!m_LightingObjects.TryGetValue(mode, out var list))
            {
                list = new List<GameObject>();
                m_LightingObjects[mode] = list;
            }
            return list;
        }

        Light CreateBoardLight(string name, Transform parent, LightPlacement p, int shadowTier)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 pos = BoardCenter + p.Position;
            Vector3 target = BoardCenter + p.Target;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos, Vector3.up));
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = Kelvin(p.Kelvin);
            light.intensity = p.Intensity;
            light.range = p.Range;
            light.spotAngle = p.SpotAngle;
            light.innerSpotAngle = p.InnerSpotAngle;
            light.shadows = p.Shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.9f;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.15f;
            light.shadowNearPlane = 0.05f;
            if (p.Shadows)
            {
                var data = light.GetUniversalAdditionalLightData();
                data.usePipelineSettings = false;
                data.additionalLightsShadowResolutionTier = shadowTier;
            }
            m_BoardLights.Add(light);
            return light;
        }

        void BuildBoardLamp()
        {
            var root = new GameObject("Board Lamp").transform;
            root.SetParent(transform, false);
            var list = LightingList(BoardLighting.Spot);
            list.Add(root.gameObject);
            Vector3 lampPos = BoardCenter + BoardLights.SpotLampPosition;

            var arm = new MeshData();
            MeshBuilders.Tube(arm, new List<Vector3> { new Vector3(0f, 2.46f, WallZ), new Vector3(0f, 2.46f, -0.3f), lampPos + new Vector3(0f, 0.06f, 0.02f) }, 0.009f, 12, 0, 20f);
            Part("Arm", arm, m_BlackMetal, root);

            // Conical shade pointing at the board.
            var shade = new MeshData();
            var profile = new List<ProfilePoint>
            {
                new ProfilePoint(0.0f, 0.03f, -0.3f, 1f, 0f),
                new ProfilePoint(-0.14f, 0.11f, -0.5f, 1f, 1f),
                new ProfilePoint(-0.14f, 0.11f, 0.5f, -1f, 0f, 0, true),
                new ProfilePoint(0.0f, 0.03f, 0.3f, -1f, 1f),
            };
            MeshBuilders.Lathe(shade, profile, 40);
            var spot = BoardLights.BoardSpot();
            Vector3 target = BoardCenter + spot.Target;
            Quaternion aim = Quaternion.LookRotation(lampPos - target, Vector3.up);
            Part("Shade", shade, m_BlackMetal, root, false).transform.SetPositionAndRotation(lampPos, aim);

            var bulb = new MeshData();
            MeshBuilders.Disc(bulb, -0.12f, 0f, 0.1f, false, 32, 0);
            Part("Glow", bulb, MaterialFactory.Emissive("Lamp Glow", Color.white, new Color(6f, 5.2f, 4.4f)), root, false).transform.SetPositionAndRotation(lampPos, aim);

            CreateBoardLight("Board Spot", root, spot, 2);
        }

        /// <summary>
        /// LED ring around the catch ring: black housing with a red line on the front, a frosted strip on the
        /// inside that faces the board (you only see a thin glowing edge from the oche) and 12 LEDs.
        /// </summary>
        void BuildLedRing()
        {
            var root = new GameObject("LED Ring").transform;
            root.SetParent(transform, false);
            root.localPosition = BoardCenter;
            LightingList(BoardLighting.LedRing).Add(root.gameObject);

            float rin = BoardLights.RingInnerRadius, rout = BoardLights.RingOuterRadius, front = BoardLights.RingFrontZ;
            const float back = 0.03f, bevel = 0.006f;
            var housing = new MeshData();
            var p = new List<ProfilePoint>
            {
                new ProfilePoint(back, rout, 0f, 1f, 0f),
                new ProfilePoint(front + bevel, rout, 0f, 1f, 0.3f),
            };
            for (int i = 1; i <= 4; i++)
            {
                float a = i / 4f * Mathf.PI * 0.5f;
                p.Add(new ProfilePoint(front + bevel - Mathf.Sin(a) * bevel, rout - bevel + Mathf.Cos(a) * bevel, -Mathf.Sin(a), Mathf.Cos(a), 0.35f));
            }
            p.Add(new ProfilePoint(front, rin + bevel, -1f, 0f, 0.6f));
            for (int i = 1; i <= 4; i++)
            {
                float a = i / 4f * Mathf.PI * 0.5f;
                p.Add(new ProfilePoint(front + bevel - Mathf.Cos(a) * bevel, rin + bevel - Mathf.Sin(a) * bevel, -Mathf.Cos(a), -Mathf.Sin(a), 0.65f));
            }
            p.Add(new ProfilePoint(back, rin, 0f, -1f, 1f));
            MeshBuilders.Lathe(housing, p, 160);
            var anodised = MaterialFactory.Lit("Ring Housing", new Color(0.035f, 0.035f, 0.04f), 0.55f, 0.5f, null, DartTextures.Machined, 0.25f);
            Part("Ring Housing", housing, anodised, root);

            var line = new MeshData();
            MeshBuilders.Disc(line, front - 0.0004f, 0.3765f, 0.3795f, false, 160, 0);
            Part("Ring Line", line, MaterialFactory.Lit("Ring Line", new Color(0.86f, 0.18f, 0.18f), 0f, 0.4f), root, false);

            // Frosted diffuser on the inner wall, tilted towards the board. Low emission: only a soft line glows.
            var strip = new MeshData();
            var sp = new List<ProfilePoint>
            {
                new ProfilePoint(front + 0.012f, rin - 0.0006f, 0.45f, -1f, 0f),
                new ProfilePoint(front + 0.03f, rin - 0.0006f, 0.45f, -1f, 1f),
            };
            MeshBuilders.Lathe(strip, sp, 160);
            Part("Ring Diffuser", strip, MaterialFactory.Emissive("LED Diffuser", new Color(0.9f, 0.9f, 0.92f), new Color(1.5f, 1.5f, 1.6f)), root, false);

            // Three brackets that hold the ring on the cabinet back.
            for (int i = 0; i < 3; i++)
            {
                float a = 90f + i * 120f;
                var bracket = BoxPart("Bracket", Vector3.zero, new Vector3(0.05f, 0.022f, 0.012f), m_BlackMetal, 1f, false, root);
                float rad = rout + 0.02f;
                bracket.transform.localPosition = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * rad, Mathf.Sin(a * Mathf.Deg2Rad) * rad, back - 0.004f);
                bracket.transform.localRotation = Quaternion.AngleAxis(a, Vector3.forward);
            }

            var leds = BoardLights.LedRing();
            for (int i = 0; i < leds.Length; i++) CreateBoardLight("Ring LED " + i, root, leds[i], 2);
        }

        /// <summary>Box truss over the oche with two stage spots (the "Bühnenlicht").</summary>
        void BuildStageRig()
        {
            var root = new GameObject("Stage Rig").transform;
            root.SetParent(transform, false);
            LightingList(BoardLighting.Stage).Add(root.gameObject);

            var spots = BoardLights.StageSpots();
            float trussY = BoardCenter.y + spots[0].Position.y + 0.17f;
            float trussZ = spots[0].Position.z;
            const float half = 1.45f, s = 0.09f;
            var truss = new MeshData();
            var chords = new[] { new Vector2(-s, -s), new Vector2(-s, s), new Vector2(s, s), new Vector2(s, -s) };
            foreach (var c in chords)
                MeshBuilders.Tube(truss, new List<Vector3> { new Vector3(-half, trussY + c.y, trussZ + c.x), new Vector3(half, trussY + c.y, trussZ + c.x) }, 0.012f, 10);
            int bays = 10;
            for (int i = 0; i < bays; i++)
            {
                float x0 = -half + i * (2f * half / bays), x1 = x0 + 2f * half / bays;
                for (int k = 0; k < 4; k++)
                {
                    Vector2 a = chords[k], b = chords[(k + 1) % 4];
                    MeshBuilders.Tube(truss, new List<Vector3> { new Vector3(x0, trussY + a.y, trussZ + a.x), new Vector3(x1, trussY + b.y, trussZ + b.x) }, 0.005f, 6);
                }
            }
            for (int side = -1; side <= 1; side += 2)
                MeshBuilders.Tube(truss, new List<Vector3> { new Vector3(side * 1.1f, trussY + s, trussZ), new Vector3(side * 1.1f, DartProjectile.RoomMax.y, trussZ) }, 0.003f, 6);
            Part("Truss", truss, m_Aluminium, root);

            // Spot "can": local +Z points at the board.
            var can = new MeshData();
            MeshBuilders.Lathe(can, new List<ProfilePoint> { new ProfilePoint(-0.14f, 0.075f, 0f, 1f, 0f), new ProfilePoint(0.06f, 0.075f, 0f, 1f, 1f) }, 32);
            MeshBuilders.Disc(can, -0.14f, 0f, 0.075f, false, 32, 0);
            MeshBuilders.Disc(can, 0.06f, 0.06f, 0.075f, true, 32, 0);
            var lens = new MeshData();
            MeshBuilders.Disc(lens, 0.058f, 0f, 0.06f, true, 32, 0);
            var lensMat = MaterialFactory.Emissive("Stage Lens", Color.white, new Color(5f, 4.8f, 4.5f));
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 pos = BoardCenter + spots[i].Position;
                Quaternion aim = Quaternion.LookRotation(BoardCenter + spots[i].Target - pos, Vector3.up);
                Part("Stage Can", can, m_BlackMetal, root).transform.SetPositionAndRotation(pos, aim);
                Part("Stage Lens", lens, lensMat, root, false).transform.SetPositionAndRotation(pos, aim);
                var yoke = new MeshData();
                MeshBuilders.Tube(yoke, new List<Vector3> { pos + Vector3.up * 0.075f, new Vector3(pos.x, trussY - s, pos.z) }, 0.008f, 8);
                Part("Clamp", yoke, m_BlackMetal, root);
                CreateBoardLight("Stage Spot " + i, root, spots[i], 2);
            }
        }

        public void SetLighting(BoardLighting mode)
        {
            m_Lighting = mode;
            foreach (var kv in m_LightingObjects)
                foreach (var go in kv.Value) go.SetActive(kv.Key == mode);
            RefreshReflections();
        }

        public void SetRoomLightsActive(bool on)
        {
            foreach (var l in m_RoomLights) if (l != null) l.enabled = on;
            foreach (var l in m_BoardLights) if (l != null) l.enabled = on;
        }

        // ===== Reflections =====================================================================================

        void BuildProbe()
        {
            var go = new GameObject("Room Reflections");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.6f, -1.4f);
            m_Probe = go.AddComponent<ReflectionProbe>();
            m_Probe.mode = ReflectionProbeMode.Realtime;
            m_Probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            m_Probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            m_Probe.boxProjection = true;
            m_Probe.resolution = 256;
            m_Probe.hdr = true;
            m_Probe.intensity = 1f;
            float w = DartProjectile.RoomMax.x - DartProjectile.RoomMin.x;
            float d = WallZ - DartProjectile.RoomMin.z;
            m_Probe.size = new Vector3(w, DartProjectile.RoomMax.y, d);
            m_Probe.center = new Vector3(0f, DartProjectile.RoomMax.y * 0.5f - 1.6f, (WallZ + DartProjectile.RoomMin.z) * 0.5f + 1.4f);
            m_Probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            m_Probe.backgroundColor = new Color(0.02f, 0.02f, 0.02f);
        }

        public void RefreshReflections()
        {
            if (m_Probe != null) m_Probe.RenderProbe();
        }

        // ===== Scoreboards =====================================================================================

        static TextureData DisplayTexture(bool led, IList<string> lines, int seed) =>
            led ? VenueTextures.LedScreen(LedW, LedH, lines, seed) : MaterialTextures.Chalkboard(ChalkW, ChalkH, lines, seed);

        /// <summary>Adds a scoreboard (index 0 shows the left lines, index 1 the right ones).</summary>
        void AddDisplay(TextureData data, bool led, Transform parent, Vector3 localPos, Quaternion localRot, float w, float h)
        {
            m_DisplayLed = led;
            var tex = Tex(data, led ? "LED Screen" : "Chalkboard", TextureWrapMode.Clamp);
            var mat = Track(led ? MaterialFactory.EmissiveTexture("LED Screen", tex, 1.6f) : MaterialFactory.Lit("Chalkboard", Color.white, 0f, 0.08f, tex));
            QuadPart(led ? "LED Screen" : "Chalkboard", localPos, localRot, w, h, mat, parent);
            m_DisplayMaterials.Add(mat);
            m_DisplayTextures.Add(tex);
        }

        /// <summary>Writes new texts on the scoreboards of the venue (generated in the background).</summary>
        public void WriteChalkboards(IList<string> left, IList<string> right)
        {
            m_LeftLines = new List<string>(left);
            m_RightLines = new List<string>(right);
            if (m_DisplayMaterials.Count == 0) return;
            var l = new List<string>(m_LeftLines);
            var r = new List<string>(m_RightLines);
            bool led = m_DisplayLed;
            int seed = m_DisplaySeed++;
            m_DisplayTask = Task.Run(() => new[] { DisplayTexture(led, l, seed), DisplayTexture(led, r, seed + 1) });
        }

        void Update()
        {
            if (m_DisplayTask == null || !m_DisplayTask.IsCompleted) return;
            if (!m_DisplayTask.IsFaulted)
            {
                var result = m_DisplayTask.Result;
                for (int i = 0; i < m_DisplayMaterials.Count && i < result.Length; i++)
                {
                    var old = m_DisplayTextures[i];
                    var tex = TextureFactory.Create(result[i], "Scoreboard", true, TextureWrapMode.Clamp);
                    if (m_DisplayLed) MaterialFactory.SetEmissionTexture(m_DisplayMaterials[i], tex);
                    else MaterialFactory.SetTexture(m_DisplayMaterials[i], tex);
                    m_DisplayTextures[i] = tex;
                    m_VenueAssets.Remove(old);
                    m_VenueAssets.Add(tex);
                    if (old != null) Destroy(old);
                }
            }
            m_DisplayTask = null;
        }
    }
}
