using System.Diagnostics;

namespace KernHop.Integrations.Updates
{
    // Up to 0.1.1-beta.11 this app was called RustDeskHop. Both use the same settings files,
    // so they must not run side by side.
    internal static class FormerApplication
    {
        #region Constants and Fields
        internal const string PROCESS_NAME = "RustDeskHop";
        #endregion

        #region Methods
        internal static bool IsRunning() => IsRunning(PROCESS_NAME);

        // Only this Windows session: another signed-in user has settings of their own.
        internal static bool IsRunning(string processName)
        {
            using Process current = Process.GetCurrentProcess();
            Process[] found = Process.GetProcessesByName(processName);
            try
            {
                return found.Any(process => process.SessionId == current.SessionId);
            }
            finally
            {
                foreach (Process process in found)
                {
                    process.Dispose();
                }
            }
        }

        // The user closes it; an open editor in the old app may hold unsaved changes.
        internal static bool WaitUntilClosed(Func<bool> isRunning, Func<bool> askToContinue)
        {
            while (isRunning())
            {
                if (!askToContinue())
                    return false;
            }
            return true;
        }
        #endregion
    }
}
