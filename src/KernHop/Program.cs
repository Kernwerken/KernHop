using KernHop.Models;
using KernHop.Integrations.RustDesk;
using KernHop.Integrations.Updates;

namespace KernHop
{
    internal static class Program
    {
        #region Methods
        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--verify-install")
            {
                // Smoke-test the actual distributed executable without the single-instance
                // host, user settings, RustDesk, startup registration or a remote connection.
                try
                {
                    ApplicationConfiguration.Initialize();
                    using UI.MainForm preview = ApplicationComposition.CreateMainForm(new AppSettings());
                    _ = preview.Handle;
                    preview.PerformLayout();
                    Environment.ExitCode = preview.Icon is not null && preview.Controls.Count > 0 ? 0 : 1;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex.Message);
                    Environment.ExitCode = 1;
                }

                return;
            }

            if (RustDeskPublicProfileSetup.TryHandleCommand(args, out int exitCode))
            {
                Environment.ExitCode = exitCode;
                return;
            }

            ApplicationConfiguration.Initialize();
            if (args.Length is 2 or 3 && args[0] == "--test-stand")
            {
                // Beside the installed companion: no single-instance host, tray icon or real connection.
                // A third word, light or dark, shows that theme whatever Windows is set to.
                if (args.Length == 3)
                    UI.Theme.WindowsTheme.Use(args[2] == "dark");
                else
                    UI.Theme.WindowsTheme.Follow();
                Application.Run(ApplicationComposition.CreateTestForm(args[1]));
                return;
            }

            UI.Theme.WindowsTheme.Follow();
            if (FormerApplication.WaitUntilClosed(FormerApplication.IsRunning, AskToCloseFormerApplication))
                ApplicationComposition.CreateApplication().Run(args);
        }

        private static bool AskToCloseFormerApplication() =>
            UI.PromptDialog.Ask(null,
                                "RustDeskHop is still running",
                                "KernHop is the new name of RustDeskHop, with the same computers and settings. "
                                + "Right-click the RustDeskHop icon beside the clock, choose Exit, then continue here.",
                                new UI.PromptChoice("Continue", DialogResult.Retry, true),
                                new UI.PromptChoice("Cancel", DialogResult.Cancel)
                               ) == DialogResult.Retry;
        #endregion
    }
}