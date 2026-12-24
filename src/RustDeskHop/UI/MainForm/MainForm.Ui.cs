using RustDeskHop.UI.Controls;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI
{
    internal sealed partial class MainForm
    {
        #region Constants and Fields
        private readonly ComputerGrid _targetsGrid = new ComputerGrid
        {
            Name = "Computers",
            AccessibleName = "Saved computers",
            AccessibleDescription = "Choose Connect on a computer. Tab moves between Connect buttons; Enter or Space connects.",
            TabIndex = 0
        };
        private readonly ModernButton _profilesButton = new ModernButton
        {
            Name = "ManageNetworks",
            Text = "Manage computers && networks",
            AccessibleName = "Manage computers and networks",
            ForeColor = AppTheme.Blue,
            Glyph = UiGlyph.SETTINGS,
            Accent = true,
            TabIndex = 3
        };
        private readonly Label _emptyState =
            AppTheme.Label("No computers yet\nAdd one in Manage computers & networks.", color: AppTheme.Muted);
        #endregion

        #region Methods
        private void BuildUi()
        {
            WindowContent.BackColor = AppTheme.Surface;
            SurfacePanel card = new SurfacePanel { Name = "ComputersCard", TabIndex = 0, Outlined = false };
            _emptyState.Name = "NoComputers";
            _emptyState.AutoSize = false;
            _emptyState.UseMnemonic = false;
            _emptyState.TextAlign = ContentAlignment.MiddleCenter;
            _emptyState.Visible = false;
            card.Controls.AddRange([_targetsGrid, _emptyState]);
            WindowContent.Controls.AddRange([card, _searchField, _statusLabel, _cancelButton, _updateButton,
                                             _profilesButton]);
            ConnectSearch();
            ConnectStatus();
            bool layingOut = false;
            WindowContent.Layout += (_, _) =>
            {
                if (layingOut)
                    return;

                layingOut = true;
                try
                {
                    int Px(int value) => (int)Math.Round(value * UiScale.Factor(this));
                    int margin = Px(UiMetrics.PAGE_INSET);
                    int width = Math.Max(1,
                                         WindowContent.ClientSize.Width - 2 * margin
                                        );
                    int left = (WindowContent.ClientSize.Width - width) / 2;
                    Size manageSize = _profilesButton.GetPreferredSize(Size.Empty);
                    int footerTop = WindowContent.ClientSize.Height - margin - manageSize.Height;
                    _profilesButton.SetBounds(left + width - manageSize.Width,
                                              footerTop,
                                              manageSize.Width,
                                              manageSize.Height
                                             );
                    LayoutFooter(left, footerTop, _profilesButton.Left, manageSize.Height);
                    int cardTop = margin;
                    int edge = Px(4);
                    int gridHeight = Math.Max(1, footerTop - Px(UiMetrics.FOOTER_GAP) - cardTop - 2 * edge);
                    card.SetBounds(left, cardTop, width, gridHeight + 2 * edge);
                    _targetsGrid.SetBounds(edge, edge, width - 2 * edge, gridHeight);
                    _emptyState.Bounds = _targetsGrid.Bounds;
                }
                finally
                {
                    layingOut = false;
                }
            };
            _targetsGrid.ContentHeightChanged += (_, _) => WindowContent.PerformLayout();
            _targetsGrid.ConnectRequested += async (_, e) => await ConnectRowAsync(e.RowIndex);
            _profilesButton.Click += (_, _) => ManageProfiles();
        }

        // Search on the left, management on the right and in between whatever there is to tell.
        private void LayoutFooter(int left, int top, int right, int height)
        {
            int gap = UiScale.Pixels(this, UiMetrics.INSET);
            right -= gap;
            if (_searchShown)
            {
                int width = UiScale.Pixels(this, 200);
                _searchField.SetBounds(left, top, width, height);
                left += width + gap;
            }
            if (_cancelShown)
            {
                Size size = _cancelButton.GetPreferredSize(Size.Empty);
                right -= size.Width;
                _cancelButton.SetBounds(right, top, size.Width, height);
                right -= gap;
            }
            int available = Math.Max(1, right - left);
            // Slightly taller than the buttons, so that two lines fit.
            int extra = UiScale.Pixels(this, 4);
            _statusLabel.SetBounds(left, top - extra, available, height + 2 * extra);
            _updateButton.SetBounds(left,
                                    top,
                                    Math.Min(available, _updateButton.GetPreferredSize(Size.Empty).Width),
                                    height
                                   );
        }
        #endregion
    }
}