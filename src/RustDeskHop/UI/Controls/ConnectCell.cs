namespace RustDeskHop.UI.Controls
{
    // Tells assistive technology which computer the button belongs to, instead of only a row number.
    internal sealed class ConnectCell : DataGridViewButtonCell
    {
        #region Methods
        protected override AccessibleObject CreateAccessibilityInstance() => new NamedAccessibleObject(this);
        #endregion

        #region Nested Types
        private sealed class NamedAccessibleObject(ConnectCell owner) : DataGridViewButtonCellAccessibleObject(owner)
        {
            #region Properties and Indexers
            public override string? Name =>
                string.IsNullOrEmpty(owner.ToolTipText) ? base.Name : owner.ToolTipText;
            #endregion
        }
        #endregion
    }
}
