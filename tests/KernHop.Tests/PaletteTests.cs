using System.Drawing;
using Xunit;

namespace KernHop.Tests
{
    public sealed class PaletteTests
    {
        #region Test Methods
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TextFieldsAndButtonsAreReadableInBothThemes(bool dark)
        {
            Palette palette = dark ? Palette.dark : Palette.light;
            foreach (Color background in new[] { palette.Canvas, palette.Surface, palette.Menu, palette.Selection })
            {
                Assert.True(Contrast(palette.Ink, background) >= 4.5, $"Ink on {background}");
                Assert.True(Contrast(palette.Muted, background) >= 4.5, $"Muted on {background}");
                Assert.True(Contrast(palette.Blue, background) >= 4.5, $"Blue on {background}");
            }
            Assert.True(Contrast(palette.Ink, palette.Chosen) >= 4.5);
            Assert.True(Contrast(palette.Ink, palette.Pressed) >= 4.5);
            Assert.True(Contrast(palette.Blue, palette.Pressed) >= 4.5);
            Assert.True(Contrast(palette.Muted, palette.Badge) >= 4.5);
            Assert.True(Contrast(palette.Danger, palette.Surface) >= 4.5);
            foreach (Color start in new[] { palette.Primary, palette.PrimaryHover, palette.PrimaryPressed })
            {
                for (float step = 0; step <= 1; step += .125F)
                {
                    Color button = UiMotion.Blend(start, palette.PrimaryEnd, step);
                    Assert.True(Contrast(Color.White, button) >= 4.5, $"White on {button}");
                }
            }
            for (float step = 0; step <= 1; step += .125F)
            {
                Color resting = UiMotion.Blend(palette.Primary, palette.PrimaryEnd, step);
                Assert.True(Contrast(resting, palette.Surface) >= 3, $"{resting} on the window");
                Color accent = UiMotion.Blend(palette.AccentStart, palette.AccentEnd, step);
                Assert.True(Contrast(accent, palette.Surface) >= 3, $"{accent} on the window");
                Assert.True(Contrast(accent, palette.Chosen) >= 3, $"{accent} on the chosen network");
            }
            Assert.True(Contrast(palette.FieldBorder, palette.Surface) >= 3);
        }
        #endregion

        #region Methods
        private static double Contrast(Color one, Color other)
        {
            double a = Luminance(one);
            double b = Luminance(other);
            return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
        }

        private static double Luminance(Color color)
        {
            static double Linear(byte channel)
            {
                double value = channel / 255D;
                return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
            }

            return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B);
        }
        #endregion
    }
}
