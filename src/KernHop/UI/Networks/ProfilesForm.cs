using KernHop.Models;
using KernHop.UI.Controls;
using KernHop.UI.Theme;
using KernHop.Connections;

namespace KernHop.UI
{
    internal sealed partial class ProfilesForm : BrandedForm, IConnectionHost
    {
        #region Constants and Fields
        private readonly HoverListBox _profileList = new HoverListBox();
        private readonly TextBox _nameBox = new TextBox { PlaceholderText = "For example Home" };
        private readonly TextBox _addressBox = new TextBox { PlaceholderText = "server.example.com, or public" };
        private readonly TextBox _keyBox = new TextBox { PlaceholderText = "Only for a server of your own" };
        private readonly CheckBox _privateNetworkBox = new AnimatedCheckBox()
        {
            Text = "Requires Tailscale/private network",
            AutoSize = true
        };
        private readonly CheckBox _askRouteBox = new AnimatedCheckBox()
        {
            Name = "AskBeforeRouting",
            Text = "Ask before connecting when RustDesk is set to another network",
            AutoSize = true
        };
        private readonly TextBox _probeHostBox = new TextBox { PlaceholderText = "Same as the server address" };
        private readonly NumericUpDown _probePortBox = new NumericUpDown()
        {
            Minimum = 1,
            Maximum = 65535,
            Value = 21116
        };
        private readonly List<ServerProfile> _profiles;
        private readonly NetworkComputersEditor _computers;
        private readonly Func<IWin32Window, TargetDefinition, ServerProfile, Task<ConnectionOutcome>>? _testConnection;
        private readonly Func<IWin32Window, AppSettings, bool>? _saveSettings;
        private readonly HashSet<string> _newProfileIds = [];
        private readonly HashSet<string> _missingProfileIds = [];
        private readonly InputSurface _nameField;
        private readonly InputSurface _addressField;
        private readonly InputSurface _probeHostField;
        private readonly ModernButton _saveButton;
        private readonly ToolTip _nameTip = new ToolTip();
        private CancellationTokenSource? _testCancellation;
        private bool _testing;
        private int _selectedIndex = -1;
        private SectionTabs _sections = null!;
        private readonly ContentTransition _networkTransition;
        private readonly ContentTransition _networkListTransition;
        private readonly Dictionary<string, NetworkEditorDraft> _drafts = new Dictionary<string, NetworkEditorDraft>();
        private NetworkEditorDraft? _activeDraft;
        private bool _rebindingProfiles;
        #endregion

        #region Constructors and Destructors
        public ProfilesForm(IEnumerable<ServerProfile> source,
                            IEnumerable<TargetDefinition>? targets = null,
                            Func<IWin32Window, TargetDefinition, ServerProfile, Task<ConnectionOutcome>>?
                                testConnection = null,
                            Func<IWin32Window, AppSettings, bool>? saveSettings = null)
        {
            _testConnection = testConnection;
            _saveSettings = saveSettings;
            _networkListTransition = new ContentTransition(_profileList);
            _computers = new NetworkComputersEditor(testConnection is null ? null : TestComputerAsync);
            _profiles = source.Select(profile => profile.Clone()).ToList();
            Targets = (targets ?? []).Select(target => target.Clone()).ToList();
            AddMissingNetworks();
            Text = "Manage computers & networks";
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(780, 330);
            ClientSize = new Size(900, 500);
            WindowContent.BackColor = AppTheme.Surface;
            SurfacePanel surface = new SurfacePanel
            {
                Padding = Padding.Empty,
                Outlined = false
            };
            TableLayoutPanel split = new TableLayoutPanel
            {
                Name = "NetworkPanes",
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = AppTheme.Line
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Panel sidebar = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 1, 0),
                BackColor = AppTheme.Canvas,
                Padding = new Padding(8, UiMetrics.PAGE_INSET, 8, UiMetrics.PAGE_INSET)
            };
            Panel detailArea = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                BackColor = AppTheme.Surface,
                Padding = new Padding(UiMetrics.PAGE_INSET)
            };
            split.Controls.Add(sidebar, 0, 0);
            split.Controls.Add(detailArea, 1, 0);
            _profileList.Dock = DockStyle.Fill;
            _profileList.Name = "Networks";
            _profileList.AccessibleName = "Saved networks";
            _profileList.BorderStyle = BorderStyle.None;
            _profileList.BackColor = AppTheme.Canvas;
            _profileList.IntegralHeight = false;
            _profileList.DrawMode = DrawMode.OwnerDrawFixed;
            _profileList.ItemHeight = UiMetrics.ROW_HEIGHT;
            _profileList.DrawItem += (_, e) =>
            {
                if (e.Index < 0)
                    return;

                bool selected = (e.State & DrawItemState.Selected) != 0;
                using SolidBrush background = new SolidBrush(UiMotion.Blend(AppTheme.Canvas,
                                                                           AppTheme.Selection,
                                                                           _profileList.HoverAmount(e.Index)
                                                                          )
                                                            );
                e.Graphics.FillRectangle(background, e.Bounds);
                if (selected)
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using System.Drawing.Drawing2D.GraphicsPath shape = AppTheme.Round(e.Bounds, 8 * UiScale.Factor(this));
                    using SolidBrush selection = new SolidBrush(AppTheme.Chosen);
                    e.Graphics.FillPath(selection, shape);
                }
                if (selected)
                {
                    RectangleF marker = new RectangleF(e.Bounds.Left,
                                                       e.Bounds.Top + 10 * UiScale.Factor(this),
                                                       3 * UiScale.Factor(this),
                                                       e.Bounds.Height - 20 * UiScale.Factor(this)
                                                      );
                    using Brush accent = BrandGradient.Accent(marker);
                    e.Graphics.FillRectangle(accent, marker);
                }

