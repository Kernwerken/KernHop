namespace RustDeskHop.Updates
{
    internal interface IReleaseFeed
    {
        // The tags of all published releases.
        Task<IReadOnlyList<string>> ReadTagsAsync(CancellationToken cancellation);
    }
}
