using Xunit;

namespace RustDeskHop.Tests
{
    public sealed class TestStandTests
    {
        #region Test Methods
        [Fact]
        public void SettingsStayInsideTheGivenFolder()
        {
            using TestDirectory directory = new TestDirectory();
            JsonSettingsStore store = new JsonSettingsStore(directory.FilePath("settings.json"));
            AppSettings settings = store.Load(out string? _);
            settings.Targets.Add(new TargetDefinition
                                 {
                                     Name = "Attic PC", RustDeskId = "111222333", ProfileId = settings.Profiles[0].Id
                                 }
                                );

            store.Save(settings);

            Assert.True(File.Exists(directory.FilePath("settings.json")));
            Assert.Equal("Attic PC", Assert.Single(store.Load(out string? _).Targets).Name);
        }

        [Fact]
        public async Task ConnectOnlyTellsWhatItWouldOpen()
        {
            List<string> events = [];
            FakeInteraction interaction = new FakeInteraction(events);
            AppSettings settings = new AppSettings { Profiles = [new ServerProfile { Id = "office", Name = "Office" }] };
            TargetDefinition target = new TargetDefinition
            {
                Name = "Attic PC", RustDeskId = "111222333", ProfileId = "office"
            };

            TestStandConnections connections = new TestStandConnections(_ => Task.CompletedTask);
            ConnectionOutcome outcome = await connections.ConnectAsync(target, settings, interaction);

            Assert.Equal(ConnectionOutcome.STARTED, outcome);
            Assert.Equal("Attic PC (111222333) would open through Office.", Assert.Single(interaction.Messages).Message);
            Assert.Empty(events);
        }
        #endregion
    }
}