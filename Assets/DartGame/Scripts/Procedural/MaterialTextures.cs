using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>Procedural textures for darts and the room. All functions are pure and thread safe.</summary>
    public static class MaterialTextures
    {
        // ----- Flights ----------------------------------------------------------------------------------------------

        /// <summary>
        /// Printed flight design. U runs along the dart axis (0 = front of the flight), V along the span
        /// (0 = spine). Patterns are evaluated in millimetres so they are not stretched.
        /// </summary>
        public static TextureData Flight(DartDesign d, int size = 512)
        {
            var tex = new TextureData(size, size);
            var outline = DartProfiles.FlightOutline(d.flightShape);
            float len = DartProfiles.FlightLength(d.flightShape);
            float span = 0f;
            foreach (var p in outline) span = Mathf.Max(span, p.y);

            Color a = d.flightColorA, b = d.flightColorB, c = d.flightColorC;

            // Initials rendered with the stroke font.
            float[] textCov = null;
            if (!string.IsNullOrEmpty(d.flightText))
            {
                textCov = new float[size * size];
                float capMm = span * 0.42f;
                // Text is laid out in mm, then converted to pixels (x = axial, y = span).
                var strokes = StrokeFont.Layout(d.flightText, 0.12f);
                var bounds = StrokeFont.Bounds(strokes);
                float scale = capMm;
                float widthMm = bounds.width * scale;
                float maxWidth = len * 0.62f;
                if (widthMm > maxWidth)
                {
                    scale *= maxWidth / widthMm;
                    widthMm = maxWidth;
                }
                Vector2 originMm = new Vector2(len * 0.6f - widthMm * 0.5f, span * 0.56f - scale * 0.5f);
                var px = new List<List<Vector2>>();
                foreach (var s in strokes)
                {
                    var o = new List<Vector2>(s.Count);
                    foreach (var p in s)
                    {
                        Vector2 mm = originMm + p * scale;
                        o.Add(new Vector2(mm.x / len * size, mm.y / span * size));
                    }
                    px.Add(o);
                }
                float halfW = scale * 0.085f / span * size;
                TextureOps.RasterStrokes(textCov, size, size, px, halfW, 1.5f);
            }

            var rngSeed = d.id != null ? d.id.GetHashCode() : 1;

            TextureData.ForRows(size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    float xm = u * len, ym = v * span;
                    Color col = Pattern(d.flightPattern, xm, ym, len, span, a, b, c, rngSeed);

                    float edge = DistanceToOutline(outline, new Vector2(xm, ym));
                    if (d.flightPattern == FlightPattern.Border)
                    {
                        if (edge > 0.7f && edge < 3.2f) col = b;
                        else if (edge >= 3.2f && edge < 3.8f) col = c;
                    }
                    // Thin darker edge along the outline (cut edge of the printed film).
                    if (edge < 0.7f) col = Color.Lerp(col * 0.55f, col, edge / 0.7f);

                    if (textCov != null)
                    {
                        float t = textCov[y * size + x];
                        if (t > 0f)
                        {
                            Color ink = ContrastInk(col, c);
                            // Slight outline for readability.
                            col = Color.Lerp(col, ink, t);
                        }
                    }

                    // Film texture: very subtle noise.
                    float n = Noise.Value(xm * 3f, ym * 3f, rngSeed) * 0.02f - 0.01f;
                    col = new Color(col.r + n, col.g + n, col.b + n, 1f);
                    tex.Pixels[y * size + x] = TextureOps.ToColor32(col.r, col.g, col.b, 1f);
                }
            });
            return tex;
        }

        static Color ContrastInk(Color background, Color preferred)
        {
            float lb = background.r * 0.3f + background.g * 0.59f + background.b * 0.11f;
            float lp = preferred.r * 0.3f + preferred.g * 0.59f + preferred.b * 0.11f;
            if (Mathf.Abs(lb - lp) > 0.3f) return preferred;
            return lb > 0.5f ? new Color(0.03f, 0.03f, 0.03f) : new Color(0.97f, 0.97f, 0.97f);
        }

        static Color Pattern(FlightPattern p, float x, float y, float len, float span, Color a, Color b, Color c, int seed)
        {
            switch (p)
            {
                case FlightPattern.Solid:
                    return a;
                case FlightPattern.TwoTone:
                    return (x / len) * 0.9f + (y / span) < 1.05f ? a : b;
                case FlightPattern.Stripes:
                {
                    float k = (x + y) / 5.2f;
                    float f = k - Mathf.Floor(k);
                    if (f < 0.12f) return c;
                    return Mathf.FloorToInt(k) % 2 == 0 ? a : b;
                }
                case FlightPattern.Border:
                    return a;
                case FlightPattern.Flames:
                {
                    // Flame tongues licking from the back of the flight towards the front.
                    float t = x / len;
                    float wobble = (Noise.Fbm(y * 0.18f, t * 1.5f, 2, seed + 3) - 0.5f) * 0.25f;
                    float tongue = 0.5f + 0.5f * Mathf.Sin(y * 0.62f + wobble * 8f);
                    tongue = Mathf.Pow(tongue, 1.6f);
                    float front = 0.72f - 0.5f * tongue + wobble;
                    if (t > front + 0.2f) return c;
                    if (t > front + 0.06f) return b;
                    if (t > front) return Color.Lerp(a, b, 0.5f);
                    return a;
                }
                case FlightPattern.Dots:
                {
                    float cell = 5.5f;
                    float gx = x / cell, gy = y / cell;
                    if (Mathf.FloorToInt(gy) % 2 != 0) gx += 0.5f;
                    float fx = gx - Mathf.Floor(gx) - 0.5f, fy = gy - Mathf.Floor(gy) - 0.5f;
                    return fx * fx + fy * fy < 0.09f ? b : a;
                }
                case FlightPattern.Checker:
                {
                    int ix = Mathf.FloorToInt(x / 4.6f), iy = Mathf.FloorToInt(y / 4.6f);
                    return ((ix + iy) & 1) == 0 ? a : b;
                }
                case FlightPattern.Tricolor:
                {
                    float t = y / span;
                    return t < 0.36f ? a : t < 0.68f ? b : c;
                }
                case FlightPattern.Gradient:
                {
                    float t = Mathf.Clamp01(x / len * 0.8f + y / span * 0.35f);
                    Color g = Color.Lerp(a, b, t);
                    float hl = Mathf.Exp(-Mathf.Pow((y / span - 0.7f) * 5f, 2f)) * 0.25f;
                    return Color.Lerp(g, c, hl);
                }
                case FlightPattern.Target:
                {
                    Vector2 center = new Vector2(len * 0.62f, span * 0.52f);
                    float r = (new Vector2(x, y) - center).magnitude;
                    if (r < 2.2f) return c;
                    return Mathf.FloorToInt((r - 2.2f) / 2.8f) % 2 == 0 ? b : a;
                }
                case FlightPattern.Star:
                {
                    Vector2 center = new Vector2(len * 0.6f, span * 0.52f);
                    Vector2 q = new Vector2(x, y) - center;
                    float ang = Mathf.Atan2(q.x, q.y);
                    float r = q.magnitude;
                    float k = Mathf.Cos(2.5f * ang * 2f) * 0.5f + 0.5f; // 5 points
                    float starR = Mathf.Lerp(3.6f, 9f, Mathf.Pow(k, 3f));
                    if (r < starR) return b;
                    if (r < starR + 0.9f) return c;
                    return a;
                }
            }
            return a;
        }

        static float DistanceToOutline(List<Vector2> outline, Vector2 p)
        {
            float best = float.MaxValue;
            // Only the outer edge (skip the closing segment on the spine).
            for (int i = 0; i + 1 < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[i + 1];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (p - (a + ab * t)).magnitude;
                if (d < best) best = d;
            }
            return best;
        }

        // ----- Barrel / tip details ---------------------------------------------------------------------------

        /// <summary>Tileable diamond knurl normal map (one tile = 8 × 8 diamonds).</summary>
        public static TextureData KnurlNormal(int size = 256)
        {
            var h = new float[size * size];
            const int diamonds = 8;
            TextureData.ForRows(size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * diamonds, v = (y + 0.5f) / size * diamonds;
                    float a = Tri(u + v), b = Tri(u - v);
                    // Pyramids: height is the min of both cross-hatched grooves.
                    h[y * size + x] = Mathf.Min(a, b);
                }
            });
            return TextureOps.NormalMapFromHeight(h, size, size, size / 18f, true);
        }

        static float Tri(float t)
        {
            float f = t - Mathf.Floor(t);
            return 1f - Mathf.Abs(f * 2f - 1f);
        }

        /// <summary>Tileable fine brushed / machined normal map for metal surfaces (lathe marks).</summary>
        public static TextureData MachinedNormal(int size = 256)
        {
            var h = new float[size * size];
            TextureData.ForRows(size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    // Rings around the barrel: variation along V only, plus tiny noise.
                    float v = (y + 0.5f) / size;
                    float n = Noise.ValueTiled(0.5f, v * 64f, 1, 64, 17) * 0.7f + Noise.ValueTiled(x / 8f, y / 2f, size / 8, size / 2, 21) * 0.3f;
                    h[y * size + x] = n;
                }
            });
            return TextureOps.NormalMapFromHeight(h, size, size, 1.2f, true);
        }

        /// <summary>2×2 twill carbon weave, tileable. Albedo (sRGB).</summary>
        public static TextureData CarbonWeave(int size = 256)
        {
            var tex = new TextureData(size, size);
            const int tows = 8;
            TextureData.ForRows(size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * tows, v = (y + 0.5f) / size * tows;
                    int iu = Mathf.FloorToInt(u), iv = Mathf.FloorToInt(v);
                    bool warp = ((iu + iv) / 2 & 1) == 0;
                    float fu = u - iu, fv = v - iv;
                    float across = warp ? fu : fv;
                    float along = warp ? fv : fu;
                    float shade = 0.55f + 0.45f * Mathf.Sin(across * Mathf.PI);
                    float sheen = warp ? 1f : 0.62f;
                    float fibre = 0.9f + 0.1f * Mathf.Sin(along * 40f + across * 3f);
                    float l = 0.05f + 0.13f * shade * sheen * fibre;
                    tex.Pixels[y * size + x] = TextureOps.ToColor32(l, l, l * 1.05f, 1f);
                }
            });
            return tex;
        }

        // ----- Room ----------------------------------------------------------------------------------------------

        /// <summary>Oak floor planks. One texture tile covers 2 × 2 m. Returns albedo and normal.</summary>
        public static void WoodFloor(int size, int seed, out TextureData albedo, out TextureData normal)
        {
            var alb = new TextureData(size, size);
            var h = new float[size * size];
            const float tile = 2f;
            const int rows = 14; // 2 m / 0.14 m ≈ 14 (tileable)
            float rowW = tile / rows;
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / size * tile, y = (py + 0.5f) / size * tile;
                    int row = Mathf.FloorToInt(y / rowW);
                    float inRow = y - row * rowW;
                    // Staggered plank ends.
                    float offset = Noise.Hash01(row, 0, seed) * tile;
                    float plankLen = 0.9f + Noise.Hash01(row, 1, seed) * 0.4f;
                    float xs = Mathf.Repeat(x + offset, tile);
                    int plank = Mathf.FloorToInt(xs / plankLen);
                    float inPlank = xs - plank * plankLen;
                    float plankId = Noise.Hash01(row * 31 + plank, 7, seed);

                    // Grain: stretched noise along the plank + growth rings.
                    float gx = xs * 4f, gy = inRow * 60f + plankId * 50f;
                    float warp = Noise.Fbm(gx * 0.6f, gy * 0.15f, 3, seed + 5) * 6f;
                    float rings = Mathf.Sin((gy + warp) * 1.4f) * 0.5f + 0.5f;
                    float fine = Noise.Value(xs * 180f, inRow * 900f, seed + 9);
                    float tone = 0.8f + 0.35f * plankId;

                    Vector3 light = new Vector3(0.62f, 0.43f, 0.26f), dark = new Vector3(0.40f, 0.25f, 0.13f);
                    Vector3 c = Vector3.Lerp(dark, light, rings * 0.6f + fine * 0.25f + 0.15f) * tone;

                    // Gaps between boards.
                    float gapSide = Mathf.Min(inRow, rowW - inRow);
                    float gapEnd = Mathf.Min(inPlank, plankLen - inPlank);
                    float gap = Mathf.Min(gapSide / 0.0015f, gapEnd / 0.0012f);
                    float gapK = Mathf.Clamp01(gap);
                    c *= 0.35f + 0.65f * gapK;

                    // Worn lacquer / dirt variation.
                    float dirt = Noise.Fbm(x * 1.5f, y * 1.5f, 3, seed + 13);
                    c *= 0.88f + 0.2f * dirt;

                    alb.Pixels[py * size + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                    h[py * size + px] = gapK * 0.6f + rings * 0.08f + fine * 0.05f;
                }
            });
            albedo = alb;
            normal = TextureOps.NormalMapFromHeight(h, size, size, size / 256f, true);
        }

        /// <summary>Dark stained walnut for the cabinet. Tileable, grain along X. 1 tile = 0.6 m.</summary>
        public static TextureData Walnut(int size, int seed)
        {
            var alb = new TextureData(size, size);
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    float warp = (Noise.ValueTiled(u * 4f, v * 8f, 4, 8, seed) - 0.5f) * 3f;
                    float rings = Mathf.Sin((v * 40f + warp) * Mathf.PI) * 0.5f + 0.5f;
                    float pores = Noise.ValueTiled(u * 256f, v * 32f, 256, 32, seed + 3);
                    Vector3 c = Vector3.Lerp(new Vector3(0.16f, 0.09f, 0.05f), new Vector3(0.3f, 0.18f, 0.1f), rings * 0.7f + pores * 0.3f);
                    alb.Pixels[py * size + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return alb;
        }

        /// <summary>Painted plaster wall. 1 tile = 1 m. Returns albedo and normal.</summary>
        public static void Plaster(int size, Color paint, int seed, out TextureData albedo, out TextureData normal)
        {
            var alb = new TextureData(size, size);
            var h = new float[size * size];
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    float big = Noise.ValueTiled(u * 6f, v * 6f, 6, 6, seed) * 0.6f + Noise.ValueTiled(u * 24f, v * 24f, 24, 24, seed + 1) * 0.4f;
                    float fine = Noise.ValueTiled(u * 160f, v * 160f, 160, 160, seed + 2);
                    float shade = 0.9f + 0.12f * big + 0.05f * fine;
                    alb.Pixels[py * size + px] = TextureOps.ToColor32(paint.r * shade, paint.g * shade, paint.b * shade, 1f);
                    h[py * size + px] = big * 0.5f + fine * 0.35f;
                }
            });
            albedo = alb;
            normal = TextureOps.NormalMapFromHeight(h, size, size, size / 180f, true);
        }

        /// <summary>Black EVA foam (surround) normal map, tileable.</summary>
        public static TextureData FoamNormal(int size, int seed)
        {
            var h = new float[size * size];
            TextureData.ForRows(size, py =>
            {
                for (int px = 0; px < size; px++)
                {
                    float u = (px + 0.5f) / size, v = (py + 0.5f) / size;
                    float n = Noise.ValueTiled(u * 96f, v * 96f, 96, 96, seed) * 0.6f + Noise.ValueTiled(u * 300f, v * 300f, 300, 300, seed + 1) * 0.4f;
                    h[py * size + px] = n;
                }
            });
            return TextureOps.NormalMapFromHeight(h, size, size, size / 220f, true);
        }

        /// <summary>
        /// Rubber dart mat seen from above: U across (0..1 = 0.6 m), V along the mat with V = 1 at the board and
        /// V = 0 three metres away. Includes the regulation distance markings, readable from the oche.
        /// </summary>
        public static TextureData DartMat(int w, int h, int seed)
        {
            var tex = new TextureData(w, h);
            const float matW = 0.6f, matL = 3.0f;
            var cov = new float[w * h];
            float pxPerM = h / matL;
            float YPx(float distanceFromBoard) => h - distanceFromBoard * pxPerM;

            void Line(float distance, float thicknessM)
            {
                float yPx = YPx(distance);
                TextureOps.RasterSegment(cov, w, h, new Vector2(w * 0.08f, yPx), new Vector2(w * 0.92f, yPx), thicknessM * pxPerM * 0.5f, 1.2f);
            }
            Line(BoardGeometry.ThrowDistance - 0.03f, 0.012f);
            Line(2.44f, 0.006f);

            var text = TextureOps.TextStrokes("2,37 M", new Vector2(w * 0.5f, YPx(BoardGeometry.ThrowDistance - 0.14f)), 0.045f * pxPerM, 0.1f);
            TextureOps.RasterStrokes(cov, w, h, text, 0.0035f * pxPerM, 1.2f);
            var text2 = TextureOps.TextStrokes("STEEL", new Vector2(w * 0.5f, YPx(BoardGeometry.ThrowDistance - 0.24f)), 0.03f * pxPerM, 0.12f);
            TextureOps.RasterStrokes(cov, w, h, text2, 0.0025f * pxPerM, 1.2f);
            var text3 = TextureOps.TextStrokes("2,44 M SOFT", new Vector2(w * 0.5f, YPx(2.44f + 0.07f)), 0.022f * pxPerM, 0.12f);
            TextureOps.RasterStrokes(cov, w, h, text3, 0.002f * pxPerM, 1.2f);

            TextureData.ForRows(h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    float x = (px + 0.5f) / w * matW, y = (py + 0.5f) / h * matL;
                    float n = Noise.Value(x * 400f, y * 400f, seed) * 0.5f + Noise.Fbm(x * 8f, y * 8f, 3, seed + 1) * 0.5f;
                    float border = Mathf.Min(x, matW - x);
                    Vector3 c = new Vector3(0.05f, 0.05f, 0.055f) * (0.85f + 0.3f * n);
                    if (border < 0.02f) c = new Vector3(0.12f, 0.12f, 0.13f) * (0.9f + 0.2f * n);
                    float t = cov[py * w + px];
                    // Slightly worn white print.
                    float wear = 0.75f + 0.25f * Noise.Value(x * 90f, y * 90f, seed + 7);
                    c = Vector3.Lerp(c, new Vector3(0.85f, 0.85f, 0.82f) * wear, t);
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>Side of the bristle board: dark vertical fibres. Tileable horizontally.</summary>
        public static TextureData SisalSide(int w, int h, int seed)
        {
            var tex = new TextureData(w, h);
            TextureData.ForRows(h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    float u = (px + 0.5f) / w, v = (py + 0.5f) / h;
                    float fib = Noise.ValueTiled(u * 400f, v * 6f, 400, 6, seed);
                    float fib2 = Noise.ValueTiled(u * 900f, v * 14f, 900, 14, seed + 1);
                    float l = 0.05f + 0.07f * fib + 0.04f * fib2;
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(l * 1.1f, l, l * 0.85f, 1f);
                }
            });
            return tex;
        }

        // ----- Chalkboard ---------------------------------------------------------------------------------------

        /// <summary>Slate chalkboard with smudges; lines of text are written in chalk.</summary>
        public static TextureData Chalkboard(int w, int h, IList<string> lines, int seed)
        {
            var tex = new TextureData(w, h);
            var cov = new float[w * h];
            float lineH = h / (float)Mathf.Max(6, lines.Count + 1);
            for (int i = 0; i < lines.Count; i++)
            {
                if (string.IsNullOrEmpty(lines[i])) continue;
                // Long lines are written smaller so they always fit on the board (nothing is cut off at the edge).
                float width = Mathf.Max(0.01f, StrokeFont.Measure(lines[i], 0.12f));
                float cap = Mathf.Min(lineH * 0.55f, w * 0.84f / width);
                var strokes = TextureOps.TextStrokes(lines[i], new Vector2(w * 0.08f, h - lineH * (i + 1)), cap, 0.12f, 0f, false);
                // Hand-written wobble.
                var rng = new Rng(seed + i * 17);
                foreach (var s in strokes)
                {
                    Vector2 jitter = new Vector2(rng.Range(-1f, 1f), rng.Range(-1f, 1f)) * cap * 0.02f;
                    for (int k = 0; k < s.Count; k++) s[k] += jitter;
                }
                TextureOps.RasterStrokes(cov, w, h, strokes, Mathf.Max(1.2f, cap * 0.055f), 1.5f);
            }

            TextureData.ForRows(h, py =>
            {
                for (int px = 0; px < w; px++)
                {
                    float u = (px + 0.5f) / w, v = (py + 0.5f) / h;
                    float smudge = Noise.Fbm(u * 5f, v * 3f, 4, seed);
                    float grain = Noise.Hash01(px, py, seed + 3);
                    Vector3 slate = new Vector3(0.09f, 0.115f, 0.1f) * (0.85f + 0.15f * grain);
                    slate = Vector3.Lerp(slate, new Vector3(0.24f, 0.26f, 0.25f), Mathf.Clamp01((smudge - 0.45f) * 1.2f) * 0.5f);
                    float chalk = cov[py * w + px];
                    // Chalk is grainy: breaks up with noise.
                    float chalkGrain = Noise.Value(px * 0.9f, py * 0.9f, seed + 5);
                    chalk *= Mathf.Clamp01(0.55f + chalkGrain * 0.75f);
                    Vector3 c = Vector3.Lerp(slate, new Vector3(0.88f, 0.9f, 0.88f), chalk);
                    tex.Pixels[py * w + px] = TextureOps.ToColor32(c.x, c.y, c.z, 1f);
                }
            });
            return tex;
        }

        /// <summary>Soft round blob texture (alpha) used for fake contact shadows and light pools.</summary>
        public static TextureData RadialGradient(int size, Color inner, float falloff = 2f)
        {
            var tex = new TextureData(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), falloff);
                    tex.Pixels[y * size + x] = TextureOps.ToColor32(inner.r, inner.g, inner.b, inner.a * a);
                }
            return tex;
        }
    }
}
