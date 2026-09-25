using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Radius profiles (surfaces of revolution) of the dart parts. Shared by the mass model and the mesh builder so
    /// that what you see is exactly what the physics weighs. All values in millimetres.
    /// </summary>
    public static class DartProfiles
    {
        public const float TipShankRadius = 1.15f;     // 2.3 mm steel point
        public const float TipConeLength = 6.5f;
        public const float TipHiddenLength = 7f;       // part of the point pressed into the barrel
        public const float RearThreadRadius = 2.35f;   // 2BA thread hole in the barrel
        public const float RearThreadDepth = 11f;
        public const float FlightInsert = 8f;          // how deep the flight sits in the shaft slots

        struct ShapeParams
        {
            public float Peak;      // position of max diameter (fraction of length)
            public float Plateau;   // length of the constant diameter zone (fraction)
            public float Front;     // front radius / max radius
            public float Rear;      // rear radius / max radius
        }

        static ShapeParams Params(BarrelShape s)
        {
            switch (s)
            {
                case BarrelShape.Torpedo: return new ShapeParams { Peak = 0.2f, Plateau = 0.1f, Front = 0.5f, Rear = 0.6f };
                case BarrelShape.Bomb: return new ShapeParams { Peak = 0.36f, Plateau = 0.14f, Front = 0.52f, Rear = 0.56f };
                case BarrelShape.Teardrop: return new ShapeParams { Peak = 0.6f, Plateau = 0.12f, Front = 0.48f, Rear = 0.68f };
                case BarrelShape.Scalloped: return new ShapeParams { Peak = 0.16f, Plateau = 0.66f, Front = 0.45f, Rear = 0.64f };
                default: return new ShapeParams { Peak = 0.17f, Plateau = 0.63f, Front = 0.45f, Rear = 0.62f };
            }
        }

        /// <summary>Radius of the steel point at distance s (mm) from the very tip.</summary>
        public static float TipRadius(DartDesign d, float s)
        {
            if (s <= 0f) return 0f;
            float r;
            if (s < TipConeLength)
            {
                float t = s / TipConeLength;
                // Slightly ogive point, rounded at the very end.
                r = TipShankRadius * Mathf.Pow(t, 0.8f);
                r = Mathf.Max(r, 0.08f);
            }
            else
            {
                r = TipShankRadius;
            }

            if (d.tipStyle == TipStyle.Grooved && s > 9f && s < d.tipLength - 3f)
            {
                float period = 1.3f;
                float x = Mathf.Repeat(s - 9f, period) - period * 0.5f;
                float w = 0.32f;
                if (Mathf.Abs(x) < w) r -= 0.13f * (0.5f + 0.5f * Mathf.Cos(Mathf.PI * x / w));
            }
            return r;
        }

        public static bool TipHasDiamondGrip(DartDesign d, float s) => d.tipStyle == TipStyle.Diamond && s > 9f && s < d.tipLength - 3f;

        /// <summary>Radius of the barrel body before grip features, x in mm from the front of the barrel.</summary>
        public static float BarrelBaseRadius(DartDesign d, float x)
        {
            float L = d.barrelLength;
            float R = d.barrelDiameter * 0.5f;
            float t = Mathf.Clamp01(x / L);
            var p = Params(d.barrelShape);
            // The nose has to hold the point and the back has to match the shaft collar.
            p.Front = Mathf.Min(1f, Mathf.Max(p.Front, 1.5f / R));
            p.Rear = Mathf.Min(1f, Mathf.Max(p.Rear, 2.72f / R));
            float f;
            if (t < p.Peak)
            {
                float u = t / p.Peak;
                f = p.Front + (1f - p.Front) * Mathf.Sin(u * Mathf.PI * 0.5f);
            }
            else if (t < p.Peak + p.Plateau)
            {
                f = 1f;
                if (d.barrelShape == BarrelShape.Scalloped)
                {
                    // Waisted centre section.
                    float u = (t - p.Peak) / p.Plateau;
                    f = 1f - 0.12f * Mathf.Sin(u * Mathf.PI);
                }
            }
            else
            {
                float u = (t - p.Peak - p.Plateau) / Mathf.Max(1e-4f, 1f - p.Peak - p.Plateau);
                u = Mathf.Clamp01(u);
                if (d.barrelShape == BarrelShape.Torpedo || d.barrelShape == BarrelShape.Bomb)
                    f = 1f - (1f - p.Rear) * u * u * (1.6f - 0.6f * u);
                else
                    f = 1f - (1f - p.Rear) * (1f - Mathf.Cos(u * Mathf.PI * 0.5f));
            }

            // Break the sharp edges at both ends.
            float r = R * f;
            float edge = 0.5f;
            float dFront = x, dRear = L - x;
            if (dFront < edge) r -= 0.18f * Sq(1f - dFront / edge);
            if (dRear < edge) r -= 0.22f * Sq(1f - dRear / edge);
            return Mathf.Max(r, TipShankRadius + 0.2f);
        }

        public static void GripZone(DartDesign d, out float start, out float end)
        {
            float L = d.barrelLength;
            switch (d.barrelShape)
            {
                case BarrelShape.Torpedo: start = 0.1f * L; end = 0.62f * L; break;
                case BarrelShape.Teardrop: start = 0.3f * L; end = 0.85f * L; break;
                case BarrelShape.Bomb: start = 0.22f * L; end = 0.7f * L; break;
                default: start = 0.17f * L; end = 0.8f * L; break;
            }
        }

        /// <summary>Groove depth (mm) at barrel position x. Returns 0 where the barrel surface is untouched.</summary>
        public static float GrooveDepth(DartDesign d, float x)
        {
            GripZone(d, out float a, out float b);
            if (x < a || x > b) return 0f;
            float depth = 0f;
            float k = d.gripDepth;
            float local = x - a;
            float zone = b - a;

            switch (d.gripStyle)
            {
                case GripStyle.Rings:
                case GripStyle.RingsAndKnurl:
                {
                    float period = d.gripStyle == GripStyle.Rings ? 3.0f : 4.2f;
                    int count = Mathf.Max(1, Mathf.FloorToInt(zone / period));
                    float used = count * period;
                    float offset = (zone - used) * 0.5f;
                    float lx = local - offset;
                    if (lx < 0f || lx > used) break;
                    float c = Mathf.Repeat(lx, period) - period * 0.5f;
                    float w = 0.78f;
                    if (Mathf.Abs(c) < w)
                        depth = 0.5f * k * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Mathf.PI * c / w), 0.6f);
                    break;
                }
                case GripStyle.Shark:
                {
                    float period = 2.5f;
                    float c = Mathf.Repeat(local, period);
                    float cut = 1.9f;
                    if (c < cut) depth = 0.55f * k * (c / cut);            // ramps deeper towards the rear ...
                    else depth = 0.55f * k * (1f - (c - cut) / (period - cut)); // ... then a steep edge
                    break;
                }
                case GripStyle.Micro:
                {
                    float period = 0.75f;
                    float c = Mathf.Repeat(local, period) / period;
                    depth = 0.14f * k * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(c * Mathf.PI * 2f)), 2f);
                    break;
                }
                case GripStyle.Knurled:
                    depth = 0.06f * k;
                    break;
            }

            // Fade the grip in/out over half a millimetre so the zone edges stay clean.
            float fade = Mathf.Clamp01(Mathf.Min(local, zone - local) / 0.5f);
            return depth * fade;
        }

        public static bool HasKnurl(DartDesign d, float x)
        {
            if (d.gripStyle != GripStyle.Knurled && d.gripStyle != GripStyle.RingsAndKnurl) return false;
            GripZone(d, out float a, out float b);
            return x >= a && x <= b;
        }

        public static float BarrelRadius(DartDesign d, float x) => BarrelBaseRadius(d, x) - GrooveDepth(d, x);

        public static bool IsGroove(DartDesign d, float x) => GrooveDepth(d, x) > 0.09f * Mathf.Max(0.5f, d.gripDepth) && d.gripStyle != GripStyle.Knurled;

        /// <summary>Outer radius of the shaft at distance x from its front (at the barrel).</summary>
        public static float ShaftRadius(DartDesign d, float x)
        {
            float L = d.shaftLength;
            bool nylon = d.shaftMaterial == ShaftMaterial.Nylon;
            float body = nylon ? 2.6f : 2.42f;
            float r;
            if (x < 1.8f)
            {
                r = nylon ? 2.8f : 2.72f;                        // collar against the barrel
                if (x < 0.3f) r -= 0.25f * (1f - x / 0.3f);
            }
            else if (x < 2.6f)
            {
                r = Mathf.Lerp(nylon ? 2.8f : 2.72f, body, (x - 1.8f) / 0.8f);
            }
            else if (x < L - 10f)
            {
                r = Mathf.Lerp(body, body - 0.12f, (x - 2.6f) / Mathf.Max(1f, L - 12.6f));
                if (d.shaftMaterial == ShaftMaterial.Aluminium)
                {
                    // Two decorative rings.
                    float c1 = Mathf.Abs(x - 5f), c2 = Mathf.Abs(x - 6.6f);
                    if (c1 < 0.35f || c2 < 0.35f) r -= 0.12f;
                }
            }
            else
            {
                // Flight holder ("top").
                float u = (x - (L - 10f)) / 10f;
                r = Mathf.Lerp(body - 0.12f, body + 0.18f, Mathf.Clamp01(u * 4f));
                if (x > L - 0.6f) r -= 0.35f * (x - (L - 0.6f)) / 0.6f;
            }
            return r;
        }

        /// <summary>Inner radius of hollow shafts (0 = solid).</summary>
        public static float ShaftInnerRadius(DartDesign d, float x)
        {
            switch (d.shaftMaterial)
            {
                case ShaftMaterial.Aluminium: return ShaftRadius(d, x) - 0.5f;
                case ShaftMaterial.Carbon: return ShaftRadius(d, x) - 0.6f;
                case ShaftMaterial.Titanium: return ShaftRadius(d, x) - 0.45f;
                default: return 0f;
            }
        }

        // ----- Flights -------------------------------------------------------------------------------------------

        /// <summary>
        /// Outline of one flight wing in (axial from the flight front, radial from the dart axis) millimetres.
        /// The polygon starts at the front root and ends at the rear root (both on the axis).
        /// </summary>
        public static List<Vector2> FlightOutline(FlightShape shape)
        {
            var pts = new List<Vector2>();
            switch (shape)
            {
                case FlightShape.Slim:
                    AddAll(pts, 0, 0, 2.5f, 2.2f, 8, 6.5f, 14, 10.4f, 19, 12.6f, 24, 13.4f, 34.8f, 13.5f, 36.2f, 12.9f, 36.8f, 11.6f, 36.8f, 0);
                    break;
                case FlightShape.Kite:
                    AddAll(pts, 0, 0, 3, 2.8f, 10, 9f, 18, 15.3f, 24.5f, 20f, 27.5f, 21.2f, 29.5f, 20.9f, 33.2f, 17.4f, 36.6f, 13.2f, 37f, 11.5f, 37f, 0);
                    break;
                case FlightShape.Pear:
                    AddAll(pts, 0, 0, 0.6f, 3.2f, 2f, 7.2f, 4.5f, 11f, 8f, 14.4f, 12.5f, 17.3f, 18f, 19.4f, 24f, 20.4f, 29f, 20.3f, 32.6f, 19.1f, 35.2f, 16.6f, 36.6f, 13.2f, 36.8f, 10f, 36.8f, 0);
                    break;
                case FlightShape.SmallStandard:
                {
                    var std = FlightOutline(FlightShape.Standard);
                    foreach (var p in std) pts.Add(new Vector2(p.x * 0.86f, p.y * 0.82f));
                    break;
                }
                default:
                    AddAll(pts, 0, 0, 1.8f, 2.4f, 7, 8.2f, 13, 14.3f, 17, 17.7f, 21, 19.9f, 25, 20.8f, 34.4f, 20.9f, 36.2f, 20.2f, 36.9f, 18.8f, 36.9f, 0);
                    break;
            }
            return pts;
        }

        static void AddAll(List<Vector2> pts, params float[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2) pts.Add(new Vector2(xy[i], xy[i + 1]));
        }

        public static float FlightLength(FlightShape shape)
        {
            float max = 0f;
            foreach (var p in FlightOutline(shape)) max = Mathf.Max(max, p.x);
            return max;
        }

        /// <summary>Area (mm²), centroid and max radial extent of one wing.</summary>
        public static void FlightWingProperties(FlightShape shape, out float area, out Vector2 centroid, out float semiSpan)
        {
            var pts = FlightOutline(shape);
            float a = 0f, cx = 0f, cy = 0f;
            semiSpan = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                var p0 = pts[i];
                var p1 = pts[(i + 1) % pts.Count];
                float cross = p0.x * p1.y - p1.x * p0.y;
                a += cross;
                cx += (p0.x + p1.x) * cross;
                cy += (p0.y + p1.y) * cross;
                semiSpan = Mathf.Max(semiSpan, p0.y);
            }
            a *= 0.5f;
            if (Mathf.Abs(a) < 1e-6f)
            {
                area = 0f;
                centroid = Vector2.zero;
                return;
            }
            cx /= 6f * a;
            cy /= 6f * a;
            area = Mathf.Abs(a);
            centroid = new Vector2(cx, cy);
        }

        static float Sq(float v) => v * v;
    }
}
