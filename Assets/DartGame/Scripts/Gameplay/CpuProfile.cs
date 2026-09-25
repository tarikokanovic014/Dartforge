using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Skill model of the computer opponent. The spread values were calibrated with a Monte-Carlo simulation
    /// on the regulation board so that the levels hit the listed three-dart averages.
    /// </summary>
    public static class CpuProfile
    {
        public static readonly string[] LevelNames =
        {
            "Anfänger (Ø ~28)",
            "Hobby (Ø ~40)",
            "Kneipe (Ø ~50)",
            "Liga (Ø ~65)",
            "Profi (Ø ~85)",
            "Weltklasse (Ø ~100)"
        };

        static readonly float[] s_SigmaMm = { 70f, 34f, 21f, 15f, 10.5f, 8f };

        public static int ClampLevel(int level) => Mathf.Clamp(level, 1, s_SigmaMm.Length);

        /// <summary>Standard deviation of the landing spot in metres (horizontal, vertical).</summary>
        public static Vector2 Spread(int level)
        {
            float s = s_SigmaMm[ClampLevel(level) - 1] / 1000f;
            return new Vector2(s * 0.88f, s * 1.13f);
        }

        public static string LevelName(int level) => LevelNames[ClampLevel(level) - 1];

        /// <summary>Picks the actual aim point for a target including the throwing error.</summary>
        public static Vector2 AimWithError(HitResult target, int level, Rng rng)
        {
            Vector2 p = BoardGeometry.TargetPoint(target);
            Vector2 s = Spread(level);
            return p + new Vector2(rng.Gaussian() * s.x, rng.Gaussian() * s.y);
        }

        /// <summary>Time the CPU "concentrates" before a dart (seconds).</summary>
        public static float ThinkTime(Rng rng) => 0.75f + rng.Value() * 0.7f;
    }
}
