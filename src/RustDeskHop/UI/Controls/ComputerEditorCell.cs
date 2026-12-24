using System.Drawing.Drawing2D;
using RustDeskHop.UI.Theme;

namespace RustDeskHop.UI.Controls
{
    internal sealed class ComputerEditorCell : DataGridViewTextBoxCell
    {
        #region Properties and Indexers
        // A saved ID is text until the user asks to correct it.
        internal bool OffersIdEditing => ReadOnly && OwningColumn?.Name == "RustDeskId";
        private bool HasProblem =>
            OwningRow?.Cells.OfType<ComputerEditorCell>().Any(c => c.ErrorText.Length > 0) == true;
        private string ComputerName => OwningRow?.Cells["ComputerName"].Value?.ToString() ?? "";
        #endregion

        #region Methods
        protected override AccessibleObject CreateAccessibilityInstance() => new FieldAccessibleObject(this);

        public override void PositionEditingControl(bool setLocation,
                                                    bool setSize,
                                                    Rectangle cellBounds,
                                                    Rectangle cellClip,
                                                    DataGridViewCellStyle cellStyle,
                                                    bool singleVerticalBorderAdded,
                                                    bool singleHorizontalBorderAdded,
                                                    bool isFirstDisplayedColumn,
                                                    bool isFirstDisplayedRow)
        {
            // Native fill columns can briefly be narrower than their insets during live resize.
            // Keep a valid text-editing rectangle throughout that transition, not only at its final size.
            DataGridViewCellStyle editingStyle = cellStyle;
            if (cellBounds.Width <= cellStyle.Padding.Horizontal + 12)
            {
                editingStyle = cellStyle.Clone();
                editingStyle.Padding = new Padding(0, cellStyle.Padding.Top, 0, cellStyle.Padding.Bottom);
                editingStyle.WrapMode = DataGridViewTriState.False;
            }
            base.PositionEditingControl(setLocation,
                                        setSize,
                                        cellBounds,
                                        cellClip,
                                        editingStyle,
                                        singleVerticalBorderAdded,
                                        singleHorizontalBorderAdded,
                                        isFirstDisplayedColumn,
                                        isFirstDisplayedRow
                                       );
        }

        public override void InitializeEditingControl(int rowIndex,
                                                      object? initialFormattedValue,
                                                      DataGridViewCellStyle dataGridViewCellStyle)
        {
            base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);
            if (DataGridView?.EditingControl is not TextBox editor)
                return;

            editor.AccessibleName = OwningColumn?.HeaderText;
            editor.AccessibleDescription = ErrorText;
        }

