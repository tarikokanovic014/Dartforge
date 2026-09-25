using UnityEngine;

namespace DartGame
{
    public enum BoardRing
    {
        Miss,
        InnerBull,
        OuterBull,
        InnerSingle,
        Treble,
        OuterSingle,
        Double,
        /// <summary>Hit the black outer part of the board (number ring area) - scores nothing.</summary>
        Outside
    }

    /// <summary>Result of a single dart.</summary>
    public struct HitResult
    {
        /// <summary>1..20, 25 for bull, 0 for a miss.</summary>
        public int Number;
        /// <summary>0 = miss, 1 = single, 2 = double, 3 = treble. The inner bull is 25 x 2.</summary>
        public int Multiplier;
        public BoardRing Ring;

        public int Score => Number * Multiplier;
        public bool IsMiss => Multiplier == 0;
        public bool IsDouble => Multiplier == 2;
        public bool IsTreble => Multiplier == 3;
        public bool IsBull => Number == 25 && Multiplier > 0;

        public static readonly HitResult Miss = new HitResult { Number = 0, Multiplier = 0, Ring = BoardRing.Miss };

        public static HitResult Single(int n) => new HitResult { Number = n, Multiplier = 1, Ring = n == 25 ? BoardRing.OuterBull : BoardRing.OuterSingle };
        public static HitResult Double(int n) => new HitResult { Number = n, Multiplier = 2, Ring = n == 25 ? BoardRing.InnerBull : BoardRing.Double };
        public static HitResult Treble(int n) => new HitResult { Number = n, Multiplier = 3, Ring = BoardRing.Treble };

        public string Label
        {
            get
            {
                if (Multiplier == 0) return Ring == BoardRing.Outside ? "Aus" : "Daneben";
                if (Number == 25) return Multiplier == 2 ? "Bull" : "25";
                switch (Multiplier)
                {
                    case 2: return "D" + Number;
                    case 3: return "T" + Number;
                    default: return Number.ToString();
                }
            }
        }

        public override string ToString() => Label;
    }

    /// <summary>
    /// Regulation steel-tip dartboard geometry (WDF / PDC). All distances in metres.
    /// Board space: origin at the centre of the board face, +X right, +Y up (as seen by the player).
    /// Angles are measured in degrees clockwise from the top (the 20).
    /// </summary>
    public static class BoardGeometry
    {
        public const float InnerBullRadius = 0.00635f;   // 12.7 mm diameter
        public const float OuterBullRadius = 0.0159f;    // 31.8 mm diameter
        public const float TrebleInnerRadius = 0.099f;
        public const float TrebleOuterRadius = 0.107f;
        public const float DoubleInnerRadius = 0.162f;
        public const float DoubleOuterRadius = 0.170f;
        public const float BoardRadius = 0.2255f;        // 451 mm diameter
        public const float BoardThickness = 0.038f;
        public const float CenterHeight = 1.73f;         // floor to bullseye
        public const float ThrowDistance = 2.37f;        // board face to oche (steel tip)
        public const float SegmentAngle = 18f;
        public const float WireRadius = 0.00055f;        // round spider wire, 1.1 mm
        public const float NumberRingRadius = 0.1975f;   // centre line of the number ring

        /// <summary>Numbers clockwise from the top.</summary>
        public static readonly int[] Numbers = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };

        public static readonly float[] RingWireRadii =
        {
            InnerBullRadius, OuterBullRadius, TrebleInnerRadius, TrebleOuterRadius, DoubleInnerRadius, DoubleOuterRadius
        };

        /// <summary>Angle in degrees clockwise from +Y in [0, 360).</summary>
        public static float AngleFromTop(Vector2 p)
        {
            float a = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
            if (a < 0f) a += 360f;
            return a;
        }

        public static int SectorIndexAtAngle(float angleDeg)
        {
            float a = (angleDeg + SegmentAngle * 0.5f) % 360f;
            if (a < 0f) a += 360f;
            return Mathf.Min(19, (int)(a / SegmentAngle));
        }

        public static int SectorIndexAt(Vector2 p) => SectorIndexAtAngle(AngleFromTop(p));

        public static int NumberAt(Vector2 p) => Numbers[SectorIndexAt(p)];

        public static int IndexOfNumber(int number)
        {
            for (int i = 0; i < Numbers.Length; i++)
                if (Numbers[i] == number) return i;
            return -1;
        }

        /// <summary>Angle (degrees clockwise from the top) of the centre of a sector.</summary>
        public static float SectorCenterAngle(int sectorIndex) => sectorIndex * SegmentAngle;

