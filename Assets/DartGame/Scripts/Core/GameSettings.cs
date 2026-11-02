using UnityEngine;

namespace DartGame
{
    public enum ThrowControl
    {
        /// <summary>Hold, pull back and flick the mouse forward. Speed and straightness of the flick matter.</summary>
        Flick,
        /// <summary>Click to throw at the (swaying) aim point.</summary>
        Click
    }

    public enum Difficulty
    {
        Beginner,
        Advanced,
        Pro
    }

    public enum BoardLighting
    {
        Spot,
        LedRing,
        /// <summary>Two stage spots from the left and right (tournament look, almost no shadows).</summary>
        Stage
    }

    /// <summary>Where the board hangs (the "Kulisse").</summary>
    public enum Venue
    {
        Bar,
        Arena,
        Basement,
        LivingRoom
    }

    /// <summary>Colours of the printed board face.</summary>
    public enum BoardColors
    {
        Classic,
        Champion,
        Retro,
        Midnight
    }

    public enum SpiderStyle
    {
        /// <summary>Round steel wire (classic).</summary>
        Round,
        /// <summary>Thin blade wires: less metal, fewer reflections.</summary>
        Blade,
        /// <summary>Black coated wires.</summary>
        Black
    }

    public enum NumberRingStyle
    {
        SilverWire,
        GoldWire,
        /// <summary>Flat black ring with bold white print (best readable).</summary>
        PrintedWhite
    }

    public enum SurroundColor
    {
        Black,
        Red,
        Blue,
        Green,
        Grey
    }

    /// <summary>Player preferences, persisted in PlayerPrefs.</summary>
    public class GameSettings
    {
        public ThrowControl throwControl = ThrowControl.Flick;
        public Difficulty difficulty = Difficulty.Advanced;
        public float sensitivity = 1f;
        public bool showAimPoint = true;
        public bool autoCalibrateFlick = true;
        public BoardLighting lighting = BoardLighting.Spot;
        public bool depthOfField = true;
        public bool ultraTextures;
        public float boardWear = 0.45f;
        public float masterVolume = 0.8f;
        public bool ambience = true;
        public bool closeUpAfterVisit = true;
        public float fieldOfView = 26f;
        public Venue venue = Venue.Bar;
        public BoardColors boardColors = BoardColors.Classic;
        public SpiderStyle spider = SpiderStyle.Round;
        public NumberRingStyle numberRing = NumberRingStyle.SilverWire;
        public SurroundColor surround = SurroundColor.Black;
        public bool surroundLogo = true;

        const string Prefix = "DartGame.";

        public static GameSettings Load()
        {
            var s = new GameSettings();
            s.throwControl = (ThrowControl)PlayerPrefs.GetInt(Prefix + "throwControl", (int)s.throwControl);
            s.difficulty = (Difficulty)PlayerPrefs.GetInt(Prefix + "difficulty", (int)s.difficulty);
            s.sensitivity = PlayerPrefs.GetFloat(Prefix + "sensitivity", s.sensitivity);
            s.showAimPoint = PlayerPrefs.GetInt(Prefix + "showAimPoint", s.showAimPoint ? 1 : 0) == 1;
            s.autoCalibrateFlick = PlayerPrefs.GetInt(Prefix + "autoCalibrateFlick", s.autoCalibrateFlick ? 1 : 0) == 1;
            s.lighting = (BoardLighting)PlayerPrefs.GetInt(Prefix + "lighting", (int)s.lighting);
            s.depthOfField = PlayerPrefs.GetInt(Prefix + "depthOfField", s.depthOfField ? 1 : 0) == 1;
            s.ultraTextures = PlayerPrefs.GetInt(Prefix + "ultraTextures", s.ultraTextures ? 1 : 0) == 1;
            s.boardWear = PlayerPrefs.GetFloat(Prefix + "boardWear", s.boardWear);
            s.masterVolume = PlayerPrefs.GetFloat(Prefix + "masterVolume", s.masterVolume);
            s.ambience = PlayerPrefs.GetInt(Prefix + "ambience", s.ambience ? 1 : 0) == 1;
            s.closeUpAfterVisit = PlayerPrefs.GetInt(Prefix + "closeUpAfterVisit", s.closeUpAfterVisit ? 1 : 0) == 1;
            s.fieldOfView = PlayerPrefs.GetFloat(Prefix + "fieldOfView", s.fieldOfView);
            s.venue = (Venue)PlayerPrefs.GetInt(Prefix + "venue", (int)s.venue);
            s.boardColors = (BoardColors)PlayerPrefs.GetInt(Prefix + "boardColors", (int)s.boardColors);
            s.spider = (SpiderStyle)PlayerPrefs.GetInt(Prefix + "spider", (int)s.spider);
            s.numberRing = (NumberRingStyle)PlayerPrefs.GetInt(Prefix + "numberRing", (int)s.numberRing);
            s.surround = (SurroundColor)PlayerPrefs.GetInt(Prefix + "surround", (int)s.surround);
            s.surroundLogo = PlayerPrefs.GetInt(Prefix + "surroundLogo", s.surroundLogo ? 1 : 0) == 1;
            s.Clamp();
            return s;
        }

