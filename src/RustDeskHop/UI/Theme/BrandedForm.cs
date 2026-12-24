using RustDeskHop.Branding;
using RustDeskHop.UI.Controls;

namespace RustDeskHop.UI.Theme
{
    internal abstract class BrandedForm : Form
    {
        #region Constants and Fields
        private readonly Panel _frame = new Panel { Name = "WindowFrame", Dock = DockStyle.Fill };
        private UiScaleState _scaleState = new UiScaleState(100);
        private bool _ownsScaleState = true;
        private UiScaleLayout? _scaleLayout;
        private Dictionary<Control, Font>? _designFonts;
        private SizeF _logicalClientSize;
        private SizeF _minimumLogicalClientSize;
        private bool _applyingScale;
        private bool _sizeOutdated;
        #endregion

        #region Constructors and Destructors
        protected BrandedForm()
        {
            // Keep the 96-DPI design baseline until derived forms have built their controls.
            SuspendLayout();
            Icon = AppBranding.Icon;
            ShowIcon = true;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = AppTheme.body;
            BackColor = AppTheme.Canvas;
            ForeColor = AppTheme.Ink;

            // Keep the actual non-client area. Windows owns caption buttons, hit testing,
            // accessibility, snap layouts, system menus and per-monitor frame sizing.
            Padding = Padding.Empty;
            DoubleBuffered = true;
            _frame.Controls.Add(WindowContent);
            Controls.Add(_frame);
            AppTheme.Changed += OnThemeChanged;
        }
        #endregion

        #region Properties and Indexers
        internal UiScaleState ScaleState => _scaleState;
        protected bool IsApplyingUiScale => _applyingScale;

        // Scaling changed while the display chose the size; the normal size follows later.
        protected bool IsSizeOutdated => _sizeOutdated;

        // Sizes that pass by while switching to or from fullscreen are not chosen by the user.
        protected virtual bool IsChangingWindowMode => false;

        // A maximized, minimized or fullscreen window gets its size from the display.
        private bool ChoosesOwnSize =>
            WindowState == FormWindowState.Normal && FormBorderStyle != FormBorderStyle.None;
        protected Panel WindowContent { get; } = new Panel()
        {
            Name = "WindowContent",
            Dock = DockStyle.Fill
        };
        #endregion

        #region Methods
        internal void UseScaleState(UiScaleState state)
        {
            if (_scaleLayout is not null)
                throw new InvalidOperationException("Choose the shared UI scale before showing the window.");

            if (_ownsScaleState)
                _scaleState.Dispose();
            _scaleState = state;
            _ownsScaleState = false;
        }

        protected override void OnLoad(EventArgs e)
        {
            if (Owner is BrandedForm owner && _scaleLayout is null)
                UseScaleState(owner.ScaleState);
            base.OnLoad(e);
            if (_scaleLayout is not null)
                return;

            float dpi = DeviceDpi / 96F;
            _logicalClientSize = new SizeF(ClientSize.Width / dpi, ClientSize.Height / dpi);
            _minimumLogicalClientSize = _logicalClientSize;
            _scaleLayout = new UiScaleLayout(WindowContent, _designFonts ?? []);
            if (_ownsScaleState)
                _scaleState.SetPercent(UiScaleState.DEFAULT_PERCENT);
            _scaleState.Changed += OnUiScaleChanged;
            ApplyUiScale();
            CenterAfterScaling();
        }

        // Windows Forms centers with the size from before scaling.
        private void CenterAfterScaling()
        {
            if (StartPosition == FormStartPosition.CenterParent && Owner is { Visible: true } owner)
            {
                Rectangle work = Screen.FromControl(owner).WorkingArea;
                int left = owner.Left + (owner.Width - Width) / 2;
                int top = owner.Top + (owner.Height - Height) / 2;
                Location = new Point(Math.Clamp(left, work.Left, Math.Max(work.Left, work.Right - Width)),
                                     Math.Clamp(top, work.Top, Math.Max(work.Top, work.Bottom - Height))
                                    );
            }
            else if (StartPosition == FormStartPosition.CenterScreen)
                CenterToScreen();
        }

