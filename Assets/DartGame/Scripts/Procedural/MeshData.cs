using System;
using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Engine independent mesh container. Generated on any thread, converted to a UnityEngine.Mesh on the main
    /// thread by <see cref="MeshFactory"/>. Front faces use Unity's clockwise winding.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> UVs = new List<Vector2>();
        public readonly List<List<int>> SubMeshes = new List<List<int>> { new List<int>() };

        public int VertexCount => Vertices.Count;

        public List<int> Triangles(int subMesh)
        {
            while (SubMeshes.Count <= subMesh) SubMeshes.Add(new List<int>());
            return SubMeshes[subMesh];
        }

        public int AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            Vertices.Add(position);
            Normals.Add(normal);
            UVs.Add(uv);
            return Vertices.Count - 1;
        }

        public void AddTriangle(int subMesh, int a, int b, int c)
        {
            var t = Triangles(subMesh);
            t.Add(a);
            t.Add(b);
            t.Add(c);
        }

        /// <summary>Adds a quad; a-b-c-d must be clockwise when seen from the front.</summary>
        public void AddQuad(int subMesh, int a, int b, int c, int d)
        {
            var t = Triangles(subMesh);
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(a); t.Add(c); t.Add(d);
        }

        public void Append(MeshData other, Vector3 offset, Quaternion rotation, int subMeshOffset = 0)
        {
            int baseIndex = Vertices.Count;
            for (int i = 0; i < other.Vertices.Count; i++)
            {
                Vertices.Add(rotation * other.Vertices[i] + offset);
                Normals.Add(rotation * other.Normals[i]);
                UVs.Add(other.UVs[i]);
            }
            for (int s = 0; s < other.SubMeshes.Count; s++)
            {
                var src = other.SubMeshes[s];
                var dst = Triangles(s + subMeshOffset);
                for (int i = 0; i < src.Count; i++) dst.Add(src[i] + baseIndex);
            }
        }

        public void Transform(Vector3 offset, Quaternion rotation, float scale = 1f)
        {
            for (int i = 0; i < Vertices.Count; i++)
            {
                Vertices[i] = rotation * (Vertices[i] * scale) + offset;
                Normals[i] = rotation * Normals[i];
            }
        }

        public Bounds ComputeBounds()
        {
            if (Vertices.Count == 0) return new Bounds(Vector3.zero, Vector3.zero);
            Vector3 min = Vertices[0], max = Vertices[0];
            foreach (var v in Vertices)
            {
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
            }
            var b = new Bounds();
            b.SetMinMax(min, max);
            return b;
        }
    }

    /// <summary>A point of a lathe (surface of revolution around the local Z axis) profile.</summary>
    public struct ProfilePoint
    {
        public float Z;
        public float R;
        /// <summary>Profile normal (z, r components), does not need to be normalised.</summary>
        public float NZ, NR;
        /// <summary>Texture V coordinate.</summary>
        public float V;
        /// <summary>Starts a new, unconnected strip (hard edge).</summary>
        public bool Break;
        /// <summary>Sub-mesh of the band between this point and the next one.</summary>
        public int SubMesh;

        public ProfilePoint(float z, float r, float nz, float nr, float v, int subMesh = 0, bool brk = false)
        {
            Z = z; R = r; NZ = nz; NR = nr; V = v; SubMesh = subMesh; Break = brk;
        }
    }

    public static class MeshBuilders
    {
        /// <summary>
        /// Revolves a profile around the Z axis. uvMode 0: u = angle / 2π, v = profile V. uvMode 1: planar XY mapping
        /// with the given scale (for the board face).
        /// </summary>
        public static void Lathe(MeshData mesh, IList<ProfilePoint> profile, int segments, int uvMode = 0, float planarScale = 1f, float angleOffset = 0f)
        {
            int start = -1;
            for (int i = 0; i < profile.Count; i++)
            {
                bool connected = i > 0 && !profile[i].Break;
                int ringStart = mesh.VertexCount;
                var p = profile[i];
                float nlen = Mathf.Sqrt(p.NZ * p.NZ + p.NR * p.NR);
                float nz = nlen > 1e-9f ? p.NZ / nlen : 0f, nr = nlen > 1e-9f ? p.NR / nlen : 1f;
                for (int j = 0; j <= segments; j++)
                {
                    float a = angleOffset + j / (float)segments * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    var pos = new Vector3(c * p.R, s * p.R, p.Z);
                    var n = new Vector3(c * nr, s * nr, nz);
                    Vector2 uv = uvMode == 1
                        ? new Vector2(pos.x * planarScale + 0.5f, pos.y * planarScale + 0.5f)
                        : new Vector2(j / (float)segments, p.V);
                    mesh.AddVertex(pos, n, uv);
                }

                if (connected && start >= 0)
                {
                    int sub = profile[i - 1].SubMesh;
                    bool outward = IsOutwardOrder(profile[i - 1], profile[i]);
                    // Previous ring starts at start, current ring at ringStart.
                    for (int j = 0; j < segments; j++)
                    {
                        int a0 = start + j, a1 = start + j + 1;
                        int b0 = ringStart + j, b1 = ringStart + j + 1;
                        if (outward) mesh.AddQuad(sub, a0, b0, b1, a1);
                        else mesh.AddQuad(sub, a0, a1, b1, b0);
                    }
                }
                start = ringStart;
            }
        }

        /// <summary>
        /// Decides the winding of a lathe band so that the face points along the profile normal.
        /// For a band from p0 to p1 the order (p0,j) → (p1,j) → (p1,j+1) faces along cross(d, tangential) where
        /// d = p1 - p0 in (z, r). That normal equals (−dz → r direction, dr → z direction).
        /// </summary>
        static bool IsOutwardOrder(ProfilePoint p0, ProfilePoint p1)
        {
            float dz = p1.Z - p0.Z;
            float dr = p1.R - p0.R;
            // Face normal of order (a0, b0, b1) in (z, r) components: (dr, -dz) up to a positive factor.
            float nz = (p0.NZ + p1.NZ) * 0.5f;
            float nr = (p0.NR + p1.NR) * 0.5f;
            return dr * nz + (-dz) * nr > 0f;
        }

        /// <summary>Builds a profile with smooth normals from (z, r) samples of a function.</summary>
        public static List<ProfilePoint> SmoothProfile(IList<Vector2> zr, float vScale, Func<int, int> subMeshOf = null)
        {
            var list = new List<ProfilePoint>(zr.Count);
            float v = 0f;
            for (int i = 0; i < zr.Count; i++)
            {
                Vector2 prev = zr[Mathf.Max(0, i - 1)];
                Vector2 next = zr[Mathf.Min(zr.Count - 1, i + 1)];
                Vector2 d = next - prev; // (dz, dr)
                // Outward normal of a profile running along Z: perpendicular (-dr, dz) oriented to +r.
                Vector2 n = new Vector2(-d.y, d.x);
                if (n.y < 0f) n = -n;
                if (i > 0) v += (zr[i] - zr[i - 1]).magnitude * vScale;
                list.Add(new ProfilePoint(zr[i].x, zr[i].y, n.x, n.y, v, subMeshOf != null ? subMeshOf(i) : 0));
            }
            return list;
        }

        /// <summary>Flat disc (or annulus) in a plane of constant z, facing +Z or −Z.</summary>
        public static void Disc(MeshData mesh, float z, float innerR, float outerR, bool facePositiveZ, int segments, int subMesh, int uvMode = 0, float planarScale = 1f)
        {
            float nz = facePositiveZ ? 1f : -1f;
            var profile = new List<ProfilePoint>
            {
                new ProfilePoint(z, Mathf.Max(innerR, 1e-5f), nz, 0f, 0f, subMesh),
                new ProfilePoint(z, outerR, nz, 0f, 1f, subMesh)
            };
            Lathe(mesh, profile, segments, uvMode, planarScale);
        }

        /// <summary>Axis aligned box with per-face normals and world-scaled UVs (tiling textures stay consistent).</summary>
        public static void Box(MeshData mesh, Vector3 center, Vector3 size, Quaternion rotation, float uvScale, int subMesh = 0)
        {
            Vector3 h = size * 0.5f;
            // Each face: normal, u axis, v axis (u x v points along the normal for clockwise order).
            AddFace(mesh, center, rotation, new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0), h, uvScale, subMesh);
            AddFace(mesh, center, rotation, new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(0, 1, 0), h, uvScale, subMesh);
            AddFace(mesh, center, rotation, new Vector3(-1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, 1, 0), h, uvScale, subMesh);
            AddFace(mesh, center, rotation, new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 1, 0), h, uvScale, subMesh);
            AddFace(mesh, center, rotation, new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1), h, uvScale, subMesh);
            AddFace(mesh, center, rotation, new Vector3(0, -1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, -1), h, uvScale, subMesh);
        }

        static void AddFace(MeshData mesh, Vector3 center, Quaternion rot, Vector3 n, Vector3 u, Vector3 v, Vector3 h, float uvScale, int subMesh)
        {
            float hu = Mathf.Abs(Vector3.Dot(h, Abs(u)));
            float hv = Mathf.Abs(Vector3.Dot(h, Abs(v)));
            float hn = Mathf.Abs(Vector3.Dot(h, Abs(n)));
            Vector3 c = n * hn;
            Vector3 wn = rot * n;
            Vector3 p0 = c - u * hu - v * hv;
            Vector3 p1 = c - u * hu + v * hv;
            Vector3 p2 = c + u * hu + v * hv;
            Vector3 p3 = c + u * hu - v * hv;
            float su = hu * 2f * uvScale, sv = hv * 2f * uvScale;
            int a = mesh.AddVertex(center + rot * p0, wn, new Vector2(0, 0));
            int b = mesh.AddVertex(center + rot * p1, wn, new Vector2(0, sv));
            int cI = mesh.AddVertex(center + rot * p2, wn, new Vector2(su, sv));
            int d = mesh.AddVertex(center + rot * p3, wn, new Vector2(su, 0));
            // Ensure clockwise order relative to n.
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), n) > 0f)
                mesh.AddQuad(subMesh, a, b, cI, d);
            else
                mesh.AddQuad(subMesh, a, d, cI, b);
        }

        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>Single quad centred at the origin in the XY plane, facing −Z, size w×h, UV 0..1.</summary>
        public static void Quad(MeshData mesh, Vector3 center, Quaternion rotation, float w, float h, int subMesh = 0, Rect? uvRect = null)
        {
            Rect r = uvRect ?? new Rect(0, 0, 1, 1);
            Vector3 n = rotation * new Vector3(0, 0, -1);
            int a = mesh.AddVertex(center + rotation * new Vector3(-w * 0.5f, -h * 0.5f, 0), n, new Vector2(r.xMin, r.yMin));
            int b = mesh.AddVertex(center + rotation * new Vector3(-w * 0.5f, h * 0.5f, 0), n, new Vector2(r.xMin, r.yMax));
            int c = mesh.AddVertex(center + rotation * new Vector3(w * 0.5f, h * 0.5f, 0), n, new Vector2(r.xMax, r.yMax));
            int d = mesh.AddVertex(center + rotation * new Vector3(w * 0.5f, -h * 0.5f, 0), n, new Vector2(r.xMax, r.yMin));
            mesh.AddQuad(subMesh, a, b, c, d);
        }

        /// <summary>
        /// Tube along a polyline. Sharp corners (> cornerAngle) split the tube and get a sphere joint so thick
        /// tubes do not pinch. Open ends get spherical caps.
        /// </summary>
        public static void Tube(MeshData mesh, IList<Vector3> points, float radius, int sides, int subMesh = 0, float cornerAngle = 35f, bool closed = false)
        {
            if (points.Count < 2) return;
            var run = new List<Vector3> { points[0] };
            for (int i = 1; i < points.Count; i++)
            {
                if ((points[i] - run[run.Count - 1]).sqrMagnitude < 1e-12f) continue;
                run.Add(points[i]);
                bool isLast = i == points.Count - 1;
                if (!isLast)
                {
                    Vector3 d1 = points[i] - points[i - 1];
                    Vector3 d2 = points[i + 1] - points[i];
                    if (d1.sqrMagnitude > 1e-12f && d2.sqrMagnitude > 1e-12f && Vector3.Angle(d1, d2) > cornerAngle)
                    {
                        TubeRun(mesh, run, radius, sides, subMesh, false);
                        Sphere(mesh, points[i], radius, sides, Mathf.Max(3, sides / 2), subMesh);
                        run = new List<Vector3> { points[i] };
                    }
                }
            }
            if (run.Count >= 2) TubeRun(mesh, run, radius, sides, subMesh, closed);
            if (!closed)
            {
                Sphere(mesh, points[0], radius, sides, Mathf.Max(3, sides / 2), subMesh);
                Sphere(mesh, points[points.Count - 1], radius, sides, Mathf.Max(3, sides / 2), subMesh);
            }
        }

        static void TubeRun(MeshData mesh, List<Vector3> pts, float radius, int sides, int subMesh, bool closed)
        {
            int n = pts.Count;
            Vector3 prevNormal = Vector3.zero;
            int prevRing = -1;
            for (int i = 0; i < n; i++)
            {
                Vector3 t;
                if (i == 0) t = closed ? (pts[1] - pts[n - 2]) : (pts[1] - pts[0]);
                else if (i == n - 1) t = closed ? (pts[1] - pts[n - 2]) : (pts[n - 1] - pts[n - 2]);
                else t = (pts[i + 1] - pts[i]).normalized + (pts[i] - pts[i - 1]).normalized;
                t.Normalize();

                Vector3 normal;
                if (i == 0)
                {
                    Vector3 any = Mathf.Abs(t.z) < 0.9f ? Vector3.forward : Vector3.right;
                    normal = Vector3.Cross(t, any).normalized;
                }
                else
                {
                    // Parallel transport.
                    normal = Vector3.ProjectOnPlane(prevNormal, t).normalized;
                    if (normal.sqrMagnitude < 1e-6f) normal = Vector3.Cross(t, Vector3.up).normalized;
                }
                Vector3 binormal = Vector3.Cross(t, normal);
                prevNormal = normal;

                int ring = mesh.VertexCount;
                for (int j = 0; j <= sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    Vector3 dir = normal * Mathf.Cos(a) + binormal * Mathf.Sin(a);
                    mesh.AddVertex(pts[i] + dir * radius, dir, new Vector2(j / (float)sides, i / (float)(n - 1)));
                }
                if (prevRing >= 0)
                {
                    for (int j = 0; j < sides; j++)
                    {
                        int a0 = prevRing + j, a1 = prevRing + j + 1, b0 = ring + j, b1 = ring + j + 1;
                        AddOriented(mesh, subMesh, a0, b0, b1, a1);
                    }
                }
                prevRing = ring;
            }
        }

        /// <summary>Adds a quad and flips it if its geometric normal disagrees with the vertex normals.</summary>
        public static void AddOriented(MeshData mesh, int subMesh, int a, int b, int c, int d)
        {
            Vector3 pa = mesh.Vertices[a], pb = mesh.Vertices[b], pc = mesh.Vertices[c];
            Vector3 geo = Vector3.Cross(pb - pa, pc - pa);
            if (geo.sqrMagnitude < 1e-20f)
            {
                Vector3 pd = mesh.Vertices[d];
                geo = Vector3.Cross(pc - pa, pd - pa);
            }
            Vector3 avg = mesh.Normals[a] + mesh.Normals[b] + mesh.Normals[c] + mesh.Normals[d];
            if (Vector3.Dot(geo, avg) >= 0f) mesh.AddQuad(subMesh, a, b, c, d);
            else mesh.AddQuad(subMesh, a, d, c, b);
        }

        public static void Sphere(MeshData mesh, Vector3 center, float radius, int segments, int rings, int subMesh = 0)
        {
            int start = mesh.VertexCount;
            for (int i = 0; i <= rings; i++)
            {
                float v = i / (float)rings;
                float phi = v * Mathf.PI;
                float y = Mathf.Cos(phi), r = Mathf.Sin(phi);
                for (int j = 0; j <= segments; j++)
                {
                    float u = j / (float)segments;
                    float th = u * Mathf.PI * 2f;
                    var n = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
                    mesh.AddVertex(center + n * radius, n, new Vector2(u, 1f - v));
                }
            }
            int stride = segments + 1;
            for (int i = 0; i < rings; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int a = start + i * stride + j;
                    int b = a + stride;
                    AddOriented(mesh, subMesh, a, b, b + 1, a + 1);
                }
            }
        }

        /// <summary>Torus in the XY plane (a ring wire), centred at the origin with the given z.</summary>
        public static void Torus(MeshData mesh, float ringRadius, float tubeRadius, float z, int segments, int sides, int subMesh = 0)
        {
            int start = mesh.VertexCount;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 c = radial * ringRadius + new Vector3(0, 0, z);
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    Vector3 n = radial * Mathf.Cos(b) + new Vector3(0, 0, Mathf.Sin(b));
                    mesh.AddVertex(c + n * tubeRadius, n, new Vector2(i / (float)segments, j / (float)sides));
                }
            }
            int stride = sides + 1;
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = start + i * stride + j;
                    int b = a + stride;
                    AddOriented(mesh, subMesh, a, b, b + 1, a + 1);
                }
        }
    }
}
