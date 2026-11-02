using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    /// <summary>Where a board light sits, where it points and how strong it is (board space, see <see cref="BoardLights"/>).</summary>
    public struct LightPlacement
    {
        public Vector3 Position;
        public Vector3 Target;
        public float Intensity;
        public float SpotAngle;
        public float InnerSpotAngle;
        public float Range;
        public float Kelvin;
        public bool Shadows;
    }

    /// <summary>
    /// Layouts of the three board lightings and a small model of how URP lights them (inverse square falloff,
    /// smooth range and cone attenuation, Lambert). Board space: bull at the origin, face z = 0 facing −Z, +Y up.
    /// The numbers were tuned so all three light the board about equally bright; the tests check that.
    /// </summary>
    public static class BoardLights
    {
        // LED ring: 12 LEDs just outside the catch ring, about 8.5 cm in front of the board, aimed at the bull.
        // The old ring sat on the catch ring right next to the number ring: the numbers got 6–7 times more
        // light than the bull and the glowing strip bloomed over them.
        public const int LedCount = 12;
        public const float LedRadius = 0.372f;
        public const float LedZ = -0.085f;
        public const float LedIntensity = 0.41f;
        public const float RingInnerRadius = 0.358f;
        public const float RingOuterRadius = 0.398f;
        public const float RingFrontZ = -0.098f;

        /// <summary>Classic board lamp on an arm above the player's head.</summary>
        public static readonly Vector3 SpotLampPosition = new Vector3(0f, 0.63f, -0.5f);

        public static LightPlacement BoardSpot()
        {
            Vector3 target = new Vector3(0f, -0.03f, 0f);
            Vector3 dir = (target - SpotLampPosition).normalized;
            return new LightPlacement
            {
                Position = SpotLampPosition + dir * 0.12f,
                Target = target,
                // Neutral white like a tournament light (the warm 4300 K made the board look orange).
                Intensity = 5f,
                SpotAngle = 72f,
                InnerSpotAngle = 38f,
                Range = 5f,
                Kelvin = 5200f,
                Shadows = true
            };
        }

        public static LightPlacement[] LedRing()
        {
            var lights = new LightPlacement[LedCount];
            for (int i = 0; i < LedCount; i++)
            {
                float a = (i + 0.5f) / LedCount * Mathf.PI * 2f;
                lights[i] = new LightPlacement
                {
                    Position = new Vector3(Mathf.Cos(a) * LedRadius, Mathf.Sin(a) * LedRadius, LedZ),
                    Target = Vector3.zero,
                    Intensity = LedIntensity,
                    SpotAngle = 76f,
                    InnerSpotAngle = 36f,
                    Range = 1.4f,
                    Kelvin = 5600f,
                    // One LED casts the soft contact shadows of the darts, more would only cost performance.
                    Shadows = i == LedCount / 4
                };
            }
            return lights;
        }

        /// <summary>Two stage spots on a truss above the oche, one from each side: almost no shadows on the board.</summary>
        public static LightPlacement[] StageSpots()
        {
            var lights = new LightPlacement[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                lights[i] = new LightPlacement
                {
                    Position = new Vector3(side * 0.85f, 0.7f, -1.15f),
                    Target = Vector3.zero,
                    Intensity = 12.8f,
                    SpotAngle = 46f,
                    InnerSpotAngle = 24f,
                    Range = 6f,
                    Kelvin = 6000f,
                    Shadows = i == 0
                };
            }
            return lights;
        }

        public static LightPlacement[] For(BoardLighting mode)
        {
            switch (mode)
            {
                case BoardLighting.LedRing: return LedRing();
                case BoardLighting.Stage: return StageSpots();
                default: return new[] { BoardSpot() };
            }
        }

        /// <summary>Illuminance a light gives a point on the board face (normal −Z), modelled like URP's punctual lights.</summary>
        public static float Illuminance(LightPlacement l, Vector3 point)
        {
            Vector3 toPoint = point - l.Position;
            float dist2 = toPoint.sqrMagnitude;
            if (dist2 < 1e-8f) return 0f;
            float dist = Mathf.Sqrt(dist2);
            Vector3 dirToPoint = toPoint / dist;
            float nDotL = Mathf.Max(0f, dirToPoint.z); // light comes from −Z, normal is −Z
            Vector3 axis = (l.Target - l.Position).normalized;
            float cosOuter = Mathf.Cos(l.SpotAngle * 0.5f * Mathf.Deg2Rad);
            float cosInner = Mathf.Cos(l.InnerSpotAngle * 0.5f * Mathf.Deg2Rad);
            float cone = Mathf.Clamp01((Vector3.Dot(axis, dirToPoint) - cosOuter) / Mathf.Max(1e-3f, cosInner - cosOuter));
            cone *= cone;
            float f = dist2 / (l.Range * l.Range);
            float smooth = Mathf.Clamp01(1f - f * f);
            smooth *= smooth;
            return l.Intensity * cone * smooth * nDotL / dist2;
        }

        public static float Illuminance(IList<LightPlacement> lights, Vector3 point)
        {
            float e = 0f;
            foreach (var l in lights) e += Illuminance(l, point);
            return e;
        }

        /// <summary>Lowest and highest illuminance on the playing area (bull to the outer edge of the number ring).</summary>
        public static void Range(IList<LightPlacement> lights, out float min, out float max, out float centre)
        {
            min = float.MaxValue;
            max = 0f;
            centre = Illuminance(lights, Vector3.zero);
            for (int ri = 0; ri <= 12; ri++)
            {
                float r = ri / 12f * BoardGeometry.BoardRadius;
                for (int ai = 0; ai < 36; ai++)
                {
                    float a = ai / 36f * Mathf.PI * 2f;
                    float e = Illuminance(lights, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
                    if (e < min) min = e;
                    if (e > max) max = e;
                }
            }
        }
    }
}
