using Microsoft.Win32;

namespace RustDeskHop.UI.Theme
{
    // Follows the Windows choice between light and dark apps, also while the companion is running.
    internal static class WindowsTheme
    {
        #region Constants and Fields
        private const string PERSONALIZE_KEY =
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private static bool _following;
        #endregion

        #region Methods
        internal static void Follow()
        {
            _following = true;
            Refresh();
        }

        internal static void Refresh()
        {
            if (_following)
                Use(PrefersDark());
        }

        internal static void Use(bool dark)
        {
            // Covers what Windows draws itself: scroll bars, menus and text fields.
            Application.SetColorMode(dark ? SystemColorMode.Dark : SystemColorMode.Classic);
            AppTheme.Use(dark);
        }

        private static bool PrefersDark() => !SystemInformation.HighContrast
            && Registry.GetValue(PERSONALIZE_KEY, "AppsUseLightTheme", 1) is 0;
        #endregion
    }
}
