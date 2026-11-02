using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace DartGame.Tests
{
    public class ProceduralTests
    {
        /// <summary>Fraction of triangles whose winding (Unity: clockwise = front) agrees with the vertex normals.</summary>
        static float WindingAgreement(MeshData m)
        {
            int good = 0, total = 0;
            foreach (var tris in m.SubMeshes)
            {
                for (int i = 0; i < tris.Count; i += 3)
                {
                    Vector3 a = m.Vertices[tris[i]], b = m.Vertices[tris[i + 1]], c = m.Vertices[tris[i + 2]];
                    Vector3 geo = Vector3.Cross(b - a, c - a);
                    if (geo.sqrMagnitude < 1e-24f) continue;
                    Vector3 n = m.Normals[tris[i]] + m.Normals[tris[i + 1]] + m.Normals[tris[i + 2]];
                    total++;
                    if (Vector3.Dot(geo, n) > 0f) good++;
                }
            }
            return total == 0 ? 1f : good / (float)total;
        }

        static void AssertMesh(MeshData m, string name)
        {
            Assert.Greater(m.VertexCount, 0, name);
            Assert.AreEqual(m.VertexCount, m.Normals.Count, name);
            Assert.AreEqual(m.VertexCount, m.UVs.Count, name);
            foreach (var tris in m.SubMeshes)
                foreach (int i in tris)
                    Assert.IsTrue(i >= 0 && i < m.VertexCount, name + " index out of range");
            Assert.Greater(WindingAgreement(m), 0.995f, name + " winding");
        }

        [Test]
        public void BoardMeshesAreWellFormed()
        {
            AssertMesh(DartboardMeshes.Body(), "body");
            AssertMesh(DartboardMeshes.Spider(), "spider");
            AssertMesh(DartboardMeshes.Numbers(), "numbers");
            AssertMesh(DartboardMeshes.Surround(), "surround");
        }

        [Test]
        public void BoardStyleMeshesAreWellFormed()
        {
            AssertMesh(DartboardMeshes.Spider(SpiderStyle.Blade), "blade spider");
            AssertMesh(DartboardMeshes.Spider(SpiderStyle.Black), "black spider");
            AssertMesh(DartboardMeshes.NumberPlate(), "number plate");
            AssertMesh(DartboardMeshes.PrintedNumbers(), "printed numbers");
            AssertMesh(DartboardMeshes.SurroundPrint(), "surround print");
            // The printed numbers sit on the plate, in front of the board face (−Z) and inside the board edge.
            foreach (var v in DartboardMeshes.PrintedNumbers().Vertices)
            {
                Assert.Less(v.z, DartboardMeshes.NumberPlateZ, "numbers in front of the plate");
                float r = new Vector2(v.x, v.y).magnitude;
                Assert.Greater(r, DartboardMeshes.NumberPlateInner - 0.002f);
                Assert.Less(r, DartboardMeshes.NumberPlateOuter + 0.002f);
            }
        }

        [Test]
        public void VenueTexturesAreValid()
        {
            void Check(TextureData t, string name)
            {
                Assert.Greater(t.Width, 0, name);
                Assert.AreEqual(t.Width * t.Height, t.Pixels.Length, name);
                float min = 1f, max = 0f;
                foreach (var p in t.Pixels)
                {
                    float l = (p.r + p.g + p.b) / (3f * 255f);
                    min = Mathf.Min(min, l);
                    max = Mathf.Max(max, l);
                }
                Assert.Greater(max - min, 0.05f, name + " has some detail");
            }
            VenueTextures.Brick(64, 1, out var brick, out var brickN);
            Check(brick, "brick");
            Check(brickN, "brick normal");
            VenueTextures.Concrete(64, 0.45f, 1, out var concrete, out _);
            Check(concrete, "concrete");
            Check(VenueTextures.Wallpaper(64, 1), "wallpaper");
            Check(VenueTextures.Rug(64, 96, 1), "rug");
            Check(VenueTextures.Plywood(128, 1), "plywood");
            Check(VenueTextures.Poster(72, 100, 1), "poster");
            Check(VenueTextures.Painting(64, 80, 1), "painting");

            // The LED scoreboard is black where nothing is written and lights up the text.
            var empty = VenueTextures.LedScreen(96, 144, new string[0], 1);
            var text = VenueTextures.LedScreen(96, 144, new[] { "501", "TARIK 301" }, 1);
            int Lit(TextureData t)
            {
                int n = 0;
                foreach (var p in t.Pixels) if (p.r > 120) n++;
                return n;
            }
            Assert.AreEqual(0, Lit(empty), "empty screen stays dark");
            Assert.Greater(Lit(text), 50, "text glows");
        }

        [Test]
        public void BoardColoursChangeTheBeds()
        {
            // Treble of the 1 (a light segment): green on the classic board, blue on the champion board.
            Vector2 p = BoardGeometry.TargetPoint(1, 3);
            Color32 Sample(BoardColors colors)
            {
                var r = SisalTextureGenerator.Generate(256, 0f, 1, colors);
                int px = Mathf.Clamp((int)((p.x / BoardGeometry.BoardRadius * 0.5f + 0.5f) * 256f), 0, 255);
                int py = Mathf.Clamp((int)((p.y / BoardGeometry.BoardRadius * 0.5f + 0.5f) * 256f), 0, 255);
                return r.Albedo.Pixels[py * 256 + px];
            }
            var classic = Sample(BoardColors.Classic);
            var champion = Sample(BoardColors.Champion);
            Assert.Greater(classic.g, classic.b, "classic treble is green");
            Assert.Greater(champion.b, champion.g, "champion treble is blue");
        }

        [Test]
        public void BoardFaceLooksAtThePlayer()
        {
            var body = DartboardMeshes.Body();
            var face = body.SubMeshes[0];
            Vector3 a = body.Vertices[face[0]], b = body.Vertices[face[1]], c = body.Vertices[face[2]];
            Assert.Less(Vector3.Cross(b - a, c - a).z, 0f, "Face must point towards -Z");
        }

        [Test]
        public void AllDartDesignsBuildValidMeshes()
        {
            foreach (var d in DartCatalog.CreatePresets())
            {
                foreach (BarrelShape shape in System.Enum.GetValues(typeof(BarrelShape)))
                {
                    foreach (GripStyle grip in System.Enum.GetValues(typeof(GripStyle)))
                    {
                        d.barrelShape = shape;
                        d.gripStyle = grip;
                        var m = DartMeshBuilder.Build(d, 0.5f);
                        AssertMesh(m, d.name + " " + shape + " " + grip);
                        Assert.AreEqual(DartMeshBuilder.SubMeshCount, m.SubMeshes.Count);
                        Bounds bounds = m.ComputeBounds();
                        float len = DartPhysicalModel.Compute(d).Length;
                        Assert.AreEqual(len, bounds.size.z, 0.002, "Mesh length matches the physical model");
                        Assert.AreEqual(0f, bounds.max.z, 0.0005, "Tip at the origin");
                    }
                }
            }
        }

        [Test]
        public void StrokeFontHasDigitsAndLetters()
        {
            foreach (char c in "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÜ")
                Assert.Greater(StrokeFont.Get(c).Strokes.Count, 0, c.ToString());
            var strokes = StrokeFont.Layout("20");
            var b = StrokeFont.Bounds(strokes);
            Assert.AreEqual(0f, b.xMin, 0.001);
            Assert.AreEqual(1f, b.height, 0.05);
        }

        [Test]
        public void FlightTexturesForAllPatterns()
        {
            var d = new DartDesign { flightText = "AB" };
            foreach (FlightPattern p in System.Enum.GetValues(typeof(FlightPattern)))
            {
                d.flightPattern = p;
                var t = MaterialTextures.Flight(d, 64);
                Assert.AreEqual(64 * 64, t.Pixels.Length);
            }
        }

        [Test]
        public void SisalTextureHasBoardColours()
        {
            var r = SisalTextureGenerator.Generate(256, 0f, 1);
            // Pixel at T20 must be red, pixel in the 6 single bed must be cream (bright).
            Color32 PixelAt(Vector2 p)
            {
                int x = Mathf.FloorToInt((p.x / BoardGeometry.BoardRadius * 0.5f + 0.5f) * 256);
                int y = Mathf.FloorToInt((p.y / BoardGeometry.BoardRadius * 0.5f + 0.5f) * 256);
                return r.Albedo[x, y];
            }
            var t20 = PixelAt(BoardGeometry.TargetPoint(20, 3));
            Assert.Greater(t20.r, t20.g * 2);
            var s6 = PixelAt(BoardGeometry.TargetPoint(6, 1));
            Assert.Greater(s6.r + s6.g + s6.b, 350);
            var s20 = PixelAt(BoardGeometry.TargetPoint(20, 1));
            Assert.Less(s20.r + s20.g + s20.b, 150);
        }

        [Test]
        public void SynthesisedSoundsAreValid()
        {
            var sounds = new[]
            {
                ProceduralAudio.BoardThud(1), ProceduralAudio.WireClink(2), ProceduralAudio.DartClack(3),
                ProceduralAudio.FloorClatter(4), ProceduralAudio.Whoosh(5), ProceduralAudio.PullOut(6),
                ProceduralAudio.UiClick(7), ProceduralAudio.Applause(8, 1.5f, 10), ProceduralAudio.RoomTone(9, 3f),
                ProceduralAudio.Fanfare(10)
            };
            foreach (var s in sounds)
            {
                Assert.Greater(s.Length, 100);
                float peak = 0f;
                foreach (var v in s)
                {
                    Assert.IsFalse(float.IsNaN(v));
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                Assert.LessOrEqual(peak, 1f);
                Assert.Greater(peak, 0.1f);
            }
        }
    }
}
