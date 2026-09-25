using UnityEngine;

namespace DartGame
{
    /// <summary>Outcome of a point hitting the board face.</summary>
    public struct ImpactDecision
    {
        public bool BounceOut;
        /// <summary>Where the point finally enters the sisal (board space).</summary>
        public Vector2 Point;
        /// <summary>Extra tilt of the dart after sliding off a wire.</summary>
        public float TiltDegrees;
        public Vector2 TiltDirection;
        public string Note;
    }

    /// <summary>
    /// Decides what happens when the point meets the board: glancing hits and hits on top of a spider wire can
    /// bounce out; hits on the flank of a wire slide into the neighbouring bed. Heavier / faster darts bounce
    /// out less often. Pure logic so it can be unit tested.
    /// </summary>
    public static class ImpactResolver
    {
        /// <summary>Radius of the point where it touches the wire (slightly rounded steel point).</summary>
        public const float PointContactRadius = 0.00028f;

        public static ImpactDecision Resolve(Vector2 point, float angleDegrees, float kineticEnergy, Rng rng)
        {
            if (angleDegrees > 68f)
                return new ImpactDecision { BounceOut = true, Point = point, Note = "Abpraller" };

            float contact = BoardGeometry.WireRadius + PointContactRadius;
            float d = BoardGeometry.DistanceToNearestWire(point, out Vector2 away);
            bool onSpider = point.magnitude <= BoardGeometry.DoubleOuterRadius + BoardGeometry.WireRadius;
            if (!onSpider || d >= contact)
                return new ImpactDecision { Point = point };

            float centred = 1f - d / contact; // 1 = dead centre on top of the wire
            float resist = Mathf.Clamp01(0.55f + angleDegrees / 70f - (kineticEnergy - 0.35f) * 0.6f);
            // Only a point that lands almost on top of the round wire can be thrown back; most wire contacts
            // just push the point sideways. Calibrated to roughly one bounce-out per 200 darts around T20.
            float top = Mathf.Clamp01((centred - 0.55f) / 0.45f);
            float bounceChance = top * top * resist * 0.35f;
            if (rng.Chance(bounceChance))
                return new ImpactDecision { BounceOut = true, Point = point, Note = "Abpraller am Draht!" };

            // The point slides off the wire into the neighbouring bed (near a wire crossing it may have to slide
            // off the second wire as well).
            Vector2 moved = point + away * (contact - d + 0.00015f);
            for (int i = 0; i < 4; i++)
            {
                float d2 = BoardGeometry.DistanceToNearestWire(moved, out Vector2 away2);
                if (d2 >= contact || moved.magnitude > BoardGeometry.DoubleOuterRadius + BoardGeometry.WireRadius) break;
                moved += away2 * (contact - d2 + 0.00015f);
            }
            return new ImpactDecision
            {
                Point = moved,
                TiltDegrees = centred * rng.Range(6f, 14f),
                TiltDirection = away,
                Note = "Draht gestreift"
            };
        }
    }
}
