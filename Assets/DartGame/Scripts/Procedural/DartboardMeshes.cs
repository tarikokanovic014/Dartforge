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

        /// <summary>The wire spider: ring wires and 20 radial wires.</summary>
        public static MeshData Spider(int ringSegments = 256, int sides = 8)
        {
            var mesh = new MeshData();
            float wr = BoardGeometry.WireRadius;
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
