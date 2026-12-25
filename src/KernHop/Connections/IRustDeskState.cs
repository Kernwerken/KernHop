using KernHop.Models;

namespace KernHop.Connections
{
    internal interface IRustDeskState
    {
        RustDeskDefaultRoute ReadDefaultRoute();
        ServerProfile? DetectDefaultProfile(AppSettings settings);
        bool HasLoginToken();
        string? ReadLoginFingerprint();
    }
}