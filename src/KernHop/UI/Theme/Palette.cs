namespace KernHop.UI.Theme
{
    // Colours by role. Dark surfaces get lighter as they lie closer to the user, because shadows do not show there.
    internal sealed record Palette
    {
        #region Constants and Fields
        internal static readonly Palette light = new Palette
        {
            Canvas = Color.FromArgb(245, 249, 252),
            Surface = Color.White,
            Menu = Color.White,
            Ink = Color.FromArgb(21, 27, 38),
            Muted = Color.FromArgb(91, 105, 125),
            Line = Color.FromArgb(224, 229, 236),
            WindowBorder = Color.FromArgb(199, 208, 220),
            FieldBorder = Color.FromArgb(128, 138, 153),
            Blue = Color.FromArgb(0, 92, 224),
            Primary = Color.FromArgb(0, 98, 245),
            PrimaryEnd = Color.FromArgb(0, 123, 192),
            PrimaryHover = Color.FromArgb(0, 86, 218),
            PrimaryPressed = Color.FromArgb(0, 76, 184),
            AccentStart = Color.FromArgb(0, 113, 255),
            AccentEnd = Color.FromArgb(0, 145, 205),
            Selection = Color.FromArgb(236, 247, 254),
            Pressed = Color.FromArgb(212, 236, 252),
            Chosen = Color.FromArgb(224, 242, 253),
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
            Blue = Color.FromArgb(92, 190, 255),
            Primary = Color.FromArgb(0, 98, 245),
            PrimaryEnd = Color.FromArgb(0, 123, 192),
            PrimaryHover = Color.FromArgb(0, 86, 218),
            PrimaryPressed = Color.FromArgb(0, 76, 184),
            AccentStart = Color.FromArgb(77, 163, 255),
            AccentEnd = Color.FromArgb(63, 224, 245),
            Selection = Color.FromArgb(38, 52, 64),
            Pressed = Color.FromArgb(42, 70, 92),
            Chosen = Color.FromArgb(30, 56, 78),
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
        internal required Color PrimaryEnd { get; init; }
        internal required Color PrimaryHover { get; init; }
        internal required Color PrimaryPressed { get; init; }
        internal required Color AccentStart { get; init; }
        internal required Color AccentEnd { get; init; }
        internal required Color Selection { get; init; }
        internal required Color Pressed { get; init; }
        internal required Color Chosen { get; init; }
        internal required Color Badge { get; init; }
        internal required Color Danger { get; init; }
        #endregion
    }
}
