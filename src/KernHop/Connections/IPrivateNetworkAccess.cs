using KernHop.Models;

namespace KernHop.Connections
{
    internal interface IPrivateNetworkAccess
    {
        Task<bool> EnsureAvailableAsync(ServerProfile profile,
                                        IConnectionInteraction interaction,
                                        CancellationToken cancellation = default);
    }
}