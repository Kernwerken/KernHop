namespace RustDeskHop.UI
{
    internal sealed record TrayComputer(string Name, string Network, Action Connect);

    internal sealed record TrayUpdates(string CurrentVersion, Func<bool> IsEnabled, Action<bool> SetEnabled);
}
