using UnityEngine;

namespace DartGame
{
    /// <summary>The look of the board: face colours, spider, number ring and catch ring.</summary>
    public struct BoardAppearance
    {
        public BoardColors Colors;
        public SpiderStyle Spider;
        public NumberRingStyle Numbers;
        public SurroundColor Surround;
        public bool Logo;

        public static BoardAppearance Default => new BoardAppearance
        {
            Colors = BoardColors.Classic,
            Spider = SpiderStyle.Round,
            Numbers = NumberRingStyle.SilverWire,
            Surround = SurroundColor.Black,
            Logo = true
        };
    }

    /// <summary>Colours of the board variants (sRGB, 0..1). Unity free so the contrast can be tested.</summary>
    public static class BoardPalette
    {
        public struct FaceColors
        {
            /// <summary>The black singles (20, 18, 13 ...).</summary>
            public Vector3 Dark;
            /// <summary>The light singles (1, 4, 6 ...).</summary>
            public Vector3 Light;
            /// <summary>Double and treble beds of the dark segments.</summary>
            public Vector3 RingOnDark;
            /// <summary>Double and treble beds of the light segments.</summary>
            public Vector3 RingOnLight;
            public Vector3 InnerBull;
            public Vector3 OuterBull;
            /// <summary>Outside the doubles (under the number ring).</summary>
            public Vector3 Outer;
        }

        public static FaceColors Face(BoardColors colors)
        {
            switch (colors)
            {
                case BoardColors.Champion:
                    // Red and blue beds like many practice and exhibition boards.
                    return new FaceColors
                    {
                        Dark = new Vector3(0.07f, 0.068f, 0.068f),
                        Light = new Vector3(0.92f, 0.86f, 0.7f),
                        RingOnDark = new Vector3(0.74f, 0.09f, 0.1f),
                        RingOnLight = new Vector3(0.07f, 0.24f, 0.64f),
                        InnerBull = new Vector3(0.74f, 0.09f, 0.1f),
                        OuterBull = new Vector3(0.07f, 0.24f, 0.64f),
                        Outer = new Vector3(0.07f, 0.068f, 0.068f)
                    };
                case BoardColors.Retro:
                    // Faded pub board: tobacco cream, brownish black, dull red and green.
                    return new FaceColors
                    {
                        Dark = new Vector3(0.11f, 0.08f, 0.06f),
                        Light = new Vector3(0.76f, 0.62f, 0.42f),
                        RingOnDark = new Vector3(0.56f, 0.13f, 0.09f),
                        RingOnLight = new Vector3(0.14f, 0.34f, 0.19f),
                        InnerBull = new Vector3(0.56f, 0.13f, 0.09f),
                        OuterBull = new Vector3(0.14f, 0.34f, 0.19f),
                        Outer = new Vector3(0.1f, 0.075f, 0.055f)
                    };
                case BoardColors.Midnight:
                    // Black and slate singles, red and ice blue beds.
                    return new FaceColors
                    {
                        Dark = new Vector3(0.045f, 0.045f, 0.052f),
                        Light = new Vector3(0.36f, 0.38f, 0.43f),
                        RingOnDark = new Vector3(0.8f, 0.1f, 0.13f),
                        RingOnLight = new Vector3(0.36f, 0.64f, 0.88f),
                        InnerBull = new Vector3(0.8f, 0.1f, 0.13f),
                        OuterBull = new Vector3(0.36f, 0.64f, 0.88f),
                        Outer = new Vector3(0.04f, 0.04f, 0.046f)
                    };
                default:
                    // Tournament board.
                    return new FaceColors
                    {
                        Dark = new Vector3(0.075f, 0.07f, 0.066f),
                        Light = new Vector3(0.9f, 0.82f, 0.64f),
                        RingOnDark = new Vector3(0.72f, 0.1f, 0.1f),
                        RingOnLight = new Vector3(0.05f, 0.44f, 0.22f),
                        InnerBull = new Vector3(0.72f, 0.1f, 0.1f),
                        OuterBull = new Vector3(0.05f, 0.44f, 0.22f),
                        Outer = new Vector3(0.075f, 0.07f, 0.066f)
                    };
            }
        }

        /// <summary>Colour of the catch ring foam.</summary>
        public static Color Surround(SurroundColor c)
        {
            switch (c)
            {
                case SurroundColor.Red: return new Color(0.46f, 0.045f, 0.045f);
                case SurroundColor.Blue: return new Color(0.04f, 0.09f, 0.33f);
                case SurroundColor.Green: return new Color(0.03f, 0.21f, 0.095f);
                case SurroundColor.Grey: return new Color(0.17f, 0.17f, 0.18f);
                default: return new Color(0.035f, 0.035f, 0.037f);
            }
        }

        /// <summary>DARTFORGE print on the catch ring: red on black, cream on the coloured rings.</summary>
        public static Color LogoPrint(SurroundColor c) => c == SurroundColor.Black ? new Color(0.86f, 0.2f, 0.2f) : new Color(0.88f, 0.85f, 0.77f);

        /// <summary>Wire colour of the number ring / spider and whether it is bare metal.</summary>
        public static Color Wire(SpiderStyle s) => s == SpiderStyle.Black ? new Color(0.05f, 0.05f, 0.055f) : new Color(0.8f, 0.8f, 0.82f);

        public static Color NumberColor(NumberRingStyle n)
        {
            switch (n)
            {
                case NumberRingStyle.GoldWire: return new Color(1f, 0.78f, 0.38f);
                case NumberRingStyle.PrintedWhite: return new Color(0.92f, 0.91f, 0.88f);
                default: return new Color(0.82f, 0.82f, 0.84f);
            }
        }

        public static float Luma(Vector3 c) => c.x * 0.3f + c.y * 0.59f + c.z * 0.11f;
        public static float Luma(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
    }
}
