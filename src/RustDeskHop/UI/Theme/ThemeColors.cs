namespace RustDeskHop.UI.Theme
{
    // Moves an open window to the other palette. Painted controls read the palette themselves;
    // only the colours that controls store need replacing.
    internal static class ThemeColors
    {
        #region Methods
        internal static void Replace(Control root, Palette from, Palette to)
        {
            Color Map(Color color)
            {
                if (color.ToArgb() == from.Surface.ToArgb())
                    return to.Surface;
                if (color.ToArgb() == from.Canvas.ToArgb())
                    return to.Canvas;
                if (color.ToArgb() == from.Line.ToArgb())
                    return to.Line;
                if (color.ToArgb() == from.Ink.ToArgb())
                    return to.Ink;
                if (color.ToArgb() == from.Muted.ToArgb())
                    return to.Muted;
                if (color.ToArgb() == from.Blue.ToArgb())
                    return to.Blue;
                return color.ToArgb() == from.Danger.ToArgb() ? to.Danger : color;
            }

            DataGridViewCellStyle MapStyle(DataGridViewCellStyle original)
            {
                DataGridViewCellStyle style = new DataGridViewCellStyle(original);
                style.BackColor = style.BackColor.IsEmpty ? style.BackColor : Map(style.BackColor);
                style.ForeColor = style.ForeColor.IsEmpty ? style.ForeColor : Map(style.ForeColor);
                style.SelectionBackColor =
                    style.SelectionBackColor.IsEmpty ? style.SelectionBackColor : Map(style.SelectionBackColor);
                style.SelectionForeColor =
                    style.SelectionForeColor.IsEmpty ? style.SelectionForeColor : Map(style.SelectionForeColor);
                return style;
            }

            void Visit(Control control)
            {
                if (control.BackColor.A == byte.MaxValue)
                    control.BackColor = Map(control.BackColor);
                control.ForeColor = Map(control.ForeColor);
                if (control is DataGridView grid)
                {
                    grid.BackgroundColor = Map(grid.BackgroundColor);
                    grid.GridColor = Map(grid.GridColor);
                    grid.DefaultCellStyle = MapStyle(grid.DefaultCellStyle);
                    grid.ColumnHeadersDefaultCellStyle = MapStyle(grid.ColumnHeadersDefaultCellStyle);
                }
                foreach (Control child in control.Controls)
                {
                    Visit(child);
                }
                NativeWindowTheme.ApplyToControl(control);
            }

            Visit(root);
            root.Invalidate(true);
        }
        #endregion
    }
}
