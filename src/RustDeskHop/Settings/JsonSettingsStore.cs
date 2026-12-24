using RustDeskHop.Models;

namespace RustDeskHop.Settings
{
    internal sealed class JsonSettingsStore(string filePath, string? localSeedPath = null) : ISettingsStore
    {
        #region Methods
        public AppSettings Load(out string? warning) => ConfigStore.Load(filePath, localSeedPath, out warning);
        public void Save(AppSettings settings) => ConfigStore.Save(settings, filePath);
        #endregion
    }
}