using System.Text.Json;

namespace RustDeskHop.Updates
{
    internal sealed record UpdateState(bool Enabled = true, DateTimeOffset CheckedAt = default, string? Latest = null);

    // Best effort, like the window preferences: never in the way of the computers that are saved.
    internal sealed class UpdateStateStore(string path)
    {
        #region Methods
        internal UpdateState Load()
        {
            try
            {
                return JsonSerializer.Deserialize<UpdateState>(File.ReadAllText(path)) ?? new UpdateState();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return new UpdateState();
            }
        }

        internal void Save(UpdateState state)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                File.WriteAllText(path, JsonSerializer.Serialize(state));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        #endregion
    }
}
