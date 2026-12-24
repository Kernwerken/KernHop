using RustDeskHop.Models;
using RustDeskHop.UI.Controls;

namespace RustDeskHop.UI
{
    internal sealed partial class ProfilesForm
    {
        #region Methods
        private void ConnectValidation()
        {
            foreach (InputSurface field in new[] { _nameField, _addressField, _probeHostField })
            {
                // A message comes after leaving a field and goes as soon as the text is right.
                field.Editor.Leave += (_, _) =>
                {
                    if (!IsUntouched())
                        field.Error = FindProblem(field);
                };
                field.Editor.TextChanged += (_, _) =>
                {
                    if (field.Error.Length > 0 && FindProblem(field).Length == 0)
                        field.Error = "";
                };
            }
        }

        private bool ValidateNetworkFields()
        {
            InputSurface? first = null;
            foreach (InputSurface field in new[] { _nameField, _addressField, _probeHostField })
            {
                field.Error = FindProblem(field);
                if (field.Error.Length > 0)
                    first ??= field;
            }
            if (first is null)
                return true;

            _sections.SelectedIndex = 0;
            first.Editor.Focus();
            return false;
        }

        private string FindProblem(InputSurface field)
        {
            string text = field.Editor.Text.Trim();
            if (field == _nameField)
                return text.Length == 0 ? "Enter a name for this network." : "";
            if (field == _probeHostField && text.Length == 0)
                return "";
            if (text.Length == 0)
                return "Enter the address of your server, or public for RustDesk's own network.";
            return text.Any(char.IsWhiteSpace) || text.Contains('/')
                ? "Enter only the server, for example server.example.com. Leave out https:// and spaces."
                : "";
        }

        // A new network in which nothing has been filled in yet is left in peace.
        private bool IsUntouched() => _activeDraft is not null && _newProfileIds.Contains(_activeDraft.Profile.Id)
            && _addressBox.TextLength == 0 && _probeHostBox.TextLength == 0 && _keyBox.TextLength == 0;

        private ServerProfile ReadNetworkFields()
        {
            ServerProfile profile = _profiles[_selectedIndex].Clone();
            profile.Name = _nameBox.Text.Trim();
            profile.ServerAddress = _addressBox.Text.Trim();
            profile.PublicKey = _keyBox.Text.Trim();
            profile.RequiresPrivateNetwork = _privateNetworkBox.Checked;
            profile.AskBeforeRouting = _askRouteBox.Checked;
            profile.ProbeHost = _probeHostBox.Text.Trim();
            profile.ProbePort = (int)_probePortBox.Value;
            return profile;
        }
        #endregion
    }
}
