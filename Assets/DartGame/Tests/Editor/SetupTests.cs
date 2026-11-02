using System;
using NUnit.Framework;
using UnityEngine;

namespace DartGame.Tests
{
    /// <summary>Board lights, board looks, venues and the dart editor read-outs.</summary>
    public class SetupTests
    {
        [Test]
        public void LedRingLightsTheBoardEvenly()
        {
            BoardLights.Range(BoardLights.LedRing(), out float min, out float max, out float centre);
            Assert.Less(max / min, 1.5f, "LED ring must light the whole board evenly");
            // The old ring gave the number ring up to 7 times the light of the bull.
            Assert.Less(max / centre, 1.4f, "edge (numbers) not much brighter than the bull");
        }

        [Test]
        public void AllLightingsAreAboutEquallyBright()
        {
            BoardLights.Range(new[] { BoardLights.BoardSpot() }, out _, out float spotMax, out float spot);
            foreach (BoardLighting mode in Enum.GetValues(typeof(BoardLighting)))
            {
                BoardLights.Range(BoardLights.For(mode), out float min, out float max, out float centre);
                Assert.Greater(centre, spot * 0.75f, mode + " too dark");
                Assert.Less(centre, spot * 1.5f, mode + " too bright");
                Assert.LessOrEqual(max, spotMax * 1.05f, mode + " hot spot brighter than the board lamp");
                Assert.Greater(min, 0f, mode + " leaves part of the board dark");
            }
        }

        [Test]
        public void StageSpotsHaveNoHotSpot()
        {
            BoardLights.Range(BoardLights.StageSpots(), out float min, out float max, out _);
            Assert.Less(max / min, 1.6f);
        }

        [Test]
        public void LedRingSitsOutsideTheCatchRing()
        {
            Assert.Greater(BoardLights.RingInnerRadius, DartboardMeshes.SurroundOuterRadius, "ring must not cover the catch ring");
            Assert.Greater(BoardLights.LedRadius, BoardLights.RingInnerRadius);
            Assert.Less(BoardLights.RingOuterRadius, RoomBuilder.CabinetHalf, "ring fits into the cabinet");
            Assert.Less(BoardLights.RingFrontZ, 0f, "ring stands in front of the board");
        }

        [Test]
        public void SettingNamesMatchTheOptions()
        {
            Assert.AreEqual(Enum.GetValues(typeof(BoardLighting)).Length, GameSettings.LightingNames.Length);
            Assert.AreEqual(Enum.GetValues(typeof(Venue)).Length, GameSettings.VenueNames.Length);
            Assert.AreEqual(Enum.GetValues(typeof(Venue)).Length, GameSettings.VenueDescriptions.Length);
            Assert.AreEqual(Enum.GetValues(typeof(BoardColors)).Length, GameSettings.BoardColorNames.Length);
            Assert.AreEqual(Enum.GetValues(typeof(SpiderStyle)).Length, GameSettings.SpiderNames.Length);
            Assert.AreEqual(Enum.GetValues(typeof(NumberRingStyle)).Length, GameSettings.NumberRingNames.Length);
            Assert.AreEqual(Enum.GetValues(typeof(SurroundColor)).Length, GameSettings.SurroundNames.Length);
        }

        static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;

        [Test]
        public void EveryBoardPaletteIsReadable()
        {
            foreach (BoardColors c in Enum.GetValues(typeof(BoardColors)))
            {
                var f = BoardPalette.Face(c);
                Assert.Greater(BoardPalette.Luma(f.Light) - BoardPalette.Luma(f.Dark), 0.25f, c + ": singles need contrast");
                // Double/treble beds must stand out from the singles they belong to and from each other.
                Assert.Greater(Distance(f.RingOnDark, f.Dark), 0.3f, c + ": bed on dark");
                Assert.Greater(Distance(f.RingOnLight, f.Light), 0.3f, c + ": bed on light");
                Assert.Greater(Distance(f.RingOnDark, f.RingOnLight), 0.3f, c + ": beds");
                Assert.Greater(Distance(f.InnerBull, f.OuterBull), 0.3f, c + ": bulls");
            }
        }

        [Test]
        public void SurroundColoursCanBeToldApart()
        {
            var values = (SurroundColor[])Enum.GetValues(typeof(SurroundColor));
            for (int i = 0; i < values.Length; i++)
                for (int j = i + 1; j < values.Length; j++)
                {
                    Color a = BoardPalette.Surround(values[i]), b = BoardPalette.Surround(values[j]);
                    float d = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                    Assert.Greater(d, 0.1f, values[i] + " vs " + values[j]);
                }
            // The logo print is always readable on the foam.
            foreach (var s in values)
                Assert.Greater(Mathf.Abs(BoardPalette.Luma(BoardPalette.LogoPrint(s)) - BoardPalette.Luma(BoardPalette.Surround(s))), 0.2f, s.ToString());
        }

        [Test]
        public void AppearanceFollowsTheSettings()
        {
            var s = new GameSettings
            {
                boardColors = BoardColors.Midnight,
                spider = SpiderStyle.Blade,
                numberRing = NumberRingStyle.PrintedWhite,
                surround = SurroundColor.Blue,
                surroundLogo = false
            };
            var a = s.Appearance;
            Assert.AreEqual(BoardColors.Midnight, a.Colors);
            Assert.AreEqual(SpiderStyle.Blade, a.Spider);
            Assert.AreEqual(NumberRingStyle.PrintedWhite, a.Numbers);
            Assert.AreEqual(SurroundColor.Blue, a.Surround);
            Assert.IsFalse(a.Logo);
        }

        static DartDesign Preset(string name)
        {
            foreach (var d in DartCatalog.CreatePresets()) if (d.name == name) return d;
            Assert.Fail("preset missing: " + name);
            return null;
        }

        [Test]
        public void DartCharacterReadsTheBalance()
        {
            var torpedo = DartPhysicalModel.Compute(Preset("Torpedo Pro"));
            var teardrop = DartPhysicalModel.Compute(Preset("Tropfen 26 Heavy"));
            Assert.AreEqual("frontlastig", DartCharacter.BalanceLabel(torpedo));
            Assert.AreEqual("hecklastig", DartCharacter.BalanceLabel(teardrop));
            Assert.Less(DartCharacter.Balance01(torpedo), DartCharacter.Balance01(teardrop));
            Assert.AreEqual("schwer", DartCharacter.WeightLabel(teardrop));
            Assert.AreEqual("schnell", DartCharacter.DragLabel(DartPhysicalModel.Compute(Preset("Stealth"))));
        }

        [Test]
        public void PresetsFitTheMeterScales()
        {
            // All real darts must land inside the editor bars, not stuck at the ends.
            foreach (var d in DartCatalog.CreatePresets())
            {
                var m = DartPhysicalModel.Compute(d);
                foreach (float v in new[] { DartCharacter.Balance01(m), DartCharacter.Stability01(m), DartCharacter.Drag01(m) })
                {
                    Assert.Greater(v, 0.02f, d.name);
                    Assert.Less(v, 0.98f, d.name);
                }
                Assert.IsTrue(DartCharacter.Summary(m).Contains("·"), d.name);
            }
        }
    }
}
