using System.Collections.Generic;
using System.Text;

namespace DartGame
{
    public enum OutMode
    {
        DoubleOut,
        MasterOut,
        StraightOut
    }

    public enum InMode
    {
        StraightIn,
        DoubleIn
    }

    /// <summary>
    /// Finds the most comfortable checkout route for a remaining score, preferring the routes professionals use
    /// (big trebles to set up, favourite doubles like D20/D16/D8 to finish).
    /// </summary>
    public static class Checkout
    {
        static readonly Dictionary<int, List<HitResult>> s_Cache = new Dictionary<int, List<HitResult>>();
        static List<HitResult> s_AllSegments;

        static List<HitResult> AllSegments
        {
            get
            {
                if (s_AllSegments != null) return s_AllSegments;
                var list = new List<HitResult>(62);
                for (int n = 20; n >= 1; n--) list.Add(HitResult.Treble(n));
                for (int n = 20; n >= 1; n--) list.Add(HitResult.Single(n));
                for (int n = 20; n >= 1; n--) list.Add(HitResult.Double(n));
                list.Add(HitResult.Single(25));
                list.Add(HitResult.Double(25));
                s_AllSegments = list;
                return list;
            }
        }

        public static bool IsValidFinish(HitResult hit, OutMode mode)
        {
            if (hit.Multiplier == 0) return false;
            switch (mode)
            {
                case OutMode.DoubleOut: return hit.Multiplier == 2;
                case OutMode.MasterOut: return hit.Multiplier >= 2;
                default: return true;
            }
        }

        /// <summary>Smallest score that cannot be reached at all (a remainder of 1 is a dead end in double out).</summary>
        public static bool IsDeadEnd(int remaining, OutMode mode) => mode != OutMode.StraightOut && remaining == 1;

        /// <summary>Returns the suggested route or null when there is no checkout with the darts left.</summary>
        public static List<HitResult> Suggest(int remaining, int dartsLeft, OutMode mode)
        {
            if (remaining <= 0 || dartsLeft <= 0 || remaining > 180) return null;
            int key = remaining * 16 + dartsLeft * 4 + (int)mode;
            if (s_Cache.TryGetValue(key, out var cached)) return cached;

            List<HitResult> best = null;
            float bestCost = float.MaxValue;
            var segs = AllSegments;

            // One dart.
            foreach (var f in segs)
            {
                if (f.Score != remaining || !IsValidFinish(f, mode)) continue;
                float c = FinishCost(f, mode) + 1f;
                if (c < bestCost) { bestCost = c; best = new List<HitResult> { f }; }
            }

            if (dartsLeft >= 2)
            {
                foreach (var a in segs)
                {
                    int rest = remaining - a.Score;
                    if (rest <= 0) continue;
                    foreach (var f in segs)
                    {
                        if (f.Score != rest || !IsValidFinish(f, mode)) continue;
                        float c = SetupCost(a) + FinishCost(f, mode) + 2f;
                        if (c < bestCost) { bestCost = c; best = new List<HitResult> { a, f }; }
                    }
                }
            }

            if (dartsLeft >= 3)
            {
                foreach (var a in segs)
                {
                    int restA = remaining - a.Score;
                    if (restA <= 1) continue;
                    foreach (var b in segs)
                    {
                        int restB = restA - b.Score;
                        if (restB <= 0) continue;
                        foreach (var f in segs)
                        {
                            if (f.Score != restB || !IsValidFinish(f, mode)) continue;
                            float c = SetupCost(a) + SetupCost(b) * 1.05f + FinishCost(f, mode) + 3f;
                            if (c < bestCost) { bestCost = c; best = new List<HitResult> { a, b, f }; }
                        }
                    }
                }
            }

            s_Cache[key] = best;
            return best;
        }

        public static string Format(List<HitResult> route)
        {
            if (route == null || route.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < route.Count; i++)
            {
                if (i > 0) sb.Append("  ");
                sb.Append(route[i].Label);
            }
            return sb.ToString();
        }

        static float SetupCost(HitResult h)
        {
            if (h.Number == 25) return h.Multiplier == 2 ? 3.2f : 2.4f;
            switch (h.Multiplier)
            {
                case 1: return 0.2f + (IsPopular(h.Number) ? 0f : 0.05f);
                case 3: return 1.1f + (IsPopular(h.Number) ? 0f : 0.2f);
                default: return 2.2f; // doubles as setup darts are wasteful
            }
        }

        static float FinishCost(HitResult f, OutMode mode)
        {
            if (mode == OutMode.StraightOut)
            {
                if (f.Multiplier == 1) return f.Number == 25 ? 1.6f : 0.3f;
                return f.Multiplier == 3 ? 1.2f : 1.4f;
            }

            if (f.Number == 25) return f.Multiplier == 2 ? 2.4f : 2.8f;
            if (f.Multiplier == 3) return 1.3f; // master out treble finish

            switch (f.Number)
            {
                case 20:
                case 16: return 1.0f;
                case 8:
                case 18:
                case 12:
                case 10: return 1.15f;
                case 4:
                case 14:
                case 6: return 1.3f;
                case 2:
                case 19:
                case 17:
                case 15:
                case 13:
                case 11:
                case 9:
                case 7:
                case 5: return 1.5f;
                default: return 1.7f; // D3, D1
            }
        }

        static bool IsPopular(int n) => n == 20 || n == 19 || n == 18 || n == 17 || n == 16;
    }
}
