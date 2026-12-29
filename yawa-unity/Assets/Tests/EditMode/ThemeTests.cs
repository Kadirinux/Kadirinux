using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Yawa.Shared.Theme;

namespace Yawa.Tests.EditMode
{
    public sealed class ThemeTests
    {
        private const double MinimumContrast = 4.5;

        [TestCase(Palette.Ink, Palette.Canvas)]
        [TestCase(Palette.InkMuted, Palette.Canvas)]
        [TestCase(Palette.InkMuted, Palette.Surface)]
        [TestCase(Palette.InkMuted, Palette.Sunken)]
        [TestCase(Palette.GainText, Palette.Surface)]
        [TestCase(Palette.LossText, Palette.Surface)]
        [TestCase(Palette.LossText, Palette.Canvas)]
        [TestCase(Palette.InkStrong, Palette.Green)]
        [TestCase(Palette.InkStrong, Palette.Gold)]
        [TestCase(Palette.InkStrong, Palette.Orange)]
        [TestCase(Palette.InkStrong, Palette.Red)]
        [TestCase(Palette.InkStrong, Palette.Purple)]
        [TestCase(Palette.Surface, Palette.Blue)]
        public void TextPairs_MeetWcagAa(string textColor, string background) =>
            Assert.That(Palette.GetContrast(textColor, background), Is.GreaterThanOrEqualTo(MinimumContrast));

        [Test]
        public void StyleSheetVariables_MatchPalette()
        {
            var found = new Dictionary<string, string>();
            foreach (Match match in Regex.Matches(ReadStyleSheet(), @"(--yawa-[\w-]+):\s*(#[0-9A-Fa-f]{6});"))
            {
                found.Add(match.Groups[1].Value, match.Groups[2].Value);
            }

            Assert.That(found, Is.EquivalentTo(Palette.UssVariables));
        }

        [Test]
        public void StyleSheet_UsesOnlyDefinedVariables()
        {
            foreach (Match match in Regex.Matches(ReadStyleSheet(), @"var\((--[\w-]+)\)"))
            {
                Assert.That(Palette.UssVariables.Keys, Does.Contain(match.Groups[1].Value));
            }
        }

        // Kaynak yolundan bulunur; böylece hem Unity'de hem dotnet test ile çalışır.
        private static string ReadStyleSheet([CallerFilePath] string testFile = "")
        {
            string assets = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, "..", ".."));
            return File.ReadAllText(Path.Combine(assets, "Core", "Theme", "Resources", "YawaTheme.uss"));
        }
    }
}
