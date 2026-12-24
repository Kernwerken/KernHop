using System.ComponentModel;
using RustDeskHop.Models;

namespace RustDeskHop.UI
{
    internal sealed partial class ProfilesForm
    {
        #region Properties and Indexers
        // Yes saves, No discards and Cancel keeps the window open.
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal Func<string, DialogResult> AskAboutUnsavedChanges { get; set; }
        #endregion

        #region Methods
        public void ShowStatus(string status) => _computers.ShowFeedback($"{status} Press Esc to stop.");

        // This window is open whenever it tests a computer.
        public void PrepareDialog() { }

        // Becomes one of the changes in this window, saved together with the rest.
        public void StopAskingAboutRoute(string profileId)
        {
            if (_activeDraft?.Profile.Id == profileId)
                _askRouteBox.Checked = false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && _testing)
            {
                _testCancellation?.Cancel();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Windows shutting down or the app exiting never waits for a question.
            if (e.CloseReason is CloseReason.UserClosing or CloseReason.None)
            {
                if (_testing)
                {
                    _testCancellation?.Cancel();
                    e.Cancel = true;
                }
                else if (!ResolveUnsavedChanges())
                    e.Cancel = true;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _nameTip.Dispose();
            base.Dispose(disposing);
        }

        private bool ResolveUnsavedChanges()
        {
            _computers.CommitPendingEdit();
            CaptureNetworkFields();
            List<string> changed = _drafts.Values.Where(HasChanges).Select(draft => draft.Profile.Id).ToList();
            if (changed.Count == 0)
                return true;

            string names = string.Join(", ", changed.Select(id => $"“{_drafts[id].Profile.Name.Trim()}”"));
            DialogResult answer = AskAboutUnsavedChanges(names);
            if (answer != DialogResult.Yes)
                return answer == DialogResult.No;

            foreach (string id in changed)
            {
                _profileList.SelectedIndex = _profiles.FindIndex(profile => profile.Id == id);
                if (!SaveSelected())
                    return false;
            }
            return true;
        }

        private bool HasChanges(NetworkEditorDraft draft)
        {
            if (draft.Computers.HasChanges)
                return true;
            if (_profiles.Find(profile => profile.Id == draft.Profile.Id) is not ServerProfile saved)
                return false;

            ServerProfile edited = draft.Profile;
            return edited.Name.Trim() != saved.Name.Trim()
                || edited.ServerAddress.Trim() != saved.ServerAddress.Trim()
                || edited.PublicKey.Trim() != saved.PublicKey.Trim()
                || edited.ProbeHost.Trim() != saved.ProbeHost.Trim()
                || edited.ProbePort != saved.ProbePort
                || edited.RequiresPrivateNetwork != saved.RequiresPrivateNetwork
                || edited.AskBeforeRouting != saved.AskBeforeRouting;
        }

        private DialogResult AskToSave(string networks) =>
            PromptDialog.Ask(this,
                             "Save your changes?",
                             $"You changed {networks}. Without saving, those changes are lost.",
                             new PromptChoice("Save", DialogResult.Yes, true),
                             new PromptChoice("Discard changes", DialogResult.No),
                             new PromptChoice("Keep editing", DialogResult.Cancel)
                            );
        #endregion
    }
}
