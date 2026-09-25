using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Generates the printed, bristle (sisal) board face: albedo with fibre structure, dye variation, contact
    /// shadows along the spider, wear around the popular beds and old dart holes, plus a matching normal map.
    /// The texture covers the square [-BoardRadius, BoardRadius]² of board space.
    /// </summary>
    public static class SisalTextureGenerator
    {
        public sealed class Result
        {
            public TextureData Albedo;
            public TextureData Normal;
            public int Size;
        }

        struct Hole
        {
            public Vector2 P;
            public float Radius;
            public float Depth;
        }

        // sRGB base colours of a tournament board.
        static readonly Vector3 k_Black = new Vector3(0.075f, 0.07f, 0.066f);
        static readonly Vector3 k_Cream = new Vector3(0.9f, 0.82f, 0.64f);
        static readonly Vector3 k_Red = new Vector3(0.72f, 0.1f, 0.1f);
        static readonly Vector3 k_Green = new Vector3(0.05f, 0.44f, 0.22f);

        static readonly Vector4[] k_WearZones =
        {
            // x, y (m), weight, sigma (m)
            new Vector4(0f, 0.103f, 1.0f, 0.02f),
            new Vector4(0f, 0f, 0.55f, 0.022f),
            new Vector4(0f, 0f, 0f, 0f), // placeholder for T19, filled at runtime
            new Vector4(0f, 0.166f, 0.3f, 0.018f),
            new Vector4(0f, 0f, 0f, 0f), // D16
            new Vector4(0f, 0f, 0f, 0f), // T18
        };

        public static Result Generate(int size, float wear, int seed)
        {
            var zones = (Vector4[])k_WearZones.Clone();
            Vector2 t19 = BoardGeometry.TargetPoint(19, 3);
            Vector2 d16 = BoardGeometry.TargetPoint(16, 2);
            Vector2 t18 = BoardGeometry.TargetPoint(18, 3);
            zones[2] = new Vector4(t19.x, t19.y, 0.4f, 0.02f);
            zones[4] = new Vector4(d16.x, d16.y, 0.25f, 0.016f);
            zones[5] = new Vector4(t18.x, t18.y, 0.2f, 0.018f);

            var holes = CreateHoles(wear, seed, zones);
            var grid = BuildHoleGrid(holes, 0.002f);

            float R = BoardGeometry.BoardRadius;
            float pixel = 2f * R / size;
            var albedo = new TextureData(size, size);
            var height = new float[size * size];

            const float fibreFreq = 1f / 0.00036f;   // ~0.36 mm fibre ends
            const float bundleFreq = 1f / 0.0017f;   // fibre bundles
            const float paintFreq = 1f / 0.009f;     // uneven dye

            TextureData.ForRows(size, py =>
            {
                float y = ((py + 0.5f) / size * 2f - 1f) * R;
                for (int px = 0; px < size; px++)
                {
                    float x = ((px + 0.5f) / size * 2f - 1f) * R;
                    var p = new Vector2(x, y);
                    float r = p.magnitude;

                    Noise.Worley(x * fibreFreq, y * fibreFreq, seed, out float f1, out float f2, out float fibreId);
                    Noise.Worley(x * bundleFreq, y * bundleFreq, seed + 31, out float b1, out float b2, out float bundleId);
                    float edge = DartMath.SmoothStep01((f2 - f1) / 0.28f);
                    float dome = 1f - Mathf.Clamp01(f1 / 0.8f);
                    dome *= dome;

                    // Short strands running in a random direction per bundle.
                    float ang = bundleId * Mathf.PI;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    float u = (x * ca + y * sa) * fibreFreq;
                    float v = (-x * sa + y * ca) * fibreFreq;
                    float strand = Noise.Value(u * 0.22f, v * 1.6f, seed + 5);
                    strand = DartMath.SmoothStep01((strand - 0.45f) * 2.5f);

                    float paint = Noise.Fbm(x * paintFreq, y * paintFreq, 3, seed + 11);
                    float grain = Noise.Hash01(px, py, seed + 3);

                    Vector3 baseColor;
                    bool outer = r > BoardGeometry.DoubleOuterRadius;
                    if (r <= BoardGeometry.InnerBullRadius) baseColor = k_Red;
                    else if (r <= BoardGeometry.OuterBullRadius) baseColor = k_Green;
                    else if (outer) baseColor = k_Black;
                    else
                    {
                        int sector = BoardGeometry.SectorIndexAt(p);
                        bool dark = BoardGeometry.IsDarkSector(sector);
                        bool ring = (r > BoardGeometry.TrebleInnerRadius && r <= BoardGeometry.TrebleOuterRadius) ||
                                    (r > BoardGeometry.DoubleInnerRadius && r <= BoardGeometry.DoubleOuterRadius);
                        baseColor = ring ? (dark ? k_Red : k_Green) : (dark ? k_Black : k_Cream);
                    }

                    float lum = Luma(baseColor);
                    Vector3 c;
                    if (lum < 0.12f)
                    {
                        // Black dye does not cover the fibres completely: brownish highlights shine through.
                        Vector3 fibreTint = new Vector3(0.2f, 0.16f, 0.12f);
                        float highlight = dome * edge * (0.35f + 0.65f * fibreId) * 0.55f + strand * 0.18f;
                        c = baseColor * (0.6f + 0.5f * edge) + fibreTint * highlight * 0.5f;
                        c *= 0.85f + 0.3f * paint;
                    }
                    else
                    {
                        float shade = 0.7f + 0.34f * dome * edge + 0.1f * (fibreId - 0.5f);
                        c = baseColor * shade;
                        // Natural fibres: some are yellower / darker.
                        Vector3 alt = lum > 0.5f ? new Vector3(0.78f, 0.66f, 0.45f) : baseColor * 0.75f;
                        c = Vector3.Lerp(c, alt * shade, Mathf.Clamp01((bundleId - 0.55f) * 1.6f) * 0.55f + strand * 0.12f);
                        c *= 0.9f + 0.2f * paint;
                    }
                    c *= 0.94f + 0.12f * grain;

                    // Contact shadow along the spider wires.
                    if (r < BoardGeometry.DoubleOuterRadius + 0.002f)
                    {
                        float d = BoardGeometry.DistanceToNearestWire(p, out _);
                        float s = d / 0.0011f;
                        c *= 1f - 0.5f * Mathf.Exp(-s * s);
                    }

                    // Wear: fluffed up fibres around the popular beds.
                    float density = 0f;
                    for (int z = 0; z < zones.Length; z++)
                    {
                        var zn = zones[z];
                        if (zn.z <= 0f) continue;
                        float dx = x - zn.x, dy = y - zn.y;
                        density += zn.z * Mathf.Exp(-(dx * dx + dy * dy) / (2f * zn.w * zn.w));
                    }
                    float fuzz = Mathf.Clamp01(wear * density);
                    if (fuzz > 0.001f)
                    {
                        float l = Luma(c);
                        Vector3 fluffy = new Vector3(l, l, l) * 1.1f + new Vector3(0.05f, 0.045f, 0.035f);
                        c = Vector3.Lerp(c, fluffy, fuzz * 0.3f * (0.6f + 0.4f * dome));
                    }

                    float hgt = dome * 0.55f + edge * 0.35f + strand * 0.2f + paint * 0.15f + grain * 0.08f;

                    // Old dart holes.
                    float hole = SampleHoles(grid, holes, p);
                    if (hole > 0f)
                    {
                        c *= 1f - 0.72f * hole;
                        hgt -= hole * 1.2f;
                    }

                    // Bevelled rim.
                    if (r > R - 0.0015f)
                    {
                        float k = Mathf.Clamp01((r - (R - 0.0015f)) / 0.0015f);
                        c *= 1f - 0.5f * k;
                    }

                    albedo.Pixels[py * size + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                    height[py * size + px] = hgt;
                }
            });

            // Scale the normal strength with the pixel size so 2K and 4K look the same.
            float strength = 1.6f * (size / 2048f);
            var normal = TextureOps.NormalMapFromHeight(height, size, size, strength, false);
            return new Result { Albedo = albedo, Normal = normal, Size = size };
        }

        static float Luma(Vector3 c) => c.x * 0.3f + c.y * 0.59f + c.z * 0.11f;

        static List<Hole> CreateHoles(float wear, int seed, Vector4[] zones)
        {
            var rng = new Rng(seed * 7 + 1);
            var holes = new List<Hole>();
            int count = Mathf.RoundToInt(wear * 2600f);
            float totalWeight = 0f;
            foreach (var z in zones) totalWeight += z.z;
            for (int i = 0; i < count; i++)
            {
                Vector2 p;
                if (rng.Value() < 0.18f)
                {
                    p = rng.InsideUnitCircle() * BoardGeometry.DoubleOuterRadius;
                }
                else
                {
                    float pick = rng.Value() * totalWeight;
                    Vector4 zone = zones[0];
                    foreach (var z in zones)
                    {
                        if (pick < z.z) { zone = z; break; }
                        pick -= z.z;
                    }
                    p = new Vector2(zone.x + rng.Gaussian() * zone.w * 1.1f, zone.y + rng.Gaussian() * zone.w * 1.3f);
                }
                holes.Add(new Hole { P = p, Radius = rng.Range(0.00022f, 0.0005f), Depth = rng.Range(0.5f, 1f) });
            }
            return holes;
        }

        static Dictionary<long, List<int>> BuildHoleGrid(List<Hole> holes, float cell)
        {
            var grid = new Dictionary<long, List<int>>();
            for (int i = 0; i < holes.Count; i++)
            {
                long key = Key(holes[i].P, cell);
                if (!grid.TryGetValue(key, out var list))
                {
                    list = new List<int>();
                    grid[key] = list;
                }
                list.Add(i);
            }
            return grid;
        }

        static long Key(Vector2 p, float cell)
        {
            int cx = Mathf.FloorToInt(p.x / cell), cy = Mathf.FloorToInt(p.y / cell);
            return ((long)cx << 32) ^ (uint)cy;
        }

        static float SampleHoles(Dictionary<long, List<int>> grid, List<Hole> holes, Vector2 p)
        {
            const float cell = 0.002f;
            int cx = Mathf.FloorToInt(p.x / cell), cy = Mathf.FloorToInt(p.y / cell);
            float best = 0f;
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    long key = ((long)(cx + ox) << 32) ^ (uint)(cy + oy);
                    if (!grid.TryGetValue(key, out var list)) continue;
                    foreach (int i in list)
                    {
                        var h = holes[i];
                        float d = (p - h.P).magnitude / h.Radius;
                        if (d < 1.6f)
                        {
                            float v = h.Depth * (1f - DartMath.SmoothStep01((d - 0.45f) / 1.15f));
                            if (v > best) best = v;
                        }
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// Stamps a fresh dart hole into an existing albedo (used when darts are pulled out during play).
        /// Returns the affected pixel rectangle.
        /// </summary>
        public static RectInt StampHole(TextureData albedo, Vector2 boardPoint, float radius, int seed)
        {
            float R = BoardGeometry.BoardRadius;
            int size = albedo.Width;
            float scale = size / (2f * R);
            float cx = (boardPoint.x + R) * scale;
            float cy = (boardPoint.y + R) * scale;
            float rp = Mathf.Max(0.9f, radius * scale);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rp * 2.2f)), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + rp * 2.2f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - rp * 2.2f)), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + rp * 2.2f));
            var rng = new Rng(seed);
            float stretchA = rng.Range(0.8f, 1.25f);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / (rp * stretchA), dy = (y + 0.5f - cy) / rp;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 2.2f) continue;
                    float dark = 1f - DartMath.SmoothStep01((d - 0.4f) / 1.2f);
                    float jitter = 0.85f + 0.3f * Noise.Hash01(x, y, seed);
                    int i = y * size + x;
                    var c = albedo.Pixels[i];
                    float k = 1f - 0.6f * dark * jitter;
                    albedo.Pixels[i] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
                }
            }
            return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }
    }
}