        protected override void Paint(Graphics graphics,
                                      Rectangle clipBounds,
                                      Rectangle cellBounds,
                                      int rowIndex,
                                      DataGridViewElementStates elementState,
                                      object? value,
                                      object? formattedValue,
                                      string? errorText,
                                      DataGridViewCellStyle cellStyle,
                                      DataGridViewAdvancedBorderStyle advancedBorderStyle,
                                      DataGridViewPaintParts paintParts)
        {
            base.Paint(graphics,
                       clipBounds,
                       cellBounds,
                       rowIndex,
                       elementState,
                       value,
                       formattedValue,
                       errorText,
                       cellStyle,
                       advancedBorderStyle,
                       DataGridViewPaintParts.Background | DataGridViewPaintParts.Border
                      );
            if (OwningRow is null)
                return;

            bool name = OwningColumn?.Name == "ComputerName";
            Rectangle backgroundBounds = new Rectangle(cellBounds.X,
                                                       cellBounds.Y,
                                                       cellBounds.Width,
                                                       Math.Max(0, cellBounds.Height - 1)
                                                      );
            Color rowColor = (DataGridView as RowActionGrid)?.RowColor(rowIndex) ?? AppTheme.Surface;
            using (SolidBrush background = new SolidBrush(rowColor))
                graphics.FillRectangle(background, Rectangle.Intersect(clipBounds, backgroundBounds));
            bool saved = OwningRow.Cells["RustDeskId"].ReadOnly;
            float scale = UiScale.Factor(DataGridView);
            int Px(int logical) => (int)Math.Round(logical * scale);
            GraphicsState state = graphics.Save();
            graphics.SetClip(Rectangle.Intersect(clipBounds, cellBounds));
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (saved && name)
            {
                ComputerIdentityPainter.Draw(graphics,
                                             DataGridView,
                                             cellBounds,
                                             value?.ToString() ?? "",
                                             OwningRow.Cells["RustDeskId"].Value?.ToString() ?? "",
                                             scale,
                                             ErrorText.Length > 0 ? ErrorText : null
                                            );
            }
            else if (saved)
            {
                float interaction = (DataGridView as RowActionGrid)?.Interaction(rowIndex, ColumnIndex) ?? 0;
                Rectangle action = new Rectangle(cellBounds.Left + Px(4),
                                                 cellBounds.Top + (cellBounds.Height - Px(36)) / 2,
                                                 Px(72),
                                                 Px(36)
                                                );
                if (interaction > 0)
                {
                    using GraphicsPath shape = AppTheme.Round(action, Px(7));
                    using SolidBrush fill = new SolidBrush(UiMotion.ButtonFill(false, true, interaction));
                    graphics.FillPath(fill, shape);
                }
                TextRenderer.DrawText(graphics,
                                      "Edit ID",
                                      UiScale.FontFor(DataGridView, AppTheme.body),
                                      action,
                                      DataGridView?.Enabled == true ? AppTheme.Blue : AppTheme.Muted,
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.SingleLine
                                     );
                if (DataGridView?.Focused == true && DataGridView.CurrentCell == this)
                {
                    ControlPaint.DrawFocusRectangle(graphics,
                                                    Rectangle.Inflate(action, -Px(3), -Px(3)),
                                                    AppTheme.Blue,
                                                    AppTheme.Surface
                                                   );
                }
            }
            else
            {
                if (name)
                {
                    GlyphPainter.Draw(graphics,
                                      UiGlyph.MONITOR,
                                      new Rectangle(cellBounds.Left + Px(12),
                                                    cellBounds.Top + (cellBounds.Height - Px(26)) / 2,
                                                    Px(26),
                                                    Px(26)
                                                   ),
                                      AppTheme.Muted
                                     );
                }
                Rectangle field = new Rectangle(cellBounds.Left + Px(name ? UiMetrics.IDENTITY_INSET : 4),
                                                cellBounds.Top + (HasProblem ? Px(14) : (cellBounds.Height - Px(36)) / 2),
                                                cellBounds.Width - Px(name ? UiMetrics.IDENTITY_INSET + 8 : 12),
                                                Px(36)
                                               );
                using GraphicsPath outline = AppTheme.Round(field, Px(7));
                float interaction = (DataGridView as RowActionGrid)?.Interaction(rowIndex, ColumnIndex) ?? 0;
                using Pen border = new Pen(UiMotion.Blend(ErrorText.Length > 0
                                                            ? AppTheme.Danger : AppTheme.FieldBorder,
                                                        AppTheme.Blue,
                                                        IsInEditMode ? 1 : interaction
                                                       ),
                                           scale
                                          );
                graphics.DrawPath(border, outline);
                if (ErrorText.Length > 0)
                {
                    TextRenderer.DrawText(graphics,
                                          ErrorText,
                                          UiScale.FontFor(DataGridView, AppTheme.small),
                                          new Rectangle(field.Left, field.Bottom + Px(3), field.Width, Px(20)),
                                          AppTheme.Danger,
                                          TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
                                          | TextFormatFlags.NoPrefix
                                         );
                }
                if (!IsInEditMode)
                {
                    string text = value?.ToString() ?? "";
                    TextRenderer.DrawText(graphics,
                                          text.Length == 0 ? name ? "Computer name" : "RustDesk ID" : text,
                                          UiScale.FontFor(DataGridView, AppTheme.body),
                                          Rectangle.Inflate(field, -Px(8), 0),
                                          text.Length == 0 ? AppTheme.Muted : AppTheme.Ink,
                                          TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                                          | TextFormatFlags.NoPrefix
                                         );
                }
            }
            if (saved && name && DataGridView?.Focused == true && DataGridView.CurrentCell == this)
            {
                ControlPaint.DrawFocusRectangle(graphics,
                                                Rectangle.Inflate(cellBounds, -Px(4), -Px(4)),
                                                AppTheme.Blue,
                                                AppTheme.Surface
                                               );
            }
            graphics.Restore(state);
        }
        #endregion

        #region Nested Types
        private sealed class FieldAccessibleObject(ComputerEditorCell owner)
            : DataGridViewTextBoxCellAccessibleObject(owner)
        {
            #region Properties and Indexers
            public override string? Name => owner.OffersIdEditing ? $"Edit the RustDesk ID of {owner.ComputerName}"
                : owner.OwningColumn?.Name == "RustDeskId" && owner.ComputerName.Length > 0
                    ? $"RustDesk ID of {owner.ComputerName}" : base.Name;
            public override string? Description => owner.ErrorText;
            public override string? Value
            {
                get => owner.Value?.ToString() ?? "";
                set => base.Value = value;
            }
            #endregion
        }
        #endregion
    }
}