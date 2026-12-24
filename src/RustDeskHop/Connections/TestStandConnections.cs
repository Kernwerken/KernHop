using RustDeskHop.Models;

namespace RustDeskHop.Connections
{
    internal sealed class TestStandConnections : IConnectionWorkflow
    {
        #region Methods
        public Task<ConnectionOutcome> ConnectAsync(TargetDefinition target,
                                                    AppSettings settings,
                                                    IConnectionInteraction interaction)
        {
            string network = settings.Profiles.FirstOrDefault(p => p.Id == target.ProfileId)?.Name ?? "a missing network";
            interaction.ShowMessage($"{target.Name} ({target.RustDeskId}) would open through {network}.",
                                    "Test stand",
                                    ConnectionMessageKind.INFORMATION
                                   );
            return Task.FromResult(ConnectionOutcome.STARTED);
        }
        #endregion
    }
}