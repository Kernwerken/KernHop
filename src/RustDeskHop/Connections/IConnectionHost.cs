namespace RustDeskHop.Connections
{
    // A window that starts connections: it shows what is happening and keeps the user's answers.
    internal interface IConnectionHost
    {
        void ShowStatus(string status);
        void PrepareDialog();
        void StopAskingAboutRoute(string profileId);
    }
}