        // Fonts must be read before the window lands on a display: there Windows Forms adjusts some of them.
        protected override void CreateHandle()
        {
            if (_designFonts is null)
            {
                Dictionary<Control, Font> fonts = [];
                void Remember(Control control)
                {
                    fonts[control] = control.Font;
                    foreach (Control child in control.Controls)
                    {
                        Remember(child);
                    }
                }

                Remember(WindowContent);
                _designFonts = fonts;
            }
            base.CreateHandle();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_scaleLayout is null || _applyingScale || IsChangingWindowMode || !ChoosesOwnSize)
                return;

            if (_sizeOutdated)
                ApplyUiScale();
            else if (FormBorderStyle == FormBorderStyle.Sizable)
            {
                float factor = UiScale.Factor(this);
                _logicalClientSize = new SizeF(ClientSize.Width / factor, ClientSize.Height / factor);
            }
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            MinimumSize = Size.Empty;
            MaximumSize = Size.Empty;
            base.OnDpiChanged(e);
            ApplyUiScale();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                AppTheme.Changed -= OnThemeChanged;
                _scaleState.Changed -= OnUiScaleChanged;
            }
            base.Dispose(disposing);
            if (disposing && _ownsScaleState)
                _scaleState.Dispose();
        }

        // Windows that grow with their text return the height their content needs, in pixels.
        protected virtual int? MeasureContentHeight() => null;

        private void OnThemeChanged(Palette from, Palette to)
        {
            ThemeColors.Replace(this, from, to);
            ApplyWindowTheme();
        }

        private void OnUiScaleChanged(object? sender, EventArgs e) => ApplyUiScale();

        protected void ApplyUiScale()
        {
            if (_scaleLayout is null || _applyingScale || IsDisposed)
                return;

            int dpi = DeviceDpi;
            ApplyUiScaleOnce(_scaleLayout);
            // A new size can bring the window to another display halfway. Once more is enough: a window
            // between two displays must not keep switching.
            if (!IsDisposed && DeviceDpi != dpi)
                ApplyUiScaleOnce(_scaleLayout);
        }

        private void ApplyUiScaleOnce(UiScaleLayout layout)
        {
            _applyingScale = true;
            Action restoreEditing = layout.PauseEditing();
            SuspendLayout();
            try
            {
                float factor = UiScale.Factor(this);
                _sizeOutdated = !ChoosesOwnSize;
                if (_sizeOutdated)
                {
                    layout.Apply();
                    WindowContent.PerformLayout();
                    return;
                }

                MinimumSize = Size.Empty;
                MaximumSize = Size.Empty;
                ClientSize = new Size((int)Math.Round(_logicalClientSize.Width * factor),
                                      (int)Math.Round(_logicalClientSize.Height * factor)
                                     );
                layout.Apply();
                WindowContent.PerformLayout();
                if (MeasureContentHeight() is int height)
                {
                    ClientSize = new Size(ClientSize.Width, height);
                    _logicalClientSize.Height = _minimumLogicalClientSize.Height = height / factor;
                }
                MinimumSize = SizeFromClientSize(new Size((int)Math.Round(_minimumLogicalClientSize.Width * factor),
                                                          (int)Math.Round(_minimumLogicalClientSize.Height * factor)
                                                         )
                                                );
                MaximumSize = FormBorderStyle == FormBorderStyle.Sizable ? Size.Empty : Size;
            }
            finally
            {
                ResumeLayout(true);
                _applyingScale = false;
                if (!IsDisposed)
                    restoreEditing();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ResumeLayout(true);
            ApplyWindowTheme();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            ApplyWindowTheme(true);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            ApplyWindowTheme(false);
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);

            // A theme/accessibility change must not leave forced caption colours behind.
            if (message.Msg is 0x001A or 0x031A)
            {
                WindowsTheme.Refresh();
                ApplyWindowTheme();
            }
        }

        private void ApplyWindowTheme(bool? active = null)
        {
            if (IsHandleCreated)
                NativeWindowTheme.Apply(Handle, active ?? ActiveForm == this);
        }
        #endregion
    }
}
