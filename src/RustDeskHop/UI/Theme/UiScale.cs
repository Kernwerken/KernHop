namespace RustDeskHop.UI.Theme
{
    internal static class UiScale
    {
        #region Constants and Fields
        private static readonly Lazy<int> _mainDisplayDpi = new Lazy<int>(ReadMainDisplayDpi);
        #endregion

        #region Methods
        internal static float Factor(Control? control) => (control?.DeviceDpi ?? 96) / 96F
            * ((control?.FindForm() as BrandedForm)?.ScaleState.Factor ?? 1F);

        internal static int Pixels(Control control, int logical) => (int)Math.Round(logical * Factor(control));

        // Windows measures points against the main display, whichever display the window is on.
        internal static Font FontFor(Control? control, Font original) =>
            (control?.FindForm() as BrandedForm)?.ScaleState
            .FontFor(original, control!.DeviceDpi / (float)_mainDisplayDpi.Value) ?? original;

        private static int ReadMainDisplayDpi()
        {
            using Graphics screen = Graphics.FromHwnd(IntPtr.Zero);
            return Math.Max(1, (int)Math.Round(screen.DpiX));
        }
        #endregion
    }
}