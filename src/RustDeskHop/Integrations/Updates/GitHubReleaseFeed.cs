using System.Diagnostics;
using System.Text.Json;
using RustDeskHop.Updates;

namespace RustDeskHop.Integrations.Updates
{
    // GitHub sees the address of this PC and the name "RustDeskHop", nothing about computers or networks.
    internal sealed class GitHubReleaseFeed : IReleaseFeed
    {
        #region Constants and Fields
        private const string LIST_ADDRESS = "https://api.github.com/repos/Kernwerken/RustDeskHop/releases?per_page=30";
        private const string PAGE_ADDRESS = "https://github.com/Kernwerken/RustDeskHop/releases/tag/v";
        #endregion

        #region Methods
        public async Task<IReadOnlyList<string>> ReadTagsAsync(CancellationToken cancellation)
        {
            using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("RustDeskHop");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return ParseTags(await client.GetStringAsync(LIST_ADDRESS, cancellation));
        }

        internal static IReadOnlyList<string> ParseTags(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                return [];

            List<string> tags = [];
            foreach (JsonElement release in document.RootElement.EnumerateArray())
            {
                bool draft = release.TryGetProperty("draft", out JsonElement value)
                    && value.ValueKind == JsonValueKind.True;
                if (!draft && release.TryGetProperty("tag_name", out JsonElement tag)
                    && tag.ValueKind == JsonValueKind.String)
                    tags.Add(tag.GetString()!);
            }
            return tags;
        }

        // Built from the checked version number, never from an address in the answer.
        internal static void OpenPage(string version)
        {
            if (ReleaseVersion.Parse(version) is not ReleaseVersion release)
                return;

            using Process? browser =
                Process.Start(new ProcessStartInfo(PAGE_ADDRESS + release.Text) { UseShellExecute = true });
        }
        #endregion
    }
}
