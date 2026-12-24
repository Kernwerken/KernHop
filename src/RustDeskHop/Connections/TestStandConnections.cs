using RustDeskHop.Models;

namespace RustDeskHop.Connections
{
    internal sealed class TestStandConnections(Func<TimeSpan, Task> delay) : IConnectionWorkflow
    {
        #region Methods
        public async Task<ConnectionOutcome> ConnectAsync(TargetDefinition target,
                                                    AppSettings settings,
                                                    IConnectionInteraction interaction,
                                                          CancellationToken cancellation = default)
        {
            ServerProfile? profile = settings.Profiles.FirstOrDefault(p => p.Id == target.ProfileId);
            string network = profile?.Name ?? "a missing network";
            try
            {
                if (profile is { IsPublic: false, AskBeforeRouting: true }
                    && settings.Profiles.FirstOrDefault(p => p.IsPublic) is ServerProfile current
                    && !interaction.ConfirmRoute(target, profile, current))
                    return ConnectionOutcome.CANCELLED;

                // A private network takes a moment here too, so the waiting can be seen and cancelled.
                if (profile is { RequiresPrivateNetwork: true })
                {
                    interaction.ReportStatus($"Checking whether {network} answers, 3 seconds at most.");
                    await delay(TimeSpan.FromSeconds(3)).WaitAsync(cancellation);
                }
            }
            catch (OperationCanceledException)
            {
                interaction.ReportStatus("Cancelled. Nothing was opened.");
                return ConnectionOutcome.CANCELLED;
            }
            interaction.ShowMessage($"{target.Name} ({target.RustDeskId}) would open through {network}.",
                                    "Test stand",
                                    ConnectionMessageKind.INFORMATION
                                   );
            return ConnectionOutcome.STARTED;
        }
        #endregion
    }
}