using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Procedural textures of the venues (brick, concrete, wallpaper, rug, plywood, LED scoreboard, poster).
    /// Pure CPU code: runs on a worker thread while the old venue is still visible.
    /// </summary>
    public static class VenueTextures
    {
        static Vector3 V(float r, float g, float b) => new Vector3(r, g, b);

        /// <summary>Red brick wall in running bond. One tile = 1 × 1 m (4 bricks wide, 14 courses).</summary>
        public static void Brick(int size, int seed, out TextureData albedo, out TextureData normal)
        {
            var alb = new TextureData(size, size);
            var h = new float[size * size];
            const int courses = 14, perRow = 4;
            const float mortar = 0.011f; // metres
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / size, y = (py + 0.5f) / size; // metres
                    int row = Mathf.FloorToInt(y * courses);
                    float rowY = y * courses - row;
                    float shifted = x * perRow + (row % 2 == 0 ? 0f : 0.5f);
                    int col = Mathf.FloorToInt(shifted);
                    float colX = shifted - col;
                    int brickId = (int)Noise.Hash(Noise.Mod(col, perRow), row, seed);
                    float id = (brickId & 0xFFFF) / 65535f;
                    float id2 = ((brickId >> 16) & 0xFFFF) / 65535f;

                    float dx = Mathf.Min(colX, 1f - colX) / perRow; // metres to the vertical joint
                    float dy = Mathf.Min(rowY, 1f - rowY) / courses;
                    float edge = Mathf.Min(dx, dy);
                    float brick = DartMath.SmoothStep01((edge - mortar * 0.5f) / 0.0025f);

                    float n = Noise.ValueTiled(x * 90f, y * 90f, 90, 90, seed + 3);
                    float n2 = Noise.ValueTiled(x * 14f, y * 14f, 14, 14, seed + 5);
                    Vector3 baseCol = Vector3.Lerp(V(0.42f, 0.16f, 0.1f), V(0.6f, 0.27f, 0.17f), id);
                    if (id2 > 0.86f) baseCol = Vector3.Lerp(baseCol, V(0.25f, 0.12f, 0.09f), 0.6f); // burnt bricks
                    if (id2 < 0.08f) baseCol = Vector3.Lerp(baseCol, V(0.66f, 0.46f, 0.32f), 0.5f); // pale ones
                    Vector3 brickCol = baseCol * (0.82f + 0.3f * n) * (0.9f + 0.15f * n2);
                    Vector3 mortarCol = V(0.56f, 0.54f, 0.5f) * (0.85f + 0.25f * n);
                    Vector3 c = Vector3.Lerp(mortarCol, brickCol, brick);
                    // Soot and dust towards the floor and in patches.
                    float dirt = Noise.ValueTiled(x * 3f, y * 3f, 3, 3, seed + 9);
                    c *= 0.86f + 0.2f * dirt;
                    alb.Pixels[py * size + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                    h[py * size + px] = brick * (0.75f + 0.25f * n) + n2 * 0.05f;
                }
            });
            albedo = alb;
            normal = TextureOps.NormalMapFromHeight(h, size, size, size / 160f, true);
        }

        /// <summary>Smoothed concrete with stains and pores. One tile = 2 × 2 m.</summary>
        public static void Concrete(int size, float brightness, int seed, out TextureData albedo, out TextureData normal)
        {
            var alb = new TextureData(size, size);
            var h = new float[size * size];
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    // Several octaves so no grid of the value noise shows.
                    float big = Noise.ValueTiled(u * 4f, v * 4f, 4, 4, seed) * 0.45f + Noise.ValueTiled(u * 9f, v * 9f, 9, 9, seed + 11) * 0.35f
                                + Noise.ValueTiled(u * 19f, v * 19f, 19, 19, seed + 12) * 0.2f;
                    float mid = Noise.ValueTiled(u * 41f, v * 41f, 41, 41, seed + 1) * 0.6f + Noise.ValueTiled(u * 83f, v * 83f, 83, 83, seed + 13) * 0.4f;
                    float fine = Noise.ValueTiled(u * 260f, v * 260f, 260, 260, seed + 2);
                    float pore = Noise.ValueTiled(u * 520f, v * 520f, 520, 520, seed + 4);
                    float stainN = Noise.ValueTiled(u * 6f, v * 6f, 6, 6, seed + 7) * 0.6f + Noise.ValueTiled(u * 13f, v * 13f, 13, 13, seed + 8) * 0.4f;
                    float stain = DartMath.SmoothStep01((stainN - 0.58f) * 3f);
                    float l = brightness * (0.82f + 0.22f * big + 0.08f * mid + 0.06f * fine);
                    l *= 1f - 0.25f * stain;
                    if (pore > 0.93f) l *= 0.6f;
                    alb.Pixels[py * size + px] = TextureOps.ToColor32(l * 1.0f, l * 0.99f, l * 0.96f, 1f);
                    h[py * size + px] = big * 0.3f + mid * 0.2f + fine * 0.2f - (pore > 0.93f ? 0.5f : 0f);
                }
            });
            albedo = alb;
            normal = TextureOps.NormalMapFromHeight(h, size, size, size / 300f, true);
        }

        /// <summary>Striped wallpaper with a small diamond motif (living room). One tile = 0.5 × 0.5 m.</summary>
        public static TextureData Wallpaper(int size, int seed)
        {
            var tex = new TextureData(size, size);
            Vector3 baseCol = V(0.29f, 0.35f, 0.3f), stripe = V(0.36f, 0.42f, 0.36f), motif = V(0.62f, 0.56f, 0.4f);
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    // Five stripe pairs per tile.
                    float su = u * 5f - Mathf.Floor(u * 5f);
                    float s = DartMath.SmoothStep01((0.18f - Mathf.Abs(su - 0.5f)) / 0.01f);
                    Vector3 c = Vector3.Lerp(baseCol, stripe, s);
                    // Thin gold pinstripes at the stripe edges.
                    float pin = Mathf.Abs(Mathf.Abs(su - 0.5f) - 0.2f);
                    c = Vector3.Lerp(c, motif, DartMath.SmoothStep01((0.006f - pin) / 0.003f) * 0.7f);
                    // Diamonds between the stripes.
                    float mu = su < 0.5f ? su : su - 1f; // -0.5..0.5 around the gap between two stripes
                    float mv = v * 10f - Mathf.Floor(v * 10f) - 0.5f;
                    float d = Mathf.Abs(mu) * 2.2f + Mathf.Abs(mv) * 0.35f;
                    c = Vector3.Lerp(c, motif, DartMath.SmoothStep01((0.08f - d) / 0.015f) * 0.55f);
                    float paper = Noise.ValueTiled(u * 200f, v * 200f, 200, 200, seed);
                    c *= 0.93f + 0.1f * paper;
                    tex.Pixels[py * size + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>Oriental style rug (red field, navy border, cream lines, a medallion). Not tiled.</summary>
        public static TextureData Rug(int w, int h, int seed)
        {
            var tex = new TextureData(w, h);
            Vector3 red = V(0.46f, 0.08f, 0.07f), navy = V(0.08f, 0.1f, 0.22f), cream = V(0.82f, 0.74f, 0.58f), gold = V(0.66f, 0.46f, 0.16f);
            TextureData.ForRows(h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    float u = (px + 0.5f) / w, v = (py + 0.5f) / h;
                    float bx = Mathf.Min(u, 1f - u) * w, by = Mathf.Min(v, 1f - v) * h;
                    float b = Mathf.Min(bx, by) / Mathf.Min(w, h); // 0 at the edge
                    Vector3 c;
                    if (b < 0.012f) c = cream * 0.8f; // fringe edge
                    else if (b < 0.075f)
                    {
                        // Border with a repeating motif.
                        float along = bx < by ? v * h / Mathf.Min(w, h) : u * w / Mathf.Min(w, h);
                        float m = Mathf.Abs(Mathf.Sin(along * 40f)) * Mathf.Abs(Mathf.Sin((b - 0.012f) / 0.063f * Mathf.PI));
                        c = Vector3.Lerp(navy, gold, DartMath.SmoothStep01((m - 0.55f) * 6f));
                    }
                    else if (b < 0.085f) c = cream;
                    else
                    {
                        c = red;
                        // Medallion in the centre: diamond rings.
                        float cx = Mathf.Abs(u - 0.5f) * w / Mathf.Min(w, h), cy = Mathf.Abs(v - 0.5f) * h / Mathf.Min(w, h);
                        float dia = cx + cy * 0.75f;
                        if (dia < 0.18f) c = navy;
                        if (Mathf.Abs(dia - 0.18f) < 0.008f || Mathf.Abs(dia - 0.1f) < 0.006f) c = cream;
                        if (dia < 0.05f) c = gold;
                        // Small flowers on the field.
                        float fu = u * 18f - Mathf.Floor(u * 18f) - 0.5f, fv = v * 26f - Mathf.Floor(v * 26f) - 0.5f;
                        if (dia > 0.2f && fu * fu + fv * fv < 0.03f) c = Vector3.Lerp(c, gold, 0.6f);
                    }
                    float pile = Noise.Value(px * 0.9f, py * 0.9f, seed);
                    float wear = Noise.Fbm(u * 4f, v * 4f, 3, seed + 3);
                    c *= 0.82f + 0.22f * pile;
                    c = Vector3.Lerp(c, c * 0.8f + V(0.06f, 0.05f, 0.04f), Mathf.Clamp01((wear - 0.55f) * 2f));
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>
        /// Plywood backboard (1 × 1 m, board in the middle) peppered with old dart holes around the catch ring,
        /// most of them above the 20 and around the 19 – where the misses really go.
        /// </summary>
        public static TextureData Plywood(int size, int seed)
        {
            var tex = new TextureData(size, size);
            var holes = new float[size * size];
            var rng = new Rng(seed);
            float pxPerM = size / 1f;
            for (int i = 0; i < 1600; i++)
            {
                float a;
                float pick = rng.Value();
                if (pick < 0.45f) a = rng.Gaussian() * 22f;                // above the 20 (PointAt: 0° = top)
                else if (pick < 0.7f) a = 192f + rng.Gaussian() * 25f;     // around 3 and 19
                else a = rng.Range(0f, 360f);
                float r = DartboardMeshes.SurroundOuterRadius + 0.004f + Mathf.Abs(rng.Gaussian()) * 0.045f;
                Vector2 p = BoardGeometry.PointAt(a, r) * pxPerM + new Vector2(size * 0.5f, size * 0.5f);
                float rad = rng.Range(0.9f, 1.8f);
                int x0 = Mathf.FloorToInt(p.x - rad - 1), x1 = Mathf.CeilToInt(p.x + rad + 1);
                int y0 = Mathf.FloorToInt(p.y - rad - 1), y1 = Mathf.CeilToInt(p.y + rad + 1);
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(size - 1, y1); y++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(size - 1, x1); x++)
                    {
                        float d = new Vector2(x + 0.5f - p.x, y + 0.5f - p.y).magnitude;
                        float k = Mathf.Clamp01(1f - (d - rad * 0.5f) / rad);
                        if (k > holes[y * size + x]) holes[y * size + x] = k;
                    }
            }
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    float warp = Noise.Fbm(u * 3f, v * 12f, 3, seed + 1) * 2f;
                    float grain = Mathf.Sin((v * 60f + warp * 4f) * Mathf.PI) * 0.5f + 0.5f;
                    float fine = Noise.Value(u * 900f, v * 60f, seed + 2);
                    Vector3 c = Vector3.Lerp(V(0.6f, 0.45f, 0.29f), V(0.76f, 0.62f, 0.43f), grain * 0.6f + fine * 0.4f);
                    float knot = Noise.Value(u * 7f, v * 7f, seed + 5);
                    if (knot > 0.9f) c *= 0.78f;
                    // A darker, dirty ring around the board from hands pulling darts.
                    float r = new Vector2(u - 0.5f, v - 0.5f).magnitude;
                    c *= 1f - 0.18f * Mathf.Exp(-Mathf.Pow((r - 0.38f) / 0.05f, 2f));
                    c *= 1f - 0.82f * holes[py * size + px];
                    tex.Pixels[py * size + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>
        /// LED scoreboard: dot matrix with glowing text. Line 0 is the red header, the others warm white.
        /// Used as emission map (black = off).
        /// </summary>
        public static TextureData LedScreen(int w, int h, IList<string> lines, int seed)
        {
            var tex = new TextureData(w, h);
            int count = Mathf.Max(5, lines.Count + 1);
            var masks = new float[count][];
            float lineH = h / (float)count;
            for (int i = 0; i < lines.Count && i < count; i++)
            {
                masks[i] = new float[w * h];
                if (string.IsNullOrEmpty(lines[i])) continue;
                float width = Mathf.Max(0.01f, StrokeFont.Measure(lines[i], 0.14f));
                float cap = Mathf.Min(lineH * (i == 0 ? 0.6f : 0.5f), w * 0.86f / width);
                var strokes = TextureOps.TextStrokes(lines[i], new Vector2(w * 0.5f, h - lineH * (i + 0.75f)), cap, 0.14f);
                TextureOps.RasterStrokes(masks[i], w, h, strokes, Mathf.Max(1.6f, cap * 0.08f), 1.4f);
            }
            const int cell = 4;
            TextureData.ForRows(h, py =>
            {
                int cy = py / cell;
                float fy = (py % cell + 0.5f) / cell - 0.5f;
                for (int px = 0; px < w; px++)
                {
                    int cx = px / cell;
                    float fx = (px % cell + 0.5f) / cell - 0.5f;
                    float dot = DartMath.SmoothStep01((0.36f - Mathf.Sqrt(fx * fx + fy * fy)) / 0.12f);
                    int sx = Mathf.Min(w - 1, cx * cell + cell / 2), sy = Mathf.Min(h - 1, cy * cell + cell / 2);
                    Vector3 c = V(0.025f, 0.025f, 0.03f) * dot;
                    for (int i = 0; i < lines.Count && i < count; i++)
                    {
                        float m = masks[i][sy * w + sx];
                        if (m <= 0f) continue;
                        Vector3 on = i == 0 ? V(1f, 0.2f, 0.2f) : V(1f, 0.9f, 0.72f);
                        c = Vector3.Lerp(c, on * dot, Mathf.Clamp01(m * 1.4f));
                    }
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>Framed poster for the bar wall: big red "180", DARTFORGE and a slogan line.</summary>
        public static TextureData Poster(int w, int h, int seed)
        {
            var tex = new TextureData(w, h);
            var big = new float[w * h];
            var small = new float[w * h];
            TextureOps.RasterStrokes(big, w, h, TextureOps.TextStrokes("180", new Vector2(w * 0.5f, h * 0.44f), h * 0.2f, 0.12f), h * 0.017f, 1.5f);
            TextureOps.RasterStrokes(small, w, h, TextureOps.TextStrokes("DARTFORGE", new Vector2(w * 0.5f, h * 0.8f), h * 0.06f, 0.16f), h * 0.0055f, 1.2f);
            TextureOps.RasterStrokes(small, w, h, TextureOps.TextStrokes("WIRF DIE 180", new Vector2(w * 0.5f, h * 0.17f), h * 0.035f, 0.2f), h * 0.0035f, 1.2f);
            TextureData.ForRows(h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    float u = (px + 0.5f) / w, v = (py + 0.5f) / h;
                    float paper = Noise.Value(px * 0.7f, py * 0.7f, seed);
                    Vector3 c = V(0.05f, 0.05f, 0.055f) * (0.9f + 0.2f * paper);
                    // Diagonal red light streak like the website hero.
                    float streak = Mathf.Exp(-Mathf.Pow((u - v * 0.7f - 0.1f) / 0.08f, 2f));
                    c += V(0.25f, 0.03f, 0.03f) * streak;
                    float frameD = Mathf.Min(Mathf.Min(u, 1f - u) * w, Mathf.Min(v, 1f - v) * h);
                    if (frameD < w * 0.035f && frameD > w * 0.028f) c = V(0.85f, 0.8f, 0.7f);
                    c = Vector3.Lerp(c, V(0.95f, 0.2f, 0.2f), big[py * w + px]);
                    c = Vector3.Lerp(c, V(0.92f, 0.88f, 0.8f), small[py * w + px]);
                    // Aged paper.
                    c *= 0.92f + 0.1f * Noise.Fbm(u * 6f, v * 6f, 3, seed + 2);
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>Abstract painting for the living room walls (colour fields with soft edges).</summary>
        public static TextureData Painting(int w, int h, int seed)
        {
            var tex = new TextureData(w, h);
            var rng = new Rng(seed);
            Vector3[] palette = { V(0.75f, 0.32f, 0.16f), V(0.12f, 0.2f, 0.32f), V(0.85f, 0.74f, 0.5f), V(0.3f, 0.42f, 0.3f), V(0.6f, 0.12f, 0.1f) };
            int bands = 3 + (int)(rng.Value() * 2f);
            var cuts = new float[bands];
            for (int i = 0; i < bands; i++) cuts[i] = (i + 1f) / (bands + 1f) + rng.Range(-0.06f, 0.06f);
            int offset = (int)(rng.Value() * palette.Length);
            TextureData.ForRows(h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    float u = (px + 0.5f) / w, v = (py + 0.5f) / h;
                    float wob = (Noise.Fbm(u * 6f, v * 2f, 3, seed) - 0.5f) * 0.05f;
                    int band = 0;
                    for (int i = 0; i < bands; i++) if (v + wob > cuts[i]) band = i + 1;
                    Vector3 c = palette[(band + offset) % palette.Length];
                    float brush = Noise.Value(u * 60f, v * 300f, seed + 3);
                    c *= 0.88f + 0.2f * brush;
                    // Canvas weave.
                    c *= 0.96f + 0.05f * Mathf.Sin(px * 1.7f) * Mathf.Sin(py * 1.7f);
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }
    }
}
