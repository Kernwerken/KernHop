using Microsoft.VisualBasic.ApplicationServices;
using RustDeskHop.UI;
using RustDeskHop.Updates;

namespace RustDeskHop
{
    // Use the WinForms framework's per-user single-instance activation/IPC. The
    // elevated public-profile command is handled before this host in Program.Main.
    internal sealed class RustDeskHopApplication : WindowsFormsApplicationBase
    {
        #region Constants and Fields
        // The first look waits until the window is there; afterwards the checker itself keeps to once a day.
        private const int FIRST_UPDATE_CHECK = 3000;
        private const int NEXT_UPDATE_CHECK = 60 * 60 * 1000;
        private TrayController? _tray;
        private readonly Func<MainForm> _createMainForm;
        private readonly UpdateChecker _updates;
        private readonly Action<string> _openDownload;
        private readonly System.Windows.Forms.Timer _updateTimer =
            new System.Windows.Forms.Timer { Interval = FIRST_UPDATE_CHECK };
        #endregion

        #region Constructors and Destructors
        internal RustDeskHopApplication(Func<MainForm> createMainForm,
                                        UpdateChecker updates,
                                        Action<string> openDownload)
        {
            _updates = updates;
            _openDownload = openDownload;
            _createMainForm = createMainForm;
            IsSingleInstance = true;
            EnableVisualStyles = true;
            HighDpiMode = Application.HighDpiMode;
            ShutdownStyle = ShutdownMode.AfterMainFormCloses;
        }
        #endregion

        #region Methods
        protected override void OnCreateMainForm()
        {
            MainForm window = _createMainForm();
            MainForm = window;
            _tray = new TrayController(window,
                                       computers: window.ListForTray,
                                       updates: new TrayUpdates(_updates.CurrentVersion,
                                                                () => _updates.Enabled,
                                                                enabled => _ = ChangeUpdateChecksAsync(window, enabled)
                                                               )
                                      );
            window.AttentionNeeded += (_, _) => _tray.OpenWindow();
            window.DownloadRequested += _openDownload;
            _updateTimer.Tick += async (_, _) =>
            {
                _updateTimer.Interval = NEXT_UPDATE_CHECK;
                await ShowNewVersionAsync(window);
            };
            _updateTimer.Start();
        }

        private async Task ChangeUpdateChecksAsync(MainForm window, bool enabled)
        {
            _updates.Enabled = enabled;
            await ShowNewVersionAsync(window);
        }

        private async Task ShowNewVersionAsync(MainForm window)
        {
            string? version = await _updates.FindNewerAsync();
            if (!window.IsDisposed)
                window.ShowNewVersion(version);
        }

        protected override void OnStartupNextInstance(StartupNextInstanceEventArgs eventArgs)
        {
            // Activate also restores hidden windows and gives any modal editor focus.
            eventArgs.BringToForeground = false;
            base.OnStartupNextInstance(eventArgs);
            _tray?.OpenWindow();
        }

        protected override void OnShutdown()
        {
            _updateTimer.Dispose();
            _tray?.Dispose();
            base.OnShutdown();
        }
        #endregion
    }
}