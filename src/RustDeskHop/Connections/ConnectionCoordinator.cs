using RustDeskHop.Models;

namespace RustDeskHop.Connections
{
    internal sealed class ConnectionCoordinator(
        IRustDeskClient client,
        IRustDeskState state,
        IPrivateNetworkAccess privateNetwork,
        IPublicSignIn publicSignIn) : IConnectionWorkflow
    {
        #region Methods
        public async Task<ConnectionOutcome> ConnectAsync(TargetDefinition target,
                                                          AppSettings settings,
                                                          IConnectionInteraction interaction,
                                                          CancellationToken cancellation = default)
        {
            ServerProfile? profile = settings.Profiles.FirstOrDefault(p => p.Id == target.ProfileId);
            if (profile is null)
            {
                interaction
                    .ShowMessage($"The network of {target.Name} no longer exists. Open Manage computers & " +
                                 "networks and complete “Missing network” there.",
                                 "Configuration needed",
                                 ConnectionMessageKind.WARNING
                                );
                return ConnectionOutcome.BLOCKED;
            }

            try
            {
                string? invalidId = ComputerAddress.Validate(target.RustDeskId);
                if (invalidId is not null)
                {
                    interaction.ShowMessage(invalidId, "Invalid RustDesk ID", ConnectionMessageKind.WARNING);
                    return ConnectionOutcome.BLOCKED;
                }
                ServerProfile? current = state.DetectDefaultProfile(settings);
                if (!profile.IsPublic
                    && profile.AskBeforeRouting
                    && current is not null
                    && !string.Equals(current.Id, profile.Id, StringComparison.OrdinalIgnoreCase)
                    && !interaction.ConfirmRoute(target, profile, current))
                {
                    interaction.ReportStatus("Cancelled. Nothing was opened.");
                    return ConnectionOutcome.CANCELLED;
                }

                if (profile.RequiresPrivateNetwork &&
                    !await privateNetwork.EnsureAvailableAsync(profile, interaction, cancellation))
                    return ConnectionOutcome.BLOCKED;

                string? executable = client.FindExecutable();
                if (executable is null)
                {
                    interaction.ShowMessage("RustDesk is not installed in one of its usual folders.\n\n" +
                                            "Install RustDesk from rustdesk.com, then choose Connect again.",
                                            "RustDesk not found",
                                            ConnectionMessageKind.ERROR
                                           );
                    return ConnectionOutcome.BLOCKED;
                }

                if (profile.IsPublic && !await publicSignIn.EnsureReadyAsync(executable, interaction, cancellation))
                    return ConnectionOutcome.BLOCKED;

                // Recheck after every awaited probe/setup/dialog. Never launch a bare public
                // ID against a default that changed during user interaction.
                cancellation.ThrowIfCancellationRequested();
                string connectionTarget = ConnectionTargetBuilder.Build(target, profile, state.ReadDefaultRoute());
                client.Connect(executable, connectionTarget);
                interaction.ReportStatus($"RustDesk is opening {target.Name}.");
                return ConnectionOutcome.STARTED;
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                interaction.ReportStatus("Cancelled. Nothing was opened.");
                return ConnectionOutcome.CANCELLED;
            }
            catch (Exception ex)
            {
                interaction.ShowMessage($"RustDesk could not be started.\n\n{ex.Message}",
                                        "Connection failed",
                                        ConnectionMessageKind.ERROR
                                       );
                return ConnectionOutcome.FAILED;
            }
        }
        #endregion
    }
}