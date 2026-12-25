using System.Drawing.Drawing2D;

namespace KernHop.UI.Theme
{
    // The gradient of the logo, in the same direction: blue at the bottom left, turquoise at the top right.
    internal static class BrandGradient
    {
        #region Methods
        // For buttons: dark enough for white text on every point.
        internal static Brush Button(RectangleF bounds, float interaction) =>
            Create(bounds,
                   UiMotion.ButtonFill(true, true, interaction),
                   UiMotion.Blend(AppTheme.PrimaryEnd, Color.Black, interaction * .2F)
                  );

        // For lines, icons and markers, which carry no text.
        internal static Brush Accent(RectangleF bounds) => Create(bounds, AppTheme.AccentStart, AppTheme.AccentEnd);

        private static LinearGradientBrush Create(RectangleF bounds, Color start, Color end)
        {
            // One pixel wider, so that edges never fall outside and an empty area stays valid.
            RectangleF area = RectangleF.Inflate(bounds, 1, 1);
            return new LinearGradientBrush(new PointF(area.Left, area.Bottom), new PointF(area.Right, area.Top), start, end)
            {
                WrapMode = WrapMode.TileFlipXY
            };
        }
        #endregion
    }
}
