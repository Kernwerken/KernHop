using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI.Controls
{
    internal static class EditorLayout
    {
        #region Methods
        internal static InputSurface AddRow(TableLayoutPanel layout, int row, string label, Control control)
        {
            AppTheme.StyleEditor(control);
            control.AccessibleName = label;
            layout.Controls.Add(new Label
                                {
                                    // Stays level with the field when a message appears below it.
                                    Text = label, Height = UiMetrics.BUTTON_HEIGHT,
                                    TextAlign = ContentAlignment.MiddleLeft,
                                    Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right,
                                    Margin = new Padding(0, 0, UiMetrics.INSET, UiMetrics.GAP),
                                    ForeColor = AppTheme.Muted
                                },
                                0,
                                row
                               );
            InputSurface surface = new InputSurface(control) { Dock = DockStyle.Fill };
            layout.Controls.Add(surface, 1, row);
            return surface;
        }
        #endregion
    }
}