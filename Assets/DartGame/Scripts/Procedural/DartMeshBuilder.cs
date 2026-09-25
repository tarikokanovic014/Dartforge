using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Builds the render mesh of a dart from its design. Mesh space: the tip point is at the origin and the dart
    /// extends along −Z (so +Z points to the tip, matching the flight simulation). Units: metres.
    /// </summary>
    public static class DartMeshBuilder
    {
        public const int SubTip = 0;
        public const int SubTipGrip = 1;
        public const int SubBarrel = 2;
        public const int SubGroove = 3;
        public const int SubKnurl = 4;
        public const int SubShaft = 5;
        public const int SubShaftTop = 6;
        public const int SubFlight = 7;
        public const int SubMeshCount = 8;

        const float Mm = 0.001f;

        /// <param name="detail">1 = full detail (held dart / workshop), 0.5 = reduced (darts in the board).</param>
        public static MeshData Build(DartDesign d, float detail = 1f)
        {
            var mesh = new MeshData();
            for (int i = 0; i < SubMeshCount; i++) mesh.Triangles(i);

            int seg = Mathf.Max(12, Mathf.RoundToInt(48 * detail));
            float tol = detail >= 1f ? 0.003f : 0.008f;

            BuildTip(mesh, d, Mathf.Max(10, Mathf.RoundToInt(28 * detail)), tol);
            BuildBarrel(mesh, d, seg, tol);
            BuildShaft(mesh, d, Mathf.Max(10, Mathf.RoundToInt(36 * detail)), tol);
            BuildFlights(mesh, d);
            return mesh;
        }

        static void BuildTip(MeshData mesh, DartDesign d, int seg, float tol)
        {
            var samples = new List<Vector2>();
            var subs = new List<int>();
            float len = d.tipLength;
            // Extend a little into the barrel so no gap is visible.
            float end = len + 1.5f;
            for (float s = 0f; s <= end + 1e-4f; s += 0.04f)
            {
                float r = s <= len ? DartProfiles.TipRadius(d, s) : DartProfiles.TipShankRadius;
                samples.Add(new Vector2(s, r));
                subs.Add(DartProfiles.TipHasDiamondGrip(d, s) ? SubTipGrip : SubTip);
            }
            AddLathe(mesh, samples, subs, seg, tol, true, false);
        }

        static void BuildBarrel(MeshData mesh, DartDesign d, int seg, float tol)
        {
            var samples = new List<Vector2>();
            var subs = new List<int>();
            float L = d.barrelLength;
            float step = d.gripStyle == GripStyle.Micro ? 0.03f : 0.05f;
            for (float x = 0f; x <= L + 1e-4f; x += step)
            {
                float xx = Mathf.Min(x, L);
                samples.Add(new Vector2(d.tipLength + xx, DartProfiles.BarrelRadius(d, xx)));
                int sub = SubBarrel;
                if (DartProfiles.HasKnurl(d, xx)) sub = SubKnurl;
                if (DartProfiles.IsGroove(d, xx) && d.colorGrooves) sub = SubGroove;
                subs.Add(sub);
            }
            AddLathe(mesh, samples, subs, seg, tol, true, true);
        }

        static void BuildShaft(MeshData mesh, DartDesign d, int seg, float tol)
        {
            var samples = new List<Vector2>();
            var subs = new List<int>();
            float start = d.tipLength + d.barrelLength;
            float L = d.shaftLength;
            for (float x = 0f; x <= L + 1e-4f; x += 0.05f)
            {
                float xx = Mathf.Min(x, L);
                samples.Add(new Vector2(start + xx, DartProfiles.ShaftRadius(d, xx)));
                bool top = xx > L - 10f && (d.shaftMaterial == ShaftMaterial.Carbon);
                subs.Add(top ? SubShaftTop : SubShaft);
            }
            AddLathe(mesh, samples, subs, seg, tol, false, true);
        }

        /// <summary>
        /// Converts (s, r) samples in millimetres (s from the tip) into a lathe. Samples are simplified with a
        /// tolerance while keeping sub-mesh changes.
        /// </summary>
        static void AddLathe(MeshData mesh, List<Vector2> samples, List<int> subs, int seg, float tolMm, bool capFront, bool capBack)
        {
            // Simplify.
            var keep = new List<int> { 0 };
            int last = 0;
            for (int i = 1; i < samples.Count - 1; i++)
            {
                bool subChange = subs[i] != subs[last] || subs[i + 1] != subs[i];
                bool deviates = false;
                Vector2 a = samples[last], b = samples[i + 1];
                for (int k = last + 1; k <= i; k++)
                {
                    float t = (samples[k].x - a.x) / Mathf.Max(1e-6f, b.x - a.x);
                    float r = Mathf.Lerp(a.y, b.y, t);
                    if (Mathf.Abs(r - samples[k].y) > tolMm) { deviates = true; break; }
                }
                if (subChange || deviates)
                {
                    keep.Add(i);
                    last = i;
                }
            }
            keep.Add(samples.Count - 1);

            var zr = new List<Vector2>(keep.Count);
            var bandSubs = new List<int>(keep.Count);
            foreach (int i in keep)
            {
                // z = −s (tip at origin, dart extends to −Z)
                zr.Add(new Vector2(-samples[i].x * Mm, samples[i].y * Mm));
                bandSubs.Add(subs[i]);
            }

            var profile = MeshBuilders.SmoothProfile(zr, 1f, i => bandSubs[Mathf.Min(i + 1, bandSubs.Count - 1)]);
            // V coordinate: 1 unit per 10 mm along the axis, used by the knurl / carbon textures.
            for (int i = 0; i < profile.Count; i++)
            {
                var p = profile[i];
                p.V = -p.Z / (10f * Mm);
                profile[i] = p;
            }
            MeshBuilders.Lathe(mesh, profile, seg);

            if (capFront && zr[0].y > 0.00005f)
                MeshBuilders.Disc(mesh, zr[0].x, 0f, zr[0].y, true, seg, bandSubs[0]);
            if (capBack)
                MeshBuilders.Disc(mesh, zr[zr.Count - 1].x, 0f, zr[zr.Count - 1].y, false, seg, bandSubs[bandSubs.Count - 1]);
        }

        static void BuildFlights(MeshData mesh, DartDesign d)
        {
            var outline = DartProfiles.FlightOutline(d.flightShape);
            float len = DartProfiles.FlightLength(d.flightShape);
            float span = 0f;
            foreach (var p in outline) span = Mathf.Max(span, p.y);
            float front = d.tipLength + d.barrelLength + d.shaftLength - DartProfiles.FlightInsert;
            float half = Mathf.Max(0.04f, d.flightMicron / 1000f * 0.5f) * Mm * 2f;

            for (int k = 0; k < 4; k++)
            {
                float phi = (45f + k * 90f) * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(phi), Mathf.Sin(phi), 0f);
                Vector3 tangent = new Vector3(-Mathf.Sin(phi), Mathf.Cos(phi), 0f);
                for (int side = 0; side < 2; side++)
                {
                    Vector3 n = side == 0 ? tangent : -tangent;
                    Vector3 offset = n * half;
                    int start = mesh.VertexCount;
                    for (int i = 0; i < outline.Count; i++)
                    {
                        var o = outline[i];
                        Vector3 top = radial * (o.y * Mm) + new Vector3(0, 0, -(front + o.x) * Mm) + offset;
                        Vector3 root = new Vector3(0, 0, -(front + o.x) * Mm) + offset;
                        // Mirror the print on the back side so text reads correctly from both sides.
                        float u = side == 0 ? o.x / len : 1f - o.x / len;
                        mesh.AddVertex(top, n, new Vector2(u, o.y / span));
                        mesh.AddVertex(root, n, new Vector2(u, 0f));
                    }
                    for (int i = 0; i + 1 < outline.Count; i++)
                    {
                        int a = start + i * 2, b = a + 1, c = a + 3, e = a + 2;
                        MeshBuilders.AddOriented(mesh, SubFlight, a, b, c, e);
                    }
                }
            }
        }
    }
}
