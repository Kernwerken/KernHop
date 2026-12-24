using RustDeskHop.Models;
using RustDeskHop.Connections;
using RustDeskHop.Settings;
using RustDeskHop.UI.Controls;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI
{
    internal sealed partial class MainForm : BrandedForm, IConnectionHost
    {
        #region Constants and Fields
        private AppSettings _settings = null!;
        private string? _settingsWarning;
        private bool _connecting;
        private readonly ISettingsStore _settingsStore;
        private readonly IConnectionWorkflow _connections;
        private readonly IConnectionInteraction _connectionInteraction;
        private readonly Func<IWin32Window, IConnectionInteraction> _createInteraction;
        private readonly ContentTransition _listTransition;
        private List<TargetDefinition> _shownTargets = [];
        #endregion

        #region Constructors and Destructors
        internal MainForm(ISettingsStore settingsStore,
                          IConnectionWorkflow connections,
                          Func<IWin32Window, IConnectionInteraction> createInteraction,
                          AppSettings? initialSettings = null,
                          IWindowPlacementStore? windowPlacementStore = null)
        {
            _windowPlacementStore = windowPlacementStore;
            _settingsStore = settingsStore;
            _connections = connections;
            _createInteraction = createInteraction;
            _connectionInteraction = createInteraction(this);
            _settings = initialSettings!;
            Text = "RustDeskHop";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(740, 320);
            ClientSize = new Size(900, 300);
            _searchField = new InputSurface(_search, UiGlyph.SEARCH) { Name = "SearchField", TabIndex = 1 };
            BuildUi();
            _listTransition = new ContentTransition(_targetsGrid);
            Load += (_, _) =>
            {
                _settings ??= settingsStore.Load(out _settingsWarning);
                RefreshTargets();
            };
            Shown += (_, _) =>
            {
                if (_settingsWarning is not null)
                {
                    PromptDialog.Tell(this, "Saved settings need attention", _settingsWarning);
                }
            };
        }
        #endregion

        #region Methods
        private void RefreshTargets(bool animate = true)
        {
            if (animate)
                _listTransition.Begin();
            else
                _listTransition.Cancel();
            UpdateSearchVisibility();
            _shownTargets = _settings.Targets.Where(MatchesSearch).ToList();
            _targetsGrid.DataSource = _shownTargets.Select(target => new ComputerRow(target.Name,
                                                          target.RustDeskId,
                                                          _settings.Profiles
                                                              .FirstOrDefault(p => p.Id == target.ProfileId)
                                                              ?.Name
                                                          ?? "Missing network"
                                                         )
                               )
                .ToList();
            foreach (DataGridViewRow row in _targetsGrid.Rows)
            {
                TargetDefinition target = _shownTargets[row.Index];
                row.Tag = (target.ProfileId, target.RustDeskId);
            }
            _emptyState.Text = _settings.Targets.Count == 0
                ? "No computers yet\nAdd one in Manage computers & networks."
                : $"No computer matches “{_search.Text.Trim()}”.\nPress Esc to show all computers.";
            _emptyState.Visible = _shownTargets.Count == 0;
            _targetsGrid.Visible = _shownTargets.Count > 0;
            WindowContent.PerformLayout();
            if (animate)
                _listTransition.End(true);
        }

        private Task ConnectRowAsync(int index) =>
            index >= 0 && index < _shownTargets.Count ? ConnectAsync(_shownTargets[index]) : Task.CompletedTask;

        internal IReadOnlyList<TrayComputer> ListForTray() => _settings.Targets
            .Select(target => new TrayComputer(target.Name,
                                               _settings.Profiles.FirstOrDefault(p => p.Id == target.ProfileId)?.Name
                                               ?? "Missing network",
                                               () => _ = ConnectAsync(target)
                                              )
                   )
            .ToList();

        internal async Task ConnectAsync(TargetDefinition target)
        {
            // An open editor or question is finished first, also when the request comes from the tray menu.
            if (_connecting || OwnedForms.Any(form => form.Modal))
                return;

            _connecting = true;
            _targetsGrid.SetOpeningRow(_shownTargets.IndexOf(target));
            _profilesButton.Enabled = false;
            _searchField.Enabled = false;
            CancellationToken cancellation = BeginStatus();
            ConnectionOutcome outcome = ConnectionOutcome.FAILED;
            try
            {
                outcome = await _connections.ConnectAsync(target, _settings, _connectionInteraction, cancellation);
            }
            finally
            {
                _connecting = false;
                _targetsGrid.SetOpeningRow(null);
                _profilesButton.Enabled = true;
                _searchField.Enabled = true;
                EndStatus(outcome);
            }
        }

        private void ManageProfiles()
        {
            using ProfilesForm dialog = new ProfilesForm(_settings.Profiles, _settings.Targets,
                                                         TestComputerAsync, SaveSettings);
            dialog.ShowDialog(this);
        }

        private Task<ConnectionOutcome> TestComputerAsync(IWin32Window owner,
                                                          TargetDefinition target,
                                                          ServerProfile profile)
        {
            // Test an isolated snapshot, including unsaved inputs, without saving it.
            AppSettings preview = new AppSettings
            {
                Profiles = [.._settings.Profiles.Where(p => p.Id != profile.Id), profile],
                Targets = [target]
            };
            return _connections.ConnectAsync(target,
                                             preview,
                                             _createInteraction(owner),
                                             (owner as ProfilesForm)?.TestCancellation ?? CancellationToken.None
                                            );
        }

        private bool SaveSettings(IWin32Window owner, AppSettings updated)
        {
            try
            {
                _settingsStore.Save(updated);
                _settings = updated;
                RefreshTargets();
                return true;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                PromptDialog.Tell(owner,
                                  "Settings not saved",
                                  $"Your changes could not be saved. The previous settings were kept.\n\n{ex.Message}"
                                 );
                return false;
            }
        }
        #endregion
    }
}
