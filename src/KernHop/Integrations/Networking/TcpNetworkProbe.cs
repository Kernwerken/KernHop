using KernHop.Connections;
using KernHop.Models;

namespace KernHop.Integrations.Networking
{
    internal sealed class TcpNetworkProbe : INetworkProbe
    {
        #region Methods
        public Task<bool> CanReachAsync(ServerProfile profile, CancellationToken cancellation = default) =>
            NetworkProbe.CanReachAsync(profile, cancellation);
        #endregion
    }
}