using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DartGame
{
    /// <summary>The four venues ("Kulissen"). Textures come from <see cref="PrepareTextures"/> (worker thread).</summary>
    public partial class RoomBuilder
    {
        static float RoomW => DartProjectile.RoomMax.x - DartProjectile.RoomMin.x;
        static float RoomH => DartProjectile.RoomMax.y;
        static float RoomDepth => WallZ - DartProjectile.RoomMin.z;
        static float RoomCz => (WallZ + DartProjectile.RoomMin.z) * 0.5f;

        static Dictionary<string, TextureData> PrepareTextures(Venue venue, List<string> left, List<string> right, int seed)
        {
            var t = new Dictionary<string, TextureData>();
            void Plaster(string key, int size, Color c, int s)
            {
                MaterialTextures.Plaster(size, c, s, out var a, out var n);
                t[key] = a;
                t[key + "_n"] = n;
            }
            bool led = venue == Venue.Arena;
            t["display0"] = DisplayTexture(led, left, seed);
            t["display1"] = DisplayTexture(led, right, seed + 1);
            switch (venue)
            {
                case Venue.Arena:
                    Plaster("wall", 256, new Color(0.03f, 0.03f, 0.036f), 41);
                    break;
                case Venue.Basement:
                {
                    VenueTextures.Brick(1024, 8, out var b, out var bn);
                    t["brick"] = b;
                    t["brick_n"] = bn;
                    Plaster("wall", 512, new Color(0.58f, 0.58f, 0.56f), 13);
                    VenueTextures.Concrete(1024, 0.42f, 4, out var c, out var cn);
                    t["floor"] = c;
                    t["floor_n"] = cn;
                    VenueTextures.Concrete(512, 0.5f, 6, out var cc, out var ccn);
                    t["ceiling"] = cc;
                    t["ceiling_n"] = ccn;
                    t["plywood"] = VenueTextures.Plywood(1024, 3);
                    t["walnut"] = MaterialTextures.Walnut(256, 4);
                    break;
                }
                case Venue.LivingRoom:
                {
                    t["wallpaper"] = VenueTextures.Wallpaper(512, 2);
                    MaterialTextures.WoodFloor(1024, 27, out var f, out var fn);
                    t["floor"] = f;
                    t["floor_n"] = fn;
                    Plaster("ceiling", 256, new Color(0.78f, 0.77f, 0.74f), 12);
                    t["walnut"] = MaterialTextures.Walnut(512, 9);
                    t["rug"] = VenueTextures.Rug(512, 768, 5);
                    t["art0"] = VenueTextures.Painting(256, 320, 11);
                    t["art1"] = VenueTextures.Painting(320, 256, 23);
                    break;
                }
                default:
                {
                    Plaster("wall", 512, new Color(0.1f, 0.1f, 0.108f), 11);
                    Plaster("ceiling", 256, new Color(0.13f, 0.13f, 0.13f), 12);
                    MaterialTextures.WoodFloor(1024, 21, out var f, out var fn);
                    t["floor"] = f;
                    t["floor_n"] = fn;
                    t["walnut"] = MaterialTextures.Walnut(512, 5);
                    t["poster"] = VenueTextures.Poster(360, 512, 7);
                    break;
                }
            }
            return t;
        }

        void BuildVenue(Venue venue, Dictionary<string, TextureData> t)
        {
            switch (venue)
            {
                case Venue.Arena: BuildArena(t); break;
                case Venue.Basement: BuildBasement(t); break;
                case Venue.LivingRoom: BuildLivingRoom(t); break;
                default: BuildBar(t); break;
            }
        }

        Material LitTex(string name, Dictionary<string, TextureData> t, string key, float smoothness, float normalScale = 0.7f, Color? tint = null)
        {
            var albedo = Tex(t[key], name);
            Texture2D normal = t.TryGetValue(key + "_n", out var n) ? Tex(n, name + "_N") : null;
            return Track(MaterialFactory.Lit(name, tint ?? Color.white, 0f, smoothness, albedo, normal, normalScale));
        }

        Transform Group(string name, Vector3 localPos, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Parent(null), false);
            go.transform.localPosition = localPos;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            return go.transform;
        }

        // ===== Shared venue parts ==============================================================================

        void BuildShell(Material boardWall, float boardWallUv, Material walls, float wallUv, Material floor, float floorUv, Material ceiling, float ceilingUv, Material skirting)
        {
            var shell = Group("Shell", Vector3.zero);
            float w = RoomW + 0.2f, d = RoomDepth + 0.2f, h = RoomH, cz = RoomCz;
            BoxPart("Floor", new Vector3(0f, -0.05f, cz), new Vector3(w, 0.1f, d), floor, floorUv, true, shell);
            BoxPart("Ceiling", new Vector3(0f, h + 0.05f, cz), new Vector3(w, 0.1f, d), ceiling, ceilingUv, false, shell);
            BoxPart("Wall Board", new Vector3(0f, h * 0.5f, WallZ + 0.05f), new Vector3(w, h, 0.1f), boardWall, boardWallUv, true, shell);
            BoxPart("Wall Back", new Vector3(0f, h * 0.5f, DartProjectile.RoomMin.z - 0.05f), new Vector3(w, h, 0.1f), walls, wallUv, true, shell);
            BoxPart("Wall Left", new Vector3(DartProjectile.RoomMin.x - 0.05f, h * 0.5f, cz), new Vector3(0.1f, h, d), walls, wallUv, true, shell);
            BoxPart("Wall Right", new Vector3(DartProjectile.RoomMax.x + 0.05f, h * 0.5f, cz), new Vector3(0.1f, h, d), walls, wallUv, true, shell);
            if (skirting == null) return;
            BoxPart("Skirting Board", new Vector3(0f, 0.06f, WallZ - 0.008f), new Vector3(w - 0.2f, 0.12f, 0.016f), skirting, 2f, false, shell);
            BoxPart("Skirting Left", new Vector3(DartProjectile.RoomMin.x + 0.008f, 0.06f, cz), new Vector3(0.016f, 0.12f, d - 0.2f), skirting, 2f, false, shell);
            BoxPart("Skirting Right", new Vector3(DartProjectile.RoomMax.x - 0.008f, 0.06f, cz), new Vector3(0.016f, 0.12f, d - 0.2f), skirting, 2f, false, shell);
        }

        /// <summary>Wooden panelling on the lower part of the walls with a rail on top.</summary>
        void BuildWainscot(Material panel, Material rail, float height)
        {
            var root = Group("Wainscot", Vector3.zero);
            float w = RoomW - 0.04f, d = RoomDepth - 0.04f, cz = RoomCz;
            BoxPart("Panel Board", new Vector3(0f, height * 0.5f, WallZ - 0.009f), new Vector3(w, height, 0.018f), panel, 1f, false, root);
            BoxPart("Panel Back", new Vector3(0f, height * 0.5f, DartProjectile.RoomMin.z + 0.009f), new Vector3(w, height, 0.018f), panel, 1f, false, root);
            BoxPart("Panel Left", new Vector3(DartProjectile.RoomMin.x + 0.009f, height * 0.5f, cz), new Vector3(0.018f, height, d), panel, 1f, false, root);
            BoxPart("Panel Right", new Vector3(DartProjectile.RoomMax.x - 0.009f, height * 0.5f, cz), new Vector3(0.018f, height, d), panel, 1f, false, root);
            BoxPart("Rail Board", new Vector3(0f, height + 0.015f, WallZ - 0.02f), new Vector3(w, 0.03f, 0.04f), rail, 2f, false, root);
            BoxPart("Rail Back", new Vector3(0f, height + 0.015f, DartProjectile.RoomMin.z + 0.02f), new Vector3(w, 0.03f, 0.04f), rail, 2f, false, root);
            BoxPart("Rail Left", new Vector3(DartProjectile.RoomMin.x + 0.02f, height + 0.015f, cz), new Vector3(0.04f, 0.03f, d), rail, 2f, false, root);
            BoxPart("Rail Right", new Vector3(DartProjectile.RoomMax.x - 0.02f, height + 0.015f, cz), new Vector3(0.04f, 0.03f, d), rail, 2f, false, root);
            // Vertical battens every 45 cm make it read as panelling.
            for (float x = -RoomW * 0.5f + 0.25f; x < RoomW * 0.5f - 0.1f; x += 0.45f)
                BoxPart("Batten", new Vector3(x, height * 0.5f, WallZ - 0.022f), new Vector3(0.04f, height - 0.02f, 0.01f), rail, 2f, false, root);
        }

        /// <summary>Dart cabinet with open doors; chalkboards on the inside of the doors are the scoreboards.</summary>
        void BuildCabinet(Material wood, Material felt, Dictionary<string, TextureData> t)
        {
            var cab = Group("Cabinet", BoardCenter);
            float back = CabinetBackZ;
            float frameDepth = 0.12f;
            float half = CabinetHalf;
            BoxPart("Back Panel", new Vector3(0f, 0f, back + 0.01f), new Vector3(half * 2f, half * 2f, 0.02f), felt, 1.6f, true, cab);
            float fz = back + 0.02f - frameDepth * 0.5f;
            BoxPart("Frame Top", new Vector3(0f, half + 0.015f, fz), new Vector3(half * 2f + 0.06f, 0.03f, frameDepth), wood, 1.6f, true, cab);
            BoxPart("Frame Bottom", new Vector3(0f, -half - 0.015f, fz), new Vector3(half * 2f + 0.06f, 0.03f, frameDepth), wood, 1.6f, true, cab);
            BoxPart("Frame Left", new Vector3(-half - 0.015f, 0f, fz), new Vector3(0.03f, half * 2f, frameDepth), wood, 1.6f, true, cab);
            BoxPart("Frame Right", new Vector3(half + 0.015f, 0f, fz), new Vector3(0.03f, half * 2f, frameDepth), wood, 1.6f, true, cab);

            float doorW = half + 0.03f;
            float doorH = half * 2f + 0.06f;
            float hingeZ = back + 0.02f - frameDepth;
            for (int side = -1; side <= 1; side += 2)
            {
                var hinge = new GameObject(side < 0 ? "Door Left" : "Door Right").transform;
                hinge.SetParent(cab, false);
                hinge.localPosition = new Vector3(side * (half + 0.03f), 0f, hingeZ);
                hinge.localRotation = Quaternion.AngleAxis(side < 0 ? 116f : -116f, Vector3.up);
                BoxPart("Slab", new Vector3(-side * doorW * 0.5f, 0f, -0.011f), new Vector3(doorW, doorH, 0.022f), wood, 1.6f, false, hinge);
                // Chalkboard on the inside of the door (faces +Z when closed).
                AddDisplay(t[side < 0 ? "display0" : "display1"], false, hinge, new Vector3(-side * doorW * 0.5f, 0f, 0.0015f), Quaternion.AngleAxis(180f, Vector3.up), doorW - 0.07f, doorH - 0.1f);
            }
        }

        /// <summary>Framed picture on the board wall (faces the room).</summary>
        void Picture(string name, Vector3 center, float w, float h, Texture2D image, Material frame, float depth = 0.025f)
        {
            var root = Group(name, center);
            BoxPart("Frame", new Vector3(0f, 0f, -depth * 0.5f), new Vector3(w + 0.05f, h + 0.05f, depth), frame, 2f, false, root);
            QuadPart("Image", new Vector3(0f, 0f, -depth - 0.001f), Quaternion.identity, w, h, Track(MaterialFactory.Lit(name, Color.white, 0f, 0.25f, image)), root);
        }

        /// <summary>Bottle (lathe around local Z, standing on z = 0).</summary>
        static MeshData Bottle(float height, float radius)
        {
            var m = new MeshData();
            var p = new List<Vector2>
            {
                new Vector2(0.001f, 0.001f), new Vector2(0.004f, radius), new Vector2(height * 0.6f, radius), new Vector2(height * 0.72f, radius * 0.75f),
                new Vector2(height * 0.8f, radius * 0.38f), new Vector2(height * 0.97f, radius * 0.34f), new Vector2(height, radius * 0.4f), new Vector2(height + 0.001f, 0.001f)
            };
            MeshBuilders.Lathe(m, MeshBuilders.SmoothProfile(p, 4f), 20);
            return m;
        }

        // ===== Dart-Bar ========================================================================================

        void BuildBar(Dictionary<string, TextureData> t)
        {
            var plaster = LitTex("Wall", t, "wall", 0.12f);
            var ceiling = LitTex("Ceiling", t, "ceiling", 0.05f, 0.5f);
            var floor = LitTex("Floor", t, "floor", 0.42f, 0.8f);
            var walnutTex = Tex(t["walnut"], "Walnut");
            var walnut = Track(MaterialFactory.Lit("Walnut", Color.white, 0f, 0.5f, walnutTex));
            BuildShell(plaster, 1f, plaster, 1f, floor, 0.5f, ceiling, 1f, walnut);
            // Dark wood panelling below the dado rail gives the bar a warm base.
            var panel = Track(MaterialFactory.Lit("Bar Panel", new Color(0.42f, 0.36f, 0.33f), 0f, 0.38f, walnutTex));
            BuildWainscot(panel, walnut, 1.02f);

            // Cabinet in black stained wood with a black felt back panel: calm, the board is the star.
            var cabinetWood = Track(MaterialFactory.Lit("Cabinet Wood", new Color(0.2f, 0.19f, 0.185f), 0f, 0.42f, walnutTex));
            var felt = Track(MaterialFactory.Lit("Cabinet Felt", new Color(0.022f, 0.022f, 0.024f), 0f, 0.05f));
            BuildCabinet(cabinetWood, felt, t);

            Picture("Poster", new Vector3(1.28f, 1.76f, WallZ), 0.42f, 0.6f, Tex(t["poster"], "Poster", TextureWrapMode.Clamp), m_BlackMetal, 0.02f);

            BuildPendants();
            BuildNeonSign();
            BuildTable(walnut);
            BuildBottleShelf(walnut);

            RoomLight("Bar Fill", null, new Vector3(0f, 2.5f, -3.6f), LightType.Point, Kelvin(3200f), 0.35f, 5f);
            SetAmbient(new Color(0.1f, 0.1f, 0.105f), new Color(0.068f, 0.066f, 0.066f), new Color(0.035f, 0.033f, 0.032f), 0.6f);
        }

        void BuildPendants()
        {
            Vector3[] positions = { new Vector3(-0.9f, 2.25f, -2.4f), new Vector3(1.3f, 2.2f, -2.3f), new Vector3(0.2f, 2.3f, -4.3f) };
            var shadeMat = Track(MaterialFactory.Lit("Pendant Shade", new Color(0.55f, 0.08f, 0.06f), 0.3f, 0.5f));
            var bulbMat = Track(MaterialFactory.Emissive("Bulb", new Color(1f, 0.9f, 0.7f), new Color(8f, 5.6f, 3f)));
            foreach (var p in positions)
            {
                var root = Group("Pendant", p);
                var cord = new MeshData();
                MeshBuilders.Tube(cord, new List<Vector3> { new Vector3(0f, RoomH - p.y, 0f), new Vector3(0f, 0.12f, 0f) }, 0.003f, 6);
                Part("Cord", cord, m_BlackMetal, root, false);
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
                Part("Shade", shade, shadeMat, root, false).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var bulb = new MeshData();
                MeshBuilders.Sphere(bulb, Vector3.zero, 0.035f, 16, 8);
                Part("Bulb", bulb, bulbMat, root, false).transform.localPosition = new Vector3(0f, 0.02f, 0f);
                RoomLight("Pendant Light", root, new Vector3(0f, -0.02f, 0f), LightType.Point, Kelvin(3000f), 1.0f, 4.5f);
            }
        }

        void BuildNeonSign()
        {
            var root = Group("Neon Sign", new Vector3(DartProjectile.RoomMin.x + 0.04f, 1.95f, -1.6f), Quaternion.AngleAxis(90f, Vector3.up));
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
            var neon = Track(MaterialFactory.Emissive("Neon", new Color(1f, 0.32f, 0.3f), new Color(9.5f, 1.3f, 1.2f)));
            Part("Tubes", tubes, neon, root, false).transform.localPosition = new Vector3(0f, 0f, 0.025f);
            var back = new MeshData();
            MeshBuilders.Box(back, Vector3.zero, new Vector3(bounds.width * cap + 0.12f, cap + 0.12f, 0.012f), Quaternion.identity, 1f);
            Part("Backplate", back, Track(MaterialFactory.Transparent("Acrylic", new Color(0.6f, 0.6f, 0.65f, 0.12f), 0.9f)), root, false);
            // Only a soft red glow on the side wall: with a bigger range the red reached the board.
            RoomLight("Neon Light", root, new Vector3(0f, 0f, -0.25f), LightType.Point, new Color(1f, 0.23f, 0.23f), 0.45f, 1.3f);
        }

        void BuildTable(Material walnut)
        {
            var root = Group("Bar Table", new Vector3(1.3f, 0f, -2.35f));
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
            var topGo = Part("Top", top, walnut, root);
            topGo.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            topGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var col = topGo.AddComponent<BoxCollider>();
            col.size = new Vector3(0.7f, 0.7f, 0.035f);
            col.center = new Vector3(0f, 0f, 0.0175f);

            var pole = new MeshData();
            MeshBuilders.Tube(pole, new List<Vector3> { new Vector3(0f, 0.02f, 0f), new Vector3(0f, 1.045f, 0f) }, 0.035f, 20);
            Part("Pole", pole, m_BlackMetal, root);
            var foot = new MeshData();
            MeshBuilders.Disc(foot, 0f, 0f, 0.26f, false, 48, 0);
            var footGo = Part("Foot", foot, m_BlackMetal, root);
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
            Part("Coaster", coaster, Track(MaterialFactory.Lit("Coaster", new Color(0.85f, 0.8f, 0.7f), 0f, 0.1f)), glassRoot, false);

            var glass = new MeshData();
            var gp = new List<ProfilePoint>
            {
                new ProfilePoint(0.002f, 0.001f, -1f, 0f, 0f),
                new ProfilePoint(0.002f, 0.03f, -1f, 0f, 0f),
                new ProfilePoint(0.002f, 0.031f, -0.2f, 1f, 0f, 0, true),
                new ProfilePoint(0.15f, 0.041f, -0.07f, 1f, 1f),
                new ProfilePoint(0.155f, 0.0415f, 1f, 0.2f, 1f),
            };
            MeshBuilders.Lathe(glass, gp, 48);
            Part("Glass", glass, Track(MaterialFactory.Transparent("Glass", new Color(0.85f, 0.9f, 0.92f, 0.16f), 0.97f)), glassRoot, false).transform.localPosition = new Vector3(0f, 0f, 0.0005f);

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
            Part("Beer", beer, Track(MaterialFactory.Transparent("Lager", new Color(0.95f, 0.62f, 0.12f, 0.72f), 0.9f)), glassRoot, false);

            var foam = new MeshData();
            var fp = new List<ProfilePoint>
            {
                new ProfilePoint(0.118f, 0.0386f, -0.07f, 1f, 0f),
                new ProfilePoint(0.14f, 0.0405f, 0.2f, 1f, 0.5f),
                new ProfilePoint(0.143f, 0.03f, 1f, 0.2f, 0.7f),
                new ProfilePoint(0.144f, 0.001f, 1f, 0f, 1f),
            };
            MeshBuilders.Lathe(foam, fp, 40);
            Part("Foam", foam, Track(MaterialFactory.Lit("Foam", new Color(0.95f, 0.93f, 0.86f), 0f, 0.25f)), glassRoot, false);
        }

        /// <summary>Two wooden shelves with bottles on the right wall, warm LED strip underneath.</summary>
        void BuildBottleShelf(Material wood)
        {
            var root = Group("Bottle Shelf", new Vector3(DartProjectile.RoomMax.x, 0f, -1.15f));
            Color[] glass = { new Color(0.12f, 0.35f, 0.14f, 0.75f), new Color(0.4f, 0.2f, 0.06f, 0.75f), new Color(0.75f, 0.78f, 0.8f, 0.35f), new Color(0.55f, 0.08f, 0.06f, 0.7f) };
            var glassMats = new Material[glass.Length];
            for (int i = 0; i < glass.Length; i++) glassMats[i] = Track(MaterialFactory.Transparent("Bottle", glass[i], 0.92f));
            var ledMat = Track(MaterialFactory.Emissive("Shelf LED", new Color(1f, 0.8f, 0.5f), new Color(3f, 2f, 1f)));
            var rng = new Rng(17);
            float[] heights = { 1.42f, 1.8f };
            foreach (float y in heights)
            {
                BoxPart("Shelf", new Vector3(-0.11f, y, 0f), new Vector3(0.2f, 0.03f, 1.1f), wood, 2f, false, root);
                BoxPart("LED", new Vector3(-0.17f, y - 0.018f, 0f), new Vector3(0.012f, 0.005f, 1.04f), ledMat, 1f, false, root, false);
                for (float z = -0.48f; z <= 0.48f; z += 0.1f + rng.Range(0f, 0.04f))
                {
                    float h = rng.Range(0.24f, 0.32f);
                    var b = Part("Bottle", Bottle(h, rng.Range(0.032f, 0.04f)), glassMats[rng.Range(0, glassMats.Length)], root, false);
                    b.transform.localPosition = new Vector3(-0.1f + rng.Range(-0.03f, 0.03f), y + 0.015f, z);
                    b.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }
                RoomLight("Shelf Glow", root, new Vector3(-0.25f, y - 0.06f, 0f), LightType.Point, Kelvin(2700f), 0.25f, 1.1f);
            }
        }

        // ===== Turnier-Bühne ===================================================================================

        void BuildArena(Dictionary<string, TextureData> t)
        {
            var fabric = LitTex("Stage Fabric", t, "wall", 0.04f, 0.4f);
            var floor = Track(MaterialFactory.Lit("Stage Floor", new Color(0.018f, 0.018f, 0.022f), 0f, 0.86f));
            var ceiling = Track(MaterialFactory.Lit("Stage Ceiling", new Color(0.01f, 0.01f, 0.012f), 0f, 0.05f));
            BuildShell(fabric, 1f, fabric, 1f, floor, 0.5f, ceiling, 1f, null);

            // Glossy black stage wall behind the board, framed by red LED strips.
            var gloss = Track(MaterialFactory.Lit("Stage Panel", new Color(0.014f, 0.014f, 0.017f), 0.2f, 0.72f));
            float panelDepth = WallZ - CabinetBackZ;
            BoxPart("Stage Panel", new Vector3(0f, RoomH * 0.5f, CabinetBackZ + panelDepth * 0.5f), new Vector3(1.5f, RoomH, panelDepth), gloss, 1f, false);
            var red = Track(MaterialFactory.Emissive("LED Red", new Color(1f, 0.25f, 0.25f), new Color(6f, 0.7f, 0.7f)));
            for (int side = -1; side <= 1; side += 2)
            {
                BoxPart("LED Edge", new Vector3(side * 0.75f, RoomH * 0.5f, CabinetBackZ - 0.004f), new Vector3(0.016f, RoomH, 0.008f), red, 1f, false, null, false);
                RoomLight("LED Glow", null, new Vector3(side * 0.75f, 1.2f, -0.05f), LightType.Point, new Color(1f, 0.2f, 0.2f), 0.22f, 0.45f);
            }
            BoxPart("LED Bar", new Vector3(0f, 2.31f, CabinetBackZ - 0.004f), new Vector3(1.2f, 0.012f, 0.008f), red, 1f, false, null, false);

            // DARTFORGE logo above the board (glowing tubes like a stage sign).
            var logo = Group("Stage Logo", new Vector3(0f, 2.45f, CabinetBackZ - 0.012f));
            var strokes = StrokeFont.Layout("DARTFORGE", 0.22f);
            var bounds = StrokeFont.Bounds(strokes);
            const float cap = 0.085f;
            var tubes = new MeshData();
            foreach (var s in strokes)
            {
                var pts = new List<Vector3>();
                foreach (var p in s)
                {
                    Vector2 q = (p - bounds.center) * cap;
                    pts.Add(new Vector3(q.x, q.y, 0f));
                }
                MeshBuilders.Tube(tubes, pts, 0.0034f, 8, 0, 35f);
            }
            Part("Logo", tubes, Track(MaterialFactory.Emissive("Logo", Color.white, new Color(2.6f, 2.5f, 2.3f))), logo, false);

            // LED scoreboards left and right of the stage wall.
            for (int side = -1; side <= 1; side += 2)
            {
                var screen = Group(side < 0 ? "Screen Left" : "Screen Right", new Vector3(side * 1.08f, 1.74f, WallZ - 0.08f), Quaternion.AngleAxis(side * 10f, Vector3.up));
                BoxPart("Screen Frame", new Vector3(0f, 0f, 0.012f), new Vector3(0.62f, 0.86f, 0.04f), m_BlackMetal, 1f, false, screen);
                AddDisplay(t[side < 0 ? "display0" : "display1"], true, screen, new Vector3(0f, 0f, -0.009f), Quaternion.identity, 0.56f, 0.8f);
            }

            // Coloured uplights wash the side walls (red left, blue right) – far enough from the board.
            for (int side = -1; side <= 1; side += 2)
            {
                var fixture = Group("Uplight", new Vector3(side * 1.95f, 0.05f, -0.25f));
                BoxPart("Housing", Vector3.zero, new Vector3(0.18f, 0.1f, 0.14f), m_BlackMetal, 1f, false, fixture);
                Color c = side < 0 ? new Color(1f, 0.16f, 0.16f) : new Color(0.25f, 0.4f, 1f);
                RoomLight("Wash", fixture, new Vector3(0f, 0.08f, 0f), LightType.Spot, c, 1.6f, 3.2f, new Vector3(side * 0.4f, 2.6f, 0.25f), 70f, 30f);
            }

            // Rows of small "audience" lights far behind the player (visible in reflections and wide shots).
            var dots = new MeshData();
            var rng = new Rng(5);
            for (int i = 0; i < 70; i++)
                MeshBuilders.Sphere(dots, new Vector3(rng.Range(-2.3f, 2.3f), rng.Range(0.9f, 2.4f), DartProjectile.RoomMin.z + 0.06f), rng.Range(0.006f, 0.012f), 6, 4);
            Part("Crowd Lights", dots, Track(MaterialFactory.Emissive("Crowd Light", Color.white, new Color(2.2f, 2.1f, 2.4f))), null, false);

            RoomLight("Stage Fill", null, new Vector3(0f, 2.4f, -3.2f), LightType.Point, Kelvin(6500f), 0.25f, 5f);
            SetAmbient(new Color(0.045f, 0.045f, 0.06f), new Color(0.03f, 0.03f, 0.038f), new Color(0.015f, 0.015f, 0.02f), 0.55f);
        }

        // ===== Hobbykeller =====================================================================================

        void BuildBasement(Dictionary<string, TextureData> t)
        {
            var brick = LitTex("Brick", t, "brick", 0.08f, 1f);
            var paint = LitTex("Painted Wall", t, "wall", 0.1f);
            var floor = LitTex("Concrete Floor", t, "floor", 0.3f, 0.6f);
            var ceiling = LitTex("Concrete Ceiling", t, "ceiling", 0.08f, 0.5f);
            BuildShell(brick, 1f, paint, 1f, floor, 0.5f, ceiling, 0.5f, null);

            // Plywood backboard: 18 mm, front exactly where the cabinet back would be (misses stick in it).
            var mount = Group("Backboard", BoardCenter);
            var plyEdge = Track(MaterialFactory.Lit("Plywood Edge", new Color(0.62f, 0.5f, 0.34f), 0f, 0.2f));
            BoxPart("Plywood", new Vector3(0f, 0f, CabinetBackZ + 0.009f), new Vector3(1f, 1f, 0.018f), plyEdge, 1f, true, mount);
            QuadPart("Plywood Face", new Vector3(0f, 0f, CabinetBackZ - 0.0004f), Quaternion.identity, 1f, 1f,
                Track(MaterialFactory.Lit("Plywood", Color.white, 0f, 0.18f, Tex(t["plywood"], "Plywood", TextureWrapMode.Clamp))), mount);
            var screwMat = Track(MaterialFactory.Lit("Screw", new Color(0.6f, 0.6f, 0.62f), 1f, 0.5f));
            for (int i = 0; i < 4; i++)
            {
                var screw = new MeshData();
                float sx = (i % 2 == 0 ? -1f : 1f) * 0.45f, sy = (i < 2 ? -1f : 1f) * 0.45f;
                MeshBuilders.Disc(screw, CabinetBackZ - 0.0012f, 0f, 0.006f, false, 12, 0);
                Part("Screw", screw, screwMat, mount, false).transform.localPosition = new Vector3(sx, sy, 0f);
            }

            // Two small chalkboards on the bricks as scoreboards.
            var frameWood = Track(MaterialFactory.Lit("Chalk Frame", new Color(0.55f, 0.4f, 0.25f), 0f, 0.3f, Tex(t["walnut"], "Frame Wood")));
            for (int side = -1; side <= 1; side += 2)
            {
                var board = Group("Wall Chalkboard", new Vector3(side * 0.83f, 1.72f, WallZ));
                BoxPart("Frame", new Vector3(0f, 0f, -0.01f), new Vector3(0.46f, 0.64f, 0.02f), frameWood, 2f, false, board);
                AddDisplay(t[side < 0 ? "display0" : "display1"], false, board, new Vector3(0f, 0f, -0.0205f), Quaternion.identity, 0.4f, 0.58f);
            }

            // Fluorescent tube lights on the ceiling.
            var housing = Track(MaterialFactory.Lit("Tube Housing", new Color(0.8f, 0.8f, 0.78f), 0.1f, 0.4f));
            var tubeMat = Track(MaterialFactory.Emissive("Tube", Color.white, new Color(2.4f, 2.5f, 2.6f)));
            foreach (float z in new[] { -1.05f, -3.4f })
            {
                var lamp = Group("Tube Light", new Vector3(0f, RoomH - 0.04f, z));
                BoxPart("Housing", Vector3.zero, new Vector3(1.3f, 0.05f, 0.11f), housing, 1f, false, lamp);
                var tube = new MeshData();
                MeshBuilders.Tube(tube, new List<Vector3> { new Vector3(-0.6f, -0.04f, 0f), new Vector3(0.6f, -0.04f, 0f) }, 0.014f, 12);
                Part("Tube", tube, tubeMat, lamp, false);
                RoomLight("Tube Light L", lamp, new Vector3(-0.35f, -0.1f, 0f), LightType.Point, Kelvin(4600f), 0.75f, 4.5f);
                RoomLight("Tube Light R", lamp, new Vector3(0.35f, -0.1f, 0f), LightType.Point, Kelvin(4600f), 0.75f, 4.5f);
            }

            // Pipes along the ceiling and down the corner.
            var pipeGrey = Track(MaterialFactory.Lit("Pipe", new Color(0.5f, 0.5f, 0.5f), 0.6f, 0.4f));
            var copper = Track(MaterialFactory.Lit("Copper", new Color(0.8f, 0.45f, 0.28f), 1f, 0.55f));
            var pipes = new MeshData();
            MeshBuilders.Tube(pipes, new List<Vector3> { new Vector3(-2.2f, 2.6f, 0.05f), new Vector3(-2.2f, 2.6f, DartProjectile.RoomMin.z) }, 0.045f, 16);
            MeshBuilders.Tube(pipes, new List<Vector3> { new Vector3(-2.33f, 0f, -0.12f), new Vector3(-2.33f, 2.6f, -0.12f), new Vector3(-2.2f, 2.6f, -0.12f) }, 0.03f, 14, 0, 30f);
            Part("Pipes", pipes, pipeGrey, null);
            var cp = new MeshData();
            MeshBuilders.Tube(cp, new List<Vector3> { new Vector3(-1.98f, 2.68f, 0.05f), new Vector3(-1.98f, 2.68f, DartProjectile.RoomMin.z) }, 0.014f, 10);
            Part("Copper Pipe", cp, copper, null);

            // Beer crate next to the board wall.
            var crate = Group("Beer Crate", new Vector3(1.35f, 0f, -0.35f), Quaternion.AngleAxis(14f, Vector3.up));
            BoxPart("Crate", new Vector3(0f, 0.15f, 0f), new Vector3(0.4f, 0.3f, 0.27f), Track(MaterialFactory.Lit("Crate", new Color(0.55f, 0.07f, 0.05f), 0f, 0.45f)), 1f, false, crate);
            var brown = Track(MaterialFactory.Transparent("Bottle", new Color(0.35f, 0.17f, 0.05f, 0.85f), 0.9f));
            for (int x = 0; x < 5; x++)
                for (int z = 0; z < 4; z++)
                {
                    var b = Part("Bottle", Bottle(0.25f, 0.031f), brown, crate, false);
                    b.transform.localPosition = new Vector3(-0.16f + x * 0.08f, 0.06f, -0.1f + z * 0.067f);
                    b.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }

            // Metal shelf with paint cans on the left wall.
            var rack = Group("Shelf", new Vector3(DartProjectile.RoomMin.x + 0.22f, 0f, -1.6f));
            var steel = Track(MaterialFactory.Lit("Shelf Steel", new Color(0.35f, 0.36f, 0.38f), 0.7f, 0.35f));
            for (int i = 0; i < 4; i++)
                BoxPart("Post", new Vector3((i % 2 == 0 ? -1f : 1f) * 0.18f, 0.9f, (i < 2 ? -1f : 1f) * 0.45f), new Vector3(0.03f, 1.8f, 0.03f), steel, 1f, false, rack);
            var rng = new Rng(9);
            Color[] cans = { new Color(0.8f, 0.75f, 0.2f), new Color(0.15f, 0.3f, 0.6f), new Color(0.85f, 0.85f, 0.82f), new Color(0.6f, 0.15f, 0.1f) };
            var cardboard = Track(MaterialFactory.Lit("Cardboard", new Color(0.55f, 0.42f, 0.28f), 0f, 0.15f));
            foreach (float y in new[] { 0.35f, 0.95f, 1.55f })
            {
                BoxPart("Board", new Vector3(0f, y, 0f), new Vector3(0.4f, 0.025f, 0.95f), steel, 1f, false, rack);
                for (float z = -0.38f; z < 0.4f; z += 0.22f)
                {
                    if (rng.Chance(0.45f))
                    {
                        BoxPart("Box", new Vector3(rng.Range(-0.05f, 0.05f), y + 0.1f, z), new Vector3(0.28f, 0.18f, 0.18f), cardboard, 1f, false, rack);
                        continue;
                    }
                    var can = new MeshData();
                    MeshBuilders.Lathe(can, new List<ProfilePoint> { new ProfilePoint(0f, 0.08f, 0f, 1f, 0f), new ProfilePoint(0.17f, 0.08f, 0f, 1f, 1f) }, 24);
                    MeshBuilders.Disc(can, 0.17f, 0f, 0.08f, true, 24, 0);
                    var canGo = Part("Paint Can", can, Track(MaterialFactory.Lit("Paint", cans[rng.Range(0, cans.Length)], 0.5f, 0.45f)), rack, false);
                    canGo.transform.localPosition = new Vector3(0f, y + 0.0125f, z);
                    canGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }
            }

            SetAmbient(new Color(0.12f, 0.122f, 0.125f), new Color(0.085f, 0.085f, 0.085f), new Color(0.05f, 0.048f, 0.045f), 0.5f);
        }

        // ===== Wohnzimmer ======================================================================================

        void BuildLivingRoom(Dictionary<string, TextureData> t)
        {
            var wallpaper = Track(MaterialFactory.Lit("Wallpaper", Color.white, 0f, 0.12f, Tex(t["wallpaper"], "Wallpaper")));
            var floor = LitTex("Parquet", t, "floor", 0.45f, 0.8f);
            var ceiling = LitTex("Ceiling", t, "ceiling", 0.05f, 0.4f);
            var walnutTex = Tex(t["walnut"], "Walnut");
            var walnut = Track(MaterialFactory.Lit("Walnut", Color.white, 0f, 0.5f, walnutTex));
            BuildShell(wallpaper, 2f, wallpaper, 2f, floor, 0.5f, ceiling, 1f, walnut);
            BuildWainscot(Track(MaterialFactory.Lit("Panel", new Color(0.95f, 0.88f, 0.8f), 0f, 0.42f, walnutTex)), walnut, 0.92f);

            // Rug under the throwing area (the dart mat lies on top of it).
            var rug = new MeshData();
            MeshBuilders.Quad(rug, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), 2.1f, 3.3f);
            Part("Rug", rug, Track(MaterialFactory.Lit("Rug", Color.white, 0f, 0.05f, Tex(t["rug"], "Rug", TextureWrapMode.Clamp))), null, false).transform.localPosition = new Vector3(0f, 0.004f, -1.85f);

            // Classic walnut cabinet with green felt.
            var felt = Track(MaterialFactory.Lit("Felt", new Color(0.05f, 0.15f, 0.085f), 0f, 0.05f));
            BuildCabinet(walnut, felt, t);

            var gold = Track(MaterialFactory.Lit("Gold Frame", new Color(0.75f, 0.58f, 0.3f), 0.9f, 0.55f));
            Picture("Painting Left", new Vector3(-1.2f, 1.62f, WallZ), 0.4f, 0.5f, Tex(t["art0"], "Art 0", TextureWrapMode.Clamp), gold);
            Picture("Painting Right", new Vector3(1.22f, 1.8f, WallZ), 0.5f, 0.4f, Tex(t["art1"], "Art 1", TextureWrapMode.Clamp), gold);

            // Floor lamp with a fabric shade.
            var lamp = Group("Floor Lamp", new Vector3(1.6f, 0f, -0.55f));
            var brass = Track(MaterialFactory.Lit("Brass", new Color(0.8f, 0.62f, 0.32f), 1f, 0.6f));
            var foot = new MeshData();
            MeshBuilders.Disc(foot, 0f, 0f, 0.16f, false, 32, 0);
            var footGo = Part("Foot", foot, brass, lamp);
            footGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            footGo.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            var pole = new MeshData();
            MeshBuilders.Tube(pole, new List<Vector3> { new Vector3(0f, 0.01f, 0f), new Vector3(0f, 1.5f, 0f) }, 0.012f, 12);
            Part("Pole", pole, brass, lamp);
            var shade = new MeshData();
            MeshBuilders.Lathe(shade, new List<ProfilePoint> { new ProfilePoint(0f, 0.22f, 0.3f, 1f, 0f), new ProfilePoint(0.28f, 0.15f, 0.3f, 1f, 1f) }, 40);
            var shadeGo = Part("Shade", shade, Track(MaterialFactory.Emissive("Lamp Shade", new Color(0.92f, 0.85f, 0.7f), new Color(0.9f, 0.62f, 0.32f))), lamp, false);
            shadeGo.transform.localPosition = new Vector3(0f, 1.42f, 0f);
            shadeGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            RoomLight("Lamp Light", lamp, new Vector3(0f, 1.55f, 0f), LightType.Point, Kelvin(2700f), 1.1f, 4.2f);

            // Sideboard with books and a plant on the left wall.
            var side = Group("Sideboard", new Vector3(DartProjectile.RoomMin.x + 0.24f, 0f, -1.55f));
            BoxPart("Body", new Vector3(0f, 0.4f, 0f), new Vector3(0.45f, 0.8f, 1.4f), walnut, 1.6f, false, side);
            BoxPart("Top", new Vector3(0.01f, 0.81f, 0f), new Vector3(0.48f, 0.025f, 1.44f), walnut, 1.6f, false, side);
            Color[] spines = { new Color(0.5f, 0.1f, 0.08f), new Color(0.12f, 0.2f, 0.35f), new Color(0.7f, 0.62f, 0.45f), new Color(0.15f, 0.3f, 0.18f), new Color(0.3f, 0.3f, 0.32f) };
            var rng = new Rng(3);
            float bz = 0.2f;
            for (int i = 0; i < 7; i++)
            {
                float h = rng.Range(0.2f, 0.27f), w = rng.Range(0.025f, 0.045f);
                BoxPart("Book", new Vector3(0f, 0.825f + h * 0.5f, bz), new Vector3(0.17f, h, w), Track(MaterialFactory.Lit("Book", spines[i % spines.Length], 0f, 0.25f)), 1f, false, side);
                bz += w + 0.004f;
            }
            var pot = new MeshData();
            MeshBuilders.Lathe(pot, new List<ProfilePoint> { new ProfilePoint(0f, 0.08f, 0.2f, 1f, 0f), new ProfilePoint(0.18f, 0.11f, 0.2f, 1f, 1f) }, 24);
            var potGo = Part("Pot", pot, Track(MaterialFactory.Lit("Terracotta", new Color(0.62f, 0.3f, 0.18f), 0f, 0.2f)), side, false);
            potGo.transform.localPosition = new Vector3(0f, 0.825f, -0.4f);
            potGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var leaves = new MeshData();
            for (int i = 0; i < 9; i++)
                MeshBuilders.Sphere(leaves, new Vector3(rng.Range(-0.12f, 0.12f), 1.1f + rng.Range(0f, 0.25f), -0.4f + rng.Range(-0.12f, 0.12f)), rng.Range(0.09f, 0.14f), 12, 8);
            Part("Plant", leaves, Track(MaterialFactory.Lit("Leaves", new Color(0.12f, 0.3f, 0.12f), 0f, 0.35f)), side, false);

            // Flush ceiling light.
            var ceilingLamp = new MeshData();
            MeshBuilders.Disc(ceilingLamp, 0f, 0f, 0.2f, false, 40, 0);
            var lampGo = Part("Ceiling Lamp", ceilingLamp, Track(MaterialFactory.Emissive("Ceiling Glow", Color.white, new Color(2.4f, 2.1f, 1.7f))), null, false);
            lampGo.transform.localPosition = new Vector3(0f, RoomH - 0.01f, -1.6f);
            lampGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            RoomLight("Ceiling Light", null, new Vector3(0f, RoomH - 0.12f, -1.6f), LightType.Point, Kelvin(3000f), 0.8f, 5f);

            SetAmbient(new Color(0.14f, 0.125f, 0.11f), new Color(0.095f, 0.085f, 0.075f), new Color(0.05f, 0.042f, 0.035f), 0.55f);
        }
    }
}
