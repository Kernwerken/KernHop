using RustDeskHop.UI.Controls;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI
{
    internal sealed partial class NetworkComputersEditor
    {
        #region Methods
        public void ApplyUiScale()
        {
            int Px(int value) => UiScale.Pixels(this, value);
            _grid.DefaultCellStyle.Font = UiScale.FontFor(this, AppTheme.body);
            _grid.RowTemplate.MinimumHeight = Px(UiMetrics.COMPUTER_ROW_HEIGHT);
            _grid.Columns["TestComputer"]!.Width = Px(92);
            _grid.Columns["RemoveComputer"]!.Width = Px(76);
            foreach (DataGridViewRow row in _grid.Rows)
            {
                row.MinimumHeight = _grid.RowTemplate.MinimumHeight;
                if (row.Tag is not ComputerDraft draft)
                    continue;

                // As a form, the row makes room for a message below the field that needs attention.
                bool form = draft.CanEditId;
                int message = form && draft.NameProblem.Length + draft.IdProblem.Length > 0 ? 20 : 0;
                row.MinimumHeight = Px(UiMetrics.COMPUTER_ROW_HEIGHT + message);
                row.Cells["ComputerName"].Style.Font = UiScale.FontFor(this,
                                                                    form ? AppTheme.body : AppTheme.strong
                                                                   );
                row.Cells["ComputerName"].Style.Padding = form
                    ? new Padding(Px(UiMetrics.IDENTITY_INSET + 8), Px(18), Px(16), Px(18 + message))
                    : new Padding(Px(UiMetrics.IDENTITY_INSET), Px(8), Px(8), Px(28));
                row.Cells["RustDeskId"].Style.Padding = new Padding(Px(12), Px(18), Px(12), Px(18 + message));
            }
            _grid.AutoResizeRows(DataGridViewAutoSizeRowsMode.AllCells);
            if (_grid.EditingControl is Control editor && _grid.CurrentCell is DataGridViewCell current)
                editor.Font = current.InheritedStyle.Font;
            ContentHeightChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateActions()
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                foreach (RowActionCell cell in row.Cells.OfType<RowActionCell>())
                {
                    cell.ActionEnabled = !_testing
                        && _profile is not null
                        && (cell.OwningColumn?.Name != "TestComputer" || _testConnection is not null);
                }
                if (row.Tag is ComputerDraft)
                    row.Cells["TestComputer"].Value = _testingRow == row.Index ? "Opening…" : "Test";
            }
            _grid.Invalidate();
        }

        private void EndEdit()
        {
            _grid.EndEdit();
            // Read final cell values at the action boundary, including edits that were still in progress.
            foreach (DataGridViewRow row in _grid.Rows)
            {
                SynchronizeRow(row.Index);
            }
        }

        private void RebuildRows(bool animate = true)
        {
            if (animate)
                _listTransition.Begin();
            else
                _listTransition.Cancel();
            _rebuilding = true;
            try
            {
                _grid.Rows.Clear();
                foreach (ComputerDraft draft in _drafts.Items)
                {
                    int index = _grid.Rows.Add(draft.Name, draft.RustDeskId, "Test", "Remove");
                    DataGridViewRow row = _grid.Rows[index];
                    row.Tag = draft;
                    row.Cells["RustDeskId"].ReadOnly = !draft.CanEditId;
                    row.Cells["ComputerName"].ErrorText = draft.NameProblem;
                    row.Cells["RustDeskId"].ErrorText = draft.IdProblem;
                    NameActions(row, draft);
                }
                DataGridViewRow addRow = _grid.Rows[_grid.Rows.Add()];
                addRow.ReadOnly = true;
                addRow.Cells[0] = new RowActionCell
                {
                    Value = "+ Add computer", ToolTipText = "Add a computer here", AddAction = true, Quiet = true
                };
                for (int column = 1; column < _grid.ColumnCount; column++)
                {
                    addRow.Cells[column] = new EmptyCell { Value = "" };
                }
                ApplyUiScale();
                UpdateActions();
            }
            finally
            {
                _rebuilding = false;
            }
            ContentHeightChanged?.Invoke(this, EventArgs.Empty);
            if (animate)
                _listTransition.End(true);
        }

        private void CommitCell(int rowIndex, int columnIndex)
        {
            if (_rebuilding || rowIndex < 0 || _grid.Rows[rowIndex].Tag is not ComputerDraft draft)
                return;

            SynchronizeRow(rowIndex);
            // Only the field the user leaves is checked, and a row that is still untouched is left in peace.
            if (_grid.Columns[columnIndex].Name == "ComputerName")
                draft.NameProblem = draft.IsBlank ? "" : NetworkComputerDrafts.FindNameProblem(draft);
            else
                draft.IdProblem = draft.IsBlank ? "" : _drafts.FindIdProblem(draft);
            ShowProblems(_grid.Rows[rowIndex], draft);
            if (_drafts.Items.All(d => d.NameProblem.Length + d.IdProblem.Length == 0))
                ShowFeedback("");
        }

        // A message disappears as soon as the text is right, not only after leaving the field.
        private void ClearFixedProblem(string text)
        {
            if (_rebuilding || _grid.CurrentCell is not ComputerEditorCell cell || cell.ErrorText.Length == 0
                || cell.OwningRow?.Tag is not ComputerDraft draft)
                return;

            bool name = cell.OwningColumn?.Name == "ComputerName";
            string saved = name ? draft.Name : draft.RustDeskId;
            if (name)
                draft.Name = text;
            else
                draft.RustDeskId = text;
            bool solved = (name ? NetworkComputerDrafts.FindNameProblem(draft) : _drafts.FindIdProblem(draft)).Length
                == 0;
            if (name)
                draft.Name = saved;
            else
                draft.RustDeskId = saved;
            if (!solved)
                return;

            if (name)
                draft.NameProblem = "";
            else
                draft.IdProblem = "";
            ShowProblems(cell.OwningRow, draft);
        }

        private void ShowProblems(DataGridViewRow row, ComputerDraft draft)
        {
            if (row.Cells["ComputerName"].ErrorText == draft.NameProblem
                && row.Cells["RustDeskId"].ErrorText == draft.IdProblem)
                return;

            row.Cells["ComputerName"].ErrorText = draft.NameProblem;
            row.Cells["RustDeskId"].ErrorText = draft.IdProblem;
            if (_grid.EditingControl is Control editor)
                editor.AccessibleDescription = _grid.CurrentCell?.ErrorText;
            ApplyUiScale();
            _grid.InvalidateRow(row.Index);
        }

        private static void NameActions(DataGridViewRow row, ComputerDraft draft)
        {
            string name = string.IsNullOrWhiteSpace(draft.Name) ? "the new computer" : draft.Name.Trim();
            row.Cells["TestComputer"].ToolTipText = $"Test connection to {name}";
            row.Cells["RemoveComputer"].ToolTipText = $"Remove {name} from this network";
        }

        private void SynchronizeRow(int rowIndex)
        {
            if (_rebuilding || rowIndex < 0 || _grid.Rows[rowIndex].Tag is not ComputerDraft draft)
                return;

            DataGridViewRow row = _grid.Rows[rowIndex];
            draft.Name = row.Cells["ComputerName"].Value?.ToString() ?? "";
            if (draft.CanEditId)
                draft.RustDeskId = row.Cells["RustDeskId"].Value?.ToString() ?? "";
            NameActions(row, draft);
        }

        private bool ValidateRows()
        {
            DataGridViewRow? firstError = null;
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.Tag is not ComputerDraft draft)
                    continue;

                draft.NameProblem = NetworkComputerDrafts.FindNameProblem(draft);
                draft.IdProblem = _drafts.FindIdProblem(draft);
                ShowProblems(row, draft);
                if (draft.NameProblem.Length + draft.IdProblem.Length > 0)
                    firstError ??= row;
            }
            if (firstError?.Tag is not ComputerDraft wrong)
                return true;

            ShowFeedback(_drafts.Validate(wrong) ?? "", true);
            _grid.CurrentCell = firstError.Cells[wrong.NameProblem.Length > 0 ? "ComputerName" : "RustDeskId"];
            EditCurrentCell();
            return false;
        }
        #endregion
    }
}