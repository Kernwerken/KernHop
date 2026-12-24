using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI
{
    // The part of the menu that depends on what is saved right now; built each time the menu opens.
    internal sealed partial class TrayController
    {
        #region Constants and Fields
        // More computers than this would make the menu longer than it is quick.
        private const int FLAT_LIST_LIMIT = 10;
        private readonly Func<IReadOnlyList<TrayComputer>>? _computers;
        private readonly TrayUpdates? _updates;
        private readonly List<ToolStripItem> _currentItems = [];
        #endregion

        #region Methods
        internal void RefreshMenu()
        {
            foreach (ToolStripItem item in _currentItems)
            {
                Menu.Items.Remove(item);
                item.Dispose();
            }
            _currentItems.Clear();
            bool available = !IsBusy;
            _exitItem.Enabled = available;
            IReadOnlyList<TrayComputer> computers = _computers?.Invoke() ?? [];
            int position = 1;
            void Insert(ToolStripItem item)
            {
                _currentItems.Add(item);
                Menu.Items.Insert(position++, item);
            }

            foreach (IGrouping<string, TrayComputer> network in computers.GroupBy(computer => computer.Network))
            {
                if (computers.Count <= FLAT_LIST_LIMIT)
                {
                    Insert(new ToolStripSeparator());
                    Insert(new ToolStripLabel(Escape(network.Key)) { Font = AppTheme.menuHeading });
                    foreach (TrayComputer computer in network)
                    {
                        Insert(CreateComputerItem(computer, available));
                    }
                }
                else
                {
                    if (position == 1)
                        Insert(new ToolStripSeparator());
                    ToolStripMenuItem group = new ToolStripMenuItem(Escape(network.Key)) { Enabled = available };
                    group.DropDown.Renderer = Menu.Renderer;
                    foreach (TrayComputer computer in network)
                    {
                        group.DropDownItems.Add(CreateComputerItem(computer, available));
                    }
                    Insert(group);
                }
            }
            if (_updates is null)
                return;

            position = Menu.Items.IndexOf(_exitItem);
            Insert(new ToolStripLabel($"Version {_updates.CurrentVersion}") { Font = AppTheme.menuHeading });
            ToolStripMenuItem check = new ToolStripMenuItem("&Tell me about new versions")
            {
                Checked = _updates.IsEnabled(), CheckOnClick = true
            };
            check.CheckedChanged += (_, _) => _updates.SetEnabled(check.Checked);
            Insert(check);
            Insert(new ToolStripSeparator());
        }

        private static ToolStripMenuItem CreateComputerItem(TrayComputer computer, bool available)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(Escape(computer.Name))
            {
                Enabled = available, AccessibleName = $"Connect to {computer.Name} via {computer.Network}"
            };
            item.Click += (_, _) => computer.Connect();
            return item;
        }

        private static string Escape(string text) => text.Replace("&", "&&");
        #endregion
    }
}
