using UnityEngine;

namespace DartGame
{
    /// <summary>
    /// Turns the physical model into something a player understands: front or rear weighted, how stable,
    /// how much drag. The scales cover the range of real darts (all presets lie inside them).
    /// </summary>
    public static class DartCharacter
    {
        /// <summary>Centre of mass as a fraction of the length, measured from the tip.</summary>
        public static float BalanceRatio(DartPhysicalModel m) => m.CenterOfMass / Mathf.Max(0.01f, m.Length);

        /// <summary>0 = very front weighted, 1 = very rear weighted.</summary>
        public static float Balance01(DartPhysicalModel m) => Mathf.Clamp01((BalanceRatio(m) - 0.33f) / 0.12f);

        public static float Stability01(DartPhysicalModel m) => Mathf.Clamp01((m.Stability - 0.42f) / 0.12f);

        /// <summary>0 = slips through the air, 1 = big flights that brake a lot.</summary>
        public static float Drag01(DartPhysicalModel m) => Mathf.Clamp01((m.DragArea * 1e6f - 70f) / 80f);

        public static string BalanceLabel(DartPhysicalModel m)
        {
            float r = BalanceRatio(m);
            return r < 0.366f ? "frontlastig" : r > 0.395f ? "hecklastig" : "ausgewogen";
        }

        public static string StabilityLabel(DartPhysicalModel m)
        {
            float s = m.Stability;
            return s < 0.47f ? "unruhig" : s < 0.5f ? "stabil" : "sehr stabil";
        }

        public static string DragLabel(DartPhysicalModel m)
        {
            float d = m.DragArea * 1e6f;
            return d < 95f ? "schnell" : d < 125f ? "normal" : "bremst stark";
        }

        public static string WeightLabel(DartPhysicalModel m)
        {
            float g = m.NominalWeightGrams;
            return g < 20f ? "leicht" : g <= 24.5f ? "mittel" : "schwer";
        }

        /// <summary>One line like "23 G · FRONTLASTIG · SEHR STABIL · NORMAL".</summary>
        public static string Summary(DartPhysicalModel m) =>
            $"{WeightLabel(m)} · {BalanceLabel(m)} · {StabilityLabel(m)} · {DragLabel(m)}".ToUpperInvariant();
    }
}