        public static Vector2 PointAt(float angleDeg, float radius)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a) * radius, Mathf.Cos(a) * radius);
        }

        /// <summary>Scores a point on the board face (board space, metres).</summary>
        public static HitResult Score(Vector2 p)
        {
            float r = p.magnitude;
            if (r > BoardRadius) return HitResult.Miss;
            if (r <= InnerBullRadius) return new HitResult { Number = 25, Multiplier = 2, Ring = BoardRing.InnerBull };
            if (r <= OuterBullRadius) return new HitResult { Number = 25, Multiplier = 1, Ring = BoardRing.OuterBull };
            if (r > DoubleOuterRadius) return new HitResult { Number = 0, Multiplier = 0, Ring = BoardRing.Outside };

            int number = NumberAt(p);
            if (r <= TrebleInnerRadius) return new HitResult { Number = number, Multiplier = 1, Ring = BoardRing.InnerSingle };
            if (r <= TrebleOuterRadius) return new HitResult { Number = number, Multiplier = 3, Ring = BoardRing.Treble };
            if (r <= DoubleInnerRadius) return new HitResult { Number = number, Multiplier = 1, Ring = BoardRing.OuterSingle };
            return new HitResult { Number = number, Multiplier = 2, Ring = BoardRing.Double };
        }

        /// <summary>Centre of the bed for the given target. multiplier 1 targets the big outer single bed.</summary>
        public static Vector2 TargetPoint(int number, int multiplier)
        {
            if (number == 25)
            {
                // Players aim at the centre for both 25 and bull.
                return Vector2.zero;
            }

            int index = IndexOfNumber(number);
            if (index < 0) return Vector2.zero;
            float angle = SectorCenterAngle(index);
            float radius;
            switch (multiplier)
            {
                case 2: radius = (DoubleInnerRadius + DoubleOuterRadius) * 0.5f; break;
                case 3: radius = (TrebleInnerRadius + TrebleOuterRadius) * 0.5f; break;
                case 4: radius = (OuterBullRadius + TrebleInnerRadius) * 0.5f; break; // inner single
                default: radius = (TrebleOuterRadius + DoubleInnerRadius) * 0.5f; break;
            }
            return PointAt(angle, radius);
        }

        public static Vector2 TargetPoint(HitResult target)
        {
            if (target.Number == 25 && target.Multiplier == 1)
            {
                // Aiming at the 25 ring: aim just above the bull so a slightly low dart is still the bull.
                return new Vector2(0f, (InnerBullRadius + OuterBullRadius) * 0.5f);
            }
            return TargetPoint(target.Number, target.Multiplier);
        }

        /// <summary>
        /// Distance from p (board space) to the centre line of the nearest spider wire and the in-plane
        /// direction pointing from that wire towards p.
        /// </summary>
        public static float DistanceToNearestWire(Vector2 p, out Vector2 awayFromWire)
        {
            float r = p.magnitude;
            Vector2 radial = r > 1e-6f ? p / r : Vector2.up;
            float best = float.MaxValue;
            awayFromWire = radial;

            for (int i = 0; i < RingWireRadii.Length; i++)
            {
                float d = r - RingWireRadii[i];
                float ad = Mathf.Abs(d);
                if (ad < best)
                {
                    best = ad;
                    awayFromWire = d >= 0f ? radial : -radial;
                }
            }

            if (r >= OuterBullRadius && r <= DoubleOuterRadius + WireRadius)
            {
                float angle = AngleFromTop(p);
                // Wire (sector boundary) angles are at 9 + 18k degrees.
                float rel = (angle - SegmentAngle * 0.5f) % SegmentAngle;
                if (rel < 0f) rel += SegmentAngle;
                float delta = rel <= SegmentAngle * 0.5f ? rel : rel - SegmentAngle; // signed, degrees
                float boundary = angle - delta;
                float perp = r * Mathf.Sin(Mathf.Abs(delta) * Mathf.Deg2Rad);
                if (perp < best)
                {
                    best = perp;
                    float b = boundary * Mathf.Deg2Rad;
                    // Clockwise tangent at the boundary line.
                    Vector2 tangent = new Vector2(Mathf.Cos(b), -Mathf.Sin(b));
                    awayFromWire = delta >= 0f ? tangent : -tangent;
                }
            }

            return best;
        }

        /// <summary>Colour class of a sector: even indices (20, 18, 13 ...) are black with red rings.</summary>
        public static bool IsDarkSector(int sectorIndex) => (sectorIndex & 1) == 0;
    }
}
