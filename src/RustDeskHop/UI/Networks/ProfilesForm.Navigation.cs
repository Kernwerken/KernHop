using RustDeskHop.UI.Theme;
using RustDeskHop.Models;

namespace RustDeskHop.UI
{
    internal sealed partial class ProfilesForm
    {
        #region Methods
        private void LoadSelected()
        {
            // Native reselect and binding notifications are not requests to discard the current editor.
            if (IsApplyingUiScale || _rebindingProfiles)
                return;

            _selectedIndex = _profileList.SelectedIndex;
            ServerProfile? profile = _profileList.SelectedItem as ServerProfile;
            if (_activeDraft?.Profile.Id == profile?.Id)
                return;

            CaptureNetworkFields();
            _networkTransition.Begin();
            _activeDraft = null;
            if (profile is not null)
            {
                if (!_drafts.TryGetValue(profile.Id, out NetworkEditorDraft? draft))
                {
                    draft = new NetworkEditorDraft(profile.Clone(), Targets);
                    _drafts.Add(profile.Id, draft);
                }
                _activeDraft = draft;
                RestoreNetworkFields(draft.Profile);
            }
            _computers.LoadNetwork(_activeDraft, Targets);
            _networkTransition.End();
        }

        private void CaptureNetworkFields()
        {
            if (_activeDraft is null)
                return;

            ServerProfile draft = _activeDraft.Profile;
            draft.Name = _nameBox.Text;
            draft.ServerAddress = _addressBox.Text;
            draft.PublicKey = _keyBox.Text;
            draft.RequiresPrivateNetwork = _privateNetworkBox.Checked;
            draft.AskBeforeRouting = _askRouteBox.Checked;
            draft.ProbeHost = _probeHostBox.Text;
            draft.ProbePort = (int)_probePortBox.Value;
        }

        private void RestoreNetworkFields(ServerProfile profile)
        {
            _nameBox.Text = profile.Name;
            _addressBox.Text = profile.ServerAddress;
            _keyBox.Text = profile.PublicKey;
            _privateNetworkBox.Checked = profile.RequiresPrivateNetwork;
            _askRouteBox.Checked = profile.AskBeforeRouting;
            _probeHostBox.Text = profile.ProbeHost;
            _probePortBox.Value = Math.Clamp(profile.ProbePort, 1, 65535);
            _nameField.Error = _addressField.Error = _probeHostField.Error = "";
        }

        // Computers of a network that no longer exists stay visible, so they can be repaired or deleted.
        private void AddMissingNetworks()
        {
            foreach (string id in Targets.Select(target => target.ProfileId).Distinct().ToList())
            {
                if (_profiles.Any(profile => profile.Id == id))
                    continue;

                _profiles.Add(new ServerProfile { Id = id, Name = "Missing network", RequiresPrivateNetwork = true });
                _newProfileIds.Add(id);
                _missingProfileIds.Add(id);
            }
        }

        private void ShowFullName(int index)
        {
            string name = index >= 0 && index < _profiles.Count ? _profiles[index].Name : "";
            float scale = UiScale.Factor(this);
            Size available = new Size(_profileList.ClientSize.Width - (int)(24 * scale), int.MaxValue);
            bool cut = TextRenderer.MeasureText(name, _profileList.Font, available,
                                                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height
                > _profileList.ItemHeight - (int)(8 * scale);
            string tip = cut ? name : "";
            if (_nameTip.GetToolTip(_profileList) != tip)
                _nameTip.SetToolTip(_profileList, tip);
        }

        private void RebindProfiles(int index, Action? update = null)
        {
            _networkListTransition.Begin();
            _rebindingProfiles = true;
            _profileList.BeginUpdate();
            try
            {
                update?.Invoke();
                _profileList.DataSource = null;
                _profileList.DisplayMember = nameof(ServerProfile.Name);
                _profileList.DataSource = _profiles;
                _profileList.SelectedIndex = index >= 0 && index < _profiles.Count ? index : -1;
            }
            finally
            {
                _profileList.EndUpdate();
                _rebindingProfiles = false;
            }
            LoadSelected();
            _networkListTransition.End(true);
        }
        #endregion
    }
}
