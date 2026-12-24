namespace RustDeskHop.UI.Theme
{
    // Colours by role. Dark surfaces get lighter as they lie closer to the user, because shadows do not show there.
    internal sealed record Palette
    {
        #region Constants and Fields
        internal static readonly Palette light = new Palette
        {
            Canvas = Color.FromArgb(246, 248, 251),
            Surface = Color.White,
            Menu = Color.White,
            Ink = Color.FromArgb(21, 27, 38),
            Muted = Color.FromArgb(91, 105, 125),
            Line = Color.FromArgb(224, 229, 236),
            WindowBorder = Color.FromArgb(199, 208, 220),
            FieldBorder = Color.FromArgb(128, 138, 153),
            Blue = Color.FromArgb(0, 95, 225),
            Primary = Color.FromArgb(0, 95, 225),
            PrimaryHover = Color.FromArgb(0, 82, 200),
            PrimaryPressed = Color.FromArgb(0, 70, 175),
            Selection = Color.FromArgb(239, 245, 253),
            Pressed = Color.FromArgb(219, 234, 253),
            Chosen = Color.FromArgb(230, 239, 253),
            Badge = Color.FromArgb(240, 242, 246),
            Danger = Color.FromArgb(180, 35, 40)
        };

        internal static readonly Palette dark = new Palette
        {
            Canvas = Color.FromArgb(20, 20, 22),
            Surface = Color.FromArgb(35, 35, 39),
            Menu = Color.FromArgb(50, 50, 56),
            Ink = Color.FromArgb(242, 243, 245),
            Muted = Color.FromArgb(174, 181, 192),
            Line = Color.FromArgb(66, 66, 70),
            WindowBorder = Color.FromArgb(84, 84, 92),
            FieldBorder = Color.FromArgb(140, 145, 155),
            Blue = Color.FromArgb(132, 182, 255),
            Primary = Color.FromArgb(30, 104, 230),
            PrimaryHover = Color.FromArgb(20, 90, 212),
            PrimaryPressed = Color.FromArgb(0, 77, 196),
            Selection = Color.FromArgb(44, 52, 68),
            Pressed = Color.FromArgb(56, 70, 98),
            Chosen = Color.FromArgb(40, 54, 84),
            Badge = Color.FromArgb(50, 50, 56),
            Danger = Color.FromArgb(255, 150, 145)
        };
        #endregion

        #region Properties and Indexers
        internal required Color Canvas { get; init; }
        internal required Color Surface { get; init; }
        internal required Color Menu { get; init; }
        internal required Color Ink { get; init; }
        internal required Color Muted { get; init; }
        internal required Color Line { get; init; }
        internal required Color WindowBorder { get; init; }
        internal required Color FieldBorder { get; init; }
        internal required Color Blue { get; init; }
        internal required Color Primary { get; init; }
        internal required Color PrimaryHover { get; init; }
        internal required Color PrimaryPressed { get; init; }
        internal required Color Selection { get; init; }
        internal required Color Pressed { get; init; }
        internal required Color Chosen { get; init; }
        internal required Color Badge { get; init; }
        internal required Color Danger { get; init; }
        #endregion
    }
}
