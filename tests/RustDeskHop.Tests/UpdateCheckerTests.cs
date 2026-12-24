using System.Net.Http;
using RustDeskHop.Integrations.Updates;
using RustDeskHop.Updates;
using Xunit;

namespace RustDeskHop.Tests
{
    public sealed class UpdateCheckerTests
    {
        #region Constants and Fields
        private static readonly DateTimeOffset _start = new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
        #endregion

        #region Test Methods
        [Fact]
        public void VersionsFollowReleaseOrder()
        {
            string[] ordered =
                ["0.1.1-alpha", "0.1.1-beta.2", "0.1.1-beta.9", "0.1.1-beta.10", "0.1.1-beta.10.1", "0.1.1", "0.2.0", "0.10.0"];
            for (int index = 1; index < ordered.Length; index++)
            {
                Assert.True(ReleaseVersion.Parse(ordered[index])!.CompareTo(ReleaseVersion.Parse(ordered[index - 1])) > 0,
                            ordered[index]
                           );
            }
            Assert.Equal(ReleaseVersion.Parse("v1.2.3+abc"), ReleaseVersion.Parse("1.2.3"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("latest")]
        [InlineData("1.2")]
        [InlineData("1.2.3/../../evil")]
        [InlineData("99999999999.0.0")]
        public void OtherTextIsNotAVersion(string? text) => Assert.Null(ReleaseVersion.Parse(text));

        [Theory]
        [InlineData("0.1.1-beta.11", "0.1.1-beta.12")]
        [InlineData("0.1.0", "0.1.1")]
        [InlineData("0.1.1-beta.12", null)]
        [InlineData("0.1.1", null)]
        public async Task OnlyANewerVersionOfTheSameKindIsOffered(string current, string? expected)
        {
            string[] tags = current.Contains('-') ? ["v0.1.1-beta.12", "v0.1.1-beta.9", "nonsense"]
                : ["v0.1.1", "v0.2.0-beta.1"];
            using TestDirectory directory = new TestDirectory();
            UpdateChecker checker = Create(directory, current, new FakeFeed(tags), () => _start);
            Assert.Equal(expected, await checker.FindNewerAsync());
        }

        [Fact]
        public async Task GitHubIsAskedAtMostOnceADayAndNeverWhenSwitchedOff()
        {
            using TestDirectory directory = new TestDirectory();
            DateTimeOffset now = _start;
            FakeFeed feed = new FakeFeed(["v0.2.0"]);
            Assert.Equal("0.2.0", await Create(directory, "0.1.0", feed, () => now).FindNewerAsync());
            now += TimeSpan.FromHours(23);
            UpdateChecker restarted = Create(directory, "0.1.0", feed, () => now);
            Assert.Equal("0.2.0", await restarted.FindNewerAsync());
            Assert.Equal(1, feed.Calls);
            now += TimeSpan.FromHours(2);
            Assert.Equal("0.2.0", await restarted.FindNewerAsync());
            Assert.Equal(2, feed.Calls);
            restarted.Enabled = false;
            now += TimeSpan.FromDays(3);
            Assert.Null(await restarted.FindNewerAsync());
            Assert.Equal(2, feed.Calls);
            Assert.False(Create(directory, "0.1.0", feed, () => now).Enabled);
        }

        [Fact]
        public async Task BeingOfflineIsSilentAndTriedAgain()
        {
            using TestDirectory directory = new TestDirectory();
            FakeFeed feed = new FakeFeed(["v0.2.0"]) { Failure = new HttpRequestException("offline") };
            UpdateChecker checker = Create(directory, "0.1.0", feed, () => _start);
            Assert.Null(await checker.FindNewerAsync());
            feed.Failure = null;
            Assert.Equal("0.2.0", await checker.FindNewerAsync());
        }

        [Fact]
        public void DraftsAndUnexpectedAnswersAreSkipped()
        {
            Assert.Equal(["v1.0.0"],
                         GitHubReleaseFeed.ParseTags("[{\"tag_name\":\"v1.0.0\",\"draft\":false},"
                                                     + "{\"tag_name\":\"v2.0.0\",\"draft\":true},{\"tag_name\":3}]")
                        );
            Assert.Empty(GitHubReleaseFeed.ParseTags("{\"message\":\"rate limit\"}"));
        }
        #endregion

        #region Methods
        private static UpdateChecker Create(TestDirectory directory,
                                            string version,
                                            IReleaseFeed feed,
                                            Func<DateTimeOffset> now) =>
            new UpdateChecker(version, feed, new UpdateStateStore(directory.FilePath("updates.json")), now);
        #endregion

        #region Nested Types
        private sealed class FakeFeed(IReadOnlyList<string> tags) : IReleaseFeed
        {
            #region Properties and Indexers
            internal int Calls { get; private set; }
            internal Exception? Failure { get; set; }
            #endregion

            #region Methods
            public Task<IReadOnlyList<string>> ReadTagsAsync(CancellationToken cancellation)
            {
                Calls++;
                return Failure is null ? Task.FromResult(tags) : Task.FromException<IReadOnlyList<string>>(Failure);
            }
            #endregion
        }
        #endregion
    }
}
