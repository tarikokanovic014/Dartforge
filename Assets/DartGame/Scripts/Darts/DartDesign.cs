using System;
using System.Collections.Generic;
using UnityEngine;

namespace DartGame
{
    public enum BarrelMaterial { Tungsten97, Tungsten95, Tungsten90, Tungsten80, NickelSilver, Brass }
    public enum BarrelShape { Straight, Torpedo, Bomb, Teardrop, Scalloped }
    public enum GripStyle { Smooth, Rings, Shark, Micro, Knurled, RingsAndKnurl }
    public enum BarrelFinish { Natural, BlackPvd, Gold, Blue, Red, Green, Copper, Titanium, Chrome }
    public enum TipStyle { Smooth, Grooved, Diamond }
    public enum ShaftMaterial { Nylon, Aluminium, Carbon, Titanium }
    public enum FlightShape { Standard, SmallStandard, Slim, Kite, Pear }
    public enum FlightPattern { Solid, TwoTone, Stripes, Border, Flames, Dots, Checker, Tricolor, Gradient, Target, Star }

    /// <summary>
    /// Complete, serialisable description of a player-built dart. All lengths in millimetres.
    /// </summary>
    [Serializable]
    public class DartDesign
    {
        public string id = Guid.NewGuid().ToString("N");
        public string name = "Mein Dart";

        // Tip (steel point)
        public float tipLength = 32f;
        public TipStyle tipStyle = TipStyle.Grooved;
        public bool tipBlack;

        // Barrel
        public BarrelMaterial barrelMaterial = BarrelMaterial.Tungsten90;
        public float barrelLength = 50f;
        public float barrelDiameter = 7.0f;
        public BarrelShape barrelShape = BarrelShape.Straight;
        public GripStyle gripStyle = GripStyle.Rings;
        public float gripDepth = 1f;
        public BarrelFinish finish = BarrelFinish.Natural;
        public bool colorGrooves;
        public Color grooveColor = new Color(0.05f, 0.05f, 0.06f);

        // Shaft
        public float shaftLength = 41f;
        public ShaftMaterial shaftMaterial = ShaftMaterial.Nylon;
        public Color shaftColor = new Color(0.08f, 0.08f, 0.09f);

        // Flight
        public FlightShape flightShape = FlightShape.Standard;
        public int flightMicron = 100;
        public FlightPattern flightPattern = FlightPattern.TwoTone;
        public Color flightColorA = new Color(0.85f, 0.08f, 0.08f);
        public Color flightColorB = new Color(0.04f, 0.04f, 0.05f);
        public Color flightColorC = new Color(0.95f, 0.95f, 0.95f);
        public string flightText = "";
        public bool flightGloss = true;

        public DartDesign Clone()
        {
            var json = JsonUtility.ToJson(this);
            var copy = JsonUtility.FromJson<DartDesign>(json);
            return copy;
        }

        public DartDesign CloneWithNewId()
        {
            var copy = Clone();
            copy.id = Guid.NewGuid().ToString("N");
            return copy;
        }

        /// <summary>Clamps all values into the ranges the workshop allows.</summary>
        public void Validate()
        {
            if (string.IsNullOrEmpty(id)) id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(name)) name = "Dart";
            if (name.Length > 24) name = name.Substring(0, 24);
            tipLength = Mathf.Clamp(tipLength, DartLimits.TipMin, DartLimits.TipMax);
            barrelLength = Mathf.Clamp(barrelLength, DartLimits.BarrelLengthMin, DartLimits.BarrelLengthMax);
            barrelDiameter = Mathf.Clamp(barrelDiameter, DartLimits.BarrelDiameterMin, DartLimits.BarrelDiameterMax);
            gripDepth = Mathf.Clamp(gripDepth, DartLimits.GripMin, DartLimits.GripMax);
            shaftLength = Mathf.Clamp(shaftLength, DartLimits.ShaftMin, DartLimits.ShaftMax);
            if (flightMicron != 75 && flightMicron != 100 && flightMicron != 150) flightMicron = 100;
            if (flightText == null) flightText = "";
            flightText = flightText.ToUpperInvariant();
            if (flightText.Length > 3) flightText = flightText.Substring(0, 3);
        }