                Rectangle textBounds =
                    Rectangle.Inflate(e.Bounds, -(int)(12 * UiScale.Factor(this)), -(int)(4 * UiScale.Factor(this)));
                TextRenderer.DrawText(e.Graphics,
                                      _profileList.GetItemText(_profileList.Items[e.Index]),
                                      _profileList.Font,
                                      textBounds,
                                      AppTheme.Ink,
                                      TextFormatFlags.WordBreak
                                      | TextFormatFlags.EndEllipsis
                                      | TextFormatFlags.TextBoxControl
                                      | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix
                                     );
                if ((e.State & DrawItemState.Focus) != 0)
                    e.DrawFocusRectangle();
            };
            _profileList.DisplayMember = nameof(ServerProfile.Name);
            _profileList.SelectedIndexChanged += (_, _) => LoadSelected();
            _profileList.MouseMove += (_, e) => ShowFullName(_profileList.IndexFromPoint(e.Location));
            sidebar.Controls.Add(_profileList);
            TableLayoutPanel editor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = Padding.Empty,
                ColumnCount = 2,
                RowCount = 8,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            };
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int row = 0; row < 8; row++)
            {
                editor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            _nameField = EditorLayout.AddRow(editor, 0, "Profile name", _nameBox);
            _addressField = EditorLayout.AddRow(editor, 1, "Server address", _addressBox);
            EditorLayout.AddRow(editor, 2, "Public key", _keyBox);
            _probeHostField = EditorLayout.AddRow(editor, 3, "Probe host", _probeHostBox);
            EditorLayout.AddRow(editor, 4, "Probe port", _probePortBox);
            _privateNetworkBox.Margin = new Padding(0, UiMetrics.GAP, 0, UiMetrics.GAP);
            editor.Controls.Add(_privateNetworkBox, 0, 5);
            editor.SetColumnSpan(_privateNetworkBox, 2);
            _askRouteBox.Margin = new Padding(0, 0, 0, UiMetrics.GAP);
            editor.Controls.Add(_askRouteBox, 0, 6);
            editor.SetColumnSpan(_askRouteBox, 2);
            Label hint = new Label
            {
                Text =
                    "Use “public” for RustDesk’s public network. Private profiles use the ID server address and its public key.",
                AutoSize = true,
                Dock = DockStyle.Top,
                ForeColor = AppTheme.Muted,
                Font = AppTheme.small,
                Margin = new Padding(0, UiMetrics.GAP, 0, UiMetrics.GAP),
            };
            editor.Controls.Add(hint, 0, 7);
            editor.SetColumnSpan(hint, 2);

            void UpdateHintWidth()
            {
                int availableWidth = Math.Max(240,
                                              editor.ClientSize.Width
                                              - editor.Padding.Horizontal
                                              - hint.Margin.Horizontal
                                             );
                hint.MaximumSize = new Size(availableWidth, 0);
            }

            editor.SizeChanged += (_, _) => UpdateHintWidth();
            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = true,
                AutoSize = true,
                Margin = new Padding(0, UiMetrics.GAP, 0, 0),
            };
            ModernButton add = new ModernButton
            {
                Text = "New",
                Glyph = UiGlyph.PLUS,
                AutoSize = true,
                Quiet = true,
                Accent = true,
                AlignLeft = true
            };
            Panel newNetworkArea = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = UiMetrics.BUTTON_HEIGHT + UiMetrics.INSET
            };
            add.Text = "New network";
            add.Dock = DockStyle.Bottom;
            newNetworkArea.Controls.Add(add);
            sidebar.Controls.Add(newNetworkArea);
            _saveButton = new ModernButton
            {
                Name = "SaveNetwork",
                Text = "Save network",
                Primary = true,
                AutoSize = true,
                Margin = Padding.Empty
            };
            _saveButton.Click += (_, _) => SaveSelected();
            buttons.Controls.Add(_saveButton);
            ModernButton remove = new ModernButton
            {
                Name = "DeleteNetwork",
                Text = "Delete network",
                Quiet = true,
                AutoSize = true
            };
            remove.Click += (_, _) => DeleteSelected();
            ModernButton close = new ModernButton
            {
                Text = "Close",
                MinimumSize = new Size(88, UiMetrics.BUTTON_HEIGHT),
                DialogResult = DialogResult.Cancel,
                AutoSize = true
            };
            buttons.Controls.Add(close);
            buttons.Controls.Add(remove);
            SectionTabs sections = new SectionTabs
            {
                Name = "NetworkSections",
                AccessibleName = "Network sections",
                Dock = DockStyle.Fill,
                Font = AppTheme.small,
                Margin = Padding.Empty
            };
            _sections = sections;
            _networkTransition = sections.Transition;
            Panel settingsPage = new Panel
            {
                Text = "Network settings",
                BackColor = AppTheme.Surface,
                AutoScroll = true,
                Padding = Padding.Empty
            };
            Panel computersPage = new Panel
            {
                Text = "Computers",
                BackColor = AppTheme.Surface,
                Padding = Padding.Empty
            };
            settingsPage.Controls.Add(editor);
            _computers.Dock = DockStyle.Fill;
            computersPage.Controls.Add(_computers);
            sections.AddPage(settingsPage);
            sections.AddPage(computersPage);
            sections.SelectedIndex = 1;
            remove.Visible = false;
            sections.SelectedIndexChanged += (_, _) => remove.Visible = sections.SelectedIndex == 0;
            add.Click += (_, _) =>
            {
                sections.SelectedIndex = 0;
                NewProfile();
            };
            TableLayoutPanel detail = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
            };
            detail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            detail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detail.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detail.Controls.Add(sections, 0, 0);
            detail.Controls.Add(buttons, 0, 1);
            detailArea.Controls.Add(detail);
            surface.Controls.Add(split);
            WindowContent.Controls.Add(surface);
            WindowContent.Layout += (_, _) =>
            {
                float scale = UiScale.Factor(this);
                int width = Math.Min((int)(UiMetrics.CONTENT_WIDTH * scale),
                                     WindowContent.ClientSize.Width - WindowContent.Padding.Horizontal
                                    );
                int height = Math.Min((int)(560 * scale),
                                      WindowContent.ClientSize.Height - WindowContent.Padding.Vertical
                                     );
                surface.SetBounds((WindowContent.ClientSize.Width - width) / 2,
                                  0,
                                  width,
                                  height
                                 );
            };
            AskAboutUnsavedChanges = AskToSave;
            ConnectValidation();
            AcceptButton = _saveButton;
            CancelButton = close;
            Shown += (_, _) =>
            {
                UpdateHintWidth();
                RebindProfiles(_profiles.Count > 0 ? 0 : -1);
            };
        }
        #endregion

        #region Properties and Indexers
        public List<ServerProfile> Profiles => _profiles;
        public List<TargetDefinition> Targets { get; }
        internal CancellationToken TestCancellation => _testCancellation?.Token ?? CancellationToken.None;
        #endregion

        #region Methods
        private void NewProfile()
        {
            ServerProfile profile = new ServerProfile
            {
                Name = "New network",
                ServerAddress = "",
                RequiresPrivateNetwork = true
            };
            _profiles.Add(profile);
            _newProfileIds.Add(profile.Id);
            RebindProfiles(_profiles.Count - 1);
        }

        private bool SaveSelected()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _profiles.Count || !ValidateNetworkFields())
                return false;

            ServerProfile profile = ReadNetworkFields();
            if (!_computers.TrySave(out _, targets => Persist(new AppSettings
                {
                    Profiles = _profiles
                        .Where(p => p.Id == profile.Id || !_newProfileIds.Contains(p.Id))
                        .Select(p => p.Id == profile.Id ? profile.Clone() : p.Clone()).ToList(),
                    Targets = targets
                })))
            {
                // Problems with computers are shown in their list, so that list must be in view.
                _sections.SelectedIndex = 1;
                return false;
            }

            _newProfileIds.Remove(profile.Id);
            _missingProfileIds.Remove(profile.Id);
            CaptureNetworkFields();
            RebindProfiles(_selectedIndex, () => _profiles[_selectedIndex] = profile);
            _saveButton.Confirm("Saved");
            return true;
        }

        private async Task<ConnectionOutcome?> TestComputerAsync(TargetDefinition target)
        {
            if (_testing || _testConnection is null || _selectedIndex < 0)
                return null;

            if (string.IsNullOrWhiteSpace(_nameBox.Text) || string.IsNullOrWhiteSpace(_addressBox.Text))
            {
                _computers.ShowFeedback("Complete the network name and server address in Network settings first.", true);
                return null;
            }

            ServerProfile profile = ReadNetworkFields();
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            _testCancellation = cancellation;
            _testing = true;
            WindowContent.Enabled = false;
            try
            {
                return await _testConnection(this, target, profile);
            }
            finally
            {
                WindowContent.Enabled = true;
                _testing = false;
                _testCancellation = null;
            }
        }

        private void DeleteSelected()
        {
            if (_selectedIndex < 0 || _selectedIndex >= _profiles.Count)
                return;

            ServerProfile selected = _profiles[_selectedIndex];
            if (!_newProfileIds.Contains(selected.Id) && _profiles.Count(p => !_newProfileIds.Contains(p.Id)) <= 1)
            {
                PromptDialog.Tell(this,
                                  "This network stays",
                                  "KernHop needs at least one network. Add another one first, then delete this one."
                                 );
                return;
            }

            bool missing = _missingProfileIds.Contains(selected.Id);
            int computers = Targets.Count(target => target.ProfileId == selected.Id);
            if (computers > 0 && !missing)
            {
                PromptDialog.Tell(this,
                                  "This network still has computers",
                                  "Remove its computers and choose Save network. After that you can delete the network."
                                 );
                return;
            }
            string lost = computers == 0 ? "The network is deleted right away."
                : computers == 1 ? "Its 1 computer is deleted with it, right away."
                : $"Its {computers} computers are deleted with it, right away.";
            if (PromptDialog.Ask(this,
                                 $"Delete {selected.Name}?",
                                 lost,
                                 new PromptChoice("Delete", DialogResult.Yes, true),
                                 new PromptChoice("Keep", DialogResult.No)
                                )
                != DialogResult.Yes)
                return;

            if ((missing || !_newProfileIds.Contains(selected.Id)) && !Persist(new AppSettings
                {
                    Profiles = _profiles.Where(p => p.Id != selected.Id && !_newProfileIds.Contains(p.Id))
                        .Select(p => p.Clone()).ToList(),
                    Targets = Targets.Where(target => target.ProfileId != selected.Id)
                        .Select(target => target.Clone()).ToList()
                }))
                return;

            Targets.RemoveAll(target => target.ProfileId == selected.Id);
            _missingProfileIds.Remove(selected.Id);
            _drafts.Remove(selected.Id);
            _newProfileIds.Remove(selected.Id);
            RebindProfiles(Math.Min(_selectedIndex, _profiles.Count - 2), () => _profiles.Remove(selected));
        }

        private bool Persist(AppSettings settings) => _saveSettings?.Invoke(this, settings) ?? true;
        #endregion
    }
}
