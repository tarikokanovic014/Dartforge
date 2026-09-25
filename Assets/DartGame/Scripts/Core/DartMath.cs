using System;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Small deterministic, thread-safe random generator (xorshift*). UnityEngine.Random is main-thread only,
    /// and procedural generation runs on worker threads.
    /// </summary>
    public sealed class Rng
    {
        ulong m_State;
        bool m_HasSpareGaussian;
        double m_SpareGaussian;

        public Rng(int seed)
        {
            m_State = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;
            if (m_State == 0) m_State = 1;
            NextULong();
        }

        public static Rng FromTime() => new Rng(Environment.TickCount ^ (int)DateTime.Now.Ticks);

        public ulong NextULong()
        {
            m_State ^= m_State >> 12;
            m_State ^= m_State << 25;
            m_State ^= m_State >> 27;
            return m_State * 0x2545F4914F6CDD1DUL;
        }

        /// <summary>Uniform in [0, 1).</summary>
        public float Value() => (float)((NextULong() >> 40) * (1.0 / (1UL << 24)));

        public double ValueD() => (NextULong() >> 11) * (1.0 / (1UL << 53));

        public float Range(float min, float max) => min + (max - min) * Value();

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(NextULong() % (ulong)(maxExclusive - minInclusive));
        }

        public bool Chance(float probability) => Value() < probability;

        /// <summary>Standard normal distributed value (Box-Muller).</summary>
        public float Gaussian()
        {
            if (m_HasSpareGaussian)
            {
                m_HasSpareGaussian = false;
                return (float)m_SpareGaussian;
            }

            double u, v, s;
            do
            {
                u = ValueD() * 2.0 - 1.0;
                v = ValueD() * 2.0 - 1.0;
                s = u * u + v * v;
            } while (s >= 1.0 || s == 0.0);

            double mul = Math.Sqrt(-2.0 * Math.Log(s) / s);
            m_SpareGaussian = v * mul;
            m_HasSpareGaussian = true;
            return (float)(u * mul);
        }

        public Vector2 InsideUnitCircle()
        {
            float a = Value() * Mathf.PI * 2f;
            float r = Mathf.Sqrt(Value());
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }
    }

    /// <summary>
    /// Stateless noise functions used by the procedural texture generators. All functions are pure and thread-safe.
    /// </summary>
    public static class Noise
    {
        public static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x27d4eb2dU;
                h ^= (uint)x * 0x85ebca6bU;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xc2b2ae35U;
                h *= 0x165667b1U;
                h ^= h >> 15;
                h *= 0x85ebca6bU;
                h ^= h >> 13;
                return h;
            }
        }

        public static uint Hash(int x, int y, int z, int seed) => Hash(x, (int)Hash(y, z, seed), seed + 101);

        /// <summary>Hash to [0,1).</summary>
        public static float Hash01(int x, int y, int seed) => (Hash(x, y, seed) & 0xFFFFFF) / 16777216f;

        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        /// <summary>Value noise in [0,1].</summary>
        public static float Value(float x, float y, int seed)
        {
            int xi = FastFloor(x);
            int yi = FastFloor(y);
            float tx = Fade(x - xi);
            float ty = Fade(y - yi);
            float a = Hash01(xi, yi, seed);
            float b = Hash01(xi + 1, yi, seed);
            float c = Hash01(xi, yi + 1, seed);
            float d = Hash01(xi + 1, yi + 1, seed);
            return Lerp(Lerp(a, b, tx), Lerp(c, d, tx), ty);
        }

        /// <summary>Value noise that tiles with the given integer period (used for textures wrapped around cylinders).</summary>
        public static float ValueTiled(float x, float y, int periodX, int periodY, int seed)
        {
            int xi = FastFloor(x);
            int yi = FastFloor(y);
            float tx = Fade(x - xi);
            float ty = Fade(y - yi);
            int x0 = Mod(xi, periodX), x1 = Mod(xi + 1, periodX);
            int y0 = Mod(yi, periodY), y1 = Mod(yi + 1, periodY);
            float a = Hash01(x0, y0, seed);
            float b = Hash01(x1, y0, seed);
            float c = Hash01(x0, y1, seed);
            float d = Hash01(x1, y1, seed);
            return Lerp(Lerp(a, b, tx), Lerp(c, d, tx), ty);
        }

        /// <summary>Fractal value noise in roughly [0,1].</summary>
        public static float Fbm(float x, float y, int octaves, int seed, float lacunarity = 2f, float gain = 0.5f)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x, y, seed + i * 131) * amp;
                norm += amp;
                x *= lacunarity;
                y *= lacunarity;
                amp *= gain;
            }
            return sum / norm;
        }

        /// <summary>
        /// Cellular (Worley) noise. Returns distance to closest feature point (f1), second closest (f2)
        /// and a random id of the closest cell in [0,1).
        /// </summary>
        public static void Worley(float x, float y, int seed, out float f1, out float f2, out float cellId)
        {
            int xi = FastFloor(x);
            int yi = FastFloor(y);
            f1 = 9f;
            f2 = 9f;
            cellId = 0f;
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    int cx = xi + ox, cy = yi + oy;
                    uint h = Hash(cx, cy, seed);
                    float px = cx + (h & 0xFFFF) / 65536f;
                    float py = cy + ((h >> 16) & 0xFFFF) / 65536f;
                    float dx = px - x, dy = py - y;
                    float d = dx * dx + dy * dy;
                    if (d < f1)
                    {
                        f2 = f1;
                        f1 = d;
                        cellId = Hash01(cx, cy, seed + 7);
                    }
                    else if (d < f2)
                    {
                        f2 = d;
                    }
                }
            }
            f1 = (float)Math.Sqrt(f1);
            f2 = (float)Math.Sqrt(f2);
        }

        public static int FastFloor(float v)
        {
            int i = (int)v;
            return v < i ? i - 1 : i;
        }

        public static int Mod(int a, int m)
        {
            int r = a % m;
            return r < 0 ? r + m : r;
        }

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }

    public static class DartMath
    {
        public static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float Remap(float v, float inMin, float inMax, float outMin, float outMax)
        {
            return outMin + (outMax - outMin) * ((v - inMin) / (inMax - inMin));
        }

        /// <summary>Wraps an angle in degrees to (-180, 180].</summary>
        public static float WrapAngle(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees <= -180f) degrees += 360f;
            return degrees;
        }

        /// <summary>Closest distance between segment p0-p1 and segment q0-q1. Returns parameters on both segments.</summary>
        public static float SegmentSegmentDistance(Vector3 p0, Vector3 p1, Vector3 q0, Vector3 q1, out float s, out float t)
        {
            Vector3 d1 = p1 - p0;
            Vector3 d2 = q1 - q0;
            Vector3 r = p0 - q0;
            float a = Vector3.Dot(d1, d1);
            float e = Vector3.Dot(d2, d2);
            float f = Vector3.Dot(d2, r);
            const float eps = 1e-12f;

            if (a <= eps && e <= eps)
            {
                s = t = 0f;
                return (p0 - q0).magnitude;
            }

            if (a <= eps)
            {
                s = 0f;
                t = Mathf.Clamp01(f / e);
            }
            else
            {
                float c = Vector3.Dot(d1, r);
                if (e <= eps)
                {
                    t = 0f;
                    s = Mathf.Clamp01(-c / a);
                }
                else
                {
                    float b = Vector3.Dot(d1, d2);
                    float denom = a * e - b * b;
                    s = denom > eps ? Mathf.Clamp01((b * f - c * e) / denom) : 0f;
                    t = (b * s + f) / e;
                    if (t < 0f)
                    {
                        t = 0f;
                        s = Mathf.Clamp01(-c / a);
                    }
                    else if (t > 1f)
                    {
                        t = 1f;
                        s = Mathf.Clamp01((b - c) / a);
                    }
                }
            }

            Vector3 c1 = p0 + d1 * s;
            Vector3 c2 = q0 + d2 * t;
            return (c1 - c2).magnitude;
        }

        /// <summary>Intersects segment a-b with the triangle (v0,v1,v2). Returns true and the segment parameter on hit.</summary>
        public static bool SegmentTriangle(Vector3 a, Vector3 b, Vector3 v0, Vector3 v1, Vector3 v2, out float t)
        {
            t = 0f;
            Vector3 dir = b - a;
            Vector3 e1 = v1 - v0;
            Vector3 e2 = v2 - v0;
            Vector3 p = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-12f) return false;
            float inv = 1f / det;
            Vector3 s = a - v0;
            float u = Vector3.Dot(s, p) * inv;
            if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(dir, q) * inv;
            if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(e2, q) * inv;
            return t >= 0f && t <= 1f;
        }
    }
}