        public void Save()
        {
            Clamp();
            PlayerPrefs.SetInt(Prefix + "throwControl", (int)throwControl);
            PlayerPrefs.SetInt(Prefix + "difficulty", (int)difficulty);
            PlayerPrefs.SetFloat(Prefix + "sensitivity", sensitivity);
            PlayerPrefs.SetInt(Prefix + "showAimPoint", showAimPoint ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "autoCalibrateFlick", autoCalibrateFlick ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "lighting", (int)lighting);
            PlayerPrefs.SetInt(Prefix + "depthOfField", depthOfField ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "ultraTextures", ultraTextures ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "boardWear", boardWear);
            PlayerPrefs.SetFloat(Prefix + "masterVolume", masterVolume);
            PlayerPrefs.SetInt(Prefix + "ambience", ambience ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "closeUpAfterVisit", closeUpAfterVisit ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "fieldOfView", fieldOfView);
            PlayerPrefs.SetInt(Prefix + "venue", (int)venue);
            PlayerPrefs.SetInt(Prefix + "boardColors", (int)boardColors);
            PlayerPrefs.SetInt(Prefix + "spider", (int)spider);
            PlayerPrefs.SetInt(Prefix + "numberRing", (int)numberRing);
            PlayerPrefs.SetInt(Prefix + "surround", (int)surround);
            PlayerPrefs.SetInt(Prefix + "surroundLogo", surroundLogo ? 1 : 0);
            PlayerPrefs.Save();
        }

        void Clamp()
        {
            sensitivity = Mathf.Clamp(sensitivity, 0.4f, 2.5f);
            boardWear = Mathf.Clamp01(boardWear);
            masterVolume = Mathf.Clamp01(masterVolume);
            fieldOfView = Mathf.Clamp(fieldOfView, 14f, 45f);
            lighting = ClampEnum(lighting, LightingNames.Length);
            venue = ClampEnum(venue, VenueNames.Length);
            boardColors = ClampEnum(boardColors, BoardColorNames.Length);
            spider = ClampEnum(spider, SpiderNames.Length);
            numberRing = ClampEnum(numberRing, NumberRingNames.Length);
            surround = ClampEnum(surround, SurroundNames.Length);
        }

        static T ClampEnum<T>(T value, int count) where T : System.Enum
        {
            int i = System.Convert.ToInt32(value);
            return i >= 0 && i < count ? value : (T)System.Enum.ToObject(typeof(T), 0);
        }

        /// <summary>The look of the board (everything except the venue and the light).</summary>
        public BoardAppearance Appearance => new BoardAppearance
        {
            Colors = boardColors,
            Spider = spider,
            Numbers = numberRing,
            Surround = surround,
            Logo = surroundLogo
        };

        public static readonly string[] ThrowControlNames = { "Realistisch (Wurfgeste)", "Einfach (Klick)" };
        public static readonly string[] DifficultyNames = { "Einsteiger", "Fortgeschritten", "Profi (realistisch)" };
        public static readonly string[] LightingNames = { "Board-Strahler", "LED-Ringlicht", "Bühnenlicht" };
        public static readonly string[] VenueNames = { "Dart-Bar", "Turnier-Bühne", "Hobbykeller", "Wohnzimmer" };
        public static readonly string[] VenueDescriptions =
        {
            "Dunkle Kneipe mit Neon, Pendelleuchten und Kreidetafeln im Schrank.",
            "Wie im Fernsehen: schwarze Bühne, rote LED-Streifen und Anzeigetafeln neben dem Board.",
            "Ziegelwand, Betonboden, Leuchtstoffröhre und eine zerschossene Spanplatte hinter dem Board.",
            "Tapete, Holzvertäfelung, Teppich, Stehlampe und ein klassischer Nussbaum-Schrank."
        };
        public static readonly string[] BoardColorNames = { "Klassisch", "Champion", "Retro", "Midnight" };
        public static readonly string[] SpiderNames = { "Rund (klassisch)", "Blade (dünn)", "Schwarz" };
        public static readonly string[] NumberRingNames = { "Silberdraht", "Golddraht", "Weiß gedruckt" };
        public static readonly string[] SurroundNames = { "Schwarz", "Rot", "Blau", "Grün", "Grau" };

        /// <summary>How strongly the speed error of the flick is transmitted to the dart.</summary>
        public float SpeedErrorFactor => difficulty == Difficulty.Beginner ? 0.22f : difficulty == Difficulty.Advanced ? 0.45f : 0.8f;
        /// <summary>How strongly a sideways flick turns into a sideways dart.</summary>
        public float LateralErrorFactor => difficulty == Difficulty.Beginner ? 0.06f : difficulty == Difficulty.Advanced ? 0.12f : 0.2f;
        /// <summary>Natural hand sway amplitude at the board in metres.</summary>
        public float SwayAmplitude => difficulty == Difficulty.Beginner ? 0.0018f : difficulty == Difficulty.Advanced ? 0.0042f : 0.0072f;
        /// <summary>Random release error (degrees, 1 sigma).</summary>
        public float ReleaseJitterDeg => difficulty == Difficulty.Beginner ? 0.05f : difficulty == Difficulty.Advanced ? 0.1f : 0.16f;
    }
}
