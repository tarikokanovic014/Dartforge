using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Geometry of the bristle board. Board space: face at z = 0 facing −Z (towards the player), body extends to +Z.
    /// </summary>
    public static class DartboardMeshes
    {
        public const float SurroundOuterRadius = 0.355f;
        public const float SurroundFrontZ = 0.012f;
        public const float WireProtrusion = 0.55f; // fraction of the wire radius above the face
        public const float NumberCapHeight = 0.024f;
        public const float NumberWireRadius = 0.00092f;

        /// <summary>Sub-mesh 0: printed face (planar UV into the sisal texture). Sub-mesh 1: bevel and side.</summary>
        public static MeshData Body(int segments = 160)
        {
            var mesh = new MeshData();
            float R = BoardGeometry.BoardRadius;
            float bevel = 0.0025f;
            float T = BoardGeometry.BoardThickness;

            // Face, split into rings so the vertex density stays reasonable for lighting.
            var face = new List<ProfilePoint>();
            int rings = 8;
            for (int i = 0; i <= rings; i++)
            {
                float r = Mathf.Lerp(0.0005f, R - bevel, i / (float)rings);
                face.Add(new ProfilePoint(0f, r, -1f, 0f, 0f, 0));
            }
            MeshBuilders.Lathe(mesh, face, segments, 1, 0.5f / R);
            MeshBuilders.Disc(mesh, 0f, 0f, 0.0005f, false, segments, 0, 1, 0.5f / R);

            // Rounded bevel and the side of the board.
            var side = new List<ProfilePoint>();
            const int bevelSteps = 5;
            for (int i = 0; i <= bevelSteps; i++)
            {
                float a = i / (float)bevelSteps * Mathf.PI * 0.5f;
                float z = bevel - Mathf.Cos(a) * bevel;
                float r = R - bevel + Mathf.Sin(a) * bevel;
                side.Add(new ProfilePoint(z, r, -Mathf.Cos(a), Mathf.Sin(a), z * 20f, 1));
            }
            side.Add(new ProfilePoint(T, R, 0f, 1f, T * 20f, 1));
            MeshBuilders.Lathe(mesh, side, segments);
            return mesh;
        }

        /// <summary>The wire spider: ring wires and 20 radial wires. Blade wires are thinner and diamond shaped.</summary>
        public static MeshData Spider(SpiderStyle style = SpiderStyle.Round, int ringSegments = 256)
        {
            var mesh = new MeshData();
            bool blade = style == SpiderStyle.Blade;
            int sides = blade ? 4 : 8;
            float wr = BoardGeometry.WireRadius * (blade ? 0.68f : 1f);
            float z = -wr * WireProtrusion + wr * 0f;
            foreach (float radius in BoardGeometry.RingWireRadii)
            {
                float tube = radius < 0.02f ? wr * 0.85f : wr;
                int seg = radius < 0.02f ? 64 : ringSegments;
                MeshBuilders.Torus(mesh, radius, tube, -tube * WireProtrusion, seg, sides);
            }

            for (int k = 0; k < 20; k++)
            {
                float angle = BoardGeometry.SegmentAngle * 0.5f + k * BoardGeometry.SegmentAngle;
                Vector2 a = BoardGeometry.PointAt(angle, BoardGeometry.OuterBullRadius);
                Vector2 b = BoardGeometry.PointAt(angle, BoardGeometry.DoubleOuterRadius + 0.004f);
                var pts = new List<Vector3> { new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z) };
                MeshBuilders.Tube(mesh, pts, wr * 0.9f, sides);
            }
            return mesh;
        }

        /// <summary>Flat black plastic ring under printed numbers (just in front of the board face).</summary>
        public const float NumberPlateInner = BoardGeometry.DoubleOuterRadius + 0.0026f;
        public const float NumberPlateOuter = BoardGeometry.BoardRadius - 0.0018f;
        public const float NumberPlateZ = -0.0011f;

        public static MeshData NumberPlate(int segments = 160)
        {
            var mesh = new MeshData();
            var p = new List<ProfilePoint>
            {
                new ProfilePoint(0f, NumberPlateInner, 0f, -1f, 0f),
                new ProfilePoint(NumberPlateZ, NumberPlateInner, 0f, -1f, 0f),
                new ProfilePoint(NumberPlateZ, NumberPlateInner, -1f, 0f, 0f, 0, true),
                new ProfilePoint(NumberPlateZ, NumberPlateOuter, -1f, 0f, 1f),
                new ProfilePoint(NumberPlateZ, NumberPlateOuter, 0f, 1f, 0f, 0, true),
                new ProfilePoint(0f, NumberPlateOuter, 0f, 1f, 0f),
            };
            MeshBuilders.Lathe(mesh, p, segments);
            return mesh;
        }

        /// <summary>Bold flat numbers printed on the number plate (best readable from the oche).</summary>
        public static MeshData PrintedNumbers()
        {
            var mesh = new MeshData();
            float cap = NumberCapHeight * 1.08f;
            float z = NumberPlateZ - 0.0003f;
            for (int i = 0; i < 20; i++)
            {
                string text = BoardGeometry.Numbers[i].ToString();
                var strokes = StrokeFont.Layout(text, 0.16f);
                var bounds = StrokeFont.Bounds(strokes);
                Vector2 center = BoardGeometry.PointAt(BoardGeometry.SectorCenterAngle(i), BoardGeometry.NumberRingRadius);
                Vector2 offset = center - new Vector2(bounds.center.x, bounds.center.y) * cap;
                foreach (var s in strokes)
                {
                    for (int k = 1; k < s.Count; k++)
                        AddRibbon(mesh, offset + s[k - 1] * cap, offset + s[k] * cap, cap * 0.085f, z);
                }
            }
            return mesh;
        }

        /// <summary>Flat ribbon (a printed line) facing the player.</summary>
        public static void AddRibbon(MeshData mesh, Vector2 a, Vector2 b, float halfWidth, float z)
        {
            Vector3 n = Vector3.back;
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-6f) return;
            d /= len;
            Vector2 side = new Vector2(-d.y, d.x) * halfWidth;
            a -= d * halfWidth * 0.8f;
            b += d * halfWidth * 0.8f;
            int i0 = mesh.AddVertex(new Vector3(a.x - side.x, a.y - side.y, z), n, Vector2.zero);
            int i1 = mesh.AddVertex(new Vector3(b.x - side.x, b.y - side.y, z), n, Vector2.zero);
            int i2 = mesh.AddVertex(new Vector3(b.x + side.x, b.y + side.y, z), n, Vector2.zero);
            int i3 = mesh.AddVertex(new Vector3(a.x + side.x, a.y + side.y, z), n, Vector2.zero);
            MeshBuilders.AddOriented(mesh, 0, i0, i1, i2, i3);
        }

        /// <summary>3D wire numbers around the board (upright, like a tournament number ring).</summary>
        public static MeshData Numbers(int sides = 8)
        {
            var mesh = new MeshData();
            float cap = NumberCapHeight;
            float z = -NumberWireRadius * 0.6f;
            for (int i = 0; i < 20; i++)
            {
                string text = BoardGeometry.Numbers[i].ToString();
                var strokes = StrokeFont.Layout(text, 0.1f);
                var bounds = StrokeFont.Bounds(strokes);
                Vector2 center = BoardGeometry.PointAt(BoardGeometry.SectorCenterAngle(i), BoardGeometry.NumberRingRadius);
                Vector2 offset = center - new Vector2(bounds.center.x, bounds.center.y) * cap;
                foreach (var s in strokes)
                {
                    var pts = new List<Vector3>(s.Count);
                    foreach (var p in s)
                    {
                        Vector2 q = offset + p * cap;
                        pts.Add(new Vector3(q.x, q.y, z));
                    }
                    MeshBuilders.Tube(mesh, pts, NumberWireRadius, sides, 0, 40f);
                }
            }
            return mesh;
        }

        /// <summary>
        /// DARTFORGE print on the catch ring (as on the website board): a thin red circle and the name three times
        /// around the ring with small diamonds in between. Flat ribbons just in front of the foam.
        /// </summary>
        public static MeshData SurroundPrint()
        {
            var mesh = new MeshData();
            float z = SurroundFrontZ - 0.0004f;
            Vector3 n = Vector3.back;

            void Ribbon(Vector2 a, Vector2 b, float halfWidth) => AddRibbon(mesh, a, b, halfWidth, z);

            // Circle line.
            const float lineRadius = 0.3215f;
            const int segments = 256;
            for (int i = 0; i < segments; i++)
            {
                Vector2 a = BoardGeometry.PointAt(i * 360f / segments, lineRadius);
                Vector2 b = BoardGeometry.PointAt((i + 1) * 360f / segments, lineRadius);
                Ribbon(a, b, 0.0012f);
            }

            // Name three times: centred at 0, 120 and 240 degrees, letters standing on the ring (up = outwards).
            const float textRadius = 0.3375f;
            const float cap = 0.0115f;
            var strokes = StrokeFont.Layout("DARTFORGE", 0.18f);
            var bounds = StrokeFont.Bounds(strokes);
            for (int k = 0; k < 3; k++)
            {
                float centre = k * 120f;
                foreach (var stroke in strokes)
                {
                    Vector2 prev = Vector2.zero;
                    for (int i = 0; i < stroke.Count; i++)
                    {
                        Vector2 q = (stroke[i] - bounds.center) * cap;
                        Vector2 p = BoardGeometry.PointAt(centre + q.x / textRadius * Mathf.Rad2Deg, textRadius + q.y);
                        if (i > 0) Ribbon(prev, p, cap * 0.075f);
                        prev = p;
                    }
                }

                // Diamond between the names.
                float a = centre + 60f;
                Vector2 c = BoardGeometry.PointAt(a, textRadius);
                Vector2 radial = c.normalized, tangent = new Vector2(radial.y, -radial.x);
                const float size = 0.0042f;
                int ci = mesh.AddVertex(new Vector3(c.x, c.y, z), n, Vector2.zero);
                var tips = new int[8];
                for (int t = 0; t < 8; t++)
                {
                    float ang = t * Mathf.PI * 0.25f;
                    float r = t % 2 == 0 ? size : size * 0.32f;
                    Vector2 p = c + (radial * Mathf.Cos(ang) + tangent * Mathf.Sin(ang)) * r;
                    tips[t] = mesh.AddVertex(new Vector3(p.x, p.y, z), n, Vector2.zero);
                }
                for (int t = 0; t < 8; t++)
                {
                    int i1 = tips[t], i2 = tips[(t + 1) % 8];
                    Vector3 geo = Vector3.Cross(mesh.Vertices[i1] - mesh.Vertices[ci], mesh.Vertices[i2] - mesh.Vertices[ci]);
                    if (Vector3.Dot(geo, n) >= 0f) mesh.AddTriangle(0, ci, i1, i2);
                    else mesh.AddTriangle(0, ci, i2, i1);
                }
            }
            return mesh;
        }

        /// <summary>Black EVA catch ring around the board. Front uses planar UVs for the foam normal map.</summary>
        public static MeshData Surround(int segments = 160)
        {
            var mesh = new MeshData();
            float rin = BoardGeometry.BoardRadius + 0.0012f;
            float rout = SurroundOuterRadius;
            float zf = SurroundFrontZ;
            float zb = BoardGeometry.BoardThickness;
            float edge = 0.006f;

            var p = new List<ProfilePoint>();
            // Inner wall (towards the board) from back to front.
            p.Add(new ProfilePoint(zb, rin, 0f, -1f, 0f, 0));
            p.Add(new ProfilePoint(zf + 0.002f, rin, 0f, -1f, 0f, 0));
            // Small rounded inner lip.
            for (int i = 0; i <= 3; i++)
            {
                float a = i / 3f * Mathf.PI * 0.5f;
                float z = zf + 0.002f - Mathf.Sin(a) * 0.002f;
                float r = rin + 0.002f - Mathf.Cos(a) * 0.002f;
                p.Add(new ProfilePoint(z, r, -Mathf.Sin(a), -Mathf.Cos(a), 0f, 0));
            }
            // Front face.
            p.Add(new ProfilePoint(zf, rout - edge, -1f, 0f, 0f, 0));
            // Rounded outer edge.
            for (int i = 1; i <= 5; i++)
            {
                float a = i / 5f * Mathf.PI * 0.5f;
                float z = zf + edge - Mathf.Cos(a) * edge;
                float r = rout - edge + Mathf.Sin(a) * edge;
                p.Add(new ProfilePoint(z, r, -Mathf.Cos(a), Mathf.Sin(a), 0f, 0));
            }
            p.Add(new ProfilePoint(zb, rout, 0f, 1f, 0f, 0));
            MeshBuilders.Lathe(mesh, p, segments, 1, 1f / 0.06f);
            return mesh;
        }
    }
}
