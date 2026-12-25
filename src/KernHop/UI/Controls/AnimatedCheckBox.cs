using System.Drawing.Drawing2D;
using KernHop.UI.Theme;

namespace KernHop.UI.Controls
{
    internal sealed class AnimatedCheckBox : CheckBox
    {
        #region Constants and Fields
        private readonly InteractionMotion _motion;
        #endregion

        #region Constructors and Destructors
        internal AnimatedCheckBox()
        {
            _motion = new InteractionMotion(this);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }
        #endregion

        #region Methods
        protected override void OnPaint(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast)
            {
                base.OnPaint(e);
                return;
            }
            e.Graphics.Clear(UiMotion.Blend(BackColor, AppTheme.Selection, _motion.Value));
            float scale = UiScale.Factor(this);
            Size glyph = new Size(UiScale.Pixels(this, 16), UiScale.Pixels(this, 16));
            RectangleF box = new RectangleF(scale / 2, (Height - glyph.Height) / 2F, glyph.Width - scale,
                                            glyph.Height - scale);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath shape = AppTheme.Round(box, 3 * scale))
            using (Brush fill = Checked && Enabled
                       ? BrandGradient.Button(box, 0) : new SolidBrush(Checked ? AppTheme.Muted : BackColor))
            using (Pen border = Checked ? new Pen(fill, scale) : new Pen(AppTheme.FieldBorder, scale))
            {
                e.Graphics.FillPath(fill, shape);
                e.Graphics.DrawPath(border, shape);
            }
            if (Checked)
                GlyphPainter.Draw(e.Graphics, UiGlyph.CHECK, RectangleF.Inflate(box, -scale, -scale), Color.White);
            Rectangle text = new Rectangle(glyph.Width + UiScale.Pixels(this, 5),
                                           0,
                                           Math.Max(1, Width - glyph.Width - UiScale.Pixels(this, 5)),
                                           Height
                                          );
            TextRenderer.DrawText(e.Graphics,
                                  Text,
                                  Font,
                                  text,
                                  Enabled ? ForeColor : AppTheme.Muted,
                                  TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
                                 );
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, text);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
            return new Size(text.Width + UiScale.Pixels(this, 25),
                            Math.Max(text.Height, UiScale.Pixels(this, 20)));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _motion.Dispose();
            base.Dispose(disposing);
        }
        #endregion
    }
}