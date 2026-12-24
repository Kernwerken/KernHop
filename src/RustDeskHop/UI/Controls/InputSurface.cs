using System.ComponentModel;
using System.Drawing.Drawing2D;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI.Controls
{
    // An input with a visible border and, when something is wrong, the message right below it.
    internal sealed class InputSurface : Panel
    {
        #region Constants and Fields
        private const TextFormatFlags ERROR_FORMAT = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        private readonly Control _editor;
        private readonly InteractionMotion _motion;
        private string _error = "";
        #endregion

        #region Constructors and Destructors
        public InputSurface(Control editor, UiGlyph glyph = UiGlyph.NONE)
        {
            _editor = editor;
            Glyph = glyph;
            _motion = new InteractionMotion(this, editor);
            AutoSize = true;
            Height = UiMetrics.BUTTON_HEIGHT;
            MinimumSize = new Size(100, UiMetrics.BUTTON_HEIGHT);
            BackColor = AppTheme.Surface;
            Margin = new Padding(0, 0, 0, UiMetrics.GAP);
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            if (editor is TextBox box)
                box.BorderStyle = BorderStyle.None;
            if (editor is UpDownBase number)
                number.BorderStyle = BorderStyle.None;
            editor.BackColor = AppTheme.Surface;
            editor.ForeColor = AppTheme.Ink;
            Controls.Add(editor);
            editor.GotFocus += (_, _) => Invalidate();
            editor.LostFocus += (_, _) => Invalidate();
        }
        #endregion

        #region Properties and Indexers
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal string Error
        {
            get => _error;
            set
            {
                if (_error == value)
                    return;

                _error = value;
                _editor.AccessibleDescription = value;
                Size = GetPreferredSize(Size);
                Parent?.PerformLayout();
                PerformLayout();
                Invalidate();
            }
        }

        internal Control Editor => _editor;
        private UiGlyph Glyph { get; }
        private int FieldHeight => UiScale.Pixels(this, UiMetrics.BUTTON_HEIGHT);
        private int ErrorGap => UiScale.Pixels(this, 3);
        private Font ErrorFont => UiScale.FontFor(this, AppTheme.small);
        #endregion

        #region Methods
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _motion.Dispose();
            base.Dispose(disposing);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int height = FieldHeight;
            if (_error.Length > 0)
            {
                Size available = new Size(Math.Max(UiScale.Pixels(this, 100), Width), int.MaxValue);
                height += ErrorGap + TextRenderer.MeasureText(_error, ErrorFont, available, ERROR_FORMAT).Height;
            }
            return new Size(UiScale.Pixels(this, 100), height);
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (_editor is null)
                return;

            int padding = (int)(12 * UiScale.Factor(this));
            int left = Glyph == UiGlyph.NONE ? padding : UiScale.Pixels(this, 36);
            _editor.SetBounds(left,
                              Math.Max(0, (Math.Min(Height, FieldHeight) - _editor.PreferredSize.Height) / 2),
                              Math.Max(1, Width - left - padding),
                              _editor.PreferredSize.Height
                             );
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            float scale = UiScale.Factor(this);
            int height = _error.Length > 0 ? FieldHeight : Height;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using GraphicsPath shape =
                AppTheme.Round(new RectangleF(.75F, .75F, Width - 1.5F, height - 1.5F), 7 * scale);
            Color resting = _error.Length > 0 ? AppTheme.Danger : AppTheme.FieldBorder;
            using Pen pen = new Pen(UiMotion.Blend(resting, AppTheme.Blue, ContainsFocus ? 1 : _motion.Value), scale);
            e.Graphics.DrawPath(pen, shape);
            if (Glyph != UiGlyph.NONE)
            {
                float size = 16 * scale;
                GlyphPainter.Draw(e.Graphics,
                                  Glyph,
                                  new RectangleF(12 * scale, (height - size) / 2, size, size),
                                  AppTheme.Muted
                                 );
            }
            if (_error.Length > 0)
            {
                int top = height + ErrorGap;
                TextRenderer.DrawText(e.Graphics,
                                      _error,
                                      ErrorFont,
                                      new Rectangle(0, top, Width, Math.Max(1, Height - top)),
                                      AppTheme.Danger,
                                      ERROR_FORMAT
                                     );
            }
        }
        #endregion
    }
}
