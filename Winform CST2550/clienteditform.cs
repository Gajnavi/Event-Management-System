using System.Threading.Tasks;
using System.Windows.Forms;
using EventManagementSystem;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Add / edit a client
    internal class ClientEditForm : EditDialog
    {
        private readonly ClientItem existing; // null when adding a new client

        // The new client's ID (the event form selects it straight away)
        public int SavedClientId { get; private set; }

        private TextBox txtName, txtPhone, txtEmail, txtAddress;
        private ComboBox cboType;

        public ClientEditForm(ClientItem existing)
            : base(existing == null ? "New client" : "Edit client",
                   "Who the event is for: a person or a company.", false)
        {
            this.existing = existing;

            txtName = AddTextBox("Full name / company name");
            cboType = AddComboBox("Client type", AppData.ClientTypes);
            txtPhone = AddTextBox("Phone");
            txtEmail = AddTextBox("Email (optional)");
            txtAddress = AddTextBox("Address (optional)");
            FinishLayout(existing == null ? "Add client" : "Save");

            txtName.MaxLength = FormRules.MaxNameLength;
            txtEmail.MaxLength = FormRules.MaxEmailLength;
            txtAddress.MaxLength = FormRules.MaxAddressLength;

            if (existing != null)
            {
                txtName.Text = existing.FullName;
                cboType.SelectedItem = existing.ClientType;
                txtPhone.Text = existing.Phone;
                txtEmail.Text = existing.Email;
                txtAddress.Text = existing.Address;
            }
            else
            {
                cboType.SelectedIndex = 0;
            }
        }

        protected override async Task<string> ValidateAndSaveAsync()
        {
            // Quick checks for usability; the backend's ClientService checks everything again
            string name = FormRules.NormaliseName(txtName.Text);
            string problem = FormRules.RequiredText(name, "Full name", FormRules.MaxNameLength);
            if (problem == null) { problem = FormRules.Phone(txtPhone.Text); }
            if (problem == null) { problem = FormRules.OptionalEmail(txtEmail.Text); }
            if (problem == null) { problem = FormRules.OptionalTextCheck(txtAddress.Text, "Address", FormRules.MaxAddressLength); }
            if (problem != null) { return problem; }

            string type = (string)cboType.SelectedItem;
            if (existing == null)
            {
                ServiceResult<ClientModel> created = await Backend.Clients.CreateClientAsync(Session.Current,
                    name, txtPhone.Text, txtEmail.Text, txtAddress.Text, type);
                problem = Backend.Problem(created);
                if (problem != null) { return problem; }
                SavedClientId = created.GetValue().GetClientId();
                return null;
            }

            ServiceResult<bool> updated = await Backend.Clients.UpdateClientAsync(Session.Current, existing.ClientId,
                name, txtPhone.Text, txtEmail.Text, txtAddress.Text, type);
            problem = Backend.Problem(updated);
            if (problem != null) { return problem; }
            SavedClientId = existing.ClientId;
            return null;
        }
    }
}
