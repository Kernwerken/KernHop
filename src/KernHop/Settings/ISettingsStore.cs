using KernHop.Models;

namespace KernHop.Settings
{
    internal interface ISettingsStore
    {
        AppSettings Load(out string? warning);
        void Save(AppSettings settings);
    }
}