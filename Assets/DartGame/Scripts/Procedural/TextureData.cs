using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Engine independent RGBA8 image. Row 0 is the bottom row (Unity texture convention, V = 0).
    /// </summary>
    public sealed class TextureData
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color32[] Pixels;
        /// <summary>True for data textures (normal maps, masks) that must not be sRGB decoded.</summary>
        public readonly bool Linear;

        public TextureData(int width, int height, bool linear = false)
        {
            Width = width;
            Height = height;
            Linear = linear;
            Pixels = new Color32[width * height];
        }

        public Color32 this[int x, int y]
        {
            get => Pixels[y * Width + x];
            set => Pixels[y * Width + x] = value;
        }

        public void Fill(Color32 c)
        {
            for (int i = 0; i < Pixels.Length; i++) Pixels[i] = c;
        }

        /// <summary>Runs <paramref name="body"/> for every row in parallel.</summary>
        public static void ForRows(int height, Action<int> body)
        {
            Parallel.For(0, height, body);
        }
    }

    public static class TextureOps
    {
        public static byte ToByte(float v)
        {
            v = v * 255f + 0.5f;
            if (v <= 0f) return 0;
            if (v >= 255f) return 255;
            return (byte)v;
        }

        public static Color32 ToColor32(float r, float g, float b, float a = 1f) => new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(a));

        public static Color32 ToColor32(Color c) => ToColor32(c.r, c.g, c.b, c.a);

        /// <summary>Converts a height field into a tangent space normal map (RGB = xyz, A = 1).</summary>
        public static TextureData NormalMapFromHeight(float[] height, int w, int h, float strength, bool wrap)
        {
            var tex = new TextureData(w, h, true);
            TextureData.ForRows(h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    float hl = Sample(height, w, h, x - 1, y, wrap);
                    float hr = Sample(height, w, h, x + 1, y, wrap);
                    float hd = Sample(height, w, h, x, y - 1, wrap);
                    float hu = Sample(height, w, h, x, y + 1, wrap);
                    float dx = (hr - hl) * 0.5f * strength;
                    float dy = (hu - hd) * 0.5f * strength;
                    float inv = 1f / Mathf.Sqrt(dx * dx + dy * dy + 1f);
                    float nx = -dx * inv, ny = -dy * inv, nz = inv;
                    tex.Pixels[y * w + x] = ToColor32(nx * 0.5f + 0.5f, ny * 0.5f + 0.5f, nz * 0.5f + 0.5f, 1f);
                }
            });
            return tex;
        }

        static float Sample(float[] hgt, int w, int h, int x, int y, bool wrap)
        {
            if (wrap)
            {
                x = Noise.Mod(x, w);
                y = Noise.Mod(y, h);
            }
            else
            {
                x = Mathf.Clamp(x, 0, w - 1);
                y = Mathf.Clamp(y, 0, h - 1);
            }
            return hgt[y * w + x];
        }

        public static TextureData FlatNormal(int size = 4)
        {
            var t = new TextureData(size, size, true);
            t.Fill(new Color32(128, 128, 255, 255));
            return t;
        }

        /// <summary>
        /// Rasterises strokes (in pixel coordinates) into a coverage buffer with anti-aliased round caps.
        /// </summary>
        public static void RasterStrokes(float[] coverage, int w, int h, List<List<Vector2>> strokes, float halfWidth, float softness = 1f)
        {
            foreach (var s in strokes)
            {
                if (s.Count == 1)
                {
                    RasterSegment(coverage, w, h, s[0], s[0], halfWidth, softness);
                    continue;
                }
                for (int i = 0; i + 1 < s.Count; i++)
                    RasterSegment(coverage, w, h, s[i], s[i + 1], halfWidth, softness);
            }
        }

        public static void RasterSegment(float[] coverage, int w, int h, Vector2 a, Vector2 b, float halfWidth, float softness)
        {
            float pad = halfWidth + softness + 1f;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - pad));
            int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + pad));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - pad));
            int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + pad));
            Vector2 ab = b - a;
            float len2 = Mathf.Max(1e-8f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float d = (p - (a + ab * t)).magnitude;
                    float c = Mathf.Clamp01((halfWidth + softness * 0.5f - d) / Mathf.Max(0.001f, softness));
                    int i = y * w + x;
                    if (c > coverage[i]) coverage[i] = c;
                }
            }
        }

        /// <summary>Lays out text with the stroke font and transforms it into pixel coordinates.</summary>
        public static List<List<Vector2>> TextStrokes(string text, Vector2 origin, float capHeightPx, float tracking = 0.08f, float angleDeg = 0f, bool centered = true)
        {
            var strokes = StrokeFont.Layout(text, tracking);
            var b = StrokeFont.Bounds(strokes);
            Vector2 center = new Vector2(b.width * 0.5f, 0.5f);
            float rad = angleDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            foreach (var st in strokes)
            {
                for (int i = 0; i < st.Count; i++)
                {
                    Vector2 p = st[i];
                    if (centered) p -= center;
                    p *= capHeightPx;
                    p = new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
                    st[i] = p + origin;
                }
            }
            return strokes;
        }
    }
}
