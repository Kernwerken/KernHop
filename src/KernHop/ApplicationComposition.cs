using KernHop.Connections;
using KernHop.Integrations.Networking;
using KernHop.Integrations.RustDesk;
using KernHop.Integrations.Tailscale;
using KernHop.Integrations.Updates;
using KernHop.Models;
using KernHop.Settings;
using KernHop.UI;
using KernHop.Updates;

namespace KernHop
{
    // The only production wiring point. No container, service locator or mutable globals.
    internal static class ApplicationComposition
    {
        #region Methods
        internal static MainForm CreateMainForm(AppSettings? initialSettings = null)
        {
            InstalledRustDesk rustDesk = new InstalledRustDesk();
            PrivateNetworkAccess privateNetwork =
                new PrivateNetworkAccess(new TcpNetworkProbe(), new TailscaleClient(), Task.Delay);
            PublicSignInService publicSignIn = new PublicSignInService(rustDesk, new PublicProfilePreparation());
            ConnectionCoordinator connections =
                new ConnectionCoordinator(rustDesk, rustDesk, privateNetwork, publicSignIn);
            return new MainForm(new JsonSettingsStore(ConfigStore.FilePath, ConfigStore.LocalSeedPath),
                                connections,
                                owner => new WinFormsConnectionInteraction(owner,
                                                                           path => new PublicSignInForm(path,
                                                                                    rustDesk,
                                                                                    rustDesk
                                                                               )
                                                                          ),
                                initialSettings,
                                initialSettings is null
                                    ? new WindowPlacementStore(Path.Combine(ConfigStore.DirectoryPath, "window.json"))
                                    : null
                               );
        }

        // The real windows with settings of their own. Connect reports what it would do and never reaches RustDesk.
        internal static MainForm CreateTestForm(string directory)
        {
            MainForm form = new MainForm(new JsonSettingsStore(Path.Combine(directory, "settings.json")),
                                         new TestStandConnections(Task.Delay),
                                         owner => new WinFormsConnectionInteraction(owner,
                                              _ => throw new InvalidOperationException("The test stand has no sign-in.")
                                             ),
                                         windowPlacementStore:
                                         new WindowPlacementStore(Path.Combine(directory, "window.json"))
                                        );
            // A file with a version number shows the notice, without asking GitHub.
            string newVersion = Path.Combine(directory, "new-version.txt");
            if (File.Exists(newVersion))
                form.Load += (_, _) => form.ShowNewVersion(File.ReadAllText(newVersion).Trim());
            return form;
        }

        internal static KernHopApplication CreateApplication() =>
            new KernHopApplication(() => CreateMainForm(),
                                       new UpdateChecker(UpdateChecker.InstalledVersion,
                                                         new GitHubReleaseFeed(),
                                                         new UpdateStateStore(Path.Combine(ConfigStore.DirectoryPath,
                                                                                           "updates.json"
                                                                                          )),
                                                         () => DateTimeOffset.UtcNow
                                                        ),
                                       GitHubReleaseFeed.OpenPage
                                      );
        #endregion
    }
}