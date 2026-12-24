using RustDeskHop.Connections;
using RustDeskHop.Models;

namespace RustDeskHop.UI
{
    internal sealed class WinFormsConnectionInteraction(IWin32Window owner, Func<string, Form> createSignInForm)
        : IConnectionInteraction
    {
        #region Properties and Indexers
        private IConnectionHost? Host => owner as IConnectionHost;
        #endregion

        #region Methods
        // Opening RustDesk is not confirmation of a connected remote session; RustDesk owns that part.
        public void ReportStatus(string status) => Host?.ShowStatus(status);

        public void ShowMessage(string message, string title, ConnectionMessageKind kind)
        {
            Host?.PrepareDialog();
            PromptDialog.Tell(owner, title, message);
        }

        public bool ConfirmRoute(TargetDefinition target, ServerProfile destination, ServerProfile current)
        {
            Host?.PrepareDialog();
            using PromptDialog dialog =
                new PromptDialog("Use another network for this connection?",
                                 $"{target.Name} is in “{destination.Name}”. RustDesk itself is set to " +
                                 $"“{current.Name}”.\n\n" +
                                 $"Only this connection uses “{destination.Name}”. Open sessions stay open.",
                                 [
                                     new PromptChoice("Connect", DialogResult.Yes, true),
                                     new PromptChoice("Cancel", DialogResult.No)
                                 ],
                                 $"Don't ask again for {destination.Name}"
                                );
            if (dialog.ShowOver(owner) != DialogResult.Yes)
                return false;

            if (dialog.OptionChosen)
                Host?.StopAskingAboutRoute(destination.Id);
            return true;
        }

        public bool ConfirmPublicPreparation()
        {
            Host?.PrepareDialog();
            return PromptDialog.Ask(owner,
                                    "Prepare public RustDesk sign-in?",
                                    "Public connections need RustDesk's public default to use your account login. " +
                                    "RustDeskHop can prepare it; saved private clients will keep their own " +
                                    "explicit routes.\n\n" +
                                    "This changes this PC's incoming/default registration. Visible RustDesk " +
                                    "sessions will close, and Windows may ask for administrator approval.\n\n" +
                                    "Do not continue if private RustDesk access is your only way into this PC.",
                                    new PromptChoice("Prepare sign-in", DialogResult.Yes),
                                    new PromptChoice("Cancel", DialogResult.No, true)
                                   )
                == DialogResult.Yes;
        }

        public bool SignIn(string rustDeskPath)
        {
            Host?.PrepareDialog();
            using Form form = createSignInForm(rustDeskPath);
            return form.ShowDialog(owner) == DialogResult.OK;
        }
        #endregion
    }
}