        /// <summary>Stable hash of everything that influences the visual mesh (used for mesh caching).</summary>
        public string VisualKey() => JsonUtility.ToJson(this).Replace(id, string.Empty);
    }

    public static class DartLimits
    {
        public const float TipMin = 26f, TipMax = 40f;
        public const float BarrelLengthMin = 38f, BarrelLengthMax = 58f;
        public const float BarrelDiameterMin = 5.8f, BarrelDiameterMax = 9.0f;
        public const float GripMin = 0.2f, GripMax = 1.6f;
        public const float ShaftMin = 26f, ShaftMax = 53f;
    }

    /// <summary>German display names and physical constants for the design options.</summary>
    public static class DartCatalog
    {
        public static readonly string[] BarrelMaterialNames = { "Tungsten 97%", "Tungsten 95%", "Tungsten 90%", "Tungsten 80%", "Nickel-Silber", "Messing" };
        public static readonly string[] BarrelShapeNames = { "Gerade", "Torpedo", "Bombe", "Tropfen (hecklastig)", "Tailliert" };
        public static readonly string[] GripNames = { "Glatt", "Ringe", "Haifisch", "Mikro-Rillen", "Rändelung", "Ringe + Rändel" };
        public static readonly string[] FinishNames = { "Natur", "Schwarz PVD", "Gold (TiN)", "Blau", "Rot", "Grün", "Kupfer", "Titan-Grau", "Chrom" };
        public static readonly string[] TipNames = { "Glatt", "Geriffelt", "Diamant-Schliff" };
        public static readonly string[] ShaftMaterialNames = { "Nylon", "Aluminium", "Carbon", "Titan" };
        public static readonly string[] FlightShapeNames = { "Standard", "Klein Standard", "Slim", "Kite", "Birne" };
        public static readonly string[] FlightPatternNames = { "Einfarbig", "Zweifarbig", "Streifen", "Rand", "Flammen", "Punkte", "Schachbrett", "Trikolore", "Verlauf", "Zielscheibe", "Stern" };
        public static readonly int[] FlightThicknesses = { 75, 100, 150 };

        /// <summary>Density in g/cm³ (= mg/mm³).</summary>
        public static float Density(BarrelMaterial m)
        {
            switch (m)
            {
                case BarrelMaterial.Tungsten97: return 18.5f;
                case BarrelMaterial.Tungsten95: return 18.0f;
                case BarrelMaterial.Tungsten90: return 17.0f;
                case BarrelMaterial.Tungsten80: return 15.4f;
                case BarrelMaterial.NickelSilver: return 8.7f;
                default: return 8.5f;
            }
        }

        public static float Density(ShaftMaterial m)
        {
            switch (m)
            {
                case ShaftMaterial.Aluminium: return 2.7f;
                case ShaftMaterial.Carbon: return 1.55f;
                case ShaftMaterial.Titanium: return 4.5f;
                default: return 1.15f;
            }
        }

        public const float SteelDensity = 7.85f;
        public const float FlightDensity = 1.38f; // PET film

        public static readonly Color[] Palette =
        {
            new Color(0.85f, 0.08f, 0.08f), new Color(0.95f, 0.35f, 0.05f), new Color(0.98f, 0.78f, 0.05f), new Color(0.55f, 0.85f, 0.1f),
            new Color(0.05f, 0.6f, 0.25f), new Color(0.05f, 0.7f, 0.7f), new Color(0.1f, 0.45f, 0.95f), new Color(0.12f, 0.15f, 0.55f),
            new Color(0.5f, 0.15f, 0.8f), new Color(0.95f, 0.3f, 0.65f), new Color(0.95f, 0.95f, 0.95f), new Color(0.6f, 0.6f, 0.62f),
            new Color(0.25f, 0.25f, 0.27f), new Color(0.04f, 0.04f, 0.05f), new Color(0.45f, 0.28f, 0.12f), new Color(0.85f, 0.7f, 0.45f)
        };

        /// <summary>The presets every player starts with: the DARTFORGE darts from the website, the pro darts, the classics.</summary>
        public static List<DartDesign> CreatePresets()
        {
            var list = CreateWebsitePresets();
            list.AddRange(CreateProPresets());

            list.Add(new DartDesign
            {
                name = "Pro 23 Ringe",
                barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 48f, barrelDiameter = 6.8f,
                barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Rings, gripDepth = 1.1f, finish = BarrelFinish.Natural,
                colorGrooves = true, grooveColor = new Color(0.04f, 0.04f, 0.05f),
                shaftLength = 41f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = new Color(0.06f, 0.06f, 0.07f),
                flightShape = FlightShape.Standard, flightPattern = FlightPattern.Flames,
                flightColorA = new Color(0.04f, 0.04f, 0.05f), flightColorB = new Color(0.95f, 0.35f, 0.05f), flightColorC = new Color(0.98f, 0.78f, 0.05f),
                tipStyle = TipStyle.Grooved
            });

            list.Add(new DartDesign
            {
                name = "Torpedo 21 Gold",
                barrelMaterial = BarrelMaterial.Tungsten95, barrelLength = 46f, barrelDiameter = 7.0f,
                barrelShape = BarrelShape.Torpedo, gripStyle = GripStyle.Shark, gripDepth = 1f, finish = BarrelFinish.Gold,
                shaftLength = 35f, shaftMaterial = ShaftMaterial.Carbon, shaftColor = new Color(0.05f, 0.05f, 0.05f),
                flightShape = FlightShape.Kite, flightPattern = FlightPattern.TwoTone,
                flightColorA = new Color(0.04f, 0.04f, 0.05f), flightColorB = new Color(0.98f, 0.78f, 0.05f), flightColorC = new Color(0.95f, 0.95f, 0.95f),
                tipStyle = TipStyle.Diamond, tipBlack = true
            });

            list.Add(new DartDesign
            {
                name = "Slim 24 Black",
                barrelMaterial = BarrelMaterial.Tungsten97, barrelLength = 52f, barrelDiameter = 6.3f,
                barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Micro, gripDepth = 1.2f, finish = BarrelFinish.BlackPvd,
                colorGrooves = true, grooveColor = new Color(0.1f, 0.45f, 0.95f),
                shaftLength = 44f, shaftMaterial = ShaftMaterial.Titanium, shaftColor = new Color(0.6f, 0.6f, 0.62f),
                flightShape = FlightShape.Slim, flightPattern = FlightPattern.Stripes,
                flightColorA = new Color(0.1f, 0.45f, 0.95f), flightColorB = new Color(0.95f, 0.95f, 0.95f), flightColorC = new Color(0.04f, 0.04f, 0.05f),
                tipStyle = TipStyle.Grooved
            });

            list.Add(new DartDesign
            {
                name = "Kneipe Messing 18",
                barrelMaterial = BarrelMaterial.Brass, barrelLength = 50f, barrelDiameter = 8.6f,
                barrelShape = BarrelShape.Bomb, gripStyle = GripStyle.Knurled, gripDepth = 1f, finish = BarrelFinish.Natural,
                shaftLength = 41f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = new Color(0.85f, 0.08f, 0.08f),
                flightShape = FlightShape.Standard, flightPattern = FlightPattern.Tricolor,
                flightColorA = new Color(0.04f, 0.04f, 0.05f), flightColorB = new Color(0.85f, 0.08f, 0.08f), flightColorC = new Color(0.98f, 0.78f, 0.05f),
                tipStyle = TipStyle.Smooth
            });

            list.Add(new DartDesign
            {
                name = "Tropfen 26 Heavy",
                barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 52f, barrelDiameter = 7.5f,
                barrelShape = BarrelShape.Teardrop, gripStyle = GripStyle.RingsAndKnurl, gripDepth = 0.9f, finish = BarrelFinish.Titanium,
                shaftLength = 35f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = new Color(0.85f, 0.08f, 0.08f),
                flightShape = FlightShape.Pear, flightPattern = FlightPattern.Target,
                flightColorA = new Color(0.95f, 0.95f, 0.95f), flightColorB = new Color(0.85f, 0.08f, 0.08f), flightColorC = new Color(0.04f, 0.04f, 0.05f),
                tipStyle = TipStyle.Grooved
            });

            foreach (var d in list) d.Validate();
            return list;
        }

        /// <summary>
        /// Darts in the style of famous professionals. The names are deliberately changed (they are not the real
        /// players and not their official darts); weight, shape and colours follow the well known look.
        /// Barrel diameters were solved so the box weight matches.
        /// </summary>
        public static List<DartDesign> CreateProPresets()
        {
            Color black = Hex(0x111111), white = Hex(0xf4f1ea), nylon = Hex(0x141416);
            var list = new List<DartDesign>
            {
                new DartDesign
                {
                    name = "Luke Lidler", // 23 g, black and gold
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 50f, barrelDiameter = 6.66f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Rings, gripDepth = 1f, finish = BarrelFinish.BlackPvd,
                    colorGrooves = true, grooveColor = Hex(0xd9a93a),
                    shaftLength = 35f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = black,
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.TwoTone,
                    flightColorA = black, flightColorB = Hex(0xd9a93a), flightColorC = white,
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Mike van Gerben", // 23 g, green and black
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 48f, barrelDiameter = 6.98f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Shark, gripDepth = 1f, finish = BarrelFinish.Green,
                    colorGrooves = true, grooveColor = black,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = black,
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Stripes,
                    flightColorA = Hex(0x16a35a), flightColorB = black, flightColorC = white,
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Phil Tayler", // 26 g, classic silver rings
                    barrelMaterial = BarrelMaterial.Tungsten95, barrelLength = 52f, barrelDiameter = 6.74f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Rings, gripDepth = 1.1f, finish = BarrelFinish.Natural,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = nylon,
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Border, flightText = "26",
                    flightColorA = black, flightColorB = Hex(0xc8ccd2), flightColorC = white,
                    tipStyle = TipStyle.Smooth
                },
                new DartDesign
                {
                    name = "Gerwin Preis", // 23 g, ice blue
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 50f, barrelDiameter = 6.84f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Shark, gripDepth = 1f, finish = BarrelFinish.Blue,
                    colorGrooves = true, grooveColor = white,
                    shaftLength = 35f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = Hex(0x9fd8ee),
                    flightShape = FlightShape.Kite, flightPattern = FlightPattern.Gradient, flightText = "ICE",
                    flightColorA = Hex(0xdff4fb), flightColorB = Hex(0x2d55d8), flightColorC = white,
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Peter Rite", // 22 g, colourful "snake" look
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 50f, barrelDiameter = 6.64f,
                    barrelShape = BarrelShape.Torpedo, gripStyle = GripStyle.Micro, gripDepth = 1f, finish = BarrelFinish.Natural,
                    colorGrooves = true, grooveColor = Hex(0x16a35a),
                    shaftLength = 35f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = Hex(0xfacc15),
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Flames,
                    flightColorA = black, flightColorB = Hex(0x16a35a), flightColorC = Hex(0xfacc15),
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Luke Humfrey", // 24 g, titanium grey and blue
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 50f, barrelDiameter = 6.73f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.RingsAndKnurl, gripDepth = 1f, finish = BarrelFinish.Titanium,
                    colorGrooves = true, grooveColor = Hex(0x22d3ee),
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Carbon, shaftColor = black,
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Stripes,
                    flightColorA = Hex(0x1e3a8a), flightColorB = white, flightColorC = Hex(0x22d3ee),
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Mike Smyth", // 23 g, red and black
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 48f, barrelDiameter = 6.81f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Rings, gripDepth = 1f, finish = BarrelFinish.Red,
                    colorGrooves = true, grooveColor = black,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = nylon,
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.TwoTone,
                    flightColorA = Hex(0xe3262f), flightColorB = black, flightColorC = white,
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Fallon Shamrock", // 20 g, pink
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 46f, barrelDiameter = 6.64f,
                    barrelShape = BarrelShape.Torpedo, gripStyle = GripStyle.Micro, gripDepth = 1f, finish = BarrelFinish.Natural,
                    colorGrooves = true, grooveColor = Hex(0xff2e88),
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = Hex(0xff2e88),
                    flightShape = FlightShape.Pear, flightPattern = FlightPattern.Star,
                    flightColorA = Hex(0xff2e88), flightColorB = white, flightColorC = black,
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Ray van Barnfeld", // 23 g, orange
                    barrelMaterial = BarrelMaterial.Tungsten95, barrelLength = 50f, barrelDiameter = 6.36f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Knurled, gripDepth = 1f, finish = BarrelFinish.Natural,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = Hex(0xff7a00),
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Tricolor,
                    flightColorA = Hex(0xff7a00), flightColorB = white, flightColorC = Hex(0x1e3a8a),
                    tipStyle = TipStyle.Smooth
                }
            };
            foreach (var d in list) d.Validate();
            return list;
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        /// <summary>
        /// The presets of the DARTFORGE website (Pfeil-Editor). Barrel diameters were solved so that the
        /// computed box weight (barrel + point) matches the weight shown on the website.
        /// </summary>
        public static List<DartDesign> CreateWebsitePresets()
        {
            Color nylonBlack = Hex(0x141416);
            var list = new List<DartDesign>
            {
                new DartDesign
                {
                    name = "Torpedo Pro", // 22 g
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 46f, barrelDiameter = 7.36f,
                    barrelShape = BarrelShape.Torpedo, gripStyle = GripStyle.Shark, gripDepth = 1f, finish = BarrelFinish.Natural,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = nylonBlack,
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Target, flightText = "DF",
                    flightColorA = Hex(0xe3262f), flightColorB = Hex(0x0b0b0b), flightColorC = Hex(0xe3262f),
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Stealth", // 24 g
                    barrelMaterial = BarrelMaterial.Tungsten95, barrelLength = 50f, barrelDiameter = 6.62f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Rings, gripDepth = 1f, finish = BarrelFinish.BlackPvd,
                    colorGrooves = true, grooveColor = Hex(0xff2e88),
                    shaftLength = 35f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = nylonBlack,
                    flightShape = FlightShape.Slim, flightPattern = FlightPattern.Solid,
                    flightColorA = Hex(0xff2e88), flightColorB = Hex(0x0b0b0b), flightColorC = Hex(0xf4f1ea),
                    tipStyle = TipStyle.Smooth, tipBlack = true
                },
                new DartDesign
                {
                    name = "Goldfinger", // 23 g
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 46f, barrelDiameter = 7.39f,
                    barrelShape = BarrelShape.Bomb, gripStyle = GripStyle.Rings, gripDepth = 1f, finish = BarrelFinish.Gold,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = nylonBlack,
                    flightShape = FlightShape.Kite, flightPattern = FlightPattern.Flames,
                    flightColorA = Hex(0x111111), flightColorB = Hex(0xff3b1f), flightColorC = Hex(0xffb020),
                    tipStyle = TipStyle.Grooved
                },
                new DartDesign
                {
                    name = "Old School", // 20 g
                    barrelMaterial = BarrelMaterial.Brass, barrelLength = 54f, barrelDiameter = 8.66f,
                    barrelShape = BarrelShape.Bomb, gripStyle = GripStyle.Smooth, gripDepth = 1f, finish = BarrelFinish.Natural,
                    shaftLength = 48f, shaftMaterial = ShaftMaterial.Nylon, shaftColor = nylonBlack,
                    flightShape = FlightShape.Pear, flightPattern = FlightPattern.Stripes,
                    flightColorA = Hex(0x16a35a), flightColorB = Hex(0x0b0b0b), flightColorC = Hex(0xefe3c4),
                    tipStyle = TipStyle.Smooth
                },
                new DartDesign
                {
                    name = "Ice", // 21 g
                    barrelMaterial = BarrelMaterial.Tungsten90, barrelLength = 46f, barrelDiameter = 6.66f,
                    barrelShape = BarrelShape.Straight, gripStyle = GripStyle.Rings, gripDepth = 1f, finish = BarrelFinish.Blue,
                    shaftLength = 41f, shaftMaterial = ShaftMaterial.Aluminium, shaftColor = Hex(0xc9d6e3),
                    flightShape = FlightShape.Standard, flightPattern = FlightPattern.Gradient,
                    flightColorA = Hex(0xdff4fb), flightColorB = Hex(0x9fe3f2), flightColorC = Hex(0xffffff),
                    tipStyle = TipStyle.Grooved
                }
            };
            foreach (var d in list) d.Validate();
            return list;
        }
    }
}
