using KernHop.UI.Theme;

namespace KernHop.UI.Controls
{
    internal sealed class Divider : Control
    {
        #region Constructors and Destructors
        public Divider()
        {
            Height = 1;
            TabStop = false;
            BackColor = AppTheme.Line;
        }
        #endregion
    }
}