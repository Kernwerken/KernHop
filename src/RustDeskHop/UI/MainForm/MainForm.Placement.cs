using RustDeskHop.Settings;

namespace RustDeskHop.UI
{
    internal sealed partial class MainForm
    {
        #region Constants and Fields
        private readonly IWindowPlacementStore? _windowPlacementStore;
        private readonly System.Windows.Forms.Timer _placementTimer = new System.Windows.Forms.Timer { Interval = 500 };
        private bool _rememberPlacement;
        private bool _changingWindowMode;
        private SizeF _normalClientSize;
        private Point _normalLocation;
        private bool _wasMaximized;
        private WindowPlacement? _savedPlacement;
        #endregion

        #region Methods
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            WindowPlacement? placement = _windowPlacementStore?.Load();
            if (placement is not null)
            {
                // Go to the remembered screen first: its scaling decides the size in pixels.
                Point? saved = FindVisiblePosition(placement);
                if (saved is Point start)
                    Location = start;
                Rectangle work = Screen.FromControl(this).WorkingArea;
                Size frame = Size - ClientSize;
                double dpi = DeviceDpi / 96D;
                int maxWidth = Math.Max(1, work.Width - frame.Width);
                int maxHeight = Math.Max(1, work.Height - frame.Height);
                ClientSize = new Size((int)Math.Clamp(placement.ClientWidth * dpi,
                                                      Math.Min(ClientSize.Width, maxWidth), maxWidth),
                                      (int)Math.Clamp(placement.ClientHeight * dpi,
                                                      Math.Min(ClientSize.Height, maxHeight), maxHeight));
                // The previous monitor may be gone; always open completely on a usable screen.
                Location = saved is Point position
                    ? new Point(Math.Clamp(position.X, work.Left, Math.Max(work.Left, work.Right - Width)),
                                Math.Clamp(position.Y, work.Top, Math.Max(work.Top, work.Bottom - Height)))
                    : new Point(work.Left + Math.Max(0, (work.Width - Width) / 2),
                                work.Top + Math.Max(0, (work.Height - Height) / 2));
            }
            CaptureNormalClientSize();
            _normalLocation = Location;
            _wasMaximized = placement?.Maximized == true;
            if (_wasMaximized)
                WindowState = FormWindowState.Maximized;
            _savedPlacement = placement;
            _placementTimer.Tick += (_, _) => PersistWindowPlacement();
            _rememberPlacement = true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (!_rememberPlacement || _fullscreen || _changingWindowMode || IsApplyingUiScale
                || WindowState == FormWindowState.Minimized)
                return;

            _wasMaximized = WindowState == FormWindowState.Maximized;
            if (!_wasMaximized)
                CaptureNormalClientSize();
            _placementTimer.Stop();
            _placementTimer.Start();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            if (!_rememberPlacement || _fullscreen || _changingWindowMode || WindowState == FormWindowState.Minimized)
                return;

            _normalLocation = WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location;
            _placementTimer.Stop();
            _placementTimer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            PersistWindowPlacement();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _placementTimer.Dispose();
                _statusTimer.Dispose();
                _connectCancellation?.Dispose();
            }
            base.Dispose(disposing);
        }

        // The title bar must be within reach on a screen that is connected now.
        private static Point? FindVisiblePosition(WindowPlacement placement)
        {
            if (placement.Left is not int left || placement.Top is not int top)
                return null;

            Rectangle titleBar = new Rectangle(left, top, 200, 24);
            return Screen.AllScreens.Any(screen =>
            {
                Rectangle visible = Rectangle.Intersect(screen.WorkingArea, titleBar);
                return visible.Width >= 100 && visible.Height >= 12;
            }) ? new Point(left, top) : null;
        }

        private void CaptureNormalClientSize()
        {
            float dpi = DeviceDpi / 96F;
            _normalClientSize = new SizeF(ClientSize.Width / dpi, ClientSize.Height / dpi);
        }

        private void PersistWindowPlacement()
        {
            _placementTimer.Stop();
            if (!_rememberPlacement || _windowPlacementStore is null || _changingWindowMode)
                return;

            // Fullscreen and minimized windows retain the last normal size and maximized preference.
            WindowPlacement placement = new WindowPlacement(_normalClientSize.Width,
                                                            _normalClientSize.Height,
                                                            _wasMaximized,
                                                            _normalLocation.X,
                                                            _normalLocation.Y);
            if (placement == _savedPlacement)
                return;
            _windowPlacementStore.Save(placement);
            _savedPlacement = placement;
        }
        #endregion
    }
}
