using System.Drawing.Drawing2D;

namespace KernHop.UI.Theme
{
    internal static class AppTheme
    {
        #region Constants and Fields
        internal static readonly Font body = new Font("Segoe UI", 10.5F);
        internal static readonly Font heading = new Font("Segoe UI Semibold", 20F, FontStyle.Bold);
        internal static readonly Font strong = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
        internal static readonly Font menuHeading = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
        internal static readonly Font small = new Font("Segoe UI", 9.5F);
        private static Palette _palette = Palette.light;
        #endregion

        #region Delegates and Events
        internal static event Action<Palette, Palette>? Changed;
        #endregion

        #region Properties and Indexers
        internal static bool IsDark => ReferenceEquals(_palette, Palette.dark);
        internal static Color Canvas => _palette.Canvas;
        internal static Color Surface => _palette.Surface;
        internal static Color Menu => _palette.Menu;
        internal static Color Ink => _palette.Ink;
        internal static Color Muted => _palette.Muted;
        internal static Color Line => _palette.Line;
        internal static Color WindowBorder => _palette.WindowBorder;
        internal static Color FieldBorder => _palette.FieldBorder;
        internal static Color Blue => _palette.Blue;
        internal static Color Primary => _palette.Primary;
        internal static Color PrimaryEnd => _palette.PrimaryEnd;
        internal static Color PrimaryHover => _palette.PrimaryHover;
        internal static Color PrimaryPressed => _palette.PrimaryPressed;
        internal static Color AccentStart => _palette.AccentStart;
        internal static Color AccentEnd => _palette.AccentEnd;
        internal static Color Selection => _palette.Selection;
        internal static Color Pressed => _palette.Pressed;
        internal static Color Chosen => _palette.Chosen;
        internal static Color Badge => _palette.Badge;
        internal static Color Danger => _palette.Danger;
        #endregion

        #region Methods
        internal static void Use(bool dark)
        {
            Palette previous = _palette;
            Palette next = dark ? Palette.dark : Palette.light;
            if (ReferenceEquals(previous, next))
                return;

            _palette = next;
            Changed?.Invoke(previous, next);
        }

        internal static GraphicsPath Round(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 0)
                return path;

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static Label Label(string text, Font? font = null, Color? color = null) => new Label()
        {
            Text = text,
            Font = font ?? body,
            ForeColor = color ?? Ink,
            AutoSize = true,
            BackColor = Color.Transparent,
            Margin = Padding.Empty,
        };

        internal static void StyleEditor(Control control)
        {
            control.Font = body;
            control.Margin = new Padding(0, 5, 0, 12);
            control.AccessibleName ??= control.Name;
            if (control is TextBox box)
                box.BorderStyle = BorderStyle.FixedSingle;
            if (control is ComboBox combo)
                combo.FlatStyle = FlatStyle.Flat;
        }
        #endregion
    }
}