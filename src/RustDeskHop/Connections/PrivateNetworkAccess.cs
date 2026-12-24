using RustDeskHop.Models;

namespace RustDeskHop.Connections
{
    internal sealed class PrivateNetworkAccess(INetworkProbe probe, IVpnClient vpn, Func<TimeSpan, Task> delay)
        : IPrivateNetworkAccess
    {
        #region Methods
        public async Task<bool> EnsureAvailableAsync(ServerProfile profile,
                                                     IConnectionInteraction interaction,
                                                     CancellationToken cancellation = default)
        {
            interaction.ReportStatus($"Checking whether {profile.Name} answers, 3 seconds at most.");
            bool reachable = await probe.CanReachAsync(profile, cancellation);
            if (!reachable && !vpn.IsRunning() && vpn.TryStart())
            {
                interaction.ReportStatus("No answer yet. Starting Tailscale and trying again, 5 seconds at most.");
                await delay(TimeSpan.FromSeconds(2)).WaitAsync(cancellation);
                reachable = await probe.CanReachAsync(profile, cancellation);
            }

            if (reachable)
                return true;

            interaction.ReportStatus($"{profile.Name} is not reachable.");
            string explanation = vpn.IsRunning()
                ? "Tailscale is running, but the private RustDesk server did not answer. The server device may be offline or disconnected from Tailscale."
                : "Tailscale is not running. Open and connect Tailscale, then try again.";
            interaction.ShowMessage($"{profile.Name} is not reachable.\n\n{explanation}\n\nRustDesk was not launched.",
                                    "Private network unavailable",
                                    ConnectionMessageKind.WARNING
                                   );
            return false;
        }
        #endregion
    }
}