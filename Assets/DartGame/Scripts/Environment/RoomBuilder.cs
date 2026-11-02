using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DartGame
{
    /// <summary>
    /// Builds the dart room: floor, walls, rubber mat with oche, walnut cabinet with chalkboards, board lighting
    /// (strahler or LED ring), pendant lamps, a neon sign, a bar table with a beer and the reflection probe.
    /// World layout: board centre at (0, 1.73, 0), face at z = 0, the player stands at z ≈ −2.37.
    /// </summary>
    public class RoomBuilder : MonoBehaviour
    {
        /// <summary>Front of the cabinet back panel relative to the board face.</summary>
        public const float CabinetBackZ = BoardGeometry.BoardThickness;
        public const float CabinetHalf = 0.46f;
        const float WallZ = 0.075f;

        public static bool IsCabinetArea(Vector2 boardPoint) => Mathf.Abs(boardPoint.x) < CabinetHalf && Mathf.Abs(boardPoint.y) < CabinetHalf;

        readonly List<Light> m_SpotLights = new List<Light>();
        readonly List<Light> m_RingLights = new List<Light>();
        readonly List<GameObject> m_SpotObjects = new List<GameObject>();
        readonly List<GameObject> m_RingObjects = new List<GameObject>();
        readonly List<Light> m_RoomLights = new List<Light>();
        ReflectionProbe m_Probe;
        Material m_ChalkLeft, m_ChalkRight;
        Texture2D m_ChalkLeftTex, m_ChalkRightTex;
        Task<TextureData[]> m_ChalkTask;

        Material m_Plaster, m_Ceiling, m_Wood, m_Walnut, m_CabinetWood, m_Felt, m_Aluminium, m_BlackMetal, m_Mat;

        public void Build()
        {
            CreateMaterials();
            BuildShell();
            BuildMat();
            BuildCabinet();
            BuildBoardLamp();
            BuildLedRing();
            BuildPendants();
            BuildNeonSign();
            BuildTable();
            BuildProbe();
            SetupAmbient();
        }

        void CreateMaterials()
        {
            // Dark charcoal walls like the DARTFORGE website (the old green plaster made the room look muddy).
            MaterialTextures.Plaster(512, new Color(0.1f, 0.1f, 0.108f), 11, out var plasterAlb, out var plasterN);
            m_Plaster = MaterialFactory.Lit("Wall", Color.white, 0f, 0.12f, TextureFactory.Create(plasterAlb, "Plaster"), TextureFactory.Create(plasterN, "Plaster_N"), 0.7f);
            MaterialTextures.Plaster(256, new Color(0.13f, 0.13f, 0.13f), 12, out var ceilAlb, out var ceilN);
            m_Ceiling = MaterialFactory.Lit("Ceiling", Color.white, 0f, 0.05f, TextureFactory.Create(ceilAlb, "Ceiling"), TextureFactory.Create(ceilN, "Ceiling_N"), 0.5f);
            MaterialTextures.WoodFloor(1024, 21, out var woodAlb, out var woodN);
            m_Wood = MaterialFactory.Lit("Floor", Color.white, 0f, 0.42f, TextureFactory.Create(woodAlb, "Floor"), TextureFactory.Create(woodN, "Floor_N"), 0.8f);
            var walnutTex = TextureFactory.Create(MaterialTextures.Walnut(512, 5), "Walnut");
            m_Walnut = MaterialFactory.Lit("Walnut", Color.white, 0f, 0.5f, walnutTex);
            // Cabinet in black stained wood with a black felt back panel: calm, the board is the star.
            m_CabinetWood = MaterialFactory.Lit("Cabinet Wood", new Color(0.2f, 0.19f, 0.185f), 0f, 0.42f, walnutTex);
            m_Felt = MaterialFactory.Lit("Cabinet Felt", new Color(0.022f, 0.022f, 0.024f), 0f, 0.05f);
            m_Aluminium = MaterialFactory.Lit("Aluminium", new Color(0.8f, 0.8f, 0.82f), 1f, 0.55f, null, DartTextures.Machined, 0.4f);
            m_BlackMetal = MaterialFactory.Lit("Black Metal", new Color(0.04f, 0.04f, 0.045f), 0.7f, 0.45f);
            m_Mat = MaterialFactory.Lit("Dart Mat", Color.white, 0f, 0.18f, TextureFactory.Create(MaterialTextures.DartMat(512, 2560, 33), "DartMat", true, TextureWrapMode.Clamp));
        }

        GameObject Part(string name, MeshData data, Material[] mats, Transform parent = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Create(data, name, true);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        GameObject BoxPart(string name, Vector3 center, Vector3 size, Material mat, float uvScale, bool collider, Transform parent = null)
        {
            var m = new MeshData();
            MeshBuilders.Box(m, Vector3.zero, size, Quaternion.identity, uvScale);
            var go = Part(name, m, new[] { mat }, parent);
            go.transform.localPosition = center;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        void BuildShell()
        {
            var shell = new GameObject("Shell").transform;
            shell.SetParent(transform, false);
            float w = DartProjectile.RoomMax.x - DartProjectile.RoomMin.x + 0.2f;
            float d = WallZ - DartProjectile.RoomMin.z + 0.2f;
            float cz = (WallZ + DartProjectile.RoomMin.z) * 0.5f;
            float h = DartProjectile.RoomMax.y;

            BoxPart("Floor", new Vector3(0f, -0.05f, cz), new Vector3(w, 0.1f, d), m_Wood, 0.5f, true, shell);
            BoxPart("Ceiling", new Vector3(0f, h + 0.05f, cz), new Vector3(w, 0.1f, d), m_Ceiling, 1f, false, shell);
            BoxPart("Wall Board", new Vector3(0f, h * 0.5f, WallZ + 0.05f), new Vector3(w, h, 0.1f), m_Plaster, 1f, true, shell);
            BoxPart("Wall Back", new Vector3(0f, h * 0.5f, DartProjectile.RoomMin.z - 0.05f), new Vector3(w, h, 0.1f), m_Plaster, 1f, true, shell);
            BoxPart("Wall Left", new Vector3(DartProjectile.RoomMin.x - 0.05f, h * 0.5f, cz), new Vector3(0.1f, h, d), m_Plaster, 1f, true, shell);
            BoxPart("Wall Right", new Vector3(DartProjectile.RoomMax.x + 0.05f, h * 0.5f, cz), new Vector3(0.1f, h, d), m_Plaster, 1f, true, shell);

            // Walnut skirting boards.
            BoxPart("Skirting Board", new Vector3(0f, 0.06f, WallZ - 0.008f), new Vector3(w - 0.2f, 0.12f, 0.016f), m_Walnut, 2f, false, shell);
            BoxPart("Skirting Left", new Vector3(DartProjectile.RoomMin.x + 0.008f, 0.06f, cz), new Vector3(0.016f, 0.12f, d - 0.2f), m_Walnut, 2f, false, shell);
            BoxPart("Skirting Right", new Vector3(DartProjectile.RoomMax.x - 0.008f, 0.06f, cz), new Vector3(0.016f, 0.12f, d - 0.2f), m_Walnut, 2f, false, shell);
        }

        void BuildMat()
        {
            var mat = new MeshData();
            float length = 3f;
            MeshBuilders.Quad(mat, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 0.6f, length);
            var go = Part("Dart Mat", mat, new[] { m_Mat }, null, false);
            go.transform.localPosition = new Vector3(0f, DartProjectile.MatTop, -length * 0.5f);
            var edge = new MeshData();
            MeshBuilders.Box(edge, Vector3.zero, new Vector3(0.6f, DartProjectile.MatTop, length), Quaternion.identity, 1f);
            var edgeGo = Part("Dart Mat Body", edge, new[] { m_BlackMetal }, null, false);
            edgeGo.transform.localPosition = new Vector3(0f, DartProjectile.MatTop * 0.5f - 0.0005f, go.transform.localPosition.z);
            edgeGo.AddComponent<BoxCollider>().size = new Vector3(0.6f, DartProjectile.MatTop, length);

            // Raised aluminium oche: its front edge is exactly 2.37 m from the board face.
            float depth = 0.03f;
            BoxPart("Oche", new Vector3(0f, DartProjectile.MatTop + 0.017f, -BoardGeometry.ThrowDistance - depth * 0.5f), new Vector3(0.6f, 0.034f, depth), m_Aluminium, 4f, true);
        }

        void BuildCabinet()
        {
            var cab = new GameObject("Cabinet").transform;
            cab.SetParent(transform, false);
            cab.localPosition = new Vector3(0f, BoardGeometry.CenterHeight, 0f);

            float back = CabinetBackZ;
            float frameDepth = 0.12f;
            float half = CabinetHalf;
            BoxPart("Back Panel", new Vector3(0f, 0f, back + 0.01f), new Vector3(half * 2f, half * 2f, 0.02f), m_Felt, 1.6f, true, cab);
            float fz = back + 0.02f - frameDepth * 0.5f;
            BoxPart("Frame Top", new Vector3(0f, half + 0.015f, fz), new Vector3(half * 2f + 0.06f, 0.03f, frameDepth), m_CabinetWood, 1.6f, true, cab);
            BoxPart("Frame Bottom", new Vector3(0f, -half - 0.015f, fz), new Vector3(half * 2f + 0.06f, 0.03f, frameDepth), m_CabinetWood, 1.6f, true, cab);
            BoxPart("Frame Left", new Vector3(-half - 0.015f, 0f, fz), new Vector3(0.03f, half * 2f, frameDepth), m_CabinetWood, 1.6f, true, cab);
            BoxPart("Frame Right", new Vector3(half + 0.015f, 0f, fz), new Vector3(0.03f, half * 2f, frameDepth), m_CabinetWood, 1.6f, true, cab);

            m_ChalkLeftTex = TextureFactory.Create(MaterialTextures.Chalkboard(512, 1024, new[] { "DART", "FORGE" }, 1), "Chalk_L", true, TextureWrapMode.Clamp);
            m_ChalkRightTex = TextureFactory.Create(MaterialTextures.Chalkboard(512, 1024, new[] { "GAME ON" }, 2), "Chalk_R", true, TextureWrapMode.Clamp);
            m_ChalkLeft = MaterialFactory.Lit("Chalkboard L", Color.white, 0f, 0.08f, m_ChalkLeftTex);
            m_ChalkRight = MaterialFactory.Lit("Chalkboard R", Color.white, 0f, 0.08f, m_ChalkRightTex);

            float doorW = half + 0.03f;
            float doorH = half * 2f + 0.06f;
            float hingeZ = back + 0.02f - frameDepth;
            for (int side = -1; side <= 1; side += 2)
            {
                var hinge = new GameObject(side < 0 ? "Door Left" : "Door Right").transform;
                hinge.SetParent(cab, false);
                hinge.localPosition = new Vector3(side * (half + 0.03f), 0f, hingeZ);
                hinge.localRotation = Quaternion.AngleAxis(side < 0 ? 116f : -116f, Vector3.up);
                // Door slab extends from the hinge towards the centre (closed position).
                BoxPart("Slab", new Vector3(-side * doorW * 0.5f, 0f, -0.011f), new Vector3(doorW, doorH, 0.022f), m_CabinetWood, 1.6f, false, hinge);
                // Chalkboard on the inside of the door (faces +Z when closed).
                var quad = new MeshData();
                MeshBuilders.Quad(quad, Vector3.zero, Quaternion.AngleAxis(180f, Vector3.up), doorW - 0.07f, doorH - 0.1f);
                var chalk = Part("Chalkboard", quad, new[] { side < 0 ? m_ChalkLeft : m_ChalkRight }, hinge, false);
                chalk.transform.localPosition = new Vector3(-side * doorW * 0.5f, 0f, 0.0015f);
            }
        }

        void BuildBoardLamp()
        {
            var root = new GameObject("Board Lamp").transform;
            root.SetParent(transform, false);
            Vector3 lampPos = new Vector3(0f, 2.36f, -0.5f);

            var arm = new MeshData();
            MeshBuilders.Tube(arm, new List<Vector3> { new Vector3(0f, 2.46f, WallZ), new Vector3(0f, 2.46f, -0.3f), lampPos + new Vector3(0f, 0.06f, 0.02f) }, 0.009f, 12, 0, 20f);
            m_SpotObjects.Add(Part("Arm", arm, new[] { m_BlackMetal }, root));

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
            var shadeGo = Part("Shade", shade, new[] { m_BlackMetal }, root, false);
            Vector3 target = new Vector3(0f, BoardGeometry.CenterHeight - 0.03f, 0f);
            Quaternion aim = Quaternion.LookRotation(lampPos - target, Vector3.up);
            shadeGo.transform.SetPositionAndRotation(lampPos, aim);
            m_SpotObjects.Add(shadeGo);

            var bulb = new MeshData();
            MeshBuilders.Disc(bulb, -0.12f, 0f, 0.1f, false, 32, 0);
            var bulbGo = Part("Glow", bulb, new[] { MaterialFactory.Emissive("Lamp Glow", Color.white, new Color(6f, 5.2f, 4.4f)) }, root, false);
            bulbGo.transform.SetPositionAndRotation(lampPos, aim);
            m_SpotObjects.Add(bulbGo);

            var lightGo = new GameObject("Board Spot");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.SetPositionAndRotation(lampPos + (target - lampPos).normalized * 0.12f, Quaternion.LookRotation(target - lampPos));
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Spot;
            // Neutral white like a tournament light (the warm 4300 K made the board look orange).
            light.color = Mathf.CorrelatedColorTemperatureToRGB(5200f);
            light.intensity = 5f;
            light.range = 5f;
            light.spotAngle = 72f;
            light.innerSpotAngle = 38f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.92f;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.15f;
            light.shadowNearPlane = 0.1f;
            var data = light.GetUniversalAdditionalLightData();
            data.usePipelineSettings = false;
            data.additionalLightsShadowResolutionTier = 2;
            m_SpotLights.Add(light);
            m_SpotObjects.Add(lightGo);
        }

        void BuildLedRing()
        {
            var root = new GameObject("LED Ring").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, BoardGeometry.CenterHeight, 0f);

            var ring = new MeshData();
            MeshBuilders.Torus(ring, 0.3f, 0.014f, -0.05f, 160, 12);
            var ringGo = Part("Ring Housing", ring, new[] { m_BlackMetal }, root);
            m_RingObjects.Add(ringGo);
            var strip = new MeshData();
            MeshBuilders.Torus(strip, 0.3f, 0.009f, -0.058f, 160, 10);
            var stripGo = Part("Ring LEDs", strip, new[] { MaterialFactory.Emissive("LED", Color.white, new Color(5f, 5f, 5.4f)) }, root, false);
            m_RingObjects.Add(stripGo);

            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f, -0.07f);
                var go = new GameObject("Ring Light " + i);
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0f, 0.02f) - pos);
                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = Mathf.CorrelatedColorTemperatureToRGB(5600f);
                light.intensity = 1.6f;
                light.range = 1.2f;
                light.spotAngle = 120f;
                light.innerSpotAngle = 80f;
                light.shadows = i == 1 ? LightShadows.Soft : LightShadows.None;
                light.shadowStrength = 0.5f;
                m_RingLights.Add(light);
                m_RingObjects.Add(go);
            }
        }

        void BuildPendants()
        {
            Vector3[] positions = { new Vector3(-0.9f, 2.25f, -2.4f), new Vector3(1.3f, 2.2f, -2.3f), new Vector3(0.2f, 2.3f, -4.3f) };
            var shadeMat = MaterialFactory.Lit("Pendant Shade", new Color(0.55f, 0.08f, 0.06f), 0.3f, 0.5f);
            foreach (var p in positions)
            {
                var root = new GameObject("Pendant").transform;
                root.SetParent(transform, false);
                root.localPosition = p;
                var cord = new MeshData();
                MeshBuilders.Tube(cord, new List<Vector3> { new Vector3(0f, DartProjectile.RoomMax.y - p.y, 0f), new Vector3(0f, 0.12f, 0f) }, 0.003f, 6);
                Part("Cord", cord, new[] { m_BlackMetal }, root, false);
                var shade = new MeshData();
                var profile = new List<ProfilePoint>
                {
                    new ProfilePoint(0.12f, 0.02f, 0.3f, 1f, 0f),
                    new ProfilePoint(0.05f, 0.12f, 0.6f, 1f, 1f),
                    new ProfilePoint(0f, 0.2f, 0.4f, 1f, 1f),
                    new ProfilePoint(0f, 0.2f, -0.4f, -1f, 0f, 0, true),
                    new ProfilePoint(0.05f, 0.12f, -0.6f, -1f, 1f),
                    new ProfilePoint(0.12f, 0.02f, -0.3f, -1f, 1f),
                };
                MeshBuilders.Lathe(shade, profile, 40);
                var shadeGo = Part("Shade", shade, new[] { shadeMat }, root, false);
                shadeGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var bulb = new MeshData();
                MeshBuilders.Sphere(bulb, Vector3.zero, 0.035f, 16, 8);
                var bulbGo = Part("Bulb", bulb, new[] { MaterialFactory.Emissive("Bulb", new Color(1f, 0.9f, 0.7f), new Color(8f, 5.6f, 3f)) }, root, false);
                bulbGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);

                var lightGo = new GameObject("Pendant Light");
                lightGo.transform.SetParent(root, false);
                lightGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Mathf.CorrelatedColorTemperatureToRGB(3000f);
                light.intensity = 1.0f;
                light.range = 4.5f;
                light.shadows = LightShadows.None;
                m_RoomLights.Add(light);
            }
        }

        void BuildNeonSign()
        {
            var root = new GameObject("Neon Sign").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(DartProjectile.RoomMin.x + 0.04f, 1.95f, -1.6f);
            root.localRotation = Quaternion.AngleAxis(90f, Vector3.up); // faces +X into the room

            var strokes = StrokeFont.Layout("DARTFORGE", 0.22f);
            var bounds = StrokeFont.Bounds(strokes);
            float cap = 0.15f;
            var tubes = new MeshData();
            foreach (var s in strokes)
            {
                var pts = new List<Vector3>();
                foreach (var p in s)
                {
                    Vector2 q = (p - bounds.center) * cap;
                    // Mirror X because the sign faces the room from the left wall.
                    pts.Add(new Vector3(-q.x, q.y, 0f));
                }
                MeshBuilders.Tube(tubes, pts, 0.0052f, 10, 0, 35f);
            }
            // DARTFORGE red (#ff3b3b) like the accent light on the website.
            var neon = MaterialFactory.Emissive("Neon", new Color(1f, 0.32f, 0.3f), new Color(9.5f, 1.3f, 1.2f));
            Part("Tubes", tubes, new[] { neon }, root, false).transform.localPosition = new Vector3(0f, 0f, 0.025f);
            var back = new MeshData();
            MeshBuilders.Box(back, Vector3.zero, new Vector3(bounds.width * cap + 0.12f, cap + 0.12f, 0.012f), Quaternion.identity, 1f);
            Part("Backplate", back, new[] { MaterialFactory.Transparent("Acrylic", new Color(0.6f, 0.6f, 0.65f, 0.12f), 0.9f) }, root, false);

            var lightGo = new GameObject("Neon Light");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -0.25f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            // Only a soft red glow on the side wall. With a bigger range the red reached the board and coloured
            // the whole cabinet.
            light.color = new Color(1f, 0.23f, 0.23f);
            light.intensity = 0.45f;
            light.range = 1.3f;
            light.shadows = LightShadows.None;
            m_RoomLights.Add(light);
        }

        void BuildTable()
        {
            var root = new GameObject("Bar Table").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(1.3f, 0f, -2.35f);

            var top = new MeshData();
            var profile = new List<ProfilePoint>
            {
                new ProfilePoint(0f, 0.001f, -1f, 0f, 0f),
                new ProfilePoint(0f, 0.34f, -1f, 0f, 1f),
                new ProfilePoint(0f, 0.35f, -0.5f, 1f, 0f, 0, true),
                new ProfilePoint(0.035f, 0.35f, 0.5f, 1f, 1f),
                new ProfilePoint(0.035f, 0.34f, 1f, 0f, 0f, 0, true),
                new ProfilePoint(0.035f, 0.001f, 1f, 0f, 1f),
            };
            MeshBuilders.Lathe(top, profile, 64, 1, 1.4f);
            var topGo = Part("Top", top, new[] { m_Walnut }, root);
            topGo.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            topGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var col = topGo.AddComponent<BoxCollider>();
            col.size = new Vector3(0.7f, 0.7f, 0.035f);
            col.center = new Vector3(0f, 0f, 0.0175f);

            var pole = new MeshData();
            MeshBuilders.Tube(pole, new List<Vector3> { new Vector3(0f, 0.02f, 0f), new Vector3(0f, 1.045f, 0f) }, 0.035f, 20);
            Part("Pole", pole, new[] { m_BlackMetal }, root);
            var foot = new MeshData();
            MeshBuilders.Disc(foot, 0f, 0f, 0.26f, false, 48, 0);
            var footGo = Part("Foot", foot, new[] { m_BlackMetal }, root);
            footGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            footGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);

            BuildBeer(root, new Vector3(0.12f, 1.08f + 0.035f, -0.08f));
        }

        void BuildBeer(Transform parent, Vector3 basePos)
        {
            var glassRoot = new GameObject("Beer").transform;
            glassRoot.SetParent(parent, false);
            glassRoot.localPosition = basePos;
            glassRoot.localRotation = Quaternion.Euler(-90f, 0f, 0f); // lathe axis Z -> up

            var coaster = new MeshData();
            MeshBuilders.Disc(coaster, 0.0005f, 0f, 0.05f, true, 40, 0);
            Part("Coaster", coaster, new[] { MaterialFactory.Lit("Coaster", new Color(0.85f, 0.8f, 0.7f), 0f, 0.1f) }, glassRoot, false);

            // Pint glass: slightly conical.
            var glass = new MeshData();
            var gp = new List<ProfilePoint>();
            gp.Add(new ProfilePoint(0.002f, 0.001f, -1f, 0f, 0f));
            gp.Add(new ProfilePoint(0.002f, 0.03f, -1f, 0f, 0f));
            gp.Add(new ProfilePoint(0.002f, 0.031f, -0.2f, 1f, 0f, 0, true));
            gp.Add(new ProfilePoint(0.15f, 0.041f, -0.07f, 1f, 1f));
            gp.Add(new ProfilePoint(0.155f, 0.0415f, 1f, 0.2f, 1f));
            MeshBuilders.Lathe(glass, gp, 48);
            Part("Glass", glass, new[] { MaterialFactory.Transparent("Glass", new Color(0.85f, 0.9f, 0.92f, 0.16f), 0.97f) }, glassRoot, false).transform.localPosition = new Vector3(0f, 0f, 0.0005f);

            var beer = new MeshData();
            var bp = new List<ProfilePoint>
            {
                new ProfilePoint(0.006f, 0.001f, -1f, 0f, 0f),
                new ProfilePoint(0.006f, 0.029f, -1f, 0f, 0f),
                new ProfilePoint(0.006f, 0.0295f, -0.1f, 1f, 0f, 0, true),
                new ProfilePoint(0.118f, 0.0385f, -0.07f, 1f, 1f),
            };
            MeshBuilders.Lathe(beer, bp, 40);
            MeshBuilders.Disc(beer, 0.118f, 0f, 0.0385f, true, 40, 0);
            Part("Beer", beer, new[] { MaterialFactory.Transparent("Lager", new Color(0.95f, 0.62f, 0.12f, 0.72f), 0.9f) }, glassRoot, false);

            var foam = new MeshData();
            var fp = new List<ProfilePoint>
            {
                new ProfilePoint(0.118f, 0.0386f, -0.07f, 1f, 0f),
                new ProfilePoint(0.14f, 0.0405f, 0.2f, 1f, 0.5f),
                new ProfilePoint(0.143f, 0.03f, 1f, 0.2f, 0.7f),
                new ProfilePoint(0.144f, 0.001f, 1f, 0f, 1f),
            };
            MeshBuilders.Lathe(foam, fp, 40);
            Part("Foam", foam, new[] { MaterialFactory.Lit("Foam", new Color(0.95f, 0.93f, 0.86f), 0f, 0.25f) }, glassRoot, false);
        }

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

        public static void SetupAmbient()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.1f, 0.1f, 0.105f);
            RenderSettings.ambientEquatorColor = new Color(0.068f, 0.066f, 0.066f);
            RenderSettings.ambientGroundColor = new Color(0.035f, 0.033f, 0.032f);
            RenderSettings.reflectionIntensity = 0.6f;
            RenderSettings.fog = false;
        }

        public void SetLighting(BoardLighting mode)
        {
            bool spot = mode == BoardLighting.Spot;
            foreach (var go in m_SpotObjects) go.SetActive(spot);
            foreach (var go in m_RingObjects) go.SetActive(!spot);
            RefreshReflections();
        }

        public void SetRoomLightsActive(bool on)
        {
            foreach (var l in m_RoomLights) l.enabled = on;
            foreach (var l in m_SpotLights) l.enabled = on;
            foreach (var l in m_RingLights) l.enabled = on;
        }

        /// <summary>Writes new chalk texts on both cabinet doors (generated in the background).</summary>
        public void WriteChalkboards(IList<string> left, IList<string> right)
        {
            var l = new List<string>(left);
            var r = new List<string>(right);
            int seed = Random.Range(0, 10000);
            m_ChalkTask = Task.Run(() => new[]
            {
                MaterialTextures.Chalkboard(512, 1024, l, seed),
                MaterialTextures.Chalkboard(512, 1024, r, seed + 1)
            });
        }

        void Update()
        {
            if (m_ChalkTask == null || !m_ChalkTask.IsCompleted) return;
            if (!m_ChalkTask.IsFaulted)
            {
                var result = m_ChalkTask.Result;
                ReplaceTexture(ref m_ChalkLeftTex, m_ChalkLeft, result[0], "Chalk_L");
                ReplaceTexture(ref m_ChalkRightTex, m_ChalkRight, result[1], "Chalk_R");
            }
            m_ChalkTask = null;
        }

        static void ReplaceTexture(ref Texture2D tex, Material mat, TextureData data, string name)
        {
            var old = tex;
            tex = TextureFactory.Create(data, name, true, TextureWrapMode.Clamp);
            MaterialFactory.SetTexture(mat, tex);
            if (old != null) Destroy(old);
        }
    }
}
