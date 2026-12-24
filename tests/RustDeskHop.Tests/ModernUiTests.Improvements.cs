using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace RustDeskHop.Tests
{
    public sealed partial class ModernUiTests
    {
        #region Test Methods
        [Fact]
        public void ClosingAsksOnlyWhenSomethingWouldBeLost()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(3);
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets);
                List<string> questions = [];
                DialogResult answer = DialogResult.Cancel;
                form.AskAboutUnsavedChanges = names =>
                {
                    questions.Add(names);
                    return answer;
                };
                form.Show();
                Application.DoEvents();
                EditName(Find<DataGridView>(form, "NetworkComputers"), 0, "Changed");
                form.Close();
                Assert.True(form.Visible);
                Assert.Equal("“Test public”", Assert.Single(questions));
                EditName(Find<DataGridView>(form, "NetworkComputers"), 0, "Computer 1");
                form.Close();
                Assert.Single(questions);
                Assert.True(form.IsDisposed || !form.Visible);
            });
        }

        [Fact]
        public void AnUntouchedNewNetworkOrComputerIsNotAChange()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(1);
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets);
                form.AskAboutUnsavedChanges = _ => throw new InvalidOperationException("Nothing changed.");
                form.Show();
                Application.DoEvents();
                ClickComputerAction(form, 1, "ComputerName");
                Descendants(form).OfType<ModernButton>().Single(button => button.Text == "New network").PerformClick();
                Application.DoEvents();
                form.Close();
                Assert.False(form.Visible);
            });
        }

        [Fact]
        public void SavingOnCloseSavesEveryChangedNetworkAndStopsAtAProblem()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(2);
                AppSettings? saved = null;
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets,
                                                           saveSettings: (_, updated) =>
                                                           {
                                                               saved = updated;
                                                               return true;
                                                           });
                form.AskAboutUnsavedChanges = _ => DialogResult.Yes;
                form.Show();
                Application.DoEvents();
                EditName(Find<DataGridView>(form, "NetworkComputers"), 0, "First");
                Find<ListBox>(form, "Networks").SelectedIndex = 1;
                NetworkField(form, "Server address").Text = "";
                form.Close();
                Assert.True(form.Visible);
                Assert.Equal(0, Find<SectionTabs>(form, "NetworkSections").SelectedIndex);
                NetworkField(form, "Server address").Text = "mine.test";
                form.Close();
                Assert.False(form.Visible);
                Assert.Equal("First", saved!.Targets[0].Name);
                Assert.Equal("mine.test", saved.Profiles[1].ServerAddress);
            });
        }

        [Fact]
        public void AddingAComputerPutsTheTextCursorInItsName()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(2);
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets);
                form.Show();
                form.Activate();
                Application.DoEvents();
                DataGridView grid = Find<DataGridView>(form, "NetworkComputers");
                ClickComputerAction(form, 1, "ComputerName");
                Application.DoEvents();
                Assert.Equal(1, grid.CurrentCell!.RowIndex);
                Assert.True(Assert.IsAssignableFrom<TextBox>(grid.EditingControl).Focused);
            });
        }

        [Fact]
        public void MistakesAreShownAtTheirFieldAndLeaveAsSoonAsTheyAreFixed()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(1);
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets);
                form.Show();
                Application.DoEvents();
                DataGridView grid = Find<DataGridView>(form, "NetworkComputers");
                int normalHeight = grid.Rows[0].Height;
                ClickComputerAction(form, 1, "ComputerName");
                grid.CurrentCell = grid.Rows[1].Cells["RustDeskId"];
                Assert.Equal("", grid.Rows[1].Cells["ComputerName"].ErrorText);
                grid.BeginEdit(true);
                grid.EditingControl!.Text = "123456001";
                grid.CurrentCell = grid.Rows[1].Cells["ComputerName"];
                Assert.Equal("Already in this network.", grid.Rows[1].Cells["RustDeskId"].ErrorText);
                Assert.True(grid.Rows[1].Height > normalHeight);
                grid.CurrentCell = grid.Rows[1].Cells["RustDeskId"];
                grid.BeginEdit(true);
                grid.EditingControl!.Text = "123456002";
                Assert.Equal("", grid.Rows[1].Cells["RustDeskId"].ErrorText);
                Find<ModernButton>(form, "SaveNetwork").PerformClick();
                Assert.Equal("Enter a name.", grid.Rows[1].Cells["ComputerName"].ErrorText);
                Assert.Equal("ComputerName", grid.CurrentCell!.OwningColumn!.Name);
                Assert.Equal(AppTheme.Danger, Find<Label>(form, "ComputerFeedback").ForeColor);
            });
        }

        [Fact]
        public void ServerAddressExplainsWhatIsWrongBelowTheField()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(1);
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets);
                form.Show();
                Application.DoEvents();
                Find<SectionTabs>(form, "NetworkSections").SelectedIndex = 0;
                TextBox address = NetworkField(form, "Server address");
                InputSurface surface = Assert.IsType<InputSurface>(address.Parent);
                int height = surface.Height;
                address.Text = "https://mine.test/";
                Find<ModernButton>(form, "SaveNetwork").PerformClick();
                Application.DoEvents();
                Assert.Contains("https://", surface.Error);
                Assert.True(surface.Height > height);
                Assert.Equal(surface.Error, address.AccessibleDescription);
                address.Text = "mine.test";
                Application.DoEvents();
                Assert.Equal("", surface.Error);
                Assert.Equal(height, surface.Height);
            });
        }

        [Fact]
        public void TheIdOfASavedComputerCanBeCorrected()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(3);
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets);
                form.Show();
                Application.DoEvents();
                DataGridView grid = Find<DataGridView>(form, "NetworkComputers");
                DataGridViewCell id = grid.Rows[0].Cells["RustDeskId"];
                Assert.True(id.ReadOnly);
                Assert.Equal("Edit the RustDesk ID of Computer 1", id.AccessibilityObject.Name);
                typeof(DataGridView).GetMethod("OnCellClick",
                                               System.Reflection.BindingFlags.Instance
                                               | System.Reflection.BindingFlags.NonPublic
                                              )!.Invoke(grid, [new DataGridViewCellEventArgs(id.ColumnIndex, 0)]);
                Assert.False(id.ReadOnly);
                Assert.IsAssignableFrom<TextBox>(grid.EditingControl).Text = "987 654 321";
                Find<ModernButton>(form, "SaveNetwork").PerformClick();
                Assert.Equal("987654321", form.Targets[0].RustDeskId);
                Assert.True(id.ReadOnly);
            });
        }

        [Fact]
        public void ComputersOfAMissingNetworkCanBeRepaired()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(1);
                settings.Targets.Add(new TargetDefinition { Name = "Lost", RustDeskId = "555", ProfileId = "gone" });
                AppSettings? saved = null;
                using ProfilesForm form = new ProfilesForm(settings.Profiles, settings.Targets,
                                                           saveSettings: (_, updated) =>
                                                           {
                                                               saved = updated;
                                                               return true;
                                                           });
                form.Show();
                Application.DoEvents();
                ListBox networks = Find<ListBox>(form, "Networks");
                Assert.Equal(3, networks.Items.Count);
                Find<ModernButton>(form, "SaveNetwork").PerformClick();
                Assert.Equal(2, saved!.Profiles.Count);
                Assert.Equal(2, saved.Targets.Count);
                networks.SelectedIndex = 2;
                Assert.Equal("Lost", Find<DataGridView>(form, "NetworkComputers").Rows[0].Cells[0].Value);
                NetworkField(form, "Profile name").Text = "Found again";
                NetworkField(form, "Server address").Text = "found.test";
                Find<ModernButton>(form, "SaveNetwork").PerformClick();
                Assert.Equal("gone", saved.Profiles[2].Id);
                Assert.Equal("found.test", saved.Profiles[2].ServerAddress);
            });
        }

        [Fact]
        public void SearchFiltersAndStillConnectsTheRightComputer()
        {
            OnSta(() =>
            {
                AppSettings settings = Settings(6);
                ConnectionTestRig rig = new ConnectionTestRig();
                HeldWorkflow workflow = new HeldWorkflow();
                using MainForm form = new MainForm(new MemorySettingsStore(settings), workflow, _ => rig.Interaction);
                form.Show();
                Application.DoEvents();
                TextBox search = Find<TextBox>(form, "SearchComputers");
                ComputerGrid grid = Find<ComputerGrid>(form, "Computers");
                Assert.True(search.Visible);
                search.Text = "private 004";
                Assert.Single(grid.Rows.Cast<DataGridViewRow>());
                search.Text = "123 456 005";
                Assert.Single(grid.Rows.Cast<DataGridViewRow>());
                ClickGridCell(grid, 0, grid.Columns["Connect"]!.Index);
                Assert.Same(settings.Targets[4], workflow.Target);
                workflow.Completion.SetResult(ConnectionOutcome.STARTED);
                Application.DoEvents();
                search.Text = "nothing like this";
                Assert.False(grid.Visible);
                PressWindowKey(form, Keys.Escape);
                Assert.Equal("", search.Text);
                Assert.Equal(6, grid.Rows.Count);
            });
        }

        [Fact]
        public void AShortListHasNoSearchField()
        {
            OnSta(() =>
            {
                using MainForm form = TestApplication.CreateMainForm(Settings(4));
                form.Show();
                Application.DoEvents();
                Assert.False(Find<TextBox>(form, "SearchComputers").Visible);
            });
        }

        [Fact]
        public void WaitingIsExplainedAndCanBeCancelled()
        {
            OnSta(() =>
            {
                ConnectionTestRig rig = new ConnectionTestRig();
                HeldWorkflow workflow = new HeldWorkflow();
                using MainForm form = new MainForm(new MemorySettingsStore(Settings(2)), workflow, _ => rig.Interaction);
                form.Show();
                Application.DoEvents();
                Label status = Find<Label>(form, "ConnectionStatus");
                ModernButton cancel = Find<ModernButton>(form, "CancelConnecting");
                ComputerGrid grid = Find<ComputerGrid>(form, "Computers");
                ClickGridCell(grid, 1, grid.Columns["Connect"]!.Index);
                form.ShowStatus("Checking whether the network answers.");
                Assert.False(cancel.Visible);
                WaitUntil(() => cancel.Visible);
                Assert.Equal("Checking whether the network answers.", status.Text);
                Assert.True(status.Visible);
                cancel.PerformClick();
                Assert.True(workflow.Cancellation.IsCancellationRequested);
                form.ShowStatus("Cancelled. Nothing was opened.");
                workflow.Completion.SetResult(ConnectionOutcome.CANCELLED);
                WaitUntil(() => !cancel.Visible);
                Assert.Equal("Cancelled. Nothing was opened.", status.Text);
                Assert.True(status.Visible);
            });
        }

        [Fact]
        public void NotAskingAgainIsRememberedForThatNetworkOnly()
        {
            OnSta(() =>
            {
                MemorySettingsStore store = new MemorySettingsStore(Settings(2));
                ConnectionTestRig rig = new ConnectionTestRig();
                using MainForm form = new MainForm(store, rig.Workflow, _ => rig.Interaction);
                form.Show();
                form.StopAskingAboutRoute("private");
                AppSettings saved = store.Load(out _);
                Assert.True(saved.Profiles[0].AskBeforeRouting);
                Assert.False(saved.Profiles[1].AskBeforeRouting);
                Assert.Equal(2, saved.Targets.Count);
            });
        }

        [Fact]
        public void OpenWindowsFollowAThemeChange()
        {
            OnSta(() =>
            {
                using MainForm form = TestApplication.CreateMainForm(Settings(6));
                using ProfilesForm manager = new ProfilesForm(Settings(2).Profiles, Settings(2).Targets);
                form.Show();
                manager.Show();
                Application.DoEvents();
                void Expect(Palette palette)
                {
                    ComputerGrid grid = Find<ComputerGrid>(form, "Computers");
                    Assert.Equal(palette.Surface.ToArgb(), grid.BackgroundColor.ToArgb());
                    Assert.Equal(palette.Ink.ToArgb(), grid.DefaultCellStyle.ForeColor.ToArgb());
                    Assert.Equal(palette.Canvas.ToArgb(), Find<ListBox>(manager, "Networks").BackColor.ToArgb());
                    Assert.Equal(palette.Surface.ToArgb(), NetworkField(manager, "Profile name").BackColor.ToArgb());
                    Assert.Equal(palette.Ink.ToArgb(), NetworkField(manager, "Profile name").ForeColor.ToArgb());
                }

                // Subscribing windows only live on this thread; other test classes read no theme colors meanwhile.
                ThemeColors.Replace(form, Palette.light, Palette.dark);
                ThemeColors.Replace(manager, Palette.light, Palette.dark);
                Expect(Palette.dark);
                ThemeColors.Replace(form, Palette.dark, Palette.light);
                ThemeColors.Replace(manager, Palette.dark, Palette.light);
                Expect(Palette.light);
            });
        }

        [Fact]
        public void WindowReturnsToItsPlaceUnlessThatScreenIsGone()
        {
            OnSta(() =>
            {
                using TestDirectory directory = new TestDirectory();
                WindowPlacementStore store = new WindowPlacementStore(directory.FilePath("window.json"));
                Rectangle work = Screen.PrimaryScreen!.WorkingArea;
                Point place = new Point(work.Left + 37, work.Top + 41);
                using (MainForm first = CreatePlacementForm(store))
                {
                    first.Show();
                    first.Location = place;
                    Application.DoEvents();
                    first.Close();
                }
                using (MainForm second = CreatePlacementForm(store))
                {
                    second.Show();
                    Assert.Equal(place, second.Location);
                }
                store.Save(store.Load()! with { Left = 90000, Top = 90000 });
                using MainForm third = CreatePlacementForm(store);
                third.Show();
                Assert.Contains(Screen.AllScreens, screen => screen.WorkingArea.Contains(third.Bounds));
            });
        }

        [Fact]
        public void QuestionsGrowWithTheirTextAndKeepEveryButtonVisible()
        {
            OnSta(() =>
            {
                PromptChoice[] choices =
                [
                    new PromptChoice("Save", DialogResult.Yes, true),
                    new PromptChoice("Discard changes", DialogResult.No),
                    new PromptChoice("Keep editing", DialogResult.Cancel)
                ];
                using PromptDialog brief = new PromptDialog("Short?", "Yes.", choices);
                using PromptDialog full = new PromptDialog("Long?", string.Concat(Enumerable.Repeat("A long text. ", 60)),
                                                           choices, "Don't ask again");
                brief.Show();
                full.Show();
                Application.DoEvents();
                Assert.True(full.ClientSize.Height > brief.ClientSize.Height + 60);
                foreach (PromptDialog dialog in new[] { brief, full })
                {
                    Assert.All(Descendants(dialog).OfType<ModernButton>(),
                               button => Assert.True(dialog.RectangleToScreen(dialog.ClientRectangle)
                                                           .Contains(button.RectangleToScreen(button.ClientRectangle)),
                                                     button.Text
                                                    )
                              );
                    Assert.Equal("Keep editing", ((Control)dialog.CancelButton!).Text);
                    Assert.Equal("Save", ((Control)dialog.AcceptButton!).Text);
                }
            });
        }

        [Fact]
        public void TrayListsComputersAndConnectsWithoutOpeningTheWindow()
        {
            OnSta(() =>
            {
                ConnectionTestRig rig = new ConnectionTestRig();
                HeldWorkflow workflow = new HeldWorkflow();
                AppSettings settings = Settings(3);
                using MainForm form = new MainForm(new MemorySettingsStore(settings), workflow, _ => rig.Interaction);
                bool enabled = true;
                using TrayController tray = new TrayController(form, false, form.ListForTray,
                                                               new TrayUpdates("1.2.3", () => enabled, value => enabled = value)
                                                              );
                form.Show();
                form.Hide();
                tray.RefreshMenu();
                tray.RefreshMenu();
                string[] texts = tray.Menu.Items.Cast<ToolStripItem>().Select(item => item.Text ?? "").ToArray();
                Assert.Single(texts, "Test private network");
                Assert.Single(texts, "Version 1.2.3");
                tray.Menu.Items.Cast<ToolStripItem>().Single(item => item.Text == "Computer 2").PerformClick();
                Assert.Same(settings.Targets[1], workflow.Target);
                Assert.False(form.Visible);
                Assert.IsType<ToolStripMenuItem>(tray.Menu.Items.Cast<ToolStripItem>()
                                                     .Single(item => item.Text!.Contains("new versions"))
                                                ).PerformClick();
                Assert.False(enabled);
                workflow.Completion.SetResult(ConnectionOutcome.STARTED);
                Application.DoEvents();
            });
        }

        [Fact]
        public void ANewVersionIsOfferedInTheFooter()
        {
            OnSta(() =>
            {
                using MainForm form = TestApplication.CreateMainForm(Settings(2));
                form.Show();
                string? asked = null;
                form.DownloadRequested += version => asked = version;
                form.ShowNewVersion("9.8.7");
                ModernButton button = Find<ModernButton>(form, "NewVersion");
                Assert.True(button.Visible);
                Assert.Equal("Get version 9.8.7", button.Text);
                button.PerformClick();
                Assert.Equal("9.8.7", asked);
                form.ShowNewVersion(null);
                Assert.False(button.Visible);
            });
        }

        [Theory]
        [InlineData("1234567890", "1 234 567 890")]
        [InlineData("12345678", "12 345 678")]
        [InlineData("123", "123")]
        public void NumericIdsAreGroupedFromTheRight(string id, string expected) =>
            Assert.Equal(expected, ComputerIdentityPainter.DisplayId(id));
        #endregion

        #region Methods
        private static void WaitUntil(Func<bool> condition)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (!condition() && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(5);
            }
            Assert.True(condition(), "The expected state did not arrive.");
        }
        #endregion

        #region Nested Types
        private sealed class HeldWorkflow : IConnectionWorkflow
        {
            #region Properties and Indexers
            internal TaskCompletionSource<ConnectionOutcome> Completion { get; } =
                new TaskCompletionSource<ConnectionOutcome>();
            internal TargetDefinition? Target { get; private set; }
            internal CancellationToken Cancellation { get; private set; }
            #endregion

            #region Methods
            public Task<ConnectionOutcome> ConnectAsync(TargetDefinition target,
                                                        AppSettings settings,
                                                        IConnectionInteraction interaction,
                                                        CancellationToken cancellation = default)
            {
                Target = target;
                Cancellation = cancellation;
                return Completion.Task;
            }
            #endregion
        }
        #endregion
    }
}
