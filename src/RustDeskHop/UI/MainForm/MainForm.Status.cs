using System.ComponentModel;
using RustDeskHop.Connections;
using RustDeskHop.Models;
using RustDeskHop.UI.Controls;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI
{
    // The line at the bottom: what a connection is waiting for, how it ended, or that a new version exists.
    internal sealed partial class MainForm
    {
        #region Constants and Fields
        private const int STATUS_DELAY = 300;
        private const int RESULT_DURATION = 5000;
        private readonly Label _statusLabel = AppTheme.Label("", AppTheme.small, AppTheme.Ink);
        private readonly ModernButton _cancelButton = new ModernButton
        {
            Name = "CancelConnecting", Text = "Cancel", Visible = false, TabIndex = 2
        };
        private readonly ModernButton _updateButton = new ModernButton
        {
            Name = "NewVersion", Glyph = UiGlyph.DOWNLOAD, Quiet = true, Accent = true, Visible = false, TabIndex = 2
        };
        private readonly System.Windows.Forms.Timer _statusTimer = new System.Windows.Forms.Timer();
        private CancellationTokenSource? _connectCancellation;
        private string _status = "";
        private string? _newVersion;
        private bool _statusShown;
        private bool _cancelShown;
        #endregion

        #region Delegates and Events
        // Raised when a hidden or minimized window has something the user must see.
        internal event EventHandler? AttentionNeeded;
        internal event Action<string>? DownloadRequested;
        #endregion

        #region Methods
        public void ShowStatus(string status)
        {
            _status = status;
            if (_statusShown)
                UpdateStatus();
        }

        public void PrepareDialog()
        {
            if (!Visible || WindowState == FormWindowState.Minimized)
                AttentionNeeded?.Invoke(this, EventArgs.Empty);
        }

        public void StopAskingAboutRoute(string profileId)
        {
            AppSettings updated = new AppSettings
            {
                Profiles = _settings.Profiles.Select(profile => profile.Clone()).ToList(),
                Targets = _settings.Targets
            };
            if (updated.Profiles.FirstOrDefault(profile => profile.Id == profileId) is not ServerProfile found)
                return;

            found.AskBeforeRouting = false;
            try
            {
                _settingsStore.Save(updated);
                _settings = updated;
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                // The connection goes on. The question simply returns next time.
            }
        }

        internal void ShowNewVersion(string? version)
        {
            _newVersion = version;
            _updateButton.Text = version is null ? "" : $"Get version {version}";
            UpdateStatus();
        }

        private void ConnectStatus()
        {
            _statusLabel.Name = "ConnectionStatus";
            _statusLabel.AutoSize = false;
            _statusLabel.AutoEllipsis = true;
            _statusLabel.UseMnemonic = false;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.Visible = false;
            _statusLabel.LiveSetting = System.Windows.Forms.Automation.AutomationLiveSetting.Polite;
            _cancelButton.Click += (_, _) => CancelConnecting();
            _updateButton.Click += (_, _) => OpenDownload();
            _statusTimer.Tick += (_, _) =>
            {
                _statusTimer.Stop();
                if (_connecting)
                {
                    _statusShown = _cancelShown = true;
                    PrepareDialog();
                }
                else
                    _statusShown = false;
                UpdateStatus();
            };
        }

        private void OpenDownload()
        {
            if (_newVersion is null)
                return;

            try
            {
                DownloadRequested?.Invoke(_newVersion);
            }
            catch (Win32Exception)
            {
                PromptDialog.Tell(this,
                                  "The download page could not be opened",
                                  "Windows found no browser for it. Open this address yourself:\n\n" +
                                  "https://github.com/Kernwerken/RustDeskHop/releases"
                                 );
            }
        }

        private CancellationToken BeginStatus()
        {
            _connectCancellation?.Dispose();
            _connectCancellation = new CancellationTokenSource();
            _status = "";
            _statusShown = false;
            UpdateStatus();
            // Most connections start at once. Only a real wait is worth a message.
            _statusTimer.Interval = STATUS_DELAY;
            _statusTimer.Start();
            return _connectCancellation.Token;
        }

        private void EndStatus(ConnectionOutcome outcome)
        {
            _statusTimer.Stop();
            _cancelShown = false;
            _statusShown = _status.Length > 0 && outcome is ConnectionOutcome.STARTED or ConnectionOutcome.CANCELLED;
            UpdateStatus();
            if (!_statusShown)
                return;

            _statusTimer.Interval = RESULT_DURATION;
            _statusTimer.Start();
        }

        private bool CancelConnecting()
        {
            if (!_connecting || !_cancelShown || _connectCancellation is null)
                return false;

            _connectCancellation.Cancel();
            return true;
        }

        private void UpdateStatus()
        {
            if (IsDisposed)
                return;

            bool changed = _statusLabel.Text != _status;
            _statusLabel.Text = _status;
            _statusLabel.Visible = _statusShown;
            _cancelButton.Visible = _cancelShown;
            _updateButton.Visible = _newVersion is not null && !_statusShown;
            WindowContent.PerformLayout();
            if (changed && _statusShown)
                _statusLabel.AccessibilityObject.RaiseLiveRegionChanged();
        }
        #endregion
    }
}
