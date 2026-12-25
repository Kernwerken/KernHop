using KernHop.Models;

namespace KernHop.Connections
{
    internal interface INetworkProbe
    {
        Task<bool> CanReachAsync(ServerProfile profile, CancellationToken cancellation = default);
    }
}