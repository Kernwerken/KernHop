namespace RustDeskHop.UI.Theme
{
    // Shared typography cache. The production density is fixed; Windows DPI remains independent.
    internal sealed class UiScaleState : IDisposable
    {
        #region Constants and Fields
        internal const int DEFAULT_PERCENT = 90;
        private readonly Dictionary<(Font Font, int Percent, float Display), Font> _fonts = [];
        private int _percent;
        #endregion

        #region Constructors and Destructors
        internal UiScaleState(int percent = DEFAULT_PERCENT)
        {
            _percent = Math.Clamp(percent, 50, 150);
        }
        #endregion

        #region Delegates and Events
        internal event EventHandler? Changed;
        #endregion

        #region Properties and Indexers
        internal int Percent => _percent;
        internal float Factor => _percent / 100F;
        #endregion

        #region Methods
        internal void SetPercent(int percent)
        {
            int normalized = Math.Clamp(percent, 50, 150);
            if (_percent == normalized)
                return;

            _percent = normalized;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        internal Font FontFor(Font original, float display = 1)
        {
            if (_percent == 100 && display == 1)
                return original;

            if (!_fonts.TryGetValue((original, _percent, display), out Font? font))
            {
                font = new Font(original.FontFamily, original.Size * Factor * display, original.Style, original.Unit);
                _fonts.Add((original, _percent, display), font);
            }
            return font;
        }

        public void Dispose()
        {
            foreach (Font font in _fonts.Values)
            {
                font.Dispose();
            }
            _fonts.Clear();
        }
        #endregion
    }
}