namespace RustDeskHop.UI.Theme
{
    // Menus lie on top of everything, so in dark mode they get the lightest surface.
    internal sealed class MenuRenderer() : ToolStripProfessionalRenderer(new MenuColors())
    {
        #region Methods
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item is ToolStripMenuItem { Enabled: true } ? AppTheme.Ink : AppTheme.Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = AppTheme.Muted;
            base.OnRenderArrow(e);
        }
        #endregion

        #region Nested Types
        private sealed class MenuColors : ProfessionalColorTable
        {
            #region Properties and Indexers
            public override Color ToolStripDropDownBackground => AppTheme.Menu;
            public override Color ImageMarginGradientBegin => AppTheme.Menu;
            public override Color ImageMarginGradientMiddle => AppTheme.Menu;
            public override Color ImageMarginGradientEnd => AppTheme.Menu;
            public override Color MenuBorder => AppTheme.WindowBorder;
            public override Color MenuItemBorder => AppTheme.Pressed;
            public override Color MenuItemSelected => AppTheme.Pressed;
            public override Color MenuItemSelectedGradientBegin => AppTheme.Pressed;
            public override Color MenuItemSelectedGradientEnd => AppTheme.Pressed;
            public override Color MenuItemPressedGradientBegin => AppTheme.Pressed;
            public override Color MenuItemPressedGradientEnd => AppTheme.Pressed;
            public override Color CheckBackground => AppTheme.Selection;
            public override Color CheckSelectedBackground => AppTheme.Selection;
            public override Color ButtonSelectedBorder => AppTheme.Blue;
            public override Color SeparatorDark => AppTheme.Line;
            public override Color SeparatorLight => AppTheme.Menu;
            #endregion
        }
        #endregion
    }
}
