using RustDeskHop.Connections;
using RustDeskHop.Models;
using RustDeskHop.UI.Controls;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI
{
    internal sealed partial class MainForm
    {
        #region Constants and Fields
        // A shorter list is read faster than searched.
        private const int SEARCH_FROM_COUNT = 5;
        private readonly TextBox _search = new TextBox
        {
            Name = "SearchComputers",
            AccessibleName = "Search computers",
            PlaceholderText = "Search (Ctrl+F)",
            Font = AppTheme.body
        };
        private readonly InputSurface _searchField;
        private bool _searchShown;
        #endregion

        #region Methods
        private void ConnectSearch()
        {
            _searchField.Visible = false;
            _search.TextChanged += (_, _) => RefreshTargets(false);
            _search.KeyDown += (_, e) =>
            {
                if (e.KeyCode is not (Keys.Enter or Keys.Down) || _shownTargets.Count == 0)
                    return;

                e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.Enter && _shownTargets.Count == 1)
                    _ = ConnectRowAsync(0);
                else
                    _targetsGrid.FocusFirst();
            };
            _targetsGrid.SearchTyped += character =>
            {
                if (!_searchShown)
                    return;

                _search.Focus();
                _search.Text += character;
                _search.SelectionStart = _search.TextLength;
            };
        }

        private void UpdateSearchVisibility()
        {
            _searchShown = _settings.Targets.Count >= SEARCH_FROM_COUNT;
            _searchField.Visible = _searchShown;
            if (!_searchShown && _search.TextLength > 0)
                _search.Clear();
        }

        private bool ClearSearch()
        {
            if (_search.TextLength == 0)
                return false;

            _search.Clear();
            return true;
        }

        // Every word must appear in the name, the network or the ID, in any order.
        private bool MatchesSearch(TargetDefinition target)
        {
            string text = _search.Text.Trim();
            if (text.Length == 0)
                return true;

            if (target.RustDeskId.Contains(ComputerAddress.Normalize(text), StringComparison.OrdinalIgnoreCase))
                return true;

            string network = _settings.Profiles.FirstOrDefault(p => p.Id == target.ProfileId)?.Name ?? "";
            return text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .All(word => $"{target.Name} {network} {target.RustDeskId}"
                             .Contains(word, StringComparison.CurrentCultureIgnoreCase)
                    );
        }
        #endregion
    }
}
