using System.Reflection;
using System.Text.Json;

namespace RustDeskHop.Updates
{
    // Looks at most once a day whether a newer release exists. It only reads; it never downloads or installs.
    internal sealed class UpdateChecker(string? currentVersion,
                                        IReleaseFeed feed,
                                        UpdateStateStore store,
                                        Func<DateTimeOffset> now)
    {
        #region Constants and Fields
        private static readonly TimeSpan _interval = TimeSpan.FromDays(1);
        private readonly ReleaseVersion? _current = ReleaseVersion.Parse(currentVersion);
        #endregion

        #region Properties and Indexers
        internal static string? InstalledVersion => typeof(UpdateChecker).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        internal string CurrentVersion => _current?.Text ?? "unknown";

        internal bool Enabled
        {
            get => store.Load().Enabled;
            set => store.Save(store.Load() with { Enabled = value });
        }
        #endregion

        #region Methods
        internal async Task<string?> FindNewerAsync(CancellationToken cancellation = default)
        {
            UpdateState state = store.Load();
            if (!state.Enabled || _current is null)
                return null;

            TimeSpan age = now() - state.CheckedAt;
            if (age >= _interval || age < TimeSpan.Zero)
            {
                try
                {
                    string? latest = PickLatest(await feed.ReadTagsAsync(cancellation))?.Text;
                    // The user may have switched the check off in the meantime.
                    state = store.Load() with { CheckedAt = now(), Latest = latest };
                    store.Save(state);
                    if (!state.Enabled)
                        return null;
                }
                catch (Exception error) when (error is HttpRequestException or OperationCanceledException
                                                  or JsonException)
                {
                    // Offline is normal. The next round tries again; a known newer version stays known.
                }
            }
            return ReleaseVersion.Parse(state.Latest) is ReleaseVersion found && found.CompareTo(_current) > 0
                ? found.Text
                : null;
        }

        // Someone on a stable version is not offered a beta.
        private ReleaseVersion? PickLatest(IEnumerable<string> tags) => tags
            .Select(ReleaseVersion.Parse)
            .OfType<ReleaseVersion>()
            .Where(version => _current!.IsPrerelease || !version.IsPrerelease)
            .Max();
        #endregion
    }
}
