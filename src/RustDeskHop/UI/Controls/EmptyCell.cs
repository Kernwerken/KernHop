namespace RustDeskHop.UI.Controls
{
    // Fills the add row next to its button; there is nothing here to read out.
    internal sealed class EmptyCell : DataGridViewTextBoxCell
    {
        #region Methods
        protected override AccessibleObject CreateAccessibilityInstance() => new EmptyAccessibleObject(this);
        #endregion

        #region Nested Types
        private sealed class EmptyAccessibleObject(EmptyCell owner) : DataGridViewTextBoxCellAccessibleObject(owner)
        {
            #region Properties and Indexers
            public override string? Name => "";
            public override string? Value { get => ""; set { } }
            #endregion
        }
        #endregion
    }
}
